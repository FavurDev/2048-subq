using System.Windows.Forms;
using The2048.App;
using The2048.App.Tests.TestHelpers;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Unit tests for <see cref="GlobalExceptionHandler"/> (finding GR-83c67bbf.1.1): single error
/// line, single-report guard under duplicates and concurrency, debug trace, exit code 2,
/// both event handlers, null handling and Install/Uninstall idempotency.
/// </summary>
[Collection("WinFormsSta")]
public class GlobalExceptionHandlerTests
{
    private static string[] NormalizeLines(StringWriter writer)
    {
        return writer.ToString().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public void Constants_MatchContract()
    {
        // Act / Assert
        Assert.Equal("[error] Unexpected fatal error: ", GlobalExceptionHandler.FatalErrorPrefix);
        Assert.Equal(2, GlobalExceptionHandler.FatalExitCode);
    }

    [Fact]
    public void Constructor_NullErrorWriter_ThrowsArgumentNullException()
    {
        // Act
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => new GlobalExceptionHandler(null!, _ => { }, false));

        // Assert
        Assert.Equal("errorWriter", ex.ParamName);
    }

    [Fact]
    public void Constructor_NullExitAction_ThrowsArgumentNullException()
    {
        // Act
        ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => new GlobalExceptionHandler(new StringWriter(), null!, false));

