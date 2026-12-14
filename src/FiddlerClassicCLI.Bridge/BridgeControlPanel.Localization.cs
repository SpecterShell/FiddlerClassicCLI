// Rerenders one panel's presentation without changing native Fiddler culture or pending operation state.
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FiddlerClassicCLI.Localization;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeControlPanel
{
    private readonly LocalePreferenceStore _localePreferences;
    private LocaleCatalog _catalog;
    private string _languagePreference;
    private readonly ContentSizedComboBox _language = new ContentSizedComboBox { Name = "PanelLanguage" };
    private readonly Button _applyLanguage = new PanelButton { Name = "ApplyLanguage", AutoSize = true };
    private bool _languageSaving;
    private HttpServiceStatus? _presentationService;
    private Exception? _serviceFailure;
    private bool _statusUnavailable;
    private bool _shutdownRequested;
    private ListHttpConnectionsResponse? _lastConnections;
    private ListHttpClientsResponse? _lastClients;
    private HostLaunchRecord? _lastLaunch;
    private DaemonStatus? _versionDaemon;
    private BridgePipeStatus? _lastBridge;
    private Exception? _daemonFailure;
    private bool _daemonChecked;

    internal string Locale => _catalog.Locale;
    internal event EventHandler? LocaleChanged;
    private string T(string key, params object?[] args) => _catalog.Get("Panel." + key, args);
    private string DocumentationUrl => "https://github.com/SpecterShell/FiddlerClassicCLI/tree/main/docs/" + Locale;

    private GroupBox CreateLanguageGroup()
    {
        _language.Items.Add("system");
        _language.Items.AddRange(LocaleCatalog.SupportedLocales.Cast<object>().ToArray());
        _language.SelectedItem = _languagePreference;
        ConfigureModeChoices(_language, "LanguageChoice");
        ConfigureModeChoices(_bindMode, "BindChoice");
        ConfigureModeChoices(_startup, "StartupChoice");
        ConfigureModeChoices(_shutdownMode, "ShutdownChoice");
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var choices = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            Margin = Padding.Empty,
            TabStop = false
        };
        choices.Controls.Add(new Label
        {
            Name = "LanguageCaption",
            Text = T("LanguageCaption.Text"),
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = PanelStyle.CaptionMargin,
            TabIndex = 0
        });
        _language.Anchor = AnchorStyles.Left;
        _language.Margin = PanelStyle.ValueMargin;
        _language.TabIndex = 1;
        choices.Controls.Add(_language);
        AddFullRow(layout, choices);
        AddFullRow(layout, PanelStyle.CreateActions(_applyLanguage));
        return new ContentGroupBox(T("LanguageGroup.Text"), layout) { Name = "LanguageGroup", TabStop = false };
    }

    private void WireLanguageEvents()
    {
        _applyLanguage.Click += async (_, _) =>
            await ApplyLanguageAsync(_language.SelectedItem?.ToString() ?? "system");
        _language.SelectedIndexChanged += (_, _) => _applyLanguage.Enabled = !_languageSaving;
    }

    /// <summary>Saves only language preference off the UI thread, independently of daemon mutations.</summary>
    /// <param name="preference">The canonical preference captured when Apply was activated.</param>
    internal async Task ApplyLanguageAsync(string preference)
    {
        if (_languageSaving || _lifetime.IsCancellationRequested) return;
        _languageSaving = true;
        _applyLanguage.Enabled = false;
        try
        {
            preference = LocaleSelection.NormalizePreference(preference);
            await Task.Run(() => _localePreferences.Save(preference), _lifetime.Token);
            if (_lifetime.IsCancellationRequested) return;
            _languagePreference = preference;
            _catalog = new LocaleCatalog(LocaleSelection.Resolve(savedPreference: preference));
            LocalizePresentation();
            LocaleChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception) when (_lifetime.IsCancellationRequested) { }
        catch (Exception error)
        {
            _showError(T("SaveLanguageFailed", _catalog.FormatError(error)));
        }
        finally
        {
            _languageSaving = false;
            if (!_lifetime.IsCancellationRequested) _applyLanguage.Enabled = true;
        }
    }

    /// <summary>Updates native choice text while retaining canonical items used by wire requests.</summary>
    /// <param name="combo">The existing native dropdown.</param>
    /// <param name="prefix">The catalog group for its invariant choices.</param>
    private void ConfigureModeChoices(ContentSizedComboBox combo, string prefix)
    {
        combo.FormattingEnabled = true;
        combo.Format += (_, e) => e.Value = T(prefix + "." + e.ListItem);
        combo.FontChanged += (_, _) => FitLocalizedChoices(combo);
    }

    private void FitLocalizedChoices(ContentSizedComboBox combo)
    {
        if (combo.Items.Count == 0) return;
        var textWidth = combo.Items.Cast<object>().Max(item =>
            TextRenderer.MeasureText(combo.GetItemText(item), combo.Font, Size.Empty, TextFormatFlags.SingleLine).Width);
        combo.MinimumSize = new Size(textWidth + Math.Max(SystemInformation.VerticalScrollBarWidth, combo.Font.Height)
            + 2 * SystemInformation.Border3DSize.Width, 0);
        combo.FitChoices();
    }

    /// <summary>Changes only presentation, preserving scroll positions, checks, edits, and active tasks.</summary>
    private void LocalizePresentation()
    {
        var controls = new Control[] { this }.Concat(EnumerateControls(this)).ToArray();
        var scroll = controls.OfType<TabPage>().Select(page => new { Page = page, Position = page.AutoScrollPosition }).ToArray();
        var updating = _updatingSettings;
        _updatingSettings = true;
        foreach (var control in controls) control.SuspendLayout();
        try
        {
            foreach (var control in controls)
            {
                if (control is ClipboardButton copy) copy.SetLocale(_catalog);
                var key = "Panel." + control.Name;
                if (control.Name.Length > 0 && ResourceText.HasKey(key + ".Text"))
                    control.Text = _catalog.Get(key + ".Text");
                if (control.Name.Length > 0 && ResourceText.HasKey(key + ".Name"))
                    control.AccessibleName = _catalog.Get(key + ".Name");
            }
            _lanEndpoints.SetLocale(_catalog);
            SetPipePath(_daemonPipePath, _copyDaemonPipe, _client.PipeName);
            var pipeVersions = controls.Single(control => control.Name == "NamedPipeProtocolVersions");
            pipeVersions.Text = T("NamedPipeProtocols", ProtocolConstants.Version, DaemonProtocol.Version);
            _interfaces.SetLocale(_catalog);
            foreach (var combo in new[] { _language, _bindMode, _startup, _shutdownMode, _authenticationMode })
            {
                var selected = combo.SelectedIndex;
                combo.BeginUpdate();
                try
                {
                    // Refresh the native display cache while retaining canonical items.
                    combo.FormattingEnabled = false;
                    combo.FormattingEnabled = true;
                    combo.SelectedIndex = selected;
                }
                finally { combo.EndUpdate(); }
                FitLocalizedChoices(combo);
            }
            foreach (var grid in new[] { _clients, _connections })
                foreach (DataGridViewColumn column in grid.Columns)
                    if (column.Tag is string header) column.HeaderText = T(header);
            var documentation = controls.OfType<LinkLabel>().Single(link => link.Name == "DocumentationLink");
            documentation.AccessibleDescription = DocumentationUrl;
            InitializeToolTips();
            _buttonHints.SetToolTip(_language, T("LanguageHint"));
            _buttonHints.SetToolTip(_applyLanguage, T("ApplyLanguageHint"));
            ApplySystemColors();
            UpdatePendingEditsNotice();
            UpdateInterfaceSelectionCount();
            RenderServicePresentation();
            RenderDaemonPresentation();
            RenderDaemonPipe();
            if (_lastBridge is not null)
            {
                SetPipePath(_bridgePipePath, _copyBridgePipe, _lastBridge.PipeName);
                _bridgePipeState.Text = T("BridgeState." + _lastBridge.State);
                _bridgePipeError.Text = _lastBridge.Error ?? string.Empty;
            }
            UpdateVersionText(_versionDaemon, _lastLaunch);
            if (_lastClients is not null) PopulateClients(_lastClients);
            if (_lastConnections is not null) PopulateConnections(_lastConnections);
        }
        finally
        {
            _updatingSettings = updating;
            foreach (var control in controls.Reverse()) control.ResumeLayout(performLayout: true);
            foreach (var item in scroll)
                item.Page.AutoScrollPosition = new Point(-item.Position.X, -item.Position.Y);
        }
    }

    private static IEnumerable<Control> EnumerateControls(Control root) => root.Controls.Cast<Control>()
        .SelectMany(control => new[] { control }.Concat(EnumerateControls(control)));

    private void RenderServicePresentation()
    {
        var service = _presentationService;
        _enabled.AccessibleDescription = _statusUnavailable ? T("StatusUnavailable")
            : _shutdownRequested ? T("DaemonShutdownRequested")
            : service is null ? T("NotChecked")
            : service.Running ? T("ListeningOn", string.Join(", ",
                (service.BindAddresses.Length > 1 ? service.BindAddresses : new[] { service.BindAddress })
                    .Select(address => $"{address}:{service.Port}")))
            : service.Enabled ? T("EnabledStopped") : T("Disabled");
        var gridError = _clientsError ?? _connectionsError;
        _staleStatusNotice.Text = _statusUnavailable && service is not null ? T("StaleStatusHint") : string.Empty;
        _serviceError.Text = _serviceFailure is not null ? _catalog.FormatError(_serviceFailure)
            : _shutdownRequested ? T("DaemonShutdownReconnect")
            : gridError is not null ? _catalog.FormatError(gridError)
            : service?.LastErrorInfo is not null ? ResourceErrors.Localize(service.LastErrorInfo, Locale)
            : service?.LastError ?? string.Empty;
        if (service is null)
        {
            _authenticationWarning.Text = string.Empty;
            return;
        }
        _endpoint.Text = service.BindMode == HttpBindModes.Selected ? service.LoopbackEndpoint : $"http://127.0.0.1:{service.Port}/mcp";
        _copyEndpoint.AccessibleDescription = _endpoint.Text;
        _lanEndpoints.UpdateEndpoints(service);
        _authenticationWarning.ForeColor = service.AuthenticationMode == HttpAuthenticationModes.None ? PanelStyle.ErrorForeColor : SystemColors.ControlText;
        _authenticationWarning.Text = service.AuthenticationMode switch
        {
            HttpAuthenticationModes.None => T("AuthenticationNoneWarning"),
            HttpAuthenticationModes.NonLoopback => T("AuthenticationNonLoopbackWarning"),
            _ => string.Empty
        };
    }

    private void RenderDaemonPipe()
    {
        _daemonPipeState.Text = !_daemonChecked ? T("NotChecked")
            : _daemonFailure is TimeoutException ? T("DaemonTimedOut")
            : _daemonFailure is not null ? T("DaemonUnavailableState")
            : _lastDaemon?.Running == true ? T("DaemonResponding") : T("DaemonStoppedReported");
        _daemonPipeError.Text = _daemonFailure is null ? string.Empty : _catalog.FormatError(_daemonFailure);
        _daemonProcessId.Text = _lastDaemon?.Running == true && _lastDaemon.ProcessId > 0
            ? _lastDaemon.ProcessId.ToString(CultureInfo.InvariantCulture) : T("Unknown");
    }

    private void RenderDaemonPresentation()
    {
        var daemon = _lastDaemon;
        _daemonState.Text = _shutdownRequested ? T("DaemonShutdownStart")
            : daemon?.Running == true ? T("DaemonRunning", (int)daemon.IdleSeconds, daemon.ActiveOperationCount)
            : T("DaemonUnavailableStart");
        if (daemon?.Running == true && daemon.Capabilities?.Contains(DaemonProtocol.ShutdownCapability) != true)
            _daemonState.Text += T("DaemonUpdateShutdown");
    }

    private string AuthorizationText(string state) => ResourceText.HasKey("Panel.Authorization." + state)
        ? T("Authorization." + state) : state;
}
