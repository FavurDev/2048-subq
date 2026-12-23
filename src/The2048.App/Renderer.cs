using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using The2048.Core;

namespace The2048.App;

/// <summary>
/// Draws the complete 700x800 client frame for The2048 using GDI+ primitives only, over the
/// <see cref="TilePalette"/> colors and the system font family (<see cref="SystemFonts.DefaultFont"/>).
/// The renderer is stateless and strictly read-only: it never mutates game state or animation state.
/// </summary>
/// <remarks>
/// The nine draw stages are drawn in a fixed order: background, HUD, board frame, empty cells, non-zero
/// tiles with the move/merge transform, merge particles, achievement toast, game-over overlay and footer.
/// Every GDI+ object created for a frame is disposed before <see cref="Render"/> returns.
/// All font sizes are device pixels (<see cref="GraphicsUnit.Pixel"/>), matching the fixed device-pixel
/// layout constants (ADR-009); text does not scale with the monitor DPI.
/// </remarks>
public sealed class Renderer
{
    private const int GridSize = 4;

    private const int HudX = 30;
    private const int HudY = 24;

    private const int BoardX = 110;
    private const int BoardY = 150;
    private const int BoardWidth = 480;
    private const int BoardHeight = 480;
    private const int BoardPadding = 5;
    private const float BoardCornerRadius = 12.0f;

    private const int CellSize = 110;
    private const int CellGap = 10;
    private const float CellCornerRadius = 6.0f;

    private const int ScoreBoxX = 360;
    private const int StatBoxY = 24;
    private const int ScoreBoxWidth = 145;
    private const int BestBoxX = 520;
    private const int BestBoxWidth = 150;
    private const int StatBoxHeight = 56;
    private const float StatBoxCornerRadius = 8.0f;
    private const int StatTextOffsetX = 12;
    private const int StatLabelOffsetY = 6;
    private const int StatValueOffsetY = 24;

    private const int TwistNameY = 88;
    private const int TwistStatusY = 112;

    private const int ToastX = 110;
    private const int ToastY = 150;
    private const int ToastWidth = 480;
    private const int ToastHeight = 44;
    private const float ToastCornerRadius = 8.0f;
    private const int ToastTextX = 122;
    private const int ToastTitleY = 151;
    private const int ToastDescriptionY = 170;
    private const int ToastTextWidth = 456;
    private const int ToastLineHeight = 18;

    private const int OverlayX = 110;
    private const int OverlayY = 150;
    private const int OverlayWidth = 480;
    private const int OverlayHeight = 480;
    private const int GameOverTitleY = 300;
    private const int GameOverTitleHeight = 48;
    private const int FinalScoreY = 356;
    private const int FinalScoreHeight = 30;
    private const int GameOverHintY = 396;
    private const int GameOverHintHeight = 30;

    private const int FooterX = 30;
    private const int FooterY = 710;
    private const int FooterWidth = 640;
    private const int FooterHeight = 60;

    private const float TitleFontSize = 28.0f;
    private const float HudLabelFontSize = 14.0f;
    private const float HudValueFontSize = 22.0f;
    private const float TwistNameFontSize = 16.0f;
    private const float TwistStatusFontSize = 14.0f;
    private const float TileSmallFontSize = 34.0f;
    private const float TileMediumFontSize = 30.0f;
    private const float TileLargeFontSize = 26.0f;
    private const float TileExtraLargeFontSize = 22.0f;
    private const float ToastTitleFontSize = 14.0f;
    private const float ToastDescriptionFontSize = 12.0f;
    private const float GameOverTitleFontSize = 32.0f;
    private const float FinalScoreFontSize = 18.0f;
    private const float GameOverHintFontSize = 14.0f;
    private const float FooterFontSize = 12.0f;

    private const double MoveMinScale = 0.94;
    private const double MoveScaleRange = 0.06;
    private const double MergeMaxScale = 1.08;
    private const double MergePulseScaleRange = 0.08;
    private const float MergeOutlinePenWidth = 3.0f;
    private const double MergeOutlineMaxAlpha = 255.0;

