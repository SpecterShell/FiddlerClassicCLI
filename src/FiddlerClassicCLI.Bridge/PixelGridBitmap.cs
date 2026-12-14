// Renders crisp, binary-alpha bitmaps from 16x16 pixel grids using nearest-neighbor sampling without antialiasing.
using System.Drawing;

namespace FiddlerClassicCLI.Bridge;

internal static class PixelGridBitmap
{
    /// <summary>
    /// Samples a square pixel grid into a bitmap of the requested dimensions, preserving sharp binary-alpha edges
    /// for WinForms <c>ImageList</c> tabs and font-scaled buttons.
    /// </summary>
    /// <param name="pixels">The 16x16 source pixel grid rows.</param>
    /// <param name="size">The target bitmap dimensions.</param>
    /// <param name="mapColor">Maps each source cell character to its exact palette color.</param>
    /// <returns>A new bitmap owned by the caller.</returns>
    internal static Bitmap Render(string[] pixels, Size size, Func<char, Color> mapColor)
    {
        var sourceHeight = pixels.Length;
        var sourceWidth = pixels[0].Length;
        var bitmap = new Bitmap(size.Width, size.Height);
        for (var y = 0; y < size.Height; y++)
        {
            var row = pixels[y * sourceHeight / size.Height];
            for (var x = 0; x < size.Width; x++)
            {
                bitmap.SetPixel(x, y, mapColor(row[x * sourceWidth / size.Width]));
            }
        }

        return bitmap;
    }
}
