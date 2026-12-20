using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks.Week10;
using L = ImageProcessingApp.Weeks.Week10Algorithms;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 10 ödevleri (ES_ImageProcessing_W10, slayt 26-56): mantıksal operatörler.</summary>
public sealed class Week10Assignments : IWeek
{
    public string Title => "Hafta 10";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        Assignment.Interactive("Mantıksal operatörler aracı (AND, OR, XOR, NAND, NOR, XNOR, NOT)",
            "İki resim veya resim ile sabit sayı; gri (8 bit) ya da siyah-beyaz.",
            host => new LogicForm(host.InputImage)),

        new("Uygulama 1 - AND ile kesişim, OR / NOR / XOR ile hareket eden cisim",
            "İki karede yerinde duran cisim kesişimle bulunur; hareket eden cisim XOR ile ortaya çıkar.",
            host => Uygulama1()),

        Assignment.Interactive("Uygulama 2 ve slayt 26 ödevi - Maskeleme, dışı bulanık, hedef büyük",
            "Hedef fare ile boyanır; AND ile maskelenir. Ödev: dış kısım bulanıklaştırılır veya hedef büyütülür.",
            host => new MaskForm(host.InputImage)),

        new("Uygulama 2 - OR ile iki resmi birleştirme",
            "Küçük resim siyahla doldurularak büyütülür ve büyük resimle OR'lanır.",
            host => OrCombine(host.InputImage)),

        new("Uygulama 3 - Bit dilimleme (8 bit düzlemi)",
            "Her bit tek başına bırakılır; notlardaki ölçeklerle ve siyah-beyaz olarak gösterilir.",
            host => BitPlanes(host.InputImage)),

        Assignment.Interactive("Uygulama 3 - Bit dilimleme / bit seçme aracı",
            "Bırakılacak bitler onay kutularıyla seçilir, ölçek ve kaydırma ayarlanır.",
            host => new BitPlaneForm(host.InputImage)),

        new("Uygulama 3 - Grafiği OR ve XOR ile ekleme",
            "Siyah zeminli grafik resmin üzerine OR ve XOR ile eklenir.",
            host => GraphOverlay(host.InputImage)),

        new("Uygulama 4 - Sabit sayılarla AND (1, 15, 100, 230, 250)",
            "Notlardaki sabitler ve ölçekler; 0 ile tamamen siyah, 255 ile orijinal.",
            host => AndConstants(host.InputImage)),

        Assignment.Interactive("Ödev 1 - Günlük hayattan: optik form okuma",
            "Öğrenci işaretleri ve cevap anahtarı ikili resimdir: doğru = işaret AND anahtar, yanlış = işaret AND NOT anahtar, boş = NOT işaret AND anahtar.",
            host => new OpticFormForm(host.InputImage)),

        new("Ödev 2 - 0. bit ve 5. bit resimlerini toplama ve çıkarma",
            "Bit düzlemleri aritmetik operatörlerle birleştirilir.",
            host => Odev2(host.InputImage)),

        new("Ödev 3 - 0. bit hariç tüm bitler",
            "Maske 1111 1110 (254) ile AND; fark büyütülerek gösterilir.",
            host => Odev3(host.InputImage)),

        new("Ödev 4 - Bit kaydırma (shift)",
            "Sola kaydırma ×2, sağa kaydırma ÷2; taşan bitler atılır veya kırpılır; dairesel kaydırma.",
            host => Odev4(host.InputImage)),

