// Builds confirmed session mutations, archive operations, replay, and evidence exports.
using System.CommandLine;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

internal static class SessionActionCommands
{
    /// <summary>
    /// Creates the destructive clear command and enforces interactive or explicit confirmation.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateClear(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("clear", ResourceText.Current("CliSession.SessionActionCommands.PermanentlyClearAllSessionsFromFiddler"));
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("Cli.ConfirmWithoutPrompting") };
        command.Options.Add(yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            if (!CliOutput.Confirm(ResourceText.Current("CliSession.SessionActionCommands.ClearAllCapturedFiddlerSessions"), parseResult.GetValue(yes)))
            {
                return Task.FromResult(ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(
                () => actions.ClearSessions(cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliSession.SessionActionCommands.ClearedSessions", result.RemovedCount)));
        });
        return command;
    }

    /// <summary>
    /// Creates selective destructive removal with interactive or explicit confirmation.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateRemove(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("remove", ResourceText.Current("CliSession.SessionActionCommands.PermanentlyRemoveOnlyTheSpecifiedSessions"));
        var ids = new Option<int[]>("--ids")
        {
            Description = ResourceText.Current("CliSession.SessionActionCommands.SessionIDsToRemove"),
            Required = true,
            AllowMultipleArgumentsPerToken = true
        };
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("Cli.ConfirmWithoutPrompting") };
        AddOptions(command, ids, yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var sessionIds = parseResult.GetValue(ids) ?? Array.Empty<int>();
            if (!CliOutput.Confirm(ResourceText.Current("CliSession.SessionActionCommands.RemoveCapturedFiddlerSessions", sessionIds.Length), parseResult.GetValue(yes)))
            {
                return Task.FromResult(ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(
                () => actions.RemoveSessions(sessionIds, cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliSession.SessionActionCommands.RemovedSessions", result.RemovedCount)));
        });
        return command;
    }

    /// <summary>
    /// Creates the SAZ export command with session selection and overwrite confirmation.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateSave(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("save", ResourceText.Current("CliSession.SessionActionCommands.SaveSessionsToAnAbsoluteSazArchive"));
        var path = new Argument<string>("path") { Description = ResourceText.Current("CliSession.SessionActionCommands.AbsoluteDestinationSazPath") };
        var ids = new Option<int[]>("--ids")
        {
            Description = ResourceText.Current("CliSession.SessionActionCommands.SessionIDsToSaveOmitToSave"),
            AllowMultipleArgumentsPerToken = true
        };
        var overwrite = new Option<bool>("--overwrite") { Description = ResourceText.Current("CliSession.SessionActionCommands.AllowReplacingAnExistingArchive") };
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("CliSession.SessionActionCommands.ConfirmArchiveReplacementWithoutPrompting") };
        command.Arguments.Add(path);
        AddOptions(command, ids, overwrite, yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var archivePath = parseResult.GetRequiredValue(path);
            var allowOverwrite = parseResult.GetValue(overwrite);
            var yesFlag = parseResult.GetValue(yes);
            var exists = File.Exists(archivePath);
            // Derive replacement consent only from --yes or an affirmative prompt, never from file absence.
            var confirmOverwrite = yesFlag;
            if (exists && allowOverwrite)
            {
                confirmOverwrite = CliOutput.Confirm(ResourceText.Current("CliSession.SessionActionCommands.ReplaceExistingArchive", archivePath), yesFlag);
                if (!confirmOverwrite)
                {
                    return Task.FromResult(ConfirmationRequired(json));
                }
            }

            var sessionIds = parseResult.GetValue(ids);
            return CliOutput.RunAsync(
                () => actions.SaveSessions(
                    archivePath,
                    sessionIds is { Length: > 0 } ? sessionIds : null,
                    allowOverwrite,
                    confirmOverwrite,
                    cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliSession.SessionActionCommands.SavedSessionsTo", result.SessionCount, result.Path)));
        });
        return command;
    }

    /// <summary>
    /// Creates the SAZ import command for an absolute archive path.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateLoad(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("load", ResourceText.Current("CliSession.SessionActionCommands.LoadSessionsFromAnAbsoluteSazArchive"));
        var path = new Argument<string>("path") { Description = ResourceText.Current("CliSession.SessionActionCommands.AbsoluteSourceSazPath") };
        command.Arguments.Add(path);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => actions.LoadSessions(parseResult.GetRequiredValue(path), cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliSession.SessionActionCommands.LoadedSessionsFrom", result.SessionCount, result.Path)));
        });
        return command;
    }

    /// <summary>
    /// Creates the replay command and binds conditional or unconditional replay behavior.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateReplay(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("replay", ResourceText.Current("CliSession.SessionActionCommands.QueueReplayOfACapturedSessionThrough"));
        var sessionId = new Argument<int>("session-id") { Description = ResourceText.Current("CliSession.SessionCommands.FiddlerSessionID") };
        var unconditional = new Option<bool>("--unconditional") { Description = ResourceText.Current("CliSession.SessionActionCommands.RemoveConditionalRequestHeadersBeforeReplay") };
        var wait = new Option<bool>("--wait") { Description = ResourceText.Current("CliSession.SessionActionCommands.WaitForTheResultingCompletedSession") };
        var timeout = CreateTimeoutOption();
        command.Arguments.Add(sessionId);
        AddOptions(command, unconditional, wait, timeout);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            return CliOutput.RunAsync(
                () => actions.ReplaySession(
                    parseResult.GetValue(sessionId),
                    parseResult.GetValue(unconditional),
                    parseResult.GetValue(wait),
                    parseResult.GetValue(timeout) * 1000,
                    cancellationToken),
                json,
                WriteQueuedResult);
        });
        return command;
    }

    /// <summary>
    /// Creates cURL, raw HTTP, and filtered HAR export with explicit overwrite handling.
    /// </summary>
    /// <param name="actions">The CLI operations used by the handler.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command CreateExport(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("export", ResourceText.Current("CliSession.SessionActionCommands.ExportSensitiveCapturedEvidenceAsCURLRaw"));
        var sessionId = new Argument<int?>("session-id")
        {
            Description = ResourceText.Current("CliSession.SessionActionCommands.SessionIDForCurlOrRawHttp"),
            Arity = ArgumentArity.ZeroOrOne
        };
        var format = new Option<string>("--format", "-f")
        {
            Description = ResourceText.Current("CliSession.SessionActionCommands.ExportFormatCurlRawHttpOrHar"),
            DefaultValueFactory = _ => "curl"
        };
        format.AcceptOnlyFromAmong("curl", "raw-http", "har");
        var output = new Option<string>("--output", "-o")
        {
            Description = ResourceText.Current("CliSession.SessionActionCommands.DestinationPathOrForSingleSessionOutput"),
            Required = true
        };
        var overwrite = new Option<bool>("--overwrite") { Description = ResourceText.Current("CliSession.SessionActionCommands.AllowReplacingAnExistingOutputFile") };
        var yes = new Option<bool>("--yes", "-y") { Description = ResourceText.Current("Cli.ConfirmReplacementWithoutPrompting") };
        var filters = new SessionFilterOptions();
        var limit = new Option<int>("--limit", "-n")
        {
            Description = ResourceText.Current("CliSession.SessionActionCommands.MaximumHAREntries11000"),
            DefaultValueFactory = _ => ProtocolConstants.DefaultSessionLimit
        };
        AddRangeValidator(limit, 1, ProtocolConstants.MaxSessionLimit, "Limit");
        command.Arguments.Add(sessionId);
        filters.AddTo(command);
        AddOptions(command, format, output, overwrite, yes, limit);
        command.Validators.Add(result =>
        {
            string? selectedFormat;
            bool hasSessionId;
            try
            {
                selectedFormat = result.GetValue(format);
                hasSessionId = result.GetValue(sessionId).HasValue;
            }
            catch (InvalidOperationException)
            {
                // The parser reports conversion failures after command validators have run.
                return;
            }
            if (string.Equals(selectedFormat, "har", StringComparison.OrdinalIgnoreCase) == hasSessionId)
            {
                result.AddError(ResourceText.Current("CliSession.SessionActionCommands.HARExportOmitsSessionIdCurlAnd"));
            }
        });
        command.SetAction(async (parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var selectedFormat = parseResult.GetRequiredValue(format);
            var outputPath = parseResult.GetRequiredValue(output);
            var id = parseResult.GetValue(sessionId);
            var allowOverwrite = parseResult.GetValue(overwrite);
            var yesFlag = parseResult.GetValue(yes);
            var confirmOverwrite = yesFlag;
            if (outputPath != "-" && File.Exists(outputPath))
            {
                if (!allowOverwrite)
                {
                    var resolved = Path.GetFullPath(outputPath);
                    return CliOutput.Error(
                        ResourceErrors.Attach(
                            new BridgeClientException(ErrorCodes.Conflict, ResourceText.English("HostErrors.StagedFileOutput.FileAlreadyExists", resolved)),
                            "HostErrors.StagedFileOutput.FileAlreadyExists",
                            resolved),
                        json);
                }

                confirmOverwrite = CliOutput.Confirm(ResourceText.Current("CliSession.SessionActionCommands.ReplaceExistingExport", outputPath), yesFlag);
                if (!confirmOverwrite)
                {
                    return ConfirmationRequired(json);
                }
            }

            try
            {
                var result = await (id.HasValue
                    ? actions.ExportSession(id.Value, selectedFormat, outputPath, allowOverwrite, confirmOverwrite, cancellationToken)
                    : actions.ExportHar(
                        CreateExportFilters(filters.CreateRequest(parseResult), parseResult.GetValue(limit)),
                        outputPath,
                        allowOverwrite,
                        confirmOverwrite,
                        cancellationToken)).ConfigureAwait(false);
                if (outputPath == "-")
                {
                    Console.Error.WriteLine(ResourceText.Current("CliSession.SessionActionCommands.ExportedSessionAs", result.SessionCount, result.Format));
                }
                else
                {
                    CliOutput.Write(
                        result,
                        json,
                        () => Console.WriteLine(ResourceText.Current("CliSession.SessionActionCommands.ExportedSessionSAsTo", result.SessionCount, result.Format, result.Path)));
                }

                return ExitCodes.Success;
            }
            catch (ArgumentException exception)
            {
                return CliOutput.Error(InvalidRequest(exception), json);
            }
            catch (InvalidDataException exception) when (ResourceErrors.GetKey(exception)
                is "HostErrors.SessionExportService.BuildCurl.BinaryRequestBodiesCannotBeRepresented"
                or "HostErrors.SessionExportService.BuildCurl.RequestMetadataCannotBeRepresented")
            {
                return CliOutput.Error(InvalidRequest(exception), json);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return CliOutput.Error(exception, json);
            }
        });
        return command;
    }

    private static ListSessionsRequest CreateExportFilters(ListSessionsRequest filters, int limit)
    {
        filters.Limit = limit;
        filters.NewestFirst = false;
        return filters;
    }
}
