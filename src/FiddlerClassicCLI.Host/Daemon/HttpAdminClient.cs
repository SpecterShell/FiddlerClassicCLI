// Provides managed HTTP administration through the daemon with safe offline configuration fallback.
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Daemon;

internal sealed class HttpAdminClient
{
    private readonly DaemonClient _daemonClient;
    private readonly ConfigStore _configStore;

    public HttpAdminClient(DaemonClient daemonClient, ConfigStore configStore)
    {
        _daemonClient = daemonClient;
        _configStore = configStore;
    }

    public async Task<HttpServiceStatus> GetServiceStatusAsync(CancellationToken cancellationToken)
    {
        var (daemon, ownership) = await _daemonClient.TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (daemon is null)
            {
                return HttpEndpointResolver.FromConfiguration(_configStore.GetOrCreate());
            }
        }

        if (!SupportsManagedHttp(daemon))
        {
            var status = HttpEndpointResolver.FromConfiguration(_configStore.GetOrCreate());
            status.LastError = ResourceText.English("Transport.DaemonRestartRequired");
            status.LastErrorInfo = new BridgeError { Code = ErrorCodes.ProtocolMismatch, Message = status.LastError };
            ResourceErrors.Apply(status.LastErrorInfo, "Transport.DaemonRestartRequired");
            return status;
        }

