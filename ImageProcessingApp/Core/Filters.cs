namespace ImageProcessingApp.Core;

public enum FilterKind
{
    None,
    Mean,           // Ortalama
    Median,         // Orta değer
    Gauss,
    Mode,           // En çok tekrar eden renk (Hafta 5 Ödev 7)
    Pyramid,        // Piramit çekirdek (Hafta 5 Ödev 8)
    Conservative,   // Konservatif yumuşatma (Hafta 5 Ödev 2)
    Kuwahara,       // Kenar koruyan yumuşatma (Hafta 5 Ödev 2)
    FrostedGlass,   // Buzlu cam (Hafta 5 Ödev 3)
    SharpenMean,    // Netleştirme: orijinal + (orijinal - mean)
    SharpenMedian,  // Netleştirme: orijinal + (orijinal - median)
    SharpenGauss,   // Netleştirme: orijinal + (orijinal - gauss)
    SharpenLaplace, // Kenar bulma (Laplace) ile netleştirme
    SharpenMatrix,  // Netleştirme matrisi (çekirdek)
}

/// <summary>
/// Komşuluk (çekirdek / matris) filtreleri. Hepsi piksel döngüleriyle el ile yazılmıştır.
/// 'area' verilirse sadece o dikdörtgen hesaplanır ve o boyutta resim döner (fırça aracı için).
/// Kenarlarda resim dışına taşan komşular en yakın kenar pikseli ile tamamlanır.
/// </summary>
public static class Filters
{
    public static string Name(FilterKind k) => k switch
    {
        FilterKind.None => "Yok",
        FilterKind.Mean => "Ortalama (Mean)",
        FilterKind.Median => "Orta değer (Median)",
        FilterKind.Gauss => "Gauss",
        FilterKind.Mode => "En çok tekrar eden (Mod)",
        FilterKind.Pyramid => "Piramit çekirdek",
        FilterKind.Conservative => "Konservatif yumuşatma",
        FilterKind.Kuwahara => "Kuwahara",
        FilterKind.FrostedGlass => "Buzlu cam",
        FilterKind.SharpenMean => "Netleştir (Mean ile)",
        FilterKind.SharpenMedian => "Netleştir (Median ile)",
        FilterKind.SharpenGauss => "Netleştir (Gauss ile)",
        FilterKind.SharpenLaplace => "Netleştir (Kenar bulma / Laplace)",
        FilterKind.SharpenMatrix => "Netleştir (Matris)",
        _ => k.ToString(),
    };

    public static bool IsSharpen(FilterKind k) => k >= FilterKind.SharpenMean;

    /// <summary>Seçilen filtreyi uygular. n: matris boyutu (tek sayı).</summary>
    public static RgbImage Apply(FilterKind kind, RgbImage src, int n, Rectangle? area = null, double amount = 1.0)
    {
        var a = area ?? new Rectangle(0, 0, src.Width, src.Height);
        a.Intersect(new Rectangle(0, 0, src.Width, src.Height));
        n = Math.Max(1, n | 1);   // tek sayı yap
        return kind switch
        {
            FilterKind.Mean => Convolve(src, MeanKernel(n), a),
            FilterKind.Gauss => Convolve(src, GaussKernel(n, DefaultSigma(n)), a),
            FilterKind.Pyramid => Convolve(src, PyramidKernel(n), a),
            FilterKind.Median => Median(src, n, a),
            FilterKind.Mode => Mode(src, n, a),
            FilterKind.Conservative => Conservative(src, n, a),
            FilterKind.Kuwahara => Kuwahara(src, n, a),
            FilterKind.FrostedGlass => FrostedGlass(src, n, a),
            FilterKind.SharpenMean or FilterKind.SharpenMedian or FilterKind.SharpenGauss or
            FilterKind.SharpenLaplace or FilterKind.SharpenMatrix
                => ToImage(SharpenRaw(kind, src, n, a, amount), NormalizeMode.Clamp, src),
            _ => Crop(src, a),
        };
    }

    // ------------------------------------------------------------ Çekirdekler
    public static double[,] MeanKernel(int n)
    {
        var k = new double[n, n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) k[y, x] = 1;
        return k;
    }

