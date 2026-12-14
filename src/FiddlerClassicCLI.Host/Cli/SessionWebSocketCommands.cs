// Builds WebSocket frame inspection and bounded payload export commands.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class SessionWebSocketCommands
{
    /// <summary>
    /// Creates WebSocket frame listing and chunked payload export commands for one tunnel session.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handlers.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command Create(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("websocket", ResourceText.Current("CliSession.SessionWebSocketCommands.InspectWebSocketFramesCapturedInASession"));
        var sessionId = new Argument<int>("session-id") { Description = ResourceText.Current("CliSession.SessionWebSocketCommands.FiddlerWebSocketTunnelSessionID") };
        command.Arguments.Add(sessionId);

        var list = new Command("list", ResourceText.Current("CliSession.SessionWebSocketCommands.ListWebSocketFrameMetadataWithoutPayloadBytes"));
        var offset = new Option<int>("--offset") { Description = ResourceText.Current("CliSession.SessionWebSocketCommands.ZeroBasedMessageOffset") };
        var limit = new Option<int>("--limit", "-n")
        {
            Description = ResourceText.Current("CliSession.SessionWebSocketCommands.MaximumMessages11000"),
            DefaultValueFactory = _ => ProtocolConstants.DefaultSessionLimit
        };
        AddRangeValidator(limit, 1, ProtocolConstants.MaxWebSocketMessageLimit, "Limit");
        AddOptions(list, offset, limit);
        list.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => actions.ListWebSocketMessages(
                    parseResult.GetValue(sessionId),
                    parseResult.GetValue(offset),
                    parseResult.GetValue(limit),
                    cancellationToken),
                json,
                WriteWebSocketMessages);
        });

        var get = new Command("get", ResourceText.Current("CliSession.SessionWebSocketCommands.WriteACompleteWebSocketFramePayloadIn"));
        var messageId = new Argument<int>("message-id") { Description = ResourceText.Current("CliSession.SessionWebSocketCommands.MessageIDReturnedByList") };
        var payloadOffset = new Option<long>("--offset") { Description = ResourceText.Current("CliSession.SessionWebSocketCommands.InitialPayloadByteOffset") };
        var output = new Option<string>("--output", "-o")
        {
            Description = ResourceText.Current("CliSession.SessionWebSocketCommands.OutputFilePathOrForStdout"),
            Required = true
        };
        get.Arguments.Add(messageId);
        AddOptions(get, payloadOffset, output);
        get.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var outputPath = parseResult.GetRequiredValue(output);
            try
            {
                var result = await actions.WriteWebSocketMessage(
                    parseResult.GetValue(sessionId),
                    parseResult.GetValue(messageId),
                    parseResult.GetValue(payloadOffset),
                    outputPath,
                    cancellationToken).ConfigureAwait(false);
                if (outputPath == "-")
                {
                    Console.Error.WriteLine(ResourceText.Current("CliSession.SessionWebSocketCommands.WroteWebSocketPayloadBytes", result.BytesWritten));
                }
                else
                {
                    CliOutput.Write(result, json, () => Console.WriteLine(ResourceText.Current("CliSession.SessionWebSocketCommands.WroteBytesTo", result.BytesWritten, result.Path)));
                }

                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });

        command.Subcommands.Add(list);
        command.Subcommands.Add(get);
        return command;
    }

    private static void WriteWebSocketMessages(ListWebSocketMessagesResponse result)
    {
        Console.WriteLine(ResourceText.Current("CliSession.SessionWebSocketCommands.SessionWebSocketMessageS", result.SessionId, result.TotalMessages));
        CliTableRenderer.WriteTable(
            [
                new CliTableColumn(ResourceText.Current("Cli.Column.ID"), RightAlign: true, NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.DIRECTION"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.OPCODE"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.BYTES"), RightAlign: true, NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.FINAL"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.TIMESTAMP"), NoWrap: true)
            ],
            result.Messages.Select(message => (IReadOnlyList<string>)
            [
                message.MessageId.ToString(),
                message.Direction,
                message.Opcode,
                message.PayloadLength.ToString(),
                message.IsFinal.ToString(),
                message.TimestampUtc ?? "-"
            ]));
    }
}