        return daemon.HttpService
            ?? await _daemonClient.SendManagedHttpVerifiedAsync<EmptyRequest, HttpServiceStatus>(
                daemon, DaemonProtocol.HttpServiceStatus, new EmptyRequest(), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Updates listener settings through the daemon or under exclusive offline ownership.</summary>
    /// <param name="request">The settings to change and any explicit security acknowledgment.</param>
    /// <param name="cancellationToken">Cancels daemon discovery and the configuration exchange.</param>
    public async Task<HttpServiceStatus> ConfigureServiceAsync(
        ConfigureHttpServiceRequest request,
        CancellationToken cancellationToken)
    {
        var (daemon, ownership) = await _daemonClient.TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (daemon is null)
            {
                return HttpEndpointResolver.FromConfiguration(_configStore.ConfigureHttpService(request));
            }
        }

        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<ConfigureHttpServiceRequest, HttpServiceStatus>(
            daemon,
            DaemonProtocol.ConfigureHttpService,
            request,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<HttpServiceStatus> EnableServiceAsync(bool confirm, CancellationToken cancellationToken)
    {
        var daemon = await _daemonClient.EnsureStartedAsync(cancellationToken).ConfigureAwait(false);
        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<SetHttpServiceEnabledRequest, HttpServiceStatus>(
            daemon,
            DaemonProtocol.EnableHttpService,
            new SetHttpServiceEnabledRequest { Confirm = confirm },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<HttpServiceStatus> DisableServiceAsync(bool confirm, CancellationToken cancellationToken)
    {
        var (daemon, ownership) = await _daemonClient.TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (daemon is null)
            {
                return HttpEndpointResolver.FromConfiguration(_configStore.SetHttpServiceEnabled(false));
            }
        }

        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<SetHttpServiceEnabledRequest, HttpServiceStatus>(
            daemon,
            DaemonProtocol.DisableHttpService,
            new SetHttpServiceEnabledRequest { Confirm = confirm },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<ListHttpClientsResponse> ListClientsAsync(CancellationToken cancellationToken)
    {
        var (daemon, ownership) = await _daemonClient.TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (daemon is null)
            {
                return ClientsFromConfiguration(_configStore.GetOrCreate());
            }
        }

        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<EmptyRequest, ListHttpClientsResponse>(
            daemon, DaemonProtocol.ListHttpClients, new EmptyRequest(), cancellationToken).ConfigureAwait(false);
    }

    public async Task<AuthorizeHttpClientResponse> AuthorizeClientAsync(
        string name,
        CancellationToken cancellationToken)
    {
        var (daemon, ownership) = await _daemonClient.TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (daemon is null)
            {
                var secret = _configStore.AuthorizeClient(name);
                return new AuthorizeHttpClientResponse
                {
                    Client = ToClient(secret.Client),
                    Token = secret.Token
                };
            }
        }

        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<AuthorizeHttpClientRequest, AuthorizeHttpClientResponse>(
            daemon,
            DaemonProtocol.AuthorizeHttpClient,
            new AuthorizeHttpClientRequest { Name = name },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<DeauthorizeHttpClientResponse> DeauthorizeClientAsync(
        string clientId,
        bool confirm,
        CancellationToken cancellationToken)
    {
        if (!confirm)
        {
            throw ResourceErrors.Attach(new HttpAdministrationException(
                ErrorCodes.ConfirmationRequired,
                ResourceText.English("HostErrors.HttpAdminClient.DeauthorizeClientAsync.DeauthorizingAnHTTPClientRequiresExplicit")), "HostErrors.HttpAdminClient.DeauthorizeClientAsync.DeauthorizingAnHTTPClientRequiresExplicit");
        }

        var (daemon, ownership) = await _daemonClient.TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (daemon is null)
            {
                var result = _configStore.DeauthorizeClient(clientId);
                return new DeauthorizeHttpClientResponse
                {
                    ClientId = result.ClientId,
                    DefaultTokenRotated = result.DefaultTokenRotated
                };
            }
        }

        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<DeauthorizeHttpClientRequest, DeauthorizeHttpClientResponse>(
            daemon,
            DaemonProtocol.DeauthorizeHttpClient,
            new DeauthorizeHttpClientRequest { ClientId = clientId, Confirm = confirm },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<ListHttpConnectionsResponse> ListConnectionsAsync(CancellationToken cancellationToken)
    {
        var (daemon, ownership) = await _daemonClient.TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (daemon is null)
            {
                return new ListHttpConnectionsResponse();
            }
        }

        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<EmptyRequest, ListHttpConnectionsResponse>(
            daemon, DaemonProtocol.ListHttpConnections, new EmptyRequest(), cancellationToken).ConfigureAwait(false);
    }

    public async Task<DisconnectHttpConnectionResponse> DisconnectAsync(
        string connectionId,
        bool confirm,
        CancellationToken cancellationToken)
    {
        var daemon = await _daemonClient.TryGetStatusAsync(cancellationToken).ConfigureAwait(false)
            ?? throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.NotFound, ResourceText.English("HostErrors.HttpAdminClient.DisconnectAsync.NoManagedMCPHTTPConnectionsAre")), "HostErrors.HttpAdminClient.DisconnectAsync.NoManagedMCPHTTPConnectionsAre");
        EnsureManagedHttp(daemon);
        return await _daemonClient.SendManagedHttpVerifiedAsync<DisconnectHttpConnectionRequest, DisconnectHttpConnectionResponse>(
            daemon,
            DaemonProtocol.DisconnectHttpConnection,
            new DisconnectHttpConnectionRequest { ConnectionId = connectionId, Confirm = confirm },
            cancellationToken).ConfigureAwait(false);
    }

    private static bool SupportsManagedHttp(DaemonStatus status)
    {
        return status.Capabilities is not null
            && status.Capabilities.Contains(DaemonProtocol.ManagedHttpCapability, StringComparer.Ordinal);
    }

    private static void EnsureManagedHttp(DaemonStatus status)
    {
        if (!SupportsManagedHttp(status))
        {
            throw ResourceErrors.Attach(new DaemonClientException(
                ErrorCodes.ProtocolMismatch,
                ResourceText.English("HostErrors.HttpAdminClient.EnsureManagedHttp.TheRunningCLIDaemonDoesNot")), "HostErrors.HttpAdminClient.EnsureManagedHttp.TheRunningCLIDaemonDoesNot");
        }
    }

    private static ListHttpClientsResponse ClientsFromConfiguration(HostConfiguration configuration)
    {
        var clients = new List<AuthorizedHttpClientDto>
        {
            new()
            {
                ClientId = HttpClientIds.Default,
                Name = "Default CLI token",
                IsDefault = true,
                CreatedAtUtc = configuration.HttpDefaultTokenCreatedAtUtc
            }
        };
        clients.AddRange(configuration.AuthorizedHttpClients.Select(ToClient));
        return new ListHttpClientsResponse { Clients = clients };
    }

    private static AuthorizedHttpClientDto ToClient(AuthorizedHttpClientConfiguration client)
    {
        return new AuthorizedHttpClientDto
        {
            ClientId = client.ClientId,
            Name = client.Name,
            CreatedAtUtc = client.CreatedAtUtc
        };
    }
}
