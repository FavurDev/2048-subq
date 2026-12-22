using System.Reflection;
using The2048.Core;
using The2048.Core.Tests.TestHelpers;
using Xunit;

namespace The2048.Core.Tests;

/// <summary>
/// Sub-suite 1 — slide and merge correctness for <see cref="Board"/>: the SOW hand-worked rows,
/// the authoritative asymmetric four-direction fixture, the documented SOW erratum,
/// deep-copy/purity semantics, merge-event reporting, constructor validation, state queries and
/// <see cref="Board.PossibleMerges"/>.
/// </summary>
public class BoardSlideTests
{
    private static Board BoardFrom(int[,] grid)
    {
        return new Board(grid);
    }

    private static void AssertMerge(MergeEvent merge, int row, int col, int value)
    {
        Assert.Equal(row, merge.Row);
        Assert.Equal(col, merge.Col);
        Assert.Equal(value, merge.Value);
    }

    private static void AssertMerges(MoveResult result, params MergeEvent[] expected)
    {
        Assert.Equal(expected.Length, result.Merges.Count);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], result.Merges[i]);
        }
    }

    // ------------------------------------------------------------------
    // Group A — SOW hand-worked rows (AC-1, AC-2, AC-3, AC-4, AC-6, AC-7)
    // ------------------------------------------------------------------

    [Fact]
    public void Slide_SowRow2222_Left_Produces4400_Delta8_WithTwoMergeEventsOf4()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_2222());

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(8, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        Assert.Equal(2, result.Merges.Count);
        AssertMerge(result.Merges[0], 0, 0, 4);
        AssertMerge(result.Merges[1], 0, 1, 4);
        Assert.All(result.Merges, m => Assert.Equal(4, m.Value));
        Assert.Null(result.SpawnedTileInfo);
        Assert.False(result.SpawnedTile);
        GridAssert.AreEqual(TestBoards.SowRow_2222(), board.Grid);
    }

    [Fact]
    public void Slide_SowRow4220_Left_Produces4400_Delta4()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_4220());

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(4, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(result, new MergeEvent(0, 1, 4));
        Assert.False(result.SpawnedTile);
        GridAssert.AreEqual(TestBoards.SowRow_4220(), board.Grid);
    }

    [Fact]
    public void Slide_SowRow2240_Left_Produces4400_Delta4()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_2240());

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(4, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(result, new MergeEvent(0, 0, 4));
        GridAssert.AreEqual(TestBoards.SowRow_2240(), board.Grid);
    }

    [Fact]
    public void Slide_SowRow2022_Left_Produces4200_Delta4()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_2022());

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(4, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(result, new MergeEvent(0, 0, 4));
        GridAssert.AreEqual(TestBoards.SowRow_2022(), board.Grid);
    }

    [Fact]
    public void Slide_SowRow2240_Right_Produces0044_Delta4()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_2240());

        // Act
        MoveResult result = board.Slide(Direction.Right);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([0, 0, 4, 4], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(4, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(result, new MergeEvent(0, 2, 4));
        GridAssert.AreEqual(TestBoards.SowRow_2240(), board.Grid);
    }

    // DR-007: SOW Testing Requirements sub-suite 1 lists [2,4,2,0] right -> [0,0,4,4].
    // That is not derivable from the normative slide rules: [2,4,2,0] has no equal adjacent pair,
    // so sliding right compresses it to [0,2,4,2] with ScoreDelta 0. The likely intended example
    // [2,2,4,0] right -> [0,0,4,4] delta 4 is covered by
    // Slide_SowRow2240_Right_Produces0044_Delta4.
    [Fact]
    public void Slide_SowRow2420_Right_Produces0242_Delta0_DocumentedSowErratum()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_2420());

        // Act
        MoveResult result = board.Slide(Direction.Right);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([0, 2, 4, 2], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(0, result.ScoreDelta);
        Assert.Empty(result.Merges);
        Assert.True(result.BoardChanged);
        Assert.False(result.SpawnedTile);
        GridAssert.AreEqual(TestBoards.SowRow_2420(), board.Grid);
    }

    // ------------------------------------------------------------------
    // Group B — asymmetric fixture in all four directions (AC-5)
    // ------------------------------------------------------------------

    [Fact]
    public void Slide_AsymmetricFixture_Left_ProducesExpectedGrid_Delta16()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.AsymmetricFixture());

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 4, 0, 0], [8, 0, 0, 0], [4, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(16, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(
            result,
            new MergeEvent(0, 0, 4),
            new MergeEvent(1, 0, 8),
            new MergeEvent(2, 0, 4));
        GridAssert.AreEqual(TestBoards.AsymmetricFixture(), board.Grid);
    }

    [Fact]
    public void Slide_AsymmetricFixture_Right_ProducesExpectedGrid_Delta16()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.AsymmetricFixture());

        // Act
        MoveResult result = board.Slide(Direction.Right);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([0, 0, 4, 4], [0, 0, 0, 8], [0, 0, 0, 4], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(16, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(
            result,
            new MergeEvent(0, 2, 4),
            new MergeEvent(1, 3, 8),
            new MergeEvent(2, 3, 4));
        GridAssert.AreEqual(TestBoards.AsymmetricFixture(), board.Grid);
    }

    [Fact]
    public void Slide_AsymmetricFixture_Up_ProducesExpectedGrid_Delta4()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.AsymmetricFixture());

        // Act
        MoveResult result = board.Slide(Direction.Up);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 2, 4, 4], [0, 4, 2, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(4, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(result, new MergeEvent(0, 0, 4));
        GridAssert.AreEqual(TestBoards.AsymmetricFixture(), board.Grid);
    }

    [Fact]
    public void Slide_AsymmetricFixture_Down_ProducesExpectedGrid_Delta4()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.AsymmetricFixture());

        // Act
        MoveResult result = board.Slide(Direction.Down);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([0, 0, 0, 0], [0, 0, 0, 0], [0, 2, 4, 0], [4, 4, 2, 4]),
            result.NewGrid);
        Assert.Equal(4, result.ScoreDelta);
        Assert.True(result.BoardChanged);
        AssertMerges(result, new MergeEvent(3, 0, 4));
        GridAssert.AreEqual(TestBoards.AsymmetricFixture(), board.Grid);
    }

    // ------------------------------------------------------------------
    // Group C — no-op slides (AC-8)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(Direction.Left)]
    [InlineData(Direction.Right)]
    [InlineData(Direction.Up)]
    [InlineData(Direction.Down)]
    public void Slide_ImmovableFullBoard_ReturnsIdenticalGrid_Delta0_EmptyMerges(Direction direction)
    {
        // Arrange
        Board board = BoardFrom(TestBoards.FullCheckerboard());

        // Act
        MoveResult result = board.Slide(direction);

        // Assert
        GridAssert.AreEqual(TestBoards.FullCheckerboard(), result.NewGrid);
        Assert.Equal(0, result.ScoreDelta);
        Assert.Empty(result.Merges);
        Assert.False(result.BoardChanged);
        Assert.False(result.SpawnedTile);
        GridAssert.AreEqual(TestBoards.FullCheckerboard(), board.Grid);
    }

    [Theory]
    [InlineData(Direction.Left)]
    [InlineData(Direction.Right)]
    [InlineData(Direction.Up)]
    [InlineData(Direction.Down)]
    public void Slide_EmptyBoard_ReturnsIdenticalGrid_Delta0_EmptyMerges(Direction direction)
    {
        // Arrange
        Board board = new Board();

        // Act
        MoveResult result = board.Slide(direction);

        // Assert
        GridAssert.AreEqual(TestBoards.Empty(), result.NewGrid);
        Assert.Equal(0, result.ScoreDelta);
        Assert.Empty(result.Merges);
        Assert.False(result.BoardChanged);
    }

    [Fact]
    public void Slide_CompactedRowAtEdge_Left_IsNoOp()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([2, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(0, result.ScoreDelta);
        Assert.Empty(result.Merges);
        Assert.False(result.BoardChanged);
    }

    // ------------------------------------------------------------------
    // Group D — purity and deep copies (AC-9, AC-14)
    // ------------------------------------------------------------------

    [Fact]
    public void Slide_DoesNotMutateSourceBoard()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 0, 2, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));
        int[,] before = board.Grid;

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        GridAssert.AreEqual(before, board.Grid);
        Assert.Equal(2, board[0, 0]);
        Assert.Equal(2, board[0, 2]);
        Assert.NotSame(before, board.Grid);
    }

    [Fact]
    public void Slide_NewGrid_IsDeepCopyIndependentOfBoard()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        MoveResult first = board.Slide(Direction.Left);
        first.NewGrid[0, 0] = 999;
        first.NewGrid[0, 1] = 999;
        first.NewGrid[3, 3] = 12345;
        MoveResult second = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            board.Grid);
        GridAssert.AreEqual(
            TestBoards.Grid([4, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            second.NewGrid);
        Assert.Equal(2, board[0, 0]);
    }

    [Fact]
    public void Constructor_DeepCopiesInitialGrid()
    {
        // Arrange
        int[,] grid = TestBoards.Grid([2, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]);
        Board board = BoardFrom(grid);

        // Act
        grid[0, 0] = 64;
        grid[3, 3] = 32;

        // Assert
        Assert.Equal(2, board[0, 0]);
        Assert.Equal(0, board[3, 3]);
        GridAssert.AreEqual(
            TestBoards.Grid([2, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            board.Grid);
    }

    [Fact]
    public void Grid_ReturnsDeepCopy_OnEachAccess()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_2240());

        // Act
        int[,] first = board.Grid;
        first[0, 0] = 99;
        int[,] second = board.Grid;

        // Assert
        Assert.Equal(2, board[0, 0]);
        Assert.Equal(2, second[0, 0]);
        Assert.NotSame(first, second);
        GridAssert.AreEqual(TestBoards.SowRow_2240(), board.Grid);
    }

    [Fact]
    public void Snapshot_ReturnsDeepCopy()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.SowRow_4220());

        // Act
        int[,] snapshot = board.Snapshot();
        snapshot[0, 1] = 99;

        // Assert
        Assert.Equal(2, board[0, 1]);
        GridAssert.AreEqual(TestBoards.SowRow_4220(), board.Grid);
        GridAssert.AreEqual(board.Grid, board.Snapshot());
        Assert.NotSame(board.Snapshot(), board.Snapshot());
    }

    [Fact]
    public void Clone_ReturnsIndependentBoard()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.AsymmetricFixture());
        Board clone = board.Clone();
        Assert.NotSame(board, clone);
        GridAssert.AreEqual(TestBoards.AsymmetricFixture(), clone.Grid);

        // Act (a)
        int[,] cloneGrid = clone.Grid;
        cloneGrid[0, 0] = 999;

        // Assert (a)
        Assert.Equal(2, clone[0, 0]);
        Assert.Equal(2, board[0, 0]);
        GridAssert.AreEqual(TestBoards.AsymmetricFixture(), board.Grid);

        // Act (b)
        clone.Clear();

        // Assert (b)
        Assert.True(clone.IsEmpty());
        GridAssert.AreEqual(TestBoards.AsymmetricFixture(), board.Grid);
    }

    // ------------------------------------------------------------------
    // Group E — merge reporting, blocking and maximal sliding (AC-10)
    // ------------------------------------------------------------------

    [Fact]
    public void Slide_BlockingDifferentValues_DoNotMerge()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([4, 2, 2, 4], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 4, 4, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(4, result.ScoreDelta);
        AssertMerges(result, new MergeEvent(0, 1, 4));
    }

    [Fact]
    public void Slide_MergedTile_DoesNotMergeAgainInSameMove()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([4, 4, 8, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([8, 8, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(8, result.ScoreDelta);
        AssertMerges(result, new MergeEvent(0, 0, 8));
    }

    [Theory]
    [InlineData(Direction.Left, 2, 3, 2, 0)]
    [InlineData(Direction.Right, 2, 0, 2, 3)]
    [InlineData(Direction.Up, 3, 2, 0, 2)]
    [InlineData(Direction.Down, 0, 2, 3, 2)]
    public void Slide_EdgeTiles_SlideMaximally(
        Direction direction,
        int fromRow,
        int fromCol,
        int toRow,
        int toCol)
    {
        // Arrange
        Board board = BoardFrom(TestBoards.WithCell(fromRow, fromCol, 2));

        // Act
        MoveResult result = board.Slide(direction);

        // Assert
        GridAssert.AreEqual(TestBoards.WithCell(toRow, toCol, 2), result.NewGrid);
        Assert.Equal(0, result.ScoreDelta);
        Assert.Empty(result.Merges);
        Assert.True(result.BoardChanged);
    }

    [Fact]
    public void Slide_MultipleMerges_ReportsEveryMergeInOrder()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 2, 4, 4], [8, 8, 8, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        MoveResult result = board.Slide(Direction.Left);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 8, 0, 0], [16, 8, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(28, result.ScoreDelta);
        AssertMerges(
            result,
            new MergeEvent(0, 0, 4),
            new MergeEvent(0, 1, 8),
            new MergeEvent(1, 0, 16));
        Assert.True(result.BoardChanged);
    }

    [Fact]
    public void Slide_VerticalMerges_Up_ReportsTargetCoordinates()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 0, 0, 0], [2, 0, 0, 0], [4, 0, 0, 0], [4, 0, 0, 0]));

        // Act
        MoveResult result = board.Slide(Direction.Up);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([4, 0, 0, 0], [8, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(12, result.ScoreDelta);
        AssertMerges(result, new MergeEvent(0, 0, 4), new MergeEvent(1, 0, 8));
    }

    [Fact]
    public void Slide_VerticalMerges_Down_ReportsTargetCoordinates()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 0, 0, 0], [2, 0, 0, 0], [4, 0, 0, 0], [4, 0, 0, 0]));

        // Act
        MoveResult result = board.Slide(Direction.Down);

        // Assert
        GridAssert.AreEqual(
            TestBoards.Grid([0, 0, 0, 0], [0, 0, 0, 0], [4, 0, 0, 0], [8, 0, 0, 0]),
            result.NewGrid);
        Assert.Equal(12, result.ScoreDelta);
        AssertMerges(result, new MergeEvent(3, 0, 8), new MergeEvent(2, 0, 4));
    }

    [Fact]
    public void MoveResult_SpawnedTile_ReflectsSpawnedTileInfo()
    {
        // Arrange
        MoveResult slideResult = BoardFrom(TestBoards.SowRow_2240()).Slide(Direction.Left);
        MoveResult withSpawn = new MoveResult(
            TestBoards.Empty(),
            0,
            false,
            Array.Empty<MergeEvent>(),
            new TileSpawn(1, 2, 4));
        MoveResult withoutSpawn = new MoveResult(
            TestBoards.Empty(),
            0,
            false,
            Array.Empty<MergeEvent>());

        // Assert
        Assert.Null(slideResult.SpawnedTileInfo);
        Assert.False(slideResult.SpawnedTile);
        Assert.True(withSpawn.SpawnedTile);
        Assert.Equal(new TileSpawn(1, 2, 4), withSpawn.SpawnedTileInfo);
        Assert.Null(withoutSpawn.SpawnedTileInfo);
        Assert.False(withoutSpawn.SpawnedTile);
    }

    // ------------------------------------------------------------------
    // Group F — constructor validation and contract errors (AC-11, AC-12, AC-13, ERR-007)
    // ------------------------------------------------------------------

    [Fact]
    public void Constructor_NullGrid_ThrowsArgumentNullException()
    {
        // Arrange
        int[,] grid = null!;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new Board(grid));
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    [InlineData(5, 5)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void Constructor_Non4x4Grid_ThrowsArgumentExceptionWithExactMessage(int rows, int cols)
    {
        // Arrange
        int[,] grid = new int[rows, cols];

        // Act
        ArgumentException ex = Assert.Throws<ArgumentException>(() => new Board(grid));

        // Assert
        Assert.Equal("Board must be 4x4.", ex.Message);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(int.MinValue)]
    public void Constructor_NegativeValue_ThrowsArgumentException(int value)
    {
        // Arrange
        int[,] grid = TestBoards.Empty();
        grid[0, 0] = value;

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new Board(grid));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(10)]
    [InlineData(12)]
    [InlineData(100)]
    [InlineData(1000)]
    public void Constructor_NonPowerOfTwoValue_ThrowsArgumentException(int value)
    {
        // Arrange: the invalid cell is at [3, 3] to prove all 16 cells are validated.
        int[,] grid = TestBoards.Empty();
        grid[3, 3] = value;

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new Board(grid));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(64)]
    [InlineData(128)]
    [InlineData(256)]
    [InlineData(512)]
    [InlineData(1024)]
    [InlineData(2048)]
    [InlineData(4096)]
    [InlineData(131072)]
    [InlineData(1073741824)]
    public void Constructor_ValidTileValues_AreAccepted(int value)
    {
        // Arrange
        int[,] grid = TestBoards.Empty();
        grid[1, 2] = value;

        // Act
        Board board = new Board(grid);

        // Assert
        Assert.Equal(value, board[1, 2]);
        Assert.Equal(0, board[0, 0]);
        Assert.Equal(0, board[3, 3]);

        int[,] boardGrid = board.Grid;
        int nonZeroCount = 0;
        for (int r = 0; r < 4; r++)
        {
            for (int c = 0; c < 4; c++)
            {
                if (boardGrid[r, c] != 0)
                {
                    nonZeroCount++;
                }
            }
        }

        Assert.Equal(value == 0 ? 0 : 1, nonZeroCount);
    }

    [Fact]
    public void Slide_UnknownDirection_ThrowsArgumentException()
    {
        // Arrange
        Board board = new Board();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => board.Slide((Direction)99));
    }

    // ------------------------------------------------------------------
    // Group G — Board constants, state queries, Clear and indexer (AC-15)
    // ------------------------------------------------------------------

    [Fact]
    public void Board_Size_IsFour()
    {
        // Act & Assert
        Assert.Equal(4, Board.Size);
    }

    [Fact]
    public void IsEmpty_And_HasEmptyCell_EmptyBoard_ReturnTrue()
    {
        // Arrange
        Board board = new Board();

        // Act & Assert
        Assert.True(board.IsEmpty());
        Assert.True(board.HasEmptyCell());
        GridAssert.AreEqual(TestBoards.Empty(), board.Grid);
    }

    [Fact]
    public void IsEmpty_And_HasEmptyCell_PartialBoard_ReturnFalseAndTrue()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.WithCell(2, 1, 2));

        // Act & Assert
        Assert.False(board.IsEmpty());
        Assert.True(board.HasEmptyCell());
    }

    [Fact]
    public void IsEmpty_And_HasEmptyCell_FullBoard_ReturnFalseAndFalse()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.FullCheckerboard());

        // Act & Assert
        Assert.False(board.IsEmpty());
        Assert.False(board.HasEmptyCell());
    }

    [Fact]
    public void Clear_EmptiesBoardAndRestoresEmptyState()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.FullCheckerboard());

        // Act
        board.Clear();

        // Assert
        Assert.True(board.IsEmpty());
        Assert.True(board.HasEmptyCell());
        GridAssert.AreEqual(TestBoards.Empty(), board.Grid);

        // Act again (idempotent)
        board.Clear();

        // Assert again
        Assert.True(board.IsEmpty());
        Assert.True(board.HasEmptyCell());
        GridAssert.AreEqual(TestBoards.Empty(), board.Grid);
    }

    [Fact]
    public void Indexer_ReturnsCellValue()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.AsymmetricFixture());

        // Act & Assert
        Assert.Equal(2, board[0, 0]);
        Assert.Equal(0, board[0, 3]);
        Assert.Equal(4, board[1, 1]);
        Assert.Equal(2, board[2, 2]);
    }

    // ------------------------------------------------------------------
    // Group H — PossibleMerges (AC-16)
    // ------------------------------------------------------------------

    [Fact]
    public void PossibleMerges_EmptyBoard_ReturnsEmpty()
    {
        // Arrange
        Board board = new Board();

        // Act
        IReadOnlyList<(int Row, int Col, int Value)> merges = board.PossibleMerges();

        // Assert
        Assert.Empty(merges);
    }

    [Fact]
    public void PossibleMerges_NoAdjacentEqualTiles_ReturnsEmpty()
    {
        // Arrange
        Board board = BoardFrom(TestBoards.FullCheckerboard());

        // Act
        IReadOnlyList<(int Row, int Col, int Value)> merges = board.PossibleMerges();

        // Assert
        Assert.Empty(merges);
    }

    [Fact]
    public void PossibleMerges_HorizontalPairs_ReportsAnchorCellAndValue()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 2, 4, 4], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        IReadOnlyList<(int Row, int Col, int Value)> merges = board.PossibleMerges();

        // Assert
        Assert.Equal(2, merges.Count);
        Assert.Equal((0, 0, 2), merges[0]);
        Assert.Equal((0, 2, 4), merges[1]);
    }

    [Fact]
    public void PossibleMerges_VerticalPairs_ReportsAnchorCellAndValue()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid(
                [2, 4, 2, 4],
                [2, 8, 4, 8],
                [4, 16, 8, 16],
                [8, 32, 16, 32]));

        // Act
        IReadOnlyList<(int Row, int Col, int Value)> merges = board.PossibleMerges();

        // Assert
        (int Row, int Col, int Value) merge = Assert.Single(merges);
        Assert.Equal((0, 0, 2), merge);
    }

    [Fact]
    public void PossibleMerges_MixedPairs_ReportsAllInRowMajorOrder()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid(
                [2, 2, 4, 8],
                [4, 0, 4, 16],
                [4, 8, 8, 0],
                [8, 16, 16, 32]));

        // Act
        IReadOnlyList<(int Row, int Col, int Value)> merges = board.PossibleMerges();

        // Assert
        Assert.Equal(5, merges.Count);
        Assert.Equal((0, 0, 2), merges[0]);
        Assert.Equal((0, 2, 4), merges[1]);
        Assert.Equal((1, 0, 4), merges[2]);
        Assert.Equal((2, 1, 8), merges[3]);
        Assert.Equal((3, 1, 16), merges[4]);
    }

    [Fact]
    public void PossibleMerges_TripleRun_ReportsEachAdjacentPairAnchoredAtFirstCell()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 2, 2, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        IReadOnlyList<(int Row, int Col, int Value)> merges = board.PossibleMerges();

        // Assert
        Assert.Equal(2, merges.Count);
        Assert.Equal((0, 0, 2), merges[0]);
        Assert.Equal((0, 1, 2), merges[1]);
    }

    [Fact]
    public void PossibleMerges_ZeroCells_AreNeverReported()
    {
        // Arrange
        Board board = BoardFrom(
            TestBoards.Grid([2, 0, 0, 4], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]));

        // Act
        IReadOnlyList<(int Row, int Col, int Value)> merges = board.PossibleMerges();

        // Assert
        Assert.Empty(merges);
    }

    // ------------------------------------------------------------------
    // Group I — must-not constraint (TR-4)
    // ------------------------------------------------------------------

    [Fact]
    public void CoreAssembly_DoesNotReferenceWindowsFormsOrDrawingAssemblies()
    {
        // Arrange
        Assembly coreAssembly = typeof(Board).Assembly;

        // Act
        string[] names = coreAssembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .ToArray();

        // Assert
        Assert.DoesNotContain("System.Windows.Forms", names);
        Assert.DoesNotContain(names, n => n.StartsWith("System.Drawing", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------------
    // Group J — Direction contract (Direction.cs)
    // ------------------------------------------------------------------

    [Fact]
    public void Direction_Values_ArePinned()
    {
        // Act & Assert
        Assert.Equal(0, (int)Direction.Up);
        Assert.Equal(1, (int)Direction.Down);
        Assert.Equal(2, (int)Direction.Left);
        Assert.Equal(3, (int)Direction.Right);
        Assert.Equal(4, Enum.GetValues<Direction>().Length);
    }
}
