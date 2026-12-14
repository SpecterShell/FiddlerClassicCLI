// Sends typed host operations to Fiddler through the secured bridge named pipe.
using FiddlerClassicCLI.Localization;
using System.Text.Json;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Host.Bridge;

internal sealed class NamedPipeBridgeClient : IBridgeClient
{
    internal static readonly TimeSpan DefaultConnectTimeout = TimeSpan.FromSeconds(2);
    private readonly TimeSpan _timeout;
    private readonly TimeSpan _connectTimeout;

    public NamedPipeBridgeClient()
        : this(TimeSpan.FromSeconds(70), DefaultConnectTimeout)
    {
    }

    internal NamedPipeBridgeClient(TimeSpan timeout, TimeSpan? connectTimeout = null)
    {
        _timeout = timeout;
        var candidate = connectTimeout ?? DefaultConnectTimeout;
        _connectTimeout = candidate < timeout ? candidate : timeout;
    }

    /// <summary>
    /// Sends one typed request to the bridge and maps transport failures to stable client errors.
    /// </summary>
    /// <typeparam name="TRequest">The operation payload type.</typeparam>
    /// <typeparam name="TResponse">The expected successful response type.</typeparam>
    /// <param name="operation">The bridge operation name.</param>
    /// <param name="request">The typed operation payload.</param>
    /// <param name="cancellationToken">Cancels the exchange without changing the configured timeout.</param>
    public async Task<TResponse> SendAsync<TRequest, TResponse>(
        string operation,
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(_timeout);

        var encodedRequest = BridgeMessageCodec.CreateRequest(operation, request);
        var connected = false;

        try
        {
            var responseJson = await NamedPipeFrameClient.ExchangeAsync(
                PipeNames.ForCurrentUser(),
                encodedRequest.Json,
                timeoutSource.Token,
                onConnected: () => connected = true,
                connectTimeout: _connectTimeout).ConfigureAwait(false);
            return BridgeMessageCodec.ParseResponse<TResponse>(responseJson, encodedRequest.RequestId);
        }
        catch (BridgeClientException)
        {
            throw;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            if (!connected)
            {
                throw Unavailable(exception);
            }

            throw ResourceErrors.Attach(new BridgeClientException(
                ErrorCodes.Timeout,
                ResourceText.English("HostErrors.NamedPipeBridgeClient.SendAsync.TimedOutWaitingForFiddlerClassic"),
                exception), "HostErrors.NamedPipeBridgeClient.SendAsync.TimedOutWaitingForFiddlerClassic");
        }
        catch (TimeoutException exception)
        {
            if (!connected)
            {
                throw Unavailable(exception);
            }

            throw ResourceErrors.Attach(new BridgeClientException(
                ErrorCodes.Timeout,
                ResourceText.English("HostErrors.NamedPipeBridgeClient.SendAsync.TimedOutWaitingForFiddlerClassic"),
                exception), "HostErrors.NamedPipeBridgeClient.SendAsync.TimedOutWaitingForFiddlerClassic");
        }
        catch (JsonException exception)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.NamedPipeBridgeClient.SendAsync.TheFiddlerBridgeReturnedMalformedJSON"), exception), "HostErrors.NamedPipeBridgeClient.SendAsync.TheFiddlerBridgeReturnedMalformedJSON");
        }
        catch (InvalidDataException exception)
        {
            throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.InvalidRequest, ResourceText.English("HostErrors.NamedPipeBridgeClient.SendAsync.TheFiddlerBridgeReturnedAnInvalid"), exception), "HostErrors.NamedPipeBridgeClient.SendAsync.TheFiddlerBridgeReturnedAnInvalid");
        }
        catch (IOException exception)
        {
            throw Unavailable(exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            throw Unavailable(exception);
        }
    }

    private static BridgeClientException Unavailable(Exception exception)
    {
        return ResourceErrors.Attach(new BridgeClientException(
            ErrorCodes.Unavailable,
            ResourceText.English("HostErrors.NamedPipeBridgeClient.Unavailable.FiddlerClassicIsUnavailableStartFiddler"),
            exception), "HostErrors.NamedPipeBridgeClient.Unavailable.FiddlerClassicIsUnavailableStartFiddler");
    }
}
