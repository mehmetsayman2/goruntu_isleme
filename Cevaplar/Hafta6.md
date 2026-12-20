# Hafta 6 – Netleştirme: Yazılı Cevaplar

Programda: **Hafta 6** menüsü.

## Yöntem
Netleştirme (bulanık maske, unsharp masking):
`netleştirilmiş = orijinal + k · (orijinal − bulanık)`
`(orijinal − bulanık)` farkı resmin **kenarlarını ve ayrıntılarını** verir. Bu fark orijinale eklenince kenarlar belirginleşir.

## Ödev 1 – Mean dışında Median ve Gauss ile netleştirme
Programda bulanık resim üç yöntemle elde edilip netleştirme yapılır (3x3 ve 5x5):
- **Mean ile:** kenarlar belirginleşir, ama düz bölgelerdeki gürültü de artar. Kenarların etrafında hafif "hale" oluşur.
- **Gauss ile:** en doğal sonuç. Gauss yüksek frekansları yumuşak ayırdığı için hale daha azdır.
- **Median ile:** median kenarları koruduğu için fark (orijinal − median) sadece **ince ayrıntıları ve noktaları** içerir. Saç, doku gibi ince ayrıntılar güçlenir, büyük kenarlarda hale oluşmaz. Gürültüyü de güçlendirir.
- Ayrıca **Laplace (kenar bulma)** ile netleştirme: `kenar = 4·merkez − (üst + alt + sol + sağ)`, sonuç = orijinal + kenar.

## Ödev 2 – Matris boyutunu aşama aşama artırma
Önce resim Gauss 9x9 ile bulanıklaştırılır. Sonra 3x3, 5x5, 7x7, 9x9, 11x11, 15x15 matrislerle netleştirilir; başlıkta orijinale yakınlık (PSNR) yazar.
- Küçük matris (3x3) sadece çok ince ayrıntıları yakalar. Bulanık resimde ince ayrıntı kalmadığı için etkisi azdır.
- Matris büyüdükçe **daha geniş kenarlar** yakalanır ve bulanık resim gözle görülür şekilde netleşir.
- Bulanıklıktan çok daha büyük matrislerde kenarların etrafında kalın haleler ve aşırı kontrast oluşur.
- **Sonuç:** Matris boyutu, resimdeki bulanıklığın genişliği kadar seçilmelidir.

## Ödev 3 – Normalizasyon
Netleştirmede sonuç 0–255 dışına çıkabilir (ör. −120 … 380). Üç yöntem karşılaştırılır:
1. **Kırpma:** 0'ın altı 0, 255'in üstü 255. Basittir ama kırpılan bölgelerde ayrıntı kaybolur.
2. **0–255'e normalizasyon:** `yeni = (değer − min) · 255 / (max − min)`. Hiçbir değer kaybolmaz. Ama birkaç uç değer yüzünden resmin geneli sıkışır ve gri, soluk görünür.
3. **Resmin uç değerlerine normalizasyon:** resimde hiç siyah veya beyaz yoksa (ör. 30–230), dışarı taşan değerler 0–255'e değil, **resmin kendi en küçük ve en büyük değerine** ölçeklenir: `yeni = 30 + (değer − min) · (230 − 30) / (max − min)`. Resmin orijinal parlaklık aralığı korunur.

Programda hem normal resim hem de 30–230 aralığına getirilmiş bir resim üzerinde üç sonuç yan yana gösterilir. Tüm netleştirme işlemleri `Filters.SharpenRaw` ile sınırlanmamış değerler üzerinde yapılır; normalizasyon en sonda uygulanır.

## Ödev 4 ve Ödev 6 – Bölge içi net, dışı bulanık
Köşe noktalarına tıklanır; her nokta arasına çizgi çizilir ve fareyi takip eden bir çizgi gösterilir. Sağ tık bölgeyi kapatır (dikdörtgen seçeneği de var). Sağdaki **RadioButton** listelerinden iç bölge için netleştirme, dış bölge için bulanıklaştırma algoritması seçilir. Bölge kapanınca veya seçim değişince sonuç **otomatik** hesaplanır. **"İç / dış değiştir"** düğmesi iki tarafın algoritmalarını yer değiştirir (içi bulanık, dışı net). Bölgenin kenarına kırmızı çizgi çizilir.

## Ödev 5 – Fareyi takip eden Sharpen aracı
Hafta 5'teki Blur aracı ile aynı ayarlar: **boyut, daire/kare, kenar %, yoğunluk.** Algoritma seçenekleri:
- **Kenar bulma (Laplace):** kenarlar bulunup orijinale eklenir. Yoğunluk eklenen kenar miktarını belirler.
- **Matris:** `[0 −1 0; −1 5 −1; 0 −1 0]` netleştirme çekirdeği.
- **Bulanık maske (Mean / Gauss / Median ile):** yoğunluk hem matris boyutunu hem de k katsayısını artırır.
