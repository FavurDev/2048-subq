// Main application window for The2048: fixed 700x800 non-resizable client area,
// GDI+ rendering through Renderer, keyboard dispatch through InputHandler and
// animation ticking through AnimationState. The window owns no game rules; it
// mutates game state only through GameState methods.

using System.Diagnostics;
using System.Runtime.InteropServices;
using The2048.Core;

namespace The2048.App;

/// <summary>
/// The single application window of The2048: a fixed-size, non-resizable window with a
/// 700x800 client area that dispatches keyboard commands into <see cref="GameState"/>,
/// advances <see cref="AnimationState"/> on a 16 ms timer and paints through <see cref="Renderer"/>.
/// </summary>
/// <remarks>
/// All collaborators are supplied by the composition root (<see cref="Program"/>) through
/// constructor injection. The window contains no rules, merge, spawn, score, achievement or
/// twist logic; it mutates game state only via <see cref="GameState.Move"/>,
/// <see cref="GameState.Undo"/>, <see cref="GameState.StartNewGame"/> and
/// <see cref="GameState.PersistHighScore"/>.
/// </remarks>
public sealed class GameWindow : Form
{
    private const string WindowTitle = "Favur 2048";
    private const int ClientWidth = 700;
    private const int ClientHeight = 800;
    private const int TimerIntervalMs = 16;
    private const int WmWindowPosChanging = 0x0046;

    private readonly GameState _state;
    private readonly Renderer _renderer;
    private readonly AnimationState _animation;
    private readonly InputHandler _input;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _stopwatch;
    private readonly Size _lockedOuterSize;

    /// <summary>
    /// Creates the application window and establishes its fixed window contract: the fixed
    /// application title, 700x800 client area, <see cref="FormBorderStyle.FixedSingle"/> border,
    /// no maximize box, double buffering and key preview. Also starts the 16 ms animation timer
    /// and the elapsed-time stopwatch.
    /// </summary>
    /// <param name="state">The game state this window displays and drives.</param>
    /// <param name="renderer">The renderer that paints one complete frame.</param>
    /// <param name="animation">The render-only animation state advanced on each timer tick.</param>
    /// <param name="inputHandler">The stateless key mapper used by <see cref="OnKeyDown"/>.</param>
    public GameWindow(GameState state, Renderer renderer, AnimationState animation, InputHandler inputHandler)
    {
        _state = state;
        _renderer = renderer;
        _animation = animation;
        _input = inputHandler;

        // IMPLEMENTATION DECISION: AutoScaleMode.None is set before any geometry and
        // FormBorderStyle before ClientSize so the final client area stays exactly 700x800
        // device pixels on high-DPI hosts. Alternatives: setting AutoScaleMode after
        // ClientSize (rejected - the client area scales on DPI-scaled hosts).
        AutoScaleMode = AutoScaleMode.None;
        Text = WindowTitle;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        ClientSize = new Size(ClientWidth, ClientHeight);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = TilePalette.Background;

        // Captured after ClientSize is applied so the lock enforces the real outer size.
        _lockedOuterSize = Size;

        // IMPLEMENTATION DECISION: fully qualified System.Windows.Forms.Timer so it cannot
        // bind to System.Threading.Timer or System.Timers.Timer. Rationale: only the WinForms
        // timer marshals Tick onto the UI message loop.
        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = TimerIntervalMs;
        _timer.Tick += HandleTimerTick;
        _timer.Start();

        _stopwatch = Stopwatch.StartNew();
    }

    /// <summary>
    /// Native WINDOWPOS structure used while inspecting WM_WINDOWPOSCHANGING.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPos
    {
        public IntPtr Hwnd;
        public IntPtr HwndInsertAfter;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public uint Flags;
    }

    /// <summary>
    /// Prevents any resize or maximize request from changing the fixed outer size that
    /// produces the 700x800 client area.
    /// </summary>
    /// <param name="message">The Windows message being processed.</param>
    protected override void WndProc(ref Message message)
    {
        // IMPLEMENTATION DECISION: FormBorderStyle.FixedSingle and MaximizeBox = false stop
        // user dragging and the maximize button, but Win32 SetWindowPos/ShowWindow calls can
        // still change the window size. Guard WM_WINDOWPOSCHANGING so the 700x800 client area
        // remains invariant for any resize or maximize request. Rationale: SOW-REQ-007 requires
        // a non-resizable 700x800 drawable area. Alternatives: relying only on window styles
        // (rejected - programmatic resize still succeeds); setting MaximumSize (rejected alone -
        // it does not constrain external SetWindowPos calls).
        if (message.Msg == WmWindowPosChanging
            && message.LParam != IntPtr.Zero
            && _lockedOuterSize.Width > 0
            && _lockedOuterSize.Height > 0)
        {
            WindowPos windowPos = Marshal.PtrToStructure<WindowPos>(message.LParam);
            if (windowPos.Cx != _lockedOuterSize.Width || windowPos.Cy != _lockedOuterSize.Height)
            {
                windowPos.Cx = _lockedOuterSize.Width;
                windowPos.Cy = _lockedOuterSize.Height;
                windowPos.X = Left;
                windowPos.Y = Top;
                Marshal.StructureToPtr(windowPos, message.LParam, false);
            }
        }

        base.WndProc(ref message);
    }

