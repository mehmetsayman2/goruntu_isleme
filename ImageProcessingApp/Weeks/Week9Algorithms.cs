using System.Numerics;
using ImageProcessingApp.Core;
using M8 = ImageProcessingApp.Weeks.Week8Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Sınırı (0-255) aşan değerler için yapılacak işlem (W9 notları a-e).</summary>
public enum Overflow
{
    /// <summary>0'ın altı 0, 255'in üstü 255.</summary>
    Clamp,
    /// <summary>Başa sarma: -30 → 225, 280 → 25 (notlardaki gibi 255'e göre mod).</summary>
    Wrap,
    /// <summary>Negatif değerlerin mutlak değeri (üstü yine 255).</summary>
    Abs,
    /// <summary>En küçük → 0, en büyük → 255 (tüm kanallar aynı oranla).</summary>
    Normalize,
}

/// <summary>Hafta 9: aritmetik operatörler (toplama, çıkarma, çarpma, bölme, harmanlama) ve uygulamaları.</summary>
public static class Week9Algorithms
{
    // ------------------------------------------------------------ Kanal düzlemleri (sınırsız değerler)
    /// <summary>R, G, B kanalları double dizi olarak (işlem sırasında 0-255 dışına çıkabilir).</summary>
    public sealed class Planes
    {
        public double[][,] C { get; } = new double[3][,];
        public int Width { get; }
        public int Height { get; }

        public Planes(int w, int h)
        {
            Width = w; Height = h;
            for (int i = 0; i < 3; i++) C[i] = new double[h, w];
        }

        public static Planes From(RgbImage img)
        {
            var p = new Planes(img.Width, img.Height);
            var src = new[] { img.R, img.G, img.B };
            for (int c = 0; c < 3; c++)
                for (int y = 0; y < img.Height; y++)
                    for (int x = 0; x < img.Width; x++) p.C[c][y, x] = src[c][y, x];
            return p;
        }

        public (double Min, double Max) Range()
        {
            double min = double.MaxValue, max = double.MinValue;
            foreach (var ch in C) foreach (double v in ch) { if (v < min) min = v; if (v > max) max = v; }
            return (min, max);
        }