    private const string TitleText = "Favur 2048";
    private const string ScoreLabel = "Score";
    private const string BestLabel = "Best";
    private const string ToastTitlePrefix = "Achievement unlocked: ";
    private const string GameOverTitleText = "Game Over";
    private const string FinalScorePrefix = "Final score: ";
    private const string GameOverHintText = "Press R to restart · Esc to quit";
    private const string FooterText = "Arrows: move · U/Ctrl+Z: undo · Esc: quit";

    /// <summary>
    /// Draws one complete frame of The2048 into <paramref name="graphics"/>.
    /// </summary>
    /// <param name="graphics">The target GDI+ drawing surface; <see langword="null"/> returns without drawing.</param>
    /// <param name="state">The game state read (never mutated); <see langword="null"/> returns without drawing.</param>
    /// <param name="animation">The animation state read (never mutated); <see langword="null"/> returns without drawing.</param>
    /// <param name="width">Client width in pixels; used only to size the background fill (minimum 1).</param>
    /// <param name="height">Client height in pixels; used only to size the background fill (minimum 1).</param>
    public void Render(Graphics graphics, GameState state, AnimationState animation, int width, int height)
    {
        if (graphics is null || state is null || animation is null)
        {
            return;
        }

        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        FontFamily family = SystemFonts.DefaultFont.FontFamily;
        double moveProgress = Clamp01(animation.MoveProgress);
        double toastOpacity = Clamp01(animation.ToastOpacity);

        // Stage 1: background fills the whole client surface.
        using (var backgroundBrush = new SolidBrush(TilePalette.Background))
        {
            graphics.FillRectangle(backgroundBrush, 0, 0, Math.Max(1, width), Math.Max(1, height));
        }

        // Stage 2: HUD (title, score, best, twist indicator).
        DrawHud(graphics, state, family);

        // Stage 3: board frame.
        using (var frameBrush = new SolidBrush(TilePalette.BoardFrame))
        using (GraphicsPath framePath = CreateRoundedRectangle(BoardX, BoardY, BoardWidth, BoardHeight, BoardCornerRadius))
        {
            graphics.FillPath(frameBrush, framePath);
        }

        // Stage 4: 16 empty cells (4*110 + 3*10 + 2*5 = 480).
        for (int row = 0; row < GridSize; row++)
        {
            for (int col = 0; col < GridSize; col++)
            {
                using var cellBrush = new SolidBrush(TilePalette.EmptyCell);
                using GraphicsPath cellPath = CreateRoundedRectangle(CellLeft(col), CellTop(row), CellSize, CellSize, CellCornerRadius);
                graphics.FillPath(cellBrush, cellPath);
            }
        }

        // Stage 5: non-zero tiles with palette colors, text and the move/merge transform.
        for (int row = 0; row < GridSize; row++)
        {
            for (int col = 0; col < GridSize; col++)
            {
                int value = state.Board[row, col];
                if (value == 0)
                {
                    continue;
                }

                DrawTile(graphics, animation, row, col, value, moveProgress, family);
            }
        }

        // Stage 6: merge particles.
        DrawParticles(graphics, animation);

        // Stage 7: achievement toast.
        if (animation.ActiveToastName is not null)
        {
            DrawToast(graphics, animation, toastOpacity, family);
        }

        // Stage 8: game-over overlay.
        if (state.IsGameOver)
        {
            DrawGameOverOverlay(graphics, state, family);
        }

        // Stage 9: footer controls hint.
        DrawFooter(graphics, family);
    }

