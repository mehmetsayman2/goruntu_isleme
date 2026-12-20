using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks.Week8;
using M = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 8 ödevleri (ES_ImageProcessing_W8, slayt 36-39): morfoloji, bölge etiketleme, sayma.</summary>
public sealed class Week8Assignments : IWeek
{
    public string Title => "Hafta 8";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        Assignment.Interactive("Ödev 1 - Ceviz ve fındık sayma (etkileşimli)",
            "Zemin ayrılır, küçük gölgeler silinir, bölgeler renklendirilip alanlarına göre ceviz / fındık sayılır. Kendi fotoğrafınızı açabilir veya örnek resimleri deneyebilirsiniz.",
            host => new CountForm(CountMode.Nuts, host.InputImage)),

        new("Ödev 1 - Ceviz / fındık: 5 örnek resim + açık resim",
            "Algoritma 5 farklı örnek resimde ve açık olan resimde çalıştırılır.",
            host => Odev1All(host.InputImage)),

        Assignment.Interactive("Ödev 2 - Arka planı çıkarıp manzara yerleştirme",
            "Düz duvar önündeki kişi arka plandan ayrılır ve manzara resminin önüne yerleştirilir.",
            host => new BackgroundReplaceForm(host.InputImage)),

        new("Ödev 3a - Tuz-biber: 9'luk kare ve 5'lik artı şablon",
            "Tuz-biber gürültüsü açma (tuz) ve kapama (biber) ile iki şablonla temizlenir; PSNR ile karşılaştırılır.",
            host => Odev3a(host.InputImage)),

        new("Ödev 3b - Kenar açıklıklarını kapatma",
            "Kesik kenar çizgileri kapama işlemi ile iki şablonla birleştirilir.",
            host => Odev3b(host.InputImage)),

        Assignment.Interactive("Ödev 3b - Morfoloji aracı (şablon, işlem ve RGB aralığı menüden)",
            "Menüden şablon (kare / artı) ve işlem (genişlet / daralt / açma / kapama) seçilir; R, G, B aralıkları ile komşu sayılacak renkler belirlenir.",
            host => new MorphologyForm(host.InputImage)),

        Assignment.Interactive("Ödev 4 - Para sayma, toplam tutar ve yazı / tura (etkileşimli)",
            "25 kr, 50 kr ve 1 TL'ler çap oranlarından bulunur, toplam hesaplanır; kenar desenlerinden yazı / tura ayrılır.",
            host => new CountForm(CountMode.Coins, host.InputImage)),

