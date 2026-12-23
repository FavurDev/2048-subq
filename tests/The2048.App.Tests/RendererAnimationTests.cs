using System.Drawing;
using The2048.App;
using The2048.App.Tests.TestHelpers;
using The2048.Core;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Pixel-level renderer tests for the slide, stationary, merge pulse, spawn-in, score pop and
/// particle feedback stages (finding GR-83c67bbf.1.4).
/// </summary>
public class RendererAnimationTests
{
    [Fact]
    public void DrawTile_MovingTile_RendersAtSourceCellEarly_AndDestinationCellWhenSettled()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        AppStateFactory.Apply(state, result.NewGrid);

        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);
        animation.Update(1);

        // Act
        using (Bitmap bitmapEarly = FrameRenderer.RenderToBitmap(state, animation))
        {
            // Assert (early, tile still near source)
            Assert.Equal(TilePalette.Tile2, bitmapEarly.GetPixel(330, 250));
            Assert.Equal(TilePalette.EmptyCell, bitmapEarly.GetPixel(210, 250));
        }

        // Act
        animation.Update(1000);

        using (Bitmap bitmapSettled = FrameRenderer.RenderToBitmap(state, animation))
        {
            // Assert (settled, tile at destination)
            Assert.Equal(TilePalette.Tile2, bitmapSettled.GetPixel(210, 250));
            Assert.Equal(TilePalette.EmptyCell, bitmapSettled.GetPixel(330, 250));
        }
    }

    [Fact]
    public void DrawTile_StationaryTile_DoesNotPulse_DuringSlide()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] previousGrid =
        {
            { 2, 4, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 2 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 4));
        AppStateFactory.Apply(state, result.NewGrid);

        var animationMid = new AnimationState();
        animationMid.BeginMove(result, previousGrid, Direction.Left);
        animationMid.Update(60);

        var animationRest = new AnimationState();
        animationRest.BeginMove(result, previousGrid, Direction.Left);
        animationRest.Update(1000);

        // Act
        using Bitmap bitmapMid = FrameRenderer.RenderToBitmap(state, animationMid);
        using Bitmap bitmapRest = FrameRenderer.RenderToBitmap(state, animationRest);

        // Assert
        Assert.Equal(
            FrameRenderer.CopyRegionBytes(bitmapMid, new Rectangle(115, 155, 110, 110)),
            FrameRenderer.CopyRegionBytes(bitmapRest, new Rectangle(115, 155, 110, 110)));
        Assert.Equal(
            FrameRenderer.CopyRegionBytes(bitmapMid, new Rectangle(235, 155, 110, 110)),
            FrameRenderer.CopyRegionBytes(bitmapRest, new Rectangle(235, 155, 110, 110)));
        Assert.NotEqual(
            FrameRenderer.CopyRegionBytes(bitmapMid, new Rectangle(115, 515, 110, 110)),
            FrameRenderer.CopyRegionBytes(bitmapRest, new Rectangle(115, 515, 110, 110)));
    }

    [Fact]
    public void DrawTile_MergedTile_ScalesDuringMergePulse_AndSettlesToCellSize()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] previousGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        AppStateFactory.Apply(state, result.NewGrid);

        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);
        animation.Update(120);

        // Act
        using (Bitmap bitmapPulse = FrameRenderer.RenderToBitmap(state, animation))
        {
            (int Left, int Right) span = FrameRenderer.ColorSpanOnRow(bitmapPulse, 210, TilePalette.Tile4);

            // Assert (pulse)
            Assert.True(span.Right - span.Left + 1 >= 115, "merged tile must be scaled above the 110 px cell");
            Assert.True(FrameRenderer.ContainsColor(
                bitmapPulse,
                new Rectangle(108, 208, 124, 4),
                TilePalette.Accent));
        }

        // Act
        animation.Update(1000);

        using (Bitmap bitmapRest = FrameRenderer.RenderToBitmap(state, animation))
        {
            (int Left, int Right) spanRest = FrameRenderer.ColorSpanOnRow(bitmapRest, 210, TilePalette.Tile4);

            // Assert (settled)
            Assert.Equal(110, spanRest.Right - spanRest.Left + 1);
            Assert.False(FrameRenderer.ContainsColor(
                bitmapRest,
                new Rectangle(108, 208, 124, 4),
                TilePalette.Accent));
        }
    }

    [Fact]
    public void DrawTile_SpawnedTile_ScalesInFromSixtyPercent()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        AppStateFactory.Apply(state, result.NewGrid);

        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);
        animation.Update(120);

        // Act
        using (Bitmap bitmapEarly = FrameRenderer.RenderToBitmap(state, animation))
        {
            (int Left, int Right) span = FrameRenderer.ColorSpanOnRow(bitmapEarly, 570, TilePalette.Tile2);

            // Assert
            Assert.InRange(span.Left, 495, 500);
            Assert.InRange(span.Right, 560, 566);
            Assert.InRange(span.Right - span.Left + 1, 62, 70);
        }

        // Act
        animation.Update(1000);

        using (Bitmap bitmapRest = FrameRenderer.RenderToBitmap(state, animation))
        {
            (int Left, int Right) spanRest = FrameRenderer.ColorSpanOnRow(bitmapRest, 570, TilePalette.Tile2);

            // Assert
            Assert.Equal(110, spanRest.Right - spanRest.Left + 1);
            Assert.Equal(475, spanRest.Left);
        }
    }

    [Fact]
    public void Render_WithScoreDelta_DrawsScorePopNearScoreBox_ThatFadesOut()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] previousGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        AppStateFactory.Apply(state, result.NewGrid);

        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Act
        using (Bitmap bitmapEarly = FrameRenderer.RenderToBitmap(state, animation))
        {
            // Assert
            Assert.True(FrameRenderer.ContainsColor(
                bitmapEarly,
                new Rectangle(360, 84, 145, 40),
                TilePalette.AccentAlt));
        }

        // Act
        animation.Update(1000);

        using (Bitmap bitmapLate = FrameRenderer.RenderToBitmap(state, animation))
        {
            // Assert
            Assert.False(FrameRenderer.ContainsColor(
                bitmapLate,
                new Rectangle(360, 84, 145, 40),
                TilePalette.AccentAlt));
        }
    }

    [Fact]
    public void Render_WithNoScoreDelta_DrawsNoScorePop()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        AppStateFactory.Apply(state, result.NewGrid);

        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Act
        using Bitmap bitmap = FrameRenderer.RenderToBitmap(state, animation);

        // Assert
        Assert.False(FrameRenderer.ContainsColor(
            bitmap,
            new Rectangle(360, 84, 145, 40),
            TilePalette.AccentAlt));
    }

    [Fact]
    public void DrawParticles_RendersFadedDriftingParticles()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] grid =
        {
            { 4, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        var result = new MoveResult(grid, 0, true, new[] { new MergeEvent(0, 0, 4) }, null);
        AppStateFactory.Apply(state, grid);

        var animation = new AnimationState();
        animation.BeginMove(result, null, Direction.Left);

        // Act
        using (Bitmap bitmap0 = FrameRenderer.RenderToBitmap(state, animation))
        {
            Color pixel0 = bitmap0.GetPixel(200, 210);

            // Assert
            Assert.Equal(Color.FromArgb(255, 233, 69, 96), pixel0);
        }

        // Act
        animation.Update(200);

        using (Bitmap bitmap200 = FrameRenderer.RenderToBitmap(state, animation))
        {
            Color pixelDrift = bitmap200.GetPixel(242, 210);
            Color pixelOld = bitmap200.GetPixel(200, 210);

            // Assert
            Assert.NotEqual(TilePalette.EmptyCell, pixelDrift);
            Assert.NotEqual(Color.FromArgb(255, 233, 69, 96), pixelDrift);
            Assert.Equal(TilePalette.Tile4, pixelOld);
        }
    }
}
