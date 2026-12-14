// Exposes safety-annotated managed request and response breakpoint operations as MCP tools.
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
using ModelContextProtocol.Server;

namespace FiddlerClassicCLI.Host.Mcp;

[McpServerToolType]
internal sealed class BreakpointTools
{
    private readonly IBridgeClient _bridgeClient;

    /// <summary>
    /// Creates the breakpoint MCP tool set over the shared bridge client.
    /// </summary>
    /// <param name="bridgeClient">Sends typed operations to the loaded Fiddler extension.</param>
    public BreakpointTools(IBridgeClient bridgeClient)
    {
        _bridgeClient = bridgeClient;
    }

    [McpServerTool(Name = "list_network_breakpoint_arms", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.ListActiveRequestAndResponseBreakpointArms")]
    public Task<ListBreakpointArmsResponse> ListArms(CancellationToken cancellationToken)
    {
        return _bridgeClient.SendAsync<EmptyRequest, ListBreakpointArmsResponse>(
            Operations.ListBreakpointArms,
            new EmptyRequest(),
            cancellationToken);
    }

    /// <summary>
    /// Arms a bounded future request or response breakpoint.
    /// </summary>
    /// <param name="stage">The request or response pause stage.</param>
    /// <param name="method">An optional exact method.</param>
    /// <param name="host">An optional host substring.</param>
    /// <param name="urlContains">An optional full URL substring.</param>
    /// <param name="statusCode">An optional response status.</param>
    /// <param name="contentType">An optional response content-type substring.</param>
    /// <param name="process">An optional client process substring.</param>
    /// <param name="headerName">An optional exact stage header name.</param>
    /// <param name="headerValue">An optional stage header value substring.</param>
    /// <param name="oneShot">Whether the arm is removed after its first match.</param>
    /// <param name="holdMs">How long a managed pause remains before automatic resume.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "arm_network_breakpoint", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.ArmAFutureRequestOrResponsePause")]
    public Task<BreakpointArmMutationResponse> Arm(
        [ResourceDescription("Mcp.BreakpointTools.BreakpointStageRequestOrResponse")] string stage,
        [ResourceDescription("Mcp.FiddlerTools.ExactHTTPMethodFilter")] string? method = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveHostSubstringFilter")] string? host = null,
        [ResourceDescription("Mcp.FiddlerTools.CaseInsensitiveFullURLSubstringFilter")] string? urlContains = null,
        [ResourceDescription("Mcp.BreakpointTools.ExactResponseStatusFilterForTheResponse")] int? statusCode = null,
        [ResourceDescription("Mcp.BreakpointTools.ResponseContentTypeSubstringForTheResponse")] string? contentType = null,
        [ResourceDescription("Mcp.BreakpointTools.ClientProcessSubstringFilter")] string? process = null,
        [ResourceDescription("Mcp.BreakpointTools.ExactRequestOrResponseHeaderNameFor")] string? headerName = null,
        [ResourceDescription("Mcp.BreakpointTools.HeaderValueSubstringRequiresHeaderName")] string? headerValue = null,
        [ResourceDescription("Mcp.BreakpointTools.RemoveTheArmAfterItsFirstMatch")] bool oneShot = true,
        [ResourceDescription("Mcp.BreakpointTools.AutomaticHoldTimeoutInMillisecondsFrom1")] int holdMs = ProtocolConstants.DefaultBreakpointHoldMilliseconds,
        CancellationToken cancellationToken = default)
    {
        if (holdMs < 1 || holdMs > ProtocolConstants.MaxBreakpointHoldMilliseconds)
        {
            throw ResourceErrors.Attach(
                new ArgumentOutOfRangeException(nameof(holdMs), ResourceText.English("Mcp.HoldBounds", ProtocolConstants.MaxBreakpointHoldMilliseconds)),
                "Mcp.HoldBounds",
                ProtocolConstants.MaxBreakpointHoldMilliseconds);
        }

        return _bridgeClient.SendAsync<ArmBreakpointRequest, BreakpointArmMutationResponse>(
            Operations.ArmBreakpoint,
            new ArmBreakpointRequest
            {
                Stage = stage,
                Filter = new BreakpointFilterDto
                {
                    Method = method,
                    Host = host,
                    UrlContains = urlContains,
                    StatusCode = statusCode,
                    ContentType = contentType,
                    Process = process,
                    HeaderName = headerName,
                    HeaderValue = headerValue
                },
                OneShot = oneShot,
                HoldMilliseconds = holdMs
            },
            cancellationToken);
    }

    [McpServerTool(Name = "disarm_network_breakpoint", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.RemoveOneBreakpointArmSessionsAlreadyPaused")]
    public Task<BreakpointArmMutationResponse> Disarm(
        [ResourceDescription("Mcp.BreakpointTools.ArmIDReturnedByArmNetworkBreakpoint")] string armId,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<DisarmBreakpointRequest, BreakpointArmMutationResponse>(
            Operations.DisarmBreakpoint,
            new DisarmBreakpointRequest { ArmId = armId },
            cancellationToken);
    }

    [McpServerTool(Name = "list_pending_network_breakpoints", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.ListSessionsCurrentlyPausedAtRequestOr")]
    public Task<ListPendingBreakpointsResponse> ListPending(
        [ResourceDescription("Mcp.BreakpointTools.OptionalBreakpointStageRequestOrResponse")] string? stage = null,
        [ResourceDescription("Mcp.BreakpointTools.OptionalExactFiddlerRequestSessionID")] int? requestId = null,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<ListPendingBreakpointsRequest, ListPendingBreakpointsResponse>(
            Operations.ListPendingBreakpoints,
            new ListPendingBreakpointsRequest { Stage = stage, SessionId = requestId },
            cancellationToken);
    }

    [McpServerTool(Name = "wait_for_network_breakpoint", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.WaitForTheFirstCurrentlyPausedBreakpoint")]
    public Task<WaitForBreakpointResponse> Wait(
        [ResourceDescription("Mcp.BreakpointTools.ExclusiveSequenceCursorUse0ForThe")] long afterSequence = 0,
        [ResourceDescription("Mcp.FiddlerTools.WaitDurationInMillisecondsFrom1Through")] int timeoutMs = ProtocolConstants.DefaultWaitMilliseconds,
        [ResourceDescription("Mcp.BreakpointTools.OptionalBreakpointStageRequestOrResponse")] string? stage = null,
        [ResourceDescription("Mcp.BreakpointTools.OptionalExactFiddlerRequestSessionID")] int? requestId = null,
        CancellationToken cancellationToken = default)
    {
        if (afterSequence < 0)
        {
            throw ResourceErrors.Attach(
                new ArgumentOutOfRangeException(nameof(afterSequence), ResourceText.English("Mcp.CursorNonNegative")),
                "Mcp.CursorNonNegative");
        }

        RequestInput.ValidateWaitTimeout(timeoutMs, nameof(timeoutMs));
        return _bridgeClient.SendAsync<WaitForBreakpointRequest, WaitForBreakpointResponse>(
            Operations.WaitForBreakpoint,
            new WaitForBreakpointRequest
            {
                AfterSequence = afterSequence,
                TimeoutMilliseconds = timeoutMs,
                Stage = stage,
                SessionId = requestId
            },
            cancellationToken);
    }

    [McpServerTool(Name = "get_network_breakpoint", ReadOnly = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.GetOneCurrentlyPausedBreakpointExactHeaders")]
    public Task<BreakpointDetailsResponse> Get(
        [ResourceDescription("Mcp.BreakpointTools.BreakpointIDReturnedByListPendingNetwork")] string breakpointId,
        [ResourceDescription("Mcp.FiddlerTools.IncludeExactRequestAndResponseHeaders")] bool includeHeaders = false,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<GetBreakpointRequest, BreakpointDetailsResponse>(
            Operations.GetBreakpoint,
            new GetBreakpointRequest { BreakpointId = breakpointId, IncludeHeaders = includeHeaders },
            cancellationToken);
    }

    /// <summary>
    /// Applies stage-appropriate in-flight request or response mutations.
    /// </summary>
    /// <param name="breakpointId">The pending breakpoint ID.</param>
    /// <param name="method">An optional request method replacement.</param>
    /// <param name="url">An optional request URL replacement.</param>
    /// <param name="statusCode">An optional response status replacement.</param>
    /// <param name="statusDescription">An optional response reason phrase replacement.</param>
    /// <param name="setHeaders">Stage headers in Name: value form.</param>
    /// <param name="removeHeaders">Stage header names to remove.</param>
    /// <param name="bodyBase64">An optional complete replacement body.</param>
    /// <param name="cancellationToken">Cancels the bridge request.</param>
    [McpServerTool(Name = "update_network_breakpoint", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.MutateAPausedRequestOrResponseBefore")]
    public Task<BreakpointDetailsResponse> Update(
        [ResourceDescription("Mcp.BreakpointTools.BreakpointIDReturnedByListPendingNetwork")] string breakpointId,
        [ResourceDescription("Mcp.BreakpointTools.ReplacementRequestMethod")] string? method = null,
        [ResourceDescription("Mcp.BreakpointTools.ReplacementAbsoluteHTTPOrHTTPSRequestURL")] string? url = null,
        [ResourceDescription("Mcp.BreakpointTools.ReplacementResponseStatusCode")] int? statusCode = null,
        [ResourceDescription("Mcp.BreakpointTools.ReplacementResponseStatusDescription")] string? statusDescription = null,
        [ResourceDescription("Mcp.BreakpointTools.StageHeadersInNameValueForm")] string[]? setHeaders = null,
        [ResourceDescription("Mcp.BreakpointTools.StageHeaderNamesToRemove")] string[]? removeHeaders = null,
        [ResourceDescription("Mcp.BreakpointTools.CompleteReplacementBodyEncodedAsBase64Omit")] string? bodyBase64 = null,
        CancellationToken cancellationToken = default)
    {
        RequestInput.ValidateBody(bodyBase64);
        return _bridgeClient.SendAsync<UpdateBreakpointRequest, BreakpointDetailsResponse>(
            Operations.UpdateBreakpoint,
            new UpdateBreakpointRequest
            {
                BreakpointId = breakpointId,
                Method = method,
                Url = url,
                StatusCode = statusCode,
                StatusDescription = statusDescription,
                SetHeaders = RequestInput.ParseHeaders(setHeaders ?? Array.Empty<string>()),
                RemoveHeaders = removeHeaders ?? Array.Empty<string>(),
                BodyBase64 = bodyBase64
            },
            cancellationToken);
    }

    [McpServerTool(Name = "resume_network_breakpoint", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.ResumeOneCurrentlyPausedRequestOrResponse")]
    public Task<BreakpointActionResponse> Resume(
        [ResourceDescription("Mcp.BreakpointTools.BreakpointIDReturnedByListPendingNetwork")] string breakpointId,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<BreakpointActionRequest, BreakpointActionResponse>(
            Operations.ResumeBreakpoint,
            new BreakpointActionRequest { BreakpointId = breakpointId },
            cancellationToken);
    }

    [McpServerTool(Name = "abort_network_breakpoint", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true, UseStructuredContent = true)]
    [ResourceDescription("Mcp.BreakpointTools.AbortOneCurrentlyPausedNetworkSessionRequires")]
    public Task<BreakpointActionResponse> Abort(
        [ResourceDescription("Mcp.BreakpointTools.BreakpointIDReturnedByListPendingNetwork")] string breakpointId,
        [ResourceDescription("Mcp.BreakpointTools.MustBeTrueToConfirmAbortingThe")] bool confirm,
        CancellationToken cancellationToken = default)
    {
        return _bridgeClient.SendAsync<BreakpointActionRequest, BreakpointActionResponse>(
            Operations.AbortBreakpoint,
            new BreakpointActionRequest { BreakpointId = breakpointId, Confirm = confirm },
            cancellationToken);
    }
}
