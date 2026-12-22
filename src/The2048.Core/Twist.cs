using System.Globalization;

namespace The2048.Core;

/// <summary>
/// Read-only per-call snapshot of the game state handed to every <see cref="ITwist"/> hook.
/// It exposes the live <see cref="Board"/>, <see cref="Score"/> and <see cref="IRandomSource"/>
/// plus the move counters for the current hook invocation. No reference to the orchestrator is held.
/// </summary>
/// <remarks>
/// A fresh context is created for each hook call so <see cref="MoveCount"/>,
/// <see cref="LastDirection"/> and <see cref="LastMove"/> are accurate for that call.
/// </remarks>
public sealed class TwistContext
{
    /// <summary>
    /// Initializes a new context snapshot for one hook invocation.
    /// </summary>
    /// <param name="board">The live board at the time of the hook call.</param>
    /// <param name="score">The live score and high-score service.</param>
    /// <param name="random">The game's injected random source.</param>
    /// <param name="moveCount">Number of moves completed at the time of the hook call.</param>
    /// <param name="lastDirection">Direction of the move in progress, or null on game start and undo.</param>
    /// <param name="lastMove">Slide or post-spawn result for the move in progress, or null on game start and undo.</param>
    public TwistContext(
        Board board,
        Score score,
        IRandomSource random,
        int moveCount,
        Direction? lastDirection = null,
        MoveResult? lastMove = null)
    {
        Board = board;
        Score = score;
        Random = random;
        MoveCount = moveCount;
        LastDirection = lastDirection;
        LastMove = lastMove;
    }

    /// <summary>
    /// Gets the live 4x4 board.
    /// </summary>
    public Board Board { get; }

    /// <summary>
    /// Gets the live score and high-score service.
    /// </summary>
    public Score Score { get; }

    /// <summary>
    /// Gets the game's injected random source.
    /// </summary>
    public IRandomSource Random { get; }

    /// <summary>
    /// Gets the number of moves completed at the time of this hook call. It is 0 on game start,
    /// the pre-increment count for the score and spawn hooks, the incremented count for the
    /// post-move hook and the decremented count for the undo hook.
    /// </summary>
    public int MoveCount { get; }

    /// <summary>
    /// Gets the direction of the move in progress, or null on game start and undo.
    /// </summary>
    public Direction? LastDirection { get; }

    /// <summary>
    /// Gets the slide result for the score and spawn hooks, the post-spawn result for the
    /// post-move hook, or null on game start and undo.
    /// </summary>
    public MoveResult? LastMove { get; }
}

/// <summary>
/// Immutable HUD identity snapshot describing a twist's display name, status text and progress.
/// </summary>
/// <param name="Id">Stable twist identifier.</param>
/// <param name="DisplayName">Short name shown in the HUD.</param>
/// <param name="StatusText">Human-readable status text.</param>
/// <param name="Progress">Progress counter for the HUD indicator.</param>
/// <param name="Goal">Goal or cap for the progress indicator; 0 when not applicable.</param>
public sealed record TwistHudState(
    string Id,
    string DisplayName,
    string StatusText,
    int Progress,
    int Goal);

/// <summary>
/// Extension point for the creative twist layered on top of the core 2048 rules.
/// </summary>
/// <remarks>
/// Implementations must be deterministic: they must not use wall-clock time, ambient randomness
/// or GUIDs, and must read only the supplied <see cref="TwistContext"/>.
/// <see cref="ModifySpawnValue"/> must return a positive power of two (2 or 4 unless a documented
/// special tile value is defined); <see cref="ModifyScoreDelta"/> must return a value of 0 or
/// greater; <see cref="GetHudState"/> must never return null.
/// </remarks>
public interface ITwist
{
    /// <summary>
    /// Gets the stable twist identifier.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Gets the short display name of the twist.
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// Gets the human-readable description of the twist's mechanic.
    /// </summary>
    string Description { get; }

    /// <summary>
    /// Called after a new game has been reset and before the initial tiles are spawned.
    /// </summary>
    /// <param name="context">The clean game context for the new game.</param>
    void OnGameStart(TwistContext context);

    /// <summary>
    /// Transforms the proposed value (2 or 4) of a tile about to be spawned.
    /// </summary>
    /// <param name="context">The context for the spawn.</param>
    /// <param name="proposedValue">The rolled value (2 or 4) before modification.</param>
    /// <returns>The value to write to the board; must be a positive power of two.</returns>
    int ModifySpawnValue(TwistContext context, int proposedValue);

    /// <summary>
    /// Transforms the score delta produced by a slide before it is added to the score.
    /// </summary>
    /// <param name="context">The context for the move (before the move count is incremented).</param>
    /// <param name="proposedDelta">The sum of merged tile values before modification.</param>
    /// <returns>The delta to add to the score; must be 0 or greater.</returns>
    int ModifyScoreDelta(TwistContext context, int proposedDelta);

