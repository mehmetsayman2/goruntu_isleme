using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using A = ImageProcessingApp.Weeks.Week7Algorithms;

namespace ImageProcessingApp.Weeks.Week7;

/// <summary>
/// Hafta 7 - Ödev 5: Siyah zemine çizilen çizginin açısını Sobel ve Compass (pusula) ile bulma.
/// Çizim türleri: fare ile düz çizgi (sürükle), serbest (dağınık) çizim, açı yazarak çizgi,
/// rastgele noktalardan oluşan dağınık çizgi. Gerçek açı ve iki yöntemin hatası gösterilir.
/// Açı: x ekseninden saat yönünün tersine, 0°-180°.
/// </summary>
public class LineAngleForm : ToolForm
{
    private const int CanvasSize = 400;
    private readonly PixelView _canvas = new() { Cursor = Cursors.Cross, BackColor = Color.DimGray };
    private readonly PixelView _edges = new();
    private readonly RadioButton _straight = new() { Text = "Düz çizgi (sürükle)", AutoSize = true, Checked = true, Margin = new Padding(6, 7, 0, 0) };
    private readonly RadioButton _free = new() { Text = "Serbest / dağınık çizim", AutoSize = true, Margin = new Padding(6, 7, 0, 0) };
    private readonly NumericUpDown _thickness = new() { Minimum = 1, Maximum = 15, Value = 3, Width = 45 };
    private readonly NumericUpDown _smooth = new() { Minimum = 1, Maximum = 21, Value = 9, Increment = 2, Width = 45 };
    private readonly ComboBox _compassType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };
    private TextBox _angleIn, _true, _sobel, _compass, _sobelErr, _compassErr;

    private Bitmap _drawing = new(CanvasSize, CanvasSize);
    private Point _start, _last;
    private bool _dragging;
    private Point? _previewEnd;
    private double? _trueAngle;
    private readonly List<Point> _freePoints = new();
    private readonly Random _rnd = new();

    public LineAngleForm() : base("Hafta 7 - Ödev 5: Çizgi Açısı (Sobel / Compass)", new RgbImage(CanvasSize, CanvasSize))
    {
        foreach (var (name, _) in A.CompassTypes) _compassType.Items.Add(name);
        _compassType.SelectedIndex = 0;
        _compassType.SelectedIndexChanged += (_, _) => Measure();
        _smooth.ValueChanged += (_, _) => Measure();

        var row1 = Ui.Flow();
        row1.Controls.Add(_straight);
        row1.Controls.Add(_free);
        row1.Controls.Add(new Label { Text = "Kalınlık:", AutoSize = true, Margin = new Padding(12, 8, 2, 0) });
        row1.Controls.Add(_thickness);
        _angleIn = Ui.LabeledBox(row1, "Açı (°):", 50);
        _angleIn.Text = "30";
        row1.Controls.Add(Ui.Button("Açıyla düz çiz", (_, _) => DrawByAngle(false), 110));
        row1.Controls.Add(Ui.Button("Açıyla dağınık çiz", (_, _) => DrawByAngle(true), 130));
        row1.Controls.Add(Ui.Button("Temizle", (_, _) => ClearCanvas(), 80));

        var row2 = Ui.Flow();
        row2.Controls.Add(new Label { Text = "Pusula matrisi:", AutoSize = true, Margin = new Padding(6, 8, 2, 0) });
        row2.Controls.Add(_compassType);
        row2.Controls.Add(new Label { Text = "Ön bulanıklaştırma (dağınık çizgi için):", AutoSize = true, Margin = new Padding(12, 8, 2, 0) });
        row2.Controls.Add(_smooth);
        _true = Ui.LabeledBox(row2, "Gerçek açı:", 60, true);
        _sobel = Ui.LabeledBox(row2, "Sobel:", 60, true);
        _sobelErr = Ui.LabeledBox(row2, "hata:", 55, true);
        _compass = Ui.LabeledBox(row2, "Compass:", 60, true);
        _compassErr = Ui.LabeledBox(row2, "hata:", 55, true);

        var t = Ui.Table("50%,50%", "auto,auto,auto,100%");
        t.Put(row1, 0, 0, 2);
        t.Put(row2, 0, 1, 2);
        t.Put(Ui.Caption("Siyah zemin: fare ile çizin"), 0, 2);
        t.Put(Ui.Caption("Sobel kenarları (ön bulanıklaştırma sonrası, renk = yön)"), 1, 2);
        t.Put(_canvas, 0, 3);
        t.Put(_edges, 1, 3);
        Body.Controls.Add(t);

        _canvas.MouseDown += OnDown;
        _canvas.MouseMove += OnMove;
        _canvas.MouseUp += OnUp;
        _canvas.PaintOverlay += g =>
        {
            if (_previewEnd == null) return;
            using var pen = new Pen(Color.Yellow, 1) { DashStyle = DashStyle.Dash };
            g.DrawLine(pen, _canvas.ImageToClient(_start), _canvas.ImageToClient(_previewEnd.Value));
        };
        ClearCanvas();
    }

    protected override void OnSourceChanged()
    {
        // "Resim Aç" ile gelen resim de ölçülebilir (çizim alanı olarak kullanılır)
        if (Source.Width == CanvasSize && Source.Height == CanvasSize && _drawing != null && _trueAngle == null && IsBlack(Source)) return;
        _drawing?.Dispose();
        _drawing = Source.ResizeNearest(CanvasSize, CanvasSize).ToBitmap();
        _trueAngle = null;
        Redraw(true);
    }

    private static bool IsBlack(RgbImage img)
    {
        for (int y = 0; y < img.Height; y += 7) for (int x = 0; x < img.Width; x += 7) if (img.R[y, x] != 0) return false;
        return true;
    }

    private void ClearCanvas()
    {
        using (var g = Graphics.FromImage(_drawing)) g.Clear(Color.Black);
        _trueAngle = null;
        Redraw(true);
    }

    private Pen LinePen() => new(Color.White, (float)_thickness.Value) { StartCap = LineCap.Round, EndCap = LineCap.Round };

    private static double AngleOf(Point a, Point b) => A.Norm180(Math.Atan2(-(b.Y - a.Y), b.X - a.X) * 180 / Math.PI);

    // ------------------------------------------------------------ Fare ile çizim
    private void OnDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || !_canvas.ClientToImage(e.Location, out var p)) return;
        _dragging = true;
        _start = _last = p;
        _freePoints.Clear();
        _freePoints.Add(p);
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (!_dragging || !_canvas.ClientToImage(e.Location, out var p)) return;
        if (_straight.Checked)
        {
            _previewEnd = p;
            _canvas.Invalidate();
        }
        else
        {
            using (var g = Graphics.FromImage(_drawing))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = LinePen();
                g.DrawLine(pen, _last, p);
            }
            _freePoints.Add(p);
            _last = p;
            _canvas.Image = _drawing;
            _canvas.Invalidate();
        }
    }

    private void OnUp(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        _canvas.ClientToImage(e.Location, out var p);
        if (_straight.Checked)
        {
            _previewEnd = null;
            if (p == _start) return;
            using (var g = Graphics.FromImage(_drawing))
            {
                g.Clear(Color.Black);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = LinePen();
                g.DrawLine(pen, _start, p);
            }
            _trueAngle = AngleOf(_start, p);
        }
        else
        {
            // Serbest çizimin "gerçek" açısı: noktalara en uygun doğru (en küçük kareler / ana eksen)
            _trueAngle = _freePoints.Count > 1 ? FitAngle(_freePoints) : null;
        }
        Redraw(false);
    }

    /// <summary>Noktaların ana ekseni (kovaryans matrisinin özvektörü) = en uygun doğrunun açısı.</summary>
    private static double FitAngle(List<Point> pts)
    {
        double mx = pts.Average(p => p.X), my = pts.Average(p => p.Y);
        double sxx = 0, syy = 0, sxy = 0;
        foreach (var p in pts)
        {
            double dx = p.X - mx, dy = -(p.Y - my);
            sxx += dx * dx; syy += dy * dy; sxy += dx * dy;
        }
        return A.Norm180(0.5 * Math.Atan2(2 * sxy, sxx - syy) * 180 / Math.PI);
    }

    // ------------------------------------------------------------ Açı ile çizim
    private void DrawByAngle(bool scattered)
    {
        if (!double.TryParse(_angleIn.Text.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double angle))
        {
            MessageBox.Show(this, "Geçerli bir açı yazın (ör. 30).", "Açı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        double rad = angle * Math.PI / 180, dx = Math.Cos(rad), dy = -Math.Sin(rad);
        double half = CanvasSize * 0.4;
        var c = new PointF(CanvasSize / 2f, CanvasSize / 2f);
        using (var g = Graphics.FromImage(_drawing))
        {
            g.Clear(Color.Black);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (!scattered)
            {
                using var pen = LinePen();
                g.DrawLine(pen, (float)(c.X - dx * half), (float)(c.Y - dy * half), (float)(c.X + dx * half), (float)(c.Y + dy * half));
            }
            else
            {
                // Dağınık çizgi: doğru boyunca rastgele noktalar, doğruya dik yönde rastgele sapma
                float r = (float)_thickness.Value;
                for (int i = 0; i < 260; i++)
                {
                    double tpos = (_rnd.NextDouble() * 2 - 1) * half;
                    double off = (_rnd.NextDouble() * 2 - 1) * 12;
                    float x = (float)(c.X + dx * tpos - dy * off), y = (float)(c.Y + dy * tpos + dx * off);
                    g.FillEllipse(Brushes.White, x - r / 2, y - r / 2, r, r);
                }
            }
        }
        _trueAngle = A.Norm180(angle);
        Redraw(false);
    }

    // ------------------------------------------------------------ Ölçüm
    private void Redraw(bool clearOnly)
    {
        _canvas.Image = _drawing;
        _canvas.Invalidate();
        if (clearOnly)
        {
            foreach (var tb in new[] { _true, _sobel, _compass, _sobelErr, _compassErr }) tb.Text = "";
            ShowResult(_edges, new RgbImage(CanvasSize, CanvasSize));
            if (_trueAngle == null && _drawing != null) Measure();
            return;
        }
        Measure();
    }

    private void Measure()
    {
        if (_drawing == null) return;
        var drawn = RgbImage.FromBitmap(_drawing);
        if (IsBlack(drawn)) return;
        // Dağınık noktalar ortalama filtre ile birleştirilip şerit haline getirilir (1 = kapalı)
        var img = A.SmoothForLine(drawn, (int)_smooth.Value | 1);
        double sobel = A.LineAngleSobel(img);
        double compass = A.LineAngleCompass(img, A.CompassTemplates(A.CompassTypes[_compassType.SelectedIndex].Base));
        _sobel.Text = $"{sobel:0.0}°";
        _compass.Text = $"{compass:0.0}°";
        if (_trueAngle is double t)
        {
            _true.Text = $"{t:0.0}°";
            _sobelErr.Text = $"{AngleDiff(sobel, t):0.0}°";
            _compassErr.Text = $"{AngleDiff(compass, t):0.0}°";
        }
        else
        {
            _true.Text = _sobelErr.Text = _compassErr.Text = "-";
        }
        ShowResult(_edges, A.ColorByAngle(A.Sobel(img)));
        Info.Text = "Sobel: gradyanlar yapı tensörü ile toplanır, çizgi gradyana diktir. Compass: 8 şablondan en büyük cevabı vereninin yönü (45° adım), ağırlıklı ortalama.";
    }

    /// <summary>İki doğru açısı arasındaki fark (0..90), 0° ile 180° aynı doğrudur.</summary>
    private static double AngleDiff(double a, double b)
    {
        double d = Math.Abs(A.Norm180(a) - A.Norm180(b));
        return Math.Min(d, 180 - d);
    }
}
