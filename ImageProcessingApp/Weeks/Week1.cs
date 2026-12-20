using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>
/// Hafta 1 ödevleri (ES_ImageProcessing_W1, slayt 62-71).
/// </summary>
public sealed class Week1 : IWeek
{
    public string Title => "Hafta 1";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        new("Ödev 1 - Gri geçiş matrisi (0 ... 255)",
            "A matrisinin her satırı 0'dan N'ye kadar artar (N varsayılan 255). Sütun numarası gri değeri belirler.",
            host =>
            {
                int? n = host.AskNumber("Ödev 1", "En büyük değer (N):", 255, 1, 2000);
                return n == null ? null : Odev1(n.Value);
            }),

        new("Ödev 2 - Daire matrisi (512 x 512)",
            "A(i,j) = 1 eğer (i - N/2)² + (j - N/2)² < r², aksi halde 0. Formüldeki '< 100' değeri ile r = 10 olur; ayrıca istenen r ile de çizilir.",
            host =>
            {
                int? n = host.AskNumber("Ödev 2", "Matris boyutu (N):", 512, 16, 4000);
                if (n == null) return null;
                int? r = host.AskNumber("Ödev 2", "Yarıçap (r):", 100, 1, n.Value);
                return r == null ? null : Odev2(n.Value, r.Value);
            }),

        new("Ödev 3a - Örnekleme (2, 5, 10, 25, 50 piksel)",
            "Resim 1000x1000'e getirilir, sonra her k pikselden biri alınarak yeni resim oluşturulur. Küçük resim ve tekrar 1000x1000'e büyütülmüş hali gösterilir.",
            host => Odev3Ornekleme(host.InputImage)),

        new("Ödev 3b - Renk nicemleme (10, 50, 100 katları)",
            "Her renk kanalı en yakın 10, 50 ve 100 katına yuvarlanır (ör. R = 63 → 60).",
            host => Odev3Nicemleme(host.InputImage)),

        new("Ödev 4 - Gri + mozaik (2, 5, 10, 25)",
            "Resim gri tona çevrilir, k x k blokların ortalaması alınarak küçük bir mozaik resim üretilir. Başlıkta (i, j) = (4, 11) mozaiğinin gri değeri yazar.",
            host => Odev4(host.InputImage)),

        new("Ödev 5 - Yapay renklendirme (R00, 0G0, 00B)",
            "Diğer iki bant sıfırlanarak yalnızca kırmızı, yeşil veya mavi bant gösterilir.",
            host => Odev5(host.InputImage)),

        new("Ödev 6 - Bantların gri gösterimi",
            "Her bant tek başına gri tonda gösterilir: (R,R,R), (G,G,G), (B,B,B).",
            host => Odev6(host.InputImage)),

        new("Ödev 7 - Bant yer değiştirme (yapay renkli)",
            "RGB bantlarının sırası değiştirilerek yapay renkli görüntüler elde edilir. (2-1-3): yeni R = G, yeni G = R, yeni B = B.",
            host => Odev7(host.InputImage)),

        new("Ödev 8 - Bit derinliği (8 ... 1 bit) gri ve renkli",
            "256x256 gri ve renkli görüntü 8, 7, ..., 1 bit (256, 128, ..., 2 seviye) ile gösterilir.",
            host => Odev8(host.InputImage)),

