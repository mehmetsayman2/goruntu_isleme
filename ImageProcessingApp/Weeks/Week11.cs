using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks.Week11;
using H = ImageProcessingApp.Weeks.Week11Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 11 (ES_ImageProcessing_W11): Hough dönüşümü ile doğru ve daire tespiti.</summary>
public sealed class Week11Assignments : IWeek
{
    public string Title => "Hafta 11";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        new("Notlardaki program - y = mx + c parametre uzayı",
            "Her siyah nokta (R < 128) için c = −m·x + y çizilir; aynı doğrudaki noktaların çizgileri bir noktada kesişir.",
            host => SlopeIntercept()),

        Assignment.Interactive("Hough doğru tespiti aracı (polar / Kartezyen akümülatör)",
            "Kenar noktaları ρ = x cosθ + y sinθ ile oylanır; akümülatöre tıklanınca o doğru çizilir.",
            host => new HoughLineForm(host.InputImage)),

        new("Hough doğru tespiti - kesik ve gürültülü çizgiler",
            "Boşluk ve gürültüye tolerans: kesik çizgiler ve %1–%3 gürültü ile; siyah piksel ve Canny ile.",
            host => LinesDemo()),

        new("Hough doğru tespiti - açık resim",
            "Açık resim: gri → Gauss → Canny → polar Hough; en güçlü 15 doğru.",
            host => LinesOnInput(host.InputImage)),

        Assignment.Interactive("Hough daire tespiti aracı (A[a, b, r])",
            "Notlardaki adımlar: gri, Gauss, Canny, akümülatör, oylama, eşik; yarıçap dilimi gösterilir.",
            host => new HoughCircleForm(host.InputImage)),

        new("Hough daire tespiti - örnek daireler ve madeni paralar",
            "Kesik, örtüşen ve gürültülü daireler; Hafta 8 madeni para resmi.",
            host => CirclesDemo()),
    };

    public static List<ImageResult> SlopeIntercept()
    {
        var list = new List<ImageResult>();
        foreach (var (name, img) in new[]
        {
            ("Aynı doğru üzerindeki 4 nokta (y = 0.5x + 40)", Week11Samples.Points(true)),
            ("Dağınık 4 nokta", Week11Samples.Points(false)),
            ("Tek çizgi (y = 0.6x + 30)", Week11Samples.SingleLine()),
        })
        {
            var pts = H.Points(H.Edges(img, EdgeSource.DarkPixels));
            var acc = H.SlopeInterceptAccumulator(pts, 400, 400, 2, -200, 300);
            var (m, c, v) = H.SlopeInterceptPeak(acc, 2, -200, 300);
            var res = img.Clone();
            H.DrawSegment(res, 0, (int)Math.Round(c), res.Width - 1, (int)Math.Round(m * (res.Width - 1) + c), 230, 0, 0, 1);
            list.Add(new ImageResult(name, img));
            list.Add(new ImageResult($"(m, c) uzayı: m −2→2, c 300→−200; en çok oy {v}/{pts.Count}: m = {m:0.00}, c = {c:0.0}", H.AccumulatorImage(acc, false)));
            list.Add(new ImageResult("En çok oy alan doğru (kırmızı)", res));
        }
        return list;
    }

    public static List<ImageResult> LinesDemo()
    {
        var list = new List<ImageResult>();
        foreach (var (noise, gaps, src) in new[] { (0.0, false, EdgeSource.DarkPixels), (0.01, true, EdgeSource.DarkPixels), (0.03, true, EdgeSource.DarkPixels), (0.01, true, EdgeSource.Canny) })
        {
            var img = Week11Samples.Lines(1, noise, gaps);
            var (e, acc, diag, lines) = H.DetectLines(img, src, 1, 0.3, 6);
            string tag = $"gürültü %{noise * 100:0}, {(gaps ? "kesik" : "kesiksiz")}, {(src == EdgeSource.Canny ? "Canny" : "siyah piksel")}";
            list.Add(new ImageResult($"Akümülatör ({tag}), yeşil = tepe", H.Stretch(H.MarkPeaks(H.AccumulatorImage(acc), lines, diag, 1), 360, 600)));
            list.Add(new ImageResult($"{lines.Count} doğru ({tag})", H.Overlay(img, e, lines)));
        }
        return list;
    }

    public static List<ImageResult> LinesOnInput(RgbImage input)
    {
        var img = Ops.LimitSize(input, 600);
        var (e, acc, diag, lines) = H.DetectLines(img, EdgeSource.Canny, 1, 0.25, 15, 30);
        return new List<ImageResult>
        {
            new("Resim", img),
            new("Canny kenarları", Week7Algorithms.BoolImage(e)),
            new("Akümülatör A[ρ, θ] (log ölçek), yeşil = tepe", H.Stretch(H.MarkPeaks(H.AccumulatorImage(acc), lines, diag, 1), 360, Math.Min(900, acc.GetLength(0)))),
            new($"{lines.Count} doğru", H.Overlay(img, e, lines)),
        };
    }

    public static List<ImageResult> CirclesDemo()
    {
        var list = new List<ImageResult>();
        for (int seed = 1; seed <= 2; seed++)
        {
            var img = Week11Samples.Circles(seed, out var truth);
            var (e, acc, circles) = H.DetectCircles(img, 20, 70);
            int ok = truth.Count(t => circles.Any(c => Math.Abs(c.A - t.A) <= 3 && Math.Abs(c.B - t.B) <= 3 && Math.Abs(c.R - t.R) <= 3));
            int bi = H.BestRadiusIndex(acc);
            list.Add(new ImageResult("Örnek daireler", img));
            list.Add(new ImageResult("Canny kenarları", Week7Algorithms.BoolImage(e)));
            list.Add(new ImageResult($"Akümülatör dilimi r = {20 + bi}", H.AccumulatorImage(acc[bi])));
            list.Add(new ImageResult($"{circles.Count} daire bulundu, {ok}/{truth.Count} doğru (±3 piksel)", H.Overlay(img, circles)));
        }
        var coins = Week8Samples.Coins(3, out var ct);
        var cr = H.DetectCircles(coins, 25, 60, 0.45, 30);
        list.Add(new ImageResult("Madeni paralar (Hafta 8)", coins));
        list.Add(new ImageResult($"{cr.Circles.Count} daire bulundu (resimde {ct.Count} para)", H.Overlay(coins, cr.Circles)));
        return list;
    }
}