    /// <summary>
    /// Called after the spawn and move-count increment, before achievements are evaluated.
    /// </summary>
    /// <param name="context">The post-spawn context with the incremented move count.</param>
    void OnAfterMove(TwistContext context);

    /// <summary>
    /// Called after a successful undo has restored the board and score.
    /// </summary>
    /// <param name="context">The restored context with the decremented move count.</param>
    void OnUndo(TwistContext context);

    /// <summary>
    /// Resets any twist-owned state. Direct callers and tests may invoke this; the game loop
    /// reinitializes twist state through <see cref="OnGameStart"/>.
    /// </summary>
    void Reset();

    /// <summary>
    /// Returns the current HUD identity snapshot. Must never return null.
    /// </summary>
    /// <returns>The current <see cref="TwistHudState"/>.</returns>
    TwistHudState GetHudState();
}

/// <summary>
/// Identity twist implementation: every hook returns its input unchanged and the HUD reports a
/// neutral "no twist" state. Used to isolate the core 2048 rules.
/// </summary>
public sealed class NoTwist : ITwist
{
    /// <summary>
    /// Gets the identity twist id, <c>"none"</c>.
    /// </summary>
    public string Id => "none";

    /// <summary>
    /// Gets the display name, <c>"No Twist"</c>.
    /// </summary>
    public string DisplayName => "No Twist";

    /// <summary>
    /// Gets the description of the identity twist.
    /// </summary>
    public string Description => "Core 2048 rules with no twist applied.";

    /// <summary>
    /// Does nothing; the context is ignored.
    /// </summary>
    /// <param name="context">The game context; ignored.</param>
    public void OnGameStart(TwistContext context)
    {
    }

    /// <summary>
    /// Returns <paramref name="proposedValue"/> unchanged.
    /// </summary>
    /// <param name="context">The context for the spawn; ignored.</param>
    /// <param name="proposedValue">The rolled spawn value.</param>
    /// <returns><paramref name="proposedValue"/>.</returns>
    public int ModifySpawnValue(TwistContext context, int proposedValue)
    {
        return proposedValue;
    }

    /// <summary>
    /// Returns <paramref name="proposedDelta"/> unchanged.
    /// </summary>
    /// <param name="context">The context for the move; ignored.</param>
    /// <param name="proposedDelta">The slide's score delta.</param>
    /// <returns><paramref name="proposedDelta"/>.</returns>
    public int ModifyScoreDelta(TwistContext context, int proposedDelta)
    {
        return proposedDelta;
    }

    /// <summary>
    /// Does nothing.
    /// </summary>
    /// <param name="context">The post-spawn context; ignored.</param>
    public void OnAfterMove(TwistContext context)
    {
    }

    /// <summary>
    /// Does nothing.
    /// </summary>
    /// <param name="context">The restored context; ignored.</param>
    public void OnUndo(TwistContext context)
    {
    }

    /// <summary>
    /// Does nothing.
    /// </summary>
    public void Reset()
    {
    }

    /// <summary>
    /// Returns the neutral HUD state <c>("none", "No Twist", "No twist active", 0, 0)</c>.
    /// </summary>
    /// <returns>A new neutral <see cref="TwistHudState"/>.</returns>
    public TwistHudState GetHudState()
    {
        return new TwistHudState("none", "No Twist", "No twist active", 0, 0);
    }
}

/// <summary>
/// Streak Fever twist: consecutive legal moves that each contain at least one merge build a
/// capped streak that multiplies the merge score contribution of the next merging move, from
/// x1 up to x4. A legal move with no merge, an undo, a reset or a new game clears the streak.
/// </summary>
/// <remarks>
/// The twist never mutates the board, never alters the spawn value and never draws from the
/// game's random source, so the board and the 90/10 spawn distribution are identical to
/// <see cref="NoTwist"/>. The first merging move of a streak is unscaled (x1).
/// </remarks>
public sealed class StreakFeverTwist : ITwist
{
    /// <summary>
    /// The stable twist identifier, <c>"streak-fever"</c>.
    /// </summary>
    public const string TwistId = "streak-fever";

    /// <summary>
    /// The short display name, <c>"Streak Fever"</c>.
    /// </summary>
    public const string TwistDisplayName = "Streak Fever";

    /// <summary>
    /// The human-readable description of the mechanic.
    /// </summary>
    public const string TwistDescription =
        "Consecutive merging moves build a Fever: each consecutive merge multiplies that move's score contribution, from x1 up to x4. A move with no merge, an undo, a reset or a new game clears the streak.";

    /// <summary>
    /// The maximum bonus level (and maximum streak), <c>3</c>, which caps the multiplier at x4.
    /// </summary>
    public const int MaxBonusLevel = 3;

