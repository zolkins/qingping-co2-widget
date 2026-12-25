using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;

namespace QingpingWidget;

public partial class MainWindow : Window
{
    static readonly (Func<Strings, string> Name, string Unit, string Format, double MinSpan, Func<Sample, double?> Get)[] Metrics =
    [
        (_ => "CO₂", " ppm", "0", 100, s => s.Co2),
        (t => t.Temperature, " °C", "0.0", 2, s => s.Temp),
        (t => t.Humidity, " %", "0.0", 5, s => s.Humidity),
    ];

    readonly ViewModel _vm = new();
    readonly SensorListener _sensor = new();
    readonly Settings _settings;
    readonly SensorState _state;
    readonly Tray? _tray;
    readonly bool _interactive;
    CloudClient? _cloud;
    string? _cloudError, _chartRange;
    bool _cloudBusy, _hiddenByUser, _hiddenByFullscreen;
    DateTime _nextCloud, _historyUntil, _expandedAt;
    int _metric;
    nint _hwnd;

    /// interactive: false is a test snapshot: no tray, no Bluetooth, nothing written to disk.
    public MainWindow(Settings settings, SensorState state, CloudClient? cloud, bool interactive = true)
    {
        (_settings, _state, _cloud, _interactive) = (settings, state, cloud, interactive);
        InitializeComponent();
        DataContext = _vm;
        SourceInitialized += (_, _) => { _hwnd = new WindowInteropHelper(this).Handle; Native.HideFromAltTab(_hwnd); ApplySettings(); };
        MouseLeftButtonDown += OnMouseDown;
        MouseEnter += (_, _) => Fade(true);
        MouseLeave += (_, _) => Fade(false);
        Chart.Hover += p => _vm.ChartRange = p is { } v
            ? $"{Clock(v.Time)}  {v.Value.ToString(Metrics[_metric].Format)}{Metrics[_metric].Unit}" : _chartRange ?? "";

        if (interactive)
        {
            _tray = new Tray(settings, () => { ApplySettings(); _settings.Save(); }, Toggle, SetupCloud,
                () => (int)(_state.ReportInterval?.TotalSeconds ?? 0), SetInterval, Exit);
            MouseRightButtonUp += (_, _) => { Native.SetForegroundWindow(_hwnd); _tray.OpenMenu(); };
            MouseWheel += OnWheel;
            KeyDown += (_, e) => { if (e.Key == Key.Escape && _settings.View == "full") Collapse(); };
            Loaded += (_, _) => PlaceWindow();
            SizeChanged += KeepCorner;
            _sensor.Received += r => Dispatcher.BeginInvoke(() => { if (_state.Add(r)) _settings.Save(); Render(); });
            SystemEvents.PowerModeChanged += (_, e) => { if (e.Mode == PowerModes.Resume) Dispatcher.BeginInvoke(() => { _sensor.Dispose(); _nextCloud = default; }); };
            SystemEvents.UserPreferenceChanged += (_, e) => { if (e.Category == UserPreferenceCategory.General) Dispatcher.BeginInvoke(ApplyTheme); };
            Native.OnForegroundChanged(() => { FollowFullscreen(); Dispatcher.BeginInvoke(OnForegroundChanged, DispatcherPriority.Background); });
        }
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += (_, _) => OnTick();
        timer.Start();
        OnTick();
        RenderChart();
    }

    void OnTick()
    {
        if (_interactive)
        {
            _sensor.EnsureRunning();
            FollowFullscreen();
            KeepOnTop();
            foreach (var (title, text) in _state.Alerts()) _tray!.Notify(title, text);
        }
        if (DateTime.Now >= _nextCloud) { _nextCloud = DateTime.Now.AddMinutes(2); PollCloud(); }
        if (_state.Flush()) RenderChart();
        Render();
    }

    async void PollCloud()
    {
        if (_cloud is not { } cloud || _cloudBusy) return;
        _cloudBusy = true;
        try
        {
            var r = await cloud.Read(_settings.Mac);
            _state.Add(r);
            _cloudError = null;
            if (r.Time > _historyUntil)             // the sensor has uploaded new measurements
            {
                _state.Merge(await cloud.History(r.Mac, _historyUntil == default ? DateTime.Now.AddDays(-Store.Days) : _historyUntil.AddHours(-2)));
                _historyUntil = r.Time;
            }
            RenderChart();
        }
        catch (Exception ex) { _cloudError = ex is InvalidOperationException ? ex.Message : Strings.Current.NoCloud; }
        finally { _cloudBusy = false; }
        Render();
    }

    async void SetInterval(int seconds)
    {
        var t = Strings.Current;
        if (_cloud is null) { _tray!.Notify(t.KeysFirst, t.KeysFirstText); return; }
        try
        {
            await _cloud.SetInterval((await _cloud.Read(_settings.Mac)).Mac, seconds);
            _tray!.Notify(t.IntervalChanged, t.IntervalChangedText, false);
            _nextCloud = default;
        }
        catch (Exception ex) { _tray!.Notify(t.IntervalFailed, ex.Message); }
    }

