// Binds explicit Fiddler application discovery and lifecycle commands, separate from daemon and capture controls.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using System.Globalization;
using FiddlerClassicCLI.Host.Services;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class FiddlerAppCommands
{
    /// <summary>Builds commands that never use the bridge or auto-start the daemon.</summary>
    /// <param name="service">Installation discovery and confirmed native lifecycle operations.</param>
    /// <param name="json">The inherited machine-readable output switch.</param>
    public static Command Create(FiddlerAppService service, Option<bool> json)
    {
        var app = new Command("app", ResourceText.Current("CliApp.FiddlerAppCommands.DetectOpenCloseOrRestartFiddlerClassic"));
        var detect = new Command("detect", ResourceText.Current("CliApp.FiddlerAppCommands.ListInstalledFiddlerExecutablesAndCurrentUser"));
        var detectPath = CreatePathOption();
        detect.Options.Add(detectPath);
        detect.SetAction(parse =>
        {
            try
            {
                var result = service.Detect(parse.GetValue(detectPath));
                CliOutput.Write(result, parse.GetValue(json), () => WriteDetection(result));
                return result.Installations.Count > 0 || result.Processes.Count > 0 ? ExitCodes.Success : ExitCodes.NotInstalled;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, parse.GetValue(json));
            }
        });
        app.Subcommands.Add(detect);

        var open = new Command("open", ResourceText.Current("CliApp.FiddlerAppCommands.OpenFiddlerWithNoattachOrReportThe"));
        var openPath = CreatePathOption();
        open.Options.Add(openPath);
        open.SetAction((parse, cancellationToken) => CliOutput.RunAsync(
            () => Task.FromResult(service.Open(parse.GetValue(openPath), cancellationToken)),
            parse.GetValue(json), WriteResult));
        app.Subcommands.Add(open);
        app.Subcommands.Add(CreateClose(service, json, restart: false));
        app.Subcommands.Add(CreateClose(service, json, restart: true));
        return app;
    }

    /// <summary>Creates a confirmed normal-close operation. Restart uses the selected executable after exit.</summary>
    /// <param name="service">The lifecycle coordinator.</param>
    /// <param name="json">The inherited machine-readable output switch.</param>
    /// <param name="restart">Whether to relaunch after the close completes.</param>
    private static Command CreateClose(FiddlerAppService service, Option<bool> json, bool restart)
    {
        var command = new Command(restart ? "restart" : "close", restart
            ? ResourceText.Current("CliApp.FiddlerAppCommands.CloseFiddlerNormallyThenReopenWithNoattach")
            : ResourceText.Current("CliApp.FiddlerAppCommands.CloseFiddlerNormallySaveCapturesFirstNever"));
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("CliApp.FiddlerAppCommands.ConfirmPossibleLossOfUnsavedCapturesFiddler") };
        var pid = new Option<int?>("--pid") { Description = ResourceText.Current("CliApp.FiddlerAppCommands.SelectOneFiddlerPIDOwnedByThis") };
        pid.Validators.Add(result =>
        {
            if (result.Tokens.Count == 1 && int.TryParse(result.Tokens[0].Value,
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value <= 0)
            {
                result.AddError(ResourceText.Current("CliApp.FiddlerAppCommands.PIDMustBeAPositiveInteger"));
            }
        });
        var timeout = CreateTimeoutOption();
        timeout.Description = ResourceText.Current("CliApp.FiddlerAppCommands.WaitForNormalExitInSeconds1");
        AddOptions(command, pid, timeout, yes);
        var path = CreatePathOption();
        if (restart)
        {
            command.Options.Add(path);
            command.Validators.Add(result =>
            {
                if (result.GetResult(path) is { Implicit: false } && result.GetResult(pid) is { Implicit: false })
                {
                    result.AddError(ResourceText.Current("CliApp.FiddlerAppCommands.PathAndPidCannotBeCombined"));
                }
            });
        }
        command.SetAction((parse, cancellationToken) =>
        {
            var asJson = parse.GetValue(json);
            if (!CliOutput.Confirm(ResourceText.Current("CliApp.FiddlerAppCommands.CloseFiddlerUnsavedCapturesMayBeLost"), parse.GetValue(yes)))
            {
                return Task.FromResult(ConfirmationRequired(asJson));
            }
            return CliOutput.RunAsync(() => service.CloseAsync(restart, parse.GetValue(pid),
                restart ? parse.GetValue(path) : null, parse.GetValue(timeout), true, cancellationToken), asJson, WriteResult);
        });
        return command;
    }

    private static Option<string?> CreatePathOption()
    {
        var option = new Option<string?>("--path")
        {
            Description = ResourceText.Current("CliApp.FiddlerAppCommands.AbsolutePathToAnInstalledFiddlerExe"),
            Arity = ArgumentArity.ExactlyOne
        };
        option.Validators.Add(result =>
        {
            if (result.Tokens.Count != 1) return;
            try
            {
                // Validate syntax before confirmation, including a flag consumed as the missing value.
                FiddlerEnvironment.NormalizeExecutablePath(result.Tokens[0].Value);
            }
            catch (ArgumentException exception)
            {
                result.AddError(ResourceErrors.Localize(exception, ResourceText.Locale));
            }
        });
        return option;
    }

    private static void WriteDetection(FiddlerAppDetection result)
    {
        if (result.Installations.Count == 0)
        {
            Console.WriteLine(ResourceText.Current("CliApp.FiddlerAppCommands.NoFiddlerInstallationFoundInKnownLocations"));
        }
        foreach (var installation in result.Installations)
        {
            Console.WriteLine(ResourceText.Current("CliApp.FiddlerAppCommands.Installed", installation.ExecutablePath, installation.Version ?? ResourceText.Current("CliApp.UnknownVersion"), (installation.Supported ? ResourceText.Current("CliApp.Supported") : ResourceText.Current("CliApp.Unsupported"))));
        }
        if (result.Processes.Count == 0)
        {
            Console.WriteLine(ResourceText.Current("CliApp.FiddlerAppCommands.FiddlerIsNotRunningForThisUser"));
        }
        foreach (var process in result.Processes)
        {
            Console.WriteLine(ResourceText.Current("CliApp.FiddlerAppCommands.RunningPID", process.ProcessId, process.ExecutablePath, process.Version ?? ResourceText.Current("CliApp.UnknownVersion")));
        }
    }

    private static void WriteResult(FiddlerAppResult result)
    {
        Console.WriteLine(result.Running
            ? ResourceText.Current("CliApp.FiddlerAppCommands.FiddlerPID", (result.Changed ? ResourceText.Current("CliApp.LaunchRequested") : ResourceText.Current("CliApp.AlreadyRunning")), result.ProcessId, result.ExecutablePath)
            : result.Changed ? ResourceText.Current("CliApp.FiddlerAppCommands.FiddlerClosedNormally") : ResourceText.Current("CliApp.FiddlerAppCommands.FiddlerWasAlreadyClosed"));
        if (result.Running && result.Changed)
        {
            Console.WriteLine(ResourceText.Current("CliApp.FiddlerAppCommands.CheckStatusOrDoctorAfterFiddlerLoads"));
        }
    }
}
