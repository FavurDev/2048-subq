using The2048.App;
using The2048.App.Tests.TestHelpers;
using The2048.Core;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Verifies the animation data contract: per-tile motions, easing, sequenced timers,
/// score-delta pop state and value-scaled particles (finding GR-83c67bbf.1.4).
/// </summary>
public class AnimationStateTests
{
    private static TileMotion Find(AnimationState animation, int row, int col)
    {
        foreach (TileMotion motion in animation.ActiveMotions)
        {
            if (motion.DestinationRow == row && motion.DestinationCol == col)
            {
                return motion;
            }
        }

        throw new InvalidOperationException($"No TileMotion found for destination ({row}, {col}).");
    }

    [Fact]
    public void BeginMove_Left_DerivesMergeAndSlideMotions()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 2, 4 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert
        Assert.Equal(3, animation.ActiveMotions.Count);

        TileMotion merged = Find(animation, 0, 0);
        Assert.Equal(0, merged.SourceRow);
        Assert.Equal(2, merged.SourceCol);
        Assert.Equal(4, merged.Value);
        Assert.True(merged.IsMerged);
        Assert.False(merged.IsSpawned);
        Assert.Equal(0, merged.SecondarySourceRow);
        Assert.Equal(1, merged.SecondarySourceCol);
        Assert.True(merged.HasSecondarySource);

        TileMotion slide = Find(animation, 0, 1);
        Assert.Equal(0, slide.SourceRow);
        Assert.Equal(3, slide.SourceCol);
        Assert.Equal(4, slide.Value);
        Assert.False(slide.IsMerged);
        Assert.False(slide.IsSpawned);
        Assert.False(slide.HasSecondarySource);

