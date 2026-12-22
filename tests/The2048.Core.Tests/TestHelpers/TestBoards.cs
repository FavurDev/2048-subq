namespace The2048.Core.Tests.TestHelpers;

/// <summary>
/// Named hand-worked 4x4 board fixtures (the SOW rows, the asymmetric four-direction fixture,
/// an immovable full checkerboard, an empty board) and builders. Every call returns a fresh
/// <see cref="int"/> array so tests are isolated and parallel-safe.
/// </summary>
public static class TestBoards
{
    /// <summary>
    /// Builds a 4x4 grid from exactly four rows of exactly four values.
    /// </summary>
    /// <param name="rows">The four rows, top to bottom.</param>
    /// <returns>A freshly allocated 4x4 grid.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="rows"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="rows"/> does not contain exactly four rows, has a null row,
    /// or a row does not contain exactly four columns.
    /// </exception>
    public static int[,] Grid(params int[][] rows)
    {
        if (rows is null)
        {
            throw new ArgumentNullException(nameof(rows));
        }

        if (rows.Length != 4)
        {
            throw new ArgumentException("Expected 4 rows.");
        }

        var grid = new int[4, 4];
        for (int r = 0; r < 4; r++)
        {
            if (rows[r] is null)
            {
                throw new ArgumentException("Row " + r + " must not be null.");
            }

            if (rows[r].Length != 4)
            {
                throw new ArgumentException("Row " + r + " must have exactly 4 columns.");
            }

            for (int c = 0; c < 4; c++)
            {
                grid[r, c] = rows[r][c];
            }
        }

        return grid;
    }

    /// <summary>
    /// Returns a fresh all-zero 4x4 grid.
    /// </summary>
    /// <returns>A newly allocated empty grid.</returns>
    public static int[,] Empty()
    {
        return new int[4, 4];
    }

    /// <summary>
    /// Returns a fresh all-zero 4x4 grid with a single non-zero value at the given cell.
    /// </summary>
    /// <param name="row">Row index, 0 through 3.</param>
    /// <param name="col">Column index, 0 through 3.</param>
    /// <param name="value">Value written to the cell.</param>
    /// <returns>A newly allocated grid.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="row"/> or <paramref name="col"/> is outside 0..3.
    /// </exception>
    public static int[,] WithCell(int row, int col, int value)
    {
        if (row < 0 || row > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(row));
        }

        if (col < 0 || col > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(col));
        }

        var grid = new int[4, 4];
        grid[row, col] = value;
        return grid;
    }

    /// <summary>
    /// Returns a full checkerboard with no orthogonally adjacent equal values (immovable in all
    /// four directions).
    /// </summary>
    /// <returns>A newly allocated grid.</returns>
    public static int[,] FullCheckerboard()
    {
        return Grid(
            [2, 4, 2, 4],
            [4, 2, 4, 2],
            [2, 4, 2, 4],
            [4, 2, 4, 2]);
    }

    /// <summary>
    /// Returns the architecture's asymmetric four-direction fixture:
    /// row0 [2,2,4,0], row1 [0,4,0,4], row2 [2,0,2,0], row3 [0,0,0,0].
    /// </summary>
    /// <returns>A newly allocated grid.</returns>
    public static int[,] AsymmetricFixture()
    {
        return Grid(
            [2, 2, 4, 0],
            [0, 4, 0, 4],
            [2, 0, 2, 0],
            [0, 0, 0, 0]);
    }

    /// <summary>
    /// Returns row0 [2,2,2,2] with all other rows zero.
    /// </summary>
    /// <returns>A newly allocated grid.</returns>
    public static int[,] SowRow_2222()
    {
        return Grid([2, 2, 2, 2], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    /// <summary>
    /// Returns row0 [4,2,2,0] with all other rows zero.
    /// </summary>
    /// <returns>A newly allocated grid.</returns>
    public static int[,] SowRow_4220()
    {
        return Grid([4, 2, 2, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    /// <summary>
    /// Returns row0 [2,2,4,0] with all other rows zero.
    /// </summary>
    /// <returns>A newly allocated grid.</returns>
    public static int[,] SowRow_2240()
    {
        return Grid([2, 2, 4, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    /// <summary>
    /// Returns row0 [2,0,2,2] with all other rows zero.
    /// </summary>
    /// <returns>A newly allocated grid.</returns>
    public static int[,] SowRow_2022()
    {
        return Grid([2, 0, 2, 2], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    /// <summary>
    /// Returns row0 [2,4,2,0] with all other rows zero.
    /// </summary>
    /// <returns>A newly allocated grid.</returns>
    public static int[,] SowRow_2420()
    {
        return Grid([2, 4, 2, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]);
    }
}
