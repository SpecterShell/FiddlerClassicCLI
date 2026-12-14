// Exercises idle shutdown with real named pipes and Kestrel while advancing only the idle clock.
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.IO.Pipes;
using System.Text.Json;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class DaemonShutdownTransportTests
{
    [Fact]
    public async Task ActiveBridgeRelayPreventsIdleShutdownUntilItsResponseCompletes()
    {
        await using var fixture = new ShutdownFixture();
        await fixture.ReadyAsync();
        await fixture.Client.ConfigureShutdownAsync(fixture.Store,
            new ConfigureDaemonShutdownRequest { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 }, fixture.Token);
        await using var bridge = new NamedPipeServerStream(PipeNames.ForCurrentUser(), PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        var relay = fixture.Client.RelayAsync(JsonSerializer.Serialize(new BridgeRequest
            { ProtocolVersion = ProtocolConstants.Version, RequestId = "idle-relay", Operation = Operations.GetStatus }), fixture.Token);
        await bridge.WaitForConnectionAsync(fixture.Token);
        Assert.NotNull(await FrameCodec.ReadAsync(bridge, fixture.Token));
        fixture.Clock.Advance(TimeSpan.FromMinutes(2));
        await Task.Delay(1200, fixture.Token);
        Assert.False(fixture.Server.IsCompleted);
        Assert.Equal(1, (await fixture.Client.TryGetStatusAsync(fixture.Token))!.ActiveOperationCount);
        await FrameCodec.WriteAsync(bridge, JsonSerializer.Serialize(new BridgeResponse
            { ProtocolVersion = ProtocolConstants.Version, RequestId = "idle-relay", Success = true }), fixture.Token);
        await relay;
        await fixture.WaitForNoOperationsAsync();
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Server.WaitAsync(TimeSpan.FromSeconds(4), fixture.Token);
    }

    [Fact]
    public async Task IdleShutdownClosesListenerDespitePollingAndPreservesSavedSettings()
    {
        await using var fixture = new ShutdownFixture();
        await fixture.ReadyAsync();
        var configured = await fixture.Client.ConfigureShutdownAsync(fixture.Store,
            new ConfigureDaemonShutdownRequest { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 }, fixture.Token);
        Assert.Equal(1, configured.IdleTimeoutMinutes);
        using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{fixture.Port}/mcp") };
        using var request = HttpPolicyTestServer.Request();
        using var response = await http.SendAsync(request, fixture.Token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await fixture.WaitForNoOperationsAsync();
        fixture.Clock.Advance(TimeSpan.FromSeconds(45));
        var status = await fixture.Client.TryGetStatusAsync(fixture.Token);
        Assert.Equal(45, status!.IdleSeconds);
        Assert.Contains(DaemonProtocol.ShutdownCapability, status.Capabilities);
        Assert.NotEmpty((await fixture.Client.ListHttpConnectionsAsync(fixture.Token)).Connections);
        fixture.Clock.Advance(TimeSpan.FromSeconds(15));
        await fixture.Server.WaitAsync(TimeSpan.FromSeconds(4), fixture.Token);
        Assert.Null(await fixture.Client.TryGetStatusAsync(fixture.Token));
        Assert.True(fixture.Store.GetOrCreate().HttpServiceEnabled);
        Assert.Equal(DaemonShutdownModes.Idle, fixture.Store.GetDaemonShutdown().Mode);
        using var listener = new TcpListener(IPAddress.Loopback, fixture.Port);
        listener.Start();
    }

    [Fact]
    public async Task ActiveHttpBodyReadPreventsShutdownUntilItEndsAndFullIdleTimeoutElapses()
    {
        await using var fixture = new ShutdownFixture();
        await fixture.ReadyAsync();
        await fixture.Client.ConfigureShutdownAsync(fixture.Store,
            new ConfigureDaemonShutdownRequest { Mode = DaemonShutdownModes.Idle, IdleTimeoutMinutes = 1 }, fixture.Token);
        using (var socket = new TcpClient())
        {
            await socket.ConnectAsync(IPAddress.Loopback, fixture.Port, fixture.Token);
            var bytes = Encoding.ASCII.GetBytes($"POST /mcp HTTP/1.1\r\nHost: 127.0.0.1:{fixture.Port}\r\nContent-Type: application/json\r\nAccept: application/json, text/event-stream\r\nContent-Length: 100\r\n\r\n{{");
            await socket.GetStream().WriteAsync(bytes, fixture.Token);
            while ((await fixture.Client.TryGetStatusAsync(fixture.Token))!.ActiveOperationCount == 0)
                await Task.Delay(20, fixture.Token);
            fixture.Clock.Advance(TimeSpan.FromMinutes(3));
            await Task.Delay(1200, fixture.Token);
            Assert.False(fixture.Server.IsCompleted);
        }
        await fixture.WaitForNoOperationsAsync();
        Assert.False(fixture.Server.IsCompleted);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Server.WaitAsync(TimeSpan.FromSeconds(4), fixture.Token);
    }

    [Fact]
    public async Task NeverPolicyIgnoresElapsedIdleTimeAndManualStopStillWorks()
    {
        await using var fixture = new ShutdownFixture();
        var status = await fixture.ReadyAsync();
        Assert.Equal(DaemonShutdownModes.Never, status.Shutdown!.Mode);
        fixture.Clock.Advance(TimeSpan.FromDays(100));
        await Task.Delay(1200, fixture.Token);
        Assert.False(fixture.Server.IsCompleted);
        Assert.True((await fixture.Client.StopAsync(fixture.Token)).WasRunning);
        await fixture.Server.WaitAsync(TimeSpan.FromSeconds(4), fixture.Token);
        Assert.True(fixture.Store.GetOrCreate().HttpServiceEnabled);
    }

    private sealed class ShutdownFixture : IAsyncDisposable
    {
        private readonly string _directory = Directory.CreateTempSubdirectory("fiddler-shutdown-").FullName;
        private readonly CancellationTokenSource _lifetime = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        internal ConfigStore Store { get; }
        internal DaemonClient Client { get; }
        internal Task Server { get; }
        internal DaemonTestClock Clock { get; } = new();
        internal CancellationToken Token => _lifetime.Token;
        internal int Port { get; }

        internal ShutdownFixture()
        {
            _lifetime.CancelAfter(TimeSpan.FromSeconds(20));
            using (var listener = new TcpListener(IPAddress.Loopback, 0))
            {
                listener.Start();
                Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            Store = new ConfigStore(_directory);
            Store.ConfigureHttpService(new ConfigureHttpServiceRequest { Port = Port });
            Store.SetHttpServiceEnabled(true);
            var pipe = "daemon-shutdown-" + Guid.NewGuid().ToString("N");
            Client = new DaemonClient("must-not-start.exe", pipe, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
            Server = new DaemonServer(pipe, TimeSpan.FromSeconds(5), Store, Clock).RunAsync(Token);
        }

        internal async Task<DaemonStatus> ReadyAsync()
        {
            while (true)
            {
                try
                {
                    var status = await Client.TryGetStatusAsync(Token);
                    if (status is not null) return status;
                }
                catch (DaemonClientException exception) when (exception.Code == ErrorCodes.Timeout) { }
                await Task.Delay(20, Token);
            }
        }

        internal async Task WaitForNoOperationsAsync()
        {
            while ((await Client.TryGetStatusAsync(Token))!.ActiveOperationCount != 0)
                await Task.Delay(20, Token);
        }

        public async ValueTask DisposeAsync()
        {
            _lifetime.Cancel();
            try { await Server; }
            catch (OperationCanceledException) { }
            finally
            {
                _lifetime.Dispose();
                Directory.Delete(_directory, recursive: true);
            }
        }
    }
}