        new("Ödev 8 ek - Slayt 71 kodları (256, 64, 16, 4, 2)",
            "Slayttaki 'new Bitmap(resim, n, n)' kodları ile resim farklı boyutlarda oluşturulup gösterilir.",
            host => Slayt71(host.InputImage)),
    };

    // ---------------------------------------------------------------- Ödev 1
    public static List<ImageResult> Odev1(int n)
    {
        int size = n + 1;                       // 0..n arası değerler
        var img = new RgbImage(size, size);
        for (int i = 0; i < size; i++)          // satır
            for (int j = 0; j < size; j++)      // sütun: A(i,j) = j
                img.SetGray(j, i, j * 255 / n); // ekranda 0..255'e ölçekle

        return new List<ImageResult> { new($"A matrisi ({size}x{size}), değerler 0 ... {n}", img) };
    }

    // ---------------------------------------------------------------- Ödev 2
    public static List<ImageResult> Odev2(int n, int r)
    {
        return new List<ImageResult>
        {
            new($"Formüldeki gibi: < 100 (r = 10), N = {n}", Circle(n, 100)),
            new($"r = {r} (< {r * r}), N = {n}", Circle(n, r * r)),
        };
    }

    private static RgbImage Circle(int n, int limit)
    {
        var img = new RgbImage(n, n);
        int c = n / 2;
        for (int i = 1; i <= n; i++)
            for (int j = 1; j <= n; j++)
            {
                int d = (i - c) * (i - c) + (j - c) * (j - c);
                int a = d < limit ? 1 : 0;
                img.SetGray(j - 1, i - 1, a * 255);   // 1 → beyaz, 0 → siyah
            }
        return img;
    }

    // ---------------------------------------------------------------- Ödev 3
    public static List<ImageResult> Odev3Ornekleme(RgbImage input)
    {
        const int size = 1000;
        var src = input.ResizeNearest(size, size);
        var list = new List<ImageResult> { new("Orijinal 1000x1000", src) };

        foreach (int k in new[] { 2, 5, 10, 25, 50 })
        {
            int n = size / k;
            var small = new RgbImage(n, n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int sx = x * k, sy = y * k;     // her k pikselden birini al
                    small.R[y, x] = src.R[sy, sx];
                    small.G[y, x] = src.G[sy, sx];
                    small.B[y, x] = src.B[sy, sx];
                }

            // Aynı pikseli k x k kez tekrarlayarak tekrar 1000x1000 yap
            var big = new RgbImage(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int sx = Math.Min(x / k, n - 1), sy = Math.Min(y / k, n - 1);
                    big.R[y, x] = small.R[sy, sx];
                    big.G[y, x] = small.G[sy, sx];
                    big.B[y, x] = small.B[sy, sx];
                }

            list.Add(new ImageResult($"{k} piksel aralık → {n}x{n}", small));
            list.Add(new ImageResult($"{k} piksel aralık, 1000x1000'e büyütülmüş", big));
        }
        return list;
    }

    public static List<ImageResult> Odev3Nicemleme(RgbImage input)
    {
        var list = new List<ImageResult> { new("Orijinal", input) };
        foreach (int q in new[] { 10, 50, 100 })
        {
            var dst = new RgbImage(input.Width, input.Height);
            for (int y = 0; y < input.Height; y++)
                for (int x = 0; x < input.Width; x++)
                    dst.SetPixel(x, y,
                        RoundTo(input.R[y, x], q),
                        RoundTo(input.G[y, x], q),
                        RoundTo(input.B[y, x], q));
            list.Add(new ImageResult($"En yakın {q} katına yuvarlanmış", dst));
        }
        return list;
    }

    /// <summary>Değeri en yakın q katına yuvarlar (63 → 60, 65 → 70). 255'i aşarsa 255 olur.</summary>
    public static int RoundTo(int v, int q)
    {
        int r = (v + q / 2) / q * q;
        return r > 255 ? 255 : r;
    }

    // ---------------------------------------------------------------- Ödev 4
    public static List<ImageResult> Odev4(RgbImage input)
    {
        var gray = Ops.ToGray(input);
        var list = new List<ImageResult> { new("Gri tona çevrilmiş", gray) };

        foreach (int k in new[] { 2, 5, 10, 25 })
        {
            int w = (gray.Width + k - 1) / k;     // kenardaki eksik bloklar da dahil
            int h = (gray.Height + k - 1) / k;
            var mosaic = new RgbImage(w, h);

            for (int i = 0; i < h; i++)
                for (int j = 0; j < w; j++)
                {
                    int sum = 0, count = 0;
                    for (int y = i * k; y < Math.Min((i + 1) * k, gray.Height); y++)
                        for (int x = j * k; x < Math.Min((j + 1) * k, gray.Width); x++)
                        {
                            sum += gray.R[y, x];
                            count++;
                        }
                    mosaic.SetGray(j, i, sum / count);   // blok ortalaması
                }

            string info = (4 < h && 11 < w) ? $", f(4,11) = {mosaic.R[4, 11]}" : "";
            list.Add(new ImageResult($"Mozaik {k}x{k} → {w}x{h}{info}", mosaic));
        }
        return list;
    }

    // ---------------------------------------------------------------- Ödev 5
    public static List<ImageResult> Odev5(RgbImage input)
    {
        var red = new RgbImage(input.Width, input.Height);
        var green = new RgbImage(input.Width, input.Height);
        var blue = new RgbImage(input.Width, input.Height);

        for (int y = 0; y < input.Height; y++)
            for (int x = 0; x < input.Width; x++)
            {
                red.SetPixel(x, y, input.R[y, x], 0, 0);     // R00
                green.SetPixel(x, y, 0, input.G[y, x], 0);   // 0G0
                blue.SetPixel(x, y, 0, 0, input.B[y, x]);    // 00B
            }

        return new List<ImageResult>
        {
            new("Orijinal (RGB)", input),
            new("Kırmızı bant (R00)", red),
            new("Yeşil bant (0G0)", green),
            new("Mavi bant (00B)", blue),
        };
    }

    // ---------------------------------------------------------------- Ödev 6
    public static List<ImageResult> Odev6(RgbImage input)
    {
        var red = new RgbImage(input.Width, input.Height);
        var green = new RgbImage(input.Width, input.Height);
        var blue = new RgbImage(input.Width, input.Height);

        for (int y = 0; y < input.Height; y++)
            for (int x = 0; x < input.Width; x++)
            {
                red.SetGray(x, y, input.R[y, x]);     // (R, R, R)
                green.SetGray(x, y, input.G[y, x]);   // (G, G, G)
                blue.SetGray(x, y, input.B[y, x]);    // (B, B, B)
            }

        return new List<ImageResult>
        {
            new("Orijinal (RGB)", input),
            new("Kırmızı bant gri (R,R,R)", red),
            new("Yeşil bant gri (G,G,G)", green),
            new("Mavi bant gri (B,B,B)", blue),
        };
    }

    // ---------------------------------------------------------------- Ödev 7
    public static List<ImageResult> Odev7(RgbImage input)
    {
        // 1 = R, 2 = G, 3 = B. (a-b-c): yeni R = a. bant, yeni G = b. bant, yeni B = c. bant
        int[][] orders =
        {
            new[] { 1, 2, 3 }, new[] { 2, 1, 3 }, new[] { 1, 3, 2 },
            new[] { 2, 3, 1 }, new[] { 3, 1, 2 }, new[] { 3, 2, 1 },
        };
        string[] letters = { "", "R", "G", "B" };

        var list = new List<ImageResult>();
        foreach (var o in orders)
        {
            var dst = new RgbImage(input.Width, input.Height);
            for (int y = 0; y < input.Height; y++)
                for (int x = 0; x < input.Width; x++)
                {
                    byte[] bands = { 0, input.R[y, x], input.G[y, x], input.B[y, x] };
                    dst.SetPixel(x, y, bands[o[0]], bands[o[1]], bands[o[2]]);
                }

            string name = o[0] == 1 && o[1] == 2 ? "Doğal renkli" : "Yapay renkli";
            list.Add(new ImageResult(
                $"{name}: bant birleşimi ({o[0]}-{o[1]}-{o[2]}) = {letters[o[0]]}{letters[o[1]]}{letters[o[2]]}", dst));
        }
        return list;
    }

    // ---------------------------------------------------------------- Ödev 8
    public static List<ImageResult> Odev8(RgbImage input)
    {
        var color = input.ResizeNearest(256, 256);
        var gray = Ops.ToGray(color);
        var list = new List<ImageResult>();

        for (int m = 8; m >= 1; m--)
            list.Add(new ImageResult($"Gri: m = {m} bit, G = {1 << m} renk", ReduceBits(gray, m)));
        for (int m = 8; m >= 1; m--)
            list.Add(new ImageResult($"RGB: m = {m} bit/kanal, {1 << m} seviye", ReduceBits(color, m)));
        return list;
    }

    /// <summary>Her kanalı m bite indirir, sonra 0..255 aralığına geri ölçekler.</summary>
    public static RgbImage ReduceBits(RgbImage src, int m)
    {
        int levels = 1 << m;              // 2^m seviye
        int shift = 8 - m;
        var dst = new RgbImage(src.Width, src.Height);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                dst.SetPixel(x, y,
                    Quant(src.R[y, x], shift, levels),
                    Quant(src.G[y, x], shift, levels),
                    Quant(src.B[y, x], shift, levels));
        return dst;
    }

    private static int Quant(byte v, int shift, int levels)
    {
        int q = v >> shift;                       // 0 .. levels-1
        return q * 255 / (levels - 1);            // tekrar 0..255
    }

    // ------------------------------------------------- Slayt 71 (hazır kodlar)
    public static List<ImageResult> Slayt71(RgbImage input)
    {
        using var source = input.ToBitmap();
        var list = new List<ImageResult>();
        foreach (int n in new[] { 256, 64, 16, 4, 2 })
        {
            // Slayttaki kod: Bitmap bmp = new Bitmap(picturebox_Gelen.Image, n, n);
            var bmp = new Bitmap(source, n, n);
            list.Add(new ImageResult($"new Bitmap(resim, {n}, {n})", bmp));
        }
        return list;
    }
}
