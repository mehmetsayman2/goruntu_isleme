using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks.Week4;

/// <summary>
/// Hafta 4 - Ödev 1: Perspektif alanı fare ile seçip düzeltme.
/// Önce kaynak alanın 4 köşesine (1, 2, 3, 4), sonra bu köşelerin gideceği 4 noktaya (a, b, c, d) tıklanır.
/// 8 bilinmeyenli denklem sistemi Gauss-Jordan ile çözülür ve resim dönüştürülür.
/// </summary>
public class PerspectiveForm : ToolForm
{
    private readonly PixelView _original = new() { Cursor = Cursors.Cross };
    private readonly PixelView _result = new();
    private readonly ComboBox _view = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330 };
    private readonly CheckBox _crop = new() { Text = "Sonucu a-b-c-d alanına kırp", AutoSize = true, Margin = new Padding(12, 8, 0, 0) };
    private readonly Label _state = new() { AutoSize = true, Margin = new Padding(6, 8, 0, 0), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
    private readonly List<PointF> _src = new();
    private readonly List<PointF> _dst = new();
    private MaskedImage _forward, _filled, _inverse;
    private bool[,] _region;

    public PerspectiveForm(RgbImage input) : base("Hafta 4 - Ödev 1: Perspektif Düzeltme", input)
    {
        _view.Items.AddRange(new object[]
        {
            "1) İleri dönüşüm (alias boşlukları siyah)",
            "2) Boşluklar 9 pikselin ortalaması ile düzeltildi",
            "3) İyileştirilmiş: ters dönüşüm + interpolasyon",
        });
        _view.SelectedIndex = 1;
        _view.SelectedIndexChanged += (_, _) => ShowSelected();
        _crop.CheckedChanged += (_, _) => ShowSelected();

        var flow = Ui.Flow();
        flow.Controls.Add(Ui.Button("Noktaları Sıfırla", (_, _) => { _src.Clear(); _dst.Clear(); UpdateState(); }, 130));
        flow.Controls.Add(Ui.Button("a-d'yi dikdörtgen yap", (_, _) => AutoRectangle(), 160));
        flow.Controls.Add(new Label { Text = "Gösterim:", AutoSize = true, Margin = new Padding(12, 8, 2, 0) });
        flow.Controls.Add(_view);
        flow.Controls.Add(_crop);
        flow.Controls.Add(_state);

        var t = Ui.Table("50%,50%", "auto,auto,100%");
        t.Put(flow, 0, 0, 2);
        t.Put(Ui.Caption("Orijinal: önce 1-2-3-4, sonra a-b-c-d noktalarına tıklayın"), 0, 1);
        t.Put(Ui.Caption("Düzeltilmiş"), 1, 1);
        t.Put(_original, 0, 2);
        t.Put(_result, 1, 2);
        Body.Controls.Add(t);

        _original.PixelHover += ShowPixelInfo;
        _result.PixelHover += ShowPixelInfo;
        _original.PixelClick += OnClick;
        _original.PaintOverlay += DrawPoints;
    }

    protected override void OnSourceChanged()
    {
        _original.Image = Source.ToBitmap();
        _src.Clear(); _dst.Clear();
        _forward = _filled = _inverse = null;
        _result.Image = null;
        UpdateState();
    }

    private void OnClick(Point p, MouseButtons button)
    {
        if (button != MouseButtons.Left) return;
        var pt = new PointF(p.X, p.Y);
        if (_src.Count < 4) _src.Add(pt);
        else if (_dst.Count < 4) _dst.Add(pt);
        else { _src.Clear(); _dst.Clear(); _src.Add(pt); }
        UpdateState();
        if (_dst.Count == 4) Compute();
    }

    /// <summary>a-b-c-d noktalarını 1-2-3-4'ü çevreleyen dikdörtgenin köşeleri yapar (tabela düzeltme).</summary>
    private void AutoRectangle()
    {
        if (_src.Count < 4) { MessageBox.Show(this, "Önce 1, 2, 3, 4 noktalarına tıklayın (sol üst, sağ üst, sağ alt, sol alt)."); return; }
        float x0 = _src.Min(p => p.X), x1 = _src.Max(p => p.X), y0 = _src.Min(p => p.Y), y1 = _src.Max(p => p.Y);
        _dst.Clear();
        _dst.AddRange(new[] { new PointF(x0, y0), new PointF(x1, y0), new PointF(x1, y1), new PointF(x0, y1) });
        UpdateState();
        Compute();
    }

    private void UpdateState()
    {
        _state.Text = _src.Count < 4 ? $"Kaynak nokta {_src.Count + 1} bekleniyor"
                    : _dst.Count < 4 ? $"Hedef nokta {(char)('a' + _dst.Count)} bekleniyor"
                    : "Düzeltildi. Yeni nokta için tekrar tıklayın.";
        _original.Invalidate();
    }

    private void Compute()
    {
        try
        {
            int w = Source.Width, h = Source.Height;
            var hm = Homography.FromPoints(_src, _dst);     // 1-4 → a-d
            var inv = Homography.FromPoints(_dst, _src);    // a-d → 1-4 (ters dönüşüm)
            _forward = Week4Algorithms.ForwardWarp(Source, hm, w, h);
            _region = Week4Algorithms.CoveredRegion(Source, inv, w, h);
            int holes = Week4Algorithms.CountHoles(_forward, _region);
            _filled = Week4Algorithms.FillHoles3x3(_forward, _region);
            _inverse = Week4Algorithms.InverseWarp(Source, inv, w, h);
            var k = hm.K;
            Info.Text = $"a={k[0]:0.###} b={k[1]:0.###} c={k[2]:0.#} d={k[3]:0.###} e={k[4]:0.###} f={k[5]:0.#} g={k[6]:0.#####} h={k[7]:0.#####}   Alias boşluğu: {holes}";
            ShowSelected();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Hesaplanamadı");
        }
    }

    private void ShowSelected()
    {
        var img = _view.SelectedIndex switch { 0 => _forward, 1 => _filled, _ => _inverse };
        if (img == null) return;
        var shown = _view.SelectedIndex == 0 ? img.Image : img.WithChecker();
        if (_crop.Checked && _dst.Count == 4)
        {
            int x0 = (int)_dst.Min(p => p.X), x1 = (int)Math.Ceiling(_dst.Max(p => p.X));
            int y0 = (int)_dst.Min(p => p.Y), y1 = (int)Math.Ceiling(_dst.Max(p => p.Y));
            shown = Week3Algorithms.Crop(shown, Rectangle.FromLTRB(x0, y0, x1 + 1, y1 + 1)) ?? shown;
        }
        ShowResult(_result, shown);
    }

    private void DrawPoints(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Segoe UI", 10f, FontStyle.Bold);
        DrawSet(g, _src, Color.Red, i => (i + 1).ToString(), font);
        DrawSet(g, _dst, Color.DeepSkyBlue, i => ((char)('a' + i)).ToString(), font);
    }

    private void DrawSet(Graphics g, List<PointF> pts, Color color, Func<int, string> label, Font font)
    {
        var c = pts.Select(_original.ImageToClient).ToArray();
        using var pen = new Pen(color, 2) { DashStyle = DashStyle.Dash };
        if (c.Length > 1) g.DrawLines(pen, c);
        if (c.Length == 4) g.DrawLine(pen, c[3], c[0]);
        using var brush = new SolidBrush(color);
        for (int i = 0; i < c.Length; i++)
        {
            g.FillEllipse(brush, c[i].X - 4, c[i].Y - 4, 8, 8);
            g.DrawString(label(i), font, Brushes.Black, c[i].X + 6, c[i].Y - 7);
            g.DrawString(label(i), font, brush, c[i].X + 5, c[i].Y - 8);
        }
    }
}
