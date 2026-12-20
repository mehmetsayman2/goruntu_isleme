namespace ImageProcessingApp.Core;

/// <summary>
/// Kullanıcı henüz resim açmadıysa denemeler için renkli bir örnek görüntü üretir.
/// </summary>
public static class SampleImage
{
    public static RgbImage Create(int size = 512)
    {
        var img = new RgbImage(size, size);
        double c = size / 2.0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Arka plan: yatayda kırmızı, dikeyde yeşil geçişi
                int r = x * 255 / (size - 1);
                int g = y * 255 / (size - 1);
                int b = 255 - (x + y) * 255 / (2 * (size - 1));

                // Ortada üç renkli daire
                double d1 = Dist(x, y, c - size * 0.15, c - size * 0.1);
                double d2 = Dist(x, y, c + size * 0.15, c - size * 0.1);
                double d3 = Dist(x, y, c, c + size * 0.15);
                double rad = size * 0.2;
                if (d1 < rad) { r = 230; g = 40; b = 40; }
                if (d2 < rad) { r = 40; g = 200; b = 60; }
                if (d3 < rad) { r = 50; g = 80; b = 230; }
                if (d1 < rad && d2 < rad && d3 < rad) { r = 255; g = 255; b = 255; }

                img.SetPixel(x, y, r, g, b);
            }
        }
        return img;
    }

    private static double Dist(double x, double y, double cx, double cy)
        => Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
}
