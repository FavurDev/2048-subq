using System.Drawing;

namespace The2048.App;

/// <summary>
/// Single source of the programmatic 2048 color palette: board chrome, per-value tile backgrounds,
/// tile text colors, accent colors, the achievement toast background and the game-over overlay dim.
/// </summary>
/// <remarks>
/// The class is stateless: every member is an immutable <see cref="Color"/> value or a pure lookup.
/// All opaque colors carry an alpha of <c>0xFF</c>; <see cref="OverlayDim"/> is the only translucent color
/// (<c>#B0000000</c>, alpha <c>0xB0</c> black) so the board remains visible behind the game-over overlay.
/// Tile numerals use <see cref="TextDark"/> for 2 and 4, <see cref="TextInk"/> for 8 through 2048 and
/// <see cref="TextLight"/> for fallback values; the toast uses <see cref="ToastBackground"/> with
/// <see cref="HudText"/>.
/// </remarks>
public static class TilePalette
{
    /// <summary>Application background color (<c>#1E1B18</c>).</summary>
    public static readonly Color Background = Color.FromArgb(0xFF, 0x1E, 0x1B, 0x18);

    /// <summary>Board frame color surrounding the 4x4 grid (<c>#2C2723</c>).</summary>
    public static readonly Color BoardFrame = Color.FromArgb(0xFF, 0x2C, 0x27, 0x23);

    /// <summary>Empty cell color (<c>#3A342E</c>).</summary>
    public static readonly Color EmptyCell = Color.FromArgb(0xFF, 0x3A, 0x34, 0x2E);

    /// <summary>Tile background for the value 2 (<c>#EEE4DA</c>).</summary>
    public static readonly Color Tile2 = Color.FromArgb(0xFF, 0xEE, 0xE4, 0xDA);

    /// <summary>Tile background for the value 4 (<c>#EDE0C8</c>).</summary>
    public static readonly Color Tile4 = Color.FromArgb(0xFF, 0xED, 0xE0, 0xC8);

    /// <summary>Tile background for the value 8 (<c>#F2B179</c>).</summary>
    public static readonly Color Tile8 = Color.FromArgb(0xFF, 0xF2, 0xB1, 0x79);

    /// <summary>Tile background for the value 16 (<c>#F59563</c>).</summary>
    public static readonly Color Tile16 = Color.FromArgb(0xFF, 0xF5, 0x95, 0x63);

    /// <summary>Tile background for the value 32 (<c>#F67C5F</c>).</summary>
    public static readonly Color Tile32 = Color.FromArgb(0xFF, 0xF6, 0x7C, 0x5F);

    /// <summary>Tile background for the value 64 (<c>#F65E3B</c>).</summary>
    public static readonly Color Tile64 = Color.FromArgb(0xFF, 0xF6, 0x5E, 0x3B);

    /// <summary>Tile background for the value 128 (<c>#EDCF72</c>).</summary>
    public static readonly Color Tile128 = Color.FromArgb(0xFF, 0xED, 0xCF, 0x72);

    /// <summary>Tile background for the value 256 (<c>#EDCC61</c>).</summary>
    public static readonly Color Tile256 = Color.FromArgb(0xFF, 0xED, 0xCC, 0x61);

    /// <summary>Tile background for the value 512 (<c>#EDC850</c>).</summary>
    public static readonly Color Tile512 = Color.FromArgb(0xFF, 0xED, 0xC8, 0x50);

    /// <summary>Tile background for the value 1024 (<c>#EDC53F</c>).</summary>
    public static readonly Color Tile1024 = Color.FromArgb(0xFF, 0xED, 0xC5, 0x3F);

    /// <summary>Tile background for the value 2048 (<c>#EDC22E</c>).</summary>
    public static readonly Color Tile2048 = Color.FromArgb(0xFF, 0xED, 0xC2, 0x2E);

    /// <summary>
    /// Fallback tile background (<c>#3C3A32</c>) for any value that is not one of 2, 4, 8, 16, 32, 64,
    /// 128, 256, 512, 1024 or 2048 (for example 0, negatives, 4096 and above, or non-power-of-two values).
    /// </summary>
    public static readonly Color TileFallback = Color.FromArgb(0xFF, 0x3C, 0x3A, 0x32);

