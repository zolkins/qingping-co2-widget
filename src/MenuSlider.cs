using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingpingWidget;

/// Flat slider for the menu: the standard TrackBar has no dark theme.
sealed class MenuSlider : Control
{
    int _value = int.MinValue;
    public int Minimum { get; init; }
    public int Maximum { get; init; } = 100;
    public int Value
    {
        get => _value;
        set { value = Math.Clamp(value, Minimum, Maximum); if (value == _value) return; _value = value; Invalidate(); }
    }
    public event Action? Changed;

    public MenuSlider() => SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);

    float Knob => Height * .5f;
    void Set(int v) { var old = _value; Value = v; if (_value != old) Changed?.Invoke(); }
    void FromMouse(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Set((int)Math.Round((e.X - Knob) / (Width - 2 * Knob) * (Maximum - Minimum)) + Minimum); }
    protected override void OnMouseDown(MouseEventArgs e) => FromMouse(e);
    protected override void OnMouseMove(MouseEventArgs e) => FromMouse(e);
    protected override void OnMouseWheel(MouseEventArgs e) => Set(Value + Math.Sign(e.Delta) * Math.Max(1, (Maximum - Minimum) / 20));

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float mid = Height / 2f, x0 = Knob, x1 = Width - Knob, x = x0 + (x1 - x0) * (Math.Max(Value, Minimum) - Minimum) / (Maximum - Minimum), d = Knob;
        using var rest = new Pen(Color.FromArgb(90, ForeColor), d / 4) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var done = new Pen(ForeColor, d / 4) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var knob = new SolidBrush(ForeColor);
        g.DrawLine(rest, x0, mid, x1, mid);
        if (x > x0) g.DrawLine(done, x0, mid, x, mid);
        g.FillEllipse(knob, x - d / 2, mid - d / 2, d, d);
    }
}
