// Writes sensitive values to the Windows clipboard with history and cloud-sync exclusion formats.
using System.Windows.Forms;

namespace FiddlerClassicCLI.Bridge;

internal static class SecretClipboard
{
    internal const string ExcludeFromMonitorFormat = "ExcludeClipboardContentFromMonitorProcessing";
    internal const string CanIncludeInHistoryFormat = "CanIncludeInClipboardHistory";
    internal const string CanUploadToCloudFormat = "CanUploadToCloudClipboard";

    /// <summary>
    /// Writes a secret string to the Windows clipboard using exclusion formats that prevent Windows Clipboard History
    /// and cloud clipboard synchronization from storing it.
    /// </summary>
    /// <param name="secret">The non-empty secret text to place on the clipboard.</param>
    public static void SetSecret(string secret)
    {
        if (string.IsNullOrEmpty(secret))
        {
            return;
        }

        Clipboard.SetDataObject(CreateSecretDataObject(secret), copy: true);
    }

    /// <summary>
    /// Builds a clipboard <see cref="DataObject"/> carrying Unicode/ANSI text plus native 4-byte zero DWORD exclusion markers.
    /// </summary>
    /// <param name="secret">The secret text to expose in text clipboard formats.</param>
    internal static DataObject CreateSecretDataObject(string secret)
    {
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, autoConvert: false, secret);
        data.SetData(DataFormats.Text, autoConvert: false, secret);
        // Pass 4-byte MemoryStreams so .NET Framework writes raw native zero DWORD payloads
        // instead of .NET binary-formatted boxed integers.
        data.SetData(ExcludeFromMonitorFormat, autoConvert: false, new MemoryStream(new byte[4]));
        data.SetData(CanIncludeInHistoryFormat, autoConvert: false, new MemoryStream(new byte[4]));
        data.SetData(CanUploadToCloudFormat, autoConvert: false, new MemoryStream(new byte[4]));
        return data;
    }
}

/// <summary>
/// Read-only textbox that routes native Ctrl+C and context-menu copy commands through a protected clipboard writer.
/// </summary>
internal sealed class SecretTextBox : TextBox
{
    private const int WmCopy = 0x0301;
    private readonly Action<string> _writeSecret;
    private readonly Action? _onCopyFailed;

    internal SecretTextBox(Action<string> writeSecret, Action? onCopyFailed = null)
    {
        _writeSecret = writeSecret ?? throw new ArgumentNullException(nameof(writeSecret));
        _onCopyFailed = onCopyFailed;
        ReadOnly = true;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmCopy)
        {
            var selected = SelectionLength > 0 ? SelectedText : string.Empty;
            if (selected.Length > 0)
            {
                try
                {
                    _writeSecret(selected);
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    // Never fall back to an unprotected copy or expose secret text in an error dialog.
                    _onCopyFailed?.Invoke();
                }
            }

            return;
        }

        base.WndProc(ref m);
    }
}
