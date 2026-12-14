// Exposes safety-annotated Fiddler AutoResponder configuration and rule operations as MCP tools.
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
using ModelContextProtocol.Server;

namespace FiddlerClassicCLI.Host.Mcp;

[McpServerToolType]
internal sealed class AutoResponderTools
{
    private readonly IBridgeClient _bridgeClient;

    /// <summary>
    /// Creates the AutoResponder MCP tool set over the shared bridge client.
    /// </summary>
    /// <param name="bridgeClient">Sends typed operations to the loaded Fiddler extension.</param>
    public AutoResponderTools(IBridgeClient bridgeClient)
    {
        _bridgeClient = bridgeClient;
    }

    [McpServerTool(Name = "get_autoresponder_status", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.GetFiddlerAutoResponderSwitchesRuleCountAnd")]
    public Task<AutoResponderStatusResponse> GetStatus(CancellationToken cancellationToken)
    {
        return _bridgeClient.SendAsync<EmptyRequest, AutoResponderStatusResponse>(
            Operations.GetAutoResponder,
            new EmptyRequest(),
            cancellationToken);
    }

    /// <summary>
    /// Updates only supplied AutoResponder behavior switches.
    /// </summary>
    /// <param name="isEnabled">Whether AutoResponder evaluates rules.</param>
    /// <param name="permitFallthrough">Whether unmatched requests continue to the network.</param>
    /// <param name="acceptAllConnects">Whether unmatched CONNECT tunnels are accepted.</param>
    /// <param name="useLatency">Whether per-rule latency is applied.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "configure_autoresponder", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.UpdateSuppliedAutoResponderSwitchesThisCanChange")]
    public Task<AutoResponderStatusResponse> Configure(
        [ResourceDescription("Mcp.AutoResponderTools.EnableOrDisableAutoResponderOmitToPreserve")] bool? isEnabled = null,
        [ResourceDescription("Mcp.AutoResponderTools.PermitUnmatchedRequestsToReachTheNetwork")] bool? permitFallthrough = null,
        [ResourceDescription("Mcp.AutoResponderTools.AcceptUnmatchedCONNECTTunnelsOmitToPreserve")] bool? acceptAllConnects = null,
        [ResourceDescription("Mcp.AutoResponderTools.ApplyPerRuleLatencyOmitToPreserve")] bool? useLatency = null,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<ConfigureAutoResponderRequest, AutoResponderStatusResponse>(
            Operations.ConfigureAutoResponder,
            new ConfigureAutoResponderRequest
            {
                IsEnabled = isEnabled,
                PermitFallthrough = permitFallthrough,
                AcceptAllConnects = acceptAllConnects,
                UseLatency = useLatency
            },
            cancellationToken);
    }

    [McpServerTool(Name = "list_autoresponder_rules", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.ListEveryAutoResponderRuleInEvaluationOrder")]
    public Task<ListAutoResponderRulesResponse> ListRules(CancellationToken cancellationToken)
    {
        return _bridgeClient.SendAsync<EmptyRequest, ListAutoResponderRulesResponse>(
            Operations.ListAutoResponderRules,
            new EmptyRequest(),
            cancellationToken);
    }

    /// <summary>
    /// Appends one raw Fiddler AutoResponder match/action rule.
    /// </summary>
    /// <param name="match">The exact Fiddler match expression.</param>
    /// <param name="action">The exact Fiddler action string.</param>
    /// <param name="isEnabled">Whether the new rule is active.</param>
    /// <param name="comment">An optional single-line comment.</param>
    /// <param name="disableOnMatch">Whether Fiddler disables the rule after a match.</param>
    /// <param name="latencyMs">The optional rule latency.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "add_autoresponder_rule", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.AppendARawFiddlerAutoResponderRuleActions")]
    public Task<AutoResponderMutationResponse> AddRule(
        [ResourceDescription("Mcp.AutoResponderTools.FiddlerAutoResponderMatchExpression")] string match,
        [ResourceDescription("Mcp.AutoResponderTools.FiddlerAutoResponderActionString")] string action,
        [ResourceDescription("Mcp.AutoResponderTools.CreateTheRuleEnabled")] bool isEnabled = true,
        [ResourceDescription("Mcp.AutoResponderTools.OptionalSingleLineRuleComment")] string? comment = null,
        [ResourceDescription("Mcp.AutoResponderTools.DisableTheRuleAfterItsFirstMatch")] bool disableOnMatch = false,
        [ResourceDescription("Mcp.AutoResponderTools.RuleLatencyInMillisecondsFrom0Through")] int latencyMs = 0,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<AddAutoResponderRuleRequest, AutoResponderMutationResponse>(
            Operations.AddAutoResponderRule,
            new AddAutoResponderRuleRequest
            {
                Match = match,
                Action = action,
                IsEnabled = isEnabled,
                Comment = comment,
                DisableOnMatch = disableOnMatch,
                LatencyMilliseconds = latencyMs
            },
            cancellationToken);
    }

    /// <summary>
    /// Updates selected fields on an existing AutoResponder rule.
    /// </summary>
    /// <param name="ruleId">The runtime ID returned by list_autoresponder_rules.</param>
    /// <param name="match">The optional replacement match expression.</param>
    /// <param name="action">The optional replacement action string.</param>
    /// <param name="isEnabled">The optional enabled state.</param>
    /// <param name="comment">The optional replacement comment.</param>
    /// <param name="setComment">Whether comment should be applied, including null to clear it.</param>
    /// <param name="disableOnMatch">The optional disable-after-match state.</param>
    /// <param name="latencyMs">The optional replacement latency.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "update_autoresponder_rule", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.UpdateSelectedFieldsOnOneAutoResponderRule")]
    public Task<AutoResponderMutationResponse> UpdateRule(
        [ResourceDescription("Mcp.AutoResponderTools.RuleIDReturnedByListAutoresponderRules")] string ruleId,
        [ResourceDescription("Mcp.AutoResponderTools.ReplacementMatchExpressionOmitToPreserve")] string? match = null,
        [ResourceDescription("Mcp.AutoResponderTools.ReplacementActionStringOmitToPreserve")] string? action = null,
        [ResourceDescription("Mcp.AutoResponderTools.ReplacementEnabledStateOmitToPreserve")] bool? isEnabled = null,
        [ResourceDescription("Mcp.AutoResponderTools.ReplacementCommentUseSetCommentTrueWithNull")] string? comment = null,
        [ResourceDescription("Mcp.AutoResponderTools.ApplyTheCommentArgumentIncludingNullTo")] bool setComment = false,
        [ResourceDescription("Mcp.AutoResponderTools.ReplacementDisableAfterMatchStateOmitTo")] bool? disableOnMatch = null,
        [ResourceDescription("Mcp.AutoResponderTools.ReplacementLatencyInMillisecondsOmitToPreserve")] int? latencyMs = null,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<UpdateAutoResponderRuleRequest, AutoResponderMutationResponse>(
            Operations.UpdateAutoResponderRule,
            new UpdateAutoResponderRuleRequest
            {
                RuleId = ruleId,
                Match = match,
                Action = action,
                IsEnabled = isEnabled,
                Comment = comment,
                SetComment = setComment || comment != null,
                DisableOnMatch = disableOnMatch,
                LatencyMilliseconds = latencyMs
            },
            cancellationToken);
    }

    [McpServerTool(Name = "move_autoresponder_rule", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.MoveOneAutoResponderRuleToAZero")]
    public Task<AutoResponderMutationResponse> MoveRule(
        [ResourceDescription("Mcp.AutoResponderTools.RuleIDReturnedByListAutoresponderRules")] string ruleId,
        [ResourceDescription("Mcp.AutoResponderTools.ZeroBasedDestinationIndex")] int index,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<MoveAutoResponderRuleRequest, AutoResponderMutationResponse>(
            Operations.MoveAutoResponderRule,
            new MoveAutoResponderRuleRequest { RuleId = ruleId, Index = index },
            cancellationToken);
    }

    [McpServerTool(Name = "remove_autoresponder_rule", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.PermanentlyRemoveOneAutoResponderRuleRequiresConfirm")]
    public Task<AutoResponderMutationResponse> RemoveRule(
        [ResourceDescription("Mcp.AutoResponderTools.RuleIDReturnedByListAutoresponderRules")] string ruleId,
        [ResourceDescription("Mcp.AutoResponderTools.MustBeTrueToConfirmRuleRemoval")] bool confirm,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<RemoveAutoResponderRuleRequest, AutoResponderMutationResponse>(
            Operations.RemoveAutoResponderRule,
            new RemoveAutoResponderRuleRequest { RuleId = ruleId, Confirm = confirm },
            cancellationToken);
    }

    [McpServerTool(Name = "clear_autoresponder_rules", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.PermanentlyRemoveEveryAutoResponderRuleRequiresConfirm")]
    public Task<AutoResponderMutationResponse> ClearRules(
        [ResourceDescription("Mcp.AutoResponderTools.MustBeTrueToConfirmClearingEvery")] bool confirm,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<ClearAutoResponderRulesRequest, AutoResponderMutationResponse>(
            Operations.ClearAutoResponderRules,
            new ClearAutoResponderRulesRequest { Confirm = confirm },
            cancellationToken);
    }

    [McpServerTool(Name = "save_autoresponder_rules", ReadOnly = false, Destructive = true, Idempotent = false, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.SaveEveryRuleToAnAbsoluteFarx")]
    public Task<AutoResponderRulesFileResponse> SaveRules(
        [ResourceDescription("Mcp.AutoResponderTools.AbsoluteDestinationPathEndingInFarx")] string path,
        [ResourceDescription("Mcp.AutoResponderTools.AllowReplacementOfAnExistingFile")] bool overwrite = false,
        [ResourceDescription("Mcp.AutoResponderTools.ExplicitlyConfirmReplacementOfAnExistingFile")] bool confirmOverwrite = false,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<SaveAutoResponderRulesRequest, AutoResponderRulesFileResponse>(
            Operations.SaveAutoResponderRules,
            new SaveAutoResponderRulesRequest
            {
                Path = path,
                Overwrite = overwrite,
                ConfirmOverwrite = confirmOverwrite
            },
            cancellationToken);
    }

    [McpServerTool(Name = "load_autoresponder_rules", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.AutoResponderTools.ImportAnAbsoluteFarxFileOrReplace")]
    public Task<AutoResponderRulesFileResponse> LoadRules(
        [ResourceDescription("Mcp.AutoResponderTools.AbsoluteSourcePathEndingInFarx")] string path,
        [ResourceDescription("Mcp.AutoResponderTools.ReplaceAllCurrentRulesWhenTrueFalse")] bool replace = false,
        [ResourceDescription("Mcp.AutoResponderTools.MustBeTrueWhenReplaceTrue")] bool confirmReplace = false,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<LoadAutoResponderRulesRequest, AutoResponderRulesFileResponse>(
            Operations.LoadAutoResponderRules,
            new LoadAutoResponderRulesRequest
            {
                Path = path,
                Replace = replace,
                ConfirmReplace = confirmReplace
            },
            cancellationToken);
    }
}
