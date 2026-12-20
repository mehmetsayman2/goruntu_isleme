using System.Drawing.Text;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using L = ImageProcessingApp.Weeks.Week10Algorithms;

namespace ImageProcessingApp.Weeks.Week10;

/// <summary>
/// Hafta 10 - Ödev 1: Mantıksal operatörlerin günlük hayatta kullanımı: optik form (sınav kağıdı) okuma.
/// Öğrencinin işaretleri eşikleme ile siyah-beyaz yapılır, cevap anahtarı da ikili resimdir.
///  doğru  = işaret AND anahtar          (yeşil)
///  yanlış = işaret AND (NOT anahtar)    (kırmızı)
///  boş    = (NOT işaret) AND anahtar    (mavi)
/// Kağıttaki kutucuklara tıklayarak işaret eklenip silinebilir.
/// </summary>
public class OpticFormForm : ToolForm
{
    private readonly L.OpticLayout _layout = new();
    private readonly PixelView _sheetView = new() { Cursor = Cursors.Hand };
    private readonly PixelView _marksView = new(), _keyView = new(), _resView = new();
    private readonly Label _score = new() { AutoSize = true, Margin = new Padding(10, 6, 0, 0), Font = new Font("Segoe UI", 12f, FontStyle.Bold), ForeColor = Color.DarkGreen };
    private readonly CheckBox _editKey = new() { Text = "Tıklama cevap anahtarını değiştirsin", AutoSize = true, Margin = new Padding(10, 8, 0, 0) };
    private readonly int[] _key;
    private readonly bool[,] _student;
    private readonly Random _rnd = new();
    private RgbImage _sheet;

    public OpticFormForm(RgbImage input) : base("Hafta 10 - Ödev 1: Optik Form Okuma (AND / NOT ile puanlama)", input)
    {
        var r = new Random(10);
        _key = Enumerable.Range(0, _layout.Questions).Select(_ => r.Next(_layout.Options)).ToArray();
        _student = new bool[_layout.Questions, _layout.Options];
        RandomStudent(r);

        var row = Ui.Flow();
        row.Controls.Add(Ui.Button("Rastgele öğrenci", (_, _) => { RandomStudent(_rnd); Recompute(); }, 130));
        row.Controls.Add(Ui.Button("Kağıdı temizle", (_, _) => { Array.Clear(_student); Recompute(); }, 110));
        row.Controls.Add(_editKey);
        row.Controls.Add(_score);

        var t = Ui.Table("25%,25%,25%,25%", "auto,auto,100%");
        t.Put(row, 0, 0, 4);
        t.Put(Ui.Caption("Optik form (kutucuğa tıklayın)"), 0, 1);
        t.Put(Ui.Caption("İşaretler (eşikleme, siyah = 1)"), 1, 1);
        t.Put(Ui.Caption("Cevap anahtarı (ikili resim)"), 2, 1);
        t.Put(Ui.Caption("Yeşil: AND, Kırmızı: işaret AND NOT anahtar, Mavi: NOT işaret AND anahtar"), 3, 1);
        t.Put(_sheetView, 0, 2);
        t.Put(_marksView, 1, 2);
        t.Put(_keyView, 2, 2);
        t.Put(_resView, 3, 2);
        Body.Controls.Add(t);
        _sheetView.PixelClick += OnClick;
    }

    private void RandomStudent(Random r)
    {
        Array.Clear(_student);
        for (int q = 0; q < _layout.Questions; q++)
        {
            double p = r.NextDouble();
            if (p < 0.6) _student[q, _key[q]] = true;                       // doğru
            else if (p < 0.85) _student[q, r.Next(_layout.Options)] = true; // rastgele (yanlış olabilir)
            else if (p < 0.93) { _student[q, r.Next(_layout.Options)] = true; _student[q, r.Next(_layout.Options)] = true; }
        }
    }

    protected override void OnSourceChanged() => Recompute();

