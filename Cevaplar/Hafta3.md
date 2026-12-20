# Hafta 3 – Geometrik Dönüşümler: Yazılı Cevaplar

Programda: **Hafta 3** menüsü. Taşıma, kaydırma, ölçekleme ve döndürme ödevleri aynı "Geometrik Dönüşümler" penceresini farklı modlarda açar. Üstteki düğmelerle modlar arasında geçilebilir.

## Genel yöntem: piksel bilgisini kaybetmemek (Ödev 2'deki soru)
Resim her zaman **orijinal pikselleriyle** saklanır. Yapılan her işlem (taşıma, kaydırma, ölçekleme, döndürme) bir 3x3 **dönüşüm matrisi** olarak birikir: `M = Myeni · Meski`. Ekrandaki resim her seferinde orijinalden yeniden hesaplanır. Bu sayede:
- picturebox dışına taşan pikseller kaybolmaz; resim geri getirildiğinde tekrar görünür,
- eğik (kaydırılmış) resim üzerinde ikinci, üçüncü kaydırma yapılabilir,
- her işlem sonrası yeniden örnekleme yapılmadığı için resim bulanıklaşmaz.

PDF'te önerilen "piksellerin koordinatlarını ve renklerini dizide tutmak" fikrinin daha genel hali budur: her pikselin yeni koordinatı `M · (x, y)` ile her an hesaplanabilir.

**Ters dönüşüm:** Ekrandaki her hedef piksel için `M⁻¹` ile orijinal resimdeki yeri bulunur ve renk oradan alınır. Hedefteki her piksele bir renk düştüğü için boşluk (alias) oluşmaz.

## Ödev 1c – Merkeze göre θ açılı eksende aynalama formülünün çıkarılışı
Verilenler: aynalanacak nokta P1 = (x1, y1), eksenin geçtiği nokta P0 = (x0, y0), eksenin açısı θ. Bulunacak: P2 = (x2, y2).

1. Eksenin doğrultu (birim) vektörü: **u = (cos θ, sin θ)**.
   Eksene dik birim vektör (normal): **n = (−sin θ, cos θ)**.
2. P1'in eksene olan işaretli uzaklığı, P0'dan P1'e giden vektörün n üzerine izdüşümüdür:
   `d = (P1 − P0) · n = −(x1 − x0) sin θ + (y1 − y0) cos θ`.
   Notlardaki Δ bunun ters işaretlisidir: **Δ = (x1 − x0) sin θ − (y1 − y0) cos θ = −d**.
3. Aynadaki nokta, P1'den eksene doğru dik olarak **iki kat uzaklık** kadar gidilerek bulunur:
   `P2 = P1 − 2d · n = P1 + 2Δ · n`.
4. Bileşenlere ayırınca:
   - **x2 = x1 + 2Δ(−sin θ)**
   - **y2 = y1 + 2Δ(cos θ)**

Bu, notlardaki formülün aynısıdır. Döndürme formülünün çıkarılışına benzer şekilde, nokta önce eksene göre bileşenlerine ayrılır (eksen boyunca kalan kısım değişmez, eksene dik kısım ters çevrilir).

**Doğruluk kontrolleri** (programda test edildi):
- θ = 0 (yatay eksen, y0 = 50): Δ = −(y1 − 50), x2 = x1, y2 = 100 − y1. Örnek: (30, 20) → (30, 80). ✔
- θ = 90° (dikey eksen, x0 = 100): Δ = x1 − 100, x2 = 200 − x1, y2 = y1. Örnek: (30, 20) → (170, 20). ✔
- Bir nokta iki kez aynalanınca kendisine döner: (37, 81) → … → (37, 81). ✔
- Eksen üzerindeki bir nokta için Δ = 0, nokta yerinde kalır. ✔

Aynalama kendisinin tersi olduğu için programda hedefteki her piksel için kaynağı **aynı formülle** bulunur; böylece eğik eksenlerde bile boşluk oluşmaz. (x0, y0) resmin merkezi değilse yansıyan görüntünün bir kısmı resim sınırlarının dışına çıkar; programda bu kısımlar satranç deseni ile gösterilir.

## Ödev 2 – Kenarlardan tutarak kaydırma
Resim koordinatında, karşı kenar sabit kalacak şekilde kaydırma matrisi kullanılır (W genişlik, H yükseklik, k = sürükleme / kenar uzunluğu):
- Üst kenar yatay: `x' = x + k (H − y)`  – Alt kenar yatay: `x' = x + k · y`
- Sol kenar dikey: `y' = y + k (W − x)`  – Sağ kenar dikey: `y' = y + k · x`
Fare iki yöne de sürüklenebilir (k negatif olabilir). Matris birikimli olduğu için ikinci kaydırma eğik resmin üzerine yapılır ve hiçbir piksel kaybolmaz.