    /// <summary>
    /// Number of consecutive merging moves completed, clamped to <c>0..MaxBonusLevel</c>.
    /// This is the only mutable state of the twist.
    /// </summary>
    private int _streak;

    /// <summary>
    /// Gets the multiplier to apply to the next move's score delta: <c>1 + min(streak, 3)</c>.
    /// </summary>
    private int CurrentMultiplier => 1 + Math.Min(_streak, MaxBonusLevel);

    /// <summary>
    /// Gets the stable twist id, <see cref="TwistId"/>.
    /// </summary>
    public string Id => TwistId;

    /// <summary>
    /// Gets the display name, <see cref="TwistDisplayName"/>.
    /// </summary>
    public string DisplayName => TwistDisplayName;

    /// <summary>
    /// Gets the description of the mechanic, <see cref="TwistDescription"/>.
    /// </summary>
    public string Description => TwistDescription;

    /// <summary>
    /// Resets the streak to zero for a new game.
    /// </summary>
    /// <param name="context">The clean game context for the new game; ignored.</param>
    public void OnGameStart(TwistContext context)
    {
        _streak = 0;
    }

    /// <summary>
    /// Returns <paramref name="proposedValue"/> unchanged; Streak Fever introduces no special
    /// tile value and draws no randomness.
    /// </summary>
    /// <param name="context">The context for the spawn; ignored.</param>
    /// <param name="proposedValue">The rolled spawn value (2 or 4).</param>
    /// <returns><paramref name="proposedValue"/>.</returns>
    public int ModifySpawnValue(TwistContext context, int proposedValue)
    {
        return proposedValue;
    }

    /// <summary>
    /// Multiplies the slide's score delta by the current Fever multiplier
    /// (<c>1 + min(streak, 3)</c>). Does not change the streak.
    /// </summary>
    /// <param name="context">The context for the move; ignored.</param>
    /// <param name="proposedDelta">The slide's score delta.</param>
    /// <returns><paramref name="proposedDelta"/> multiplied by <see cref="CurrentMultiplier"/>.</returns>
    public int ModifyScoreDelta(TwistContext context, int proposedDelta)
    {
        return proposedDelta * CurrentMultiplier;
    }

    /// <summary>
    /// Advances the streak by one (capped at <see cref="MaxBonusLevel"/>) when the move contained
    /// at least one merge; otherwise clears the streak to zero.
    /// </summary>
    /// <param name="context">
    /// The post-spawn context. Its <see cref="TwistContext.LastMove"/> supplies the merge list;
    /// a null <see cref="TwistContext.LastMove"/> is treated as a non-merging move.
    /// </param>
    public void OnAfterMove(TwistContext context)
    {
        if (context.LastMove is not null && context.LastMove.Merges.Count > 0)
        {
            _streak = Math.Min(_streak + 1, MaxBonusLevel);
        }
        else
        {
            _streak = 0;
        }
    }

    /// <summary>
    /// Clears the streak to zero after an undo, because the history snapshot does not carry the
    /// streak and clearing it prevents undo from farming a multiplier.
    /// </summary>
    /// <param name="context">The restored context; ignored.</param>
    public void OnUndo(TwistContext context)
    {
        _streak = 0;
    }

    /// <summary>
    /// Clears the streak to zero.
    /// </summary>
    public void Reset()
    {
        _streak = 0;
    }

    /// <summary>
    /// Returns the HUD snapshot for the current streak, with status text
    /// <c>"Streak {streak}/3, score x{multiplier}"</c>, <c>Progress</c> = streak and
    /// <c>Goal</c> = <see cref="MaxBonusLevel"/>.
    /// </summary>
    /// <returns>A new <see cref="TwistHudState"/> describing the current Fever state.</returns>
    public TwistHudState GetHudState()
    {
        int multiplier = CurrentMultiplier;
        string statusText = "Streak "
            + _streak.ToString(CultureInfo.InvariantCulture)
            + "/"
            + MaxBonusLevel.ToString(CultureInfo.InvariantCulture)
            + ", score x"
            + multiplier.ToString(CultureInfo.InvariantCulture);
        return new TwistHudState(TwistId, TwistDisplayName, statusText, _streak, MaxBonusLevel);
    }
}

/// <summary>
/// Selects the default twist implementation.
/// </summary>
public static class TwistFactory
{
    /// <summary>
    /// Creates the default twist: the committed <see cref="StreakFeverTwist"/>.
    /// </summary>
    /// <remarks>
    /// Each call returns a fresh instance so twist state (the Fever streak) is never shared
    /// between <see cref="GameState"/> instances.
    /// </remarks>
    /// <returns>A fresh non-null <see cref="ITwist"/> instance.</returns>
    public static ITwist CreateDefault()
    {
        return new StreakFeverTwist();
    }
}