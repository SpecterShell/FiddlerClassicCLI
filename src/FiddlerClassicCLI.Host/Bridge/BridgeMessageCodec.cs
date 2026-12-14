// Serializes bridge requests and validates typed bridge responses.
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Bridge;

internal static class BridgeMessageCodec
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowDuplicateProperties = false,
        NumberHandling = JsonNumberHandling.Strict,
        // Named-pipe JSON is never embedded in HTML; avoid 6x-7x '+' escaping bloat on base64 bodies.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Wraps a typed operation payload in a versioned request envelope with a unique correlation ID.
    /// </summary>
    /// <typeparam name="TRequest">The operation payload type.</typeparam>
    /// <param name="operation">The protocol operation name.</param>
    /// <param name="request">The typed operation payload.</param>
    public static EncodedBridgeRequest CreateRequest<TRequest>(string operation, TRequest request)
    {
        var requestId = Guid.NewGuid().ToString("N");
        var envelope = new BridgeRequest
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = requestId,
            Operation = operation,
            PayloadJson = JsonSerializer.Serialize(request, JsonOptions)
        };

        return new EncodedBridgeRequest(requestId, JsonSerializer.Serialize(envelope, JsonOptions));
    }

    /// <summary>
    /// Validates a response envelope and deserializes its successful payload.
    /// </summary>
    /// <typeparam name="TResponse">The expected successful payload type.</typeparam>
    /// <param name="responseJson">The complete response envelope returned by the bridge.</param>
    /// <param name="requestId">The request correlation ID that the response must match.</param>
    public static TResponse ParseResponse<TResponse>(string responseJson, string requestId)
    {
        var response = JsonSerializer.Deserialize<BridgeResponse>(responseJson, JsonOptions)
            ?? throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeReturnedAnInvalid")), "HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeReturnedAnInvalid");

        if (response.ProtocolVersion != ProtocolConstants.Version)
        {
            throw ResourceErrors.Attach(new BridgeClientException(
                ErrorCodes.ProtocolMismatch,
                ResourceText.English("HostErrors.BridgeMessageCodec.ParseResponse.BridgeProtocolVersionIsUnsupportedExpected", response.ProtocolVersion, ProtocolConstants.Version)), "HostErrors.BridgeMessageCodec.ParseResponse.BridgeProtocolVersionIsUnsupportedExpected", response.ProtocolVersion, ProtocolConstants.Version);
        }

        if (!string.Equals(response.RequestId, requestId, StringComparison.Ordinal))
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeResponseDidNot")), "HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeResponseDidNot");
        }

        if (!response.Success)
        {
            throw ResourceErrors.From(response.Error, new BridgeClientException(
                response.Error?.Code ?? ErrorCodes.Internal,
                response.Error?.Message ?? ResourceText.English("Transport.BridgeOperationFailed")));
        }

        if (response.PayloadJson is null)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeReturnedAnEmpty")), "HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeReturnedAnEmpty");
        }

        return JsonSerializer.Deserialize<TResponse>(response.PayloadJson, JsonOptions)
            ?? throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeReturnedAnEmpty")), "HostErrors.BridgeMessageCodec.ParseResponse.TheFiddlerBridgeReturnedAnEmpty");
    }
}

internal sealed record EncodedBridgeRequest(string RequestId, string Json);
