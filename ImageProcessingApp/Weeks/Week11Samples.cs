using ImageProcessingApp.Core;
using H = ImageProcessingApp.Weeks.Week11Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 11 örnek resimleri (Hough): beyaz zemin üzerinde siyah noktalar / çizgiler, kesik ve gürültülü şekiller, daireler.</summary>
public static class Week11Samples
{
    private static RgbImage White(int w, int h)
    {
        var img = new RgbImage(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) img.SetGray(x, y, 255);
        return img;
    }

    /// <summary>Notlardaki slayt 3: bir doğru üzerinde olan ve olmayan birkaç siyah nokta.</summary>
    public static RgbImage Points(bool onOneLine)
    {
        var img = White(200, 200);
        if (onOneLine)
            foreach (int x in new[] { 30, 70, 110, 150 }) H.Dot(img, x, (int)(0.5 * x + 40), 1, 0, 0, 0);   // y = 0.5x + 40
        else
            foreach (var (x, y) in new[] { (50, 60), (130, 60), (50, 140), (130, 140) }) H.Dot(img, x, y, 1, 0, 0, 0);
        return img;
    }

    /// <summary>Notlardaki program resmi: beyaz zeminde tek siyah çizgi (y = m·x + c).</summary>
    public static RgbImage SingleLine(double m = 0.6, double c = 30, int w = 200, int h = 200)
    {
        var img = White(w, h);
        for (int x = 10; x < w - 10; x++)
        {
            int y = (int)Math.Round(m * x + c);
            if (y >= 0 && y < h) img.SetGray(x, y, 0);
        }
        return img;
    }

    /// <summary>
    /// Kesik ve gürültülü doğrular: Hough'un boşluk ve gürültüye toleransını göstermek için.
    /// Bir üçgen, bir kesik çizgi, bir yol şeridi gibi iki eğik çizgi ve rastgele gürültü noktaları.
    /// </summary>
    public static RgbImage Lines(int seed, double noise = 0.01, bool gaps = true)
    {
        const int w = 480, h = 360;
        var img = White(w, h);
        var rnd = new Random(seed);
        void Seg(int x0, int y0, int x1, int y1, int dash)
        {
            int n = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            for (int i = 0; i <= n; i++)
            {
                if (gaps && dash > 0 && (i / dash) % 2 == 1) continue;
                int x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
                H.Dot(img, x, y, 1, 30, 30, 30);
            }
        }
        // Üçgen
        Seg(60, 300, 200, 60, 0);
        Seg(200, 60, 300, 300, 14);
        Seg(60, 300, 300, 300, 0);
        // Yol şeritleri gibi iki eğik kesik çizgi
        Seg(330, 340, 400, 40, 20);
        Seg(470, 340, 420, 40, 20);
        // Yatay kesik çizgi
        Seg(20, 30, 180, 30, 8);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (rnd.NextDouble() < noise) img.SetGray(x, y, 0);
        return img;
    }

    /// <summary>
    /// Farklı yarıçaplı daireler; bazıları kesik (yay), biri kısmen başka bir daire ile örtüşüyor.
    /// truth: gerçek merkez ve yarıçaplar.
    /// </summary>
    public static RgbImage Circles(int seed, out List<(int A, int B, int R)> truth, double noise = 0.004)
    {
        const int w = 480, h = 360;
        var img = new RgbImage(w, h);
        var rnd = new Random(seed);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                img.SetGray(x, y, RgbImage.Clamp(225 - y / 8 + rnd.Next(-6, 7)));
        truth = new List<(int, int, int)>();
        var specs = new (int A, int B, int R, int Gray, bool Ring, double Missing)[]
        {
            (100, 100, 55, 70, false, 0),
            (240, 110, 40, 110, false, 0),
            (290, 140, 35, 60, false, 0),       // öncekiyle örtüşüyor
            (390, 90, 50, 40, true, 0.35),      // yay: çevrenin %35'i eksik
            (120, 260, 30, 90, false, 0),
            (260, 270, 60, 50, true, 0),
            (400, 260, 25, 80, false, 0),
        };
        foreach (var s in specs)
        {
            int a = s.A + rnd.Next(-6, 7), b = s.B + rnd.Next(-6, 7);
            truth.Add((a, b, s.R));
            for (int y = b - s.R - 3; y <= b + s.R + 3; y++)
                for (int x = a - s.R - 3; x <= a + s.R + 3; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    double d = Math.Sqrt((x - a) * (x - a) + (y - b) * (y - b));
                    double ang = (Math.Atan2(y - b, x - a) + Math.PI) / (2 * Math.PI);
                    bool inside = s.Ring ? Math.Abs(d - s.R) <= 2 : d <= s.R;
                    if (inside && ang >= s.Missing) img.SetGray(x, y, s.Gray + rnd.Next(-5, 6));
                }
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (rnd.NextDouble() < noise) img.SetGray(x, y, rnd.Next(2) == 0 ? 0 : 255);
        return img;
    }
}
