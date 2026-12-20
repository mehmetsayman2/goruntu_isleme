# Görüntü İşleme Ödevleri (C# WinForms)

Tüm haftaların ödevleri tek bir WinForms projesinde toplanır.

## Çalıştırma
- Hazır program: `ImageProcessingApp/bin/Debug/net8.0-windows10.0.19041.0/GoruntuIsleme.exe` (tek dosya, .NET kurulumu gerektirmez, Windows 10 (1809) / 11, 64 bit).
- Visual Studio 2022 ile: `ImageProcessingApp.sln` dosyasını açıp F5. (.NET 8 SDK gerekir.)

## Kullanım
1. **Dosya > Resim Aç** ile bir resim seçin (açılmazsa renkli örnek resim kullanılır).
2. Menüden **Hafta 1 > Ödev ...** seçin. Sonuçlar sağ tarafta başlıklarıyla görünür.
3. Resim üzerinde fareyi gezdirince alttaki çubukta piksel koordinatı ve R, G, B değerleri yazar.
4. Bir sonuca çift tıklayınca büyük pencerede açılır ve kaydedilebilir.
5. **Dosya > Sonuçları Klasöre Kaydet** o ödevin tüm resimlerini PNG olarak kaydeder.

Komut satırından tüm ödevleri varsayılan değerlerle çalıştırıp kaydetmek için:
`GoruntuIsleme.exe --hepsini-kaydet C:\Sonuclar [resim.jpg]`

## Proje yapısı
- `Core/RgbImage.cs` – Görüntüyü R, G, B byte matrisleri olarak tutar. Tüm işlemler bu matrisler üzerinde el ile yazılmış döngülerle yapılır (hazır kütüphane fonksiyonu kullanılmaz).
- `Core/Ops.cs` – Ortak işlemler (gri dönüşüm vb.).
- `Weeks/Week1.cs` – Hafta 1 ödevleri.
- `Weeks/Week2.cs`, `Weeks/Week2Algorithms.cs`, `Weeks/Week2/` – Hafta 2 ödev listesi, algoritmaları ve pencereleri.
- `Weeks/Week3.cs`, `Weeks/Week3Algorithms.cs`, `Weeks/Week3/` – Hafta 3 (geometrik dönüşümler). `Core/Affine.cs` dönüşüm matrisi.
- `Weeks/Week4*.cs`, `Weeks/Week4/` – Hafta 4 (perspektif). `Core/LinearAlgebra.cs` Gauss-Jordan ve perspektif dönüşüm.
- `Core/Filters.cs` – Hafta 5-6 filtreleri (Mean, Median, Gauss, mod, piramit, konservatif, Kuwahara, buzlu cam, netleştirme, normalizasyon). `UI/RegionFilterForm.cs` ve `UI/BrushForm.cs` bölge ve fırça araçları.
- `Weeks/Week7*.cs` – kenar bulma; `Weeks/Week8*.cs` – morfoloji, etiketleme, sayma; `Weeks/Week9*.cs` – aritmetik operatörler; `Weeks/Week10*.cs` – mantıksal operatörler.
- `UI/FrameSource.cs`, `UI/CameraToolForm.cs` – kamera (Windows.Media.Capture), klasör ve yapay sahne kaynakları.
- Her hafta `MainForm.Weeks` listesine eklenir.
- `Cevaplar/` – Yorum ve araştırma isteyen soruların yazılı cevapları.
- `UI/` – Sonuç kutuları, büyük görüntüleyici, sayı girme penceresi.

## Hafta 1 (slayt 62-71)
| Ödev | Yapılan |
|---|---|
| 1 | 0 … N gri geçiş matrisi (N değişken, varsayılan 255) |
| 2 | N x N daire matrisi (N değişken, varsayılan 512). Formüldeki `< 100` (r = 10) ve seçilen r (varsayılan 100) ile iki görüntü |
| 3a | 1000x1000 resmi 2, 5, 10, 25, 50 piksel aralıkla örnekleme (küçük hali + tekrar büyütülmüş hali) |
| 3b | Renk nicemleme: en yakın 10, 50, 100 katına yuvarlama (63 → 60) |
| 4 | Gri dönüşüm + 2, 5, 10, 25 piksellik mozaik (blok ortalaması), başlıkta f(4,11) değeri |
| 5 | R00, 0G0, 00B yapay renklendirme |
| 6 | Bantların gri gösterimi (R,R,R), (G,G,G), (B,B,B) |
| 7 | 6 bant birleşimi (1-2-3, 2-1-3, 1-3-2, 2-3-1, 3-1-2, 3-2-1) |
| 8 | 256x256 gri ve renkli görüntü 8 … 1 bit |
| 8 ek | Slayt 71'deki `new Bitmap(resim, n, n)` kodları (256, 64, 16, 4, 2) |

## Hafta 2 (slayt 58-72)
Etkileşimli ödevler kendi pencerelerinde açılır (Resim Aç / Sonucu Kaydet).

