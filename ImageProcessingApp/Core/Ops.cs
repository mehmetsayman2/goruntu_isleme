namespace ImageProcessingApp.Core;

/// <summary>Haftalar arasında ortak kullanılan temel piksel işlemleri.</summary>
public static class Ops
{
    /// <summary>Ağırlıklı ortalama ile gri değer: 0.299R + 0.587G + 0.114B</summary>
    public static byte GrayValue(byte r, byte g, byte b)
        => RgbImage.Clamp(0.299 * r + 0.587 * g + 0.114 * b);

    /// <summary>Renkli görüntüyü gri tona çevirir (R = G = B = gri).</summary>
    public static RgbImage ToGray(RgbImage src)
    {
        var dst = new RgbImage(src.Width, src.Height);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                dst.SetGray(x, y, GrayValue(src.R[y, x], src.G[y, x], src.B[y, x]));
        return dst;
    }

    /// <summary>Tek kanalın histogramı: her renk değerinden (0..255) kaç piksel olduğu.</summary>
    public static int[] Histogram(byte[,] channel)
    {
        var h = new int[256];
        int rows = channel.GetLength(0), cols = channel.GetLength(1);
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                h[channel[y, x]]++;
        return h;
    }

    /// <summary>Gri seviye histogramı.</summary>
    public static int[] GrayHistogram(RgbImage img)
    {
        var h = new int[256];
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
                h[GrayValue(img.R[y, x], img.G[y, x], img.B[y, x])]++;
        return h;
    }

    /// <summary>Her kanala bir dönüşüm tablosu (LUT) uygular: yeni = lut[eski].</summary>
    public static RgbImage ApplyLut(RgbImage src, byte[] lutR, byte[] lutG, byte[] lutB)
    {
        var dst = new RgbImage(src.Width, src.Height);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
            {
                dst.R[y, x] = lutR[src.R[y, x]];
                dst.G[y, x] = lutG[src.G[y, x]];
                dst.B[y, x] = lutB[src.B[y, x]];
            }
        return dst;
    }

    public static RgbImage ApplyLut(RgbImage src, byte[] lut) => ApplyLut(src, lut, lut, lut);

    /// <summary>Büyük resimleri etkileşimli çalışma için küçültür (en uzun kenar en fazla maxSide).</summary>
    public static RgbImage LimitSize(RgbImage img, int maxSide)
    {
        int m = Math.Max(img.Width, img.Height);
        if (m <= maxSide) return img;
        return img.ResizeNearest(img.Width * maxSide / m, img.Height * maxSide / m);
    }
}
