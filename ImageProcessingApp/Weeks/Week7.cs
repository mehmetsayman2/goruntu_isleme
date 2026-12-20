using System.Drawing.Drawing2D;
using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks.Week7;
using A = ImageProcessingApp.Weeks.Week7Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 7 ödevleri (ES_ImageProcessing_W7, slayt 35-48): kenar bulma.</summary>
public sealed class Week7Assignments : IWeek
{
    public string Title => "Hafta 7";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        new("Ödev 1 - Sobel, Prewitt, Canny, bulanıklaştırma ve aşındırma ile kenar",
            "Aynı resme beş farklı yöntemle kenar bulma uygulanır.",
            host => Odev1(host.InputImage)),

        new("Ödev 2 - Kenarları açısına göre renklendirme (lejantlı)",
            "Sobel ve Compass ile bulunan kenarlar yönlerine göre renklendirilir; sağda 10°'lik adımlarla renk lejantı vardır.",
            host => Odev2(host.InputImage)),

        new("Ödev 3 - Tüm kenar bulma algoritmaları",
            "Sobel, Prewitt, Roberts, Laplace, LoG, Canny, Kirsch, Robinson, bulanıklaştırma ve aşındırma ile kenar.",
            host => Odev3(host.InputImage)),

        new("Ödev 4 - Compass: 3 farklı matris türü, yöne göre renk",
            "Kirsch, Robinson ve Prewitt pusula matrisleri 8 yöne döndürülür; kenar rengi bulunan yönü gösterir.",
            host => Odev4(host.InputImage)),

        Assignment.Interactive("Ödev 5 - Çizgi açısını Sobel ve Compass ile bulma",
            "Siyah zemine fare ile düz veya dağınık çizgi çizin (ya da açıyı yazın); iki yöntemin bulduğu açı ve hata gösterilir.",
            host => new LineAngleForm()),

        new("Ödev 6 - Şablon listesi (List<int[,]>) ile sarı kenarlar",
            "Notlardaki program: 8 şablon her piksele uygulanır, en büyük mutlak cevap eşikten (notlarda 50) büyükse piksel sarı olur. Dört matris türü karşılaştırılır.",
            host =>
            {
                int? t = host.AskNumber("Ödev 6", "Eşik değeri (notlarda 50):", 50, 0, 4000);
                return t == null ? null : Odev6(host.InputImage, t.Value);
            }),

