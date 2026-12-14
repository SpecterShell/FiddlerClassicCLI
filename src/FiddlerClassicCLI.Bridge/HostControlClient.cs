// Starts the configured host daemon and exchanges managed HTTP control requests over its user-only pipe.
using FiddlerClassicCLI.Localization;
using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Web.Script.Serialization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal enum HostStartResult
{
    Started,
    Reused
}

internal sealed class PanelStatusSnapshot
{
    public PanelStatusSnapshot(
        DaemonStatus? daemon,
        Exception? daemonError,
        HttpServiceStatus? service,
        Exception? serviceError)
    {
        Daemon = daemon;
        DaemonError = daemonError;
        Service = service;
        ServiceError = serviceError;
    }

    public DaemonStatus? Daemon { get; }
    public Exception? DaemonError { get; }
    public HttpServiceStatus? Service { get; }
    public Exception? ServiceError { get; }
}

internal interface IHostControlClient
{
    string PipeName { get; }
    HostLaunchRecord? ReadLaunchRecord();
    Task<HostStartResult> EnsureStartedAsync(CancellationToken cancellationToken);
    Task<DaemonStatus> GetDaemonStatusAsync(CancellationToken cancellationToken);
    Task<PanelStatusSnapshot> GetPanelStatusAsync(CancellationToken cancellationToken);
    Task<DaemonStopResult> StopDaemonAsync(CancellationToken cancellationToken);
    Task<DaemonShutdownSettings> ConfigureShutdownAsync(ConfigureDaemonShutdownRequest request, CancellationToken cancellationToken);
    Task<HttpServiceStatus> GetServiceStatusAsync(CancellationToken cancellationToken);
    Task<HttpServiceStatus> ConfigureServiceAsync(ConfigureHttpServiceRequest request, CancellationToken cancellationToken);
    Task<HttpServiceStatus> ApplyStartupAsync(CancellationToken cancellationToken);
    Task<HttpServiceStatus> EnableServiceAsync(bool confirm, CancellationToken cancellationToken);
    Task<HttpServiceStatus> DisableServiceAsync(bool confirm, CancellationToken cancellationToken);
    Task<ListHttpClientsResponse> ListClientsAsync(CancellationToken cancellationToken);
    Task<AuthorizeHttpClientResponse> AuthorizeClientAsync(string name, CancellationToken cancellationToken);
    Task<DeauthorizeHttpClientResponse> DeauthorizeClientAsync(string clientId, CancellationToken cancellationToken);
    Task<ListHttpConnectionsResponse> ListConnectionsAsync(CancellationToken cancellationToken);
    Task<DisconnectHttpConnectionResponse> DisconnectAsync(string connectionId, CancellationToken cancellationToken);
}

internal sealed partial class HostControlClient : IHostControlClient
{
    private const int ConnectTimeoutMilliseconds = 1000;
    internal const int MaxLaunchRecordBytes = 16 * 1024;
    private readonly string _pipeName;
    private readonly TimeSpan _requestTimeout;

    public string PipeName => _pipeName;

    public HostControlClient()
        : this(DaemonPipeNames.ForCurrentUser(), TimeSpan.FromSeconds(10))
    {
    }

    /// <summary>Creates a control client with an isolated pipe and exchange deadline.</summary>
    /// <param name="pipeName">The daemon control pipe to connect to.</param>
    /// <param name="requestTimeout">Bounds connection, request writing, and response reading together.</param>
    internal HostControlClient(string pipeName, TimeSpan requestTimeout)
    {
        _pipeName = pipeName;
        _requestTimeout = requestTimeout;
    }

    private static JavaScriptSerializer CreateSerializer() => new JavaScriptSerializer
    {
        MaxJsonLength = ProtocolConstants.MaxFrameBytes,
        RecursionLimit = 64
    };

    public HostLaunchRecord? ReadLaunchRecord()
    {
        return ReadLaunchRecord(LaunchRecordPath());
    }

    /// <summary>
    /// Reads and deserializes a launch record from a bounded UTF-8 file stream, returning null on invalid or oversized input.
    /// </summary>
    /// <param name="path">The path to the launch record JSON file.</param>
    internal static HostLaunchRecord? ReadLaunchRecord(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > MaxLaunchRecordBytes)
            {
                return null;
            }

