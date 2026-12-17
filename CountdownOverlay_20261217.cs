using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Globalization;
using System.Media;

namespace CountdownOverlay
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            bool selftest = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--selftest" || args[i] == "/selftest") selftest = true;
            }

            if (selftest)
            {
                Environment.Exit(SelfTest.Run());
                return;
            }

            try { SetProcessDPIAware(); } catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            OverlayForm form = new OverlayForm();
            bool wantBar = false;
            bool wantDialog = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--demo="))
                {
                    int d;
                    if (int.TryParse(args[i].Substring(7), out d)) form.SetDurationAndStart(d);
                }
                if (args[i] == "--bar") wantBar = true;
                if (args[i] == "--dialog") wantDialog = true;
            }
            if (wantBar || wantDialog)
            {
                form.Shown += delegate
                {
                    if (wantBar) form.ToggleControlBar(true);
                    if (wantDialog) form.OpenTimeDialog();
                };
            }
            Application.Run(form);
        }
    }

    // ---------------- pure helpers ----------------

    internal static class Timber
    {
        public static bool TryParse(string raw, out int totalSeconds)
        {
            totalSeconds = 0;
            if (raw == null) return false;
            string s = raw.Trim();
            if (s.Length == 0) return false;
            s = s.Replace('\uFF1A', ':').Replace(' ', '\u0000');
            s = s.Replace("\u0000", string.Empty);
            string[] parts = s.Split(':');
            try
            {
                if (parts.Length == 1)
                {
                    int minutes;
                    if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out minutes)) return false;
                    if (minutes < 0 || minutes > 6000) return false;
                    totalSeconds = minutes * 60;
                    return true;
                }
                if (parts.Length == 2)
                {
                    int m, sec;
                    if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out m)) return false;
                    if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out sec)) return false;
                    if (m < 0 || sec < 0 || sec > 59) return false;
                    totalSeconds = m * 60 + sec;
                    return totalSeconds <= 359999;
                }
                if (parts.Length == 3)
                {
                    int h, m, sec;
                    if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out h)) return false;
                    if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out m)) return false;
                    if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out sec)) return false;
                    if (h < 0 || h > 99 || m < 0 || m > 59 || sec < 0 || sec > 59) return false;
                    totalSeconds = h * 3600 + m * 60 + sec;
                    return true;
                }
                return false;
            }
            catch { return false; }
        }

        public static string Format(int totalSeconds)
        {
            if (totalSeconds < 0) totalSeconds = 0;
            int h = totalSeconds / 3600;
            int m = (totalSeconds % 3600) / 60;
            int s = totalSeconds % 60;
            if (h > 0) return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", h, m, s);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", m, s);
        }
    }

    internal static class SelfTest
    {
        public static int Run()
        {
            string log = AppDomain.CurrentDomain.BaseDirectory + "selftest-result.txt";
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            int failures = 0;

            Action<string, bool> check = delegate(string name, bool ok)
            {
                sb.AppendLine((ok ? "PASS  " : "FAIL  ") + name);
                if (!ok) failures++;
            };

            int v;
            check("parse '15' => 900", Timber.TryParse("15", out v) && v == 900);
            check("parse '15:30' => 930", Timber.TryParse("15:30", out v) && v == 930);
            check("parse '1:30:00' => 5400", Timber.TryParse("1:30:00", out v) && v == 5400);
            check("parse full-width colon", Timber.TryParse("1\uFF1A30", out v) && v == 90);
            check("parse spaces", Timber.TryParse(" 5 ", out v) && v == 300);
            check("reject 'aa'", !Timber.TryParse("aa", out v));
            check("reject empty", !Timber.TryParse("", out v));
            check("reject '1:99'", !Timber.TryParse("1:99", out v));
            check("format 0 => 00:00", Timber.Format(0) == "00:00");
            check("format 90 => 01:30", Timber.Format(90) == "01:30");
            check("format 5400 => 1:30:00", Timber.Format(5400) == "1:30:00");
            check("format 3661 => 1:01:01", Timber.Format(3661) == "1:01:01");

            sb.AppendLine();
            sb.AppendLine(failures == 0 ? "SELFTEST OK" : ("SELFTEST FAILED: " + failures));
            try { File.WriteAllText(log, sb.ToString()); } catch { }
            return failures == 0 ? 0 : 1;
        }
    }

    // ---------------- design tokens ----------------

    internal static class Theme
    {
        public static readonly Color BgTop = Color.FromArgb(0x16, 0x1B, 0x22);
        public static readonly Color BgBottom = Color.FromArgb(0x0A, 0x0D, 0x11);
        public static readonly Color Hairline = Color.FromArgb(30, 255, 255, 255);
        public static readonly Color TextMain = Color.FromArgb(0xE2, 0xE8, 0xF0);
        public static readonly Color TextDim = Color.FromArgb(0x86, 0x95, 0xA8);
        public static readonly Color IdleText = Color.FromArgb(0xAE, 0xB9, 0xC8);

        public static readonly Color Mint = Color.FromArgb(0x5B, 0xE4, 0x9B);
        public static readonly Color Ivory = Color.FromArgb(0xE9, 0xEF, 0xF5);
        public static readonly Color Amber = Color.FromArgb(0xFF, 0xB0, 0x20);
        public static readonly Color Coral = Color.FromArgb(0xFF, 0x5D, 0x5D);
        public static readonly Color Ice = Color.FromArgb(0x8C, 0xB4, 0xFF);

        public static readonly Color Surface = Color.FromArgb(0x14, 0x18, 0x1D);
        public static readonly Color InputBg = Color.FromArgb(0x0E, 0x12, 0x16);
        public static readonly Color Border = Color.FromArgb(0x2A, 0x30, 0x38);
        public static readonly Color Hover = Color.FromArgb(0x25, 0x2D, 0x36);
        public static readonly Color Chip = Color.FromArgb(0x1C, 0x22, 0x29);

        private static string _digitFamily;

        public static string DigitFamily
        {
            get
            {
                if (_digitFamily != null) return _digitFamily;
                string result = "Segoe UI";
                try
                {
                    using (InstalledFontCollection fc = new InstalledFontCollection())
                    {
                        for (int i = 0; i < fc.Families.Length; i++)
                        {
                            if (string.Equals(fc.Families[i].Name, "Bahnschrift", StringComparison.OrdinalIgnoreCase))
                            {
                                result = "Bahnschrift";
                                break;
                            }
                        }
                    }
                }
                catch { }
                _digitFamily = result;
                return result;
            }
        }

        public static int Radius(int w, int h)
        {
            int r = Math.Min(w, h) / 10;
            if (r < 10) r = 10;
            if (r > 26) r = 26;
            return r;
        }

        public static GraphicsPath RoundedPath(Rectangle r, int radius)
        {
            int d = Math.Max(2, radius * 2);
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath Pill(Rectangle r)
        {
            GraphicsPath p = new GraphicsPath();
            int d = r.Height;
            if (r.Width <= d)
            {
                p.AddEllipse(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 90, 180);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 180);
            p.CloseFigure();
            return p;
        }

        public static Button GhostButton(string text, Rectangle bounds, float size)
        {
            Button b = new Button();
            b.Text = text;
            b.Bounds = bounds;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Hover;
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(0x30, 0x39, 0x44);
            b.BackColor = Chip;
            b.ForeColor = Color.FromArgb(0xC9, 0xD2, 0xDE);
            b.Font = new Font("Microsoft YaHei UI", size, FontStyle.Regular);
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
            return b;
        }

        public static Button AccentButton(string text, Rectangle bounds, float size)
        {
            Button b = new Button();
            b.Text = text;
            b.Bounds = bounds;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(0x7C, 0xF0, 0xB6);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(0x45, 0xC9, 0x83);
            b.BackColor = Mint;
            b.ForeColor = Color.FromArgb(0x06, 0x14, 0x0D);
            b.Font = new Font("Microsoft YaHei UI", size, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
            return b;
        }
    }

    // ---------------- native ----------------

    internal static class Native
    {
        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // multi-monitor helpers
        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint dwFlags);
        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(Point pt, uint dwFlags);
        [DllImport("user32.dll")]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, out MONITORINFO lpmi);
        [DllImport("user32.dll")]
        public static extern IntPtr GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFOEX lpmi);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr MonitorFromWindowW(IntPtr hWnd, uint dwFlags);

        public const uint MONITOR_DEFAULTTONULL = 0x00000000;
        public const uint MONITOR_DEFAULTTOPRIMARY = 0x00000001;
        public const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        public const uint MONITORINFOF_PRIMARY = 0x00000001;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
            public int Width { get { return Right - Left; } }
            public int Height { get { return Bottom - Top; } }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public char[] szDevice;
        }

        public static Rectangle MonitorRect(IntPtr hMonitor)
        {
            MONITORINFO mi = new MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            if (GetMonitorInfo(hMonitor, out mi))
                return new Rectangle(mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Width, mi.rcMonitor.Height);
            return Rectangle.Empty;
        }

        public static Rectangle MonitorRectOfWindow(IntPtr hWnd)
        {
            IntPtr h = MonitorFromWindow(hWnd, MONITOR_DEFAULTTONEAREST);
            if (h == IntPtr.Zero) return Rectangle.Empty;
            return MonitorRect(h);
        }

        public static Rectangle MonitorRectOfPoint(Point p)
        {
            IntPtr h = MonitorFromPoint(p, MONITOR_DEFAULTTONEAREST);
            if (h == IntPtr.Zero) return Rectangle.Empty;
            return MonitorRect(h);
        }

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
    }

    // ---------------- main overlay ----------------

    internal sealed class OverlayForm : Form
    {
        internal enum RunState { Idle, Running, Paused, Finished }

        private readonly Timer _tick = new Timer();
        private readonly Timer _topmostGuard = new Timer();

        internal RunState State = RunState.Idle;
        private int _totalSeconds = 900;
        private double _remaining = 900.0;
        private DateTime _endAt;
        private DateTime _finishedAt = DateTime.MinValue;
        private bool _muted;
        private bool _translucent;
        private bool _dragging;
        private Point _dragStart;
        private Point _dragOrigin;
        private string _inputHistory = "15:00";

        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private ToolStripMenuItem _startPauseItem;
        private ToolStripMenuItem _muteItem;
        private ToolStripMenuItem _translucentItem;
        private ToolStripMenuItem _controlItem;
        private ToolStripMenuItem _screenRoot;

        private ControlBarForm _controlBar;
        private string _configPath;

        // Full-screen covers opened on every monitor when the timer finishes.
        private readonly List<CoverForm> _covers = new List<CoverForm>();
        private bool _coversActive;

        private const int HK_TOGGLE = 1;
        private const int HK_RESET = 2;
        private const int HK_DIALOG = 3;
        private const int HK_5 = 4;
        private const int HK_10 = 5;
        private const int HK_15 = 6;
        private const int HK_20 = 7;
        private const int HK_30 = 8;
        private const int HK_1 = 10;
        private const int HK_3 = 11;
        private const int HK_8 = 12;
        private const int HK_BAR = 9;
        private bool _hotkeysRegistered;

        public OverlayForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.BackColor = Theme.BgBottom;
            this.Opacity = 1.0;
            this.MinimumSize = new Size(180, 90);
            this.Text = "倒计时";
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            _configPath = ResolveConfigPath();
            LoadConfig();
            EnsureBoundsOnScreen();
            ApplyOpacity();
            ApplyRoundedRegion();

            BuildMenu();

            this.MouseDown += OnFormMouseDown;
            this.MouseMove += OnFormMouseMove;
            this.MouseUp += OnFormMouseUp;
            this.MouseDoubleClick += OnFormDoubleClick;
            this.KeyDown += OnFormKeyDown;

            _tick.Interval = 100;
            _tick.Tick += OnTick;
            _tick.Start();

            _topmostGuard.Interval = 800;
            _topmostGuard.Tick += delegate
            {
                try
                {
                    Native.SetWindowPos(this.Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                        Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
                }
                catch { }
            };
            _topmostGuard.Start();
        }

        // ---------------- public surface (used by the control bar) ----------------

        public bool IsRunning { get { return State == RunState.Running; } }

        public int RemainingSeconds { get { return (int)Math.Ceiling(_remaining); } }

        public string RemainingText
        {
            get { return State == RunState.Finished ? "00:00" : Timber.Format(RemainingSeconds); }
        }

        public Color Accent
        {
            get
            {
                if (State == RunState.Finished) return Theme.Coral;
                if (State == RunState.Paused) return Theme.Ice;
                if (State == RunState.Idle) return Theme.IdleText;
                if (_remaining <= 10.0) return Theme.Coral;
                if (_remaining <= 60.0) return Theme.Amber;
                return Theme.Ivory;
            }
        }

        // ---------------- config ----------------

        private static string ResolveConfigPath()
        {
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                string p = Path.Combine(dir, "countdown-tool.ini");
                File.WriteAllText(p, File.Exists(p) ? File.ReadAllText(p) : "# countdown tool settings");
                return p;
            }
            catch
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CountdownOverlay");
                try { Directory.CreateDirectory(dir); } catch { }
                return Path.Combine(dir, "countdown-tool.ini");
            }
        }

        private void LoadConfig()
        {
            Rectangle r = new Rectangle(0, 0, 480, 176);
            int seconds = 900;
            bool muted = false;
            bool translucent = false;
            bool hasPos = false;
            try
            {
                if (File.Exists(_configPath))
                {
                    foreach (string line in File.ReadAllLines(_configPath))
                    {
                        string t = line.Trim();
                        if (t.Length == 0 || t.StartsWith("#")) continue;
                        int eq = t.IndexOf('=');
                        if (eq <= 0) continue;
                        string k = t.Substring(0, eq).Trim().ToLowerInvariant();
                        string val = t.Substring(eq + 1).Trim();
                        int n;
                        switch (k)
                        {
                            case "x":
                                if (int.TryParse(val, out n)) { r.X = n; hasPos = true; }
                                break;
                            case "y":
                                if (int.TryParse(val, out n)) { r.Y = n; hasPos = true; }
                                break;
                            case "w": if (int.TryParse(val, out n) && n >= 180) r.Width = n; break;
                            case "h": if (int.TryParse(val, out n) && n >= 90) r.Height = n; break;
                            case "seconds": if (int.TryParse(val, out n) && n > 0) seconds = n; break;
                            case "muted": muted = val == "1" || val.ToLowerInvariant() == "true"; break;
                            case "translucent": translucent = val == "1" || val.ToLowerInvariant() == "true"; break;
                        }
                    }
                }
            }
            catch { }

            if (r.Width < 180) r.Width = 480;
            if (r.Height < 90) r.Height = 176;
            if (!hasPos)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                r.X = wa.Right - r.Width - 44;
                r.Y = wa.Top + 44;
            }
            this.Bounds = r;
            _totalSeconds = seconds;
            _remaining = seconds;
            _muted = muted;
            _translucent = translucent;
            _inputHistory = Timber.Format(seconds);
        }

        private void EnsureBoundsOnScreen()
        {
            Rectangle b = this.Bounds;
            bool visible = false;
            foreach (Screen sc in Screen.AllScreens)
            {
                if (sc.WorkingArea.IntersectsWith(b)) { visible = true; break; }
            }
            if (!visible)
            {
                Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                b = new Rectangle(wa.Right - 480 - 44, wa.Top + 44, 480, 176);
                this.Bounds = b;
            }
        }

        private void SaveConfig()
        {
            try
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("# countdown tool settings");
                sb.AppendLine("x=" + this.Bounds.X);
                sb.AppendLine("y=" + this.Bounds.Y);
                sb.AppendLine("w=" + this.Bounds.Width);
                sb.AppendLine("h=" + this.Bounds.Height);
                sb.AppendLine("seconds=" + _totalSeconds);
                sb.AppendLine("muted=" + (_muted ? "1" : "0"));
                sb.AppendLine("translucent=" + (_translucent ? "1" : "0"));
                File.WriteAllText(_configPath, sb.ToString());
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveConfig();
            _tick.Stop();
            _topmostGuard.Stop();
            UnregisterHotkeys();
            TeardownCovers();
            if (_controlBar != null && !_controlBar.IsDisposed) _controlBar.Close();
            base.OnFormClosing(e);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterHotkeys();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY)
            {
                HandleHotkey(m.WParam.ToInt32());
            }
            base.WndProc(ref m);
        }

        private void RegisterHotkeys()
        {
            if (_hotkeysRegistered) return;
            try
            {
                Native.RegisterHotKey(this.Handle, HK_TOGGLE, Native.MOD_CONTROL | Native.MOD_ALT, 0x53); // S
                Native.RegisterHotKey(this.Handle, HK_RESET, Native.MOD_CONTROL | Native.MOD_ALT, 0x52);  // R
                Native.RegisterHotKey(this.Handle, HK_DIALOG, Native.MOD_CONTROL | Native.MOD_ALT, 0x44); // D
                Native.RegisterHotKey(this.Handle, HK_5, Native.MOD_CONTROL | Native.MOD_ALT, 0x30);      // 0
                Native.RegisterHotKey(this.Handle, HK_10, Native.MOD_CONTROL | Native.MOD_ALT, 0x31);     // 1
                Native.RegisterHotKey(this.Handle, HK_15, Native.MOD_CONTROL | Native.MOD_ALT, 0x32);     // 2
                Native.RegisterHotKey(this.Handle, HK_20, Native.MOD_CONTROL | Native.MOD_ALT, 0x33);     // 3
                Native.RegisterHotKey(this.Handle, HK_30, Native.MOD_CONTROL | Native.MOD_ALT, 0x34);     // 4
                Native.RegisterHotKey(this.Handle, HK_1, Native.MOD_CONTROL | Native.MOD_ALT, 0x35);       // 5
                Native.RegisterHotKey(this.Handle, HK_3, Native.MOD_CONTROL | Native.MOD_ALT, 0x36);       // 6
                Native.RegisterHotKey(this.Handle, HK_8, Native.MOD_CONTROL | Native.MOD_ALT, 0x37);       // 7
                Native.RegisterHotKey(this.Handle, HK_BAR, Native.MOD_CONTROL | Native.MOD_ALT, 0x43);    // C
                _hotkeysRegistered = true;
            }
            catch { }
        }

        private void UnregisterHotkeys()
        {
            if (!_hotkeysRegistered) return;
            try
            {
                Native.UnregisterHotKey(this.Handle, HK_TOGGLE);
                Native.UnregisterHotKey(this.Handle, HK_RESET);
                Native.UnregisterHotKey(this.Handle, HK_DIALOG);
                Native.UnregisterHotKey(this.Handle, HK_5);
                Native.UnregisterHotKey(this.Handle, HK_10);
                Native.UnregisterHotKey(this.Handle, HK_15);
                Native.UnregisterHotKey(this.Handle, HK_20);
                Native.UnregisterHotKey(this.Handle, HK_30);
                Native.UnregisterHotKey(this.Handle, HK_1);
                Native.UnregisterHotKey(this.Handle, HK_3);
                Native.UnregisterHotKey(this.Handle, HK_8);
                Native.UnregisterHotKey(this.Handle, HK_BAR);
            }
            catch { }
            _hotkeysRegistered = false;
        }

        private void HandleHotkey(int id)
        {
            switch (id)
            {
                case HK_TOGGLE: ToggleStartPause(); break;
                case HK_RESET: ResetTimer(); break;
                case HK_DIALOG: OpenTimeDialog(); break;
                case HK_5: SetDurationAndStart(300); break;
                case HK_10: SetDurationAndStart(600); break;
                case HK_15: SetDurationAndStart(900); break;
                case HK_20: SetDurationAndStart(1200); break;
                case HK_30: SetDurationAndStart(1800); break;
                case HK_1: SetDurationAndStart(60); break;
                case HK_3: SetDurationAndStart(180); break;
                case HK_8: SetDurationAndStart(480); break;
                case HK_BAR: ToggleControlBar(); break;
            }
        }

        // ---------------- menu ----------------

        private void BuildMenu()
        {
            _menu.ShowImageMargin = false;
            _menu.Font = new Font("Microsoft YaHei UI", 9.5f);
            _menu.BackColor = Theme.Surface;
            _menu.ForeColor = Theme.TextMain;
            _menu.Renderer = new DarkMenuRenderer();

            ToolStripMenuItem setItem = new ToolStripMenuItem("设置时间…");
            setItem.ShortcutKeyDisplayString = "Ctrl+Alt+D";
            setItem.Click += delegate { OpenTimeDialog(); };
            _menu.Items.Add(setItem);

            _startPauseItem = new ToolStripMenuItem("开始");
            _startPauseItem.ShortcutKeyDisplayString = "Ctrl+Alt+S";
            _startPauseItem.Click += delegate { ToggleStartPause(); };
            _menu.Items.Add(_startPauseItem);

            ToolStripMenuItem resetItem = new ToolStripMenuItem("重置");
            resetItem.ShortcutKeyDisplayString = "Ctrl+Alt+R";
            resetItem.Click += delegate { ResetTimer(); };
            _menu.Items.Add(resetItem);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem quick = new ToolStripMenuItem("快速开始");
            AddQuick(quick, "1 分钟", "Ctrl+Alt+5", 60);
            AddQuick(quick, "3 分钟", "Ctrl+Alt+6", 180);
            AddQuick(quick, "5 分钟", "Ctrl+Alt+0", 300);
            AddQuick(quick, "8 分钟", "Ctrl+Alt+7", 480);
            AddQuick(quick, "15 分钟", "Ctrl+Alt+2", 900);
            AddQuick(quick, "20 分钟", "Ctrl+Alt+3", 1200);
            AddQuick(quick, "30 分钟", "Ctrl+Alt+4", 1800);
            _menu.Items.Add(quick);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem sizeSmall = new ToolStripMenuItem("小窗");
            sizeSmall.Click += delegate { SetPreset(new Size(320, 126)); };
            ToolStripMenuItem sizeMid = new ToolStripMenuItem("中窗");
            sizeMid.Click += delegate { SetPreset(new Size(480, 176)); };
            ToolStripMenuItem sizeLarge = new ToolStripMenuItem("大窗（远看清）");
            sizeLarge.Click += delegate { SetPreset(new Size(760, 290)); };
            _menu.Items.Add(sizeSmall);
            _menu.Items.Add(sizeMid);
            _menu.Items.Add(sizeLarge);

            _screenRoot = new ToolStripMenuItem("放到屏幕");
            _menu.Items.Add(_screenRoot);
            RebuildScreenMenu();

            _controlItem = new ToolStripMenuItem("显示控制条（扩展模式）");
            _controlItem.CheckOnClick = false;
            _controlItem.Click += delegate { ToggleControlBar(); };
            _menu.Items.Add(_controlItem);

            _translucentItem = new ToolStripMenuItem("半透明背景");
            _translucentItem.CheckOnClick = true;
            _translucentItem.Checked = _translucent;
            _translucentItem.Click += delegate
            {
                _translucent = _translucentItem.Checked;
                ApplyOpacity();
                SaveConfig();
            };
            _menu.Items.Add(_translucentItem);

            _muteItem = new ToolStripMenuItem("静音提示");
            _muteItem.CheckOnClick = true;
            _muteItem.Checked = _muted;
            _muteItem.Click += delegate { _muted = _muteItem.Checked; SaveConfig(); };
            _menu.Items.Add(_muteItem);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem quitItem = new ToolStripMenuItem("退出");
            quitItem.ShortcutKeyDisplayString = "Ctrl+Q";
            quitItem.Click += delegate { this.Close(); };
            _menu.Items.Add(quitItem);

            this.ContextMenuStrip = _menu;
        }

        private void AddQuick(ToolStripMenuItem parent, string text, string key, int seconds)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            it.ShortcutKeyDisplayString = key;
            int sec = seconds;
            it.Click += delegate { SetDurationAndStart(sec); };
            parent.DropDownItems.Add(it);
        }

        private void RebuildScreenMenu()
        {
            _screenRoot.DropDownItems.Clear();
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                Screen sc = screens[i];
                string label = string.Format(CultureInfo.InvariantCulture,
                    "屏幕 {0}（{1}×{2}）{3}", i + 1, sc.Bounds.Width, sc.Bounds.Height,
                    sc.Primary ? " 主屏" : "");
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem(label);
                it.Click += delegate { PlaceOnScreen(idx); };
                _screenRoot.DropDownItems.Add(it);
            }
            ToolStripMenuItem under = new ToolStripMenuItem("鼠标所在屏幕");
            under.Click += delegate { PlaceOnScreen(Screen.FromPoint(Cursor.Position)); };
            _screenRoot.DropDownItems.Add(under);
        }

        private void PlaceOnScreen(int index)
        {
            Screen[] screens = Screen.AllScreens;
            if (index < 0 || index >= screens.Length) return;
            PlaceOnScreen(screens[index]);
        }

        private void PlaceOnScreen(Screen screen)
        {
            Rectangle wa = screen.WorkingArea;
            this.Bounds = new Rectangle(wa.Right - this.Width - 44, wa.Top + 44, this.Width, this.Height);
            SaveConfig();
            this.Invalidate();
        }

        private void RefreshMenuText()
        {
            if (_startPauseItem != null)
                _startPauseItem.Text = (State == RunState.Running) ? "暂停" : "开始";
            if (_controlItem != null)
                _controlItem.Checked = _controlBar != null && !_controlBar.IsDisposed;
        }

        private void ApplyOpacity()
        {
            this.Opacity = _translucent ? 0.9 : 1.0;
        }

        private void ApplyRoundedRegion()
        {
            if (this.Width <= 20 || this.Height <= 20) return;
            using (GraphicsPath path = Theme.RoundedPath(new Rectangle(0, 0, this.Width, this.Height), Theme.Radius(this.Width, this.Height)))
            {
                Region old = this.Region;
                this.Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyRoundedRegion();
        }

        private void SetPreset(Size s)
        {
            Rectangle b = this.Bounds;
            this.Bounds = new Rectangle(b.X, b.Y, s.Width, s.Height);
            SaveConfig();
            this.Invalidate();
        }

        // ---------------- timer logic ----------------

        public void ToggleStartPause()
        {
            TeardownCovers();
            if (State == RunState.Running)
            {
                _remaining = Math.Max(0.0, (_endAt - DateTime.Now).TotalSeconds);
                State = RunState.Paused;
            }
            else if (State == RunState.Idle || State == RunState.Paused)
            {
                if (_remaining <= 0.05) _remaining = _totalSeconds;
                _endAt = DateTime.Now.AddSeconds(_remaining);
                State = RunState.Running;
            }
            else if (State == RunState.Finished)
            {
                _remaining = _totalSeconds;
                _endAt = DateTime.Now.AddSeconds(_remaining);
                State = RunState.Running;
            }
            RefreshMenuText();
            this.Invalidate();
        }

        public void ResetTimer()
        {
            TeardownCovers();
            State = RunState.Idle;
            _remaining = _totalSeconds;
            RefreshMenuText();
            this.Invalidate();
        }

        public void SetDurationAndStart(int seconds)
        {
            TeardownCovers();
            if (seconds <= 0) return;
            _totalSeconds = seconds;
            _remaining = seconds;
            _inputHistory = Timber.Format(seconds);
            _endAt = DateTime.Now.AddSeconds(seconds);
            State = RunState.Running;
            RefreshMenuText();
            SaveConfig();
            this.Invalidate();
        }

        public void OpenTimeDialog()
        {
            TeardownCovers();
            using (TimeInputDialog dlg = new TimeInputDialog(_inputHistory))
            {
                dlg.TopMost = true;
                DialogResult res = dlg.ShowDialog(this);
                if (res == DialogResult.OK)
                {
                    int sec;
                    if (Timber.TryParse(dlg.ResultText, out sec) && sec > 0)
                    {
                        _inputHistory = dlg.ResultText.Trim();
                        _totalSeconds = sec;
                        _remaining = sec;
                        State = RunState.Idle;
                        RefreshMenuText();
                        SaveConfig();
                        this.Invalidate();
                    }
                }
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (State == RunState.Running)
            {
                _remaining = (_endAt - DateTime.Now).TotalSeconds;
                if (_remaining <= 0.0)
                {
                    _remaining = 0.0;
                    State = RunState.Finished;
                    _finishedAt = DateTime.Now;
                    if (!_muted) PlayAlarm();
                    LaunchCovers();
                    RefreshMenuText();
                }
            }
            this.Invalidate();
            if (_controlBar != null && !_controlBar.IsDisposed) _controlBar.Sync();
        }

        private void PlayAlarm()
        {
            try { SystemSounds.Exclamation.Play(); } catch { }
        }

        // ---------------- full-screen covers ----------------

        // Open one cover on every monitor, each animating from the small
        // window's current rectangle to the full monitor area so that a timer
        // finishing in a projected (mirrored or extended) setup still blocks
        // every display, not only the laptop's primary screen.
        private void LaunchCovers()
        {
            if (_coversActive) return;
            _coversActive = true;

            this.Visible = false;
            this.Invalidate();

            Rectangle small = this.Bounds;
            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle target = screen.Bounds;
                Rectangle from;
                if (target.IntersectsWith(small))
                {
                    from = small;
                }
                else
                {
                    from = new Rectangle(target.X + (target.Width - 360) / 2,
                                         target.Y + (target.Height - 200) / 2, 360, 200);
                }
                try
                {
                    CoverForm cover = new CoverForm(from, target);
                    _covers.Add(cover);
                    cover.Show(this);
                }
                catch { }
            }
        }

        private void TeardownCovers()
        {
            if (!_coversActive) return;
            _coversActive = false;

            foreach (CoverForm cover in _covers)
            {
                try { cover.Kill(); } catch { }
            }
            _covers.Clear();

            if (!this.IsDisposed)
            {
                this.Visible = true;
                this.Invalidate();
            }
        }

        // ---------------- control bar ----------------

        public void ToggleControlBar()
        {
            ToggleControlBar(false);
        }

        public void ToggleControlBar(bool force)
        {
            if (_controlBar != null && !_controlBar.IsDisposed)
            {
                _controlBar.Close();
                _controlBar = null;
                RefreshMenuText();
                return;
            }

            if (!force && Screen.AllScreens.Length < 2)
            {
                DialogResult r = MessageBox.Show(this,
                    "当前只检测到一块屏幕。\r\n\r\n控制条会出现在这块屏幕上，复制投影时观众也会看到它。\r\n仍然要打开吗？",
                    "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            _controlBar = new ControlBarForm(this);
            _controlBar.FormClosed += delegate { _controlBar = null; RefreshMenuText(); };
            _controlBar.Show();
            _controlBar.PlaceOnPrimary();
            RefreshMenuText();
        }

        // ---------------- interaction ----------------

        private void OnFormMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragging = true;
                _dragStart = Cursor.Position;
                _dragOrigin = this.Location;
                this.Capture = true;
            }
        }

        private void OnFormMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point now = Cursor.Position;
            this.Location = new Point(
                _dragOrigin.X + (now.X - _dragStart.X),
                _dragOrigin.Y + (now.Y - _dragStart.Y));
        }

        private void OnFormMouseUp(object sender, MouseEventArgs e)
        {
            if (_dragging)
            {
                _dragging = false;
                this.Capture = false;
                SaveConfig();
            }
        }

        private void OnFormDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) OpenTimeDialog();
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Q) { this.Close(); return; }
            if (e.KeyCode == Keys.Space) { ToggleStartPause(); e.Handled = true; return; }
            if (e.KeyCode == Keys.R) { ResetTimer(); e.Handled = true; return; }
            if (e.KeyCode == Keys.S) { OpenTimeDialog(); e.Handled = true; return; }
            if (e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add)
            {
                SetPreset(new Size(Math.Min(1600, this.Width + 40), Math.Min(900, this.Height + 22)));
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract)
            {
                SetPreset(new Size(Math.Max(180, this.Width - 40), Math.Max(90, this.Height - 22)));
                e.Handled = true;
            }
        }

        // ---------------- painting ----------------

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;
            if (w < 1 || h < 1) return;
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, w, h), Theme.BgTop, Theme.BgBottom, 90f))
            {
                e.Graphics.FillRectangle(bg, 0, 0, w, h);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            int w = this.ClientSize.Width;
            int h = this.ClientSize.Height;
            if (w < 40 || h < 30) return;

            using (GraphicsPath edge = Theme.RoundedPath(new Rectangle(0, 0, w - 1, h - 1), Theme.Radius(w, h)))
            using (Pen pen = new Pen(Theme.Hairline, 1f))
            {
                g.DrawPath(pen, edge);
            }

            int barH = Math.Max(5, h / 24);
            int barInset = Math.Max(20, w / 24);
            int barY = h - barH - Math.Max(12, h / 14);

            int textTop = Math.Max(10, h / 13);
            int textH = barY - textTop - 6;
            if (textH < 22) { textTop = 2; textH = h - barH - 12; }
            Rectangle textRect = new Rectangle(barInset, textTop, w - barInset * 2, textH);

            bool finished = State == RunState.Finished;
            string text = finished ? "时间到" : Timber.Format(RemainingSeconds);

            int fitW = textRect.Width - 6;
            int fitH = textRect.Height - 4;
            if (finished) { fitW = (int)(fitW * 0.90); fitH = (int)(fitH * 0.82); }
            Font font = FitFont(g, text, fitW, fitH, finished);
            Color fg = this.Accent;
            if (finished)
            {
                int phase = (int)((DateTime.Now - _finishedAt).TotalMilliseconds / 500) % 2;
                fg = phase == 0 ? Color.White : Theme.Coral;
            }

            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                using (SolidBrush brush = new SolidBrush(fg))
                {
                    g.DrawString(text, font, brush, textRect, sf);
                }
            }
            font.Dispose();

            // progress gauge
            double ratio = (_totalSeconds <= 0) ? 0.0 : Math.Max(0.0, Math.Min(1.0, _remaining / _totalSeconds));
            if (finished) ratio = 0.0;

            Rectangle trackRect = new Rectangle(barInset, barY, w - barInset * 2, barH);
            using (GraphicsPath trackPath = Theme.Pill(trackRect))
            using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
            {
                g.FillPath(trackBrush, trackPath);
            }

            if (ratio > 0.001)
            {
                int fillW = (int)(trackRect.Width * ratio);
                if (fillW < barH) fillW = barH;
                Rectangle fillRect = new Rectangle(trackRect.X, trackRect.Y, fillW, barH);
                using (GraphicsPath glowPath = Theme.Pill(new Rectangle(fillRect.X - 1, fillRect.Y - 1, fillRect.Width + 2, fillRect.Height + 2)))
                using (SolidBrush glowBrush = new SolidBrush(Color.FromArgb(34, fg)))
                {
                    g.FillPath(glowBrush, glowPath);
                }
                using (GraphicsPath fillPath = Theme.Pill(fillRect))
                using (SolidBrush fillBrush = new SolidBrush(fg))
                {
                    g.FillPath(fillBrush, fillPath);
                }
            }

            if (State == RunState.Paused)
            {
                using (SolidBrush pb = new SolidBrush(Theme.Ice))
                {
                    int bw = Math.Max(3, w / 100);
                    int bh = Math.Max(8, h / 13);
                    int px = w - 14 - bw * 2 - 4;
                    g.FillRectangle(pb, px, 8, bw, bh);
                    g.FillRectangle(pb, px + bw + 3, 8, bw, bh);
                }
            }
        }

        private Font FitFont(Graphics g, string text, int maxW, int maxH, bool chinese)
        {
            string family = chinese ? "Microsoft YaHei UI" : Theme.DigitFamily;
            FontStyle style = chinese ? FontStyle.Regular : FontStyle.Bold;
            float target = Math.Max(12f, maxH * 0.98f);
            for (float size = target; size >= 12f; size -= 2f)
            {
                Font f = new Font(family, size, style, GraphicsUnit.Pixel);
                SizeF s = g.MeasureString(text, f);
                if (s.Width <= maxW && s.Height <= maxH)
                {
                    return f;
                }
                f.Dispose();
            }
            return new Font(family, 12f, style, GraphicsUnit.Pixel);
        }
    }

    // ---------------- control bar (extend mode) ----------------

    internal sealed class ControlBarForm : Form
    {
        private readonly OverlayForm _host;
        private readonly Timer _sync = new Timer();
        private readonly Label _time = new Label();
        private readonly Button _toggle;
        private readonly Button _reset;
        private readonly Button _set;
        private bool _dragging;
        private Point _dragStart;
        private Point _dragOrigin;

        public ControlBarForm(OverlayForm host)
        {
            _host = host;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.BackColor = Theme.Surface;
            this.StartPosition = FormStartPosition.Manual;
            this.ClientSize = new Size(500, 82);
            this.Text = "倒计时控制条";
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            ApplyRegion();

            _time.AutoSize = false;
            _time.BackColor = Color.Transparent;
            _time.ForeColor = Theme.TextDim;
            _time.Font = new Font(Theme.DigitFamily, 30f, FontStyle.Bold, GraphicsUnit.Pixel);
            _time.TextAlign = ContentAlignment.MiddleLeft;
            _time.SetBounds(18, 14, 150, 54);
            _time.Cursor = Cursors.SizeAll;
            _time.MouseDown += OnDragDown;
            _time.MouseMove += OnDragMove;
            _time.MouseUp += OnDragUp;
            this.Controls.Add(_time);

            _toggle = Theme.GhostButton("开始", new Rectangle(180, 25, 84, 34), 9.5f);
            _toggle.Click += delegate { _host.ToggleStartPause(); Sync(); };
            this.Controls.Add(_toggle);

            _reset = Theme.GhostButton("重置", new Rectangle(272, 25, 72, 34), 9.5f);
            _reset.Click += delegate { _host.ResetTimer(); Sync(); };
            this.Controls.Add(_reset);

            _set = Theme.GhostButton("设时间", new Rectangle(352, 25, 86, 34), 9.5f);
            _set.Click += delegate { _host.OpenTimeDialog(); Sync(); };
            this.Controls.Add(_set);

            Button close = Theme.GhostButton("×", new Rectangle(464, 12, 20, 20), 10f);
            close.FlatAppearance.MouseOverBackColor = Color.FromArgb(0xE8, 0x5C, 0x5C);
            close.Click += delegate { this.Close(); };
            this.Controls.Add(close);

            this.MouseDown += OnDragDown;
            this.MouseMove += OnDragMove;
            this.MouseUp += OnDragUp;

            _sync.Interval = 150;
            _sync.Tick += delegate { Sync(); };
            _sync.Start();
            Sync();
        }

        private void ApplyRegion()
        {
            using (GraphicsPath p = Theme.RoundedPath(new Rectangle(0, 0, this.Width, this.Height), 12))
            {
                this.Region = new Region(p);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, this.Width, this.Height), Theme.BgTop, Theme.BgBottom, 90f))
            {
                e.Graphics.FillRectangle(bg, 0, 0, this.Width, this.Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath edge = Theme.RoundedPath(new Rectangle(0, 0, this.Width - 1, this.Height - 1), 12))
            using (Pen pen = new Pen(Theme.Hairline, 1f))
            {
                g.DrawPath(pen, edge);
            }
            using (Pen p = new Pen(Color.FromArgb(24, 255, 255, 255), 1f))
            {
                g.DrawLine(p, 172, 20, 172, 62);
            }
        }

        public void PlaceOnPrimary()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(wa.Left + (wa.Width - this.Width) / 2, wa.Top + 28);
        }

        public void Sync()
        {
            if (this.IsDisposed) return;
            _time.Text = _host.RemainingText;
            _time.ForeColor = _host.Accent;
            _toggle.Text = _host.IsRunning ? "暂停" : "开始";
            this.Invalidate();
        }

        private void OnDragDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            _dragStart = Cursor.Position;
            _dragOrigin = this.Location;
        }

        private void OnDragMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point now = Cursor.Position;
            this.Location = new Point(_dragOrigin.X + (now.X - _dragStart.X), _dragOrigin.Y + (now.Y - _dragStart.Y));
        }

        private void OnDragUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _sync.Stop();
            base.OnFormClosed(e);
        }
    }

    // ---------------- time input dialog ----------------

    internal sealed class TimeInputDialog : Form
    {
        private readonly TextBox _box;
        private bool _dragging;
        private Point _dragStart;
        private Point _dragOrigin;

        public string ResultText { get { return _box.Text; } }

        public TimeInputDialog(string initial)
        {
            this.Text = "设置倒计时";
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.ClientSize = new Size(472, 320);
            this.BackColor = Theme.Surface;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            Label title = new Label();
            title.Text = "设置倒计时";
            title.ForeColor = Theme.TextMain;
            title.BackColor = Color.Transparent;
            title.Font = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold);
            title.SetBounds(24, 18, 300, 26);
            this.Controls.Add(title);

            Button close = Theme.GhostButton("×", new Rectangle(430, 14, 24, 24), 10f);
            close.FlatAppearance.MouseOverBackColor = Color.FromArgb(0xE8, 0x5C, 0x5C);
            close.Click += delegate { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(close);

            Label cap = new Label();
            cap.Text = "倒计时时长";
            cap.ForeColor = Color.FromArgb(0x9A, 0xA6, 0xB6);
            cap.BackColor = Color.Transparent;
            cap.Font = new Font("Microsoft YaHei UI", 8.8f);
            cap.SetBounds(24, 56, 200, 20);
            this.Controls.Add(cap);

            Panel box = new Panel();
            box.BackColor = Theme.InputBg;
            box.SetBounds(24, 80, 424, 58);
            box.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen p = new Pen(Theme.Border, 1f))
                {
                    pe.Graphics.DrawRectangle(p, 0, 0, box.Width - 1, box.Height - 1);
                }
            };
            this.Controls.Add(box);

            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Theme.InputBg;
            _box.ForeColor = Color.FromArgb(0xEC, 0xF2, 0xF8);
            _box.Font = new Font(Theme.DigitFamily, 24f, FontStyle.Bold, GraphicsUnit.Pixel);
            _box.Text = initial;
            _box.SetBounds(14, 12, 394, 36);
            _box.SelectAll();
            box.Controls.Add(_box);

            int[] mins = new int[] { 1, 3, 5, 8, 15, 20, 30 };
            int chipGap = 62;
            int chipStart = 24;
            for (int i = 0; i < mins.Length; i++)
            {
                int m = mins[i];
                Button chip = Theme.GhostButton(m + " 分", new Rectangle(chipStart + i * chipGap, 152, 56, 30), 8.8f);
                chip.Click += delegate { _box.Text = m + ":00"; _box.Focus(); _box.SelectAll(); };
                this.Controls.Add(chip);
            }

            Label hint = new Label();
            hint.Text = "可直接输入：15（分钟）· 15:30（分:秒）· 1:30:00（时:分:秒）";
            hint.ForeColor = Color.FromArgb(0x98, 0xA4, 0xB4);
            hint.BackColor = Color.Transparent;
            hint.Font = new Font("Microsoft YaHei UI", 8.6f);
            hint.SetBounds(24, 192, 430, 20);
            this.Controls.Add(hint);

            Button ok = Theme.AccentButton("设定", new Rectangle(338, 258, 100, 40), 10f);
            ok.Click += OnOk;
            this.Controls.Add(ok);

            Button cancel = Theme.GhostButton("取消", new Rectangle(226, 258, 100, 40), 10f);
            cancel.Click += delegate { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(cancel);

            this.AcceptButton = ok;
            this.CancelButton = cancel;
            this.ActiveControl = _box;

            this.MouseDown += OnDragDown;
            this.MouseMove += OnDragMove;
            this.MouseUp += OnDragUp;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(
                wa.Left + (wa.Width - this.Width) / 2,
                wa.Top + (wa.Height - this.Height) / 2 - 30);
            using (GraphicsPath p = Theme.RoundedPath(new Rectangle(0, 0, this.Width, this.Height), 14))
            {
                this.Region = new Region(p);
            }
            _box.Focus();
            _box.SelectAll();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, this.Width, this.Height), Theme.BgTop, Theme.BgBottom, 90f))
            {
                e.Graphics.FillRectangle(bg, 0, 0, this.Width, this.Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath edge = Theme.RoundedPath(new Rectangle(0, 0, this.Width - 1, this.Height - 1), 14))
            using (Pen pen = new Pen(Theme.Hairline, 1f))
            {
                g.DrawPath(pen, edge);
            }
        }

        private void OnOk(object sender, EventArgs e)
        {
            int sec;
            if (!Timber.TryParse(_box.Text, out sec) || sec <= 0)
            {
                MessageBox.Show(this, "时间格式不正确，请重新输入。", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _box.SelectAll();
                _box.Focus();
                return;
            }
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void OnDragDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.Y > 56) return;
            _dragging = true;
            _dragStart = Cursor.Position;
            _dragOrigin = this.Location;
        }

        private void OnDragMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Point now = Cursor.Position;
            this.Location = new Point(_dragOrigin.X + (now.X - _dragStart.X), _dragOrigin.Y + (now.Y - _dragStart.Y));
        }

        private void OnDragUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }
    }

    // ---------------- dark menu rendering ----------------

    internal sealed class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color MenuBorder { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color SeparatorDark { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
        public override Color SeparatorLight { get { return Color.FromArgb(0x2A, 0x30, 0x38); } }
    }

    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable())
        {
            this.RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Color.White : Theme.TextMain;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.Surface))
            {
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }
        }
    }

    // ---------------- full-screen finish cover ----------------

    internal sealed class CoverForm : Form
    {
        private readonly Rectangle _from;
        private readonly Rectangle _target;
        private Rectangle _rect;
        private double _t;
        private bool _stopped;
        private readonly Timer _anim = new Timer();

        public CoverForm(Rectangle from, Rectangle target)
        {
            this._from = from;
            this._target = target;
            this._rect = from;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.BackColor = Color.FromArgb(0x1A, 0x12, 0x14);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                         | ControlStyles.UserPaint | ControlStyles.ResizeRedraw
                         | ControlStyles.SupportsTransparentBackColor, true);

            _anim.Interval = 24;
            _anim.Tick += OnAnimTick;
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (_stopped) return;
            _t += 0.07;
            if (_t >= 1.0)
            {
                _t = 1.0;
                _anim.Stop();
            }
            // easeInOut: smooth, never a hard jump
            double eased = 0.5 - 0.5 * Math.Cos(Math.PI * _t);
            int w = (int)Math.Round(_from.Width + (_target.Width - _from.Width) * eased);
            int h = (int)Math.Round(_from.Height + (_target.Height - _from.Height) * eased);
            int x = (int)Math.Round(_from.X + (_target.X - _from.X) * eased);
            int y = (int)Math.Round(_from.Y + (_target.Y - _from.Y) * eased);
            this.Bounds = new Rectangle(x, y, Math.Max(8, w), Math.Max(8, h));
        }

        public void Start()
        {
            this.Bounds = _from;
            _t = 0.0;
            _anim.Start();
        }

        public void Kill()
        {
            _stopped = true;
            _anim.Stop();
            if (!this.IsDisposed) this.Dispose();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(this.BackColor))
            {
                e.Graphics.FillRectangle(b, this.ClientRectangle);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = this.ClientRectangle;
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;

            // pulsing dark red gradient, synced to the animation progress
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Point(cx - r.Width / 2, cy - r.Height / 2),
                new Point(cx + r.Width / 2, cy + r.Height / 2),
                Color.FromArgb(0x8C, 0x03, 0x03),
                Color.FromArgb(0x1A, 0x12, 0x14)))
            {
                e.Graphics.FillRectangle(bg, this.ClientRectangle);
            }

            // outer ring
            using (Pen pen = new Pen(Color.FromArgb(0xF8, 0xE8, 0xC0), Math.Max(2.0f, r.Width * 0.004f)))
            {
                e.Graphics.DrawEllipse(pen, new RectangleF(cx - r.Width * 0.30f, cy - r.Height * 0.24f,
                    r.Width * 0.60f, r.Height * 0.48f));
            }

            // big "time up" sign, synced to the animation progress
            using (Font big = new Font("Microsoft YaHei UI", Math.Max(72.0f, r.Height * 0.17f), FontStyle.Bold))
            using (SolidBrush white = new SolidBrush(Color.FromArgb(0xFF, 0xF8, 0xF2)))
            {
                string word = "时间到";
                SizeF s = e.Graphics.MeasureString(word, big);
                e.Graphics.DrawString(word, big, white, cx - s.Width / 2f, cy - s.Height * 1.05f);
            }

            // label
            using (Font sub = new Font("Microsoft YaHei UI", Math.Max(18.0f, r.Height * 0.036f), FontStyle.Regular))
            using (SolidBrush gold = new SolidBrush(Color.FromArgb(0xEC, 0xC6, 0x85)))
            {
                string label = "请讲者停止讲话 · 准备下一位";
                SizeF s = e.Graphics.MeasureString(label, sub);
                e.Graphics.DrawString(label, sub, gold, cx - s.Width / 2f, cy + r.Height * 0.24f);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _stopped = true;
            _anim.Stop();
            base.OnFormClosed(e);
        }
    }
}