using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Native.SetProcessDpiAwarenessContext(new IntPtr(-4));
        bool created;
        using (var instance = new Mutex(true, @"Local\NetSandwich", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var meter = new Meter()) Application.Run();
        }
    }
}

internal sealed class Rates
{
    private Dictionary<string, long[]> previous = new Dictionary<string, long[]>();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private double last;

    internal void Read(out double download, out double upload)
    {
        var current = new Dictionary<string, long[]>();
        double now = clock.Elapsed.TotalSeconds;
        download = upload = 0;
        try
        {
            foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up ||
                    adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    adapter.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                    continue;
                try
                {
                    var stats = adapter.GetIPStatistics();
                    long[] next = { stats.BytesReceived, stats.BytesSent };
                    current[adapter.Id] = next;
                    long[] old;
                    if (now > last && previous.TryGetValue(adapter.Id, out old))
                    {
                        download += Math.Max(0, next[0] - old[0]) / (now - last);
                        upload += Math.Max(0, next[1] - old[1]) / (now - last);
                    }
                }
                catch (NetworkInformationException) { }
            }
        }
        catch (NetworkInformationException) { }
        previous = current;
        last = now;
    }

    internal static string Format(double speed)
    {
        if (speed < 999.5) return FormatUnit(speed, "B");
        if (speed < 999500) return FormatUnit(speed / 1000, "K");
        if (speed < 999500000) return FormatUnit(speed / 1000000, "M");
        return FormatUnit(speed / 1000000000, "G");
    }

    private static string FormatUnit(double speed, string unit)
    {
        return speed.ToString(speed < 9.95 && unit != "B" ? "0.#" : "0", CultureInfo.InvariantCulture) + unit;
    }
}

