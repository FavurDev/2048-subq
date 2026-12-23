using The2048.Core;

namespace The2048.App;

/// <summary>
/// Describes how one destination tile arrived in its final cell: where it came from, its final
/// value, and whether it is the result of a merge or a spawn.
/// </summary>
/// <param name="DestinationRow">Destination row in the post-move grid, 0 through 3.</param>
/// <param name="DestinationCol">Destination column in the post-move grid, 0 through 3.</param>
/// <param name="SourceRow">Source row of the animated origin, 0 through 3.</param>
/// <param name="SourceCol">Source column of the animated origin, 0 through 3.</param>
/// <param name="Value">Tile value at the destination (twice a source value for merges).</param>
/// <param name="IsMerged">
/// <see langword="true"/> when the destination cell is the result of a merge;
/// <paramref name="SourceRow"/>/<paramref name="SourceCol"/> is then the farthest merge source.
/// </param>
/// <param name="IsSpawned"><see langword="true"/> for the newly spawned tile of the move.</param>
/// <param name="SecondarySourceRow">Row of the other merge source, or -1 when there is none.</param>
/// <param name="SecondarySourceCol">Column of the other merge source, or -1 when there is none.</param>
public readonly record struct TileMotion(
    int DestinationRow,
    int DestinationCol,
    int SourceRow,
    int SourceCol,
    int Value,
    bool IsMerged,
    bool IsSpawned,
    int SecondarySourceRow,
    int SecondarySourceCol)
{
    /// <summary>
    /// Gets a value indicating whether this motion records a second merge source
    /// (<see cref="SecondarySourceRow"/> and <see cref="SecondarySourceCol"/> are both non-negative).
    /// </summary>
    public bool HasSecondarySource => SecondarySourceRow >= 0 && SecondarySourceCol >= 0;
}

/// <summary>
/// One render-only particle emitted by a merge: an absolute client-pixel center, a radius, an RGB
/// color, the remaining lifetime used to shrink and expire it, its current alpha and its outward
/// drift velocity.
/// </summary>
/// <param name="X">Absolute client X coordinate of the particle center, in pixels.</param>
/// <param name="Y">Absolute client Y coordinate of the particle center, in pixels.</param>
/// <param name="Radius">Current radius in pixels; shrinks proportionally with the remaining lifetime.</param>
/// <param name="Red">Red component, 0 through 255.</param>
/// <param name="Green">Green component, 0 through 255.</param>
/// <param name="Blue">Blue component, 0 through 255.</param>
/// <param name="RemainingMs">Remaining lifetime in milliseconds; the particle expires at zero or below.</param>
/// <param name="Alpha">Current alpha, 0 through 255 (eased fade); defaults to 255 (opaque).</param>
/// <param name="VelocityX">Outward drift speed along X in pixels per millisecond; defaults to 0.</param>
/// <param name="VelocityY">Outward drift speed along Y in pixels per millisecond; defaults to 0.</param>
public readonly record struct Particle(
    float X,
    float Y,
    float Radius,
    int Red,
    int Green,
    int Blue,
    double RemainingMs,
    int Alpha = 255,
    float VelocityX = 0.0f,
    float VelocityY = 0.0f);

/// <summary>
/// Holds all transient, render-only feedback state for the GUI: the move, merge, spawn and score
/// animation timers, the per-destination tile motions, the deterministic value-scaled particle
/// bursts generated from a <see cref="MoveResult"/>, and the FIFO queue of achievement toasts.
/// It never touches game state and never calls a Core mutator.
/// </summary>
/// <remarks>
/// Every transition is deterministic: tile motions are derived from the pre-move grid by
/// reproducing the exact <see cref="Board.Slide"/> traversal, and particle angles, radii and colors
/// come from constants only, so identical inputs always produce identical
/// <see cref="ActiveMotions"/> and <see cref="Particles"/>. Timers are driven exclusively by
/// <see cref="Update"/> (no wall clock, no randomness). A fresh or cleared instance is at rest:
/// <see cref="IsAnimating"/> is <see langword="false"/> and every progress value is <c>1.0</c>.
/// </remarks>
public sealed class AnimationState
{
    /// <summary>Duration of the slide (move) animation in milliseconds.</summary>
    public const int MoveAnimationMs = 120;

