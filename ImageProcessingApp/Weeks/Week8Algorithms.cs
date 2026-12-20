using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>Morfolojik işlemlerde kullanılan şablon (yapı elemanı).</summary>
public enum StructElem
{
    /// <summary>9'luk kare şablon (3x3).</summary>
    Square9,
    /// <summary>5'lik artı şablon (merkez + 4 komşu).</summary>
    Plus5,
}

/// <summary>Etiketleme ile bulunan tek bir bölge (nesne).</summary>
public sealed class Blob
{
    public int Id { get; init; }
    public int Area { get; set; }
    public int MinX { get; set; } = int.MaxValue;
    public int MinY { get; set; } = int.MaxValue;
    public int MaxX { get; set; } = -1;
    public int MaxY { get; set; } = -1;
    public double SumX { get; set; }
    public double SumY { get; set; }
    public int Width => MaxX - MinX + 1;
    public int Height => MaxY - MinY + 1;
    public double Cx => SumX / Area;
    public double Cy => SumY / Area;
    /// <summary>İpucundaki gibi: en büyük ve en küçük koordinatların farkı (en geniş kenar) = çap.</summary>
    public int Diameter => Math.Max(Width, Height);
    /// <summary>Sınıflandırma sonucu (ceviz / fındık, 25 kr / 50 kr / 1 TL ...).</summary>
    public string Class { get; set; } = "";
    /// <summary>Ek grup bilgisi (ör. yazı / tura kümesi).</summary>
    public int Group { get; set; } = -1;
}

