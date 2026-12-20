# Hafta 5 – Bulanıklaştırma: Yazılı Cevaplar

Programda: **Hafta 5** menüsü. Filtrelerin kodu `Core/Filters.cs` içindedir. Hepsi piksel döngüleriyle yazılmıştır.

## Ödev 1 – Mean, Median, Gauss (3x3 … 9x9) ve yorum
Dört resim sırayla **Dosya > Resim Aç** ile açılıp **Ödev 1** çalıştırılır: yüz/saç/kirpik, ızgara (tekrarlayan çizgiler), manzara ve tuz-biber gürültülü resim. Tuz-biber resmi için **"Tuz-biber gürültüsü ekle"** komutu kullanılabilir. Her sonucun başlığında geçen süre yazar.

| Resim | Gözlem | En iyi |
|---|---|---|
| Yüz, saç, kirpik | Mean ve büyük matrisler saç ve kirpik gibi ince ayrıntıları hemen yok eder. Median ince çizgileri (kirpik) de siler ama cilt bölgelerini lekesiz, düz yapar. Gauss ayrıntıyı en yumuşak ve doğal azaltır. | Cilt yumuşatma için **Gauss 3x3–5x5** |
| Izgara / tekrarlayan çizgiler | Mean çizgileri gri bir bulanıklığa çevirir, 7x7–9x9'da ızgara kaybolur. Median ince çizgileri tamamen siler, kalın çizgilerin köşelerini yuvarlar. Gauss çizgileri korur ama kenarlarını yumuşatır. | Çizgiyi korumak için **Gauss 3x3**. Izgarayı yok etmek için **Median 5x5+** |
| Manzara | Küçük matrislerde üç yöntem de benzer. Büyük matrislerde Mean'de kutu şeklinde izler oluşur, Gauss'ta daha doğal bir derinlik bulanıklığı olur. | **Gauss 5x5–7x7** |
| Tuz-biber gürültüsü | Mean ve Gauss siyah/beyaz noktaları yok edemez, sadece etrafa yayar (gri lekeler). **Median noktaları tamamen siler**, kenarları da korur. | **Median 3x3** (yoğun gürültüde 5x5) |

**Genel sonuç:** Gürültü türü önemlidir. Tuz-biber (dürtü) gürültüsünde **Median**, genel yumuşatmada **Gauss** en iyi sonucu verir. **Mean** en hızlı ama en kaba yöntemdir. Matris büyüdükçe bulanıklık ve işlem süresi artar; Median'ın süresi sıralama yüzünden en hızlı artan süredir (programda 9x9 Median, 9x9 Mean'den yaklaşık 10 kat yavaştır).

## Ödev 2 – Ders notlarında olmayan algoritmalar
1. **Konservatif yumuşatma (Conservative Smoothing):** Merkez piksel, komşularının (merkez hariç) en küçüğü ile en büyüğü arasındaysa **hiç değiştirilmez**. Dışındaysa (yani çevresinden çok farklı tek bir nokta ise) en yakın sınıra çekilir. Sadece aykırı noktaları düzelttiği için resmin geri kalanı hiç bulanıklaşmaz.
2. **Kuwahara filtresi:** Pencere 4 çeyreğe bölünür. Her çeyreğin gri değer varyansı (değişkenliği) hesaplanır. Varyansı en küçük olan, yani en düzgün olan çeyreğin ortalaması alınır. Kenarın bir tarafında kalan piksel kenarı geçmeden kendi tarafının ortalamasını alır. Bu yüzden **düz bölgeler yumuşar, kenarlar keskin kalır** (yağlı boya etkisi).

**Karşılaştırma** (%5 tuz-biber gürültülü resim, 3x3; PSNR yüksek = orijinale daha yakın; değerler programda her çalıştırmada başlıklarda yazar):
- **Median** en yüksek PSNR'ı verir. Tuz-biber için en iyisidir.
- **Konservatif**, Mean ve Gauss'tan iyi sonuç verir ve ayrıntıyı en çok korur. Ancak iki gürültü noktası yan yana gelirse onları düzeltemez.
- **Kuwahara** gürültüyü azaltır ve kenarları korur. Daha yavaştır, büyük matrislerde resmi "boyanmış" gibi gösterir.
- **Mean / Gauss** gürültüyü sadece yayar, bu resim türü için uygun değildir.

## Ödev 3 – Reklamı buzlu cam ile gizleme
Reklamın köşelerine tıklanır, sağ tık ile bölge kapanır. Sadece poligonun içindeki piksellere **buzlu cam** uygulanır: her piksel, yarıçap içinden rastgele seçilen bir komşunun rengini alır, sonra 3x3 ortalama ile yumuşatılır. Böylece yazılar okunmaz hale gelir ama renkler korunur. "Matris boyutu" buzlanmanın şiddetini belirler. Pikselin bölgenin içinde olup olmadığı Hafta 2'deki ışın atma yöntemi ile bulunur.