        new("Araştırma - İçerik tabanlı ölçekleme (Seam Carving)",
            "Sobel enerjisine göre en düşük enerjili dikey dikişler silinerek resim daraltılır.",
            host =>
            {
                int? p = host.AskNumber("Araştırma", "Genişlik yüzde kaç azaltılsın?", 25, 1, 70);
                return p == null ? null : SeamCarving(host.InputImage, p.Value);
            }),
    };

    private static RgbImage Work(RgbImage img, int max = 700) => Ops.LimitSize(img, max);

    public static List<ImageResult> Odev1(RgbImage input)
    {
        var src = Work(input);
        return new List<ImageResult>
        {
            new("Orijinal", src),
            new("Sobel", A.ToImage(A.Sobel(src).Magnitude, 1.5)),
            new("Prewitt", A.ToImage(A.Prewitt(src).Magnitude, 1.5)),
            new("Canny", A.BoolImage(A.Canny(src))),
            new("Bulanıklaştırma ile kenar |orijinal - mean 3x3|", A.ToImage(A.BlurEdge(src), 2)),
            new("Aşındırma ile kenar (orijinal - aşınmış)", A.ToImage(A.ErosionEdge(src), 2)),
        };
    }

    public static List<ImageResult> Odev2(RgbImage input)
    {
        var src = Work(input, 600);
        var compass = A.CompassTemplates(A.CompassTypes[0].Base);
        return new List<ImageResult>
        {
            new("Orijinal", src),
            new("Sobel - açıya göre renk (sürekli açı)", WithLegend(A.ColorByAngle(A.Sobel(src)))),
            new("Compass (Kirsch) - açıya göre renk (45° adım)", WithLegend(A.ColorByAngle(A.Compass(src, compass)))),
            new("Renk lejantı", Legend(360)),
        };
    }

    public static List<ImageResult> Odev3(RgbImage input)
    {
        var src = Work(input, 600);
        var list = new List<ImageResult>
        {
            new("Orijinal", src),
            new("Sobel", A.ToImage(A.Sobel(src).Magnitude, 1.5)),
            new("Prewitt", A.ToImage(A.Prewitt(src).Magnitude, 1.5)),
            new("Roberts Cross", A.ToImage(A.Roberts(src), 2)),
            new("Laplace", A.ToImage(A.Laplace(src), 3)),
            new("LoG (Gauss + Laplace)", A.ToImage(A.LoG(src), 4)),
            new("Canny", A.BoolImage(A.Canny(src))),
        };
        foreach (var (name, k) in A.CompassTypes)
            list.Add(new ImageResult($"Pusula: {name}", A.ToImage(A.Compass(src, A.CompassTemplates(k)).Magnitude, 1.5)));
        list.Add(new ImageResult("Bulanıklaştırma ile kenar", A.ToImage(A.BlurEdge(src), 2)));
        list.Add(new ImageResult("Aşındırma ile kenar", A.ToImage(A.ErosionEdge(src), 2)));
        return list;
    }

    public static List<ImageResult> Odev4(RgbImage input)
    {
        var src = Work(input, 600);
        var list = new List<ImageResult> { new("Orijinal", src) };
        foreach (var (name, k) in A.CompassTypes.Take(3))
        {
            var e = A.Compass(src, A.CompassTemplates(k));
            list.Add(new ImageResult($"{name} - büyüklük", A.ToImage(e.Magnitude, 1.5)));
            list.Add(new ImageResult($"{name} - yöne göre renk", WithLegend(A.ColorByAngle(e))));
        }
        list.Add(new ImageResult("Kirsch şablonları (8 yön)", TemplateSheet(A.CompassTemplates(A.CompassTypes[0].Base))));
        return list;
    }

    public static List<ImageResult> Odev6(RgbImage input, int threshold)
    {
        var src = Work(input);
        // Notlardaki 8x9'luk dizi List<int[,]> yapısına çevrilir
        var notes = A.FromFlatRows(A.NotesRobinsonRows);
        var list = new List<ImageResult>
        {
            new("Orijinal", src),
            new($"Notlardaki matris (Prewitt pusula), eşik {threshold}", A.TemplateEdgeYellow(src, notes, threshold)),
        };
        foreach (var (name, k) in new[] { A.CompassTypes[0], A.CompassTypes[1], A.CompassTypes[3] })
        {
            // Kirsch ağırlıkları (5 ve -3) daha büyük olduğu için aynı eşikte daha çok kenar çıkar; ayrıca ölçekli eşikle de gösterilir
            int sum = 0; foreach (int v in k) if (v > 0) sum += v;
            int scaled = threshold * sum / 3;
            list.Add(new ImageResult($"{name}, eşik {threshold}", A.TemplateEdgeYellow(src, A.CompassTemplates(k), threshold)));
            if (scaled != threshold)
                list.Add(new ImageResult($"{name}, ölçekli eşik {scaled}", A.TemplateEdgeYellow(src, A.CompassTemplates(k), scaled)));
        }
        list.Add(new ImageResult("Notlardaki 8 şablon (List<int[,]>)", TemplateSheet(notes)));
        return list;
    }

    public static List<ImageResult> SeamCarving(RgbImage input, int percent)
    {
        var src = Work(input, 500);
        int remove = src.Width * percent / 100;
        var (result, seams, energy) = A.SeamCarve(src, remove);
        return new List<ImageResult>
        {
            new($"Orijinal ({src.Width}x{src.Height})", src),
            new("Enerji (Sobel büyüklüğü)", energy),
            new($"Silinen {remove} dikiş (kırmızı)", seams),
            new($"İçerik tabanlı ölçekleme ({result.Width}x{result.Height})", result),
            new($"Karşılaştırma: normal küçültme ({result.Width}x{result.Height})", src.ResizeNearest(result.Width, src.Height)),
        };
    }

    // ------------------------------------------------------------ Çizim yardımcıları
    /// <summary>36 renk kutusu (10°'lik adımlar) ve açı yazıları olan dikey lejant.</summary>
    public static Bitmap Legend(int height)
    {
        int rows = 36, w = 110;
        float cell = Math.Max(10f, height / (float)rows);
        var bmp = new Bitmap(w, (int)(cell * rows) + 1);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        using var font = new Font("Segoe UI", Math.Min(8f, cell * 0.65f));
        for (int i = 0; i < rows; i++)
        {
            int a = i * 10;
            var (r, gg, b) = ColorSpace.HslToRgb(A.AngleHue(a + 5), 1, 0.5);
            using var brush = new SolidBrush(Color.FromArgb(r, gg, b));
            float y = i * cell;
            g.FillRectangle(brush, 2, y, 30, cell - 1);
            g.DrawString($"{a}°-{a + 10}°", font, Brushes.Black, 36, y);
        }
        return bmp;
    }

    /// <summary>Renkli kenar resminin sağına lejantı ekler.</summary>
    public static Bitmap WithLegend(RgbImage colored)
    {
        using var img = colored.ToBitmap();
        using var legend = Legend(colored.Height);
        var bmp = new Bitmap(img.Width + legend.Width + 6, Math.Max(img.Height, legend.Height));
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.DrawImage(img, 0, 0, img.Width, img.Height);
        g.DrawImage(legend, img.Width + 6, 0, legend.Width, legend.Height);
        return bmp;
    }

    /// <summary>Şablon matrislerini sayılarıyla ve yönleriyle tablo olarak çizer.</summary>
    public static Bitmap TemplateSheet(List<int[,]> templates)
    {
        int cs = 26, gap = 14, block = cs * 3;
        var bmp = new Bitmap(4 * (block + gap) + gap, 2 * (block + 30 + gap) + gap);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var font = new Font("Consolas", 9f);
        using var title = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        for (int t = 0; t < templates.Count; t++)
        {
            int ox = gap + (t % 4) * (block + gap), oy = gap + (t / 4) * (block + 30 + gap);
            g.DrawString($"Şablon {t + 1}: {A.TemplateDirection(templates[t]):0}°", title, Brushes.Black, ox, oy);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                {
                    int v = templates[t][r, c];
                    var rect = new Rectangle(ox + c * cs, oy + 18 + r * cs, cs, cs);
                    using var fill = new SolidBrush(v > 0 ? Color.FromArgb(255, 220, 150) : v < 0 ? Color.FromArgb(170, 200, 255) : Color.Gainsboro);
                    g.FillRectangle(fill, rect);
                    g.DrawRectangle(Pens.Gray, rect);
                    g.DrawString(v.ToString(), font, Brushes.Black, rect, center);
                }
        }
        return bmp;
    }
}
