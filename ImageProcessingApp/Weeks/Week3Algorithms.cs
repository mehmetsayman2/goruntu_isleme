using ImageProcessingApp.Core;

namespace ImageProcessingApp.Weeks;

public enum Sampling
{
    /// <summary>Piksel değiştirme: en yakın pikselin rengi (ters dönüşüm).</summary>
    Nearest,
    /// <summary>Piksel interpolasyonu: çevredeki 4 pikselin ağırlıklı ortalaması (ters dönüşüm).</summary>
    Bilinear,
    /// <summary>İleri dönüşüm: her kaynak pikseli yeni yerine konur, boşluklar (alias) kalır.</summary>
    Forward,
}

/// <summary>Bir resim ve hangi piksellerinin dolu olduğunu gösteren maske.</summary>
public sealed class MaskedImage
{
    public RgbImage Image { get; }
    public bool[,] Mask { get; }
    public MaskedImage(RgbImage image, bool[,] mask) { Image = image; Mask = mask; }

    public static MaskedImage Full(RgbImage img)
    {
        var m = new bool[img.Height, img.Width];
        for (int y = 0; y < img.Height; y++) for (int x = 0; x < img.Width; x++) m[y, x] = true;
        return new MaskedImage(img, m);
    }

    /// <summary>Boş pikselleri satranç tahtası deseniyle (saydam gibi) doldurulmuş kopya.</summary>
    public RgbImage WithChecker(int cell = 10)
    {
        var dst = Image.Clone();
        for (int y = 0; y < dst.Height; y++)
            for (int x = 0; x < dst.Width; x++)
                if (!Mask[y, x])
                    dst.SetGray(x, y, ((x / cell + y / cell) % 2 == 0) ? 255 : 220);
        return dst;
    }
}

/// <summary>Hafta 3: geometrik dönüşümler.</summary>
public static class Week3Algorithms
{
    // ---------------------------------------------------------------- Genel dönüşüm
    /// <summary>
    /// src resmini M dönüşümü ile (src koordinatı → hedef koordinatı) w x h boyutlu tuvale çizer.
    /// Nearest/Bilinear: her hedef pikseli için M⁻¹ ile kaynaktaki yeri bulunur (boşluk oluşmaz).
    /// Forward: her kaynak pikseli M ile hedefe taşınır (boşluklar oluşabilir).
    /// </summary>
    public static MaskedImage Transform(RgbImage src, Affine m, int w, int h, Sampling sampling)
    {
        var dst = new RgbImage(w, h);
        var mask = new bool[h, w];

        if (sampling == Sampling.Forward)
        {
            for (int y = 0; y < src.Height; y++)
                for (int x = 0; x < src.Width; x++)
                {
                    var (tx, ty) = m.Apply(x + 0.5, y + 0.5);
                    int ix = (int)Math.Floor(tx), iy = (int)Math.Floor(ty);
                    if (ix < 0 || iy < 0 || ix >= w || iy >= h) continue;
                    dst.R[iy, ix] = src.R[y, x]; dst.G[iy, ix] = src.G[y, x]; dst.B[iy, ix] = src.B[y, x];
                    mask[iy, ix] = true;
                }
            return new MaskedImage(dst, mask);
        }

        var inv = m.Inverse();
        var (bx0, by0, bx1, by1) = Bounds(m, src.Width, src.Height, w, h);
        for (int y = by0; y <= by1; y++)
            for (int x = bx0; x <= bx1; x++)
            {
                var (sx, sy) = inv.Apply(x + 0.5, y + 0.5);
                if (sampling == Sampling.Nearest)
                {
                    int ix = (int)Math.Floor(sx), iy = (int)Math.Floor(sy);
                    if (ix < 0 || iy < 0 || ix >= src.Width || iy >= src.Height) continue;
                    dst.R[y, x] = src.R[iy, ix]; dst.G[y, x] = src.G[iy, ix]; dst.B[y, x] = src.B[iy, ix];
                    mask[y, x] = true;
                }
                else
                {
                    if (sx < 0 || sy < 0 || sx >= src.Width || sy >= src.Height) continue;
                    SampleBilinear(src, sx - 0.5, sy - 0.5, out byte r, out byte g, out byte b);
                    dst.R[y, x] = r; dst.G[y, x] = g; dst.B[y, x] = b;
                    mask[y, x] = true;
                }
            }
        return new MaskedImage(dst, mask);
    }

