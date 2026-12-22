using The2048.Core;

namespace The2048.App;

/// <summary>
/// One render-only particle emitted by a merge: an absolute client-pixel center, a radius, an RGB color
/// (no alpha; the renderer draws it opaque) and the remaining lifetime used to shrink and expire it.
/// </summary>
/// <param name="X">Absolute client X coordinate of the particle center, in pixels.</param>
/// <param name="Y">Absolute client Y coordinate of the particle center, in pixels.</param>
/// <param name="Radius">Current radius in pixels; shrinks proportionally with the remaining lifetime.</param>
/// <param name="Red">Red component, 0 through 255.</param>
/// <param name="Green">Green component, 0 through 255.</param>
/// <param name="Blue">Blue component, 0 through 255.</param>
/// <param name="RemainingMs">Remaining lifetime in milliseconds; the particle expires at zero or below.</param>
public readonly record struct Particle(
    float X,
    float Y,
    float Radius,
    int Red,
    int Green,
    int Blue,
    double RemainingMs);

/// <summary>
/// Holds all transient, render-only feedback state for the GUI: the move and merge animation timers, the
/// deterministic particle burst generated from a <see cref="MoveResult"/>, and the FIFO queue of achievement
/// toasts. It never touches game state and never calls a Core mutator.
/// </summary>
/// <remarks>
/// Particle generation is deterministic: fixed angles, radii and colors only, so identical
/// <see cref="MoveResult"/> inputs always produce identical <see cref="ActiveMerges"/> and
/// <see cref="Particles"/>. A fresh or cleared instance is at rest: <see cref="IsAnimating"/> is
/// <see langword="false"/> and <see cref="MoveProgress"/> is <c>1.0</c>.
/// </remarks>
public sealed class AnimationState
{
    /// <summary>Duration of the move settle animation in milliseconds.</summary>
    public const int MoveAnimationMs = 120;

    /// <summary>Duration of the merge pulse in milliseconds.</summary>
    public const int MergePulseMs = 180;

    /// <summary>Lifetime of a single merge particle in milliseconds.</summary>
    public const int ParticleLifetimeMs = 400;

    /// <summary>Full-opacity duration of an achievement toast in milliseconds.</summary>
    public const int ToastDurationMs = 2500;

    /// <summary>Fade-out duration of an achievement toast in milliseconds.</summary>
    public const int ToastFadeMs = 300;

    private const int ParticlesPerMerge = 8;

    // Fixed ADR-009 layout values, mirrored privately in Renderer so the two files never reference each other.
    private const int GridOriginX = 110;
    private const int GridOriginY = 150;
    private const int GridPadding = 5;
    private const int CellSize = 110;
    private const int CellGap = 10;

    private const float ParticleRingRadius = 30.0f;
    private const float ParticleLargeRadius = 4.0f;
    private const float ParticleSmallRadius = 3.0f;
    private const int ParticleAccentRed = 0xE9;
    private const int ParticleAccentGreen = 0x45;
    private const int ParticleAccentBlue = 0x60;
    private const int ParticleAccentAltRed = 0xF2;
    private const int ParticleAccentAltGreen = 0xB1;
    private const int ParticleAccentAltBlue = 0x79;

    private readonly List<MergeEvent> _activeMerges = new();
    private readonly List<Particle> _particles = new();
    private readonly Queue<ToastItem> _toastQueue = new();

    // Idle/rest starts at MoveAnimationMs so a fresh instance reports MoveProgress == 1.0 and
    // IsAnimating == false; BeginMove resets it to 0.0.
    private double _moveElapsedMs = MoveAnimationMs;
    private double _mergeElapsedMs;
    private double _toastElapsedMs;

    private readonly record struct ToastItem(string Name, string Description);

