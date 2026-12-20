# Hafta 11 – Hough Dönüşümü: Açıklamalar ve Sonuçlar

Programda: **Hafta 11** menüsü. Algoritmalar `Weeks/Week11Algorithms.cs` dosyasında, örnek resimler `Weeks/Week11Samples.cs` dosyasında, pencereler `Weeks/Week11/` klasöründe.

W11 notlarında numaralı bir ödev yoktur. Notlarda anlatılan doğru ve daire tespiti ile slayt 9–11'deki program uygulandı.

## 1. Notlardaki program: y = mx + c parametre uzayı
- Notlardaki programda resim taranır, `R < 128` olan (siyah) her nokta için `c = −m·x + y` doğrusu (m, c) uzayına çizilir.
- Programda çizgiler üst üste toplanır (akümülatör), parlaklık oy sayısını gösterir.
- **Aynı doğrudaki 4 nokta** (her nokta 3×3 piksel, toplam 36 piksel): çizgiler tek noktada kesişir. Bulunan nokta m = 0.50, c = 40.6'dır ve 23 oy alır.
- **Dağınık 4 nokta:** 4 noktanın ortak doğrusu yoktur. En çok oy (12) sadece iki noktadan geçen yatay doğrudadır. Slayt 3'teki gibi çok sayıda olası doğru vardır.
- **Tek çizgi (y = 0.6x + 30):** 180 noktadan 177'si aynı hücreye oy verir. Bulunan değerler m = 0.596, c = 30.6'dır.
- **Sorun:** dik doğruda m sonsuz olur ve bu uzayda gösterilemez. Bu yüzden polar gösterim kullanılır.

## 2. Polar Hough ile doğru tespiti
- Doğru `x cos θ + y sin θ = ρ` ile gösterilir. ρ doğrunun orijine dik uzaklığı, θ normalinin x ekseni ile açısıdır.
- Akümülatör A[ρ, θ]: θ = 0…180°, ρ = −D…D (D = köşegen). Her kenar noktası her θ için bir oy verir. Böylece her nokta uzayda bir sinüs eğrisi çizer.
- Aynı doğrudaki noktaların eğrileri bir noktada kesişir (tepe).
- Eşik üstündeki tepeler seçilir. Seçilen tepenin çevresi bastırılır, böylece aynı doğru iki kez bulunmaz.
- Hough sonsuz doğru verir. Resimdeki parça, doğru boyunca kenar noktaları izlenerek bulunur (boşluk ≤ 25 piksel).

**Sonuç (6 doğrulu örnek: üçgen, iki şerit, kesik yatay çizgi):**

| Durum | Bulunan |
|---|---|
| Kesiksiz, gürültüsüz | 6 / 6 |
| Kesik, %1 gürültü, siyah piksel | 6 / 6 |
| Kesik, %3 gürültü, siyah piksel | 6 / 6 |
| Kesik, %1 gürültü, Canny | 6 / 6 |

- Notlarda söylendiği gibi Hough boşluk ve gürültüye toleranslıdır.
- Kesik bir çizginin noktaları da aynı hücreye oy verir. Gürültü noktaları ise oyunu her yere dağıtır.
- %3 gürültüde doğrular yine doğru bulunur. Ancak gürültü noktaları boşlukları doldurduğu için kırmızı parçalar biraz uzar.
- Pencerede akümülatöre tıklanınca o hücrenin doğrusu camgöbeği ile çizilir. Fare üzerinde gezerken ρ, θ ve oy görünür.

## 3. Daire tespiti
Notlardaki adımlar sırayla uygulandı:
1. Gri, Gauss, Canny.
2. A[a, b, r] = 0.
3. Her kenar pikseli ve her r için olası merkezler `a = x − r cos φ`, `b = y − r sin φ` oylanır.
4. Eşik üstündeki tepeler daire olarak çizilir.

- Büyük dairenin çevresi daha çok piksel içerir. Bu yüzden oy, çevre uzunluğuna (2πr) bölünür ve "çevre doluluğu" elde edilir. Eşik bu oran üzerinden uygulanır (varsayılan %45).
- **Gradyan ile hızlandırma:** merkez, kenarın gradyan doğrultusundadır. φ yalnızca bu yön çevresinde (±10°) taranır.
  - Örnek resimde oylama 1176 ms'den yaklaşık 220 ms'ye indi.
  - Klasik yöntem (tüm φ) de 7 / 7 daire buldu.

**Sonuç:**
- **Örnek daireler** (7 daire: kesik yay, örtüşen iki daire, halkalar ve gürültü): 3 farklı resimde 7 / 7 daire bulundu (merkez ve yarıçap ±3 piksel).
  - Halka şeklindeki dairelerde Canny iç ve dış iki kenar bulur. Bu yüzden yarıçap ±2 piksel kayabilir.
- **Hafta 8 madeni paraları:** 3 resimde paraların hepsi bulundu (7/7, 7/7, 6/6). Bulunan yarıçaplar para türüne göre 41, 47 ve 52 pikseldir.

## 4. Parametre sayısı ve hesaplama
- **Doğru:** 2 parametre (ρ, θ). 600×400 resimde 1443 × 180 ≈ 260 bin hücre vardır.
- **Daire:** 3 parametre (a, b, r). 480×360 resimde r = 20…70 için 480 × 360 × 51 ≈ 8,8 milyon hücre vardır.
- **Elips:** 5 parametre (merkez, iki eksen, açı) gerekir. Akümülatör çok büyür.
- Notlarda söylendiği gibi parametre sayısı arttıkça akümülatör üstel olarak büyür. Bu yüzden temel Hough tekniği basit eğriler için pratiktir.