    private void OnClick(Point p, MouseButtons b)
    {
        for (int q = 0; q < _layout.Questions; q++)
            for (int o = 0; o < _layout.Options; o++)
            {
                var (cx, cy) = _layout.Center(q, o);
                if ((p.X - cx) * (p.X - cx) + (p.Y - cy) * (p.Y - cy) > (_layout.Radius + 3) * (_layout.Radius + 3)) continue;
                if (_editKey.Checked) _key[q] = o;
                else _student[q, o] = !_student[q, o];
                Recompute();
                return;
            }
    }

    /// <summary>Kağıt Graphics ile çizilir; işaretler kurşun kalem gibi gri-siyah ve hafif taşkın.</summary>
    private RgbImage DrawSheet()
    {
        using var bmp = new Bitmap(_layout.Width, _layout.Height);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(250, 248, 240));
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using var title = new Font("Arial", 14f, FontStyle.Bold);
            using var font = new Font("Arial", 9f);
            using var pen = new Pen(Color.FromArgb(200, 60, 60), 1.3f);
            using var brush = new SolidBrush(Color.FromArgb(200, 60, 60));
            g.DrawString("OPTİK CEVAP KAĞIDI", title, brush, 150, 20);
            g.DrawString("Görüntü İşleme - Ara Sınav", font, Brushes.DimGray, 180, 48);
            string letters = "ABCDE";
            var rnd = new Random(7);
            for (int q = 0; q < _layout.Questions; q++)
            {
                var (x0, y0) = _layout.Center(q, 0);
                g.DrawString($"{q + 1,2}", font, brush, x0 - 40, y0 - 7);
                for (int o = 0; o < _layout.Options; o++)
                {
                    var (cx, cy) = _layout.Center(q, o);
                    int r = _layout.Radius;
                    if (q % 10 == 0) g.DrawString(letters[o].ToString(), font, brush, cx - 4, cy - 30);
                    g.DrawEllipse(pen, cx - r, cy - r, 2 * r, 2 * r);
                    if (_student[q, o])
                    {
                        using var mark = new SolidBrush(Color.FromArgb(40 + rnd.Next(30), 40, 45));
                        g.FillEllipse(mark, cx - r + rnd.Next(-1, 2), cy - r + rnd.Next(-1, 2), 2 * r, 2 * r);
                    }
                }
            }
        }
        return RgbImage.FromBitmap(bmp);
    }

    private void Recompute()
    {
        _sheet = DrawSheet();
        var (marks, markImg) = L.ReadMarks(_sheet, _layout);
        var keyImg = L.KeyImage(_key, _layout);
        int h = _layout.Height, w = _layout.Width;
        var res = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool m = markImg[y, x], k = keyImg[y, x];
                if (m && k) res.SetPixel(x, y, 0, 190, 0);            // AND
                else if (m && !k) res.SetPixel(x, y, 220, 0, 0);      // işaret AND NOT anahtar
                else if (!m && k) res.SetPixel(x, y, 30, 90, 255);    // NOT işaret AND anahtar
                else res.SetPixel(x, y, 255, 255, 255);
            }
        var (c, wr, e, inv, _) = L.Grade(marks, _key);
        double net = c - wr / 4.0;
        _score.Text = $"Doğru {c}   Yanlış {wr}   Boş {e}   Çift işaret {inv}   Net {net:0.00}   Puan {net * 100 / _layout.Questions:0}";
        Set(_sheetView, _sheet);
        Set(_marksView, Week8Algorithms.MaskImage(markImg).Inverted());
        Set(_keyView, Week8Algorithms.MaskImage(keyImg).Inverted());
        ShowResult(_resView, res);
    }

    private static void Set(PixelView v, RgbImage img)
    {
        var old = v.Image;
        v.Image = img.ToBitmap();
        old?.Dispose();
    }
}

internal static class RgbImageInvertExtension
{
    /// <summary>Siyah zemin / renkli işaret resmini beyaz zemin / siyah işarete çevirir (NOT).</summary>
    public static RgbImage Inverted(this RgbImage img) => Week9Algorithms.Negative(img);
}
