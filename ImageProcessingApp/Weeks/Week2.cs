using ImageProcessingApp.Core;
using ImageProcessingApp.UI;
using ImageProcessingApp.Weeks.Week2;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 2 ödevleri (ES_ImageProcessing_W2, slayt 58-72).</summary>
public sealed class Week2Assignments : IWeek
{
    public string Title => "Hafta 2";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        Assignment.Interactive("Ödev 1 - Parlaklık (sürgü)",
            "Sürgü ile parlaklık dinamik olarak artırılır / azaltılır.",
            host => new BrightnessForm(host.InputImage)),

        Assignment.Interactive("Ödev 2 - Eşikleme (gri, iki sürgü)",
            "Gri değeri iki sürgü arasındaki pikseller gösterilir, dışındakiler siyah olur.",
            host => new GrayThresholdForm(host.InputImage)),

        Assignment.Interactive("Ödev 2 - Eşikleme (renkli, R G B histogramları)",
            "Her kanal için ayrı histogram ve iki sürgü.",
            host => new ColorThresholdForm(host.InputImage)),

        Assignment.Interactive("Ödev 3 - Histogram ile resim sıkıştırma (a, b, c)",
            "Tek / çift sürgü ile renk aralığı sıkıştırılır, histogram yenilenir; tıklanan noktanın X, Y, R, G, B değerleri.",
            host => new HistogramCompressForm(host.InputImage)),

        Assignment.Interactive("Ödev 4 - Gri resimde kontrast (histogramdan X1, X2)",
            "Histograma sol tık X1, sağ tık X2; [X1, X2] → [0, 255].",
            host => new GrayContrastForm(host.InputImage)),

        Assignment.Interactive("Ödev 5 - Renkli resimde kontrast (a: kanal kanal, b: formül)",
            "Her kanalın histogramından sınırlar seçilir; hazır formül sonucu ile karşılaştırılır.",
            host => new ColorContrastForm(host.InputImage)),

        Assignment.Interactive("Ödev 6 - Fare ile bölge seçip renk değiştirme",
            "Tıklayarak poligon çizilir; içerideki piksellere parlaklık, kontrast ve renk değişimi uygulanır.",
            host => new PolygonRegionForm(host.InputImage)),

        new("Ödev 7 - Renk kanallarının histogramları",
            "R, G, B ve gri histogramları ile her kanalın en küçük, en büyük, ortalama ve standart sapma değerleri.",
            host => Odev7(host.InputImage)),

        Assignment.Interactive("Ödev 8 - Siyah beyaz resmi renklendirme (10 nokta)",
            "Resme tıklayıp renk verilen noktalardan tüm resim renklendirilir.",
            host => new ColorizeForm(host.InputImage)),

        Assignment.Interactive("Ödev 9 - Gece görüş algoritması",
            "Kontrast sınırları, histogram ortasından kaydırma ve bölgesel ışık artırma.",
            host => new NightVisionForm(host.InputImage)),

        Assignment.Interactive("Ödev 10 - Kişiye özel renk paleti",
            "Ton / doygunluk alanı, açıklık şeridi ve kaydedilen özel renkler.",
            host => new PaletteForm()),
    };

    // ---------------------------------------------------------------- Ödev 7
    public static List<ImageResult> Odev7(RgbImage input)
    {
        var list = new List<ImageResult> { new("Orijinal", input) };
        (string Name, byte[,] Data, Color Color)[] channels =
        {
            ("Kırmızı (R)", input.R, Color.Red),
            ("Yeşil (G)", input.G, Color.LimeGreen),
            ("Mavi (B)", input.B, Color.DodgerBlue),
        };
        foreach (var (name, data, color) in channels)
        {
            var h = Ops.Histogram(data);
            list.Add(new ImageResult($"{name}: {Stats(h)}", HistogramPainter.ToBitmap(h, color, name)));
        }
        var gray = Ops.GrayHistogram(input);
        list.Add(new ImageResult($"Gri: {Stats(gray)}", HistogramPainter.ToBitmap(gray, Color.Silver, "Gri")));
        list.Add(new ImageResult("R, G, B üst üste", Overlay(Ops.Histogram(input.R), Ops.Histogram(input.G), Ops.Histogram(input.B))));
        return list;
    }

    /// <summary>Histogramdan en küçük, en büyük, ortalama ve standart sapma.</summary>
    public static string Stats(int[] h)
    {
        long n = 0; double sum = 0;
        int min = -1, max = 0;
        for (int v = 0; v < 256; v++)
        {
            if (h[v] == 0) continue;
            if (min < 0) min = v;
            max = v;
            n += h[v];
            sum += (double)v * h[v];
        }
        double mean = sum / Math.Max(1, n), var = 0;
        for (int v = 0; v < 256; v++) var += h[v] * (v - mean) * (v - mean);
        double std = Math.Sqrt(var / Math.Max(1, n));
        return $"min {min}, max {max}, ort. {mean:0.0}, std {std:0.0}";
    }

    private static Bitmap Overlay(int[] r, int[] g, int[] b)
    {
        const int w = 512, h = 260;
        var bmp = new Bitmap(w, h);
        using var gr = Graphics.FromImage(bmp);
        gr.Clear(Color.Black);
        int max = 1;
        foreach (var arr in new[] { r, g, b }) foreach (int c in arr) if (c > max) max = c;
        gr.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        foreach (var (arr, color) in new[] { (r, Color.Red), (g, Color.LimeGreen), (b, Color.DodgerBlue) })
        {
            var pts = new PointF[256];
            for (int v = 0; v < 256; v++) pts[v] = new PointF(v * (w - 1) / 255f, h - 1 - (float)arr[v] * (h - 10) / max);
            using var pen = new Pen(color, 1.5f);
            gr.DrawLines(pen, pts);
        }
        return bmp;
    }
}
