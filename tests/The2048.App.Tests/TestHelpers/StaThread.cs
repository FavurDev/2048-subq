namespace The2048.App.Tests.TestHelpers;

/// <summary>
/// Runs an action on a fresh single-threaded-apartment (STA) thread with a join timeout and
/// captures any exception thrown by the action.
/// </summary>
public static class StaThread
{
    /// <summary>
    /// Runs <paramref name="action"/> on a new STA background thread and waits for it to finish.
    /// </summary>
    /// <param name="action">The WinForms work to execute on the STA thread.</param>
    /// <param name="timeoutMs">Maximum time to wait for the thread in milliseconds (default 15 s).</param>
    /// <returns>
    /// The exception thrown by <paramref name="action"/>, a <see cref="TimeoutException"/> when the
    /// thread did not exit in time, or <see langword="null"/> when the action completed cleanly.
    /// </returns>
    public static Exception? Run(Action action, int timeoutMs = 15000)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                captured = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        bool joined = thread.Join(TimeSpan.FromMilliseconds(timeoutMs));
        if (!joined)
        {
            return new TimeoutException("STA thread did not exit within " + timeoutMs + " ms.");
        }

        return captured;
    }
}
