namespace The2048.Core;

/// <summary>
/// Immutable carrier for one prior game state: a deep-copied board grid and the score at the time
/// the snapshot was pushed onto <see cref="History"/>.
/// </summary>
/// <param name="Board">The preserved grid; always a deep copy owned by the snapshot.</param>
/// <param name="Score">The score at the moment the snapshot was pushed.</param>
/// <remarks>
/// This is a <see langword="readonly"/> record struct: the compiler-generated equality compares
/// <see cref="Board"/> by reference, not by cell values.
/// </remarks>
public readonly record struct HistorySnapshot(int[,] Board, int Score);

/// <summary>
/// Unbounded LIFO undo stack of deep-copied <see cref="HistorySnapshot"/> values.
/// </summary>
/// <remarks>
/// Every <c>int[,]</c> crossing the <see cref="History"/> boundary in either direction is a fresh
/// deep copy, so callers can freely mutate the arrays they push or receive back without affecting
/// stored history. <see cref="Undo"/> on an empty history returns <see langword="null"/> and never
/// throws. The stack has no size limit.
/// </remarks>
public sealed class History
{
    private readonly Stack<HistorySnapshot> _snapshots = new();

    /// <summary>
    /// Gets the number of snapshots currently stored in the history.
    /// </summary>
    /// <remarks>0 when the history is empty; increments on <see cref="Push"/> and decrements on a successful <see cref="Undo"/>.</remarks>
    public int Count => _snapshots.Count;

    /// <summary>
    /// Stores a deep-copied snapshot of <paramref name="board"/> and <paramref name="score"/>.
    /// </summary>
    /// <param name="board">The grid to preserve. The caller's array is copied and never stored by reference.</param>
    /// <param name="score">The score to preserve verbatim.</param>
    /// <remarks>The array passed as <paramref name="board"/> is never modified.</remarks>
    /// <exception cref="NullReferenceException">
    /// Thrown if <paramref name="board"/> is null; the stack is left unchanged.
    /// </exception>
    public void Push(int[,] board, int score)
    {
        // Copy before touching the stack so the stored grid never aliases the caller's array.
        var copiedBoard = CopyBoard(board);
        _snapshots.Push(new HistorySnapshot(copiedBoard, score));
    }

    /// <summary>
    /// Removes and returns the most recently pushed snapshot as an isolated deep copy.
    /// </summary>
    /// <returns>
    /// A <see cref="HistorySnapshot"/> containing a fresh deep copy of the stored board and the stored
    /// score, or <see langword="null"/> when the history is empty.
    /// </returns>
    /// <remarks>
    /// This method never throws when the history is empty and leaves state unchanged.
    /// Mutating the returned board does not affect any stored snapshot.
    /// </remarks>
    public HistorySnapshot? Undo()
    {
        // Guard before Pop: Stack<T>.Pop() throws InvalidOperationException on an empty stack.
        if (_snapshots.Count == 0)
        {
            return null;
        }

        var stored = _snapshots.Pop();
        var restoredBoard = CopyBoard(stored.Board);
        return new HistorySnapshot(restoredBoard, stored.Score);
    }

    /// <summary>
    /// Discards every stored snapshot. The history remains usable afterwards.
    /// </summary>
    /// <remarks>Clearing an already empty history is a no-op that does not throw.</remarks>
    public void Clear()
    {
        _snapshots.Clear();
    }

    /// <summary>
    /// Creates an independent deep copy of a two-dimensional grid.
    /// </summary>
    /// <param name="source">The grid to copy. Must not be null.</param>
    /// <returns>A new array with the same dimensions and cell values as <paramref name="source"/>.</returns>
    /// <remarks>Dimensions are read from <paramref name="source"/>; the helper makes no 4x4 assumption.</remarks>
    /// <exception cref="NullReferenceException">Thrown if <paramref name="source"/> is null.</exception>
    private static int[,] CopyBoard(int[,] source)
    {
        var rows = source.GetLength(0);
        var columns = source.GetLength(1);
        var copy = new int[rows, columns];

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                copy[row, column] = source[row, column];
            }
        }

        return copy;
    }
}
