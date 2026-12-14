// Verifies backend resource identities without changing canonical JSON or probing live processes.
using System.ComponentModel;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text.Json;
using FiddlerClassicCLI.Host.Bridge;
using FiddlerClassicCLI.Host.Mcp;
using FiddlerClassicCLI.Host.Services;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;
using Microsoft.AspNetCore.Connections;

namespace FiddlerClassicCLI.Tests;

public sealed class HostLocalizationBackendTests : IDisposable
{
    private readonly string _originalLocale = ResourceText.Locale;

    [Fact]
    public void ListenerValidationPreservesCodeAndInvariantArguments()
    {
        ResourceText.Locale = "zh-Hans";
        var error = Assert.Throws<HttpAdministrationException>(() => HttpListenerSettings.Validate(new HostConfiguration
        {
            HttpBindAddresses = new string[HttpListenerLimits.MaximumSelectedAddresses + 1]
        }));
        var identity = new BridgeError();
        ResourceErrors.Apply(identity, error);

        Assert.Equal(ErrorCodes.InvalidRequest, error.Code);
        Assert.Equal("Choose at most 16 IPv4 listener addresses.", error.Message);
        Assert.Equal("HostSettings.TooManyListenerAddresses", identity.ResourceKey);
        Assert.NotNull(identity.MessageArguments);
        Assert.Equal(["16"], identity.MessageArguments!);
        Assert.Equal("最多选择 16 个 IPv4 监听地址。", ResourceErrors.Localize(error, "zh-Hans"));
    }

