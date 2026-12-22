using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks;

namespace ImageProcessingApp.UI;

/// <summary>
/// Seçilen bölgenin içine ve dışına farklı filtre uygulayan pencere (Hafta 5 Ödev 3 ve 5, Hafta 6 Ödev 4 ve 6).
/// Bölge: çoklu nokta (poligon: sol tık köşe, sağ tık kapat) veya dikdörtgen (sürükleyerek).
/// Bölge kapanınca ya da seçenek değişince sonuç otomatik hesaplanır.
/// </summary>
public class RegionFilterForm : ToolForm
{
    private readonly PixelView _view = new() { Cursor = Cursors.Cross };
    private readonly StudioRadioButton _polyMode = new() { Text = "Çoklu nokta (poligon)", AutoSize = true, Checked = true };
    private readonly StudioRadioButton _rectMode = new() { Text = "Dikdörtgen", AutoSize = true };
    private readonly List<StudioRadioButton> _inside = new(), _outside = new();
    private readonly NumericUpDown _size = new() { Minimum = 3, Maximum = 31, Increment = 2, Value = 9, Width = 60 };
    private readonly StudioCheckBox _showOriginal = new() { Text = "Orijinali göster", AutoSize = true };
    private readonly Label _state = new() { AutoSize = true, MaximumSize = new Size(300, 0) };
    private readonly List<PointF> _points = new();
    private bool _closed;
    private Point? _rectStart, _mouse;
    private bool[,] _mask;

    public RegionFilterForm(string title, RgbImage input, FilterKind[] insideOptions, FilterKind insideDefault,
                            FilterKind[] outsideOptions, FilterKind outsideDefault, int defaultSize = 9)
        : base(title, input)
    {
        _size.Value = defaultSize;
        var side = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        side.Controls.Add(Header("Bölge seçimi"));
        side.Controls.Add(_polyMode);
        side.Controls.Add(_rectMode);
        side.Controls.Add(_state);
        side.Controls.Add(Ui.Button("Yeni bölge", (_, _) => ResetRegion(), 140));
        side.Controls.Add(Header("İç bölge"));
        foreach (var k in insideOptions) side.Controls.Add(Radio(_inside, k, k == insideDefault));
        side.Controls.Add(Header("Dış bölge"));
        foreach (var k in outsideOptions) side.Controls.Add(Radio(_outside, k, k == outsideDefault));
        var sizeRow = new FlowLayoutPanel { AutoSize = true };
        sizeRow.Controls.Add(new Label { Text = "Matris boyutu:", AutoSize = true, Margin = new Padding(0, 6, 4, 0) });
        sizeRow.Controls.Add(_size);
        side.Controls.Add(sizeRow);
        side.Controls.Add(Ui.Button("İç / dış değiştir", (_, _) => Swap(), 140));
        side.Controls.Add(_showOriginal);

        var t = Ui.Table("75%,25%", "100%");
        t.Put(_view, 0, 0);
        t.Put(side, 1, 0);
        Body.Controls.Add(t);

        _view.PixelHover += (p, c) => { ShowPixelInfo(p, c); _mouse = p; if (!_closed) _view.Invalidate(); };
        _view.PixelClick += OnClick;
        _view.MouseUp += OnMouseUp;
        _view.PaintOverlay += DrawRegion;
        _polyMode.CheckedChanged += (_, _) => ResetRegion();
        _size.ValueChanged += (_, _) => Apply();
        _showOriginal.CheckedChanged += (_, _) => Apply();
    }

    private static Label Header(string text) => new() { Text = text, AutoSize = true, Font = Theme.Sans(9.5f, FontStyle.Bold), Margin = new Padding(0, 10, 0, 2) };

    private StudioRadioButton Radio(List<StudioRadioButton> group, FilterKind k, bool check)
    {
        var rb = new StudioRadioButton { Text = Filters.Name(k), Tag = k, AutoSize = true, Checked = check, Margin = new Padding(8, 0, 0, 0) };
        // Aynı FlowLayoutPanel içinde iki grup olduğu için gruplamayı el ile yapıyoruz
        rb.CheckedChanged += (_, _) =>
        {
            if (!rb.Checked) return;
            foreach (var other in group) if (other != rb) other.Checked = false;
            Apply();
        };
        rb.AutoCheck = false;
        rb.Click += (_, _) => rb.Checked = true;
        group.Add(rb);
        return rb;
    }

    private static FilterKind Selected(List<StudioRadioButton> g) => (FilterKind)(g.FirstOrDefault(r => r.Checked)?.Tag ?? FilterKind.None);

