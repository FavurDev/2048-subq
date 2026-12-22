using The2048.Core.Tests.TestHelpers;
using Xunit;

namespace The2048.Core.Tests;

/// <summary>
/// Verifies score accumulation, tolerant high-score loading, atomic high-score saving,
/// warning diagnostics through an injected writer and temporary-file cleanup for
/// <see cref="The2048.Core.Score"/>.
/// </summary>
public class ScorePersistenceTests
{
    [Fact]
    public void Add_TwoMergedFours_AddsEight()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);

        // Act
        score.Add(8);

        // Assert
        Assert.Equal(expected: 8, actual: score.CurrentScore);
        Assert.Equal(expected: 0, actual: score.HighScore);
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());
    }

    [Fact]
    public void Add_BoardSlideDeltaOf12_AddsTwelve()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);

        // Act
        score.Add(12);

        // Assert
        Assert.Equal(expected: 12, actual: score.CurrentScore);
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());
    }

    [Fact]
    public void Add_MultipleCalls_Accumulate()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);

        // Act
        score.Add(4);
        score.Add(8);
        score.Add(12);

        // Assert
        Assert.Equal(expected: 24, actual: score.CurrentScore);
        Assert.Equal(expected: 0, actual: score.HighScore);
    }

    [Fact]
    public void Add_Zero_IsNoOp()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);

        // Act and assert
        score.Add(0);
        Assert.Equal(expected: 0, actual: score.CurrentScore);

        score.Add(16);
        Assert.Equal(expected: 16, actual: score.CurrentScore);

        score.Add(0);
        Assert.Equal(expected: 16, actual: score.CurrentScore);

        Assert.Equal(expected: 0, actual: score.HighScore);
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(int.MinValue)]
    public void Add_Negative_ThrowsArgumentOutOfRangeException(int delta)
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);
        score.Add(5);

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => score.Add(delta));

        // Assert
        Assert.Equal(expected: "delta", actual: exception.ParamName);
        Assert.Equal(expected: 5, actual: score.CurrentScore);
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());
    }

    [Fact]
    public void LoadHighScore_MissingFile_ReturnsZeroAndLogsExactWarning()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        Assert.False(File.Exists(temp.Path));
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);

        // Act
        int loaded = score.LoadHighScore();

        // Assert
        Assert.Equal(expected: 0, actual: loaded);
        Assert.Equal(expected: 0, actual: score.HighScore);
        Assert.Equal(
            expected: "[warning] high score file unreadable (file not found); using 0" + Environment.NewLine,
            actual: errorLog.ToString());
    }

    [Theory]
    [InlineData("", "file is empty")]
    [InlineData("   ", "file is empty")]
    [InlineData("\t\r\n", "file is empty")]
    [InlineData("abc", "invalid content")]
    [InlineData("-5", "invalid content")]
    [InlineData("12.5", "invalid content")]
    [InlineData("99999999999999999999", "invalid content")]
    public void LoadHighScore_InvalidContent_ReturnsZeroAndLogsExactWarning(string content, string expectedReason)
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);
        File.WriteAllText(temp.Path, "999");

        int preloaded = score.LoadHighScore();
        Assert.Equal(expected: 999, actual: preloaded);
        Assert.Equal(expected: 999, actual: score.HighScore);
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());

        File.WriteAllText(temp.Path, content);

        // Act
        int loaded = score.LoadHighScore();

        // Assert
        Assert.Equal(expected: 0, actual: loaded);
        Assert.Equal(expected: 0, actual: score.HighScore);
        Assert.Equal(
            expected: "[warning] high score file unreadable (" + expectedReason + "); using 0" + Environment.NewLine,
            actual: errorLog.ToString());
    }

    [Fact]
    public void LoadHighScore_WhenFileCannotBeRead_ReturnsZeroAndLogsWarning()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "123");
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);
        using var lockStream = new FileStream(temp.Path, FileMode.Open, FileAccess.Read, FileShare.None);

        // Act
        int loaded = score.LoadHighScore();

        // Assert
        Assert.Equal(expected: 0, actual: loaded);
        Assert.Equal(expected: 0, actual: score.HighScore);
        string log = errorLog.ToString();
        const string prefix = "[warning] high score file unreadable (";
        const string suffix = "); using 0";
        Assert.StartsWith(prefix, log);
        Assert.EndsWith(suffix + Environment.NewLine, log);
        Assert.True(log.Length > prefix.Length + suffix.Length + Environment.NewLine.Length);
    }

    [Theory]
    [InlineData("12345", 12345)]
    [InlineData("12345\n", 12345)]
    public void LoadHighScore_ValidContent_ReturnsExpectedValue(string content, int expected)
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, content);
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);

        // Act
        int loaded = score.LoadHighScore(temp.Path);

        // Assert
        Assert.Equal(expected: expected, actual: loaded);
        Assert.Equal(expected: expected, actual: score.HighScore);
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());
    }

    [Fact]
    public void SaveHighScore_CreatesMissingDirectoryAndWritesSingleInteger()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        string root = Path.GetDirectoryName(temp.Path)!;
        string missingDirectory = Path.Combine(root, "nested", "sub");
        string savePath = Path.Combine(missingDirectory, "highscore.txt");
        Assert.False(Directory.Exists(missingDirectory));

        var errorLog = new StringWriter();
        File.WriteAllText(temp.Path, "12345");
        var score = new Score(temp.Path, errorLog);
        Assert.Equal(expected: 12345, actual: score.LoadHighScore());
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());

        // Act
        score.SaveHighScore(savePath);

        // Assert
        Assert.True(Directory.Exists(missingDirectory));
        Assert.True(File.Exists(savePath));
        Assert.Equal(expected: "12345", actual: File.ReadAllText(savePath));
        Assert.Equal(
            expected: new byte[] { 0x31, 0x32, 0x33, 0x34, 0x35 },
            actual: File.ReadAllBytes(savePath));
        Assert.Equal(expected: string.Empty, actual: errorLog.ToString());
    }

    [Fact]
    public void SaveHighScore_ThenLoadInNewInstance_RoundTrips()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var writerLog = new StringWriter();
        var writer = new Score(temp.Path, writerLog);
        writer.Add(4321);

        bool updated = writer.TryUpdateHighScore();
        Assert.True(updated);
        Assert.Equal(expected: 4321, actual: writer.HighScore);
        Assert.Equal(expected: "4321", actual: File.ReadAllText(temp.Path));

        // Act
        var reader = new Score(temp.Path, new StringWriter());
        int loaded = reader.LoadHighScore();

        // Assert
        Assert.Equal(expected: 4321, actual: loaded);
        Assert.Equal(expected: 4321, actual: reader.HighScore);
        Assert.Equal(expected: "4321", actual: File.ReadAllText(temp.Path));
    }

    [Fact]
    public void SaveHighScore_CorruptFile_IsOverwrittenWithNewHighScore()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        File.WriteAllText(temp.Path, "corrupt-value");
        var score = new Score(temp.Path, errorLog);

        int loaded = score.LoadHighScore();
        Assert.Equal(expected: 0, actual: loaded);
        Assert.Equal(expected: 0, actual: score.HighScore);
        Assert.Equal(
            expected: "[warning] high score file unreadable (invalid content); using 0" + Environment.NewLine,
            actual: errorLog.ToString());

        score.Add(777);

        // Act
        bool updated = score.TryUpdateHighScore();

        // Assert
        Assert.True(updated);
        Assert.Equal(expected: 777, actual: score.HighScore);
        Assert.Equal(expected: "777", actual: File.ReadAllText(temp.Path));
        Assert.Equal(expected: 777, actual: new Score(temp.Path, new StringWriter()).LoadHighScore());
    }

    [Fact]
    public void SaveHighScore_AfterSuccess_LeavesNoTmpFile()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var errorLog = new StringWriter();
        var score = new Score(temp.Path, errorLog);
        score.Add(500);

        // Act
        bool updated = score.TryUpdateHighScore();

        // Assert
        Assert.True(updated);
        string directory = Path.GetDirectoryName(temp.Path)!;
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        string[] files = Directory.GetFiles(directory);
        Assert.Single(files);
        Assert.Equal(expected: temp.Path, actual: files[0]);
    }

    [Fact]
    public void SaveHighScore_UnwritablePath_LogsWarningAndDoesNotThrow()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        string directory = Path.GetDirectoryName(temp.Path)!;
        string blockerFile = Path.Combine(directory, "blocker");
        File.WriteAllText(blockerFile, "not a directory");
        string unwritablePath = Path.Combine(blockerFile, "highscore.txt");
        var log = new StringWriter();
        var score = new Score(unwritablePath, log);
        score.Add(100);

        // Act
        var exception = Record.Exception(() => score.SaveHighScore());

        // Assert
        Assert.Null(exception);
        string logText = log.ToString();
        const string prefix = "[warning] high score save failed: ";
        Assert.StartsWith(prefix, logText);
        Assert.True(logText.Length > prefix.Length + Environment.NewLine.Length);
        Assert.EndsWith(Environment.NewLine, logText);
        Assert.False(File.Exists(unwritablePath));
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }

    [Fact]
    public void SaveHighScore_WhenMoveFails_DeletesTempFileAndLogsWarning()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        string directory = Path.GetDirectoryName(temp.Path)!;
        Directory.CreateDirectory(temp.Path);
        var log = new StringWriter();
        var score = new Score(temp.Path, log);
        score.Add(100);

        // Act
        var exception = Record.Exception(() => score.SaveHighScore());

        // Assert
        Assert.Null(exception);
        string logText = log.ToString();
        const string prefix = "[warning] high score save failed: ";
        Assert.StartsWith(prefix, logText);
        Assert.True(logText.Length > prefix.Length + Environment.NewLine.Length);
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        Assert.True(Directory.Exists(temp.Path));
    }

    [Fact]
    public void SaveHighScore_WhenPathHasNoDirectory_LogsWarningAndDoesNotThrow()
    {
        // Arrange
        string root = Path.GetPathRoot(Path.GetTempPath())!;
        var log = new StringWriter();
        var score = new Score(root, log);
        score.Add(1);

        // Act
        var exception = Record.Exception(() => score.SaveHighScore());

        // Assert
        Assert.Null(exception);
        Assert.Equal(
            expected: "[warning] high score save failed: High score path has no directory." + Environment.NewLine,
            actual: log.ToString());
    }

    [Fact]
    public void TryUpdateHighScore_WhenCurrentExceedsHighScore_ReturnsTrueAndPersists()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var log = new StringWriter();
        var score = new Score(temp.Path, log);
        Assert.Equal(expected: 0, actual: score.HighScore);
        score.Add(150);
        Assert.False(File.Exists(temp.Path));

        // Act
        bool result = score.TryUpdateHighScore();

        // Assert
        Assert.True(result);
        Assert.Equal(expected: 150, actual: score.HighScore);
        Assert.Equal(expected: "150", actual: File.ReadAllText(temp.Path));
        Assert.Equal(expected: string.Empty, actual: log.ToString());
        Assert.Equal(expected: 150, actual: new Score(temp.Path, new StringWriter()).LoadHighScore());
    }

    [Fact]
    public void TryUpdateHighScore_WhenCurrentEqualsOrBelowHighScore_ReturnsFalseAndLeavesHighScoreUnchanged()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var log = new StringWriter();
        var score = new Score(temp.Path, log);

        bool equalResult = score.TryUpdateHighScore();
        Assert.False(equalResult);
        Assert.Equal(expected: 0, actual: score.HighScore);
        Assert.False(File.Exists(temp.Path));

        score.Add(150);
        Assert.True(score.TryUpdateHighScore());

        // Act 1: current equals high score
        equalResult = score.TryUpdateHighScore();

        // Assert 1
        Assert.False(equalResult);
        Assert.Equal(expected: 150, actual: score.HighScore);
        Assert.Equal(expected: "150", actual: File.ReadAllText(temp.Path));

        // Act 2: current is below high score
        score.ResetCurrent();
        score.Add(100);
        bool lowerResult = score.TryUpdateHighScore();

        // Assert 2
        Assert.False(lowerResult);
        Assert.Equal(expected: 150, actual: score.HighScore);
        Assert.Equal(expected: "150", actual: File.ReadAllText(temp.Path));
    }

    [Fact]
    public void ResetCurrent_SetsCurrentScoreToZeroAndPreservesHighScore()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var log = new StringWriter();
        var score = new Score(temp.Path, log);
        score.Add(300);
        Assert.True(score.TryUpdateHighScore());
        score.Add(50);
        Assert.Equal(expected: 350, actual: score.CurrentScore);
        Assert.Equal(expected: 300, actual: score.HighScore);

        // Act
        score.ResetCurrent();

        // Assert
        Assert.Equal(expected: 0, actual: score.CurrentScore);
        Assert.Equal(expected: 300, actual: score.HighScore);
        Assert.Equal(expected: "300", actual: File.ReadAllText(temp.Path));
        Assert.Equal(expected: string.Empty, actual: log.ToString());
    }

    [Fact]
    public void RestoreCurrent_RestoresExactPriorScore()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var log = new StringWriter();
        var score = new Score(temp.Path, log);
        score.Add(120);
        score.Add(35);
        int prior = score.CurrentScore;
        Assert.Equal(expected: 155, actual: prior);
        score.ResetCurrent();
        Assert.Equal(expected: 0, actual: score.CurrentScore);

        // Act
        score.RestoreCurrent(prior);

        // Assert
        Assert.Equal(expected: 155, actual: score.CurrentScore);
        Assert.Equal(expected: 0, actual: score.HighScore);
        score.RestoreCurrent(0);
        Assert.Equal(expected: 0, actual: score.CurrentScore);
        Assert.Equal(expected: string.Empty, actual: log.ToString());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-42)]
    [InlineData(int.MinValue)]
    public void RestoreCurrent_Negative_ThrowsArgumentOutOfRangeException(int invalidScore)
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var log = new StringWriter();
        var score = new Score(temp.Path, log);
        score.Add(10);

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => score.RestoreCurrent(invalidScore));

        // Assert
        Assert.Equal(expected: "score", actual: exception.ParamName);
        Assert.Equal(expected: 10, actual: score.CurrentScore);
        Assert.Equal(expected: string.Empty, actual: log.ToString());
    }

    [Fact]
    public void DefaultHighScorePath_EqualsLocalApplicationDataThe2048HighScoreTxt()
    {
        // Arrange
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string expected = Path.Combine(localAppData, "the2048", "highscore.txt");

        // Act
        string actual = Score.DefaultHighScorePath;

        // Assert
        Assert.Equal(expected: expected, actual: actual);
        Assert.True(actual.EndsWith(Path.Combine("the2048", "highscore.txt"), StringComparison.Ordinal));
        if (OperatingSystem.IsWindows())
        {
            Assert.True(actual.EndsWith("\\the2048\\highscore.txt", StringComparison.Ordinal));
            Assert.Equal(expected: localAppData + "\\the2048\\highscore.txt", actual: actual);
        }
    }

    [Fact]
    public void Constructor_NullPath_UsesDefaultHighScorePath()
    {
        // Arrange and act
        // IMPLEMENTATION DECISION: Inject a StringWriter even for the default-path constructor
        // checks. Rationale: the test contract forbids constructing a Score that could write to
        // the real standard error stream. Alternatives: call the parameterless constructor,
        // which would install the console error writer as the default log.
        var nullPathLog = new StringWriter();
        var withNullPath = new Score(highScorePath: null, errorLog: nullPathLog);
        var omittedPathLog = new StringWriter();
        var withOmittedPath = new Score(errorLog: omittedPathLog);

        // Assert
        Assert.Equal(expected: Score.DefaultHighScorePath, actual: withNullPath.HighScorePath);
        Assert.Equal(expected: Score.DefaultHighScorePath, actual: withOmittedPath.HighScorePath);
        Assert.Equal(expected: 0, actual: withOmittedPath.CurrentScore);
        Assert.Equal(expected: 0, actual: withOmittedPath.HighScore);
        Assert.Equal(expected: string.Empty, actual: nullPathLog.ToString());
        Assert.Equal(expected: string.Empty, actual: omittedPathLog.ToString());
    }

    [Fact]
    public void Constructor_ExplicitPath_SetsHighScorePath()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        var log = new StringWriter();

        // Act
        var score = new Score(temp.Path, log);

        // Assert
        Assert.Equal(expected: temp.Path, actual: score.HighScorePath);
        Assert.Equal(expected: 0, actual: score.CurrentScore);
        Assert.Equal(expected: 0, actual: score.HighScore);
        Assert.Equal(expected: string.Empty, actual: log.ToString());
        Assert.False(File.Exists(temp.Path));
    }

    [Fact]
    public void TempHighScoreFile_Dispose_RemovesDirectoryRecursivelyAndIsIdempotent()
    {
        // Arrange
        var temp = new TempHighScoreFile();
        string directory = Path.GetDirectoryName(temp.Path)!;
        Assert.True(Directory.Exists(directory));
        File.WriteAllText(temp.Path, "123");
        string nested = Path.Combine(directory, "nested");
        Directory.CreateDirectory(nested);
        File.WriteAllText(Path.Combine(nested, "leftover.tmp"), "x");

        // Act
        var exception = Record.Exception(() =>
        {
            temp.Dispose();
            temp.Dispose();
        });

        // Assert
        Assert.Null(exception);
        Assert.False(Directory.Exists(directory));
    }

    // ------------------------------------------------------------------
    // GameState-level high-score orchestration (Task 8)
    // ------------------------------------------------------------------

    [Fact]
    public void GameState_Constructor_LoadsHighScoreFromFile_AndExposesHighScorePath()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "1234");
        var rng = new ScriptedRandomSource(0, 0, 0, 0);

        // Act
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);

        // Assert
        Assert.Equal(1234, state.HighScore);
        Assert.Equal(1234, state.Score.HighScore);
        Assert.Equal(temp.Path, state.HighScorePath);
        Assert.Equal(temp.Path, state.Score.HighScorePath);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.Score.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.False(state.IsGameOver);
        Assert.Null(state.LastMoveResult);
        Assert.Empty(state.LastUnlockedAchievements);
        Assert.Equal(2, state.Board.Grid.Cast<int>().Count(value => value != 0));
        Assert.Equal("1234", File.ReadAllText(temp.Path));
    }

    [Fact]
    public void GameState_PersistHighScore_WritesHighScoreToDisk_AndNoTempFileRemains()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "0");
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 3, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);
        var move = state.Move(Direction.Left);
        Assert.True(move);
        Assert.Equal(4, state.CurrentScore);
        Assert.Equal(4, state.HighScore);
        Assert.Equal("4", File.ReadAllText(temp.Path));

        // prove PersistHighScore itself writes the file
        File.Delete(temp.Path);
        Assert.False(File.Exists(temp.Path));

        // Act
        var exception = Record.Exception(() => state.PersistHighScore());

        // Assert
        Assert.Null(exception);
        Assert.True(File.Exists(temp.Path));
        Assert.Equal("4", File.ReadAllText(temp.Path));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(temp.Path)!, "*.tmp"));
        var reloaded = new GameState(
            temp.Path, new ScriptedRandomSource(0, 0, 0, 0), new NoTwist(), startNewGame: true);
        Assert.Equal(4, reloaded.HighScore);
        Assert.Equal(4, reloaded.Score.HighScore);
    }

    [Fact]
    public void GameState_StartNewGame_PreservesHighScoreAndHighScoreFile()
    {
        // Arrange
        using var temp = new TempHighScoreFile();
        File.WriteAllText(temp.Path, "500");
        var rng = new ScriptedRandomSource(0, 0, 0, 0, 0, 0, 0, 0);
        var state = new GameState(temp.Path, rng, new NoTwist(), startNewGame: true);
        Assert.Equal(500, state.HighScore);
        Assert.Equal(0, state.CurrentScore);

        // Act
        state.StartNewGame();

        // Assert
        Assert.Equal(500, state.HighScore);
        Assert.Equal(500, state.Score.HighScore);
        Assert.Equal(0, state.CurrentScore);
        Assert.Equal(0, state.MoveCount);
        Assert.Equal(0, state.History.Count);
        Assert.Equal("500", File.ReadAllText(temp.Path));
        Assert.Equal(2, state.Board.Grid.Cast<int>().Count(value => value != 0));
        Assert.False(state.IsGameOver);
    }

    /// <summary>
    /// Verifies that when the temporary-file write fails and the best-effort temporary-file cleanup
    /// delete also fails, <see cref="Score.SaveHighScore()"/> still logs the save-failure warning and
    /// never throws. The overlong filename component exceeds the platform limit for both operations.
    /// </summary>
    [Fact]
    public void SaveHighScore_WhenTempWriteFailsAndCleanupDeleteFails_LogsWarningAndDoesNotThrow()
    {
        // Arrange
        const string warningPrefix = "[warning] high score save failed: ";
        string overlongFileName = new string('a', 300) + ".txt";
        using var temp = new TempHighScoreFile();
        string directory = Path.GetDirectoryName(temp.Path)!;
        string longPath = Path.Combine(directory, overlongFileName);
        var log = new StringWriter();
        var score = new Score(longPath, log);
        score.Add(100);
        Assert.True(Directory.Exists(directory));
        Assert.False(File.Exists(longPath));

        // Act
        var exception = Record.Exception(() => score.SaveHighScore());

        // Assert
        Assert.Null(exception);
        string logText = log.ToString();
        Assert.StartsWith(warningPrefix, logText);
        Assert.EndsWith(Environment.NewLine, logText);
        Assert.True(logText.Length > warningPrefix.Length + Environment.NewLine.Length);
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        Assert.Empty(Directory.GetFiles(directory));
        Assert.False(File.Exists(longPath));
    }
}