    /// <summary>
    /// Draws the HUD inside (30, 24, 640, 110): the title, the Score and Best stat boxes and the twist
    /// display name and status text.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="state">The game state read (never mutated).</param>
    /// <param name="family">The system font family.</param>
    private static void DrawHud(Graphics graphics, GameState state, FontFamily family)
    {
        int score = state.CurrentScore;
        int best = state.HighScore;
        string displayName = string.Empty;
        string statusText = string.Empty;

        ITwist? twist = state.Twist;
        if (twist is not null)
        {
            displayName = twist.DisplayName ?? string.Empty;
            TwistHudState? hudState = twist.GetHudState();
            if (hudState is not null)
            {
                statusText = hudState.StatusText ?? string.Empty;
            }
        }

        using (var titleFont = CreateFont(family, TitleFontSize, FontStyle.Bold))
        using (var titleBrush = new SolidBrush(TilePalette.HudText))
        {
            graphics.DrawString(TitleText, titleFont, titleBrush, (float)HudX, (float)HudY);
        }

        DrawStatBox(graphics, family, ScoreBoxX, StatBoxY, ScoreBoxWidth, StatBoxHeight, ScoreLabel, score);
        DrawStatBox(graphics, family, BestBoxX, StatBoxY, BestBoxWidth, StatBoxHeight, BestLabel, best);

        using (var twistFont = CreateFont(family, TwistNameFontSize, FontStyle.Bold))
        using (var twistBrush = new SolidBrush(TilePalette.AccentAlt))
        {
            graphics.DrawString(displayName, twistFont, twistBrush, (float)HudX, (float)TwistNameY);
        }

        using (var statusFont = CreateFont(family, TwistStatusFontSize, FontStyle.Regular))
        using (var statusBrush = new SolidBrush(TilePalette.HudText))
        {
            graphics.DrawString(statusText, statusFont, statusBrush, (float)HudX, (float)TwistStatusY);
        }
    }

    /// <summary>
    /// Draws one stat box: a rounded rectangle in <see cref="TilePalette.EmptyCell"/> with a label and an
    /// invariant-culture integer value.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="family">The system font family.</param>
    /// <param name="boxX">Left edge of the box in pixels.</param>
    /// <param name="boxY">Top edge of the box in pixels.</param>
    /// <param name="boxWidth">Box width in pixels.</param>
    /// <param name="boxHeight">Box height in pixels.</param>
    /// <param name="label">The stat label text.</param>
    /// <param name="value">The stat value.</param>
    private static void DrawStatBox(
        Graphics graphics,
        FontFamily family,
        int boxX,
        int boxY,
        int boxWidth,
        int boxHeight,
        string label,
        int value)
    {
        using (var boxBrush = new SolidBrush(TilePalette.EmptyCell))
        using (GraphicsPath boxPath = CreateRoundedRectangle(boxX, boxY, boxWidth, boxHeight, StatBoxCornerRadius))
        {
            graphics.FillPath(boxBrush, boxPath);
        }

        using (var labelFont = CreateFont(family, HudLabelFontSize, FontStyle.Regular))
        using (var labelBrush = new SolidBrush(TilePalette.HudText))
        {
            graphics.DrawString(label, labelFont, labelBrush, (float)(boxX + StatTextOffsetX), (float)(boxY + StatLabelOffsetY));
        }

        string valueText = value.ToString(CultureInfo.InvariantCulture);
        using (var valueFont = CreateFont(family, HudValueFontSize, FontStyle.Bold))
        using (var valueBrush = new SolidBrush(TilePalette.HudText))
        {
            graphics.DrawString(valueText, valueFont, valueBrush, (float)(boxX + StatTextOffsetX), (float)(boxY + StatValueOffsetY));
        }
    }