            var buffer = new byte[MaxLaunchRecordBytes + 1];
            var totalRead = 0;
            while (totalRead < buffer.Length)
            {
                var read = stream.Read(buffer, totalRead, buffer.Length - totalRead);
                if (read == 0)
                {
                    break;
                }

                totalRead += read;
            }

            if (totalRead > MaxLaunchRecordBytes)
            {
                return null;
            }

            using var reader = new StreamReader(
                new MemoryStream(buffer, 0, totalRead, writable: false),
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true);
            var text = reader.ReadToEnd();
            return CreateSerializer().Deserialize<HostLaunchRecord>(text);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Discovers or starts the daemon off the UI thread within ten seconds.</summary>
    /// <param name="cancellationToken">Cancels startup and all discovery requests on extension unload.</param>
    /// <returns>Whether the daemon was already available or a startup request was needed.</returns>
    public async Task<HostStartResult> EnsureStartedAsync(CancellationToken cancellationToken)
    {
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            try
            {
                return await Task.Run(() => EnsureStartedCoreAsync(timeout.Token), timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && timeout.IsCancellationRequested)
            {
                throw ResourceErrors.Attach(new TimeoutException(ResourceText.English("BridgeErrors.HostControlClient.EnsureStartedAsync.TimedOutStartingTheFiddlerClassic")), "BridgeErrors.HostControlClient.EnsureStartedAsync.TimedOutStartingTheFiddlerClassic");
            }
        }
    }

    private async Task<HostStartResult> EnsureStartedCoreAsync(CancellationToken cancellationToken)
    {
        var launch = RequireLaunchRecord(ReadLaunchRecord());
        var existing = await TryGetDaemonStatusAsync(cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            EnsureCapability(existing);
            return HostStartResult.Reused;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = launch.HostExecutablePath,
            Arguments = "daemon start",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden,
            WorkingDirectory = Path.GetDirectoryName(launch.HostExecutablePath)
        };
        using (var process = Process.Start(startInfo))
        {
            if (process is null)
            {
                throw ResourceErrors.Attach(new InvalidOperationException(ResourceText.English("BridgeErrors.HostControlClient.EnsureStartedCoreAsync.TheFiddlerClassicCLIDaemonCould")), "BridgeErrors.HostControlClient.EnsureStartedCoreAsync.TheFiddlerClassicCLIDaemonCould");
            }
        }

        for (var attempt = 0; attempt < 100; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var status = await TryGetDaemonStatusAsync(cancellationToken).ConfigureAwait(false);
            if (status is not null)
            {
                EnsureCapability(status);
                return HostStartResult.Started;
            }

            await Task.Delay(100, cancellationToken).ConfigureAwait(false);
        }

        throw ResourceErrors.Attach(new TimeoutException(ResourceText.English("BridgeErrors.HostControlClient.EnsureStartedCoreAsync.TimedOutStartingTheFiddlerClassic")), "BridgeErrors.HostControlClient.EnsureStartedCoreAsync.TimedOutStartingTheFiddlerClassic");
    }

    public async Task<HttpServiceStatus> GetServiceStatusAsync(CancellationToken cancellationToken)
    {
        var status = await GetDaemonStatusAsync(cancellationToken).ConfigureAwait(false);
        return ExtractServiceStatus(status);
    }

    /// <summary>
    /// Reads daemon status once for a panel refresh and validates managed-HTTP capability from that snapshot.
    /// </summary>
    /// <param name="cancellationToken">Cancels the single status pipe exchange.</param>
    public async Task<PanelStatusSnapshot> GetPanelStatusAsync(CancellationToken cancellationToken)
    {
        DaemonStatus daemon;
        try
        {
            daemon = await GetDaemonStatusAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new PanelStatusSnapshot(null, exception, null, exception);
        }

        try
        {
            return new PanelStatusSnapshot(daemon, null, ExtractServiceStatus(daemon), null);
        }
        catch (Exception exception)
        {
            return new PanelStatusSnapshot(daemon, null, null, exception);
        }
    }

