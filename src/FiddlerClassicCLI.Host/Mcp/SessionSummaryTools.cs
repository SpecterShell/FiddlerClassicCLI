// Exposes metadata-only aggregation of one bounded network-request page through MCP.
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using ModelContextProtocol.Server;

namespace FiddlerClassicCLI.Host.Mcp;

[McpServerToolType]
internal sealed class SessionSummaryTools
{
    private readonly SessionSummaryService _summaryService;

    /// <summary>
    /// Creates the summary tool using the same host service as CLI summary output.
    /// </summary>
    /// <param name="bridgeClient">Retrieves bounded captured metadata without sending network traffic.</param>
    public SessionSummaryTools(IBridgeClient bridgeClient)
    {
        _summaryService = new SessionSummaryService(bridgeClient);
    }

    /// <summary>
    /// Summarizes a single filtered metadata page without reading headers, bodies, or later pages.
    /// </summary>
    /// <param name="minRequestId">The inclusive minimum request ID.</param>
    /// <param name="maxRequestId">The inclusive maximum request ID.</param>
    /// <param name="method">An exact HTTP method filter.</param>
    /// <param name="host">A case-insensitive host substring.</param>
    /// <param name="urlContains">A case-insensitive full URL substring.</param>
    /// <param name="statusCode">An exact HTTP status code.</param>
    /// <param name="contentType">A case-insensitive response content-type substring.</param>
    /// <param name="process">A case-insensitive client process substring.</param>
    /// <param name="minDurationMs">The minimum completed duration in milliseconds.</param>
    /// <param name="maxDurationMs">The maximum completed duration in milliseconds.</param>
    /// <param name="protocol">An exact HTTP protocol token.</param>
    /// <param name="minBodyBytes">The minimum combined captured request and response body length.</param>
    /// <param name="maxBodyBytes">The maximum combined captured request and response body length.</param>
    /// <param name="isError">The optional aborted or HTTP 400+ state.</param>
    /// <param name="limit">The maximum number of matching requests included in the aggregates.</param>
    /// <param name="newestFirst">Whether to select requests in descending ID order.</param>
    /// <param name="cancellationToken">Cancels the list call and aggregation.</param>
    /// <returns>Returned-page scope, truncation, host/status counts, body-byte totals, and completed timings.</returns>
    [McpServerTool(Name = "summarize_network_requests", ReadOnly = true, Destructive = false,
        Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [ResourceDescription("Mcp.SessionSummaryTools.SummarizeOneBoundedPageOfCapturedNetwork")]
    public Task<SessionSummaryResult> SummarizeNetworkRequests(
        [ResourceDescription("Mcp.FiddlerTools.MinimumRequestIDInclusive")] int? minRequestId = null,
        [ResourceDescription("Mcp.FiddlerTools.MaximumRequestIDInclusive")] int? maxRequestId = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPMethodFilter")] string? method = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveHostSubstringFilter")] string? host = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveFullURLSubstringFilter")] string? urlContains = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPStatusCodeFilter")] int? statusCode = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveResponseContentTypeSubstringFilter")] string? contentType = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveClientProcessSubstringFilter")] string? process = null,
        [ResourceDescription("Mcp.SessionSummaryTools.MinimumCompletedDurationInMillisecondsFiniteAnd")] double? minDurationMs = null,
        [ResourceDescription("Mcp.SessionSummaryTools.MaximumCompletedDurationInMillisecondsFiniteAnd")] double? maxDurationMs = null,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPProtocolSuchAsHTTP1")] string? protocol = null,
        [ResourceDescription("Mcp.SessionSummaryTools.MinimumCombinedCapturedRequestAndResponseBody")] long? minBodyBytes = null,
        [ResourceDescription("Mcp.SessionSummaryTools.MaximumCombinedCapturedRequestAndResponseBody")] long? maxBodyBytes = null,
        [ResourceDescription("Mcp.FiddlerTools.FilterErrorsAbortedOrStatus400When")] bool? isError = null,
        [ResourceDescription("Mcp.SessionSummaryTools.MaximumRequestsToAggregateFrom1Through")] int limit = ProtocolConstants.DefaultSessionLimit,
        [ResourceDescription("Mcp.SessionSummaryTools.SelectNewestRequestsFirstFalseSelectsOldest")] bool newestFirst = true,
        CancellationToken cancellationToken = default)
    {
        return _summaryService.SummarizeAsync(new ListSessionsRequest
        {
            MinId = minRequestId,
            MaxId = maxRequestId,
            Method = method,
            Host = host,
            UrlContains = urlContains,
            StatusCode = statusCode,
            ContentType = contentType,
            Process = process,
            MinDurationMilliseconds = minDurationMs,
            MaxDurationMilliseconds = maxDurationMs,
            Protocol = protocol,
            MinBodyBytes = minBodyBytes,
            MaxBodyBytes = maxBodyBytes,
            IsError = isError,
            Limit = limit,
            NewestFirst = newestFirst
        }, cancellationToken);
    }
}
