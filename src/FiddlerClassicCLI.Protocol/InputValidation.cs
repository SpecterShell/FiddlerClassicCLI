// Validates archive paths, headers, URLs, bodies, and composed raw requests.
using System.Text;
using FiddlerClassicCLI.Localization;
using System.Text.RegularExpressions;

namespace FiddlerClassicCLI.Protocol;

public static class ArchivePaths
{
    /// <summary>
    /// Validates and normalizes an absolute SAZ path without changing the filesystem.
    /// </summary>
    /// <param name="path">The user-supplied archive path.</param>
    /// <param name="mustExist">Whether the archive file itself must already exist.</param>
    /// <param name="validatedPath">Receives the normalized absolute path on success.</param>
    /// <param name="errorCode">Receives a stable protocol error code on failure.</param>
    /// <param name="errorMessage">Receives an actionable validation message on failure.</param>
    public static bool TryValidate(
        string? path,
        bool mustExist,
        out string validatedPath,
        out string errorCode,
        out string errorMessage, BridgeError? failure = null)
    {
        return QualifiedFilePathValidator.TryValidate(
            path,
            mustExist,
            ".saz",
            absoluteKey: "Validation.ArchiveAbsolute",
            invalidKey: "Validation.ArchiveInvalid",
            extensionKey: "Validation.ArchiveExtension",
            notFoundKey: "Validation.ArchiveNotFound",
            directoryNotFoundKey: "Validation.ArchiveDirectoryNotFound",
            out validatedPath,
            out errorCode,
            out errorMessage,
            failure);
    }
}

public static class AutoResponderPaths
{
    /// <summary>
    /// Validates and normalizes an absolute FARX path without changing the filesystem.
    /// </summary>
    /// <param name="path">The user-supplied rule file path.</param>
    /// <param name="mustExist">Whether the rule file itself must already exist.</param>
    /// <param name="validatedPath">Receives the normalized absolute path on success.</param>
    /// <param name="errorCode">Receives a stable protocol error code on failure.</param>
    /// <param name="errorMessage">Receives an actionable validation message on failure.</param>
    public static bool TryValidate(
        string? path,
        bool mustExist,
        out string validatedPath,
        out string errorCode,
        out string errorMessage, BridgeError? failure = null)
    {
        return QualifiedFilePathValidator.TryValidate(
            path,
            mustExist,
            ".farx",
            absoluteKey: "Validation.RulesAbsolute",
            invalidKey: "Validation.RulesInvalid",
            extensionKey: "Validation.RulesExtension",
            notFoundKey: "Validation.RulesNotFound",
            directoryNotFoundKey: "Validation.RulesDirectoryNotFound",
            out validatedPath,
            out errorCode,
            out errorMessage,
            failure);
    }
}

internal static class QualifiedFilePathValidator
{
    internal static bool TryValidate(
        string? path,
        bool mustExist,
        string expectedExtension,
        string absoluteKey,
        string invalidKey,
        string extensionKey,
        string notFoundKey,
        string directoryNotFoundKey,
        out string validatedPath,
        out string errorCode,
        out string errorMessage,
        BridgeError? failure)
    {
        validatedPath = string.Empty;
        errorCode = string.Empty;
        errorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(path) || !PathQualification.IsFullyQualified(path))
        {
            return Fail(ErrorCodes.InvalidRequest, absoluteKey, failure, out errorCode, out errorMessage);
        }

        try
        {
            validatedPath = Path.GetFullPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException || exception is NotSupportedException || exception is PathTooLongException)
        {
            return Fail(ErrorCodes.InvalidRequest, invalidKey, failure, out errorCode, out errorMessage);
        }

        if (!string.Equals(Path.GetExtension(validatedPath), expectedExtension, StringComparison.OrdinalIgnoreCase))
        {
            return Fail(ErrorCodes.InvalidRequest, extensionKey, failure, out errorCode, out errorMessage);
        }

        if (mustExist && !File.Exists(validatedPath))
        {
            return Fail(ErrorCodes.NotFound, notFoundKey, failure, out errorCode, out errorMessage, validatedPath);
        }

        var directory = Path.GetDirectoryName(validatedPath);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
        {
            return Fail(ErrorCodes.NotFound, directoryNotFoundKey, failure, out errorCode, out errorMessage, directory);
        }

