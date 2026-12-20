# Hafta 2 – Yazılı Cevaplar ve Yorumlar

Programda: **Hafta 2** menüsü. Etkileşimli ödevler kendi pencerelerinde açılır; her pencerenin üstünde **Resim Aç** ve **Sonucu Kaydet** vardır.

## Ödev 1 – Parlaklık
Her kanala sürgü değeri `b` eklenir: `yeni = eski + b`, sonuç 0–255 arasına sıkıştırılır. Sürgünün `ValueChanged` olayında resim yeniden hesaplandığı için değişim anlık görünür. Parlaklık histogramı sağa/sola kaydırır, şeklini değiştirmez; 0 veya 255'e dayanan pikseller bilgi kaybeder.

## Ödev 2 – Eşikleme
Gri resimde değer iki sürgü arasındaysa piksel aynen, değilse siyah gösterilir. Renkli resimde aynı işlem R, G ve B kanallarına kendi sürgüleriyle ayrı ayrı uygulanır. Histogram, nesnenin ve arka planın hangi değer aralıklarında toplandığını gösterdiği için sınırları seçmeyi kolaylaştırır.

## Ödev 3 – Histogram ile sıkıştırma
- a) `yeni = eski · üst / 255`. Sürgü 180'deyse 255 → 180 olur, diğer değerler 0–180 arasına ölçeklenir; beyaz bölgeler koyulaşır.
- b) `yeni = alt + eski · (üst − alt) / 255`. Bütün renkler [alt, üst] aralığına girer, kontrast düşer.
- c) Yeni resim üzerinde `MouseMove` ile fare altındaki değer anlık, `MouseDown` ile tıklanan noktanın X, Y, R, G, B değerleri kutulara yazılır. Fare koordinatı, resmin ekranda ölçeklenmesine göre piksel koordinatına çevrilir.

## Ödev 4 – Gri resimde kontrast
Histograma sol tıklama X1'i, sağ tıklama X2'yi verir. Grafik genişliği 256 değil (ör. 400 piksel) olduğu için tıklanan x, `değer = x · 256 / genişlik` ile ölçeklenir. **Kontrast Uygula**:
`yeni = (eski − X1) · 255 / (X2 − X1)`; X1'in altı 0, X2'nin üstü 255 olur. Histogram tüm aralığa yayılır.

## Ödev 5 – Renkli resimde kontrast
**a)** Her kanalın kendi histogramından 6 sınır (R1, R2, G1, G2, B1, B2) seçilir ve her kanal kendi aralığında gerilir.

**Yorum:** Kanallar farklı oranlarda gerildiği için renk dengesi değişir. Örneğin mavi kanalın aralığı dar ise mavi çok fazla gerilir ve resimde renk kayması oluşur. Bu yöntem renk kayması olan (ör. sararmış) resimleri düzeltmek için iyidir, ama doğru renkleri korumak için daha iyi bir yol şudur: üç kanal için **aynı** X1 ve X2 kullanmak (en küçük alt sınır ile en büyük üst sınır), ya da resmi parlaklık ve renk bileşenlerine ayırıp (YCbCr veya HSL) kontrastı **sadece parlaklığa** uygulamak. Böylece renk tonu değişmeden kontrast artar.

**b)** Ders notlarındaki hazır formül:
`F = 259 · (C + 255) / (255 · (259 − C))`, `yeni = F · (eski − 128) + 128`, C: −255 … 255.

**Karşılaştırma:** Formül her kanala aynı işlemi uyguladığı için renk dengesini bozmaz, ama orta değer olarak sabit 128'i kullanır. Resmin histogramı bir uca toplanmışsa (çok karanlık veya çok açık) uçlar hemen 0 ya da 255'e dayanır, bilgi kaybolur. Histogram germe ise resmin gerçek aralığını kullandığı için koyu ve açık resimlerde daha iyi sonuç verir. Formül tek bir sürgüyle hızlı ayar yapmak için, histogram germe ise daha kontrollü sonuç almak için uygundur.

## Ödev 6 – Fare ile seçilen bölge
- Sol tıklamalar poligonun köşeleridir, sağ tık bölgeyi kapatır. Çerçeve kesikli çizgiyle gösterilir.
- Kapanınca her pikselin bölgenin içinde olup olmadığı bir maskede tutulur. Parlaklık, kontrast (histogram germe ve hazır formül) ve R, G, B sürgüleri sadece maskenin içindeki piksellere uygulanır.

### b) Bir nokta kapalı bir çokgenin içinde mi? (Işın atma yöntemi)
Noktadan sağa doğru sonsuza giden yatay bir ışın düşünülür. Işının çokgenin kenarlarını kaç kez kestiği sayılır:
- **Tek** sayıda kesişme → nokta **içeride**,
- **Çift** sayıda (0 dahil) → nokta **dışarıda**.

**Mantığı:** Kapalı bir şeklin sınırını her geçişte içeriden dışarıya ya da dışarıdan içeriye geçilir. Işın en sonunda şeklin tamamen dışında biter. Dışarıda bitmek için tek sayıda geçiş yapılmışsa ışın içeriden başlamış demektir.

**Hesap:** (x1, y1) – (x2, y2) kenarı için:
1. Kenar noktanın yatay çizgisini kesiyor mu? Bir uç noktanın üstünde, diğeri altında olmalı: `(y1 > py) ≠ (y2 > py)`.
2. Kesişme noktasının x değeri doğru denkleminden bulunur: `x = x1 + (py − y1) · (x2 − x1) / (y2 − y1)`.
3. `px < x` ise kesişme noktanın sağındadır, sayaç bir artırılır.

