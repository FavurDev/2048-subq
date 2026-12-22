namespace The2048.Core;

/// <summary>
/// Immutable description of one achievement: its unique name, a human-readable
/// description and the pure predicate that determines when it is unlocked.
/// </summary>
public sealed class AchievementDefinition
{
    /// <summary>
    /// Initializes a new achievement definition.
    /// </summary>
    /// <param name="name">Unique display name; also the key returned by <see cref="Achievements.Evaluate"/>.</param>
    /// <param name="description">Human-readable description shown for the achievement.</param>
    /// <param name="condition">
    /// Pure unlock predicate receiving the board, current score and move count. It must only read its inputs.
    /// </param>
    public AchievementDefinition(
        string name,
        string description,
        Func<int[,], int, int, bool> condition)
    {
        Name = name;
        Description = description;
        Condition = condition;
    }

    /// <summary>
    /// Gets the unique display name of the achievement.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the human-readable description of the achievement.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Gets the pure predicate that determines whether the achievement is unlocked.
    /// </summary>
    public Func<int[,], int, int, bool> Condition { get; }
}

/// <summary>
/// Ordered catalogue of the baseline achievements and the per-game set of unlocked names.
/// Instances are independent: each owns its own unlocked state and no static mutable state is used.
/// </summary>
public sealed class Achievements
{
    private readonly IReadOnlyList<AchievementDefinition> definitions;
    private readonly HashSet<string> unlocked;

    /// <summary>
    /// Initializes a fresh achievements catalogue with no achievement unlocked.
    /// </summary>
    public Achievements()
    {
        definitions = Array.AsReadOnly(BuildDefinitions());
        unlocked = new HashSet<string>(StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets the ordered, read-only catalogue of achievement definitions.
    /// </summary>
    public IReadOnlyList<AchievementDefinition> Definitions => definitions;

    /// <summary>
    /// Evaluates every not-yet-unlocked definition against the supplied game state, marks newly
    /// satisfied definitions as unlocked, and returns their names in definition order.
    /// </summary>
    /// <param name="board">The current board. Must not be null; it is only read.</param>
    /// <param name="score">The current score.</param>
    /// <param name="moveCount">The number of moves completed so far.</param>
    /// <returns>
    /// The names of achievements unlocked by this call, in definition order. Never null; empty when
    /// nothing new is unlocked. Names already unlocked are never returned again.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="board"/> is null, before any achievement state changes.
    /// </exception>
    public IReadOnlyList<string> Evaluate(int[,] board, int score, int moveCount)
    {
        if (board is null)
        {
            throw new ArgumentNullException(nameof(board));
        }

        List<string> newlyUnlocked = new List<string>();
        foreach (AchievementDefinition definition in definitions)
        {
            if (unlocked.Contains(definition.Name))
            {
                continue;
            }

            if (definition.Condition(board, score, moveCount))
            {
                unlocked.Add(definition.Name);
                newlyUnlocked.Add(definition.Name);
            }
        }

        return newlyUnlocked;
    }

    /// <summary>
    /// Reports whether the named achievement is currently unlocked.
    /// </summary>
    /// <param name="name">The achievement name, matched ordinally and case-sensitively.</param>
    /// <returns><see langword="true"/> when the name is unlocked; otherwise <see langword="false"/>.</returns>
    public bool IsUnlocked(string name)
    {
        return unlocked.Contains(name);
    }

    /// <summary>
    /// Clears all unlocked achievements so the catalogue can be reported again for a new game.
    /// </summary>
    public void Reset()
    {
        unlocked.Clear();
    }

    private static AchievementDefinition[] BuildDefinitions()
    {
        return new[]
        {
            new AchievementDefinition(
                "First Merge",
                "Merge two tiles to create a 4.",
                (board, _, _) => HasTileAtLeast(board, 4)),
            new AchievementDefinition(
                "Octet",
                "Create an 8 tile.",
                (board, _, _) => HasTileAtLeast(board, 8)),
            new AchievementDefinition(
                "Sweet Sixteen",
                "Create a 16 tile.",
                (board, _, _) => HasTileAtLeast(board, 16)),
            new AchievementDefinition(
                "Thirty-Two",
                "Create a 32 tile.",
                (board, _, _) => HasTileAtLeast(board, 32)),
            new AchievementDefinition(
                "Sixty-Four",
                "Create a 64 tile.",
                (board, _, _) => HasTileAtLeast(board, 64)),
            new AchievementDefinition(
                "Triple Digits",
                "Reach a score of 100.",
                (_, score, _) => score >= 100),
            new AchievementDefinition(
                "Four Figures",
                "Reach a score of 1000.",
                (_, score, _) => score >= 1000),
            new AchievementDefinition(
                "High Roller",
                "Reach a score of 5000.",
                (_, score, _) => score >= 5000),
            new AchievementDefinition(
                "Marathon",
                "Complete 100 moves.",
                (_, _, moveCount) => moveCount >= 100),
            new AchievementDefinition(
                "Packed House",
                "Fill every cell of the board.",
                (board, _, _) => HasNoEmptyCell(board)),
            new AchievementDefinition(
                "Cornerstone",
                "Park a 64 or higher tile in a corner.",
                (board, _, _) => HasCornerTileAtLeast(board, 64)),
            new AchievementDefinition(
                "Twin Peaks",
                "Have two tiles of 32 or higher on the board at once.",
                (board, _, _) => HasAtLeastTilesAtLeast(board, 32, 2)),
        };
    }

    private static bool HasTileAtLeast(int[,] board, int threshold)
    {
        int rows = board.GetLength(0);
        int cols = board.GetLength(1);
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                if (board[row, col] >= threshold)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasNoEmptyCell(int[,] board)
    {
        int rows = board.GetLength(0);
        int cols = board.GetLength(1);
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                if (board[row, col] == 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool HasCornerTileAtLeast(int[,] board, int threshold)
    {
        int rows = board.GetLength(0);
        int cols = board.GetLength(1);
        int[] rowIndices = { 0, rows - 1 };
        int[] colIndices = { 0, cols - 1 };
        foreach (int rowIndex in rowIndices)
        {
            foreach (int colIndex in colIndices)
            {
                if (board[rowIndex, colIndex] >= threshold)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasAtLeastTilesAtLeast(int[,] board, int threshold, int requiredCount)
    {
        int count = 0;
        int rows = board.GetLength(0);
        int cols = board.GetLength(1);
        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                if (board[row, col] >= threshold)
                {
                    count = count + 1;
                    if (count >= requiredCount)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }
}