// Throwaway evidence helper for Sprint 3 Task 7.
// NOT a product utility: never part of The2048.sln, never committed.
// It performs real GDI screen captures of the real Favur 2048 window,
// real SendInput keystrokes (including Ctrl+Z), PNG comparison,
// pixel sampling and file/environment inspection.

using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace CaptureTool;

internal static class Program
{
    private const string TargetTitle = "Favur 2048";
    private const uint PwRenderFullContent = 0x00000002;
    private const int KeyEventFExtendedKey = 0x0001;
    private const int KeyEventFKeyUp = 0x0002;

    private static int Main(string[] args)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-4));

        if (args.Length == 0)
        {
            Console.WriteLine("USAGE CaptureTool <find|capture|send|sendkeycapture|sendseq|timeline|compare|sample|hash|copy|ls|env|wait|delete-highscore|deletefile|echo|scenario> ...");
            return 2;
        }

        string command = args[0];
        try
        {
            switch (command)
            {
                case "find":
                    return CommandFind();
                case "capture":
                    return CommandCapture(Require(args, 1, "outputPath"));
                case "send":
                    return CommandSend(Require(args, 1, "keyToken"));
                case "sendkeycapture":
                    return CommandSendKeyCapture(
                        Require(args, 1, "keyToken"),
                        int.Parse(Require(args, 2, "delayMs")),
                        Require(args, 3, "outputPath"));
                case "timeline":
                    return CommandTimeline(
                        Require(args, 1, "outputDir"),
                        Require(args, 2, "keyToken"),
                        int.Parse(Require(args, 3, "firstDelayMs")));
                case "undodemo":
                    return CommandUndoDemo(Require(args, 1, "outputDir"), args.Length > 2 && args[2] == "escape");
                case "sendseq":
                    return CommandSendSeq(int.Parse(Require(args, 1, "intervalMs")), args.Skip(2).ToArray());
                case "compare":
                    return CommandCompare(Require(args, 1, "pathA"), Require(args, 2, "pathB"));
                case "sample":
                    return CommandSample(
                        Require(args, 1, "path"),
                        int.Parse(Require(args, 2, "x")),
                        int.Parse(Require(args, 3, "y")));
                case "hash":
                    return CommandHash(Require(args, 1, "path"));
                case "copy":
                    return CommandCopy(Require(args, 1, "source"), Require(args, 2, "destination"));
                case "ls":
                    return CommandList(Require(args, 1, "directory"));
                case "env":
                    return CommandEnv();
                case "wait":
                    Thread.Sleep(int.Parse(Require(args, 1, "milliseconds")));
                    Console.WriteLine("WAITED ms=" + args[1]);
                    return 0;
                case "delete-highscore":
                    return CommandDeleteHighScore(Require(args, 1, "backupPathThatMustExist"));
                case "deletefile":
                    File.Delete(Path.GetFullPath(Require(args, 1, "path")));
                    Console.WriteLine("DELETED path=" + args[1] + " | exists=" + File.Exists(Path.GetFullPath(args[1])));
                    return 0;
                case "clearfiles":
                    return CommandClearFiles(Require(args, 1, "directory"));
                case "zoomcrop":
                    return CommandZoomCrop(
                        Require(args, 1, "source"),
                        Require(args, 2, "destination"),
                        int.Parse(Require(args, 3, "x")),
                        int.Parse(Require(args, 4, "y")),
                        int.Parse(Require(args, 5, "width")),
                        int.Parse(Require(args, 6, "height")),
                        int.Parse(Require(args, 7, "scale")));
                case "bannerbounds":
                    return CommandBannerBounds(Require(args, 1, "path"));
                case "echo":
                    Console.WriteLine(string.Join(" ", args.Skip(1)));
                    return 0;
                case "scenario":
                    return CommandScenario(args.Length > 1 ? args[1] : "tmp/sprint3_task7/live");
                default:
                    Console.WriteLine("ERROR unknown command " + command);
                    return 2;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("ERROR " + ex.GetType().Name + ": " + ex.Message);
            Console.WriteLine(ex.ToString());
            return 1;
        }
    }

    private static string Require(string[] args, int index, string name)
    {
        if (index >= args.Length)
        {
            throw new ArgumentException("missing argument " + name);
        }

        return args[index];
    }

    private static int CommandFind()
    {
        List<IntPtr> windows = FindTargetWindows();
        foreach (IntPtr hwnd in windows)
        {
            GetClientRect(hwnd, out RECT client);
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            string processName = "unknown";
            try
            {
                processName = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName;
            }
            catch (Exception)
            {
                processName = "exited";
            }

            Console.WriteLine(
                "FOUND hwnd=0x" + hwnd.ToInt64().ToString("X")
                + " title=\"" + GetWindowText(hwnd) + "\""
                + " client=" + (client.Right - client.Left) + "x" + (client.Bottom - client.Top)
                + " pid=" + pid
                + " process=" + processName
                + " visible=" + IsWindowVisible(hwnd));
        }

        if (windows.Count != 1)
        {
            Console.WriteLine("WINDOW_COUNT " + windows.Count);
            return 3;
        }

        Console.WriteLine("WINDOW_COUNT 1");
        return 0;
    }

    private static IntPtr SingleWindow()
    {
        List<IntPtr> windows = FindTargetWindows();
        if (windows.Count != 1)
        {
            Console.WriteLine("WINDOW_COUNT " + windows.Count);
            Environment.Exit(3);
        }

        return windows[0];
    }

    private static int CommandCapture(string outputPath)
    {
        IntPtr hwnd = SingleWindow();
        string path = Path.GetFullPath(outputPath);
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var stopwatch = Stopwatch.StartNew();
        using Bitmap bitmap = CaptureClient(hwnd);
        bitmap.Save(path, ImageFormat.Png);
        stopwatch.Stop();
        Console.WriteLine(
            "CAPTURED path=" + outputPath
            + " | width=" + bitmap.Width
            + " | height=" + bitmap.Height
            + " | sha256=" + Sha256File(path)
            + " | elapsedMs=" + stopwatch.ElapsedMilliseconds);
        return 0;
    }

    private static Bitmap CaptureClient(IntPtr hwnd)
    {
        GetClientRect(hwnd, out RECT client);
        int width = client.Right - client.Left;
        int height = client.Bottom - client.Top;

        // Use PrintWindow (the same authoritative window-content path as window_observe) so an
        // overlapping console/desktop window can never contaminate a timed capture.
        return CapturePrintWindowClient(hwnd, width, height);
    }

    private static Bitmap CapturePrintWindowClient(IntPtr hwnd, int clientWidth, int clientHeight)
    {
        GetWindowRect(hwnd, out RECT windowRect);
        POINT clientOrigin = new POINT { X = 0, Y = 0 };
        ClientToScreen(hwnd, ref clientOrigin);
        int offsetX = clientOrigin.X - windowRect.Left;
        int offsetY = clientOrigin.Y - windowRect.Top;
        int windowWidth = windowRect.Right - windowRect.Left;
        int windowHeight = windowRect.Bottom - windowRect.Top;

        using var full = new Bitmap(windowWidth, windowHeight, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(full))
        {
            IntPtr hdc = graphics.GetHdc();
            try
            {
                PrintWindow(hwnd, hdc, PwRenderFullContent);
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }
        }

        var client = new Bitmap(clientWidth, clientHeight, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(client))
        {
            graphics.DrawImage(
                full,
                new Rectangle(0, 0, clientWidth, clientHeight),
                new Rectangle(offsetX, offsetY, clientWidth, clientHeight),
                GraphicsUnit.Pixel);
        }

        return client;
    }

    private static bool IsAllBlackSampled(Bitmap bitmap)
    {
        var points = new[]
        {
            new Point(0, 0),
            new Point(bitmap.Width - 1, 0),
            new Point(0, bitmap.Height - 1),
            new Point(bitmap.Width - 1, bitmap.Height - 1),
            new Point(bitmap.Width / 2, bitmap.Height / 2),
        };

        foreach (Point point in points)
        {
            Color color = bitmap.GetPixel(point.X, point.Y);
            if (color.ToArgb() != unchecked((int)0xFF000000))
            {
                return false;
            }
        }

        return true;
    }

    private static int CommandSend(string keyToken)
    {
        IntPtr hwnd = SingleWindow();
        if (!Activate(hwnd))
        {
            Console.WriteLine("FOREGROUND_FAILED hwnd=" + hwnd.ToInt64());
            return 1;
        }

        SendToken(hwnd, keyToken);
        Console.WriteLine("SENT " + keyToken + " | utc=" + DateTime.UtcNow.ToString("o"));
        return 0;
    }

    private static int CommandSendKeyCapture(string keyToken, int delayMs, string outputPath)
    {
        IntPtr hwnd = SingleWindow();
        if (!Activate(hwnd))
        {
            Console.WriteLine("FOREGROUND_FAILED hwnd=" + hwnd.ToInt64());
            return 1;
        }

        string path = Path.GetFullPath(outputPath);
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var stopwatch = Stopwatch.StartNew();
        string sentUtc = DateTime.UtcNow.ToString("o");
        SendToken(hwnd, keyToken);
        if (delayMs > 0)
        {
            Thread.Sleep(delayMs);
        }

        long elapsedBeforeCapture = stopwatch.ElapsedMilliseconds;
        using Bitmap bitmap = CaptureClient(hwnd);
        bitmap.Save(path, ImageFormat.Png);
        stopwatch.Stop();
        string capturedUtc = DateTime.UtcNow.ToString("o");
        Console.WriteLine(
            "SENT " + keyToken
            + " | sentUtc=" + sentUtc
            + " | delayMs=" + delayMs
            + " | elapsedBeforeCaptureMs=" + elapsedBeforeCapture
            + " | elapsedTotalMs=" + stopwatch.ElapsedMilliseconds
            + " | capturedUtc=" + capturedUtc
            + " | path=" + outputPath
            + " | width=" + bitmap.Width
            + " | height=" + bitmap.Height
            + " | sha256=" + Sha256File(path));
        return 0;
    }

    private static int CommandSendSeq(int intervalMs, string[] tokens)
    {
        IntPtr hwnd = SingleWindow();
        if (!Activate(hwnd))
        {
            Console.WriteLine("FOREGROUND_FAILED hwnd=" + hwnd.ToInt64());
            return 1;
        }

        foreach (string token in tokens)
        {
            SendToken(hwnd, token);
            Console.WriteLine("SENT " + token + " | utc=" + DateTime.UtcNow.ToString("o"));
            if (intervalMs > 0)
            {
                Thread.Sleep(intervalMs);
            }
        }

        return 0;
    }

    private static bool Activate(IntPtr hwnd)
    {
        for (int attempt = 0; attempt < 4; attempt++)
        {
            SetForegroundWindow(hwnd);
            if (GetForegroundWindow() == hwnd)
            {
                return true;
            }

            Thread.Sleep(100);
        }

        return GetForegroundWindow() == hwnd;
    }

    private static void SendToken(IntPtr hwnd, string token)
    {
        // Re-activate immediately before every key: an unrelated window can steal the
        // foreground between keys of a sequence, and SendInput targets the foreground window.
        Activate(hwnd);
        Thread.Sleep(20);
        switch (token)
        {
            case "Left":
                SendKey(0x25, true);
                break;
            case "Up":
                SendKey(0x26, true);
                break;
            case "Right":
                SendKey(0x27, true);
                break;
            case "Down":
                SendKey(0x28, true);
                break;
            case "U":
                SendKey(0x55, false);
                break;
            case "Z":
                SendKey(0x5A, false);
                break;
            case "R":
                SendKey(0x52, false);
                break;
            case "Escape":
                SendKey(0x1B, false);
                break;
            case "Ctrl+Z":
            case "Control+Z":
                SendRaw(0xA2, false, false);
                Thread.Sleep(15);
                SendRaw(0x5A, false, false);
                Thread.Sleep(15);
                SendRaw(0x5A, false, true);
                Thread.Sleep(15);
                SendRaw(0xA2, false, true);
                break;
            default:
                Console.WriteLine("ERROR unknown key " + token);
                Environment.Exit(4);
                break;
        }
    }

    private static void SendKey(ushort virtualKey, bool extended)
    {
        SendRaw(virtualKey, extended, false);
        Thread.Sleep(15);
        SendRaw(virtualKey, extended, true);
    }

    private static void SendRaw(ushort virtualKey, bool extended, bool keyUp)
    {
        uint flags = 0;
        if (extended)
        {
            flags |= KeyEventFExtendedKey;
        }

        if (keyUp)
        {
            flags |= KeyEventFKeyUp;
        }

        INPUT input = new INPUT
        {
            type = 1,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = virtualKey,
                    wScan = (ushort)MapVirtualKey(virtualKey, 0),
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                },
            },
        };
        uint sent = SendInput(1, ref input, Marshal.SizeOf<INPUT>());
        if (sent != 1)
        {
            Console.WriteLine(
                "ERROR SendInput failed | vk=0x" + virtualKey.ToString("X2")
                + " | cbSize=" + Marshal.SizeOf<INPUT>()
                + " | win32Error=" + Marshal.GetLastWin32Error());
            Environment.Exit(5);
        }
    }

    private static IntPtr WaitForSingleWindow(int timeoutMs)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < timeoutMs)
        {
            List<IntPtr> windows = FindTargetWindows();
            if (windows.Count == 1)
            {
                return windows[0];
            }

            Thread.Sleep(50);
        }

        List<IntPtr> remaining = FindTargetWindows();
        Console.WriteLine("WINDOW_COUNT " + remaining.Count);
        Environment.Exit(3);
        return IntPtr.Zero;
    }

    private static void SaveClientCapture(IntPtr hwnd, string outputPath, string label, Stopwatch since)
    {
        string path = Path.GetFullPath(outputPath);
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using Bitmap bitmap = CaptureClient(hwnd);
        bitmap.Save(path, ImageFormat.Png);
        Console.WriteLine(
            "CAPTURE label=" + label
            + " | utc=" + DateTime.UtcNow.ToString("o")
            + " | elapsedMs=" + since.ElapsedMilliseconds
            + " | path=" + outputPath
            + " | width=" + bitmap.Width
            + " | height=" + bitmap.Height
            + " | sha256=" + Sha256File(path));
    }

    private static void PrintPixel(string path, int x, int y, string label)
    {
        using var bitmap = new Bitmap(Path.GetFullPath(path));
        Color color = bitmap.GetPixel(x, y);
        Console.WriteLine("SAMPLE label=" + label + " | x=" + x + " | y=" + y + " | argb=#" + color.ToArgb().ToString("X8"));
    }

    private static long CountBitmapDiff(string pathA, string pathB)
    {
        using var a = new Bitmap(Path.GetFullPath(pathA));
        using var b = new Bitmap(Path.GetFullPath(pathB));
        if (a.Width != b.Width || a.Height != b.Height)
        {
            return -1;
        }

        long diff = 0;
        for (int y = 0; y < a.Height; y++)
        {
            for (int x = 0; x < a.Width; x++)
            {
                if (a.GetPixel(x, y).ToArgb() != b.GetPixel(x, y).ToArgb())
                {
                    diff++;
                }
            }
        }

        return diff;
    }

    private static void WaitUntil(Stopwatch stopwatch, int targetMs)
    {
        while (stopwatch.ElapsedMilliseconds < targetMs)
        {
            Thread.Sleep(5);
        }
    }

    private static int CommandScenario(string outDir)
    {
        // Deterministic seed-93 min-merge plan produced by the throwaway Oracle (42 moves).
        string[] plan =
        {
            "Right", "Left", "Left", "Left",
            "Down", "Down", "Down", "Up", "Down", "Down", "Down", "Up", "Down", "Down", "Up",
            "Down", "Down", "Down", "Down", "Down", "Down", "Down", "Up", "Down", "Down", "Up",
            "Down", "Left", "Down", "Down", "Down", "Down", "Down", "Up", "Left", "Down", "Down",
            "Down", "Up", "Left", "Left", "Left",
        };

        IntPtr hwnd = WaitForSingleWindow(30000);
        if (!Activate(hwnd))
        {
            Console.WriteLine("FOREGROUND_FAILED hwnd=" + hwnd.ToInt64());
            return 1;
        }

        Directory.CreateDirectory(Path.GetFullPath(outDir));
        var total = Stopwatch.StartNew();

        for (int index = 0; index < 3; index++)
        {
            SendToken(hwnd, plan[index]);
            Thread.Sleep(300);
        }

        SaveClientCapture(hwnd, Path.Combine(outDir, "live-after-3-moves.png"), "after-3-moves", total);

        var mergeClock = Stopwatch.StartNew();
        SendToken(hwnd, plan[3]);
        Thread.Sleep(60);
        SaveClientCapture(hwnd, "visual-proof/03-merge-feedback.png", "merge-feedback", mergeClock);
        SaveClientCapture(hwnd, "visual-proof/04-achievement-toast.png", "achievement-toast", mergeClock);

        WaitUntil(mergeClock, 2000);
        SaveClientCapture(hwnd, Path.Combine(outDir, "toast-at-2000.png"), "toast-at-2000", mergeClock);
        PrintPixel(Path.Combine(outDir, "toast-at-2000.png"), 575, 188, "toast-at-2000");

        WaitUntil(mergeClock, 2650);
        SaveClientCapture(hwnd, Path.Combine(outDir, "toast-mid-fade.png"), "toast-mid-fade", mergeClock);
        PrintPixel(Path.Combine(outDir, "toast-mid-fade.png"), 575, 188, "toast-mid-fade");

        WaitUntil(mergeClock, 3300);
        SaveClientCapture(hwnd, Path.Combine(outDir, "toast-gone.png"), "toast-gone", mergeClock);
        PrintPixel(Path.Combine(outDir, "toast-gone.png"), 575, 188, "toast-gone");

        for (int index = 4; index < plan.Length; index++)
        {
            SendToken(hwnd, plan[index]);
            Thread.Sleep(100);
        }

        // Five achievement toasts (First Merge, Octet, Sweet Sixteen, Triple Digits, Packed House)
        // can be queued; wait for the whole queue to drain before the game-over capture.
        Thread.Sleep(1000);
        Thread.Sleep(12000);
        SaveClientCapture(hwnd, "visual-proof/05-game-over.png", "game-over", total);

        foreach (string arrow in new[] { "Left", "Right", "Up", "Down" })
        {
            SendToken(hwnd, arrow);
            Thread.Sleep(150);
        }

        Thread.Sleep(600);
        string arrowsPath = Path.Combine(outDir, "gameover-after-arrows.png");
        SaveClientCapture(hwnd, arrowsPath, "gameover-after-arrows", total);
        long arrowsDiff = CountBitmapDiff(Path.GetFullPath("visual-proof/05-game-over.png"), Path.GetFullPath(arrowsPath));
        Console.WriteLine("GAMEOVER_ARROWS_DIFF " + arrowsDiff);

        SendToken(hwnd, "R");
        Thread.Sleep(600);
        string restartPath = Path.Combine(outDir, "after-restart.png");
        SaveClientCapture(hwnd, restartPath, "after-restart", total);

        Console.WriteLine("SCENARIO_SENDING_ESCAPE | utc=" + DateTime.UtcNow.ToString("o"));
        SendToken(hwnd, "Escape");
        Thread.Sleep(500);
        Console.WriteLine("SCENARIO_DONE | totalElapsedMs=" + total.ElapsedMilliseconds);
        return 0;
    }

    private static int CommandTimeline(string outputDir, string keyToken, int firstDelayMs)
    {
        IntPtr hwnd = SingleWindow();
        if (!Activate(hwnd))
        {
            Console.WriteLine("FOREGROUND_FAILED hwnd=" + hwnd.ToInt64());
            return 1;
        }

        string dir = Path.GetFullPath(outputDir);
        Directory.CreateDirectory(dir);
        var clock = Stopwatch.StartNew();
        string sentUtc = DateTime.UtcNow.ToString("o");
        SendToken(hwnd, keyToken);
        Console.WriteLine("SENT " + keyToken + " | sentUtc=" + sentUtc);

        int[] targetDelays = { firstDelayMs, 2000, 2650, 3300 };
        string[] labels = { "first", "at-2000", "at-2650", "at-3300" };
        for (int index = 0; index < targetDelays.Length; index++)
        {
            WaitUntil(clock, targetDelays[index]);
            string path = Path.Combine(dir, "timeline-" + labels[index] + ".png");
            using Bitmap bitmap = CaptureClient(hwnd);
            bitmap.Save(path, ImageFormat.Png);
            Color color = bitmap.GetPixel(575, 188);
            Console.WriteLine(
                "CAPTURE label=" + labels[index]
                + " | targetElapsedMs=" + targetDelays[index]
                + " | elapsedMs=" + clock.ElapsedMilliseconds
                + " | utc=" + DateTime.UtcNow.ToString("o")
                + " | path=" + path
                + " | width=" + bitmap.Width
                + " | height=" + bitmap.Height
                + " | pixel575_188=#" + color.ToArgb().ToString("X8")
                + " | sha256=" + Sha256File(path));
        }

        return 0;
    }

    private static int CommandUndoDemo(string outputDir, bool sendEscape)
    {
        IntPtr hwnd = SingleWindow();
        if (!Activate(hwnd))
        {
            Console.WriteLine("FOREGROUND_FAILED hwnd=" + hwnd.ToInt64());
            return 1;
        }

        Directory.CreateDirectory(Path.GetFullPath(outputDir));

        void Step(string token, string label, string fileName)
        {
            var clock = Stopwatch.StartNew();
            string sentUtc = DateTime.UtcNow.ToString("o");
            SendToken(hwnd, token);
            Thread.Sleep(300);
            string path = Path.Combine(outputDir, fileName);
            using Bitmap bitmap = CaptureClient(hwnd);
            bitmap.Save(path, ImageFormat.Png);
            Color color = bitmap.GetPixel(575, 188);
            Console.WriteLine(
                "STEP token=" + token
                + " | label=" + label
                + " | sentUtc=" + sentUtc
                + " | elapsedMs=" + clock.ElapsedMilliseconds
                + " | utc=" + DateTime.UtcNow.ToString("o")
                + " | path=" + path
                + " | width=" + bitmap.Width
                + " | height=" + bitmap.Height
                + " | pixel575_188=#" + color.ToArgb().ToString("X8")
                + " | sha256=" + Sha256File(path));
        }

        Step("Down", "down-before-U", "down-before-U.png");
        Step("U", "after-U", "after-U.png");
        Step("Down", "down-before-CtrlZ", "down-before-CtrlZ.png");
        Step("Ctrl+Z", "after-CtrlZ", "after-CtrlZ.png");

        if (sendEscape)
        {
            string sentUtc = DateTime.UtcNow.ToString("o");
            SendToken(hwnd, "Escape");
            Console.WriteLine("SENT Escape | sentUtc=" + sentUtc);
        }

        return 0;
    }

    private static int CommandClearFiles(string directory)
    {
        string full = Path.GetFullPath(directory);
        if (!Directory.Exists(full))
        {
            Console.WriteLine("DIR_ABSENT path=" + directory);
            return 0;
        }

        foreach (string file in Directory.GetFiles(full).OrderBy(Path.GetFileName, StringComparer.Ordinal))
        {
            File.Delete(file);
            Console.WriteLine("DELETED path=" + Path.GetRelativePath(Environment.CurrentDirectory, file));
        }

        Console.WriteLine("CLEARED directory=" + directory + " | remainingFiles=" + Directory.GetFiles(full).Length);
        return 0;
    }

    private static int CommandBannerBounds(string path)
    {
        using var bitmap = new Bitmap(Path.GetFullPath(path));
        int bannerArgb = unchecked((int)0xFFE94560);
        foreach ((string label, int top, int bottom) in new[] { ("title", 151, 169), ("description", 170, 193) })
        {
            int count = 0;
            int minX = int.MaxValue;
            int maxX = -1;
            int minY = int.MaxValue;
            int maxY = -1;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = 120; x <= 584; x++)
                {
                    if (bitmap.GetPixel(x, y).ToArgb() != bannerArgb)
                    {
                        count++;
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            Console.WriteLine(
                "BOUNDS label=" + label
                + " | scanX=120..584 | scanY=" + top + ".." + bottom
                + " | nonBannerPixels=" + count
                + " | minX=" + minX
                + " | maxX=" + maxX
                + " | minY=" + minY
                + " | maxY=" + maxY);
        }

        return 0;
    }

    private static int CommandZoomCrop(
        string source,
        string destination,
        int x,
        int y,
        int width,
        int height,
        int scale)
    {
        using Bitmap sourceImage = new Bitmap(Path.GetFullPath(source));
        using var crop = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (Graphics cropGraphics = Graphics.FromImage(crop))
        {
            cropGraphics.DrawImage(
                sourceImage,
                new Rectangle(0, 0, width, height),
                new Rectangle(x, y, width, height),
                GraphicsUnit.Pixel);
        }

        using var zoomed = new Bitmap(width * scale, height * scale, PixelFormat.Format32bppArgb);
        using (Graphics zoomGraphics = Graphics.FromImage(zoomed))
        {
            zoomGraphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            zoomGraphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            zoomGraphics.DrawImage(crop, new Rectangle(0, 0, width * scale, height * scale));
        }

        string path = Path.GetFullPath(destination);
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        zoomed.Save(path, ImageFormat.Png);
        Console.WriteLine(
            "CROPPED source=" + source
            + " | destination=" + destination
            + " | region=" + x + "," + y + "," + width + "," + height
            + " | scale=" + scale
            + " | width=" + zoomed.Width
            + " | height=" + zoomed.Height
            + " | sha256=" + Sha256File(path));
        return 0;
    }

    private static int CommandCompare(string pathA, string pathB)
    {
        using var a = new Bitmap(Path.GetFullPath(pathA));
        using var b = new Bitmap(Path.GetFullPath(pathB));
        if (a.Width != b.Width || a.Height != b.Height)
        {
            Console.WriteLine("SIZE_MISMATCH a=" + a.Width + "x" + a.Height + " b=" + b.Width + "x" + b.Height);
            return 1;
        }

        long diff = 0;
        for (int y = 0; y < a.Height; y++)
        {
            for (int x = 0; x < a.Width; x++)
            {
                if (a.GetPixel(x, y).ToArgb() != b.GetPixel(x, y).ToArgb())
                {
                    diff++;
                }
            }
        }

        Console.WriteLine("DIFF " + diff);
        return 0;
    }

    private static int CommandSample(string path, int x, int y)
    {
        using var bitmap = new Bitmap(Path.GetFullPath(path));
        if (x < 0 || y < 0 || x >= bitmap.Width || y >= bitmap.Height)
        {
            Console.WriteLine("ERROR sample out of range " + x + "," + y + " size=" + bitmap.Width + "x" + bitmap.Height);
            return 1;
        }

        Color color = bitmap.GetPixel(x, y);
        Console.WriteLine("PIXEL x=" + x + " | y=" + y + " | argb=#" + color.ToArgb().ToString("X8"));
        return 0;
    }

    private static int CommandHash(string path)
    {
        string full = Path.GetFullPath(path);
        if (!File.Exists(full))
        {
            Console.WriteLine("ABSENT path=" + path);
            return 1;
        }

        var info = new FileInfo(full);
        Console.WriteLine(
            "HASH path=" + path
            + " | length=" + info.Length
            + " | lastWriteUtc=" + info.LastWriteTimeUtc.ToString("o")
            + " | sha256=" + Sha256File(full));
        return 0;
    }

    private static int CommandCopy(string source, string destination)
    {
        string src = Path.GetFullPath(source);
        string dst = Path.GetFullPath(destination);
        string? dir = Path.GetDirectoryName(dst);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.Copy(src, dst, overwrite: true);
        Console.WriteLine("COPIED source=" + source + " | destination=" + destination + " | length=" + new FileInfo(dst).Length + " | sha256=" + Sha256File(dst));
        return 0;
    }

    private static int CommandList(string directory)
    {
        string full = Path.GetFullPath(directory);
        if (!Directory.Exists(full))
        {
            Console.WriteLine("DIR_ABSENT path=" + directory);
            return 0;
        }

        foreach (FileSystemInfo entry in new DirectoryInfo(full).GetFileSystemInfos().OrderBy(e => e.Name, StringComparer.Ordinal))
        {
            if (entry is FileInfo file)
            {
                Console.WriteLine("FILE name=" + file.Name + " | length=" + file.Length + " | modifiedUtc=" + file.LastWriteTimeUtc.ToString("o"));
            }
            else
            {
                Console.WriteLine("DIR name=" + entry.Name + " | modifiedUtc=" + entry.LastWriteTimeUtc.ToString("o"));
            }
        }

        return 0;
    }

    private static int CommandEnv()
    {
        string highScorePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "the2048",
            "highscore.txt");
        string folder = Path.GetDirectoryName(highScorePath)!;

        Console.WriteLine("UTC_NOW=" + DateTime.UtcNow.ToString("o"));
        Console.WriteLine("LOCAL_NOW=" + DateTime.Now.ToString("o"));
        Console.WriteLine("LOCALAPPDATA=" + Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        Console.WriteLine("HIGHSCORE_PATH=" + highScorePath);
        Console.WriteLine("HIGHSCORE_DIR_EXISTS=" + Directory.Exists(folder));
        Console.WriteLine("HIGHSCORE_EXISTS=" + File.Exists(highScorePath));
        if (File.Exists(highScorePath))
        {
            var info = new FileInfo(highScorePath);
            Console.WriteLine("HIGHSCORE_CONTENT_RAW=[" + File.ReadAllText(highScorePath) + "]");
            Console.WriteLine("HIGHSCORE_LENGTH=" + info.Length);
            Console.WriteLine("HIGHSCORE_LASTWRITE_UTC=" + info.LastWriteTimeUtc.ToString("o"));
            Console.WriteLine("HIGHSCORE_SHA256=" + Sha256File(highScorePath));
        }

        if (Directory.Exists(folder))
        {
            foreach (FileSystemInfo entry in new DirectoryInfo(folder).GetFileSystemInfos().OrderBy(e => e.Name, StringComparer.Ordinal))
            {
                if (entry is FileInfo file)
                {
                    Console.WriteLine("HSDIR_FILE name=" + file.Name + " | length=" + file.Length + " | modifiedUtc=" + file.LastWriteTimeUtc.ToString("o"));
                }
                else
                {
                    Console.WriteLine("HSDIR_DIR name=" + entry.Name);
                }
            }

            string[] tmpFiles = Directory.GetFiles(folder, "*.tmp");
            Console.WriteLine("TMP_FILES=" + (tmpFiles.Length == 0 ? "none" : string.Join(",", tmpFiles.Select(Path.GetFileName))));
        }
        else
        {
            Console.WriteLine("TMP_FILES=no-directory");
        }

        Console.WriteLine("OS=" + RuntimeInformation.OSDescription);
        Console.WriteLine("OS_ARCH=" + RuntimeInformation.OSArchitecture);
        Console.WriteLine("FRAMEWORK=" + RuntimeInformation.FrameworkDescription);
        Console.WriteLine("MACHINE=" + Environment.MachineName);
        Console.WriteLine("USER=" + Environment.UserName);
        Console.WriteLine("CWD=" + Environment.CurrentDirectory);
        Console.WriteLine("SEED_ENV=[" + (Environment.GetEnvironmentVariable("THE2048_SEED") ?? "<unset>") + "]");
        return 0;
    }

    private static int CommandDeleteHighScore(string backupPath)
    {
        string highScorePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "the2048",
            "highscore.txt");
        string backup = Path.GetFullPath(backupPath);
        if (!File.Exists(backup))
        {
            Console.WriteLine("ERROR backup missing " + backupPath);
            return 1;
        }

        if (File.Exists(highScorePath) && Sha256File(highScorePath) != Sha256File(backup))
        {
            Console.WriteLine("ERROR backup differs from real highscore; refusing to delete");
            return 1;
        }

        if (File.Exists(highScorePath))
        {
            File.Delete(highScorePath);
        }

        Console.WriteLine("DELETED_HIGHSCORE path=" + highScorePath + " | exists=" + File.Exists(highScorePath));
        return 0;
    }

    private static string Sha256File(string path)
    {
        using FileStream stream = File.OpenRead(path);
        byte[] hash = SHA256.HashData(stream);
        var builder = new StringBuilder(hash.Length * 2);
        foreach (byte b in hash)
        {
            builder.Append(b.ToString("x2"));
        }

        return builder.ToString();
    }

    private static string GetWindowText(IntPtr hwnd)
    {
        int length = GetWindowTextLength(hwnd);
        var builder = new StringBuilder(length + 1);
        GetWindowText(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    private static List<IntPtr> FindTargetWindows()
    {
        var results = new List<IntPtr>();
        EnumWindows((hwnd, lParam) =>
        {
            if (!IsWindowVisible(hwnd))
            {
                return true;
            }

            if (GetWindowText(hwnd) != TargetTitle)
            {
                return true;
            }

            // Only count windows owned by the The2048.App process: unrelated host processes can
            // have a visible window with the same title.
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            try
            {
                if (!string.Equals(
                        System.Diagnostics.Process.GetProcessById((int)pid).ProcessName,
                        "The2048.App",
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }
            catch (Exception)
            {
                return true;
            }

            results.Add(hwnd);
            return true;
        }, IntPtr.Zero);
        return results;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit, Size = 32)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hwnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hwnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hwnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr hwnd, ref POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll")]
    private static extern uint SendInput(uint nInputs, ref INPUT pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
}