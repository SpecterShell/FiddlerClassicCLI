// Builds request composition commands using the shared CLI operation facade.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class RequestCommands
{
    /// <summary>
    /// Creates the request composition group and binds method, headers, and body inputs.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command Create(CliActions actions, Option<bool> jsonOption)
    {
        var request = new Command("request", ResourceText.Current("CliSession.RequestCommands.ComposeRequestsThroughFiddler"));
        var send = new Command("send", ResourceText.Current("CliSession.RequestCommands.QueueAnHTTPOrHTTPSRequestThrough"));
        var url = new Argument<string>("url") { Description = ResourceText.Current("CliSession.RequestCommands.AbsoluteHttpOrHttpsURL") };
        var method = new Option<string>("--method", "-X")
        {
            Description = ResourceText.Current("CliSession.RequestCommands.HTTPMethod"),
            DefaultValueFactory = _ => "GET"
        };
        var headers = new Option<string[]>("--header", "-H")
        {
            Description = ResourceText.Current("CliSession.RequestCommands.HeaderInNameValueFormRepeatAs"),
            AllowMultipleArgumentsPerToken = true
        };
        var body = new Option<string?>("--body") { Description = ResourceText.Current("CliSession.RequestCommands.UTF8RequestBody") };
        var bodyFile = new Option<string?>("--body-file") { Description = ResourceText.Current("CliSession.RequestCommands.BinaryRequestBodyFileMaximum4MiB") };
        var wait = new Option<bool>("--wait") { Description = ResourceText.Current("CliSession.SessionActionCommands.WaitForTheResultingCompletedSession") };
        var timeout = CreateTimeoutOption();
        send.Arguments.Add(url);
        AddOptions(send, method, headers, body, bodyFile, wait, timeout);
        send.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                async () =>
                {
                    try
                    {
                        return await actions.SendRequest(
                            parseResult.GetRequiredValue(url),
                            parseResult.GetRequiredValue(method),
                            parseResult.GetValue(headers) ?? Array.Empty<string>(),
                            parseResult.GetValue(body),
                            parseResult.GetValue(bodyFile),
                            parseResult.GetValue(wait),
                            parseResult.GetValue(timeout) * 1000,
                            cancellationToken).ConfigureAwait(false);
                    }
                    catch (ArgumentException exception)
                    {
                        throw InvalidRequest(exception);
                    }
                    catch (FileNotFoundException exception)
                    {
                        throw NotFound(exception);
                    }
                },
                json,
                WriteQueuedResult);
        });
        request.Subcommands.Add(send);
        return request;
    }
}