        return true;
    }

    private static bool Fail(string code, string key, BridgeError? failure, out string errorCode, out string errorMessage, params object?[] args)
    {
        errorCode = code;
        errorMessage = ValidationFailure.Message(failure, key, args);
        if (failure is not null) failure.Code = code;
        return false;
    }
}

public static class HttpInputValidation
{
    // Use \A and \z so trailing newlines never satisfy whole-token validation.
    private static readonly Regex HttpTokenPattern = new Regex(
        @"\A[!#$%&'*+.^_`|~0-9A-Za-z-]+\z",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// Validates an HTTP method token.
    /// </summary>
    /// <param name="method">The method token to validate.</param>
    public static bool IsMethod(string? method)
    {
        return !string.IsNullOrWhiteSpace(method) && HttpTokenPattern.IsMatch(method);
    }

    /// <summary>
    /// Validates an absolute HTTP or HTTPS URL without control characters, embedded userinfo, or fragments.
    /// </summary>
    /// <param name="url">The URL to validate.</param>
    public static bool IsHttpUrl(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return false;
        }

        for (var index = 0; index < url!.Length; index++)
        {
            var character = url[index];
            if (character < 0x20 || character == 0x7F || character == '#')
            {
                return false;
            }
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && string.IsNullOrEmpty(uri.UserInfo)
            && string.IsNullOrEmpty(uri.Fragment);
    }

    /// <summary>
    /// Normalizes only the scheme, host, and default port of an HTTP or HTTPS URL while preserving
    /// raw path dot-segments, percent-encoding, and query strings verbatim.
    /// </summary>
    /// <param name="url">The candidate URL.</param>
    public static string? NormalizeHttpUrl(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return url;
        }

        return TryNormalizeAuthorityAndRawTarget(url!, out var normalized)
            ? normalized
            : url;
    }

    /// <summary>
    /// Compares a captured URL against an expected queued URL by normalizing only scheme, host, and default port
    /// while requiring ordinal equality of the raw path and query (distinguishing dot segments and percent-encoding).
    /// </summary>
    /// <param name="capturedUrl">The URL recorded on a captured Fiddler session.</param>
    /// <param name="expectedUrl">The expected URL from a queued replay or compose operation.</param>
    public static bool UrlsMatchExact(string? capturedUrl, string? expectedUrl)
    {
        if (string.IsNullOrEmpty(expectedUrl))
        {
            return true;
        }

        if (string.IsNullOrEmpty(capturedUrl))
        {
            return false;
        }

        if (string.Equals(capturedUrl, expectedUrl, StringComparison.Ordinal))
        {
            return true;
        }

        if (TryNormalizeAuthorityAndRawTarget(capturedUrl!, out var normalizedCaptured)
            && TryNormalizeAuthorityAndRawTarget(expectedUrl!, out var normalizedExpected))
        {
            return string.Equals(normalizedCaptured, normalizedExpected, StringComparison.Ordinal);
        }

        return false;
    }

