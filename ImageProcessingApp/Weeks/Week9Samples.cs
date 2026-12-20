using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>
/// Hafta 9 için yapay sahneler (kamera yokken denemek için): sokak sahnesi (yürüyen insan, araba,
/// sallanan ağaç, sinek), karanlık sahne, ışığı değişen bant, ışık açık / kapalı oda penceresi.
/// </summary>
public static class Week9Samples
{
    public const int W = 480, H = 320;

    private static void Rect(RgbImage img, int x0, int y0, int x1, int y1, (int R, int G, int B) c, double light = 1)
    {
        for (int y = Math.Max(0, y0); y < Math.Min(img.Height, y1); y++)
            for (int x = Math.Max(0, x0); x < Math.Min(img.Width, x1); x++)
                img.SetPixel(x, y, RgbImage.Clamp(c.R * light), RgbImage.Clamp(c.G * light), RgbImage.Clamp(c.B * light));
    }

    private static void Ellipse(RgbImage img, double cx, double cy, double rx, double ry, (int R, int G, int B) c, double light = 1)
    {
        for (int y = (int)(cy - ry); y <= cy + ry; y++)
            for (int x = (int)(cx - rx); x <= cx + rx; x++)
            {
                if (x < 0 || y < 0 || x >= img.Width || y >= img.Height) continue;
                if ((x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) > 1) continue;
                img.SetPixel(x, y, RgbImage.Clamp(c.R * light), RgbImage.Clamp(c.G * light), RgbImage.Clamp(c.B * light));
            }
    }

