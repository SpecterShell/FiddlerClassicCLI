// Waits for completed session snapshots using bounded completion notifications and polling.
using System.Diagnostics;
using FiddlerClassicCLI.Localization;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeDispatcher
{
    /// <summary>
    /// Waits for the first completed session after a cursor that satisfies the reusable list filters.
    /// </summary>
    /// <param name="request">The exclusive ID cursor, filters, and bounded timeout.</param>
    private WaitForSessionResponse WaitForSession(WaitForSessionRequest request)
    {
        if (request.AfterId < 0)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.WaitForSession.TheAfterSessionIDCannotBe")), "BridgeErrors.BridgeDispatcher.WaitForSession.TheAfterSessionIDCannotBe");
        }

        if (request.TimeoutMilliseconds < 1 || request.TimeoutMilliseconds > ProtocolConstants.MaxWaitMilliseconds)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BridgeDispatcher.WaitForSession.WaitTimeoutMustBeBetweenAnd", ProtocolConstants.MaxWaitMilliseconds)), "BridgeErrors.BridgeDispatcher.WaitForSession.WaitTimeoutMustBeBetweenAnd", ProtocolConstants.MaxWaitMilliseconds);
        }

        request.Filters = request.Filters ?? new ListSessionsRequest();
        request.Filters.NewestFirst = false;
        request.Filters.Limit = 1;
        ValidateFilters(request.Filters);

        var stopwatch = Stopwatch.StartNew();
        var timeout = TimeSpan.FromMilliseconds(request.TimeoutMilliseconds);
        while (!_disposed)
        {
            long observedSequence;
            lock (_completionLock)
            {
                observedSequence = _completionSequence;
            }

            var inspection = FiddlerThread.Invoke(() =>
            {
                var snapshot = FiddlerApplication.UI.GetAllSessions();
                // Single pass over snapshot: preserve exact nonempty maximum ID semantics and filter eligible completed sessions.
                var latestId = SelectWaitCandidates(
                    snapshot,
                    static session => session.id,
                    static session => session.state == SessionStates.Done,
                    request.AfterId,
                    out var eligible);
                Session? match = null;
                if (eligible.Count > 0)
                {
                    foreach (var candidate in ApplyFilters(eligible, request.Filters))
                    {
                        if (match == null || candidate.id < match.id)
                        {
                            match = candidate;
                        }
                    }
                }

                return new WaitForSessionResponse
                {
                    Matched = match != null,
                    Session = match == null ? null : ToSummary(match),
                    LatestSessionId = latestId
                };
            });
            if (inspection.Matched)
            {
                return inspection;
            }

            lock (_completionLock)
            {
                if (_disposed)
                {
                    break;
                }

                var remaining = timeout - stopwatch.Elapsed;
                if (remaining <= TimeSpan.Zero)
                {
                    return inspection;
                }

                if (_completionSequence != observedSequence)
                {
                    continue;
                }

                var fallbackInterval = TimeSpan.FromMilliseconds(250);
                Monitor.Wait(_completionLock, remaining < fallbackInterval ? remaining : fallbackInterval);
            }
        }

        throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Unavailable, ResourceText.English("BridgeErrors.BridgeDispatcher.WaitForSession.TheFiddlerBridgeIsShuttingDown")), "BridgeErrors.BridgeDispatcher.WaitForSession.TheFiddlerBridgeIsShuttingDown");
    }

    /// <summary>
    /// Computes the exact maximum session ID from a snapshot (or <paramref name="afterId"/> if empty)
    /// while collecting completed sessions strictly after <paramref name="afterId"/> in one pass.
    /// </summary>
    internal static int SelectWaitCandidates<T>(
        T[] snapshot,
        Func<T, int> idSelector,
        Func<T, bool> isDoneSelector,
        int afterId,
        out List<T> eligible)
    {
        eligible = new List<T>();
        if (snapshot.Length == 0)
        {
            return afterId;
        }

        var latestId = idSelector(snapshot[0]);
        for (var index = 0; index < snapshot.Length; index++)
        {
            var item = snapshot[index];
            var id = idSelector(item);
            if (id > latestId)
            {
                latestId = id;
            }

            if (id > afterId && isDoneSelector(item))
            {
                eligible.Add(item);
            }
        }

        return latestId;
    }

    /// <summary>
    /// Advances the completion sequence and wakes bounded wait operations.
    /// </summary>
    /// <param name="session">The session that reached Fiddler's completed state.</param>
    private void OnAfterSessionComplete(Session session)
    {
        NotifySessionActivity();
    }

    /// <summary>
    /// Advances the completion sequence and pulses all waiting session queries.
    /// </summary>
    private void NotifySessionActivity()
    {
        lock (_completionLock)
        {
            _completionSequence++;
            Monitor.PulseAll(_completionLock);
        }
    }
}
