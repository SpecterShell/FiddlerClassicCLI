// Composes host services and dispatches the requested CLI, daemon, or MCP command.
using System.Text;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Cli;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Localization;

try
{
    var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    Console.InputEncoding = utf8;
    Console.OutputEncoding = utf8;
}
catch (IOException)
{
    // Detached/windowless processes may not have an attached console handle.
}

var localeStore = new LocalePreferenceStore();
CliLocale.Initialize(args, localeStore);

if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine(ResourceText.Current("Cli.WindowsOnly"));
    return ExitCodes.NotInstalled;
}

var daemonClient = new DaemonClient();
var bridgeClient = new DaemonBridgeClient(daemonClient);
var environment = new FiddlerEnvironment();
var configStore = new ConfigStore();
var actions = new CliActions(
    bridgeClient,
    new BridgeInstaller(environment),
    configStore,
    environment,
    new StatusService(bridgeClient, environment));

return CliLocale.Invoke(args, actions, daemonClient, localeStore);
