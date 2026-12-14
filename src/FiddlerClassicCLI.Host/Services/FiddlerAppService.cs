// Implements explicit, confirmed Fiddler application lifecycle without bridge IPC or forced termination.
using FiddlerClassicCLI.Localization;
using System.ComponentModel;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal sealed class FiddlerAppService
{
    private readonly IFiddlerAppPlatform _platform;

    /// <summary>Uses the Windows backend by default. Tests supply process leases with no native side effects.</summary>
    /// <param name="platform">Optional installation and process operations.</param>
    public FiddlerAppService(IFiddlerAppPlatform? platform = null)
    {
        if (platform is null)
        {
            if (!OperatingSystem.IsWindows())
            {
                throw ResourceErrors.Attach(new PlatformNotSupportedException(ResourceText.English("HostErrors.FiddlerAppService.Initialize.FiddlerApplicationCommandsRequireWindows")), "HostErrors.FiddlerAppService.Initialize.FiddlerApplicationCommandsRequireWindows");
            }
            platform = new WindowsFiddlerAppPlatform();
        }
        _platform = platform;
    }

    public FiddlerAppDetection Detect(string? executablePath = null)
    {
        var installations = FindInstallations(executablePath);
        var processes = _platform.GetProcesses();
        try
        {
            return new(installations, processes.Select(process => process.Info).ToArray());
        }
        finally
        {
            DisposeProcesses(processes);
        }
    }

    /// <summary>Starts Fiddler only if no target is running. A successful launch does not imply bridge readiness.</summary>
    /// <param name="executablePath">An optional exact installation path. Shell commands are not accepted.</param>
    /// <param name="cancellationToken">Checked before any process is launched.</param>
    public FiddlerAppResult Open(string? executablePath, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var ownership = _platform.AcquireOperation();
        var installations = FindInstallations(executablePath);
        var processes = _platform.GetProcesses();
        try
        {
            var target = SelectProcess(processes, null);
            if (target is not null)
            {
                RequireSupported(target.Info);
                RequireMatchingPath(target.Info, executablePath, installations);
                return new("open", false, true, target.Info.ProcessId, target.Info.ExecutablePath);
            }
            return Start("open", RequireInstallation(installations), cancellationToken);
        }
        finally
        {
            DisposeProcesses(processes);
        }
    }

    /// <summary>Requests a normal close and optionally launches the same executable after verified exit.</summary>
    /// <param name="restart">Whether to reopen the target after it exits.</param>
    /// <param name="processId">Optional exact current-user process selection.</param>
    /// <param name="executablePath">Optional restart installation, mutually exclusive with processId.</param>
    /// <param name="timeoutSeconds">One to sixty seconds to wait for exit.</param>
    /// <param name="confirmed">Explicit permission to close Fiddler and risk unsaved captures.</param>
    /// <param name="cancellationToken">Cancels waiting without killing Fiddler or starting a replacement.</param>
    public async Task<FiddlerAppResult> CloseAsync(bool restart, int? processId, string? executablePath,
        int timeoutSeconds, bool confirmed, CancellationToken cancellationToken)
    {
        if (timeoutSeconds is < 1 or > 60 || processId is <= 0 ||
            (executablePath is not null && (!restart || processId.HasValue)))
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.FiddlerAppService.CloseAsync.UseATimeoutOfSecondsAnd")), "HostErrors.FiddlerAppService.CloseAsync.UseATimeoutOfSecondsAnd");
        }
        if (!confirmed)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.ConfirmationRequired, ResourceText.English("HostErrors.FiddlerAppService.CloseAsync.ClosingOrRestartingFiddlerRequiresConfirmation")), "HostErrors.FiddlerAppService.CloseAsync.ClosingOrRestartingFiddlerRequiresConfirmation");
        }
        cancellationToken.ThrowIfCancellationRequested();
        using var ownership = _platform.AcquireOperation();
        var processes = _platform.GetProcesses();
        try
        {
            var target = SelectProcess(processes, processId);
            var action = restart ? "restart" : "close";
            if (target is null)
            {
                return restart
                    ? Start(action, RequireInstallation(FindInstallations(executablePath)), cancellationToken)
                    : new(action, false, false, null, null);
            }

            RequireSupported(target.Info);
            // Validate the relaunch file before closing so a missing executable or mismatched
            // path leaves the running instance intact.
            var installation = restart ? RequireInstallation(FindInstallations(executablePath ?? target.Info.ExecutablePath)) : null;
            if (installation is not null)
            {
                RequireMatchingPath(target.Info, installation.ExecutablePath, [installation]);
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (!target.HasExited && !target.CloseMainWindow() && !target.HasExited)
            {
                throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Conflict,
                    ResourceText.English("HostErrors.FiddlerAppService.CloseAsync.FiddlerCannotAcceptANormalClose")), "HostErrors.FiddlerAppService.CloseAsync.FiddlerCannotAcceptANormalClose");
            }
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
            try
            {
                await target.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Timeout,
                    ResourceText.English("HostErrors.FiddlerAppService.CloseAsync.FiddlerHasNotExitedSaveOr")), "HostErrors.FiddlerAppService.CloseAsync.FiddlerHasNotExitedSaveOr");
            }

            return restart ? Start(action, installation!, cancellationToken)
                : new(action, true, false, target.Info.ProcessId, target.Info.ExecutablePath);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Unavailable,
                ResourceText.English("HostErrors.FiddlerAppService.CloseAsync.FiddlerCouldNotCompleteTheLifecycle"), exception), "HostErrors.FiddlerAppService.CloseAsync.FiddlerCouldNotCompleteTheLifecycle");
        }
        finally
        {
            DisposeProcesses(processes);
        }
    }

    private IReadOnlyList<FiddlerInstallation> FindInstallations(string? path)
    {
        try
        {
            return _platform.FindInstallations(path);
        }
        catch (ArgumentException exception)
        {
            throw new BridgeClientException(ErrorCodes.InvalidRequest, exception.Message, exception);
        }
    }

    private static FiddlerInstallation RequireInstallation(IReadOnlyList<FiddlerInstallation> installations)
    {
        if (installations.Count == 0)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Unavailable,
                ResourceText.English("HostErrors.FiddlerAppService.RequireInstallation.FiddlerClassicWasNotFoundInstall")), "HostErrors.FiddlerAppService.RequireInstallation.FiddlerClassicWasNotFoundInstall");
        }
        return installations.FirstOrDefault(installation => installation.Supported)
            ?? throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.FiddlerAppService.RequireInstallation.OnlyFiddlerClassicXAndX")), "HostErrors.FiddlerAppService.RequireInstallation.OnlyFiddlerClassicXAndX");
    }

    private static IFiddlerAppProcess? SelectProcess(IReadOnlyList<IFiddlerAppProcess> processes, int? processId)
    {
        if (processId.HasValue)
        {
            return processes.SingleOrDefault(process => process.Info.ProcessId == processId.Value)
                ?? throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.NotFound, ResourceText.English("HostErrors.FiddlerAppService.SelectProcess.ThePIDIsNotAnAccessible")), "HostErrors.FiddlerAppService.SelectProcess.ThePIDIsNotAnAccessible");
        }
        if (processes.Count > 1)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Conflict,
                ResourceText.English("HostErrors.FiddlerAppService.SelectProcess.MoreThanOneFiddlerProcessIs")), "HostErrors.FiddlerAppService.SelectProcess.MoreThanOneFiddlerProcessIs");
        }
        return processes.SingleOrDefault();
    }

    private static void RequireSupported(FiddlerAppProcessInfo process)
    {
        if (!process.Supported)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.FiddlerAppService.RequireSupported.TheRunningExecutableCouldNotBe")), "HostErrors.FiddlerAppService.RequireSupported.TheRunningExecutableCouldNotBe");
        }
    }

    private static void RequireMatchingPath(FiddlerAppProcessInfo process, string? requestedPath,
        IReadOnlyList<FiddlerInstallation> installations)
    {
        if (requestedPath is not null && !string.Equals(process.ExecutablePath,
            RequireInstallation(installations).ExecutablePath, StringComparison.OrdinalIgnoreCase))
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Conflict, ResourceText.English("HostErrors.FiddlerAppService.RequireMatchingPath.ADifferentFiddlerInstallationIsRunning")), "HostErrors.FiddlerAppService.RequireMatchingPath.ADifferentFiddlerInstallationIsRunning");
        }
    }

    private FiddlerAppResult Start(string action, FiddlerInstallation installation, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            return new(action, true, true, _platform.Start(installation.ExecutablePath), installation.ExecutablePath);
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Unavailable,
                ResourceText.English("HostErrors.FiddlerAppService.Start.WindowsCouldNotLaunchFiddlerCheck"), exception), "HostErrors.FiddlerAppService.Start.WindowsCouldNotLaunchFiddlerCheck");
        }
    }

    private static void DisposeProcesses(IReadOnlyList<IFiddlerAppProcess> processes)
    {
        foreach (var process in processes)
        {
            process.Dispose();
        }
    }
}
