// Delegates session removal, SAZ archives, replay, and request composition to Fiddler on its UI thread.
using FiddlerClassicCLI.Localization;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeDispatcher
{
    /// <summary>
    /// Removes all sessions after verifying the caller supplied explicit confirmation.
    /// </summary>
    /// <param name="request">The destructive-operation confirmation.</param>
    private static ClearSessionsResponse ClearSessions(ClearSessionsRequest request)
    {
        if (!request.Confirm)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.ConfirmationRequired,
                ResourceText.English("BridgeErrors.BridgeDispatcher.ClearSessions.ClearingSessionsRequiresExplicitConfirmation")), "BridgeErrors.BridgeDispatcher.ClearSessions.ClearingSessionsRequiresExplicitConfirmation");
        }

        return FiddlerThread.Invoke(() =>
        {
            var before = new HashSet<int>(FiddlerApplication.UI.GetAllSessions().Select(session => session.id));
            FiddlerApplication.UI.actRemoveAllSessions();
            var remaining = new HashSet<int>(FiddlerApplication.UI.GetAllSessions().Select(session => session.id));
            before.ExceptWith(remaining);
            return new ClearSessionsResponse { RemovedCount = before.Count };
        });
    }

    /// <summary>
    /// Removes an exact, bounded set of sessions after explicit confirmation.
    /// </summary>
    /// <param name="request">The session IDs and destructive-operation confirmation.</param>
    private static RemoveSessionsResponse RemoveSessions(RemoveSessionsRequest request)
    {
        if (!request.Confirm)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.ConfirmationRequired,
                ResourceText.English("BridgeErrors.BridgeDispatcher.RemoveSessions.RemovingSessionsRequiresExplicitConfirmation")), "BridgeErrors.BridgeDispatcher.RemoveSessions.RemovingSessionsRequiresExplicitConfirmation");
        }

        var ids = (request.SessionIds ?? Array.Empty<int>()).Distinct().OrderBy(id => id).ToArray();
        if (ids.Length == 0 || ids.Length > ProtocolConstants.MaxSessionLimit || ids.Any(id => id <= 0))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BridgeDispatcher.RemoveSessions.ProvideBetweenAndPositiveSessionIDs", ProtocolConstants.MaxSessionLimit)), "BridgeErrors.BridgeDispatcher.RemoveSessions.ProvideBetweenAndPositiveSessionIDs", ProtocolConstants.MaxSessionLimit);
        }

        return FiddlerThread.Invoke(() =>
        {
            var requested = new HashSet<int>(ids);
            var selected = FiddlerApplication.UI.GetAllSessions()
                .Where(session => requested.Contains(session.id))
                .ToArray();
            var missing = requested.Except(selected.Select(session => session.id)).OrderBy(id => id).ToArray();
            if (missing.Length > 0)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.BridgeDispatcher.RemoveSessions.SessionsNotFound", string.Join(", ", missing))), "BridgeErrors.BridgeDispatcher.RemoveSessions.SessionsNotFound", string.Join(", ", missing));
            }

            var selectedIds = selected.Select(session => session.id).ToArray();
            FiddlerApplication.UI.actRemoveRange(selected);
            var remainingIds = FiddlerApplication.UI.GetAllSessions().Select(session => session.id);
            var removedIds = ComputeRemovedSessionIds(selectedIds, remainingIds);
            return new RemoveSessionsResponse
            {
                RemovedCount = removedIds.Length,
                RemovedSessionIds = removedIds
            };
        });
    }

    /// <summary>
    /// Computes the ordered set of selected session IDs that are actually absent after Fiddler processes removal.
    /// </summary>
    internal static int[] ComputeRemovedSessionIds(IEnumerable<int> selectedIds, IEnumerable<int> remainingIds)
    {
        var removed = new HashSet<int>(selectedIds);
        removed.ExceptWith(remainingIds);
        return removed.OrderBy(id => id).ToArray();
    }

    /// <summary>
    /// Selects sessions, enforces overwrite confirmation, and exports them as a SAZ archive.
    /// </summary>
    /// <param name="request">The archive path, optional session IDs, and overwrite controls.</param>
    private static ArchiveResponse SaveSessions(SaveSessionsRequest request)
    {
        var path = ValidateArchivePath(request.Path, mustExist: false);
        if (File.Exists(path))
        {
            if (!request.Overwrite)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Conflict, ResourceText.English("BridgeErrors.BridgeDispatcher.SaveSessions.ArchiveAlreadyExists", path)), "BridgeErrors.BridgeDispatcher.SaveSessions.ArchiveAlreadyExists", path);
            }

            if (!request.ConfirmOverwrite)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.ConfirmationRequired,
                    ResourceText.English("BridgeErrors.BridgeDispatcher.SaveSessions.OverwritingAnExistingArchiveRequiresExplicit")), "BridgeErrors.BridgeDispatcher.SaveSessions.OverwritingAnExistingArchiveRequiresExplicit");
            }
        }

        return FiddlerThread.Invoke(() =>
        {
            var allSessions = FiddlerApplication.UI.GetAllSessions();
            Session[] selected;

            if (request.SessionIds == null || request.SessionIds.Length == 0)
            {
                selected = allSessions;
            }
            else
            {
                var requestedIds = new HashSet<int>(request.SessionIds);
                selected = allSessions.Where(session => requestedIds.Contains(session.id)).ToArray();
                var missing = requestedIds.Except(selected.Select(session => session.id)).OrderBy(id => id).ToArray();
                if (missing.Length > 0)
                {
                    throw ResourceErrors.Attach(new BridgeOperationException(
                        ErrorCodes.NotFound,
                        ResourceText.English("BridgeErrors.BridgeDispatcher.SaveSessions.SessionsNotFound", string.Join(", ", missing))), "BridgeErrors.BridgeDispatcher.SaveSessions.SessionsNotFound", string.Join(", ", missing));
                }
            }

            if (selected.Length == 0)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.SaveSessions.ThereAreNoSessionsToSave")), "BridgeErrors.BridgeDispatcher.SaveSessions.ThereAreNoSessionsToSave");
            }

            using (var staging = StagedFilePublisher.CreateStagingWorkspace(path, ".saz"))
            {
                if (!Utilities.WriteSessionArchive(staging.StagedPath, selected, string.Empty, false))
                {
                    throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Internal, ResourceText.English("BridgeErrors.BridgeDispatcher.SaveSessions.FiddlerCouldNotSaveTheSAZ")), "BridgeErrors.BridgeDispatcher.SaveSessions.FiddlerCouldNotSaveTheSAZ");
                }

                StagedFilePublisher.Publish(
                    staging,
                    path,
                    request.Overwrite,
                    request.ConfirmOverwrite,
                    "BridgeErrors.BridgeDispatcher.SaveSessions.ArchiveAlreadyExists",
                    "BridgeErrors.BridgeDispatcher.SaveSessions.OverwritingAnExistingArchiveRequiresExplicit");
            }

            return new ArchiveResponse { Path = path, SessionCount = selected.Length };
        });
    }

    /// <summary>
    /// Imports sessions from a validated existing SAZ archive.
    /// </summary>
    /// <param name="request">The absolute archive path to import.</param>
    private ArchiveResponse LoadSessions(LoadSessionsRequest request)
    {
        var path = ValidateArchivePath(request.Path, mustExist: true);
        var response = FiddlerThread.Invoke(() =>
        {
            var imported = Utilities.ReadSessionArchive(path, false);
            if (imported == null)
            {
                throw ResourceErrors.Attach(
                    new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.LoadSessions.FiddlerCouldNotLoadTheSAZ")),
                    "BridgeErrors.BridgeDispatcher.LoadSessions.FiddlerCouldNotLoadTheSAZ");
            }

            FiddlerApplication.UI.AddImportedSessions(imported);
            return new ArchiveResponse { Path = path, SessionCount = imported.Length };
        });

        if (response.SessionCount > 0)
        {
            NotifySessionActivity();
        }

        return response;
    }

    /// <summary>
    /// Queues one captured session for replay without waiting for the resulting transaction.
    /// </summary>
    /// <param name="request">The session ID and unconditional replay choice.</param>
    private static QueuedResponse ReplaySession(ReplaySessionRequest request)
    {
        return FiddlerThread.Invoke(() =>
        {
            var session = FindSession(request.SessionId);
            var baselineSessionId = GetLatestSessionId();
            FiddlerApplication.UI.actReissueSessions(new[] { session }, request.Unconditional);
            return new QueuedResponse
            {
                Accepted = true,
                Message = ResourceText.English("Transport.SessionQueued", session.id),
                ResourceKey = "Transport.SessionQueued",
                MessageArguments = new[] { session.id.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                BaselineSessionId = baselineSessionId,
                ExpectedMethod = session.RequestMethod,
                ExpectedUrl = session.fullUrl
            };
        });
    }

    /// <summary>
    /// Queues a validated composed request through Fiddler without waiting for completion.
    /// </summary>
    /// <param name="request">The composed HTTP request.</param>
    private static QueuedResponse SendRequest(SendRequestRequest request)
    {
        var rawRequest = BuildRawRequest(request);
        return FiddlerThread.Invoke(() =>
        {
            var baselineSessionId = GetLatestSessionId();
            FiddlerObject.utilIssueRequest(rawRequest);
            return new QueuedResponse
            {
                Accepted = true,
                Message = ResourceText.English("Transport.RequestQueued", request.Method.ToUpperInvariant(), request.Url),
                ResourceKey = "Transport.RequestQueued",
                MessageArguments = new[] { request.Method.ToUpperInvariant(), request.Url },
                BaselineSessionId = baselineSessionId,
                ExpectedMethod = request.Method.ToUpperInvariant(),
                ExpectedUrl = Uri.TryCreate(request.Url, UriKind.Absolute, out var parsedUrl)
                    ? parsedUrl.AbsoluteUri
                    : request.Url
            };
        });
    }

    /// <summary>
    /// Converts raw-request validation failures into stable bridge operation errors.
    /// </summary>
    /// <param name="request">The composed request to validate and serialize.</param>
    private static string BuildRawRequest(SendRequestRequest request)
    {
        var failure = new BridgeError();
        if (!RawRequestBuilder.TryBuild(request, out var rawRequest, out var errorMessage, failure))
        {
            throw ResourceErrors.From(failure, new BridgeOperationException(ErrorCodes.InvalidRequest, errorMessage));
        }

        return rawRequest;
    }

    private static int GetLatestSessionId()
    {
        var sessions = FiddlerApplication.UI.GetAllSessions();
        return sessions.Length == 0 ? 0 : sessions.Max(session => session.id);
    }

    /// <summary>
    /// Normalizes a SAZ path and converts validation output into a bridge operation error.
    /// </summary>
    /// <param name="path">The user-supplied absolute archive path.</param>
    /// <param name="mustExist">Whether the archive file must already exist.</param>
    private static string ValidateArchivePath(string path, bool mustExist)
    {
        var failure = new BridgeError();
        if (!ArchivePaths.TryValidate(path, mustExist, out var fullPath, out var errorCode, out var errorMessage, failure))
        {
            throw ResourceErrors.From(failure, new BridgeOperationException(errorCode, errorMessage));
        }

        return fullPath;
    }
}
