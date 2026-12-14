// Builds startup, authentication, and fixed project links in the native Settings subtab.
using System.Diagnostics;
using System.Windows.Forms;
using FiddlerClassicCLI.Protocol;
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeControlPanel
{
    private GroupBox CreatePreferencesGroup()
    {
        _startup.Items.AddRange(new object[] { HttpStartupModes.Enabled, HttpStartupModes.Disabled, HttpStartupModes.LastState });
        _startup.SelectedItem = HttpStartupModes.LastState;
        _startup.FitChoices();
        _authenticationMode.Items.AddRange(new object[]
        {
            new AuthenticationChoice(HttpAuthenticationModes.Required, "AuthenticationRequired", () => _catalog),
            new AuthenticationChoice(HttpAuthenticationModes.NonLoopback, "AuthenticationNonLoopback", () => _catalog),
            new AuthenticationChoice(HttpAuthenticationModes.None, "AuthenticationNone", () => _catalog)
        });
        _authenticationMode.SelectedIndex = 1;
        _authenticationMode.FitChoices();
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, "Startup", _startup);
        AddFullRow(layout, new Label
        {
            AutoSize = true,
            UseMnemonic = false,
            Name = "StartupInstructions",
            Text = T("StartupInstructions.Text")
        });
        var authenticationRow = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = Padding.Empty,
            TabStop = false
        };
        authenticationRow.Controls.Add(new Label
        {
            Text = T("Authentication.Text"),
            Name = "Authentication",
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = PanelStyle.CaptionMargin,
            TabIndex = 0
        });
        _authenticationMode.Anchor = AnchorStyles.Left;
        _authenticationMode.Margin = PanelStyle.ValueMargin;
        _authenticationMode.TabIndex = 1;
        authenticationRow.Controls.Add(_authenticationMode);
        AddFullRow(layout, authenticationRow);
        AddFullRow(layout, new Label
        {
            AutoSize = true,
            UseMnemonic = false,
            Name = "AuthenticationInstructions",
            Text = T("AuthenticationInstructions.Text")
        });
        AddFullRow(layout, PanelStyle.CreateActions(_applyPreferences, _discardPreferences));
        return new ContentGroupBox(T("MCPSettings.Text"), layout) { Name = "MCPSettings", TabStop = false };
    }

    private string? SelectedAuthenticationMode => (_authenticationMode.SelectedItem as AuthenticationChoice)?.Mode;

    private sealed class AuthenticationChoice
    {
        internal AuthenticationChoice(string mode, string key, Func<LocaleCatalog> catalog) { Mode = mode; _key = key; _catalog = catalog; }
        internal string Mode { get; }
        private readonly string _key;
        private readonly Func<LocaleCatalog> _catalog;
        public override string ToString() => _catalog().Get("Panel." + _key);
    }

    private GroupBox CreateDocumentationGroup()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddFullRow(layout, CreateLink("ProjectLink", "https://github.com/SpecterShell/FiddlerClassicCLI"));
        AddFullRow(layout, CreateLink("DocumentationLink", DocumentationUrl));
        return new ContentGroupBox(T("Documentation.Text"), layout) { Name = "Documentation", TabStop = false };
    }

    private LinkLabel CreateLink(string title, string url)
    {
        var link = new LinkLabel { Name = title, Text = T(title + ".Text"), AccessibleDescription = url, AutoSize = true, TabStop = true };
        link.LinkClicked += (_, _) =>
        {
            try { Process.Start(new ProcessStartInfo(link.AccessibleDescription) { UseShellExecute = true }); }
            catch (Exception exception) { _showError(T("LinkFailed", _catalog.FormatError(exception))); }
        };
        return link;
    }
}
