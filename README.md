<p align="center">
  <img src="ui/public/logo.svg" width="128" alt="Optik Stüdyo logosu">
</p>

<h1 align="center">Optik Stüdyo</h1>

<p align="center">
  Görüntü İşleme dersinin 11 haftalık ödevlerini tek programda toplayan Windows masaüstü uygulaması.<br>
  Algoritmalar C# ile elle yazıldı, arayüz React ile hazırlandı.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4" alt=".NET 8">
  <img src="https://img.shields.io/badge/C%23-WinForms-3d5740" alt="C# WinForms">
  <img src="https://img.shields.io/badge/React-19-149ECA" alt="React 19">
  <img src="https://img.shields.io/badge/TypeScript-5-3178C6" alt="TypeScript">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4" alt="Windows 10 ve 11">
</p>

![Ana ekran, koyu tema](docs/ana-ekran-koyu.jpg)

## İçindekiler

- [Özellikler](#özellikler)
- [Ekran görüntüleri](#ekran-görüntüleri)
- [Kurulum](#kurulum)
- [Kullanım](#kullanım)
- [Haftalar ve ödevler](#haftalar-ve-ödevler)
- [Nasıl çalışır?](#nasıl-çalışır)
- [Proje yapısı](#proje-yapısı)
- [Geliştirme](#geliştirme)

## Özellikler

- **11 hafta, 101 çalışma.** 49'u seçildiği anda çalışır ve sonuçlarını ana ekranda gösterir. 52'si fare, sürgü veya kamera ile kullanılan kendi penceresinde açılır.
- **Elle yazılmış algoritmalar.** OpenCV gibi bir görüntü işleme kütüphanesi kullanılmaz. Filtreler, dönüşümler, kenar bulma, morfoloji, FFT ve Hough doğrudan piksel matrisleri üzerinde döngülerle çalışır.
- **Önce / sonra karşılaştırma.** Ortadaki çizgi sürüklenerek iki resim üst üste karşılaştırılır. İstenirse yan yana gösterilir.
- **Anlık parametreler.** Eşik, yarıçap veya oran gibi değerler sürgüyle değiştirilir, sonuç hemen yenilenir.
- **Canlı histogram ve piksel okuma.** Seçili sonucun histogramı, gri ortalaması ve standart sapması ile imlecin altındaki pikselin RGB değeri görünür.
- **Kamera ile çalışan ödevler.** Görüntü web kamerasından, bir klasördeki karelerden veya programın ürettiği yapay sahneden alınır.
- **Açık ve koyu tema.** Seçim bütün pencerelere uygulanır ve bir sonraki açılışta hatırlanır.
- **Tek dosya olarak dağıtım.** Arayüz exe'nin içine gömülüdür, yanında başka dosya gerekmez.

## Ekran görüntüleri

| | |
|:---:|:---:|
| ![Açık tema](docs/ana-ekran-acik.jpg) | ![Para sayma](docs/pencere-para-sayma.jpg) |
| Açık tema: Laplace ile kenar bulma | Para sayma ve yazı / tura (Hafta 8) |
| ![Hough dönüşümü](docs/pencere-hough.jpg) | ![Optik form okuma](docs/pencere-optik-form.jpg) |
| Hough ile kesik ve gürültülü doğruları bulma (Hafta 11) | AND / NOT ile optik form okuma (Hafta 10) |
| ![Kontrast](docs/pencere-kontrast.jpg) | ![Fourier](docs/pencere-fourier.jpg) |
| Kanal kanal histogram germe (Hafta 2) | Fourier spektrumu ve frekans filtresi (Hafta 9) |

## Kurulum

### Hazır programı açmak

Derlemeye gerek yok, program depoda hazır durur ve .NET kurulumu istemez:

[`ImageProcessingApp/bin/Debug/net8.0-windows10.0.19041.0/GoruntuIsleme.exe`](ImageProcessingApp/bin/Debug/net8.0-windows10.0.19041.0/GoruntuIsleme.exe)

1. Bu sayfada **Code → Download ZIP** ile projeyi indirin ve ZIP'i bir klasöre çıkarın.
2. Yukarıdaki yoldaki `GoruntuIsleme.exe` dosyasına çift tıklayın.
3. Windows "Bilgisayarınızı korudu" uyarısı verirse **Ek bilgi → Yine de çalıştır** seçin. Program imzalı olmadığı için internetten indirildiğinde bu uyarı çıkabilir.

Windows 10 (1809 veya sonrası) ya da Windows 11, 64 bit gerekir. Arayüz WebView2 bileşenini kullanır. Windows 11'de hazır gelir, bilgisayarda yoksa program açılışta ücretsiz indirme adresini gösterir.

### Kaynak koddan derlemek

**Gerekenler**

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (Visual Studio 2022'de ".NET masaüstü geliştirme" iş yükü ile birlikte gelir)
- [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) (Windows 11'de hazır gelir)

Arayüzün derlenmiş hali depoda olduğu için Node.js gerekmez.

**Visual Studio ile:** `ImageProcessingApp.sln` dosyasını açıp <kbd>F5</kbd> tuşuna basın.

**Komut satırı ile:**

```powershell
git clone https://github.com/mehmetsayman2/goruntu_isleme.git
cd goruntu_isleme
dotnet run --project ImageProcessingApp
```

**Tek dosyalık exe'yi yeniden üretmek:**

```powershell
dotnet publish ImageProcessingApp -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -o yayin
```

Program `yayin\GoruntuIsleme.exe` olarak oluşur.

## Kullanım

1. **Görsel Aç** ile bir resim seçin veya resmi pencereye sürükleyin. Soldaki dört örnek resim de kullanılabilir.
2. Soldan haftayı, sonra ödevi seçin. Ödev hemen çalışır ve bütün sonuçları alttaki şeritte sıralanır.
3. Üstten görünümü seçin: **Karşılaştır**, **İşlenmiş**, **Orijinal** veya **Yan Yana**. Sonucun en-boy oranı farklıysa resimler yan yana gösterilir.
4. Ödevin parametreleri varsa sağdaki sürgülerle değiştirin. **Sıfırla** varsayılan değerlere döner.
5. Yanında pencere simgesi olan ödevlerde **Aracı Aç** düğmesine basın.
6. **Dışa Aktar** seçili sonucu, **Tümünü Kaydet** ödevin bütün resimlerini kaydeder.

**Toplu çalıştırma:** Pencere açmadan, parametreli ödevleri varsayılan değerleriyle çalıştırıp bütün sonuçları bir klasöre kaydeder. Resim verilmezse örnek resim kullanılır.

```powershell
.\GoruntuIsleme.exe --hepsini-kaydet C:\Sonuclar resim.jpg
```

## Haftalar ve ödevler

| Hafta | Konu | İçerik | Çalışma | Pencereli | Yazılı cevap |
|:---:|---|---|:---:|:---:|:---:|
| 1 | **Temel kavramlar** | Örnekleme, nicemleme, bantlar, bit derinliği | 10 | – | – |
| 2 | **Nokta işlemleri** | Parlaklık, eşikleme, kontrast, histogram, renk paleti | 11 | 10 | [Oku](Cevaplar/Hafta2.md) |
| 3 | **Geometrik dönüşümler** | Taşıma, aynalama, kaydırma, ölçekleme, döndürme, kırpma | 16 | 11 | [Oku](Cevaplar/Hafta3.md) |
| 4 | **Perspektif düzeltme** | Gauss-Jordan ile 8 bilinmeyenli dönüşüm | 1 | 1 | [Oku](Cevaplar/Hafta4.md) |
| 5 | **Bulanıklaştırma** | Mean, Median, Gauss, Kuwahara, konservatif, mod, piramit | 9 | 3 | [Oku](Cevaplar/Hafta5.md) |
| 6 | **Netleştirme** | Bulanık maske, Laplace, normalizasyon | 6 | 3 | [Oku](Cevaplar/Hafta6.md) |
| 7 | **Kenar bulma** | Sobel, Prewitt, Canny, LoG, Compass, seam carving | 7 | 1 | [Oku](Cevaplar/Hafta7.md) |
| 8 | **Morfoloji** | Açma, kapama, bölge etiketleme, nesne ve para sayma | 8 | 4 | [Oku](Cevaplar/Hafta8.md) |
| 9 | **Aritmetik operatörler** | Harmanlama, arka plan farkı, hareket takibi, FFT | 14 | 12 | [Oku](Cevaplar/Hafta9.md) |
| 10 | **Mantıksal operatörler** | Maskeleme, bit düzlemleri, optik form okuma | 13 | 5 | [Oku](Cevaplar/Hafta10.md) |
| 11 | **Hough dönüşümü** | Doğru ve daire tespiti | 6 | 2 | [Oku](Cevaplar/Hafta11.md) |

Yorum ve araştırma isteyen soruların cevapları [`Cevaplar/`](Cevaplar) klasöründedir. Ödevlerin ayrıntıları için haftaya tıklayın:

<details>
<summary><b>Hafta 1 · Temel kavramlar</b></summary>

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

</details>

<details>
<summary><b>Hafta 2 · Nokta işlemleri</b></summary>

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

</details>

<details>
<summary><b>Hafta 3 · Geometrik dönüşümler</b></summary>

| Ödev | Yapılan |
|---|---|
| 1a, 1b | Tıklayarak ve basılı tutarak taşıma (Geometrik Dönüşümler penceresi) |
| 1c | Merkezden geçen θ açılı eksende aynalama, formülün çıkarılışı [Cevaplar/Hafta3.md](Cevaplar/Hafta3.md) |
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

</details>

<details>
<summary><b>Hafta 4 · Perspektif düzeltme</b></summary>

| Ödev | Yapılan |
|---|---|
| 1 | 1-2-3-4 ve a-b-c-d noktaları fare ile seçilir, 8x8 sistem Gauss-Jordan ile çözülür; alias boşlukları 9 pikselin ortalaması ile doldurulur; ters dönüşüm + interpolasyon ile iyileştirme. Gauss-Jordan araştırması [Cevaplar/Hafta4.md](Cevaplar/Hafta4.md) |

</details>

<details>
<summary><b>Hafta 5 · Bulanıklaştırma</b></summary>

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

</details>

<details>
<summary><b>Hafta 6 · Netleştirme</b></summary>

| Ödev | Yapılan |
|---|---|
| 1 | Mean, Median, Gauss ile bulanık maske netleştirme, Laplace |
| 2 | 3x3'ten 15x15'e artan matrislerle netleştirme |
| 3 | Kırpma / 0-255 normalizasyon / resmin uç değerlerine normalizasyon |
| 4, 6 | Bölge içi net, dışı bulanık; RadioButton ile algoritma seçimi; iç/dış değiştirme |
| 5 | Fareyi takip eden Sharpen aracı |

</details>

<details>
<summary><b>Hafta 7 · Kenar bulma</b></summary>

| Ödev | Yapılan |
|---|---|
| 1 | Sobel, Prewitt, Canny, bulanıklaştırma ve aşındırma ile kenar |
| 2 | Sobel ve Compass ile kenarları açıya göre renklendirme, 10°'lik lejant |
| 3 | Tüm kenar algoritmaları (Roberts, Laplace, LoG, Kirsch, Robinson vb.) |
| 4 | Compass: Kirsch, Robinson, Prewitt pusula; yöne göre renk |
| 5 | Siyah zeminde çizgi açısını Sobel ve Compass ile bulma (düz ve dağınık çizgi) |
| 6 | Notlardaki `List<int[,]>` şablon programı, sarı kenarlar |
| Araştırma | İçerik tabanlı ölçekleme (seam carving) |

</details>

<details>
<summary><b>Hafta 8 · Morfoloji</b></summary>

| Ödev | Yapılan |
|---|---|
| 1 | Ceviz / fındık sayma: zemin ayırma (Otsu), delik doldurma, açma, etiketleme, alanla 2-ortalama sınıflama; 5 örnek resim |
| 2 | Düz duvar önündeki kişiyi ayırıp manzara önüne yerleştirme |
| 3a | Tuz-biber: 9'luk kare ve 5'lik artı şablonla açma + kapama, PSNR |
| 3b | Kenar açıklıklarını kapama; menüden şablon / işlem, RGB aralığı ile morfoloji aracı |
| 4 | 25 kr / 50 kr / 1 TL sayma (çap oranı), toplam tutar, kenar deseni ile yazı / tura |

</details>

<details>
<summary><b>Hafta 9 · Aritmetik operatörler</b></summary>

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

</details>

<details>
<summary><b>Hafta 10 · Mantıksal operatörler</b></summary>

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

</details>

<details>
<summary><b>Hafta 11 · Hough dönüşümü</b></summary>

W11 notlarında numaralı ödev yoktur. Notlarda anlatılan yöntem ve program uygulandı.

| Konu | Yapılan |
|---|---|
| Notlardaki program | Siyah pikseller (R < 128) için c = −m·x + y çizgileri (m, c) uzayında toplanır, kesişim noktası doğruyu verir |
| Doğru aracı | Polar (ρ, θ) ve Kartezyen (m, c) akümülatör; θ adımı, eşik, en çok doğru; akümülatöre tıklayınca o doğru çizilir |
| Doğru tespiti | Kesik ve gürültülü çizgiler; açık resimde Canny + Hough |
| Daire aracı | Notlardaki adımlar: gri, Gauss, Canny, A[a, b, r], oylama, eşik; yarıçap dilimi gösterilir |
| Daire tespiti | Kesik, örtüşen, gürültülü daireler ve Hafta 8 madeni paraları |

</details>

## Nasıl çalışır?

```mermaid
flowchart LR
    UI["Arayüz<br/>React + TypeScript<br/>(WebView2 içinde)"]
    MF["MainForm<br/>pencere ve dosya işlemleri"]
    SS["StudioService<br/>ödevi çalıştırır"]
    WK["Weeks<br/>11 haftanın ödevleri"]
    CR["Core<br/>piksel matrisleri ve algoritmalar"]
    TF["Araç pencereleri<br/>WinForms"]

    UI -- "JSON mesajı" --> MF
    MF --> SS --> WK --> CR
    SS -. "sonuç resimleri" .-> UI
    MF -- "Aracı Aç" --> TF --> CR
```

- Arayüz yalnızca gösterir. Bütün görüntü işleme C# tarafında yapılır.
- `RgbImage` görüntüyü R, G ve B için ayrı `byte[,]` matrislerinde tutar. Bütün işlemler bu matrisler üzerinde çalışır.
- Ödevler arka planda çalışır, bu yüzden uzun süren bir işlem pencereyi dondurmaz.
- Araç pencereleri de arayüzle aynı renkleri, yazı tiplerini ve başlık çubuğunu kullanır.

## Proje yapısı

```text
goruntu_isleme/
├─ ImageProcessingApp.sln
├─ ImageProcessingApp/          C# uygulaması
│  ├─ Core/                     RgbImage, filtreler, dönüşüm matrisleri, doğrusal cebir
│  ├─ Weeks/                    Haftaların ödev listeleri, algoritmaları ve pencereleri
│  ├─ Studio/                   Arayüz ile algoritmalar arasındaki köprü
│  ├─ UI/                       Araç pencerelerinin ortak parçaları (tema, düğme, sürgü, kamera)
│  ├─ bin/Debug/…/              Hazır program: GoruntuIsleme.exe
│  ├─ MainForm.cs               Ana pencere
│  └─ Program.cs                Giriş noktası ve toplu çalıştırma
├─ ui/                          Arayüzün React kaynağı
│  ├─ src/
│  └─ dist/                     Derlenmiş hali, exe'nin içine gömülür
├─ Cevaplar/                    Yorum ve araştırma sorularının yazılı cevapları
└─ docs/                        README görselleri
```

## Geliştirme

**Yeni ödev eklemek:** İlgili haftanın dosyasındaki (`Weeks/WeekN.cs`) listeye bir kayıt eklenir. Ödev arayüzde kendiliğinden görünür, `AskNumber` ile sorulan her sayı da sağda sürgüye dönüşür.

```csharp
new("Ödev 9 - Negatif",
    "Her kanal için 255 - değer hesaplanır, sonra seçilen miktar kadar aydınlatılır.",
    host =>
    {
        int? ek = host.AskNumber("Ödev 9", "Eklenecek parlaklık:", 0, 0, 100);
        return ek == null ? null : Negatif(host.InputImage, ek.Value);
    }),
```

**Arayüzü değiştirmek:** Node.js gerekir. Derlenen `ui/dist` klasörü de commit edilmelidir.

```powershell
cd ui
npm install
npm run build
```

**Kullanılan bileşenler:** [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/), [React](https://react.dev), [Vite](https://vite.dev), [Lucide](https://lucide.dev) simgeleri, [DM Sans ve DM Mono](https://fonts.google.com/specimen/DM+Sans) yazı tipleri.

---

<p align="center"><b>Mehmet Sayman</b> · Görüntü İşleme dersi projesi</p>
