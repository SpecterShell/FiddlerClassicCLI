// Reproduces captured sessions as cURL, raw HTTP, or HAR through the bounded bridge APIs.
using FiddlerClassicCLI.Localization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Services;

internal sealed class SessionExportService
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly byte[] ShellApostropheEscapeBytes = Utf8NoBom.GetBytes("'\"'\"'");
    private static readonly string CreatorVersion = ResolveCreatorVersion();
    private readonly IBridgeClient _bridgeClient;

    /// <summary>
    /// Creates an exporter over the shared bridge client.
    /// </summary>
    /// <param name="bridgeClient">Reads captured metadata, headers, and bounded body chunks.</param>
    public SessionExportService(IBridgeClient bridgeClient)
    {
        _bridgeClient = bridgeClient;
    }

    /// <summary>
    /// Exports one request as a POSIX-quoted cURL command or byte-exact raw HTTP request.
    /// </summary>
    /// <param name="sessionId">The captured session ID.</param>
    /// <param name="format">The <c>curl</c> or <c>raw-http</c> output format.</param>
    /// <param name="outputPath">The destination path or <c>-</c> for stdout.</param>
    /// <param name="overwrite">Whether an existing file may be replaced.</param>
    /// <param name="confirmOverwrite">Whether replacing an existing file was explicitly confirmed.</param>
    /// <param name="cancellationToken">Cancels bridge reads and output writes.</param>
    public async Task<ExportResult> ExportSingleAsync(
        int sessionId,
        string format,
        string outputPath,
        bool overwrite,
        bool confirmOverwrite,
        CancellationToken cancellationToken)
    {
        var isCurl = string.Equals(format, "curl", StringComparison.OrdinalIgnoreCase);
        var isRawHttp = string.Equals(format, "raw-http", StringComparison.OrdinalIgnoreCase);
        if (!isCurl && !isRawHttp)
        {
            throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.SessionExportService.ExportSingleAsync.FormatMustBeCurlOrRaw"), nameof(format)), "HostErrors.SessionExportService.ExportSingleAsync.FormatMustBeCurlOrRaw");
        }

        await using var output = StagedFileOutput.Open(outputPath, overwrite, confirmOverwrite);
        var details = await GetDetails(sessionId, cancellationToken).ConfigureAwait(false);
        if (isCurl)
        {
            if (outputPath == "-")
            {
                // Stage stdout cURL privately so a late binary/invalid-UTF-8 chunk never writes partial stdout.
                await using var scratch = StagedFileOutput.OpenPrivateScratch();
                await WriteCurlAsync(details, scratch, cancellationToken).ConfigureAwait(false);
                await scratch.FlushAsync(cancellationToken).ConfigureAwait(false);
                scratch.Position = 0;
                await scratch.CopyToAsync(output.Stream, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await WriteCurlAsync(details, output.Stream, cancellationToken).ConfigureAwait(false);
            }
        }
        else
        {
            await WriteRawHttpAsync(details, output.Stream, cancellationToken).ConfigureAwait(false);
        }

        await output.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new ExportResult { Path = output.ResolvedPath, Format = format, SessionCount = 1 };
    }

    /// <summary>
    /// Writes a HAR 1.2 document for a bounded filtered session set, streaming body chunks directly without full-body buffering.
    /// </summary>
    /// <param name="filters">The filters and maximum session count to export.</param>
    /// <param name="outputPath">The absolute HAR destination path.</param>
    /// <param name="overwrite">Whether an existing file may be replaced.</param>
    /// <param name="confirmOverwrite">Whether replacing an existing file was explicitly confirmed.</param>
    /// <param name="cancellationToken">Cancels bridge reads and output writes.</param>
    public async Task<ExportResult> ExportHarAsync(
        ListSessionsRequest filters,
        string outputPath,
        bool overwrite,
        bool confirmOverwrite,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(outputPath)
            || !Path.IsPathFullyQualified(outputPath)
            || !string.Equals(Path.GetExtension(outputPath), ".har", StringComparison.OrdinalIgnoreCase))
        {
            throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.SessionExportService.ExportHarAsync.HAROutputMustBeAnAbsolute"), nameof(outputPath)), "HostErrors.SessionExportService.ExportHarAsync.HAROutputMustBeAnAbsolute");
        }

        await using var output = StagedFileOutput.Open(outputPath, overwrite, confirmOverwrite);
        var sessions = await _bridgeClient.SendAsync<ListSessionsRequest, ListSessionsResponse>(
            Operations.ListSessions,
            filters,
            cancellationToken).ConfigureAwait(false);

        await using (var writer = new Utf8JsonWriter(output.Stream))
        {
            writer.WriteStartObject();
            writer.WriteStartObject("log");
            writer.WriteString("version", "1.2");
            writer.WriteStartObject("creator");
            writer.WriteString("name", "fiddler-classic");
            writer.WriteString("version", CreatorVersion);
            writer.WriteEndObject();
            writer.WriteStartArray("entries");

            for (var index = 0; index < sessions.Sessions.Count; index++)
            {
                var summary = sessions.Sessions[index];
                var details = await GetDetails(summary.Id, cancellationToken).ConfigureAwait(false);
                await WriteHarEntryAsync(writer, details, cancellationToken).ConfigureAwait(false);
                await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
            writer.WriteEndObject();
            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        await output.CommitAsync(cancellationToken).ConfigureAwait(false);
        return new ExportResult
        {
            Path = output.ResolvedPath,
            Format = "har",
            SessionCount = sessions.Sessions.Count
        };
    }

    private async Task<SessionDetails> GetDetails(int sessionId, CancellationToken cancellationToken)
    {
        var details = await _bridgeClient.SendAsync<GetSessionDetailsRequest, SessionDetails>(
            Operations.GetSessionDetails,
            new GetSessionDetailsRequest { SessionId = sessionId, IncludeHeaders = true },
            cancellationToken).ConfigureAwait(false);
        if (details?.Summary is null || details.Summary.Id != sessionId)
        {
            throw ResourceErrors.Attach(
                new InvalidDataException(ResourceText.English("HostErrors.ChunkValidation.InvalidBodyChunk")),
                "HostErrors.ChunkValidation.InvalidBodyChunk");
        }

        return details;
    }

    /// <summary>
    /// Copies a complete captured body from bounded bridge chunks to an output stream.
    /// </summary>
    /// <param name="sessionId">The captured session ID.</param>
    /// <param name="direction">The request or response body direction.</param>
    /// <param name="expectedTotalBytes">The body byte count established by session metadata.</param>
    /// <param name="output">The destination stream.</param>
    /// <param name="cancellationToken">Cancels reads and writes.</param>
    private async Task CopyBodyAsync(
        int sessionId,
        string direction,
        long expectedTotalBytes,
        Stream output,
        CancellationToken cancellationToken)
    {
        long offset = 0;
        while (true)
        {
            var chunk = await RequestBodyChunkAsync(sessionId, direction, offset, cancellationToken).ConfigureAwait(false);
            var bytes = ChunkValidation.ValidateBodyChunk(
                chunk,
                sessionId,
                direction,
                offset,
                ProtocolConstants.CliBodyChunkBytes,
                "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty",
                expectedTotalBytes);
            await output.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            offset += bytes.Length;
            if (chunk.EndOfBody)
            {
                return;
            }
        }
    }

    private Task<SessionBodyChunk> RequestBodyChunkAsync(
        int sessionId,
        string direction,
        long offset,
        CancellationToken cancellationToken)
    {
        return _bridgeClient.SendAsync<GetSessionBodyRequest, SessionBodyChunk>(
            Operations.GetSessionBody,
            new GetSessionBodyRequest
            {
                SessionId = sessionId,
                Direction = direction,
                Offset = offset,
                Length = ProtocolConstants.CliBodyChunkBytes
            },
            cancellationToken);
    }

    private async Task WriteRawHttpAsync(SessionDetails details, Stream output, CancellationToken cancellationToken)
    {
        var summary = details.Summary;
        var startLine = $"{summary.Method} {summary.PathAndQuery} {summary.Protocol ?? "HTTP/1.1"}\r\n";
        await WriteUtf8(output, startLine, cancellationToken).ConfigureAwait(false);
        foreach (var header in details.RequestHeaders ?? new List<HeaderDto>())
        {
            await WriteUtf8(output, $"{header.Name}: {header.Value}\r\n", cancellationToken).ConfigureAwait(false);
        }

        await WriteUtf8(output, "\r\n", cancellationToken).ConfigureAwait(false);
        await CopyBodyAsync(summary.Id, BodyDirections.Request, summary.RequestBodyBytes, output, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Streams a POSIX shell-quoted cURL command with <c>--globoff</c>, <c>--path-as-is</c>, and literal <c>--data-raw</c> body chunks,
    /// failing fast on NUL bytes or invalid UTF-8 sequences without buffering the complete body in memory.
    /// </summary>
    /// <param name="details">The session metadata and exact ordered request headers.</param>
    /// <param name="output">The private staged destination stream.</param>
    /// <param name="cancellationToken">Cancels chunk reads and writes.</param>
    private async Task WriteCurlAsync(SessionDetails details, Stream output, CancellationToken cancellationToken)
    {
        ValidateCurlMetadata(details);

        var prefix = new StringBuilder();
        prefix.Append("curl --globoff --path-as-is --request ");
        prefix.Append(ShellQuote(details.Summary.Method));
        foreach (var header in details.RequestHeaders ?? new List<HeaderDto>())
        {
            prefix.Append(" --header ");
            // curl treats 'Name:' as header suppression; a trailing semicolon transmits an empty header value.
            var headerArg = header.Value.Length == 0
                ? $"{header.Name};"
                : $"{header.Name}: {header.Value}";
            prefix.Append(ShellQuote(headerArg));
        }

        await WriteUtf8(output, prefix.ToString(), cancellationToken).ConfigureAwait(false);

        long offset = 0;
        var expectedTotalBytes = details.Summary.RequestBodyBytes;
        var chunk = await RequestBodyChunkAsync(details.Summary.Id, BodyDirections.Request, offset, cancellationToken)
            .ConfigureAwait(false);
        var bytes = ChunkValidation.ValidateBodyChunk(
            chunk,
            details.Summary.Id,
            BodyDirections.Request,
            offset,
            ProtocolConstants.CliBodyChunkBytes,
            "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty",
            expectedTotalBytes);

        if (!(chunk.EndOfBody && bytes.Length == 0))
        {
            await WriteUtf8(output, " --data-raw '", cancellationToken).ConfigureAwait(false);
            var decoder = RequestInput.StrictUtf8.GetDecoder();
            // Chunk validation bounds bytes.Length <= CliBodyChunkBytes; +2 covers any buffered surrogate/code-point across chunks.
            var charBuffer = new char[RequestInput.StrictUtf8.GetMaxCharCount(ProtocolConstants.CliBodyChunkBytes) + 2];

            while (true)
            {
                if (Array.IndexOf(bytes, (byte)0) >= 0)
                {
                    throw BinaryCurlError();
                }

                int decodedChars;
                try
                {
                    decodedChars = decoder.GetChars(bytes, 0, bytes.Length, charBuffer, 0, flush: chunk.EndOfBody);
                }
                catch (DecoderFallbackException)
                {
                    throw BinaryCurlError();
                }

                await WriteShellQuotedChunkAsync(output, charBuffer, decodedChars, cancellationToken).ConfigureAwait(false);
                offset += bytes.Length;
                if (chunk.EndOfBody)
                {
                    break;
                }

                chunk = await RequestBodyChunkAsync(details.Summary.Id, BodyDirections.Request, offset, cancellationToken)
                    .ConfigureAwait(false);
                bytes = ChunkValidation.ValidateBodyChunk(
                    chunk,
                    details.Summary.Id,
                    BodyDirections.Request,
                    offset,
                    ProtocolConstants.CliBodyChunkBytes,
                    "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty",
                    expectedTotalBytes);
            }

            await WriteUtf8(output, "'", cancellationToken).ConfigureAwait(false);
        }

        // Always terminate POSIX shell commands with LF so CRLF never attaches CR to the final URL argument.
        await WriteUtf8(output, " " + ShellQuote(details.Summary.Url) + "\n", cancellationToken)
            .ConfigureAwait(false);
    }

    private static void ValidateCurlMetadata(SessionDetails details)
    {
        var method = details.Summary.Method;
        var url = details.Summary.Url;
        if (!HttpInputValidation.IsMethod(method)
            || string.Equals(method, "CONNECT", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(url)
            || url.StartsWith("-", StringComparison.Ordinal)
            || (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            || ContainsDisallowedCurlUrlChars(url))
        {
            throw CurlMetadataError();
        }

        if (details.RequestHeaders is not null)
        {
            foreach (var header in details.RequestHeaders)
            {
                // curl drops whitespace-only 'Name:  ' headers instead of transmitting them verbatim; require raw-http instead.
                if (!HttpInputValidation.TryValidateHeader(header, out _)
                    || (header.Value.Length > 0 && string.IsNullOrWhiteSpace(header.Value)))
                {
                    throw CurlMetadataError();
                }
            }
        }
    }

    private static bool ContainsDisallowedCurlUrlChars(string value)
    {
        foreach (var ch in value)
        {
            if (ch <= 0x20 || ch == 0x7F || ch == '#')
            {
                return true;
            }
        }

        return false;
    }

    private static InvalidDataException CurlMetadataError()
    {
        return ResourceErrors.Attach(
            new InvalidDataException(ResourceText.English("HostErrors.SessionExportService.BuildCurl.RequestMetadataCannotBeRepresented")),
            "HostErrors.SessionExportService.BuildCurl.RequestMetadataCannotBeRepresented");
    }

    private static async Task WriteShellQuotedChunkAsync(
        Stream output,
        char[] chars,
        int count,
        CancellationToken cancellationToken)
    {
        if (count == 0)
        {
            return;
        }

        var segmentStart = 0;
        for (var index = 0; index < count; index++)
        {
            if (chars[index] != '\'')
            {
                continue;
            }

            if (index > segmentStart)
            {
                await WriteUtf8(output, chars, segmentStart, index - segmentStart, cancellationToken).ConfigureAwait(false);
            }

            await output.WriteAsync(ShellApostropheEscapeBytes, cancellationToken).ConfigureAwait(false);
            segmentStart = index + 1;
        }

        if (segmentStart < count)
        {
            await WriteUtf8(output, chars, segmentStart, count - segmentStart, cancellationToken).ConfigureAwait(false);
        }
    }

    private static InvalidDataException BinaryCurlError()
    {
        return ResourceErrors.Attach(
            new InvalidDataException(ResourceText.English("HostErrors.SessionExportService.BuildCurl.BinaryRequestBodiesCannotBeRepresented")),
            "HostErrors.SessionExportService.BuildCurl.BinaryRequestBodiesCannotBeRepresented");
    }

    /// <summary>
    /// Streams one captured transaction as a HAR 1.2 entry with segmented base64 body encoding.
    /// </summary>
    /// <param name="writer">The UTF-8 JSON writer backed by the staged export stream.</param>
    /// <param name="details">The session metadata and exact ordered headers.</param>
    /// <param name="cancellationToken">Cancels chunk reads and writer flushes.</param>
    private async Task WriteHarEntryAsync(
        Utf8JsonWriter writer,
        SessionDetails details,
        CancellationToken cancellationToken)
    {
        var summary = details.Summary;
        var uri = Uri.TryCreate(summary.Url, UriKind.Absolute, out var parsedUri) ? parsedUri : null;

        writer.WriteStartObject();
        writer.WriteString("startedDateTime", summary.StartedAtUtc ?? DateTime.UnixEpoch.ToString("O"));
        writer.WriteNumber("time", summary.DurationMilliseconds ?? 0);

        writer.WriteStartObject("request");
        writer.WriteString("method", summary.Method);
        writer.WriteString("url", summary.Url);
        writer.WriteString("httpVersion", summary.Protocol ?? "HTTP/1.1");
        // Emit required HAR 1.2 cookies array without re-parsing Cookie headers; exact headers stay in headers[].
        writer.WriteStartArray("cookies");
        writer.WriteEndArray();
        WriteHarHeaders(writer, details.RequestHeaders);
        WriteHarQueryString(writer, uri);

        var firstRequestChunk = await RequestBodyChunkAsync(summary.Id, BodyDirections.Request, 0, cancellationToken)
            .ConfigureAwait(false);
        var firstRequestBytes = ChunkValidation.ValidateBodyChunk(
            firstRequestChunk,
            summary.Id,
            BodyDirections.Request,
            0,
            ProtocolConstants.CliBodyChunkBytes,
            "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty",
            summary.RequestBodyBytes);
        long requestBodySize;
        if (firstRequestChunk.EndOfBody && firstRequestBytes.Length == 0)
        {
            // HAR 1.2 marks postData optional and expects an object when present; omit for empty bodies.
            requestBodySize = 0;
        }
        else
        {
            writer.WriteStartObject("postData");
            writer.WriteString("mimeType", HeaderValue(details.RequestHeaders, "Content-Type") ?? "application/octet-stream");
            writer.WritePropertyName("text");
            requestBodySize = await WriteStreamedBase64BodyAsync(
                writer,
                summary.Id,
                BodyDirections.Request,
                firstRequestChunk,
                firstRequestBytes,
                cancellationToken).ConfigureAwait(false);
            writer.WriteString("encoding", "base64");
            writer.WriteEndObject();
        }

        writer.WriteNumber("headersSize", -1);
        writer.WriteNumber("bodySize", requestBodySize);
        writer.WriteEndObject();

        writer.WriteStartObject("response");
        writer.WriteNumber("status", summary.StatusCode ?? 0);
        writer.WriteString("statusText", summary.StatusDescription ?? string.Empty);
        writer.WriteString("httpVersion", summary.Protocol ?? "HTTP/1.1");
        // Emit required HAR 1.2 cookies array without re-parsing Set-Cookie headers; exact headers stay in headers[].
        writer.WriteStartArray("cookies");
        writer.WriteEndArray();
        WriteHarHeaders(writer, details.ResponseHeaders);

        var firstResponseChunk = await RequestBodyChunkAsync(summary.Id, BodyDirections.Response, 0, cancellationToken)
            .ConfigureAwait(false);
        var firstResponseBytes = ChunkValidation.ValidateBodyChunk(
            firstResponseChunk,
            summary.Id,
            BodyDirections.Response,
            0,
            ProtocolConstants.CliBodyChunkBytes,
            "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty",
            summary.ResponseBodyBytes);
        writer.WriteStartObject("content");
        writer.WriteString("mimeType", summary.ContentType ?? "application/octet-stream");
        writer.WritePropertyName("text");
        var responseBodySize = await WriteStreamedBase64BodyAsync(
            writer,
            summary.Id,
            BodyDirections.Response,
            firstResponseChunk,
            firstResponseBytes,
            cancellationToken).ConfigureAwait(false);
        writer.WriteString("encoding", "base64");
        writer.WriteNumber("size", responseBodySize);
        writer.WriteEndObject();

        writer.WriteString("redirectURL", HeaderValue(details.ResponseHeaders, "Location") ?? string.Empty);
        writer.WriteNumber("headersSize", -1);
        writer.WriteNumber("bodySize", responseBodySize);
        writer.WriteEndObject();

        writer.WriteStartObject("cache");
        writer.WriteEndObject();

        writer.WriteStartObject("timings");
        writer.WriteNumber("send", 0);
        writer.WriteNumber("wait", summary.DurationMilliseconds ?? 0);
        writer.WriteNumber("receive", 0);
        writer.WriteEndObject();

        writer.WriteEndObject();
    }

    /// <summary>
    /// Encodes a validated initial chunk and any subsequent chunks as one JSON base64 string without buffering the full body.
    /// </summary>
    private async Task<long> WriteStreamedBase64BodyAsync(
        Utf8JsonWriter writer,
        int sessionId,
        string direction,
        SessionBodyChunk initialChunk,
        byte[] initialBytes,
        CancellationToken cancellationToken)
    {
        var chunk = initialChunk;
        var bytes = initialBytes;
        var expectedTotalBytes = initialChunk.TotalBytes;
        long totalBytes = bytes.Length;

        writer.WriteBase64StringSegment(bytes, chunk.EndOfBody);
        await writer.FlushAsync(cancellationToken).ConfigureAwait(false);

        while (!chunk.EndOfBody)
        {
            chunk = await RequestBodyChunkAsync(sessionId, direction, totalBytes, cancellationToken)
                .ConfigureAwait(false);
            bytes = ChunkValidation.ValidateBodyChunk(
                chunk,
                sessionId,
                direction,
                totalBytes,
                ProtocolConstants.CliBodyChunkBytes,
                "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty",
                expectedTotalBytes);
            totalBytes += bytes.Length;
            writer.WriteBase64StringSegment(bytes, chunk.EndOfBody);
            await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        return totalBytes;
    }

    private static void WriteHarHeaders(Utf8JsonWriter writer, IEnumerable<HeaderDto>? headers)
    {
        writer.WriteStartArray("headers");
        if (headers is not null)
        {
            foreach (var header in headers)
            {
                writer.WriteStartObject();
                writer.WriteString("name", header.Name);
                writer.WriteString("value", header.Value);
                writer.WriteEndObject();
            }
        }

        writer.WriteEndArray();
    }

    private static void WriteHarQueryString(Utf8JsonWriter writer, Uri? uri)
    {
        writer.WriteStartArray("queryString");
        if (uri is not null)
        {
            // Strip only the single leading query delimiter so a literal '?' starting the first parameter name survives.
            var rawQuery = uri.Query;
            if (rawQuery.Length > 0 && rawQuery[0] == '?')
            {
                rawQuery = rawQuery[1..];
            }

            foreach (var part in rawQuery.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var pair = part.Split(new[] { '=' }, 2);
                writer.WriteStartObject();
                writer.WriteString("name", Uri.UnescapeDataString(pair[0]));
                writer.WriteString("value", pair.Length == 2 ? Uri.UnescapeDataString(pair[1]) : string.Empty);
                writer.WriteEndObject();
            }
        }

        writer.WriteEndArray();
    }

    private static string? HeaderValue(IEnumerable<HeaderDto>? headers, string name)
    {
        return headers?.FirstOrDefault(header => string.Equals(header.Name, name, StringComparison.OrdinalIgnoreCase))?.Value;
    }

    private static string ShellQuote(string value)
    {
        return "'" + value.Replace("'", "'\"'\"'") + "'";
    }

    private static Task WriteUtf8(Stream output, string value, CancellationToken cancellationToken)
    {
        return output.WriteAsync(Utf8NoBom.GetBytes(value), cancellationToken).AsTask();
    }

    private static Task WriteUtf8(Stream output, char[] chars, int index, int count, CancellationToken cancellationToken)
    {
        return output.WriteAsync(Utf8NoBom.GetBytes(chars, index, count), cancellationToken).AsTask();
    }
    private static string ResolveCreatorVersion()
    {
        var assembly = typeof(SessionExportService).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plusIndex = informational.IndexOf('+');
            return plusIndex > 0 ? informational[..plusIndex] : informational;
        }

        return assembly.GetName().Version?.ToString() ?? "0.0.0";
    }
}

internal sealed class ExportResult
{
    public string Path { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public int SessionCount { get; set; }
}