    /// <summary>
    /// Draws one non-zero tile: its rounded background from <see cref="TilePalette.ForTile"/>,
    /// the merge-pulse outline when the tile is a merge target, and its centered value text from
    /// <see cref="TilePalette.ForTileText"/>. The move/merge transform is driven only by
    /// <paramref name="moveProgress"/> and <see cref="AnimationState.ActiveMerges"/>.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="animation">The animation state read (never mutated).</param>
    /// <param name="row">Board row, 0 through 3.</param>
    /// <param name="col">Board column, 0 through 3.</param>
    /// <param name="value">The non-zero tile value.</param>
    /// <param name="moveProgress">Move progress clamped to 0.0 through 1.0.</param>
    /// <param name="family">The system font family.</param>
    private static void DrawTile(
        Graphics graphics,
        AnimationState animation,
        int row,
        int col,
        int value,
        double moveProgress,
        FontFamily family)
    {
        float cellLeft = CellLeft(col);
        float cellTop = CellTop(row);
        float centerX = cellLeft + (CellSize / 2.0f);
        float centerY = cellTop + (CellSize / 2.0f);

        bool isMerged = false;
        IReadOnlyList<MergeEvent> merges = animation.ActiveMerges;
        for (int index = 0; index < merges.Count; index++)
        {
            MergeEvent merge = merges[index];
            if (merge.Row == row && merge.Col == col)
            {
                isMerged = true;
                break;
            }
        }

        // IMPLEMENTATION DECISION: the move transform is a settle scale around the cell center rather than
        // a translation. Rationale: AnimationState exposes no slide direction and only MoveProgress/ActiveMerges;
        // 0.94..1.00 for ordinary tiles and 1.08..1.00 for merge targets keeps adjacent merged tiles apart
        // (max non-overlapping scale is (110 + 10) / 110 ~= 1.0909). Alternatives: a directional translation
        // (rejected — requires state the animation contract does not expose).
        double scale = isMerged
            ? MergeMaxScale - (MergePulseScaleRange * moveProgress)
            : MoveMinScale + (MoveScaleRange * moveProgress);

        float drawWidth = (float)(CellSize * scale);
        float drawHeight = (float)(CellSize * scale);
        float tileX = centerX - (drawWidth / 2.0f);
        float tileY = centerY - (drawHeight / 2.0f);

        using (var tileBrush = new SolidBrush(TilePalette.ForTile(value)))
        using (GraphicsPath tilePath = CreateRoundedRectangle(tileX, tileY, drawWidth, drawHeight, CellCornerRadius))
        {
            graphics.FillPath(tileBrush, tilePath);
        }

        if (isMerged)
        {
            int outlineAlpha = (int)Math.Round(Math.Clamp(MergeOutlineMaxAlpha * (1.0 - moveProgress), 0.0, 255.0));
            if (outlineAlpha > 0)
            {
                Color outlineColor = Color.FromArgb(
                    outlineAlpha,
                    TilePalette.Accent.R,
                    TilePalette.Accent.G,
                    TilePalette.Accent.B);
                using var outlinePen = new Pen(outlineColor, MergeOutlinePenWidth);
                using GraphicsPath outlinePath = CreateRoundedRectangle(tileX, tileY, drawWidth, drawHeight, CellCornerRadius);
                graphics.DrawPath(outlinePen, outlinePath);
            }
        }

        string text = value.ToString(CultureInfo.InvariantCulture);
        float fontSize = TileFontSize(value);
        using (var tileFont = CreateFont(family, fontSize, FontStyle.Bold))
        using (var textBrush = new SolidBrush(TilePalette.ForTileText(value)))
        using (StringFormat centerFormat = CreateCenteredStringFormat())
        {
            graphics.DrawString(
                text,
                tileFont,
                textBrush,
                new RectangleF(tileX, tileY, drawWidth, drawHeight),
                centerFormat);
        }
    }

    /// <summary>
    /// Selects the tile value font size by value: 34 px up to 64, 30 px up to 512, 26 px up to 2048 and
    /// 22 px above 2048 (always bold at the call site).
    /// </summary>
    /// <param name="value">The tile value.</param>
    /// <returns>The font size in pixels.</returns>
    private static float TileFontSize(int value)
    {
        if (value <= 64)
        {
            return TileSmallFontSize;
        }

        if (value <= 512)
        {
            return TileMediumFontSize;
        }

        if (value <= 2048)
        {
            return TileLargeFontSize;
        }

        return TileExtraLargeFontSize;
    }

    /// <summary>
    /// Draws every live particle in list order as a filled ellipse centered on the particle position.
    /// Particles with a non-positive radius are skipped and the RGB channels are clamped to 0 through 255.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="animation">The animation state read (never mutated).</param>
    private static void DrawParticles(Graphics graphics, AnimationState animation)
    {
        IReadOnlyList<Particle> particles = animation.Particles;
        for (int index = 0; index < particles.Count; index++)
        {
            Particle particle = particles[index];
            float radius = particle.Radius;
            if (radius <= 0.0f)
            {
                continue;
            }

            int red = Math.Clamp(particle.Red, 0, 255);
            int green = Math.Clamp(particle.Green, 0, 255);
            int blue = Math.Clamp(particle.Blue, 0, 255);
            using var particleBrush = new SolidBrush(Color.FromArgb(255, red, green, blue));
            graphics.FillEllipse(
                particleBrush,
                particle.X - radius,
                particle.Y - radius,
                radius * 2.0f,
                radius * 2.0f);
        }
    }

