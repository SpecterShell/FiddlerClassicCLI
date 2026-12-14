// Checks explicit lifetime actions, saved policy edits, capability gates, and read-only refresh behavior.
using System.Drawing;
using System.Windows.Forms;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed partial class BridgeControlPanelTests
{
    [Fact]
    public void IdlePolicyEditsSurvivePollingAndSaveIndependentlyOfHttpPreferences() => RunOnSta(() =>
    {
        var client = ShutdownClient();
        using var panel = CreatePanel(client);
        panel.Size = new Size(640, 900);

        CompleteRefresh(panel);
        SelectTab(panel, "Settings");
        var mode = Named<ComboBox>(panel, "Daemon shutdown mode");
        var minutes = Named<NumericUpDown>(panel, "Daemon idle timeout in minutes");
        Assert.False(minutes.Enabled);
        mode.SelectedItem = DaemonShutdownModes.Idle;
        minutes.Value = 15;
        CompleteRefresh(panel);
        Assert.True(minutes.Enabled);
        Assert.Equal(15, minutes.Value);
        Assert.Equal(DaemonShutdownModes.Idle, mode.SelectedItem);
        Button(panel, "Save policy").PerformClick();
        PumpUntilIdle(panel);
        Assert.Equal(DaemonShutdownModes.Idle, client.LastShutdownConfiguration!.Mode);
        Assert.Equal(15, client.LastShutdownConfiguration.IdleTimeoutMinutes);
        Assert.Equal(0, client.ConfigureCount);
        Assert.False(Button(panel, "Save policy").Enabled);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ManualDaemonStopRequiresConfirmationAndPollingDoesNotRestartIt(bool approve) => RunOnSta(() =>
    {
        var client = ShutdownClient();
        var prompts = new List<string>();
        using var panel = CreatePanel(client, confirm: (message, _) => { prompts.Add(message); return approve; });
        CompleteRefresh(panel);
        SelectTab(panel, "Settings");
        Button(panel, "Stop daemon").PerformClick();
        PumpUntilIdle(panel);
        Assert.Equal(approve ? 1 : 0, client.StopCount);
        Assert.Contains("Active operations", Assert.Single(prompts));
        CompleteRefresh(panel);
        Assert.Equal(0, client.StartCount);
        Assert.Equal(0, client.DisableCount);
        Assert.Equal(approve, Button(panel, "Start daemon").Enabled);
        if (approve)
        {
            Button(panel, "Start daemon").PerformClick();
            PumpUntilIdle(panel);
            Assert.Equal(1, client.StartCount);
        }
    });

    [Fact]
    public void ShutdownControlsFailClosedForOldOrUnavailableDaemon() => RunOnSta(() =>
    {
        var client = ShutdownClient();
        client.Daemon.Capabilities = new[] { DaemonProtocol.ManagedHttpCapability };
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);
        SelectTab(panel, "Settings");
        Assert.False(Named<ComboBox>(panel, "Daemon shutdown mode").Enabled);
        Assert.False(Button(panel, "Save policy").Enabled);
        Assert.True(Button(panel, "Stop daemon").Enabled);
        Assert.Contains("Update the CLI", Named<Label>(panel, "Daemon state").Text);
        client.DaemonFailure = new TimeoutException("Test timeout");
        CompleteRefresh(panel);
        Assert.False(Button(panel, "Stop daemon").Enabled);
        Assert.True(Button(panel, "Start daemon").Enabled);
    });

    [Fact]
    public void FailedPolicySaveRetainsEditsAndReportsError() => RunOnSta(() =>
    {
        var client = ShutdownClient();
        var errors = new List<string>();
        using var panel = CreatePanel(client, showError: errors.Add);
        CompleteRefresh(panel);
        SelectTab(panel, "Settings");
        Named<ComboBox>(panel, "Daemon shutdown mode").SelectedItem = DaemonShutdownModes.Idle;
        client.MutationFailure = new InvalidOperationException("Test save failure");
        Button(panel, "Save policy").PerformClick();
        PumpUntilIdle(panel);
        Assert.Equal("Test save failure", Assert.Single(errors));
        Assert.Equal(DaemonShutdownModes.Idle, Named<ComboBox>(panel, "Daemon shutdown mode").SelectedItem);
        Assert.True(Button(panel, "Save policy").Enabled);
    });

    private static FakeHostControlClient ShutdownClient() => new FakeHostControlClient
    {
        Daemon = new DaemonStatus
        {
            Running = true,
            HostVersion = "test",
            Shutdown = new DaemonShutdownSettings(),
            Capabilities = new[] { DaemonProtocol.ManagedHttpCapability, DaemonProtocol.ShutdownCapability }
        }
    };
}
