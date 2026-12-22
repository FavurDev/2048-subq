using The2048.Core;
using The2048.Core.Tests.TestHelpers;
using Xunit;

namespace The2048.Core.Tests;

/// <summary>
/// Sub-suite 2 — deterministic spawn distribution, spawn reproducibility, empty-cell placement,
/// full-board null, value-roll boundaries, illegal-move atomicity, the <see cref="ITwist"/>
/// extension point and <see cref="GameState"/> determinism.
/// </summary>
public class SpawnDistributionTests
{
    private const int DistributionSeed = 12345;
    private const int DeterminismSeed = 20241221;
    private const int SpawnSampleCount = 1000;
    private const int MinTwos = 850;
    private const int MaxTwos = 950;
    private const int MinFours = 50;
    private const int MaxFours = 150;

    /// <summary>
    /// Deterministic <see cref="ITwist"/> test double that records every hook call and the
    /// context values it observed, and can apply a configurable score bonus and spawn multiplier.
    /// </summary>
    private sealed class RecordingTwist : ITwist
    {
        public int ScoreDeltaBonus { get; set; }

        public int SpawnValueMultiplier { get; set; } = 1;

        public string Id => "recording";

        public string DisplayName => "Recording Twist";

        public string Description => "Test double that records twist hook calls and context values.";

        public List<string> Calls { get; } = new();

        public List<int> ScoreDeltaInputs { get; } = new();

        public List<int> ScoreDeltaOutputs { get; } = new();

        public List<int> SpawnValueInputs { get; } = new();

        public List<int> SpawnValueOutputs { get; } = new();

        public List<(int MoveCount, Direction? LastDirection, MoveResult? LastMove, bool BoardEmpty, int CurrentScore)>
            OnGameStartObservations { get; } = new();

        public List<(int MoveCount, Direction? LastDirection, MoveResult? LastMove)>
            ModifyScoreDeltaObservations { get; } = new();

        public List<(int MoveCount, Direction? LastDirection, MoveResult? LastMove)>
            ModifySpawnValueObservations { get; } = new();

        public List<(int MoveCount, Direction? LastDirection, MoveResult? LastMove)>
            OnAfterMoveObservations { get; } = new();

        public List<(int MoveCount, Direction? LastDirection, MoveResult? LastMove)>
            OnUndoObservations { get; } = new();

        public void OnGameStart(TwistContext context)
        {
            Calls.Add("OnGameStart");
            OnGameStartObservations.Add((
                context.MoveCount,
                context.LastDirection,
                context.LastMove,
                context.Board.IsEmpty(),
                context.Score.CurrentScore));
        }

        public int ModifySpawnValue(TwistContext context, int proposedValue)
        {
            Calls.Add("ModifySpawnValue");
            SpawnValueInputs.Add(proposedValue);
            ModifySpawnValueObservations.Add((context.MoveCount, context.LastDirection, context.LastMove));
            int adjusted = proposedValue * SpawnValueMultiplier;
            SpawnValueOutputs.Add(adjusted);
            return adjusted;
        }

        public int ModifyScoreDelta(TwistContext context, int proposedDelta)
        {
            Calls.Add("ModifyScoreDelta");
            ScoreDeltaInputs.Add(proposedDelta);
            ModifyScoreDeltaObservations.Add((context.MoveCount, context.LastDirection, context.LastMove));
            int adjusted = proposedDelta + ScoreDeltaBonus;
            ScoreDeltaOutputs.Add(adjusted);
            return adjusted;
        }

        public void OnAfterMove(TwistContext context)
        {
            Calls.Add("OnAfterMove");
            OnAfterMoveObservations.Add((context.MoveCount, context.LastDirection, context.LastMove));
        }

        public void OnUndo(TwistContext context)
        {
            Calls.Add("OnUndo");
            OnUndoObservations.Add((context.MoveCount, context.LastDirection, context.LastMove));
        }

        public void Reset()
        {
            Calls.Add("Reset");
        }

        public TwistHudState GetHudState()
        {
            return new TwistHudState(Id, DisplayName, "Recording", 0, 0);
        }
    }

    private static GameState CreateTempGameState(
        TempHighScoreFile temp,
        IRandomSource rng,
        ITwist? twist,
        bool startNewGame,
        string highScoreFileContent = "0")
    {
        File.WriteAllText(temp.Path, highScoreFileContent);
        return new GameState(temp.Path, rng, twist, startNewGame);
    }

