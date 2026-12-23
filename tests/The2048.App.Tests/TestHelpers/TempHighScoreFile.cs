namespace The2048.App.Tests.TestHelpers;

/// <summary>
/// Creates an isolated temporary directory and exposes a high-score file path inside it.
/// The high-score file itself is not created until a test writes it. Disposing the helper
/// recursively removes the unique directory on a best-effort basis.
/// </summary>
public sealed class TempHighScoreFile : IDisposable
{
    private readonly string _directory;

    /// <summary>
    /// Gets the path of <c>highscore.txt</c> inside the unique temporary directory.
    /// The file does not exist until a test creates it.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Creates a unique directory under <see cref="System.IO.Path.GetTempPath"/> and assigns
    /// <see cref="Path"/> to a non-existent <c>highscore.txt</c> inside that directory.
    /// </summary>
    public TempHighScoreFile()
    {
        string baseDirectory = System.IO.Path.GetTempPath();
        _directory = System.IO.Path.Combine(baseDirectory, "the2048-app-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        Path = System.IO.Path.Combine(_directory, "highscore.txt");
    }

    /// <summary>
    /// Recursively deletes the unique temporary directory. Cleanup is best effort,
    /// idempotent and never throws.
    /// </summary>
    public void Dispose()
    {
        if (!Directory.Exists(_directory))
        {
            return;
        }

        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (Exception)
        {
            // IMPLEMENTATION DECISION: Swallow cleanup failures. Rationale: Dispose is test
            // teardown and must not mask the actual assertion result. Alternatives: rethrow
            // (would hide test failures) or register a finalizer (nondeterministic).
        }
    }
}
