// Composes the CLI command tree and binds host diagnostics and lifecycle commands.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using System.CommandLine.Help;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class CommandFactory
{
    /// <summary>
    /// Builds the root command, shared JSON option, and all supported command groups.
    /// </summary>
    /// <param name="actions">The application operations bound to command handlers.</param>
    /// <param name="daemonClient">The daemon lifecycle client bound to daemon commands.</param>
    /// <param name="appService">Optional Fiddler application lifecycle service, replaced by fake processes in tests.</param>
    /// <param name="localeStore">Optional isolated presentation preference store.</param>
    public static RootCommand Create(CliActions actions, DaemonClient daemonClient, FiddlerAppService? appService = null,
        LocalePreferenceStore? localeStore = null)
    {
        var root = new RootCommand(ResourceText.Current("Cli.CommandFactory.UnofficialCLIAndMCPServerForFiddler"));
        root.Options.Single(option => option is HelpOption).Description = ResourceText.Current("Cli.HelpOptionDescription");
        root.Options.Single(option => option is VersionOption).Description = ResourceText.Current("Cli.VersionOptionDescription");
        var jsonOption = new Option<bool>("--json")
        {
            Description = ResourceText.Current("Cli.CommandFactory.WriteMachineReadableJSON"),
            Recursive = true
        };
        root.Options.Add(jsonOption);
        var localeOption = new Option<string?>("--locale")
        {
            Description = ResourceText.Current("Cli.LocaleOption"),
            Recursive = true
        };
        localeOption.Validators.Add(result =>
        {
            foreach (var token in result.Tokens)
                if (CliLocale.Validate(token.Value) is string error) result.AddError(error);
        });
        root.Options.Add(localeOption);

        root.Subcommands.Add(CreateDoctor(actions, daemonClient, jsonOption));
        root.Subcommands.Add(CreateStatus(actions, jsonOption));
        root.Subcommands.Add(FiddlerAppCommands.Create(appService ?? new FiddlerAppService(), jsonOption));
        root.Subcommands.Add(CreateCapture(actions, jsonOption));
        root.Subcommands.Add(SessionCommands.Create(actions, jsonOption));
        root.Subcommands.Add(RequestCommands.Create(actions, jsonOption));
        root.Subcommands.Add(AutoResponderCommands.Create(actions, jsonOption));
        root.Subcommands.Add(BreakpointCommands.Create(actions, jsonOption));
        root.Subcommands.Add(CreateBridge(actions, jsonOption));
        root.Subcommands.Add(CreateDaemon(daemonClient, actions.ConfigurationStore, jsonOption));
        root.Subcommands.Add(McpCommands.Create(actions, daemonClient, jsonOption));
        root.Subcommands.Add(CreateConfig(actions, jsonOption,
            localeStore ?? new LocalePreferenceStore(actions.ConfigurationStore.ConfigDirectory), localeOption));
        ConfigureUsage(root);
        return root;
    }

    /// <summary>
    /// Requires values for supplied data options and shows help for groups without invoking a child action.
    /// </summary>
    /// <param name="command">The command whose descendants receive shared usage behavior.</param>
    private static void ConfigureUsage(Command command)
    {
        foreach (var option in command.Options)
        {
            // Nullable and array options may be omitted. A supplied flag requires a value.
            if (option.ValueType != typeof(bool) && option.Arity.MinimumNumberOfValues == 0
                && option.Arity.MaximumNumberOfValues > 0)
            {
                option.Arity = new ArgumentArity(1, option.Arity.MaximumNumberOfValues);
            }
        }

        if (command.Subcommands.Count > 0 && command.Action is null)
        {
            // A direct HelpAction clears parse errors. A regular action preserves input validation.
            command.SetAction(parseResult => new HelpAction().Invoke(parseResult));
        }

        foreach (var child in command.Subcommands)
        {
            ConfigureUsage(child);
        }
    }

    /// <summary>
    /// Creates the diagnostic command and maps an unhealthy result to the appropriate exit code.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="daemonClient">Probes daemon status without starting it during export.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateDoctor(CliActions actions, DaemonClient daemonClient, Option<bool> jsonOption)
    {
        var command = new Command("doctor", ResourceText.Current("Cli.CommandFactory.CheckFiddlerBridgeProcessPipeAndConfiguration"));
        var output = new Option<string?>("--output")
        {
            Arity = ArgumentArity.ExactlyOne,
            Description = ResourceText.Current("Cli.CommandFactory.WriteMetadataOnlyDiagnosticsToANew")
        };
        command.Options.Add(output);
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                if (parseResult.GetValue(output) is string path)
                {
                    try
                    {
                        var receipt = await actions.ExportDiagnostics(path, daemonClient, cancellationToken).ConfigureAwait(false);
                        CliOutput.Write(receipt, json, () => Console.WriteLine(ResourceText.Current("Cli.CommandFactory.DiagnosticReport", receipt.Path)));
                        return ExitCodes.Success;
                    }
                    catch (ArgumentException exception)
                    {
                        return CliOutput.Error(InvalidRequest(exception), json);
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                    {
                        return CliOutput.Error(ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Conflict,
                            ResourceText.English("Cli.CommandFactory.CouldNotCreateTheDiagnosticFileChoose")), "Cli.CommandFactory.CouldNotCreateTheDiagnosticFileChoose"), json);
                    }
                }
                var result = await actions.Doctor(cancellationToken).ConfigureAwait(false);
                CliOutput.Write(result, json, () => WriteDoctor(result));
                if (result.Healthy)
                {
                    return ExitCodes.Success;
                }

                var installed = result.Checks.First(check => check.Name == "fiddler-installed").Passed;
                return installed ? ExitCodes.Unavailable : ExitCodes.NotInstalled;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });
        return command;
    }

    /// <summary>
    /// Creates the status command with structured and human-readable result writers.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateStatus(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("status", ResourceText.Current("Cli.CommandFactory.ShowFiddlerInstallationBridgeProxyAndSession"));
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => actions.Status(cancellationToken),
                json,
                WriteStatus);
        });
        return command;
    }

    /// <summary>
    /// Creates the capture command group for system proxy attachment and detachment.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handlers.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateCapture(CliActions actions, Option<bool> jsonOption)
    {
        var capture = new Command("capture", CaptureGuidance.Group);
        capture.Subcommands.Add(CreateCaptureAction("start", true, actions, jsonOption));
        capture.Subcommands.Add(CreateCaptureAction("stop", false, actions, jsonOption));
        return capture;
    }

    /// <summary>
    /// Creates one capture state command and binds the requested proxy state.
    /// </summary>
    /// <param name="name">The command name.</param>
    /// <param name="enabled">The target proxy attachment state.</param>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateCaptureAction(
        string name,
        bool enabled,
        CliActions actions,
        Option<bool> jsonOption)
    {
        var command = new Command(name, enabled ? CaptureGuidance.Start : CaptureGuidance.Stop);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => actions.SetCapture(enabled, cancellationToken),
                json,
                result => Console.WriteLine(result.IsProxyAttached
                    ? ResourceText.Current("Cli.CommandFactory.FiddlerIsAttachedAsTheWindowsSystem")
                    : ResourceText.Current("Cli.CommandFactory.FiddlerIsDetachedFromTheWindowsSystem")));
        });
        return command;
    }

    /// <summary>
    /// Creates bridge installation and confirmed uninstallation commands.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handlers.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateBridge(CliActions actions, Option<bool> jsonOption)
    {
        var bridge = new Command("bridge", ResourceText.Current("Cli.CommandFactory.InstallOrRemoveTheFiddlerExtensionBridge"));
        var install = new Command("install", ResourceText.Current("Cli.CommandFactory.CopyBridgeAssembliesIntoTheCurrentUser"));
        install.SetAction(parseResult =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                var files = actions.InstallBridge();
                CliOutput.Write(new { installed = files }, json, () =>
                {
                    Console.WriteLine(ResourceText.Current("Cli.CommandFactory.BridgeInstalledRestartFiddlerClassicToLoad"));
                    foreach (var file in files)
                    {
                        Console.WriteLine(file);
                    }
                });
                return ExitCodes.Success;
            }
            catch (Exception exception)
            {
                return CliOutput.Error(exception, json);
            }
        });

        var uninstall = new Command("uninstall", ResourceText.Current("Cli.CommandFactory.RemoveBridgeAssembliesFromTheCurrentUser"));
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("Cli.ConfirmWithoutPrompting") };
        uninstall.Options.Add(yes);
        uninstall.SetAction(parseResult =>
        {
            var json = parseResult.GetValue(jsonOption);
            if (!CliOutput.Confirm(ResourceText.Current("Cli.CommandFactory.UninstallTheFiddlerClassicBridge"), parseResult.GetValue(yes)))
            {
                return ConfirmationRequired(json);
            }

            try
            {
                var files = actions.UninstallBridge();
                CliOutput.Write(new { removed = files }, json, () => Console.WriteLine(ResourceText.Current("Cli.CommandFactory.RemovedBridgeFiles", files.Count)));
                return ExitCodes.Success;
            }
            catch (Exception exception)
            {
                return CliOutput.Error(exception, json);
            }
        });

        bridge.Subcommands.Add(install);
        bridge.Subcommands.Add(uninstall);
        return bridge;
    }

    /// <summary>
    /// Creates daemon lifecycle and idle-shutdown configuration commands.
    /// </summary>
    /// <param name="daemonClient">The daemon lifecycle client.</param>
    /// <param name="configStore">Provides lifetime settings when the daemon is confirmed stopped.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateDaemon(DaemonClient daemonClient, ConfigStore configStore, Option<bool> jsonOption)
    {
        var daemon = new Command("daemon", ResourceText.Current("Cli.CommandFactory.ManageThePersistentCLIBackgroundProcess"));

        var start = new Command("start", ResourceText.Current("Cli.CommandFactory.StartTheCLIDaemonIfItIs"));
        start.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => daemonClient.EnsureStartedAsync(cancellationToken),
                json,
                WriteDaemonStatus);
        });

        var status = new Command("status", ResourceText.Current("Cli.CommandFactory.ShowCLIDaemonProcessAndPipeStatus"));
        status.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                var result = await daemonClient.GetStatusAsync(configStore, cancellationToken).ConfigureAwait(false);
                if (!result.Running)
                {
                    CliOutput.Write(result, json, () =>
                    {
                        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.CLIDaemonIsNotRunning"));
                        if (result.Shutdown is not null) DaemonShutdownCommands.WriteSettings(result.Shutdown);
                    });
                    return ExitCodes.Unavailable;
                }

                CliOutput.Write(result, json, () => WriteDaemonStatus(result));
                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });

        var stop = new Command("stop", ResourceText.Current("Cli.CommandFactory.StopTheCLIDaemonAndItsMCP"));
        stop.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => daemonClient.StopAsync(cancellationToken),
                json,
                result => Console.WriteLine(result.WasRunning ? ResourceText.Current("Cli.CommandFactory.CLIDaemonStopped") : ResourceText.Current("Cli.CommandFactory.CLIDaemonWasNotRunning")));
        });

        var run = new Command("run", ResourceText.Current("Cli.CommandFactory.RunTheCLIDaemonInTheForeground")) { Hidden = true };
        run.SetAction(async (_, cancellationToken) =>
        {
            await new DaemonServer().RunAsync(cancellationToken).ConfigureAwait(false);
            return ExitCodes.Success;
        });

        daemon.Subcommands.Add(start);
        daemon.Subcommands.Add(status);
        daemon.Subcommands.Add(stop);
        daemon.Subcommands.Add(DaemonShutdownCommands.CreateConfigure(daemonClient, configStore, jsonOption));
        daemon.Subcommands.Add(run);
        return daemon;
    }

    /// <summary>
    /// Creates bearer-token display and rotation commands.
    /// </summary>
    /// <param name="actions">Provides configuration reads and token rotation.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    /// <param name="localeStore">The independent language preference store.</param>
    /// <param name="localeOption">The recursive per-invocation language override.</param>
    private static Command CreateConfig(CliActions actions, Option<bool> jsonOption, LocalePreferenceStore localeStore,
        Option<string?> localeOption)
    {
        var config = new Command("config", ResourceText.Current("Cli.CommandFactory.ManageLocalHostConfiguration"));
        var token = new Command("token", ResourceText.Current("Cli.CommandFactory.ShowOrRotateTheHTTPMCPBearer"));
        var show = new Command("show", ResourceText.Current("Cli.CommandFactory.PrintTheHTTPMCPBearerToken"));
        show.SetAction(parseResult =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                var configuration = actions.GetConfiguration();
                CliOutput.Write(
                    new { token = configuration.HttpBearerToken },
                    json,
                    () => Console.WriteLine(configuration.HttpBearerToken));
                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });

        var rotate = new Command("rotate", ResourceText.Current("Cli.CommandFactory.GenerateAndStoreANewHTTPMCP"));
        rotate.SetAction(parseResult =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                var configuration = actions.RotateToken();
                CliOutput.Write(
                    new { token = configuration.HttpBearerToken },
                    json,
                    () => Console.WriteLine(configuration.HttpBearerToken));
                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });

        token.Subcommands.Add(show);
        token.Subcommands.Add(rotate);
        config.Subcommands.Add(token);
        config.Subcommands.Add(LocaleCommands.Create(localeStore, jsonOption, localeOption));
        return config;
    }

    /// <summary>
    /// Writes one aligned line for each diagnostic check.
    /// </summary>
    /// <param name="result">The completed diagnostic report.</param>
    private static void WriteDoctor(DoctorResult result)
    {
        foreach (var check in result.Checks)
        {
            Console.WriteLine(ResourceText.Current("Cli.DoctorLine", ResourceText.Current(check.Passed ? "Cli.Pass" : "Cli.Fail"),
                ResourceText.Current("Cli.DoctorCheck." + check.Name), check.DisplayDetails));
        }
    }

    /// <summary>
    /// Writes the human-readable Fiddler, bridge, proxy, and session status view.
    /// </summary>
    /// <param name="status">The combined status response.</param>
    private static void WriteStatus(StatusResponse status)
    {
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.FiddlerInstalled", status.FiddlerInstalled, status.FiddlerVersion));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.FiddlerRunning", status.FiddlerRunning, (status.FiddlerProcessId.HasValue ? $"PID {status.FiddlerProcessId}" : string.Empty)));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.BridgeInstalled", status.BridgeInstalled));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.BridgeConnected", status.BridgeConnected));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.SystemProxy", status.IsProxyAttached));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.ProxyListening", status.IsListening, (status.ListenPort.HasValue ? ResourceText.Current("Cli.Port", status.ListenPort) : string.Empty)));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.HTTPSDecryption", status.IsHttpsDecryptionEnabled));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.SessionsComplete", status.SessionCount, status.CompletedSessionCount));
    }

    /// <summary>
    /// Writes daemon identity, process, pipe, and version details.
    /// </summary>
    /// <param name="status">The daemon status response.</param>
    private static void WriteDaemonStatus(DaemonStatus status)
    {
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.CLIDaemon", (status.Running ? ResourceText.Current("Cli.Running") : ResourceText.Current("Cli.Stopped"))));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.ProcessPID", status.ProcessId));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.Started", status.StartedAtUtc));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.Pipe", status.PipeName));
        Console.WriteLine(ResourceText.Current("Cli.CommandFactory.HostVersion", status.HostVersion));
        if (status.Shutdown is not null)
        {
            DaemonShutdownCommands.WriteSettings(status.Shutdown);
            Console.WriteLine(ResourceText.Current("Cli.CommandFactory.ActiveOperations", status.ActiveOperationCount));
            Console.WriteLine(ResourceText.Current("Cli.CommandFactory.IdleSeconds", status.IdleSeconds));
        }
    }
}