    private static int CountNonZero(int[,] grid)
    {
        int count = 0;
        for (int row = 0; row < grid.GetLength(0); row++)
        {
            for (int col = 0; col < grid.GetLength(1); col++)
            {
                if (grid[row, col] != 0)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int[,] CloneGrid(int[,] source)
    {
        var copy = new int[source.GetLength(0), source.GetLength(1)];
        for (int row = 0; row < source.GetLength(0); row++)
        {
            for (int col = 0; col < source.GetLength(1); col++)
            {
                copy[row, col] = source[row, col];
            }
        }

        return copy;
    }

    // ------------------------------------------------------------------
    // SD-1 .. SD-6 — Board.SpawnTile distribution and determinism
    // ------------------------------------------------------------------

    [Fact]
    public void SeededThousandSpawns_ProduceOnly2And4_WithCountsInWindow()
    {
        // ARRANGE
        var rng = new SystemRandomSource(DistributionSeed);
        var board = new Board();
        var values = new List<int>();
        var writtenCells = new List<(int Row, int Col, int Value, int StoredValue)>();
        int count2 = 0;
        int count4 = 0;

        // ACT
        for (int i = 0; i < SpawnSampleCount; i++)
        {
            board.Clear();
            TileSpawn? spawn = board.SpawnTile(rng);
            Assert.True(spawn.HasValue, "spawn " + i + " must not be null on an empty board");
            int value = spawn.Value.Value;
            values.Add(value);
            writtenCells.Add((spawn.Value.Row, spawn.Value.Col, value, board[spawn.Value.Row, spawn.Value.Col]));
            if (value == 2)
            {
                count2++;
            }
            else if (value == 4)
            {
                count4++;
            }
        }

        // ASSERT
        Assert.Equal(SpawnSampleCount, values.Count);
        foreach (var (row, col, value, storedValue) in writtenCells)
        {
            Assert.True(value == 2 || value == 4, "unexpected spawn value " + value);
            Assert.Equal(value, storedValue);
            Assert.True(row >= 0 && row < 4 && col >= 0 && col < 4);
        }

        Assert.True(
            count2 >= MinTwos && count2 <= MaxTwos,
            "twos=" + count2 + " must be in [850, 950]");
        Assert.True(
            count4 >= MinFours && count4 <= MaxFours,
            "fours=" + count4 + " must be in [50, 150]");
        Assert.Equal(SpawnSampleCount, count2 + count4);
    }

    [Fact]
    public void SameSeed_ReproducesIdenticalSpawnSequence()
    {
        // ARRANGE
        var rngA = new SystemRandomSource(DistributionSeed);
        var rngB = new SystemRandomSource(DistributionSeed);
        var boardA = new Board();
        var boardB = new Board();
        var sequenceA = new List<(int Row, int Col, int Value)>();
        var sequenceB = new List<(int Row, int Col, int Value)>();
        const int sampleCount = 200;

        // ACT
        for (int i = 0; i < sampleCount; i++)
        {
            boardA.Clear();
            TileSpawn? spawnA = boardA.SpawnTile(rngA);
            Assert.True(spawnA.HasValue, "spawn " + i + " of stream A must not be null");
            TileSpawn tileA = spawnA.GetValueOrDefault();
            sequenceA.Add((tileA.Row, tileA.Col, tileA.Value));

            boardB.Clear();
            TileSpawn? spawnB = boardB.SpawnTile(rngB);
            Assert.True(spawnB.HasValue, "spawn " + i + " of stream B must not be null");
            TileSpawn tileB = spawnB.GetValueOrDefault();
            sequenceB.Add((tileB.Row, tileB.Col, tileB.Value));
        }

        // ASSERT
        Assert.Equal(sampleCount, sequenceA.Count);
        Assert.Equal(sampleCount, sequenceB.Count);
        Assert.Equal(sequenceA, sequenceB);
    }

    [Fact]
    public void SystemRandomSource_SameSeed_ProducesIdenticalNextSequences()
    {
        // ARRANGE
        var rngA = new SystemRandomSource(777);
        var rngB = new SystemRandomSource(777);
        var drawsA = new List<int>();
        var drawsB = new List<int>();

        // ACT
        for (int i = 0; i < 1000; i++)
        {
            drawsA.Add(rngA.Next(0, 100));
            drawsB.Add(rngB.Next(0, 100));
        }

        // ASSERT
        Assert.Equal(1000, drawsA.Count);
        Assert.Equal(1000, drawsB.Count);
        Assert.Equal(drawsA, drawsB);
        foreach (int value in drawsA)
        {
            Assert.True(value >= 0 && value < 100, "draw out of range: " + value);
        }
    }

    [Fact]
    public void SpawnTile_PlacesTileOnlyOnEmptyCells_AndLeavesOtherCellsUnchanged()
    {
        // ARRANGE
        var rng = new SystemRandomSource(98765);
        int[,] fixture = TestBoards.Grid(
            [0, 2, 0, 4],
            [0, 0, 0, 0],
            [8, 0, 0, 0],
            [0, 0, 0, 0]);
        var observations = new List<(int[,] Before, int[,] After, TileSpawn Spawn)>();

        // ACT
        for (int iteration = 0; iteration < 50; iteration++)
        {
            var board = new Board(fixture);
            int[,] before = board.Grid;
            TileSpawn? spawn = board.SpawnTile(rng);
            Assert.True(spawn.HasValue, "iteration " + iteration + " must spawn on a non-full board");
            int[,] after = board.Grid;
            observations.Add((before, after, spawn.Value));
        }

        // ASSERT
        foreach (var (before, after, spawn) in observations)
        {
            Assert.Equal(0, before[spawn.Row, spawn.Col]);
            Assert.Equal(spawn.Value, after[spawn.Row, spawn.Col]);
            Assert.True(spawn.Value == 2 || spawn.Value == 4);

            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    if (row != spawn.Row || col != spawn.Col)
                    {
                        Assert.Equal(before[row, col], after[row, col]);
                    }
                }
            }
        }

        Assert.Equal(2, observations[0].After[0, 1]);
        Assert.Equal(4, observations[0].After[0, 3]);
        Assert.Equal(8, observations[0].After[2, 0]);
    }

    [Fact]
    public void SpawnTile_FullBoard_ReturnsNull_AndConsumesNoRandomness()
    {
        // ARRANGE
        int[,] fullGrid = TestBoards.FullCheckerboard();
        var board = new Board(fullGrid);
        var rng = new ScriptedRandomSource();
        int adjusterCalls = 0;

        // ACT
        TileSpawn? result = board.SpawnTile(rng);
        TileSpawn? resultWithAdjuster = board.SpawnTile(rng, adjustSpawnValue: value =>
        {
            adjusterCalls++;
            return value * 2;
        });

        // ASSERT
        Assert.Null(result);
        Assert.Null(resultWithAdjuster);
        Assert.Equal(0, adjusterCalls);
        GridAssert.AreEqual(fullGrid, board.Grid);
        Assert.Empty(rng.NextCalls);
        Assert.Equal(0, rng.NextDoubleCallCount);
    }

    [Theory]
    [InlineData(89, 2)]
    [InlineData(90, 4)]
    public void SpawnTile_ValueRollBoundary_ReturnsExpectedTileValue(int roll, int expectedValue)
    {
        // ARRANGE
        var board = new Board();
        var rng = new ScriptedRandomSource(0, roll);

        // ACT
        TileSpawn? spawn = board.SpawnTile(rng);

        // ASSERT
        Assert.True(spawn.HasValue);
        Assert.Equal(expectedValue, spawn.Value.Value);
        Assert.Equal(0, spawn.Value.Row);
        Assert.Equal(0, spawn.Value.Col);
        Assert.Equal(expectedValue, board[0, 0]);
        Assert.Equal(2, rng.NextCalls.Count);
        Assert.Equal((0, 16), rng.NextCalls[0]);
        Assert.Equal((0, 100), rng.NextCalls[1]);
    }

    // ------------------------------------------------------------------
    // SD-7 .. SD-11 — GameState.Move atomicity and twist pipeline
    // ------------------------------------------------------------------

    [Fact]
    public void GameState_Move_IllegalMove_ReturnsFalse_AndLeavesAllStateAndRngUntouched()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        // StartNewGame spawn 1: Next(0,16)=0 -> (0,0), roll 0 -> 2
        // StartNewGame spawn 2: Next(0,15)=0 -> (0,1), roll 0 -> 2
        // board row0 = [2,2,0,0]; script is now exhausted (a draw would throw InvalidOperationException)
        var rng = new ScriptedRandomSource(0, 0, 0, 0);
        GameState state = CreateTempGameState(temp, rng, new NoTwist(), startNewGame: true);
        int[,] boardBefore = state.Board.Grid;
        int scoreBefore = state.CurrentScore;
        int highBefore = state.HighScore;
        int historyBefore = state.History.Count;
        int moveCountBefore = state.MoveCount;
        string[] lastUnlockedBefore = state.LastUnlockedAchievements.ToArray();
        MoveResult? lastMoveBefore = state.LastMoveResult;
        bool[] unlockedFlagsBefore = state.Achievements.Definitions
            .Select(definition => state.Achievements.IsUnlocked(definition.Name))
            .ToArray();
        int nextCallsBefore = rng.NextCalls.Count;
        Assert.Equal(4, nextCallsBefore);

        // ACT
        bool result = false;
        Exception? exception = Record.Exception(() => result = state.Move(Direction.Up));

        // ASSERT
        Assert.Null(exception);
        Assert.False(result);
        GridAssert.AreEqual(boardBefore, state.Board.Grid);
        Assert.Equal(scoreBefore, state.CurrentScore);
        Assert.Equal(highBefore, state.HighScore);
        Assert.Equal(historyBefore, state.History.Count);
        Assert.Equal(moveCountBefore, state.MoveCount);
        Assert.Equal(lastUnlockedBefore, state.LastUnlockedAchievements.ToArray());
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.Same(lastMoveBefore, state.LastMoveResult);
        Assert.Null(state.LastMoveResult);
        Assert.Equal(
            unlockedFlagsBefore,
            state.Achievements.Definitions
                .Select(definition => state.Achievements.IsUnlocked(definition.Name))
                .ToArray());
        Assert.Equal(nextCallsBefore, rng.NextCalls.Count);
        Assert.Equal(0, rng.NextDoubleCallCount);
    }

