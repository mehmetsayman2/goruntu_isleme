using ImageProcessingApp.Core;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>Mantıksal (bitsel) işlemler.</summary>
public enum LogicOp { And, Or, Xor, Nand, Nor, Xnor }

/// <summary>Hafta 10: mantıksal operatörler, bit dilimleme, bit kaydırma.</summary>
public static class Week10Algorithms
{
    public static string Name(LogicOp op) => op switch
    {
        LogicOp.And => "AND", LogicOp.Or => "OR", LogicOp.Xor => "XOR",
        LogicOp.Nand => "NAND", LogicOp.Nor => "NOR", _ => "XNOR",
    };

    /// <summary>8 bitlik iki sayının karşılıklı bitlerine işlem uygular (ör. 127 OR 128 = 255, 127 OR 126 = 127).</summary>
    public static int Apply(LogicOp op, int a, int b) => op switch
    {
        LogicOp.And => a & b,
        LogicOp.Or => a | b,
        LogicOp.Xor => a ^ b,
        LogicOp.Nand => ~(a & b) & 0xFF,
        LogicOp.Nor => ~(a | b) & 0xFF,
        _ => ~(a ^ b) & 0xFF,
    };

    /// <summary>
    /// Notlardaki yöntemin karşılığı: sayı 8 haneli ikili metne çevrilip bit bit işlenir.
    /// (Programda hızlı olduğu için &amp;, |, ^ kullanılır; bu fonksiyon aynı sonucu verdiğini göstermek içindir.)
    /// </summary>
    public static int ApplyByString(LogicOp op, int a, int b)
    {
        string s1 = Convert.ToString(a, 2).PadLeft(8, '0'), s2 = Convert.ToString(b, 2).PadLeft(8, '0');
        var result = new System.Text.StringBuilder();
        for (int i = 0; i < 8; i++)
        {
            bool b1 = s1[i] == '1', b2 = s2[i] == '1';
            bool r = op switch
            {
                LogicOp.And => b1 && b2, LogicOp.Or => b1 || b2, LogicOp.Xor => b1 != b2,
                LogicOp.Nand => !(b1 && b2), LogicOp.Nor => !(b1 || b2), _ => b1 == b2,
            };
            result.Append(r ? '1' : '0');
        }
        return Convert.ToInt32(result.ToString(), 2);
    }

    /// <summary>İki resmin her kanalına bitsel işlem (ikinci resim gerekirse birincinin boyutuna getirilir).</summary>
    public static RgbImage Combine(RgbImage a, RgbImage b, LogicOp op)
    {
        b = A9.Match(b, a);
        var o = new RgbImage(a.Width, a.Height);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
                o.SetPixel(x, y, (byte)Apply(op, a.R[y, x], b.R[y, x]), (byte)Apply(op, a.G[y, x], b.G[y, x]), (byte)Apply(op, a.B[y, x], b.B[y, x]));
        return o;
    }

    /// <summary>Sabit sayı ile bitsel işlem ve ölçekleme (notlardaki Uygulama 4: ör. 15 ile AND, 10x ölçek).</summary>
    public static RgbImage WithConstant(RgbImage a, LogicOp op, int c, int scale = 1)
    {
        var lut = new byte[256];
        for (int i = 0; i < 256; i++) lut[i] = RgbImage.Clamp(Apply(op, i, c) * scale);
        return Ops.ApplyLut(a, lut);
    }

    public static RgbImage Not(RgbImage a) => A9.Negative(a);

