// Starts, discovers, controls, and relays requests through the per-user CLI daemon.
using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Daemon;

internal sealed partial class DaemonClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        AllowDuplicateProperties = false,
        NumberHandling = JsonNumberHandling.Strict,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _executablePath;
    private readonly string _pipeName;
    private readonly TimeSpan _startTimeout;
    private readonly TimeSpan _requestTimeout;

    public DaemonClient()
        : this(
            Environment.ProcessPath ?? throw ResourceErrors.Attach(new InvalidOperationException(ResourceText.English("HostErrors.DaemonClient.Initialize.TheCurrentExecutablePathIsUnavailable")), "HostErrors.DaemonClient.Initialize.TheCurrentExecutablePathIsUnavailable"),
            DaemonPipeNames.ForCurrentUser(),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(75))
    {
    }

    /// <summary>
    /// Creates a daemon client with explicit process, pipe, startup, and request settings.
    /// </summary>
    /// <param name="executablePath">The host executable used to spawn the hidden daemon.</param>
    /// <param name="pipeName">The current-user daemon pipe name.</param>
    /// <param name="startTimeout">The maximum time to wait for startup or shutdown.</param>
    /// <param name="requestTimeout">The maximum time for normal daemon requests.</param>
    internal DaemonClient(
        string executablePath,
        string pipeName,
        TimeSpan startTimeout,
        TimeSpan requestTimeout)
    {
        _executablePath = executablePath;
        _pipeName = pipeName;
        _startTimeout = startTimeout;
        _requestTimeout = requestTimeout;
    }

    /// <summary>
    /// Reuses a healthy daemon or starts a hidden process and waits until its status endpoint responds.
    /// </summary>
    /// <param name="cancellationToken">Cancels discovery, process startup polling, and delays.</param>
    public async Task<DaemonStatus> EnsureStartedAsync(CancellationToken cancellationToken = default)
    {
        var existing = await TryGetStatusAsync(cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            return existing;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _executablePath,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = ResolveDaemonWorkingDirectory(_executablePath)
        };
        startInfo.ArgumentList.Add("daemon");
        startInfo.ArgumentList.Add("run");

        using var process = Process.Start(startInfo)
            ?? throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.Unavailable, ResourceText.English("HostErrors.DaemonClient.EnsureStartedAsync.CouldNotStartTheFiddlerClassic")), "HostErrors.DaemonClient.EnsureStartedAsync.CouldNotStartTheFiddlerClassic");
        var deadline = DateTime.UtcNow + _startTimeout;
        int? childExitCode = null;
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DaemonStatus? status = null;
            var confirmedAbsent = false;
            try
            {
                status = await TryGetStatusAsync(cancellationToken).ConfigureAwait(false);
                confirmedAbsent = status is null;
            }
            catch (DaemonClientException exception) when (exception.Code == ErrorCodes.Timeout)
            {
                // The child can hold ownership while initializing its listener. Keep waiting within
                // the startup deadline. This never permits offline work or a second process launch.
            }
            if (status is not null)
            {
                return status;
            }

            if (process.HasExited)
            {
                childExitCode = process.ExitCode;
                if (confirmedAbsent)
                {
                    // The launched child exited and no competing daemon holds ownership; fail promptly.
                    break;
                }
            }

            await Task.Delay(50, cancellationToken).ConfigureAwait(false);
        }

        var key = childExitCode.HasValue ? "Transport.DaemonStartExited" : "Transport.DaemonStartTimeout";
        var arguments = childExitCode.HasValue ? new object?[] { childExitCode.Value } : Array.Empty<object?>();
        throw ResourceErrors.Attach(new DaemonClientException(
            childExitCode.HasValue ? ErrorCodes.Unavailable : ErrorCodes.Timeout,
            ResourceText.English(key, arguments)), key, arguments);
    }

    /// <summary>
    /// Returns null only when no control connection was established and daemon ownership is available.
    /// A connected, busy, inaccessible, or unresponsive peer remains an error and prevents offline fallback.
    /// </summary>
    /// <param name="cancellationToken">Cancels the status exchange.</param>
    public async Task<DaemonStatus?> TryGetStatusAsync(CancellationToken cancellationToken = default)
    {
        var (status, ownership) = await TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        ownership?.Dispose();
        return status;
    }

    /// <summary>
    /// Probes the running daemon, or acquires exclusive offline ownership without a release-and-reacquire gap
    /// when no control connection could be established.
    /// </summary>
    /// <param name="cancellationToken">Cancels the status exchange.</param>
    internal async Task<(DaemonStatus? Status, IDisposable? OfflineOwnership)> TryGetStatusOrAcquireOfflineAsync(
        CancellationToken cancellationToken = default)
    {
        var connected = false;
        try
        {
            var status = await SendAsync<DaemonStatus>(
                DaemonProtocol.Status,
                "{}",
                TimeSpan.FromMilliseconds(500),
                cancellationToken,
                onConnected: () => connected = true).ConfigureAwait(false);
            return (status, null);
        }
        catch (DaemonClientException exception) when (!connected && exception.Code is ErrorCodes.Timeout or ErrorCodes.Unavailable)
        {
            // Retry briefly for transient contention between concurrent offline CLI invocations while
            // still returning Timeout quickly when a busy daemon holds ownership without a control listener.
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var ownership = DaemonOwnership.TryAcquire(_pipeName);
                if (ownership is not null)
                {
                    return (null, ownership);
                }

                if (attempt < 2)
                {
                    await Task.Delay(25, cancellationToken).ConfigureAwait(false);
                }
            }

            throw;
        }
    }

    /// <summary>Prevents daemon startup for the complete offline read or configuration transaction.</summary>
    internal IDisposable AcquireOfflineAccess()
    {
        return DaemonOwnership.TryAcquire(_pipeName)
            ?? throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.Unavailable,
                ResourceText.English("HostErrors.DaemonClient.AcquireOfflineAccess.DaemonOwnershipIsUnavailableItMay")), "HostErrors.DaemonClient.AcquireOfflineAccess.DaemonOwnershipIsUnavailableItMay");
    }

    /// <summary>
    /// Requests an orderly shutdown and waits until the daemon releases its ownership pipe.
    /// </summary>
    /// <param name="cancellationToken">Cancels status checks, the stop request, and polling delays.</param>
    public async Task<DaemonStopResult> StopAsync(CancellationToken cancellationToken = default)
    {
        if (await TryGetStatusAsync(cancellationToken).ConfigureAwait(false) is null)
        {
            return new DaemonStopResult { WasRunning = false };
        }

        await SendAsync<DaemonStopResult>(
            DaemonProtocol.Stop,
            "{}",
            _requestTimeout,
            cancellationToken).ConfigureAwait(false);

        var deadline = DateTime.UtcNow + _startTimeout;
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var ownership = DaemonOwnership.TryAcquire(_pipeName);
            if (ownership is not null)
            {
                return new DaemonStopResult { WasRunning = true };
            }

            await Task.Delay(50, cancellationToken).ConfigureAwait(false);
        }

        throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.Timeout, ResourceText.English("HostErrors.DaemonClient.StopAsync.TimedOutStoppingTheFiddlerClassic")), "HostErrors.DaemonClient.StopAsync.TimedOutStoppingTheFiddlerClassic");
    }

    /// <summary>
    /// Relays one complete bridge request envelope through the daemon, starting it lazily only if no daemon pipe was reached.
    /// </summary>
    /// <param name="bridgeRequestJson">The serialized versioned bridge request.</param>
    /// <param name="cancellationToken">Cancels daemon startup or the relay exchange.</param>
    public async Task<string> RelayAsync(string bridgeRequestJson, CancellationToken cancellationToken = default)
    {
        var connected = false;
        try
        {
            return await SendAsync<string>(
                DaemonProtocol.Relay,
                bridgeRequestJson,
                _requestTimeout,
                cancellationToken,
                onConnected: () => connected = true,
                connectTimeout: TimeSpan.FromMilliseconds(500)).ConfigureAwait(false);
        }
        catch (DaemonClientException exception) when (!connected && exception.Code is ErrorCodes.Timeout or ErrorCodes.Unavailable)
        {
            // No daemon pipe was reached; start or await the daemon, then relay once without replaying connected calls.
        }

        await EnsureStartedAsync(cancellationToken).ConfigureAwait(false);
        return await SendAsync<string>(
            DaemonProtocol.Relay,
            bridgeRequestJson,
            _requestTimeout,
            cancellationToken).ConfigureAwait(false);
    }

    public Task<HttpServiceStatus> GetHttpServiceStatusAsync(CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<EmptyRequest, HttpServiceStatus>(
            DaemonProtocol.HttpServiceStatus,
            new EmptyRequest(),
            cancellationToken);
    }

    public Task<HttpServiceStatus> ConfigureHttpServiceAsync(
        ConfigureHttpServiceRequest request,
        CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<ConfigureHttpServiceRequest, HttpServiceStatus>(
            DaemonProtocol.ConfigureHttpService,
            request,
            cancellationToken);
    }

    public Task<HttpServiceStatus> ApplyHttpStartupAsync(CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<EmptyRequest, HttpServiceStatus>(
            DaemonProtocol.ApplyHttpStartup, new EmptyRequest(), cancellationToken);
    }

    public Task<HttpServiceStatus> EnableHttpServiceAsync(
        bool confirm,
        CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<SetHttpServiceEnabledRequest, HttpServiceStatus>(
            DaemonProtocol.EnableHttpService,
            new SetHttpServiceEnabledRequest { Confirm = confirm },
            cancellationToken);
    }

    public Task<HttpServiceStatus> DisableHttpServiceAsync(
        bool confirm,
        CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<SetHttpServiceEnabledRequest, HttpServiceStatus>(
            DaemonProtocol.DisableHttpService,
            new SetHttpServiceEnabledRequest { Confirm = confirm },
            cancellationToken);
    }

    public Task<ListHttpClientsResponse> ListHttpClientsAsync(CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<EmptyRequest, ListHttpClientsResponse>(
            DaemonProtocol.ListHttpClients,
            new EmptyRequest(),
            cancellationToken);
    }

    public Task<AuthorizeHttpClientResponse> AuthorizeHttpClientAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<AuthorizeHttpClientRequest, AuthorizeHttpClientResponse>(
            DaemonProtocol.AuthorizeHttpClient,
            new AuthorizeHttpClientRequest { Name = name },
            cancellationToken);
    }

    public Task<DeauthorizeHttpClientResponse> DeauthorizeHttpClientAsync(
        string clientId,
        bool confirm,
        CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<DeauthorizeHttpClientRequest, DeauthorizeHttpClientResponse>(
            DaemonProtocol.DeauthorizeHttpClient,
            new DeauthorizeHttpClientRequest { ClientId = clientId, Confirm = confirm },
            cancellationToken);
    }

    public Task<ListHttpConnectionsResponse> ListHttpConnectionsAsync(CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<EmptyRequest, ListHttpConnectionsResponse>(
            DaemonProtocol.ListHttpConnections,
            new EmptyRequest(),
            cancellationToken);
    }

    public Task<DisconnectHttpConnectionResponse> DisconnectHttpConnectionAsync(
        string connectionId,
        bool confirm,
        CancellationToken cancellationToken = default)
    {
        return SendManagedHttpAsync<DisconnectHttpConnectionRequest, DisconnectHttpConnectionResponse>(
            DaemonProtocol.DisconnectHttpConnection,
            new DisconnectHttpConnectionRequest { ConnectionId = connectionId, Confirm = confirm },
            cancellationToken);
    }

    internal Task<TResponse> SendManagedHttpVerifiedAsync<TRequest, TResponse>(
        DaemonStatus status,
        string method,
        TRequest request,
        CancellationToken cancellationToken)
    {
        if (status.Capabilities is null
            || !status.Capabilities.Contains(DaemonProtocol.ManagedHttpCapability, StringComparer.Ordinal))
        {
            throw ResourceErrors.Attach(new DaemonClientException(
                ErrorCodes.ProtocolMismatch,
                ResourceText.English("HostErrors.DaemonClient.SendManagedHttpAsync.TheRunningCLIDaemonDoesNot")), "HostErrors.DaemonClient.SendManagedHttpAsync.TheRunningCLIDaemonDoesNot");
        }

        return SendAsync<TResponse>(
            method,
            JsonSerializer.Serialize(request, JsonOptions),
            _requestTimeout,
            cancellationToken);
    }

    private async Task<TResponse> SendManagedHttpAsync<TRequest, TResponse>(
        string method,
        TRequest request,
        CancellationToken cancellationToken)
    {
        var status = await TryGetStatusAsync(cancellationToken).ConfigureAwait(false)
            ?? throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.Unavailable, ResourceText.English("HostErrors.DaemonClient.SendManagedHttpAsync.TheFiddlerClassicCLIDaemonIs")), "HostErrors.DaemonClient.SendManagedHttpAsync.TheFiddlerClassicCLIDaemonIs");
        return await SendManagedHttpVerifiedAsync<TRequest, TResponse>(status, method, request, cancellationToken)
            .ConfigureAwait(false);
    }

    private static string ResolveDaemonWorkingDirectory(string executablePath)
    {
        var directory = Path.GetDirectoryName(executablePath);
        return !string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory)
            ? directory
            : AppContext.BaseDirectory;
    }

    /// <summary>
    /// Exchanges one correlated daemon request and validates its protocol, identity, and result envelope.
    /// </summary>
    /// <typeparam name="T">The expected response payload type.</typeparam>
    /// <param name="method">The daemon protocol method.</param>
    /// <param name="payloadJson">The serialized method payload.</param>
    /// <param name="timeout">The operation-specific timeout.</param>
    /// <param name="cancellationToken">Cancels the named-pipe exchange.</param>
    /// <param name="onConnected">Records successful connection for stopped-daemon detection.</param>
    /// <param name="connectTimeout">Optional bounded connection timeout independent of the overall operation deadline.</param>
    private async Task<T> SendAsync<T>(
        string method,
        string payloadJson,
        TimeSpan timeout,
        CancellationToken cancellationToken,
        Action? onConnected = null,
        TimeSpan? connectTimeout = null)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var request = new DaemonRequest
        {
            RequestId = requestId,
            Method = method,
            PayloadJson = payloadJson
        };

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        var effectiveConnectTimeout = connectTimeout.HasValue && connectTimeout.Value < timeout
            ? connectTimeout
            : (TimeSpan?)null;
        try
        {
            var responseJson = await NamedPipeFrameClient.ExchangeAsync(
                _pipeName,
                JsonSerializer.Serialize(request, JsonOptions),
                timeoutSource.Token,
                onConnected,
                effectiveConnectTimeout).ConfigureAwait(false);
            var response = JsonSerializer.Deserialize<DaemonResponse>(responseJson, JsonOptions)
                ?? throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnInvalid")), "HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnInvalid");

            if (response.ProtocolVersion != DaemonProtocol.Version)
            {
                throw ResourceErrors.Attach(new DaemonClientException(
                    ErrorCodes.ProtocolMismatch,
                    ResourceText.English("HostErrors.DaemonClient.SendAsync.CLIDaemonProtocolVersionIsUnsupported", response.ProtocolVersion, DaemonProtocol.Version)), "HostErrors.DaemonClient.SendAsync.CLIDaemonProtocolVersionIsUnsupported", response.ProtocolVersion, DaemonProtocol.Version);
            }

            if (!string.Equals(response.RequestId, requestId, StringComparison.Ordinal))
            {
                throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.DaemonClient.SendAsync.TheCLIDaemonResponseDidNot")), "HostErrors.DaemonClient.SendAsync.TheCLIDaemonResponseDidNot");
            }

            if (!response.Success)
            {
                throw ResourceErrors.From(response.Error, new DaemonClientException(
                    response.Error?.Code ?? ErrorCodes.Internal,
                    response.Error?.Message ?? ResourceText.English("Transport.DaemonOperationFailed")));
            }

            if (response.PayloadJson is null)
            {
                throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnEmpty")), "HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnEmpty");
            }

            if (typeof(T) == typeof(string))
            {
                return (T)(object)response.PayloadJson;
            }

            var payload = JsonSerializer.Deserialize<T>(response.PayloadJson, JsonOptions)
                ?? throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnEmpty")), "HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnEmpty");
            if (payload is DaemonStatus daemonStatus && daemonStatus.Capabilities is null)
            {
                throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnInvalid")), "HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnInvalid");
            }

            return payload;
        }
        catch (DaemonClientException)
        {
            throw;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.Timeout, ResourceText.English("HostErrors.DaemonClient.SendAsync.TimedOutWaitingForTheFiddler"), exception), "HostErrors.DaemonClient.SendAsync.TimedOutWaitingForTheFiddler");
        }
        catch (TimeoutException exception)
        {
            throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.Timeout, ResourceText.English("HostErrors.DaemonClient.SendAsync.TimedOutWaitingForTheFiddler"), exception), "HostErrors.DaemonClient.SendAsync.TimedOutWaitingForTheFiddler");
        }
        catch (Exception exception) when (exception is JsonException or InvalidDataException)
        {
            var wrapped = ResourceErrors.Attach(new DaemonClientException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnInvalid"),
                exception), "HostErrors.DaemonClient.SendAsync.TheCLIDaemonReturnedAnInvalid");
            ResourceErrors.Copy(exception, wrapped);
            throw wrapped;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            var wrapped = ResourceErrors.Attach(new DaemonClientException(
                ErrorCodes.Unavailable,
                ResourceText.English("HostErrors.DaemonClient.SendAsync.TheFiddlerClassicCLIDaemonIs"),
                exception), "HostErrors.DaemonClient.SendAsync.TheFiddlerClassicCLIDaemonIs");
            ResourceErrors.Copy(exception, wrapped);
            throw wrapped;
        }
    }
}

internal sealed class DaemonClientException : Exception
{
    public DaemonClientException(string code, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Code = code;
    }

    public string Code { get; }
}
