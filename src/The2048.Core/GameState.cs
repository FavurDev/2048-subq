namespace The2048.Core;

/// <summary>
/// Single owner and orchestrator of composite game state: board, score, history, achievements,
/// twist and random source. <see cref="StartNewGame"/>, <see cref="Move"/> and <see cref="Undo"/>
/// change game state, and <see cref="Move"/>/<see cref="Undo"/> each follow a fixed, deterministic
/// order. <see cref="PersistHighScore"/> raises and saves the high score.
/// </summary>
/// <remarks>
/// An illegal move (or a move while the game is over) returns <see langword="false"/> before any
/// side effect: no history push, no score change, no spawn, no twist hook, no achievement
/// evaluation and no random draw. An undo with empty history likewise returns
/// <see langword="false"/> without changing state.
/// </remarks>
public sealed class GameState
{
    /// <summary>
    /// The number of tiles spawned when a new game starts.
    /// </summary>
    public const int InitialTileCount = 2;

    /// <summary>
    /// Initializes a new game state with its owned services, loads the persisted high score and
    /// optionally starts a new game.
    /// </summary>
    /// <param name="highScorePath">
    /// High-score file path, or <see langword="null"/> to use <see cref="Score.DefaultHighScorePath"/>.
    /// </param>
    /// <param name="random">
    /// Random source, or <see langword="null"/> to use a new <see cref="SystemRandomSource"/>.
    /// </param>
    /// <param name="twist">
    /// Twist implementation, or <see langword="null"/> to use <see cref="TwistFactory.CreateDefault"/>.
    /// </param>
    /// <param name="startNewGame">
    /// <see langword="true"/> to start a new game (spawning the initial tiles) immediately;
    /// <see langword="false"/> to leave the board empty and consume no randomness.
    /// </param>
    public GameState(
        string? highScorePath = null,
        IRandomSource? random = null,
        ITwist? twist = null,
        bool startNewGame = true)
    {
        Board = new Board();
        Score = new Score(highScorePath);
        History = new History();
        Achievements = new Achievements();
        Random = random ?? new SystemRandomSource();
        Twist = twist ?? TwistFactory.CreateDefault();
        MoveCount = 0;
        IsGameOver = false;
        LastUnlockedAchievements = Array.Empty<string>();
        LastMoveResult = null;

        Score.LoadHighScore(HighScorePath);

        if (startNewGame)
        {
            StartNewGame();
        }
    }

    /// <summary>
    /// Gets the owned 4x4 board.
    /// </summary>
    public Board Board { get; }

    /// <summary>
    /// Gets the owned score and high-score service.
    /// </summary>
    public Score Score { get; }

    /// <summary>
    /// Gets the owned undo history.
    /// </summary>
    public History History { get; }

    /// <summary>
    /// Gets the owned achievements catalogue and unlock state.
    /// </summary>
    public Achievements Achievements { get; }

    /// <summary>
    /// Gets the active twist implementation.
    /// </summary>
    public ITwist Twist { get; }

    /// <summary>
    /// Gets the injected random source.
    /// </summary>
    public IRandomSource Random { get; }

    /// <summary>
    /// Gets the number of legal moves completed since the last <see cref="StartNewGame"/>.
    /// </summary>
    public int MoveCount { get; private set; }

    /// <summary>
    /// Gets the current in-game score.
    /// </summary>
    public int CurrentScore => Score.CurrentScore;

    /// <summary>
    /// Gets the best score recorded so far.
    /// </summary>
    public int HighScore => Score.HighScore;

    /// <summary>
    /// Gets the high-score file path.
    /// </summary>
    public string HighScorePath => Score.HighScorePath;

    /// <summary>
    /// Gets a value indicating whether no move is possible any more.
    /// Recomputed after a new game, every legal move and every successful undo.
    /// </summary>
    public bool IsGameOver { get; private set; }

    /// <summary>
    /// Gets the achievements newly unlocked by the last legal move. Empty after a new game or a
    /// successful undo; an illegal move leaves it unchanged. Never null.
    /// </summary>
    public IReadOnlyList<string> LastUnlockedAchievements { get; private set; }

    /// <summary>
    /// Gets the final result of the last legal move, or <see langword="null"/> after a new game or
    /// a successful undo. An illegal move leaves it unchanged.
    /// </summary>
    public MoveResult? LastMoveResult { get; private set; }

    /// <summary>
    /// Starts a new game: resets the board, current score, history, achievements, move count and
    /// last results, notifies the twist, spawns <see cref="InitialTileCount"/> tiles through the
    /// twist's spawn hook and recomputes game-over. The high score and its file are preserved.
    /// </summary>
    public void StartNewGame()
    {
        Board.Clear();
        Score.ResetCurrent();
        History.Clear();
        Achievements.Reset();
        MoveCount = 0;
        LastUnlockedAchievements = Array.Empty<string>();
        LastMoveResult = null;

        TwistContext startContext = CreateTwistContext(lastDirection: null, lastMove: null);
        Twist.OnGameStart(startContext);

        for (int i = 0; i < InitialTileCount; i++)
        {
            TwistContext spawnContext = CreateTwistContext(lastDirection: null, lastMove: null);
            Board.SpawnTile(Random, proposedValue => Twist.ModifySpawnValue(spawnContext, proposedValue));
        }

        IsGameOver = Rules.IsGameOver(Board);
    }

