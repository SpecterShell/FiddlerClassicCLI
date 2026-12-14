// Defines the optional idle-shutdown policy independently of HTTP listener preferences.
namespace FiddlerClassicCLI.Protocol;

public static class DaemonShutdownModes
{
    public const string Never = "never";
    public const string Idle = "idle";
    public const int DefaultIdleMinutes = 30;
    public const int MaximumIdleMinutes = 10080;

    public static bool IsValid(string? mode) => mode is Never or Idle;
}

public sealed class DaemonShutdownSettings
{
    public string Mode { get; set; } = DaemonShutdownModes.Never;
    public int IdleTimeoutMinutes { get; set; } = DaemonShutdownModes.DefaultIdleMinutes;
}

public sealed class ConfigureDaemonShutdownRequest
{
    public string? Mode { get; set; }
    public int? IdleTimeoutMinutes { get; set; }
}
