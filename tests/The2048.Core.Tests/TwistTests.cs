using The2048.Core;
using The2048.Core.Tests.TestHelpers;
using Xunit;

namespace The2048.Core.Tests;

/// <summary>
/// Sub-suite 7 — the committed creative twist (Streak Fever) behind <see cref="ITwist"/>:
/// factory identity, <see cref="NoTwist"/> no-op behaviour, the <see cref="StreakFeverTwist"/>
/// hook contract in isolation, and <see cref="GameState"/> integration (determinism, undo,
/// illegal moves and the hand-worked slide corpus).
/// </summary>
public class TwistTests
{
    private const int DeterminismSeed = 20241221;
    private const int MaxStreak = 3;
    private const string ExpectedTwistId = "streak-fever";
    private const string ExpectedDisplayName = "Streak Fever";
    private const string ExpectedDescription = "Consecutive merging moves build a Fever: each consecutive merge multiplies that move's score contribution, from x1 up to x4. A move with no merge, an undo, a reset or a new game clears the streak.";

    private static readonly TwistHudState ExpectedFreshHud =
        new("streak-fever", "Streak Fever", "Streak 0/3, score x1", 0, 3);

    /// <summary>
    /// Deterministic <see cref="ITwist"/> test double that counts every hook invocation and
    /// returns its inputs unchanged.
    /// </summary>
    private sealed class HookCountingTwist : ITwist
    {
        public int OnGameStartCalls { get; private set; }

        public int ModifySpawnValueCalls { get; private set; }

        public int ModifyScoreDeltaCalls { get; private set; }

        public int OnAfterMoveCalls { get; private set; }

        public int OnUndoCalls { get; private set; }

        public int ResetCalls { get; private set; }

        public int GetHudStateCalls { get; private set; }

        public string Id => "counting";

        public string DisplayName => "Counting Twist";

        public string Description => "Test double that counts twist hook invocations.";

        public void OnGameStart(TwistContext context)
        {
            OnGameStartCalls++;
        }

        public int ModifySpawnValue(TwistContext context, int proposedValue)
        {
            ModifySpawnValueCalls++;
            return proposedValue;
        }

        public int ModifyScoreDelta(TwistContext context, int proposedDelta)
        {
            ModifyScoreDeltaCalls++;
            return proposedDelta;
        }

        public void OnAfterMove(TwistContext context)
        {
            OnAfterMoveCalls++;
        }

        public void OnUndo(TwistContext context)
        {
            OnUndoCalls++;
        }

        public void Reset()
        {
            ResetCalls++;
        }

        public TwistHudState GetHudState()
        {
            GetHudStateCalls++;
            return new TwistHudState(Id, DisplayName, "Counting", 0, 0);
        }

        public void ResetCounters()
        {
            OnGameStartCalls = 0;
            ModifySpawnValueCalls = 0;
            ModifyScoreDeltaCalls = 0;
            OnAfterMoveCalls = 0;
            OnUndoCalls = 0;
            ResetCalls = 0;
            GetHudStateCalls = 0;
        }
    }

    /// <summary>
    /// One hand-worked slide case from <see cref="BoardSlideTests"/>, extended with the expected
    /// merge count used by the twist core-regression tests.
    /// </summary>
    private sealed record HandWorkedCase(
        string Name,
        int[,] Fixture,
        Direction MoveDirection,
        int[,] ExpectedSlideGrid,
        int ExpectedDelta,
        int ExpectedMergeCount);

    private static GameState CreateStartedGameState(TempHighScoreFile temp, IRandomSource rng, ITwist twist)
    {
        // Write "0" first so GameState's Score.LoadHighScore does not log an unreadable-file warning.
        File.WriteAllText(temp.Path, "0");
        return new GameState(temp.Path, rng, twist, startNewGame: true);
    }

    private static GameState CreateGameStateFromBoard(
        TempHighScoreFile temp,
        IRandomSource rng,
        ITwist twist,
        int[,] board)
    {
        File.WriteAllText(temp.Path, "0");
        var state = new GameState(temp.Path, rng, twist, startNewGame: false);
        state.History.Push(board, 0);
        bool restored = state.Undo();
        Assert.True(restored, "seeding the board through History.Push + Undo must restore a snapshot");
        return state;
    }

    private static Score CreateScore(TempHighScoreFile temp)
    {
        return new Score(temp.Path, new StringWriter());
    }

    private static MoveResult MergeSlide()
    {
        // [2,2,4,0] Left -> [4,4,0,0], ScoreDelta 4, Merges [MergeEvent(0,0,4)].
        return new Board(TestBoards.SowRow_2240()).Slide(Direction.Left);
    }

    private static MoveResult NonMergeSlide()
    {
        // [2,4,2,0] Right -> [0,2,4,2], ScoreDelta 0, no merges.
        return new Board(TestBoards.SowRow_2420()).Slide(Direction.Right);
    }

    private static TwistContext CreateContext(
        Board board,
        Score score,
        IRandomSource rng,
        Direction? direction,
        MoveResult? lastMove,
        int moveCount = 0)
    {
        return new TwistContext(board, score, rng, moveCount, direction, lastMove);
    }

