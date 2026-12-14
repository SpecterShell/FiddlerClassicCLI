// Verifies pure dispatcher validation and evidence projections without constructing a live Fiddler dispatcher.
using System.Reflection;
using System.Security.Cryptography;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed class BridgeDispatcherProjectionTests
{
    [Fact]
    public void HeaderDiffPreservesDuplicateValueOrder()
    {
        var result = DiffHeaders(
            new[] { Header("Set-Cookie", "first=1"), Header("Set-Cookie", "second=2") },
            new[] { Header("Set-Cookie", "second=2"), Header("Set-Cookie", "first=1") });

        var difference = Assert.Single(result.Differences);
        Assert.Equal("response-header", difference.Area);
        Assert.Equal("Set-Cookie", difference.Name);
        Assert.Equal(new[] { "first=1", "second=2" }, difference.LeftValues);
        Assert.Equal(new[] { "second=2", "first=1" }, difference.RightValues);
    }

    [Fact]
    public void HeaderDiffReportsOrderAndNameCasingChanges()
    {
        var result = DiffHeaders(
            new[] { Header("X-First", "1"), Header("X-Second", "2") },
            new[] { Header("x-second", "2"), Header("X-First", "1") });

        var difference = Assert.Single(result.Differences);
        Assert.Equal("ordered-sequence", difference.Name);
        Assert.Equal(new[] { "X-First: 1", "X-Second: 2" }, difference.LeftValues);
        Assert.Equal(new[] { "x-second: 2", "X-First: 1" }, difference.RightValues);
    }

    [Fact]
    public void IdenticalOrderedHeadersHaveNoDifferences()
    {
        var headers = new[] { Header("X-Repeated", "  original  "), Header("X-Repeated", "second") };

        Assert.Empty(DiffHeaders(headers, headers).Differences);
    }

    [Fact]
    public void HeaderDiffPreservesMissingValues()
    {
        var result = DiffHeaders(new[] { Header("X-Removed", "original") }, Array.Empty<HeaderDto>());

        var difference = Assert.Single(result.Differences);
        Assert.Equal(new[] { "original" }, difference.LeftValues);
        Assert.Empty(difference.RightValues);
    }

    [Fact]
    public void BodyHashUsesExactBytesAndTreatsMissingBodyAsEmpty()
    {
        var hash = Helper<Func<SHA256, byte[]?, string>>("ComputeSha256");
        using var sha256 = SHA256.Create();

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", hash(sha256, new byte[] { 97, 98, 99 }));
        Assert.Equal("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", hash(sha256, null));
        Assert.Equal(hash(sha256, Array.Empty<byte>()), hash(sha256, null));
        Assert.NotEqual(hash(sha256, new byte[] { 97, 98, 99 }), hash(sha256, new byte[] { 97, 98, 99, 13, 10 }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{}")]
    [InlineData("{\"Enabled\":\"true\"}")]
    [InlineData("{\"Enabled\":true,\"Enabled\":false}")]
    [InlineData("{\"Enabled\":true,\"Enabled\":true}")]
    [InlineData("{\"Enabled\":true,\"enabled\":false}")]
    [InlineData("{\"Enabled\":true,\"enabled\":true}")]
    [InlineData("{\"\\u0045nabled\":true,\"Enabled\":false}")]
    [InlineData("{not-json")]
    public void ReadSetCapturePayloadRejectsMissingOrMalformedEnabledFlag(string? payloadJson)
    {
        var error = Assert.Throws<BridgeOperationException>(() =>
            BridgeDispatcher.ReadSetCapturePayload(new BridgeRequest
            {
                RequestId = "req-1",
                Operation = Operations.SetCapture,
                PayloadJson = payloadJson ?? string.Empty
            }));
        Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
    }

    [Theory]
    [InlineData("{\"Enabled\":true}", true)]
    [InlineData("{\"enabled\":false}", false)]
    public void ReadSetCapturePayloadParsesExplicitBoolean(string payloadJson, bool expected)
    {
        var result = BridgeDispatcher.ReadSetCapturePayload(new BridgeRequest
        {
            RequestId = "req-1",
            Operation = Operations.SetCapture,
            PayloadJson = payloadJson
        });
        Assert.Equal(expected, result.Enabled);
    }

    [Fact]
    public void ReadPayloadMapsMalformedJsonToSanitizedInvalidRequest()
    {
        const string secretMarker = "SYNTHETIC_PAYLOAD_SECRET_42";
        var error = Assert.Throws<BridgeOperationException>(() =>
            BridgeDispatcher.ReadPayload<ListSessionsRequest>(new BridgeRequest
            {
                RequestId = "req-2",
                Operation = Operations.ListSessions,
                PayloadJson = "{ bad json " + secretMarker
            }));
        Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
        Assert.DoesNotContain(secretMarker, error.Message);
    }

    [Theory]
    [InlineData("{\"Limit\":\"abc\"}")]
    [InlineData("{\"Limit\":9999999999999999}")]
    [InlineData("{\"Limit\":[]}")]
    public void ReadPayloadMapsWrappedDeserializerConversionFailuresToSanitizedInvalidRequest(string payloadJson)
    {
        var error = Assert.Throws<BridgeOperationException>(() =>
            BridgeDispatcher.ReadPayload<ListSessionsRequest>(new BridgeRequest
            {
                RequestId = "req-2b",
                Operation = Operations.ListSessions,
                PayloadJson = payloadJson
            }));
        Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
        Assert.DoesNotContain("Limit", error.Message);
    }

    [Fact]
    public void ReadPayloadRejectsMissingPayloadWhenRequiredAndMapsNestedConversionFailures()
    {
        var emptyError = Assert.Throws<BridgeOperationException>(() =>
            BridgeDispatcher.ReadPayload<ClearSessionsRequest>(
                new BridgeRequest
                {
                    RequestId = "req-2c",
                    Operation = Operations.ClearSessions,
                    PayloadJson = "   "
                },
                requirePayload: true));
        Assert.Equal(ErrorCodes.InvalidRequest, emptyError.Code);

        var nestedError = Assert.Throws<BridgeOperationException>(() =>
            BridgeDispatcher.ReadArmBreakpointPayload(new BridgeRequest
            {
                RequestId = "req-2d",
                Operation = Operations.ArmBreakpoint,
                PayloadJson = "{\"Stage\":\"request\",\"Filter\":{\"StatusCode\":\"bad\"}}"
            }));
        Assert.Equal(ErrorCodes.InvalidRequest, nestedError.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{}")]
    [InlineData("{\"OneShot\":true}")]
    [InlineData("{\"Stage\":null}")]
    [InlineData("{\"Stage\":\"\"}")]
    [InlineData("{\"Stage\":123}")]
    [InlineData("{\"Stage\":\"request\",\"Stage\":\"response\"}")]
    [InlineData("{\"Stage\":\"request\",\"Stage\":\"request\"}")]
    [InlineData("{\"Stage\":\"request\",\"stage\":\"response\"}")]
    [InlineData("{\"Stage\":\"request\",\"stage\":\"request\"}")]
    [InlineData("{\"\\u0053tage\":\"request\",\"Stage\":\"response\"}")]
    [InlineData("{\"Stage\":\"request\",\"Filter\":{\"Host\":\"a\",\"Host\":\"b\"}}")]
    public void ReadArmBreakpointPayloadRejectsMissingOrAmbiguousStage(string? payloadJson)
    {
        var error = Assert.Throws<BridgeOperationException>(() =>
            BridgeDispatcher.ReadArmBreakpointPayload(new BridgeRequest
            {
                RequestId = "req-2e",
                Operation = Operations.ArmBreakpoint,
                PayloadJson = payloadJson ?? string.Empty
            }));
        Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
    }

    [Fact]
    public void ReadArmBreakpointPayloadAcceptsExplicitStageWithOrWithoutFilter()
    {
        var unfiltered = BridgeDispatcher.ReadArmBreakpointPayload(new BridgeRequest
        {
            RequestId = "req-2f",
            Operation = Operations.ArmBreakpoint,
            PayloadJson = "{\"Stage\":\"request\"}"
        });
        Assert.Equal(BreakpointStages.Request, unfiltered.Stage);
        Assert.Null(unfiltered.Filter.Host);
        Assert.Null(unfiltered.Filter.UrlContains);

        var filtered = BridgeDispatcher.ReadArmBreakpointPayload(new BridgeRequest
        {
            RequestId = "req-2g",
            Operation = Operations.ArmBreakpoint,
            PayloadJson = "{\"stage\":\"response\",\"OneShot\":false,\"Filter\":{\"UrlContains\":\"a\\\"b,}\"}}"
        });
        Assert.Equal(BreakpointStages.Response, filtered.Stage);
        Assert.False(filtered.OneShot);
        Assert.Equal("a\"b,}", filtered.Filter.UrlContains);
    }

    [Fact]
    public void ComputeRemovedSessionIdsReportsOnlyIdsConfirmedAbsent()
    {
        var removed = BridgeDispatcher.ComputeRemovedSessionIds(
            selectedIds: new[] { 10, 5, 20 },
            remainingIds: new[] { 10, 99 });
        Assert.Equal(new[] { 5, 20 }, removed);
    }

    [Fact]
    public async Task PageWebSocketMessagesSlicesExactRangeUnderConcurrentLockedAppends()
    {
        var messages = new List<int> { 101, 102, 103, 104, 105 };
        using var writerStarted = new ManualResetEventSlim(false);
        using var stop = new CancellationTokenSource();
        var writer = Task.Run(() =>
        {
            writerStarted.Set();
            var next = 106;
            while (!stop.IsCancellationRequested && next < 100_000)
            {
                lock (messages)
                {
                    messages.Add(next++);
                }
            }
        }, TestContext.Current.CancellationToken);

        try
        {
            Assert.True(writerStarted.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            for (var iteration = 0; iteration < 50; iteration++)
            {
                var page = BridgeDispatcher.PageWebSocketMessages(
                    messages,
                    sessionId: 7,
                    offset: 1,
                    limit: 3,
                    id => new WebSocketMessageSummary { MessageId = id });
                Assert.Equal(7, page.SessionId);
                Assert.True(page.TotalMessages >= 5);
                Assert.Equal(new[] { 102, 103, 104 }, page.Messages.Select(item => item.MessageId).ToArray());
            }
        }
        finally
        {
            stop.Cancel();
            await writer;
        }
    }

    [Fact]
    public void AutoResponderRollbackCleanupFailureDoesNotThrowOrLeakPath()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), "fiddler-rollback-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);
        var lockedPath = Path.Combine(tempDirectory, "secret-rollback.farx");
        var logs = new List<string>();
        try
        {
            using (var stream = new FileStream(lockedPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                AutoResponderController.TryDeleteRollbackSnapshot(lockedPath, logs.Add);
                // Even a throwing logger callback must not escape cleanup inside a finally block.
                AutoResponderController.TryDeleteRollbackSnapshot(lockedPath, _ => throw new InvalidOperationException("logger failed"));
            }

            var message = Assert.Single(logs);
            Assert.DoesNotContain("secret-rollback.farx", message);
            Assert.True(File.Exists(lockedPath));
        }
        finally
        {
            if (File.Exists(lockedPath)) File.Delete(lockedPath);
            if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [Fact]
    public void WaitCandidateSelectionHandlesEmptyCursorAboveMaxOverflowAndOutOfOrderIds()
    {
        var emptyLatest = BridgeDispatcher.SelectWaitCandidates(
            Array.Empty<WaitStub>(), static item => item.Id, static item => item.Done, afterId: 100, out var emptyEligible);
        Assert.Equal(100, emptyLatest);
        Assert.Empty(emptyEligible);

        // Nonempty snapshot reports actual highest ID even when cursor is above all visible IDs.
        var belowCursorLatest = BridgeDispatcher.SelectWaitCandidates(
            new[] { new WaitStub(5, true), new WaitStub(2, true) },
            static item => item.Id, static item => item.Done, afterId: 100, out var belowCursorEligible);
        Assert.Equal(5, belowCursorLatest);
        Assert.Empty(belowCursorEligible);

        // int.MaxValue cursor must never overflow and admit old sessions.
        var maxLatest = BridgeDispatcher.SelectWaitCandidates(
            new[] { new WaitStub(1, true), new WaitStub(50, true), new WaitStub(int.MaxValue, true) },
            static item => item.Id, static item => item.Done, afterId: int.MaxValue, out var maxEligible);
        Assert.Equal(int.MaxValue, maxLatest);
        Assert.Empty(maxEligible);

        // Out-of-order IDs report actual maximum ID and return completed items strictly greater than afterId.
        var outOfOrderLatest = BridgeDispatcher.SelectWaitCandidates(
            new[] { new WaitStub(30, true), new WaitStub(12, false), new WaitStub(25, true), new WaitStub(15, true) },
            static item => item.Id, static item => item.Done, afterId: 10, out var outOfOrderEligible);
        Assert.Equal(30, outOfOrderLatest);
        Assert.Equal(15, outOfOrderEligible.Min(item => item.Id));
        Assert.Equal(new[] { 15, 25, 30 }, outOfOrderEligible.Select(item => item.Id).OrderBy(id => id).ToArray());
    }

    [Fact]
    public void ExactUrlCorrelationMatchesNormalizedUrlsAndRejectsPrefixCollisionsOnNet48()
    {
        Assert.Equal("https://example.test/", HttpInputValidation.NormalizeHttpUrl("HTTPS://EXAMPLE.TEST:443"));
        Assert.Equal("https://example.test/items/%31?q=%41", HttpInputValidation.NormalizeHttpUrl("HTTPS://EXAMPLE.TEST:443/items/%31?q=%41"));
        Assert.True(HttpInputValidation.UrlsMatchExact("https://example.test/", "HTTPS://EXAMPLE.TEST:443"));
        Assert.True(HttpInputValidation.UrlsMatchExact("https://example.test/items/%31?q=%41", "HTTPS://EXAMPLE.TEST:443/items/%31?q=%41"));
        Assert.False(HttpInputValidation.UrlsMatchExact("https://example.test/items/10", "https://example.test/items/1"));
        Assert.False(HttpInputValidation.UrlsMatchExact("https://example.test/items/1?q=1", "https://example.test/items/1"));
        // Distinct dot-segment and percent-encoded paths/queries must never collapse into a false match.
        Assert.False(HttpInputValidation.UrlsMatchExact("https://example.test/items/10/../1", "https://example.test/items/1"));
        Assert.False(HttpInputValidation.UrlsMatchExact("https://example.test/items/%31", "https://example.test/items/1"));
        Assert.False(HttpInputValidation.UrlsMatchExact("https://example.test/items/1?q=%41", "https://example.test/items/1?q=A"));

        // Reversed completion order: 101 (/items/1) pending while 102 (/items/10) is done -> no exact match yet.
        var firstPass = new[]
        {
            new WaitUrlStub(101, done: false, url: "https://example.test/items/1"),
            new WaitUrlStub(102, done: true, url: "https://example.test/items/10")
        };
        BridgeDispatcher.SelectWaitCandidates(firstPass, static s => s.Id, static s => s.Done, afterId: 100, out var firstEligible);
        Assert.DoesNotContain(firstEligible, s => HttpInputValidation.UrlsMatchExact(s.Url, "https://example.test/items/1"));

        // Once 101 completes, the same baseline afterId=100 selects 101 cleanly.
        var secondPass = new[]
        {
            new WaitUrlStub(101, done: true, url: "https://example.test/items/1"),
            new WaitUrlStub(102, done: true, url: "https://example.test/items/10")
        };
        BridgeDispatcher.SelectWaitCandidates(secondPass, static s => s.Id, static s => s.Done, afterId: 100, out var secondEligible);
        var match = Assert.Single(secondEligible, s => HttpInputValidation.UrlsMatchExact(s.Url, "https://example.test/items/1"));
        Assert.Equal(101, match.Id);
    }

    private sealed class WaitUrlStub
    {
        public WaitUrlStub(int id, bool done, string url)
        {
            Id = id;
            Done = done;
            Url = url;
        }

        public int Id { get; }
        public bool Done { get; }
        public string Url { get; }
    }

    private sealed class WaitStub
    {
        public WaitStub(int id, bool done)
        {
            Id = id;
            Done = done;
        }

        public int Id { get; }
        public bool Done { get; }
    }

    [Theory]
    [MemberData(nameof(InvalidFilters))]
    public void FilterValidationRejectsInvalidBoundsBeforeNativeAccess(ListSessionsRequest request)
    {
        var validate = Helper<Action<ListSessionsRequest>>("ValidateFilters");

        var error = Assert.Throws<BridgeOperationException>(() => validate(request));

        Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
    }

    [Fact]
    public void FilterValidationAcceptsInclusiveBoundsAndMaximumBodySearch()
    {
        var validate = Helper<Action<ListSessionsRequest>>("ValidateFilters");

        validate(new ListSessionsRequest
        {
            Limit = ProtocolConstants.MaxSessionLimit,
            MinId = 1,
            MaxId = 1,
            MinDurationMilliseconds = 0,
            MaxDurationMilliseconds = 0,
            MinBodyBytes = 0,
            MaxBodyBytes = 0,
            BodyContains = "synthetic",
            BodyDirection = "RESPONSE",
            BodySearchBytes = ProtocolConstants.MaxBodySearchBytes
        });
    }

    [Fact]
    public void StrictJsonValidatorRejectsDuplicatesAmbiguousConfirmationsSurrogatesAndNonRfcTokens()
    {
        // Valid nested objects, sibling keys, paired surrogates, and strict primitives pass.
        BridgeDispatcher.ValidateStrictJsonObject<object>(
            "{\"items\":[{\"id\":1,\"emoji\":\"\\uD83D\\uDE00\"},{\"id\":2,\"raw\":\"\uD83D\uDE00\"}],\"nested\":{\"a\":true,\"b\":false,\"c\":null,\"n\":-0.25e+2}}");

        // Escaped equivalent keys (\u0061 == a) and case-insensitive duplicates fail.
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":1,\"\\u0061\":2}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"nested\":{\"Key\":1,\"key\":2}}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"arr\":[{\"x\":1,\"X\":2}]}"));

        // Malformed RFC 8259 syntax that JavaScriptSerializer otherwise tolerates fails.
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":1} trailing"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{a:1}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":'single'}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":01}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":NaN}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":Infinity}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":TRUE}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":1.}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":1e}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":1,}"));

        // Unpaired UTF-16 surrogates fail.
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":\"\\uD800\"}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":\"\\uDC00\"}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":\"\\uD800a\"}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<object>("{\"a\":\"\\uDC00\\uD800\"}"));

        // Container nesting depth must match JavaScriptSerializer(RecursionLimit = 64) through ReadPayload<T>:
        // root object + 62 nested arrays containing a scalar passes; 63 and 64 nested arrays fail.
        var okDeep = new string('[', 62) + "1" + new string(']', 62);
        var tooDeep63 = new string('[', 63) + "1" + new string(']', 63);
        var tooDeep64 = new string('[', 64) + "1" + new string(']', 64);
        Assert.NotNull(BridgeDispatcher.ReadPayload<ListSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"extra\":" + okDeep + "}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<ListSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"extra\":" + tooDeep63 + "}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<ListSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"extra\":" + tooDeep64 + "}" }, requirePayload: true));

        // Destructive mutation confirmation must be an unambiguous JSON boolean, never stringified or duplicated.
        var validClear = BridgeDispatcher.ReadPayload<ClearSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"Confirm\":true}" }, requirePayload: true);
        Assert.True(validClear.Confirm);
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<ClearSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"Confirm\":\"true\"}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<ClearSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"Confirm\":false,\"confirm\":true}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<ClearSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"Confirm\":false,\"Confirm\":true}" }, requirePayload: true));

        // Actual ReadPayload<T> deserialization must reject integer hex-strings, float/exponent session IDs,
        // nested header primitive coercion, stringified doubles, and Microsoft Ajax escaped date literals.
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<RemoveSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"SessionIds\":[\"0x10\"],\"Confirm\":true}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<GetSessionDetailsRequest>(
            new BridgeRequest { PayloadJson = "{\"SessionId\":1.00000000000000001e0}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<SendRequestRequest>(
            new BridgeRequest { PayloadJson = "{\"Method\":\"GET\",\"Url\":\"https://example.test/\",\"Headers\":[{\"Name\":12,\"Value\":true}]}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<ListSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"MinDurationMilliseconds\":\"123\"}" }, requirePayload: true));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ReadPayload<SendRequestRequest>(
            new BridgeRequest { PayloadJson = "{\"Method\":\"\\/Date(0)\\/\",\"Url\":\"https://example.test/\"}" }, requirePayload: true));

        // Valid integer arrays, doubles, and nested headers succeed through ReadPayload<T>.
        var validRemove = BridgeDispatcher.ReadPayload<RemoveSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"SessionIds\":[1,2],\"Confirm\":true}" }, requirePayload: true);
        Assert.Equal(new[] { 1, 2 }, validRemove.SessionIds);
        var validList = BridgeDispatcher.ReadPayload<ListSessionsRequest>(
            new BridgeRequest { PayloadJson = "{\"MinDurationMilliseconds\":12.5}" }, requirePayload: true);
        Assert.Equal(12.5, validList.MinDurationMilliseconds);

        // Envelope duplicate keys and stringified numeric protocol version fail.
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<BridgeRequest>(
            "{\"protocolVersion\":3,\"ProtocolVersion\":99,\"requestId\":\"1\",\"operation\":\"get_status\"}"));
        Assert.Throws<BridgeOperationException>(() => BridgeDispatcher.ValidateStrictJsonObject<BridgeRequest>(
            "{\"protocolVersion\":\"3\",\"requestId\":\"1\",\"operation\":\"get_status\"}"));
    }

    public static IEnumerable<object[]> InvalidFilters()
    {
        yield return new object[] { new ListSessionsRequest { Limit = 0 } };
        yield return new object[] { new ListSessionsRequest { Limit = ProtocolConstants.MaxSessionLimit + 1 } };
        yield return new object[] { new ListSessionsRequest { MinId = -1 } };
        yield return new object[] { new ListSessionsRequest { MinId = 2, MaxId = 1 } };
        yield return new object[] { new ListSessionsRequest { MinDurationMilliseconds = -1 } };
        yield return new object[] { new ListSessionsRequest { MinDurationMilliseconds = 2, MaxDurationMilliseconds = 1 } };
        yield return new object[] { new ListSessionsRequest { MinBodyBytes = -1 } };
        yield return new object[] { new ListSessionsRequest { MinBodyBytes = 2, MaxBodyBytes = 1 } };
        yield return new object[] { new ListSessionsRequest { BodyContains = "synthetic", BodySearchBytes = 0 } };
        yield return new object[] { new ListSessionsRequest { BodyContains = "synthetic", BodySearchBytes = ProtocolConstants.MaxBodySearchBytes + 1 } };
        yield return new object[] { new ListSessionsRequest { BodyContains = "synthetic", BodyDirection = "invalid" } };
    }

    private static SessionDiffResponse DiffHeaders(HeaderDto[] left, HeaderDto[] right)
    {
        var result = new SessionDiffResponse();
        Helper<Action<SessionDiffResponse, string, IEnumerable<HeaderDto>, IEnumerable<HeaderDto>>>("AddHeaderDifferences")(
            result, "response-header", left, right);
        return result;
    }

    private static HeaderDto Header(string name, string value)
    {
        return new HeaderDto { Name = name, Value = value };
    }

    // Bind only pure helpers. Constructing the dispatcher would subscribe to Fiddler events.
    private static T Helper<T>(string name) where T : Delegate
    {
        var method = typeof(BridgeDispatcher).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);
        return (T)method.CreateDelegate(typeof(T));
    }
}
