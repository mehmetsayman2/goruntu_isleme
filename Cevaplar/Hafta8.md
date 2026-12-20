# Hafta 8 – Morfoloji ve Bölge Etiketleme: Açıklamalar

Programda: **Hafta 8** menüsü. Algoritmalar `Weeks/Week8Algorithms.cs`, örnek resimler `Weeks/Week8Samples.cs` dosyasında.

## Ödev 1 – Ceviz ve fındık sayma
Adımlar:
1. **Zemini ayırma:** resmin kenarlarındaki piksellerin ortanca rengi zemin rengi kabul edilir. Her pikselin bu renge uzaklığı hesaplanır. Eşik **Otsu** yöntemiyle otomatik bulunur, istenirse sürgüyle değiştirilebilir. Zemin beyaz, nesneler siyah-beyaz maskede beyaz olur.
2. **Delik doldurma:** kenardan ulaşılamayan zemin pikselleri nesneye eklenir. Ceviz kabuğundaki açık renkli yerler böylece kapanır.
3. **Küçük noktasal gölgeleri silme:** önce 9'luk kare şablonla **açma** (daralt + genişlet) yapılır. Sonra "en küçük alan" değerinden küçük bölgeler silinir. Toz ve leke gibi noktalar bu adımda gider.
4. **Bölge etiketleme ve renklendirme:** 8 komşuluk ile her bağlı bölgeye bir numara ve renk verilir. Her renkteki piksel sayısı o nesnenin **alanı** olur.
5. **Sınıflama:** alanlar **k-ortalama (k=2)** ile iki kümeye ayrılır. Büyük küme **ceviz**, küçük küme **fındık** sayılır. Sadece tek tür varsa (kümeler birbirine çok yakınsa) sınır sürgüyle elle verilebilir.

Sonuçta her nesnenin çevresine daire çizilir ve "Ceviz (alan)" ya da "Fındık (alan)" yazılır. Üstte toplam sayılar görünür.

**5 fotoğraf:** "Ödev 1 – 5 örnek resim" menüsü algoritmayı 5 farklı örnek resimde ve açık olan resimde çalıştırır. Etkileşimli pencerede de "Örnek resim (1-5)" düğmesi vardır. Testte 5 örneğin hepsinde ceviz ve fındık sayısı doğru çıktı:
- 2 ceviz + 3 fındık,
- 3 + 4,
- 4 + 5,
- 1 + 6,
- 2 + 7.

Kendi çektiğiniz fotoğrafları **Resim Aç** ile denemelisiniz. Gerçek fotoğrafta iki nesne birbirine değiyorsa "Açma adımı" artırılarak ayrılabilir.

## Ödev 2 – Arka planı çıkarıp manzara yerleştirme
1. **Duvar rengi:** resmin üst, sol ve sağ kenarlarından renk örnekleri alınır. Alt kenar kişiye değebileceği için alınmaz. Duvara sol tıklayarak ek örnek eklenebilir. Gölgeli duvarlarda bu işe yarar.
2. **Ayırma:** her pikselin en yakın duvar örneğine uzaklığı toleranstan büyükse piksel kişiye aittir.
3. **Temizlik:** kapama ile kişinin içindeki küçük boşluklar kapanır, açma ile duvardaki noktalar silinir. En büyük bölge (kişi) tutulur ve delikleri doldurulur.
4. **Birleştirme:** maske kenarı yumuşatılır (kutu bulanıklığı) ve α değeri olarak kullanılır: `sonuç = α·kişi + (1−α)·manzara`. Manzara oranı korunarak resmi kaplayacak şekilde ölçeklenir.

"Manzara Aç..." ile kendi manzara resminizi seçebilirsiniz.

## Ödev 3a – Tuz-biber: 9'luk kare ve 5'lik artı şablon
- **Açma** (önce daralt = en küçük değer, sonra genişlet = en büyük değer) beyaz **tuz** noktalarını siler.
- **Kapama** (önce genişlet, sonra daralt) siyah **biber** noktalarını siler.
- İkisi art arda uygulanınca tuz-biber temizlenir.

Test sonucu (peppers resmi, %5 gürültü, gürültülü resim PSNR 17.1 dB):

| Şablon | PSNR |
|---|---|
| 9'luk kare | 21.1 dB |
| 5'lik artı | **22.5 dB** |

