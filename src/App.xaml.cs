using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace QingpingWidget;

public partial class App : Application
{
    Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args is ["--shot", var path, ..]) { Shot(path, e.Args); return; }
        _mutex = new Mutex(true, "QingpingWidget.Single", out var first);
        var show = new EventWaitHandle(false, EventResetMode.AutoReset, "QingpingWidget.Show");
        if (!first) { show.Set(); Shutdown(); return; }     // already running: ask it to show up
        var settings = Settings.Load();
        // the installer passes the language picked there; it never overrides a later choice
        if (settings.Language is null && e.Args is ["--lang", var lang]) { settings.SetLanguage(lang); settings.Save(); }
        Strings.Use(settings.Language);
        WarNotice.Show(settings.Language);
        var state = new SensorState(settings, Store.LoadRecent(), Store.Append);
        state.RestoreLast();
        var window = new MainWindow(settings, state, settings.CreateCloud());
        window.Show();
        ThreadPool.RegisterWaitForSingleObject(show, (_, _) => Dispatcher.BeginInvoke(window.Reveal), null, Timeout.Infinite, false);
    }

    /// --shot file.png [menu] [glass] [faint] [view=…] [theme=…] [lang=…] [co2=…] [cloud=URL]: snapshot with sample data.
    void Shot(string path, string[] args)
    {
        string? Arg(string name) => args.FirstOrDefault(a => a.StartsWith(name + "="))?[(name.Length + 1)..];
        var url = Arg("cloud");
        Strings.Use(Arg("lang"));
        System.Globalization.CultureInfo.CurrentCulture = new(Arg("lang") ?? "en");
        var s = new Settings
        {
            Theme = Arg("theme") ?? "dark", View = Arg("view") ?? "full",
            Opacity = args.Contains("glass") ? 0 : 1, WindowOpacity = args.Contains("faint") ? 0.4 : 1,
        };
        if (args.Contains("menu"))
        {
            using var tray = new Tray(s, () => { }, () => { }, () => { }, () => 3600, _ => { }, () => { });
            tray.Snapshot(path);
            Shutdown();
            return;
        }
        var co2 = int.Parse(Arg("co2") ?? "742");
        var state = new SensorState(s, url is null ? SampleDay(co2) : [], null);
        state.RestoreLast();
        if (url is null) state.Add(new CloudReading("demo", DateTime.Now, 23.4, 48, co2, 86, TimeSpan.FromMinutes(5), false));
        var w = new MainWindow(s, state, url is null ? null : new CloudClient("k", "s", url), interactive: false) { Left = -5000, Top = 0 };
        w.Show();
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            var bmp = new RenderTargetBitmap((int)(w.ActualWidth * 2), (int)(w.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
            bmp.Render(w);
            var enc = new PngBitmapEncoder { Frames = { BitmapFrame.Create(bmp) } };
            using (var f = File.Create(path)) enc.Save(f);
            Shutdown();
        };
        t.Start();
    }

    /// A believable day: CO2 climbs while people are in the room and drops when it is aired.
    static List<Sample> SampleDay(double last)
    {
        (int Until, double Target, double Speed)[] phases = [(300, 1250, .006), (330, 450, .09), (560, 520, .01), (800, 1500, .005), (840, 480, .07), (1100, 1150, .006), (1130, 500, .08), (1441, last + 40, .009)];
        var list = new List<Sample>();
        var co2 = 700.0;
        for (var i = 1; i <= 1440; i++)
        {
            var (_, target, speed) = phases.First(p => i < p.Until);
            co2 += (target - co2) * speed;
            list.Add(new(DateTime.Now.AddMinutes(i - 1440), co2 + 9 * Math.Sin(i * .7), 23 + 1.2 * Math.Sin(i / 230.0), 50 + 5 * Math.Cos(i / 200.0)));
        }
        var miss = last - co2;                      // bend the last hours so that the chart ends at the shown value
        return [.. list.Select((s, i) => s with { Co2 = s.Co2 + miss * Math.Pow(Math.Max(0, (i - 1130) / 310.0), 2) })];
    }
}
