using System.Windows.Forms;
using The2048.App;
using Xunit;

namespace The2048.App.Tests;

/// <summary>
/// Integration test for <see cref="GlobalExceptionHandler"/> with a real STA WinForms message
/// loop and a WinForms timer throwing on its Tick event (finding GR-83c67bbf.1.1).
/// </summary>
[Collection("WinFormsSta")]
public class GlobalExceptionHandlerIntegrationTests
{
    private static string[] NormalizeLines(StringWriter writer)
    {
        return writer.ToString().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public void InstalledHandler_TimerTickThrows_ExceptionEscapesApplicationRun_ReportedOnceWithExitCodeTwo()
    {
        // Arrange
        var errorWriter = new StringWriter();
        var exitCodes = new List<int>();
        Action<int> exitAction = code =>
        {
            lock (exitCodes)
            {
                exitCodes.Add(code);
            }

            try
            {
                Application.ExitThread();
            }
            catch (Exception)
            {
            }
        };
        var handler = new GlobalExceptionHandler(errorWriter, exitAction, debugEnabled: false);
        Exception? escaped = null;
        Exception? staFailure = null;
        bool joined = false;

        var thread = new Thread(() =>
        {
            try
            {
                if (!SystemInformation.UserInteractive)
                {
                    throw new InvalidOperationException("WinForms message-loop testing requires an interactive desktop session.");
                }

                var context = new ApplicationContext();
                var watchdog = new System.Threading.Timer(
                    _ =>
                    {
                        try
                        {
                            context.ExitThread();
                        }
                        catch (Exception)
                        {
                        }
                    },
                    null,
                    10000,
                    Timeout.Infinite);
                var timer = new System.Windows.Forms.Timer { Interval = 10 };
                try
                {
                    handler.Install();
                    timer.Tick += (sender, args) =>
                    {
                        timer.Stop();
                        throw new InvalidOperationException("boom from timer");
                    };
                    timer.Start();
                    try
                    {
                        Application.Run(context);
                    }
                    catch (Exception exception)
                    {
                        escaped = exception;
                        handler.Report(exception);
                    }
                }
                finally
                {
                    timer.Stop();
                    timer.Dispose();
                    watchdog.Dispose();
                    handler.Uninstall();
                }
            }
            catch (Exception exception)
            {
                staFailure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;

        // Act
        thread.Start();
        joined = thread.Join(TimeSpan.FromSeconds(15));

        // Assert
        Assert.Null(staFailure);
        Assert.True(joined, "STA thread must exit promptly; a modal ThreadExceptionDialog would block it.");
        Assert.NotNull(escaped);
        Assert.IsType<InvalidOperationException>(escaped);
        Assert.Equal("boom from timer", escaped!.Message);
        Assert.Equal(new[] { "[error] Unexpected fatal error: boom from timer" }, NormalizeLines(errorWriter));
        Assert.Equal(new[] { 2 }, exitCodes);
    }
}