    private static bool TryNormalizeAuthorityAndRawTarget(string url, out string normalized)
    {
        normalized = string.Empty;
        var schemeEnd = url.IndexOf("://", StringComparison.Ordinal);
        if (schemeEnd <= 0)
        {
            return false;
        }

        var scheme = url.Substring(0, schemeEnd);
        if (!string.Equals(scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var authorityStart = schemeEnd + 3;
        var targetStart = url.IndexOfAny(new[] { '/', '?', '#' }, authorityStart);
        string authorityPart;
        string rawTarget;
        if (targetStart < 0)
        {
            authorityPart = url.Substring(authorityStart);
            rawTarget = "/";
        }
        else
        {
            authorityPart = url.Substring(authorityStart, targetStart - authorityStart);
            var fragmentStart = url.IndexOf('#', targetStart);
            var targetEnd = fragmentStart >= 0 ? fragmentStart : url.Length;
            var targetLength = targetEnd - targetStart;
            if (targetLength <= 0)
            {
                rawTarget = "/";
            }
            else if (url[targetStart] == '?')
            {
                rawTarget = "/" + url.Substring(targetStart, targetLength);
            }
            else
            {
                rawTarget = url.Substring(targetStart, targetLength);
            }
        }

        if (string.IsNullOrEmpty(authorityPart))
        {
            return false;
        }

        if (!Uri.TryCreate(scheme + "://" + authorityPart + "/", UriKind.Absolute, out var authorityUri))
        {
            return false;
        }

        normalized = authorityUri.GetLeftPart(UriPartial.Authority) + rawTarget;
        return true;
    }

    /// <summary>
    /// Validates one exact header name and value pair.
    /// </summary>
    /// <param name="header">The header pair to validate.</param>
    /// <param name="errorMessage">Receives a validation error on failure.</param>
    public static bool TryValidateHeader(HeaderDto? header, out string errorMessage, BridgeError? failure = null)
    {
        if (header == null || string.IsNullOrWhiteSpace(header.Name) || !HttpTokenPattern.IsMatch(header.Name))
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.HeaderName", header?.Name);
            return false;
        }

        if (header.Value == null || header.Value.IndexOfAny(new[] { '\r', '\n' }) >= 0)
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.HeaderLineBreak", header.Name);
            return false;
        }

        if (ContainsDisallowedControlCharacter(header.Value))
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.HeaderControlChar", header.Name);
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// Checks for ASCII control characters disallowed in HTTP field values while preserving horizontal tabs.
    /// </summary>
    /// <param name="value">The header value to inspect.</param>
    private static bool ContainsDisallowedControlCharacter(string value)
    {
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character == 0x7F || (character < 0x20 && character != '\t'))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Validates one header name used for removal.
    /// </summary>
    /// <param name="name">The header name to validate.</param>
    public static bool IsHeaderName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name) && HttpTokenPattern.IsMatch(name);
    }

    /// <summary>
    /// Decodes a bounded optional base64 body, preserving null as "not supplied."
    /// </summary>
    /// <param name="bodyBase64">The optional encoded body.</param>
    /// <param name="body">Receives decoded bytes when supplied.</param>
    /// <param name="errorMessage">Receives a validation error on failure.</param>
    public static bool TryDecodeBody(string? bodyBase64, out byte[]? body, out string errorMessage, BridgeError? failure = null)
    {
        body = null;
        errorMessage = string.Empty;
        if (bodyBase64 == null)
        {
            return true;
        }

        if (!TryValidateBase64Payload(bodyBase64, out var estimatedBytes))
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.BodyBase64");
            return false;
        }

        if (estimatedBytes > ProtocolConstants.MaxComposeBodyBytes)
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.BodyLimit", ProtocolConstants.MaxComposeBodyBytes);
            return false;
        }

        try
        {
            body = Convert.FromBase64String(bodyBase64);
        }
        catch (FormatException)
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.BodyBase64");
            return false;
        }

        if (body.Length > ProtocolConstants.MaxComposeBodyBytes)
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.BodyLimit", ProtocolConstants.MaxComposeBodyBytes);
            body = null;
            return false;
        }

        return true;
    }

    /// <summary>
    /// Validates whitespace-tolerant Base64 syntax and computes exact decoded byte length without allocating.
    /// </summary>
    /// <param name="value">The Base64 string to inspect.</param>
    /// <param name="decodedLength">Receives the exact decoded byte count when syntax is valid.</param>
    internal static bool TryValidateBase64Payload(string value, out long decodedLength)
    {
        decodedLength = 0;
        long nonWhitespace = 0;
        var padding = 0;
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character == ' ' || character == '\t' || character == '\r' || character == '\n')
            {
                continue;
            }

            if (character == '=')
            {
                padding++;
                nonWhitespace++;
                if (padding > 2)
                {
                    return false;
                }

                continue;
            }

            if (padding > 0)
            {
                return false;
            }

            var isBase64 = (character >= 'A' && character <= 'Z')
                || (character >= 'a' && character <= 'z')
                || (character >= '0' && character <= '9')
                || character == '+'
                || character == '/';
            if (!isBase64)
            {
                return false;
            }

            nonWhitespace++;
        }

        if (nonWhitespace % 4 != 0)
        {
            return false;
        }

        if (nonWhitespace == 0)
        {
            return true;
        }

        decodedLength = ((nonWhitespace / 4) * 3) - padding;
        return decodedLength >= 0;
    }
}

public static class RawRequestBuilder
{
    /// <summary>
    /// Validates a composed request and builds the raw request format accepted by Fiddler.
    /// </summary>
    /// <param name="request">The method, URL, headers, and optional base64 body to compose.</param>
    /// <param name="rawRequest">Receives the complete raw request on success.</param>
    /// <param name="errorMessage">Receives a validation error on failure.</param>
    public static bool TryBuild(
        SendRequestRequest request,
        out string rawRequest,
        out string errorMessage, BridgeError? failure = null)
    {
        rawRequest = string.Empty;
        errorMessage = string.Empty;

        if (request == null)
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.RequestRequired");
            return false;
        }

