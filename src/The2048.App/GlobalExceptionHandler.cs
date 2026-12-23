using System.Windows.Forms;

namespace The2048.App;

/// <summary>
/// Installs process-wide WinForms and CLR exception handlers so an unexpected exception produces
/// exactly one legible error line on stderr and one exit-code request, never a modal dialog and never
/// a continued run.
/// </summary>
/// <remarks>
/// <see cref="Install"/> switches WinForms to <see cref="UnhandledExceptionMode.ThrowException"/> and
/// subscribes <see cref="Application.ThreadException"/> and
/// <see cref="AppDomain.UnhandledException"/>. <see cref="Report"/> uses an
/// <see cref="Interlocked.CompareExchange(ref int, int, int)"/> guard so only the first report writes
/// a line and requests <see cref="FatalExitCode"/>; later or concurrent reports are ignored.
/// Collaborators are injected so the type is testable without terminating the test process.
/// </remarks>
public sealed class GlobalExceptionHandler
{
    /// <summary>Exact literal prefix of the fatal error line, including its trailing space.</summary>
    public const string FatalErrorPrefix = "[error] Unexpected fatal error: ";

    /// <summary>Exit code requested when an unexpected fatal error is reported.</summary>
    public const int FatalExitCode = 2;

    private const string UnknownErrorMessage = "Unknown error";

    private readonly TextWriter _errorWriter;
    private readonly Action<int> _exitAction;
    private readonly bool _debugEnabled;
    private int _reported;

    /// <summary>
    /// Creates a handler writing to <paramref name="errorWriter"/> and requesting process exits through
    /// <paramref name="exitAction"/>.
    /// </summary>
    /// <param name="errorWriter">The writer that receives the error line; must not be null.</param>
    /// <param name="exitAction">The callback invoked with <see cref="FatalExitCode"/>; must not be null.</param>
    /// <param name="debugEnabled">When <see langword="true"/>, the full exception text (with stack trace) is written after the message line.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="errorWriter"/> or <paramref name="exitAction"/> is <see langword="null"/>.</exception>
    public GlobalExceptionHandler(TextWriter errorWriter, Action<int> exitAction, bool debugEnabled)
    {
        if (errorWriter is null)
        {
            throw new ArgumentNullException(nameof(errorWriter));
        }

        if (exitAction is null)
        {
            throw new ArgumentNullException(nameof(exitAction));
        }

        _errorWriter = errorWriter;
        _exitAction = exitAction;
        _debugEnabled = debugEnabled;
        _reported = 0;
        IsInstalled = false;
    }

    /// <summary>
    /// Gets a value indicating whether this handler is currently installed.
    /// </summary>
    public bool IsInstalled { get; private set; }

    /// <summary>
    /// Switches WinForms to propagate message-loop exceptions and attaches both global handlers.
    /// Idempotent: a second call while installed returns <see langword="false"/> without adding
    /// duplicate subscriptions.
    /// </summary>
    /// <returns><see langword="true"/> when this call installed the handlers; <see langword="false"/> when already installed.</returns>
    /// <exception cref="InvalidOperationException">
    /// Propagated from <see cref="Application.SetUnhandledExceptionMode(UnhandledExceptionMode)"/> when the
    /// session is not interactive or a message loop has already started on the calling thread.
    /// </exception>
    public bool Install()
    {
        if (IsInstalled)
        {
            return false;
        }

        // IMPLEMENTATION DECISION: ThrowException mode makes message-loop exceptions escape Application.Run rather
        // than opening the modal WinForms ThreadExceptionDialog, so the entry point can report and exit.
        // Alternatives: Auto/Catch modes (rejected - they may show a modal dialog or keep the process alive).
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.ThreadException += OnThreadException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        // A fresh install cycle starts a fresh single-report guard.
        Interlocked.Exchange(ref _reported, 0);
        IsInstalled = true;
        return true;
    }

    /// <summary>
    /// Detaches both global handlers. Idempotent: a second call while not installed returns
    /// <see langword="false"/>.
    /// </summary>
    /// <returns><see langword="true"/> when this call uninstalled the handlers; <see langword="false"/> when not installed.</returns>
    public bool Uninstall()
    {
        if (!IsInstalled)
        {
            return false;
        }

        Application.ThreadException -= OnThreadException;
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        IsInstalled = false;
        return true;
    }

    /// <summary>
    /// Writes the single <c>[error] Unexpected fatal error: &lt;message&gt;</c> line (plus the full
    /// exception only when debugging is enabled) and requests exit code <see cref="FatalExitCode"/>
    /// exactly once.
    /// </summary>
    /// <param name="exception">The exception to report, or <see langword="null"/> to report <c>Unknown error</c>.</param>
    /// <returns>
    /// <see langword="true"/> when this call performed the single write and exit request;
    /// <see langword="false"/> when a previous report already claimed it.
    /// </returns>
    public bool Report(Exception? exception)
    {
        if (Interlocked.CompareExchange(ref _reported, 1, 0) != 0)
        {
            return false;
        }

        string message = exception is null ? UnknownErrorMessage : exception.Message;
        _errorWriter.WriteLine(FatalErrorPrefix + message);

        if (_debugEnabled && exception is not null)
        {
            _errorWriter.WriteLine(exception.ToString());
        }

        _errorWriter.Flush();
        _exitAction(FatalExitCode);
        return true;
    }

    /// <summary>
    /// Handles <see cref="Application.ThreadException"/> by reporting the exception.
    /// </summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The thread exception event arguments; a <see langword="null"/> value is ignored.</param>
    public void OnThreadException(object? sender, ThreadExceptionEventArgs e)
    {
        if (e is null)
        {
            return;
        }

        Report(e.Exception);
    }

    /// <summary>
    /// Handles <see cref="AppDomain.UnhandledException"/> by reporting the exception object. A
    /// non-<see cref="Exception"/> object is reported as <c>Unknown error</c>.
    /// </summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The unhandled exception event arguments; a <see langword="null"/> value is ignored.</param>
    public void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e is null)
        {
            return;
        }

        Report(e.ExceptionObject as Exception);
    }
}