internal sealed class Meter : NativeWindow, IDisposable
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "NetSandwich";
    private readonly Rates rates = new Rates();
    private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1000 };
    private readonly ContextMenuStrip menu = new ContextMenuStrip();
    private readonly ToolStripLabel reading = new ToolStripLabel();
    private readonly ToolStripMenuItem startup = new ToolStripMenuItem("登录时启动");
    private Rectangle lastLocation;
    private string lastLabel;
    private double lastDownload;
    private double lastUpload;
    private Color lastColor;
    private bool showing;

    internal Meter()
    {
        CreateHandle(new CreateParams
        {
            Caption = "NetSandwich",
            Style = unchecked((int)0x80000000),
            ExStyle = 0x08080088 // No activation, layered, tool window, topmost.
        });
        startup.Click += ToggleStartup;
        menu.Items.Add(reading);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(startup);
        menu.Items.Add("退出网速显示", null, delegate { Application.ExitThread(); });
        timer.Tick += delegate { Refresh(); };
        Refresh();
        timer.Start();
    }

    private void ToggleStartup(object sender, EventArgs e)
    {
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (key.GetValue(RunName) == null)
                    key.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                else
                    key.DeleteValue(RunName, false);
            }
        }
        catch (Exception ex)
        {
            if (!(ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)) throw;
            MessageBox.Show("无法修改登录启动设置。", "网速三明治");
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0021) // WM_MOUSEACTIVATE
        {
            message.Result = new IntPtr(3); // MA_NOACTIVATE
            return;
        }
        if (message.Msg == 0x0205) // WM_RBUTTONUP
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                startup.Checked = key != null && key.GetValue(RunName) != null;
            reading.Text = string.Format(CultureInfo.InvariantCulture,
                "上行 {0:0.0} KB/s    下行 {1:0.0} KB/s", lastUpload / 1000, lastDownload / 1000);
            menu.Show(Cursor.Position);
            return;
        }
        base.WndProc(ref message);
    }

    private void Refresh()
    {
        double download, upload;
        rates.Read(out download, out upload);
        lastDownload = download;
        lastUpload = upload;
        float scale;
        int bandHeight;
        Rectangle position = Locate(out scale, out bandHeight);
        if (position.IsEmpty)
        {
            if (showing) Native.ShowWindow(Handle, 0);
            showing = false;
            return;
        }

        string down = Rates.Format(download);
        string up = Rates.Format(upload);
        string label = down + "|" + up + "|" + bandHeight;
        bool dark = (int)Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "SystemUsesLightTheme", 1) == 0;
        Color color = SystemInformation.HighContrast ? SystemColors.WindowText :
            dark ? Color.FromArgb(245, 245, 245) : Color.FromArgb(30, 30, 30);

        if (showing && position == lastLocation && label == lastLabel && color == lastColor)
            return;

        using (var bitmap = new Bitmap(position.Width, position.Height, PixelFormat.Format32bppPArgb))
        using (var graphics = Graphics.FromImage(bitmap))
        using (var font = new Font("Segoe UI Variable Text", 10 * scale, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(color))
        using (var hitArea = new SolidBrush(Color.FromArgb(2, color)))
        using (var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip
        })
        {
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            DrawLabel(graphics, font, brush, hitArea, format, up,
                new RectangleF(0, 0, position.Width, bandHeight));
            DrawLabel(graphics, font, brush, hitArea, format, down,
                new RectangleF(0, position.Height - bandHeight, position.Width, bandHeight));

            if (!Native.Draw(Handle, bitmap, position.Location)) return;
        }
        Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0053);
        showing = true;
        lastLocation = position;
        lastLabel = label;
        lastColor = color;
    }

    private static void DrawLabel(Graphics graphics, Font font, Brush brush, Brush hitArea,
                                  StringFormat format, string value, RectangleF bounds)
    {
        graphics.FillRectangle(hitArea, bounds);
        var state = graphics.Save();
        graphics.SetClip(bounds);
        graphics.DrawString(value, font, brush, bounds, format);
        graphics.Restore(state);
    }

    private static Rectangle Locate(out float scale, out int bandHeight)
    {
        scale = 1;
        bandHeight = 0;
        IntPtr taskbar = Native.FindWindow("Shell_TrayWnd", null);
        Rectangle taskbarBox;
        if (taskbar == IntPtr.Zero || !Native.Box(taskbar, out taskbarBox) ||
            !Native.IsWindowVisible(taskbar)) return Rectangle.Empty;

        Rectangle screen = Screen.FromHandle(taskbar).Bounds;
        if (Rectangle.Intersect(screen, taskbarBox).Height < taskbarBox.Height - 2)
            return Rectangle.Empty;

        IntPtr foreground = Native.GetForegroundWindow();
        Rectangle foregroundBox;
        if (foreground != taskbar && foreground != Native.GetDesktopWindow() &&
            foreground != Native.GetShellWindow() && Native.Box(foreground, out foregroundBox) &&
            foregroundBox.Contains(screen) && !Native.IsZoomed(foreground))
            return Rectangle.Empty;

        scale = Math.Max(1f, Native.GetDpiForWindow(taskbar) / 96f);
        try
        {
            var element = AutomationElement.RootElement.FindFirst(TreeScope.Children,
                new PropertyCondition(AutomationElement.ClassNameProperty, "Shell_TrayWnd"));
            if (element == null) return Rectangle.Empty;

            var network = FindNetwork(element, 0);
            if (network == null) return Rectangle.Empty;
            var walker = TreeWalker.RawViewWalker;
            for (var part = walker.GetFirstChild(network); part != null; part = walker.GetNextSibling(part))
            {
                var ink = part.Current.BoundingRectangle;
                if (ink.IsEmpty || part.Current.AutomationId != "InnerTextBlock") continue;
                int room = (int)Math.Floor(Math.Min(ink.Top - taskbarBox.Top,
                    taskbarBox.Bottom - ink.Bottom));
                if (room < 11 * scale) return Rectangle.Empty;
                bandHeight = (int)Math.Min(room, Math.Ceiling(14 * scale));
                int gap = (int)Math.Min(room - bandHeight, Math.Round(2 * scale));
                int halfWidth = (int)Math.Ceiling(15 * scale);
                int center = (int)Math.Round(ink.Left + ink.Width / 2);
                return Rectangle.FromLTRB(center - halfWidth, (int)ink.Top - gap - bandHeight,
                    center + halfWidth, (int)ink.Bottom + gap + bandHeight);
            }
            return Rectangle.Empty;
        }
        catch (Exception ex)
        {
            if (!(ex is ElementNotAvailableException || ex is InvalidOperationException || ex is COMException)) throw;
            return Rectangle.Empty;
        }
    }

    private static AutomationElement FindNetwork(AutomationElement element, int depth)
    {
        if (depth > 8 || element.Current.AutomationId == "TaskbarFrame") return null;

        string id = element.Current.AutomationId;
        if (id == "SystemTrayIcon" && (element.Current.ClassName == "SystemTray.AccentButton" ||
                element.Current.ClassName == "SystemTray.OmniButtonLeft") &&
                (element.Current.Name.StartsWith("网络") ||
                 element.Current.Name.StartsWith("Network", StringComparison.OrdinalIgnoreCase))) return element;

        var walker = TreeWalker.RawViewWalker;
        for (var child = walker.GetFirstChild(element); child != null; child = walker.GetNextSibling(child))
        {
            var network = FindNetwork(child, depth + 1);
            if (network != null) return network;
        }
        return null;
    }

    public void Dispose()
    {
        timer.Dispose();
        menu.Dispose();
        DestroyHandle();
    }
}

internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { internal int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Blend { internal byte Operation, Flags, Opacity, Alpha; }

    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern IntPtr FindWindow(string type, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string type, string name);
    [DllImport("user32.dll")] internal static extern int GetDpiForWindow(IntPtr window);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] internal static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] internal static extern bool IsZoomed(IntPtr window);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, int flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect bounds);
    [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destination,
        ref Point position, ref Size size, IntPtr source, ref Point origin, int key, ref Blend blend, int flags);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);

    internal static bool Box(IntPtr window, out Rectangle result)
    {
        Rect bounds;
        bool success = GetWindowRect(window, out bounds);
        result = Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        return success;
    }

    internal static bool Draw(IntPtr window, Bitmap bitmap, Point position)
    {
        IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
        IntPtr image = bitmap.GetHbitmap(Color.FromArgb(0));
        IntPtr old = SelectObject(dc, image);
        try
        {
            Size size = bitmap.Size;
            Point origin = Point.Empty;
            var blend = new Blend { Opacity = 255, Alpha = 1 };
            return UpdateLayeredWindow(window, IntPtr.Zero, ref position, ref size,
                dc, ref origin, 0, ref blend, 2);
        }
        finally
        {
            SelectObject(dc, old);
            DeleteObject(image);
            DeleteDC(dc);
        }
    }
}