    private static HttpServiceStatus ExtractServiceStatus(DaemonStatus status)
    {
        EnsureCapability(status);
        return status.HttpService
            ?? throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("BridgeErrors.HostControlClient.GetServiceStatusAsync.TheCLIDaemonDidNotReturn")), "BridgeErrors.HostControlClient.GetServiceStatusAsync.TheCLIDaemonDidNotReturn");
    }

    public Task<DaemonStatus> GetDaemonStatusAsync(CancellationToken cancellationToken)
    {
        return SendAsync<EmptyRequest, DaemonStatus>(DaemonProtocol.Status, new EmptyRequest(), cancellationToken);
    }

    public Task<HttpServiceStatus> ConfigureServiceAsync(
        ConfigureHttpServiceRequest request,
        CancellationToken cancellationToken)
    {
        return SendManagedAsync<ConfigureHttpServiceRequest, HttpServiceStatus>(
            DaemonProtocol.ConfigureHttpService,
            request,
            cancellationToken);
    }

    public Task<HttpServiceStatus> ApplyStartupAsync(CancellationToken cancellationToken) =>
        SendManagedAsync<EmptyRequest, HttpServiceStatus>(DaemonProtocol.ApplyHttpStartup, new EmptyRequest(), cancellationToken);

    public Task<HttpServiceStatus> EnableServiceAsync(bool confirm, CancellationToken cancellationToken)
    {
        return SendManagedAsync<SetHttpServiceEnabledRequest, HttpServiceStatus>(
            DaemonProtocol.EnableHttpService,
            new SetHttpServiceEnabledRequest { Confirm = confirm },
            cancellationToken);
    }

    public Task<HttpServiceStatus> DisableServiceAsync(bool confirm, CancellationToken cancellationToken)
    {
        return SendManagedAsync<SetHttpServiceEnabledRequest, HttpServiceStatus>(
            DaemonProtocol.DisableHttpService,
            new SetHttpServiceEnabledRequest { Confirm = confirm },
            cancellationToken);
    }

    public Task<ListHttpClientsResponse> ListClientsAsync(CancellationToken cancellationToken)
    {
        return SendAsync<EmptyRequest, ListHttpClientsResponse>(
            DaemonProtocol.ListHttpClients,
            new EmptyRequest(),
            cancellationToken);
    }

    public Task<AuthorizeHttpClientResponse> AuthorizeClientAsync(string name, CancellationToken cancellationToken)
    {
        return SendManagedAsync<AuthorizeHttpClientRequest, AuthorizeHttpClientResponse>(
            DaemonProtocol.AuthorizeHttpClient,
            new AuthorizeHttpClientRequest { Name = name },
            cancellationToken);
    }

    public Task<DeauthorizeHttpClientResponse> DeauthorizeClientAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        return SendManagedAsync<DeauthorizeHttpClientRequest, DeauthorizeHttpClientResponse>(
            DaemonProtocol.DeauthorizeHttpClient,
            new DeauthorizeHttpClientRequest { ClientId = clientId, Confirm = true },
            cancellationToken);
    }

    public Task<ListHttpConnectionsResponse> ListConnectionsAsync(CancellationToken cancellationToken)
    {
        return SendAsync<EmptyRequest, ListHttpConnectionsResponse>(
            DaemonProtocol.ListHttpConnections,
            new EmptyRequest(),
            cancellationToken);
    }

    public Task<DisconnectHttpConnectionResponse> DisconnectAsync(
        string connectionId,
        CancellationToken cancellationToken)
    {
        return SendManagedAsync<DisconnectHttpConnectionRequest, DisconnectHttpConnectionResponse>(
            DaemonProtocol.DisconnectHttpConnection,
            new DisconnectHttpConnectionRequest { ConnectionId = connectionId, Confirm = true },
            cancellationToken);
    }

    /// <summary>Checks the current peer before sending settings that older daemons can silently ignore.</summary>
    /// <param name="method">The managed HTTP mutation to invoke after capability validation.</param>
    /// <param name="payload">The captured settings or explicitly confirmed operation.</param>
    /// <param name="cancellationToken">Cancels both discovery and the control exchange.</param>
    private async Task<TResponse> SendManagedAsync<TRequest, TResponse>(
        string method, TRequest payload, CancellationToken cancellationToken)
    {
        EnsureCapability(await GetDaemonStatusAsync(cancellationToken).ConfigureAwait(false));
        return await SendAsync<TRequest, TResponse>(method, payload, cancellationToken).ConfigureAwait(false);
    }

    private async Task<DaemonStatus?> TryGetDaemonStatusAsync(CancellationToken cancellationToken)
    {
        var connected = false;
        try
        {
            return await SendAsync<EmptyRequest, DaemonStatus>(
                DaemonProtocol.Status,
                new EmptyRequest(),
                cancellationToken,
                onConnected: () => connected = true).ConfigureAwait(false);
        }
        catch (TimeoutException) when (!connected)
        {
            return null;
        }
    }

    /// <summary>Exchanges one correlated control envelope within a single cancellable deadline.</summary>
    /// <param name="method">The daemon operation to invoke.</param>
    /// <param name="payload">The bounded operation parameters.</param>
    /// <param name="cancellationToken">Cancels the exchange without reporting a timeout.</param>
    /// <param name="onConnected">Records that an existing daemon was reached during discovery.</param>
    private async Task<TResponse> SendAsync<TRequest, TResponse>(
        string method,
        TRequest payload,
        CancellationToken cancellationToken,
        Action? onConnected = null)
    {
        var serializer = CreateSerializer();
        var request = new DaemonRequest
        {
            RequestId = Guid.NewGuid().ToString("N"),
            Method = method,
            PayloadJson = serializer.Serialize(payload)
        };
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        using (var pipe = new NamedPipeClientStream(
                   ".",
                   _pipeName,
                   PipeDirection.InOut,
                   PipeOptions.Asynchronous,
                   TokenImpersonationLevel.Anonymous))
        {
            timeout.CancelAfter(_requestTimeout);
            // Disposing also interrupts pending Framework pipe I/O that ignores cancellation after dispatch.
            using var abortOnCancellation = timeout.Token.Register(() => DisposePipeSafely(pipe));
            try
            {
                await pipe.ConnectAsync(ConnectTimeoutMilliseconds, timeout.Token).ConfigureAwait(false);
                VerifyPipeOwner(pipe);
                onConnected?.Invoke();
                await FrameCodec.WriteAsync(pipe, serializer.Serialize(request), timeout.Token).ConfigureAwait(false);
                var responseJson = await FrameCodec.ReadAsync(pipe, timeout.Token).ConfigureAwait(false)
                    ?? throw ResourceErrors.Attach(new IOException(ResourceText.English("BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonClosedTheControl")), "BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonClosedTheControl");
                var response = serializer.Deserialize<DaemonResponse>(responseJson)
                    ?? throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonReturnedAnInvalid")), "BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonReturnedAnInvalid");
                if (response.ProtocolVersion != DaemonProtocol.Version)
                {
                    throw ResourceErrors.Attach(new InvalidOperationException(
                        ResourceText.English("BridgeErrors.HostControlClient.SendAsync.CLIDaemonProtocolIsUnsupportedExpected", response.ProtocolVersion, DaemonProtocol.Version)), "BridgeErrors.HostControlClient.SendAsync.CLIDaemonProtocolIsUnsupportedExpected", response.ProtocolVersion, DaemonProtocol.Version);
                }

                if (!string.Equals(response.RequestId, request.RequestId, StringComparison.Ordinal))
                {
                    throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonResponseDidNot")), "BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonResponseDidNot");
                }

                if (!response.Success)
                {
                    throw ResourceErrors.From(response.Error, new InvalidOperationException(
                        response.Error?.Message ?? ResourceText.English("Transport.DaemonOperationFailed")));
                }

                timeout.Token.ThrowIfCancellationRequested();
                return serializer.Deserialize<TResponse>(response.PayloadJson)
                    ?? throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonReturnedAnEmpty")), "BridgeErrors.HostControlClient.SendAsync.TheCLIDaemonReturnedAnEmpty");
            }
            catch (Exception exception) when (timeout.IsCancellationRequested
                && exception is OperationCanceledException or IOException or ObjectDisposedException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw ResourceErrors.Attach(new TimeoutException(
                    ResourceText.English("BridgeErrors.HostControlClient.SendAsync.TimedOutWaitingForTheCLI"),
                    exception), "BridgeErrors.HostControlClient.SendAsync.TimedOutWaitingForTheCLI");
            }
        }
    }

    internal static void EnsureCapability(DaemonStatus status)
    {
        if (status.Capabilities?.Contains(DaemonProtocol.ManagedHttpCapability, StringComparer.Ordinal) != true)
        {
            throw ResourceErrors.Attach(new InvalidOperationException(
                ResourceText.English("Transport.DaemonCapability", status.HostVersion)),
                "Transport.DaemonCapability", status.HostVersion);
        }
    }

    /// <summary>
    /// Verifies that the connected daemon pipe is owned by the current Windows user account SID before sending any frame.
    /// </summary>
    /// <param name="pipe">The connected named-pipe client handle.</param>
    internal static void VerifyPipeOwner(NamedPipeClientStream pipe)
    {
        using var current = WindowsIdentity.GetCurrent();
        var userSid = current.User;
        if (userSid is null)
        {
            throw ResourceErrors.Attach(
                new UnauthorizedAccessException(ResourceText.English("BridgeErrors.HostControlClient.PipeOwnerMismatch")),
                "BridgeErrors.HostControlClient.PipeOwnerMismatch");
        }

        SecurityIdentifier? pipeOwner;
        try
        {
            pipeOwner = pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or InvalidOperationException or Win32Exception)
        {
            throw ResourceErrors.Attach(
                new UnauthorizedAccessException(ResourceText.English("BridgeErrors.HostControlClient.PipeOwnerMismatch"), exception),
                "BridgeErrors.HostControlClient.PipeOwnerMismatch");
        }

        if (!IsAllowedPipeOwner(pipeOwner, userSid))
        {
            throw ResourceErrors.Attach(
                new UnauthorizedAccessException(ResourceText.English("BridgeErrors.HostControlClient.PipeOwnerMismatch")),
                "BridgeErrors.HostControlClient.PipeOwnerMismatch");
        }
    }

    /// <summary>
    /// Requires an exact account-SID match with the current Windows user, rejecting shared group SIDs such as BUILTIN\Administrators.
    /// </summary>
    internal static bool IsAllowedPipeOwner(SecurityIdentifier? pipeOwner, SecurityIdentifier? currentUserSid)
    {
        return pipeOwner is not null
            && currentUserSid is not null
            && pipeOwner.Equals(currentUserSid);
    }

    internal static HostLaunchRecord RequireLaunchRecord(HostLaunchRecord? launch)
    {
        if (launch is null
            || !IsValidExecutablePath(launch.HostExecutablePath)
            || !File.Exists(launch.HostExecutablePath))
        {
            throw ResourceErrors.Attach(new InvalidOperationException(
                ResourceText.English("BridgeErrors.HostControlClient.RequireLaunchRecord.TheFiddlerClassicCLIHostWas")), "BridgeErrors.HostControlClient.RequireLaunchRecord.TheFiddlerClassicCLIHostWas");
        }

        return launch;
    }

    /// <summary>
    /// Validates that a launch-record executable path is a drive-qualified absolute <c>.exe</c> path,
    /// rejecting UNC shares, device paths, drive-relative paths, and non-executable extensions.
    /// </summary>
    internal static bool IsValidExecutablePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var value = path!;
        if (value.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0)
        {
            return false;
        }

        if (value.StartsWith(@"\\", StringComparison.Ordinal) || value.StartsWith("//", StringComparison.Ordinal))
        {
            return false;
        }

        if (value.Length < 4
            || !((value[0] >= 'A' && value[0] <= 'Z') || (value[0] >= 'a' && value[0] <= 'z'))
            || value[1] != ':'
            || (value[2] != '\\' && value[2] != '/'))
        {
            return false;
        }

        try
        {
            _ = Path.GetFullPath(value);
            return string.Equals(Path.GetExtension(value), ".exe", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    private static void DisposePipeSafely(NamedPipeClientStream pipe)
    {
        try
        {
            pipe.Dispose();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    private static string LaunchRecordPath()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FiddlerClassicCLI",
            "bridge-host.json");
    }
}
