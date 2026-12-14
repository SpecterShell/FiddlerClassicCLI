// Manages Fiddler Classic AutoResponder configuration, ordered rules, and FARX persistence.
using FiddlerClassicCLI.Localization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed class AutoResponderController
{
    private static class NativeMembers
    {
        public static readonly PropertyInfo? RuleEnabledProperty = TryGetRuleProperty("IsEnabled");
        public static readonly PropertyInfo? RuleMatchProperty = TryGetRuleProperty("sMatch");
        public static readonly PropertyInfo? RuleActionProperty = TryGetRuleProperty("sAction");
        public static readonly PropertyInfo? RuleImportedResponseProperty = TryGetRuleProperty("HasImportedResponse");
        public static readonly MethodInfo? PromoteRuleMethod = TryGetAutoResponderMethod("PromoteRule", typeof(ResponderRule));
        public static readonly MethodInfo? DemoteRuleMethod = TryGetAutoResponderMethod("DemoteRule", typeof(ResponderRule));
        public static readonly MethodInfo? ImportFarxMethod = TryGetAutoResponderMethod("ImportFARX", typeof(string));
    }

    // Use weak-key mapping so runtime rule IDs never extend removed Fiddler ResponderRule lifetimes.
    private readonly ConditionalWeakTable<ResponderRule, string> _ruleIds =
        new ConditionalWeakTable<ResponderRule, string>();

    /// <summary>
    /// Returns the live AutoResponder switches and current rule count.
    /// </summary>
    public AutoResponderStatusResponse GetStatus()
    {
        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            return new AutoResponderStatusResponse
            {
                IsEnabled = responder.IsEnabled,
                PermitFallthrough = responder.PermitFallthrough,
                AcceptAllConnects = responder.AcceptAllConnects,
                UseLatency = responder.UseLatency,
                IsRuleListDirty = responder.IsRuleListDirty,
                RuleCount = responder.Rules.Count
            };
        });
    }

    /// <summary>
    /// Applies only supplied AutoResponder switches and returns the resulting state.
    /// </summary>
    /// <param name="request">The optional switch values to apply.</param>
    public AutoResponderStatusResponse Configure(ConfigureAutoResponderRequest request)
    {
        if (!request.IsEnabled.HasValue
            && !request.PermitFallthrough.HasValue
            && !request.AcceptAllConnects.HasValue
            && !request.UseLatency.HasValue)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.AutoResponderController.Configure.AtLeastOneAutoResponderSettingIs")), "BridgeErrors.AutoResponderController.Configure.AtLeastOneAutoResponderSettingIs");
        }

        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            if (request.IsEnabled.HasValue)
            {
                responder.IsEnabled = request.IsEnabled.Value;
            }

            if (request.PermitFallthrough.HasValue)
            {
                responder.PermitFallthrough = request.PermitFallthrough.Value;
            }

            if (request.AcceptAllConnects.HasValue)
            {
                responder.AcceptAllConnects = request.AcceptAllConnects.Value;
            }

            if (request.UseLatency.HasValue)
            {
                responder.UseLatency = request.UseLatency.Value;
            }

            return new AutoResponderStatusResponse
            {
                IsEnabled = responder.IsEnabled,
                PermitFallthrough = responder.PermitFallthrough,
                AcceptAllConnects = responder.AcceptAllConnects,
                UseLatency = responder.UseLatency,
                IsRuleListDirty = responder.IsRuleListDirty,
                RuleCount = responder.Rules.Count
            };
        });
    }

    /// <summary>
    /// Lists every AutoResponder rule in evaluation order with runtime-stable IDs.
    /// </summary>
    public ListAutoResponderRulesResponse ListRules()
    {
        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            return new ListAutoResponderRulesResponse
            {
                Rules = responder.Rules.Select((rule, index) => ToDto(rule, index)).ToList()
            };
        });
    }

    /// <summary>
    /// Appends one enabled or disabled AutoResponder match/action rule.
    /// </summary>
    /// <param name="request">The exact match, action, and optional rule metadata.</param>
    public AutoResponderMutationResponse AddRule(AddAutoResponderRuleRequest request)
    {
        ValidateRuleText(request.Match, nameof(request.Match));
        ValidateRuleText(request.Action, nameof(request.Action));
        ValidateComment(request.Comment);
        ValidateLatency(request.LatencyMilliseconds);

        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            if (responder.Rules.Count >= ProtocolConstants.MaxAutoResponderRules)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.Conflict,
                    ResourceText.English("BridgeErrors.AutoResponderController.AddRule.AutoResponderIsLimitedToRulesThrough", ProtocolConstants.MaxAutoResponderRules)), "BridgeErrors.AutoResponderController.AddRule.AutoResponderIsLimitedToRulesThrough", ProtocolConstants.MaxAutoResponderRules);
            }

            // Preflight projection getters before mutating Fiddler's live rule list.
            PreflightDtoAccessors();

            var rule = responder.AddRule(request.Match, request.Action, request.IsEnabled)
                ?? throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Internal, ResourceText.English("BridgeErrors.AutoResponderController.AddRule.FiddlerDidNotCreateTheAutoResponder")), "BridgeErrors.AutoResponderController.AddRule.FiddlerDidNotCreateTheAutoResponder");
            rule.sComment = request.Comment ?? string.Empty;
            rule.bDisableOnMatch = request.DisableOnMatch;
            rule.iLatency = request.LatencyMilliseconds;
            responder.IsRuleListDirty = true;
            return new AutoResponderMutationResponse
            {
                AffectedCount = 1,
                Rule = ToDto(rule, responder.Rules.IndexOf(rule))
            };
        });
    }

    /// <summary>
    /// Updates only supplied fields on a rule identified by its runtime ID.
    /// </summary>
    /// <param name="request">The rule ID and optional replacement fields.</param>
    public AutoResponderMutationResponse UpdateRule(UpdateAutoResponderRuleRequest request)
    {
        ValidateRuleId(request.RuleId);
        if (request.Match != null)
        {
            ValidateRuleText(request.Match, nameof(request.Match));
        }

        if (request.Action != null)
        {
            ValidateRuleText(request.Action, nameof(request.Action));
        }

        if (request.SetComment)
        {
            ValidateComment(request.Comment);
        }

        if (request.LatencyMilliseconds.HasValue)
        {
            ValidateLatency(request.LatencyMilliseconds.Value);
        }

        if (request.Match == null
            && request.Action == null
            && !request.IsEnabled.HasValue
            && !request.SetComment
            && !request.DisableOnMatch.HasValue
            && !request.LatencyMilliseconds.HasValue)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.AutoResponderController.UpdateRule.AtLeastOneAutoResponderRuleField")), "BridgeErrors.AutoResponderController.UpdateRule.AtLeastOneAutoResponderRuleField");
        }

        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            var rule = FindRule(responder, request.RuleId);
            // Resolve and verify every reflective getter/setter before mutating any field on the live rule.
            var matchProperty = request.Match != null ? RequireWritableProperty(NativeMembers.RuleMatchProperty, "ResponderRule.sMatch") : null;
            var actionProperty = request.Action != null ? RequireWritableProperty(NativeMembers.RuleActionProperty, "ResponderRule.sAction") : null;
            var enabledProperty = request.IsEnabled.HasValue ? RequireWritableProperty(NativeMembers.RuleEnabledProperty, "ResponderRule.IsEnabled") : null;
            PreflightDtoAccessors();

            if (matchProperty != null)
            {
                matchProperty.SetValue(rule, request.Match, index: null);
            }

            if (actionProperty != null)
            {
                actionProperty.SetValue(rule, request.Action, index: null);
            }

            if (enabledProperty != null)
            {
                enabledProperty.SetValue(rule, request.IsEnabled!.Value, index: null);
            }

            if (request.SetComment)
            {
                rule.sComment = request.Comment ?? string.Empty;
            }

            if (request.DisableOnMatch.HasValue)
            {
                rule.bDisableOnMatch = request.DisableOnMatch.Value;
            }

            if (request.LatencyMilliseconds.HasValue)
            {
                rule.iLatency = request.LatencyMilliseconds.Value;
            }

            responder.IsRuleListDirty = true;
            return new AutoResponderMutationResponse
            {
                AffectedCount = 1,
                Rule = ToDto(rule, responder.Rules.IndexOf(rule))
            };
        });
    }

    /// <summary>
    /// Moves one rule to a zero-based evaluation index.
    /// </summary>
    /// <param name="request">The rule ID and destination index.</param>
    public AutoResponderMutationResponse MoveRule(MoveAutoResponderRuleRequest request)
    {
        ValidateRuleId(request.RuleId);
        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            if (request.Index < 0 || request.Index >= responder.Rules.Count)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.InvalidRequest,
                    ResourceText.English("BridgeErrors.AutoResponderController.MoveRule.RuleIndexMustBeBetweenAnd", Math.Max(0, responder.Rules.Count - 1))), "BridgeErrors.AutoResponderController.MoveRule.RuleIndexMustBeBetweenAnd", Math.Max(0, responder.Rules.Count - 1));
            }

            var rule = FindRule(responder, request.RuleId);
            // Preflight DTO projection getters before changing native rule priority.
            PreflightDtoAccessors();
            MoveRuleUsingFiddler(responder, rule, request.Index);
            responder.IsRuleListDirty = true;
            return new AutoResponderMutationResponse
            {
                AffectedCount = 1,
                Rule = ToDto(rule, responder.Rules.IndexOf(rule))
            };
        });
    }

    /// <summary>
    /// Removes one AutoResponder rule after explicit confirmation.
    /// </summary>
    /// <param name="request">The rule ID and destructive confirmation.</param>
    public AutoResponderMutationResponse RemoveRule(RemoveAutoResponderRuleRequest request)
    {
        RequireConfirmation(request.Confirm, "BridgeErrors.RemoveRuleConfirmation");
        ValidateRuleId(request.RuleId);
        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            var rule = FindRule(responder, request.RuleId);
            if (!responder.RemoveRule(rule))
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Internal, ResourceText.English("BridgeErrors.AutoResponderController.RemoveRule.FiddlerDidNotRemoveTheAutoResponder")), "BridgeErrors.AutoResponderController.RemoveRule.FiddlerDidNotRemoveTheAutoResponder");
            }

            _ruleIds.Remove(rule);
            responder.IsRuleListDirty = true;
            return new AutoResponderMutationResponse { AffectedCount = 1 };
        });
    }

    /// <summary>
    /// Removes every AutoResponder rule after explicit confirmation.
    /// </summary>
    /// <param name="request">The destructive confirmation.</param>
    public AutoResponderMutationResponse ClearRules(ClearAutoResponderRulesRequest request)
    {
        RequireConfirmation(request.Confirm, "BridgeErrors.ClearRulesConfirmation");
        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            var count = responder.Rules.Count;
            foreach (var rule in responder.Rules)
            {
                _ruleIds.Remove(rule);
            }

            responder.ClearRules();
            responder.IsRuleListDirty = true;
            return new AutoResponderMutationResponse { AffectedCount = count };
        });
    }

    /// <summary>
    /// Saves the complete ordered rule list to an absolute FARX path.
    /// </summary>
    /// <param name="request">The path and explicit overwrite controls.</param>
    public AutoResponderRulesFileResponse SaveRules(SaveAutoResponderRulesRequest request)
    {
        var path = ValidatePath(request.Path, mustExist: false);
        if (File.Exists(path))
        {
            if (!request.Overwrite)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Conflict, ResourceText.English("BridgeErrors.AutoResponderController.SaveRules.AutoResponderFileAlreadyExists", path)), "BridgeErrors.AutoResponderController.SaveRules.AutoResponderFileAlreadyExists", path);
            }

            RequireConfirmation(request.ConfirmOverwrite, "BridgeErrors.ReplaceRulesFileConfirmation");
        }

        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            using (var staging = StagedFilePublisher.CreateStagingWorkspace(path, ".farx"))
            {
                if (!responder.SaveRules(staging.StagedPath))
                {
                    throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Internal, ResourceText.English("BridgeErrors.AutoResponderController.SaveRules.FiddlerDidNotSaveTheAutoResponder")), "BridgeErrors.AutoResponderController.SaveRules.FiddlerDidNotSaveTheAutoResponder");
                }

                StagedFilePublisher.Publish(
                    staging,
                    path,
                    request.Overwrite,
                    request.ConfirmOverwrite,
                    "BridgeErrors.AutoResponderController.SaveRules.AutoResponderFileAlreadyExists",
                    "BridgeErrors.ReplaceRulesFileConfirmation");
                responder.IsRuleListDirty = false;
            }

            return new AutoResponderRulesFileResponse { Path = path, RuleCount = responder.Rules.Count };
        });
    }

    /// <summary>
    /// Imports a FARX file or replaces the current ordered rule list after confirmation.
    /// </summary>
    /// <param name="request">The source path and replacement controls.</param>
    public AutoResponderRulesFileResponse LoadRules(LoadAutoResponderRulesRequest request)
    {
        var path = ValidatePath(request.Path, mustExist: true);
        if (request.Replace)
        {
            RequireConfirmation(request.ConfirmReplace, "BridgeErrors.ReplaceAllRulesConfirmation");
        }

        var importMethod = request.Replace
            ? null
            : RequireMember(NativeMembers.ImportFarxMethod, "AutoResponder.ImportFARX");

        return FiddlerThread.Invoke(() =>
        {
            var responder = GetResponder();
            var originalDirty = responder.IsRuleListDirty;
            var rollbackDirectory = UserFileSecurity.EnsureCurrentUserDirectory(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FiddlerClassicCLI",
                "rollback"));
            var rollbackPath = Path.Combine(
                rollbackDirectory,
                $"autoresponder-rollback-{Guid.NewGuid():N}.farx");
            var snapshotSaved = false;
            var retainRollback = false;
            try
            {
                if (!responder.SaveRules(rollbackPath))
                {
                    throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Internal, ResourceText.English("BridgeErrors.AutoResponderController.LoadRules.FiddlerCouldNotSnapshotTheCurrent")), "BridgeErrors.AutoResponderController.LoadRules.FiddlerCouldNotSnapshotTheCurrent");
                }

                UserFileSecurity.ApplyCurrentUserFileAcl(rollbackPath);
                snapshotSaved = true;

                if (request.Replace)
                {
                    responder.ClearRules();
                }

                var loaded = request.Replace
                    ? responder.LoadRules(path, false)
                    : (bool)(importMethod!.Invoke(responder, new object[] { path }) ?? false);
                if (!loaded)
                {
                    throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.AutoResponderController.LoadRules.FiddlerCouldNotLoadTheFARX")), "BridgeErrors.AutoResponderController.LoadRules.FiddlerCouldNotLoadTheFARX");
                }

                if (responder.Rules.Count > ProtocolConstants.MaxAutoResponderRules)
                {
                    throw ResourceErrors.Attach(new BridgeOperationException(
                        ErrorCodes.Conflict,
                        ResourceText.English("BridgeErrors.AutoResponderController.LoadRules.TheLoadedRuleListExceedsRules", ProtocolConstants.MaxAutoResponderRules)), "BridgeErrors.AutoResponderController.LoadRules.TheLoadedRuleListExceedsRules", ProtocolConstants.MaxAutoResponderRules);
                }
            }
            catch
            {
                if (snapshotSaved)
                {
                    var restored = false;
                    try
                    {
                        responder.ClearRules();
                        restored = responder.LoadRules(rollbackPath, false);
                    }
                    catch (Exception restoreException)
                    {
                        FiddlerApplication.Log.LogString(
                            $"[FiddlerClassicCLI] AutoResponder rollback threw {restoreException.GetType().FullName} (0x{restoreException.HResult:X8}). Retained private rollback snapshot.");
                    }

                    if (restored)
                    {
                        responder.IsRuleListDirty = originalDirty;
                    }
                    else
                    {
                        retainRollback = true;
                        responder.IsRuleListDirty = true;
                        FiddlerApplication.Log.LogString("[FiddlerClassicCLI] Failed to restore AutoResponder rules after a FARX load error. Retained private rollback snapshot.");
                        throw ResourceErrors.Attach(
                            new BridgeOperationException(
                                ErrorCodes.Internal,
                                ResourceText.English("BridgeErrors.AutoResponderController.LoadRules.RollbackFailedRetained", rollbackPath)),
                            "BridgeErrors.AutoResponderController.LoadRules.RollbackFailedRetained",
                            rollbackPath);
                    }
                }

                throw;
            }
            finally
            {
                if (!retainRollback)
                {
                    TryDeleteRollbackSnapshot(rollbackPath);
                }
            }

            responder.IsRuleListDirty = true;
            return new AutoResponderRulesFileResponse { Path = path, RuleCount = responder.Rules.Count };
        });
    }

    private static AutoResponder GetResponder()
    {
        return FiddlerApplication.oAutoResponder
            ?? throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Unavailable, ResourceText.English("BridgeErrors.AutoResponderController.GetResponder.FiddlerSAutoResponderIsNotAvailable")), "BridgeErrors.AutoResponderController.GetResponder.FiddlerSAutoResponderIsNotAvailable");
    }

    internal static void TryDeleteRollbackSnapshot(string rollbackPath, Action<string>? log = null)
    {
        try
        {
            if (File.Exists(rollbackPath))
            {
                File.Delete(rollbackPath);
            }
        }
        catch (Exception cleanupException)
        {
            try
            {
                var message = $"[FiddlerClassicCLI] Could not delete temporary AutoResponder rollback snapshot: {cleanupException.GetType().FullName} (0x{cleanupException.HResult:X8}).";
                if (log != null)
                {
                    log(message);
                }
                else
                {
                    WriteFiddlerLog(message);
                }
            }
            catch
            {
                // Never allow rollback cleanup logging to mask the primary load or rollback outcome.
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WriteFiddlerLog(string message)
    {
        FiddlerApplication.Log.LogString(message);
    }

    private ResponderRule FindRule(AutoResponder responder, string ruleId)
    {
        foreach (var rule in responder.Rules)
        {
            if (string.Equals(GetOrCreateRuleId(rule), ruleId, StringComparison.Ordinal))
            {
                return rule;
            }
        }

        throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.AutoResponderController.FindRule.AutoResponderRuleWasNotFound", ruleId)), "BridgeErrors.AutoResponderController.FindRule.AutoResponderRuleWasNotFound", ruleId);
    }

    private string GetOrCreateRuleId(ResponderRule rule)
    {
        return _ruleIds.GetValue(rule, _ => Guid.NewGuid().ToString("N"));
    }

    private AutoResponderRuleDto ToDto(ResponderRule rule, int index)
    {
        var enabledProperty = RequireReadableProperty(NativeMembers.RuleEnabledProperty, "ResponderRule.IsEnabled");
        var importedResponseProperty = RequireReadableProperty(NativeMembers.RuleImportedResponseProperty, "ResponderRule.HasImportedResponse");
        return new AutoResponderRuleDto
        {
            RuleId = GetOrCreateRuleId(rule),
            Index = index,
            Match = rule.sMatch,
            Action = rule.sAction,
            IsEnabled = (bool)(enabledProperty.GetValue(rule, index: null) ?? false),
            Comment = string.IsNullOrEmpty(rule.sComment) ? null : rule.sComment,
            DisableOnMatch = rule.bDisableOnMatch,
            LatencyMilliseconds = rule.iLatency,
            HasImportedResponse = (bool)(importedResponseProperty.GetValue(rule, index: null) ?? false)
        };
    }

    private static void PreflightDtoAccessors()
    {
        RequireReadableProperty(NativeMembers.RuleEnabledProperty, "ResponderRule.IsEnabled");
        RequireReadableProperty(NativeMembers.RuleImportedResponseProperty, "ResponderRule.HasImportedResponse");
    }

    private static PropertyInfo RequireReadableProperty(PropertyInfo? property, string memberName)
    {
        return property != null && property.CanRead
            ? property
            : throw UnavailableMember(memberName);
    }

    private static PropertyInfo RequireWritableProperty(PropertyInfo? property, string memberName)
    {
        return property != null && property.CanWrite
            ? property
            : throw UnavailableMember(memberName);
    }

    private static BridgeOperationException UnavailableMember(string memberName)
    {
        return ResourceErrors.Attach(
            new BridgeOperationException(
                ErrorCodes.Unavailable,
                ResourceText.English("BridgeErrors.FiddlerInternalMemberUnavailable", memberName)),
            "BridgeErrors.FiddlerInternalMemberUnavailable",
            memberName);
    }

    private static PropertyInfo? TryGetRuleProperty(string name)
    {
        return typeof(ResponderRule).GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    }

    /// <summary>
    /// Moves a rule one native priority step at a time so Fiddler retains its own grouping and UI bookkeeping.
    /// </summary>
    /// <param name="responder">The live Fiddler AutoResponder engine.</param>
    /// <param name="rule">The rule whose priority is changing.</param>
    /// <param name="targetIndex">The requested zero-based position in Fiddler's flattened rule order.</param>
    private static void MoveRuleUsingFiddler(AutoResponder responder, ResponderRule rule, int targetIndex)
    {
        var currentIndex = responder.Rules.IndexOf(rule);
        if (currentIndex == targetIndex)
        {
            return;
        }

        // Resolve the required native reorder method before changing rule priority.
        var movingEarlier = currentIndex > targetIndex;
        var method = movingEarlier
            ? RequireMember(NativeMembers.PromoteRuleMethod, "AutoResponder.PromoteRule")
            : RequireMember(NativeMembers.DemoteRuleMethod, "AutoResponder.DemoteRule");

        while (currentIndex != targetIndex)
        {
            var stepEarlier = currentIndex > targetIndex;
            var stepMethod = stepEarlier == movingEarlier
                ? method
                : stepEarlier
                    ? RequireMember(NativeMembers.PromoteRuleMethod, "AutoResponder.PromoteRule")
                    : RequireMember(NativeMembers.DemoteRuleMethod, "AutoResponder.DemoteRule");
            var moved = (bool)(stepMethod.Invoke(responder, new object[] { rule }) ?? false);
            var nextIndex = responder.Rules.IndexOf(rule);
            if (!moved
                || nextIndex < 0
                || (stepEarlier && nextIndex >= currentIndex)
                || (!stepEarlier && nextIndex <= currentIndex))
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.Conflict,
                    ResourceText.English("BridgeErrors.AutoResponderController.MoveRuleUsingFiddler.FiddlerCouldNotMoveTheAutoResponder", targetIndex)), "BridgeErrors.AutoResponderController.MoveRuleUsingFiddler.FiddlerCouldNotMoveTheAutoResponder", targetIndex);
            }

            currentIndex = nextIndex;
        }
    }

    /// <summary>
    /// Resolves a non-public AutoResponder operation used by Fiddler's own rule editor.
    /// </summary>
    /// <param name="name">The runtime method name.</param>
    /// <param name="parameterTypes">The exact method parameter types.</param>
    private static MethodInfo? TryGetAutoResponderMethod(string name, params Type[] parameterTypes)
    {
        return typeof(AutoResponder).GetMethod(
            name,
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: parameterTypes,
            modifiers: null);
    }

    private static T RequireMember<T>(T? member, string memberName)
        where T : class
    {
        return member ?? throw ResourceErrors.Attach(
            new BridgeOperationException(
                ErrorCodes.Unavailable,
                ResourceText.English("BridgeErrors.FiddlerInternalMemberUnavailable", memberName)),
            "BridgeErrors.FiddlerInternalMemberUnavailable",
            memberName);
    }

    private static void ValidateRuleId(string ruleId)
    {
        if (string.IsNullOrWhiteSpace(ruleId) || ruleId.Length > 64)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.AutoResponderController.ValidateRuleId.TheAutoResponderRuleIDIsInvalid")), "BridgeErrors.AutoResponderController.ValidateRuleId.TheAutoResponderRuleIDIsInvalid");
        }
    }

    private static void ValidateRuleText(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)
            || value.Length > ProtocolConstants.MaxAutoResponderTextLength
            || value.IndexOfAny(new[] { '\r', '\n' }) >= 0)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.AutoResponderController.ValidateRuleText.AutoResponderMustBeNonEmptySingle", field, ProtocolConstants.MaxAutoResponderTextLength)), "BridgeErrors.AutoResponderController.ValidateRuleText.AutoResponderMustBeNonEmptySingle", field, ProtocolConstants.MaxAutoResponderTextLength);
        }
    }

    private static void ValidateComment(string? comment)
    {
        if (comment != null
            && (comment.Length > ProtocolConstants.MaxAutoResponderTextLength
                || comment.IndexOfAny(new[] { '\r', '\n' }) >= 0))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.AutoResponderController.ValidateComment.AutoResponderCommentsMustBeSingleLine", ProtocolConstants.MaxAutoResponderTextLength)), "BridgeErrors.AutoResponderController.ValidateComment.AutoResponderCommentsMustBeSingleLine", ProtocolConstants.MaxAutoResponderTextLength);
        }
    }

    private static void ValidateLatency(int latencyMilliseconds)
    {
        if (latencyMilliseconds < 0 || latencyMilliseconds > ProtocolConstants.MaxBreakpointHoldMilliseconds)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.AutoResponderController.ValidateLatency.RuleLatencyMustBeBetweenAnd", ProtocolConstants.MaxBreakpointHoldMilliseconds)), "BridgeErrors.AutoResponderController.ValidateLatency.RuleLatencyMustBeBetweenAnd", ProtocolConstants.MaxBreakpointHoldMilliseconds);
        }
    }

    private static string ValidatePath(string path, bool mustExist)
    {
        var failure = new BridgeError();
        if (!AutoResponderPaths.TryValidate(path, mustExist, out var fullPath, out var errorCode, out var errorMessage, failure))
        {
            throw ResourceErrors.From(failure, new BridgeOperationException(errorCode, errorMessage));
        }

        return fullPath;
    }

    private static void RequireConfirmation(bool confirmed, string key)
    {
        if (!confirmed)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.ConfirmationRequired, ResourceText.English(key)), key);
        }
    }
}
