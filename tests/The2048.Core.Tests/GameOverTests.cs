using The2048.Core;
using The2048.Core.Tests.TestHelpers;
using Xunit;

namespace The2048.Core.Tests;

/// <summary>
/// Sub-suite 5 — game-over detection and move legality for <see cref="Rules"/>:
/// <see cref="Rules.IsGameOver(int[,])"/>, <see cref="Rules.IsGameOver(Board)"/>,
/// <see cref="Rules.IsLegalMove(int[,], Direction)"/>, <see cref="Rules.IsLegalMove(Board, Direction)"/>,
/// <see cref="Rules.HasEmptyCell(int[,])"/> and <see cref="Rules.HasPossibleMerge(int[,])"/>,
/// covering full/partial/empty boards, overload agreement, input validation and non-mutation.
/// </summary>
public class GameOverTests
{
    private static int[,] FullBoardWithHorizontalPair()
    {
        return TestBoards.Grid(
            [2, 2, 4, 8],
            [4, 8, 2, 4],
            [2, 4, 8, 2],
            [4, 2, 4, 8]);
    }

    private static int[,] FullBoardWithVerticalPair()
    {
        return TestBoards.Grid(
            [2, 4, 2, 4],
            [2, 8, 4, 2],
            [4, 2, 8, 4],
            [8, 4, 2, 8]);
    }

    private static int[,] FullBoardWithOneEmptyCell()
    {
        return TestBoards.Grid(
            [2, 4, 2, 4],
            [4, 2, 4, 2],
            [2, 4, 2, 4],
            [4, 2, 4, 0]);
    }

    private static int[,] FullBoardOfTwos()
    {
        return TestBoards.Grid(
            [2, 2, 2, 2],
            [2, 2, 2, 2],
            [2, 2, 2, 2],
            [2, 2, 2, 2]);
    }

    private static int[,] BoardWithAdjacentZeroCells()
    {
        return TestBoards.Grid(
            [2, 4, 2, 4],
            [4, 2, 4, 2],
            [2, 4, 2, 4],
            [4, 2, 0, 0]);
    }