    /// <summary>
    /// Draws the achievement toast banner at (110, 150, 480, 44) while a toast is active, applying
    /// <paramref name="toastOpacity"/> to both the banner background and the two text lines.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="animation">The animation state read (never mutated).</param>
    /// <param name="toastOpacity">Toast opacity clamped to 0.0 through 1.0.</param>
    /// <param name="family">The system font family.</param>
    private static void DrawToast(Graphics graphics, AnimationState animation, double toastOpacity, FontFamily family)
    {
        string? name = animation.ActiveToastName;
        if (name is null)
        {
            return;
        }

        int alpha = Math.Clamp((int)Math.Round(toastOpacity * 255.0), 0, 255);
        if (alpha == 0)
        {
            return;
        }

        string description = animation.ActiveToastDescription ?? string.Empty;
        string title = ToastTitlePrefix + name;

        Color bannerColor = Color.FromArgb(alpha, TilePalette.Accent.R, TilePalette.Accent.G, TilePalette.Accent.B);
        using (var bannerBrush = new SolidBrush(bannerColor))
        using (GraphicsPath bannerPath = CreateRoundedRectangle(ToastX, ToastY, ToastWidth, ToastHeight, ToastCornerRadius))
        {
            graphics.FillPath(bannerBrush, bannerPath);
        }

        Color textColor = Color.FromArgb(alpha, TilePalette.HudText.R, TilePalette.HudText.G, TilePalette.HudText.B);
        using (var titleFont = CreateFont(family, ToastTitleFontSize, FontStyle.Bold))
        using (var titleBrush = new SolidBrush(textColor))
        {
            graphics.DrawString(
                title,
                titleFont,
                titleBrush,
                new RectangleF(ToastTextX, ToastTitleY, ToastTextWidth, ToastLineHeight));
        }

        using (var descriptionFont = CreateFont(family, ToastDescriptionFontSize, FontStyle.Regular))
        using (var descriptionBrush = new SolidBrush(textColor))
        {
            graphics.DrawString(
                description,
                descriptionFont,
                descriptionBrush,
                new RectangleF(ToastTextX, ToastDescriptionY, ToastTextWidth, ToastLineHeight));
        }
    }

    /// <summary>
    /// Draws the game-over overlay at (110, 150, 480, 480): the translucent
    /// <see cref="TilePalette.OverlayDim"/> dim followed by the centered title, final score and restart hint.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="state">The game state read (never mutated).</param>
    /// <param name="family">The system font family.</param>
    private static void DrawGameOverOverlay(Graphics graphics, GameState state, FontFamily family)
    {
        using (var dimBrush = new SolidBrush(TilePalette.OverlayDim))
        {
            graphics.FillRectangle(dimBrush, OverlayX, OverlayY, OverlayWidth, OverlayHeight);
        }

        using StringFormat centerFormat = CreateCenteredStringFormat();

        using (var titleFont = CreateFont(family, GameOverTitleFontSize, FontStyle.Bold))
        using (var titleBrush = new SolidBrush(TilePalette.HudText))
        {
            graphics.DrawString(
                GameOverTitleText,
                titleFont,
                titleBrush,
                new RectangleF(OverlayX, GameOverTitleY, OverlayWidth, GameOverTitleHeight),
                centerFormat);
        }

        string finalScoreText = FinalScorePrefix + state.CurrentScore.ToString(CultureInfo.InvariantCulture);
        using (var scoreFont = CreateFont(family, FinalScoreFontSize, FontStyle.Bold))
        using (var scoreBrush = new SolidBrush(TilePalette.HudText))
        {
            graphics.DrawString(
                finalScoreText,
                scoreFont,
                scoreBrush,
                new RectangleF(OverlayX, FinalScoreY, OverlayWidth, FinalScoreHeight),
                centerFormat);
        }

        using (var hintFont = CreateFont(family, GameOverHintFontSize, FontStyle.Regular))
        using (var hintBrush = new SolidBrush(TilePalette.HudText))
        {
            graphics.DrawString(
                GameOverHintText,
                hintFont,
                hintBrush,
                new RectangleF(OverlayX, GameOverHintY, OverlayWidth, GameOverHintHeight),
                centerFormat);
        }
    }

