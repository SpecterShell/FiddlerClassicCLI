// Builds managed request and response breakpoint lifecycle and mutation CLI commands.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Cli;

internal static class BreakpointCommands
{
    /// <summary>
    /// Creates the complete breakpoint command tree.
    /// </summary>
    /// <param name="actions">The shared CLI operation facade.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command Create(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("breakpoints", ResourceText.Current("CliAutomation.BreakpointCommands.PauseInspectMutateResumeOrAbortFiddler"));
        command.Subcommands.Add(CreateStatus(actions, jsonOption));
        command.Subcommands.Add(CreateArms(actions, jsonOption));
        command.Subcommands.Add(CreateArm(actions, jsonOption));
        command.Subcommands.Add(CreateDisarm(actions, jsonOption));
        command.Subcommands.Add(CreateList(actions, jsonOption));
        command.Subcommands.Add(CreateWait(actions, jsonOption));
        command.Subcommands.Add(CreateShow(actions, jsonOption));
        command.Subcommands.Add(CreateUpdate(actions, jsonOption));
        command.Subcommands.Add(CreateResume(actions, jsonOption));
        command.Subcommands.Add(CreateAbort(actions, jsonOption));
        return command;
    }

    private static Command CreateStatus(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("status", ResourceText.Current("CliAutomation.BreakpointCommands.ShowActiveArmsAndCurrentlyPausedSessions"));
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            try
            {
                var arms = await actions.ListBreakpointArms(cancellationToken).ConfigureAwait(false);
                var pending = await actions.ListPendingBreakpoints(new ListPendingBreakpointsRequest(), cancellationToken).ConfigureAwait(false);
                var result = new BreakpointStatusResult { Arms = arms.Arms, Pending = pending.Breakpoints, LatestSequence = pending.LatestSequence };
                CliOutput.Write(
                    result,
                    json,
                    () => Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointCommands.ArmsPendingLatestSequence", result.Arms.Count, result.Pending.Count, result.LatestSequence)));
                return ExitCodes.Success;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });
        return command;
    }

    private static Command CreateArms(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("arms", ResourceText.Current("CliAutomation.BreakpointCommands.ListActiveBreakpointArms"));
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.ListBreakpointArms(cancellationToken),
            parseResult.GetValue(jsonOption),
            result =>
            {
                Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointCommands.Arms", result.Arms.Count));
                foreach (var arm in result.Arms)
                {
                    Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointArm", arm.ArmId, arm.Stage, ResourceText.Current(arm.OneShot ? "CliAutomation.OneShot" : "CliAutomation.Persistent"), arm.HoldMilliseconds, DescribeFilter(arm.Filter)));
                }
            }));
        return command;
    }

    /// <summary>
    /// Creates request/response arms with shared metadata and stage-aware filters.
    /// </summary>
    /// <param name="actions">The shared CLI operation facade.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateArm(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("arm", ResourceText.Current("CliAutomation.BreakpointCommands.ArmARequestOrResponseBreakpointFor"));
        var stage = new Argument<string>("stage") { Description = ResourceText.Current("CliAutomation.BreakpointCommands.BreakpointStageRequestOrResponse") };
        stage.AcceptOnlyFromAmong(BreakpointStages.Request, BreakpointStages.Response);
        var method = TextOption("--method", ResourceText.Current("CliSession.SessionFilterOptions.ExactHTTPMethod"));
        var host = TextOption("--host", ResourceText.Current("CliSession.SessionFilterOptions.HostSubstring"));
        var url = TextOption("--url", ResourceText.Current("CliSession.SessionFilterOptions.FullURLSubstring"));
        var status = new Option<int?>("--status") { Description = ResourceText.Current("CliAutomation.BreakpointCommands.ExactResponseStatusCode") };
        var contentType = TextOption("--content-type", ResourceText.Current("CliSession.SessionFilterOptions.ResponseContentTypeSubstring"));
        var process = TextOption("--process", ResourceText.Current("CliSession.SessionFilterOptions.ClientProcessSubstring"));
        var headerName = TextOption("--header-name", ResourceText.Current("CliAutomation.BreakpointCommands.ExactStageHeaderName"));
        var headerValue = TextOption("--header-value", ResourceText.Current("CliAutomation.BreakpointCommands.StageHeaderValueSubstring"));
        var persistent = Flag("--persistent", ResourceText.Current("CliAutomation.BreakpointCommands.KeepTheArmAfterItFirstMatches"));
        var hold = new Option<int>("--hold")
        {
            Description = ResourceText.Current("CliAutomation.BreakpointCommands.AutomaticHoldTimeoutInSeconds1300"),
            DefaultValueFactory = _ => ProtocolConstants.DefaultBreakpointHoldMilliseconds / 1000
        };
        CommandHelpers.AddRangeValidator(hold, 1, ProtocolConstants.MaxBreakpointHoldMilliseconds / 1000, "Hold", "seconds");
        command.Arguments.Add(stage);
        AddOptions(command, method, host, url, status, contentType, process, headerName, headerValue, persistent, hold);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.ArmBreakpoint(
                new ArmBreakpointRequest
                {
                    Stage = parseResult.GetRequiredValue(stage),
                    Filter = new BreakpointFilterDto
                    {
                        Method = parseResult.GetValue(method),
                        Host = parseResult.GetValue(host),
                        UrlContains = parseResult.GetValue(url),
                        StatusCode = parseResult.GetValue(status),
                        ContentType = parseResult.GetValue(contentType),
                        Process = parseResult.GetValue(process),
                        HeaderName = parseResult.GetValue(headerName),
                        HeaderValue = parseResult.GetValue(headerValue)
                    },
                    OneShot = !parseResult.GetValue(persistent),
                    HoldMilliseconds = checked(parseResult.GetValue(hold) * 1000)
                },
                cancellationToken),
            parseResult.GetValue(jsonOption),
            result => Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointCommands.ArmedForBreakpoints", result.Arm!.ArmId, result.Arm.Stage))));
        return command;
    }

    private static Command CreateDisarm(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("disarm", ResourceText.Current("CliAutomation.BreakpointCommands.RemoveAnArmWithoutResumingSessionsAlready"));
        var armId = new Argument<string>("arm-id");
        command.Arguments.Add(armId);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.DisarmBreakpoint(parseResult.GetRequiredValue(armId), cancellationToken),
            parseResult.GetValue(jsonOption),
            result => Console.WriteLine(result.Removed ? ResourceText.Current("CliAutomation.BreakpointCommands.Disarmed", result.Arm?.ArmId) : ResourceText.Current("CliAutomation.BreakpointCommands.NoArmWasRemoved"))));
        return command;
    }

    private static Command CreateList(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("list", ResourceText.Current("CliAutomation.BreakpointCommands.ListCurrentlyPausedBreakpoints"));
        var stage = TextOption("--stage", ResourceText.Current("CliAutomation.BreakpointCommands.BreakpointStageRequestOrResponse"));
        stage.AcceptOnlyFromAmong(BreakpointStages.Request, BreakpointStages.Response);
        var sessionId = new Option<int?>("--session-id") { Description = ResourceText.Current("CliAutomation.BreakpointCommands.ExactFiddlerSessionID") };
        AddOptions(command, stage, sessionId);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.ListPendingBreakpoints(
                new ListPendingBreakpointsRequest
                {
                    Stage = parseResult.GetValue(stage),
                    SessionId = parseResult.GetValue(sessionId)
                },
                cancellationToken),
            parseResult.GetValue(jsonOption),
            WritePending));
        return command;
    }

    private static Command CreateWait(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("wait", ResourceText.Current("CliAutomation.BreakpointCommands.WaitForACurrentlyPausedBreakpointAfter"));
        var after = new Option<long>("--after-sequence") { Description = ResourceText.Current("CliAutomation.BreakpointCommands.ExclusiveBreakpointSequenceCursor"), DefaultValueFactory = _ => 0 };
        var timeout = new Option<int>("--timeout")
        {
            Description = ResourceText.Current("CliAutomation.BreakpointCommands.WaitTimeoutInSeconds160"),
            DefaultValueFactory = _ => ProtocolConstants.DefaultWaitMilliseconds / 1000
        };
        CommandHelpers.AddRangeValidator(timeout, 1, ProtocolConstants.MaxWaitMilliseconds / 1000, "Timeout", "seconds");
        var stage = TextOption("--stage", ResourceText.Current("CliAutomation.BreakpointCommands.BreakpointStageRequestOrResponse"));
        stage.AcceptOnlyFromAmong(BreakpointStages.Request, BreakpointStages.Response);
        var sessionId = new Option<int?>("--session-id") { Description = ResourceText.Current("CliAutomation.BreakpointCommands.ExactFiddlerSessionID") };
        AddOptions(command, after, timeout, stage, sessionId);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.WaitForBreakpoint(
                new WaitForBreakpointRequest
                {
                    AfterSequence = parseResult.GetValue(after),
                    TimeoutMilliseconds = checked(parseResult.GetValue(timeout) * 1000),
                    Stage = parseResult.GetValue(stage),
                    SessionId = parseResult.GetValue(sessionId)
                },
                cancellationToken),
            parseResult.GetValue(jsonOption),
            result =>
            {
                if (!result.Matched || result.Breakpoint == null)
                {
                    Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointCommands.NoBreakpointMatchedBeforeTimeoutLatestSequence", result.LatestSequence));
                }
                else
                {
                    WritePendingLine(result.Breakpoint);
                }
            }));
        return command;
    }

    private static Command CreateShow(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("show", ResourceText.Current("CliAutomation.BreakpointCommands.ShowPausedRequestMetadataAndExactHeaders"));
        var breakpointId = new Argument<string>("breakpoint-id");
        command.Arguments.Add(breakpointId);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.GetBreakpoint(parseResult.GetRequiredValue(breakpointId), includeHeaders: true, cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteDetails));
        return command;
    }

    /// <summary>
    /// Creates a stage-checked mutation command with exact header operations and bounded body input.
    /// </summary>
    /// <param name="actions">The shared CLI operation facade.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateUpdate(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("update", ResourceText.Current("CliAutomation.BreakpointCommands.MutateACurrentlyPausedRequestOrResponse"));
        var breakpointId = new Argument<string>("breakpoint-id");
        var method = TextOption("--method", ResourceText.Current("CliAutomation.BreakpointCommands.ReplacementRequestMethod"));
        var url = TextOption("--url", ResourceText.Current("CliAutomation.BreakpointCommands.ReplacementAbsoluteRequestURL"));
        var status = new Option<int?>("--status") { Description = ResourceText.Current("CliAutomation.BreakpointCommands.ReplacementResponseStatusCode") };
        var reason = TextOption("--reason", ResourceText.Current("CliAutomation.BreakpointCommands.ReplacementResponseStatusDescription"));
        var setHeaders = new Option<string[]>("--set-header", "-H")
        {
            Description = ResourceText.Current("CliAutomation.BreakpointCommands.SetAStageHeaderInNameValue"),
            AllowMultipleArgumentsPerToken = true
        };
        var removeHeaders = new Option<string[]>("--remove-header")
        {
            Description = ResourceText.Current("CliAutomation.BreakpointCommands.RemoveAStageHeaderByNameRepeat"),
            AllowMultipleArgumentsPerToken = true
        };
        var body = TextOption("--body", ResourceText.Current("CliAutomation.BreakpointCommands.ReplacementUTF8BodyIncludingAnEmpty"));
        var bodyFile = TextOption("--body-file", ResourceText.Current("CliAutomation.BreakpointCommands.ReplacementBinaryBodyFileMaximum4MiB"));
        command.Arguments.Add(breakpointId);
        AddOptions(command, method, url, status, reason, setHeaders, removeHeaders, body, bodyFile);
        command.Validators.Add(result =>
        {
            if (result.GetResult(body) is { Implicit: false }
                && result.GetResult(bodyFile) is { Implicit: false })
            {
                result.AddError(ResourceText.Current("CliSession.CliActions.BodyAndBodyFileCannotBeCombined"));
            }
        });
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            string? bodyBase64;
            List<HeaderDto> parsedHeaders;
            try
            {
                bodyBase64 = ReadBody(parseResult.GetValue(body), parseResult.GetValue(bodyFile));
                parsedHeaders = RequestInput.ParseHeaders(parseResult.GetValue(setHeaders) ?? Array.Empty<string>());
            }
            catch (ArgumentException exception)
            {
                return Task.FromResult(CliOutput.Error(CommandHelpers.InvalidRequest(exception), json));
            }
            catch (FileNotFoundException exception)
            {
                return Task.FromResult(CliOutput.Error(CommandHelpers.NotFound(exception), json));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return Task.FromResult(CliOutput.Error(exception, json));
            }

            return CliOutput.RunAsync(
                () => actions.UpdateBreakpoint(
                    new UpdateBreakpointRequest
                    {
                        BreakpointId = parseResult.GetRequiredValue(breakpointId),
                        Method = parseResult.GetValue(method),
                        Url = parseResult.GetValue(url),
                        StatusCode = parseResult.GetValue(status),
                        StatusDescription = parseResult.GetValue(reason),
                        SetHeaders = parsedHeaders,
                        RemoveHeaders = parseResult.GetValue(removeHeaders) ?? Array.Empty<string>(),
                        BodyBase64 = bodyBase64
                    },
                    cancellationToken),
                json,
                WriteDetails);
        });
        return command;
    }

    private static Command CreateResume(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("resume", ResourceText.Current("CliAutomation.BreakpointCommands.ResumeOneCurrentlyPausedSession"));
        var breakpointId = new Argument<string>("breakpoint-id");
        command.Arguments.Add(breakpointId);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.ResumeBreakpoint(parseResult.GetRequiredValue(breakpointId), cancellationToken),
            parseResult.GetValue(jsonOption),
            result => Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointCommands.SessionResumed", result.SessionId))));
        return command;
    }

    private static Command CreateAbort(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("abort", ResourceText.Current("CliAutomation.BreakpointCommands.AbortOneCurrentlyPausedSession"));
        var breakpointId = new Argument<string>("breakpoint-id");
        var yes = Flag("--yes", ResourceText.Current("CliAutomation.BreakpointCommands.ConfirmAbortWithoutPrompting"), "-y");
        command.Arguments.Add(breakpointId);
        command.Options.Add(yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            if (!CliOutput.Confirm(ResourceText.Current("CliAutomation.BreakpointCommands.AbortThisPausedNetworkSession"), parseResult.GetValue(yes)))
            {
                return Task.FromResult(CommandHelpers.ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(
                () => actions.AbortBreakpoint(parseResult.GetRequiredValue(breakpointId), cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointCommands.SessionAborted", result.SessionId)));
        });
        return command;
    }

    private static string? ReadBody(string? body, string? bodyFile)
    {
        if (body != null)
        {
            return RequestInput.EncodeTextBody(body, "CliAutomation.BreakpointCommands.TheBreakpointBodyCannotExceedBytes");
        }

        if (bodyFile == null)
        {
            return null;
        }

        return RequestInput.ReadBodyFileAsBase64(
            bodyFile,
            "CliAutomation.BreakpointCommands.TheBreakpointBodyFileWasNotFound",
            "CliAutomation.BreakpointCommands.TheBreakpointBodyCannotExceedBytes");
    }

    private static void WritePending(ListPendingBreakpointsResponse result)
    {
        Console.WriteLine(ResourceText.Current("CliAutomation.BreakpointCommands.PendingLatestSequence", result.Breakpoints.Count, result.LatestSequence));
        foreach (var breakpoint in result.Breakpoints)
        {
            WritePendingLine(breakpoint);
        }
    }

    private static void WritePendingLine(PendingBreakpointDto breakpoint)
    {
        Console.WriteLine(ResourceText.Current(
            "CliAutomation.PendingBreakpoint",
            breakpoint.Sequence,
            CliTerminalText.Sanitize(breakpoint.BreakpointId),
            breakpoint.SessionId,
            CliTerminalText.Sanitize(breakpoint.Stage),
            CliTerminalText.Sanitize(breakpoint.Method),
            CliTerminalText.Sanitize(breakpoint.Url)));
    }

    private static void WriteDetails(BreakpointDetailsResponse result)
    {
        WritePendingLine(result.Breakpoint);
        Console.WriteLine(ResourceText.Current(
            "CliAutomation.BreakpointCommands.StateManagedExpires",
            CliTerminalText.Sanitize(result.Breakpoint.State),
            result.Breakpoint.IsManaged,
            CliTerminalText.Sanitize(result.Breakpoint.ExpiresAtUtc ?? ResourceText.Current("CliAutomation.Manual"))));
        Console.WriteLine(ResourceText.Current("CliSession.SessionCommands.BodiesRequestBytesResponseBytes", result.RequestBodyBytes, result.ResponseBodyBytes));
        WriteHeaders(ResourceText.Current("CliSession.SessionCommands.RequestHeaders"), result.RequestHeaders);
        WriteHeaders(ResourceText.Current("CliSession.SessionCommands.ResponseHeaders"), result.ResponseHeaders);
    }

    private static void WriteHeaders(string title, IEnumerable<HeaderDto>? headers)
    {
        Console.WriteLine();
        Console.WriteLine(title + ":");
        foreach (var header in headers ?? Array.Empty<HeaderDto>())
        {
            Console.WriteLine($"{CliTerminalText.Sanitize(header.Name)}: {CliTerminalText.Sanitize(header.Value)}");
        }
    }

    private static string DescribeFilter(BreakpointFilterDto filter)
    {
        var parts = new[]
        {
            filter.Method == null ? null : ResourceText.Current("CliAutomation.Filter.method", CliTerminalText.Sanitize(filter.Method)),
            filter.Host == null ? null : ResourceText.Current("CliAutomation.Filter.host", CliTerminalText.Sanitize(filter.Host)),
            filter.UrlContains == null ? null : ResourceText.Current("CliAutomation.Filter.url", CliTerminalText.Sanitize(filter.UrlContains)),
            filter.StatusCode == null ? null : ResourceText.Current("CliAutomation.Filter.status", filter.StatusCode),
            filter.ContentType == null ? null : ResourceText.Current("CliAutomation.Filter.contentType", CliTerminalText.Sanitize(filter.ContentType)),
            filter.Process == null ? null : ResourceText.Current("CliAutomation.Filter.process", CliTerminalText.Sanitize(filter.Process)),
            filter.HeaderName == null ? null : ResourceText.Current("CliAutomation.Filter.header", CliTerminalText.Sanitize(filter.HeaderName))
        };
        return string.Join(" ", parts.Where(part => part != null));
    }

    private static Option<string?> TextOption(string name, string description)
    {
        return new Option<string?>(name) { Description = description };
    }

    private static Option<bool> Flag(string name, string description, params string[] aliases)
    {
        return new Option<bool>(name, aliases) { Description = description };
    }

    private static void AddOptions(Command command, params Option[] options)
    {
        foreach (var option in options)
        {
            command.Options.Add(option);
        }
    }

    private sealed class BreakpointStatusResult
    {
        public List<BreakpointArmDto> Arms { get; set; } = new();
        public List<PendingBreakpointDto> Pending { get; set; } = new();
        public long LatestSequence { get; set; }
    }
}
