namespace ImageProcessingApp.Core;

/// <summary>
/// 2B afin dönüşüm matrisi (el ile yazılmış):
///   [x']   [A B C] [x]
///   [y'] = [D E F] [y]
///   [1 ]   [0 0 1] [1]
/// Taşıma, ölçekleme, döndürme, kaydırma (shear) ve aynalama bu matrisle ifade edilir.
/// </summary>
public readonly struct Affine
{
    public readonly double A, B, C, D, E, F;

    public Affine(double a, double b, double c, double d, double e, double f)
    {
        A = a; B = b; C = c; D = d; E = e; F = f;
    }

    public static Affine Identity => new(1, 0, 0, 0, 1, 0);
    public static Affine Translate(double dx, double dy) => new(1, 0, dx, 0, 1, dy);
    public static Affine Scale(double sx, double sy) => new(sx, 0, 0, 0, sy, 0);

    /// <summary>Saat yönünde döndürme (ekranda y aşağı doğru olduğu için).</summary>
    public static Affine Rotate(double radians)
    {
        double c = Math.Cos(radians), s = Math.Sin(radians);
        return new Affine(c, -s, 0, s, c, 0);
    }

    /// <summary>Yatay kaydırma: x' = x + k·y</summary>
    public static Affine ShearX(double k) => new(1, k, 0, 0, 1, 0);

    /// <summary>Dikey kaydırma: y' = y + k·x</summary>
    public static Affine ShearY(double k) => new(1, 0, 0, k, 1, 0);

    /// <summary>(cx, cy) noktası etrafında döndürme.</summary>
    public static Affine RotateAround(double radians, double cx, double cy)
        => Translate(cx, cy) * Rotate(radians) * Translate(-cx, -cy);

    /// <summary>(x0, y0)'dan geçen ve θ açısı yapan eksene göre aynalama.</summary>
    public static Affine MirrorLine(double x0, double y0, double theta)
    {
        // x2 = x1 + 2Δ(-sinθ), y2 = y1 + 2Δ(cosθ), Δ = (x1-x0)sinθ - (y1-y0)cosθ
        double s = Math.Sin(theta), c = Math.Cos(theta);
        // Açılınca: x2 = x1(1 - 2s²) + y1(2sc) + ..., y2 = x1(2sc) + y1(1 - 2c²) + ...
        double a = 1 - 2 * s * s, b = 2 * s * c, d = 2 * s * c, e = 1 - 2 * c * c;
        double cx = 2 * s * (x0 * s - y0 * c);
        double cy = -2 * c * (x0 * s - y0 * c);
        return new Affine(a, b, cx, d, e, cy);
    }

    /// <summary>Önce n, sonra m uygulanır: (m * n)(p) = m(n(p)).</summary>
    public static Affine operator *(Affine m, Affine n) => new(
        m.A * n.A + m.B * n.D, m.A * n.B + m.B * n.E, m.A * n.C + m.B * n.F + m.C,
        m.D * n.A + m.E * n.D, m.D * n.B + m.E * n.E, m.D * n.C + m.E * n.F + m.F);

    public (double X, double Y) Apply(double x, double y) => (A * x + B * y + C, D * x + E * y + F);

    /// <summary>Sadece doğrusal kısım (taşıma hariç) — vektörler için.</summary>
    public (double X, double Y) ApplyVector(double x, double y) => (A * x + B * y, D * x + E * y);

    public double Determinant => A * E - B * D;

    public Affine Inverse()
    {
        double det = Determinant;
        if (Math.Abs(det) < 1e-12) throw new InvalidOperationException("Matris tersinir değil.");
        double ia = E / det, ib = -B / det, id = -D / det, ie = A / det;
        return new Affine(ia, ib, -(ia * C + ib * F), id, ie, -(id * C + ie * F));
    }
}