    void SetupCloud()
    {
        if (new CloudDialog(_settings).ShowDialog() != true) return;
        _cloud = _settings.CreateCloud();
        PollCloud();
    }

    // ---------- content ----------
    void Render()
    {
        var t = _vm.T;
        var known = _state.Last != default;
        _vm.Co2 = _state.Co2?.ToString() ?? "—";
        _vm.Temp = _state.Temp is { } c ? $"{c:0.0} °C" : "—";
        _vm.Rh = _state.Humidity is { } h ? $"{h:0} %" : "—";
        _vm.Battery = _state.Battery is { } b ? $"{b} %" : "—";
        _vm.ValueOpacity = _state.Fresh || !known ? 1 : 0.55;
        _vm.Co2Opacity = _state.Co2Fresh || !known ? 1 : 0.55;
        _vm.Co2Part = _state.Co2 is { } ppm ? Math.Clamp((ppm - 400) / 1600.0, 0, 1) : 0;
        _vm.Dot = Theme.LevelBrush[_state.Level];
        _vm.Status = _state.Level switch
        {
            Level.Good => _state.TooHumid ? t.FreshHumid : _state.TooHot ? t.FreshHot : t.Fresh,
            Level.Warn => t.Ventilate,
            Level.Bad => t.Stuffy,
            _ when _state.Fresh => t.WaitingCo2,
            _ when _cloudError is null && _state.Offline => t.Offline,
            _ when _cloudError != null => _cloudError,
            _ when _cloud is null && _sensor.Error != null => t.BluetoothOff,
            _ => known ? t.OldData : t.Searching,
        };
        _vm.Problem = _state.Level == Level.None ? _vm.Status : "";
        _vm.Trend = _state.Trend is { } d && Math.Abs(d) >= 30 ? t.Trend(d) : "";
        _vm.TrendArrow = _vm.Trend == "" ? "" : _vm.Trend[..1];
        _vm.Age = known ? t.Age(DateTime.Now - _state.Last) : "";
        _vm.Details = string.Join("\n", new[] { _vm.Status, _vm.Trend, known ? t.Updated(_vm.Age) : "", _vm.Today }.Where(x => x != ""));
        _tray?.Update(_state.Level, _state.Co2 is null ? t.TrayWaiting : $"CO₂ {_vm.Co2} ppm · {_vm.Temp} · {_vm.Rh}\n{_vm.Status}");
    }

    /// The date is added only when it is not today.
    static string Clock(DateTime t) => t.ToString(t.Date == DateTime.Today ? "HH:mm" : "dd.MM HH:mm");

    void RenderChart()
    {
        var t = _vm.T;
        var m = Metrics[_metric];
        var from = DateTime.Now.AddHours(-_settings.ChartHours);
        var pts = _state.History.Where(s => s.Time >= from && m.Get(s) != null).Select(s => (s.Time, m.Get(s)!.Value)).ToList();
        var any = pts.Count > 1;
        Chart.Show(any ? pts : [], m.MinSpan, _metric == 0 ? _settings.Warn : null, _state.Gap);
        _vm.ChartTitle = $"{m.Name(t)}, {t.Range(_settings.ChartHours)}";
        _chartRange = any ? $"{pts.Min(p => p.Value).ToString(m.Format)}–{pts.Max(p => p.Value).ToString(m.Format)}{m.Unit}" : "";
        if (!Chart.IsMouseOver) _vm.ChartRange = _chartRange;
        _vm.ChartStart = any ? t.Since(Clock(pts[0].Time)) : "";
        _vm.Today = Summary(t.Today, DateTime.Today);
        _vm.Yesterday = Summary(t.Yesterday, DateTime.Today.AddDays(-1));
        _vm.ChartEmpty = any ? "" : t.NoChartYet;
    }

    string Summary(string name, DateTime day) => _vm.T.Summary(name, DayStats.For(_state.History, day, _settings.Warn, DateTime.Now), _settings.Warn);

    // ---------- window ----------
    void ApplySettings()
    {
        void Show(UIElement e, params string[] views) => e.Visibility = views.Contains(_settings.View) ? Visibility.Visible : Visibility.Collapsed;
        _vm.T = Strings.Current;
        Show(Full, "full", "mid");
        Show(ChartPart, "full");
        Show(CollapseButton, "full");
        Show(Ring, "ring");
        Show(Mini, "row");
        Root.LayoutTransform = new ScaleTransform(_settings.Scale, _settings.Scale);
        Topmost = _settings.Topmost && _interactive;
        Native.SetClickThrough(_hwnd, _settings.Locked);
        ApplyTheme();
        Fade(IsMouseOver);
        if (_interactive) FollowFullscreen();
        Render();
        RenderChart();
    }

    /// On an almost transparent background captions get brighter and a shadow separates text from the wallpaper.
    void ApplyTheme()
    {
        var palette = Theme.Current(_settings);
        var glass = _settings.Opacity < 0.5;
        Theme.Apply(Application.Current.Resources, palette, glass);
        Body.Effect = glass ? new DropShadowEffect { ShadowDepth = 0, BlurRadius = 6, Opacity = 0.9, Color = palette.Light ? Colors.White : Colors.Black } : null;
    }

