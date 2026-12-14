// Owns the font-scaled pixel clipboard glyph independently of temporary confirmation text.
using System.Drawing;

namespace FiddlerClassicCLI.Bridge;

internal sealed partial class ClipboardButton
{
    private Bitmap? _clipboardImage;
    private static readonly string[] Pixels =
    {
        "................", ".....######.....", ".....#....#.....", "...###....###...",
        "...#.######.#...", "...#........#...", "...#........#...", "...#..####..#...",
        "...#........#...", "...#..####..#...", "...#........#...", "...#..####..#...",
        "...#........#...", "...##########...", "................", "................"
    };

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateImage();
    }

    protected override void OnSystemColorsChanged(EventArgs e)
    {
        base.OnSystemColorsChanged(e);
        UpdateImage();
    }

    /// <summary>Replaces the owned image with a crisp pixel grid scaled to the inherited font.</summary>
    private void UpdateImage()
    {
        var size = PanelStyle.GlyphSize(Font);
        var foreground = SystemColors.ControlText;
        var bitmap = PixelGridBitmap.Render(Pixels, new Size(size, size), cell => cell == '#' ? foreground : Color.Transparent);
        var previous = _clipboardImage;
        _clipboardImage = bitmap;
        UpdatePresentation();
        previous?.Dispose();
    }
}
