// Builds session inspection commands and composes the session command group.
using System.CommandLine;
using System.Globalization;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class SessionCommands
{
    /// <summary>
    /// Creates the captured-session command group and its inspection and mutation subcommands.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handlers.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command Create(CliActions actions, Option<bool> jsonOption)
    {
        var sessions = new Command("sessions", ResourceText.Current("CliSession.SessionCommands.InspectAndManageCapturedFiddlerSessions"));
        sessions.Subcommands.Add(CreateList(actions, jsonOption));
        sessions.Subcommands.Add(CreateWatch(actions, jsonOption));
        sessions.Subcommands.Add(CreateShow(actions, jsonOption));
        sessions.Subcommands.Add(CreateBody(actions, jsonOption));
        sessions.Subcommands.Add(SessionActionCommands.CreateClear(actions, jsonOption));
        sessions.Subcommands.Add(SessionActionCommands.CreateRemove(actions, jsonOption));
        sessions.Subcommands.Add(SessionActionCommands.CreateSave(actions, jsonOption));
        sessions.Subcommands.Add(SessionActionCommands.CreateLoad(actions, jsonOption));
        sessions.Subcommands.Add(SessionActionCommands.CreateReplay(actions, jsonOption));
        sessions.Subcommands.Add(SessionActionCommands.CreateExport(actions, jsonOption));
        sessions.Subcommands.Add(CreateDiff(actions, jsonOption));
        sessions.Subcommands.Add(SessionWebSocketCommands.Create(actions, jsonOption));
        return sessions;
    }

    /// <summary>
    /// Creates the bounded session-list command and maps every filter option into a bridge request.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateList(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("list", ResourceText.Current("CliSession.SessionCommands.ListCapturedSessionsWithoutHeadersOrBodies"));
        var filters = new SessionFilterOptions();
        var limit = new Option<int>("--limit", "-n")
        {
            Description = ResourceText.Current("CliSession.SessionCommands.MaximumResults11000"),
            DefaultValueFactory = _ => ProtocolConstants.DefaultSessionLimit
        };
        AddRangeValidator(limit, 1, ProtocolConstants.MaxSessionLimit, "Limit");
        var oldestFirst = new Option<bool>("--oldest-first") { Description = ResourceText.Current("CliSession.SessionCommands.SortByAscendingSessionID") };
        var summary = new Option<bool>("--summary") { Description = ResourceText.Current("CliSession.SessionCommands.AggregateTheBoundedMetadataPageByHost") };

        filters.AddTo(command);
        AddOptions(command, limit, oldestFirst, summary);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var request = filters.CreateRequest(parseResult);
            request.Limit = parseResult.GetValue(limit);
            request.NewestFirst = !parseResult.GetValue(oldestFirst);
            if (parseResult.GetValue(summary))
            {
                return CliOutput.RunAsync(async () =>
                {
                    try
                    {
                        return await actions.SummarizeSessions(request, cancellationToken).ConfigureAwait(false);
                    }
                    catch (ArgumentException exception)
                    {
                        throw InvalidRequest(exception);
                    }
                }, json, WriteSummary);
            }
            return CliOutput.RunAsync(
                () => actions.ListSessions(request, cancellationToken),
                json,
                WriteSessions);
        });
        return command;
    }

    /// <summary>Prints page scope before aggregates so truncation remains visible.</summary>
    /// <param name="result">The metadata-only aggregates for returned sessions.</param>
    private static void WriteSummary(SessionSummaryResult result)
    {
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.ReturnedOfMatchesLimitTruncated", result.Returned, result.TotalMatched, result.Limit, result.Truncated));
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.CapturedBodyBytesRequestResponse", result.RequestBodyBytes, result.ResponseBodyBytes));
        foreach (var host in result.ByHost) Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Host", CliTerminalText.Sanitize(host.Host), host.Count));
        foreach (var status in result.ByStatus) Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Status", status.StatusCode?.ToString() ?? ResourceText.Current("CliSession.Unknown"), status.Count));
        var timing = result.DurationMilliseconds;
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.CompletedTimingSamplesMsMinMedianP95", timing.Count, timing.Min?.ToString() ?? "-", timing.Median?.ToString() ?? "-", timing.P95?.ToString() ?? "-", timing.Max?.ToString() ?? "-"));
    }

    /// <summary>
    /// Creates an event-driven session watch with an exclusive cursor, inactivity timeout, count, and JSON Lines output.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateWatch(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("watch", ResourceText.Current("CliSession.SessionCommands.WatchNewlyCompletedSessionsUntilTimeoutCount"));
        var filters = new SessionFilterOptions(includeIdBounds: false);
        var afterId = NullableIntOption("--after-id", ResourceText.Current("CliSession.SessionCommands.ExclusiveSessionIDCursorDefaultsToThe"));
        var timeout = CreateTimeoutOption();
        var count = new Option<int>("--count")
        {
            Description = ResourceText.Current("CliSession.SessionCommands.StopAfterThisManyMatchesZeroWatches"),
            DefaultValueFactory = _ => 0
        };
        count.Validators.Add(result =>
        {
            if (result.Tokens.Count == 1
                && int.TryParse(result.Tokens[0].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                && value < 0)
            {
                result.AddError(ResourceText.Current("CliSession.SessionCommands.CountCannotBeNegative"));
            }
        });
        var jsonl = new Option<bool>("--jsonl") { Description = ResourceText.Current("CliSession.SessionCommands.WriteOneJSONObjectPerMatchedSession") };
        filters.AddTo(command);
        AddOptions(command, afterId, timeout, count, jsonl);
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var useJsonLines = parseResult.GetValue(jsonOption) || parseResult.GetValue(jsonl);
            var maximum = parseResult.GetValue(count);

            try
            {
                var written = 0;
                await foreach (var session in actions.WatchSessions(
                    filters.CreateRequest(parseResult),
                    parseResult.GetValue(afterId),
                    parseResult.GetValue(timeout) * 1000,
                    cancellationToken).ConfigureAwait(false))
                {
                    if (useJsonLines)
                    {
                        CliOutput.WriteJsonLine(session);
                    }
                    else
                    {
                        Console.WriteLine($"{session.Id,6} {CliTerminalText.Sanitize(session.Method),8} {session.StatusCode?.ToString() ?? "-",6} {CliTerminalText.Sanitize(session.Url)}");
                    }

                    written++;
                    if (maximum > 0 && written >= maximum)
                    {
                        break;
                    }
                }

                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, useJsonLines);
            }
        });
        return command;
    }

    /// <summary>
    /// Creates the session-detail command for metadata and exact headers.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateShow(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("show", ResourceText.Current("CliSession.SessionCommands.ShowSessionMetadataAndExactHeadersWithout"));
        var sessionId = new Argument<int>("session-id") { Description = ResourceText.Current("CliSession.SessionCommands.FiddlerSessionID") };
        command.Arguments.Add(sessionId);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => actions.GetSession(parseResult.GetValue(sessionId), cancellationToken),
                json,
                WriteSessionDetails);
        });
        return command;
    }

    /// <summary>
    /// Creates the body export command with direction validation and stdout isolation.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateBody(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("body", ResourceText.Current("CliSession.SessionCommands.WriteACompleteRawRequestOrResponse"));
        var sessionId = new Argument<int>("session-id") { Description = ResourceText.Current("CliSession.SessionCommands.FiddlerSessionID") };
        var direction = new Option<string>("--direction", "-d")
        {
            Description = ResourceText.Current("CliSession.SessionCommands.BodyDirectionRequestOrResponse"),
            Required = true
        };
        direction.AcceptOnlyFromAmong(BodyDirections.Request, BodyDirections.Response);
        var output = new Option<string>("--output", "-o")
        {
            Description = ResourceText.Current("CliSession.SessionWebSocketCommands.OutputFilePathOrForStdout"),
            Required = true
        };
        command.Arguments.Add(sessionId);
        AddOptions(command, direction, output);
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var outputPath = parseResult.GetRequiredValue(output);
            try
            {
                var result = await actions.WriteBody(
                    parseResult.GetValue(sessionId),
                    parseResult.GetRequiredValue(direction),
                    outputPath,
                    cancellationToken).ConfigureAwait(false);
                if (outputPath == "-")
                {
                    Console.Error.WriteLine(ResourceText.Current("CliSession.SessionCommands.WroteBytes", result.BytesWritten));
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
        return command;
    }

    /// <summary>
    /// Creates structured session comparison for metadata, headers, timing, and body hashes.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateDiff(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("diff", ResourceText.Current("CliSession.SessionCommands.CompareTwoCapturedSessionsWithoutDisplayingBody"));
        var left = new Argument<int>("left-session-id");
        var right = new Argument<int>("right-session-id");
        command.Arguments.Add(left);
        command.Arguments.Add(right);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => actions.DiffSessions(parseResult.GetValue(left), parseResult.GetValue(right), cancellationToken),
                json,
                WriteSessionDiff);
        });
        return command;
    }

    /// <summary>
    /// Writes a bounded tabular session summary using Unicode-width-aware table layout.
    /// </summary>
    /// <param name="result">The filtered session-list response.</param>
    private static void WriteSessions(ListSessionsResponse result)
    {
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.MatchedShowing", result.TotalMatched, result.Sessions.Count));
        CliTableRenderer.WriteTable(
            [
                new CliTableColumn(ResourceText.Current("Cli.Column.ID"), RightAlign: true, NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.METHOD"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.STATUS"), RightAlign: true, NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.PROCESS"), NoWrap: true),
                new CliTableColumn(ResourceText.Current("Cli.Column.URL"))
            ],
            result.Sessions.Select(session => (IReadOnlyList<string>)
            [
                session.Id.ToString(),
                session.Method,
                session.StatusCode?.ToString() ?? "-",
                session.Process ?? "-",
                session.Url
            ]));
    }

    private static void WriteSessionDiff(SessionDiffResponse result)
    {
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.ComparedSessionsAndDifferenceS", result.LeftSessionId, result.RightSessionId, result.Differences.Count));
        foreach (var difference in result.Differences)
        {
            Console.WriteLine($"{CliTerminalText.Sanitize(difference.Area)}/{CliTerminalText.Sanitize(difference.Name)}");
            Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Left", string.Join(" | ", difference.LeftValues.Select(CliTerminalText.Sanitize))));
            Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Right", string.Join(" | ", difference.RightValues.Select(CliTerminalText.Sanitize))));
        }
    }

    /// <summary>
    /// Writes one session's metadata followed by its ordered request and response headers with terminal control characters escaped.
    /// </summary>
    /// <param name="details">The session detail response.</param>
    private static void WriteSessionDetails(SessionDetails details)
    {
        var session = details.Summary;
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Session", session.Id, CliTerminalText.Sanitize(session.State)));
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Request", CliTerminalText.Sanitize(session.Method), CliTerminalText.Sanitize(session.Url)));
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Response", session.StatusCode, CliTerminalText.Sanitize(session.StatusDescription)));
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.Process", CliTerminalText.Sanitize(session.Process), session.ProcessId));
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.BodiesRequestBytesResponseBytes", session.RequestBodyBytes, session.ResponseBodyBytes));
        WriteHeaders(ResourceText.Current("CliSession.SessionCommands.RequestHeaders"), details.RequestHeaders);
        WriteHeaders(ResourceText.Current("CliSession.SessionCommands.ResponseHeaders"), details.ResponseHeaders);
    }

    /// <summary>
    /// Writes an ordered header collection for human terminal display with control characters visibly escaped.
    /// </summary>
    /// <param name="title">The heading for the header collection.</param>
    /// <param name="headers">The optional ordered headers.</param>
    private static void WriteHeaders(string title, IEnumerable<HeaderDto>? headers)
    {
        Console.WriteLine();
        Console.WriteLine(title + ":");
        foreach (var header in headers ?? Array.Empty<HeaderDto>())
        {
            Console.WriteLine($"{CliTerminalText.Sanitize(header.Name)}: {CliTerminalText.Sanitize(header.Value)}");
        }
    }
}
