// Presents daemon lifetime preferences and explicit start/stop actions without changing Fiddler capture.
using System.Globalization;
using System.Windows.Forms;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeControlPanel
{
    private readonly ContentSizedComboBox _shutdownMode = new ContentSizedComboBox { Name = "DaemonShutdownMode" };
    private readonly NumericUpDown _idleMinutes = new NumericUpDown
    {
        Minimum = 1,
        Maximum = DaemonShutdownModes.MaximumIdleMinutes,
        Value = DaemonShutdownModes.DefaultIdleMinutes,
        Width = 90,
        Name = "DaemonIdleTimeoutInMinutes"
    };
    private readonly Label _daemonState = new Label { AutoSize = true, UseMnemonic = false, Name = "DaemonState" };
    private readonly Button _saveShutdown = new PanelButton { AutoSize = true, Name = "SaveDaemonShutdownPolicy" };
    private readonly Button _discardShutdown = new PanelButton { AutoSize = true, Name = "DiscardDaemonShutdownPolicy" };
    private readonly Button _startDaemon = new PanelButton { AutoSize = true, Name = "StartDaemon" };
    private readonly Button _stopDaemon = new PanelButton { AutoSize = true, Name = "StopDaemon" };
    private DaemonStatus? _lastDaemon;
    private bool _shutdownDirty;

    /// <summary>Builds the daemon controls on the Fiddler UI thread using the shared panel layout.</summary>
    private GroupBox CreateDaemonGroup()
    {
        _shutdownMode.Items.AddRange(new object[] { DaemonShutdownModes.Never, DaemonShutdownModes.Idle });
        _shutdownMode.SelectedItem = DaemonShutdownModes.Never;
        _shutdownMode.FitChoices();
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddFullRow(layout, _daemonState);
        AddRow(layout, "Shutdown", _shutdownMode);
        AddRow(layout, "IdleMin", _idleMinutes);
        AddFullRow(layout, new Label
        {
            AutoSize = true,
            UseMnemonic = false,
            Name = "DaemonShutdownInstructions",
            Text = T("DaemonShutdownInstructions.Text")
        });
        AddFullRow(layout, PanelStyle.CreateActions(_saveShutdown, _discardShutdown, _startDaemon, _stopDaemon));
        return new ContentGroupBox(T("DaemonSettings.Text"), layout) { Name = "DaemonSettings", TabStop = false };
    }

    /// <summary>Serializes daemon actions with other panel operations and preserves edits made during a save.</summary>
    private void WireDaemonEvents()
    {
        _shutdownMode.SelectedIndexChanged += (_, _) => ShutdownEdited();
        _idleMinutes.ValueChanged += (_, _) => ShutdownEdited();
        _idleMinutes.TextChanged += (_, _) => ShutdownEdited();
        _saveShutdown.Click += async (_, _) =>
        {
            var request = new ConfigureDaemonShutdownRequest
            {
                Mode = _shutdownMode.SelectedItem?.ToString(),
                IdleTimeoutMinutes = decimal.ToInt32(_idleMinutes.Value)
            };
            await RunOperationAsync(async () =>
            {
                await _client.ConfigureShutdownAsync(request, _lifetime.Token);
                if (request.Mode == _shutdownMode.SelectedItem?.ToString() && request.IdleTimeoutMinutes == _idleMinutes.Value)
                    _shutdownDirty = false;
                await RefreshCoreAsync();
            });
        };
        _discardShutdown.Click += (_, _) => DiscardShutdownEdits();
        _startDaemon.Click += async (_, _) => await RunOperationAsync(async () =>
        {
            await _client.EnsureStartedAsync(_lifetime.Token);
            await RefreshCoreAsync();
        });
        _stopDaemon.Click += async (_, _) => await RunOperationAsync(async () =>
        {
            if (!_confirm(T("ConfirmStopDaemon"), T("StopDaemonTitle"))) return;
            await _client.StopDaemonAsync(_lifetime.Token);
            if (_lifetime.IsCancellationRequested) return;
            _lastDaemon = null;
            _lastService = null;
            _presentationService = null;
            _clientsAvailable = false;
            _connectionsAvailable = false;
            _clientsError = null;
            _connectionsError = null;
            _lastClients = new ListHttpClientsResponse();
            PopulateClients(_lastClients);
            _lastConnections = new ListHttpConnectionsResponse();
            PopulateConnections(_lastConnections);
            _endpoint.Text = string.Empty;
            _copyEndpoint.AccessibleDescription = string.Empty;
            _lanEndpoints.UpdateEndpoints(null);
            _daemonChecked = true;
            _daemonFailure = null;
            _shutdownRequested = true;
            _statusUnavailable = false;
            _serviceFailure = null;
            UpdateEnabledCheck();
            RenderDaemonPipe();
            UpdateVersionText(null, _lastLaunch);
            RenderDaemonPresentation();
            RenderServicePresentation();
        });
    }

    private void DiscardShutdownEdits()
    {
        if (_lastDaemon?.Shutdown is null) return;
        _updatingSettings = true;
        try
        {
            _shutdownMode.SelectedItem = _lastDaemon.Shutdown.Mode;
            _idleMinutes.Value = Math.Max(_idleMinutes.Minimum, Math.Min(_idleMinutes.Maximum, _lastDaemon.Shutdown.IdleTimeoutMinutes));
            _idleMinutes.Text = _idleMinutes.Value.ToString(CultureInfo.CurrentCulture);
            _shutdownDirty = false;
        }
        finally { _updatingSettings = false; }
        SetActionButtons(!_busy);
    }

    private void ShutdownEdited()
    {
        if (!_updatingSettings) _shutdownDirty = true;
        SetActionButtons(!_busy);
    }

    /// <summary>Refreshes daemon state on the UI thread without replacing unsaved preferences.</summary>
    /// <param name="daemon">The latest status, or null when the daemon could not be reached.</param>
    private void UpdateDaemonSettings(DaemonStatus? daemon)
    {
        _lastDaemon = daemon;
        RenderDaemonPresentation();
        var supported = daemon?.Capabilities?.Contains(DaemonProtocol.ShutdownCapability) == true;
        if (supported && daemon!.Shutdown is not null && !_shutdownDirty)
        {
            _updatingSettings = true;
            try
            {
                _shutdownMode.SelectedItem = daemon.Shutdown.Mode;
                _idleMinutes.Value = Math.Max(_idleMinutes.Minimum, Math.Min(_idleMinutes.Maximum, daemon.Shutdown.IdleTimeoutMinutes));
            }
            finally { _updatingSettings = false; }
        }
    }

    private void SetDaemonActions(bool enabled)
    {
        var running = _lastDaemon?.Running == true;
        var supported = running && _lastDaemon!.Shutdown is not null
            && _lastDaemon.Capabilities?.Contains(DaemonProtocol.ShutdownCapability) == true;
        _shutdownMode.Enabled = enabled && supported;
        _idleMinutes.Enabled = _shutdownMode.Enabled && _shutdownMode.SelectedItem?.ToString() == DaemonShutdownModes.Idle;
        _saveShutdown.Enabled = _shutdownMode.Enabled && _shutdownDirty;
        _discardShutdown.Enabled = _shutdownMode.Enabled && _shutdownDirty;
        _startDaemon.Enabled = enabled && !running;
        _stopDaemon.Enabled = enabled && running;
    }
}