    /// Fully visible under the cursor, otherwise with the chosen transparency.
    void Fade(bool solid)
    {
        To(Card, solid ? 1 : _settings.Opacity);
        To(Root, solid ? 1 : _settings.WindowOpacity);
        void To(UIElement e, double value)
        {
            value = Math.Max(value, 0.01);          // clicks fall through fully transparent pixels
            var animate = SystemParameters.ClientAreaAnimation && _interactive;
            e.BeginAnimation(OpacityProperty, animate ? new DoubleAnimation(value, TimeSpan.FromMilliseconds(150)) : null);
            if (!animate) e.Opacity = value;
        }
    }

    void OnWheel(object s, MouseWheelEventArgs e)
    {
        double Step(double v, double min) => Math.Round(Math.Clamp(v + Math.Sign(e.Delta) * 0.05, min, 1), 2);
        if (Keyboard.Modifiers == ModifierKeys.Control) _settings.Opacity = Step(_settings.Opacity, 0);
        else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) _settings.WindowOpacity = Step(_settings.WindowOpacity, 0.05);
        else return;
        Fade(false);
        ApplyTheme();
        _settings.Save();
    }

    void OnMouseDown(object s, MouseButtonEventArgs e)
    {
        FrameworkElement? target = null;
        for (var o = e.OriginalSource as DependencyObject; o is Visual && target is null; o = VisualTreeHelper.GetParent(o))
            if (o is FrameworkElement { Tag: string } f) target = f;
        if (e.ClickCount == 2 && target?.Tag is not "range")
        {
            // a habitual double click on the small view must not expand it and collapse it again
            if (_settings.View == "full" && DateTime.Now - _expandedAt > TimeSpan.FromMilliseconds(600)) Collapse();
            return;
        }
        double l = Left, t = Top;
        DragMove();                                 // returns when the button is released
        if (Left != l || Top != t) { _settings.Docked = Native.Snap(_hwnd, 16, false); SavePosition(); return; }
        if (_settings.View != "full") { Expand(); return; }
        if (target?.Tag is not string tag) return;
        if (tag == "collapse") { Collapse(); return; }
        if (tag == "range") { _settings.ChartHours = _settings.ChartHours switch { 24 => 168, 168 => 1, 1 => 6, _ => 24 }; _settings.Save(); }
        else _metric = int.Parse(tag);
        RenderChart();
    }

    public void Expand() { _expandedAt = DateTime.Now; SetView("full"); }
    public void Collapse() => SetView(_settings.SmallView);
    void SetView(string view) { _settings.SetView(view); ApplySettings(); _settings.Save(); }

    /// Expanded from the taskbar it behaves like the Windows flyouts near the clock: a click elsewhere collapses it.
    void OnForegroundChanged()
    {
        if (_settings.Docked && _settings.View == "full" && !Native.OwnsForeground()) Collapse();
        KeepOnTop();
    }

    void PlaceWindow()
    {
        var wa = SystemParameters.WorkArea;
        Left = _settings.Left ?? wa.Right - ActualWidth - 8;
        Top = _settings.Top ?? wa.Bottom - ActualHeight - 8;
        Native.Snap(_hwnd, 16, _settings.Docked);   // also brings it back if its monitor is gone
    }

    /// When the size changes the window stays in its corner instead of leaving the screen.
    void KeepCorner(object s, SizeChangedEventArgs e)
    {
        if (e.PreviousSize.Width == 0 || !IsLoaded) return;
        var wa = SystemParameters.WorkArea;
        if (Left + e.PreviousSize.Width / 2 > wa.Left + wa.Width / 2) Left += e.PreviousSize.Width - e.NewSize.Width;
        if (Top + e.PreviousSize.Height / 2 > wa.Top + wa.Height / 2) Top += e.PreviousSize.Height - e.NewSize.Height;
        Dispatcher.BeginInvoke(() => { Native.Snap(_hwnd, 16, _settings.Docked); SavePosition(); });
    }
    void KeepOnTop() { if (_settings.Topmost && IsVisible) Native.Raise(_hwnd); }
    void SavePosition() { (_settings.Left, _settings.Top) = (Left, Top); _settings.Save(); }

    void FollowFullscreen()
    {
        var full = _settings.Topmost && _settings.HideInFullscreen && _hwnd != 0 && Native.FullscreenOver(_hwnd);
        if (full == _hiddenByFullscreen) return;
        _hiddenByFullscreen = full;
        ApplyVisibility();
    }
    public void Reveal() { _hiddenByUser = false; ApplyVisibility(); }
    void Toggle() { _hiddenByUser = !_hiddenByUser; ApplyVisibility(); }
    void ApplyVisibility() { if (_hiddenByUser || _hiddenByFullscreen) Hide(); else Show(); }

    void Exit()
    {
        _sensor.Dispose();
        _tray!.Dispose();
        Application.Current.Shutdown();
    }
}