    private static int[,] ExpectedPostSpawn(int[,] slideGrid, int value)
    {
        var copy = new int[Board.Size, Board.Size];
        for (int row = 0; row < Board.Size; row++)
        {
            for (int col = 0; col < Board.Size; col++)
            {
                copy[row, col] = slideGrid[row, col];
            }
        }

        // Board.SpawnTile picks its cell from the row-major empty-cell list; with cell index 0 the
        // first empty cell in row-major order receives the spawned value.
        for (int row = 0; row < Board.Size; row++)
        {
            for (int col = 0; col < Board.Size; col++)
            {
                if (copy[row, col] == 0)
                {
                    copy[row, col] = value;
                    return copy;
                }
            }
        }

        return copy;
    }

    private static Direction[] DeterminismMoves()
    {
        return
        [
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
        ];
    }

    private static HandWorkedCase[] HandWorkedCases()
    {
        return
        [
            new HandWorkedCase(
                "SowRow_2222 Left",
                TestBoards.SowRow_2222(),
                Direction.Left,
                TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
                8,
                2),
            new HandWorkedCase(
                "SowRow_4220 Left",
                TestBoards.SowRow_4220(),
                Direction.Left,
                TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
                4,
                1),
            new HandWorkedCase(
                "SowRow_2240 Left",
                TestBoards.SowRow_2240(),
                Direction.Left,
                TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
                4,
                1),
            new HandWorkedCase(
                "SowRow_2022 Left",
                TestBoards.SowRow_2022(),
                Direction.Left,
                TestBoards.Grid([4, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
                4,
                1),
            new HandWorkedCase(
                "SowRow_2240 Right",
                TestBoards.SowRow_2240(),
                Direction.Right,
                TestBoards.Grid([0, 0, 4, 4], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
                4,
                1),
            new HandWorkedCase(
                "SowRow_2420 Right (erratum)",
                TestBoards.SowRow_2420(),
                Direction.Right,
                TestBoards.Grid([0, 2, 4, 2], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
                0,
                0),
            new HandWorkedCase(
                "Asymmetric Left",
                TestBoards.AsymmetricFixture(),
                Direction.Left,
                TestBoards.Grid([4, 4, 0, 0], [8, 0, 0, 0], [4, 0, 0, 0], [0, 0, 0, 0]),
                16,
                3),
            new HandWorkedCase(
                "Asymmetric Right",
                TestBoards.AsymmetricFixture(),
                Direction.Right,
                TestBoards.Grid([0, 0, 4, 4], [0, 0, 0, 8], [0, 0, 0, 4], [0, 0, 0, 0]),
                16,
                3),
            new HandWorkedCase(
                "Asymmetric Up",
                TestBoards.AsymmetricFixture(),
                Direction.Up,
                TestBoards.Grid([4, 2, 4, 4], [0, 4, 2, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
                4,
                1),
            new HandWorkedCase(
                "Asymmetric Down",
                TestBoards.AsymmetricFixture(),
                Direction.Down,
                TestBoards.Grid([0, 0, 0, 0], [0, 0, 0, 0], [0, 2, 4, 0], [4, 4, 2, 4]),
                4,
                1),
        ];
    }

    private static (int[,] Grid, int Score, TwistHudState Hud) RunScriptedTwice(TempHighScoreFile temp)
    {
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 0, 90, 14, 0);
        GameState state = CreateStartedGameState(temp, rng, new StreakFeverTwist());
        Assert.True(state.Move(Direction.Left));
        Assert.True(state.Move(Direction.Left));
        return (state.Board.Grid, state.CurrentScore, state.Twist.GetHudState());
    }

    private static void AssertHud(TwistHudState actual, int expectedProgress, string expectedStatusText)
    {
        Assert.NotNull(actual);
        Assert.Equal(ExpectedTwistId, actual.Id);
        Assert.Equal(ExpectedDisplayName, actual.DisplayName);
        Assert.Equal(expectedStatusText, actual.StatusText);
        Assert.Equal(expectedProgress, actual.Progress);
        Assert.Equal(MaxStreak, actual.Goal);
        Assert.True(actual.Progress >= 0 && actual.Progress <= MaxStreak, "HUD progress must stay within 0..3");
    }

    // ------------------------------------------------------------------
    // Group A — committed twist identity, factory and NoTwist (4 tests)
    // ------------------------------------------------------------------

    [Fact]
    public void TwistFactory_CreateDefault_ReturnsStreakFeverTwist_WithNonEmptyIdentity()
    {
        // ARRANGE
        // (no collaborators)

        // ACT
        ITwist twist = TwistFactory.CreateDefault();
        TwistHudState hud = twist.GetHudState();

        // ASSERT
        Assert.NotNull(twist);
        Assert.IsType<StreakFeverTwist>(twist);
        Assert.Equal(ExpectedTwistId, twist.Id);
        Assert.False(string.IsNullOrEmpty(twist.Id));
        Assert.Equal(ExpectedDisplayName, twist.DisplayName);
        Assert.False(string.IsNullOrWhiteSpace(twist.DisplayName));
        Assert.Equal(ExpectedDescription, twist.Description);
        Assert.False(string.IsNullOrWhiteSpace(twist.Description));
        Assert.NotNull(hud);
        Assert.Equal(twist.Id, hud.Id);
        Assert.Equal(twist.DisplayName, hud.DisplayName);
        Assert.Equal("Streak 0/3, score x1", hud.StatusText);
        Assert.False(string.IsNullOrWhiteSpace(hud.StatusText));
        Assert.Equal(0, hud.Progress);
        Assert.Equal(3, hud.Goal);
        Assert.Equal(new TwistHudState("streak-fever", "Streak Fever", "Streak 0/3, score x1", 0, 3), hud);
        Assert.Equal(ExpectedFreshHud, hud);
    }

    [Fact]
    public void TwistFactory_CreateDefault_ReturnsNewInstanceOnEachCall()
    {
        // ARRANGE
        // (no collaborators)

        // ACT
        ITwist first = TwistFactory.CreateDefault();
        ITwist second = TwistFactory.CreateDefault();

        // ASSERT
        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotSame(first, second);
        Assert.Equal(ExpectedTwistId, first.Id);
        Assert.Equal(ExpectedTwistId, second.Id);
    }

    [Fact]
    public void GameState_DefaultConstructor_UsesTwistFactoryDefault_AndKeepsInitialSpawnContract()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        var rng = new ScriptedRandomSource(0, 0, 0, 0);

        // ACT
        var state = new GameState(temp.Path, rng, twist: null, startNewGame: true);

        // ASSERT
        Assert.IsType<StreakFeverTwist>(state.Twist);
        Assert.Equal(ExpectedTwistId, state.Twist.Id);
        Assert.Equal(TwistFactory.CreateDefault().Id, state.Twist.Id);
        GridAssert.AreEqual(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            state.Board.Grid,
            "initial board");
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.False(state.IsGameOver);
        Assert.Equal(4, rng.NextCalls.Count);
        Assert.Equal((0, 16), rng.NextCalls[0]);
        Assert.Equal((0, 100), rng.NextCalls[1]);
        Assert.Equal((0, 15), rng.NextCalls[2]);
        Assert.Equal((0, 100), rng.NextCalls[3]);
        Assert.Equal(0, rng.NextDoubleCallCount);
        Assert.Equal(ExpectedFreshHud, state.Twist.GetHudState());
    }

    [Fact]
    public void NoTwist_HasIdNone_AndEveryHookIsANoOp()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new NoTwist();
        var board = new Board();
        var score = new Score(temp.Path, new StringWriter());
        var rng = new ScriptedRandomSource();
        var context = new TwistContext(board, score, rng, 3, Direction.Right, null);

        // ACT
        TwistHudState hud = twist.GetHudState();
        Exception? exception = Record.Exception(() =>
        {
            twist.OnGameStart(context);
            twist.OnAfterMove(context);
            twist.OnUndo(context);
            twist.Reset();
        });
        int spawn2 = twist.ModifySpawnValue(context, 2);
        int spawn4 = twist.ModifySpawnValue(context, 4);
        int delta0 = twist.ModifyScoreDelta(context, 0);
        int delta16 = twist.ModifyScoreDelta(context, 16);

        // ASSERT
        Assert.Equal("none", twist.Id);
        Assert.Equal("No Twist", twist.DisplayName);
        Assert.Equal("Core 2048 rules with no twist applied.", twist.Description);
        Assert.Null(exception);
        Assert.Equal(2, spawn2);
        Assert.Equal(4, spawn4);
        Assert.Equal(0, delta0);
        Assert.Equal(16, delta16);
        Assert.Equal(new TwistHudState("none", "No Twist", "No twist active", 0, 0), hud);
        Assert.True(board.IsEmpty());
        Assert.Equal(0, score.CurrentScore);
        Assert.Empty(rng.NextCalls);
        Assert.Equal(0, rng.NextDoubleCallCount);
    }

    // ------------------------------------------------------------------
    // Group B — StreakFeverTwist hook behaviour in isolation (15 tests)
    // ------------------------------------------------------------------

    [Fact]
    public void StreakFeverTwist_FreshInstance_HudState_ReportsZeroStreakAndGoal3()
    {
        // ARRANGE
        var twist = new StreakFeverTwist();

        // ACT
        TwistHudState hud = twist.GetHudState();

        // ASSERT
        Assert.NotNull(hud);
        Assert.Equal(new TwistHudState("streak-fever", "Streak Fever", "Streak 0/3, score x1", 0, 3), hud);
        Assert.Equal(0, hud.Progress);
        Assert.Equal(3, hud.Goal);
    }

    [Fact]
    public void ModifySpawnValue_ReturnsProposedValueUnchanged_ForTwoAndFour()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());

        // ACT
        int fromTwo = twist.ModifySpawnValue(mergeContext, 2);
        int fromFour = twist.ModifySpawnValue(mergeContext, 4);

        // ASSERT
        Assert.Equal(2, fromTwo);
        Assert.Equal(4, fromFour);
        Assert.Empty(rng.NextCalls);
        Assert.Equal(0, rng.NextDoubleCallCount);
        Assert.Equal(0, twist.GetHudState().Progress);
    }

    [Fact]
    public void ModifyScoreDelta_WithNoStreak_ReturnsProposedDeltaUnchanged()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());