| Ödev | Yapılan |
|---|---|
| 1 | Sürgü ile anlık parlaklık |
| 2 | İki sürgü ile eşikleme: gri resim (renk değeri listesi ile) ve renkli resim (R, G, B ayrı histogram ve sürgüler) |
| 3 | Histogram ile sıkıştırma: tek sürgü, çift sürgü, histogram yenilenir; tıklanan noktanın X, Y, R, G, B değerleri |
| 4 | Histograma sol tık X1, sağ tık X2, "Kontrast Uygula" |
| 5 | Kanal kanal kontrast (6 sınır) ve hazır formül, yan yana karşılaştırma |
| 6 | Tıklayarak poligon çizme (kesikli çerçeve), içindeki bölgeye parlaklık, kontrast, RGB; nokta içinde mi testi |
| 7 | R, G, B, gri histogramları ve istatistikleri |
| 8 | 10 renkli noktadan siyah beyaz resim renklendirme |
| 9 | Gece görüş: kontrast sınırları, orta noktadan kaydırma, bölgesel ışık, otomatik |
| 10 | Renk paleti: ton/doygunluk alanı, açıklık şeridi, özel renkler, 16 milyon rengin hepsi |

Yorum ve açıklamalar: `Cevaplar/Hafta2.md`.

## Hafta 3 (slayt 62-75) – Geometrik dönüşümler
| Ödev | Yapılan |
|---|---|
| 1a, 1b | Tıklayarak ve basılı tutarak taşıma (Geometrik Dönüşümler penceresi) |
| 1c | Merkezden geçen θ açılı eksende aynalama, formülün çıkarılışı `Cevaplar/Hafta3.md` |
| 2 | Kenarlardan tutarak kaydırma (shear), art arda kaydırma, piksel kaybı yok |
| 3 | Tıklanan iki noktadan geçen eksende aynalama |
| 4 | Büyütme: boşluklu, piksel çoğaltma, interpolasyon |
| 5, 13 | İki tıklama ile kırpma, fareyi takip eden kesikli dikdörtgen |
| 6 | %70, %30 ve istenen oranda küçültme (alan ortalaması) |
| 7 | Tıklanan nokta etrafında TextBox açısı ile döndürme (artı işareti) |
| 8 | Köşe / kenar kutucuklarıyla ölçekleme |
| 9 | Piksel değiştirme ve interpolasyon karşılaştırması (yakından görünüm) |
| 10 | Fare ile döndürme (kenarlar fareyi takip eder) |
| 11 | Açısız, 50 piksel kaydırma ile döndürme (saat yönü / tersi) |
| 12a | İleri dönüşüm boşlukları ve ortalama ile doldurma |
| 12b | Köşeden üç kaydırma ile açı kadar döndürme, adım adım |

## Hafta 4 (slayt 45) – Perspektif düzeltme
| Ödev | Yapılan |
|---|---|
| 1 | 1-2-3-4 ve a-b-c-d noktaları fare ile seçilir, 8x8 sistem Gauss-Jordan ile çözülür; alias boşlukları 9 pikselin ortalaması ile doldurulur; ters dönüşüm + interpolasyon ile iyileştirme. Gauss-Jordan araştırması `Cevaplar/Hafta4.md` |

## Hafta 5 (slayt 47-60) – Bulanıklaştırma
| Ödev | Yapılan |
|---|---|
| 1 | Mean, Median, Gauss × 3x3, 5x5, 7x7, 9x9 (süreleriyle); tuz-biber gürültüsü ekleme komutu |
| 2 | Konservatif yumuşatma ve Kuwahara; PSNR ve süre ile karşılaştırma |
| 3 | Reklam bölgesini (poligon) buzlu cam ile gizleme |
| 4 | Gauss'ta σ'nın etkisi, çekirdek resimleri |
| 5 | Poligon ile bina seçimi, dışı bulanık |
| 6 | Fareyi takip eden Blur aracı (boyut, şekil, kenar %, yoğunluk, algoritma) |
| 7 | En çok tekrar eden renk (mod) filtresi, süre ölçümü, Mean/Median karşılaştırması |
| 8 | Piramit çekirdek (1, 3, 5, 7 halkalar), Gauss ile karşılaştırma |

## Hafta 6 (slayt 29-34) – Netleştirme
| Ödev | Yapılan |
|---|---|
| 1 | Mean, Median, Gauss ile bulanık maske netleştirme, Laplace |
| 2 | 3x3'ten 15x15'e artan matrislerle netleştirme |
| 3 | Kırpma / 0-255 normalizasyon / resmin uç değerlerine normalizasyon |
| 4, 6 | Bölge içi net, dışı bulanık; RadioButton ile algoritma seçimi; iç/dış değiştirme |
| 5 | Fareyi takip eden Sharpen aracı |

