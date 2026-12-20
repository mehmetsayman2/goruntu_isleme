using System.Diagnostics;
using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 5 ödevleri (ES_ImageProcessing_W5, slayt 47-60): bulanıklaştırma.</summary>
public sealed class Week5Assignments : IWeek
{
    public string Title => "Hafta 5";

    private static readonly FilterKind[] BlurKinds = { FilterKind.Mean, FilterKind.Median, FilterKind.Gauss };

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        new("Tuz-biber gürültüsü ekle (Ödev 1 için 4. resim)",
            "Açık resme tuz-biber gürültüsü ekler. Sonucu kaydedip 'Resim Aç' ile tekrar açarak ödevlerde kullanabilirsiniz.",
            host =>
            {
                int? p = host.AskNumber("Tuz-biber", "Gürültü oranı (%):", 5, 1, 50);
                return p == null ? null : new List<ImageResult>
                {
                    new("Orijinal", host.InputImage),
                    new($"%{p} tuz-biber gürültülü", Filters.SaltPepper(host.InputImage, p.Value / 100.0)),
                };
            }),

        new("Ödev 1 - Mean, Median, Gauss (3x3, 5x5, 7x7, 9x9)",
            "Üç algoritma dört matris boyutunda açık resme uygulanır. Yüz, ızgara, manzara ve tuz-biber resimlerini sırayla açıp çalıştırın.",
            host => Odev1(host.InputImage)),

        new("Ödev 2 - Başka bulanıklaştırma algoritmaları ile karşılaştırma",
            "Konservatif yumuşatma ve Kuwahara, Mean / Median / Gauss ile tuz-biber gürültülü resimde karşılaştırılır (PSNR ve süre).",
            host => Odev2(host.InputImage)),

        Assignment.Interactive("Ödev 3 - Reklamı buzlu cam ile gizleme",
            "Reklamın köşelerine tıklayın (sağ tık kapatır); sadece o bölge buzlu cam olur.",
            host => new RegionFilterForm("Hafta 5 - Ödev 3: Buzlu Cam", host.InputImage,
                new[] { FilterKind.FrostedGlass, FilterKind.Mean, FilterKind.Gauss, FilterKind.None }, FilterKind.FrostedGlass,
                new[] { FilterKind.None, FilterKind.Mean, FilterKind.Gauss }, FilterKind.None, 15)),

        new("Ödev 4 - Gauss'ta standart sapmanın etkisi",
            "Aynı resme farklı σ değerleriyle Gauss uygulanır; çekirdekler de resim olarak gösterilir.",
            host => Odev4(host.InputImage)),

        Assignment.Interactive("Ödev 5 - Bina net, arka plan bulanık",
            "Binanın kenarlarına tıklayarak çerçeve çizin; dışı Mean ile bulanıklaşır, içi net kalır.",
            host => new RegionFilterForm("Hafta 5 - Ödev 5: Arka Planı Bulanıklaştırma", host.InputImage,
                new[] { FilterKind.None, FilterKind.Mean }, FilterKind.None,
                new[] { FilterKind.Mean, FilterKind.Median, FilterKind.Gauss, FilterKind.None }, FilterKind.Mean, 11)),

        Assignment.Interactive("Ödev 6 - Fareyi takip eden Blur aracı",
            "Boyut, daire / kare, kenar geçişi, yoğunluk ve algoritma seçilebilir; sol tuş basılıyken boyayın.",
            host => new BrushForm("Hafta 5 - Ödev 6: Blur Aracı", host.InputImage, BlurKinds)),

        new("Ödev 7 - En çok tekrar eden renk (mod) filtresi",
            "Mod filtresi 3, 5, 7, 9 matrislerle uygulanır, süreleri ölçülür; Mean ve Median ile karşılaştırılır.",
            host => Odev7(host.InputImage)),

