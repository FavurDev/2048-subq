using Xunit;
using The2048.Core;
using The2048.Core.Tests.TestHelpers;

namespace The2048.Core.Tests;

/// <summary>
/// Tests for <see cref="History"/> at its own public API level: exact restore, LIFO ordering,
/// empty-history null, deep-copy isolation in both directions, unbounded 1,000-snapshot capacity,
/// <see cref="History.Count"/> and <see cref="History.Clear"/>.
/// </summary>
public class HistoryUndoTests
{
    /// <summary>
    /// Build a 4x4 grid from 16 values in row-major order.
    /// </summary>
    /// <param name="values">Exactly 16 cell values, row-major.</param>
    /// <returns>A new 4x4 grid containing the supplied values.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown if <paramref name="values"/> is null or does not contain exactly 16 values.
    /// </exception>
    private static int[,] Grid(params int[] values)
    {
        if (values is null || values.Length != 16)
        {
            throw new ArgumentException("Expected exactly 16 values for a 4x4 grid.");
        }

        var grid = new int[4, 4];
        for (var i = 0; i < 16; i++)
        {
            grid[i / 4, i % 4] = values[i];
        }

        return grid;
    }

    /// <summary>
    /// Assert that two grids have the same dimensions and the same value in every cell.
    /// </summary>
    /// <param name="expected">The expected grid.</param>
    /// <param name="actual">The actual grid; must not be null.</param>
    private static void AssertGridEqual(int[,] expected, int[,] actual)
    {
        Assert.True(actual is not null, "actual grid is null");
        Assert.Equal(expected.GetLength(0), actual.GetLength(0));
        Assert.Equal(expected.GetLength(1), actual.GetLength(1));

        for (var row = 0; row < expected.GetLength(0); row++)
        {
            for (var col = 0; col < expected.GetLength(1); col++)
            {
                Assert.True(
                    expected[row, col] == actual[row, col],
                    $"Cell [{row},{col}] expected {expected[row, col]} but was {actual[row, col]}");
            }
        }
    }

    /// <summary>
    /// Assert that a nullable snapshot is present with the expected board and score.
    /// </summary>
    /// <param name="snapshot">The snapshot returned by <see cref="History.Undo"/>.</param>
    /// <param name="expectedBoard">The expected board cell values.</param>
    /// <param name="expectedScore">The expected score.</param>
    private static void AssertSnapshot(HistorySnapshot? snapshot, int[,] expectedBoard, int expectedScore)
    {
        Assert.True(snapshot.HasValue, "expected a non-null HistorySnapshot");
        AssertGridEqual(expectedBoard, snapshot.Value.Board);
        Assert.Equal(expectedScore, snapshot.Value.Score);
    }

    /// <summary>
    /// Assert that a nullable snapshot is absent (i.e. <see cref="History.Undo"/> returned null).
    /// </summary>
    /// <param name="snapshot">The snapshot returned by <see cref="History.Undo"/>.</param>
    private static void AssertNoSnapshot(HistorySnapshot? snapshot)
    {
        Assert.False(snapshot.HasValue, "expected Undo() to return null");
    }

