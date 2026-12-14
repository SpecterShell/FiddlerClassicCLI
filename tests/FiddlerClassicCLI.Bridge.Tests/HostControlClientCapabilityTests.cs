// Rejects older daemon settings contracts before mutations and preserves authentication-only requests.
using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Security.Principal;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed partial class HostControlClientTests
{
    [Fact]
    public async Task OldDaemonIsRejectedBeforeShutdownPolicyChanges()
    {
        using var server = CreateServer(out var pipeName);
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(5));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var exchange = client.ConfigureShutdownAsync(new ConfigureDaemonShutdownRequest
        { Mode = DaemonShutdownModes.Idle }, deadline.Token);
        await RespondToCapabilityCheckAsync(server, DaemonProtocol.ManagedHttpCapability, deadline.Token);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => exchange);
        Assert.Contains("does not support shutdown settings", error.Message);
    }

    [Theory]
    [InlineData("status")]
    [InlineData("configure")]
    [InlineData("startup")]
    [InlineData("enable")]
    [InlineData("disable")]
    [InlineData("authorize")]
    [InlineData("deauthorize")]
    [InlineData("disconnect")]
    public async Task OlderDaemonIsRejectedBeforeAnyHttpMutation(string operation)
    {
        using var server = CreateServer(out var pipeName);
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(5));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        Task exchange = operation switch
        {
            "status" => client.GetServiceStatusAsync(deadline.Token),
            "configure" => client.ConfigureServiceAsync(new ConfigureHttpServiceRequest
            { AuthenticationMode = HttpAuthenticationModes.None, Confirm = true }, deadline.Token),
            "startup" => client.ApplyStartupAsync(deadline.Token),
            "enable" => client.EnableServiceAsync(true, deadline.Token),
            "disable" => client.DisableServiceAsync(true, deadline.Token),
            "authorize" => client.AuthorizeClientAsync("Test client", deadline.Token),
            "deauthorize" => client.DeauthorizeClientAsync("default", deadline.Token),
            _ => client.DisconnectAsync("test-connection", deadline.Token)
        };
        await RespondToCapabilityCheckAsync(server, "managed-http-v2", deadline.Token);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => exchange);
        Assert.Contains("does not support the current MCP HTTP settings", error.Message);
        Assert.Contains("Install the matching CLI and bridge", error.Message);
        Assert.Contains("daemon stop", error.Message);
    }

    [Theory]
    [InlineData(HttpAuthenticationModes.Required)]
    [InlineData(HttpAuthenticationModes.NonLoopback)]
    [InlineData(HttpAuthenticationModes.None)]
    public async Task AuthenticationOnlySaveDoesNotSendBindingValues(string mode)
    {
        using var server = CreateServer(out var pipeName);
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(5));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var exchange = client.ConfigureServiceAsync(new ConfigureHttpServiceRequest
        { AuthenticationMode = mode, Confirm = mode == HttpAuthenticationModes.None }, deadline.Token);
        await RespondToCapabilityCheckAsync(server, DaemonProtocol.ManagedHttpCapability, deadline.Token);
        await server.WaitForConnectionAsync(deadline.Token);
        var serializer = new JavaScriptSerializer();
        var request = serializer.Deserialize<DaemonRequest>(await FrameCodec.ReadAsync(server, deadline.Token));
        Assert.Equal(DaemonProtocol.ConfigureHttpService, request.Method);
        var settings = serializer.Deserialize<ConfigureHttpServiceRequest>(request.PayloadJson);
        Assert.Null(settings.BindMode);
        Assert.Null(settings.BindAddresses);
        Assert.Null(settings.Port);
        Assert.Null(settings.StartupMode);
        Assert.Equal("managed-http-v3", DaemonProtocol.ManagedHttpCapability);
        Assert.Equal(mode, settings.AuthenticationMode);
        Assert.DoesNotContain("RequireAuthentication", request.PayloadJson);
        Assert.Equal(mode == HttpAuthenticationModes.None, settings.Confirm);
        await FrameCodec.WriteAsync(server, serializer.Serialize(new DaemonResponse
        {
            RequestId = request.RequestId,
            Success = true,
            PayloadJson = serializer.Serialize(new HttpServiceStatus { AuthenticationMode = mode })
        }), deadline.Token);
        Assert.Equal(mode, (await exchange).AuthenticationMode);
    }

    [Theory]
    [InlineData(DaemonProtocol.ManagedHttpCapability, true)]
    [InlineData("managed-http-v2", false)]
    public async Task PanelStatusUsesOneDaemonExchangeAndPreservesDaemonDiagnosticsOnCapabilityMismatch(
        string capability, bool expectService)
    {
        using var server = CreateServer(out var pipeName);
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(5));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        var task = client.GetPanelStatusAsync(deadline.Token);
        await RespondToCapabilityCheckAsync(server, capability, deadline.Token);
        var snapshot = await task;

        Assert.NotNull(snapshot.Daemon);
        Assert.Null(snapshot.DaemonError);
        if (expectService)
        {
            Assert.NotNull(snapshot.Service);
            Assert.Null(snapshot.ServiceError);
        }
        else
        {
            Assert.Null(snapshot.Service);
            Assert.IsType<InvalidOperationException>(snapshot.ServiceError);
        }
    }

    [Fact]
    public void PipeOwnerVerificationRequiresExactAccountSidAndRejectsSharedGroups()
    {
        var user = new SecurityIdentifier("S-1-5-21-3623811015-3361044348-30300820-1013");
        var otherUser = new SecurityIdentifier("S-1-5-21-3623811015-3361044348-30300820-1014");
        var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);

        Assert.True(HostControlClient.IsAllowedPipeOwner(user, user));
        Assert.False(HostControlClient.IsAllowedPipeOwner(admins, user));
        Assert.False(HostControlClient.IsAllowedPipeOwner(otherUser, user));
        Assert.False(HostControlClient.IsAllowedPipeOwner(null, user));
    }

    [Theory]
    [InlineData(DaemonProtocol.ManagedHttpCapability, 3)]
    [InlineData("managed-http-v2", 1)]
    public async Task FullPanelRefreshUsesThreeExchangesForCurrentPeerAndZeroListCallsForOldPeer(
        string capability, int expectedRequests)
    {
        var receivedMethods = new ConcurrentQueue<string>();
        using var server = CreateServer(out var pipeName);
        using var serverStop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        serverStop.CancelAfter(TimeSpan.FromSeconds(10));
        var serverTask = Task.Run(async () =>
        {
            var serializer = new JavaScriptSerializer();
            try
            {
                // Keep accepting until the panel finishes refreshing so any stray list call on an old peer is observed.
                while (!serverStop.IsCancellationRequested)
                {
                    await server.WaitForConnectionAsync(serverStop.Token);
                    var raw = await FrameCodec.ReadAsync(server, serverStop.Token);
                    var request = serializer.Deserialize<DaemonRequest>(raw!);
                    receivedMethods.Enqueue(request.Method);
                    string payloadJson = request.Method switch
                    {
                        DaemonProtocol.Status => serializer.Serialize(new DaemonStatus
                        {
                            Running = true,
                            HostVersion = "test-daemon",
                            Capabilities = new[] { capability },
                            HttpService = new HttpServiceStatus { Port = 9001 }
                        }),
                        DaemonProtocol.ListHttpClients => serializer.Serialize(new ListHttpClientsResponse()),
                        DaemonProtocol.ListHttpConnections => serializer.Serialize(new ListHttpConnectionsResponse()),
                        _ => throw new InvalidOperationException($"Unexpected method {request.Method}")
                    };
                    await FrameCodec.WriteAsync(server, serializer.Serialize(new DaemonResponse
                    {
                        RequestId = request.RequestId,
                        Success = true,
                        PayloadJson = payloadJson
                    }), serverStop.Token);
                    server.WaitForPipeDrain();
                    server.Disconnect();
                }
            }
            catch (OperationCanceledException) when (serverStop.IsCancellationRequested)
            {
            }
            catch (ObjectDisposedException) when (serverStop.IsCancellationRequested)
            {
            }
            catch (IOException) when (serverStop.IsCancellationRequested)
            {
            }
        }, TestContext.Current.CancellationToken);

        Exception? staFailure = null;
        var sta = new Thread(() =>
        {
            using var context = new WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(context);
            var localeDirectory = Path.Combine(Path.GetTempPath(), $"fiddler-panel-locale-{Guid.NewGuid():N}");
            try
            {
                var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(3));
                using var panel = new BridgeControlPanel(
                    client,
                    hostLifetime: null,
                    bridgeStatus: () => new BridgePipeStatus("test-bridge", BridgeListenerState.Listening),
                    confirm: (_, _) => false,
                    showError: _ => { },
                    localePreferences: new FiddlerClassicCLI.Localization.LocalePreferenceStore(localeDirectory));
                panel.CreateControl();
                var refresh = panel.RefreshForTestingAsync();
                var deadline = DateTime.UtcNow.AddSeconds(5);
                while (!refresh.IsCompleted && DateTime.UtcNow < deadline)
                {
                    Application.DoEvents();
                    Thread.Sleep(1);
                }
                SynchronizationContext.SetSynchronizationContext(context);
                Assert.True(refresh.IsCompleted);
                refresh.GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                staFailure = exception;
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(null);
                if (Directory.Exists(localeDirectory)) Directory.Delete(localeDirectory, recursive: true);
            }
        });
        sta.SetApartmentState(ApartmentState.STA);
        sta.Start();
        Assert.True(sta.Join(TimeSpan.FromSeconds(10)));
        serverStop.Cancel();
        Assert.Null(staFailure);
        await serverTask;

        var methods = receivedMethods.ToArray();
        Assert.Equal(expectedRequests, methods.Length);
        Assert.Equal(DaemonProtocol.Status, methods[0]);
        if (expectedRequests == 3)
        {
            Assert.Contains(DaemonProtocol.ListHttpClients, methods);
            Assert.Contains(DaemonProtocol.ListHttpConnections, methods);
        }
        else
        {
            Assert.DoesNotContain(DaemonProtocol.ListHttpClients, methods);
            Assert.DoesNotContain(DaemonProtocol.ListHttpConnections, methods);
        }
    }

    private static async Task RespondToCapabilityCheckAsync(
        NamedPipeServerStream server, string capability, CancellationToken cancellationToken)
    {
        await server.WaitForConnectionAsync(cancellationToken);
        var serializer = new JavaScriptSerializer();
        var request = serializer.Deserialize<DaemonRequest>(await FrameCodec.ReadAsync(server, cancellationToken));
        Assert.Equal(DaemonProtocol.Status, request.Method);
        await FrameCodec.WriteAsync(server, serializer.Serialize(new DaemonResponse
        {
            RequestId = request.RequestId,
            Success = true,
            PayloadJson = serializer.Serialize(new DaemonStatus
            {
                HostVersion = "test-daemon",
                Capabilities = new[] { capability },
                HttpService = new HttpServiceStatus()
            })
        }), cancellationToken);
        server.WaitForPipeDrain();
        server.Disconnect();
    }
}
