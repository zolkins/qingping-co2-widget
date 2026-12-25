using System.Windows;
using System.Windows.Media;

namespace QingpingWidget;

/// 270° ring: how far CO2 is along the 400–2000 ppm scale.
public class RingGauge : FrameworkElement
{
    static DependencyProperty Register(string name, Type type, object def) => DependencyProperty.Register(name, type, typeof(RingGauge),
        new FrameworkPropertyMetadata(def, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), typeof(double), 0.0);
    public static readonly DependencyProperty FillProperty = Register(nameof(Fill), typeof(Brush), Brushes.Gray);
    public static readonly DependencyProperty TrackProperty = Register(nameof(Track), typeof(Brush), Brushes.DimGray);
    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public Brush Track { get => (Brush)GetValue(TrackProperty); set => SetValue(TrackProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        const double thick = 9;
        double r = Math.Min(ActualWidth, ActualHeight) / 2 - thick / 2;
        if (r <= 0) return;
        Arc(1, Track);
        if (Value > 0) Arc(Math.Clamp(Value, 0.02, 1), Fill);

        void Arc(double part, Brush brush)
        {
            Point At(double deg) => new(ActualWidth / 2 + r * Math.Cos(deg * Math.PI / 180), ActualHeight / 2 + r * Math.Sin(deg * Math.PI / 180));
            var g = new StreamGeometry();
            using (var c = g.Open())
            {
                c.BeginFigure(At(135), false, false);
                c.ArcTo(At(135 + 270 * part), new Size(r, r), 0, part > 2 / 3.0, SweepDirection.Clockwise, true, false);
            }
            dc.DrawGeometry(null, new Pen(brush, thick) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, g);
        }
    }
}
