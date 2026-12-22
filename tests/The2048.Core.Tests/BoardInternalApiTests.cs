using System.Reflection;
using The2048.Core;
using The2048.Core.Tests.TestHelpers;
using Xunit;

namespace The2048.Core.Tests;

/// <summary>
/// Exercises the internal <see cref="Board.SetCell(int, int, int)"/> contract via reflection,
/// covering valid writes, clearing with zero and invalid-value rejection without adding
/// <c>InternalsVisibleTo</c> to the Core assembly.
/// </summary>
public class BoardInternalApiTests
{
    /// <summary>
    /// Resolves the internal <see cref="Board.SetCell(int, int, int)"/> method and asserts that it
    /// exists and has assembly (internal) visibility.
    /// </summary>
    /// <returns>The resolved <see cref="MethodInfo"/> for <c>Board.SetCell(int, int, int)</c>.</returns>
    private static MethodInfo GetSetCellMethod()
    {
        MethodInfo? method = typeof(Board).GetMethod(
            "SetCell",
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: new[] { typeof(int), typeof(int), typeof(int) },
            modifiers: null);

        Assert.NotNull(method);
        Assert.True(method.IsAssembly);
        return method!;
    }

    /// <summary>
    /// Verifies that the internal <see cref="Board.SetCell(int, int, int)"/> writes a valid tile at
    /// the requested coordinates and that writing zero clears the cell.
    /// </summary>
    [Fact]
    public void SetCell_WithValidValue_WritesCell()
    {
        // ARRANGE
        var board = new Board();
        MethodInfo setCell = GetSetCellMethod();

        // ACT (write a valid tile)
        Exception? exception = Record.Exception(() => setCell.Invoke(board, new object[] { 1, 2, 4 }));

        // ASSERT (write a valid tile)
        Assert.Null(exception);
        Assert.Equal(4, board[1, 2]);
        GridAssert.AreEqual(TestBoards.WithCell(1, 2, 4), board.Grid);

        // ACT (clear the same cell with zero)
        exception = Record.Exception(() => setCell.Invoke(board, new object[] { 1, 2, 0 }));

        // ASSERT (clear)
        Assert.Null(exception);
        Assert.Equal(0, board[1, 2]);
        Assert.True(board.IsEmpty());
        GridAssert.AreEqual(TestBoards.Empty(), board.Grid);
    }

    /// <summary>
    /// Verifies that the internal <see cref="Board.SetCell(int, int, int)"/> rejects invalid tile
    /// values with an <see cref="ArgumentException"/> carrying the exact validation message and
    /// leaves the board unchanged.
    /// </summary>
    /// <param name="invalidValue">Invalid tile value: 1 (below minimum), 3 (not a power of two) or -2 (negative).</param>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(-2)]
    public void SetCell_WithInvalidValue_ThrowsArgumentException_AndLeavesBoardUnchanged(int invalidValue)
    {
        // ARRANGE
        var board = new Board(TestBoards.SowRow_2240());
        int[,] before = board.Grid;
        MethodInfo setCell = GetSetCellMethod();

        // ACT
        TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
            () => setCell.Invoke(board, new object[] { 0, 0, invalidValue }));

        // ASSERT
        Assert.NotNull(exception.InnerException);
        var inner = Assert.IsType<ArgumentException>(exception.InnerException);
        Assert.Equal("Tile values must be zero or a power of two of at least 2.", inner.Message);
        GridAssert.AreEqual(before, board.Grid);
        Assert.Equal(2, board[0, 0]);
    }
}
