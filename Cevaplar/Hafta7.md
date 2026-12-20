# Hafta 7 – Kenar Bulma: Yazılı Cevaplar

Programda: **Hafta 7** menüsü. Algoritmalar `Weeks/Week7Algorithms.cs` dosyasında, hazır kütüphane kullanılmadan piksel döngüleriyle yazıldı.

## Ödev 1 – Beş algoritmanın karşılaştırılması
Programlanan algoritmalar:
- **Sobel:** `Gx = [-1 0 1; -2 0 2; -1 0 1]`, `Gy = [-1 -2 -1; 0 0 0; 1 2 1]`, büyüklük `√(Gx² + Gy²)`. Ortadaki satır ve sütuna 2 ağırlık verdiği için gürültüye Prewitt'ten biraz daha dayanıklıdır.
- **Prewitt:** Sobel ile aynı mantıktadır, ama bütün ağırlıklar 1'dir. Sonuç biraz daha gürültülü ve sert olur.
- **Canny** (notlarda yok, araştırılıp yazıldı). Beş adımı vardır:
  1. Gauss 5x5 ile gürültü azaltılır.
  2. Sobel ile büyüklük ve yön hesaplanır.
  3. **Maksimum olmayanlar bastırılır.** Piksel, gradyan yönündeki iki komşusundan büyük değilse silinir. Böylece kenar 1 piksel incelir.
  4. **Çift eşik uygulanır.** Yüksek eşiğin üstü güçlü kenar, alçak eşik ile yüksek eşik arası zayıf kenardır.
  5. **Histerezis:** zayıf kenar ancak güçlü bir kenara bağlıysa kalır.
- **Bulanıklaştırma ile kenar:** `|orijinal − mean 3x3|`. Bulanıklaştırma kenarları yok eder, aradaki fark kenarları verir.
- **Aşındırma ile kenar:** `orijinal − aşındırılmış` (3x3 içindeki en küçük değer). Parlak nesnelerin iç sınırı kalır.

Farklı resim türleri için yorumlar:

| Resim türü | En iyi algoritma | Neden |
|---|---|---|
| Manzara (dağ, ağaç, gökyüzü) | **Sobel** | Ufuk çizgisi ve dağ siluetleri gibi büyük kenarları kalın ve sürekli gösterir. Yaprak dokusunu yumuşak tonlarda bırakır. |
| İnsan yüzü / portre | **Aşındırma** | Göz, kaş ve dudak gibi koyu bölgelerin sınırlarını ince ve temiz çizer. Cilt üzerindeki küçük gürültüyü büyütmez. |
| Bina, çelik konstrüksiyon, doküman | **Canny** | Tek piksel kalınlığında, kesintisiz ve düz çizgiler verir. Çizgi sayma ve açı bulma işlerine en uygunudur. |
| Gürültülü / düşük ışıklı fotoğraf | **Canny** (veya önce Gauss, sonra Sobel) | Gauss adımı ve histerezis tek tek gürültü noktalarını atar. Prewitt ve bulanıklaştırma yöntemi gürültüyü de kenar sanar. |
| Yazı, çizim, logo (keskin, yüksek kontrast) | **Bulanıklaştırma ile kenar** veya **Prewitt** | Kenarlar zaten keskin olduğu için basit fark yeterlidir. Hızlıdır ve harflerin iki tarafını da gösterir. |

Programda bu beş sonuç yan yana çıkar. **Dosya → Resim Aç** ile kendi beş resminizi açıp karşılaştırabilirsiniz.