    /// <summary>Duration of the merge pulse in milliseconds; starts after the slide completes.</summary>
    public const int MergePulseMs = 180;

    /// <summary>Duration of the spawn-in animation in milliseconds; starts after the slide completes.</summary>
    public const int SpawnAnimationMs = 120;

    /// <summary>Duration of the score-delta pop in milliseconds; runs concurrently with the slide.</summary>
    public const int ScorePopMs = 400;

    /// <summary>Lifetime of a single merge particle in milliseconds.</summary>
    public const int ParticleLifetimeMs = 400;

    /// <summary>Full-opacity duration of an achievement toast in milliseconds.</summary>
    public const int ToastDurationMs = 2500;

    /// <summary>Fade-out duration of an achievement toast in milliseconds.</summary>
    public const int ToastFadeMs = 300;

    private const int ParticlesPerMerge = 8;
    private const int ParticlesPerValueTier = 2;
    private const int MaxMergeValueTier = 4;

    // Fixed ADR-009 layout values, mirrored privately in Renderer so the two files never reference each other.
    private const int GridOriginX = 110;
    private const int GridOriginY = 150;
    private const int GridPadding = 5;
    private const int CellSize = 110;
    private const int CellGap = 10;

    private const float ParticleRingRadius = 30.0f;
    private const float ParticleRingStep = 6.0f;
    private const float ParticleLargeRadius = 4.0f;
    private const float ParticleSmallRadius = 3.0f;
    private const float ParticleRadiusTierStep = 0.15f;
    private const float ParticleDriftSpeedPxPerMs = 0.12f;
    private const int ParticleAccentRed = 0xE9;
    private const int ParticleAccentGreen = 0x45;
    private const int ParticleAccentBlue = 0x60;
    private const int ParticleAccentAltRed = 0xF2;
    private const int ParticleAccentAltGreen = 0xB1;
    private const int ParticleAccentAltBlue = 0x79;

    private readonly List<TileMotion> _activeMotions = new();
    private readonly List<MergeEvent> _activeMerges = new();
    private readonly List<Particle> _particles = new();
    private readonly Queue<ToastItem> _toastQueue = new();

    // Every timer rests at its duration so a fresh instance reports progress == 1.0 and
    // IsAnimating == false; BeginMove resets the timers that its new move uses.
    private double _moveElapsedMs = MoveAnimationMs;
    private double _mergeElapsedMs = MergePulseMs;
    private double _spawnElapsedMs = SpawnAnimationMs;
    private bool _spawnActive;
    private double _scorePopElapsedMs = ScorePopMs;
    private int _scoreDelta;
    private double _toastElapsedMs;

    private readonly record struct ToastItem(string Name, string Description);

    /// <summary>
    /// Gets a value indicating whether any animation is still in progress: the slide timer is
    /// running, merges are pulsing, a spawn-in is active, a score pop is running, particles are
    /// alive, or toasts are queued.
    /// </summary>
    public bool IsAnimating =>
        _moveElapsedMs < MoveAnimationMs
        || _activeMerges.Count > 0
        || _spawnActive
        || (_scoreDelta > 0 && _scorePopElapsedMs < ScorePopMs)
        || _particles.Count > 0
        || _toastQueue.Count > 0;

    /// <summary>
    /// Gets the raw normalized slide progress, clamped to 0.0 through 1.0. A fresh or cleared
    /// instance reports 1.0 (at rest).
    /// </summary>
    public double MoveProgress => Clamp01(_moveElapsedMs / MoveAnimationMs);

    /// <summary>Gets the eased slide progress, <see cref="EaseOutCubic"/> applied to <see cref="MoveProgress"/>.</summary>
    public double EasedMoveProgress => EaseOutCubic(MoveProgress);

    /// <summary>
    /// Gets the raw normalized merge-pulse progress, clamped to 0.0 through 1.0. A fresh or cleared
    /// instance reports 1.0 (at rest).
    /// </summary>
    public double MergePulseProgress => Clamp01(_mergeElapsedMs / MergePulseMs);

