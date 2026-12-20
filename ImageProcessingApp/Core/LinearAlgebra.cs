namespace ImageProcessingApp.Core;

/// <summary>Doğrusal denklem sistemleri (el ile yazılmış Gauss-Jordan yok etme yöntemi).</summary>
public static class LinearAlgebra
{
    /// <summary>
    /// A·x = b sistemini Gauss-Jordan yöntemiyle çözer.
    /// [A | b] genişletilmiş matrisi satır işlemleriyle [I | x] haline getirilir.
    /// Sayısal kararlılık için her sütunda mutlak değeri en büyük eleman pivot seçilir (kısmi pivotlama).
    /// </summary>
    public static double[] SolveGaussJordan(double[,] a, double[] b)
    {
        int n = b.Length;
        var m = new double[n, n + 1];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++) m[i, j] = a[i, j];
            m[i, n] = b[i];
        }

        for (int col = 0; col < n; col++)
        {
            // 1) Pivot seçimi
            int pivot = col;
            for (int r = col + 1; r < n; r++)
                if (Math.Abs(m[r, col]) > Math.Abs(m[pivot, col])) pivot = r;
            if (Math.Abs(m[pivot, col]) < 1e-12)
                throw new InvalidOperationException("Matris tekil: noktalar doğrusal olmamalı (3 nokta aynı doğru üzerinde olmamalı).");

            // 2) Satır değiştirme
            if (pivot != col)
                for (int j = 0; j <= n; j++) (m[col, j], m[pivot, j]) = (m[pivot, j], m[col, j]);

            // 3) Pivot satırını pivota bölerek pivotu 1 yap
            double p = m[col, col];
            for (int j = col; j <= n; j++) m[col, j] /= p;

            // 4) Diğer TÜM satırlarda (üstte ve altta) bu sütunu sıfırla
            for (int r = 0; r < n; r++)
            {
                if (r == col) continue;
                double f = m[r, col];
                if (f == 0) continue;
                for (int j = col; j <= n; j++) m[r, j] -= f * m[col, j];
            }
        }

        var x = new double[n];
        for (int i = 0; i < n; i++) x[i] = m[i, n];
        return x;
    }
}

/// <summary>
/// Perspektif (projektif) dönüşüm:
///   x' = (a·x + b·y + c) / (g·x + h·y + 1)
///   y' = (d·x + e·y + f) / (g·x + h·y + 1)
/// 8 bilinmeyen (a..h), 4 nokta çifti ile 8 denklemden bulunur.
/// </summary>
public sealed class Homography
{
    public double[] K { get; }   // a, b, c, d, e, f, g, h

    private Homography(double[] k) { K = k; }

    /// <summary>src[i] noktasını dst[i] noktasına götüren dönüşümü 8x8 sistemi çözerek bulur.</summary>
    public static Homography FromPoints(IList<PointF> src, IList<PointF> dst)
    {
        var a = new double[8, 8];
        var b = new double[8];
        for (int i = 0; i < 4; i++)
        {
            double x = src[i].X, y = src[i].Y, u = dst[i].X, v = dst[i].Y;
            // a·x + b·y + c - g·x·u - h·y·u = u
            a[2 * i, 0] = x; a[2 * i, 1] = y; a[2 * i, 2] = 1;
            a[2 * i, 6] = -x * u; a[2 * i, 7] = -y * u;
            b[2 * i] = u;
            // d·x + e·y + f - g·x·v - h·y·v = v
            a[2 * i + 1, 3] = x; a[2 * i + 1, 4] = y; a[2 * i + 1, 5] = 1;
            a[2 * i + 1, 6] = -x * v; a[2 * i + 1, 7] = -y * v;
            b[2 * i + 1] = v;
        }
        return new Homography(LinearAlgebra.SolveGaussJordan(a, b));
    }

    public (double X, double Y) Apply(double x, double y)
    {
        double w = K[6] * x + K[7] * y + 1;
        return ((K[0] * x + K[1] * y + K[2]) / w, (K[3] * x + K[4] * y + K[5]) / w);
    }
}