    /// <summary>Gri resmi siyah-beyaza çevirir (eşikten büyük → 255).</summary>
    public static RgbImage BlackWhite(RgbImage a, int threshold)
    {
        var o = new RgbImage(a.Width, a.Height);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++) o.SetGray(x, y, Ops.GrayValue(a.R[y, x], a.G[y, x], a.B[y, x]) > threshold ? 255 : 0);
        return o;
    }

    // ------------------------------------------------------------ Bit dilimleme, bit seçme, kaydırma
    /// <summary>
    /// Bit dilimleme (Uygulama 3): sadece seçilen bit bırakılır (sayı, 2^bit ile AND'lenir), sonuç ölçek ile çarpılır ve 255'te kırpılır.
    /// bit: 0 = en düşük anlamlı, 7 = en yüksek anlamlı bit.
    /// </summary>
    public static RgbImage BitPlane(RgbImage a, int bit, int scale) => WithConstant(a, LogicOp.And, 1 << bit, scale);

    /// <summary>Bit düzlemi siyah-beyaz: bit 1 ise beyaz.</summary>
    public static RgbImage BitPlaneBinary(RgbImage a, int bit)
    {
        var lut = new byte[256];
        for (int i = 0; i < 256; i++) lut[i] = (byte)(((i >> bit) & 1) * 255);
        return Ops.ApplyLut(a, lut);
    }

    /// <summary>Seçilen bitlerin maskesi ile AND (Ödev 3: 0 biti hariç hepsi → maske 1111 1110 = 254).</summary>
    public static RgbImage KeepBits(RgbImage a, int mask, int scale = 1) => WithConstant(a, LogicOp.And, mask & 0xFF, scale);

    /// <summary>
    /// Bit kaydırma (Ödev 4). n &gt; 0 sola (×2^n), n &lt; 0 sağa (÷2^n).
    /// Sola kaydırmada 8 bit dışına taşan bitler atılır (wrap) ya da 255'te kırpılır.
    /// rotate = dairesel kaydırma (dışarı çıkan bit diğer uçtan girer).
    /// </summary>
    public static RgbImage Shift(RgbImage a, int n, bool clamp, bool rotate = false)
    {
        var lut = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            int v;
            if (rotate)
            {
                int k = ((n % 8) + 8) % 8;
                v = ((i << k) | (i >> (8 - k))) & 0xFF;
            }
            else if (n >= 0) v = clamp ? Math.Min(255, i << n) : (i << n) & 0xFF;
            else v = i >> -n;
            lut[i] = (byte)v;
        }
        return Ops.ApplyLut(a, lut);
    }

    // ------------------------------------------------------------ Ödev 2: bit düzlemlerinde aritmetik
    /// <summary>
    /// 0. bit resmi (değerler 0 / 1) ve 5. bit resmi (0 / 32) ile toplama ve çıkarma.
    /// Toplam: 0, 1, 32, 33 değerleri; fark: −1, 0, 31, 32. Görünür olmaları için normalize edilir.
    /// </summary>
    public static (RgbImage Bit0, RgbImage Bit5, A9.Planes Sum, A9.Planes Diff05, A9.Planes Diff50) Bits0And5(RgbImage a)
    {
        var b0 = BitPlane(a, 0, 1);
        var b5 = BitPlane(a, 5, 1);
        return (b0, b5, A9.Add(b0, b5), A9.Subtract(b0, b5), A9.Subtract(b5, b0));
    }

    // ------------------------------------------------------------ Maskeleme (Uygulama 2, Ödev 1)
    /// <summary>Maske (true = hedef) 255 / 0 resmine çevrilir; resim AND maske → sadece hedef görünür.</summary>
    public static RgbImage MaskImage(bool[,] m)
    {
        int h = m.GetLength(0), w = m.GetLength(1);
        var o = new RgbImage(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (m[y, x]) o.SetGray(x, y, 255);
        return o;
    }

    /// <summary>Hedef dışında kalan bölgeye başka bir resmin pikselleri konur (bulanık, karartılmış vb.).</summary>
    public static RgbImage Compose(RgbImage inside, RgbImage outside, bool[,] mask)
    {
        var o = outside.Clone();
        for (int y = 0; y < o.Height; y++)
            for (int x = 0; x < o.Width; x++)
                if (mask[y, x]) o.SetPixel(x, y, inside.R[y, x], inside.G[y, x], inside.B[y, x]);
        return o;
    }

    /// <summary>Boyalı bölgeyi (ör. siyaha boyanmış hedef) farkla bulur: orijinal ile boyalı kopya arasında değişen pikseller.</summary>
    public static bool[,] PaintedMask(RgbImage original, RgbImage painted, int tol = 30)
    {
        var o = new bool[original.Height, original.Width];
        for (int y = 0; y < original.Height; y++)
            for (int x = 0; x < original.Width; x++)
                o[y, x] = Math.Abs(original.R[y, x] - painted.R[y, x]) + Math.Abs(original.G[y, x] - painted.G[y, x]) + Math.Abs(original.B[y, x] - painted.B[y, x]) > tol;
        return o;
    }

    /// <summary>Küçük resmi büyük resmin boyutuna siyahla doldurarak getirir (Uygulama 2 - OR ile birleştirme).</summary>
    public static RgbImage PadTo(RgbImage small, int w, int h, int ox = 0, int oy = 0)
    {
        var o = new RgbImage(w, h);
        for (int y = 0; y < small.Height && y + oy < h; y++)
            for (int x = 0; x < small.Width && x + ox < w; x++)
                o.SetPixel(x + ox, y + oy, small.R[y, x], small.G[y, x], small.B[y, x]);
        return o;
    }

    // ------------------------------------------------------------ Ödev 1: optik form okuma
    /// <summary>Optik formun düzeni: soru sayısı, şık sayısı ve her kutucuğun merkezi.</summary>
    public sealed class OpticLayout
    {
        public int Questions { get; init; } = 20;
        public int Options { get; init; } = 5;
        public int Width { get; init; } = 520;
        public int Height { get; init; } = 640;
        public int Radius { get; init; } = 9;

        public (int X, int Y) Center(int q, int o)
        {
            int col = q / 10, row = q % 10;
            return (90 + col * 240 + o * 30, 120 + row * 48);
        }
    }

    /// <summary>
    /// Öğrencinin işaretlerini okur: her kutucuğun içindeki koyu piksel oranı %50'den fazlaysa işaretli.
    /// Sonuç ikili resim (işaret = 1) olarak da döner.
    /// </summary>
    public static (bool[,] Marks, bool[,] MarkImage) ReadMarks(RgbImage sheet, OpticLayout L, int darkThreshold = 80)
    {
        var marks = new bool[L.Questions, L.Options];
        var img = new bool[sheet.Height, sheet.Width];
        for (int y = 0; y < sheet.Height; y++)
            for (int x = 0; x < sheet.Width; x++)
                img[y, x] = Ops.GrayValue(sheet.R[y, x], sheet.G[y, x], sheet.B[y, x]) < darkThreshold;
        int r = L.Radius - 2;
        for (int q = 0; q < L.Questions; q++)
            for (int o = 0; o < L.Options; o++)
            {
                var (cx, cy) = L.Center(q, o);
                int dark = 0, n = 0;
                for (int y = cy - r; y <= cy + r; y++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > r * r || x < 0 || y < 0 || x >= sheet.Width || y >= sheet.Height) continue;
                        n++; if (img[y, x]) dark++;
                    }
                marks[q, o] = n > 0 && dark > n / 2;
            }
        return (marks, img);
    }

    /// <summary>Cevap anahtarı kutucuklarının ikili resmi (doğru şıkların içi 1).</summary>
    public static bool[,] KeyImage(int[] key, OpticLayout L)
    {
        var m = new bool[L.Height, L.Width];
        int r = L.Radius - 2;
        for (int q = 0; q < L.Questions; q++)
        {
            var (cx, cy) = L.Center(q, key[q]);
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) m[y, x] = true;
        }
        return m;
    }

    /// <summary>
    /// Mantıksal operatörlerle puanlama (kutucuk düzeyinde):
    ///  doğru = işaret AND anahtar, yanlış = işaret AND (NOT anahtar), boş = (NOT işaret) AND anahtar.
    /// Bir soruda birden fazla işaret varsa (XOR ile tek işaret kontrolü) soru geçersiz sayılır.
    /// </summary>
    public static (int Correct, int Wrong, int Empty, int Invalid, string[] PerQuestion) Grade(bool[,] marks, int[] key)
    {
        int q = key.Length, opts = marks.GetLength(1);
        int c = 0, w = 0, e = 0, inv = 0;
        var per = new string[q];
        for (int i = 0; i < q; i++)
        {
            int count = 0;
            for (int o = 0; o < opts; o++) if (marks[i, o]) count++;
            bool keyMarked = marks[i, key[i]];
            if (count == 0) { e++; per[i] = "Boş"; }
            else if (count > 1) { inv++; per[i] = "Çift işaret"; }
            else if (keyMarked) { c++; per[i] = "Doğru"; }
            else { w++; per[i] = "Yanlış"; }
        }
        return (c, w, e, inv, per);
    }
}
