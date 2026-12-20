# Hafta 10 – Mantıksal Operatörler: Açıklamalar ve Cevaplar

Programda: **Hafta 10** menüsü. Algoritmalar `Weeks/Week10Algorithms.cs`, pencereler `Weeks/Week10/` klasöründe.

Her gri değer 8 bitlik ikili sayıdır. İşlemler karşılıklı bitlere uygulanır. Notlardaki gibi sayıyı `Convert.ToString(v, 2)` ile metne çevirip bit bit işlemek (`ApplyByString`) ile C#'ın `&`, `|`, `^` operatörleri aynı sonucu verir. Test: tüm değer çiftlerinde fark yok. Programda hızlı olduğu için operatörler kullanılır.

Notlardaki örnekler: `127 OR 128 = 255`, ama `127 OR 126 = 127`. Gri resimlerde sonuç bu yüzden tahmin edilemez olur. Mantıksal işlemler siyah-beyaz resimlerde daha güvenilirdir. Bu işlemlerde 0–255 dışına taşma olmaz.

## Uygulama 1 – Kesişim ve hareket eden cisim
Örnekte iki karede yerinde duran kalın bir çubuk ve yeri değişen ince bir cıvata vardır. Resimler 150 eşiği ile siyah-beyaz yapılır: cisimler siyah, zemin beyaz.
- **OR (zemin beyaz):** bir resimde siyah olan yer diğerinde beyazsa sonuç beyaz olur. Hareket eden cisim kaybolur, sadece duran cisim kalır.
- **Tersleri AND:** cisimler beyaz yapılıp AND uygulanır ve **kesişim** bulunur: iki karede de aynı yerde olan cisim.
- **NOR (zemin beyaz):** tersleri AND ile aynı sonucu verir (De Morgan: `NOT(A OR B) = NOT A AND NOT B`).
- **Tersleri NOR:** iki karedeki bütün cisimler görünür (hareket edenin iki konumu ve duran cisim). Notlarda "zemin siyaha çevrilip NOR" diye anlatılan budur.
- **XOR:** sadece iki kare arasında **farklı** olan pikseller kalır, yani hareket eden cismin iki konumu. Duran cisim kaybolur.

## Uygulama 2 – Maskeleme ve OR ile birleştirme
**Maskeleme:**
1. Pencerede hedef (ör. bir araba) fare ile siyaha boyanır. Notlarda bu Paint ile yapılıyor.
2. Boyalı kopya ile orijinalin farkı **maske** olur: hedef 255, dışı 0. Kapama ve delik doldurma ile maske temizlenir.
3. `resim AND maske` → sadece hedef görünür. 255 ile AND değeri korur, 0 ile AND siyah yapar.
4. "Hedefi vurgula" seçeneğinde dış bölge **2 bit sağa kaydırılır** (÷4). Böylece hedef aydınlık kalır, çevresi kararır.

**Slayt 26'daki ödev:** aynı uygulama iki şekilde yapıldı:
- **Dışı bulanık:** hedefin dışı Gauss filtresi ile bulanıklaştırılır, hedef net kalır.
- **Hedef büyütülmüş:** hedefin çevreleyen dikdörtgeni kesilir, büyütülür (bilinear) ve hedefin merkezine sarı çerçeveyle yerleştirilir. Çevresi bir bit sağa kaydırılarak karartılır.

**OR ile birleştirme:** küçük resim siyahla doldurularak büyük resmin boyutuna getirilir. 0 OR x = x olduğu için siyah bölgeler büyük resmi değiştirmez. Küçük resmin olduğu yerde iki resmin bitleri birleşir ve renkler açılır.

## Uygulama 3 – Bit dilimleme
Bir biti bırakmak için o biti 1, diğerlerini 0 olan sayı ile AND yapılır. Örneğin 5. bit için `0010 0000 = 32`. Sonuç küçük olduğu için notlardaki ölçeklerle çarpılır (1x, 3x, 5x, 10x, 20x, 50x, 100x, 50x) ve 255'te kırpılır.
- **7. bit** AND'lenip 128 ile eşiklenince resmin kaba siyah-beyaz hali çıkar. Resmin bilgisinin çoğu yüksek bitlerdedir.
- **Düşük bitler** (0, 1, 2) neredeyse rastgele gürültü gibidir. İnce ayrıntıyı ve paraziti taşırlar.

Bit aracı penceresinde 8 onay kutusu ile istenen bitler seçilir. Ölçek ve kaydırma ayarlanabilir.

**Grafiği OR / XOR ile ekleme:** siyah zeminli grafik OR ile eklenince resmin açık bölgelerinde (zaten bitleri 1 olan yerlerde) grafik görünmez olur. XOR ile grafik çizgisi altındaki rengi tersine çevirdiği için her zeminde görünür. Bu yüzden imleç ve seçim çizgileri gibi uygulamalarda XOR kullanılır. XOR'u ikinci kez uygulamak orijinali geri getirir.

