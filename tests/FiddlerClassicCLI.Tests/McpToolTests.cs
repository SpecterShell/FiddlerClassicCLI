// Verifies the MCP tool surface, annotations, pagination, and body encoding behavior.
using System.ComponentModel;
using System.Reflection;
using System.Text;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;
using FiddlerClassicCLI.Localization;
using ModelContextProtocol.Server;

namespace FiddlerClassicCLI.Tests;

public sealed class McpToolTests
{
    /// <summary>
    /// Verifies the exact public tool set and its read-only, destructive, open-world, and structured annotations.
    /// </summary>
    [Fact]
    public void ExposesApprovedToolSetAndSafetyAnnotations()
    {
        var tools = typeof(FiddlerTools)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Select(method => (Method: method, Attribute: method.GetCustomAttribute<McpServerToolAttribute>()))
            .Where(item => item.Attribute is not null)
            .ToDictionary(item => item.Attribute!.Name!, item => item.Attribute!);

        var expected = new[]
        {
            "get_status", "start_capture", "stop_capture", "list_network_requests", "wait_for_network_request",
            "get_network_request", "get_network_request_body", "clear_network_requests", "remove_network_requests",
            "save_network_archive", "load_network_archive", "replay_network_request", "send_request",
            "diff_network_requests", "list_websocket_messages", "get_websocket_message"
        };
        Assert.Equal(expected.Order(), tools.Keys.Order());
        Assert.True(tools["get_status"].ReadOnly);
        Assert.True(tools["clear_network_requests"].Destructive);
        Assert.True(tools["remove_network_requests"].Destructive);
        Assert.True(tools["save_network_archive"].Destructive);
        Assert.True(tools["replay_network_request"].OpenWorld);
        Assert.True(tools["send_request"].OpenWorld);
        Assert.All(tools.Values, attribute => Assert.True(attribute.UseStructuredContent));
    }

