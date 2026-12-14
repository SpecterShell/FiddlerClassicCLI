// Verifies archive, header, URL, body, and raw-request validation rules.
using System.Text;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class InputValidationTests
{
    [Fact]
    public void ArchivePathRequiresAbsoluteSazPath()
    {
        Assert.False(ArchivePaths.TryValidate("capture.saz", false, out _, out var relativeCode, out _));
        Assert.Equal(ErrorCodes.InvalidRequest, relativeCode);

        var wrongExtension = Path.Combine(Path.GetTempPath(), "capture.zip");
        Assert.False(ArchivePaths.TryValidate(wrongExtension, false, out _, out var extensionCode, out _));
        Assert.Equal(ErrorCodes.InvalidRequest, extensionCode);
    }

    [Fact]
    public void ArchivePathAcceptsExistingDirectoryAndSazExtension()
    {
        var path = Path.Combine(Path.GetTempPath(), "capture.saz");
        Assert.True(ArchivePaths.TryValidate(path, false, out var validated, out _, out _));
        Assert.Equal(Path.GetFullPath(path), validated);
    }

    [Fact]
    public void AutoResponderPathRequiresAbsoluteFarxPath()
    {
        Assert.False(AutoResponderPaths.TryValidate("rules.farx", false, out _, out var relativeCode, out _));
        Assert.Equal(ErrorCodes.InvalidRequest, relativeCode);

        var wrongExtension = Path.Combine(Path.GetTempPath(), "rules.xml");
        Assert.False(AutoResponderPaths.TryValidate(wrongExtension, false, out _, out var extensionCode, out _));
        Assert.Equal(ErrorCodes.InvalidRequest, extensionCode);

        var valid = Path.Combine(Path.GetTempPath(), "rules.farx");
        Assert.True(AutoResponderPaths.TryValidate(valid, false, out var normalized, out _, out _));
        Assert.Equal(Path.GetFullPath(valid), normalized);
    }

    [Fact]
    public void BreakpointMutationInputRejectsInjectionAndOversizedBodies()
    {
        Assert.False(
            HttpInputValidation.TryValidateHeader(
                new HeaderDto { Name = "X-Test", Value = "ok\r\nInjected: yes" },
                out _));
        Assert.False(HttpInputValidation.IsHttpUrl("https://example.test/\r\nInjected"));

        var oversized = Convert.ToBase64String(new byte[ProtocolConstants.MaxComposeBodyBytes + 1]);
        Assert.False(HttpInputValidation.TryDecodeBody(oversized, out _, out _));
        Assert.True(HttpInputValidation.TryDecodeBody(string.Empty, out var empty, out _));
        Assert.Empty(empty!);
    }

    [Fact]
    public void HeaderParserPreservesValueAndRejectsInjection()
    {
        var headers = RequestInput.ParseHeaders(new[] { "Authorization: Bearer secret:part" });
        Assert.Single(headers);
        Assert.Equal("Authorization", headers[0].Name);
        Assert.Equal("Bearer secret:part", headers[0].Value);

        Assert.Throws<ArgumentException>(() => RequestInput.ParseHeaders(new[] { "X-Test: ok\r\nInjected: yes" }));
    }

    /// <summary>
    /// Verifies raw request construction adds host, length, and Fiddler body-encoding headers.
    /// </summary>
    [Fact]
    public void RawRequestBuilderAddsRequiredFiddlerHeaders()
    {
        var body = Encoding.UTF8.GetBytes("hello");
        var request = new SendRequestRequest
        {
            Method = "post",
            Url = "https://example.test/path?q=1",
            Headers = new List<HeaderDto> { new() { Name = "Content-Type", Value = "text/plain" } },
            BodyBase64 = Convert.ToBase64String(body)
        };

        Assert.True(RawRequestBuilder.TryBuild(request, out var raw, out var error), error);
        Assert.StartsWith("POST https://example.test/path?q=1 HTTP/1.1\r\n", raw);
        Assert.Contains("Host: example.test\r\n", raw);
        Assert.Contains("Content-Length: 5\r\n", raw);
        Assert.Contains("Fiddler-Encoding: base64\r\n\r\n", raw);
        Assert.EndsWith(Convert.ToBase64String(body), raw);
    }

    [Theory]
    [InlineData("ftp://example.test/")]
    [InlineData("not a url")]
    [InlineData("https://example.test/a\0b")]
    [InlineData("https://example.test/a\tb")]
    [InlineData("https://example.test/a\u007fb")]
    [InlineData("https://user:pass@example.test/path")]
    [InlineData("https://example.test/path#fragment")]
    [InlineData("https://example.test/#")]
    public void RawRequestBuilderRejectsUnsupportedUrls(string url)
    {
        Assert.False(HttpInputValidation.IsHttpUrl(url));
        var request = new SendRequestRequest { Url = url, Method = "GET" };
        Assert.False(RawRequestBuilder.TryBuild(request, out _, out _));
    }

    /// <summary>
    /// Verifies reserved bridge headers and line-break injection are both rejected.
    /// </summary>
    [Fact]
    public void RawRequestBuilderRejectsReservedAndInjectedHeaders()
    {
        var reserved = new SendRequestRequest
        {
            Url = "https://example.test/",
            Headers = new List<HeaderDto> { new() { Name = "Fiddler-Encoding", Value = "base64" } }
        };
        var injected = new SendRequestRequest
        {
            Url = "https://example.test/",
            Headers = new List<HeaderDto> { new() { Name = "X-Test", Value = "ok\r\nBad: yes" } }
        };

        Assert.False(RawRequestBuilder.TryBuild(reserved, out _, out _));
        Assert.False(RawRequestBuilder.TryBuild(injected, out _, out _));
    }

    [Fact]
    public void BodyValidationEnforcesComposeLimit()
    {
        RequestInput.ValidateBody(null);
        RequestInput.ValidateBody(string.Empty);

        var exactLimit = new byte[ProtocolConstants.MaxComposeBodyBytes];
        var exactBase64 = Convert.ToBase64String(exactLimit);
        RequestInput.ValidateBody(exactBase64);
        // Embedded whitespace inside valid base64 stays accepted.
        RequestInput.ValidateBody("aGVs\r\nbG8=");

        var invalidError = Assert.Throws<ArgumentException>(() => RequestInput.ValidateBody("not-valid-base64!!!"));
        Assert.Contains("base64", invalidError.Message, StringComparison.OrdinalIgnoreCase);

        var oversized = new byte[ProtocolConstants.MaxComposeBodyBytes + 1];
        var sizeError = Assert.Throws<ArgumentException>(() => RequestInput.ValidateBody(Convert.ToBase64String(oversized)));
        Assert.Contains(ProtocolConstants.MaxComposeBodyBytes.ToString(), sizeError.Message);
    }

    [Fact]
    public void TextAndFileBodyHelpersEnforceExactByteBoundsWithoutToctou()
    {
        Assert.Equal(string.Empty, RequestInput.EncodeTextBody(string.Empty));
        Assert.Equal(Convert.ToBase64String(Encoding.UTF8.GetBytes("hello")), RequestInput.EncodeTextBody("hello"));

        // Multibyte UTF-8 text whose char length is well below 4 MiB but UTF-8 byte count exceeds 4 MiB.
        var multibyteOversize = new string('€', (ProtocolConstants.MaxComposeBodyBytes / 3) + 1);
        Assert.True(multibyteOversize.Length < ProtocolConstants.MaxComposeBodyBytes);
        Assert.Throws<ArgumentException>(() => RequestInput.EncodeTextBody(multibyteOversize));

        var directory = Path.Combine(Path.GetTempPath(), $"fiddler-body-file-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            var missing = Path.Combine(directory, "missing.bin");
            Assert.Throws<FileNotFoundException>(() => RequestInput.ReadBodyFileAsBase64(
                missing,
                "CliSession.CliActions.TheRequestBodyFileWasNotFound",
                "CliSession.CliActions.TheRequestBodyCannotExceedBytes"));

            var exactPath = Path.Combine(directory, "exact.bin");
            File.WriteAllBytes(exactPath, new byte[ProtocolConstants.MaxComposeBodyBytes]);
            var encodedExact = RequestInput.ReadBodyFileAsBase64(
                exactPath,
                "CliSession.CliActions.TheRequestBodyFileWasNotFound",
                "CliSession.CliActions.TheRequestBodyCannotExceedBytes");
            Assert.Equal(ProtocolConstants.MaxComposeBodyBytes, Convert.FromBase64String(encodedExact).Length);

            var overPath = Path.Combine(directory, "over.bin");
            File.WriteAllBytes(overPath, new byte[ProtocolConstants.MaxComposeBodyBytes + 1]);
            Assert.Throws<ArgumentException>(() => RequestInput.ReadBodyFileAsBase64(
                overPath,
                "CliSession.CliActions.TheRequestBodyFileWasNotFound",
                "CliSession.CliActions.TheRequestBodyCannotExceedBytes"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(@"\capture.saz")]
    [InlineData("/capture.saz")]
    [InlineData("C:capture.saz")]
    public void ArchiveAndAutoResponderPathsRejectDriveRelativeAndRootRelativePaths(string path)
    {
        Assert.False(ArchivePaths.TryValidate(path, false, out _, out var archiveCode, out _));
        Assert.Equal(ErrorCodes.InvalidRequest, archiveCode);

        var farx = Path.ChangeExtension(path, ".farx");
        Assert.False(AutoResponderPaths.TryValidate(farx, false, out _, out var rulesCode, out _));
        Assert.Equal(ErrorCodes.InvalidRequest, rulesCode);
    }

    [Fact]
    public void TokenAndHeaderValidationRejectsTrailingNewlinesNullHeadersAndControlCharacters()
    {
        Assert.False(HttpInputValidation.IsMethod("GET\n"));
        Assert.False(HttpInputValidation.IsHeaderName("X-Test\n"));
        Assert.False(HttpInputValidation.TryValidateHeader(new HeaderDto { Name = "X-Test\n", Value = "ok" }, out _));
        Assert.False(HttpInputValidation.TryValidateHeader(new HeaderDto { Name = "X-Test", Value = "bad\0value" }, out _));
        Assert.False(HttpInputValidation.TryValidateHeader(new HeaderDto { Name = "X-Test", Value = "bad\x7fvalue" }, out _));
        Assert.True(HttpInputValidation.TryValidateHeader(new HeaderDto { Name = "X-Test", Value = "tab\tallowed" }, out _));

        var withNullHeader = new SendRequestRequest
        {
            Method = "GET",
            Url = "https://example.test/",
            Headers = new List<HeaderDto> { null! }
        };
        Assert.False(RawRequestBuilder.TryBuild(withNullHeader, out _, out _));

        var withNewlineMethod = new SendRequestRequest { Method = "GET\n", Url = "https://example.test/" };
        Assert.False(RawRequestBuilder.TryBuild(withNewlineMethod, out _, out _));

        var withNewlineUrl = new SendRequestRequest { Method = "GET", Url = "https://example.test/\r\nX-Injected: 1" };
        Assert.False(RawRequestBuilder.TryBuild(withNewlineUrl, out _, out _));
    }

    [Fact]
    public void RawRequestBuilderCanonicalizesWhitespaceInBase64Body()
    {
        var body = Encoding.UTF8.GetBytes("hello world");
        var canonical = Convert.ToBase64String(body);
        var padded = canonical.Insert(4, "\r\n ");
        var request = new SendRequestRequest
        {
            Method = "POST",
            Url = "https://example.test/upload",
            BodyBase64 = padded
        };

        Assert.True(RawRequestBuilder.TryBuild(request, out var raw, out var error), error);
        Assert.Contains($"Content-Length: {body.Length}\r\n", raw);
        Assert.EndsWith("\r\n\r\n" + canonical, raw);
    }

    [Fact]
    public void ArchiveAndAutoResponderPathsPreserveValidationParityAndLocalizedKeys()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"fiddler-path-parity-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var mixedArchive = Path.Combine(tempDir, "Capture.SAZ");
            var mixedRules = Path.Combine(tempDir, "Rules.FARX");
            Assert.True(ArchivePaths.TryValidate(mixedArchive, mustExist: false, out var normArchive, out _, out _));
            Assert.Equal(Path.GetFullPath(mixedArchive), normArchive);
            Assert.True(AutoResponderPaths.TryValidate(mixedRules, mustExist: false, out var normRules, out _, out _));
            Assert.Equal(Path.GetFullPath(mixedRules), normRules);

            var archiveMissingError = new BridgeError();
            Assert.False(ArchivePaths.TryValidate(mixedArchive, mustExist: true, out _, out var archiveMissingCode, out _, archiveMissingError));
            Assert.Equal(ErrorCodes.NotFound, archiveMissingCode);
            Assert.Equal("Validation.ArchiveNotFound", archiveMissingError.ResourceKey);

            var rulesMissingError = new BridgeError();
            Assert.False(AutoResponderPaths.TryValidate(mixedRules, mustExist: true, out _, out var rulesMissingCode, out _, rulesMissingError));
            Assert.Equal(ErrorCodes.NotFound, rulesMissingCode);
            Assert.Equal("Validation.RulesNotFound", rulesMissingError.ResourceKey);

            var missingParent = Path.Combine(tempDir, "missing-subdir");
            var archiveDirError = new BridgeError();
            Assert.False(ArchivePaths.TryValidate(Path.Combine(missingParent, "a.saz"), mustExist: false, out _, out _, out _, archiveDirError));
            Assert.Equal(ErrorCodes.NotFound, archiveDirError.Code);
            Assert.Equal("Validation.ArchiveDirectoryNotFound", archiveDirError.ResourceKey);

            var rulesDirError = new BridgeError();
            Assert.False(AutoResponderPaths.TryValidate(Path.Combine(missingParent, "a.farx"), mustExist: false, out _, out _, out _, rulesDirError));
            Assert.Equal(ErrorCodes.NotFound, rulesDirError.Code);
            Assert.Equal("Validation.RulesDirectoryNotFound", rulesDirError.ResourceKey);

            var archiveRelError = new BridgeError();
            Assert.False(ArchivePaths.TryValidate("rel.saz", mustExist: false, out _, out _, out _, archiveRelError));
            Assert.Equal("Validation.ArchiveAbsolute", archiveRelError.ResourceKey);

            var rulesRelError = new BridgeError();
            Assert.False(AutoResponderPaths.TryValidate("rel.farx", mustExist: false, out _, out _, out _, rulesRelError));
            Assert.Equal("Validation.RulesAbsolute", rulesRelError.ResourceKey);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
