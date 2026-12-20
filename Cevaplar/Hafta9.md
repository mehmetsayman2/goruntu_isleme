# Hafta 9 – Aritmetik Operatörler: Açıklamalar ve Cevaplar

Programda: **Hafta 9** menüsü. Algoritmalar `Weeks/Week9Algorithms.cs`, pencereler `Weeks/Week9/` klasöründe.

## Kamera ve video
Kamera gerektiren ödevlerin (1, 4–7, 10, 12) penceresinin üstünde **Görüntü kaynağı** seçimi vardır:
- **Yapay sahne:** program içinde üretilen hareketli sahne. Kamera olmadan da algoritmalar görülebilir: karanlık sokak, ışığı değişen bant, yürüyen insan, sallanan ağaç, araba, sinek.
- **Kamera:** bilgisayarın web kamerası (Windows 10/11, `Windows.Media.Capture`). Görüntü 640 piksel genişliğe küçültülür. İşlem sürerken gelen kareler atlanır, bu yüzden görüntü biraz kesikli olabilir. Kamera açılmazsa: *Ayarlar → Gizlilik → Kamera → Masaüstü uygulamalarının kameraya erişmesine izin ver* açık olmalı.
- **Klasördeki resimler:** bir klasördeki resimler ad sırasıyla oynatılır. Telefonla çekilen video karelere ayrılarak (ör. VLC "Sahne filtresi" veya `ffmpeg -i video.mp4 kare_%04d.png`) ya da aralıklarla çekilen fotoğraflarla kullanılabilir.
- **Açık resim:** tek bir resim işlenir.

**Cep telefonu kamerasını bilgisayara aktarma (Ödev 2 araştırması):**
- **USB ile web kamerası:** DroidCam, Iriun Webcam, EpocCam gibi uygulamalar telefonu bilgisayarda sanal web kamerası yapar. Program bunu "Kamera" olarak görür.
- **Wi-Fi ile:** IP Webcam (Android) telefonu bir video sunucusu yapar. Aynı uygulamaların Wi-Fi modu da sanal kamera sürücüsü kurar.
- **Bluetooth / USB dosya aktarımı:** çekilen fotoğraflar bilgisayara kopyalanır ve "Klasördeki resimler" ile işlenir. Bluetooth canlı görüntü için yavaştır, fotoğraf aktarmak için uygundur.
- **Windows Phone Link** ile de fotoğraflar anında bilgisayara gelir.

## Aritmetik operatörler aracı
Toplama, çıkarma, çarpma, bölme, sabit ile işlemler ve harmanlama yapılabilir. Sınırı aşan değerler için notlardaki seçenekler vardır:
- **kırpma:** 0'ın altı 0, 255'in üstü 255,
- **başa sarma:** −30 → 225, 280 → 25,
- **mutlak değer,**
- **normalizasyon:** en küçük → 0, en büyük → 255, tüm kanallar aynı oranla.

## Ödev 1 – Gece görüş kamerası
- **a) Sabit ekleme:** `Q = P + C` (C sürgü ile 0–200). Karanlık resim aydınlanır. Ama siyah bölgeler griye döner ve kontrast artmaz, çünkü bütün değerler aynı miktarda kayar. Gürültü de aynen görünür olur.
- **b) Normalizasyon:** `Q = (P − min)·(255 − alt)/(max − min) + alt`. En küçük değer sürgüdeki alt sınıra (varsayılan 100), en büyüğü 255'e gelir. Karanlıkta değerler dar bir aralıkta (ör. 0–40) olduğu için germe ile kontrast da artar.
  - "Uç değerlerin %1'ini yok say" seçeneği notlardaki %5–%95 fikrinin uygulamasıdır. Tek bir parlak piksel (lamba) germeyi bozmasın diye kullanılır.
- **Sonuç:** gece görüşü için b) daha iyidir. Alt sınır 0'a yaklaştıkça kontrast artar ama karanlık bölgeler kararır. 100 gibi bir değer gölgeleri de görünür bırakır.

## Ödev 2 ve 9 – Gölgeli yazıyı okunaklı yapma (Araştırma 1: gama)
**Notlardaki yöntem:** `|yazılı − boş sayfa|` → negatif → eşik (170, sürgü).
- Gölgeli (koyu) bölgede yazı ile zemin arasındaki fark küçüktür. Bu yüzden eşikten sonra yazılar kaybolur.
- Aydınlık bölgede fark büyüktür, harflerin araları dolar.