## Ödev 2 – Çizgi açılarını renklendirme
- **Sobel ile:** her pikselde açı `atan2(−Gy, Gx)` (0°–360°). Ekranda y aşağı doğru arttığı için Gy'nin işareti çevrilir, böylece açı matematikteki gibi saat yönünün tersine artar.
- **Compass ile:** 8 şablondan en büyük cevabı verenin yönü alınır. Bu yüzden renkler 45°'lik adımlarla değişir.
- **Renk:** ton (hue) = açı. 0° kırmızı, 120° yeşil, 240° mavidir. Zayıf kenarlar (en büyüğün %15'inden küçük olanlar) siyah kalır.
- **Lejant:** resmin sağına 36 kutuluk bir grafik eklenir. Her kutu 10°'lik bir aralığı gösterir (0°–10°, …, 350°–360°).

## Ödev 3 – Notlardaki tüm algoritmalar ve yorumları
- **Sobel:** genel amaçlı fotoğraflarda iyidir, çünkü gürültüye karşı dengelidir.
- **Prewitt:** keskin ve az gürültülü (çizim, ekran görüntüsü) resimlerde iyidir. Ağırlıklar eşit olduğu için gürültüyü de büyütür.
- **Roberts Cross:** küçük ve net resimlerde ince kenar verir. 2x2 olduğu için gürültüye çok duyarlıdır.
- **Laplace:** her yöndeki kenarı tek matrisle bulur. Netleştirme için uygundur, ama gürültüyü çok büyütür.
- **LoG (Gauss + Laplace):** gürültülü resimlerde Laplace'tan çok daha temizdir. Önce Gauss gürültüyü siler.
- **Canny:** bina, yol, doküman gibi düz çizgili resimlerde en temiz ve ince sonucu verir.
- **Kirsch / Robinson / Prewitt pusula:** yönü önemli olan resimlerde (çelik konstrüksiyon, kumaş deseni) iyidir. Kirsch'ün ağırlıkları büyük olduğu için zayıf kenarları da yakalar.
- **Bulanıklaştırma ile kenar:** yazı ve logo gibi keskin resimlerde hızlı ve yeterlidir.
- **Aşındırma ile kenar:** koyu zemin üzerindeki parlak nesnelerde (yüz, para, hücre) nesnenin sınırını temiz verir.

> Not: Elimde 6 ve 7 numaralı dokümanların kendisi yoktu. Bu yüzden ders notlarında bilinen bütün kenar bulma algoritmalarını ekledim. Hocanın verdiği farklı bir kod varsa, ona göre ekleme yapabilirim.

## Ödev 4 – Compass ile 3 farklı matris
Temel matrisin dış halkası 45° adımlarla döndürülerek 8 şablon oluşturulur. Bunlar `List<int[,]>` içinde tutulur.
1. **Kirsch:** `[5 5 5; −3 0 −3; −3 −3 −3]`. Ağırlıkları büyüktür, en çok kenarı bulur ve çizgileri en kalın çizer.
2. **Robinson (Sobel pusula):** `[1 2 1; 0 0 0; −1 −2 −1]`. Gürültüye karşı en dengeli olanıdır ve renkleri en temiz verir.
3. **Prewitt pusula:** `[1 1 1; 0 0 0; −1 −1 −1]`. En basitidir. Sonucu Robinson'a benzer, ama biraz daha gürültülüdür.

Her biri için büyüklük resmi ve yöne göre renklendirilmiş resim (lejantlı) gösterilir. Ayrıca 8 şablonun çizimi de vardır.

## Ödev 5 – Çizginin açısını bulma
Pencerede 400x400 siyah bir zemin vardır. Üç yolla çizgi çizilebilir:
- fare ile sürükleyerek düz çizgi,
- serbest (dağınık) çizim,
- açı yazarak düz veya dağınık çizgi.

İki yöntemin sonucu Textbox'larda görünür:
- **Sobel (2 matris):** her pikselin `(Gx, Gy)` gradyanları toplanır (yapı tensörü). Gradyan yönü `½·atan2(2ΣGxGy, Σ(Gx² − Gy²))` ile bulunur. Çizgi gradyana diktir, yani `açı = θ + 90°`. Açılar iki katına çıkarılarak toplanır, böylece çizginin iki kenarındaki zıt yönlü gradyanlar birbirini götürmez.
- **Compass (8 matris):** her pikselde en büyük cevabı veren şablonun yönü alınır. Bu yön 45°'nin katıdır, iki komşu şablonun cevabıyla parabol uydurularak ara açı bulunur. Sonra büyüklükle ağırlıklı ortalama alınır.

Test sonuçları (kalınlık 3, düz çizgi):

| Gerçek açı | 10° | 30° | 60° | 77° | 120° | 165° |
|---|---|---|---|---|---|---|
| Sobel | 10.0 | 29.9 | 60.1 | 77.1 | 119.9 | 165.1 |
| Compass (Robinson) | 11.8 | 32.8 | 57.2 | 74.6 | 122.8 | 162.1 |

- **Sobel daha hassastır.** Hata 1°'nin altındadır. Compass 45°'lik adımlarla çalıştığı için ara açılarda 2–3° hata yapar. Tam 0°, 45°, 90° ve 135°'de iki yöntem de doğru sonucu verir.
- **Dağınık çizgi:** noktalar tek tek ele alınırsa her nokta yuvarlak bir kenar oluşturur. O zaman bütün yönler eşit çıkar ve açı bulunamaz. Bu yüzden önce **ortalama filtre** uygulanır ("Ön bulanıklaştırma"). Noktalar birleşip bir şerit olur ve iki yöntem de ortalama açıyı yaklaşık 1–4° hatayla bulur. Ön bulanıklaştırmayı 1 yaparsanız dağınık çizgide sonucun bozulduğu görülür.

## Ödev 6 – Notlardaki programın çalışma mantığı
**Ne yapıyor?** Her piksel için 3x3 komşuların gri değeri `(R+G+B)/3` alınır. 8 yön şablonu sırayla uygulanır. Bu bir **Compass (pusula) kenar bulma** işlemidir:
- Her şablonun cevabının mutlak değeri alınır ve en büyüğü (`GM`) tutulur.
- `GM > 50` ise piksel **sarı**, değilse **siyah** olur.
- Notlarda "9*9 boyutunda" denmiş. Aslında matrisler **3x3**'tür, sadece 9 elemanlı satırlar halinde yazılmıştır: `8 şablon × 9 eleman`.

**Kullanılan matris:** programda etkin olan satır "Robinson Matrisi" adını taşıyor. İlk şablon `[−1 0 1; −1 0 1; −1 0 1]` olduğu için bu aslında **Prewitt pusula** şablonlarıdır. Her satır bir öncekinin 45° döndürülmüş halidir. Yorum satırlarında Kirsch, Compass, Sobel ve Robinson alternatifleri de vardır.
- Kirsch satırlarından birinde yazım hatası var: `{5, −3, −3, 5, 0, 3, …}` içindeki `3` değeri `−3` olmalı.

**Yeni değişken adları** (`Week7Algorithms.TemplateEdgeYellow`):

| Eski | Yeni |
|---|---|
| `GirisResmi` | `inputImage` |
| `CikisResmi` | `outputImage` |
| `P1…P9` | `neighbours[3,3]` |
| `G` | `response` |
| `GM` | `maxResponse` |
| `Matris[i, j]` | `templates[i][satır, sütun]` |
| `50` | `threshold` |

**List yapısı:** `List<int[,]>` boyutu değişebilen bir dizidir. Her elemanı bir `int[,]` yani 3x3 matristir.
- `Add` ile eleman eklenir, `templates[i]` ile i. matrise ulaşılır, `Count` eleman sayısını verir, `foreach` ile hepsi gezilir.
- Sabit `int[8,9]` dizisine göre avantajı şudur: matrisler kendi 3x3 şekliyle durur. Şablon sayısı değiştirilebilir (4, 8, 16 yön). Kod `P1*M[i,0] + …` gibi uzun ifadeler yerine iki döngüyle yazılır.
- `FromFlatRows` notlardaki 8x9 diziyi listeye çevirir. `CompassTemplates` bir temel matristen döndürerek 8 elemanlı listeyi oluşturur.
- Aynı yapı Ödev 2, 4 ve 5'te de kullanıldı.

**Program çıktısı:** notlardaki matris eşik 50 ile çalıştırılır. Kirsch, Robinson ve Compass matrisleri hem aynı eşikle hem ağırlıklarına göre ölçeklenmiş eşikle gösterilir. Örneğin Kirsch'ün pozitif ağırlık toplamı 15'tir, Prewitt'inki 3'tür. Bu yüzden Kirsch aynı eşikte çok daha fazla piksel bulur. Eşik değeri program açılırken sorulur.

## Araştırma – İçerik tabanlı ölçekleme (Seam Carving)
1. **Enerji:** her pikselde Sobel büyüklüğü hesaplanır. Kenarlı ve önemli yerlerin enerjisi yüksek, düz yerlerin enerjisi düşüktür.
2. **Dinamik programlama:** `M(x,y) = E(x,y) + min(M(x−1,y−1), M(x,y−1), M(x+1,y−1))`. Böylece yukarıdan aşağıya her satırda bir piksel geçen ve toplam enerjisi en küçük olan yol bulunur. Bu yola dikiş (seam) denir.
3. **Geri izleme:** en alttaki en küçük değerden yukarı doğru dikiş çıkarılır ve silinir. Resim 1 piksel daralır.
4. İstenen genişliğe gelene kadar tekrarlanır.

Programda yüzde sorulur. Sonuçta enerji resmi, silinen dikişler (kırmızı), içerik tabanlı küçültme ve normal küçültme yan yana gösterilir. Normal küçültmede nesneler basıklaşır. Seam carving'de ise düz arka plan (ör. beyaz boşluklar) silinir, nesneler bozulmaz.