## Ödev 3 – Tıklanan iki noktaya göre aynalama
Tıklanan A(x1, y1) ve B(x2, y2) için eksen A'dan geçer ve açısı **θ = atan2(y2 − y1, x2 − x1)** olur. Sonra Ödev 1c'deki formül (x0, y0) = A ile kullanılır.

## Ödev 4 – Büyütmede boşluklar (alias) ve çözümü
Bir piksel k katı konuma (k·x, k·y) konduğunda aradaki (k − 1) piksel boş kalır (programdaki 2. resim). Çözümler:
1. **Piksel çoğaltma:** her hedef pikseli için kaynak `(x / k, y / k)` alınır; her piksel k x k blok olur. Boşluk kalmaz ama basamaklı (pikselli) görünür.
2. **İnterpolasyon (bilineer):** hedef pikselin kaynaktaki tam (ondalıklı) yeri bulunur, çevresindeki 4 pikselin uzaklığa göre ağırlıklı ortalaması alınır:
   `renk = (1−fx)(1−fy)·P00 + fx(1−fy)·P10 + (1−fx)fy·P01 + fx·fy·P11`. Geçişler yumuşar.

## Ödev 6 – Belli oranda küçültme
Oran r (ör. 0,7) için yeni boyut `W·r x H·r` olur. Her yeni piksel, kaynakta kapladığı `1/r x 1/r` alandaki piksellerin **ortalamasıdır** (alan ortalaması). Sadece belli aralıklarla piksel atlamak (ikinci yöntem) ince çizgilerin kaybolmasına ve tırtıklara neden olur; ortalama almak daha düzgün sonuç verir.

