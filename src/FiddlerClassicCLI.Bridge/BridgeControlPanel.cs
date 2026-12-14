// Presents MCP HTTP controls, named-pipe diagnostics, and component versions in Fiddler.
using System.Drawing;
using System.Windows.Forms;
using FiddlerClassicCLI.Protocol;
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeControlPanel : UserControl
{
    private readonly IHostControlClient _client;
    private readonly BridgeHostLifetime? _hostLifetime;
    private readonly string _fiddlerVersion;
    private readonly Func<string, string, bool> _confirm;
    private readonly Action<string> _showError;
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
    private readonly System.Windows.Forms.Timer _refreshTimer = new System.Windows.Forms.Timer { Interval = 2000 };
    private readonly SelectableAddress _endpoint = new SelectableAddress { Name = "LoopbackEndpoint" };
    private readonly LanEndpointList _lanEndpoints = new LanEndpointList();
    private readonly Label _serviceError = new Label { AutoSize = true, ForeColor = PanelStyle.ErrorForeColor, Name = "ServiceError", UseMnemonic = false };
    private readonly Label _staleStatusNotice = new Label { AutoSize = true, UseMnemonic = false, Name = "StaleStatusNotice" };
    private readonly Label _pendingEditsNotice = new Label { AutoSize = true, UseMnemonic = false, Name = "PendingEditsNotice" };
    private readonly Label _interfaceSelectionCount = new Label { AutoSize = true, UseMnemonic = false, Name = "SelectedIPv4Count", Visible = false };
    private readonly Label _versions = new Label { AutoSize = true, Name = "ComponentVersions", UseMnemonic = false };
    private readonly ContentSizedComboBox _bindMode = new ContentSizedComboBox { Name = "ListenerBindMode" };
    private readonly NumericUpDown _port = new NumericUpDown { Minimum = 1, Maximum = 65535, Width = 90, Name = "ListenerPort" };
    private readonly Button _apply = new PanelButton { AutoSize = true, Name = "ApplyListenerSettings" };
    private readonly Button _discardListener = new PanelButton { AutoSize = true, Name = "DiscardListenerSettings" };
    private readonly CheckBox _enabled = new WrappingCheckBox { Name = "EnableMCPHTTPService" };
    private readonly InterfaceAddressList _interfaces = new InterfaceAddressList();
    private readonly ContentSizedComboBox _startup = new ContentSizedComboBox { Name = "MCPStartupMode" };
    private readonly ContentSizedComboBox _authenticationMode = new ContentSizedComboBox { Name = "MCPAuthenticationMode" };
    private readonly Button _applyPreferences = new PanelButton { AutoSize = true, Name = "SaveMCPSettings" };
    private readonly Button _discardPreferences = new PanelButton { AutoSize = true, Name = "DiscardMCPSettings" };
    private readonly Label _authenticationWarning = new Label { AutoSize = true, UseMnemonic = false, ForeColor = PanelStyle.ErrorForeColor, Name = "AuthenticationWarning" };
    private readonly ClipboardButton _copyEndpoint = new ClipboardButton { Name = "CopyLoopbackEndpoint" };
    private readonly Button _refresh = new PanelButton { AutoSize = true, Name = "RefreshServiceStatus" };
    private readonly Button _authorize = new PanelButton { AutoSize = true, Name = "AuthorizeHTTPClient" };
    private readonly Button _deauthorize = new PanelButton { AutoSize = true, Name = "DeauthorizeSelectedHTTPClient" };
    private readonly Button _rotateDefault = new PanelButton { AutoSize = true, Name = "RotateDefaultCLIToken" };
    private readonly Button _disconnect = new PanelButton { AutoSize = true, Name = "DisconnectSelectedHTTPConnection" };
    private readonly StatusGrid _clients = new StatusGrid();
    private readonly StatusGrid _connections = new StatusGrid();
    private bool _busy;
    private bool _refreshing;
    private bool _initialized;
    private bool _wasEffectivelyVisible;
    private Control? _observedParent;
    private Task _refreshTask = Task.CompletedTask;
    private bool _settingsDirty;
    private bool _startupDirty;
    private bool _authenticationDirty;
    private bool _pendingEnabledChange;
    private bool _updatingSettings;
    private bool _clientsAvailable;
    private bool _connectionsAvailable;
    private Exception? _clientsError;
    private Exception? _connectionsError;
    private int _selectedInterfaceCount;
    private bool _interfaceLimitReached;
    private HttpServiceStatus? _lastService;

    /// <summary>Creates the management tab with injectable, nonblocking listener diagnostics.</summary>
    /// <param name="client">The daemon control client used for asynchronous IPC.</param>
    /// <param name="hostLifetime">Optional extension-owned daemon startup task.</param>
    /// <param name="fiddlerVersion">The loaded Fiddler version captured on its UI thread.</param>
    /// <param name="bridgeStatus">Returns the local listener snapshot without IPC or Fiddler API calls.</param>
    /// <param name="confirm">Optional modal confirmation boundary for isolated UI tests.</param>
    /// <param name="showError">Optional error-dialog boundary for isolated UI tests.</param>
    /// <param name="localePreferences">Optional isolated current-user presentation preference store.</param>
    internal BridgeControlPanel(IHostControlClient client, BridgeHostLifetime? hostLifetime = null,
        string fiddlerVersion = "unknown", Func<BridgePipeStatus>? bridgeStatus = null,
        Func<string, string, bool>? confirm = null, Action<string>? showError = null, LocalePreferenceStore? localePreferences = null)
    {
        _localePreferences = localePreferences ?? new LocalePreferenceStore();
        _languagePreference = _localePreferences.Read();
        _catalog = new LocaleCatalog(LocaleSelection.Resolve(savedPreference: _languagePreference));
        _client = client;
        _hostLifetime = hostLifetime;
        _fiddlerVersion = fiddlerVersion;
        _confirm = confirm ?? ((message, title) => MessageBox.Show(this, message, title,
            MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) == DialogResult.OK);
        _showError = showError ?? (message => MessageBox.Show(this, message, T("ProductTitle"),
            MessageBoxButtons.OK, MessageBoxIcon.Error));
        _bridgeStatus = bridgeStatus ?? (() => new BridgePipeStatus(string.Empty, BridgeListenerState.Unavailable));
        Name = "FiddlerClassicCLIManagement";
        Dock = DockStyle.Fill;
        SuspendLayout();
        try
        {
            BuildLayout();
            LocalizePresentation();
            WireLanguageEvents();
            WireEvents();
            InitializePipeDiagnostics();
            SetActionButtons(true);
        }
        finally
        {
            ResumeLayout(performLayout: false);
        }
    }

    internal string ServiceStateText => _enabled.AccessibleDescription;

    internal string ServiceErrorText => _serviceError.Text;

    internal bool ServiceSettingsEnabled => _bindMode.Enabled && _port.Enabled && _apply.Enabled;

    internal int ClientRowCount => _clients.Rows.Count;

    internal int ConnectionRowCount => _connections.Rows.Count;
    internal string VersionText => _versions.Text;
    internal bool IsBusy => _busy || _refreshing;
    internal bool IsPollingActive => _refreshTimer.Enabled;

    internal Task RefreshForTestingAsync()
    {
        return RefreshAsync(RefreshCoreAsync);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await RefreshAsync(async () =>
        {
            if (_hostLifetime is not null)
            {
                await _hostLifetime.Completion;
                if (_hostLifetime.Error is not null)
                {
                    _statusUnavailable = true;
                    var error = new InvalidOperationException(_hostLifetime.Error);
                    if (_hostLifetime.ErrorInfo is not null) ResourceErrors.Copy(_hostLifetime.ErrorInfo, error);
                    throw error;
                }
            }
            await RefreshCoreAsync();
        }, showErrors: false);
        if (!_lifetime.IsCancellationRequested)
        {
            _initialized = true;
            _wasEffectivelyVisible = Visible;
            UpdatePollingTimer();
        }
    }

    protected override void OnParentChanged(EventArgs e)
    {
        if (_observedParent is not null)
        {
            _observedParent.VisibleChanged -= OnObservedParentVisibleChanged;
        }

        _observedParent = Parent;
        if (_observedParent is not null)
        {
            // WinForms TabControl hides TabPages without propagating VisibleChanged to child controls.
            _observedParent.VisibleChanged += OnObservedParentVisibleChanged;
        }

        base.OnParentChanged(e);
        HandleVisibilityChanged();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        HandleVisibilityChanged();
    }

    private void OnObservedParentVisibleChanged(object? sender, EventArgs e)
    {
        HandleVisibilityChanged();
    }

    private void HandleVisibilityChanged()
    {
        var visible = Visible;
        var becameVisible = visible && !_wasEffectivelyVisible;
        _wasEffectivelyVisible = visible;
        UpdatePollingTimer();
        if (becameVisible && _initialized && IsHandleCreated && !_lifetime.IsCancellationRequested && !IsDisposed && !Disposing)
        {
            BeginInvoke(new Action(() =>
            {
                if (_initialized && Visible && !_lifetime.IsCancellationRequested && !IsDisposed && !Disposing)
                {
                    _ = RefreshAsync(RefreshCoreAsync);
                }
            }));
        }
    }

    protected override void OnSystemColorsChanged(EventArgs e)
    {
        base.OnSystemColorsChanged(e);
        ApplySystemColors();
    }

    private void UpdatePollingTimer()
    {
        if (IsDisposed || Disposing || _lifetime.IsCancellationRequested || !_initialized || !Visible)
        {
            _refreshTimer.Stop();
            return;
        }

        if (!_refreshTimer.Enabled)
        {
            _refreshTimer.Start();
        }
    }

    private void ApplySystemColors()
    {
        _serviceError.ForeColor = PanelStyle.ErrorForeColor;
        _bridgePipeError.ForeColor = PanelStyle.ErrorForeColor;
        _daemonPipeError.ForeColor = PanelStyle.ErrorForeColor;
        _authenticationWarning.ForeColor = _presentationService?.AuthenticationMode == HttpAuthenticationModes.None
            ? PanelStyle.ErrorForeColor
            : SystemColors.ControlText;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_observedParent is not null)
            {
                _observedParent.VisibleChanged -= OnObservedParentVisibleChanged;
                _observedParent = null;
            }
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
            _buttonHints.Dispose();
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        base.Dispose(disposing);
    }
    private void SetActionButtons(bool enabled)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }
        _refresh.Enabled = enabled && !_refreshing;
        _refreshPipes.Enabled = enabled && !_refreshing;
        var hasStatus = enabled && _lastService is not null;
        var active = IsServiceActive(_lastService);
        _enabled.Enabled = hasStatus && (active || !_settingsDirty && !_authenticationDirty);
        var canManageCredentials = hasStatus && _lastService!.AuthenticationMode != HttpAuthenticationModes.None;
        _authorize.Enabled = canManageCredentials;
        _deauthorize.Enabled = canManageCredentials && _clientsAvailable && SelectedId(_clients) is not null;
        _rotateDefault.Enabled = canManageCredentials;
        _disconnect.Enabled = hasStatus && _connectionsAvailable && SelectedId(_connections) is not null;
        // Copying known addresses is read-only and remains available during refreshes and mutations.
        _copyEndpoint.Enabled = !string.IsNullOrWhiteSpace(_endpoint.Text);
        _apply.Enabled = hasStatus;
        _discardListener.Enabled = hasStatus && _settingsDirty;
        _applyPreferences.Enabled = hasStatus && (_startupDirty || _authenticationDirty && !active);
        _discardPreferences.Enabled = hasStatus && (_startupDirty || _authenticationDirty);
        _bindMode.Enabled = hasStatus;
        _port.Enabled = _bindMode.Enabled;
        _interfaces.Enabled = _bindMode.Enabled;
        _authenticationMode.Enabled = hasStatus && !active;
        _startup.Enabled = hasStatus;
        UpdatePendingEditsNotice();
        SetDaemonActions(enabled);
    }

    private void UpdatePendingEditsNotice()
    {
        var showNotice = _lastService is not null
            && !IsServiceActive(_lastService)
            && (_settingsDirty || _authenticationDirty);
        _pendingEditsNotice.Text = showNotice ? T("PendingEditsBlockEnable") : string.Empty;
    }

    private static bool IsServiceActive(HttpServiceStatus? service) => service?.Enabled == true || service?.Running == true;
    private static string? SelectedId(DataGridView grid)
    {
        return grid.SelectedRows.Count == 0 ? null : grid.SelectedRows[0].Tag as string;
    }
}