        // ACT
        int delta = twist.ModifyScoreDelta(mergeContext, 4);

        // ASSERT
        Assert.Equal(4, delta);
        Assert.Equal(0, twist.GetHudState().Progress);
    }

    [Fact]
    public void ModifyScoreDelta_AfterOneMergingMove_DoublesProposedDelta()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        twist.OnAfterMove(mergeContext);

        // ACT
        int delta = twist.ModifyScoreDelta(mergeContext, 8);

        // ASSERT
        Assert.Equal(16, delta);
        Assert.Equal(new TwistHudState("streak-fever", "Streak Fever", "Streak 1/3, score x2", 1, 3), twist.GetHudState());
    }

    [Fact]
    public void ModifyScoreDelta_AfterTwoMergingMoves_TriplesProposedDelta()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);

        // ACT
        int delta = twist.ModifyScoreDelta(mergeContext, 16);

        // ASSERT
        Assert.Equal(48, delta);
        Assert.Equal(new TwistHudState("streak-fever", "Streak Fever", "Streak 2/3, score x3", 2, 3), twist.GetHudState());
    }

    [Fact]
    public void ModifyScoreDelta_AfterThreeConsecutiveMerges_CapsAtQuadruple()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);

        // ACT
        int deltaAtCap = twist.ModifyScoreDelta(mergeContext, 32);
        twist.OnAfterMove(mergeContext);
        int deltaBeyondCap = twist.ModifyScoreDelta(mergeContext, 32);

        // ASSERT
        Assert.Equal(128, deltaAtCap);
        Assert.Equal(128, deltaBeyondCap);
        Assert.Equal(new TwistHudState("streak-fever", "Streak Fever", "Streak 3/3, score x4", 3, 3), twist.GetHudState());
    }

    [Fact]
    public void ModifyScoreDelta_IsRepeatable_AndDoesNotAdvanceTheStreak()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        twist.OnAfterMove(mergeContext);

        // ACT
        int first = twist.ModifyScoreDelta(mergeContext, 8);
        int second = twist.ModifyScoreDelta(mergeContext, 8);
        int third = twist.ModifyScoreDelta(mergeContext, 8);

        // ASSERT
        Assert.Equal(16, first);
        Assert.Equal(16, second);
        Assert.Equal(16, third);
        Assert.Equal(1, twist.GetHudState().Progress);
    }

    [Fact]
    public void ModifyScoreDelta_ZeroProposedDelta_ReturnsZero_EvenAtMaxStreak()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);

        // ACT
        int delta = twist.ModifyScoreDelta(mergeContext, 0);

        // ASSERT
        Assert.Equal(0, delta);
    }

    [Fact]
    public void OnAfterMove_NonMergingMove_ResetsStreakToZero()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        TwistContext nonMergeContext = CreateContext(board, score, rng, Direction.Right, NonMergeSlide());
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);
        Assert.Equal(2, twist.GetHudState().Progress);

        // ACT
        twist.OnAfterMove(nonMergeContext);

        // ASSERT
        Assert.Equal(ExpectedFreshHud, twist.GetHudState());
        Assert.Equal(8, twist.ModifyScoreDelta(mergeContext, 8));
    }

    [Fact]
    public void OnAfterMove_NullLastMove_ResetsStreakToZero()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        TwistContext nullMoveContext = CreateContext(board, score, rng, null, null);
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);

        // ACT
        twist.OnAfterMove(nullMoveContext);

        // ASSERT
        Assert.Equal(0, twist.GetHudState().Progress);
        Assert.Equal("Streak 0/3, score x1", twist.GetHudState().StatusText);
    }

    [Fact]
    public void OnGameStart_ResetsStreakToZero()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);
        Assert.Equal(2, twist.GetHudState().Progress);

        // ACT
        twist.OnGameStart(mergeContext);

        // ASSERT
        Assert.Equal(0, twist.GetHudState().Progress);
        Assert.Equal("Streak 0/3, score x1", twist.GetHudState().StatusText);
    }

    [Fact]
    public void Reset_ResetsStreakToZero()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        twist.OnAfterMove(mergeContext);
        twist.OnAfterMove(mergeContext);
        Assert.Equal(2, twist.GetHudState().Progress);

        // ACT
        twist.Reset();

        // ASSERT
        Assert.Equal(0, twist.GetHudState().Progress);
        Assert.Equal("Streak 0/3, score x1", twist.GetHudState().StatusText);
    }

    [Fact]
    public void GetHudState_ReflectsStreakProgressGoalAndStatusText()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());
        TwistContext nonMergeContext = CreateContext(board, score, rng, Direction.Right, NonMergeSlide());

        // ACT + ASSERT (fresh)
        AssertHud(twist.GetHudState(), 0, "Streak 0/3, score x1");

        // ACT + ASSERT (after 1 merge)
        twist.OnAfterMove(mergeContext);
        AssertHud(twist.GetHudState(), 1, "Streak 1/3, score x2");

        // ACT + ASSERT (after 2 merges)
        twist.OnAfterMove(mergeContext);
        AssertHud(twist.GetHudState(), 2, "Streak 2/3, score x3");

        // ACT + ASSERT (after 3 merges)
        twist.OnAfterMove(mergeContext);
        AssertHud(twist.GetHudState(), 3, "Streak 3/3, score x4");

        // ACT + ASSERT (after a non-merge)
        twist.OnAfterMove(nonMergeContext);
        AssertHud(twist.GetHudState(), 0, "Streak 0/3, score x1");
    }

    [Fact]
    public void AllHooks_ConsumeNoRandomness()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        var score = new Score(temp.Path, new StringWriter());
        var rng = new ScriptedRandomSource();
        TwistContext context = CreateContext(board, score, rng, Direction.Left, MergeSlide());

        // ACT
        Exception? exception = Record.Exception(() =>
        {
            twist.OnGameStart(context);
            twist.ModifySpawnValue(context, 2);
            twist.ModifySpawnValue(context, 4);
            twist.ModifyScoreDelta(context, 4);
            twist.OnAfterMove(context);
            twist.OnUndo(context);
            twist.Reset();
            twist.GetHudState();
        });

        // ASSERT
        Assert.Null(exception);
        Assert.Empty(rng.NextCalls);
        Assert.Equal(0, rng.NextDoubleCallCount);
    }

    [Fact]
    public void TwoInstances_DoNotShareStreakState()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twistA = new StreakFeverTwist();
        var twistB = new StreakFeverTwist();
        var board = new Board(TestBoards.SowRow_2240());
        Score score = CreateScore(temp);
        var rng = new ScriptedRandomSource();
        TwistContext mergeContext = CreateContext(board, score, rng, Direction.Left, MergeSlide());

        // ACT (advance only instance A)
        twistA.OnAfterMove(mergeContext);
        twistA.OnAfterMove(mergeContext);

        // ASSERT (instance B is unaffected)
        Assert.Equal(2, twistA.GetHudState().Progress);
        Assert.Equal(0, twistB.GetHudState().Progress);

        // ACT (advance instance B)
        twistB.OnAfterMove(mergeContext);

        // ASSERT (instances stay independent)
        Assert.Equal(1, twistB.GetHudState().Progress);
        Assert.Equal(2, twistA.GetHudState().Progress);
    }

    // ------------------------------------------------------------------
    // Group C — GameState integration, determinism, undo, illegal moves, core regression
    // ------------------------------------------------------------------

    [Fact]
    public void GameState_ConsecutiveMergingMoves_ApplyDocumentedStreakMultiplier()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        // Draws: spawn1 (0,16)+(0,100), spawn2 (0,15)+(0,100),
        //        move1 spawn (0,15)+(0,100), move2 spawn (0,15)+(0,100).
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 0, 90, 14, 0);
        GameState state = CreateStartedGameState(temp, rng, new StreakFeverTwist());
        GridAssert.AreEqual(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            state.Board.Grid,
            "initial board");
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(ExpectedFreshHud, state.Twist.GetHudState());

        // ACT (move 1)
        bool moved1 = state.Move(Direction.Left);

        // ASSERT (move 1)
        Assert.True(moved1);
        // Slide [2,2,0,0] Left -> [4,0,0,0] delta 4; multiplier x1 -> 4; spawn 4 at (0,1).
        GridAssert.AreEqual(
            TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            state.Board.Grid,
            "board after move 1");
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(1, state.MoveCount);
        Assert.NotNull(state.LastMoveResult);
        Assert.Equal(4, state.LastMoveResult!.ScoreDelta);
        Assert.Equal(new TileSpawn(0, 1, 4), state.LastMoveResult.SpawnedTileInfo);
        Assert.Equal(new[] { "First Merge" }, state.LastUnlockedAchievements.ToArray());
        Assert.Equal(
            new TwistHudState("streak-fever", "Streak Fever", "Streak 1/3, score x2", 1, 3),
            state.Twist.GetHudState());

        // ACT (move 2)
        bool moved2 = state.Move(Direction.Left);

        // ASSERT (move 2)
        Assert.True(moved2);
        // Slide [4,4,0,0] Left -> [8,0,0,0] delta 8; multiplier x2 -> 16; spawn 2 at (3,3).
        GridAssert.AreEqual(
            TestBoards.Grid([8, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 2]),
            state.Board.Grid,
            "board after move 2");
        Assert.Equal(20, state.CurrentScore);
        Assert.Equal(20, state.HighScore);
        Assert.Equal("20", File.ReadAllText(temp.Path));
        Assert.Equal(2, state.MoveCount);
        Assert.Equal(16, state.LastMoveResult!.ScoreDelta);
        Assert.Equal(new TileSpawn(3, 3, 2), state.LastMoveResult.SpawnedTileInfo);
        Assert.Equal(
            new TwistHudState("streak-fever", "Streak Fever", "Streak 2/3, score x3", 2, 3),
            state.Twist.GetHudState());
    }

    [Fact]
    public void GameState_NonMergingMove_ResetsStreak_BeforeNextMerge()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        // spawn1 (0,0)=2; spawn2 (0,1)=2
        // move1 Left: [2,2]->[4] delta 4 (x1); spawn cell 14 of 15 -> (3,3)=2
        // move2 Right: [4,0,0,0]->[0,0,0,4], (3,3)=2 stays; no merge; spawn cell 12 of 14 -> (3,1)=2
        // move3 Right: row3 [0,2,0,2]->[0,0,0,4] delta 4 (x1: move2 reset the streak); spawn cell 0 of 14
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 14, 0, 12, 0, 0, 0);
        GameState state = CreateStartedGameState(temp, rng, new StreakFeverTwist());

        // ACT + ASSERT (move 1, merging)
        Assert.True(state.Move(Direction.Left));
        Assert.Equal(4, state.CurrentScore);
        GridAssert.AreEqual(
            TestBoards.Grid([4, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 2]),
            state.Board.Grid,
            "board after move 1");
        Assert.Equal(1, state.Twist.GetHudState().Progress);

        // ACT + ASSERT (move 2, non-merging)
        Assert.True(state.Move(Direction.Right));
        Assert.NotNull(state.LastMoveResult);
        Assert.Empty(state.LastMoveResult!.Merges);
        Assert.Equal(4, state.CurrentScore);
        GridAssert.AreEqual(
            TestBoards.Grid([0, 0, 0, 4], [0, 0, 0, 0], [0, 0, 0, 0], [0, 2, 0, 2]),
            state.Board.Grid,
            "board after move 2");
        Assert.Equal(ExpectedFreshHud, state.Twist.GetHudState());

        // ACT + ASSERT (move 3, merging again)
        Assert.True(state.Move(Direction.Right));
        Assert.Equal(4, state.LastMoveResult!.ScoreDelta);
        Assert.Equal(8, state.CurrentScore);
        GridAssert.AreEqual(
            TestBoards.Grid([2, 0, 0, 4], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 4]),
            state.Board.Grid,
            "board after move 3");
        Assert.Equal(1, state.Twist.GetHudState().Progress);
        Assert.Equal("Streak 1/3, score x2", state.Twist.GetHudState().StatusText);
    }

    [Fact]
    public void GameState_NoTwistVsStreakFever_SameScriptedSequence_ProduceSameBoardAndDocumentedScoreDifference()
    {
        // ARRANGE
        using var tempOn = new TempHighScoreFile();
        using var tempOff = new TempHighScoreFile();
        var rngOn = new ScriptedRandomSource(0, 0, 0, 0, 0, 90, 14, 0);
        var rngOff = new ScriptedRandomSource(0, 0, 0, 0, 0, 90, 14, 0);
        GameState stateOn = CreateStartedGameState(tempOn, rngOn, new StreakFeverTwist());
        GameState stateOff = CreateStartedGameState(tempOff, rngOff, new NoTwist());

        // ACT + ASSERT (move 1 — non-triggering: streak 0, multiplier x1)
        Assert.True(stateOn.Move(Direction.Left));
        Assert.True(stateOff.Move(Direction.Left));
        GridAssert.AreEqual(stateOff.Board.Grid, stateOn.Board.Grid, "move 1 board");
        Assert.Equal(4, stateOn.CurrentScore);
        Assert.Equal(4, stateOff.CurrentScore);

        // ACT + ASSERT (move 2 — triggering: x2 on the 8-point merge)
        Assert.True(stateOn.Move(Direction.Left));
        Assert.True(stateOff.Move(Direction.Left));
        GridAssert.AreEqual(stateOff.Board.Grid, stateOn.Board.Grid, "move 2 board");
        Assert.Equal(12, stateOff.CurrentScore);
        Assert.Equal(20, stateOn.CurrentScore);
        Assert.Equal(8, stateOn.CurrentScore - stateOff.CurrentScore);
        Assert.Equal(
            new TwistHudState("none", "No Twist", "No twist active", 0, 0),
            stateOff.Twist.GetHudState());
        Assert.Equal(
            new TwistHudState("streak-fever", "Streak Fever", "Streak 2/3, score x3", 2, 3),
            stateOn.Twist.GetHudState());
    }

    [Fact]
    public void GameState_TwoInstances_SameSeedAndMoveSequence_ProduceIdenticalBoardScoreAndHudState()
    {
        // ARRANGE
        using var tempA = new TempHighScoreFile();
        using var tempB = new TempHighScoreFile();
        GameState stateA = CreateStartedGameState(
            tempA, new SystemRandomSource(DeterminismSeed), new StreakFeverTwist());
        GameState stateB = CreateStartedGameState(
            tempB, new SystemRandomSource(DeterminismSeed), new StreakFeverTwist());
        Direction[] moves = DeterminismMoves();

        // ASSERT (initial)
        Assert.Equal(24, moves.Length);
        GridAssert.AreEqual(stateA.Board.Grid, stateB.Board.Grid, "initial boards");
        Assert.Equal(0, stateA.CurrentScore);
        Assert.Equal(stateA.CurrentScore, stateB.CurrentScore);
        Assert.Equal(0, stateA.MoveCount);
        Assert.Equal(stateA.MoveCount, stateB.MoveCount);
        Assert.Equal(stateA.Twist.GetHudState(), stateB.Twist.GetHudState());

        // ACT + ASSERT (each step)
        int legalMoves = 0;
        foreach (Direction move in moves)
        {
            bool resultA = stateA.Move(move);
            bool resultB = stateB.Move(move);
            if (resultA)
            {
                legalMoves++;
            }

            Assert.Equal(resultA, resultB);
            GridAssert.AreEqual(stateA.Board.Grid, stateB.Board.Grid, "boards must match after " + move);
            Assert.Equal(stateA.CurrentScore, stateB.CurrentScore);
            Assert.Equal(stateA.MoveCount, stateB.MoveCount);
            Assert.Equal(stateA.History.Count, stateB.History.Count);
            Assert.Equal(stateA.IsGameOver, stateB.IsGameOver);
            Assert.Equal(stateA.Twist.GetHudState(), stateB.Twist.GetHudState());
        }

        // ASSERT (final)
        Assert.True(legalMoves >= 1, "at least one move in the sequence must be legal");
        Assert.Equal(legalMoves, stateA.MoveCount);
        Assert.Equal(legalMoves, stateB.MoveCount);
        Assert.Equal(stateA.Twist.GetHudState(), stateB.Twist.GetHudState());
    }

    [Fact]
    public void GameState_RepeatedScriptedRuns_ProduceIdenticalBoardScoreAndHudState()
    {
        // ARRANGE
        using var tempA = new TempHighScoreFile();
        using var tempB = new TempHighScoreFile();

        // ACT
        var first = RunScriptedTwice(tempA);
        var second = RunScriptedTwice(tempB);

        // ASSERT
        Assert.Equal(20, first.Score);
        Assert.Equal(20, second.Score);
        Assert.Equal(first.Score, second.Score);
        Assert.Equal(first.Hud, second.Hud);
        Assert.Equal(new TwistHudState("streak-fever", "Streak Fever", "Streak 2/3, score x3", 2, 3), first.Hud);
        GridAssert.AreEqual(first.Grid, second.Grid);
        GridAssert.AreEqual(
            TestBoards.Grid([8, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 2]),
            first.Grid,
            "repeated run grid");
    }

    [Fact]
    public void GameState_UndoAfterTwistTriggeringMove_RestoresBoardAndScore_AndResetsTwistHud()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        // 4 initial draws, move 1 spawn (0,15)+(0,100), move 2 spawn (0,15)+(0,100),
        // then the repeated move after undo (0,15)+(0,100).
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 0, 90, 14, 0, 14, 0);
        GameState state = CreateStartedGameState(temp, rng, new StreakFeverTwist());

        // ACT + ASSERT (two legal moves)
        Assert.True(state.Move(Direction.Left));
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(1, state.Twist.GetHudState().Progress);

        Assert.True(state.Move(Direction.Left));
        Assert.Equal(20, state.CurrentScore);
        Assert.Equal(20, state.HighScore);
        Assert.Equal(
            new TwistHudState("streak-fever", "Streak Fever", "Streak 2/3, score x3", 2, 3),
            state.Twist.GetHudState());

        // ACT (undo the twist-triggering move 2)
        bool undone = state.Undo();

        // ASSERT
        Assert.True(undone);
        GridAssert.AreEqual(
            TestBoards.Grid([4, 4, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            state.Board.Grid,
            "board restored to the state after move 1");
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(20, state.HighScore);
        Assert.Equal("20", File.ReadAllText(temp.Path));
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(1, state.History.Count);
        Assert.Null(state.LastMoveResult);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.False(state.IsGameOver);
        Assert.Equal(ExpectedFreshHud, state.Twist.GetHudState());

        // ACT + ASSERT (repeat the move: the multiplier is back to x1)
        Assert.True(state.Move(Direction.Left));
        Assert.Equal(8, state.LastMoveResult!.ScoreDelta);
        Assert.Equal(12, state.CurrentScore);
        GridAssert.AreEqual(
            TestBoards.Grid([8, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 2]),
            state.Board.Grid,
            "board after repeating the move");
        Assert.Equal(2, state.MoveCount);
        Assert.Equal(
            new TwistHudState("streak-fever", "Streak Fever", "Streak 1/3, score x2", 1, 3),
            state.Twist.GetHudState());
    }

    [Fact]
    public void GameState_UndoOnEmptyHistory_ReturnsFalse_AndLeavesTwistHudUnchanged()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var rng = new ScriptedRandomSource(0, 0, 0, 0);
        GameState state = CreateStartedGameState(temp, rng, new StreakFeverTwist());
        TwistHudState hudBefore = state.Twist.GetHudState();
        int[,] boardBefore = state.Board.Grid;
        Assert.Equal(0, state.History.Count);
        Assert.Equal(4, rng.NextCalls.Count);

        // ACT
        bool undone = state.Undo();

        // ASSERT
        Assert.False(undone);
        GridAssert.AreEqual(boardBefore, state.Board.Grid, "board unchanged");
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(hudBefore, state.Twist.GetHudState());
        Assert.Equal(ExpectedFreshHud, state.Twist.GetHudState());
        Assert.Equal(4, rng.NextCalls.Count);
        Assert.Equal(0, rng.NextDoubleCallCount);
    }

    [Fact]
    public void GameState_IllegalMove_InvokesNoTwistHooks_AndConsumesNoRng()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var countingTwist = new HookCountingTwist();
        var rng = new ScriptedRandomSource(0, 0, 0, 0);
        GameState state = CreateStartedGameState(temp, rng, countingTwist);
        // After the constructor: OnGameStart once, ModifySpawnValue twice, no other hook.
        Assert.Equal(1, countingTwist.OnGameStartCalls);
        Assert.Equal(2, countingTwist.ModifySpawnValueCalls);
        Assert.Equal(4, rng.NextCalls.Count);
        countingTwist.ResetCounters();
        int[,] boardBefore = state.Board.Grid;

        // ACT
        bool moved = state.Move(Direction.Up);

        // ASSERT
        Assert.False(moved);
        Assert.Equal(0, countingTwist.OnGameStartCalls);
        Assert.Equal(0, countingTwist.ModifySpawnValueCalls);
        Assert.Equal(0, countingTwist.ModifyScoreDeltaCalls);
        Assert.Equal(0, countingTwist.OnAfterMoveCalls);
        Assert.Equal(0, countingTwist.OnUndoCalls);
        Assert.Equal(0, countingTwist.ResetCalls);
        Assert.Equal(0, countingTwist.GetHudStateCalls);
        Assert.Equal(4, rng.NextCalls.Count);
        Assert.Equal(0, rng.NextDoubleCallCount);
        GridAssert.AreEqual(boardBefore, state.Board.Grid, "board unchanged");
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Null(state.LastMoveResult);
        Assert.Empty(state.LastUnlockedAchievements);
    }

    [Fact]
    public void GameState_IllegalMove_WithCommittedTwist_LeavesHudStateAndRngUnchanged()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var rng = new ScriptedRandomSource(0, 0, 0, 0);
        GameState state = CreateStartedGameState(temp, rng, new StreakFeverTwist());
        TwistHudState hudBefore = state.Twist.GetHudState();
        int[,] boardBefore = state.Board.Grid;

        // ACT
        // On [[2,2,0,0], ...] only Up is illegal: Down slides the top row to the bottom row and
        // is legal (and would consume RNG). The second illegal move therefore repeats Up.
        bool movedUp = state.Move(Direction.Up);
        bool movedUpAgain = state.Move(Direction.Up);

        // ASSERT
        Assert.False(movedUp);
        Assert.False(movedUpAgain);
        Assert.Equal(hudBefore, state.Twist.GetHudState());
        Assert.Equal(ExpectedFreshHud, state.Twist.GetHudState());
        GridAssert.AreEqual(boardBefore, state.Board.Grid, "board unchanged");
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Null(state.LastMoveResult);
        Assert.Equal(4, rng.NextCalls.Count);
        Assert.Equal(0, rng.NextDoubleCallCount);
    }

    [Fact]
    public void CoreRegression_HandWorkedSlideCorpus_WithCommittedTwistActive_KeepsGridsAndDeltas()
    {
        // ARRANGE
        HandWorkedCase[] cases = HandWorkedCases();
        Assert.Equal(10, cases.Length);

        foreach (HandWorkedCase testCase in cases)
        {
            using var tempOn = new TempHighScoreFile();
            using var tempOff = new TempHighScoreFile();
            GameState stateOn = CreateGameStateFromBoard(
                tempOn, new ScriptedRandomSource(0, 0), new StreakFeverTwist(), testCase.Fixture);
            GameState stateOff = CreateGameStateFromBoard(
                tempOff, new ScriptedRandomSource(0, 0), new NoTwist(), testCase.Fixture);

            // ASSERT (preconditions)
            GridAssert.AreEqual(testCase.Fixture, stateOn.Board.Grid, testCase.Name);
            GridAssert.AreEqual(testCase.Fixture, stateOff.Board.Grid, testCase.Name);
            Assert.Equal(0, stateOn.Twist.GetHudState().Progress);
            Assert.Equal(0, stateOn.CurrentScore);

            // ACT
            bool resultOn = stateOn.Move(testCase.MoveDirection);
            bool resultOff = stateOff.Move(testCase.MoveDirection);

            // ASSERT
            Assert.True(resultOn, testCase.Name + ": twist-on move must be legal");
            Assert.True(resultOff, testCase.Name + ": twist-off move must be legal");
            Assert.NotNull(stateOn.LastMoveResult);
            Assert.Equal(testCase.ExpectedDelta, stateOn.LastMoveResult!.ScoreDelta);
            Assert.Equal(testCase.ExpectedMergeCount, stateOn.LastMoveResult.Merges.Count);
            Assert.Equal(testCase.ExpectedDelta, stateOn.CurrentScore);
            Assert.Equal(testCase.ExpectedDelta, stateOff.CurrentScore);
            GridAssert.AreEqual(stateOff.Board.Grid, stateOn.Board.Grid, testCase.Name);
            GridAssert.AreEqual(
                ExpectedPostSpawn(testCase.ExpectedSlideGrid, 2),
                stateOn.Board.Grid,
                testCase.Name);
            int expectedProgress = testCase.ExpectedDelta > 0 ? 1 : 0;
            Assert.Equal(expectedProgress, stateOn.Twist.GetHudState().Progress);
        }
    }

    [Fact]
    public void CoreRegression_CommittedTwist_DoesNotAlterSlideResults_ForEveryHandWorkedCase()
    {
        // ARRANGE
        HandWorkedCase[] cases = HandWorkedCases();
        Assert.Equal(10, cases.Length);

        foreach (HandWorkedCase testCase in cases)
        {
            using var temp = new TempHighScoreFile();
            var board = new Board(testCase.Fixture);
            MoveResult slide = board.Slide(testCase.MoveDirection);
            var twist = new StreakFeverTwist();
            var rng = new ScriptedRandomSource();
            Score score = CreateScore(temp);
            TwistContext context = CreateContext(
                board, score, rng, testCase.MoveDirection, slide, moveCount: 0);

            // ACT
            int modifiedDelta = twist.ModifyScoreDelta(context, slide.ScoreDelta);
            int modifiedSpawn2 = twist.ModifySpawnValue(context, 2);
            int modifiedSpawn4 = twist.ModifySpawnValue(context, 4);
            twist.OnAfterMove(context);

            // ASSERT
            GridAssert.AreEqual(testCase.ExpectedSlideGrid, slide.NewGrid, testCase.Name);
            Assert.Equal(testCase.ExpectedDelta, slide.ScoreDelta);
            Assert.Equal(slide.ScoreDelta, modifiedDelta);
            Assert.Equal(2, modifiedSpawn2);
            Assert.Equal(4, modifiedSpawn4);
            GridAssert.AreEqual(testCase.Fixture, board.Grid, testCase.Name);
            int expectedProgress = testCase.ExpectedDelta > 0 ? 1 : 0;
            Assert.Equal(expectedProgress, twist.GetHudState().Progress);
            Assert.Empty(rng.NextCalls);
            Assert.Equal(0, rng.NextDoubleCallCount);
        }
    }
}
