// Configures lifetime policy through a capable daemon or under exclusive offline ownership.
using FiddlerClassicCLI.Localization;
using System.Text.Json;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Daemon;

internal sealed partial class DaemonClient
{
    public async Task<DaemonStatus> GetStatusAsync(ConfigStore configStore, CancellationToken cancellationToken)
    {
        var (status, ownership) = await TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (status is not null) return status;
            return new DaemonStatus { PipeName = _pipeName, Shutdown = configStore.GetDaemonShutdown() };
        }
    }

    /// <summary>Changes lifetime preferences without starting a stopped daemon or writing around an unresponsive one.</summary>
    /// <param name="configStore">The configuration used only while exclusive offline ownership is held.</param>
    /// <param name="request">Supplied settings to persist and apply.</param>
    /// <param name="cancellationToken">Cancels status and configuration exchanges.</param>
    public async Task<DaemonShutdownSettings> ConfigureShutdownAsync(ConfigStore configStore,
        ConfigureDaemonShutdownRequest request, CancellationToken cancellationToken)
    {
        var (status, ownership) = await TryGetStatusOrAcquireOfflineAsync(cancellationToken).ConfigureAwait(false);
        using (ownership)
        {
            if (status is null)
            {
                try { return configStore.ConfigureDaemonShutdown(request); }
                catch (InvalidDataException exception)
                {
                    var wrapped = new DaemonClientException(ErrorCodes.InvalidRequest, exception.Message, exception);
                    ResourceErrors.Copy(exception, wrapped);
                    throw wrapped;
                }
            }
        }

        if (status.Capabilities is null
            || !status.Capabilities.Contains(DaemonProtocol.ShutdownCapability, StringComparer.Ordinal))
            throw ResourceErrors.Attach(new DaemonClientException(ErrorCodes.ProtocolMismatch,
                ResourceText.English("HostErrors.DaemonClient.ConfigureShutdownAsync.TheRunningDaemonDoesNotSupport")), "HostErrors.DaemonClient.ConfigureShutdownAsync.TheRunningDaemonDoesNotSupport");
        return await SendAsync<DaemonShutdownSettings>(DaemonProtocol.ConfigureShutdown,
            JsonSerializer.Serialize(request, JsonOptions), _requestTimeout, cancellationToken).ConfigureAwait(false);
    }
}