    /// <summary>Checks shared guidance and attachment forwarding through a fake bridge without daemon or proxy access.</summary>
    /// <param name="methodName">The capture tool method to inspect.</param>
    /// <param name="descriptionKey">The shared resource key for the tool's English description.</param>
    /// <param name="enabled">The requested system proxy attachment state.</param>
    [Theory]
    [InlineData(nameof(FiddlerTools.StartCapture), CaptureGuidance.StartKey, true)]
    [InlineData(nameof(FiddlerTools.StopCapture), CaptureGuidance.StopKey, false)]
    public async Task CaptureToolsShareGuidanceAndForwardAttachmentOnly(string methodName, string descriptionKey, bool enabled)
    {
        var method = typeof(FiddlerTools).GetMethod(methodName)!;
        Assert.Equal(ResourceText.English(descriptionKey), method.GetCustomAttribute<DescriptionAttribute>()!.Description);
        var attribute = method.GetCustomAttribute<McpServerToolAttribute>()!;
        Assert.False(attribute.ReadOnly);
        Assert.False(attribute.Destructive);
        Assert.True(attribute.Idempotent);

        var calls = 0;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) =>
            {
                calls++;
                Assert.Equal(Operations.SetCapture, operation);
                Assert.Equal(enabled, Assert.IsType<SetCaptureRequest>(request).Enabled);
                return new CaptureResponse { IsProxyAttached = enabled };
            }
        };
        var tools = CreateTools(bridge);
        var response = enabled
            ? await tools.StartCapture(TestContext.Current.CancellationToken)
            : await tools.StopCapture(TestContext.Current.CancellationToken);

        Assert.Equal(enabled, response.IsProxyAttached);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task SessionListForwardsRichFilters()
    {
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) =>
            {
                Assert.Equal(Operations.ListSessions, operation);
                var filters = Assert.IsType<ListSessionsRequest>(request);
                Assert.Equal("Authorization", filters.HeaderName);
                Assert.Equal(250, filters.MinDurationMilliseconds);
                Assert.Equal("HTTP/2", filters.Protocol);
                Assert.True(filters.IsError);
                Assert.Equal("needle", filters.BodyContains);
                Assert.Equal(4096, filters.BodySearchBytes);
                return new ListSessionsResponse();
            }
        };

        await CreateTools(bridge).ListNetworkRequests(
            headerName: "Authorization",
            minDurationMs: 250,
            protocol: "HTTP/2",
            isError: true,
            bodyContains: "needle",
            bodySearchBytes: 4096,
            cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task WaitToolReturnsExplicitTimeoutState()
    {
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) =>
            {
                Assert.Equal(Operations.WaitForSession, operation);
                Assert.Equal(42, Assert.IsType<WaitForSessionRequest>(request).AfterId);
                return new WaitForSessionResponse { Matched = false, LatestSessionId = 45 };
            }
        };

        var result = await CreateTools(bridge).WaitForNetworkRequest(
            afterRequestId: 42,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(result.Matched);
        Assert.Equal(45, result.LatestRequestId);
        Assert.Null(result.Request);
    }

    [Fact]
    public async Task SendRequestCanWaitForCorrelatedCapture()
    {
        var calls = 0;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) =>
            {
                calls++;
                if (operation == Operations.SendRequest)
                {
                    return new QueuedResponse
                    {
                        Accepted = true,
                        BaselineSessionId = 10,
                        ExpectedMethod = "GET",
                        ExpectedUrl = "https://example.test/"
                    };
                }

                Assert.Equal(Operations.WaitForSession, operation);
                var wait = Assert.IsType<WaitForSessionRequest>(request);
                Assert.Equal(10, wait.AfterId);
                Assert.Equal("https://example.test/", wait.Filters.UrlExact);
                Assert.Null(wait.Filters.UrlContains);
                return new WaitForSessionResponse
                {
                    Matched = true,
                    Session = new SessionSummary { Id = 11, Url = "https://example.test/" }
                };
            }
        };

        var result = await CreateTools(bridge).SendRequest(
            "https://example.test/",
            wait: true,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(2, calls);
        Assert.Equal(11, result.CapturedRequest?.RequestId);
    }

    [Fact]
    public async Task WebSocketTextFrameReturnsTextMetadata()
    {
        var bytes = Encoding.UTF8.GetBytes("hello");
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) =>
            {
                Assert.Equal(Operations.GetWebSocketMessage, operation);
                return new WebSocketMessageChunk
                {
                    SessionId = 7,
                    MessageId = 3,
                    Opcode = "text",
                    Direction = WebSocketDirections.Received,
                    BytesReturned = bytes.Length,
                    TotalBytes = bytes.Length,
                    EndOfMessage = true,
                    Base64Data = Convert.ToBase64String(bytes)
                };
            }
        };

        var result = await CreateTools(bridge).GetWebSocketMessage(
            7,
            3,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("text", result.Encoding);
        Assert.Equal("hello", result.Data);
    }

    /// <summary>
    /// Verifies valid UTF-8 bytes for a textual media type are returned with text metadata.
    /// </summary>
    [Fact]
    public async Task BodyToolReturnsTextMetadataForTextContent()
    {
        var bridge = BodyBridge("text/plain; charset=utf-8", Encoding.UTF8.GetBytes("hello"));
        var tools = CreateTools(bridge);

        var result = await tools.GetNetworkRequestBody(
            7,
            BodyDirections.Response,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("text", result.Encoding);
        Assert.Equal("hello", result.Data);
        Assert.True(result.Eof);
        Assert.Equal(5, result.TotalBytes);
    }

    /// <summary>
    /// Verifies binary media types preserve body bytes through base64 output.
    /// </summary>
    [Fact]
    public async Task BodyToolReturnsBase64ForBinaryContent()
    {
        var bytes = new byte[] { 0, 1, 2, 255 };
        var bridge = BodyBridge("application/octet-stream", bytes);
        var tools = CreateTools(bridge);

        var result = await tools.GetNetworkRequestBody(
            7,
            BodyDirections.Request,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("base64", result.Encoding);
        Assert.Equal(Convert.ToBase64String(bytes), result.Data);
    }

    /// <summary>
    /// Verifies invalid UTF-8 is never replaced or otherwise lossily decoded.
    /// </summary>
    [Fact]
    public async Task BodyToolDoesNotLossilyDecodeInvalidUtf8()
    {
        var bytes = new byte[] { 0xC3, 0x28 };
        var tools = CreateTools(BodyBridge("text/plain; charset=utf-8", bytes));

        var result = await tools.GetNetworkRequestBody(
            7,
            BodyDirections.Response,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("base64", result.Encoding);
        Assert.Equal(Convert.ToBase64String(bytes), result.Data);
    }

    [Theory]
    [InlineData("application/octet-stream; name=\"export.json\"", "base64")]
    [InlineData("text/plain; xcharset=utf-8; charset=iso-8859-1", "base64")]
    [InlineData("text/plain; charset=utf-8; charset=latin1", "base64")]
    [InlineData("not/a/valid/content-type", "base64")]
    [InlineData("text/plain; charset = \"UTF-8\"", "text")]
    [InlineData("application/problem+json; charset=utf8", "text")]
    [InlineData("application/soap+xml", "text")]
    public async Task BodyToolParsesMediaTypeAndCharsetParametersStrictly(string contentType, string expectedEncoding)
    {
        var bytes = Encoding.UTF8.GetBytes("{\"ok\":true}");
        var tools = CreateTools(BodyBridge(contentType, bytes));

        var result = await tools.GetNetworkRequestBody(
            7,
            BodyDirections.Response,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(expectedEncoding, result.Encoding);
        Assert.Equal(expectedEncoding == "text" ? "{\"ok\":true}" : Convert.ToBase64String(bytes), result.Data);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ProtocolConstants.MaxWaitMilliseconds + 1)]
    public async Task QueuedToolsRejectInvalidWaitTimeoutBeforeCallingBridge(int invalidTimeoutMs)
    {
        var calls = 0;
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) =>
            {
                calls++;
                throw new Xunit.Sdk.XunitException("Bridge must not be called for invalid wait timeout.");
            }
        };
        var tools = CreateTools(bridge);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.ReplayNetworkRequest(
            requestId: 5,
            wait: true,
            timeoutMs: invalidTimeoutMs,
            cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.SendRequest(
            url: "https://example.test/",
            wait: true,
            timeoutMs: invalidTimeoutMs,
            cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task QueuedToolsHandleReversedCompletionOrderAndNormalizedUrlsThroughFullCorrelationPath()
    {
        // Reversed completion order: baseline 100, target 101 (/items/1) is pending while prefix collision 102 (/items/10)
        // completes first. Even if a peer ignores UrlExact on WaitForSession and returns 102, host fallback preserves
        // baseline 100 (MinId = 101) and correlates 101 once it completes.
        var listCalls = 0;
        WaitForSessionRequest? observedWait = null;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.ReplaySession => new QueuedResponse
                {
                    BaselineSessionId = 100,
                    ExpectedMethod = "GET",
                    ExpectedUrl = "https://example.test/items/1",
                    Message = "Queued."
                },
                Operations.WaitForSession => HandleReversedWait(Assert.IsType<WaitForSessionRequest>(request), out observedWait),
                Operations.ListSessions => HandleReversedList(Assert.IsType<ListSessionsRequest>(request), ref listCalls),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };

        var result = await CreateTools(bridge).ReplayNetworkRequest(
            requestId: 5,
            wait: true,
            timeoutMs: 5000,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(observedWait);
        Assert.Equal(100, observedWait!.AfterId);
        Assert.Equal("https://example.test/items/1", observedWait.Filters.UrlExact);
        Assert.Null(observedWait.Filters.UrlContains);
        Assert.False(result.TimedOut);
        Assert.NotNull(result.CapturedRequest);
        Assert.Equal(101, result.CapturedRequest!.RequestId);
        Assert.Equal("https://example.test/items/1", result.CapturedRequest.Url);
        Assert.Equal(2, listCalls);

        // Normalized URL through full SendRequest -> WaitForSession path: HTTPS://EXAMPLE.TEST:443 matches https://example.test/.
        WaitForSessionRequest? normalizedWait = null;
        var normalizedBridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.SendRequest => new QueuedResponse
                {
                    BaselineSessionId = 200,
                    ExpectedMethod = "GET",
                    ExpectedUrl = "HTTPS://EXAMPLE.TEST:443",
                    Message = "Queued."
                },
                Operations.WaitForSession => CaptureNormalizedWait(Assert.IsType<WaitForSessionRequest>(request), out normalizedWait),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };

        var normalizedResult = await CreateTools(normalizedBridge).SendRequest(
            url: "HTTPS://EXAMPLE.TEST:443",
            wait: true,
            timeoutMs: 5000,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotNull(normalizedWait);
        Assert.Equal("https://example.test/", normalizedWait!.Filters.UrlExact);
        Assert.Null(normalizedWait.Filters.UrlContains);
        Assert.False(normalizedResult.TimedOut);
        Assert.Equal(201, normalizedResult.CapturedRequest!.RequestId);
        Assert.Equal("https://example.test/", normalizedResult.CapturedRequest.Url);

        // Direct exact URL helper invariants (authority-only normalization; raw path and query preserved).
        Assert.True(RequestInput.UrlsMatchExact("https://example.test/", "HTTPS://EXAMPLE.TEST:443"));
        Assert.True(RequestInput.UrlsMatchExact("https://example.test/items/%31?q=%41", "HTTPS://EXAMPLE.TEST:443/items/%31?q=%41"));
        Assert.False(RequestInput.UrlsMatchExact("https://example.test/items/10", "https://example.test/items/1"));
        Assert.False(RequestInput.UrlsMatchExact("https://example.test/items/1?extra=1", "https://example.test/items/1"));
        Assert.False(RequestInput.UrlsMatchExact("https://example.test/items/10/../1", "https://example.test/items/1"));
        Assert.False(RequestInput.UrlsMatchExact("https://example.test/items/%31", "https://example.test/items/1"));
        Assert.False(RequestInput.UrlsMatchExact("https://example.test/items/1?q=%41", "https://example.test/items/1?q=A"));
    }

    [Fact]
    public async Task CompatibilityFallbackPaginatesPastFirstPageAndChecksDeadlineBeforeDispatch()
    {
        var seenMinIds = new List<int?>();
        var paginatedBridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.ReplaySession => new QueuedResponse
                {
                    BaselineSessionId = 100,
                    ExpectedMethod = "GET",
                    ExpectedUrl = "https://example.test/items/1",
                    Message = "Queued."
                },
                Operations.WaitForSession => new WaitForSessionResponse
                {
                    Matched = true,
                    LatestSessionId = 101,
                    Session = new SessionSummary { Id = 101, Method = "GET", Url = "https://example.test/items/10", IsComplete = true }
                },
                Operations.ListSessions => HandlePaginatedFallback(Assert.IsType<ListSessionsRequest>(request), seenMinIds),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };

        var found = await CreateTools(paginatedBridge).ReplayNetworkRequest(
            requestId: 5,
            wait: true,
            timeoutMs: 5000,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(found.TimedOut);
        Assert.Equal(1101, found.CapturedRequest!.RequestId);
        Assert.Equal("https://example.test/items/1", found.CapturedRequest.Url);
        Assert.Equal(new int?[] { 101, 1101 }, seenMinIds);

        // When WaitForSession already consumes the deadline and returns a non-match, no fallback ListSessions call is made.
        var listCallsAfterExpiry = 0;
        var expiredBridge = new TestBridgeClient
        {
            Handler = (operation, _) => operation switch
            {
                Operations.ReplaySession => new QueuedResponse
                {
                    BaselineSessionId = 10,
                    ExpectedMethod = "GET",
                    ExpectedUrl = "https://example.test/items/1",
                    Message = "Queued."
                },
                Operations.WaitForSession => SleepAndReturnNonMatch(),
                Operations.ListSessions => IncrementAndFail(ref listCallsAfterExpiry),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };

        var expired = await CreateTools(expiredBridge).ReplayNetworkRequest(
            requestId: 5,
            wait: true,
            timeoutMs: 25,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(expired.TimedOut);
        Assert.Null(expired.CapturedRequest);
        Assert.Equal(0, listCallsAfterExpiry);
    }

    private static ListSessionsResponse HandlePaginatedFallback(ListSessionsRequest request, List<int?> seenMinIds)
    {
        seenMinIds.Add(request.MinId);
        if (request.MinId == 101)
        {
            return new ListSessionsResponse
            {
                TotalMatched = 2,
                Sessions = new List<SessionSummary>
                {
                    new() { Id = 1100, Method = "GET", Url = "https://example.test/items/10", IsComplete = true }
                }
            };
        }

        return new ListSessionsResponse
        {
            TotalMatched = 1,
            Sessions = new List<SessionSummary>
            {
                new() { Id = 1101, Method = "GET", Url = "https://example.test/items/1", IsComplete = true }
            }
        };
    }

    private static WaitForSessionResponse SleepAndReturnNonMatch()
    {
        Thread.Sleep(50);
        return new WaitForSessionResponse
        {
            Matched = true,
            LatestSessionId = 11,
            Session = new SessionSummary { Id = 11, Method = "GET", Url = "https://example.test/items/10", IsComplete = true }
        };
    }

    private static ListSessionsResponse IncrementAndFail(ref int count)
    {
        count++;
        throw new Xunit.Sdk.XunitException("Fallback ListSessions must not be dispatched after the deadline expires.");
    }

    private static WaitForSessionResponse HandleReversedWait(WaitForSessionRequest request, out WaitForSessionRequest observed)
    {
        observed = request;
        return new WaitForSessionResponse
        {
            Matched = true,
            LatestSessionId = 102,
            Session = new SessionSummary { Id = 102, Method = "GET", Url = "https://example.test/items/10", IsComplete = true }
        };
    }

    private static ListSessionsResponse HandleReversedList(ListSessionsRequest request, ref int listCalls)
    {
        Assert.Equal(101, request.MinId);
        Assert.Equal("https://example.test/items/1", request.UrlExact);
        Assert.Null(request.UrlContains);
        listCalls++;
        return new ListSessionsResponse
        {
            TotalMatched = 2,
            Sessions = new List<SessionSummary>
            {
                new() { Id = 101, Method = "GET", Url = "https://example.test/items/1", IsComplete = listCalls >= 2 },
                new() { Id = 102, Method = "GET", Url = "https://example.test/items/10", IsComplete = true }
            }
        };
    }

    private static WaitForSessionResponse CaptureNormalizedWait(WaitForSessionRequest request, out WaitForSessionRequest observed)
    {
        observed = request;
        var captured = "https://example.test/";
        Assert.True(HttpInputValidation.UrlsMatchExact(captured, request.Filters.UrlExact));
        return new WaitForSessionResponse
        {
            Matched = true,
            LatestSessionId = 201,
            Session = new SessionSummary { Id = 201, Method = "GET", Url = captured, IsComplete = true }
        };
    }

    [Fact]
    public async Task McpToolsValidateBoundsAndWebSocketMessageLengthDiagnosticsBeforeBridge()
    {
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new Xunit.Sdk.XunitException("Bridge should not be called.")
        };
        var tools = CreateTools(bridge);
        var breakpoints = new BreakpointTools(bridge);

        var wsLenError = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.GetWebSocketMessage(
            1, 2, length: ProtocolConstants.McpMaxBodyChunkBytes + 1, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Contains(ProtocolConstants.McpMaxBodyChunkBytes.ToString(), wsLenError.Message);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.WaitForNetworkRequest(afterRequestId: -1, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.WaitForNetworkRequest(timeoutMs: 0, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.ListWebSocketMessages(1, offset: -1, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.ListWebSocketMessages(1, limit: 0, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => breakpoints.Arm(BreakpointStages.Request, holdMs: 0, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => breakpoints.Wait(afterSequence: -1, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => breakpoints.Wait(timeoutMs: ProtocolConstants.MaxWaitMilliseconds + 1, cancellationToken: TestContext.Current.CancellationToken));

        await Assert.ThrowsAsync<ArgumentException>(() => tools.ListNetworkRequests(minDurationMs: double.NaN, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => tools.ListNetworkRequests(maxDurationMs: double.PositiveInfinity, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => tools.ListNetworkRequests(minBodyBytes: -1, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => tools.ListNetworkRequests(bodyContains: "needle", bodyDirection: "sideways", cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.ListNetworkRequests(bodyContains: "needle", bodySearchBytes: 0, cancellationToken: TestContext.Current.CancellationToken));

        // Unused bodyDirection/bodySearchBytes are preserved when bodyContains is omitted (matching bridge semantics).
        var permissiveBridge = new TestBridgeClient
        {
            Handler = (_, _) => new ListSessionsResponse()
        };
        var page = await CreateTools(permissiveBridge).ListNetworkRequests(
            bodyContains: null,
            bodyDirection: "unused",
            bodySearchBytes: 0,
            cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(0, page.Returned);
    }

    [Fact]
    public async Task BodyToolEnforcesMcpChunkLimitBeforeCallingBridge()
    {
        var tools = CreateTools(new TestBridgeClient());
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => tools.GetNetworkRequestBody(
            1,
            BodyDirections.Response,
            length: ProtocolConstants.McpMaxBodyChunkBytes + 1,
            cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Verifies continuation bounds advance past the returned edge ID in each ordering direction.
    /// </summary>
    /// <param name="newestFirst">Whether the page is ordered by descending IDs.</param>
    /// <param name="expectedNextMaxRequestId">The expected continuation bound for descending order.</param>
    /// <param name="expectedNextMinRequestId">The expected continuation bound for ascending order.</param>
    [Theory]
    [InlineData(true, 7, null)]
    [InlineData(false, null, 13)]
    public async Task SessionListReturnsStableIdContinuation(
        bool newestFirst,
        int? expectedNextMaxRequestId,
        int? expectedNextMinRequestId)
    {
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) =>
            {
                Assert.Equal(Operations.ListSessions, operation);
                var listRequest = Assert.IsType<ListSessionsRequest>(request);
                Assert.Equal(newestFirst, listRequest.NewestFirst);
                Assert.Equal(2, listRequest.Limit);
                return new ListSessionsResponse
                {
                    TotalMatched = 5,
                    Sessions = new List<SessionSummary>
                    {
                        new() { Id = 12 },
                        new() { Id = 8 }
                    }
                };
            }
        };

        var result = await CreateTools(bridge).ListNetworkRequests(
            pageSize: 2,
            newestFirst: newestFirst,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(5, result.TotalMatched);
        Assert.Equal(2, result.Returned);
        Assert.True(result.HasMore);
        Assert.Equal(expectedNextMaxRequestId, result.NextMaxRequestId);
        Assert.Equal(expectedNextMinRequestId, result.NextMinRequestId);
        Assert.Equal(new[] { 12, 8 }, result.Requests.Select(request => request.RequestId));
    }

    /// <summary>
    /// Verifies invalid page sizes and inverted ID bounds are rejected before bridge access.
    /// </summary>
    /// <param name="limit">The invalid requested page size.</param>
    /// <param name="minId">The optional lower request-ID bound.</param>
    /// <param name="maxId">The optional upper request-ID bound.</param>
    [Theory]
    [InlineData(0, null, null)]
    [InlineData(1001, null, null)]
    [InlineData(100, 20, 10)]
    public async Task SessionListRejectsInvalidPaginationBeforeCallingBridge(int limit, int? minId, int? maxId)
    {
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new Xunit.Sdk.XunitException("Bridge should not be called.")
        };

        await Assert.ThrowsAnyAsync<ArgumentException>(() => CreateTools(bridge).ListNetworkRequests(
            minRequestId: minId,
            maxRequestId: maxId,
            pageSize: limit,
            cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Verifies invalid directions and offsets are rejected before bridge access.
    /// </summary>
    /// <param name="direction">The candidate body direction.</param>
    /// <param name="offset">The candidate body offset.</param>
    [Theory]
    [InlineData("sideways", 0)]
    [InlineData("request", -1)]
    public async Task BodyToolRejectsInvalidRangesBeforeCallingBridge(string direction, long offset)
    {
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new Xunit.Sdk.XunitException("Bridge should not be called.")
        };

        await Assert.ThrowsAnyAsync<ArgumentException>(() => CreateTools(bridge).GetNetworkRequestBody(
            1,
            direction,
            offset,
            cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// Creates a bridge test double that returns one complete body chunk with controlled metadata.
    /// </summary>
    /// <param name="contentType">The captured response media type.</param>
    /// <param name="bytes">The exact body bytes to return.</param>
    private static TestBridgeClient BodyBridge(string contentType, byte[] bytes)
    {
        return new TestBridgeClient
        {
            Handler = (operation, request) =>
            {
                Assert.Equal(Operations.GetSessionBody, operation);
                var bodyRequest = Assert.IsType<GetSessionBodyRequest>(request);
                return new SessionBodyChunk
                {
                    SessionId = bodyRequest.SessionId,
                    Direction = bodyRequest.Direction,
                    Offset = bodyRequest.Offset,
                    BytesReturned = bytes.Length,
                    TotalBytes = bytes.Length,
                    EndOfBody = true,
                    Base64Data = Convert.ToBase64String(bytes),
                    ContentType = contentType
                };
            }
        };
    }

    private static FiddlerTools CreateTools(TestBridgeClient bridge)
    {
        var environment = new FiddlerEnvironment();
        return new FiddlerTools(bridge, new StatusService(bridge, environment));
    }
}
