namespace ImageProcessingApp.Core;

/// <summary>Renk uzayı dönüşümleri (el ile yazılmış formüller).</summary>
public static class ColorSpace
{
    /// <summary>HSL → RGB. h: 0..360, s ve l: 0..1</summary>
    public static (byte R, byte G, byte B) HslToRgb(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s;          // renk yoğunluğu (chroma)
        double hp = (h % 360) / 60.0;
        double x = c * (1 - Math.Abs(hp % 2 - 1));
        double r1 = 0, g1 = 0, b1 = 0;
        if (hp < 1) { r1 = c; g1 = x; }
        else if (hp < 2) { r1 = x; g1 = c; }
        else if (hp < 3) { g1 = c; b1 = x; }
        else if (hp < 4) { g1 = x; b1 = c; }
        else if (hp < 5) { r1 = x; b1 = c; }
        else { r1 = c; b1 = x; }
        double m = l - c / 2;
        return (RgbImage.Clamp((r1 + m) * 255), RgbImage.Clamp((g1 + m) * 255), RgbImage.Clamp((b1 + m) * 255));
    }

    /// <summary>RGB → HSL. Dönüş: h 0..360, s ve l 0..1</summary>
    public static (double H, double S, double L) RgbToHsl(byte r, byte g, byte b)
    {
        double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
        double max = Math.Max(rf, Math.Max(gf, bf)), min = Math.Min(rf, Math.Min(gf, bf));
        double l = (max + min) / 2, d = max - min, h = 0, s = 0;
        if (d > 1e-9)
        {
            s = d / (1 - Math.Abs(2 * l - 1));
            if (max == rf) h = 60 * (((gf - bf) / d) % 6);
            else if (max == gf) h = 60 * ((bf - rf) / d + 2);
            else h = 60 * ((rf - gf) / d + 4);
            if (h < 0) h += 360;
        }
        return (h, s, l);
    }

    /// <summary>RGB → YCbCr (Y parlaklık, Cb ve Cr renk farkları).</summary>
    public static (double Y, double Cb, double Cr) RgbToYCbCr(byte r, byte g, byte b)
    {
        double y = 0.299 * r + 0.587 * g + 0.114 * b;
        double cb = 128 - 0.168736 * r - 0.331264 * g + 0.5 * b;
        double cr = 128 + 0.5 * r - 0.418688 * g - 0.081312 * b;
        return (y, cb, cr);
    }

    /// <summary>YCbCr → RGB</summary>
    public static (byte R, byte G, byte B) YCbCrToRgb(double y, double cb, double cr)
    {
        double r = y + 1.402 * (cr - 128);
        double g = y - 0.344136 * (cb - 128) - 0.714136 * (cr - 128);
        double b = y + 1.772 * (cb - 128);
        return (RgbImage.Clamp(r), RgbImage.Clamp(g), RgbImage.Clamp(b));
    }
}