    /// <summary>
    /// Draws the footer controls hint centered in (30, 710, 640, 60).
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="family">The system font family.</param>
    private static void DrawFooter(Graphics graphics, FontFamily family)
    {
        using StringFormat centerFormat = CreateCenteredStringFormat();
        using var footerFont = CreateFont(family, FooterFontSize, FontStyle.Regular);
        using var footerBrush = new SolidBrush(TilePalette.HudText);
        graphics.DrawString(
            FooterText,
            footerFont,
            footerBrush,
            new RectangleF(FooterX, FooterY, FooterWidth, FooterHeight),
            centerFormat);
    }

    /// <summary>
    /// Computes the left edge of a board column: 5 px board padding plus the cell width and gap.
    /// </summary>
    /// <param name="col">Column index, 0 through 3.</param>
    /// <returns>The left edge in pixels (115, 235, 355, 475).</returns>
    private static float CellLeft(int col)
    {
        return BoardX + BoardPadding + (col * (CellSize + CellGap));
    }

    /// <summary>
    /// Computes the top edge of a board row: 5 px board padding plus the cell height and gap.
    /// </summary>
    /// <param name="row">Row index, 0 through 3.</param>
    /// <returns>The top edge in pixels (155, 275, 395, 515).</returns>
    private static float CellTop(int row)
    {
        return BoardY + BoardPadding + (row * (CellSize + CellGap));
    }

    /// <summary>
    /// Builds a rounded-rectangle <see cref="GraphicsPath"/> from four 90-degree arcs.
    /// The caller owns and must dispose the returned path.
    /// </summary>
    /// <param name="x">Left edge in pixels.</param>
    /// <param name="y">Top edge in pixels.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <param name="radius">Corner radius in pixels; clamped to half the smaller dimension.</param>
    /// <returns>A closed rounded-rectangle path.</returns>
    private static GraphicsPath CreateRoundedRectangle(float x, float y, float width, float height, float radius)
    {
        var path = new GraphicsPath();
        float maxRadius = Math.Min(width, height) / 2.0f;
        float effectiveRadius = Math.Min(radius, maxRadius);
        if (effectiveRadius <= 0.0f)
        {
            path.AddRectangle(new RectangleF(x, y, width, height));
            return path;
        }

        float diameter = effectiveRadius * 2.0f;
        path.AddArc(x, y, diameter, diameter, 180.0f, 90.0f);
        path.AddArc(x + width - diameter, y, diameter, diameter, 270.0f, 90.0f);
        path.AddArc(x + width - diameter, y + height - diameter, diameter, diameter, 0.0f, 90.0f);
        path.AddArc(x, y + height - diameter, diameter, diameter, 90.0f, 90.0f);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Creates a font whose size is interpreted in device pixels, matching the fixed device-pixel layout
    /// constants. The caller owns and must dispose the returned font.
    /// </summary>
    /// <param name="family">The font family.</param>
    /// <param name="sizeInPixels">The font em size in pixels.</param>
    /// <param name="style">The font style.</param>
    /// <returns>A font sized in <see cref="GraphicsUnit.Pixel"/>.</returns>
    private static Font CreateFont(FontFamily family, float sizeInPixels, FontStyle style)
    {
        return new Font(family, sizeInPixels, style, GraphicsUnit.Pixel);
    }

    /// <summary>
    /// Creates a <see cref="StringFormat"/> with both horizontal and vertical centering.
    /// The caller owns and must dispose the returned format.
    /// </summary>
    /// <returns>A centered string format.</returns>
    private static StringFormat CreateCenteredStringFormat()
    {
        return new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
        };
    }

    /// <summary>
    /// Clamps a value to the range 0.0 through 1.0; NaN becomes 0.0.
    /// </summary>
    /// <param name="value">The value to clamp.</param>
    /// <returns>The clamped value.</returns>
    // Keep in sync with AnimationState.Clamp01: the two copies must stay identical.
    private static double Clamp01(double value)
    {
        if (double.IsNaN(value))
        {
            return 0.0;
        }

        if (value < 0.0)
        {
            return 0.0;
        }

        if (value > 1.0)
        {
            return 1.0;
        }

        return value;
    }
}