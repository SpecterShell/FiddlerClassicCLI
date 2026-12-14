// Validates and converts CLI and MCP request headers, bodies, and wait parameters into bridge inputs.
using System.Buffers.Text;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Mcp;

internal static partial class RequestInput
{
    internal static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// Parses repeated CLI-style headers while rejecting malformed names and line-break injection.
    /// </summary>
    /// <param name="values">The raw <c>Name: value</c> inputs in caller order.</param>
    public static List<HeaderDto> ParseHeaders(IEnumerable<string> values)
    {
        var headers = new List<HeaderDto>();
        var position = 0;
        foreach (var value in values)
        {
            position++;
            if (value.Contains('\r') || value.Contains('\n'))
            {
                throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.RequestInput.ParseHeaders.HeaderValuesCannotContainCROr")), "HostErrors.RequestInput.ParseHeaders.HeaderValuesCannotContainCROr");
            }

            var separator = value.IndexOf(':');
            if (separator <= 0)
            {
                // Report only the 1-based position so malformed credential headers are never echoed into diagnostics.
                throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.RequestInput.ParseHeaders.HeaderMustUseTheFormatName", position)), "HostErrors.RequestInput.ParseHeaders.HeaderMustUseTheFormatName", position);
            }

            var name = value[..separator].Trim();
            var headerValue = value[(separator + 1)..].TrimStart();
            if (!HeaderNamePattern().IsMatch(name))
            {
                throw ResourceErrors.Attach(new ArgumentException(ResourceText.English("HostErrors.RequestInput.ParseHeaders.HeaderNameIsInvalid", position)), "HostErrors.RequestInput.ParseHeaders.HeaderNameIsInvalid", position);
            }

            headers.Add(new HeaderDto { Name = name, Value = headerValue });
        }

        return headers;
    }

