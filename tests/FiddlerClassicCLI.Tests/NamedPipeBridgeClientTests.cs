// Verifies typed bridge exchanges and stable errors over a fake named pipe.
using System.Runtime.Versioning;
using System.Security.Principal;
using System.Text.Json;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Cli;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class NamedPipeBridgeClientTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Verifies a typed request and response retain protocol version, operation, and payload values.
    /// </summary>
    [Fact]
    public async Task ExchangesVersionedFramedMessages()
    {
        var serverTask = FakePipeServer.ServeOnceAsync(request => new BridgeResponse
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = request.RequestId,
            Success = true,
            PayloadJson = JsonSerializer.Serialize(new CaptureResponse { IsProxyAttached = true }, JsonOptions)
        });
        var client = new NamedPipeBridgeClient(TimeSpan.FromSeconds(3));

        var response = await client.SendAsync<SetCaptureRequest, CaptureResponse>(
            Operations.SetCapture,
            new SetCaptureRequest { Enabled = true },
            TestContext.Current.CancellationToken);

        Assert.True(response.IsProxyAttached);
        var request = await serverTask;
        Assert.Equal(ProtocolConstants.Version, request.ProtocolVersion);
        Assert.Equal(Operations.SetCapture, request.Operation);
        Assert.True(JsonSerializer.Deserialize<SetCaptureRequest>(request.PayloadJson, JsonOptions)!.Enabled);
    }

    /// <summary>
    /// Verifies bridge error codes and messages survive the named-pipe client boundary.
    /// </summary>
    [Fact]
    public async Task PreservesStableBridgeErrors()
    {
        var serverTask = FakePipeServer.ServeOnceAsync(request => new BridgeResponse
        {
            ProtocolVersion = ProtocolConstants.Version,
            RequestId = request.RequestId,
            Success = false,
            Error = new BridgeError { Code = ErrorCodes.NotFound, Message = "Session 42 was not found." }
        });
        var client = new NamedPipeBridgeClient(TimeSpan.FromSeconds(3));

        var exception = await Assert.ThrowsAsync<BridgeClientException>(() =>
            client.SendAsync<GetSessionDetailsRequest, SessionDetails>(
                Operations.GetSessionDetails,
                new GetSessionDetailsRequest { SessionId = 42 },
                TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCodes.NotFound, exception.Code);
        Assert.Contains("42", exception.Message);
        await serverTask;
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void PipeOwnerVerificationRequiresExactAccountSidAndRejectsSharedGroups()
    {
        var user = new SecurityIdentifier("S-1-5-21-3623811015-3361044348-30300820-1013");
        var otherUser = new SecurityIdentifier("S-1-5-21-3623811015-3361044348-30300820-1014");
        var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);

        Assert.True(NamedPipeFrameClient.IsAllowedPipeOwner(user, user));
        Assert.False(NamedPipeFrameClient.IsAllowedPipeOwner(admins, user));
        Assert.False(NamedPipeFrameClient.IsAllowedPipeOwner(otherUser, user));
        Assert.False(NamedPipeFrameClient.IsAllowedPipeOwner(null, user));
    }

    [Theory]
    [InlineData(0, 3, 10, true)]   // Truncated EOF: end offset (3) < TotalBytes (10).
    [InlineData(0, 10, 10, false)] // Contradictory non-EOF: end offset (10) == TotalBytes (10).
    [InlineData(long.MaxValue - 1, 5, long.MaxValue, true)] // Overflow-safe bounds check.
    public async Task ChunkValidationRejectsContradictoryEofAcrossCliAndMcp(
        long offset, int bytesReturned, long totalBytes, bool eof)
    {
        var payload = Convert.ToBase64String(new byte[bytesReturned]);
        var bodyChunk = new SessionBodyChunk
        {
            SessionId = 7,
            Direction = BodyDirections.Response,
            Offset = offset,
            BytesReturned = bytesReturned,
            TotalBytes = totalBytes,
            EndOfBody = eof,
            Base64Data = payload
        };
        var wsChunk = new WebSocketMessageChunk
        {
            SessionId = 7,
            MessageId = 2,
            Offset = offset,
            BytesReturned = bytesReturned,
            TotalBytes = totalBytes,
            EndOfMessage = eof,
            Base64Data = payload
        };

        Assert.Throws<InvalidDataException>(() => ChunkValidation.ValidateBodyChunk(
            bodyChunk, 7, BodyDirections.Response, offset, ProtocolConstants.CliBodyChunkBytes, "HostErrors.SessionExportService.CopyBodyAsync.TheFiddlerBridgeReturnedAnEmpty"));
        Assert.Throws<InvalidDataException>(() => ChunkValidation.ValidateWebSocketChunk(
            wsChunk, 7, 2, offset, ProtocolConstants.CliBodyChunkBytes, "CliSession.CliActions.TheFiddlerBridgeReturnedAnEmptyWebSocket"));

        var bridge = new TestBridgeClient
        {
            Handler = (operation, _) => operation switch
            {
                Operations.GetSessionBody => bodyChunk,
                Operations.GetWebSocketMessage => wsChunk,
                _ => throw new InvalidOperationException()
            }
        };
        var tools = new FiddlerTools(bridge, new StatusService(bridge, new FiddlerEnvironment()));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            tools.GetNetworkRequestBody(7, BodyDirections.Response, offset, ProtocolConstants.McpMaxBodyChunkBytes, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            tools.GetWebSocketMessage(7, 2, offset, ProtocolConstants.McpMaxBodyChunkBytes, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DaemonRelayReturnsProtocolMismatchForUnsupportedBridgeProtocolVersion()
    {
        var pipeName = $"fiddler-test-daemon-{Guid.NewGuid():N}";
        var configDir = Path.Combine(Path.GetTempPath(), $"fiddler-test-config-{Guid.NewGuid():N}");
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(10));
        var server = new DaemonServer(pipeName, TimeSpan.FromSeconds(2), new ConfigStore(configDir));
        var runTask = server.RunAsync(cts.Token);

        try
        {
            var client = new DaemonClient(Environment.ProcessPath!, pipeName, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
            // Wait until daemon accepts status.
            DaemonStatus? status = null;
            for (var attempt = 0; attempt < 50 && status is null; attempt++)
            {
                status = await client.TryGetStatusAsync(cts.Token);
                if (status is null) await Task.Delay(25, cts.Token);
            }
            Assert.NotNull(status);

            var mismatchedBridgeRequest = JsonSerializer.Serialize(new BridgeRequest
            {
                ProtocolVersion = ProtocolConstants.Version + 99,
                RequestId = "req-1",
                Operation = Operations.GetStatus,
                PayloadJson = "{}"
            });
            var error = await Assert.ThrowsAsync<DaemonClientException>(() =>
                client.RelayAsync(mismatchedBridgeRequest, cts.Token));
            Assert.Equal(ErrorCodes.ProtocolMismatch, error.Code);
        }
        finally
        {
            cts.Cancel();
            try { await runTask; } catch (OperationCanceledException) { }
            if (Directory.Exists(configDir)) Directory.Delete(configDir, recursive: true);
        }
    }

    [Fact]
    public async Task CliChunkWritesRejectCorruptMetadataAndPreserveExistingFile()
    {
        var original = "preserve-me";
        var bodyPath = Path.Combine(Path.GetTempPath(), $"fiddler-cli-body-{Guid.NewGuid():N}.bin");
        var wsPath = Path.Combine(Path.GetTempPath(), $"fiddler-cli-ws-{Guid.NewGuid():N}.bin");
        await File.WriteAllTextAsync(bodyPath, original, TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(wsPath, original, TestContext.Current.CancellationToken);
        try
        {
            var bridge = new TestBridgeClient
            {
                Handler = (operation, _) => operation switch
                {
                    Operations.GetSessionBody => new SessionBodyChunk
                    {
                        SessionId = 5,
                        Direction = BodyDirections.Response,
                        Offset = 10, // Mismatched offset (expected 0).
                        BytesReturned = 2,
                        TotalBytes = 12,
                        EndOfBody = true,
                        Base64Data = Convert.ToBase64String(new byte[] { 1, 2 })
                    },
                    Operations.GetWebSocketMessage => new WebSocketMessageChunk
                    {
                        SessionId = 5,
                        MessageId = 99, // Mismatched message ID (expected 3).
                        Offset = 0,
                        BytesReturned = 2,
                        TotalBytes = 2,
                        EndOfMessage = true,
                        Base64Data = Convert.ToBase64String(new byte[] { 1, 2 })
                    },
                    _ => throw new InvalidOperationException()
                }
            };
            var environment = new FiddlerEnvironment();
            var actions = new CliActions(
                bridge,
                new BridgeInstaller(environment),
                new ConfigStore(),
                environment,
                new StatusService(bridge, environment));

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                actions.WriteBody(5, BodyDirections.Response, bodyPath, TestContext.Current.CancellationToken));
            Assert.Equal(original, await File.ReadAllTextAsync(bodyPath, TestContext.Current.CancellationToken));

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                actions.WriteWebSocketMessage(5, 3, 0, wsPath, TestContext.Current.CancellationToken));
            Assert.Equal(original, await File.ReadAllTextAsync(wsPath, TestContext.Current.CancellationToken));
        }
        finally
        {
            if (File.Exists(bodyPath)) File.Delete(bodyPath);
            if (File.Exists(wsPath)) File.Delete(wsPath);
        }
    }
}
