using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace QingpingWidget;

/// Menu in the widget colours: the standard WinForms menu is always light.
sealed class MenuRenderer(Palette p) : ToolStripProfessionalRenderer(new Colors(p))
{
    readonly Color _text = Hex(p.Text), _hover = Hex(p.Hover), _sub = Hex(p.Sub);

    public static void Apply(ToolStripDropDown menu, Palette p)
    {
        menu.Renderer = new MenuRenderer(p);
        foreach (var sub in menu.Items.OfType<ToolStripMenuItem>().Where(i => i.HasDropDownItems)) Apply(sub.DropDown, p);
        foreach (var host in menu.Items.OfType<ToolStripControlHost>()) (host.BackColor, host.ForeColor) = (Hex(p.Bg), Hex(p.Accent));
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Enabled || !e.Item.Selected && !e.Item.Pressed) return;
        using var b = new SolidBrush(_hover);
        e.Graphics.FillRectangle(b, 2, 0, e.Item.Width - 3, e.Item.Height);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        // a disabled item is a group caption here; the base class would draw it in system grey
        TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, e.Item.Enabled ? _text : _sub, e.TextFormat);
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = _text; base.OnRenderArrow(e); }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var r = e.ImageRectangle;
        using var pen = new Pen(_text, Math.Max(1.5f, r.Width / 9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.DrawLines(pen, [new PointF(r.X + r.Width * .2f, r.Y + r.Height * .52f), new PointF(r.X + r.Width * .42f, r.Y + r.Height * .74f), new PointF(r.X + r.Width * .82f, r.Y + r.Height * .28f)]);
        e.Graphics.SmoothingMode = SmoothingMode.Default;
    }

    static Color Hex(string s) => ColorTranslator.FromHtml(s);

    sealed class Colors(Palette p) : ProfessionalColorTable
    {
        readonly Color _bg = Hex(p.Bg), _edge = Hex(p.Line);
        public override Color ToolStripDropDownBackground => _bg;
        public override Color ImageMarginGradientBegin => _bg;
        public override Color ImageMarginGradientMiddle => _bg;
        public override Color ImageMarginGradientEnd => _bg;
        public override Color MenuBorder => _edge;
        public override Color SeparatorDark => _edge;
        public override Color SeparatorLight => _bg;
    }
}
