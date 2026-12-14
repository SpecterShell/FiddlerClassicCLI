// Displays read-only named-pipe endpoints and lifecycle metadata independently of MCP HTTP state.
using System.Drawing;
using System.Windows.Forms;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeControlPanel
{
    private readonly Func<BridgePipeStatus> _bridgeStatus;
    private readonly SelectableAddress _bridgePipePath = new SelectableAddress { Name = "BridgePipePath" };
    private readonly Label _bridgePipeState = PipeLabel("BridgeListenerStatus");
    private readonly Label _bridgePipeError = PipeLabel("BridgeListenerError");
    private readonly SelectableAddress _daemonPipePath = new SelectableAddress { Name = "DaemonPipePath" };
    private readonly Label _daemonPipeState = PipeLabel("DaemonPipeStatus");
    private readonly Label _daemonPipeError = PipeLabel("DaemonPipeError");
    private readonly Label _daemonProcessId = PipeLabel("DaemonProcessID");
    private readonly ClipboardButton _copyBridgePipe = new ClipboardButton
    {
        AutoSize = true,
        Name = "CopyBridgePipePath"
    };
    private readonly ClipboardButton _copyDaemonPipe = new ClipboardButton
    {
        AutoSize = true,
        Name = "CopyDaemonPipePath"
    };
    private readonly Button _refreshPipes = new PanelButton
    {
        AutoSize = true,
        Name = "RefreshNamedPipes"
    };

    /// <summary>Builds a width-constrained diagnostics section with wrapping text and copy actions.</summary>
    private TableLayoutPanel CreatePipesLayout()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Name = "NamedPipes" };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        AddRow(layout, "Bridge", _bridgePipeState);
        AddFullRow(layout, new EndpointRow(_bridgePipePath, _copyBridgePipe));
        _bridgePipeError.ForeColor = PanelStyle.ErrorForeColor;
        AddMessageRow(layout, _bridgePipeError);
        AddRow(layout, "Daemon", _daemonPipeState);
        AddFullRow(layout, new EndpointRow(_daemonPipePath, _copyDaemonPipe));
        _daemonPipeError.ForeColor = PanelStyle.ErrorForeColor;
        AddMessageRow(layout, _daemonPipeError);
        AddRow(layout, "PID", _daemonProcessId);
        AddRow(layout, "Protocols", PipeLabel("NamedPipeProtocolVersions",
            T("NamedPipeProtocols", ProtocolConstants.Version, DaemonProtocol.Version)));
        AddRow(layout, "Access", PipeLabel("NamedPipeAccessRestrictions"));
        AddFullRow(layout, PanelStyle.CreateActions(_refreshPipes));
        return layout;
    }

    private void InitializePipeDiagnostics()
    {
        SetPipePath(_daemonPipePath, _copyDaemonPipe, _client.PipeName);
        UpdateBridgePipeStatus();
        _copyBridgePipe.GetCopyText = () => _copyBridgePipe.AccessibleDescription;
        _copyDaemonPipe.GetCopyText = () => _copyDaemonPipe.AccessibleDescription;
        _refreshPipes.Click += async (_, _) => await RefreshAsync(async () =>
        {
            await RefreshPipeStatusAsync();
        }, showErrors: false);
    }

    /// <summary>Refreshes local state and checks the daemon without starting it or changing configuration.</summary>
    /// <returns>The daemon response, or null when its state could not be established.</returns>
    private async Task<DaemonStatus?> RefreshPipeStatusAsync()
    {
        UpdateBridgePipeStatus();
        try
        {
            var daemon = await _client.GetDaemonStatusAsync(_lifetime.Token);
            _lifetime.Token.ThrowIfCancellationRequested();
            ApplyDaemonPipeResult(daemon, null);
            return daemon;
        }
        catch (Exception) when (_lifetime.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            ApplyDaemonPipeResult(null, exception);
            return null;
        }
    }

    private void ApplyDaemonPipeResult(DaemonStatus? daemon, Exception? failure)
    {
        _daemonChecked = true;
        _daemonFailure = failure;
        UpdateDaemonSettings(daemon);
        RenderDaemonPipe();
    }

    private void UpdateBridgePipeStatus()
    {
        var status = _lastBridge = _bridgeStatus();
        SetPipePath(_bridgePipePath, _copyBridgePipe, status.PipeName);
        _bridgePipeState.Text = T("BridgeState." + status.State);
        _bridgePipeError.Text = status.Error ?? string.Empty;
    }

    private void SetPipePath(SelectableAddress address, Button copy, string name)
    {
        var path = string.IsNullOrWhiteSpace(name) ? string.Empty : @"\\.\pipe\" + name;
        address.Text = path.Length == 0 ? T("Unavailable") : path;
        copy.AccessibleDescription = path;
        copy.Enabled = path.Length != 0;
    }

    private static Label PipeLabel(string name, string text = "") => new Label
    {
        AutoSize = true,
        Name = name,
        UseMnemonic = false,
        Text = text
    };
}