**Gürültüyü 5'lik artı daha iyi yok etti** (orijinale daha yakın). Kare şablon da noktaları siler, ama köşeli yapısı yüzünden ince ayrıntıları ve köşeleri daha çok bozar, resim "kare kare" olur. Artı şablon daha az piksele baktığı için şekilleri daha iyi korur. Bitişik gelen 2-3 piksellik gürültü kümelerinde ise kare şablon daha güçlüdür.

## Ödev 3b – Kenarlardaki açıklıkları kapatma
Canny ile bulunan kenarlar rastgele kesilir. Sonra kapama (genişlet + daralt) uygulanır. Başlıkta kenar parçalarının sayısı önce ve sonra yazılır.
Testte orijinal Canny kenarları 309 parçaydı. Kesildikten sonra 584 parça oldu.
- **9'luk kare** kapama sonrası parça sayısını **218**'e indirdi. Çapraz yönlerdeki açıklıkları da kapattığı için **daha iyi kapatır**.
- **5'lik artı** parça sayısını **306**'ya indirdi. Sadece yatay ve dikey komşuluğa uzandığı için çapraz kenarlardaki boşlukları daha az kapatır. Buna karşılık çizgileri daha az kalınlaştırır.

**Morfoloji aracı** (etkileşimli):
- **Şablon** menüsü: 9'luk kare veya 5'lik artı.
- **İşlem** menüsü: genişlet, daralt, açma, kapama.
- **Mod** menüsü: renk aralığı (ikili) veya gri tonlu.
- **Tekrar sayısı** seçilebilir.
- **R, G, B aralıkları** 6 kutuya yazılır (`min < R < max` …). Bu aralıktaki renkler "komşu / nesne" kabul edilir. "Örnek: 50<R<120, 0<G<200, 150<B<180" düğmesi ödevdeki aralıkları doldurur.
- Maske görüntüsünde kalan pikseller beyaz, eklenenler yeşil, silinenler kırmızı gösterilir.
- Renkli sonuçta eklenen pikseller komşu nesne renklerinin ortalamasını, silinenler komşu zemin renklerinin ortalamasını alır.
- "Araçlar" menüsünde tuz-biber ekleme ve işlemleri zincirleme (sonucu girdi yapma) vardır.

## Ödev 4 – Para sayma ve yazı / tura
**a) Tür ve toplam tutar.** Paralar Ödev 1'deki gibi zeminden ayrılır, delikleri doldurulur ve etiketlenir. İpucundaki gibi her bölgenin en büyük ve en küçük koordinatlarından **çap** bulunur: `çap = max(genişlik, yükseklik)`.

Fotoğrafın ölçeği (piksel/mm) bilinmediği için **çap oranları** kullanılır. Gerçek çaplar:
- 25 kr: 20.50 mm
- 50 kr: 23.85 mm
- 1 TL: 26.15 mm

Her para sırayla her tür kabul edilerek aday ölçekler bulunur. Bütün paraların gerçek çaplara toplam bağıl hatasını en küçük yapan ölçek seçilir. Sonra her para çapı en yakın türe atanır ve toplam tutar hesaplanır.

Tüm paralar aynı türdeyse oran bilgisi olmaz. Bu durumda pencerede "Tıklanan para = 1 TL" gibi seçip bir paraya tıklayarak ölçek verilir.

**b) Yazı / tura.** İpucundaki gibi kenar desenleri karşılaştırılır:
- Her paranın içinde Sobel kenar büyüklüğünden iki şey çıkarılır: **6 halkalık kenar yoğunluğu** (merkezden dışa) ve **8 kutuluk kenar histogramı**.
- Halkalar paranın yarıçapına göre ölçeklendiği için farklı büyüklükteki paralar da karşılaştırılabilir. Desen döndürmeden etkilenmez.
- Bu özellik vektörleri **k-ortalama (k=2)** ile iki kümeye ayrılır. Aynı yüzler benzer histogram verdiği için aynı kümeye düşer.
- **Tura** yüzünde (Atatürk portresi) kenarlar ortada yoğundur. İç halkalardaki kenar yoğunluğu yüksek olan küme "Tura" sayılır.
- Kümeler birbirine çok yakınsa paraların hepsi aynı yüzü gösteriyordur.
- Gerçek paralarda etiketler ters çıkarsa "Yazı / Tura etiketlerini değiştir" düğmesi kullanılır.

Test: 12 örnek resimde (5–9 para) para türü ve toplam tutar her resimde doğru çıktı. Yazı / tura ayrımı da 12 resmin hepsinde doğruydu. Bunlar yapay resimlerdir. Gerçek fotoğraflarda parlama ve gölge yüzünden eşik ve "açma adımı" ayarı gerekebilir.
