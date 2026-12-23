// Process entry point for The2048. Owns the composition root and the process-level
// error contract: normal exit 0, GUI initialization failure 1, unexpected fatal error 2.
// Stack traces are written to stderr only when THE2048_DEBUG equals "1".

using System.Globalization;
using The2048.Core;

namespace The2048.App;

/// <summary>
/// Application entry point and composition root for The2048.
/// </summary>
internal static class Program
{
    private const string DebugEnvironmentVariable = "THE2048_DEBUG";
    private const string DebugFlagValue = "1";
    private const string SeedEnvironmentVariable = "THE2048_SEED";
    private const string GuiErrorPrefix = "[error] Failed to initialize the GUI: ";
    private const int GuiInitExitCode = 1;

    /// <summary>
    /// Composes the application graph, installs the global exception handler and runs the WinForms
    /// message loop.
    /// </summary>
    /// <returns>
    /// <c>0</c> when the window closes normally, <c>1</c> when GUI initialization fails with
    /// <c>[error] Failed to initialize the GUI: </c>, and <c>2</c> when an unexpected fatal error
    /// occurs, including any exception escaping the message loop
    /// (<c>[error] Unexpected fatal error: </c>).
    /// </returns>
    [STAThread]
    private static int Main()
    {
        bool debugEnabled = false;

        try
        {
            debugEnabled = ReadDebugFlag();
            IRandomSource randomSource = CreateRandomSource();

            var state = new GameState(
                highScorePath: null,
                random: randomSource,
                twist: null,
                startNewGame: true);
            var renderer = new Renderer();
            var animation = new AnimationState();
            var inputHandler = new InputHandler();
            var exceptionHandler = new GlobalExceptionHandler(Console.Error, Environment.Exit, debugEnabled);

            // GUI initialization: failures here keep exit code 1 (failure class d).
            GameWindow window;
            try
            {
                ApplicationConfiguration.Initialize();
                exceptionHandler.Install();
                window = new GameWindow(state, renderer, animation, inputHandler);
            }
            catch (Exception guiError)
            {
                ReportError(GuiErrorPrefix, guiError, debugEnabled);
                return GuiInitExitCode;
            }

            // Message loop: exceptions escaping Application.Run are fatal errors, not GUI-init failures.
            try
            {
                Application.Run(window);
                return 0;
            }
            catch (Exception messageLoopError)
            {
                exceptionHandler.Report(messageLoopError);
                return GlobalExceptionHandler.FatalExitCode;
            }
        }
        catch (Exception fatalError)
        {
            ReportError(GlobalExceptionHandler.FatalErrorPrefix, fatalError, debugEnabled);
            return GlobalExceptionHandler.FatalExitCode;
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
        return string.Equals(
            Environment.GetEnvironmentVariable(DebugEnvironmentVariable),
            DebugFlagValue,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Builds the injectable random source: deterministic when <c>THE2048_SEED</c> parses as an
    /// <see cref="int"/>, otherwise the time-seeded default.
    /// </summary>
    /// <returns>A <see cref="SystemRandomSource"/> seeded from <c>THE2048_SEED</c> when valid, else time-seeded.</returns>
    private static IRandomSource CreateRandomSource()
    {
        // IMPLEMENTATION DECISION: int.TryParse with InvariantCulture and NumberStyles.Integer so
        // an unset, empty, whitespace-only, non-numeric or overflowing seed silently falls back to
        // the time-seeded source without throwing or writing to stderr. Alternatives: int.Parse
        // (rejected - throws on bad input); CurrentCulture (rejected - non-culture-independent).
        string? seedText = Environment.GetEnvironmentVariable(SeedEnvironmentVariable);
        if (seedText is not null
            && int.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed))
        {
            return new SystemRandomSource(seed);
        }

        return new SystemRandomSource();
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