    /// <summary>
    /// Applies one move in the given direction through the fixed pipeline: game-over guard, pure
    /// slide, no-op early return, history push, board apply, twist score hook, score add, spawn
    /// with twist value hook, move-count increment, twist post-move hook, achievement evaluation,
    /// high-score update, game-over recompute and result publication.
    /// </summary>
    /// <param name="direction">Direction to slide.</param>
    /// <returns>
    /// <see langword="true"/> when the move changed the board and was applied; <see langword="false"/>
    /// when the game is over or the move does not change the board (with no state change and no
    /// random draw).
    /// </returns>
    /// <exception cref="ArgumentException">Thrown by <see cref="Board.Slide"/> for an undefined direction.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown by <see cref="Score.Add"/> when a twist's <see cref="ITwist.ModifyScoreDelta"/>
    /// returns a negative delta.
    /// </exception>
    public bool Move(Direction direction)
    {
        // Step 1: game-over guard before any work.
        if (IsGameOver)
        {
            return false;
        }

        // Step 2: pure slide; does not mutate the board or draw randomness.
        MoveResult slide = Board.Slide(direction);

        // Step 3: illegal move returns before any side effect (failure class c / ERR-004).
        if (!slide.BoardChanged)
        {
            return false;
        }

        // Step 4: preserve the pre-move board and score.
        History.Push(Board.Grid, CurrentScore);

        // Step 5: apply the slid grid.
        Board.Apply(slide.NewGrid);

        // Step 6: let the twist adjust the score delta, then apply it.
        TwistContext scoreContext = CreateTwistContext(lastDirection: direction, lastMove: slide);
        int delta = Twist.ModifyScoreDelta(scoreContext, slide.ScoreDelta);
        Score.Add(delta);

        // Step 7: spawn one tile, letting the twist adjust the rolled value.
        TwistContext spawnContext = CreateTwistContext(lastDirection: direction, lastMove: slide);
        TileSpawn? spawn = Board.SpawnTile(
            Random,
            proposedValue => Twist.ModifySpawnValue(spawnContext, proposedValue));

        // Step 8: count the completed legal move.
        MoveCount++;

        // Step 9: notify the twist with the post-spawn state.
        MoveResult postSpawnResult = new MoveResult(
            Board.Grid,
            delta,
            slide.BoardChanged,
            slide.Merges,
            spawn);
        TwistContext afterMoveContext = CreateTwistContext(lastDirection: direction, lastMove: postSpawnResult);
        Twist.OnAfterMove(afterMoveContext);

        // Step 10: evaluate achievements against the final board, score and move count.
        LastUnlockedAchievements = Achievements.Evaluate(Board.Grid, CurrentScore, MoveCount);

        // Step 11: raise and persist the high score if the current score beats it.
        Score.TryUpdateHighScore();

        // Step 12: recompute game-over.
        IsGameOver = Rules.IsGameOver(Board);

        // Step 13: publish the final result, built from the board as it stands after OnAfterMove.
        LastMoveResult = new MoveResult(
            Board.Grid,
            delta,
            slide.BoardChanged,
            slide.Merges,
            spawn);
        return true;
    }

    /// <summary>
    /// Reverts the most recent legal move: restores the exact prior board and current score,
    /// decrements the move count when greater than zero, clears last results, notifies the twist,
    /// recomputes game-over and returns <see langword="true"/>.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when a snapshot was restored; <see langword="false"/> when the
    /// history is empty (no state change, no twist hook, no random draw).
    /// </returns>
    /// <remarks>
    /// The high score and the set of unlocked achievements are deliberately not reverted.
    /// </remarks>
    public bool Undo()
    {
        HistorySnapshot? snapshot = History.Undo();
        if (snapshot is null)
        {
            return false;
        }

        Board.Apply(snapshot.Value.Board);
        Score.RestoreCurrent(snapshot.Value.Score);

        // Guard against a negative count when a snapshot exists while MoveCount is already 0.
        if (MoveCount > 0)
        {
            MoveCount--;
        }

        LastUnlockedAchievements = Array.Empty<string>();
        LastMoveResult = null;

        TwistContext undoContext = CreateTwistContext(lastDirection: null, lastMove: null);
        Twist.OnUndo(undoContext);

        IsGameOver = Rules.IsGameOver(Board);
        return true;
    }

    /// <summary>
    /// Raises the high score to the current score if it is higher and then always saves the high
    /// score atomically to <see cref="HighScorePath"/>. File errors are absorbed by <see cref="Score"/>.
    /// </summary>
    public void PersistHighScore()
    {
        Score.TryUpdateHighScore();
        Score.SaveHighScore();
    }

    /// <summary>
    /// Creates a fresh per-call context snapshot from the current state.
    /// </summary>
    /// <param name="lastDirection">Direction of the move in progress, or null.</param>
    /// <param name="lastMove">Move result for the move in progress, or null.</param>
    /// <returns>A new <see cref="TwistContext"/>.</returns>
    private TwistContext CreateTwistContext(Direction? lastDirection, MoveResult? lastMove)
    {
        return new TwistContext(Board, Score, Random, MoveCount, lastDirection, lastMove);
    }
}
