using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks.Week3;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 3 ödevleri (ES_ImageProcessing_W3, slayt 62-75): geometrik dönüşümler.</summary>
public sealed class Week3Assignments : IWeek
{
    public string Title => "Hafta 3";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        Assignment.Interactive("Ödev 1a - Tıklayarak resmi taşıma",
            "İlk tıklanan nokta ikinci tıklanan yere gelecek şekilde resim taşınır; noktalar kare ile gösterilir.",
            host => new TransformCanvasForm(host.InputImage, CanvasMode.MoveClick)),

        Assignment.Interactive("Ödev 1b - Basılı tutarak resmi taşıma",
            "Fare basılıyken resim fareyi takip eder.",
            host => new TransformCanvasForm(host.InputImage, CanvasMode.MoveDrag)),

        Assignment.Interactive("Ödev 1c - Merkeze göre θ açılı aynalama",
            "Merkezden geçen θ açılı eksene göre aynalama formülü (Δ ile).",
            host => new MirrorForm(host.InputImage, true)),

        Assignment.Interactive("Ödev 2 - Kenarlardan tutarak kaydırma (shear)",
            "Üst / alt kenar yatay, sol / sağ kenar dikey kaydırılır; art arda kaydırma yapılabilir, piksel kaybolmaz.",
            host => new TransformCanvasForm(host.InputImage, CanvasMode.Shear)),

        Assignment.Interactive("Ödev 3 - Tıklanan iki noktaya göre aynalama",
            "Tıklanan iki noktadan geçen eksen etrafında aynalama.",
            host => new MirrorForm(host.InputImage, false)),

        new("Ödev 4 - Küçük resmi büyütme ve boşlukları (alias) giderme",
            "Pikseller k katı yerlere konunca aralarda boşluk oluşur; piksel çoğaltma ve interpolasyon ile giderilir.",
            host =>
            {
                int? k = host.AskNumber("Ödev 4", "Büyütme oranı (kat):", 4, 2, 12);
                return k == null ? null : Odev4(host.InputImage, k.Value);
            }),

        Assignment.Interactive("Ödev 5 - İki tıklama ile kırpma",
            "Tıklanan iki noktanın oluşturduğu dikdörtgen dışı atılır.",
            host => new CropForm(host.InputImage)),

        new("Ödev 6 - Belli oranda küçültme (%70, %30 ...)",
            "Her yeni piksel, kaynakta kapladığı alandaki piksellerin ortalamasıdır.",
            host =>
            {
                int? p = host.AskNumber("Ödev 6", "Küçültme oranı (%):", 70, 1, 99);
                return p == null ? null : Odev6(host.InputImage, p.Value);
            }),

        Assignment.Interactive("Ödev 7 - Tıklanan nokta etrafında açı ile döndürme",
            "Tıklanan noktada artı işareti çıkar; TextBox'taki açı kadar döndürülünce işaret kalkar.",
            host => new TransformCanvasForm(host.InputImage, CanvasMode.RotatePoint)),

        Assignment.Interactive("Ödev 8 - Köşe ve kenar kutucuklarıyla ölçekleme",
            "Köşeden çekince orantılı, kenar ortasından çekince yatay / dikey ölçekleme.",
            host => new TransformCanvasForm(host.InputImage, CanvasMode.Scale)),

        new("Ödev 9 - Büyütme: piksel değiştirme ve interpolasyon karşılaştırması",
            "Aynı resim iki yöntemle büyütülür; kenarların yakından görünümü yan yana verilir.",
            host =>
            {
                int? k = host.AskNumber("Ödev 9", "Büyütme oranı (kat):", 4, 2, 12);
                return k == null ? null : Odev9(host.InputImage, k.Value);
            }),

        Assignment.Interactive("Ödev 10 - Fare ile döndürme",
            "Sol tuş basılıyken resmin 4 kenarı fareyi takip ederek döner; bırakınca resim döner.",
            host => new TransformCanvasForm(host.InputImage, CanvasMode.RotateMouse)),

        Assignment.Interactive("Ödev 11 - Açısız, kaydırma ile döndürme (50 piksel)",
            "Köşeler 50 piksel kaydırılarak saat yönünde ve tersine döndürme.",
            host => new ShearRotateForm(host.InputImage)),

        new("Ödev 12a - Geometrik döndürme ve alias boşluklarını doldurma",
            "İleri dönüşümle döndürmede oluşan siyah noktalar çevre piksellerin ortalaması ile doldurulur.",
            host =>
            {
                int? a = host.AskNumber("Ödev 12a", "Döndürme açısı (°):", 30, -360, 360);
                return a == null ? null : Odev12a(host.InputImage, a.Value);
            }),

        new("Ödev 12b - Köşeden eğerek (kaydırarak) açı kadar döndürme",
            "Verilen açı için köşeden yatay ve dikey kaydırmalarla döndürme; tuval genişletilerek piksel kaybı önlenir.",
            host =>
            {
                int? a = host.AskNumber("Ödev 12b", "Döndürme açısı (°, -90 ... 90):", 30, -90, 90);
                return a == null ? null : Odev12b(host.InputImage, a.Value);
            }),

