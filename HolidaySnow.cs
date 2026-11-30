using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

internal sealed class HolidaySnow : Form
{
    const int Layered = 0x80000, Transparent = 0x20, NoActivate = 0x08000000, ToolWindow = 0x80;
    const int DisplayChange = 0x7e, SessionChange = 0x2b1, PowerBroadcast = 0x218;
    static readonly Guid DisplayState = new Guid("2b84c20e-ad23-4ddf-93db-05ffbd7efca5");
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr RegisterPowerSettingNotification(IntPtr hwnd, ref Guid setting, int flags);
    [DllImport("user32.dll")] static extern bool UnregisterPowerSettingNotification(IntPtr registration);
    [DllImport("wtsapi32.dll", SetLastError = true)] static extern bool WTSRegisterSessionNotification(IntPtr hwnd, int flags);
    [DllImport("wtsapi32.dll")] static extern bool WTSUnRegisterSessionNotification(IntPtr hwnd);

    struct Flake
    {
        public double X, Y, Phase, Fall;
        public int Size, Shade;
        public Rectangle Bounds { get { return new Rectangle((int)X, (int)Y, Size, Size); } }
    }

    readonly Flake[] flakes = new Flake[96];
    readonly SolidBrush[] shades = {
        new SolidBrush(Color.FromArgb(162,180,202)), new SolidBrush(Color.FromArgb(205,220,234)),
        new SolidBrush(Color.FromArgb(244,249,255))
    };
    readonly Random random = new Random(3217);
    readonly Timer timer = new Timer { Interval = 34 };
    readonly NotifyIcon tray;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly StreamWriter frames;
    double last;
    int count = 48;
    double speed = 1;
    bool paused, locked, displayOff, suspended, ready, sessionRegistered;
    IntPtr powerRegistration;

    [STAThread]
    static void Main(string[] args)
    {
        using (var singleton = new Mutex(false, @"Local\HolidaySnow.Step1"))
        {
            bool acquired;
            try { acquired = singleton.WaitOne(0); } catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) return;
            try
            {
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                using (var snow = new HolidaySnow(args)) Application.Run(snow);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Holiday Snow"); }
            finally { singleton.ReleaseMutex(); }
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ExStyle |= Layered | Transparent | NoActivate | ToolWindow; return cp; }
    }

    HolidaySnow(string[] args)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        BackColor = TransparencyKey = Color.Magenta;
        Bounds = Screen.PrimaryScreen.Bounds;
        for (int i = 0; i < flakes.Length; ++i)
        {
            flakes[i] = new Flake { X = random.Next(Width), Y = random.Next(Height),
                Size = random.Next(2, 6), Shade = random.Next(shades.Length),
                Phase = random.NextDouble() * 6.28, Fall = 24 + random.NextDouble() * 35 };
        }
        if (args.Length == 2 && args[0] == "--frames")
        {
            frames = new StreamWriter(new FileStream(args[1], FileMode.CreateNew, FileAccess.Write, FileShare.Read));
            frames.WriteLine("frame_interval_ms");
        }
        AddChoices("Speed", new[] { "Slow", "Normal", "Brisk" }, delegate(int n) { speed = new[] { 0.55, 1, 1.65 }[n]; });
        AddChoices("Density", new[] { "Light", "Normal", "Dense" }, delegate(int n) { count = new[] { 24, 48, 96 }[n]; Invalidate(); });
        var pause = new ToolStripMenuItem("Pause") { CheckOnClick = true };
        pause.Click += delegate { paused = pause.Checked; pause.Text = paused ? "Resume" : "Pause"; SyncTimer(); };
        menu.Items.Add(pause);
        menu.Items.Add("Quit", null, delegate { Close(); });
        tray = new NotifyIcon { Icon = SystemIcons.Application, Text = "Holiday Snow", ContextMenuStrip = menu };
        timer.Tick += Advance;
    }

    void AddChoices(string title, string[] labels, Action<int> select)
    {
        var group = new ToolStripMenuItem(title);
        for (int i = 0; i < labels.Length; ++i)
        {
            int index = i;
            var choice = new ToolStripMenuItem(labels[i]) { Checked = i == 1 };
            choice.Click += delegate {
                foreach (ToolStripMenuItem item in group.DropDownItems) item.Checked = item == choice;
                select(index);
            };
            group.DropDownItems.Add(choice);
        }
        menu.Items.Add(group);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Guid setting = DisplayState;
        powerRegistration = RegisterPowerSettingNotification(Handle, ref setting, 0);
        sessionRegistered = WTSRegisterSessionNotification(Handle, 0);
        if (!sessionRegistered || powerRegistration == IntPtr.Zero)
            throw new InvalidOperationException("Windows could not register display and session notifications.");
        tray.Visible = ready = true;
        SyncTimer();
    }

    void SyncTimer()
    {
        bool run = ready && !(paused || locked || displayOff || suspended);
        if (run == timer.Enabled) return;
        last = clock.Elapsed.TotalSeconds;
        timer.Enabled = run;
    }

    void Advance(object sender, EventArgs e)
    {
        double now = clock.Elapsed.TotalSeconds;
        double elapsed = now - last;
        last = now;
        if (frames != null) frames.WriteLine((elapsed * 1000).ToString("F3", System.Globalization.CultureInfo.InvariantCulture));
        double step = Math.Min(elapsed, 0.10) * speed;
        for (int i = 0; i < count; ++i)
        {
            Flake f = flakes[i];
            Rectangle old = f.Bounds;
            f.Phase += step;
            f.X += (5 + 9 * Math.Sin(f.Phase)) * step;
            f.Y += f.Fall * step;
            if (f.X >= Width) f.X = -f.Size;
            if (f.X < -f.Size) f.X = Width - 1;
            if (f.Y >= Height) { f.Y = -f.Size; f.X = random.Next(Width); }
            flakes[i] = f;
            if (old == f.Bounds) continue;
            Invalidate(old);
            Invalidate(f.Bounds);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        for (int i = 0; i < count; ++i)
            e.Graphics.FillEllipse(shades[flakes[i].Shade], flakes[i].Bounds);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == SessionChange)
        {
            if (m.WParam.ToInt32() == 7) locked = true;
            if (m.WParam.ToInt32() == 8) locked = false;
            SyncTimer();
        }
        if (m.Msg == PowerBroadcast)
        {
            int kind = m.WParam.ToInt32();
            if (kind == 4) suspended = true;
            if (kind == 7 || kind == 18) suspended = false;
            if (kind == 0x8013 && m.LParam != IntPtr.Zero &&
                (Guid)Marshal.PtrToStructure(m.LParam, typeof(Guid)) == DisplayState &&
                Marshal.ReadInt32(m.LParam, 16) >= 4)
                displayOff = Marshal.ReadInt32(m.LParam, 20) == 0;
            SyncTimer();
        }
        base.WndProc(ref m);
        if (m.Msg == DisplayChange && ready) Bounds = Screen.PrimaryScreen.Bounds;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            ready = false;
            timer.Dispose();
            tray.Dispose();
            menu.Dispose();
            if (powerRegistration != IntPtr.Zero) UnregisterPowerSettingNotification(powerRegistration);
            if (sessionRegistered && IsHandleCreated) WTSUnRegisterSessionNotification(Handle);
            if (frames != null) frames.Dispose();
            foreach (var shade in shades) shade.Dispose();
        }
        base.Dispose(disposing);
    }
}
