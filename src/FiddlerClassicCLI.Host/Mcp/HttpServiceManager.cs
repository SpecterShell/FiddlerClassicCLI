// Owns the daemon-managed MCP HTTP listener, credentials, and active connections.
using FiddlerClassicCLI.Localization;
using System.Net;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Mcp;

internal sealed class HttpServiceManager : IAsyncDisposable
{
    private readonly ConfigStore _configStore;
    private readonly HttpCredentialManager _credentials;
    private readonly Func<HttpInterfaceAddressDto[]> _readInterfaces;
    private readonly Func<IDisposable?>? _beginActivity;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ActiveListener? _listener;
    private HttpConnectionRegistry? _startingConnections;
    private BridgeError? _lastError;

    // Keep the applied transport settings and connection registry together so status reads observe one consistent state.
    private sealed record ActiveListener(ManagedHttpServer Server, HttpConnectionRegistry Connections,
        string BindMode, string[] BindAddresses, int Port, string AuthenticationMode);

    public HttpServiceManager(ConfigStore configStore, Func<HttpInterfaceAddressDto[]>? readInterfaces = null,
        Func<IDisposable?>? beginActivity = null)
    {
        _configStore = configStore;
        _credentials = new HttpCredentialManager(configStore);
        _readInterfaces = readInterfaces ?? (() => HttpEndpointResolver.ReadInterfaceAddresses());
        _beginActivity = beginActivity;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await ApplyStartupAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Applies startup policy once per daemon startup or explicit extension initialization.</summary>
    /// <param name="cancellationToken">Cancels listener changes and preserves caller cancellation.</param>
    /// <returns>Listener state, including a bind error if the configured endpoints are unavailable.</returns>
    public async Task<HttpServiceStatus> ApplyStartupAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var configuration = _configStore.ApplyHttpStartup();
            try
            {
                if (configuration.HttpServiceEnabled)
                    await StartUnsafeAsync(configuration, cancellationToken).ConfigureAwait(false);
                else
                    await StopUnsafeAsync().ConfigureAwait(false);
                Volatile.Write(ref _lastError, null);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                SetLastError(exception);
            }
            return CreateStatus(configuration);
        }
        finally
        {
            _gate.Release();
        }
    }

    public HttpServiceStatus GetStatus()
    {
        var configuration = _configStore.GetOrCreate();
        return CreateStatus(configuration);
    }

    public async Task<HttpServiceStatus> ConfigureAsync(
        ConfigureHttpServiceRequest request,
        CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_listener is not null && (request.BindMode is not null || request.BindAddresses is not null
                || request.Port.HasValue || request.AuthenticationMode is not null))
                throw ResourceErrors.Attach(new HttpAdministrationException(ErrorCodes.Conflict,
                    ResourceText.English("HostErrors.HttpServiceManager.ConfigureAsync.DisableTheManagedMCPHTTPService")), "HostErrors.HttpServiceManager.ConfigureAsync.DisableTheManagedMCPHTTPService");
            var configuration = _configStore.ConfigureHttpService(request);
            // A startup-only edit does not retry a failed listener or resolve its bind error.
            if (!configuration.HttpServiceEnabled) Volatile.Write(ref _lastError, null);
            return CreateStatus(configuration);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<HttpServiceStatus> EnableAsync(bool confirmRemote, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var configuration = _configStore.SetHttpServiceEnabled(true, confirmRemote);
            if (_listener is null)
            {
                try
                {
                    await StartUnsafeAsync(configuration, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    SetLastError(exception);
                    var error = ResourceErrors.Attach(new HttpAdministrationException(
                        ErrorCodes.Unavailable,
                        ResourceText.English("HostErrors.HttpServiceManager.EnableAsync.TheManagedMCPHTTPServiceCould", exception.Message),
                        exception), "HostErrors.HttpServiceManager.EnableAsync.TheManagedMCPHTTPServiceCould", exception.Message);
                    // An owned validation failure already supplies actionable localized guidance.
                    // Native socket errors retain the outer service caption and original detail.
                    ResourceErrors.Copy(exception, error);
                    throw error;
                }
            }

            return CreateStatus(configuration);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<HttpServiceStatus> DisableAsync(bool confirmConnections, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var activeConnections = _listener?.Connections;
            if (activeConnections is not null && activeConnections.Count > 0 && !confirmConnections)
            {
                throw ResourceErrors.Attach(new HttpAdministrationException(
                    ErrorCodes.ConfirmationRequired,
                    ResourceText.English("HostErrors.HttpServiceManager.DisableAsync.DisablingTheManagedMCPHTTPService")), "HostErrors.HttpServiceManager.DisableAsync.DisablingTheManagedMCPHTTPService");
            }

            var configuration = _configStore.SetHttpServiceEnabled(false);
            await StopUnsafeAsync().ConfigureAwait(false);
            Volatile.Write(ref _lastError, null);
            return CreateStatus(configuration);
        }
        finally
        {
            _gate.Release();
        }
    }

    public ListHttpClientsResponse ListClients()
    {
        var configuration = _configStore.GetOrCreate();
        var clients = new List<AuthorizedHttpClientDto>
        {
            CreateClient(
                HttpClientIds.Default,
                "Default CLI token",
                isDefault: true,
                configuration.HttpDefaultTokenCreatedAtUtc)
        };
        clients.AddRange(configuration.AuthorizedHttpClients.Select(client =>
            CreateClient(client.ClientId, client.Name, isDefault: false, client.CreatedAtUtc)));
        return new ListHttpClientsResponse { Clients = clients };
    }

    public AuthorizeHttpClientResponse AuthorizeClient(AuthorizeHttpClientRequest request)
    {
        var secret = _configStore.AuthorizeClient(request.Name);
        _credentials.Reload();
        return new AuthorizeHttpClientResponse
        {
            Client = CreateClient(
                secret.Client.ClientId,
                secret.Client.Name,
                isDefault: false,
                secret.Client.CreatedAtUtc),
            Token = secret.Token
        };
    }

    public DeauthorizeHttpClientResponse DeauthorizeClient(DeauthorizeHttpClientRequest request)
    {
        if (!request.Confirm)
        {
            throw ResourceErrors.Attach(new HttpAdministrationException(
                ErrorCodes.ConfirmationRequired,
                ResourceText.English("HostErrors.HttpServiceManager.DeauthorizeClient.DeauthorizingAnHTTPClientRequiresExplicit")), "HostErrors.HttpServiceManager.DeauthorizeClient.DeauthorizingAnHTTPClientRequiresExplicit");
        }

        var deauthorized = _configStore.DeauthorizeClient(request.ClientId);
        _credentials.Reload();
        var disconnected = DisconnectClientAcrossRegistries(deauthorized.ClientId);
        return new DeauthorizeHttpClientResponse
        {
            ClientId = deauthorized.ClientId,
            DefaultTokenRotated = deauthorized.DefaultTokenRotated,
            DisconnectedConnectionCount = disconnected
        };
    }

    public ListHttpConnectionsResponse ListConnections()
    {
        var connections = Volatile.Read(ref _listener)?.Connections;
        return connections is null ? new ListHttpConnectionsResponse() : connections.List();
    }

    public DisconnectHttpConnectionResponse Disconnect(DisconnectHttpConnectionRequest request)
    {
        if (!request.Confirm)
        {
            throw ResourceErrors.Attach(new HttpAdministrationException(
                ErrorCodes.ConfirmationRequired,
                ResourceText.English("HostErrors.HttpServiceManager.Disconnect.DisconnectingAnHTTPConnectionRequiresExplicit")), "HostErrors.HttpServiceManager.Disconnect.DisconnectingAnHTTPConnectionRequiresExplicit");
        }

        var disconnected = DisconnectConnectionAcrossRegistries(request.ConnectionId);
        if (!disconnected)
        {
            throw ResourceErrors.Attach(new HttpAdministrationException(
                ErrorCodes.NotFound,
                ResourceText.English("HostErrors.HttpServiceManager.Disconnect.HTTPConnectionWasNotFound", request.ConnectionId)), "HostErrors.HttpServiceManager.Disconnect.HTTPConnectionWasNotFound", request.ConnectionId);
        }

        return new DisconnectHttpConnectionResponse
        {
            ConnectionId = request.ConnectionId,
            Disconnected = true
        };
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await StopUnsafeAsync().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    private async Task StartUnsafeAsync(HostConfiguration configuration, CancellationToken cancellationToken)
    {
        if (_listener is not null)
        {
            return;
        }

        HttpListenerSettings.Validate(configuration);
        ConfigStore.ValidatePort(configuration.HttpPort);
        var connections = new HttpConnectionRegistry();
        var addresses = HttpListenerSettings.GetAddresses(configuration);
        if (configuration.HttpBindMode == HttpBindModes.Selected)
        {
            var available = new HashSet<string>(_readInterfaces().Select(item => item.Address), StringComparer.Ordinal);
            var missing = configuration.HttpBindAddresses.Where(address => !available.Contains(address)).ToArray();
            if (missing.Length != 0)
                throw ResourceErrors.Attach(new HttpAdministrationException(ErrorCodes.Unavailable,
                    ResourceText.English("HostErrors.HttpServiceManager.StartUnsafeAsync.SelectedIPvAddressesAreUnavailableDisable", string.Join(", ", missing))), "HostErrors.HttpServiceManager.StartUnsafeAsync.SelectedIPvAddressesAreUnavailableDisable", string.Join(", ", missing));
        }

        // Expose the in-progress registry before Kestrel begins accepting sockets so concurrent
        // deauthorization or disconnect commands cannot miss early connections.
        Volatile.Write(ref _startingConnections, connections);
        try
        {
            var server = await McpHost.StartHttpAsync(
                addresses,
                configuration.HttpPort,
                _credentials,
                connections,
                cancellationToken,
                authenticationMode: configuration.HttpAuthenticationMode,
                beginActivity: _beginActivity).ConfigureAwait(false);
            Volatile.Write(ref _listener, new ActiveListener(server, connections, configuration.HttpBindMode,
                configuration.HttpBindAddresses.ToArray(), configuration.HttpPort, configuration.HttpAuthenticationMode));
            Volatile.Write(ref _lastError, null);
        }
        finally
        {
            Volatile.Write(ref _startingConnections, null);
        }
    }

    private async Task StopUnsafeAsync()
    {
        var listener = _listener;
        if (listener is null)
        {
            return;
        }

        try
        {
            await listener.Server.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            Volatile.Write(ref _listener, null);
        }
    }

    internal int DisconnectClientAcrossRegistries(string clientId)
    {
        // Read _startingConnections before _listener (opposite of publisher write order:
        // write _listener, then clear _startingConnections) so handoff can never miss a registry.
        var starting = Volatile.Read(ref _startingConnections);
        var active = Volatile.Read(ref _listener)?.Connections;
        var disconnected = starting?.DisconnectClient(clientId) ?? 0;
        if (active is not null && !ReferenceEquals(active, starting))
        {
            disconnected += active.DisconnectClient(clientId);
        }

        return disconnected;
    }

    internal bool DisconnectConnectionAcrossRegistries(string connectionId)
    {
        var starting = Volatile.Read(ref _startingConnections);
        var active = Volatile.Read(ref _listener)?.Connections;
        if (starting is not null && starting.Disconnect(connectionId))
        {
            return true;
        }

        return active is not null
            && !ReferenceEquals(active, starting)
            && active.Disconnect(connectionId);
    }

    private void SetLastError(Exception exception)
    {
        var error = new BridgeError { Code = ErrorCodes.Unavailable, Message = exception.Message };
        ResourceErrors.Apply(error, exception);
        Volatile.Write(ref _lastError, error);
    }

    private HttpServiceStatus CreateStatus(HostConfiguration configuration)
    {
        var listener = Volatile.Read(ref _listener);
        if (listener is not null)
        {
            configuration = new HostConfiguration
            {
                HttpServiceEnabled = configuration.HttpServiceEnabled,
                HttpStartupMode = configuration.HttpStartupMode,
                HttpBindMode = listener.BindMode,
                HttpBindAddresses = listener.BindAddresses,
                HttpPort = listener.Port,
                HttpAuthenticationMode = listener.AuthenticationMode
            };
        }
        var error = Volatile.Read(ref _lastError);
        var connectionCount = listener?.Connections.Count ?? 0;
        var status = HttpEndpointResolver.FromConfiguration(configuration, listener is not null, connectionCount, error?.Message);
        status.LastErrorInfo = error;
        return status;
    }

    private AuthorizedHttpClientDto CreateClient(
        string clientId,
        string name,
        bool isDefault,
        string createdAtUtc)
    {
        var connections = Volatile.Read(ref _listener)?.Connections;
        return new AuthorizedHttpClientDto
        {
            ClientId = clientId,
            Name = name,
            IsDefault = isDefault,
            CreatedAtUtc = createdAtUtc,
            LastSeenAtUtc = _credentials.GetLastSeen(clientId)?.ToString("O"),
            ActiveConnectionCount = connections?.CountForClient(clientId) ?? 0
        };
    }
}