**Gelişmiş yöntem (Ödev 9):**
1. **Bölme ile gölge düzeltme:** `yazılı / boş sayfa · 255`. Gölge, yazıyı ve zemini **aynı oranda** karartır. Bölünce gölge yok olur ve her yerde kontrast eşitlenir. Çıkarmada ise koyu bölgede fark küçük kalır.
2. **Uyarlamalı (yerel) eşik:** her piksel kendi çevresindeki (pencere) ortalamanın %85'inden koyuysa yazı sayılır. Tek bir eşik yerine her bölge kendi eşiğini kullanır.
3. **Boş sayfa resmi yoksa:** zemin yazılı resimden tahmin edilir. Önce en büyük (max) filtre ile koyu yazılar silinir, sonra ortalama filtre ile yumuşatılır.

Testte (sol tarafı karanlık, köşesine gölge düşmüş sayfa) notlardaki yöntemle sol yarıdaki yazılar kayboldu. Bölme ve uyarlamalı eşik ile tüm satırlar okunaklı çıktı.

**Araştırma 1 – Gama düzeltmesi:** `Q = 255·(P/255)^γ`.
- γ < 1 koyu tonları açar, γ > 1 açık tonları sıkıştırır.
- Negatif farkta yazılar açık griye yakın olduğu için γ > 1 (ör. 1.5–2) yazıları koyulaştırır. Böylece sabit eşikte daha fazla harf kalır.
- Gölgeli bölgedeki zayıf yazılar için gama, eşikten önce kontrastı ayarlamanın doğrusal olmayan bir yoludur.

## Ödev 3 – İki resmi toplama
- **a) Elle:** sürgülerle k1, k2. Koyu resme büyük katsayı verilir (ör. 1.8 ve 0.6). Beyazlamış piksel oranı ekranda yazar.
- **b) Otomatik:** `k = 130 / ortalama`. Her resmin ortalaması toplamda ≈130 eder, toplam ≈260 olur. İpucundaki gibi koyu resim (ortalama 65) 2 ile, açık resim (130) 1 ile çarpılır.
- **c) Ham toplam + normalizasyon:** `P1 + P2` (0–510) bulunur, sonra en küçük → 0, en büyük → 255 yapılır.

**d) Yorum:**
- Ham toplamda (kırpmalı) geniş beyaz bölgeler oluşur.
- **c)** beyazlamayı tamamen yok eder. Ama tek bir parlak piksel bile ölçeği belirlediği için resim genelde soluk ve düşük kontrastlı olur. Koyu resim yine geride kalır.
- **a)** en iyi sonucu verebilir, ama her resim çifti için elle ayar gerekir.
- **b)** iki resmi otomatik olarak "eşit ağırlıkta" birleştirir ve beyazlama azdır. **En uygun genel yöntem b)'dir.** Gerekirse a) ile ince ayar yapılır.

## Ödev 4 ve 7 – Değişen ışıkta ürünü zeminden ayırma
- **Basit yöntem:** `|kare − arka plan| > eşik`. Işık değişince boş bandın kendisi de "fark" verir ve bütün bant ürün sanılır.
- **Işığa dayanıklı yöntem:**
  1. **Genel ışık oranı:** `kazanç = ortanca(kare / arka plan)`. Piksellerin çoğu bant olduğu için ortanca ürünü dikkate almaz. Işık yarıya inerse kazanç ≈ 0.5 olur.
  2. **Bağıl fark:** `|kare − kazanç·arka plan| / (kazanç·arka plan) > oran` (varsayılan %15). Gölgeli ve aydınlık bölgede aynı oranda değişim aynı sonucu verir.
  3. **Yavaş değişen gölgeler için arka plan güncellemesi:** ürün olmayan piksellerde `B = (1 − α)·B + α·kare/kazanç`.
  4. Açma, kapama ve delik doldurma uygulanır. Çıktı siyah-beyazdır (YSA girişi için).

Yapay bant testi (ışık 1.0 ↔ 0.55 arası değişiyor, gölge kayıyor, 120 kare; doğruluk = gerçek ürün alanı ile bulunan alanın kesişim / birleşim oranı):