    /// <summary>Gets the eased merge-pulse progress, <see cref="EaseOutCubic"/> applied to <see cref="MergePulseProgress"/>.</summary>
    public double EasedMergePulseProgress => EaseOutCubic(MergePulseProgress);

    /// <summary>
    /// Gets the raw normalized spawn-in progress, clamped to 0.0 through 1.0. A fresh or cleared
    /// instance reports 1.0 (at rest).
    /// </summary>
    public double SpawnProgress => Clamp01(_spawnElapsedMs / SpawnAnimationMs);

    /// <summary>Gets the eased spawn-in progress, <see cref="EaseOutCubic"/> applied to <see cref="SpawnProgress"/>.</summary>
    public double EasedSpawnProgress => EaseOutCubic(SpawnProgress);

    /// <summary>
    /// Gets the raw normalized score-pop progress, clamped to 0.0 through 1.0. Reports 1.0 when
    /// there is no positive score delta (no pop is shown).
    /// </summary>
    public double ScorePopProgress => _scoreDelta <= 0 ? 1.0 : Clamp01(_scorePopElapsedMs / ScorePopMs);

    /// <summary>Gets the eased score-pop progress, <see cref="EaseOutCubic"/> applied to <see cref="ScorePopProgress"/>.</summary>
    public double EasedScorePopProgress => EaseOutCubic(ScorePopProgress);

    /// <summary>Gets the non-negative score delta of the current move; 0 at rest.</summary>
    public int ScoreDelta => _scoreDelta;

    /// <summary>
    /// Gets the per-destination tile motions of the current move in traversal order (including the
    /// spawned tile when present). The list is a live read-only view; callers must only read it.
    /// </summary>
    public IReadOnlyList<TileMotion> ActiveMotions => _activeMotions;

    /// <summary>
    /// Gets the merges of the current move in <see cref="MoveResult.Merges"/> order.
    /// The list is a live read-only view; callers must only read it.
    /// </summary>
    public IReadOnlyList<MergeEvent> ActiveMerges => _activeMerges;

    /// <summary>
    /// Gets the current particles in merge order, in ascending particle-index order within each merge.
    /// The list is a live read-only view; callers must only read it.
    /// </summary>
    public IReadOnlyList<Particle> Particles => _particles;

    /// <summary>
    /// Gets the name of the active toast, or <see langword="null"/> when no toast is queued.
    /// </summary>
    public string? ActiveToastName => _toastQueue.Count == 0 ? null : _toastQueue.Peek().Name;

    /// <summary>
    /// Gets the description of the active toast, or <see langword="null"/> when no toast is queued.
    /// </summary>
    public string? ActiveToastDescription => _toastQueue.Count == 0 ? null : _toastQueue.Peek().Description;

    /// <summary>
    /// Gets the active toast opacity, clamped to the range 0.0 through 1.0: 1.0 for the first
    /// <see cref="ToastDurationMs"/> milliseconds, then linearly fading to 0.0 over <see cref="ToastFadeMs"/>.
    /// Returns 0.0 when no toast is queued.
    /// </summary>
    public double ToastOpacity
    {
        get
        {
            if (_toastQueue.Count == 0)
            {
                return 0.0;
            }

            if (_toastElapsedMs <= ToastDurationMs)
            {
                return 1.0;
            }

            return Clamp01(1.0 - ((_toastElapsedMs - ToastDurationMs) / ToastFadeMs));
        }
    }

    /// <summary>
    /// Applies the shared ease-out cubic curve: <c>1 - (1 - p)^3</c> with <paramref name="progress"/>
    /// clamped to 0.0 through 1.0 (NaN becomes 0.0).
    /// </summary>
    /// <param name="progress">Raw progress, typically 0.0 through 1.0.</param>
    /// <returns>The eased progress: 0 -&gt; 0, 0.25 -&gt; 0.578125, 0.5 -&gt; 0.875, 1 -&gt; 1.</returns>
    public static double EaseOutCubic(double progress)
    {
        double clamped = Clamp01(progress);
        double inverse = 1.0 - clamped;
        return 1.0 - (inverse * inverse * inverse);
    }