    [Fact]
    public void GameState_Move_IllegalMoveAfterLegalMove_PreservesLastMoveResultAndLastUnlockedAchievements()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        // StartNewGame -> row0 [2,2,0,0]
        // Move(Left): spawn cell index 3 of 15 empty cells -> (1,0), roll 0 -> 2
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0);
        GameState state = CreateTempGameState(temp, rng, new NoTwist(), startNewGame: true);

        // ACT (first legal move)
        bool firstMove = state.Move(Direction.Left);

        // ASSERT (first legal move)
        Assert.True(firstMove);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(1, state.History.Count);
        Assert.Equal(new[] { "First Merge" }, state.LastUnlockedAchievements.ToArray());
        MoveResult? lastMoveBefore = state.LastMoveResult;
        Assert.NotNull(lastMoveBefore);
        int[,] boardBefore = state.Board.Grid;
        int nextCallsBefore = rng.NextCalls.Count;
        Assert.Equal(6, nextCallsBefore);

        // ACT (illegal follow-up move)
        bool result = state.Move(Direction.Left);

        // ASSERT
        Assert.False(result);
        Assert.Same(lastMoveBefore, state.LastMoveResult);
        Assert.Equal(new[] { "First Merge" }, state.LastUnlockedAchievements.ToArray());
        GridAssert.AreEqual(boardBefore, state.Board.Grid);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(1, state.History.Count);
        Assert.Equal(nextCallsBefore, rng.NextCalls.Count);
        Assert.True(state.Achievements.IsUnlocked("First Merge"));
    }

    [Fact]
    public void GameState_StartNewGame_CallsOnGameStartWithCleanContext_ThenSpawnsThroughModifySpawnValue()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new RecordingTwist();
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 0, 0, 0, 0);

        // ACT (first StartNewGame from the constructor)
        GameState state = CreateTempGameState(temp, rng, twist, startNewGame: true);
        string[] firstCalls = twist.Calls.ToArray();
        var firstStartObservations = twist.OnGameStartObservations.ToArray();
        int[] firstSpawnInputs = twist.SpawnValueInputs.ToArray();
        int[] firstSpawnOutputs = twist.SpawnValueOutputs.ToArray();
        int[,] firstBoard = state.Board.Grid;

        // ASSERT (first StartNewGame)
        Assert.Equal(new[] { "OnGameStart", "ModifySpawnValue", "ModifySpawnValue" }, firstCalls);
        Assert.Single(firstStartObservations);
        Assert.Equal(0, firstStartObservations[0].MoveCount);
        Assert.Null(firstStartObservations[0].LastDirection);
        Assert.Null(firstStartObservations[0].LastMove);
        Assert.True(firstStartObservations[0].BoardEmpty);
        Assert.Equal(0, firstStartObservations[0].CurrentScore);
        Assert.Equal(new[] { 2, 2 }, firstSpawnInputs);
        Assert.Equal(new[] { 2, 2 }, firstSpawnOutputs);
        GridAssert.AreEqual(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            firstBoard);

        // ACT (second StartNewGame)
        twist.Calls.Clear();
        twist.OnGameStartObservations.Clear();
        twist.SpawnValueInputs.Clear();
        twist.SpawnValueOutputs.Clear();
        state.StartNewGame();

        // ASSERT (second StartNewGame)
        Assert.Equal(new[] { "OnGameStart", "ModifySpawnValue", "ModifySpawnValue" }, twist.Calls.ToArray());
        Assert.Single(twist.OnGameStartObservations);
        Assert.True(twist.OnGameStartObservations[0].BoardEmpty);
        Assert.Equal(0, twist.OnGameStartObservations[0].CurrentScore);
        Assert.Equal(0, twist.OnGameStartObservations[0].MoveCount);
        Assert.Null(twist.OnGameStartObservations[0].LastDirection);
        Assert.Null(twist.OnGameStartObservations[0].LastMove);
        Assert.Equal(new[] { 2, 2 }, twist.SpawnValueInputs.ToArray());
        Assert.Equal(8, rng.NextCalls.Count);
    }

    [Fact]
    public void GameState_Move_CallsTwistHooksInDocumentedOrder()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new RecordingTwist();
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0);
        GameState state = CreateTempGameState(temp, rng, twist, startNewGame: true);

        twist.Calls.Clear();
        twist.ScoreDeltaInputs.Clear();
        twist.ScoreDeltaOutputs.Clear();
        twist.SpawnValueInputs.Clear();
        twist.SpawnValueOutputs.Clear();
        twist.ModifyScoreDeltaObservations.Clear();
        twist.ModifySpawnValueObservations.Clear();
        twist.OnAfterMoveObservations.Clear();
        twist.OnUndoObservations.Clear();

        // ACT (move)
        bool moveResult = state.Move(Direction.Left);

        // ASSERT (move)
        Assert.True(moveResult);
        Assert.Equal(
            new[] { "ModifyScoreDelta", "ModifySpawnValue", "OnAfterMove" },
            twist.Calls.ToArray());
        Assert.Single(twist.ModifyScoreDeltaObservations);
        Assert.Equal(0, twist.ModifyScoreDeltaObservations[0].MoveCount);
        Assert.Equal(Direction.Left, twist.ModifyScoreDeltaObservations[0].LastDirection);
        Assert.NotNull(twist.ModifyScoreDeltaObservations[0].LastMove);
        Assert.Single(twist.ModifySpawnValueObservations);
        Assert.Equal(0, twist.ModifySpawnValueObservations[0].MoveCount);
        Assert.Equal(Direction.Left, twist.ModifySpawnValueObservations[0].LastDirection);
        Assert.NotNull(twist.ModifySpawnValueObservations[0].LastMove);
        Assert.Single(twist.OnAfterMoveObservations);
        Assert.Equal(1, twist.OnAfterMoveObservations[0].MoveCount);
        Assert.Equal(Direction.Left, twist.OnAfterMoveObservations[0].LastDirection);
        Assert.NotNull(twist.OnAfterMoveObservations[0].LastMove);
        Assert.Equal(4, twist.OnAfterMoveObservations[0].LastMove!.ScoreDelta);
        Assert.Equal(
            new TileSpawn(1, 0, 2),
            twist.OnAfterMoveObservations[0].LastMove!.SpawnedTileInfo);
        Assert.Equal(new[] { 4 }, twist.ScoreDeltaInputs.ToArray());
        Assert.Equal(new[] { 4 }, twist.ScoreDeltaOutputs.ToArray());
        Assert.Equal(new[] { 2 }, twist.SpawnValueInputs.ToArray());
        Assert.Equal(new[] { 2 }, twist.SpawnValueOutputs.ToArray());

        // ACT (undo)
        twist.Calls.Clear();
        bool undoResult = state.Undo();

        // ASSERT (undo)
        Assert.True(undoResult);
        Assert.Equal(new[] { "OnUndo" }, twist.Calls.ToArray());
        Assert.Single(twist.OnUndoObservations);
        Assert.Equal(0, twist.OnUndoObservations[0].MoveCount);
        Assert.Null(twist.OnUndoObservations[0].LastDirection);
        Assert.Null(twist.OnUndoObservations[0].LastMove);
        GridAssert.AreEqual(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            state.Board.Grid);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
    }

    [Fact]
    public void GameState_Move_AppliesTwistScoreDeltaAndSpawnValue()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var twist = new RecordingTwist { ScoreDeltaBonus = 5, SpawnValueMultiplier = 2 };
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0);
        GameState state = CreateTempGameState(temp, rng, twist, startNewGame: true);
        // initial spawns: roll 0 -> 2 -> adjusted 4 at (0,0) and (0,1); board row0 [4,4,0,0]

        // ACT
        bool result = state.Move(Direction.Left);
        // slide [4,4,0,0] -> [8,0,0,0], slide delta 8 -> modified 13
        // spawn at (1,0): roll 2 -> adjusted 4

        // ASSERT
        Assert.True(result);
        Assert.Equal(13, state.CurrentScore);
        Assert.Equal(13, state.Score.CurrentScore);
        Assert.Equal(13, state.HighScore);
        Assert.Equal(13, state.Score.HighScore);
        Assert.Equal("13", File.ReadAllText(temp.Path));
        Assert.Equal(1, state.MoveCount);
        Assert.Equal(1, state.History.Count);
        GridAssert.AreEqual(
            TestBoards.Grid([8, 0, 0, 0], [4, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            state.Board.Grid);
        Assert.NotNull(state.LastMoveResult);
        Assert.Equal(13, state.LastMoveResult!.ScoreDelta);
        Assert.True(state.LastMoveResult.BoardChanged);
        Assert.Equal(new[] { new MergeEvent(0, 0, 8) }, state.LastMoveResult.Merges.ToArray());
        Assert.Equal(new TileSpawn(1, 0, 4), state.LastMoveResult.SpawnedTileInfo!.Value);
        Assert.True(state.LastMoveResult.SpawnedTile);
        GridAssert.AreEqual(state.Board.Grid, state.LastMoveResult.NewGrid);
        Assert.Equal(new[] { "First Merge", "Octet" }, state.LastUnlockedAchievements.ToArray());
        Assert.Equal(
            new[]
            {
                "OnGameStart", "ModifySpawnValue", "ModifySpawnValue",
                "ModifyScoreDelta", "ModifySpawnValue", "OnAfterMove"
            },
            twist.Calls.ToArray());
        Assert.Equal(new[] { 8 }, twist.ScoreDeltaInputs.ToArray());
        Assert.Equal(new[] { 13 }, twist.ScoreDeltaOutputs.ToArray());
        Assert.Equal(new[] { 2, 2, 2 }, twist.SpawnValueInputs.ToArray());
        Assert.Equal(new[] { 4, 4, 4 }, twist.SpawnValueOutputs.ToArray());
    }

    // ------------------------------------------------------------------
    // SD-12 .. SD-17 — Twist types, factory, determinism and constructor
    // ------------------------------------------------------------------

    [Fact]
    public void TwistContext_ExposesConstructorValues_AndDefaultsLastDirectionAndLastMoveToNull()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var board = new Board(TestBoards.SowRow_2240());
        var score = new Score(temp.Path, new StringWriter());
        var rng = new ScriptedRandomSource();
        MoveResult slide = board.Slide(Direction.Left);

        // ACT
        var context = new TwistContext(board, score, rng, 7, Direction.Left, slide);
        var defaultContext = new TwistContext(board, score, rng, 0);

        // ASSERT
        Assert.Same(board, context.Board);
        Assert.Same(score, context.Score);
        Assert.Same(rng, context.Random);
        Assert.Equal(7, context.MoveCount);
        Assert.True(context.LastDirection.HasValue);
        Assert.Equal(Direction.Left, context.LastDirection!.Value);
        Assert.Same(slide, context.LastMove);
        Assert.Equal(0, defaultContext.MoveCount);
        Assert.False(defaultContext.LastDirection.HasValue);
        Assert.Null(defaultContext.LastMove);

        System.Reflection.PropertyInfo[] properties = typeof(TwistContext).GetProperties();
        System.Reflection.FieldInfo[] fields = typeof(TwistContext).GetFields(
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.NonPublic);
        Assert.DoesNotContain(properties, property => property.PropertyType == typeof(GameState));
        Assert.DoesNotContain(fields, field => field.FieldType == typeof(GameState));
    }

    [Fact]
    public void NoTwist_HasIdNone_AndIdentityHooks()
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
        Assert.Equal(2, spawn2);
        Assert.Equal(4, spawn4);
        Assert.Equal(0, delta0);
        Assert.Equal(16, delta16);
        Assert.Null(exception);
        Assert.Equal("none", hud.Id);
        Assert.Equal("No Twist", hud.DisplayName);
        Assert.Equal("No twist active", hud.StatusText);
        Assert.Equal(0, hud.Progress);
        Assert.Equal(0, hud.Goal);
        Assert.Equal(new TwistHudState("none", "No Twist", "No twist active", 0, 0), hud);
        Assert.True(board.IsEmpty());
        Assert.Equal(0, score.CurrentScore);
        Assert.Equal(0, score.HighScore);
        Assert.Empty(rng.NextCalls);
        Assert.Equal(0, rng.NextDoubleCallCount);
    }

    [Fact]
    public void TwistFactory_CreateDefault_ReturnsNonNullTwistWithNonEmptyIdentity()
    {
        // ARRANGE
        // no dependencies

        // ACT
        ITwist first = TwistFactory.CreateDefault();
        ITwist second = TwistFactory.CreateDefault();

        // ASSERT
        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.False(string.IsNullOrEmpty(first.Id));
        Assert.False(string.IsNullOrWhiteSpace(first.DisplayName));
        Assert.False(string.IsNullOrWhiteSpace(first.Description));
        Assert.False(string.IsNullOrEmpty(second.Id));
        TwistHudState hud = first.GetHudState();
        Assert.NotNull(hud);
        Assert.Equal(first.Id, hud.Id);
        Assert.False(string.IsNullOrEmpty(hud.StatusText));
    }

    [Fact]
    public void GameState_SameSeedAndMoveSequence_ProducesIdenticalBoardsAndScores()
    {
        // ARRANGE
        using var tempA = new TempHighScoreFile();
        using var tempB = new TempHighScoreFile();
        File.WriteAllText(tempA.Path, "0");
        File.WriteAllText(tempB.Path, "0");
        var stateA = new GameState(
            tempA.Path, new SystemRandomSource(DeterminismSeed), new NoTwist(), startNewGame: true);
        var stateB = new GameState(
            tempB.Path, new SystemRandomSource(DeterminismSeed), new NoTwist(), startNewGame: true);
        Direction[] moves =
        [
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
            Direction.Left, Direction.Down, Direction.Right, Direction.Up,
        ];

        // ASSERT (initial state)
        GridAssert.AreEqual(stateA.Board.Grid, stateB.Board.Grid, "initial boards must match");
        Assert.Equal(stateA.CurrentScore, stateB.CurrentScore);
        Assert.Equal(stateA.MoveCount, stateB.MoveCount);
        Assert.Equal(0, stateA.MoveCount);
        Assert.Equal(2, CountNonZero(stateA.Board.Grid));

        // ACT + ASSERT (each step)
        int legalMovesA = 0;
        int legalMovesB = 0;
        foreach (Direction direction in moves)
        {
            bool resultA = stateA.Move(direction);
            bool resultB = stateB.Move(direction);
            if (resultA)
            {
                legalMovesA++;
            }

            if (resultB)
            {
                legalMovesB++;
            }

            Assert.Equal(resultA, resultB);
            Assert.Equal(stateA.CurrentScore, stateB.CurrentScore);
            Assert.Equal(stateA.MoveCount, stateB.MoveCount);
            Assert.Equal(stateA.History.Count, stateB.History.Count);
            Assert.Equal(stateA.IsGameOver, stateB.IsGameOver);
            GridAssert.AreEqual(
                stateA.Board.Grid,
                stateB.Board.Grid,
                "boards must match after " + direction);
        }

        Assert.True(legalMovesA >= 1, "at least one move in the sequence must be legal");
        Assert.Equal(legalMovesA, legalMovesB);
        Assert.Equal(legalMovesA, stateA.MoveCount);
        Assert.Equal(legalMovesB, stateB.MoveCount);
    }

    [Fact]
    public void GameState_Constructor_StartNewGameFalse_LeavesBoardEmptyAndConsumesNoRng()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var rng = new ScriptedRandomSource();

        // ACT
        GameState state = CreateTempGameState(temp, rng, new NoTwist(), startNewGame: false);

        // ASSERT
        Assert.True(state.Board.IsEmpty());
        Assert.Equal(0, CountNonZero(state.Board.Grid));
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.Score.CurrentScore);
        Assert.Equal(0, state.HighScore);
        Assert.Equal(0, state.Score.HighScore);
        Assert.Equal(temp.Path, state.HighScorePath);
        Assert.Equal(temp.Path, state.Score.HighScorePath);
        Assert.Equal(0, state.History.Count);
        Assert.False(state.IsGameOver);
        Assert.Null(state.LastMoveResult);
        Assert.NotNull(state.LastUnlockedAchievements);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.IsType<NoTwist>(state.Twist);
        Assert.Same(rng, state.Random);
        Assert.Empty(rng.NextCalls);
        Assert.Equal(0, rng.NextDoubleCallCount);
        foreach (AchievementDefinition definition in state.Achievements.Definitions)
        {
            Assert.False(state.Achievements.IsUnlocked(definition.Name));
        }
    }

    [Fact]
    public void GameState_Constructor_StartNewGameTrue_SpawnsInitialTileCountTiles_AndUsesDefaultsWhenRandomAndTwistAreNull()
    {
        // ARRANGE
        using var temp = new TempHighScoreFile();
        var scripted = new ScriptedRandomSource(0, 0, 0, 0);

        // ACT
        GameState explicitState = CreateTempGameState(temp, scripted, null, startNewGame: true);
        GameState defaultState = new GameState(temp.Path);

        // ASSERT (constant)
        Assert.Equal(2, GameState.InitialTileCount);

        // ASSERT (explicit seeded random, null twist)
        Assert.Same(scripted, explicitState.Random);
        Assert.NotNull(explicitState.Twist);
        Assert.False(string.IsNullOrEmpty(explicitState.Twist.Id));
        Assert.False(string.IsNullOrWhiteSpace(explicitState.Twist.DisplayName));
        Assert.False(string.IsNullOrWhiteSpace(explicitState.Twist.Description));
        Assert.Equal(TwistFactory.CreateDefault().Id, explicitState.Twist.Id);
        GridAssert.AreEqual(
            TestBoards.Grid([2, 2, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0], [0, 0, 0, 0]),
            explicitState.Board.Grid);
        Assert.Equal(GameState.InitialTileCount, CountNonZero(explicitState.Board.Grid));
        Assert.Equal(4, scripted.NextCalls.Count);
        Assert.Equal((0, 16), scripted.NextCalls[0]);
        Assert.Equal((0, 100), scripted.NextCalls[1]);
        Assert.Equal((0, 15), scripted.NextCalls[2]);
        Assert.Equal((0, 100), scripted.NextCalls[3]);
        Assert.Equal(0, explicitState.MoveCount);
        Assert.Equal(0, explicitState.CurrentScore);
        Assert.Equal(0, explicitState.HighScore);
        Assert.Equal(0, explicitState.History.Count);
        Assert.False(explicitState.IsGameOver);
        Assert.Null(explicitState.LastMoveResult);
        Assert.Empty(explicitState.LastUnlockedAchievements);

        // ASSERT (fully defaulted constructor)
        Assert.NotNull(defaultState.Random);
        Assert.NotNull(defaultState.Twist);
        Assert.False(string.IsNullOrEmpty(defaultState.Twist.Id));
        Assert.False(string.IsNullOrWhiteSpace(defaultState.Twist.DisplayName));
        Assert.False(string.IsNullOrWhiteSpace(defaultState.Twist.Description));
        Assert.Equal(GameState.InitialTileCount, CountNonZero(defaultState.Board.Grid));
        Assert.Equal(0, defaultState.MoveCount);
        Assert.Equal(0, defaultState.CurrentScore);
        Assert.Equal(0, defaultState.HighScore);
        Assert.False(defaultState.IsGameOver);
        Assert.Null(defaultState.LastMoveResult);
        Assert.Empty(defaultState.LastUnlockedAchievements);
    }

    /// <summary>
    /// Verifies that passing a null random source to <see cref="Board.SpawnTile"/>
    /// throws <see cref="ArgumentNullException"/> and leaves the board unchanged.
    /// </summary>
    [Fact]
    public void SpawnTile_NullRng_ThrowsArgumentNullExceptionAndLeavesBoardUnchanged()
    {
        // ARRANGE
        int[,] beforeGrid = TestBoards.SowRow_2240();
        var board = new Board(beforeGrid);
        Assert.True(board.HasEmptyCell());

        // ACT
        Exception? exception = Record.Exception(() => board.SpawnTile(null!));

        // ASSERT
        Assert.NotNull(exception);
        var argumentException = Assert.IsType<ArgumentNullException>(exception);
        Assert.Equal("rng", argumentException.ParamName);
        GridAssert.AreEqual(beforeGrid, board.Grid);
        Assert.Equal(2, board[0, 0]);
        Assert.Equal(2, board[0, 1]);
        Assert.Equal(4, board[0, 2]);
    }

    /// <summary>
    /// Verifies that two <see cref="SystemRandomSource"/> instances created with the same seed
    /// produce identical <see cref="SystemRandomSource.NextDouble"/> sequences and that every
    /// value lies in the [0.0, 1.0) interval.
    /// </summary>
    [Fact]
    public void SystemRandomSource_NextDouble_SameSeedProducesIdenticalSequenceInUnitInterval()
    {
        // ARRANGE
        const int seed = 424242;
        const int drawCount = 1000;
        var rngA = new SystemRandomSource(seed);
        var rngB = new SystemRandomSource(seed);
        var drawsA = new List<double>();
        var drawsB = new List<double>();

        // ACT
        for (int i = 0; i < drawCount; i++)
        {
            drawsA.Add(rngA.NextDouble());
            drawsB.Add(rngB.NextDouble());
        }

        // ASSERT
        Assert.Equal(drawCount, drawsA.Count);
        Assert.Equal(drawCount, drawsB.Count);
        Assert.Equal(drawsA, drawsB);
        foreach (double value in drawsA)
        {
            Assert.False(double.IsNaN(value));
            Assert.True(value >= 0.0, "NextDouble must be >= 0.0");
            Assert.True(value < 1.0, "NextDouble must be < 1.0");
        }

        Assert.True(drawsA.Distinct().Count() > 1);
    }

    /// <summary>
    /// Verifies that the parameterless <see cref="SystemRandomSource"/> constructor yields a
    /// usable source whose <see cref="SystemRandomSource.NextDouble"/> returns a value in [0.0, 1.0).
    /// </summary>
    [Fact]
    public void SystemRandomSource_ParameterlessConstructor_NextDouble_ReturnsValueInUnitInterval()
    {
        // ARRANGE
        var rng = new SystemRandomSource();

        // ACT
        double value = rng.NextDouble();

        // ASSERT
        Assert.False(double.IsNaN(value));
        Assert.True(value >= 0.0, "NextDouble must be >= 0.0");
        Assert.True(value < 1.0, "NextDouble must be < 1.0");
    }
}