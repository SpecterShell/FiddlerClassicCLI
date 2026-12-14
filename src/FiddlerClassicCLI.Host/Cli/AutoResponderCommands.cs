// Builds AutoResponder configuration, rule management, ordering, and FARX CLI commands.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using System.CommandLine.Parsing;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Cli;

internal static class AutoResponderCommands
{
    /// <summary>
    /// Creates the complete AutoResponder command tree.
    /// </summary>
    /// <param name="actions">The shared CLI operation facade.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    public static Command Create(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("autoresponder", ResourceText.Current("CliAutomation.AutoResponderCommands.ConfigureFiddlerAutoResponderAndManageOrderedRules"));
        command.Subcommands.Add(CreateStatus(actions, jsonOption));
        command.Subcommands.Add(CreateConfigure(actions, jsonOption));
        command.Subcommands.Add(CreateRules(actions, jsonOption));
        return command;
    }

    private static Command CreateStatus(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("status", ResourceText.Current("CliAutomation.AutoResponderCommands.ShowAutoResponderSwitchesAndRuleState"));
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.GetAutoResponder(cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteStatus));
        return command;
    }

    /// <summary>
    /// Creates paired switches that update only explicitly selected AutoResponder settings.
    /// </summary>
    /// <param name="actions">The shared CLI operation facade.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateConfigure(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("configure", ResourceText.Current("CliAutomation.AutoResponderCommands.UpdateAutoResponderBehaviorSwitches"));
        var enable = Flag("--enable", ResourceText.Current("CliAutomation.AutoResponderCommands.EnableAutoResponderRuleEvaluation"));
        var disable = Flag("--disable", ResourceText.Current("CliAutomation.AutoResponderCommands.DisableAutoResponderRuleEvaluation"));
        var permitFallthrough = Flag("--permit-fallthrough", ResourceText.Current("CliAutomation.AutoResponderCommands.SendUnmatchedRequestsToTheNetwork"));
        var blockUnmatched = Flag("--block-unmatched", ResourceText.Current("CliAutomation.AutoResponderCommands.BlockUnmatchedRequests"));
        var acceptConnects = Flag("--accept-connects", ResourceText.Current("CliAutomation.AutoResponderCommands.AllowUnmatchedCONNECTTunnels"));
        var rejectConnects = Flag("--reject-connects", ResourceText.Current("CliAutomation.AutoResponderCommands.RejectUnmatchedCONNECTTunnels"));
        var useLatency = Flag("--use-latency", ResourceText.Current("CliAutomation.AutoResponderCommands.ApplyPerRuleLatencyValues"));
        var ignoreLatency = Flag("--ignore-latency", ResourceText.Current("CliAutomation.AutoResponderCommands.IgnorePerRuleLatencyValues"));
        AddOptions(command, enable, disable, permitFallthrough, blockUnmatched, acceptConnects, rejectConnects, useLatency, ignoreLatency);
        command.Validators.Add(result =>
        {
            ValidatePair(result, enable, disable);
            ValidatePair(result, permitFallthrough, blockUnmatched);
            ValidatePair(result, acceptConnects, rejectConnects);
            ValidatePair(result, useLatency, ignoreLatency);
            if (!new[] { enable, disable, permitFallthrough, blockUnmatched, acceptConnects, rejectConnects, useLatency, ignoreLatency }
                .Any(option => result.GetValue(option)))
            {
                result.AddError(ResourceText.Current("CliAutomation.AutoResponderCommands.SelectAtLeastOneAutoResponderSetting"));
            }
        });
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.ConfigureAutoResponder(
                new ConfigureAutoResponderRequest
                {
                    IsEnabled = SelectedPair(parseResult, enable, disable),
                    PermitFallthrough = SelectedPair(parseResult, permitFallthrough, blockUnmatched),
                    AcceptAllConnects = SelectedPair(parseResult, acceptConnects, rejectConnects),
                    UseLatency = SelectedPair(parseResult, useLatency, ignoreLatency)
                },
                cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteStatus));
        return command;
    }

    private static Command CreateRules(CliActions actions, Option<bool> jsonOption)
    {
        var rules = new Command("rules", ResourceText.Current("CliAutomation.AutoResponderCommands.ListAddUpdateOrderRemoveImportAnd"));
        rules.Subcommands.Add(CreateList(actions, jsonOption));
        rules.Subcommands.Add(CreateAdd(actions, jsonOption));
        rules.Subcommands.Add(CreateUpdate(actions, jsonOption));
        rules.Subcommands.Add(CreateMove(actions, jsonOption));
        rules.Subcommands.Add(CreateRemove(actions, jsonOption));
        rules.Subcommands.Add(CreateClear(actions, jsonOption));
        rules.Subcommands.Add(CreateSave(actions, jsonOption));
        rules.Subcommands.Add(CreateLoad(actions, jsonOption));
        return rules;
    }

    private static Command CreateList(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("list", ResourceText.Current("CliAutomation.AutoResponderCommands.ListAutoResponderRulesInEvaluationOrder"));
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.ListAutoResponderRules(cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteRules));
        return command;
    }

    private static Command CreateAdd(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("add", ResourceText.Current("CliAutomation.AutoResponderCommands.AppendOneAutoResponderMatchActionRule"));
        var match = new Argument<string>("match") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.FiddlerAutoResponderMatchExpression") };
        var action = new Argument<string>("action") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.FiddlerAutoResponderActionString") };
        var disabled = Flag("--disabled", ResourceText.Current("CliAutomation.AutoResponderCommands.CreateTheRuleDisabled"));
        var comment = new Option<string?>("--comment") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.OptionalSingleLineComment") };
        var disableOnMatch = Flag("--disable-on-match", ResourceText.Current("CliAutomation.AutoResponderCommands.DisableTheRuleAfterItsFirstMatch"));
        var latency = new Option<int>("--latency-ms") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.RuleLatencyInMilliseconds"), DefaultValueFactory = _ => 0 };
        CommandHelpers.AddRangeValidator(latency, 0, ProtocolConstants.MaxBreakpointHoldMilliseconds, "Latency");
        command.Arguments.Add(match);
        command.Arguments.Add(action);
        AddOptions(command, disabled, comment, disableOnMatch, latency);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.AddAutoResponderRule(
                new AddAutoResponderRuleRequest
                {
                    Match = parseResult.GetRequiredValue(match),
                    Action = parseResult.GetRequiredValue(action),
                    IsEnabled = !parseResult.GetValue(disabled),
                    Comment = parseResult.GetValue(comment),
                    DisableOnMatch = parseResult.GetValue(disableOnMatch),
                    LatencyMilliseconds = parseResult.GetValue(latency)
                },
                cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteMutation));
        return command;
    }

    /// <summary>
    /// Creates partial rule updates while preserving the distinction between an omitted and cleared comment.
    /// </summary>
    /// <param name="actions">The shared CLI operation facade.</param>
    /// <param name="jsonOption">The inherited machine-readable output option.</param>
    private static Command CreateUpdate(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("update", ResourceText.Current("CliAutomation.AutoResponderCommands.UpdateSelectedFieldsOnOneAutoResponderRule"));
        var ruleId = new Argument<string>("rule-id") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.RuleIDReturnedByRulesList") };
        var match = new Option<string?>("--match") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.ReplacementMatchExpression") };
        var action = new Option<string?>("--action") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.ReplacementActionString") };
        var enable = Flag("--enable", ResourceText.Current("CliAutomation.AutoResponderCommands.EnableTheRule"));
        var disable = Flag("--disable", ResourceText.Current("CliAutomation.AutoResponderCommands.DisableTheRule"));
        var comment = new Option<string?>("--comment") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.ReplacementSingleLineComment") };
        var clearComment = Flag("--clear-comment", ResourceText.Current("CliAutomation.AutoResponderCommands.ClearTheCurrentComment"));
        var disableOnMatch = Flag("--disable-on-match", ResourceText.Current("CliAutomation.AutoResponderCommands.DisableTheRuleAfterItsFirstMatch"));
        var keepEnabled = Flag("--keep-enabled", ResourceText.Current("CliAutomation.AutoResponderCommands.KeepTheRuleEnabledAfterAMatch"));
        var latency = new Option<int?>("--latency-ms") { Description = ResourceText.Current("CliAutomation.AutoResponderCommands.ReplacementLatencyInMilliseconds") };
        CommandHelpers.AddRangeValidator(latency, 0, ProtocolConstants.MaxBreakpointHoldMilliseconds, "Latency");
        command.Arguments.Add(ruleId);
        AddOptions(command, match, action, enable, disable, comment, clearComment, disableOnMatch, keepEnabled, latency);
        command.Validators.Add(result =>
        {
            ValidatePair(result, enable, disable);
            ValidatePair(result, disableOnMatch, keepEnabled);
            if (result.GetResult(comment) is { Implicit: false } && result.GetValue(clearComment))
            {
                result.AddError(ResourceText.Current("CliAutomation.AutoResponderCommands.CommentAndClearCommentCannotBeCombined"));
            }

            if (result.GetResult(match) is not { Implicit: false }
                && result.GetResult(action) is not { Implicit: false }
                && !result.GetValue(enable)
                && !result.GetValue(disable)
                && result.GetResult(comment) is not { Implicit: false }
                && !result.GetValue(clearComment)
                && !result.GetValue(disableOnMatch)
                && !result.GetValue(keepEnabled)
                && result.GetResult(latency) is not { Implicit: false })
            {
                result.AddError(ResourceText.Current("CliAutomation.AutoResponderCommands.SelectAtLeastOneRuleFieldTo"));
            }
        });
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.UpdateAutoResponderRule(
                new UpdateAutoResponderRuleRequest
                {
                    RuleId = parseResult.GetRequiredValue(ruleId),
                    Match = parseResult.GetValue(match),
                    Action = parseResult.GetValue(action),
                    IsEnabled = SelectedPair(parseResult, enable, disable),
                    Comment = parseResult.GetValue(clearComment) ? null : parseResult.GetValue(comment),
                    SetComment = parseResult.GetValue(clearComment) || parseResult.GetValue(comment) != null,
                    DisableOnMatch = SelectedPair(parseResult, disableOnMatch, keepEnabled),
                    LatencyMilliseconds = parseResult.GetValue(latency)
                },
                cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteMutation));
        return command;
    }

    private static Command CreateMove(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("move", ResourceText.Current("CliAutomation.AutoResponderCommands.MoveARuleToAZeroBased"));
        var ruleId = new Argument<string>("rule-id");
        var index = new Argument<int>("index");
        command.Arguments.Add(ruleId);
        command.Arguments.Add(index);
        command.SetAction((parseResult, cancellationToken) => CliOutput.RunAsync(
            () => actions.MoveAutoResponderRule(
                new MoveAutoResponderRuleRequest
                {
                    RuleId = parseResult.GetRequiredValue(ruleId),
                    Index = parseResult.GetRequiredValue(index)
                },
                cancellationToken),
            parseResult.GetValue(jsonOption),
            WriteMutation));
        return command;
    }

    private static Command CreateRemove(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("remove", ResourceText.Current("CliAutomation.AutoResponderCommands.RemoveOneAutoResponderRule"));
        var ruleId = new Argument<string>("rule-id");
        var yes = Flag("--yes", ResourceText.Current("CliAutomation.AutoResponderCommands.ConfirmRemovalWithoutPrompting"), "-y");
        command.Arguments.Add(ruleId);
        command.Options.Add(yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            if (!CliOutput.Confirm(ResourceText.Current("CliAutomation.AutoResponderCommands.RemoveAutoResponderRule", parseResult.GetRequiredValue(ruleId)), parseResult.GetValue(yes)))
            {
                return Task.FromResult(CommandHelpers.ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(
                () => actions.RemoveAutoResponderRule(parseResult.GetRequiredValue(ruleId), cancellationToken),
                json,
                WriteMutation);
        });
        return command;
    }

    private static Command CreateClear(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("clear", ResourceText.Current("CliAutomation.AutoResponderCommands.RemoveEveryAutoResponderRule"));
        var yes = Flag("--yes", ResourceText.Current("CliAutomation.AutoResponderCommands.ConfirmClearingWithoutPrompting"), "-y");
        command.Options.Add(yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            if (!CliOutput.Confirm(ResourceText.Current("CliAutomation.AutoResponderCommands.ClearAllAutoResponderRules"), parseResult.GetValue(yes)))
            {
                return Task.FromResult(CommandHelpers.ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(() => actions.ClearAutoResponderRules(cancellationToken), json, WriteMutation);
        });
        return command;
    }

    private static Command CreateSave(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("save", ResourceText.Current("CliAutomation.AutoResponderCommands.SaveAllAutoResponderRulesToAnAbsolute"));
        var path = new Argument<string>("path");
        var overwrite = Flag("--overwrite", ResourceText.Current("CliAutomation.AutoResponderCommands.AllowReplacementOfAnExistingFARXFile"));
        var yes = Flag("--yes", ResourceText.Current("Cli.ConfirmReplacementWithoutPrompting"), "-y");
        command.Arguments.Add(path);
        AddOptions(command, overwrite, yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var destination = parseResult.GetRequiredValue(path);
            var allowOverwrite = parseResult.GetValue(overwrite);
            var yesFlag = parseResult.GetValue(yes);
            var exists = File.Exists(destination);
            // Derive replacement consent only from --yes or an affirmative prompt, never from file absence.
            var confirmed = yesFlag;
            if (exists && allowOverwrite)
            {
                confirmed = CliOutput.Confirm(ResourceText.Current("CliAutomation.AutoResponderCommands.ReplaceAutoResponderFile", destination), yesFlag);
                if (!confirmed)
                {
                    return Task.FromResult(CommandHelpers.ConfirmationRequired(json));
                }
            }

            return CliOutput.RunAsync(
                () => actions.SaveAutoResponderRules(destination, allowOverwrite, confirmed, cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.SavedRuleSTo", result.RuleCount, result.Path)));
        });
        return command;
    }

    private static Command CreateLoad(CliActions actions, Option<bool> jsonOption)
    {
        var command = new Command("load", ResourceText.Current("CliAutomation.AutoResponderCommands.ImportAFARXFileOrReplaceThe"));
        var path = new Argument<string>("path");
        var replace = Flag("--replace", ResourceText.Current("CliAutomation.AutoResponderCommands.ReplaceTheCompleteCurrentRuleList"));
        var yes = Flag("--yes", ResourceText.Current("Cli.ConfirmReplacementWithoutPrompting"), "-y");
        command.Arguments.Add(path);
        AddOptions(command, replace, yes);
        command.SetAction((parseResult, cancellationToken) =>
        {
            var json = parseResult.GetValue(jsonOption);
            var replacing = parseResult.GetValue(replace);
            if (replacing && !CliOutput.Confirm(ResourceText.Current("CliAutomation.AutoResponderCommands.ReplaceAllAutoResponderRulesFromThisFARX"), parseResult.GetValue(yes)))
            {
                return Task.FromResult(CommandHelpers.ConfirmationRequired(json));
            }

            return CliOutput.RunAsync(
                () => actions.LoadAutoResponderRules(parseResult.GetRequiredValue(path), replacing, cancellationToken),
                json,
                result => Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.LoadedTotalRuleSFrom", result.RuleCount, result.Path)));
        });
        return command;
    }

    private static void WriteStatus(AutoResponderStatusResponse result)
    {
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.Enabled", result.IsEnabled));
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.PermitFallthrough", result.PermitFallthrough));
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.AcceptCONNECTs", result.AcceptAllConnects));
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.UseLatency", result.UseLatency));
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.Rules", result.RuleCount));
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.UnsavedChanges", result.IsRuleListDirty));
    }

    private static void WriteRules(ListAutoResponderRulesResponse result)
    {
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.Rules2", result.Rules.Count));
        foreach (var rule in result.Rules)
        {
            Console.WriteLine($"{rule.Index,4} {(rule.IsEnabled ? ResourceText.Current("CliAutomation.On") : ResourceText.Current("CliAutomation.Off"))} {CliTerminalText.Sanitize(rule.RuleId)} {CliTerminalText.Sanitize(rule.Match)} -> {CliTerminalText.Sanitize(rule.Action)}");
        }
    }

    private static void WriteMutation(AutoResponderMutationResponse result)
    {
        Console.WriteLine(ResourceText.Current("CliAutomation.AutoResponderCommands.AffectedRules", result.AffectedCount));
        if (result.Rule != null)
        {
            Console.WriteLine($"{result.Rule.Index}: {CliTerminalText.Sanitize(result.Rule.RuleId)} {CliTerminalText.Sanitize(result.Rule.Match)} -> {CliTerminalText.Sanitize(result.Rule.Action)}");
        }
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

    private static void ValidatePair(CommandResult result, Option<bool> positive, Option<bool> negative)
    {
        if (result.GetValue(positive) && result.GetValue(negative))
        {
            result.AddError(ResourceText.Current("CliAutomation.AutoResponderCommands.AndCannotBeCombined", positive.Name, negative.Name));
        }
    }

    private static bool? SelectedPair(ParseResult result, Option<bool> positive, Option<bool> negative)
    {
        return result.GetValue(positive) ? true : result.GetValue(negative) ? false : null;
    }
}