    /// <summary>
    /// Clamps a value to the range 0.0 through 1.0; NaN becomes 0.0.
    /// </summary>
    /// <param name="value">The value to clamp.</param>
    /// <returns>The clamped value.</returns>
    // Keep in sync with Renderer.Clamp01: the two copies must stay identical.
    private static double Clamp01(double value)
    {
        if (double.IsNaN(value))
        {
            return 0.0;
        }

        if (value < 0.0)
        {
            return 0.0;
        }

        if (value > 1.0)
        {
            return 1.0;
        }

        return value;
    }

    /// <summary>
    /// Starts all feedback for one legal move: resets the timers and lists, records every merge
    /// with its value-scaled particle burst, derives per-destination tile motions from the
    /// pre-move grid, and adds the spawn motion when the result carries a spawned tile.
    /// The toast queue and its timer are left untouched.
    /// </summary>
    /// <param name="result">
    /// The result of the last legal move, or <see langword="null"/> (defensive: no state change).
    /// </param>
    /// <param name="previousGrid">
    /// The pre-move 4x4 board snapshot; <see langword="null"/> or a non-4x4 array produces no slide
    /// motions (the merge pulse, particles, score pop and spawn-in still run).
    /// </param>
    /// <param name="direction">The move direction used to reproduce the slide line traversal.</param>
    public void BeginMove(MoveResult result, int[,]? previousGrid, Direction direction)
    {
        if (result is null)
        {
            return;
        }

        _moveElapsedMs = 0.0;
        _activeMerges.Clear();
        _activeMotions.Clear();
        _particles.Clear();
        _spawnActive = false;

        _scoreDelta = Math.Max(0, result.ScoreDelta);
        _scorePopElapsedMs = _scoreDelta > 0 ? 0.0 : ScorePopMs;

        // IMPLEMENTATION DECISION: particle count, ring radius and particle size are scaled by the
        // merged value tier (8..16 particles, 30..54 px ring, 1.00..1.60 radius scale) so bigger
        // merges read stronger. Rationale: the finding asks for value-scaled feedback; deterministic
        // index-based angles avoid any randomness.
        IReadOnlyList<MergeEvent> merges = result.Merges;
        if (merges is not null)
        {
            for (int mergeIndex = 0; mergeIndex < merges.Count; mergeIndex++)
            {
                MergeEvent merge = merges[mergeIndex];
                _activeMerges.Add(merge);

                int tier = MergeValueTier(merge.Value);
                int count = ParticlesPerMerge + (tier * ParticlesPerValueTier);
                float ringRadius = ParticleRingRadius + (tier * ParticleRingStep);
                float radiusScale = 1.0f + (tier * ParticleRadiusTierStep);

                for (int particleIndex = 0; particleIndex < count; particleIndex++)
                {
                    _particles.Add(BuildParticle(merge, particleIndex, count, ringRadius, radiusScale));
                }
            }
        }

        _mergeElapsedMs = _activeMerges.Count > 0 ? 0.0 : MergePulseMs;

        if (previousGrid is not null && previousGrid.GetLength(0) == 4 && previousGrid.GetLength(1) == 4)
        {
            BuildMotions(previousGrid, direction);
        }

        TileSpawn? spawnedTile = result.SpawnedTileInfo;
        if (spawnedTile is not null)
        {
            TileSpawn spawn = spawnedTile.Value;
            _activeMotions.Add(new TileMotion(
                spawn.Row,
                spawn.Col,
                spawn.Row,
                spawn.Col,
                spawn.Value,
                IsMerged: false,
                IsSpawned: true,
                SecondarySourceRow: -1,
                SecondarySourceCol: -1));
            _spawnActive = true;
            _spawnElapsedMs = 0.0;
        }
        else
        {
            _spawnActive = false;
            _spawnElapsedMs = SpawnAnimationMs;
        }
    }

