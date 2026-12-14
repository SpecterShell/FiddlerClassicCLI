// Checks inline URL actions, accessible listener state, and native combo text bounds at enlarged font scales.
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed partial class BridgeControlPanelTests
{
    [Fact]
    public void CompactCopyRetainsItsKeyboardShortcutAndExpandsAgain() => RunOnSta(() =>
    {
        var label = new SelectableAddress { Text = "http://127.0.0.1:8877/mcp" };
        var copy = new ClipboardButton { AccessibleName = "Copy test URL" };
        using var row = new EndpointRow(label, copy) { Size = new Size(100, 150) };
        row.CreateControl();
        row.PerformLayout();
        Assert.Empty(copy.Text);
        Assert.True(copy.TabStop);
        var clicked = false;
        copy.Click += (_, _) => clicked = true;
        var mnemonic = typeof(ClipboardButton).GetMethod("ProcessMnemonic",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        Assert.True((bool)mnemonic.Invoke(copy, new object[] { 'c' })!);
        Assert.True(clicked);
        row.Width = 600;
        row.PerformLayout();
        Assert.Equal("&Copy", copy.Text);
    });

    [Fact]
    public void CheckboxRetainsAccessibleListeningStoppedAndUnknownDetailsWithoutAStatusRow() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient();
        using var panel = CreatePanel(client);
        panel.Size = new Size(640, 1000);

        var checkbox = Named<CheckBox>(panel, "Enable MCP HTTP service");
        CompleteRefresh(panel);
        Assert.False(checkbox.Checked);
        Assert.Equal("Disabled", panel.ServiceStateText);
        client.Service.Enabled = true;
        CompleteRefresh(panel);
        Assert.True(checkbox.Checked);
        Assert.Equal("Enabled, stopped", panel.ServiceStateText);
        client.Service.Running = true;
        CompleteRefresh(panel);
        Assert.True(checkbox.Checked);
        Assert.StartsWith("Listening on", panel.ServiceStateText);
        Assert.Equal(panel.ServiceStateText, checkbox.AccessibleDescription);
        client.ServiceFailure = new TimeoutException("test status timeout");
        CompleteRefresh(panel);
        Assert.Equal("Status unavailable", panel.ServiceStateText);
        client.ServiceFailure = null;
        CompleteRefresh(panel);
        Assert.StartsWith("Listening on", checkbox.AccessibleDescription);
    });

    private static void SaveLayoutSnapshot(Control control, string name)
    {
        var directory = Environment.GetEnvironmentVariable("FIDDLER_CLASSIC_LAYOUT_SNAPSHOTS");
        if (string.IsNullOrEmpty(directory)) return;
        Directory.CreateDirectory(directory);
        using var bitmap = new Bitmap(control.Width, control.Height);
        control.DrawToBitmap(bitmap, control.ClientRectangle);
        bitmap.Save(Path.Combine(directory, $"{name}.png"));
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ComboBoxInfo
    {
        public int Size;
        public NativeRectangle Item, Button;
        public int ButtonState;
        public IntPtr ComboHandle, ItemHandle, ListHandle;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetComboBoxInfo(IntPtr combo, ref ComboBoxInfo info);
}
