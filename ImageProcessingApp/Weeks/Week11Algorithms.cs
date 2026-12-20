using ImageProcessingApp.Core;
using E7 = ImageProcessingApp.Weeks.Week7Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Kenar noktalarının nasıl bulunacağı.</summary>
public enum EdgeSource
{
    /// <summary>Notlardaki program: R &lt; 128 olan (siyah) pikseller.</summary>
    DarkPixels,
    /// <summary>Notlardaki adımlar: gri, Gauss, Canny.</summary>
    Canny,
}

/// <summary>Bulunan doğru: x cos θ + y sin θ = ρ (θ derece, ρ piksel).</summary>
public readonly record struct HoughLine(double Rho, double Theta, int Votes);

/// <summary>Bulunan daire: (x − a)² + (y − b)² = r².</summary>
public readonly record struct HoughCircle(int A, int B, int R, int Votes, double Score);

/// <summary>
/// Hafta 11: Hough dönüşümü. Doğru (Kartezyen y = mx + c ve polar x cos θ + y sin θ = ρ) ve daire
/// (x − a)² + (y − b)² = r² tespiti. Akümülatör, oylama ve tepe bulma piksel döngüleriyle yazılmıştır.
/// </summary>
public static class Week11Algorithms
{
    // ------------------------------------------------------------ Kenar noktaları

    public static bool[,] Edges(RgbImage img, EdgeSource source, int darkThreshold = 128)
    {
        if (source == EdgeSource.Canny) return E7.Canny(img);
        var m = new bool[img.Height, img.Width];
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
                m[y, x] = img.R[y, x] < darkThreshold;   // notlardaki gibi: R < 128 ise siyah
        return m;
    }

    public static List<(int X, int Y)> Points(bool[,] m)
    {
        var list = new List<(int, int)>();
        for (int y = 0; y < m.GetLength(0); y++)
            for (int x = 0; x < m.GetLength(1); x++)
                if (m[y, x]) list.Add((x, y));
        return list;
    }

    // ------------------------------------------------------------ Kartezyen parametre uzayı (notlardaki program)

    /// <summary>
    /// Notlardaki program: her siyah nokta için c = −m·x + y doğrusu (m, c) uzayına çizilir.
    /// Aynı doğru üzerindeki noktaların çizgileri tek bir (m, c) noktasında kesişir.
    /// Burada çizgiler üst üste toplanır (akümülatör), parlaklık oy sayısını gösterir.
    /// m aralığı [−mMax, mMax], c aralığı [cMin, cMax].
    /// </summary>
    public static int[,] SlopeInterceptAccumulator(List<(int X, int Y)> pts, int width, int height, double mMax, double cMin, double cMax)
    {
        var acc = new int[height, width];
        foreach (var (x, y) in pts)
        {
            int lastRow = -1;
            for (int i = 0; i < width; i++)
            {
                double m = -mMax + 2 * mMax * i / (width - 1);
                double c = -m * x + y;
                int row = (int)Math.Round((cMax - c) / (cMax - cMin) * (height - 1));
                // Dik çizgilerde boşluk kalmasın: önceki satırla arası doldurulur (notlardaki DrawLine gibi)
                int from = lastRow < 0 ? row : Math.Min(row, lastRow), to = lastRow < 0 ? row : Math.Max(row, lastRow);
                if (lastRow >= 0 && to - from > 1) { if (row > lastRow) from++; else to--; }
                for (int r = Math.Max(0, from); r <= Math.Min(height - 1, to); r++) acc[r, i]++;
                lastRow = row;
            }
        }
        return acc;
    }

    /// <summary>(m, c) akümülatörünün en büyük değeri; satır/sütun değerleri m ve c'ye çevrilir.</summary>
    public static (double M, double C, int Votes) SlopeInterceptPeak(int[,] acc, double mMax, double cMin, double cMax)
    {
        int h = acc.GetLength(0), w = acc.GetLength(1), bx = 0, by = 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (acc[y, x] > acc[by, bx]) { bx = x; by = y; }
        double m = -mMax + 2 * mMax * bx / (w - 1);
        double c = cMax - (cMax - cMin) * by / (h - 1);
        return (m, c, acc[by, bx]);
    }

    // ------------------------------------------------------------ Polar Hough (doğru)

