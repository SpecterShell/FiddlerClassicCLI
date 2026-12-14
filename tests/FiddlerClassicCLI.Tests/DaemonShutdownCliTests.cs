// Checks offline policy persistence, parser boundaries, and credential-free lifecycle output.
using System.Text.Json;
using FiddlerClassicCLI.Host.Cli;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Tests;

public sealed partial class ManagedHttpCliTests
{
    [Theory]
    [InlineData("--shutdown")]
    [InlineData("--shutdown unknown")]
    [InlineData("--shutdown --idle-minutes 10")]
    [InlineData("--idle-minutes")]
    [InlineData("--idle-minutes 0")]
    [InlineData("--idle-minutes -1")]
    [InlineData("--idle-minutes 10081")]
    [InlineData("--idle-minutes nope")]
    public void DaemonConfigureRejectsInvalidInputsWithoutWriting(string options)
    {
        var (root, store) = CreateRoot();
        var result = root.Parse(("daemon configure " + options + " --json").Split(' '));
        Assert.NotEmpty(result.Errors);
        Assert.False(File.Exists(store.ConfigPath));
    }

    [Fact]
    public void DaemonConfigureAndStatusWorkOfflineWithoutChangingOtherSettings()
    {
        var (root, store) = CreateRoot();
        var before = store.SetHttpServiceEnabled(true);
        var configured = Invoke(root, "daemon", "configure", "--shutdown", "idle", "--idle-minutes", "15", "--json");
        Assert.Equal(ExitCodes.Success, configured.ExitCode);
        using var settings = JsonDocument.Parse(configured.StandardOutput);
        Assert.Equal("idle", settings.RootElement.GetProperty("mode").GetString());
        Assert.Equal(15, settings.RootElement.GetProperty("idleTimeoutMinutes").GetInt32());
        Assert.True(store.GetOrCreate().HttpServiceEnabled);
        Assert.True(before.HttpBearerToken == store.GetOrCreate().HttpBearerToken, "Shutdown settings must preserve credentials.");
        var status = Invoke(root, "daemon", "status", "--json");
        Assert.Equal(ExitCodes.Unavailable, status.ExitCode);
        using var json = JsonDocument.Parse(status.StandardOutput);
        Assert.False(json.RootElement.GetProperty("running").GetBoolean());
        Assert.Equal("idle", json.RootElement.GetProperty("shutdown").GetProperty("mode").GetString());
        Assert.False(status.StandardOutput.Contains(before.HttpBearerToken, StringComparison.Ordinal), "Status must omit credentials.");
        Assert.Equal(ExitCodes.Success, Invoke(root, "daemon", "configure", "--shutdown", "never").ExitCode);
        Assert.Equal(DaemonShutdownModes.Never, store.GetDaemonShutdown().Mode);
        Assert.Equal(15, store.GetDaemonShutdown().IdleTimeoutMinutes);
    }

    [Fact]
    public void LegacyConfigurationDefaultsToNeverAndRejectsInvalidPolicyAtomically()
    {
        var (_, store) = CreateRoot();
        store.GetOrCreate();
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(store.ConfigPath))!.AsObject();
        json.Remove("DaemonShutdownMode");
        json.Remove("DaemonIdleTimeoutMinutes");
        File.WriteAllText(store.ConfigPath, json.ToJsonString());
        Assert.Equal(DaemonShutdownModes.Never, store.GetDaemonShutdown().Mode);
        Assert.Equal(30, store.GetDaemonShutdown().IdleTimeoutMinutes);
        var before = File.ReadAllText(store.ConfigPath);
        Assert.Throws<InvalidDataException>(() => store.ConfigureDaemonShutdown(new ConfigureDaemonShutdownRequest { Mode = "unknown" }));
        Assert.Throws<InvalidDataException>(() => store.ConfigureDaemonShutdown(new ConfigureDaemonShutdownRequest { IdleTimeoutMinutes = 0 }));
        Assert.Throws<InvalidDataException>(() => store.ConfigureDaemonShutdown(new ConfigureDaemonShutdownRequest()));
        Assert.True(before == File.ReadAllText(store.ConfigPath), "Invalid policies must leave the file unchanged.");
    }
}
