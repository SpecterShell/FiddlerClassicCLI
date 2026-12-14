// Defines reusable session filter options and their shared protocol mapping.
using System.CommandLine;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
using static FiddlerClassicCLI.Host.Cli.CommandHelpers;

namespace FiddlerClassicCLI.Host.Cli;

/// <summary>
/// Owns the reusable CLI filter options and maps them into the shared protocol request.
/// </summary>
internal sealed class SessionFilterOptions
{
    private readonly bool _includeIdBounds;
    private readonly Option<int?> _minId = NullableIntOption("--min-id", ResourceText.Current("CliSession.SessionFilterOptions.MinimumSessionIDInclusive"));
    private readonly Option<int?> _maxId = NullableIntOption("--max-id", ResourceText.Current("CliSession.SessionFilterOptions.MaximumSessionIDInclusive"));
    private readonly Option<string?> _method = NullableStringOption("--method", ResourceText.Current("CliSession.SessionFilterOptions.ExactHTTPMethod"));
    private readonly Option<string?> _host = NullableStringOption("--host", ResourceText.Current("CliSession.SessionFilterOptions.HostSubstring"));
    private readonly Option<string?> _url = NullableStringOption("--url", ResourceText.Current("CliSession.SessionFilterOptions.FullURLSubstring"));
    private readonly Option<int?> _status = NullableIntOption("--status", ResourceText.Current("CliSession.SessionFilterOptions.ExactStatusCode"));
    private readonly Option<string?> _contentType = NullableStringOption("--content-type", ResourceText.Current("CliSession.SessionFilterOptions.ResponseContentTypeSubstring"));
    private readonly Option<string?> _process = NullableStringOption("--process", ResourceText.Current("CliSession.SessionFilterOptions.ClientProcessSubstring"));
    private readonly Option<string?> _headerName = NullableStringOption("--header-name", ResourceText.Current("CliSession.SessionFilterOptions.ExactRequestOrResponseHeaderName"));
    private readonly Option<string?> _headerValue = NullableStringOption("--header-value", ResourceText.Current("CliSession.SessionFilterOptions.RequestOrResponseHeaderValueSubstring"));
    private readonly Option<double?> _minDuration = new("--min-duration-ms") { Description = ResourceText.Current("CliSession.SessionFilterOptions.MinimumDurationInMilliseconds") };
    private readonly Option<double?> _maxDuration = new("--max-duration-ms") { Description = ResourceText.Current("CliSession.SessionFilterOptions.MaximumDurationInMilliseconds") };
    private readonly Option<string?> _protocol = NullableStringOption("--protocol", ResourceText.Current("CliSession.SessionFilterOptions.ExactHTTPProtocolSuchAsHTTP1"));
    private readonly Option<long?> _minBodyBytes = new("--min-body-bytes") { Description = ResourceText.Current("CliSession.SessionFilterOptions.MinimumCombinedBodyBytes") };
    private readonly Option<long?> _maxBodyBytes = new("--max-body-bytes") { Description = ResourceText.Current("CliSession.SessionFilterOptions.MaximumCombinedBodyBytes") };
    private readonly Option<bool> _errorsOnly = new("--errors-only") { Description = ResourceText.Current("CliSession.SessionFilterOptions.IncludeOnlyAbortedOrHTTP400Sessions") };
    private readonly Option<bool> _successfulOnly = new("--successful-only") { Description = ResourceText.Current("CliSession.SessionFilterOptions.ExcludeAbortedAndHTTP400Sessions") };
    private readonly Option<string?> _bodyContains = NullableStringOption("--body-contains", ResourceText.Current("CliSession.SessionFilterOptions.ExactUTF8BytesInABounded"));
    private readonly Option<string> _bodyDirection = new("--body-direction")
    {
        Description = ResourceText.Current("CliSession.SessionFilterOptions.BodySearchDirectionRequestOrResponse"),
        DefaultValueFactory = _ => BodyDirections.Response
    };
    private readonly Option<int> _bodySearchBytes = new("--body-search-bytes")
    {
        Description = ResourceText.Current("CliSession.SessionFilterOptions.MaximumBodyPrefixBytesSearchedPerSession"),
        DefaultValueFactory = _ => ProtocolConstants.DefaultBodySearchBytes
    };

    /// <summary>
    /// Creates a filter set for bounded inspection or an exclusive-cursor session watch.
    /// </summary>
    /// <param name="includeIdBounds">Whether to expose inclusive ID bounds. Watch supplies its own cursor.</param>
    public SessionFilterOptions(bool includeIdBounds = true)
    {
        _includeIdBounds = includeIdBounds;
        _bodyDirection.AcceptOnlyFromAmong(BodyDirections.Request, BodyDirections.Response);
    }

