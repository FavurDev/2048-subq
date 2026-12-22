using Xunit;
using The2048.Core;
using The2048.Core.Tests.TestHelpers;

namespace The2048.Core.Tests;

/// <summary>
/// Sub-suite 6: unit tests for the <see cref="Achievements"/> catalogue and evaluator.
/// Every test owns its own instance and board; no shared mutable state exists.
/// </summary>
public class AchievementsTests
{
    /// <summary>
    /// Creates a fresh 4x4 board whose 16 cells are all zero.
    /// </summary>
    /// <returns>A new 4x4 zero-filled <see cref="int"/> grid.</returns>
    private static int[,] EmptyBoard()
    {
        return new int[4, 4];
    }

    /// <summary>
    /// Creates a fresh 4x4 board with the given tiles placed at the given coordinates.
    /// </summary>
    /// <param name="tiles">Tuples of (Row, Col, Value) to place on the board.</param>
    /// <returns>A new 4x4 <see cref="int"/> grid holding the placed tiles.</returns>
    private static int[,] BoardWith(params (int Row, int Col, int Value)[] tiles)
    {
        int[,] grid = EmptyBoard();
        foreach ((int row, int col, int value) in tiles)
        {
            grid[row, col] = value;
        }

        return grid;
    }

    /// <summary>
    /// Creates a fresh 4x4 board where all 16 cells hold the given value.
    /// </summary>
    /// <param name="value">The tile value written to every cell.</param>
    /// <returns>A new 4x4 <see cref="int"/> grid filled with <paramref name="value"/>.</returns>
    private static int[,] FullBoard(int value)
    {
        int[,] grid = EmptyBoard();
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                grid[row, col] = value;
            }
        }

        return grid;
    }

    /// <summary>
    /// Creates an independent 4x4 copy of the given board.
    /// </summary>
    /// <param name="source">The 4x4 board to copy.</param>
    /// <returns>A new 4x4 <see cref="int"/> grid with the same cell values.</returns>
    private static int[,] CloneBoard(int[,] source)
    {
        int[,] copy = EmptyBoard();
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                copy[row, col] = source[row, col];
            }
        }

        return copy;
    }

    /// <summary>
    /// Asserts that two 4x4 boards have identical dimensions and identical cell values.
    /// </summary>
    /// <param name="expected">The expected board.</param>
    /// <param name="actual">The actual board.</param>
    private static void AssertBoardEqual(int[,] expected, int[,] actual)
    {
        Assert.Equal(4, expected.GetLength(0));
        Assert.Equal(4, expected.GetLength(1));
        Assert.Equal(4, actual.GetLength(0));
        Assert.Equal(4, actual.GetLength(1));

        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                Assert.True(
                    expected[row, col] == actual[row, col],
                    $"Cell mismatch at row {row}, col {col}: expected {expected[row, col]}, actual {actual[row, col]}.");
            }
        }
    }

    // ---------------------------------------------------------------------
    // Catalogue definition tests (Tests 1-5)
    // ---------------------------------------------------------------------

    [Fact]
    public void Definitions_HasAtLeastTenEntries()
    {
        // Arrange
        Achievements sut = new Achievements();

        // Act
        int count = sut.Definitions.Count;

        // Assert
        Assert.NotNull(sut.Definitions);
        Assert.True(count >= 10);
    }

    [Fact]
    public void Definitions_NamesAreUniqueAndNonEmpty()
    {
        // Arrange
        Achievements sut = new Achievements();
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);

        // Act
        foreach (AchievementDefinition definition in sut.Definitions)
        {
            names.Add(definition.Name);
        }

        // Assert
        foreach (AchievementDefinition definition in sut.Definitions)
        {
            Assert.False(string.IsNullOrWhiteSpace(definition.Name));
        }

        Assert.Equal(sut.Definitions.Count, names.Count);
    }

    [Fact]
    public void Definitions_DescriptionsAreNonEmpty()
    {
        // Arrange
        Achievements sut = new Achievements();

        // Act
        IReadOnlyList<AchievementDefinition> definitions = sut.Definitions;

        // Assert
        foreach (AchievementDefinition definition in definitions)
        {
            Assert.False(string.IsNullOrWhiteSpace(definition.Description));
        }
    }

    [Fact]
    public void Definitions_ConditionsAreNonNull()
    {
        // Arrange
        Achievements sut = new Achievements();

        // Act
        IReadOnlyList<AchievementDefinition> definitions = sut.Definitions;

        // Assert
        foreach (AchievementDefinition definition in definitions)
        {
            Assert.NotNull(definition.Condition);
        }
    }

    [Fact]
    public void Definitions_ContainsTheTwelveBaselineNamesInOrder()
    {
        // Arrange
        Achievements sut = new Achievements();
        string[] expected =
        {
            "First Merge",
            "Octet",
            "Sweet Sixteen",
            "Thirty-Two",
            "Sixty-Four",
            "Triple Digits",
            "Four Figures",
            "High Roller",
            "Marathon",
            "Packed House",
            "Cornerstone",
            "Twin Peaks",
        };

        // Act
        IEnumerable<string> actualNames = sut.Definitions.Select(d => d.Name);

        // Assert
        Assert.Equal(12, sut.Definitions.Count);
        Assert.Equal(expected, actualNames);
    }

    // ---------------------------------------------------------------------
    // Fresh-state and per-achievement tests (Tests 6-19)
    // ---------------------------------------------------------------------

    [Fact]
    public void Evaluate_FreshInstanceWithZeroBoardScoreZeroMoveCount_ReturnsEmptyList()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] board = EmptyBoard();

        // Act
        IReadOnlyList<string> result = sut.Evaluate(board, 0, 0);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
        foreach (AchievementDefinition definition in sut.Definitions)
        {
            Assert.False(sut.IsUnlocked(definition.Name));
        }
    }

    [Fact]
    public void Evaluate_FirstMerge_UnlocksWhenBoardHasTile4_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] tile2Board = BoardWith((0, 0, 2));
        int[,] tile4Board = BoardWith((0, 0, 4));

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(tile2Board, 0, 0);

        // Assert 1
        Assert.Empty(negative);
        Assert.DoesNotContain("First Merge", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(tile4Board, 0, 0);

        // Assert 2
        Assert.Contains("First Merge", first);
        Assert.Equal(1, first.Count(n => n == "First Merge"));
        Assert.Equal(1, first.Count);
        Assert.Equal("First Merge", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(tile4Board, 0, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("First Merge", second);
    }

    [Fact]
    public void Evaluate_Octet_UnlocksWhenBoardHasTile8_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] tile4Board = BoardWith((0, 0, 4));
        int[,] tile8Board = BoardWith((0, 0, 8));

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(tile4Board, 0, 0);

        // Assert 1
        Assert.DoesNotContain("Octet", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(tile8Board, 0, 0);

        // Assert 2
        Assert.Contains("Octet", first);
        Assert.Equal(1, first.Count(n => n == "Octet"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Octet", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(tile8Board, 0, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Octet", second);
    }

    [Fact]
    public void Evaluate_SweetSixteen_UnlocksWhenBoardHasTile16_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] tile8Board = BoardWith((0, 0, 8));
        int[,] tile16Board = BoardWith((0, 0, 16));

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(tile8Board, 0, 0);

        // Assert 1
        Assert.DoesNotContain("Sweet Sixteen", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(tile16Board, 0, 0);

        // Assert 2
        Assert.Contains("Sweet Sixteen", first);
        Assert.Equal(1, first.Count(n => n == "Sweet Sixteen"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Sweet Sixteen", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(tile16Board, 0, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Sweet Sixteen", second);
    }

    [Fact]
    public void Evaluate_ThirtyTwo_UnlocksWhenBoardHasTile32_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] tile16Board = BoardWith((0, 0, 16));
        int[,] tile32Board = BoardWith((0, 0, 32));

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(tile16Board, 0, 0);

        // Assert 1
        Assert.DoesNotContain("Thirty-Two", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(tile32Board, 0, 0);

        // Assert 2
        Assert.Contains("Thirty-Two", first);
        Assert.Equal(1, first.Count(n => n == "Thirty-Two"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Thirty-Two", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(tile32Board, 0, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Thirty-Two", second);
    }

    [Fact]
    public void Evaluate_SixtyFour_UnlocksWhenBoardHasTile64_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] tile32Board = BoardWith((0, 0, 32));
        int[,] tile64Board = BoardWith((1, 1, 64));

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(tile32Board, 0, 0);

        // Assert 1
        Assert.DoesNotContain("Sixty-Four", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(tile64Board, 0, 0);

        // Assert 2
        Assert.Contains("Sixty-Four", first);
        Assert.Equal(1, first.Count(n => n == "Sixty-Four"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Sixty-Four", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(tile64Board, 0, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Sixty-Four", second);
    }

    [Fact]
    public void Evaluate_TripleDigits_UnlocksWhenScoreIs100_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] zeroBoard = EmptyBoard();

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(zeroBoard, 99, 0);

        // Assert 1
        Assert.Empty(negative);
        Assert.DoesNotContain("Triple Digits", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(zeroBoard, 100, 0);

        // Assert 2
        Assert.Contains("Triple Digits", first);
        Assert.Equal(1, first.Count(n => n == "Triple Digits"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Triple Digits", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(zeroBoard, 100, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Triple Digits", second);
    }

    [Fact]
    public void Evaluate_FourFigures_UnlocksWhenScoreIs1000_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] zeroBoard = EmptyBoard();

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(zeroBoard, 999, 0);

        // Assert 1
        Assert.DoesNotContain("Four Figures", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(zeroBoard, 1000, 0);

        // Assert 2
        Assert.Contains("Four Figures", first);
        Assert.Equal(1, first.Count(n => n == "Four Figures"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Four Figures", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(zeroBoard, 1000, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Four Figures", second);
    }

    [Fact]
    public void Evaluate_HighRoller_UnlocksWhenScoreIs5000_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] zeroBoard = EmptyBoard();

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(zeroBoard, 4999, 0);

        // Assert 1
        Assert.DoesNotContain("High Roller", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(zeroBoard, 5000, 0);

        // Assert 2
        Assert.Contains("High Roller", first);
        Assert.Equal(1, first.Count(n => n == "High Roller"));
        Assert.Equal(1, first.Count);
        Assert.Equal("High Roller", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(zeroBoard, 5000, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("High Roller", second);
    }

    [Fact]
    public void Evaluate_Marathon_UnlocksWhenMoveCountIs100_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] zeroBoard = EmptyBoard();

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(zeroBoard, 0, 99);

        // Assert 1
        Assert.Empty(negative);
        Assert.DoesNotContain("Marathon", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(zeroBoard, 0, 100);

        // Assert 2
        Assert.Contains("Marathon", first);
        Assert.Equal(1, first.Count(n => n == "Marathon"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Marathon", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(zeroBoard, 0, 100);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Marathon", second);
    }

    [Fact]
    public void Evaluate_PackedHouse_UnlocksWhenBoardIsFull_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] almostFullBoard = FullBoard(2);
        almostFullBoard[3, 3] = 0;
        int[,] fullBoard = FullBoard(2);

        // Act 1 (negative boundary)
        IReadOnlyList<string> negative = sut.Evaluate(almostFullBoard, 0, 0);

        // Assert 1
        Assert.Empty(negative);
        Assert.DoesNotContain("Packed House", negative);

        // Act 2
        IReadOnlyList<string> first = sut.Evaluate(fullBoard, 0, 0);

        // Assert 2
        Assert.Contains("Packed House", first);
        Assert.Equal(1, first.Count(n => n == "Packed House"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Packed House", first[0]);

        // Act 3 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(fullBoard, 0, 0);

        // Assert 3
        Assert.Empty(second);
        Assert.DoesNotContain("Packed House", second);
    }

    [Fact]
    public void Evaluate_Cornerstone_UnlocksWhenCornerHasTile64_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] corner32Board = BoardWith((0, 0, 32));
        int[,] center64Board = BoardWith((1, 1, 64));
        int[,] corner64Board = BoardWith((0, 0, 64));

        // Act 1 (negative boundary - corner tile below 64)
        IReadOnlyList<string> negative1 = sut.Evaluate(corner32Board, 0, 0);

        // Assert 1
        Assert.DoesNotContain("Cornerstone", negative1);

        // Act 2 (negative boundary - 64 in the centre, not a corner)
        IReadOnlyList<string> negative2 = sut.Evaluate(center64Board, 0, 0);

        // Assert 2
        Assert.DoesNotContain("Cornerstone", negative2);

        // Act 3
        IReadOnlyList<string> first = sut.Evaluate(corner64Board, 0, 0);

        // Assert 3
        Assert.Contains("Cornerstone", first);
        Assert.Equal(1, first.Count(n => n == "Cornerstone"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Cornerstone", first[0]);

        // Act 4 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(corner64Board, 0, 0);

        // Assert 4
        Assert.Empty(second);
        Assert.DoesNotContain("Cornerstone", second);
    }

    [Fact]
    public void Evaluate_TwinPeaks_UnlocksWhenTwoTilesAreAtLeast32_ExactlyOnce()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] single32Board = BoardWith((0, 0, 32));
        int[,] single64Board = BoardWith((0, 0, 64));
        int[,] two32Board = BoardWith((0, 0, 32), (0, 1, 32));

        // Act 1 (negative boundary - single 32)
        IReadOnlyList<string> negative1 = sut.Evaluate(single32Board, 0, 0);

        // Assert 1
        Assert.DoesNotContain("Twin Peaks", negative1);

        // Act 2 (negative boundary - single 64 is still one tile)
        IReadOnlyList<string> negative2 = sut.Evaluate(single64Board, 0, 0);

        // Assert 2
        Assert.DoesNotContain("Twin Peaks", negative2);

        // Act 3
        IReadOnlyList<string> first = sut.Evaluate(two32Board, 0, 0);

        // Assert 3
        Assert.Contains("Twin Peaks", first);
        Assert.Equal(1, first.Count(n => n == "Twin Peaks"));
        Assert.Equal(1, first.Count);
        Assert.Equal("Twin Peaks", first[0]);

        // Act 4 (repeat)
        IReadOnlyList<string> second = sut.Evaluate(two32Board, 0, 0);

        // Assert 4
        Assert.Empty(second);
        Assert.DoesNotContain("Twin Peaks", second);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0, 3)]
    [InlineData(3, 0)]
    [InlineData(3, 3)]
    public void Evaluate_Cornerstone_TriggersForAllFourCorners(int row, int col)
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] board = BoardWith((row, col, 64));

        // Act
        IReadOnlyList<string> first = sut.Evaluate(board, 0, 0);

        // Assert
        Assert.Contains("Cornerstone", first);
        Assert.Equal(1, first.Count(n => n == "Cornerstone"));
        IReadOnlyList<string> second = sut.Evaluate(board, 0, 0);
        Assert.Empty(second);
    }

    // ---------------------------------------------------------------------
    // Report-once, IsUnlocked, Reset, purity and guard tests (Tests 20-25)
    // ---------------------------------------------------------------------

    [Fact]
    public void Evaluate_AlreadyUnlockedAchievement_IsNeverReturnedAgain()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] board4 = BoardWith((0, 0, 4));
        int[,] board8 = BoardWith((0, 0, 8));

        // Act 1
        IReadOnlyList<string> first = sut.Evaluate(board4, 0, 0);

        // Assert 1
        Assert.Equal(new[] { "First Merge" }, first);
        Assert.True(sut.IsUnlocked("First Merge"));

        // Act 2 (same state again)
        IReadOnlyList<string> second = sut.Evaluate(board4, 0, 0);

        // Assert 2
        Assert.Empty(second);
        Assert.DoesNotContain("First Merge", second);

        // Act 3 (higher board unlocks Octet only)
        IReadOnlyList<string> third = sut.Evaluate(board8, 0, 0);

        // Assert 3
        Assert.Equal(new[] { "Octet" }, third);
        Assert.DoesNotContain("First Merge", third);

        // Act 4 (repeat again)
        IReadOnlyList<string> fourth = sut.Evaluate(board8, 0, 0);

        // Assert 4
        Assert.Empty(fourth);

        // Act 5 (going back to the lower board)
        IReadOnlyList<string> fifth = sut.Evaluate(board4, 0, 0);

        // Assert 5
        Assert.Empty(fifth);
        Assert.DoesNotContain("First Merge", fifth);
    }

    [Fact]
    public void IsUnlocked_ReturnsTrueAfterUnlock_AndFalseForLockedOrUnknownName()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] board4 = BoardWith((0, 0, 4));

        // Assert (before any unlock)
        Assert.False(sut.IsUnlocked("First Merge"));
        Assert.False(sut.IsUnlocked("Octet"));
        Assert.False(sut.IsUnlocked("unknown"));
        Assert.False(sut.IsUnlocked(""));
        Assert.False(sut.IsUnlocked("first merge"));

        // Act
        sut.Evaluate(board4, 0, 0);

        // Assert (after unlock)
        Assert.True(sut.IsUnlocked("First Merge"));
        Assert.False(sut.IsUnlocked("Octet"));
        Assert.False(sut.IsUnlocked("unknown"));
    }

    [Fact]
    public void Reset_RearmsPreviouslyUnlockedAchievements()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] board8 = BoardWith((0, 0, 8));

        // Act 1
        IReadOnlyList<string> first = sut.Evaluate(board8, 0, 0);

        // Assert 1
        Assert.Equal(new[] { "First Merge", "Octet" }, first);
        Assert.True(sut.IsUnlocked("First Merge"));
        Assert.True(sut.IsUnlocked("Octet"));

        // Act 2
        sut.Reset();

        // Assert 2
        Assert.False(sut.IsUnlocked("First Merge"));
        Assert.False(sut.IsUnlocked("Octet"));

        // Act 3
        IReadOnlyList<string> second = sut.Evaluate(board8, 0, 0);

        // Assert 3
        Assert.Equal(new[] { "First Merge", "Octet" }, second);
        Assert.True(sut.IsUnlocked("First Merge"));
        Assert.True(sut.IsUnlocked("Octet"));

        // Act 4 (still report-once after re-arm)
        IReadOnlyList<string> third = sut.Evaluate(board8, 0, 0);

        // Assert 4
        Assert.Empty(third);
    }

    [Fact]
    public void Evaluate_DoesNotMutateBoard()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] board = BoardWith(
            (0, 0, 2),
            (0, 1, 4),
            (1, 2, 8),
            (2, 3, 16),
            (3, 0, 32),
            (3, 3, 64));
        int[,] snapshot = CloneBoard(board);

        // Act
        IReadOnlyList<string> result = sut.Evaluate(board, 100, 100);

        // Assert
        Assert.Contains("Cornerstone", result);
        AssertBoardEqual(snapshot, board);
        Assert.Equal(4, board.GetLength(0));
        Assert.Equal(4, board.GetLength(1));
    }

    [Fact]
    public void Evaluate_NullBoard_ThrowsArgumentNullException()
    {
        // Arrange
        Achievements sut = new Achievements();

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => sut.Evaluate(null!, 0, 0));

        // Assert
        Assert.Equal("board", exception.ParamName);
        foreach (AchievementDefinition definition in sut.Definitions)
        {
            Assert.False(sut.IsUnlocked(definition.Name));
        }
    }

    [Fact]
    public void Evaluate_ReturnsNewlyUnlockedNamesInDefinitionOrder()
    {
        // Arrange
        Achievements sut = new Achievements();
        int[,] board = BoardWith((0, 0, 64), (0, 1, 32));
        string[] expected =
        {
            "First Merge",
            "Octet",
            "Sweet Sixteen",
            "Thirty-Two",
            "Sixty-Four",
            "Triple Digits",
            "Four Figures",
            "Marathon",
            "Cornerstone",
            "Twin Peaks",
        };

        // Act
        IReadOnlyList<string> result = sut.Evaluate(board, 1000, 100);

        // Assert
        Assert.Equal(expected, result);
        Assert.DoesNotContain("High Roller", result);
        Assert.DoesNotContain("Packed House", result);
        Assert.Equal(1, result.Count(n => n == "Cornerstone"));
        Assert.Equal(1, result.Count(n => n == "Twin Peaks"));
    }

    // ------------------------------------------------------------------
    // GameState-level achievement orchestration (Task 8)
    // ------------------------------------------------------------------

    [Fact]
    public void GameState_Move_LegalMove_EvaluatesAchievements_AndPopulatesLastUnlockedAchievements()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0, 13, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.False(state.Achievements.IsUnlocked("First Merge"));

        // Act (move 1)
        // [2,2,0,0] -> [4,0,0,0]; spawn (1,0)=2; score 4; tile 4 unlocks "First Merge"
        var move1 = state.Move(Direction.Left);

        // Assert (move 1)
        Assert.True(move1);
        Assert.Equal(new[] { "First Merge" }, state.LastUnlockedAchievements.ToArray());
        Assert.True(state.Achievements.IsUnlocked("First Merge"));
        Assert.NotNull(state.LastMoveResult);
        Assert.Equal(4, state.LastMoveResult!.ScoreDelta);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(4, state.Board[0, 0]);

        // Act (move 2)
        // (0,0)=4,(1,0)=2 -> (2,0)=4,(3,0)=2; spawn (3,3)=2; no new achievement
        var move2 = state.Move(Direction.Down);

        // Assert (move 2)
        Assert.True(move2);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.True(state.Achievements.IsUnlocked("First Merge"));
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(2, state.MoveCount);
    }

    [Fact]
    public void GameState_Move_IllegalMove_DoesNotEvaluateAchievements_AndLeavesLastUnlockedAchievementsEmpty()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        // board row0 [2,2,0,0]; no move has been made yet
        var rng = new ScriptedRandomSource(0, 0, 0, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);

        // Act
        var result = state.Move(Direction.Up);

        // Assert
        Assert.False(result);
        Assert.Empty(state.LastUnlockedAchievements);
        foreach (AchievementDefinition definition in state.Achievements.Definitions)
        {
            Assert.False(state.Achievements.IsUnlocked(definition.Name));
        }

        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(4, rng.NextCalls.Count);
    }

    [Fact]
    public void GameState_StartNewGame_ResetsAchievements_AndAllowsUnlockAgain()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        // StartNewGame (4), Move(Left) (2), StartNewGame (4), Move(Left) (2)
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0, 0, 0, 0, 0, 3, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);

        // Act (first game)
        var move1 = state.Move(Direction.Left);

        // Assert (first game)
        Assert.True(move1);
        Assert.Equal(new[] { "First Merge" }, state.LastUnlockedAchievements.ToArray());
        Assert.True(state.Achievements.IsUnlocked("First Merge"));

        // Act (restart)
        state.StartNewGame();

        // Assert (after restart)
        Assert.Empty(state.LastUnlockedAchievements);
        foreach (AchievementDefinition definition in state.Achievements.Definitions)
        {
            Assert.False(state.Achievements.IsUnlocked(definition.Name));
        }

        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.CurrentScore);

        // Act (second game)
        var move2 = state.Move(Direction.Left);

        // Assert (second game)
        Assert.True(move2);
        Assert.Equal(new[] { "First Merge" }, state.LastUnlockedAchievements.ToArray());
        Assert.True(state.Achievements.IsUnlocked("First Merge"));
        Assert.Equal(1, state.MoveCount);
    }
}