        if (!HttpInputValidation.IsMethod(request.Method))
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.RequestMethod");
            return false;
        }

        if (!HttpInputValidation.IsHttpUrl(request.Url) || !Uri.TryCreate(request.Url, UriKind.Absolute, out var uri))
        {
            errorMessage = ValidationFailure.Message(failure, "Validation.RequestUrl");
            return false;
        }

        var headers = request.Headers ?? new List<HeaderDto>();
        foreach (var header in headers)
        {
            if (!HttpInputValidation.TryValidateHeader(header, out errorMessage, failure))
            {
                return false;
            }

            if (string.Equals(header.Name, "Fiddler-Encoding", StringComparison.OrdinalIgnoreCase))
            {
                errorMessage = ValidationFailure.Message(failure, "Validation.ReservedEncoding");
                return false;
            }
        }

        byte[] body;
        if (request.BodyBase64 == null)
        {
            body = Array.Empty<byte>();
        }
        else
        {
            if (!HttpInputValidation.TryValidateBase64Payload(request.BodyBase64, out var estimatedBytes))
            {
                errorMessage = ValidationFailure.Message(failure, "Validation.RequestBase64");
                return false;
            }

            if (estimatedBytes > ProtocolConstants.MaxComposeBodyBytes)
            {
                errorMessage = ValidationFailure.Message(failure, "Validation.RequestLimit", ProtocolConstants.MaxComposeBodyBytes);
                return false;
            }

            try
            {
                body = Convert.FromBase64String(request.BodyBase64);
            }
            catch (FormatException)
            {
                errorMessage = ValidationFailure.Message(failure, "Validation.RequestBase64");
                return false;
            }

            if (body.Length > ProtocolConstants.MaxComposeBodyBytes)
            {
                errorMessage = ValidationFailure.Message(failure, "Validation.RequestLimit", ProtocolConstants.MaxComposeBodyBytes);
                return false;
            }
        }

        var builder = new StringBuilder();
        builder.Append(request.Method.ToUpperInvariant())
            .Append(' ')
            .Append(uri.GetLeftPart(UriPartial.Query))
            .Append(" HTTP/1.1\r\n");

        if (!headers.Any(header => string.Equals(header.Name, "Host", StringComparison.OrdinalIgnoreCase)))
        {
            builder.Append("Host: ").Append(uri.Authority).Append("\r\n");
        }

        foreach (var header in headers)
        {
            builder.Append(header.Name).Append(": ").Append(header.Value).Append("\r\n");
        }

        if (request.BodyBase64 != null)
        {
            if (!headers.Any(header => string.Equals(header.Name, "Content-Length", StringComparison.OrdinalIgnoreCase)))
            {
                builder.Append("Content-Length: ").Append(body.Length).Append("\r\n");
            }

            builder.Append("Fiddler-Encoding: base64\r\n");
        }

        builder.Append("\r\n");
        if (request.BodyBase64 != null)
        {
            builder.Append(Convert.ToBase64String(body));
        }

        rawRequest = builder.ToString();
        return true;
    }
}

// Checks full path qualification identically across net48 and net10.0 so drive-relative paths fail before normalization.
internal static class PathQualification
{
    internal static bool IsFullyQualified(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }
#if !NETFRAMEWORK
        return Path.IsPathFullyQualified(path);
#else
        var value = path!;
        if (value.Length < 2)
        {
            return false;
        }

        var first = value[0];
        var second = value[1];
        if (second == ':')
        {
            return ((first >= 'A' && first <= 'Z') || (first >= 'a' && first <= 'z'))
                && value.Length >= 3
                && (value[2] == '\\' || value[2] == '/');
        }

        return (first == '\\' || first == '/') && (second == '\\' || second == '/');
#endif
    }
}

// Records stable message identity while retaining the existing English validation result.
internal static class ValidationFailure
{
    internal static string Message(BridgeError? failure, string key, params object?[] args)
    {
        var message = ResourceText.English(key, args);
        if (failure is not null)
        {
            failure.Code = ErrorCodes.InvalidRequest;
            failure.Message = message;
            ResourceErrors.Apply(failure, key, args);
        }
        return message;
    }
}
