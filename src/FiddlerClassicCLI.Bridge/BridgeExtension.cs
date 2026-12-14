// Integrates the named-pipe bridge with the Fiddler Classic extension lifecycle.
using Fiddler;
using System.Windows.Forms;
using FiddlerClassicCLI.Localization;

// Keep 5.0 as the minimum so the same extension assembly loads in supported 5.x and 6.x releases.
[assembly: RequiredVersion("5.0.0.0")]

namespace FiddlerClassicCLI.Bridge;

public sealed class BridgeExtension : IFiddlerExtension
{
    private BridgeServer? _server;
    private BridgeDispatcher? _dispatcher;
    private BridgeControlPanel? _controlPanel;
    private TabPage? _tabPage;
    private MenuItem? _toolsMenuItem;
    private BridgeHostLifetime? _hostLifetime;

    /// <summary>
    /// Starts the bridge when Fiddler loads the extension and records startup failures in the Fiddler log.
    /// </summary>
    public void OnLoad()
    {
        if (_hostLifetime is not null)
        {
            return;
        }
        var hostClient = new HostControlClient();
        var catalog = new LocaleCatalog(LocaleSelection.Resolve(savedPreference: new LocalePreferenceStore().Read()));
        _hostLifetime = new BridgeHostLifetime(hostClient);
        var bridgeUnavailable = new BridgePipeStatus(string.Empty, BridgeListenerState.Unavailable);
        BridgeDispatcher? dispatcher = null;
        BridgeServer? server = null;
        try
        {
            dispatcher = new BridgeDispatcher();
            server = new BridgeServer(dispatcher);
            server.Start();
            _dispatcher = dispatcher;
            _server = server;
            dispatcher = null;
            server = null;
        }
        catch (Exception exception)
        {
            DisposeSafely(() => server?.Dispose());
            DisposeSafely(() => dispatcher?.Dispose());
            bridgeUnavailable = new BridgePipeStatus(string.Empty, BridgeListenerState.Unavailable, exception.Message);
            FiddlerApplication.Log.LogString(catalog.Get("Panel.LogBridgeFailed", catalog.FormatError(exception)));
        }

        if (_server is not null)
        {
            DisposeSafely(() => FiddlerApplication.Log.LogString(catalog.Get("Panel.LogBridgeStarting", _server.Status.PipeName)));
        }

        try
        {
            _controlPanel = new BridgeControlPanel(hostClient, _hostLifetime,
                FiddlerThread.Invoke(FiddlerApplication.GetVersionString),
                () => _server?.Status ?? bridgeUnavailable);
            _tabPage = new TabPage(ResourceText.English("Panel.ProductTitle")) { Name = "FiddlerClassicCLITab" };
            TerminalTabIcon.ApplyTo(_tabPage, FiddlerApplication.UI.imglSessionIcons);
            _tabPage.Controls.Add(_controlPanel);
            FiddlerApplication.UI.tabsViews.TabPages.Add(_tabPage);

            _toolsMenuItem = new MenuItem(ResourceText.English("Panel.ProductTitle"), (_, _) =>
            {
                if (_tabPage is not null)
                {
                    FiddlerApplication.UI.tabsViews.SelectedTab = _tabPage;
                }
            });
            FiddlerApplication.UI.mnuTools.MenuItems.Add(_toolsMenuItem);
            _controlPanel.LocaleChanged += (_, _) => UpdatePresentation();
            UpdatePresentation();
        }
        catch (Exception exception)
        {
            FiddlerApplication.Log.LogString(catalog.Get("Panel.LogUiFailed", catalog.FormatError(exception)));
        }
    }

    private void UpdatePresentation()
    {
        if (_controlPanel is null) return;
        var catalog = new LocaleCatalog(_controlPanel.Locale);
        if (_tabPage is not null)
        {
            _tabPage.Text = catalog.Get("Panel.ProductTitle");
            _tabPage.AccessibleName = catalog.Get("Panel.FiddlerClassicCLIManagement.Name");
        }
        if (_toolsMenuItem is not null) _toolsMenuItem.Text = catalog.Get("Panel.ProductTitle");
    }

    public void OnBeforeUnload()
    {
        // Stop accepting new requests and wake blocked waits while Fiddler's UI is still usable for breakpoint cleanup.
        DisposeSafely(() =>
        {
            _server?.Dispose();
            _server = null;
        });
        DisposeSafely(() =>
        {
            _dispatcher?.Dispose();
            _dispatcher = null;
        });
        DisposeSafely(() =>
        {
            _hostLifetime?.Dispose();
            _hostLifetime = null;
        });

        var ui = FiddlerApplication.UI;
        var uiAvailable = ui != null && !ui.IsDisposed;

        if (_toolsMenuItem is not null)
        {
            var menuItem = _toolsMenuItem;
            _toolsMenuItem = null;
            if (uiAvailable)
            {
                DisposeSafely(() => ui!.mnuTools.MenuItems.Remove(menuItem));
            }

            DisposeSafely(menuItem.Dispose);
        }

        if (_tabPage is not null)
        {
            var tabPage = _tabPage;
            _tabPage = null;
            if (uiAvailable)
            {
                DisposeSafely(() => ui!.tabsViews.TabPages.Remove(tabPage));
            }

            DisposeSafely(tabPage.Dispose);
        }

        _controlPanel = null;
    }

    private static void DisposeSafely(Action cleanup)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            try
            {
                FiddlerApplication.Log?.LogString(
                    $"[FiddlerClassicCLI] Unload cleanup failed: {exception.GetType().FullName} (0x{exception.HResult:X8}).");
            }
            catch
            {
            }
        }
    }
}