    private static int[,] CloneGrid(int[,] source)
    {
        var copy = new int[4, 4];
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                copy[row, col] = source[row, col];
            }
        }

        return copy;
    }

    // ------------------------------------------------------------------
    // Group A — game-over detection (AC-1, AC-2, AC-3, AC-4)
    // ------------------------------------------------------------------

    [Fact]
    public void IsGameOver_FullBoardWithNoAdjacentEqualValues_ReturnsTrue()
    {
        // Arrange
        int[,] grid = TestBoards.FullCheckerboard();
        Board board = new Board(grid);

        // Act
        bool gridResult = Rules.IsGameOver(grid);
        bool boardResult = Rules.IsGameOver(board);

        // Assert
        Assert.True(gridResult);
        Assert.True(boardResult);
        Assert.False(Rules.HasEmptyCell(grid));
        Assert.False(Rules.HasPossibleMerge(grid));
    }

    [Fact]
    public void IsGameOver_FullBoardWithOneHorizontalEqualPair_ReturnsFalse()
    {
        // Arrange
        int[,] grid = FullBoardWithHorizontalPair();
        Board board = new Board(grid);

        // Act
        bool gridResult = Rules.IsGameOver(grid);
        bool boardResult = Rules.IsGameOver(board);

        // Assert
        Assert.False(gridResult);
        Assert.False(boardResult);
        Assert.False(Rules.HasEmptyCell(grid));
        Assert.True(Rules.HasPossibleMerge(grid));
    }

    [Fact]
    public void IsGameOver_FullBoardWithOneVerticalEqualPair_ReturnsFalse()
    {
        // Arrange
        int[,] grid = FullBoardWithVerticalPair();
        Board board = new Board(grid);

        // Act
        bool gridResult = Rules.IsGameOver(grid);
        bool boardResult = Rules.IsGameOver(board);

        // Assert
        Assert.False(gridResult);
        Assert.False(boardResult);
        Assert.False(Rules.HasEmptyCell(grid));
        Assert.True(Rules.HasPossibleMerge(grid));
    }

    [Fact]
    public void IsGameOver_BoardWithOneEmptyCell_ReturnsFalse()
    {
        // Arrange
        int[,] grid = FullBoardWithOneEmptyCell();
        Board board = new Board(grid);

        // Act
        bool gridResult = Rules.IsGameOver(grid);
        bool boardResult = Rules.IsGameOver(board);

        // Assert
        Assert.False(gridResult);
        Assert.False(boardResult);
        Assert.True(Rules.HasEmptyCell(grid));
        Assert.False(Rules.HasPossibleMerge(grid));
    }

    [Fact]
    public void IsGameOver_EmptyBoard_ReturnsFalse()
    {
        // Arrange
        int[,] grid = TestBoards.Empty();
        Board board = new Board();

        // Act
        bool gridResult = Rules.IsGameOver(grid);
        bool boardResult = Rules.IsGameOver(board);

        // Assert
        Assert.False(gridResult);
        Assert.False(boardResult);
        Assert.True(Rules.HasEmptyCell(grid));
        Assert.False(Rules.HasPossibleMerge(grid));
    }

    [Fact]
    public void IsGameOver_OneTileBoard_ReturnsFalse()
    {
        // Arrange
        int[,] grid = TestBoards.WithCell(0, 0, 2);
        Board board = new Board(grid);

        // Act
        bool gridResult = Rules.IsGameOver(grid);
        bool boardResult = Rules.IsGameOver(board);

        // Assert
        Assert.False(gridResult);
        Assert.False(boardResult);
        Assert.True(Rules.HasEmptyCell(grid));
        Assert.False(Rules.HasPossibleMerge(grid));
    }

    [Fact]
    public void IsGameOver_BoardOverload_AgreesWithGridOverloadForAllFixtures()
    {
        // Arrange
        (string Name, int[,] Grid, bool ExpectedIsGameOver)[] fixtures =
        [
            ("FullCheckerboard", TestBoards.FullCheckerboard(), true),
            ("FullBoardWithHorizontalPair", FullBoardWithHorizontalPair(), false),
            ("FullBoardWithVerticalPair", FullBoardWithVerticalPair(), false),
            ("FullBoardWithOneEmptyCell", FullBoardWithOneEmptyCell(), false),
            ("Empty", TestBoards.Empty(), false),
            ("OneTile", TestBoards.WithCell(0, 0, 2), false),
            ("AsymmetricFixture", TestBoards.AsymmetricFixture(), false),
            ("FullBoardOfTwos", FullBoardOfTwos(), false),
            ("BoardWithAdjacentZeroCells", BoardWithAdjacentZeroCells(), false)
        ];

        // Act & Assert
        foreach ((string name, int[,] grid, bool expected) in fixtures)
        {
            bool gridResult = Rules.IsGameOver(grid);
            bool boardResult = Rules.IsGameOver(new Board(grid));
            Assert.True(gridResult == expected, name + ": IsGameOver(int[,]) expected " + expected);
            Assert.True(boardResult == expected, name + ": IsGameOver(Board) expected " + expected);
        }
    }

    // ------------------------------------------------------------------
    // Group B — HasEmptyCell / HasPossibleMerge (AC-7)
    // ------------------------------------------------------------------

    [Fact]
    public void HasEmptyCell_ReturnsExpectedValueForEveryFixture()
    {
        // Arrange
        (string Name, int[,] Grid, bool ExpectedHasEmptyCell)[] fixtures =
        [
            ("FullCheckerboard", TestBoards.FullCheckerboard(), false),
            ("FullBoardWithHorizontalPair", FullBoardWithHorizontalPair(), false),
            ("FullBoardWithVerticalPair", FullBoardWithVerticalPair(), false),
            ("FullBoardWithOneEmptyCell", FullBoardWithOneEmptyCell(), true),
            ("Empty", TestBoards.Empty(), true),
            ("OneTile", TestBoards.WithCell(0, 0, 2), true),
            ("AsymmetricFixture", TestBoards.AsymmetricFixture(), true),
            ("FullBoardOfTwos", FullBoardOfTwos(), false),
            ("BoardWithAdjacentZeroCells", BoardWithAdjacentZeroCells(), true)
        ];

        // Act & Assert
        foreach ((string name, int[,] grid, bool expected) in fixtures)
        {
            bool actual = Rules.HasEmptyCell(grid);
            Assert.True(actual == expected, name + ": HasEmptyCell expected " + expected + " but was " + actual);
        }
    }

    [Fact]
    public void HasPossibleMerge_EmptyBoard_ReturnsFalse()
    {
        // Arrange
        int[,] grid = TestBoards.Empty();

        // Act
        bool result = Rules.HasPossibleMerge(grid);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void HasPossibleMerge_BoardWithAdjacentZeros_ReturnsFalse()
    {
        // Arrange
        int[,] grid = BoardWithAdjacentZeroCells();

        // Act
        bool result = Rules.HasPossibleMerge(grid);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void HasPossibleMerge_HorizontalEqualPair_ReturnsTrue()
    {
        // Arrange
        int[,] grid = FullBoardWithHorizontalPair();

        // Act
        bool result = Rules.HasPossibleMerge(grid);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasPossibleMerge_VerticalEqualPair_ReturnsTrue()
    {
        // Arrange
        int[,] grid = FullBoardWithVerticalPair();

        // Act
        bool result = Rules.HasPossibleMerge(grid);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void HasPossibleMerge_FullCheckerboard_ReturnsFalse()
    {
        // Arrange
        int[,] grid = TestBoards.FullCheckerboard();

        // Act
        bool result = Rules.HasPossibleMerge(grid);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void HasPossibleMerge_AsymmetricFixture_ReturnsTrue()
    {
        // Arrange
        int[,] grid = TestBoards.AsymmetricFixture();

        // Act
        bool result = Rules.HasPossibleMerge(grid);

        // Assert
        Assert.True(result);
        Assert.True(Rules.HasEmptyCell(grid));
    }

    [Fact]
    public void IsGameOver_EqualsNotHasEmptyCellAndNotHasPossibleMerge_ForEveryFixture()
    {
        // Arrange
        (string Name, int[,] Grid, bool ExpectedHasEmptyCell, bool ExpectedHasPossibleMerge, bool ExpectedIsGameOver)[] fixtures =
        [
            ("FullCheckerboard", TestBoards.FullCheckerboard(), false, false, true),
            ("FullBoardWithHorizontalPair", FullBoardWithHorizontalPair(), false, true, false),
            ("FullBoardWithVerticalPair", FullBoardWithVerticalPair(), false, true, false),
            ("FullBoardWithOneEmptyCell", FullBoardWithOneEmptyCell(), true, false, false),
            ("Empty", TestBoards.Empty(), true, false, false),
            ("OneTile", TestBoards.WithCell(0, 0, 2), true, false, false),
            ("AsymmetricFixture", TestBoards.AsymmetricFixture(), true, true, false),
            ("FullBoardOfTwos", FullBoardOfTwos(), false, true, false),
            ("BoardWithAdjacentZeroCells", BoardWithAdjacentZeroCells(), true, false, false)
        ];

        // Act & Assert
        foreach ((string name, int[,] grid, bool expectedHasEmptyCell, bool expectedHasPossibleMerge, bool expectedIsGameOver) in fixtures)
        {
            bool hasEmpty = Rules.HasEmptyCell(grid);
            bool hasMerge = Rules.HasPossibleMerge(grid);
            bool isGameOver = Rules.IsGameOver(grid);
            Assert.Equal(expectedHasEmptyCell, hasEmpty);
            Assert.Equal(expectedHasPossibleMerge, hasMerge);
            Assert.Equal(expectedIsGameOver, isGameOver);
            Assert.True(
                isGameOver == (!hasEmpty && !hasMerge),
                name + ": IsGameOver must equal !HasEmptyCell && !HasPossibleMerge");
            Assert.True(
                isGameOver == Rules.IsGameOver(new Board(grid)),
                name + ": Board overload must agree with grid overload");
        }
    }

    // ------------------------------------------------------------------
    // Group C — move legality (AC-5, AC-6)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(Direction.Up)]
    [InlineData(Direction.Down)]
    [InlineData(Direction.Left)]
    [InlineData(Direction.Right)]
    public void IsLegalMove_WhenGameOver_AllFourDirectionsAreIllegal(Direction direction)
    {
        // Arrange
        int[,] grid = TestBoards.FullCheckerboard();
        Board board = new Board(grid);

        // Assert (precondition)
        Assert.True(Rules.IsGameOver(grid));
        Assert.True(Rules.IsGameOver(board));

        // Act
        bool gridResult = Rules.IsLegalMove(grid, direction);
        bool boardResult = Rules.IsLegalMove(board, direction);

        // Assert
        Assert.False(gridResult);
        Assert.False(boardResult);
    }

    [Fact]
    public void IsLegalMove_HorizontalEqualPairBoard_LeftAndRightLegal_UpAndDownIllegal()
    {
        // Arrange
        int[,] grid = FullBoardWithHorizontalPair();
        Board board = new Board(grid);

        // Assert (precondition)
        Assert.False(Rules.IsGameOver(grid));

        // Act & Assert (int[,] overload)
        Assert.True(Rules.IsLegalMove(grid, Direction.Left));
        Assert.True(Rules.IsLegalMove(grid, Direction.Right));
        Assert.False(Rules.IsLegalMove(grid, Direction.Up));
        Assert.False(Rules.IsLegalMove(grid, Direction.Down));

        // Act & Assert (Board overload)
        Assert.True(Rules.IsLegalMove(board, Direction.Left));
        Assert.True(Rules.IsLegalMove(board, Direction.Right));
        Assert.False(Rules.IsLegalMove(board, Direction.Up));
        Assert.False(Rules.IsLegalMove(board, Direction.Down));
    }

    [Fact]
    public void IsLegalMove_VerticalEqualPairBoard_UpAndDownLegal_LeftAndRightIllegal()
    {
        // Arrange
        int[,] grid = FullBoardWithVerticalPair();
        Board board = new Board(grid);

        // Assert (precondition)
        Assert.False(Rules.IsGameOver(grid));

        // Act & Assert (int[,] overload)
        Assert.True(Rules.IsLegalMove(grid, Direction.Up));
        Assert.True(Rules.IsLegalMove(grid, Direction.Down));
        Assert.False(Rules.IsLegalMove(grid, Direction.Left));
        Assert.False(Rules.IsLegalMove(grid, Direction.Right));

        // Act & Assert (Board overload)
        Assert.True(Rules.IsLegalMove(board, Direction.Up));
        Assert.True(Rules.IsLegalMove(board, Direction.Down));
        Assert.False(Rules.IsLegalMove(board, Direction.Left));
        Assert.False(Rules.IsLegalMove(board, Direction.Right));
    }

    [Fact]
    public void IsLegalMove_BoardWithOneEmptyCell_RightAndDownLegal_LeftAndUpIllegal()
    {
        // Arrange
        int[,] grid = FullBoardWithOneEmptyCell();
        Board board = new Board(grid);

        // Assert (precondition)
        Assert.False(Rules.IsGameOver(grid));

        // Act & Assert (int[,] overload)
        Assert.False(Rules.IsLegalMove(grid, Direction.Left));
        Assert.False(Rules.IsLegalMove(grid, Direction.Up));
        Assert.True(Rules.IsLegalMove(grid, Direction.Right));
        Assert.True(Rules.IsLegalMove(grid, Direction.Down));

        // Act & Assert (Board overload)
        Assert.False(Rules.IsLegalMove(board, Direction.Left));
        Assert.False(Rules.IsLegalMove(board, Direction.Up));
        Assert.True(Rules.IsLegalMove(board, Direction.Right));
        Assert.True(Rules.IsLegalMove(board, Direction.Down));
    }

    [Fact]
    public void IsLegalMove_OneTileBoard_RightAndDownLegal_LeftAndUpIllegal()
    {
        // Arrange
        int[,] grid = TestBoards.WithCell(0, 0, 2);
        Board board = new Board(grid);

        // Assert (precondition)
        Assert.False(Rules.IsGameOver(grid));

        // Act & Assert (int[,] overload)
        Assert.False(Rules.IsLegalMove(grid, Direction.Left));
        Assert.False(Rules.IsLegalMove(grid, Direction.Up));
        Assert.True(Rules.IsLegalMove(grid, Direction.Right));
        Assert.True(Rules.IsLegalMove(grid, Direction.Down));

        // Act & Assert (Board overload)
        Assert.False(Rules.IsLegalMove(board, Direction.Left));
        Assert.False(Rules.IsLegalMove(board, Direction.Up));
        Assert.True(Rules.IsLegalMove(board, Direction.Right));
        Assert.True(Rules.IsLegalMove(board, Direction.Down));
    }

    [Fact]
    public void IsLegalMove_AsymmetricFixture_AllFourDirectionsAreLegal()
    {
        // Arrange
        int[,] grid = TestBoards.AsymmetricFixture();
        Board board = new Board(grid);
        Direction[] directions = [Direction.Up, Direction.Down, Direction.Left, Direction.Right];

        // Assert (precondition)
        Assert.False(Rules.IsGameOver(grid));

        // Act & Assert
        foreach (Direction direction in directions)
        {
            Assert.True(
                Rules.IsLegalMove(grid, direction),
                "Expected int[,] overload to be legal in " + direction);
            Assert.True(
                Rules.IsLegalMove(board, direction),
                "Expected Board overload to be legal in " + direction);
        }
    }

    [Fact]
    public void IsLegalMove_EmptyBoard_AllFourDirectionsAreIllegal_EvenThoughNotGameOver()
    {
        // Arrange
        int[,] grid = TestBoards.Empty();
        Board board = new Board();
        Direction[] directions = [Direction.Up, Direction.Down, Direction.Left, Direction.Right];

        // Assert (precondition)
        Assert.False(Rules.IsGameOver(grid));
        Assert.False(Rules.IsGameOver(board));

        // Act & Assert
        foreach (Direction direction in directions)
        {
            Assert.False(Rules.IsLegalMove(grid, direction));
            Assert.False(Rules.IsLegalMove(board, direction));
        }
    }

    [Fact]
    public void IsLegalMove_WhenSlideChangesBoard_ReturnsTrue()
    {
        // Arrange
        int[,] grid = TestBoards.SowRow_2240();
        Board board = new Board(grid);

        // Act
        bool gridResult = Rules.IsLegalMove(grid, Direction.Left);
        bool boardResult = Rules.IsLegalMove(board, Direction.Left);

        // Assert
        Assert.True(gridResult);
        Assert.True(boardResult);
    }

    [Fact]
    public void IsLegalMove_WhenSlideDoesNotChangeBoard_ReturnsFalse()
    {
        // Arrange
        int[,] grid = TestBoards.Grid(
            [2, 4, 2, 4],
            [0, 0, 0, 0],
            [0, 0, 0, 0],
            [0, 0, 0, 0]);
        Board board = new Board(grid);

        // Act
        bool gridResult = Rules.IsLegalMove(grid, Direction.Left);
        bool boardResult = Rules.IsLegalMove(board, Direction.Left);

        // Assert
        Assert.False(gridResult);
        Assert.False(boardResult);
        Assert.False(Rules.IsGameOver(grid));
    }

    [Fact]
    public void IsLegalMove_BoardOverload_AgreesWithGridOverload_ForEveryFixtureAndDirection()
    {
        // Arrange
        (string Name, int[,] Grid)[] fixtures =
        [
            ("FullCheckerboard", TestBoards.FullCheckerboard()),
            ("FullBoardWithHorizontalPair", FullBoardWithHorizontalPair()),
            ("FullBoardWithVerticalPair", FullBoardWithVerticalPair()),
            ("FullBoardWithOneEmptyCell", FullBoardWithOneEmptyCell()),
            ("Empty", TestBoards.Empty()),
            ("OneTile", TestBoards.WithCell(0, 0, 2)),
            ("AsymmetricFixture", TestBoards.AsymmetricFixture()),
            ("FullBoardOfTwos", FullBoardOfTwos()),
            ("BoardWithAdjacentZeroCells", BoardWithAdjacentZeroCells())
        ];
        Direction[] directions = [Direction.Up, Direction.Down, Direction.Left, Direction.Right];

        // Act & Assert
        foreach ((string name, int[,] grid) in fixtures)
        {
            Board board = new Board(grid);
            foreach (Direction direction in directions)
            {
                bool gridResult = Rules.IsLegalMove(grid, direction);
                bool boardResult = Rules.IsLegalMove(board, direction);
                Assert.True(
                    gridResult == boardResult,
                    name + " " + direction + ": Board overload and grid overload must agree");
            }
        }
    }

    [Fact]
    public void IsGameOver_WhenFalse_AtLeastOneDirectionIsLegalForEveryNonEmptyFixture()
    {
        // Arrange
        // TestBoards.Empty() is intentionally excluded: see
        // IsLegalMove_EmptyBoard_AllFourDirectionsAreIllegal_EvenThoughNotGameOver — the empty board
        // is not game over, but no tile can move. Every non-empty non-game-over board has a legal direction.
        (string Name, int[,] Grid)[] nonEmptyFixtures =
        [
            ("FullBoardWithHorizontalPair", FullBoardWithHorizontalPair()),
            ("FullBoardWithVerticalPair", FullBoardWithVerticalPair()),
            ("FullBoardWithOneEmptyCell", FullBoardWithOneEmptyCell()),
            ("OneTile", TestBoards.WithCell(0, 0, 2)),
            ("AsymmetricFixture", TestBoards.AsymmetricFixture()),
            ("FullBoardOfTwos", FullBoardOfTwos()),
            ("BoardWithAdjacentZeroCells", BoardWithAdjacentZeroCells())
        ];

        // Act & Assert
        foreach ((string name, int[,] grid) in nonEmptyFixtures)
        {
            Assert.False(Rules.IsGameOver(grid), name + ": fixture must not be game over");
            Board board = new Board(grid);
            bool gridAnyLegal =
                Rules.IsLegalMove(grid, Direction.Up) ||
                Rules.IsLegalMove(grid, Direction.Down) ||
                Rules.IsLegalMove(grid, Direction.Left) ||
                Rules.IsLegalMove(grid, Direction.Right);
            bool boardAnyLegal =
                Rules.IsLegalMove(board, Direction.Up) ||
                Rules.IsLegalMove(board, Direction.Down) ||
                Rules.IsLegalMove(board, Direction.Left) ||
                Rules.IsLegalMove(board, Direction.Right);
            Assert.True(gridAnyLegal, name + ": at least one direction must be legal on the int[,] overload");
            Assert.True(boardAnyLegal, name + ": at least one direction must be legal on the Board overload");
        }
    }

    // ------------------------------------------------------------------
    // Group D — null input validation (AC-8)
    // ------------------------------------------------------------------

    [Fact]
    public void IsLegalMove_NullGrid_ThrowsArgumentNullException()
    {
        // Arrange
        int[,] grid = null!;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => Rules.IsLegalMove(grid, Direction.Left));

        // Assert
        Assert.Equal("board", exception.ParamName);
    }

    [Fact]
    public void IsLegalMove_NullBoard_ThrowsArgumentNullException()
    {
        // Arrange
        Board board = null!;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => Rules.IsLegalMove(board, Direction.Left));

        // Assert
        Assert.Equal("board", exception.ParamName);
    }

    [Fact]
    public void IsGameOver_NullGrid_ThrowsArgumentNullException()
    {
        // Arrange
        int[,] grid = null!;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => Rules.IsGameOver(grid));

        // Assert
        Assert.Equal("board", exception.ParamName);
    }

    [Fact]
    public void IsGameOver_NullBoard_ThrowsArgumentNullException()
    {
        // Arrange
        Board board = null!;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => Rules.IsGameOver(board));

        // Assert
        Assert.Equal("board", exception.ParamName);
    }

    [Fact]
    public void HasEmptyCell_NullGrid_ThrowsArgumentNullException()
    {
        // Arrange
        int[,] grid = null!;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => Rules.HasEmptyCell(grid));

        // Assert
        Assert.Equal("board", exception.ParamName);
    }

    [Fact]
    public void HasPossibleMerge_NullGrid_ThrowsArgumentNullException()
    {
        // Arrange
        int[,] grid = null!;

        // Act
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() => Rules.HasPossibleMerge(grid));

        // Assert
        Assert.Equal("board", exception.ParamName);
    }

    // ------------------------------------------------------------------
    // Group E — grid shape validation (AC-9)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    [InlineData(5, 5)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void IsLegalMove_Non4x4Grid_ThrowsArgumentExceptionWithExactMessage(int rows, int cols)
    {
        // Arrange
        int[,] grid = new int[rows, cols];

        // Act
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Rules.IsLegalMove(grid, Direction.Left));

        // Assert
        Assert.Equal("Board must be 4x4.", exception.Message);
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    [InlineData(5, 5)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void IsGameOver_Non4x4Grid_ThrowsArgumentExceptionWithExactMessage(int rows, int cols)
    {
        // Arrange
        int[,] grid = new int[rows, cols];

        // Act
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Rules.IsGameOver(grid));

        // Assert
        Assert.Equal("Board must be 4x4.", exception.Message);
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    [InlineData(5, 5)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void HasEmptyCell_Non4x4Grid_ThrowsArgumentExceptionWithExactMessage(int rows, int cols)
    {
        // Arrange
        int[,] grid = new int[rows, cols];

        // Act
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Rules.HasEmptyCell(grid));

        // Assert
        Assert.Equal("Board must be 4x4.", exception.Message);
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    [InlineData(5, 5)]
    [InlineData(1, 1)]
    [InlineData(0, 0)]
    public void HasPossibleMerge_Non4x4Grid_ThrowsArgumentExceptionWithExactMessage(int rows, int cols)
    {
        // Arrange
        int[,] grid = new int[rows, cols];

        // Act
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Rules.HasPossibleMerge(grid));

        // Assert
        Assert.Equal("Board must be 4x4.", exception.Message);
    }

    // ------------------------------------------------------------------
    // Group F — delegated validation (REQ-2, ERR-007)
    // ------------------------------------------------------------------

    [Fact]
    public void IsLegalMove_UnknownDirection_ThrowsArgumentException()
    {
        // Arrange
        int[,] grid = TestBoards.SowRow_2240();
        Board board = new Board(grid);

        // Act
        ArgumentException gridException = Assert.Throws<ArgumentException>(
            () => Rules.IsLegalMove(grid, (Direction)99));
        ArgumentException boardException = Assert.Throws<ArgumentException>(
            () => Rules.IsLegalMove(board, (Direction)99));

        // Assert
        Assert.Equal("Unknown direction.", gridException.Message);
        Assert.Equal("Unknown direction.", boardException.Message);
    }

    [Fact]
    public void IsLegalMove_InvalidTileValue_ThrowsArgumentException()
    {
        // Arrange: 3 is not a power of two; WithCell does not validate tile values.
        int[,] grid = TestBoards.WithCell(0, 0, 3);

        // Act
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Rules.IsLegalMove(grid, Direction.Left));

        // Assert
        Assert.Equal("Tile values must be zero or a power of two of at least 2.", exception.Message);
    }

    // ------------------------------------------------------------------
    // Group G — non-mutation (AC-10)
    // ------------------------------------------------------------------

    [Fact]
    public void IsLegalMove_DoesNotMutateInputGridOrBoard()
    {
        // Arrange
        int[,] grid = TestBoards.AsymmetricFixture();
        int[,] snapshot = CloneGrid(grid);
        Board board = new Board(grid);
        int[,] boardSnapshot = board.Grid;
        Direction[] directions = [Direction.Up, Direction.Down, Direction.Left, Direction.Right];

        // Act & Assert (int[,] overload)
        foreach (Direction direction in directions)
        {
            bool result = Rules.IsLegalMove(grid, direction);
            Assert.True(result, "Asymmetric fixture must be legal in " + direction);
            GridAssert.AreEqual(
                snapshot,
                grid,
                "Rules.IsLegalMove(int[,], " + direction + ") mutated the input grid");
        }

        // Act & Assert (Board overload)
        foreach (Direction direction in directions)
        {
            bool result = Rules.IsLegalMove(board, direction);
            Assert.True(result, "Asymmetric fixture must be legal in " + direction);
            GridAssert.AreEqual(
                boardSnapshot,
                board.Grid,
                "Rules.IsLegalMove(Board, " + direction + ") mutated the board");
        }
    }

    [Fact]
    public void IsGameOver_DoesNotMutateInputGridOrBoard()
    {
        // Arrange
        int[,] grid = FullBoardWithHorizontalPair();
        int[,] snapshot = CloneGrid(grid);
        Board board = new Board(grid);
        int[,] boardSnapshot = board.Grid;

        // Act & Assert
        Assert.False(Rules.IsGameOver(grid));
        GridAssert.AreEqual(snapshot, grid, "Rules.IsGameOver(int[,]) mutated the input grid");
        Assert.False(Rules.IsGameOver(board));
        GridAssert.AreEqual(boardSnapshot, board.Grid, "Rules.IsGameOver(Board) mutated the board");
    }

    [Fact]
    public void HasEmptyCell_DoesNotMutateInputGrid()
    {
        // Arrange
        int[,] grid = TestBoards.AsymmetricFixture();
        int[,] snapshot = CloneGrid(grid);

        // Act & Assert
        Assert.True(Rules.HasEmptyCell(grid));
        GridAssert.AreEqual(snapshot, grid, "Rules.HasEmptyCell mutated the input grid");
    }

    [Fact]
    public void HasPossibleMerge_DoesNotMutateInputGrid()
    {
        // Arrange
        int[,] grid = FullBoardWithHorizontalPair();
        int[,] snapshot = CloneGrid(grid);

        // Act & Assert
        Assert.True(Rules.HasPossibleMerge(grid));
        GridAssert.AreEqual(snapshot, grid, "Rules.HasPossibleMerge mutated the input grid");
    }

    // ------------------------------------------------------------------
    // GameState-level game-over orchestration (Task 8)
    // ------------------------------------------------------------------

    [Fact]
    public void GameState_IsGameOver_BecomesTrue_AfterMoveFillsLastCellWithNoMerges()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        // StartNewGame consumes 4 values; Move(Right) consumes cell index 0 and roll 90
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 0, 90);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);
        Assert.False(state.IsGameOver);

        // Rebuild the board as a deterministic 15-tile pre-move fixture:
        //   row0: 2 4 2 4
        //   row1: 4 2 4 2
        //   row2: 2 4 2 4
        //   row3: 2 4 2 0   (only (3,3) empty)
        state.Board.Clear();
        var placeRng = new ScriptedRandomSource(
            0, 0, 0, 90, 0, 0, 0, 90,
            0, 90, 0, 0, 0, 90, 0, 0,
            0, 0, 0, 90, 0, 0, 0, 90,
            0, 0, 0, 90, 0, 0);
        int[,] expectedPreMove = TestBoards.Grid(
            [2, 4, 2, 4],
            [4, 2, 4, 2],
            [2, 4, 2, 4],
            [2, 4, 2, 0]);

        for (int i = 0; i < 15; i++)
        {
            TileSpawn? spawned = state.Board.SpawnTile(placeRng);
            Assert.True(spawned.HasValue);
        }

        GridAssert.AreEqual(expectedPreMove, state.Board.Grid);

        // Act (legal non-merging move that fills the last cell)
        // slide Right: row3 [2,4,2,0] -> [0,2,4,2], delta 0, no merges
        // spawn into the only empty cell (3,0): cell index 0, roll 90 -> 4
        // final board = FullCheckerboard
        var moveResult = state.Move(Direction.Right);

        // Assert
        Assert.True(moveResult);
        GridAssert.AreEqual(TestBoards.FullCheckerboard(), state.Board.Grid);
        Assert.True(state.IsGameOver);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(1, state.MoveCount);
        Assert.NotNull(state.LastMoveResult);
        Assert.True(state.LastMoveResult!.BoardChanged);
        Assert.Equal(0, state.LastMoveResult.ScoreDelta);
        Assert.Empty(state.LastMoveResult.Merges);
        Assert.Equal(new TileSpawn(3, 0, 4), state.LastMoveResult.SpawnedTileInfo!.Value);
        Assert.True(state.LastMoveResult.SpawnedTile);

        // Act (move while game over)
        var nextCallsBefore = rng.NextCalls.Count;
        Assert.Equal(6, nextCallsBefore);
        var blockedResult = state.Move(Direction.Left);

        // Assert
        Assert.False(blockedResult);
        GridAssert.AreEqual(TestBoards.FullCheckerboard(), state.Board.Grid);
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(nextCallsBefore, rng.NextCalls.Count);
        Assert.Equal(0, state.CurrentScore);
        Assert.True(state.IsGameOver);
    }
}