        public RgbImage ToImage(Overflow o = Overflow.Clamp)
        {
            var img = new RgbImage(Width, Height);
            var dst = new[] { img.R, img.G, img.B };
            var (min, max) = Range();
            double scale = max > min ? 255.0 / (max - min) : 1;
            for (int c = 0; c < 3; c++)
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        double v = C[c][y, x];
                        dst[c][y, x] = o switch
                        {
                            Overflow.Wrap => (byte)Wrap((int)Math.Round(v)),
                            Overflow.Abs => RgbImage.Clamp(Math.Abs(v)),
                            Overflow.Normalize => RgbImage.Clamp((v - min) * scale),
                            _ => RgbImage.Clamp(v),
                        };
                    }
            return img;
        }
    }

    public static int Wrap(int v)
    {
        if (v < 0) { v = 255 + v; if (v < 0) v = ((v % 255) + 255) % 255; }
        else if (v > 255) v %= 255;
        return v;
    }

    /// <summary>İki resim farklı boyuttaysa ikincisi birincinin boyutuna getirilir.</summary>
    public static RgbImage Match(RgbImage b, RgbImage a)
        => b.Width == a.Width && b.Height == a.Height ? b : M8.ResizeBilinear(b, a.Width, a.Height);

    private static Planes Combine(RgbImage a, RgbImage b, Func<double, double, double> f)
    {
        b = Match(b, a);
        var pa = Planes.From(a); var pb = Planes.From(b);
        var o = new Planes(a.Width, a.Height);
        for (int c = 0; c < 3; c++)
            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++) o.C[c][y, x] = f(pa.C[c][y, x], pb.C[c][y, x]);
        return o;
    }

    private static Planes Map(RgbImage a, Func<double, double> f)
    {
        var p = Planes.From(a);
        for (int c = 0; c < 3; c++)
            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++) p.C[c][y, x] = f(p.C[c][y, x]);
        return p;
    }

    public static Planes Add(RgbImage a, RgbImage b) => Combine(a, b, (p, q) => p + q);
    public static Planes Subtract(RgbImage a, RgbImage b) => Combine(a, b, (p, q) => p - q);
    public static Planes Multiply(RgbImage a, RgbImage b) => Combine(a, b, (p, q) => p * q);
    public static Planes Divide(RgbImage a, RgbImage b) => Combine(a, b, (p, q) => p / Math.Max(1, q));
    public static Planes AddScaled(RgbImage a, double k1, RgbImage b, double k2) => Combine(a, b, (p, q) => k1 * p + k2 * q);
    /// <summary>Harmanlama: Q = X·P1 + (1 − X)·P2.</summary>
    public static Planes Blend(RgbImage a, RgbImage b, double x) => AddScaled(a, x, b, 1 - x);
    public static Planes AddConstant(RgbImage a, double c) => Map(a, p => p + c);
    public static Planes Scale(RgbImage a, double c) => Map(a, p => p * c);
    public static Planes DivideConstant(RgbImage a, double c) => Map(a, p => p / Math.Max(1e-9, c));

    // ------------------------------------------------------------ Ödev 1: gece görüşü
    /// <summary>
    /// Ödev 1b: Resimdeki en küçük renk değeri 'low' (ör. 100), en büyüğü 255 olacak şekilde doğrusal normalizasyon.
    /// Tüm kanallar aynı ofset ve ölçek ile gerilir (renk oranları korunur).
    /// P_out = (P_in − c)·(b − a)/(d − c) + a ; c,d = resmin uç değerleri, a = low, b = 255.
    /// </summary>
    public static RgbImage NormalizeRange(RgbImage img, int low, int high = 255, double clipPercent = 0)
    {
        double c, d;
        if (clipPercent > 0)
        {
            var hist = new long[256];
            foreach (var ch in new[] { img.R, img.G, img.B }) foreach (byte v in ch) hist[v]++;
            (c, d) = Percentiles(hist, clipPercent, 100 - clipPercent);
        }
        else
        {
            c = 255; d = 0;
            foreach (var ch in new[] { img.R, img.G, img.B }) foreach (byte v in ch) { if (v < c) c = v; if (v > d) d = v; }
        }
        double scale = d > c ? (high - low) / (d - c) : 0;
        var lut = new byte[256];
        for (int i = 0; i < 256; i++) lut[i] = RgbImage.Clamp((i - c) * scale + low);
        return Ops.ApplyLut(img, lut);
    }

    public static (double Low, double High) Percentiles(long[] hist, double pLow, double pHigh)
    {
        long total = hist.Sum(), acc = 0;
        int lo = 0, hi = 255;
        bool loSet = false;
        for (int i = 0; i < 256; i++)
        {
            acc += hist[i];
            if (!loSet && acc >= total * pLow / 100) { lo = i; loSet = true; }
            if (acc >= total * pHigh / 100) { hi = i; break; }
        }
        return (lo, Math.Max(lo + 1, hi));
    }

    // ------------------------------------------------------------ Yazı okuma (Ödev 2, 9, Araştırma 1)
    public static double[,] Gray(RgbImage img) => Week7Algorithms.Gray(img);

    public static RgbImage FromGray(double[,] g, bool normalize = false)
    {
        int h = g.GetLength(0), w = g.GetLength(1);
        double min = 0, max = 255;
        if (normalize) { min = double.MaxValue; max = double.MinValue; foreach (double v in g) { min = Math.Min(min, v); max = Math.Max(max, v); } }
        double s = max > min ? 255 / (max - min) : 1;
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o.SetGray(x, y, RgbImage.Clamp((g[y, x] - min) * s));
        return o;
    }

    /// <summary>Negatif: 255 − değer (her kanal).</summary>
    public static RgbImage Negative(RgbImage img)
    {
        var lut = new byte[256];
        for (int i = 0; i < 256; i++) lut[i] = (byte)(255 - i);
        return Ops.ApplyLut(img, lut);
    }

    /// <summary>Notlardaki gibi R kanalına (gri resimde hepsi aynı) göre eşikleme: R &gt; eşik ise beyaz.</summary>
    public static RgbImage Threshold(RgbImage img, int t)
    {
        var o = new RgbImage(img.Width, img.Height);
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
                o.SetGray(x, y, Ops.GrayValue(img.R[y, x], img.G[y, x], img.B[y, x]) > t ? 255 : 0);
        return o;
    }

    /// <summary>Gama düzeltme: çıkış = 255·(giriş/255)^γ. γ &lt; 1 koyu bölgeleri açar, γ &gt; 1 karartır.</summary>
    public static RgbImage Gamma(RgbImage img, double gamma)
    {
        var lut = new byte[256];
        for (int i = 0; i < 256; i++) lut[i] = RgbImage.Clamp(255 * Math.Pow(i / 255.0, gamma));
        return Ops.ApplyLut(img, lut);
    }

    /// <summary>Ayrılabilir en büyük (max) filtre: kare pencere (2r+1).</summary>
    public static double[,] MaxFilter(double[,] g, int r)
    {
        int h = g.GetLength(0), w = g.GetLength(1);
        var t = new double[h, w]; var o = new double[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double m = double.MinValue;
                for (int i = Math.Max(0, x - r); i <= Math.Min(w - 1, x + r); i++) m = Math.Max(m, g[y, i]);
                t[y, x] = m;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double m = double.MinValue;
                for (int j = Math.Max(0, y - r); j <= Math.Min(h - 1, y + r); j++) m = Math.Max(m, t[j, x]);
                o[y, x] = m;
            }
        return o;
    }

    /// <summary>Tümleşik (integral) resim ile hızlı kutu ortalaması (2r+1 pencere).</summary>
    public static double[,] BoxMean(double[,] g, int r)
    {
        int h = g.GetLength(0), w = g.GetLength(1);
        var s = new double[h + 1, w + 1];
        for (int y = 0; y < h; y++)
        {
            double row = 0;
            for (int x = 0; x < w; x++) { row += g[y, x]; s[y + 1, x + 1] = s[y, x + 1] + row; }
        }
        var o = new double[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = Math.Max(0, x - r), x1 = Math.Min(w - 1, x + r), y0 = Math.Max(0, y - r), y1 = Math.Min(h - 1, y + r);
                double sum = s[y1 + 1, x1 + 1] - s[y0, x1 + 1] - s[y1 + 1, x0] + s[y0, x0];
                o[y, x] = sum / ((x1 - x0 + 1) * (y1 - y0 + 1));
            }
        return o;
    }

    /// <summary>
    /// Boş sayfa resmi yoksa zemini tahmin eder: koyu yazılar en büyük (max) filtre ile silinir,
    /// sonra kutu ortalaması ile yumuşatılır. Böylece sadece gölge / ışık dağılımı kalır.
    /// </summary>
    public static double[,] EstimateBackground(double[,] g, int r) => BoxMean(MaxFilter(g, r), r);

    /// <summary>
    /// Bölme ile zemin düzeltme (flat-field): yazı / zemin · 255. Çıkarmadan farkı: koyu ve açık bölgelerde
    /// kontrast aynı orana gelir (çıkarmada koyu bölgede fark küçük kalır).
    /// </summary>
    public static double[,] DivideBackground(double[,] g, double[,] bg)
    {
        int h = g.GetLength(0), w = g.GetLength(1);
        var o = new double[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y, x] = Math.Min(255, 255 * g[y, x] / Math.Max(1, bg[y, x]));
        return o;
    }

    /// <summary>
    /// Uyarlamalı eşik: her piksel kendi çevresinin (2r+1) ortalaması ile karşılaştırılır.
    /// Değer, ortalamanın k oranından küçükse yazı (siyah). Gölgeli ve aydınlık bölgeler ayrı ayrı eşiklenir.
    /// </summary>
    public static RgbImage AdaptiveThreshold(double[,] g, int r, double k)
    {
        var mean = BoxMean(g, r);
        int h = g.GetLength(0), w = g.GetLength(1);
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o.SetGray(x, y, g[y, x] < mean[y, x] * k ? 0 : 255);
        return o;
    }

    public static double[,] AbsDiff(double[,] a, double[,] b)
    {
        int h = a.GetLength(0), w = a.GetLength(1);
        var o = new double[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y, x] = Math.Abs(a[y, x] - b[y, x]);
        return o;
    }

    // ------------------------------------------------------------ Ödev 3: harmanlama
    /// <summary>Tüm kanalların ortak ortalaması (R, G, B hepsi için tek sayı).</summary>
    public static double Mean(RgbImage img)
    {
        double s = 0;
        foreach (var ch in new[] { img.R, img.G, img.B }) foreach (byte v in ch) s += v;
        return s / (3.0 * img.Width * img.Height);
    }

    /// <summary>
    /// Ödev 3b otomatik ölçek: her resim toplamın yarısını (≈130) oluşturacak şekilde çarpılır:
    /// k1 = 130 / ortalama1, k2 = 130 / ortalama2. Koyu resim büyük, açık resim küçük katsayı alır.
    /// </summary>
    public static (double K1, double K2) AutoScales(RgbImage a, RgbImage b, double target = 130)
        => (target / Math.Max(1, Mean(a)), target / Math.Max(1, Mean(Match(b, a))));

    // ------------------------------------------------------------ Ödev 4 / 7: ışığı değişen ortamda ayırma
    /// <summary>Basit yöntem: |resim − arka plan| (gri) eşikten büyükse nesne.</summary>
    public static bool[,] DiffMask(double[,] g, double[,] bg, double thr)
    {
        int h = g.GetLength(0), w = g.GetLength(1);
        var m = new bool[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[y, x] = Math.Abs(g[y, x] - bg[y, x]) > thr;
        return m;
    }

    /// <summary>
    /// Işık değişimine dayanıklı ayırma:
    ///  1) Genel ışık oranı: kazanç = ortanca(resim / arka plan). Işık yarıya inerse kazanç ≈ 0.5 olur.
    ///  2) Arka plan bu kazançla çarpılır, böylece yeni ışığa uyar.
    ///  3) Bağıl fark |resim − kazanç·arka plan| / (kazanç·arka plan) kullanılır: koyu (gölgeli) ve aydınlık
    ///     bölgelerde aynı oranda değişim aynı değeri verir.
    ///  4) Eşik: bağıl fark &gt; oran. Sonra açma / kapama ve delik doldurma.
    /// </summary>
    public static bool[,] RobustMask(double[,] g, double[,] bg, double ratio, out double gain)
    {
        int h = g.GetLength(0), w = g.GetLength(1);
        var ratios = new List<double>(h * w / 16);
        for (int y = 0; y < h; y += 4) for (int x = 0; x < w; x += 4) if (bg[y, x] > 5) ratios.Add(g[y, x] / bg[y, x]);
        ratios.Sort();
        gain = ratios.Count > 0 ? ratios[ratios.Count / 2] : 1;
        var m = new bool[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double e = gain * bg[y, x];
                m[y, x] = Math.Abs(g[y, x] - e) / Math.Max(8, e) > ratio;
            }
        return Clean(m, 1);
    }

    /// <summary>Gürültü temizliği: açma, kapama, delik doldurma.</summary>
    public static bool[,] Clean(bool[,] m, int open = 1, int close = 2)
    {
        if (open > 0) m = M8.Open(m, StructElem.Square9, open);
        if (close > 0) m = M8.Close(m, StructElem.Square9, close);
        return M8.FillHoles(m);
    }

    /// <summary>Yavaş değişen ışık için arka planı güncelle: nesne olmayan piksellerde B = (1−α)·B + α·resim.</summary>
    public static void UpdateBackground(double[,] bg, double[,] g, bool[,] objectMask, double alpha)
    {
        int h = g.GetLength(0), w = g.GetLength(1);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (objectMask == null || !objectMask[y, x]) bg[y, x] = (1 - alpha) * bg[y, x] + alpha * g[y, x];
    }

    // ------------------------------------------------------------ Hareket algılama (Ödev 5, 6, 10, 12)
    /// <summary>
    /// Notlardaki gibi siyah-beyaz fark: |kare − arka plan| &gt; eşik ise 255, değilse 0.
    /// Böylece renk derinliği değil, mekânsal değişim (hareket) ölçülür.
    /// </summary>
    public static bool[,] MotionMask(RgbImage frame, double[,] bg, int thr) => DiffMask(Gray(frame), bg, thr);

    /// <summary>Hareketli piksellerin koordinat ortalaması (ağırlık merkezi). Hareket yoksa null.</summary>
    public static (double X, double Y, int Count)? Centroid(bool[,] m)
    {
        double sx = 0, sy = 0; int n = 0;
        for (int y = 0; y < m.GetLength(0); y++) for (int x = 0; x < m.GetLength(1); x++) if (m[y, x]) { sx += x; sy += y; n++; }
        return n == 0 ? null : (sx / n, sy / n, n);
    }

    /// <summary>
    /// Ödev 5: hedefin merkezine dönmek için yatay (pan) ve dikey (tilt) açı.
    /// Kameranın yatay görüş açısı (FOV) bilinirse: tan(açı) = (x − W/2)/(W/2) · tan(FOV/2).
    /// Dikey görüş açısı en-boy oranından bulunur. Sağa ve yukarı pozitif.
    /// </summary>
    public static (double Pan, double Tilt) AimAngles(double cx, double cy, int w, int h, double hfovDeg)
    {
        double th = Math.Tan(hfovDeg * Math.PI / 360);
        double tv = th * h / w;
        double pan = Math.Atan((cx - w / 2.0) / (w / 2.0) * th) * 180 / Math.PI;
        double tilt = Math.Atan((h / 2.0 - cy) / (h / 2.0) * tv) * 180 / Math.PI;
        return (pan, tilt);
    }

    /// <summary>Hareketli bölgeleri bulur: maske → açma / kapama → etiketleme (küçük alanlar atılır).</summary>
    public static List<Blob> MovingObjects(bool[,] motion, int minArea, int close = 3)
    {
        var m = M8.Open(motion, StructElem.Square9, 1);
        if (close > 0) m = M8.Close(m, StructElem.Square9, close);
        M8.Label(m, out var blobs, minArea);
        return blobs;
    }

    /// <summary>Takip edilen bir hareketli nesne.</summary>
    public sealed class Track
    {
        public int Id { get; init; }
        public List<(double X, double Y)> Path { get; } = new();
        public Blob Last { get; set; }
        public int Age { get; set; }
        public int Missing { get; set; }
        public List<double> Fill { get; } = new();
        public string Class { get; set; } = "?";
    }

    /// <summary>
    /// Basit nesne takibi: her yeni bölge, bir önceki karedeki en yakın merkezli izle eşleştirilir.
    /// Ödev 6 için sınıflama (son 15 kare): ağaç sallanır ama yerinden ayrılmaz (net yer değiştirme küçük),
    /// insan sahne boyunca ilerler (net yer değiştirme 20 pikselden ve boyunun dörtte birinden büyük).
    /// Ödev 12: en az 'minAge' karedir görünen izler gerçek hareket sayılır (sinek, yaprak gibi anlık değişimler elenir).
    /// </summary>
    public sealed class Tracker
    {
        private int _next = 1;
        public List<Track> Tracks { get; } = new();
        public int Window { get; set; } = 15;

        public void Update(List<Blob> blobs)
        {
            var free = new List<Blob>(blobs);
            foreach (var t in Tracks)
            {
                var (px, py) = t.Path[^1];
                Blob best = null; double bd = double.MaxValue;
                foreach (var b in free)
                {
                    double d = Math.Sqrt((b.Cx - px) * (b.Cx - px) + (b.Cy - py) * (b.Cy - py));
                    double limit = Math.Max(30, Math.Max(t.Last.Width, t.Last.Height));
                    if (d < limit && d < bd) { bd = d; best = b; }
                }
                if (best == null) { t.Missing++; continue; }
                free.Remove(best);
                t.Missing = 0;
                t.Age++;
                t.Last = best;
                t.Path.Add((best.Cx, best.Cy));
                t.Fill.Add(best.Area / (double)(best.Width * best.Height));
                if (t.Path.Count > 60) t.Path.RemoveAt(0);
                if (t.Fill.Count > 60) t.Fill.RemoveAt(0);
            }
            Tracks.RemoveAll(t => t.Missing > 5);
            foreach (var b in free)
            {
                var t = new Track { Id = _next++, Last = b, Age = 1 };
                t.Path.Add((b.Cx, b.Cy));
                t.Fill.Add(b.Area / (double)(b.Width * b.Height));
                Tracks.Add(t);
            }
            foreach (var t in Tracks) t.Class = Classify(t);
        }

        private string Classify(Track t)
        {
            if (t.Path.Count < 4) return "?";
            int n = Math.Min(Window, t.Path.Count);
            var (x0, y0) = t.Path[^n];
            var (x1, y1) = t.Path[^1];
            double net = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            double size = Math.Max(t.Last.Width, t.Last.Height);
            // Ağaç sallanırken merkezi birkaç piksel oynar ama yerinden ayrılmaz; insan sürekli ilerler
            return net > Math.Max(20, size * 0.25) ? "İnsan" : "Ağaç";
        }
    }

    // ------------------------------------------------------------ Ödev 8: saydam yazı
    /// <summary>
    /// Saydam yazı: maske (0..1, yazının olduğu yer) ile resim ve yazı rengi harmanlanır:
    /// sonuç = (1 − α·m)·resim + α·m·renk. α = saydamlık oranı.
    /// </summary>
    public static RgbImage BlendMask(RgbImage img, float[,] mask, (byte R, byte G, byte B) color, double opacity)
    {
        var o = img.Clone();
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                double a = opacity * mask[y, x];
                if (a <= 0) continue;
                o.SetPixel(x, y, RgbImage.Clamp((1 - a) * img.R[y, x] + a * color.R),
                    RgbImage.Clamp((1 - a) * img.G[y, x] + a * color.G), RgbImage.Clamp((1 - a) * img.B[y, x] + a * color.B));
            }
        return o;
    }

    // ------------------------------------------------------------ Ödev 11: camdaki yansıma
    /// <summary>
    /// Pencere bölgesi: ışık kapalıyken (A) içerisi karanlık, sadece dışarı (cam) aydınlıktır.
    /// A'nın parlaklığı eşikten büyük olan bölgeler kapama + delik doldurma ile pencere maskesi olur.
    /// </summary>
    public static bool[,] WindowMask(RgbImage lightsOff, int thr)
    {
        var g = Gray(lightsOff);
        int h = g.GetLength(0), w = g.GetLength(1);
        var m = new bool[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[y, x] = g[y, x] > thr;
        m = M8.Close(m, StructElem.Square9, 4);
        m = M8.FillHoles(m);
        var lab = M8.Label(m, out _, Math.Max(50, w * h / 200));   // küçük parlak noktalar (lamba vb.) atılır
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[y, x] = lab[y, x] > 0;
        return m;
    }

    /// <summary>
    /// Yansıma kaldırma: ışık açıkken (B) camda dışarısı + odanın yansıması vardır: B = A + yansıma.
    /// Pencere içinde A (yansımasız dışarısı, istenirse kazançla parlatılmış), pencere dışında B (aydınlık oda) alınır.
    /// Maske kenarı yumuşatılarak birleştirilir. Yansıma resmi = B − A.
    /// </summary>
    public static RgbImage RemoveReflection(RgbImage lightsOff, RgbImage lightsOn, float[,] alpha, double gain)
    {
        lightsOn = Match(lightsOn, lightsOff);
        var o = new RgbImage(lightsOff.Width, lightsOff.Height);
        for (int y = 0; y < o.Height; y++)
            for (int x = 0; x < o.Width; x++)
            {
                double a = alpha[y, x];
                o.R[y, x] = RgbImage.Clamp(a * gain * lightsOff.R[y, x] + (1 - a) * lightsOn.R[y, x]);
                o.G[y, x] = RgbImage.Clamp(a * gain * lightsOff.G[y, x] + (1 - a) * lightsOn.G[y, x]);
                o.B[y, x] = RgbImage.Clamp(a * gain * lightsOff.B[y, x] + (1 - a) * lightsOn.B[y, x]);
            }
        return o;
    }

    // ------------------------------------------------------------ Araştırma 2: Fourier, logaritma, histogram eşitleme
    /// <summary>Hızlı Fourier dönüşümü (Cooley-Tukey, 2'nin kuvveti uzunluk, yerinde). inverse = ters dönüşüm.</summary>
    public static void Fft(Complex[] a, bool inverse)
    {
        int n = a.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) (a[i], a[j]) = (a[j], a[i]);
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = 2 * Math.PI / len * (inverse ? 1 : -1);
            var wl = new Complex(Math.Cos(ang), Math.Sin(ang));
            for (int i = 0; i < n; i += len)
            {
                Complex w = Complex.One;
                for (int k = 0; k < len / 2; k++)
                {
                    var u = a[i + k];
                    var v = a[i + k + len / 2] * w;
                    a[i + k] = u + v;
                    a[i + k + len / 2] = u - v;
                    w *= wl;
                }
            }
        }
        if (inverse) for (int i = 0; i < n; i++) a[i] /= n;
    }

    /// <summary>2 boyutlu FFT: önce satırlar, sonra sütunlar.</summary>
    public static void Fft2(Complex[,] f, bool inverse)
    {
        int h = f.GetLength(0), w = f.GetLength(1);
        var row = new Complex[w];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++) row[x] = f[y, x];
            Fft(row, inverse);
            for (int x = 0; x < w; x++) f[y, x] = row[x];
        }
        var col = new Complex[h];
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++) col[y] = f[y, x];
            Fft(col, inverse);
            for (int y = 0; y < h; y++) f[y, x] = col[y];
        }
    }

    public static int Pow2(int n) { int p = 1; while (p < n) p <<= 1; return p; }

    /// <summary>Gri resmi (en fazla 'size' kenarlı 2'nin kuvveti kareye ölçeklenmiş) frekans uzayına çevirir.</summary>
    public static Complex[,] ToFrequency(RgbImage img, int size = 256)
    {
        var small = M8.ResizeBilinear(img, size, size);
        var g = Gray(small);
        var f = new Complex[size, size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                f[y, x] = g[y, x] * (((x + y) & 1) == 0 ? 1 : -1);   // (-1)^(x+y): sıfır frekans ortaya gelir
        Fft2(f, false);
        return f;
    }

    /// <summary>Genlik spektrumu, logaritma operatörü ile gösterilir: c·log(1 + |F|).</summary>
    public static RgbImage Spectrum(Complex[,] f)
    {
        int h = f.GetLength(0), w = f.GetLength(1);
        var m = new double[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[y, x] = Math.Log(1 + f[y, x].Magnitude);
        return FromGray(m, true);
    }

    public enum FreqFilter { IdealLow, IdealHigh, ButterworthLow, ButterworthHigh, GaussLow, GaussHigh }

    /// <summary>Frekans filtresi: merkezden uzaklığa (D) göre çarpan H(D). D0 = kesim yarıçapı.</summary>
    public static double FilterGain(FreqFilter kind, double d, double d0, int order = 2) => kind switch
    {
        FreqFilter.IdealLow => d <= d0 ? 1 : 0,
        FreqFilter.IdealHigh => d <= d0 ? 0 : 1,
        FreqFilter.ButterworthLow => 1 / (1 + Math.Pow(d / Math.Max(1e-9, d0), 2 * order)),
        FreqFilter.ButterworthHigh => d == 0 ? 0 : 1 / (1 + Math.Pow(d0 / d, 2 * order)),
        FreqFilter.GaussLow => Math.Exp(-d * d / (2 * d0 * d0)),
        _ => 1 - Math.Exp(-d * d / (2 * d0 * d0)),
    };

    /// <summary>Spektrumu filtreler, ters FFT ile resme döner. Yüksek geçirenlerde sonuç normalize edilir.</summary>
    public static (RgbImage Result, RgbImage FilteredSpectrum) ApplyFrequencyFilter(Complex[,] f, FreqFilter kind, double d0)
    {
        int h = f.GetLength(0), w = f.GetLength(1);
        var g = (Complex[,])f.Clone();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double d = Math.Sqrt((x - w / 2.0) * (x - w / 2.0) + (y - h / 2.0) * (y - h / 2.0));
                g[y, x] *= FilterGain(kind, d, d0);
            }
        var spec = Spectrum(g);
        var inv = (Complex[,])g.Clone();
        Fft2(inv, true);
        var img = new double[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) img[y, x] = inv[y, x].Real * (((x + y) & 1) == 0 ? 1 : -1);
        bool high = kind is FreqFilter.IdealHigh or FreqFilter.ButterworthHigh or FreqFilter.GaussHigh;
        if (high) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) img[y, x] = Math.Abs(img[y, x]);
        return (FromGray(img, high), spec);
    }

    /// <summary>Logaritma operatörü: Q = c·log(1 + P), c = 255 / log(1 + max). Koyu ayrıntıları açar.</summary>
    public static RgbImage LogOperator(RgbImage img)
    {
        int max = 1;
        foreach (var ch in new[] { img.R, img.G, img.B }) foreach (byte v in ch) max = Math.Max(max, v);
        double c = 255 / Math.Log(1 + max);
        var lut = new byte[256];
        for (int i = 0; i < 256; i++) lut[i] = RgbImage.Clamp(c * Math.Log(1 + i));
        return Ops.ApplyLut(img, lut);
    }

    /// <summary>
    /// Histogram eşitleme: birikimli dağılım (CDF) ile her gri seviye yeni = (CDF(v) − CDFmin)/(N − CDFmin)·255.
    /// Renkli resimde renkler bozulmasın diye sadece parlaklık (Y) kanalına uygulanır.
    /// </summary>
    public static RgbImage HistogramEqualize(RgbImage img)
    {
        int w = img.Width, h = img.Height;
        var Y = new double[h, w]; var Cb = new double[h, w]; var Cr = new double[h, w];
        var hist = new long[256];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var (yy, cb, cr) = ColorSpace.RgbToYCbCr(img.R[y, x], img.G[y, x], img.B[y, x]);
                Y[y, x] = yy; Cb[y, x] = cb; Cr[y, x] = cr;
                hist[RgbImage.Clamp(yy)]++;
            }
        long total = (long)w * h, cdf = 0, cdfMin = -1;
        var lut = new double[256];
        for (int i = 0; i < 256; i++)
        {
            cdf += hist[i];
            if (cdfMin < 0 && cdf > 0) cdfMin = cdf;
            lut[i] = total > cdfMin ? (cdf - cdfMin) * 255.0 / (total - cdfMin) : i;
        }
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var (r, g, b) = ColorSpace.YCbCrToRgb(lut[RgbImage.Clamp(Y[y, x])], Cb[y, x], Cr[y, x]);
                o.SetPixel(x, y, r, g, b);
            }
        return o;
    }
}
