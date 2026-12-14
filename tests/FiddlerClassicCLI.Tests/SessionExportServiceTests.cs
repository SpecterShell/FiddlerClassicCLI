// Verifies sensitive session reproduction and HAR generation over bounded bridge calls.
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class SessionExportServiceTests
{
    [Fact]
    public async Task RawHttpExportPreservesStartLineHeadersAndBinaryBody()
    {
        var body = new byte[] { 0, 1, 2, 255 };
        var bridge = ExportBridge(body, Array.Empty<byte>());
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-raw-{Guid.NewGuid():N}.http");

        try
        {
            await new SessionExportService(bridge).ExportSingleAsync(
                7,
                "raw-http",
                path,
                overwrite: false,
                confirmOverwrite: false,
                TestContext.Current.CancellationToken);

            var bytes = await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken);
            var prefix = Encoding.UTF8.GetBytes("POST /submit?q=1 HTTP/1.1\r\nContent-Type: application/octet-stream\r\n\r\n");
            Assert.Equal(prefix.Concat(body), bytes);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task HarExportIncludesBase64RequestAndResponseBodies()
    {
        var requestBody = Encoding.UTF8.GetBytes("request");
        var responseBody = new byte[] { 0, 255 };
        var bridge = ExportBridge(requestBody, responseBody, includeList: true);
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-har-{Guid.NewGuid():N}.har");

        try
        {
            var result = await new SessionExportService(bridge).ExportHarAsync(
                new ListSessionsRequest { Limit = 1 },
                path,
                overwrite: false,
                confirmOverwrite: false,
                TestContext.Current.CancellationToken);

            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
            var entry = document.RootElement.GetProperty("log").GetProperty("entries")[0];
            Assert.Equal(1, result.SessionCount);
            Assert.Equal(Convert.ToBase64String(requestBody), entry.GetProperty("request").GetProperty("postData").GetProperty("text").GetString());
            Assert.Equal(Convert.ToBase64String(responseBody), entry.GetProperty("response").GetProperty("content").GetProperty("text").GetString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task HarExportStreamsMultiChunkAndEmptyBodiesAccurately()
    {
        var requestChunks = new[] { new byte[] { 1, 2 }, new byte[] { 3, 4, 5, 6 }, new byte[] { 7 } };
        var responseChunks = new[] { new byte[] { 0, 255, 128 }, new byte[] { 64 } };
        var expectedRequest = requestChunks.SelectMany(chunk => chunk).ToArray();
        var expectedResponse = responseChunks.SelectMany(chunk => chunk).ToArray();
        var summaries = new List<SessionSummary>
        {
            new()
            {
                Id = 10, Method = "POST", Url = "https://example.test/multi", PathAndQuery = "/multi",
                Protocol = "HTTP/1.1", StatusCode = 200, StatusDescription = "OK", ContentType = "application/octet-stream",
                RequestBodyBytes = expectedRequest.Length, ResponseBodyBytes = expectedResponse.Length
            },
            new()
            {
                Id = 11, Method = "GET", Url = "https://example.test/empty", PathAndQuery = "/empty",
                Protocol = "HTTP/1.1", StatusCode = 204, StatusDescription = "No Content"
            }
        };
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.ListSessions => new ListSessionsResponse { TotalMatched = 2, Sessions = summaries },
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = summaries.Single(item => item.Id == Assert.IsType<GetSessionDetailsRequest>(request).SessionId),
                    RequestHeaders = new List<HeaderDto>(),
                    ResponseHeaders = new List<HeaderDto>()
                },
                Operations.GetSessionBody => ServeChunked(Assert.IsType<GetSessionBodyRequest>(request), requestChunks, responseChunks),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-har-multi-{Guid.NewGuid():N}.har");
        try
        {
            var result = await new SessionExportService(bridge).ExportHarAsync(
                new ListSessionsRequest { Limit = 10 }, path, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken);
            Assert.Equal(2, result.SessionCount);
            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
            var entries = document.RootElement.GetProperty("log").GetProperty("entries");

            var creator = document.RootElement.GetProperty("log").GetProperty("creator");
            Assert.Equal("fiddler-classic", creator.GetProperty("name").GetString());
            Assert.NotEqual("0.3", creator.GetProperty("version").GetString());
            Assert.False(string.IsNullOrWhiteSpace(creator.GetProperty("version").GetString()));

            var multi = entries[0];
            Assert.Equal(JsonValueKind.Array, multi.GetProperty("request").GetProperty("cookies").ValueKind);
            Assert.Equal(JsonValueKind.Array, multi.GetProperty("response").GetProperty("cookies").ValueKind);
            Assert.Equal(expectedRequest.Length, multi.GetProperty("request").GetProperty("bodySize").GetInt64());
            Assert.Equal(Convert.ToBase64String(expectedRequest), multi.GetProperty("request").GetProperty("postData").GetProperty("text").GetString());
            Assert.Equal(expectedResponse.Length, multi.GetProperty("response").GetProperty("bodySize").GetInt64());
            Assert.Equal(expectedResponse.Length, multi.GetProperty("response").GetProperty("content").GetProperty("size").GetInt64());
            Assert.Equal(Convert.ToBase64String(expectedResponse), multi.GetProperty("response").GetProperty("content").GetProperty("text").GetString());

            var empty = entries[1];
            Assert.False(empty.GetProperty("request").TryGetProperty("postData", out _));
            Assert.Equal(JsonValueKind.Array, empty.GetProperty("request").GetProperty("cookies").ValueKind);
            Assert.Equal(JsonValueKind.Array, empty.GetProperty("response").GetProperty("cookies").ValueKind);
            Assert.Equal(0, empty.GetProperty("request").GetProperty("bodySize").GetInt64());
            Assert.Equal(string.Empty, empty.GetProperty("response").GetProperty("content").GetProperty("text").GetString());
            Assert.Equal(0, empty.GetProperty("response").GetProperty("content").GetProperty("size").GetInt64());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task FailedExportsPreserveExistingDestinationFiles()
    {
        var original = "existing-evidence-must-survive";
        var curlPath = Path.Combine(Path.GetTempPath(), $"fiddler-curl-preserve-{Guid.NewGuid():N}.sh");
        var harPath = Path.Combine(Path.GetTempPath(), $"fiddler-har-preserve-{Guid.NewGuid():N}.har");
        var rawPath = Path.Combine(Path.GetTempPath(), $"fiddler-raw-preserve-{Guid.NewGuid():N}.http");
        await File.WriteAllTextAsync(curlPath, original, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(harPath, original, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(rawPath, original, TestContext.Current.CancellationToken);
        try
        {
            // Binary request body rejected for curl must not overwrite the existing file.
            var binaryBridge = ExportBridge(new byte[] { 0, 1, 255 }, Array.Empty<byte>());
            await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(binaryBridge)
                .ExportSingleAsync(7, "curl", curlPath, overwrite: true, confirmOverwrite: true, TestContext.Current.CancellationToken));
            Assert.Equal(original, await File.ReadAllTextAsync(curlPath, TestContext.Current.CancellationToken));

            // Mid-export failure during HAR must not overwrite the existing file.
            var failingHarBridge = new TestBridgeClient
            {
                Handler = (operation, _) => operation switch
                {
                    Operations.ListSessions => new ListSessionsResponse
                    {
                        TotalMatched = 1,
                        Sessions = new List<SessionSummary> { new() { Id = 7, Method = "GET", Url = "https://example.test/" } }
                    },
                    Operations.GetSessionDetails => throw new IOException("simulated failure"),
                    _ => throw new InvalidOperationException()
                }
            };
            await Assert.ThrowsAsync<IOException>(() => new SessionExportService(failingHarBridge)
                .ExportHarAsync(new ListSessionsRequest { Limit = 1 }, harPath, overwrite: true, confirmOverwrite: true, TestContext.Current.CancellationToken));
            Assert.Equal(original, await File.ReadAllTextAsync(harPath, TestContext.Current.CancellationToken));

            // Inconsistent chunk metadata (wrong session ID / offset) must fail before writing or replacing.
            var corruptChunkBridge = new TestBridgeClient
            {
                Handler = (operation, request) => operation switch
                {
                    Operations.GetSessionDetails => new SessionDetails
                    {
                        Summary = new SessionSummary { Id = 7, Method = "POST", Url = "https://example.test/", PathAndQuery = "/" },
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
                        Base64Data = Convert.ToBase64String(new byte[] { 1, 2, 3 })
                    },
                    _ => throw new InvalidOperationException()
                }
            };
            await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(corruptChunkBridge)
                .ExportSingleAsync(7, "raw-http", rawPath, overwrite: true, confirmOverwrite: true, TestContext.Current.CancellationToken));
            Assert.Equal(original, await File.ReadAllTextAsync(rawPath, TestContext.Current.CancellationToken));
        }
        finally
        {
            if (File.Exists(curlPath)) File.Delete(curlPath);
            if (File.Exists(harPath)) File.Delete(harPath);
            if (File.Exists(rawPath)) File.Delete(rawPath);
        }
    }

    [Fact]
    public async Task HarExportCancellationAfterStagedFlushPreservesDestinationAndCleansStagingFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"fiddler-har-cancel-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "existing.har");
        const string original = "{\"preserved\":true}";
        await File.WriteAllTextAsync(path, original, TestContext.Current.CancellationToken);

        using var cancelAfterFirstChunk = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var bodyReads = 0;
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.ListSessions => new ListSessionsResponse
                {
                    TotalMatched = 1,
                    Sessions = new List<SessionSummary> { new() { Id = 7, Method = "POST", Url = "https://example.test/" } }
                },
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = new SessionSummary { Id = 7, Method = "POST", Url = "https://example.test/", PathAndQuery = "/", RequestBodyBytes = 10 },
                    RequestHeaders = new List<HeaderDto>(),
                    ResponseHeaders = new List<HeaderDto>()
                },
                Operations.GetSessionBody => HandleCancelledBody(Assert.IsType<GetSessionBodyRequest>(request), ref bodyReads, cancelAfterFirstChunk),
                _ => throw new InvalidOperationException()
            }
        };

        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new SessionExportService(bridge)
                .ExportHarAsync(new ListSessionsRequest { Limit = 1 }, path, overwrite: true, confirmOverwrite: true, cancelAfterFirstChunk.Token));
            Assert.Equal(original, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
            Assert.Single(Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public async Task StagedFileOutputStagesPrivatelyAndPreservesRestrictedDestinationAclOnOverwrite()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"fiddler-acl-export-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, "capture.har");
        try
        {
            await File.WriteAllTextAsync(destination, "original", TestContext.Current.CancellationToken);
            using var current = WindowsIdentity.GetCurrent();
            var userSid = current.User!;
            var usersSid = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
            var distinguishable = new FileSecurity();
            distinguishable.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
            distinguishable.AddAccessRule(new FileSystemAccessRule(userSid, FileSystemRights.FullControl, AccessControlType.Allow));
            distinguishable.AddAccessRule(new FileSystemAccessRule(usersSid, FileSystemRights.ReadData, AccessControlType.Allow));
            new FileInfo(destination).SetAccessControl(distinguishable);

            await using (var staged = StagedFileOutput.Open(destination, overwrite: true, confirmOverwrite: true))
            {
                Assert.NotNull(staged.TemporaryPath);
                var stagingAcl = new FileInfo(staged.TemporaryPath!).GetAccessControl();
                Assert.True(stagingAcl.AreAccessRulesProtected);
                var stagingRules = stagingAcl.GetAccessRules(true, true, typeof(SecurityIdentifier))
                    .Cast<FileSystemAccessRule>().ToArray();
                Assert.All(stagingRules, rule => Assert.Equal(userSid, rule.IdentityReference));
                Assert.DoesNotContain(stagingRules, rule => rule.IdentityReference.Equals(usersSid));

                var bytes = Encoding.UTF8.GetBytes("replacement");
                await staged.Stream.WriteAsync(bytes, TestContext.Current.CancellationToken);
                await staged.CommitAsync(TestContext.Current.CancellationToken);
            }

            Assert.Equal("replacement", await File.ReadAllTextAsync(destination, TestContext.Current.CancellationToken));
            var finalAcl = new FileInfo(destination).GetAccessControl();
            Assert.True(finalAcl.AreAccessRulesProtected);
            var finalRules = finalAcl.GetAccessRules(true, true, typeof(SecurityIdentifier))
                .Cast<FileSystemAccessRule>().ToArray();
            Assert.Contains(finalRules, rule => rule.IdentityReference.Equals(userSid));
            Assert.Contains(finalRules, rule => rule.IdentityReference.Equals(usersSid));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task StagedFileOutputRejectsDestinationCreatedDuringStagingWithoutConsentAndPreservesBytes()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"fiddler-toctou-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, "late-collision.har");
        const string original = "{\"existing\":true}";
        try
        {
            await using (var staged = StagedFileOutput.Open(destination, overwrite: true, confirmOverwrite: false))
            {
                await staged.Stream.WriteAsync(Encoding.UTF8.GetBytes("{\"replacement\":true}"), TestContext.Current.CancellationToken);
                // Simulate another process creating the destination after staging began.
                await File.WriteAllTextAsync(destination, original, TestContext.Current.CancellationToken);

                var error = await Assert.ThrowsAsync<BridgeClientException>(() =>
                    staged.CommitAsync(TestContext.Current.CancellationToken));
                Assert.Equal(ErrorCodes.ConfirmationRequired, error.Code);
            }

            Assert.Equal(original, await File.ReadAllTextAsync(destination, TestContext.Current.CancellationToken));
            Assert.Single(Directory.GetFiles(directory));

            // Without --overwrite, a late destination collision returns conflict and preserves original bytes.
            var conflictDestination = Path.Combine(directory, "late-conflict.har");
            await using (var staged = StagedFileOutput.Open(conflictDestination, overwrite: false, confirmOverwrite: true))
            {
                await staged.Stream.WriteAsync(Encoding.UTF8.GetBytes("{\"replacement\":true}"), TestContext.Current.CancellationToken);
                await File.WriteAllTextAsync(conflictDestination, original, TestContext.Current.CancellationToken);

                var error = await Assert.ThrowsAsync<BridgeClientException>(() =>
                    staged.CommitAsync(TestContext.Current.CancellationToken));
                Assert.Equal(ErrorCodes.Conflict, error.Code);
            }

            Assert.Equal(original, await File.ReadAllTextAsync(conflictDestination, TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task CurlExportUsesGloboffDataRawLiteralAtNewlinesApostrophesAndSplitUtf8Chunks()
    {
        // Split a 3-byte UTF-8 euro sign (E2 82 AC) and 4-byte emoji (F0 9F 98 80) across chunk boundaries.
        var fullBody = Encoding.UTF8.GetBytes("@file.txt\r\nO'Brien €😀");
        var splitAt = fullBody.Length - 5; // splits inside the 4-byte emoji and right after euro
        var chunks = new[] { fullBody[..splitAt], fullBody[splitAt..] };
        var summary = new SessionSummary
        {
            Id = 7,
            Method = "POST",
            Url = "https://example.test/a/../items?ids=[1,2]&set={a,b}",
            PathAndQuery = "/a/../items?ids=[1,2]&set={a,b}",
            Protocol = "HTTP/1.1",
            RequestBodyBytes = fullBody.Length
        };
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = summary,
                    RequestHeaders = new List<HeaderDto> { new() { Name = "X-Note", Value = "it's ok" } }
                },
                Operations.GetSessionBody => ServeChunked(Assert.IsType<GetSessionBodyRequest>(request), chunks, Array.Empty<byte[]>()),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-curl-literal-{Guid.NewGuid():N}.sh");
        try
        {
            await new SessionExportService(bridge).ExportSingleAsync(
                7, "curl", path, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken);
            var text = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
            var expected = "curl --globoff --path-as-is --request 'POST' --header 'X-Note: it'\"'\"'s ok' --data-raw '@file.txt\r\nO'\"'\"'Brien €😀' 'https://example.test/a/../items?ids=[1,2]&set={a,b}'\n";
            Assert.Equal(expected, text);
            Assert.DoesNotContain("--data-binary", text);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task CurlExportFailsFastOnBinarySecondChunkAndRejectsTruncatedUtf8AtEof()
    {
        var chunkCalls = 0;
        var chunks = new[] { Encoding.UTF8.GetBytes("ok"), new byte[] { 65, 0, 66 }, Encoding.UTF8.GetBytes("never-read") };
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = new SessionSummary { Id = 7, Method = "POST", Url = "https://example.test/", RequestBodyBytes = chunks.Sum(c => (long)c.Length) },
                    RequestHeaders = new List<HeaderDto>()
                },
                Operations.GetSessionBody => HandleChunkWithCounter(Assert.IsType<GetSessionBodyRequest>(request), chunks, ref chunkCalls),
                _ => throw new InvalidOperationException()
            }
        };
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-curl-failfast-{Guid.NewGuid():N}.sh");
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(bridge)
                .ExportSingleAsync(7, "curl", path, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken));
            Assert.Equal(2, chunkCalls);
            Assert.False(File.Exists(path));

            // Truncated trailing UTF-8 sequence must be rejected on EOF flush.
            var truncatedBridge = ExportBridge(new byte[] { 0x61, 0xE2, 0x82 }, Array.Empty<byte>());
            await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(truncatedBridge)
                .ExportSingleAsync(7, "curl", path, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken));
            Assert.False(File.Exists(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task HarExportPreservesLeadingQuestionMarkRepeatedKeysAndLiteralPlusInQueryString()
    {
        var summary = new SessionSummary
        {
            Id = 7,
            Method = "GET",
            Url = "https://example.test/search??a=1&b=c+d&a=2",
            PathAndQuery = "/search??a=1&b=c+d&a=2",
            Protocol = "HTTP/1.1",
            StatusCode = 200,
            StatusDescription = "OK"
        };
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.ListSessions => new ListSessionsResponse { TotalMatched = 1, Sessions = new List<SessionSummary> { summary } },
                Operations.GetSessionDetails => new SessionDetails { Summary = summary, RequestHeaders = new(), ResponseHeaders = new() },
                Operations.GetSessionBody => BodyChunk(Assert.IsType<GetSessionBodyRequest>(request), Array.Empty<byte>(), Array.Empty<byte>()),
                _ => throw new InvalidOperationException()
            }
        };
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-har-query-{Guid.NewGuid():N}.har");
        try
        {
            await new SessionExportService(bridge).ExportHarAsync(
                new ListSessionsRequest { Limit = 1 }, path, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken);
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
            var query = doc.RootElement.GetProperty("log").GetProperty("entries")[0]
                .GetProperty("request").GetProperty("queryString").EnumerateArray()
                .Select(item => (item.GetProperty("name").GetString(), item.GetProperty("value").GetString()))
                .ToArray();
            Assert.Equal(new (string?, string?)[] { ("?a", "1"), ("b", "c+d"), ("a", "2") }, query);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public async Task CurlExportFormatsEmptyHeadersWithSemicolonAndRejectsUnsafeMetadata()
    {
        var summary = new SessionSummary
        {
            Id = 9,
            Method = "GET",
            Url = "https://example.test/headers",
            PathAndQuery = "/headers",
            Protocol = "HTTP/1.1"
        };
        var bridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = summary,
                    RequestHeaders =
                    [
                        new HeaderDto { Name = "X-Empty", Value = string.Empty },
                        new HeaderDto { Name = "X-Dup", Value = "one" },
                        new HeaderDto { Name = "X-Dup", Value = "two" }
                    ]
                },
                Operations.GetSessionBody => BodyChunk(Assert.IsType<GetSessionBodyRequest>(request), Array.Empty<byte>(), Array.Empty<byte>()),
                _ => throw new InvalidOperationException()
            }
        };
        var path = Path.Combine(Path.GetTempPath(), $"fiddler-curl-empty-hdr-{Guid.NewGuid():N}.sh");
        try
        {
            await new SessionExportService(bridge).ExportSingleAsync(
                9, "curl", path, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken);
            var text = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
            Assert.Equal(
                "curl --globoff --path-as-is --request 'GET' --header 'X-Empty;' --header 'X-Dup: one' --header 'X-Dup: two' 'https://example.test/headers'\n",
                text);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }

        // CONNECT tunnels, option-like/fragment/tab URLs, whitespace-only headers, and invalid headers must fail cleanly.
        var badDetails = new[]
        {
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "CONNECT", Url = "https://example.test:443" }, RequestHeaders = [] },
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "--config=/tmp/x" }, RequestHeaders = [] },
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "https://example.test/\r\nX" }, RequestHeaders = [] },
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "https://example.test/a#frag" }, RequestHeaders = [] },
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "https://example.test/a\tb" }, RequestHeaders = [] },
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "https://example.test/" }, RequestHeaders = [new HeaderDto { Name = "X-Space", Value = " " }] },
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "https://example.test/" }, RequestHeaders = [new HeaderDto { Name = "@file", Value = "v" }] },
            new SessionDetails { Summary = new SessionSummary { Id = 1, Method = "GET", Url = "https://example.test/" }, RequestHeaders = [new HeaderDto { Name = "X-Bad", Value = "a\0b" }] }
        };
        foreach (var bad in badDetails)
        {
            var badBridge = new TestBridgeClient
            {
                Handler = (operation, _) => operation == Operations.GetSessionDetails
                    ? bad
                    : throw new InvalidOperationException("Body must not be fetched when metadata is invalid.")
            };
            var badPath = Path.Combine(Path.GetTempPath(), $"fiddler-curl-bad-{Guid.NewGuid():N}.sh");
            await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(badBridge)
                .ExportSingleAsync(1, "curl", badPath, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken));
            Assert.False(File.Exists(badPath));
        }
    }

    [Fact]
    public async Task ExportDetectsTotalBytesDriftAcrossMultiChunkReadsAndPreservesMalformedPercentInHar()
    {
        var chunkCall = 0;
        var driftBridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = new SessionSummary { Id = 11, Method = "POST", Url = "https://example.test/drift", PathAndQuery = "/drift", Protocol = "HTTP/1.1", RequestBodyBytes = 4 },
                    RequestHeaders = []
                },
                Operations.GetSessionBody => ++chunkCall == 1
                    ? new SessionBodyChunk { SessionId = 11, Direction = BodyDirections.Request, Offset = 0, BytesReturned = 2, TotalBytes = 4, EndOfBody = false, Base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes("ab")) }
                    : new SessionBodyChunk { SessionId = 11, Direction = BodyDirections.Request, Offset = 2, BytesReturned = 3, TotalBytes = 5, EndOfBody = true, Base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes("cde")) },
                _ => throw new InvalidOperationException()
            }
        };
        var rawPath = Path.Combine(Path.GetTempPath(), $"fiddler-raw-drift-{Guid.NewGuid():N}.http");
        await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(driftBridge)
            .ExportSingleAsync(11, "raw-http", rawPath, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken));
        Assert.False(File.Exists(rawPath));

        // Metadata-to-first-chunk mismatch (body mutated before chunk 0) and mismatched session ID must also fail.
        var firstChunkMismatchBridge = new TestBridgeClient
        {
            Handler = (operation, _) => operation switch
            {
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = new SessionSummary { Id = 11, Method = "POST", Url = "https://example.test/drift", PathAndQuery = "/drift", Protocol = "HTTP/1.1", RequestBodyBytes = 2 },
                    RequestHeaders = []
                },
                Operations.GetSessionBody => new SessionBodyChunk { SessionId = 11, Direction = BodyDirections.Request, Offset = 0, BytesReturned = 5, TotalBytes = 5, EndOfBody = true, Base64Data = Convert.ToBase64String(Encoding.UTF8.GetBytes("abcde")) },
                _ => throw new InvalidOperationException()
            }
        };
        await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(firstChunkMismatchBridge)
            .ExportSingleAsync(11, "raw-http", rawPath, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken));
        Assert.False(File.Exists(rawPath));

        var wrongIdBridge = new TestBridgeClient
        {
            Handler = (operation, _) => operation == Operations.GetSessionDetails
                ? new SessionDetails { Summary = new SessionSummary { Id = 999, Method = "GET", Url = "https://example.test/" }, RequestHeaders = [] }
                : throw new InvalidOperationException()
        };
        await Assert.ThrowsAsync<InvalidDataException>(() => new SessionExportService(wrongIdBridge)
            .ExportSingleAsync(11, "raw-http", rawPath, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken));
        Assert.False(File.Exists(rawPath));

        var malformedSummary = new SessionSummary
        {
            Id = 12,
            Method = "GET",
            Url = "https://example.test/search?q=100%&x=%ZZ",
            PathAndQuery = "/search?q=100%&x=%ZZ",
            Protocol = "HTTP/1.1",
            StatusCode = 200,
            StatusDescription = "OK"
        };
        var harBridge = new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.ListSessions => new ListSessionsResponse { TotalMatched = 1, Sessions = [malformedSummary] },
                Operations.GetSessionDetails => new SessionDetails { Summary = malformedSummary, RequestHeaders = [], ResponseHeaders = [] },
                Operations.GetSessionBody => BodyChunk(Assert.IsType<GetSessionBodyRequest>(request), Array.Empty<byte>(), Array.Empty<byte>()),
                _ => throw new InvalidOperationException()
            }
        };
        var harPath = Path.Combine(Path.GetTempPath(), $"fiddler-har-percent-{Guid.NewGuid():N}.har");
        try
        {
            await new SessionExportService(harBridge).ExportHarAsync(
                new ListSessionsRequest { Limit = 1 }, harPath, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken);
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(harPath, TestContext.Current.CancellationToken));
            var query = doc.RootElement.GetProperty("log").GetProperty("entries")[0]
                .GetProperty("request").GetProperty("queryString").EnumerateArray()
                .Select(item => (item.GetProperty("name").GetString(), item.GetProperty("value").GetString()))
                .ToArray();
            Assert.Equal(new (string?, string?)[] { ("q", "100%"), ("x", "%ZZ") }, query);
        }
        finally
        {
            if (File.Exists(harPath)) File.Delete(harPath);
        }
    }

    private static SessionBodyChunk HandleChunkWithCounter(GetSessionBodyRequest request, byte[][] chunks, ref int calls)
    {
        calls++;
        return ServeChunked(request, chunks, Array.Empty<byte[]>());
    }

    private static SessionBodyChunk HandleCancelledBody(
        GetSessionBodyRequest request,
        ref int reads,
        CancellationTokenSource cts)
    {
        reads++;
        if (reads == 1)
        {
            // Return the first non-final chunk normally so the writer flushes it to disk before cancellation.
            return new SessionBodyChunk
            {
                SessionId = request.SessionId,
                Direction = request.Direction,
                Offset = 0,
                BytesReturned = 4,
                TotalBytes = 10,
                EndOfBody = false,
                Base64Data = Convert.ToBase64String(new byte[] { 1, 2, 3, 4 })
            };
        }

        cts.Cancel();
        throw new OperationCanceledException(cts.Token);
    }

    private static SessionBodyChunk ServeChunked(
        GetSessionBodyRequest request,
        byte[][] requestChunks,
        byte[][] responseChunks)
    {
        if (request.SessionId == 11)
        {
            return new SessionBodyChunk
            {
                SessionId = 11,
                Direction = request.Direction,
                Offset = request.Offset,
                BytesReturned = 0,
                TotalBytes = 0,
                EndOfBody = true,
                Base64Data = string.Empty
            };
        }

        var chunks = request.Direction == BodyDirections.Request ? requestChunks : responseChunks;
        var total = chunks.Sum(chunk => (long)chunk.Length);
        long cursor = 0;
        for (var index = 0; index < chunks.Length; index++)
        {
            if (cursor == request.Offset)
            {
                var current = chunks[index];
                return new SessionBodyChunk
                {
                    SessionId = request.SessionId,
                    Direction = request.Direction,
                    Offset = request.Offset,
                    BytesReturned = current.Length,
                    TotalBytes = total,
                    EndOfBody = index == chunks.Length - 1,
                    Base64Data = Convert.ToBase64String(current)
                };
            }

            cursor += chunks[index].Length;
        }

        throw new InvalidOperationException($"Unexpected offset {request.Offset}.");
    }

    /// <summary>
    /// Creates a bridge double that serves one session's details and complete request and response body chunks.
    /// </summary>
    /// <param name="requestBody">The raw request bytes.</param>
    /// <param name="responseBody">The raw response bytes.</param>
    /// <param name="includeList">Whether the bridge also serves the HAR list operation.</param>
    private static TestBridgeClient ExportBridge(byte[] requestBody, byte[] responseBody, bool includeList = false)
    {
        var summary = new SessionSummary
        {
            Id = 7,
            Method = "POST",
            Url = "https://example.test/submit?q=1",
            PathAndQuery = "/submit?q=1",
            Protocol = "HTTP/1.1",
            StatusCode = 200,
            StatusDescription = "OK",
            ContentType = "application/octet-stream",
            RequestBodyBytes = requestBody.Length,
            ResponseBodyBytes = responseBody.Length
        };
        return new TestBridgeClient
        {
            Handler = (operation, request) => operation switch
            {
                Operations.ListSessions when includeList => new ListSessionsResponse
                {
                    TotalMatched = 1,
                    Sessions = new List<SessionSummary> { summary }
                },
                Operations.GetSessionDetails => new SessionDetails
                {
                    Summary = summary,
                    RequestHeaders = new List<HeaderDto>
                    {
                        new() { Name = "Content-Type", Value = "application/octet-stream" }
                    },
                    ResponseHeaders = new List<HeaderDto>
                    {
                        new() { Name = "Content-Type", Value = "application/octet-stream" }
                    }
                },
                Operations.GetSessionBody => BodyChunk(Assert.IsType<GetSessionBodyRequest>(request), requestBody, responseBody),
                _ => throw new InvalidOperationException($"Unexpected operation {operation}.")
            }
        };
    }

    private static SessionBodyChunk BodyChunk(GetSessionBodyRequest request, byte[] requestBody, byte[] responseBody)
    {
        var body = request.Direction == BodyDirections.Request ? requestBody : responseBody;
        return new SessionBodyChunk
        {
            SessionId = request.SessionId,
            Direction = request.Direction,
            Offset = request.Offset,
            BytesReturned = body.Length,
            TotalBytes = body.Length,
            EndOfBody = true,
            Base64Data = Convert.ToBase64String(body),
            ContentType = "application/octet-stream"
        };
    }
}
