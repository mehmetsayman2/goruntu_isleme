using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>Kenar bulma sonucu: büyüklük ve yön (derece, y yukarı pozitif, 0..360).</summary>
public sealed class EdgeResult
{
    public double[,] Magnitude { get; init; }
    public double[,] Angle { get; init; }
    public int Width => Magnitude.GetLength(1);
    public int Height => Magnitude.GetLength(0);
}

/// <summary>Hafta 7: kenar bulma algoritmaları.</summary>
public static class Week7Algorithms
{
    // ------------------------------------------------------------ Yardımcılar
    public static double[,] Gray(RgbImage img)
    {
        var g = new double[img.Height, img.Width];
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
                g[y, x] = 0.299 * img.R[y, x] + 0.587 * img.G[y, x] + 0.114 * img.B[y, x];
        return g;
    }

    private static double At(double[,] g, int x, int y)
        => g[Math.Clamp(y, 0, g.GetLength(0) - 1), Math.Clamp(x, 0, g.GetLength(1) - 1)];

    /// <summary>3x3 (veya nxn) çekirdeği tek kanallı resme uygular (normalize etmeden).</summary>
    public static double[,] Apply(double[,] g, double[,] k)
    {
        int h = g.GetLength(0), w = g.GetLength(1), n = k.GetLength(0), r = n / 2;
        var o = new double[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double s = 0;
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                        s += k[j, i] * At(g, x + i - r, y + j - r);
                o[y, x] = s;
            }
        return o;
    }

