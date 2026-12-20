using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks.Week9;

/// <summary>Hafta 9 pencerelerinin ortak çizim yardımcıları.</summary>
public static class Week9Draw
{
    /// <summary>Gölgeli sayfa örneği: yazı Graphics ile çizilir, sonra yandan gelen ışık ve gölge ile çarpılır.</summary>
    public static RgbImage ShadedPage(out RgbImage background)
    {
        const int w = 640, h = 440;
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using var font = new Font("Arial", 17f);
            using var title = new Font("Arial", 22f, FontStyle.Bold);
            g.DrawString("Görüntü İşleme - Aritmetik Operatörler", title, Brushes.Black, 24, 18);
            string text = "Arka plandan görüntü çıkarma ile gölgeli bir kağıdın\n" +
                          "üzerindeki yazılar okunaklı hale getirilebilir. Boş\n" +
                          "sayfanın görüntüsü yazılı sayfadan çıkarılır, sonucun\n" +
                          "negatifi alınır ve eşiklenir. Koyu bölgede kontrast\n" +
                          "düşük olduğu için yazılar kaybolabilir. Bölme ve yerel\n" +
                          "eşikleme bu sorunu azaltır.  0123456789  ABCÇDEFGĞH";
            g.DrawString(text, font, Brushes.Black, 24, 70);
            g.DrawRectangle(new Pen(Color.Black, 2), 24, 290, 180, 110);
            g.DrawEllipse(new Pen(Color.Black, 2), 240, 300, 120, 90);
            g.DrawString("Şekil 1", font, Brushes.Black, 400, 330);
        }
        var page = RgbImage.FromBitmap(bmp);
        background = new RgbImage(w, h);
        var rnd = new Random(4);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Sağdan gelen ışık, sol alt köşeye düşen bir cismin gölgesi
                double light = 0.35 + 0.6 * x / w;
                double sx = x - 120, sy = y - 380;
                double shadow = 1 - 0.55 * Math.Exp(-(sx * sx + sy * sy) / (2 * 140.0 * 140));
                double v = 245 * light * shadow;
                background.SetGray(x, y, RgbImage.Clamp(v + rnd.Next(-2, 3)));
                double p = page.R[y, x] / 255.0;
                page.SetGray(x, y, RgbImage.Clamp(v * (0.12 + 0.88 * p) + rnd.Next(-2, 3)));
            }
        return page;
    }

    /// <summary>Artı (+) işareti (artikel) çizer.</summary>
    public static void Cross(Graphics g, float x, float y, float size, Color color, float width = 2)
    {
        using var pen = new Pen(color, width);
        g.DrawLine(pen, x - size, y, x + size, y);
        g.DrawLine(pen, x, y - size, x, y + size);
        g.DrawEllipse(pen, x - size * 0.6f, y - size * 0.6f, size * 1.2f, size * 1.2f);
    }

    public static Bitmap Annotated(RgbImage img, Action<Graphics> draw)
    {
        var bmp = img.ToBitmap();
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        draw(g);
        return bmp;
    }

    /// <summary>Yazıyı (döndürülmüş, istenirse döşenmiş) 0..1 maske olarak çizer.</summary>
    public static float[,] TextMask(int w, int h, string text, float fontSize, float angle, bool tile, string fontName = "Arial")
    {
        using var bmp = new Bitmap(w, h);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Black);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using var font = new Font(fontName, fontSize, FontStyle.Bold);
            var size = g.MeasureString(text, font);
            if (!tile)
            {
                g.TranslateTransform(w / 2f, h / 2f);
                g.RotateTransform(angle);
                g.DrawString(text, font, Brushes.White, -size.Width / 2, -size.Height / 2);
            }
            else
            {
                g.TranslateTransform(w / 2f, h / 2f);
                g.RotateTransform(angle);
                float diag = (float)Math.Sqrt(w * w + h * h);
                float stepX = size.Width + fontSize * 2, stepY = size.Height * 2.2f;
                int row = 0;
                for (float yy = -diag / 2; yy < diag / 2; yy += stepY, row++)
                    for (float xx = -diag / 2 + (row % 2) * stepX / 2; xx < diag / 2; xx += stepX)
                        g.DrawString(text, font, Brushes.White, xx, yy);
            }
        }
        var m = new float[h, w];
        var img = RgbImage.FromBitmap(bmp);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) m[y, x] = img.R[y, x] / 255f;
        return m;
    }
}