    /// <summary>
    /// Simulates the exact <see cref="Board.Slide"/> line compaction on <paramref name="previousGrid"/>
    /// to attribute every destination cell its source cell(s), recording one <see cref="TileMotion"/> per
    /// non-zero destination tile (merged pairs advance by two; the farthest source by Manhattan distance
    /// becomes the animated origin, ties pick the second source).
    /// </summary>
    /// <param name="previousGrid">The pre-move 4x4 grid.</param>
    /// <param name="direction">The move direction.</param>
    private void BuildMotions(int[,] previousGrid, Direction direction)
    {
        var entries = new List<(int Value, int Row, int Col)>(4);

        for (int lineIndex = 0; lineIndex < 4; lineIndex++)
        {
            entries.Clear();
            for (int step = 0; step < 4; step++)
            {
                (int row, int col) = LineCell(direction, lineIndex, step);
                int value = previousGrid[row, col];
                if (value != 0)
                {
                    entries.Add((value, row, col));
                }
            }

            int sourceIndex = 0;
            int targetSlot = 0;
            while (sourceIndex < entries.Count)
            {
                (int destRow, int destCol) = LineCell(direction, lineIndex, targetSlot);
                if (sourceIndex + 1 < entries.Count && entries[sourceIndex].Value == entries[sourceIndex + 1].Value)
                {
                    (int Value, int Row, int Col) sourceA = entries[sourceIndex];
                    (int Value, int Row, int Col) sourceB = entries[sourceIndex + 1];
                    int distanceA = Math.Abs(sourceA.Row - destRow) + Math.Abs(sourceA.Col - destCol);
                    int distanceB = Math.Abs(sourceB.Row - destRow) + Math.Abs(sourceB.Col - destCol);

                    // IMPLEMENTATION DECISION: when the two distances tie (not reachable for a real
                    // line) the second source becomes the animated origin, matching the blueprint's
                    // `distanceB >= distanceA` rule.
                    (int Value, int Row, int Col) origin;
                    (int Value, int Row, int Col) other;
                    if (distanceB >= distanceA)
                    {
                        origin = sourceB;
                        other = sourceA;
                    }
                    else
                    {
                        origin = sourceA;
                        other = sourceB;
                    }

                    _activeMotions.Add(new TileMotion(
                        destRow,
                        destCol,
                        origin.Row,
                        origin.Col,
                        sourceA.Value * 2,
                        IsMerged: true,
                        IsSpawned: false,
                        other.Row,
                        other.Col));
                    sourceIndex += 2;
                }
                else
                {
                    (int Value, int Row, int Col) source = entries[sourceIndex];
                    _activeMotions.Add(new TileMotion(
                        destRow,
                        destCol,
                        source.Row,
                        source.Col,
                        source.Value,
                        IsMerged: false,
                        IsSpawned: false,
                        SecondarySourceRow: -1,
                        SecondarySourceCol: -1));
                    sourceIndex += 1;
                }

                targetSlot++;
            }
        }
    }

    /// <summary>
    /// Maps a line position to its board cell using the exact traversal order of
    /// <see cref="Board.Slide"/>: Up scans rows top-to-bottom, Down bottom-to-top, Left columns
    /// left-to-right and Right right-to-left.
    /// </summary>
    /// <param name="direction">The move direction.</param>
    /// <param name="lineIndex">Line (row for Left/Right, column for Up/Down), 0 through 3.</param>
    /// <param name="step">Step along the line from the destination edge, 0 through 3.</param>
    /// <returns>The board coordinates of the cell.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="direction"/> is not a defined value.</exception>
    private static (int Row, int Col) LineCell(Direction direction, int lineIndex, int step)
    {
        switch (direction)
        {
            case Direction.Up:
                return (step, lineIndex);
            case Direction.Down:
                return (3 - step, lineIndex);
            case Direction.Left:
                return (lineIndex, step);
            case Direction.Right:
                return (lineIndex, 3 - step);
            default:
                throw new ArgumentException("Unknown direction.");
        }
    }

    /// <summary>
    /// Maps a merged tile value to a 0..4 tier by halving while greater than 4, capped at
    /// <see cref="MaxMergeValueTier"/>: 4 -&gt; 0, 8 -&gt; 1, 16 -&gt; 2, 32 -&gt; 3, 64+ -&gt; 4.
    /// </summary>
    /// <param name="value">The merged tile value.</param>
    /// <returns>The value tier, 0 through 4.</returns>
    private static int MergeValueTier(int value)
    {
        int tier = 0;
        int current = value;
        while (current > 4 && tier < MaxMergeValueTier)
        {
            current /= 2;
            tier++;
        }

        return tier;
    }

