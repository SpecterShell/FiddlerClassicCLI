// Applies stage-checked breakpoint mutations, evaluates session filters, projects DTOs, and validates inputs.
using System.Globalization;
using Fiddler;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BreakpointController
{
    private static void ApplyUpdate(PendingEntry entry, UpdateBreakpointRequest request, byte[]? body)
    {
        var requestStage = string.Equals(entry.Stage, BreakpointStages.Request, StringComparison.Ordinal);
        if (requestStage)
        {
            // Every request-stage mutation (method, URL, headers, or body fixups) relies on native RequestHeaders.
            var requestHeaders = entry.Session.RequestHeaders
                ?? throw ResourceErrors.Attach(
                    new BridgeOperationException(ErrorCodes.Conflict, ResourceText.English("BridgeErrors.BreakpointController.ApplyUpdate.RequestHeadersUnavailable")),
                    "BridgeErrors.BreakpointController.ApplyUpdate.RequestHeadersUnavailable");

            if (request.Method != null)
            {
                entry.Session.RequestMethod = request.Method;
            }

            if (request.Url != null)
            {
                entry.Session.FullUrl = request.Url;
            }

            if (request.SetHeaders.Count > 0 || request.RemoveHeaders.Length > 0)
            {
                ApplyHeaders(requestHeaders, request.SetHeaders, request.RemoveHeaders);
            }

            if (body != null)
            {
                entry.Session.RequestBody = body;
            }
        }
        else
        {
            // Every response-stage mutation (status, reason, headers, or body fixups) relies on native ResponseHeaders.
            var responseHeaders = entry.Session.ResponseHeaders
                ?? throw ResourceErrors.Attach(
                    new BridgeOperationException(ErrorCodes.Conflict, ResourceText.English("BridgeErrors.BreakpointController.ApplyUpdate.ResponseHeadersUnavailable")),
                    "BridgeErrors.BreakpointController.ApplyUpdate.ResponseHeadersUnavailable");

            if (request.StatusCode.HasValue)
            {
                var description = request.StatusDescription ?? responseHeaders.StatusDescription ?? string.Empty;
                responseHeaders.SetStatus(request.StatusCode.Value, description);
            }
            else if (request.StatusDescription != null)
            {
                responseHeaders.SetStatus(entry.Session.ResponseCode, request.StatusDescription);
            }

            if (request.SetHeaders.Count > 0 || request.RemoveHeaders.Length > 0)
            {
                ApplyHeaders(responseHeaders, request.SetHeaders, request.RemoveHeaders);
            }

            if (body != null)
            {
                entry.Session.ResponseBody = body;
            }
        }
    }

    /// <summary>
    /// Rejects request-only fields on response pauses and response-only fields on request pauses.
    /// </summary>
    /// <param name="entry">The currently paused session and stage.</param>
    /// <param name="request">The validated mutation fields.</param>
    private static void ValidateStageMutation(PendingEntry entry, UpdateBreakpointRequest request)
    {
        if (entry.Stage == BreakpointStages.Request
            && (request.StatusCode.HasValue || request.StatusDescription != null))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BreakpointController.ValidateStageMutation.StatusCodeAndDescriptionCanBe")), "BridgeErrors.BreakpointController.ValidateStageMutation.StatusCodeAndDescriptionCanBe");
        }

        if (entry.Stage == BreakpointStages.Response
            && (request.Method != null || request.Url != null))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BreakpointController.ValidateStageMutation.MethodAndURLCanBeChanged")), "BridgeErrors.BreakpointController.ValidateStageMutation.MethodAndURLCanBeChanged");
        }
    }

    /// <summary>
    /// Applies header removals and ordered replacements while preserving duplicate header values supplied by the caller.
    /// </summary>
    internal static void ApplyHeaders(IBreakpointHeaders headers, IEnumerable<HeaderDto> setHeaders, IEnumerable<string> removeHeaders)
    {
        foreach (var name in removeHeaders)
        {
            headers.Remove(name);
        }

        var orderedSets = setHeaders as IList<HeaderDto> ?? setHeaders.ToList();
        var replacedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < orderedSets.Count; index++)
        {
            var name = orderedSets[index].Name;
            if (replacedNames.Add(name))
            {
                headers.Remove(name);
            }
        }

        for (var index = 0; index < orderedSets.Count; index++)
        {
            var header = orderedSets[index];
            headers.Add(header.Name, header.Value);
        }
    }

    internal static bool MatchesSession(IBreakpointSession session, string stage, BreakpointFilterDto filter)
    {
        if (!EqualsIgnoreCase(session.RequestMethod, filter.Method)
            || !ContainsIgnoreCase(session.Hostname, filter.Host)
            || !ContainsIgnoreCase(session.FullUrl, filter.UrlContains)
            || !ContainsIgnoreCase(session.LocalProcess, filter.Process))
        {
            return false;
        }

        IBreakpointHeaders? headers;
        if (stage == BreakpointStages.Response)
        {
            if (filter.StatusCode.HasValue && session.ResponseCode != filter.StatusCode.Value)
            {
                return false;
            }

            if (filter.ContentType != null
                && !HeaderCollectionMatches(session.ResponseHeaders, "Content-Type", filter.ContentType))
            {
                return false;
            }

            headers = session.ResponseHeaders;
        }
        else
        {
            headers = session.RequestHeaders;
        }

        if (filter.HeaderName != null)
        {
            return HeaderCollectionMatches(headers, filter.HeaderName, filter.HeaderValue);
        }

        return true;
    }

    /// <summary>
    /// Scans headers in order so missing headers never match via Fiddler's empty-string indexer
    /// and duplicate header occurrences are all evaluated.
    /// </summary>
    internal static bool HeaderCollectionMatches(IBreakpointHeaders? headers, string headerName, string? headerValue)
    {
        if (headers == null)
        {
            return false;
        }

        var count = headers.Count;
        for (var index = 0; index < count; index++)
        {
            if (string.Equals(headers.GetName(index), headerName, StringComparison.OrdinalIgnoreCase)
                && ContainsIgnoreCase(headers.GetValue(index), headerValue))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesPending(PendingEntry entry, string? stage, int? sessionId, long afterSequence)
    {
        return entry.Sequence > afterSequence
            && (stage == null || string.Equals(entry.Stage, stage, StringComparison.OrdinalIgnoreCase))
            && (!sessionId.HasValue || entry.Session.Id == sessionId.Value)
            && IsExpectedPause(entry);
    }

    private static PendingBreakpointDto ToDto(PendingEntry entry)
    {
        return new PendingBreakpointDto
        {
            BreakpointId = entry.BreakpointId,
            Sequence = entry.Sequence,
            SessionId = entry.Session.Id,
            Stage = entry.Stage,
            State = entry.Session.StateName,
            ArmId = entry.ArmId,
            IsManaged = entry.IsManaged,
            PausedAtUtc = entry.PausedAtUtc.ToString("O", CultureInfo.InvariantCulture),
            ExpiresAtUtc = entry.ExpiresAtUtc?.ToString("O", CultureInfo.InvariantCulture),
            Method = entry.Session.RequestMethod ?? string.Empty,
            Url = entry.Session.FullUrl ?? string.Empty,
            StatusCode = entry.Session.ResponseCode > 0 ? entry.Session.ResponseCode : (int?)null,
            ContentType = entry.Session.ResponseHeaders?.GetFirst("Content-Type"),
            Process = entry.Session.LocalProcess
        };
    }

    private static BreakpointDetailsResponse ToDetails(PendingEntry entry, bool includeHeaders)
    {
        return new BreakpointDetailsResponse
        {
            Breakpoint = ToDto(entry),
            RequestHeaders = includeHeaders ? CopyHeaders(entry.Session.RequestHeaders) : null,
            ResponseHeaders = includeHeaders ? CopyHeaders(entry.Session.ResponseHeaders) : null,
            RequestBodyBytes = entry.Session.RequestBodyBytes?.LongLength ?? 0,
            ResponseBodyBytes = entry.Session.ResponseBodyBytes?.LongLength ?? 0
        };
    }

    private static List<HeaderDto> CopyHeaders(IBreakpointHeaders? headers)
    {
        var result = new List<HeaderDto>();
        if (headers == null)
        {
            return result;
        }

        for (var index = 0; index < headers.Count; index++)
        {
            result.Add(new HeaderDto { Name = headers.GetName(index), Value = headers.GetValue(index) });
        }

        return result;
    }

    private PendingEntry FindPending(string breakpointId)
    {
        return _pending.TryGetValue(breakpointId, out var entry)
            ? entry
            : throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.NotFound, ResourceText.English("BridgeErrors.BreakpointController.FindPending.PendingBreakpointWasNotFound", breakpointId)), "BridgeErrors.BreakpointController.FindPending.PendingBreakpointWasNotFound", breakpointId);
    }

    private static void EnsureStillPaused(PendingEntry entry)
    {
        if (!IsExpectedPause(entry))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Conflict, ResourceText.English("BridgeErrors.BreakpointController.EnsureStillPaused.TheSessionIsNoLongerPaused")), "BridgeErrors.BreakpointController.EnsureStillPaused.TheSessionIsNoLongerPaused");
        }
    }

    private static bool IsExpectedPause(PendingEntry entry)
    {
        return entry.Stage == BreakpointStages.Request
            ? entry.Session.State == BreakpointSessionState.HandTamperRequest
            : entry.Session.State == BreakpointSessionState.HandTamperResponse;
    }

    private static BreakpointSessionState MapState(SessionStates state)
    {
        return state switch
        {
            SessionStates.HandTamperRequest => BreakpointSessionState.HandTamperRequest,
            SessionStates.HandTamperResponse => BreakpointSessionState.HandTamperResponse,
            SessionStates.Done => BreakpointSessionState.Done,
            SessionStates.Aborted => BreakpointSessionState.Aborted,
            _ => BreakpointSessionState.Other
        };
    }

    private void RemovePendingForSession(int sessionId)
    {
        foreach (var id in _pending.Where(pair => pair.Value.Session.Id == sessionId).Select(pair => pair.Key).ToArray())
        {
            _pending.Remove(id);
        }

        Monitor.PulseAll(_gate);
    }

    private void RemovePendingForStage(int sessionId, string stage)
    {
        foreach (var id in _pending
            .Where(pair => pair.Value.Session.Id == sessionId && pair.Value.Stage == stage)
            .Select(pair => pair.Key)
            .ToArray())
        {
            _pending.Remove(id);
        }

        Monitor.PulseAll(_gate);
    }

    private T InvokeUi<T>(Func<T> action)
    {
        return (T)_invokeUi(() => action())!;
    }

    private static void ValidateArm(ArmBreakpointRequest request)
    {
        request.Filter = request.Filter ?? new BreakpointFilterDto();
        var stage = NormalizeStage(request.Stage);
        if (request.HoldMilliseconds < 1 || request.HoldMilliseconds > ProtocolConstants.MaxBreakpointHoldMilliseconds)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BreakpointController.ValidateArm.BreakpointHoldMustBeBetweenAnd", ProtocolConstants.MaxBreakpointHoldMilliseconds)), "BridgeErrors.BreakpointController.ValidateArm.BreakpointHoldMustBeBetweenAnd", ProtocolConstants.MaxBreakpointHoldMilliseconds);
        }

        if (stage == BreakpointStages.Request
            && (request.Filter.StatusCode.HasValue || request.Filter.ContentType != null))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(
                ErrorCodes.InvalidRequest,
                ResourceText.English("BridgeErrors.BreakpointController.ValidateArm.StatusAndContentTypeFiltersAre")), "BridgeErrors.BreakpointController.ValidateArm.StatusAndContentTypeFiltersAre");
        }

        if (request.Filter.Method != null && !HttpInputValidation.IsMethod(request.Filter.Method))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateArm.TheBreakpointMethodFilterIsInvalid")), "BridgeErrors.BreakpointController.ValidateArm.TheBreakpointMethodFilterIsInvalid");
        }

        if (request.Filter.StatusCode is < 100 or > 999)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateArm.TheBreakpointStatusCodeMustBe")), "BridgeErrors.BreakpointController.ValidateArm.TheBreakpointStatusCodeMustBe");
        }

        if (request.Filter.HeaderName == null && request.Filter.HeaderValue != null)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateArm.AHeaderValueFilterRequiresA")), "BridgeErrors.BreakpointController.ValidateArm.AHeaderValueFilterRequiresA");
        }

        if (request.Filter.HeaderName != null && !HttpInputValidation.IsHeaderName(request.Filter.HeaderName))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateArm.TheBreakpointHeaderNameIsInvalid")), "BridgeErrors.BreakpointController.ValidateArm.TheBreakpointHeaderNameIsInvalid");
        }

        foreach (var value in new[]
        {
            request.Filter.Host,
            request.Filter.UrlContains,
            request.Filter.ContentType,
            request.Filter.Process,
            request.Filter.HeaderValue
        })
        {
            if (value != null
                && (value.Length > ProtocolConstants.MaxAutoResponderTextLength
                    || value.IndexOfAny(new[] { '\r', '\n' }) >= 0))
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateArm.BreakpointFiltersMustBeBoundedSingle")), "BridgeErrors.BreakpointController.ValidateArm.BreakpointFiltersMustBeBoundedSingle");
            }
        }
    }

    private static void ValidateUpdate(UpdateBreakpointRequest request, out byte[]? body)
    {
        ValidateId(request.BreakpointId, "breakpoint");
        if (request.Method != null && !HttpInputValidation.IsMethod(request.Method))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateUpdate.TheReplacementHTTPMethodIsInvalid")), "BridgeErrors.BreakpointController.ValidateUpdate.TheReplacementHTTPMethodIsInvalid");
        }

        if (request.Url != null && !HttpInputValidation.IsHttpUrl(request.Url))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateUpdate.TheReplacementURLMustBeAbsolute")), "BridgeErrors.BreakpointController.ValidateUpdate.TheReplacementURLMustBeAbsolute");
        }

        if (request.StatusCode is < 100 or > 999)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateUpdate.TheReplacementStatusCodeMustBe")), "BridgeErrors.BreakpointController.ValidateUpdate.TheReplacementStatusCodeMustBe");
        }

        if (request.StatusDescription != null
            && (request.StatusDescription.Length > 1024 || request.StatusDescription.IndexOfAny(new[] { '\r', '\n' }) >= 0))
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateUpdate.TheStatusDescriptionMustBeBounded")), "BridgeErrors.BreakpointController.ValidateUpdate.TheStatusDescriptionMustBeBounded");
        }

        request.SetHeaders = request.SetHeaders ?? new List<HeaderDto>();
        request.RemoveHeaders = request.RemoveHeaders ?? Array.Empty<string>();
        foreach (var header in request.SetHeaders)
        {
            var failure = new BridgeError();
            if (!HttpInputValidation.TryValidateHeader(header, out var error, failure))
            {
                throw ResourceErrors.From(failure, new BridgeOperationException(ErrorCodes.InvalidRequest, error));
            }
        }

        foreach (var name in request.RemoveHeaders)
        {
            if (!HttpInputValidation.IsHeaderName(name))
            {
                throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateUpdate.HeaderNameIsInvalid", name)), "BridgeErrors.BreakpointController.ValidateUpdate.HeaderNameIsInvalid", name);
            }
        }

        var bodyFailure = new BridgeError();
        if (!HttpInputValidation.TryDecodeBody(request.BodyBase64, out body, out var bodyError, bodyFailure))
        {
            throw ResourceErrors.From(bodyFailure, new BridgeOperationException(ErrorCodes.InvalidRequest, bodyError));
        }

        if (request.Method == null
            && request.Url == null
            && !request.StatusCode.HasValue
            && request.StatusDescription == null
            && request.SetHeaders.Count == 0
            && request.RemoveHeaders.Length == 0
            && request.BodyBase64 == null)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateUpdate.AtLeastOneBreakpointMutationIs")), "BridgeErrors.BreakpointController.ValidateUpdate.AtLeastOneBreakpointMutationIs");
        }
    }

    private static void ValidatePendingFilters(string? stage, int? sessionId)
    {
        if (stage != null)
        {
            NormalizeStage(stage);
        }

        if (sessionId <= 0)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidatePendingFilters.SessionIDMustBePositive")), "BridgeErrors.BreakpointController.ValidatePendingFilters.SessionIDMustBePositive");
        }
    }

    private static string NormalizeStage(string stage)
    {
        if (string.Equals(stage, BreakpointStages.Request, StringComparison.OrdinalIgnoreCase))
        {
            return BreakpointStages.Request;
        }

        if (string.Equals(stage, BreakpointStages.Response, StringComparison.OrdinalIgnoreCase))
        {
            return BreakpointStages.Response;
        }

        throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.NormalizeStage.BreakpointStageMustBeRequestOr")), "BridgeErrors.BreakpointController.NormalizeStage.BreakpointStageMustBeRequestOr");
    }

    private static BreakpointFilterDto CopyFilter(BreakpointFilterDto filter)
    {
        return new BreakpointFilterDto
        {
            Method = filter.Method,
            Host = filter.Host,
            UrlContains = filter.UrlContains,
            StatusCode = filter.StatusCode,
            ContentType = filter.ContentType,
            Process = filter.Process,
            HeaderName = filter.HeaderName,
            HeaderValue = filter.HeaderValue
        };
    }

    private static void ValidateId(string id, string label)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.InvalidRequest, ResourceText.English("BridgeErrors.BreakpointController.ValidateId.TheIDIsInvalid", label)), "BridgeErrors.BreakpointController.ValidateId.TheIDIsInvalid", label);
        }
    }

    private static bool EqualsIgnoreCase(string? actual, string? expected)
    {
        return expected == null || string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ContainsIgnoreCase(string? actual, string? expected)
    {
        return expected == null || (actual != null && actual.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static string? EmptyToNull(string? value)
    {
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw ResourceErrors.Attach(new BridgeOperationException(ErrorCodes.Unavailable, ResourceText.English("BridgeErrors.BreakpointController.ThrowIfDisposed.TheBreakpointControllerIsShuttingDown")), "BridgeErrors.BreakpointController.ThrowIfDisposed.TheBreakpointControllerIsShuttingDown");
        }
    }
}
