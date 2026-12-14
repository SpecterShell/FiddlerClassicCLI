// Adds lifetime-policy configuration with the same offline ownership and output rules as daemon status.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Cli;

internal static class DaemonShutdownCommands
{
    /// <summary>Builds a configuration command whose parser rejects invalid input before any mutation.</summary>
    /// <param name="client">Access to the current user's daemon and exclusive offline ownership.</param>
    /// <param name="store">The current-user configuration used when the daemon is stopped.</param>
    /// <param name="json">The inherited structured-output option.</param>
    internal static Command CreateConfigure(DaemonClient client, ConfigStore store, Option<bool> json)
    {
        var command = new Command("configure", ResourceText.Current("Cli.DaemonShutdownCommands.SetAutomaticDaemonShutdownDoesNotStart"));
        var mode = new Option<string?>("--shutdown") { Description = ResourceText.Current("Cli.DaemonShutdownCommands.ShutdownPolicyNeverManualOnlyDefaultOr") };
        mode.AcceptOnlyFromAmong(DaemonShutdownModes.Never, DaemonShutdownModes.Idle);
        mode.Validators.Add(result =>
        {
            if (!result.Implicit && (result.Tokens.Count == 0 || result.Tokens.Any(token => token.Value.StartsWith('-'))))
                result.AddError(ResourceText.Current("Cli.DaemonShutdownCommands.ShutdownRequiresNeverOrIdle"));
        });
        var minutes = new Option<int?>("--idle-minutes")
        {
            Description = ResourceText.Current("Cli.DaemonShutdownCommands.IdleTimeoutInMinutes1Default30", DaemonShutdownModes.MaximumIdleMinutes)
        };
        minutes.Validators.Add(result =>
        {
            if (!result.Implicit && (result.Tokens.Count != 1 || !int.TryParse(result.Tokens[0].Value, out var value)
                || value < 1 || value > DaemonShutdownModes.MaximumIdleMinutes))
                result.AddError(ResourceText.Current("Cli.DaemonShutdownCommands.IdleMinutesMustBeBetween1And", DaemonShutdownModes.MaximumIdleMinutes));
        });
        command.Options.Add(mode);
        command.Options.Add(minutes);
        command.Validators.Add(result =>
        {
            if (result.GetResult(mode) is not { Implicit: false } && result.GetResult(minutes) is not { Implicit: false })
                result.AddError(ResourceText.Current("Cli.DaemonShutdownCommands.SpecifyShutdownOrIdleMinutes"));
        });
        command.SetAction((result, cancellationToken) => CliOutput.RunAsync(
            () => client.ConfigureShutdownAsync(store, new ConfigureDaemonShutdownRequest
            {
                Mode = result.GetValue(mode),
                IdleTimeoutMinutes = result.GetValue(minutes)
            }, cancellationToken), result.GetValue(json), WriteSettings));
        return command;
    }

    internal static void WriteSettings(DaemonShutdownSettings settings)
    {
        Console.WriteLine(ResourceText.Current("Cli.DaemonShutdownCommands.AutomaticShutdown", settings.Mode));
        Console.WriteLine(ResourceText.Current("Cli.DaemonShutdownCommands.IdleTimeoutMinutes", settings.IdleTimeoutMinutes));
    }
}
