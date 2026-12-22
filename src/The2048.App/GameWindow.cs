//Spike window for the Phase 1 GUI + packaging research spike (Sprint 1 Task 2).
// Draws programmatically with GDI+ only; no asset files are loaded or committed.
// This is spike scaffolding recorded as TD-001 and is replaced in Sprint 2 (Milestone 3).

using System.Runtime.InteropServices;

namespace The2048.App;

/// <summary>
/// Minimal spike window for The2048: a fixed-size, non-resizable 700x800 client area
/// that programmatically draws a board frame, a sample tile and the title text.
/// </summary>
public sealed class GameWindow : Form
{
    private const int WmWindowPosChanging = 0x0046;

    private readonly Size _lockedOuterSize;

    /// <summary>
    /// Creates the spike window with its fixed window contract:
    /// title "Favur 2048", 700x800 client area, FixedSingle border, no maximize box.
    /// </summary>
    public GameWindow()
    {
        // IMPLEMENTATION DECISION: AutoScaleMode.None is set before any geometry and
        // FormBorderStyle before ClientSize so the final client area stays exactly 700x800
        // device pixels on high-DPI hosts (blueprint AD-9 / sprint risk c).
        AutoScaleMode = AutoScaleMode.None;
        Text = "Favur 2048";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        ClientSize = new Size(700, 800);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        KeyPreview = true;
        BackColor = Color.FromArgb(0x1E, 0x1B, 0x18);

        _lockedOuterSize = Size;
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
        // (rejected — programmatic resize still succeeds); setting MaximumSize (rejected alone —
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
    /// Paints the spike content: a board-frame rectangle, a sample tile rectangle and the title text.
    /// </summary>
    /// <param name="paintArgs">The paint event arguments carrying the target <see cref="Graphics"/>.</param>
    protected override void OnPaint(PaintEventArgs paintArgs)
    {
        base.OnPaint(paintArgs);

        Graphics graphics = paintArgs.Graphics;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

        using (var boardBrush = new SolidBrush(Color.FromArgb(0x2C, 0x27, 0x23)))
        {
            graphics.FillRectangle(boardBrush, 110, 150, 480, 480);
        }

        using (var tileBrush = new SolidBrush(Color.FromArgb(0xEE, 0xE4, 0xDA)))
        {
            graphics.FillRectangle(tileBrush, 115, 155, 110, 110);
        }

        using (var titleFont = new Font(SystemFonts.DefaultFont.FontFamily, 28.0f, FontStyle.Bold))
        using (var textBrush = new SolidBrush(Color.FromArgb(0xF9, 0xF6, 0xF2)))
        {
            graphics.DrawString("Favur 2048", titleFont, textBrush, 30.0f, 24.0f);
        }
    }

    /// <summary>
    /// Closes the window when Escape is pressed; all other keys are handled by the base form.
    /// </summary>
    /// <param name="keyEventArgs">The key event arguments.</param>
    protected override void OnKeyDown(KeyEventArgs keyEventArgs)
    {
        if (keyEventArgs.KeyCode == Keys.Escape)
        {
            keyEventArgs.Handled = true;
            Close();
            return;
        }

        base.OnKeyDown(keyEventArgs);
    }
}
