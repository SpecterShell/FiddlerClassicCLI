// Manages breakpoint arm matching, session state transitions, pending pause intake, and completion timeouts.
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BreakpointController
{
    internal bool TryArmSession(IBreakpointSession session, string stage)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return false;
            }

            var match = _arms.FirstOrDefault(entry =>
                string.Equals(entry.Dto.Stage, stage, StringComparison.Ordinal)
                && MatchesSession(session, stage, entry.Dto.Filter));
            if (match == null)
            {
                return false;
            }

            if (match.Dto.OneShot)
            {
                _arms.Remove(match);
            }

            if (_armedSessions.Count >= ProtocolConstants.MaxPendingBreakpoints)
            {
                PruneDeadArmedSessionsLocked();
            }

            if (!_armedSessions.TryGetValue(session.Id, out var armedState))
            {
                armedState = new ArmedSessionState { SessionRef = new WeakReference<IBreakpointSession>(session) };
                _armedSessions[session.Id] = armedState;
            }
            else
            {
                armedState.SessionRef = new WeakReference<IBreakpointSession>(session);
            }

            // Apply flags while holding _gate so concurrent Dispose() cannot interleave and leave an unmanaged pause.
            if (string.Equals(stage, BreakpointStages.Request, StringComparison.Ordinal))
            {
                armedState.RequestArmed = true;
                session.SetFlag(RequestArmFlag, match.Dto.ArmId);
                session.SetFlag(RequestHoldFlag, match.Dto.HoldMilliseconds.ToString(CultureInfo.InvariantCulture));
                session.SetFlag("x-breakrequest", BreakFlagOwnerValue);
            }
            else
            {
                armedState.ResponseArmed = true;
                session.SetFlag(ResponseArmFlag, match.Dto.ArmId);
                session.SetFlag(ResponseHoldFlag, match.Dto.HoldMilliseconds.ToString(CultureInfo.InvariantCulture));
                session.SetFlag("x-breakresponse", BreakFlagOwnerValue);
            }

            return true;
        }
    }

    private void PruneDeadArmedSessionsLocked()
    {
        List<int>? deadIds = null;
        foreach (var pair in _armedSessions)
        {
            if (!pair.Value.SessionRef.TryGetTarget(out _))
            {
                deadIds ??= new List<int>();
                deadIds.Add(pair.Key);
            }
        }

        if (deadIds != null)
        {
            foreach (var id in deadIds)
            {
                _armedSessions.Remove(id);
            }
        }
    }

    internal void HandleStateChanged(
        IBreakpointSession session,
        BreakpointSessionState oldState,
        BreakpointSessionState newState,
        Action? detachNativeHandler = null)
    {
        if (newState == BreakpointSessionState.HandTamperRequest)
        {
            AddPending(session, BreakpointStages.Request);
        }
        else if (newState == BreakpointSessionState.HandTamperResponse)
        {
            AddPending(session, BreakpointStages.Response);
        }
        else if (newState == BreakpointSessionState.Done || newState == BreakpointSessionState.Aborted)
        {
            var wasTracked = false;
            lock (_gate)
            {
                RemovePendingForSession(session.Id);
                _armedSessions.Remove(session.Id);
                wasTracked = _trackedSessionIds.Remove(session.Id);
            }

            if (wasTracked)
            {
                detachNativeHandler?.Invoke();
            }
        }
        else if (oldState == BreakpointSessionState.HandTamperRequest
            || oldState == BreakpointSessionState.HandTamperResponse)
        {
            lock (_gate)
            {
                if (oldState == BreakpointSessionState.HandTamperRequest)
                {
                    RemovePendingForStage(session.Id, BreakpointStages.Request);
                    ClearArmedStageLocked(session.Id, BreakpointStages.Request);
                }

                if (oldState == BreakpointSessionState.HandTamperResponse)
                {
                    RemovePendingForStage(session.Id, BreakpointStages.Response);
                    ClearArmedStageLocked(session.Id, BreakpointStages.Response);
                }
            }
        }
    }

    private void ClearArmedStageLocked(int sessionId, string stage)
    {
        if (!_armedSessions.TryGetValue(sessionId, out var armedState))
        {
            return;
        }

        if (string.Equals(stage, BreakpointStages.Request, StringComparison.Ordinal))
        {
            armedState.RequestArmed = false;
        }
        else
        {
            armedState.ResponseArmed = false;
        }

        if (!armedState.RequestArmed && !armedState.ResponseArmed)
        {
            _armedSessions.Remove(sessionId);
        }
    }

    internal void AddPending(IBreakpointSession session, string stage)
    {
        PendingEntry? entry = null;
        var limitReached = false;
        var managedLimitReached = false;
        var resumeDisposedManaged = false;
        lock (_gate)
        {
            var armFlag = stage == BreakpointStages.Request ? RequestArmFlag : ResponseArmFlag;
            var holdFlag = stage == BreakpointStages.Request ? RequestHoldFlag : ResponseHoldFlag;
            var breakFlag = stage == BreakpointStages.Request ? "x-breakrequest" : "x-breakresponse";
            var armId = EmptyToNull(session.GetFlag(armFlag));
            var managed = armId != null && OwnsOrPreservedBreakFlag(session, breakFlag);

            if (_disposed)
            {
                // A Bridge-armed session entered hand-tamper concurrently with unload; resume it once
                // unless another component replaced the native break flag, while leaving manual pauses untouched.
                if (managed
                    && TryMarkUnloadResumedLocked(session.Id, stage))
                {
                    resumeDisposedManaged = true;
                }
            }
            else if (_pending.Values.Any(candidate => candidate.Session.Id == session.Id && candidate.Stage == stage))
            {
                return;
            }
            else if (_pending.Count >= ProtocolConstants.MaxPendingBreakpoints)
            {
                limitReached = true;
                managedLimitReached = managed;
            }
            else
            {
                var hold = managed && int.TryParse(session.GetFlag(holdFlag), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
                    ? parsed
                    : 0;
                var pausedAt = DateTime.UtcNow;
                entry = new PendingEntry
                {
                    BreakpointId = Guid.NewGuid().ToString("N"),
                    Sequence = ++_sequence,
                    Session = session,
                    Stage = stage,
                    ArmId = managed ? armId : null,
                    IsManaged = managed,
                    PausedAtUtc = pausedAt,
                    ExpiresAtUtc = managed ? pausedAt.AddMilliseconds(hold) : (DateTime?)null
                };
                _pending.Add(entry.BreakpointId, entry);
                Monitor.PulseAll(_gate);
            }
        }

        if (resumeDisposedManaged)
        {
            TryResumeDuringUnload(session);
            return;
        }

        if (limitReached)
        {
            if (managedLimitReached)
            {
                _resumeSession(session);
            }

            _log(
                $"[FiddlerClassicCLI] Pending breakpoint limit reached for session {session.Id}. "
                + (managedLimitReached ? "resume was requested for the managed pause." : "the manual pause remains available in Fiddler."));
            return;
        }

        if (entry != null && entry.IsManaged && entry.ExpiresAtUtc.HasValue)
        {
            _ = ResumeAfterTimeout(entry.BreakpointId, entry.ExpiresAtUtc.Value);
        }
    }

    private async Task ResumeAfterTimeout(string breakpointId, DateTime expiresAtUtc)
    {
        try
        {
            var delay = expiresAtUtc - DateTime.UtcNow;
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, _lifetime.Token).ConfigureAwait(false);
            }

            if (_lifetime.IsCancellationRequested)
            {
                return;
            }

            InvokeUi(() =>
            {
                PendingEntry? entry;
                lock (_gate)
                {
                    if (!_pending.TryGetValue(breakpointId, out entry) || !entry.IsManaged || entry.CompletionRequested)
                    {
                        return true;
                    }
                }

                if (!IsExpectedPause(entry))
                {
                    RemovePendingEntry(breakpointId);
                    return true;
                }

                var breakFlag = entry.Stage == BreakpointStages.Request ? "x-breakrequest" : "x-breakresponse";
                if (!OwnsOrPreservedBreakFlag(entry.Session, breakFlag))
                {
                    // Another component replaced the native break flag; keep the pause visible without auto-resuming.
                    lock (_gate)
                    {
                        entry.IsManaged = false;
                        entry.ArmId = null;
                        entry.ExpiresAtUtc = null;
                    }

                    return true;
                }

                try
                {
                    _resumeSession(entry.Session);
                }
                catch
                {
                    if (!IsExpectedPause(entry))
                    {
                        RemovePendingEntry(breakpointId);
                    }

                    throw;
                }

                FinalizeCompletion(breakpointId, entry);
                _log(
                    $"[FiddlerClassicCLI] Breakpoint {breakpointId} on session {entry.Session.Id} resume requested after its hold timeout.");
                return true;
            });
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            _log(
                $"[FiddlerClassicCLI] Breakpoint timeout failed: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
        }
    }

    private BreakpointActionResponse Complete(string breakpointId, bool abort)
    {
        ValidateId(breakpointId, "breakpoint");
        Action<IBreakpointSession> action;
        if (abort)
        {
            if (_abortSession != null)
            {
                action = _abortSession;
            }
            else
            {
                action = ResolveNativeAbortAction();
            }
        }
        else
        {
            action = _resumeSession;
        }

        return InvokeUi(() =>
        {
            PendingEntry entry;
            lock (_gate)
            {
                entry = FindPending(breakpointId);
                EnsureStillPaused(entry);
            }

            try
            {
                action(entry.Session);
            }
            catch
            {
                // Preserve the pending entry if the native pause is still active so the caller can retry or resume.
                if (!IsExpectedPause(entry))
                {
                    RemovePendingEntry(breakpointId);
                }

                throw;
            }

            FinalizeCompletion(breakpointId, entry);
            return new BreakpointActionResponse
            {
                BreakpointId = breakpointId,
                SessionId = entry.Session.Id,
                Action = abort ? "aborted" : "resumed"
            };
        });
    }

    private void FinalizeCompletion(string breakpointId, PendingEntry entry)
    {
        // Only remove immediately when native state has already left the hand-tamper pause.
        // If ThreadResume() returned asynchronously or silently no-oped, retain tracking until
        // HandleStateChanged observes departure (or unload performs final recovery) while marking
        // CompletionRequested so hold timers do not automatically repeat uncertain mutations.
        lock (_gate)
        {
            if (!_pending.TryGetValue(breakpointId, out var current) || !ReferenceEquals(current, entry))
            {
                return;
            }

            if (!IsExpectedPause(entry))
            {
                _pending.Remove(breakpointId);
                Monitor.PulseAll(_gate);
            }
            else
            {
                entry.CompletionRequested = true;
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Action<IBreakpointSession> ResolveNativeAbortAction()
    {
        var abortMethod = NativeMembers.AbortMethod ?? throw ResourceErrors.Attach(
            new BridgeOperationException(
                ErrorCodes.Unavailable,
                ResourceText.English("BridgeErrors.FiddlerInternalMemberUnavailable", "Session.Abort")),
            "BridgeErrors.FiddlerInternalMemberUnavailable",
            "Session.Abort");
        return session => session.Abort(abortMethod);
    }

    private void RemovePendingEntry(string breakpointId)
    {
        lock (_gate)
        {
            if (_pending.Remove(breakpointId))
            {
                Monitor.PulseAll(_gate);
            }
        }
    }
}