    private void Swap()
    {
        var i = Selected(_inside); var o = Selected(_outside);
        var ri = _inside.FirstOrDefault(r => (FilterKind)r.Tag == o);
        var ro = _outside.FirstOrDefault(r => (FilterKind)r.Tag == i);
        if (ri == null || ro == null) { StudioMessage.Show(this, "Bu seçimler yer değiştirilemiyor."); return; }
        ri.Checked = true;
        ro.Checked = true;
    }

    protected override void OnSourceChanged() => ResetRegion();

    private void ResetRegion()
    {
        _points.Clear();
        _closed = false;
        _mask = null;
        _rectStart = null;
        ShowResult(_view, Source);
        UpdateState();
    }

    private void UpdateState()
    {
        _state.Text = _closed ? $"Bölge hazır. Seçenekler değişince sonuç otomatik yenilenir."
            : _polyMode.Checked ? $"Sol tık: köşe ekle ({_points.Count}), sağ tık: bölgeyi kapat."
            : "Fare basılıyken sürükleyerek dikdörtgen çizin.";
    }

    private void OnClick(Point p, MouseButtons b)
    {
        if (_closed) { if (b == MouseButtons.Left) ResetRegion(); else return; }
        if (_polyMode.Checked)
        {
            if (b == MouseButtons.Left) _points.Add(new PointF(p.X + 0.5f, p.Y + 0.5f));
            else if (b == MouseButtons.Right && _points.Count >= 3) CloseRegion();
        }
        else if (b == MouseButtons.Left) _rectStart = p;
        UpdateState();
        _view.Invalidate();
    }

    private void OnMouseUp(object sender, MouseEventArgs e)
    {
        if (_closed || !_rectMode.Checked || _rectStart is not Point a) return;
        if (!_view.ClientToImage(e.Location, out var b)) b = _mouse ?? a;
        if (Math.Abs(b.X - a.X) < 3 || Math.Abs(b.Y - a.Y) < 3) return;
        _points.Clear();
        float x0 = Math.Min(a.X, b.X), x1 = Math.Max(a.X, b.X) + 1, y0 = Math.Min(a.Y, b.Y), y1 = Math.Max(a.Y, b.Y) + 1;
        _points.AddRange(new[] { new PointF(x0, y0), new PointF(x1, y0), new PointF(x1, y1), new PointF(x0, y1) });
        CloseRegion();
    }

    private void CloseRegion()
    {
        _closed = true;
        _mask = Week2Algorithms.PolygonMask(_points, Source.Width, Source.Height);
        UpdateState();
        Apply();
    }

    private void Apply()
    {
        if (!_closed || _mask == null) return;
        if (_showOriginal.Checked) { ShowResult(_view, Source); return; }
        Cursor = Cursors.WaitCursor;
        int n = (int)_size.Value;
        var inside = Filters.Apply(Selected(_inside), Source, n);
        var outside = Filters.Apply(Selected(_outside), Source, n);
        var dst = new RgbImage(Source.Width, Source.Height);
        for (int y = 0; y < Source.Height; y++)
            for (int x = 0; x < Source.Width; x++)
            {
                var s = _mask[y, x] ? inside : outside;
                dst.R[y, x] = s.R[y, x]; dst.G[y, x] = s.G[y, x]; dst.B[y, x] = s.B[y, x];
            }
        ShowResult(_view, dst);
        Cursor = Cursors.Default;
        Info.Text = $"İç: {Filters.Name(Selected(_inside))}, Dış: {Filters.Name(Selected(_outside))}, matris {n}x{n}";
    }

    private void DrawRegion(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.Red, 2);
        if (_rectMode.Checked && !_closed && _rectStart is Point a && _mouse is Point m && MouseButtons == MouseButtons.Left)
        {
            var p1 = _view.ImageToClient(new PointF(Math.Min(a.X, m.X), Math.Min(a.Y, m.Y)));
            var p2 = _view.ImageToClient(new PointF(Math.Max(a.X, m.X), Math.Max(a.Y, m.Y)));
            g.DrawRectangle(pen, p1.X, p1.Y, p2.X - p1.X, p2.Y - p1.Y);
            return;
        }
        if (_points.Count == 0) return;
        var pts = _points.Select(_view.ImageToClient).ToList();
        if (!_closed && _mouse is Point mm) pts.Add(_view.ImageToClient(new PointF(mm.X + 0.5f, mm.Y + 0.5f)));
        if (pts.Count > 1)
        {
            if (_closed) g.DrawPolygon(pen, pts.ToArray());
            else g.DrawLines(pen, pts.ToArray());
        }
        foreach (var p in _points.Select(_view.ImageToClient)) g.FillEllipse(Brushes.Red, p.X - 3, p.Y - 3, 6, 6);
    }
}