    /// <summary>Çift doğrusal (bilinear) interpolasyon: 4 komşunun uzaklığa göre ağırlıklı ortalaması.</summary>
    public static void SampleBilinear(RgbImage src, double x, double y, out byte r, out byte g, out byte b)
    {
        x = Math.Clamp(x, 0, src.Width - 1);
        y = Math.Clamp(y, 0, src.Height - 1);
        int x0 = (int)x, y0 = (int)y;
        int x1 = Math.Min(x0 + 1, src.Width - 1), y1 = Math.Min(y0 + 1, src.Height - 1);
        double fx = x - x0, fy = y - y0;
        double w00 = (1 - fx) * (1 - fy), w10 = fx * (1 - fy), w01 = (1 - fx) * fy, w11 = fx * fy;
        r = RgbImage.Clamp(src.R[y0, x0] * w00 + src.R[y0, x1] * w10 + src.R[y1, x0] * w01 + src.R[y1, x1] * w11);
        g = RgbImage.Clamp(src.G[y0, x0] * w00 + src.G[y0, x1] * w10 + src.G[y1, x0] * w01 + src.G[y1, x1] * w11);
        b = RgbImage.Clamp(src.B[y0, x0] * w00 + src.B[y0, x1] * w10 + src.B[y1, x0] * w01 + src.B[y1, x1] * w11);
    }

    /// <summary>Dönüşmüş resmin 4 köşesi.</summary>
    public static (double X, double Y)[] Corners(Affine m, int w, int h)
        => new[] { m.Apply(0, 0), m.Apply(w, 0), m.Apply(w, h), m.Apply(0, h) };

    private static (int, int, int, int) Bounds(Affine m, int sw, int sh, int w, int h)
    {
        var c = Corners(m, sw, sh);
        double minX = c.Min(p => p.X), maxX = c.Max(p => p.X), minY = c.Min(p => p.Y), maxY = c.Max(p => p.Y);
        return (Math.Max(0, (int)Math.Floor(minX)), Math.Max(0, (int)Math.Floor(minY)),
                Math.Min(w - 1, (int)Math.Ceiling(maxX)), Math.Min(h - 1, (int)Math.Ceiling(maxY)));
    }

    /// <summary>Dönüşmüş resmin tamamını içine alan tuval ile dönüşüm (hiçbir piksel kaybolmaz).</summary>
    public static MaskedImage TransformFit(RgbImage src, Affine m, Sampling sampling)
    {
        var c = Corners(m, src.Width, src.Height);
        double minX = c.Min(p => p.X), minY = c.Min(p => p.Y);
        int w = (int)Math.Ceiling(c.Max(p => p.X) - minX), h = (int)Math.Ceiling(c.Max(p => p.Y) - minY);
        return Transform(src, Affine.Translate(-minX, -minY) * m, Math.Max(1, w), Math.Max(1, h), sampling);
    }

