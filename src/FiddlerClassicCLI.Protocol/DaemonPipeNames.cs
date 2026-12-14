// Derives deterministic current-user pipe names for daemon communication and ownership.
using FiddlerClassicCLI.Localization;
namespace FiddlerClassicCLI.Protocol;

public static class DaemonPipeNames
{
    private const string OverrideVariable = "FIDDLER_CLASSIC_DAEMON_PIPE_NAME";

    private const int MaxOverrideLength = 200;
    private const int MaxDerivedDaemonLength = 210;

    /// <summary>
    /// Returns a validated test override or a daemon name derived from the current user's bridge pipe.
    /// </summary>
    public static string ForCurrentUser()
    {
        var overrideName = Environment.GetEnvironmentVariable(OverrideVariable);
        if (!string.IsNullOrWhiteSpace(overrideName))
        {
            Validate(overrideName, OverrideVariable, MaxOverrideLength);
            return overrideName;
        }

        return $"{PipeNames.ForCurrentUser()}.daemon.v{DaemonProtocol.Version}";
    }

    public static string OwnershipPipeName(string pipeName)
    {
        Validate(pipeName, nameof(pipeName), MaxDerivedDaemonLength);
        return $"{pipeName}.owner";
    }

    private static void Validate(string value, string source, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length > maxLength || value.Any(character =>
                !char.IsLetterOrDigit(character) && character != '.' && character != '_' && character != '-'))
        {
            throw ResourceErrors.Attach(new InvalidOperationException(
                ResourceText.English("Validation.DaemonPipeNames.Validate.MayContainOnlyLettersDigitsPeriods", source)), "Validation.DaemonPipeNames.Validate.MayContainOnlyLettersDigitsPeriods", source);
        }
    }
}
