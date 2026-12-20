using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>
/// Hafta 8 için örnek (yapay) resimler: beyaz zeminde ceviz / fındık, kağıt üzerinde paralar,
/// düz duvar önünde kişi ve manzara. Kendi fotoğrafınız yoksa algoritmaları denemek için kullanılır.
/// </summary>
public static class Week8Samples
{
    private static void Paper(RgbImage img, Random r, int baseR = 236, int baseG = 234, int baseB = 228)
    {
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                // Hafif ışık farkı ve gürültü
                double light = 1 - 0.06 * ((double)x / img.Width) - 0.04 * ((double)y / img.Height);
                int n = r.Next(-4, 5);
                img.SetPixel(x, y, RgbImage.Clamp(baseR * light + n), RgbImage.Clamp(baseG * light + n), RgbImage.Clamp(baseB * light + n));
            }
    }

    private static void Darken(RgbImage img, int cx, int cy, double rx, double ry, double amount)
    {
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
            for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
            {
                if (x < 0 || y < 0 || x >= img.Width || y >= img.Height) continue;
                double d = (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry);
                if (d > 1) continue;
                double f = 1 - amount * (1 - d * 0.5);
                img.SetPixel(x, y, RgbImage.Clamp(img.R[y, x] * f), RgbImage.Clamp(img.G[y, x] * f), RgbImage.Clamp(img.B[y, x] * f));
            }
    }

    private static List<(int X, int Y, int R)> Place(Random r, int w, int h, IEnumerable<int> radii)
    {
        var placed = new List<(int, int, int)>();
        foreach (int rad in radii)
            for (int tries = 0; tries < 500; tries++)
            {
                int x = r.Next(rad + 8, w - rad - 8), y = r.Next(rad + 8, h - rad - 8);
                if (placed.All(p => Math.Sqrt((p.Item1 - x) * (p.Item1 - x) + (p.Item2 - y) * (p.Item2 - y)) > p.Item3 + rad + 10))
                {
                    placed.Add((x, y, rad));
                    break;
                }
            }
        return placed;
    }

    /// <summary>Beyaz zemin üzerinde ceviz (büyük, kırışık) ve fındık (küçük) ile hafif gölgeler ve toz noktaları.</summary>
    public static RgbImage Nuts(int seed, int walnuts = -1, int hazelnuts = -1)
    {
        var r = new Random(seed);
        var img = new RgbImage(640, 480);
        Paper(img, r, 240, 240, 238);
        if (walnuts < 0) walnuts = r.Next(2, 6);
        if (hazelnuts < 0) hazelnuts = r.Next(3, 9);
        var radii = Enumerable.Repeat(0, walnuts).Select(_ => r.Next(38, 46))
            .Concat(Enumerable.Repeat(0, hazelnuts).Select(_ => r.Next(17, 22))).ToList();
        var spots = Place(r, img.Width, img.Height, radii);
        foreach (var (cx, cy, rad) in spots) Darken(img, cx + 5, cy + 6, rad, rad * 0.92, 0.12);   // gölge
        foreach (var (cx, cy, rad) in spots)
        {
            bool walnut = rad >= 30;
            double rx = rad, ry = rad * (walnut ? 0.88 : 0.95), rot = r.NextDouble() * Math.PI;
            for (int y = cy - rad - 1; y <= cy + rad + 1; y++)
                for (int x = cx - rad - 1; x <= cx + rad + 1; x++)
                {
                    double dx = x - cx, dy = y - cy;
                    double u = dx * Math.Cos(rot) + dy * Math.Sin(rot), v = -dx * Math.Sin(rot) + dy * Math.Cos(rot);
                    double d = u * u / (rx * rx) + v * v / (ry * ry);
                    if (d > 1) continue;
                    double shade = 1 - 0.35 * d + 0.15 * (-u - v) / rad;
                    double cr, cg, cb;
                    if (walnut)
                    {
                        // Kırışık ceviz kabuğu: sinüs desenleri ile koyu oluklar
                        double wr = Math.Sin(u * 0.45 + Math.Sin(v * 0.2) * 2) * Math.Sin(v * 0.35 + Math.Sin(u * 0.15) * 2);
                        double k = wr > 0.55 ? 0.6 : 1;
                        cr = 170 * k; cg = 125 * k; cb = 75 * k;
                    }
                    else
                    {
                        bool cap = v < -ry * 0.55;
                        cr = cap ? 205 : 145; cg = cap ? 175 : 85; cb = cap ? 130 : 40;
                    }
                    int n = r.Next(-6, 7);
                    img.SetPixel(x, y, RgbImage.Clamp(cr * shade + n), RgbImage.Clamp(cg * shade + n), RgbImage.Clamp(cb * shade + n));
                }
        }
        // Toz / küçük noktasal lekeler
        for (int i = 0; i < 25; i++) Darken(img, r.Next(img.Width), r.Next(img.Height), r.Next(1, 3), r.Next(1, 3), 0.45);
        return img;
    }

    /// <summary>
    /// Kağıt üzerinde 25 kr, 50 kr ve 1 TL'ler (gerçek çap oranlarıyla, 4 piksel / mm).
    /// Tura yüzünde ortada portre benzeri yoğun desen, yazı yüzünde büyük rakam benzeri çizgiler vardır.
    /// </summary>
    public static RgbImage Coins(int seed, out List<(string Name, bool Tura, int X, int Y)> truth)
    {
        var r = new Random(seed);
        var img = new RgbImage(720, 520);
        Paper(img, r, 246, 246, 244);
        const double scale = 4.0;
        int count = r.Next(5, 10);
        var kinds = Enumerable.Range(0, count).Select(_ => r.Next(3)).ToList();
        var spots = Place(r, img.Width, img.Height, kinds.Select(k => (int)(Week8Algorithms.Coins[k].Diameter * scale / 2)));
        truth = new List<(string, bool, int, int)>();
        for (int c = 0; c < spots.Count; c++)
        {
            var (cx, cy, rad) = spots[c];
            int kind = kinds[c];
            bool tura = r.Next(2) == 0;
            truth.Add((Week8Algorithms.Coins[kind].Name, tura, cx, cy));
            Darken(img, cx + 3, cy + 4, rad, rad, 0.10);
            double rot = r.NextDouble() * Math.PI * 2;
            for (int y = cy - rad; y <= cy + rad; y++)
                for (int x = cx - rad; x <= cx + rad; x++)
                {
                    double dx = x - cx, dy = y - cy, d = Math.Sqrt(dx * dx + dy * dy) / rad;
                    if (d > 1) continue;
                    double u = (dx * Math.Cos(rot) + dy * Math.Sin(rot)) / rad, v = (-dx * Math.Sin(rot) + dy * Math.Cos(rot)) / rad;
                    // Para rengi: 1 TL çift renkli (dış sarı, iç gümüş), 50 kr gümüş, 25 kr sarı
                    (double R, double G, double B) baseC = kind switch
                    {
                        2 => d > 0.72 ? (205, 175, 95) : (190, 190, 185),
                        1 => (185, 185, 182),
                        _ => (200, 168, 90),
                    };
                    double k = 1 - 0.18 * d;
                    if (d > 0.93) k *= 0.8;                              // kabartmalı kenar
                    else if (d > 0.74 && d < 0.88)
                    {
                        // çevredeki yazı (her iki yüzde de)
                        double ang = Math.Atan2(v, u);
                        if (Math.Sin(ang * 40) > 0.4 && Math.Sin(ang * 3 + 1) > -0.6) k *= 0.7;
                    }
                    else if (d <= 0.72)
                    {
                        if (tura)
                        {
                            // Portre: ortada sola bakan yüz silueti, saç çizgileri
                            double hx = u + 0.05, hy = v + 0.05;
                            double head = hx * hx / 0.16 + hy * hy / 0.25;
                            if (head < 1 && Math.Sin((hx * 3 + hy) * 22) > 0.2) k *= 0.72;
                            if (Math.Abs(head - 1) < 0.08) k *= 0.6;
                        }
                        else
                        {
                            // Yazı yüzü: büyük rakam benzeri birkaç kalın çizgi ve yaprak deseni
                            bool stroke = (Math.Abs(u + 0.25) < 0.07 && v > -0.45 && v < 0.35)
                                          || (Math.Abs(Math.Sqrt((u - 0.2) * (u - 0.2) + v * v) - 0.25) < 0.06)
                                          || (v > 0.45 && v < 0.52 && Math.Abs(u) < 0.4);
                            if (stroke) k *= 0.65;
                        }
                    }
                    int n = r.Next(-5, 6);
                    img.SetPixel(x, y, RgbImage.Clamp(baseC.R * k + n), RgbImage.Clamp(baseC.G * k + n), RgbImage.Clamp(baseC.B * k + n));
                }
        }
        return img;
    }

    /// <summary>Düz duvar önünde basit bir kişi figürü.</summary>
    public static RgbImage Person()
    {
        var r = new Random(3);
        var img = new RgbImage(480, 600);
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                double l = 1 - 0.12 * Math.Abs(x - 240) / 240.0 - 0.05 * y / 600.0;
                int n = r.Next(-3, 4);
                img.SetPixel(x, y, RgbImage.Clamp(150 * l + n), RgbImage.Clamp(185 * l + n), RgbImage.Clamp(205 * l + n));
            }
        void Ellipse(double cx, double cy, double rx, double ry, int cr, int cg, int cb)
        {
            for (int y = (int)(cy - ry); y <= cy + ry; y++)
                for (int x = (int)(cx - rx); x <= cx + rx; x++)
                {
                    if (x < 0 || y < 0 || x >= img.Width || y >= img.Height) continue;
                    double d = (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry);
                    if (d > 1) continue;
                    double s = 1 - 0.2 * d;
                    img.SetPixel(x, y, RgbImage.Clamp(cr * s), RgbImage.Clamp(cg * s), RgbImage.Clamp(cb * s));
                }
        }
        // Gövde (gömlek), boyun, baş, saç, gözler
        for (int y = 330; y < 600; y++)
        {
            double half = 95 + (y - 330) * 0.35;
            for (int x = (int)(240 - half); x <= 240 + half; x++)
                if (x >= 0 && x < 480)
                {
                    double s = 1 - 0.25 * Math.Abs(x - 240) / half;
                    img.SetPixel(x, y, RgbImage.Clamp(160 * s), RgbImage.Clamp(40 * s), RgbImage.Clamp(45 * s));
                }
        }
        Ellipse(240, 320, 38, 30, 215, 170, 140);
        Ellipse(240, 230, 70, 92, 225, 180, 150);
        Ellipse(240, 170, 76, 48, 55, 35, 25);
        Ellipse(214, 228, 9, 6, 40, 30, 30);
        Ellipse(266, 228, 9, 6, 40, 30, 30);
        Ellipse(240, 285, 22, 7, 170, 80, 80);
        return img;
    }

    /// <summary>Gökyüzü, güneş, dağlar, göl ve çimen ile yapay manzara.</summary>
    public static RgbImage Landscape(int w = 800, int h = 600)
    {
        var img = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double fy = (double)y / h, fx = (double)x / w;
                double ridge1 = 0.42 + 0.08 * Math.Sin(fx * 7 + 1) + 0.04 * Math.Sin(fx * 23);
                double ridge2 = 0.55 + 0.05 * Math.Sin(fx * 11 + 3) + 0.02 * Math.Sin(fx * 37);
                (double R, double G, double B) c;
                if (fy < ridge1)
                {
                    c = (90 + 120 * fy, 150 + 90 * fy, 235);
                    double sun = Math.Sqrt((fx - 0.78) * (fx - 0.78) + (fy - 0.18) * (fy - 0.18));
                    if (sun < 0.06) c = (255, 245, 190);
                    else if (sun < 0.12) { double t = (sun - 0.06) / 0.06; c = (c.R * t + 255 * (1 - t), c.G * t + 230 * (1 - t), c.B * t + 170 * (1 - t)); }
                }
                else if (fy < ridge2)
                {
                    double snow = fy < ridge1 + 0.03 ? 1 : 0;
                    c = snow > 0 ? (235, 240, 245) : (95 - 30 * fy, 110 - 20 * fy, 140);
                }
                else if (fy < 0.66) c = (50 + 40 * Math.Sin(fx * 90), 120 + 20 * Math.Sin(fx * 60), 50);
                else if (fy < 0.75 && fx > 0.15 && fx < 0.7) c = (70, 130 + 30 * Math.Sin(fy * 300 + fx * 20), 185);
                else c = (70 + 30 * Math.Sin(x * 0.9 + y * 0.3), 150 + 30 * fy, 60);
                img.SetPixel(x, y, RgbImage.Clamp(c.R), RgbImage.Clamp(c.G), RgbImage.Clamp(c.B));
            }
        return img;
    }
}
