namespace The2048.Core;

/// <summary>
/// Injectable randomness seam so production code never relies on ambient randomness.
/// </summary>
public interface IRandomSource
{
    /// <summary>
    /// Returns an integer value in the range [<paramref name="minInclusive"/>, <paramref name="maxExclusive"/>).
    /// </summary>
    /// <param name="minInclusive">Inclusive lower bound.</param>
    /// <param name="maxExclusive">Exclusive upper bound.</param>
    /// <returns>An integer value with <c>minInclusive &lt;= value &lt; maxExclusive</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="minInclusive"/> is greater than <paramref name="maxExclusive"/>.
    /// </exception>
    int Next(int minInclusive, int maxExclusive);

    /// <summary>
    /// Returns a double in the range [0.0, 1.0).
    /// </summary>
    /// <returns>A double value with <c>0.0 &lt;= value &lt; 1.0</c>.</returns>
    double NextDouble();
}

/// <summary>
/// Production <see cref="IRandomSource"/> wrapping a single <see cref="System.Random"/> instance.
/// </summary>
public sealed class SystemRandomSource : IRandomSource
{
    private readonly System.Random _random;

    /// <summary>
    /// Initializes a new time-seeded source.
    /// </summary>
    public SystemRandomSource()
    {
        _random = new System.Random();
    }

    /// <summary>
    /// Initializes a new deterministically seeded source.
    /// </summary>
    /// <param name="seed">Seed passed to the underlying <see cref="System.Random"/>.</param>
    public SystemRandomSource(int seed)
    {
        _random = new System.Random(seed);
    }

    /// <inheritdoc/>
    public int Next(int minInclusive, int maxExclusive)
    {
        return _random.Next(minInclusive, maxExclusive);
    }

    /// <inheritdoc/>
    public double NextDouble()
    {
        return _random.NextDouble();
    }
}
