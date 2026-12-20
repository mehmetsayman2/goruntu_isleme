using ImageProcessingApp.Core;
using ImageProcessingApp.Weeks.Week9;
using A9 = ImageProcessingApp.Weeks.Week9Algorithms;

namespace ImageProcessingApp.Weeks;

/// <summary>
/// Hafta 9 ödevleri (ES_ImageProcessing_W9, slayt 26-69): aritmetik operatörler.
/// Kamera gerektiren ödevler kamera, klasördeki resimler (video kareleri) veya yapay sahne ile çalışır.
/// </summary>
public sealed class Week9Assignments : IWeek
{
    public string Title => "Hafta 9";

    public IReadOnlyList<Assignment> Assignments { get; } = new List<Assignment>
    {
        Assignment.Interactive("Aritmetik operatörler (toplama, çıkarma, çarpma, bölme, harmanlama)",
            "Notlardaki tüm işlemler ve sınırı aşan değerler için kırpma / başa sarma / mutlak değer / normalizasyon.",
            host => new ArithmeticForm(host.InputImage)),

        Assignment.Interactive("Ödev 1 - Gece görüş kamerası (sabit ekleme / normalizasyon)",
            "a) Sürgü ile sabit sayı eklenir. b) En küçük değer sürgüdeki değere (100), en büyük 255'e normalize edilir.",
            host => new NightCameraForm(host.InputImage)),

        Assignment.Interactive("Ödev 2, 9 ve Araştırma 1 - Gölgeli yazıyı okunaklı yapma",
            "Notlardaki fark → negatif → eşik yöntemi; gelişmiş: bölme ile gölge düzeltme + uyarlamalı eşik; gama düzeltmesi.",
            host => new TextReadForm(host.InputImage)),

        Assignment.Interactive("Ödev 3 - İki resmi ölçekli toplama (elle / otomatik / normalizasyon)",
            "a) Sürgülerle ölçek, b) ortalamalara göre otomatik ölçek, c) ham toplam + normalizasyon.",
            host => new BlendForm(host.InputImage)),

        new("Ödev 3 - Üç yöntemin karşılaştırması (sonuç resimleri)",
            "Koyu ve açık iki resim; elle, otomatik ve normalizasyonlu toplama yan yana.",
            host => Odev3(host.InputImage)),

        Assignment.Interactive("Ödev 4 ve 7 - Değişen ışıkta ürünü zeminden ayırma",
            "Arka plan çıkarma ve eşikleme; ışığa dayanıklı yöntem genel ışık oranını bulur ve arka planı günceller.",
            host => new BeltForm(host.InputImage)),

        Assignment.Interactive("Ödev 5 - Hedef merkezi ve kamera / silah ekseni açısı",
            "Hareketli piksellerin ağırlık merkezi bulunur; görüş açısına göre yatay ve dikey dönüş açısı hesaplanır.",
            host => new MotionForm(MotionMode.Aim, host.InputImage)),

        Assignment.Interactive("Ödev 6 - Ağaç ile insanı ayırma, + işareti ile takip",
            "Yerinde sallanan hareket ağaç, sahnede ilerleyen hareket insan sayılır; insan + işareti ile takip edilir.",
            host => new MotionForm(MotionMode.TreeHuman, host.InputImage)),

        Assignment.Interactive("Ödev 8 - Çapraz ve saydam yazı",
            "Yazı, boyut, saydamlık, açı, renk ve döşeme ayarlanabilir.",
            host => new WatermarkForm(host.InputImage)),

        Assignment.Interactive("Ödev 10 - Foto kapan (hedef +, çerçeve, yakınlaştırma)",
            "Boş sahne ile fark; hareketli nesneler çerçevelenir, ağırlık merkezine + konur, en büyüğü yakınlaştırılır, istenirse kaydedilir.",
            host => new MotionForm(MotionMode.PhotoTrap, host.InputImage)),

        Assignment.Interactive("Ödev 11 - Camdaki yansımayı kaldırma",
            "Işık kapalı ve açık iki resim; pencere içinde yansımasız dışarısı, dışında aydınlık oda.",
            host => new ReflectionForm(host.InputImage)),

        Assignment.Interactive("Ödev 12 - Sadece büyük hareketleri algılama",
            "Yaprak, sinek ve küçük gölgeler alan, süreklilik ve yer değiştirme ile elenir; büyük nesnelere + konur.",
            host => new MotionForm(MotionMode.LargeOnly, host.InputImage)),

        Assignment.Interactive("Araştırma 2 - Fourier, logaritma, histogram eşitleme, frekans filtresi",
            "FFT ile genlik spektrumu, alçak / yüksek geçiren filtreler, logaritma operatörü ve histogram eşitleme.",
            host => new FourierForm(host.InputImage)),

        new("Araştırma 2 - Sonuç resimleri",
            "Spektrum, filtreler, logaritma ve histogram eşitleme sonuçları.",
            host => Arastirma2(host.InputImage)),
    };

    public static List<ImageResult> Odev3(RgbImage input)
    {
        var dark = A9.Scale(Ops.LimitSize(input, 600), 0.35).ToImage();
        var light = A9.Match(Week8Samples.Landscape(), dark);
        var (k1, k2) = A9.AutoScales(dark, light);
        var sum = A9.Add(dark, light);
        return new List<ImageResult>
        {
            new($"1. resim (koyu, ortalama {A9.Mean(dark):0})", dark),
            new($"2. resim (açık, ortalama {A9.Mean(light):0})", light),
            new("Ham toplam (255'te kırpıldı, beyazlama)", sum.ToImage(Overflow.Clamp)),
            new("a) Elle ölçek: 1.8·P1 + 0.6·P2", A9.AddScaled(dark, 1.8, light, 0.6).ToImage()),
            new($"b) Otomatik ölçek: {k1:0.00}·P1 + {k2:0.00}·P2", A9.AddScaled(dark, k1, light, k2).ToImage()),
            new("c) Ham toplam + normalizasyon", sum.ToImage(Overflow.Normalize)),
        };
    }

    public static List<ImageResult> Arastirma2(RgbImage input)
    {
        var src = Ops.LimitSize(input, 600);
        var f = A9.ToFrequency(src, 256);
        var list = new List<ImageResult> { new("Orijinal", src), new("Genlik spektrumu (log)", A9.Spectrum(f)) };
        foreach (var (kind, d0, name) in new[] { (A9.FreqFilter.ButterworthLow, 25.0, "Butterworth alçak geçiren (D0=25)"), (A9.FreqFilter.GaussHigh, 15.0, "Gauss yüksek geçiren (D0=15)"), (A9.FreqFilter.IdealLow, 25.0, "İdeal alçak geçiren (D0=25, halkalanma)") })
        {
            var (img, spec) = A9.ApplyFrequencyFilter(f, kind, d0);
            list.Add(new ImageResult(name + " - spektrum", spec));
            list.Add(new ImageResult(name, img));
        }
        var dark = A9.Scale(src, 0.25).ToImage();
        list.Add(new ImageResult("Koyu resim", dark));
        list.Add(new ImageResult("Logaritma operatörü", A9.LogOperator(dark)));
        list.Add(new ImageResult("Histogram eşitleme", A9.HistogramEqualize(dark)));
        return list;
    }
}