    /// <summary>
    /// Adds the complete filter option set and its mutually exclusive error-mode validator.
    /// </summary>
    /// <param name="command">The list, watch, or HAR export command.</param>
    public void AddTo(Command command)
    {
        if (_includeIdBounds)
        {
            AddOptions(command, _minId, _maxId);
        }

        AddOptions(
            command,
            _method,
            _host,
            _url,
            _status,
            _contentType,
            _process,
            _headerName,
            _headerValue,
            _minDuration,
            _maxDuration,
            _protocol,
            _minBodyBytes,
            _maxBodyBytes,
            _errorsOnly,
            _successfulOnly,
            _bodyContains,
            _bodyDirection,
            _bodySearchBytes);
        command.Validators.Add(result =>
        {
            bool errorsOnly, successfulOnly;
            int? minId, maxId;
            double? minDuration, maxDuration;
            long? minBody, maxBody;
            int bodySearchBytes;
            try
            {
                errorsOnly = result.GetValue(_errorsOnly);
                successfulOnly = result.GetValue(_successfulOnly);
                minId = _includeIdBounds ? result.GetValue(_minId) : null;
                maxId = _includeIdBounds ? result.GetValue(_maxId) : null;
                minDuration = result.GetValue(_minDuration);
                maxDuration = result.GetValue(_maxDuration);
                minBody = result.GetValue(_minBodyBytes);
                maxBody = result.GetValue(_maxBodyBytes);
                bodySearchBytes = result.GetValue(_bodySearchBytes);
            }
            catch (InvalidOperationException)
            {
                // Leave conversion failures to the parser before checking relationships between values.
                return;
            }

            if (errorsOnly && successfulOnly)
            {
                result.AddError(ResourceText.Current("CliSession.SessionFilterOptions.ErrorsOnlyAndSuccessfulOnlyCannotBe"));
            }

            if (_includeIdBounds && (minId < 0 || maxId < 0 || (minId.HasValue && maxId.HasValue && minId > maxId)))
            {
                result.AddError(ResourceText.Current("CliSession.SessionFilterOptions.SessionIDBoundsAreInvalid"));
            }

            if ((minDuration.HasValue && (!double.IsFinite(minDuration.Value) || minDuration.Value < 0))
                || (maxDuration.HasValue && (!double.IsFinite(maxDuration.Value) || maxDuration.Value < 0))
                || (minDuration.HasValue && maxDuration.HasValue && minDuration > maxDuration))
            {
                result.AddError(ResourceText.Current("CliSession.SessionFilterOptions.DurationBoundsAreInvalid"));
            }

            if (minBody < 0 || maxBody < 0 || (minBody.HasValue && maxBody.HasValue && minBody > maxBody))
            {
                result.AddError(ResourceText.Current("CliSession.SessionFilterOptions.BodySizeBoundsAreInvalid"));
            }

            if (bodySearchBytes != 0
                && (bodySearchBytes < 1 || bodySearchBytes > ProtocolConstants.MaxBodySearchBytes))
            {
                result.AddError(ResourceText.Current("CliSession.SessionFilterOptions.BodySearchBytesMustBeBetween1", ProtocolConstants.MaxBodySearchBytes));
            }
        });
    }

    /// <summary>
    /// Maps parsed CLI values to the bridge's reusable filter contract.
    /// </summary>
    /// <param name="parseResult">The command parse result containing this option set.</param>
    public ListSessionsRequest CreateRequest(System.CommandLine.ParseResult parseResult)
    {
        var errorsOnly = parseResult.GetValue(_errorsOnly);
        var successfulOnly = parseResult.GetValue(_successfulOnly);
        return new ListSessionsRequest
        {
            MinId = _includeIdBounds ? parseResult.GetValue(_minId) : null,
            MaxId = _includeIdBounds ? parseResult.GetValue(_maxId) : null,
            Method = parseResult.GetValue(_method),
            Host = parseResult.GetValue(_host),
            UrlContains = parseResult.GetValue(_url),
            StatusCode = parseResult.GetValue(_status),
            ContentType = parseResult.GetValue(_contentType),
            Process = parseResult.GetValue(_process),
            HeaderName = parseResult.GetValue(_headerName),
            HeaderValue = parseResult.GetValue(_headerValue),
            MinDurationMilliseconds = parseResult.GetValue(_minDuration),
            MaxDurationMilliseconds = parseResult.GetValue(_maxDuration),
            Protocol = parseResult.GetValue(_protocol),
            MinBodyBytes = parseResult.GetValue(_minBodyBytes),
            MaxBodyBytes = parseResult.GetValue(_maxBodyBytes),
            IsError = errorsOnly ? true : successfulOnly ? false : null,
            BodyContains = parseResult.GetValue(_bodyContains),
            BodyDirection = parseResult.GetRequiredValue(_bodyDirection),
            BodySearchBytes = parseResult.GetValue(_bodySearchBytes)
        };
    }
}
