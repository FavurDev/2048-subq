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
/// The ten draw stages are drawn in a fixed order: background, HUD, board frame, empty cells, non-zero
/// tiles with the slide/merge-pulse/spawn-in feedback, merge particles, score-delta pop, achievement
/// toast, game-over overlay and footer.
/// Every GDI+ object created for a frame is disposed before <see cref="Render"/> returns.
/// All font sizes are device pixels (<see cref="GraphicsUnit.Pixel"/>), matching the fixed device-pixel
/// layout constants (ADR-009); text does not scale with the monitor DPI.
/// </remarks>
public sealed class Renderer
{
    private const int GridSize = 4;

    private const int HudX = 30;
    private const int HudY = 24;
    private const int HudWidth = 640;
    private const int HudHeight = 110;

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
    private const int ToastY = 648;
    private const int ToastWidth = 480;
    private const int ToastHeight = 44;
    private const float ToastCornerRadius = 8.0f;
    private const int ToastTextX = 122;
    private const int ToastTitleY = 649;
    private const int ToastDescriptionY = 668;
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

    private const double SpawnMinScale = 0.6;
    private const double SpawnScaleRange = 0.4;
    private const double MergeMaxScale = 1.08;
    private const double MergePulseScaleRange = 0.08;
    private const float MergeOutlinePenWidth = 3.0f;
    private const double MergeOutlineMaxAlpha = 255.0;

    private const int ScoreDeltaPopX = ScoreBoxX;
    private const int ScoreDeltaPopWidth = ScoreBoxWidth;
    private const int ScoreDeltaPopStartY = StatBoxY + StatBoxHeight + 16;
    private const int ScoreDeltaPopRise = 12;
    private const int ScoreDeltaPopHeight = 24;
    private const float ScoreDeltaPopFontSize = 18.0f;
    private const string ScoreDeltaPrefix = "+";

    // Public geometry mirrors the private layout constants so tests can assert region
    // non-intersection and band containment against the same single source of truth.
    /// <summary>HUD region of the 700x800 client area: (30, 24, 640, 110).</summary>
    public static readonly Rectangle HudBounds = new(HudX, HudY, HudWidth, HudHeight);
    /// <summary>Board region of the 700x800 client area: (110, 150, 480, 480).</summary>
    public static readonly Rectangle BoardBounds = new(BoardX, BoardY, BoardWidth, BoardHeight);
    /// <summary>Game-over overlay region of the 700x800 client area: (110, 150, 480, 480).</summary>
    public static readonly Rectangle GameOverOverlayBounds = new(OverlayX, OverlayY, OverlayWidth, OverlayHeight);
    /// <summary>Achievement toast banner region below the board: (110, 648, 480, 44).</summary>
    public static readonly Rectangle ToastBounds = new(ToastX, ToastY, ToastWidth, ToastHeight);
    /// <summary>Achievement toast title text band inside the banner: (122, 649, 456, 18).</summary>
    public static readonly Rectangle ToastTitleBounds = new(ToastTextX, ToastTitleY, ToastTextWidth, ToastLineHeight);
    /// <summary>Achievement toast description text band inside the banner: (122, 668, 456, 18).</summary>
    public static readonly Rectangle ToastDescriptionBounds = new(ToastTextX, ToastDescriptionY, ToastTextWidth, ToastLineHeight);
    /// <summary>Footer controls-hint region of the 700x800 client area: (30, 710, 640, 60).</summary>
    public static readonly Rectangle FooterBounds = new(FooterX, FooterY, FooterWidth, FooterHeight);
    /// <summary>Score stat box region in the HUD: (360, 24, 145, 56).</summary>
    public static readonly Rectangle ScoreBoxBounds = new(ScoreBoxX, StatBoxY, ScoreBoxWidth, StatBoxHeight);
    /// <summary>Best-score stat box region in the HUD: (520, 24, 150, 56).</summary>
    public static readonly Rectangle BestBoxBounds = new(BestBoxX, StatBoxY, BestBoxWidth, StatBoxHeight);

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

