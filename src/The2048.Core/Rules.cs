namespace The2048.Core;

/// <summary>
/// Stateless, GUI-free predicates over a 4x4 board: move legality, game-over detection and the
/// building-block checks for empty cells and possible merges. Every method is pure: it validates
/// its input, never mutates the supplied grid or board, and has no clock, randomness, logging or I/O.
/// </summary>
public static class Rules
{
    private const string InvalidSizeMessage = "Board must be 4x4.";

    /// <summary>
    /// Determines whether sliding the supplied grid in the given direction would change it.
    /// The supplied grid is never mutated.
    /// </summary>
    /// <param name="board">A 4x4 grid whose cells are zero or powers of two of at least 2.</param>
    /// <param name="direction">Direction to slide.</param>
    /// <returns>True when the slide would change at least one cell; otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="board"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="board"/> is not 4x4, contains an invalid tile value,
    /// or <paramref name="direction"/> is not a defined direction.
    /// </exception>
    public static bool IsLegalMove(int[,] board, Direction direction)
    {
        ValidateGrid(board);
        return new Board(board).Slide(direction).BoardChanged;
    }

    /// <summary>
    /// Determines whether sliding the supplied board in the given direction would change it.
    /// The supplied board is never mutated.
    /// </summary>
    /// <param name="board">The board to inspect; must not be null.</param>
    /// <param name="direction">Direction to slide.</param>
    /// <returns>True when the slide would change at least one cell; otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="board"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="direction"/> is not a defined direction.</exception>
    public static bool IsLegalMove(Board board, Direction direction)
    {
        if (board is null)
        {
            throw new ArgumentNullException(nameof(board));
        }

        return board.Slide(direction).BoardChanged;
    }

    /// <summary>
    /// Determines whether the supplied grid is in a game-over state: it has no empty cell and no
    /// two orthogonally adjacent cells with the same non-zero value. The supplied grid is never mutated.
    /// </summary>
    /// <param name="board">A 4x4 grid to inspect.</param>
    /// <returns>True when no empty cell and no possible merge remain; otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="board"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="board"/> is not 4x4.</exception>
    public static bool IsGameOver(int[,] board)
    {
        ValidateGrid(board);
        return !HasEmptyCell(board) && !HasPossibleMerge(board);
    }

    /// <summary>
    /// Determines whether the supplied board is in a game-over state: it has no empty cell and no
    /// two orthogonally adjacent cells with the same non-zero value. The board is never mutated.
    /// </summary>
    /// <param name="board">The board to inspect; must not be null.</param>
    /// <returns>True when no empty cell and no possible merge remain; otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="board"/> is null.</exception>
    public static bool IsGameOver(Board board)
    {
        if (board is null)
        {
            throw new ArgumentNullException(nameof(board));
        }

        return IsGameOver(board.Grid);
    }

    /// <summary>
    /// Determines whether the supplied grid contains at least one empty (zero) cell.
    /// The supplied grid is never mutated.
    /// </summary>
    /// <param name="board">A 4x4 grid to inspect.</param>
    /// <returns>True when at least one cell is zero; otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="board"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="board"/> is not 4x4.</exception>
    public static bool HasEmptyCell(int[,] board)
    {
        ValidateGrid(board);

        for (int row = 0; row < Board.Size; row++)
        {
            for (int col = 0; col < Board.Size; col++)
            {
                if (board[row, col] == 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Determines whether the supplied grid contains two orthogonally adjacent cells with the same
    /// non-zero value (so a merge is possible in some direction). Zero cells are never considered
    /// a possible merge. The supplied grid is never mutated.
    /// </summary>
    /// <param name="board">A 4x4 grid to inspect.</param>
    /// <returns>True when an orthogonally adjacent equal non-zero pair exists; otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="board"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="board"/> is not 4x4.</exception>
    public static bool HasPossibleMerge(int[,] board)
    {
        ValidateGrid(board);

        for (int row = 0; row < Board.Size; row++)
        {
            for (int col = 0; col < Board.Size; col++)
            {
                int value = board[row, col];
                if (value == 0)
                {
                    continue;
                }

                if (col + 1 < Board.Size && board[row, col + 1] == value)
                {
                    return true;
                }

                if (row + 1 < Board.Size && board[row + 1, col] == value)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void ValidateGrid(int[,] board)
    {
        if (board is null)
        {
            throw new ArgumentNullException(nameof(board));
        }

        if (board.GetLength(0) != Board.Size || board.GetLength(1) != Board.Size)
        {
            // Message only (no parameter-name suffix): callers assert exact message equality.
            throw new ArgumentException(InvalidSizeMessage);
        }
    }
}
