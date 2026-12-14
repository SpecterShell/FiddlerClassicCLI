// Arms, tracks, mutates, resumes, and aborts bounded Fiddler request and response breakpoints.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using FiddlerClassicCLI.Localization;
using System.Globalization;
using System.Reflection;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BreakpointController : IDisposable
{
    private const string BreakFlagOwnerValue = "FiddlerClassicCLI";
    private const string RequestArmFlag = "x-fiddler-classic-cli-request-arm";
    private const string RequestHoldFlag = "x-fiddler-classic-cli-request-hold";
    private const string ResponseArmFlag = "x-fiddler-classic-cli-response-arm";
    private const string ResponseHoldFlag = "x-fiddler-classic-cli-response-hold";

    private static class NativeMembers
    {
        public static readonly MethodInfo? AbortMethod = typeof(Session).GetMethod(
            "Abort",
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null);
    }

    private readonly object _gate = new object();
    private readonly List<ArmEntry> _arms = new List<ArmEntry>();
    private readonly Dictionary<string, PendingEntry> _pending = new Dictionary<string, PendingEntry>(StringComparer.Ordinal);
    // Tracks Bridge-armed sessions across the arming -> hand-tamper -> pending window so unload never strands them.
    private readonly Dictionary<int, ArmedSessionState> _armedSessions = new Dictionary<int, ArmedSessionState>();
    // Deduplicates unload resume calls per (sessionId, stage) across Dispose(), DetachAll(), and late AddPending().
    private readonly HashSet<string> _unloadResumedStages = new HashSet<string>(StringComparer.Ordinal);
    // Track only session IDs (not per-session closures) so this table never pins Fiddler Session objects in memory.
    private readonly HashSet<int> _trackedSessionIds = new HashSet<int>();
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
    private readonly Func<Func<object?>, object?> _invokeUi;
    private readonly Action<IBreakpointSession> _resumeSession;
    private readonly Action<IBreakpointSession>? _abortSession;
    private readonly Action<string> _log;
    private NativeFiddlerHooks? _nativeHooks;
    private long _sequence;
    private bool _disposed;

    /// <summary>
    /// Subscribes to header availability and session-state transitions used to create controllable pauses.
    /// </summary>
    public BreakpointController()
        : this(subscribeToFiddler: true)
    {
    }

    /// <summary>
    /// Creates a breakpoint controller with optional test seams for deterministic race and lifecycle verification.
    /// </summary>
    /// <param name="subscribeToFiddler">Whether to attach global FiddlerApplication traffic callbacks.</param>
    /// <param name="invokeUi">Optional UI-thread marshaler replacing <see cref="FiddlerThread.Invoke{T}(Func{T})"/>.</param>
    /// <param name="resumeSession">Optional native resume delegate.</param>
    /// <param name="abortSession">Optional native abort delegate.</param>
    /// <param name="log">Optional diagnostic log sink.</param>
    internal BreakpointController(
        bool subscribeToFiddler,
        Func<Func<object?>, object?>? invokeUi = null,
        Action<IBreakpointSession>? resumeSession = null,
        Action<IBreakpointSession>? abortSession = null,
        Action<string>? log = null)
    {
        _invokeUi = invokeUi ?? (action => FiddlerThread.Invoke(action));
        _resumeSession = resumeSession ?? (session => session.ThreadResume());
        _abortSession = abortSession;
        _log = log ?? WriteFiddlerLog;

        if (subscribeToFiddler)
        {
            InitializeNativeHooks();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void InitializeNativeHooks()
    {
        _nativeHooks = new NativeFiddlerHooks(this);
        _nativeHooks.Subscribe();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WriteFiddlerLog(string message)
    {
        FiddlerApplication.Log.LogString(message);
    }

    /// <summary>
    /// Lists breakpoint arms in creation order.
    /// </summary>
    public ListBreakpointArmsResponse ListArms()
    {
        lock (_gate)
        {
            return new ListBreakpointArmsResponse { Arms = _arms.Select(entry => entry.Dto).ToList() };
        }
    }

    /// <summary>
    /// Creates a bounded request or response breakpoint arm.
    /// </summary>
    /// <param name="request">The stage, filters, reuse mode, and automatic hold timeout.</param>
    public BreakpointArmMutationResponse Arm(ArmBreakpointRequest request)
    {
        ValidateArm(request);
        var dto = new BreakpointArmDto
        {
            ArmId = Guid.NewGuid().ToString("N"),
            Stage = NormalizeStage(request.Stage),
            Filter = CopyFilter(request.Filter),
            OneShot = request.OneShot,
            HoldMilliseconds = request.HoldMilliseconds,
            CreatedAtUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)
        };

        lock (_gate)
        {
            ThrowIfDisposed();
            if (_arms.Count >= ProtocolConstants.MaxBreakpointArms)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.Conflict,
                    ResourceText.English("BridgeErrors.BreakpointController.Arm.AtMostBreakpointArmsMayBe", ProtocolConstants.MaxBreakpointArms)), "BridgeErrors.BreakpointController.Arm.AtMostBreakpointArmsMayBe", ProtocolConstants.MaxBreakpointArms);
            }

            _arms.Add(new ArmEntry(dto));
        }

        return new BreakpointArmMutationResponse { Arm = dto };
    }

    /// <summary>
    /// Removes an arm without changing sessions that are already paused.
    /// </summary>
    /// <param name="request">The runtime arm ID to remove.</param>
    public BreakpointArmMutationResponse Disarm(DisarmBreakpointRequest request)
    {
        ValidateId(request.ArmId, "breakpoint arm");
        lock (_gate)
        {
            var entry = _arms.FirstOrDefault(candidate => string.Equals(candidate.Dto.ArmId, request.ArmId, StringComparison.Ordinal));
            if (entry == null)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.BreakpointController.Disarm.BreakpointArmWasNotFound", request.ArmId)), "BridgeErrors.BreakpointController.Disarm.BreakpointArmWasNotFound", request.ArmId);
            }

            _arms.Remove(entry);
            return new BreakpointArmMutationResponse { Removed = true, Arm = entry.Dto };
        }
    }

    /// <summary>
    /// Lists currently paused sessions with optional stage and session filters.
    /// </summary>
    /// <param name="request">The optional stage and session ID filters.</param>
    public ListPendingBreakpointsResponse ListPending(ListPendingBreakpointsRequest request)
    {
        ValidatePendingFilters(request.Stage, request.SessionId);
        return InvokeUi(() =>
        {
            lock (_gate)
            {
                return new ListPendingBreakpointsResponse
                {
                    LatestSequence = _sequence,
                    Breakpoints = _pending.Values
                        .Where(entry => MatchesPending(entry, request.Stage, request.SessionId, afterSequence: -1))
                        .OrderBy(entry => entry.Sequence)
                        .Select(ToDto)
                        .ToList()
                };
            }
        });
    }

    /// <summary>
    /// Waits for the first currently paused breakpoint after an exclusive sequence cursor.
    /// </summary>
    /// <param name="request">The cursor, timeout, and optional stage and session filters.</param>
    public WaitForBreakpointResponse Wait(WaitForBreakpointRequest request)
    {
        if (request.AfterSequence < 0)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.Wait.TheBreakpointSequenceCursorCannotBe")), "BridgeErrors.BreakpointController.Wait.TheBreakpointSequenceCursorCannotBe");
        }

        if (request.TimeoutMilliseconds < 1 || request.TimeoutMilliseconds > ProtocolConstants.MaxWaitMilliseconds)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BreakpointController.Wait.WaitTimeoutMustBeBetweenAnd", ProtocolConstants.MaxWaitMilliseconds)), "BridgeErrors.BreakpointController.Wait.WaitTimeoutMustBeBetweenAnd", ProtocolConstants.MaxWaitMilliseconds);
        }

        ValidatePendingFilters(request.Stage, request.SessionId);
        var stopwatch = Stopwatch.StartNew();
        var timeout = TimeSpan.FromMilliseconds(request.TimeoutMilliseconds);
        while (true)
        {
            var result = InvokeUi(() =>
            {
                lock (_gate)
                {
                    if (_disposed)
                    {
                        throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Unavailable, ResourceText.English("BridgeErrors.BreakpointController.Wait.TheBreakpointControllerIsShuttingDown")), "BridgeErrors.BreakpointController.Wait.TheBreakpointControllerIsShuttingDown");
                    }

                    var match = _pending.Values
                        .Where(entry => MatchesPending(entry, request.Stage, request.SessionId, request.AfterSequence))
                        .OrderBy(entry => entry.Sequence)
                        .FirstOrDefault();
                    return match == null
                        ? new WaitForBreakpointResponse { Matched = false, LatestSequence = _sequence }
                        : new WaitForBreakpointResponse
                        {
                            Matched = true,
                            LatestSequence = _sequence,
                            Breakpoint = ToDto(match)
                        };
                }
            });
            if (result.Matched)
            {
                return result;
            }

            var inspectedSequence = result.LatestSequence;
            lock (_gate)
            {
                if (_disposed)
                {
                    throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Unavailable, ResourceText.English("BridgeErrors.BreakpointController.Wait.TheBreakpointControllerIsShuttingDown")), "BridgeErrors.BreakpointController.Wait.TheBreakpointControllerIsShuttingDown");
                }

                var remaining = timeout - stopwatch.Elapsed;
                if (remaining <= TimeSpan.Zero)
                {
                    return new WaitForBreakpointResponse { Matched = false, LatestSequence = inspectedSequence };
                }

                if (_sequence != inspectedSequence)
                {
                    // A pause arrived between inspection and lock acquisition while time remains; reinspect immediately.
                    continue;
                }

                Monitor.Wait(_gate, remaining);
            }
        }
    }

    /// <summary>
    /// Gets one paused breakpoint and optionally copies exact headers.
    /// </summary>
    /// <param name="request">The breakpoint ID and explicit header inclusion choice.</param>
    public BreakpointDetailsResponse Get(GetBreakpointRequest request)
    {
        ValidateId(request.BreakpointId, "breakpoint");
        return InvokeUi(() =>
        {
            lock (_gate)
            {
                var entry = FindPending(request.BreakpointId);
                return ToDetails(entry, request.IncludeHeaders);
            }
        });
    }

    /// <summary>
    /// Mutates the stage-appropriate URL, method, status, headers, or body while a session is paused.
    /// </summary>
    /// <param name="request">The paused breakpoint ID and supplied replacement fields.</param>
    public BreakpointDetailsResponse Update(UpdateBreakpointRequest request)
    {
        ValidateUpdate(request, out var body);
        return InvokeUi(() =>
        {
            lock (_gate)
            {
                var entry = FindPending(request.BreakpointId);
                EnsureStillPaused(entry);
                ValidateStageMutation(entry, request);
                ApplyUpdate(entry, request, body);
                return ToDetails(entry, includeHeaders: true);
            }
        });
    }

    /// <summary>
    /// Resumes one paused session at its current request or response stage.
    /// </summary>
    /// <param name="request">The paused breakpoint ID.</param>
    public BreakpointActionResponse Resume(BreakpointActionRequest request)
    {
        return Complete(request.BreakpointId, abort: false);
    }

    /// <summary>
    /// Aborts one paused session after explicit destructive confirmation.
    /// </summary>
    /// <param name="request">The paused breakpoint ID and confirmation.</param>
    public BreakpointActionResponse Abort(BreakpointActionRequest request)
    {
        if (!request.Confirm)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.ConfirmationRequired, ResourceText.English("BridgeErrors.BreakpointController.Abort.AbortingAPausedSessionRequiresConfirmation")), "BridgeErrors.BreakpointController.Abort.AbortingAPausedSessionRequiresConfirmation");
        }

        return Complete(request.BreakpointId, abort: true);
    }

    /// <summary>
    /// Unsubscribes events, cancels timeout tasks, and resumes managed pauses during extension shutdown.
    /// </summary>
    public void Dispose()
    {
        List<PendingEntry> managed;
        List<ArmedSessionState> armed;
        HashSet<int> trackedIds;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _lifetime.Cancel();
            managed = _pending.Values.Where(entry => entry.IsManaged).ToList();
            armed = _armedSessions.Values.ToList();
            trackedIds = new HashSet<int>(_trackedSessionIds);
            _arms.Clear();
            _pending.Clear();
            _armedSessions.Clear();
            _trackedSessionIds.Clear();
            Monitor.PulseAll(_gate);
        }

        var nativeHooks = _nativeHooks;
        _nativeHooks = null;
        nativeHooks?.Unsubscribe();

        if (trackedIds.Count > 0 || managed.Count > 0 || armed.Count > 0)
        {
            try
            {
                InvokeUi(() =>
                {
                    CleanupArmedSessionsForUnload(armed);

                    foreach (var entry in managed)
                    {
                        var breakFlag = entry.Stage == BreakpointStages.Request ? "x-breakrequest" : "x-breakresponse";
                        if (OwnsOrPreservedBreakFlag(entry.Session, breakFlag)
                            && TryMarkUnloadResumed(entry.Session.Id, entry.Stage))
                        {
                            TryResumeDuringUnload(entry.Session);
                        }
                    }

                    if (trackedIds.Count > 0)
                    {
                        nativeHooks?.DetachAll(trackedIds);
                    }

                    // Re-check armed sessions after detaching handlers in case a traffic thread read the break flag just before removal.
                    CleanupArmedSessionsForUnload(armed);
                    return true;
                });
            }
            catch (Exception exception)
            {
                _log(
                    $"[FiddlerClassicCLI] Breakpoint shutdown cleanup failed: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
            }
        }

        _lifetime.Dispose();
    }

    private void CleanupArmedSessionsForUnload(List<ArmedSessionState> armed)
    {
        foreach (var entry in armed)
        {
            if (!entry.SessionRef.TryGetTarget(out var session))
            {
                continue;
            }

            if (entry.RequestArmed)
            {
                if (session.State == BreakpointSessionState.HandTamperRequest)
                {
                    if (OwnsOrPreservedBreakFlag(session, "x-breakrequest")
                        && TryMarkUnloadResumed(session.Id, BreakpointStages.Request))
                    {
                        TryResumeDuringUnload(session);
                    }
                }
                else if (OwnsBreakFlag(session, "x-breakrequest"))
                {
                    session.RemoveFlag("x-breakrequest");
                }
            }

            if (entry.ResponseArmed)
            {
                if (session.State == BreakpointSessionState.HandTamperResponse)
                {
                    if (OwnsOrPreservedBreakFlag(session, "x-breakresponse")
                        && TryMarkUnloadResumed(session.Id, BreakpointStages.Response))
                    {
                        TryResumeDuringUnload(session);
                    }
                }
                else if (OwnsBreakFlag(session, "x-breakresponse"))
                {
                    session.RemoveFlag("x-breakresponse");
                }
            }
        }
    }

    private static bool OwnsBreakFlag(IBreakpointSession session, string breakFlagName)
    {
        return string.Equals(session.GetFlag(breakFlagName), BreakFlagOwnerValue, StringComparison.Ordinal);
    }

    private static bool OwnsOrPreservedBreakFlag(IBreakpointSession session, string breakFlagName)
    {
        var current = session.GetFlag(breakFlagName);
        return string.IsNullOrEmpty(current)
            || string.Equals(current, BreakFlagOwnerValue, StringComparison.Ordinal);
    }

    private bool TryMarkUnloadResumed(int sessionId, string stage)
    {
        lock (_gate)
        {
            return TryMarkUnloadResumedLocked(sessionId, stage);
        }
    }

    private bool TryMarkUnloadResumedLocked(int sessionId, string stage)
    {
        return _unloadResumedStages.Add(sessionId.ToString(CultureInfo.InvariantCulture) + ":" + stage);
    }

    private void TryResumeDuringUnload(IBreakpointSession session)
    {
        try
        {
            _resumeSession(session);
        }
        catch (Exception exception)
        {
            _log(
                $"[FiddlerClassicCLI] Could not resume session {session.Id} during unload: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
        }
    }

    private bool TryBeginTrackingSessionLocked(int sessionId)
    {
        return !_disposed && _trackedSessionIds.Add(sessionId);
    }

    private bool EndTrackingSession(int sessionId)
    {
        lock (_gate)
        {
            RemovePendingForSession(sessionId);
            _armedSessions.Remove(sessionId);
            return _trackedSessionIds.Remove(sessionId);
        }
    }
}
