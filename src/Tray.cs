using System.Diagnostics;
using System.Drawing.Drawing2D;
using Microsoft.Win32;
using Drawing = System.Drawing;
using System.Windows.Forms;
using System.Windows.Threading;

namespace QingpingWidget;

/// Tray icon and the menu, which also opens on a right click on the widget.
public sealed class Tray : IDisposable
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "QingpingWidget";
    readonly NotifyIcon _icon = new();
    ContextMenuStrip _menu = new();
    readonly Settings _s;
    readonly Action _changed;
    Level? _level;

    public Tray(Settings s, Action changed, Action toggle, Action cloud, Func<int> getInterval, Action<int> setInterval, Action exit)
    {
        (_s, _changed) = (s, changed);
        _icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) toggle(); };
        Build();

        void Build()                                // again after every language change
        {
            var old = _menu;
            _menu = new();
            var t = Strings.Current;

            var view = Submenu(t.View);
            Radio(view, () => s.View, s.SetView, (t.ViewFull, "full"), (t.ViewMid, "mid"), (t.ViewRing, "ring"), (t.ViewRow, "row"));
            Header(view, t.Size);
            Radio(view, () => s.Scale, v => s.Scale = v, (t.SizeNormal, 1), (t.SizeLarge, 1.25), (t.SizeHuge, 1.5));

            Radio(Submenu(t.Theme), () => s.Theme, v => s.Theme = v, [.. Theme.All.Select(p => p.Id).Prepend("auto").Select(id => (t.ThemeName(id), id))]);

            var glass = Submenu(t.Transparency);
            Slider(glass, t.Background, 0, 100, () => Percent(s.Opacity), v => s.Opacity = 1 - v / 100.0);
            Slider(glass, t.WholeWidget, 0, 95, () => Percent(s.WindowOpacity), v => s.WindowOpacity = 1 - v / 100.0);

            var alerts = Submenu(t.Alerts);
            LimitSlider(alerts, t.Humidity, "%", 50, 90, () => s.MaxHumidity, v => s.MaxHumidity = v);
            LimitSlider(alerts, t.Heat, "°C", 22, 40, () => s.MaxTemp, v => s.MaxTemp = v);
            Check(alerts, t.HighCo2, () => s.Alerts, v => s.Alerts = v);
            Header(alerts, t.Co2Colours);
            Radio(alerts, () => s.Warn, v => (s.Warn, s.Bad) = v == 800 ? (800, 1000) : (1000, 1400), (t.LimitsNormal, 1000), (t.LimitsStrict, 800));

            var sensor = Submenu(t.Sensor);
            Header(sensor, t.SendData);
            Radio(sensor, getInterval, setInterval, [.. new[] { 5, 10, 20, 30 }.Select(m => (t.EveryMinutes(m), m * 60)), (t.EveryHour, 3600)]);
            sensor.Add(new ToolStripSeparator());
            Item(sensor, t.Keys, cloud);
            Item(sensor, t.Csv, () => Process.Start("explorer.exe", Store.Dir));

            var window = Submenu(t.Behaviour);
            Check(window, t.OnTop, () => s.Topmost, v => s.Topmost = v);
            Check(window, t.HideFullscreen, () => s.HideInFullscreen, v => s.HideInFullscreen = v);
            Check(window, t.IgnoreMouse, () => s.Locked, v => s.Locked = v);
            Check(window, t.Autostart, GetAutostart, SetAutostart);

            // never translated, so it can be found after picking a wrong language
            Radio(Submenu("Language"), () => s.Language ?? "en", id =>
            {
                if (id == s.Language) return;
                s.SetLanguage(id);
                WarNotice.Show(id);
                Dispatcher.CurrentDispatcher.BeginInvoke(Build);
            }, Strings.Languages);

            _menu.Items.Add(new ToolStripSeparator());
            Item(_menu.Items, t.ShowHide, toggle);
            Item(_menu.Items, t.Exit, exit);

            _menu.Opening += (_, _) => MenuRenderer.Apply(_menu, Theme.Current(_s));
            _icon.ContextMenuStrip = _menu;
            old.Dispose();
        }
        static int Percent(double opacity) => (int)Math.Round((1 - opacity) * 100);
    }

    public void OpenMenu() => _menu.Show(Cursor.Position);

    /// Picture of the menu with all submenus, for checks.
    public void Snapshot(string path)
    {
        _menu.Show(-4000, 0);
        var subs = _menu.Items.OfType<ToolStripMenuItem>().Where(i => i.HasDropDownItems).ToList();
        foreach (var i in subs) i.ShowDropDown();
        var all = new ToolStripDropDown[] { _menu }.Concat(subs.Select(i => i.DropDown)).ToList();
        using var bmp = new Drawing.Bitmap(all.Sum(m => m.Width + 8), all.Max(m => m.Height));
        var x = 0;
        foreach (var m in all) { m.DrawToBitmap(bmp, new(x, 0, m.Width, m.Height)); x += m.Width + 8; }
        bmp.Save(path);
    }
    public void Notify(string title, string text, bool warn = true) => _icon.ShowBalloonTip(8000, title, text, warn ? ToolTipIcon.Warning : ToolTipIcon.Info);

    public void Update(Level level, string text)
    {
        if (_icon.Text != text) _icon.Text = text;
        if (level == _level) return;
        _level = level;
        var c = Theme.LevelBrush[level].Color;
        using var bmp = new Drawing.Bitmap(32, 32);
        using (var g = Drawing.Graphics.FromImage(bmp))
        using (var b = new Drawing.SolidBrush(Drawing.Color.FromArgb(c.R, c.G, c.B)))
        { g.SmoothingMode = SmoothingMode.AntiAlias; g.FillEllipse(b, 3, 3, 26, 26); }
        var h = bmp.GetHicon();
        var old = _icon.Icon;
        using (var tmp = Drawing.Icon.FromHandle(h)) _icon.Icon = (Drawing.Icon)tmp.Clone();
        old?.Dispose();
        Native.DestroyIcon(h);
        _icon.Visible = true;
    }

    static ToolStripMenuItem Item(ToolStripItemCollection to, string text, Action click)
    {
        var i = new ToolStripMenuItem(text);
        i.Click += (_, _) => click();
        to.Add(i);
        return i;
    }
    ToolStripItemCollection Submenu(string text) => Item(_menu.Items, text, () => { }).DropDownItems;
    static ToolStripMenuItem Header(ToolStripItemCollection to, string text)
    {
        var i = Item(to, text, () => { });
        i.Enabled = false;
        return i;
    }
    // read on every opening: the state may have been changed with the mouse on the widget itself
    void Check(ToolStripItemCollection to, string text, Func<bool> get, Action<bool> set)
    {
        var i = Item(to, text, () => { set(!get()); _changed(); });
        _menu.Opening += (_, _) => i.Checked = get();
    }
    void Radio<T>(ToolStripItemCollection to, Func<T> get, Action<T> set, params (string Text, T Value)[] options)
    {
        foreach (var (text, value) in options) Check(to, text, () => EqualityComparer<T>.Default.Equals(get(), value), _ => set(value));
    }
    void Slider(ToolStripItemCollection to, Func<int, string> caption, int min, int max, Func<int> get, Action<int> set)
    {
        var head = Header(to, caption(min));
        var bar = new MenuSlider { Minimum = min, Maximum = max, Size = new(210, 26) };
        bar.Changed += () => { set(bar.Value); head.Text = caption(bar.Value); _changed(); };
        _menu.Opening += (_, _) => { bar.Value = get(); head.Text = caption(bar.Value); };
        to.Add(new ToolStripControlHost(bar) { AutoSize = false, Size = bar.Size });
    }

    /// One step past the maximum means "never warn", stored as 0.
    void LimitSlider(ToolStripItemCollection to, string what, string unit, int min, int max, Func<int> get, Action<int> set) =>
        Slider(to, v => v > max ? Strings.Current.AlertOff(what) : Strings.Current.AlertFrom(what, v, unit), min, max + 1,
            () => get() is var v and not 0 ? v : max + 1, v => set(v > max ? 0 : v));

    static bool GetAutostart() { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue(RunName) != null; }
    static void SetAutostart(bool on)
    {
        using var k = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) k.SetValue(RunName, $"\"{Environment.ProcessPath}\""); else k.DeleteValue(RunName, false);
    }
    public void Dispose() { _icon.Visible = false; _icon.Dispose(); _menu.Dispose(); }
}