        // Assert
        Assert.Equal("exitAction", ex.ParamName);
    }

    [Fact]
    public void Report_WritesExactlyOneErrorLine_AndRequestsExitCodeTwo()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);

        // Act
        bool reported = handler.Report(new InvalidOperationException("boom"));

        // Assert
        Assert.True(reported);
        Assert.Equal(new[] { "[error] Unexpected fatal error: boom" }, NormalizeLines(writer));
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void Report_DuplicateCalls_WriteOnlyOneLine_AndRequestExitOnce()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);

        // Act
        bool first = handler.Report(new InvalidOperationException("first"));
        bool second = handler.Report(new InvalidOperationException("second"));
        bool third = handler.Report(new InvalidOperationException("third"));

        // Assert
        Assert.True(first);
        Assert.False(second);
        Assert.False(third);
        Assert.Equal(new[] { "[error] Unexpected fatal error: first" }, NormalizeLines(writer));
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void Report_ConcurrentCalls_WriteOnlyOneLine_AndRequestExitOnce()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(
            writer,
            code =>
            {
                lock (exitCodes)
                {
                    exitCodes.Add(code);
                }
            },
            debugEnabled: false);
        using var barrier = new Barrier(4);
        var results = new bool[4];
        var threads = new Thread[4];

        // Act
        for (int index = 0; index < 4; index++)
        {
            int capturedIndex = index;
            threads[index] = new Thread(() =>
            {
                barrier.SignalAndWait();
                results[capturedIndex] = handler.Report(
                    new InvalidOperationException("concurrent " + capturedIndex));
            });
            threads[index].Start();
        }

        foreach (Thread thread in threads)
        {
            Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "Concurrent report thread did not finish within 10 seconds.");
        }

        // Assert
        Assert.Equal(1, results.Count(result => result));
        Assert.Equal(1, NormalizeLines(writer).Length);
        Assert.Equal(1, exitCodes.Count);
        Assert.Equal(2, exitCodes[0]);
    }

    [Fact]
    public void Report_WithDebugEnabled_WritesStackTraceAfterTheMessageLine()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: true);

        // Throw and catch the exception so it carries a real stack trace for ToString().
        Exception exception;
        try
        {
            throw new InvalidOperationException("debug boom");
        }
        catch (Exception caught)
        {
            exception = caught;
        }

        // Act
        handler.Report(exception);

        // Assert
        string[] lines = NormalizeLines(writer);
        Assert.Equal("[error] Unexpected fatal error: debug boom", lines[0]);
        Assert.True(lines.Length >= 2);
        Assert.StartsWith("System.InvalidOperationException: debug boom", lines[1]);
        Assert.Contains(" at ", writer.ToString());
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void Report_WithDebugDisabled_WritesOnlyTheMessageLine()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);
        var exception = new InvalidOperationException("quiet boom");

        // Act
        handler.Report(exception);

        // Assert
        Assert.Equal("[error] Unexpected fatal error: quiet boom" + writer.NewLine, writer.ToString());
        Assert.DoesNotContain("System.InvalidOperationException", writer.ToString());
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void Report_WithNullException_WritesUnknownErrorLine()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);

        // Act
        bool reported = handler.Report(null);

        // Assert
        Assert.True(reported);
        Assert.Equal(new[] { "[error] Unexpected fatal error: Unknown error" }, NormalizeLines(writer));
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void OnThreadException_ReportsExceptionMessage_AndRequestsExitCodeTwo()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);
        var args = new ThreadExceptionEventArgs(new InvalidOperationException("thread boom"));

        // Act
        handler.OnThreadException(null, args);

        // Assert
        Assert.Equal(new[] { "[error] Unexpected fatal error: thread boom" }, NormalizeLines(writer));
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void OnUnhandledException_WithExceptionObject_ReportsExceptionMessage_AndRequestsExitCodeTwo()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);
        var args = new UnhandledExceptionEventArgs(new InvalidOperationException("domain boom"), isTerminating: true);

        // Act
        handler.OnUnhandledException(this, args);

        // Assert
        Assert.Equal(new[] { "[error] Unexpected fatal error: domain boom" }, NormalizeLines(writer));
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void OnUnhandledException_WithNonExceptionObject_ReportsUnknownError()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);
        var args = new UnhandledExceptionEventArgs("not an exception", isTerminating: true);

        // Act
        handler.OnUnhandledException(this, args);

        // Assert
        Assert.Equal(new[] { "[error] Unexpected fatal error: Unknown error" }, NormalizeLines(writer));
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void OnThreadException_ThenUnhandledException_OnlyFirstIsReported()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);

        // Act
        handler.OnThreadException(null, new ThreadExceptionEventArgs(new InvalidOperationException("first")));
        handler.OnUnhandledException(
            this,
            new UnhandledExceptionEventArgs(new InvalidOperationException("second"), isTerminating: true));

        // Assert
        Assert.Equal(new[] { "[error] Unexpected fatal error: first" }, NormalizeLines(writer));
        Assert.Equal(new[] { 2 }, exitCodes);
    }

    [Fact]
    public void Install_OnStaThread_IsIdempotent_AndUninstallRemovesHandlers()
    {
        // Arrange
        var writer = new StringWriter();
        var exitCodes = new List<int>();
        var handler = new GlobalExceptionHandler(writer, exitCodes.Add, debugEnabled: false);
        bool firstInstall = false;
        bool secondInstall = true;
        bool installedAfterInstall = false;
        bool firstUninstall = false;
        bool secondUninstall = true;
        bool installedAfterUninstall = true;

        // Act
        Exception? staException = StaThread.Run(() =>
        {
            Assert.True(SystemInformation.UserInteractive, "WinForms handler tests require an interactive desktop session.");
            firstInstall = handler.Install();
            secondInstall = handler.Install();
            installedAfterInstall = handler.IsInstalled;
            firstUninstall = handler.Uninstall();
            secondUninstall = handler.Uninstall();
            installedAfterUninstall = handler.IsInstalled;
        });

        // Assert
        Assert.Null(staException);
        Assert.True(firstInstall);
        Assert.False(secondInstall);
        Assert.True(installedAfterInstall);
        Assert.True(firstUninstall);
        Assert.False(secondUninstall);
        Assert.False(installedAfterUninstall);
        Assert.Equal(0, NormalizeLines(writer).Length);
        Assert.Equal(0, exitCodes.Count);
    }
}
