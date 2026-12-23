using The2048.Core;

namespace The2048.App.Tests.TestHelpers;

/// <summary>
/// Deterministic <see cref="IRandomSource"/> driven by a fixed FIFO sequence of
/// <see cref="Next"/> values. Any draw beyond the script throws
/// <see cref="InvalidOperationException"/> so an unexpected extra draw fails the test immediately.
/// </summary>
public sealed class ScriptedRandomSource : IRandomSource
{
    private readonly Queue<int> _values;

    /// <summary>
    /// Initializes a scripted source with a fixed sequence of <see cref="Next"/> values.
    /// </summary>
    /// <param name="nextValues">Values returned by successive <see cref="Next"/> calls.</param>
    public ScriptedRandomSource(params int[] nextValues)
    {
        _values = new Queue<int>(nextValues ?? Array.Empty<int>());
    }

    /// <summary>
    /// Returns the next scripted value (no clamping; tests choose values inside the requested range).
    /// </summary>
    /// <param name="minInclusive">Inclusive lower bound.</param>
    /// <param name="maxExclusive">Exclusive upper bound.</param>
    /// <returns>The next scripted value.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the script is exhausted.</exception>
    public int Next(int minInclusive, int maxExclusive)
    {
        if (_values.Count == 0)
        {
            throw new InvalidOperationException("ScriptedRandomSource exhausted.");
        }

        return _values.Dequeue();
    }

    /// <summary>
    /// Returns 0.0; the App tests never rely on <see cref="NextDouble"/>.
    /// </summary>
    /// <returns>Always 0.0.</returns>
    public double NextDouble()
    {
        return 0.0;
    }
}