    /// <summary>
    /// Polar Hough akümülatörü A[ρ, θ]. θ = 0 … 180° (thetaStep adımla), ρ = −D … D (D = köşegen).
    /// Her kenar noktası her θ için ρ = x cos θ + y sin θ hücresine bir oy verir (bir sinüs eğrisi).
    /// Satır: ρ + D, sütun: θ indeksi.
    /// </summary>
    public static int[,] LineAccumulator(bool[,] edges, double thetaStep, out int diag)
    {
        int h = edges.GetLength(0), w = edges.GetLength(1);
        diag = (int)Math.Ceiling(Math.Sqrt(w * w + h * h));
        int nT = (int)Math.Round(180 / thetaStep);
        var cos = new double[nT];
        var sin = new double[nT];
        for (int t = 0; t < nT; t++) { double a = t * thetaStep * Math.PI / 180; cos[t] = Math.Cos(a); sin[t] = Math.Sin(a); }
        var acc = new int[2 * diag + 1, nT];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!edges[y, x]) continue;
                for (int t = 0; t < nT; t++)
                {
                    int rho = (int)Math.Round(x * cos[t] + y * sin[t]);
                    acc[rho + diag, t]++;
                }
            }
        return acc;
    }

    /// <summary>
    /// Akümülatörde eşik üstündeki yerel en büyükler (tepe). Bir tepe seçilince çevresi (window) bastırılır,
    /// böylece aynı doğru birden fazla bulunmaz. θ ekseni 180°'de ters ρ ile birleştiği için kenarda sarma yapılır.
    /// </summary>
    public static List<HoughLine> LinePeaks(int[,] acc, int diag, double thetaStep, int threshold, int maxLines, int window = 10)
    {
        int nR = acc.GetLength(0), nT = acc.GetLength(1);
        var cand = new List<(int V, int R, int T)>();
        for (int r = 0; r < nR; r++)
            for (int t = 0; t < nT; t++)
                if (acc[r, t] >= threshold) cand.Add((acc[r, t], r, t));
        cand.Sort((a, b) => b.V.CompareTo(a.V));
        var taken = new List<(int R, int T)>();
        var lines = new List<HoughLine>();
        int wt = Math.Max(1, (int)Math.Round(window / thetaStep));
        foreach (var (v, r, t) in cand)
        {
            if (lines.Count >= maxLines) break;
            bool near = false;
            foreach (var (pr, pt) in taken)
            {
                int dt = Math.Abs(t - pt), dr = Math.Abs(r - pr);
                // θ sarması: (ρ, θ) ile (−ρ, θ − 180) aynı doğru
                int dtw = nT - dt, drw = Math.Abs((r - diag) + (pr - diag));
                if ((dt <= wt && dr <= window) || (dtw <= wt && drw <= window)) { near = true; break; }
            }
            if (near) continue;
            taken.Add((r, t));
            lines.Add(new HoughLine(r - diag, t * thetaStep, v));
        }
        return lines;
    }

    /// <summary>Notlardaki tüm adımlar: kenar → akümülatör → tepe → doğrular.</summary>
    public static (bool[,] Edges, int[,] Acc, int Diag, List<HoughLine> Lines) DetectLines(RgbImage img, EdgeSource src,
        double thetaStep = 1, double thresholdRatio = 0.5, int maxLines = 10, int minVotes = 20)
    {
        var e = Edges(img, src);
        var acc = LineAccumulator(e, thetaStep, out int diag);
        int max = Max(acc);
        int thr = Math.Max(minVotes, (int)(max * thresholdRatio));
        return (e, acc, diag, LinePeaks(acc, diag, thetaStep, thr, maxLines));
    }

    /// <summary>
    /// Doğru üzerindeki kenar noktaları boyunca en uzun kesintisiz parça (boşluk ≤ maxGap).
    /// Hough sonsuz doğru verir; resimdeki parçayı göstermek için kullanılır.
    /// </summary>
    public static ((int X, int Y) P0, (int X, int Y) P1)? Segment(bool[,] edges, HoughLine l, int maxGap = 25, int tolerance = 2)
    {
        int h = edges.GetLength(0), w = edges.GetLength(1);
        double a = l.Theta * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
        // Doğru boyunca yön (−sin, cos), başlangıç noktası ρ·(cos, sin)
        double x0 = l.Rho * c, y0 = l.Rho * s;
        int L = (int)Math.Ceiling(Math.Sqrt(w * w + h * h));
        int bestStart = 0, bestEnd = -1, start = int.MinValue, last = int.MinValue;
        for (int k = -L; k <= L; k++)
        {
            double px = x0 - k * s, py = y0 + k * c;
            bool hit = false;
            for (int d = -tolerance; d <= tolerance && !hit; d++)
            {
                int xx = (int)Math.Round(px + d * c), yy = (int)Math.Round(py + d * s);
                if (xx >= 0 && yy >= 0 && xx < w && yy < h && edges[yy, xx]) hit = true;
            }
            if (!hit) continue;
            if (last == int.MinValue || k - last > maxGap) start = k;
            last = k;
            if (last - start > bestEnd - bestStart) { bestStart = start; bestEnd = last; }
        }
        if (bestEnd < bestStart) return null;
        return (((int)Math.Round(x0 - bestStart * s), (int)Math.Round(y0 + bestStart * c)),
                ((int)Math.Round(x0 - bestEnd * s), (int)Math.Round(y0 + bestEnd * c)));
    }

    /// <summary>Polar doğru → Kartezyen y = mx + c (dik doğruda m sonsuz).</summary>
    public static string Describe(HoughLine l)
    {
        double a = l.Theta * Math.PI / 180, s = Math.Sin(a);
        string cart = Math.Abs(s) < 1e-6 ? $"x = {l.Rho / Math.Cos(a):0.#}" : $"y = {-Math.Cos(a) / s:0.###}·x + {l.Rho / s:0.#}";
        return $"ρ = {l.Rho:0}, θ = {l.Theta:0.#}°  ({cart}), oy = {l.Votes}";
    }

    // ------------------------------------------------------------ Daire

    /// <summary>
    /// Daire akümülatörü A[r, b, a]. Notlardaki adımlar: her kenar pikseli için, her r yarıçapında
    /// (x, y) noktasından geçebilecek dairelerin merkezleri a = x − r cos φ, b = y − r sin φ hesaplanır ve oylanır.
    /// useGradient: φ sadece gradyan yönü (±spread) civarında taranır; oy sayısı ve süre çok azalır.
    /// </summary>
    public static int[][,] CircleAccumulator(bool[,] edges, int rMin, int rMax, double[,] gradAngle = null, double spread = 10)
    {
        int h = edges.GetLength(0), w = edges.GetLength(1);
        int nR = rMax - rMin + 1;
        var acc = new int[nR][,];
        for (int i = 0; i < nR; i++) acc[i] = new int[h, w];
        var mark = new int[h, w];   // aynı noktadan aynı merkeze ikinci oyu engeller
        int stamp = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!edges[y, x]) continue;
                for (int ri = 0; ri < nR; ri++)
                {
                    int r = rMin + ri;
                    var a2 = acc[ri];
                    stamp++;
                    double step = 1.0 / r;   // çevrede yaklaşık 1 piksellik adım
                    if (gradAngle == null)
                    {
                        for (double phi = 0; phi < 2 * Math.PI; phi += step) Vote(phi);
                    }
                    else
                    {
                        // Gradyan yönü (ekran y'si aşağı): merkez gradyan doğrultusunda, iki yönde de olabilir
                        double g = -gradAngle[y, x] * Math.PI / 180, sp = spread * Math.PI / 180;
                        for (double phi = g - sp; phi <= g + sp; phi += step) { Vote(phi); Vote(phi + Math.PI); }
                    }

                    void Vote(double phi)
                    {
                        int a = (int)Math.Round(x - r * Math.Cos(phi));
                        int b = (int)Math.Round(y - r * Math.Sin(phi));
                        if (a < 0 || b < 0 || a >= w || b >= h || mark[b, a] == stamp) return;
                        mark[b, a] = stamp;
                        a2[b, a]++;
                    }
                }
            }
        return acc;
    }

    /// <summary>
    /// Akümülatördeki daireler. Büyük daire çevresi daha çok piksel içerdiği için oy, çevre uzunluğuna
    /// (2πr) bölünerek "doluluk oranı" (Score) bulunur; eşik bu oran üzerindedir.
    /// Seçilen dairenin merkezine minDist'ten yakın olan diğer adaylar atılır.
    /// </summary>
    public static List<HoughCircle> CirclePeaks(int[][,] acc, int rMin, double minScore, int maxCircles, int minDist)
    {
        var cand = new List<HoughCircle>();
        int h = acc[0].GetLength(0), w = acc[0].GetLength(1);
        for (int ri = 0; ri < acc.Length; ri++)
        {
            int r = rMin + ri;
            double per = 2 * Math.PI * r;
            var a = acc[ri];
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    int v = a[y, x];
                    double sc = v / per;
                    if (sc < minScore) continue;
                    // 3x3 ve komşu yarıçaplarda yerel en büyük mü?
                    bool max = true;
                    for (int dr = -1; dr <= 1 && max; dr++)
                    {
                        int rj = ri + dr;
                        if (rj < 0 || rj >= acc.Length) continue;
                        double perj = 2 * Math.PI * (rMin + rj);
                        for (int j = -1; j <= 1 && max; j++)
                            for (int i = -1; i <= 1 && max; i++)
                                if ((dr != 0 || i != 0 || j != 0) && acc[rj][y + j, x + i] / perj > sc) max = false;
                    }
                    if (max) cand.Add(new HoughCircle(x, y, r, v, sc));
                }
        }
        cand.Sort((p, q) => q.Score.CompareTo(p.Score));
        var res = new List<HoughCircle>();
        foreach (var c in cand)
        {
            if (res.Count >= maxCircles) break;
            if (res.Any(o => (o.A - c.A) * (o.A - c.A) + (o.B - c.B) * (o.B - c.B) < minDist * minDist)) continue;
            res.Add(c);
        }
        return res;
    }

    /// <summary>Notlardaki daire adımları: gri → Gauss → Canny → A[a,b,r] = 0 → oylama → eşik üstü tepe.</summary>
    public static (bool[,] Edges, int[][,] Acc, List<HoughCircle> Circles) DetectCircles(RgbImage img, int rMin, int rMax,
        double minScore = 0.45, int maxCircles = 20, bool useGradient = true, EdgeSource src = EdgeSource.Canny)
    {
        var e = Edges(img, src);
        double[,] ang = useGradient ? E7.Sobel(Filters.Apply(FilterKind.Gauss, img, 5)).Angle : null;
        var acc = CircleAccumulator(e, rMin, rMax, ang);
        return (e, acc, CirclePeaks(acc, rMin, minScore, maxCircles, Math.Max(4, rMin / 2)));
    }

    /// <summary>Bir yarıçap dilimi için merkezlerin oy resmi (en çok oy alan r).</summary>
    public static int BestRadiusIndex(int[][,] acc)
    {
        int best = 0;
        double bestV = -1;
        for (int i = 0; i < acc.Length; i++) { double v = Max(acc[i]); if (v > bestV) { bestV = v; best = i; } }
        return best;
    }

    // ------------------------------------------------------------ Görüntüleme

    public static int Max(int[,] a)
    {
        int m = 0;
        foreach (int v in a) if (v > m) m = v;
        return m;
    }

    /// <summary>Akümülatör ısı haritası (siyah → kırmızı → sarı → beyaz). logScale ile zayıf oylar da görünür.</summary>
    public static RgbImage AccumulatorImage(int[,] acc, bool logScale = true)
    {
        int h = acc.GetLength(0), w = acc.GetLength(1);
        double max = Max(acc);
        var img = new RgbImage(w, h);
        if (max == 0) return img;
        double lm = Math.Log(1 + max);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double t = logScale ? Math.Log(1 + acc[y, x]) / lm : acc[y, x] / max;
                var (r, g, b) = Heat(t);
                img.SetPixel(x, y, r, g, b);
            }
        return img;
    }

    public static (int, int, int) Heat(double t)
    {
        t = Math.Clamp(t, 0, 1) * 3;
        if (t < 1) return ((int)(255 * t), 0, 0);
        if (t < 2) return (255, (int)(255 * (t - 1)), 0);
        return (255, 255, (int)(255 * (t - 2)));
    }

    /// <summary>Akümülatörü belirtilen boyuta en yakın komşu ile ölçekler (ince θ ekseni görünür olsun diye).</summary>
    public static RgbImage Stretch(RgbImage img, int w, int h)
    {
        var r = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int sx = x * img.Width / w, sy = y * img.Height / h;
                r.SetPixel(x, y, img.R[sy, sx], img.G[sy, sx], img.B[sy, sx]);
            }
        return r;
    }

    /// <summary>Kalın nokta (kare).</summary>
    public static void Dot(RgbImage img, int cx, int cy, int r, int R, int G, int B)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if (x >= 0 && y >= 0 && x < img.Width && y < img.Height) img.SetPixel(x, y, R, G, B);
    }

    /// <summary>Bresenham doğru çizimi (thick: kalınlık).</summary>
    public static void DrawSegment(RgbImage img, int x0, int y0, int x1, int y1, int R, int G, int B, int thick = 1)
    {
        int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
        int half = thick / 2;
        int guard = 0;
        while (guard++ < 100000)
        {
            if (thick <= 1) { if (x0 >= 0 && y0 >= 0 && x0 < img.Width && y0 < img.Height) img.SetPixel(x0, y0, R, G, B); }
            else Dot(img, x0, y0, half, R, G, B);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    /// <summary>Sonsuz doğruyu resim sınırları içinde çizer.</summary>
    public static void DrawLine(RgbImage img, HoughLine l, int R, int G, int B, int thick = 2)
    {
        double a = l.Theta * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
        double x0 = l.Rho * c, y0 = l.Rho * s;
        int L = img.Width + img.Height;
        DrawSegment(img, (int)Math.Round(x0 + L * s), (int)Math.Round(y0 - L * c),
                         (int)Math.Round(x0 - L * s), (int)Math.Round(y0 + L * c), R, G, B, thick);
    }

    public static void DrawCircle(RgbImage img, int a, int b, int r, int R, int G, int B, int thick = 2)
    {
        int n = (int)(2 * Math.PI * r * 2) + 8;
        for (int i = 0; i < n; i++)
        {
            double phi = 2 * Math.PI * i / n;
            for (int t = 0; t < thick; t++)
            {
                int x = (int)Math.Round(a + (r + t - thick / 2) * Math.Cos(phi)), y = (int)Math.Round(b + (r + t - thick / 2) * Math.Sin(phi));
                if (x >= 0 && y >= 0 && x < img.Width && y < img.Height) img.SetPixel(x, y, R, G, B);
            }
        }
    }

    /// <summary>Bulunan doğruları resmin üzerine çizer: sonsuz doğru sarı ince, kenar parçası kırmızı kalın.</summary>
    public static RgbImage Overlay(RgbImage img, bool[,] edges, List<HoughLine> lines, bool segments = true)
    {
        var r = img.Clone();
        foreach (var l in lines)
        {
            DrawLine(r, l, 255, 220, 0, 1);
            if (segments && Segment(edges, l) is { } seg)
                DrawSegment(r, seg.P0.X, seg.P0.Y, seg.P1.X, seg.P1.Y, 230, 0, 0, 3);
        }
        return r;
    }

    public static RgbImage Overlay(RgbImage img, List<HoughCircle> circles)
    {
        var r = img.Clone();
        foreach (var c in circles)
        {
            DrawCircle(r, c.A, c.B, c.R, 0, 230, 0, 2);
            Dot(r, c.A, c.B, 1, 230, 0, 0);
        }
        return r;
    }

    /// <summary>Polar akümülatör resmine bulunan tepeleri yeşil kare ile işaretler.</summary>
    public static RgbImage MarkPeaks(RgbImage accImg, List<HoughLine> lines, int diag, double thetaStep)
    {
        var r = accImg.Clone();
        foreach (var l in lines)
        {
            int x = (int)Math.Round(l.Theta / thetaStep), y = (int)Math.Round(l.Rho + diag);
            for (int k = -4; k <= 4; k++)
            {
                foreach (var (px, py) in new[] { (x + k, y - 4), (x + k, y + 4), (x - 4, y + k), (x + 4, y + k) })
                    if (px >= 0 && py >= 0 && px < r.Width && py < r.Height) r.SetPixel(px, py, 0, 255, 0);
            }
        }
        return r;
    }
}