    /// <summary>
    /// Derives one deterministic particle for a merge using only constants: the angle is
    /// <c>2*PI*index/count</c>, even indices are large accent particles and odd indices are small
    /// accent-alt particles, and every particle drifts outward at
    /// <see cref="ParticleDriftSpeedPxPerMs"/> pixels per millisecond.
    /// </summary>
    /// <param name="merge">The merge event identifying the target cell.</param>
    /// <param name="particleIndex">Particle index, 0 through <paramref name="count"/> - 1.</param>
    /// <param name="count">Total particles for this merge, 8 through 16.</param>
    /// <param name="ringRadius">Distance from the cell center in pixels, 30 through 54.</param>
    /// <param name="radiusScale">Multiplier applied to the base particle radius, 1.00 through 1.60.</param>
    /// <returns>The generated <see cref="Particle"/>.</returns>
    private static Particle BuildParticle(
        MergeEvent merge,
        int particleIndex,
        int count,
        float ringRadius,
        float radiusScale)
    {
        double cellLeft = GridOriginX + GridPadding + (merge.Col * (double)(CellSize + CellGap));
        double cellTop = GridOriginY + GridPadding + (merge.Row * (double)(CellSize + CellGap));
        double centerX = cellLeft + (CellSize / 2.0);
        double centerY = cellTop + (CellSize / 2.0);
        double angleRadians = 2.0 * Math.PI * particleIndex / count;
        double cos = Math.Cos(angleRadians);
        double sin = Math.Sin(angleRadians);

        float x = (float)(centerX + (ringRadius * cos));
        float y = (float)(centerY + (ringRadius * sin));

        bool isLarge = particleIndex % 2 == 0;
        float baseRadius = isLarge ? ParticleLargeRadius : ParticleSmallRadius;
        float radius = baseRadius * radiusScale;
        float velocityX = (float)(ParticleDriftSpeedPxPerMs * cos);
        float velocityY = (float)(ParticleDriftSpeedPxPerMs * sin);

        return new Particle(
            x,
            y,
            radius,
            isLarge ? ParticleAccentRed : ParticleAccentAltRed,
            isLarge ? ParticleAccentGreen : ParticleAccentAltGreen,
            isLarge ? ParticleAccentBlue : ParticleAccentAltBlue,
            ParticleLifetimeMs,
            Alpha: 255,
            VelocityX: velocityX,
            VelocityY: velocityY);
    }

    /// <summary>
    /// Queues an achievement toast. Toasts are shown one at a time at full opacity for
    /// <see cref="ToastDurationMs"/>, then fade over <see cref="ToastFadeMs"/> before the next queued toast starts.
    /// </summary>
    /// <param name="name">The achievement name; <see langword="null"/> is coerced to an empty string.</param>
    /// <param name="description">The achievement description; <see langword="null"/> is coerced to an empty string.</param>
    public void EnqueueToast(string name, string description)
    {
        string safeName = name ?? string.Empty;
        string safeDescription = description ?? string.Empty;
        bool wasEmpty = _toastQueue.Count == 0;

        _toastQueue.Enqueue(new ToastItem(safeName, safeDescription));

        if (wasEmpty)
        {
            _toastElapsedMs = 0.0;
        }
    }