        new("Ödev 4 - Para sayma: 5 örnek resim + açık resim",
            "Algoritma 5 farklı örnek resimde ve açık olan resimde çalıştırılır.",
            host => Odev4All(host.InputImage)),
    };

    public static List<ImageResult> Odev1All(RgbImage input)
    {
        var list = new List<ImageResult>();
        for (int s = 1; s <= 5; s++) list.AddRange(NutResults(Week8Samples.Nuts(s), $"Örnek {s}", s == 1));
        list.AddRange(NutResults(Ops.LimitSize(input, 800), "Açık resim", true));
        return list;
    }

    private static IEnumerable<ImageResult> NutResults(RgbImage img, string name, bool withSteps)
    {
        var r = M.CountNuts(img);
        int c = r.Blobs.Count(b => b.Class == "Ceviz"), f = r.Blobs.Count - c;
        if (withSteps)
        {
            yield return new ImageResult($"{name}: maske (zemin uzaklığı > {r.Tolerance})", M.MaskImage(r.Mask));
            yield return new ImageResult($"{name}: renklendirilmiş bölgeler", M.ColorLabels(r.Labels, r.Blobs.Count));
        }
        yield return new ImageResult($"{name}: Ceviz {c}, Fındık {f}", Annotate(img, r.Blobs, NutColor, b => $"{b.Class} ({b.Area})", $"Ceviz: {c}   Fındık: {f}"));
    }

    public static Color NutColor(Blob b) => b.Class == "Ceviz" ? Color.Red : Color.Blue;

    public static List<ImageResult> Odev4All(RgbImage input)
    {
        var list = new List<ImageResult>();
        for (int s = 1; s <= 5; s++) list.Add(CoinResult(Week8Samples.Coins(s, out _), $"Örnek {s}"));
        list.Add(CoinResult(Ops.LimitSize(input, 900), "Açık resim"));
        return list;
    }

    private static ImageResult CoinResult(RgbImage img, string name)
    {
        var (r, ppm, total) = M.CountCoins(img);
        M.HeadsTails(img, r);
        string summary = CoinSummary(r.Blobs, total);
        return new ImageResult($"{name}: {summary}", Annotate(img, r.Blobs, CoinColor, b => $"{b.Class} {M.FaceName(b.Group)}", summary));
    }

    public static string CoinSummary(List<Blob> blobs, double total)
    {
        var parts = M.Coins.Select(c => $"{c.Name}: {blobs.Count(b => b.Class == c.Name)}");
        int tura = blobs.Count(b => b.Group == 1);
        return $"{string.Join(", ", parts)}  Toplam: {total:0.00} TL  (Tura {tura}, Yazı {blobs.Count - tura})";
    }

    public static Color CoinColor(Blob b) => b.Class switch { "1 TL" => Color.Red, "50 kr" => Color.Blue, _ => Color.Green };

    public static List<ImageResult> Odev3a(RgbImage input)
    {
        var src = Ops.LimitSize(input, 600);
        var noisy = Filters.SaltPepper(src, 0.05);
        var list = new List<ImageResult>
        {
            new("Orijinal", src),
            new($"Tuz-biber %5 (PSNR {Filters.Psnr(src, noisy):0.0} dB)", noisy),
        };
        foreach (var e in new[] { StructElem.Square9, StructElem.Plus5 })
        {
            var open = M.GrayOpen(noisy, e);
            var clean = M.GrayClose(open, e);
            list.Add(new ImageResult($"{M.Name(e)}: açma (tuz silindi)", open));
            list.Add(new ImageResult($"{M.Name(e)}: açma + kapama (PSNR {Filters.Psnr(src, clean):0.0} dB)", clean));
        }
        return list;
    }

    public static List<ImageResult> Odev3b(RgbImage input)
    {
        var src = Ops.LimitSize(input, 600);
        // Kenarlar bulunur ve rastgele kesilerek açıklıklar oluşturulur
        var edges = Week7Algorithms.Canny(src);
        int h = edges.GetLength(0), w = edges.GetLength(1);
        var rnd = new Random(7);
        var broken = (bool[,])edges.Clone();
        for (int i = 0; i < w * h / 150; i++)
        {
            int cx = rnd.Next(w), cy = rnd.Next(h);
            for (int y = cy - 1; y <= cy + 1; y++) for (int x = cx - 1; x <= cx + 1; x++) if (x >= 0 && y >= 0 && x < w && y < h) broken[y, x] = false;
        }
        var list = new List<ImageResult>
        {
            new("Kenarlar (Canny)", M.MaskImage(edges)),
            new("Açıklıklı kenarlar", M.MaskImage(broken)),
        };
        foreach (var e in new[] { StructElem.Square9, StructElem.Plus5 })
        {
            var closed = M.Close(broken, e, 1);
            var lab = M.Label(broken, out var before);
            M.Label(closed, out var after);
            list.Add(new ImageResult($"{M.Name(e)}: genişletme", M.MaskImage(M.Dilate(broken, e))));
            list.Add(new ImageResult($"{M.Name(e)}: kapama (parça sayısı {before.Count} → {after.Count})", M.MaskImage(closed)));
        }
        return list;
    }

    // ------------------------------------------------------------ Çizim
    /// <summary>Bulunan nesnelerin çevresine renkli daire, üstüne etiket ve üst köşeye özet yazar.</summary>
    public static Bitmap Annotate(RgbImage img, List<Blob> blobs, Func<Blob, Color> color, Func<Blob, string> label, string summary)
    {
        var bmp = img.ToBitmap();
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        float fs = Math.Max(8f, img.Width / 85f);
        using var font = new Font("Segoe UI", fs, FontStyle.Bold);
        using var big = new Font("Segoe UI", fs * 1.4f, FontStyle.Bold);
        foreach (var b in blobs)
        {
            using var pen = new Pen(color(b), Math.Max(2f, img.Width / 350f));
            g.DrawEllipse(pen, b.MinX - 2, b.MinY - 2, b.Width + 4, b.Height + 4);
            string text = $"{b.Id}: {label(b)}";
            var size = g.MeasureString(text, font);
            float tx = (float)b.Cx - size.Width / 2, ty = b.MaxY + 4;
            if (ty + size.Height > img.Height) ty = b.MinY - size.Height - 4;
            using var back = new SolidBrush(Color.FromArgb(200, 255, 255, 255));
            g.FillRectangle(back, tx, ty, size.Width, size.Height);
            using var brush = new SolidBrush(color(b));
            g.DrawString(text, font, brush, tx, ty);
        }
        var ss = g.MeasureString(summary, big);
        using (var back = new SolidBrush(Color.FromArgb(215, 0, 0, 0))) g.FillRectangle(back, 4, 4, ss.Width + 8, ss.Height + 4);
        g.DrawString(summary, big, Brushes.Yellow, 8, 6);
        return bmp;
    }
}
