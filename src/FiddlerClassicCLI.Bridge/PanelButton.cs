// Keeps native action buttons the same height as clipboard buttons at the inherited font size.
using System.Drawing;
using System.Windows.Forms;

namespace FiddlerClassicCLI.Bridge;

internal class PanelButton : Button
{
    private Font? _measuredFont;
    private string? _measuredText;
    private Padding _measuredPadding;
    private Size _measuredSize;

    internal PanelButton()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        UseVisualStyleBackColor = true;
        Margin = PanelStyle.ActionMargin;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        var font = Font;
        var text = Text;
        var padding = Padding;
        if (ReferenceEquals(_measuredFont, font)
            && string.Equals(_measuredText, text, StringComparison.Ordinal)
            && _measuredPadding == padding)
        {
            return _measuredSize;
        }

        var measured = TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.SingleLine);
        _measuredFont = font;
        _measuredText = text;
        _measuredPadding = padding;
        _measuredSize = new Size(measured.Width + padding.Horizontal + 12, PanelStyle.ButtonHeight(font) + padding.Vertical);
        return _measuredSize;
    }
}