    [Fact]
    public void Push_ThenUndo_ReturnsExactBoardAndScore()
    {
        // ARRANGE
        var board = Grid(2, 0, 0, 2,
                          0, 4, 0, 0,
                          0, 0, 8, 0,
                          0, 0, 0, 16);
        var expectedBoard = Grid(2, 0, 0, 2,
                                  0, 4, 0, 0,
                                  0, 0, 8, 0,
                                  0, 0, 0, 16);
        var history = new History();

        // ACT
        history.Push(board, 42);
        var snapshot = history.Undo();

        // ASSERT
        AssertSnapshot(snapshot, expectedBoard, 42);
        Assert.NotSame(board, snapshot.Value.Board);
        Assert.Equal(0, history.Count);
        AssertNoSnapshot(history.Undo());
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void Undo_AfterMultiplePushes_RestoresExactPriorBoardAndScoreInLifoOrder()
    {
        // ARRANGE
        var board0 = Grid(2, 2, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0);
        var board1 = Grid(4, 0, 0, 0,
                           2, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0);
        var board2 = Grid(4, 2, 0, 0,
                           0, 0, 0, 0,
                           4, 0, 0, 0,
                           0, 0, 0, 0);
        var board3 = Grid(8, 0, 0, 0,
                           2, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0);

        var expected0 = Grid(2, 2, 0, 0,
                              0, 0, 0, 0,
                              0, 0, 0, 0,
                              0, 0, 0, 0);
        var expected1 = Grid(4, 0, 0, 0,
                              2, 0, 0, 0,
                              0, 0, 0, 0,
                              0, 0, 0, 0);
        var expected2 = Grid(4, 2, 0, 0,
                              0, 0, 0, 0,
                              4, 0, 0, 0,
                              0, 0, 0, 0);
        var expected3 = Grid(8, 0, 0, 0,
                              2, 0, 0, 0,
                              0, 0, 0, 0,
                              0, 0, 0, 0);
        var history = new History();

        // ACT
        history.Push(board0, 0);
        history.Push(board1, 4);
        history.Push(board2, 12);
        history.Push(board3, 28);

        // ASSERT
        Assert.Equal(4, history.Count);

        // ACT + ASSERT (undo phase)
        var snapshot1 = history.Undo();
        AssertSnapshot(snapshot1, expected3, 28);
        Assert.Equal(3, history.Count);

        var snapshot2 = history.Undo();
        AssertSnapshot(snapshot2, expected2, 12);
        Assert.Equal(2, history.Count);

        var snapshot3 = history.Undo();
        AssertSnapshot(snapshot3, expected1, 4);
        Assert.Equal(1, history.Count);

        var snapshot4 = history.Undo();
        AssertSnapshot(snapshot4, expected0, 0);
        Assert.Equal(0, history.Count);

        AssertNoSnapshot(history.Undo());
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void SequentialUndos_WalkBackToInitialState_ThenReturnNull()
    {
        // ARRANGE
        var initialBoard = Grid(2, 2, 0, 0,
                                 0, 0, 0, 0,
                                 0, 0, 0, 0,
                                 0, 0, 0, 0);
        var afterMove1 = Grid(4, 0, 0, 0,
                               2, 0, 0, 0,
                               0, 0, 0, 0,
                               0, 0, 0, 0);
        var afterMove2 = Grid(4, 2, 0, 0,
                               0, 0, 0, 0,
                               0, 0, 2, 0,
                               0, 0, 0, 0);
        var history = new History();

        // ACT
        history.Push(initialBoard, 0);
        history.Push(afterMove1, 4);
        history.Push(afterMove2, 8);

        // ASSERT
        AssertSnapshot(history.Undo(), afterMove2, 8);
        Assert.Equal(2, history.Count);

        AssertSnapshot(history.Undo(), afterMove1, 4);
        Assert.Equal(1, history.Count);

        AssertSnapshot(history.Undo(), initialBoard, 0);
        Assert.Equal(0, history.Count);

        AssertNoSnapshot(history.Undo());
        Assert.Equal(0, history.Count);

        AssertNoSnapshot(history.Undo());
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void Undo_OnEmptyHistory_ReturnsNull_DoesNotThrow_AndLeavesStateUnchanged()
    {
        // ARRANGE
        var history = new History();
        Assert.Equal(0, history.Count);

        // ACT
        var exception = Record.Exception(() => history.Undo());
        var snapshot = history.Undo();

        // ASSERT
        Assert.True(exception is null);
        AssertNoSnapshot(snapshot);
        Assert.Equal(0, history.Count);
        AssertNoSnapshot(history.Undo());
        Assert.Equal(0, history.Count);

        // ACT + ASSERT (instance remains usable)
        history.Push(Grid(2, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0), 5);
        Assert.Equal(1, history.Count);

        var snapshot2 = history.Undo();
        AssertSnapshot(snapshot2, Grid(2, 0, 0, 0,
                                         0, 0, 0, 0,
                                         0, 0, 0, 0,
                                         0, 0, 0, 0), 5);
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void Push_DeepCopiesBoard_MutatingSourceAfterPushDoesNotAffectStoredSnapshot()
    {
        // ARRANGE
        var source = Grid(2, 4, 8, 16,
                           32, 64, 128, 256,
                           0, 0, 0, 0,
                           0, 0, 0, 0);
        var expected = Grid(2, 4, 8, 16,
                             32, 64, 128, 256,
                             0, 0, 0, 0,
                             0, 0, 0, 0);
        var history = new History();

        // ACT
        history.Push(source, 7);
        source[0, 0] = 2048;
        source[2, 3] = 512;
        source[3, 3] = 999;
        var snapshot = history.Undo();

        // ASSERT
        AssertSnapshot(snapshot, expected, 7);
        Assert.NotSame(source, snapshot.Value.Board);
        Assert.Equal(2048, source[0, 0]);
        Assert.Equal(999, source[3, 3]);
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void Undo_ReturnsIsolatedCopy_MutatingReturnedBoardDoesNotAffectStoredHistory()
    {
        // ARRANGE
        var boardA = Grid(2, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 2);
        var boardB = Grid(0, 4, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           4, 0, 0, 0);
        var expectedA = Grid(2, 0, 0, 0,
                              0, 0, 0, 0,
                              0, 0, 0, 0,
                              0, 0, 0, 2);
        var expectedB = Grid(0, 4, 0, 0,
                              0, 0, 0, 0,
                              0, 0, 0, 0,
                              4, 0, 0, 0);
        var history = new History();
        history.Push(boardA, 10);
        history.Push(boardB, 20);

        // ACT
        var first = history.Undo();

        // ASSERT
        AssertSnapshot(first, expectedB, 20);
        Assert.NotSame(boardB, first.Value.Board);

        // ACT (mutate the returned array)
        first.Value.Board[0, 1] = 4096;
        first.Value.Board[3, 0] = 4096;

        // ACT + ASSERT (second pop)
        var second = history.Undo();
        AssertSnapshot(second, expectedA, 10);
        Assert.NotSame(first.Value.Board, second.Value.Board);
        AssertGridEqual(expectedA, boardA);
        AssertGridEqual(expectedB, boardB);
        Assert.Equal(0, history.Count);
        AssertNoSnapshot(history.Undo());
    }

    [Fact]
    public void Undo_WhenSameGridInstancePushedTwice_ReturnsIndependentSnapshots()
    {
        // ARRANGE
        var shared = Grid(2, 2, 2, 2,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0);
        var expected = Grid(2, 2, 2, 2,
                             0, 0, 0, 0,
                             0, 0, 0, 0,
                             0, 0, 0, 0);
        var history = new History();
        history.Push(shared, 5);
        history.Push(shared, 5);

        // ACT
        var first = history.Undo();

        // ASSERT
        AssertSnapshot(first, expected, 5);
        Assert.NotSame(shared, first.Value.Board);

        // ACT (mutate the first returned array)
        first.Value.Board[0, 0] = 1024;
        first.Value.Board[3, 3] = 1024;

        // ACT + ASSERT (second pop)
        var second = history.Undo();
        AssertSnapshot(second, expected, 5);
        Assert.NotSame(first.Value.Board, second.Value.Board);
        Assert.NotSame(shared, second.Value.Board);
        AssertGridEqual(expected, shared);
        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void Push_OneThousandSnapshots_CountIs1000AndAllCanBeUndoneInOrder()
    {
        // ARRANGE
        const int snapshotCount = 1000;
        var history = new History();

        static int[,] BuildBoard(int index)
        {
            var grid = new int[4, 4];
            grid[0, 0] = index + 1;
            grid[1, 1] = (index + 1) * 2;
            grid[2, 2] = index % 5;
            grid[3, 3] = 2048 - index;
            return grid;
        }

        // ACT (push phase)
        for (var i = 0; i < snapshotCount; i++)
        {
            history.Push(BuildBoard(i), i * 10);
        }

        // ASSERT (push phase)
        Assert.Equal(snapshotCount, history.Count);

        // ACT + ASSERT (undo phase, strict LIFO order)
        for (var i = snapshotCount - 1; i >= 0; i--)
        {
            var snapshot = history.Undo();
            AssertSnapshot(snapshot, BuildBoard(i), i * 10);
            Assert.Equal(i, history.Count);
        }

        // ASSERT (final)
        Assert.Equal(0, history.Count);
        AssertNoSnapshot(history.Undo());
    }

    [Fact]
    public void Clear_EmptiesStack_CountIsZero_AndUndoReturnsNull()
    {
        // ARRANGE
        var history = new History();
        history.Push(Grid(2, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0), 2);
        history.Push(Grid(4, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0), 4);
        history.Push(Grid(8, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0), 8);
        Assert.Equal(3, history.Count);

        // ACT
        history.Clear();

        // ASSERT
        Assert.Equal(0, history.Count);
        AssertNoSnapshot(history.Undo());
        Assert.Equal(0, history.Count);

        // ACT + ASSERT (instance stays reusable after Clear)
        var expected = Grid(2, 4, 0, 0,
                             0, 0, 0, 0,
                             0, 0, 0, 0,
                             0, 0, 0, 0);
        history.Push(Grid(2, 4, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0,
                           0, 0, 0, 0), 28);
        Assert.Equal(1, history.Count);

        var snapshot = history.Undo();
        AssertSnapshot(snapshot, expected, 28);
        Assert.Equal(0, history.Count);
        AssertNoSnapshot(history.Undo());
    }

    [Fact]
    public void Count_ReflectsPushesAndUndos()
    {
        // ARRANGE
        var history = new History();
        var template = Grid(2, 2, 0, 0,
                             0, 0, 0, 0,
                             0, 0, 0, 0,
                             0, 0, 0, 0);

        // ACT + ASSERT (progression)
        Assert.Equal(0, history.Count);

        history.Push(template, 1);
        Assert.Equal(1, history.Count);

        history.Push(template, 2);
        Assert.Equal(2, history.Count);

        history.Push(template, 3);
        Assert.Equal(3, history.Count);

        history.Undo();
        Assert.Equal(2, history.Count);

        history.Undo();
        Assert.Equal(1, history.Count);

        history.Undo();
        Assert.Equal(0, history.Count);

        AssertNoSnapshot(history.Undo());
        Assert.Equal(0, history.Count);

        history.Clear();
        Assert.Equal(0, history.Count);
    }

    // ------------------------------------------------------------------
    // GameState-level undo and restart orchestration (Task 8)
    // ------------------------------------------------------------------

    [Fact]
    public void GameState_Undo_AfterLegalMoves_RestoresExactPriorBoardAndScore_AndDecrementsMoveCount()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        // StartNewGame:     row0 [2,2,0,0]
        // Move(Left):       slide -> row0 [4,0,0,0]; spawn cell index 3 of 15 -> (1,0), value 2
        // Move(Down):       slide -> (2,0)=4, (3,0)=2; spawn cell index 13 of 14 -> (3,3), value 2
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0, 13, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);
        var expectedInitial = Grid(2, 2, 0, 0,
                                    0, 0, 0, 0,
                                    0, 0, 0, 0,
                                    0, 0, 0, 0);
        var expectedAfterMove1 = Grid(4, 0, 0, 0,
                                       2, 0, 0, 0,
                                       0, 0, 0, 0,
                                       0, 0, 0, 0);
        var expectedAfterMove2 = Grid(0, 0, 0, 0,
                                       0, 0, 0, 0,
                                       4, 0, 0, 0,
                                       2, 0, 0, 2);

        // ACT + ASSERT (two legal moves)
        var move1 = state.Move(Direction.Left);
        Assert.True(move1);
        AssertGridEqual(expectedAfterMove1, state.Board.Grid);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(1, state.History.Count);

        var move2 = state.Move(Direction.Down);
        Assert.True(move2);
        AssertGridEqual(expectedAfterMove2, state.Board.Grid);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(2, state.MoveCount);
        Assert.Equal(2, state.History.Count);

        // ACT + ASSERT (undo 1)
        var undo1 = state.Undo();
        Assert.True(undo1);
        AssertGridEqual(expectedAfterMove1, state.Board.Grid);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(1, state.History.Count);
        Assert.Null(state.LastMoveResult);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.False(state.IsGameOver);
        Assert.True(state.Achievements.IsUnlocked("First Merge"));

        // ACT + ASSERT (undo 2)
        var undo2 = state.Undo();
        Assert.True(undo2);
        AssertGridEqual(expectedInitial, state.Board.Grid);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Null(state.LastMoveResult);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.False(state.IsGameOver);

        // ACT + ASSERT (undo 3 on empty history)
        var undo3 = state.Undo();
        Assert.False(undo3);
        AssertGridEqual(expectedInitial, state.Board.Grid);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Equal(8, rng.NextCalls.Count);
    }

    [Fact]
    public void GameState_Undo_OnEmptyHistory_ReturnsFalse_WithNoStateChangeAndNoRngDraw()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 0, 0, 0, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);
        var boardBefore = state.Board.Grid;
        var nextCallsBefore = rng.NextCalls.Count;
        Assert.Equal(4, nextCallsBefore);
        Assert.Equal(0, state.History.Count);
        Assert.Equal(0, state.MoveCount);

        // ACT
        bool result = false;
        var exception = Record.Exception(() => result = state.Undo());

        // ASSERT
        Assert.Null(exception);
        Assert.False(result);
        AssertGridEqual(boardBefore, state.Board.Grid);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.HighScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.Null(state.LastMoveResult);
        Assert.False(state.IsGameOver);
        Assert.Equal(nextCallsBefore, rng.NextCalls.Count);

        // ACT + ASSERT (after StartNewGame the history is empty again)
        state.StartNewGame();
        Assert.Equal(0, state.History.Count);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(8, rng.NextCalls.Count);
        var secondResult = state.Undo();
        Assert.False(secondResult);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Equal(8, rng.NextCalls.Count);
        AssertGridEqual(boardBefore, state.Board.Grid);
    }

    [Fact]
    public void GameState_StartNewGame_ResetsBoardScoreMoveCountHistoryAndAchievements_PreservesHighScore()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        // StartNewGame (4 draws), Move(Left) (2 draws), StartNewGame (4 draws)
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0, 0, 0, 0, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);

        // ACT (produce non-initial state)
        var moveResult = state.Move(Direction.Left);

        // ASSERT (preconditions before reset)
        Assert.True(moveResult);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal("4", File.ReadAllText(temp.Path));
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(1, state.History.Count);
        Assert.Equal(new[] { "First Merge" }, state.LastUnlockedAchievements.ToArray());
        Assert.True(state.Achievements.IsUnlocked("First Merge"));
        Assert.NotNull(state.LastMoveResult);

        // ACT
        state.StartNewGame();

        // ASSERT
        AssertGridEqual(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            state.Board.Grid);
        Assert.Equal(
            GameState.InitialTileCount,
            state.Board.Grid.Cast<int>().Count(value => value != 0));
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.Score.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(4, state.Score.HighScore);
        Assert.Equal("4", File.ReadAllText(temp.Path));
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.Null(state.LastMoveResult);
        Assert.False(state.IsGameOver);
        foreach (var definition in state.Achievements.Definitions)
        {
            Assert.False(state.Achievements.IsUnlocked(definition.Name));
        }
    }

    [Fact]
    public void GameState_Undo_WhenMoveCountIsZero_DoesNotGoNegative()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        var rng = new ScriptedRandomSource(0, 0, 0, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);
        state.History.Push(TestBoards.Empty(), 0);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(1, state.History.Count);
        Assert.Equal(4, rng.NextCalls.Count);

        // ACT
        var result = state.Undo();

        // ASSERT
        Assert.True(result);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        AssertGridEqual(TestBoards.Empty(), state.Board.Grid);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.HighScore);
        Assert.Null(state.LastMoveResult);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.False(state.IsGameOver);
        Assert.Equal(4, rng.NextCalls.Count);
    }
}