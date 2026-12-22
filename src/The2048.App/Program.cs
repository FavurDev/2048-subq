//Process entry point for The2048. Owns the process-level error contract:
// normal exit 0, GUI initialization failure 1, unexpected fatal error 2.
// Stack traces are written to stderr only when THE2048_DEBUG equals "1".

namespace The2048.App;

/// <summary>
/// Application entry point and process-level error reporter for The2048.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Runs the WinForms application and returns the process exit code.
    /// </summary>
    /// <returns>
    /// <c>0</c> when the window closes normally, <c>1</c> when GUI initialization fails,
    /// and <c>2</c> when any other exception escapes the entry point.
    /// </returns>
    [STAThread]
    private static int Main()
    {
        bool debugEnabled = false;

        try
        {
            debugEnabled = ReadDebugFlag();

            try
            {
                ApplicationConfiguration.Initialize();
                var window = new GameWindow();
                Application.Run(window);
                return 0;
            }
            catch (Exception guiError)
            {
                ReportError("[error] Failed to initialize the GUI: ", guiError, debugEnabled);
                return 1;
            }
        }
        catch (Exception fatalError)
        {
            ReportError("[error] Unexpected fatal error: ", fatalError, debugEnabled);
            return 2;
        }
    }

    /// <summary>
    /// Determines whether full exception details should be printed to stderr.
    /// </summary>
    /// <returns>
    /// <c>true</c> only when <c>THE2048_DEBUG</c> equals exactly <c>"1"</c>
    /// (ordinal, case-sensitive); otherwise <c>false</c>.
    /// </returns>
    private static bool ReadDebugFlag()
    {
        return Environment.GetEnvironmentVariable("THE2048_DEBUG") == "1";
    }

    /// <summary>
    /// Writes one error line to stderr, and the full exception (with stack trace) only when debugging is enabled.
    /// </summary>
    /// <param name="prefix">Exact literal message prefix, including its trailing space.</param>
    /// <param name="exception">The exception to report.</param>
    /// <param name="debugEnabled">When <c>true</c>, the full <see cref="Exception.ToString"/> output is also written.</param>
    private static void ReportError(string prefix, Exception exception, bool debugEnabled)
    {
        Console.Error.WriteLine(prefix + exception.Message);

        if (debugEnabled)
        {
            Console.Error.WriteLine(exception.ToString());
        }
    }
}