    /// <summary>
    /// Starts the move and merge animation for one legal move, records every merge reported by
    /// <paramref name="result"/> and rebuilds the deterministic particle burst (8 particles per merge).
    /// The toast queue and its timer are left untouched.
    /// </summary>
    /// <param name="result">
    /// The result of the last legal move, or <see langword="null"/> (defensive: no state change).
    /// </param>
    public void BeginMove(MoveResult result)
    {
        if (result is null)
        {
            return;
        }

        _moveElapsedMs = 0.0;
        _mergeElapsedMs = 0.0;
        _activeMerges.Clear();
        _particles.Clear();

        IReadOnlyList<MergeEvent> merges = result.Merges;
        if (merges is null)
        {
            return;
        }

        for (int mergeIndex = 0; mergeIndex < merges.Count; mergeIndex++)
        {
            MergeEvent merge = merges[mergeIndex];
            _activeMerges.Add(merge);

            for (int particleIndex = 0; particleIndex < ParticlesPerMerge; particleIndex++)
            {
                _particles.Add(BuildParticle(merge, particleIndex));
            }
        }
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
    /// Advances every animation timer by <paramref name="elapsedMilliseconds"/>, expires merges, particles and
    /// toasts, and promotes the next queued toast when the active one finishes. A negative, zero or NaN value is
    /// treated as zero.
    /// </summary>
    /// <param name="elapsedMilliseconds">Elapsed time in milliseconds.</param>
    public void Update(double elapsedMilliseconds)
    {
        double delta = 0.0;
        if (!double.IsNaN(elapsedMilliseconds) && elapsedMilliseconds > 0.0)
        {
            delta = elapsedMilliseconds;
        }

        if (_moveElapsedMs < MoveAnimationMs)
        {
            _moveElapsedMs = Math.Min(_moveElapsedMs + delta, MoveAnimationMs);
        }

        if (_activeMerges.Count > 0)
        {
            _mergeElapsedMs = Math.Min(_mergeElapsedMs + delta, MergePulseMs);
            if (_mergeElapsedMs >= MergePulseMs)
            {
                _activeMerges.Clear();
            }
        }

        // Descending loop so removing an expired particle does not skip its neighbour.
        for (int index = _particles.Count - 1; index >= 0; index--)
        {
            Particle particle = _particles[index];
            double oldRemaining = particle.RemainingMs;
            double newRemaining = oldRemaining - delta;
            if (newRemaining <= 0.0)
            {
                _particles.RemoveAt(index);
            }
            else
            {
                double scale = newRemaining / oldRemaining;
                _particles[index] = new Particle(
                    particle.X,
                    particle.Y,
                    (float)(particle.Radius * scale),
                    particle.Red,
                    particle.Green,
                    particle.Blue,
                    newRemaining);
            }
        }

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
    /// Cancels the move and merge animation and clears all particles and queued toasts, returning the
    /// instance to its idle state (<see cref="MoveProgress"/> is <c>1.0</c>, <see cref="IsAnimating"/> is
    /// <see langword="false"/>). Idempotent.
    /// </summary>
    public void Clear()
    {
        _moveElapsedMs = MoveAnimationMs;
        _mergeElapsedMs = 0.0;
        _activeMerges.Clear();
        _particles.Clear();
        _toastQueue.Clear();
        _toastElapsedMs = 0.0;
    }

    /// <summary>
    /// Gets a value indicating whether any animation is still in progress: the move timer has not
    /// reached <see cref="MoveAnimationMs"/>, merges are still pulsing, particles are alive, or toasts are queued.
    /// </summary>
    public bool IsAnimating =>
        _moveElapsedMs < MoveAnimationMs
        || _activeMerges.Count > 0
        || _particles.Count > 0
        || _toastQueue.Count > 0;

    /// <summary>
    /// Gets the normalized move-animation progress, clamped to the range 0.0 through 1.0.
    /// A fresh or cleared instance reports 1.0 (at rest).
    /// </summary>
    public double MoveProgress => Clamp01(_moveElapsedMs / MoveAnimationMs);

    /// <summary>
    /// Gets the merges of the current move in <see cref="MoveResult.Merges"/> order.
    /// The list is a live read-only view; callers must only read it.
    /// </summary>
    public IReadOnlyList<MergeEvent> ActiveMerges => _activeMerges;

    /// <summary>
    /// Gets the current particle burst in merge order, 8 particles per merge in ascending particle-index order.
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
    /// Derives one particle deterministically from a merge cell and a fixed particle index using only
    /// constants: 8 evenly spaced directions around the cell center, alternating radius and accent color.
    /// </summary>
    /// <param name="merge">The merge event identifying the target cell.</param>
    /// <param name="particleIndex">Particle index, 0 through 7.</param>
    /// <returns>The generated <see cref="Particle"/>.</returns>
    private static Particle BuildParticle(MergeEvent merge, int particleIndex)
    {
        double cellLeft = GridOriginX + GridPadding + (merge.Col * (double)(CellSize + CellGap));
        double cellTop = GridOriginY + GridPadding + (merge.Row * (double)(CellSize + CellGap));
        double centerX = cellLeft + (CellSize / 2.0);
        double centerY = cellTop + (CellSize / 2.0);
        double angleRadians = 2.0 * Math.PI * particleIndex / ParticlesPerMerge;

        float x = (float)(centerX + (ParticleRingRadius * Math.Cos(angleRadians)));
        float y = (float)(centerY + (ParticleRingRadius * Math.Sin(angleRadians)));

        bool isLarge = particleIndex % 2 == 0;
        return new Particle(
            x,
            y,
            isLarge ? ParticleLargeRadius : ParticleSmallRadius,
            isLarge ? ParticleAccentRed : ParticleAccentAltRed,
            isLarge ? ParticleAccentGreen : ParticleAccentAltGreen,
            isLarge ? ParticleAccentBlue : ParticleAccentAltBlue,
            ParticleLifetimeMs);
    }
}