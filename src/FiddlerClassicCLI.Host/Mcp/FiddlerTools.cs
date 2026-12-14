// Exposes bounded, safety-annotated Fiddler operations as MCP tools.
using System.Net.Http.Headers;
using System.Text;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using ModelContextProtocol.Server;

namespace FiddlerClassicCLI.Host.Mcp;

[McpServerToolType]
internal sealed class FiddlerTools
{
    private readonly IBridgeClient _bridgeClient;
    private readonly StatusService _statusService;

    /// <summary>
    /// Creates the MCP tool set from the shared bridge and status services.
    /// </summary>
    /// <param name="bridgeClient">Sends operational requests to Fiddler.</param>
    /// <param name="statusService">Provides offline-capable status information.</param>
    public FiddlerTools(IBridgeClient bridgeClient, StatusService statusService)
    {
        _bridgeClient = bridgeClient;
        _statusService = statusService;
    }

    [McpServerTool(Name = "get_status", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.GetFiddlerClassicInstallationProcessBridgeProxy")]
    public async Task<McpStatus> GetStatus(CancellationToken cancellationToken)
    {
        var status = await _statusService.GetAsync(cancellationToken).ConfigureAwait(false);
        return McpStatus.Create(status);
    }

    [McpServerTool(Name = "start_capture", ReadOnly = false, Destructive = false, Idempotent = true, UseStructuredContent = true)]
    [ResourceDescription(CaptureGuidance.StartKey)]
    public Task<CaptureResponse> StartCapture(CancellationToken cancellationToken)
    {
        return _bridgeClient.SendAsync<SetCaptureRequest, CaptureResponse>(
            Operations.SetCapture,
            new SetCaptureRequest { Enabled = true },
            cancellationToken);
    }

    [McpServerTool(Name = "stop_capture", ReadOnly = false, Destructive = false, Idempotent = true, UseStructuredContent = true)]
    [ResourceDescription(CaptureGuidance.StopKey)]
    public Task<CaptureResponse> StopCapture(CancellationToken cancellationToken)
    {
        return _bridgeClient.SendAsync<SetCaptureRequest, CaptureResponse>(
            Operations.SetCapture,
            new SetCaptureRequest { Enabled = false },
            cancellationToken);
    }

    /// <summary>
    /// Validates request-oriented filters and projects a stable ID-bound page from Fiddler sessions.
    /// </summary>
    /// <param name="minRequestId">The inclusive minimum request ID.</param>
    /// <param name="maxRequestId">The inclusive maximum request ID.</param>
    /// <param name="method">An exact HTTP method filter.</param>
    /// <param name="host">A case-insensitive host substring.</param>
    /// <param name="urlContains">A case-insensitive full URL substring.</param>
    /// <param name="statusCode">An exact HTTP status code.</param>
    /// <param name="contentType">A case-insensitive response content-type substring.</param>
    /// <param name="process">A case-insensitive client process substring.</param>
    /// <param name="headerName">An exact case-insensitive request or response header name.</param>
    /// <param name="headerValue">A case-insensitive request or response header value substring.</param>
    /// <param name="minDurationMs">The minimum completed duration in milliseconds.</param>
    /// <param name="maxDurationMs">The maximum completed duration in milliseconds.</param>
    /// <param name="protocol">An exact HTTP protocol token.</param>
    /// <param name="minBodyBytes">The minimum combined request and response body length.</param>
    /// <param name="maxBodyBytes">The maximum combined request and response body length.</param>
    /// <param name="isError">The optional aborted or HTTP 400+ state.</param>
    /// <param name="bodyContains">The exact UTF-8 byte sequence to find in a body prefix.</param>
    /// <param name="bodyDirection">The request or response body searched.</param>
    /// <param name="bodySearchBytes">The bounded body prefix length searched per request.</param>
    /// <param name="pageSize">The bounded number of results to return.</param>
    /// <param name="newestFirst">Whether results should be ordered by descending request ID.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "list_network_requests", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.ListCapturedNetworkRequestsAndObtainRequest")]
    public async Task<McpNetworkRequestPage> ListNetworkRequests(
        [ResourceDescription("Mcp.FiddlerTools.MinimumRequestIDInclusive")] int? minRequestId = null,
        [ResourceDescription("Mcp.FiddlerTools.MaximumRequestIDInclusive")] int? maxRequestId = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPMethodFilter")] string? method = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveHostSubstringFilter")] string? host = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveFullURLSubstringFilter")] string? urlContains = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPStatusCodeFilter")] int? statusCode = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveResponseContentTypeSubstringFilter")] string? contentType = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveClientProcessSubstringFilter")] string? process = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactCaseInsensitiveRequestOrResponseHeader")] string? headerName = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveRequestOrResponseHeaderValue")] string? headerValue = null,
        [ResourceDescription("Mcp.FiddlerTools.MinimumCompletedRequestDurationInMilliseconds")] double? minDurationMs = null,
        [ResourceDescription("Mcp.FiddlerTools.MaximumCompletedRequestDurationInMilliseconds")] double? maxDurationMs = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPProtocolSuchAsHTTP1")] string? protocol = null,
        [ResourceDescription("Mcp.FiddlerTools.MinimumCombinedRequestAndResponseBodyBytes")] long? minBodyBytes = null,
        [ResourceDescription("Mcp.FiddlerTools.MaximumCombinedRequestAndResponseBodyBytes")] long? maxBodyBytes = null,
        [ResourceDescription("Mcp.FiddlerTools.FilterErrorsAbortedOrStatus400When")] bool? isError = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactUTF8ByteSequenceToFind")] string? bodyContains = null,
        [ResourceDescription("Mcp.FiddlerTools.BodyDirectionUsedByBodyContainsRequestOr")] string bodyDirection = BodyDirections.Response,
        [ResourceDescription("Mcp.FiddlerTools.MaximumBodyPrefixBytesSearchedPerRequest")] int bodySearchBytes = ProtocolConstants.DefaultBodySearchBytes,
        [ResourceDescription("Mcp.FiddlerTools.MaximumRequestsToReturnFrom1To")] int pageSize = ProtocolConstants.DefaultSessionLimit,
        [ResourceDescription("Mcp.FiddlerTools.ReturnNewestRequestsFirst")] bool newestFirst = true,
        CancellationToken cancellationToken = default)
    {
        var request = new ListSessionsRequest
        {
            MinId = minRequestId,
            MaxId = maxRequestId,
            Method = method,
            Host = host,
            UrlContains = urlContains,
            StatusCode = statusCode,
            ContentType = contentType,
            Process = process,
            HeaderName = headerName,
            HeaderValue = headerValue,
            MinDurationMilliseconds = minDurationMs,
            MaxDurationMilliseconds = maxDurationMs,
            Protocol = protocol,
            MinBodyBytes = minBodyBytes,
            MaxBodyBytes = maxBodyBytes,
            IsError = isError,
            BodyContains = bodyContains,
            BodyDirection = bodyDirection,
            BodySearchBytes = bodySearchBytes,
            Limit = pageSize,
            NewestFirst = newestFirst
        };
        SessionSummaryService.ValidateFilterBounds(
            request,
            allowHeaderAndBodySearch: true,
            limitResourceKey: "Mcp.PageSizeBounds",
            limitParamName: nameof(pageSize));

        var response = await _bridgeClient.SendAsync<ListSessionsRequest, ListSessionsResponse>(
            Operations.ListSessions,
            request,
            cancellationToken).ConfigureAwait(false);

        return McpNetworkRequestPage.Create(response, newestFirst);
    }

    /// <summary>
    /// Waits for the first completed request after an exclusive ID cursor and returns timeout state explicitly.
    /// </summary>
    /// <param name="afterRequestId">The exclusive request ID cursor.</param>
    /// <param name="timeoutMs">The bounded wait duration in milliseconds.</param>
    /// <param name="method">An optional exact method filter.</param>
    /// <param name="host">An optional host substring.</param>
    /// <param name="urlContains">An optional URL substring.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "wait_for_network_request", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.WaitForTheFirstCompletedNetworkRequest")]
    public async Task<McpWaitForNetworkRequestResult> WaitForNetworkRequest(
        [ResourceDescription("Mcp.FiddlerTools.ExclusiveRequestIDCursorUse0To")] int afterRequestId = 0,
        [ResourceDescription("Mcp.FiddlerTools.WaitDurationInMillisecondsFrom1Through")] int timeoutMs = ProtocolConstants.DefaultWaitMilliseconds,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPMethodFilter")] string? method = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveHostSubstringFilter")] string? host = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveFullURLSubstringFilter")] string? urlContains = null,
        CancellationToken cancellationToken = default)
    {
        if (afterRequestId < 0)
        {
            throw ResourceErrors.Attach(
                new ArgumentOutOfRangeException(nameof(afterRequestId), ResourceText.English("Mcp.CursorNonNegative")),
                "Mcp.CursorNonNegative");
        }

        RequestInput.ValidateWaitTimeout(timeoutMs, nameof(timeoutMs));
        var response = await _bridgeClient.SendAsync<WaitForSessionRequest, WaitForSessionResponse>(
            Operations.WaitForSession,
            new WaitForSessionRequest
            {
                AfterId = afterRequestId,
                TimeoutMilliseconds = timeoutMs,
                Filters = new ListSessionsRequest
                {
                    Method = method,
                    Host = host,
                    UrlContains = urlContains
                }
            },
            cancellationToken).ConfigureAwait(false);
        return McpWaitForNetworkRequestResult.Create(response);
    }

    /// <summary>
    /// Retrieves one request's metadata and includes exact headers only when explicitly requested.
    /// </summary>
    /// <param name="requestId">The captured request ID.</param>
    /// <param name="includeHeaders">Whether exact request and response headers should be returned.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "get_network_request", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.GetMetadataForARequestIDReturned")]
    public async Task<McpNetworkRequestDetails> GetNetworkRequest(
        [ResourceDescription("Mcp.FiddlerTools.RequestIDReturnedByListNetworkRequests")] int requestId,
        [ResourceDescription("Mcp.FiddlerTools.IncludeExactRequestAndResponseHeaders")] bool includeHeaders = false,
        CancellationToken cancellationToken = default)
    {
        var details = await _bridgeClient.SendAsync<GetSessionDetailsRequest, SessionDetails>(
            Operations.GetSessionDetails,
            new GetSessionDetailsRequest { SessionId = requestId, IncludeHeaders = includeHeaders },
            cancellationToken).ConfigureAwait(false);
        return McpNetworkRequestDetails.Create(details);
    }

    /// <summary>
    /// Reads one bounded body range and returns lossless UTF-8 text only when content metadata and bytes permit it.
    /// </summary>
    /// <param name="requestId">The captured request ID.</param>
    /// <param name="direction">Whether to read the request or response body.</param>
    /// <param name="offset">The zero-based byte offset.</param>
    /// <param name="length">The bounded number of bytes to request.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "get_network_request_body", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.ReadUpTo64KiBFromA")]
    public async Task<McpNetworkBodyChunk> GetNetworkRequestBody(
        [ResourceDescription("Mcp.FiddlerTools.RequestIDReturnedByListNetworkRequests")] int requestId,
        [ResourceDescription("Mcp.FiddlerTools.BodyDirectionRequestOrResponse")] string direction,
        [ResourceDescription("Mcp.FiddlerTools.ZeroBasedByteOffset")] long offset = 0,
        [ResourceDescription("Mcp.FiddlerTools.BytesToReadFrom1Through65536")] int length = ProtocolConstants.McpMaxBodyChunkBytes,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(direction, BodyDirections.Request, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(direction, BodyDirections.Response, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(ResourceText.English("Mcp.BodyDirection"), nameof(direction));
        }

        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), ResourceText.English("Mcp.BodyOffset"));
        }

        if (length < 1 || length > ProtocolConstants.McpMaxBodyChunkBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(length), ResourceText.English("Mcp.BodyLengthBounds", ProtocolConstants.McpMaxBodyChunkBytes));
        }

        var chunk = await _bridgeClient.SendAsync<GetSessionBodyRequest, SessionBodyChunk>(
            Operations.GetSessionBody,
            new GetSessionBodyRequest
            {
                SessionId = requestId,
                Direction = direction,
                Offset = offset,
                Length = length
            },
            cancellationToken).ConfigureAwait(false);

        var bytes = ChunkValidation.ValidateBodyChunk(
            chunk,
            requestId,
            direction,
            offset,
            length,
            "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty");
        var isText = TryDecodeUtf8(chunk.ContentType, bytes, out var text);
        return new McpNetworkBodyChunk
        {
            RequestId = chunk.SessionId,
            Direction = chunk.Direction,
            Offset = chunk.Offset,
            BytesReturned = chunk.BytesReturned,
            TotalBytes = chunk.TotalBytes,
            Eof = chunk.EndOfBody,
            ContentType = chunk.ContentType,
            Encoding = isText ? "text" : "base64",
            Data = isText ? text : chunk.Base64Data
        };
    }

    [McpServerTool(Name = "clear_network_requests", ReadOnly = false, Destructive = true, Idempotent = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.PermanentlyRemoveAllCapturedNetworkRequestsFrom")]
    public Task<ClearSessionsResponse> ClearNetworkRequests(
        [ResourceDescription("Mcp.FiddlerTools.MustBeTrueToConfirmDestructiveClearing")] bool confirm,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<ClearSessionsRequest, ClearSessionsResponse>(
            Operations.ClearSessions,
            new ClearSessionsRequest { Confirm = confirm },
            cancellationToken);
    }

    /// <summary>
    /// Removes an exact set of captured requests after explicit destructive confirmation.
    /// </summary>
    /// <param name="requestIds">The complete bounded request ID set.</param>
    /// <param name="confirm">Whether the caller explicitly confirmed deletion.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "remove_network_requests", ReadOnly = false, Destructive = true, Idempotent = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.PermanentlyRemoveOnlyTheSpecifiedCapturedNetwork")]
    public Task<RemoveSessionsResponse> RemoveNetworkRequests(
        [ResourceDescription("Mcp.FiddlerTools.OneTo1000RequestIDsReturnedBy")] int[] requestIds,
        [ResourceDescription("Mcp.FiddlerTools.MustBeTrueToConfirmDestructiveRemoval")] bool confirm,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<RemoveSessionsRequest, RemoveSessionsResponse>(
            Operations.RemoveSessions,
            new RemoveSessionsRequest { SessionIds = requestIds, Confirm = confirm },
            cancellationToken);
    }

    /// <summary>
    /// Maps request IDs and explicit overwrite controls into a SAZ export operation.
    /// </summary>
    /// <param name="path">The absolute destination SAZ path.</param>
    /// <param name="requestIds">The optional captured request IDs to export.</param>
    /// <param name="overwrite">Whether an existing archive may be replaced.</param>
    /// <param name="confirmOverwrite">Whether replacement has been explicitly confirmed.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "save_network_archive", ReadOnly = false, Destructive = true, Idempotent = false, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.SaveCapturedNetworkRequestsToAnAbsolute")]
    public async Task<McpNetworkArchiveResult> SaveNetworkArchive(
        [ResourceDescription("Mcp.FiddlerTools.AbsoluteDestinationPathEndingInSaz")] string path,
        [ResourceDescription("Mcp.FiddlerTools.OptionalRequestIDsFromListNetworkRequests")] int[]? requestIds = null,
        [ResourceDescription("Mcp.FiddlerTools.AllowReplacementOfAnExistingArchive")] bool overwrite = false,
        [ResourceDescription("Mcp.FiddlerTools.ExplicitlyConfirmReplacementOfAnExistingArchive")] bool confirmOverwrite = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _bridgeClient.SendAsync<SaveSessionsRequest, ArchiveResponse>(
            Operations.SaveSessions,
            new SaveSessionsRequest
            {
                Path = path,
                SessionIds = requestIds,
                Overwrite = overwrite,
                ConfirmOverwrite = confirmOverwrite
            },
            cancellationToken).ConfigureAwait(false);
        return McpNetworkArchiveResult.Create(result);
    }

    /// <summary>
    /// Imports captured requests from an existing absolute SAZ path.
    /// </summary>
    /// <param name="path">The absolute source SAZ path.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "load_network_archive", ReadOnly = false, Destructive = false, Idempotent = false, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.LoadCapturedNetworkRequestsFromAnExisting")]
    public async Task<McpNetworkArchiveResult> LoadNetworkArchive(
        [ResourceDescription("Mcp.FiddlerTools.AbsoluteSourcePathEndingInSaz")] string path,
        CancellationToken cancellationToken = default)
    {
        var result = await _bridgeClient.SendAsync<LoadSessionsRequest, ArchiveResponse>(
            Operations.LoadSessions,
            new LoadSessionsRequest { Path = path },
            cancellationToken).ConfigureAwait(false);
        return McpNetworkArchiveResult.Create(result);
    }

    /// <summary>
    /// Queues one captured request for conditional or unconditional replay.
    /// </summary>
    /// <param name="requestId">The captured request ID.</param>
    /// <param name="unconditional">Whether conditional request headers should be omitted.</param>
    /// <param name="wait">Whether to wait for the resulting completed request.</param>
    /// <param name="timeoutMs">The bounded wait duration in milliseconds.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "replay_network_request", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.QueueReplayOfACapturedNetworkRequest")]
    public async Task<McpQueuedRequestResult> ReplayNetworkRequest(
        [ResourceDescription("Mcp.FiddlerTools.RequestIDReturnedByListNetworkRequests")] int requestId,
        [ResourceDescription("Mcp.FiddlerTools.ReplayWithoutConditionalRequestHeaders")] bool unconditional = false,
        [ResourceDescription("Mcp.FiddlerTools.WaitForTheResultingCompletedNetworkRequest")] bool wait = false,
        [ResourceDescription("Mcp.FiddlerTools.WaitDurationInMillisecondsFrom1Through")] int timeoutMs = ProtocolConstants.DefaultWaitMilliseconds,
        CancellationToken cancellationToken = default)
    {
        if (wait)
        {
            RequestInput.ValidateWaitTimeout(timeoutMs, nameof(timeoutMs));
        }

        var queued = await _bridgeClient.SendAsync<ReplaySessionRequest, QueuedResponse>(
            Operations.ReplaySession,
            new ReplaySessionRequest { SessionId = requestId, Unconditional = unconditional },
            cancellationToken).ConfigureAwait(false);
        return await WaitForQueuedRequest(queued, wait, timeoutMs, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Enforces exclusive text or base64 bodies, validates request input, and queues the composed request.
    /// </summary>
    /// <param name="url">The absolute HTTP or HTTPS URL.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="headers">The optional ordered <c>Name: value</c> headers.</param>
    /// <param name="body">An optional UTF-8 text body.</param>
    /// <param name="bodyBase64">An optional base64-encoded body.</param>
    /// <param name="wait">Whether to wait for the resulting completed request.</param>
    /// <param name="timeoutMs">The bounded wait duration in milliseconds.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "send_request", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.QueueAnHTTPOrHTTPSRequestThrough")]
    public async Task<McpQueuedRequestResult> SendRequest(
        [ResourceDescription("Mcp.FiddlerTools.AbsoluteHttpOrHttpsURL")] string url,
        [ResourceDescription("Mcp.FiddlerTools.HTTPMethod")] string method = "GET",
        [ResourceDescription("Mcp.FiddlerTools.HeadersFormattedAsNameValueCRAnd")] string[]? headers = null,
        [ResourceDescription("Mcp.FiddlerTools.OptionalUTF8RequestBody")] string? body = null,
        [ResourceDescription("Mcp.FiddlerTools.OptionalBase64RequestBodyCannotBeCombined")] string? bodyBase64 = null,
        [ResourceDescription("Mcp.FiddlerTools.WaitForTheResultingCompletedNetworkRequest")] bool wait = false,
        [ResourceDescription("Mcp.FiddlerTools.WaitDurationInMillisecondsFrom1Through")] int timeoutMs = ProtocolConstants.DefaultWaitMilliseconds,
        CancellationToken cancellationToken = default)
    {
        if (body is not null && bodyBase64 is not null)
        {
            throw new ArgumentException(ResourceText.English("Mcp.BodyConflict"));
        }

        if (wait)
        {
            RequestInput.ValidateWaitTimeout(timeoutMs, nameof(timeoutMs));
        }

        var parsedHeaders = RequestInput.ParseHeaders(headers ?? Array.Empty<string>());
        string? encodedBody;
        if (body is not null)
        {
            encodedBody = RequestInput.EncodeTextBody(body);
        }
        else
        {
            RequestInput.ValidateBody(bodyBase64);
            encodedBody = bodyBase64;
        }

        var queued = await _bridgeClient.SendAsync<SendRequestRequest, QueuedResponse>(
            Operations.SendRequest,
            new SendRequestRequest
            {
                Url = url,
                Method = method,
                Headers = parsedHeaders,
                BodyBase64 = encodedBody
            },
            cancellationToken).ConfigureAwait(false);
        return await WaitForQueuedRequest(queued, wait, timeoutMs, cancellationToken).ConfigureAwait(false);
    }

    [McpServerTool(Name = "diff_network_requests", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.CompareRequestMetadataExactOrderedHeadersTimings")]
    public Task<SessionDiffResponse> DiffNetworkRequests(
        [ResourceDescription("Mcp.FiddlerTools.LeftRequestID")] int leftRequestId,
        [ResourceDescription("Mcp.FiddlerTools.RightRequestID")] int rightRequestId,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<DiffSessionsRequest, SessionDiffResponse>(
            Operations.DiffSessions,
            new DiffSessionsRequest { LeftSessionId = leftRequestId, RightSessionId = rightRequestId },
            cancellationToken);
    }

    [McpServerTool(Name = "list_websocket_messages", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.ListWebSocketFrameMetadataForACaptured")]
    public Task<ListWebSocketMessagesResponse> ListWebSocketMessages(
        [ResourceDescription("Mcp.FiddlerTools.RequestIDWhoseSessionContainsTheWebSocket")] int requestId,
        [ResourceDescription("Mcp.FiddlerTools.ZeroBasedMessageOffset")] int offset = 0,
        [ResourceDescription("Mcp.FiddlerTools.MaximumMessagesToReturnFrom1Through")] int limit = ProtocolConstants.DefaultSessionLimit,
        CancellationToken cancellationToken = default)
    {
        if (offset < 0)
        {
            throw ResourceErrors.Attach(
                new ArgumentOutOfRangeException(nameof(offset), ResourceText.English("Mcp.BodyOffset")),
                "Mcp.BodyOffset");
        }

        if (limit < 1 || limit > ProtocolConstants.MaxWebSocketMessageLimit)
        {
            throw ResourceErrors.Attach(
                new ArgumentOutOfRangeException(nameof(limit), ResourceText.English("Mcp.WebSocketLimitBounds", ProtocolConstants.MaxWebSocketMessageLimit)),
                "Mcp.WebSocketLimitBounds",
                ProtocolConstants.MaxWebSocketMessageLimit);
        }

        return _bridgeClient.SendAsync<ListWebSocketMessagesRequest, ListWebSocketMessagesResponse>(
            Operations.ListWebSocketMessages,
            new ListWebSocketMessagesRequest { SessionId = requestId, Offset = offset, Limit = limit },
            cancellationToken);
    }

    /// <summary>
    /// Reads one bounded WebSocket payload range and emits lossless text only for complete valid UTF-8 bytes.
    /// </summary>
    /// <param name="requestId">The tunnel request ID.</param>
    /// <param name="messageId">The WebSocket message ID.</param>
    /// <param name="offset">The zero-based payload offset.</param>
    /// <param name="length">The bounded byte count.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "get_websocket_message", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.FiddlerTools.ReadUpTo64KiBFromOne")]
    public async Task<McpWebSocketMessageChunk> GetWebSocketMessage(
        [ResourceDescription("Mcp.FiddlerTools.RequestIDWhoseSessionContainsTheWebSocket")] int requestId,
        [ResourceDescription("Mcp.FiddlerTools.MessageIDReturnedByListWebsocketMessages")] int messageId,
        [ResourceDescription("Mcp.FiddlerTools.ZeroBasedPayloadOffset")] long offset = 0,
        [ResourceDescription("Mcp.FiddlerTools.BytesToReadFrom1Through65536")] int length = ProtocolConstants.McpMaxBodyChunkBytes,
        CancellationToken cancellationToken = default)
    {
        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), ResourceText.English("Mcp.BodyOffset"));
        }

        if (length < 1 || length > ProtocolConstants.McpMaxBodyChunkBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(length), ResourceText.English("Mcp.BodyLengthBounds", ProtocolConstants.McpMaxBodyChunkBytes));
        }

        var chunk = await _bridgeClient.SendAsync<GetWebSocketMessageRequest, WebSocketMessageChunk>(
            Operations.GetWebSocketMessage,
            new GetWebSocketMessageRequest
            {
                SessionId = requestId,
                MessageId = messageId,
                Offset = offset,
                Length = length
            },
            cancellationToken).ConfigureAwait(false);
        var bytes = ChunkValidation.ValidateWebSocketChunk(
            chunk,
            requestId,
            messageId,
            offset,
            length,
            "CliSession.CliActions.TheFiddlerBridgeReturnedAnEmptyWebSocket");
        return McpWebSocketMessageChunk.Create(chunk, bytes);
    }

    /// <summary>
    /// Optionally waits after an accepted queue operation and projects timeout state without throwing.
    /// </summary>
    /// <param name="queued">The accepted queue operation and correlation hints.</param>
    /// <param name="wait">Whether the caller requested completion waiting.</param>
    /// <param name="timeoutMs">The bounded wait duration.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    private async Task<McpQueuedRequestResult> WaitForQueuedRequest(
        QueuedResponse queued,
        bool wait,
        int timeoutMs,
        CancellationToken cancellationToken)
    {
        var (timedOut, session) = await RequestInput.WaitForQueuedRequestAsync(
            _bridgeClient,
            queued,
            wait,
            timeoutMs,
            cancellationToken).ConfigureAwait(false);
        return new McpQueuedRequestResult
        {
            Queued = queued,
            TimedOut = timedOut,
            CapturedRequest = session is null ? null : McpNetworkRequestSummary.Create(session)
        };
    }

    /// <summary>
    /// Decodes bytes only for textual media types declared as UTF-8 and rejects invalid or ambiguous declarations.
    /// </summary>
    /// <param name="contentType">The captured Content-Type header.</param>
    /// <param name="bytes">The exact body chunk bytes.</param>
    /// <param name="text">Receives decoded text when the method succeeds.</param>
    private static bool TryDecodeUtf8(string? contentType, byte[] bytes, out string text)
    {
        text = string.Empty;
        if (string.IsNullOrWhiteSpace(contentType)
            || !MediaTypeHeaderValue.TryParse(contentType, out var parsed)
            || !IsTextualMediaType(parsed.MediaType))
        {
            return false;
        }

        string? charset = null;
        var charsetCount = 0;
        foreach (var parameter in parsed.Parameters)
        {
            if (string.Equals(parameter.Name, "charset", StringComparison.OrdinalIgnoreCase))
            {
                charsetCount++;
                charset = parameter.Value?.Trim().Trim('"');
            }
        }

        // Treat duplicate or non-UTF-8 charset declarations as binary so bytes are preserved losslessly.
        if (charsetCount > 1)
        {
            return false;
        }

        if (charsetCount == 1
            && !string.Equals(charset, "utf-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(charset, "utf8", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            text = RequestInput.StrictUtf8.GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static bool IsTextualMediaType(string? mediaType)
    {
        if (string.IsNullOrWhiteSpace(mediaType))
        {
            return false;
        }

        return mediaType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "application/json", StringComparison.OrdinalIgnoreCase)
            || mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "application/xml", StringComparison.OrdinalIgnoreCase)
            || mediaType.EndsWith("+xml", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "application/javascript", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "application/x-javascript", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "application/ecmascript", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);
    }
}
