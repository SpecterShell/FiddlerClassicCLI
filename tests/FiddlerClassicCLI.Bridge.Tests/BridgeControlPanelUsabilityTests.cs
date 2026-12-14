// Exercises Batch 1 GUI usability, confirmation, state-isolation, mnemonic, polling, and secret-clipboard behavior.
using System.Drawing;
using System.Windows.Forms;
using FiddlerClassicCLI.Bridge;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge.Tests;

public sealed partial class BridgeControlPanelTests
{
    [Fact]
    public void SecretClipboardDataObjectCarriesHistoryAndCloudExclusionFlags()
    {
        var data = SecretClipboard.CreateSecretDataObject("synthetic-secret-token");

        Assert.Equal("synthetic-secret-token", data.GetData(DataFormats.UnicodeText));
        Assert.Equal("synthetic-secret-token", data.GetData(DataFormats.Text));

        foreach (var format in new[]
        {
            SecretClipboard.ExcludeFromMonitorFormat,
            SecretClipboard.CanIncludeInHistoryFormat,
            SecretClipboard.CanUploadToCloudFormat
        })
        {
            var stream = Assert.IsType<MemoryStream>(data.GetData(format));
            Assert.Equal(new byte[] { 0, 0, 0, 0 }, stream.ToArray());
        }
    }

    [Fact]
    public void SecretDialogRoutesCopyButtonAndTextBoxCopyThroughSecretWriter() => RunOnSta(() =>
    {
        var writes = new List<string>();
        using var form = TextPromptDialog.CreateSecretForm(
            "One-time token instructions",
            "synthetic-secret-value",
            writeSecret: writes.Add);
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.Opacity = 0;
        form.Show();
        try
        {
            var tokenBox = Named<TextBox>(form, "Bearer token");
            var copyButton = Named<System.Windows.Forms.Button>(form, "Copy bearer token");

            copyButton.PerformClick();
            Assert.Equal(new[] { "synthetic-secret-value" }, writes);

            tokenBox.SelectionStart = 0;
            tokenBox.SelectionLength = 0;
            tokenBox.Copy();
            Assert.Single(writes);

            tokenBox.SelectionStart = 10;
            tokenBox.SelectionLength = 6;
            tokenBox.Copy();
            Assert.Equal(new[] { "synthetic-secret-value", "secret" }, writes);
        }
        finally
        {
            form.Close();
        }
    });