        new("Ödev 8 - Piramit çekirdek ile bulanıklaştırma",
            "İç içe halkalar 1, 3, 5, 7 ... değerini alan piramit çekirdek ile Gauss karşılaştırması.",
            host => Odev8(host.InputImage)),
    };

    private static RgbImage Work(RgbImage img) => Ops.LimitSize(img, 700);

    public static List<ImageResult> Odev1(RgbImage input)
    {
        var src = Work(input);
        var list = new List<ImageResult> { new("Orijinal", src) };
        foreach (var k in BlurKinds)
            foreach (int n in new[] { 3, 5, 7, 9 })
            {
                var sw = Stopwatch.StartNew();
                var img = Filters.Apply(k, src, n);
                list.Add(new ImageResult($"{Filters.Name(k)} {n}x{n} ({sw.ElapsedMilliseconds} ms)", img));
            }
        return list;
    }

    public static List<ImageResult> Odev2(RgbImage input)
    {
        var src = Work(input);
        var noisy = Filters.SaltPepper(src, 0.05);
        var list = new List<ImageResult>
        {
            new("Orijinal", src),
            new($"%5 tuz-biber, PSNR {Filters.Psnr(src, noisy):0.0} dB", noisy),
        };
        foreach (var k in new[] { FilterKind.Mean, FilterKind.Median, FilterKind.Gauss, FilterKind.Conservative, FilterKind.Kuwahara })
        {
            var sw = Stopwatch.StartNew();
            var img = Filters.Apply(k, noisy, k == FilterKind.Kuwahara ? 5 : 3);
            long ms = sw.ElapsedMilliseconds;
            list.Add(new ImageResult($"{Filters.Name(k)}: PSNR {Filters.Psnr(src, img):0.0} dB, {ms} ms", img));
        }
        var k5 = Filters.Apply(FilterKind.Kuwahara, src, 7);
        list.Add(new ImageResult("Kuwahara 7x7 (gürültüsüz resimde, kenarlar korunur)", k5));
        return list;
    }

    public static List<ImageResult> Odev4(RgbImage input)
    {
        var src = Work(input);
        var list = new List<ImageResult> { new("Orijinal", src) };
        foreach (double s in new[] { 0.5, 1.0, 2.0, 3.0, 5.0 })
        {
            int n = Math.Max(3, (int)Math.Ceiling(6 * s) | 1);   // çekirdek ±3σ'yı kapsar
            var k = Filters.GaussKernel(n, s);
            var img = Filters.Convolve(src, k, new Rectangle(0, 0, src.Width, src.Height));
            double center = k[n / 2, n / 2], edge = k[n / 2, 0];
            list.Add(new ImageResult($"σ = {s}, matris {n}x{n}", img));
            list.Add(new ImageResult($"σ = {s} çekirdeği (kenar/merkez = {edge / center:0.000})", Filters.KernelImage(k, Math.Max(4, 200 / n))));
        }
        // Aynı matris boyutunda (9x9) sadece σ'yı değiştirmek
        foreach (double s in new[] { 0.5, 1.5, 4.0, 20.0 })
            list.Add(new ImageResult($"9x9 sabit, σ = {s}", Filters.Convolve(src, Filters.GaussKernel(9, s), new Rectangle(0, 0, src.Width, src.Height))));
        return list;
    }

    public static List<ImageResult> Odev7(RgbImage input)
    {
        var src = Work(input);
        var list = new List<ImageResult> { new("Orijinal", src) };
        foreach (int n in new[] { 3, 5, 7, 9 })
        {
            var sw = Stopwatch.StartNew();
            var img = Filters.Apply(FilterKind.Mode, src, n);
            list.Add(new ImageResult($"Mod {n}x{n} ({sw.ElapsedMilliseconds} ms)", img));
        }
        foreach (var k in new[] { FilterKind.Mean, FilterKind.Median })
        {
            var sw = Stopwatch.StartNew();
            var img = Filters.Apply(k, src, 7);
            list.Add(new ImageResult($"{Filters.Name(k)} 7x7 ({sw.ElapsedMilliseconds} ms)", img));
        }
        return list;
    }

    public static List<ImageResult> Odev8(RgbImage input)
    {
        var src = Work(input);
        var list = new List<ImageResult> { new("Orijinal", src) };
        foreach (int n in new[] { 3, 5, 7, 9 })
        {
            var pk = Filters.PyramidKernel(n);
            string ring = string.Join(", ", Enumerable.Range(0, n / 2 + 1).Select(i => pk[i, i]));
            list.Add(new ImageResult($"Piramit {n}x{n} (halkalar: {ring})", Filters.Apply(FilterKind.Pyramid, src, n)));
        }
        list.Add(new ImageResult("Gauss 9x9 (karşılaştırma)", Filters.Apply(FilterKind.Gauss, src, 9)));
        list.Add(new ImageResult("Piramit 9x9 çekirdeği", Filters.KernelImage(Filters.PyramidKernel(9))));
        list.Add(new ImageResult("Gauss 9x9 çekirdeği (tepe)", Filters.KernelImage(Filters.GaussKernel(9, Filters.DefaultSigma(9)))));
        return list;
    }
}
