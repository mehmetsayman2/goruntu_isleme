using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ImageProcessingApp.Core;

/// <summary>
/// Görüntüyü R, G, B kanallarına ayrılmış byte matrisleri olarak tutar.
/// Tüm algoritmalar bu sınıf üzerinden piksel piksel (döngülerle) çalışır.
/// Bitmap.GetPixel/SetPixel çok yavaş olduğu için yalnızca okuma/yazma
/// sırasında LockBits kullanılır; işlemlerin kendisi el ile yazılmıştır.
/// </summary>
public sealed class RgbImage
{
    public int Width { get; }
    public int Height { get; }
    public byte[,] R { get; }
    public byte[,] G { get; }
    public byte[,] B { get; }

    public RgbImage(int width, int height)
    {
        Width = width;
        Height = height;
        R = new byte[height, width];
        G = new byte[height, width];
        B = new byte[height, width];
    }

    public void SetPixel(int x, int y, int r, int g, int b)
    {
        R[y, x] = Clamp(r);
        G[y, x] = Clamp(g);
        B[y, x] = Clamp(b);
    }

    public void SetGray(int x, int y, int v)
    {
        byte c = Clamp(v);
        R[y, x] = c; G[y, x] = c; B[y, x] = c;
    }

    public static byte Clamp(int v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
    public static byte Clamp(double v) => Clamp((int)Math.Round(v));

    public RgbImage Clone()
    {
        var c = new RgbImage(Width, Height);
        Array.Copy(R, c.R, R.Length);
        Array.Copy(G, c.G, G.Length);
        Array.Copy(B, c.B, B.Length);
        return c;
    }

    /// <summary>Bitmap -> kanal matrisleri.</summary>
    public static RgbImage FromBitmap(Bitmap source)
    {
        int w = source.Width, h = source.Height;
        var img = new RgbImage(w, h);
        using var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bmp))
            g.DrawImage(source, 0, 0, w, h);

        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = data.Stride;
            var buffer = new byte[stride * h];
            Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);
            for (int y = 0; y < h; y++)
            {
                int row = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int i = row + x * 3;           // Bellekte sıra B, G, R
                    img.B[y, x] = buffer[i];
                    img.G[y, x] = buffer[i + 1];
                    img.R[y, x] = buffer[i + 2];
                }
            }
        }
        finally { bmp.UnlockBits(data); }
        return img;
    }

    /// <summary>Kanal matrisleri -> Bitmap.</summary>
    public Bitmap ToBitmap()
    {
        var bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        var data = bmp.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        try
        {
            int stride = data.Stride;
            var buffer = new byte[stride * Height];
            for (int y = 0; y < Height; y++)
            {
                int row = y * stride;
                for (int x = 0; x < Width; x++)
                {
                    int i = row + x * 3;
                    buffer[i] = B[y, x];
                    buffer[i + 1] = G[y, x];
                    buffer[i + 2] = R[y, x];
                }
            }
            Marshal.Copy(buffer, 0, data.Scan0, buffer.Length);
        }
        finally { bmp.UnlockBits(data); }
        return bmp;
    }

    /// <summary>En yakın komşu yöntemiyle yeniden boyutlandırma (el ile).</summary>
    public RgbImage ResizeNearest(int newW, int newH)
    {
        var dst = new RgbImage(newW, newH);
        for (int y = 0; y < newH; y++)
        {
            int sy = y * Height / newH;
            for (int x = 0; x < newW; x++)
            {
                int sx = x * Width / newW;
                dst.R[y, x] = R[sy, sx];
                dst.G[y, x] = G[sy, sx];
                dst.B[y, x] = B[sy, sx];
            }
        }
        return dst;
    }
}