    [Fact]
    public void SecretTextBoxReportsClipboardContentionWithoutThrowing() => RunOnSta(() =>
    {
        var failureCount = 0;
        using var form = TextPromptDialog.CreateSecretForm(
            "One-time token instructions",
            "synthetic-secret-value",
            writeSecret: _ => throw new System.Runtime.InteropServices.ExternalException("clipboard busy"),
            onCopyFailed: () => failureCount++);
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.Opacity = 0;
        form.Show();
        try
        {
            var tokenBox = Named<TextBox>(form, "Bearer token");
            tokenBox.SelectAll();
            tokenBox.Copy();
            Assert.Equal(1, failureCount);
        }
        finally
        {
            form.Close();
        }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DestructiveClientAndConnectionActionsRouteThroughConfirmHook(bool approve) => RunOnSta(() =>
    {
        var client = new FakeHostControlClient
        {
            Service = new HttpServiceStatus { AuthenticationMode = HttpAuthenticationModes.Required },
            Clients = new ListHttpClientsResponse
            {
                Clients = new List<AuthorizedHttpClientDto>
                {
                    new AuthorizedHttpClientDto { ClientId = "default", Name = "Default CLI" },
                    new AuthorizedHttpClientDto { ClientId = "client-alpha", Name = "Alpha" }
                }
            },
            Connections = new ListHttpConnectionsResponse
            {
                Connections = new List<HttpConnectionDto>
                {
                    new HttpConnectionDto { ConnectionId = "conn-1", RemoteEndpoint = "127.0.0.1:5000" }
                }
            }
        };
        var prompts = new List<string>();
        using var panel = CreatePanel(client, confirm: (message, _) => { prompts.Add(message); return approve; });
        CompleteRefresh(panel);

        var clientsGrid = Named<DataGridView>(panel, "Authorized clients");
        clientsGrid.ClearSelection();
        clientsGrid.CurrentCell = clientsGrid.Rows[1].Cells[0];
        clientsGrid.Rows[1].Selected = true;

        Button(panel, "Deauthorize").PerformClick();
        PumpUntilIdle(panel);
        Assert.Single(prompts);
        Assert.Contains("client-alpha", prompts[0]);
        Assert.Equal(approve ? 1 : 0, client.DeauthorizeCount);
        Assert.Equal(approve ? "client-alpha" : null, client.LastDeauthorizedClientId);

        // Deauthorizing the default client uses token-rotation wording.
        clientsGrid.ClearSelection();
        clientsGrid.CurrentCell = clientsGrid.Rows[0].Cells[0];
        clientsGrid.Rows[0].Selected = true;

        Button(panel, "Deauthorize").PerformClick();
        PumpUntilIdle(panel);
        Assert.Equal(2, prompts.Count);
        Assert.Contains("Rotate the default CLI token", prompts[1]);
        Assert.Equal(approve ? 2 : 0, client.DeauthorizeCount);
        if (approve) Assert.Equal("default", client.LastDeauthorizedClientId);

        Button(panel, "Rotate default token").PerformClick();
        PumpUntilIdle(panel);
        Assert.Equal(3, prompts.Count);
        Assert.Contains("Rotate the default CLI token", prompts[2]);
        Assert.Equal(approve ? 3 : 0, client.DeauthorizeCount);

        var connectionsGrid = Named<DataGridView>(panel, "Active connections");
        connectionsGrid.ClearSelection();
        connectionsGrid.CurrentCell = connectionsGrid.Rows[0].Cells[0];
        connectionsGrid.Rows[0].Selected = true;

        Button(panel, "Disconnect").PerformClick();
        PumpUntilIdle(panel);
        Assert.Equal(4, prompts.Count);
        Assert.Contains("conn-1", prompts[3]);
        Assert.Equal(approve ? 1 : 0, client.DisconnectCount);
        Assert.Equal(approve ? "conn-1" : null, client.LastDisconnectedConnectionId);
    });

    [Fact]
    public void IsolatedGridFailureKeepsServiceControlsEnabledAndDisablesOnlyFailedGridAction() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient
        {
            Service = new HttpServiceStatus
            {
                Enabled = true,
                Running = true,
                BindAddress = "127.0.0.1",
                Port = 9101,
                AuthenticationMode = HttpAuthenticationModes.Required
            },
            Clients = new ListHttpClientsResponse
            {
                Clients = new List<AuthorizedHttpClientDto>
                {
                    new AuthorizedHttpClientDto { ClientId = "client-1", Name = "Client 1" }
                }
            },
            Connections = new ListHttpConnectionsResponse
            {
                Connections = new List<HttpConnectionDto>
                {
                    new HttpConnectionDto { ConnectionId = "conn-1", RemoteEndpoint = "127.0.0.1:5000" }
                }
            }
        };
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);

        var clientsGrid = Named<DataGridView>(panel, "Authorized clients");
        clientsGrid.CurrentCell = clientsGrid.Rows[0].Cells[0];
        clientsGrid.Rows[0].Selected = true;
        var connectionsGrid = Named<DataGridView>(panel, "Active connections");
        connectionsGrid.CurrentCell = connectionsGrid.Rows[0].Cells[0];
        connectionsGrid.Rows[0].Selected = true;

        client.ClientsFailure = new InvalidOperationException("clients unavailable");
        CompleteRefresh(panel);

        Assert.True(panel.ServiceSettingsEnabled);
        Assert.True(Named<CheckBox>(panel, "Enable MCP HTTP service").Enabled);
        Assert.Equal("Listening on 127.0.0.1:9101", panel.ServiceStateText);
        Assert.Equal("clients unavailable", panel.ServiceErrorText);
        Assert.Empty(Named<Label>(panel, "Stale status notice").Text);
        Assert.False(Button(panel, "Deauthorize").Enabled);
        Assert.True(Button(panel, "Disconnect").Enabled);

        client.ClientsFailure = null;
        client.ConnectionsFailure = new InvalidOperationException("connections unavailable");
        CompleteRefresh(panel);

        Assert.True(panel.ServiceSettingsEnabled);
        Assert.Equal("connections unavailable", panel.ServiceErrorText);
        Assert.True(Button(panel, "Deauthorize").Enabled);
        Assert.False(Button(panel, "Disconnect").Enabled);
    });

    [Fact]
    public void OperationFailurePreservesKnownServiceStateWhileTransientRefreshMarksStatusStale() => RunOnSta(() =>
    {
        var client = ShutdownClient();
        client.Service = new HttpServiceStatus { Enabled = true, Running = true, BindAddress = "127.0.0.1", Port = 9101 };
        var errors = new List<string>();
        using var panel = CreatePanel(client, showError: errors.Add);
        CompleteRefresh(panel);

        SelectTab(panel, "Settings");
        Named<ComboBox>(panel, "Daemon shutdown mode").SelectedItem = DaemonShutdownModes.Idle;
        client.MutationFailure = new InvalidOperationException("policy write rejected");
        Button(panel, "Save policy").PerformClick();
        PumpUntilIdle(panel);

        Assert.Equal("policy write rejected", Assert.Single(errors));
        Assert.Equal("Listening on 127.0.0.1:9101", panel.ServiceStateText);
        Assert.Empty(Named<Label>(panel, "Stale status notice").Text);

        client.MutationFailure = null;
        client.Failure = new TimeoutException("transient read timeout");
        CompleteRefresh(panel);

        Assert.Equal("Status unavailable", panel.ServiceStateText);
        Assert.Equal("transient read timeout", panel.ServiceErrorText);
        Assert.Contains("last known status", Named<Label>(panel, "Stale status notice").Text);
        Assert.False(panel.ServiceSettingsEnabled);
    });

    [Fact]
    public void ExplicitDaemonStopClearsStaleGridsEndpointsAndProcessId() => RunOnSta(() =>
    {
        var client = ShutdownClient();
        client.Daemon.ProcessId = 4242;
        client.Service = AllInterfaceStatus();
        client.Service.Enabled = true;
        client.Service.Running = true;
        client.Clients = new ListHttpClientsResponse
        {
            Clients = new List<AuthorizedHttpClientDto>
            {
                new AuthorizedHttpClientDto { ClientId = "default", Name = "Default CLI", ActiveConnectionCount = 2 }
            }
        };
        client.Connections = new ListHttpConnectionsResponse
        {
            Connections = new List<HttpConnectionDto>
            {
                new HttpConnectionDto { ConnectionId = "conn-1", RemoteEndpoint = "127.0.0.1:5000" }
            }
        };

        using var panel = CreatePanel(client, confirm: (_, _) => true);
        CompleteRefresh(panel);
        Assert.Equal(1, panel.ClientRowCount);
        Assert.Equal(1, panel.ConnectionRowCount);
        Assert.Equal("4242", Named<Label>(panel, "Daemon process ID").Text);
        Assert.True(Named<LanEndpointList>(panel, "LAN endpoint hints").Visible);

        SelectTab(panel, "Settings");
        Button(panel, "Stop daemon").PerformClick();
        PumpUntilIdle(panel);

        Assert.Equal(0, panel.ClientRowCount);
        Assert.Equal(0, panel.ConnectionRowCount);
        Assert.Empty(Named<SelectableAddress>(panel, "Loopback endpoint").Text);
        Assert.False(Named<LanEndpointList>(panel, "LAN endpoint hints").Visible);
        Assert.Equal("Unknown", Named<Label>(panel, "Daemon process ID").Text);
        Assert.Empty(Named<Label>(panel, "Stale status notice").Text);
        Assert.Contains("shutdown", panel.ServiceStateText, StringComparison.OrdinalIgnoreCase);
        var enableBox = Named<CheckBox>(panel, "Enable MCP HTTP service");
        Assert.False(enableBox.Checked);
        Assert.False(enableBox.Enabled);
    });

    [Fact]
    public void SuccessfulDisableFollowedByFailedRefreshMarksStatusUnavailableAndStale() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient
        {
            Service = new HttpServiceStatus
            {
                Enabled = true,
                Running = true,
                BindAddress = "127.0.0.1",
                Port = 9101
            }
        };
        var errors = new List<string>();
        using var panel = CreatePanel(client, confirm: (_, _) => true, showError: errors.Add);
        CompleteRefresh(panel);

        client.BeforeMutation = () =>
        {
            if (client.MutationCalls.LastOrDefault() == "disable")
            {
                client.ServiceFailure = new TimeoutException("post-disable refresh timeout");
            }
        };

        Named<CheckBox>(panel, "Enable MCP HTTP service").Checked = false;
        PumpUntilIdle(panel);

        Assert.Equal(1, client.DisableCount);
        Assert.Equal("post-disable refresh timeout", Assert.Single(errors));
        Assert.Equal("Status unavailable", panel.ServiceStateText);
        Assert.Equal("post-disable refresh timeout", panel.ServiceErrorText);
        Assert.Contains("last known status", Named<Label>(panel, "Stale status notice").Text);
        Assert.False(panel.ServiceSettingsEnabled);
        Assert.False(Named<CheckBox>(panel, "Enable MCP HTTP service").Enabled);
    });

    [Fact]
    public void FailedApplyFollowedByFailedReconciliationRetainsOriginalErrorAndMarksStatusStale() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient
        {
            Service = new HttpServiceStatus
            {
                Enabled = true,
                Running = true,
                BindMode = HttpBindModes.Loopback,
                BindAddress = "127.0.0.1",
                Port = 9101
            }
        };
        var errors = new List<string>();
        using var panel = CreatePanel(client, confirm: (_, _) => true, showError: errors.Add);
        CompleteRefresh(panel);

        Named<NumericUpDown>(panel, "Listener port").Value = 9200;
        client.BeforeMutation = () =>
        {
            if (client.MutationCalls.LastOrDefault() == "configure")
            {
                client.MutationFailure = new InvalidOperationException("port 9200 in use");
                client.ServiceFailure = new TimeoutException("reconcile timeout");
            }
        };

        Button(panel, "Apply").PerformClick();
        PumpUntilIdle(panel);

        Assert.Equal("port 9200 in use", Assert.Single(errors));
        Assert.Equal("port 9200 in use", panel.ServiceErrorText);
        Assert.Equal("Status unavailable", panel.ServiceStateText);
        Assert.Contains("last known status", Named<Label>(panel, "Stale status notice").Text);
        Assert.Equal(9200, Named<NumericUpDown>(panel, "Listener port").Value);
        Assert.False(panel.ServiceSettingsEnabled);
    });

    [Fact]
    public void MalformedClientSnapshotIsIsolatedFromServiceControlsAndSubsequentLanguageSwitch() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient
        {
            Service = new HttpServiceStatus
            {
                Enabled = true,
                Running = true,
                BindAddress = "127.0.0.1",
                Port = 9101,
                AuthenticationMode = HttpAuthenticationModes.Required
            },
            Clients = new ListHttpClientsResponse
            {
                Clients = new List<AuthorizedHttpClientDto>
                {
                    new AuthorizedHttpClientDto { ClientId = "client-1", Name = "Client 1" }
                }
            },
            Connections = new ListHttpConnectionsResponse
            {
                Connections = new List<HttpConnectionDto>
                {
                    new HttpConnectionDto { ConnectionId = "conn-1", RemoteEndpoint = "127.0.0.1:5000" }
                }
            }
        };
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);

        var clientsGrid = Named<DataGridView>(panel, "Authorized clients");
        clientsGrid.CurrentCell = clientsGrid.Rows[0].Cells[0];
        clientsGrid.Rows[0].Selected = true;
        var connectionsGrid = Named<DataGridView>(panel, "Active connections");
        connectionsGrid.CurrentCell = connectionsGrid.Rows[0].Cells[0];
        connectionsGrid.Rows[0].Selected = true;

        // Duplicate client IDs trigger StatusGrid.UpdateRows validation failure.
        client.Clients = new ListHttpClientsResponse
        {
            Clients = new List<AuthorizedHttpClientDto>
            {
                new AuthorizedHttpClientDto { ClientId = "dup", Name = "First" },
                new AuthorizedHttpClientDto { ClientId = "dup", Name = "Second" }
            }
        };
        CompleteRefresh(panel);

        Assert.True(panel.ServiceSettingsEnabled);
        Assert.Equal("Listening on 127.0.0.1:9101", panel.ServiceStateText);
        Assert.NotEmpty(panel.ServiceErrorText);
        Assert.Equal(1, panel.ClientRowCount);
        Assert.False(Button(panel, "Deauthorize").Enabled);
        Assert.True(Button(panel, "Disconnect").Enabled);

        // Switching language must re-render the last valid clients snapshot without failing.
        PumpUntilCompleted(panel.ApplyLanguageAsync("zh-Hans"));
        Assert.Equal("zh-Hans", panel.Locale);
        Assert.True(panel.ServiceSettingsEnabled);
        Assert.Equal(1, panel.ClientRowCount);
        Assert.False(ById<System.Windows.Forms.Button>(panel, "DeauthorizeSelectedHTTPClient").Enabled);
        Assert.True(ById<System.Windows.Forms.Button>(panel, "DisconnectSelectedHTTPConnection").Enabled);
    });

    [Fact]
    public void SectionSpecificDiscardButtonsRevertOnlyTheirOwnEditsAndClearPendingEnableNotice() => RunOnSta(() =>
    {
        var client = ShutdownClient();
        client.Service = new HttpServiceStatus
        {
            Enabled = false,
            Running = false,
            BindMode = HttpBindModes.Loopback,
            BindAddresses = new[] { "127.0.0.1" },
            Port = 9001,
            StartupMode = HttpStartupModes.LastState,
            AuthenticationMode = HttpAuthenticationModes.NonLoopback,
            AvailableInterfaces = new[]
            {
                new HttpInterfaceAddressDto { Address = "127.0.0.1", AdapterName = "Loopback" },
                new HttpInterfaceAddressDto { Address = "192.168.1.5", AdapterName = "Ethernet" }
            }
        };
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);

        var enableBox = Named<CheckBox>(panel, "Enable MCP HTTP service");
        var pendingNotice = Named<Label>(panel, "Pending edits notice");
        var bindMode = Named<ComboBox>(panel, "Listener bind mode");
        var port = Named<NumericUpDown>(panel, "Listener port");
        var discardListener = Named<Button>(panel, "Discard listener edits");
        var discardPrefs = Named<Button>(panel, "Discard MCP settings edits");
        var discardShutdown = Named<Button>(panel, "Discard daemon shutdown edits");

        Assert.Empty(pendingNotice.Text);
        Assert.False(discardListener.Enabled);
        Assert.False(discardPrefs.Enabled);
        Assert.False(discardShutdown.Enabled);

        // Edit all three independent sections, including uncommitted typed numeric text.
        bindMode.SelectedItem = HttpBindModes.All;
        port.Text = "9876";
        SelectTab(panel, "Settings");
        var startup = Named<ComboBox>(panel, "MCP startup mode");
        var auth = Named<ComboBox>(panel, "MCP authentication mode");
        var shutdownMode = Named<ComboBox>(panel, "Daemon shutdown mode");
        var idleMinutes = Named<NumericUpDown>(panel, "Daemon idle timeout in minutes");
        startup.SelectedItem = HttpStartupModes.Enabled;
        auth.SelectedIndex = 0; // Required
        shutdownMode.SelectedItem = DaemonShutdownModes.Idle;
        idleMinutes.Text = "45";

        Assert.False(enableBox.Enabled);
        Assert.Contains("Apply or discard", pendingNotice.Text);
        Assert.True(discardListener.Enabled);
        Assert.True(discardPrefs.Enabled);
        Assert.True(discardShutdown.Enabled);

        // Discard listener edits only: MCP preferences and daemon shutdown edits stay intact.
        SelectTab(panel, "MCP");
        discardListener.PerformClick();
        Assert.Equal(HttpBindModes.Loopback, bindMode.SelectedItem);
        Assert.Equal(9001, port.Value);
        Assert.Equal("9001", port.Text);
        Assert.False(discardListener.Enabled);
        Assert.True(discardPrefs.Enabled);
        Assert.True(discardShutdown.Enabled);
        // Pending auth edit still blocks enabling.
        Assert.False(enableBox.Enabled);
        Assert.Contains("Apply or discard", pendingNotice.Text);

        // Discard MCP settings only: daemon shutdown edits stay intact, enable unblocks.
        SelectTab(panel, "Settings");
        discardPrefs.PerformClick();
        Assert.Equal(HttpStartupModes.LastState, startup.SelectedItem);
        Assert.Equal(1, auth.SelectedIndex);
        Assert.False(discardPrefs.Enabled);
        Assert.True(discardShutdown.Enabled);
        Assert.True(enableBox.Enabled);
        Assert.Empty(pendingNotice.Text);

        // Discard daemon shutdown edits.
        discardShutdown.PerformClick();
        Assert.Equal(DaemonShutdownModes.Never, shutdownMode.SelectedItem);
        Assert.Equal(DaemonShutdownModes.DefaultIdleMinutes, idleMinutes.Value);
        Assert.Equal(DaemonShutdownModes.DefaultIdleMinutes.ToString(), idleMinutes.Text);
        Assert.False(discardShutdown.Enabled);
    });

    [Fact]
    public void InterfaceSelectionCounterTracksChecksAndReportsMaximumLimitVeto() => RunOnSta(() =>
    {
        var interfaces = Enumerable.Range(1, HttpListenerLimits.MaximumSelectedAddresses + 2)
            .Select(index => new HttpInterfaceAddressDto
            {
                Address = $"10.0.0.{index}",
                AdapterName = $"Adapter {index}"
            }).ToArray();
        var client = new FakeHostControlClient
        {
            Service = new HttpServiceStatus
            {
                BindMode = HttpBindModes.Selected,
                BindAddresses = interfaces.Take(HttpListenerLimits.MaximumSelectedAddresses).Select(item => item.Address).ToArray(),
                AvailableInterfaces = interfaces
            }
        };
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);

        var counter = Named<Label>(panel, "Selected IPv4 count");
        var list = Named<CheckedListBox>(panel, "Selected IPv4 interfaces");
        Assert.True(counter.Visible);
        Assert.Equal($"Selected: {HttpListenerLimits.MaximumSelectedAddresses} / {HttpListenerLimits.MaximumSelectedAddresses}", counter.Text);

        // Checking the 17th item is vetoed and shows limit-reached text without increasing the count.
        list.SetItemChecked(HttpListenerLimits.MaximumSelectedAddresses, true);
        Assert.False(list.GetItemChecked(HttpListenerLimits.MaximumSelectedAddresses));
        Assert.Contains("maximum reached", counter.Text);

        // Unchecking one item decrements the count and clears the limit-reached state.
        list.SetItemChecked(0, false);
        Assert.Equal($"Selected: {HttpListenerLimits.MaximumSelectedAddresses - 1} / {HttpListenerLimits.MaximumSelectedAddresses}", counter.Text);
    });

    [Fact]
    public void InterfaceSelectionCounterSurvivesLanguageSwitchFromHiddenSettingsTab() => RunOnSta(() =>
    {
        var interfaces = new[]
        {
            new HttpInterfaceAddressDto { Address = "10.0.0.1", AdapterName = "NIC 1" },
            new HttpInterfaceAddressDto { Address = "10.0.0.2", AdapterName = "NIC 2" }
        };
        var client = new FakeHostControlClient
        {
            Service = new HttpServiceStatus
            {
                BindMode = HttpBindModes.Selected,
                BindAddresses = new[] { "10.0.0.1", "10.0.0.2" },
                AvailableInterfaces = interfaces
            }
        };
        using var panel = CreatePanel(client);
        CompleteRefresh(panel);

        SelectTab(panel, "Settings");
        PumpUntilCompleted(panel.ApplyLanguageAsync("zh-Hans"));

        var tabs = ById<TabControl>(panel, "ManagementSections");
        tabs.SelectedTab = ById<TabPage>(panel, "MCP");
        tabs.PerformLayout();
        CompleteRefresh(panel);

        var counter = ById<Label>(panel, "SelectedIPv4Count");
        Assert.True(counter.Visible);
        Assert.Equal($"已选：2 / {HttpListenerLimits.MaximumSelectedAddresses}", counter.Text);
    });

    public static TheoryData<string> AllLocales()
    {
        var data = new TheoryData<string>();
        foreach (var locale in LocaleCatalog.SupportedLocales)
        {
            data.Add(locale);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(AllLocales))]
    public void EveryTabHasUniqueMnemonicsInAllLocalesIncludingSixteenLanEndpoints(string locale) => RunOnSta(() =>
    {
        var interfaces = Enumerable.Range(1, HttpListenerLimits.MaximumSelectedAddresses)
            .Select(index => new HttpInterfaceAddressDto
            {
                Address = $"10.0.1.{index}",
                AdapterName = $"NIC {index}"
            }).ToArray();
        var status = new HttpServiceStatus
        {
            BindMode = HttpBindModes.Selected,
            BindAddress = "10.0.1.1",
            BindAddresses = interfaces.Select(item => item.Address).ToArray(),
            Port = 9101,
            Endpoint = "http://10.0.1.1:9101/mcp",
            LoopbackEndpoint = "http://127.0.0.1:9101/mcp",
            LanEndpoints = interfaces.Select(item => $"http://{item.Address}:9101/mcp").ToArray(),
            AvailableInterfaces = interfaces
        };
        var localeDirectory = Path.Combine(Path.GetTempPath(), $"fiddler-mnemonics-{Guid.NewGuid():N}");
        try
        {
            var store = new LocalePreferenceStore(localeDirectory);
            store.Save(locale);
            using var panel = new BridgeControlPanel(
                new FakeHostControlClient { Service = status },
                confirm: (_, _) => true,
                showError: _ => { },
                localePreferences: store);
            CompleteRefresh(panel);

            var tabControl = Descendants(panel).OfType<TabControl>().Single();
            foreach (TabPage page in tabControl.TabPages)
            {
                var mnemonics = new List<string>();
                foreach (var control in Descendants(page))
                {
                    string text;
                    if (control is ClipboardButton copy)
                    {
                        text = copy.Text.Length == 0 ? copy.MnemonicText : copy.Text;
                    }
                    else if (control is System.Windows.Forms.Button or CheckBox)
                    {
                        text = control.Text;
                    }
                    else if (control is Label label && label.UseMnemonic)
                    {
                        text = label.Text;
                    }
                    else
                    {
                        continue;
                    }

                    var key = ExtractMnemonic(text);
                    if (key.HasValue)
                    {
                        mnemonics.Add($"{char.ToUpperInvariant(key.Value)}:{control.Name}");
                    }
                }

                var duplicates = mnemonics
                    .GroupBy(entry => entry[0])
                    .Where(group => group.Count() > 1)
                    .Select(group => $"{group.Key} => [{string.Join(", ", group)}]")
                    .ToArray();
                Assert.True(duplicates.Length == 0, $"Duplicate mnemonics in {locale} tab '{page.Name}': {string.Join("; ", duplicates)}");
            }
        }
        finally
        {
            if (Directory.Exists(localeDirectory)) Directory.Delete(localeDirectory, recursive: true);
        }
    });

    [Fact]
    public void StatusGridColumnsScaleMinimumWidthWithFontChanges() => RunOnSta(() =>
    {
        using var smallFont = new Font(SystemFonts.MessageBoxFont.FontFamily, 8.25f);
        using var largeFont = new Font(SystemFonts.MessageBoxFont.FontFamily, 16f);
        using var panel = CreatePanel(new FakeHostControlClient());
        panel.Font = smallFont;
        CompleteRefresh(panel);

        var clientsGrid = Named<DataGridView>(panel, "Authorized clients");
        var connectionsGrid = Named<DataGridView>(panel, "Active connections");
        var initialClientMinWidths = clientsGrid.Columns.Cast<DataGridViewColumn>().Select(column => column.MinimumWidth).ToArray();
        var initialConnectionMinWidths = connectionsGrid.Columns.Cast<DataGridViewColumn>().Select(column => column.MinimumWidth).ToArray();

        Assert.All(initialClientMinWidths, width => Assert.True(width >= 36));
        Assert.All(initialConnectionMinWidths, width => Assert.True(width >= 36));

        panel.Font = largeFont;
        panel.PerformLayout();
        Application.DoEvents();

        for (var i = 0; i < clientsGrid.Columns.Count; i++)
        {
            Assert.True(clientsGrid.Columns[i].MinimumWidth > initialClientMinWidths[i],
                $"Client column {i} did not scale minimum width.");
        }

        for (var i = 0; i < connectionsGrid.Columns.Count; i++)
        {
            Assert.True(connectionsGrid.Columns[i].MinimumWidth > initialConnectionMinWidths[i],
                $"Connection column {i} did not scale minimum width.");
        }
    });

    [Fact]
    public void PollingPausesWhenHiddenAndResumesWithRefreshWhenShownAgain() => RunOnSta(() =>
    {
        var client = new FakeHostControlClient();
        using var form = new Form
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-32000, -32000),
            Opacity = 0
        };
        var panel = CreatePanel(client);
        form.Controls.Add(panel);
        form.Show();
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (!panel.IsPollingActive && DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(1);
            }
            PumpUntilIdle(panel);
            Assert.True(panel.IsPollingActive);
            var readsBeforeHide = client.ServiceStatusCount;

            panel.Visible = false;
            Application.DoEvents();
            Assert.False(panel.IsPollingActive);

            panel.Visible = true;
            deadline = DateTime.UtcNow.AddSeconds(5);
            while (client.ServiceStatusCount <= readsBeforeHide && DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(1);
            }
            PumpUntilIdle(panel);
            Assert.True(panel.IsPollingActive);
            Assert.True(client.ServiceStatusCount > readsBeforeHide);
        }
        finally
        {
            form.Close();
        }
    });

    [Fact]
    public void PollingRespectsOuterFiddlerTabVisibilityIncludingPendingInitialLoad() => RunOnSta(() =>
    {
        var pending = new TaskCompletionSource<HttpServiceStatus>();
        var client = new FakeHostControlClient { PendingService = pending };
        using var form = new Form
        {
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(-32000, -32000),
            Opacity = 0
        };
        var outerTabs = new TabControl { Dock = DockStyle.Fill };
        var trafficPage = new TabPage("Traffic");
        var managementPage = new TabPage("Fiddler Classic CLI");
        var panel = CreatePanel(client);
        managementPage.Controls.Add(panel);
        outerTabs.TabPages.Add(managementPage);
        outerTabs.TabPages.Add(trafficPage);
        form.Controls.Add(outerTabs);
        form.Show();
        try
        {
            // Switch away to a sibling Fiddler tab while the initial load refresh is still pending.
            outerTabs.SelectedTab = trafficPage;
            Application.DoEvents();
            client.PendingService = null;
            pending.SetResult(client.Service);
            PumpUntilIdle(panel);

            Assert.False(panel.IsPollingActive);
            var readsWhileHidden = client.ServiceStatusCount;

            // Returning to the management tab starts polling and triggers a catch-up refresh.
            outerTabs.SelectedTab = managementPage;
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while ((!panel.IsPollingActive || client.ServiceStatusCount <= readsWhileHidden) && DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(1);
            }
            PumpUntilIdle(panel);
            Assert.True(panel.IsPollingActive);
            Assert.True(client.ServiceStatusCount > readsWhileHidden);

            // Leaving the management tab pauses polling again.
            outerTabs.SelectedTab = trafficPage;
            Application.DoEvents();
            Assert.False(panel.IsPollingActive);
        }
        finally
        {
            form.Close();
        }
    });

    private static char? ExtractMnemonic(string text)
    {
        for (var index = 0; index < text.Length - 1; index++)
        {
            if (text[index] != '&') continue;
            if (text[index + 1] == '&')
            {
                index++;
                continue;
            }

            return text[index + 1];
        }

        return null;
    }
}
