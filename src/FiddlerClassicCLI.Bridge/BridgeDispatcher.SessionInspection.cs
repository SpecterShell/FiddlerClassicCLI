// Inspects and filters UI-owned sessions while copying only the requested body byte ranges.
using FiddlerClassicCLI.Localization;
using System.Text;
using Fiddler;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeDispatcher
{
    /// <summary>
    /// Filters the current session snapshot and returns a bounded ordered summary list.
    /// </summary>
    /// <param name="request">The filter, ordering, ID bounds, and result limit.</param>
    private static ListSessionsResponse ListSessions(ListSessionsRequest request)
    {
        ValidateFilters(request);

        return FiddlerThread.Invoke(() =>
        {
            var matched = ApplyFilters(FiddlerApplication.UI.GetAllSessions(), request).ToArray();
            var ordered = request.NewestFirst
                ? matched.OrderByDescending(session => session.id)
                : matched.OrderBy(session => session.id);

            return new ListSessionsResponse
            {
                TotalMatched = matched.Length,
                Sessions = ordered.Take(request.Limit).Select(ToSummary).ToList()
            };
        });
    }

    /// <summary>
    /// Returns metadata and optional exact headers for one captured session.
    /// </summary>
    /// <param name="request">The session ID and header inclusion choice.</param>
    private static SessionDetails GetSessionDetails(GetSessionDetailsRequest request)
    {
        return FiddlerThread.Invoke(() =>
        {
            var session = FindSession(request.SessionId);
            return new SessionDetails
            {
                Summary = ToSummary(session),
                RequestHeaders = request.IncludeHeaders ? ToHeaders(session.RequestHeaders) : null,
                ResponseHeaders = request.IncludeHeaders ? ToHeaders(session.ResponseHeaders) : null
            };
        });
    }

    /// <summary>
    /// Copies a validated range from one request or response body without retaining additional payload data.
    /// </summary>
    /// <param name="request">The session, direction, byte offset, and bounded length to read.</param>
    private static SessionBodyChunk GetSessionBody(GetSessionBodyRequest request)
    {
        if (request.Offset < 0)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.GetSessionBody.BodyOffsetCannotBeNegative")), "BridgeErrors.BridgeDispatcher.GetSessionBody.BodyOffsetCannotBeNegative");
        }

        if (request.Length < 1 || request.Length > ProtocolConstants.CliBodyChunkBytes)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BridgeDispatcher.GetSessionBody.BodyLengthMustBeBetweenAnd", ProtocolConstants.CliBodyChunkBytes)), "BridgeErrors.BridgeDispatcher.GetSessionBody.BodyLengthMustBeBetweenAnd", ProtocolConstants.CliBodyChunkBytes);
        }

        if (!string.Equals(request.Direction, BodyDirections.Request, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(request.Direction, BodyDirections.Response, StringComparison.OrdinalIgnoreCase))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.GetSessionBody.BodyDirectionMustBeRequestOr")), "BridgeErrors.BridgeDispatcher.GetSessionBody.BodyDirectionMustBeRequestOr");
        }

        var snapshot = FiddlerThread.Invoke(() =>
        {
            var session = FindSession(request.SessionId);
            var isRequest = string.Equals(request.Direction, BodyDirections.Request, StringComparison.OrdinalIgnoreCase);
            var body = isRequest ? session.requestBodyBytes : session.responseBodyBytes;
            body = body ?? Array.Empty<byte>();

            if (request.Offset > body.LongLength)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.InvalidRequest,
                    ResourceText.English("BridgeErrors.BridgeDispatcher.GetSessionBody.BodyOffsetExceedsBodyLength", request.Offset, body.LongLength)), "BridgeErrors.BridgeDispatcher.GetSessionBody.BodyOffsetExceedsBodyLength", request.Offset, body.LongLength);
            }

            var count = (int)Math.Min(request.Length, body.LongLength - request.Offset);
            var chunk = new byte[count];
            if (count > 0)
            {
                Buffer.BlockCopy(body, checked((int)request.Offset), chunk, 0, count);
            }

            return new BodyChunkSnapshot(
                session.id,
                isRequest ? BodyDirections.Request : BodyDirections.Response,
                count,
                body.LongLength,
                chunk,
                GetHeader(
                    isRequest ? (HTTPHeaders)session.RequestHeaders : session.ResponseHeaders,
                    "Content-Type"));
        });

        // Encode the owned chunk off the UI thread so large chunk transfers do not stall Fiddler's UI.
        return new SessionBodyChunk
        {
            SessionId = snapshot.SessionId,
            Direction = snapshot.Direction,
            Offset = request.Offset,
            BytesReturned = snapshot.Count,
            TotalBytes = snapshot.TotalBytes,
            EndOfBody = request.Offset + snapshot.Count >= snapshot.TotalBytes,
            Base64Data = Convert.ToBase64String(snapshot.Chunk),
            ContentType = snapshot.ContentType
        };
    }

    private sealed class BodyChunkSnapshot
    {
        public BodyChunkSnapshot(
            int sessionId,
            string direction,
            int count,
            long totalBytes,
            byte[] chunk,
            string? contentType)
        {
            SessionId = sessionId;
            Direction = direction;
            Count = count;
            TotalBytes = totalBytes;
            Chunk = chunk;
            ContentType = contentType;
        }

        public int SessionId { get; }
        public string Direction { get; }
        public int Count { get; }
        public long TotalBytes { get; }
        public byte[] Chunk { get; }
        public string? ContentType { get; }
    }

    /// <summary>
    /// Applies all metadata, header, timing, size, error, and bounded body filters to a session sequence.
    /// </summary>
    /// <param name="sessions">The snapshot to filter.</param>
    /// <param name="request">The reusable filter contract.</param>
    private static IEnumerable<Session> ApplyFilters(IEnumerable<Session> sessions, ListSessionsRequest request)
    {
        var query = sessions;
        if (request.MinId.HasValue)
        {
            query = query.Where(session => session.id >= request.MinId.Value);
        }

        if (request.MaxId.HasValue)
        {
            query = query.Where(session => session.id <= request.MaxId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Method))
        {
            query = query.Where(session => string.Equals(session.RequestMethod, request.Method, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(request.Host))
        {
            query = query.Where(session => Contains(session.hostname, request.Host!));
        }

        if (!string.IsNullOrWhiteSpace(request.UrlContains))
        {
            query = query.Where(session => Contains(session.fullUrl, request.UrlContains!));
        }

        if (!string.IsNullOrWhiteSpace(request.UrlExact))
        {
            query = query.Where(session => HttpInputValidation.UrlsMatchExact(session.fullUrl, request.UrlExact));
        }

        if (request.StatusCode.HasValue)
        {
            query = query.Where(session => session.responseCode == request.StatusCode.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.ContentType))
        {
            query = query.Where(session => Contains(GetHeader(session.ResponseHeaders, "Content-Type"), request.ContentType!));
        }

        if (!string.IsNullOrWhiteSpace(request.Process))
        {
            query = query.Where(session => Contains(session.LocalProcess, request.Process!));
        }

        if (!string.IsNullOrWhiteSpace(request.Protocol))
        {
            query = query.Where(session => string.Equals(
                session.RequestHeaders?.HTTPVersion,
                request.Protocol,
                StringComparison.OrdinalIgnoreCase));
        }

        if (request.MinDurationMilliseconds.HasValue)
        {
            query = query.Where(session => GetDuration(session) >= request.MinDurationMilliseconds.Value);
        }

        if (request.MaxDurationMilliseconds.HasValue)
        {
            query = query.Where(session => GetDuration(session) <= request.MaxDurationMilliseconds.Value);
        }

        if (request.MinBodyBytes.HasValue)
        {
            query = query.Where(session => GetCombinedBodyLength(session) >= request.MinBodyBytes.Value);
        }

        if (request.MaxBodyBytes.HasValue)
        {
            query = query.Where(session => GetCombinedBodyLength(session) <= request.MaxBodyBytes.Value);
        }

        if (request.IsError.HasValue)
        {
            query = query.Where(session => IsError(session) == request.IsError.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.HeaderName) || !string.IsNullOrWhiteSpace(request.HeaderValue))
        {
            query = query.Where(session => HeadersMatch(session, request.HeaderName, request.HeaderValue));
        }

        if (!string.IsNullOrEmpty(request.BodyContains))
        {
            var needle = Encoding.UTF8.GetBytes(request.BodyContains);
            query = query.Where(session => BodyContains(session, request.BodyDirection, needle, request.BodySearchBytes));
        }

        return query;
    }

    /// <summary>
    /// Rejects invalid combinations and bounds before a filter touches Fiddler state.
    /// </summary>
    /// <param name="request">The filter contract to validate.</param>
    private static void ValidateFilters(ListSessionsRequest request)
    {
        if (request.Limit < 1 || request.Limit > ProtocolConstants.MaxSessionLimit)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BridgeDispatcher.ValidateFilters.LimitMustBeBetweenAnd", ProtocolConstants.MaxSessionLimit)), "BridgeErrors.BridgeDispatcher.ValidateFilters.LimitMustBeBetweenAnd", ProtocolConstants.MaxSessionLimit);
        }

        if (request.MinId < 0 || request.MaxId < 0 || (request.MinId.HasValue && request.MaxId.HasValue && request.MinId > request.MaxId))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ValidateFilters.SessionIDBoundsAreInvalid")), "BridgeErrors.BridgeDispatcher.ValidateFilters.SessionIDBoundsAreInvalid");
        }

        if (request.MinDurationMilliseconds < 0 || request.MaxDurationMilliseconds < 0
            || (request.MinDurationMilliseconds.HasValue && request.MaxDurationMilliseconds.HasValue
                && request.MinDurationMilliseconds > request.MaxDurationMilliseconds))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ValidateFilters.DurationBoundsAreInvalid")), "BridgeErrors.BridgeDispatcher.ValidateFilters.DurationBoundsAreInvalid");
        }

        if (request.MinBodyBytes < 0 || request.MaxBodyBytes < 0
            || (request.MinBodyBytes.HasValue && request.MaxBodyBytes.HasValue && request.MinBodyBytes > request.MaxBodyBytes))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ValidateFilters.BodySizeBoundsAreInvalid")), "BridgeErrors.BridgeDispatcher.ValidateFilters.BodySizeBoundsAreInvalid");
        }

        if (!string.IsNullOrEmpty(request.BodyContains))
        {
            if (request.BodySearchBytes < 1 || request.BodySearchBytes > ProtocolConstants.MaxBodySearchBytes)
            {
                throw ResourceErrors.Attach(new BridgeOperationException(
                    ErrorCodes.InvalidRequest,
                    ResourceText.English("BridgeErrors.BridgeDispatcher.ValidateFilters.BodySearchBytesMustBeBetween", ProtocolConstants.MaxBodySearchBytes)), "BridgeErrors.BridgeDispatcher.ValidateFilters.BodySearchBytesMustBeBetween", ProtocolConstants.MaxBodySearchBytes);
            }

            if (!string.Equals(request.BodyDirection, BodyDirections.Request, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(request.BodyDirection, BodyDirections.Response, StringComparison.OrdinalIgnoreCase))
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.ValidateFilters.BodySearchDirectionMustBeRequest")), "BridgeErrors.BridgeDispatcher.ValidateFilters.BodySearchDirectionMustBeRequest");
            }
        }
    }

    private static bool HeadersMatch(Session session, string? name, string? value)
    {
        var matchName = !string.IsNullOrWhiteSpace(name);
        var matchValue = !string.IsNullOrWhiteSpace(value);
        return HeaderCollectionMatches(session.RequestHeaders, name, value, matchName, matchValue)
            || HeaderCollectionMatches(session.ResponseHeaders, name, value, matchName, matchValue);
    }

    /// <summary>
    /// Scans native Fiddler headers in place without allocating intermediate DTO lists on the UI thread.
    /// </summary>
    private static bool HeaderCollectionMatches(
        HTTPHeaders? headers,
        string? name,
        string? value,
        bool matchName,
        bool matchValue)
    {
        if (headers == null)
        {
            return false;
        }

        var count = headers.Count();
        for (var index = 0; index < count; index++)
        {
            var header = headers[index];
            if ((!matchName || string.Equals(header.Name, name, StringComparison.OrdinalIgnoreCase))
                && (!matchValue || Contains(header.Value, value!)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool BodyContains(Session session, string direction, byte[] needle, int maxBytes)
    {
        var source = string.Equals(direction, BodyDirections.Request, StringComparison.OrdinalIgnoreCase)
            ? session.requestBodyBytes
            : session.responseBodyBytes;
        source = source ?? Array.Empty<byte>();
        var length = Math.Min(source.Length, maxBytes);
        if (needle.Length == 0 || needle.Length > length)
        {
            return needle.Length == 0;
        }

        for (var offset = 0; offset <= length - needle.Length; offset++)
        {
            var matched = true;
            for (var index = 0; index < needle.Length; index++)
            {
                if (source[offset + index] != needle[index])
                {
                    matched = false;
                    break;
                }
            }

            if (matched)
            {
                return true;
            }
        }

        return false;
    }

    private static long GetCombinedBodyLength(Session session)
    {
        return (session.requestBodyBytes?.LongLength ?? 0) + (session.responseBodyBytes?.LongLength ?? 0);
    }

    /// <summary>
    /// Resolves a positive session ID from Fiddler's current UI session list.
    /// </summary>
    /// <param name="sessionId">The Fiddler session ID.</param>
    private static Session FindSession(int sessionId)
    {
        if (sessionId <= 0)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BridgeDispatcher.FindSession.SessionIDMustBePositive")), "BridgeErrors.BridgeDispatcher.FindSession.SessionIDMustBePositive");
        }

        return FiddlerApplication.UI.GetAllSessions().FirstOrDefault(session => session.id == sessionId)
            ?? throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.BridgeDispatcher.FindSession.SessionWasNotFound", sessionId)), "BridgeErrors.BridgeDispatcher.FindSession.SessionWasNotFound", sessionId);
    }

    private static bool Contains(string? value, string expected)
    {
        return value != null && value.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
