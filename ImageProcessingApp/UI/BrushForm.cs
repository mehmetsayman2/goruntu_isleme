using ImageProcessingApp.Core;

namespace ImageProcessingApp.UI;

/// <summary>
/// Fareyi takip eden fırça aracı (Hafta 5 Ödev 6: Blur, Hafta 6 Ödev 5: Sharpen).
///  a) Boyut (Size), b) Şekil (Daire / Kare), c) Kenar geçişi (Edge %), d) Yoğunluk (Intensity → matris boyutu),
///  e) Algoritma seçimi. Sol tuş basılıyken fare hareket ettikçe fırçanın içi işlenir.
/// </summary>
public class BrushForm : ToolForm
{
    private readonly PixelView _view = new() { Cursor = Cursors.Cross };
    private readonly ComboBox _size = Combo(new[] { 10, 20, 30, 50, 66, 80, 100, 150, 200 }, 50);
    private readonly RadioButton _circle = new() { Text = "● Daire", AutoSize = true, Checked = true };
    private readonly RadioButton _square = new() { Text = "■ Kare", AutoSize = true };
    private readonly ComboBox _edge = Combo(new[] { 0, 25, 50, 75, 100 }, 100);
    private readonly ComboBox _intensity = Combo(new[] { 10, 25, 50, 75, 100 }, 50);
    private readonly ComboBox _algorithm = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly Label _matrix = new() { AutoSize = true, ForeColor = Color.DimGray };
    private RgbImage _work;
    private Point? _mouse;
    private bool _painting;

    public BrushForm(string title, RgbImage input, FilterKind[] algorithms) : base(title, input)
    {
        foreach (var k in algorithms) _algorithm.Items.Add(new Item(k));
        _algorithm.SelectedIndex = 0;

        var bar = Ui.Flow();
        bar.Controls.Add(Lbl("Boyut:")); bar.Controls.Add(_size);
        var shape = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(8, 0, 8, 0) };
        shape.Controls.Add(Lbl("Şekil:")); shape.Controls.Add(_circle); shape.Controls.Add(_square);
        bar.Controls.Add(shape);
        bar.Controls.Add(Lbl("Kenar %:")); bar.Controls.Add(_edge);
        bar.Controls.Add(Lbl("Yoğunluk:")); bar.Controls.Add(_intensity);
        bar.Controls.Add(Lbl("Algoritma:")); bar.Controls.Add(_algorithm);
        bar.Controls.Add(_matrix);
        bar.Controls.Add(Ui.Button("Sıfırla", (_, _) => OnSourceChanged(), 80));

        var t = Ui.Table("100%", "auto,100%");
        t.Put(bar, 0, 0);
        t.Put(_view, 0, 1);
        Body.Controls.Add(t);

        _view.PixelHover += (p, c) =>
        {
            ShowPixelInfo(p, c);
            _mouse = p;
            if (_painting) PaintAt(p);
            _view.Invalidate();
        };
        _view.PixelClick += (p, b) => { if (b == MouseButtons.Left) { _painting = true; PaintAt(p); } };
        _view.MouseUp += (_, _) => _painting = false;
        _view.MouseLeave += (_, _) => { _mouse = null; _view.Invalidate(); };
        _view.PaintOverlay += DrawBrush;
        _intensity.SelectedIndexChanged += (_, _) => UpdateMatrixLabel();
        UpdateMatrixLabel();
    }

    private sealed class Item
    {
        public FilterKind Kind { get; }
        public Item(FilterKind k) => Kind = k;
        public override string ToString() => Filters.Name(Kind);
    }

    private static ComboBox Combo(int[] values, int selected)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 60 };
        foreach (int v in values) c.Items.Add(v);
        c.SelectedItem = selected;
        return c;
    }

    private static Label Lbl(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(6, 8, 2, 0) };

    private int BrushSize => (int)_size.SelectedItem;
    private int Edge => (int)_edge.SelectedItem;

    /// <summary>Yoğunluk arttıkça matris büyür: %10 → 3x3, %50 → 9x9, %100 → 15x15.</summary>
    private int KernelSize => 3 + 2 * (int)Math.Round((int)_intensity.SelectedItem / 100.0 * 6);

    private void UpdateMatrixLabel() => _matrix.Text = $"(matris {KernelSize}x{KernelSize})";

    protected override void OnSourceChanged()
    {
        _work = Source.Clone();
        ShowResult(_view, _work);
    }

    /// <summary>
    /// Fırçanın içindeki her piksel için karışım oranı α hesaplanır:
    /// merkezden uzaklık d (daire için Öklid, kare için max(|dx|,|dy|)), yarıçap R.
    /// Kenar %e ise d &lt; R·(1 - e) bölgesinde α = 1, sonra kenara doğru doğrusal olarak 0'a iner.
    /// yeni = eski·(1 - α) + filtrelenmiş·α
    /// </summary>
    private void PaintAt(Point c)
    {
        int r = BrushSize / 2;
        var area = Rectangle.Intersect(new Rectangle(c.X - r, c.Y - r, 2 * r + 1, 2 * r + 1), new Rectangle(0, 0, _work.Width, _work.Height));
        if (area.Width <= 0 || area.Height <= 0) return;
        var kind = ((Item)_algorithm.SelectedItem).Kind;
        var filtered = Filters.Apply(kind, _work, KernelSize, area, amount: (int)_intensity.SelectedItem / 50.0);
        double inner = r * (1 - Edge / 100.0);
        for (int y = 0; y < area.Height; y++)
            for (int x = 0; x < area.Width; x++)
            {
                int ix = area.X + x, iy = area.Y + y;
                double dx = ix - c.X, dy = iy - c.Y;
                double d = _circle.Checked ? Math.Sqrt(dx * dx + dy * dy) : Math.Max(Math.Abs(dx), Math.Abs(dy));
                if (d > r) continue;
                double alpha = d <= inner ? 1 : (r - d) / Math.Max(1e-6, r - inner);
                _work.SetPixel(ix, iy,
                    (int)Math.Round(_work.R[iy, ix] * (1 - alpha) + filtered.R[y, x] * alpha),
                    (int)Math.Round(_work.G[iy, ix] * (1 - alpha) + filtered.G[y, x] * alpha),
                    (int)Math.Round(_work.B[iy, ix] * (1 - alpha) + filtered.B[y, x] * alpha));
            }
        ShowResult(_view, _work);
    }

    private void DrawBrush(Graphics g)
    {
        if (_mouse is not Point m) return;
        int r = BrushSize / 2;
        var p1 = _view.ImageToClient(new PointF(m.X - r, m.Y - r));
        var p2 = _view.ImageToClient(new PointF(m.X + r + 1, m.Y + r + 1));
        var rect = RectangleF.FromLTRB(p1.X, p1.Y, p2.X, p2.Y);
        using var pen = new Pen(Color.Red, 2);
        if (_circle.Checked) g.DrawEllipse(pen, rect); else g.DrawRectangle(pen, rect.X, rect.Y, rect.Width, rect.Height);
        if (Edge > 0)
        {
            float k = 1 - Edge / 100f;
            var inner = new RectangleF(rect.X + rect.Width * (1 - k) / 2, rect.Y + rect.Height * (1 - k) / 2, rect.Width * k, rect.Height * k);
            using var dash = new Pen(Color.Red, 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot };
            if (_circle.Checked) g.DrawEllipse(dash, inner); else g.DrawRectangle(dash, inner.X, inner.Y, inner.Width, inner.Height);
        }
    }
}