    /// <summary>
    /// Maps a key press through <see cref="InputHandler"/> and applies the resulting command
    /// to <see cref="GameState"/>, coordinating <see cref="AnimationState"/> and repainting.
    /// </summary>
    /// <param name="keyEventArgs">The key event arguments.</param>
    protected override void OnKeyDown(KeyEventArgs keyEventArgs)
    {
        InputCommand command = _input.Map(keyEventArgs.KeyData);

        switch (command.Kind)
        {
            case InputCommandKind.Move:
                // Snapshot the pre-move grid before GameState.Move mutates the board so the animation
                // pipeline can attribute each destination tile to its source cell. Board.Grid returns a
                // deep copy, so the snapshot is immune to the subsequent Board.Apply.
                int[,] previousGrid = _state.Board.Grid;
                if (_state.Move(command.Direction))
                {
                    // GameState.Move guarantees LastMoveResult is non-null when it returns true.
                    _animation.BeginMove(_state.LastMoveResult!, previousGrid, command.Direction);

                    foreach (string achievementName in _state.LastUnlockedAchievements)
                    {
                        AchievementDefinition? definition = FindAchievementDefinition(achievementName);
                        if (definition is not null)
                        {
                            _animation.EnqueueToast(definition.Name, definition.Description);
                        }
                    }

                    Invalidate();
                }

                keyEventArgs.Handled = true;
                return;

            case InputCommandKind.Undo:
                _state.Undo();
                _animation.Clear();
                Invalidate();
                keyEventArgs.Handled = true;
                return;

            case InputCommandKind.Restart:
                if (_state.IsGameOver)
                {
                    _state.StartNewGame();
                    _animation.Clear();
                    Invalidate();
                }

                keyEventArgs.Handled = true;
                return;

            case InputCommandKind.Quit:
                keyEventArgs.Handled = true;
                Close();
                return;

            default:
                base.OnKeyDown(keyEventArgs);
                return;
        }
    }

    /// <summary>
    /// Looks up the achievement definition matching an unlocked achievement name.
    /// </summary>
    /// <param name="name">The achievement name reported by <see cref="GameState.LastUnlockedAchievements"/>.</param>
    /// <returns>
    /// The matching <see cref="AchievementDefinition"/>, or <see langword="null"/> when no definition matches.
    /// </returns>
    private AchievementDefinition? FindAchievementDefinition(string name)
    {
        foreach (AchievementDefinition definition in _state.Achievements.Definitions)
        {
            if (string.Equals(definition.Name, name, StringComparison.Ordinal))
            {
                return definition;
            }
        }

        return null;
    }

    /// <summary>
    /// Advances <see cref="AnimationState"/> by the real elapsed milliseconds since the previous
    /// tick and repaints while an animation is active and on the tick that ends the last one
    /// (the animating to rest transition), so the final frame is cleared from the window.
    /// </summary>
    /// <param name="sender">The timer that raised the event.</param>
    /// <param name="e">The event arguments.</param>
    private void HandleTimerTick(object? sender, EventArgs e)
    {
        double elapsedMs = _stopwatch.Elapsed.TotalMilliseconds;
        _stopwatch.Restart();
        bool wasAnimating = _animation.IsAnimating;
        _animation.Update(elapsedMs);

        if (wasAnimating || _animation.IsAnimating)
        {
            Invalidate();
        }
    }

    /// <summary>
    /// Paints the complete frame by delegating to the injected <see cref="Renderer"/> after the base paint.
    /// </summary>
    /// <param name="paintArgs">The paint event arguments carrying the target <see cref="Graphics"/>.</param>
    protected override void OnPaint(PaintEventArgs paintArgs)
    {
        base.OnPaint(paintArgs);
        _renderer.Render(paintArgs.Graphics, _state, _animation, ClientSize.Width, ClientSize.Height);
    }

    /// <summary>
    /// Persists the high score before the window closes, regardless of how it was closed.
    /// </summary>
    /// <param name="formClosingEventArgs">The form closing event arguments.</param>
    protected override void OnFormClosing(FormClosingEventArgs formClosingEventArgs)
    {
        _state.PersistHighScore();
        base.OnFormClosing(formClosingEventArgs);
    }

    /// <summary>
    /// Releases the frame timer when the form is disposed.
    /// </summary>
    /// <param name="disposing"><see langword="true"/> when managed resources should be disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Tick -= HandleTimerTick;
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}
