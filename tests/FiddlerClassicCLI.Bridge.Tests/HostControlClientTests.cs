// Verifies complete daemon exchange deadlines and cancellation against isolated named-pipe peers.
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Web.Script.Serialization;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed partial class HostControlClientTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TimesOutAConnectedPeerThatNeverCompletesItsResponse(bool partialFrame)
    {
        using var server = CreateServer(out var pipeName);
        // The exchange deadline includes cold-start serialization and pipe scheduling on CI.
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(5));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        // Framework pipe reads need disposal to interrupt pending I/O if the test deadline expires.
        using var abortOnCancellation = deadline.Token.Register(server.Dispose);
        var connection = server.WaitForConnectionAsync(deadline.Token);
        var exchange = client.GetServiceStatusAsync(deadline.Token);
        await connection;
        Assert.NotNull(await FrameCodec.ReadAsync(server, deadline.Token));
        if (partialFrame)
        {
            // A valid header followed by a truncated body must obey the same exchange deadline.
            var prefix = BitConverter.GetBytes(100);
            await server.WriteAsync(prefix, 0, prefix.Length, deadline.Token);
            await server.FlushAsync(deadline.Token);
        }

        var error = await Assert.ThrowsAsync<TimeoutException>(() => exchange);
        Assert.Contains("operation may have completed", error.Message);
        Assert.False(deadline.IsCancellationRequested);
    }

    [Fact]
    public async Task CancelsAConnectedPeerWithoutReportingATimeout()
    {
        using var server = CreateServer(out var pipeName);
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(10));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var cancellation = new CancellationTokenSource();
        var exchange = client.GetServiceStatusAsync(cancellation.Token);
        await server.WaitForConnectionAsync(deadline.Token);
        await FrameCodec.ReadAsync(server, deadline.Token);
        cancellation.Cancel();

        Assert.Same(exchange, await Task.WhenAny(exchange, Task.Delay(3000, deadline.Token)));
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => exchange);
        Assert.Equal(cancellation.Token, error.CancellationToken);
    }

    [Fact]
    public async Task ReturnsACorrelatedResponseBeforeTheDeadline()
    {
        using var server = CreateServer(out var pipeName);
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(3));
        Assert.Equal(pipeName, client.PipeName);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var exchange = client.GetServiceStatusAsync(deadline.Token);
        await server.WaitForConnectionAsync(deadline.Token);
        var serializer = new JavaScriptSerializer();
        var request = serializer.Deserialize<DaemonRequest>(await FrameCodec.ReadAsync(server, deadline.Token));
        await FrameCodec.WriteAsync(server, serializer.Serialize(new DaemonResponse
        {
            RequestId = request.RequestId,
            Success = true,
            PayloadJson = serializer.Serialize(new DaemonStatus
            {
                Capabilities = new[] { DaemonProtocol.ManagedHttpCapability },
                HttpService = new HttpServiceStatus { Port = 9001 }
            })
        }), deadline.Token);
        Assert.Equal(9001, (await exchange).Port);
    }

    [Fact]
    public async Task BoundsConnectionEstablishment()
    {
        var client = new HostControlClient("absent-daemon-test-" + Guid.NewGuid().ToString("N"), TimeSpan.FromMilliseconds(100));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        await Assert.ThrowsAsync<TimeoutException>(() => client.GetServiceStatusAsync(deadline.Token));
        Assert.False(deadline.IsCancellationRequested);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SendsStartupAndCompleteConfigurationContracts(bool startup)
    {
        using var server = CreateServer(out var pipeName);
        var client = new HostControlClient(pipeName, TimeSpan.FromSeconds(5));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var configuration = new ConfigureHttpServiceRequest
        {
            BindMode = HttpBindModes.Selected,
            BindAddresses = new[] { "127.0.0.1", "10.0.0.2" },
            Port = 9012,
            StartupMode = HttpStartupModes.Enabled,
            AuthenticationMode = HttpAuthenticationModes.None,
            Confirm = true
        };
        var exchange = startup ? client.ApplyStartupAsync(deadline.Token) : client.ConfigureServiceAsync(configuration, deadline.Token);
        await RespondToCapabilityCheckAsync(server, DaemonProtocol.ManagedHttpCapability, deadline.Token);
        await server.WaitForConnectionAsync(deadline.Token);
        var serializer = new JavaScriptSerializer();
        var request = serializer.Deserialize<DaemonRequest>(await FrameCodec.ReadAsync(server, deadline.Token));
        Assert.Equal(startup ? DaemonProtocol.ApplyHttpStartup : DaemonProtocol.ConfigureHttpService, request.Method);
        if (!startup)
        {
            var payload = serializer.Deserialize<ConfigureHttpServiceRequest>(request.PayloadJson);
            Assert.Equal(configuration.BindMode, payload.BindMode);
            Assert.Equal(configuration.BindAddresses, payload.BindAddresses);
            Assert.Equal(configuration.Port, payload.Port);
            Assert.Equal(configuration.StartupMode, payload.StartupMode);
            Assert.Equal(HttpAuthenticationModes.None, payload.AuthenticationMode);
            Assert.True(payload.Confirm);
        }
        await FrameCodec.WriteAsync(server, serializer.Serialize(new DaemonResponse
        {
            RequestId = request.RequestId,
            Success = true,
            PayloadJson = serializer.Serialize(new HttpServiceStatus { AuthenticationMode = HttpAuthenticationModes.None, StartupMode = HttpStartupModes.Enabled })
        }), deadline.Token);
        var result = await exchange;
        Assert.Equal(HttpAuthenticationModes.None, result.AuthenticationMode);
        Assert.Equal(HttpStartupModes.Enabled, result.StartupMode);
    }

    [Fact]
    public void ReadLaunchRecordBoundsFileSizeAndHandlesUtf8Bom()
    {
        var directory = Path.Combine(Path.GetTempPath(), "fiddler-launch-record-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var validPath = Path.Combine(directory, "valid.json");
            File.WriteAllText(
                validPath,
                "{\"HostExecutablePath\":\"C:\\\\Tools\\\\fiddler-classic-cli.exe\",\"HostVersion\":\"1.0.0\"}",
                new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            var record = HostControlClient.ReadLaunchRecord(validPath);
            Assert.NotNull(record);
            Assert.Equal(@"C:\Tools\fiddler-classic-cli.exe", record!.HostExecutablePath);

            var oversizedPath = Path.Combine(directory, "oversized.json");
            File.WriteAllText(oversizedPath, new string(' ', HostControlClient.MaxLaunchRecordBytes + 64));
            Assert.Null(HostControlClient.ReadLaunchRecord(oversizedPath));

            // Exact byte boundary: MaxLaunchRecordBytes succeeds, MaxLaunchRecordBytes + 1 is rejected.
            const string baseJson = "{\"HostExecutablePath\":\"C:\\\\Tools\\\\fiddler-classic-cli.exe\",\"HostVersion\":\"1.0.0\"}";
            var utf8NoBom = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var exactPad = HostControlClient.MaxLaunchRecordBytes - utf8NoBom.GetByteCount(baseJson);
            var exactBoundaryPath = Path.Combine(directory, "exact-boundary.json");
            File.WriteAllText(exactBoundaryPath, baseJson + new string(' ', exactPad), utf8NoBom);
            Assert.Equal(HostControlClient.MaxLaunchRecordBytes, new FileInfo(exactBoundaryPath).Length);
            var exactRecord = HostControlClient.ReadLaunchRecord(exactBoundaryPath);
            Assert.NotNull(exactRecord);
            Assert.Equal(@"C:\Tools\fiddler-classic-cli.exe", exactRecord!.HostExecutablePath);

            var overByOnePath = Path.Combine(directory, "over-by-one.json");
            File.WriteAllText(overByOnePath, baseJson + new string(' ', exactPad + 1), utf8NoBom);
            Assert.Equal(HostControlClient.MaxLaunchRecordBytes + 1, new FileInfo(overByOnePath).Length);
            Assert.Null(HostControlClient.ReadLaunchRecord(overByOnePath));

            var malformedPath = Path.Combine(directory, "malformed.json");
            File.WriteAllText(malformedPath, "{ not valid json");
            Assert.Null(HostControlClient.ReadLaunchRecord(malformedPath));
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(@"C:\Tools\fiddler-classic-cli.exe", true)]
    [InlineData(@"D:/Tools/fiddler-classic-cli.EXE", true)]
    [InlineData(@"\\attacker\share\fiddler-classic-cli.exe", false)]
    [InlineData(@"//attacker/share/fiddler-classic-cli.exe", false)]
    [InlineData(@"\\?\C:\Tools\fiddler-classic-cli.exe", false)]
    [InlineData(@"\Tools\fiddler-classic-cli.exe", false)]
    [InlineData(@"C:fiddler-classic-cli.exe", false)]
    [InlineData(@"C:\Tools\fiddler-classic-cli.cmd", false)]
    [InlineData(@"C:\Tools\fiddler-classic-cli.bat", false)]
    [InlineData("", false)]
    public void ExecutablePathValidationRejectsUncDeviceDriveRelativeAndNonExePaths(string path, bool expected)
    {
        Assert.Equal(expected, HostControlClient.IsValidExecutablePath(path));
    }

    [Fact]
    public void RequireLaunchRecordRejectsUncAndMissingExecutables()
    {
        Assert.Throws<InvalidOperationException>(() =>
            HostControlClient.RequireLaunchRecord(new HostLaunchRecord
            {
                HostExecutablePath = @"\\server\share\fiddler-classic-cli.exe"
            }));
        Assert.Throws<InvalidOperationException>(() =>
            HostControlClient.RequireLaunchRecord(new HostLaunchRecord
            {
                HostExecutablePath = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.exe")
            }));
    }

    private static NamedPipeServerStream CreateServer(out string pipeName)
    {
        pipeName = "fiddler-control-test-" + Guid.NewGuid().ToString("N");
        using var identity = WindowsIdentity.GetCurrent();
        var userSid = identity.User!;
        var security = new PipeSecurity();
        security.SetOwner(userSid);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new PipeAccessRule(
            userSid,
            PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
            AccessControlType.Allow));
        return new NamedPipeServerStream(
            pipeName,
            PipeDirection.InOut,
            1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            0,
            0,
            security);
    }
}