## Uygulama 4 – Sabit sayılarla AND
- **1 ile AND:** sadece 0. bit kalır (0 / 1). 255x ölçek ile görünür olur ve gürültü gibidir.
- **15 ile AND:** alt 4 bit (0–15) kalır. 10x ölçek ile ince doku görünür.
- **100 (0110 0100), 230 (1110 0110), 250 (1111 1010) ile AND:** yüksek bitler korunduğu için resim tanınır. Eksik bitler yüzünden ton geçişlerinde basamaklar ve kontur benzeri izler oluşur.
- **0 ile AND** tamamen siyah, **255 ile AND** orijinalin aynısıdır.

Notlardaki 50, 100, 150, 200 ile **OR** örnekleri de vardır. OR resmi açar, çünkü sabitin 1 olan bitleri her pikselde 1 olur.

## Ödev 1 – Günlük hayatta mantıksal operatörler: optik form okuma
Sınavlarda kullanılan optik okuyucular mantıksal operatörlerle çalışır:
1. Kağıt eşiklenir. Kurşun kalemle doldurulmuş kutucuklar 1 olur. Kırmızı basılı çizgiler ve yazılar eşiğin üstünde kalıp elenir.
2. Cevap anahtarı da aynı düzende ikili bir resimdir.
3. Her kutucukta koyu piksel oranı %50'yi geçiyorsa kutucuk işaretlidir.
4. Kutucuklar mantıksal işlemlerle karşılaştırılır:
   - **doğru** = işaret AND anahtar (yeşil),
   - **yanlış** = işaret AND (NOT anahtar) (kırmızı),
   - **boş** = (NOT işaret) AND anahtar (mavi).
   - Bir soruda birden fazla işaret varsa soru geçersizdir.
5. Net = doğru − yanlış/4. Puan hesaplanır.

Kağıttaki kutucuklara tıklayarak işaret eklenip silinebilir. "Tıklama cevap anahtarını değiştirsin" seçilirse anahtar değişir.

Test: piksel düzeyinde çizilmiş bir kağıtta 100 kutucuğun 100'ü doğru okundu. Doğru, yanlış, boş ve çift işaretli sorular doğru sayıldı.

Diğer günlük kullanımlar:
- yeşil perde (chroma key) maskesi,
- güvenlik kamerasında hareket bölgesinin XOR ile bulunması,
- harita katmanlarının OR ile üst üste konması,
- resimlerde gizli bilgi saklama (steganografi: mesaj 0. bite yazılır, AND 254 ile silinir, OR ile eklenir).

## Ödev 2 – 0. bit ve 5. bit resimleriyle toplama ve çıkarma
- 0. bit resmi 0 veya 1, 5. bit resmi 0 veya 32 değerlerini alır.
- **Toplam:** 0, 1, 32, 33 değerleri oluşur. Normalize edilince 5. bit baskın görünür (32 > 1). 0. bitin gürültüsü sadece küçük bir titreşim katar. Aslında `0. bit + 5. bit = (değer AND 33)`, çünkü iki bit çakışmaz.
- **Fark (5 − 0):** −1 … 32 aralığı oluşur. Normalizasyonla 5. bitin deseni korunur, 0. bit tek gri seviye fark yaratır.
- **Fark (0 − 5):** −32 … 1 aralığı oluşur. Mutlak değer ile 5. bit, başa sarma (−32 → 223) ile ters ve parlak bir görüntü elde edilir.

## Ödev 3 – 0. bit hariç tüm bitler
Maske `1111 1110 = 254` ile AND yapılır. Sonuç gözle orijinalden **ayırt edilemez**: her piksel en fazla 1 gri seviye değişir. Kaybolan bilgi (`orijinal − sonuç`) 255x büyütüldüğünde 0. bitin gürültü deseni görünür.

Karşılaştırma:
- 7. biti silmek (AND 127) resmi tamamen bozar.
- Alt 4 biti silmek (AND 240) sadece 16 gri seviye bırakır (posterize).

Bu da resim bilgisinin yüksek bitlerde olduğunu gösterir. Pencerede "0. bit hariç hepsi (Ödev 3)" düğmesi vardır.

## Ödev 4 – Bit kaydırma
- **Sağa kaydırma** (`v >> n`): 2ⁿ'e bölme. Resim kararır, alt bitler kaybolur.
- **Sola kaydırma** (`v << n`): 2ⁿ ile çarpma. 8 bit dışına taşan bitler atılırsa (128 ve üstü değerlerde) açık bölgeler aniden koyulaşır. Taşma 255'te kırpılırsa normal parlatma olur.
- **<< 4:** üst 4 bit atılır, alt 4 bit öne geçer. Gürültü ön plana çıkar.
- **Dairesel kaydırma:** dışarı çıkan bit diğer uçtan girer. 4 bit dairesel kaydırma iki yarımı yer değiştirir.
- **>> 7 sonra << 7:** sadece 7. bit kalır. Bu, 128 eşiği ile aynı sonucu verir.
