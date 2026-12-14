// Runs the per-user daemon that serializes and relays CLI requests to the Fiddler bridge.
using FiddlerClassicCLI.Localization;
using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Daemon;

internal sealed class DaemonServer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        AllowDuplicateProperties = false,
        NumberHandling = JsonNumberHandling.Strict,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    private static readonly string CachedHostVersion = ResolveHostVersion();

    private static readonly TimeSpan PipeIoTimeout = TimeSpan.FromSeconds(10);
    private readonly string _pipeName;
    private readonly PipeSecurity? _pipeSecurity;
    private readonly TimeSpan _bridgeTimeout;
    private readonly TimeSpan _bridgeConnectTimeout;
    private readonly HttpServiceManager _httpService;
    private readonly ConfigStore _configStore;
    private readonly DaemonActivity _activity;
    private readonly object _shutdownSettingsLock = new();
    private readonly object _pipeInstanceLock = new();
    private readonly CancellationTokenSource _stopSource = new();
    private readonly ConcurrentDictionary<int, Task> _connections = new();
    private readonly DateTime _startedAtUtc = DateTime.UtcNow;
    private int _nextConnectionId;
    private int _livePipeInstances;

    public DaemonServer()
        : this(DaemonPipeNames.ForCurrentUser(), TimeSpan.FromSeconds(70), new ConfigStore())
    {
    }

    /// <summary>
    /// Creates a daemon server with an explicit pipe identity and bridge relay timeout.
    /// </summary>
    /// <param name="pipeName">The current-user pipe that accepts CLI clients.</param>
    /// <param name="bridgeTimeout">The maximum duration of a relayed Fiddler bridge exchange.</param>
    internal DaemonServer(string pipeName, TimeSpan bridgeTimeout)
        : this(pipeName, bridgeTimeout, new ConfigStore())
    {
    }

    internal DaemonServer(string pipeName, TimeSpan bridgeTimeout, ConfigStore configStore, TimeProvider? clock = null)
    {
        _pipeName = pipeName;
        _pipeSecurity = OperatingSystem.IsWindows() ? CreateCurrentUserPipeSecurity() : null;
        _bridgeTimeout = bridgeTimeout;
        _bridgeConnectTimeout = NamedPipeBridgeClient.DefaultConnectTimeout < bridgeTimeout
            ? NamedPipeBridgeClient.DefaultConnectTimeout
            : bridgeTimeout;
        _configStore = configStore;
        _activity = new DaemonActivity(clock);
        _httpService = new HttpServiceManager(configStore, beginActivity: () => _activity.TryBegin());
    }

    /// <summary>
    /// Acquires single-instance ownership, accepts clients, and drains active connections during shutdown.
    /// </summary>
    /// <param name="cancellationToken">Stops acceptance and active connection processing.</param>
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        using var ownership = CreateOwnershipPipe();
        NamedPipeServerStream? pendingListener = null;
        try
        {
            // Acquire the first control pipe before starting managed HTTP so a squatted pipe fails closed early.
            pendingListener = CreatePipeCoordinated();
            using var linkedSource = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken,
                _stopSource.Token);
            await _httpService.InitializeAsync(linkedSource.Token).ConfigureAwait(false);
            _activity.Configure(_configStore.GetDaemonShutdown());
            var idleMonitor = MonitorIdleAsync(linkedSource.Token);

            try
            {
                const int maxConsecutiveListenerFailures = 5;
                var consecutiveFailures = 0;
                while (!linkedSource.IsCancellationRequested)
                {
                    NamedPipeServerStream? listener = pendingListener;
                    pendingListener = null;
                    try
                    {
                        listener ??= CreatePipeCoordinated();
                        await listener.WaitForConnectionAsync(linkedSource.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (linkedSource.IsCancellationRequested)
                    {
                        ReleasePipeInstance(listener);
                        break;
                    }
                    catch (IOException)
                    {
                        ReleasePipeInstance(listener);
                        consecutiveFailures++;
                        if (consecutiveFailures >= maxConsecutiveListenerFailures && HasNoLivePipeInstances())
                        {
                            break;
                        }
                        if (!linkedSource.IsCancellationRequested)
                        {
                            await DelayQuietlyAsync(100, linkedSource.Token).ConfigureAwait(false);
                        }
                        continue;
                    }
                    catch (Exception)
                    {
                        ReleasePipeInstance(listener);
                        consecutiveFailures++;
                        if (consecutiveFailures >= maxConsecutiveListenerFailures && HasNoLivePipeInstances())
                        {
                            break;
                        }
                        if (!linkedSource.IsCancellationRequested)
                        {
                            await DelayQuietlyAsync(100, linkedSource.Token).ConfigureAwait(false);
                        }
                        continue;
                    }

                    // Pre-create the next control pipe while the connected pipe is still open to avoid 0-instance gaps.
                    NamedPipeServerStream? replacement = null;
                    if (!linkedSource.IsCancellationRequested)
                    {
                        try
                        {
                            replacement = CreatePipeCoordinated();
                        }
                        catch (Exception)
                        {
                            ReleasePipeInstance(listener);
                            consecutiveFailures++;
                            if (consecutiveFailures >= maxConsecutiveListenerFailures && HasNoLivePipeInstances())
                            {
                                break;
                            }
                            await DelayQuietlyAsync(100, linkedSource.Token).ConfigureAwait(false);
                            continue;
                        }
                    }

                    consecutiveFailures = 0;
                    pendingListener = replacement;
                    var connectionId = Interlocked.Increment(ref _nextConnectionId);
                    var accepted = listener!;
                    // Never pass linkedSource.Token to Task.Run so cancellation cannot skip disposing accepted.
                    var connectionTask = Task.Run(() => HandleConnectionAsync(connectionId, accepted, linkedSource.Token));
                    _connections[connectionId] = connectionTask;
                    _ = connectionTask.ContinueWith(
                        completedTask => _connections.TryRemove(connectionId, out _),
                        CancellationToken.None,
                        TaskContinuationOptions.ExecuteSynchronously,
                        TaskScheduler.Default);
                }
            }
            finally
            {
                ReleasePipeInstance(pendingListener);
                pendingListener = null;
                linkedSource.Cancel();
                try
                {
                    await idleMonitor.ConfigureAwait(false);
                }
                catch (Exception)
                {
                }

                await Task.WhenAll(_connections.Values.ToArray()).ConfigureAwait(false);
            }
        }
        finally
        {
            ReleasePipeInstance(pendingListener);
            await _httpService.DisposeAsync().ConfigureAwait(false);
            _stopSource.Dispose();
        }
    }

    private static async Task DelayQuietlyAsync(int milliseconds, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(milliseconds, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>Commits idle shutdown only when the activity gate can reject new work safely.</summary>
    /// <param name="cancellationToken">Stops monitoring when the daemon exits for another reason.</param>
    private async Task MonitorIdleAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!_activity.TryStopIfIdle()) continue;
                _stopSource.Cancel();
                return;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    /// <summary>
    /// Reads and answers one framed daemon request, then triggers shutdown after a committed stop request.
    /// </summary>
    /// <param name="connectionId">The server-local connection identifier.</param>
    /// <param name="connection">The connected current-user named pipe.</param>
    /// <param name="cancellationToken">Cancels reads, relay work, and response writes.</param>
    private async Task HandleConnectionAsync(int connectionId, NamedPipeServerStream connection, CancellationToken cancellationToken)
    {
        _ = connectionId;
        var commitStop = false;
        try
        {
            try
            {
                string? requestJson;
                using (var readTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    readTimeout.CancelAfter(PipeIoTimeout);
                    requestJson = await FrameCodec.ReadAsync(connection, readTimeout.Token).ConfigureAwait(false);
                }

                if (requestJson is null)
                {
                    return;
                }

                var request = JsonSerializer.Deserialize<DaemonRequest>(requestJson, JsonOptions)
                    ?? throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.DaemonServer.HandleConnectionAsync.TheCLIDaemonRequestIsInvalid")), "HostErrors.DaemonServer.HandleConnectionAsync.TheCLIDaemonRequestIsInvalid");
                if (request.Method is null || request.PayloadJson is null)
                {
                    throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.DaemonServer.HandleConnectionAsync.TheCLIDaemonRequestIsInvalid")), "HostErrors.DaemonServer.HandleConnectionAsync.TheCLIDaemonRequestIsInvalid");
                }

                var countsAsActivity = request.Method is not (DaemonProtocol.Status
                    or DaemonProtocol.HttpServiceStatus or DaemonProtocol.ListHttpClients or DaemonProtocol.ListHttpConnections);
                // Keep the activity lease across response transmission so idle shutdown cannot race with writes.
                using var operation = _activity.TryBegin(countsAsActivity);
                DaemonResponse response;
                if (operation is null)
                {
                    response = ResourceFailure(request, ErrorCodes.Unavailable, "Transport.DaemonShuttingDown");
                }
                else
                {
                    response = await HandleRequestAsync(request, cancellationToken).ConfigureAwait(false);
                    if (response.Success && string.Equals(request.Method, DaemonProtocol.Stop, StringComparison.Ordinal))
                    {
                        _activity.BeginStopping();
                        commitStop = true;
                    }
                }

                var responseJson = JsonSerializer.Serialize(response, JsonOptions);
                var responseByteCount = Encoding.UTF8.GetByteCount(responseJson);
                if (responseByteCount > ProtocolConstants.MaxFrameBytes)
                {
                    // Return a compact correlated error when an outer daemon envelope exceeds the frame limit.
                    response = ResourceFailure(
                        request,
                        ErrorCodes.InvalidRequest,
                        "Validation.FrameCodec.WriteAsync.FrameLengthIsOutsideTheAllowed",
                        responseByteCount);
                    responseJson = JsonSerializer.Serialize(response, JsonOptions);
                }

                using var writeTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                writeTimeout.CancelAfter(PipeIoTimeout);
                await FrameCodec.WriteAsync(connection, responseJson, writeTimeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception)
            {
                // The client receives structured errors for valid envelopes. Malformed envelopes are dropped.
            }
            finally
            {
                // Guarantee stop cancellation once committed even if the client disconnects before reading the reply.
                if (commitStop)
                {
                    _stopSource.Cancel();
                }
            }
        }
        finally
        {
            ReleasePipeInstance(connection);
        }
    }

    /// <summary>
    /// Validates and executes status, stop, or bridge-relay requests with stable error mapping.
    /// </summary>
    /// <param name="request">The deserialized daemon request envelope.</param>
    /// <param name="cancellationToken">Cancels bridge relay work.</param>
    private async Task<DaemonResponse> HandleRequestAsync(DaemonRequest request, CancellationToken cancellationToken)
    {
        if (request.ProtocolVersion != DaemonProtocol.Version)
        {
            return ResourceFailure(
                request,
                ErrorCodes.ProtocolMismatch,
                "Transport.DaemonProtocolMismatch", request.ProtocolVersion, DaemonProtocol.Version);
        }

        if (string.IsNullOrWhiteSpace(request.RequestId))
        {
            return ResourceFailure(request, ErrorCodes.InvalidRequest, "Transport.DaemonRequestIdRequired");
        }

        var bridgeConnected = false;
        try
        {
            switch (request.Method)
            {
                case DaemonProtocol.Status:
                    return Success(request, JsonSerializer.Serialize(CreateStatus(), JsonOptions));

                case DaemonProtocol.Stop:
                    return Success(request, JsonSerializer.Serialize(new DaemonStopResult { WasRunning = true }, JsonOptions));

                case DaemonProtocol.ConfigureShutdown:
                    lock (_shutdownSettingsLock)
                    {
                        var settings = _configStore.ConfigureDaemonShutdown(ReadPayload<ConfigureDaemonShutdownRequest>(request));
                        _activity.Configure(settings);
                        return Success(request, JsonSerializer.Serialize(settings, JsonOptions));
                    }

                case DaemonProtocol.Relay:
                    ValidateBridgeRequest(request.PayloadJson);
                    using (var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                    {
                        timeoutSource.CancelAfter(_bridgeTimeout);
                        var responseJson = await NamedPipeFrameClient.ExchangeAsync(
                            PipeNames.ForCurrentUser(),
                            request.PayloadJson,
                            timeoutSource.Token,
                            onConnected: () => bridgeConnected = true,
                            connectTimeout: _bridgeConnectTimeout).ConfigureAwait(false);
                        return Success(request, responseJson);
                    }

                case DaemonProtocol.HttpServiceStatus:
                    return Success(request, JsonSerializer.Serialize(_httpService.GetStatus(), JsonOptions));

                case DaemonProtocol.ApplyHttpStartup:
                    ReadPayload<EmptyRequest>(request);
                    return Success(request, JsonSerializer.Serialize(
                        await _httpService.ApplyStartupAsync(cancellationToken).ConfigureAwait(false), JsonOptions));

                case DaemonProtocol.ConfigureHttpService:
                    return Success(
                        request,
                        JsonSerializer.Serialize(
                            await _httpService.ConfigureAsync(
                                ReadPayload<ConfigureHttpServiceRequest>(request),
                                cancellationToken).ConfigureAwait(false),
                            JsonOptions));

                case DaemonProtocol.EnableHttpService:
                    return Success(
                        request,
                        JsonSerializer.Serialize(
                            await _httpService.EnableAsync(
                                ReadPayload<SetHttpServiceEnabledRequest>(request).Confirm,
                                cancellationToken).ConfigureAwait(false),
                            JsonOptions));

                case DaemonProtocol.DisableHttpService:
                    return Success(
                        request,
                        JsonSerializer.Serialize(
                            await _httpService.DisableAsync(
                                ReadPayload<SetHttpServiceEnabledRequest>(request).Confirm,
                                cancellationToken).ConfigureAwait(false),
                            JsonOptions));

                case DaemonProtocol.ListHttpClients:
                    return Success(request, JsonSerializer.Serialize(_httpService.ListClients(), JsonOptions));

                case DaemonProtocol.AuthorizeHttpClient:
                    return Success(
                        request,
                        JsonSerializer.Serialize(
                            _httpService.AuthorizeClient(ReadPayload<AuthorizeHttpClientRequest>(request)),
                            JsonOptions));

                case DaemonProtocol.DeauthorizeHttpClient:
                    return Success(
                        request,
                        JsonSerializer.Serialize(
                            _httpService.DeauthorizeClient(ReadPayload<DeauthorizeHttpClientRequest>(request)),
                            JsonOptions));

                case DaemonProtocol.ListHttpConnections:
                    return Success(request, JsonSerializer.Serialize(_httpService.ListConnections(), JsonOptions));

                case DaemonProtocol.DisconnectHttpConnection:
                    return Success(
                        request,
                        JsonSerializer.Serialize(
                            _httpService.Disconnect(ReadPayload<DisconnectHttpConnectionRequest>(request)),
                            JsonOptions));

                default:
                    return ResourceFailure(request, ErrorCodes.InvalidRequest, "Transport.UnknownDaemonMethod", request.Method);
            }
        }
        catch (HttpAdministrationException exception)
        {
            return Error(request, exception.Code, exception.Message, exception);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return bridgeConnected
                ? ResourceFailure(request, ErrorCodes.Timeout, "Transport.BridgeTimeout")
                : ResourceFailure(request, ErrorCodes.Unavailable, "Transport.BridgeUnavailable");
        }
        catch (TimeoutException)
        {
            return bridgeConnected
                ? ResourceFailure(request, ErrorCodes.Timeout, "Transport.BridgeTimeout")
                : ResourceFailure(request, ErrorCodes.Unavailable, "Transport.BridgeUnavailable");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return ResourceFailure(
                request,
                ErrorCodes.Unavailable,
                "Transport.BridgeUnavailable");
        }
        catch (RelayedProtocolMismatchException exception)
        {
            return ResourceFailure(
                request,
                ErrorCodes.ProtocolMismatch,
                "HostErrors.DaemonServer.ValidateBridgeRequest.BridgeProtocolVersionIsUnsupportedExpected",
                exception.ReceivedVersion,
                exception.ExpectedVersion);
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            return Error(request, ErrorCodes.InvalidRequest, exception.Message, exception);
        }
        catch (Exception exception)
        {
            return Error(request, ErrorCodes.Internal, exception.Message, exception);
        }
    }

    private static T ReadPayload<T>(DaemonRequest request)
    {
        return JsonSerializer.Deserialize<T>(request.PayloadJson, JsonOptions)
            ?? throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.DaemonServer.ReadPayload.ThePayloadForIsInvalid", request.Method)), "HostErrors.DaemonServer.ReadPayload.ThePayloadForIsInvalid", request.Method);
    }

    /// <summary>
    /// Verifies a relayed payload is a complete current-protocol bridge request.
    /// </summary>
    /// <param name="requestJson">The serialized bridge request envelope.</param>
    private static void ValidateBridgeRequest(string requestJson)
    {
        var request = JsonSerializer.Deserialize<BridgeRequest>(requestJson, JsonOptions)
            ?? throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.DaemonServer.ValidateBridgeRequest.TheRelayedBridgeRequestIsInvalid")), "HostErrors.DaemonServer.ValidateBridgeRequest.TheRelayedBridgeRequestIsInvalid");
        if (request.ProtocolVersion != ProtocolConstants.Version)
        {
            throw new RelayedProtocolMismatchException(request.ProtocolVersion, ProtocolConstants.Version);
        }

        if (string.IsNullOrWhiteSpace(request.RequestId) || string.IsNullOrWhiteSpace(request.Operation))
        {
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.DaemonServer.ValidateBridgeRequest.TheRelayedBridgeRequestIsMissing")), "HostErrors.DaemonServer.ValidateBridgeRequest.TheRelayedBridgeRequestIsMissing");
        }
    }

    /// <summary>
    /// Captures the daemon's process identity, start time, pipe, and informational host version.
    /// </summary>
    private DaemonStatus CreateStatus()
    {
        var status = new DaemonStatus
        {
            Running = true,
            ProcessId = Environment.ProcessId,
            StartedAtUtc = _startedAtUtc.ToString("O"),
            PipeName = _pipeName,
            HostVersion = CachedHostVersion,
            Capabilities = new[] { DaemonProtocol.ManagedHttpCapability, DaemonProtocol.ShutdownCapability },
            HttpService = _httpService.GetStatus()
        };
        _activity.PopulateStatus(status);
        return status;
    }

    private static string ResolveHostVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "unknown";
    }

    private sealed class RelayedProtocolMismatchException(int receivedVersion, int expectedVersion) : Exception
    {
        public int ReceivedVersion { get; } = receivedVersion;
        public int ExpectedVersion { get; } = expectedVersion;
    }

    /// <summary>
    /// Coordinates native pipe instance lifetime with recovery creation so FirstPipeInstance is enforced
    /// whenever zero live server pipe handles remain.
    /// </summary>
    private NamedPipeServerStream CreatePipeCoordinated()
    {
        lock (_pipeInstanceLock)
        {
            var pipe = CreatePipe(firstInstance: _livePipeInstances == 0);
            _livePipeInstances++;
            return pipe;
        }
    }

    private void ReleasePipeInstance(NamedPipeServerStream? pipe)
    {
        if (pipe is null)
        {
            return;
        }

        // Dispose the native handle and decrement the live counter atomically under _pipeInstanceLock
        // so recovery creation can never observe a stale non-zero count after the last handle closes.
        lock (_pipeInstanceLock)
        {
            try
            {
                pipe.Dispose();
            }
            finally
            {
                if (_livePipeInstances > 0)
                {
                    _livePipeInstances--;
                }
            }
        }
    }

    private bool HasNoLivePipeInstances()
    {
        lock (_pipeInstanceLock)
        {
            return _livePipeInstances == 0;
        }
    }

    /// <summary>
    /// Creates an asynchronous client pipe owned by and restricted strictly to the current Windows user account SID.
    /// </summary>
    /// <param name="firstInstance">Requires first-instance creation so a squatted pipe fails closed instead of inheriting foreign ACLs.</param>
    private NamedPipeServerStream CreatePipe(bool firstInstance)
    {
        var options = PipeOptions.Asynchronous | (firstInstance ? PipeOptions.FirstPipeInstance : PipeOptions.None);
        if (OperatingSystem.IsWindows() && _pipeSecurity is not null)
        {
            return NamedPipeServerStreamAcl.Create(
                _pipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                options,
                64 * 1024,
                64 * 1024,
                _pipeSecurity);
        }

        return new NamedPipeServerStream(
            _pipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            options | PipeOptions.CurrentUserOnly,
            64 * 1024,
            64 * 1024);
    }

    [SupportedOSPlatform("windows")]
    internal static PipeSecurity CreateCurrentUserPipeSecurity()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var userSid = identity.User
            ?? throw new InvalidOperationException("The current Windows user SID is unavailable.");
        var security = new PipeSecurity();
        security.SetOwner(userSid);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(
            userSid,
            PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
            AccessControlType.Allow));
        return security;
    }

    /// <summary>
    /// Acquires a first-instance pipe that prevents multiple daemons for the same user.
    /// </summary>
    private NamedPipeServerStream CreateOwnershipPipe()
    {
        return DaemonOwnership.TryAcquire(_pipeName)
            ?? throw ResourceErrors.Attach(new InvalidOperationException(ResourceText.English("HostErrors.DaemonServer.CreateOwnershipPipe.DaemonOwnershipIsUnavailableAnotherDaemon")), "HostErrors.DaemonServer.CreateOwnershipPipe.DaemonOwnershipIsUnavailableAnotherDaemon");
    }

    private static DaemonResponse Success(DaemonRequest request, string payloadJson)
    {
        return new DaemonResponse
        {
            RequestId = request.RequestId,
            Success = true,
            PayloadJson = payloadJson
        };
    }

    private static DaemonResponse Error(DaemonRequest request, string code, string message, Exception? source = null)
    {
        var error = new BridgeError { Code = code, Message = message };
        if (source is not null) ResourceErrors.Apply(error, source);
        return new DaemonResponse
        {
            RequestId = request.RequestId,
            Success = false,
            Error = error
        };
    }

    private static DaemonResponse ResourceFailure(DaemonRequest request, string code, string key, params object?[] args)
    {
        var response = Error(request, code, ResourceText.English(key, args));
        ResourceErrors.Apply(response.Error!, key, args);
        return response;
    }
}
