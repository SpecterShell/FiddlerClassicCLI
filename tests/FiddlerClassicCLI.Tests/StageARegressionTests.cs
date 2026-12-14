// Verifies Stage A security, concurrency, lifecycle, and validation fixes across Protocol, Daemon, HTTP, and Services.
using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Text;
using System.Text.Json;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Daemon;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed class StageARegressionTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "FiddlerClassicCLITests", "StageA", Guid.NewGuid().ToString("N"));

    public StageARegressionTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void DaemonPipeNamesAcceptsMaxLengthBridgeOverrideThroughOwnershipDerivation()
    {
        var previousPipe = Environment.GetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME");
        var previousDaemon = Environment.GetEnvironmentVariable("FIDDLER_CLASSIC_DAEMON_PIPE_NAME");
        try
        {
            var maxBridgeOverride = new string('a', 200);
            Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME", maxBridgeOverride);
            Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_DAEMON_PIPE_NAME", null);

            var daemonPipe = DaemonPipeNames.ForCurrentUser();
            Assert.Equal($"{maxBridgeOverride}.daemon.v{DaemonProtocol.Version}", daemonPipe);
            var ownershipPipe = DaemonPipeNames.OwnershipPipeName(daemonPipe);
            Assert.Equal($"{daemonPipe}.owner", ownershipPipe);
        }
        finally
        {
            Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME", previousPipe);
            Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_DAEMON_PIPE_NAME", previousDaemon);
        }
    }

    [Fact]
    public void ConfigStoreRejectsInvalidLegacyBooleanNullClientAndDefaultClientId()
    {
        var store = new ConfigStore(_directory);
        store.GetOrCreate();

        File.WriteAllText(store.ConfigPath, "{\"HttpBearerToken\":\"tok\",\"HttpRequireAuthentication\":\"true\"}");
        Assert.Throws<InvalidDataException>(() => store.GetOrCreate());

        File.WriteAllText(store.ConfigPath, "{\"HttpBearerToken\":\"tok\",\"AuthorizedHttpClients\":[null]}");
        Assert.Throws<InvalidDataException>(() => store.GetOrCreate());

        var validHash = Convert.ToBase64String(new byte[32]);
        File.WriteAllText(
            store.ConfigPath,
            $"{{\"HttpBearerToken\":\"tok\",\"AuthorizedHttpClients\":[{{\"ClientId\":\"default\",\"Name\":\"FakeDefault\",\"TokenSha256\":\"{validHash}\"}}]}}");
        Assert.Throws<InvalidDataException>(() => store.GetOrCreate());

        File.WriteAllText(
            store.ConfigPath,
            "{\"HttpBearerToken\":\"tok\",\"AuthorizedHttpClients\":[{\"ClientId\":\"c1\",\"Name\":\"NullHash\",\"TokenSha256\":null}]}");
        Assert.Throws<InvalidDataException>(() => store.GetOrCreate());
    }

    [Fact]
    public void BridgeInstallerRollsBackTransactionallyAndIgnoresLockedShadowCopiesOnUninstall()
    {
        var scriptsDir = Path.Combine(_directory, "Scripts");
        var configDir = Path.Combine(_directory, "Config");
        var env = new FiddlerEnvironment(scriptsDir, configDir);
        var installer = new BridgeInstaller(env);

        Directory.CreateDirectory(scriptsDir);
        Directory.CreateDirectory(configDir);
        File.WriteAllText(env.BridgeDestinationPath, "old-bridge");
        File.WriteAllText(env.ProtocolDestinationPath, "old-protocol");
        File.WriteAllText(env.HostLaunchRecordPath, "{\"hostVersion\":\"old\"}");

        // Inject failure AFTER publishing the third artifact (simulating ACL hardening failure)
        // and confirm all three files, including bridge-host.json, roll back cleanly.
        Assert.Throws<UnauthorizedAccessException>(() =>
        {
            using var b = new MemoryStream(Encoding.UTF8.GetBytes("new-bridge"));
            using var p = new MemoryStream(Encoding.UTF8.GetBytes("new-protocol"));
            installer.InstallCore(b, p, "{\"hostVersion\":\"new\"}", afterPublish: destination =>
            {
                if (string.Equals(destination, env.HostLaunchRecordPath, StringComparison.OrdinalIgnoreCase))
                {
                    throw new UnauthorizedAccessException("Simulated post-publish ACL failure.");
                }
            });
        });

        Assert.Equal("old-bridge", File.ReadAllText(env.BridgeDestinationPath));
        Assert.Equal("old-protocol", File.ReadAllText(env.ProtocolDestinationPath));
        Assert.Equal("{\"hostVersion\":\"old\"}", File.ReadAllText(env.HostLaunchRecordPath));

        // Complete install, then place a locked ~RF*.TMP shadow copy and verify Uninstall still succeeds.
        using (var b = new MemoryStream(Encoding.UTF8.GetBytes("new-bridge")))
        using (var p = new MemoryStream(Encoding.UTF8.GetBytes("new-protocol")))
        {
            installer.InstallCore(b, p, "{\"hostVersion\":\"new\"}");
        }

        var lockedShadow = Path.Combine(scriptsDir, FiddlerEnvironment.BridgeAssemblyName + "~RF1234.TMP");
        using var holdLock = new FileStream(lockedShadow, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);

        var removed = installer.Uninstall();
        Assert.Contains(env.BridgeDestinationPath, removed);
        Assert.Contains(env.ProtocolDestinationPath, removed);
        Assert.Contains(env.HostLaunchRecordPath, removed);
        Assert.False(File.Exists(env.BridgeDestinationPath));
        Assert.False(File.Exists(env.ProtocolDestinationPath));
        Assert.False(File.Exists(env.HostLaunchRecordPath));
    }

    [Fact]
    public void HttpEndpointResolverHandlesNullAndMalformedBindAddresses()
    {
        var nullStatus = new HttpServiceStatus
        {
            BindMode = HttpBindModes.Selected,
            BindAddresses = null!,
            Port = 8877
        };
        var populatedNull = HttpEndpointResolver.Populate(nullStatus, () => Array.Empty<HttpEndpointResolver.Adapter>());
        Assert.Empty(populatedNull.BindAddresses);
        Assert.Equal(string.Empty, populatedNull.LoopbackEndpoint);

        var malformedStatus = new HttpServiceStatus
        {
            BindMode = HttpBindModes.Selected,
            BindAddresses = ["not-an-ip", null!, "::1", "127.0.0.1"],
            Port = 8877
        };
        var populatedMalformed = HttpEndpointResolver.Populate(malformedStatus, () => Array.Empty<HttpEndpointResolver.Adapter>());
        Assert.Equal(["127.0.0.1"], populatedMalformed.BindAddresses);
        Assert.Equal(["http://127.0.0.1:8877/mcp"], populatedMalformed.Endpoints);
        Assert.Empty(populatedMalformed.LanEndpoints);
    }

    [Fact]
    public async Task SessionExportServiceRejectsNullHarPathWithLocalizedArgumentException()
    {
        var exporter = new SessionExportService(new DummyBridgeClient());
        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            exporter.ExportHarAsync(new ListSessionsRequest(), null!, overwrite: false, confirmOverwrite: false, TestContext.Current.CancellationToken));
        Assert.False(error is ArgumentNullException);
    }

    [Fact]
    public void HttpCredentialManagerInvalidatesCacheOnSameTimestampAndSameLengthReplacementAndPrunesLastSeen()
    {
        var store = new ConfigStore(_directory);
        var original = store.GetOrCreate();
        var pinnedTimestamp = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(store.ConfigPath, pinnedTimestamp);
        var originalLength = new FileInfo(store.ConfigPath).Length;

        var manager = new HttpCredentialManager(store);
        Assert.NotNull(manager.Authenticate("Bearer " + original.HttpBearerToken));

        // Rotate ONLY the default token and pin the exact same timestamp; file length stays identical too,
        // proving GetFileInformationByHandle file-identity invalidation works independently of mtime and length.
        var rotated = store.RotateToken();
        File.SetLastWriteTimeUtc(store.ConfigPath, pinnedTimestamp);
        Assert.Equal(originalLength, new FileInfo(store.ConfigPath).Length);
        Assert.Null(manager.Authenticate("Bearer " + original.HttpBearerToken));
        Assert.NotNull(manager.Authenticate("Bearer " + rotated.HttpBearerToken));

        // Authorize a named client, record LastSeen, then deauthorize and verify LastSeen is pruned on reload.
        var named = store.AuthorizeClient("TempClient");
        Assert.NotNull(manager.Authenticate("Bearer " + named.Token));
        Assert.NotNull(manager.GetLastSeen(named.Client.ClientId));
        store.DeauthorizeClient(named.Client.ClientId);
        Assert.Null(manager.Authenticate("Bearer " + named.Token));
        Assert.Null(manager.GetLastSeen(named.Client.ClientId));

        // Large (>256 byte) bearer token uses pooled path cleanly without throwing.
        Assert.Null(manager.Authenticate("Bearer " + new string('x', 1024)));
    }

    [Fact]
    public async Task DaemonStopCommitsEvenWhenClientDisconnectsBeforeReadingResponse()
    {
        var pipeName = "daemon-stop-disconnect-" + Guid.NewGuid().ToString("N");
        var store = new ConfigStore(Path.Combine(_directory, "daemon-stop"));
        var server = new DaemonServer(pipeName, TimeSpan.FromSeconds(2), store);
        using var lifetime = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var runTask = server.RunAsync(lifetime.Token);

        var client = new DaemonClient("must-not-launch.exe", pipeName, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2));
        DaemonStatus? ready = null;
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (ready is null && DateTime.UtcNow < deadline)
        {
            try { ready = await client.TryGetStatusAsync(lifetime.Token); }
            catch (DaemonClientException) { }
            if (ready is null) await Task.Delay(25, lifetime.Token);
        }
        Assert.NotNull(ready);

        // Send a valid Stop request and immediately close the pipe without waiting for the response.
        using (var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous))
        {
            await pipe.ConnectAsync(2000, lifetime.Token);
            var stopRequest = JsonSerializer.Serialize(new DaemonRequest
            {
                RequestId = "stop-disconnect-1",
                Method = DaemonProtocol.Stop,
                PayloadJson = "{}"
            });
            await FrameCodec.WriteAsync(pipe, stopRequest, lifetime.Token);
        }

        // Daemon must still exit cleanly rather than wedging forever.
        var completed = await Task.WhenAny(runTask, Task.Delay(TimeSpan.FromSeconds(5), lifetime.Token));
        Assert.Same(runTask, completed);
        await runTask;
    }

    [Fact]
    public async Task DaemonServerFailsClosedWhenControlPipeIsSquattedBeforeHttpStartup()
    {
        var pipeName = "daemon-squatted-" + Guid.NewGuid().ToString("N");
        var port = ReserveFreePort();
        var store = new ConfigStore(Path.Combine(_directory, "daemon-squatted"));
        store.ConfigureHttpService(new ConfigureHttpServiceRequest
        {
            BindMode = HttpBindModes.Loopback,
            Port = port,
            StartupMode = HttpStartupModes.LastState
        });
        store.SetHttpServiceEnabled(true);
        using var squatter = new NamedPipeServerStream(
            pipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);

        var server = new DaemonServer(pipeName, TimeSpan.FromSeconds(2), store);
        var exception = await Assert.ThrowsAnyAsync<Exception>(() => server.RunAsync(TestContext.Current.CancellationToken));
        Assert.True(exception is IOException or UnauthorizedAccessException, $"Unexpected exception type: {exception.GetType().FullName}");

        // Confirm managed HTTP was never started on the configured port.
        using var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, port);
        probe.Start();
        probe.Stop();
    }

    [Fact]
    public async Task DaemonClientAndBridgeClientRejectExplicitNullJsonPayloadsAndMalformedRelayedJson()
    {
        // 1. Explicit null Capabilities in DaemonStatus -> InvalidRequest.
        var pipeName1 = "daemon-null-caps-" + Guid.NewGuid().ToString("N");
        using (var server = new NamedPipeServerStream(pipeName1, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
        using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        {
            var client = new DaemonClient("must-not-launch.exe", pipeName1, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
            var probe = client.TryGetStatusAsync(deadline.Token);
            await server.WaitForConnectionAsync(deadline.Token);
            var request = JsonSerializer.Deserialize<DaemonRequest>((await FrameCodec.ReadAsync(server, deadline.Token))!,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            var nullCapsResponse = $"{{\"protocolVersion\":{DaemonProtocol.Version},\"requestId\":\"{request.RequestId}\",\"success\":true,\"payloadJson\":\"{{\\\"running\\\":true,\\\"capabilities\\\":null}}\"}}";
            await FrameCodec.WriteAsync(server, nullCapsResponse, deadline.Token);
            var error = await Assert.ThrowsAsync<DaemonClientException>(() => probe);
            Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
        }

        // 2. Explicit null PayloadJson in DaemonResponse -> InvalidRequest.
        var pipeName2 = "daemon-null-payload-" + Guid.NewGuid().ToString("N");
        using (var server = new NamedPipeServerStream(pipeName2, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
        using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        {
            var client = new DaemonClient("must-not-launch.exe", pipeName2, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
            var probe = client.TryGetStatusAsync(deadline.Token);
            await server.WaitForConnectionAsync(deadline.Token);
            var request = JsonSerializer.Deserialize<DaemonRequest>((await FrameCodec.ReadAsync(server, deadline.Token))!,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            var nullPayloadResponse = $"{{\"protocolVersion\":{DaemonProtocol.Version},\"requestId\":\"{request.RequestId}\",\"success\":true,\"payloadJson\":null}}";
            await FrameCodec.WriteAsync(server, nullPayloadResponse, deadline.Token);
            var error = await Assert.ThrowsAsync<DaemonClientException>(() => probe);
            Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
        }

        // 3. Malformed relayed bridge JSON -> BridgeClientException(InvalidRequest) via DaemonBridgeClient,
        //    and direct relay connects in one round trip without launching or retrying after disconnect.
        var pipeName3 = "daemon-malformed-relay-" + Guid.NewGuid().ToString("N");
        using (var server = new NamedPipeServerStream(pipeName3, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
        using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        {
            var bridgeClient = new DaemonBridgeClient(new DaemonClient("must-not-launch.exe", pipeName3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1)));
            var call = bridgeClient.SendAsync<EmptyRequest, StatusResponse>(Operations.GetStatus, new EmptyRequest(), deadline.Token);
            await server.WaitForConnectionAsync(deadline.Token);
            var request = JsonSerializer.Deserialize<DaemonRequest>((await FrameCodec.ReadAsync(server, deadline.Token))!,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            Assert.Equal(DaemonProtocol.Relay, request.Method);
            var malformedBridgePayload = JsonSerializer.Serialize(new DaemonResponse
            {
                RequestId = request.RequestId,
                Success = true,
                PayloadJson = "{not-valid-bridge-json"
            });
            await FrameCodec.WriteAsync(server, malformedBridgePayload, deadline.Token);
            var error = await Assert.ThrowsAsync<BridgeClientException>(() => call);
            Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
        }
    }

    [Fact]
    public async Task DaemonServerReturnsCompactCorrelatedErrorWhenRelayEnvelopeExceedsFrameLimit()
    {
        var previousBridgePipe = Environment.GetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME");
        var bridgePipeName = "bridge-oversized-reply-" + Guid.NewGuid().ToString("N");
        var daemonPipeName = "daemon-oversized-reply-" + Guid.NewGuid().ToString("N");
        Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME", bridgePipeName);
        try
        {
            var store = new ConfigStore(Path.Combine(_directory, "daemon-oversize"));
            var server = new DaemonServer(daemonPipeName, TimeSpan.FromSeconds(5), store);
            using var lifetime = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var daemonTask = server.RunAsync(lifetime.Token);

            using var fakeBridge = new NamedPipeServerStream(bridgePipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            var bridgeResponder = Task.Run(async () =>
            {
                await fakeBridge.WaitForConnectionAsync(lifetime.Token);
                var bridgeReqJson = await FrameCodec.ReadAsync(fakeBridge, lifetime.Token);
                var bridgeReq = JsonSerializer.Deserialize<BridgeRequest>(bridgeReqJson!, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
                // Construct a valid ~7.2 MiB BridgeResponse whose escaped quotes expand past 8 MiB
                // when nested inside DaemonResponse.PayloadJson.
                var relaxed = new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                var validQuotePayload = JsonSerializer.Serialize(new string('"', 1_800_000), relaxed);
                var reply = JsonSerializer.Serialize(new BridgeResponse
                {
                    ProtocolVersion = ProtocolConstants.Version,
                    RequestId = bridgeReq.RequestId,
                    Success = true,
                    PayloadJson = validQuotePayload
                }, relaxed);
                Assert.True(Encoding.UTF8.GetByteCount(reply) <= ProtocolConstants.MaxFrameBytes);
                await FrameCodec.WriteAsync(fakeBridge, reply, lifetime.Token);
            }, lifetime.Token);

            var client = new DaemonClient("must-not-launch.exe", daemonPipeName, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5));
            DaemonStatus? ready = null;
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (ready is null && DateTime.UtcNow < deadline)
            {
                try { ready = await client.TryGetStatusAsync(lifetime.Token); }
                catch (DaemonClientException) { }
                if (ready is null) await Task.Delay(25, lifetime.Token);
            }
            Assert.NotNull(ready);

            var encoded = BridgeMessageCodec.CreateRequest(Operations.GetStatus, new EmptyRequest());
            var error = await Assert.ThrowsAsync<DaemonClientException>(() => client.RelayAsync(encoded.Json, lifetime.Token));
            Assert.Equal(ErrorCodes.InvalidRequest, error.Code);

            await bridgeResponder;
            lifetime.Cancel();
            await daemonTask;
        }
        finally
        {
            Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME", previousBridgePipe);
        }
    }

    [Fact]
    public async Task NamedPipeBridgeClientFailsFastWithUnavailableWhenBridgePipeIsAbsent()
    {
        var previousPipe = Environment.GetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME");
        try
        {
            Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME", "absent-bridge-" + Guid.NewGuid().ToString("N"));
            var client = new NamedPipeBridgeClient(timeout: TimeSpan.FromSeconds(30), connectTimeout: TimeSpan.FromMilliseconds(200));
            var stopwatch = Stopwatch.StartNew();
            var error = await Assert.ThrowsAsync<BridgeClientException>(() =>
                client.SendAsync<EmptyRequest, StatusResponse>(Operations.GetStatus, new EmptyRequest(), TestContext.Current.CancellationToken));
            stopwatch.Stop();

            Assert.Equal(ErrorCodes.Unavailable, error.Code);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"Expected fast unavailable failure, elapsed {stopwatch.Elapsed}.");
        }
        finally
        {
            Environment.SetEnvironmentVariable("FIDDLER_CLASSIC_PIPE_NAME", previousPipe);
        }
    }

    [Fact]
    public async Task McpHostStartHttpAsyncIgnoresUntrustedCurrentDirectoryAppSettingsAndEnvironment()
    {
        var previousCwd = Environment.CurrentDirectory;
        var previousUrls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
        var previousKestrel = Environment.GetEnvironmentVariable("Kestrel__Endpoints__Injected__Url");
        var untrustedDir = Path.Combine(_directory, "untrusted-cwd");
        Directory.CreateDirectory(untrustedDir);
        // Deliberately invalid Kestrel section + env vars that would crash or override listeners under CreateBuilder().
        File.WriteAllText(
            Path.Combine(untrustedDir, "appsettings.json"),
            "{\"Kestrel\":{\"Endpoints\":{\"Bad\":{\"Url\":\"http://256.256.256.256:99999\"}}}}");
        try
        {
            Environment.CurrentDirectory = untrustedDir;
            Environment.SetEnvironmentVariable("ASPNETCORE_URLS", "http://256.256.256.256:99998");
            Environment.SetEnvironmentVariable("Kestrel__Endpoints__Injected__Url", "http://256.256.256.256:99997");
            var port = ReserveFreePort();
            await using var server = await McpHost.StartHttpAsync(
                IPAddress.Loopback,
                port,
                new SingleTokenCredentialProvider("test-token"),
                new HttpConnectionRegistry(),
                TestContext.Current.CancellationToken);
            // Concurrent StopAsync and DisposeAsync must both complete cleanly without throwing.
            await Task.WhenAll(server.StopAsync(), server.DisposeAsync().AsTask());
        }
        finally
        {
            Environment.CurrentDirectory = previousCwd;
            Environment.SetEnvironmentVariable("ASPNETCORE_URLS", previousUrls);
            Environment.SetEnvironmentVariable("Kestrel__Endpoints__Injected__Url", previousKestrel);
        }
    }

    [Fact]
    public async Task FiddlerAppServiceCloseAsyncSucceedsWhenProcessExitsBeforeCloseMainWindow()
    {
        var process = new RacingExitProcess();
        var service = new FiddlerAppService(new SingleProcessPlatform(process));
        var result = await service.CloseAsync(
            processId: null,
            timeoutSeconds: 5,
            confirmed: true,
            restart: false,
            executablePath: null,
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal("close", result.Action);
        Assert.True(result.Changed);
        Assert.False(result.Running);
    }

    private static int ReserveFreePort()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }

    private sealed class DummyBridgeClient : IBridgeClient
    {
        public Task<TResponse> SendAsync<TRequest, TResponse>(string operation, TRequest request, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Bridge should not be called.");
    }

    private sealed class RacingExitProcess : IFiddlerAppProcess
    {
        private bool _exited;
        public FiddlerAppProcessInfo Info { get; } = new(4242, @"C:\Tools\Fiddler\Fiddler.exe", "6.0.20261.7291", true);
        public bool HasExited => _exited;
        public bool CloseMainWindow()
        {
            _exited = true;
            return false;
        }
        public Task WaitForExitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public void Dispose() { }
    }

    private sealed class SingleProcessPlatform(IFiddlerAppProcess process) : IFiddlerAppPlatform
    {
        public IReadOnlyList<FiddlerInstallation> FindInstallations(string? executablePath) => Array.Empty<FiddlerInstallation>();
        public IReadOnlyList<IFiddlerAppProcess> GetProcesses() => [process];
        public IDisposable AcquireOperation() => new NoopDisposable();
        public int Start(string executablePath) => throw new InvalidOperationException();
        private sealed class NoopDisposable : IDisposable { public void Dispose() { } }
    }
}
