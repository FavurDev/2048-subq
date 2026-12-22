using System.Globalization;
using System.Text;

namespace The2048.Core;

/// <summary>
/// Tracks the current game score and the best score, and persists the high score to a
/// single text file using an atomic temp-file-and-rename write. Loading and saving are
/// tolerant: missing, empty, corrupt or unwritable files never throw out of this type;
/// a warning line is written to the injected <see cref="TextWriter"/> instead.
/// </summary>
public sealed class Score
{
    private const string UnreadableWarningPrefix = "[warning] high score file unreadable (";
    private const string UnreadableWarningSuffix = "); using 0";
    private const string SaveFailedWarningPrefix = "[warning] high score save failed: ";

    private readonly TextWriter _errorLog;
    private int _currentScore;
    private int _highScore;

    /// <summary>
    /// Gets the default high-score file path, <c>%LOCALAPPDATA%\the2048\highscore.txt</c>
    /// on Windows. The path is computed on every read and never cached.
    /// </summary>
    public static string DefaultHighScorePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "the2048",
            "highscore.txt");

    /// <summary>
    /// Gets the current in-game score.
    /// </summary>
    public int CurrentScore => _currentScore;

    /// <summary>
    /// Gets the best score loaded or recorded so far.
    /// </summary>
    public int HighScore => _highScore;

    /// <summary>
    /// Gets the file path used by the parameterless load and save overloads.
    /// </summary>
    public string HighScorePath { get; }

    /// <summary>
    /// Creates a new score tracker. No file I/O is performed by the constructor.
    /// </summary>
    /// <param name="highScorePath">
    /// Target high-score file path, or <c>null</c> to use <see cref="DefaultHighScorePath"/>.
    /// </param>
    /// <param name="errorLog">
    /// Diagnostics sink for warning lines, or <c>null</c> to use <see cref="Console.Error"/>.
    /// </param>
    public Score(string? highScorePath = null, TextWriter? errorLog = null)
    {
        HighScorePath = highScorePath ?? DefaultHighScorePath;
        _errorLog = errorLog ?? Console.Error;
        _currentScore = 0;
        _highScore = 0;
    }

    /// <summary>
    /// Adds a non-negative score delta (the sum of merged tile values) to
    /// <see cref="CurrentScore"/>. A delta of zero is a no-op.
    /// </summary>
    /// <param name="delta">Score delta to add. Must be zero or greater.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="delta"/> is negative; <see cref="CurrentScore"/> is unchanged.
    /// </exception>
    public void Add(int delta)
    {
        if (delta < 0)
        {
            throw new ArgumentOutOfRangeException(
                paramName: nameof(delta),
                actualValue: delta,
                message: "Score delta cannot be negative.");
        }

        if (delta == 0)
        {
            return;
        }

        _currentScore += delta;
    }

    /// <summary>
    /// Loads the high score from <see cref="HighScorePath"/>.
    /// </summary>
    /// <returns>
    /// The loaded high score, or <c>0</c> when the file is missing, empty, invalid or unreadable.
    /// </returns>
    public int LoadHighScore()
    {
        return LoadHighScore(HighScorePath);
    }

    /// <summary>
    /// Loads the high score from the given file, tolerating missing, empty, invalid and
    /// unreadable content. Updates <see cref="HighScore"/> and never throws.
    /// </summary>
    /// <param name="path">Path of the high-score file to read.</param>
    /// <returns>
    /// The parsed high score, or <c>0</c> when the file is missing, empty, invalid or unreadable.
    /// </returns>
    public int LoadHighScore(string path)
    {
        if (!File.Exists(path))
        {
            return HandleUnreadable("file not found");
        }

        try
        {
            string text = File.ReadAllText(path);
            string trimmed = text.Trim();
            if (trimmed.Length == 0)
            {
                return HandleUnreadable("file is empty");
            }

            // IMPLEMENTATION DECISION: NumberStyles.None with InvariantCulture rejects signs,
            // decimals, separators and overflow while never producing a negative value, so no
            // separate value < 0 branch is needed. Rationale: blueprint decision 5 and the
            // project's 100% branch-coverage target. Alternatives: NumberStyles.Integer plus a
            // value < 0 check (adds an unreachable branch).
            if (!int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out int value))
            {
                return HandleUnreadable("invalid content");
            }

            _highScore = value;
            return value;
        }
        catch (Exception ex)
        {
            // IMPLEMENTATION DECISION: Catch all exceptions from file I/O. Rationale: failure
            // class (a) requires that file errors never reach the caller, and an exception-type
            // filter list would add branches for types File.ReadAllText cannot actually throw.
            // Alternatives: catch only IOException/UnauthorizedAccessException.
            return HandleUnreadable(ex.Message);
        }
    }

    /// <summary>
    /// Saves <see cref="HighScore"/> to <see cref="HighScorePath"/>.
    /// </summary>
    public void SaveHighScore()
    {
        SaveHighScore(HighScorePath);
    }

    /// <summary>
    /// Atomically saves <see cref="HighScore"/> as a single invariant-culture integer
    /// (UTF-8 without BOM, no trailing newline) to the given path, creating missing
    /// directories. Writes a temp file in the same directory and renames it over the
    /// destination. Failures are logged and never thrown.
    /// </summary>
    /// <param name="path">Destination path of the high-score file.</param>
    public void SaveHighScore(string path)
    {
        string? tempPath = null;
        try
        {
            string fullPath = Path.GetFullPath(path);
            string? directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory))
            {
                throw new ArgumentException("High score path has no directory.");
            }

            Directory.CreateDirectory(directory);
            tempPath = Path.Combine(
                directory,
                Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            File.WriteAllText(
                tempPath,
                _highScore.ToString(CultureInfo.InvariantCulture),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch (Exception ex)
        {
            if (tempPath is not null)
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (Exception)
                {
                    // Best-effort cleanup; the save failure warning below is the reportable error.
                }
            }

            _errorLog.WriteLine(SaveFailedWarningPrefix + ex.Message);
        }
    }

    /// <summary>
    /// Raises <see cref="HighScore"/> to <see cref="CurrentScore"/> and persists it when the
    /// current score is strictly greater than the high score.
    /// </summary>
    /// <returns>
    /// <c>true</c> when <see cref="CurrentScore"/> was greater than <see cref="HighScore"/>
    /// (the high score was updated and saved); otherwise <c>false</c> with no changes.
    /// </returns>
    public bool TryUpdateHighScore()
    {
        if (_currentScore > _highScore)
        {
            _highScore = _currentScore;
            SaveHighScore();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Resets <see cref="CurrentScore"/> to zero for a new game without changing
    /// <see cref="HighScore"/> or touching the file.
    /// </summary>
    public void ResetCurrent()
    {
        _currentScore = 0;
    }

    /// <summary>
    /// Restores <see cref="CurrentScore"/> to an exact prior value (for undo) without
    /// changing <see cref="HighScore"/> or touching the file.
    /// </summary>
    /// <param name="score">The exact prior score. Must be zero or greater.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="score"/> is negative; <see cref="CurrentScore"/> is unchanged.
    /// </exception>
    public void RestoreCurrent(int score)
    {
        if (score < 0)
        {
            throw new ArgumentOutOfRangeException(
                paramName: nameof(score),
                actualValue: score,
                message: "Score cannot be negative.");
        }

        _currentScore = score;
    }

    /// <summary>
    /// Resets <see cref="HighScore"/> to zero, writes the unreadable-file warning line and
    /// returns zero.
    /// </summary>
    /// <param name="reason">Deterministic reason text or exception message describing the failure.</param>
    /// <returns>Always <c>0</c>.</returns>
    private int HandleUnreadable(string reason)
    {
        _highScore = 0;
        _errorLog.WriteLine(UnreadableWarningPrefix + reason + UnreadableWarningSuffix);
        return 0;
    }
}
