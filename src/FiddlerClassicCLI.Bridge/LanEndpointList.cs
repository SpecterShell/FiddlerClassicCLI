// Displays bounded host-provided LAN address hints with an independent, read-only copy action per URL.
using System.Net;
using System.Net.Sockets;
using System.Windows.Forms;
using FiddlerClassicCLI.Protocol;
using FiddlerClassicCLI.Localization;

namespace FiddlerClassicCLI.Bridge;

internal sealed class LanEndpointList : TableLayoutPanel
{
    private LocaleCatalog _catalog = new LocaleCatalog(ResourceText.Locale);
    private string[] _endpoints = Array.Empty<string>();
    private bool _showLan;
    private bool _selectedMode;

    internal LanEndpointList()
    {
        AutoSize = true;
        ColumnCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Margin = Padding.Empty;
        Name = "LANEndpointHints";
        AccessibleName = _catalog.Get("Panel.LANEndpointHints.Name");
        TabStop = false;
        Visible = false;
    }

    /// <summary>Rebuilds only when hints change, preserving copy-button focus across periodic refreshes.</summary>
    /// <param name="status">A host snapshot. This control never enumerates adapters or probes the network.</param>
    internal void UpdateEndpoints(HttpServiceStatus? status)
    {
        var showLan = status is not null && status.BindMode is HttpBindModes.All or HttpBindModes.Selected;
        var selectedMode = status?.BindMode == HttpBindModes.Selected;
        var endpoints = showLan
            ? (status!.LanEndpoints ?? Array.Empty<string>()).Take(128)
                .Where(endpoint => IsLanEndpoint(endpoint, status.Port)).Distinct(StringComparer.Ordinal)
                .Take(selectedMode ? HttpListenerLimits.MaximumSelectedAddresses : 8).ToArray()
            : Array.Empty<string>();
        if (_showLan == showLan && _selectedMode == selectedMode && _endpoints.SequenceEqual(endpoints, StringComparer.Ordinal))
            return;

        _showLan = showLan;
        _selectedMode = selectedMode;
        _endpoints = endpoints;
        SuspendLayout();
        try
        {
            while (Controls.Count > 0)
                Controls[0].Dispose();
            RowStyles.Clear();
            RowCount = 0;
            AddRow(new Label { Name = "LANAddressAvailability", AutoSize = true, UseMnemonic = false });
            for (var index = 0; index < endpoints.Length; index++)
            {
                var endpoint = endpoints[index];
                var address = new SelectableAddress { Text = endpoint, Name = "LanEndpoint" + (index + 1) };
                var copy = new ClipboardButton
                {
                    Name = "CopyLanEndpoint" + (index + 1),
                    AccessibleDescription = endpoint,
                    GetCopyText = () => endpoint,
                    AutoSize = true
                };
                AddRow(new EndpointRow(address, copy));
            }
            SetLocale(_catalog);
            Visible = showLan;
        }
        finally
        {
            ResumeLayout(performLayout: true);
        }
    }

    /// <summary>Updates existing address rows in place, preserving focus and copy feedback.</summary>
    /// <param name="catalog">The panel's resolved presentation locale.</param>
    internal void SetLocale(LocaleCatalog catalog)
    {
        _catalog = catalog;
        AccessibleName = catalog.Get("Panel.LANEndpointHints.Name");
        if (Controls.Count == 0) return;
        var hint = (Label)Controls[0];
        hint.AccessibleName = catalog.Get("Panel.LanAvailabilityName");
        hint.Text = catalog.Get(_endpoints.Length == 0 ? "Panel.LanEmpty"
            : _selectedMode ? "Panel.LanSelected" : "Panel.LanActive", HttpListenerLimits.MaximumSelectedAddresses);
        for (var index = 1; index < Controls.Count; index++)
        {
            var row = (EndpointRow)Controls[index];
            var address = row.Controls.OfType<SelectableAddress>().Single();
            var copy = row.Controls.OfType<ClipboardButton>().Single();
            address.AccessibleName = catalog.Get("Panel.LanEndpointName", index);
            copy.SetLocale(catalog);
            // Single-digit LAN endpoints use unique numeric mnemonics (&1..&9); 10+ omit '&' to avoid colliding on '1'.
            copy.Text = index <= 9
                ? catalog.Get("Panel.LanCopyText", index)
                : catalog.Get("Panel.LanCopyTextNoMnemonic", index);
            copy.AccessibleName = catalog.Get("Panel.LanCopyName", index);
            copy.ToolTipText = catalog.Get("Panel.LanCopyHint");
        }
    }

    private void AddRow(Control control)
    {
        var row = RowCount++;
        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        control.TabIndex = row;
        if (control is Label)
            control.Dock = DockStyle.Fill;
        Controls.Add(control, 0, row);
    }

    private static bool IsLanEndpoint(string endpoint, int port)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
            || uri.Scheme != "http" || uri.Port != port || uri.AbsolutePath != "/mcp"
            || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0
            || !IPAddress.TryParse(uri.Host, out var address)
            || address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(address))
            return false;
        var bytes = address.GetAddressBytes();
        return bytes[0] > 0 && bytes[0] < 224;
    }
}
