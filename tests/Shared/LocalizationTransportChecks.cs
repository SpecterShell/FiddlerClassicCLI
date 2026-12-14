// Verifies both pipe clients restore optional resource metadata while preserving canonical wire failures.
using System.IO.Pipes;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
#if NETFRAMEWORK
using System.Web.Script.Serialization;
using FiddlerClassicCLI.Bridge;
#else
using System.Text.Json;
using FiddlerClassicCLI.Host.Daemon;
#endif

namespace FiddlerClassicCLI.Localization.Tests;

public sealed class LocalizationTransportChecks
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ClientRetainsCanonicalEnglishAndLocalizesOnlyKnownMetadata(bool includeMetadata)
    {
        var pipeName = "locale-contract-" + Guid.NewGuid().ToString("N");
#if NETFRAMEWORK
        using var server = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, BridgeServer.CreateCurrentUserPipeSecurity());
#else
        using var server = OperatingSystem.IsWindows()
            ? NamedPipeServerStreamAcl.Create(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous, 0, 0, DaemonServer.CreateCurrentUserPipeSecurity())
            : new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
#endif
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
#if NETFRAMEWORK
        var serializer = new JavaScriptSerializer();
        string Serialize(object value) => serializer.Serialize(value);
        DaemonRequest Deserialize(string json) => serializer.Deserialize<DaemonRequest>(json);
        Task exchange = new HostControlClient(pipeName, TimeSpan.FromSeconds(5)).GetDaemonStatusAsync(deadline.Token);
#else
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        string Serialize(object value) => JsonSerializer.Serialize(value, options);
        DaemonRequest Deserialize(string json) => JsonSerializer.Deserialize<DaemonRequest>(json, options)!;
        Task exchange = new DaemonClient("must-not-launch.exe", pipeName,
            TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5)).TryGetStatusAsync(deadline.Token);
#endif
        await server.WaitForConnectionAsync(deadline.Token);
        var request = Deserialize((await FrameCodec.ReadAsync(server, deadline.Token))!);
        var error = new BridgeError { Code = ErrorCodes.InvalidRequest, Message = "Header name 'Bad Name' is invalid." };
        if (includeMetadata)
        {
            error.ResourceKey = "Validation.HeaderName";
            error.MessageArguments = new[] { "Bad Name" };
        }
        await FrameCodec.WriteAsync(server, Serialize(new DaemonResponse
        {
            RequestId = request.RequestId,
            Success = false,
            Error = error
        }), deadline.Token);
        var received = await Assert.ThrowsAnyAsync<Exception>(() => exchange);
        Assert.Equal(error.Message, received.Message);
        Assert.Equal(includeMetadata ? "标头名称“Bad Name”无效。" : error.Message,
            new LocaleCatalog("zh-CN").FormatError(received));
        Assert.Equal(error.Message, new LocaleCatalog("en-US").FormatError(received));
    }
}
