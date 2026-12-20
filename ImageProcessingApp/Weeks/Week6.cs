using ImageProcessingApp.Core;
using ImageProcessingApp.UI;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 6 ödevleri (ES_ImageProcessing_W6, slayt 29-34): netleştirme.</summary>
public sealed class Week6Assignments : IWeek
{
    public string Title => "Hafta 6";

    private static readonly FilterKind[] SharpenKinds =
        { FilterKind.SharpenMean, FilterKind.SharpenMedian, FilterKind.SharpenGauss, FilterKind.SharpenLaplace, FilterKind.SharpenMatrix };

    private static readonly FilterKind[] InsideKinds =
        { FilterKind.SharpenMean, FilterKind.SharpenGauss, FilterKind.SharpenMedian, FilterKind.SharpenLaplace, FilterKind.SharpenMatrix,
          FilterKind.Mean, FilterKind.Gauss, FilterKind.Median, FilterKind.None };

    private static readonly FilterKind[] OutsideKinds =
        { FilterKind.Mean, FilterKind.Gauss, FilterKind.Median, FilterKind.SharpenMean, FilterKind.SharpenGauss,
          FilterKind.SharpenMedian, FilterKind.SharpenLaplace, FilterKind.SharpenMatrix, FilterKind.None };

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        new("Ödev 1 - Mean, Median ve Gauss ile netleştirme",
            "Netleştirme: sonuç = orijinal + (orijinal - bulanık). Bulanık resim Mean, Median ve Gauss ile elde edilir.",
            host => Odev1(host.InputImage)),

        new("Ödev 2 - Matris boyutunu aşama aşama artırma",
            "Bulanık resim 3x3'ten 15x15'e kadar büyüyen matrislerle netleştirilir.",
            host => Odev2(host.InputImage)),

        new("Ödev 3 - Normalizasyon",
            "0-255 dışına taşan değerler kırpılmak yerine normalize edilir: 0-255'e ve resmin kendi uç değerlerine.",
            host => Odev3(host.InputImage)),

        Assignment.Interactive("Ödev 4 - Bölge içi net, dışı bulanık (seçilebilir algoritma)",
            "Köşelere tıklayarak bölge çizin (sağ tık kapatır); iç ve dış algoritmalar RadioButton ile seçilir.",
            host => new RegionFilterForm("Hafta 6 - Ödev 4: İçi Net, Dışı Bulanık", host.InputImage,
                InsideKinds, FilterKind.SharpenMean, OutsideKinds, FilterKind.Mean, 9)),

        Assignment.Interactive("Ödev 5 - Fareyi takip eden Sharpen aracı",
            "Boyut, daire / kare, kenar geçişi, yoğunluk ve algoritma (kenar bulma, matris, bulanık maske) seçilebilir.",
            host => new BrushForm("Hafta 6 - Ödev 5: Sharpen Aracı", host.InputImage,
                new[] { FilterKind.SharpenLaplace, FilterKind.SharpenMatrix, FilterKind.SharpenMean, FilterKind.SharpenGauss, FilterKind.SharpenMedian })),

        Assignment.Interactive("Ödev 6 - Belirlenen bölgede otomatik net / bulanık",
            "Poligon veya dikdörtgen bölge; iç ve dış algoritmalar menüden seçilir, 'İç / dış değiştir' ile yer değiştirir, kenar çizgisi çizilir.",
            host => new RegionFilterForm("Hafta 6 - Ödev 6: Otomatik Net / Bulanık", host.InputImage,
                InsideKinds, FilterKind.SharpenGauss, OutsideKinds, FilterKind.Gauss, 9)),
    };

    private static RgbImage Work(RgbImage img) => Ops.LimitSize(img, 700);
    private static Rectangle All(RgbImage img) => new(0, 0, img.Width, img.Height);

    public static List<ImageResult> Odev1(RgbImage input)
    {
        var src = Work(input);
        var list = new List<ImageResult> { new("Orijinal", src) };
        foreach (var k in new[] { FilterKind.SharpenMean, FilterKind.SharpenMedian, FilterKind.SharpenGauss })
            foreach (int n in new[] { 3, 5 })
                list.Add(new ImageResult($"{Filters.Name(k)} {n}x{n}", Filters.Apply(k, src, n)));
        list.Add(new ImageResult(Filters.Name(FilterKind.SharpenLaplace), Filters.Apply(FilterKind.SharpenLaplace, src, 3)));
        return list;
    }

    public static List<ImageResult> Odev2(RgbImage input)
    {
        var src = Work(input);
        // Resim zaten bulanık değilse önce bulanıklaştırılır
        var blurry = Filters.Apply(FilterKind.Gauss, src, 9);
        var list = new List<ImageResult>
        {
            new("Orijinal", src),
            new("Bulanık resim (Gauss 9x9)", blurry),
        };
        foreach (int n in new[] { 3, 5, 7, 9, 11, 15 })
            list.Add(new ImageResult($"Netleştirme matris {n}x{n} (PSNR {Filters.Psnr(src, Filters.Apply(FilterKind.SharpenMean, blurry, n)):0.0} dB)",
                Filters.Apply(FilterKind.SharpenMean, blurry, n)));
        return list;
    }

    public static List<ImageResult> Odev3(RgbImage input)
    {
        var src = Work(input);
        // Uç değerleri 30-230 arasında olan bir resim üzerinde de göstermek için
        var lowContrast = Ops.ApplyLut(src, Week2Algorithms.CompressLut(30, 230));
        var list = new List<ImageResult>();
        foreach (var (name, img) in new[] { ("Orijinal", src), ("30-230 aralığındaki resim", lowContrast) })
        {
            var raw = Filters.SharpenRaw(FilterKind.SharpenMean, img, 5, All(img), 1.5);
            double min = raw.Min(ch => ch.Cast<double>().Min()), max = raw.Max(ch => ch.Cast<double>().Max());
            list.Add(new ImageResult(name, img));
            list.Add(new ImageResult($"Kırpma (0-255): sonuç {min:0} ... {max:0}", Filters.ToImage(raw, Filters.NormalizeMode.Clamp, img)));
            list.Add(new ImageResult("Normalizasyon 0-255", Filters.ToImage(raw, Filters.NormalizeMode.To0255, img)));
            list.Add(new ImageResult("Normalizasyon resmin uç değerlerine", Filters.ToImage(raw, Filters.NormalizeMode.ToSourceRange, img)));
        }
        return list;
    }
}
