using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using QingpingWidget;

/// Plain checks without a framework. "dotnet run" checks the logic, "dotnet run -- ui" the window on the real taskbar.
static class Tests
{
    static int _failed;
    static void Check(string name, bool ok) { Console.WriteLine((ok ? "ok   " : "FAIL ") + name); if (!ok) _failed++; }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("ui")) TaskbarRoundTrip();
        else { Alarms(); Summary(); State(); Packets(); Languages(); RussiaCheck(); }
        return _failed;
    }

    static void Alarms()
    {
        var t = new DateTime(2026, 12, 26, 12, 0, 0);
        var a = new Alarm(TimeSpan.FromHours(3));
        Check("alarm: not at once", !a.Check(true, t));
        Check("alarm: after 2 minutes", a.Check(true, t.AddMinutes(2)));
        Check("alarm: no repeat within 3 h", !a.Check(true, t.AddMinutes(60)));
        Check("alarm: repeats after 3 h", a.Check(true, t.AddMinutes(183)));
        a.Check(false, t.AddHours(7));
        Check("alarm: delay starts over", !a.Check(true, t.AddHours(7.1)));
    }

    static void Summary()
    {
        var day = new DateTime(2026, 12, 26);
        Sample At(double minute, double co2) => new(day.AddMinutes(minute), co2, 24, 60);
        var d = DayStats.For([At(-20, 3000), At(0, 600), At(20, 1200), At(40, 600)], day, 1000, day.AddMinutes(60))!;
        Check("summary: weighted by time", Math.Abs(d.Average - 800) < .01 && d.Max == 1200 && d.Above.TotalMinutes == 20);
        Check("summary: gap counts 30 min", DayStats.For([At(0, 1200)], day, 1000, day.AddHours(12))!.Above.TotalMinutes == 30);
        Check("summary: empty day", DayStats.For([], day, 1000, day.AddHours(12)) is null);
    }

    static void State()
    {
        var s = new Settings { Mac = "582D34000001" };
        var state = new SensorState(s, [], null);
        state.Add(new CloudReading("582D34000001", DateTime.Now, 31, 76, 600, 100, TimeSpan.FromHours(1), false));
        Check("state: humid and hot", state.TooHumid && state.TooHot);
        (s.MaxHumidity, s.MaxTemp) = (0, 0);
        Check("state: 0 turns alerts off", !state.TooHumid && !state.TooHot);
        var now = DateTime.Now;
        state.Merge([new(now.AddMinutes(-40), 500, 24, 60), new(now, 1, 1, 1), new(now.AddDays(-9), 1, 1, 1)]);
        Check("state: merge drops duplicates and old samples", state.History.Count == 2 && state.History[0].Co2 == 500);
    }

    static void Packets()
    {
        byte[] head = [0x08, 0x5D, 0x01, 0x00, 0x00, 0x34, 0x2D, 0x58];
        var r = Parser.Parse([.. head, 0x01, 4, 0xFD, 0x00, 0x62, 0x02, 0x02, 1, 0x64, 0x13, 2, 0x24, 0x02]);
        Check("packet: all values", r is { Mac: "58:2D:34:00:00:01", Temp: 25.3, Humidity: 61, Battery: 100, Co2: 548 });
        Check("packet: warming up has no CO2", Parser.Parse([.. head, 0x13, 2, 0, 0]) is null);
        Check("packet: cut short", Parser.Parse([.. head, 0x01, 4, 0xFD]) is null);
        Check("packet: another model", Parser.Parse([0x08, 0x01, 1, 2, 3, 4, 5, 6, 0x13, 2, 0x24, 0x02]) is null);
    }

    static void Languages()
    {
        var texts = typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.PropertyType == typeof(string)).ToList();
        var day = new DayStats(700, 900, TimeSpan.FromMinutes(75));
        foreach (var (name, id) in Strings.Languages)
        {
            var t = new Strings(id);
            var formatted = new[] { t.Age(TimeSpan.Zero), t.Age(TimeSpan.FromMinutes(5)), t.Age(TimeSpan.FromHours(5)), t.Updated("x"), t.Since("x"), t.Range(24), t.EveryMinutes(5), t.Summary(t.Today, day, 1000), t.Summary(t.Today, null, 1000) };
            Check($"language {id}: {texts.Count} texts", formatted.Concat(texts.Select(p => (string)p.GetValue(t)!)).All(x => x.Trim() != "" && !x.Contains('{')));
        }
        Check("language: unknown falls back to English", new Strings("xx").Exit == "Exit" && new Strings(null).Exit == "Exit");
        Check("language: English by default", new Settings().Language is null && Strings.Current.Exit == "Exit");
    }

    static void RussiaCheck()
    {
        const string moscow = "Russian Standard Time";
        Check("notice: PC set up for Russia", WarNotice.Applies("ru", "RU", moscow, ["ru-RU", "en-US"]));
        Check("notice: any other language", Strings.Languages.Where(l => l.Id != "ru").All(l => !WarNotice.Applies(l.Id, "RU", moscow, ["ru-RU"])));
        Check("notice: language not chosen", !WarNotice.Applies(null, "RU", moscow, ["ru-RU"]));
        Check("notice: Ukrainian with Russian interface", !WarNotice.Applies("ru", "UA", "FLE Standard Time", ["ru-RU"]));
        Check("notice: Ukrainian keyboard in Russia", !WarNotice.Applies("ru", "RU", moscow, ["ru-RU", "uk-UA"]));
        Check("notice: Russian speaker elsewhere", !WarNotice.Applies("ru", "KZ", "Qyzylorda Standard Time", ["ru-RU"]));
        Check("notice: region RU, time zone elsewhere", !WarNotice.Applies("ru", "RU", "SE Asia Standard Time", ["ru-RU"]));
    }

    static void TaskbarRoundTrip()
    {
        _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var s = new Settings { View = "row", Docked = true, Left = 600, Top = 1100, HideInFullscreen = false, Mac = "x" };
        var state = new SensorState(s, [], null);
        state.Add(new CloudReading("x", DateTime.Now, 25, 60, 548, 100, TimeSpan.FromMinutes(5), false));
        var w = new MainWindow(s, state, null);
        w.Show();
        GetWindowRect(FindWindow("Shell_TrayWnd", null), out var bar);
        Wait(700);
        var start = Bounds();
        Check($"ui: row on the taskbar {start}", start.B <= bar.B && (start.T + start.B) / 2 >= bar.T);
        w.Expand(); Wait(250);
        var full = Bounds();
        Check($"ui: expands above the taskbar {full}", s.View == "full" && full.B <= bar.T && full.B > bar.T - 40);
        for (var i = 0; i < 4; i++) { w.Collapse(); Wait(200); w.Expand(); Wait(150); }
        w.Collapse(); Wait(400);
        var end = Bounds();
        Check($"ui: returns without drifting {end}", s.View == "row" && end.T == start.T && Math.Abs(end.L - start.L) <= 2);
        s.SetLanguage("uk");
        w.Expand(); Wait(200);
        Check("ui: language changes without a restart", Texts(w).Contains("Вологість") && !Texts(w).Contains("Humidity"));
        w.Close();

        static IEnumerable<string> Texts(DependencyObject o) => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(o)).Select(i => VisualTreeHelper.GetChild(o, i))
            .SelectMany(c => c is TextBlock b ? [b.Text] : Texts(c));
        Box Bounds() { GetWindowRect(new WindowInteropHelper(w).Handle, out var r); return r; }
        static void Wait(int ms)
        {
            var frame = new DispatcherFrame();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (_, _) => { t.Stop(); frame.Continue = false; };
            t.Start();
            Dispatcher.PushFrame(frame);
        }
    }

    [StructLayout(LayoutKind.Sequential)] record struct Box(int L, int T, int R, int B);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, out Box r);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindow(string cls, string? title);
}
