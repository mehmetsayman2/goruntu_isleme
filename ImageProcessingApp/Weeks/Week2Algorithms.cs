using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>Renklendirme için kullanıcının verdiği renkli nokta.</summary>
public readonly record struct ColorSeed(int X, int Y, byte R, byte G, byte B);

/// <summary>
/// Hafta 2 ödevlerinin algoritmaları. Arayüzden bağımsızdır; pencereler bu fonksiyonları çağırır.
/// </summary>
public static class Week2Algorithms
{
    // ------------------------------------------------------------ Ödev 1: Parlaklık
    /// <summary>Her kanala b ekler: yeni = eski + b (0..255 arasına sıkıştırılır).</summary>
    public static RgbImage Brightness(RgbImage src, int b)
    {
        var lut = new byte[256];
        for (int v = 0; v < 256; v++) lut[v] = RgbImage.Clamp(v + b);
        return Ops.ApplyLut(src, lut);
    }

    // ------------------------------------------------------------ Ödev 2: Eşikleme
    /// <summary>Gri değeri [lo, hi] aralığındaysa aynen gösterir, değilse siyah yapar.</summary>
    public static RgbImage GrayThreshold(RgbImage gray, int lo, int hi)
    {
        if (lo > hi) (lo, hi) = (hi, lo);
        var dst = new RgbImage(gray.Width, gray.Height);
        for (int y = 0; y < gray.Height; y++)
            for (int x = 0; x < gray.Width; x++)
            {
                int v = gray.R[y, x];
                dst.SetGray(x, y, v >= lo && v <= hi ? v : 0);
            }
        return dst;
    }

    /// <summary>Her kanal kendi aralığındaysa kendi değeriyle, değilse 0 olarak gösterilir.</summary>
    public static RgbImage ColorThreshold(RgbImage src, int rLo, int rHi, int gLo, int gHi, int bLo, int bHi)
        => Ops.ApplyLut(src, BandLut(rLo, rHi), BandLut(gLo, gHi), BandLut(bLo, bHi));

    private static byte[] BandLut(int lo, int hi)
    {
        if (lo > hi) (lo, hi) = (hi, lo);
        var lut = new byte[256];
        for (int v = 0; v < 256; v++) lut[v] = (byte)(v >= lo && v <= hi ? v : 0);
        return lut;
    }

    // ------------------------------------------------------------ Ödev 3: Histogram ile sıkıştırma
    /// <summary>
    /// 0..255 aralığını lo..hi aralığına ölçekler: yeni = lo + eski * (hi - lo) / 255.
    /// Tek sürgüde lo = 0 olur; örneğin hi = 180 ise 255 → 180 olur.
    /// </summary>
    public static byte[] CompressLut(int lo, int hi)
    {
        var lut = new byte[256];
        for (int v = 0; v < 256; v++) lut[v] = RgbImage.Clamp(lo + v * (hi - lo) / 255.0);
        return lut;
    }