    private static uint Hash(int x, int y, int s)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
        h = (h ^ (h >> 13)) * 1274126177;
        return h ^ (h >> 16);
    }

    /// <summary>
    /// Sokak sahnesi, t. kare. person: soldan sağa yürüyen insan, car: sağdan sola araba,
    /// tree: rüzgarda sallanan ağaç (yerinden ayrılmaz), fly: küçük sinek. light: ışık çarpanı, noise: gürültü.
    /// </summary>
    public static RgbImage Street(int t, bool person = true, bool car = true, bool tree = true, bool fly = true,
        double light = 1, int noise = 3, int seed = 0)
    {
        var img = new RgbImage(W, H);
        var rnd = new Random(t * 7919 + seed);
        // Gökyüzü, binalar, kaldırım, yol
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                (int, int, int) c = y < 150 ? (150 + y / 3, 190 + y / 5, 235) : y < 220 ? (170, 170, 165) : (80, 80, 85);
                if (y >= 260 && y < 264 && (x / 30) % 2 == 0) c = (230, 230, 230);
                img.SetPixel(x, y, (byte)c.Item1, (byte)c.Item2, (byte)c.Item3);
            }
        Rect(img, 200, 40, 300, 150, (180, 120, 100));
        Rect(img, 310, 70, 430, 150, (140, 150, 170));
        for (int wy = 55; wy < 140; wy += 25) for (int wx = 212; wx < 290; wx += 22) Rect(img, wx, wy, wx + 12, wy + 14, (90, 110, 140));
        for (int wy = 82; wy < 140; wy += 22) for (int wx = 322; wx < 420; wx += 24) Rect(img, wx, wy, wx + 14, wy + 12, (70, 90, 120));
        if (tree)
        {
            Rect(img, 70, 110, 84, 215, (95, 65, 40));
            // Yapraklar: her karede rüzgarla biraz kayar (sallanma)
            double sway = 6 * Math.Sin(t * 0.7);
            for (int y = 20; y < 135; y++)
                for (int x = 15; x < 145; x++)
                {
                    double dx = x - 77 - sway * (135 - y) / 115.0, dy = y - 78;
                    if (dx * dx / (60.0 * 60) + dy * dy / (55.0 * 55) > 1) continue;
                    uint hsh = Hash((int)(x - sway * (135 - y) / 115.0) / 4, y / 4, 1);
                    int k = (int)(hsh % 60);
                    img.SetPixel(x, y, (byte)(30 + k / 2), (byte)(100 + k), (byte)(35 + k / 3));
                }
        }
        if (car)
        {
            int cx = W + 60 - (t * 9) % (W + 200);
            Rect(img, cx, 238, cx + 110, 268, (235, 200, 40));
            Rect(img, cx + 20, 220, cx + 80, 240, (245, 215, 70));
            Ellipse(img, cx + 22, 270, 10, 10, (20, 20, 20));
            Ellipse(img, cx + 88, 270, 10, 10, (20, 20, 20));
        }
        if (person)
        {
            int px = -40 + (t * 4) % (W + 80);
            double leg = 8 * Math.Sin(t * 0.9);
            Ellipse(img, px, 132, 9, 11, (225, 185, 150));
            Rect(img, px - 11, 143, px + 11, 185, (200, 50, 50));
            Rect(img, px - 9 + (int)leg, 185, px - 1 + (int)leg, 215, (40, 40, 80));
            Rect(img, px + 1 - (int)leg, 185, px + 9 - (int)leg, 215, (40, 40, 80));
        }
        if (fly)
        {
            int fx = 250 + (int)(60 * Math.Sin(t * 1.3)) + rnd.Next(-3, 4), fy = 120 + (int)(30 * Math.Cos(t * 1.7));
            Rect(img, fx, fy, fx + 3, fy + 3, (15, 15, 15));
        }
        if (light != 1 || noise > 0)
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int n = noise > 0 ? (int)(Hash(x, y, t) % (2 * noise + 1)) - noise : 0;
                    img.SetPixel(x, y, RgbImage.Clamp(img.R[y, x] * light + n), RgbImage.Clamp(img.G[y, x] * light + n), RgbImage.Clamp(img.B[y, x] * light + n));
                }
        return img;
    }

    /// <summary>Karanlık (gece) sahnesi: ışık %10, sensör gürültüsü.</summary>
    public static RgbImage Night(int t) => Street(t, light: 0.10 + 0.02 * Math.Sin(t * 0.2), noise: 2);

    /// <summary>
    /// Fabrika bandı: gri bant, yandan gelen ışığın yarattığı gölge (yavaşça hareket eder) ve genel ışık
    /// değişimi (gündüz / akşam / lambalar). objectX &lt; 0 ise bant boştur (arka plan resmi).
    /// </summary>
    public static RgbImage Belt(int t, bool withObject = true, double lightChange = 1)
    {
        var img = new RgbImage(W, H);
        double global = 1 - 0.45 * lightChange * (0.5 + 0.5 * Math.Sin(t * 0.08));          // genel ışık: 1.0 ↔ 0.55
        double shadowPos = 150 + 120 * Math.Sin(t * 0.03) * lightChange;                     // yavaş kayan gölge
        int ox = withObject ? (t * 5) % (W + 240) - 160 : -1000;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                double side = 0.55 + 0.45 * x / W;                                               // yan ışık
                double shadow = 1 - 0.55 / (1 + Math.Exp(-(x - shadowPos) / 25.0)) * (y > 60 && y < 260 ? 1 : 0.6);
                double v = 205 * side * shadow * global;
                int n = (int)(Hash(x, y, t) % 7) - 3;
                // Ürün: yassı kaşık (oval + sap)
                double ex = (x - ox) / 45.0, ey = (y - 160) / 28.0;
                bool spoon = ex * ex + ey * ey <= 1 || (x > ox + 40 && x < ox + 150 && Math.Abs(y - 160 - (x - ox - 40) * 0.05) < 6);
                if (spoon) v = 95 * side * shadow * global + 40 * ex;
                img.SetPixel(x, y, RgbImage.Clamp(v + n), RgbImage.Clamp(v * 0.98 + n), RgbImage.Clamp(v * 0.95 + n));
            }
        return img;
    }

    /// <summary>
    /// Oda ve pencere. lightsOn = false: oda karanlık, camdan dışarısı (gece şehir ışıkları) net görünür.
    /// lightsOn = true: oda aydınlık, ama camda odanın yansıması dışarıyı kapatır.
    /// </summary>
    public static RgbImage Room(bool lightsOn)
    {
        var img = new RgbImage(W, H);
        var room = new RgbImage(W, H);
        // Oda (aydınlık hali)
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                (int, int, int) c = y > 250 ? (150, 110, 75) : (225, 215, 190);
                room.SetPixel(x, y, (byte)c.Item1, (byte)c.Item2, (byte)c.Item3);
            }
        Rect(room, 20, 190, 130, 205, (120, 80, 50));         // masa
        Rect(room, 30, 205, 40, 260, (110, 70, 45));
        Rect(room, 110, 205, 120, 260, (110, 70, 45));
        Ellipse(room, 75, 165, 16, 25, (240, 200, 90));       // lamba
        Rect(room, 380, 140, 460, 270, (60, 120, 90));        // dolap
        Ellipse(room, 420, 120, 30, 18, (200, 60, 60));       // saksı
        int wx0 = 160, wx1 = 360, wy0 = 50, wy1 = 230;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                bool window = x >= wx0 && x < wx1 && y >= wy0 && y < wy1;
                bool frame = window && (x < wx0 + 6 || x >= wx1 - 6 || y < wy0 + 6 || y >= wy1 - 6 || Math.Abs(x - (wx0 + wx1) / 2) < 3);
                if (window && !frame)
                {
                    // Dışarısı: gece gökyüzü, binalar ve ışıklı pencereler
                    (int, int, int) o = (25, 30, 60);
                    int bx = (x - wx0) / 40;
                    int top = wy0 + 60 + (int)(Hash(bx, 0, 3) % 60);
                    if (y > top)
                    {
                        o = (45, 45, 55);
                        if ((x % 12) < 6 && (y % 14) < 7 && Hash(x / 12, y / 14, 5) % 3 != 0) o = (250, 220, 120);
                    }
                    double r = 0, g = 0, b = 0;
                    if (lightsOn)
                    {
                        // Camdaki yansıma: oda görüntüsünün aynalanmış hali (yarı saydam)
                        int mx = W - 1 - x;
                        r = 0.55 * room.R[y, mx]; g = 0.55 * room.G[y, mx]; b = 0.55 * room.B[y, mx];
                    }
                    img.SetPixel(x, y, RgbImage.Clamp(o.Item1 + r), RgbImage.Clamp(o.Item2 + g), RgbImage.Clamp(o.Item3 + b));
                }
                else
                {
                    double l = lightsOn ? 1 : 0.06;
                    if (frame) img.SetPixel(x, y, RgbImage.Clamp(240 * l), RgbImage.Clamp(240 * l), RgbImage.Clamp(240 * l));
                    else img.SetPixel(x, y, RgbImage.Clamp(room.R[y, x] * l), RgbImage.Clamp(room.G[y, x] * l), RgbImage.Clamp(room.B[y, x] * l));
                }
            }
        return img;
    }
}
