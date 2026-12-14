// Projects and compares session metadata, ordered headers, and body hashes within UI-thread operations.
using FiddlerClassicCLI.Localization;
using System.Globalization;
using System.Security.Cryptography;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeDispatcher
{
    /// <summary>
    /// Compares stable metadata, exact ordered headers, and request and response body hashes.
    /// </summary>
    /// <param name="request">The two captured session IDs to compare.</param>
    private static SessionDiffResponse DiffSessions(DiffSessionsRequest request)
    {
        if (request.LeftSessionId <= 0 || request.RightSessionId <= 0)
        {
            throw ResourceErrors.Attach(
                new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.FindSession.SessionIDMustBePositive")),
                "BridgeErrors.BridgeDispatcher.FindSession.SessionIDMustBePositive");
        }

        if (request.LeftSessionId == request.RightSessionId)
        {
            // Confirm the session exists without returning a native Session across Invoke or hashing twice.
            FiddlerThread.Invoke(() => { _ = FindSession(request.LeftSessionId); });
            return new SessionDiffResponse
            {
                LeftSessionId = request.LeftSessionId,
                RightSessionId = request.RightSessionId
            };
        }

        // Resolve both sessions from a single UI snapshot, then compute header diffs off the UI thread.
        var snapshot = FiddlerThread.Invoke(() =>
        {
            var sessions = FiddlerApplication.UI.GetAllSessions();
            Session? left = null;
            Session? right = null;
            for (var index = 0; index < sessions.Length; index++)
            {
                var candidate = sessions[index];
                if (left == null && candidate.id == request.LeftSessionId)
                {
                    left = candidate;
                }

                if (right == null && candidate.id == request.RightSessionId)
                {
                    right = candidate;
                }

                if (left != null && right != null)
                {
                    break;
                }
            }

            if (left == null)
            {
                throw ResourceErrors.Attach(
                    new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.BridgeDispatcher.FindSession.SessionWasNotFound", request.LeftSessionId)),
                    "BridgeErrors.BridgeDispatcher.FindSession.SessionWasNotFound",
                    request.LeftSessionId);
            }

            if (right == null)
            {
                throw ResourceErrors.Attach(
                    new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.BridgeDispatcher.FindSession.SessionWasNotFound", request.RightSessionId)),
                    "BridgeErrors.BridgeDispatcher.FindSession.SessionWasNotFound",
                    request.RightSessionId);
            }

            using var sha256 = SHA256.Create();
            return new SessionDiffPair(
                SnapshotForDiff(left, sha256),
                SnapshotForDiff(right, sha256));
        });

        var result = new SessionDiffResponse
        {
            LeftSessionId = snapshot.Left.Id,
            RightSessionId = snapshot.Right.Id
        };

        AddDifference(result, "metadata", "method", snapshot.Left.Method, snapshot.Right.Method);
        AddDifference(result, "metadata", "url", snapshot.Left.Url, snapshot.Right.Url);
        AddDifference(result, "metadata", "status", snapshot.Left.Status, snapshot.Right.Status);
        AddDifference(result, "metadata", "content-type", snapshot.Left.ContentType, snapshot.Right.ContentType);
        AddDifference(result, "metadata", "duration-ms", snapshot.Left.Duration, snapshot.Right.Duration);
        AddHeaderDifferences(result, "request-header", snapshot.Left.RequestHeaders, snapshot.Right.RequestHeaders);
        AddHeaderDifferences(result, "response-header", snapshot.Left.ResponseHeaders, snapshot.Right.ResponseHeaders);
        AddDifference(result, "body", "request-sha256", snapshot.Left.RequestSha256, snapshot.Right.RequestSha256);
        AddDifference(result, "body", "response-sha256", snapshot.Left.ResponseSha256, snapshot.Right.ResponseSha256);
        return result;
    }

    private static SessionDiffSnapshot SnapshotForDiff(Session session, SHA256 sha256)
    {
        return new SessionDiffSnapshot(
            session.id,
            session.RequestMethod,
            session.fullUrl,
            session.responseCode.ToString(CultureInfo.InvariantCulture),
            GetHeader(session.ResponseHeaders, "Content-Type"),
            FormatDuration(session),
            ToHeaders(session.RequestHeaders),
            ToHeaders(session.ResponseHeaders),
            ComputeSha256(sha256, session.requestBodyBytes),
            ComputeSha256(sha256, session.responseBodyBytes));
    }

    private sealed class SessionDiffPair
    {
        public SessionDiffPair(SessionDiffSnapshot left, SessionDiffSnapshot right)
        {
            Left = left;
            Right = right;
        }

        public SessionDiffSnapshot Left { get; }
        public SessionDiffSnapshot Right { get; }
    }

    private sealed class SessionDiffSnapshot
    {
        public SessionDiffSnapshot(
            int id,
            string? method,
            string? url,
            string status,
            string? contentType,
            string duration,
            List<HeaderDto> requestHeaders,
            List<HeaderDto> responseHeaders,
            string requestSha256,
            string responseSha256)
        {
            Id = id;
            Method = method;
            Url = url;
            Status = status;
            ContentType = contentType;
            Duration = duration;
            RequestHeaders = requestHeaders;
            ResponseHeaders = responseHeaders;
            RequestSha256 = requestSha256;
            ResponseSha256 = responseSha256;
        }

        public int Id { get; }
        public string? Method { get; }
        public string? Url { get; }
        public string Status { get; }
        public string? ContentType { get; }
        public string Duration { get; }
        public List<HeaderDto> RequestHeaders { get; }
        public List<HeaderDto> ResponseHeaders { get; }
        public string RequestSha256 { get; }
        public string ResponseSha256 { get; }
    }

    private static double GetDuration(Session session)
    {
        var started = session.Timers.ClientBeginRequest;
        var ended = session.Timers.ClientDoneResponse;
        return started.Year > 1900 && ended >= started ? (ended - started).TotalMilliseconds : 0;
    }

    private static string FormatDuration(Session session)
    {
        return GetDuration(session).ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static bool IsError(Session session)
    {
        return session.state == SessionStates.Aborted || session.responseCode >= 400;
    }

    private static string ComputeSha256(SHA256 sha256, byte[]? body)
    {
        return BitConverter.ToString(sha256.ComputeHash(body ?? Array.Empty<byte>())).Replace("-", string.Empty).ToLowerInvariant();
    }

    private static void AddDifference(SessionDiffResponse result, string area, string name, string? left, string? right)
    {
        if (string.Equals(left, right, StringComparison.Ordinal))
        {
            return;
        }

        result.Differences.Add(new SessionDiffEntry
        {
            Area = area,
            Name = name,
            LeftValues = left == null ? Array.Empty<string>() : new[] { left },
            RightValues = right == null ? Array.Empty<string>() : new[] { right }
        });
    }

    private static void AddHeaderDifferences(
        SessionDiffResponse result,
        string area,
        IEnumerable<HeaderDto> left,
        IEnumerable<HeaderDto> right)
    {
        var leftHeaders = left.ToArray();
        var rightHeaders = right.ToArray();
        var initialDifferenceCount = result.Differences.Count;
        var leftGroups = leftHeaders.GroupBy(header => header.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Select(header => header.Value).ToArray(), StringComparer.OrdinalIgnoreCase);
        var rightGroups = rightHeaders.GroupBy(header => header.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Select(header => header.Value).ToArray(), StringComparer.OrdinalIgnoreCase);
        foreach (var name in leftGroups.Keys.Union(rightGroups.Keys, StringComparer.OrdinalIgnoreCase).OrderBy(value => value, StringComparer.OrdinalIgnoreCase))
        {
            var leftValues = leftGroups.TryGetValue(name, out var foundLeft) ? foundLeft : Array.Empty<string>();
            var rightValues = rightGroups.TryGetValue(name, out var foundRight) ? foundRight : Array.Empty<string>();
            if (!leftValues.SequenceEqual(rightValues, StringComparer.Ordinal))
            {
                result.Differences.Add(new SessionDiffEntry
                {
                    Area = area,
                    Name = name,
                    LeftValues = leftValues,
                    RightValues = rightValues
                });
            }
        }

        var leftOrdered = leftHeaders.Select(FormatHeader).ToArray();
        var rightOrdered = rightHeaders.Select(FormatHeader).ToArray();
        if (result.Differences.Count == initialDifferenceCount
            && !leftOrdered.SequenceEqual(rightOrdered, StringComparer.Ordinal))
        {
            result.Differences.Add(new SessionDiffEntry
            {
                Area = area,
                Name = "ordered-sequence",
                LeftValues = leftOrdered,
                RightValues = rightOrdered
            });
        }
    }

    private static string FormatHeader(HeaderDto header)
    {
        return $"{header.Name}: {header.Value}";
    }

    /// <summary>
    /// Projects a Fiddler session into transport-safe metadata without including headers or bodies.
    /// </summary>
    /// <param name="session">The Fiddler session to project.</param>
    private static SessionSummary ToSummary(Session session)
    {
        var started = session.Timers.ClientBeginRequest;
        var ended = session.Timers.ClientDoneResponse;
        double? duration = null;
        if (started.Year > 1900 && ended >= started)
        {
            duration = (ended - started).TotalMilliseconds;
        }

        return new SessionSummary
        {
            Id = session.id,
            State = session.state.ToString(),
            IsComplete = session.state == SessionStates.Done,
            Method = session.RequestMethod ?? string.Empty,
            Url = session.fullUrl ?? string.Empty,
            Host = session.hostname ?? string.Empty,
            PathAndQuery = session.PathAndQuery ?? string.Empty,
            Scheme = session.RequestHeaders?.UriScheme ?? (session.isHTTPS ? Uri.UriSchemeHttps : Uri.UriSchemeHttp),
            Protocol = session.RequestHeaders?.HTTPVersion,
            StatusCode = session.responseCode > 0 ? session.responseCode : (int?)null,
            StatusDescription = session.ResponseHeaders?.StatusDescription,
            ContentType = GetHeader(session.ResponseHeaders, "Content-Type"),
            Process = session.LocalProcess,
            ProcessId = session.LocalProcessID,
            ClientIp = session.clientIP,
            ServerIp = session.m_hostIP,
            RequestBodyBytes = session.requestBodyBytes?.LongLength ?? 0,
            ResponseBodyBytes = session.responseBodyBytes?.LongLength ?? 0,
            StartedAtUtc = started.Year > 1900
                ? started.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)
                : null,
            DurationMilliseconds = duration,
            IsError = IsError(session),
            HasWebSocketMessages = session.bHasWebSocketMessages
        };
    }

    /// <summary>
    /// Copies Fiddler headers in their original order and without normalization.
    /// </summary>
    /// <param name="headers">The request or response headers to copy.</param>
    private static List<HeaderDto> ToHeaders(HTTPHeaders? headers)
    {
        var result = new List<HeaderDto>();
        if (headers == null)
        {
            return result;
        }

        for (var index = 0; index < headers.Count(); index++)
        {
            var header = headers[index];
            result.Add(new HeaderDto { Name = header.Name, Value = header.Value });
        }

        return result;
    }

    private static string? GetHeader(HTTPHeaders? headers, string name)
    {
        return headers == null ? null : headers[name];
    }
}