    /// <summary>
    /// Advances every animation clock by <paramref name="elapsedMilliseconds"/>: the slide clock
    /// consumes time first, the merge pulse and spawn-in clocks start after the slide completes,
    /// the score pop runs concurrently with the slide, particles drift, fade and shrink, and toasts
    /// expire and promote. A negative, zero or NaN value is treated as zero.
    /// </summary>
    /// <param name="elapsedMilliseconds">Elapsed time in milliseconds.</param>
    public void Update(double elapsedMilliseconds)
    {
        double delta = 0.0;
        if (!double.IsNaN(elapsedMilliseconds) && elapsedMilliseconds > 0.0)
        {
            delta = elapsedMilliseconds;
        }

        // 1. Slide clock: consumes time first; only the leftover advances the follow-up clocks.
        double remaining = delta;
        if (_moveElapsedMs < MoveAnimationMs)
        {
            double step = Math.Min(remaining, MoveAnimationMs - _moveElapsedMs);
            _moveElapsedMs += step;
            remaining -= step;
        }

        // 2. Merge pulse clock (starts after the slide completes).
        if (_activeMerges.Count > 0)
        {
            _mergeElapsedMs = Math.Min(_mergeElapsedMs + remaining, MergePulseMs);
            if (_mergeElapsedMs >= MergePulseMs)
            {
                _activeMerges.Clear();
            }
        }

        // 3. Spawn-in clock (starts after the slide completes).
        if (_spawnActive)
        {
            _spawnElapsedMs = Math.Min(_spawnElapsedMs + remaining, SpawnAnimationMs);
            if (_spawnElapsedMs >= SpawnAnimationMs)
            {
                _spawnActive = false;
            }
        }

        // 4. Score pop clock (runs concurrently with the slide).
        if (_scoreDelta > 0 && _scorePopElapsedMs < ScorePopMs)
        {
            _scorePopElapsedMs = Math.Min(_scorePopElapsedMs + delta, ScorePopMs);
        }

        // 5. Particles: drift outward with eased progress, fade and shrink; descending loop so
        // removing an expired particle does not skip its neighbour.
        for (int index = _particles.Count - 1; index >= 0; index--)
        {
            Particle particle = _particles[index];
            double oldRemaining = particle.RemainingMs;
            double newRemaining = oldRemaining - delta;
            if (newRemaining <= 0.0)
            {
                _particles.RemoveAt(index);
                continue;
            }

            double oldProgress = 1.0 - Clamp01(oldRemaining / ParticleLifetimeMs);
            double newProgress = 1.0 - Clamp01(newRemaining / ParticleLifetimeMs);
            double driftFactor = EaseOutCubic(newProgress) - EaseOutCubic(oldProgress);
            float newX = (float)(particle.X + (particle.VelocityX * ParticleLifetimeMs * driftFactor));
            float newY = (float)(particle.Y + (particle.VelocityY * ParticleLifetimeMs * driftFactor));
            int alpha = Math.Clamp(
                (int)Math.Round(255.0 * EaseOutCubic(Clamp01(newRemaining / ParticleLifetimeMs))),
                0,
                255);
            float radius = (float)(particle.Radius * (newRemaining / oldRemaining));

            _particles[index] = new Particle(
                newX,
                newY,
                radius,
                particle.Red,
                particle.Green,
                particle.Blue,
                newRemaining,
                alpha,
                particle.VelocityX,
                particle.VelocityY);
        }

        // 6. Toast queue: unchanged behavior.
        if (_toastQueue.Count > 0)
        {
            _toastElapsedMs += delta;
            double totalToastMs = ToastDurationMs + ToastFadeMs;
            while (_toastQueue.Count > 0 && _toastElapsedMs >= totalToastMs)
            {
                _toastQueue.Dequeue();
                _toastElapsedMs -= totalToastMs;
            }

            if (_toastQueue.Count == 0)
            {
                _toastElapsedMs = 0.0;
            }
        }
    }

    /// <summary>
    /// Cancels every animation timer and clears all motions, merges, particles and queued toasts,
    /// returning the instance to its idle state (every progress value is <c>1.0</c>,
    /// <see cref="IsAnimating"/> is <see langword="false"/>). Idempotent.
    /// </summary>
    public void Clear()
    {
        _moveElapsedMs = MoveAnimationMs;
        _mergeElapsedMs = MergePulseMs;
        _spawnElapsedMs = SpawnAnimationMs;
        _spawnActive = false;
        _scorePopElapsedMs = ScorePopMs;
        _scoreDelta = 0;
        _activeMerges.Clear();
        _activeMotions.Clear();
        _particles.Clear();
        _toastQueue.Clear();
        _toastElapsedMs = 0.0;
    }
}