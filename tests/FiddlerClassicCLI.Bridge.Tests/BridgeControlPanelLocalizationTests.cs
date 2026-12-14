// Checks per-panel language switching on STA threads with isolated current-user preference files.
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed partial class BridgeControlPanelTests
{
    [ThreadStatic] private static LocalePreferenceStore? _panelTestPreferences;

    private static BridgeControlPanel CreatePanel(IHostControlClient client, BridgeHostLifetime? hostLifetime = null,
        string fiddlerVersion = "unknown", Func<BridgePipeStatus>? bridgeStatus = null,
        Func<string, string, bool>? confirm = null, Action<string>? showError = null)
        => new BridgeControlPanel(client, hostLifetime, fiddlerVersion, bridgeStatus, confirm,
            showError ?? (message => throw new InvalidOperationException(message)),
            _panelTestPreferences ?? throw new InvalidOperationException("An isolated panel locale context is required."));

    private sealed class PanelTestLocaleContext : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "FiddlerPanelLocale-" + Guid.NewGuid().ToString("N"));
        private readonly string _previousLocale = ResourceText.Locale;
        private readonly LocalePreferenceStore? _previousStore = _panelTestPreferences;

        internal PanelTestLocaleContext()
        {
            _panelTestPreferences = new LocalePreferenceStore(_directory);
            _panelTestPreferences.Save("en");
            ResourceText.Locale = "en";
        }

        public void Dispose()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
            _panelTestPreferences = _previousStore;
            ResourceText.Locale = _previousLocale;
        }
    }

    private static T ById<T>(Control root, string name) where T : Control
        => Descendants(root).OfType<T>().Single(control => control.Name == name);

    [Fact]
    public void LanguageSwitchPreservesEveryDirtySettingAndNativeSelection() => RunOnSta(() =>
    {
        var client = ShutdownClient();
        client.Service = AllInterfaceStatus();
        client.Service.AvailableInterfaces = new[]
        {
            new HttpInterfaceAddressDto { Address = "10.0.0.4", AdapterName = "A&B adapter" }
        };
        client.Clients.Clients.Add(new AuthorizedHttpClientDto { ClientId = "client-1", Name = "A&B client" });
        client.Connections.Connections.Add(new HttpConnectionDto
        {
            ConnectionId = "connection-1",
            AuthorizationState = "authorized",
            RemoteEndpoint = "10.0.0.4:1234"
        });
        using var panel = CreatePanel(client);
        panel.Size = new Size(640, 450);
        CompleteRefresh(panel);
        ById<ComboBox>(panel, "ListenerBindMode").SelectedItem = HttpBindModes.Selected;
        ById<NumericUpDown>(panel, "ListenerPort").Value = 9991;
        ById<ComboBox>(panel, "MCPStartupMode").SelectedItem = HttpStartupModes.Disabled;
        ById<ComboBox>(panel, "MCPAuthenticationMode").SelectedIndex = 0;
        ById<ComboBox>(panel, "DaemonShutdownMode").SelectedItem = DaemonShutdownModes.Idle;
        ById<NumericUpDown>(panel, "DaemonIdleTimeoutInMinutes").Value = 45;
        var interfaces = ById<InterfaceAddressList>(panel, "SelectedIPv4Interfaces");
        interfaces.SetItemChecked(0, true);
        interfaces.SelectedIndex = 0;
        var clients = ById<DataGridView>(panel, "AuthorizedClients");
        var connections = ById<DataGridView>(panel, "ActiveConnections");
        clients.Rows[0].Selected = connections.Rows[0].Selected = true;
        clients.Sort(clients.Columns["name"], System.ComponentModel.ListSortDirection.Descending);
        var clientRow = clients.Rows[0];
        var connectionRow = connections.Rows[0];
        var lanCopy = ById<ClipboardButton>(panel, "CopyLanEndpoint1");
        var tabs = ById<TabControl>(panel, "ManagementSections");
        var settings = ById<TabPage>(panel, "Settings");
        tabs.SelectedTab = settings;
        settings.AutoScrollPosition = new Point(0, 40);
        var scroll = settings.AutoScrollPosition;
        var controls = Descendants(panel).ToArray();
        var flags = new[] { "_settingsDirty", "_startupDirty", "_authenticationDirty", "_shutdownDirty" };
        var selectedAddresses = interfaces.SelectedAddresses;

        PumpUntilCompleted(panel.ApplyLanguageAsync("zh-Hans"));

        Assert.Equal("zh-Hans", panel.Locale);
        Assert.Equal(controls, Descendants(panel));
        Assert.Same(settings, tabs.SelectedTab);
        Assert.Equal(scroll, settings.AutoScrollPosition);
        Assert.Same(lanCopy, ById<ClipboardButton>(panel, "CopyLanEndpoint1"));
        Assert.Same(clientRow, clients.Rows[0]);
        Assert.Same(connectionRow, connections.Rows[0]);
        Assert.Equal("client-1", clients.SelectedRows[0].Tag);
        Assert.Equal("connection-1", connections.SelectedRows[0].Tag);
        Assert.Equal(selectedAddresses, interfaces.SelectedAddresses);
        Assert.Equal(0, interfaces.SelectedIndex);
        Assert.Equal(HttpBindModes.Selected, ById<ComboBox>(panel, "ListenerBindMode").SelectedItem);
        Assert.Equal(9991, ById<NumericUpDown>(panel, "ListenerPort").Value);
        Assert.Equal(HttpStartupModes.Disabled, ById<ComboBox>(panel, "MCPStartupMode").SelectedItem);
        Assert.Equal(0, ById<ComboBox>(panel, "MCPAuthenticationMode").SelectedIndex);
        Assert.Equal(DaemonShutdownModes.Idle, ById<ComboBox>(panel, "DaemonShutdownMode").SelectedItem);
        Assert.Equal(45, ById<NumericUpDown>(panel, "DaemonIdleTimeoutInMinutes").Value);
        Assert.All(flags, flag => Assert.True((bool)typeof(BridgeControlPanel).GetField(flag,
            BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(panel)!));
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("Panel.Authorization.authorized"), connectionRow.Cells["state"].Value);
        Assert.Equal("authorized", client.Connections.Connections[0].AuthorizationState);
        Assert.Equal("A&B client", clientRow.Cells["name"].Value);
        Assert.Equal(0, client.ConfigureCount);
        Assert.Equal(0, client.StopCount);

        PumpUntilCompleted(panel.ApplyLanguageAsync("en"));
        CompleteRefresh(panel);
        Assert.Equal(9991, ById<NumericUpDown>(panel, "ListenerPort").Value);
        Assert.Equal(selectedAddresses, interfaces.SelectedAddresses);
    });

    [Fact]
    public void SwitchingDuringQueuedActionPreservesCapturedWireValuesAndActiveRefresh() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient();
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);
        client.PendingService = new TaskCompletionSource<HttpServiceStatus>();
        var pending = client.PendingService;
        var refresh = panel.RefreshForTestingAsync();
        ById<NumericUpDown>(panel, "ListenerPort").Value = 9992;
        ById<Button>(panel, "ApplyListenerSettings").PerformClick();
        Assert.True(panel.IsBusy);
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        var hostLocale = ResourceText.Locale;

        PumpUntilCompleted(panel.ApplyLanguageAsync("zh-Hans"));

        Assert.True(panel.IsBusy);
        Assert.False(refresh.IsCompleted);
        Assert.Same(culture, CultureInfo.CurrentCulture);
        Assert.Same(uiCulture, CultureInfo.CurrentUICulture);
        Assert.Equal(hostLocale, ResourceText.Locale);
        Assert.Equal(0, client.ConfigureCount);
        client.PendingService = null;
        pending.SetResult(client.Service);
        PumpUntilCompleted(refresh);
        PumpUntilIdle(panel);
        Assert.Equal(9992, client.LastConfiguration!.Port);
        Assert.Equal(HttpBindModes.Loopback, client.LastConfiguration.BindMode);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("Panel.Disabled"), panel.ServiceStateText);
    });

    [Fact]
    public void DefaultClientCaptionRerendersWithoutChangingUserNamesRowsOrViewport() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient();
        client.Clients.Clients = Enumerable.Range(0, 30).Select(index => new AuthorizedHttpClientDto
        {
            ClientId = "client-" + index.ToString("D2"),
            Name = "A&B client " + index
        }).ToList();
        client.Clients.Clients.Add(new AuthorizedHttpClientDto
        {
            ClientId = "default",
            IsDefault = true,
            Name = ResourceText.English("HostSettings.DefaultClientName")
        });
        using var panel = CreatePanel(client);
        panel.Size = new Size(900, 1000);
        CompleteRefresh(panel);
        var grid = ById<DataGridView>(panel, "AuthorizedClients");
        grid.Sort(grid.Columns["clientId"], System.ComponentModel.ListSortDirection.Ascending);
        var row = grid.Rows.Cast<DataGridViewRow>().Single(item => (string)item.Tag == "default");
        grid.CurrentCell = row.Cells["name"];
        row.Selected = true;
        grid.FirstDisplayedScrollingRowIndex = 5;
        var top = grid.FirstDisplayedScrollingRowIndex;
        var rows = grid.Rows.Cast<DataGridViewRow>().ToArray();

        PumpUntilCompleted(panel.ApplyLanguageAsync("zh-Hans"));

        Assert.Equal(rows, grid.Rows.Cast<DataGridViewRow>());
        Assert.Equal(top, grid.FirstDisplayedScrollingRowIndex);
        Assert.Same(row, grid.SelectedRows[0]);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("HostSettings.DefaultClientName"), row.Cells["name"].Value);
        foreach (var user in client.Clients.Clients.Where(item => item.ClientId != "default"))
            Assert.Equal(user.Name, grid.Rows.Cast<DataGridViewRow>().Single(item => (string)item.Tag == user.ClientId).Cells["name"].Value);
        Assert.Equal(ResourceText.English("HostSettings.DefaultClientName"), client.Clients.Clients.Last().Name);
    });

    [Fact]
    public void CachedErrorsRerenderFromIdentityAndUnknownMetadataFallsBackToEnglish() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient();
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);
        client.ServiceFailure = ResourceErrors.Attach(new InvalidOperationException(
            ResourceText.English("Panel.LinkFailed", "synthetic")), "Panel.LinkFailed", "synthetic");
        CompleteRefresh(panel);
        PumpUntilCompleted(panel.ApplyLanguageAsync("zh-Hans"));
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("Panel.LinkFailed", "synthetic"), panel.ServiceErrorText);
        client.ServiceFailure = ResourceErrors.Attach(new InvalidOperationException("unknown English error"), "Panel.Missing");
        CompleteRefresh(panel);
        Assert.Equal("unknown English error", panel.ServiceErrorText);
        client.ServiceFailure = null;
        client.Service.LastError = ResourceText.English("Panel.LinkFailed", "listener");
        client.Service.LastErrorInfo = new BridgeError { Message = client.Service.LastError };
        ResourceErrors.Apply(client.Service.LastErrorInfo, "Panel.LinkFailed", "listener");
        CompleteRefresh(panel);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("Panel.LinkFailed", "listener"), panel.ServiceErrorText);
        PumpUntilCompleted(panel.ApplyLanguageAsync("en"));
        Assert.Equal(client.Service.LastError, panel.ServiceErrorText);
    });

    [Fact]
    public void LanguagePreferenceIsSharedButExistingPanelsKeepTheirOwnCatalog() => RunOnSta(() =>
    {
        using var first = CreatePanel(new FakeHostControlClient());
        using var second = CreatePanel(new FakeHostControlClient());
        PumpUntilCompleted(first.ApplyLanguageAsync("zh-Hans"));
        Assert.Equal("zh-Hans", _panelTestPreferences!.Read());
        Assert.Equal("en", second.Locale);
        using var third = CreatePanel(new FakeHostControlClient());
        Assert.Equal("zh-Hans", third.Locale);
        PumpUntilCompleted(first.ApplyLanguageAsync("system"));
        Assert.Equal("system", _panelTestPreferences.Read());
        Assert.Equal(LocaleSelection.Resolve(savedPreference: "system"), first.Locale);
    });

    [Fact]
    public void StartupAndDaemonPipeFailuresKeepResourceIdentityAcrossLanguageChanges() => RunOnSta(() =>
    {
        var error = ResourceErrors.Attach(new InvalidOperationException(
            ResourceText.English("Panel.LinkFailed", "startup")), "Panel.LinkFailed", "startup");
        var client = new FakeHostControlClient { Failure = error };
        using var lifetime = new BridgeHostLifetime(client);
        PumpUntilCompleted(lifetime.Completion);
        using var panel = CreatePanel(client, lifetime);
        panel.CreateControl();
        PumpUntilIdle(panel);
        Assert.Equal(error.Message, panel.ServiceErrorText);
        PumpUntilCompleted(panel.ApplyLanguageAsync("zh-Hans"));
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("Panel.LinkFailed", "startup"), panel.ServiceErrorText);
        client.Failure = null;
        client.DaemonFailure = ResourceErrors.Attach(new TimeoutException(
            ResourceText.English("Panel.LinkFailed", "pipe")), "Panel.LinkFailed", "pipe");
        CompleteRefresh(panel);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("Panel.LinkFailed", "pipe"),
            ById<Label>(panel, "DaemonPipeError").Text);
        PumpUntilCompleted(panel.ApplyLanguageAsync("en"));
        Assert.Equal(ResourceText.English("Panel.LinkFailed", "pipe"), ById<Label>(panel, "DaemonPipeError").Text);
    });

    [Theory]
    [InlineData(1f, false)]
    [InlineData(1f, true)]
    [InlineData(2f, false)]
    [InlineData(2f, true)]
    public void ClipboardLanguageChangeRetainsFeedbackTimerAndFitsLocalizedText(float scale, bool compact) => RunOnSta(() =>
    {
        using var font = new Font(SystemFonts.MessageBoxFont.FontFamily, SystemFonts.MessageBoxFont.SizeInPoints * scale);
        var values = new List<string>();
        var copy = new ClipboardButton(values.Add) { GetCopyText = () => "synthetic-value" };
        var address = new SelectableAddress { Text = "http://127.0.0.1:8877/mcp" };
        using var row = new EndpointRow(address, copy) { Font = font, Size = new Size(compact ? (int)(100 * scale) : 700, 300) };
        row.CreateControl();
        row.PerformLayout();
        var englishBounds = copy.Bounds;
        copy.SetLocale(new LocaleCatalog("zh-Hans"));
        row.PerformLayout();
        var localizedBounds = copy.Bounds;
        copy.PerformClick();
        row.PerformLayout();
        Assert.Equal(localizedBounds, copy.Bounds);
        var timer = (System.Windows.Forms.Timer)typeof(ClipboardButton).GetField("_feedbackTimer",
            BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(copy)!;
        copy.SetLocale(new LocaleCatalog("en"));
        row.PerformLayout();
        Assert.Equal(englishBounds, copy.Bounds);
        copy.SetLocale(new LocaleCatalog("zh-Hans"));
        row.PerformLayout();
        Assert.Equal(localizedBounds, copy.Bounds);
        Assert.True(timer.Enabled);
        Assert.Equal(new LocaleCatalog("zh-Hans").Get("Panel.Copied"), copy.Text);
        Assert.True(row.ClientRectangle.Contains(copy.Bounds));
        Assert.True(copy.Width >= TextRenderer.MeasureText(copy.Text, copy.Font).Width);
        PumpUntilCompleted(Task.Delay(1700));
        Assert.False(timer.Enabled);
        Assert.Equal(compact ? string.Empty : new LocaleCatalog("zh-Hans").Get("Panel.Copy"), copy.Text);
        row.PerformLayout();
        Assert.Equal(localizedBounds, copy.Bounds);
        Assert.Single(values);
        Assert.NotNull(copy.Image);
    });

    public static TheoryData<string, float> AllLocalesAndScales()
    {
        var data = new TheoryData<string, float>();
        foreach (var locale in LocaleCatalog.SupportedLocales)
        {
            data.Add(locale, 1f);
            data.Add(locale, 2f);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(AllLocalesAndScales))]
    public void LocalizedControlsAndDialogsFitAt100And200PercentWithAccessibleNames(string locale, float scale)
    {
        var stage = "Creating panel";
        RunOnSta(() =>
        {
            using var font = new Font(SystemFonts.MessageBoxFont.FontFamily, SystemFonts.MessageBoxFont.SizeInPoints * scale);
            var client = ShutdownClient();
            client.Service = AllInterfaceStatus();
            using var panel = CreatePanel(client);
            panel.Size = new Size(456, 1000);
            panel.Font = font;
            stage = "Initial refresh";
            CompleteRefresh(panel);
            stage = "Applying " + locale;
            PumpUntilCompleted(panel.ApplyLanguageAsync(locale));
            panel.Size = new Size(456, 1000);
            stage = "Panel bounds " + locale;
            AssertContentFits(panel);
            var catalog = new LocaleCatalog(locale);
            Assert.Equal(catalog.Get("Panel.ApplyListenerSettings.Name"),
                ById<Button>(panel, "ApplyListenerSettings").AccessibilityObject.Name);
            Assert.Equal(catalog.Get("Panel.ConnectionAuthorization"),
                ById<DataGridView>(panel, "ActiveConnections").Columns["state"].HeaderText);
            Assert.EndsWith("/docs/" + locale, ById<LinkLabel>(panel, "DocumentationLink").AccessibleDescription);
            foreach (var combo in Descendants(panel).OfType<ComboBox>())
            {
                Assert.False(string.IsNullOrWhiteSpace(combo.AccessibilityObject.Name));
                AssertNativeChoicesFit(combo);
            }
            stage = "Dialog creation " + locale;
            using var prompt = TextPromptDialog.CreatePromptForm(catalog.Get("Panel.AuthorizeTitle"),
                catalog.Get("Panel.ClientNamePrompt"), catalog);
            using var secret = TextPromptDialog.CreateSecretForm("A&B client", "synthetic-token", catalog);
            foreach (var dialog in new[] { prompt, secret })
            {
                stage = "Dialog bounds " + locale + " " + dialog.Text;
                dialog.Font = font;
                dialog.CreateControl();
                dialog.ClientSize = new Size(320, dialog.ClientSize.Height);
                AssertContentFits(dialog);
                Assert.All(Descendants(dialog).Where(control => control is System.Windows.Forms.Button or Label or TextBox),
                    control => Assert.False(string.IsNullOrWhiteSpace(control.AccessibilityObject.Name)));
            }
            Assert.Equal("synthetic-token", ById<TextBox>(secret, "BearerToken").Text);
        }, () => stage);
    }
}
