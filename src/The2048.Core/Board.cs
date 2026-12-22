namespace The2048.Core;

/// <summary>
/// A validated 4x4 sliding-tile board. Every reader returns a deep copy so callers can never
/// mutate internal storage. <see cref="Slide"/> is pure and never mutates the board.
/// </summary>
public sealed class Board
{
    /// <summary>
    /// The fixed board dimension (4 rows by 4 columns).
    /// </summary>
    public const int Size = 4;

    private const string InvalidSizeMessage = "Board must be 4x4.";
    private const string InvalidValueMessage = "Tile values must be zero or a power of two of at least 2.";

    private readonly int[,] _grid;

    /// <summary>
    /// Initializes an empty 4x4 board.
    /// </summary>
    public Board()
    {
        _grid = new int[Size, Size];
    }

    /// <summary>
    /// Initializes a board as a deep copy of the supplied 4x4 grid.
    /// </summary>
    /// <param name="initialGrid">A 4x4 grid whose cells are zero or powers of two of at least 2.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="initialGrid"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="initialGrid"/> is not 4x4 or contains a negative,
    /// one, or non-power-of-two tile value.
    /// </exception>
    public Board(int[,] initialGrid)
    {
        ValidateGrid(initialGrid);

        var copy = new int[Size, Size];
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                copy[row, col] = initialGrid[row, col];
            }
        }

        _grid = copy;
    }

    /// <summary>
    /// Gets a deep copy of the current grid.
    /// </summary>
    public int[,] Grid => CopyGrid();

    /// <summary>
    /// Gets a read-only cell value at the given coordinates.
    /// </summary>
    /// <param name="row">Row index, 0 through 3.</param>
    /// <param name="col">Column index, 0 through 3.</param>
    /// <returns>The cell value.</returns>
    public int this[int row, int col] => _grid[row, col];

    /// <summary>
    /// Returns a deep copy of the current grid.
    /// </summary>
    /// <returns>A newly allocated 4x4 array with the board's current values.</returns>
    public int[,] Snapshot()
    {
        return CopyGrid();
    }

    /// <summary>
    /// Creates an independent board with the same cell values.
    /// </summary>
    /// <returns>A new <see cref="Board"/> equal to this one; mutating it never affects this board.</returns>
    public Board Clone()
    {
        int[,] gridCopy = CopyGrid();
        return new Board(gridCopy);
    }

    /// <summary>
    /// Empties every cell of the board.
    /// </summary>
    public void Clear()
    {
        Array.Clear(_grid, 0, _grid.Length);
    }

    /// <summary>
    /// Computes a pure slide-and-merge in the given direction with at most one merge per tile.
    /// The board itself is never modified.
    /// </summary>
    /// <param name="direction">Direction to slide.</param>
    /// <returns>
    /// The deep-copied result grid, score delta, change flag and every merge event in line and
    /// target-slot order. <see cref="MoveResult.SpawnedTileInfo"/> is always null.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="direction"/> is not a defined value.</exception>
    public MoveResult Slide(Direction direction)
    {
        EnsureDirectionIsDefined(direction);

        var newGrid = new int[Size, Size];
        var merges = new List<MergeEvent>();
        var scoreDelta = 0;

        for (int lineIndex = 0; lineIndex < Size; lineIndex++)
        {
            // Collect the non-zero values of this line in scan order from the destination edge,
            // which removes gaps before merging begins.
            var values = new List<int>(Size);
            for (int step = 0; step < Size; step++)
            {
                (int row, int col) = GetLineCell(direction, lineIndex, step);
                int value = _grid[row, col];
                if (value != 0)
                {
                    values.Add(value);
                }
            }

            int sourceIndex = 0;
            int targetSlot = 0;
            while (sourceIndex < values.Count)
            {
                if (sourceIndex + 1 < values.Count && values[sourceIndex] == values[sourceIndex + 1])
                {
                    int mergedValue = values[sourceIndex] * 2;
                    (int targetRow, int targetCol) = GetLineCell(direction, lineIndex, targetSlot);
                    newGrid[targetRow, targetCol] = mergedValue;
                    scoreDelta += mergedValue;
                    merges.Add(new MergeEvent(targetRow, targetCol, mergedValue));

                    // Advance by 2 so a merged tile can never merge again in the same move.
                    sourceIndex += 2;
                }
                else
                {
                    (int targetRow, int targetCol) = GetLineCell(direction, lineIndex, targetSlot);
                    newGrid[targetRow, targetCol] = values[sourceIndex];
                    sourceIndex += 1;
                }

                targetSlot++;
            }

            // Remaining slots in newGrid stay zero from initialization.
        }

        bool boardChanged = false;
        for (int row = 0; row < Size && !boardChanged; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                if (_grid[row, col] != newGrid[row, col])
                {
                    boardChanged = true;
                    break;
                }
            }
        }

        IReadOnlyList<MergeEvent> mergesResult =
            merges.Count == 0 ? Array.Empty<MergeEvent>() : merges.ToArray();

        return new MoveResult(newGrid, scoreDelta, boardChanged, mergesResult, null);
    }

    /// <summary>
    /// Spawns one tile on a uniformly chosen empty cell with a 90/10 split between 2 and 4,
    /// drawing the cell index first and the value roll second.
    /// </summary>
    /// <param name="rng">Random source; must not be null.</param>
    /// <param name="adjustSpawnValue">
    /// Optional transform applied to the rolled value (2 or 4) before writing. Its return value is
    /// written without re-validation and must be zero or a power of two of at least 2.
    /// </param>
    /// <returns>
    /// The spawned tile information, or null when the board has no empty cell (in which case the
    /// random source is not called at all).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="rng"/> is null.</exception>
    public TileSpawn? SpawnTile(IRandomSource rng, Func<int, int>? adjustSpawnValue = null)
    {
        if (rng is null)
        {
            throw new ArgumentNullException(nameof(rng));
        }

        var emptyCells = new List<(int Row, int Col)>();
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                if (_grid[row, col] == 0)
                {
                    emptyCells.Add((row, col));
                }
            }
        }

        if (emptyCells.Count == 0)
        {
            return null;
        }

        int cellIndex = rng.Next(0, emptyCells.Count);
        (int targetRow, int targetCol) = emptyCells[cellIndex];

        int roll = rng.Next(0, 100);
        int value = roll < 90 ? 2 : 4;

        if (adjustSpawnValue is not null)
        {
            value = adjustSpawnValue(value);
        }

        _grid[targetRow, targetCol] = value;
        return new TileSpawn(targetRow, targetCol, value);
    }

    /// <summary>
    /// Determines whether every cell of the board is empty.
    /// </summary>
    /// <returns>True when all cells are zero; otherwise false.</returns>
    public bool IsEmpty()
    {
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                if (_grid[row, col] != 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Determines whether the board contains at least one empty cell.
    /// </summary>
    /// <returns>True when at least one cell is zero; otherwise false.</returns>
    public bool HasEmptyCell()
    {
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                if (_grid[row, col] == 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Enumerates every orthogonally adjacent equal-valued pair, anchored at the scanned cell
    /// (right neighbour checked before the down neighbour, row-major order). Zero cells are never reported.
    /// </summary>
    /// <returns>A list of (Row, Col, Value) triples for every possible merge.</returns>
    public IReadOnlyList<(int Row, int Col, int Value)> PossibleMerges()
    {
        var results = new List<(int Row, int Col, int Value)>();
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                int value = _grid[row, col];
                if (value == 0)
                {
                    continue;
                }

                if (col + 1 < Size && _grid[row, col + 1] == value)
                {
                    results.Add((row, col, value));
                }

                if (row + 1 < Size && _grid[row + 1, col] == value)
                {
                    results.Add((row, col, value));
                }
            }
        }

        return results;
    }

    /// <summary>
    /// Writes a single validated value to the given cell.
    /// </summary>
    /// <param name="row">Row index, 0 through 3.</param>
    /// <param name="col">Column index, 0 through 3.</param>
    /// <param name="value">New cell value: zero or a power of two of at least 2.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is not a valid tile value.</exception>
    internal void SetCell(int row, int col, int value)
    {
        ValidateValue(value);
        _grid[row, col] = value;
    }

    /// <summary>
    /// Replaces the whole grid with a validated deep copy of the supplied 4x4 grid.
    /// </summary>
    /// <param name="grid">Source grid; must be a valid 4x4 tile grid.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="grid"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="grid"/> is not 4x4 or holds an invalid tile value.</exception>
    internal void Apply(int[,] grid)
    {
        ValidateGrid(grid);
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                _grid[row, col] = grid[row, col];
            }
        }
    }

    private static void ValidateGrid(int[,] grid)
    {
        if (grid is null)
        {
            throw new ArgumentNullException(nameof(grid));
        }

        if (grid.GetLength(0) != Size || grid.GetLength(1) != Size)
        {
            // Message only (no parameter-name suffix): callers assert exact message equality.
            throw new ArgumentException(InvalidSizeMessage);
        }

        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                ValidateValue(grid[row, col]);
            }
        }
    }

    private static void ValidateValue(int value)
    {
        if (value == 0)
        {
            return;
        }

        if (value < 2 || (value & (value - 1)) != 0)
        {
            throw new ArgumentException(InvalidValueMessage);
        }
    }

    private static void EnsureDirectionIsDefined(Direction direction)
    {
        if (direction != Direction.Up &&
            direction != Direction.Down &&
            direction != Direction.Left &&
            direction != Direction.Right)
        {
            throw new ArgumentException("Unknown direction.");
        }
    }

    private static (int Row, int Col) GetLineCell(Direction direction, int lineIndex, int step)
    {
        switch (direction)
        {
            case Direction.Up:
                return (step, lineIndex);
            case Direction.Down:
                return (Size - 1 - step, lineIndex);
            case Direction.Left:
                return (lineIndex, step);
            case Direction.Right:
                return (lineIndex, Size - 1 - step);
            default:
                throw new ArgumentException("Unknown direction.");
        }
    }

    private int[,] CopyGrid()
    {
        var copy = new int[Size, Size];
        for (int row = 0; row < Size; row++)
        {
            for (int col = 0; col < Size; col++)
            {
                copy[row, col] = _grid[row, col];
            }
        }

        return copy;
    }
}
