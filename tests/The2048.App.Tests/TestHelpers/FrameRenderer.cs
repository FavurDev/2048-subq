using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using The2048.App;
using The2048.Core;

namespace The2048.App.Tests.TestHelpers;

/// <summary>
/// Offscreen 700x800 rendering and bitmap inspection helpers for the renderer tests.
/// No window is created.
/// </summary>
public static class FrameRenderer
{
    /// <summary>
    /// Renders one complete frame of <paramref name="state"/> and <paramref name="animation"/>
    /// into a 700x800 <see cref="PixelFormat.Format32bppArgb"/> bitmap.
    /// </summary>
    /// <param name="state">The game state to render.</param>
    /// <param name="animation">The animation state to render.</param>
    /// <returns>The rendered bitmap; the caller owns and must dispose it.</returns>
    public static Bitmap RenderToBitmap(GameState state, AnimationState animation)
    {
        var bitmap = new Bitmap(700, 800, PixelFormat.Format32bppArgb);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(TilePalette.Background);
        new Renderer().Render(graphics, state, animation, 700, 800);
        return bitmap;
    }

    /// <summary>
    /// Copies the raw 32bpp ARGB bytes of a rectangular region out of a bitmap.
    /// </summary>
    /// <param name="bitmap">The source bitmap.</param>
    /// <param name="region">The region to copy.</param>
    /// <returns>The region's pixels as a tightly packed byte array.</returns>
    public static byte[] CopyRegionBytes(Bitmap bitmap, Rectangle region)
    {
        BitmapData data = bitmap.LockBits(region, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[region.Width * region.Height * 4];
            for (int y = 0; y < region.Height; y++)
            {
                Marshal.Copy(
                    IntPtr.Add(data.Scan0, y * data.Stride),
                    bytes,
                    y * region.Width * 4,
                    region.Width * 4);
            }

            return bytes;
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    /// <summary>
    /// Scans a rectangular region for at least one pixel equal to <paramref name="color"/>.
    /// </summary>
    /// <param name="bitmap">The bitmap to scan.</param>
    /// <param name="region">The region to scan.</param>
    /// <param name="color">The exact ARGB color to look for.</param>
    /// <returns><see langword="true"/> when at least one matching pixel exists.</returns>
    public static bool ContainsColor(Bitmap bitmap, Rectangle region, Color color)
    {
        int target = color.ToArgb();
        for (int y = region.Top; y < region.Bottom; y++)
        {
            for (int x = region.Left; x < region.Right; x++)
            {
                if (bitmap.GetPixel(x, y).ToArgb() == target)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Finds the leftmost and rightmost pixels equal to <paramref name="color"/> on one row.
    /// </summary>
    /// <param name="bitmap">The bitmap to scan.</param>
    /// <param name="y">The row to scan.</param>
    /// <param name="color">The exact ARGB color to look for.</param>
    /// <returns>
    /// The inclusive left and right X coordinates, or <c>(-1, -1)</c> when the color is absent.
    /// </returns>
    public static (int Left, int Right) ColorSpanOnRow(Bitmap bitmap, int y, Color color)
    {
        int target = color.ToArgb();
        int left = -1;
        int right = -1;
        for (int x = 0; x < 700; x++)
        {
            if (bitmap.GetPixel(x, y).ToArgb() == target)
            {
                if (left < 0)
                {
                    left = x;
                }

                right = x;
            }
        }

        return (left, right);
    }
}