        TileMotion spawned = Find(animation, 3, 3);
        Assert.Equal(3, spawned.SourceRow);
        Assert.Equal(3, spawned.SourceCol);
        Assert.Equal(2, spawned.Value);
        Assert.True(spawned.IsSpawned);
        Assert.False(spawned.IsMerged);
        Assert.False(spawned.HasSecondarySource);
    }

    [Fact]
    public void BeginMove_Right_DerivesMergeAndSlideMotions()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 2, 4 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Right, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Right);

        // Assert
        TileMotion stationary = Find(animation, 0, 3);
        Assert.Equal(0, stationary.SourceRow);
        Assert.Equal(3, stationary.SourceCol);
        Assert.Equal(4, stationary.Value);
        Assert.False(stationary.IsMerged);

        TileMotion merged = Find(animation, 0, 2);
        Assert.Equal(0, merged.SourceRow);
        Assert.Equal(1, merged.SourceCol);
        Assert.Equal(0, merged.SecondarySourceRow);
        Assert.Equal(2, merged.SecondarySourceCol);
        Assert.Equal(4, merged.Value);
        Assert.True(merged.IsMerged);

        TileMotion spawned = Find(animation, 3, 3);
        Assert.True(spawned.IsSpawned);
    }

    [Fact]
    public void BeginMove_Up_DerivesMergeAndSlideMotions()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 0, 0, 0 },
            { 2, 0, 0, 0 },
            { 2, 0, 0, 0 },
            { 4, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Up, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Up);

        // Assert
        TileMotion merged = Find(animation, 0, 0);
        Assert.Equal(2, merged.SourceRow);
        Assert.Equal(0, merged.SourceCol);
        Assert.Equal(4, merged.Value);
        Assert.True(merged.IsMerged);
        Assert.Equal(1, merged.SecondarySourceRow);
        Assert.Equal(0, merged.SecondarySourceCol);

        TileMotion slide = Find(animation, 1, 0);
        Assert.Equal(3, slide.SourceRow);
        Assert.Equal(0, slide.SourceCol);
        Assert.Equal(4, slide.Value);
        Assert.False(slide.IsMerged);

        TileMotion spawned = Find(animation, 3, 3);
        Assert.True(spawned.IsSpawned);
    }

    [Fact]
    public void BeginMove_Down_DerivesMergeAndSlideMotions()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 0, 0, 0 },
            { 2, 0, 0, 0 },
            { 2, 0, 0, 0 },
            { 4, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Down, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Down);

        // Assert
        TileMotion stationary = Find(animation, 3, 0);
        Assert.Equal(3, stationary.SourceRow);
        Assert.Equal(0, stationary.SourceCol);
        Assert.Equal(4, stationary.Value);
        Assert.False(stationary.IsMerged);

        TileMotion merged = Find(animation, 2, 0);
        Assert.Equal(1, merged.SourceRow);
        Assert.Equal(0, merged.SourceCol);
        Assert.Equal(4, merged.Value);
        Assert.True(merged.IsMerged);
        Assert.Equal(2, merged.SecondarySourceRow);
        Assert.Equal(0, merged.SecondarySourceCol);

        TileMotion spawned = Find(animation, 3, 3);
        Assert.True(spawned.IsSpawned);
    }

    [Fact]
    public void BeginMove_MergedTile_OriginIsTheFarthestSource()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 0, 2, 2 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert
        TileMotion motion = Assert.Single(animation.ActiveMotions);
        Assert.Equal(0, motion.DestinationRow);
        Assert.Equal(0, motion.DestinationCol);
        Assert.Equal(0, motion.SourceRow);
        Assert.Equal(3, motion.SourceCol);
        Assert.Equal(0, motion.SecondarySourceRow);
        Assert.Equal(2, motion.SecondarySourceCol);
        Assert.Equal(4, motion.Value);
        Assert.True(motion.IsMerged);
        Assert.False(motion.IsSpawned);
    }

    [Fact]
    public void BeginMove_FullRowOfTwos_ProducesTwoMerges_WithFarthestOrigins()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 2, 2, 2, 2 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert
        Assert.Equal(2, animation.ActiveMotions.Count);

        TileMotion first = Find(animation, 0, 0);
        Assert.Equal(0, first.SourceRow);
        Assert.Equal(1, first.SourceCol);
        Assert.Equal(0, first.SecondarySourceRow);
        Assert.Equal(0, first.SecondarySourceCol);
        Assert.Equal(4, first.Value);
        Assert.True(first.IsMerged);

        TileMotion second = Find(animation, 0, 1);
        Assert.Equal(0, second.SourceRow);
        Assert.Equal(3, second.SourceCol);
        Assert.Equal(0, second.SecondarySourceRow);
        Assert.Equal(2, second.SecondarySourceCol);
        Assert.Equal(4, second.Value);
        Assert.True(second.IsMerged);
    }

    [Fact]
    public void BeginMove_StationaryTile_HasSourceEqualToDestination()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 2, 4, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert
        TileMotion first = Find(animation, 0, 0);
        Assert.Equal(0, first.SourceRow);
        Assert.Equal(0, first.SourceCol);
        Assert.False(first.IsMerged);
        Assert.False(first.IsSpawned);
        Assert.False(first.HasSecondarySource);

        TileMotion second = Find(animation, 0, 1);
        Assert.Equal(0, second.SourceRow);
        Assert.Equal(1, second.SourceCol);
        Assert.False(second.IsMerged);
        Assert.False(second.IsSpawned);
        Assert.False(second.HasSecondarySource);
    }

    [Fact]
    public void BeginMove_WithNullPreviousGrid_ProducesOnlyTheSpawnMotion()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, null, Direction.Left);

        // Assert
        TileMotion motion = Assert.Single(animation.ActiveMotions);
        Assert.Equal(3, motion.DestinationRow);
        Assert.Equal(3, motion.DestinationCol);
        Assert.Equal(3, motion.SourceRow);
        Assert.Equal(3, motion.SourceCol);
        Assert.Equal(2, motion.Value);
        Assert.True(motion.IsSpawned);
    }

    [Fact]
    public void BeginMove_WithNullResult_LeavesStateUnchanged()
    {
        // Arrange
        var animation = new AnimationState();

        // Act
        animation.BeginMove(null!, new int[4, 4], Direction.Left);

        // Assert
        Assert.False(animation.IsAnimating);
        Assert.Equal(1.0, animation.MoveProgress);
        Assert.Equal(0, animation.ActiveMotions.Count);
        Assert.Equal(0, animation.Particles.Count);
        Assert.Equal(0, animation.ScoreDelta);
    }

    [Fact]
    public void BeginMove_SecondCall_ResetsAllTimersAndLists()
    {
        // Arrange
        int[,] firstGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult firstResult = AppStateFactory.SlideWithSpawn(firstGrid, Direction.Left, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();
        animation.BeginMove(firstResult, firstGrid, Direction.Left);
        animation.Update(200);

        int[,] secondGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult secondResult = AppStateFactory.SlideWithSpawn(secondGrid, Direction.Left, null);

        // Act
        animation.BeginMove(secondResult, secondGrid, Direction.Left);

        // Assert
        Assert.Equal(0.0, animation.MoveProgress);
        Assert.Equal(1.0, animation.MergePulseProgress);
        Assert.Equal(1.0, animation.EasedMergePulseProgress);
        Assert.Equal(1.0, animation.SpawnProgress);
        Assert.Equal(1.0, animation.EasedSpawnProgress);
        Assert.Equal(0, animation.ScoreDelta);
        Assert.Equal(0, animation.ActiveMerges.Count);
        Assert.Equal(0, animation.Particles.Count);
        TileMotion motion = Assert.Single(animation.ActiveMotions);
        Assert.Equal(0, motion.DestinationRow);
        Assert.Equal(0, motion.DestinationCol);
        Assert.Equal(0, motion.SourceRow);
        Assert.Equal(1, motion.SourceCol);
    }

    [Fact]
    public void BeginMove_WithNullSpawn_HasNoSpawnMotion()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert
        Assert.All(animation.ActiveMotions, motion => Assert.False(motion.IsSpawned));
        Assert.Equal(1.0, animation.SpawnProgress);
        Assert.Equal(1.0, animation.EasedSpawnProgress);
        Assert.True(animation.IsAnimating);
    }

    [Fact]
    public void BeginMove_IdenticalInputs_ProduceIdenticalParticles()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        var first = new AnimationState();
        var second = new AnimationState();

        // Act
        first.BeginMove(result, previousGrid, Direction.Left);
        second.BeginMove(result, previousGrid, Direction.Left);

        // Assert
        Assert.Equal(first.Particles, second.Particles);
        Assert.Equal(first.ActiveMotions, second.ActiveMotions);
    }

    [Fact]
    public void EaseOutCubic_HasZeroAndOneEndpoints_AndIsNonLinear()
    {
        // Act
        double e0 = AnimationState.EaseOutCubic(0.0);
        double e25 = AnimationState.EaseOutCubic(0.25);
        double e50 = AnimationState.EaseOutCubic(0.5);
        double e75 = AnimationState.EaseOutCubic(0.75);
        double e100 = AnimationState.EaseOutCubic(1.0);

        // Assert
        Assert.Equal(0.0, e0, 9);
        Assert.Equal(0.578125, e25, 9);
        Assert.Equal(0.875, e50, 9);
        Assert.Equal(0.984375, e75, 9);
        Assert.Equal(1.0, e100, 9);
        Assert.True(e50 > 0.5);
    }

    [Fact]
    public void EaseOutCubic_ClampsOutOfRange_AndTreatsNaNAsZero()
    {
        // Act / Assert
        Assert.Equal(0.0, AnimationState.EaseOutCubic(-0.5));
        Assert.Equal(1.0, AnimationState.EaseOutCubic(1.5));
        Assert.Equal(0.0, AnimationState.EaseOutCubic(double.NaN));
    }

    [Fact]
    public void Update_EasedMoveProgress_IsGreaterThanRawProgressAtHalfDuration()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Act
        animation.Update(60);

        // Assert
        Assert.Equal(0.5, animation.MoveProgress, 9);
        Assert.Equal(0.875, animation.EasedMoveProgress, 9);
        Assert.True(animation.EasedMoveProgress > animation.MoveProgress);

        // Act
        animation.Update(60);

        // Assert
        Assert.Equal(1.0, animation.MoveProgress, 9);
        Assert.Equal(1.0, animation.EasedMoveProgress, 9);
    }

    [Fact]
    public void Update_TimersRunSequentially_SlideThenMergePulseAndSpawn()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert (initial)
        Assert.Equal(0.0, animation.MoveProgress);
        Assert.Equal(0.0, animation.EasedMoveProgress);
        Assert.Equal(0.0, animation.MergePulseProgress);
        Assert.Equal(0.0, animation.SpawnProgress);
        Assert.Equal(1, animation.ActiveMerges.Count);
        Assert.True(animation.IsAnimating);

        // Act
        animation.Update(120);

        // Assert
        Assert.Equal(1.0, animation.MoveProgress);
        Assert.Equal(1.0, animation.EasedMoveProgress);
        Assert.Equal(0.0, animation.MergePulseProgress);
        Assert.Equal(0.0, animation.EasedMergePulseProgress);
        Assert.Equal(0.0, animation.SpawnProgress);
        Assert.True(animation.IsAnimating);

        // Act
        animation.Update(90);

        // Assert
        Assert.Equal(0.5, animation.MergePulseProgress);
        Assert.Equal(0.875, animation.EasedMergePulseProgress);
        Assert.Equal(0.75, animation.SpawnProgress);
        Assert.Equal(0.984375, animation.EasedSpawnProgress);
        Assert.True(animation.IsAnimating);

        // Act
        animation.Update(90);

        // Assert
        Assert.Equal(1.0, animation.MergePulseProgress);
        Assert.Equal(0, animation.ActiveMerges.Count);
        Assert.Equal(1.0, animation.SpawnProgress);
        Assert.True(animation.IsAnimating);

        // Act
        animation.Update(100);

        // Assert
        Assert.Equal(0, animation.Particles.Count);
        Assert.False(animation.IsAnimating);
    }

    [Fact]
    public void IsAnimating_FreshInstance_IsFalse_AndAllProgressIsOne()
    {
        // Arrange
        var animation = new AnimationState();

        // Assert
        Assert.False(animation.IsAnimating);
        Assert.Equal(1.0, animation.MoveProgress);
        Assert.Equal(1.0, animation.EasedMoveProgress);
        Assert.Equal(1.0, animation.MergePulseProgress);
        Assert.Equal(1.0, animation.EasedMergePulseProgress);
        Assert.Equal(1.0, animation.SpawnProgress);
        Assert.Equal(1.0, animation.EasedSpawnProgress);
        Assert.Equal(1.0, animation.ScorePopProgress);
        Assert.Equal(1.0, animation.EasedScorePopProgress);
        Assert.Equal(0, animation.ScoreDelta);
        Assert.Equal(0, animation.ActiveMotions.Count);
        Assert.Equal(0, animation.ActiveMerges.Count);
        Assert.Equal(0, animation.Particles.Count);
        Assert.Null(animation.ActiveToastName);
        Assert.Equal(0.0, animation.ToastOpacity);
    }

    [Fact]
    public void IsAnimating_IncludesScorePop_WhenThereAreNoMergesOrSpawn()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult slide = new Board(previousGrid).Slide(Direction.Left);
        var result = new MoveResult(slide.NewGrid, 2, slide.BoardChanged, slide.Merges, null);
        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Act
        animation.Update(120);

        // Assert
        Assert.Equal(0.3, animation.ScorePopProgress, 9);
        Assert.True(animation.IsAnimating);

        // Act
        animation.Update(280);

        // Assert
        Assert.Equal(1.0, animation.ScorePopProgress);
        Assert.False(animation.IsAnimating);
    }

    [Fact]
    public void Clear_ResetsEveryTimerAndListToRest()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);
        animation.EnqueueToast("First Merge", "Merge two tiles to create a 4.");
        animation.Update(50);

        // Act
        animation.Clear();

        // Assert
        Assert.False(animation.IsAnimating);
        Assert.Equal(1.0, animation.MoveProgress);
        Assert.Equal(1.0, animation.EasedMoveProgress);
        Assert.Equal(1.0, animation.MergePulseProgress);
        Assert.Equal(1.0, animation.EasedMergePulseProgress);
        Assert.Equal(1.0, animation.SpawnProgress);
        Assert.Equal(1.0, animation.EasedSpawnProgress);
        Assert.Equal(1.0, animation.ScorePopProgress);
        Assert.Equal(1.0, animation.EasedScorePopProgress);
        Assert.Equal(0, animation.ScoreDelta);
        Assert.Equal(0, animation.ActiveMerges.Count);
        Assert.Equal(0, animation.ActiveMotions.Count);
        Assert.Equal(0, animation.Particles.Count);
        Assert.Null(animation.ActiveToastName);
        Assert.Equal(0.0, animation.ToastOpacity);

        // Act / Assert (idempotent)
        Exception? exception = Record.Exception(() => animation.Clear());
        Assert.Null(exception);
    }

    [Fact]
    public void ScoreDeltaPop_ProgressesOverScorePopMs()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 2, 2, 4, 4 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert (initial)
        Assert.Equal(12, animation.ScoreDelta);
        Assert.Equal(0.0, animation.ScorePopProgress);
        Assert.Equal(0.0, animation.EasedScorePopProgress);

        // Act
        animation.Update(200);

        // Assert
        Assert.Equal(0.5, animation.ScorePopProgress);
        Assert.Equal(0.875, animation.EasedScorePopProgress);

        // Act
        animation.Update(200);

        // Assert
        Assert.Equal(1.0, animation.ScorePopProgress);
        Assert.Equal(1.0, animation.EasedScorePopProgress);
    }

    [Fact]
    public void BeginMove_WithZeroScoreDelta_ReportsNoScorePop()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Assert
        Assert.Equal(0, animation.ScoreDelta);
        Assert.Equal(1.0, animation.ScorePopProgress);
        Assert.Equal(1.0, animation.EasedScorePopProgress);
    }

    [Theory]
    [InlineData(4, 8, 30.0, 4.0)]
    [InlineData(8, 10, 36.0, 4.6)]
    [InlineData(16, 12, 42.0, 5.2)]
    [InlineData(32, 14, 48.0, 5.8)]
    [InlineData(64, 16, 54.0, 6.4)]
    [InlineData(128, 16, 54.0, 6.4)]
    [InlineData(2048, 16, 54.0, 6.4)]
    public void Particles_ScaleWithMergeValue(int value, int expectedCount, double expectedRingRadius, double expectedLargeRadius)
    {
        // Arrange
        int[,] grid =
        {
            { value, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        var result = new MoveResult(grid, 0, true, new[] { new MergeEvent(0, 0, value) }, null);
        var animation = new AnimationState();

        // Act
        animation.BeginMove(result, null, Direction.Left);

        // Assert
        IReadOnlyList<Particle> particles = animation.Particles;
        Assert.Equal(expectedCount, particles.Count);
        foreach (Particle particle in particles)
        {
            double dx = particle.X - 170.0;
            double dy = particle.Y - 210.0;
            double distance = Math.Sqrt((dx * dx) + (dy * dy));
            Assert.Equal(expectedRingRadius, distance, 3);
        }

        Assert.Equal(expectedLargeRadius, particles[0].Radius, 2);
        Assert.Equal(expectedLargeRadius * 0.75, particles[1].Radius, 2);
        Assert.All(particles, particle => Assert.Equal(255, particle.Alpha));
        Assert.Equal(170 + expectedRingRadius, particles[0].X, 2);
        Assert.Equal(210.0, particles[0].Y, 2);
    }

    [Fact]
    public void Particles_FadeAndDriftOutward_DuringLifetime()
    {
        // Arrange
        int[,] grid =
        {
            { 4, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        var result = new MoveResult(grid, 0, true, new[] { new MergeEvent(0, 0, 4) }, null);
        var animation = new AnimationState();
        animation.BeginMove(result, null, Direction.Left);
        Particle initial = animation.Particles[0];
        Assert.Equal(200.0, initial.X, 2);
        Assert.Equal(210.0, initial.Y, 2);
        Assert.Equal(4.0, initial.Radius, 2);
        Assert.Equal(255, initial.Alpha);

        // Act
        animation.Update(200);

        // Assert
        Particle particle = animation.Particles[0];
        Assert.Equal(223, particle.Alpha);
        Assert.Equal(242.0, particle.X, 2);
        Assert.Equal(210.0, particle.Y, 2);
        Assert.True(particle.Radius < initial.Radius);
        double initialDistance = Math.Sqrt(
            Math.Pow(initial.X - 170.0, 2) + Math.Pow(initial.Y - 210.0, 2));
        double driftedDistance = Math.Sqrt(
            Math.Pow(particle.X - 170.0, 2) + Math.Pow(particle.Y - 210.0, 2));
        Assert.True(driftedDistance > initialDistance);

        // Act
        animation.Update(100);

        // Assert
        Particle faded = animation.Particles[0];
        Assert.True(faded.Alpha < particle.Alpha);
    }

    [Fact]
    public void Update_NegativeZeroOrNaN_DoesNotAdvance()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, new TileSpawn(3, 3, 2));
        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);
        int initialParticleCount = animation.Particles.Count;

        // Act
        animation.Update(-100);
        animation.Update(0);
        animation.Update(double.NaN);

        // Assert
        Assert.Equal(0.0, animation.MoveProgress);
        Assert.Equal(0.0, animation.ScorePopProgress);
        Assert.Equal(400.0, animation.Particles[0].RemainingMs);
        Assert.Equal(initialParticleCount, animation.Particles.Count);
    }

    [Fact]
    public void ActiveMerges_ClearedWhenMergePulseCompletes()
    {
        // Arrange
        int[,] previousGrid =
        {
            { 0, 2, 2, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
            { 0, 0, 0, 0 },
        };
        MoveResult result = AppStateFactory.SlideWithSpawn(previousGrid, Direction.Left, null);
        var animation = new AnimationState();
        animation.BeginMove(result, previousGrid, Direction.Left);

        // Act
        animation.Update(120);

        // Assert
        Assert.Equal(1, animation.ActiveMerges.Count);

        // Act
        animation.Update(180);

        // Assert
        Assert.Equal(0, animation.ActiveMerges.Count);
        Assert.Equal(1.0, animation.MergePulseProgress);
    }
}