using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace QingpingWidget;

/// Light chart: one geometry in OnRender instead of an element per point.
public class HistoryChart : FrameworkElement
{
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(nameof(Stroke), typeof(Brush),
        typeof(HistoryChart), new FrameworkPropertyMetadata(Brushes.SkyBlue, FrameworkPropertyMetadataOptions.AffectsRender));
    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    public event Action<(DateTime Time, double Value)?>? Hover;

    IReadOnlyList<(DateTime Time, double Value)> _pts = [];
    double _minSpan; double? _threshold; TimeSpan _gap;
    double? _hoverX;

    public void Show(IReadOnlyList<(DateTime, double)> pts, double minSpan, double? threshold, TimeSpan gap)
    {
        (_pts, _minSpan, _threshold, _gap) = (pts, minSpan, threshold, gap);
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e) { _hoverX = e.GetPosition(this).X; InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { _hoverX = null; Hover?.Invoke(null); InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));   // catch the mouse everywhere
        if (_pts.Count < 2 || w < 10) return;

        double min = _pts.Min(p => p.Value), max = _pts.Max(p => p.Value);
        var pad = Math.Max(0, (_minSpan - (max - min)) / 2);                 // do not blow up sensor noise
        double lo = min - pad, hi = max + pad;
        DateTime t0 = _pts[0].Time;
        var span = (_pts[^1].Time - t0).TotalSeconds;
        double X(DateTime t) => (t - t0).TotalSeconds / span * (w - 6) + 3;
        double Y(double v) => h - 4 - (v - lo) / (hi - lo) * (h - 8);

        if (_threshold is { } th && th > lo && th < hi)
            dc.DrawLine(new Pen(Theme.LevelBrush[Level.Warn], 1) { DashStyle = DashStyles.Dash }, new Point(0, Y(th)), new Point(w, Y(th)));

        StreamGeometry line = new(), area = new();
        using (var lc = line.Open())
        using (var ac = area.Open())
        {
            var i = 0;
            while (i < _pts.Count)
            {
                var part = new List<Point>();
                do
                {
                    // average per 1 px column: no point in drawing 1440 samples on 240 px
                    double x = X(_pts[i].Time), sum = 0; var n = 0; var prev = _pts[i].Time;
                    while (i < _pts.Count && X(_pts[i].Time) < x + 1 && _pts[i].Time - prev <= _gap) { sum += _pts[i].Value; prev = _pts[i].Time; n++; i++; }
                    part.Add(new Point(x, Y(sum / n)));
                } while (i < _pts.Count && _pts[i].Time - _pts[i - 1].Time <= _gap);

                if (part.Count == 1) { dc.DrawEllipse(Stroke, null, part[0], 1.5, 1.5); continue; }
                lc.BeginFigure(part[0], false, false);
                lc.PolyLineTo(part.Skip(1).ToList(), true, true);
                ac.BeginFigure(new Point(part[0].X, h), true, true);
                ac.PolyLineTo([.. part, new Point(part[^1].X, h)], false, false);
            }
        }
        dc.PushOpacity(0.14); dc.DrawGeometry(Stroke, null, area); dc.Pop();
        dc.DrawGeometry(null, new Pen(Stroke, 2) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, line);

        if (_hoverX is not { } hx) return;
        var near = _pts.MinBy(p => Math.Abs(X(p.Time) - hx));
        var at = new Point(X(near.Time), Y(near.Value));
        dc.PushOpacity(0.4); dc.DrawLine(new Pen(Stroke, 1), new Point(at.X, 0), new Point(at.X, h)); dc.Pop();
        dc.DrawEllipse(Stroke, null, at, 4, 4);
        Dispatcher.BeginInvoke(() => { if (_hoverX != null) Hover?.Invoke(near); });
    }
}
