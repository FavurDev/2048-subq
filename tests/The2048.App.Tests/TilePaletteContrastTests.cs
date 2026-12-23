using System.Drawing;
using The2048.App;
using The2048.App.Tests.TestHelpers;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Verifies WCAG 2.x contrast and palette mappings for tiles and the achievement toast
/// (finding GR-83c67bbf.1.3).
/// </summary>
public class TilePaletteContrastTests
{
    [Fact]
    public void Contrast_BlackOnWhite_IsTwentyOne()
    {
        // Arrange
        Color black = Color.FromArgb(255, 0, 0, 0);
        Color white = Color.FromArgb(255, 255, 255, 255);

        // Act
        double ratio = Contrast.Ratio(black, white);

        // Assert
        Assert.Equal(21.0, ratio, 6);
    }

    [Theory]
    [InlineData(2, 3.98)]
    [InlineData(4, 3.83)]
    [InlineData(8, 8.81)]
    [InlineData(16, 7.28)]
    [InlineData(32, 6.19)]
    [InlineData(64, 5.12)]
    [InlineData(128, 10.70)]
    [InlineData(256, 10.42)]
    [InlineData(512, 10.09)]
    [InlineData(1024, 9.84)]
    [InlineData(2048, 9.60)]
    public void TileText_MeetsThreeToOne_ForEveryTileValue(int value, double expectedRatio)
    {
        // Arrange
        Color background = TilePalette.ForTile(value);
        Color foreground = TilePalette.ForTileText(value);

        // Act
        double ratio = Contrast.Ratio(foreground, background);

        // Assert
        Assert.True(ratio >= 3.0, $"Tile {value}: contrast {ratio:F2}:1 must be >= 3.0:1");
        Assert.True(
            Math.Abs(ratio - expectedRatio) <= 0.02,
            $"Tile {value}: expected ~{expectedRatio:F2}:1 but computed {ratio:F2}:1");
    }

    [Fact]
    public void TileText_Mapping_IsTextDarkForTwoAndFour_TextInkForEightThrough2048_TextLightOtherwise()
    {
        // Arrange
        int[] values = { 8, 16, 32, 64, 128, 256, 512, 1024, 2048 };

        // Act / Assert
        Assert.Equal(TilePalette.TextDark, TilePalette.ForTileText(2));
        Assert.Equal(TilePalette.TextDark, TilePalette.ForTileText(4));

        foreach (int value in values)
        {
            Assert.Equal(TilePalette.TextInk, TilePalette.ForTileText(value));
        }

        Assert.Equal(TilePalette.TextLight, TilePalette.ForTileText(0));
        Assert.Equal(TilePalette.TextLight, TilePalette.ForTileText(-2));
        Assert.Equal(TilePalette.TextLight, TilePalette.ForTileText(3));
        Assert.Equal(TilePalette.TextLight, TilePalette.ForTileText(4096));
    }

    [Fact]
    public void TileBackground_ClassicPalette_IsUnchanged_ForValuesTwoThrough2048()
    {
        // Arrange
        (int Value, Color Expected)[] expected =
        {
            (2, Color.FromArgb(0xFF, 0xEE, 0xE4, 0xDA)),
            (4, Color.FromArgb(0xFF, 0xED, 0xE0, 0xC8)),
            (8, Color.FromArgb(0xFF, 0xF2, 0xB1, 0x79)),
            (16, Color.FromArgb(0xFF, 0xF5, 0x95, 0x63)),
            (32, Color.FromArgb(0xFF, 0xF6, 0x7C, 0x5F)),
            (64, Color.FromArgb(0xFF, 0xF6, 0x5E, 0x3B)),
            (128, Color.FromArgb(0xFF, 0xED, 0xCF, 0x72)),
            (256, Color.FromArgb(0xFF, 0xED, 0xCC, 0x61)),
            (512, Color.FromArgb(0xFF, 0xED, 0xC8, 0x50)),
            (1024, Color.FromArgb(0xFF, 0xED, 0xC5, 0x3F)),
            (2048, Color.FromArgb(0xFF, 0xED, 0xC2, 0x2E)),
        };

        // Act / Assert
        foreach ((int value, Color expectedColor) in expected)
        {
            Assert.Equal(expectedColor, TilePalette.ForTile(value));
        }

        Assert.Equal(Color.FromArgb(0xFF, 0x3C, 0x3A, 0x32), TilePalette.ForTile(4096));
    }

    [Fact]
    public void FallbackTile_TextContrast_MeetsThreeToOne()
    {
        // Arrange
        Color background = TilePalette.ForTile(4096);
        Color foreground = TilePalette.ForTileText(4096);

        // Act
        double ratio = Contrast.Ratio(foreground, background);

        // Assert
        Assert.True(ratio >= 3.0);
        Assert.True(Math.Abs(ratio - 10.57) <= 0.02);
    }

    [Fact]
    public void ToastText_OnToastBackground_MeetsFourPointFiveToOne()
    {
        // Arrange
        Color text = TilePalette.HudText;
        Color banner = TilePalette.ToastBackground;

        // Act
        double ratio = Contrast.Ratio(text, banner);

        // Assert
        Assert.Equal(Color.FromArgb(0xFF, 0xB3, 0x24, 0x3C), banner);
        Assert.True(ratio >= 4.5, $"Toast contrast {ratio:F2}:1 must be >= 4.5:1");
        Assert.True(Math.Abs(ratio - 6.03) <= 0.02);
    }

    [Fact]
    public void ToastText_OnAccent_Baseline_IsBelowFourPointFiveToOne()
    {
        // Arrange
        Color text = TilePalette.HudText;
        Color accent = TilePalette.Accent;

        // Act
        double ratio = Contrast.Ratio(text, accent);

        // Assert
        Assert.True(ratio < 4.5);
        Assert.True(Math.Abs(ratio - 3.55) <= 0.02);
    }
}