| Yöntem | Doğruluk |
|---|---|
| Basit fark | 0.39 |
| Işığa dayanıklı, güncellemesiz | 0.34 |
| Işığa dayanıklı + güncelleme (%15) | **0.84** |

**Ödev 4 (mum ışığı deneyi):** "Arka plan resmi aç" ile boş kağıt fotoğrafı, "Resim Aç" ile kaşıklı fotoğraf seçilir.

## Ödev 5 – Hedefin merkezi ve eksen açısı
Hareketli piksellerin x ve y koordinatlarının ortalaması hedefin merkezidir. Kameranın yatay görüş açısı (FOV, varsayılan 60°) biliniyorsa:
- `yatay açı = atan((x − W/2)/(W/2) · tan(FOV/2))`
- `dikey açı = atan((H/2 − y)/(H/2) · tan(FOVdikey/2))`
- `tan(FOVdikey/2) = tan(FOV/2)·H/W`

Ekranda merkezden hedefe çizgi ve "sağa / sola, yukarı / aşağı" dönüş açıları yazılır. Bu açılar bir step motor ya da servoya gönderilerek kamera (silah ekseni) hedefe çevrilebilir.

## Ödev 6 – Ağaç ile insanı ayırma
Her hareketli bölge kareler arasında takip edilir (en yakın merkez). Son 15 karedeki **net yer değiştirmeye** bakılır:
- **Ağaç:** rüzgarda yaprakları oynar ama yerinden ayrılmaz. Merkezi sadece birkaç piksel ileri geri gider.
- **İnsan:** sahnede ilerler. Net yer değiştirme 20 pikselden ve boyunun dörtte birinden büyüktür.

İnsanın üzerine sarı **+** konur ve izlediği yol çizilir. Ağaç yeşil, insan kırmızı çerçevelidir. Yapay sahnede ağaç her zaman "Ağaç", insan sahneye girdikten birkaç kare sonra "İnsan" olarak bulundu.

## Ödev 8 – Çapraz ve saydam yazı
Yazı siyah bir resme beyaz olarak, istenen açıyla döndürülerek çizilir ve 0–1 maske olur. Sonra harmanlama (blending) yapılır:
`sonuç = (1 − α·maske)·resim + α·maske·renk`

Yazı, boyut, saydamlık (α), açı, renk ve döşeme (tekrarlama) ayarlanabilir. "Köşegen açısı" seçiliyse açı resmin köşegenine göre hesaplanır.

## Ödev 10 – Foto kapan
1. Boş sahne arka plan olarak alınır ("Arka planı yakala" ile ya da ilk kare).
2. Her karede notlardaki gibi **siyah-beyaz fark** hesaplanır: `|kare − arka plan| > eşik → 255`.
3. Açma ve kapama ile gürültü temizlenir, bölgeler etiketlenir.
4. Her hareketli nesne **çerçeveye** alınır, ağırlık merkezine **+** konur.
5. Tüm hareketli piksellerin ortalaması büyük **+** ile gösterilir.
6. En büyük nesnenin bölgesi sağdaki panelde **otomatik yakınlaştırılır**.
7. "Hareket olunca kareyi kaydet" seçilirse hareket olan kareler saniyede en çok bir kez klasöre kaydedilir (foto kapan).

## Ödev 11 – Camdaki yansımayı kaldırma
- Işık kapalıyken (1. resim) oda karanlık, camdan dışarısı nettir.
- Işık açıkken (2. resim) cam `dışarısı + odanın yansıması` olur. Bu yüzden **yansıma = 2. resim − 1. resim** ile görülebilir.
- Pencere bölgesi, 1. resimde parlak kalan yerlerden bulunur. Kapama, delik doldurma ve küçük parçaları atma uygulanır. İstenirse fare ile dikdörtgen çizilir.
- Sonuç: pencere içinde 1. resim (istenirse parlatılmış), dışında 2. resim alınır, kenar yumuşatılarak birleştirilir. Hem oda aydınlık görünür, hem camdan dışarısı yansımasız görünür.

Deney için kamerayı sabitleyip aynı yerden iki fotoğraf çekmek gerekir.

