// Uses the existing daemon stop contract and capability-checked idle policy updates.
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class HostControlClient
{
    public Task<DaemonStopResult> StopDaemonAsync(CancellationToken cancellationToken) =>
        SendAsync<EmptyRequest, DaemonStopResult>(DaemonProtocol.Stop, new EmptyRequest(), cancellationToken);

    public async Task<DaemonShutdownSettings> ConfigureShutdownAsync(
        ConfigureDaemonShutdownRequest request, CancellationToken cancellationToken)
    {
        var status = await GetDaemonStatusAsync(cancellationToken).ConfigureAwait(false);
        if (status.Capabilities?.Contains(DaemonProtocol.ShutdownCapability, StringComparer.Ordinal) != true)
            throw ResourceErrors.Attach(new InvalidOperationException(
                ResourceText.English("BridgeErrors.HostControlClient.ConfigureShutdownAsync.TheRunningDaemonDoesNotSupport")), "BridgeErrors.HostControlClient.ConfigureShutdownAsync.TheRunningDaemonDoesNotSupport");
        return await SendAsync<ConfigureDaemonShutdownRequest, DaemonShutdownSettings>(
            DaemonProtocol.ConfigureShutdown, request, cancellationToken).ConfigureAwait(false);
    }
}
