// Verifies bridge server framing and request dispatch over a real named pipe.
using System.IO.Pipes;
using System.Collections.Concurrent;
using System.Web.Script.Serialization;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed class BridgeServerTests
{
    /// <summary>
    /// Verifies a secured listener accepts a framed request, invokes dispatch, and returns the correlated response.
    /// </summary>
    [Fact]
    public async Task AcceptedConnectionIsPassedToHandlerAndReceivesResponse()
    {
        TestEnvironment.EnsureInitialized();
        var logs = new ConcurrentQueue<string>();
        var pipeName = $"fiddler-classic-bridge-test-{Guid.NewGuid():N}";
        using var server = new BridgeServer(
            request => new BridgeResponse
            {
                ProtocolVersion = ProtocolConstants.Version,
                RequestId = request.RequestId,
                Success = false,
                Error = new BridgeError { Code = ErrorCodes.InvalidRequest, Message = "Test response." }
            },
            logs.Enqueue,
            pipeName);
        server.Start();
        await WaitForStateAsync(server, BridgeListenerState.Listening);

        using var client = new NamedPipeClientStream(
            ".",
            pipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous);
        try
        {
            client.Connect(3000);
        }
        catch (TimeoutException)
        {
            throw new Xunit.Sdk.XunitException(
                $"The test bridge did not accept a connection. {string.Join(Environment.NewLine, logs)}");
        }
        var serializer = new JavaScriptSerializer();
        Assert.Equal(pipeName, server.Status.PipeName);
        Assert.Equal(BridgeListenerState.Listening, server.Status.State);
        var request = new BridgeRequest
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = "regression-probe",
            Operation = "invalid.regression-probe",
            PayloadJson = "{}"
        };

        await FrameCodec.WriteAsync(client, serializer.Serialize(request), TestContext.Current.CancellationToken);
        var responseJson = await FrameCodec.ReadAsync(client, TestContext.Current.CancellationToken);
        var response = serializer.Deserialize<BridgeResponse>(responseJson);

        Assert.NotNull(response);
        Assert.Equal(request.RequestId, response.RequestId);
        Assert.False(response.Success);
        Assert.NotNull(response.Error);
        Assert.Equal(ErrorCodes.InvalidRequest, response.Error.Code);
    }

    [Fact]
    public async Task ReportsListenerFailureAndClearsItAfterRecovery()
    {
        var pipeName = "fiddler-listener-state-test-" + Guid.NewGuid().ToString("N");
        using var blocker = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        using var server = new BridgeServer(_ => new BridgeResponse(), _ => { }, pipeName);
        var original = server.Status;
        Assert.Equal(BridgeListenerState.Stopped, original.State);
        server.Start();
        await WaitForStateAsync(server, BridgeListenerState.Retrying);
        Assert.False(string.IsNullOrWhiteSpace(server.Status.Error));
        Assert.Equal(BridgeListenerState.Stopped, original.State);

        blocker.Dispose();
        await WaitForStateAsync(server, BridgeListenerState.Listening);
        Assert.Null(server.Status.Error);
        server.Dispose();
        Assert.Equal(BridgeListenerState.Stopped, server.Status.State);
        Assert.Null(server.Status.Error);
    }

    [Fact]
    public async Task DisposalDuringStartupCannotRestoreListeningState()
    {
        using var server = new BridgeServer(_ => new BridgeResponse(), _ => { },
            "fiddler-startup-state-test-" + Guid.NewGuid().ToString("N"));
        server.Start();
        server.Dispose();
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Equal(BridgeListenerState.Stopped, server.Status.State);
        using var client = new NamedPipeClientStream(".", server.Status.PipeName, PipeDirection.InOut);
        Assert.Throws<TimeoutException>(() => client.Connect(100));
    }

    [Fact]
    public async Task SanitizesMalformedEnvelopeAndUnexpectedDispatchExceptionsWhilePreservingCorrelationId()
    {
        const string secretMarker = "SYNTHETIC_SECRET_MARKER_9911";
        var logs = new ConcurrentQueue<string>();
        var pipeName = $"fiddler-bridge-sanitize-{Guid.NewGuid():N}";
        using var server = new BridgeServer(
            request =>
            {
                if (request.Operation == "throw.unexpected")
                {
                    throw new InvalidOperationException($"Unexpected failure containing {secretMarker}");
                }

                throw new BridgeOperationException(ErrorCodes.Conflict, "Expected conflict.");
            },
            logs.Enqueue,
            pipeName);
        server.Start();
        await WaitForStateAsync(server, BridgeListenerState.Listening);

        using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        client.Connect(3000);
        var serializer = new JavaScriptSerializer();

        // Malformed outer JSON envelope returns sanitized invalid_request without echoing secret content.
        await FrameCodec.WriteAsync(client, "{ invalid json " + secretMarker, TestContext.Current.CancellationToken);
        var invalidEnvelopeJson = await FrameCodec.ReadAsync(client, TestContext.Current.CancellationToken);
        var invalidEnvelope = serializer.Deserialize<BridgeResponse>(invalidEnvelopeJson);
        Assert.False(invalidEnvelope.Success);
        Assert.Equal(ErrorCodes.InvalidRequest, invalidEnvelope.Error!.Code);
        Assert.DoesNotContain(secretMarker, invalidEnvelope.Error.Message);

        // Unexpected dispatch exception returns sanitized internal error with the caller's RequestId.
        var crashRequest = new BridgeRequest
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = "corr-unexpected-1",
            Operation = "throw.unexpected",
            PayloadJson = "{}"
        };
        await FrameCodec.WriteAsync(client, serializer.Serialize(crashRequest), TestContext.Current.CancellationToken);
        var crashResponseJson = await FrameCodec.ReadAsync(client, TestContext.Current.CancellationToken);
        var crashResponse = serializer.Deserialize<BridgeResponse>(crashResponseJson);
        Assert.False(crashResponse.Success);
        Assert.Equal("corr-unexpected-1", crashResponse.RequestId);
        Assert.Equal(ErrorCodes.Internal, crashResponse.Error!.Code);
        Assert.DoesNotContain(secretMarker, crashResponse.Error.Message);
        Assert.DoesNotContain(logs, entry => entry.Contains(secretMarker));

        // Expected BridgeOperationException retains code and RequestId.
        var conflictRequest = new BridgeRequest
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = "corr-conflict-2",
            Operation = "throw.conflict",
            PayloadJson = "{}"
        };
        await FrameCodec.WriteAsync(client, serializer.Serialize(conflictRequest), TestContext.Current.CancellationToken);
        var conflictResponseJson = await FrameCodec.ReadAsync(client, TestContext.Current.CancellationToken);
        var conflictResponse = serializer.Deserialize<BridgeResponse>(conflictResponseJson);
        Assert.False(conflictResponse.Success);
        Assert.Equal("corr-conflict-2", conflictResponse.RequestId);
        Assert.Equal(ErrorCodes.Conflict, conflictResponse.Error!.Code);
    }

    [Fact]
    public async Task DisposalClosesActiveConnectionsCleanly()
    {
        var pipeName = $"fiddler-bridge-dispose-{Guid.NewGuid():N}";
        using var server = new BridgeServer(_ => new BridgeResponse(), _ => { }, pipeName);
        server.Start();
        await WaitForStateAsync(server, BridgeListenerState.Listening);

        using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        client.Connect(3000);

        var readTask = FrameCodec.ReadAsync(client, TestContext.Current.CancellationToken);
        server.Dispose();

        var completed = await Task.WhenAny(readTask, Task.Delay(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken));
        Assert.Same(readTask, completed);
        try
        {
            var frame = await readTask;
            Assert.Null(frame);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public async Task FirstInstanceProtectionRejectsMultiInstanceSquatterAndRecoversWhenCleared()
    {
        var pipeName = $"fiddler-bridge-first-instance-{Guid.NewGuid():N}";
        using var squatter = new NamedPipeServerStream(
            pipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);
        using var server = new BridgeServer(_ => new BridgeResponse(), _ => { }, pipeName);
        server.Start();
        await WaitForStateAsync(server, BridgeListenerState.Retrying);

        squatter.Dispose();
        await WaitForStateAsync(server, BridgeListenerState.Listening);
    }

    private static async Task WaitForStateAsync(BridgeServer server, BridgeListenerState state)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (server.Status.State != state && DateTime.UtcNow < deadline)
            await Task.Delay(10, TestContext.Current.CancellationToken);
        Assert.Equal(state, server.Status.State);
    }
}
