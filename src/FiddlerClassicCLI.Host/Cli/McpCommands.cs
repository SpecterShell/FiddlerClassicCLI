// Builds MCP transport commands and composes persistent HTTP administration.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class McpCommands
{
    /// <summary>
    /// Creates MCP transports and persistent HTTP administration commands.
    /// </summary>
    /// <param name="actions">Provides the persisted HTTP configuration.</param>
    /// <param name="daemonClient">Controls the daemon-owned HTTP service.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command Create(
        CliActions actions,
        DaemonClient daemonClient,
        Option<bool> jsonOption)
    {
        var mcp = new Command("mcp", ResourceText.Current("CliHttp.McpCommands.RunTheFiddlerClassicMCPServer"));
        var administration = new HttpAdminClient(daemonClient, actions.ConfigurationStore);
        var stdio = new Command("stdio", ResourceText.Current("CliHttp.McpCommands.RunMCPOverStandardInputOutput"));
        stdio.SetAction(async (_, cancellationToken) =>
        {
            await McpHost.RunStdioAsync(cancellationToken).ConfigureAwait(false);
            return ExitCodes.Success;
        });

        var http = new Command("http", ResourceText.Current("CliHttp.McpCommands.RunStatelessStreamableHTTPMCPOnLoopback"));
        var port = CreatePortOption(ResourceText.Current("CliHttp.McpCommands.LoopbackTCPPortDefaultsToTheConfigured"));
        http.Options.Add(port);
        http.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var selectedPort = 0;
            try
            {
                var configuration = actions.GetConfiguration();
                selectedPort = parseResult.GetValue(port) ?? configuration.HttpPort;
                await McpHost.RunHttpAsync(selectedPort, actions.ConfigurationStore, cancellationToken,
                    machineOutput: json).ConfigureAwait(false);
                return ExitCodes.Success;
            }
            catch (Exception exception) when (selectedPort > 0 && exception is IOException or InvalidOperationException)
            {
                return CliOutput.Error(
                    ResourceErrors.Attach(new HttpAdministrationException(
                        ErrorCodes.Unavailable,
                        ResourceText.English("CliHttp.McpCommands.MCPHTTPCouldNotBindTo127", selectedPort, exception.Message),
                        exception), "CliHttp.McpCommands.MCPHTTPCouldNotBindTo127", selectedPort, exception.Message),
                    json);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });

        mcp.Subcommands.Add(HttpAdministrationCommands.CreateService(administration, jsonOption));
        mcp.Subcommands.Add(HttpAdministrationCommands.CreateClients(administration, jsonOption));
        mcp.Subcommands.Add(HttpAdministrationCommands.CreateConnections(administration, jsonOption));

        mcp.Subcommands.Add(stdio);
        mcp.Subcommands.Add(http);
        return mcp;
    }
}
