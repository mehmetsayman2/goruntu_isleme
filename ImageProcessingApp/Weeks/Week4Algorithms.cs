using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

/// <summary>Hafta 4: perspektif düzeltme.</summary>
public static class Week4Algorithms
{
    /// <summary>
    /// İleri dönüşüm (notlardaki yöntem): her kaynak pikseli H ile yeni yerine konur.
    /// Resmin genişleyen kısımlarında hedefe hiç piksel gelmeyen boşluklar (alias) oluşur.
    /// </summary>
    public static MaskedImage ForwardWarp(RgbImage src, Homography h, int w, int hgt)
    {
        var dst = new RgbImage(w, hgt);
        var mask = new bool[hgt, w];
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
            {
                var (u, v) = h.Apply(x, y);
                int ix = (int)Math.Round(u), iy = (int)Math.Round(v);
                if (ix < 0 || iy < 0 || ix >= w || iy >= hgt) continue;
                dst.R[iy, ix] = src.R[y, x]; dst.G[iy, ix] = src.G[y, x]; dst.B[iy, ix] = src.B[y, x];
                mask[iy, ix] = true;
            }
        return new MaskedImage(dst, mask);
    }

    /// <summary>
    /// Ödevde istenen düzeltme: boş (siyah) bir piksel, etrafındaki 3x3 = 9 pikselden dolu olanların
    /// ortalaması olur. 'region' ile sadece resmin olması gereken alandaki boşluklar doldurulur.
    /// </summary>
    public static MaskedImage FillHoles3x3(MaskedImage img, bool[,] region, int passes = 3)
    {
        var res = img.Image.Clone();
        var mask = (bool[,])img.Mask.Clone();
        int w = res.Width, h = res.Height;
        for (int pass = 0; pass < passes; pass++)
        {
            var fills = new List<(int, int, byte, byte, byte)>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (mask[y, x] || !region[y, x]) continue;
                    int r = 0, g = 0, b = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || !mask[ny, nx]) continue;
                            r += res.R[ny, nx]; g += res.G[ny, nx]; b += res.B[ny, nx]; n++;
                        }
                    if (n > 0) fills.Add((x, y, (byte)(r / n), (byte)(g / n), (byte)(b / n)));
                }
            if (fills.Count == 0) break;
            foreach (var (x, y, r, g, b) in fills) { res.SetPixel(x, y, r, g, b); mask[y, x] = true; }
        }
        return new MaskedImage(res, mask);
    }

    /// <summary>
    /// Daha iyi yöntem: ters dönüşüm. Hedefteki her piksel için H⁻¹ ile kaynaktaki yer bulunur
    /// ve 4 komşudan interpolasyon yapılır. Hiç boşluk oluşmaz, kenarlar yumuşak olur.
    /// H⁻¹, noktalar yer değiştirilerek (hedef → kaynak) aynı 8x8 sistemle bulunur.
    /// </summary>
    public static MaskedImage InverseWarp(RgbImage src, Homography inverse, int w, int hgt)
    {
        var dst = new RgbImage(w, hgt);
        var mask = new bool[hgt, w];
        for (int y = 0; y < hgt; y++)
            for (int x = 0; x < w; x++)
            {
                var (sx, sy) = inverse.Apply(x, y);
                if (sx < -0.5 || sy < -0.5 || sx > src.Width - 0.5 || sy > src.Height - 0.5) continue;
                Week3Algorithms.SampleBilinear(src, sx, sy, out byte r, out byte g, out byte b);
                dst.R[y, x] = r; dst.G[y, x] = g; dst.B[y, x] = b;
                mask[y, x] = true;
            }
        return new MaskedImage(dst, mask);
    }

    /// <summary>Kaynak resmin dönüşümden sonra kapladığı alan (boşluk mu, arka plan mı ayırmak için).</summary>
    public static bool[,] CoveredRegion(RgbImage src, Homography inverse, int w, int hgt)
    {
        var region = new bool[hgt, w];
        for (int y = 0; y < hgt; y++)
            for (int x = 0; x < w; x++)
            {
                var (sx, sy) = inverse.Apply(x, y);
                region[y, x] = sx >= 0 && sy >= 0 && sx <= src.Width - 1 && sy <= src.Height - 1;
            }
        return region;
    }

    /// <summary>Sayılan boşluk sayısı.</summary>
    public static int CountHoles(MaskedImage img, bool[,] region)
    {
        int n = 0;
        for (int y = 0; y < img.Image.Height; y++)
            for (int x = 0; x < img.Image.Width; x++)
                if (region[y, x] && !img.Mask[y, x]) n++;
        return n;
    }
}