        // Stage 5: non-zero tiles with palette colors, text and slide/merge/spawn feedback.
        for (int row = 0; row < GridSize; row++)
        {
            for (int col = 0; col < GridSize; col++)
            {
                int value = state.Board[row, col];
                if (value == 0)
                {
                    continue;
                }

                DrawTile(graphics, animation, row, col, value, family);
            }
        }

        // Stage 6: merge particles.
        DrawParticles(graphics, animation);

        // Stage 7: score-delta pop near the Score box.
        DrawScoreDeltaPop(graphics, animation, family);

        // Stage 8: achievement toast (below the board, clear of the game-over overlay).
        if (animation.ActiveToastName is not null)
        {
            DrawToast(graphics, animation, toastOpacity, family);
        }

        // Stage 9: game-over overlay.
        if (state.IsGameOver)
        {
            DrawGameOverOverlay(graphics, state, family);
        }

        // Stage 10: footer controls hint.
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
    /// <see cref="TilePalette.ForTileText"/>. The tile center slides from its source cell to its
    /// destination cell using the eased move progress; merged tiles pulse from 1.08 to 1.00 and
    /// spawned tiles scale in from 0.6 to 1.0; stationary and ordinary moving tiles draw at scale 1.0.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="animation">The animation state read (never mutated).</param>
    /// <param name="row">Board row, 0 through 3.</param>
    /// <param name="col">Board column, 0 through 3.</param>
    /// <param name="value">The non-zero tile value.</param>
    /// <param name="family">The system font family.</param>
    private static void DrawTile(
        Graphics graphics,
        AnimationState animation,
        int row,
        int col,
        int value,
        FontFamily family)
    {
        TileMotion? motion = FindMotion(animation.ActiveMotions, row, col);
        int sourceRow = motion is null ? row : motion.Value.SourceRow;
        int sourceCol = motion is null ? col : motion.Value.SourceCol;
        bool isMerged = motion is not null && motion.Value.IsMerged;
        bool isSpawned = motion is not null && motion.Value.IsSpawned;

        double easedMove = Clamp01(animation.EasedMoveProgress);

        // Slide: interpolate the tile center from the source cell center to the destination cell center.
        double sourceCenterX = CellLeft(sourceCol) + (CellSize / 2.0);
        double sourceCenterY = CellTop(sourceRow) + (CellSize / 2.0);
        double destCenterX = CellLeft(col) + (CellSize / 2.0);
        double destCenterY = CellTop(row) + (CellSize / 2.0);
        double centerX = sourceCenterX + ((destCenterX - sourceCenterX) * easedMove);
        double centerY = sourceCenterY + ((destCenterY - sourceCenterY) * easedMove);

        // IMPLEMENTATION DECISION: only merged and spawned tiles change scale; stationary and ordinary
        // moving tiles stay at 1.0 so a tile that does not move is pixel-identical across the slide.
        // Rationale: removes the old 0.94..1.00 global settle so only the affected tiles animate.
        double scale = 1.0;
        if (isMerged)
        {
            double easedMerge = Clamp01(animation.EasedMergePulseProgress);
            scale = MergeMaxScale - (MergePulseScaleRange * easedMerge);
        }
        else if (isSpawned)
        {
            double easedSpawn = Clamp01(animation.EasedSpawnProgress);
            scale = SpawnMinScale + (SpawnScaleRange * easedSpawn);
        }

        float drawWidth = (float)(CellSize * scale);
        float drawHeight = (float)(CellSize * scale);
        float tileX = (float)(centerX - (drawWidth / 2.0));
        float tileY = (float)(centerY - (drawHeight / 2.0));

        using (var tileBrush = new SolidBrush(TilePalette.ForTile(value)))
        using (GraphicsPath tilePath = CreateRoundedRectangle(tileX, tileY, drawWidth, drawHeight, CellCornerRadius))
        {
            graphics.FillPath(tileBrush, tilePath);
        }

        if (isMerged)
        {
            double easedMerge = Clamp01(animation.EasedMergePulseProgress);
            int outlineAlpha = (int)Math.Round(Math.Clamp(MergeOutlineMaxAlpha * (1.0 - easedMerge), 0.0, 255.0));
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
    /// Finds the first motion whose destination is <paramref name="row"/>, <paramref name="col"/>.
    /// </summary>
    /// <param name="motions">The live motions list.</param>
    /// <param name="row">Destination row, 0 through 3.</param>
    /// <param name="col">Destination column, 0 through 3.</param>
    /// <returns>The matching motion, or <see langword="null"/> when none exists.</returns>
    private static TileMotion? FindMotion(IReadOnlyList<TileMotion> motions, int row, int col)
    {
        for (int index = 0; index < motions.Count; index++)
        {
            TileMotion motion = motions[index];
            if (motion.DestinationRow == row && motion.DestinationCol == col)
            {
                return motion;
            }
        }

        return null;
    }

    /// <summary>
    /// Draws the "+N" score-delta pop near the Score box: it rises 12 px and fades out over the score
    /// pop duration in <see cref="TilePalette.AccentAlt"/>. Returns immediately when there is no
    /// positive score delta or the pop has finished.
    /// </summary>
    /// <param name="graphics">The target drawing surface.</param>
    /// <param name="animation">The animation state read (never mutated).</param>
    /// <param name="family">The system font family.</param>
    private static void DrawScoreDeltaPop(Graphics graphics, AnimationState animation, FontFamily family)
    {
        if (animation.ScoreDelta <= 0)
        {
            return;
        }

        double eased = Clamp01(animation.EasedScorePopProgress);
        if (eased >= 1.0)
        {
            return;
        }

        int alpha = Math.Clamp((int)Math.Round(255.0 * (1.0 - eased)), 0, 255);
        if (alpha <= 0)
        {
            return;
        }

        int offsetY = (int)Math.Round(ScoreDeltaPopRise * eased);
        int rectY = ScoreDeltaPopStartY - offsetY;
        string text = ScoreDeltaPrefix + animation.ScoreDelta.ToString(CultureInfo.InvariantCulture);
        Color color = Color.FromArgb(alpha, TilePalette.AccentAlt.R, TilePalette.AccentAlt.G, TilePalette.AccentAlt.B);

        using var font = CreateFont(family, ScoreDeltaPopFontSize, FontStyle.Bold);
        using var brush = new SolidBrush(color);
        using StringFormat centerFormat = CreateCenteredStringFormat();
        graphics.DrawString(
            text,
            font,
            brush,
            new RectangleF(ScoreDeltaPopX, rectY, ScoreDeltaPopWidth, ScoreDeltaPopHeight),
            centerFormat);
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
    /// Particles with a non-positive radius or alpha are skipped; alpha and the RGB channels are
    /// clamped to 0 through 255.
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

            int alpha = Math.Clamp(particle.Alpha, 0, 255);
            if (alpha <= 0)
            {
                continue;
            }

            int red = Math.Clamp(particle.Red, 0, 255);
            int green = Math.Clamp(particle.Green, 0, 255);
            int blue = Math.Clamp(particle.Blue, 0, 255);
            using var particleBrush = new SolidBrush(Color.FromArgb(alpha, red, green, blue));
            graphics.FillEllipse(
                particleBrush,
                particle.X - radius,
                particle.Y - radius,
                radius * 2.0f,
                radius * 2.0f);
        }
    }

    /// <summary>
    /// Draws the achievement toast banner at (110, 648, 480, 44) — below the board and above the
    /// footer — while a toast is active, using <see cref="TilePalette.ToastBackground"/> and applying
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

        Color bannerColor = Color.FromArgb(alpha, TilePalette.ToastBackground.R, TilePalette.ToastBackground.G, TilePalette.ToastBackground.B);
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