    /// <summary>Dark tile text color (<c>#776E65</c>) used on the 2 and 4 tiles.</summary>
    public static readonly Color TextDark = Color.FromArgb(0xFF, 0x77, 0x6E, 0x65);

    /// <summary>
    /// Dark ink tile text color (<c>#241F1B</c>) used on the 8, 16, 32, 64, 128, 256, 512, 1024 and
    /// 2048 tiles so every numeral reaches at least 3:1 WCAG 2.x contrast against its tile fill.
    /// </summary>
    public static readonly Color TextInk = Color.FromArgb(0xFF, 0x24, 0x1F, 0x1B);

    /// <summary>
    /// Light text color (<c>#F9F6F2</c>) retained for unknown and fallback tile values (and mirrored by
    /// <see cref="HudText"/> for HUD and toast text).
    /// </summary>
    public static readonly Color TextLight = Color.FromArgb(0xFF, 0xF9, 0xF6, 0xF2);

    /// <summary>Primary accent color for the merge outline and merge particles (<c>#E94560</c>).</summary>
    public static readonly Color Accent = Color.FromArgb(0xFF, 0xE9, 0x45, 0x60);

    /// <summary>
    /// Achievement toast banner background (<c>#B3243C</c>), chosen so the <see cref="HudText"/>
    /// toast text reaches at least 4.5:1 WCAG contrast.
    /// </summary>
    public static readonly Color ToastBackground = Color.FromArgb(0xFF, 0xB3, 0x24, 0x3C);

    /// <summary>Secondary accent color (<c>#F2B179</c>).</summary>
    public static readonly Color AccentAlt = Color.FromArgb(0xFF, 0xF2, 0xB1, 0x79);

    /// <summary>HUD text color (<c>#F9F6F2</c>).</summary>
    public static readonly Color HudText = Color.FromArgb(0xFF, 0xF9, 0xF6, 0xF2);

    /// <summary>
    /// Translucent black overlay color (<c>#B0000000</c>, alpha <c>0xB0</c>) dimming the board behind the
    /// game-over overlay while leaving the tiles faintly visible.
    /// </summary>
    public static readonly Color OverlayDim = Color.FromArgb(0xB0, 0, 0, 0);

    /// <summary>
    /// Returns the tile background color for a tile value.
    /// </summary>
    /// <param name="value">The tile value.</param>
    /// <returns>
    /// The documented ARGB color for 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024 and 2048; otherwise
    /// <see cref="TileFallback"/> (<c>#3C3A32</c>). Never throws.
    /// </returns>
    public static Color ForTile(int value)
    {
        return value switch
        {
            2 => Tile2,
            4 => Tile4,
            8 => Tile8,
            16 => Tile16,
            32 => Tile32,
            64 => Tile64,
            128 => Tile128,
            256 => Tile256,
            512 => Tile512,
            1024 => Tile1024,
            2048 => Tile2048,
            _ => TileFallback,
        };
    }

    /// <summary>
    /// Returns the tile text color for a tile value.
    /// </summary>
    /// <param name="value">The tile value.</param>
    /// <returns>
    /// <see cref="TextDark"/> (<c>#776E65</c>) for 2 and 4; <see cref="TextInk"/> (<c>#241F1B</c>) for 8,
    /// 16, 32, 64, 128, 256, 512, 1024 and 2048; <see cref="TextLight"/> (<c>#F9F6F2</c>) for every
    /// unknown value (0, negatives, values above 2048 or unlisted values), which pairs with
    /// <see cref="TileFallback"/>. Never throws.
    /// </returns>
    public static Color ForTileText(int value)
    {
        return value switch
        {
            2 => TextDark,
            4 => TextDark,
            8 => TextInk,
            16 => TextInk,
            32 => TextInk,
            64 => TextInk,
            128 => TextInk,
            256 => TextInk,
            512 => TextInk,
            1024 => TextInk,
            2048 => TextInk,
            _ => TextLight,
        };
    }
}