    // ---------------------------------------------------------------- Ödev 12a: alias doldurma
    /// <summary>
    /// İleri dönüşümde oluşan boşlukları doldurur. Bir piksel, ters dönüşümle resmin içine
    /// düşüyorsa ama ileri dönüşümde hiç piksel gelmemişse "boşluk"tur. Boşluğun rengi
    /// çevresindeki 8 dolu pikselin ortalaması olur. Tüm boşluklar dolana kadar tekrarlanır.
    /// </summary>
    public static MaskedImage FillHoles(MaskedImage forward, RgbImage src, Affine m, out int holeCount)
    {
        var img = forward.Image.Clone();
        var mask = (bool[,])forward.Mask.Clone();
        int w = img.Width, h = img.Height;
        var inv = m.Inverse();

        // Resmin kapladığı alan (olması gereken pikseller)
        var inside = new bool[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var (sx, sy) = inv.Apply(x + 0.5, y + 0.5);
                inside[y, x] = sx >= 0 && sy >= 0 && sx < src.Width && sy < src.Height;
            }

        holeCount = 0;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (inside[y, x] && !mask[y, x]) holeCount++;

        for (int pass = 0; pass < 10; pass++)
        {
            var fill = new List<(int X, int Y, byte R, byte G, byte B)>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (!inside[y, x] || mask[y, x]) continue;
                    int sr = 0, sg = 0, sb = 0, n = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || !mask[ny, nx]) continue;
                            sr += img.R[ny, nx]; sg += img.G[ny, nx]; sb += img.B[ny, nx]; n++;
                        }
                    if (n > 0) fill.Add((x, y, (byte)(sr / n), (byte)(sg / n), (byte)(sb / n)));
                }
            if (fill.Count == 0) break;
            foreach (var f in fill)
            {
                img.R[f.Y, f.X] = f.R; img.G[f.Y, f.X] = f.G; img.B[f.Y, f.X] = f.B;
                mask[f.Y, f.X] = true;
            }
        }
        return new MaskedImage(img, mask);
    }

    // ---------------------------------------------------------------- Ödev 4, 6, 9: ölçekleme
    /// <summary>Büyütmede pikselleri sadece k katı konumlara koyar; aradaki boşluklar siyah kalır.</summary>
    public static RgbImage EnlargeWithGaps(RgbImage src, int k)
    {
        var dst = new RgbImage(src.Width * k, src.Height * k);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                dst.SetPixel(x * k, y * k, src.R[y, x], src.G[y, x], src.B[y, x]);
        return dst;
    }

    /// <summary>Piksel değiştirme (çoğaltma): her piksel k x k blok olur.</summary>
    public static RgbImage EnlargeNearest(RgbImage src, double k)
    {
        int w = (int)Math.Round(src.Width * k), h = (int)Math.Round(src.Height * k);
        var dst = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int sx = Math.Min(src.Width - 1, (int)(x / k)), sy = Math.Min(src.Height - 1, (int)(y / k));
                dst.SetPixel(x, y, src.R[sy, sx], src.G[sy, sx], src.B[sy, sx]);
            }
        return dst;
    }

    /// <summary>Piksel interpolasyonu (bilinear) ile büyütme.</summary>
    public static RgbImage EnlargeBilinear(RgbImage src, double k)
    {
        int w = (int)Math.Round(src.Width * k), h = (int)Math.Round(src.Height * k);
        var dst = new RgbImage(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                SampleBilinear(src, (x + 0.5) / k - 0.5, (y + 0.5) / k - 0.5, out byte r, out byte g, out byte b);
                dst.R[y, x] = r; dst.G[y, x] = g; dst.B[y, x] = b;
            }
        return dst;
    }

    /// <summary>
    /// Belli bir oranda küçültme (ör. %70): her yeni piksel, kaynakta kapladığı alandaki
    /// piksellerin ortalamasıdır (alan ortalaması).
    /// </summary>
    public static RgbImage ShrinkAverage(RgbImage src, double ratio)
    {
        int w = Math.Max(1, (int)Math.Round(src.Width * ratio)), h = Math.Max(1, (int)Math.Round(src.Height * ratio));
        var dst = new RgbImage(w, h);
        double fx = (double)src.Width / w, fy = (double)src.Height / h;
        for (int y = 0; y < h; y++)
        {
            int y0 = (int)(y * fy), y1 = Math.Max(y0 + 1, (int)((y + 1) * fy));
            for (int x = 0; x < w; x++)
            {
                int x0 = (int)(x * fx), x1 = Math.Max(x0 + 1, (int)((x + 1) * fx));
                long sr = 0, sg = 0, sb = 0, n = 0;
                for (int yy = y0; yy < Math.Min(y1, src.Height); yy++)
                    for (int xx = x0; xx < Math.Min(x1, src.Width); xx++)
                    { sr += src.R[yy, xx]; sg += src.G[yy, xx]; sb += src.B[yy, xx]; n++; }
                dst.SetPixel(x, y, (int)(sr / n), (int)(sg / n), (int)(sb / n));
            }
        }
        return dst;
    }

    /// <summary>Küçültmede sadece belli aralıklarla piksel alma (karşılaştırma için).</summary>
    public static RgbImage ShrinkNearest(RgbImage src, double ratio)
    {
        int w = Math.Max(1, (int)Math.Round(src.Width * ratio)), h = Math.Max(1, (int)Math.Round(src.Height * ratio));
        return src.ResizeNearest(w, h);
    }

    // ---------------------------------------------------------------- Kırpma
    public static RgbImage Crop(RgbImage src, Rectangle r)
    {
        r.Intersect(new Rectangle(0, 0, src.Width, src.Height));
        if (r.Width <= 0 || r.Height <= 0) return null;
        var dst = new RgbImage(r.Width, r.Height);
        for (int y = 0; y < r.Height; y++)
            for (int x = 0; x < r.Width; x++)
                dst.SetPixel(x, y, src.R[r.Y + y, r.X + x], src.G[r.Y + y, r.X + x], src.B[r.Y + y, r.X + x]);
        return dst;
    }

    // ---------------------------------------------------------------- Ödev 11, 12b: kaydırma ile döndürme
    /// <summary>
    /// Yatay kaydırma: y. satır k·(y - oy) piksel sağa kaydırılır (tam sayı kaydırma, boşluk oluşmaz).
    /// Tuval, hiçbir piksel dışarı taşmayacak şekilde genişletilir.
    /// </summary>
    public static MaskedImage ShearRows(MaskedImage src, double k, double oy)
    {
        int h = src.Image.Height, w = src.Image.Width;
        var shift = new int[h];
        int min = int.MaxValue, max = int.MinValue;
        for (int y = 0; y < h; y++)
        {
            shift[y] = (int)Math.Round(k * (y + 0.5 - oy));
            min = Math.Min(min, shift[y]); max = Math.Max(max, shift[y]);
        }
        int nw = w + max - min;
        var img = new RgbImage(nw, h);
        var mask = new bool[h, nw];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!src.Mask[y, x]) continue;
                int nx = x + shift[y] - min;
                img.R[y, nx] = src.Image.R[y, x]; img.G[y, nx] = src.Image.G[y, x]; img.B[y, nx] = src.Image.B[y, x];
                mask[y, nx] = true;
            }
        return new MaskedImage(img, mask);
    }

    /// <summary>Dikey kaydırma: x. sütun k·(x - ox) piksel aşağı kaydırılır.</summary>
    public static MaskedImage ShearColumns(MaskedImage src, double k, double ox)
    {
        int h = src.Image.Height, w = src.Image.Width;
        var shift = new int[w];
        int min = int.MaxValue, max = int.MinValue;
        for (int x = 0; x < w; x++)
        {
            shift[x] = (int)Math.Round(k * (x + 0.5 - ox));
            min = Math.Min(min, shift[x]); max = Math.Max(max, shift[x]);
        }
        int nh = h + max - min;
        var img = new RgbImage(w, nh);
        var mask = new bool[nh, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!src.Mask[y, x]) continue;
                int ny = y + shift[x] - min;
                img.R[ny, x] = src.Image.R[y, x]; img.G[ny, x] = src.Image.G[y, x]; img.B[ny, x] = src.Image.B[y, x];
                mask[ny, x] = true;
            }
        return new MaskedImage(img, mask);
    }

    /// <summary>
    /// Üç kaydırma ile döndürme (açı kullanmadan, a = köşedeki kaydırma / yükseklik):
    ///   1) yatay kaydırma  k = -a           (her satır kendi y'si ile orantılı kayar)
    ///   2) dikey kaydırma  k = 2a / (1 + a²) (her sütun kendi x'i ile orantılı kayar)
    ///   3) yatay kaydırma  k = -a
    /// Bu üç kaydırma, tan(θ/2) = a olan θ açısı kadar saat yönünde döndürmeye eşittir.
    /// Kaydırmalar resmin sol üst köşesinden (0,0) yapılır. Her adım tam sayı piksel kaydırma
    /// olduğu için boşluk ve renk kaybı olmaz; tuval genişletildiği için dışarı taşan piksel de kaybolmaz.
    /// a &lt; 0 ise saat yönünün tersine döner.
    /// </summary>
    public static MaskedImage[] RotateByShears(MaskedImage src, double a)
    {
        double b = 2 * a / (1 + a * a);
        var s1 = Trim(ShearRows(src, -a, 0));
        var s2 = Trim(ShearColumns(s1, b, 0));
        var s3 = Trim(ShearRows(s2, -a, 0));
        return new[] { s1, s2, s3 };
    }

    /// <summary>θ açısı için a = tan(θ/2).</summary>
    public static double ShearParamForAngle(double degrees) => Math.Tan(degrees * Math.PI / 360);

    /// <summary>Dolu piksellerin etrafındaki boş kenarları atar.</summary>
    public static MaskedImage Trim(MaskedImage src)
    {
        int w = src.Image.Width, h = src.Image.Height;
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (src.Mask[y, x]) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
        if (x1 < 0) return src;
        int nw = x1 - x0 + 1, nh = y1 - y0 + 1;
        var img = new RgbImage(nw, nh);
        var mask = new bool[nh, nw];
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
            {
                mask[y, x] = src.Mask[y + y0, x + x0];
                img.R[y, x] = src.Image.R[y + y0, x + x0]; img.G[y, x] = src.Image.G[y + y0, x + x0]; img.B[y, x] = src.Image.B[y + y0, x + x0];
            }
        return new MaskedImage(img, mask);
    }
}