## Hafta 7 (slayt 35-48) – Kenar Bulma
| Ödev | Yapılan |
|---|---|
| 1 | Sobel, Prewitt, Canny, bulanıklaştırma ve aşındırma ile kenar |
| 2 | Sobel ve Compass ile kenarları açıya göre renklendirme, 10°'lik lejant |
| 3 | Tüm kenar algoritmaları (Roberts, Laplace, LoG, Kirsch, Robinson vb.) |
| 4 | Compass: Kirsch, Robinson, Prewitt pusula; yöne göre renk |
| 5 | Siyah zeminde çizgi açısını Sobel ve Compass ile bulma (düz ve dağınık çizgi) |
| 6 | Notlardaki List<int[,]> şablon programı, sarı kenarlar |
| Araştırma | İçerik tabanlı ölçekleme (seam carving) |

## Hafta 8 (slayt 36-39) – Morfoloji ve bölge etiketleme
| Ödev | Yapılan |
|---|---|
| 1 | Ceviz / fındık sayma: zemin ayırma (Otsu), delik doldurma, açma, etiketleme, alanla 2-ortalama sınıflama; 5 örnek resim |
| 2 | Düz duvar önündeki kişiyi ayırıp manzara önüne yerleştirme |
| 3a | Tuz-biber: 9'luk kare ve 5'lik artı şablonla açma + kapama, PSNR |
| 3b | Kenar açıklıklarını kapama; menüden şablon / işlem, RGB aralığı ile morfoloji aracı |
| 4 | 25 kr / 50 kr / 1 TL sayma (çap oranı), toplam tutar, kenar deseni ile yazı / tura |

## Hafta 9 (slayt 26-69) – Aritmetik operatörler
Kamera gerektiren ödevlerde görüntü kaynağı seçilir: web kamerası, klasördeki resimler (video kareleri), yapay sahne veya açık resim.

| Ödev | Yapılan |
|---|---|
| Notlar | Toplama, çıkarma, çarpma, bölme, sabitle işlemler, harmanlama; kırp / başa sar / mutlak / normalize |
| 1 | Gece görüş kamerası: sürgü ile sabit ekleme ve min→100, max→255 normalizasyon |
| 2, 9, Araştırma 1 | Gölgeli yazı: fark → negatif → eşik; bölme + uyarlamalı eşik; gama |
| 3 | İki resmi elle / otomatik ölçekle ve normalizasyonla toplama, karşılaştırma |
| 4, 7 | Değişen ışıkta ürünü ayırma: ışık oranı, bağıl fark, arka plan güncelleme |
| 5 | Hareket merkezi ve kamera / silah ekseni yatay-dikey dönüş açısı |
| 6 | Ağaç / insan ayırma, insanı + ile takip |
| 8 | Çapraz, saydam, ayarlanabilir yazı |
| 10 | Foto kapan: +, çerçeve, otomatik yakınlaştırma, hareket olunca kaydetme |
| 11 | Camdaki yansımayı kaldırma (ışık kapalı / açık iki resim) |
| 12 | Sadece büyük ve sürekli hareketleri algılama |
| Araştırma 2 | FFT spektrumu, frekans filtreleri, logaritma, histogram eşitleme |

## Hafta 10 (slayt 26-56) – Mantıksal operatörler
| Ödev / Uygulama | Yapılan |
|---|---|
| Araç | AND, OR, XOR, NAND, NOR, XNOR, NOT; iki resim veya sabit; gri ya da siyah-beyaz |
| Uygulama 1 | Kesişim (AND), hareket eden cismi kaybetme (OR) ve bulma (XOR), NOR |
| Uygulama 2, slayt 26 ödevi | Fare ile boyanan hedefle AND maskeleme; dışı bulanık; hedef büyütülmüş; OR ile resim birleştirme |
| Uygulama 3 | 8 bit düzlemi (notlardaki ölçeklerle), bit seçme aracı, grafiği OR / XOR ile ekleme |
| Uygulama 4 | 1, 15, 100, 230, 250 sabitleriyle AND; OR örnekleri |
| 1 | Günlük hayat: optik form okuma (işaret AND anahtar, NOT ile yanlış / boş) |
| 2 | 0. bit ve 5. bit resimlerini toplama / çıkarma |
| 3 | 0. bit hariç tüm bitler (AND 254) |
| 4 | Bit kaydırma: sağa, sola (atma / kırpma), dairesel |

## Hafta 11 – Hough dönüşümü
W11 notlarında numaralı ödev yoktur. Notlarda anlatılan yöntem ve program uygulandı.

| Konu | Yapılan |
|---|---|
| Notlardaki program | Siyah pikseller (R < 128) için c = −m·x + y çizgileri (m, c) uzayında toplanır, kesişim noktası doğruyu verir |
| Doğru aracı | Polar (ρ, θ) ve Kartezyen (m, c) akümülatör; θ adımı, eşik, en çok doğru; akümülatöre tıklayınca o doğru çizilir |
| Doğru tespiti | Kesik ve gürültülü çizgiler; açık resimde Canny + Hough |
| Daire aracı | Notlardaki adımlar: gri, Gauss, Canny, A[a, b, r], oylama, eşik; yarıçap dilimi gösterilir |
| Daire tespiti | Kesik, örtüşen, gürültülü daireler ve Hafta 8 madeni paraları |