## Ödev 4 – Gauss'ta standart sapmanın (σ) etkisi
Gauss çekirdeği `G(x, y) = e^(−(x² + y²) / (2σ²))` şeklindedir. Programda σ = 0,5, 1, 2, 3, 5 için hem sonuç hem de çekirdeğin kendisi gösterilir. Ayrıca 9x9 sabit matriste sadece σ değiştirilir.
- **σ küçük** (0,5): tepe çok sivridir. Ağırlığın neredeyse tamamı merkez piksele düşer, resim çok az değişir.
- **σ büyüdükçe** tepe yayvanlaşır. Uzak komşuların ağırlığı artar ve bulanıklık artar.
- **σ çok büyük** (9x9'da σ = 20): çekirdek neredeyse düz olur. Gauss, **Mean filtresine** dönüşür.
- Matris boyutu σ'ya uygun olmalıdır (yaklaşık **6σ + 1**). Matris küçük kalırsa çan eğrisi kenarlardan kesilir ve σ'yı artırmak fazla etki yapmaz.

Standart sapma, "verilerin ortalamadan ne kadar yayıldığı" anlamına gelir. Burada da ağırlıkların merkezden ne kadar uzağa yayıldığını belirler.

## Ödev 5 – Bina net, arka plan bulanık
Binanın dış kenarlarına çok sayıda nokta tıklanarak poligon çizilir (dikdörtgen seçeneği de vardır). Kapanınca maske oluşturulur. Maskenin dışındaki pikseller **Mean** (istenirse Median/Gauss) ile bulanıklaştırılır, içi orijinal kalır. Sonuçta nesne net, arka plan bulanık görünür (portre modu etkisi).

## Ödev 6 – Fareyi takip eden Blur aracı
- **a) Boyut:** açılır menüden (10–200 piksel) seçilir.
- **b) Şekil:** Daire veya Kare. Daire için uzaklık `√(dx² + dy²)`, kare için `max(|dx|, |dy|)` kullanılır.
- **c) Kenar %:** fırçanın içinde karışım oranı α hesaplanır. Kenar %e ise merkezden `R·(1 − e)` uzaklığa kadar α = 1, sonra kenarda 0'a doğrusal iner. %100'de merkezden itibaren azalır, %50'de yarıdan sonra azalır. `yeni = eski·(1 − α) + bulanık·α`
- **d) Yoğunluk:** matris boyutunu belirler (%10 → 3x3, %50 → 9x9, %100 → 15x15).
- **e) Algoritma:** Mean, Median, Gauss.
Sol tuş basılıyken fare hareket ettikçe fırçanın içi işlenir. Aynı yerden tekrar geçince bulanıklık artar.

## Ödev 7 – En çok tekrar eden renk (mod) filtresi
Pencere içindeki piksellerin gri değerleri sayılır. En çok tekrar eden gri değere sahip pikselin rengi atanır (eşitlikte merkez piksele en yakın olan seçilir). Notlardaki örnekte 3 en çok tekrar ettiği için 3 atanır.

**Performans:** Süreler başlıklarda yazar. Sayma işlemi sıralamadan hızlıdır, bu yüzden mod filtresi Median'dan hızlı, Mean'den yavaştır. Matris büyüdükçe süre n² ile artar.

**Karşılaştırma:**
- Mod filtresi kenarları **bulanıklaştırmaz**, çünkü yeni renk üretmez, var olan bir rengi seçer. Düz renkli bölgeleri tek renge çevirir ve **posterize / suluboya** benzeri bir görüntü oluşturur.
- **Çizimlerde, logolarda, haritalarda, az renkli resimlerde** ve JPEG bloklanmasında mantıklı sonuç verir: renk bölgelerini temizler, kenarları keskin tutar.
- Fotoğraflarda (yumuşak geçişler, ten rengi) geçişleri basamaklı yapar. Mean ve Median daha doğal görünür.
- Yoğun tuz-biber gürültüsünde siyah veya beyaz en sık değer olabilir. O durumda gürültüyü silemez; Median daha iyidir.

## Ödev 8 – Piramit çekirdek
İç içe halkalar aynı değeri alır ve değerler doğrusal artar: **değer = 2·(r − halka) + 1**, halka = max(|x|, |y|). 7x7 için dıştan içe **1, 3, 5, 7** olur (notlardaki gibi). Programda 3x3–9x9 sonuçları, 9x9 Gauss ile karşılaştırma ve iki çekirdeğin resmi gösterilir.

**Yorum:** Piramit, ağırlıkları Gauss gibi merkezden kenara azaltır ama doğrusal azaltır. Gauss'ta ise azalma çan eğrisi gibi önce yavaş, sonra hızlıdır. Sonuç Mean'den daha yumuşak, Gauss'a yakındır. Kare halkalar yüzünden çapraz yönlerde Gauss'tan biraz daha fazla bulanıklaştırır.
