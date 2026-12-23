using System.Drawing;

namespace The2048.App.Tests.TestHelpers;

/// <summary>
/// WCAG 2.x relative luminance and contrast ratio helpers used by the tile palette tests.
/// </summary>
public static class Contrast
{
    /// <summary>
    /// Linearizes one 8-bit sRGB channel value (0 through 255).
    /// </summary>
    /// <param name="channel">The 8-bit channel value.</param>
    /// <returns>The linearized channel value in the range 0.0 through 1.0.</returns>
    public static double Linearize(int channel)
    {
        double s = channel / 255.0;
        if (s <= 0.04045)
        {
            return s / 12.92;
        }

        return Math.Pow((s + 0.055) / 1.055, 2.4);
    }

    /// <summary>
    /// Computes the WCAG 2.x relative luminance of a color.
    /// </summary>
    /// <param name="color">The color to measure.</param>
    /// <returns>The relative luminance in the range 0.0 through 1.0.</returns>
    public static double RelativeLuminance(Color color)
    {
        return (0.2126 * Linearize(color.R))
            + (0.7152 * Linearize(color.G))
            + (0.0722 * Linearize(color.B));
    }

    /// <summary>
    /// Computes the WCAG 2.x contrast ratio between two colors.
    /// </summary>
    /// <param name="a">The first color.</param>
    /// <param name="b">The second color.</param>
    /// <returns>The contrast ratio, between 1.0 and 21.0 inclusive.</returns>
    public static double Ratio(Color a, Color b)
    {
        double luminanceA = RelativeLuminance(a);
        double luminanceB = RelativeLuminance(b);
        double lighter = Math.Max(luminanceA, luminanceB);
        double darker = Math.Min(luminanceA, luminanceB);
        return (lighter + 0.05) / (darker + 0.05);
    }
}