    [Theory]
    [InlineData(HttpAuthenticationModes.Required, "HostSettings.RemoteExposureWarning")]
    [InlineData(HttpAuthenticationModes.None, "HostSettings.AnonymousExposureWarning")]
    public void ExposureWarningsCarryConfirmationIdentity(string authenticationMode, string key)
    {
        ResourceText.Locale = "zh-Hans";
        var error = HttpListenerSettings.ExposureWarning(new HostConfiguration
        {
            HttpAuthenticationMode = authenticationMode
        });
        var identity = new BridgeError();
        ResourceErrors.Apply(identity, error);

        Assert.Equal(ErrorCodes.ConfirmationRequired, error.Code);
        Assert.Equal(key, identity.ResourceKey);
        Assert.Equal(ResourceText.English(key), error.Message);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get(key), ResourceErrors.Localize(error, "zh-Hans"));
        Assert.NotEqual(error.Message, ResourceErrors.Localize(error, "zh-Hans"));
    }

    [Fact]
    public async Task DiagnosticGuidanceTranslatesWithoutExpandingJsonOrCopyingPeerErrors()
    {
        ResourceText.Locale = "zh-Hans";
        const string secret = "SYNTHETIC_PEER_ERROR_SENTINEL";
        var service = new DiagnosticExportService(
            _ => throw ResourceErrors.Attach(new BridgeClientException(ErrorCodes.Timeout, secret),
                "HostSettings.DefaultClientName", secret),
            _ => Task.FromResult<DaemonStatus?>(null));
        var report = await service.CollectAsync(TestContext.Current.CancellationToken);
        var error = Assert.Single(report.Errors);

        Assert.Equal("HostDiagnostics.Timeout", error.ResourceKey);
        Assert.Null(error.MessageArguments);
        Assert.Equal("Retry the diagnostic export and check that the affected process is responsive.", error.Message);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get(error.ResourceKey!), error.Display());
        Assert.Equal(error.Message, error.Display("en"));

        var json = JsonSerializer.Serialize(report, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotContain(secret, json);
        using var document = JsonDocument.Parse(json);
        var exportedError = document.RootElement.GetProperty("errors")[0];
        Assert.Equal(["component", "code", "message"], exportedError.EnumerateObject().Select(property => property.Name));
        Assert.Equal(error.Message, exportedError.GetProperty("message").GetString());
    }

    [Fact]
    public void DiagnosticDisplayFallsBackWhenIdentityIsAbsentOrUnknown()
    {
        var error = new DiagnosticError("status", ErrorCodes.Internal, "Original English guidance.");

        Assert.Equal(error.Message, error.Display("zh-Hans"));
        Assert.Equal(error.Message, (error with { ResourceKey = "HostDiagnostics.Missing" }).Display("zh-Hans"));
        Assert.Equal(error.Message, (error with { ResourceKey = new string('x', 257) }).Display("zh-Hans"));
    }

    [Fact]
    public async Task InvalidDiagnosticDestinationCarriesIdentityBeforeProbing()
    {
        ResourceText.Locale = "zh-Hans";
        var service = new DiagnosticExportService(
            _ => throw new InvalidOperationException("Unexpected status probe."),
            _ => throw new InvalidOperationException("Unexpected daemon probe."));
        var error = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ExportAsync("-", TestContext.Current.CancellationToken));
        var identity = new BridgeError();
        ResourceErrors.Apply(identity, error);

        Assert.Equal("outputPath", error.ParamName);
        Assert.Equal("HostDiagnostics.InvalidOutputPath", identity.ResourceKey);
        Assert.StartsWith(ResourceText.English(identity.ResourceKey!), error.Message);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get(identity.ResourceKey!), ResourceErrors.Localize(error, "zh-Hans"));
    }

    [Theory]
    [InlineData("connection", "HostDiagnostics.ConnectionDisconnected")]
    [InlineData("client", "HostDiagnostics.CredentialDeauthorized")]
    [InlineData("all", "HostDiagnostics.HttpServiceStopping")]
    public async Task ConnectionAbortReasonsRetainEnglishAndCarryIdentity(string action, string key)
    {
        ResourceText.Locale = "zh-Hans";
        var registry = new HttpConnectionRegistry();
        await using var connection = new RecordingConnection();
        await registry.TrackAsync(connection, context =>
        {
            registry.BeginRequest(context.ConnectionId, new HttpClientIdentity("synthetic-client", "Synthetic client"));
            Assert.Equal("unknown", Assert.Single(registry.List().Connections).RemoteEndpoint);
            switch (action)
            {
                case "connection": Assert.True(registry.Disconnect(context.ConnectionId)); break;
                case "client": Assert.Equal(1, registry.DisconnectClient("synthetic-client")); break;
                default: registry.DisconnectAll(); break;
            }
            return Task.CompletedTask;
        });
        var error = Assert.IsType<ConnectionAbortedException>(connection.Reason);
        var identity = new BridgeError();
        ResourceErrors.Apply(identity, error);

        Assert.Equal(key, identity.ResourceKey);
        Assert.Equal(ResourceText.English(key), error.Message);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get(key), ResourceErrors.Localize(error, "zh-Hans"));
        Assert.Equal(0, registry.Count);
    }

    [Fact]
    public void ProjectOwnedLabelsAndSchemaDescriptionsStayEnglish()
    {
        ResourceText.Locale = "zh-Hans";
        var adapters = new[]
        {
            new HttpEndpointResolver.Adapter(OperationalStatus.Up, NetworkInterfaceType.Ethernet,
                () => [IPAddress.Parse("192.0.2.1")]),
            new HttpEndpointResolver.Adapter(OperationalStatus.Up, NetworkInterfaceType.Ethernet,
                () => [IPAddress.Parse("192.0.2.2")], "OS supplied name")
        };
        var choices = HttpEndpointResolver.ReadInterfaceAddresses(() => adapters);
        Assert.Equal("Loopback", Assert.Single(choices, item => item.Address == "127.0.0.1").AdapterName);
        Assert.Equal("Network adapter", Assert.Single(choices, item => item.Address == "192.0.2.1").AdapterName);
        Assert.Equal("OS supplied name", Assert.Single(choices, item => item.Address == "192.0.2.2").AdapterName);

        var identity = new SingleTokenCredentialProvider("synthetic-token").Authenticate("Bearer synthetic-token");
        Assert.NotNull(identity);
        Assert.Equal("Default CLI token", identity.Name);
        var description = typeof(SessionSummaryResult).GetProperty(nameof(SessionSummaryResult.Scope))!
            .GetCustomAttribute<DescriptionAttribute>();
        Assert.NotNull(description);
        Assert.Equal(ResourceText.English("HostSummaries.Scope"), description.Description);
    }

    [Fact]
    public void ListeningNoticeHasHumanAndCanonicalFormatsWithTheSameEndpoint()
    {
        ResourceText.Locale = "zh-Hans";
        Assert.Equal("Fiddler Classic MCP 正在监听 http://127.0.0.1:8877/mcp",
            ResourceText.Current("HostDiagnostics.McpListening", 8877));
        Assert.Equal("Fiddler Classic MCP listening on http://127.0.0.1:8877/mcp",
            ResourceText.English("HostDiagnostics.McpListening", 8877));
    }

    public void Dispose() => ResourceText.Locale = _originalLocale;

    private sealed class RecordingConnection : DefaultConnectionContext
    {
        internal ConnectionAbortedException? Reason { get; private set; }

        public override void Abort(ConnectionAbortedException abortReason) => Reason = abortReason;
    }
}