/// <summary>Hafta 8: morfolojik işlemler, bölge etiketleme ve sayma.</summary>
public static class Week8Algorithms
{
    // ------------------------------------------------------------ Şablonlar
    public static (int dx, int dy)[] Offsets(StructElem e) => e switch
    {
        StructElem.Plus5 => new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) },
        _ => new[] { (-1, -1), (0, -1), (1, -1), (-1, 0), (0, 0), (1, 0), (-1, 1), (0, 1), (1, 1) },
    };

    public static string Name(StructElem e) => e == StructElem.Square9 ? "9'luk kare (3x3)" : "5'lik artı";

    // ------------------------------------------------------------ İkili (siyah-beyaz) morfoloji
    /// <summary>Genişletme (dilation): şablonun herhangi bir noktası nesneye değiyorsa piksel nesne olur.</summary>
    public static bool[,] Dilate(bool[,] m, StructElem e)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        var o = new bool[h, w];
        var offs = Offsets(e);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                foreach (var (dx, dy) in offs)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < w && ny < h && m[ny, nx]) { o[y, x] = true; break; }
                }
        return o;
    }

    /// <summary>Daraltma / aşındırma (erosion): şablonun tüm noktaları nesnenin içindeyse piksel nesne kalır.</summary>
    public static bool[,] Erode(bool[,] m, StructElem e)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        var o = new bool[h, w];
        var offs = Offsets(e);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool all = true;
                foreach (var (dx, dy) in offs)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;   // resim dışı yok sayılır
                    if (!m[ny, nx]) { all = false; break; }
                }
                o[y, x] = all;
            }
        return o;
    }

    public static bool[,] Repeat(bool[,] m, Func<bool[,], bool[,]> op, int times)
    {
        for (int i = 0; i < times; i++) m = op(m);
        return m;
    }

    /// <summary>Açma: önce daralt sonra genişlet. Küçük noktaları ve ince çıkıntıları siler.</summary>
    public static bool[,] Open(bool[,] m, StructElem e, int n = 1)
        => Repeat(Repeat(m, a => Erode(a, e), n), a => Dilate(a, e), n);

    /// <summary>Kapama: önce genişlet sonra daralt. Küçük delikleri ve açıklıkları kapatır.</summary>
    public static bool[,] Close(bool[,] m, StructElem e, int n = 1)
        => Repeat(Repeat(m, a => Dilate(a, e), n), a => Erode(a, e), n);

    // ------------------------------------------------------------ Gri / renkli morfoloji (tuz-biber için)
    /// <summary>Her kanalda şablon içindeki en büyük (genişletme) ya da en küçük (daraltma) değer.</summary>
    public static RgbImage GrayMorph(RgbImage img, StructElem e, bool dilate)
    {
        var o = new RgbImage(img.Width, img.Height);
        var offs = Offsets(e);
        foreach (var (src, dst) in new[] { (img.R, o.R), (img.G, o.G), (img.B, o.B) })
            for (int y = 0; y < img.Height; y++)
                for (int x = 0; x < img.Width; x++)
                {
                    int best = dilate ? 0 : 255;
                    foreach (var (dx, dy) in offs)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= img.Width || ny >= img.Height) continue;
                        int v = src[ny, nx];
                        best = dilate ? Math.Max(best, v) : Math.Min(best, v);
                    }
                    dst[y, x] = (byte)best;
                }
        return o;
    }

    public static RgbImage GrayOpen(RgbImage img, StructElem e) => GrayMorph(GrayMorph(img, e, false), e, true);
    public static RgbImage GrayClose(RgbImage img, StructElem e) => GrayMorph(GrayMorph(img, e, true), e, false);

    /// <summary>
    /// Tuz-biber temizleme: açma beyaz (tuz) noktaları, kapama siyah (biber) noktaları siler.
    /// </summary>
    public static RgbImage RemoveSaltPepper(RgbImage img, StructElem e) => GrayClose(GrayOpen(img, e), e);

    // ------------------------------------------------------------ Renk aralığı ile maske (Ödev 3b)
    /// <summary>minR &lt; R &lt; maxR, minG &lt; G &lt; maxG, minB &lt; B &lt; maxB olan pikseller "komşu renk" sayılır.</summary>
    public static bool[,] ColorRangeMask(RgbImage img, int minR, int maxR, int minG, int maxG, int minB, int maxB)
    {
        var m = new bool[img.Height, img.Width];
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                int r = img.R[y, x], g = img.G[y, x], b = img.B[y, x];
                m[y, x] = r > minR && r < maxR && g > minG && g < maxG && b > minB && b < maxB;
            }
        return m;
    }

    /// <summary>
    /// Morfoloji sonucunu renkli resme uygular: maskeye yeni eklenen pikseller komşu nesne piksellerinin
    /// ortalama rengini, maskeden çıkan pikseller komşu zemin piksellerinin ortalama rengini alır.
    /// </summary>
    public static RgbImage ApplyMaskChange(RgbImage img, bool[,] before, bool[,] after)
    {
        var o = img.Clone();
        int h = img.Height, w = img.Width;
        // Yeni rengi, son durumda aynı sınıfta olup eski durumda da o sınıfta olan komşulardan al (gerekirse arama yarıçapını büyüt)
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (before[y, x] == after[y, x]) continue;
                bool target = after[y, x];
                for (int r = 1; r <= 6; r++)
                {
                    long sr = 0, sg = 0, sb = 0; int n = 0;
                    for (int j = -r; j <= r; j++)
                        for (int i = -r; i <= r; i++)
                        {
                            int nx = x + i, ny = y + j;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                            if (before[ny, nx] != target || after[ny, nx] != target) continue;
                            sr += img.R[ny, nx]; sg += img.G[ny, nx]; sb += img.B[ny, nx]; n++;
                        }
                    if (n == 0) continue;
                    o.SetPixel(x, y, (byte)(sr / n), (byte)(sg / n), (byte)(sb / n));
                    break;
                }
            }
        return o;
    }

    public static RgbImage MaskImage(bool[,] m, byte fr = 255, byte fg = 255, byte fb = 255)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (m[y, x]) o.SetPixel(x, y, fr, fg, fb);
        return o;
    }

    // ------------------------------------------------------------ Zemin ayırma
    /// <summary>Otsu: iki sınıf arasındaki varyansı en büyük yapan eşik (histogram 0..n-1).</summary>
    public static int Otsu(int[] hist)
    {
        long total = 0; double sum = 0;
        for (int i = 0; i < hist.Length; i++) { total += hist[i]; sum += i * (double)hist[i]; }
        double sumB = 0, best = -1; long wB = 0; int t = 0;
        for (int i = 0; i < hist.Length; i++)
        {
            wB += hist[i];
            if (wB == 0) continue;
            long wF = total - wB;
            if (wF == 0) break;
            sumB += i * (double)hist[i];
            double mB = sumB / wB, mF = (sum - sumB) / wF;
            double between = (double)wB * wF * (mB - mF) * (mB - mF);
            if (between > best) { best = between; t = i; }
        }
        return t;
    }

    /// <summary>Kenarlardaki piksellerden zemin (kağıt / bant) rengini tahmin eder: kanal başına ortanca.</summary>
    public static (byte R, byte G, byte B) BorderColor(RgbImage img)
    {
        var rs = new List<byte>(); var gs = new List<byte>(); var bs = new List<byte>();
        void Add(int x, int y) { rs.Add(img.R[y, x]); gs.Add(img.G[y, x]); bs.Add(img.B[y, x]); }
        for (int x = 0; x < img.Width; x += 2) { Add(x, 0); Add(x, img.Height - 1); }
        for (int y = 0; y < img.Height; y += 2) { Add(0, y); Add(img.Width - 1, y); }
        byte Med(List<byte> l) { l.Sort(); return l[l.Count / 2]; }
        return (Med(rs), Med(gs), Med(bs));
    }

    /// <summary>Her pikselin zemin renginden uzaklığı (0..441).</summary>
    public static int[,] DistanceFrom(RgbImage img, (byte R, byte G, byte B) c)
    {
        var d = new int[img.Height, img.Width];
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                int dr = img.R[y, x] - c.R, dg = img.G[y, x] - c.G, db = img.B[y, x] - c.B;
                d[y, x] = (int)Math.Sqrt(dr * dr + dg * dg + db * db);
            }
        return d;
    }

    /// <summary>Uzaklık resmi için Otsu ile otomatik eşik.</summary>
    public static int AutoTolerance(int[,] dist)
    {
        var hist = new int[443];
        foreach (int v in dist) hist[Math.Min(v, 442)]++;
        return Math.Max(10, Otsu(hist));
    }

    public static bool[,] Threshold(int[,] dist, int tol)
    {
        int h = dist.GetLength(0), w = dist.GetLength(1);
        var m = new bool[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[y, x] = dist[y, x] > tol;
        return m;
    }

    /// <summary>Nesne içindeki delikleri doldurur: kenardan ulaşılamayan zemin pikselleri nesneye katılır.</summary>
    public static bool[,] FillHoles(bool[,] m)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        var outside = new bool[h, w];
        var stack = new Stack<(int, int)>();
        void Seed(int x, int y) { if (!m[y, x] && !outside[y, x]) { outside[y, x] = true; stack.Push((x, y)); } }
        for (int x = 0; x < w; x++) { Seed(x, 0); Seed(x, h - 1); }
        for (int y = 0; y < h; y++) { Seed(0, y); Seed(w - 1, y); }
        while (stack.Count > 0)
        {
            var (x, y) = stack.Pop();
            if (x > 0) Seed(x - 1, y);
            if (x < w - 1) Seed(x + 1, y);
            if (y > 0) Seed(x, y - 1);
            if (y < h - 1) Seed(x, y + 1);
        }
        var o = new bool[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y, x] = !outside[y, x];
        return o;
    }

    // ------------------------------------------------------------ Bölge etiketleme
    /// <summary>
    /// Bağlantılı bölge etiketleme (8 komşuluk): her yeni nesne pikselinden başlayarak
    /// yığın (stack) ile tüm bağlı pikseller aynı numarayla etiketlenir. 0 = zemin.
    /// </summary>
    public static int[,] Label(bool[,] m, out List<Blob> blobs, int minArea = 0)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        var lab = new int[h, w];
        blobs = new List<Blob>();
        var stack = new Stack<(int, int)>();
        int next = 1;
        for (int y0 = 0; y0 < h; y0++)
            for (int x0 = 0; x0 < w; x0++)
            {
                if (!m[y0, x0] || lab[y0, x0] != 0) continue;
                var b = new Blob { Id = next };
                lab[y0, x0] = next;
                stack.Push((x0, y0));
                while (stack.Count > 0)
                {
                    var (x, y) = stack.Pop();
                    b.Area++; b.SumX += x; b.SumY += y;
                    if (x < b.MinX) b.MinX = x; if (x > b.MaxX) b.MaxX = x;
                    if (y < b.MinY) b.MinY = y; if (y > b.MaxY) b.MaxY = y;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            int nx = x + i, ny = y + j;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || !m[ny, nx] || lab[ny, nx] != 0) continue;
                            lab[ny, nx] = next;
                            stack.Push((nx, ny));
                        }
                }
                blobs.Add(b);
                next++;
            }
        if (minArea > 0)
        {
            // Küçük noktasal gölge ve parçaları sil, kalanları 1'den yeniden numarala
            var keep = blobs.Where(b => b.Area >= minArea).ToList();
            var map = new int[next];
            for (int i = 0; i < keep.Count; i++) map[keep[i].Id] = i + 1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) lab[y, x] = map[lab[y, x]];
            blobs = keep.Select((b, i) => new Blob
            {
                Id = i + 1, Area = b.Area, MinX = b.MinX, MinY = b.MinY, MaxX = b.MaxX, MaxY = b.MaxY, SumX = b.SumX, SumY = b.SumY,
            }).ToList();
        }
        return lab;
    }

    /// <summary>Her bölgeyi farklı renge boyar (renk tonu altın oran açısıyla dağıtılır).</summary>
    public static RgbImage ColorLabels(int[,] lab, int count)
    {
        int h = lab.GetLength(0), w = lab.GetLength(1);
        var colors = new (byte, byte, byte)[count + 1];
        for (int i = 1; i <= count; i++) colors[i] = ColorSpace.HslToRgb((i * 137.508) % 360, 0.85, 0.5);
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int l = lab[y, x];
                if (l == 0) o.SetPixel(x, y, 255, 255, 255);
                else { var (r, g, b) = colors[l]; o.SetPixel(x, y, r, g, b); }
            }
        return o;
    }

    /// <summary>
    /// Tek boyutlu k-ortalama (k=2): değerleri küçük ve büyük iki kümeye ayıran sınır değeri.
    /// Kümelerin ortalaması birbirine çok yakınsa (oran &lt; minRatio) hepsi tek küme sayılır ve NaN döner.
    /// </summary>
    public static double TwoMeansSplit(IList<double> values, double minRatio = 1.5)
    {
        if (values.Count < 2) return double.NaN;
        double lo = values.Min(), hi = values.Max();
        if (hi < lo * minRatio) return double.NaN;
        double c1 = lo, c2 = hi;
        for (int it = 0; it < 50; it++)
        {
            double split = (c1 + c2) / 2;
            var a = values.Where(v => v <= split).ToList();
            var b = values.Where(v => v > split).ToList();
            if (a.Count == 0 || b.Count == 0) break;
            double n1 = a.Average(), n2 = b.Average();
            if (Math.Abs(n1 - c1) < 1e-6 && Math.Abs(n2 - c2) < 1e-6) break;
            c1 = n1; c2 = n2;
        }
        return c2 < c1 * minRatio ? double.NaN : (c1 + c2) / 2;
    }

    // ------------------------------------------------------------ Ödev 1: ceviz / fındık
    public sealed class CountResult
    {
        public bool[,] Mask { get; init; }
        public int[,] Labels { get; init; }
        public List<Blob> Blobs { get; init; }
        public int Tolerance { get; init; }
        public double Split { get; init; }
        public (byte R, byte G, byte B) Background { get; init; }
    }

    /// <summary>
    /// Zemin rengine uzaklık eşiklenir (tol &lt; 0 ise Otsu ile otomatik), delikler doldurulur,
    /// açma ile küçük gölgeler silinir, bölgeler etiketlenir ve alana göre (split &lt;= 0 ise 2-ortalama ile)
    /// büyükler "Ceviz", küçükler "Fındık" olarak sınıflanır.
    /// </summary>
    public static CountResult CountNuts(RgbImage img, int tol = -1, int minArea = -1, double split = -1, int openSteps = 2)
    {
        var bg = BorderColor(img);
        var dist = DistanceFrom(img, bg);
        if (tol < 0) tol = AutoTolerance(dist);
        var mask = Threshold(dist, tol);
        mask = FillHoles(mask);
        mask = Open(mask, StructElem.Square9, openSteps);
        if (minArea < 0) minArea = Math.Max(20, img.Width * img.Height / 4000);
        var lab = Label(mask, out var blobs, minArea);
        if (split <= 0)
        {
            split = TwoMeansSplit(blobs.Select(b => (double)b.Area).ToList(), 1.8);
            // Tek tür varsa: en büyüğün yarısından büyük olanlar ceviz sayılır (sadece fındık da olabilir; kullanıcı sınırı değiştirebilir)
            if (double.IsNaN(split)) split = blobs.Count == 0 ? 0 : blobs.Max(b => b.Area) * 0.5;
        }
        foreach (var b in blobs) b.Class = b.Area > split ? "Ceviz" : "Fındık";
        return new CountResult { Mask = mask, Labels = lab, Blobs = blobs, Tolerance = tol, Split = split, Background = bg };
    }

    // ------------------------------------------------------------ Ödev 4: paralar
    public static readonly (string Name, double Diameter, double Value)[] Coins =
    {
        ("25 kr", 20.50, 0.25),
        ("50 kr", 23.85, 0.50),
        ("1 TL", 26.15, 1.00),
    };

    /// <summary>
    /// Ölçek (piksel / mm) bilinmediği için çapların oranından bulunur: her paranın çapı d_i,
    /// ölçek s için d_i / s en yakın gerçek çapa ne kadar uzak? Toplam bağıl hatayı en küçük yapan s seçilir.
    /// Aday ölçekler, her para her türden biri kabul edilerek üretilir.
    /// Tüm paralar aynı türdeyse oran bilgisi yoktur; bu durumda en büyük para "1 TL" kabul edilir.
    /// </summary>
    public static double FitCoinScale(IList<double> diameters)
    {
        if (diameters.Count == 0) return 1;
        double max = diameters.Max(), min = diameters.Min();
        if (max < min * 1.06) return max / Coins[^1].Diameter;
        double bestS = max / Coins[^1].Diameter, bestErr = double.MaxValue;
        foreach (double d in diameters)
            foreach (var c in Coins)
            {
                double s = d / c.Diameter;
                double err = 0;
                foreach (double d2 in diameters)
                {
                    double mm = d2 / s;
                    double e = Coins.Min(k => Math.Abs(mm - k.Diameter) / k.Diameter);
                    err += e * e;
                }
                // Gerçek dışı ölçeklerde (para çok küçük / büyük) hatayı artır
                if (max / s > Coins[^1].Diameter * 1.08 || min / s < Coins[0].Diameter * 0.92) err += 1;
                if (err < bestErr - 1e-9) { bestErr = err; bestS = s; }
            }
        return bestS;
    }

    public static int ClassifyCoin(double diameterPx, double pxPerMm)
    {
        double mm = diameterPx / pxPerMm;
        int best = 0;
        for (int i = 1; i < Coins.Length; i++)
            if (Math.Abs(mm - Coins[i].Diameter) < Math.Abs(mm - Coins[best].Diameter)) best = i;
        return best;
    }

    /// <summary>Paraları bulur: zeminden ayır, delikleri doldur, açma, etiketle; çapları ve türleri belirle.</summary>
    public static (CountResult Result, double PxPerMm, double Total) CountCoins(RgbImage img, int tol = -1, int minArea = -1, double pxPerMm = -1, int openSteps = 2)
    {
        var bg = BorderColor(img);
        var dist = DistanceFrom(img, bg);
        if (tol < 0) tol = AutoTolerance(dist);
        var mask = Open(FillHoles(Threshold(dist, tol)), StructElem.Square9, openSteps);
        if (minArea < 0) minArea = Math.Max(30, img.Width * img.Height / 3000);
        var lab = Label(mask, out var blobs, minArea);
        if (pxPerMm <= 0) pxPerMm = FitCoinScale(blobs.Select(b => (double)b.Diameter).ToList());
        double total = 0;
        foreach (var b in blobs)
        {
            int k = ClassifyCoin(b.Diameter, pxPerMm);
            b.Class = Coins[k].Name;
            total += Coins[k].Value;
        }
        return (new CountResult { Mask = mask, Labels = lab, Blobs = blobs, Tolerance = tol, Background = bg }, pxPerMm, total);
    }

    /// <summary>
    /// Yazı / tura için para başına özellik vektörü (döndürmeden bağımsız):
    ///  - 6 halkada kenar yoğunluğu (merkezden dışa; resim yarıçapa göre ölçeklenir),
    ///  - kenar büyüklüğü histogramı (8 kutu, normalize).
    /// Aynı türdeki paraların aynı yüzü benzer desen verir.
    /// </summary>
    public static double[] CoinFeatures(RgbImage img, int[,] lab, Blob b)
    {
        var mag = Week7Algorithms.Sobel(img).Magnitude;   // tüm resim için bir kez hesaplanması tercih edilir; aşağıdaki aşırı yükleme
        return CoinFeatures(mag, lab, b);
    }

    public static double[] CoinFeatures(double[,] mag, int[,] lab, Blob b)
    {
        const int rings = 6, bins = 8;
        double r = b.Diameter / 2.0;
        var ringSum = new double[rings]; var ringN = new int[rings];
        var hist = new double[bins];
        int n = 0;
        for (int y = b.MinY; y <= b.MaxY; y++)
            for (int x = b.MinX; x <= b.MaxX; x++)
            {
                if (lab[y, x] != b.Id) continue;
                double d = Math.Sqrt((x - b.Cx) * (x - b.Cx) + (y - b.Cy) * (y - b.Cy)) / r;
                if (d > 0.85) continue;                  // dış kenar (para çevresi) her yüzde aynı: alınmaz
                int ri = Math.Min(rings - 1, (int)(d / 0.85 * rings));
                double m = mag[y, x];
                ringSum[ri] += m; ringN[ri]++;
                hist[Math.Min(bins - 1, (int)(m / 60))]++;
                n++;
            }
        var f = new double[rings + bins];
        double mean = 0;
        for (int i = 0; i < rings; i++) { f[i] = ringN[i] > 0 ? ringSum[i] / ringN[i] : 0; mean += f[i]; }
        mean = Math.Max(1e-9, mean / rings);
        for (int i = 0; i < rings; i++) f[i] /= mean;        // parlaklıktan bağımsız: göreli halka deseni
        for (int i = 0; i < bins; i++) f[rings + i] = n > 0 ? hist[i] / n * 3 : 0;
        return f;
    }

    /// <summary>k-ortalama (k=2) ile vektörleri iki gruba ayırır. Başlangıç: birbirine en uzak iki vektör.</summary>
    public static int[] KMeans2(IList<double[]> v)
    {
        int n = v.Count;
        var g = new int[n];
        if (n < 2) return g;
        static double D(double[] a, double[] b) { double s = 0; for (int i = 0; i < a.Length; i++) s += (a[i] - b[i]) * (a[i] - b[i]); return s; }
        int ia = 0, ib = 1; double far = -1;
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) { double d = D(v[i], v[j]); if (d > far) { far = d; ia = i; ib = j; } }
        double[] ca = (double[])v[ia].Clone(), cb = (double[])v[ib].Clone();
        for (int it = 0; it < 30; it++)
        {
            bool changed = false;
            for (int i = 0; i < n; i++) { int ng = D(v[i], ca) <= D(v[i], cb) ? 0 : 1; if (ng != g[i]) { g[i] = ng; changed = true; } }
            if (it > 0 && !changed) break;
            foreach (int grp in new[] { 0, 1 })
            {
                var members = Enumerable.Range(0, n).Where(i => g[i] == grp).ToList();
                if (members.Count == 0) continue;
                var c = new double[v[0].Length];
                foreach (int i in members) for (int k = 0; k < c.Length; k++) c[k] += v[i][k] / members.Count;
                if (grp == 0) ca = c; else cb = c;
            }
        }
        return g;
    }

    /// <summary>
    /// Yazı / tura: özellikler paranın yarıçapına göre ölçeklendiği için farklı büyüklükteki paralar birlikte
    /// karşılaştırılabilir. Tüm paralar k-ortalama ile 2 kümeye ayrılır; aynı yüzler benzer kenar deseni verir.
    /// Tura (Atatürk portresi) yüzünde kenarlar ortada yoğundur: iç halkalardaki göreli kenar yoğunluğu yüksek
    /// olan küme "Tura" kabul edilir. Kümeler birbirine çok yakınsa tüm paralar aynı yüzü gösteriyordur.
    /// </summary>
    public static void HeadsTails(RgbImage img, CountResult r)
    {
        if (r.Blobs.Count == 0) return;
        var mag = Week7Algorithms.Sobel(img).Magnitude;
        var feats = r.Blobs.Select(b => CoinFeatures(mag, r.Labels, b)).ToList();
        static double Center(double[] f) => (f[0] + f[1] + f[2]) / 3;
        static double D(double[] a, double[] b) => Math.Sqrt(a.Zip(b, (x, y) => (x - y) * (x - y)).Sum());
        var g = KMeans2(feats);
        var m0 = Enumerable.Range(0, feats.Count).Where(i => g[i] == 0).ToList();
        var m1 = Enumerable.Range(0, feats.Count).Where(i => g[i] == 1).ToList();
        bool twoFaces = m0.Count > 0 && m1.Count > 0;
        if (twoFaces)
        {
            double[] Mean(List<int> idx) => Enumerable.Range(0, feats[0].Length).Select(k => idx.Average(i => feats[i][k])).ToArray();
            double[] c0 = Mean(m0), c1 = Mean(m1);
            double between = D(c0, c1);
            double within = m0.Select(i => D(feats[i], c0)).Concat(m1.Select(i => D(feats[i], c1))).Average();
            twoFaces = between > 3 * within + 0.05;   // kümeler belirgin şekilde ayrık mı?
            if (twoFaces)
            {
                int tura = Center(c0) >= Center(c1) ? 0 : 1;
                for (int i = 0; i < r.Blobs.Count; i++) r.Blobs[i].Group = g[i] == tura ? 1 : 0;
                return;
            }
        }
        // Tek yüz: ortalama merkez yoğunluğuna göre karar verilir
        double c = feats.Average(Center);
        foreach (var b in r.Blobs) b.Group = c > 1.3 ? 1 : 0;
    }

    public static string FaceName(int group) => group == 1 ? "Tura" : group == 0 ? "Yazı" : "?";

    // ------------------------------------------------------------ Ödev 2: arka plan değiştirme
    /// <summary>
    /// Kişi maskesi: arka plan örnek renklerinin en yakınına uzaklığı tol'den büyük pikseller kişidir.
    /// Sonra kapama + açma, en büyük bölge(ler)in tutulması ve delik doldurma.
    /// </summary>
    public static bool[,] ForegroundMask(RgbImage img, IList<(byte R, byte G, byte B)> bgSamples, int tol)
    {
        int h = img.Height, w = img.Width;
        var m = new bool[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int best = int.MaxValue;
                foreach (var c in bgSamples)
                {
                    int dr = img.R[y, x] - c.R, dg = img.G[y, x] - c.G, db = img.B[y, x] - c.B;
                    best = Math.Min(best, dr * dr + dg * dg + db * db);
                }
                m[y, x] = best > tol * tol;
            }
        m = Open(Close(m, StructElem.Square9, 2), StructElem.Square9, 1);
        var lab = Label(m, out var blobs);
        if (blobs.Count == 0) return m;
        int maxArea = blobs.Max(b => b.Area);
        var keep = blobs.Where(b => b.Area >= maxArea * 0.15).Select(b => b.Id).ToHashSet();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[y, x] = keep.Contains(lab[y, x]);
        return FillHoles(m);
    }

    /// <summary>Kenar piksellerinden (üst, sol, sağ) eşit aralıklı arka plan örnekleri. Alt kenar kişiye değebileceği için alınmaz.</summary>
    public static List<(byte R, byte G, byte B)> BorderSamples(RgbImage img, int count = 48)
    {
        var list = new List<(byte, byte, byte)>();
        int per = count / 3;
        for (int i = 0; i < per; i++)
        {
            int x = (int)((i + 0.5) * img.Width / per), y = (int)((i + 0.5) * img.Height / per);
            list.Add((img.R[1, x], img.G[1, x], img.B[1, x]));
            list.Add((img.R[y, 1], img.G[y, 1], img.B[y, 1]));
            list.Add((img.R[y, img.Width - 2], img.G[y, img.Width - 2], img.B[y, img.Width - 2]));
        }
        return list;
    }

    /// <summary>Maskeyi yumuşatıp (kenar geçişi) 0..1 saydamlık değerine çevirir.</summary>
    public static float[,] Feather(bool[,] m, int radius)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        var a = new float[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) a[y, x] = m[y, x] ? 1 : 0;
        if (radius <= 0) return a;
        // Ayrılabilir kutu bulanıklığı: önce yatay, sonra dikey
        var t = new float[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float s = 0; int n = 0;
                for (int i = -radius; i <= radius; i++) { int nx = x + i; if (nx >= 0 && nx < w) { s += a[y, nx]; n++; } }
                t[y, x] = s / n;
            }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float s = 0; int n = 0;
                for (int j = -radius; j <= radius; j++) { int ny = y + j; if (ny >= 0 && ny < h) { s += t[ny, x]; n++; } }
                a[y, x] = s / n;
            }
        return a;
    }

    /// <summary>Çift doğrusal (bilinear) yeniden boyutlandırma.</summary>
    public static RgbImage ResizeBilinear(RgbImage src, int w, int h)
    {
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double sx = (x + 0.5) * src.Width / w - 0.5, sy = (y + 0.5) * src.Height / h - 0.5;
                int x0 = Math.Clamp((int)Math.Floor(sx), 0, src.Width - 1), y0 = Math.Clamp((int)Math.Floor(sy), 0, src.Height - 1);
                int x1 = Math.Min(x0 + 1, src.Width - 1), y1 = Math.Min(y0 + 1, src.Height - 1);
                double fx = Math.Clamp(sx - x0, 0, 1), fy = Math.Clamp(sy - y0, 0, 1);
                foreach (var (s, d) in new[] { (src.R, o.R), (src.G, o.G), (src.B, o.B) })
                {
                    double top = s[y0, x0] * (1 - fx) + s[y0, x1] * fx, bot = s[y1, x0] * (1 - fx) + s[y1, x1] * fx;
                    d[y, x] = RgbImage.Clamp(top * (1 - fy) + bot * fy);
                }
            }
        return o;
    }

    /// <summary>Kişiyi manzaranın önüne yerleştirir: sonuç = α·kişi + (1-α)·manzara. Manzara resmi kaplayacak şekilde ölçeklenir.</summary>
    public static RgbImage Composite(RgbImage person, float[,] alpha, RgbImage landscape)
    {
        int w = person.Width, h = person.Height;
        // "Kaplama": oran korunur, taşan kısım ortadan kırpılır
        double scale = Math.Max((double)w / landscape.Width, (double)h / landscape.Height);
        int lw = Math.Max(w, (int)Math.Ceiling(landscape.Width * scale)), lh = Math.Max(h, (int)Math.Ceiling(landscape.Height * scale));
        var bg = ResizeBilinear(landscape, lw, lh);
        int ox = (lw - w) / 2, oy = (lh - h) / 2;
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = alpha[y, x];
                o.R[y, x] = RgbImage.Clamp(a * person.R[y, x] + (1 - a) * bg.R[y + oy, x + ox]);
                o.G[y, x] = RgbImage.Clamp(a * person.G[y, x] + (1 - a) * bg.G[y + oy, x + ox]);
                o.B[y, x] = RgbImage.Clamp(a * person.B[y, x] + (1 - a) * bg.B[y + oy, x + ox]);
            }
        return o;
    }
}
