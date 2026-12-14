// Persists daemon lifetime settings using the existing current-user atomic configuration transaction.
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal sealed partial class ConfigStore
{
    public DaemonShutdownSettings GetDaemonShutdown() => ReadConsistently(DaemonShutdownFromConfiguration);

    /// <summary>Saves supplied lifetime preferences without changing listener state or credentials.</summary>
    /// <param name="request">The shutdown policy and/or idle timeout to replace.</param>
    public DaemonShutdownSettings ConfigureDaemonShutdown(ConfigureDaemonShutdownRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Mode is null && !request.IdleTimeoutMinutes.HasValue)
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.ConfigureDaemonShutdown.SpecifyAShutdownModeOrIdle")), "HostErrors.ConfigStore.ConfigureDaemonShutdown.SpecifyAShutdownModeOrIdle");
        using (ConfigFileLock.Acquire(ConfigPath))
        {
            var configuration = GetOrCreateUnsafe();
            if (request.Mode is not null) configuration.DaemonShutdownMode = request.Mode;
            if (request.IdleTimeoutMinutes.HasValue) configuration.DaemonIdleTimeoutMinutes = request.IdleTimeoutMinutes.Value;
            return DaemonShutdownFromConfiguration(SaveUnsafe(configuration));
        }
    }

    private static DaemonShutdownSettings DaemonShutdownFromConfiguration(HostConfiguration configuration) => new()
    {
        Mode = configuration.DaemonShutdownMode,
        IdleTimeoutMinutes = configuration.DaemonIdleTimeoutMinutes
    };

    private static void ValidateDaemonShutdown(HostConfiguration configuration)
    {
        if (!DaemonShutdownModes.IsValid(configuration.DaemonShutdownMode))
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.ValidateDaemonShutdown.DaemonShutdownModeMustBeNever")), "HostErrors.ConfigStore.ValidateDaemonShutdown.DaemonShutdownModeMustBeNever");
        if (configuration.DaemonIdleTimeoutMinutes is < 1 or > DaemonShutdownModes.MaximumIdleMinutes)
            throw ResourceErrors.Attach(new InvalidDataException(ResourceText.English("HostErrors.ConfigStore.ValidateDaemonShutdown.DaemonIdleTimeoutMustBeBetween", DaemonShutdownModes.MaximumIdleMinutes)), "HostErrors.ConfigStore.ValidateDaemonShutdown.DaemonIdleTimeoutMustBeBetween", DaemonShutdownModes.MaximumIdleMinutes);
    }
}