        Assignment.Interactive("Ödev 3 / 4 - Bit aracı (hazır: 0. bit hariç)",
            "Bit seçme ve kaydırma aracı, 0. bit hariç maske ile açılır.",
            host => new BitPlaneForm(host.InputImage, 3)),
    };

    private static RgbImage Gray(RgbImage img) => Ops.ToGray(Ops.LimitSize(img, 600));

    public static List<ImageResult> Uygulama1()
    {
        var a = Week10Samples.TwoObjects(false);
        var b = Week10Samples.TwoObjects(true);
        var bwA = L.BlackWhite(a, 150);
        var bwB = L.BlackWhite(b, 150);
        var invA = L.Not(bwA);
        var invB = L.Not(bwB);
        return new List<ImageResult>
        {
            new("1. kare", a),
            new("2. kare", b),
            new("1. kare siyah-beyaz", bwA),
            new("2. kare siyah-beyaz", bwB),
            new("OR (zemin beyaz): hareket eden kaybolur, duran kalır", L.Combine(bwA, bwB, LogicOp.Or)),
            new("Tersleri AND: kesişim (sadece duran cisim beyaz)", L.Combine(invA, invB, LogicOp.And)),
            new("NOR (zemin beyaz): tersleri AND ile aynı (De Morgan)", L.Combine(bwA, bwB, LogicOp.Nor)),
            new("Tersleri NOR (zemin siyah): iki karedeki tüm cisimler siyah", L.Combine(invA, invB, LogicOp.Nor)),
            new("XOR: sadece hareket eden cisim (iki konumu)", L.Combine(bwA, bwB, LogicOp.Xor)),
            new("Gri AND (8 bit)", L.Combine(a, b, LogicOp.And)),
        };
    }

    public static List<ImageResult> OrCombine(RgbImage input)
    {
        var big = Ops.LimitSize(input, 600);
        var small = Ops.LimitSize(Week8Samples.Landscape(), Math.Min(big.Width, big.Height) / 2);
        var padded = L.PadTo(small, big.Width, big.Height, big.Width - small.Width - 10, 10);
        return new List<ImageResult>
        {
            new("Büyük resim", big),
            new("Küçük resim", small),
            new("Küçük resim siyahla doldurulup büyütüldü", padded),
            new("OR ile birleştirme", L.Combine(big, padded, LogicOp.Or)),
            new("XOR ile birleştirme", L.Combine(big, padded, LogicOp.Xor)),
        };
    }

    public static List<ImageResult> BitPlanes(RgbImage input)
    {
        var g = Gray(input);
        // Notlardaki ölçekler: 0. bit 1x, 1. bit 3x, 2. bit 5x, 3. bit 10x, 4. bit 20x, 5. bit 50x, 6. bit 100x, 7. bit 50x
        int[] scales = { 1, 3, 5, 10, 20, 50, 100, 50 };
        var list = new List<ImageResult>
        {
            new("Orijinal (gri)", g),
            new("7. bit AND + 128 eşik (siyah-beyaz)", L.BlackWhite(L.BitPlane(g, 7, 1), 127)),
        };
        for (int b = 0; b < 8; b++)
        {
            list.Add(new ImageResult($"{b}. bit, {scales[b]}x ölçek", L.BitPlane(g, b, scales[b])));
            list.Add(new ImageResult($"{b}. bit düzlemi (1 = beyaz)", L.BitPlaneBinary(g, b)));
        }
        return list;
    }

    public static List<ImageResult> GraphOverlay(RgbImage input)
    {
        var img = Ops.LimitSize(input, 600);
        var graph = Week10Samples.Graph(img.Width, img.Height);
        return new List<ImageResult>
        {
            new("Resim", img),
            new("Grafik (siyah zemin)", graph),
            new("OR: grafik açık bölgelerde kaybolur", L.Combine(img, graph, LogicOp.Or)),
            new("XOR: grafik her yerde görünür (renkler tersine döner)", L.Combine(img, graph, LogicOp.Xor)),
        };
    }

    public static List<ImageResult> AndConstants(RgbImage input)
    {
        var g = Gray(input);
        var list = new List<ImageResult> { new("Orijinal (gri)", g) };
        foreach (var (c, s) in new[] { (1, 1), (1, 255), (15, 10), (100, 1), (230, 1), (250, 1), (0, 1), (255, 1) })
            list.Add(new ImageResult($"{c} ({Convert.ToString(c, 2).PadLeft(8, '0')}) ile AND, {s}x ölçek", L.WithConstant(g, LogicOp.And, c, s)));
        // Notlardaki son örnek: sabit sayılar 0, 50, 100, 150, 200 ile OR
        foreach (int c in new[] { 50, 100, 150, 200 })
            list.Add(new ImageResult($"{c} ile OR", L.WithConstant(g, LogicOp.Or, c)));
        return list;
    }

    public static List<ImageResult> Odev2(RgbImage input)
    {
        var g = Gray(input);
        var (b0, b5, sum, d05, d50) = L.Bits0And5(g);
        return new List<ImageResult>
        {
            new("Orijinal (gri)", g),
            new("0. bit resmi (0 / 1), 255x", L.BitPlane(g, 0, 255)),
            new("5. bit resmi (0 / 32), 7x", L.BitPlane(g, 5, 7)),
            new("Toplam: 0. bit + 5. bit (0, 1, 32, 33) normalize", sum.ToImage(Overflow.Normalize)),
            new("Toplam, 7x ölçek (5. bit baskın)", A9.Scale(sum.ToImage(Overflow.Clamp), 7).ToImage()),
            new("Fark: 5. bit − 0. bit (−1 … 32) normalize", d50.ToImage(Overflow.Normalize)),
            new("Fark: 0. bit − 5. bit (−32 … 1) mutlak, 7x", A9.Scale(d05.ToImage(Overflow.Abs), 7).ToImage()),
            new("Fark: 0. bit − 5. bit, başa sarma (−32 → 223)", d05.ToImage(Overflow.Wrap)),
        };
    }

    public static List<ImageResult> Odev3(RgbImage input)
    {
        var g = Gray(input);
        var keep = L.KeepBits(g, 0xFE);
        var removed = A9.Subtract(g, keep).ToImage(Overflow.Abs);
        return new List<ImageResult>
        {
            new("Orijinal (gri)", g),
            new("Sadece 0. bit (notlardaki), 255x", L.BitPlane(g, 0, 255)),
            new("0. bit hariç hepsi: AND 254 (1111 1110)", keep),
            new("Kaybolan bilgi: orijinal − sonuç, 255x", A9.Scale(removed, 255).ToImage()),
            new("Karşılaştırma: 7. bit hariç hepsi (AND 127)", L.KeepBits(g, 0x7F)),
            new("Karşılaştırma: alt 4 bit hariç (AND 240)", L.KeepBits(g, 0xF0)),
            new("Renkli resimde 0. bit hariç", L.KeepBits(Ops.LimitSize(input, 600), 0xFE)),
        };
    }

    public static List<ImageResult> Odev4(RgbImage input)
    {
        var g = Gray(input);
        return new List<ImageResult>
        {
            new("Orijinal (gri)", g),
            new(">> 1 (sağa 1 bit, ÷2)", L.Shift(g, -1, false)),
            new(">> 3 (÷8)", L.Shift(g, -3, false)),
            new("<< 1 (sola 1 bit, ×2), taşan bit atıldı", L.Shift(g, 1, false)),
            new("<< 1, 255'te kırpıldı", L.Shift(g, 1, true)),
            new("<< 4: üst 4 bit atıldı, alt 4 bit öne geçti", L.Shift(g, 4, false)),
            new("Dairesel sola 1 bit (7. bit 0. bite geçer)", L.Shift(g, 1, false, true)),
            new("Dairesel sola 4 bit (yarımlar yer değiştirir)", L.Shift(g, 4, false, true)),
            new(">> 7 sonra << 7: sadece 7. bit (eşik 128 ile aynı)", L.Shift(L.Shift(g, -7, false), 7, false)),
        };
    }
}
