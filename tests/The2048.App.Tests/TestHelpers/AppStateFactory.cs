using System.Reflection;
using The2048.Core;

namespace The2048.App.Tests.TestHelpers;

/// <summary>
/// Builds deterministic <see cref="GameState"/> instances with a known board, without modifying
/// <c>The2048.Core</c>. Internal <see cref="Board.Apply(int[,])"/> is reached by reflection,
/// following the precedent in <c>tests/The2048.Core.Tests/BoardInternalApiTests.cs</c>.
/// </summary>
public static class AppStateFactory
{
    /// <summary>Client width in pixels of the fixed 700x800 application window.</summary>
    public const int ClientWidth = 700;

    /// <summary>Client height in pixels of the fixed 700x800 application window.</summary>
    public const int ClientHeight = 800;

    /// <summary>Width and height of one board cell in pixels.</summary>
    public const int CellSize = 110;

    /// <summary>Left edge of the board rectangle in pixels.</summary>
    public const int GridOriginX = 110;

    /// <summary>Top edge of the board rectangle in pixels.</summary>
    public const int GridOriginY = 150;

    /// <summary>Padding between the board edge and the outer cells in pixels.</summary>
    public const int GridPadding = 5;

    /// <summary>Gap between adjacent cells in pixels.</summary>
    public const int CellGap = 10;

    /// <summary>
    /// Creates a game state backed by the supplied temporary high-score file, with an empty board
    /// (no initial tiles and no randomness consumed).
    /// </summary>
    /// <param name="temp">The temporary high-score file helper; the file is seeded with <c>0</c>.</param>
    /// <param name="random">The random source, or <see langword="null"/> for <see cref="SystemRandomSource"/>(1234).</param>
    /// <returns>A fresh game state with an empty board.</returns>
    public static GameState Create(TempHighScoreFile temp, IRandomSource? random = null)
    {
        File.WriteAllText(temp.Path, "0");
        return new GameState(
            highScorePath: temp.Path,
            random: random ?? new SystemRandomSource(1234),
            twist: new NoTwist(),
            startNewGame: false);
    }

    /// <summary>
    /// Replaces the state's board with the supplied 4x4 grid via the internal
    /// <see cref="Board.Apply(int[,])"/> method.
    /// </summary>
    /// <param name="state">The game state whose board is replaced.</param>
    /// <param name="grid">The 4x4 grid to apply.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the internal <c>Board.Apply</c> method cannot be resolved.
    /// </exception>
    public static void Apply(GameState state, int[,] grid)
    {
        MethodInfo? applyMethod = typeof(Board).GetMethod(
            "Apply",
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: new[] { typeof(int[,]) },
            modifiers: null);

        if (applyMethod is null)
        {
            throw new InvalidOperationException("Board.Apply internal method not found.");
        }

        applyMethod.Invoke(state.Board, new object[] { grid });
    }

    /// <summary>
    /// Computes the post-slide grid for <paramref name="previousGrid"/> in
    /// <paramref name="direction"/>, applies the optional spawned tile, and returns a
    /// <see cref="MoveResult"/> with the same shape <see cref="GameState.Move"/> publishes.
    /// </summary>
    /// <param name="previousGrid">The pre-move 4x4 grid.</param>
    /// <param name="direction">The slide direction.</param>
    /// <param name="spawn">The spawned tile to attach, or <see langword="null"/> for no spawn.</param>
    /// <returns>The constructed move result.</returns>
    public static MoveResult SlideWithSpawn(int[,] previousGrid, Direction direction, TileSpawn? spawn)
    {
        MoveResult slide = new Board(previousGrid).Slide(direction);
        var finalGrid = new int[4, 4];
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                finalGrid[row, col] = slide.NewGrid[row, col];
            }
        }

        if (spawn is not null)
        {
            finalGrid[spawn.Value.Row, spawn.Value.Col] = spawn.Value.Value;
        }

        return new MoveResult(finalGrid, slide.ScoreDelta, slide.BoardChanged, slide.Merges, spawn);
    }

    /// <summary>
    /// Computes the horizontal pixel center of a board column.
    /// </summary>
    /// <param name="col">Board column, 0 through 3.</param>
    /// <returns>The center X coordinate in client pixels.</returns>
    public static int CellCenterX(int col)
    {
        return GridOriginX + GridPadding + (col * (CellSize + CellGap)) + (CellSize / 2);
    }

    /// <summary>
    /// Computes the vertical pixel center of a board row.
    /// </summary>
    /// <param name="row">Board row, 0 through 3.</param>
    /// <returns>The center Y coordinate in client pixels.</returns>
    public static int CellCenterY(int row)
    {
        return GridOriginY + GridPadding + (row * (CellSize + CellGap)) + (CellSize / 2);
    }
}
