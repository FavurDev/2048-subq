using The2048.Core;

namespace The2048.Core.Tests.TestHelpers;

/// <summary>
/// A deterministic <see cref="IRandomSource"/> driven by fixed scripted sequences so tests can
/// pin exact rolls and cell indices. Any draw beyond the script throws
/// <see cref="InvalidOperationException"/> so an unexpected extra draw fails the test immediately.
/// </summary>
public sealed class ScriptedRandomSource : IRandomSource
{
    private readonly Queue<int> _nextValues;
    private readonly Queue<double> _nextDoubles;

    /// <summary>
    /// Gets the recorded calls made to <see cref="Next"/> in invocation order.
    /// </summary>
    public List<(int MinInclusive, int MaxExclusive)> NextCalls { get; } = new();

    /// <summary>
    /// Gets the number of successful calls made to <see cref="NextDouble"/>.
    /// </summary>
    public int NextDoubleCallCount { get; private set; }

    /// <summary>
    /// Initializes a scripted source with a fixed sequence of <see cref="Next"/> values and no
    /// scripted <see cref="NextDouble"/> values.
    /// </summary>
    /// <param name="nextValues">Values returned by successive <see cref="Next"/> calls.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="nextValues"/> is null.</exception>
    public ScriptedRandomSource(params int[] nextValues)
        : this(nextValues, Array.Empty<double>())
    {
    }

    /// <summary>
    /// Initializes a scripted source with fixed sequences for <see cref="Next"/> and
    /// <see cref="NextDouble"/>.
    /// </summary>
    /// <param name="nextValues">Values returned by successive <see cref="Next"/> calls.</param>
    /// <param name="nextDoubles">Values returned by successive <see cref="NextDouble"/> calls.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="nextValues"/> or <paramref name="nextDoubles"/> is null.
    /// </exception>
    public ScriptedRandomSource(IEnumerable<int> nextValues, IEnumerable<double> nextDoubles)
    {
        if (nextValues is null)
        {
            throw new ArgumentNullException(nameof(nextValues));
        }

        if (nextDoubles is null)
        {
            throw new ArgumentNullException(nameof(nextDoubles));
        }

        _nextValues = new Queue<int>(nextValues);
        _nextDoubles = new Queue<double>(nextDoubles);
    }

    /// <summary>
    /// Returns the next scripted value, verifying it lies inside the requested range.
    /// </summary>
    /// <param name="minInclusive">Inclusive lower bound.</param>
    /// <param name="maxExclusive">Exclusive upper bound.</param>
    /// <returns>The next scripted value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="minInclusive"/> is greater than <paramref name="maxExclusive"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the script is exhausted or the scripted value is outside the requested range.
    /// </exception>
    public int Next(int minInclusive, int maxExclusive)
    {
        if (minInclusive > maxExclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minInclusive),
                "minInclusive must be less than or equal to maxExclusive.");
        }

        if (_nextValues.Count == 0)
        {
            throw new InvalidOperationException(
                "ScriptedRandomSource exhausted: unexpected call to Next(" + minInclusive + ", " + maxExclusive + ").");
        }

        int value = _nextValues.Dequeue();
        NextCalls.Add((minInclusive, maxExclusive));

        if (value < minInclusive || value >= maxExclusive)
        {
            throw new InvalidOperationException(
                "ScriptedRandomSource value " + value + " is outside the requested range [" +
                minInclusive + ", " + maxExclusive + ").");
        }

        return value;
    }

    /// <summary>
    /// Returns the next scripted double.
    /// </summary>
    /// <returns>The next scripted double.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the script is exhausted.
    /// </exception>
    public double NextDouble()
    {
        if (_nextDoubles.Count == 0)
        {
            throw new InvalidOperationException("ScriptedRandomSource exhausted: unexpected call to NextDouble().");
        }

        NextDoubleCallCount++;
        return _nextDoubles.Dequeue();
    }
}