## Ödev 9 – Piksel değiştirme mi, interpolasyon mu?
Programdaki son resim, aynı bölgenin iki yöntemle büyütülmüş halini yakından ve yan yana gösterir (Paint'te büyütmeye gerek kalmadan):
- **Piksel değiştirme**: kenarlar keskin ama basamaklı (testere dişi gibi); büyütme arttıkça kareler belirginleşir.
- **İnterpolasyon**: kenarlar yumuşak ve doğal; biraz bulanıklık olur ama basamaklar görünmez.
Fotoğraflarda **interpolasyon** daha iyi sonuç verir. Piksel sanatı veya keskin kenar istenen çizimlerde piksel değiştirme tercih edilebilir.

## Ödev 11 – Açı kullanmadan, kaydırma ile döndürme
Köşe 50 piksel kaydırılır. Oran **a = 50 / H** (H: resmin yüksekliği). Üç kaydırma yapılır:
1. Satırlar yatay kaydırılır: y. satır `−a · y` piksel,
2. Sütunlar dikey kaydırılır: x. sütun `2a / (1 + a²) · x` piksel,
3. Satırlar tekrar yatay kaydırılır: `−a · y` piksel.

Bu üç kaydırmanın çarpımı tam olarak bir döndürme matrisidir (tan(θ/2) = a). Hiç sinüs veya kosinüs kullanılmaz. Her adımda satır ve sütunlar **tam sayı piksel** kaydırıldığı için hiçbir piksel kaybolmaz ve boşluk oluşmaz. a pozitifse saat yönünde, negatifse saat yönünün tersine döner. Tuval her adımda büyütülür ve boş kenarlar atılır.

## Ödev 12a – Geometrik döndürme ve alias giderme
İleri dönüşümde her kaynak piksel `(x·cosθ − y·sinθ, x·sinθ + y·cosθ)` konumuna yuvarlanarak konur. Bazı hedef pikseller hiç kaynak almaz ve **siyah noktalar** oluşur (programdaki 1. resim; kaç tane olduğu başlıkta yazar).

**GELİŞTİRDİĞİM ALGORİTMA:**
1. **BOŞLUKLARI DOĞRU BULMAK:** HER HEDEF PİKSELİ TERS DÖNÜŞÜMLE KAYNAĞA GÖTÜRÜLÜR. KAYNAK RESMİN İÇİNE DÜŞÜYOR AMA HİÇ RENK ALMAMIŞSA BU PİKSEL BİR "ALIAS BOŞLUĞU"DUR. BÖYLECE RESMİN DIŞINDAKİ ARKA PLAN İLE GERÇEK BOŞLUKLAR KARIŞMAZ VE RESİMDEKİ GERÇEK SİYAH PİKSELLER YANLIŞLIKLA DEĞİŞTİRİLMEZ.
2. **ORTALAMA İLE DOLDURMAK:** HER BOŞLUĞUN ÇEVRESİNDEKİ 8 KOMŞUDAN DOLU OLANLARIN ORTALAMASI ALINIR.
3. **TEKRARLAMAK:** YAN YANA İKİ BOŞLUK VARSA İLK TURDA DOLDURULAN PİKSELLER İKİNCİ TURDA KOMŞU OLARAK KULLANILIR. HİÇ BOŞLUK KALMAYANA KADAR DEVAM EDİLİR.

**DAHA İYİ ÇÖZÜM: TERS DÖNÜŞÜM.** HEDEFTEKİ HER PİKSEL İÇİN KAYNAKTAKİ YERİ `M⁻¹` İLE HESAPLANIRSA HER HEDEF PİKSELE MUTLAKA BİR RENK DÜŞER VE HİÇ ALIAS OLUŞMAZ. KAYNAKTAKİ YER ONDALIKLI ÇIKTIĞI İÇİN 4 KOMŞUNUN AĞIRLIKLI ORTALAMASI (BİLİNEER İNTERPOLASYON) ALINIRSA KENARLAR DA YUMUŞAK OLUR. Programın 3. ve 4. resmi bu sonuçlardır.

## Ödev 12b – Köşeden eğerek açı kadar döndürme
Notlardaki formül resmin ortasına göre kaydırma yapıyordu. Burada kaydırmalar **resmin sol üst köşesinden (0, 0)** yapılır: y. satır `k · y` kadar, x. sütun `k · x` kadar kayar; köşe yerinde kalır, ondan uzaklaştıkça kayma artar.

**AÇI İLE KAYDIRMA MİKTARI ARASINDAKİ FORMÜL:**
- DÖNDÜRME MATRİSİ: `[cos θ  −sin θ ; sin θ  cos θ]`
- BU MATRİS ÜÇ KAYDIRMANIN ÇARPIMINA EŞİTTİR: `X(−tan(θ/2)) · Y(sin θ) · X(−tan(θ/2))`, BURADA `X(k): x' = x + k·y`, `Y(k): y' = y + k·x`.
- KONTROL: İLK İKİ ÇARPIM `[1  −t ; s  1 − s·t]`, ÜÇÜNCÜSÜ İLE `[1 − s·t   −2t + s·t² ; s   1 − s·t]`. `t = tan(θ/2)` VE `s = sin θ = 2t / (1 + t²)` YAZILINCA `1 − s·t = cos θ` VE `−2t + s·t² = −sin θ` ÇIKAR. YANİ ÜÇ KAYDIRMA TAM OLARAK θ KADAR DÖNDÜRÜR.
- YANİ VERİLEN θ AÇISI İÇİN: **1. VE 3. ADIMDA KÖŞEDEN `−tan(θ/2)` ORANINDA YATAY, 2. ADIMDA `sin θ` ORANINDA DİKEY KAYDIRMA YAPILIR.** Programda her ara adım ayrı resim olarak gösterilir.

**RESMİN DIŞINA ÇIKAN KISIMLARIN KAYBOLMAMASI:** HER KAYDIRMADAN ÖNCE EN BÜYÜK VE EN KÜÇÜK KAYMA MİKTARI HESAPLANIR VE TUVAL O KADAR GENİŞLETİLİR (NEGATİF KAYMALAR İÇİN TÜM RESİM SAĞA/AŞAĞI ÖTELENİR). SONRA BOŞ KENARLAR ATILIR. BÖYLECE HİÇBİR PİKSEL KAYBOLMAZ.

Not: Kaydırmanın köşeden mi merkezden mi yapıldığı sadece resmin tuvaldeki yerini (ötelemeyi) değiştirir; dönme açısı aynıdır.

## Ödev 5 ve 13 – Kırpma
İlk tıklama dikdörtgenin bir köşesidir. Fare hareket ettikçe kesikli çizgili dikdörtgen fareyi takip eder (MouseMove). İkinci tıklamada `x = min(x1, x2)`, `y = min(y1, y2)`, genişlik `|x2 − x1|`, yükseklik `|y2 − y1|` olan dikdörtgenin içindeki pikseller yeni resme kopyalanır.