    /// <summary>Matris boyutuna göre varsayılan standart sapma: σ = 0.3·((n-1)/2 - 1) + 0.8</summary>
    public static double DefaultSigma(int n) => 0.3 * ((n - 1) * 0.5 - 1) + 0.8;

    /// <summary>Gauss çekirdeği: G(x, y) = e^(-(x² + y²) / (2σ²)) — tepe (çan) şeklinde.</summary>
    public static double[,] GaussKernel(int n, double sigma)
    {
        var k = new double[n, n];
        int r = n / 2;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                k[y + r, x + r] = Math.Exp(-(x * x + y * y) / (2 * sigma * sigma));
        return k;
    }

    /// <summary>
    /// Piramit çekirdeği: iç içe halkalar aynı değeri alır ve değerler doğrusal artar.
    /// 7x7 için en dış halka 1, sonra 3, 5, merkez 7: değer = 2·(r - halka) + 1, halka = max(|x|, |y|).
    /// </summary>
    public static double[,] PyramidKernel(int n)
    {
        var k = new double[n, n];
        int r = n / 2;
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                k[y + r, x + r] = 2 * (r - Math.Max(Math.Abs(x), Math.Abs(y))) + 1;
        return k;
    }

    /// <summary>Çekirdekle evrişim; ağırlıklar toplamına bölünür (normalize).</summary>
    public static RgbImage Convolve(RgbImage src, double[,] k, Rectangle a)
    {
        int n = k.GetLength(0), r = n / 2;
        double sum = 0;
        foreach (double v in k) sum += v;
        var dst = new RgbImage(a.Width, a.Height);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                int cx = a.X + x, cy = a.Y + y;
                double sr = 0, sg = 0, sb = 0;
                for (int j = -r; j <= r; j++)
                {
                    int yy = Math.Clamp(cy + j, 0, src.Height - 1);
                    for (int i = -r; i <= r; i++)
                    {
                        int xx = Math.Clamp(cx + i, 0, src.Width - 1);
                        double w = k[j + r, i + r];
                        sr += w * src.R[yy, xx]; sg += w * src.G[yy, xx]; sb += w * src.B[yy, xx];
                    }
                }
                dst.SetPixel(x, y, (int)Math.Round(sr / sum), (int)Math.Round(sg / sum), (int)Math.Round(sb / sum));
            }
        return dst;
    }

    // ------------------------------------------------------------ Sıralama tabanlı filtreler
    /// <summary>Orta değer: komşuların her kanalı ayrı sıralanır, ortadaki değer alınır.</summary>
    public static RgbImage Median(RgbImage src, int n, Rectangle a)
    {
        int r = n / 2, count = n * n;
        var dst = new RgbImage(a.Width, a.Height);
        var vr = new byte[count]; var vg = new byte[count]; var vb = new byte[count];
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                int c = 0;
                for (int j = -r; j <= r; j++)
                {
                    int yy = Math.Clamp(a.Y + y + j, 0, src.Height - 1);
                    for (int i = -r; i <= r; i++)
                    {
                        int xx = Math.Clamp(a.X + x + i, 0, src.Width - 1);
                        vr[c] = src.R[yy, xx]; vg[c] = src.G[yy, xx]; vb[c] = src.B[yy, xx]; c++;
                    }
                }
                Array.Sort(vr); Array.Sort(vg); Array.Sort(vb);
                dst.SetPixel(x, y, vr[count / 2], vg[count / 2], vb[count / 2]);
            }
        return dst;
    }

    /// <summary>
    /// En çok tekrar eden renk (mod): pencere içindeki piksellerin gri değerleri sayılır,
    /// en çok tekrar eden gri değere sahip pikselin rengi atanır (eşitlikte merkeze en yakın gri seçilir).
    /// </summary>
    public static RgbImage Mode(RgbImage src, int n, Rectangle a)
    {
        int r = n / 2;
        var dst = new RgbImage(a.Width, a.Height);
        var counts = new int[256];
        var firstX = new int[256]; var firstY = new int[256];
        var used = new List<int>(n * n);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                used.Clear();
                for (int j = -r; j <= r; j++)
                {
                    int yy = Math.Clamp(a.Y + y + j, 0, src.Height - 1);
                    for (int i = -r; i <= r; i++)
                    {
                        int xx = Math.Clamp(a.X + x + i, 0, src.Width - 1);
                        int g = Ops.GrayValue(src.R[yy, xx], src.G[yy, xx], src.B[yy, xx]);
                        if (counts[g]++ == 0) { used.Add(g); firstX[g] = xx; firstY[g] = yy; }
                    }
                }
                int cy0 = a.Y + y, cx0 = a.X + x;
                int center = Ops.GrayValue(src.R[cy0, cx0], src.G[cy0, cx0], src.B[cy0, cx0]);
                int best = used[0];
                foreach (int g in used)
                    if (counts[g] > counts[best] || (counts[g] == counts[best] && Math.Abs(g - center) < Math.Abs(best - center)))
                        best = g;
                dst.SetPixel(x, y, src.R[firstY[best], firstX[best]], src.G[firstY[best], firstX[best]], src.B[firstY[best], firstX[best]]);
                foreach (int g in used) counts[g] = 0;
            }
        return dst;
    }

    /// <summary>
    /// Konservatif yumuşatma: merkez piksel, komşularının (merkez hariç) en küçüğü ile en büyüğü
    /// arasındaysa değişmez; dışındaysa (tuz-biber gibi) en yakın sınıra çekilir.
    /// </summary>
    public static RgbImage Conservative(RgbImage src, int n, Rectangle a)
    {
        int r = n / 2;
        var dst = new RgbImage(a.Width, a.Height);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                int cx = a.X + x, cy = a.Y + y;
                int minR = 255, maxR = 0, minG = 255, maxG = 0, minB = 255, maxB = 0;
                for (int j = -r; j <= r; j++)
                    for (int i = -r; i <= r; i++)
                    {
                        if (i == 0 && j == 0) continue;
                        int yy = Math.Clamp(cy + j, 0, src.Height - 1), xx = Math.Clamp(cx + i, 0, src.Width - 1);
                        minR = Math.Min(minR, src.R[yy, xx]); maxR = Math.Max(maxR, src.R[yy, xx]);
                        minG = Math.Min(minG, src.G[yy, xx]); maxG = Math.Max(maxG, src.G[yy, xx]);
                        minB = Math.Min(minB, src.B[yy, xx]); maxB = Math.Max(maxB, src.B[yy, xx]);
                    }
                dst.SetPixel(x, y,
                    Math.Clamp((int)src.R[cy, cx], minR, maxR),
                    Math.Clamp((int)src.G[cy, cx], minG, maxG),
                    Math.Clamp((int)src.B[cy, cx], minB, maxB));
            }
        return dst;
    }

    /// <summary>
    /// Kuwahara: pencere 4 çeyreğe bölünür; gri değerlerinin varyansı en küçük olan çeyreğin
    /// ortalaması alınır. Düz bölgeler yumuşar, kenarlar korunur.
    /// </summary>
    public static RgbImage Kuwahara(RgbImage src, int n, Rectangle a)
    {
        int r = n / 2;
        var dst = new RgbImage(a.Width, a.Height);
        int[] qx = { -r, 0, -r, 0 }, qy = { -r, -r, 0, 0 };
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                int cx = a.X + x, cy = a.Y + y;
                double bestVar = double.MaxValue; int br = 0, bg = 0, bb = 0;
                for (int q = 0; q < 4; q++)
                {
                    double sum = 0, sum2 = 0; int sr = 0, sg = 0, sb = 0, c = 0;
                    for (int j = 0; j <= r; j++)
                        for (int i = 0; i <= r; i++)
                        {
                            int yy = Math.Clamp(cy + qy[q] + j, 0, src.Height - 1), xx = Math.Clamp(cx + qx[q] + i, 0, src.Width - 1);
                            int g = Ops.GrayValue(src.R[yy, xx], src.G[yy, xx], src.B[yy, xx]);
                            sum += g; sum2 += g * g;
                            sr += src.R[yy, xx]; sg += src.G[yy, xx]; sb += src.B[yy, xx]; c++;
                        }
                    double mean = sum / c, v = sum2 / c - mean * mean;
                    if (v < bestVar) { bestVar = v; br = sr / c; bg = sg / c; bb = sb / c; }
                }
                dst.SetPixel(x, y, br, bg, bb);
            }
        return dst;
    }

    /// <summary>
    /// Buzlu cam: her piksel, n/2 yarıçap içinden rastgele seçilen bir komşunun rengini alır,
    /// sonra 3x3 ortalama ile yumuşatılır. (Rastgelelik konuma bağlıdır, sonuç her seferinde aynıdır.)
    /// </summary>
    public static RgbImage FrostedGlass(RgbImage src, int n, Rectangle a)
    {
        int r = Math.Max(1, n / 2);
        var tmp = new RgbImage(src.Width, src.Height);
        int x0 = Math.Max(0, a.X - 1), y0 = Math.Max(0, a.Y - 1);
        int x1 = Math.Min(src.Width - 1, a.Right), y1 = Math.Min(src.Height - 1, a.Bottom);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                int dx = (int)(h % (uint)(2 * r + 1)) - r;
                int dy = (int)((h >> 8) % (uint)(2 * r + 1)) - r;
                int sx = Math.Clamp(x + dx, 0, src.Width - 1), sy = Math.Clamp(y + dy, 0, src.Height - 1);
                tmp.SetPixel(x, y, src.R[sy, sx], src.G[sy, sx], src.B[sy, sx]);
            }
        return Convolve(tmp, MeanKernel(3), a);
    }

    // ------------------------------------------------------------ Netleştirme
    public enum NormalizeMode
    {
        /// <summary>0'ın altı 0, 255'in üstü 255 yapılır.</summary>
        Clamp,
        /// <summary>Sonucun en küçük ve en büyük değeri 0..255 arasına ölçeklenir.</summary>
        To0255,
        /// <summary>Sonuç, orijinal resmin en küçük ve en büyük değeri arasına ölçeklenir (ör. 30..230).</summary>
        ToSourceRange,
    }

    /// <summary>
    /// Netleştirme sonucunu sınırlanmamış (double) olarak hesaplar; böylece 0..255 dışına taşan
    /// değerler normalizasyon için kaybolmaz. Dönüş: [kanal][y, x]
    /// - Mean/Median/Gauss: sonuç = orijinal + amount · (orijinal - bulanık)  (bulanık maske ile netleştirme)
    /// - Laplace (kenar bulma): kenar = 4·merkez - 4 komşu; sonuç = orijinal + amount · kenar
    /// - Matris: [0 -1 0; -1 5 -1; 0 -1 0] çekirdeği ile evrişim
    /// </summary>
    public static double[][,] SharpenRaw(FilterKind kind, RgbImage src, int n, Rectangle a, double amount = 1.0)
    {
        var res = new[] { new double[a.Height, a.Width], new double[a.Height, a.Width], new double[a.Height, a.Width] };
        var o = Crop(src, a);
        if (kind is FilterKind.SharpenLaplace or FilterKind.SharpenMatrix)
        {
            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++)
                {
                    int cx = a.X + x, cy = a.Y + y;
                    int xl = Math.Max(0, cx - 1), xr = Math.Min(src.Width - 1, cx + 1);
                    int yu = Math.Max(0, cy - 1), yd = Math.Min(src.Height - 1, cy + 1);
                    for (int ch = 0; ch < 3; ch++)
                    {
                        var p = ch == 0 ? src.R : ch == 1 ? src.G : src.B;
                        double lap = 4.0 * p[cy, cx] - p[yu, cx] - p[yd, cx] - p[cy, xl] - p[cy, xr];
                        res[ch][y, x] = kind == FilterKind.SharpenMatrix
                            ? 5.0 * p[cy, cx] - p[yu, cx] - p[yd, cx] - p[cy, xl] - p[cy, xr]
                            : p[cy, cx] + amount * lap;
                    }
                }
            return res;
        }
        var blurKind = kind switch { FilterKind.SharpenMedian => FilterKind.Median, FilterKind.SharpenGauss => FilterKind.Gauss, _ => FilterKind.Mean };
        var blur = Apply(blurKind, src, n, a);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                res[0][y, x] = o.R[y, x] + amount * (o.R[y, x] - blur.R[y, x]);
                res[1][y, x] = o.G[y, x] + amount * (o.G[y, x] - blur.G[y, x]);
                res[2][y, x] = o.B[y, x] + amount * (o.B[y, x] - blur.B[y, x]);
            }
        return res;
    }

    /// <summary>Sınırlanmamış sonuçları seçilen yöntemle 0..255 resme çevirir.</summary>
    public static RgbImage ToImage(double[][,] p, NormalizeMode mode, RgbImage source)
    {
        int h = p[0].GetLength(0), w = p[0].GetLength(1);
        double min = double.MaxValue, max = double.MinValue;
        foreach (var ch in p) foreach (double v in ch) { if (v < min) min = v; if (v > max) max = v; }

        double lo = 0, hi = 255;
        if (mode == NormalizeMode.ToSourceRange)
        {
            int smin = 255, smax = 0;
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                {
                    smin = Math.Min(smin, Math.Min(source.R[y, x], Math.Min(source.G[y, x], source.B[y, x])));
                    smax = Math.Max(smax, Math.Max(source.R[y, x], Math.Max(source.G[y, x], source.B[y, x])));
                }
            lo = smin; hi = smax;
        }
        var dst = new RgbImage(w, h);
        bool scale = mode != NormalizeMode.Clamp && max > min;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double r = p[0][y, x], g = p[1][y, x], b = p[2][y, x];
                if (scale)
                {
                    r = lo + (r - min) * (hi - lo) / (max - min);
                    g = lo + (g - min) * (hi - lo) / (max - min);
                    b = lo + (b - min) * (hi - lo) / (max - min);
                }
                dst.SetPixel(x, y, (int)Math.Round(r), (int)Math.Round(g), (int)Math.Round(b));
            }
        return dst;
    }

    // ------------------------------------------------------------ Yardımcılar
    public static RgbImage Crop(RgbImage src, Rectangle a)
    {
        var dst = new RgbImage(a.Width, a.Height);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
                dst.SetPixel(x, y, src.R[a.Y + y, a.X + x], src.G[a.Y + y, a.X + x], src.B[a.Y + y, a.X + x]);
        return dst;
    }

    /// <summary>Tuz-biber gürültüsü: piksellerin %oran'ı rastgele siyah ya da beyaz yapılır.</summary>
    public static RgbImage SaltPepper(RgbImage src, double ratio, int seed = 1)
    {
        var rnd = new Random(seed);
        var dst = src.Clone();
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                if (rnd.NextDouble() < ratio) dst.SetGray(x, y, rnd.Next(2) * 255);
        return dst;
    }

    /// <summary>İki resim arasındaki benzerlik (PSNR, dB). Büyük değer = orijinale daha yakın.</summary>
    public static double Psnr(RgbImage a, RgbImage b)
    {
        double mse = 0;
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
            {
                double dr = a.R[y, x] - b.R[y, x], dg = a.G[y, x] - b.G[y, x], db = a.B[y, x] - b.B[y, x];
                mse += dr * dr + dg * dg + db * db;
            }
        mse /= 3.0 * a.Width * a.Height;
        return mse == 0 ? 99 : 10 * Math.Log10(255.0 * 255.0 / mse);
    }

    /// <summary>Çekirdeği görmek için büyütülmüş gri resim (her hücre cell x cell piksel).</summary>
    public static RgbImage KernelImage(double[,] k, int cell = 24)
    {
        int n = k.GetLength(0);
        double max = 0;
        foreach (double v in k) max = Math.Max(max, v);
        var img = new RgbImage(n * cell, n * cell);
        for (int y = 0; y < n * cell; y++)
            for (int x = 0; x < n * cell; x++)
            {
                bool grid = x % cell == 0 || y % cell == 0;
                img.SetGray(x, y, grid ? 80 : (int)(k[y / cell, x / cell] / max * 255));
            }
        return img;
    }
}