    /// <summary>Değerleri en büyüğüne göre 0..255'e ölçekleyip gri resim yapar (gain ile parlatılabilir).</summary>
    public static RgbImage ToImage(double[,] m, double gain = 1.0)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        double max = 1e-9;
        foreach (double v in m) max = Math.Max(max, Math.Abs(v));
        var img = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                img.SetGray(x, y, (int)(Math.Abs(m[y, x]) / max * 255 * gain));
        return img;
    }

    // ------------------------------------------------------------ Gradyan tabanlı
    public static readonly double[,] SobelX = { { -1, 0, 1 }, { -2, 0, 2 }, { -1, 0, 1 } };
    public static readonly double[,] SobelY = { { -1, -2, -1 }, { 0, 0, 0 }, { 1, 2, 1 } };
    public static readonly double[,] PrewittX = { { -1, 0, 1 }, { -1, 0, 1 }, { -1, 0, 1 } };
    public static readonly double[,] PrewittY = { { -1, -1, -1 }, { 0, 0, 0 }, { 1, 1, 1 } };

    /// <summary>
    /// İki matrisli gradyan: Gx ve Gy. Büyüklük = √(Gx² + Gy²), yön = atan2(-Gy, Gx)
    /// (ekranda y aşağı doğru arttığı için Gy'nin işareti çevrilir; açı matematikteki gibi saat yönü tersine artar).
    /// </summary>
    public static EdgeResult Gradient(double[,] g, double[,] kx, double[,] ky)
    {
        var gx = Apply(g, kx);
        var gy = Apply(g, ky);
        int h = g.GetLength(0), w = g.GetLength(1);
        var mag = new double[h, w];
        var ang = new double[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                mag[y, x] = Math.Sqrt(gx[y, x] * gx[y, x] + gy[y, x] * gy[y, x]);
                double a = Math.Atan2(-gy[y, x], gx[y, x]) * 180 / Math.PI;
                ang[y, x] = a < 0 ? a + 360 : a;
            }
        return new EdgeResult { Magnitude = mag, Angle = ang };
    }

    public static EdgeResult Sobel(RgbImage img) => Gradient(Gray(img), SobelX, SobelY);
    public static EdgeResult Prewitt(RgbImage img) => Gradient(Gray(img), PrewittX, PrewittY);

    public static double[,] Roberts(RgbImage img)
    {
        var g = Gray(img);
        int h = g.GetLength(0), w = g.GetLength(1);
        var o = new double[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double a = At(g, x, y) - At(g, x + 1, y + 1), b = At(g, x + 1, y) - At(g, x, y + 1);
                o[y, x] = Math.Sqrt(a * a + b * b);
            }
        return o;
    }

    public static double[,] Laplace(RgbImage img)
        => Apply(Gray(img), new double[,] { { 0, -1, 0 }, { -1, 4, -1 }, { 0, -1, 0 } });

    /// <summary>Gauss'un Laplace'ı (LoG): önce Gauss ile gürültü azaltılır, sonra Laplace.</summary>
    public static double[,] LoG(RgbImage img)
        => Laplace(Filters.Apply(FilterKind.Gauss, img, 5));

    /// <summary>Bulanıklaştırma ile kenar bulma: |orijinal - bulanık| (bulanık resim kenarları kaybeder, fark kenarları verir).</summary>
    public static double[,] BlurEdge(RgbImage img, int n = 3)
    {
        var g = Gray(img);
        var b = Gray(Filters.Apply(FilterKind.Mean, img, n));
        int h = g.GetLength(0), w = g.GetLength(1);
        var o = new double[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[y, x] = Math.Abs(g[y, x] - b[y, x]);
        return o;
    }

    /// <summary>Aşındırma ile kenar bulma: orijinal - aşındırılmış (3x3 en küçük değer). Nesnenin iç sınırı kalır.</summary>
    public static double[,] ErosionEdge(RgbImage img)
    {
        var g = Gray(img);
        int h = g.GetLength(0), w = g.GetLength(1);
        var o = new double[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double min = double.MaxValue;
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) min = Math.Min(min, At(g, x + i, y + j));
                o[y, x] = g[y, x] - min;
            }
        return o;
    }

    // ------------------------------------------------------------ Canny
    /// <summary>
    /// Canny kenar bulma (5 adım):
    ///  1) Gauss 5x5 ile gürültü azaltma,
    ///  2) Sobel ile büyüklük ve yön,
    ///  3) Maksimum olmayanları bastırma: piksel, gradyan yönündeki iki komşusundan büyük değilse silinir (ince kenar),
    ///  4) Çift eşik: yüksek eşiğin üstü "güçlü", alçak ile yüksek arası "zayıf" kenar,
    ///  5) Histerezis: zayıf kenarlar sadece güçlü bir kenara bağlıysa tutulur.
    /// Eşikler en büyük gradyanın yüzdesidir.
    /// </summary>
    public static bool[,] Canny(RgbImage img, double lowRatio = 0.08, double highRatio = 0.2)
    {
        var blurred = Filters.Apply(FilterKind.Gauss, img, 5);
        var e = Sobel(blurred);
        int h = e.Height, w = e.Width;
        var mag = e.Magnitude;

        // 3) Maksimum olmayanları bastırma
        var nms = new double[h, w];
        double max = 0;
        for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                double a = e.Angle[y, x] % 180;
                int dx, dy;   // gradyan yönündeki komşu (ekran koordinatı: y aşağı)
                if (a < 22.5 || a >= 157.5) { dx = 1; dy = 0; }
                else if (a < 67.5) { dx = 1; dy = -1; }
                else if (a < 112.5) { dx = 0; dy = -1; }
                else { dx = -1; dy = -1; }
                double m = mag[y, x];
                if (m >= mag[y + dy, x + dx] && m >= mag[y - dy, x - dx]) { nms[y, x] = m; max = Math.Max(max, m); }
            }

        // 4) Çift eşik ve 5) histerezis (güçlü kenarlardan başlayıp bağlı zayıf kenarları ekleme)
        double high = max * highRatio, low = max * lowRatio;
        var edge = new bool[h, w];
        var stack = new Stack<(int, int)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (nms[y, x] >= high) { edge[y, x] = true; stack.Push((x, y)); }
        while (stack.Count > 0)
        {
            var (x, y) = stack.Pop();
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int nx = x + i, ny = y + j;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || edge[ny, nx]) continue;
                    if (nms[ny, nx] >= low) { edge[ny, nx] = true; stack.Push((nx, ny)); }
                }
        }
        return edge;
    }

    public static RgbImage BoolImage(bool[,] b)
    {
        int h = b.GetLength(0), w = b.GetLength(1);
        var img = new RgbImage(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) img.SetGray(x, y, b[y, x] ? 255 : 0);
        return img;
    }

    // ------------------------------------------------------------ Pusula (Compass) şablonları
    /// <summary>3x3 matrisin dış halkasını saat yönünde bir adım (45°) döndürür.</summary>
    public static int[,] RotateRing(int[,] k)
    {
        (int r, int c)[] ring = { (0, 0), (0, 1), (0, 2), (1, 2), (2, 2), (2, 1), (2, 0), (1, 0) };
        var o = (int[,])k.Clone();
        for (int i = 0; i < 8; i++)
        {
            var from = ring[i]; var to = ring[(i + 1) % 8];
            o[to.r, to.c] = k[from.r, from.c];
        }
        return o;
    }

    /// <summary>Temel matristen 45° aralıklarla 8 yönlü şablon listesi oluşturur (List&lt;int[,]&gt;).</summary>
    public static List<int[,]> CompassTemplates(int[,] baseKernel)
    {
        var list = new List<int[,]> { baseKernel };
        for (int i = 1; i < 8; i++) list.Add(RotateRing(list[i - 1]));
        return list;
    }

    public static readonly (string Name, int[,] Base)[] CompassTypes =
    {
        ("Kirsch", new[,] { { 5, 5, 5 }, { -3, 0, -3 }, { -3, -3, -3 } }),
        ("Robinson (Sobel pusula)", new[,] { { 1, 2, 1 }, { 0, 0, 0 }, { -1, -2, -1 } }),
        ("Prewitt pusula", new[,] { { 1, 1, 1 }, { 0, 0, 0 }, { -1, -1, -1 } }),
        ("Compass", new[,] { { 1, 1, 1 }, { 1, -2, 1 }, { -1, -1, -1 } }),
    };

    /// <summary>
    /// Notlardaki programda 8 şablon tek bir 8x9 dizide satır satır duruyordu (Matris[i, 0..8]).
    /// Bu yardımcı o biçimi List&lt;int[,]&gt; (8 tane 3x3 matris) yapısına çevirir.
    /// </summary>
    public static List<int[,]> FromFlatRows(int[,] rows)
    {
        var list = new List<int[,]>();
        for (int t = 0; t < rows.GetLength(0); t++)
        {
            var k = new int[3, 3];
            for (int i = 0; i < 9; i++) k[i / 3, i % 3] = rows[t, i];
            list.Add(k);
        }
        return list;
    }

    /// <summary>Notlardaki programda etkin olan matris dizisi ("Robinson Matrisi" adıyla; aslında Prewitt pusula şablonları).</summary>
    public static readonly int[,] NotesRobinsonRows =
    {
        { -1, 0, 1, -1, 0, 1, -1, 0, 1 }, { 0, 1, 1, -1, 0, 1, -1, -1, 0 }, { 1, 1, 1, 0, 0, 0, -1, -1, -1 }, { 1, 1, 0, 1, 0, -1, 0, -1, -1 },
        { 1, 0, -1, 1, 0, -1, 1, 0, -1 }, { 0, -1, -1, 1, 0, -1, 1, 1, 0 }, { -1, -1, -1, 0, 0, 0, 1, 1, 1 }, { -1, -1, 0, -1, 0, 1, 0, 1, 1 },
    };

    /// <summary>
    /// Şablonun "baktığı" yön (derece, y yukarı): ağırlıkların konuma göre toplamı
    /// Σ K(i,j)·(dx, -dy). Pozitif ağırlıklar hangi taraftaysa gradyan o yöndedir.
    /// </summary>
    public static double TemplateDirection(int[,] k)
    {
        double sx = 0, sy = 0;
        for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) { sx += k[r, c] * (c - 1); sy += k[r, c] * -(r - 1); }
        double a = Math.Atan2(sy, sx) * 180 / Math.PI;
        return a < 0 ? a + 360 : a;
    }

    /// <summary>
    /// Pusula kenar bulma: 8 şablonun her biri uygulanır, en büyük cevap büyüklük,
    /// o şablonun yönü pikselin yönü olur (45°'lik adımlarla).
    /// </summary>
    public static EdgeResult Compass(RgbImage img, List<int[,]> templates)
    {
        var g = Gray(img);
        int h = g.GetLength(0), w = g.GetLength(1);
        var mag = new double[h, w];
        var ang = new double[h, w];
        var dirs = templates.Select(TemplateDirection).ToArray();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double best = double.MinValue; int bi = 0;
                for (int t = 0; t < templates.Count; t++)
                {
                    var k = templates[t];
                    double s = 0;
                    for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) s += k[j, i] * At(g, x + i - 1, y + j - 1);
                    if (s > best) { best = s; bi = t; }
                }
                mag[y, x] = Math.Max(0, best);
                ang[y, x] = dirs[bi];
            }
        return new EdgeResult { Magnitude = mag, Angle = ang };
    }

    /// <summary>
    /// Kenarları yönlerine göre renklendirir: ton (hue) = açı. Büyüklüğü en büyüğün 'threshold' oranından
    /// küçük pikseller siyah kalır.
    /// </summary>
    public static RgbImage ColorByAngle(EdgeResult e, double threshold = 0.15)
    {
        double max = 0;
        foreach (double v in e.Magnitude) max = Math.Max(max, v);
        var img = new RgbImage(e.Width, e.Height);
        for (int y = 0; y < e.Height; y++)
            for (int x = 0; x < e.Width; x++)
            {
                double m = e.Magnitude[y, x] / max;
                if (m < threshold) continue;
                var (r, g, b) = ColorSpace.HslToRgb(AngleHue(e.Angle[y, x]), 1, 0.5);
                img.SetPixel(x, y, r, g, b);
            }
        return img;
    }

    /// <summary>Açının (0..360) renk tonu: lejant ile aynı eşleme.</summary>
    public static double AngleHue(double angle) => angle % 360;

    // ------------------------------------------------------------ Ödev 5: çizgi açısı
    /// <summary>
    /// Sobel ile çizgi açısı: tüm kenar piksellerinin gradyanları "yapı tensörü" ile toplanır.
    /// Gradyan yönü θg = ½·atan2(2ΣGxGy, Σ(Gx² - Gy²)); çizgi gradyana diktir: açı = θg + 90° (0..180).
    /// Açılar iki katına çıkarılarak toplandığı için zıt yönlü gradyanlar (çizginin iki kenarı) birbirini götürmez.
    /// </summary>
    public static double LineAngleSobel(RgbImage img)
    {
        var g = Gray(img);
        var gx = Apply(g, SobelX);
        var gy = Apply(g, SobelY);
        double sxx = 0, syy = 0, sxy = 0;
        for (int y = 0; y < g.GetLength(0); y++)
            for (int x = 0; x < g.GetLength(1); x++)
            {
                double a = gx[y, x], b = -gy[y, x];
                sxx += a * a; syy += b * b; sxy += a * b;
            }
        double theta = 0.5 * Math.Atan2(2 * sxy, sxx - syy) * 180 / Math.PI;
        return Norm180(theta + 90);
    }

    /// <summary>
    /// Pusula (8 matris) ile çizgi açısı: her pikselde 8 şablonun cevabı hesaplanır, en büyük cevabı veren şablonun
    /// yönü (45°'nin katı) alınır ve iki komşu şablonun cevabı ile parabol uydurularak 45°'nin arası da bulunur.
    /// Yönler cevap büyüklüğü ile ağırlıklı ortalanır (iki katı açı ile; çizginin iki kenarı zıt yönlüdür). Çizgi = yön + 90°.
    /// </summary>
    public static double LineAngleCompass(RgbImage img, List<int[,]> templates)
    {
        var g = Gray(img);
        int h = g.GetLength(0), w = g.GetLength(1), n = templates.Count;
        var dirs = templates.Select(TemplateDirection).ToArray();
        double step = 360.0 / n;
        // Şablon sırası saat yönünde (yön her adımda 45° azalır)
        double sign = Math.Abs(Norm360(dirs[0] - dirs[1]) - step) < 1 ? -1 : 1;
        var resp = new double[n];
        var mags = new double[h, w];
        var angs = new double[h, w];
        double max = 0;
        for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int bi = 0;
                for (int t = 0; t < n; t++)
                {
                    var k = templates[t];
                    double s = 0;
                    for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) s += k[j, i] * g[y + j - 1, x + i - 1];
                    resp[t] = s;
                    if (s > resp[bi]) bi = t;
                }
                double r0 = resp[bi], rm = resp[(bi + n - 1) % n], rp = resp[(bi + 1) % n];
                if (r0 <= 0) continue;
                double den = rm - 2 * r0 + rp;
                double delta = den < 0 ? Math.Clamp(0.5 * (rm - rp) / den, -0.5, 0.5) : 0;   // parabol tepe noktası
                mags[y, x] = r0;
                angs[y, x] = dirs[bi] + sign * delta * step;
                max = Math.Max(max, r0);
            }
        double sc = 0, ss = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double m = mags[y, x];
                if (m < max * 0.2) continue;
                double a2 = 2 * angs[y, x] * Math.PI / 180;
                sc += m * Math.Cos(a2); ss += m * Math.Sin(a2);
            }
        double theta = 0.5 * Math.Atan2(ss, sc) * 180 / Math.PI;
        return Norm180(theta + 90);
    }

    /// <summary>
    /// Dağınık (noktalı) çizgiler için ön işlem: iki kez ortalama filtre. Tek tek noktalar birleşip bir şerit olur;
    /// böylece kenarlar noktaların değil şeridin yönünü verir.
    /// </summary>
    public static RgbImage SmoothForLine(RgbImage img, int n)
        => n <= 1 ? img : Filters.Apply(FilterKind.Mean, Filters.Apply(FilterKind.Mean, img, n), n);

    public static double Norm360(double a) { a %= 360; return a < 0 ? a + 360 : a; }

    public static double Norm180(double a) { a %= 180; return a < 0 ? a + 180 : a; }

    // ------------------------------------------------------------ Ödev 6: şablon listesi ile (notlardaki program)
    /// <summary>
    /// Notlardaki programın okunaklı hali: 8 şablon (List&lt;int[,]&gt;) her piksele uygulanır,
    /// en büyük mutlak cevap eşikten büyükse piksel sarı, değilse siyah olur.
    /// </summary>
    public static RgbImage TemplateEdgeYellow(RgbImage inputImage, List<int[,]> templates, int threshold)
    {
        int width = inputImage.Width, height = inputImage.Height;
        var outputImage = new RgbImage(width, height);
        var neighbours = new int[3, 3];
        for (int x = 1; x < width - 1; x++)          // kenardan 1 piksel içeriden başla (şablonun yarısı)
            for (int y = 1; y < height - 1; y++)
            {
                for (int j = 0; j < 3; j++)          // 3x3 komşuların gri değerleri (R+G+B)/3
                    for (int i = 0; i < 3; i++)
                        neighbours[j, i] = (inputImage.R[y + j - 1, x + i - 1] + inputImage.G[y + j - 1, x + i - 1] + inputImage.B[y + j - 1, x + i - 1]) / 3;

                int maxResponse = 0;
                foreach (var template in templates)  // listedeki her şablon için
                {
                    int response = 0;
                    for (int j = 0; j < 3; j++)
                        for (int i = 0; i < 3; i++)
                            response += template[j, i] * neighbours[j, i];
                    response = Math.Abs(response);
                    if (response > maxResponse) maxResponse = response;
                }
                if (maxResponse > threshold) outputImage.SetPixel(x, y, 255, 255, 0);   // sarı
            }
        return outputImage;
    }

    // ------------------------------------------------------------ Araştırma: içerik tabanlı ölçekleme
    /// <summary>
    /// İçerik tabanlı ölçekleme (seam carving): enerji = Sobel büyüklüğü. Dinamik programlama ile
    /// yukarıdan aşağıya toplam enerjisi en küçük olan 8-bağlantılı dikey yol (dikiş) bulunur ve silinir.
    /// İstenen genişliğe kadar tekrarlanır. Önemli (kenarlı) bölgeler korunur, düz bölgeler daralır.
    /// </summary>
    public static (RgbImage Result, RgbImage Seams, RgbImage Energy) SeamCarve(RgbImage src, int removeCount)
    {
        var img = src.Clone();
        int h = src.Height;
        // Silinen dikişleri orijinal üzerinde göstermek için her pikselin orijinal x'ini tut
        var origX = new int[h][];
        for (int y = 0; y < h; y++) origX[y] = Enumerable.Range(0, src.Width).ToArray();
        var seamMark = new bool[h, src.Width];
        RgbImage firstEnergy = null;

        for (int s = 0; s < removeCount && img.Width > 2; s++)
        {
            var e = Sobel(img).Magnitude;
            if (firstEnergy == null) firstEnergy = ToImage(e, 2);
            int w = img.Width;
            var cost = new double[h, w];
            for (int x = 0; x < w; x++) cost[0, x] = e[0, x];
            for (int y = 1; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double best = cost[y - 1, x];
                    if (x > 0) best = Math.Min(best, cost[y - 1, x - 1]);
                    if (x < w - 1) best = Math.Min(best, cost[y - 1, x + 1]);
                    cost[y, x] = e[y, x] + best;
                }
            // En alttaki en küçük toplamdan geriye doğru dikişi bul
            var seam = new int[h];
            int bx = 0;
            for (int x = 1; x < w; x++) if (cost[h - 1, x] < cost[h - 1, bx]) bx = x;
            seam[h - 1] = bx;
            for (int y = h - 2; y >= 0; y--)
            {
                int px = seam[y + 1], best = px;
                if (px > 0 && cost[y, px - 1] < cost[y, best]) best = px - 1;
                if (px < w - 1 && cost[y, px + 1] < cost[y, best]) best = px + 1;
                seam[y] = best;
            }
            // Dikişi sil
            var next = new RgbImage(w - 1, h);
            for (int y = 0; y < h; y++)
            {
                seamMark[y, origX[y][seam[y]]] = true;
                var ox = new int[w - 1];
                for (int x = 0, nx = 0; x < w; x++)
                {
                    if (x == seam[y]) continue;
                    next.R[y, nx] = img.R[y, x]; next.G[y, nx] = img.G[y, x]; next.B[y, nx] = img.B[y, x];
                    ox[nx] = origX[y][x];
                    nx++;
                }
                origX[y] = ox;
            }
            img = next;
        }
        var seams = src.Clone();
        for (int y = 0; y < h; y++) for (int x = 0; x < src.Width; x++) if (seamMark[y, x]) seams.SetPixel(x, y, 255, 0, 0);
        return (img, seams, firstEnergy ?? ToImage(Sobel(src).Magnitude, 2));
    }
}
