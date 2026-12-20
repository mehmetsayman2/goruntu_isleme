using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 10 örnek resimleri: hareket eden ve duran cisimli iki kare, OR ile eklenecek grafik.</summary>
public static class Week10Samples
{
    /// <summary>
    /// Gri zeminde koyu bir çubuk (yerinde duruyor) ve ince bir cıvata (ikinci karede yeri ve açısı değişmiş).
    /// Notlardaki Uygulama 1 resimlerine benzer.
    /// </summary>
    public static RgbImage TwoObjects(bool second)
    {
        const int w = 360, h = 360;
        var img = new RgbImage(w, h);
        var rnd = new Random(second ? 2 : 1);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                img.SetGray(x, y, RgbImage.Clamp(205 - 0.08 * x - 0.05 * y + rnd.Next(-3, 4)));
        // Duran çubuk (iki resimde aynı yerde)
        Bar(img, 110, 120, 170, 300, 26, 70);
        // Hareket eden cıvata
        if (!second) Bar(img, 268, 60, 282, 280, 9, 120);
        else Bar(img, 215, 70, 300, 240, 9, 120);
        return img;
    }

    /// <summary>(x0,y0)-(x1,y1) doğrusu boyunca kalınlığı 'thick' olan çubuk.</summary>
    private static void Bar(RgbImage img, int x0, int y0, int x1, int y1, int thick, int gray)
    {
        double dx = x1 - x0, dy = y1 - y0, len = Math.Sqrt(dx * dx + dy * dy);
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                double t = ((x - x0) * dx + (y - y0) * dy) / (len * len);
                if (t < 0 || t > 1) continue;
                double px = x0 + t * dx, py = y0 + t * dy;
                double d = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                if (d <= thick / 2.0) img.SetGray(x, y, (byte)(gray + (int)(d * 3)));
            }
    }

    /// <summary>Siyah zemin üzerinde beyaz çizgilerden grafik (eksenler, kılavuz çizgileri ve eğri).</summary>
    public static RgbImage Graph(int w, int h)
    {
        var img = new RgbImage(w, h);
        int ox = w / 10, oy = h - h / 8;
        for (int x = ox; x < w - 10; x++) for (int t = 0; t < 2; t++) img.SetGray(x, oy + t, 255);
        for (int y = 10; y < oy; y++) for (int t = 0; t < 2; t++) img.SetGray(ox + t, y, 255);
        for (int gx = ox + 40; gx < w - 10; gx += 40) for (int y = 10; y < oy; y += 4) img.SetGray(gx, y, 160);
        for (int x = ox; x < w - 10; x++)
        {
            double fx = (x - ox) / (double)(w - ox);
            int y = (int)(oy - (0.5 + 0.35 * Math.Sin(fx * 9)) * (oy - 20) * fx - 10);
            for (int t = -1; t <= 1; t++) if (y + t > 0 && y + t < h) img.SetPixel(x, y + t, 255, 255, 0);
        }
        return img;
    }
}
