// Verifies CLI overwrite consent, local error mapping, camelCase watch JSONL, config errors, and cancellation contracts.
using System.Globalization;
using System.Text.Json;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Cli;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class CliMcpHardeningTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "FiddlerClassicCLITests", Guid.NewGuid().ToString("N"));
    private readonly string _originalLocale = ResourceText.Locale;
    private readonly CultureInfo _originalUiCulture = CultureInfo.CurrentUICulture;

    public CliMcpHardeningTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void SaveArchiveAndAutoResponderNeverManufactureConfirmOverwriteFromFileAbsence()
    {
        SaveSessionsRequest? capturedSaz = null;
        SaveAutoResponderRulesRequest? capturedFarx = null;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.SaveSessions => Record(ref capturedSaz, Assert.IsType<SaveSessionsRequest>(request),
                    new ArchiveResponse { Path = ((SaveSessionsRequest)request).Path, SessionCount = 1 }),
                Operations.SaveAutoResponderRules => Record(ref capturedFarx, Assert.IsType<SaveAutoResponderRulesRequest>(request),
                    new AutoResponderRulesFileResponse { Path = ((SaveAutoResponderRulesRequest)request).Path, RuleCount = 1 }),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };

        var missingSaz = Path.Combine(_directory, "absent.saz");
        var missingFarx = Path.Combine(_directory, "absent.farx");
        var existingSaz = Path.Combine(_directory, "existing.saz");
        var existingFarx = Path.Combine(_directory, "existing.farx");
        File.WriteAllText(existingSaz, "saz");
        File.WriteAllText(existingFarx, "farx");

        // Absent file + --overwrite WITHOUT --yes must send ConfirmOverwrite = false.
        Assert.Equal(ExitCodes.Success, Invoke(bridge, "sessions", "save", missingSaz, "--overwrite", "--json").Code);
        Assert.True(capturedSaz!.Overwrite);
        Assert.False(capturedSaz.ConfirmOverwrite);

        Assert.Equal(ExitCodes.Success, Invoke(bridge, "autoresponder", "rules", "save", missingFarx, "--overwrite", "--json").Code);
        Assert.True(capturedFarx!.Overwrite);
        Assert.False(capturedFarx.ConfirmOverwrite);

        // Absent file + --overwrite --yes sends ConfirmOverwrite = true.
        Assert.Equal(ExitCodes.Success, Invoke(bridge, "sessions", "save", missingSaz, "--overwrite", "--yes", "--json").Code);
        Assert.True(capturedSaz.Overwrite);
        Assert.True(capturedSaz.ConfirmOverwrite);

        Assert.Equal(ExitCodes.Success, Invoke(bridge, "autoresponder", "rules", "save", missingFarx, "--overwrite", "--yes", "--json").Code);
        Assert.True(capturedFarx.Overwrite);
        Assert.True(capturedFarx.ConfirmOverwrite);

        // Existing file + --yes WITHOUT --overwrite still sends Overwrite = false (bridge enforces Conflict).
        Assert.Equal(ExitCodes.Success, Invoke(bridge, "sessions", "save", existingSaz, "--yes", "--json").Code);
        Assert.False(capturedSaz.Overwrite);

        Assert.Equal(ExitCodes.Success, Invoke(bridge, "autoresponder", "rules", "save", existingFarx, "--yes", "--json").Code);
        Assert.False(capturedFarx.Overwrite);
    }

    [Fact]
    public void ExportCommandRejectsExistingFileWithConflictWithoutOverwriteAndConfirmationRequiredWithoutYes()
    {
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new Xunit.Sdk.XunitException("Bridge must not be called when export overwrite is rejected.")
        };
        var existing = Path.Combine(_directory, "existing.sh");
        File.WriteAllText(existing, "original");

        // Even with --yes, missing --overwrite must fail with Conflict (exit 5) and preserve the file.
        var conflict = Invoke(bridge, "sessions", "export", "7", "--format", "curl", "--output", existing, "--yes", "--json");
        Assert.Equal(ExitCodes.Rejected, conflict.Code);
        Assert.Equal(ErrorCodes.Conflict, ReadErrorCode(conflict.Error));
        Assert.Equal("original", File.ReadAllText(existing));

        // With --overwrite but without --yes (non-interactive stdin), must fail with ConfirmationRequired (exit 5).
        var confirm = Invoke(bridge, "sessions", "export", "7", "--format", "curl", "--output", existing, "--overwrite", "--json");
        Assert.Equal(ExitCodes.Rejected, confirm.Code);
        Assert.Equal(ErrorCodes.ConfirmationRequired, ReadErrorCode(confirm.Error));
        Assert.Equal("original", File.ReadAllText(existing));
    }

    [Theory]
    [InlineData("en-US", "--jsonl")]
    [InlineData("zh-CN", "--jsonl")]
    [InlineData("en-US", "--json")]
    [InlineData("zh-CN", "--json")]
    public void WatchEmitsCompactCamelCaseJsonLinesUnderBothLocalesAndSwitches(string locale, string switchFlag)
    {
        var waitCalls = 0;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, _) =>
            {
                Assert.Equal(Operations.WaitForSession, operation);
                waitCalls++;
                return waitCalls switch
                {
                    1 => new WaitForSessionResponse
                    {
                        Matched = true,
                        LatestSessionId = 11,
                        Session = new SessionSummary { Id = 11, Method = "GET", StatusCode = 200, Url = "https://example.test/one" }
                    },
                    2 => new WaitForSessionResponse
                    {
                        Matched = true,
                        LatestSessionId = 12,
                        Session = new SessionSummary { Id = 12, Method = "POST", StatusCode = 201, Url = "https://example.test/two" }
                    },
                    _ => new WaitForSessionResponse { Matched = false, LatestSessionId = 12 }
                };
            }
        };

        var result = Invoke(bridge, "--locale", locale, "sessions", "watch", "--after-id", "10", "--count", "2", switchFlag);
        Assert.Equal(ExitCodes.Success, result.Code);
        var lines = result.Output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);

        using var first = JsonDocument.Parse(lines[0]);
        Assert.Equal(11, first.RootElement.GetProperty("id").GetInt32());
        Assert.Equal("GET", first.RootElement.GetProperty("method").GetString());
        Assert.Equal(200, first.RootElement.GetProperty("statusCode").GetInt32());
        Assert.Equal("https://example.test/one", first.RootElement.GetProperty("url").GetString());
        Assert.False(first.RootElement.TryGetProperty("Id", out _));
        Assert.False(first.RootElement.TryGetProperty("StatusCode", out _));
    }

    [Fact]
    public void WatchNegativeCountAndNonFiniteDurationsFailAtParseTime()
    {
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new Xunit.Sdk.XunitException("Parser errors must not invoke the bridge.")
        };

        var negativeCount = Invoke(bridge, "sessions", "watch", "--count", "-1", "--json");
        Assert.Equal(ExitCodes.Usage, negativeCount.Code);
        Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(negativeCount.Error));
        Assert.Empty(negativeCount.Output);

        var nanDuration = Invoke(bridge, "sessions", "list", "--min-duration-ms", "NaN", "--json");
        Assert.Equal(ExitCodes.Usage, nanDuration.Code);
        Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(nanDuration.Error));
        Assert.Empty(nanDuration.Output);

        var infDuration = Invoke(bridge, "sessions", "list", "--max-duration-ms", "Infinity", "--json");
        Assert.Equal(ExitCodes.Usage, infDuration.Code);
        Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(infDuration.Error));
    }

    [Fact]
    public void LocalInputErrorsMapToDocumentedCodesWhilePeerChunkCorruptionRemainsInternalError()
    {
        var missingFile = Path.Combine(_directory, "does-not-exist.bin");
        var unusedBridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new Xunit.Sdk.XunitException("Local validation must fail before bridge dispatch.")
        };

        // Missing --body-file maps to not_found (exit 5).
        var missingSend = Invoke(unusedBridge, "request", "send", "https://example.test/", "--body-file", missingFile, "--json");
        Assert.Equal(ExitCodes.Rejected, missingSend.Code);
        Assert.Equal(ErrorCodes.NotFound, ReadErrorCode(missingSend.Error));

        // Combined --body and --body-file maps to invalid_request (exit 2).
        var combinedSend = Invoke(unusedBridge, "request", "send", "https://example.test/", "--body", "hi", "--body-file", missingFile, "--json");
        Assert.Equal(ExitCodes.Usage, combinedSend.Code);
        Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(combinedSend.Error));

        // Breakpoint update with missing --body-file maps to not_found (exit 5), oversized --body maps to invalid_request (exit 2).
        var missingBpFile = Invoke(unusedBridge, "breakpoints", "update", "bp-1", "--body-file", missingFile, "--json");
        Assert.Equal(ExitCodes.Rejected, missingBpFile.Code);
        Assert.Equal(ErrorCodes.NotFound, ReadErrorCode(missingBpFile.Error));

        var oversizeBpBody = Invoke(unusedBridge, "breakpoints", "update", "bp-1", "--body", new string('x', ProtocolConstants.MaxComposeBodyBytes + 1), "--json");
        Assert.Equal(ExitCodes.Usage, oversizeBpBody.Code);
        Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(oversizeBpBody.Error));

        // Binary body in cURL export maps to invalid_request (exit 2).
        var binaryBridge = new TestBridgeClient
        {
            Handler = (operation, _) => operation switch
            {
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = new SessionSummary { Id = 7, Method = "POST", Url = "https://example.test/", PathAndQuery = "/", RequestBodyBytes = 3 },
                    RequestHeaders = new List<HeaderDto>()
                },
                Operations.GetSessionBody => new SessionBodyChunk
                {
                    SessionId = 7,
                    Direction = BodyDirections.Request,
                    Offset = 0,
                    BytesReturned = 3,
                    TotalBytes = 3,
                    EndOfBody = true,
                    Base64Data = Convert.ToBase64String(new byte[] { 0, 1, 255 })
                },
                _ => throw new InvalidOperationException()
            }
        };
        var curlPath = Path.Combine(_directory, "bin.sh");
        var curlBinary = Invoke(binaryBridge, "sessions", "export", "7", "--format", "curl", "--output", curlPath, "--json");
        Assert.Equal(ExitCodes.Usage, curlBinary.Code);
        Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(curlBinary.Error));

        // Corrupt bridge chunk metadata (peer failure) MUST remain internal_error (exit 1), NOT invalid_request.
        var corruptPeerBridge = new TestBridgeClient
        {
            Handler = (operation, _) => operation switch
            {
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = new SessionSummary { Id = 7, Method = "POST", Url = "https://example.test/", PathAndQuery = "/", RequestBodyBytes = 3 },
                    RequestHeaders = new List<HeaderDto>()
                },
                Operations.GetSessionBody => new SessionBodyChunk
                {
                    SessionId = 999,
                    Direction = BodyDirections.Request,
                    Offset = 0,
                    BytesReturned = 3,
                    TotalBytes = 3,
                    EndOfBody = true,
                    Base64Data = Convert.ToBase64String(new byte[] { 65, 66, 67 })
                },
                _ => throw new InvalidOperationException()
            }
        };
        var rawPath = Path.Combine(_directory, "corrupt.http");
        var peerFailure = Invoke(corruptPeerBridge, "sessions", "export", "7", "--format", "raw-http", "--output", rawPath, "--json");
        Assert.Equal(ExitCodes.Failure, peerFailure.Code);
        Assert.Equal("internal_error", ReadErrorCode(peerFailure.Error));
    }

    [Fact]
    public void ConfigTokenCommandsReportStructuredErrorOnCorruptConfig()
    {
        File.WriteAllText(Path.Combine(_directory, "config.json"), "{ not valid json");
        var bridge = new TestBridgeClient();

        var show = Invoke(bridge, "config", "token", "show", "--json");
        Assert.Equal(ExitCodes.Failure, show.Code);
        Assert.Equal("internal_error", ReadErrorCode(show.Error));
        Assert.Empty(show.Output);

        var rotate = Invoke(bridge, "config", "token", "rotate", "--json");
        Assert.Equal(ExitCodes.Failure, rotate.Code);
        Assert.Equal("internal_error", ReadErrorCode(rotate.Error));
        Assert.Empty(rotate.Output);

        var mcpHttp = Invoke(bridge, "mcp", "http", "--json");
        Assert.Equal(ExitCodes.Failure, mcpHttp.Code);
        Assert.Equal("internal_error", ReadErrorCode(mcpHttp.Error));
        Assert.Empty(mcpHttp.Output);
    }

    [Theory]
    [InlineData("en-US", true)]
    [InlineData("en-US", false)]
    [InlineData("zh-CN", true)]
    [InlineData("zh-CN", false)]
    public void MalformedHeadersNeverLeakCredentialMaterialInCliOrJsonStderr(string locale, bool json)
    {
        const string secret = "SYNTHETIC_HEADER_SECRET_77";
        var bridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new Xunit.Sdk.XunitException("Malformed headers must be rejected before bridge dispatch.")
        };

        var missingColon = $"Authorization Bearer {secret}";
        var invalidName = $"Bad Name {secret}: value";

        string[] sendMissingArgs = json
            ? ["--locale", locale, "request", "send", "https://example.test/", "-H", "X-Ok: 1", "-H", missingColon, "--json"]
            : ["--locale", locale, "request", "send", "https://example.test/", "-H", "X-Ok: 1", "-H", missingColon];
        var sendMissing = Invoke(bridge, sendMissingArgs);
        Assert.Equal(ExitCodes.Usage, sendMissing.Code);
        Assert.DoesNotContain(secret, sendMissing.Error, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, sendMissing.Output, StringComparison.Ordinal);
        Assert.Contains("2", sendMissing.Error, StringComparison.Ordinal);
        if (json) Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(sendMissing.Error));

        string[] sendInvalidNameArgs = json
            ? ["--locale", locale, "request", "send", "https://example.test/", "-H", invalidName, "--json"]
            : ["--locale", locale, "request", "send", "https://example.test/", "-H", invalidName];
        var sendInvalidName = Invoke(bridge, sendInvalidNameArgs);
        Assert.Equal(ExitCodes.Usage, sendInvalidName.Code);
        Assert.DoesNotContain(secret, sendInvalidName.Error, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, sendInvalidName.Output, StringComparison.Ordinal);
        Assert.Contains("1", sendInvalidName.Error, StringComparison.Ordinal);
        if (json) Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(sendInvalidName.Error));

        string[] bpMissingArgs = json
            ? ["--locale", locale, "breakpoints", "update", "bp-1", "-H", missingColon, "--json"]
            : ["--locale", locale, "breakpoints", "update", "bp-1", "-H", missingColon];
        var bpMissing = Invoke(bridge, bpMissingArgs);
        Assert.Equal(ExitCodes.Usage, bpMissing.Code);
        Assert.DoesNotContain(secret, bpMissing.Error, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, bpMissing.Output, StringComparison.Ordinal);
        if (json) Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(bpMissing.Error));

        string[] bpInvalidNameArgs = json
            ? ["--locale", locale, "breakpoints", "update", "bp-1", "-H", invalidName, "--json"]
            : ["--locale", locale, "breakpoints", "update", "bp-1", "-H", invalidName];
        var bpInvalidName = Invoke(bridge, bpInvalidNameArgs);
        Assert.Equal(ExitCodes.Usage, bpInvalidName.Code);
        Assert.DoesNotContain(secret, bpInvalidName.Error, StringComparison.Ordinal);
        Assert.DoesNotContain(secret, bpInvalidName.Output, StringComparison.Ordinal);
        if (json) Assert.Equal(ErrorCodes.InvalidRequest, ReadErrorCode(bpInvalidName.Error));
    }

    [Fact]
    public void QueuedRequestCorrelationHandlesReversedCompletionOrderAndNormalizedUrlsInCli()
    {
        var listCalls = 0;
        WaitForSessionRequest? observedWait = null;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.SendRequest => new QueuedResponse
                {
                    BaselineSessionId = 49,
                    ExpectedMethod = "GET",
                    ExpectedUrl = "HTTPS://EXAMPLE.TEST:443/items/1",
                    Message = "Queued."
                },
                Operations.WaitForSession => HandleReversedCliWait(Assert.IsType<WaitForSessionRequest>(request), out observedWait),
                Operations.ListSessions => HandleReversedCliList(Assert.IsType<ListSessionsRequest>(request), ref listCalls),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };

        var result = Invoke(bridge, "request", "send", "HTTPS://EXAMPLE.TEST:443/items/1", "--wait", "--timeout", "5", "--json");
        Assert.Equal(ExitCodes.Success, result.Code);
        Assert.NotNull(observedWait);
        Assert.Equal(49, observedWait!.AfterId);
        Assert.Equal("https://example.test/items/1", observedWait.Filters.UrlExact);
        Assert.Null(observedWait.Filters.UrlContains);
        Assert.Equal(2, listCalls);

        using var doc = JsonDocument.Parse(result.Output);
        Assert.False(doc.RootElement.GetProperty("timedOut").GetBoolean());
        Assert.Equal(50, doc.RootElement.GetProperty("capturedSession").GetProperty("id").GetInt32());
        Assert.Equal("https://example.test/items/1", doc.RootElement.GetProperty("capturedSession").GetProperty("url").GetString());
    }

    private static WaitForSessionResponse HandleReversedCliWait(WaitForSessionRequest request, out WaitForSessionRequest observed)
    {
        observed = request;
        // Simulate a higher-ID prefix collision completing before lower-ID target 50.
        return new WaitForSessionResponse
        {
            Matched = true,
            LatestSessionId = 51,
            Session = new SessionSummary { Id = 51, Method = "GET", Url = "https://example.test/items/10", IsComplete = true, StatusCode = 200 }
        };
    }

    private static ListSessionsResponse HandleReversedCliList(ListSessionsRequest request, ref int listCalls)
    {
        Assert.Equal(50, request.MinId);
        Assert.Equal("https://example.test/items/1", request.UrlExact);
        Assert.Null(request.UrlContains);
        listCalls++;
        return new ListSessionsResponse
        {
            TotalMatched = 2,
            Sessions = new List<SessionSummary>
            {
                new() { Id = 50, Method = "GET", Url = "https://example.test/items/1", IsComplete = listCalls >= 2, StatusCode = 200 },
                new() { Id = 51, Method = "GET", Url = "https://example.test/items/10", IsComplete = true, StatusCode = 200 }
            }
        };
    }

    [Fact]
    public void CallerCancellationExitsCleanlyWithoutInternalErrorWhileTransportTimeoutReturnsExitCode6()
    {
        var cancelledBridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new OperationCanceledException("caller canceled")
        };
        var cancelled = Invoke(cancelledBridge, "sessions", "watch", "--after-id", "0", "--json");
        Assert.Equal(ExitCodes.Failure, cancelled.Code);
        Assert.Empty(cancelled.Error);
        Assert.Empty(cancelled.Output);

        var timeoutBridge = new TestBridgeClient
        {
            Handler = (_, _) => throw new BridgeClientException(ErrorCodes.Timeout, "Timed out.")
        };
        var timedOut = Invoke(timeoutBridge, "sessions", "watch", "--after-id", "0", "--json");
        Assert.Equal(ExitCodes.Timeout, timedOut.Code);
        Assert.Equal(ErrorCodes.Timeout, ReadErrorCode(timedOut.Error));
    }

    private (int Code, string Output, string Error) Invoke(TestBridgeClient bridge, params string[] args)
    {
        var store = new LocalePreferenceStore(_directory);
        CliLocale.Initialize(args, store);
        var environment = new FiddlerEnvironment();
        var configStore = new ConfigStore(_directory);
        var actions = new CliActions(
            bridge,
            new BridgeInstaller(environment),
            configStore,
            environment,
            new StatusService(bridge, environment));
        var daemon = new DaemonClient(
            Path.Combine(_directory, "must-not-launch.exe"),
            "fiddler-classic-cli.hardening." + Guid.NewGuid().ToString("N"),
            TimeSpan.FromMilliseconds(50),
            TimeSpan.FromMilliseconds(50));

        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            var code = CliLocale.Invoke(args, actions, daemon, store);
            return (code, output.ToString(), error.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    private static string? ReadErrorCode(string stderr)
    {
        using var doc = JsonDocument.Parse(stderr);
        return doc.RootElement.GetProperty("error").GetProperty("code").GetString();
    }

    private static TResponse Record<TRequest, TResponse>(ref TRequest? slot, TRequest value, TResponse response)
    {
        slot = value;
        return response;
    }

    public void Dispose()
    {
        ResourceText.Locale = _originalLocale;
        CultureInfo.CurrentUICulture = _originalUiCulture;
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }
}