Kodda (`Week2Algorithms.PointInPolygon`) her kenar için bu yapılır, kesişmede `içeride = !içeride` yazılır. Bölge kapandıktan sonra resme tıklayınca programın noktayı İÇİNDE (yeşil) ya da DIŞINDA (kırmızı) diye göstermesi bu fonksiyonla yapılır.

Diğer bir yöntem **sarılma sayısı (winding number)**: çokgenin köşeleri noktanın etrafında dolaşırken oluşan açıların toplamı 360° ise nokta içeride, 0° ise dışarıdadır. Işın atma yöntemi daha basit olduğu için kullanılmıştır.

## Ödev 7 – Kanal histogramları
Programda R, G, B ve gri histogramları, ayrıca üst üste çizilmiş R-G-B grafiği gösterilir. Her başlıkta o kanalın en küçük, en büyük, ortalama ve standart sapma değeri yazar.

**Yorum ve kullanım alanları:**
- Kanalların ortalamaları birbirinden çok farklıysa resimde renk kayması vardır (ör. ortalaması yüksek kırmızı → sıcak/sarı ton). Bu bilgi **beyaz dengesi** düzeltmesinde kullanılır.
- Histogram dar bir aralıkta ise (düşük standart sapma) kontrast düşüktür; **kontrast germe** ve **histogram eşitleme** için sınırlar buradan seçilir.
- Histogram bir uca yığılmışsa resim **az ya da fazla pozlanmıştır**; 0 veya 255'te yığılma bilgi kaybını gösterir.
- Belirli renk aralıklarında toplanan tepeler, nesneyi arka plandan ayırmak (**eşikleme / bölütleme**) için kullanılır, ör. yeşil alanların, gökyüzünün veya ten renginin bulunması.
- Histogramlar resimleri karşılaştırmak ve **benzer resim arama** için de kullanılır.

## Ödev 8 – Siyah beyaz resmi renklendirme
Kendi algoritmam:
1. Resim gri tona çevrilir. Her pikselin parlaklığı (Y) korunacaktır.
2. Kullanıcı 10 noktaya tıklayıp renk verir. Her rengin renk bileşenleri (Cb, Cr) YCbCr dönüşümüyle bulunur.
3. Her piksel için her noktaya bir ağırlık hesaplanır:
   `w = 1 / ( (d / köşegen)² + k · (Δgri / 255)² + ε ) ^ (p / 2)`
   - `d`: pikselin noktaya uzaklığı (yakın nokta daha etkili),
   - `Δgri`: pikselin gri değeri ile noktanın gri değeri farkı (aynı parlaklıktaki bölgeler aynı nesneye ait olma eğilimindedir),
   - `k`: "Gri benzerlik" sürgüsü, `p`: "Uzaklık üssü" sürgüsü.
4. Pikselin Cb ve Cr değeri, noktaların ağırlıklı ortalamasıdır. Pikselin kendi Y değeri ile birleştirilip tekrar RGB'ye çevrilir.

Parlaklık korunduğu için resimdeki ayrıntılar kaybolmaz, sadece renk eklenir. Gri benzerlik ağırlığı artırıldıkça renkler nesne sınırlarına daha iyi oturur.

## Ödev 9 – Gece görüş algoritması
1. **Kontrast germe:** Karanlık resimde değerler dar bir aralıktadır (ör. 0–60). Alt ve üst sınır bu aralığa çekilip 0–255'e gerilir; renkler birbirinden uzaklaşır.
2. **Histogramın ortasından kaydırma:** Germeden sonra iki parçalı bir doğru uygulanır. Orta noktanın girişi (midIn) çıkışa (midOut) taşınır. midOut > midIn olduğunda koyu tonlar açılır, açık tonlar birbirine yaklaşır.
3. **Bölgesel ışık artırma:** Sonuç resmine tıklanan noktanın çevresinde, merkezde en fazla ve kenara doğru azalan (cos²) bir kazanç ile parlaklık artırılır.
4. **Otomatik:** Histogramın iki ucundan %0,5 atılarak sınırlar bulunur, germeden sonra medyan değeri 128'e taşınır.
5. İsteğe bağlı olarak klasik yeşil gece görüş tonu verilebilir.

## Ödev 10 – Kişiye özel renk paleti
- Ortadaki alanda yatayda **ton** (0–360°), dikeyde **doygunluk** (üstte 1, altta 0) değişir. Her piksel HSL → RGB formülüyle tek tek hesaplanır.
- Sağdaki şerit, seçilen tonun **açıklık** değerini yukarıda beyazdan aşağıda siyaha kadar gösterir.
- Ton × doygunluk × açıklık birlikte RGB küpünün tamamını kapsar, yani 16 milyon rengin hepsine ulaşılabilir.
- **16 milyon rengin hepsi** düğmesi 4096 × 4096 bir resim oluşturur: her mavi değeri (0–255) için 256 × 256'lık bir karede R yatay, G dikey değişir; 256 kare 16 × 16 dizilir. 4096² = 16.777.216 = 256³, her renk tam bir kez bulunur.
- Seçilen rengin R, G, B (ve ton, doygunluk, açıklık) değerleri altta görünür. **Bu rengi kaydet** rengi soldaki kutulara ekler; kutuya tıklayınca renk tekrar seçilir.