    // ------------------------------------------------------------ Ödev 4-5: Kontrast germe
    /// <summary>
    /// [x1, x2] aralığını [y1, y2] aralığına doğrusal olarak çeker (varsayılan y1 = 0, y2 = 255).
    /// x1'den küçükler y1'e, x2'den büyükler y2'ye sabitlenir.
    /// </summary>
    public static byte[] StretchLut(int x1, int x2, int y1 = 0, int y2 = 255)
    {
        if (x1 > x2) (x1, x2) = (x2, x1);
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            if (v <= x1) lut[v] = RgbImage.Clamp(y1);
            else if (v >= x2) lut[v] = RgbImage.Clamp(y2);
            else lut[v] = RgbImage.Clamp(y1 + (double)(v - x1) * (y2 - y1) / (x2 - x1));
        }
        return lut;
    }

    /// <summary>
    /// Ders notlarındaki hazır kontrast formülü:
    /// F = 259 (C + 255) / (255 (259 - C)),  yeni = F (eski - 128) + 128.   C: -255 .. 255
    /// </summary>
    public static byte[] ContrastFormulaLut(int c)
    {
        double f = 259.0 * (c + 255) / (255.0 * (259 - c));
        var lut = new byte[256];
        for (int v = 0; v < 256; v++) lut[v] = RgbImage.Clamp(f * (v - 128) + 128);
        return lut;
    }

    /// <summary>
    /// Histogramın iki ucundan toplam piksellerin 'oran' kadarını atarak alt ve üst sınırı bulur.
    /// (Otomatik sınır bulmak için.)
    /// </summary>
    public static (int Lo, int Hi) PercentileRange(int[] hist, double ratio)
    {
        long total = 0;
        foreach (int c in hist) total += c;
        long limit = (long)(total * ratio);
        int lo = 0, hi = 255;
        long sum = 0;
        for (int v = 0; v < 256; v++) { sum += hist[v]; if (sum > limit) { lo = v; break; } }
        sum = 0;
        for (int v = 255; v >= 0; v--) { sum += hist[v]; if (sum > limit) { hi = v; break; } }
        if (hi <= lo) hi = Math.Min(255, lo + 1);
        return (lo, hi);
    }

    // ------------------------------------------------------------ Ödev 6: Poligon içi
    /// <summary>
    /// Işın atma (ray casting) yöntemi: noktadan sağa doğru yatay bir ışın gönderilir ve
    /// poligonun kenarlarını kaç kez kestiği sayılır. Tek sayıda kesişme varsa nokta içeridedir.
    /// </summary>
    public static bool PointInPolygon(IList<PointF> poly, double px, double py)
    {
        bool inside = false;
        int n = poly.Count;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            double xi = poly[i].X, yi = poly[i].Y, xj = poly[j].X, yj = poly[j].Y;
            // Kenar, noktanın yatay çizgisini kesiyor mu? (bir uç üstte, diğeri altta)
            if ((yi > py) != (yj > py))
            {
                // Kesişme noktasının x koordinatı (doğru denklemi ile)
                double xCross = xi + (py - yi) * (xj - xi) / (yj - yi);
                if (px < xCross) inside = !inside;   // kesişme noktanın sağındaysa say
            }
        }
        return inside;
    }

    /// <summary>Her pikselin poligonun içinde olup olmadığını gösteren maske.</summary>
    public static bool[,] PolygonMask(IList<PointF> poly, int width, int height)
    {
        var mask = new bool[height, width];
        if (poly.Count < 3) return mask;
        // Sadece poligonu çevreleyen dikdörtgeni tara
        float minX = poly.Min(p => p.X), maxX = poly.Max(p => p.X);
        float minY = poly.Min(p => p.Y), maxY = poly.Max(p => p.Y);
        int x0 = Math.Max(0, (int)minX), x1 = Math.Min(width - 1, (int)Math.Ceiling(maxX));
        int y0 = Math.Max(0, (int)minY), y1 = Math.Min(height - 1, (int)Math.Ceiling(maxY));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                mask[y, x] = PointInPolygon(poly, x + 0.5, y + 0.5);   // piksel merkezi
        return mask;
    }

    /// <summary>Maskedeki piksellerin gri histogramı.</summary>
    public static int[] MaskedGrayHistogram(RgbImage img, bool[,] mask)
    {
        var h = new int[256];
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
                if (mask[y, x]) h[Ops.GrayValue(img.R[y, x], img.G[y, x], img.B[y, x])]++;
        return h;
    }

    /// <summary>
    /// Sadece maske içindeki piksellere sırasıyla: histogram germe (stretch != null ise),
    /// kontrast formülü, parlaklık ve R, G, B kaydırması uygular.
    /// </summary>
    public static RgbImage AdjustRegion(RgbImage src, bool[,] mask, byte[] stretch, int contrast,
                                        int brightness, int dr, int dg, int db)
    {
        var contrastLut = ContrastFormulaLut(contrast);
        var dst = src.Clone();
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
            {
                if (!mask[y, x]) continue;
                int r = src.R[y, x], g = src.G[y, x], b = src.B[y, x];
                if (stretch != null) { r = stretch[r]; g = stretch[g]; b = stretch[b]; }
                r = contrastLut[r]; g = contrastLut[g]; b = contrastLut[b];
                dst.SetPixel(x, y, r + brightness + dr, g + brightness + dg, b + brightness + db);
            }
        return dst;
    }

    // ------------------------------------------------------------ Ödev 8: Renklendirme
    /// <summary>
    /// Siyah beyaz resmi kullanıcının verdiği renkli noktalardan yola çıkarak renklendirir.
    /// Her piksel kendi parlaklığını (Y) korur. Rengi (Cb, Cr) ise tüm noktaların ağırlıklı
    /// ortalamasıdır. Ağırlık, noktaya olan uzaklık ve gri değer benzerliği ile belirlenir:
    ///   w = 1 / ( (d / köşegen)² + k · (Δgri / 255)² + ε ) ^ (p / 2)
    /// Yakın ve aynı griye sahip noktalar rengi daha çok etkiler.
    /// </summary>
    public static RgbImage Colorize(RgbImage gray, IList<ColorSeed> seeds, double grayWeight, double power)
    {
        var dst = new RgbImage(gray.Width, gray.Height);
        int n = seeds.Count;
        if (n == 0) return gray.Clone();

        var cb = new double[n];
        var cr = new double[n];
        var sg = new double[n];
        for (int i = 0; i < n; i++)
        {
            var s = seeds[i];
            (_, cb[i], cr[i]) = ColorSpace.RgbToYCbCr(s.R, s.G, s.B);
            sg[i] = gray.R[s.Y, s.X];
        }

        double diag2 = (double)gray.Width * gray.Width + (double)gray.Height * gray.Height;
        var w = new double[n];
        for (int y = 0; y < gray.Height; y++)
            for (int x = 0; x < gray.Width; x++)
            {
                double yv = gray.R[y, x];
                double sum = 0, sumCb = 0, sumCr = 0;
                for (int i = 0; i < n; i++)
                {
                    double dx = x - seeds[i].X, dy = y - seeds[i].Y;
                    double dg = (yv - sg[i]) / 255.0;
                    double dist = (dx * dx + dy * dy) / diag2 + grayWeight * dg * dg + 1e-6;
                    double wi = Math.Pow(dist, -power / 2);
                    sum += wi; sumCb += wi * cb[i]; sumCr += wi * cr[i];
                }
                var (r, g, b) = ColorSpace.YCbCrToRgb(yv, sumCb / sum, sumCr / sum);
                dst.R[y, x] = r; dst.G[y, x] = g; dst.B[y, x] = b;
            }
        return dst;
    }

    // ------------------------------------------------------------ Ödev 9: Gece görüş
    /// <summary>
    /// Gece görüş dönüşüm tablosu:
    ///  1) [lo, hi] aralığı 0..255'e gerilir (kontrast).
    ///  2) Histogramın ortasındaki bir nokta kaydırılır: midIn değeri midOut değerine taşınır.
    ///     midOut > midIn ise koyu renkler açılır, açık renkler birbirine yaklaşır.
    /// </summary>
    public static byte[] NightLut(int lo, int hi, int midIn, int midOut)
    {
        var stretch = StretchLut(lo, hi);
        midIn = Math.Clamp(midIn, 1, 254);
        midOut = Math.Clamp(midOut, 1, 254);
        var lut = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            double s = stretch[v];
            double o = s <= midIn
                ? s * midOut / midIn                                       // alt parça
                : midOut + (s - midIn) * (255.0 - midOut) / (255 - midIn);  // üst parça
            lut[v] = RgbImage.Clamp(o);
        }
        return lut;
    }

    /// <summary>
    /// Gece görüş: LUT uygulanır, isteğe bağlı olarak bir bölgede ışık artırılır
    /// ve yeşil gece görüş tonu verilir.
    /// </summary>
    public static RgbImage NightVision(RgbImage src, byte[] lut, Point? lightCenter, int lightRadius,
                                       int lightAmountPercent, bool greenTone)
    {
        var dst = Ops.ApplyLut(src, lut);
        if (lightCenter is Point c && lightRadius > 0 && lightAmountPercent > 0)
        {
            double amount = lightAmountPercent / 100.0;
            int x0 = Math.Max(0, c.X - lightRadius), x1 = Math.Min(src.Width - 1, c.X + lightRadius);
            int y0 = Math.Max(0, c.Y - lightRadius), y1 = Math.Min(src.Height - 1, c.Y + lightRadius);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    double d = Math.Sqrt((x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y)) / lightRadius;
                    if (d >= 1) continue;
                    double fall = Math.Cos(d * Math.PI / 2);          // merkezde 1, kenarda 0
                    double gain = 1 + amount * fall * fall;
                    dst.SetPixel(x, y, (int)(dst.R[y, x] * gain), (int)(dst.G[y, x] * gain), (int)(dst.B[y, x] * gain));
                }
        }
        if (greenTone)
        {
            for (int y = 0; y < dst.Height; y++)
                for (int x = 0; x < dst.Width; x++)
                {
                    int g = Ops.GrayValue(dst.R[y, x], dst.G[y, x], dst.B[y, x]);
                    dst.SetPixel(x, y, g / 5, g, g / 5);
                }
        }
        return dst;
    }

    // ------------------------------------------------------------ Ödev 10: Renk paleti
    /// <summary>
    /// 16.777.216 rengin hepsini içeren 4096 x 4096 resim. Her mavi değeri (0..255) için
    /// 256 x 256'lık bir karede R yatayda, G dikeyde değişir; 256 kare 16 x 16 dizilir.
    /// </summary>
    public static RgbImage AllColors()
    {
        var img = new RgbImage(4096, 4096);
        for (int b = 0; b < 256; b++)
        {
            int ox = (b % 16) * 256, oy = (b / 16) * 256;
            for (int g = 0; g < 256; g++)
                for (int r = 0; r < 256; r++)
                {
                    img.R[oy + g, ox + r] = (byte)r;
                    img.G[oy + g, ox + r] = (byte)g;
                    img.B[oy + g, ox + r] = (byte)b;
                }
        }
        return img;
    }

    /// <summary>Renk seçim alanı: yatayda ton (0..360), dikeyde doygunluk (1 → 0), açıklık 0.5.</summary>
    public static RgbImage HueSaturationField(int width, int height)
    {
        var img = new RgbImage(width, height);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var (r, g, b) = ColorSpace.HslToRgb(360.0 * x / width, 1 - (double)y / (height - 1), 0.5);
                img.SetPixel(x, y, r, g, b);
            }
        return img;
    }

    /// <summary>Seçilen rengin açıktan koyuya tonları (yukarıda L = 1, aşağıda L = 0).</summary>
    public static RgbImage LightnessStrip(double hue, double sat, int width, int height)
    {
        var img = new RgbImage(width, height);
        for (int y = 0; y < height; y++)
        {
            var (r, g, b) = ColorSpace.HslToRgb(hue, sat, 1 - (double)y / (height - 1));
            for (int x = 0; x < width; x++) img.SetPixel(x, y, r, g, b);
        }
        return img;
    }
}