        Assignment.Interactive("Ödev 13 - Fareyi takip eden çizgi ile kırpma",
            "İlk tıklamadan sonra kesikli dikdörtgen fareyi takip eder, ikinci tıklamada kırpılır.",
            host => new CropForm(host.InputImage)),
    };

    /// <summary>"Küçük resim" için: en uzun kenarı maxSide olacak şekilde ortalama ile küçültür.</summary>
    private static RgbImage Small(RgbImage img, int maxSide)
    {
        int m = Math.Max(img.Width, img.Height);
        return m <= maxSide ? img : Week3Algorithms.ShrinkAverage(img, (double)maxSide / m);
    }

    public static List<ImageResult> Odev4(RgbImage input, int k)
    {
        var small = Small(input, 120);
        return new List<ImageResult>
        {
            new($"Küçük resim {small.Width}x{small.Height}", small),
            new($"{k} kat: sadece piksel yerleştirme (boşluklar / alias)", Week3Algorithms.EnlargeWithGaps(small, k)),
            new($"{k} kat: boşluklar piksel çoğaltma ile dolduruldu", Week3Algorithms.EnlargeNearest(small, k)),
            new($"{k} kat: boşluklar interpolasyon ile dolduruldu", Week3Algorithms.EnlargeBilinear(small, k)),
        };
    }

    public static List<ImageResult> Odev6(RgbImage input, int percent)
    {
        var list = new List<ImageResult> { new($"Orijinal {input.Width}x{input.Height}", input) };
        foreach (int p in new[] { percent, 70, 30 }.Distinct())
        {
            var avg = Week3Algorithms.ShrinkAverage(input, p / 100.0);
            list.Add(new ImageResult($"%{p} (alan ortalaması) {avg.Width}x{avg.Height}", avg));
            var near = Week3Algorithms.ShrinkNearest(input, p / 100.0);
            list.Add(new ImageResult($"%{p} (sadece piksel atlama) {near.Width}x{near.Height}", near));
        }
        return list;
    }

    public static List<ImageResult> Odev9(RgbImage input, int k)
    {
        var small = Small(input, 160);
        var near = Week3Algorithms.EnlargeNearest(small, k);
        var bil = Week3Algorithms.EnlargeBilinear(small, k);
        // Kenarları karşılaştırmak için ortadaki küçük bir bölgeyi 3 kat daha büyüterek yan yana koy
        int cw = Math.Max(8, near.Width / 5), ch = Math.Max(8, near.Height / 5);
        var rect = new Rectangle((near.Width - cw) / 2, (near.Height - ch) / 2, cw, ch);
        var zn = Week3Algorithms.EnlargeNearest(Week3Algorithms.Crop(near, rect), 3);
        var zb = Week3Algorithms.EnlargeNearest(Week3Algorithms.Crop(bil, rect), 3);
        var side = new RgbImage(zn.Width * 2 + 6, zn.Height);
        for (int y = 0; y < zn.Height; y++)
            for (int x = 0; x < side.Width; x++)
            {
                if (x < zn.Width) side.SetPixel(x, y, zn.R[y, x], zn.G[y, x], zn.B[y, x]);
                else if (x < zn.Width + 6) side.SetPixel(x, y, 255, 0, 0);
                else { int xx = x - zn.Width - 6; side.SetPixel(x, y, zb.R[y, xx], zb.G[y, xx], zb.B[y, xx]); }
            }
        return new List<ImageResult>
        {
            new($"Küçük resim {small.Width}x{small.Height}", small),
            new($"Piksel değiştirme, {k} kat", near),
            new($"Piksel interpolasyonu, {k} kat", bil),
            new("Yakından: solda piksel değiştirme, sağda interpolasyon", side),
        };
    }

    public static List<ImageResult> Odev12a(RgbImage input, int degrees)
    {
        var src = Ops.LimitSize(input, 700);
        var rot = Affine.Rotate(degrees * Math.PI / 180);
        // Döndürülmüş resmin tamamını içine alan tuval
        var c = Week3Algorithms.Corners(rot, src.Width, src.Height);
        double minX = c.Min(p => p.X), minY = c.Min(p => p.Y);
        int w = (int)Math.Ceiling(c.Max(p => p.X) - minX), h = (int)Math.Ceiling(c.Max(p => p.Y) - minY);
        var m = Affine.Translate(-minX, -minY) * rot;

        var forward = Week3Algorithms.Transform(src, m, w, h, Sampling.Forward);
        var filled = Week3Algorithms.FillHoles(forward, src, m, out int holes);
        var inverse = Week3Algorithms.Transform(src, m, w, h, Sampling.Nearest);
        var bilinear = Week3Algorithms.Transform(src, m, w, h, Sampling.Bilinear);
        return new List<ImageResult>
        {
            new($"İleri dönüşüm {degrees}°: {holes} boş (siyah) piksel", forward.Image),
            new("Boşluklar çevredeki piksellerin ortalaması ile dolduruldu", filled.WithChecker()),
            new("Ters dönüşüm (piksel değiştirme): boşluk oluşmaz", inverse.WithChecker()),
            new("Ters dönüşüm + interpolasyon: en düzgün kenarlar", bilinear.WithChecker()),
        };
    }

    public static List<ImageResult> Odev12b(RgbImage input, int degrees)
    {
        var src = Ops.LimitSize(input, 700);
        double a = Week3Algorithms.ShearParamForAngle(degrees);   // a = tan(θ/2)
        var steps = Week3Algorithms.RotateByShears(MaskedImage.Full(src), a);
        double b = 2 * a / (1 + a * a);
        return new List<ImageResult>
        {
            new("Orijinal", src),
            new($"1) Köşeden yatay kaydırma: k = -tan(θ/2) = {-a:0.###}", steps[0].WithChecker()),
            new($"2) Köşeden dikey kaydırma: k = sin θ = {b:0.###}", steps[1].WithChecker()),
            new($"3) Tekrar yatay kaydırma → {degrees}° döndürülmüş", steps[2].WithChecker()),
        };
    }
}
