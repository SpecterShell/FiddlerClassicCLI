// Describes panel actions without including credentials or changing Fiddler-wide tooltip settings.
using System.Windows.Forms;
using FiddlerClassicCLI.Protocol;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class BridgeControlPanel
{
    private readonly ToolTip _buttonHints = new ToolTip { ShowAlways = true };

    private void InitializeToolTips()
    {
        _buttonHints.SetToolTip(_saveShutdown, T("saveShutdownHint"));
        _buttonHints.SetToolTip(_discardShutdown, T("discardShutdownHint"));
        _buttonHints.SetToolTip(_startDaemon, T("startDaemonHint"));
        _buttonHints.SetToolTip(_stopDaemon, T("stopDaemonHint"));
        _buttonHints.SetToolTip(_shutdownMode, T("shutdownModeHint"));
        _buttonHints.SetToolTip(_idleMinutes, T("idleMinutesHint"));
        _buttonHints.SetToolTip(_apply, T("applyHint"));
        _buttonHints.SetToolTip(_discardListener, T("discardListenerHint"));
        _buttonHints.SetToolTip(_enabled, T("enabledHint"));
        _buttonHints.SetToolTip(_interfaces, T("interfacesHint", HttpListenerLimits.MaximumSelectedAddresses));
        _buttonHints.SetToolTip(_startup, T("startupHint"));
        _buttonHints.SetToolTip(_authenticationMode, T("authenticationModeHint"));
        _buttonHints.SetToolTip(_applyPreferences, T("applyPreferencesHint"));
        _buttonHints.SetToolTip(_discardPreferences, T("discardPreferencesHint"));
        _buttonHints.SetToolTip(_refresh, T("refreshHint"));
        _buttonHints.SetToolTip(_authorize, T("authorizeHint"));
        _buttonHints.SetToolTip(_deauthorize, T("deauthorizeHint"));
        _buttonHints.SetToolTip(_rotateDefault, T("rotateDefaultHint"));
        _buttonHints.SetToolTip(_disconnect, T("disconnectHint"));
        _buttonHints.SetToolTip(_refreshPipes, T("refreshPipesHint"));
        _copyEndpoint.ToolTipText = T("copyEndpointHint");
        _copyBridgePipe.ToolTipText = T("copyBridgePipeHint");
        _copyDaemonPipe.ToolTipText = T("copyDaemonPipeHint");
    }

    internal string GetButtonToolTip(Control button) => button is ClipboardButton copy
        ? copy.ToolTipText : _buttonHints.GetToolTip(button);
}
