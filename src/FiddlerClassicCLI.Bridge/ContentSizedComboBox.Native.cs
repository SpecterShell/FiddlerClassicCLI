// Measures dropdown choices with the exact HFONT and device context used by the native control.
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class ContentSizedComboBox
{
    /// <summary>Returns the widest GDI text extent plus scaled padding, restoring every borrowed GDI object.</summary>
    /// <param name="fallback">Managed text width used if the native context cannot be measured.</param>
    private unsafe int MeasureNativeChoices(int fallback)
    {
        var hwnd = (HWND)Handle;
        var dc = PInvoke.GetDC(hwnd);
        if (dc.IsNull) return fallback;
        var font = (nint)PInvoke.SendMessage(hwnd, 0x0031 /* WM_GETFONT */, default, default).Value;
        var previous = font == 0 ? HGDIOBJ.Null : PInvoke.SelectObject(dc, new HGDIOBJ(font));
        try
        {
            var width = 0;
            var height = 0;
            foreach (var item in Items.Cast<object>())
            {
                var text = GetItemText(item);
                SIZE size;
                fixed (char* textPtr = text)
                {
                    if (!PInvoke.GetTextExtentPoint32W(dc, textPtr, text.Length, &size)) return fallback;
                }
                width = Math.Max(width, size.cx);
                height = Math.Max(height, size.cy);
            }
            return width + Math.Max(6, height / 3);
        }
        finally
        {
            if (!previous.IsNull) PInvoke.SelectObject(dc, previous);
            _ = PInvoke.ReleaseDC(hwnd, dc);
        }
    }
}
