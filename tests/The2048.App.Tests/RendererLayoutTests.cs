using System.Drawing;
using The2048.App;
using The2048.App.Tests.TestHelpers;
using The2048.Core;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Verifies achievement toast placement and rendered-board invariance
/// (finding GR-83c67bbf.1.2).
/// </summary>
public class RendererLayoutTests
{
    [Fact]
    public void ToastBounds_DoesNotIntersect_BoardBounds()
    {
        // Arrange
        Rectangle board = Renderer.BoardBounds;
        Rectangle toast = Renderer.ToastBounds;

        // Act
        bool intersects = toast.IntersectsWith(board);

        // Assert
        Assert.Equal(new Rectangle(110, 150, 480, 480), board);
        Assert.Equal(new Rectangle(110, 648, 480, 44), toast);
        Assert.False(intersects);
        Assert.True(toast.Top > board.Bottom);
    }

    [Fact]
    public void ToastBounds_DoesNotIntersect_FooterBounds()
    {
        // Arrange
        Rectangle toast = Renderer.ToastBounds;
        Rectangle footer = Renderer.FooterBounds;

        // Act
        bool intersects = toast.IntersectsWith(footer);

        // Assert
        Assert.Equal(new Rectangle(30, 710, 640, 60), footer);
        Assert.False(intersects);
        Assert.True(toast.Bottom < footer.Top);
    }

    [Fact]
    public void ToastBounds_IsWithinClientArea()
    {
        // Arrange
        Rectangle toast = Renderer.ToastBounds;

        // Act / Assert
        Assert.True(toast.Left >= 0 && toast.Top >= 0 && toast.Right <= 700 && toast.Bottom <= 800);
    }

    [Fact]
    public void ToastTitleBounds_IsInside_ToastBounds()
    {
        // Arrange
        Rectangle toast = Renderer.ToastBounds;
        Rectangle title = Renderer.ToastTitleBounds;

        // Act
        bool contains = toast.Contains(title);

        // Assert
        Assert.Equal(new Rectangle(122, 649, 456, 18), title);
        Assert.True(contains);
    }

    [Fact]
    public void ToastDescriptionBounds_IsInside_ToastBounds_AndClearOfTitle()
    {
        // Arrange
        Rectangle toast = Renderer.ToastBounds;
        Rectangle title = Renderer.ToastTitleBounds;
        Rectangle description = Renderer.ToastDescriptionBounds;

        // Act
        bool descriptionContains = toast.Contains(description);

        // Assert
        Assert.Equal(new Rectangle(122, 668, 456, 18), description);
        Assert.True(descriptionContains);
        Assert.False(title.IntersectsWith(description));
        Assert.True(title.Bottom <= description.Top);
    }

    [Fact]
    public void RenderedBitmap_BoardRegion_IsPixelIdentical_WithAndWithoutActiveToast()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        int[,] previousGrid =
        {
            { 0, 0, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        AppStateFactory.Apply(state, result.NewGrid);

        var animationPlain = new AnimationState();
        animationPlain.BeginMove(result, previousGrid, Direction.Left);
        animationPlain.Update(60);

        var animationToast = new AnimationState();
        animationToast.BeginMove(result, previousGrid, Direction.Left);
        animationToast.Update(60);
        animationToast.EnqueueToast("First Merge", "Merge two tiles to create a 4.");

        using Bitmap bitmapPlain = FrameRenderer.RenderToBitmap(state, animationPlain);
        using Bitmap bitmapToast = FrameRenderer.RenderToBitmap(state, animationToast);

        // Act
        byte[] boardPlain = FrameRenderer.CopyRegionBytes(bitmapPlain, Renderer.BoardBounds);
        byte[] boardToast = FrameRenderer.CopyRegionBytes(bitmapToast, Renderer.BoardBounds);
        byte[] toastPlain = FrameRenderer.CopyRegionBytes(bitmapPlain, Renderer.ToastBounds);
        byte[] toastToast = FrameRenderer.CopyRegionBytes(bitmapToast, Renderer.ToastBounds);

        // Assert
        Assert.Equal(boardPlain, boardToast);
        Assert.NotEqual(toastPlain, toastToast);
    }

    [Fact]
    public void RenderedBitmap_BoardRegion_IsPixelIdentical_WithAndWithoutActiveToast_AtGameOver()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp, new ScriptedRandomSource(0, 0));
        AppStateFactory.Apply(state, new int[,]
        {
            { 2, 4, 2, 4 },
            { 4, 2, 4, 2 },
            { 2, 4, 2, 4 },
            { 0, 4, 2, 4 },
        });

        bool moved = state.Move(Direction.Left);
        Assert.True(moved);
        Assert.True(state.IsGameOver);

        var animationPlain = new AnimationState();
        var animationToast = new AnimationState();
        animationToast.EnqueueToast("First Merge", "Merge two tiles to create a 4.");

        using Bitmap bitmapPlain = FrameRenderer.RenderToBitmap(state, animationPlain);
        using Bitmap bitmapToast = FrameRenderer.RenderToBitmap(state, animationToast);

        // Act
        byte[] boardPlain = FrameRenderer.CopyRegionBytes(bitmapPlain, Renderer.BoardBounds);
        byte[] boardToast = FrameRenderer.CopyRegionBytes(bitmapToast, Renderer.BoardBounds);

        // Assert
        Assert.Equal(boardPlain, boardToast);
    }

    [Fact]
    public void Render_WithActiveToast_DrawsBannerInsideToastBounds()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        AppStateFactory.Apply(state, new int[,]
        {
            { 2, 4, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 8 },
            { 0, 0, 0, 0 },
        });

        var animation = new AnimationState();
        animation.EnqueueToast("First Merge", "Merge two tiles to create a 4.");

        using Bitmap bitmap = FrameRenderer.RenderToBitmap(state, animation);

        // Act / Assert
        Assert.Equal(TilePalette.ToastBackground, bitmap.GetPixel(120, 652));
        Assert.True(FrameRenderer.ContainsColor(bitmap, Renderer.ToastBounds, TilePalette.ToastBackground));
        Assert.False(FrameRenderer.ContainsColor(bitmap, Renderer.BoardBounds, TilePalette.ToastBackground));
    }

    [Fact]
    public void Render_WithActiveToast_DrawsTitleAndDescriptionText()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp);
        AppStateFactory.Apply(state, new int[,]
        {
            { 2, 4, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 8 },
            { 0, 0, 0, 0 },
        });

        var animation = new AnimationState();
        animation.EnqueueToast("First Merge", "Merge two tiles to create a 4.");

        using Bitmap bitmap = FrameRenderer.RenderToBitmap(state, animation);

        // Act / Assert
        Assert.True(FrameRenderer.ContainsColor(bitmap, Renderer.ToastTitleBounds, TilePalette.HudText));
        Assert.True(FrameRenderer.ContainsColor(bitmap, Renderer.ToastDescriptionBounds, TilePalette.HudText));
    }
}