    /// <summary>
    /// Encodes a UTF-8 text body to base64 after verifying the UTF-8 byte count stays within the compose limit.
    /// </summary>
    /// <param name="body">The UTF-8 text body to encode.</param>
    /// <param name="sizeErrorKey">The localization key used if the encoded UTF-8 byte length exceeds the limit.</param>
    public static string EncodeTextBody(
        string body,
        string sizeErrorKey = "HostErrors.RequestInput.ValidateBody.TheRequestBodyCannotExceedBytes")
    {
        if (body.Length == 0)
        {
            return string.Empty;
        }

        var byteCount = Encoding.UTF8.GetByteCount(body);
        if (byteCount > ProtocolConstants.MaxComposeBodyBytes)
        {
            throw ResourceErrors.Attach(
                new ArgumentException(ResourceText.English(sizeErrorKey, ProtocolConstants.MaxComposeBodyBytes), nameof(body)),
                sizeErrorKey,
                ProtocolConstants.MaxComposeBodyBytes);
        }

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(body));
    }

    /// <summary>
    /// Reads a raw body file through one open handle without exceeding the compose size limit.
    /// </summary>
    /// <param name="bodyFile">The caller-supplied file path.</param>
    /// <param name="notFoundKey">The localization key used when the file does not exist.</param>
    /// <param name="sizeErrorKey">The localization key used when the file exceeds the compose size limit.</param>
    public static string ReadBodyFileAsBase64(string bodyFile, string notFoundKey, string sizeErrorKey)
    {
        var fullPath = Path.GetFullPath(bodyFile);
        FileStream stream;
        try
        {
            stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            throw ResourceErrors.Attach(
                new FileNotFoundException(ResourceText.English(notFoundKey), fullPath, exception),
                notFoundKey);
        }

        using (stream)
        {
            if (stream.CanSeek && stream.Length > ProtocolConstants.MaxComposeBodyBytes)
            {
                throw ResourceErrors.Attach(
                    new ArgumentException(ResourceText.English(sizeErrorKey, ProtocolConstants.MaxComposeBodyBytes), nameof(bodyFile)),
                    sizeErrorKey,
                    ProtocolConstants.MaxComposeBodyBytes);
            }

            var initialCapacity = stream.CanSeek && stream.Length > 0
                ? (int)Math.Min(stream.Length, ProtocolConstants.MaxComposeBodyBytes)
                : 0;
            using var buffer = new MemoryStream(initialCapacity);
            var chunk = new byte[Math.Min(64 * 1024, ProtocolConstants.MaxComposeBodyBytes)];
            int read;
            while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
            {
                if (buffer.Length + read > ProtocolConstants.MaxComposeBodyBytes)
                {
                    throw ResourceErrors.Attach(
                        new ArgumentException(ResourceText.English(sizeErrorKey, ProtocolConstants.MaxComposeBodyBytes), nameof(bodyFile)),
                        sizeErrorKey,
                        ProtocolConstants.MaxComposeBodyBytes);
                }

                buffer.Write(chunk, 0, read);
            }

            return buffer.Length == 0
                ? string.Empty
                : Convert.ToBase64String(buffer.GetBuffer(), 0, (int)buffer.Length);
        }
    }

    /// <summary>
    /// Verifies an optional body is valid base64 and within the compose size limit without allocating a decoded buffer.
    /// </summary>
    /// <param name="bodyBase64">The optional base64-encoded request body.</param>
    public static void ValidateBody(string? bodyBase64)
    {
        if (bodyBase64 is null)
        {
            return;
        }

        if (!Base64.IsValid(bodyBase64.AsSpan(), out var decodedLength))
        {
            throw ResourceErrors.Attach(
                new ArgumentException(ResourceText.English("HostErrors.RequestInput.ValidateBody.TheRequestBodyIsNotValid"), nameof(bodyBase64)),
                "HostErrors.RequestInput.ValidateBody.TheRequestBodyIsNotValid");
        }

        if (decodedLength > ProtocolConstants.MaxComposeBodyBytes)
        {
            throw ResourceErrors.Attach(
                new ArgumentException(ResourceText.English("HostErrors.RequestInput.ValidateBody.TheRequestBodyCannotExceedBytes", ProtocolConstants.MaxComposeBodyBytes), nameof(bodyBase64)),
                "HostErrors.RequestInput.ValidateBody.TheRequestBodyCannotExceedBytes",
                ProtocolConstants.MaxComposeBodyBytes);
        }
    }

    /// <summary>
    /// Validates a bounded wait duration before dispatching any network-affecting operation.
    /// </summary>
    /// <param name="timeoutMilliseconds">The requested wait duration in milliseconds.</param>
    /// <param name="parameterName">The public argument name for diagnostic attribution.</param>
    public static void ValidateWaitTimeout(int timeoutMilliseconds, string parameterName = "timeoutMs")
    {
        if (timeoutMilliseconds < 1 || timeoutMilliseconds > ProtocolConstants.MaxWaitMilliseconds)
        {
            throw ResourceErrors.Attach(
                new ArgumentOutOfRangeException(
                    parameterName,
                    ResourceText.English("Mcp.WaitTimeoutBounds", ProtocolConstants.MaxWaitMilliseconds)),
                "Mcp.WaitTimeoutBounds",
                ProtocolConstants.MaxWaitMilliseconds);
        }
    }

    /// <summary>
    /// Waits for the first completed session after the baseline matching a queued operation's exact normalized URL
    /// within a monotonic deadline. Uses bridge-side <see cref="ListSessionsRequest.UrlExact"/> filtering so higher-ID
    /// prefix collisions never advance past lower-ID pending targets, and falls back to bounded baseline-preserving
    /// list inspection if a peer ignores <see cref="ListSessionsRequest.UrlExact"/>.
    /// </summary>
    /// <param name="bridgeClient">The bridge client used to poll completion events.</param>
    /// <param name="queued">The accepted queue response returned by Fiddler.</param>
    /// <param name="wait">Whether the caller requested completion correlation.</param>
    /// <param name="timeoutMilliseconds">The validated bounded wait duration in milliseconds.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    public static async Task<(bool TimedOut, SessionSummary? Session)> WaitForQueuedRequestAsync(
        IBridgeClient bridgeClient,
        QueuedResponse queued,
        bool wait,
        int timeoutMilliseconds,
        CancellationToken cancellationToken)
    {
        if (!wait)
        {
            return (false, null);
        }

        var expectedUrl = HttpInputValidation.NormalizeHttpUrl(queued.ExpectedUrl);
        var stopwatch = Stopwatch.StartNew();
        var timeout = TimeSpan.FromMilliseconds(timeoutMilliseconds);

        var response = await bridgeClient.SendAsync<WaitForSessionRequest, WaitForSessionResponse>(
            Operations.WaitForSession,
            new WaitForSessionRequest
            {
                AfterId = queued.BaselineSessionId,
                TimeoutMilliseconds = timeoutMilliseconds,
                Filters = new ListSessionsRequest
                {
                    Method = queued.ExpectedMethod,
                    UrlExact = expectedUrl
                }
            },
            cancellationToken).ConfigureAwait(false);
        if (!response.Matched || response.Session is null)
        {
            return (true, null);
        }

        if (HttpInputValidation.UrlsMatchExact(response.Session.Url, expectedUrl))
        {
            return (false, response.Session);
        }

        // Fallback for a peer that ignored UrlExact: retain the original baseline on every pass,
        // paginate within each pass using ID bounds, and enforce the remaining deadline before every IPC call.
        if (queued.BaselineSessionId == int.MaxValue)
        {
            return (true, null);
        }

        while (true)
        {
            if (timeout - stopwatch.Elapsed <= TimeSpan.Zero)
            {
                return (true, null);
            }

            var pageMinId = queued.BaselineSessionId + 1;
            while (true)
            {
                if (timeout - stopwatch.Elapsed <= TimeSpan.Zero)
                {
                    return (true, null);
                }

                var listed = await bridgeClient.SendAsync<ListSessionsRequest, ListSessionsResponse>(
                    Operations.ListSessions,
                    new ListSessionsRequest
                    {
                        MinId = pageMinId,
                        Method = queued.ExpectedMethod,
                        UrlExact = expectedUrl,
                        Limit = ProtocolConstants.MaxSessionLimit,
                        NewestFirst = false
                    },
                    cancellationToken).ConfigureAwait(false);

                SessionSummary? exactMatch = null;
                var highestReturnedId = pageMinId - 1;
                var returnedCount = listed.Sessions?.Count ?? 0;
                if (listed.Sessions is not null)
                {
                    foreach (var candidate in listed.Sessions)
                    {
                        if (candidate is null)
                        {
                            continue;
                        }

                        if (candidate.Id > highestReturnedId)
                        {
                            highestReturnedId = candidate.Id;
                        }

                        if (candidate.IsComplete
                            && candidate.Id > queued.BaselineSessionId
                            && HttpInputValidation.UrlsMatchExact(candidate.Url, expectedUrl)
                            && (exactMatch is null || candidate.Id < exactMatch.Id))
                        {
                            exactMatch = candidate;
                        }
                    }
                }

                if (exactMatch is not null)
                {
                    return (false, exactMatch);
                }

                if (returnedCount == 0
                    || listed.TotalMatched <= returnedCount
                    || highestReturnedId < pageMinId
                    || highestReturnedId == int.MaxValue)
                {
                    break;
                }

                pageMinId = highestReturnedId + 1;
            }

            var remaining = timeout - stopwatch.Elapsed;
            if (remaining <= TimeSpan.Zero)
            {
                return (true, null);
            }

            var delayMs = Math.Min(50, Math.Max(1, (int)Math.Ceiling(remaining.TotalMilliseconds)));
            await Task.Delay(delayMs, cancellationToken).ConfigureAwait(false);
        }
    }

    internal static bool UrlsMatchExact(string? capturedUrl, string? expectedUrl)
        => HttpInputValidation.UrlsMatchExact(capturedUrl, expectedUrl);

    [GeneratedRegex("^[!#$%&'*+.^_`|~0-9A-Za-z-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex HeaderNamePattern();
}
