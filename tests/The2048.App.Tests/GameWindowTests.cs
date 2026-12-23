using System.Reflection;
using System.Windows.Forms;
using The2048.App;
using The2048.App.Tests.TestHelpers;
using The2048.Core;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Verifies the <see cref="GameWindow.OnKeyDown"/> wiring to the animation pipeline
/// (findings GR-83c67bbf.1.1 and GR-83c67bbf.1.4).
/// </summary>
[Collection("WinFormsSta")]
public class GameWindowTests
{
    private static void InvokeOnKeyDown(GameWindow window, KeyEventArgs args)
    {
        MethodInfo? method = typeof(GameWindow).GetMethod(
            "OnKeyDown",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        method!.Invoke(window, new object[] { args });
    }

    [Fact]
    public void OnKeyDown_Move_PassesPreMoveGridToAnimationState()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        // The spawn is scripted to empty-cell index 4 (cell (1,1)) so the source cell (0,1)
        // stays empty and can be asserted after the move; index 0 would spawn at (0,1).
        GameState state = AppStateFactory.Create(temp, new ScriptedRandomSource(4, 0));
        AppStateFactory.Apply(state, new int[,]
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        });
        var animation = new AnimationState();

        // Act
        Exception? staException = StaThread.Run(() =>
        {
            using var window = new GameWindow(state, new Renderer(), animation, new InputHandler());
            var args = new KeyEventArgs(Keys.Left);
            InvokeOnKeyDown(window, args);

            // Assert
            Assert.Equal(2, state.Board[0, 0]);
            Assert.Equal(0, state.Board[0, 1]);

            TileMotion? motion = null;
            foreach (TileMotion candidate in animation.ActiveMotions)
            {
                if (candidate.DestinationRow == 0 && candidate.DestinationCol == 0)
                {
                    motion = candidate;
                    break;
                }
            }

            Assert.True(motion.HasValue, "Expected a TileMotion for destination (0, 0).");
            TileMotion found = motion.Value;
            Assert.Equal(0, found.SourceRow);
            Assert.Equal(1, found.SourceCol);
            Assert.Equal(2, found.Value);
            Assert.False(found.IsMerged);
            Assert.True(animation.IsAnimating);
            Assert.Equal(0.0, animation.MoveProgress);
            Assert.True(args.Handled);
        });

        Assert.Null(staException);
    }

    [Fact]
    public void OnKeyDown_IllegalMove_DoesNotAnimate()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp, new ScriptedRandomSource(0, 0));
        AppStateFactory.Apply(state, new int[,]
        {
            { 2, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        });
        var animation = new AnimationState();

        // Act
        Exception? staException = StaThread.Run(() =>
        {
            using var window = new GameWindow(state, new Renderer(), animation, new InputHandler());
            var args = new KeyEventArgs(Keys.Left);
            InvokeOnKeyDown(window, args);

            // Assert
            Assert.False(animation.IsAnimating);
            Assert.Equal(0, animation.ActiveMotions.Count);
            Assert.Equal(2, state.Board[0, 0]);
            Assert.Equal(0, state.Board[0, 3]);
            Assert.True(args.Handled);
        });

        Assert.Null(staException);
    }

    [Fact]
    public void OnKeyDown_Undo_ClearsAnimation()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        GameState state = AppStateFactory.Create(temp, new ScriptedRandomSource(0, 0));
        AppStateFactory.Apply(state, new int[,]
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        });
        var animation = new AnimationState();

        // Act
        Exception? staException = StaThread.Run(() =>
        {
            using var window = new GameWindow(state, new Renderer(), animation, new InputHandler());

            InvokeOnKeyDown(window, new KeyEventArgs(Keys.Left));
            Assert.True(animation.IsAnimating);

            InvokeOnKeyDown(window, new KeyEventArgs(Keys.U));

            // Assert
            Assert.Equal(2, state.Board[0, 1]);
            Assert.Equal(0, state.Board[0, 0]);
            Assert.False(animation.IsAnimating);
            Assert.Equal(0, animation.ActiveMotions.Count);
        });

        Assert.Null(staException);
    }
}