## Ödev 12 – Sadece büyük hareketleri algılama
Üç süzgeç uygulanır:
1. **Alan:** en küçük alandan (varsayılan 400 piksel) küçük bölgeler atılır. Sinek ve küçük gölgeler bu adımda gider.
2. **Süreklilik:** nesne en az 3 ardışık karede görülmelidir. Anlık parlama ve gürültü elenir.
3. **Yer değiştirme:** yerinde sallanan bölgeler (yapraklar) Ödev 6'daki gibi "ağaç" sayılıp gösterilmez.

Kalan büyük ve ilerleyen nesnelerin (insan, araba) ağırlık merkezine **+** konur.

## Araştırma 2 – HIPR2 dokümanlarının Türkçe özetleri

### Fourier Dönüşümü (fourier.htm)
- Fourier dönüşümü resmi **sinüs ve kosinüs bileşenlerine** ayırır. Çıktı resmin **frekans uzayındaki** halidir. Her nokta belirli bir frekansın genliğini ve fazını gösterir.
- Ayrık 2 boyutlu dönüşüm: `F(k,l) = Σ Σ f(i,j)·e^(−i2π(ki/N + lj/N))`. Bu ayrılabilir bir işlemdir: önce satırlara, sonra sütunlara 1 boyutlu dönüşüm uygulanır.
- **Hızlı Fourier Dönüşümü (FFT)** hesap süresini N² yerine N·log N'e indirir, ama boyut 2'nin kuvveti olmalıdır.
- Genliğin değer aralığı çok geniştir. Bu yüzden spektrum **logaritma** ile gösterilir.
- Sıfır frekans (resmin ortalama parlaklığı) merkeze kaydırılır. Programda resim `(−1)^(x+y)` ile çarpılarak bu yapılır.
- Spektrumdaki parlak çizgiler resimdeki keskin kenarlara **dik** yönde oluşur.
- Kullanım alanları: filtreleme, sıkıştırma, desen tanıma.

### Logaritma Operatörü (pixlog.htm)
- Her pikselin değeri logaritması ile değiştirilir: `Q = c·log(1 + |P|)`, `c = 255 / log(1 + max)`.
- Düşük değerleri genişletir, yüksek değerleri sıkıştırır. Böylece çok geniş değer aralığına sahip resimler (Fourier spektrumu gibi) ekranda görülebilir.
- Karanlık bölgelerdeki ayrıntıyı ortaya çıkarır. Ancak parlak bölgelerdeki farklar azalır.
- Programda koyu bir resme uygulanır.

### Histogram Eşitleme (histeq.htm)
- Gri seviyeleri, çıktı histogramı olabildiğince düz (eşit dağılmış) olacak şekilde yeniden dağıtır.
- Dönüşüm, birikimli dağılım fonksiyonudur (CDF): `yeni = (CDF(v) − CDFmin) / (N − CDFmin) · 255`.
- Doğrusal germeden farkı: yoğun kullanılan aralıklar genişletilir, az kullanılanlar sıkıştırılır. Düşük kontrastlı resimlerde ayrıntıyı çok artırır, ama gürültüyü de büyütebilir.
- Renkli resimde her kanala ayrı uygulanırsa renkler bozulur. Programda sadece parlaklık (Y) kanalına uygulanır.

### Frekans Filtresi (freqfilt.htm)
- Resmin Fourier dönüşümü bir filtre fonksiyonu `H(u,v)` ile çarpılır, sonra ters dönüşüm alınır. Bu, uzaysal düzlemde büyük bir çekirdekle konvolüsyona eşittir.
- **Alçak geçiren** filtre yüksek frekansları (ayrıntı, kenar, gürültü) siler ve resmi bulanıklaştırır.
- **Yüksek geçiren** filtre düşük frekansları siler ve kenarları bırakır.
- **İdeal** filtrede keskin bir kesim vardır, bu yüzden sonuçta "halkalanma" (ringing) oluşur.
- **Butterworth** (ve Gauss) filtrelerinde geçiş yumuşaktır, halkalanma çok azdır.
- Kesim yarıçapı (D0) küçüldükçe alçak geçirende bulanıklık, yüksek geçirende kenar inceliği artar.
- Programda altı filtre türü ve sürgü ile ayarlanan kesim yarıçapı vardır. Filtrelenmiş spektrum da gösterilir.
