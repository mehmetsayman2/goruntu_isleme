# Hafta 4 – Perspektif Düzeltme: Yazılı Cevaplar

Programda: **Hafta 4 > Ödev 1**.

## Kullanım
1. Resimde düzeltilecek alanın (ör. eğik görünen reklam tabelası) köşelerine sırayla tıklayın: **1** sol üst, **2** sağ üst, **3** sağ alt, **4** sol alt (kırmızı).
2. Bu köşelerin gideceği yerlere tıklayın: **a, b, c, d** (mavi). İsterseniz **"a-d'yi dikdörtgen yap"** düğmesi a-d'yi 1-4'ü çevreleyen dikdörtgen yapar.
3. Sağda düzeltilmiş resim görünür. **Gösterim** listesinden üç sonuç seçilebilir; **"a-b-c-d alanına kırp"** ile sadece tabela alınır.
4. Alttaki durum çubuğunda bulunan 8 katsayı ve alias boşluklarının sayısı yazar.

## Yöntem
Perspektif dönüşüm:
`x' = (a·x + b·y + c) / (g·x + h·y + 1)`,  `y' = (d·x + e·y + f) / (g·x + h·y + 1)`

8 bilinmeyen vardır. Her nokta çifti (x, y) → (x', y') paydalar karşıya atılınca 2 doğrusal denklem verir:
- `a·x + b·y + c − g·x·x' − h·y·x' = x'`
- `d·x + e·y + f − g·x·y' − h·y·y' = y'`

4 nokta çifti 8x8 bir sistem oluşturur. Programda bu sistem **Gauss-Jordan** yöntemiyle (kısmi pivotlamalı) çözülür (`Core/LinearAlgebra.cs`).

## Alias boşlukları ve düzeltme
1. **İleri dönüşüm** (derste anlatılan): her kaynak pikseli yeni yerine konur. Resmin büyüdüğü kısımlarda bazı hedef piksellere hiç renk gelmez ve siyah noktalar oluşur (Gösterim 1).
2. **İstenen düzeltme** (Gösterim 2): boş bir piksele gelindiğinde etrafındaki **3x3 = 9 pikselden dolu olanların ortalaması** alınır. Yan yana birden fazla boşluk varsa işlem birkaç tur tekrarlanır. Sadece tabelanın olması gereken alandaki boşluklar doldurulur, arka plan doldurulmaz.
3. **Daha iyi yöntem** (Gösterim 3): **ters dönüşüm + bilineer interpolasyon.** Hedefteki her piksel için kaynaktaki yeri ters dönüşümle (a-d → 1-4 noktalarıyla aynı 8x8 sistem çözülerek) bulunur. Böylece her hedef pikselin rengi hesaplanır ve hiç boşluk oluşmaz. Kaynaktaki yer ondalıklı çıktığı için en yakın 4 pikselin uzaklığa göre ağırlıklı ortalaması alınır; kenarlardaki basamaklar da yumuşar. Bu yöntem ortalamayla doldurmaktan daha keskin ve doğru sonuç verir, çünkü renk tahmin edilmez, kaynaktan alınır.

## Araştırma: Gauss-Jordan yöntemi nedir?
Gauss-Jordan, doğrusal denklem sistemlerini çözmek ve matrislerin tersini almak için kullanılan bir **satır indirgeme** yöntemidir.

**Adımlar** (A·x = b için):
1. Genişletilmiş matris **[A | b]** yazılır. (Ters almak için **[A | I]**.)
2. Her sütun için bir **pivot** seçilir. Sayısal hataları azaltmak için o sütunda mutlak değeri en büyük eleman seçilir ve satırlar yer değiştirilir (kısmi pivotlama).
3. Pivot satırı pivota bölünür, pivot 1 olur.
4. Diğer **bütün** satırlardan (altındakiler ve üstündekiler) pivot satırının uygun katı çıkarılır, sütunun geri kalanı 0 olur.
5. Sonunda sol taraf birim matris olur: **[I | x]**. (Ters için **[I | A⁻¹]**.)

Gauss yok etmeden farkı: Gauss yönteminde sadece pivotun altındaki elemanlar sıfırlanır (üst üçgen matris) ve sonra geriye doğru yerine koyma yapılır. Gauss-Jordan'da üstteki elemanlar da sıfırlandığı için sonuç doğrudan okunur.

Örnek (programla test edildi): `2y + z = 5`, `x + y + z = 6`, `2x + y = 4` → x = 5/3, y = 2/3, z = 11/3.

**Programlamada 8x8 matrisin tersi için bu yöntem mi kullanılıyor?**
- Küçük sistemlerde (8x8 gibi) Gauss-Jordan ya da Gauss yok etme sık kullanılır ve yeterince hızlıdır. Bu programda da Gauss-Jordan kullanılmıştır.
- Ancak sayısal kütüphaneler (LAPACK, Eigen, OpenCV, NumPy) genellikle doğrudan ters almazlar. A·x = b sistemini **LU ayrıştırma** (kısmi pivotlamalı Gauss yok etme ile aynı işlem: A = P·L·U) ile çözerler. Bu yöntem daha az işlem yapar (yaklaşık n³/3 çarpma, Gauss-Jordan'da n³/2) ve sayısal olarak daha kararlıdır. Ters gerekirse de LU'dan hesaplanır.
- OpenCV'nin `getPerspectiveTransform` fonksiyonu bu 8x8 sistemi LU ayrıştırma ile (`DECOMP_LU`), çok sayıda nokta varsa `findHomography` **SVD (tekil değer ayrıştırma)** veya QR ile en küçük kareler çözümü kullanır.
- Kısaca: Gauss-Jordan mantık olarak doğru ve öğretici bir yöntemdir. Pratikte aynı fikre dayanan LU ayrıştırması tercih edilir; çok noktalı ve gürültülü durumlarda SVD kullanılır.
