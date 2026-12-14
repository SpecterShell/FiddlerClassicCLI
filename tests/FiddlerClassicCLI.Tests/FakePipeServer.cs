// Provides a one-request named-pipe bridge peer for host tests.
using System.IO.Pipes;
using System.Text.Json;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

internal static class FakePipeServer
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Creates an asynchronous test pipe owned explicitly by the current Windows user account SID,
    /// matching production servers even when tests run in an elevated administrator token.
    /// </summary>
    /// <param name="pipeName">The local Windows pipe name.</param>
    /// <param name="maxServerInstances">The maximum concurrent server instances.</param>
    /// <param name="options">Additional pipe options.</param>
    public static NamedPipeServerStream CreateServer(
        string pipeName,
        int maxServerInstances = 1,
        PipeOptions options = PipeOptions.Asynchronous)
    {
        return OperatingSystem.IsWindows()
            ? NamedPipeServerStreamAcl.Create(
                pipeName,
                PipeDirection.InOut,
                maxServerInstances,
                PipeTransmissionMode.Byte,
                options,
                0,
                0,
                DaemonServer.CreateCurrentUserPipeSecurity())
            : new NamedPipeServerStream(
                pipeName,
                PipeDirection.InOut,
                maxServerInstances,
                PipeTransmissionMode.Byte,
                options | PipeOptions.CurrentUserOnly);
    }

    /// <summary>
    /// Accepts one bridge connection, applies a response delegate, and returns the observed request.
    /// </summary>
    /// <param name="responder">Builds the correlated bridge response.</param>
    public static async Task<BridgeRequest> ServeOnceAsync(Func<BridgeRequest, BridgeResponse> responder)
    {
        await using var server = CreateServer(PipeNames.ForCurrentUser());
        await server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var requestJson = await FrameCodec.ReadAsync(server, TestContext.Current.CancellationToken);
        var request = JsonSerializer.Deserialize<BridgeRequest>(requestJson!, JsonOptions)!;
        await FrameCodec.WriteAsync(
            server,
            JsonSerializer.Serialize(responder(request), JsonOptions),
            TestContext.Current.CancellationToken);
        return request;
    }

    /// <summary>
    /// Creates a successful response correlated to a captured test request.
    /// </summary>
    /// <typeparam name="T">The response payload type.</typeparam>
    /// <param name="request">The captured bridge request.</param>
    /// <param name="payload">The typed successful payload.</param>
    public static BridgeResponse Success<T>(BridgeRequest request, T payload)
    {
        return new BridgeResponse
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = request.RequestId,
            Success = true,
            PayloadJson = JsonSerializer.Serialize(payload, JsonOptions)
        };
    }
}
