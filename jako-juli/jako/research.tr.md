# Jako’ya ne ulaşıyor?

[English](research.md) · [Deutsch](research.de.md) · **Türkçe**

[← Jako & Juli](../README.tr.md) · [Jako](README.tr.md) · [Jako nasıl öğreniyor?](research.tr.md) · [Günlük](diary.tr.md) · [Juli](../juli/README.tr.md) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

Su kabının yanında kırmızı bir nesne olduğunu düşün. Jako bir ses duyuyor. Bir süre sonra kap kaldırılıyor, nesne kalıyor. İlk karşılaşmadan geriye ne kalmış olabilir? Bu bir düşünce deneyi. Böyle bir sahneyi gözlemlediğimizi söylemiyoruz.

| Soru | Program neyi ölçebilir? | Kod |
|---|---|---|
| Yuva görüşe girdi mi? | Görünen piksellerle konulabilecek bir yüzey ayrı ölçülüyor. Tek bir renk lekesi tanımayı göstermeye yetmiyor. | [Görüş alanı](src/SpatialRetina.cs) · [Yuva](src/NestObservation.cs) |
| Tanıdık bir şekli yeniden seçebilir mi? | Bir görsel örüntü ve son karşılaşma zamanı tutuluyor. Tek karşılaşma aşinalık için yeterli sayılmıyor. | [Şekil belleği](src/FormMemory.cs) · [Örtülme testleri](tests/CoverMemoryChecks.cs) |
| Bir sözcük bağlamı öngördü mü? | Zaman aralığı, sesi uygun görsel kanıtla eşliyor. Birden çok kare aynı olaya ait olabilir. Yem ve su gibi bağlamlar modelde önceden tanımlı. | [Sözcük izleri](src/LanguageMemory.cs) · [Zamanlama](src/ReceptiveMemory.cs) · [Testler](tests/ReceptiveChecks.cs) |
| Dal ayağında nasıl hissediliyor? | Her ayakta yükle orantılanan on iki basınç ölçümü var. Arka arkaya gelen iki örüntü başta aynı hissedilen geçişleri ayırt etmeye yarayabiliyor. | [Kavrama](src/GripMemory.cs) · [Sıralama](src/GripSequence.cs) |
| Kondu mu? | Hedef seçimi, desteği bırakma ve doğrulanmış iniş ayrı zamanlarda kaydediliyor. | [Uçuş](src/FlightMotor.cs) · [Konma](src/NestObservation.cs) |

## Farklı tempolarda yarım saniye

Art arda iki ses kesiti de 500 ms sürüyor. Saniyede bir ses başlarsa ilk kesit aralığın **yarısını**, dört saniyede bir ses başlarsa **sekizde birini** kaplıyor. İki durumda da süre farkı sıfır. Aralıktaki bu pay bir sonraki frekans bandını tahmin etmeye yardımcı olabilir mi?

[Gözlemci](src/CallFill.cs) A kesitinin süresini A ile B’nin başlangıçları arasındaki süreye bölüyor. [Ses algı sistemi](src/CallTransition.cs) tahmini B bittikten sonra, C başlamadan önce sabitliyor. Kesitlerin başında ve sonunda ek örnekler bulunduğundan kalan süre sessizliği güvenilir biçimde ölçmüyor. Model her bant kayması için başlangıç aralıklarının göreli değişimi, bunun karesi, sürelerin göreli değişimi ve bunun mutlak değeriyle açıklanabilen kısmı çıkarıyor. Geri kalanın ağırlığını geçmiş tahmin hataları belirliyor. [Salt okunur panel](src/CareReading.cs) kesit payını ve hatayı gösterebiliyor. Tahminler oturumla sınırlı ve eylemleri yönlendirmiyor.

**[Yeni frekans bantları ve tempo değişimi](tests/CallFillChecks.cs)**

64 yapay dizinin her biri 64 gruptan sonra yeni bantlara geçti. Bağlantının korunduğu koşulda, her biri aralığın yarısını kaplayan iki eşit kesitten sonra bir üst banda geçildi. Her biri sekizde birini kapladığında bir alt banda geçildi. Model grup sınırlarını bilmiyordu. İki sütun da değişmeden kalanlar dahil sonraki tüm tahminleri içeriyor. Her sonuçtan sonra öğrenme sürdü. Sonraki sesin üç bölümündeki ortalama toplam değişim uzaklığı ne kadar düşükse tahmin o kadar iyi.

| Örüntü | Tahmin | Önceki model | Kesit payıyla |
|---|---:|---:|---:|
| Bağlantı korundu | 9.216 | 0,65826 | 0,55698 |
| Geçişte tüm süreler dört katına çıktı | 9.216 | 0,65844 | 0,56040 |
| Süreler yönden bağımsız seçildi | 9.216 | 0,66415 | 0,66416 |
| Bağlantı geçişte tersine döndü | 9.216 | 0,66131 | 0,59266 |
| Süre hep sabit kaldı | 9.216 | 0,66986 | 0,66986 |

Tempo değiştiğinde ilk grubun sonunda daha önce birlikte görülmeyen iki aralık vardı. Model 64 tahminin tamamında önceki hesabı korudu. İkinci grubun sonunda hata 0,631’den 0,371’e düştü. Bağlantı tersine döndüğünde ise eski deneyimin bir bedeli oldu. İlk grubun sonunda **hata 0,715’ten 0,983’e çıktı**.

[Yapay ses dalgaları](tests/CallLengthWave.cs) kesitleme ve tayf kodlama aşamalarından geçti. Sonraki 960 kesitte hata bağlantı varken 0,6602’den 0,5781’e düştü. Bağlantı yokken 0,6659’dan 0,6670’e çıktı. [Bağımsız bir hesap](tests/CallLengthChecks.cs) 42 çok bantlı karşılaştırmada o ana kadarki tüm verileri yeniden işledi. Ağırlık veya hatadaki en büyük fark 3 × 10⁻¹⁴ değerinin altında kaldı.

[Alex, boyut karşılaştırmasını yeni örneklere aktarabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). Buradaki aktarım sorusu bundan doğdu. [İki muhabbet kuşu ses sürelerini ayırt etti](https://pubmed.ncbi.nlm.nih.gov/690338/). [Zebra ispinozları bir deneyde öğrendikleri düzenliliği farklı tempoya aktaramadı](https://pubmed.ncbi.nlm.nih.gov/25725348/). Kesit payı ve ağırlıklandırma model tercihleri. Bu sonuçlar Afrika grisinde veya açık oturumda aynı beceriyi kanıtlamıyor.

## Farklı yollarda aynı dönüş

İki elips de her adımda 6° dönüyor. Son iki görüntüleri aynı. A’da merkez aşağı inmeyi sürdürüyor. B’de başlangıç yüksekliğine geri dönüyor. Şeklin geçmişine göre hangi yolu öngörmek daha kolaydı?

![200 ms arayla üç görüntü. A iki kez üçer piksel aşağı iniyor. B üç piksel yukarı çıkıp geri dönüyor.](form-drift.svg)

[Görsel bellek](src/FormDrift.cs) son ölçülen hızı −1 ile 1 arasında bir katsayıyla çarpmayı öğreniyor. Adımların süresini görüntünün alındığı anlara göre hesaplıyor. Pozitif katsayı hareketin süreceğini, negatif katsayı yönünün tersine döneceğini öngörüyor. Bir adım çiftinden öğrenmek için tanıdık ve uzun bir şeklin üç kez açıkça ve doğrudan eşleşmesi gerekiyor. Aynı görüntünün yeniden çizilmesi ek kanıt sağlamıyor. Oda ve ortak sahne için ayrı tutulan bilgiler oturumla sınırlı.

**[Yatay örneklerden dikey harekete](tests/FormDriftChecks.cs)**

Her şekil için 16 yatay örneğin ardından [aynı 991 son görüntüyü](tests/FormTurnChecks.cs) dikey hareketle kullandık. Her koşulda 480 doğrudan eşleşme ve 329 olası dönüş çıktı. [Panel](src/CareReading.cs) olası dönüşlerde konum tahmininin son konumu korumaya göre daha iyi mi daha kötü mü uyduğunu gösteriyor. İki hata arasında en az bir piksel fark gerekiyor.

| Yatay hareket geçmişi | Dikey yol | Destekliyor | Çelişiyor | 329 olasılıkta kararsız |
|---|---|---:|---:|---:|
| Devam | A | 325 | 0 | 4 |
| Devam | B | 0 | 329 | 0 |
| Geri dönüş | A | 0 | 329 | 0 |
| Geri dönüş | B | 329 | 0 | 0 |
| Sırayla ikisi | A veya B | 0 | 0 | 329 |

**Eski tahmin yanıltırsa ne oluyor?** Ayrı bir yapay hareket hesabında katsayının en az altı etkin örnekle son konumu korumaktan daha iyi sonuç vermesini şart koştuk. Geçmiş hataları 45 saniyelik bir zaman sabitiyle ağırlıklandırdık. İkinci hesapta aynı iyileşmeyi 5 saniyelik zaman sabitinde de aradık. Kanıt yetmezse son konumu kullandık. Her satır yatay örneklerin ardından yapılan 6.144 dikey tahminin tamamında ortalama karesel uzaklığı piksel² cinsinden gösteriyor.

| İkinci hızın ilk hıza oranı | Son konum | Sabit hız | Yalnızca 45 sn | İki zaman ölçeği |
|---|---:|---:|---:|---:|
| %70 olarak sürdü | 3,111 | 0,621 | 0,070 | 0,070 |
| Geçişte yön tersine döndü | 3,113 | 18,066 | 1,975 | 1,446 |
| Yön baştan sona rastgele | 3,125 | 9,603 | 3,143 | 3,141 |
| Geçişte durdu | 0,060 | 6,291 | 0,498 | 0,156 |

Yön tersine dönünce iki zaman ölçeğini birlikte kullanan hesap ilk sekiz tahminde son konuma göre **1,848 piksel²** daha fazla hata yaptı. Son sekiz tahminde ise hata 2,990 piksel² daha düşüktü. Rastgele yön değişiminde ve duruşta son konum genel olarak daha iyi sonuç verdi.

[Alex öğrendiği bir karşılaştırmayı yeni örneklere aktarabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). Buradaki eksen değişikliğini bu sorudan yola çıkarak seçtik. [Güvercinler öngörülebilir ve karışık hızları farklı biçimde takip etti](https://pubmed.ncbi.nlm.nih.gov/20658305/). Katsayı, süreler ve piksel eşikleri model varsayımları. Gözün hareketi de görüntüyü kaydırabilir. Tahmin nesnenin kimliğini belirlemiyor, kayıtlı şekli değiştirmiyor ve hareketi yönlendirmiyor.

## Daha önce ölçülmeyen bir aralık

İki işitsel uyarı ilk kez 20 saniye arayla geldi. Önceden ölçülen 16 ve 24 saniyelik aralıklar, simülasyondaki stres değerinin nasıl değişeceğini tahmin etmeye yardımcı olabilir mi?

[Gözlemci](src/StressSpacing.cs) art arda iki olayın ikinci beden ölçümleri arasında geçen süreyi kullanıyor. Önceki tahmin hatalarını duyu kanalına, şiddet aralığına, o an baskın olan sinyale ve bu sinyalin değişip değişmediğine göre ayırıyor. Aranan süreyi dışarıda bırakıyor. İki yandaki yeterli örneği bulunan en yakın sürelerin ortalama hatalarından bir ara değer hesaplıyor. Ardından yeterli örneği olan diğer tüm sürelerin ağırlıklı ortalamasını bu değerden çıkarıyor.

Her komşu süre için en az altı etkin örnek gerekiyor. Aynı kanal, şiddet aralığı ve güncel baskın sinyalde her uygun çiftle birlikte eski kanıt ağırlığının %97’sini koruyor. Gözlemci bilinen sürelerde de ara tahmini sınayıp ikinci ölçümde sabitliyor. Geçmiş hataların düzeltmeye ağırlık kazandırabilmesi için sonucu doğrulanmış en az altı etkin karşılaştırma gerekiyor. [Panel](src/CareReading.cs) aynı süreye ait tahmin değerlendirilebildiğinde ona öncelik veriyor.

**[Yapay dizilerde ilk karşılaşmalar](tests/StressBetweenChecks.cs)**

96 dizinin her birinde ilk 384 olay arasında 8, 16, 24 veya 32 saniye vardı. Yapay veri üreticisi daha uzun aralıklarda beşinci ölçüme daha sık yeni bir uyarı ekledi. Ardından 12, 20 ve 28 saniye birer kez denendi. Her sonuçtan sonra öğrenme devam etti. Her satır değişmeden kalanlar dahil 288 tahmin içeriyor. Dördüncü ölçümden beşinciye değişimin ortalama karesel hatası ne kadar düşükse tahmin o kadar iyi. Birim 10⁻⁸.

| Örüntü | Önceki tahmin | Ara tahminle | Uygulanan düzeltme |
|---|---:|---:|---:|
| İlişki sürdü | 5,919 | 5,603 | 199 |
| Yeni sürelerde ilişki tersine döndü | 5,946 | 6,338 | 188 |
| İlişki kayboldu | 5,946 | 6,075 | 194 |
| Baştan sona rastgele | 6,086 | 6,093 | 113 |
| Tekrar ve değişimde baştan sona ters yönlü ilişkiler | 6,079 | 6,052 | 154 |

İlk satırda 96 dizinin 65’inde hata azaldı. Beklenmedik bir tersine dönüşte ise ortalama hata arttı. Ayrı kontrollerde gözlenen aralığın dışında, sinyal sıraları uyuşmadığında veya yalnızca iki uç süreyle öğrenildiğinde düzeltme yapılmadı. Bağımsız bir hesap 692 tahmini 3 × 10⁻¹⁶’dan küçük farkla doğruladı.

**Ne aktarılabiliyor?** [Alex göreli büyüklük karşılaştırmasını yeni örneklere taşıyabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). Bu aktarım sorusu kontrolün tasarımına yön verdi. Başka bir görevde [zebra ispinozları ritmik düzeni tempo değiştiğinde genelleyemedi](https://pubmed.ncbi.nlm.nih.gov/25725348/). [Afrika grileriyle yapılan bir çalışmada](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıdaki kortikosteron metabolitleri ölçüldü. Bu çalışmalar simülasyondaki stres değerini, ara hesabı veya zaman ölçeğini doğrulamıyor. Gözlemci bilgiyi oturum boyunca tutuyor ve kararlara müdahale etmiyor.

## Uzadı mı kısaldı mı

Önce kısa sonra uzun bir sesle, önce uzun sonra kısa bir sesin ortak yanı var. İki durumda da süre değişiyor. Değişimin yönü pek bilgi vermediğinde büyüklüğü bir sonraki sesin tayfını tahmin etmeye yardımcı olur mu?

![Dört yapay ses çifti. Uzama ve kısalma zıt yönde, 0,60 büyüklüğünde fark veriyor. İki kısa ya da iki uzun sesin farkı sıfır.](call-magnitude.svg)

Tamamlanmış iki ses kesiti için `d = (ikinci süre − ilk süre) / (ikinci süre + ilk süre)`. [İşitsel bellek](src/CallLength.cs) başlangıç aralıklarının göreli farkı, bu farkın karesi ve süre değişiminin işaretli değeri hesaba katıldıktan sonra `|d|` içinde kalan bilgiyi kullanıyor. Geçmişte d yalnız iki farklı değer aldıysa bir doğru iki büyüklüğü de açıklayabiliyor. Bu durumda ek düzeltme yapılmıyor. Yeni ses başlamadan önce ağırlığı geçmiş tahmin hataları belirliyor.

**[Farklı bir frekans aralığına aktarım](tests/CallMagnitudeChecks.cs)**

Üçlü tayf grupları ürettik. İlk iki ses aynı banttaydı. Tablonun ilk satırında süreler farklıysa üçüncü ses bir bant yükseldi, eşitse bir bant alçaldı. Bu düzeni yalnızca test verisini üreten kod biliyordu. Her satır 64 diziyi ve ek düzeltme yapılmayanlar dahil yeni aralıktaki 9.216 tahmini kapsıyor. Hata, her sesin üç bölümündeki toplam değişim uzaklığının ortalaması. Küçük değer daha iyi.

| Test dizisindeki ilişki | İşaretli farkla | Büyüklük de eklenince |
|---|---:|---:|
| İki yönde de süre değişimi bant adımını öngörüyor | 0,6708 | 0,5750 |
| Aynı ilişki, kesitler dörtte bir daha kısa | 0,6708 | 0,5750 |
| Süreler bant adımından bağımsız seçiliyor | 0,6732 | 0,6737 |
| Yön adımı belirliyor, eşit sürelerde adım rastgele | 0,6319 | 0,6328 |
| Yeni aralığa geçerken ilişki tersine dönüyor | 0,6705 | 0,6089 |

**İlk hata önemli.** İlişki tersine döndüğünde ilk grubun son sesindeki hata 0,726’dan 0,975’e çıktı. Bellek öğrenmeye devam ederken 3.072 grup sonunun tamamında ortalama hata 0,673’ten 0,489’a düştü. [Tüm geçmişi başka bir yöntemle yeniden hesaplamak](tests/CallLengthChecks.cs) 43 tahminin ağırlıklarını ve hatalarını 2 × 10⁻¹³’ten küçük farkla doğruladı.

**[Yapay ses örneklerinden](tests/CallLengthWave.cs)** 320 ve 640 ms uzunluğunda kesitler elde edildi. Sonraki 960 seste hata 0,667’den 0,593’e düştü. Sekiz dizinin tamamında iyileşme görüldü. Süreler bağımsız seçildiğinde yalnız ikisi iyileşti. Ortalama hatalar 0,6697 ve 0,6694 oldu.

[Alex’in göreli büyüklük karşılaştırmasını yeni nesnelere aktarabilmesi](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni aralıkta ölçüm yapma fikrini verdi. [İki muhabbet kuşu ses sürelerini ayırt edebildi](https://pubmed.ncbi.nlm.nih.gov/690338/). Bu çalışmalar Afrika grilerinde böyle bir mekanizmanın varlığını kanıtlamıyor. [Panel](src/CareReading.cs) son hatayı gösterebiliyor. Oturum belleği eylem seçimini etkilemiyor. Kontrollerde yalnızca yapay veri kullanıldı. Ses çalınmadı ve mikrofon açılmadı.

## Aynı şekil döndüğünde

Bir elips 12° eğildi. Son kareye bakarak ilk elipsin döndüğünü mü, yoksa farklı açıda duran ikinci bir elips gördüğümüzü mü söyleyebiliriz? Önceki kareler ne kadar yardımcı olur?

Afrika grilerinden [Alex nesnelerin özelliklerini karşılaştırdı](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Griffin öğrendiği şekil adlarını eksik konturlu görüntülere aktarabildi](https://pubmed.ncbi.nlm.nih.gov/27206312/). [Güvercinlerle yapılan bir çalışmada](https://pubmed.ncbi.nlm.nih.gov/19364233/) nesne derinlik yönünde döndükçe tanıma başarısı düştü. Buradaki dönüş **görüntü düzleminde**. Bu araştırmalar ayırt etme ve yeni görünümlere aktarımı ayrı ölçme fikrine dayanak sağlıyor. Modelin açı ve zaman eşiklerini biz belirledik.

[Şekil belleği](src/FormTurn.cs) birbirine yakın konumlarda doğrudan tanıdığı en az iki uzun ve dar görünümden açısal hızı tahmin ediyor. Bir sonraki görünüm yalnızca yönü yüzünden eşleşmezse diğer özelliklerin hâlâ tek adayı göstermesi gerekiyor. Tahminin hatası en fazla 2° olmalı ve şekli sabit varsaymanın yol açtığı hatanın yarısından küçük kalmalı. Ekran aynı kareyi tekrar çizse bile hesapta ilk ölçüm zamanı geçerli.

| [Aynı 991 son kare](tests/FormTurnChecks.cs) | Doğrudan tanınan | Ek olası dönüş |
|---|---:|---:|
| Açının yarısı, ardından 200 ms | 480 | 329 |
| Aynı görüntüler, son aralık 150 ms | 480 | 230 |
| Aynı görüntüler, son aralık 60 ms | 480 | 0 |
| İlk adım ters yönde, 200 ms | 480 | 0 |
| İlk kare tekrarlandı, 200 ms | 480 | 0 |

[Önceki elipslerin](tests/FormAxisChecks.cs) her biri için bellekte tek yön vardı. Toplam dönüş 7–15°, ilk aralık 200 ms idi. Dört ara görünüm ölçüm koşullarını karşılamasa da toplamda kaldı. Son aralığın 150 ms olması, hız biraz değiştiğinde de tahminin bazen kabul edildiğini gösteriyor. Aynı görüntü dizisini veren bir nesne değişimini bu yöntem ayıramaz.

[Panel](src/CareReading.cs) olasılığı o anki ölçüm için ayrı gösteriyor. Olasılık yeni bir tahmine dayanak oluşturmuyor, kayıtlı şekli değiştirmiyor ve hareketi yönlendirmiyor. Bir kontrolde sorgu öncesi ve sonrası kayıtlı belleği karşılaştırdık. Tüm sonuçlar yapay girdilerden geldi.

## Sekiz saniye mi yirmi dört saniye mi

İşitme devresinde iki sinyal sekiz saniye arayla geldi. Aynı sinyaller 24 saniye arayla gelse model stresin farklı değişeceğini öngörebilir mi? [Önceki hesap](src/StressOrder.cs) süreyi sabit tutup **sıranın** bilgi taşıyıp taşımadığına bakıyordu. Tekrarda da değişimde de görülen bir örüntüyü kaçırabiliyordu.

[Yeni hesap](src/StressSpacing.cs), varsa sinyal sırasının katkısı da dahil olmak üzere önceki tahminin hatalarından öğreniyor. Aynı duyu kanalı, şiddet aralığı ve o an baskın olan işitsel girdi için bu süredeki ortalama hatayı tüm sürelerin ortalamasıyla karşılaştırıyor. Hem bu sürede hem de diğer sürelerde en az altışar etkin örnek gerekiyor. Süreyi art arda doğrulanmış iki olayın ikinci beden ölçümleri arasında hesaplıyoruz. Ortamdaki sessizliğin uzunluğunu ölçmüyoruz.

**[Simülasyon sonuçları](tests/StressSpacingChecks.cs)**

Her satırda 48 yeni dizinin her biri 320 karşılaşmayla başladı. Ardından yeni bir uyarı şiddetinde 160 tahmin yapıldı. Aksi belirtilmedikçe daha sonra bir yükseliş olasılığı 24 saniyede 0,8 ve sekiz saniyede 0,2 idi. Tabloda dördüncü ölçümden beşinciye değişimin ortalama karesel hatası 10⁻⁸ biriminde veriliyor. Eski tahminin korunduğu durumlar dahil 7.680 tahminin tamamını saydık.

| Sonraki örüntü | Önceki | Süreyle birlikte | İyileşen dizi |
|---|---:|---:|---:|
| İlişki aynı | 5,444 | 3,774 | 48 |
| İlişki tersine döndü | 5,440 | 5,169 | 39 |
| İlişki kayboldu | 5,459 | 5,691 | 0 |
| Yeni süreler 10 ve 26 saniye | 5,437 | 4,153 | 48 |
| Baştan sona rastgele | 5,452 | 5,461 | 7 |
| Yalnız sıra bilgi taşıyor | 3,656 | 3,655 | 13 |
| Sıra ve süre hep örtüşüyor | 5,411 | 3,733 | 48 |

**Bellek ne zaman yanıltıyor?** İlişki tersine döndüğünde aynı birimle hata ilk 16 tahminde 3,070 arttı, son 16 tahminde 1,522 azaldı. İlişki kaybolduğunda önceki hesap her dizide daha başarılıydı. Sıra ve süre örtüştüğünde sonucu öngörmek mümkündü ama hangisinin etkili olduğunu ayırmak mümkün değildi. Yeni sürelerle 96 ilk karşılaşmanın hiçbirinde yeni düzeltme uygulanmadı.

Her doğrulanmış çiftte önceki ağırlığın %97’si korunuyor. Aynı örneklerdeki geçmiş hatalar, ölçülen farkın ne kadarının kullanılacağını belirliyor. Ön karşılaştırmalarda, eski tahminin dört örnekteki hatasına eşdeğer bir ceza seçtik. Bağımsız hesap 1.312 tahmini 2 × 10⁻¹⁵’ten küçük farkla doğruladı. [Panel](src/CareReading.cs) ikinci ölçümde sabitlenen tahmini gösteriyor. Bu oturum belleği ses kaydetmiyor, stresi veya kararları değiştirmiyor.

[Alex’in boyut karşılaştırmasını yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni sürelerle çalışmaya esin verdi. [Zebra ispinozları](https://pubmed.ncbi.nlm.nih.gov/25725348/) farklı bir görevde tempo değiştiğinde zorlandı. [Afrika grisi çalışmasında](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıdaki hormon metabolitleri ölçüldü. Bu araştırmalar modelin sürelerini veya stres ölçeğini doğrulamıyor.

## Örtünün arkasındaki şerit

![Mavi A ve B şeritlerinin eğimleri farklı. X’te 36 sütunun onu örtülü. A ve X’in ölçülen eksenleri yuvarlandığında 11,42 derece.](form-axis.svg)

**X, A’nın kısmen örtülü hâli.** Eskiden bellekte yalnız B varsa X de onunla eşleşiyordu. Görünen alanın eğimini ekleyince B ile X arasındaki fark 0,241’den 0,354’e çıktı ve 0,255’lik eşleşme sınırını geçti. [Yeni bellek](src/FormMemory.cs) iki şeridi birlikte gördüğü iki karşılaşmadan sonra ikisini ayrı tuttu. Kısmen örtüldüklerinde de her birini doğru eşleştirdi.

| [Her karşılaştırmada 768 yapay sahne](tests/FormFlankChecks.cs) | Önceki bellek | Eğimle birlikte |
|---|---:|---:|
| Örtü altında aynı şeritle doğrudan eşleşme | 591 | 591 |
| Aynı şeritle olası eşleşme | 177 | 177 |
| Örtü altında farklı eğimle doğrudan eşleşme | 638 | 221 |
| Farklı eğimle olası eşleşme | 34 | 0 |

**Bu ayrımın bedeli ne?** [Elips çiftlerinde](tests/FormAxisChecks.cs) iki görünümün eğimi arasında 7–15° fark vardı. Elipsleri dörtte bir oranında küçültüp piksel ızgarasına göre biraz kaydırdık. 1.024 çiftin 33’ünde en az bir görüntü ölçüm için fazla küçüktü. Kalan 991 çift arasında iki görünümü de doğru hatırlanan çift sayısı **150’den 495’e** çıktı. Daireye yakın elipslerde hiçbir çift ayırt edilemedi.

Aynı nesne döndüğünde bu hassasiyet tanımayı zorlaştırabiliyor. Bellekte yalnız bir yön varken döndürülmüş elipsle eşleşme sayısı 817’den 480’e düştü. İlk açıdaki eşleşme sayısı 985’te kaldı. Kısmi örtü altında 1.024 düzensiz yüzeyde üç, 1.024 dalgalı şeritte bir olası eşleşme kaybedildi.

**Bellekte ne kalıyor?** [İki sayı](src/FormAxis.cs) uzun eksenin yönünü ve ne kadar belirgin olduğunu gösteriyor. Bunları retina düzlemindeki görünür piksel alanının dağılımından hesaplıyoruz. Daire yön bilgisi vermiyor. [Örtü arkasına ilişkin hesap](src/FormGap.cs) bir kopya üzerinde yapılıyor. Yalnızca doğrulanmış karşılaşmalarda ölçülen yönler belleğe giriyor. Eski kayıtların karşılaşma sayıları korunuyor. Yapay verilerle yürüttüğümüz kontroller açık oturuma ve hareket seçimine dokunmadı.

[Alex nesnelerin özelliklerini karşılaştırdı](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Griffin kısmen örtülü şekillerle çalıştı](https://pubmed.ncbi.nlm.nih.gov/27206312/). [Güvercinlerle yapılan başka bir çalışma](https://pubmed.ncbi.nlm.nih.gov/3365942/) yönü ve ayna görüntüsünü inceledi. Yazılımdaki eşikler teknik tercihler. Bu sonuçlardan Afrika grilerinin kaç derecelik farkı ayırt edebildiğini çıkaramayız.

## Eski beklenti yanılttığında

Susuzluk stres sinyalinden, uyku ihtiyacı açlıktan daha güçlü olsun. Belirli bir duyumdan sonra bazı ihtiyaçlardaki büyük artışları diğerlerindeki büyük düşüşler dengeliyordu. Şimdi aynı koşullarda çok daha küçük değişimler oluyor. Eski beklenti ne kadar süreyle yanıltır?

[Yapay örneklerde](tests/OffsetFeedbackChecks.cs) iki ipucunu sırayla verdik. Yalnızca ilk ipucunun sonuçla ilişkisi tersine dönebiliyordu. Altı ihtiyacın düzeylerini değiştirirken toplam yükü sabit tuttuk. Gözlemci hangi iki karşılaştırmayı seçtiğimizi ve ilişkinin ne zaman değişeceğini bilmiyordu. Geçmiş aynıyken dört koşulda da ilk tahmin aynı çıktı.

![İlişki tersine döndükten sonraki ortalama karesel hata. Yeni tahmin ilk karşılaşmada daha kötü, 32 karşılaşmalık grupların her birinde ortalama olarak daha iyi.](order-feedback.svg)

**A** önceki tahmin. **B** aynı ipucuyla ilgili son hataları da dikkate alıyor. İlişki 256 karşılaşmada bir değiştiğinde B ilk karşılaşmada ortalama olarak daha çok yanıldı. 48 değişimin ardından bu ilk tahminlerde hata B için **0,550**, A için **0,398** oldu. Grafikte solda ayrı gösterilen ilk karşılaşma sağdaki ilk gruba da dahil. 225–256. karşılaşmalarda hatalar sırasıyla **0,113** ve **0,163** oldu.

| İlk ipucunun sonuçla ilişkisi | A ortalama karesel hata | B ortalama karesel hata | B’nin daha iyi olduğu dizi |
|---|---:|---:|---:|
| Sabit | 0,14263 | 0,10437 | 24/24 |
| 8 karşılaşmada bir tersine dönüyor | 0,25811 | 0,25977 | 1/24 |
| 64 karşılaşmada bir | 0,26023 | 0,25570 | 24/24 |
| 256 karşılaşmada bir | 0,22606 | 0,18891 | 24/24 |

Her dizinin başında iki ipucu için toplam 480 gözlem vardı. Her satır bundan sonraki 12.288 tahmini kapsıyor. Hızlı değişimlerde B ilk ipucunda geriledi. İkinci ipucunda ortalama hata yine azaldı. [Sonuçları rastgele seçtiğimiz ayrı karşılaştırmada](tests/OffsetOrderStudy.cs) hata 0,34115’ten 0,34187’ye çıktı.

**Gözlemci nasıl öğreniyor?** [Oturum belleği](src/OffsetOrder.cs) ihtiyaçların göreli düzeylerine ve bunların etkileşimine verdiği ağırlıkları birlikte güncelliyor. Tekrarlanan hatalar iki ağırlığın da işaretini değiştirebiliyor. Kısa geçmişte her birim kanıttan sonra eski ağırlığın %85’i korunuyor. [Panel](src/CareReading.cs) ise aynı geçmiş tahminlerdeki ortalama karesel hataların kareköklerini karşılaştırıyor. Bu hesapta eski ağırlığın %97’si korunuyor. İki oran da model tercihi. Aynı bildirimi yinelemek ve örnekleme hızını 4 Hz’den 40 Hz’e çıkarmak kontrol edilen tahminleri, kayıtlı sinir devresini ve eylem durumunu değiştirmedi.

[Alex’in yeni boyut karşılaştırmalarına öğrendiklerini aktarabilmesi](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [iki başka papağan türünde renklerle yapılan çalışmalar](https://pubmed.ncbi.nlm.nih.gov/29656091/) bu karşılaştırmalara esin verdi. Bu araştırmalar Afrika grisinde böyle bir mekanizmanın varlığını kanıtlamıyor. Hesap simülasyondaki ihtiyaçları izliyor ve hareket seçimine karışmıyor.

## Sesin ne kadar sürdüğü

Üç ses eşit aralıklarla başlıyor. İkinci ses ilkinin üç katı sürüyor. Bu bilgi bir sonraki sesin frekans dağılımını tahmin etmeyi kolaylaştırır mı? [Sesi kesitlere ayıran yazılım](src/Hearing.cs) her tonun başında ve sonunda sessiz örnekler de bırakıyor. Gözlemci bu kesitlerin süresini ölçüyor.

![Yeşil sesler 160, 480 ve 280 ms, mavi kesitler 320, 640 ve 440 ms sürüyor. Ortadaki kesitten sonra 480 ms boşluk kalıyor.](call-length.svg)

**Ses örneklerinden tahmine.** [Yapay ses dalgalarını](tests/CallLengthWave.cs) bellekte kesitlere ayırıp frekans dağılımlarını kodladık. Sekiz dizinin her birinde 56 gruptan sonra yeni bir frekans aralığına geçtik. Gözlemciye grup sınırlarını göstermedik. Sonraki toplam 960 seste kesit süreleri hesaba katılınca ortalama hata **0,638’den 0,523’e** düştü. Sekiz dizinin tümünde iyileşme oldu. Her grupta üç sürenin yerini döngüsel olarak rastgele kaydırınca iki yöntemin de hatası 0,638 çıktı. Hata, sesin üç bölümündeki frekans dağılımları arasındaki toplam değişim uzaklığının ortalaması. Sıfır, tam eşleşme demek.

**Tahmin için ne kadar zaman var?** Aynı 288 kesitlik diziyi iki yapay işlem gecikmesiyle hesapladık. En kısa boşluk kapanmadan bir örnek önce tahmin hazırsa 285 tam dörtlü kaldı. Bir örnek geç kalınca 191 ses çifti kalmasına rağmen dördüncü ses için tek bir geçerli tahmin kalmadı. 480 ms bu örnekteki boşluk. Canlı cihazda gecikme ölçmedik.

**Geçmiş yanıltabilir.** [Yapay frekans dağılımlarıyla yapılan ayrı çalışmada](tests/CallLengthStudy.cs) her koşul için 64 dizi kullandık. Tekrarlanan düzende 9.216 tahminin hatası 0,656’dan 0,522’ye düştü. Önceki tahminin korunduğu 964 örnek de hesaba dahil. Yeni aralıkta süreler bir sıra kayınca ilk grubun son sesindeki hata 0,649’dan 0,936’ya çıktı. 3.072 grup sonunun tamamında bile hata 0,549’dan 0,556’ya yükseldi.

**İki zaman bilgisi birlikte işe yarıyor mu?** İki koşulda da grupların yaklaşık yarısından önceki başlangıç aralığını uzattık. Satırlar arasında yalnızca kesit sürelerinin dizilişi değişti. Her satır 9.216 tahmini kapsıyor.

| Kesit süreleri | Frekans dağılımı | + başlangıç aralıkları | + kesit süreleri |
|---|---:|---:|---:|
| Tekrarlanan | 0,656 | 0,620 | 0,542 |
| Rastgele kaydırılan | 0,656 | 0,620 | 0,621 |

Ayrı bir kontrolde başlangıç aralıkları modeli bütün göreli süre farklarını açıklayabildi. Gözlemci hiçbir ek düzeltme yapmadı.

[Oturum belleği](src/CallLength.cs), tamamlanmış son iki kesitin süre farkını sürelerin toplamına bölüyor. Her ses bölümü ve frekans bandı kayması için [başlangıç aralıklarına](src/CallSpacing.cs) dayanan ikinci dereceden modelin açıkladığı kısmı çıkarıyor. Yalnızca geriye kalan değişim yeni bilgi sağlayabiliyor. Sonraki ses başlamadan önce düzeltmenin ağırlığını geçmiş hatalar belirliyor. [Bağımsız hesap](tests/CallLengthChecks.cs) 44 tahminde 6 × 10⁻¹⁵’ten az fark verdi. Sonucu yalnızca [panel](src/CareReading.cs) kullanıyor.

Türler ve görevler farklı. [İki muhabbet kuşu](https://pubmed.ncbi.nlm.nih.gov/690338/) ton sürelerini ayırt edebildi. Yeni aralıkta deneme fikri [Alex’in göreli büyüklük çalışmasından](https://pubmed.ncbi.nlm.nih.gov/1935007/) geldi. Bu çalışmalar Afrika grisinde böyle bir zamanlama mekanizmasını doğrulamıyor.

## Karşılaştırmalar aynı yönü gösterdiğinde

Susuzluk sosyal temas ihtiyacından yüksek. Bazı ihtiyaçlardaki artışın diğerlerindeki azalmayı ne kadar dengeleyeceğini buradan kestirebilir miyiz? Bu yapay örnekte yanıt, yorgunluğun stres sinyalini aşıp aşmadığına da bağlı. Dört durumda da toplam yük aynı, net değişim sıfır.

![A ipucunda sol üst ve sağ alt hücrelerde, B ipucunda diğer iki hücrede tahmin daha yüksek.](order-interaction.svg)

**Tablo nasıl okunur?** Satırlarda susuzluk sosyal temas ihtiyacıyla, sütunlarda yorgunluk stresle karşılaştırılıyor. İlk satır ve ilk sütunda ilk değer daha küçük. Sayılar, modeldeki düzeylerin kareleri üzerinden hesaplanan 48 tahminin ortalaması. A ipucunun geçmişinde iki karşılaştırmanın işareti aynıyken, B’de ise işaretler farklıyken daha büyük bir miktar dengelendi. [Gözlemciye](src/OffsetOrder.cs) hangi çiftlere bakacağı veya aralarındaki ilişki söylenmedi.

Dört sıralamayı ve bunların tam tersini [eğitimden](tests/OffsetJointStudy.cs) çıkardık. Her tekrarda 800 örnekten sonra düzeyleri değiştirdik. Sekiz tahmin arasında sonuçları modele göstermedik. Her düzeyin katkısını ayrı ayrı toplayınca tahminler hep 0,837 civarında kaldı. Etkileşimleri de hesaba katınca 96 dörtlünün tamamında iki büyük değer iki küçük değerin üzerinde sıralandı. Model yine de 1,631 olan büyük değeri düşük tahmin etti. Küçük değer 0,473’tü.

**Sonuç bu dört sıralamaya mı bağlı?** Bu kez açlığı uyku ihtiyacıyla, sosyal temas ihtiyacını yorgunlukla karşılaştırdık. 720 sıralamayı beş gruba ayırdık. Her sıralama ve tam tersi aynı grupta kaldı. Eğitimde görülmeyen her sıralama için hangi ipucunda daha büyük bir miktarın dengeleneceğine baktık. Ayrı katkılarla 290, etkileşimlerle 710 doğru sıralama çıktı. On hatanın tamamı, çiftlerden en az birinin sıralamada komşu olduğu 384 örnekteydi.

**Geçmiş yanıltırsa ne olur?** Her biri 13.824 tahmin içeren [üç ayrı dizide](tests/OffsetOrderStudy.cs) model her tahminden sonra öğrenmeye devam etti. İlişki sabitken ortalama karesel hata 0,34177’den 0,24881’e düştü. Sonuçlar bağımsızken iki yöntemin hataları 0,34107 ve 0,34115 oldu. İlişki tersine dönünce her tekrardaki ilk 48 tahminde hata 0,3465’ten 0,3871’e çıktı. Son 48 tahminde 0,3407’den 0,3153’e düştü. Tersine dönüş dizisinin tamamında önceki yöntem az farkla öndeydi. Düzeltme yapılamayan tahminler de hesaba katıldı.

Model, her ipucu için kalan hatayı altı göreli düzeyin kareleri dahil 21 çarpım üzerinden öğreniyor. Düzeltmenin ağırlığını yalnızca geçmişte aynı örneklerde ölçülen hatalar belirliyor. Kanıt yetersizse önceki tahmin korunuyor. 36 çarpımın tümüyle yapılan [bağımsız hesap](tests/OffsetOrderChecks.cs) 231 tahminde 5 × 10⁻¹⁵’ten az fark verdi. Bu bellek bir oturum sürüyor ve yalnızca [panele](src/CareReading.cs) bilgi veriyor.

Yeni değerlerle deneme fikri [Alex’in göreli büyüklük çalışmasındaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) aktarım sorusundan geliyor. [Güvercinlerle yapılan başka bir çalışma](https://pubmed.ncbi.nlm.nih.gov/16812617/) fotoğraflardaki birden fazla özelliği ve bir özelliğin anlamı tersine çevrildiğinde ne olduğunu inceledi. İki çalışma da iç yüklerin etkileşimini ölçmedi. Bu yazılım sonuçlarından bir papağanın ne hissettiği çıkarılamaz.

## Bir şeridin iki ucu

![Önceden görülen mavi şerit, öndeki gri yüzeyin iki yanında kalan uçlar ve taramayla gösterilen olası devam.](form-flanks.svg)

**A** iki eski karşılaşmada görülen şerit. **B** şu anda görünen kısım. Yatay, dikey ya da 45° eğimli bir çizgi bu dar şeridi boşluk boyunca izleyemiyor. **C** üzerindeki tarama olası bir devamı gösteriyor. Şerit ortada kıvrılsa ya da iki ayrı parçadan oluşsa B yine aynı görünebilir.

[Görsel karşılaştırma](src/FormFlanks.cs) artık görünen **bütün** kesitlerde iki kenarın da birer doğruya en fazla bir piksel uzaklıkta olup olmadığını ölçüyor. Tek bir boşluk, her iki yanda en az üç kesit ve önerilen alan boyunca önde aynı 3B yüzey gerekiyor. Eklenen alan görünen alanı aşamıyor. [Bellek](src/FormMemory.cs) ölçülen rengi kullanıyor. Uyuşan tahminler bir kez sayılıyor, çelişenler eleniyor. Tahmin kapalıyken de aynı bellek kaydı oluştu.

| [Yapay görüntüler](tests/FormFlankChecks.cs) | Doğrudan eşleşme | Olası eşleşme önce → sonra |
|---|---:|---:|
| Aynı şerit, örtü ortada, 384 | 196 | 20 → 188 |
| Eğim ters yönde, 384 | 8 | 0 → 0 |
| Aynı şerit, örtü yana kaymış, 768 | 591 | 49 → 177 |
| Eğim değişmiş, örtü yana kaymış, 768 | 638 | 10 → 34 |

**En zor ayrım birbirine yakın eğimlerdi.** Eklenen 24 yanlış olasılığın tamamı, modelin örtü yokken de karıştırdığı çiftlerdeydi. Model 768 çiftin yalnızca 24’ünü açıkken ayırabildi. Her karşılaştırmada bellekte tek bir görünüm vardı. Yeni yöntem önceki [dalgalı şeritler](tests/FormDiagonalStudy.cs) ve [düzensiz şekiller](tests/FormBandChecks.cs) için tahmin üretmedi.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) tek özelliği değiştirme fikrine kaynak oldu. Başka bir Afrika grisi olan [Griffin ile yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/27206312/) kısmen örtülü şekilleri inceledi. [Civcivlerdeki damgalanma deneyleri](https://pubmed.ncbi.nlm.nih.gov/8532500/) ayrı bir türden karşılaştırma sağlıyor. Piksel sınırları model varsayımları. Kontroller ayrı kopyada yapıldı. Canlı oturuma ve kararlara dokunulmadı.

## Bellekte iki halka

Bu mavi halkaların alanları neredeyse aynı. Büyük görüntüde A 340, B ise 342 piksel kaplıyor. Kenarları farklı noktalarda kıvrılıyor.

![24. örnekte A’nın üç, B’nin dört çıkıntısı var. İkisi de önce 33 × 33, sonra 23 × 23 pikselde gösteriliyor.](form-detail.svg)

Bu örnekte iki büyük şekil arasındaki uzaklık 0,240’tan 0,270’e çıktı. Benzer görünümleri birleştirme eşiği 0,255’te kaldı. [Görsel bellek](src/FormMemory.cs) iki ayrı kayıt tuttu ve küçük halkaları doğru kayıtlarla eşleştirdi.

**[Kaç kez başardı?](tests/FormDetailStudy.cs)** 512 yapay çiftin her birinde iki halkayı iki ayrı karşılaşmada birlikte gösterdik. Örnekler arasında sunum sırasını ters çevirdik. Ardından küçük halkaları tek tek gösterdik. İki ayrı kaydın korunduğu ve iki küçük halkanın da doğru eşleştiği çift sayısı **76’dan 118’e** çıktı. İki yerleşik kayıt oluştuğunda halkalar karışmadı. Kalan 394 çifti yeni ölçümlerle de ayıramadı. Buradan modelin çıkıntıları sayabildiği sonucunu çıkaramayız.

**Örtü arkasındaki kayıplar.** [Önceki şerit çalışmasında](tests/FormDiagonalStudy.cs) aynı girdiyi tek bir tanıdık şekille karşılaştırdık. Bir hesapta on, diğerinde on üç dış hat ölçümü kullandık. Her satır 1.024 denemeyi kapsıyor. Doğrudan ve olası eşleşmeleri ayrı saydık. Son iki satırdaki şekiller farklı olduğu için bu satırlarda daha az eşleşme daha iyi.

| Şeridin arkasında | Doğrudan, 10 → 13 | Olası, 10 → 13 |
|---|---:|---:|
| Aynı dalgalı bant | 815 → 815 | 116 → 107 |
| Aynı düzensiz şekil | 740 → 731 | 180 → 167 |
| Düzensiz şeklin ayna görüntüsü | 85 → 44 | 0 → 0 |
| Kıvrım yönü ters bant | 551 → 506 | 36 → 25 |

[Üç yeni ölçüm](src/FormOutline.cs) aynı 4 × 4 ızgaradaki alanlardan hesaplanıyor. İlki tek ve çift satırlar arasındaki farkı dış ve iç sütunlarda karşılaştırıyor. İkincisi eksenleri değiştiriyor. Üçüncüsü dama tahtasının iki renginin yerlerine denk gelen alanları karşılaştırıyor. [Bellek kontrollerinde](tests/FormDetailChecks.cs) eski kayıtlara bu ölçümler ancak yeni ve doğrulanmış karşılaşmalarla eklendi. Önceki ziyaretler ve aynı görüntünün yeniden çizilmesi sayılmadı. Örtünün ardına ilişkin varsayımlar belleği eğitmiyor.

*The Alex Studies* kapsamındaki [Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) tek özelliği değiştirme fikrine esin verdi. Başka bir Afrika grisi olan [Griffin](https://pubmed.ncbi.nlm.nih.gov/27206312/) kısmen örtülü çokgenlerle sınandı. [Güvercinlerde](https://pubmed.ncbi.nlm.nih.gov/25447512/) farklı uzamsal frekanslara göre süzülmüş görüntüler kullanıldı. Izgara ve eşikler model varsayımları. Açık kaynağı canlı oturumdan ayrı sınadık. Tepki seçimine dokunmadık.

## Hangi ihtiyaç ağır basıyordu

Yorgunluk ile tüy duyusunu da içeren stres sinyalinin başlangıç değerlerini birbiriyle değiştirelim. Toplam yük aynı kalıyor. Bazı ihtiyaçlardaki artışın diğerlerindeki azalmayı ne ölçüde dengeleyeceğine ilişkin tahmin değişir mi?

**[Birbirine ters iki deneyim](tests/OffsetOrderStudy.cs)**

A ipucunda yorgunluk stresten yüksek olduğunda dengelenen miktar daha büyüktü. B’de ilişki ters yöndeydi. 600 yapay deneyimin ardından modeli dört yeni durumla karşılaştırdık. Dördünün de sonucunu modele göstermedik. Tablo 48 tekrarın ortalamasını veriyor. Her satırda yalnızca bu iki düzey yer değiştiriyor.

| İpucu | Her iki durumda önceki tahmin | Yorgunluk daha yüksek | Stres sinyali daha yüksek |
|---|---:|---:|---:|
| A | 0,836 | 1,240 | 0,429 |
| B | 0,834 | 0,443 | 1,246 |

Model 96 karşılaştırmanın tamamında farkın yönünü doğru tahmin etti. Yine de iki durumdan daha yüksek olan 1,631’lik dengeleme miktarını olduğundan düşük hesapladı. Sayılar modeldeki değerlerin karelerinde oluşan değişimi gösteriyor. Net değişim sıfır.

**Geçmiş ne zaman yanıltıyor?** Ayrı bir çalışmada üç ipucunun her birini farklı bir ihtiyaç çiftiyle eşleştirdik. 600 örnekten sonra altı düzeyi de değiştirdik ve 48 tekrarın her birinde sonraki 288 tahmini puanladık. İlişki aynı kaldığında ortalama karesel hata 0,341’den 0,123’e düştü. Sonuçlar bağımsız olduğunda iki tahminde de hata 0,341 oldu. Sonucun iki karşılaştırmanın aynı yönde olup olmadığına bağlı olduğu durumda da doğrusal düzeltme fayda sağlamadı.

![İlişkiler tersine dönünce göreli düzeyler ilk iki grupta hatayı artırdı. 97–144 grubundan itibaren hata önceki tahminin altına indi.](offset-order.svg)

Grafikte tüm ilişkiler tersine çevrildi. Her sütun çifti 2.304 tahmini kapsıyor. Mavi [önceki hesabı](src/OpposedLoad.cs), yeşil [göreli düzeyleri](src/OffsetOrder.cs) de kullanan hesabı gösteriyor. Model öğrenmeye devam etti. Yeterli dayanağı olmayan 35 tahminde önceki değer korundu ve puana dahil edildi.

Altı ihtiyacın her birini diğer beşiyle karşılaştırıp ortalamasını alıyoruz. Değerlerin kareleri arasındaki fark 0,04’ün altına düşünce çiftin katkısı doğrusal olarak azalıyor ve eşitlikte sıfırlanıyor. Her ipucu için merkezlenmiş ridge regresyonu (ceza katsayısı 0,02) kalan hatanın olası en yüksek dengelemeye oranını öğreniyor. Ağırlık bu üst sınırın karesiyle orantılı. Her birim kanıtta geçmişin %97’si korunuyor. Düzeltmenin payını yalnızca geçmiş hata çiftleri belirliyor. [Bağımsız QR hesabı](tests/OffsetOrderChecks.cs) 319 tahminde 4 × 10⁻¹⁵’ten az fark verdi. Bu oturum belleği [panele](src/CareReading.cs) bilgi sağlıyor. Eylem seçimine katılmıyor.

*The Alex Studies* kapsamındaki [Alex’in göreli boyut karşılaştırması](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni düzeyleri denememize esin verdi. [Sığırcıklarda](https://doi.org/10.1016/j.anbehav.2004.12.009) öğrenme sırasındaki açlık daha sonraki tercihi etkiledi. İki çalışma da bu ihtiyaç sıralamasını sınamadı. Denklemler model varsayımları. Sonuçlardan bir kuşun ne hissettiğini çıkaramayız.

## Dördüncü sesten önce

[Önceki karşılaştırmada](#sonraki-sesten-önceki-iki-ses) grupların nerede bittiğini belirtmek tahmini kolaylaştırmıştı. Bu kez bütün işaretleri kaldırıp seslerin zamanlamasını koruduk.

[Gözlem devresi](src/CallSpacing.cs) son üç sesin başlangıçları arasındaki iki süreyi karşılaştırıyor. A ve B farklı hızlarda ilerliyor ama aralıkların göreli değişimi aynı. C’de süreler eşit. Soru işaretlerinin zaman bilgisi yok. Dördüncü ses henüz başlamadı.

![Bilinen üç başlangıç iki aralık veriyor. Göreli değişim A ve B’de eksi üçte bir, C’de sıfır.](call-spacing.svg)

[Her koşulda 64 kesintisiz dizide](tests/CallSpacingStudy.cs) önce 2–6, sonra 7–11 arasındaki bantlarda yapay tayflar kullandık. Her satır ikinci aralıktaki 9.216 sesin tamamını kapsıyor. Hata, üç bölümdeki toplam değişim uzaklığının ortalaması. Değer küçüldükçe tahmin gerçek girdiye yaklaşıyor. İki sütunda da aynı sesler var.

| Başlangıç aralıkları | Yalnızca tayf | Zamanlamayla |
|---|---:|---:|
| A tekrarlanıyor | 0,656 | 0,534 |
| A’dan B’ye geçiliyor | 0,656 | 0,534 |
| A’daki her aralık en fazla %30 değişiyor | 0,656 | 0,570 |
| C tekrarlanıyor | 0,656 | 0,656 |
| Uzun aralığın yeri rastgele | 0,656 | 0,656 |
| A’da her ölçüm karesinde ek bir tepe var | 0,520 | 0,491 |

**Zamanlama yanıltıcı da olabiliyor.** Uzun aralığı üçlünün başından üçüncü sesin önüne taşıdık. Yeni bantlarda ilk üçlünün son sesinde zamanlama bilgisi ortalama hatayı 0,649’dan 0,864’e çıkardı. Dizi başına 48 son sesin tamamında ise hata 0,549’dan 0,381’e indi. Bantlar bağımsız seçildiğinde zamanlama 64 dizinin yalnızca 20’sinde yardımcı oldu.

Model her bant kayması için göreli süre değişiminin ve karesinin sonraki kayma dağılımını nasıl öngördüğünü öğreniyor. Her değerden o kaymaya ait ortalamasını çıkarıyor. Geçerli her güncellemede eski ağırlığın %95’ini koruyor. Düzenlileştirme katsayıları 0,1 ve 0,1 × 4/15. Düzeltmenin ağırlığı önceki hatalara bağlı. [Kontrollerde](tests/CallSpacingChecks.cs) 39 tahmini QR ayrıştırmasıyla yeniden hesapladık. Sonraki sesin başlangıcı, verinin ulaşma hızı, ses süresi ve tekrar okuma sayısı değiştiğinde sınanan tahmin aynı kaldı.

*The Alex Studies* kapsamındaki [Alex’in göreli büyüklük çalışması](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni aralıklar deneme fikrini verdi. [Muhabbet kuşları ve zebra ispinozlarıyla deneylerde](https://www.frontiersin.org/journals/psychology/articles/10.3389/fpsyg.2016.00730/full) tempo değişikliği ayırt etmeyi zorlaştırdı. Buradaki eşitlik hesap yönteminden geliyor. Afrika grisinde ritim algısına kanıt oluşturmuyor. [Panel](src/CareReading.cs) hatayı gösterebiliyor. Bu oturum belleği tepkileri yönlendirmiyor.

## Sonraki sesten önceki iki ses

Bir sesin en güçlü bileşeni bir frekans bandı yukarı kayıyor. Bu bilgi sonraki sesi tahmin etmeye yardımcı olur mu? **Sonuç, simülasyonun ses grupları arasındaki sınırları belirtip belirtmemesine çok bağlıydı.**

[Her koşulda 64 dizi](tests/CallShiftStudy.cs) kullandık. Her yapay ses üç bölümden oluştu. Her bölümde en güçlü bant bir basamak yukarı veya aşağı kaydı, sonra aynı yönde bir basamak daha ilerledi. Model 2–6 arasındaki bantlarda 64 ses üçlüsüyle öğrendi. Sonraki 48 üçlüde 7–11 arasındaki bantlara geçtik. Her geçerli tahminden sonra öğrenme sürdü.

![Grup sınırları kaldırılınca aynı son seslerde hata tek tepede 0,049’dan 0,549’a, ek tepeyle 0,387’den 0,486’ya çıktı.](call-shift.svg)

Çizgiler modelin birbirine bağlayabildiği komşu sesleri gösteriyor. İçi dolu noktalar hesaba katılan sesler. **A** koşulunda her grup arasında anlık bağlamı sıfırladık. **B** koşulunda akışı kesmeden aynı 3.072 son sesi değerlendirdik. **C** koşulunda aynı akıştaki 9.216 sesin tamamını ölçtük. İkinci sütunda her ölçüm karesine rastgele seçilmiş başka bir bantta daha zayıf bir tepe ekledik. Hata, üç bölümdeki toplam değişim uzaklığının ortalaması. Değer 0 ile 1 arasında.

**Önceki sesin katkısı neydi?** Ek tepelerle bütün sesleri değerlendirdiğimizde hata [son sesle](src/CallTransition.cs) 0,537, tüm kaymaları birlikte sayınca 0,533, iki sesin bilgisini kullanınca 0,520 oldu. Bantları birbirinden bağımsız seçtiğimiz ayrı gruplarda ek bağlam hatayı 0,817’den 0,823’e yükseltti.

[Yeni bellek](src/CallShift.cs) hangi bant kaymasının ardından hangisinin geldiğini öğreniyor. Her bölümde üç banttan geçen bir yolun ağırlığı, üç enerji payının çarpımı. Her üçlü bölüm başına bir birim katkı sağlıyor. Kayma ölçüm sınırını aşarsa o pay daha genel tahmine dönüyor. Geçmiş hatalardan öğrenilen iki ağırlık önce koşullu kaymaları bütün kaymalarla, sonra bu karışımı önceki tahminle karşılaştırıyor. Her ölçülen üçlüde eski ağırlığın %95’i korunuyor. Her iki geçişte de tahmin en geç sonraki ses başladığında hazır olmalı.

[Kontrollerde](tests/CallShiftChecks.cs) 39 tahmini baştan hesapladık ve iki geçişte de gecikmeyi sınadık. [Panel](src/CareReading.cs) güncel hatayı gösterebiliyor. Bu oturum belleği ses kaydı tutmuyor ve tepkileri yönlendirmiyor.

*The Alex Studies* kapsamındaki [Alex’in göreli büyüklük çalışması](https://pubmed.ncbi.nlm.nih.gov/1935007/) aralığı değiştirme fikrini verdi. [Giret ve çalışma arkadaşları](https://pubmed.ncbi.nlm.nih.gov/21361465/) Afrika grilerinin ses özelliklerini inceledi. [Sığırcıklarda](https://pubmed.ncbi.nlm.nih.gov/21911217/) perde değişince tanıma başarısı sesin türüne göre farklılaştı. Bant kaymaları model varsayımı. Yapay tayflarla yapılan bu çalışma perde algısını veya anlama yetisini kanıtlamıyor.

## Şeridin arkasındaki çapraz çizgi

Gri şeridin iki yanında aynı doğrultuda uzanan iki mavi parça var. Ortak bir satırları veya sütunları yok. Aynı şeklin parçaları olabilirler mi?

![A’da 232 mavi kare var. B’de 124 kare görünüyor. C’deki tarama, görünmeyen 108 olası konumu gösteriyor.](form-diagonal.svg)

[28 × 28 karelik örnekte](tests/FormDiagonalChecks.cs) **A** öğrenilmiş silueti, **B** yeni görüntüyü, **C** olası bir devamı gösteriyor. İki ayrı parça da tam olarak aynı görüntüyü verebilir. Model taralı karelerin hiçbirini belleğe yazmıyor.

[Geometri hesabı](src/FormGap.cs) artık iki çapraz yönü de izliyor. Her uçta aynı doğrultuda iki görünür nokta arıyor. Arayı kesintisiz kaplayan tek bir yüzey, dört noktanın her birinden %1’den fazla önde olmalı. İkinci tahmin bu aralıkları yatay ve dikey aralıklarla birleştiriyor. Her konum bir kez sayılıyor. Örtülü alan görünür alandan büyük olamıyor. Renk bilgisi yalnızca görünen parçalardan geliyor.

İki tahmin de [eski görünümlerle karşılaştırılıyor](src/FormMemory.cs). Çelişki veya belirsizlik varsa eşleşme önerilmiyor. İkisi de aynı görünümü desteklerse tek kez sayılıyor. Yine iki doğrulanmış karşılaşma, 0,1275’ten küçük uzaklık ve en yakın rakibe en az 0,035 fark gerekiyor. Model tahmin ettiği devamı öğrenmiyor.

**[Çapraz yönün katkısı](tests/FormDiagonalStudy.cs)**

Her satırda 1.024 yapay karşılaştırma var. Sütunlar birbirini dışlayan sonuçları sayıyor. Yeni katkı son sütunda.

| Örtülen görünüm | Doğrudan eşleşme | Satır veya sütundan gelen olasılık | Çaprazla eklenen olasılık |
|---|---:|---:|---:|
| [Önceki şekil dizisi](tests/FormBandChecks.cs) | 740 | 108 | 72 |
| Aynadaki şekil | 85 | 0 | 0 |
| Dalgalı bant | 815 | 55 | 61 |
| Aynadaki bant | 0 | 0 | 0 |
| Başka bir dış çizgi | 109 | 0 | 0 |
| Eğimi aynı, kıvrımı ters bant | 551 | 3 | 33 |

**Yöntemin bir sınırı var.** Son satırdaki 33 ek olasılık farklı siluetlere ait. Bu 33 siluet, üzerleri açıkken de ilk şekille eşleşiyordu. Bir dalgalı bant örtüldüğünde karşılaştırmaya yetecek veri kalmadı. [Bellek kontrolünde](tests/FormDiagonalChecks.cs) tahmini devam hesaba katıldığında ve çıkarıldığında kaydedilen veriler birebir aynıydı.

*The Alex Studies* kapsamındaki çalışmalar görünür bilgiyle çıkarımı ayırma fikrini verdi. [Afrika grisinde nesne sürekliliği araştırması](https://pubmed.ncbi.nlm.nih.gov/9090138/) gözden kaybolan nesnelerin takibini ele aldı. [Civcivlerle yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/8532500/) kısmen örtülü nesneler kullanıldı. Çapraz örnekleme bir model varsayımı. Bu karşılaştırmalar canlı oturumdan ayrı yürütüldü ve davranış seçimine sinyal göndermedi.

## Tek bir bağ değiştiğinde

Yapay örnekte yorgunluk azalırken stres artıyor. Değerlerin karelerini topladığımızda iki değişim birbirini dengeliyor. Bir ipucunun ardından eskiden büyük bir dengelenme oluyordu, şimdi küçük bir dengelenme oluyor. Model diğer ipuçlarına ilişkin beklentilerini koruyarak bu ilişkiyi yeniden öğrenebilir mi?

**Yalnız bir bağ değişti.** [Gözlemci](src/OpposedLoad.cs) yakın geçmişe bu ipucunda ortalama **%50,7**, diğer dört ipucunda **%0,34** ağırlık verdi. Değişen ipucunda ortalama karesel hata 0,14342’den 0,10452’ye düştü. Diğerlerinde 0,006051’den 0,006052’ye yükseldi. Modele hangi bağın ne zaman değiştiğini söylemedik.

[Karşılaştırmada](tests/OffsetSwitchStudy.cs) her koşul için 48 yapay dizi kullandık. Beş ipucu her grupta farklı sırayla geldi. 1.200 gözlemden sonra altı ihtiyacın dağılımını değiştirdik. Ardından 500 tahmini, her seferinde yeni sonucu öğrenmeden önce puanladık. İhtiyaçların kareleri toplamı üçte kaldı. Kanıt ağırlıkları 0,06 ile 0,22 arasındaydı. Ortalama karesel hata ne kadar küçükse tahmin o kadar iyi.

| Koşul | Önceki tahmin | Kısa geçmiş | Birlikte |
|---|---:|---:|---:|
| Bağlar sabit | 0,006121 | 0,006232 | 0,006122 |
| İlişkilerin sıralaması tersine döndü | 0,082953 | 0,041296 | 0,060274 |
| Tek ipucunun bağı değişti | 0,033525 | 0,019401 | 0,025744 |
| Sıralama yalnız bir grup için değişti | 0,009781 | 0,009947 | 0,009782 |
| İpuçları sonuçtan bağımsız | 0,103993 | 0,106211 | 0,104006 |

![Bağlar tersine dönünce beş grubun tamamında birleşik tahmin önceki tahminden daha az hata yaptı. Burada en düşük hata kısa geçmişte.](offset-switch.svg)

**Temkinli olmanın bedeli.** Kalıcı tersine dönüşte birleşik tahmin 48 dizinin tamamında önceki tahminden daha iyi sonuç verdi. Kısa geçmiş tek başına daha hızlı uyum sağladı. Ancak ipuçları sonuçtan bağımsızken hep kısa geçmişi kullanmak hatayı artırdı. Bu durumda 0,103430 ile en iyi sonucu ipuçlarını ayırmadan yapılan ortak tahmin verdi.

Her kanıt birimi kısa geçmişin %85’ini, uzun geçmişin %97’sini koruyor. Kısa hesaba, mevcut değişim payı için önceki tahmin değerinde bir gözlem ekleniyor. Son hatalardaki oransal azalmayı ölçüyoruz. Ardından kazançların aritmetik ortalamasını kareli ortalamalarına bölüp bu azalmayı elde ettiğimiz katsayıyla çarpıyoruz. Böylece tek tük büyük kazançların ağırlığı azalıyor. [Panel](src/CareReading.cs) bu ağırlığı ve geçmiş hataların kareli ortalamasını gösteriyor. [Bağımsız hesap](tests/OffsetSwitchChecks.cs) 546 tahmini 3 × 10⁻¹⁵’ten az farkla doğruladı. Bildirimleri yineleyip örneklemeyi 4 Hz’den 40 Hz’e çıkarmak toplam düzeltmeyi ve kayıtlı durumu değiştirmedi.

*The Alex Studies* çalışmalarında [Alex’in göreli büyüklüğü yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) düzeni değiştirme fikrini verdi. [Kea papağanlarında](https://pubmed.ncbi.nlm.nih.gov/34110523/) seçimlerle ödüller arasındaki bağın tersine dönmesi araştırıldı. [Maymun korteksinde](https://pubmed.ncbi.nlm.nih.gov/21317906/) geçmiş ödüllerin farklı zaman ölçeklerinde izlendiği ölçüldü. Buradaki oranlar model varsayımı. Oturum belleği simülasyondaki ihtiyaç değişimlerini tahmin ediyor. Hisler hakkında hüküm vermiyor ve davranışları yönetmiyor.

## Sıradaki ses

Bir ses üç frekans bandından geçerek yükseliyor. Bir başkası aynı bantları ters sırada geçiyor. Ortadaki bant yabancı olduğunda bile bu fark *sonraki* sesi tahmin etmeye yardım eder mi?

[Her koşul için 64 yapay dizide](tests/CallTransitionStudy.cs) ilk 64 çiftten sonra orta bandı değiştirdik. Bağlantı aynı kaldığında ilk yeni çiftte ortalama hata, sıraya öğrenilen ağırlığı verince **0,200**, girişin üç bölümünü ortalayınca **0,502** oldu. Sonraki sesin öncekinden bağımsız olduğu koşulda son 48 çiftin ortalamaları **0,499** ve **0,498** çıktı. Hata küçüldükçe tahmin gerçek tayfa yaklaşıyor. Sesli kareleri üç eşit bölüme ayırıp tahminle ölçüm arasındaki toplam değişim uzaklığını her bölümde hesaplıyor, sonra ortalamasını alıyoruz.

**Bağ tersine dönerse ne oluyor?** İlk iki grupta eski beklenti hatayı artırdı. Sırayı hesaba katan tahminin ortalama hatası ilk kez 17–24. çiftlerin oluşturduğu grupta daha düşük çıktı. Her nokta 512 tahminin ortalaması. Model her çiftten sonra öğrenmeyi sürdürüyor.

![Bağ tersine dönünce öğrenilen ağırlıkla hata 0,706’dan 0,262’ye iniyor. Sırayı ayırmayan hesap 0,50 civarında kalıyor.](call-transition.svg)

[Oturum belleği](src/CallTransition.cs) bir sonraki uygun tonlu ses için bölüm başına 12 bant kullanan iki tahmini karşılaştırıyor. Geçmiş hatalar her tahmine ne kadar ağırlık verileceğini belirliyor. Her çiftte eski kanıtın ağırlığının %95’i korunuyor. Cihaz saatine göre tahmin en geç sonraki ses başladığında hazır olmalı. Sekiz saniyeyi aşan ara veya görsel bağlam değişikliği diziyi kesiyor. [Kontrollerde](tests/CallTransitionChecks.cs) 63 tahmini tüm geçmişten bağımsız olarak yeniden hesapladık. [Gözlem paneli](src/CareReading.cs) son hataları en çok sekiz saniye gösterebiliyor. Bu devre ses kaydetmiyor ve davranış komutu vermiyor.

Sesleri karşılaştırma fikri [*The Alex Studies* kitabının 15. bölümünden](https://ereader.perlego.com/1/book/1812692/21) geldi. [Giret ve ekibi](https://pubmed.ncbi.nlm.nih.gov/21361465/) Afrika grisi seslerinin otomatik sınıflandırılmasını inceledi. [Cazala ve ekibi](https://pubmed.ncbi.nlm.nih.gov/31147525/) zebra ispinozlarında sinir hücrelerinin yerel hece sırasına duyarlılığını ölçtü. Süreler, bantlar ve ağırlıklar modelin sayısal varsayımları. Bu sonuçlar sesin kime ait olduğunu veya gerçek bir Afrika grisinin ne beklediğini göstermiyor.

## Aynı ipucu yeniden geldiğinde

Beş sesin sırayla geldiğini düşünelim. Birinin ardından yorgunluk azalırken stres sinyali sık sık artıyor. Toplam aynı kalabilir. Sesle sonuç arasındaki bağ zayıf olsa bile [gözlemci](src/OpposedLoad.cs) bu iki değişimin birbirini ne ölçüde dengeleyeceğini öğrenebilir mi?

**Ulaşılamayan eşik.** Her gözlemin ağırlığı 0,1 olsun. Eskiden her gözlem önceki birikimin %3’ünü siliyordu. Aynı ses yeniden gelmeden hemen önce o sese ait ağırlık 0,1 × 0,97⁴ / (1 − 0,97⁵) ≈ 0,63 değerini aşamıyordu. Gereken alt sınır 1. Artık [ağırlığı c olan bir gözlem](src/ReliefHistory.cs) geçmişin 0,97ᶜ kadarını koruyor. Yalnızca eşleşen ipucu yeni ağırlık kazanıyor. Değişim kapasitesi sabitken [ilk tahmin](tests/OpposedCreditChecks.cs) 326. gözlemde oluşuyor. Hataları karşılaştırmaya yetecek sayıda tahmin 651. gözlemde birikiyor.

**Bağlantı tersine dönerse ne olur?** Genel tahminin ve ipucuna özgü tahminin hata karelerini ayrıca 0,85ᶜ katsayısıyla izliyoruz. Son dönemde ipucunun hatası daha büyükse öğrendiği payı genel hatanın ipucu hatasına oranıyla çarpıp azaltıyoruz. Yalnızca sonuçtan önce yapılmış tahminleri hesaba katıyoruz.

![Bağlantı tersine döndükten sonra ipucunu hesaba katmak yüz gözlemlik üçüncü grupta yarar sağlamaya başlıyor.](opposed-credit.svg)

[Yapay verilerde](tests/OpposedCreditStudy.cs) hangi bileşenlerin değiştiğini çeşitlendirdik. Yüklerin kareleri toplamı hep üçtü. 32 ayrı dizinin her birinde 1.000 gözlemden sonraki 500 tahmini puanladık. Ağırlık 0,1 iken [önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/58ac054abf9fd229245ff84de09f81dce1412c26/jako-juli/jako/src/OpposedLoad.cs) bunların hiçbirini puanlayamamıştı. Tablodaki ortalama hata karesi küçüldükçe tahmin iyileşiyor.

| Bağlantı | Genel | İpucuyla |
|---|---:|---:|
| Sabit | 0,10479 | 0,00612 |
| Tersine dönen | 0,10464 | 0,10749 |
| İlişkisiz | 0,10454 | 0,10495 |

Tersine dönüşten sonraki 500 gözlemin tamamında ipucunu kullanmanın maliyeti hâlâ görülüyor. Yakın geçmişteki hataları hesaba katmayınca hata 0,11833’e çıktı. Ağırlık 0,2 iken eski sürüm değişime daha hızlı uyum sağlıyordu (0,02225 ve 0,06230). Aynı gözlemi 2, 10 ve 37 parçaya böldüğümüzde 594 karşılaştırmada dört temel tahminin farkı 5 × 10⁻¹⁴ değerinin altında kaldı. Aradaki ek tahminler hata geçmişini değiştirebilir.

*The Alex Studies* kapsamındaki [Alex’in karşılaştırmaları](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/), ilişkiyi koruyarak bileşenleri değiştirme fikrine kaynak oldu. [Maymunlarda yapılan ölçümler](https://pmc.ncbi.nlm.nih.gov/articles/PMC3079398/) geçmiş ödüllerin farklı zaman ölçeklerinde iz bıraktığını gösteriyor. İki katsayı da model varsayımı. Gözlemci simülasyondaki ihtiyaçların değişimini tahmin ediyor. Duygu tanısı koymuyor ve eylem seçimine katılmıyor. Canlı oturuma dokunmadık.

## Aynadaki iki şekle yeniden bakış

[C çiftindeki](#siluetin-yönü) iki şekil, önceki sekiz siluet ölçümünde aynı sonucu veriyordu. Sağ ve sol yarılar dengede. Sütunları bir artı bir eksi sayınca da fark çıkmıyor. Peki sütunların dağılımını **üst ve alt yarıda ayrı ayrı** karşılaştırırsak ne olur?

![C çiftindeki yansımaların ilkinde X değeri 0,25 ve Y değeri 0,75. İkincisinde X 0,75 ve Y 0,25. Yalnızca dolu kareler hesaba giriyor.](shape-bands.svg)

**X** için işaret her sütunda değişiyor ve alt yarıda tersine dönüyor. **Y** için her satırda değişiyor ve sağ yarıda tersine dönüyor. Yalnızca dolu alanı sayıyoruz. İlk X çiziminde iki kare artı, altı kare eksi. Sonuç ½ + (2 − 6)/16 = ¼. [Eklenen iki ölçümle](src/FormOutline.cs) çiftin arasındaki uzaklık sıfırdan 0,707’ye çıkıyor. Eşleşme sınırı hâlâ 0,255.

**[Yeni şekillerde sonuç](tests/FormBandChecks.cs)**

Yönleri seçerken [4 × 4 kataloğundan](tests/FormOutlineStudy.cs) yararlandık. Bu katalogda daha önce eşleşen 11.873 farklı siluet çifti artık birbirinden ayrılıyor. Dış sınırları değiştirmeden tek karenin çıkarıldığı 76.304 örnek de aslıyla eşleşmeye devam etti. Ayrı bir kontrolde 8 × 8 ızgarada her adımda komşu bir kare ekleyerek 1.024 yeni asimetrik şekil oluşturduk. Her karşılaştırmadan önce iki ayrı karşılaşma doğrulandı.

| Aslıyla eşleşenler | [Sekiz ölçüm](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7ecc33467e4a5c347231df4c6032abbd2efd7eca/jako-juli/jako/src/FormOutline.cs) | On ölçüm |
|---|---:|---:|
| Aynı şekil 32 pikselden 23 piksele küçültüldü | 1.024 | 1.024 |
| Sağ ve sol yer değiştirdi | 245 | 129 |
| Asıl şekil iki sütun genişliğinde bir şeridin arkasında | 750 | 740 |
| Yansıma aynı şeridin arkasında | 174 | 85 |
| Örtülü asıl şekil, olası eşleşmeler dahil | 860 | 848 |

Yeni ölçümler 116 yansımayı daha ayırt etti. Asıl şeklin bir kısmı örtüldüğünde ise on doğrudan eşleşme kayboldu. [Olası eşleşmeleri](#şeridin-arkasında) de sayınca daha önce karşılık bulunan on iki görünüm artık eşleşmedi. Yansıma aynı nesneyi gösterebilir. Bu sayılar görünüş farkına duyarlılığı ölçüyor.

[Eski anılar](src/FormMemory.cs) iki yeni değeri ancak yeni bir karşılaşma doğrulandığında ediniyor. Aynı görüntünün yeniden çizilmesi sayılmıyor. Eşzamanlı iki görünüm eski siluette uyuşup yeni ölçümlerde çelişirse yalnız ortak bilgi güncelleniyor. Şeridin arkasında varsayılan devam belleğe yazılmıyor. İki değer de görüntü veya nesne adı içermiyor.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) ve [Pepperberg’in Alex ile çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) yeni birleşimlerle karşılaştırma fikrine yön verdi. [Lohmann ve çalışma arkadaşları](https://pubmed.ncbi.nlm.nih.gov/3365942/) güvercinlerde yansıma ve yön ayrımını inceledi. Buradaki ölçümler teknik tasarım tercihlerimiz. Yapay sahnelerle çalıştık. Canlı oturuma ve hareket seçimine dokunmadık.

## Bir ses iki anıya eşit uzaklıkta

İki kuşun paylaştığı odadan bir ses geliyor. Bu ses, geçmişte öğrenilen iki örüntüye de aynı ölçüde benziyor. Bilgisayar sayıları yuvarladığı için bu iki anıdan biri fazladan güçlenebilir mi?

Özellikle eşitlik oluşturacak şekilde hazırladığımız **5.120 karşılaştırmanın 3.520’sinde** [önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/57899c38a4411bc28fd2ed9202813f3a72d3994a/jako-juli/jako/src/PeerRecognition.cs#L145-L185) bir ses izini güçlendirdi. Yeni hesapta 5.120 eşitliğin tamamında iki iz de değişmeden kaldı. Odada böyle bir eşitliğin ne sıklıkta yaşandığını bilmiyoruz.

![Çağrının bir bölümünde A dört banttan üçe daralıyor, B dört banttan altıya genişliyor. İkisinin de Q’ya uzaklığı 0,3125 oluyor.](call-shares.svg)

**[Bir iz neden fazladan güçleniyordu](src/PeerRecognition.cs#L145-L201)**

Her çağrı art arda gelen üç zaman dilimine ayrılıyor. Çizim bir dilimdeki on iki frekans bandının sekizini gösteriyor. A ve B başlangıçta eşit güçte dörder banttan oluşuyor. Sonraki karşılaşmanın güncellenen bellekteki payı dörtte bir. Yuvarlama sonrası üç bandın toplamı 255, altı bandın toplamı 252 ediyor. Kodları doğrudan karıştırınca altı bantlı ölçümün etkisi azalıyordu. Bu yüzden B, yeni duyulan Q’ya biraz daha yakın görünüyordu.

Jako artık **her bandın kendi zaman dilimindeki payını** öğreniyor. Karşılaştırırken de aynı ölçüyü kullanıyor. Eski ve yeni kodların toplamları sırasıyla `a` ve `b` ise yeni ölçüme `g` kadar pay vermek için kodları `g·a / ((1−g)·b + g·a)` oranında güncelliyoruz. Örnekte her iki izin Q ile örtüşme oranı 11/16 oluyor. Küçük uzaklık daha iyi eşleşme demek. Böylece mevcut eşitlik kuralı iki izi de olduğu gibi bırakabiliyor.

| Yapay karşılaştırma | Önce | Şimdi |
|---|---:|---:|
| [Eşitlikte](tests/CallMixStudy.cs) bir izin fazladan güçlendiği durumlar | 3.520 / 5.120 | 0 / 5.120 |
| Tek dilimde bir bant zayıflatıldığında yalnızca daha yakın izin bir kez güçlendiği durumlar | 30.720 / 30.720 | 30.720 / 30.720 |
| [Ziyaret ve ortam eşitken](tests/CallMixHistory.cs) ziyaret lehine 10⁻¹⁴ üzerinde fark çıkan durumlar | 440 / 1.280 | 0 / 1.280 |

Eski hesapta ziyaret lehine fark 0,00088’in altındaydı. Bir izin fazladan güçlenmesi ise sonraki karşılaşmalara taşınabiliyordu. Bantların konumunu, öğrenme sırasını ve izlerin bellekteki sırasını değiştirdik. Ayrı bir hesapta 32 gözlemden oluşan 512 yapay geçmişin her birini beş yeni ses örüntüsüyle karşılaştırdık. Doğrudan bant paylarını kullanan bağımsız hesaba göre en büyük uzaklık hatası 0,0005104’ten 3 × 10⁻¹⁶’nın altına indi. 45 saniyelik yeni ortam bilgisini 180 parçaya bölüp belleği yarı yolda yeniden açtığımızda da öğrenilen paylar korundu. Eski kayıtlar yeni kanıt gelene kadar olduğu gibi kalıyor.

[*The Alex Studies* kitabının 15. bölümü](https://ereader.perlego.com/1/book/1812692/21) ses karşılaştırmalarını incelememize yön verdi. [Giret ve çalışma arkadaşları](https://pubmed.ncbi.nlm.nih.gov/21361465/) Afrika grilerinin seslerini bilgisayarla sınıflandırdı. [Muhabbet kuşlarıyla yapılan deneyler](https://pubmed.ncbi.nlm.nih.gov/4075778/) frekans ve zaman ipuçlarını araştırdı. Üç zaman dilimi ve öğrenme ağırlıkları bizim model tercihlerimiz. Ses kaydı kullanmadık. Bu sonuçlar Jako’nun Juli’yi tanıdığını göstermiyor. Davranış kurallarına ve canlı oturuma dokunmadık.

## Belirleyici ipucu değişince

Modelde açlık susuzluktan baskınken aynı sesin ardından daha fazla rahatlama geliyordu. Peki ya sonra yorgunluk ve uyku ihtiyacı daha iyi ipucu verirse? Bu yapay örnekte **sonucu haber veren ihtiyaç çiftini** değiştirdik. Sinyali işleyen modele değişimin zamanını veya yeni çiftin hangisi olduğunu söylemedik.

![Değişimden sonraki altı grupta 32’şer tahmin var. Kanıt zayıfken yeşil çubuklar sonradan kısalıyor. Tam ağırlıkta önce kısalıp son dört grupta çok az uzuyor.](relief-switch.svg)

**[Değişim nasıl okunur?](tests/ReliefResidualChecks.cs)**

Mavi A [önceki tahmin](#zayıf-ipuçları-birikince). Yeşil B yakın geçmişteki hatalardan da yararlanabiliyor. Çubuklar ortalama karesel hatanın 1.000 ile çarpılmış değerini gösteriyor. Kısa çubuk daha düşük hata demek. Her grup 64 geçmişin her birinde 32 sonucu kapsıyor. Değişimden önceki karşılaşma sayısını 260 ile 380 arasında değiştirdik.

Ağırlık 0,1 iken ilk 32 tahminin ortalama hatası aynı kaldı. Son 32 tahminde hata 0,008095’ten 0,005126’ya düştü. Tam ağırlıkta yarar erken ortaya çıktı ve sonra kayboldu. 192 sonuç birlikte değerlendirildiğinde B, düşük ağırlıkta **64 dizinin 64’ünde**, tam ağırlıkta **64 dizinin 63’ünde** hatayı azalttı. Yalnızca 48 zayıf gözlemden sonra eski çift tekrar önem kazandığında iki hata virgülden sonra sekiz basamağa kadar aynıydı.

**[Aynı ipucunun anlamı tersine dönünce](tests/ReliefCreditChecks.cs)**

Önceki karşılaştırmayı 4791356 ve 9270441 başlangıç değerleriyle yeniden yaptık. Her satır 128 yapay geçmişin ortalaması. Her birinde önce 320 sonuç, ardından 192 tahmin var. İlişkinin tersine döndüğü satırların her birinde B, 128 dizinin tamamında ortalama karesel hatayı düşürdü. Tam ağırlıkta ilişki sabit kaldığında veya baştan ilişki olmadığında hata biraz yükseldi.

| İlişki | Önceki → sonraki ağırlık | A | B |
|---|---:|---:|---:|
| Tersine döndü | 0,1 → 0,1 | 0,012535 | 0,009583 |
| Tersine döndü | 0,1 → 1 | 0,006808 | 0,006081 |
| Tersine döndü | 1 → 0,1 | 0,012464 | 0,010010 |
| Tersine döndü | 1 → 1 | 0,007073 | 0,006205 |
| Sabit | 1 → 1 | 0,005260 | 0,005268 |
| İlişkisiz | 1 → 1 | 0,004130 | 0,004138 |

**[Yakın deneyimler nasıl ağırlık kazanıyor?](src/ReliefComposition.cs)**

Her duyu kanalı [altı ek katsayı](src/ReliefResidual.cs) tutuyor. Bunlar, ihtiyaç dağılımının toplam yük ve önceki rahatlamayla açıklanamayan kısmından öğreniyor. İki tahmin de sonuç görülmeden kesinleşiyor. Hızlı tahminin payı, önceki karşılaştırmalardaki hatayı ve bu payı artırmanın maliyetini birlikte en aza indirecek şekilde hesaplanıyor. Gürültüden kaynaklanan değişimleri sınırlamak için ön çalışmada maliyet katsayısını üç seçtik. Pay sıfıra kadar inebiliyor. [Panel](src/CareReading.cs) yalnızca gözlem amaçlı. Açık oturuma, kayıtlı belleğe ve kararlara dokunulmadı.

Sabit bir güncellemeyi 37 parçaya bölünce katsayılar arasındaki fark 7 × 10⁻¹⁵’in altında kaldı. Bağımsız sayısal hesapla yapılan 768 karşılaştırmada fark 7 × 10⁻⁹’u aşmadı. [Yeni bileşimlerde](tests/ReliefCompositionStudy.cs) doğru sıralama sayısı 192 çiftin 190’ında kaldı.

[Alex’in yeni çiftlerle yaptığı karşılaştırmalar](https://pubmed.ncbi.nlm.nih.gov/16812572/) aktarım çalışmasına esin verdi. [Güvercin araştırmasında](https://pubmed.ncbi.nlm.nih.gov/26886221/) pekiştirme koşullarının değiştiği zaman incelendi. [Maymunların beyin kabuğundaki ölçümlerde](https://www.nature.com/articles/nn.2752) geçmiş ödüllerin farklı zaman ölçeklerinde iz bıraktığı görüldü. Buradaki denklemler ve hızlar birer mühendislik tercihi. Bu çalışmalar Afrika grilerinin rahatlamayı nasıl yaşadığını göstermiyor.

## Zayıf ipuçları birikince

Aynı sesin ardından yalnızca belli bir ihtiyaç güçlüyken rahatlama görülebilir. Model çok sayıda zayıf ipucuyla bu ilişkiyi öğrenebilir mi? Eskiden her sonucun ağırlığı 0,1 olduğunda [altı ihtiyacın dağılımını karşılaştırmak](src/ReliefComposition.cs) için gereken eşiğe **hiçbir zaman ulaşılamıyordu**.

![Yatay eksen karşılaştırma sayısını, dikey eksen biriken ağırlığı gösteriyor. Eski eğri üçte ikiye yaklaşıyor. Yeni eğri 66 karşılaştırmada 4,386’ya ulaşıyor.](relief-credit.svg)

Doğrulanan her sonuç önceki karşılaştırmaların ağırlığını %15 azaltıyordu. Her defasında 0,1 eklenince toplamın üst sınırı 0,1 / 0,15 oluyordu. Bu da gereken 1’in altında kalıyordu. Şimdi 0,1 ağırlıklı on gözlem, eski kanıtı tam ağırlıklı tek gözlem kadar zayıflatıyor. Grafikteki kesintisiz dizide toplam ağırlık on karşılaştırmada 1’e ulaşıyor. Altı etkin gözlem koşulu da **66. karşılaştırmada** sağlanıyor. Bundan sonra bile dağılımın tahmine katkısı sıfır kalabilir.

**[Hangi durumda iyileşti, hangisinde zorlandı?](tests/ReliefCreditChecks.cs)**

İki ihtiyacın dağılımını ve toplam yükü değiştirdik. Her satır 64 yapay geçmişi kapsıyor. Her geçmişte 320 ilk sonucun ardından 192 tahmini, modeli güncellemeden önce tek tek değerlendirdik. Tablo 7842169 başlangıç değeriyle üretilen son 192 sonuçtaki ortalama karesel hatayı gösteriyor. [Önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/c300ab7544fd8e0ffc2c2cfbaa9161c03f2b8743/jako-juli/jako/src/ReliefComposition.cs) aynı gözlemleri aldı. Küçük değer daha iyi.

| Dağılımla ilişki | Önceki → sonraki ağırlık | Önceki sürüm | Yeni sürüm |
|---|---:|---:|---:|
| Sabit | 0,1 → 0,1 | 0,011618 | 0,004187 |
| Yok | 0,1 → 0,1 | 0,004105 | 0,003991 |
| Tersine döndü | 0,1 → 0,1 | 0,011625 | 0,012440 |
| Tersine döndü | 0,1 → 1 | 0,006203 | 0,006795 |
| Tersine döndü | 1 → 0,1 | 0,012131 | 0,012354 |

Eski kanıtı daha uzun süre korumak sabit ilişkide yarar sağladı. **İlişkinin tersine döndüğü üç durumda da hata arttı.** Ağırlık 0,1’de kaldığında dağılımın ortalama katkısı değişimden sonra %6,8’e indi. İlk 32 tahminde 0,018275 olan hata son 32 tahminde 0,011595’e düştü. Önceki [yeni bileşimler karşılaştırmasında](#aynı-yük-farklı-ihtiyaçlar) bu sürüm 192 çiftin 190’ını doğru sıraladı.

**[Bir deneyimin ağırlığı](src/ReliefHistory.cs)**

[Duyusal iz](src/SensoryCircuit.cs) bağlantıyı uyaranın belirginliğine ve zaman aralığına göre ağırlıklandırıyor. Gözlemin ağırlığı c, koruma katsayısı r ise geçmişin rᶜ kadarı korunuyor. Yeni katkı (1 − rᶜ) / (1 − r). İkinci moment için aynı hesap r² ile yapılıyor. Birim ağırlık başına modelin öğrenme hesabında 0,97, karşılaştırma hatalarında 0,85, başlangıç güveninden sapmada 0,98 katsayısı kullanılıyor. Bu değerler birer varsayım.

Aynı girdiyi 2, 10 veya 100 parçaya bölünce ilk tahmin için gereken toplam kanıt değişmedi. 219 karşılaştırmada dört temel tahmin arasındaki fark 3 × 10⁻¹⁵’in altında kaldı. Aradaki tahminler sonraki hata geçmişini etkileyebilir. Yinelenen görüntü kareleri yeni sonuç eklemiyor. [Bağımsız hesap](tests/ReliefCompositionChecks.cs) 436 tahmini 4 × 10⁻¹⁴’ten küçük farkla doğruladı. Bu oturum belleği yalnızca gözlem paneline bilgi veriyor.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) ve [Alex’in yeni çiftlerle yaptığı karşılaştırmalar](https://pubmed.ncbi.nlm.nih.gov/16812572/) yeni bileşimleri incelemeye, [güvercinlerde tersine öğrenme çalışması](https://pubmed.ncbi.nlm.nih.gov/32212774/) ise ilişki değiştikten sonraki hataları ölçmeye esin verdi. Afrika grilerinin rahatlamayı nasıl yaşadığı bu iki çalışmadan çıkarılamaz.

## Şeridin arkasında

Gri şeridin arkasında mavi bir kare var mı? Üç sahnenin renkli görüntüsü aynı. Alttaki çizimler görüntü boyunca derinliği gösteriyor. Küçük değerler daha yakın. B’de şeridi iki parçanın **arasından** görüyoruz. A ve C’de şerit önde. A’da tek kare, C’de iki ayrı parça olmasına rağmen görünen derinlikler ve yüzey grupları dahi aynı. [Karşılaştırma](tests/FormGapChecks.cs) bunu piksel piksel denetliyor.

![Üstte üç özdeş görünüm var. Altta 0,4 derinliğindeki şerit A’da karenin ortasını örtüyor, C’de boşluğun önünde duruyor. B’deki şerit 0,8 derinliğinde, mavi parçaların arkasında.](shape-gap.svg)

**Soru işareti hangi durumda çıkıyor?**

[Geometri hesabı](src/FormGap.cs) satır ve sütunlarda aynı yüzey grubuna ait iki görünür uç arıyor. Aradaki tüm pikseller aynı 3B engele ait olmalı ve derinlikleri her iki ucun derinliğinden de %1’den fazla düşük olmalı. Kesişimler bir kez sayılıyor. Tahmin görünen sınırların dışına taşamıyor ve ortaya çıkan alanın en fazla yarısını tamamlayabiliyor. Renk ve karşıtlık bütünüyle görünen parçalardan geliyor.

Doğrudan eşleşme, kararsızlık veya olası renk kayması varsa [bu karşılaştırma](src/FormMemory.cs) yapılmıyor. Siluetin iki ayrı karşılaşmada doğrulanmış olması, uzaklığın 0,1275’in altında kalması ve en yakın rakiple farkın en az 0,035 olması gerekiyor. Bunlar mühendislik tercihleri. [Panel](src/CareReading.cs) olasılıkları ayrı sayıyor. Yalnızca görünen parçalar yeni bellek izi oluşturabiliyor. Aynı sahneleri tahmini kapatarak yeniden işlediğimizde öğrenilen özellikler ve karşılaşma sayıları birebir aynı kaldı.

**[Geniş şeritle ikinci karşılaştırma](tests/FormOutlineStudy.cs)**

[Önceki karşılaştırmayı](#siluetin-yönü) bu kez eksik sütunlara daha yakın bir yüzey koyarak tekrarladık. Her satırda 1.024 yeni şekil var. Şekli aynalarken şeridi sabit tuttuk.

| Izgara | Doğrudan | Ek olasılık | Önceki kayıplardan şimdi olası görünen | Aynada doğrudan | Aynada olası |
|---|---:|---:|---:|---:|---:|
| 5 × 5 | 474 | 138 | — | 91 | 0 |
| 7 × 7 | 496 | 363 | 12 / 29 | 59 | 7 |
| 9 × 9 | 916 | 94 | 82 / 94 | 173 | 2 |

1.886 doğrudan eşleşme korundu. 595 ek olasılığın 94’ü, daha önce kaybolan 123 eşleşme arasındaydı. Aynadaki şekiller için çıkan dokuz ek önerinin tamamında yansıma zaten şerit yokken de tanıdık görünüyordu. C örneği güçlü bir ipucunun bile neden yanıltabileceğini gösteriyor.

[Pepperberg ve Nakayama’nın Griffin’le yaptığı çalışmada](https://www.ocf.berkeley.edu/~knakayama/wp-content/uploads/2019/03/186PepperbergNakayama.pdf#page=7) bir Afrika grisi, üç boyutlu nesnelerle öğrendiği şekil adlarını kısmen örtülü çizimlerde de kullandı. Burada derinliği ve gruplamayı grafik motoru sağlıyor. Model şekillere ad vermeden görünümleri karşılaştırıyor. Kamera görüntüsü tek başına bu derinlik ipucunu vermiyor. Açık oturuma ve karar mekanizmasına dokunulmadı.

## Siluetin yönü

A çiftinde renk, genişlik, yükseklik ve alan aynı. İki orta çizgiye olan ortalama uzaklıklar bile eşit. Önceki bellek, L’nin ayna görüntüsünü tanıdık sayıyordu. Artık iki görünüm ayrı ayrı öğrenilebiliyor.

![Üç siluet çifti. A, 0,559 uzaklıkta ayrılıyor. B’deki çentiğin yer değiştirmesi 0,250 ile 0,255 sınırının hemen altında kalıyor. C’de bütün ölçümler hâlâ aynı.](visible-shapes.svg)

**[Yüzeyden belleğe ne gidiyor?](src/FormOutline.cs)**

Sekiz sayı, görünen yüzeyin kendisini çevreleyen dikdörtgenin hangi kısımlarını doldurduğunu anlatıyor. Sol ile sağı, üst ile altı ve içteki çeyreklerle dıştakilerin farklı birleşimlerini karşılaştırıyoruz. Hesap, [renk karşıtlığı](src/FormContrast.cs) için ölçülen görünür alanları kullanıyor. Bir boşluktan renk bilgisi gelmiyor ama boşluk silueti değiştirebiliyor. Yeni şekil uzaklığı ile önceki uzaklıktan büyük olanı sayılıyor. Aynı dış hat içinde [renklerin kayması](src/FormOffsets.cs) farklı bir silueti açıklayamıyor.

**[Hangi görünümler hâlâ tanıdık?](tests/FormOutlineStudy.cs)**

4 × 4 kare alanın dört kenarına da ulaşan 7.943 bitişik şekli taradık. Eski şekil ölçümleri eşit olan 64.771 çiftin önceden tamamı eşleşiyordu. Şimdi **11.873** çift eşleşiyor. C’de olduğu gibi 59 çiftin yeni ölçümleri bile birbirinin aynısı. Ölçümleri geliştirirken bu örneklerden yararlandık. Başka bir konuma taşıyıp genişliği 12 pikselden 13 ve 20 piksele çıkardığımızda 7.943 özgün şeklin tümü yine eşleşti. Sınırları değişmeden tek karesi örtülen 76.304 görünümde de eşleşme korundu.

Sonra her satır için dikey bir şerit boyunca genişliği değişen 1.024 asimetrik şekil çizdik. Her sorgudan önce iki doğrulanmış karşılaşma vardı. Sayılar özgün şekille doğrudan eşleşen görünümleri gösteriyor.

| Yeni ızgara | Ayna görüntüsü, eski → yeni | Yeni boyut, yeni | Bir sütun örtülü, yeni | En çok iki sütun örtülü, eski → yeni |
|---|---:|---:|---:|---:|
| 5 × 5 | 1.024 → 247 | 1.024 | 1.024 | 474 → 474 |
| 7 × 7 | 1.024 → 266 | 1.024 | 1.024 | 525 → 496 |
| 9 × 9 | 1.024 → 278 | 1.024 | 1.024 | 1.010 → 916 |

Daha geniş örtüde eski eşleşmelerin 123’ünü kaybettik. Model, şeklin kendi boşluğuyla önüne giren bir engeli her zaman ayıramıyor. [Eski bir bellek izi](src/FormMemory.cs) bu sayıları ancak yeni bir doğrulanmış karşılaşmayla ediniyor. Aynı eski izle eşleşen iki siluet birbiriyle uyuşmuyorsa o güncellemede şekil bilgisi bekletiliyor. [Bağımsız alan hesabı](tests/FormOutlineChecks.cs) 1.536 ölçümün tamamıyla uyuştu. Bu izde maske, görüntü veya nesne adı saklanmıyor.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) ve [Pepperberg’in Alex ile yaptığı karşılaştırmalar](https://pubmed.ncbi.nlm.nih.gov/16812572/) rengi sabit tutup şekli değiştirmemize esin verdi. [Lohmann ve arkadaşları](https://pubmed.ncbi.nlm.nih.gov/3365942/) ayna görüntülerini ayırt etmeyi güvercinlerde inceledi. Izgara ve eşikler mühendislik tercihleri. Burada 3B bir yüzeyin görünümünün ne kadar tanıdık geldiğini ölçüyoruz. Bu sonuçlar nesnenin kimliğini veya yansıma kavramının öğrenildiğini kanıtlamıyor. Canlı oturuma ve hareket seçimine dokunulmadı.

## Öğrenilmiş bir bağ zayıfladığında

Diyelim ki bir sesin ardından özellikle susuzluk yüksekken bedensel yük hafifliyordu. Artık aynı ses susuzken de yorucu bir uçuştan sonra da pek bilgi vermiyorsa eski deneyim ne kadar ağırlık taşımalı? [Oturum belleği](src/ReliefComposition.cs), öğrendiği bağı silmeden altı ihtiyacın dağılımına bir sonraki tahminde daha az ağırlık verebiliyor.

**Tek bir beklenmedik sonuç.** Üç kopyada da yapay geçmiş ve beklenmedik sonuç aynıydı. Gözlemin ağırlığı 0,01, 0,5 ve 1 olduğunda ihtiyaç dağılımının **sonraki** tahmindeki payı sırasıyla 0,871, 0,579 ve 0,221 oldu. [Önceden yapılmış tahmin değişmedi](tests/ReliefCompositionChecks.cs).

**[Zaman içinde ne değişti](tests/ReliefCompositionStudy.cs)**

İlk 192 karşılaşmadan sonraki 128 karşılaşmanın ortalama karesel hatasını ölçtük. Her satır, başlangıç değeri olarak bu kez 3519741 kullanan 64 yapay diziyi kapsıyor. İlk sayısal sütun dağılımı hesaba katmıyor. İkincisi aynı gözlemlerde önceki ağırlığı kullanıyor. Küçük değer daha iyi.

| Rahatlamayla ilişki | Dağılım olmadan | Önceki | Yeni |
|---|---:|---:|---:|
| Sabit | 0,019699 | 0,006605 | 0,006433 |
| Dörtte bir güçte | 0,005774 | 0,005522 | 0,005367 |
| Kayboluyor | 0,004901 | 0,005162 | 0,005128 |
| 32 karşılaşma sonra geri geliyor | 0,016127 | 0,007734 | 0,007585 |
| Tersine dönüyor | 0,019848 | 0,012350 | 0,012369 |

Bağ kaybolduğunda yeni hesap 41 dizide öncekinden daha iyi sonuç verdi. Dağılımı hiç kullanmamak ortalamada hâlâ daha iyiydi. Bağ geri geldiğinde yeni hesap 49 dizide öncekini geçti. Bağ tersine döndüğünde ilk 16 karşılaşmanın hatası 0,023072’den 0,022772’ye indi ama 128 karşılaşmanın tamamında biraz yükseldi. [Yeni bileşimlerin ilk karşılaşmasında](#aynı-yük-farklı-ihtiyaçlar) doğru sıralama 192 çiftte 190’dan 189’a, ortalama karesel hata ise 0,000533’ten 0,000424’e indi.

**Ağırlık nasıl değişiyor?** Her duyu kanalı, sonuç belli olmadan önce yaptığı iki tahmini karşılaştırıyor. Hataların kareleri arasındaki farkı, önceki çiftlerdeki küçük hata karelerinin hareketli ortalamasının iki katına bölüyor. İlk çiftte ölçek olarak daha büyük hata karesini kullanıyor. Logaritmik olasılık oranındaki değişim en fazla gözlem ağırlığının dört katı. Her güncellemede değer, 1/8 başlangıç noktasına doğru %2 yaklaşıyor. Bu noktayı aşan kısmın kalan aralığa oranı, önceki pay ile tam düzeltmenin ortalamasını çarpıyor. Örnek sayısı ve uzaklık koşulları aynı. Bu sayılar ön denemelerde seçilen mühendislik değerleri. [Bağımsız hesap](tests/ReliefCompositionChecks.cs) 436 tahminde 5 × 10⁻¹⁴’ten az fark verdi.

[Pepperberg’in Alex ile çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) yeni bileşimleri ayrı incelememize esin verdi. [Güvercinlerde tersine öğrenme çalışması](https://pubmed.ncbi.nlm.nih.gov/32212774/) değişim sırasındaki hatalar için bir karşılaştırma sunuyor. İki çalışma da bu ağırlıkları Afrika grilerinde ölçmedi. Tahmin yalnızca gözlem paneline gidiyor. Açık oturuma ve hareket seçimine dokunulmadı.

## Aynı yük farklı ihtiyaçlar

Az suyla geçen sakin bir öğleden sonra ile yorucu bir uçuş, modelde aynı toplam yükü bırakabilir. İki durumda da aynı sesin ardından aynı rahatlamayı mı bekleriz? Yeni [oturum belleği](src/ReliefComposition.cs), toplamı oluşturan altı payın ek bilgi verip vermediğini öğreniyor. Bu bilgiye verdiği ağırlık sıfıra kadar inebiliyor.

**[İlk kez görülen birleşim](tests/ReliefCompositionStudy.cs)**

Altı ihtiyacın karelerini üç çiftte topladık. İlk 192 yapay karşılaşmada her seferinde yalnız bir çiftin içindeki eşit dağılım değişti. Sonra ilk kez iki çift birlikte değişti. Aynı geçmişin iki kopyasına toplamı ve önceki sonucu aynı kalan zıt dağılımlar verdik. İki tahmini de yeni sonuçlar görülmeden sabitledik.

Model **192 çiftin 190’ında** hangi sonucun daha büyük olacağını doğru sıraladı. 186 çiftte iki tahminin ortalama karesel hatası azaldı. Eski model her çiftte iki örneğe aynı değeri vermişti. Ortalama karesel hata 0,005760’tan 0,000533’e düştü. Tahminlere dokunmadan **sonuçların yerini değiştirince** hata 0,017635’e çıktı. Öğrenme örneklerinde rastgele gürültü vardı. İlk karşılaştırmada örnekleri üreten ilişkiyi yeni gürültü eklemeden kullandık.

**[İlişki değişirse](tests/ReliefCompositionStudy.cs)**

Her satırda 64 yeni dizi var. Her dizide 192 ilk karşılaşmayı 128 yeni karşılaşma izliyor. Sonraki karşılaşmalar boyunca öğrenme sürüyor. Kanıt yetmediğinde eski tahmine dönülen örnekler de hesaba dahil. Tabloda küçük ortalama karesel hata daha iyi.

| Sonraki karşılaşmalar | Önceki model | Tam düzeltme | Öğrenilen ağırlıkla |
|---|---:|---:|---:|
| İlişki sabit | 0,019927 | 0,005844 | 0,006843 |
| Yeni birleşimler | 0,015028 | 0,005679 | 0,006551 |
| İlişki tersine döndü | 0,019670 | 0,013679 | 0,012214 |
| İlişki kayboldu | 0,004969 | 0,007156 | 0,005181 |
| Başından beri bağımsız | 0,004902 | 0,005137 | 0,004901 |

İlişki tersine döndüğünde öğrenilen ağırlık ilk 16 karşılaşmada hatayı önceki modele göre 0,003696 artırdı. İlişki kaybolduğunda ise 64 dizinin yalnız 5’inde önceki modelden daha iyi sonuç verdi. O evrede dağılımın ortalama ağırlığı 0,059’a düştü.

**[Panel neyi karşılaştırıyor](src/CareReading.cs)**

[Rahatlama](src/ReliefHistory.cs), ihtiyaçların kareleri toplamındaki azalmanın hiperbolik tanjantı. Her duyum kanalı ayrı öğreniyor. Başlangıç yükünün ve önceki rahatlamanın doğrusal ve karesel etkileriyle ikisinin çarpımını ayırıyoruz. Kalan farkları 0,0001 ceza katsayısıyla düzenlileştirilmiş doğrusal regresyonla inceliyoruz. Paylar sabit olduğunda veya yalnızca toplam yükün karesel bir fonksiyonuyla belirlendiğinde ek karşılaştırma çıkmadı. Düzenlileştirilmiş uzaklığın karesi 25’i aştığında da karşılaştırma yapılmıyor.

Her uygun güncellemede önceki ağırlığın tahmin hesabında %97’si, hata karşılaştırmasında %85’i kalıyor. Altı etkin tahmin çiftinden sonra model sıfır ile bir arasında bir ağırlık seçiyor. Ortalama karesel hataya bir ceza ekleyip toplamı en aza indiriyor. Ceza, ağırlıkla temel hatanın çarpımının dört katının etkin örnek sayısına bölünmesiyle hesaplanıyor. Her iki tahmin de mümkün olan rahatlama aralığıyla sınırlı. Bu sayılar ön denemelere dayanan tasarım tercihleri. Panel, sonuçtan önce sabitlenen tahmini ve geçmiş hataların karelerinin ortalamasının karekökünü gösteriyor. [Bağımsız hesap](tests/ReliefCompositionChecks.cs) 437 tahminde 4 × 10⁻¹⁴’ten küçük fark verdi. [4 ve 40 Hz tekrarlarında](tests/ReliefHistoryChecks.cs) puanlar ve kalıcı kayıt aynı kaldı.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) ve [Pepperberg’in Alex’le çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) yeni birleşimleri sınamamıza esin verdi. [Pompilio ve Kacelnik](https://doi.org/10.1016/j.anbehav.2004.12.009) sığırcıklarda öğrenme sırasındaki açlığı inceledi. Bu çalışmalar modelin katsayılarını veya öznel bir rahatlama hissini doğrulamıyor. Karşılaştırma kararları etkilemiyor. Çalışan oturuma dokunulmadı.

## Köşeler renk değiştirince

[D çiftinde](colour-centres.svg) köşeler ve merkez, kalan bölümlerle renk değiştiriyor. Renklerin kapladığı alan, ağırlık merkezleri ve ikinci momentleri aynı kalıyor. Model artık doygun kırmızı ve mavide [iki deseni ayrı ayrı öğrenebiliyor](tests/FormSpreadChecks.cs).

**[Bu ayrımın sınırı](tests/FormContrastStudy.cs)**

Sekiz kırmızı ve sekiz mavi kareyle oluşturulabilen bütün 4 × 4 desenleri 8 × 8 pikselde çizdik. 12.870 desen, renk momentlerine göre 8.663 gruba ayrıldı. Her gruptaki farklı desen çiftlerini birer kez karşılaştırdık. Kontrol için her özgün deseni dört yönde birer piksel kaydırdık. Dış hat sabit kaldı, boşalan yerleri kenar rengi doldurdu.

| Yapay örnek | Önceki doğrudan eşleşmeler | Yerel karşıtlıkla |
|---|---:|---:|
| Momentleri eşit farklı desenler | 7.263 / 7.263 | 2.276 / 7.263 |
| Bir piksel kaydırılan özgün desen | 50.960 / 51.480 | 50.960 / 51.480 |
| Farklı renklerle D çifti | 4.096 / 4.096 | 2.288 / 4.096 |
| Renkleri yer değiştirip kaydırılan D | 4.096 / 4.096 | 3.390 / 4.096 |
| Renk tonu hafifçe değişen özgün D | 3.975 / 4.096 | 3.975 / 4.096 |
| Kaydırılan rastgele siyah beyaz desenler | 3.977 / 4.096 | 3.977 / 4.096 |

İlk kaydırma kontrolünde her iki sürüm de ayrıca 512 olası eşleşme buldu. Sekiz örnek eşleşmedi. Ağırlığı seçerken aynı desen kümesini kullandık. İlk denemede yerel farklara fazla ağırlık verdiğimiz için bu kontrolde yalnızca 40.608 doğrudan eşleşme kalmıştı. Bunlar geliştirme sırasında alınan sonuçlar. Her küçük bölmede iki rengin eşit yer kapladığı daha ince bir desen [modeli hâlâ yanıltıyor](tests/FormContrastChecks.cs).

**[Belleğe ne giriyor](src/FormContrast.cs)**

Her çeyreğin üst kısmındaki sağ ve sol renk farkını alt kısımdaki farkla karşılaştırıyoruz. Böylece yönü de gösteren on iki RGB değeri elde edip bunları sıfır ile bir arasında kodluyoruz. Üç kanalda ortak olan değişimi bir kez sayıyoruz. Uzaklığın karesine 0,05 ağırlık veriyoruz. Aynı fark iki ölçekte birden görünürse iki kez eklenmesin diye [büyük olan uzaklığı kullanıyoruz](src/FormSignal.cs). [İki bağımsız kayma tahmininin](src/FormOffsets.cs) de yerel karşıtlıkla uyuşması gerekiyor. Bağımsız alan hesabıyla karşılaştırılan 3.840 değerde fark 10⁻¹²’nin altında kaldı. Tek bir bölmenin bile yarısından azı görünüyorsa bu ölçümü kullanmıyoruz. [Eski bir bellek izi](src/FormMemory.cs) bu bilgiyi ancak yeni bir karşılaşma doğrulanırsa ediniyor. Bu izde görüntü veya kimlik etiketi saklanmıyor.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) ve [Pepperberg’in Alex’le yaptığı karşılaştırma çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) yeni çiftleri de incelememize esin verdi. [Cavoto ve Cook](https://pubmed.ncbi.nlm.nih.gov/11199512/) dört güvercinde küçük harflerden oluşan büyük harflerin algılanmasını inceledi. Izgara ve ağırlıklar mühendislik tercihi. Bu karşılaştırmalar Afrika grisinin görme eşiğini ölçmüyor ve aynılık kavramının öğrenildiğini göstermiyor. Canlı oturuma ve karar kurallarına dokunulmadı.

## Sıra artık işe yaramadığında

Diyelim ki bir tekrardan sonra simülasyondaki stres sık sık artıyor. Sonra bu ilişki kayboluyor. Model eski bağlantıya ne kadar güveniyor? Değişimden sonraki ilk 16 karşılaşmada yeni tahminin hatası **daha büyüktü**. İkinci dönemin tümüne bakınca 64 yapay dizinin **52’sinde** önceki yönteme göre hata azaldı. Bu koşulda en düşük ortalama hatayı hâlâ sırayı tamamen dışarıda bırakan hesap verdi.

Tekrar, iki karşılaşmada da aynı iç sinyalin baskın gelmesi demek. Bu sinyal ses örüntüsü ya da sözcük yeniliği olabilir. [Önceki hesap](src/StressTransferHistory.cs), tam o zaman aralığında yeterli kanıt yoksa benzer sürelerden yararlanıyor. Şimdi bu tahminin sırayı dışarıda bırakan tahminden ne kadar ayrıldığını ve bu ayrımın geçmişte ne kadar işe yaradığını ölçüyoruz. [Çarpan](src/StressOrderScale.cs) sıfıra düşebiliyor, 1,25’e kadar çıkabiliyor. Düzeltmenin yönünü tersine çeviremiyor. İlişki kaybolduğunda yeterli kanıt bulunan 11.463 karşılaştırmanın 6.356’sında çarpan sıfırdı. Model, oturum boyunca ağırlığı giderek azalan özetler tutuyor. Çarpanın sıfıra düşmesi eski bağlantıyı silmiyor.

**[Deneyimle ne değişiyor](src/StressOrder.cs)**

Her duyu kanalı ve şiddet aralığı için hangi sinyalin baskın olduğuna göre iki ayrı geçmiş tutuluyor. Baskın sinyalin kendi geçmişinde en az altı etkin örnek ve ölçülebilir bir düzeltme gerekiyor. Ancak o zaman öteki sinyalin geçmişi de dörtte bir ağırlıkla hesaba katılıyor. Her doğrulanmış çiftte önceki ağırlığın %97’si korunuyor. Hesap, tahmin hatasının karesini küçültürken çarpanın büyümesini de sınırlıyor. Çarpanın karesine uygulanan ceza katsayısı, geçmişteki ağırlıklı hata kareleri toplamının etkin örnek sayısına bölümünün dörtte biri. Bu değerleri ön karşılaştırmalarla seçtik. İki geçmişi eşit ağırlıkla kullanmak, ilişki yalnızca sözcük yeniliği baskınken kaybolduğunda hatayı artırmıştı.

[Panel](src/CareReading.cs), dördüncü ölçümden beşinciye kadar olan değişim için ikinci ölçümde sabitlenen tek bir tahmin gösteriyor. Üç hata değeri de aynı sinyalin baskın olduğu geçmiş örnekler üzerinden hesaplanan ortalama kare hatalarının karekökü. O anki sonuç bunlara katılmıyor. [Bağımsız hesap](tests/StressOrderScaleChecks.cs) 686 tahmini ve 657 üçlü karşılaştırmayı 3 × 10⁻¹⁵’ten küçük farkla doğruladı. Bu tahmin stresi veya davranışı yönetmiyor.

**[Yeni yapay diziler](tests/StressOrderScaleStudy.cs)**

Her dizide önce 384, ardından 192 karşılaşma vardı. Başlangıçta artış olasılığı tekrarda 0,8, baskın sinyal değişince 0,2 idi. İlişki kaybolunca ikisi de 0,5 oldu. Her satır, yeni hesabın kullanılamadığı durumlar dahil ikinci dönemdeki 12.288 tahminin tümünü içeriyor. Değerler 10⁻⁸ biriminde ortalama karesel hata. Küçük değer daha iyi.

| Sonraki karşılaşmalar | Sıra hariç | Önceki | Düzeltilmiş | Hatası düşen dizi (64 üzerinden) |
|---|---:|---:|---:|---:|
| İlişki aynı kaldı | 5,408 | 3,976 | 3,925 | 52 |
| İlişki tersine döndü | 5,418 | 4,785 | 4,721 | 59 |
| İlişki kayboldu | 5,425 | 5,554 | 5,509 | 52 |
| Baştan beri ilişkisiz | 5,421 | 5,453 | 5,436 | 44 |
| 20 sn ve üstünde yön ters | 5,405 | 4,507 | 4,446 | 54 |
| Sözcük yeniliği baskınken kayboldu | 5,415 | 4,754 | 4,744 | 37 |
| Ses örüntüsü baskınken kayboldu | 5,417 | 4,776 | 4,765 | 35 |
| Çift saniyelerden tek saniyelere geçiş | 5,408 | 3,749 | 3,751 | 28 |
| Aynı geçiş ve tersine dönüş | 5,418 | 4,820 | 4,745 | 61 |

İlişki sabitken çift saniyelerden tek saniyelere geçişte toplam hata biraz yükseldi. Yalnızca her yeni aralığın ilk karşılaşmasına bakınca 768 tahminde hata 3,880’den 3,849’a düştü. Sürenin veya o süredeki şiddetin sırayı tek başına belirlediği iki kontrolde de çarpan devreye girmedi.

[Alex’in göreli büyüklüğü yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) daha önce karşılaşılmamış süreleri incelememize esin verdi. [Başka iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29656091/) tersine öğrenme incelendi. [Afrika grisi verileri](https://pubmed.ncbi.nlm.nih.gov/27672512/) hormon metabolitleriyle ilgili. Buradaki işitsel ilişkiler ve katsayılar simülasyon varsayımları.

## Ortadaki şerit

Her sütuna yukarıdan aşağıya bak. Her karenin yarısı sarı. Şerit ikiye ayrılsa bile sarının ağırlık merkezi aynı yerde kalıyor. Önceki görsel bellek A–C sütunlarındaki renkleri yer değiştirmiş örneklerin hepsini tanıdık saydı. Yeni hesapta **6.144 örneğin 600’ü** hâlâ tanıdık geldi.

![Alt sırada renkler yer değiştiriyor. A ve B’de orta şerit kenarlara geçiyor, C’de çapraz yön değişiyor. D’de köşeler ve merkez diğer alanlarla renk değiştiriyor.](colour-centres.svg)

**[Yapay desenlerle karşılaştırma](tests/FormSpreadChecks.cs)**

Her denemede 8 × 8 piksellik bir yüzeyle iki ayrı karşılaşmanın ardından belleğe bir görüntü daha sunuldu. Her satırda 2.048 yeni renk çifti kullanıldı. Çizim desenlerin yerleşimini gösteriyor. Son sütunda yerleşim korundu, kırmızı ile mavi zıt yönlerde dörder basamak değişti. Bu kontrolde iki sürümün eşleşme sayıları aynı kaldı.

| Düzen | Renkler yer değiştirince önce | Renkler yer değiştirince şimdi | Aynı desen, hafif renk kayması |
|---|---:|---:|---:|
| A · sol ve sağ | 2.048 | 176 | 1.996 |
| B · üst ve alt | 2.048 | 176 | 1.981 |
| C · çaprazlar | 2.048 | 248 | 1.973 |

Renklerin yer değiştirdiği örneklerin hiçbiri olası konum kayması olarak işaretlenmedi. **D bu aşamada modeli yanıltıyordu.** Doygun kırmızı ve mavide bile her satır ve sütunda iki renk eşit yer kaplıyor. Desen her iki eksende simetrik olduğundan üç yeni ölçüm de sıfırlanıyor. Bu bilgiler tek başına iki görünümü ayırmaya yetmiyor. [Yerel karşıtlık](#köşeler-renk-değiştirince) her çeyreğin içinden ek bilgi sağlıyor.

[Yeni ölçüm](src/FormSpread.cs) görünen piksellerde 13 renk sinyalinin x², y² ve xy ile birlikte nasıl değiştiğini hesaplıyor. Koordinatlar −1 ile 1 arasında. İki uzaklığın büyüğü kullanılıyor. Kenarlara daha duyarlı olan yeni ölçümün genliği yarıya indiriliyor. [İki kayma tahmini](src/FormOffsets.cs) hâlâ renk oranlarından ve konumlarından geliyor. İkisinin de dağılımla uyuşması gerekiyor. Düzensiz yüzeylerde 39.936 değişim [doğrudan yeniden hesaplandığında](tests/FormOffsetChecks.cs) fark 10⁻¹²’nin altında kaldı. [Eski bellek izlerine](src/FormMemory.cs) 39 sayı ancak doğrulanmış yeni bir karşılaşmada ekleniyor. Bu izde görüntü ya da eylem saklanmıyor.

[Alex’in karşılaştırmaları](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) renk, şekil ve malzemeyle ilgiliydi. [Yön seçiciliği ölçümleri](https://pubmed.ncbi.nlm.nih.gov/20463233/) başka bir türe, güvercinlere ait. Formüller ve ağırlıklar mühendislik tercihleri. Sayılar ayrı bir yazılım çalışmasından geldi. Açık oturumdaki kuşlara uyaran verilmedi.

## Tekrarın anlamı değişince

Önce aynı işitsel sinyalin yeniden baskın olması çoğunlukla simülasyondaki stresin artışından önce geliyordu. Sonra artışı diğer sinyalin öne geçmesi haber verdi. Bu değişimden sonra son doğrulanmış sonuçları da hesaba katmak **40 yeni denemenin tamamında** ortalama karesel hatayı düşürdü. İlişki tersine dönmeden ortadan kalktığında ise hata ortalaması biraz yükseldi.

**[Deneyimle ne değişiyor](src/StressTransferHistory.cs)**

İki girdi, ses örüntüsü ve sözcük yeniliği. Tekrar, aynı girdinin iki kez üst üste daha güçlü olması demek. [Önceki süre karşılaştırması](src/StressOrderTransfer.cs) iki sinyalin tepe değerlerini hesaba katarak tekrarın veya değişimin ne kadar beklenmedik olduğunu tahmin ediyor. Eski sonuçlar birbirini götürse bile bu farkı artık koruyoruz. Farkın, önceki sinyali dışarıda bırakan tahminin hatasıyla birlikte nasıl değiştiğini ölçüyoruz. İlişki iki yönde de gelişebiliyor. Tam olarak aynı süreye ait yeterli veri varsa öncelik yine onda.

Yakın geçmiş hesabı her uygun karşılaştırmada eski ağırlığın %80’ini koruyor. Tekrarın ve değişimin görülmesi, ölçümlerin farklılık göstermesi ve en az altı etkin örnek gerekiyor. Eğimi kararlı tutmak için sapmaların kareleri toplamına 0,25 ekliyoruz. İkinci hesap ağırlığın %97’sini koruyor ve eşleşen tahminlerin hatalarından yakın geçmişe ne kadar pay vereceğini öğreniyor. Düzenleme terimi, önceki tahminin geçmiş ortalama karesel hatasının altı katı. Bunlar mühendislik tercihleri. [Panel](src/CareReading.cs) bu payı ve aynı örneklerdeki iki geçmiş hatayı gösteriyor. Dördüncü ölçümden beşinciye değişimin tahmini ikinci ölçümde sabitleniyor. Bu tahmin stresi, dikkati veya davranışı yönetmiyor.

**[Yeni yapay diziler](tests/StressTransferHistoryStudy.cs)**

Birkaç ağırlıklandırma yöntemini karşılaştırdıktan sonra tablo için yeni rastgele diziler kullandık. Her koşulda 40 deneme yaptık. Her denemede 384 ilk karşılaşmayı 192 yeni karşılaşma izledi. Tablonun her satırında sonraki 7.680 tahminin tamamı var. Kanıt yetersizse eski tahmin korundu. Ortalama karesel hatalar 10⁻⁸ biriminde. Aralıklar 8 ile 32 saniye arasındaydı. İlk koşulda artış olasılığı tekrardan sonra 0,8, baskın sinyal değişince 0,2 idi.

| Sonraki karşılaşmalar | Önceki hesap | Yakın geçmişle |
|---|---:|---:|
| İlişki aynı kaldı | 3,918 | 3,881 |
| İlişki tersine döndü | 5,467 | 4,727 |
| Hem yön değişti hem çift saniyelerden tek saniyelere geçildi | 5,657 | 4,753 |
| İlişki ortadan kalktı | 5,506 | 5,507 |
| İlişkinin yönü 20 saniye ve üzerindeki aralıklarda farklı | 4,486 | 4,493 |
| Sonuçlar baştan beri bağımsızdı | 5,407 | 5,409 |

Yalnızca her tek sayılı aralıkla ilk karşılaşmaya bakınca yön değişiminde hata 7,970’ten 7,451’e indi ve yüksek kaldı. İlişki sabitken aynı 480 ilk karşılaşmada hata 3,782’den 3,801’e çıktı. [Bağımsız hesap](tests/StressTransferHistoryChecks.cs) 428’i karşılaştırılabilir olan 442 tahmini 6 × 10⁻¹²’den küçük farkla yeniden üretti.

[Alex’in göreli büyüklüğü yeni örneklere aktarması](https://pubmed.ncbi.nlm.nih.gov/1935007/) denemelere esin verdi. [Başka iki papağan türünde tersine öğrenme](https://pubmed.ncbi.nlm.nih.gov/29656091/) renk seçimiyle incelendi. [Afrika grisindeki stres araştırması](https://pubmed.ncbi.nlm.nih.gov/27672512/) hormonların parçalanma ürünlerini ölçtü. Bu çalışmaların hiçbiri Afrika grisinde tekrarlanan seslerle stres arasında bir bağ kurmuyor.

## Son çizgi kaybolunca

[Önceki karşılaştırmada](#bir-çizgi-öbür-tarafa-geçince) çizgiler sabit bir karenin içinde bir piksel kayınca 4.096 doğrudan eşleşmenin 888’i kayboldu. Farkı aynı renklerin yer değiştirmesi açıklayabilir mi? [FormOffsets](src/FormOffsets.cs), boşlukların çevresi dahil, görünen yüzeyin kenarlarındaki renklerin ölçüme katkısını hesaplıyor. Renklerin yukarı, aşağı, sağa veya sola en fazla bir piksel kaymasının etkisini tahmin ediyor. Yeni açılan yerde görünen kenar rengini koruyor. Örtünün arkasından renk almıyor.

**Aynı görünüm için iki kontrol.** Renk ortalamaları ve renklerin yüzeydeki dağılımı ayrı ayrı bir kayma miktarı veriyor. Her tahmin diğer ölçüm grubundaki hatayı azaltmalı. [Biçim belleği](src/FormMemory.cs) bu hesabı yalnızca doğrudan eşleşme sınırının dışında yapıyor. Kalan uzaklığın 0,19125’ten küçük olması, ikinci adayla en az 0,035 fark bulunması ve renklerin konumunu içeren iki eski karşılaşma gerekiyor. Birbirine çok yakın adaylar belirsiz kalıyor. [Gözlem paneli](src/CareReading.cs) olası eşleşmeleri ayrı sayıyor. Olasılık, karşılaşma sayısını veya kayıtlı görünümü değiştirmiyor. Yeni görünüm kendi karşılaşmalarıyla öğrenilebiliyor.

**[İki ayrı çizgi grubu](tests/FormOffsetStudy.cs).** Her satırda iki renk paleti, dört olası yön ve değişken ayırma çizgisiyle üretilen 2.048 yapay kare var. Renk değişimi kırmızı ve maviyi ters yönlerde dört basamak oynatıyor. Son çizginin ilk genişliği, kaymadan sonra bir parçasının görünür kalıp kalmayacağını belirliyor.

| Bir piksel kayınca | Doğrudan | Olası | Belirsiz |
|---|---:|---:|---:|
| Çizginin bir pikseli kaldı | 2.030 | 18 | 0 |
| Bir piksel kaldı, renk de değişti | 1.752 | 248 | 48 |
| Çizgi kayboldu | 1.776 | 2 | 270 |
| Çizgi kayboldu, renk de değişti | 1.234 | 8 | 806 |

[19.968 katsayıyı pikselleri tek tek kaydırarak yeniden hesapladığımızda](tests/FormOffsetChecks.cs) en büyük mutlak fark 7 × 10⁻¹⁶’nın altında kaldı. [Önceki dizide](tests/GradedFormStudy.cs) kaçan 888 kaymanın tamamı olası eşleşme verdi. Sırayı ters çevirince veya tüm renkleri değiştirince ek eşleşme çıkmadı. Kayma olmadan tek çizginin rengini değiştirmek bir olası eşleşme üretti. Benzerlik tek başına hareketi veya nesnenin kimliğini kanıtlamıyor.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) renk ve şekli ayrı incelememize esin verdi. [Dört güvercinle yapılan çizim çalışması](https://pubmed.ncbi.nlm.nih.gov/9438964/) parçaların yerini değiştirmekle parçaları çıkarmayı ayrı incelemek için karşılaştırma sağlıyor. Kayma hesabı ve eşikler mühendislik varsayımları. Denetimler açık oturumdan ayrı yürütüldü. Eylem seçimi değişmedi.

## Bir çizgi öbür tarafa geçince

Gri bir yüzeyin üç RGB değeri de 127’den 128’e çıktı. [Önceki renk hesabı](src/Flock.cs) bütün pikselleri başka bir gruba taşıdı. Öte yandan dört çizginin sırası ters çevrildiğinde renk dağılımı hiç değişmiyordu. [Yeni biçim belleğinde](src/FormMemory.cs) komşu renkler aynı kanala katkıda bulunabiliyor. Her görünümde renklerin nerede yoğunlaştığına dair kaba bir iz de kalıyor.

**[Yüzeyden belleğe](src/EyeSurfaces.cs).** Görünen pikseller örtüşen parlaklık ve renk tonu kanallarına katkı veriyor. Renk çemberi kırmızıda birleşiyor. En yüksek ve en düşük RGB değeri arasındaki fark 16,5 ile 40,5 basamak arasında büyüdükçe ağırlık parlaklıktan renk tonuna kayıyor. İki eksenin merkezini yüzeyin görünen kısmına göre hesaplıyoruz. [Ek iz](src/FormSignal.cs), on kanal ortalaması ile bu kanalların ve üç RGB bileşeninin yatay ve dikey dağılımını özetleyen 26 sayı tutuyor. Fotoğraf saklamıyor. Eski kayıtlar okunabiliyor. Kayıtlı bir biçim bu izi ancak yeni bir doğrulanmış karşılaşmayla ediniyor. Aynı görüntünün yeniden çizilmesi ziyaret sayısını artırmıyor.

**[İki ziyaretten sonraki ilk bakış](tests/GradedFormStudy.cs).** İki model de eşit genişlikte dört çizgisi olan aynı kareyi öğrendi. Tablo, 4.096 yapay renk paletiyle yaptığımız ikinci çalışmada bir sonraki görünümün kaç kez tanıdık geldiğini gösteriyor. Renk kaymasında kırmızı belirtilen basamak kadar artarken mavi aynı miktarda azalıyor veya tersi oluyor.

| Karedeki değişim | Önceki | Renk ve konum birlikte |
|---|---:|---:|
| 4 basamak renk kayması | 2.129 | 4.057 |
| 8 basamak renk kayması | 1.169 | 2.363 |
| Bir çizginin rengini değiştirme | 414 | 363 |
| Dört rengi de değiştirme | 7 | 0 |
| Çizgi sırasını ters çevirme | 4.096 | 31 |
| Sekiz sütun içinde çizgileri bir piksel kaydırma | 4.096 | 3.208 |
| Dış hattı geniş bir dikdörtgene dönüştürme | 0 | 0 |

**Sınırı nerede?** Bir piksellik kayma son çizginin bir bölümünü örttü ve ilk çizgiyi genişletti. Yeni hesap bu durumda 888 eşleşmeyi kaybetti. Bir görünümün tanıdık gelmesi, dönen bir nesnenin aynı nesne olduğunu tek başına kanıtlamıyor.

[Yerel ve paylaşılan 120 üç boyutlu karşılaştırmada](tests/GradedFormChecks.cs) renk sınırını tek basamakla geçmek eski bellekte 120 görünümün tümünü ayırdı. Yeni bellekte hiçbirini ayırmadı. Ayrı hesaplarla 8.192 rengi ve kısmen örtülü yüzeylerde 6.656 konum katsayısını kontrol ettik. Girdiler yapaydı. Bu değişiklik uçuşa, dikkat seçimine ve seslenmeye müdahale etmiyor.

[Afrika grisi Alex’in renk, biçim ve malzeme karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) ayrı kontroller için fikir verdi. [Tavuklarla yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/25609782/) farklı aydınlatmalarda renk ayırt etme eşikleri ölçüldü. RGB aralıkları ve konum ağırlıkları mühendislik varsayımları. Ekran morötesi ışık ölçümü sağlamıyor.

## Sesler arasındaki süre değişince

İki ses uyarısı arasında on saniye var. Daha önce dokuz ya da on bir saniye arayla gelen uyarılar ne anlatabilir? Aralıklar 8 ile 32 saniye arasında değiştiğinde [önceki karşılaştırmada](#önce-hangi-sinyal-baskındı) aynı süre için **5.120 tahminin hiçbirinde** yeterli örnek yoktu. [Yeni gözlemci](src/StressOrderTransfer.cs) bunların 4.779’unda başka sürelerdeki karşılaştırmalardan yararlanabildi. Burada tekrar, iki seferde de aynı sinyalin baskın olması demek. Ses örüntüsü ya da sözcük yeniliği öne çıkabiliyor. İki farklı sözcük de tekrar sayılabilir.

Gözlemci tekrar ve değişimleri **her süre için ayrı ayrı** karşılaştırıyor. Önce iki sinyal gücünün, karelerinin ve çarpımlarının etkisini ayırıyor. Aynı güç on saniyede tekrara, on bir saniyede değişime işaret edebilir. Sırayı tek başına sürenin, gücün veya ikisinin birlikte belirlediği üç kontrolde de aktarım yapılmadı. Aynı süreye ait tahmin varsa öncelik onda. O sürede çok sayıda örneğin hepsi tek yönlüyse aktarım yine yapılmıyor.

Seyrek karşılaşılan bir süre için aktarım hesabı o sürenin kendi örneklerini dışarıda bırakıyor. İki ayrı tahminde komşu sürelerin ağırlığı, uzun sürenin kısaya oranı sırasıyla √2 ve 2’ye yaklaştıkça sıfıra düşüyor. Güçler sırayı ne kadar iyi açıklıyorsa karşılaştırma o kadar az ağırlık alıyor. İki tarafta da en az altı etkin örnek ve bir birim ağırlık gerekiyor. Önceki hatalar, iki tahminin ve ilk hesabın ağırlıklarını belirliyor. Dördüncü ölçümden beşinciye stres değişimi tahmini ikinci ölçümde sabitleniyor. Öğrenme ancak sonuç doğrulanınca gerçekleşiyor. [Panel](src/CareReading.cs) aktarım kullanılan tahminleri işaretliyor. Bunlar stresi ve davranış seçimini etkilemiyor.

**[Yapay diziler](tests/StressOrderTransferStudy.cs).** 32 koşunun her birinde 320 başlangıç örneğinin ardından 160 örnek boyunca öğrenme sürdü. Aksi belirtilmedikçe artış olasılığı tekrarda 0,8 ve değişimde 0,2 idi. Tabloda ilk tahminin korunduğu durumlar da dahil olmak üzere 10⁻⁸ biriminde ortalama karesel hata var.

| Sonraki örnekler | Sayı | Önceki | Aktarımla |
|---|---:|---:|---:|
| 8 ile 32 saniye arasında değişen süreler | 5.120 | 5,368 | 3,945 |
| İlişki 20 saniyeden itibaren tersine dönüyor | 5.120 | 5,393 | 4,525 |
| İlişki ortadan kalkıyor | 5.120 | 5,370 | 5,477 |
| Çift saniyelerden sonra her tek süreyle ilk karşılaşma | 384 | 5,314 | 3,694 |
| Aynı ilk karşılaşmalarda ilişki tersine dönüyor | 384 | 5,381 | 7,332 |

384 ilk karşılaşmanın 380’inde aktarım için yeterli veri vardı. Başlangıçta yalnız 8 ve 32 saniye kullanıldığında ise önceki aktarım hataları henüz birikmemişti. 9 ve 33 saniye için ilk tahminler değişmedi. [483 tahmini tek tek gözlemlerden yeniden hesapladığımızda](tests/StressOrderTransferChecks.cs) her iki düzeltmede de fark 9 × 10⁻¹⁶’nın altında kaldı.

Yeni örneklere geçme fikri [Alex’in göreli büyüklük çalışmasından](https://pubmed.ncbi.nlm.nih.gov/1935007/) geldi. [Bir ritim çalışmasında zebra ispinozları](https://pubmed.ncbi.nlm.nih.gov/25725348/) tempo değişince öğrendiklerini genelleyemedi. [Afrika grilerinde](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıdaki kortikosteron metabolitleri ölçüldü. Buradaki süreler, ağırlıklar ve stres ölçeği model varsayımları. Hatalar, tanıdık bir ilişkinin gözlemciyi nasıl yanıltabildiğini gösteriyor.

## Önce hangi sinyal baskındı

İkinci beden ölçümünde ses örüntüsü ya da sözcük yeniliği daha güçlü bir sinyal veriyor. Bir önceki ölçüm dizisinde hangisinin baskın olduğunu bilmek işe yarıyor mu? Yapay örneklerde ilişki tersine döndüğünde önceki yönteme göre ortalama kare hata ilk 16 tahminde 3,458 × 10⁻⁸ arttı, son 16 tahminde 1,270 × 10⁻⁸ azaldı. 160 tahminin ortalamasına bakınca **32 denemenin 28’inde** hata azaldı. İlişki tamamen kaybolduğunda geçmişi hesaba katmak 32 denemenin tamamında hatayı artırdı.

**[Gözlemci ne öğreniyor?](src/StressOrder.cs)** Aynı duyu kanalında art arda doğrulanan beşer ölçümlük iki diziye bakıyoruz. Her iki tepe değeri de 0,05 genişliğinde aynı aralıkta olmalı. İkinci ölçümler arasında aynı süre geçmişse ve şu an baskın olan sinyal aynıysa tekrar ile geçişi karşılaştırıyoruz. Aynı sinir yolu baskın kaldığında iki ayrı sözcük de tekrar sayılabilir. [Panel](src/CareReading.cs) iki sinyali, aradan geçen saniyeyi, 4. ölçümden 5. ölçüme beklenen stres değişimini ve aynı örneklerdeki geçmiş hataları gösterebiliyor. Bu hesapta ses kaydı veya sözcük kimliği tutulmuyor. Tahminler stresi ve kararları değiştirmiyor.

Her çiftin ağırlığı, iki gözlemin ağırlıklarının çarpımı. Gözlemci [önceki tahminin](src/StressStrength.cs) hatalarından öğreniyor. İki sinyal gücünün, karelerinin ve çarpımlarının etkisini hem hatadan hem tekrar göstergesinden ayırıyor. Tekrar ve geçiş için ayrı ayrı en az altı etkin örnek ve bir birim ağırlık gerekiyor. Uzun bellek on uygun çiftte, kısa bellek bir uygun çiftte önceki ağırlığın %97’sini koruyor. Eski hatalar bu iki tahminin ilk tahmine ne ölçüde katılacağını belirliyor. Yalnızca doğrulanmış sonuçlar öğrenmeye giriyor. [Tek tek örneklerden yapılan hesapta](tests/StressOrderChecks.cs) 794 düzeltme çiftinde en büyük fark 7 × 10⁻¹⁷ değerinin altında kaldı.

**[Sıra değiştiğinde](tests/StressOrderStudy.cs)** her denemeye 0,821 ile 0,824 arasındaki dört düzeyde 320 gözlemle başladık. Ardından 0,8225 düzeyinde öğrenme sürdü. Aralar 8 veya 32 saniyeydi. İncelenen özellik varsa sonradan yükselme olasılığı %80, yoksa %20 idi. Bağımsız örneklerde olasılık %50 idi. Her satır sonraki 5.120 tahminin ortalama kare hatasını 10⁻⁸ biriminde gösteriyor. Yakın geçmişte yeterli kanıt yoksa kısa bellek uzun belleğin tahminini kullanıyor.

| Sonraki yükselmeyi öngören özellik | Önceki | Uzun | Kısa | Birleşik |
|---|---:|---:|---:|---:|
| Tekrar | 5,368 | 3,428 | 3,586 | 3,474 |
| Geçiş | 5,370 | 3,558 | 3,692 | 3,600 |
| 8 saniyede tekrar, 32 saniyede geçiş | 5,392 | 3,547 | 3,700 | 3,592 |
| Önce tekrar, sonra geçiş | 5,393 | 7,639 | 5,100 | 5,150 |
| Önce tekrar, sonra ilişki yok | 5,370 | 6,351 | 5,734 | 5,720 |
| Baştan sona bağımsız | 5,354 | 5,413 | 5,466 | 5,408 |

**Sınırlar.** Araları 9 ve 33 saniyeye değiştirince 5.120 karşılaştırmanın 2.957’sinde yeterli kanıt birikti. Süreleri 8 ile 32 arasındaki tam saniyelerden eşit olasılıkla seçince hiçbirinde yeterli kanıt birikmedi. Sürenin, iki tepe değerinden birinin veya bunların birleşiminin sırayı ele verdiği beş kontrolde de gözlemci ek tahminde bulunmadı. Daha karmaşık bağlar gözden kaçabilir.

[Alex’in öğrendiği bir ilişkiyi yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni düzeyi denememize fikir verdi. [Zebra ispinozlarında](https://pmc.ncbi.nlm.nih.gov/articles/PMC7217825/) tekrarlanan sese verilen sinirsel yanıt önceki ses dizisine göre değişti. [Afrika grilerinde](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıdaki hormon metabolitleri ölçüldü. Buradaki süreler, stres ölçeği ve bellek hızları model varsayımları. Bu karşılaştırmadan bir kuşun ne hissettiğini çıkaramayız.

## Eski ipucu tersini söylediğinde

Tanıdık bir sözcük önceden son görsel algı sonucunun tekrarlanacağını haber veriyordu. Uzun bir aradan sonra aynı sözcük bu kez değişime işaret etti. [48 yapay dizide](tests/SightTransferStudy.cs) gözlemciye ilişkinin ne zaman değiştiğini söylemedik. Kendi hatalarından öğrenince 96 saniyelik aralarda ilk 16 çiftin ortalama karesel hatası **0,2933’ten 0,2755’e** indi. Aktarımı kaldırınca hata 0,2851’di. Eski ilişki sürdüğünde ise yeni tahmin başlangıçta biraz daha fazla yanıldı (0,1996’dan 0,2004’e).

**[Deneyim neyi değiştiriyor?](src/SightResidual.cs)** Gözlemci sonuç gelmeden önce başka sürelerden gelen ipucunun görsel algılamayı mı yoksa algılanmamayı mı desteklediğini kaydediyor. Benzer sürelerde iki yöndeki eski tahminlerin hatalarını karşılaştırıyor. Bir önceki ölçümde görüntünün bulunduğu ve bulunmadığı durumlarda sürenin logaritmasıyla ilişkili eğilimi ayrı ayrı çıkarıyor. Ardından iki durum için ortak bir katsayı öğreniyor. Güçlü ipuçları daha çok ağırlık taşıyor. Geçmişin ağırlığı 32 doğrulanmış geçişte yarıya iniyor. Düzeltme o anki ipucunun gücünü aşamıyor. Yönü tek başına 96 veya 100 saniyelik ara belirlediğinde [160 tahminin tamamı](tests/SightResidualChecks.cs) aynı kaldı.

**[İki yeni süre aralığı](tests/SightResidualStudy.cs).** Rastgele kontrol dışında ilk 160 çiftte X tekrar olasılığının %80, Y ise %20 olacağını haber veriyordu. Tanıdık sözcüğün yerini değiştirdik ve her defasında başka bir sözcükle eşleştirdik. 88–104 ve 176–208 saniyelik araları rastgele sırayla kullandık. Her satır 32 tekrardaki 5.120 yeni tahminin tamamını içeriyor. Bir kontrol önceki tüm hataları süre benzerliğine göre ağırlıklandırmadan kullanıyor. Diğeri önceki algı sonucuna göre ayrı katsayılar öğreniyor. Düşük değer daha iyi.

| Sonraki ilişki | Önceki hesap | Süreler birlikte | Ayrı katsayılar | Benzer sürelerde düzeltme |
|---|---:|---:|---:|---:|
| Aynı | 0,1795 | 0,1720 | 0,1778 | 0,1765 |
| Ters | 0,2118 | 0,2094 | 0,2100 | 0,2094 |
| Yalnız uzun aralarda ters | 0,2144 | 0,2037 | 0,2058 | 0,2016 |
| Yalnız önceki algılama başarılıysa ters | 0,1766 | 0,1785 | 0,1763 | 0,1770 |
| Bağ kayboldu | 0,2572 | 0,2593 | 0,2580 | 0,2578 |
| Baştan sona rastgele | 0,2552 | 0,2555 | 0,2553 | 0,2553 |
| Yalnız süre aralığı bilgi taşıyor | 0,1963 | 0,1980 | 0,1968 | 0,1969 |

İlişki aynı kaldığında tüm süreleri birleştiren hesap en düşük hatayı verdi. Yalnız uzun aralarda ilişki tersine döndüğünde benzer sürelerdeki hatalardan öğrenmek 32 tekrarın hepsinde önceki tahmini iyileştirdi. Bağ kaybolduğunda hata arttı. [Panel](src/CareReading.cs) yalnız karşılaştırılabilen sınıfları içeriyor ve her konuşma aralığına aynı ağırlığı veriyor. Oturum verileri yalnız gözlem için kullanılıyor.

[Alex’in yeni nesne özelliklerine aktarımı](https://pubmed.ncbi.nlm.nih.gov/16812572/) ve [güvercinlerde aralıkların değiştirildiği tersine öğrenme çalışması](https://pubmed.ncbi.nlm.nih.gov/23066981/) farklı kontroller için fikir verdi. Bu yapay dizilerde ölçtüğümüz başarı görsel algılayıcının sonucunu öngörmekle sınırlı. Buradan sözcük anlama sonucu çıkaramayız.

## Sinyalin gücü kaynağı ele verdiğinde

**0,821 ile 0,824** arasındaki dört ardışık düzeyde bir ses örüntüsü, bir sözcük yeniliği daha baskındı. Sinyalin gücü tek başına kaynağı ele verdiği hâlde [önceki hesap](#yakın-güçte-iki-sinyal) 3.840 karşılaştırmanın tümüne izin verdi. [Yeni hesap](src/StressStrength.cs) bu koşulda hiçbirine izin vermedi. Kaynak sinyal gücünden bağımsız değişip sonraki stresi öngördüğünde 3.840 karşılaştırmanın tamamı korundu. [Yapay sinyaller](tests/StressStrengthStudy.cs) kullandık.

**Deneyimin ağırlığı.** [Gözlemci](src/StressNeighbours.cs) her duyu kanalında daha önce doğrulanmış, güç farkı 0,01’den küçük sinyalleri en yakından başlayarak tarıyor. Eşit uzaklıktakileri birlikte sayıyor. İlk altı etkin gözlemde iki kaynağın da en az yarım tipik ağırlıkla temsil edilmesi gerekiyor. Tipik ağırlık, ağırlık kareleri toplamının toplam ağırlığa bölünmesiyle bulunuyor. Gözlemci toplamda 24 etkin gözlem arıyor. Her kaynak için en az altı etkin gözlem ve en az bir birim toplam ağırlık gerekiyor. Etkin sayı, toplam ağırlığın karesinin ağırlık kareleri toplamına oranı. Karşılaştırma yapılamadığında benzer güçteki eski tahmin hataları iki kaynak birlikte ele alınarak beden tahminini düzeltebiliyor. Geniş aralıklı tahmin hâlâ kaynak bilgisi kullanabiliyor. [Panel](src/CareReading.cs) yakın düzeylerde veri eksikliğini gösteriyor. Bu oturum belleği ses kaydı veya sözcük kimliği tutmuyor, eylem seçmiyor.

**Ne kadar deneyim işe yaradı?** [16 tekrarda](tests/StressNeighbourChecks.cs) 64 düzeye aralarındaki mesafenin en fazla %4’ü kadar sapma ekledik. Her satır, tekrar başına sonraki 120 karşılaşmada yapılabilen dar kapsamlı karşılaştırmaları gösteriyor. Her doğrulanmış sonuçtan sonra öğrenme sürdü.

| İlişki ve sıra | Tekrar başına önceki karşılaşma | Yalnız geniş çevre | İki çevre birlikte |
|---|---:|---:|---:|
| Kaynağı güç belirliyor, sıralı | 240 | 1.920 | 1.920 |
| Kaynağı güç belirliyor, sıralı | 960 | 1.920 | 0 |
| Kaynağı güç belirliyor, rastgele | 240 | 1.884 | 1.531 |
| Kaynağı güç belirliyor, rastgele | 960 | 1.853 | 50 |
| Bağımsız, rastgele | 960 | 1.917 | 1.882 |

Kalan 50 karşılaştırma seyrek deneyimin sınırını gösteriyor. Dört düzeyli örnekte dördüncü ölçümden beşinciye stres değişimi için ortalama karesel hata 10⁻⁸ biriminde 3,118’den 3,104’e indi. Sönen sinyalde 3,486’dan 3,501’e çıktı. Bağımsız hesap 492 karşılaştırmada 6 × 10⁻¹⁴’ten küçük fark verdi.

[Alex’in öğrenileni yeni örneklere aktarma çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) daha önce karşılaşılmamış değerleri kullanmamıza ilham verdi. [Afrika grilerinde](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıdaki hormon metabolitleri ölçüldü. [Zebra ispinozlarındaki kayıtlar](https://pubmed.ncbi.nlm.nih.gov/18287545/) beklenmedik oluş ile ses şiddetini ayırdı. Buradaki eşikler ve stres değişkeni model varsayımları. [Eşleştirme araştırması](https://pubmed.ncbi.nlm.nih.gov/4005368/) daha çok karşılaştırma yapmanın sonuçları yorumlamayı neden zorlaştırabildiğini açıklıyor.

## Yakın güçte iki sinyal

3.840 yapay olayda sözcük sinyali yalnızca 0,821, 0,822 ve 0,823 düzeylerinin ortasında daha güçlüydü. Önceki gözlemci her olayda kaynakları karşılaştırabildiğini varsayıyordu. [Daha dar aralıklı hesap](src/StressStrength.cs) bu olayların **hiçbirinde** kaynak ayrımına yeterli kanıt bulmadı. Düzeyi bilmek kaynağı zaten ele veriyordu. Simülasyonda stresin sonraki değişimini yine de tahmin edebildi.

**Tek karşılaşmadan öğrenme.** İç uyarılma 0,65’i aşınca aralarında 0,005 fark olan en fazla iki komşu birim etkinleşiyor. Tek gözlemin ağırlığını uzaklığa göre paylaşıyorlar. [Hesap](src/StressSignal.cs) başlangıç stresini, işitmeden gelen artışı, ilk değişimin geri kalanını ve uyarılma düzeyinin doğrusal ve karesel etkilerini hesaba katıyor. Kaynakları karşılaştırmak için aynı birimde iki kaynağın da en az altışar etkin gözlemi bulunmalı. Uygun birimler o anki ağırlığın en az yarısını karşılamalı. Geniş aralıkta da karşılaştırma mümkün olmalı. Dar aralıklardaki geçmişin on uygun olayda %97’si, tahmin hatalarının ise her olayda %97’si korunuyor. Doğrulanan bir sonuç hataları bir kez güncelliyor. [Panel](src/CareReading.cs) kanıtın yetersiz kaldığını belirtiyor. Tahminler tepki seçimine bağlanmadı.

**[Koşullar değişince](tests/StressStrengthStudy.cs)** 32 dizinin her birinde ilk 240 olaydan sonra başlangıç stresi 0,31 veya 0,54’ten 0,34 veya 0,57’ye geçti. Ardından 120 olay daha izlendi. Üç düzeyin (0,810, 0,822 ve 0,834) ortasında ya da sözcük sinyali daha güçlüyken yeni artış olasılığı %80, diğer durumlarda %20 idi. Birlikte etki durumunda bu olasılıkların ortalaması kullanıldı. “Sonra” satırlarında başlangıçta örtüşen kaynak ve düzey daha sonra bağımsız değişti. Kayma durumunda üç düzey de 0,007 arttı. Tabloda 4. ölçümden 5. ölçüme değişimin ortalama karesel hatası 10⁻⁸ biriminde veriliyor. İki dar aralıklı hesap da yeterli kanıt olmayınca önceki tahmini kullanıyor. Kısa bellek her olayda geçmişin %97’sini koruyor. Son sütun uzun bellekte yapılabilen kaynak karşılaştırmalarını sayıyor.

| Sonraki artışı öngören bilgi | Önceki | Dar, kısa bellek | Dar, uzun bellek | Kaynak karşılaştırması |
|---|---:|---:|---:|---:|
| Örtüşme | 3,302 | 3,275 | 3,126 | 0 |
| Örtüşme, düzeyler kaydı | 3,300 | 3,323 | 3,232 | 0 |
| Sonra düzey | 4,513 | 3,300 | 3,134 | 2542 |
| Sonra kaynak | 3,367 | 3,464 | 3,481 | 2542 |
| Hep düzey | 4,421 | 3,271 | 3,107 | 3840 |
| Hep kaynak | 3,361 | 3,373 | 3,261 | 3840 |
| İkisi birlikte | 4,390 | 4,172 | 3,968 | 3840 |
| Rastgele | 4,615 | 4,641 | 4,537 | 3840 |
| Üç yakın düzey | 3,302 | 3,275 | 3,126 | 0 |
| Dört dönüşümlü düzey | 3,211 | 3,242 | 3,118 | 3840 |
| Sönen uyarılma | 3,739 | 3,739 | 3,486 | 6 |

**Bir sınır.** 0,821 ile 0,824 arasındaki dört düzeyde kaynak sırayla değiştiğinde düzey yine kaynağı ele veriyordu. Karesel düzeltme 3.840 olayın tamamında bu örüntüyü kaçırdı. Başlangıçtaki örtüşme sona erince yalnızca kaynağın bilgi taşıdığı durumda uzun bellek 32 dizinin yalnızca birinde önceki tahminden daha isabetliydi.

**Sönen sinyal.** Başlangıç değeri bir olan sinyali 0,45 saniyeye kadar rastgele sürelerde [mevcut sönüm hesabıyla](src/Cognition.cs) örnekledik. 0,78 ile 0,88 arası sonraki artışı öngörüyordu. 3.840 olayın 3.561’inde önceki karşılaştırma vardı. Bu olayların 2.089’unda uzun bellek birleşik tahmine yetti. Kısa bellekle bu sayı sıfırdı. Yalnızca altısında dar aralıkta kaynak karşılaştırması yapılabildi. [Bağımsız hesap](tests/StressStrengthChecks.cs) iki kanalda 417 tahmini doğruladı.

[Alex’in yabancı özelliklerle yaptığı karşılaştırmalar](https://pubmed.ncbi.nlm.nih.gov/16812572/) koşulları değiştirme fikrine kaynaklık etti. [Afrika grisi çalışmasında](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) dışkıdaki kortikosteron metabolitleri ölçüldü. [Zebra ispinozu kayıtlarında](https://pubmed.ncbi.nlm.nih.gov/18287545/) şaşırtıcılık ve ses şiddeti karşılaştırıldı. İç uyarılma, aralıklar ve bellek süreleri simülasyon varsayımları. Kuşun ne hissettiğini ölçmüyorlar.

## Daha uzun bir aradan sonra

Tanıdık sözcük yeni bir çiftin sonuna geçti. İlk kez 96 saniye ara verildi. Görüntü algılayıcısı son sonucunu yineleyecek mi? Bağın tersine döndüğü 48 yapay dizinin hepsinde yeni birleşim ilk 16 çiftte önceki tahminden daha az yanıldı. **Aktarım seçeneğini çıkarınca ortalama hata daha da düştü.** Bağ korunduğunda en iyi sonucu önceki tahmin verdi.

**Kanıt nereden geliyor?** Uzak her [süre aralığında](src/SightNeighbours.cs) tanıdık sözcüğü diğerleriyle karşılaştırıyoruz. Bunu önceki görüntüde ilgili özellik algılandığında ve algılanmadığında ayrı ayrı yapıyoruz. Sürenin logaritmasıyla açıklanan kısım çıkarılınca aynı aralıkta iki karşılaştırma da mümkün olmalı. Bir gözlemin ağırlığı komşu aralıklara bölünüyor. Güncel sürenin iki adım çevresini dışarıda tutunca yerel gözlemler uzak karşılaştırmaya katılmıyor. [Gözlemci](src/SightTransfer.cs) yalnızca iki sözcük etkisinin farkını aralıklar arasında birleştiriyor. Bu farkı hesaplarken birim ceza kullanıyor. Düzeltmenin ne kadarına güveneceğini geçmiş hatalardan öğreniyor.

**[Süre değişimi](tests/SightTransferStudy.cs).** Eşlik eden sözcük her seferinde yeniydi. İlk 160 çiftte önceki sonucun tekrarlanma olasılığı X ile %80, Y ile %20 idi. Sözcüğün yeri değişince bu ilişkiyi koruduk, tersine çevirdik veya kaldırdık. Süre kontrollerinde orta uzunluktaki aralar (22–26 sn) X’in, iki uçtaki aralar (11–13 ve 44–52 sn) Y’nin rolünü üstlendi. Sözcük ile süre rastlantı sonucu, %90 olasılıkla ya da her seferinde örtüştü. Bu kontrollerde 96 saniyeye geçince tekrar olasılığı %50 oldu. Rastgele dizide baştan sona %50 kaldı.

| Örüntü | Önceki | Aktarım | Aktarımsız | Yeni birleşim | Uygun / 7.680 |
|---|---:|---:|---:|---:|---:|
| Sabit | 0,1915 | 0,1919 | 0,2039 | 0,1996 | 406 |
| Tersine döndü | 0,3142 | 0,3440 | 0,2851 | 0,2933 | 418 |
| Kayboldu | 0,2808 | 0,2848 | 0,2718 | 0,2740 | 394 |
| Süre | 0,2867 | 0,2873 | 0,2868 | 0,2869 | 395 |
| Süre, %90 örtüşme | 0,2745 | 0,2754 | 0,2745 | 0,2746 | 429 |
| Süre, tam örtüşme | 0,2751 | 0,2813 | 0,2751 | 0,2751 | 0 |
| Rastgele | 0,2638 | 0,2642 | 0,2639 | 0,2639 | 406 |

Ortalama karesel hatalar her dizinin ilk 16 yeni çiftini, son sütun **160 yeni çiftin tamamını** kapsıyor. Yalnızca uzak karşılaştırma mümkünken yakın karşılaştırma eksikse model önceki tahmini, yerel süre tahminini ve bunun aktarımla düzeltilen hâlini birleştiriyor. Ağırlıkları benzer sürelerdeki geçmiş hatalar belirliyor. Aktarımsız kontrolde üçüncü seçenek yok. Uzak kanıt yoksa aktarım sütununda süre tahmini kalıyor. Birleşim uygun koşulların dışında önceki tahmini koruyor. [Bağımsız hesap](tests/SightTransferChecks.cs) üç kamera dizisindeki 599 uzak karşılaştırmayı doğruladı. İstatistikler oturum içinde kalıyor ve yalnızca [izleme paneline](src/CareReading.cs) gidiyor.

[Alex yabancı özellikler taşıyan nesneleri karşılaştırdı](https://pubmed.ncbi.nlm.nih.gov/16812572/). [Güvercin deneylerinde](https://pubmed.ncbi.nlm.nih.gov/7175446/) denemeler arası süre ve deneme içindeki gecikme ayrı ayrı değiştirildi. Buradaki süreler ve tahminler simülasyon tercihleri. Görüntüdeki bir özelliği öngörmek sözcüğün anlaşıldığını kanıtlamıyor.

## Orta güçteki sinyal hep sözcükten gelirse

Orta güçteki her sinyali sözcük yeniliğinin, düşük ve yüksek sinyalleri ses örüntüsünün oluşturduğunu düşünelim. [Önceki hesap](#aynı-yükselişin-iki-kaynağı) 3.840 örneğin tamamında kaynakları karşılaştırabildi. [Yeni hesap](src/StressSignal.cs) benzer güçte iki kaynağı ayırmaya yetecek **tek bir örnek bile bulamadı**. Buna rağmen modeldeki stresin sonraki değişimini tahmin edebildi.

**Belleğe ulaşan bilgi.** Gözlemci ikinci beden ölçümünde iki iç sinyalin güçlü olanını, beden bu sinyalin etkisini kalan stres aralığına göre ölçeklemeden önce alıyor. Bu değer mikrofon ses düzeyinden farklı. Her duyu kanalında 0,65 üzerindeki değerler 0,05 genişliğinde yedi aralığa ayrılıyor. Her aralığın kendi başlangıç tahmini var. Ortak katsayılar yalnızca aralık içindeki farklardan öğreniliyor. Mevcut aralıkta her iki kaynağın da etkin örnek sayısı en az altı olmalı. Eşit sinyaller ve artışsız anlar sayılmıyor. [Panel](src/CareReading.cs) o aralıkta yeterli geçmiş yoksa belirtiyor. Birleşik tahmin tüm düzeylerin ortak hesabından da yararlanabiliyor. Ağırlıklar aynı örneklerdeki geçmiş hatalara dayanıyor.

**[Koşullar değişince](tests/StressPeakStudy.cs)** 32 koşuda başlangıç stresi 240 örnekten sonra 0,31 veya 0,54’ten 0,34 veya 0,57’ye geçti. 0,72, 0,82 ve 0,92 olan sinyal düzeyleri 0,007 arttı. Sonraki 120 örnekte öğrenme sürdü. Orta güçte sinyal ya da baskın sözcük sinyali, sonraki artış olasılığını %20’den %80’e çıkarıyordu. İkisi birlikte etkiliyken olasılıkların ortalaması alındı. “Sonra” satırlarında güç ve kaynak önce birbirine bağlıydı, ardından bağımsız değişti. Tabloda 4. ölçümden 5. ölçüme geçişin ortalama karesel hatası 10⁻⁸ biriminde veriliyor. Son sütun birleşik tahminin ortak hesaptan daha iyi olduğu koşu sayısı.

| Belirleyici | Ortak | Aralığa göre | Birleşik | Kazanç / 32 |
|---|---:|---:|---:|---:|
| Birbirine bağlı | 3,125 | 3,053 | 3,102 | 22 |
| Sonra güç | 4,445 | 3,061 | 3,132 | 32 |
| Sonra kaynak | 3,152 | 4,143 | 3,231 | 1 |
| Hep güç | 4,339 | 3,059 | 3,099 | 32 |
| Hep kaynak | 3,155 | 3,244 | 3,174 | 6 |
| İkisi birlikte | 4,218 | 3,994 | 4,015 | 29 |
| Bağımsız | 4,524 | 4,617 | 4,552 | 4 |
| Tek aralıkta birbirine bağlı | 3,129 | 3,129 | 3,129 | 0 |

**Sınırlar.** Ayrışmadan sonra yalnızca kaynak belirleyici olduğunda birleşik tahmin 30 koşuda daha fazla hata yaptı, bir koşuda eşit kaldı. Üç başlangıç değeri (0,810, 0,822, 0,834) tek aralığa sığdığında iki model de belirsizliği kaçırdı. [Bağımsız denklemler](tests/StressPeakChecks.cs) 442 karşılaştırmayı doğruladı. İstatistikler tek oturumluk ve hiçbir tepkiyi yönlendirmiyor.

Koşulları değiştirme fikri [Alex’in tanımadığı özelliklerle yaptığı karşılaştırmalardan](https://pubmed.ncbi.nlm.nih.gov/16812572/) geldi. [Afrika grisi çalışması](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıdaki hormon metabolitlerini inceledi. [Zebra ispinozu çalışması](https://pubmed.ncbi.nlm.nih.gov/26407661/) farklı erkeklerin çağrılarına verilen tepkileri karşılaştırdı. Aralıklar ve stres denklemi model varsayımları. Bu tahminlerden bir kuşun ne hissettiği çıkarılamaz.

## Aynı yükselişin iki kaynağı

İki ses, modeldeki stresi aynı miktarda artırabilir. Ses örüntüsünün mü yoksa sözcük yeniliğinin mi daha güçlü olduğunu bilmek sonraki değişimi tahmin etmeye yarıyor mu? [Gözlemci](src/StressSignal.cs) seçilen her duyu kanalında ikinci ölçümde iki tahmini sabitliyor. İkisi de 4. ölçümden 5. ölçüme geçişi öngörmek için başlangıç düzeyini, işitsel artışı ve ilk iki ölçüm arasındaki değişimin kalanını kullanıyor. İkincisi ayrıca iki kaynağı ayırıyor. [Beden denklemi](src/Life.cs) aynı kaldı.

**Deneyim.** Beş ölçümü tamamlanan her geçerli gözlem, aynı kanaldaki eski ağırlığın %97’sini koruyor. Eşit sinyaller ve artışsız anlar bu karşılaştırmayı ilerletmiyor. İki kaynağın da etkin örnek sayısı en az altı olmalı. Diğer değişkenler kaynağı doğrusal bir ilişkiyle bütünüyle açıklıyorsa karşılaştırma yapılmıyor. Doğrusal olmayan ilişkiler hâlâ yanıltabilir. Birleşik tahmin, önceki hatalardan öğrenirken belirsiz tahminlerin payını azaltıyor. Gözlemci yalnızca oturumluk istatistik tutuyor ve hareketleri yönlendirmiyor.

**[Yapay diziler](tests/StressSignalStudy.cs).** 32 koşuda ilk 240 örnekten sonra başlangıç düzeyleri 0,36 ve 0,54’ten 0,38 ve 0,56’ya geçti. Son adımda yükseliş olasılığı, sözcük sinyali güçlüyken 0,8 ve ses örüntüsü güçlüyken 0,2 idi. Bağımsız dizide olasılık hep 0,5’ti. Öğrenmenin sürdüğü sonraki 120 örnekte ilişki korundu, tersine döndü veya kayboldu. Kontrol dizisinde yalnızca aynı evre, başlangıç düzeyi ve ilk tepe değerindeki kaynaklar karıştırıldı. Beş stres ölçümü de aynı kaldı. Tabloda satır başına 3.840 tahminin ortalama karesel hatası 10⁻⁸ biriminde veriliyor. Son sütun birleşik tahminin beden modelinden daha iyi olduğu koşu sayısı.

| İlişki | Beden | Kaynak eklenince | Birleşik | Kaynaklar karışınca | Kazanç / 32 |
|---|---:|---:|---:|---:|---:|
| Sabit | 4,250 | 2,850 | 2,935 | 4,261 | 32 |
| Tersine döndü | 4,247 | 3,703 | 3,726 | 4,257 | 32 |
| Kayboldu | 4,249 | 4,455 | 4,346 | 4,254 | 4 |
| Bağımsız | 4,246 | 4,295 | 4,262 | 4,247 | 0 |

İlişki tersine döndüğünde birleşik tahmin ilk 12 örnekte hatayı 1,671 birim artırdı, son 60 örnekte 1,213 birim azalttı. İlişki kaybolduğunda son 60 örnekte hâlâ 0,018 birim ek hata vardı. [Bağımsız hesap](tests/StressSignalChecks.cs) iki kanalda 277 tahmini denetledi. Sayılar yazılıma ait.

**Bilimsel kapsam.** [Afrika grisi çalışması](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıyla atılan kortikosteron metabolitlerini tüy hasarıyla birlikte inceledi. [Zebra ispinozu çalışması](https://pubmed.ncbi.nlm.nih.gov/26407661/) eşin ve yabancı erkeklerin çağrılarına verilen tepkileri karşılaştırdı. Koşulları değiştirme fikri [Alex’in tanımadığı özelliklerle yaptığı karşılaştırmalardan](https://pubmed.ncbi.nlm.nih.gov/16812572/) geldi. Zaman ölçeği, kaynak ayrımı ve ağırlıklar model varsayımı. Gösterge konuşanı belirleyemez, hormon ölçemez ve neden kanıtlayamaz.

## Orta uzunluktaki beklemenin etkisi

22–26 saniyelik beklemeden sonra X, 11–13 veya 44–52 saniye sonra Y duyulduğunu düşünelim. Süreyi bilince sözcüğü de biliyoruz. Yine de [eski doğrusal hesap](#sözcük-mü-yoksa-aradaki-süre-mi) 5.120 deneme çiftinin tamamında sözcük etkisini ayrı hesaplayabildiğini gösteriyordu. Tek bir doğru, ortadaki yükselişi yakalayamadı. [Yeni hesap](src/SightNeighbours.cs) benzer süreleri karşılaştırınca aynı çiftlerin **hiçbirinde** sözcük ile süreyi ayıracak örnek bulmadı.

**Öğrenme.** Her görsel algılayıcı için sonuncusuna yakın konuşma aralıklarını karşılaştırıyoruz. Önceki görüntüde nesnenin algılandığı ve algılanmadığı durumları ayrı topluyoruz. İlk tamamlanmış geçişi temel alıp birbirinin 1,25 katı olan süreler belirliyoruz. Her aralığın logaritmasını en yakın iki komşuya doğrusal olarak dağıtıyoruz. İki ağırlıktan oluşan vektörün uzunluğunu bire getiriyoruz. Vektörlerin iç çarpımı aynı sürelerde bir, oran 1,5625 veya daha büyük olduğunda sıfır. Geçmişin etkisi 32 doğrulanmış geçişte yarıya iniyor. Yakın sürelerde kalan doğrusal eğilimi de çıkarıyoruz. Önceki iki algı sonucunun her birinde sözcük karşılaştırması yapılabilmeli. Daha küçük zaman farklarının etkisi gözden kaçabilir.

**[Yapay diziler](tests/SightNeighbourStudy.cs).** Her biri 320 çiftten oluşan 32 dizide tanıdık sözcüğün yanına her seferinde başka bir sözcük geldi. Dizinin yarısında sözcüğün yeri değişti. Hangi ipucunun geçerli olduğuna göre orta uzunlukta bekleme veya X, önceki algı sonucunun %80 olasılıkla tekrarlanacağını gösteriyordu. Diğer durumda olasılık %20 idi. İkisi de etkiliyken olasılıkların ortalamasını aldık. Tabloda her dizinin son 160 tahminine ait ortalama karesel hata var. Yeni birleşimde eski ve yerel tahminlere önceki hatalarına göre ağırlık veriliyor. Son sütun, yeni birleşimin daha az hata yaptığı dizi sayısını gösteriyor.

| Tekrarı öngören ipucu | Eski birleşim | Benzer süreler | Benzer süreler ve sözcük | Yeni birleşim | Daha iyi |
|---|---:|---:|---:|---:|---:|
| Sözcük ve süre ayrılamıyor | 0,18067 | 0,18392 | 0,18392 | 0,18134 | 10/32 |
| Ayrışınca yalnız süre | 0,25962 | 0,17889 | 0,17885 | 0,18198 | 32/32 |
| Ayrışınca yalnız sözcük | 0,17583 | 0,24364 | 0,21717 | 0,17859 | 0/32 |
| Baştan beri süre | 0,25634 | 0,17784 | 0,17781 | 0,17798 | 32/32 |
| Baştan beri sözcük | 0,17682 | 0,24075 | 0,20201 | 0,17882 | 0/32 |
| Baştan beri ikisi | 0,24309 | 0,24124 | 0,23542 | 0,23565 | 24/32 |
| Bağımsız sonuçlar | 0,25623 | 0,25635 | 0,25640 | 0,25628 | 8/32 |

**Sınırlar.** Yalnız sözcük geçerliyken süreye göre gruplamak karşılaştırma başına daha az örnek bıraktı. Eski tahmin bütün dizilerde daha başarılıydı. [Panelde](src/CareReading.cs) iki sonuç da var. [Bağımsız matris hesapları](tests/SightNeighbourChecks.cs) 327 yerel karşılaştırmayı doğruladı. Eklenen istatistikler oturumla sınırlı. Tahminler ses veya hareket seçmiyor.

Yeni eşleşmelerde [Alex’in alışılmadık çiftleri karşılaştırmasından](https://pubmed.ncbi.nlm.nih.gov/16812572/) yararlandık. [Güvercin deneylerinde](https://pubmed.ncbi.nlm.nih.gov/7175446/) denemeler arasındaki süreyle deneme içindeki gecikme değiştirildi. Buradaki süreler ve ağırlıklar model varsayımı. Algı sonucunu öngörmek sözcüğün anlaşıldığını kanıtlamıyor.

## Eski örüntü geçerliliğini yitirince

Beklenmedik dört karşılaşma uzun bir geçmişten daha mı ağır basmalı? [Stres tahmininde](#aynı-yükselişin-iki-farklı-sonu) ilişki kalıcı olarak tersine döndüğünde yakın geçmişi ayrıca hesaba katmak işe yaradı. Yalnızca dört karşılaşma boyunca tersine döndüğünde ise eski tahminin ortalama hatası daha düşüktü. İki geçmiş de korunuyor.

**[Ağırlıklar nasıl değişiyor?](src/StressRetention.cs)** İkinci ölçümde, 4. ölçümden 5. ölçüme değişim için üç tahmin yapılıyor. Bunlar başlangıç düzeyine, önceki kanıtın %97’sini koruyan eski birleşime ve o duyu kanalının yakın geçmişine dayanıyor. Yakın geçmiş hesabında aynı kanalda doğrulanan her beş ölçümlük karşılaşmadan sonra eski ağırlığın %80’i, başka kanallardaki tam karşılaşmalardan sonra %97’si kalıyor. Yinelenen kareler yeni kanıt eklemiyor.

İki tahminin kare hataları *a* ve *b* ise ilki (*b* − *a*) / (*a* + *b*) puan alıyor. Toplam 10⁻²⁸ veya altındaysa puan sıfır. Her tahminin toplam puanını duyumun gücüyle çarpıyoruz. Ağırlığını bu çarpımın üstel değeriyle güncelliyoruz. Toplamı bire getirdikten sonra ağırlıkları eşit dağılıma doğru %3 kaydırıyoruz. Ortak karşılaştırma yoksa yalnızca bu son adım uygulanıyor. [Panel](src/CareReading.cs) geçmiş hataları aynı örneklerde karşılaştırıyor. Yakın geçmiş yetersizse eski tahmini gösteriyor. [Bağımsız hesap](tests/StressRetentionChecks.cs) geçmiş örneklerden tahmin ve ağırlıkları yeniden çıkarıyor. Bu devre stres düzeyini veya eylem seçimini değiştirmiyor.

**[Yapay karşılaştırma](tests/StressRetentionStudy.cs).** Baştan sona bağımsız olan örnekler dışında iki kanal zıt eğimlerle başlıyor. 256 karşılaşma sonrasında başlangıç düzeylerini değiştiriyor, ilişkiyi modele haber vermeden farklılaştırıyoruz. Her satır 128’er tahminlik 32 yeni dizideki ortalama kare hatasını 10⁻⁸ biriminde gösteriyor. Son sütun, değişen ağırlıklarla yapılan tahminin uzun geçmişten daha iyi olduğu dizi sayısı.

| İlişki | Başlangıç | Uzun | Yakın | Eşit ağırlık | Değişen ağırlık | Daha iyi |
|---|---:|---:|---:|---:|---:|---:|
| Sabit | 1,09533 | 0,01540 | 0,01919 | 0,13770 | 0,01800 | 0 |
| Kayboluyor | 0,02700 | 0,11247 | 0,09743 | 0,05456 | 0,05937 | 32 |
| Tersine dönüyor | 1,09849 | 0,60737 | 0,33194 | 0,48417 | 0,29715 | 32 |
| Dört karşılaşma boyunca ters | 1,09200 | 0,16849 | 0,21472 | 0,27520 | 0,17480 | 9 |
| 48 karşılaşma boyunca kayıp | 0,68428 | 0,22177 | 0,15394 | 0,22768 | 0,12908 | 32 |
| Baştan sona bağımsız | 0,01453 | 0,01481 | 0,01919 | 0,01500 | 0,01593 | 0 |
| Tek kanalda kayboluyor | 0,57048 | 0,05928 | 0,05820 | 0,09680 | 0,04009 | 31 |
| Kademeli olarak tersine dönüyor | 0,38895 | 0,16654 | 0,04742 | 0,11422 | 0,04710 | 32 |

İlişki kaybolduğunda yeni tahminin hatası hâlâ başlangıç düzeyini kullanan modelin iki katından fazlaydı. Sıklıkların eşit olmadığı, duyum gücünün değiştiği ve gürültünün arttığı ayrı bir yön değişiminde yakın geçmiş seyrek kanaldaki **1.010 karşılaşmanın 362’sinde**, sık kanaldaki **3.086 karşılaşmanın 3.059’unda** yeterliydi. Eski tahminin kullanıldığı 675 örneği de hesaba kattığımızda ortalama hata 0,29037’den 0,21799’a indi.

**Kanıtın sınırı.** [Alex’in büyüklük ilişkilerini yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) başlangıç düzeylerini değiştirme fikrine esin verdi. [Başka iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29656091/) renk ayrımı görevinde tersine dönen ilişkilerin öğrenilmesi incelendi. [İnsanlarda uzanma hareketleriyle yapılan deneyler](https://journals.plos.org/plosbiology/article?id=10.1371%2Fjournal.pbio.0040179) farklı öğrenme hızlarını araştırdı. Buradaki süreler ve ağırlıklar model varsayımları. Bu çalışmalar Afrika grisinin stres tepkisi için sayısal ayar sağlamıyor.

## Aynı yükselişin iki farklı sonu

İki yapay stres dizisi 0,5000, 0,5001, 0,5002 ile başlıyor. Birinin son iki değeri 0,5003 ve 0,5004. Diğerininki 0,5009 ve 0,5008. [Önceki iki sapma ölçüsü](#kısa-karşılaşmalar-ne-öğretebilir) her iki dizide de sıfır. Oysa son adımda biri yükseliyor, diğeri düşüyor. Duyumun hangi kanaldan geldiği bu farkı öngörmeye yardımcı olabilir mi?

**[İkinci ölçümde yapılan tahmin](src/StressTrends.cs).** 1. ölçümden 2. ölçüme değişimi kullanarak 4. ölçümden 5. ölçüme değişimi tahmin ediyoruz. İki farkta ortak ölçüm yok. Sabit bir dizide yalnızca 2. ölçüme gürültü eklendiğinde bitişik iki fark kendiliğinden ters işaretli çıkardı. Ayrı aralıklar bu yanılgıyı önlüyor.

Temel model son değişimi her duyu kanalında başlangıç değerine göre tahmin ediyor. Başlangıç değerinin doğrusal katkısını iki değişimden de çıkarıyoruz. Ardından kanalların ortak eğimini ve yalnızca o kanala ait eğimi hesaplıyoruz. En az iki kanalda ilk değişimin başlangıçtan bağımsız çeşitlilik göstermesi, her birinin ağırlığının en az bir ve etkin örnek sayısının en az altı olması gerekiyor. Birleşim o kanaldaki geçmiş hatalardan toplamı bir olan üç ağırlık öğreniyor. Ağırlıklar sıfırın altına inemiyor. İki eğime verilen ağırlıklara temel tahminden farkların kareleriyle orantılı küçük bir ceza uygulanıyor. Doğrulanan her beş ölçümlük karşılaşmada önceki kanıtın ağırlığının %97’si korunuyor. [Bağımsız hesap](tests/StressTrendChecks.cs) üç regresyonu yeniden çözüyor ve ağırlıkların izin verilen sınırlar içinde daha iyi seçilip seçilemeyeceğini denetliyor.

**[Yapay karşılaştırma](tests/StressTrendStudy.cs).** Bütün dizilerde önceki iki sapma ölçüsü de sıfır. İlk adım ±0,0001. Son adımda kanala özgü sabit bir fark, başlangıcın doğrusal etkisi, gürültü ve tabloda belirtilen ilişki var. İlk 256 karşılaşmadan sonra başlangıç düzeyleri 0,42 ve 0,58’den 0,32 ve 0,68’e geçiyor. Her satır, öğrenme sürerken yapılan 32 × 128 yeni tahminin ortalama kare hatasını 10⁻⁸ biriminde gösteriyor. Son sütunda aynı kanal, başlangıç düzeyi ve evredeki ilk değişimler karıştırılıyor. Son değişimler yerinde kalıyor.

| İlişki | Başlangıç | Ortak eğim | Kanala özgü eğim | Birleşim | Karıştırılmış birleşim |
|---|---:|---:|---:|---:|---:|
| İki eğim de +1 | 1,09389 | 0,01457 | 0,01480 | 0,01503 | 1,11379 |
| Eğimler +1 ve −1 | 1,09732 | 1,12797 | 0,01480 | 0,01516 | 1,11337 |
| Ters yönlü eğimler işaret değiştiriyor | 1,09908 | 1,12555 | 0,65412 | 0,60967 | 1,11385 |
| Ters yönlü ilişki kayboluyor | 0,02688 | 0,02944 | 0,17471 | 0,11211 | 0,02930 |
| İki eğim de sıfır | 0,01434 | 0,01457 | 0,01480 | 0,01456 | 0,01456 |

Eğimler ters yönlüyken birleşim 32 dizinin tamamında ortak eğimden daha az hata yaptı. İki kanalda da ilişki aynıysa ortak eğim daha iyiydi. İşaretler yer değiştirince birleşim ilk karşılaşmalarda temel modele göre hatayı artırdı. İlişki kaybolduğunda yeni karşılaşmaların tamamındaki ortalama hatası temel modelin dört katından fazlaydı. [Panel](src/CareReading.cs) ölçülen iki değişimi ve yeterli geçmiş varsa önceki tahminle hata değerlerini gösteriyor. Bu model yalnızca oturum içindeki tam ve doğrulanmış karşılaşmalardan öğreniyor. Ruh hâlini, bakımı veya kararları değiştirmiyor.

**Kanıtın sınırı.** [Alex’in büyüklük ilişkilerini yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) başlangıç düzeylerini değiştirme fikrine esin verdi. [Afrika grilerinde](https://pubmed.ncbi.nlm.nih.gov/27672512/) dışkıdaki kortikosteron metabolitleri ölçüldü. [Sığırcıklarda yapılan bir çalışmada](https://www.sciencedirect.com/science/article/abs/pii/S0031938416301500) yeni nesneler karşısında ölçülen davranışlarla kalp hızı göstergeleri arasında korelasyon bulunmadı. Buradaki beş simülasyon adımı ve duyu kanallarına ait eğimler model varsayımları. Bunlardan hormon düzeyi veya hissedilen bir duygu çıkarılamaz.

## Sözcük mü yoksa aradaki süre mi

Kısa bir aradan sonra hep X, uzun bir aradan sonra hep Y duyulduğunu düşünelim. Görsel algılayıcı X’ten sonra çoğunlukla önceki sonucu tekrarlıyor, Y’den sonra sonuç değişiyor. İki sözcük de hem olumlu hem olumsuz algı sonuçlarından sonra duyulmuş. [Önceki karşılaştırmanın](#tanıdık-bir-sözcük-değişimi-haber-verdiğinde) dört grubu da dolu. Peki ilk kez uzun bir aradan sonra X duyulursa ne olur?

**Karşılaştırma.** [Gözlemci](src/SightIntervals.cs), değerlendirmeye giren iki konuşmanın algılandığı anlar arasındaki süreyi ölçüyor. Önceki görsel sonuç olumluysa ve olumsuzsa ayrı ayrı, sürenin logaritmasıyla doğrusal değişimi öğreniyor. Bu değişimi hem algılayıcı sonucundan hem o sözcüğün duyulup duyulmadığını gösteren değerden çıkarıyor. İki gruptan birinde bile sözcükler arasında fark kalmazsa ek etkileşim hesaplanamıyor. [Panel](src/CareReading.cs) hesaplanabilen çiftleri ayrıca sayıyor. Doğrusal olmayan ilişkiler gözden kaçabilir.

[Tahminlerin](src/SightContinuity.cs) başlangıç noktası aynı bağlam ve algı geçmişi. Eski model sözcük ile önceki sonucun etkileşimini, süre modeli aradaki zamanın katkısını ekliyor. Sonraki sütunda süre modeline geriye kalan etkileşim de ekleniyor. Birleşim, eski tahmin ile bu son tahmini geçmiş hatalarına göre ağırlıklandırıyor. Son tahminin ağırlığının eskiye oranının doğal logaritması, kare hatalar arasındaki farkın (eski eksi yeni) zamanla ağırlığı azalan toplamının iki katı. Her 32 tamamlanmış geçişte geçmişin ağırlığı yarıya iniyor. İkinci yarıda da her tahmin sonuçtan önce yapılıyor ve öğrenme sürüyor.

**[Yapay diziler](tests/SightIntervalStudy.cs).** Her çiftte X veya Y’nin yanına yeni bir sözcük geliyor. İlk 160 çiftten sonra tanıdık sözcük 160 çift boyunca ikinci sıraya geçiyor. İlk üç satırda başlangıçta X hep 12, Y hep 48 saniye sonra geliyor. İkinci ve üçüncü satırda bundan sonra, son dört satırda ise baştan itibaren süre sözcükten bağımsız değişiyor. Geçerli ipucuna göre tekrar olasılığı X veya kısa süre için %80, Y veya uzun süre için %20. İkisi birlikte etkiliyse olasılıkların ortalaması kullanılıyor. Her satır 32 dizinin ikinci yarısındaki 5.120 tahminin ortalama kare hatasını gösteriyor. Küçük değer daha iyi.

| Örüntü | Eski | Süre | Süre ve etkileşim | Birleşim |
|---|---:|---:|---:|---:|
| Hep eşleşiyor | 0,18501 | 0,18510 | 0,18510 | 0,18482 |
| Ayrılınca süre etkili | 0,25943 | 0,17787 | 0,17794 | 0,18040 |
| Ayrılınca sözcük etkili | 0,18501 | 0,24896 | 0,19969 | 0,18769 |
| Baştan beri süre | 0,25599 | 0,17624 | 0,17632 | 0,17650 |
| Baştan beri sözcük | 0,18501 | 0,24457 | 0,18599 | 0,18527 |
| Baştan beri ikisi | 0,24553 | 0,24400 | 0,23369 | 0,23568 |
| Bağımsız sonuçlar | 0,25607 | 0,25610 | 0,25613 | 0,25608 |

Süre ve sözcük hep eşleştiğinde **5.120 karşılaştırmanın hiçbirinde** sözcüğün ek katkısını ayırmak mümkün olmadı. Ayrışmadan sonra süre belirleyiciyse birleşim 32 dizinin tamamında eski modelden daha az hata yaptı. Sözcük belirleyiciyse hiçbirinde eski modeli geçemedi. Bu durumda ek hata ilk 16 çiftte 0,01714 iken son 80 çiftte 0,00053’e indi. Konumu, süreyi ve o anki algı sonucunu koruyarak sözcükleri karıştırınca ek etkileşim her satırda ortalama hatayı 0,0003’ten az değiştirdi. [Bağımsız matris hesapları](tests/SightIntervalChecks.cs) adım adım yapılan hesabı doğruluyor. Yeni değerler yalnızca oturum boyunca tutuluyor ve davranış seçimine katılmıyor.

**Kanıtın sınırı.** [Pepperberg (1988)](https://pubmed.ncbi.nlm.nih.gov/16812572/) Alex’in benzerlik ve farklılık değerlendirmelerini yeni nesne çiftleriyle inceledi. Burada eşleşmeleri değiştirme fikrinden yararlandık. [Güvercinlerde](https://pubmed.ncbi.nlm.nih.gov/6842137/) denemeler arasındaki süre uzadığında doğruluk arttı. Ardışık seçimler arasındaki ilişkinin gücünde süreye bağlı bir değişim saptanmadı. Buradaki süreler, olasılıklar ve ağırlıklar model varsayımları. Algılayıcı sonucunu tahmin etmek, sözcüğün anlaşıldığını göstermiyor.

## Kısa karşılaşmalar ne öğretebilir

Stres değerlerinin 0,50, 0,56, 0,50, 0,44 ve 0,50 olduğunu düşünelim. [Beş ölçümlük hesap](#aynı-stres-düzeyine-dönerken) sıfır veriyor. İlk üç ölçümde ise orta değer iki ucun ortalamasından 0,06 yüksek. Karşılaşma üçüncü ölçümden sonra bitse bile bu yükselişi görebiliyoruz.

**[İki bağımsız tahmin](src/StressCourse.cs).** İlk beden ölçümünde iki tahmin de sabitleniyor. Her biri aşağıda anlatılan yöntemle kendi geçmişini tutuyor. Üç veya dört ölçümle doğrulanan bir karşılaşma yalnız kısa tahmini güncelliyor. Beş ölçüme ulaşırsa iki hesap da birer kez güncelleniyor. Arada eksik adım varsa o dizi geçersiz sayılıyor. [Panel](src/CareReading.cs) sonucu doğrulandıktan sonra, kullanılan son ölçümün zamanıyla gösteriyor. Ayrı karşılaşmaların ölçümlerini birleştirmiyor. Yalnız bu iki hesapta duyumun seçim anındaki ağırlığını koruduk. Sonucu beklerken geçen süre bu ağırlığı azaltmıyor. İki tahmin de Jako’nun kararlarından bağımsız.

**Bir ilişki nasıl gizlenir veya varmış gibi görünür?** [Yapay karşılaştırmada](tests/EarlyCourseStudy.cs) bir ipucunu pozitif, diğerini negatif farkla eşleştirdik. Uyum ilk iki satırda %80, diğerlerinde %50 idi. Gizlenen ilişkide uyumlu örneklerin uzama olasılığı %20, uyumsuzlarınki %80 idi. Böylece yalnızca uzun örneklerde beklenen uyum %50’ye indi. Yanıltıcı ilişkide uzama olasılıkları %90 ve %10 olunca uzun örneklerde beklenen uyum %90’a çıktı. İpucu tüm örneklerde rastlantı düzeyindeydi. Diğer satırlarda süre uyumdan bağımsızdı.

**Aynı üç ölçüm için ortalama kare hata.** Her satırda 32 yeni yapay dizinin her birinde 256 karşılaşmanın ardından başlangıç değerleri değiştirilerek 128 karşılaşma daha işlendi. Toplam 4.096 tahminin her biri sonucu öğrenmeden önce değerlendirildi. Başlangıç değerleri 0,42 ve 0,58’den 0,33 ve 0,67’ye geçti. Uzun örneklerde dördüncü değerin eşit ve ters yöndeki sapması ilk farkı dengeledi. Beş ölçümün sonucu hep sıfırdı.

| Örüntü | Yalnız başlangıç | Tüm üçlüler | Yalnız uzunlar | Karıştırılmış | Süre ağırlığı |
| --- | ---: | ---: | ---: | ---: | ---: |
| Kararlı | 0,001682 | 0,001127 | 0,001129 | 0,001143 | 0,001154 |
| Gizlenen | 0,001682 | 0,001127 | 0,001713 | 0,001155 | 0,001084 |
| Yanıltıcı | 0,001691 | 0,001706 | 0,002415 | 0,001718 | 0,001853 |
| Bağımsız | 0,001691 | 0,001706 | 0,001732 | 0,001739 | 0,001724 |

“Yalnız uzunlar” ilk üç ölçümdeki farkı yalnızca sonradan beş ölçüme ulaşan örneklerden öğrendi. “Karıştırılmış” sütununda her aşamada aynı sayıda örneği rastgele seçtik. Süre ağırlığında bütün üçlüleri koruyup 0,8’i exp(−süre / 30) ile çarptık. Süre 3 veya 35 simülasyon saniyesiydi. Gizlenen ilişkide en düşük ortalama hatayı süre ağırlığı verdi. Seçimin sonucu çarpıttığı iki satırda da tüm üçlüler 32 dizinin tamamında yalnız uzunlardan daha iyi sonuç verdi. İpucu bağımsızken başlangıç değeri tek başına biraz daha başarılıydı. Üçten az ölçümde seyir hâlâ bilinmiyor.

[Alex’in yeni örneklere aktarımı](https://pubmed.ncbi.nlm.nih.gov/1935007/) başlangıç düzeylerini değiştirme fikrini verdi. [Afrika grilerindeki çalışmada](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) dışkıdaki kortikosteron metabolitleri ölçüldü. [Seçici veri kaybı araştırması](https://pmc.ncbi.nlm.nih.gov/articles/PMC6114233/) başka bir alandaki istatistik sorununu ele alıyor. Kısa zaman aralıkları ve stres puanları simülasyona ait. Bunlardan hormon düzeyi veya duygusal tanı çıkarılamaz.

## Aynı stres düzeyine dönerken

0,40 ile başlayıp üç ölçüm boyunca 0,46’da kalan stres değeri tekrar 0,40’a dönebilir. [Yeni gözlemci](src/StressCourse.cs) bu örnekte +0,06 fark ölçüyor. Ortadaki üç ölçümün ortalamasından ilk ve son ölçümün ortalamasını çıkarıyor. Doğrusal değişimde sonuç sıfır. Farklı seyirler aynı sonucu verebilir.

**Ne zaman öğreniyor?** Uygun bir duyumdan ve Jako’nun kendi seçiminden sonra art arda gelen beş [beden adımının](src/Life.cs) ilkinde tahmin kesinleşiyor. Her adım bir simülasyon saniyesi sürüyor. Simülasyondaki ham stres değerini okuyoruz. Yalnızca beş ölçümü de bulunan [doğrulanmış sonuçlar](src/ReliefHistory.cs) öğrenmeye katılıyor. Bu koşul kısa deneyimleri dışarıda bıraktığı için bazı duyumlar daha çok temsil edilebilir. [Panel](src/CareReading.cs) ölçümü beşinci adıma tarihlendiriyor ve geçmiş tahmin hatalarını karşılaştırıyor. Öğrenilen değerler oturumla sınırlı. Stresi, duygu durumunu veya eylem seçimini değiştirmiyor.

**Duyumun katkısı.** İlk hesap, başlangıç değerinden doğrusal tahmin yapıyor. İkincisi buna o anki duyumun varlığını gösteren bir değişken ekliyor. Yeni katsayının karesine bir birim ceza uygulanıyor. Başlangıç düzeyi bu değişkeni tümüyle açıklıyorsa karşılaştırma yapılmıyor. İki grubun da toplam ağırlığı en az bir, etkin örnek sayısı en az altı olmalı. Geçmiş tahminler de aynı eşikleri karşılayınca hatalara göre sıfırla bir arasında bir ağırlık öğreniliyor. Panelde bu duyum için ortalama kare hatanın karekökü gösteriliyor. Her geçerli sonuçtan sonra önceki ağırlığın %97’si korunuyor. Fazladan kamera kareleri yeni deneyim sayılmıyor.

**[Yeni başlangıç düzeylerine aktarım](tests/StressCourseChecks.cs).** Her satır için 32 yeni yapay dizide önce 0,41 ve 0,59 ile, ardından 0,32 ve 0,68 ile başladık. Duyum, başlangıç değerinin 0,5’in hangi tarafında olduğunu %75 olasılıkla haber veriyordu. İlk ve son değerler hep aynıydı. Orta ölçümlere başlangıç düzeyiyle doğrusal değişen bir bileşen, gürültü ve ilgili koşullarda duyuma bağlı ±0,04 fark ekledik. Her satır geçişten sonraki 4.096 tahminin ortalama kare hatasını gösteriyor. Öğrenme devam etti.

| Örüntü | Yalnız başlangıç | Öğrenilen birleşim | Hatanın azaldığı dizi |
| --- | ---: | ---: | ---: |
| İlişki aynı kaldı | 0,001269 | 0,000091 | 32/32 |
| İlişki tersine döndü | 0,001448 | 0,000927 | 32/32 |
| İlişki kayboldu | 0,000139 | 0,000196 | 3/32 |
| Yalnız başlangıç düzeyi | 0,000049 | 0,000049 | 6/32 |
| Bağımsız rastgele fark | 0,001721 | 0,001736 | 4/32 |

İlişki tersine döndüğünde birleşik tahminin hatası ilk sekiz yeni deneyimde 0,001289 daha yüksek, son 64’ünde 0,001072 daha düşüktü. İlişki tamamen kaybolduğunda eski ipucu ortalama hatayı artırdı. 4 ve 40 Hz’de tekrarlanan bildirimlerle de tahminler ve kaydedilen duyusal bellek aynı kaldı.

**Araştırma sınırı.** [Alex’in göreli büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) ilişkiyi yeni örneklerde sınama fikrini verdi. [Afrika grilerindeki çalışma](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) tüy hasarı ve kortikosteron metabolitlerinin atılımını inceledi. [Zebra ispinozlarındaki çalışma](https://pmc.ncbi.nlm.nih.gov/articles/PMC11193425/) metabolit değişimini saatler boyunca izledi. Bu araştırmalar beş adımlık puanın biyolojik karşılığını vermiyor. Puandan hormon düzeyi, hissedilen duygu veya değişimin nedeni çıkarılamaz.

## Tanıdık bir sözcük değişimi haber verdiğinde

Tanıdık bir ses, ne görüleceği hakkında pek az bilgi verdiği hâlde **önceki görsel sonucun tekrarlanıp tekrarlanmayacağını** öngörmeye yardım edebilir mi? Tek bir algılayıcı ve yapay sözcük kodları kullandık. X çoğunlukla tekrara, Y değişime eşlik etti. İkinci yarıda tanıdık sözcüğü ilk sıradan ikinci sıraya taşıdık. Her çiftte yanına yeni bir sözcük geldi.

**[Devre ne öğreniyor?](src/SightContinuity.cs)** Model, uygun [sözcük çiftlerindeki](src/SoloVision.cs) geçmiş geçişleri tanıdık sözcüğe (bu sözcük veya diğerleri) ve önceki algı sonucuna (saptandı veya saptanmadı) göre ayırıyor. Önceki sonuç, sözcük farklı olsa bile aynı algılayıcı için uygun olan bir önceki çiftten geliyor. Her iki konum da hesaba katılıyor. Dört grup sayesinde ipuçlarının birlikte verdiği bilgiyi ayrı ayrı katkılarından ayırabiliyoruz. Olumlu sonuç, algılayıcının ilgili nesne sınıfını bildirdiğini gösteriyor. Olumsuz sonuç için de kullanılabilir gözlem gerekiyor.

Her sözcük grubunda, önceki sonuç olumluyken görülen saptama oranından önceki sonuç olumsuzken görülen oranı çıkarıyoruz. Bu iki farkın, mevcut sözcükten başlanarak hesaplanan farkına *D* diyelim. Her grubun ağırlığını *nᵢ* ile gösterelim. Dört grup için 1/*nᵢ* değerlerinin toplamı *S*, mevcut duruma uyan grubun ağırlığı *n* olsun. Önceki sonuç olumluysa düzeltme *d* = *D* / [*nS*(1 + *S*)], olumsuzsa bunun ters işaretlisi. Herhangi bir grubun ağırlığı 10⁻⁸’in altındaysa düzeltme yapılmıyor. [Bağımsız bir hesap](tests/SightBindingChecks.cs), etkileşim katsayısına birim ceza uygulayan regresyon ile yalnızca ayrı etkileri kullanan regresyonun tahminlerini birbirinden çıkararak aynı değere ulaştı.

Önceki tahmin zaten sözcük bağlamını ve görsel sırayı içeriyor. Algılayıcı, düzeltmeye ne kadar güveneceğini geçmiş hatalardan öğreniyor. Her geçmiş adım için *d* ile tahmin hatasını çarpıp ağırlıklı toplamını alıyoruz. Bu toplamı, *d*² değerlerinin ağırlıklı toplamına bir ekleyerek elde ettiğimiz sayıya bölüyoruz. Ağırlık ve olasılık sıfır ile bir arasında kalıyor. Geçmiş gözlemlerin katkısı tamamlanan 32 geçişte yarıya iniyor. Tahmin sözcük çözümlendiğinde sabitleniyor. Bekleyen veya belirsiz sonuçlar diziyi kesiyor. Yeni kamera dizisiyle hesap sıfırdan başlıyor. [Panel](src/CareReading.cs) her konuşma aralığını bir kez sayıyor ve hataları aynı aralıklarda karşılaştırıyor. Eklenen devre yalnızca oturumluk istatistik tutuyor, tepki başlatamıyor.

**[Yeni konuma aktarım](tests/SightBindingChecks.cs).** Sekiz ön denemeden sonra her biri 320 çift içeren 32 yeni rastgele dizi kullandık. Her satır, öğrenme devam ederken ikinci konumda yapılan 5.120 tahminin ortalama karesel hatasını gösteriyor. Son sütunda aynı konum ve sonuç içindeki sözcük etiketlerini karıştırdıktan sonra etkileşimi eklemenin hatayı ne kadar değiştirdiği yer alıyor. Algı sonuçlarının tüm sırası ve her sözcüğün saptama sayısı korundu. Eksi değer hatanın azaldığını gösteriyor.

| Yapay örüntü | Önceki hesap | Etkileşimle | Hatası azalan dizi | Karıştırdıktan sonra değişim |
|---|---:|---:|---:|---:|
| X tekrar, Y değişim | 0,246098 | 0,185185 | 32/32 | −0,000010 |
| İlişki tersine dönüyor | 0,244268 | 0,224389 | 32/32 | +0,000100 |
| İlişkinin yerini yalnızca sözcük alıyor | 0,168303 | 0,171833 | 1/32 | +0,000021 |
| Yalnızca sözcük | 0,165073 | 0,165070 | 6/32 | −0,000026 |
| Yalnızca son sonuç | 0,179929 | 0,179995 | 2/32 | +0,000022 |
| İki ayrı katkının toplamı | 0,220234 | 0,220305 | 2/32 | +0,000084 |
| Bağımsız | 0,255976 | 0,256039 | 6/32 | +0,000016 |

Tekrar veya değişim kuralı 0,8 olasılıkla geçerliydi. Yalnızca sözcük belirleyiciyken saptama olasılığı X için 0,8 ve Y için 0,2 idi. Yalnızca son sonuç belirleyiciyken tekrar olasılığı 0,8 idi. Bağımsız durumda saptama olasılığı 0,5 idi. Ayrı katkıları toplarken 0,2’ye X için 0,3 ve önceki olumlu sonuç için 0,3 ekledik. İlişki korunduğunda yeni konumdaki ilk çiftte ortalama hata 0,054731 azaldı. **İlişki tersine döndüğünde geçmiş deneyim başlangıçta yanıltıcı oldu.** Önceki hesaba göre hata ilk 16 çiftte 0,069339 arttı, son 80 çiftte 0,046362 azaldı.

[Alex’in tanımadığı nesnelerle yaptığı karşılaştırmalar](https://pubmed.ncbi.nlm.nih.gov/16812572/) aktarım sorusuna esin verdi. [Kargalardaki sinir hücresi kayıtları](https://pubmed.ncbi.nlm.nih.gov/27864088/) başka bir türde işitsel ve görsel ilişkileri ele alıyor. Öğrenme kuralı, sönüm ve ceza katsayısı model seçimleri. İki olası algı sonucundan birini tahmin edebilmek, Jako’nun bir sözcüğün anlamını ya da aynı ve farklı kavramlarını öğrendiğini kanıtlamıyor.

## Rahatlama ve yük artışı birbirini dengelediğinde

Yorgunluk 0,8’den 0,2’ye düşerken stres sinyali 0,2’den 0,8’e çıkıyor. İki değerin karesi de 0,6 değişiyor. Net rahatlama sıfır. İkisi de sabit kalsaydı yine sıfır çıkacaktı. [Yeni gözlem devresi](src/OpposedLoad.cs) birbirini dengeleyen kısmı ölçüyor. Bu örnekte sonuç 0,6. [Panel](src/CareReading.cs) gösterilen hassasiyette eşitlik yoksa en fazla artan ve azalan sinyalleri de isimleriyle gösteriyor.

**Ne kadarı dengelenebilir?** Rahatlama hesabına giren aynı altı [gereksinim düzeyini](src/Brain.cs) kullanıyoruz. Stres sinyaline tüy duyusu da katılıyor. Düzeylerin karelerindeki azalışları ve artışları ayrı topluyoruz. İki toplamdan küçüğü dengelenen kısım. Üst sınırı bulmak için başlangıçtaki en büyük *k* kareyi azalan gruba ayırıyoruz. Böylece hem bu grubun azalabileceği hem de geri kalanların artabileceği miktar en yüksek oluyor. *k* için 1’den 5’e kadar tüm değerleri karşılaştırıp en yüksek sınırı alıyoruz. [729 başlangıç durumunun](tests/OpposedLoadChecks.cs) her birinde 64 olası yön dağılımını tek tek hesaplamak da aynı sonucu verdi.

**Önceki hatalardan öğrenme.** [Duyu devresi](src/SensoryCircuit.cs) seçim anında iki tahmini sabitliyor. İlki geçmiş ortalamayı güncel üst sınırla kısıtlıyor. İkincisi üst sınırı, sıfırdan geçen bir doğruya en küçük kareler yöntemiyle uydurulan oranla çarpıyor. Geçmiş hatalar bu iki tahminin ağırlıklarını belirliyor. Aynı karışımı o duyuma özgü geçmişe de uyguluyoruz. İkinci bir katsayı, temel tahmini bu sonuca ne kadar yaklaştıracağımızı belirliyor. İki katsayı için de tahmin farkıyla önceki hatanın çarpımlarını ağırlıklı topluyoruz. Bu toplamı, farkların karelerinin ağırlıklı toplamına toplam ağırlığın 0,0001 katını ekleyerek elde ettiğimiz sayıya bölüyoruz. Katsayıları 0 ile 1 arasında tutuyoruz. İlk sürümde bilgi taşıyan her yeni sonuçta eski ağırlığın %97’si korunuyordu. Şimdi geçmişin zayıflama hızını [sonucun ağırlığı](#aynı-ipucu-yeniden-geldiğinde) belirliyor. İstatistikler yalnızca o oturumda tutuluyor.

**[Net yük sabitken](tests/OpposedLoadChecks.cs)** her satırda 256’şar karşılaşmadan oluşan 32 yapay dizi kullandık. Her karşılaşmanın başında ve sonunda kareler toplamı üç. 129. karşılaşmada azalan üç sinyal diğer üçüyle yer değiştiriyor. Öğrenme sürerken her dizinin 129–256. karşılaşmalarındaki ortalama karesel hatayı ölçtük. Satır başına 4.096 tahmin var. 0,0000005’ten küçük değerler sıfıra yuvarlandı.

| Dengelenen kısmı ne belirliyor? | Ortalama | Duyuma göre ortalama | Oran tahmini | Öğrenilen temel | Duyum eklenince |
|---|---:|---:|---:|---:|---:|
| Her zaman üst sınırın %35’i | 0,035002 | 0,000972 | 0,000000 | 0,000000 | 0,000000 |
| Aynı oran, sınırlar yer değiştiriyor | 0,035134 | 0,019065 | 0,000000 | 0,000000 | 0,000000 |
| Her zaman 0,6 | 0,000000 | 0,000000 | 0,020775 | 0,000000 | 0,000000 |
| Duyuma göre %15 veya %55 | 0,214847 | 0,025665 | 0,196964 | 0,198212 | 0,002127 |
| Duyumla bağ tersine dönüyor | 0,217044 | 0,128704 | 0,197102 | 0,198920 | 0,101915 |
| Bağımsız rastgele oran | 0,085544 | 0,086854 | 0,066897 | 0,067537 | 0,068248 |

İlk satırda duyum, üst sınırın hangi aralıkta olduğunu haber veriyordu. Tek başına bu bile duyuma göre ortalamayı daha başarılı gösterdi. Ortak bir oran, aralıklar yer değiştirdiğinde de sonucu açıkladı. Oranlar bağımsızken duyumu eklemek ortalama hatayı artırdı. Duyumla bağ tersine döndüğünde temel tahmine göre hata farkı ilk sekiz yeni karşılaşmada ortalama +0,365306, son 64 karşılaşmada −0,191942 oldu.

[Alex’in büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) aynı ilişkiyi yeni örneklerde inceleme fikrine esin verdi. [Zebra ispinozu kayıtları](https://pmc.ncbi.nlm.nih.gov/articles/PMC5464363/) ötüş sırasında hata sinyalleri gösteriyor. Bu çalışmalar burada hesaplanan dengeyi ölçmüyor ve model katsayılarını vermiyor. İki uç ölçümden arada neler yaşandığı veya bir duygunun hissedildiği çıkarılamaz. 4 ve 40 Hz’de yinelenen bildirimlerle de kayıtlı duyu ve duygu belleği ile seçilen eylem aynı kaldı.

## Son görüntü bir sonrakini haber verdiğinde

Görsel algılayıcı genellikle bir önceki sonucu veriyorsa doğru tahminde duyulan sözcüğün payı ne kadar? [Alex’in büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) aynı ilişkiyi yeni örneklerde inceleme fikrine esin verdi. Ayrı bir [güvercin deneyinde](https://pmc.ncbi.nlm.nih.gov/articles/PMC11450055/) bir uyaran dizisinin son öğesi tek başına birçok kuşun seçimini açıklayabildi. Türler ve görevler farklı. Burada bir nesne sınıfının algılanıp algılanmayacağını tahmin ediyoruz.

**[Devre ne öğreniyor?](src/SightContinuity.cs)** Tanıdık bir sözcüğün yanında yeni bir sözcük duyulduğunda [dil modeli](src/SoloVision.cs) tanıdık sözcüğün o konumdaki geçmişinden yararlanıyor. Her nesne sınıfı için ikinci hesap sözcüğü ve konumunu dışarıda bırakıyor. Genel algılanma sıklığını, bir önceki uygun gözlemde nesnenin algılanıp algılanmamasına göre hesaplanan sıklıkla karşılaştırıyor. İki hesap aynı geçişleri kullanıyor. Her sıklık (ağırlıklı algılanma sayısı + 0,5) / (toplam ağırlık + 1) biçiminde hesaplanıyor. Her iki başlangıç durumu görülene kadar aradaki fark *d* sıfır kalıyor.

Önceki bağlam tahmini *p* ve sonuç *y* için *d* × (*y* − *p*) değerlerinin ağırlıklı toplamını, *d*² değerlerinin ağırlıklı toplamının bir fazlasına bölüyoruz. Yeni farkı bu katsayıyla çarpıp bağlam tahminine ekliyoruz. Katsayı ve tahmin 0 ile 1 arasında kalıyor. Her katkının ağırlığı 32 tamamlanmış geçişte yarıya iniyor. Tüm ayarlar model varsayımı.

**[Yapay verilerle karşılaştırma](tests/SightContinuityChecks.cs).** %90 güvenilirlikle yaptığımız ön incelemenin ardından her satırda 32 yeni rastgele dizinin 161–320. karşılaşmalarını değerlendirdik. Her çiftte X veya Y ilk ya da ikinci sırada, yanında her defasında yeni bir sözcük var. Sonuç %80 olasılıkla bir öncekiyle aynı oluyor, değişiyor veya sözcük ipucunu izliyor (X baştaysa veya Y sondaysa algılanma bekleniyor). Bağımsız sonuçlarda iki olasılık eşit. İki ipucu birlikteyken tekrar ve sözcük olasılıklarının ortalamasını alıyoruz. Son iki satırda kural yarı yolda değişiyor. Tabloda her satır için 5.120 tahminin ortalama karesel hatası var.

| Örüntü | Sözcük bağlamı | Sıklık | Önceki sonuç | Birlikte | Bağlamdan iyi / 32 |
|---|---:|---:|---:|---:|---:|
| Tekrar | 0,239825 | 0,245309 | 0,160254 | 0,173726 | 32 |
| Dönüşümlü | 0,253551 | 0,254697 | 0,159646 | 0,166323 | 32 |
| Sözcük ve konumu | 0,160772 | 0,252137 | 0,254879 | 0,160791 | 2 |
| Bağımsız | 0,253710 | 0,253469 | 0,256212 | 0,253904 | 1 |
| İki ipucu | 0,234783 | 0,251297 | 0,231437 | 0,221470 | 32 |
| Tekrar → sözcük | 0,191217 | 0,253078 | 0,267354 | 0,196119 | 3 |
| Sözcük → tekrar | 0,248376 | 0,244402 | 0,174341 | 0,202502 | 32 |

**Sıra kontrolü.** Her sözcük, konum ve yarı için sonuçları kendi içinde karıştırdık. Sözcük sırası ve algılanma sayıları aynı kaldı. İki ipucu birlikteyken bağlam tahminine göre kazanım 0,013313’ten 0,000119’a düştü. Tekrarın yerini sözcük ipucu aldığında eski örüntü başta hatayı artırdı. İlk 16 karşılaşmada ortalama ek hata 0,031688, son 80 karşılaşmada 0,000179 oldu.

[Panel](src/CareReading.cs) her konuşma aralığına eşit ağırlık veriyor. Tahminler sonuç gelmeden sabitleniyor. Bekleyen veya belirsiz sonuç ilgili sınıfın dizisini kesiyor. Geç gelen sonuç kendi tahminini puanlayabiliyor ama daha yeni bir sonucun yerini alamıyor. Yeni kamera dizisi bu devreyi sıfırlıyor. Devre görüntü veya ses kaydetmiyor, öğrendiği ağırlıkları oturum dışına taşımıyor ve ses ya da hareket seçmiyor. Bu karşılaştırmalar sözcüklerin anlaşıldığını göstermiyor.

## Ortak ölçümün iki değişime etkisi

Beden yükü 0,8’den 0,2’ye düşüp 0,6’ya yükseldi. Rahatlamanın ardından genellikle rahatsızlık mı geliyor? Yalnızca ortadaki ölçüm bu izlenimi yaratabilir. İlk farkta eksi, ikinci farkta artı işaretiyle yer alıyor. Ölçümler birbirinden bağımsız ve varyansları eşit olsa bile ardışık ham farkların korelasyonu −0,5.

**Gözlemci ne öğreniyor?** Jako seçimini yaptıktan sonra [duyu devresi](src/SensoryCircuit.cs), [beden hesabında](src/Brain.cs) kullanılan altı başlangıç değerini alıyor. Karelerinin toplamı başlangıç yükü. Yükteki işaretli azalmayı duygusal bellekteki gibi hiperbolik tanjantla sınırlıyoruz. Pozitif değer modelde rahatlama anlamına geliyor. Önceki sonuç, yeni duyum başlamadan önce belli olmalı.

Her duyum için [beş tahmin](src/ReliefHistory.cs) aynı deneyimleri kullanıyor. İlki ortalamayı alıyor. Üç doğrusal model önceki sonucu, başlangıç yükünü veya ikisini birlikte kullanıyor. Beşincisi başlangıç tahmininden ortak tahmine ne kadar yaklaşacağını öğreniyor. Geçmişteki her tahmin için *d* ortak tahmin ile başlangıç tahmininin, *e* ise ölçüm ile başlangıç tahmininin farkı. Öğrenilen payı bulmak için *d × e* değerinin ağırlıklı ortalamasını, *d²* değerinin ağırlıklı ortalamasına 0,0001 ekleyerek elde ettiğimiz sayıya bölüp sonucu [0, 1] aralığında tutuyoruz. Her güncelleme deneyimin duyusal ağırlığını kullanıyor ve eski ağırlıkların %97’sini koruyor. Eğimler için de 0,0001 ceza katsayısı kullandık.

**[Yapay ölçümler](tests/ReliefHistoryChecks.cs).** Her satırda 32 dizinin her birindeki 256 değişimin son 128’ini sonuç geldikçe değerlendirdik. Yük 0,5 + 0,3 cos(θ) biçimindeydi. Açıyı her defasında bağımsız seçtik veya dizi boyunca 0,45 ile 1,35 radyan arasında sabit bir adımla ilerlettik. Son satırda dizi yarılandığında rastgele açılara geçtik. Beş hata sütunu 4.096 tahminin ortalama karesel hatasını, son sütun öğrenilen ortalama payı gösteriyor.

| Yük dizisi | Ortalama | Önceki sonuç | Başlangıç | İkisi | Öğrenilen | Pay |
|---|---:|---:|---:|---:|---:|---:|
| Bağımsız rastgele ölçüm çiftleri | 0,083181 | 0,084322 | 0,040520 | 0,041118 | 0,040788 | 0,162 |
| Ortak uçlu rastgele ölçümler | 0,082673 | 0,061642 | 0,040823 | 0,041393 | 0,041087 | 0,151 |
| Düzenli salınım | 0,035448 | 0,025812 | 0,026964 | 0,000009 | 0,000009 | 1,000 |
| Salınım, sonra rastgele ölçümler | 0,083027 | 0,069805 | 0,043551 | 0,049154 | 0,047099 | 0,418 |

Ortak uçlu rastgele ölçümlerde önceki sonuç 32 dizinin hepsinde ortalamadan iyi tahmin verdi. Başlangıç yüküne eklendiğinde ise yalnızca üçünde yararlı oldu. Öğrenilen pay ortalama hatayı azalttı ama tek başına başlangıç yükünü geçemedi. Düzen bozulunca öğrenilen tahmin 32 dizinin tamamında ortak tahminden, yalnızca birinde başlangıç tahmininden daha iyi çıktı.

[Panel](src/CareReading.cs) son öğrenilmiş tahmini, ölçümü ve mutlak hatayı en fazla beş saniye gösteriyor. Tipik hata, **önceki** tahminlerin ağırlıklı ortalama karesel hatasının karekökü. Hem model hem hata geçmişi için etkin örnek sayısı en az altı, toplam ağırlık en az bir olmalı. Eksik sonuç diziyi kesiyor. Duyu izi sıfırlanınca modeller siliniyor. 4 ve 40 Hz’de yinelenen bildirimlerle yapılan hesapta kaydedilen duyu devresi aynı kaldı. Gözlemci ruh hâlini ve kararları yönetmiyor.

**Kapsam.** [Zebra ispinozlarında](https://pmc.ncbi.nlm.nih.gov/articles/PMC5464363/) ötüş sırasında ölçülen hata sinyallerinin büyüklüğü, sesin bozulma olasılığına bağlıydı. [Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni durumlarda göreli büyüklükle ilgiliydi. Bu çalışmalar beklenti ve aktarım sorularına esin verdi. Afrika grisinde rahatlama ölçümü sağlamıyorlar. Buradaki bütün katsayılar model varsayımı.

## Bir sözcükten diğerine aktarım

X sözcüğü duyulduğunda görüntüdeki tanıdık örüntü birden kaybolursa Y sözcüğünde ne görüleceğini kestirmek de zorlaşır mı? [Önceki karşılaştırma](#tanıdık-bir-ipucu-zayıfladığında) her sözcüğü ve sözcüğün ikili içindeki yerini ayrı ele alıyordu.

[Yeni gözlemci](src/SightBackground.cs) önceki sözcük tahminini 1/8 ile 7/8 arasında yedi sabit görülme sıklığıyla karşılaştırıyor. Aynı görüntü sınıfı için uygun bütün sözcükler **ortak tahmine** katkıda bulunuyor. İkinci hesap, bu bilginin ne kadar işe yaradığını **her sözcük ve konum için** ayrıca öğreniyor. İki tahmin de [görüntü sonucu gelmeden kesinleşiyor](src/SoloVision.cs). [Panel](src/CareReading.cs) ortalama karesel hataları gösteriyor. İki tahmin de konuşma veya hareket seçmiyor.

**[Aktarım sınaması](tests/SightBackgroundChecks.cs).** 48 yapay dizide X ve Y sözcükleri her iki konumda da yer aldı. Yanlarında her defasında yeni bir sözcük vardı. Başlangıçta görsel algılayıcı %5 istisnayla aynı sözcük ve konum için iki karşılaşma önceki sonucun tersini verdi. 161–224. karşılaşmalarda yalnız X duyuldu ve görüntü sınıfı her defasında bağımsız olarak %25 olasılıkla belirdi. Ardından yalnız Y geri geldi. Her dizide 96 dönüşün tamamını değerlendirdik. Küçük hata daha iyi.

| Y geri gelince ne oldu? | Önceki | Aynı hesap ayrı ayrı | Ortak | Öncekiyle ortak yarı yarıya | Öğrenilen ağırlık |
|---|---:|---:|---:|---:|---:|
| X gibi %25 | 0,226888 | 0,225633 | 0,200702 | 0,209969 | 0,206943 |
| Eski örüntü | 0,058280 | 0,058818 | 0,061008 | 0,059260 | 0,059263 |
| %75 | 0,228434 | 0,226989 | 0,219733 | 0,222620 | 0,222496 |

Y ilk kez geri geldiğinde her dizide üç olası gelecek için tahminler birebir aynıydı. Y de %25’e geçtiyse ortak hesap ilk sekiz dönüşte hatayı 0,327399’dan 0,229928’e indirdi. Y eski örüntüsünü koruduysa hata 0,067818’den 0,092475’e yükseldi. Sözcüğe ve konuma özgü ağırlığı öğrenmek bu hatayı 0,075808’e indirdi. **Aktarımın bedeli tamamen ortadan kalkmadı.**

48 yeni dizide başlangıç örüntülerini, %25 veya %75 olan yeni görülme olasılığını ve Y’nin duyulmadığı süreyi değiştirdik. Y, 24, 40 veya 80 karşılaşma boyunca yoktu. İki sözcükte yeni sıklık aynı olduğunda ortak hesap 48 dizinin tamamında önceki tahminden daha iyi sonuç verdi. Y değişmediğinde 47 dizide daha kötüydü. İlk deneyde iki örüntü de baştan sona sabit kaldığında hata 48 dizinin tamamında arttı.

**Zamanlama karşılaştırması.** İki sözcük de baştan sona duyulup 161. karşılaşmada %25’e geçtiğinde son 160 karşılaşmada ortak hesabın hatası 0,210192 oldu. Aynı karşılaşmalara sonradan ortalama ağırlıkları uyguladığımızda hata 0,196090’a indi. Bu ikinci hesap geleceğin bilgisini kullanıyor. Ortak öğrenmenin bazı koşullarda yararı var. Ağırlıkların doğru zamanda değiştiği henüz gösterilemedi.

**Model varsayımları.** Her açık sonuçtan sonra adayların ağırlıkları o sonuca verdikleri olasılığa göre güncelleniyor. Ortak hesap yalnızca sözcük tahminiyle başlıyor. Her güncellemede ağırlığın 1/64’ü bir ön dağılıma dönüyor. Bu dağılımda sözcük tahmininin payı 7/8, eşit olasılığın payı 1/16, diğer sıklıkların her birinin payı 1/96. Sözcüğe özgü karşılaştırma eşit ağırlıklarla başlayıp aynı oranda yenileniyor. Yeni ağırlıklar tek bir kamera dizisi boyunca geçerli. Belirsiz görüntüler kanıt sayılmıyor. Geç gelen sonuç ilk tahmini puanlayabiliyor ve daha yeni ağırlıkları değiştiremiyor.

[Alex’in yeni örneklere aktarımı](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [birleşik özelliklerle seçim yapması](https://pubmed.ncbi.nlm.nih.gov/1395498/) bağlam değişince hangi bilginin korunduğunu inceleme fikrini verdi. Bu hesap yapay bir görsel algılayıcının sonucunu öngörüyor. Jako’nun sözcüğü anladığını kanıtlamıyor.

## Bekleme süresi geçmişin verdiği ipucunu değiştirebilir

Yapay bir örnekte sesin ardından stres ve yorgunluk aynı yönde, yüz görüntüsünün ardından ters yönlerde değişti. Duyum her sonucu doğru öngördü. Bir başka açıklama da bütün sonuçları doğru öngörüyordu. Kısa aradan sonra önceki ilişki korunuyor, uzun aradan sonra tersine dönüyordu. Süreyi ve geçmişi ayrı ayrı incelemek bu bağı gözden kaçırmıştı.

[Gözlemci](src/BodyOrder.cs) artık 21 beden ölçümü çiftinin her biri için önceki ilişkiyle bekleme süresini birlikte değerlendiriyor. İki değerin aynı yönde değiştiği, ters yönde değiştiği veya en az birinin sabit kaldığı durumların sıklığını öğreniyor. Süre, önceki ölçümün bitişinden duyumun başlangıcına kadar geçiyor. Yeni bir süre için yakın sürelerden yararlanabiliyor. Bilinen sürede önceki ilişkiyi hiç görmemişse panel karşılaştırmanın eksik olduğunu belirtiyor.

Gözlemci sonuç belli olmadan yaptığı iki tahmini eşit gözlem ağırlığıyla karşılaştırıyor. Duyuma dayalı tahminin kare hatası daha düşük olmalı. Ayrıca son karşılaştırmalarda gerçekleşen sonuca yalnızca bu tahminin yarıdan fazla olasılık verdiği örnekler aranıyor. Böyle bir isabet +1, rakibin tek başına isabeti −1, eşitlik sıfır sayılıyor. Karşılaştırılabilen her yeni sonuç önceki katkıları yarıya indiriyor. Son kontrol için toplamın 1/256’yı aşması gerekiyor. İki sayı da model varsayımı.

[Her koşulda 16 dizi](tests/BodyJointChecks.cs) kullandık. Her dizide ilk 160 gözlemden sonra gelen 160 tahmini, o sonuca göre öğrenme gerçekleşmeden değerlendirdik. Hücreler bu 2.560 örnekte **doğru tahmin / gösterilen tahmin** sayılarını veriyor. 0/0, panelin hiçbir örnekte duyuma özgü bir eğilim bildirmediğini gösteriyor.

| İlişkiyi ne öngördü? | Önceki kontroller | Ortak tahminin hatası da hesaba katıldığında | Ayrıca duyuma özgü isabet arandığında |
|---|---|---|---|
| Baştan sona iki açıklama da | 2560/2560 | 0/0 | 0/0 |
| Süreler bağımsız değişince yalnızca duyum | 2560/2560 | 2382/2382 | 2364/2364 |
| Yalnızca önceki ilişki ve süre birlikte | 52/101 | 0/0 | 0/0 |
| Değişimden sonra ikisi de öngöremedi | 57/108 | 6/12 | 6/12 |
| Duyum bu kez ters ilişkiyi öngördü | 1562/1594 | 1501/1501 | 1490/1490 |
| Süre ve geçmiş sonradan aynı isabet düzeyine ulaştı | 2560/2560 | 2560/2560 | 494/494 |

Son satırda duyum doğru sonuca hâlâ daha yüksek olasılık veriyordu. Son kontrol ilk 320 fırsatta 289 bildirime izin verdi, son 320’de hiç bildirim çıkmadı. Yalnızca duyumun güvenilir kaldığı koşulda 196 doğru tahmin de elendi. [Aynı diziyi](tests/BodyIntervalChecks.cs) 4 ve 40 Hz’de tekrarladığımızda, 40 Hz’de her anı dört kez okumak karşılaştırmayı değiştirmedi.

[Alex’in yeni büyüklük karşılaştırmalarına aktarımı](https://pubmed.ncbi.nlm.nih.gov/1935007/) örnekleri değiştirme fikrine dayanak oldu. Ayrı bir [güvercin çalışmasında](https://pmc.ncbi.nlm.nih.gov/articles/PMC1790872/) doğru seçim hem önceki şekle hem bekleme süresine bağlıydı. İki çalışma da burada modellenen stres ve yorgunluk ilişkisini ölçmüyor. Gözlemci paneldeki yorumları sınırlar. Duygusal bir nedeni kanıtlayamaz ve kararları değiştiremez.

## Tanıdık bir ipucu zayıfladığında

[Tersine dönüş karşılaştırmasında](#bir-örüntü-tersine-döndüğünde) bir sorun gördük. Tanıdık bir sözcük görsel algılayıcının sonucunu artık öngöremediğinde, tersine dönüş tahmini 48 dizinin 45’inde önceki sıklık tahmininden daha çok yanıldı. Gözlemci hatalarındaki artışı zamanında fark edebilir mi?

[Yeni hesap](src/SightPolarity.cs), tersine dönüş tahmininin sürekli %50 olasılık vermeye göre karesel hatayı ne kadar azalttığını izliyor. Her sözcük, konum ve algılayıcı için iki ağırlıklı ortalama tutuyor. Ağırlıklar sözcük 4 ve 64 kez duyulduğunda yarıya iniyor. Uzun dönem kazancı pozitifken yakın dönemin kazancı bunun yarısının altına düşerse, ayrı bir tahmin %50’ye yaklaşıyor. Karşı tarafa geçmiyor. Aralık uzadıkça düzeltmenin etkisi azalıyor. Hesap yalnızca ilk tahminin hatasından öğreniyor. Böylece düzeltme kendi kendini ödüllendiremiyor.

İki tahmin de [görüntü sonucu gelmeden kesinleşiyor](src/SightTriples.cs). Eski kayıtlara geriye dönük puan verilmiyor. [Panel](src/CareReading.cs) hataları karşılaştırıyor. İki tahmin de hareket ve seslenme kararlarından ayrı tutuluyor.

**[Yapay diziler](tests/SightPolarityChecks.cs).** İlk on bir satır önceki karşılaştırmayı tekrarlıyor. Her satırda 48 dizinin 161–320. karşılaşmalarını değerlendirdik. Her seferinde tanıdık sözcüğün yanına yeni bir sözcük geldi. Son dört satır aynı yeni rastgele başlangıç değerlerini kullanıyor. Bunların ilk üçünde 161. karşılaşmadan itibaren sonuçlar bağımsız, görülme olasılıkları sırasıyla %50, %50 ve %25. Son satırda yalnızca 81–160. karşılaşmalarda sonuçlar rastgele. Ortalama karesel hata ne kadar düşükse o kadar iyi. Son sütun, ayarlı tahminin tersine dönüş tahminine göre daha az ve daha çok yanıldığı dizi sayılarını gösteriyor. Eşitlikler hariç.

| Görsel örüntü | Uygun / net | Sıklık | Tersine dönüş | Ayarlı | Eşit dağılım¹ | Düşük / yüksek |
|---|---:|---:|---:|---:|---:|---:|
| Sabit | 7680/7680 | 0,070078 | 0,059244 | 0,061274 | 0,060375 | 0/48 |
| Tek tersine dönüş | 7680/7680 | 0,114178 | 0,106903 | 0,108393 | 0,108619 | 0/48 |
| Her 40 adımda dönüş | 7680/7680 | 0,223429 | 0,182023 | 0,182525 | 0,182207 | 2/46 |
| Düzensiz dönüş | 7680/7680 | 0,215487 | 0,181123 | 0,181667 | 0,181334 | 1/47 |
| 16 başlangıç kuralı | 7680/7680 | 0,201045 | 0,181010 | 0,181590 | 0,181169 | 2/46 |
| Bağımsız kurallar | 7680/7680 | 0,163032 | 0,162680 | 0,163111 | 0,163204 | 11/37 |
| Bağ koptu | 7680/7680 | 0,262841 | 0,264230 | 0,263336 | 0,262035 | 44/4 |
| Bağımsız %25 | 7680/7680 | 0,200198 | 0,199807 | 0,200113 | 0,199769 | 14/34 |
| Bağımsız %50 | 7680/7680 | 0,256188 | 0,254518 | 0,254517 | 0,254517 | 17/3 |
| Dönüş, %20 eksik | 3864/6097 | 0,233639 | 0,226357 | 0,226352 | 0,226357 | 17/31 |
| Dönüş, %50 eksik | 968/3822 | 0,246744 | 0,246751 | 0,246638 | 0,246680 | 23/16 |
| Kopma, yeni diziler | 7680/7680 | 0,261389 | 0,262775 | 0,262014 | 0,260745 | 41/7 |
| Kopma, %20 eksik | 3826/6073 | 0,258184 | 0,260112 | 0,259914 | 0,259243 | 32/16 |
| Kopma sonrası %25 | 7680/7680 | 0,224213 | 0,229436 | 0,229689 | 0,228785 | 24/24 |
| Bağ geri geldi | 7680/7680 | 0,124255 | 0,122473 | 0,122700 | 0,122812 | 4/44 |

¹ Her dizi bitince toplam düzeltmeyi puanlanan karşılaşmalara eşit dağıttık. Bu hesap gelecekteki bilgileri kullanıyor ve yalnızca zamanlamayı sınamaya yarıyor.

**Sonuç.** Bağ koptuğunda ayarlı tahmin 48 yeni dizinin 41’inde tersine dönüş tahmininden daha az yanıldı. Sıklık tahmini ve eşit dağıtılmış düzeltme ortalamada daha iyi sonuç verdi. Bağ sabit kaldığında ayarlama 48 dizinin tamamında hatayı artırdı. Güveni azaltmak bazen işe yarıyor. Gözlemcinin doğru anı seçebildiğini henüz gösteremedik.

**Model varsayımları.** Uzun dönem ortalaması *b* pozitifken, yakın dönem ortalaması *r* ve sözcüğün duyulma sayısıyla ölçülen aralık *g* için %50’ye yaklaşma payı *2^(−g/4) × 4b × clamp(8 × (b/2 − r), 0, 1)*. Zaman ölçeklerini ve katsayıları ön denemelerde seçtik. Bu sonuçlar bir algılayıcı simülasyonuna ait. Sözcük anlama, duygu veya biyolojik eşdeğerlik konusunda kanıt sunmuyor.

## Bir örüntü tersine döndüğünde

Tanıdık bir sözcüğün yanında yeni bir sözcük duyuluyor. Nesne algılayıcısı iki kez üst üste sinyal vermedi. Geçen sefer böyle olduğunda ardından bir sinyal gelmişti. Başka dizilerde ilişki tersine döndüyse gözlemci bu bilgiyle yeni sonucu öngörebilir mi?

[Alex göreli büyüklük karşılaştırmasını yeni örneklere taşıyabilmişti.](https://pubmed.ncbi.nlm.nih.gov/1935007/) Ayrı bir çalışmada [kea papağanlarında doğru seçeneğin değiştiği an farklılaştırıldı](https://link.springer.com/article/10.1007/s10071-021-01524-1). Buradan aktarım ve değişimle ilgili iki soru aldık. [Simülasyon](tests/SightPolarityChecks.cs) görsel algılayıcının sinyal verip vermeyeceğini tahmin ediyor. Bir Afrika grisinin sözcükleri ne kadar anladığını ölçmüyor.

**Karşılaştırma nasıl işliyor?** Son iki gözlem dört farklı dizi oluşturabilir. Bu dizilerin her birine evet veya hayır yanıtı atamanın 16 yolu var. [Yeni gözlemci](src/SightPolarity.cs) her olasılığın iki kopyasını tutuyor. Birinde ağırlık dört yanıtın da tersine döndüğü örüntüye doğrudan geçebiliyor. Diğerinde aynı örüntüde kalıyor. Bir örüntünün zayıflaması, tersinin güçlenmesini gerektirmiyor. Eşit olasılık, on iki sabit sıklık ve [önceki tahmin](#görülme-sıklığı-ve-sıra) de karşılaştırmaya katılıyor.

Gözlemciye değişimin ne zaman olduğu söylenmiyor. Görsel sonuç gelmeden tahmin sabitleniyor. Zamanı tanıdık sözcüğün duyulma sayısı belirliyor. Ek kamera kareleri yeni gözlem sayılmıyor. Eksik sonuç diziyi kesiyor. Eski kayıtlarda yeni karşılaştırma geçmişe puan vermeden başlıyor. [Panel](src/CareReading.cs) hataları ayrı gösteriyor. Bu tahminler konuşmaya veya eylem seçimine yön vermiyor.

**Yeni eşlikçiler.** Her satırda 48 dizi var. İki tanıdık sözcüğü her iki sırada da kullandık. Yanlarındaki sözcük her seferinde yeniydi. Geliştirmede kullanılanlardan farklı rastgele dizilerle, öğrenme sürerken 161–320. karşılaşmaları puanladık. Başlangıçta çoğunlukla iki önceki sonucun tersini aldık ve %5 gürültü ekledik. Düzensiz değişimler 16–64 karşılaşma arayla gerçekleşti. İki kontrol hesabı aktarılabilir ağırlığı ya yerinde tuttu ya da diğer 15 örüntüye eşit dağıttı. Düşük ortalama karesel hata daha iyi. Son sütun yeni hesabı önceki tahminle dizi bazında karşılaştırıyor.

| Örüntü | Uygun / net | Önceki | Sabit | Dağıtım | Tersine dönüş | Düşük / yüksek |
|---|---:|---:|---:|---:|---:|---:|
| Sabit | 7680/7680 | 0,070078 | 0,057684 | 0,059298 | 0,059244 | 48/0 |
| Tek dönüş | 7680/7680 | 0,114178 | 0,119825 | 0,111580 | 0,106903 | 48/0 |
| Her 40 karşılaşmada dönüş | 7680/7680 | 0,223429 | 0,224473 | 0,219533 | 0,182023 | 48/0 |
| Düzensiz dönüş | 7680/7680 | 0,215487 | 0,217235 | 0,212484 | 0,181123 | 48/0 |
| 16 başlangıç kuralı, düzensiz dönüş | 7680/7680 | 0,201045 | 0,200633 | 0,199119 | 0,181010 | 48/0 |
| Her değişimde rastgele yeni kural | 7680/7680 | 0,163032 | 0,164519 | 0,157304 | 0,162680 | 25/23 |
| 161. karşılaşmadan itibaren rastgele | 7680/7680 | 0,262841 | 0,264359 | 0,264353 | 0,264230 | 3/45 |
| Bağımsız %25 | 7680/7680 | 0,200198 | 0,199793 | 0,199801 | 0,199807 | 38/10 |
| Bağımsız %50 | 7680/7680 | 0,256188 | 0,254539 | 0,254527 | 0,254518 | 46/2 |
| Her 40’ta dönüş, %20 eksik | 3864/6097 | 0,233639 | 0,235143 | 0,234539 | 0,226357 | 40/8 |
| Her 40’ta dönüş, %50 eksik | 968/3822 | 0,246744 | 0,247136 | 0,247014 | 0,246751 | 23/25 |

**Ne aktarıldı?** Önceki evrede görülen bir dizinin, aynı sözcük ve konum için yeni evrede başka bir dizi gözlendikten sonraki ilk dönüşüne baktık. Düzensiz tersine dönüşlerin ardından bu koşulu sağlayan 791 örnekte hata 0,300634’ten 0,252282’ye indi. Kuralın yeniden rastgele seçildiği 688 örnekte ise 0,272648’den 0,273804’e çıktı. Öngörülebilirlik tamamen kaybolduğunda yeni tahmin 48 dizinin 45’inde daha kötüydü. Sonuçların yarısı gizlendiğinde 3.822 net sonucun yalnızca 968’i karşılaştırmaya uygundu.

**Varsayımlar.** Başlangıç ağırlığının yarısı önceki tahmine, dörtte biri sabit sıklıklara, sekizde biri eşit olasılığa, sekizde biri 32 kopyaya ayrılıyor. Her örüntü beklediği yanıta 15/16 olasılık veriyor. Tek başına tersine dönüş hesabında zıt ağırlıkların farkı için yarılanma süresi 16 karşılaşma. Eşit olasılığa doğru sönüm için bu süre 64, başlangıç dağılımına dönüş için 256 karşılaşma. Yeni hesabın payı *n / (16 + n)*. Burada *n*, ağırlığı 256 karşılaşmada yarıya inen uygun gözlemlerin toplamı. Bu değerleri ön karşılaştırmalarda seçtik.

## Geçen süre neyi haber veriyor

Simülasyonda ses hep son beden ölçümünden yarım saniye sonra geldi. Yüz için bu aralık hep iki saniyeydi. Sesin ardından stres ve yorgunluk aynı yönde, yüzün ardından zıt yönlerde değişti. Duyum her sonucu doğru öngördü. Yalnızca geçen süreye bakmak da aynı sonucu verdi.

[Oturum içindeki gözlemci](src/BodyOrder.cs) yedi beden sinyalinin oluşturduğu 21 çift için iki tahmini karşılaştırıyor. Süreyi duyumun başladığı ana kadar ölçüyor. Geçmiş gözlemlerin ağırlığını eşitleyip iki tahmini o anda sabitliyor. İkisini de aynı sonraki sonuçla değerlendiriyor ve ardından bu sonuçtan öğreniyor. [Panel](src/CareReading.cs) hangi yönün daha sık görüldüğünü ancak duyumun üstünlüğü hem uzun hem yakın geçmişte destekleniyorsa bildiriyor. Değişimin büyüklüğünü özetleyen ayrı satır görünür kalıyor. Oturum geçmişi bulunmayan eski tahminlerde sıranın etkisinin bilinmediği ayrıca yazıyor.

| [Yapay dizilerin](tests/BodyIntervalChecks.cs) ikinci yarısı | Süre kontrolü öncesinde doğru / gösterilen | Süre kontrolüyle doğru / gösterilen |
|---|---:|---:|
| Duyumla süre birlikte değişti | 1.920 / 1.920 | Bildirim yok |
| Süreler karıştı, duyum sonucu öngörmeye devam etti | 1.920 / 1.920 | 1.803 / 1.803 |
| Duyumlar karıştı, süre sonucu öngörmeye devam etti | 50 / 103 | Bildirim yok |
| İkisi de sonuçtan bağımsızdı | 59 / 115 | 6 / 9 |
| Süreler bağımsızken duyumla sonuç arasındaki bağ tersine döndü | 1.176 / 1.227 | 1.171 / 1.195 |

Her satırda 12 ayrı dizi var. Her birinde ilk 160 bölümün ardından gelen 160 bölüm boyunca öğrenme sürdü. Bağ tersine döndüğünde yanlış sayısı 51’den 24’e düştü. Beş doğru bildirim de kaybedildi. Rastlantısal eşleşmeler hâlâ görülebiliyor. Tekrarlanan süreler milisaniyeye yuvarlanıyor. Yeni sürelerde komşu örnekler kullanılıyor ve sürenin iki katına çıktığı aralık sekiz basamağa ayrılıyor. Kısa dönem hesabında her puanlamada eski katkıların ağırlığı yarıya iniyor. Bu sayılar mühendislik tercihi. Karşılaştırma yalnızca oturum belleğinde tutuluyor ve hareket seçimine aktarılmıyor.

Alex, göreli büyüklük karşılaştırmasını yeni örneklere taşıyabilmişti. [Pepperberg, 1991](https://pubmed.ncbi.nlm.nih.gov/1935007/). Burada süreleri ve duyumları karıştırma fikri bu aktarım sorusundan geldi. Güvercinlerle yapılan ayrı bir çalışmada başka ipuçları sonucu haber verdiğinde sürenin etkisi azaldı. [McMillan ve Roberts, 2013](https://pubmed.ncbi.nlm.nih.gov/23627800/). Bu çalışmalar bir Afrika grisinin simülasyondaki beden değişimlerini nasıl hissedeceğini göstermiyor.

## Konduktan sonra ayaklar neden kaydı

İniş sırasında bir telek diğer kuşun başına sürtündü. Sonraki kaymanın kaynağı farklıydı. Model suya eğilirken kuyruğu, artık hareketsiz duran diğer gövdenin sağ kenarına ulaştı. İniş sonrası esnemeyi devre dışı bıraktığımız altı denemede ilk örtüşme yalnızca 0,16–0,68 pikseldi. [Önceki sürümde](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/835d1d6a33923c556a8885a91ffcfe7b0fe4a67a) telekler uçuşta esneyebiliyordu. Parmaklar dalı kavrayınca telekler yalnızca eski şekillerine dönebiliyordu. Sonraki temas bütün gövdeyi yana kaydırıyordu.

Artık yakın zamana ait bir tutuş ölçümü ve diğer kuşun ölçülmüş gövde parçaları varsa [yerleşim hesabı](src/RoomTravel.cs), [kuyruk teleklerinin](src/TailFeathers.cs) bu kenardan sıyrılacak kadar esneyip esneyemeyeceğini denetliyor. Hareket yolunu piksele yuvarlamadan önce ve sonra kontrol ediyor. Tek başına kaba bir kanat sınırı esnemeyi başlatamıyor. Yer hâlâ yetersizse tutuş noktası kayabiliyor.

| İniş sırasında diğer gövdenin hareketi | Önceki sürümde 471 ms sonunda ayak kayması, 24 / 30 / 60 Hz | Şimdi 941 ms boyunca |
|---|---:|---:|
| 1 piksel sola | 1 / 1 / 1 piksel | 0 / 0 / 0 piksel |
| 3 piksel sola | 3 / 4 / 3 piksel | 0 / 0 / 0 piksel |

[Sabit bir dala inişi altı kez simüle ettik.](tests/FlightRecoveryChecks.cs) Tablodaki sıfır, ayak referans noktasının her ölçümde iniş noktasına en fazla 0,000001 piksel uzakta kaldığını gösteriyor. Yük altındaki kareyi yeniden çizince telek yüzeyleri değişmedi. Burada yalnızca konumu ölçtük. Açık oturuma ve kararlara dokunmadık.

[Dickinson ve çalışma arkadaşları](https://pmc.ncbi.nlm.nih.gov/articles/PMC10170200/) farklı türlerin kuyruk teleklerini iki destek arasında bükerek karşılaştırdı. Bu çalışma, teleğin esnemesiyle gövdenin hareketini ayrı ele almamıza yardımcı oluyor. Toplam 12° esneme payı, 180°/s hız sınırı ve 70 ms gevşeme süresi model varsayımları. Bu temas için Afrika grisine özgü ölçümümüz yok.

## Diğer kuş iniş sırasında yer değiştirince

[Diğer kuşu temsil eden altı dikdörtgeni](tests/FlightRecoveryChecks.cs) iniş sırasında bir piksel sola kaydırdık. 30 Hz’de gövde başın kenarından uzaklaşırken bir kuyruk teleği o kenara doğru döndü. Eski temas hesabı inişi durdurmak için kuşun tamamını yukarı kaldırdı. Aynı silueti üç piksel sola kaydırınca 24 Hz’de daha büyük bir geri sıçrama ortaya çıktı.

İki kaymayı da 24, 30 ve 60 Hz’de [önceki](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/0ba13b7c8c7a02d0830c18ccbd41d1903957a6b6) ve [yeni hesapla](src/TailTangent.cs) karşılaştırdık. Altı bölge 1,90 saniye geçtikten sonra 240 ms içinde birlikte tam piksellerle ilerliyor. Dal sabit. 1,90–2,42 saniye arasında gövde merkezinin bir önceki dikey adımı ne kadar geri aldığını ölçtük. Son sütunda gövde merkezinin iki komşu kareyi birleştiren çizgiden ne kadar saptığı görülüyor.

| Sola kayma | Kare hızı | Dikey geri sıçrama (piksel) | Sapma (piksel) |
|---|---:|---:|---:|
| 1 piksel | 30 Hz | 3,80 → 0 | 6,46 → 4,72 |
| 3 piksel | 24 Hz | 10,21 → 0 | 10,76 → 3,04 |

Diğer dört koşuda iki hesapta da dikey geri sıçrama görülmedi. Teleğin aynı bölümü dönüşten önce ve sonra aynı açık kenarın iki yanına uzanmalı. [Temas hesabı](src/RoomTravel.cs) gövdenin dışa doğru hareketini ancak tüm gövde iki aşamada da engellere girmeden geçebiliyorsa sürdürüyor. Kontrol piksele yuvarlamadan önce ve sonra yapılıyor. Yana düzeltme ne telek şeridinin genişliğini ne de ilk dikey düzeltmeyi aşabiliyor. İniş sürerken gereğinden fazla yana kayan gövde için daha yakın bir boşluk da sınanıyor. [Geometri kontrolleri](tests/FlightBendChecks.cs) iki izdüşümde de alınan yolu sınırlıyor.

**İnişten sonra ne oldu?** Altı koşuda da ayak referans noktası dala tutunduktan sonraki ilk sekiz karede sabit kaldı. 60 Hz’de bu süre yalnızca 133 ms. Bu yüzden her koşuyu uçuş bittikten sonra 471 ms boyunca izledik. İlk kayma 400–467 ms arasında ortaya çıktı. Temas hesabı her kaymayı diğer gövdenin izdüşümüyle örtüşmeye bağladı. Diğer gövde o sırada durmuştu.

| Diğer gövde | Ayak referans noktasının sağa kayması, 24 / 30 / 60 Hz |
|---|---:|
| 1 piksel sola | 1 / 1 / 1 piksel |
| 3 piksel sola | 3 / 4 / 3 piksel |

30 Hz’de kayma diğerlerinden bir piksel fazlaydı. [Daha uzun gözlemde](research.tr.md#konduktan-sonra-ayaklar-neden-kaydı) kuş öne eğilirken kuyruğun izini sürdük. Temas hesabı her bildirilen konumu denetliyor. İki bildirim arasında diğer gövdenin izlediği yolu bilmiyoruz. [*Forpus coelestis* türüyle yapılan araştırmada](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) tünek üzerindeki kuvvetler ölçüldü. Buradaki yapay koordinatlardan bir Afrika grisinin parmak kuvveti veya kavrama kalitesi çıkarılamaz. Canlı oturuma ve kararlara dokunmadık.

## Görülme sıklığı ve sıra

Tanıdık bir sözcüğün yanına her seferinde başka bir sözcük geliyor. Görsel algılayıcı dört karşılaşmadan birinde sinyal veriyor. Son iki sonucun sırası, bir sonrakini tahmin etmeye yardımcı olur mu? [Alex, büyüklük karşılaştırmasını yeni örneklere aktarabildi.](https://pubmed.ncbi.nlm.nih.gov/1935007/) *The Alex Studies* kitabındaki aktarım sorusu, eşlik eden sözcüğü değiştirmemize esin verdi. Burada yalnızca algılayıcının sinyal verme olasılığını ölçüyoruz. Bu ölçüm, sözcüğün anlaşıldığını göstermez.

[Karşılaştırmada](src/SightPatterns.cs) başlangıç ağırlığının yarısı önceki sıra tahminine, kalanı eşit olarak 1/24, 3/24, …, 23/24 değerlerindeki on iki sabit sıklığa gidiyor. Tüm tahminler sonuç gelmeden kesinleşiyor. Sırayla gelen her sonuçta ağırlıkları o sonuca verdikleri olasılıkla çarpıp toplamlarını yeniden bire getiriyoruz. Aynı sözcük 256 kez duyulduğunda hem başlangıç ağırlıklarına olan fark hem de eski gözlemlerin katkısı yarıya iniyor. Geçerli gözlemlerin ağırlıklı sayısını sabit sıklıkların toplam ağırlığıyla çarpıp *s* değerini buluyoruz. Eski tahmini ağırlıklı ortalamaya doğru *s / (16 + s)* oranında kaydırıyoruz. Bunlar ön denemelerde seçilen sayısal varsayımlar.

[Denemede](tests/SightPatternChecks.cs) iki sözcük iki farklı konumda karışık sırayla geliyor. Her satırda yeni başlangıç değerleriyle 64 koşu var. Sonuçlara %11 gürültü eklediğimiz 16 kural için kural başına 16 koşu yaptık. Öğrenme sürerken 161–320. karşılaşmalardaki ortalama karesel hatayı karşılaştırdık. Küçük değer daha iyi. Tersine dönüş 161. karşılaşmada başlıyor. “Değişim” aynı dizide iki gözlem önceki sonucun tersini almak demek. Eksik gözlem diziyi kesiyor. Son sütun hatanın düştüğü ve yükseldiği koşu sayılarını gösteriyor.

| Algılama | Kullanılabilir / net | Sıra | Sıklık da eklenince | Düştü / yükseldi |
|---|---:|---:|---:|---:|
| %5 | 10240/10240 | 0,052299 | 0,050972 | 63/1 |
| %95 | 10240/10240 | 0,052251 | 0,050823 | 64/0 |
| %25 | 10240/10240 | 0,195154 | 0,192350 | 63/1 |
| %50 | 10240/10240 | 0,253993 | 0,254122 | 25/39 |
| %5 → %50 | 10240/10240 | 0,277491 | 0,278803 | 3/61 |
| %95 → %50 | 10240/10240 | 0,275329 | 0,276479 | 4/60 |
| %5 → %95 | 10240/10240 | 0,108825 | 0,105975 | 60/4 |
| %81 → %17 | 10240/10240 | 0,192038 | 0,190836 | 49/15 |
| Değişim %95 | 10240/10240 | 0,070419 | 0,070473 | 0/64 |
| Değişim %95 → %5 | 10240/10240 | 0,112297 | 0,112237 | 27/37 |
| Değişim %95 → %50 | 10240/10240 | 0,260458 | 0,260595 | 7/57 |
| Her 40 karşılaşmada tersine dönüş | 10240/10240 | 0,221665 | 0,222453 | 2/62 |
| Tersine dönüş, %20 eksik | 5326/8240 | 0,139826 | 0,140068 | 16/48 |
| Tersine dönüş, %50 eksik | 1301/5105 | 0,173623 | 0,175292 | 10/54 |
| 16 kural | 40960/40960 | 0,125502 | 0,125495 | 61/195 |
| %25, %20 eksik | 5326/8240 | 0,195506 | 0,193433 | 54/10 |
| %25, %50 eksik | 1301/5105 | 0,193714 | 0,192762 | 38/26 |

Algılama olasılığı %25’te sabitken 64 koşunun 63’ünde hata azaldı. Sonuçların yarısı gizlenince 5.105 net gözlemin yalnızca 1.301’inde önceki iki sonuç biliniyordu. Karşılaştırma yapılamadığında kullanılan ortak tahmini de katarak tüm net gözlemlere baktık. Sabit olasılıkta hata 0,195433’ten 0,195190’a düştü. Aynı boşluklarla sıra ilişkisi tersine döndüğünde ise 0,198330’dan 0,198756’ya yükseldi. [Panel](src/CareReading.cs) iki hesabın hatasını ayrı gösteriyor. İkisi de davranış seçimine katılmıyor.

[Eski kayıtlardaki](tests/SightTripleChecks.cs) sıra modeli korunuyor. Yeni hesap geçmişe gözlem eklemeden başlıyor. Her uygun sözcük, konum ve algılayıcı için 13 ağırlıkla bir ağırlıklı gözlem sayısı saklıyor. Geç gelen sonuç kendi tahmininin hatasına katılıyor, bu yeni durumu geriye dönük değiştirmiyor.

## Son iki değişim bir sonrakini açıklıyorsa

Yapay bir dizide panel stres ve yorgunluğun değişimi hakkında 1.440 doğru bildirim verdi. O anki duyumu hiç kullanmayan bir tahmin de aynı başarıyı gösterdi. İkisi de sırayı öğrenmişti.

İki değer aynı yönde değiştiğinde **A**, en az biri sabit kaldığında **B**, zıt yönlerde değiştiğinde **C** diyelim. A B C A C B dizisi tekrarlandığında A’dan sonra hem B hem C gelebilir. Ama C ve ardından A geldiyse sonraki işaret hep C olur. Her işaret yalnızca bir gözlem sürer.

[Oturum belleği](src/BodyOrder.cs) artık 21 ölçüm çiftinin her birinde duyumun tahminini önceki iki işaretin dokuz olası sırasıyla karşılaştırıyor. İki hesap aynı koşulları sağlayan gözlemleri kullanıyor. Güncellenen satırın eski ağırlığı %5 azalıyor. Her sonuca yarım oy eklemeden önce satırların ağırlıklarını eşitliyoruz. İlk kez karşılaşılan bir geçişte karşılaştırma yalnızca son işarete dayanıyor ve [panel](src/CareReading.cs) sıklık yorumu yapmıyor. Eksik veri diziyi kesiyor. Tahminleri yeni sonucu öğrenmeden önce puanlıyoruz. Bu karşılaştırma ruh hâlini, hareketi veya kararları etkilemiyor.

**[Sıra değişince](tests/BodyTransitionChecks.cs).** Her satır için 12 yapay denemede ilk 180 gözlemden sonra öğrenme sürerken sonraki 180 gözlemi puanladık. Sayılar 2.160 fırsatta doğru bildirim sayısını ve toplam bildirim sayısını gösteriyor. Çizgi, bildirim yapılmadığı anlamına geliyor. Önceki kontrol başlangıç durumunu, son değişimi ve aynı işaretin kaç gözlem sürdüğünü zaten hesaba katıyordu.

| Sonraki gözlemler | Önceki kontrol | İki değişimle |
|---|---:|---:|
| Aynı dizi sürdü | 1.440 / 1.440 | — |
| Duyumlar karıştı, bağ korundu | 1.440 / 1.440 | 1.335 / 1.335 |
| Duyumlar karıştı, beden dizisi korundu | 44 / 145 | — |
| Duyumlar karıştı, A ve C yer değiştirdi | 918 / 983 | 876 / 876 |
| Duyumlar ve sonuçlar ayrı ayrı karıştı | 53 / 166 | 1 / 4 |

Bağ korunduğunda ek karşılaştırma 105 doğru bildirimi de eledi. Bağımsız karıştırmada üç yanlış kaldı. Ayrı bir denemede 4 Hz’deki tahminlerle 40 Hz’de her kareyi dört kez okuduğumuzdaki tahminler aynıydı. Yapay ölçümler neden sonuç ilişkisini veya bir kuşun ne hissettiğini kanıtlamıyor.

*The Alex Studies* farklı sunumlarda neyin korunduğunu sormamıza yol açtı. [Alex’in göreli büyüklük çalışmasında](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni örnekler kullanıldı. [Dört güvercinle yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/36650396/) renk dizisinde zamanın ve geri bildirimin etkisi incelendi. Dokuz olasılık ve ağırlıklandırma bizim model seçimlerimiz.

## Kuyruğun genişliği

[Önceki geçişte](#doğru-çizgi-köşeyi-kestiğinde) kuyruk tüyleri başı geçmiş olsa bile kuyruğu çevreleyen dikdörtgen gövdeyi biraz daha yana itiyordu. Kısa aralıkla başlayan 24 Hz örneğinde eski düzeltme 21,5 pikseldi. Ekrana 22 piksel olarak yansıyordu. Ölçülen bütün tüy şeritlerini kurtaran [en küçük tam piksel kayması](src/TailTangent.cs) ise 20 pikseldi. Böylece temas çözülürken hesap ve çizim aynı noktadan başlıyor. İki yol parçası da engellerden uzak kalmalı ve toplamları yuvarlamadan önce de sonra da ilk yol uzunluğunu aşmamalı.

| İlk aralık kısa | Yatay geri dönüş (px) | Yukarı sıçrama (px) | İki boyutlu sapma (px) |
|---|---:|---:|---:|
| 24 Hz | 1,12 → 0,13 | 0 → 0 | 4,78 → 3,52 |
| 30 Hz | 0,81 → 0,38 | 0,87 → 0 | 5,64 → 4,04 |

[İniş kontrolü](tests/FlightRecoveryChecks.cs) 12 sabit hızın yanında altı hızda normal sürenin %80’i ve %120’si kadar aralıkları iki sırayla da deniyor. 24 geçişin hepsinde ayak referans noktası inişten sonraki sekiz ölçümde sabit kaldı. Önceki notlarda üç inişteki toplam 24 ölçümü yanlışlıkla tek bir inişe yazmıştık. [Ölçümler](tests/FlightBendChecks.cs) aynı 1,90–2,42 saniye aralığını kapsıyor. Sabit 17 Hz’de 2,38 piksel yatay geri dönüş sürüyor. Ayrı bir çalıştırmada 12 ek hızda iki sıra da aynı kontrolleri geçti. Hareketli bir komşunun etkisi ayrı bir soru.

## Doğru çizgi köşeyi kestiğinde

24 Hz’de gövde 11,30 piksel alçaldıktan sonra 9,21 piksel yukarı sıçrıyordu. Yeni [geçişte](tests/FlightRecoveryChecks.cs) önce 11,30, ardından 3,79 piksel alçaldı. Her iki geçişte de kuyruğun altındaki baş sabitti. Uçuş hedefi değişmedi.

İki açık konumu birleştiren doğru, aradaki köşeyi kesebiliyor. [Temas hesabı](src/RoomTravel.cs) tüyün dışa doğru kayabileceğini doğruladığı hâlde gövdenin alçalmasını tersine çeviriyorsa artık [ikinci bir yol](src/TailTangent.cs) denetleniyor. Her parçanın ekrandaki izdüşümü önce eski yüksekliğinde yana, sonra yeni konumunda dikey yönde ilerleyebilmeli. Yalnızca kuyruk tüylerinin şeritleri bu yolla engellenmiş bir çapraz geçişin yerine geçebiliyor. Diğer parçaların çapraz yolu da açık kalmalı. İki bölümün toplamı, gövde merkezinin ilk düzeltmeyle aldığı yolu yuvarlamadan önce de sonra da aşamıyor. Bu, iki örnek arasındaki geometriyi denetliyor. Araya görüntü eklenmiyor.

[Karşılaştırma](tests/FlightBendChecks.cs) aynı yapay geçişte 1,90 ile 2,42 saniye arasını 12 sabit güncelleme hızında kapsıyor. 24 Hz’de iki boyutlu en büyük sapma 10,51 pikselden 4,41 piksele indi. Yatayda geri alınan yol 0,98 pikselde kaldı. On iki hızda da bu aralıkta en büyük dikey geri dönüş 0,022 pikseli aşmadı. Her inişte sonraki sekiz duruş boyunca tutuş korundu. Canlı oturumdaki belirli bir karşılaşma hakkında buradan sonuç çıkaramayız.

**[9b79abf](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/9b79abf8aa00bb900a5629a3418496ea454384bd) sürümünde değişken aralıklar.** Ayrı deneme ortamında `ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{24,40,60},-.2)` çağrısını ve ardından ayrı bir çalıştırmada `new[]{30,50,68}` dizisini kullanın. Kısa aralık önce geldiğinde ortalama 24 Hz’de yatayda 1,12 piksel geri dönüş ve iki boyutta 4,78 piksel sapma ölçüldü. Ortalama 30 Hz’de dikey geri dönüş 0,87 pikseldi. İki seri de ilk başarısız hızda durdu. Aralıkların sırası `+.2` ile ters çevrildiğinde altı kontrol geçti. Eşikler bu düzene özgü.

## Kuyruk tüyü köşeyi dönerken

17 Hz’de kuyruk sabit duran komşunun başını sıyırırken gövde alçalmaya devam etti. [Önceki geçişte](#konmadan-önce-gözden-kaçan-sıçrama) gövde aynı köşede 12,44 piksel yukarı sıçramıştı. Bunun bir bedeli var. Aynı aralıkta yatayda geri alınan en uzun mesafe 1,64 pikselden 2,38 piksele çıktı. Artık iki ekseni birlikte denetliyoruz.

| Saniyedeki güncelleme | Dikeyde geri alınan yol, önce → sonra (piksel) | İki boyutlu sapma, önce → sonra (piksel) |
|---|---:|---:|
| 17 | 12,44 → 0,00 | 15,63 → 7,22 |
| 24 | 10,21 → 9,21 | 10,84 → 10,51 |
| 30 | 3,81 → 1,81 | 6,48 → 5,60 |

[İki eksenin ölçümü](tests/FlightBendChecks.cs) aynı yapay uçuşun 1,90 ile 2,42 saniye arasındaki bölümünde, ekran kaydırması yuvarlandıktan sonraki gövde merkezini izliyor. Geri alınan yol, bir adımda katedilen mesafenin sonraki adımda ters yönde gidilen kısmı. Sapma ise önceki ve sonraki konumun orta noktasına uzaklık. Her sütun kendi en yüksek değerini gösteriyor. **Uçuşun tamamında** 17 Hz’de dikeyde geri alınan en uzun yol hâlâ 1,88 piksel.

Tüy zaten dışa doğru kayıyorsa [geometri hesabı](src/TailTangent.cs) köşeden geçen ve kuyruğu hareketin hem başında hem sonunda engelin dışında tutan bir doğru arıyor. Kesirli konumla ekrana yuvarlanan konum ayrı ayrı denetleniyor. Daha küçük bir düzeltmenin kabulü için gövdenin o adımda daha fazla yol almaması ve hareketin tamamının bütün katı yüzeylerle tekrar kontrol edilmesi gerekiyor. [Temasın etkisi azalırken](src/RoomTravel.cs) artık gövde engellenmişken serbest rotanın ne kadar ilerlediği de hesaba katılıyor. Hızlı alçalışta hafif bir sürtünmeden sonra bu pay eksik kalıyordu.

[İniş kontrolü](tests/FlightRecoveryChecks.cs) artık 17 ile 144 Hz arasında dokuz farklı hızda çalışıyor. Dokuzunda da iniş tamamlandı ve sonraki sekiz duruşta tutuş korundu. Ayak referans noktasının en yüksek hızı 68 Hz’de 509,88’den 432,64 piksel/sn değerine, 90 Hz’de 513,67’den 438,57’ye, 144 Hz’de 537,55’ten 486,41’e indi. 500 piksel/sn sınırı bu düzene özgü. Bu sürümde 24 Hz’de belirgin sıçrama sürüyordu. Sadece temas mekaniğini değiştirdik. Uçuş kararı vermedik ve canlı oturuma dokunmadık.

## Konmadan önce gözden kaçan sıçrama

Ayaklar dala ulaştı ve sonraki sekiz duruşta da tutuş korundu. Birkaç kare önceyse gövde 12,44 piksel yukarı çıkıp hemen 18,76 piksel aşağı inmişti. Bu iki ölçüm **aynı geçişten** geliyor. Saniyede 17 kez güncellenen [ayrı bir düzende](tests/FlightRecoveryChecks.cs) kuyruk, altı parçayla temsil edilen sabit bir komşunun başını sıyırıyor. İnişin tamamlanması ve tepe hızının 500 piksel/sn altında kalması, bu sıçramanın gözden kaçmasına yol açmıştı.

[Yeni ölçüm](src/FlightBend.cs) geçiş engellense veya kuş geri dönse bile gövdeyi çevreleyen dikdörtgenin ekrandaki merkezini izliyor. Üç ardışık karede ilk ve son konumu birleştiriyoruz. Ortadaki karenin yüksekliğini, o an için doğru üzerindeki yükseklikle karşılaştırıyoruz. Aşağı yön pozitif. İkinci adımın ilk adımın ne kadarını geri aldığını da ayrıca ölçüyoruz. Hızlanarak alçalan bir gövdede yön hiç değişmeden büyük bir sapma görülebiliyor.

Başlangıçtan 2,118 saniye sonra serbest rotadaki ayak referans noktası önceki kareye göre 14,89 piksel alçalmıştı. [Temas hesabı](src/RoomTravel.cs) bu tek karede konumu 27,39 piksel yukarı düzeltti. Sonraki kareye bu düzeltmenin 24,11 pikseli taşındı.

| Güncelleme | En büyük sapmadaki iki adım (piksel) | Sapma (piksel) | Önceki temas ve yeni yerleşimin toplam payı (piksel) | Yuvarlama öncesi geri alınan yol (piksel) |
|---|---:|---:|---:|---:|
| 17 Hz | −12,44 ve +18,76 | −15,60 | −15,34 | 12,10 |
| 30 Hz | +9,05 ve −3,81 | +6,43 | +6,08 | 3,53 |
| 60 Hz | −5,78 ve +1,41 | −3,60 | −3,14 | 0,98 |

17 Hz’de sapmaya serbest rotanın katkısı +1,00 piksel, duruşun −0,63 ve yuvarlamanın −0,63 pikseldi. [Bağımsız hesap](tests/FlightBendChecks.cs) 4.374 farklı geometride bu payları ayırdı. 60 Hz’lik geçişte her iki kareden birine bakınca en büyük mutlak sapma 8,31 pikseldi. Aynı geçişi baştan 30 Hz’de hesaplayınca 6,43 piksel çıktı.

**İlk ölçüm [fc9f83f](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/fc9f83f99df3505561a620d07476d0e7f3a52aba)**

Ek seriyi deneme ortamında `ResidentOverflightChecks(MeasuredVisitor(dir,-18,-8),LandingEdge.Tail,new[]{34,120,68})` ile tekrarlamak mümkün. Ayak referans noktasının hızı 68 Hz’de 509,88 piksel/sn değerine ulaştı. Bu geometri için mevcut sınır 500 piksel/sn. 2,176 saniyede biten aralıkta yeni bir dikey düzeltme yoktu. Aşağı yönlü hızın 205,73 piksel/sn kadarı serbest alçalmadan, 304,02 piksel/sn kadarı da önceki düzeltmenin çözülmesinden geldi. Bu payları ardışık iki `Path` ve iki `Carry` değeri arasındaki farkları 68 ile çarparak bulduk.

[Panel](src/CareReading.cs) o anki veya son geçişi gösteriyor. Ölçüm uçuşu yönlendirmiyor. [Agapornis roseicollis ile yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/40260591/) uçuş rotası ve tüneğe uygulanan kuvvet birlikte ölçülmüş. Modeldeki piksellerden kavrama kuvvetini, Afrika grileri için biyolojik bir hız sınırını veya canlı oturumda ne yaşandığını çıkaramayız.

## Yaklaşma hızının gizlediği dönüş

Mesafe 25 ms içinde 6 pikselden 4 piksele düştü. Bir örnekte ayak izdüşümü düz ilerledi, birinde yukarı, diğerinde aşağı saptı. Üçünde de [yaklaşma hızı ve iki noktanın payları](#mesafe-hangi-uçtan-kapandı) aynıydı. Bunları nasıl ayırt edebiliriz?

[Gözlemci](src/FlightTiming.cs) ilk uçuş mesafesinin %5’i kadar yarıçapı olan dairenin dışındaki son iki ölçümü kullanıyor. Ayak izdüşümüyle iniş noktasının hızını ve yönünü ayrı ayrı hesaplıyor. Sonraki ölçüm dairenin içindeyse geçen süre boyunca bu hız ve yön korunsaydı iki noktanın nerede olacağını hesaplıyor. Tablodaki sapma, ölçülen konumdan beklenen konumun çıkarılmasıyla bulunuyor. Pozitif değerler ekranda sağa ve aşağı yönü gösteriyor.

| [Yapay yaklaşım](tests/ApproachResidualChecks.cs) | Yaklaşma hızı | Ayak yatay | Ayak dikey | İniş noktası, iki eksen |
|---|---:|---:|---:|---:|
| Düz | 80 piksel/sn | 0 | 0 | 0 |
| Yukarı | 80 piksel/sn | +0,80 | −2,40 | 0 |
| Aşağı | 80 piksel/sn | +0,80 | +2,40 | 0 |

648 ayrı geometride tahminden sonra iki hızı birbirinden bağımsız değiştirdik. Yönü ve iki ölçüm aralığını da çeşitlendirdik. 144 örnekte aynı yöndeki eşit değişimler göreli konumda birbirini götürdü. Başka 144 örnekte zıt yönlü değişimler göreli sapmayı ikiye katladı. Önceki dış ölçüm eksikse, iki dış ölçüm arasında 180 ms’den fazla süre varsa veya daireden çıkar çıkmaz yeniden giriş görülürse yalnızca iki noktalı ölçüm korunuyor.

**Yuvarlama ne kadar fark yaratabilir?** Eşit aralıklarla 91,5, 94,5 ve 97,5 pikselden geçen bir nokta 92, 94 ve 98 pikselde görünebilir. İlk adıma göre son konum 96 olmalıydı. Yalnızca yuvarlama +2 piksel sapma yarattı. Her konum en yakın tam piksele yuvarlanıyorsa ve yeni aralığın önceki aralığa oranı *r* ise üç hatanın katsayıları *r*, −(1 + *r*) ve 1 olur. Her noktanın her ekseninde sınır 1 + *r* pikseldir. Hata sınırlarının 576 birleşimini kontrol ettik. İki noktanın farkı alındığında sınır iki katına çıkabilir.

**[Yapay inişlerde](tests/RelativeApproachChecks.cs)** karşılaştırmaya uygun 72 yaklaşımın tamamında iniş noktası önceden durmuştu. Ayak izdüşümü yatayda sabit hız tahmininin 0,473–0,634 piksel gerisinde kaldı. Bu örneklerde daireye girişte dikey sapma görülmedi. Bu sonuç, uçuşun başka bir aşamasında veya çalışan uygulamada sıçrama ihtimalini dışlamıyor.

[Panel](src/CareReading.cs) inişten sonra sapmalarla olası yuvarlama payını gösteriyor. [Bhagavatula ve Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan tüneğe konan sevda papağanlarında hareket ve kuvvet ölçtü. Ekran koordinatlarından temas kuvvetini, pençenin dalı nasıl kavradığını veya dönüşün nedenini belirleyemiyoruz. Bu ölçümler rotayı, zamanlama belleğini ve kararları etkilemiyor.

## Mesafe hangi uçtan kapandı?

Önceki ölçüm, ilk iniş noktasının çevresindeki daireye giriş zamanını veriyordu. Dal kayınca bu daire geride kalabiliyor. [Yeni ölçüm](src/FlightTiming.cs) ayrıca ayakların referans noktasının güncel iniş noktasını çevreleyen daireye en son hangi iki gözlem arasında girdiğini kaydediyor. İki dairenin de yarıçapı başlangıçtaki uçuş mesafesinin %5’i.

[Ayrı geometride 120 örnekte](tests/RelativeApproachChecks.cs) mesafe 25 milisaniyede 1,25 piksel azaldı. Her satır 24 farklı yön, ölçek ve saat başlangıcı birleşimini kapsıyor. Pozitif katkı aralığı daraltıyor, negatif katkı genişletiyor.

| Ayak izdüşümünün payı (piksel/sn) | İniş noktasının payı (piksel/sn) | Ortalama yaklaşma (piksel/sn) |
|---:|---:|---:|
| −10 | +60 | 50 |
| 0 | +50 | 50 |
| +30 | +20 | 50 |
| +70 | −20 | 50 |
| +110 | −60 | 50 |

Dönüşte ayak referansından iniş noktasına uzanan iki gözlem vektörünü topluyor, uzunluklarının toplamına bölüyoruz. Bu vektörle ayakların yer değiştirmesinin ve iniş noktasının ters işaretli yer değiştirmesinin ayrı ayrı skaler çarpımını alıyoruz. Süreye böldüğümüzde iki katkının toplamı saniye başına ölçülen mesafe azalmasını veriyor. İki kare arasındaki yol ve parmakların dala değdiği an belirsiz kalıyor.

**Farklı bir ölçüm aralığı.** [120 sanal yaklaşmada](tests/ReturnedRailChecks.cs) 72 küçük kaymayı karşılaştırabildik. Birbirinin ayna görüntüsü olan iki durumda ilk hedefe göre giriş zamanı 1,59715 saniyeydi. Güncel noktaya göre giriş ise 1,600 ile 1,625 saniye arasındaydı. Bu aralıkta iniş noktası çoktan durmuştu, katkısı sıfırdı. Ayrı bir hesapta ekranın koordinat başlangıcından uzaktaki 12 çapraz örnekte 1,5 piksel sınırındaki yuvarlama hatası yüzünden ölçüm kayboluyordu. Artık bu ölçümler korunuyor. Sınırın gerçekten aşıldığı 1,5000015 piksellik 48 örnek yine reddedildi.

[Panel](src/CareReading.cs) iniş doğrulandıktan sonra zaman aralığını ve iki katkıyı gösteriyor. Giriş veya doğrulama sırasında ölçüm arası 180 ms’yi aşarsa ek bilgi gösterilmiyor. Değerler uçuş kontrolüne veya zamanlama belleğine aktarılmıyor. [Bhagavatula ve Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan tüneğe konan pembe yüzlü cennet papağanlarını inceledi. Piksel sınırları ve sanal hızlar Afrika grisi için doğrulanmış değerler değil.

## Konarken her iki kareden birinde temas neden kesiliyordu

Diğer kuşun dış çizgisindeki dar bir şerit, başla gaga arasındaki boşluğa sığıyordu. Ayaklar dala ilk değdiğinde [çarpışma hesabı](src/RoomTravel.cs) bu ayrı yüzeyleri tek bir dikdörtgende birleştiriyordu. Dikdörtgen boşluğu doldurunca gövde yana itiliyor, temas kesiliyordu. Temas kesilince ayrı yüzeyler geri geliyordu. İki kuşun duruşu da sabitken bu döngü tekrarlanıyordu.

Aynı [yapay inişi](tests/LandingHeadChecks.cs) iki yönde, 19, 40 ve 80 Hz hızlarında tekrarladık. Her seferinde ilk temasın ardından gelen sekiz kareyi saydık. Konumları ve temas bilgisini, öğrenme ağırlığı bir olan bağımsız bir [zamanlama belleğine](src/FlightTiming.cs) ilettik. Bu bellek uçuşu etkileyemiyordu.

| Ölçüm | [Önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/73450eae0bb1be43672da57d431fc77bc70cb829) | Baş ölçümleri kesintisiz kullanıldığında |
|---|---:|---:|
| Her inişte temasın kesildiği kare sayısı | 8’de 4 | 8’de 0 |
| En büyük yana kayma | 4,64 piksel | 0 piksel |
| Tek bir doğrulanmış konma aralığı öğreten inişler | 6’da 0 | 6’da 6 |

Hesap artık başın, üst ve alt gaganın birbiriyle tutarlı ölçümlerini uçuşun son karesine kadar kullanıyor. Küçük tutuş düzeltmelerinde yolun tamamı hem kesirli konumlarda hem de ekran pikseline yuvarlandığında açık olmalı. Bir yüzeyin teması gerçekten kestiği 18 denemenin hiçbirinde [hassas zamanlama belleği](src/TouchdownTiming.cs) bu aralığı öğrenmedi. Ölçüm eksik veya tutarsızsa geniş sınır yeniden devreye giriyor. Hedef, niyet, eylem ve rastgele sayı üretecinin başlangıç değeri aynı kaldı. Deney simülasyondaki yana titremenin bir nedenini açıklıyor.

**Biyolojik karşılaştırma.** [Roderick ve çalışma arkadaşları](https://elifesciences.org/articles/46415) Pasifik papağancıklarını (*Forpus coelestis*) görüntüleyip tüneğe uyguladıkları kuvvetleri ölçtü. İlk temastan sonra ayak ve tırnak hareketleri yüzeye göre değişiyordu. Buradaki zamanlama sinyali yalnızca hizalanmayı izliyor. Bir Afrika grisinin dalı ne kadar sağlam kavradığını bu sinyalden çıkaramayız.

## Kendi dalında daha kısa kayma

İki ayak da daldayken diğer kuşun kanadını temsil eden dikdörtgen gövdeyle örtüştü. Yakında boş bir tutuş noktası vardı. Ancak gövde dalın eğimine göre yer değiştirince gaga yolda kanat sınırının içine giriyordu. [Temas hesabı](src/RoomTravel.cs) daha önce kuşu, piksel yuvarlamasından sonra gövde yeniden aynı yüksekliğe gelene kadar yana kaydırıyordu.

[36 yapay düzenin](tests/ShiftedSoleChecks.cs) her birinde bu hesabı iki bacağın yükseklik farkını karşılayabildiği yeni hesapla karşılaştırdık. Yalnızca altı konum değişti. Altısı da 13° kamera açısında ve aynı yöndeydi. Tablodaki sayılar aynı üç kanat konumunda yatay kaymayı fiziksel ekran pikseliyle gösteriyor.

| Ekran ölçeği | Bacaklar sabitken | İki bacağın erişimi önceden denetlendiğinde |
|---|---|---|
| 1× | 180, 180, 180 | 26, 51, 67 |
| 2× | 381, 381, 381 | 52, 102, 134 |

[Ek denetim](src/ShiftedSoles.cs) hem yol üzerindeki hem de son konumdaki engelleri hesaba katıyor. Birer piksel arayla iki bacağın dala yetişip yetişmediğini ve parmakların dala iki yandan temas edip edemeyeceğini hesaplıyor. Kısa kaymayı kabul etmeden önce yeni konumdaki iki bacağı ve tırnakların köşe noktalarını da denetliyor. Mevcut duyu devresine yalnızca son eklem açıları gidiyor. Ön hesap basınç ölçümü üretmiyor.

İki ölçekte de ayrı ayrı incelediğimiz 14 karelik dizide ikinci temas gövdeyi 25 veya 50 piksel daha kaydırdı. Kanat uzaklaştıktan sonra iki ayak da yeni yerinde kaldı. Düzeltme hâlâ tek kare içinde gerçekleşiyor. Bu örnekler aradaki her konumun engelsiz olduğunu veya canlı oturumda yaklaşma, uçuş ve inişin nasıl göründüğünü göstermiyor.

## Bir sonraki gözlem örüntüyü bozduğunda

Tanıdık bir sözcüğün yanına her defasında başka bir sözcük geliyor. Görüntüyle ilişki tersine döndüğünde model beklentisini yenileyebiliyor mu? [Pepperberg ve Brezinsky’nin çalışmasında](https://pubmed.ncbi.nlm.nih.gov/1935007/) Alex, büyüklük karşılaştırmasını yeni örneklere taşıyabildi. *The Alex Studies* kitabındaki bu aktarım sorusundan yola çıkarak eşlik eden sözcüğü değiştirdik. [Güvercinlerle yapılan ayrı bir deneyde](https://pubmed.ncbi.nlm.nih.gov/25227939/) ödül düzeni değiştiğinde görsel ve mekânsal görevlerde farklı sonuçlar alınmıştı. Burada yalnızca bir görüntü algılayıcısının sonucunu tahmin ediyoruz. Modelin sayısal ayarlarını bu iki çalışmadan çıkarmadık.

[Yeni hesap](src/SightPatterns.cs), son iki net sonuçtan sonraki evet ya da hayır yanıtını tahmin etmenin 16 olası yolunu birlikte değerlendiriyor. Her tablo için 1/16 ve 1/4 olmak üzere iki hata oranı varsaydık. Başlangıç ağırlığının %80’i [önceki tahmine](#tanıdık-bir-ipucu-değerini-yitirince), %4’ü iki sonuca eşit olasılık veren tahmine, kalan %16’sı da 32 seçeneğe eşit dağılıyor. Tanıdık sözcük 16 kez duyulduğunda ağırlıkların başlangıç değerlerinden uzaklığı yarıya iniyor. Bu ayarları ön denemelerde seçtik.

Her sözcük, konum ve algılayıcı için iki tahmin de görüntünün sonucu öğrenilmeden önce sabitleniyor. Ardından her ağırlık kendi tahmininin gerçekleşen sonuca verdiği olasılıkla çarpılıyor ve toplam yeniden bire eşitleniyor. Geç gelen eski sonuç hata hesabına katılıyor ama yeni sırayı değiştiremiyor. [Eski kayıtlara](tests/SightTripleChecks.cs) geriye dönük puan yazılmıyor. [İzleme paneli](src/CareReading.cs) aynı zaman aralığındaki sınıfların hatalarını ortalayıp aralığı bir kez sayıyor. Bu hesap Jako’nun kararlarını yönlendirmiyor.

**[Yapay verilerle karşılaştırma](tests/SightPatternChecks.cs).** 32 yeni rastgele dizide iki sözcük ve iki konumu karışık sırayla kullandık. Öğrenme sürerken 161. karşılaşmadan 320. karşılaşmaya kadar olan sonuçları puanladık. Ortalama karesel hatanın düşük olması daha iyi. İlk sekiz satır bağımsız algılama olasılıklarını gösteriyor. “Değişim”, aynı sözcük ve konumda iki gözlem öncesinden farklı sonuç gelmesi demek. Tek seferlik dönüş 160. karşılaşmadan sonra gerçekleşiyor. Tekrarlanan dönüşlerde değişim olasılığı %95 ile %5 arasında gidip geliyor. Son satırda her tablo için sekiz dizi var ve sonuçlar %11 olasılıkla ters çevriliyor. Son sütun hatanın düştüğü ve arttığı dizi sayılarını gösteriyor.

| Algılama | Önceki | Karışım | Daha iyi / kötü |
|---|---:|---:|---:|
| %5 | 0,048541 | 0,051211 | 0 / 32 |
| %95 | 0,049826 | 0,052321 | 0 / 32 |
| %25 | 0,191517 | 0,194139 | 1 / 31 |
| %50 | 0,253508 | 0,254816 | 3 / 29 |
| %5 → %50 | 0,279336 | 0,275006 | 32 / 0 |
| %95 → %50 | 0,284564 | 0,279860 | 32 / 0 |
| %5 → %95 | 0,114807 | 0,109233 | 32 / 0 |
| %81 → %17 | 0,193136 | 0,190306 | 31 / 1 |
| Değişim %95 | 0,073572 | 0,069307 | 30 / 2 |
| Değişim %95 → %5 | 0,126965 | 0,113501 | 32 / 0 |
| Değişim %95 → %50 | 0,261430 | 0,263272 | 5 / 27 |
| 40 adımda bir tersine | 0,231041 | 0,223360 | 32 / 0 |
| %95 → %5 değişim, %20 eksik | 0,150063 | 0,141438 | 31 / 1 |
| %95 → %5 değişim, %50 eksik | 0,176760 | 0,176617 | 13 / 19 |
| 16 tablonun tümü | 0,145014 | 0,129012 | 96 / 32 |

Belirsiz sonuç diziyi kesiyor. Sonuçların %20’si gizlendiğinde görülebilen 4.093 sonucun 2.594’ünde önceki iki gözlem de netti. Diğerlerinde önceki tahmini koruyunca **tüm** görünür sonuçlarda hata 0,165753’ten 0,160287’ye indi. Yarısı gizlendiğinde 2.579 sonucun yalnız 672’si uygundu ve fark çok küçüldü (0,198601’den 0,198564’e). Sabit ve bağımsız dört olasılığın hepsinde önceki tahmin daha iyiydi.

## Tanıdık bir ipucu değerini yitirince

Bir sesin ardından görsel algılayıcının neredeyse her seferinde aynı nesneyi saptadığını düşünelim. Şimdi nesneyi saptama ve saptamama olasılıkları eşit. Eski beklenti ne kadar sürmeli? [Önceki karşılaştırmada](#eşleşme-tersine-döndüğünde) örüntü kaybolduğunda hata artmıştı. [İkinci hesap](src/SightRecurrence.cs) tahmine duyulan güveni azaltmanın ne zaman işe yaradığını ölçüyor.

Model, tamamlanmış her dizide gerçekleşen sonuca önceden verdiği *p* olasılığını kullanıyor. Yalnız bu hesapta *p* değerini 0,01 ile 0,99 arasında tutup `ln(2p)` değerini *E* toplamına ekliyor. Tanıdık sözcük her sekiz kez duyulduğunda önceki kanıtın ağırlığı yarıya iniyor. Geç gelen sonucun yaşı ilk duyumdan başlıyor. *E* sıfırın altına inerse önceki tahminin 0,5’e uzaklığı `exp(2E)` ile çarpılıyor. Tahminin yönü korunuyor. [Eski kayıtlarda](tests/SightTripleChecks.cs) toplam sıfırdan başlıyor.

**[Her koşulda 32 yeni dizi](tests/SightRecurrenceChecks.cs).** Her duyumda tanıdık simgeye yeni bir simge eşlik etti. 320 karşılaşmanın son 160’ını değerlendirdik. Her satırda 5.120 tahmin var. Küçük ortalama karesel hata daha iyi. İlk yedi satır bağımsız saptama oranlarını veriyor. Sonraki beş satırda “değişim”, aynı konumdaki aynı simge için iki karşılaşma önceki sonuçtan farklı bir sonuç alınması demek. Sağ sütun yeni hesabın önceki tahmine göre kaç dizide daha iyi veya kötü olduğunu gösteriyor.

| Saptama örüntüsü | Önceki | Güven ayarlı | Daha iyi / eşit / daha kötü |
|---|---:|---:|---:|
| %5 → %50 | 0,293349 | 0,282850 | 30 / 0 / 2 |
| %95 → %50 | 0,292802 | 0,280867 | 32 / 0 / 0 |
| %5 → %95 | 0,114032 | 0,117345 | 3 / 0 / 29 |
| %5 | 0,045097 | 0,045904 | 0 / 10 / 22 |
| %25 | 0,186698 | 0,189805 | 1 / 0 / 31 |
| %50 | 0,254507 | 0,254147 | 21 / 0 / 11 |
| %95 | 0,050795 | 0,051500 | 0 / 9 / 23 |
| %95 değişim → bağımsız %50 | 0,258861 | 0,258730 | 23 / 0 / 9 |
| %95 → %5 değişim | 0,120199 | 0,120304 | 0 / 8 / 24 |
| %5 → %95 değişim | 0,155674 | 0,155459 | 14 / 0 / 18 |
| %95 değişim | 0,076452 | 0,076491 | 1 / 21 / 10 |
| Her 40 karşılaşmada değişim oranı değişiyor | 0,224818 | 0,225339 | 7 / 0 / 25 |
| Önceki iki sonuç farklıysa saptama, %5 istisna | 0,095988 | 0,095925 | 9 / 3 / 20 |

En belirgin iyileşme, güçlü bir eğilim kaybolduğunda görüldü. Bu durumda bile sürekli 0,5 tahmini yapmak 0,25 hatayla iki hesaptan da iyiydi. İlk sorumuzda, yani iki adımlı örüntünün kaybında kazanım küçüktü. Seyrek görülen sonuç sıklaşınca yeni hesap 29 dizide daha kötüydü. Eşleşme tersine döndüğünde görüntülerin %20’si eksikse tüm görülebilen sonuçlardaki hata 0,15719’dan 0,15743’e, %50’si eksikse 0,19595’ten 0,19590’a geçti.

[Panel](src/CareReading.cs) iki hatayı karşılaştırıyor. İkisi de tepkiyi yönetmiyor. Her seferinde yeni bir eşlikçi kullanma fikri [Alex’in öğrendiğini yeni örneklere aktarmasıyla ilgili çalışmadan](https://pubmed.ncbi.nlm.nih.gov/1935007/) geliyor. Sayısal ayarlar model varsayımı. Bu yapay veriler sözcük anlamının kavrandığını göstermiyor.

## Eşleşme tersine döndüğünde

[Önceki denemede](#önceki-iki-gözlem) model, tanıdık bir sözcüğün belirli bir konumda duyulmasıyla ilişkili dört farklı gözlem dizisini öğreniyordu. Eşleşme tersine döndüğünde bazı dizilerin yeniden görülmesi uzun sürüyordu. [İkinci hesap](src/SightRecurrence.cs) algılayıcının iki karşılaşma önceki sonucu ne sıklıkta tekrarladığına bakıyor. Böylece aradaki gözlemler farklı olduğunda da örnekler birlikte değerlendirilebiliyor.

Her tahminde aynı sözcüğe, konuma ve nesne sınıfına ait eksiksiz diziler kullanılıyor. Sözcük her dört kez duyulduğunda önceki gözlemlerin ağırlığı yarıya iniyor. Ağırlıklı toplamlarla *N* tam üçlüde *C* değişim varsa değişim olasılığı (*C* + 0,5) / (*N* + 1) olarak hesaplanıyor. Bu tahmin ancak hem yakın hem daha uzun geçmişte sıralı tahminden daha düşük karesel hata verdiğinde etkili oluyor. Uzun karşılaştırma belirsiz kazançlara daha az güveniyor ve ağırlıkları 32 duyumda yarıya indiriyor. Bu süreler model varsayımı. [Panel](src/CareReading.cs) hataları gösteriyor. Hareket ve seslenme kararları bu değerleri kullanmıyor.

**[Her koşulda 32 yeni deneme](tests/SightRecurrenceChecks.cs).** İki tanıdık sözcük iki farklı konumda her seferinde yeni bir eşlikçiyle sunuldu. Yüzdeler, bir sonucun aynı dizideki iki karşılaşma önceki sonuçtan farklı olma olasılığını gösteriyor. 320 karşılaşmanın son 160’ını, her satırda 5.120 sonucu puanladık. Ortalama karesel hatanın küçük olması daha iyi. Son sütun yeni birleşik tahmini aynı dizideki önceki sıralı tahminle karşılaştırıyor.

| Örüntü | Sıralı tahmin | Yalnızca tekrar | Yeni birleşik tahmin | Daha iyi / eşit / daha kötü |
|---|---:|---:|---:|---:|
| %95 → %5 | 0,1571 | 0,1060 | 0,1310 | 32 / 0 / 0 |
| %5 → %95 | 0,2646 | 0,0971 | 0,1508 | 32 / 0 / 0 |
| Sürekli %95 | 0,0727 | 0,0640 | 0,0682 | 32 / 0 / 0 |
| Her 40 karşılaşmada bir değişim | 0,2339 | 0,1920 | 0,2293 | 27 / 0 / 5 |
| Son iki sonuç farklıysa olumlu, %5 istisna | 0,1131 | 0,2509 | 0,1131 | 0 / 32 / 0 |
| Bağımsız, %5 olumlu | 0,0548 | 0,1110 | 0,0548 | 0 / 32 / 0 |
| Bağımsız, %50 olumlu | 0,25415 | 0,27277 | 0,25417 | 0 / 29 / 3 |
| %95 → bağımsız, %50 olumlu | 0,2581 | 0,2728 | 0,2594 | 2 / 0 / 30 |

**Uyum zaman aldı.** %95’ten %5’e geçişin ardından ilk 24 karşılaşmada hata 0,2779’dan 0,2793’e yükseldi. İkinci yarının tamamında birleşik tahmin hem sıralı tahmini hem de yalnızca bir önceki sonucu kullanan daha eski hesabı (0,1468) geçti. İlişki tamamen kaybolduğunda ise 32 denemenin 30’unda sıralı tahmin daha iyiydi.

**Eksik görüntüler.** %95’ten %5’e geçilen aynı denemelerde sonuçları rastgele gizledik. Bir boşluk diziyi kesiyor. Eksik sonuç olasılığı %20 iken görülebilen 4.113 sonucun 2.613’ünde önceki iki gözlem de açıktı. Görülebilen tüm sonuçlarda hata 0,1754’ten 0,1681’e düştü. Eksik sonuç olasılığı %50 iken 2.547 sonuçtan yalnızca 619’u karşılaştırmaya uygundu. Ortalama çok az değişti (0,2002’den 0,2001’e). Kötüleşen deneme sayısı iyileşenlerden fazlaydı.

[Bir Afrika grisinde yeni örneklere aktarım](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [iki başka papağan türünde renk eşleşmelerinin tersine çevrilmesi](https://pubmed.ncbi.nlm.nih.gov/29656091/) üzerine çalışmalar ayrı karşılaştırmalara esin verdi. Burada yapay sözcük simgeleri ve ikili algılayıcı sonuçları kullanıldı. Bu deney, sözcüklerin anlaşıldığını göstermez ve bir Afrika grisinin zihinsel esnekliğini ölçmez.

## Önceki iki gözlem

Bir nesne algılayıcısı iki kez nesne buluyor, ardından iki kez bulamıyor. Bu dizi tekrarlanıyor. Tek bir olumlu sonucun ardından iki olasılık da var. Son **iki** sonuç bir arada sonraki sonucu belirliyor. Tanıdık sözcüğün yanına her seferinde yeni bir sözcük geldiğinde bellek bu farkı öğrenebilir mi?

[Önceki denemede](tests/PairedSightChecks.cs) dört dizi iç içe geçiyor ve eşleşme her sekiz ifadede bir değişiyordu. İlk 96 gözlemde ortalama karesel hata 0,2643’ten 0,1957’ye düştü. Son 96 gözlemde 0,2522’den 0,0075’e indi. Tahmin devresine döngü uzunluğu veya sıradaki sonucu belirleyen kural verilmiyor.

[Yeni bellek](src/SightTriples.cs) tanıdık sözcüğü, sözcüğün konumunu ve algılayıcının nesne sınıfını ayrı izliyor. Önceki iki gözlemin dört olası dizisi için ayrı olasılık hesaplıyor. Her hesap yarım olumlu ve yarım olumsuz sonuçla başlıyor. Karşılaştırma için son gözlemi aynı olan dizileri bir araya getiriyor. İki gözlemli tahmin, her iki olasılık da yaşandıktan ve hem bu karşılaştırmayı hem de mevcut tahmini geçtikten sonra katkı verebiliyor. Kazançtaki belirsizlik katkıyı azaltıyor. Sıklık ve hata hesabında aynı sözcüğün 32 kez duyulması eski kanıtın ağırlığını yarıya indiriyor. Dört duyumda yarıya inen ikinci bir karşılaştırma, son tahminler kötüleştiğinde katkıyı azaltabiliyor.

[Sözcükler çözümlendiğinde](src/SoloVision.cs) yeni görüntünün sonucu gelmeden tahminler sabitleniyor. Belirsiz sınıf, henüz gelmemiş önceki sonuç, kamera değişimi veya yeniden açılış diziyi kesiyor. Geç gelen sonuç kendi duyum sırasını koruyor. Yalnızca toplu değerler kaydediliyor. [Panel](src/CareReading.cs) aynı gözlemlerdeki hataları karşılaştırıyor. Tahminler hareket veya seslenme kararı vermiyor.

**[Rastgele sıra](tests/SightTripleChecks.cs).** Her denemede iki sözcük, iki farklı konumda ve her defasında yeni bir eşlikçiyle sunuldu. Bu dört dizinin geçmişi ayrı tutuldu. İlk incelemeden sonra 32 yeni rastgele başlangıç kullandık. Öğrenme sürerken 320 karşılaşmanın son 160’ını puanladık. Her satır 5.120 sonuç içeriyor. Ortalama karesel hatanın küçük olması daha iyi.

| Bir sonraki sonucun üretilme biçimi | Önceki hesap | Yalnızca son iki sonuç | Yeni birleşik tahmin | Daha iyi / eşit / daha kötü deneme sayısı |
|---|---:|---:|---:|---:|
| İki adım öncekinin tersi | 0,2528 | 0,0077 | 0,0082 | 32 / 0 / 0 |
| Aynı örüntü, %5 istisna | 0,2530 | 0,0584 | 0,0800 | 32 / 0 / 0 |
| Son iki sonuç farklıysa olumlu, %5 istisna | 0,2056 | 0,0597 | 0,1017 | 32 / 0 / 0 |
| Son sonucun tersi, %5 istisna | 0,0595 | 0,0573 | 0,0595 | 0 / 32 / 0 |
| Bağımsız, %50 olumlu | 0,25456 | 0,26866 | 0,25459 | 0 / 29 / 3 |
| Bağımsız, %5 olumlu | 0,0503 | 0,0573 | 0,0503 | 0 / 32 / 0 |
| İki adım öncekinin tersi olma olasılığı önce %95, sonra %5 | 0,1421 | 0,1967 | 0,1534 | 0 / 0 / 32 |

**İlişki tersine döndüğünde model zorlandı.** Kısa karşılaştırma olmadan hata 0,1593’e ulaştı. Eski bağın etkisini azaltmak işe yaradı, ancak yeni birleşik tahmin tersine dönüşten sonra 32 denemenin hepsinde önceki hesabın gerisinde kaldı.

[*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) ve [Pepperberg’in Alex ile çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) öğrenilen ilişkinin yeni örneklerde de geçerli olup olmadığını sınamaya yöneltti. [Muhabbet kuşlarıyla yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/27325756/) yeni ses dizilerini inceledi. Burada sözcükleri yapay simgeler, görüntüleri algılayıcının ikili sonuçları temsil ediyor. Bu başarı bir Afrika grisinin sözcükleri anladığını veya soyut akıl yürüttüğünü göstermez.

## Örüntü kaç gözlemdir sürüyor?

Stres ve yorgunluk dört kez aynı yönde, ardından dört kez zıt yönlerde değişsin. Üçüncü gözlemden sonra bir tekrar daha, dördüncüden sonra bir değişim bekleriz. Yalnızca son sonucu bilmek bu ayrımı yapmaya yetmez. Aynı ritmi izleyen bir ses her şeyi açıklıyor gibi görünebilir.

[Oturum belleği](src/BodyOrder.cs) artık 21 ölçüm çiftinin her biri için aynı örüntünün geçmişte kaç kez son dizinin uzunluğunu aştığını hesaplıyor. Yalnızca başı ve sonu gözlenmiş diziler sayılıyor. Eksik ölçüm diziyi kesiyor. [Panel](src/CareReading.cs) seçilen çift için son dizinin uzunluğunu ve ağırlıklandırılmamış sayıları gösteriyor. Dizi önceki örneklerin hepsinden uzunsa karşılaştırma yeniden yalnızca önceki gözleme dayanıyor. Panel bu durumda bir çoğunluk bildirirse bu sınırlamayı da belirtiyor.

İki tahmin de sonraki sonuç gelmeden sabitleniyor. Tamamlanan her dizi aynı örüntünün eski dizilerinin ağırlığını %5 azaltıyor. İki tahmini de küçük olan toplam ağırlığa göre ölçekleyip her olasılığa yarım oy ekliyoruz. Böylece daha sık güncellenmek tek başına avantaj sağlamıyor. Panel [önceki kontrollerin](#sırayı-bilmek-yeterli-mi) yanında duyumun geçmişte bu uzunluk hesabından daha iyi tahmin sağlayıp sağlamadığına da bakıyor. Sayısal değerler model varsayımı.

**[Ayrı ortamda karşılaştırma](tests/BodyOrderChecks.cs).** 2, 4 ve 8 gözlemlik dizilerin her biri için sekiz denemeye 160 düzenli gözlemle başladık. Her denemenin sonraki 160 gözlemiyle satır başına 3.840 tahmini değerlendirdik. Sütunlarda sıklıkla ilgili doğru ifadelerin sayısı ve gösterilen toplam ifade sayısı var. Çizgi hiçbir ifade gösterilmediğini belirtiyor. Son sütun, dizinin önceki bütün örneklerden uzun olduğu tahminleri sayıyor.

| Sonraki gözlemler | Önceki kontrol | Uzunluk da hesaba katılınca | Bilinen uzunluğu aşan |
|---|---:|---:|---:|
| Düzenli diziler sürüyor | 3.840 / 3.840 | — | 0 |
| Duyumlar karışıyor, ilişki korunuyor | 3.840 / 3.840 | 3.588 / 3.588 | 136 |
| Duyumlar karışıyor, beden eski ritmi izliyor | 110 / 220 | — | 0 |
| Duyumlar karışıyor, ilişki tersine dönüyor | 2.344 / 2.460 | 2.234 / 2.234 | 128 |
| İki sıra bağımsız karışıyor | 124 / 241 | 9 / 17 | 145 |

İlişki korunduğunda ek kontrol 252 doğru ifadeyi de göstermedi. Bağımsız karıştırmada sekiz hata kaldı. Aynı yapay geçmişler farklı satırlarda tekrar kullanıldı. Bu sayılar bir neden ortaya koymuyor ve bir kuşun ne hissettiğini göstermiyor. Karşılaştırma oturumla sınırlı. Hareketlere veya duygu durumuna sinyal göndermiyor.

*The Alex Studies* sunum değiştiğinde öğrenilen ilişkinin korunup korunmadığını sınamaya yöneltti. [Göreli boyut çalışmasında](https://pubmed.ncbi.nlm.nih.gov/1935007/) Afrika grisi Alex’e yeni örnekler sunuldu. [Dört güvercinle yapılan ayrı bir renk seçimi çalışmasında](https://pubmed.ncbi.nlm.nih.gov/36650396/) hem zamanlama hem sonuç geri bildirimi rol oynadı. Burada geçen süreyi tahmin etmeden tamamlanmış gözlemleri sayıyoruz.

## Sırayı bilmek yeterli mi?

Bir ses ve bir yüz sırayla beliriyor. Sesten sonra stres ve yorgunluk aynı yönde, yüzden sonra zıt yönlerde değişiyor. Hangi duyumun geldiğini bilirsek örüntüyü kusursuz tahmin edebiliriz. Bir önceki değişimi bilmek de aynı sonucu veriyor. Peki sıra karışırsa ne olur?

[Oturum belleği](src/BodyOrder.cs) artık her beden ölçümü çifti için iki tahmini karşılaştırıyor. Bir tablo o anki duyumu, diğeri yalnızca o çiftin son tamamlanmış gözleminde ne olduğunu biliyor. İkisi de aynı geçişlerden öğreniyor. Her satır üç olasılığa yarımşar oy vererek başlıyor. İki değer aynı yönde değişebilir, zıt yönlerde değişebilir veya en az biri sabit kalabilir. Satır her kullanıldığında eski gözlemler ağırlıklarının %95’ini koruyor. Başlangıçtaki yarım oylar sabit kalıyor.

[Duyum başladığında](src/SensoryCircuit.cs) iki tahmin sabitleniyor. Öğrenme öncesinde ikisi de aynı sonuçla karşılaştırılıyor. [Panel](src/CareReading.cs) geçmiş hata farklarının ne kadar değişken olduğunu hesaba katarak duyumun sıraya göre bir avantajı olup olmadığına bakıyor. Oturumdaki duyum tahmini, uzun geçmişteki çoğunluğu da desteklemeli. Önceki gözlem yoksa panel sıra etkisinin bilinmediğini belirtiyor. Eksik ölçüm zinciri kesiyor. Bu karşılaştırma yalnızca oturum boyunca tutuluyor ve hareketi ya da duygu durumunu etkilemiyor.

**[Sıra değiştiğinde](tests/BodyOrderChecks.cs).** Her koşulda 16 tekrar yaptık. İlk 160 gözlemde duyumlar düzenli olarak yer değiştirdi. Sonraki 160 gözlemde her duyum 80 kez yer aldı. Öğrenme sürerken her koşulda bu ikinci bölümdeki 2.560 gözlemin tümünü puanladık. Hata, gerçekleşen kategoriye olan uzaklığın karesinin yarısının ortalaması. Küçük değer daha iyi. Son iki sütun, doğru çıkan sıklık tahmini sayısını ve gösterilen toplam tahmin sayısını veriyor. Çizgi, panelin o koşulda hiçbir sıklık tahmini göstermediğini belirtiyor.

| Sonraki gözlemler | Duyum hatası | Sıra hatası | Önce | Karşılaştırmayla |
|---|---:|---:|---:|---:|
| Düzenli sıra korundu | 0,0016 | 0,0016 | 2.560 / 2.560 | — |
| Duyumlar karıştı, bağ korundu | 0,0016 | 0,2837 | 2.560 / 2.560 | 2.389 / 2.389 |
| Duyumlar karıştı, beden eski sırayı izledi | 0,2875 | 0,0016 | 70 / 164 | — |
| Duyumlar karıştı, bağ tersine döndü | 0,1271 | 0,2833 | 1.617 / 1.707 | 1.503 / 1.503 |
| Duyumlar ve sonuçlar birbirinden bağımsız karıştırıldı | 0,2844 | 0,2812 | 94 / 189 | 2 / 6 |

Bağ korunduğunda 171 doğru tahmin de elendi. Bağ tersine döndüğünde hiçbir tekrarda ilk 20 gözlem boyunca sıklık tahmini gösterilmedi. Bağımsız karıştırmada dört hata kaldı. Bunlar ortak geçmişe dayanan yapay diziler. Sayılar neden sonuç ilişkisini kanıtlamıyor.

**Ayrı bir uyumluluk kontrolü.** Geribildirim, eksik ölçüm, yinelenen sonuç ve kesinti içeren 640 yapay denemede duygu belleği 577 olay kaydetti. Bu girdilerde okunan 640 eylem puanının tamamı ve duyu devresinin kayıt biçimine dönüştürülmüş hâli [önceki sürümle](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/7c53dc801883684f12bba78f655756dd3f7f039b) birebir aynıydı.

Sunum sırasını değiştirme fikri *The Alex Studies* kitabındaki, öğrenilen bir ilişkinin yeni örneklere aktarılması sorusundan geldi. [Pepperberg ve Brezinsky](https://pubmed.ncbi.nlm.nih.gov/1935007/) bir Afrika grisinin göreli büyüklük yargısını yeni örneklere nasıl aktardığını araştırdı. Buradaki stres ve yorgunluk simülasyon değişkenleri. Bu deney bir papağanın ne hissettiğini göstermez.

## Başlangıç durumu değişimi zaten öngörüyor muydu?

Bir sesin ardından stres artarken yorgunluk azalıyor. Sesi duymak bu örüntüyü tahmin etmeye yardımcı oldu mu? [Panel](src/CareReading.cs) artık sıklık bilgisini göstermek için duyuma dayalı tahminin, başlangıçtaki beden durumuyla yapılan tahmini de geçmesini bekliyor.

[Karşılaştırma](src/BodyContext.cs) yedi beden ölçümünün karelerini ve bunların ikili çarpımlarından oluşan 21 değeri kullanıyor. İki ölçümün aynı yönde değişmesi, zıt yönlerde değişmesi veya en az birinin sabit kalması için olasılık hesaplıyor. Hangi duyumun geldiğini bilmeden tüm kanallardan öğreniyor. Katsayıları duyum başladığında sabitliyoruz. Başlangıç değerlerini karar kaydedildiği anda alıyoruz. Belleği güncellemeden önce iki tahmini de aynı sonuçla karşılaştırıyoruz. Tamamlanan her deneyimde ortak hesabın geçmiş ağırlığının %95’i korunuyor. [Duyuma özgü karşılaştırmada](src/BodyDirections.cs) ise eski sonuçların ağırlığı yalnızca aynı duyum yeniden değerlendirildiğinde azalıyor. Önceki kayıtların sıklık bilgisi korunuyor. Yeni karşılaştırma yeni gözlemlerle başlıyor.

**[Üç benzetimde stres ve yorgunluk](tests/BodyDirectionChecks.cs).** Her düzende büyük değişimler duyuma bağlıydı ve %20 olasılıkla gerçekleşiyordu. Daha sık görülen küçük değişimlerin neye bağlı olduğunu değiştirdik. Tablodaki sayılar ek denetimden önce ve sonra sıklık bilgisinin kaç kez gösterilebildiğini belirtiyor. Hatalar, panelin sonuç vermediği örnekler dahil her satırdaki 3.520 deneyimin tamamını kapsıyor. Küçük değer daha iyi.

| Küçük değişimlerin bağlı olduğu etken | Önceki sayı | Yeni sayı | Duyumla tahmin hatası | Başlangıç durumuyla tahmin hatası |
|---|---:|---:|---:|---:|
| Duyum | 399 | 364 | 0,1668 | 0,2631 |
| Başlangıçtaki susuzluk | 70 | 0 | 0,2475 | 0,0938 |
| Açlık ve susuzluk birlikte | 47 | 0 | 0,2475 | 0,0977 |

Daha sıkı denetim ilk durumda da 35 sonucu göstermedi. Kalan 364 tahminin 279’u bir sonraki sonuçla eşleşti. Bu sayılar yapay dizilerden geliyor. Hesap, modeldeki duygu durumunu veya kararı değiştirmiyor.

**Yeni örneklere aktarım.** *The Alex Studies* ve [Pepperberg ile Brezinsky’nin göreli büyüklük çalışmasındaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) aktarım sorusundan yola çıkarak dört yeni birleşimi öğrenme aşamasının dışında tuttuk. Açlık ve susuzluğun kareleri öğrenme sırasında 0,32 veya 0,68, yeni örneklerde 0,40 veya 0,60 idi. Aynı tahminlerin hatası ilişki korunduğunda 0,1195, tersine döndüğünde 0,4281 oldu. Göreli büyüklük çalışması bu duygu modeli için bir ölçü vermiyor.

## Büyük değişim ve sık görülen değişim

Bir sesin ardından stres ve yorgunluk bazen birlikte çok yükseliyor. Çoğu karşılaşmada ise biri biraz artarken diğeri biraz azalıyor. Panel hangisini göstermeli?

[Önceki hesapta](src/BodyCoupling.cs) büyük değişimlerin ağırlığı daha fazlaydı. [Yeni bellek](src/BodyDirections.cs) ayrıca iki ölçümün aynı yönde değişmesi, zıt yönlerde değişmesi ve en az birinin sabit kalması için ayrı olasılıklar öğreniyor. Değerlendirilebilir her tamamlanmış deneyim bir oyla başlıyor. Aynı duyumla ilgili her yeni deneyimde önceki oylar 0,95 ile çarpılıyor. Tahmin için her seçeneğe başlangıçta yarım oy veriliyor. Çok küçük değişimler de sayılıyor. Eski kayıtlara sonradan oy eklenmiyor.

[Panel](src/CareReading.cs) ölçüm çiftini hâlâ değişimlerin büyüklüğüne göre seçiyor. Sıklık bilgisini göstermek için bir seçeneğin açık çoğunluğa ulaşması ve duyuma özgü geçmiş tahminlerin hem eşit olasılıkları hem tüm duyumları birleştiren hesabı geçmesi gerekiyor. Tahminler duyum başladığında sabitleniyor. Bellek güncellenmeden önce hata hesaplanıyor. Buradan neden sonuç ilişkisi çıkarılamaz. Aşağıdaki tablo başlangıç durumuna ilişkin ek denetimden önceki karşılaştırmayı gösteriyor.

**[Yapay stres ve yorgunluk dizileri](tests/BodyDirectionChecks.cs).** Ölçümlerin karelerindeki büyük değişimler 0,18 büyüklüğünde ve 1 öğrenme ağırlığındaydı. Küçük değişimlerde bu değerler 0,02 ve 0,08 idi. Her duyum için büyük değişimlerde iki ölçüm aynı yönde ilerliyorsa küçüklerde zıt yönde ilerledi. Tersi de geçerliydi. Her koşulda 16 dizinin son 220’şer deneyimini değerlendirdik. Ortadaki iki sütun, **iki hesabın da sonuç verdiği aynı deneyimlerde** sonraki değişimin yönünü kaç kez doğru tahmin ettiklerini gösteriyor. Son sütunda 3.520 deneyimin tamamı için üç olasılığın hata kareleri toplamının yarısını ortaladık. Küçük değer daha iyi.

| Büyük değişim olasılığı | İki sonuç da var | Büyüklüğe göre doğru | Sıklığa göre doğru | Duyuma özgü hata / ortak hata |
|---|---:|---:|---:|---:|
| %12,5 | 125 | 11 | 114 | 0,1019 / 0,2516 |
| %25 | 770 | 194 | 576 | 0,1877 / 0,2524 |
| %50 | 32 | 12 | 20 | 0,2550 / 0,2534 |
| %75 | 1.056 | 762 | 762 | 0,2011 / 0,2525 |
| %87,5 | 3.107 | 2.685 | 2.685 | 0,1216 / 0,2513 |

Olasılıklar eşitken gerçek bir çoğunluk yoktu. Yine de süzgeç 32 sonucun gösterilmesine izin verdi ve ortak hesap genel olarak daha az hata yaptı. Ayrı bir kontrolde duyumlardan birinin ardından küçük değişimlerde stres sabit kaldı. Bu duyum için her iki hesabın sonuç verdiği 809 deneyimde sıklık 620, büyüklük 189 sonucu doğru tahmin etti.

[Afrika grilerindeki bir araştırmada](https://pmc.ncbi.nlm.nih.gov/articles/PMC5028759/) dışkıdaki kortikosteron metabolitleri ölçüldü. Simülasyondaki stres değeri bu ölçümlerle kalibre edilmedi. Çalışma beden ölçümlerinin bellekte nasıl tutulduğunu sınar. Duygu durumunu veya kararları değiştirmez.

## Değişim sıklığı değişince

[Önceki tahmin](#son-görüntünün-katkısı) eski örüntüye gereğinden uzun süre güveniyordu. [Yeni kısa bellek izi](src/SightChanges.cs), aynı sözcük aynı sırada duyulduğunda belirli bir nesne sınıfı için algılayıcı sonucunun ne sıklıkla değiştiğini izliyor. İki yöndeki değişimleri birlikte sayıyor. Sözcük dört kez daha duyulduğunda geçmişin ağırlığı yarıya iniyor. Sonraki tahmine kadar geçen duyumlar da hesaba katılıyor. Geciken kamera sonucu ilk duyumun sırasını koruyor.

İki tahmin de sonuç değerlendirilmeden önce sabitleniyor. Kısa tahminin uzun tahminden farkı, uzun tahminin hatasını öngörebildiği ölçüde ağırlık kazanıyor. Farklarla hataların çarpımlarını topluyor, en büyük pozitif katkıyı çıkarıyoruz. Sonucu farkların kareleri toplamına 0,25 ekleyerek elde ettiğimiz sayıya bölüyor ve ağırlığı [0, 1] aralığında tutuyoruz. Böylece tek bir olumlu gözlem düzeltmeyi başlatamıyor. Yalnızca toplu değerler kaydediliyor. [Panel](src/CareReading.cs) aynı gözlemlerdeki hataları karşılaştırıyor. Hesap herhangi bir davranışı yönetmiyor.

**[Düzensiz karşılaşmalar](tests/IrregularSightChecks.cs).** İki tanıdık sözcük, her defasında yeni bir eşlikçiyle, her iki konumda rastgele sırayla duyuldu. Dört dizinin her biri bağımsız olarak değişebildi. İlk incelemeden sonra 32 yeni başlangıç değeri kullandık. Öğrenme sürerken her dizilimde 240 karşılaşmanın son 120’sini değerlendirdik. Her satır 3.840 sonuçtaki ortalama karesel hatayı gösteriyor. Küçük değer daha iyi. Son iki kontrolde her sonuç bir öncekinden bağımsızdı.

| İlk ve ikinci yarıda değişim olasılığı | Önceki tahmin | Yalnız kısa iz | En güçlü katkı dahil | Yeni birleşim | Öncekinden iyi olduğu deneme |
|---|---:|---:|---:|---:|---:|
| %95 → %5 | 0,1706 | 0,1110 | 0,1405 | **0,1534** | 32/32 |
| %5 → %95 | 0,3147 | 0,1142 | 0,1593 | **0,2040** | 32/32 |
| %95 → %95 | 0,0624 | 0,0708 | 0,0625 | **0,0622** | 24/32 |
| Bağımsız, %50 saptama | 0,2553 | 0,2729 | 0,2578 | **0,2560** | 7/32 |
| Bağımsız, %5 saptama | 0,0505 | 0,0941 | 0,0525 | **0,0507** | 0/32 |

Değişimler sıklaştıktan sonraki ilk 24 karşılaşmada önceki tahminin hatası 0,3903, yeni birleşimin 0,3685, tek başına kısa izin 0,2687 oldu. En güçlü katkıyı dahil etmek birleşimin hatasını 0,3414’e indirdi ama iki bağımsız kontrolde de artırdı. Seyrek ve bağımsız saptamalarda yeni birleşim **hiçbir denemede önceki tahmini geçemedi**. Değişimlerin seyrekleştiği [eski sabit sıralı denemede](tests/SightTransitionChecks.cs) hata 0,1898’den 0,1765’e düştü. Önceki sonucu hiç kullanmayan hesap 0,1465 ile yine daha iyiydi.

Parametreler ve algılayıcı sonuçları simülasyona ait. Başka iki papağan türündeki [yeniden öğrenme çalışması](https://pubmed.ncbi.nlm.nih.gov/29656091/) renk ayırt etme görevlerinde davranışı ölçtü. Bu çalışmadan modelin zaman sabiti ya da Jako’nun sözcükleri anladığı sonucu çıkarılamaz.

## Son görüntünün katkısı

[Önceki denemede](#tanıdık-bir-sözcüğün-değişen-bağlamı) dört gözlemden oluşan her grupta iki tanıdık sözcük de her iki sırada yer aldı. Eşlik eden sözcükler hep yeniydi. Eşleşmeyi her grupta tersine çevirince aynı sözcüğün aynı konumdaki algılayıcı sonucu da her seferinde değişti. Model grup numarasını veya değişim takvimini bilmiyor.

[Yeni bellek](src/SightTransitions.cs) aynı gözlemlerde iki saptama oranını karşılaştırıyor. Biri aynı sözcüğün aynı sırada bulunduğu önceki uygun çiftte nesnenin saptanıp saptanmadığını ayırıyor. Diğeri tüm sonuçları birlikte sayıyor. Aradaki fark hem önceki tahminin hem de genel oranın hatalarını öngörmeye yardımcı olduysa önceki tahmini düzeltebiliyor. Dağınık kanıtın ağırlığı azalıyor. Bu süzgeç istatistiksel anlamlılık göstermiyor.

Karşılaştırma sözcük çözüldüğünde sabitleniyor. Önceki sonuç eksikse, belirsizse veya henüz gelmediyse eski tahmin korunuyor. Geç gelen görüntü daha yeni sonucun üzerine yazamıyor. Son saptama bilgisi yalnız o oturum ve kamera dizisinde kullanılıyor. Kalıcı kayıtta sayaçlar ve ağırlıklı toplamlar tutuluyor. [Panel](src/CareReading.cs) iki tahmini aynı gözlemlerde karşılaştırıyor. Bu hesap davranış komutu üretmiyor.

| [Yapay eşleşme](tests/PairedSightChecks.cs) · ilk 96 gözlem | Önceki ortalama karesel hata | Son görüntü bilgisiyle |
|---|---:|---:|
| Dört gözlemde bir değişim | 0,2652 | 0,0853 |
| Sekiz gözlemde bir değişim | 0,2643 | 0,2643 |

İkinci örüntü için daha uzun bir geçmiş gerekiyor. Aynı sonucun ardından iki olasılık da gelebiliyor. Tabloya önceki sonucun henüz bulunmadığı ilk gözlemleri de kattık.

**Değişim sıklığı azalınca ne oldu?** [Her koşulda 16 yeni dizide](tests/SightTransitionChecks.cs) ilk 96 gözlem boyunca her grup sınırında eşleşmeyi %95 olasılıkla tersine çevirdik. Öğrenme sürerken sonraki 96 gözlemi ölçtük. Son sütunda yalnızca önceki sonuca göre hesaplanan oran var.

| Sonraki değişim olasılığı | Önceki tahmin | Düzeltilmiş tahmin | Koşullu oran |
|---|---:|---:|---:|
| %95 | 0,2529 | 0,0518 | 0,0390 |
| %50 | 0,2486 | 0,2689 | 0,3482 |
| %5 | 0,1465 | 0,1898 | 0,3820 |

Değişimler seyrekleşince düzeltme 16 dizinin tamamında önceki tahminin gerisinde kaldı. Eskiden güvenilir olan bağın etkisi gereğinden uzun sürdü. Sık değişimlerde ise basit koşullu oran düzeltmeden daha iyiydi.

[Van Horik ve Emery](https://pubmed.ncbi.nlm.nih.gov/29656091/) iki Neotropik papağan türünde renk eşleştirmelerinin tersine çevrilmesini inceledi. Eski deneyimin yeni örneklere nasıl taşındığı sorusu için [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/20) çalışmasından da yararlandık. Burada yazılımın algılayıcı sonuçlarını tahmin etmesini ölçüyoruz. Bu sonuçlarla Afrika grilerinin bilişsel esnekliğini değerlendiremeyiz.

## Tanıdık bir sözcüğün değişen bağlamı

Nesne algılayıcısı bir gözlemde nesneyi saptadı, diğerinde saptamadı. Bu sırayı koruyup sonuçlarla eşleşen tanıdık sözcükleri değiştirdik. Yanlarındaki sözcük her seferinde yeniydi. Toplam saptama oranı sabit kalırken model ilişkinin tersine döndüğünü öğrenebilecek miydi?

[Yeni görsel bellek](src/PairedSight.cs) tanıdık sözcüğün ilk ve ikinci sırada duyulduğu deneyimleri ayrı tutuyor. Her uygun nesne sınıfı için dört tahmini karşılaştırıyor. Bunlar [önceki hesap](src/SoloVision.cs), aynı sıradaki tüm eski çiftlerin saptama oranı, yakın geçmişe ağırlık veren oran ve diğer sıranın oranı. Oranlara başlangıçta yarım olumlu ve yarım olumsuz gözlem payı ekleniyor. Veri yoksa o aday önceki hesabı kullanıyor. Dört ağırlık, geçmiş karesel hataların zamanla azalan toplamına göre exp(−2 × toplam) ile hesaplanıyor.

Yakın geçmişteki ölçümlerin ağırlığı tanıdık sözcük bağımsız olarak dört kez duyulduğunda, hataların ağırlığı ise 32 kez duyulduğunda yarıya iniyor. Sonucu belli olan en yeni duyumu referans alıyoruz. Geç gelen görüntü, sözcüğün asıl duyulma sırasındaki ağırlığını koruyor. Tahmin sözcük çözüldüğünde sabitleniyor. Eksik gözlemler ve belirsiz sınıflar sonuç sayılmıyor. Bu süreler model varsayımları. Eski kayıtlara sonradan sıra bilgisi eklenmiyor.

| [Yapay gözlemler](tests/PairedSightChecks.cs) · ortalama karesel hata | Önceki hesap | Aynı sıradaki tüm çiftler | Yakın geçmiş | Öğrenilen karışım |
|---|---:|---:|---:|---:|
| İlk 96 eşlikçi | 0,0537 | 0,0123 | 0,0226 | 0,0169 |
| Eşleşmenin tersine döndüğü sonraki 96 | 0,4554 | 0,5050 | 0,0876 | 0,1215 |
| İlk eşleşmeye dönülen son 96 | 0,1901 | 0,1707 | 0,0876 | 0,0876 |
| Ayrı dizi, dört gözlemde bir yön değişimi, ilk 96 | 0,2589 | 0,2820 | 0,3276 | 0,2652 |

**Karışımın geride kaldığı durumlar.** Eşleşme olasılığı %80 olan 12 rastgele dizide ilk 96 gözlemden sonra ilişkiyi tersine çevirdik ve sonraki 96 gözlemi ölçtük. Karışım 12 dizinin tamamında önceki hesabı geçti. Ancak 0,2282 hata ile yakın geçmişin 0,1948 değerinin gerisinde kaldı. Eşleşme rastgele olduğunda önceki hesabı yalnızca 3 dizide geçti. Sabit 0,5 tahmini bile 0,2500 hatayla karışımın 0,2555 değerinden iyiydi.

[Panel](src/CareReading.cs) önce her gözlemdeki sınıfların hatalarını ortalıyor, sonra her gözleme eşit ağırlık veriyor. Konuşma çevresindeki görüntülere sözcük çözülmeden önceki anlar da girebiliyor. Bu istatistikler görüntü, ses veya eşlikçi kimliği saklamıyor. Kuşa hareket veya konuşma komutu vermiyor.

Bağlam sorusu için [*The Alex Studies* kitabının 14. bölümünden](https://ereader.perlego.com/1/book/1812692/20) ve [Pepperberg ile Wilcox’un daha önce adlandırılan nesneler için renk adlarının öğrenilmesini inceleyen çalışmasından](https://pubmed.ncbi.nlm.nih.gov/10994837/) yararlandık. Bu karşılaştırmadan sözcüğün anlamının kavrandığı sonucunu çıkaramayız.

## Stres ve yorgunluk birlikte değiştiğinde

Bir sesin ardından stres ve yorgunluğun bazen birlikte arttığını, bazen birlikte azaldığını düşünelim. Başka bir duyumdan sonra ise biri artarken diğeri azalıyor. Tek tek ortalamalara bakınca değişimler birbirini götürebilir. Bellek aradaki ilişkiyi yine de öğrenebilir mi?

[Beden belleği](src/BodyCoupling.cs) yedi ölçümün oluşturduğu 21 çiftin her biri için **aynı deneyimdeki** iki değişimin çarpımını ortalamaya katıyor. Değişimi, başlangıç değerinin karesinden son değerin karesini çıkararak hesaplıyoruz. Yönler aynıysa çarpım pozitif. Büyük değişimler daha ağır basıyor. [Panel](src/CareReading.cs) yeterli desteği olan en güçlü örüntüyü gösterebiliyor. Bu bilgi davranış komutu üretmiyor.

Duyum başladığında tahminleri sabitliyoruz. Sonuç geldiğinde karesel hatayı o deneyimdeki beş alternatifin en iyisiyle karşılaştırıyoruz. Bunlar sıfır, diğer duyumların tahmini, aynı duyum için iki ayrı ortalamanın çarpımı ve [karar anındaki beden ölçümlerine dayanan iki hesap](src/BodyContext.cs). Bu hesaplardan biri iki tahmini çarpıyor. Diğeri doğrudan çarpımı tahmin ediyor. Bellek karşılaştırmadan sonra güncelleniyor. Panel hem çarpımın hem de hata farkının dağılımını dikkate alıyor. Bu süzgeçler 21 çift arasında tesadüfi eşleşme olasılığını ortadan kaldırmıyor.

| [Yapay deneyim dizisi](tests/BodyCouplingChecks.cs) | 3.520 olayda ilişkinin gösterildiği sayı |
|---|---:|
| Yalnız duyum ilişkiyi haber veriyor | 3.520 |
| İki duyumun ardından aynı ilişki görülüyor | 0 |
| Yönler birbirinden bağımsız değişiyor | 0 |
| Başlangıçtaki susuzluk ilişkiyi açıklıyor | 0 |
| İki başlangıç düzeyi ayrı ayrı yönleri açıklıyor | 0 |
| İki başlangıç düzeyi birlikte yalnızca ilişkiyi açıklıyor | 0 |

Her satırda 320 olaylık 16 dizinin son 220 olayını saydık. Tek başına hiçbir yön panel koşullarını karşılamadı. Susuzluk örneğinde beden ölçümlerinden gelen iki ayrı tahmini çarpınca ortalama karesel hata 0,000812 oldu. Çarpımı doğrudan tahmin edince hata 0,000000000001’in altına indi. Duyum ek bir üstünlük sağlamadı.

**Yeni örneklerdeki sınır.** *The Alex Studies* ve [Pepperberg’in Alex ile yaptığı çalışmadaki](https://pubmed.ncbi.nlm.nih.gov/16812572/) tanıdık ve yeni örnek ayrımından yararlandık. İki değişimin büyüklüğünü 0,18’den 0,09’a düşürdük. Ek öğrenme olmadan 64 örneğin tamamında yön doğru kaldı fakat tahmin edilen çarpım dört kat büyüktü. Bu yapay veriler Afrika grisinin ne hissettiğini göstermez. Eski kayıtlardan eksik eşleşme türetmiyoruz.

## Yükü önce hangi ayak alıyor?

[Uçuş modeli](src/BirdMotion.cs#L482-L514) sol ayağa daha erken temas zamanı veriyor. [İki temas zamanı](src/FlightMotor.cs#L127-L128) uçuş süresinin %86,5 ve %88,7’sine denk geliyor. İki saniyelik bir uçuşta aralarında **44 ms** var. Bunu, ilk basınç ölçümünde sol ayağın payını önceki eklem sinyallerinden tahmin edip edemeyeceğimizi araştırırken bulduk.

Beş yerel konum arasındaki [20 yönlü rotanın](tests/HockReturnChecks.cs) her birini bir kez işledik. Bir gözlemci her kareyi, öteki **aynı hareketin** her dört karesinden birini aldı. İki ölçümü de uçuşun ilk karesinde başlattık.

| Örnekleme | Uçuş başlangıcından yükün ilk ölçüldüğü dönüşe kadar | Sol ayağın payı | Rota başına örnek |
|---|---:|---:|---:|
| 40 Hz | 1,750 sn | Her seferinde %100 | 1 |
| 10 Hz | 1,800 sn | %96,98–97,94 | 1 |

40 Hz’de ilk örnekten sonra geçmiş ortalama her sonucu tek başına doğru tahmin etti. 10 Hz’deki ilk ölçümde ikinci ayak da yük almaya başlamıştı. Bu sonuçlardan öğrenilmiş bir ayak tercihi veya Juli’nin yanına inişle ilgili bir sonuç çıkaramayız. [*Forpus coelestis* türünün inişlerini inceleyen çalışmada](https://pubmed.ncbi.nlm.nih.gov/31385573/) hareket ve kuvvetler ayrı ölçüldü. Bu çalışma Afrika grileri için böyle bir sıra veya süre vermiyor.

**Modelin öğrendiği ilişki** ölçülen yük kalktığında [iki bacaktaki](biology.tr.md#uçuşta-bacaktan-gelen-sinyal) aktarma hücrelerinin atımlarına dayanıyor. [Oturum belleği](src/HockReturn.cs) yük ölçülmeden geçen her 250 ms sonunda tahminini yeniliyor. Soldaki açılma ve kapanma atımlarının farkından sağdaki farkı çıkarıyor. Ölçüm gecikse de zaman sınırından sonraki atımlar tahmine katılmıyor. Yük dönmeden önceki son tahmin yalnızca bir kez değerlendiriliyor. Daha sonraki geçerli kare sonucu kesinleştiriyor. Ölçüm eksikse dizi kesiliyor.

[Panel](src/CareReading.cs) aynı geçmişten hesaplanan ağırlıklı ortalamayla doğrusal tahmini karşılaştırıyor. Her doğrulanmış örnekte önceki ağırlığın %95’i korunuyor. Eğim için bir birimlik düzenleme katsayısı kullanılıyor. Sinyal veya sonuç yeterince çeşitlenmediyse panel bunu belirtiyor. Bu hesap hareket komutu vermiyor.

**Yeni bir örneğe aktarım.** *The Alex Studies* ve [Pepperberg ile Brezinsky’nin çalışmasındaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) aktarım sorusundan hareketle ayrı bir deneme yaptık. İlk 64 yapay örnekte bir eklem 90°’den ±10° değişti, diğeri sabit kaldı. Sol ayağın payı sırayla %34 ve %66 oldu. İlk kez gösterdiğimiz yeni çiftte iki eklem zıt yönlerde 8’er derece değişti. Pay %26 veya %74 oldu. İki eşlemeyi de her iki yönde denedik.

Geçmiş ortalamanın hatası 23,59–24,41 yüzde puandı. Kurduğumuz ilişki korunduğunda eklem sinyalleriyle hata yaklaşık 0,08 puan, tersine döndüğünde **47,92 puan** oldu. İlk hareketleri koruyup ilişkiyi tersine çevirdiğimiz ayrı denemede ilk 14 dönüşte ortalama, sonraki 22 dönüşte eklem sinyalli tahmin daha yakındı. Bu sayılar kurduğumuz öğrenme örneğine özgü.

## Tırnakların kabuğa değdiği yer

Gövde yana kaydığında iki ayak da dal düzmüş gibi onunla birlikte taşınıyordu. Dalın kıvrıldığı yerde tırnaklar ahşabın içine girebiliyordu. [Yeni hesap](src/ShiftedSoles.cs) Jako kendi dalında dururken kalçaların kayma sonrasındaki konumunu ve her ayağın yatay yerini koruyor. Her ayağı ayrı ayrı o noktadaki yüksekliğe, derinliğe ve dalın yarıçapına uyduruyor.

[36 yapay sahneyi](tests/ShiftedSoleChecks.cs) boyun temas hesabı açık ve kapalı olarak iki kez işledik. **72 karşılaştırmanın tamamında** uyarlamadan önce en az bir tırnağın 3B modelindeki bir köşe noktası ahşabın içindeydi. Uyarlamadan sonra **hiçbirinde** böyle bir nokta bulmadık. Bacak parçalarının uzunluklarını, parmak bağlantılarını ve iki temas gölgesini de denetledik. Köşelere bakarak yüzeylerin hiçbir yerde kesişmediği sonucuna varamayız.

[Eklem modeli](src/Plumage.cs) iki bacağı birlikte güncelliyor. [Ayrı bir kümedeki 250 duruşun](tests/BarkReachChecks.cs) 234’ünde uyarlama uygulandı. 11’inde tek bacak dala yetişti, beşinde bir tırnak dalın ucunu aştı. [Yalnız bir ayağın önüne engel koyduğumuzda](tests/BarkPlacementChecks.cs) da iki bacak ilk duruşunu korudu. Ekrandaki ve paylaşılan 3B modeldeki eklem konumları aynı.

Uyarlanmış duruş bir basınç ölçümü üretmiyor. Ayakları yalnızca kayma bittikten sonra uyarladığımızda altı uzun kayma devam etti. Bu denetimler dalda sabit duruşu kapsıyor. Canlı oturumdaki uçuş ve iniş henüz doğrulanmadı.

## Boynun esnemesi tek başına yeter mi?

[Altı uzun kaymada](#eğri-dalda-uzun-bir-kayma) dalın eğrisi boyunca kanat sınırını aşmadan geçmek için gereken boyun esnemesinin alt sınırı bile modelin izin verdiği değeri geçti.

| Ekran ölçeği | Düz çizgi | Dalın eğrisi | Model sınırı |
|---|---:|---:|---:|
| 1× | 3,44 px | 6,00–8,99 px | 5,37 px |
| 2× | 6,87 px | 12,05–18,14 px | 10,75 px |

Kanadın izdüşümünü ve başın yönünü sabit tuttuk. [Hesap](src/HeadContact.cs), başın üstü ve gaga için ayrı ayrı yüksüz duruştan başlıyor. Her düz parçada temas sınırlarına olan uzaklıklar doğrusal değişiyor. Parçanın uçlarını ve iki uzaklığın sıralamasının değiştiği her noktayı kontrol ediyoruz. Baş ve gaganın aynı anda açıkta kalması gerektiğinden iki ayrı sonucun büyüğü bir alt sınır veriyor. Bu değerin model sınırında kalması tek başına yolun açık olduğunu kanıtlamıyor. [512 geometride](tests/NeckAfferentChecks.cs) sabit konumlar, ters yön ve bölünmüş yollarla hesabı ayrıca kontrol ettik.

[Altı yapay sahnenin](tests/ShiftedSoleChecks.cs) her birinde başa uygulanan kayma yukarı doğru 0,03437 model birimiydi. [Boyun devresinde](biology.tr.md#boyundan-gelen-sinyal) 75 ms içinde beş atım sinapslara ulaştı, aktarma hücresi bir kez ateşledi. Daha büyük varsayımsal değerler devreye girmedi. Sonraki çalışmada [bacakların erişimini yerleşimden önce denetledik](#kendi-dalında-daha-kısa-kayma).

## Eğri dalda uzun bir kayma

İlk hesapta diğer kuşun kanat sınırı üst üste birkaç ölçümde gövdeyle örtüştüğünde [temas hesabı](src/RoomTravel.cs) dalda duran kuşu yana kaydırabiliyor. [36 yapay düzende](tests/ShiftedSoleChecks.cs) gövdenin ekrana yansıyan biçimini ve uygulamadaki boyun esnemesi hesabını kullandık. Kamera açısını, ekran ölçeğini, yönü ve kanadın uzanma mesafesini değiştirdik. Her seferinde aynı yönde, ilk tutuşa yatayda bir piksel daha yakın konumu inceledik.

| Bir piksel daha yakın konumda ne oldu? | Örnek |
|---|---:|
| Gövde hâlâ kanat sınırıyla örtüşüyordu | 18 |
| Baş hâlâ kanat sınırıyla örtüşüyordu | 12 |
| Konum açıktı. Geçiş kontrolü bu seçeneği eledi | 6 |

Altı örneğin hepsi aynı yönde ve 13° kamera açısında ortaya çıktı. Kayma **1× ölçekte 180 piksele, 2× ölçekte 381 fiziksel piksele** ulaştı. Bir piksel daha kısa yolda gaga her seferinde kanat sınırının içinden geçiyordu. Seçilen yolun iki ucu yuvarlama sonrası aynı yükseklikte kaldı ve düz çizgide gaga kanat sınırına girmedi. Aynı iki piksel arasında dalın eğrisini izleyen hesapta altı örnekte gaga, dördünde başın üstü de kanat sınırıyla örtüştü.

[Yol karşılaştırması](src/RailTrace.cs) boynu ve kanadı sabit tutarak dalın her parçasında [baş ve gaga sınırlarını ayrı ayrı](src/HeadContact.cs) inceliyor. [Bacakların izdüşümünde](src/LegProjection.cs) bu 36 düz kaymada yalnızca ara konumda ortaya çıkan ek bir örtüşme bulmadık. [Ayrı bir kontroldeki ince şerit](tests/LegProjectionChecks.cs) ise bacaklardan biriyle yalnızca arada örtüştü.

Bunlar ekran üzerinde hesaplanan olası yollar. Canlı oturumda uçuş gözlemlemedik veya basınç ölçmedik. Panelin bu farkı göstermesi rotayı, tutuşu ya da kararları değiştirmiyor. Ardından boynun ne kadar esneyebileceğini inceledik.

## Algılayıcı bir nesne bildirmediğinde

Algılayıcı, tek başına duyulan X sözcüğüyle ilgili 16 net gözlemin hepsinde aynı nesne sınıfını bildirdi. Y ile ilgili 16 net gözlemin hiçbirinde bildirmedi. Önceden yeni bir sözcükle birlikte duyulduğunda yalnızca X bu sınıf için tahmin üretebiliyordu. [Görsel öğrenme modeli](src/SoloVision.cs) artık Y ile daha düşük bir oran da öğrenebiliyor. Ortak oran 1/2. Örnek sayısına göre farkı küçülttüğümüzde X için 5/6, Y için 1/6 elde ediyoruz. Bunlar konuşma çevresindeki algılama tahminleri. Görüş alanının dışında kalan nesne hâlâ orada olabilir.

Kamera akışı eksikse kanıt eklenmiyor. Belirsiz görüntülerde iki uç olasılığı kontrol ediyoruz. Y ile ilgili bütün belirsiz gözlemlerde nesnenin algılandığını, diğerlerinde algılanmadığını varsaysak farkın yönü korunur mu? Tersini varsaysak ne olur? Eşitlik veya yön değişimi mümkünse o karşılaştırmayı yapmıyoruz. Sözcük tek başına duyulduğunda daha sonra gelen ilk doğrulanmış görüntü önceki hata geçmişini koruyor. Kamera sonucunu bekleyen tahmini değiştiremiyor.

[Sayısal kontrolde](tests/SoloContrastChecks.cs) bir sözcük için dört, diğerleri için beş gözlemi doğrulanmış algılama, net görüntüde algılanmama ve belirsiz görüntü olarak dağıtmanın 315 yolunu inceledik. 65 durumda oran kesin olarak daha düşük, 65 durumda daha yüksekti. Daha önce dışarıda kalan ve nesnenin hiç algılanmadığı 34 durum hesaba katıldı. Belirsiz görüntülere göre sonucu değişebilen 76 karşılaştırma elendi.

Tek sözcük geçmişini sabit tutup her koşulda 96 yeni eşlikçi için algılayıcının sonucunu değiştirdik. Ortalama karesel hatanın düşük olması daha iyi. Birleşik tahmin, sözcüğün bulunduğu sıradaki eski hataları ve [diğer sıradan aktarımı](#tanıdık-bir-sözcüğün-yanına-yeni-bir-sözcük-gelince) da kullanıyor.

| Y içeren ikililerde algılama | Ortak oran | Y tek başına | Birleşik |
|---|---:|---:|---:|
| Hiçbirinde | 0,2500 | 0,0278 | 0,0408 |
| Her sırada örneklerin yarısında | 0,2500 | 0,3611 | 0,2556 |
| Y yalnızca ikinci sıradayken | 0,2500 | 0,3611 | 0,1586 |
| Hepsinde | 0,2500 | 0,6944 | 0,2581 |

İlişki tamamen tersine döndüğünde birleşik tahminin hatası hâlâ ortak oranın üzerindeydi. [Pepperberg, Alex’in nesneler arasında benzerlik ya da fark bulunmadığını nasıl bildirdiğini inceledi.](https://pubmed.ncbi.nlm.nih.gov/16812572/) Bu simülasyonda görsel kanıtın eksikliğiyle ilgili daha dar bir soruyu ele aldık. Sonuçlar Jako’nun yokluk kavramını anladığını göstermiyor. Hesap, konuşmasını veya hareketlerini yönlendirmiyor.

## En belirgin ipucunun ardından hiçbir şey değişmezse

[Duyusal iz](src/SensoryCircuit.cs), belirgin ipuçlarına ve ipucu, seçim, sonuç arasında kısa süre geçen olaylara daha fazla ağırlık veriyor. [Beden belleği](src/BodyOutcomes.cs) artık yedi beden ölçümünün her biri için ikinci bir hesap tutuyor. İki hesap da ipucu belirdiğinde sabitlenen tahminleri aynı sonuçla karşılaştırıyor. Her değerlendirmede eski katkılar 0,95 ile çarpılıyor. Karşılaştırma için o olayda daha az hata yapan tahmin kullanılıyor. Biri düzeyin aynı kalacağını varsayıyor, diğeri öteki ipuçlarından yararlanıyor. İkinci hesap hata farkını ayrıca duyusal izin ağırlığıyla çarpıyor. [Öğrenme hızı](src/AffectiveMemory.cs) değişmiyor.

[16 yapay geçmişte](tests/BodyCreditChecks.cs) sekiz ipucu çiftinden oluşan her grupta bir çiftin ardından stres aynı kaldı. Kalan yedi çiftte stres düzeyinin karesi iki ipucu için zıt yönlerde 0,15 değişti. Ağırlığın hangi çifte denk geldiğinin etkisini ayırmak için bir çifte 1, diğerlerine 0,08 ağırlık verdik. Her geçmişte 320 çift vardı. İlk 100 çiftten sonraki tahminleri saydık. Stresin aynı kalmasını her iki yön için de hata saydık.

| Tam ağırlık verilen çift | Gösterilen tahminler içinde yönü doğru olanlar | İkinci hesabın da desteklediği tahminler içinde yönü doğru olanlar |
|---|---:|---:|
| Stresin değişmediği çift | 6.130 / 7.010 | 18 / 86 |
| Gruptaki bir sonraki çift, sondaysa ilk çift | 6.160 / 7.040 | 6.160 / 7.040 |

İlk durumda yalnızca ikinci hesabın desteklediği tahminleri seçseydik 6.112 doğru tahmini kaybederdik. İpucu belirdiğinde sonuca kadar ne kadar zaman geçeceği henüz bilinmiyor. [Panel](src/CareReading.cs) yönleri koruyor. Etkin örnek sayısı ikiyi geçtiğinde ağırlıklı hesapta ipucunun katkısı hâlâ belirsizse süre ve dikkatin etkisine işaret ediyor. Eski kayıtlarda yeni hesap ilk değerlendirilebilir sonuçla başlıyor. Bu karşılaştırma simülasyondaki stres sinyaliyle sınırlı. Duygu durumu ve kararlar değişmiyor.

## Aynı ayaklarda farklı bir örüntü

[Pepperberg’in Alex ile çalışmasında](https://pubmed.ncbi.nlm.nih.gov/16812572/) eğitimde kullanılmayan nesne çiftleri de vardı. Buradan, önceki deneyimin yeni bir örneğe aktarılıp aktarılamayacağı sorusunu aldık. [Bizim karşılaştırmamız](biology.tr.md#farklı-bir-tutuşta-ilk-tahmin) simülasyondaki basınçla sınırlı. Bu sonuçla kavram öğrenildiğini ya da Afrika grisinin fizyolojisinin doğrulandığını söyleyemeyiz.

[Üç yapay basınç eğrisinin](tests/GripForecastChecks.cs) her birinde 96 tahminin tamamı 20 Hz, 100 Hz ve her karenin sekiz kez okunduğu düzensiz örneklemede 10⁻¹⁰ tolerans içinde uyuştu. Her düzen eğimin değiştiği noktaları yakaladı. Düzensiz örneklemede aralık sınırındaki değerler 17 ms sonra ara değer hesabıyla elde edildi. Bir sonraki sınıra 233 ms kalmıştı. İki ölçüm arasında gizli kalan bir değişim yine de kaçabilir.

## Dalga hangi karede oluştu?

[Çizim motoru](src/FeatherRenderer.cs), [masaüstündeki konum](src/Habitat.cs) kesinleşmeden suyu ve ayak gölgelerini hesaplıyordu. Konum düzeltildiğinde gölge bir kare boyunca dalın eski noktasında kalabiliyordu. [Sanal bir kanadın gövdeyle örtüştüğü 36 örneğin](tests/ShiftedSoleChecks.cs) tümünde başlangıçta iki ayak gölgesi de görünüyordu. Düzeltme anında eski yerde gölge kalan örnek sayısı 36’dan 0’a indi. Yana kayma hâlâ gerçekleşiyor.

[Su yüzeyi](src/PerchFurniture.cs) artık her duruşta bir kez, gaga duyusunun da kullandığı son uç konumunu alıyor. [Üç ayrı sahnede](tests/PlacedFurnitureChecks.cs) karşılaştırma anını ilk sahnedeki dalganın başladığı kare belirledi. O karede ikinci gaga kabın dışına kayınca su durgun kaldı. Üçüncü gaga suya dönünce aynı karede dalga oluştu. Her sahnede su yüzeyinin 855 noktasının yüksekliği görsel ağın girişinde çizimle uyuştu. Bu ölçüm, görünürlük ve tanımadan önceki aşamayı kapsıyor. Su miktarı ve kararlar değişmedi.

## Stres değişimini iki beden sinyali birlikte açıklıyorsa

[Yapay bir örnekte](tests/BodyProductChecks.cs) susuzluk ve yorgunluk birlikte yüksek veya birlikte düşükken stres azaldı. Biri yüksek, diğeri düşükken arttı. Duyusal ipucu her seferinde yönü doğru gösteriyordu. Beden sinyalleri tek başlarına belirsizdi. Ayrı ayrı etkilerini toplamak da örüntüyü yakalayamadı.

[Beden belleği](src/BodyOutcomes.cs) artık ipucunu bütün deneyimlerden öğrenen [ikinci bir modelle](src/BodyContext.cs) de karşılaştırıyor. Bu model yedi başlangıç düzeyinin karelerini ve bunların ikişerli 21 çarpımını kullanıyor. Katsayıları deneyimle öğreniyor. İpucu belirdiğinde katsayıları sabitliyor, karar anındaki beden ölçümlerini kullanıyor ve sonuçtan öğrenmeden önce tahminini puanlıyor. Önceki kontroller korunuyor. Yeni karşılaştırma yalnızca paneldeki tahmini geri tutabiliyor.

| İki başlangıç düzeyinin sonuçla ilişkisi | Önceki kontrollerden geçen tahmin | Yeni kontrolden de geçen |
|---|---:|---:|
| İkisi birlikte yönü her zaman gösteriyor | 7.040 | 0 |
| İkisi de yönden bağımsız değişiyor | 7.040 | 7.040 |
| İkisi birlikte yönü 0,8 olasılıkla gösteriyor | 7.040 | 7.040 |

Her satırda 320 olaylık 32 dizinin son 220’şer olayını saydık. İpuçları ve stres değişimleri üç satırda da aynıydı. İlk satırda ipucunun katkısını beden örüntüsünden ayıramıyoruz. Bu sayılar neden sonuç ilişkisi göstermiyor.

*The Alex Studies* ve [göreli büyüklük çalışmasındaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) ayrımdan yola çıkarak yeni örnekleri ayrıca inceledik. İlk satırdaki her dizinin ardından öğrenmeyi durdurup dört yeni birleşimi ölçtük. Kareleri 0,32 ve 0,68 olan düzeyler yerine 0,41 ve 0,59 kullandık. Doğrusal model 128 örneğin 65’inde, çarpımları kullanan model 128’inde de kurgulanan yönü buldu. Ancak ikinci modelin tahmin ettiği değişim 0,18’den yaklaşık 0,045’e düştü. Yönün doğru olması değişimin büyüklüğünü doğrulamıyor.

**Uyum zaman alıyor.** Ayrı 32 dizide ilişkiyi bozup sonra geri getirdik. İlişki geri geldiğinde eski tahmin 320 olayda 80 kez daha görünebildi. Her dizinin son 80 olayında bu tahmin tamamen geri çekilmişti.

Eski kayıtların puanları korunuyor. Çarpım istatistikleri yeni gözlemlerle başlıyor. [Afrika grilerinde kortikosteron metabolitlerini inceleyen çalışma](https://pubmed.ncbi.nlm.nih.gov/27672512/) bu sanal stres değerini ölçmeye yarayan bir ölçek sunmuyor. Hesap duygu durumuna ve kararlara müdahale etmiyor.

## Ayakların arasına ne sığar?

Bu ilk karşılaştırmada olası tutuşu ayakların kopyaları üzerinde hesapladık. Artık iki bacak da koşulları sağladığında [aynı geometri dalda duran kuşa uygulanıyor](#tırnakların-kabuğa-değdiği-yer).

İki bacağı çevreleyen dikdörtgen aradaki boşluğu da kapsıyor. Jako’nun kendi dalındaki bir konum düzeltmesinde [yeni ölçüm](src/LegProjection.cs), her bacağın, parmakların ve pençelerin ekrana yansıyan üçgenlerini o andaki engel dikdörtgenleriyle karşılaştırıyor. Sadece kenarların değmesi örtüşme sayılmıyor. Her iki ayak da dalın karşılıklı yüzlerine erişebiliyorsa panel aynı duruş ve aynı engellerle üç konumu karşılaştırıyor.

| Konum | En az bir bacağın ekrandaki engelle örtüştüğü örnekler |
|---|---:|
| Önceki konum | 12 / 36 |
| Ekranda gösterilen konum | 0 / 36 |
| Kalçalar yeni konumdayken her ayağın ayrı ayrı dala oturduğu varsayımı | 0 / 36 |

[Aynı 36 yapay örneği](tests/ShiftedSoleChecks.cs) iki kez çalıştırdık. Çarpışma hesabında önce basitleştirilmiş bir gövde, ardından WPF’nin ekrana yansıttığı vücut bölgelerini kullandık. İki çalıştırmada da tablodaki toplamları bulduk. Başka vücut bölgeleri de düzeltmeye yol açabilir. Tablo yalnızca son konumları kapsıyor. [Ayrı kontrollerde](tests/LegProjectionChecks.cs) ince bir şerit yalnızca üçüncü konumda tek bacakla örtüştü. Ayaklar arasındaki engel yalnızca dış dikdörtgenle kesişti. Üç kamera açısı ve üç ölçekte izdüşüm sınırları WPF ile eşleşti.

[Pasifik papağancıklarının inişlerini inceleyen çalışma](https://pubmed.ncbi.nlm.nih.gov/31385573/) ayak hareketlerini ve kuvvetleri ayrı ölçtü. Bizim karşılaştırmamız yalnızca geometriyi gösteriyor. Buradan kuvvet, derinlik veya Afrika grisine özgü bir ölçü çıkaramayız. Bu hesap ayağı oynatmıyor ve basınç sinyali üretmiyor.

## Tanıdık bir sözcüğün yanına yeni bir sözcük gelince

Bir sözcük tek başına duyulduğunda kurulan görsel bağ, yanına ilk kez başka bir sözcük geldiğinde işe yarıyor mu? [*The Alex Studies* kitabının 14. bölümü](https://ereader.perlego.com/1/book/1812692/20) ve [Afrika grilerinde ortak dikkat çalışması](https://pubmed.ncbi.nlm.nih.gov/8858848/) bağlamın tahmine etkisini incelememize esin verdi. Algılayıcının kayıtlarından sözcük anlamının öğrenildiği sonucunu çıkaramayız.

[Yeni bellek](src/SoloVision.cs) zamanlaması bilinen, eksiksiz ve tek sözcüklü gözlemleri ayrı sayıyor. Doğrulanan görüntü bir kez sayılıyor. Nesne tek karede kalmışsa o sınıf belirsiz kalıyor. Eksiksiz izlenen boş sahne olumsuz bir algılama sonucu sayılıyor. İki sözcüklü örneklerde eşlik eden sözcüğün ilk bağımsız duyuluşu şart. Yeni iz, sözcük dizisini saklamadan her sıra için toplamları tutuyor.

Ses çözüldüğünde model her uygun nesne için üç tahmini sabitliyor. İlki tek başına duyulan tüm sözcüklere dayanıyor. İkincisi tanıdık sözcüğün geçmişini örnek sayısına göre ağırlıklandırıyor. Üçüncüsü aradaki farkı tanıdık sözcüğün diğer sırada olduğu önceki örneklere göre ayarlıyor. Birleşik tahmin, aynı sıradaki geçmiş karesel hataların toplamı arttıkça ilgili tahminin ağırlığını üstel olarak azaltıyor. Yeni sonuç bu ağırlıkları ancak puanlandıktan sonra etkiliyor. Konuşmanın çevresindeki süreyi değerlendirdiğimiz için nesne ses çözülmeden önce görülmüş olabilir.

[Yapay örnekte](tests/SoloVisionChecks.cs) algılayıcı nesneyi tek başına duyulan 16 X örneğinin tamamında doğruladı. 16 Y örneğinin hiçbirinde doğrulamadı. Ardından her koşulda 96 farklı yeni eşlikçi kullandık. Ortalama karesel hatanın düşük olması daha iyi.

| İki sözcüklü örneklerde nesne | Tüm tek sözcükler | Yalnız X | Diğer sıra | Birleşik |
|---|---:|---:|---:|---:|
| Her zaman | 0,2500 | 0,0278 | 0,0487 | 0,0408 |
| Her iki sırada da örneklerin yarısında | 0,2500 | 0,3611 | 0,2500 | 0,2556 |
| Yalnız X ilk sıradaysa | 0,2500 | 0,3611 | 0,4444 | 0,1586 |

Birleşik tahmin yalnız son koşulda en iyi sonucu verdi. Aynı koşulda diğer sıradan doğrudan aktarım özellikle yanıltıcıydı. Kamera kuyruğundan geçen sekiz ek örnekte erken ve geç ses çözümünde eksik görüntü akışı ile boş sahne ayrıldı. Eski kayıtlara geçmiş tek sözcük gözlemi eklenmiyor. Bu tahminler seslenme ve hareket seçimine karışmıyor.

## Susuzluk stresi de öngörüyorsa

**Düzeltme.** [Önceki örnekte](tests/BodyOutcomeChecks.cs) ses her zaman başlangıçtaki susuzluk yüksekken, yüz ise düşükken ortaya çıkıyordu. Ardından stres azalıyor ya da artıyordu. Yalnız başlangıçtaki stresle karşılaştırınca ses ve yüz ek bilgi veriyor gibi görünüyordu. Oysa susuzluk da aynı yönü öngörüyordu. Bu gözlemler iki açıklamayı ayırmaya yetmiyordu.

[Beden belleği](src/BodyOutcomes.cs) artık duyusal ipucunu açlık, susuzluk, yorgunluk, uyku ihtiyacı, sosyal ihtiyaç, stres ve tüy duyusunun başlangıç düzeylerinden [birlikte üretilen tahminle](src/BodyContext.cs) karşılaştırıyor. Model tüm ipuçlarından gelen örneklerde düzeylerin kareleri arasındaki doğrusal ilişkiyi öğreniyor. Katsayıları duyum başladığında sabitliyor, karar anındaki beden ölçülerini kullanıyor ve sonucu öğrenmeden önce iki tahmini de puanlıyor. Yeni karşılaştırma mevcut kontrollere ekleniyor. İpucu güvenilir bir üstünlük sağlamıyorsa panel yön göstermiyor.

[Aynı ipuçlarını ve stres değişimlerini](tests/BodyContextChecks.cs) farklı başlangıç koşullarıyla tekrarladık. Her satır 64 yapay dizide panelin gösterebildiği stres tahminlerini sayıyor. Her dizide ilk 100 olayın ardından 220 olayı değerlendirdik. Sütunlar arasındaki tek fark, tahminin hangi karşılaştırmalardan geçmesi gerektiği.

| Başlangıçta eldeki bilgi | Önceki kontroller | Ortak karşılaştırma eklenince |
|---|---:|---:|
| Susuzluk ve yorgunluk ayrı ayrı yönü gösteriyor | 14.080 | 0 |
| İkisinin kareleri birlikte yönü gösteriyor | 14.080 | 0 |
| İkisi de yönden bağımsız değişiyor | 14.080 | 14.080 |

Son satırda gösterilen yönlerin hepsi doğruydu. Deneyde duyusal ipucunu sonucu her zaman doğru öngörecek biçimde oluşturduk. Sayılar panelin olası açıklamaları nasıl ayırdığını ölçüyor. Gerçek bir papağanın duygularını ne kadar doğru modellediğimizi göstermiyor.

**Bağlantı değişirse ne oluyor?** Ayrı 64 dizide başlangıç düzeyleriyle ipucu arasındaki bağı kaldırdık, sonra yeniden kurduk. Orta evrenin son 80 gözleminde 5.120 tahminin tamamı gösterilebildi. Son evrenin aynı bölümünde hiçbiri gösterilmedi. Uyum zaman aldı. Bir dizide bağ yeniden kurulduktan sonraki 320 olayın 86’sında panel hâlâ tahmine izin verdi.

Eski puanlar korunuyor. Yeni karşılaştırma yalnızca bundan sonraki gözlemlerden öğreniyor. Bu değişiklik ruh hâlini, kararları veya hareketi değiştirmiyor. [Afrika grilerinde kortikosteron metabolitlerini inceleyen çalışma](https://pubmed.ncbi.nlm.nih.gov/27672512/) simülasyondaki stres değeri için bir ölçü vermiyor.

## Tek uçlu tırnak

Eski tırnak daha ortasında sivriliyor, sonra yeniden genişliyordu. [İki parça](src/Plumage.cs) artık kıvrımda aynı halka üzerinde birleşiyor. Masaüstündeki görüntü, görme ağına giden veri ve ortak 3B sahne aynı biçimi kullanıyor. Parmakların izlediği yol ve basınç hesabı değişmedi.

Her ayağı [Jako’nun dalında 119 ayrı noktada](tests/ClawProfileChecks.cs) üç kavrama düzeyinde inceledik. Her satırda dört tırnaktan en az birinde belirtilen durumu gördüğümüz tek ayak duruşlarını saydık.

| 714 sabit duruş | [Önceki biçim](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/a35d2ffba5e9d299a57eccac906033bd54d55f26/jako-juli/jako) | Birleşik biçim |
|---|---:|---:|
| Tırnağın bir üçgeni çizilen kabuğu kesiyor | 209 | 0 |
| Tırnağın bir köşesi matematiksel yüzeyin içinde kalıyor | 225 | 0 |

Eğimli dallarda parmakların açılıp kapanışını ayrıca 130 noktada örnekledik. Eklem merkezlerinin ve birleşen kenarların konum farkı 10⁻¹² model biriminin altında kaldı. Aynı düzlemdeki temasları ve örnekler arasındaki her anı bu yöntemle değerlendiremiyoruz.

**Yana kayma sorunu hâlâ açık.** [İki bacağın da erişebildiği 239 kaydırılmış duruşun](tests/BarkReachChecks.cs) 214’ünde bir tırnak köşesi hâlâ ahşabın içindeydi. Sayı ancak iki ayağın kopyalarını ayrı ayrı kabuğa oturttuğumuz hesapta sıfıra indi. Bu hesap Jako’nun yerini değiştirmiyor.

[Pasifik papağancıklarının inişleri üzerine çalışma](https://pubmed.ncbi.nlm.nih.gov/31385573/) temas sırasında parmaklarla tırnakları ayrı incelememize dayanak oldu. Tırnağın incelme oranını model için seçtik. Elimizde Afrika grisinden alınmış karşılık gelen ölçüler yok.

## Her iki bacak da dala erişebilir mi?

Aşağıdaki sonuçlar [önceki tırnak biçimine](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/a35d2ffba5e9d299a57eccac906033bd54d55f26/jako-juli/jako) aittir.

Parmaklar dalın iki yanında görünse bile bacak o konuma erişemeyebilir. [Yeni erişim hesabı](src/BarkReach.cs) çizimdeki kalça konumlarını ve ayakların yatay yerlerini koruyor. Parmakların kopyalarını o noktadaki kabuğun yüksekliğine, derinliğine ve yarıçapına göre yeniden hesaplıyor. Bacağın her iki parçası da uzunluğunu koruyabiliyorsa karşılıklı parmaklarda basınç oluşup oluşamayacağına bakıyor. Panel bu tahmini çizilen duruştan ayrı gösteriyor. Ölçüm eksik kaldığında sinir ağına yeni temas kanıtı gitmiyor.

[Önceki 36 yapay düzeltmenin](tests/ShiftedSoleChecks.cs) tamamında bu hesaba göre iki bacağın da erişimi yeterliydi. Önceki 5/36 sonucu ekranda gerçekten çizilen duruşa aitti. Alternatif duruşu kuşa uygulamadık.

*The Alex Studies* ile [Pepperberg ve Brezinsky’nin yeni örneklerle yaptığı çalışmadaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) ayrımdan hareketle [sonraki 250 geometriyi](tests/BarkReachChecks.cs) ayrı değerlendirdik. Beş başlangıç konumu, beş farklı kamera açısı ve iki yönde beş yeni kayma miktarı kullandık. **239 durumda iki bacak, 11 durumda yalnız bir bacak dala erişebildi.** Bu deney geometrik erişimi inceliyor. Kuşun zekâsı hakkında sonuç vermiyor.

İki bacağın eriştiği 239 durumda her parmağın iki sert tırnak parçasındaki köşe noktalarını inceledik. Dal yüzeyine göre yeniden hesaplayınca 238 durumda en derin kesişme azaldı. En büyük değer model biriminde 0,09734’ten 0,00232’ye indi. 239 durumun tamamında küçük bir kesişme kaldı. Beş durumda dal ucunun ötesindeki noktaları hesaptan çıkardık. Bu hesap kabuğun matematiksel yüzeyini örnekliyor. İki duruş arasındaki hareketin çarpışmasız olduğunu göstermiyor.

[*Forpus coelestis* türü papağanlar tutunurken parmak yastıklarını ve tırnaklarını farklı biçimlerde kullanıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). Bu nedenle ikisini ayrı inceliyoruz. Bacak boyları ve basınç tahminleri Jako’nun modeline ait. Elimizde Afrika grisi için eşdeğer ölçümler yok.

## Ayaklar dala nereden değiyor?

Fizik motoru gövdeyi yana kaydırınca kuş ekrandaki dal çizgisini izleyebiliyor. Dal derinlikte de kıvrılıyor. Yapay bir karşılaşmada kamera açısı 21° iken gövde 62 piksel sola kaydı. Aynı parmak duruşunda dal yüzeyine yakın örnek sayısı 24’ten 5’e düştü. Dört örnek de ahşabın derininde kaldı.

[Yeni ölçüm](src/ShiftedSoles.cs) aynı duruşu Jako’nun kendi dalındaki iki konumda karşılaştırıyor. Masaüstünde piksele yuvarlanan kaymayı çizimde kullanılan üç boyutlu dönüşümle doğruluyor. Her ayakta dört parmağın üçer bölgesini örnekliyoruz. Her bölgenin orta noktasının yüzeye radyal uzaklığını o bölgenin yarıçapıyla karşılaştırıyoruz. Bir yarıçaptan fazla içeri giren noktaları derinde sayıyoruz. Dalın iki yanında da yüzeye yakın örneği bulunan ayakları ayrıca sayıyoruz. Panel bu tahmini basınç ölçümünden ayrı gösteriyor. Ölçülemeyen basınç bilinmiyor olarak kalıyor.

[36 WPF örneğinde](tests/ShiftedSoleChecks.cs) iki yönü, iki ekran ölçeğini, 13°, 21° ve 29° kamera açılarını ve üç farklı kanat konumunu birleştirdik. Yapay kanat sınırı art arda iki bildirimde gövdeyle çakıştı. Duruşu ve kıvrımlı dalı çizim motorundan aldık. Ekrandaki koordinatları koruyarak görüş doğrultusunda iki farklı derinlik hesabı da yaptık.

| Konum | Yüzeye yakın örnek / 864 | Ahşabın derininde | İki ayağın da dalın iki yanına denk geldiği durum / 36 |
|---|---:|---:|---:|
| Düzeltmeden sonraki çizim | 236 | 185 | 5 |
| İki ayak için ortak derinlik | 590 | 5 | 34 |
| Her ayak için ayrı derinlik | 621 | 0 | 31 |

Son iki satır yalnızca ayrı deneyde hesaplandı. Ortak derinlikte çift ekran ölçeğinde iki kez karşılıklı temas kayboldu. Ayakların derinliğini ayrı hesaplayınca derinde örnek kalmadı, ancak beş durumda karşılıklı temas eksik kaldı. İki hesap da bacakların erişimini, kuvvetleri veya bütün yüzeyi sınamıyor. Sonuç, dalda dururken görülen kaymanın olası bir nedenini gösteriyor. Belirli bir uçuşun nedenini açıklamıyor.

[*Forpus coelestis* türü papağanlar farklı yüzeylere konarken parmak ve tırnak hareketlerini temasa göre uyarladı](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/). Bu karşılaştırmalı çalışma temasın kendisini incelememize dayanak sağlıyor. 24 örnek noktası ve geometrik ölçütler simülasyon tercihleri. Elimizde Afrika grisi için karşılık gelen ölçümler yok.

## Başlangıç düzeyi neyi açıklıyordu?

**İlk deneye düzeltme.** Susuzluk yüksek başladığında hep azaldı, düşük başladığında hep arttı. Bir koşulda ipucu 14.080 değişimin yönünü doğru öngördü. Başlangıç düzeyi de tek başına aynı sonucu veriyordu. Bu deney ipucunun ne kadar ek bilgi sağladığını gösteremiyordu.

[Beden belleği](src/BodyOutcomes.cs) artık yedi ihtiyacın her biri için bütün ipuçlarından gelen ölçümleri birleştiriyor. Başlangıç düzeyinin karesinden son düzeyin karesini doğrusal bir modelle tahmin ediyor. Başlangıç sabitse son değerlerin ortalamasını kullanıyor. Katsayılar ve duyusal tahmin, duyum başladığında sabitleniyor. Karşılaştırma için ilk ölçüm seçim anında alınıyor. İki tahmini de aynı sonuçla karşılaştırdıktan sonra belleği güncelliyoruz. Panelde bir yönün görünebilmesi için duyusal tahminin bu ek karşılaştırmada da karesel hatayı tutarlı biçimde azaltması gerekiyor. Eski kayıtların duyusal izleri korunuyor, yeni karşılaştırma puanları sıfırdan başlıyor.

[Yapay dizilerde](tests/BodyOutcomeChecks.cs) ipuçlarının sırası ve yüklerin karelerindeki değişimler aynı kaldı. Her hücre 64 diziyi kapsıyor. Her dizide 100 başlangıç gözleminden sonraki 220 olayı değerlendirdik. Tabloda gösterim ölçütünü geçen susuzluk tahminleri, parantez içinde ise yönü doğru olanlar var.

| Başlangıç düzeyi | Kesin bağ | %80 olasılıklı bağ | Rastgele sonuç | Ortak eğilim |
|---|---:|---:|---:|---:|
| Yönü ele veriyor | 0 | 0 | 0 | 0 |
| Sabit | 14.080 (14.080) | 1.970 (1.588) | 4 (2) | 9 (8) |
| Yönden bağımsız değişiyor | 14.080 (14.080) | 1.945 (1.565) | 4 (2) | 9 (8) |

Sağdaki iki kontrolde hâlâ ara sıra yanıltıcı tahminler çıkıyor. Doğrusal karşılaştırma her karıştırıcı etkeni ayıramıyor.

*The Alex Studies* ve [Pepperberg ile Brezinsky’nin göreli büyüklük çalışmasındaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) ayrımdan hareketle ilk karşılaşmaları sonraki öğrenmeden ayrı değerlendirdik. İki yeni başlangıç düzeyinde eski duyusal tahmin dört birleşimin ikisinde susuzluğun yönünü yanlış bildi. İhtiyaçları ayrı ayrı değerlendiren karşılaştırma susuzluk tahminlerinin dördünü de göstermedi, stres tahminini korudu. [Ortak karşılaştırma](#susuzluk-stresi-de-öngörüyorsa) stres tahminini de göstermiyor. Bu yapay deney bir tahminin hangi veriye dayandığını inceliyor. Eşleştirilen 128 seçimde hem eylem hem de rastgele sayı üretecinin durumu aynı kaldı.

## Aynı anda iki farklı ihtiyaç

Susuzluk azalırken yorgunluk artabilir. Bu iki değişim tek bir puanda birbirini götürebilir. [Yeni bellek](src/BodyOutcomes.cs) açlık, susuzluk, yorgunluk, uyku ihtiyacı, sosyal ihtiyaç, stres ve tüy duyusu için artışları ve azalışları ayrı tutuyor. Önceki duygu kaydı korunuyor. Eski toplamdan yeni ölçüm türetilmiyor.

Öngörü, duyum başladığında sabitleniyor. Model yalnızca kendi seçiminin iki yanında geçerli beden ölçümleri varsa öğreniyor. Aynı görüntünün tekrarı ikinci deneyim sayılmıyor. Panelde bir yönün görünmesi için aynı sonraki örneklerde hem değişim olmayacağı tahminini hem de diğer duyumların ortak tahminini geçmesi gerekiyor. Ölçümler çok dağınıksa panel sessiz kalıyor. Bu yolu motor seçimine bağlamadık.

[İlk deney](tests/BodyOutcomeChecks.cs) karşıt değişimleri yeniden üretti. Başlangıç düzeyleri de yönü ele veriyordu. Yukarıdaki karşılaştırma bu iki etkiyi ayırıyor.

[Costa ve arkadaşları (2016)](https://pubmed.ncbi.nlm.nih.gov/27672512/) Afrika grilerinde tüye zarar verme davranışı ile kortikosteron metabolitleri arasında bir ilişki bildirdi. Simülasyondaki tüy duyusu bu davranışı, stres değeri de bir hormon ölçümünü temsil etmiyor. Yedi kanal ve güven ölçütleri model tasarımına ait.

## Adım atmadan yer değiştirmek

[Taban belleği](src/GripContinuity.cs), aynı dalda iki ayak da yük taşırken 24 temas noktasındaki basıncın dağılımını izliyor. İki ayağın da ön ve arka parmaklarından ölçüm gerekiyor. Model, önceki basınç dağılımından yola çıkarak bir sonraki örneği tahmin ediyor. Bir örnekle kaç kere karşılaştığını değil, geçen süreyi kullanıyor. Belleğin 250 ms’lik zaman sabiti bir mühendislik tercihi.

Fizik motoru konumu düzelttiğinde panel, kesintiden önceki son geçerli ölçümle sonraki ilk geçerli ölçümü karşılaştırıyor. [Önceki tahminlerin hatası ayrıca hesaplanıyor](biology.tr.md#ayaklardan-gelen-sinyal-bellekten-farklıysa). Her iki tarafta en fazla 125 ms aralık kabul ediliyor. Arada ne olduğuna ilişkin bir çıkarım yapılmıyor. Çıktı oturumla sınırlı. Hedef, adım ve uçuş seçimine bağlanmıyor.

[Basınç kontrolleri](tests/GripContinuityChecks.cs) · [Kap ve kanat sınırları](tests/NamedContactChecks.cs)

## İki ölçüm, tek iniş

Bir ayağın hızla kapanması ve diğer ayağın az yük alması farklı süreleri işaret edebilir. [GripCoordination](src/GripCoordination.cs) aynı doğrulanmış temaslardan üç tahmin çıkarıyor. İlk ikisi hız ve basıncı ayrı ayrı, üçüncüsü birlikte kullanıyor. Karşılaştırma ancak tutuş kararlı hale geldiğinde yapılıyor. İki sinyal hep birlikte değişirse ayrı etkileri anlaşılamadığı için birleşik tahmin kullanılmıyor.

[Kontrollü denemede](tests/GripCoordinationChecks.cs) süreyi bilerek iki sinyale birden bağladık. 64 örnekten sonra daha önce karşılaşılmayan dört birleşimde ortalama mutlak hata **0,453 ms** oldu. Önceki kestirimde hata **14,300 ms** idi. Sürenin iki ölçümden bağımsız seçildiği 32 ayrı dizide, her biri 384 iniş boyunca, birleşik tahmin güven kazanmadı. Bu sonuçlar yalnızca tahmin yöntemini sınıyor. Canlı inişlerin iyileşip iyileşmediği henüz bilinmiyor. Panel kullanılan ipuçlarını gösteriyor. Tahmin hareketi veya hedef seçimini değiştiremiyor.

## Basınç ikinci ayağın kavrama anını haber verir mi?

Önde giden ayağın parmakları %65 kapandığında diğer ayak yükün ne kadarını taşıyor? [GripLoadTiming](src/GripLoadTiming.cs) her iki ayağın dalı kavramasına kalan süreyi iki yolla kestiriyor. İlki yalnızca zamanlamayı, ikincisi gerideki ayağın basınç payını kullanıyor. İki tahmin de sonuçtan önce oluşuyor. Karşılaştırma için tutuşun kararlı hale gelmesi gerekiyor. İlişkinin yönü tersine döndüğünde önceki başarı yeni tahmine güven kazandırmıyor.

[Kontrollü denemede](tests/GripLoadTimingChecks.cs) ilk hareketi aynı tuttuk ve süreyi bilerek basınca bağladık. 48 örneğin ardından aynı bellek kaydından başlatılan **iki yeni basınç düzeyinde** ortalama mutlak hata 18,857 ms’den 0,600 ms’ye indi. Bu sonuç yalnızca kurduğumuz örnekte iki ara değerin kestirimini ölçüyor. Günlük inişlerde basıncın işe yarayıp yaramadığını henüz bilmiyoruz. Paneldeki tahmin ayakları oynatamaz veya hedef seçemez.

## İki ayak ne zaman yük alıyor?

[Ayak duyusu](src/PerchContact.cs) her ayakta 12 noktadan basınç okuyor. İki ayak daldan ayrıldıktan sonra [yeni süre belleği](src/GripInterval.cs) ilk basan ayağın parmaklarının %25’ten %65’e ne kadar sürede kapandığını ölçüyor. Ardından **iki ayakta da** parmakların en az %90 kapanmasına ve dalın iki yanına basmasına kalan süreyi tahmin ediyor. Ölçümün kabulü için basıncın 50 ms daha kesintisiz sürmesi gerekiyor. Bu eşikler simülasyona ait. Canlı bir kuş üzerinde doğrulanmadı.

İlk dört tam örnekten sonra geçmiş sürelerin ortalaması kullanılabiliyor. İkinci tahmin, bu ortalamayı ilk ayağın o anki kapanma süresine göre değiştiriyor. İki tahmin de sonuç görülmeden sabitleniyor. İkinci tahmin ancak sonraki inişlerde mutlak hatayı tutarlı biçimde azaltırsa kullanılıyor. [Duyu denemelerinde](tests/GripIntervalChecks.cs) ilişki tersine dönünce bu avantaj kayboldu. Aynı kareyi sekiz kez okumak kaydı değiştirmedi. Sonuç ayak panelinde görülebilir. Hedef seçimi, uçuş ve kavrama komutlarına aktarılmıyor.

[Çizim motorunda](tests/ChangingClearanceChecks.cs) iki yönde ve üç kare hızında tamamlanan altı inişte bu aralık 112–119 ms sürdü. Engellenen altı uçuş belleğe örnek eklemedi. Canlı konum verisi tek başına basıncı veya iki bildirim arasında ne olduğunu göstermez.

## Kalkıştan sonra açıklık

Jako kendi dalı üzerinde uçarken veya geri dönerken başka bir gövde yoluna girse bile motor kalkış anında ölçtüğü boşluğu kullanıyordu. [WPF karşılaştırmasında](tests/ChangingClearanceChecks.cs) hedef, engel ve zamanlama iki uçuşta da aynı. Engelin üst kenarı 0,60 saniyede 88 piksel yükseliyor. **A** ilk rotayı koruyor ve 1,16 saniyede engele takılıyor. **B** geçişi yeniden ölçüyor ve ayaklar 2,60 saniyede hedefle hizalanıyor. Grafik, ayakların izdüşümüyle seçilmiş tutuş noktası arasındaki ekran mesafesini gösteriyor. Parmak basıncı ayrı ölçülüyor.

![A hedefe 420 piksel kala takılıyor. B aynı noktaya 2,60 saniyede ulaşıyor.](crossing-clearance.svg)

İki yönde, saniyede 17, 25 ve 60 kareyle altı karşılaştırma yaptık. Eski hesapla altı uçuş da takıldı. [Yeni hesap](src/CrossingClearance.cs) eksik yüksekliği kalan yatay mesafeye yaydı ve altı uçuşta da hedefe ulaşıldı. Yatay ilerleme, tutuş hedefi ve kanat evresi korundu. Ek yükselişin tavana ve kalan sürede aşılabilecek mesafeye sığması gerekiyor. Gövde ve eklemlerin temas denetimi sürüyor.

Ayrı bir taramada yönü, uçuş türünü, yüksekliği, yatay konumu ve bilginin geliş zamanını değiştirdik. Her satırda 120 yapay durum var. Son sütunda yer alan geçişlerde mevcut temas hesabı devrede kalıyor. Bu durumlarda takılma hâlâ mümkün.

| Uçuşun geçen kısmı | Zaten açık | Düzeltmeyle açık | Temas hesabına kaldı |
|---:|---:|---:|---:|
| %12 | 28 | 68 | 24 |
| %20 | 28 | 52 | 40 |
| %26 | 28 | 44 | 48 |
| %30 | 28 | 40 | 52 |
| %34 | 36 | 28 | 56 |

Kabul edilen her eğriyi 2.000 aralıkta yeniden kontrol ettik. [Süre belleği](src/TravelLearning.cs) takılmadan tamamlanan geçişte ilk düzeltmeden sonra kalan yolu bir kez öğreniyor. Aynı ölçümün tekrarı yeni uçuş sayılmıyor. Bu tahmin olağan uçuş sürelerinden ayrı tutuluyor ve hedef seçemiyor. [Modelleri kurduktan sonra](README.tr.md) Windows’ta `./build.ps1 -Test` ile tekrarlanabilir.

Süreyi ayrıca sınamak için sağa dönüşte ölçülen konumları iki farklı zaman aralığıyla 64 kez oynattık. Ardından öğrenmeyi durdurup aynı yolun iki yeni hızını denedik. İlk düzeltme öncesindeki son kareden ayakların hizalanmasına kadar tahminler 1,913 ve 2,147 saniyeydi. İlk hizalı kareler 1,918 ve 2,152 saniyede geldi. Her kareyi bir kez veya sekiz kez okumak aynı kayıtlı belleği ve aynı tahminleri verdi. Yeni bir geometriye aktarım bu deneyde ölçülmedi.

## Aynı basınç geri geldiğinde

Tahmin süresi artış kanalının ilk röle atımından 32 ms sonra bitiyor. Veri ulaştığında ayağın durumunu kopyalıyoruz. Kopyada kalan süre boyunca basınç sıfır. Doku gevşemesi, hücrelerin sıfırlanması ve yoldaki sinyaller hesaba katılıyor. Her ayak bu tahminin payını tamamlanan örneklerin hatalarından öğreniyor. Nokta ölçümleri ve aralık ortalamaları ile veri ulaştığında basınç olup olmaması ayrı değerlendiriliyor. Kesintide açık tahmin atılıyor. Kopya ayağı hareket ettiremiyor.

Ayrı doğrulama derlemesinde [dal](tests/Measure-SupportEdge.ps1) veya [nokta ölçümü](tests/Measure-PressurePoints.ps1) betiğini `-ChecksFolder <derleme> -ReleaseEstimate` ile çalıştırın. Ek aralıklar için `-AdditionalRates` ekleyin. [Giriş karşılaştırması](#hız-değiştikten-sonraki-ilk-temas) için dal betiğine derleme yoluyla birlikte yalnızca `-ReleaseTransfer` verin. Tablo `CostExamples > 0` olan satırlarda ortalama kare hatayı gösteriyor.

| Girdi | Tahmin | Önceki | Sonraki yük sıfır | Eşit pay | Öğrenilen pay |
|---|---:|---:|---:|---:|---:|
| Hareketli dal | 14634 | 3,897 | 1,380 | 1,498 | 0,982 |
| Altı örnekleme düzeni | 2700 | 95,914 | 97,063 | 83,381 | 81,072 |
| Üç ek ölçüm aralığı | 917 | 100,820 | 91,664 | 80,662 | 78,401 |
| Zaman ve hız değişti, anında teslim | 196 | 5,775 | 0,000 | 1,444 | 0,421 |

Hareketli dalda öğrenilen pay önceki tahmine göre 9.127 örnekte hatayı azalttı, 199 örnekte artırdı. Ölçüm geldiğinde basıncın bitmiş olduğu 11.382 örneğin hiçbirinde yük geri gelmedi. Bu grupta sıfır yük varsayımının hatasız çıkması, basınç geri geldiğinde ne olacağını göstermiyor.

*The Alex Studies* ve [Pepperberg'in Alex'e yeni örnekler sunduğu çalışmayı](https://pubmed.ncbi.nlm.nih.gov/1935007/) izleyerek ilk tahmini sonraki uyumdan ayrı inceledik. [Geri dönüş betiğini](tests/Measure-PressureReturn.ps1) `-ChecksFolder <derleme>` ile çalıştırın. Her dizi aynı 24 temasla başlıyor. Ardından dört dizide de ilk tahmin 0,053. İlk 16 denemede ikinci yük ya hiç gelmiyor ya da tahminden 4,375 ms sonra 0,18, 0,27 veya 0,36 m/s hızla geliyor. Gözlenen maliyetler sırasıyla 0, 9,5, 19 ve 28,5.

[17. denemeden 24. denemeye kadar](biology.tr.md#basınç-kalktıktan-sonra) kalan maliyet her seferinde sıfır. En hızlı dizide tahmin 20,77'den 15,76'ya iniyor. Bu sekiz denemede sıfır yük tahmininin payı sıfırda kalıyor. Bu yavaş uyum modelin bir eksikliği. Aynı basınç eğrileriyle yapılan bu karşılaştırma zamanlama ve yük değişimine uyumu sınar. Bir kuşun kavram öğrenme yeteneğini ölçmez.

## Hız değiştikten sonraki ilk temas

[Maliyet tahmini](src/HeatWaterBalance.cs) artık [aşağıdaki](#alt-sınır-tahmini-ne-zaman-iyileştiriyor) iki düzeltmeyi birleştiriyor. Her ayak, nokta ölçümü ve aralık ortalaması için ayrı ağırlıklar öğreniyor. Hesap ayrıca ilk atımda basınç olup olmadığına ve yeni bir olayın kesinleşip kesinleşmediğine göre ayrılıyor. Pay yarıdan başlıyor. İki tahmin farklıysa ve süre tamamlandıysa hata hesaplandıktan sonra güncelleniyor. Kesinti olursa açık tahmin atılıyor.

Ayrı bir doğrulama derlemesinde [dal](tests/Measure-SupportEdge.ps1) veya [nokta ölçümü](tests/Measure-PressurePoints.ps1) betiğini `-ChecksFolder <derleme> -LearnedCost` ile çalıştırın. Modele eklenen tahminler 18.251 örneğin tümünde [önceki karşılaştırmayla](tests/Compare-SignalBounds.ps1) 10⁻⁹ içinde uyuştu. Hareketli dalda 14.634 tahminin ortalama kare hatası yalnız alt sınırla 4,198 iken öğrenilen payla 3,897 oldu. Gruplamayı seçerken bu dizileri görmüştük.

*The Alex Studies* ve [Pepperberg'in Alex'e yeni örnekler sunduğu çalışmadaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) ayrımı izleyerek değişen girdiyi ilk karşılaşmada değerlendirdik. Dal betiğinde `-EntryTransfer` her örneği aynı 24 temasın ardından sunuyor. Bunların 23'ünde tahmin açılıyor. Gözlemden sonra eklenen ±400 piksel/s² ivme 3 ms sonra yön değiştiriyor. Tahminciye işaret veya sonuç verilmiyor. Bu sayısal sınamadan bir kuşun kavram öğrendiği sonucunu çıkaramayız.

| İlk karşılaşma | Tahmin | Yalnız alt sınır | Ayrı bileşenler | Öğrenilen pay |
|---|---:|---:|---:|---:|
| Değişiklik yok | 98 | 7,287 | 7,657 | 7,304 |
| Yalnız zaman | 196 | 5,883 | 6,660 | 5,925 |
| Yalnız hız | 196 | 7,141 | 7,478 | 7,154 |
| İkisi birlikte | 196 | 5,735 | 6,480 | 5,775 |

Tabloda anında teslimdeki ortalama kare hatalar var. 714 örneğin 28'inde artış kanalından röle atımı gelmedi. Aynı girdileri ilk kez 21. milisaniyede, ardından 32 ms arayla paketler halinde verdiğimizde puanlanan 686 örneğin tamamında kalan maliyet sıfırdı. Sonuçları birleştirmek hatayı yarıya indirirdi. Tablonun her satırında yalnızca alt sınırı kullanmak en düşük hatayı verdi.

[89. örnek](biology.tr.md#bir-milisaniye-sonra) için [ölçüm zamanı betiğini](tests/Measure-EntryPhase.ps1) `-ChecksFolder <derleme> -Steps 256` ile çalıştırın. İki teması birlikte 1 ms'lik aralık içinde kaydırdık. Başlangıca göre 96 ms'lik maliyet yalnız zaman değişince 9, yalnız hız değişince 22, ikisi değişince 19 konumda farklı çıktı. Bunlar aynı geometrinin tekrarlı ölçümleri.

## Alt sınır tahmini ne zaman iyileştiriyor?

Ayrı bir doğrulama derlemesinde [dal](tests/Measure-SupportEdge.ps1) veya [basınç örnekleri](tests/Measure-PressurePoints.ps1) betiğini `-ChecksFolder <derleme> -BoundedCost` ile çalıştırın. Süre, artış kanalının ilk röle atımından 32 ms sonra biter. Sonraki adımda çıkan her sinyal bir birim tutar. Dördüncü adım süreye sığıyorsa varış için iki, o adımdaki her röle atımı için yarım birim eklenir. Yoldaki sinyallerin varışı ve önceki röle atımları birer kez sayılır.

Tablo `CostExamples > 0` olan satırlarda ortalama kare hatayı sinyal biriminin karesiyle gösteriyor. İlk düzeltme `WithRelays` tahminini en az `MinimumCost` olacak kadar yükseltiyor. `WithBounds` ise beklenen çıkış sayısı ile dördüncü adımdaki röle atımı sayısını ayrı ayrı sınırlıyor. Geçmiş örneklerin ağırlıkları ve sonraki adımların tahmini korunuyor. [801. temasta](biology.tr.md#üç-sinyal-ve-ardından-iki-atım) ilerisi için yüksek kalan beklentinin toplamı nasıl bozduğu görülebilir.

| Girdi | Tahmin | Önceki | Yalnız alt sınır | Ayrı bileşenler | Denemede öğrenilen |
|---|---:|---:|---:|---:|---:|
| Dal · 0,375 ms | 7308 | 8,051 | 6,808 | 6,350 | 6,358 |
| Dal · 0,875 ms | 7326 | 2,256 | 1,594 | 2,100 | 1,443 |
| 1 ms | 318 | 97,993 | 97,437 | 103,502 | 95,709 |
| 4 ms | 315 | 108,938 | 108,594 | 111,556 | 107,945 |
| 8 ms | 311 | 102,560 | 100,704 | 100,032 | 100,519 |
| 16 ms | 271 | 93,348 | 91,881 | 86,982 | 87,797 |
| Temaslar arasında | 1221 | 98,338 | 97,340 | 98,503 | 95,955 |
| Temas sırasında | 264 | 96,859 | 91,640 | 84,088 | 84,525 |
| Ek · 2 ms | 317 | 101,783 | 101,512 | 108,568 | 102,233 |
| Ek · 6 ms | 311 | 116,326 | 114,664 | 106,496 | 107,627 |
| Ek · 12 ms | 289 | 104,189 | 97,097 | 90,508 | 91,943 |

Hareketli dalda önceki tahminlerin 583'ü alt sınırın altında kaldı. İki düzeltme de hesap gereği bunu önlüyor. Tüm dal örneklerinde ortalama kare hata 5,150'den yalnızca alt sınırla 4,198'e, ayrı bileşenlerle 4,222'ye indi. Bileşenleri düzeltmek 18 dizinin 14'ünde işe yaradı. 0,875 ms kaymayla artan sırada sunulan üç dizinin tamamında hata büyüdü.

[Ayrı karşılaştırmayı](tests/Compare-SignalBounds.ps1) dal için `-ChecksFolder <derleme>` ile çalıştırın. Altı örnekleme düzeni için `-Points`, son üç satır için `-AdditionalRates` ekleyin. Betik iki düzeltmeyi başlangıçta eşit ağırlıkla birleştiriyor. Ardından üç birimlik bir ölçek kullanarak ağırlıkları [önceki hatalardan](src/ForecastCalibration.cs) öğreniyor. Her dizide baştan başlayan hesap, ilk atımda basınç bulunmasına ve yeni iki alt sınırdan en az birinin pozitif olmasına göre ayrılıyor. Her örneğin hatası öğrenmeden önce hesaplanıyor.

İlk sekiz satırda dört seçeneği karşılaştırdıktan sonra bu gruplamayı seçtik. Sonradan eklenen aralıklarda birleşik tahmin 6 ve 12 ms'de önceki tahminden daha iyi, 2 ms'de daha kötü çıktı. *The Alex Studies* ve [Pepperberg'in Alex ile yaptığı göreli büyüklük çalışmasındaki](https://pubmed.ncbi.nlm.nih.gov/1935007/) ayrımı izleyerek değişen koşulları ayrı gösterdik. Aynı basınç eğrilerini yeniden kullanan bu karşılaştırma zamanlamaya duyarlılığı ölçüyor. Bir kuşun kavram öğrenmesi hakkında sonuç vermiyor.

## Veri geldiğinde maliyetin ne kadarı kesindi?

[Hesap](src/HeatWaterBalance.cs) ilk artış atımından 32 ms sonra sona eriyor. Yoldaki sinyaller ve röle hücrelerinin durumu, sonraki üç adımda hangi sinyallerin ulaşacağını ve rölelerin kaç kez ateşleyeceğini belirliyor. Daha az süre kaldıysa yalnızca o kadarını hesaplıyoruz. Bu sırada yeni sinyallerin üretilmesi de enerji gerektirebilir. Eski tahmindeki ağırlıkları koruyarak yalnızca bu kısa aralıkta beklenen röle atımlarının payını değiştiriyoruz.

[Anlık ölçüm](tests/Measure-PressurePoints.ps1) ve [hareketli dal](tests/Measure-SupportEdge.ps1) karşılaştırmaları `-RelayCost` seçeneğiyle çalışıyor. Tabloda `CostExamples > 0` olan örneklerdeki ortalama kare hata, sinyal maliyeti biriminin karesiyle veriliyor. Ortadaki hata sütununda eski tahmin ile `FixedCost` değerinden büyük olanı kullanılıyor. Son sütunda beklenen röle katkısının yerini hesaplanan değer alıyor. Veri geldiğinde artık yük taşımayan parmakların sinyalleri de karşılaştırmaya giriyor.

| Girdi | Tahmin sayısı | Önceki | Alt sınır uygulanınca | Röle payı değiştirilince |
|---|---:|---:|---:|---:|
| 1 ms | 318 | 97,900 | 97,900 | 97,993 |
| 4 ms | 315 | 110,167 | 110,139 | 108,938 |
| 8 ms | 311 | 103,787 | 103,787 | 102,560 |
| 16 ms | 271 | 95,005 | 95,000 | 93,348 |
| Temaslar arasında değişen aralık | 1221 | 99,282 | 99,277 | 98,338 |
| Temas içinde değişen aralık | 264 | 98,726 | 98,723 | 96,859 |
| Dal, 0,375 ms kayma | 7308 | 8,246 | 8,244 | 8,051 |
| Dal, 0,875 ms kayma | 7326 | 2,301 | 2,299 | 2,256 |

Kesinleşmiş bir röle atımı bulunan 2127 dal tahmininden 940'ında o adımlarda ulaşacak sinyal yoktu. [827. temasta](biology.tr.md#temas-bittikten-sonra-gelen-atım) eski tahmin 0,298, alt sınır 0,500, yeni tahmin 0,721 idi. Ölçülen maliyet 0,500 oldu. Ortalama iyileşse de tek tek örneklerde hata artabiliyor.

Bağımsız bir hesap 3456 yapay teması ve 15.066 dal örneğini doğruladı. [Pepperberg, Alex'in göreli boyut karşılaştırmalarında örnekleri değiştirdi](https://pubmed.ncbi.nlm.nih.gov/1935007/). *The Alex Studies* kitabındaki ayrımdan yola çıkarak farklı ölçüm koşullarındaki sonuçları ayrı gösteriyoruz. Aynı hareketler tekrar kullanıldığı için bu sayılar bağımsız hayvan gözlemleri olarak yorumlanamaz.

## Beklenen basınç maliyet tahminine yardım ediyor mu?

[Anlık ölçüm](tests/Measure-PressurePoints.ps1) ve [hareketli dal](tests/Measure-SupportEdge.ps1) karşılaştırmaları `-PressureCost` seçeneğiyle çalışıyor. Her satır **aynı tahminlerdeki** ortalama kare hataları sinyal maliyeti biriminin karesiyle gösteriyor. Zamanlama hesabı basıncın başlangıcını da içeriyor. İkinci hesap ortalama sapmayı düzeltiyor. Üçüncü hesap basıncın süreceği öngörülen parmakların payını da kullanıyor.

| Girdi | Tahmin sayısı | Zamanlama | Sapma düzeltmesi | Basınçla birlikte |
|---|---:|---:|---:|---:|
| 1 ms | 217 | 139,302 | 142,804 | 118,185 |
| 4 ms | 193 | 159,098 | 157,558 | 91,393 |
| 8 ms | 158 | 168,167 | 151,779 | 103,802 |
| 16 ms | 120 | 168,936 | 152,498 | 153,789 |
| Temaslar arasında değişen aralık | 694 | 152,125 | 147,769 | 143,636 |
| Temas içinde 1 ve 16 ms | 118 | 170,083 | 169,281 | 147,675 |
| Dal, 0,375 ms kayma | 1731 | 9,900 | 9,302 | 9,154 |
| Dal, 0,875 ms kayma | 1500 | 6,134 | 5,841 | 5,828 |

![Sapma düzeltmesine basınç eklenince ortalama kare hatadaki değişim her iki zaman kaymasında da temas sırasına bağlı.](pressure-cost.svg)

Grafiğin iki tarafında farklı ölçekler var. Eksi değerler hata azalmasını gösteriyor. Soldaki ilk rakam sıralamayı belirtiyor. 0 artan, 1 azalan, 2 karışık sıraya karşılık geliyor. İkinci rakam veri teslim döngüsünün üç başlangıcından birini gösteriyor. 0,375 ms kaymada toplam ortalama hata düştü, ancak dokuz diziden yalnızca üçünde iyileşme vardı. 0,875 ms kaymada altı dizi iyileşti. Üçünde düşüş %0,01'in altındaydı.

Sürenin kalan payı h ve basınç tahmini x için düzeltme `h × (a + b × x)`. Önceki maliyet hatalarına en küçük kareler yöntemiyle uyum sağlarken `0,25 × b²` cezası ekleniyor. Yalnız sapma düzeltilirken b sıfır. İki hesapta da yoldaki sinyallerin kaçınılmaz maliyeti korunuyor. Her ayak, nokta ölçümlerini, farklı süreli ortalamaları ve ilk atımdaki basınç durumlarını ayrı öğreniyor. Puanlama için iki tahminin geçmişi ve düzeltme için tamamlanmış bir örnek gerekiyor. Bağımsız bir hesap 3456 yapay temas ve 15.066 dal örneğini doğruladı.

[Pepperberg, Alex'in boyut karşılaştırmalarında örnekleri değiştirdi](https://pubmed.ncbi.nlm.nih.gov/1935007/). *The Alex Studies* kitabında tanıdık ve değişen örneklerdeki başarının ayrı değerlendirilmesinden yola çıkarak her sıralamayı ayrıca gösteriyoruz. Aynı temasların sırasını değiştirmek yeni yüzeylere aktarımı kanıtlamıyor.

## Ölçüm aralıkları değişince

Yeni tahmin basınç düşüşünü ve `log2(1 + SpanMs)` değerini birlikte kullanıyor. İki eğim katsayısına da 0,25 büyüklüğünde karesel ceza uygulanıyor. Sabit terim serbest. Tahmini [0, 1] aralığına sınırlayıp öğrenmeden önce değerlendiriyoruz. Her dizinin ilk örneğiyle öğrenme başlıyor. Tabloda tek tek tahminlerin kare hatalarının ortalaması var.

| Ölçüm düzeni | Tahmin sayısı | Yalnız düşüş | Zamanla birlikte |
|---|---:|---:|---:|
| 1 ms | 218 | 0,022040 | 0,022040 |
| 4 ms | 194 | 0,060884 | 0,061982 |
| 8 ms | 159 | 0,162344 | 0,160742 |
| 16 ms | 121 | 0,027533 | 0,027810 |
| Temaslar arasında değişen aralık | 695 | 0,133208 | 0,102856 |
| Temas içinde 1 ve 16 ms | 119 | 0,116262 | 0,077643 |
| Dal, başlangıç kayması 0,375 ms | 1740 | 0,018209 | 0,018608 |
| Dal, başlangıç kayması 0,875 ms | 1509 | 0,016534 | 0,015459 |

Aynı satırdaki iki hatayı karşılaştırmak gerekiyor. Ölçüm zamanı hangi temasların hesaba girebildiğini değiştiriyor. [Hareketli dal hesabında](tests/Measure-SupportEdge.ps1) `-PressureClock` seçeneği anında teslimi, 19 ve 21 ms paket sınırlarıyla aynı dizide birleştiriyor. Üç sıralama ve üç döngü başlangıcı her kayma için dokuz dizi veriyor. 0,375 ms kaymada hata 859 kez azaldı, 492 kez arttı, 389 kez eşit kaldı. Büyük hatalar kazanımları gölgede bıraktı. 0,875 ms kaymada dokuz dizinin tamamında ortalama hata azaldı.

Bağımsız bir hesap 3456 yapay temas ve 15.066 dal örneğindeki tahminleri doğruladı. Dal örneklerini yeniden gruplamak her örneğin sinyallerini, yenileme enerjisini, ısı ve su değişimlerini korudu. [Pepperberg, Alex'in boyut karşılaştırmalarında örnekleri değiştirdi](https://pubmed.ncbi.nlm.nih.gov/1935007/). *The Alex Studies* kitabındaki bu ayrımdan yola çıkarak koşullar değiştiğinde alınan sonuçları ayrı gösteriyoruz. Buradaki görev basınç tahminiyle sınırlı.

## Sıfır hata neyi gizleyebilir?

[Hareketli dal karşılaştırmasında](tests/Measure-SupportEdge.ps1) `-NextPressure` ile 279 hız sınırı, üç geri sekme katsayısı ve üç sıralama kullanılıyor. Her dizi boş bellekle başlıyor. Veri hemen ulaştığında (`ShiftMs = -4`) hedef sonraki 1 ms’lik aralığın ortalamasının pozitif olması. İlk sonuç modeli eğitiyor. Tabloda her sıralamadaki örnek sayıları ve üç sıralamanın ortalama kare hataları var.

| Temas başlangıcı | Uygun örnek | Basınç sürüyor | Geçmiş ortalama | Basınç düşüşüyle |
|---|---:|---:|---:|---:|
| 0,375 ms | 233 | 169 | 0,2033 | 0,0235 |
| 0,875 ms | 237 | 225 | 0,0494 | 0,0200 |

32 ms’lik paketlerin sınırı 21. milisaniyedeyken ilk gruptaki **233** örneğin hepsinde sonraki aralıkta basınç sıfırdı. İkinci gruptaki **225** örneğin tamamında basınç sürdü. İlk örnekten sonra iki yöntem de sıfır hata verdi. Paket sınırını 19. milisaniyeye alınca yalnız 117 ve 44 örnek kaldı. Hepsinde basınç sürdü. Zamanlama hangi örneklerin hesaba girdiğini belirledi.

Son iki ölçüm arasındaki oransal basınç düşüşünün ilgili parmaklardaki ortalamasını alıyoruz. Artış varsa düşüşü sıfır sayıyoruz. Doğrusal model önceki örneklerden sonraki ölçümde yük taşıyacak parmak oranını tahmin ediyor. Basınç düşüşü ve sonuç için ortalamadan sapmaları x ve y ile gösterirsek eğim Σxy / (Σx² + 0,25) oluyor. Tahmin [0, 1] aralığında kalıyor. İki tahmin de bedene maliyet yüklemiyor. Bağımsız hesap 15.066 satırdaki sinyalleri, enerji yenilemesini, ısı ve su değişimlerini doğruladı.

[Pepperberg, Alex’ten karşılaştırmada ortak özellik bulunmadığını bildirmesini istedi](https://pubmed.ncbi.nlm.nih.gov/16812572/). *The Alex Studies* kitabındaki ayrımdan yararlandık. Yokluğun ölçülmesi ile kanıt eksikliğini ayrı tutuyoruz. Bu puanlar yalnızca duyusal tahmini ölçüyor.

## Bir atım ayağın destek aldığını gösterir mi?

Mekanik koşulları sabit tutup ilk temasın zamanını değiştirdik. [Ayrı karşılaştırmada](tests/Measure-SupportEdge.ps1) `-ContactEnergy` ile yaklaşma hızı değiştikten sonra hareketli dal hesabından elde edilen 279 farklı hız sınırını kullandık. Her sınırı 0,25, 0,5 ve 1 geri sekme katsayılarıyla eşleştirdik. Bazı sınırlara gerçekte ulaşılamayabilir. Sayılar modeldeki örneklere ait.

| Temas başlangıcı | Yük azalırken gelen ilk artış atımı | Ayrıldıktan sonra | Artış atımı yok |
|---|---:|---:|---:|
| 0,375 ms | 169 | 645 | 23 |
| 0,875 ms | 225 | 591 | 21 |

56 çiftte ilk durumda ayak ayrılmışken ikinci durumda hâlâ yük taşıyordu. Bunların hepsi tam esnek örneklerdi. Her çiftin iki üyesinde de son milisaniyenin ortalama yükü pozitifti. Basınç artışı kanalında 21. milisaniye dahil her adımda çıkan, varan ve bir sonraki hücreye iletilen atım sayıları aynıydı. Anlık kuvvet farklıydı. Başka iki çiftte ilk durumda görülmeyen atım ikinci durumda ayrılmadan sonra geldi.

[Pepperberg, Alex’in yokluğu nasıl bildirdiğini inceledi](https://pubmed.ncbi.nlm.nih.gov/16812572/). *The Alex Studies* kitabındaki bu ayrımdan yararlanarak duyusal kanıt eksikliğini ölçülmüş sıfır kuvvetten ayrı tutuyoruz. Bu hesapta yük varken kanal sessiz kalabiliyor. Kavram öğrenimini veya davranışı sınamadık.

Her temas için 1–32. milisaniyeler ve 96. milisaniye raporlanıyor. Geri sekme katsayısı e ise sıkışmadaki her artışın 1 − e² kadarının kalıcı olduğunu varsayıyoruz. En yüksek yükte başlangıçtaki bağıl enerjinin e² kadarı geri verilebilir. Mekanik kaybın dörtte birini ısı sayıyoruz. Sinyal ısısı ve net su değişimi modelde oluşan atımlara bağlı. Basınç ve sinyal geçmişini 55.242 satır için bağımsız olarak yeniden hesapladık. Sonuçlar uçuşu yönlendirmiyor.

## Kısmi görüş ne katıyor?

[Afrika grilerinde nesnenin adını önceden öğrenmek renk adlarının öğrenilmesini etkiledi](https://pubmed.ncbi.nlm.nih.gov/10994837/). *The Alex Studies* kitabındaki önceki deneyim ile sonraki değerlendirme ayrımından yararlandık. İlk 128 karşılaşmadaki kısmi bilgiyi değiştirdik. Sonraki 128 tam görüntünün sonuçları her geçmiş için aynı kaldı. Bu yapay karşılaştırma tahmin hatasını ölçüyor. Sözcüklerin anlaşıldığını gösteremez.

[Yeni hesap](src/SightForecast.cs) başta tam görüntülerle yapılan tahmin ile kısmi görüntüleri de kullanan eski tahmine eşit ağırlık veriyor. Her ses ve algılayıcı çifti için ağırlığı yalnızca daha sonra alınan tam bir sonuç değiştirebiliyor. Belirsiz kalan karşılaşmalar ağırlığı değiştirmiyor.

| Sonraki kısmi görüntülerde kesinleşen sonuç | Yalnız tam görüş | Önceki karışım | Öğrenilen ağırlık |
|---|---:|---:|---:|
| Her karşılaşmada bir | 0,265483 | 0,264564 | 0,264883 |
| Hiç | 0,265483 | 0,265464 | 0,265459 |

Her satır üç geçmiş ve 96 sıralamadaki 36.864 kare hatanın ortalaması. Ek ayar, yeni kısmi bilgi varken hatayı artırdı. Bu bilgi yokken çok küçük bir iyileşme sağladı. [Karşılaştırmayı](tests/Measure-PartialVisibility.ps1) `-CombinedClock -Calibrated` ile, `-CommonReturns` ve `-CompleteReturns` seçeneklerini ayrı ayrı kullanarak 0, 32 ve 8192 kaydırmalarıyla çalıştırın. İkinci bölümdeki tekil hataların ortalamasını alın. Birikimli ortalama iki bölümü de kapsıyor.

[Ortak hesap](src/ForecastCalibration.cs) her bağlam için iki toplam tutuyor. A ve B iki tahmin, y sonuç olsun. d = (B − A)/s ve r = (y − A)/s için B’nin ağırlığı (0,5 + Σdr)/(1 + Σd²) olarak hesaplanıp [0, 1] aralığında tutuluyor. Yalnızca |d| değeri 10⁻¹² üzerinde olan önceki çiftler hesaba katılıyor. Ölçek s olasılıklar için 1, modelde bir sinyalin çıkış ve varış maliyeti için 3. Toplamlar oturum belleğinde kalıyor. Paneli okumak toplamları ve Jako’nun kararlarını değiştirmiyor.

## Süre yeni bir temasta tahmini iyileştiriyor mu?

[Önceki karşılaştırmada](#atım-dizisinin-ne-kadarı-kaldı) paket sınırını 20 ms kaydırdığımızda iki istisna görmüştük. Aynı dizilerde ortalama kare hata azalan hız sırasıyla **12,178’den 8,476’ya**, karışık sırayla **12,771’den 8,597’ye** düştü.

Model her ayak ve basınç durumu için gözlenen süreleri ayrı tutuyor. Aynı süreye sahip örneklere, o basınç grubundaki diğer gözlemlerin ortalamasını tek örnek ağırlığıyla ekliyor. Böylece seyrek karşılaşılan bir sürede tahmin tümüyle tek deneyime dayanmıyor. Eşleşen örnekler ek ortalamaya tekrar girmiyor. Hiçbiri eşleşmezse veya hepsi eşleşirse tahmin değişmiyor. İki hesap da ilk belirlenen süre sonuna kadar varacağı bilinen atımları aynı şekilde hesaba katıyor.

| İlk temas | Tahmin çifti | Önceki ortalama kare hata | Süre bilgisiyle | Tek tek tahminlerde hata azaldı / arttı / eşit kaldı |
|---|---:|---:|---:|---:|
| 0,375 ms | 26.796 | 4,903 | 2,667 | 11.253 / 2.924 / 12.619 |
| 0,875 ms | 26.862 | 2,219 | 0,992 | 8.459 / 1.956 / 16.447 |

[Ölçüm betiğini](tests/Measure-SupportEdge.ps1) `-PressureLag` ile çalıştırabilirsin. Tablonun her satırında üç sıralama ve 32 ms’lik paketlerin sınırı için on bir konum var. Önceki istisnanın çevresine 19, 21 ve 22 ms kaydırmalarını ekledik. 66 dizinin her biri boş bellekle başlıyor. Hareketli dal hesabından aynı 279 hız sınırını üç geri sekme katsayısıyla tekrar kullanıyoruz. 0,875 ms’lik ilk temas, örnekleme saati değiştiğinde modelin baştan ne öğreneceğini gösteriyor.

Ayrı bir [basınç karşılaştırmasında](tests/Measure-PressureTransfer.ps1) yöntemin bir sınırını gördük. Süresi 9 ile 42 ms arasında değişen ve farklı zamanlarda tepeye ulaşan üçgen basınç darbelerinde 324 tahmin çiftinde hata **69,827’den 77,308’e çıktı**. 20 ms’lik yarım sinüs darbelerinde 17,756’dan 2,925’e düştü. Dizinin yarısında üçgen darbelerin süresini 13 ms’den 33 ms’ye geçirdiğimizde 45,250’den 31,248’e düştü. Her dizide 384 girdi var. Puanlanan tahmin sayısı artış atımı oluşmasına ve önceki örneklerin varlığına bağlı. Biçimler ve sıralamalar birlikte değiştiği için tek bir neden çıkaramıyoruz.

[Pepperberg, Alex’e yeni nesne çiftleri sundu](https://doi.org/10.3758/BF03205051). Önceki deneyimi yeni bir örneğin ilk değerlendirmesinden ayırma ilkesini kullandık. Her tahmini, sonucu iki belleğe de katmadan önce puanladık. Bu sayılar modeldeki zamanlama tahminini ölçüyor. Kavram öğrenildiğini göstermiyor.

## Atım dizisinin ne kadarı kaldı?

Panel artık iki aralığı ayırıyor. [Önceki tahmin](#basınç-bilgisi-tahmini-iyileştiriyor-mu) verinin gelişinden sonraki 32 ms’yi kapsıyor. Yeni tahminin bitişi ilk artış atımından 32 ms sonrası. Paket atımdan altı milisaniye sonra gelirse tahmin edilecek 26 ms kalıyor.

Her ayak, başlangıçtan sonraki her milisaniye için çıkış ve aktarım atımlarının toplamını tutuyor. Atımın geldiği parmaktaki basıncın pozitif olup olmadığına göre ayrı öğreniyor. İki yöntem de süre sonuna kadar ulaşacak, zaten yoldaki atımları hesaba katıyor. Biri geçmiş maliyetleri uygun zamanlara eşit yayıyor. Diğeri öğrenilen zaman dağılımını kullanıyor. Bu aralıkta en geç 29. milisaniyede çıkan bir atım 32. milisaniyede ulaşabiliyor.

| Hız sırası | Eşleştirilmiş tahmin | Eşit dağılımla ortalama kare hata | Öğrenilen zamanlamayla ortalama kare hata | Hatanın azaldığı düzen sayısı |
|---|---:|---:|---:|---:|
| Artan | 6.496 | 5,223 | 2,357 | 8 / 8 |
| Azalan | 6.496 | 6,509 | 2,304 | 7 / 8 |
| Karışık | 6.496 | 4,579 | 2,365 | 7 / 8 |

Paket sınırlarını 20 ms kaydırdığımızda ortalama kare hata azalan sırada 11,755’ten 12,178’e, karışık sırada 12,506’dan 12,771’e **yükseldi**. Veri anında iletildiğinde iki tahmin aynıydı. Kaydırma, paketin hangi anda biteceğini belirliyor. Atımın o anda kaç milisaniyelik olduğu ise ateşleme anına bağlı.

20 ms kaydırma, yöntemin bir sınırını gösterdi. Tek bir sıralamada basınç girdisi pozitifken ilk atım 35 kez 18. milisaniyede, 82 kez 19. milisaniyede geldi. Varacağı bilinen atımları çıkarınca (`Actual − 2 × Incoming`) ortalama kalan maliyet sırasıyla **11,357 ve 1,927** birim çıktı. Model iki grubu birlikte öğreniyor. İlk atımın zamanı değişince tahmin için kalan süre de değişiyor. Farkı tek bir nedene bağlayamıyoruz.

[Ölçüm betiğini](tests/Measure-SupportEdge.ps1) `-BurstTiming` seçeneğiyle çalıştırabilirsin. Her dizide hareketli dal hesabından 279 hız sınırını üç geri sekme katsayısıyla birleştirdik. Aynı 1 ms’lik basınç ortalamalarını 32 ms’lik paketlerle ilettik. Paket sınırlarını sıfırdan 28 ms’ye dörder milisaniye kaydırdık. `ShiftMs = -4` anında iletimi belirten ayrı kontrol. Her dizi boş bellekle başlıyor. 837 temastan 23’ünde artış atımı yoktu. İkisi ilk örnek oldu. Kalan 812 tahmini belleği güncellemeden önce puanladık.

[Pepperberg, Alex’e yeni nesne çiftleri sundu](https://doi.org/10.3758/BF03205051). Bu çalışmadan önceki deneyimi yeni örneğin ilk değerlendirmesinden ayırma ilkesini aldık. Tekrarlanan sayısal inişler yalnızca sinyal maliyetini ölçüyor.

## Basınç bilgisi tahmini iyileştiriyor mu?

[Öğrenme hesabı](src/PlantarAfferents.cs) her ayakta 32 ms boyunca artış atımı gelmedikten sonraki ilk artış atımını izliyor. Birden fazla parmaktan aynı anda gelen atımlar tek örnek sayılıyor. O aralıkta atım gönderen parmaklardan en az birinde basınç girdisinin pozitif olup olmadığı kaydediliyor. İki tahmin de yoldaki atımları aynı şekilde hesaba katıyor. Kalan maliyeti biri önceki tüm örneklerin, diğeri yalnızca basınç durumu eşleşen örneklerin ortalamasından çıkarıyor.

Tahmin, gelen veri paketinin sonundan başlıyor. Üzerinden 32 ms geçmiş atımlar yeni tahmin başlatmıyor. Veri kesilirse yarım kalan gözlem iptal ediliyor. Her gruptaki ilk örnek puan almadan öğrenmeye katılıyor. Atım yoksa örnek oluşmuyor. Bu ayrımda [Alex’in iki nesneyi karşılaştırırken bir özelliğin yokluğunu bildirmesi](https://pubmed.ncbi.nlm.nih.gov/16812572/) üzerine yapılan çalışmadan yararlandık. Burada yalnızca tahmin hatasını ölçüyoruz.

![Artan hız sıralamasında sekiz gecikmede de basınca göre tahminin ortalama kare hatası daha düşük. İki eğri de 0,500 ms’de tepe yapıyor.](burst-demand.svg)

Turuncu daireler tüm geçmişi, yeşil kareler basınç durumu eşleşen örnekleri gösteriyor. Yatay eksen temasa kadar geçen süreyi milisaniye olarak veriyor. Dikey eksende ortalama kare hata var. Birimi sinyal maliyetinin karesi.

| Hız sırası | Eşleştirilmiş tahmin | Tüm geçmiş | Aynı basınç durumu | Basınçla hata azaldı / arttı / eşit kaldı |
|---|---:|---:|---:|---:|
| Artan | 6.504 | 17,138 | 11,835 | 4.390 / 1.178 / 936 |
| Azalan | 6.504 | 17,105 | 11,991 | 5.210 / 1.294 / 0 |

[Teknik karşılaştırmayı](tests/Measure-SupportEdge.ps1) `-BurstDemand` seçeneğiyle çalıştırabilirsin. Hareketli dal hesabından 279 farklı hız sınırını üç geri sekme katsayısıyla sekiz gecikmede kullandık. Her gecikmede bellek boş başlıyor. Tersten sıralamada aynı temaslar tekrarlanıyor. Her yönde 176 örnekte artış atımı oluşmadı, 16 örnek ise kendi grubundaki ilk gözlemdi. Önce tahmini puanladık, ardından ortalamaları güncelledik. Bu hesap ayağın dalı kavrayıp kavramadığını göstermiyor.

## Aynı dönüşte kısmi görüş işe yaradı mı?

Nesne göstergesinin açıklamasında artık [öğrenilen ağırlıklarla birleştirilen tahmini](#geçmiş-hatalar-belleğin-ağırlığını-seçmeye-yardım-ediyor-mu) yalnız tam gözlemleri kullanan tahminle karşılaştırıyoruz. İkisini de sonraki tam görüşte aynı hedefler üzerinden puanlıyoruz. Uygun her dönüş bir kez sayılıyor. Panelde birleştirilmiş tahminin ortalama karesel hatasıyla birlikte hatanın kaç dönüşte azaldığı, arttığı veya aynı kaldığı görülüyor. En fazla 10⁻¹² olan farkları eşit sayıyoruz.

İlk 128 karşılaşmadaki kısmi gözlemleri dengeli tuttuk. Sonraki 128 karşılaşmanın 96 farklı sıralamasında elde edilebilen kısmi sonuç sayısını değiştirdik. Tam gözlemler aynı kaldı.

| Sonraki kısmi sonuçlar | Hata azaldı | Hata arttı | Eşit | Kısmi geçmişle ortalama hata |
|---|---:|---:|---:|---:|
| Her karşılaşmada bir | 5.776 | 5.492 | 1.020 | 0,264370 |
| Yok | 4.696 | 4.696 | 2.896 | 0,265481 |

Yalnız tam görüşe dayanan tahminin ortalama hatası iki koşulda da 0,265483’tü. Yeni kısmi sonuç gelmediğinde iyileşme ve kötüleşme sayıları eşitti. Hataların büyüklükleri ise az da olsa farklıydı. Belleğin ne kadar katkı sağladığını tek başına iki sayıdan biriyle anlayamayız.

[Karşılaştırmayı](tests/Measure-PartialVisibility.ps1) `-CombinedClock -Effect` ile birlikte `-CommonReturns` ve `-CompleteReturns` kullanarak ayrı ayrı, 0, 32 ve 8192 başlangıç değerleriyle çalıştırabilirsin. Tablo için `Balanced` grubunun her satırında `CheckedLoss` ile `FullOnlyLoss` karşılaştırılıyor. Son dört sütun ilk bölümü de içeriyor. [Pepperberg, Alex’e gösterilen nesne çiftlerini değiştirdi](https://pubmed.ncbi.nlm.nih.gov/16812572/). Burada yalnızca tahminleri puanlıyoruz. Sonuçlar Jako’nun bir sözcüğü tanıdığını göstermiyor.

## Geçmiş hatalar belleğin ağırlığını seçmeye yardım ediyor mu?

[Önceki karşılaştırmada](#bir-bağ-ne-hızla-zayıflamalı) bir yöntem iki tahmin her ayrıştığında, diğeri aralarındaki farkın büyüklüğüne göre eski kanıtı zayıflatıyordu. Şimdi iki yöntemin payını her ses ve görsel özellik için ayrı tutuyoruz. Başlangıçta paylar eşit. Tam gözlemden sonra her payı exp(−0,5 × karesel hata) ile çarpıp toplamı yeniden bire getiriyoruz. Sonuç ancak sonraki tahminde kullanılabiliyor. Belirsiz gözlemler bu dengeyi değiştirmiyor.

İlk 128 karşılaşmada sonuç veren kısmi gözlemler hep ses ipucuyla uyumluydu. Sonraki 128 karşılaşmanın tam gözlemleri iki koşulda aynıydı. Kısmi bilgiyi değiştirdik. Tablo ikinci bölümün 96 sıralamadaki ortalama karesel hatasını gösteriyor. Düşük değer daha iyi.

| Yeni kısmi sonuçlar | Eşit pay | Öğrenilen pay | Öğrenilen payın daha iyi olduğu sıralamalar |
|---|---:|---:|---:|
| Dengeli | 0,264902 | 0,264956 | 11/96 |
| Yok | 0,265546 | 0,265539 | 78/96 |

Farklar küçüktü. Öğrenilen pay eski deneyimin etkisini yeni ortama taşıdı. Dengeli gözlemler yeniden başladığında çoğu kez yavaş uyum sağladı. İki yöntemi de karşılaştırmak üzere koruduk.

[Karşılaştırmayı](tests/Measure-PartialVisibility.ps1) `-CombinedClock` ile birlikte `-CommonReturns` veya `-CompleteReturns` kullanarak 0, 32 ve 8192 başlangıç değerleriyle çalıştırabilirsin. Eşit paylı hesapta puanlamadan önce iki tahminin ortalaması alınıyor. Son iki sütun, farkın büyüklüğünü kullanan yöntemin karşılaşmadan önceki ve sonraki payını gösteriyor. [Pepperberg, Alex’i yeni nesne çiftleriyle değerlendirdi](https://pubmed.ncbi.nlm.nih.gov/16812572/). Biz de eski deneyimle sonraki değerlendirmeyi ayırıyoruz. Deneysel hesabımız bir kavramın anlaşıldığını göstermiyor.

## Bir bağ ne hızla zayıflamalı?

İki tahminin farkı 0,001 de olabilir, 0,5 de. İki karşılaştırmada da ses ile nesne özelliği arasındaki bağın geçmişi aynı hızda mı silikleşmeli? [Ayrı hesapta](src/SightForecast.cs) bir tahmin kısmi gözlemleri de kullanıyor, diğeri yalnız tam gözlemleri kullanıyor. İki olasılığın farkı *d* ise eski kanıtın 2^(−d²/4) kadarı korunuyor. Fark 0,5 olduğunda 16 karşılaştırmada eski kanıtın yarısı kalıyor. Tahminler birbirine yakınsa kayıp çok daha yavaş. Her iki güven ağırlığı da ancak tam gözlem puanlandıktan sonra güncelleniyor.

Üç grupta 32’şer sıralama kullandık. Her birinde 128 karşılaşmayı [geçmişler arasında eşleştirilmiş 128 yeni karşılaşma](#kısa-bakıştan-bilgi-gelmezse) izledi. Tabloda yeni hesabın ikinci bölümde önceki hesaba göre daha düşük ortalama karesel hata verdiği sıralamaları saydık.

| Önceki kısmi kanıt | Her yeni karşılaşmada bir kısmi sonuç | Yeni kısmi sonuç yok |
|---|---:|---:|
| Dengeli | 54/96 | 44/96 |
| Yalnız doğrulayan | 18/96 | 79/96 |
| Yalnız ters düşen | 77/96 | 83/96 |

Başlangıçta yalnız doğrulayan sonuçlar görüldüğünde, sonradan dengeli gözlemler başlasa da yavaş zayıflama çoğu kez kısmi kanıtın ağırlığını düşük tuttu. Her koşulda üstün çıkan bir yöntem olmadı. Sayılar seçtiğimiz sıralamaları anlatıyor. İstatistiksel anlamlılık iddiası taşımıyor.

[Karşılaştırmayı](tests/Measure-PartialVisibility.ps1) `-CommonReturns` ve `-CompleteReturns` ile ayrı ayrı, her birini `-ContrastClock` açık ve kapalı olarak, 0, 32 ve 8192 başlangıç değerleriyle çalıştırabilirsin. Her sıralama ve geçmiş için `CheckedLoss` ortalamasını karşılaştır. [Pepperberg ve Wilcox](https://pubmed.ncbi.nlm.nih.gov/10994837/) Afrika grilerinde önceki adların sonraki renk öğrenimine etkisini inceledi. Biz önceki kanıtın sonraki tahmine etkisini inceliyoruz. Bu hesap ad öğrenildiğini ya da biyolojik unutma hızını göstermiyor.

## Kısa bakıştan bilgi gelmezse

[Üç farklı geçmişi](#eski-gözlemlerin-etkisi-ne-kadar-sürüyor) aynı ses ipucuyla yeniden karşılaştırdık. Tam gözlemlerin sırasını ve her karşılaşmadaki iki kısmi görüş fırsatını koruduk. Bu kez ikinci bölümde iki kısa bakış da belirsiz kaldı. Belirsizlik ses ipucunu destekleyen ya da çürüten bir kanıt sayılmadı. Önceki hesapta her karşılaşmada bir kısmi gözlem sonuç veriyordu.

Yalnızca tam gözlemleri kullanan tahmine kıyasla hata ne kadar değişti? Her hücre, o karşılaşmada iki tahminin karesel hataları arasındaki mutlak farkın 32 sıralama ve üç geçmiş üzerinden ortalamasını gösteriyor.

| Yeni bölümde karşılaşma | İki bakış da belirsiz | Bir sonuç var |
|---|---:|---:|
| 1 | 0,017064 | 0,015040 |
| 16 | 0,001519 | 0,012372 |
| 64 | 0,00000031 | 0,013839 |
| 128 | < 0,00000001 | 0,012702 |

Yeni kısmi bilgi gelmeyince iki tahmin birbirine yaklaştı. Oysa son karşılaşmanın ardından kısmi geçmişi de kullanan tahminin ortalama ağırlığı hâlâ 0,493 ile 0,501 arasındaydı. Bir bağlantının tahmini ne kadar değiştirdiğini anlamaya tek başına ağırlığı yetmiyor.

[Karşılaştırmayı](tests/Measure-PartialVisibility.ps1) `-CompleteReturns -Offset 32` ve `-CommonReturns -Offset 32` ile ayrı ayrı çalıştırıp her birindeki 12.288 satırda `CheckedLoss` ile `FullOnlyLoss` değerlerini karşılaştırabilirsin. [Pepperberg, Alex’in ortak ya da farklı bir özelliğin yokluğunu nasıl bildirdiğini inceledi](https://pubmed.ncbi.nlm.nih.gov/16812572/). Burada yalnızca algılayıcının bilgi eksikliğiyle olumsuz sonucu ayırmasını inceliyoruz. Bu hesap Jako’nun bir kavram öğrendiğini göstermiyor.

## Eski gözlemlerin etkisi ne kadar sürüyor?

[Kısmi gözlemin ağırlığını](#kısmi-gözlemin-katkısı-ne-kadar-olmalı) iki dizi boyunca izledik. İlk 128 karşılaşmada kullanılan kısmi sonuçların yarısı, tamamı veya hiçbiri sesle uyumluydu. 32 farklı sıralamanın her birinde bu üç geçmişe aynı 128 yeni karşılaşmayı verdik. Önceki kayıtlar ve ağırlıkları korundu. Yeni dizinin tamamında sonuçlar dengeliydi.

| Önceki kısmi gözlemler | Yeni diziden önce | 16. karşılaşmadan sonra | 64. karşılaşmadan sonra | 128. karşılaşmadan sonra |
|---|---:|---:|---:|---:|
| Dengeli | 0,528 | 0,537 | 0,530 | 0,562 |
| Yalnız doğrulayan | 0,215 | 0,326 | 0,493 | 0,559 |
| Yalnız çelişen | 0,505 | 0,527 | 0,529 | 0,562 |

Tablo kısmi kanıtı da kullanan tahminin ortalama ağırlığını gösteriyor. İlk tahmin mevcut ağırlıkla yapıldı. Yeni karşılaşma yalnızca bir sonraki tahmini değiştirebildi. Son ortalamaların yaklaşması geçmişlerin aynı hâle geldiğini göstermiyor. Yeni dizinin ortalama karesel hataları sırasıyla 0,26375, 0,26391 ve 0,26367 oldu.

[Hesabı](tests/Measure-PartialVisibility.ps1) `-CommonReturns -Offset 32` ile çalıştırın. 12.288 satır yalnızca ikinci diziyi içeriyor. İlk karşılaşmadaki `PriorShare` değerini sonraki üç ölçümdeki `NextShare` ile karşılaştırın. [Pepperberg, Alex’in karşılaştığı nesne çiftlerini değiştirdi](https://pubmed.ncbi.nlm.nih.gov/16812572/). Biz de bir algılayıcıyı incelerken eski deneyimi sonraki karşılaştırmalardan ayırdık. Bu ölçüm, Jako’nun bir nesnenin adını anlayabildiğini göstermiyor.

## Kısmi gözlemin katkısı ne kadar olmalı?

[Önceki hesapta](#hangi-gözlemler-kanıt-sayılıyor) her dizide aynı sayıda gözlem olsa bile kısmi görüşler yanıltıcı olabiliyordu. [Yeni tahmin](src/SightForecast.cs) her ses ve nesne algılayıcısı çifti için ayrı bir ağırlık tutuyor. Başlangıçta iki tahmini eşit oranda kullanıyor. Öğrenmeden önce karşılaşmanın tamamını puanlıyor. Belirsiz kalan karşılaşmalar ve aynı sonucu veren tahminler ağırlığı ya da geçmişini değiştirmiyor.

Tabloda *w*, kısmi gözlemlerden de yararlanan tahminin payı. Hatanın karesini almadan önce olasılıkları birleştirdik. Küçük değer daha iyi. İlk sütun, kullanılan kısmi sonuçların ne kadarının sesle uyumlu olduğunu gösteriyor. Tam karşılaşmaların her zaman yarısı sesle uyumluydu.

| Uyum | Yalnız tam görüş | Ek gözlemle | Eşit ağırlık | Öğrenilen ağırlık | Ortalama son w |
|---|---:|---:|---:|---:|---:|
| Yarısı | 0,26786 | 0,26599 | 0,26630 | 0,26646 | 0,544 |
| Hepsi | 0,26786 | 0,28568 | 0,27405 | 0,27196 | 0,209 |
| Hiçbiri | 0,26786 | 0,26753 | 0,26451 | 0,26635 | 0,501 |

![Uyum oranına göre karesel hata. Öğrenilen ağırlık yalnız orta sırada eşit ağırlıktan daha iyi sonuç veriyor.](evidence-share.svg)

Orta satırda öğrenilen ağırlık 64 yeni sıralamanın tamamında eşit ağırlıktan daha iyi sonuç verdi. Son satırda her seferinde eşit ağırlık daha iyi çıktı. [Panel](src/CareReading.cs) iki hatayı da gösteriyor. Bu dizilerden, iki yöntemin gerçek bir odada nasıl sonuç vereceğini çıkaramayız.

Tahminlerin ayrıştığı tam görüşlerde *a* yalnızca tam görüşle yapılan tahmin, *d* diğer tahmin ile *a* arasındaki işaretli fark, *y* gözlenen sonuç olsun. Sonraki ağırlık *(0,5 + Σ d(y − a)) / (1 + Σ d²)* değerinin [0, 1] aralığına sınırlandırılmasıyla hesaplanıyor. Her iki toplamda da 16 ayırt edici karşılaşma önceki bir gözlemin katkısı yarıya iniyor. Bu sayı model için seçildi. [Pepperberg, Alex’e yeni nesne çiftleri sundu](https://pubmed.ncbi.nlm.nih.gov/16812572/). Biz de eski örnekleri yeni karşılaştırmalardan ayrı değerlendirdik. Ölçtüğümüz şey algılayıcının tahmin hatası.

Tablo için [görünürlük hesabını](tests/Measure-PartialVisibility.ps1) `-Reliability` ile iki kez çalıştırın. Birinde `-Offset 32`, diğerinde `-Offset 8192` kullanın. Her koşulda 64 sıralamanın ortalamasını alın. Başlangıç ağırlığının etkisini iki farklı düzeyde karşılaştırdığımız ilk 32 sırayı tabloya katmadık. [Ayrı sahne hesabı](tests/Measure-SightForecast.ps1) `-ReliableTarget` seçeneğiyle her karşılaşmanın öncesindeki ve sonrasındaki ağırlıkları veriyor.

## Hangi gözlemler kanıt sayılıyor?

[Önceki karşılaştırmada](#tek-bir-net-sonuç-sonraki-tahmine-yardım-eder-mi) diğer nesne belirsiz kalsa da sonucu netleşen nesneden öğrenmek mümkündü. Peki sonuçlardan biri daha sık net görünürse ne olur?

[Bu hesapta](tests/Measure-PartialVisibility.ps1) ses bir nesneye işaret ediyor. Yalnız görüntüyü kullanan tahmin her nesneye 0,5 olasılık veriyor. Her tam karşılaşmadan önce biri sesi doğrulayan, diğeri sesle çelişen iki kısmi gözlem var. İlk nesnenin yalnızca bir sonucu biliniyor. İkinci nesne ikisinde de belirsiz. 32 farklı sıralamanın her birinde üç koşula da aynı 128 tam karşılaşmayı verdik. Bunların yarısı sesle uyumlu.

| Kullanılan ek sonuçlarda sesle uyum oranı | Yalnız tam görüş | Ek kanıtla | Hatanın arttığı dizi |
|---|---:|---:|---:|
| Yarısı | 0,26862 | 0,26637 | 32 dizide 6 |
| Hepsi | 0,26862 | 0,28658 | 32 dizide 32 |
| Hiçbiri | 0,26862 | 0,26851 | 32 dizide 14 |

![Ortalama karesel tahmin hatasındaki değişim. Yalnız doğrulayan sonuçlar alındığında 32 nokta da sıfırın sağında.](partial-visibility.svg)

Her nokta bir sıralamayı, beyaz çizgiler ortalama değişimi gösteriyor. Turuncu hata artışı demek. Model sese negatif ağırlık vermeden önce farklı karşılaşmalardan tutarlı kanıt arıyor. Bu yüzden seçim tersine dönünce etkinin de aynı ölçüde tersine dönmesi gerekmiyor.

Tabloyu üretmek için ayrı test derlemesinin klasörünü `-ChecksFolder` ile belirtin. İki hata sütununun ortalamasını her `Visibility` değeri için ayrı alın. Güncelleme sayısı her dizide aynı. Bu ölçüm, örnek seçiminin tahmini nasıl etkilediğini gösteriyor. [Pepperberg, Alex’e sunduğu nesne çiftlerini değiştirdi](https://pubmed.ncbi.nlm.nih.gov/16812572/). Yapay sonuçlarımız bir papağanın sözcüğü anlayıp anlamadığını ölçmüyor.

## Tek bir net sonuç sonraki tahmine yardım eder mi?

[Görsel karşılaştırmada](src/SightForecast.cs) bir hedefin doğrulanması için art arda iki karede algılanması gerekiyor. Tek kare belirsiz kalıyor. Değerlendirmeye uygun bir sürede hiç saptanmaması, algılayıcı için olumsuz sonuç sayılıyor. Bundan görüş alanı dışındaki bir nesnenin yok olduğu sonucunu çıkaramayız.

Her ses ve hedef çifti için ikinci tahmin, önceki tam karşılaşmaların bir kopyasıyla başlıyor. Kısmi görüşte **yalnızca sonucu netleşen hedeften** ek kanıt alabiliyor. Ses hesaba katıldığında tahmin değişiyorsa bağlantının ağırlığı güncelleniyor. Belirsiz sonuç o bağlantıyı zayıflatmıyor. Her iki hesap da aynı ortak başlangıç tahminini kullanıyor. [Panel](src/CareReading.cs) görüntü veya ses kaydetmeden oturumun toplamlarını gösteriyor.

Aynı bağlantı sonraki tam karşılaşmada yeniden kullanılıp sesi hesaba katan ve katmayan tahminler ayrıştığında, **öğrenmeden önce** iki hesabı puanlıyoruz. Tahmini değişmeyen hedefi de dahil ederek iki hedefin olasılık hatalarının karelerini ortalıyoruz. Düşük değer daha iyi.

| Bağlantı | Yalnız tam görüş | Ek gözlemle | Hata azaldı | Hata arttı |
|---|---:|---:|---:|---:|
| Sabit | 0,15295 | 0,14787 | 63 | 0 |
| 64. karşılaşmadan sonra tersine döndü | 0,19598 | 0,18146 | 62 | 1 |
| Sekiz karşılaşmada bir tersine döndü | 0,26555 | 0,26275 | 46 | 17 |

![128 karşılaşmada hata farkı. Son sırada sık değişimlerin ardından hatanın yeniden yükseldiği görülüyor.](visible-pair.svg)

Sıralama tablodakiyle aynı. Her çubuk, ek gözlemle hesaplanan hatadan yalnız tam görüşle hesaplanan hatayı çıkarınca elde edilen farkı gösteriyor. Turkuaz sıfırın altında, turuncu üstünde. Tek değişimin ardından puanlanan ilk karşılaşmada, yani 66. sırada, hata 0,00354 arttı.

[Ayrı bir test derlemesinde](tests/Measure-SightForecast.ps1) `-ResolvedTarget` seçeneğini kullanın. [Hesapta](tests/SightForecastChecks.cs) iki ses sırayla geliyor. Karma serilerde 64 kısmi, 64 tam karşılaşma var. Tam karşılaşmaların biri, ilgili sesin ilk kısmi gözleminden önce geliyor. Yalnız tam görüş olan kontrol serisinde karşılaştırma hiç başlamıyor. Hedefleri yer değiştirmek, başlangıcı geciktirmek ve araya başka bir sahne koymak puanları değiştirmedi. Bu tekrarlar aynı hesabın simetrisini denetliyor. Bağımsız gözlem sayısını artırmıyor.

[Pepperberg’in Alex ile çalışmasında](https://pubmed.ncbi.nlm.nih.gov/16812572/) bir Afrika grisi iki nesnenin ortak veya farklı bir niteliği olup olmadığını bildirebildi. Bu bulgudan yola çıkarak kesin olumsuz sonuçla belirsizliği ayrı tutuyoruz. Burada algılayıcının sonucunu tahmin ediyoruz. Jako’nun yokluk kavramını anladığını buradan çıkaramayız.

## Dördüncü adımda hangi maliyetlerin sınırını hesaplayabiliriz?

[Hareketli dal karşılaştırmasını](tests/Measure-SupportEdge.ps1) `-Fourth` ile çalıştırın. Yaklaşmanın ilk tahminden sonra değişebildiği 4.770 durumun her birinde bağıl hızın iki sınırını aldık. 16. ms’de veri girişini durdurduk, sınırları hesapladık ve sonra yeni yükü uyguladık. Her satır 9.540 hesaplanmış uç değeri kapsıyor. Bazı hız sınırlarına fiziksel olarak ulaşılamayabilir.

| Yük süresi | 19. ms sonuna kadar | İlk atım 20. ms’de | Daha sonra | 128 ms boyunca yok | Kısmi maliyet belirsiz |
|---:|---:|---:|---:|---:|---:|
| 8 ms | 7.780 | 210 | 140 | 1.410 | 280 |
| 16 ms | 60 | 1.680 | 5.760 | 2.040 | 1.080 |
| 32 ms | 0 | 0 | 4.890 | 4.650 | 0 |

19. ms sonunda ilk atımı hâlâ bekleyen **20.780** örneğin tümünde model 20. ms’de atım olup olmayacağını belirleyebildi. İki temas noktalı ayrı örnek bu kesinliğin nerede sona erdiğini gösteriyor.

Son sütun, [üç maliyet kaleminin](src/HeatWaterBalance.cs) toplamı henüz kesinleşmeyen tüm uç değerleri sayıyor. 17. ms’de çıkan sinyalleri, bunların 20. ms’deki varışlarını ve 20. ms’deki aktarma atımlarını sırasıyla 1, 2 ve 0,5 göreli birimle hesapladık. Sürekli ve azalan basınç kanalları da dahil. Önceki varışların ve ara adımlardaki gönderimlerin maliyeti ayrı. Kanal sınırlarının toplamı, tek bir yükle ulaşılabilecek aralıktan geniş olabilir.

[Pasifik papağancıklarının konma deneylerinde](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) tüneklerdeki kuvvetler ölçüldü. Bizim hesabımızda mekanik ısı ve soğutma için su eşdeğeri her hız sınırında sabit kaldı. Göreli sinyal maliyetlerine jul veya su karşılığı vermedik.

## Sinyal maliyetinin ne kadarı şimdiden belli?

[Compare-Upcoming.ps1](tests/Compare-Upcoming.ps1) dosyasını `-Committed` ile çalıştırın ve `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin. 128 temasın her birini yedi anda okuduk, sonra ayakların yerini değiştirdik. Sonuçlar aynı çıktı. Tablo, ilk artış atımının 125. ms sonuna kadar gelme olasılığı için ortalama karesel hatayı gösteriyor. Yalnız iki yöntemin de tahmin verdiği örnekler karşılaştırıldı. Düşük değer daha iyi.

| Geçen süre | Yanıt gelmemiş | Ortak örnek | Geçmiş | Mevcut durum ve geçmiş |
|---:|---:|---:|---:|---:|
| 0 ms | 128 | 126 | 0,10930 | 0,10930 |
| 4 ms | 96 | 93 | 0,12377 | 0,12456 |
| 6 ms | 64 | 62 | 0,18684 | 0,18140 |
| 8 ms | 48 | 47 | 0,23929 | 0,23929 |
| 19 ms | 48 | 46 | 0,23483 | 0,00734 |
| 20 ms | 16 | 15 | 0,02252 | 0,02252 |
| 124 ms | 16 | 15 | 0,02252 | 0 |

4. ms’de **31** hata azaldı, **15** hata arttı, **47** hata değişmedi. Artışların toplamı azalışların toplamını aştı. 19. ms’deki büyük farkın önemli bir nedeni, bu dizide çok sayıda atımın bir adım sonra gelmesiydi.

19. ms’de geleceği belli olan 32 aktarma atımının maliyeti toplam 16 göreli birimdi. [Maliyet hesabı](src/HeatWaterBalance.cs) bu atımları bir kez sayıyor. İleride çıkabilecek yeni sinyallerin maliyeti henüz açık. Göreli birimlere jul veya su karşılığı vermedik.

Ayrı hesapta yaklaşma hızının değişebildiği [hareketli dal örneklerini](tests/Measure-SupportEdge.ps1) kullandık. `-EntryPulse` çıktısında 16 ms’lik yükleri seçin. 9.540 hız sınırının 7.800’ünde ilk atım 20. ms sonuna kadar gelmemişti. Bunların 4.080’inde 21–23. ms arasında geldi. Her aralığın iki sınırı da sayıldı. Bazı sınırlara fiziksel olarak ulaşılamayabilir. [Pasifik papağancıklarının konma çalışmasında](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) kuvvet ölçüldü. Buradaki sayılar yapay yüklerden elde edildi.

## Hız ilk yanıtın zamanını ne kadar değiştiriyor?

Hareketli bir dala yaklaşırken hızın ilk tahminden sonra değişebildiği 4.770 durumda bağıl hızın alt ve üst sınırlarını karşılaştırdık. İki sınırda da temastan sonraki ilk basınç artışı yanıtına baktık. Sınırlar fiziksel olarak ulaşılabilen aralıktan geniş olabilir. Her durum için iki ayrı hesap yaptık.

![8, 16 ve 32 ms süren yüklerde ilk atımların arası sırasıyla 330, 520 ve 1.260 durumda 3 ms’yi aştı.](response-gap.svg)

Satırlar yükün süresini gösteriyor. Mavi bölgede fark 1–3 ms, turuncuda 4–7 ms. Gri bölgede en az bir hız sınırında yanıt gelmediğinden farkı tanımsız bıraktık. Tekrarlamak için [`-EntryPulse` satırlarını](tests/Measure-SupportEdge.ps1) `ClosingWorkRow` ve `DurationMs` değerlerine göre eşleştirin. Her iki `FirstMs` değeri de doluysa farklarını alın. 4769 numaralı örnekte yük 32 ms sürdüğünde ilk atım düşük hız sınırında 36. ms’de, yüksek hız sınırında 29. ms’de geldi.

[Pasifik papağancıklarıyla yapılan çalışmada](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) sensörlü tüneklerde temas kuvvetleri ölçüldü. Buradaki yük biçimi, 3 ms gecikme ve 125 ms süre model varsayımları. Yukarıdaki zaman farklarını simülasyonda hesapladık.

[İki ayağın ayrı incelemesinde](tests/Compare-Upcoming.ps1) 128 başlangıçta diğer ayağın üç duyu kanalında toplam **144 sinyal** zaten yoldaydı. Varışlarının 288 birimlik maliyeti toplam 632 göreli birime bir kez dahil edildi. [Hesap](src/PlantarAfferents.cs) yalnız süre içinde ulaşacak sinyalleri sayıyor. 4 ms sonra bu denemelerde yolda sinyal kalmamışken ilerideki etkinliğin maliyeti hâlâ 328 birimdi. Ulaşan her sinyal aktarma hücresinde atım oluşturmuyor. [Enerji hesabı](src/HeatWaterBalance.cs) bu sayıları mekanik ısı ve su eşdeğerinden ayrı tutuyor. Bunları bir papağanın metabolik harcamasına çevirmedik.

## Hangi sinyallerin maliyeti henüz oluşmadı?

[`-Receipt` ile tekrarlayın](tests/Measure-SupportEdge.ps1). Her dört temastan sonra başlangıcı 1 ms ileri kaydırdık. İkinci ayağın aktarma hücresi sırasıyla 6, 20, 4 veya 8 ms sonra yanıt verdi. Ayakların yerini değiştirerek diziyi tekrarladık. Her denemede paketin sonrasındaki ilk milisaniyeden 125. ms’ye kadar karesel hataların ortalamasını aldık. Ardından deneme puanlarını ortaladık.

| Paket | Zaten ulaşmış | Puanlanan | İlk hata | Sessiz geçen süreyle hata | Kalan maliyet |
|---:|---:|---:|---:|---:|---:|
| 1 ms | 0 | 126 | 0,02465 | 0,02465 | 736 |
| 4 ms | 0 | 126 | 0,02487 | 0,02487 | 544 |
| 8 ms | 24 | 102 | 0,02339 | 0,02038 | 436 |
| 16 ms | 60 | 66 | 0,02579 | 0,02032 | 334 |
| 32 ms | 90 | 36 | 0,03013 | 0,02355 | 169 |

[Maliyet hesabı](src/HeatWaterBalance.cs) her satırdaki **128 denemenin tamamında** ikinci ayağı kapsıyor. 16 ms’de geriye 72 çıkış, 114 varış ve 68 aktarma atımı kaldı. Varışların 42’si paket ulaşırken zaten yola çıkmıştı. Göreli maliyetleri sırasıyla 1, 2 ve 0,5 alınca toplam 334 birim ediyor. Önceki iş zaten yapıldığı için enerji tasarrufu yok. Mekanik ısı ve su eşdeğeri aynı kaldı. Bağımsız hesapta 1.280 satırın tamamında fark 10⁻¹²’nin altında çıktı.

## Ortalama kaçırılan teması nasıl gizliyor?

![Anlık ölçüm yedi durumda itmeyi fazla gösteriyor, dokuzunda kaçırıyor. Kesikli çizgi 0,15 N·s/kg değerini gösteriyor.](sample-phase.svg)

Yatay eksen, yarım sinüs biçimindeki 8 ms’lik yükün başlamasından sonraki anlık ölçüme kadar geçen süreyi milisaniye olarak gösteriyor. Her değeri 16 ms’lik örnekleme aralığıyla çarpınca on altı zamanlamanın ortalaması 0,1481 N·s/kg çıkıyor. Gerçek değer 0,1500. **Tek başına hiçbir ölçüm doğru değeri vermiyor.** En düşük sonuç sıfır, en yüksek 0,4712 N·s/kg.

[`-Delivery` ile](tests/Measure-SupportEdge.ps1) üç veri biçiminin her birinde 792 durumu karşılaştırabilirsiniz. Aralık ortalamalarını kullanan iki yöntem de itmeyi her seferinde koruyor. Ayrı ayrı ölçülen 1 ms’lik değerleri yalnız paketler koruyor. Anlık örneklerden sonradan bu değerler çıkarılamaz. Mevcut görüntü motoru hâlâ [anlık örnekler](src/PerchContact.cs) kullanıyor.

[Pasifik papağancıklarının inişlerini inceleyen araştırmacılar](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) 3.000 Hz’lik tünek ölçümlerini yüksek hızlı videoyla eşzamanladılar ve kuvvet sinyaline 100 Hz kesim frekanslı filtre uyguladılar. Buradaki yük biçimleri, süreler ve duyu eşikleri örnek varsayımlar.

[Mekanik hesapta](src/HeatWaterBalance.cs) kütleler eşit ve sekme yok. 0,30 m/s bağıl hızda varsayılan ısı payı 0,005625 J/kg, soğutma için su eşdeğeri 0,0028125 mg/kg. Örnekleme değişince bu değerler değişmiyor. Paketli örneklerde iki ayağın yük artışı kanallarında toplam 6 çıkış, 6 varış ve 2 aktarma atımı sayıldı. Göreli maliyet 19 birim oldu. Bu birimler Jako’nun enerjisinden veya suyundan düşülmüyor.

Hareketli dal için hesaplanan 28.620 durumu da 16 farklı örnekleme zamanına kaydırdık. Yükü 16 ms’lik aralıklarda bütünleştirip topladığımızda 457.920 karşılaştırmanın tamamında mekanik itme korundu. Bu sonuç, yükün zaman içindeki seyrini bildiğimiz için elde edildi. Kütle veya sekme bilinmiyorsa tek başına itmeden ısı hesaplanamaz.

## Yük alan parmak ne zaman sessiz kalıyor?

[Pasifik papağancıklarının inişlerinde](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) temas kuvvetleri ve ayak hareketleri ölçüldü. Burada daha dar bir soruyu ele aldık. Simülasyonda parmak dokusu gerinirken yük artışını ileten hücre sessiz kalabilir mi?

Hareketli dala yaklaşma hızının tahminden sonra değişebildiği 4.770 bağıl hız aralığını yeniden kullandık. [Hesapta](tests/ReturnedRailChecks.cs) her iki sınırdaki hız için yarım sinüs biçiminde yük uyguladık. Bunlar dış sınırlar. Bazılarına fiziksel olarak ulaşılamayabilir. Tablo yalnızca sınır değerlerdeki sonuçları sayıyor. Canlı uçuş hakkında buradan sonuç çıkaramayız.

| Yük süresi | İki sınırda da sessiz | Yalnız üst sınırda ateşleme | İki sınırda da ateşleme |
|---|---:|---:|---:|
| 8 ms | 0 | 1.410 | 3.360 |
| 16 ms | 80 | 1.880 | 2.810 |
| 32 ms | 1.180 | 2.290 | 1.300 |

[`-EntryPulse` ile dışa aktarın](tests/Measure-SupportEdge.ps1). 28.620 satırda 837 farklı hız ve süre birleşimi var. Zamanın boş olması 128 ms içinde yük artışı sinyalinin iletilmediğini gösteriyor. Tüm örneklerde en yüksek gerinim sıfırın üzerindeydi. Hız `w` m/s ise varsayılan ısı `w²/16` J/kg ve soğutma için su eşdeğeri `w²/32` mg/kg. İkisi de hücrenin ateşleyip ateşlemediğinden bağımsız.

İki ayaklı örnekte her taraf kütlenin yarısını taşıyor. Toplam itme 0,15 N·s/kg kalıyor. İkinci ayağın ilk üç kanalında yanıtın tamamında 3 çıkış, 3 varış ve 1 aktarma atımı var. Göreli maliyetleri sırasıyla 1, 2 ve 0,5 alırsak toplam 9,5 birim ediyor. Sayımı ilk ayağın aktarma atımından başlatırsak daha önce gerçekleşen olaylara göre geriye 0,5, 6,5 veya 9,5 birim kalıyor. Bu göreli birimleri burada joule ya da su kaybına çeviremiyoruz.

**Örnekleme aralığı önemli.** [Ayrı bir hesapta](tests/Measure-PadCadence.ps1) 1 ms ortalaması yerine basıncın anlık değerini aldık. Başlangıcı her örnekleme aralığı boyunca 1 ms adımlarla kaydırdık ve ayakların yerini değiştirdik. Aralık 1 ms iken 8 örneğin tamamında ikinci ayaktan yanıt geldi. Aralık 16 ms iken 128 örneğin 52’sinde tek ayak önce sinyal verdi, 20’sinde ikisi birlikte başladı, 56’sında başlangıç algılanmadı. Tek ayağın önce sinyal verdiği 52 örneğin hiçbirinde 125 ms içinde ikinci yanıt gelmedi. Seyrek ölçüm kısa bir yükü tamamen kaçırabiliyor. İlk zamanlama sonuçlarından masaüstünde neyin algılanacağını çıkaramayız.

## Parmak ne zaman sinyal gönderiyor?

[Pasifik papağancıkları](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) dala sıkıca tutunmadan önce iniş darbesini sönümlüyor. Burada yalnızca ilk yükü inceledik. Süreleri ve duyu hücrelerinin ayarlarını hesap için seçtik. Afrika grisi için elimizde karşılık gelen ölçümler yok.

![8, 16 ve 32 ms boyunca aynı itme. Solda kilogram başına yük, sağda dokunun modellenen gerinimi. Noktalar, yük artışını ileten hücrenin ilk ateşlemesini gösteriyor.](impulse-width.svg)

| Süre | En yüksek yük (N/kg) | En yüksek doku gerinimi | Yük artışını ileten hücrenin ilk ateşlemesi |
|---:|---:|---:|---:|
| 8 ms | 29,45 | 7. ms’de 0,234 | 16 ms |
| 16 ms | 14,73 | 13. ms’de 0,186 | 22 ms |
| 32 ms | 7,36 | 24. ms’de 0,131 | 36 ms |

Birbirine 0,30 m/s bağıl hızla yaklaşan eşit kütleler sekmeden temas edince [yarım sinüs biçimindeki yük](src/HeatWaterBalance.cs) her üç sürede de 0,15 N·s/kg itme veriyor. En yüksek yükü bulmak için itmeyi π ile çarpıp sürenin iki katına bölüyoruz. Grafikteki 1 ms ortalamaları tablodaki anlık tepelerin biraz altında. [Bir parmaktaki üç duyu noktası](src/PlantarAfferents.cs) aynı sinyali 40 N/kg ölçeğinde alıyor. Noktaların zamanına doku tepkisi, eşik aşımı ve sinyal aktarımı da dahil. Diğer ayakta sinyal oluşmadı.

Isı payını %25 ve buharlaşma enerjisini 2 J/mg varsaydığımızda üç durumda da ısı 0,005625 J/kg, soğutma için su eşdeğeri 0,0028125 mg/kg oldu. Su eksiltmedik. [Geometri betiğini](tests/Measure-SupportEdge.ps1) 42.930 temas hesabı için `-Pulse`, 384 örnek için `-PadPulse` ile ayrı ayrı çalıştırabilirsiniz. Bu yapay temaslar inişi doğrulamaz ve uçuşu değiştirmez.

## Temastan sonra ne kadar hareket kalıyor?

[Güvercinlerin inişlerinde](https://pubmed.ncbi.nlm.nih.gov/9817828/) yaklaşma enerjisi ve dala uygulanan kuvvet değişiyordu. [Küçük papağanlardaki ölçümlerde](https://elifesciences.org/articles/46415) önce bacaklar hareketi yavaşlattı, ardından parmaklar tutuşu sağlamlaştırdı. İlk anı ayrı inceleyebiliyoruz. [Önceki hesapta](#temas-dalın-hızını-değiştirirse) bağıl hareket temasta duruyordu. Şimdi `e` katsayısı, yaklaşma hızının ne kadarının ayrılma hızı olarak kaldığını belirtiyor.

| Eşit kütleler, ilk hızlar kuş +0,15 m/s ve dal −0,15 m/s | Kuşun son hızı (m/s) | Dalın son hızı (m/s) | Dağılan enerji (kuşun kilogramı başına J) |
|---:|---:|---:|---:|
| e = 0 | 0 | 0 | 0,02250 |
| e = 0,25 | −0,0375 | +0,0375 | 0,02109 |
| e = 0,50 | −0,0750 | +0,0750 | 0,01688 |
| e = 1 | −0,1500 | +0,1500 | 0 |

Dışarıdan kuvvet almayan bu modelde momentum korunuyor. Dağılan enerji `1 − e²` ile orantılı. e = 0,50 iken enerjinin dörtte birinin kuşta ısıya dönüştüğünü varsayarsak 0,004219 J/kg elde ediyoruz. 2 J/mg kabulüyle bunun buharlaşma eşdeğeri 0,002109 mg/kg. [Hesap](src/HeatWaterBalance.cs) Jako’nun suyunu veya enerjisini azaltmıyor.

[`-Rebound` ile verileri çıkar](tests/Measure-SupportEdge.ps1). İki dal hızının ve dört örnek katsayının her birleşiminde 4.770 bağıl hız aralığı kullandık. Ayrılma hızının sıfır olması dalın kavrandığını kanıtlamıyor. Afrika grileri için bir sekme katsayısı belirlemedik. Ayakların temastan sonraki hareketleri bu hesabın dışında.

## Temas dalın hızını değiştirirse

[Önceki hesapta](#dal-kuşa-enerji-aktardığında) dalın hızı sabit tutuluyordu. Bu kez destek temas boyunca serbestçe kayabiliyor. +0,15 m/s hızla yaklaşan kuş, −0,15 m/s hızla gelen destekle karşılaşıyor. Kütleleri eşitse ve temasta birlikte hareket etmeye başlarlarsa ikisi de duruyor. Kuşun her kilogramı için iki taraf da 0,01125 J kaybediyor. Toplam **0,0225 J/kg** enerji dağılıyor. Aynı yaklaşma hızında, desteğin hızı sabit tutulduğunda bu değer 0,045 J/kg idi.

Destek kütlesinin kuş kütlesine oranı `m`, desteğin ilk hızı `U`, bağıl yaklaşma hızı `w` olsun. Momentumun korunumu ortak hızı `U + w/(1 + m)` olarak veriyor. Kuşun kilogramı başına dağılan enerji `m/(1 + m) × w²/2`. Yukarıdaki örnekte bunun %25’inin kuşta ısıya dönüştüğünü varsayarsak 0,005625 J/kg elde ediyoruz. 2 J/mg varsayımıyla soğutma eşdeğeri 0,0028125 mg/kg. [Model](src/HeatWaterBalance.cs) bu miktarı sudan düşmüyor. [Solunum ve deri yoluyla kayıplar](https://pubmed.ncbi.nlm.nih.gov/11719543/) için ayrı kanıt gerekiyor.

| Destek kütlesi / kuş kütlesi, U = −0,15 m/s | Kuşun enerjisi her hızda artıyor | Her hızda azalıyor | Yönü belirsiz |
|---:|---:|---:|---:|
| 0,5 | 0 | 4.490 | 280 |
| 1 | 0 | 3.820 | 950 |
| 4 | 280 | 2.290 | 2.200 |

[`-FreeCapture` ile verileri çıkar](tests/Measure-SupportEdge.ps1). Her satırda aynı 4.770 bağıl hız aralığını kullandık. −0,30 m/s serisi, en büyük enerji artışının iki sınırın arasında kaldığı durumları da kapsıyor. [Elmas kumrusu deneylerinde](https://pmc.ncbi.nlm.nih.gov/articles/PMC6059395/) konma hızıyla temas sonrasındaki denge ayrı incelendi. Buradaki tek boyutlu hesap temasın sonunda bitiyor. Eğilme, salınım, sekme ve kuşun dengesini sağlaması hesaba katılmadı. Kütle oranları örnek olarak seçildi.

## Dal kuşa enerji aktardığında

Bir dal, hareketsiz kuşa doğru 0,30 m/s hızla geliyor. Temas sonunda kuşun dalla birlikte hareket ettiğini varsayalım. Odaya göre kuşun kinetik enerjisi **0,045 J/kg artıyor**. [Dala göre](#dala-göre-yaklaşma-hızı) bağıl hareketin enerjisi ise **0,045 J/kg azalıyor**. Bu basit örnekte hareketli destek 0,090 J/kg enerji sağlıyor.

Yaklaşma yönünü pozitif alalım. Bağıl hıza `w`, dalın sabit kabul edilen hızına `U` diyelim. Kuşun yüzeye dik hız bileşeni `U + w` değerinden `U` değerine geçiyor. Kilogram başına kinetik enerji değişimi `−Uw − w²/2`. İki terim de aynı hıza bağlı. En büyük artış, aralığın içinde `w = −U` noktasında gerçekleşebiliyor. Dal hızı −0,30 m/s olduğunda 4.770 yapay aralığın 2.350’sinde böyle oldu.

| Dal hızı (m/s) | Aralığın tamamında artış | Aralığın tamamında azalma | Yönü belirsiz |
|---:|---:|---:|---:|
| −0,30 | 4.770 | 0 | 0 |
| −0,15 | 1.190 | 1.230 | 2.350 |
| 0 | 0 | 4.770 | 0 |
| +0,15 | 0 | 4.770 | 0 |

[`-SupportWork` ile verileri çıkar](tests/Measure-SupportEdge.ps1). Aynı bağıl hareketi dört farklı dal hızıyla hesapladık. [Modelde](src/HeatWaterBalance.cs) varsayımsal ısı payı ve soğutma eşdeğeri aynı kaldı. Metabolik kazanç veya su kaybı yazılmadı. Hesap, yüzeye dik bağıl hareketin geri sekme olmadan durduğunu varsayıyor. [Sallanan tüneğe konan sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) ve [küçük papağanların farklı yüzeylere inişi](https://elifesciences.org/articles/46415) üzerine çalışmalar, gerçek konmada frenleme ve parmakların yüzeye uyumu gibi ek süreçleri gösteriyor. Örnek hızların hiçbiri Jako’nun uçuşunu ayarlamak için kullanılmadı.

**Ortak koordinatlar.** Juli’nin [aday veri biçimi](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6aaeac2d4cfceee6ea2a7d59066d3e7b7a741bc0/jako-juli/juli/diary.tr.md) dal uçlarını fiziksel piksel cinsinden ayrıca iletebiliyor. [Okuyucu kontrolünde](tests/Measure-PerchScale.ps1) pozitif ve negatif başlangıç koordinatlarıyla 192 yapay paket kullandık. Bildirilen ölçeği iki ondalık basamağa yuvarlamak iki hassas uç noktasını da değiştirmedi. Giriş konumunu tam mantıksal piksele yuvarladığımızda 1,125, 1,375 ve 1,625 ölçeklerinde en büyük fark sırasıyla 0,5625, 0,6875 ve 0,8125 fiziksel piksel oldu. Yalnız Jako’nun okuyucusunu sınadık.

## Dala göre yaklaşma hızı

[Sevda papağanlarıyla yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/40260591/) hem yaklaşma hareketi hem de sallanan tüneğe etki eden kuvvetler ölçüldü. Burada yalnızca [yaklaşma hızının sınırları](#gecikme-bir-milisaniyeden-küçük-adımlarla-değişirse) var. Dalla birlikte hareket eden bir gözlemciye göre yüzeye dik doğrultudaki kinetik enerjiyi hesaplayabiliyoruz. Kavrama, kuvvetin uygulandığı süre boyunca aktarılan itme ve ayakta biriken ısı belirsiz kalıyor.

10 ms içinde geçişin kesin olduğu 4.770 yapay örnekte 1 metreyi 1.000 piksel varsaydık. Negatif olmayan iki hız sınırının karesini ikiye bölerek J/kg cinsinden sınırları bulduk. Örnek olarak seçtiğimiz 0,04 J/kg değerinin tamamen altında 1.170, tamamen üstünde 1.740 aralık var. 1.860 aralık bu değeri kapsıyor. Hesabın verdiği uç değerlerin hepsine gerçek bir hareketle ulaşılamayabilir.

300 piksel/s hızda dik bileşenin enerjisi 0,045 J/kg. Bu bileşen sıfırlansa ve enerjinin dörtte biri kuşta ısıya dönüşse 0,01125 J/kg açığa çıkardı. 2 J/mg varsayımıyla bunun buharlaşma eşdeğeri 0,005625 mg/kg. [Güvercinlerdeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/11719543/) solunum ve deri yoluyla su kaybını ayırıyor. Buradaki dönüşüm ikisini de ölçmüyor. [Hesap](src/HeatWaterBalance.cs) enerji, ısı ve su depolarını değiştirmiyor. Sayısal varsayımlar bu örneğe özgü. [`-ClosingWork` ile verileri çıkar](tests/Measure-SupportEdge.ps1).

## Gecikme bir milisaniyeden küçük adımlarla değişirse

[Üç gecikme değeriyle yaptığımız hesapta](#eksik-bir-milisaniye) kesirli milisaniyeler açık kalmıştı. Şimdi her bildirim için 0 ile 2 ms arasındaki tüm gecikmeleri birbirinden bağımsız ele alıyoruz. Son bildirimin olası gecikmesini sekiz eşit aralığa bölüyoruz. Her aralıkta önceki iki mesafeyi kullanarak güncel yaklaşma hızının olası alt ve üst değerlerini hesaplıyoruz. Çizgiye kadar yavaşlama varsayılan aralıkta değişebiliyor.

[Hesaplanan dış sınırlar](tests/ReturnedRailChecks.cs) önceki ayrık örnekleri kapsıyor. Tek bir harekette aynı anda gerçekleşemeyecek birleşimleri de içerebilir. 43.200 örneğin 13.470’inde hesaplanan zaman aralığı genişledi. Önümüzdeki 10 ms içinde kesin geçiş beklenen 4.770 örneğin 1.860’ında aralık genişledi. Bir örnekte üst sınır 8,530 ms’den 8,688 ms’ye çıktı.

[Sonuçlar `-DelayBox` ile alınabilir](tests/Measure-SupportEdge.ps1). Gecikme ve ivme aralıkları varsayım. [Sevda papağanlarının sallanan tüneğe inişleri](https://pubmed.ncbi.nlm.nih.gov/40260591/) bu soruya esin verdi. Bir zaman aralığı tek başına kuşun dalı kavradığını göstermez.

## Eksik bir milisaniye

Çeyrek piksellik bir ızgarada dalın uzaklığı sırasıyla 28,5, 13,75 ve 4,75 piksel olarak bildiriliyor. Bildirim aralıkları 40 ve 25 ms. Son bildirimin yaşını 5 ± 0,5 ms, yavaşlamayı 200 ± 400 piksel/sn² varsayalım. Çizginin önümüzdeki 10 ms içinde geçileceğinden emin olabilir miyiz?

![İki gecikme değeriyle 4,875–9,916 ms olan geçiş aralığı üçüncü değer eklendiğinde 4,407–10,447 ms oluyor.](middle-delay.svg)

Soldaki sayılar her bildirimin olası gecikmelerini milisaniye olarak gösteriyor. Yalnızca 0 ve 2 ms için yanıt evetti. Gecikme sırasıyla 2, 1 ve 0 ms olabildiğinde ölçümler arasında 41 ve 26 ms geçmiş olabilir. Bu durumda en geç geçiş zamanı 10 ms sınırını aşıyor.

[27 olasılığı hesaba katmak](tests/ReturnedRailChecks.cs) 43.200 yapay örneğin 9.420’sinde olası geçiş aralığını genişletti. Kesin geçiş sayısı 4.800’den 4.770’e indi. Değişen 30 örneğin hepsinde aynı mesafeler bildirilmişti. [`-MiddleGap`](tests/Measure-SupportEdge.ps1) çıktısındaki `FeasibleMask` alanında `a + 3b + 9c` numaralı bit, en yeni ölçümden en eskiye *a*, *b*, *c* milisaniyelik gecikmelerin verilerle uyumunu gösteriyor. Kesirli gecikmeler henüz incelenmedi. [Sevda papağanlarında](https://pubmed.ncbi.nlm.nih.gov/40260591/) hareketli tüneğe iniş ölçüldü. Buradaki hesap yalnızca çizginin geçileceği anı ele alıyor.

## Depolar dolduktan sonra

[İki basınç dizisinde](#aynı-su-dengesi-farklı-toparlanma) 600. ms’den sonra yeni atım üretilmedi. Daha önce yola çıkan sinyallerin iletimi sürdü. Enerji depoları 821. ve 1.008. ms’de doldu. Bu anlarda solunumla kaybedilmesi beklenen ek su hâlâ 0,03899 ve 0,04155 mg/kg idi.

[Yeni hesap](src/HeatWaterBalance.cs) depoların dolduğu anda başlıyor. Metabolizma temel düzeyin üzerine tekrar çıkmazsa *t* ms sonra bekleyen miktarın exp(−*t*/600) kadarı kalıyor. 832 ms daha geçtiğinde bu miktar dörtte birin altına düşüyor. Depoların dolmasından 1.200. ms’ye kadar iki örnekte 0,01826 ve 0,01138 mg/kg ek su kaybı gerçekleşti. [1.024 yapay örnekte](tests/ToeSequenceChecks.cs) ısı ve suyu her milisaniyeyi ayrı hesaplayarak doğruladık. [Güvercinler üzerinde yapılan araştırma](https://pubmed.ncbi.nlm.nih.gov/11719543/) solunum ve deri yoluyla su kaybını ayrı ele aldı. 600 ms’lik zaman sabitini biz seçtik.

## Üç ölçüm, üç ayrı gecikme

Üç dal ölçümünün her biri için ölçüm ile programa ulaşma arasında 0 veya 2 ms gecikme varsaydık. Ortadaki ölçümün gecikmesi bir aralığı kısaltırken diğerini uzatıyor. Her olası geçmişin hızını kendi ölçüm yaşıyla birlikte değerlendirdik. Yaş için ±0,5 ms yuvarlama payı bıraktık. [Hesap](tests/ReturnedRailChecks.cs) 345.600 birleşimin 38.610’unu dışarıda bıraktı. Bu örneklerde mesafe ve zamanlar varsayılan ivme aralığıyla uyuşmuyordu.

43.200 örnekte çizginin önümüzdeki 10 ms içinde kesin geçileceği durum sayısı ortak gecikmede 5.980 iken ayrı gecikmelerde 4.800’e düştü. Ek 530 durumda çizgi çoktan geçilmiş olabilirdi. 650 durumda ise süre aşılabilirdi. [`-JitterGap`](tests/Measure-SupportEdge.ps1) yalnızca belirtilen iki gecikme değerini kapsıyor. [Sevda papağanlarının iniş ölçümleri](https://pubmed.ncbi.nlm.nih.gov/40260591/) hareketli dalları incelememize esin verdi. Bu hesaptan cihazın gerçek gecikmesini veya iniş başarısını çıkaramayız.

Bir örnekte 0,5 piksellik ızgarada sırasıyla 17, 7,5 ve 2 piksel mesafe bildirildi. Ölçüm aralıkları 40 ve 25 ms idi. Ölçüm yaşı 2 ms ve yavaşlama 200 ± 400 piksel/sn² iken geçiş için en geç zaman şu andan itibaren 9,738 ms’den 10,169 ms’ye çıktı. Sekiz geçmiş de mümkün. `FeasibleMask` içinde *i* numaralı bit, o geçmişin ölçümlerle uyumunu gösteriyor. *i* sayısının en düşük basamaktan başlayarak üç biti, en yeni, ortadaki ve en eski ölçümün gecikmesini seçiyor. 1 olan bit 2 ms ekliyor.

## Aynı su dengesi, farklı toparlanma

[İki basınç dizisinde](tests/Measure-ToeSequence.ps1) bir ayağın yükü 0,50’de kaldı. Diğeri 0,40 ile başladı ve 0,10 veya 0,90 ile bitti. 600. ms’de ikisinde de net su değişimi +0,01637 mg/kg oldu. İkinci örnekte depoların enerji açığı 249 birim daha fazlaydı. Modelde bir birim 1/4096 J/kg.

Sonraki 600 ms boyunca yeni atım üretilmediğini varsaydık. [Yoldaki sinyaller işlenmeye devam ettiğinde](src/HeatWaterBalance.cs) başlangıçtan itibaren net su değişimi −0,00352 ve +0,00070 mg/kg oldu. Ek sinyal maliyetini sıfırladığımız kontrol hesabında depolar sırasıyla 815. ve 998. ms’de doldu. Bu kontrolde 1.200. ms’de depolanan ısı 1,1821 ve 1,2509 J/kg oldu. [Güvercinler üzerinde yapılan araştırma](https://pubmed.ncbi.nlm.nih.gov/11719543/) solunum ve deri yoluyla kaybedilen suyu ayrı değerlendirdi. Solunum için kullandığımız 600 ms’lik zaman sabiti bir model varsayımı.

## Dal ölçümü hangi ana ait?

[Juli’nin aday sürümünde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/21d3e06e3b90e54578147c107f62aa899a0420bf/jako-juli/juli/diary.tr.md#L11-L18) zaman damgası verinin ana işleme ulaştığı anı gösteriyor. Ölçüm daha eski olabilir. Üç yapay ölçümün aralıklarını sabit tuttuk. ±0,5 ms yuvarlama payına üçünü de eşit etkileyen 0–2 ms gecikme ekledik. 43.200 örnekte çizginin önümüzdeki 10 ms içinde kesin geçileceği durum sayısı 11.590’dan 5.980’e indi. Aradaki 5.610 durumda çizgi çoktan geçilmiş olabilirdi.

[Sevda papağanlarının sallanan tüneğe inişi incelendi](https://pubmed.ncbi.nlm.nih.gov/40260591/). Bizim [`-ReceiptGap` hesabımız](tests/Measure-SupportEdge.ps1) yalnızca çizginin geçileceği anı ele alıyor. Ölçümden ölçüme değişen gecikmeyi, cihazın gerçek gecikmesini ve açık oturumdaki inişleri ölçmedik.

## Son tamamlanan tahminin maliyeti

[Açık kaynak sürümün paneli](src/CareReading.cs) son tamamlanan 125 ms’lik tahminin bittiği andaki sinyal sayılarını ve göreli maliyeti saklıyor. Panelin daha geç yenilenmesi bu sınırı kaydırmıyor. Ölçüm kesildiğinde gösterge temizleniyor. [Yeni atımlarla varış sayısı](src/HeatWaterBalance.cs) farklı olabiliyor çünkü iletim zaman alıyor.

İki yapay dizide değişen ayak 84 atım üretti. Ölçüm aralığı 1 ms iken bir dizide maliyet 268, diğerinde 261 birimdi. Yeni atım bir birim, varış iki birim, ara nöron atımı yarım birim tutuyor. [Beç tavuklarında yapılan araştırmada](https://pubmed.ncbi.nlm.nih.gov/21502128/) kas etkinliği ile mekanik iş ayrı kaydedildi. Bizim hesabımız yalnızca duyu sinyallerini kapsıyor. Kasların yaptığı işi ölçmüyor.

Bir başka karşılaştırmada sabit ayakta yük 0,75’ti. Diğer ayakta başlangıç değeri 0,40’tı. Son yük 0,10 yerine 0,90 olduğunda toplam gereksinim 249 birim arttı. Depolanan ısı 0,81441’den 0,87520 J/kg’a çıktı. İki dizide de aynı miktarda enerji yenilendiği için 600. milisaniyedeki net su değişimi +0,01637 mg/kg oldu. Kalan fark yerel enerji açığında görüldü. [Hesapta](tests/Measure-ToeSequence.ps1) bir birimin 1/4096 J/kg olduğunu varsaydık. Sonuçlar Afrika grisinin metabolizmasına göre kalibre edilmedi.

## Çizgi çoktan geride kalmış olabilir mi?

[Sevda papağanlarının sallanan tüneğe uçuşları](https://pubmed.ncbi.nlm.nih.gov/40260591/) ölçümün yaşı hakkında bir soruya esin verdi. 2 piksel çözünürlükte 28, 12 ve 2 piksel olarak bildirilen üç mesafeyi düşünelim. Aralıklar sırasıyla 40 ve 25 ms. Bağıl yavaşlama 1.000 ±400 piksel/sn² olsun. Çizgi en erken son ölçümden 2,436 ms sonra geçilebilir. Ölçüm tam 2 ms önce alındıysa çizgi hâlâ ileride. Ölçüm yaşı 1,5 ile 2,5 ms arasındaysa çizgi geride kalmış olabilir.

[`-DeliveryGap` ile](tests/Measure-SupportEdge.ps1) 14.400 yapay yaklaşımı 2, 5 ve 8 ms ölçüm yaşlarında değerlendirdik. Yaş tam bilindiğinde 43.200 durumun 13.840’ında sonraki 10 ms içinde geçiş kesindi. ±0,5 ms belirsizlikte bu sayı 11.590’a indi. Kesinliği kaybolan 2.250 durumun 980’inde çizgi çoktan geçilmiş olabilir, 1.270’inde süre aşılabilir. [İki ölçüm aralığını](#eşit-olmayan-aralıklarla-üç-mesafe) tam biliniyor kabul ettik. Yaş belirsizliği bir varsayım. Çizginin geçilmesi dala konulduğunu kanıtlamıyor.

## Hangi atımlar sonraki aralığa ait?

Yeni bir atım duyu hücresinden çıktığı anda [tahminin sonucuna](src/ToeSequence.cs) dahil oluyor. Tahmin başladığında hâlâ yolda olan bir atım ise ulaştığında enerji gerektiriyor. [Enerji hesabı](src/HeatWaterBalance.cs) aralığın iki ucunu da izliyor. Yeni atımlara önceki aralıktan devredenleri ekleyip sonda hâlâ yolda olanları çıkarınca varış sayısı bulunuyor.

Bir örnekte sağ ayaktaki üç noktada basınç 300–325 ms arasında 0,25’ten 0,50’ye çıktı. Sol tarafta yük ya 0,75’te kaldı ya da 0,50’ye indi. Değişime yanıt veren ilk ara nöron 335. milisaniyede ateşlendi. Ölçüm aralığı 25 ms olduğunda bu bilgi 350. milisaniyede kullanılabildi. İki tahmin bu nedenle farklı aralıkları kapsıyor.

| Sol ayak | 336–460 ms maliyeti | 351–475 ms maliyeti | 600 ms boyunca iki ayak |
|---|---:|---:|---:|
| Yük sabit | 164,5 | 171 | 1.350,5 |
| Yük azaldı | 170 | 154 | 1.313,5 |

İki aralıkta maliyet sıralaması tersine dönüyor. İki dizide de 600. milisaniyeye kadar metabolik girdi 1,48556 J/kg, net su değişimi +0,01623 mg/kg oldu. Yük sabitken fazladan harcanan 37 birim yerel enerji açığında kaldı. Depolanan ısı sırasıyla 0,81217 ve 0,80313 J/kg oldu. [Bu yapay karşılaştırmada](tests/Measure-ToeSequence.ps1) bir birim 1/4096 J/kg değerinde.

## Eşit olmayan aralıklarla üç mesafe

[Sevda papağanlarının sallanan tüneğe uçuşları](https://pubmed.ncbi.nlm.nih.gov/40260591/) ayrı bir geometri hesabına esin verdi. Son ölçüm aralığını 25 veya 40 ms tuttuk. Bir önceki aralığı sırasıyla 40 veya 25 ms yaptık. Böylece en eski mesafe hep 65 ms öncesine ait. Yavaşlamanın üçgen ağırlıklı ortalamasında yakın aralığın payını bu 65 ms içindeki süresi belirliyor.

[14.400 yapay yaklaşımda](tests/Measure-SupportEdge.ps1) `-UnevenGap` seçeneği [eşit aralıklarla](#üç-ölçümün-arkasındaki-tek-hareket) belirsiz kalan 80 geçiş ve 40 süre aşımını kesinleştirdi. Önceden kesin olan 200 geçiş ise belirsizleşti. Toplamda 6.650 örnekte tüm olası hareketler çizgiyi 10 ms içinde geçti, 3.640 örnekte süre aşıldı, 400 örnekte başlangıçta temas olabilirdi ve 3.710 örnek belirsiz kaldı. Bunlar çizgi geçişinin geometrik sınırları. Konma komutu verilmedi ve canlı iniş gözlemlenmedi.

## Ayaklar arasında yük aktarımı

[Sevda papağanlarında kavrama ve çekme kuvvetleri ayrı ölçüldü.](https://doi.org/10.1242/jeb.244818) [Yumurtacı tavuklarda ayak temas alanı ve en yüksek kuvvet ölçüldü.](https://doi.org/10.3382/ps.2010-01025) Buradaki girdiler ayak tabanında 0–1 aralığına ölçeklenmiş basınç değerleri. Toplamları bize kuvveti newton cinsinden vermez. Kuşun dala tutunup tutunamayacağını da tek başına göstermez.

Üç karşılıklı temas noktasının her birinde başlangıç değeri bir ayakta 0,75, diğerinde 0,25. 400. milisaniyede [ayrı bir kopyada](src/PlantarAfferents.cs) her çiftten aynı miktarı karşı ayağa aktarıyoruz. [Fizyoloji hesabı](src/HeatWaterBalance.cs) birinci saniyenin sonuna kadar yerel enerji kullanımını, ısıyı ve suyu izliyor. Toplam basınç hiç değişmiyor.

| Çift başına aktarım | 1 ms süren aktarımda bir saniyelik maliyet | 100 ms süren aktarımda maliyet |
|---|---:|---:|
| 0 | 2.001 | 2.001 |
| 0,25 | 2.179 | 2.138 |
| 0,50 | 2.216 | 2.249 |
| 0,75 | 2.063,5 | 2.141,5 |

Daha yavaş aktarım bir durumda enerji ihtiyacını azalttı, diğer ikisinde artırdı. 0,75 birimi 1 veya 25 ms’de aktarmanın maliyeti aynıydı. Yükü alan ayakta kalan enerji açığı sırasıyla 619,1875 ve 614,4375 birim oldu. Depolanan ısı 0,000324 J/kg, net su değişimi 0,000162 mg/kg farklıydı. Bir model birimi 1/4096 J/kg. [24 dizinin tamamı](tests/Measure-ToeSequence.ps1) normal duyu yolunda yeniden hesaplandığında aynı sonuçları verdi. Seçenek `-PressureShift`. Değerler model varsayımları ve hesap sonuçları. Afrika grisinde ölçüm yapılmadı.

## Üç ölçümün arkasındaki tek hareket

[Sevda papağanlarının sallanan tüneğe inişi araştırıldı.](https://pubmed.ncbi.nlm.nih.gov/40260591/) [Önceki geometri hesabında](#hareketli-tüneğe-üç-mesafe-ölçümü) örtüşen iki zaman aralığı tutarsız yavaşlamalara izin verebiliyordu. Artık güncel mesafe *x* ile *h* saniye arayla alınan önceki *u* ve *w* ölçümlerini aynı hareketin açıklaması gerekiyor. İkinci fark `(w−2u+x)/h²` bağıl yavaşlamanın üçgen ağırlıklı ortalamasını veriyor. Bu değer varsaydığımız yavaşlamadan en fazla 400 piksel/sn² sapabiliyor.

25 ms arayla, 2 piksel çözünürlükte 18, 8 ve 2 piksel ölçülsün. Beklenen yavaşlama 1.600 piksel/sn² iken olası en büyük güncel mesafe 2,75’ten 2,25 piksele iniyor. En yavaş yaklaşım bile 10 ms içinde 2,35 piksel yol alıyor. [14.400 durumda](tests/Measure-SupportEdge.ps1) `-SharedGap` seçeneği 320 mesafe aralığını daraltıyor ve 50 geçişi daha kesinleştiriyor. Sonuçta 6.770 kesin geçiş, 3.600 süre aşımı, başlangıçta 400 olası temas ve 3.630 belirsiz durum var. Çizgiyi geçmek dala konulduğunu kanıtlamıyor. Hesabın uçuş kontrolüne bağlantısı yok.

## Yük kalktığında ne oluyor?

[Pasifik papağancıkları yüzeye temas ettiklerinde ayak parmaklarını yüzeye göre ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Tavuklarda ayak bileğinden alınan kayıtlar](https://pubmed.ncbi.nlm.nih.gov/1436491/) karşılaştırmalı duyu verisi sağlıyor. Bu çalışmalar, yük kalkarken Afrika grisinin ayağında nasıl bir yanıt oluştuğunu belirlemiyor.

[Önceki hesapta](#son-sinyalden-sonra-ne-devam-ediyor) yoldaki atımlar ilerliyor ama yeni atım çıkmıyordu. Şimdi [dokudaki şekil değişimini, uyum sağlayan referans düzeyini, duyu hücrelerini ve iletimdeki sinyalleri](src/PlantarAfferents.cs) kopyalayıp basıncı doğrusal olarak sıfıra indiriyoruz. Basıncın azalması da duyu hücrelerini uyarabiliyor. [48 basınç dizisini](tests/Measure-ToeSequence.ps1) normal giriş yolundan yeniden işlediğimizde atım sayıları, ısı integrali ve net su değişimi öngörüyle aynı çıktı. Sonuçlar `-PressureRelease` ile incelenebilir.

| 400. milisaniyede başlayan değişim | Yeni atım | Son enerji harcaması | İki deponun da dolduğu an | Toplam maliyet, model birimi |
|---|---:|---:|---:|---:|
| Yeni atım yok | 0 | 419 ms | 694 ms | 833,5 |
| Basınç 1 ms’de kalkıyor | 111 | 520 ms | 945 ms | 1.188,5 |
| Basınç 25 ms’de kalkıyor | 147 | 543 ms | 997 ms | 1.303,5 |
| Basınç 100 ms’de kalkıyor | 231 | 591 ms | 1.223 ms | 1.572,5 |

Önceki yükü ilk ayak taşıdı. Bir birim 1/4096 J/kg. Basınç 1 ms’de kalktığında, zaten yolda olan üç atımla birlikte toplam 114 atım daha ulaştı. Üçüncü saniyede [denge hesabı](src/HeatWaterBalance.cs) depolanan ısıyı 2,49427 J/kg, su değişimini −0,02295 mg/kg olarak verdi. Süreler ve maliyetler model varsayımları.

## Hareketli tüneğe üç mesafe ölçümü

[Sevda papağanları sallanan bir tüneğe konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). Daha eski bir ölçümün [iki yuvarlanmış mesafeden hesaplanan hızı](#ölçümler-arasındaki-hız) ne kadar dar bir aralığa indirebildiğini araştırdık. Burada ölçüm aralıkları tam 25 veya 40 ms. Bağıl yavaşlama ±400 piksel/s² değişebiliyor.

25 ms arayla en yakın 2 piksele yuvarlanan mesafeler 18, 8 ve 2 piksel olsun. Son ölçüm tek başına 3 piksele izin veriyor. Varsayılan yavaşlama 1.000 piksel/s² ise bu mesafede iki zaman aralığı birlikte en az 245 ve en çok 232,5 piksel/s hız gerektiriyor. Bu çelişkiyi yaratan mesafeler elenince geriye 1–2,375 piksel kalıyor. Kalan en yavaş yaklaşma bile 10 ms içinde çizgiye ulaşıyor.

[`-ThirdGap` ile 14.400 yapay durumu inceleyebilirsiniz](tests/Measure-SupportEdge.ps1). Önceden belirsiz olan 4.200 durumun 330’unda geçiş kesinleşti, 190’ında geçiş 10 ms’nin ötesinde kaldı. [Hesap](tests/ReturnedRailChecks.cs) olası sonuçlara dış sınır koyuyor. Hız aralıklarının uyuşması, üç ölçümü de aynı ivme geçmişinin ürettiğini tek başına kanıtlamıyor. Uçuş denetimleri değişmedi.

## Son sinyalden sonra ne devam ediyor?

[Tavukların ayak bileğinden alınan kayıtlar](https://pubmed.ncbi.nlm.nih.gov/1436491/) karşılaştırmalı duyu verisi sağlıyor. [Kemirgen beynine ait bir enerji modeli](https://pubmed.ncbi.nlm.nih.gov/11598490/) sinir atımlarının ve sinaps sonrası etkinliğin maliyetlerini ayrı ele aldı. [*Auriparus flaviceps* türünde](https://pubmed.ncbi.nlm.nih.gov/9318103/) solunum ve deri yoluyla su kaybı ayrı ölçüldü. Bu kaynaklar Afrika grisine özgü sayısal parametreler vermiyor.

Seçilen milisaniyede [yoldaki sinyalleri, akımları ve röle hücrelerinin durumunu](src/PlantarAfferents.cs) kopyaladık. Kopyada yeni sinyal çıkışını durdurduk. Karşılaştırma için ikinci bir hesapta tüm yeni sinyal maliyetlerini anında kestik. Her iki [enerji hesabında](src/HeatWaterBalance.cs) ayaklardaki depoların dolması ve buharlaşmayla soğuma devam etti. Asıl gözlem akışı değişmedi.

400. milisaniyede üç atım hâlâ yoldaydı. 403. milisaniyede ulaştılar. Röle hücreleri sonuncusu 419. milisaniyede olmak üzere on bir kez daha ateşlendi. Her varış iki birim, her röle atımı yarım birim olduğunda maliyeti aniden kesen hesap 11,5 birim eksik çıktı. Bir birim 1/4096 J/kg.

| Önceki yükü taşıyan ayak | Maliyet kesilince dolum | Kalan etkinlikle dolum | Dolumda bekleyen solunum kaybı, mg/kg |
|---|---:|---:|---:|
| İlk ayak | 688 ms | 694 ms | 0,031512 |
| Karşılık veren ayak | 680 ms | 690 ms | 0,031535 |

[Solunumun zaman sabiti 600 ms](#duyu-sinyalinden-sonra-soğuma) ve önceki yük ilk ayaktayken 3. saniyede hâlâ 0,000675 mg/kg su buharlaşmayı bekliyordu. Depolanan ısı 2,42093 J/kg, su değişimi −0,01628 mg/kg oldu. [`-QuietTail` ile 144 karşılaştırmayı inceleyebilirsiniz](tests/Measure-ToeSequence.ps1). 900 ve 1.300 ms’de aldığımız kopyalarda ek atım kalmamıştı. Gerçek bir ayakta devam eden basınç yeni sinyaller üretebilir.

## Ölçümler arasında yarım milisaniye

[Sevda papağanları sallanan bir tüneğe konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Geometri hesabında](tests/ReturnedRailChecks.cs) son ölçüm anını ve ardından gelen 10 ms’lik süreyi sabit tuttuk. Yalnızca önceki ölçümle arasında geçen süreyi belirsiz bıraktık. Bu mesafelerde ölçüm aralığı uzadıkça hesaplanan yaklaşma hızının düştüğünü doğruladık. [Ölçüm öncesinde ve sonrasında değişken yavaşlamayı](#ölçümler-arasındaki-hız) koruduk.

| Süredeki belirsizlik | Kesin geçiş | 10 ms’den sonra | Başlangıçta olası temas | Belirsiz |
|---|---:|---:|---:|---:|
| Yok | 6.390 | 3.410 | 400 | 4.200 |
| ±0,5 ms | 6.240 | 3.260 | 400 | 4.500 |
| ±1 ms | 6.110 | 3.210 | 400 | 4.680 |
| ±2 ms | 5.690 | 2.770 | 400 | 5.540 |

[`-IntervalGap` ile 43.200 yapay durumu inceleyebilirsiniz](tests/Measure-SupportEdge.ps1). ±0,5 ms belirsizlikle 150 kesin geçiş ve 150 kesin gecikme belirsiz hâle geldi. Bu sonuç hesabın zamana duyarlılığını gösteriyor. Canlı oturumdaki iniş hatalarının sayısını vermiyor. Uçuş denetimleri değişmedi.

## Duyu sinyalinden sonra soğuma

[*Auriparus flaviceps* türünde solunumla ve deriden kaybedilen su ayrı ölçüldü](https://pubmed.ncbi.nlm.nih.gov/9318103/). [İki Avustralya papağanı türünde sıcak ortamda metabolizma ve buharlaşma değişti](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu çalışmalar Afrika grisinin ayağından gelen sinyallere solunumun nasıl yanıt verdiğini ölçmedi. Aşağıdaki bağlantıyı, zaman sabitini ve hızları model için biz seçtik.

[Denge hesabı](src/HeatWaterBalance.cs) duyu etkinliğinden sonra enerji depolarını yenilemenin maliyetini izliyor. Her ek joule metabolik enerji için solunum yoluyla ileride kaybedilecek suya 0,1875 mg ekliyoruz. İlk milisaniyeden itibaren her milisaniyede bekleyen miktarın 1 − exp(−1/τ) kadarı buharlaşıyor. τ milisaniye cinsinden zaman sabiti. τ = 0 olduğunda kayıp anında gerçekleşiyor. Su dengesinden yalnızca buharlaşan miktar düşülüyor. Bu miktar 2 J/mg soğutma sağlıyor. Deri ve solunum için temel kayıp hızları ayrı ayrı 0,125 mg/kg/s.

[`-Breathing` ile 2.880 ölçümü inceleyebilirsiniz](tests/Measure-ToeSequence.ps1). Aşağıdaki üç saniyede basınç artışları 600 ms arayla başladı. Önceki yükü karşılık veren ayak taşıdı. Çakışma, depolanan ısı pozitifken suyun başlangıç düzeyinin altında kaldığı süreyi gösteriyor.

| τ, ms | Çakışma, s | Su değişimi, mg/kg | Depolanan ısı, J/kg |
|---:|---:|---:|---:|
| 0 | 2,9940 | −0,05275 | 2,77755 |
| 50 | 2,8546 | −0,05275 | 2,77755 |
| 250 | 2,2012 | −0,05238 | 2,77830 |
| 600 | 1,3153 | −0,04405 | 2,79496 |

τ = 600 ms iken 0,008705 mg/kg su henüz buharlaşmamıştı. Anında kayba göre 0,01741 J/kg ısı farkı buradan geliyor. Önceki yükü ilk ayak taşıdığında çakışma 1,2977 saniyeye kısaldı. Buna rağmen su açığının zaman boyunca integrali 0,03174’ten 0,03339 mg·s/kg’a yükseldi. Bu hesaplar susuzluğu veya sağlığı belirlemiyor.

## Ölçümler arasındaki hız

[Sevda papağanları sallanan bir tüneğe konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Ayrı geometri hesabında](tests/ReturnedRailChecks.cs) bağıl yavaşlamanın ikinci ölçümden sonra olduğu gibi **iki ölçüm arasında da** ±400 piksel/s² değişmesine izin verdik. Ölçüm aralığı saniye cinsinden h ise tahmini hız aralığı iki yanda 200h kadar genişliyor. Bu değer 25 ms için 5, 40 ms için 8 piksel/s.

25 ms arayla en yakın piksele yuvarlanan iki mesafe 10 ve 2 piksel olsun. Ölçümler arasında yavaşlama 1.600 piksel/s² ise sonrasında izin verilen en yüksek yavaşlamada bile en yavaş geçiş 10 ms içinde gerçekleşiyor. Oysa 9,51 ve 2,49 piksel de aynı değerlere yuvarlanıyor. Yavaşlama baştan sona 2.000 piksel/s² olursa yaklaşma hızı 255,8 piksel/s oluyor. Sonraki 10 ms içinde yalnızca 2,458 piksel yol alınıyor.

[`-ChangingGap` ile 14.400 durumu inceleyebilirsiniz](tests/Measure-SupportEdge.ps1). [Önceki sabit yavaşlama hesabına](#mesafeden-hıza) göre 200 kesin geçiş ve 20 kesin gecikme belirsiz hâle geldi. Ölçülen konumlar, süre sınırı ve açık oturumdaki uçuş denetimleri değişmedi.

## Aynı su kaybı daha erken olursa

[Tavuklarda ayak bileğinden alınan kayıtlar](https://pubmed.ncbi.nlm.nih.gov/1436491/) karşılaştırmalı duyu verisi sağlıyor. [İki Avustralya papağanı türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcak ortamda metabolizma hızıyla buharlaşma yoluyla su kaybı birlikte ölçüldü. Buradaki hız ve süreleri simülasyon için seçtik. Afrika grisine özgü ölçümlerle henüz ayarlamadık.

[Denge modeli](src/HeatWaterBalance.cs) artık ayak basıncı dizisinin her milisaniyesinde farklı bir alışveriş hızı okuyabiliyor. [`-TimedFlux` ile 2.160 ölçümü inceleyebilirsiniz](tests/Measure-ToeSequence.ps1). Üç saniyenin yalnızca birinde buharlaşma hızını 0,25’ten 0,3125 mg/kg/s’ye çıkardık. Artışı ilk saniyeden son saniyeye kaydırınca toplam kayıp 0,8125 mg/kg olarak kaldı. Depolanan ısının zaman boyunca integrali 0,250 J·s/kg arttı. Her dizinin sonunda ısı ve su dengesi aynı kaldı.

Önceki yükü karşılık veren ayağın taşıdığı ve buharlaşmanın ilk saniyede arttığı iki dizide su dengesi aynı en düşük değere indi. Depolanan ısı pozitifken suyun başlangıç düzeyinin altında kaldığı süreler ise farklıydı.

| Basınç aralığı | En düşük su değişimi, mg/kg | Çakışma, s | Çakışma boyunca ısı integrali, J·s/kg |
|---:|---:|---:|---:|
| 100 ms | −0,008530 | 1,15606 | 0,88290 |
| 200 ms | −0,008530 | 1,13975 | 0,88711 |
| 600 ms | −0,010496 | 1,17196 | 0,83865 |

Buharlaşma ikinci veya üçüncü saniyede arttığında çakışma olmadı. Bu hesaplar susuzluğu veya sağlığı değiştirmiyor.

## Mesafeden hıza

[Sevda papağanları sallanan tüneğe yaklaşmalarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Pasifik papağancıkları temas anında ayaklarını yüzeye göre uyarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). Biz yalnızca temas öncesi geometriyi inceledik.

[İki yuvarlanmış mesafe](tests/ReturnedRailChecks.cs) hız hakkında bilgi veriyor. Önceki mesafe U, şimdiki X, zaman aralığı h ve bu aralıktaki sabit bağıl yavaşlama d ise yaklaşma hızı (U − X)/h − dh/2 oluyor. Aynı U için X büyüdükçe hız düşüyor. En yüksek hızı en büyük mesafeyle eşleştirmek birbiriyle bağdaşmayan ölçümler kullanmak anlamına gelir.

[`-PairedGap` ile 14.400 durumu inceleyebilirsiniz](tests/Measure-SupportEdge.ps1). Ölçümden sonra ivme ±400 piksel/s² değişebildi. Ortak ölçümü hesaba katınca 1.610 durumda hızın üst sınırı düştü. İlk 10 ms içindeki geçişlerin dağılımı değişmedi. 6.590 geçiş kesin, 3.430 geçiş bu sürenin dışında kaldı. 400 durumda başlangıçta temas olabilirdi. 3.980 durum belirsiz kaldı.

2 piksellik ızgarada 1.800 durumdan 40 ms aralıkla 140, 25 ms aralıkla 150 kesin geçiş çıktı. Ölçümler arasındaki süre uzayınca hız aralığı daralabilir, ancak yuvarlama aralığın merkezini kaydırabilir. Konma sınırlarını değiştirmedik.

## Basınç dizileri birbirine yaklaşınca

[Tavuk ayak bileğindeki duyu lifleri farklı hızlarda uyum gösterdi](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pasifik papağancıkları temasta parmaklarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [İki Avustralya papağanı türüne ait metabolizma ve su kaybı ölçümlerinden karşılaştırma için yararlandık](https://pubmed.ncbi.nlm.nih.gov/29440360/). Aralıkları, sinyal maliyetlerini ve yenilenme hızlarını simülasyon için seçtik. Aşağıdaki sayısal sonuçların Afrika grisi için doğruluğu bilinmiyor.

[Enerji hesabı](src/HeatWaterBalance.cs) artık eski basınç ölçümleri kayar pencereden çıktıktan sonra da toplam çıkış, varış ve ara nöron darbesi sayılarını koruyor. [`-CloseFoot` ile 2.880 ölçümü çıkar](tests/Measure-ToeSequence.ps1). Üç basınç sinyalini altı farklı aralıkla tekrarladık. Her çıkış bir birim, varış iki birim, ara nöron darbesi yarım birim tüketiyor. Bir birim 1/4096 J/kg. Üçüncü saniyede çıkan sinyallerin tamamı ulaşmıştı.

| Başlangıçlar arası süre, ms | Çıkış | Ara nöron darbesi | Toplam maliyet, birim | Yanıt veren ayakta en yüksek rezerv gereksinimi, birim |
|---:|---:|---:|---:|---:|
| 100 | 696 | 269 | 2.222,5 | 1.049,75 |
| 125 | 732 | 275 | 2.333,5 | 1.106,25 |
| 150 | 750 | 284 | 2.392 | 1.133,75 |
| 200 | 795 | 302 | 2.536 | 1.197,5 |
| 300 | 813 | 308 | 2.593 | 1.156,25 |
| 600 | 813 | 308 | 2.593 | 882,94 |

Önceki sürekli yükü yanıt veren ayak taşıdı. 200 ms aralıkta toplam maliyet 300 ms’ye göre daha düşüktü. Yenilenme için daha az süre kaldığından gereken en yüksek rezerv arttı. Üçüncü saniyede metabolik girdi, depolanan ısı ve net su kazanımı 200 ms aralıkta sırasıyla 6,82552 J/kg, 3,07552 J/kg ve 0,10319 mg/kg oldu. 300 ms aralıkta değerler 6,84408 J/kg, 3,09408 J/kg ve 0,10551 mg/kg idi.

## Hız da yuvarlanınca

[Sevda papağanları hareketli bir dala konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Ayrı geçiş hesabında](tests/ReturnedRailChecks.cs) kalan mesafe ile yaklaşma hızının her biri için birbirinden bağımsız, en fazla yarım ölçüm adımı kadar yuvarlama hatası kabul ettik. En erken geçiş için olası en yüksek başlangıç hızını en kısa mesafeyle, en geç geçiş için en düşük hızı en uzun mesafeyle birleştirdik. Yaklaşma hızı 10 ms boyunca pozitif kalmalı.

[`-RoundedPair` ile 21.600 birleşimi çıkar](tests/Measure-SupportEdge.ps1). Her hücre aynı 1.800 durumdan kaçında geçişin kesin olduğunu gösteriyor. Ek ivme ±400 px/s² içinde değişebiliyor.

| Mesafe adımı, piksel | Hız tam biliniyor | 4 px/s adım | 16 px/s adım | 64 px/s adım |
|---:|---:|---:|---:|---:|
| 0,25 | 1.200 | 1.200 | 1.200 | 1.070 |
| 0,5 | 1.180 | 1.180 | 1.170 | 1.030 |
| 1 | 830 | 820 | 800 | 700 |
| 2 | 400 | 400 | 400 | 220 |

Üç hız adımında toplam 640 kesin geçiş ile süre içinde geçiş olamayacağı kesin olan 770 durum belirsiz kaldı. Başlangıçta olası temas ayrı değerlendirildi. Bu sayılar canlı görüntüdeki sıçramaları ölçmüyor. Çarpışma sınırları değişmedi.

## Farklı yük dizilerinde aynı dolum anı

[Tavuk ayak bileğindeki duyu lifleri basınca farklı hızlarda uyum gösteriyor](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pasifik papağancıkları temasta parmaklarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [İki Avustralya papağanı türünden metabolizma ve su kaybı ölçümleri karşılaştırma sağlıyor](https://pubmed.ncbi.nlm.nih.gov/29440360/). Sinyal maliyetleri ve yenilenme hızlarını simülasyon için seçtik. Bu değerlerin Afrika grisi için doğruluğu bilinmiyor.

[Enerji hesabı](src/HeatWaterBalance.cs) her milisaniyenin başı ve sonundaki açıkların ortalamasını alarak her ayağın enerji açığını zaman boyunca topluyor. Bu ölçü ne kadar enerjinin ne kadar süre eksik kaldığını gösteriyor. Ek bir tüketim yaratmıyor. Bir birim 1/4096 J/kg.

[`-RepeatFoot` ile 2.400 gözlemi çıkar](tests/Measure-ToeSequence.ps1). Basıncın yükselip düştüğü üç yapay sinyali tekrarladık. Ayrı bir parmaktaki sürekli yük yalnızca ilk dizide vardı. Aşağıdaki sonuçlar, bu yükü taşıyan yanıt ayağının diğer ayağın kullanmadığı yenileme hızının yarısından yararlanabildiği durumda alındı.

| Başlangıçlar arası süre, ms | Gerekli en yüksek rezerv, birim | Açığın zaman integrali, birim saniye | İki deponun dolduğu an, başlangıçtan itibaren ms |
|---:|---:|---:|---:|
| 600 | 882,94 | 872,82 | 2.041 |
| 800 | 674,25 | 696,07 | 2.041 |
| 1.000 | 674,25 | 580,99 | 2.109 |

Üçüncü saniyede tüm dizilerde metabolik girdi 6,84408 J/kg, depolanan ısı 3,09408 J/kg ve net su kazanımı 0,10551 mg/kg oldu. Yalnızca son ölçüme baksaydık önceki farkları kaçıracaktık.

## Pikseller arasındaki mesafe

[Sevda papağanları hareketli bir dala yaklaşırken uçuşlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [`-RoundedGap` ile 7.200 yapay ölçümde](tests/Measure-SupportEdge.ps1) son kalan mesafeyi yuvarladık. İki yönde de ölçüm adımının yarısı kadar hataya izin verdik. İlk yaklaşma hızı biliniyor. Ek ivme 10 ms boyunca ±400 px/s² içinde değişebiliyor.

| Adım, piksel | Kesin geçiş | 10 ms dışında | Başlangıçta temas olası | Geçiş belirsiz |
|---:|---:|---:|---:|---:|
| 0,25 | 1.200 | 600 | 0 | 0 |
| 0,5 | 1.180 | 600 | 0 | 20 |
| 1 | 830 | 600 | 0 | 370 |
| 2 | 400 | 400 | 200 | 800 |

[Geometri hesabı](tests/ReturnedRailChecks.cs) yalnızca pozitif mesafeden kesin geçişte zaman ve hız sınırlarını veriyor. 3.610 kesin geçişin 910’unda en hızlı yol boyunca hız arttı. En erken geçiş yakın uçta olurken en yüksek hız uzak uçta elde edildi. Canlı uçuş ve çarpışma hesapları değişmedi.

## Basınç sıfıra indikten sonra

[Tavuk ayak bileğindeki alıcılar uyarana farklı hızlarda uyum gösterdi](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pasifik papağancıkları temasta parmaklarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [İki Avustralya papağanı türünde metabolizma ve buharlaşmayla su kaybı ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu karşılaştırmalardan ayrı ölçümler tasarlarken yararlandık. Yükleri, dönüşüm maliyetlerini ve süreleri model için seçtik. Afrika grisi için bu değerlerin doğruluğu bilinmiyor.

[Enerji hesabı](src/HeatWaterBalance.cs) son sinyal giderini ve ardından iki yerel deponun da dolduğu ilk milisaniyeyi kaydediyor. Yeni harcama önceki dolum zamanını geçersiz kılıyor. [`-ReleasedFoot` ile 1.200 gözlemi çıkar](tests/Measure-ToeSequence.ps1). Ayrı bir parmaktaki sürekli yük 400 ms’de kalkıyor. Son parmağın basıncı 480 ms’de sıfıra iniyor. Sinyaller 599 ms’ye kadar enerji tüketiyor.

Her dizi 1.532,5 birim tüketiyor. Bir birim 1/4096 J/kg. Aşağıdaki karşılaştırmada her ayak diğerinin kullanmadığı yenileme hızının yarısından yararlanabiliyor. Her milisaniyede ve 250 ms’de bir yapılan okumalar aynı dolum zamanını veriyor.

| Önceden yük taşıyan ayak | İki deponun dolduğu an, ms | Metabolik girdi J/kg | Depolanan ısı J/kg | Net su kazanımı mg/kg |
|---|---:|---:|---:|---:|
| İlk | 1.187 | 2,99886 | 1,43636 | 0,06236 |
| Yanıt veren | 1.256 | 2,99697 | 1,43589 | 0,06212 |

Son üç sütun 1.250 ms’de ölçüldü. İkinci durumda o anda hâlâ 5,8125 birim açık vardı. Dolum alanı boşsa son harcamadan sonra iki deponun birlikte dolduğu henüz gözlenmedi.

## Daha erken ama daha yavaş

[Sevda papağanları hareketli bir dala konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Ayrı geometri hesabında](tests/ReturnedRailChecks.cs) ek ivme +400 veya −400 px/s² ile başlıyor ve son ölçümden 3 ms sonra işaret değiştiriyor. Gözlem süresi 10 ms. Yaklaşma hızı pozitifken ivmenin iki katının aynı mesafe boyunca integrali, hızın karesindeki değişimi veriyor. Bu yüzden ivme değişse bile iki sabit uç değer geçiş hızını sınırlıyor.

[`-SwitchedEntry` ile 3.600 yolu çıkar](tests/Measure-SupportEdge.ps1). 2.400 geçişin 1.200’ü ek ivme olmayan yola göre daha erken ve yavaş ya da daha geç ve hızlı gerçekleşti. Bir örnekte geçiş zamanı 7,864 ms’den 7,851 ms’ye inerken hız da 219,636 px/s’den 218,909 px/s’ye düştü. Sabit ivme varsayarak mesafe ve süreden hız hesaplamak 0,429–1,489 px/s mutlak hata verdi. Diğer 1.200 yolda süre içinde geçiş gözlenmedi. Canlı uçuş ve çarpışma sınırları değişmedi.

## Aynı tüneğin iki ölçümü

[Okuyucu](src/NeighbourHabitat.cs) aynı bildirimdeki `perch` ile isteğe bağlı `perchExactPx` alanını karşılaştırabiliyor. Uç sırası, başlangıç noktası ve fiziksel masaüstü pikselleri ortak. Ek alan yuvarlamadan önceki `x0, y0, x1, y1` koordinatlarını ve yayın zamanını aşmayan pozitif tam sayı `sampledUtcMs` değerini taşıyor. Bir bildirim yeniden kullanıldığında da yaşı 3.000 ms’yi geçen ölçüm devreden çıkıyor.

[Panel](src/CareReading.cs) en büyük mutlak koordinat farkını ve ölçüm yaşını gösterebiliyor. [Yapay bir bildirimde](tests/PeerStampChecks.cs) yatay koordinatlar negatif ve ölçek 1,5 iken fark 0,75 piksel çıktı. İkinci kez ölçek uygulamıyoruz. Ek alan eksik, bozuk veya eski olsa bile fiziksel tüneği ilk uçlar tanımlıyor. İki ölçüm arasındaki fark tek başına hareketi ya da görüntüdeki sıçramanın nedenini göstermiyor.

## Geçiş anındaki hız

[Sevda papağanları sallanan bir dala konarken yaklaşma hızlarını değiştirdi](https://pubmed.ncbi.nlm.nih.gov/40260591/). [`-EntrySpeed` ile 5.400 yapay yolda](tests/Measure-SupportEdge.ps1) her üçlünün son ölçülen mesafesini ve yaklaşma hızını aynı tuttuk. Sadece ölçümden sonraki yaklaşma ivmesini −400, 0 veya +400 px/s² değiştirdik. 10 ms sonunda orta yola göre hız farkı tam ±4 px/s, mesafe farkı ters yönde 0,02 piksel.

[İki hesap](tests/ReturnedRailChecks.cs) referans çizgisinin ilk 10 ms içinde ne zaman geçildiğini buluyor. G kalan mesafe, V yaklaşma hızı ve D sabit bağıl yavaşlama iken 2G / (V + √(V² − 2DG)) sonucunu zaman aralığını ikiye bölerek doğruluyoruz. 1.200 üçlüde üç yol da çizgiyi geçti. Kalan 600 üçlüde geçiş zamanı ve hızı boş. Her yolu kendi geçiş anında ölçünce orta yola göre yavaşlayanlarda ortalama 2,285 px/s daha düşük, hızlananlarda 2,264 px/s daha yüksek hız çıktı. Bu ayrı geometri hesabı kuşları hareket ettirmiyor ve çarpışma sınırlarını değiştirmiyor.

## Ses ölçümü iki pakete bölündüğünde

40 ms’lik ses ölçümü bir paketin ortasında bitebilir. Kuyrukta bekleyen örneklerle paketin kullanılmayan kısmını ayrı ayrı çıkarmak bazen bitişi bilgisayarda temsil edilebilen bir zaman adımı kadar kaydırıyordu. [İşitme kodu](src/Hearing.cs) artık ikisini birlikte çıkarıyor. Ses örnekleri sayacın zaman adımlarına tam oturduğunda özgün sayaç değerini kullanıyor.

[2.304 yapay sorguyu `-WindowClock` ile dışa aktar](tests/Measure-SightForecast.ps1). Sekiz paket düzeninde bitişten bir sayısal adım önce, tam bitişte ve bir adım sonra ölçümü sorguladık. Tam sınırda kaybolan 290 ölçüm geri geldi. Hemen öncesinde 120 erken okuma önlendi. İki grubun da yarısı sessizliğe aitti. Ölçümün eksik olmasıyla sessiz bir aralık birbirinden ayrılıyor. Mikrofon veya konuşmacı tanıma kullanmadan yalnızca zamanlamayı kontrol ettik.

## Üç zaman noktasının arası

[Şeftali yüzlü cennet papağanları hareketli bir dala yaklaşırken hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Önceki geometri hesabı](#bir-hız-ölçümü-için-üç-olası-zaman) iki hız ölçümünden daha eski olanı için üç ayrı zamanı kabul ediyordu. Artık geçen süreyi aşmamak koşuluyla 4 ile 6 ms arasındaki her değer mümkün.

Temel hız doğrusal değişiyor. İki uçtaki sınırları hesaplayıp aradaki sınırları doğrusal olarak elde ediyoruz. Her alt aralığın ortasında hız değişimi için izin verilen aralığı 400 piksel/s² ile o aralığın yarı süresinin çarpımı kadar genişletiyoruz. Herhangi bir alt aralıkla ve son ölçümle uyumlu en büyük mesafeyi alıyoruz. Böylece kalan mesafe için temkinli bir alt sınır buluyoruz.

[75.600 geometriyi `-ContinuousSpeed` ile dışa aktar](tests/Measure-SupportEdge.ps1). Gerçek ölçüm yaşı 4,5 ms ve çözünürlük 1 piksel/s iken yalnızca son ölçüme göre daha dar sınır elde edilen durum sayısı tek aralıkta 1.440, sekiz aralıkta 4.980, on altı aralıkta 5.160 oldu. Üçü de 25.220 güncellemeyi kabul etti. Zamanı kesin bildiğimizde 25.222 güncelleme geçiyordu. İncelenen beş ölçüm yaşında ve iki çözünürlükte geç kalan güncelleme kabul edilmedi. Bu hesap uçuş kontrolünden ayrı tutuluyor.

## Kamera karesiyle sesin başladığı an

Bir kamera karesiyle sesin başlangıcı aynı ana denk gelebilir. Teslim zamanını kuyruk süresini çıkarmadan önce saniyeye çevirmek bazen ilk kareyi sesin hemen dışında bırakıyordu. Zaman aralığını genişletmek ise temsil edilebilen en küçük adım kadar geç kalan kareyi de içeri alıyordu. Bu yüzden o yöntemi kullanmadık.

[Cihaz saati](src/Hearing.cs) artık sayacın özgün değerini koruyor. Bir ses örneğinin süresi tam sayıda sayaç adımına karşılık geliyorsa ve sözcük konumu bu adımlarla tam ifade edilebiliyorsa gecikmeyi saniyeye çevirmeden önce çıkarıyoruz. İki adım arasına düşen konumlar ve bu bilgiyi taşımayan saatler için önceki hesap korunuyor. [Yüzün görünür olduğu aralık](src/People.cs) hâlâ kesin zaman sınırıyla değerlendiriliyor.

[1.728 yapay durumu `-PartnerOnset` ile dışa aktar](tests/Measure-SightForecast.ps1). 10 MHz sayaç ve 16 kHz sesle 48 sözcük başlangıcında eşzamanlı kare yeniden hesaba katıldı. Bunların 16’sında yüz tüm ses boyunca görünür olduğundan ses bağlantısı da geri kazanıldı. Kalan 32’sinde sözcük ses kesitinin içinde daha sonra başladı. Bir mikrosaniye geç gelen tüm kareler dışarıda kaldı. Her ses bir kez sayıldı. Kamera veya kayıt kullanmadan yapılan bu zamanlama ölçümü konuşanın kimliğini göstermiyor.

## Bir hız ölçümü için üç olası zaman

[Şeftali yüzlü cennet papağanları hareketli bir dala konarken hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [İki hız ölçümlü geometri hesabında](#tek-yaklaşmada-iki-hız-ölçümü) eski ölçüm bu kez tam 4, 5 veya 6 ms önce alındı. Bu süre en fazla geçen gecikme kadar olabiliyor. Her olasılıkta iki hızı ve aynı ±400 piksel/s² ek ivme sınırını kullanarak alınabilecek yolu hesaplıyoruz. Olası en büyük mesafeyi esas alıyoruz. Hiçbir zaman uymuyorsa yalnız son ölçümü kullanıyoruz.

[75.600 geometriyi `-DiscreteSpeed` ile dışa aktar](tests/Measure-SupportEdge.ps1). Her hücrede sırasıyla **4 / 5 / 6 ms** yaşındaki ölçümlerde zamanında kabul edilen güncelleme sayıları var.

| Çözünürlük | Yalnız son ölçüm | Üç olası zaman | Zaman kesin biliniyor |
|---|---:|---:|---:|
| 1 piksel/s | 25.220 / 25.220 / 25.220 | 25.222 / 25.220 / 25.220 | 25.222 / 25.222 / 25.220 |
| 4 piksel/s | 25.184 / 25.184 / 25.184 | 25.188 / 25.186 / 25.184 | 25.188 / 25.190 / 25.184 |

4 ms önceki ölçümü 5 ms önce alınmış sayınca her çözünürlükte iki geç güncelleme kabul edildi. Üç olasılığı birlikte ele alınca bu taramada hiçbiri geçmedi. Ara zamanlar bu hesapta yok. Sonuç görünür bir sıçramayı açıklamıyor. Uçuş kontrolü değişmedi.

## Aynı ses iki kuyruk

*The Alex Studies* kitabının [2.](https://ereader.perlego.com/1/book/1812692/8) ve [8. bölümlerinden](https://ereader.perlego.com/1/book/1812692/14) yola çıkarak bir sunumun tekrarıyla bir ilişkiyi destekleyen kanıtı ayırdık. [Alex birden çok özelliği kullanarak nesne seçebiliyordu](https://pubmed.ncbi.nlm.nih.gov/1395498/). Burada daha dar bir soru sorduk. İkinci bildirim gerçekten yeni bir gözlem mi?

İki teslim zamanından farklı kuyruk sürelerini çıkarınca aynı sözsüz ses için çok az farklı bitiş zamanları hesaplanabiliyordu. [İşitsel bellek](src/LanguageMemory.cs) bu zamanları karşılaştırırken artık sayısal yuvarlama hatasını hesaba katıyor. [Bağlantı denetimi](src/Cognition.cs) mevcut 30 saniyelik alt sınırda aynı hassasiyeti kullanıyor. Saniyenin kesirleri korunuyor.

[1.152 yapay örneği `-SoundReplay` ile dışa aktar](tests/Measure-SightForecast.ps1). Kuyruk uzunluğunu, saatin başlangıcını ve örnekleme evresini değiştirdik. Zaman farkı sıfırken 21 fazla duyum ve bunlara bağlı konum sayımları önlendi. Tam 30 saniyede 46 geçerli eşleşme geri kazanıldı. 16 kHz’de sınırın bir örnek öncesi ve sonrasındaki tüm kontroller dahil kalan 1.085 sonuç değişmedi. Ses kaydı kullanılmadı. Bu ölçüm yalnızca zamanlamayı sınar. Konuşanı tanıma veya sözcüğü anlama hakkında bilgi vermez.

## Tek yaklaşmada iki hız ölçümü

[Şeftali yüzlü cennet papağanları sallanan bir dala yaklaşırken hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). Ayrı geometri hesabında aradaki mesafenin kapanma hızını bildirimin geldiği anda ve en çok 5 ms öncesinde iki yuvarlanmış ölçümle ele aldık. Konum geçmişini kullandık ve ek ivmeyi ±400 piksel/s² ile sınırladık. İki ölçüm arasında her iki uçla da uyumlu en yüksek hızın integralini aldık.

[75.600 yapay yaklaşmayı `-PairedSpeed` ile dışa aktar](tests/Measure-SupportEdge.ps1). Kalan mesafenin alt sınırını yükseltmek, güncellemenin zamanında yetişip yetişmeyeceğine dair sonucu nadiren değiştirdi.

| Hız çözünürlüğü | Alt sınırı yükselen | Daha iyi tek ölçümle kabul | İki ölçümle kabul |
|---|---:|---:|---:|
| 1 piksel/s | 12.540 | 25.220 | 25.222 |
| 2 piksel/s | 7.320 | 25.210 | 25.210 |
| 4 piksel/s | 5.680 | 25.190 | 25.190 |
| 8 piksel/s | 1.320 | 25.188 | 25.188 |

Eklenen iki örnek aynı geometrinin ayna görüntüleri. 7,36 ms gecikmede sınır −0,000966 pikselden +0,000634 piksele çıktı. Taranan örneklerde önceki kabuller korundu ve geç kalan hiçbir güncelleme kabul edilmedi. Bu küçük fark görünür bir sıçramayı açıklamıyor. Uçuş kontrolü değişmedi.

## Görüş süresi sözcük başladıktan sonra dolarsa

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) ve *The Alex Studies* kitabının [5.](https://ereader.perlego.com/1/book/1812692/11) ve [6. bölümleri](https://ereader.perlego.com/1/book/1812692/12) model açısından önemli bir soruya işaret ediyor. Hangi anda iki nesne birden karşılaştırılabilecek kadar iyi görülmüştü?

İki nesne sözcükten 2,5 saniye önce doğrulandı. Güncel görüşün geçerlilik süresi üç saniyeydi. İkinci nesne sözcüğün başlangıcından 500 ms sonra görüşten çıkınca [sözcük belleği](src/LanguageMemory.cs) çifti koruyordu. Sadece 0,125 ms daha geç çıkınca sözcük öncesinden gelen uyumlu bir rapor karşılaştırmayı silebiliyordu. Model artık mevcut karşılaştırmanın sözcük başlarken geçerli olup olmadığını iki saat üzerinden denetliyor. İkinci nesnenin görüşten çıktığını gösteren geçerli bir kare hâlâ gerekli. Güncel görüşün süresi uzamıyor.

[1.152 durumu `-CompanionAge` ile dışa aktar](tests/Measure-SightForecast.ps1). 500,125 ve 625 ms koşullarında toplam 16 karşılaştırma korundu. Diğer 1.136 sonuç aynı kaldı. Gecikmeli 552 kontrolün hiçbirine puan verilmedi. Bu ölçüm kanıtın zamanlamasını sınar. Sözcüğün anlaşıldığını göstermez.

## Ölçüm zamanı bir aralıksa

[Sevda papağanları sallanan bir dala konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Önceki hesapta](#hız-ne-zaman-ölçüldü) hızın ne zaman ölçüldüğünü biliyorduk. Bu kez ölçümün yaşı 5 ± 1 ms ve geçen süreyle sınırlı. Yuvarlanmış konum geçmişini ve 400 piksel/s² ek ivme sınırını kullanarak bütün olası ölçüm zamanları için hareket sınırı hesaplıyoruz. Gerçek zamanı yalnızca yapay ölçüm aracı biliyor.

[75.600 geometriyi `-UncertainSpeed` ile dışa aktar](tests/Measure-SupportEdge.ps1). Tabloda önceki uygunluk koşulunu sağlayan ve kalan mesafenin alt sınırı sıfırdan büyük olan güncellemelerin sayısı var.

| Hız çözünürlüğü | 4 ms | 5 ms | 6 ms |
|---|---:|---:|---:|
| 1 piksel/s | 25.210 | 25.180 | 25.170 |
| 4 piksel/s | 25.174 | 25.172 | 25.170 |

Gerçek yaş 4 ms iken tam 5 ms varsayımı her iki çözünürlükte ikişer geç güncellemeyi kabul etti. Aralık hesabı bu örneklerde geç güncelleme kabul etmedi. 6 ms’de hız ölçümü olmadan kabul edilen 25.170 güncellemeye yenisi eklenmedi. Bu sonuç yalnızca ayrı geometri hesabı için geçerli. Uçuş denetimi değişmedi.

## Bir nesne diğerinden önce kaybolunca

[Alex’in iki nesneyi karşılaştırdığı çalışma](https://pubmed.ncbi.nlm.nih.gov/16812572/) ve *The Alex Studies* kitabının [5.](https://ereader.perlego.com/1/book/1812692/11) ve [6. bölümleri](https://ereader.perlego.com/1/book/1812692/12) bizi daha dar bir soruya yöneltti. Sözcük başladığında görünen iki nesne bellekte birlikte kalabiliyor mu?

İlk nesne sözcük başladıktan 250 ms sonra, ikincisi 375 ms sonra görüşten çıktı. Arada, sözcükten önce alınmış bir ölçüm gecikmeli ulaştı. Kalan nesnenin kaydı aynı özellikleri taşıyan yeni bir kayıtla değişti. [Bellek](src/LanguageMemory.cs) hâlâ eski kayda bağlıydı. 875. milisaniyede gelen ikinci uyumlu rapor karşılaştırmayı siliyordu. Şimdi yalnızca aynı kaydın kesintisiz devamı doğrulanırsa ve iki yüzey de eşleşirse bağ yeni kayda aktarılıyor. İlk gözlemin zamanı korunuyor.

[1.152 durumu `-BetweenLoss` ile dışa aktar](tests/Measure-SightForecast.ps1). 24 karşılaştırma korundu. Diğer 1.128 sonuç değişmedi. Gecikmeli 552 kontrolün hiçbirine karşılaştırma puanı verilmedi. Görüşten çıkan nesneler görünür sayılmadı. Burada ölçülen, gözlemin bellekteki sürekliliği. Sözcüğün anlaşılıp anlaşılmadığı sınanmadı.

## Hız ne zaman ölçüldü?

[Sevda papağanları sallanan bir dala konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Önceki hesapta](#yuvarlanmış-konumlardan-hız-tahmini) hızın rapor ulaştığı anda ölçüldüğünü varsaymıştık. Bu kez önce ölçüm anına kadar olan hareketi hesaplıyoruz. Kalan sürede 400 piksel/s²’ye kadar ek ivmeye yer bırakıyoruz. Ölçümün yaşı incelenen sürenin uzunluğuyla sınırlı.

[Her iki gecikmeyi `-AgedSpeed` ile dışa aktar](tests/Measure-SupportEdge.ps1). Her satır 75.600 yapay yaklaşmada kabul edilen güncelleme sayısını gösteriyor. Ölçüm zamanı hesaba katıldığında sınır geçildikten sonra gelen hiçbir güncelleme kabul edilmedi.

| Ölçümün en yüksek yaşı | 1 piksel/s | 2 piksel/s | 4 piksel/s | 8 piksel/s |
|---|---:|---:|---:|---:|
| 0 ms | 25.220 | 25.210 | 25.184 | 25.188 |
| 2 ms | 25.216 | 25.212 | 25.190 | 25.186 |
| 5 ms | 25.202 | 25.180 | 25.186 | 25.170 |

5 ms önce ölçülen hızı güncel sayınca en hassas iki çözünürlüğün her birinde ikişer geç güncelleme kabul edildi. Bir örnekte tahmini açıklık +0,001558 piksel, gerçek açıklık −0,000248 pikseldi. Bu fark bir pikselin çok altında. Ekrandaki görünür sıçramayı açıklamıyor. Canlı uçuş denetimi değişmedi.

## Her iki nesne de görüşten çıkınca

*The Alex Studies* kitabının [5.](https://ereader.perlego.com/1/book/1812692/11) ve [6. bölümleri](https://ereader.perlego.com/1/book/1812692/12) nesneler arası karşılaştırmaları ele alıyor. [Pepperberg, Alex’in nesnelerdeki benzerlik ve farklılıkları ayırt edişini inceledi](https://pubmed.ncbi.nlm.nih.gov/16812572/). Burada daha dar bir soruya baktık. Sözcük başladığında iki nesne de görüşte miydi?

[Sözcük belleği](src/LanguageMemory.cs) önceden doğrulanmış iki nesne sözcük başladıktan 250 ms sonra birlikte görüşten çıkarsa karşılaştırmayı koruyabiliyor. İkinci nesne 125 ms daha geç kaybolduğunda da bu mümkün. Geç gelen bir veya iki raporda her iki yüzeyin de ilk ölçümle uyuşması gerekiyor. Gizlenen nesneler yeniden görünür sayılmıyor. İkinci kare yoksa ikinci nesnenin görüşten çıktığı doğrulanmıyor.

[1.152 durumu `-BothHidden` ile dışa aktar](tests/Measure-SightForecast.ps1). Gecikme yüzünden kaybolan 32 karşılaştırma korundu. Diğer 1.120 sonuç aynı kaldı. Gecikmeli 544 kontrolün hiçbirinde karşılaştırma kaydedilmedi. Bu ölçüm bellek zamanlamasını sınar. Sözcüğün anlaşıldığını göstermez.

## Yuvarlanmış konumlardan hız tahmini

[Sevda papağanları sallanan bir dala konarken yaklaşma hızlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). Önceki hesapta hız değişimini tek başına ölçebildiğimizi varsaymıştık. Bu kez yapay ölçüm yalnızca rapor ulaştığı andaki toplam kuş hızını veriyor. Önceki 100 ms’nin yuvarlanmış konumlarından her üçlü için sabit ivmeyle beklenen hız aralığını hesaplıyoruz. Toplam hız ölçümünden bu aralığı çıkararak ek hızın sınırlarını buluyoruz. Ek ivmenin büyüklüğü en fazla 400 piksel/s².

[75.600 durumu `-TotalSpeed` ile dışa aktar](tests/Measure-SupportEdge.ps1). Hız verisi olmadan kabul edilen 25.170 güncellemeye 1, 2, 4 ve 8 piksel/s çözünürlükte sırasıyla 50, 40, 14 ve 18 güncelleme eklendi. Bu örneklerde geç kalan olmadı. 1 piksel/s düzeyindeki 50 kazanımın 38’i ek yavaşlamayla, 12’si ek hız değişimi olmadan gerçekleşti. Ek hızlanmada kazanım yoktu. Yuvarlama sınırları kaydığı için sayı her adımda azalmayabiliyor. Bu ayrı bir geometri hesabı. Canlı uçuş değişmedi.

## Bakış değişmeden önce ve sonra ulaşan iki ölçüm

[Alex’in karşılaştırma çalışmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) ve [*The Alex Studies* kitabının beşinci bölümü](https://ereader.perlego.com/1/book/1812692/11) ilk nesne çiftinin karşılaştırma için korunması fikrine dayanak sağlıyor. [Önceki kontrolde](#daha-önce-görülen-çifti-hatırlamak) yalnız bir ölçüm gecikiyordu. İkisi geciktiğinde ilk ölçüm aynı olsa bile son çekim zamanını değiştiriyor, ikinci ölçüm geçerli karşılaştırmayı silebiliyordu.

İki kare sözcükten 1,25 ve 0,25 saniye önce çekildi. Sözcük başladıktan 0,125 ve 0,875 saniye sonra ulaştı. Nesnelerden biri başlangıçtan 0,25 saniye sonra gözden kayboldu. [Sözcük belleği](src/LanguageMemory.cs) ilk karşılaştırmanın zamanını değiştirmeden iki yüzeyin hangi ana kadar aynı kaldığını izliyor. Tek bir yüzeyin değişmesi sürekliliği kesiyor.

[192 durumu `-PairedReports` ile incele](tests/Measure-SightForecast.ps1). Kaybolan sekiz karşılaştırma geri kazanıldı. Diğer 184 durum değişmedi. Gecikmeli 88 kontrolün hiçbirine karşılaştırma eklenmedi. Gizlenen nesne yeniden görünür sayılmadı. Burada zamanlamayı ve kanıtın korunmasını ölçüyoruz.

## Hız ölçümüyle geri kazanılan bilgi

[Önceki yaklaşma hesabında](#ölçüm-ulaşana-kadar-geçen-sürede-hareket) dalın konumu iletilirken 400 piksel/sn²’ye kadar ek ivme olabiliyordu. Şimdi iletim sonunda ek hızın ayrı ve yuvarlanmış bir ölçümü olsaydı ne öğrenebileceğimize baktık. Son hız farkı sıfır olsa bile nokta 10 ms içinde hızlanıp yavaşlayarak fazladan 0,01 piksel ilerleyebilir.

[75.600 yapay durumu `-SpeedBin` ile incele](tests/Measure-SupportEdge.ps1). Başta 25.170 ölçüm kabul ediliyordu. 1, 2, 4 ve 8 piksel/sn genişliğinde aralıklarla hız ölçmek sırasıyla 50, 40, 38 ve sıfır ek güncelleme kazandırdı. Bu örneklerde geç kabul yoktu. Önceki uygunluk koşulunu koruduk. Hesap, ek hızın ayrı ölçülebildiğini varsayıyor. Canlı algı ve uçuş denetimi bu varsayımı kullanmıyor.

## Daha önce görülen çifti hatırlamak

[*The Alex Studies* kitabının beşinci](https://ereader.perlego.com/1/book/1812692/11) ve [altıncı bölümlerinde](https://ereader.perlego.com/1/book/1812692/12) soru iki nesne arasındaki ilişkiyle ilgili. [Pepperberg’in Alex’le yaptığı çalışmada](https://pubmed.ncbi.nlm.nih.gov/16812572/) incelenen özelliklerin tamamını paylaşan, bazılarını paylaşan ve hiçbirini paylaşmayan çiftler vardı. Biz daha dar bir soruya baktık. Bir karenin gecikmesi, önceden doğrulanmış bir çifti bellekten silebilir mi?

Sözcükten 3,75 ve 2,50 saniye önce alınan iki görüntüde yeşil ve kırmızı yüzeyler doğrulandı. Üçüncü kare sözcükten 1,25 saniye önce alındı. Kırmızı yüzey sözcük başladıktan 0,25 saniye sonra gözden kayboldu. Üçüncü kare başlangıçtan 0,875 saniye sonra ulaşınca [sözcük belleği](src/LanguageMemory.cs) karşılaştırmayı kaybediyordu.

Şimdi bakış değişince yalnızca bir nesne gözden kaybolursa iki yüzeyin ölçüleri kısa süreliğine tutuluyor. İki nesnenin de sınıfı, konumu, dış hatları ve özellikleri eşleşmeli. Algılama sırasının tersine dönmesi sonucu değiştirmiyor. Yalnızca ilk karşılaştırma bir kez sayılabiliyor. Görüntü saklanmıyor ve kaybolan yüzey bu yolla yeniden görünür olmuyor.

[192 durumu `-PairClosure` ile incele](tests/Measure-SightForecast.ps1). Değişmeyen 16 çiftin önceden sekizinde, şimdi tamamında birer karşılaştırma kaydedildi. Gecikmeli 88 kontrolün hiçbirine karşılaştırma eklenmedi. Bu kontroller arasında iki taraftan birinde renk değişmesi, yer değiştirme, üçüncü nesne, kırpılma ve sözcükten önce gözden kaybolma vardı. Diğer 184 satır değişmedi. Bu çalışma, önceki kanıtın korunmasını ölçüyor. Sözcüğün anlaşıldığını göstermiyor.

## Ölçüm ulaşana kadar geçen sürede hareket

[Sevda papağanlarının iniş ölçümlerinde](https://pubmed.ncbi.nlm.nih.gov/40260591/) hareketli tünekle birlikte yaklaşma hızı da incelendi. [Ek ivmenin yön değiştirdiği dal hesabında](#ek-ivme-iki-ölçüm-arasında-yön-değiştirirse) ilk yeni kare çekildikten ölçüm ulaşana kadar yaklaşan noktanın ivmesine −400, 0 veya +400 piksel/sn² ekledik. Kare, çekimden sonraki bu hareketi gösteremez.

7,3 ms gecikmede pozitif değişim kapanma hızını 2,92 piksel/sn, alınan yolu 0,010658 piksel artırdı. 80 Hz’lik bir örnekte önceki hesap 0,010410 piksel kaldığını gösteriyordu. Oysa nokta sınırı 0,000248 piksel geçmişti.

[75.600 durumu `-ApproachChange` ile incele](tests/Measure-SupportEdge.ps1). Gecikme *d* saniyeyse değişimin yönünü bilmeden mesafeden 200 × *d*² piksel düşüyoruz. Önceden kabul edilen 25.284 güncellemenin 25.170’i korundu. Geç kalan sekiz ve zamanında gelen 106 güncelleme elendi. Bu örneklerde geç kabul kalmadı. İvme sınırı yalnızca çevrimdışı geometri hesabında kullanılan sayısal bir varsayım. Uçuş denetimi değişmedi.

## Sözcük başladığında görüntü kaç saniyelikti?

[Tek nesne çalışmasında](#sözcük-başladığında-nesnenin-görünüşü) iki durumda kanıt hâlâ kayboluyordu. Sözcük başladığında güncel olan karenin süresi, bakış çevrilmeden önce dolabiliyordu. Ayrıca art arda geciken iki kare birbirinin aynısı olsa bile ilk kare son ölçüm zamanını değiştiriyor, ikinci kare önceki gözlemden kopuk görünüyordu.

[Sözcük belleği](src/LanguageMemory.cs) önceden doğrulanmış bir bağ için görüntünün yaşını sözcük başladığı anda değerlendiriyor. Ayrı bir zaman kaydı, ölçümlerin hangi ana kadar aynı kaldığını gösteriyor. İlk gözlemin zamanı ve sesin eşleşebileceği aralık sabit kalıyor. Geciken görüntü nesneyi yeniden görünür hâle getirmiyor.

| Aynı görüntünün geç ulaştığı durumlar | Önceden korunan | Şimdi korunan |
|---|---:|---:|
| Tek kare, görüş ilk 500 ms içinde kesildi | 8/8 | 8/8 |
| Tek kare, görüş 500 ms geçtikten sonra kesildi | 0/12 | 12/12 |
| İki kare, ilki görüş kesilmeden önce ulaştı | 0/20 | 20/20 |

[736 durumu `-OpeningAge` ile incele](tests/Measure-SightForecast.ps1). Bu 32 satırda yalnızca iki görsel ağırlık değişti. Nesnenin görünmediği 308 gecikmeli kontrolde iki ağırlık da sıfırda kaldı. Diğer 20 kontrolde konumu değişen yüzey görüş alanında kaldı. Ses her durumda bir kez sayıldı. Nesnenin kimliğiyle özelliklerini ayrı değerlendirme fikri [*The Alex Studies* kitabının dördüncü bölümüne](https://ereader.perlego.com/1/book/1812692/10) ve [Alex’le yapılan özellik çalışmasına](https://pubmed.ncbi.nlm.nih.gov/1395498/) dayanıyor. Burada yalnızca zamanlama tutarlılığını ölçüyoruz.

## Ek ivme iki ölçüm arasında yön değiştirirse

[Önceki hesapta](#dalın-ivmesi-iki-ölçüm-arasında-değişirse) dalın ivmesindeki değişim başladıktan sonra sabit kalıyordu. Şimdi ek ivme −400 ile +400 piksel/sn² arasında işaret değiştirebiliyor. Bunlar sayısal varsayımlar. [Sevda papağanlarının sallanan tüneğe inişi](https://pubmed.ncbi.nlm.nih.gov/40260591/) soruyu ele almak için karşılaştırma sağlıyor.

Dal tahmin edilen konuma dönse bile hızı farklı olabilir. Aynı son hız için en büyük yer değiştirme, önce hızlanıp en sonda yavaşlayınca elde ediliyor. Bu uç durum, ölçülen konumla uyumlu en büyük hız kaybını sınırlıyor. Ölçüm ulaşana kadar geçen sürede de en güçlü yavaşlamayı hesaba katıyoruz.

İlk 13 gecikme süresinde eski hesap kalan mesafeyi 2.848 kez fazla buldu ama geç gelen hiçbir güncellemeyi kabul etmedi. Geçiş anına yakın **7,36 ms** gecikmeyi de ekledik. 80 Hz’de ek ivme tahminden 3,125 ms sonra yön değiştirince eski hesap 0,00417 piksel kaldığını gösterdi. Oysa nokta sınırı 0,00121 piksel geçmişti.

[25.200 durumu `-Reversal` ile incele](tests/Measure-SupportEdge.ps1). Toplam 14 gecikme süresinde fazla hesaplanan mesafe sayısı 3.128’den sıfıra indi. Yeni hesap önceden kabul edilen 8.456 güncellemenin 8.428’ini korudu. Geç gelen dört güncellemeyle birlikte zamanında gelen 24 güncellemeyi de eledi. Bu karşılaştırma yalnızca geometri hesabında yapıldı. Uçuş denetimi değişmedi.

## Sözcük başladığında nesnenin görünüşü

[*The Alex Studies* kitabının dördüncü bölümünde](https://ereader.perlego.com/1/book/1812692/10) renk ve şekil ayrı ayrı ele alınıyor. [Alex’le yapılan bir çalışmada](https://pubmed.ncbi.nlm.nih.gov/1395498/) iki özellik yedi nesneden birini tanımlıyor, soru üçüncü özelliği soruyordu. Biz daha temel bir koşula baktık. Tek bir nesne açıkça görünmüşse gözden kaybolduğunda sözcükle görünüşü arasındaki bağ korunuyor mu?

Sözcükten 3,75 ve 2,50 saniye önce alınan iki kare nesneyi doğruladı. Aynı görüntünün üçüncü karesi sözcükten 1,25 saniye önce alındı. Sözcük başladıktan 0,25 saniye sonra görüş kesildi. Üçüncü kare başlangıçtan 0,875 saniye sonra ulaşınca [önceki kodda](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3d1da257eed66f8add7ff05276ad4caa304868c2/jako-juli/jako/src/LanguageMemory.cs#L563-L570) sınıf bağlantısının ağırlığı 0,846’da kaldı. Özellik ve kavram ağırlıkları ise birden sıfıra düştü.

[Sözcük belleği](src/LanguageMemory.cs) doğrulanmış yüzeyin ölçülerini, geciken karenin kabul edilebildiği süre içinde kısa süreliğine tutuyor. Konum, kapladığı alan, dış hat ve özellikler aynıysa iki ağırlık da birde kalıyor. Nesne yeniden görünür sayılmıyor, sözcük bir kez sayılıyor ve görüntü saklanmıyor.

[80 durumu `-PriorFeature` ile karşılaştır](tests/Measure-SightForecast.ps1). Görünüşün aynı kaldığı sekiz durumda görüntünün ve sesin işlenme sırası artık sonucu değiştirmiyor. Renk veya konum değişimi, belirsiz görüntü ve sözcükten önce gözden kaybolma gibi 36 gecikmeli kontrolün hiçbirinde özelliğe ağırlık verilmedi. Bu ölçüm, sözcüğün anlaşıldığını göstermiyor.

## Dalın ivmesi iki ölçüm arasında değişirse

[Sevda papağanlarıyla yapılan bir çalışmada](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan tüneğe iniş incelendi. Biz ayrı bir geometri hesabında iki konum ölçümünden ne çıkarabileceğimize baktık. Önceki hesap, dalın ivmesinin tahmin anında değiştiğini varsayıyordu. Değişim daha geç başlarsa aynı yer değiştirme daha büyük bir hız farkını gizleyebiliyor.

80 Hz’lik örnekte ivme, tahminden 3,125 ms sonra değişti. Sonraki ölçüm 7,3 ms gecikmeyle, tahminden 19,8 ms sonra ulaştı. Eski hesapta hâlâ 0,00151 piksel mesafe vardı. Oysa nokta sınırı 0,01000 piksel geçmişti.

Yeni alt sınır, sonraki kareye kadar herhangi bir anda başlayıp sabit kalan tek bir ivme değişimini hesaba katıyor. Değişimin büyüklüğünü 400 piksel/sn² ile sınırladık. Aynı yuvarlanmış konum ölçüsü, veri ulaşana kadar hızın ne kadar düşebileceğini de sınırlıyor. [Hesabı `-DelayedChange` ile incele](tests/Measure-SupportEdge.ps1). 540 yaklaşım, 13 gecikme süresi ve her aralıkta beş olası başlangıç anı kullandık.

| 35.100 durumda | Önceki varsayım | Başlangıç anı bilinmediğinde |
|---|---:|---:|
| Kalan mesafe fazla hesaplandı | 2.270 | 0 |
| Güncelleme kabul edildi | 5.456 | 5.448 |
| Kabul anında sınır zaten geçilmişti | 8 | 0 |

Yeni hesap 18 güncellemeyi eledi ve zamanında gelen 10 güncellemeyi geri kazandı. İvme sınırı model varsayımı. Bu hesap uçuş denetimine bağlı değil.

## Kesintiden önceki iki görüntü

[*The Alex Studies* kitabının 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) ve [Afrika grilerinde saklanan nesneler üzerine çalışma](https://pubmed.ncbi.nlm.nih.gov/9090138/), bir nesneyi hatırlamakla o anda görmek arasındaki ayrımı ele almamıza yardımcı oldu. Yazılımda daha dar bir soruyu inceledik. Nesne görünürken iki kare alındıysa ikincisinin geç işlenmesi o karşılaşmanın kanıtını silebilir mi?

[Önceki kod](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/5d95f5a7e2b58d61c350a545bc1be297d52a2efb/jako-juli/jako/src/LanguageMemory.cs#L874-L883) nesneyi güncel görüşün dışında tutuyordu. Ancak geçmişteki geçerli bir doğrulamayı da kaybediyordu. [Yeni kod](src/LanguageMemory.cs) gözden kaybolan her sınıf için yalnızca zamanları ve doğrulama durumunu tutuyor. Hemen önceki kareyi kontrol ediyor. Araya boş bir kare girerse iki görüntü birleşmiyor. Kesintisiz üçüncü görüntü de fazladan ağırlık katmıyor. Bu kayıtta görüntü veya görsel özellik dizisi saklanmıyor.

| Sözcük başlangıcına göre ikinci görüntünün alındığı an | Anında ulaştığında | Eskiden gecikince | Şimdi gecikince |
|---|---:|---:|---:|
| −1,50 sn, görüş sözcükten önce kapandı | 0,900 | 0 | 0,900 |
| −1,50 sn, görüş sözcük başladıktan sonra kapandı | 0,919 | 0 | 0,919 |
| +0,50 sn | 0,967 | 0 | 0,967 |
| +2,50 sn | 0,833 | 0 | 0,833 |
| +5,75 sn, altı saniyelik süre geçince ulaştı | 0,617 | 0 | 0,617 |

İlk iki satırdaki ilk görüntüler sırasıyla −2,75 ve −1,875 saniyede alındı. Bu iki örneğin yalnızca ikincisinde sözcük başladığında görüş hâlâ açıktı. Değerler sözcükle bağlam arasındaki bağlantının ağırlığını gösteriyor. Beş örnekte de nesne kesintiden sonra görüş dışında kaldı.

[`-PriorSight` ile 160 örneği incele](tests/Measure-SightForecast.ps1). Artık 80 çiftin tamamında zamanında ve geç ulaşan görüntü aynı sonucu veriyor. Düzeltilen 32 örneğin 30’unda kayıp ağırlık geri geldi. Diğer ikisinde tek bir görüntü belirsiz olarak kayda geçti. Bu ölçüm, Jako’nun sözcüğü anladığını göstermiyor.

## Aynı ölçümü iki kez kullanırken

[Cennet papağanları hareketli bir tüneğe yaklaşmalarını zamanlayabiliyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Düz yaklaşma hesabımızda](#her-iki-tahmin-de-geç-kaldığında) dalın başlangıç konumu, ivmesindeki değişimi hesaplarken de kullanılıyor. İki hatayı bağımsız ele aldığımızda gerçekte aynı anda yaşanamayacak iki uç durum bir araya gelebiliyordu.

Şimdi iki hesapta da aynı başlangıç konumunu kullanıyoruz. Yaklaşan noktanın konumunu da önceki ölçümlerin bütün üçlü birleşimleriyle sınırlıyoruz. 7.020 örnekte 3.378.960 üçlü oluştu. Her üçlü için ikinci dereceden denklemi bağımsız olarak da çözdük.

Örneğin 80 Hz, 7,3 milisaniye gecikme ve 1/16 piksel aralıklı ızgarayla yapılan bir hesapta alt sınır −0,057’den +0,033 piksele yükseldi. Ölçüm ulaştığında referans aralık +0,124 pikseldi. Pozitif alt sınır, model varsayımları altında hâlâ bir aralık kaldığını gösteriyor. Kesin uzaklık belirsizliğini koruyor.

| Ek gecikme | Önceki hesapta kullanılan | Şimdi kullanılan |
|---|---:|---:|
| 3,7 ms | 176 | 178 |
| 7 ms | 130 | 142 |
| 7,3 ms | 98 | 104 |
| 13 gecikmenin toplamı | 1.840 | 1.860 |

Geç kalan 20 güncellemenin hepsi dışarıda kaldı. Zamanında gelen 10 ölçüm hâlâ belirsiz. Yaklaşma hızındaki ortalama karesel hatanın karekökü 5,280’den 5,266 piksel/sn değerine indi. [Verileri `-JointMargin` ile incele](tests/Measure-SupportEdge.ps1). Bu örnekte dalın tahminden önceki hızı ve ivmesi biliniyor. Tahminden sonra ivmedeki fark sabit kalıyor. Bu fark hakkındaki tek yeni bilgi, yuvarlanmış ilk konum ölçümünden geliyor. Hesap uçuşu yönlendirmiyor.

## Görüş kesildikten sonraki ilk bakış

[*The Alex Studies* kitabının 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) ve [Afrika grilerinde saklanan nesneler üzerine çalışma](https://pubmed.ncbi.nlm.nih.gov/9090138/), eski anıyla yeni görüntünün kanıtını ayrı ele almamıza yardımcı oldu. Burada yalnızca yazılımın zaman bilgisini nasıl kullandığını inceliyoruz.

Sözcük 0. saniyede başlıyor. Kamera −3,5 saniyede bir nesneyi doğruluyor, −1,5 saniyede yeniden görüntülüyor. Nesne −0,75 saniyede görüş alanından çıkıyor. +1 saniyede tek bir yeni karede tekrar görünüyor. Yanındaki ikinci nesne kesinti boyunca görünür kalıyor.

| −1,5 saniyedeki karenin ulaşma zamanı | [Önceki kod](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/97abc1525fabc0735e03d439643f084bba0b07e6/jako-juli/jako/src/LanguageMemory.cs#L868-L880) | [Yeni kod](src/LanguageMemory.cs) |
|---|---:|---:|
| Anında | 0,767 | 0,767 |
| Kesintiden sonra, +0,25 saniyede | 0,933 | 0,767 |
| Aynı gecikme ve +2,5 saniyede bir yeni kare daha | 0,933 | 0,833 |

Bunlar sözcükle çevre arasındaki bağlantı ağırlıkları. Kalan 0,767 önceki karşılaşmadan geliyor. Geç gelen kare, o nesne sınıfının eski görüntüde bulunduğunu hâlâ gösterebiliyor. Ancak dönüşü doğrulayamıyor. Başlangıçtaki görüş eksikse ayrı kamera karşılaştırması bu örneği değerlendirmiyor.

[`-AcrossTurn` ile 64 örneği incele](tests/Measure-SightForecast.ps1). Yalnızca 12 sonuç değişti. Bunlarda gözden kaybolan nesne eski karede vardı ve o kare kesintiden sonra ulaştı. Yanındaki nesne 64 örnekte de +1 saniyede hâlâ görünüyordu. İşlem gecikince fazladan bir sınıfın görünmesini bekleyen [eski kontrolü de düzelttik](tests/MemberLossChecks.cs).

## Her iki tahmin de geç kaldığında

[Cennet papağanları sallanan bir tüneğe yaklaşmalarını dalın hareketine göre ayarlayabiliyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Ayrı bir doğrusal yaklaşma hesabında yeni konum bilgisi, tahmin edilen iki geçiş anından da önce geldiği hâlde geç kalabilir mi?

Bir örnekte ölçüm 20,50 milisaniyede ulaştı. İki tahmin 21,04 ve 20,95 milisaniyeyi gösteriyordu. Oysa bağımsız referans hesabına göre geçiş 19,73 milisaniyede olmuştu.

[540 yaklaşmanın](#tahminden-sonraki-ilk-konum) her birinde 0 ile 10 milisaniye arasında 13 farklı teslim gecikmesini inceledik. −100, −50 ve 0 milisaniyedeki yuvarlanmış konumlarla yeni ölçümün izin verdiği en düşük ivme değişiminden kalan aralığın alt sınırını hesapladık. Alt sınır sıfır veya altındaysa ilk tahmin korunuyor. Referans hareketi yalnızca sonucu değerlendirmekte kullandık.

Aralığı bulmak için iki yuvarlanmış koordinatı birbirinden çıkarıyoruz. Bu yüzden hata bir tam ızgara adımına ulaşabiliyor. Alt sınırı bağımsız olarak kontrol etmek için üç konumun her birinde hatanın iki ucunu da denedik. Toplam 56.160 hesapta, her örnekteki sekiz tahminin en küçüğü alt sınırla uyuştu.

| Ek gecikme | İki tahmine göre de yetişen güncelleme | Gerçekte geç kalan | Alt sınır pozitifken kullanılan |
|---|---:|---:|---:|
| 0 ms | 204 | 0 | 204 |
| 3,7 ms | 186 | 8 | 176 |
| 7,3 ms | 116 | 10 | 98 |
| 8 ms | 64 | 2 | 62 |
| 13 gecikmenin toplamı | 1.890 | 20 | 1.840 |

Bu hesap geç kalan 20 güncellemenin tamamını dışarıda bıraktı. Zamanında yetişen 30 güncelleme de kullanılmadı. 7.020 örnekte yaklaşma hızına ilişkin ortalama karesel hatanın karekökü, hep ilk tahmini kullanmaya kıyasla 6,527’den 5,280 piksel/sn değerine düştü. Hesap, aralığın sürekli daraldığını, her zaman diliminde ivmenin sabit olduğunu ve yuvarlama hatasının sınırını bildiğimizi varsayıyor. [Verileri `-DeliveryMargin` ile incele](tests/Measure-SupportEdge.ps1). Hesap uçuşu yönlendirmiyor.

## Sözcük başladığında ne görünüyordu?

[*The Alex Studies* kitabının 14. bölümü](https://ereader.perlego.com/1/book/1812692/20) ve [Afrika grilerinde etkileşimli öğretimle videoyu karşılaştıran çalışma](https://pubmed.ncbi.nlm.nih.gov/24897459/) öğrenme koşullarını düşünmemize yardımcı oldu. Bir sözcüğe hangi ipuçları eşlik ediyor? Yazılımda bu sorunun zamanlamayla ilgili küçük bir bölümünü inceledik.

Nesne ilk kez sözcükten 7,5 saniye önce göründü. Son kare sözcükten 1,25 saniye önce alındı, programa ise sözcük başladıktan 62,5 milisaniye sonra ulaştı. Kamera sayacı nesneyi doğru kaydetti. Ancak sözcük belleğinde bu görüntünün katkısı tamamen kayboldu.

| Son görüntü | [Önceki kodda](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/29e0fd9467a065f4674952904fb9710004c04aab/jako-juli/jako/src/LanguageMemory.cs#L981-L988) geç teslim | [Güncel kodda](src/LanguageMemory.cs) iki zamanlamada da |
|---|---:|---:|
| Uzun süredir görünen nesne hâlâ orada | 0 | 0,721 |
| Uzun karşılaşma sonrası boş kare | 0,721 | 0 |
| Yakın zamanda görülen nesne doğrulandı | 0,842 | 0,850 |
| Yakın zamandaki karşılaşma sonrası boş kare | 0,850 | 0,842 |

Son satırda 2,375 saniye önceki doğrulamanın izi kalıyor. Yeni boş kare yalnızca o anda görünür olmaktan gelen ek ağırlığı kaldırıyor. Karşılaşma bellekte kalıyor. En geç sözcüğün başladığı anda alınmış geçerli bir kare, henüz işlenmekte olan gözlemin görsel kısmını düzeltebiliyor. Aynı nesneyi kesintisiz izlemek bu başlangıç ağırlığını artırmıyor.

[`-OpeningContext` ile 64 örneği incele](tests/Measure-SightForecast.ps1). Gecikmeli 48 örnek, anında ulaşan 16 karşılaştırma örneğiyle artık uyuşuyor. Bunlar bağlantı ağırlıkları. Bu ölçüm, Jako’nun sözcüğü anlayıp anlamadığını göstermez.

## Tahminden sonraki ilk konum

[Cennet papağanları hareketli tüneğe inişlerini zamanlayabiliyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Yeni konum bilgisi tahmini iyileştirmek için ne zaman yetişiyor? 1.620 yapay yaklaşmanın yalnızca 540’ında öngörülen sınır geçişinden önce bir ölçüm daha geldi. Aynı 540 ölçüm bağımsız hesaplanan geçişten de önceydi.

![Konumlar giderek daha kaba yuvarlandığında her 72 örneğin sırasıyla 72, 72, 46, 12 ve 2 tanesinde değişimin yönü belirlenebildi.](first-report.svg)

Bu düz yaklaşma örneğinde dalın başlangıç konumu dışında önceki hareketi biliniyor. Yuvarlanmış 100 milisaniyelik ölçümlerden olası başlangıç konumlarını çıkardık. Ardından yeni ölçümle uyumlu en küçük ivme değişimini kullandık. Değişimin sıfır olması hâlâ mümkünse ilk tahmini koruduk.

Uzun çizgiler yönü belirlenebilen 204 değişimi, kısa çizgiler kalan 156 değişimi gösteriyor. Grafiğe girmeyen 180 örnekte ivme değişmedi ve ilk tahmin korundu. 540 örneğin tamamında ortalama karesel hatanın karekökü süre için 0,317’den 0,277 milisaniyeye, yaklaşma hızı için 6,527’den 4,890 piksel/sn değerine düştü.

[`-FirstReport` ile verileri incele](tests/Measure-SupportEdge.ps1). Bu karşılaştırmada tahminden sonra ivmedeki farkın sabit kaldığını ve ölçümün ek gecikme olmadan ulaştığını varsaydık. Sonuçlar kuşun uçuşunu yönlendirmiyor.

## Kamera akışı değişince

[Afrika grilerinde nesne sürekliliği araştırması](https://pubmed.ncbi.nlm.nih.gov/9090138/) ve [*The Alex Studies* kitabının onuncu bölümü](https://ereader.perlego.com/1/book/1812692/16), bellekte kalanla o anda görülebileni ayırmamıza yardımcı oldu. Burada daha temel bir soruya baktık. Yeni bir kamera akışı önceki bir sözcüğe kanıt ekleyebiliyor mu?

Sözcük başlangıcını sıfır aldık. 6,25 saniye işaretinde yeni bir görüntü dizisi başlattık. Ardından yeni akıştan gelen iki gecikmiş kare bir nesneyi doğruladı. Karelerin alınma zamanları 4,5 ve 5,75 saniyeydi. Görsel doğrulama sayacı önceki sözcüğe isabet yazmadı. Ancak sözcüğün nesneyle kurduğu bağ, sesin ne zaman tanındığına göre değişti.

| Sesin tanındığı an | Önceki bağlantı ağırlığı | Güncel ağırlık |
|---|---:|---:|
| Başlangıçta | 0 | 0 |
| Akış değiştikten sonra, görüntüler ulaşmadan | 0,617 | 0 |
| Görüntüler ulaştıktan sonra | 0,617 | 0 |

[Sözcük belleğinde](src/LanguageMemory.cs) iki yeri düzelttik. İşlenmeyi bekleyen sözcüklere yalnızca başladıkları kamera dizisinden doğrulama ekleniyor. Akış değiştikten sonra tanınan bir sözcük de yeni dizinin gecikmiş karelerinden düzeltme alamıyor.

[`-SeriesBoundary` ile 96 örneği incele](tests/Measure-SightForecast.ps1). Aynı örnekleri [önceki kaynakta](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/e0a231faba899fd3e51054fecfa5683f5f3068f5/jako-juli/jako/src/LanguageMemory.cs#L905-L911) da çalıştırdık. Fazladan kanıt eklenen sekiz örnek düzeldi. Kalan 88 örnekte sonuç değişmedi. Akış kesilmediğinde aynı gecikmiş doğrulamanın ağırlığı 0,617 olarak kaldı. Akış değişmeden önce 3,125 saniyede doğrulanan bir nesnenin 0,792 ağırlığı da korundu. Su ve komşu kuşla ilgili kanıtlar değişmedi. Bu sayılar modeldeki bağlantı ağırlıkları. Jako’nun sözcüğü anlayıp anlamadığını göstermiyor. Kayıtlı belleğe dokunmadık.

## Tek tahmin ve üç olasılık

[Cennet papağanlarının sallanan tüneğe inişleri incelendi](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Ayrı geometri hesabımızda](tests/ReturnedRailChecks.cs) ilk 100 milisaniyedeki hareketi sabit tuttuk. Dalın ivmesini ancak tahminden sonra değiştirdik. Kalan mesafe 2,94 piksel ve yaklaşma hızı 300 piksel/sn iken yuvarlamasız tahmin her seferinde 10 milisaniye ve 288 piksel/sn oldu.

| Yaklaşma yönünde ek ivme (piksel/sn²) | Referans süre (ms) | Sınırdaki göreli hız (piksel/sn) |
|---:|---:|---:|
| −400 | 9,932 | 292,055 |
| 0 | 10,000 | 288,000 |
| +400 | 10,070 | 283,887 |

Sonraki ivme değişiminin önceden bilindiği bir hesap da yaptık. Çeyrek piksel hassasiyetinde, ivmesi değişen 216 örnekte hız hatalarının karelerinin ortalamasının karekökü 10,024’ten 8,454 piksel/sn değerine düştü. Bunların 82’sinde hata arttı. Çünkü yuvarlama önceki tahmini iki yönde de saptırabiliyor.

[`-AfterReport` ile 1.620 örneğin tümünü incele](tests/Measure-SupportEdge.ps1). Referans hesap kuş ve dalın konumlarını ayrı ayrı izliyor. Ölçüm sınırı daldan 40 piksel uzakta. Sonuçlar temas öncesi göreli hareketle sınırlı. İnişi yönlendirmiyor.

## Aynı kare hangi sese ait?

[Pepperberg’in çalışmasında](https://pubmed.ncbi.nlm.nih.gov/16812572/) Afrika grisi Alex, iki nesnede sorulan özelliklerden hiçbirinin ortak olmadığını bildirebiliyordu. [*The Alex Studies* kitabının altıncı bölümünden](https://ereader.perlego.com/1/book/1812692/12) yazılım için şu ayrımı çıkardık. Bir şeyin görünmediğini söylemek için önce yeterli bir görüş gerekir. Gözlemin yarıda kesilmesi tek başına yokluk kanıtı vermez.

104,75 saniye işaretinde alınan belirsiz bir kare, 106. saniyede bitmesi gereken gözlemi kesti. İkinci ses 107. saniyede tanındı. Sıradaki net kare, modele sesin tanınmasından önce veya sonra ulaştı. Daha sonraki iki görüntüde aynı nesne vardı. Tabloda bu örnekteki doğrulama sayıları görülüyor.

| Net karenin alınma zamanı | [Önceki kaynak](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/69c1c49a848278fb92c03e7e5a53c70d8878b5ad/jako-juli/jako/src/SightForecast.cs#L531-L539), önce / sonra | [Güncel kaynak](src/SightForecast.cs), önce / sonra |
|---|---:|---:|
| 105,875 sn | 1 / 0 | 0 / 0 |
| 106 sn | 1 / 0 | 0 / 0 |
| 106,125 sn | 1 / 1 | 1 / 1 |

İlk iki satır artık **değerlendirmeye girmiyor**. Başarı ya da hata sayılmıyor. Yarım kalan gözlemin bitiş zamanı korunuyor. Bu sınırdan sonra başlayan ses için sınırı geçen yeni bir kare gerekiyor. İlk gözlem de puan almıyor.

[`-FailedOpening` ile 60 çifti incele](tests/Measure-SightForecast.ps1). Karenin ikinci sesten önce veya sonra işlenmesi artık sonucu değiştirmiyor. Geçerli başlangıcı olan 36 çiftin altısında nesne doğrulandı. Bu sayılar yapay örneklerin dağılımını gösteriyor. Jako’nun kavrama düzeyini ölçmüyor.

## Yaklaşmanın ne kadarını hesaba katmalı?

[Cennet papağanları hareketli bir tüneğe konarken zamanlamalarını ayarlayabiliyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Ayrı bir geometri hesabında, hareketli dala 40 piksel kala geçilen sınırı önceki konumlardan ne kadar iyi tahmin edebildiğimizi inceledik.

Kuşun ve dalın konumlarını yuvarlamak hesaplanan yavaşlamayı değiştirebiliyor. Düz bir yaklaşmada, son 75 milisaniye için yuvarlamanın tek başına yaratabileceği en büyük farkı hesapladık. Olası aralık sıfırı içeriyorsa ve aynı kesitte daha eski ölçüm varsa bunları da kullandık. Son mesafeyi en fazla bir ölçüm adımı kadar düzelttik. Tahminde sonraki konumları kullanmadık.

Çeyrek piksel hassasiyetinde 288 tahminin 126’sında daha eski ölçümler devreye girdi. Geçiş zamanı 66 örnekte iyileşti, 58’inde kötüleşti, ikisinde değişmedi. Tüm 288 örnekte ortalama karesel hatanın karekökü zaman için 0,449’dan 0,426 milisaniyeye, hız için 5,748’den 5,673 piksel/sn değerine düştü. Diğer dört hassasiyette ilk hesap korundu. [`-GridEntry` ile 1.440 karşılaştırmayı incele](tests/Measure-SupportEdge.ps1). Bu sonuç tek bir düz yaklaşma kesitiyle sınırlı. Tahminler uçuşu yönlendirmiyor.

## Geciken kare ve iki ses

[Alex, öğrendiği bir büyüklük ilişkisini yeni durumlarda kullanabiliyordu](https://pubmed.ncbi.nlm.nih.gov/1935007/). [*The Alex Studies* kitabının ilk bölümü](https://ereader.perlego.com/1/book/1812692/7) ilk karşılaşmanın katkısını ayrı incelememize esin verdi. Burada önce daha basit bir soru sorduk. İki duyudan gelen verilerin işlenme sırası değişince program karşılaşmayı kaçırabilir mi?

![Aynı kare bir örnekte ikinci ses tanınmadan önce, diğerinde tanındıktan sonra modele ulaşıyor.](capture-order.svg)

Daire, görüntünün alındığı 107. saniyeyi gösteriyor. Kare işareti görüntünün modele ulaştığı anı, baklava işareti ise ikinci sesin tanındığı 107,50 saniye işaretini gösteriyor. A’da görüntü hemen, B’de 107,75 saniyede ulaşıyor. Daha sonra 109. ve 111. saniyelerde alınan iki karede bir nesne görünüyor.

İlk gözlem 106. saniyede bitiyor. B örneğinde [önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/ac40409ecfeae438da127bc54aa1c0e2bce0063c/jako-juli/jako/src/SightForecast.cs#L474-L484) hâlâ bu gözlemin son karelerini beklediği için ikinci sesi atlıyordu. İki gözlem ve bir doğrulama yerine tek gözlem ve sıfır doğrulama kalıyordu.

[Güncellenen devre](src/SightForecast.cs) bir sonraki bağımsız sesin sayısal kimliğini ve zamanlarını kısa süre tutabiliyor. Sesin tanındığı an değişmiyor. Geç ulaşan bir kare, ancak **önceki aralık bittikten sonra ve en geç yeni sesin tanındığı anda** alınmışsa ikinci gözlemi başlatabiliyor. Kamera dizisi sıfırlanırsa bekleyen bilgi siliniyor. Bu geçiş için görüntü veya ses kaydı tutulmuyor.

[`-Successor` ile 54 çifti incele](tests/Measure-SightForecast.ps1). Her iki teslim sıralamasında da tamamlanan gözlemler, değerlendirilebilen hedefler, doğrulamalar ve görünme zamanının sınıflandırması aynı çıktı. Sesin belirli bir nesneyi öngörüp öngörmediği hâlâ deneyimle anlaşılacak.

## Yaklaşma hızı değişirse

[Hareketli dalın ayrı geometri hesabında](tests/ReturnedRailChecks.cs) hızı ve yavaşlamayı tahminden önceki aynı 75 milisaniyenin konumlarından çıkardık. İkinci hesapta yavaşlamanın 40 piksel sınırı içeri doğru geçilene kadar sabit kaldığını varsaydık. Tahmini yol sınırda duruyorsa veya sınıra varmadan geri dönüyorsa geçiş zamanı vermiyoruz.

Sınıra 2,343 piksel kala hesaplanan hız 284,06 piksel/sn idi. Hız sabit kalırsa süre 8,25 milisaniyeydi. Yavaşlamayı hesaba katınca 8,39 milisaniye ve geçişte 274,33 piksel/sn bulduk. Bağımsız hesap 8,43 milisaniye ve 272,91 piksel/sn verdi.

| Konum hassasiyeti | Zaman hatası (ms), sabit → değişken | Hız hatası (piksel/sn), sabit → değişken | 288 örnekte zaman hatası artanlar |
|---|---:|---:|---:|
| Yuvarlamasız | 0,299 → 0,046 | 9,56 → 1,27 | 0 |
| 1/256 piksel | 0,299 → 0,046 | 9,56 → 1,27 | 14 |
| 1/64 piksel | 0,300 → 0,054 | 9,59 → 1,35 | 38 |
| 1/16 piksel | 0,328 → 0,140 | 9,66 → 2,10 | 92 |
| 1/4 piksel | 0,526 → 0,449 | 10,20 → 5,75 | 130 |

Tabloda ortalama karesel hatanın karekökü veriliyor. [`-ChangingEntry` ile verileri incele](tests/Measure-SupportEdge.ps1). Çeyrek piksel hassasiyetinde on tahmin bir sonraki karenin ötesine uzandı. Bu değerleri olduğu gibi koruduk. [Sallanan tüneğe konan cennet papağanları üzerine araştırma](https://pubmed.ncbi.nlm.nih.gov/40260591/) göreli hareketi incelememize esin verdi. Bizim ölçüm sınırımız temastan önce geliyor. Tahminler uçuşu yönlendirmiyor.

## Bir sonraki kare gelmeden

[Şeftali yüzlü cennet papağanlarıyla yapılan araştırma](https://pubmed.ncbi.nlm.nih.gov/40260591/) hareketli tüneğe konmayı inceledi. Biz [ayrı bir simülasyonda](tests/ReturnedRailChecks.cs) daha basit bir soru sorduk. Kuşla dalın ekrandaki konumları arasındaki uzaklık ilk kez ne zaman 40 piksele düşecek? Bu sınır temas noktasından önce geliyor.

Bir örnekte 25 milisaniye arayla ölçülen son iki uzaklık 49,80 ve 42,34 pikseldi. Buradan hesaplanan yaklaşma hızı 298,32 piksel/sn. Son 75 milisaniyedeki konumlara ikinci dereceden bir eğri uydurunca 284,06 piksel/sn bulduk. Bu iki hızın sabit kaldığını varsayarsak sınıra sırasıyla 7,86 ve 8,25 milisaniye kalıyor. Kesintisiz hesaplanan referans yolda geçiş 8,43 milisaniye sonra gerçekleşti. O sırada hız 272,91 piksel/sn’ye düşmüştü.

![Beş farklı konum hassasiyetinde zamanlama hatası. B her grupta A’dan daha düşük hata veriyor. C sonraki kareyi de kullanıyor.](entry-forecast.svg)

**A** son iki uzaklığı kullanıyor. **B** son 75 milisaniyedeki göreli konumlardan anlık hızı hesaplıyor. **C** sınırın içinden bir ölçüm geldikten sonra iki kare arasındaki geçiş zamanını hesaplıyor. A ve B yeterli veri oluştuğunda sınır dışındaki her ölçümle yeni bir tahmin veriyor. Sonuncusunu puanlıyoruz. Yatay eksende sıfır, yuvarlama yapılmadığını gösteriyor.

1.440 yapay yaklaşmada B’nin ortalama karesel hatasının karekökü her hassasiyet düzeyinde daha düşüktü. Yine de tek tek baktığımızda 114 yaklaşmada A daha isabetliydi. Çeyrek piksel hassasiyetinde 288 ölçümün 16’sında ilk iç konum bildirimi, referans geçişten **daha erken** geldi. Fark 0,615 milisaniyeye kadar çıktı. Yuvarlama bir ölçümü sınırın öteki tarafına taşıyabiliyor.

[`-BeforeEntry` ile verileri incele](tests/Measure-SupportEdge.ps1). Son iki sütun, kalan uzaklığı yuvarlamanın etkisini hız tahmininin ve sonradan değişen hızın birleşik etkisinden ayırıyor. Geçiş aralığı kesinleşmeyen 76 ölçüm işaretli. Tahminler uçuşu yönlendirmiyor.

## Tanıdık sahne geri gelince

[*The Alex Studies* kitabının onuncu bölümü](https://ereader.perlego.com/1/book/1812692/16) ve [gri papağanlarda gizlenen nesneler üzerine araştırma](https://pubmed.ncbi.nlm.nih.gov/9090138/), araya başka görüntüler girdiğinde bellekte ne kaldığını düşünmemize yol açtı. Biz burada nesne sınıfları hakkında yapılan tahminleri karşılaştırıyoruz. Bu ölçüm, Jako’nun gizlenen belirli bir nesneyi tanıdığını göstermiyor.

Bir ses ilk ortamda iki nesne sınıfının da görüneceğine işaret ediyordu. Sonraki ortamda ise ikisi de beklenmiyordu. İlk ortam geri gelince eski deneyime ne kadar ağırlık verilmeli? İlk deneyimden gelen tahmin her iki sınıf için %75, son deneyimden gelen tahmin %25 olsun. İlk nesne iki karede doğrulanıyor. İkincisi yalnızca bir karede seçilebiliyor.

[Tahmin modeli](src/SightForecast.cs) daha önce doğrulanan nesneye dayanarak ilk ortamın ağırlığını 0,50’den 0,70’e çıkarıyordu. İkinci nesne gerçekten yoksa tam karşılaştırma ağırlığı 0,50’de bırakacaktı. Şimdi [panel](src/CareReading.cs) olası aralığı gösteriyor. İlk nesnenin doğrulandığı kendi kaydına işleniyor. Hem sözcüğe özgü hem genel ağırlıklar eksiksiz bir karşılaştırmaya kadar korunuyor.

[`-PartialReturn` ile 108 dönüşü incele](tests/Measure-SightForecast.ps1). Araya bir veya iki sahnenin girdiği, ilk görüntünün geç geldiği ve üç farklı öğrenme geçmişinin kullanıldığı örnekler var. 60 örnekte en az bir hedef belirsiz kaldı. Tahmin dışındaki bir nesnenin anlık görünmesi öğrenmeyi engellemedi.

## Bir nesne belirsizse

[Alex, iki nesnenin ortak bir özelliği olmadığını bildirebiliyordu](https://pubmed.ncbi.nlm.nih.gov/16812572/). [*The Alex Studies* kitabının altıncı bölümünden](https://ereader.perlego.com/1/book/1812692/12) yola çıkarak Jako için daha dar bir soru sorduk. Bir nesne yalnızca tek karede seçilebildiyse elimizde ne kadar kanıt var?

Tanıdık bir sesle tanıdık bir ortam ilk kez bir araya geliyor. Model, sesin başka bir ortamdaki geçmişine dayanarak iki nesne sınıfının her birine %75 görünme olasılığı veriyor. Yalnızca ortama bakınca tahmin %50. İlk nesne iki ardışık karede doğrulanıyor. İkincisi tek karede beliriyor.

| İkinci nesnenin olası durumu | Ses bilgisi aktarılınca ortalama karesel hata | Yalnızca ortam |
|---|---:|---:|
| Doğrulandı | 0,0625 | 0,25 |
| Yoktu | 0,3125 | 0,25 |

[Tahmin modeli](src/SightForecast.cs) daha önce belirsiz nesneyi hesaptan çıkarıyor ve aktarıma verdiği ağırlığı 0,50’den 0,60’a yükseltiyordu. Şimdi ilk nesnenin kendi kaydı güncelleniyor. İki güvenilirlik modeli de önceki ağırlığını koruyor. Tekrarlar ilk karşılaşmanın yerini alamıyor. [Panelde](src/CareReading.cs) eksik gözlemleri de içeren ortalama hata farkı bu örnekte −0,1875 ile +0,0625 arasında. Hangi tahminin daha iyi olduğu belirsiz.

[`-Glimpse` ile 108 örneği incele](tests/Measure-SightForecast.ps1). 60 örnekte en az bir hedef belirsiz kaldı. 24 örnekte fark hem pozitif hem negatif olabiliyordu. Tahminin dışında kalan bir nesnenin bir anlığına görünmesi öğrenmeyi engellemedi. Bu sayılar yapay örneklere ait. Yalnız eksiksiz karşılaştırmalardan öğrenmek, kolay seçilen sahnelere daha fazla ağırlık verebilir.

## Sınır geçilirken dal hangi yöne gidiyordu?

Dal iki kare arasında yön değiştirebilir. [Yapay bir yaklaşmada](tests/ReturnedRailChecks.cs) saniyede 40 ölçüm aldık. Aralarında 25 milisaniye olan iki ölçümde dala uzaklık 46,5 ve 39,75 pikseldi. Uzaklık ilk kez ne zaman 40 piksele düşmüş olabilir?

1/16 piksellik yuvarlamayı hesaba kattık. Yaklaşma hızının tahminden sonra değişebildiğini ve bu örnekte 130 ile 460 piksel/sn arasında kaldığını varsaydık. İki uçtan ayrı ayrı hesaplanan zaman aralıkları 2,25 milisaniye boyunca örtüştü. Bu sürede dalın yatay hızı yaklaşık −6,57 ile −1,32 piksel/sn arasındaydı. 25 milisaniyenin tamamına baktığımızda yön bile belirsizdi. Bağımsız hesap −3,56 piksel/sn verdi.

| Ölçüm aralığı (piksel) | İki kare arasında yönü belirlenen | Geçiş anında yönü belirlenen |
|---|---:|---:|
| Yuvarlamasız | 202 | 266 |
| 1/256 | 202 | 264 |
| 1/64 | 198 | 230 |
| 1/16 | 150 | 166 |
| 1/4 | 4 | 4 |

[`-EntryBounds` ile her hassasiyet için 288 ölçümü incele](tests/Measure-SupportEdge.ps1). 1.440 ölçümün 76’sında geçiş aralığı, 434’ünde ise yön belirsiz kaldı. Belirlenen 930 yönün tümü bağımsız hesapla örtüştü. Bu hesap tek bir yaklaşma, parabolik dal hareketi ve belirtilen hız aralığını varsayıyor. Hız aralığını saniyede 640 örnekle kontrol ettik. [Cennet papağanlarının konma araştırması](https://pubmed.ncbi.nlm.nih.gov/40260591/) yön değişimini incelememize esin verdi. Piksel cinsinden hızlar bu simülasyona ait. Hesap uçuşu yönlendirmiyor.

## Son gözlemin etkisi ne kadar?

[*The Alex Studies* kitabının ilk bölümü](https://ereader.perlego.com/1/book/1812692/7) ve [Alex’in büyüklük ilişkisini yeni durumlarda kullanması](https://pubmed.ncbi.nlm.nih.gov/1935007/) yeni birleşimleri ilk karşılaşmada değerlendirme fikrini verdi. Bizim [daha basit tahmin görevimizde](src/SightForecast.cs) bir tahmin yalnızca sahneyi kullanıyor. Diğeri sesin başka bir ortamda neyi öngördüğünden yararlanıyor. Şimdiye kadar hangisi daha güvenilir çıktı?

Bir model hangi kaynağın daha güvenilir olduğunun sabit kaldığını varsayıyor. İkincisi bunun bir kez değişebileceğini hesaba katıyor. İkisi de yeni sonucu öğrenmeden önce tahminini yapıyor. Her gözlemde farklı bir sesin aktarılan tahmini 3/4, sahnenin tahmini 1/2. Tablo **üçüncü gözlemden önce** aktarıma verilen ağırlığı gösteriyor.

| İlk iki sonuç | Sabit ilişki | Bir kez değişebilen ilişki |
|---|---:|---:|
| Göründü, görünmedi | 0,429 | 0,391 |
| Görünmedi, göründü | 0,429 | 0,529 |
| İki kez göründü | 0,692 | 0,614 |

Başlangıçta hiç değişim olmamasına 1/2, k’ncı gözlemden sonra değişim olmasına 1/(2k(k+1)) olasılık verdik. Dört değer iki kaynağın olası değişimden önceki ve sonraki ağırlıklarını izliyor. Aynı gözlemdeki bütün hedefler birlikte tek güncellemeye katılıyor.

Altı sonuçtan oluşan 64 olası dizinin 37’sinde ikinci model daha az, 27’sinde daha çok yanıldı. Tüm dizilerde ortalama karesel hatası biraz daha yüksekti. İkinci modelde 0,26389, sabit modelde 0,26354 çıktı. [768 ölçümü `-Order` ile dışa aktar](tests/Measure-SightForecast.ps1). Her dizi altı adımda, hem tek hem iki hedef sınıfıyla ölçüldü. İki hesap da karşılaştırma için tutuluyor ve hareket seçimine girmiyor.

## Dalın yönü belirsiz kaldığında

[Sevda papağanlarının inişlerini inceleyen çalışma](https://pubmed.ncbi.nlm.nih.gov/40260591/) yön değişimi çevresindeki hızı araştırmamıza esin verdi. [Ayrı geometri hesabında](tests/ReturnedRailChecks.cs) kuşun 40 piksel sınırını geçtiği iki kare arasında dalın hangi yönde hareket ettiğinden ne zaman emin olabileceğimizi sorduk.

Önce kuş ve dal konumlarının iki eksende de yuvarlanabileceğini hesaba katıyoruz. Buna rağmen bir karede kuşun sınırın dışında, diğerinde içinde olması gerekiyor. Son 75 ms’deki dal konumlarından seçilen her üçlü, kare aralığının başında ve sonunda olası hızlar için birer aralık veriyor. Bu aralıkların kesişimini alıyoruz. Parabol boyunca hız doğrusal değiştiği için her iki uçta da aynı işaretin kesin olması gerekiyor.

| Konum hassasiyeti | Yön belli | Geçiş belirsiz | Geçiş belli, yön belirsiz |
|---|---:|---:|---:|
| Tam hassasiyet | 202 | 0 | 86 |
| 1/256 px | 202 | 0 | 86 |
| 1/64 px | 198 | 0 | 90 |
| 1/16 px | 150 | 12 | 126 |
| 1/4 px | 4 | 64 | 220 |

[Beş hassasiyetteki 1.440 ölçümü `-Direction` ile dışa aktar](tests/Measure-SupportEdge.ps1). Bu yapay uçuşlarda bildirilen bütün yönler bağımsız hesapla eşleşti. Boş değer belirsizlik anlamına geliyor. Hesap eşzamanlı ve eşit aralıklı ölçümlerle tek bir sınır geçişi varsayıyor. Uçuşu yönlendirmiyor.

## Konumun kesirli kısmı nerede kaybolabilir?

Windows’ta [Juli’nin yayın kodu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/src/main/app.ts#L464-L468) [dalın iki ucunu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/src/main/logic/habitat.ts#L244-L275) `dipToScreenPoint` ile dönüştürüyor. [Projede belirtilen Electron sürümünde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/7b0fb187eaf83e8e0991b019527536c3818d0db3/jako-juli/juli/app/package.json#L25) [giriş dönüştürücüsü](https://github.com/electron/electron/blob/v45.6.2/shell/common/gin_converters/gfx_converter.cc#L26-L44) iki koordinatı da [Windows ekran dönüşümünden](https://github.com/electron/electron/blob/v45.6.2/shell/browser/api/electron_api_screen.cc#L165-L189) **önce** tam sayıya yuvarlıyor. [Jako konumları sayı olarak okuyor](src/NeighbourHabitat.cs#L197-L204) ama kaybolan kesri geri getiremiyor.

[Giriş yuvarlamasını yeniden hesaplayan örnekte](tests/Measure-PerchRounding.ps1) cihazdan bağımsız bir piksel (DIP) genliğinde hareketi iki yönde ve 16 başlangıç konumunda inceledik. Sıfırdan farklı 512 adımın 384’ü kayboldu, 128’i bir birimlik adıma dönüştü. Örneğin 600 → 600,4375 → 600,75 dizisi 600 → 600 → 601 oldu. Bu hesap yalnızca girişteki yuvarlamayı inceliyor. Canlı dalın konumu ve ekran ölçeği bu ölçüme dahil değil.

## Yeni bir ortamda ses ne zaman işe yarıyor?

[Alex’in göreli büyüklük ilişkisini yeni durumlarda kullanması](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [*The Alex Studies* kitabının ilk bölümü](https://ereader.perlego.com/1/book/1812692/7) yeni bir birleşimi henüz tekrarlanmadan değerlendirme fikrini verdi. Biz daha dar bir soru sorduk. Tanıdık bir sesi de hesaba katınca bir nesnenin görünme olasılığını yalnızca sahneye bakarak yaptığımızdan daha iyi tahmin edebiliyor muyuz?

[Oturum belleği](src/SightForecast.cs) başlangıçta [başka sahneden aktarılan tahmine](#bir-sesle-bir-sahne-ilk-kez-buluştuğunda) ve sahnenin kendi tahminine eşit ağırlık veriyor. Her tamamlanmış gözlemi puanladıktan sonra iki ağırlığın oranını, iki tahminin gerçekleşen sonuca verdiği olasılıkların oranıyla çarpıyor. Birden çok hedef varsa bu oranların geometrik ortalamasını alıyor. Böylece tek gözlem belleği bir kez güncelliyor. [Panel](src/CareReading.cs) son kullanılan ağırlığı ve ortalama karesel hataları gösteriyor.

Aşağıdaki her satırda farklı bir ses var. Her birinde aktarılan tahmin 3/4, sahnenin tahmini 1/2. Her tahminde yalnızca önceki sonuçlar kullanılıyor.

| Gözlem | Aktarımın ağırlığı | Tahmin | Hedef | Sonraki ağırlık |
|---:|---:|---:|---|---:|
| 1 | 0,500 | 0,625 | Var | 0,600 |
| 2 | 0,600 | 0,650 | Yok | 0,429 |
| 3 | 0,429 | 0,607 | Yok | 0,273 |

Bu sonuç dizisini üç farklı sesle daha tekrarlayınca ortalama karesel hata 0,296 oluyor. Sabit eşit ağırlıklarla hata 0,307. Yalnızca sahneyi kullanmak ise 0,250 ile daha iyi sonuç veriyor. [864 ilk karşılaşmayı `-Trust` ile dışa aktar](tests/Measure-SightForecast.ps1). Burada yalnızca tahmin başarısını ölçüyoruz. Hareket seçiminde bir değişiklik yok.

**Sıra önemli mi?** Hedefin üç kez görünüp ardından üç kez görünmediği dizide ortalama hata 0,2765. Sırayı ters çevirince hata 0,2778 oluyor. İki dizide de son aktarım ağırlığı 0,2967. Tahminler gözlem sırasından etkileniyor. Yalnızca son ağırlığa bakarak ilişkinin güçlendiğini veya zayıfladığını söyleyemiyoruz.

## Dal hangi yöne hareket ediyor?

[Sevda papağanları hareketli bir tüneğe konacakları anı ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Yapay geometride](tests/ReturnedRailChecks.cs) dal bir piksel uzaklaşıyor, 1.600 ms’de yön değiştiriyor ve 1.700 ms’de başladığı noktaya dönüyor. Konumu zamanla bir parabol çiziyor. Pozitif hız dalın yaklaşan kuştan uzaklaştığını gösteriyor.

![Dalın anlık hızı 1600 ms’de eksiye dönüyor. Önceki 25 ms’nin ortalaması 1612,5 ms’ye kadar artı kalıyor.](perch-reversal.svg)

Kesintisiz çizgi anlık hızı, kesikli çizgi son 25 ms’deki yer değiştirmeden hesaplanan ortalama hızı gösteriyor. Örnekte kuşla dal arasında 40 piksel kaldığı anda bu iki değer **−1,00 ve +1,50 px/s**. Kuşun izdüşümde dala doğru hızı 247,86 px/s. Dalın o anki hızını hesaba katınca aradaki mesafe saniyede 248,87 piksel azalıyor.

576 ölçümün 192’sinde ortalama hız ters yön gösterdi. Bunlar 24 uçuş yolundan alınan tekrarlı ölçümler. Son 75 ms’nin konumlarına bir parabol uydurduğumuzda tam hassasiyette 288 ölçümün tamamında, çeyrek piksele yuvarlanan konumlarda ise 288 ölçümün 268’inde yön doğru çıktı. Konumlar yuvarlandığında parabol hesabı 40 Hz’de 96 ölçümün 12’sinde, 80 ve 160 Hz’de ise 96’şar ölçümün dördünde yönü yanlış verdi. [Ölçümleri `-TurningGate` ile dışa aktar](tests/Measure-SupportEdge.ps1). Bu tahminler uçuşu yönlendirmiyor. Canlı sürümdeki bir sıçramanın nedenini bu sonuçlardan çıkaramayız.

## Bir sesle bir sahne ilk kez buluştuğunda

[*The Alex Studies* kitabının ilk bölümü](https://ereader.perlego.com/1/book/1812692/7) ve [Alex’in göreli büyüklük ilişkisini yeni durumlarda kullanabilmesi](https://pubmed.ncbi.nlm.nih.gov/1935007/) ilk karşılaşmayı sonraki tekrarlardan ayrı değerlendirme fikrini verdi. Burada daha dar bir soruyu ele aldık. Tanıdık bir ses başka bir ortamda neyin görüneceğini öngörmeye yardımcı olabilir mi?

![Hedef A’da bir kez, B’de x sesinin ardından iki kez görünüyor. A’da ilk kez duyulan x için tahmin beşte üç.](first-pair.svg)

A ve B başlangıçta görülen nesne sınıfını, küçük harfler sesleri gösteriyor. Dolu daire başka bir hedef sınıfın sonradan göründüğünü, boş daire ise görünmediğini belirtiyor. [Model](src/SightForecast.cs) az sayıda gözlemin kesin sonuç vermemesi için olasılıkları hesaplarken var ve yok sayılarına birer tane ekliyor.

A’da hedef dört gözlemin birinde göründü. Düzeltmeyle tahmin 1/3 oldu. B’de dört gözlemin ikisinde göründü ve tahmin 1/2 oldu. İki görünüm de x sesini izlediği için B’de x duyulduğunda tahmin 3/4. Böylece B’de x duyulduğunda görünme olasılığının görünmeme olasılığına oranı üç katına çıkıyor. Aynı çarpanı A’daki orana uygulayınca tahmin 1/3’ten **3/5’e** yükseliyor. Daha basit bir tahmin yine de daha az yanılabilir.

| A’da ilk x | Birleşik tahminin karesel hatası | Yalnız A | B’de x | B’de tüm sesler |
|---|---:|---:|---:|---:|
| Hedef göründü | 0,16 | 0,4444 | 0,0625 | 0,25 |
| Hedef görünmedi | 0,36 | 0,1111 | 0,5625 | 0,25 |

Yalnızca oturumdaki ilk tamamlanmış gözlem yeni birleşim sayılıyor. Görüş kesildiğinde dizi kopuyor, önceki birleşimlerin kaydı korunuyor. Belirsiz hedefler puanlanmıyor. Birden çok hedef tek gözlemin ağırlığını paylaşıyor. [Panel](src/CareReading.cs) ortalama hataları gösteriyor. [288 yapay örneği `-FirstPair` ile dışa aktar](tests/Measure-SightForecast.ps1). Bu sonuçlar bir sözcüğün anlamının kavrandığını göstermez.

## Dala olan mesafe ne hızla kapanıyor?

[Sevda papağanları sallanan bir tüneğe yaklaşırken zamanlamalarını ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). [Ayrı geometri hesabında](tests/ReturnedRailChecks.cs) dal, kalkıştan 1,5 saniye sonra hareket etmeye başlıyor. Uçuş hesabına 25 ms arayla sekiz konum bilgisi geliyor. Her yeni bilgi önceki yolu değiştirmeden o ana kadarki bölümü saklıyoruz. Dala 40 piksel kaldığı anı giriş sayıyoruz.

Başlangıç hızı 475 px/s, derinlik sabit. Dalın hızı pozitifse dal uzaklaşıyor. Son sütunda aynı uçuş için dalın 25 ms eski konumunu kullandığımızda giriş zamanının ne kadar saptığını görüyoruz.

| Dal (px/s) | Giriş (ms) | Kuşun dala doğru hızı (px/s) | Mesafenin kapanma hızı (px/s) | Zaman hatası (ms) |
|---:|---:|---:|---:|---:|
| −6 | 1598,750 | 251,702 | 257,702 | +0,583 |
| 0 | 1601,086 | 250,141 | 250,141 | 0 |
| +6 | 1603,548 | 248,521 | 242,521 | −0,618 |

Dal da kuşa doğru hareket ediyorsa aradaki mesafe kuşun hızından daha hızlı kapanıyor. [864 ölçümü `-MovingGate` ile dışa aktar](tests/Measure-SupportEdge.ps1). Bunlar uçuşu yönlendirmeyen yapay ölçümler. Canlı oturumda bir görüntünün gerçekten gecikip gecikmediğini bu hesaptan çıkaramayız.

[Juli’nin yayın kodu](../juli/app/src/main/app.ts#L464-L468) iletiye yayın zamanını ekliyor ve [dalın iki ucunu sahnenin anlık durumundan alıyor](../juli/app/src/main/logic/habitat.ts#L244-L275). [Jako’nun okuyucusu](src/NeighbourHabitat.cs#L197-L204) iletinin yaşını kontrol ediyor. Yalnız bu alanlardan dal uçlarının tam ne zaman ölçüldüğünü belirleyemiyoruz. 25 ms gecikmeyi yalnızca hesapta biz oluşturduk.

## Eski sahneye ne kadar ağırlık verilmeli?

[*The Alex Studies* kitabının 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) ve [Alex’in göreli büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) karşılaştırma koşulunu değiştirme fikrini verdi. Burada aynı sesten sonra aynı nesnenin belirme olasılığı sahneye göre değişiyor. Yalnızca tahmin başarısını ölçüyoruz.

[Oturum içindeki bellek](src/SightForecast.cs) başlangıçta önceki ziyaretle en son sahneye eşit ağırlık veriyor. Geçmiş gözlemlerin karesel hataları toplamına (ağırlık − ½)² ekleyip bu toplamı en aza indiren ağırlığı buluyor. Her tamamlanmış gözlem bir kez sayılıyor. O gözlemdeki bütün nesnelerin hataları sonuçtan önce sabitlenen ağırlıkla hesaplanıp ortalaması alınıyor. Araya tek sahne girmesiyle birden çok sahne girmesi için ayrı ağırlıklar öğreniliyor. Sözcükleri birbirinden ayırmayan karşılaştırma da kendi ağırlığını öğreniyor.

Önceki ziyaretin tahmini ¾, en son sahneninki ¼ olsun. Örnekte nesne iki kez görünüyor ve sonra görünmüyor.

| Dönüş | Önceki ziyaretin ağırlığı | Tahmin | Sonuç | Karesel hata |
|---:|---:|---:|---|---:|
| 1 | 1/2 | 1/2 | Var | 1/4 |
| 2 | 7/10 | 3/5 | Var | 4/25 |
| 3 | 5/6 | 2/3 | Yok | 4/9 |
| 4 | 9/14 | 4/7 | Yok | 16/49 |

Dördüncü sonuçtan sonra ağırlık tekrar ½ oluyor. [İzleme paneli](src/CareReading.cs) son kullanılan ağırlığı ve ortalama hataları gösteriyor. [288 yapay örneği `-Blend` ile dışa aktar](tests/Measure-SightForecast.ps1). Bu puanlar hareket seçimine girmiyor.

## Sabit bir sürede giriş hızını ölçmek

Ayrı bir geometri hesabında ilk tahminden sonra dal yer değiştiriyor. İzdüşümdeki giriş hızını dalın sabit kaldığı eşlenik yolla karşılaştırıyoruz. [Yeni hesap](tests/ReturnedRailChecks.cs) başlangıçtaki sınırın içinde ölçülen ilk kareyle biten 75 milisaniyeyi kullanıyor. Her eksene bir parabol uydurup türevini, iki kare arasındaki doğrusal geçişten bulduğumuz aynı giriş anında alıyoruz.

Tablo **hız farkı** için karekök ortalama kare hatasını (RMSE) px/s cinsinden gösteriyor. Her satırda konumları çeyrek piksele yuvarlanmış 288 çift var.

| Ölçüm sıklığı | İki kare | Üç kare | 50 ms | 75 ms |
|---:|---:|---:|---:|---:|
| 40 Hz | 6,33 | 6,34 | 6,42 | 4,59 |
| 80 Hz | 10,39 | 11,43 | 6,74 | 4,84 |
| 120 Hz | 18,75 | 21,60 | 6,33 | 4,32 |
| 160 Hz | 24,62 | 31,48 | 6,61 | 4,12 |

160 Hz ile ölçülen yatay bir yaklaşmada hesaplanan gerçek hız farkı 5,79 px/s idi. Konumları yuvarlayınca aynı iki uçuş için iki kareyle 40 px/s, 75 ms ile 5,89 px/s bulduk.

Yuvarlanan 1.152 çiftin 292’sinde 75 ms, iki kareden daha kötü sonuç verdi. Tam hassasiyette her ölçüm sıklığında üç karenin toplu hatası 75 ms’den daha düşüktü. [İki hassasiyet düzeyini `-Span` ile dışa aktar](tests/Measure-SupportEdge.ps1). [Sallanan tüneğe yaklaşan sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) zamanlamayı incelememize esin verdi. 75 ms bu geometriye özgü bir mühendislik tercihi. Bu hesap canlı sürümdeki bir sıçramanın nedenini belirleyemez.

## Araya birkaç sahne girdiğinde

[*The Alex Studies* kitabının 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) ve [Alex’in göreli büyüklük çalışması](https://pubmed.ncbi.nlm.nih.gov/1935007/) bir ipucunu sabit tutup karşılaştırmayı değiştirme fikrine kaynak oldu. Burada ipucu bir ses. Başlangıçta görünen tek nesne sınıfı sahneyi tanımlıyor. Tahmin edilen sonuç, başka bir sınıftan nesnenin daha sonra görünmesi.

[Oturum belleği](src/SightForecast.cs) artık her başlangıç sınıfı için son karşılaşmadaki tahmini saklıyor. Karşılaştırma için farklı sesler duyulması ve aranan nesnenin bazen görünüp bazen görünmemesi gerekiyor. Yeni karşılaşmada yeterli kanıt olmasa bile eski karşılaşma onun yerine kullanılmıyor. Gözlem kesilirse bağlantı kopuyor. Sesin çözümlenmesi tamamlanana kadar çekilmiş bir kare geç ulaşırsa sonuç değerlendirilmeden önce başlangıç sınıfını düzeltebiliyor.

A sahnesinde aynı ses iki kez duyuldu ve ikisinde de ardından nesne göründü. En son sahnede bu ses bir kez duyuldu, ardından nesne görünmedi. Aradaki diğer sahnelerde ses hiç duyulmamış olabilir. A geri geldiğinde her iki olası sonuca başlangıçta birer gözlem ekleyen hesap, A için 3/4 ve en son sahne için 1/3 olasılık veriyor. Karesel hata ne kadar küçükse tahmin o kadar iyi.

| A’ya dönüşte ilk sonuç | A’daki geçmişle hata | Son sahnedeki geçmişle hata |
|---|---:|---:|
| Nesne göründü | 0,0625 | 0,4444 |
| Nesne görünmedi | 0,5625 | 0,1111 |

[Panel](src/CareReading.cs) her sahnedeki sözcükleri ayırmadan yapılan tahminin hatasını da gösteriyor. Bu uzun dönüşler A → B → A dizisinden ayrı değerlendiriliyor. [`-Distant` ile alınabilen 256 yapay örnekte](tests/Measure-SightForecast.ps1) araya 2, 3, 6 veya 13 sahne giriyor. Bu ölçüm, oturum içinde öğrenilen bağların hatırlanmasını inceliyor. Sözcüğün anlamının kavrandığını göstermiyor.

## Giriş hızı neden farklı görünebilir?

Derinlik değişmeden 475 piksel/sn hızla başlayan bir yaklaşmada dal, birinci saniyede 1,5 piksel ileri kaydı. Uçuş yolunun izdüşümü ilk hedefin yüzde 5 sınırını 4,037 milisaniye erken geçti. Sınırdan geçiş hızı 5,794 piksel/sn arttı. İki yolu da ilk uçuşun sınırı geçtiği anda ölçtüğümüzde fark yalnızca 2,587 piksel/sn idi. Kalan 3,207 piksel/sn fark, erken geçişin frenlemenin başka bir anına denk gelmesinden kaynaklandı.

40 Hz’de iki kareyle tahmin edilen hız farkı 22,405 piksel/sn çıktı. Yalnızca ölçüm zamanını yarım kare kaydırınca 2,591 piksel/sn oldu. [Ayrı geometri çalışmasında](tests/ReturnedRailChecks.cs) sınırın içine girilen ilk kare ve ondan önceki iki konumdan geçen ikinci dereceden bir eğriyi de denedik.

![Üç konumla yapılan hız tahmininde ölçüm sıklığı artınca sürekli eğride hata düşüyor, çeyrek piksele yuvarlanan konumlarda ise artıyor.](gate-sampling.svg)

Grafikte **giriş hızındaki değişimin** ortalama karesel hatasının karekökü logaritmik ölçekte gösteriliyor. Yeşil daireler sürekli konumları, turuncu kareler 0,25 piksele yuvarlanmış konumları temsil ediyor. Her noktada 288 karşılaştırma var. Ölçüm aralığı kısaldıkça yuvarlama hatasının hıza etkisi büyüyor.

[1.728 karşılaştırmayı `-Sampling` ile çıkar](tests/Measure-SupportEdge.ps1). [Şeftali yüzlü sevda papağanları hareketli bir tüneğe yaklaşırken hızlarını ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Piksel değerleri yalnızca geometriden geliyor. Bu tahmini uçuş denetimine bağlamadık. Sonuçlar çalışan sürümde görülen bir sıçramanın nedenini tek başına açıklamıyor.

## Sözcük mü sahne mi?

[*The Alex Studies* kitabının 14. bölümü](https://ereader.perlego.com/1/book/1812692/20) öğrenme koşullarını ele alıyor. [İki Afrika grisiyle yapılan ortak dikkat çalışmasında](https://pubmed.ncbi.nlm.nih.gov/8858848/) kuşlar tam etkileşim koşulunda adları öğrendi. Kısıtlı etkileşimde aynı başarı görülmedi. Bizim sorumuz daha dar. Tanıdık bir sahne geri geldiğinde hangi sözcüğün duyulduğunu bilmek tahmine katkı sağlıyor mu?

B’den sonra A sahnesi geri geliyor. A’da X iki kez duyuldu ve ikisinde de ardından nesne göründü. B’de X yine iki kez duyuldu, ardından nesne hiç görünmedi. Her sahnede Y de dört kez duyuldu. Şimdi A’da tekrar X duyuluyor ve nesne görünüyor. İki olası sonuca başlangıçta birer gözlem eklediğimizde X için A’daki geçmiş 3/4, B’deki geçmiş 1/4 olasılık veriyor.

| Y’den sonra A ve B’de görünme sayısı | X ile A ve B’deki hata | Sözcükleri ayırmadan A ve B’deki hata |
|---|---|---|
| 1 ve 3 | 0,0625 ve 0,5625 | 0,25 ve 0,25 |
| 3 ve 1 | 0,0625 ve 0,5625 | 0,0625 ve 0,5625 |

İkinci satırda sözcüğü hesaba katmadığımızda da eski sahne aynı ölçüde avantajlı görünüyor. [Yeni karşılaştırma](src/SightForecast.cs), sonuç belli olmadan hesaplanan dört tahmini tam olarak aynı dönüşlerde değerlendiriyor. [Panel](src/CareReading.cs) ortalama karesel hataları gösteriyor. [256 örneği `-ReturnControl` ile çıkar](tests/Measure-SightForecast.ps1). Bu sonuçlar tek başına sözcüğün anlamının öğrenildiğini göstermez.

## Dal yer değiştirince yaklaşma süresi

[Şeftali yüzlü sevda papağanları yaklaşma zamanını sallanan tüneğe göre ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Bizim kullandığımız izdüşümde dal küçük bir miktar kaydığında ayakların tam olarak ne zaman hizalandığı belirsizleşse bile yaklaşma süresi ölçülebiliyor.

[Bağımsız bir gözlemci](src/FlightTiming.cs) ilk hedefin çevresindeki çembere ilk giriş anını ölçüyor. Çemberin yarıçapı başlangıç uzaklığının yüzde 5’i. Çarpışma hesabından sonra ekranda gösterilen konumları kullanıyor. İnişin aynı destek üzerinde tamamlanması gerekiyor. Dalın geç kayması, ölçümde kopukluk veya ilk hedeften 1,5 pikselden fazla uzaklaşma ölçümü geçersiz kılabiliyor. Sonuç [uçuş denetimine](src/RoomTravel.cs) aktarılmıyor.

[120 yapay yaklaşmada](tests/ReturnedRailChecks.cs) panel için 72 ölçüm geri kazanıldı. 24 sabit hedefte ve 1,51 piksel kaymanın olduğu 24 örnekte ek ölçüm oluşmadı. 40 Hz’de bu 72 örneğin sürekli eğriden en büyük sapması 0,284 milisaniyeydi. [Süreleri `-Timing` ile karşılaştır](tests/Measure-SupportEdge.ps1). Ekrandaki hareketin akıcı olup olmadığı ayrı bir soru.

## Hangi parmaklar birlikte yanıt veriyor?

[*The Alex Studies* kitabının 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) ve [Alex’in göreli büyüklük çalışması](https://pubmed.ncbi.nlm.nih.gov/1935007/) tek tek ipuçlarını denetim altında tutarak ilişkiyi değiştirme fikrine kaynak oldu. Burada istatistiksel bir soruyu ele aldık. İki sinyalin birlikte görülmesi, tek tek görülme sıklıklarına ne ekliyor?

Aynı parmak grubu ilk yanıtı verdikten sonra geriye kalan her çift için 125 ms içinde dört olasılık var. Hiçbiri yanıt vermeyebilir, yalnızca biri, yalnızca diğeri ya da ikisi birden yanıt verebilir. İkisinin aynı anda yanıt vermesi gerekmiyor. [Bellek](src/ToeSequence.cs) gözlenen birleşimleri tekil olasılıkların çarpımıyla karşılaştırıyor. Dört olasılığa başlangıçta yarımşar gözlem eklemek iki modelde de tekil olasılıkları eşit tutuyor. Üç çift izlense bile tamamlanan her olay bir kez sayılıyor. Ölçüm kesilirse o gözlem geçersiz kalıyor.

A ve B parmaklarını düşünelim. İlk dizide ikisi de 1. ve 3. gözlemde yanıt veriyor. İkinci dizide A yine 1. ve 3. gözlemde, B ise 2. ve 4. gözlemde yanıt veriyor. Her parmak iki dizide de ikişer kez yanıt verdi. Beşinci gözlemde ikisinin birlikte yanıt verme olasılığını ortak model ilk dizi için 5/12, ikinci dizi için 1/12 hesaplıyor. Bağımsız model iki dizide de 1/4 buluyor.

| Dengeli dört örnekten sonraki gözlem | Bağımsız tahminin hatası | Ortak tahminin hatası |
|---|---:|---:|
| Önceki ilişki sürüyor | 0,750 | 0,528 |
| İlişki tersine dönüyor | 0,750 | 1,194 |

[Panel](src/CareReading.cs) dört olasılığın hata kareleri toplamını olaylar üzerinden ortalıyor. Hesap, yeni sonucu öğrenmeden önce yapılıyor. [`-Pairs` ile alınabilen 192 yapay örnek](tests/Measure-ToeSequence.ps1) altı çifti de kapsıyor. Bu ölçümden kavram öğrenildiği sonucu çıkarılamaz.

## Tahminden sonra dal hareket edince

[120 yapay yaklaşmada](tests/ReturnedRailChecks.cs) dalı denetleyen kod ve bağımsız zaman ölçümü aynı uçuş yolunun izdüşümünü izledi. Dal sabitken ikisi de 24 ölçümün tamamını korudu. Dal −0,25, +0,25 veya +1,5 piksel kayınca dal denetimi 72 kaydın hepsini bıraktı. Bağımsız ölçüm ise 72’sinde de ilk hedefin yüzde 5 sınırına giriş süresini korudu ve hassas ayak hizası kaydını bıraktı. +1,51 pikselde iki yöntem de 24 kaydın hepsini eledi. Bu veri kaybının uçuşa etkisi henüz bilinmiyor.

Derinlik değişmeden 475 piksel/sn hızla başlayan bir yaklaşmada birinci saniyedeki +1,5 piksellik düzeltme, sınırdan geçişi 40 Hz’de 65. kareden 64. kareye taşıdı. Girişin olduğu kare aralığından hesaplanan hız 22,405 piksel/sn değişti. Eğrinin giriş noktasındaki yerel hız farkı ise 5,794 piksel/sn oldu. [İki tahmini `-Timing` ile çıkar](tests/Measure-SupportEdge.ps1). [Şeftali yüzlü sevda papağanları sallanan tüneğe yaklaşmalarını ayarlayabiliyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Piksel eşikleri bu geometriye özgü.

## Eski sahne geri gelince

[*The Alex Studies* kitabının 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) ve [Alex’in göreli büyüklük çalışması](https://pubmed.ncbi.nlm.nih.gov/1935007/) deneyimin yeni karşılaştırmalara nasıl taşındığını ele alıyor. Burada sözcükten sonra neyin görüneceğiyle ilgili daha dar bir tahmini inceliyoruz.

Başlangıçta A sınıfı görünürken iki sözcük dörder kez duyuluyor. İlk sözcükten sonra hedef nesne her seferinde beliriyor, ikinciden sonra hiç belirmiyor. B sınıfında ise sözcük başına iki örnek tam tersini gösteriyor. A geri geldiğinde ilk sözcük duyulursa [oturum belleğinde](src/SightForecast.cs) hedefin belirmesi için iki olasılık hazır. A’daki geçmiş 5/6, B’deki son deneyim 1/4 olasılık veriyor.

| A’ya dönüşte ilk sonuç | A geçmişiyle karesel hata | B geçmişiyle karesel hata |
|---|---:|---:|
| Hedef belirdi | 0,0278 | 0,5625 |
| Hedef görünmedi | 0,6944 | 0,0625 |

[Panel](src/CareReading.cs) yalnızca aynı dönüş için yapılan tahminleri karşılaştırıyor. Her sahneyi başlangıç görüntüsündeki tek nesne sınıfıyla ayırıyoruz. Görsel kanıt kesilirse, araya üçüncü bir sınıf girerse veya sözcük iki diziden birinde hiç duyulmazsa karşılaştırma yapılmıyor. Sözcük çözülene kadar alınan bir kare geç ulaşsa da başlangıç sınıfını düzeltebiliyor. Sonuç ancak puanlamadan sonra yeni dizinin parçası oluyor.

[512 yapay dizide](tests/SightForecastChecks.cs) örnek sayısını, sırasını, hedefle ilişkili sözcüğü, yeni sonucu ve görüntü gecikmesini değiştirdik. [Verileri `-Return` ile çıkar](tests/Measure-SightForecast.ps1). Bu karşılaştırma bağlam değiştiğinde tahminin ne kadar isabetli olduğunu gösterir. Sözcüğün anlaşıldığını kanıtlamaz.

## Bulunduğu derinlikteki hız

İki saniyelik yaklaşmanın bitmesine 250 milisaniye kala kavrama noktası 0,489 piksel geriye kaydı. Hız denetimi, yol uzunluğunu konuma çevirirken güzergâhın tamamındaki en dik eğimi kullanıyordu. Bu yüzden üç boyutlu hız oranı 2,79974’ten 2,80023’e çıktı ve 2,8 sınırını geçti. Yol yeniden hesaplanınca derinlik yönündeki hız 2,629 piksel/saniyeden neredeyse sıfıra düştü.

[Yeni hesap](src/GripClock.cs) kuşun bulunduğu aralığı kullanıyor. İki aralığın birleştiği noktada her iki eğimin büyüğünü denetliyor. İleri hareket ve engel açıklığı hâlâ yol boyunca kontrol ediliyor. Kayma 0,491 piksel olduğunda yalnızca ileri hız uygun görünüyor ama üç boyutlu hız gerçekten sınırı aşıyor.

[216 yapay düzeltmenin](tests/ReturnedRailChecks.cs) 72’sinde zamanlama zaten korunuyordu. Şimdi 72 örnek daha bu gruba katıldı. Kalan 72’sinde yolun yeniden hesaplanması gerekiyor. Düzeltilen örneklerde derinlik hızındaki en büyük sıçrama 3,520 piksel/saniyeden 0,000007’nin altına indi. [Verileri `-DepthGuard` ile çıkar](tests/Measure-SupportEdge.ps1). [Sevda papağanları sallanan bir tüneğe yaklaşırken uçuşlarını ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Buradaki sınır ve uzaklıklar simülasyona ait.

## Sahne değişince ilk tahmin

[Alex göreli büyüklük karşılaştırmasını yeni durumlara taşıyabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). *The Alex Studies* kitabının [9. bölümünden](https://ereader.perlego.com/1/book/1812692/15) daha dar bir soru çıkardık. Başlangıçta başka bir nesne sınıfı görünüyorsa duyulan sözcük, altı saniye içinde hangi yeni sınıfın belireceğini tahmin etmeye hâlâ yardımcı oluyor mu?

[Oturum belleği](src/SightForecast.cs) aynı gözlem dizisinden iki tahmin çıkarıyor. Biri duyulan sözcüğe dayanıyor, diğeri bütün sözcükleri birlikte değerlendiriyor. Başlangıç görüntüsünde tek sınıf olmalı. Önceki dizide karşılaştırılacak başka bir sözcük bulunmalı ve hedef sınıf bazen belirip bazen görünmemiş olmalı. Tahminler sonuçtan önce sabitleniyor. Sözcük çözülene kadar alınmış bir kare, geç ulaşsa bile başlangıcı belirleyebiliyor. Değişimden sonraki ilk uygun sonuç bir kez puanlanıyor ve yeni diziyi başlatıyor.

| Sözcük başına örnek | İlişki sürerse | İlişki tersine dönerse | Tüm sözcükler birlikte |
|---:|---:|---:|---:|
| 1 | 0,1111 | 0,4444 | 0,25 |
| 2 | 0,0625 | 0,5625 | 0,25 |
| 4 | 0,0278 | 0,6944 | 0,25 |
| 8 | 0,0100 | 0,8100 | 0,25 |

Karesel hata ne kadar küçükse tahmin o kadar iyi. [256 yapay dizide](tests/SightForecastChecks.cs) sözcük başına sekiz örnekten sonra model, eskiden hep gerçekleşen sonuca 0,9 olasılık verdi. İlişki tersine dönünce bu güvenin bedeli büyüdü. [Panel](src/CareReading.cs) yeterli veri oluştuğunda oturumdaki karşılaştırmayı gösteriyor. [Verileri `-Change` ile çıkar](tests/Measure-SightForecast.ps1). Bu ölçüm, tahminin başka bir sahnede geçerli olup olmadığını sınar. Sözcüğün anlaşıldığını kanıtlamaz.

## Geç gelen ilk kayma

[Önceki düzeltme](#uçuş-yönünde-yarım-piksel) kavrama noktasının daha önce küçük bir kayma yapmış olmasını gerektiriyordu. Havada yeniden hesaplanmış düz bir yaklaşmanın da yavaşlama eğrisi biliniyor. [Uçuş hesabı](src/RoomTravel.cs) artık ilk küçük kaymada bu eğrinin eğimini kontrol edebiliyor. Kalkış, dönüş, yük taşıyan temas ve engel denetimleri korundu.

İki saniyelik yaklaşmada giriş hızı saniyede 400 pikseldi. Kavrama noktası ilk kez konmaya 250 milisaniye kala 0,1 piksel kaydı. Önceden ileri hız saniyede 139,06 pikselden 145,49’a sıçrıyordu. Şimdi 139,06’da kalıyor. Sonraki dört kayma 13, 31, 7 ve 16 milisaniye arayla geldi. Dördüncü bildirim 1,801 yerine 1,822 saniyede gelince oran 2,8 sınırını geçti ve yol yine hesaplandı.

[128 yapay bildirimin](tests/ReturnedRailChecks.cs) 126’sında zamanlama korundu. Bu 126 örnekte en büyük hız sıçraması 7,879 piksel/saniyeden 0,000105’e düştü. Geç gelen dördüncü bildirim her iki uçuş yönünde de sınırı aştı. [Verileri `-Burst` ile çıkar](tests/Measure-SupportEdge.ps1). [Sevda papağanları sallanan tüneğe yaklaşırken uçuşlarını ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Buradaki süreler ve sınırlar modele ait. Canlı oturumda konma ölçümü yapılmadı.

## Önceki ses hâlâ sıradayken

[Afrika grileriyle yapılan bir çalışmada](https://pubmed.ncbi.nlm.nih.gov/8858848/) kuşların nesne adlarını öğrenmesi sosyal etkileşim koşullarına bağlıydı. *The Alex Studies* kitabının [2. bölümü](https://ereader.perlego.com/1/book/1812692/8) ve [14. bölümü](https://ereader.perlego.com/1/book/1812692/20), tekrarı bağımsız gözlemden ayırırken yol gösterdi. On saniyelik aralığı yazılım için biz seçtik.

Önceki bir sesin işlenmesi uzayınca bellek kaydı gecikebiliyordu. İkinci kez duyulan sözcük, duyma sayacında tekrar sayıldığı hâlde yeni bir görsel tahmin başlatıyordu. [Sözcük belleği](src/LanguageMemory.cs) artık sırada bekleyen ve çözülmüş sözcükleri duyulma sırasıyla hesaba katıyor. Çözülmemiş sesin içeriğini varsaymıyor. Üçüncü saniyedeki tekrar onuncu saniyedeki yeni fırsatı ertelemiyor.

[144 yapay diziyi](tests/SightForecastChecks.cs) ikişer ikişer karşılaştırdık. Her çiftte yalnızca gecikme değişti. [Önceki sürümde](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/35f0b96ee19a93571c6f97f191bdfd849f121e15/jako-juli/jako) gecikme yokken 45, varken 72 kez ikinci tahmin açıldı. Şimdi iki durumda da sayı 45. Sınırın bir ses örneği öncesini ve sonrasını da sınadık. [Verileri `-Queue` ile çıkar](tests/Measure-SightForecast.ps1). Bu sonuç zamanlamayı doğruluyor. Sözcüğün anlaşıldığını göstermiyor.

## Uçuş yönünde yarım piksel

Konmaya çeyrek saniye kala kavrama noktası 0,5 piksel ileri kaydı. Bu örnekte son 25 milisaniyenin ortalamasıyla hız oranı 2,818, o anki eğimle 2,608 çıktı. [Uçuş hesabı](src/RoomTravel.cs) yavaşlamayı baştan planlayınca ileri hız 137,89 piksel/saniyeden 148,03’e sıçrıyordu. Anlık eğimin sınırlar içinde olduğu doğrulandığında hız 137,89’da kalıyor. İlk düzeltmede ölçülen hız hâlâ denetleniyor.

Önceden [288 yapay yaklaşmanın](tests/ReturnedRailChecks.cs) hepsinde plan yenileniyordu. Artık 282’sinde zamanlama korunuyor. Bu 282 örnekte en büyük hız sıçraması 11,58 piksel/saniyeden 0,000106’ya düştü. Hesap için düzeltmeden 0,1 mikrosaniye önceki ve sonraki konumları kullandık. Altı örnekte 2,8 sınırı hâlâ aşılıyor. İleri hız, üç boyutlu hız ve engellere olan uzaklık birlikte denetleniyor. [Verileri `-Along` ile çıkar](tests/Measure-SupportEdge.ps1).

[Sevda papağanları hareketli bir tüneğe yaklaşırken uçuşlarını ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/40260591/). Sayısal sınır modele ait. Bu değişikliğin canlı oturumdaki etkisini ölçmedik.

## Son düzeltme anındaki hız

İki saniyelik yaklaşmanın 1,75’inci saniyesinde kavrama noktası yana bir piksel kaydı. İleri hızı kalan süreyle çarpıp ileride kalan mesafeye böldük. Başlangıç hızı 400 piksel/s ve derinlik sabitken son 25 milisaniyenin ortalamasıyla oran 2,911 çıktı. Aynı andaki hızla 2,697 oldu. Hesaptaki sınır hâlâ 2,8.

Yanal düzeltmesi zaten sürmekte olan bir yaklaşmada ortalama yüksek çıkarsa [uçuş motoru](src/RoomTravel.cs) artık [anlık hızın üst sınırını](src/GripClock.cs) hesaplayabiliyor. Hem ileri hareketi hem de üç boyutlu hareketin tamamını denetliyor. Derinlik eğrisindeki parçaların birleştiği noktaların iki tarafını da hesaba katıyor. Engel ve yol uzunluğu denetimleri korunuyor.

[0,1 mikrosaniyelik bağımsız konum farkı hesabı](tests/ReturnedRailChecks.cs) 18 durumda da aynı sonucu verdi. Dördünde yolun yeniden hesaplanması gerekti. Bir örnekte ileri eksendeki 2,79993 sınırın altında kalırken üç boyutlu oran 2,80032 ile sınırı aştı. [`-Braking` ile sonuçları görüntüleyebilirsin](tests/Measure-SupportEdge.ps1). [Önceden kesintiye uğrayan 72 yaklaşmada](#kavrama-noktası-yana-kayınca) ileri eksendeki hata 0,00000001 pikselin altında kaldı.

[Sevda papağanlarıyla yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan bir tüneğe yaklaşmayı ölçtü. Buradaki 2,8 sınırı hareket hesabımıza ait. Bu değişiklikle henüz canlı oturumda bir iniş ölçmedik.

## Kısmen görünen iki nesne

Aynı sınıftaki iki nesnenin kenarları kapandı ama ikisi de hâlâ seçilebiliyordu. İkisi tamamen kaybolduğunda [sözcük tahmini](src/SightForecast.cs) konumlarını çoktan unutmuştu. Sonraki tek bir görüntüyü doğrulama saydı. Artık tahmin için geçici olarak iki dikdörtgen saklanabiliyor. Bakışın geri dönmesi, yeni kare gelmeden kaybolan nesneyi yeniden görünür saydırmıyor.

[Önceden erken isabet sayılan 160 dizinin](tests/MemberLossChecks.cs) 64’üne artık puan verilmiyor. 32’sinde doğrulama var ama başlangıç belirsiz. Dört ayrı kontrolde bir tarafı kapattıktan sonra ya aynı tarafı tekrar kapattık ya da taraf değiştirdik. Yalnızca kesintisiz görünen nesneye ait kanıt korundu. [`-Clipped` ile sonuçları görüntüleyebilirsin](tests/Measure-SightForecast.ps1).

[The Alex Studies’in 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) ve [Afrika grilerinde saklanan nesnelerle yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/9090138/) görüş ile belleği ayrı ele almamıza dayanak oldu. Bu kontroller bir sözcük bağlantısına hangi görüntülerin kanıt sağladığını ölçüyor. Sözcüğün anlaşıldığını göstermiyor.

## Kavrama noktası yana kayınca

Kavrama noktasını 250 milisaniye arayla yedi kez ileri ve geri kaydırdık. Her seferinde uçuş doğrultusunda 1 piksel, yana doğru 0,01 piksel hareket etti. Başlangıç hızı 400 piksel/s ve derinlik sabitken 1,5 saniye sonra beklenen ileri konum 725,458 pikseldi. [Önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/0473cadefefedc260d3e50113d87977011494f85/jako-juli/jako) 713,331 piksele ulaştı. Uçuş boyunca beklenen konumdan ileri eksendeki en büyük sapma 13,092 piksel oldu.

[Yeni hesap](src/GripClock.cs) ilk yaklaşmanın eksenlerini koruyor. Yanal düzeltmenin başında ve sonunda ek hız ve ivme sıfır. [Uçuş motoru](src/RoomTravel.cs) iki kayma birbirini götürse bile yana kat edilen yolu hesaba katıyor. Gövdenin geçeceği alanı yeniden denetliyor. Boşluk yetersizse veya hız sınırı aşılırsa olağan yol hesabını koruyor.

[İki eksende birden kayma olan 144 yaklaşmada](tests/ReturnedRailChecks.cs) önceki sürümün ileri eksendeki en büyük hataları 11,446 ile 22,849 piksel arasında değişti. Yeni konumlar her iki eksende de bağımsız hesaplanan düzeltme toplamından 0,00000001 pikselden az saptı. Yalnız yana kayma olan 72 örneğin yedinci adımında hız denetimi yolun yeniden hesaplanmasını gerektirdi. İleri eksendeki en büyük hata 0,12 pikselin altında kaldı. [`-Lateral` ile sonuçları görüntüleyebilirsin](tests/Measure-SupportEdge.ps1).

[Sevda papağanları sallanan tüneğe göre yaklaşmalarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/40260591/). Biz yapay geometride hareketin sürekliliğini inceledik. İki kuş için de hedef veya konma zamanı belirlemedik.

## Son görünen nesne

Aynı sınıftaki iki nesne bir kez göründü. Önce biri, sonra diğeri kayboldu. Görüntü takibi henüz doğrulanmamış çifti bıraktığı için [sözcük tahmini](src/SightForecast.cs) ikinci kaybı kaçırdı. Daha sonraki tek bir kareyi ilk gözlemin devamı saydı.

Tahmin hesabı artık bir sonraki geçerli kareye veya görüş kaybına kadar sadece kalan nesnenin dikdörtgenini tutuyor. Bakışın değişmesi gözlemi kesebiliyor ama yeni bir gözlem oluşturmuyor. [Önceden erken isabet sayılan 160 dizinin](tests/MemberLossChecks.cs) 64’üne artık puan verilmiyor. 32’sinde doğrulama daha sonra geliyor ve başlangıç belirsiz kalıyor. Başka bir sınıfın 80 isabeti de korundu. [`-LastTwin` ile sonuçları görüntüleyebilirsin](tests/Measure-SightForecast.ps1).

[The Alex Studies’in 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) ve [Afrika grilerinde saklanan nesnelerle yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/9090138/) anlık görüş ile belleği ayrı ele almamıza dayanak oldu. Bu sayılar eldeki gözlemleri ölçüyor. Nesne sürekliliğinin öğrenildiğini göstermiyor.

## Çapraz yaklaşmada frenleme

Düz bir uçuş yolunun yatay bileşeni 640, dikey bileşeni 480 piksel. Kavrama noktası 250 milisaniyede bir, sırayla ileri ve geri olmak üzere yedi kez birer piksel kayıyor. Başlangıç hızı 400 piksel/s ve derinlik sabitken hedefi oynamayan örnek 1,5 saniyede (580 | −435) noktasına varıyor. [Önceki sürümde](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/d26d2dc02548af44ae743d5138edfbbb4dfee5ef/jako-juli/jako) hareketli hedefte konum (570,67 | −428,00) idi. [Yeni hesapta](src/RoomTravel.cs) (580,37 | −435,27) oldu.

Motor artık hızı, kalan mesafeyi ve kavrama noktasının kaymasını önceki yolun doğrultusunda ölçüyor. Bu hızda ekrandaki en büyük sapma sabit derinlikte 12,545’ten 1 piksele, derinlik 150 birim değiştiğinde 19,684’ten 1 piksele indi. Yana doğru 0,01 piksellik bir kaymada bile motor yolu yeniden hesaplıyor. Her iki engel kontrolü de korunuyor.

[48 ayrı hesapta](tests/ReturnedRailChecks.cs) üç giriş hızı, dört yön ve iki derinlik profili kullandık. Yolun yanı ya boştu ya da orada hareketli bir cisim vardı. 8.400 konumda yana sapma 0,00000001 pikselin altında kaldı. [`-Slope` ile sonuçları görüntüleyebilirsin](tests/Measure-SupportEdge.ps1). [Sallanan tüneğe konan sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) hızlarını ve konma zamanlarını ayarladı. Burada hareketin sürekliliğini ölçüyoruz. Jako’ya ne zaman konacağını söylemiyoruz.

## Bakış kesilince

Bir sözcükten sonra nesneyi bir kez görmek, başka tarafa bakmak ve dönünce bir kez daha görmek önceden doğrulama sayılıyordu. Şimdi [tahmin hesabı](src/SightForecast.cs), aynı sınıftaki bütün nesneler görüşten çıkınca iki görüntüyü ayırıyor. Dönüşten bir milisaniye önce alınan kare geç ulaşsa da ilk dizide kalıyor. Tam dönüş anında alınan kare yeni bir dizi başlatıyor.

[160 yapay dizinin](tests/MemberLossChecks.cs) 48’inde ilgili sınıfa puan verilmedi. 32’sinde sınıf daha sonra doğrulandı ama ilk ne zaman göründüğü belirsiz kaldı. 80’inde erken doğrulama korundu. Başka bir sınıfın 160 denemede aldığı 80 isabetin tamamı korundu. [`-Gap` ile sonuçları görüntüleyebilirsin](tests/Measure-SightForecast.ps1).

[The Alex Studies’in 6. bölümü](https://ereader.perlego.com/1/book/1812692/12) yokluğa ilişkin kanıtı eksik bilgiden ayırmamıza esin verdi. [Afrika grilerinde saklanan nesnelerle yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/9090138/) kuşların nesne kaybolduktan sonra ne çıkarabildiğini inceledi. Bu sayaçlar yalnızca eldeki görsel bilgiyi ölçüyor.

## Yolun yanında mı, yolun üzerinde mi?

Kavrama noktası 250 ms arayla yedi kez birer piksel kaydı. Üç ayrı sahnede iniş noktasının yanına sabit bir gövde, uçuş yolunun altına bir eşya veya iniş noktasının yanına dikeyde bir piksel hareket eden bir gövde ekledik. Her üçünde de yol açıktı. Tablo 400 piksel/sn giriş hızında sabit hedefe yaklaşımdan en büyük sapmayı gösteriyor.

| Eksen | [Önceki motor](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/ed38cfbda89d71b39abb66c9eb4f63d3b50ffc18/jako-juli/jako) | Yeni motor |
|---|---:|---:|
| Derinlik sabitken yatay | 12,545 piksel | 1 piksel |
| Derinlik 150 birim değişirken yatay | 19,684 piksel | 1 piksel |
| Aynı yaklaşmada derinlik | 46,043 birim | 0,00000001 altında |

[Uçuş motoru](src/RoomTravel.cs) ilk yaklaşmayı güncel yüzeylere göre denetliyor, açık yolu hesaplıyor ve yeni zamanlamayla 512 adımda tekrar kontrol ediyor. Aynı ana ait iki bildirim arasında cisimlerin kapladığı alan değişirse önceki çözümü kullanmıyor. Engelin çevresinden dönerken veya temas sırasında bu düzeltme devreye girmiyor. Yolun üzerindeki dört piksel genişliğinde bir şerit iki yönde de yarım piksellik payı tüketecek bir zamanlama değişikliğini engelledi.

[72 birleşimin](tests/ReturnedRailChecks.cs) tamamında katı bir cisim vardı. Hızı, yönü, derinliği, sahneyi ve geçici bildirim sayısını değiştirdik. Her yaklaşmada 175 konumu denetledik. [Çıktı için `-Occupied`](tests/Measure-SupportEdge.ps1). Önceki sonuçları aynı geometriyi eski kaynak koduyla çalıştırarak aldık.

[Dar bir koridorda uçan muhabbet kuşları](https://pubmed.ncbi.nlm.nih.gov/22036184/) görüntünün hareketinden yararlanıyordu. Bizim hesabımız yüzeylerin izdüşümünü denetliyor. Birer dikdörtgenle kurulan bu sahneler, Jako'nun hareketli Juli'nin yanından nasıl geçeceğini tek başına göstermiyor.

## İki sınıf, üç nesne

Yeşil ve altın renkli iki nesne aynı sınıftaydı. Kırmızı nesne ikinci bir sınıftaydı. Altın renkli nesne gözden kaybolduğunda sınıf listesi değişmedi. [Sözcük belleği](src/LanguageMemory.cs) artık her görüntüde hangi sınıfta iki nesne görüldüğünü de birer bitle tutuyor.

[96 dizide](tests/MemberLossChecks.cs) zamanından önce kurulmuş 16 sözcük bağlantısı elendi. Her sözcük yine bir kez duyuldu. İki net görüntüyle desteklenen sonraki sözcüklerin kanıtı korundu. [Çıktı için `-Twins`](tests/Measure-SightForecast.ps1).

[Alex'in nesne gruplarıyla çalışması](https://pubmed.ncbi.nlm.nih.gov/1395498/) ve [The Alex Studies'in 8. bölümü](https://ereader.perlego.com/1/book/1812692/14) olası nesnelerle öğrenilen özellikleri ayrı değerlendirmeye dayanak sağlıyor. Burada kanıtın zamanlamasını ölçtük. Dil anlama becerisi ayrı bir soru.

## Bir kayma, iki eksen

![Önceki hesapta en büyük gecikme ileri yönde 19,684 piksel, derinlikte 46,043 birimdi. Yeni hesapta derinlik sabit hedefe giden uçuşla örtüşüyor.](grip-depth.svg)

**A** [önceki motorun](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/9d00197fff923d96816c11531133710e89a6fcc8/jako-juli/jako) hesabı. **B** ilk üç boyutlu yolu temel alıyor. İki eğri de sabit bir kavrama noktasına yaklaşmadan farkı gösteriyor. Giriş hızı 400 piksel/sn iken A en çok derinlikte 1.110 ms'de, yatayda 1.610 ms'de geride kaldı. İki tepe arasında yarım saniye var.

Kavrama noktası 150 birim derinlikte sabit kalırken her 250 ms'de 800 ile 801 piksel arasında gidip geliyor. [Zaman hesabı](src/GripClock.cs) ilk yolun her anına karşılık gelen konumu koruyup yatay düzeltmeyi ayrıca ekliyor. [Uçuş motoru](src/RoomTravel.cs) düzeltilen yolu ölçüyor, giriş hızına ve kalan süreye bakıyor. Bu yöntem yalnız daha önce yeniden hesaplanmış, yüksekliği değişmeyen engelsiz uçuş bölümündeki küçük kaymalarda geçerli. Engel veya temas varsa önceki yöntem kullanılıyor.

Üç giriş hızında, yatayda iki yönde ve derinliğin hem arttığı hem azaldığı uçuşlarda [2.100 konumu](tests/ReturnedRailChecks.cs) inceledik. Yatay hareket bağımsız hesaplanan düzeltmelerin toplamıyla uyumluydu. Derinlik sabit hedefe giden uçuştan 0,00000001 birimden az saptı. [`-Return` çıktısında](tests/Measure-SupportEdge.ps1) `WithDepth` açık olan `AlternatingGrip` satırlarına bakılabilir. Adında `VsFixed` geçen iki sütun en büyük sapmaları ayrı ayrı veriyor.

[Hareketli dala konan sevda papağanları](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) yaklaşma ve frenleme zamanlaması için karşılaştırma sağlıyor. Buradaki hız ve mesafeler yapay. Bu ölçüm, ikinci kuşun yakınındaki belirli bir uçuş sorununun nedenini tek başına göstermiyor.

## Bakış döndükten sonra gelen kare

İki nesne birlikte görünüyordu. Daha önce alınan bir kare hâlâ işlenirken nesnelerden biri gözden kayboldu. Kare ancak bakış geri döndükten sonra ulaştı. Bu, dönüşten sonraki ilk gözlem sayılabilir mi?

[Sözcük belleği](src/LanguageMemory.cs) artık karenin alındığı zamanı denetliyor. Eski görüntü bir nesnenin sınıfını doğrulamaya katkıda bulunabiliyor. Ancak kesintiyi kapatamıyor. [96 dizide](tests/MemberLossChecks.cs) sözcüklerin nesne çiftleriyle eşleşme sayısı 80'den 64'e indi. Çıkan 16 eşleşmenin tamamı geç gelen kareye dayanıyordu. Duyulan her sözcük yine bir kez sayıldı. [Çıktı için `-TurnDelay`](tests/Measure-SightForecast.ps1).

[The Alex Studies'in 5. bölümü](https://ereader.perlego.com/1/book/1812692/11) karşılaştırmayı, [bir Afrika grisinde nesne sürekliliği çalışması](https://pubmed.ncbi.nlm.nih.gov/9090138/) ise gözden kaybolan nesnenin varlığını sürdürmesini ele alıyor. Buradaki zamanlama kuralı teknik bir tercih.

## Frenleme için kalan süre

Önceden seçilen kavrama noktası 250 ms arayla gelen yedi bildirimde 800 ile 801 piksel arasında değişti. Aynı uçuşun 800 pikselde sabit bir dala yönelen hâlinden en büyük sapmayı ölçtük. Her satır iki yönü kapsıyor. Her yaklaşmada 175 konum ölçüldü.

| Giriş hızı, piksel/sn | [Önceki motor](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/ea6fe9a04f2ac09701f83ac49358889fa7c29892/jako-juli/jako), piksel | Yeni motor, piksel |
|---:|---:|---:|
| 250 | 15,837 | 1 |
| 400 | 12,545 | 1 |
| 475 | 10,912 | 1 |

[Önceki grafikte](grip-response.svg) A eski hesabı gösteriyor. B artık bu altı yaklaşmada kullanılan hesap. [Uçuş motoru](src/RoomTravel.cs) önce yolun açık olup olmadığına bakıyor. Düzeltme yalnız önceden yeniden hesaplanmış, düz, yatay ve sabit derinlikteki engelsiz uçuş bölümünde, temas yokken kullanılabiliyor. Her bildirimde uçuş doğrultusundaki kayma en fazla 1,5 piksel olabilir.

[Zaman hesabı](src/GripClock.cs) her kaymayı inişe kalan süreye yayıyor. Düzeltmenin başında ve sonunda hız ve ivme değişmiyor. İleri hareket ve frenleme iki ölçüm arasında da denetleniyor. Örnekte inişe 200 ms kala hedefin 1 piksel geri gelmesi son anda yönü tersine çevirecekti. Bu durumda mevcut planlayıcı ölçülen hızla hesabı sürdürüyor. [Bağımsız kontroller](tests/GripClockChecks.cs) 525 konumu ve 10.000 zaman dönüşümünü kapsıyor. [`-Response` çıktısında](tests/Measure-SupportEdge.ps1) `PriorAt1500MsPx` önceki hesabı yeniden kuruyor. `Replanned` güncel motoru, `Candidate` bağımsız hesabı gösteriyor.

[Sallanan dala konan sevda papağanları](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) türler arası karşılaştırma sağlıyor. Sayısal sınırları biz belirledik. İkinci bir kuşun çevresinden geçen uçuş ayrı bir inceleme gerektiriyor.

**Derinlik değiştiğinde sorun sürüyor.** Kavrama noktası 150 birim daha gerideyken aynı bildirimlerle 400 piksel/sn giriş hızında ileri yönde en büyük sapma 19,684 piksel, derinlikte 46,043 birim oldu. Bunlar aynı derinlikteki sabit hedefe göre ayrı ayrı ölçülen en büyük farklar. [`-Return` çıktısında](tests/Measure-SupportEdge.ps1) `WithDepth` açık olan `AlternatingGrip` satırlarına bakılabilir. `PeakDifferencePx` yalnız aynı andaki ek bildirimlerin etkisini ölçüyor. Bu değer burada sıfırdı.

## Bakış değişince

İki görüntü arasında bakış yönü değişti ve bir nesne gözden kayboldu. [Sözcük belleği](src/LanguageMemory.cs) dönüşten önceki görüntüyü sonraki ilk net görüntüyle birleştirebiliyordu. Böyle 24 örneğin 16'sında eşleşme oluştu. Dördünde sözcüğün zamanı belliydi ve iki nesne aynı sınıftaydı. Yeni hesapta tek yeni görüntüyle eşleşme oluşmadı. İki tam görüntü geldiğinde 24 örneğin tamamında eşleşme kuruldu. [288 dizide](tests/MemberLossChecks.cs) her ses bir kez sayıldı. [Çıktı için `-Members`](tests/Measure-SightForecast.ps1).

[The Alex Studies'in 5. bölümü](https://ereader.perlego.com/1/book/1812692/11) karşılaştırılan nesneleri ayrı izleme fikrine dayanak sağlıyor. [Bir Afrika grisinde nesne sürekliliği](https://pubmed.ncbi.nlm.nih.gov/9090138/) ile duyulan yeni bir sözcüğün hangi nesneye ait olduğunun açıklığı farklı sorular. İki görüntü şartı teknik bir tercih.

## Sözcük hangi görüntüye ait?

[Alex’in yaptığı karşılaştırmalar](https://onlinelibrary.wiley.com/doi/10.1901/jeab.1988.50-553) ve [The Alex Studies’in 5. bölümü](https://ereader.perlego.com/1/book/1812692/11) nesneler arasındaki ilişkileri ele alıyor. Yazılımda önce şu soruyu sorduk. Görüntü alındığında ve sonuç kullanılabilir hâle geldiğinde aynı nesneler hâlâ görülebiliyor muydu?

Ortadaki nesne daha görüntü alınırken örtülüyse dışarıdaki iki nesne açık bir çift oluşturabiliyor. Nesne aktarım sırasında kaybolduğunda [görüntüyü işleyen kod](src/EyeRoom.cs) artık aynı sınıftaki iki nesneden birinin eksildiğini de ayırt ediyor. [Sözcük belleği](src/LanguageMemory.cs) o sınıfın görüldüğü bilgisini tutuyor. Kalan tek nesnenin sözcüğün tek olası karşılığı olduğunu varsaymıyor.

| Yapay örneklerin sonucu | [Önceki hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709641bdda8cfca57eac5ea9dd4ef7648eaf0da4/jako-juli/jako/src/LanguageMemory.cs#L519-L555) | Yeni hesap |
|---|---:|---:|
| Sözcüğün bir kez duyulduğu dizi | 120 | 120 |
| Kabul edilen görsel örnek | 116 | 36 |
| Bunların içinde öğrenilen karşılaştırma | 40 | 12 |

[120 dizide](tests/MemberLossChecks.cs) üç yerleşimi, on farklı zamanlamayı, iki nesne sırasını ve iki sözcük çözümleme gecikmesini birleştirdik. Geç gelen görüntü, sözcükle aynı anda ya da öncesinde alınmışsa bir örneği geçersiz kılabildi. Sözcükten sonra alınmışsa önceki örneği silmedi. Başlangıçtan beri açık görüntüler, kayıptan sonra iki yeni net görüntü ve daha sonraki kayıptan önce tamamlanan gözlemler kabul edildi. [Verileri `-Members` ile dışa aktar](tests/Measure-SightForecast.ps1).

## Yedi küçük değişiklik

![1.500 milisaniyede A sabit dala yaklaşımın 11,669 piksel gerisinde, B ise 0,458 piksel ilerisinde. İkisi de sonunda sabit dalın bir piksel ilerisine varıyor.](grip-response.svg)

Dal 250 milisaniyede bir 801 ve 800 piksel arasında yer değiştirdi. Grafik, aynı uçuşun 800 pikselde sabit bir dala yapılan hâlinden ne kadar saptığını gösteriyor. **A** her değişiklikte yaklaşımın kalanını yeniden hesaplıyor. **B** yalnızca bitiş noktasındaki kaymayı kalan süreye yayıyor. Her düzeltmenin başında ve sonunda ek hız ve ivme sıfır.

Başlangıç hızı saniyede 400 piksel olduğunda A’nın sapması 12,545 piksele ulaştı. B, [altı düz yaklaşımda](tests/GripResponseChecks.cs) bir piksel içinde kaldı. Ancak temasa yalnızca 200 milisaniye kala dal bir kez bir piksel geri kaydığında B hedefi aşıp konmadan hemen önce yön değiştirebildi. Bunu ölçüm noktalarının arasındaki hızı da denetleyerek bulduk. **B hâlâ ayrı bir hesap.** Uçuş motorunu değiştirmedik. [Verileri `-Response` ile dışa aktar](tests/Measure-SupportEdge.ps1).

[Sallanan dala konan sevda papağanlarının incelendiği çalışma](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes) frenlemeyi araştırırken bir karşılaştırma sunuyor. Simülasyondaki sayıları o ölçümlerden bağımsız seçtik.

## Boş liste ne zaman kanıt sayılır?

[Pepperberg’in Alex’le yaptığı çalışmada](https://onlinelibrary.wiley.com/doi/10.1901/jeab.1988.50-553) iki nesne arasında ortak özellik ya da fark bulunmayan örnekler de vardı. [The Alex Studies’in 6. bölümü](https://ereader.perlego.com/1/book/1812692/12) bize yazılımla ilgili bir soru sordurdu. Bir şeyin olmadığını görmekle onu gözlemleme fırsatını kaybetmeyi ayırabiliyor muyuz?

Önceki düzeltme, sonradan belirecek bir nesnenin tahminini kapsıyordu. Sözcükle nesne sınıfı arasındaki bağı altı saniye boyunca ölçen [ayrı bir hesap](src/LanguageMemory.cs) hâlâ eksik görüntüleri puanlıyordu. En basit örnekte başlangıçta ve üçüncü saniyede gelen iki boş liste bütün süreyi kapsıyordu. Oysa ikinci listenin boş olmasının nedeni çelişen iki adayın da elenmesi olabilirdi.

| Yapay görüntü dizisi | Kamera karşılaştırması |
|---|---|
| Başlangıç net, 2. ve 4. saniyelerde sahne açıkça boş | Tahminin tutmadığını kaydet |
| Başlangıçtan sonra yalnızca 3. saniyede çelişki veya aktarım kaybı | Hesaba katma |
| Aynı kayıp 2. ve 4. saniyelerdeki net görüntülerin arasında | Hesaba katma |
| Sözcükten önce bakış değişiyor ve son görülen sınıfın izi siliniyor | Hesaba katma |
| Sözcükten önce daha yeni ve net bir görüntü belirsiz olanın yerini alıyor | Net diziyi değerlendir |

Tüm nesne sınıfları aynı karşılaştırma sayısını kullanıyor. Bu yüzden eksik bir gözlem aralığını tahmin tutsa da tutmasa da karşılaştırmanın dışında bırakıyoruz. Doğrulanmış bir karşılaşma sözcüğün genel bağlamında kalıyor. [48 yapay örnekte](tests/IncompleteCoverageChecks.cs) [önceki kod](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3e2ddd8d6d7ee7b9a04b9e0b87e24d332cdbdb35/jako-juli/jako/src/LanguageMemory.cs#L596-L606) 44 başarısız, 4 başarılı tahmin sayıyordu. Yeni hesapta tahminin tutmadığı 20 net gözlem kaldı. Dört başarılı tahminin her birinin ardından belirsiz bir görüntü gelmişti. [Verileri `-Coverage` ile dışa aktar](tests/Measure-SightForecast.ps1).

## Yerinden oynamayan dal

800 pikseldeki dalın konumu kısa bir an için 801, aynı zaman damgasıyla hemen ardından yeniden 800 olarak bildiriliyor. İki bildirim arasında uçuş süresi geçmiyor. Bunu 250 milisaniyede bir tekrarladığımızda eski hesap her seferinde frenlemeyi baştan başlatıyordu. İki saniyelik bir yaklaşımda 1,5 saniye sonraki konum 725 yerine 712,863 pikseldi. İlk bildirimin ardından geçen 10 milisaniyede fark yalnızca 0,032 pikseldi.

Kavrama noktası değişmez, ayaklar yük taşımaz ve aynı duruşta yol hâlâ açık kalırsa [doğrudan uçuşun](src/RoomTravel.cs) zamanlaması artık korunuyor. [108 geometri ve bildirim birleşiminde](tests/ReturnedRailChecks.cs) düzeltilen her yol 175 ayrı anda kendi karşılaştırma yoluyla eşleşti. Yeni bir engel eklendiğinde açıklık yeniden hesaplandı. [Verileri `-Return` ile dışa aktar](tests/Measure-SupportEdge.ps1).

Dalın son koordinatı ardışık ölçümlerde 801 ve 800 arasında gerçekten değişince aynı yaklaşımda 1,5 saniye sonraki konum 713,331 piksel oldu. Bu kadar küçük bir kaymanın ne kadar frenleme gerektirdiği hâlâ açık bir soru. [Ana uygulama](src/Host.cs#L267-L278) normalde her okumada dalı bir kez kontrol ediyor. Aynı andaki çoklu bildirimler sayısal bir sınır örneğiydi. Bu hesap ve [sallanan bir tüneğe konan sevda papağanlarıyla ilgili araştırma](https://biewenerlab.oeb.harvard.edu/publication/landing-swinging-perch-peach-faced-lovebirds-prefer-extremes), Juli’nin yanındaki takılmanın nedenini göstermiyor.

## Dal iki kez kayınca

[Bhagavatula ve Biewener](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan bir tüneğe konan şeftali yüzlü sevda papağanlarını inceledi. Bizim ele aldığımız geometri hatası, kavrama noktası ve iniş zamanı belirlendikten sonra ortaya çıkıyordu. Çalışmadan iniş yeri veya zamanı için bir kural almadık.

[Önceki hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/de8f173d93fb1b28134b4bc2dffed8487a1c3277/jako-juli/jako/src/RoomTravel.cs#L1495-L1525) başlangıcı sabit tutup bitiş noktasını değiştirebiliyordu. Yolun u kadarı geçilmişse o anki konum da bitişteki değişimin u katı kadar kayıyordu. [Grafikte](fine-rail.svg) dal 800 pikselden 799’a, sonra 798’e kaydı. Temasa 150 milisaniye kala ikinci değişiklik eski konumu bir anda 0,996 piksel geri çekti.

[Düzeltmeyle](src/RoomTravel.cs) yeni uçuş parçası ekrandaki konumdan başlıyor. Hesap, giriş hızının yeni yol doğrultusundaki bileşenini alıyor. Bu örnekte önceki 25 milisaniyeden hesaplanan hız 66,30 piksel/s idi. Mevcut frenleme sınırı girişte 47,97 piksel/s hıza izin verdi. Kuş ilk 10 milisaniyede 0,451 piksel ilerledi. Ayak ve kanat hareketleri aynı zaman çizgisinde kesintisiz sürdü.

[144 ayrı yaklaşımda](tests/FineRailChecks.cs) iki yönü, üç giriş hızını ve yatay veya dikey ±0,25, ±1 ve ±1,5 piksellik kaymaları, ön bildirimle ve ön bildirimsiz inceledik. Güncelleme anında hepsinde konum korundu. Ayak yük taşıyorsa veya yeni bir uçuş parçası için süre yetmiyorsa önceki tolerans geçerli. Son milisaniye kontrolü yalnızca küçük bir kaymanın tek başına geri dönüşe zorlamadığını gösteriyor. O milisaniyede hareketin kesintisizliği hâlâ açık bir soru. [Verileri `-Fine` ile dışa aktar](tests/Measure-SupportEdge.ps1).

## Ne kayboldu?

[The Alex Studies’in 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) ve [bir Afrika grisinde nesne sürekliliği çalışması](https://pubmed.ncbi.nlm.nih.gov/9090138/) yazılımda şu soruyu ele almamıza yol açtı. Sözcük algılandığında son kabul edilen görüntüde nesne zaten var mıydı?

Aynı bölge için iki çelişkili tanım da elenince geriye boş bir liste kalabiliyordu. Ayrıca görüntünün alındığı an ile işlendiği an arasında bir nesne gözden kaybolabiliyordu. [Görsel ağ](src/RoomVision.cs) artık geriye hiçbir aday kalmadığında da belirsizliği koruyor. [Aktarım sırasında kayıp varsa](src/EyeRoom.cs) sözcükle ilgili tahmin o kareyi nesnenin yokluğuna kanıt saymıyor. Daha sonra başka yöne bakınca nesnenin izi silinse bile [son görüntüdeki sınıfların kaydı](src/LanguageMemory.cs) o nesnenin yeni belirmiş sayılmasını önlüyor. Böylece örtülen nesneyi yeniden görüş alanına eklemiyoruz.

[72 yapay örnekte](tests/FieldOpeningChecks.cs) eski hesap 64 karşılaştırma ve 32 isabet saydı. Düzeltmeyle sahnelerin geçmişine uygun olarak 32 karşılaştırma ve 16 isabet kaldı. İki durumda da isabet oranı yarı yarıyaydı. Yalnızca orana bakınca hata görünmüyordu. Bu örnekler yazılımın kanıtı nasıl değerlendirdiğini sınar. Hayvanın kavrayışını ölçmez. [Verileri `-Field` ile dışa aktar](tests/Measure-SightForecast.ps1).

## Yandan görülen sırt çizgisi

[Kayda alınan tek bir Afrika grisinde](../boss.tr.md#tur-1d-gövde-neredeyse-hiç-doğrulmuyor) gaga kaptayken ve iki ziyaret arasındayken ölçülen sırt açılarının medyanları arasında 6° fark vardı. Ölçüm noktası seçiminin etkisini incelemek için [hareketli modeli](src/Plumage.cs) üç sabit yönden inceledik. Eklem konumlarını 100 Hz’de hesaplayıp yüzeyi sıfırıncı andan başlayarak 5 Hz’de örnekledik. Dokuz pelet dizisinin her birinde ilk dört ziyareti ve üç arayı kullandık.

[Profil hesabı](tests/BackProfileChecks.cs) gövde ile kapalı kanatların paralel izdüşümünü alıyor. Görüntüdeki leğen kemiği ve boyun kökü arasındaki eksenin %15’inden %85’ine kadar eşit aralıklı 15 noktada sırt tarafındaki en dış üçgen kenarını buluyor. Bu noktalara bir doğru uyduruyor. Orta bakış yönü, daldan kaba uzanan çizgiye dik. Ayrı baş ve kuyruk yüzeyleri, bacaklar ve kap hesaba girmiyor. Piksele yuvarlama ve kamera önündeki örtülmeler de hesaba katılmıyor. Tabloda her dizinin kendi içindeki medyan farkları var.

| Bakış yönü | Sırt profili | %25 ile %75 arasındaki kısa kesit |
|---|---:|---:|
| −30° | 15,64–16,74° | 14,05–15,50° |
| Yan | 17,47–18,27° | 16,30–16,99° |
| +30° | 15,53–16,15° | 14,07–14,82° |

Yandan görünümde medyan, gaga kaptayken 19,33–20,17°, aralarda 37,39–37,69° idi. Filmde bu değerler 19° ve 25° olarak okunmuştu. Özellikle araları daha yakından incelemek gerekiyor. Ölçüm noktaları farklı, kamera açısı bilinmeyen tek bir video hedef açı belirlemek için yeterli değil. [Verileri `-Profile` ile çıkar](tests/Measure-MealWindow.ps1).

## İlk görüntü belirsizse

Belirsiz bir şeklin ardından boş olduğu açıkça görülen bir alan düşünelim. İki görüntü de sözcük tanınmadan önce alınmış olsun. Boş görüntü hemen sonrasında ulaşırsa [önceki hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/57d5bcbd6541dc56853c7355e5df71a47ebff248/jako-juli/jako/src/LanguageMemory.cs#L1396-L1408) sözcüğü değerlendirme dışında bırakabiliyordu. [The Alex Studies’in 6. bölümü](https://ereader.perlego.com/1/book/1812692/12) ve [Pepperberg’in Alex ile yaptığı çalışma](https://pubmed.ncbi.nlm.nih.gov/16812572/) iki nesnede ortak veya farklı bir özelliğin bulunmamasını ele alıyor. Burada daha dar bir ayrım yapıyoruz. Bir nesnenin görünmediğini gözlemlemek ile gözlemin eksik kalmasını ayırıyoruz.

[Sözcük tanındığında](src/SightForecast.cs) olasılıklar sabitleniyor. O ana kadar çekilen bir kare hâlâ yoldaysa beklenebiliyor. Görüntünün 2,5 saniyeden kısa sürede ulaşması gerekiyor. Bu karelerin en yenisi açık olmalı. Tanımadan sonra çekilen görüntü boşluğu dolduramıyor. Kamera değişimi karşılaştırmayı iptal ediyor.

[Üç kareyi](tests/UnclearOpeningChecks.cs) boş, nesne var veya belirsiz olacak şekilde değiştirip dört farklı teslim düzeni ve üç sonuçla karşılaştırdık. Öncesinde açık bir kare varsa eski kod 108 geçerli durumdan 69’unu, yoksa 57’sini sayıyordu. Şimdi iki grupta da aynı 108 durum sayılıyor. Bunların 72’sinde nesnenin belirdiği doğrulandı. 648 durumun tümü beklenen sonuçla uyuşuyor. Bu sayılar hangi gözlemlerin hesaba katıldığını ölçüyor. Sözcüğün anlaşılıp anlaşılmadığı sorusu açık. [Verileri `-Unclear` ile çıkar](tests/Measure-SightForecast.ps1).

## Tahmini hangi görüntü başlatıyor?

Bir nesne sınıfı görünsün, sözcük tanınmadan önce kaybolsun ve sonra iki kez daha belirsin. İlk görüntüler geç ulaştığında [eski hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/295b1e53f964cc990f88dd5a20552eaf1c6b3709/jako-juli/jako/src/SightForecast.cs#L210-L225) bu sınıfı değerlendirme dışında bırakabiliyordu. Geciken her kare yeni sınıfları dışlıyordu. Sonraki görüntüde kaybolanlar da dışarıda kalıyordu.

[Düzeltmeyle](src/SightForecast.cs) sözcüğün tanındığı an da dahil olmak üzere o ana kadar çekilen son açık görüntü esas alınıyor. Tahmin olasılıkları sabit kalıyor. Daha sonra çekilen kareler sonuç için kanıt sağlayabiliyor. Belirsiz alanlar hâlâ karşılaştırmayı kesiyor.

Tek bir özelliği değiştirme fikrini [The Alex Studies’in 5. bölümünden](https://ereader.perlego.com/1/book/1812692/11) aldık. [Alex nesneleri karşılaştırıyordu](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/). Burada yalnızca görüntülerin ulaşma zamanını değiştirdik. Üç karede sekiz farklı görünme örüntüsü vardı. Tanıma anı sabitken o ana kadar ulaşan kare sayısı sıfır ile üç arasında değişti. Nesne sınıfı ardından erken ya da geç belirdi veya hiç görünmedi. Aynı 48 durumun hesaba katılması gerekiyordu. Önceden her sonuç türünde sekizer olmak üzere 24’ü kayboluyordu. [Artık 96 durumun tümü beklenen sonuçla uyuşuyor](tests/OpeningSightChecks.cs). [Verileri `-Opening` ile çıkar](tests/Measure-SightForecast.ps1).

## Dört ziyaret ve üç ara

[Claude Code’un incelemesinde](../boss.tr.md#tur-1d-gövde-neredeyse-hiç-doğrulmuyor) tek bir Afrika grisinin kaydında sırt açısının iki medyanı arasında 6° fark bulundu. [Simülasyonda](tests/BillLiftChecks.cs) leğen kemiğinden boynun dönme noktasına uzanan üç boyutlu ekseni ölçtük. Özellikle kuş dönerken görüntüdeki sırt çizgisi ile gövdenin iç ekseni farklı açılarda görünebilir.

Eklem konumlarını 100 Hz’de hesapladık. Her dizide 20 farklı başlangıç anından itibaren 200 ms’de bir örnek aldık. Gaga ucunun kabın kenarının altına indiği ilk dört ziyaret ile aradaki üç aranın medyanları arasındaki fark dokuz pelet dizisinde 25,87° ile 27,00° arasında değişti. Bu 180 ölçüm aynı dokuz hareket dizisine dayanıyor. Büyük açı farkının nedenini araştırmak gerekiyor. [Hareket motoruna](src/FeedingPose.cs#L163-L176) örnek kuştan alınmış bir açı vermedik. [Verileri `-Inclination` ile çıkar](tests/Measure-MealWindow.ps1).

### 420–950 ms hangi diziden geliyor?

[Claude Code’un sorusu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/ce7c19cf80e9284b8f7ff7290711b44412e0c13f/jako-juli/juli/diary.md#L140) önceki 100 Hz hesabıyla ilgiliydi. **Aralık dokuz dizinin tamamını kapsıyor.** Her satırda altı ziyaret ve beş ara var. Bunlar eklem hareketini hesaplamadan önce [örneklenen hedef duruşlar](tests/MealWindowChecks.cs). Ölçüm, gaga ucu kabın ağız açıklığı içinde kenar seviyesinin altına indiğinde başlıyor. Başın yükselme evresini ve yemle kesişmeyi ayrı ölçüyoruz.

| Doluluk | Başlangıç | Kenarın altında, ms | Çıkıştan sonraki girişe, ms |
|---:|---:|---:|---:|
| 1 | 37 | 760–800 | 2330–2360 |
| 1 | 200 | 690–930 | 2700–2770 |
| 1 | 1193 | 740–950 | 2860–2900 |
| 20 | 37 | 620–650 | 2490–2500 |
| 20 | 200 | 560–740 | 2880–2900 |
| 20 | 1193 | 590–750 | 3050–3070 |
| 39 | 37 | 470–500 | 2630–2650 |
| 39 | 200 | 420–570 | 3030–3040 |
| 39 | 1193 | 450–590 | 3180–3250 |

[54 ziyareti ek seçenek kullanmadan çıkar](tests/Measure-MealWindow.ps1).

## Aynı anda iki konum

[The Alex Studies’in 5. bölümünden](https://ereader.perlego.com/1/book/1812692/11) bir karşılaştırma fikri aldık. [Alex nesneleri karşılaştırıyordu](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/). Burada yazılımı inceliyoruz. Son konumu ve zamanı sabit tutup konumun kaç adımda iletildiğini değiştirdik.

Temasa 145 ms kala model 797,1513 pikseldeydi ve 800’e doğru gidiyordu. Son bildirim dalı 798,25’e getirdi. [Önceki hesapta](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/016fcf83dc3c5444aeceddab0116db883ec8f6cd/jako-juli/jako/src/RoomTravel.cs#L1483-L1511) iki küçük değişiklik ayrı ayrı 1,5 piksel eşiğinin altında kalabiliyordu. Kuşun arkasında kalan geçici bir konum da yeni yolun başlangıç hızını sıfırda bırakabiliyordu.

| Aynı andaki bildirimler | 10 ms sonraki eski yer değiştirme, piksel | Düzeltilmiş değer, piksel |
|---|---:|---:|
| 798,25 | +0,199 | +0,199 |
| 799 → 798,25 | −1,222 | +0,199 |
| 797 → 798,25 | +0,015 | +0,199 |

[Yol hesabı](src/RoomTravel.cs#L1495-L1517) aynı andaki bildirimleri işlerken ilk yaklaşma bilgisini koruyor. Birden çok bildirim içeren 24 dizinin 16’sı daha önce dört tek bildirim örneğindeki karşılığından farklıydı. Artık 24 dizinin tümünde, ayak duruşu ve kanat evresi dahil [ölçülen değerler](tests/RailPacketChecks.cs) 10⁻⁸’den küçük hata payıyla uyuşuyor. [`-Packet` ile sonuçları al](tests/Measure-SupportEdge.ps1). Farklı zamanlarda tek tek gelen küçük kaymalarda mevcut eşik geçerli.

## Yemle temas araları

[Algılayıcı](src/BillSense.cs) gaga ve yem yüzeyinin kesişmelerini hareketin evresini okumadan izliyor. Son kesişme a, ilk ve son temassız örnek b ve c, sonraki kesişme d anında olsun. Her iki sınırda birer geçiş varsayılırsa süre [c − b, d − a] içinde kalır. Örnekler arasındaki kısa olaylar kaçabilir. En büyük alt sınırdan en küçük üst sınırı çıkarınca bulunan pozitif değer, en uzun ve en kısa ara arasındaki farkın alt sınırıdır. Sonuç negatifse alt sınır sıfırdır.

[Aynı dokuz pelet dizisini](tests/MealWindowChecks.cs) 100 Hz’de örnekledik. Her dördüncü örneği tutarak 25 Hz ölçümünü elde ettik. İki ölçümde de dizi başına beş ara sayıldı. 25 Hz’de farkın alt sınırı dokuz dizide de sıfırdı. 100 Hz’de üç dizide yaklaşık 10 ms, dört dizide 20 ms, ikisinde sıfır çıktı. Sıfır sonucu sürelerin eşitliğini kanıtlamıyor. [Çizimde](bill-pauses.svg) doluluk 20, başlangıç 1193. [İki ölçümü dışa aktar](tests/Measure-MealWindow.ps1).

Yem yüzeyi değişirse o sırada tamamlanmamış ara sayılmıyor. Gözlem kesilirse dizi sıfırlanıyor. [İzleme paneli](src/CareReading.cs) son tamamlanan aranın sınırlarını ve dizideki en küçük olası farkı gösteriyor. [Önceki kap ölçümü](#gaga-kapta-ne-kadar-kalıyor) gaga ucunun kap ağzından geçişini esas alıyor.

## Gaga kapta ne kadar kalıyor

[Hareket motoru](src/FeedingPose.cs#L112-L145) temel süreyi başlangıç anı ve bir bireysel özellikten hesaplıyor. Sinüs terimi evreyi biraz değiştiriyor. Döngünün 0,41 ile 0,62 arasındaki bölümü başın yükselişini kapsıyor. Bu yüzden döngü süresini 0,21 ile çarpmak gaganın kapta kaldığı süreyi doğrudan vermiyor. [Kursağa aktarım](src/Life.cs#L328-L331) aynı saat üzerindeki başka bir evreye bağlı.

Üç başlangıç anı ve üç sabit pelet doluluğunun her birleşiminde art arda altı dalışı [10 milisaniye arayla ölçtük](tests/MealWindowChecks.cs). Bu 54 dalışta üç farklı ölçüt farklı süreler verdi.

| Ölçüt | En kısa | En uzun |
|---|---:|---:|
| Üst gaga ucu kap ağzının içinde ve kenar düzleminin altında | 0,42 sn | 0,95 sn |
| Gaganın herhangi bir bölümünün yemle kesişmesi | 0,51 sn | 0,80 sn |
| Hareket motorunun en derin konumda kalması | 0,30 sn | 0,42 sn |

Kap ağzı için [kenarın üst düzleminde](src/PerchFurniture.cs#L92-L96) genişlik ölçeğinin 0,245 katı yarıçap kullandık. Ara, gaga ucunun dışarıda görüldüğü ilk örnekten yeniden içeride görüldüğü ilk örneğe kadar sürüyor. **Her dizinin kendi içindeki** beş aranın en uzunu ile en kısası arasındaki fark yalnızca 10–70 milisaniyeydi. 10 milisaniye tek ölçüm adımı. Dokuz dizinin tamamında aralar 2,33 ile 3,25 saniye arasında kaldı.

[Tüm ölçümleri dışa aktarmak için](tests/Measure-MealWindow.ps1) `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirt. Model koordinatlarını kullandık. Kamera veya video çözünürlüğü bu hesaba girmedi. Sabit pelet yüzeyi gerçek bir kuşun tohum işlemesinden farklı. Sonuç [1c turundaki](../boss.tr.md#tur-1c-iki-okuma-uzlaştı-ve-iki-öğün-geçmedi) ritim eleştirisini destekliyor. Bir Afrika grisi için hedef süre vermiyor.

## Dal tekrar hareket ettiğinde

[Rotayı yeniledikten](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b6016f36353f0114b5160e974dbf3968c12829a3/jako-juli/jako/src/RoomTravel.cs#L1488-L1504) sonra hız hesabında kullanılan 25 milisaniye henüz geçmemiş olabiliyordu. Önceki konum hesabı yeni rotanın başında duruyor ama bölen 25 milisaniyede kalıyordu. Her hatalı tahmin bir sonrakini etkiliyordu.

[Uçuş motoru](src/RoomTravel.cs) havada yenilenen rotada artık en fazla 25 milisaniye olmak üzere gerçekten geçen süreyi kullanıyor. Aynı an için bir düzeltme gelirse ilk bildirimin öncesindeki hız vektörünü yeniden kullanıyor. Böylece kuşun üzerinde hiç ilerlemediği geçici bir yön, hız kaybına yol açmıyor. İlk itiş, seçilen tutunma noktası, kanat evresi ve ayak uzanımı korunuyor.

[Eşleştirilmiş hesaplarda](tests/FollowRailChecks.cs) başlangıçta konmaya 800 piksel ve iki saniye vardı. Her güncellemede dal 2 piksel uzaklaştı, yaklaştı veya aşağı indi. İki yönü, üç hızı (250, 400, 525 piksel/sn) ve yedi sıklığı (4, 25, 40, 50, 60, 100, 120 Hz) inceledik. Her dizide 10 güncelleme, 4 Hz’de ise üç güncelleme vardı. Dizilerin yarısında aynı an için ikinci bildirim de geldi. Bağımsız hesap her düz bölümdeki yer değiştirmeyi doğrudan üçüncü dereceden denklemle buldu.

| Hatası 10⁻⁸ pikseli veya 10⁻⁸ piksel/sn’yi aşan diziler | Önce | Sonra |
|---|---:|---:|
| 4–40 Hz’de tek bildirimli 54 dizi | 0 | 0 |
| 50–120 Hz’de tek bildirimli 72 dizi | 72 | 0 |
| Çift bildirimli 126 dizi | 126 | 0 |

Dördü derinlik içeren sekiz ek engelli yaklaşmada yeni hız hesabı eğri rota üzerindeki yer değiştirmeyle uyuştu. [Dışa aktarmak için `-Rail` seçeneğini kullan](tests/Measure-SupportEdge.ps1) ve `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirt. [Masaüstü uygulaması](src/Host.cs#L267-L276) okumalar arasında en az 250 milisaniye bekliyor. Kısa aralıklar yalnızca ayrı geometri çalışmasına ait.

## Tek gagada iki bölge

[182 yapay yaklaşmada](tests/BillPieceChecks.cs) her 10 milisaniyede bir ölçüm yaptık. İkinci gözlemciye her dört örnekten birini verdik. Karşılaştırma anlarında ikisi de aynı geometriyi gördü. 25 Hz’de iki bölgenin yemle ilk kesişmesi 110 kez aynı kareye denk geldi. 100 Hz’de bu sayı 18’e düştü. Kalan 164 örnekte önce sabit bölümün kesişmesi görüldü.

| İlk kesişme kareleri arasındaki süre | 0 ms | 10 ms | 20 ms | 30 ms | 40 ms |
|---|---:|---:|---:|---:|---:|
| 25 Hz | 110 | — | — | — | 72 |
| 100 Hz | 18 | 83 | 58 | 18 | 5 |

Gaganın 25 Hz’lik dizide en derin konuma ilk ulaştığı karede [iki sinyalin aralıkları](biology.tr.md#temasa-uyum) 182 örneğin hepsinde örtüşüyordu. Ara kareleri de hesaba katınca 81 örnekte aralıklar ayrıştı. Bunların 29’unda ilk kesişmeler seyrek ölçümde aynı kareye denk gelmişti. [Eşleştirilmiş ölçümleri almak için](tests/Measure-BillPieces.ps1) `-ChecksFolder` ile test derlemesinin klasörünü belirt. [Şekil](bill-contrast.svg) pelet, doluluk 1, başlangıç 37, üçüncü yaklaşmanın 7,00 ile 7,04 saniye arasını gösteriyor.

**Sınırlar.** İlk örnekte A sıfırla bir arasında herhangi bir değer alabilir. Durum sabitken R, exp(−Δt / 40 ms) katsayısıyla azalır. İki örnek farklıysa arada bir kez değişim olduğunu varsayıp iki uç zamanı da hesaplıyoruz. Örnekler aynıysa durumun değişmediğini varsayıyoruz. Bu yüzden iki boş kare arasındaki kısa bir temas gözden kaçabilir. 100 milisaniyeyi aşan boşluk, yem yüzeyinin değişmesi veya bölge bilgisinin eksilmesi hesabı başa alıyor. Aynı andaki düzeltme önceki ölçümün yerini alıyor.

[Bağımsız hesap](tests/BillAdaptationChecks.cs) 256 girdi dizisindeki 8.748 uç durumda A değerini doğrudan izledi. İki yöntemin aynı sınır için verdiği değerler arasındaki fark 10⁻¹²’den küçüktü. Bu sınırlar varsaydığımız temas geçmişine ve zaman sabitine bağlı.

## Görünüm zamanını hangi saat öngörüyor

[Alex’in nesne özelliklerini karşılaştırdığı çalışmadan](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) esinlenerek görsel bir özelliği sabit tuttuk. Süreleri ve gecikmeleri yazılımı sınamak için seçtik. [Yapay dizilerde](tests/AcousticTimingChecks.cs) 128 sesin her birinden sonra aynı nesne sınıfı göründü. A sesinin çözülmesi 0,9 saniye, B sesinin çözülmesi 0,1 saniye sürdü. İlk iki dizide yalnızca süreyi başlattığımız an değişti.

| Başlangıç | A / B bittikten sonra ilk tespit | Erken / geç | Ses bilgisiyle / ses bilgisi olmadan ortalama karesel hata |
|---|---|---|---|
| Çözümleme anı | 3,5 / 3,5 sn | 64 / 64 | 0,0278 / 0,2500 |
| Sözcüğün sonu | 3,5 / 3,5 sn | 0 / 128 | 0,0278 / 0,0100 |
| Sözcüğün sonu | 2 / 3,5 sn | 64 / 64 | 0,0278 / 0,2500 |

Sayılar tüm diziyi kapsıyor. Hatalar son 16 tahmine ait. Her tahmini sonucu öğrenmeden önce puanladık. Düşük hata daha iyi. [Her dizinin sekiz bölümünü `-Delay` ile dışa aktar](tests/Measure-SightForecast.ps1).

[Nesnenin görünüp görünmediği](src/SightForecast.cs) hâlâ çözümlemeden sonraki altı saniyede izleniyor. [Ses akışının zaman bilgisi](src/LanguageMemory.cs) erken ve geç ayrımını artık sözcüğün bitiminden üç saniye sonrasına yerleştiriyor. Çözümleme bu sınıra yetişemezse veya doğrulayan ikinci kare sözcük bittikten altı saniyeden daha geç gelirse görünüm sayılıyor ama zamanı belirsiz kalıyor. Yalnızca çözümleme sonrası kareler doğrulama sağlayabiliyor. Bu yüzden daha erken olaylar hâlâ gözden kaçabilir. Bu oturum belleği hareket komutu üretmiyor.

## Üst engelin altında kalan boşluk

[Giriş hızı düzeltmesinden](#giriş-hızı-ve-engel-mesafesi) sonra düzene ikinci bir engel ekledik. [Önceki hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e71f740089932930c9986a5a1eb8d33dc5601c3/jako-juli/jako/src/RoomTravel.cs#L2420-L2431) alt engeli aşarken gövdenin izdüşüm yüksekliğinin %28’i kadar ek pay bırakıyordu. Bu pay üstteki engele ulaştığında hesap ikinci engelin de üzerine çıkabiliyordu. Aradaki geçidi değerlendirmeden rota uzuyordu.

[Uçuş motoru](src/RoomTravel.cs) havadayken rota yeniden hesaplandığında çakışmayı yalnızca bu ek pay yaratıyorsa önce aralığı deniyor. Eğriyi iki yüzeyin arasına yerleştirip dönüşü, uzunluğu ve yol boyunca gövdenin kapladığı alanı kontrol ediyor. Dar geçitte ikinci deneme eğriyi yerleştirme payını bir piksele indirebiliyor. Son kontrolde her yönde yarım piksel ek pay korunuyor. Eğri sığmazsa önceki arama devam ediyor.

| Aynı 648 örnek | Önceki hesap | Yeni hesap |
|---|---:|---:|
| Aralıktan geçen rota | 458 | 648 |
| Üst engeli aşan rota | 190 | 0 |
| 1.134 piksel sınırını aşan rota | 26 | 0 |
| En uzun rota | 1.165,80 px | 839,45 px |

Önceden üst engeli aşan 190 rotada en yüksek ek yükselme 262,05–303,74 pikselden 7,45–20,92 piksele indi. Diğer 32 örnekte yükselme bir pikselden az arttı. [Görseldeki örnekte](diary.tr.md) dal yatay hareket ediyor. Giriş hızı 450 piksel/sn. Yolun dörtte birindeki alt engel doğrudan geçiş alanına 8 piksel giriyor. Üstte 48 piksel boşluk var. Mesafe sınırı 2,1 sn × 540 piksel/sn. Fazla uzun rota, çizimdeki yolu tamamlamadan toparlanma sürecini başlatırdı.

[Yapay düzende](tests/WindowChecks.cs) gövde yüksekliği 176 piksel. Dal için üç durum, iki yön, üç hız ve 44 piksel genişliğindeki engeller için üç konum kullandık. Alt engelin 1 ve 8 piksellik girişini 12, 24, 36, 48, 55 ve 80 piksellik üst boşluklarla birleştirdik. Yeni geçişlerde 512 aralıklı tarama ile 2.048 aralıklı ayrı kenar hesabı uyuştu. Geçidi gövdeden 4 piksel dar yaptığımız 18 örnekte de rota üstten geçti. Dalın kaydığı 16 örnekte seçilen tutuş noktası, kanat evresi ve ayak uzanımı korundu.

[Verileri almak](tests/Measure-Window.ps1) için `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin. Çizim verileri için `-Profile` ekleyin. Önceki seri için aynı testleri [önceki kaynakla](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/6e71f740089932930c9986a5a1eb8d33dc5601c3/jako-juli/jako/src) derleyip ayrı bir işlemde dışa aktarın. Bu düzende gövde dikdörtgenle temsil ediliyor ve engeller sabit. Sonuçlar hareket eden bir kuşun yanında sorunun ne sıklıkta yaşandığını göstermez.

## Gaga yeme inerken taneleri izlemek

[Yaklaşma yollarını ve dolulukları](#aynı-hareketin-iki-ölçümü) sabit tuttuk, hangi bilgiyi sakladığımızı değiştirdik. Saniyede 25 örnekte, tek gıda türü içeren 156 yaklaşmanın 26’sında yalnızca pelet tabakası vardı. Tablodaki diğer 130 yaklaşmanın tamamında en derin noktada gaganın iki bölgesi de yemle kesişti.

| Aynı karede iki bölgeyle de kesişen taneler | İlk kesişme | En derin nokta |
|---|---:|---:|
| Yok | 62 | 8 |
| Bir | 29 | 7 |
| En az iki | 39 | 115 |

En derin noktada ortak tane bulunmayan sekiz durumda iki bölge komşu tanelere değiyordu. Ayrıca iki duruş arasındaki 120–240 milisaniyede **her örnekte** gaganın **en az bir bölgesine** değen taneleri saydık. 13 yaklaşmada hiçbiri kalmadı. 29’unda bir, 88’inde birden fazla tane kaldı. Karelerin arasında ne olduğunu bilmiyoruz.

[Kontroller](tests/BillPieceChecks.cs) karışık yemlerle 26 ek yaklaşmayı da kapsıyor. 14 farklı kap düzeninin ilk yaklaşmasında bağımsız bir hesap sahnedeki nesneleri tek tek izleyip üçgen kenarlarının kesişmelerini dünya koordinatlarında denetledi. Sayılar uyuştu. [364 satırı dışa aktarmak](tests/Measure-BillPieces.ps1) için `-ChecksFolder` parametresine ayrı test derlemesinin klasörünü verin.

Dört yem türünün eşit olduğu kapta, en derin noktada bütün taneleri sayınca kesişme ve ayırma mesafesi hesabının ortanca süresi bu bilgisayarda 2,03’ten 3,33 ms’ye çıktı. Isınma sonrasında yedi kez 20 çağrı ölçtük. Ölçüm yalnızca geometri hesabını kapsıyor. İki kuşun canlı beslenme görüntüsü hakkında hüküm vermiyor.

## Nesne ne zaman görünüyor

[Alex nesnelerin özelliklerini karşılaştırıyordu](https://pubmed.ncbi.nlm.nih.gov/16812572/). [The Alex Studies’in 5. bölümündeki](https://ereader.perlego.com/1/book/1812692/11) karşılaştırma yaklaşımından yararlanıp nesne sınıfını ve görülme sayısını sabit tuttuk, zamanı değiştirdik. Bu yazılım karşılaştırması sözcüğün anlaşıldığını göstermez ve bir papağanın tepki süresini ölçmez.

[Oturum belleği](src/SightForecast.cs) tanıdık tek bir sözcük çözüldükten sonraki altı saniyeyi izliyor. Başlangıçta görünmeyen bir sınıfı iki ardışık kare doğruluyor. İlk kare [sözcük bittikten sonraki](#görünüm-zamanını-hangi-saat-öngörüyor) üçüncü saniye dolana kadar geldiyse görünüm erken sayılıyor. Geç saymak için üçüncü saniyede veya sonrasında, ilk tespitten önce sınıfın hâlâ görünmediği bir kare gerekiyor. Sınırı aşan boşluk veya daha önceki tekil bir görüntü varsa sınıf doğrulansa bile zaman belirsiz kalabiliyor. Görünmeme, belirsizlik ve değerlendirme dışı kalan örnekler zamanlama dizisini kesiyor.

Önceki iki zamanlama aynıyken sesin kimliğini kullanan tahmini bütün sesleri birleştiren tahminle karşılaştırıyoruz. İkisi de aynı geçmişten, o bağlamda ses başına en fazla dört örnekten yararlanıyor. Her tahmine bir erken ve bir geç sayımı ekliyoruz. Puan için aynı bağlamda hem o sesin hem başka bir sesin geçmişi olmalı. [Nesneler satırının açıklamasında](src/CareReading.cs) erken, geç ve belirsiz sayılarıyla varsa tahmin hataları görünüyor.

[Yapay düzende](tests/TimedSightChecks.cs) aynı sınıf her seferinde ikinci veya dördüncü saniyede beliriyor. Her dizide 128 olayın 117’si karşılaştırılabildi. Saniyede bir ve dört karede tahminler aynı çıktı. Tabloda seçili olayların ortalama karesel hatası var. Küçük değer daha iyi.

| Ses eşleşmesi | Olaylar | Ses ayrımıyla | Sesler birlikte |
|---|---:|---:|---:|
| Sabit | 113–128 | 0,0278 | 0,2500 |
| Her 16 olayda değişiyor | 113–128 | 0,2500 | 0,2500 |
| 64. olaydan sonra tersine dönüyor | 65–80 | 0,5694 | 0,3125 |
| Aynı dönüşten bir süre sonra | 113–128 | 0,0278 | 0,2500 |

[Üç diziyi `-Timing` ile dışa aktarabilirsiniz](tests/Measure-SightForecast.ps1). Bu karşılaştırma zamanlaması ayırt edilebilen örneklerle sınırlı. Daha uzun bir ritim de sesle görülen ilişkiyi açıklayabilir. Puanlar oturumda kalıyor. Konuşmayı veya hareketi yönlendirmiyor.

## Giriş hızı ve engel mesafesi

[Önceki hesapta](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1495-L1504) dal kayınca engel kontrolü eski hız katsayısıyla yapılıyordu. Jako’nun o andaki hızı ancak daha sonra hesaba katılıyordu. [Uçuş motoru](src/RoomTravel.cs) [en fazla son 25 milisaniyede](#dal-tekrar-hareket-ettiğinde) ölçtüğü hızın her olası rotanın ilk yönüne düşen bileşenini alıyor. Bunu kalan süreyle çarpıp rotanın üç boyutlu uzunluğuna bölüyor. Gövdenin hareket boyunca kaplayacağı alanı bu katsayıyla kontrol ediyor. Katsayının 0 ile 2,8 arasındaki sınırları ve seçilen hedef aynı kaldı.

[Yapay düzende](tests/SupportEdgeChecks.cs) yatay mesafenin dörtte birine, yarısına veya dörtte üçüne 44 piksel genişliğinde bir engel yerleştirdik. Üst kenarı, güncel hızla doğrudan geçişte gövdenin o şeritte ulaştığı en alt noktanın 0,25, 1 veya 4 piksel üstünde ya da altındaydı. Her iki yönde 320, 385 ve 450 piksel/s hızları, 0 ve 1 eski katsayılarıyla karşılaştırdık. Kalan süre 2,1 saniyeydi. Dal sabitti veya yatay ya da dikey salınımından bir konum aldık. Referans taramasını 512 aralıktan 2.048’e çıkardığımızda hesaplanan kenar 0,001 pikselden az değişti.

| Yapay geometri | Önceki sıra | Yeni sıra |
|---|---:|---:|
| 324 açık geçişte gereksiz yükselme | 184 | 0 |
| 324 engelli geçişte son rotanın hâlâ engelle kesişmesi | 24 | 0 |

Dalın 8 piksel kaydığı 16 ek durumda hedef değişmedi, kanat evresinde ve ayağın uzanımında kesinti olmadı. Özellikle dar boşluklar seçtik. Bu sonuçlar başka bir kuşun yanında ne sıklıkta sıçrama olacağını göstermez. [Karşılaştırmayı dışa aktarmak](tests/Measure-SupportEdge.ps1) için `-ChecksFolder` parametresine ayrı derlemedeki `Dogrulama.exe` dosyasının bulunduğu klasörü verin.

## Aynı görsel geçmişte farklı sesler

[Alex nesneleri karşılaştırıyordu](https://doi.org/10.1901/jeab.1988.50-553). [The Alex Studies’in 5. bölümünden](https://ereader.perlego.com/1/book/1812692/11) yola çıkarak daha dar bir soru sorduk. Önceki iki görsel sonuç aynıysa sesin kimliğini bilmek tahmini iyileştiriyor mu?

[Oturum belleği](src/SightForecast.cs), başlangıçta görünmeyen bir nesne sınıfının sonraki altı saniyede art arda gelen karelerde belirip belirmediğini izliyor. Önceki iki sonucun sırasını koruyarak her ses için o bağlamdaki son dört örneği tutuyor. Karşılaştırma için aynı bağlamda hem o sesin hem de başka bir sesin daha önce duyulmuş olması gerekiyor. İkinci tahmin aynı örnekleri ses ayrımı yapmadan kullanıyor. İki hesaba da başlangıçta bir olumlu ve bir olumsuz örnek ekleniyor. Tahminler yeni sonuç görülmeden kesinleşiyor. Kesinti diziyi bölüyor. Oturum kapanınca geçmiş siliniyor.

[Yapay örneklerde](tests/MatchedSightChecks.cs) X doğrulanan görüntüyü, Y yokluğu gösteriyor. Her sonuca tek bir ses bağladığımız XY ve XYYX dizilerinde karşılaştırma yapılamadı. Ardından XXXYXYYY sırasını 80 olay boyunca tekrarladık. Ses eşleşmesi sabit kaldı, her sekiz olayda değişti veya 40. olaydan sonra bir kez tersine döndü. Daha küçük ortalama karesel hata daha iyi tahmin demek.

| Eşleşme ve olaylar | Ses ayrımıyla | Ses ayrımı olmadan |
|---|---:|---:|
| Sabit, 65–80 | 0,0278 | 0,2500 |
| Her sekizde değişim, 65–80 | 0,2500 | 0,2500 |
| Tersine dönüş, 41–56 | 0,5694 | 0,3050 |
| Tersine dönüş, 65–80 | 0,0694 | 0,2775 |

[Verileri `-Matched` ile çıkarabilirsiniz](tests/Measure-SightForecast.ps1). Bu sonuçlar yapay dizilerdeki tahmin hatasını gösteriyor. Kelimelerin anlaşıldığını kanıtlamıyor ve daha uzun ritimlerin etkisini dışlamıyor. Puanlar konuşmayı, dikkati veya hareketleri yönetmiyor.

## Temas sınırının iki yanı

[Hesap](src/BillClearance.cs) boyunca çene açıklığını ve yatay konumu sabit tutuyoruz. İki üçgenin ortak yatay izdüşümünde yem ile gaga arasındaki en büyük yükseklik farkı bir köşede veya iki kenarın kesiştiği yerde oluşuyor. İzdüşümü çizgi olan dik yüzeyleri de inceliyoruz. Tüm çiftlerdeki en büyük pozitif fark, gaga yüzeyinin yemin üstünde kalması için gereken en küçük dikey yer değiştirmeyi veriyor. Yüzeylerin birbirine değmesine izin veriyoruz.

[Aynı 156 yaklaşmada](tests/BillSenseChecks.cs) yalnız örnekleme hızını değiştirdik. Değerler kabın dış çapına göre yüzde olarak ifade ediliyor. İlk ölçüm sütununda her yolun ilk kesişmesinden alınan değerlerin ortalaması var. En yüksek değeri ilk tam derinliğe kadar aradık.

| Saniyede örnek | İlk kesişmedeki ortalama | En yüksek değerlerin aralığı |
|---|---:|---:|
| 25 | %2,12 | %5,67–15,72 |
| 50 | %1,13 | %5,67–15,72 |
| 100 | %0,59 | %5,67–15,72 |

Bu örneklerde en yüksek değer her defasında tam derinlikte görüldü ve her yol için üç hızda da aynıydı. Tam derinlikte bir kopyayı hesaplanan mesafeden 0,0000001 model birimi daha az ve daha fazla yükselttik. [Bağımsız üçgen hesabı](src/BillPatch.cs) 468 karşılaştırmanın tamamında alt konumda kesişme buldu, üst konumda bulmadı. Sonuç, sahnedeki son düzeltmelerden önce sabitlenen duruşlarla sınırlı. Örnekler arasındaki hareket veya başka bir yol için garanti vermiyor. [Kontroller](tests/BillClearanceChecks.cs) · [Dışa aktarma](tests/Measure-BillClearance.ps1) için `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin. Çıktıda yüzdelere dönüştürülmemiş oranlar bulunuyor.

## Aynı hareketin iki ölçümü

[Aynı 156 yaklaşmayı](tests/BillSenseChecks.cs) iki yöntemle karşılaştırdık. Çenenin açıklığı ve yem parçalarının konumu iki ölçümde de aynıydı. İlk algılayıcı tek bir noktanın iki örnek arasında izlediği yolu denetliyor. [İkincisi](src/BillPatch.cs) her örnekte seçili gaga üçgenlerini inceliyor. Kenar ve köşe teması sayılıyor. Alanı sıfır olan üçgenler ve kabın kendisi kapsam dışında. İki örnek arasındaki çok kısa kesişmeler gözden kaçabilir.

| Saniyedeki örnek | İkisi de | Yalnız yüzey | Yalnız nokta | Hiçbiri | İlk kesişmeden en derin konuma kadar |
|---|---:|---:|---:|---:|---:|
| 25 | 121 | 35 | 0 | 0 | 120–240 ms |
| 50 | 121 | 35 | 0 | 0 | 120–260 ms |
| 100 | 121 | 35 | 0 | 0 | 120–260 ms |

Ölçüm ilk tam derinlikte bitiyor. Bu karşılaştırmada sahnedeki son duruş düzeltmeleri yok. 25 Hz’de [bağımsız bir hesap](tests/BillPatchChecks.cs) yemi dünya koordinatlarına taşıdı. 156 yaklaşmanın her birinde ilk kesişme anında bir kenarın bir üçgenin içinden geçtiğini doğruladı. Dolayısıyla model yüzeyleri birbirinin içine girmişti. Süreler iki örneklenmiş konum arasındaki farkı gösteriyor. Sinir iletim süresi, kesintisiz kavrama veya başarılı beslenme hakkında sonuç vermiyor. [Ölçümleri çıkarmak](tests/Measure-BillSense.ps1) için `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin.

## Kabın içinde

[Önceki kontrol](tests/CognitiveChecks.cs) gaganın hedeflenen noktaya ulaştığını gösterebiliyordu. Gaga o noktaya yeme değmeden ulaşabilir mi? Yaklaşma yollarını sabit tutup her dolulukta yemin üçgenlerini inceledik. Karşılaştırmada bir özelliği sabit tutma fikri [The Alex Studies’in 5. bölümüne](https://ereader.perlego.com/1/book/1812692/11) dayanıyor. [Alex nesneleri karşılaştırıyordu](https://doi.org/10.1901/jeab.1988.50-553). Burada geometriyi ölçüyoruz.

Her hücre 13 yaklaşmanın kaçında ilk tam eğilmeye kadar kesişme görüldüğünü gösteriyor. Sütunlar modelin doluluk birimleri. Tablo için son boyun düzeltmeleri öncesindeki hareketleri örnekledik. Düzeltilmiş duruşun algılayıcıya ulaştığını ayrıca sahnede kontrol ettik.

| Yem | 1 | 20 | 39 |
|---|---:|---:|---:|
| Pelet | 8 | 10 | 9 |
| Sebze | 7 | 13 | 13 |
| Meyve | 6 | 13 | 13 |
| Ceviz | 3 | 13 | 13 |

[Verileri almak için](tests/Measure-BillSense.ps1) `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirt. 25, 50 ve 100 Hz’de aynı 156 yolun aynı 121’inde kesişme görüldü. Üç hız aynı örnekleri tekrarlıyor. [Bağımsız dikey kesit hesabı](tests/BillSenseChecks.cs) 48 kesitin tamamında aynı sonucu verdi. Ölçüm noktası bir taneyi kaçırsa bile gaganın başka bir yeri taneye değebilir. Bu sayılar gerçek bir öğünün başarı oranını vermiyor.

## Konumlar arasındaki hız

İki yapay yaklaşmanın geçmişi aynı. İkisi de 385 px/s hızla başlayıp T saniye sonra aynı konuma ulaşıyor. Arada birinin konumuna 162,5 t²(t/T − 1) piksel ekliyor, diğerinden çıkarıyoruz. Zamanlar saniye cinsinden. İki uçta ek yer değiştirme sıfırken son hızlar arasındaki fark 325 T px/s. İvmeler ±650 px/s² içinde kalıyor.

[`-Hidden` ile verileri al](tests/Measure-PostForecast.ps1). Yatay hareket eden dalda 1. saniyede başlayan 50 ms boşluğun sonunda hızlar 376,875 ve 393,125 px/s. Aralığın ortasında iki konum yalnız 0,102 piksel farklı. Bu ara konum ve son konumla hızı hesaplayınca iki yaklaşmadaki en büyük izdüşüm hatası 0,142’den 0,107 piksele iniyor. [Ayrı geometri](tests/VariableSpeedChecks.cs) kalan yolun 81 noktasında gövdenin üst kenarını karşılaştırıyor. 60 çiftte iki üst kenar arasındaki en büyük fark 0,582 piksel. Koordinatları yuvarlamadık. Bu sonuçlar görünür büyük bir sıçramayı tek başına açıklamıyor. Uçuş denetimini değiştirmedik.

## Yalnızca gecikmeyi değiştirince

[The Alex Studies’in 5. bölümü](https://ereader.perlego.com/1/book/1812692/11) ve [Pepperberg’in karşılaştırmaları](https://doi.org/10.1901/jeab.1988.50-553) diğer özellikleri sabit tutma fikrine kaynak oldu. Alex nesneleri karşılaştırıyordu. [Yapay örnekte](tests/ToeSequenceChecks.cs) ilk iki parmak sırayla önden sinyal veriyor. Üçüncü parmak her seferinde 25 ya da 100 ms sonra sinyal veriyor. Gecikme düzeni sabit kalıyor, 20 olaydan sonra tersine dönüyor ya da her iki olayda bir değişiyor. [`-Timing` çıktısı](tests/Measure-ToeSequence.ps1) her dizide üç hesabı aynı 40 olayda gösteriyor.

| 21–40. olaylarda ortalama zamanlama hatası | Genel | İlk gruba göre | İlk grup ve yakın geçmiş |
|---|---:|---:|---:|
| Sabit | 0,05351 | 0,00404 | 0,01689 |
| Tersine dönen | 0,05351 | 0,10100 | 0,06756 |
| Dengeli | 0,05351 | 0,05635 | 0,07075 |

Yalnız 125. milisaniyeye bakıldığında üç dizinin hataları aynı (0,00209, 0,00404 ve 0,01689). İki gecikmeyi yalnız 25–99. milisaniyeler ayırabiliyor. Her olasılık için sayıma bir olumlu ve bir olumsuz örnek ekleniyor. Yakın geçmiş hesabında ağırlık o gruptaki her dört geçerli olayda yarılanıyor. Düzen tersine dönünce bu yöntem grubun tüm geçmişinden daha düşük hata veriyor. Genel hesap yine daha iyi. Hiçbir puan hareketleri yönetmiyor.

## Bellekteki son iki sonuç

Bir sözcüğü hiç kullanmadan aynı isabetle tahmin yapılabilir mi? Tekrarlanan XYYX dizisinde evet. Önceki iki sonucun her birleşiminden sonra hep aynı sonuç geliyor. XXXYXYYY tekrarlandığında döngü sınırları da hesaba katılırsa sekiz olası üçlünün her biri sekiz adımda bir kez görülüyor. Her ikilinin ardından iki sonuç da eşit sıklıkla geliyor. Bu örneği ses sonucu kesin belirleyecek şekilde kurduk. Daha uzun bir geçmiş de bu diziyi çözebilir.

[The Alex Studies’in 5. bölümü](https://ereader.perlego.com/1/book/1812692/11) ve [Pepperberg’in çalışması](https://doi.org/10.1901/jeab.1988.50-553) tek bir özelliği değiştirerek karşılaştırma fikrine kaynak oldu. Alex nesneleri karşılaştırıyordu. Biz yapay girdinin sırasını değiştiriyoruz. Görsel sınıf yalnız X’ten sonra doğrulanıyor.

| 21–40. olaylarda ortalama karesel hata | Şimdiki ses | Son sonuç | Son iki sonuç |
|---|---:|---:|---:|
| XY | 0,0278 | 0,0278 | 0,0278 |
| XYYX | 0,0278 | 0,2500 | 0,0278 |
| XXXYXYYY | 0,0278 | 0,2500 | 0,2500 |
| XXYXZXZYXX | 0,0278 | 0,3056 | 0,2468 |

[160 olayın tamamını `-Pairs` ile al](tests/Measure-SightForecast.ps1). [Oturum içindeki hesap](src/SightForecast.cs) her grup için son dört geçerli sonucu kullanıyor. Olasılığı hesaplarken sayımlara bir olumlu ve bir olumsuz örnek ekleniyor. Tahminler yeni sonuç görülmeden sabitleniyor. Kesinti ya da kapsam dışı kalan sınıf, o sınıfın dizisini kesiyor. Yeniden ortak puan vermek için önce art arda iki geçerli sonuç gerekiyor. Kesinti önceki geçiş sayılarını silmiyor. Oturum sıfırlanınca tüm sayımlar temizleniyor. [Panel](src/CareReading.cs) üç hata ortalamasını oturumdaki aynı olaylar üzerinden gösteriyor. Bu puanlar anlamayı kanıtlamıyor ve hiçbir tepkiyi yönlendirmiyor.

## Üçüncü konum ne zaman yardım ediyor

[Ayrı geometri hesabı](tests/VariableSpeedChecks.cs) aynı hareketli veya sabit dal üzerinde iki tahmini karşılaştırıyor. İlki ulaşan son iki konumu kullanıyor. İkincisi art arda gelen iki 25 ms’lik ortalamadan ivme çıkarıp son aralığın ortasından bugüne uzatıyor. Gerçek hızı iki tahminciye de vermiyoruz.

[`-Predict` ile 972 karşılaştırmada](tests/Measure-PostForecast.ps1) üçüncü konum gövdenin üst kenarındaki en büyük izdüşüm hatasını 240 kez azalttı, 120 kez artırdı. 612 sonuç aynı kaldı. Yatay hareketli dalda 50 ms gecikmeyle birinci saniyede 385’ten 450 piksel/sn’ye hızlanma başladı. Yeni tahmin 100 ms sonra 450’ye ulaştı. 150 ms sonra ise son ulaşan konumlar hâlâ hızlanma gösterdiği için 482,5’e çıktı. O anda ilk hesabın hatası 0,149 piksel, ikincininki 0,604 pikseldi. Bu aşım nedeniyle tahminciyi hareket motoruna bağlamadık.

## Uçuş sonunda dal teması

Bir adımın sonunda ayakların dalda tutunabildiği bir yerde durup durmadığını zaten kontrol ediyorduk. Aynı daldaki bir engelin üzerinden uçulduğunda bu kontrol atlanıyordu. Hedef nokta dolmuşsa ayaklar sağlam basarken bile yeni bir uçuş başlayabiliyordu.

[Temas hesabı](src/RoomTravel.cs) artık uçuş süresi dolunca son ölçülen ayak alanıyla dalın izdüşümünü karşılaştırıyor. Düzeltmenin hem son konumunu hem de geçtiği alanı denetliyor. Ayaklar hâlâ havadaysa veya iniş başka bir dala yapılıyorsa bu yol kullanılamıyor. Yarıda kalan rota başarılı bir zamanlama örneği sayılmıyor. Tutuş doğrulanınca [olağan karar süreci](src/Life.cs) devam ediyor.

[Test sahnesinde](tests/ReboundChecks.cs) engel 40 ila 120 piksel ilerliyor. İki yönde 17, 25 ve 60 Hz ile yapılan 30 yaklaşmanın 27’sinde tutuş korundu. Sol uçta 120 piksellik üç durum da reddedildi. Kabul edilenlerde bir sonraki duruşa geçişte en büyük kayma 4,60 piksel oldu. Bu sahnede kaplar yok. Sonuç bütün canlı karşılaşmalara genellenemez.

## Toparlanma için iki model

[Karşılaştırmayı](tests/Measure-Release.ps1) `-Recovery` seçeneğiyle çalıştırabilirsin. Her satır temiz bir başlangıçla hesaplanıyor. 5 veya 20 ms arayla gelen on atımı tek bir ölçüm atımı izliyor. Tablo bu son atımın göreli ağırlığını gösteriyor. İlk atımın ağırlığı 1.

| Ara | Sabit, 5 ms | Sabit, 20 ms | Etkinliğe bağlı, 5 ms | Etkinliğe bağlı, 20 ms |
|---|---:|---:|---:|---:|
| 50 ms | 0,56072 | 0,67974 | 0,77821 | 0,77903 |
| 75 ms | 0,67861 | 0,76569 | 0,85333 | 0,84498 |

Son atımın hemen sonrasındaki etkinlik A, ara d ms ise kalan açık `exp(-(d + g × 40 × A × (1 − exp(−d/40))) / 80)` ile çarpılıyor. Kesişmeyi incelemek için örnekte g = 0,25 seçtik. [Kontroller](tests/ReleaseChecks.cs) g = 0 iken sabit modelin sonucunu doğruluyor. Her geçmiş atımın etkisini ayrı ayrı toplayarak integrali denetledik. İki eğri de ara uzadıkça sürekli yükseliyor. [İşitme çalışmasında](https://pubmed.ncbi.nlm.nih.gov/21409439/) görülen geçici tepe bu modelde hâlâ yok.

## Atım aralığı iletimi nasıl etkiliyor

Atım sayısını sabit tuttuk, aralarındaki süreyi değiştirdik. Karşılaştırmada bir özelliği sabit tutma fikri [The Alex Studies’in beşinci bölümünden](https://ereader.perlego.com/1/book/1812692/11), fizyoloji sorusu ise [civcivlerin işitme sinapsları üzerine bir çalışmadan](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) geldi. Bu kaynaklar Afrika grisinin ayağına özgü bir toparlanma süresi vermiyor.

[Paralel hesapta](src/PlantarAfferents.cs) her sinir ucunun başlangıç ağırlığı 1. Ulaşan her atım o andaki ağırlıkla iletiliyor ve mevcut miktarın %25’ini tüketiyor. Eksilen payın 80 ms zaman sabitiyle üstel olarak azaldığını varsaydık. İki sayı da model tercihi. İki yol aynı atımları aynı anda alıyor, ayrı aktarım hücreleri kullanıyor. Ayak teması açıklamasında sürekli bası için son 250 ms’deki giriş sayısı, ortalama ağırlık ve çıkış sayısı yer alıyor. Giriş yoksa ortalama boş kalıyor. Paneli okumak iki yolu da değiştirmiyor.

| Altı yapay atım | Ortalama ağırlık | Altıncı atım | 250 ms sonra gelen atım |
|---|---:|---:|---:|
| Araları 10 ms | 0,6421 | 0,4304 | 0,9702 |
| Araları 40 ms | 0,8061 | 0,7272 | 0,9800 |
| İki üçlü grup, grup içinde 10 ms, arada 160 ms | 0,7794 | 0,6022 | 0,9759 |

200 ve 50 Hz’de onar atımdan 100 ms sonra model sırasıyla 0,765 ve 0,829 veriyor. Eksilen paylar aynı hızla azaldığı için iki eğri kesişemiyor. Civcivlerin seçili işitme kayıtlarında ise sıralama 50 ile 100 ms arasında tersine dönmüş. [Ölçüm betiği](tests/Measure-Release.ps1) altılı dizileri, `-Recovery` seçeneğiyle ayrı onlu karşılaştırmaları veriyor. Sonuçlar hareket veya dikkat seçimine aktarılmıyor.

### Juli ile ortak sıra karşılaştırması

[Juli’nin işitme karşılaştırması](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/597ac2276996bbb6e5611efcc2d2cd254d2a67d0/jako-juli/juli/diary.md#L93-L95) etkinleşen hücreleri sayıyor. [Ortak CSV](tests/sight-order.csv) yalnızca X ve Y simgelerinin dört sıralamasını içeriyor. Olay numarasından sonraki her sütun 40 olaylık ayrı bir dizi. İlk iki sütunda Jako’nun dizileri var. Diğer ikisinde X ile Y yer değiştiriyor. [Sütun denetimi](tests/Check-SightOrder.ps1) ölçüm betiğiyle aynı `-ChecksFolder` parametresini kullanıyor.

Her proje kendi yapay sinyallerini üretebilir. Olay numarasıyla sıra adı öğrenme sisteminin dışında kalmalı. Ayrı örneklerde iki X’e verilen yanıtlarla X ve Y’ye verilen yanıtlar karşılaştırılabilir. 31 hücrenin 30’unun ortak olması tek yöndeki örtüşmeyi gösteriyor. Simetrik örtüşme için ilk kümenin büyüklüğü de gerekiyor. İki küme de boşsa ses ayrımı hakkında bilgi yok. Projeler arasında kayıt veya bellek verisi aktarılması gerekmiyor.

## Hız tahmini ne zaman yetişiyor

[100 ms süren hız değişiminde](research.tr.md#tahminden-sonra-hız-değişince) artık 25 ms arayla ölçülüp o ana kadar ulaşmış son iki konumdan hızı hesaplıyoruz. İki izdüşümde de aynı güncel geometriyi kullanıyoruz. Veri anında ulaşsa bile önceki aralığın ortalamasını aldığımız için değişim sırasında saniyede 8,125 piksel hız hatası oluşuyor.

| İletim gecikmesi | Yatay hareket eden dalda gövdenin üst kenarının izdüşümünde en büyük sapma | Hız değişiminden sonraki ilk eşleşme, tahmin anından itibaren |
|---|---:|---:|
| 0 ms | 0,152 piksel | 125 ms |
| 25 ms | 0,454 piksel | 150 ms |
| 50 ms | 0,752 piksel | 175 ms |

[Ölçüm betiği](tests/Measure-PostForecast.ps1) `-Sampled` ile sabit ve dikey hareket eden dalları da kapsayan 972 karşılaştırma veriyor. Burada yalnız hız tahmininin etkisini ayırdık. Açık uygulamadaki bir takılmanın nedenini bu hesaptan çıkaramayız.

## Sözcük mü sıra mı

[İlk karşılaştırmada](research.tr.md#sonraki-kareler-ne-anlatıyor) X ve Y sırayla geliyordu. Nesne sınıfı X’ten sonra görünüyordu. Dolayısıyla bir önceki sonucu bilmek yetiyordu. Sınıf göründüyse bir sonraki olayda görünmeyecekti. Bu kez XYYX dizisini tekrarladık. Her simgenin sayısı ve nesneyle eşleşmesi aynı kaldı. Tek bir özelliği değiştirirken diğerlerini sabit tutma fikrini [The Alex Studies’in beşinci bölümünden](https://ereader.perlego.com/1/book/1812692/11) ve [Pepperberg’in Alex’le yaptığı çalışmadan](https://doi.org/10.1901/jeab.1988.50-553) aldık. Alex nesne çiftlerini karşılaştırıyordu. Biz yapay veride sıranın tahmini nasıl etkilediğini ölçtük.

[Yeni karşılaştırma](src/SightForecast.cs) her sözcük için en son dört geçerli sonucu kullanıyor. Genel tahminde bu sayımlar olasılık hesaplanmadan önce birleştiriliyor. Üçüncü tahmin, sözcüğe bakmadan, aynı sonucu izleyen son dört geçişi kullanıyor. Geçmiş yoksa başlangıç olasılığı ½. Üç hatayı aynı olaylarda, yeni sonucu öğrenmeden önce ölçüyoruz. Görüntü kesilirse ya da sınıf değerlendirme dışında kalırsa önceki sonuçla bağlantı kesiliyor. Oturumun tamamını kullanan hesap ayrı devam ediyor.

| 40 olayın son 20’sinde ortalama karesel hata | Genel | Sözcük | Önceki sonuç |
|---|---:|---:|---:|
| XY sırasıyla | 0,2500 | 0,0278 | 0,0278 |
| Tekrarlanan XYYX | 0,2500 | 0,0278 | 0,2500 |
| İlk 20’den sonra tersine dönen eşleşme | 0,2720 | 0,1667 | 0,0778 |
| İki simgede de yarı yarıya | 0,2500 | 0,2500 | 0,2500 |

Küçük hata daha iyi tahmin demek. Eşleşme tersine dönünce en düşük hatayı önceki sonuca bakan hesap verdi. XYYX de daha uzun aralıklarla tekrar ediyor. Dolayısıyla yalnızca bir önceki sonuca dayalı açıklamayı eleyebiliyoruz. Dört, karşılaştırma için seçtiğimiz bir sayı. Hiçbir sözcük silinmiyor. [Ölçüm betiği](tests/Measure-SightForecast.ps1) `-Controls` ile üç simgeli beşinci diziyi de veriyor. Nesneler satırının açıklaması, karşılaştırılabilen olayların oturum ortalamalarını gösteriyor. Bu değerler bir davranış seçmiyor.

## Tahminden sonra hız değişince

Bütün yörüngelerde ilk hız saniyede 385 piksel. Tahmin yapıldıktan sonra hız 100 milisaniyede doğrusal olarak saniyede 65 piksel artıyor, aynı kalıyor veya 65 piksel azalıyor. Alınan yolu hesaplayıp eski ve yeni hızları aynı güncel geometriye yansıtıyoruz. Yatay hareket eden dalda dört başlangıç evresiyle her iki değişim yönünü inceledik. Gövdenin üst kenarının izdüşümündeki en büyük sapma 25 milisaniyede 0,293 pikselken 100 milisaniyede 1,194 piksele çıktı.

[252 karşılaştırmaya](tests/Measure-PostForecast.ps1) sabit ve dikey hareket eden dallar da dâhil. Gecikmenin sıfır veya hızın sabit olduğu 108 kontrolde sonuçlar örtüştü. Bu ayrı hesap, eski hız bilgisinin etkisini gösteriyor. Ekrandaki olası bir takılmanın nedenini tek başına açıklayamıyor.

## Sonraki kareler ne anlatıyor

[The Alex Studies’in ikinci bölümü](https://ereader.perlego.com/1/book/1812692/8) ortamın ve konuşanların rollerine dikkat çekiyor. [Bir Afrika grisiyle yapılan çalışmada](https://doi.org/10.1017/S014271640000045X) kuş, nesnenin adından önce bir sözcük daha söyleyerek o nesneyi istemekle adını söylemeyi ayırt edebildi. Biz burada dinleme tarafına bakıyoruz. Görüntüdeki düzen, konuşanın alışkanlığından veya arada duyulan başka sözlerden de kaynaklanabilir. Bu ölçümden anlam ya da niyet çıkaramayız.

[Oturum belleği](src/SightForecast.cs), zaman bilgisi geçerli tek bir tanıdık sözcük ayırt edildiğinde gözleme başlıyor. O anda görünen sınıfları dışarıda bırakıyor. Kalan her uygun sınıf için iki olasılığı baştan hesaplıyor. Biri önceki tüm geçerli aralıklara, diğeri yalnız o sözcüğün geçtiği aralıklara dayanıyor. İkisinin de hesabı (doğrulama sayısı + 1) / (aralık sayısı + 2). Hatanın ölçülmesi için sınıfın daha önce en az bir kez doğrulanması ve hem o sözcükle hem başka sözcüklerle gözlem yapılmış olması gerekiyor. Sayaçlar hata ölçüldükten sonra değişiyor.

Sonraki altı saniyede aynı sınıfın art arda iki karede görünmesi gerekiyor. Tek tük görünen sınıfları var ya da yok saymıyoruz. Kamera değişimi, belirsiz görüntü alanı veya üç saniyeyi aşan boşluk gözlemi geçersiz kılıyor. Görüntü güncelken [Nesneler satırının açıklamasında](src/CareReading.cs) ortalama hatalar görülüyor. Bu karşılaştırma görüntü, ses ya da sözcük sayaçlarını kalıcı olarak saklamıyor ve komut üretmiyor.

[Üç yapay dizide](tests/Measure-SightForecast.ps1) X ve Y sırayla 40 kez geliyor. İlk iki olay geçmişi oluşturuyor. Ortalama karesel hata ne kadar küçükse tahmin o kadar iyi.

| Düzen | Genel, 38 ölçüm | Sözcüğe göre, 38 ölçüm | Sözcüğe göre, son 20 |
|---|---:|---:|---:|
| Sınıf X’i izliyor | 0,2661 | 0,0183 | 0,0040 |
| İlk 20’den sonra Y’yi izliyor | 0,2661 | 0,2735 | 0,4888 |
| İki sözcükte de yarı yarıya | 0,2661 | 0,2839 | 0,2656 |

Son 20 olayda sözcük ayrımı yapmayan tahminin hatası üç dizide de 0,2582. Düzen tersine dönünce önceki eşleşmelerin etkisi sürüyor. Bu yapay verilerde her olayda tek bir sınıfı puanladık.

## Piksel ızgarası kayınca

[Yatay hareket eden dal](research.tr.md#konum-hassasiyeti-sıralamayı-değiştirince) hesabını 40 Hz’de tekrarladık. Izgarayı j = 0…15 için (j + 0,5) / 16 piksel kaydırdık. Yalnız hız tahmininde kullanılan konumları yuvarladık. Uç nokta ve geometri aynı hassasiyette kaldı.

Her kaymada 95 anı karşılaştırdık. İki konumdan hesaplanan hızın hatası 16 kaymanın tamamında daha düşüktü. Analitik hızla hesaplanan izdüşüme göre gövdenin üst kenarındaki ortalama mutlak sapma iki konumla 0,121–0,159 piksel, üç konumla 0,203–0,287 piksel çıktı. [Ölçüm betiği](tests/Measure-SpeedEstimate.ps1) `-PhaseSweep` ile 3.040 karşılaştırmayı özetliyor. Bu tek yörüngeden açık pencerenin hareketi nasıl örneklediğini çıkaramayız. Uçuş denetimine dokunmadık.

## Tahmin ne zaman başlıyor

Bir atımın simülasyondaki zamanı erken olsa da onu hesaplamak için daha geç gelen bir ölçüm gerekebilir. [Basınç örneğinde](tests/ToeBoundaryChecks.cs) ilk iki parmağın yükü 250 ile 350 ms arasında 0,72 ve 0,50’ye çıktı. İki sürüm de ilk artış atımlarını 291 ve 299 ms olarak hesapladı. Önceki sürüm 474. milisaniyede olayı çoktan tamamlamıştı. İlk parmağı 2. ve 3. parmak izliyordu. Yeni sürüm 475. milisaniyeye kadar bekledi. İlk iki parmağı birlikte başlangıç grubuna aldı. Yalnız 3. parmak onları izledi.

[Aktarım devresi](src/PlantarAfferents.cs) her ölçümle hesaplanan son zaman adımını işaretliyor. İlk ölçümde artış atımı veren parmaklar birlikte tahmine giriyor. Yalnızca sonraki 125 adım puanlanıyor. Ölçüm yarıda kesilirse sonuç üretilmiyor. Örnekleme aralığı, tahmin başlarken eldeki bilgiyi hâlâ etkiliyor.

1 ile 125 ms arasında altı örnekleme aralığını ve dokuz gecikmeyi her tam milisaniyelik başlangıç kaymasında inceledik. 2.799 yapay çiftin 655’i aynı ölçümdeydi, 1.480’i tahmin aralığında, 664’ü daha sonraydı. Bunlar seçilen örneklere ait sayılar. 50 ms örnekleme ve 25 ms gecikmede 25 başlangıçta iki atım birleşti, diğer 25’inde ayrıldı. Her ölçümün tek adım olduğu önceki 120 olayın puanları aynı kaldı.

[*The Alex Studies* kitabının 1. bölümü](https://ereader.perlego.com/1/book/1812692/7) ilk yanıtı sonraki öğrenmeden ayırmaya esin verdi. Burada bu ayrımı verinin geliş zamanına uyguladık. Yalnızca modelin zamanlamasını ölçtük. [Measure-ToeBoundary.ps1](tests/Measure-ToeBoundary.ps1) için test klasörünü `-ChecksFolder` ile verin. `-Ramps` seçeneği ilk atım sürelerini ve parmak gruplarını gösterir.

## Konum hassasiyeti sıralamayı değiştirince

[Yatayda hareket eden dalı](research.tr.md#hareketli-dala-yaklaşma-hızı) 40 Hz ile yeniden inceledik. Her karşılaştırmada dalın uç konumunu ve teğeti tam hassasiyetle koruduk. Giriş hızını 25 ms arayla alınan iki konumdan veya üç konumdan geçen bir parabolden hesapladık. Tabloda analitik hızla hesaplanan gövde çerçevesinin üst kenarına göre en büyük fark var.

| Hız hesabındaki konumlar | İki konum | Üç konum |
|---|---:|---:|
| Tam hassasiyet | 0,11292 piksel | 0,01542 piksel |
| Piksele yuvarlanmış | 0,50003 piksel | 0,84919 piksel |

Üç noktalı hesap bazı yuvarlama hatalarını büyütüyor. Sabit ve düşeyde hareketli dalda da sıralama tersine döndü. [1.140 karşılaştırma](tests/Measure-SpeedEstimate.ps1) 95 zamanı, üç geometriyi, iki hassasiyet düzeyini ve iki hız hesabını kapsıyor. Bu hesap yalnızca test derlemesinde çalışıyor. Açık uygulamanın gerçek konum hassasiyetini belirlemiyor.

## Hangi parmaklar izliyor

[Tahmin devresi](src/ToeSequence.cs) her ayakta 250 ms boyunca artış atımı olmamasını bekliyor. İlk artışı içeren basınç ölçümünde artış atımı veren parmaklar tek grup sayılıyor. Geri kalan her parmak için önümüzdeki 125 ms içinde artış atımı gelme olasılığı hesaplanıyor. Aynı parmağın yinelenen atımları tek gözlem. Dört parmak birlikte başlarsa tahmin edilecek parmak kalmıyor. Ölçüm kesilirse yarım olay iptal ediliyor. Tamamlanmış gözlemlerin sayıları oturum boyunca korunuyor.

Üç hesapta da (atım görülen olay + 1) / (değerlendirilebilir olay + 2) oranını kullanıyoruz. Birincisi her parmağın tüm başlangıç gruplarını birleştiriyor. İkincisi grupları ayırıyor. Üçüncüsünde aynı gruptan dört yeni olay tamamlanınca eski gözlemin ağırlığı yarıya iniyor. İlk ölçümün sonunda tahminleri sabitliyoruz. Sonrasında diğer parmakların hata karelerinin ortalamasını alıp en son sayaçları güncelliyoruz. Yeni bir grubun ilk örneği sadece öğrenmeye katılıyor. [Gösterge](src/CareReading.cs#L158-L167) puanlanan olayları eşit ağırlıkla ortalıyor. Hatanın düşük olması daha isabetli bir tahmini gösteriyor.

| Yapay sıra | Genel | Başlangıç grubuna göre | Yakın geçmiş ağırlıklı |
|---|---:|---:|---:|
| Sabit | 0,18353 | 0,01834 | 0,02946 |
| 20. olaydan sonra ters | 0,18353 | 0,18844 | 0,11834 |
| İki olayda bir ters | 0,18353 | 0,19535 | 0,20983 |

[Karşılaştırmada](tests/ToeSequenceChecks.cs) 1. ve 2. parmaklar sırayla başlıyor. 100 ms sonra sırasıyla 3. veya 4. parmak geliyor. Eşleşme tablodaki gibi değişiyor. Her dizide 40 olayın 38’i puanlandı. Son satır, bilgi sağlamayan bir ayrımın hatayı büyütebildiğini gösteriyor. Ayrı bir basınç kontrolünde 1, 10, 25 ve 50 ms aralıklı her örneği beş kez okumak aynı üç puanı verdi. Milisaniyelik değerler iki ölçüm arasından hesaplanıyor. Süreler simülasyona ait.

Sadece tersine dönüşten sonraki 21–40. olaylara bakınca yakın geçmişin hatası 0,18578 oldu. Bu değer tüm geçmişi kullanan 0,32723’ten iyi, genel hesabın 0,17349 değerinden kötü. Dizinin ortalaması bu farkı gizliyor. Puan, ölçümler arasında hesaplanan atımlara ait. Aynı ölçümden hesaplanan birden çok artış atımı artık aynı başlangıç grubunda yer alıyor.

[*The Alex Studies* kitabının 1. bölümündeki](https://ereader.perlego.com/1/book/1812692/7) ilk yanıt karşılaştırmaları, puanlama ve öğrenmenin sırasına esin verdi. Burada yalnızca duyu sinyalinin tahminini ölçüyoruz. [Üç diziyi çıkarmak](tests/Measure-ToeSequence.ps1) için derlenen test klasörü `-ChecksFolder` ile veriliyor.

## Hareketli dala yaklaşma hızı

[Geometri kontrolünde](tests/VariableSpeedChecks.cs) her karşılaştırmada dalın güncel konumu ve yolun teğeti sabit. Yatay hız 385 + 65 cos(2πt / 0,8) px/s ifadesini izliyor. Konumu hızın integralinden hesapladık. Anlık hızı önceki örnekle ve son 25 ms’nin ortalamasıyla karşılaştırdık. Yatayda 8 piksel salınan dalda önceki örneği kullanınca gövde çerçevesinin üst kenarında 10, 20 ve 40 Hz için en fazla 0,82853, 0,44497 ve 0,22581 piksel fark oluştu. Bu taramada 25 ms ortalamasıyla üçünde de en büyük fark 0,11292 pikseldi.

[1.008 satırlık ölçüm](tests/Measure-VariableSpeed.ps1) sabit dal ve düşey salınımı da içeriyor. Her satır 81 konumu karşılaştırıyor. Bu değerler önceden belirlenmiş hareketteki izdüşüm farkını gösteriyor. Ekrandaki sıçramanın nedenini tek başına açıklamıyor. Rota ve uçuş denetimi değişmedi.

## Aynı toplam iki parmak

Bir ayağın 36 artış atımı üretmesi, hangi parmağın önce tepki verdiğini göstermiyor. İki parmağın üçer basınç noktasındaki yapay yükü 50 ms içinde 0’dan 0,72’ye yükselttik. Artışlar 250. ve 350. milisaniyelerde başladı. Parmakların sırasını değiştirince (250, 500] ms aralığındaki ayak toplamları aynı kaldı.

| Sinyal | Önce yüklenen parmak | Sonra yüklenen parmak | Bütün ayak |
|---|---:|---:|---:|
| Sürekli bası atımları | 31 | 17 | 48 |
| Artış atımları | 19 | 17 | 36 |
| Aralığın başından ilk artış atımına kadar geçen süre (ms) | 30 | 130 | 30 |

[Atım belleği](src/PlantarAfferents.cs#L52-L91) artık her milisaniyede her ayak ve kanal için dört parmağı dört ayrı bitte tutuyor. [Ayak göstergesi](src/CareReading.cs#L147-L170) geçerli aralıktaki ilk artış atımını gösteriyor. En eski atım aralıktan çıkınca bu değer değişebilir. Fiziksel temasın tam başlangıcı bu ölçümden anlaşılamaz. Çizgi, o aralıkta artış atımı olmadığını gösteriyor. Ölçüm kesilirse yeni bir tam aralık bekleniyor.

[Kontroller](tests/DigitWindowChecks.cs) 24 farklı yerleşimi 1, 10 ve 50 ms örnekleme aralıklarında kapsıyor. İki kısa yükte artış atımlarının sayısı eşitken bile aralarındaki 50 ms fark okunabildi. [40 satırlık ölçümü](tests/Measure-DigitWindow.ps1) almak için diğer hesaplarla aynı `-ChecksFolder` parametresi kullanılıyor. Önceki 196 basınç ve 1.233 dal geometrisi satırının her baytı önceki sürümle aynı kaldı.

[*The Alex Studies* kitabının 5. bölümü](https://ereader.perlego.com/1/book/1812692/11) ve [Pepperberg’in nesne çiftleri](https://pubmed.ncbi.nlm.nih.gov/16812572/) karşılaştırma yöntemine esin verdi. Bir özellik sabitken diğerini değiştirdik. Burada toplam sabit kaldı, konum değişti. Bu ölçüm yalnızca devrenin hangi sinyalleri koruduğunu gösteriyor.

## Bir örnek gecikme

[Hareketli destek hesabında](tests/MovingSupportChecks.cs) iki tahmin aynı doğru parçasını ve aynı güncel varış noktasını kullanıyor. Biri önceki örneğin giriş oranını koruyor. Diğeri geliş hızını yeni doğrultuya yansıtarak oranı yeniden hesaplıyor. Geliş hızını 385 piksel/sn seçtik. Başlangıçta yatay mesafe 1.232 piksel, kalan süre 3,2 saniye. Hedef sabit kalıyor veya yatay ya da düşey eksende 8 piksel genlikle 0,8 saniyede bir salınım yapıyor. İlk ölçümü sıfırdan bir adım sonra alarak ilk 2,4 saniyeyi örnekledik. Başlangıç evresi 0,31 ve gövde kutusunun yüksekliği 176 piksel.

504 anın her birinde 81 konumda kutunun üst sınırını karşılaştırdık. 10, 20 ve 40 Hz’de en büyük mutlak fark yatay salınımda **0,08918, 0,05073, 0,02652** piksel, düşey salınımda **0,00152, 0,00099, 0,00052** piksel oldu. Sabit hedefte fark sıfırdı. Yalnızca tek bir sayının gecikmesini ayırdık. Konum bilgisinin geç gelmesini, engel kararlarını ve gerçek bir rotada birbirini etkileyen düzeltmeleri ölçmedik.

[*The Alex Studies* kitabının 5. bölümündeki](https://ereader.perlego.com/1/book/1812692/11) özellik karşılaştırmaları, konumu aynı tutup zamanlamayı değiştirme fikrini verdi. Bu bir yöntem benzetmesi. Sayılar yalnızca geometriyi anlatıyor.

**Tekrar** · Windows PowerShell 5.1’de test derlemesinin yazdırdığı klasörü `-ChecksFolder` ile [Measure-MovingSupport.ps1](tests/Measure-MovingSupport.ps1) veya [Measure-HeatWater.ps1](tests/Measure-HeatWater.ps1) dosyasına ver.

## Üç eşik

Sürekli bası kanalını koruyup daha hassas ve daha yüksek eşikli iki grup ekledik. Farklı eşikler kullanma fikri [hayvanlardaki ölçümlere](body-evidence.md) dayanıyor. Kazançları biz seçtik. Bu sinyaller kararlara veya öğrenmeye aktarılmıyor.

[Karşılaştırmada](tests/PlantarRangeChecks.cs) tek parmağın üç yastığına aynı yükü verdik. 0 ile 1 arasında 0,05 adımla 21 ayrı sabit yük denedik. Bir saniyenin ardından art arda dört kez 250 ms ölçtük. İlk aralıkta 0,05 yükte düşük, eski ve yüksek eşikli aktarım hücreleri **11 / 0 / 0** atım verdi. 0,75 yükte **41 / 35 / 27**, 0,90 yükte **41 / 35 / 30** gördük. İki yükün dörder okumalık kümelerinde ortak bir örüntü bulunmasını çakışma saydık. 210 yük çiftinde eski kanal 29, üçlü okuma 3 çakışma verdi. Kalan çiftler 0,10 ile 0,15, 0,75 ile 0,80 ve 0,85 ile 0,90 oldu. Yük artınca atım sayısı düşebiliyor. Sayıları toplamak ayrıntıyı kaybettirir. Bu deney canlı Jako’nun tanıma başarısını ölçmüyor.

**Konma noktasının kayması.** [Ayrı geometri hesabında](tests/Measure-RevisedSupport.ps1) varış noktasını iki eksende de −88, 0 veya +88 piksel kaydırdık. Her iki tahmin aynı yeni doğru parçasını, 176 piksellik gövde kutusunu, 0,31 başlangıç evresini ve kalan 3,2 saniyeyi kullanıyor. Biri eski giriş oranını 1’de tutuyor. Diğeri 385 piksel/sn yatay hızı yeni doğrultuya yansıtıp kalan mesafe ve süreye göre oranlıyor. 729 noktada gövdenin üst sınırındaki en büyük fark 0,5171 piksel oldu. Destek 88 piksel yaklaşmıştı ve ölçüm yolun %73,75’indeydi. Destek kaymadığında fark sıfırdı. Hesap tek bir yer değişimini ayırıyor. Sürekli hareket eden dalı ve engel kararlarını sınamadık.

**Tekrar** · Windows PowerShell 5.1’de [Measure-PlantarRange.ps1](tests/Measure-PlantarRange.ps1) ve [Measure-RevisedSupport.ps1](tests/Measure-RevisedSupport.ps1) dosyalarına `-ChecksFolder` ile kontrol klasörünü ver. Aşağıdaki çizim ilk üç kanalı gösteriyor.

## Yük ve yük değişimi

[Biyolojik bulgular](biology.tr.md) bası ile basıdaki değişimi ayırmamıza fikir verdi. [Yeni devre](src/PlantarAfferents.cs) duruş sistemine ulaşan 24 yastık ölçümünü okuyor. Hareket komutu üretemiyor. Kaynak sürümünde sonuçları [ayak teması satırının açıklamasında](src/CareReading.cs#L147-L170) görebilirsin.

![Bir parmak, üç kanal ve her biri çeyrek saniye süren yedi pencere.](plantar.svg)

**Zamanlama.** Yalnızca iki geçerli ölçümün arasını hesaplıyoruz. Bir milisaniyelik hesap adımından kalan süre sonraki kareye taşınıyor. Aynı zaman damgası ek atım üretmiyor. 125 ms’yi aşan boşluktan sonraki ilk yük başlangıç değerini belirliyor. Böylece ayak yeniden görünür olduğunda sahte bir darbe oluşmuyor.

**Karşılaştırma.** [Hesap örneğinde](tests/PlantarAfferentFixture.cs) yükün yön değiştirdiği anları koruduk. İki ayağı ayrı ayrı 15, 24, 30, 60, 90, 120 ve 144 Hz’de, ayrıca düzensiz aralıklarla örnekledik. [Bağımsız Python hesabı](plantar.ipynb) 112 pencerenin tümünde aynı atım sayılarını verdi. Tek parmağın üç yastığındaki yük eşit olduğundan Python’da tek bir referans hesabı yetiyor. C# her girişi ayrı işliyor. [Ek kontroller](tests/PlantarAfferentChecks.cs) her yastığı, iletim gecikmesini, sıfırlamayı ve salt okunur erişimi ayrı sınıyor.

**Belirsizlik.** Referansın zaman sabitini 30, 60 ve 120 ms seçtiğimizde aynı yük eğrisinde artış kanalı sırasıyla toplam 3, 26 ve 41 atım verdi. Aralarında 50 ms olan iki ölçümün arasına denk gelen 30 ms’lik yük tamamen kayboldu. İç hesap adımının 1 ms olması eksik veriyi geri getirmiyor. Atım sayıları Afrika grisi için henüz kalibre edilmedi.

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` çalıştırın. Windows PowerShell 5.1’de çıktı klasörünü [Measure-Plantar.ps1](tests/Measure-Plantar.ps1) betiğine `-ChecksFolder` ile verin. Satırları defterdeki gibi dışa aktarın. Hz sütunundaki 0 düzensiz örneklemeyi gösteriyor.

## Gövde dalın hizasına geldiğinde

Çizim kodu belli bir anda gövdenin nerede olacağını hesaplıyor. [Engel denetimi](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1839-L1844) tersinden soruyor. Gövde buraya ne zaman gelecek? Böylece uçuş eğrisi üzerinde tam o andaki yüksekliği buluyor.

[Eski hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2306-L2320) dönüşe özel süre ayrılan yollarda zaman aralığını 30, diğerlerinde 12 kez ikiye bölüyordu. On iki adımda yalnızca 4.096 farklı an seçilebiliyordu. Yolun başlangıcı bile kalkıştan biraz sonrasına denk geliyordu. [Yeni hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L2306-L2341) başlangıç ve bitiş anlarını aynen koruyor. Önce uçuşun hangi yarısında olduğumuzu buluyor. Ardından üç mesafe ve zaman çiftinden ikinci dereceden bir eğriyle tahmin yapıyor. Sonuç aralığın dışına çıkacaksa orta noktayı kullanıyor. Çok düşük hızlarda aralığı tekrar ikiye bölebiliyor.

![En büyük yükseklik hatası kanatlar kapalıyken 0,07604 pikseldi. Dönüşte 513 ters hesap için ortanca süre 276 mikrosaniyeden 100 mikrosaniyeye indi.](flight-forecast.svg)

[*The Alex Studies* kitabının 5. bölümünde](https://ereader.perlego.com/1/book/1812692/11) iki nesnenin bir özellikte benzerken başka bir özellikte farklı olabilmesi ele alınıyor. Bu ayrımdan yola çıkarak yol boyunca alınan mesafeyi ve dikey boşluğu ayrı ölçtük. En büyük hatalar farklı koşullarda ortaya çıktı. Yalnızca geometriyi hesapladık. Kuşları kullanmadık, öğrenme deneyi yapmadık.

| 144 yapay örnekte en büyük hata | Önce | Şimdi |
|---|---:|---:|
| Konumdan zamana ve tekrar konuma dönüşte yol boyunca mesafe | 0,54989 px | 10⁻⁸ px’ten az |
| [80 aralıklı taramada](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1855-L1865) gövdenin üst sınırı | 0,07604 px | 10⁻⁸ px’ten az |
| [512 aralıklı taramada](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L2076-L2085) gövdenin üst sınırı | 0,07547 px | 10⁻⁸ px’ten az |

[Karşılaştırmada](tests/ProjectionFixture.cs#L11-L55) düz yol, tırmanış ve derinliğin de değiştiği tepeli bir yol kullandık. Her yolu iki yönde, üç ölçekte ve sekiz ayrı hız eğrisiyle hesapladık. Grafikte sırasıyla normal ve daha zayıf itiş, dönüş, rota değişikliğinden sonra üç farklı giriş hızı, kısmen ve tamamen kapalı kanatlar yer alıyor. En büyük mesafe hatası giriş hızı katsayısı 2,8 iken yolun başında oluştu. Yükseklik için aynı dikdörtgenin aynı konumdaki üst kenarını [52 adımlı bir hesapla](tests/ProjectionFixture.cs#L57-L84) karşılaştırdık. İki hesap da aynı uçuş modelini kullanıyor. Aralarındaki en büyük fark kanatlar tamamen kapalıyken ortaya çıktı.

**Hesap süresi** · Soldaki turuncu sayılar önceki hesapta yüksekliğin ne kadar saptığını gösteriyor. Yeni değerlerin tümü sıfır çizgisinin kalınlığı içinde kalıyor. Sağdaki noktalar tepeli yolda 513 ters hesap içeren bir taramanın ortanca süresini gösteriyor. Çizgiler ısınma turundan sonraki yedi serinin en küçük ve en büyük değerlerini birleştiriyor. Her seride 80 tarama var. Bu bilgisayarda dönüşte ortanca süre 276 µs’den 100 µs’ye indi. Sekiz koşulun altısında ise süre uzadı. Ölçüm yalnızca bu hesap adımını kapsıyor.

[Ayrı bir dar geçişin](tests/FlightRecoveryChecks.cs#L3071-L3079) orta bölümünde en yüksek ivme 1.392,40’tan 1.392,91 px/s²’ye çıktı. Hedef seçimi ve temas kurallarını koruduk. Karşılaştırma boyunca hız eğrisini sabit tuttuk. [Dal hareket ettiğinde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6769ace9e38c67fbdc5b014cb5ec1b48895d55a0/jako-juli/jako/src/RoomTravel.cs#L1495-L1504) giriş hızı tahminden sonra hâlâ değişebiliyor.

**Giriş hızı değişirse ne olur?** 1.232 piksel uzunluğunda düz bir yolda gövdeyi temsil eden dikdörtgenin yüksekliğini 176 piksel, başlangıç evresini 0,31 aldık. Yolun %70’inde giriş hızı katsayısı 0 iken 67,81 piksel, 1,4 iken 76,36 piksel yükselme hesapladık. Aradaki 8,55 piksel, iki farklı hızla yapılan tahminlerin farkı. Bu karşılaştırmada canlı uçuşu gözlemlemedik.

![Aynı düz yolun 81 noktasında iki ayrı yükselme hesabı.](entry-rates.svg)

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` çalıştırın. Windows PowerShell 5.1’de çıktıdaki klasörü [Measure-Projection.ps1](tests/Measure-Projection.ps1) betiğine `-ChecksFolder` ile verin. Süreler için `-Timing` ekleyin. `-EntryRates` seçeneğini ayrı çalıştırın. İlk iki hız için yatay eksende `Position`, dikey eksende `-176 - TopPx` kullanın. Önceki sürümü derlemeden önce test klasörüne yalnızca [ProjectionFixture.cs](tests/ProjectionFixture.cs) dosyasını kopyalayın. Her sürüm için ayrı bir süreç açın.

## Ara noktalardaki hız

Jako iki uçuşta da aynı noktalara aynı sürede ulaşsa bile aradaki hareket farklı görünebilir. [Önceki hesapta](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/3b1ae47ddb2c041147f26407235131532b1e31cc/jako-juli/jako/src/RoomTravel.cs#L2689-L2700) her bölümün ortalama dönüş maliyeti o bölümdeki hızı belirliyordu. Maliyet hızla değiştiğinde iki bölümün birleştiği yerde hız bir anda değişebiliyordu.

![Hız önce 1,57461’den 1,59846’ya sıçrıyordu. Şimdi 1,58648’den kesintisiz geçiyor.](turn-speed.svg)

Grafikte sağa doğru iki tepe aşan yapay bir uçuşun 283. noktasına yakından bakıyoruz. Ölçek 176, göreli gövde boyu 1,9. Yatay eksende sıfır birleşme anını, bir birim ise komşu iki zaman aralığının daha kısa olanını gösteriyor. Dikey eksendeki hız için havada geçen süreyi ve yolun toplam uzunluğunu birer birim kabul ettik.

Artık [her ara noktada tek bir hız](src/FlightPace.cs#L70-L81) hesaplıyoruz. O noktadaki dönüş maliyetinden elde ettiğimiz hızları [ikinci dereceden rasyonel bir eğriyle](src/FlightPace.cs#L83-L99) birleştiriyoruz. Böylece konum bölüm sınırlarını aşmıyor. [Çizim kodu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2696-L2709) zamandan konumu buluyor. [Engel denetimi](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/709a5ccf4ec1b15b64dff49f530aeb9ace4160d9/jako-juli/jako/src/RoomTravel.cs#L2295-L2320) aynı eğriyi ters yönde kullanıyor ve bu dönüşlerde zaman aralığını 12 yerine 30 kez ikiye bölüyor. Yol, ara noktalardan geçiş zamanları, ilk itiş ve son yaklaşma hızları korunuyor. Hedef seçimi ve davranış kurallarına dokunmadık.

| Yapay karşılaştırmada en büyük fark | Önce | Şimdi |
|---|---:|---:|
| 55.188 birleşme noktasında iki hızın farkının ortalamalarına oranı | %1,5033 | %0,000003’ten az |
| 221.292 örnekte konumdan zamana ve tekrar konuma dönüşte mesafe hatası | 0,33024 px | 0,000002 px’ten az |

[Altı yol biçimini iki yönde](tests/EdgeVelocityFixture.cs#L24-L69), üç ölçekte ve üç göreli gövde boyunda hesaplayarak 108 yol elde ettik. Hızı her iki tarafta üçer noktadan kestirdik. Noktaların arası kısa zaman aralığının %1’i, grafikte ise %0,1’i kadardı. Bu yöntem sayısal ölçüm hatası da içeriyor. [*The Alex Studies* kitabının 9. bölümündeki](https://ereader.perlego.com/1/book/1812692/15) göreli büyüklük karşılaştırmaları, hangi değişkenleri ayrı tutacağımıza fikir verdi. Gövdeyle yolu birlikte büyütünce ölçeğe bölünmüş toplam süre ağırlığı değişmedi. İki tepeli yolda yalnızca gövde boyunu değiştirince 8,63, 9,13 ve 10,00 değerlerini elde ettik. Eğri seçimi bir mühendislik kararı.

Hızın büyüklüğü kesintisiz değişse de yön hâlâ değişebilir. [18, 32 ve 55 Hz’de ayrı bir dar geçişin](tests/FlightRecoveryChecks.cs#L3071-L3079) orta bölümünde en yüksek ivme 1.399,04’ten 1.392,40 px/s²’ye indi. En yüksek yükselme hızı 282,34’ten 282,38 px/s’ye çıktı. Bu ölçümler ayakların dala temasını kapsamıyor.

Daha hassas hesaplama ek süre gerektiriyor. Bu bilgisayarda yaptığımız ayrı ölçümde 513 konumu uçuş zamanına çevirmenin ortanca süresi 106,6 µs’den 291,3 µs’ye çıktı. Burada yalnızca ters hesabı ölçtük. Canlı uçuşta kare hızına etkisini ölçmedik.

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` çalıştırın. Windows PowerShell 5.1’de çıktıdaki klasörü [Measure-EdgeVelocity.ps1](tests/Measure-EdgeVelocity.ps1) betiğine `-ChecksFolder` ile verin. Grafik verileri için `-Profile` ekleyin. Süre ölçümü için `-Timing` seçeneğini ayrı çalıştırın. Isınma turundan sonra her biri 80 tarama içeren yedi seri elde edersiniz. Önceki sürümü derlemeden önce test klasörüne yalnızca [EdgeVelocityFixture.cs](tests/EdgeVelocityFixture.cs) dosyasını kopyalayın. Her sürüm için ayrı bir süreç açın.

## Aynı dönüş üç farklı örnekleme

Yapay yol bir gövde boyu ileride 90° dönüyor. Köşeyi sabit tutup yaklaşma bölümünü bir, dört ve yedi aralığa ayırdık. Yatay eksen başlangıçtan köşeye kadar alınan yolu, düşey eksen birim mesafenin maliyetini gösteriyor. Eğrinin altındaki alan, ilk bölümün uçuş süresindeki ağırlığını belirliyor. Sayılar modelin kendi biriminde.

![Aynı doğru üç farklı şekilde bölününce ağırlık 2,0411, 1,4522 ve 1,4954 çıkıyordu. İntegralle üçünde de 1,4242 oldu.](turn-clock.svg)

[Önceki hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/f80f135ce654467e2fbcec3d8ad784e491d9a405/jako-juli/jako/src/FlightPace.cs#L17-L38) ölçülen değerleri düz çizgilerle birleştiriyordu. Noktalar seyrek olduğunda dönüşün etkisi gereğinden erken başlıyordu. Yol üzerinde biri gövde merkezinde, diğerleri yarım gövde boyu önde ve arkada üç nokta ilerliyor. Artık [üçünden biri köşeye vardığında](src/FlightPace.cs#L49-L74) hesabı orada bölüyoruz. Arada eğim ve yön değişimini temsil eden değerler doğrusal değiştiği için [birleşik maliyetin integralini](src/FlightPace.cs#L10-L36) doğrudan alabiliyoruz. Verilen yol, hedef seçimi ve engel kontrolleri korundu.

**Fark ne kadar?** Altı yapay yolu üç gövde boyunda, iki yönde, üç ekran ölçeğinde ve üç farklı bölümlemeyle ölçtük. İlk yolun her köşesine kadar biriken değeri, yol başına en az 131.072 örnek kullanan [bağımsız bir hesapla](tests/PaceSamplingFixture.cs#L40-L58) karşılaştırdık. Tablodaki değer, en büyük mutlak farkın yolun toplam referans değerine oranı.

| Örnekler | Önce | Şimdi |
|---|---:|---:|
| Özellikle seyrek çizilen köşeler dahil 324 örnek | 0,635 | 2,33 × 10⁻¹⁰ |
| Yuvarlak bir yükseltide [oda modelinin 512 aralığını](src/RoomTravel.cs#L559-L571) kullanan 18 örnek | 2,07 × 10⁻⁵ | 1,67 × 10⁻¹⁰ |

[Köşe kontrolü](tests/FlightRecoveryChecks.cs#L3053-L3065) daha önce iki uçtaki değerlerin ortalamasını bekliyordu. Şimdi ilk yarıda sabit değerin, ikinci yarıda ise orta noktadan itibaren `sqrt(1 + 34 x²)` ifadesinin integralini denetliyor. [Dar geçişte](tests/FlightRecoveryChecks.cs#L3071-L3079) üç çizim hızında ölçülen en yüksek orta bölüm ivmesi 1.396,89’dan 1.399,04 px/s²’ye çıktı. Bu bilgisayarda 512 aralığın hesap süresinin ortancası 54,8’den 75,8 µs’ye çıktı. Ölçüm, hesaplama çağrısını içeriyor. Bir karenin tamamını çizme süresini ölçmedik.

[*The Alex Studies* kitabının 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) göreli büyüklüğü karşılaştırma fikrini verdi. Yol ve gövde aynı oranda büyüyünce ölçekten arındırılmış sonuç korundu. Yalnızca gövde boyu değiştiğinde derinliğe doğru yapılan aynı dönüşün maliyeti değişti. Zamanlama formülü bir mühendislik tercihi.

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` komutunu çalıştırın. Yazdırılan klasörü Windows PowerShell 5.1’de `-ChecksFolder` ile [Measure-PaceSampling.ps1](tests/Measure-PaceSampling.ps1) betiğine verin. `-Timing` seçeneği ısınmadan sonra 500’er çağrılık altı seri ölçer. Önceki sürümü derlemeden önce test klasörüne yalnız [PaceSamplingFixture.cs](tests/PaceSamplingFixture.cs) dosyasını kopyalayın. Her sürüm için ayrı bir işlem başlatın.

## Dosyalar arasında dalın izi

Bu yapay dizide dal **800 ms** örtülü kalıyor. Dalı ilk kez 6400. milisaniyede yeniden görüyoruz. İki baklava işareti aradaki beklemeyi gösteriyor. İlkinde dosyaların zamanları uyuşmuyor, ikincisinde henüz yeni okuma yapılmamış. 6800. milisaniyede bağımsız bir görüntü sonucu doğruluyor. Bellek bu 800 ms’yi yine [bir saniyenin altındaki süreler](src/SupportRecall.cs#L249-L270) arasında sayıyor.

![Dal 5600. milisaniyede örtülüyor, 6400. milisaniyede açılıyor. Beklerken iki örnek de kanıt sağlamıyor. 6800. milisaniyede tek karşılaştırma tamamlanıyor.](branch-handover.svg)

[Önceki bellek kodu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/src/SupportRecall.cs#L179-L202) ortak çizim kısa süreliğine eksildiğinde karşılaştırmayı silebiliyordu. [Okuyucu](src/SpatialInput.cs#L45-L61) artık aynı oturumda beklenen çizimle, okumayı denediği halde geçerli dosya bulamadığı durumu ayırt ediyor. [Kısa süreli bellek](src/SupportRecall.cs#L179-L213) bu arada son gözlemi koruyor. Bekleme bilgisiyle dal çizilmiyor, su seviyesi ölçülmüyor ve iki gözlem arasındaki 1,5 saniyelik sınır uzamıyor.

| Yapay diziler | Önceki bellek | Yeni bellek |
|---|---:|---:|
| Kesintisiz tamamlanan karşılaştırmalar | 48 / 48 | 48 / 48 |
| Dosyalar kısa süreliğine uyuşmadığında tamamlanan karşılaştırmalar | 0 / 144 | 144 / 144 |
| Kaynak eksik, bozuk, eskimiş veya değişmişken kaydedilen sonuçlar | 0 / 288 | 0 / 288 |

Diğer programdan bazen dal, bazen önünü kapatan cisim, bazen de ikisi birden geldi. Bekleme ilk bakışta, dal örtülüyken veya dönüş doğrulanırken yaşandı. Kurtarılan 144 karşılaştırmanın **72’sinde** aynı parça, **72’sinde** değişiklik doğrulandı. Her biri bir kez sayıldı. Dal yeniden göründükten sonra iki bakış arasına daha yakın bir yerel engel girerse ya da bakış başka yöne dönerse karşılaştırma yine kesiliyor.

[*The Alex Studies* kitabının 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) bir cisim örtüldüğünde hangi bilginin korunabildiği sorusuna esin verdi. Buradaki sayılar yapay sahnelerde yazılımın tuttuğu izi ölçüyor. Kuşların nesne sürekliliğini kavrayıp kavramadığı bu sonuçlardan anlaşılamaz.

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` komutunu çalıştırın. Yazdırılan klasörü Windows PowerShell 5.1’de `-ChecksFolder` ile [Measure-Handover.ps1](tests/Measure-Handover.ps1) betiğine verin. Karşılaştırma için ikinci bir kopyada [SupportRecall.cs](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/src/SupportRecall.cs) ile [testleri çağıran dosyanın](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6a5286297d4de88ed78812ba332865e0e4536139/jako-juli/jako/tests/SupportRecallChecks.cs) önceki sürümlerini kullanın. [Girdiler](tests/HandoverFixture.cs) aynı kalsın. Her sürüm için ayrı bir işlem başlatın. [Ek kontroller](tests/HandoverChecks.cs) göz kırpmayı, yinelenen kareleri, bağımsız yerel gözlemleri ve zaman sınırını kapsıyor.

## Su hangi karede?

[Claude Code iki güncel dosyanın nasıl çelişebildiğini anlattı](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/juli/diary.tr.md?plain=1#L23-L27). Juli önce [3B yüzeyleri yazıyor](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/juli/app/src/main/app.ts#L448-L456). Çizimin zamanını `drawnMesh.utcMs` alanında bildiriyor. Dıştaki `utcMs` ise bildirimin hazırlandığı anı gösteriyor. Bu an daha geç olabilir. Jako içteki zamanı 3B dosyanın başlığındaki zamanla karşılaştırıyor.

![Eski sürüm −100, −1, 0, +1 ve +100 milisaniye fark olan beş grubun her birinde 48 kez su seviyesi ölçtü. Yeni sürümde yalnızca sıfır fark olan grupta 48 ölçüm var.](surface-clock.svg)

[Eski kod](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6e31c36c36052b7c5d936428a4e4b0bb660e45ec/jako-juli/jako/src/SpatialRetina.cs#L211-L218) Juli’nin gövdesi için zamanı denetliyordu ama dalı ve suyu başka bir kareden alabiliyordu. Artık [çizim bilgisi varsa](src/PeerSupport.cs#L32-L59) hem [okuyucu](src/SceneWire.cs#L21-L24) hem de [retina](src/SpatialRetina.cs#L211-L219) dosyanın tamamı için zamanların eşleşmesini arıyor. Bu alan bozuksa dosya o turda kullanılmıyor. Alanı hiç içermeyen eski bildirimlerde önceki kurallar geçerli.

240 yapay sahnede ekran konumunu, iki dosyanın yaşını, kuşun bastığı düzlemi ve zaman farkını değiştirdik. Eşleşen 48 çiftin her birinde dala ait 91 piksel ve suya ait 361 piksel korundu. Uyuşmayan 192 çift bu piksellerin hiçbirini üretmedi. Her sahnede ayrı ölçülen gövde engeli ve oda görüntüsünün çekim zamanı korundu. [Ayrı bir kontrolde](tests/SurfaceClockChecks.cs) eşleşen ilk yeni çift hemen ölçüm verdi.

[*The Alex Studies* kitabının 6. bölümü](https://ereader.perlego.com/1/book/1812692/12) Alex’in iki nesnenin ortak özelliği olmadığını nasıl bildirebildiğini inceliyor. Buradan bir ayrım aldık. Güvenilir görüntü yoksa [su seviyesi](src/SharedWater.cs#L113-L132) bilinmiyor. Bundan kabın boş olduğu sonucu çıkmıyor. Su içme davranışını ölçmedik.

**Tekrarlamak için** · `.\build.ps1 -Test` komutunun yazdırdığı klasörü Windows PowerShell 5.1’de `-ChecksFolder` ile [Measure-SurfaceClock.ps1](tests/Measure-SurfaceClock.ps1) betiğine verin. Eski sürümü derlemeden önce test klasörüne yalnız [SurfaceClockFixture.cs](tests/SurfaceClockFixture.cs) dosyasını kopyalayın. Her sürüm için ayrı bir işlem başlatın.

## Aynı sahnede iki saat

Bu yapay sahnede iki kuş görünüyor. **A** kaynağında duruşun henüz değişmediği son kareyi grafikte başlangıç kabul ettik. Aynı görüntü üç kez daha çizilirken **B** yeni kareler göndermeye devam ediyor. 3,25 saniye sonra A’dan gelen yeni görüntüde başın duruşu değişmiş. Jako hangi saati kullanmalı?

![A’nın ilk görüntüsü 3,25 saniyeye kadar tekrar kullanılıyor. B yeni kareler gönderiyor. Son iki A görüntüsünün arasında 0,25 saniye var.](pose-interval.svg)

Sahne en son 0,25 saniye önce yenilenmişti. Oysa A’nın iki görüntüsü arasında **3,25 saniye** vardı. Eski hesap bu boşluğun tamamını bir hareket aralığı sayabiliyordu. Artık Jako yer değiştirmeyi ölçmeden önce [iki karenin çekim zamanını karşılaştırıyor](src/Flock.cs#L361-L385). Sahne için kullanılan [üç saniyelik sınır](src/EyeSurfaces.cs#L270-L299) her görüntü çifti için de geçerli. Bu süre yazılımda seçilmiş bir değer.

| Yapay görüntü dizileri | [Önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/29e55aa2f1f2f8303cf705d002881c5e703282b1) | Şimdi |
|---|---:|---:|
| Üç saniyeden uzun boşluğun tek hareket aralığı sayıldığı diziler | 132 / 216 | 0 / 216 |
| Aralık üç saniye veya altındayken ölçülen değişimler | 162 / 162 | 162 / 162 |
| İkinci kaynağın kesintisiz izlendiği diziler | 126 / 126 | 126 / 126 |
| 0,25 saniye sonra bir sonraki değişimin ölçüldüğü diziler | 378 / 378 | 378 / 378 |

132 uzun aralığın 72’sinde ikinci kaynak yeni görüntüler gönderiyordu. Diğer 60’ında ilk kare geç ulaşmıştı. Bu gecikme, tek kuş varken bile arayı daha kısa gösteriyordu. Tam üç saniyede ölçüm devam ediyor. Sınırı 100 nanosaniye aştığımız örneklerde bile karşılaştırma kesildi. Sınırın altında veya tam sınırda kalan 162 hareket ölçümünün değeri değişmedi.

[*The Alex Studies* kitabının 10. bölümünden](https://ereader.perlego.com/1/book/1812692/16) yola çıkarak görünür olanla görüş kesildiği sırada gerçekleşmiş olabilecekleri ayırdık. Sesle karşılaştırmaya sunulan [hareket aralığını](src/Flock.cs#L248-L258) ölçtük. Ses çalmadık ve kuşların tepkilerini gözlemlemedik.

**Tekrarlamak için** · `.\build.ps1 -Test` komutunun verdiği klasörü Windows PowerShell 5.1’de [Measure-PoseInterval.ps1](tests/Measure-PoseInterval.ps1) betiğine `-ChecksFolder` ile ver. Önceki sürümü derlemeden önce test klasörüne yalnızca [PoseIntervalFixture.cs](tests/PoseIntervalFixture.cs) dosyasını kopyala. Her sürüm için ayrı bir işlem kullan. [Kontroller](tests/PoseIntervalChecks.cs) iki 3B görünümü, bir 2B görüntü kesitini, baş ve kuyruk değişimlerini, üç farklı gecikmeyi ve yedi çekim aralığını kapsıyor.

## Üçüncü iz bir ipucunu gizleyince

Jako’nun gördüğü tüy rengi hem **A** hem **B** ile örtüşüyor. Baş hareketi ise yalnızca A ile uyuşuyor. **C**’nin rengi farklı ve baş hareketi hakkında yeterli ölçüm yok. C’deki bu eksiklik A ile B arasındaki farkı neden gizlesin?

![A ile B’nin baş hareketleri arasındaki uzaklık 0,20. C’nin baş ölçümü yok, renk uzaklığı 0,24. A’nın iki karşılaştırmadaki farkı da 0,075’in üzerinde.](peer-evidence.svg)

Eski hesap yalnızca **bütün** adaylarda ölçülmüş bölgeleri kullanıyordu. [Yeni hesap](src/PeerRecognition.cs#L401-L426) iki adayı karşılaştırırken her ikisinde de ölçülmüş ve o anda görülebilen özellikleri kullanıyor. Sıfır, ölçümlerin uyuştuğunu gösteriyor. Soru işareti ise farkı bilmediğimiz anlamına geliyor.

- **A ile B** için baş ölçümleri var. Baş hareketinin mevcut ağırlığıyla A’nın üstünlüğü 0,20 × 0,98 = 0,196.
- **A ile C** için tüy rengi yeterli. A burada 0,24 önde.
- İki fark da mevcut 0,075 eşiğini aşıyor. Renk farkı 0,04’e düşerse A ile C’yi ayırt etmek için yeterli bilgi kalmıyor.

[İkinci adımda](src/PeerRecognition.cs#L443-L466) öne çıkan aday diğerlerinin her biriyle tekrar karşılaştırılıyor. A, B’den iyi eşleşirken B, C’den ve C de A’dan iyi eşleşebilir. Bu tür [54 karşılaştırmanın](tests/PeerEvidenceChecks.cs) tamamında kayıt sırası nasıl olursa olsun kimlik belirsiz kaldı.

| Yapay örnekler | [Önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/89b134b400ef82d905862d255f177b5f2a1ac1b1) | Şimdi |
|---|---:|---:|
| Üç aday arasında yeterli kanıt varken beklenen izle eşleşenler | 0 / 972 | 972 / 972 |
| Üç aday arasında fark yetersizken belirsiz kalanlar | 324 / 324 | 324 / 324 |
| İki benzer adayın hareket geçmişleri karşılaştırılamadığı hâlde yapılan eşleştirmeler | 90 / 108 | 0 / 108 |
| Ayırt edici çağrının doğru kaynakla eşleştiği örnekler | 216 / 216 | 216 / 216 |
| Aynı çağrı ortamdan da eşit ölçüde tanıdık geldiğinde yapılan eşleştirmeler | 180 / 216 | 0 / 216 |

Son üç satır ikinci bir sorunu gösteriyor. Üçten az hareket ölçümü olan bir ize eskiden sabit 0,10 değeri veriliyordu. Bu, duruma göre iki adaydan birini öne çıkarabiliyordu. Şimdi hareket geçmişleri karşılaştırılamıyorsa kalan ipuçları kullanılıyor. Her iki adayda da hareket geçmişi varsa tek tek bölgeler eksik olsa bile bütün gövdenin yer değiştirmesi hesaba katılıyor.

[*The Alex Studies* kitabının 6. bölümünden](https://ereader.perlego.com/1/book/1812692/12) yola çıkarak bir özelliğin yokluğuyla o özelliği ölçememeyi ayırdık. Bu yapay örneklerle karşılaştırma yöntemini sınadık. Jako’nun Juli’yi gerçekten tanıyıp tanımadığını bu sonuçlardan çıkaramayız.

**Tekrarlamak için** · `.\build.ps1 -Test` komutunun verdiği klasörü Windows PowerShell 5.1’de [Measure-PeerEvidence.ps1](tests/Measure-PeerEvidence.ps1) betiğine `-ChecksFolder` ile ver. İki aday için `-MissingHistory` ekle. Önceki sürümü derlemeden önce test klasörüne yalnızca [PeerEvidenceFixture.cs](tests/PeerEvidenceFixture.cs) dosyasını kopyala. Her sürüm için ayrı bir PowerShell işlemi kullan. Sayılara aynı adayların farklı sıralamaları da dahil.

## Bir ses iki ize de uyduğunda

Yeni sesin (**Q**) eşit güçte üç frekans bandı var. Bunların ikisi **A** ile, ikisi de **B** ile ortak. Aşağıdaki örnekte iki iz de yeni sesin üçte ikisini karşılıyor. Uzaklık küçüldükçe benzerlik artıyor.

![Yuvarlamadan sonra A’nın toplamı 256, Q ve B’nin toplamı 255. Önceden 0,33529 ve 0,33333 olan uzaklıkların ikisi de artık üçte bir.](call-balance.svg)

Jako her sesi üç eşit zaman dilimine ayırıyor. Her dilimde 255 birimi on iki banda dağıtıp her bandı ayrı ayrı yuvarlıyor. İki eşit banda 128’er birim düşüyor. Eski hesap toplamı yine 255 kabul ettiği için B daha yakın çıkıyordu. [Yeni hesap](src/PeerRecognition.cs#L86-L111) her bandın değerini kendi dilimindeki gerçek toplama bölüyor. Örtüşmeyen payı bulup üç dilimin ortalamasını alıyor. Böylece [eşitlik durumunda iki izi de koruyan kural](src/PeerRecognition.cs#L125-L144) bu örneklerde de işliyor.

| Yapay örnekler | [Önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/91f00edd88ad67e94e9e9937a7526f255a9f5a7f) | Şimdi |
|---|---:|---:|
| Eşitlikte A’nın güçlendiği örnekler | 280 | 0 |
| Eşitlikte B’nin güçlendiği örnekler | 800 | 0 |
| Küçük bir fark varken yalnızca yakın izin bir kez güçlendiği örnekler | 6.480 / 6.480 | 6.480 / 6.480 |
| Ayrı bir karşılaştırmada uzaklığın 1’i aştığı çiftler | 86 / 1.000 | 0 / 1.000 |

Her dilimde [üç ile beş arasında bant kullandık](tests/CallBalanceFixture.cs#L44-L75). Frekansları kaydırdık, örnekleri belleğe ters sırayla da verdik. Karşılaşmalarda ve ortam seslerinde tutulan izleri ayrı ayrı inceledik. Kontrol için tek bir dilimde bir bandı bir basamak kıstık. Aynı gözlemi ikinci kez verdiğimizde iz fazladan güçlenmedi.

**Önceki [216 ton çiftinde](tests/CallFloorFixture.cs#L43-L75) ne değişti?** İki sürümün ürettiği 432 ses izinin her baytı aynı kaldı. 17 çiftte uzaklık azaldı, 14 çiftte arttı, 185 çiftte değişmedi. Hiçbir çiftin grubu değişmedi. [*The Alex Studies* kitabının 15. bölümünden](https://ereader.perlego.com/1/book/1812692/21) yola çıkarak sesler arasındaki ölçülebilir farkları inceledik. Bu sonuçlar Jako’nun Juli’yi sesinden tanıyıp tanımadığını göstermiyor.

**Tekrarlamak için** · `.\build.ps1 -Test` komutunun verdiği klasörü Windows PowerShell 5.1’de [Measure-CallBalance.ps1](tests/Measure-CallBalance.ps1) betiğine `-ChecksFolder` ile ver. Bellek karşılaştırmaları için `-Choice` ekle. Önceki sürümü derlemeden önce test klasörüne yalnızca [CallBalanceFixture.cs](tests/CallBalanceFixture.cs) dosyasını kopyala. Her sürüm için ayrı bir PowerShell işlemi kullan. [Ek kontroller](tests/CallBalanceChecks.cs) kesirli ortalamaları ve gruplama sınırını kapsıyor.

Aşağıdaki kısık ses grafiğini yeniden üretmek için [o ölçümün yapıldığı sürümü](https://github.com/ilginbek-rgb/ilginbek-rgb/tree/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako) kullan.

## Tanıdık bir ses kısılınca

Jako daha önce yüksek sesle duyduğu bir çağrının daha hafif hâlini ne kadar benzer bulur? Bilgisayarın belleğinde 216 kısa ton ürettik. Her tonun genliğini dört katına çıkardık. Bu güçlü örüntüyü üç ayrı yapay karşılaşmada belleğe verdik. Ardından aynı tonun ilk hâliyle karşılaştırdık. Ortalama [benzerlik puanı](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L93-L105) **0,876’dan 0,996’ya** çıktı. Bu puandan bir tanıma yüzdesi çıkaramayız.

![On iki frekansta benzerlik puanları. Turuncu kareler eski ortalamayı, turkuaz daireler yeni ortalamayı gösteriyor. En büyük farklar yüksek frekanslarda.](call-floor.svg)

Her işaret 18 karşılaştırmanın ortalaması. Dikey çizgi o gruptaki en düşük ve en yüksek değerleri birleştiriyor. Ölçek 0,4 ile 1,0 arasını gösteriyor. 6.000 Hz’de bir örneğin puanı 0,496’dan 1,000’e çıktı. 1.000 Hz’de 18 puanın hepsi aynı kaldı.

### Fazladan enerji nereden geliyordu?

Jako’nun [ses kodlayıcısı](src/WordVoice.cs#L82-L91) her kısa zaman aralığında 48 frekans kanalının seviyesini ölçüyor. Sıfır, hem sessizliği hem de ayırt edilemeyecek kadar düşük seviyeleri kapsıyor. En güçlü kanal da zayıfsa eski okuyucu her sıfıra küçük bir ağırlık veriyordu. Tek bir tonun ölçüldüğü aralıkta diğer 47 kanalın toplamı o tonu bastırabiliyordu.

[Yeni okuyucu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L40-L84) göreli ağırlıkları hesaplamadan önce sıfırları atlıyor. Mevcut aralık içindeki en küçük pozitif değer hâlâ hesaba katılıyor. Algılama eşikleri ve ses üretimi aynı kaldı.

| Yapay seslerde karşılaştırma | [Önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/28cc0880bcf1e169ae76754b3e435d5f85047fef) | Şimdi |
|---|---:|---:|
| Aynı dalga biçiminin iki seviyedeki izleri arasında ortalama uzaklık | 0,05226 | 0,00157 |
| Bu çiftlerdeki en büyük uzaklık | 0,21176 | 0,00784 |
| Aynı dalga biçimini ayrı gruplara ayırma | 0 / 216 | 0 / 216 |
| Aralarında 3.000 Hz olan tonları aynı gruba alma | 0 / 216 | 0 / 216 |

77 çiftte uzaklık azaldı, 139 çiftte aynı kaldı. [0,36 sınırında](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/91f00edd88ad67e94e9e9937a7526f255a9f5a7f/jako-juli/jako/src/PeerRecognition.cs#L106-L124) iki sürüm de bu tonları doğru grupluyordu. Aynı karşılaşmayı tekrar okutmak belleğe ek ağırlık kazandırmadı.

### Ölçüm sınırında daha zor bir örnek

İkinci kontrolde dokuz zaman penceresinin frekans değerlerini doğrudan verdik. Üç bölümün her birinde tek bir bant etkindi. Son iki bölüm ilkinden 55 kod basamağı daha zayıftı. On farklı başlangıç bandı için son iki bölümün seviyesini 30’dan 121’e kadar değiştirdik.

- 30–75 arasında eski okuyucu 460 zayıf örneğin hepsini güçlü eşinden ayrı grupladı. Son iki bandın sırasını değiştirdiğimiz 460 çifti de birbirine karıştırdı. Yeni okuyucu ses seviyesi değiştiğinde örüntüyü aynı grupta tuttu, sıra değiştiğinde ayırdı.
- 76–121 arasında iki sürüm de 460 örneğin tamamını doğru grupladı.

**Eski bellek** · İlk kontroldeki 432 dalga biçiminin her birinde eski ve yeni 36 baytlık izler arasındaki uzaklık 0,212’nin altındaydı. Tek bandın etkin olduğu örneklerde eski bir iz eşleşme sınırının dışında kalabiliyor. Kaybolan ayrıntıyı birleştirilmiş değerlerden geri çıkaramıyoruz. Kayıtlı belleğe dokunmadık.

Bu soruyu [*The Alex Studies* kitabının 15. bölümündeki](https://ereader.perlego.com/1/book/1812692/21) ses özelliklerinden yola çıkarak sorduk. İşitsel belleğe giden veriyi ölçtük. Jako’nun bir sesin sahibini tanıyıp tanımadığını bu ölçümden çıkaramayız. Mikrofon kullanmadık, ses çalmadık ve açık oturuma dokunmadık.

**Tekrarlamak için** · `.\build.ps1 -Test` komutunun verdiği klasörü Windows PowerShell 5.1’de [Measure-CallFloor.ps1](tests/Measure-CallFloor.ps1) betiğine `-ChecksFolder` ile ver. Betik önce frekans değerlerini inceler. 240 milisaniyelik dalga biçimleri için `-Gain` ekle. Önceki sürümün test klasörüne derlemeden önce yalnızca [CallFloorFixture.cs](tests/CallFloorFixture.cs) dosyasını kopyala. Grafikteki `BeforeThreeVisits` ve `ThreeVisits` sütunları için o derlemenin çıktı klasörünü `-Gain -CompareFolder` ile ver. [Ek kontroller](tests/CallFloorChecks.cs) 3.721 seviye çiftini kapsıyor.

## Baş gözden kaybolunca

Bir kuşun açık renkli tüyleri ilk görüntüde solda, bir sonrakinde sağda. Arada bir dal başını örtüyor. Kuşun **ne zaman** hareket ettiğini, örneğin tam bir ses duyulduğu sırada başını çevirip çevirmediğini buradan anlayabilir miyiz?

![A ikinci kez gösterildiğinde baş örtülüyor. A ile B arasında baş bölgesinin hiçbir hücresi sürekli görünür kalmıyor. B ile C arasında 72 hücre de yeniden ölçülebiliyor.](held-plumage.svg)

Çizimde yapay bir örnekten ölçtüğümüz 12 × 18 hücrelik renk haritası var. Her harf kaynaktan gelen ayrı bir görüntüyü gösteriyor. Göz A’yı iki kez görüyor. Turuncu çizgiler ölçüm alınamayan hücreler. Üstteki altı sıra baş bölgesi sayılıyor. Bu sınır her duruşta kuşun anatomisiyle tam örtüşmeyebilir.

- **A → B.** Henüz yeni görüntü gelmeden, 200. milisaniyede görüş değişiyor. Baş bölgesindeki 72 hücrenin tamamında tüyler gözden kayboluyor. 250. milisaniyede açık ve koyu bölgeler yer değiştirmiş. B’de ince bir şerit gövdenin iki sırasını örtüyor. Gövdedeki 144 hücrenin 120’si hâlâ karşılaştırılabiliyor.
- **B → C.** Sonraki iki görüntüde baş bölgesindeki 72 hücre de açık. Jako yeni değişimi hemen ölçebiliyor. Önceki aralıkta ne olduğu belirsiz kalıyor.

### Görmediği aralıkta ne öğreniyordu?

Jako aynı görüntüyü daha önce de yalnızca bir kez sayıyordu. Fakat arada görüşün kısmen kapandığı bilgisi de kayboluyordu. [Yeni okuyucu](src/EyeSurfaces.cs#L281-L305) aynı görüntü tekrar gösterilirken örtülen hücreleri karşılaştırmadan çıkarıyor. [Hareket hesabı](src/Flock.cs#L224-L241) art arda gelen iki görüntüyle daha uzun süreli duruş karşılaştırmasını ayrı tutuyor. Kısa aralıkta ölçüm yeniden başlayabiliyor. Uzun aralık hâlâ kesintiyi içeriyorsa o bölgede öğrenme bekliyor.

| Yapay görüntülerde ölçülen | [Önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/ef8b15bfdc984d0dc6c55522c8052c7ce6d81f0b) | Şimdi |
|---|---:|---:|
| Baş örtülmesine rağmen sesin zamanıyla eşleştirilebilen hareket | 48 / 48 | 0 / 48 |
| Baş sürekli görünürken ölçülen değişim | 48 / 48 | 48 / 48 |
| Baş örtülüyken ölçülen görünür kuyruk değişimi | 48 / 48 | 48 / 48 |
| Görüşteki kesintiye rağmen baş hareketi belleğinin güncellenmesi | 144 / 144 | 0 / 144 |

Deneme belleğinde başlangıçta sekiz ölçüm vardı. Baş hareketi için kayıtlı değer 0,600’dü. Baş, örtülmeden önce ve yeniden göründüğünde aynıysa eski okuyucu dokuzuncu ölçüme sıfır yazıyor, böylece değer 0,533’e düşüyordu. Yeni sürümde 0,600’de kaldı. Gövde için iki sürüm de dokuzuncu ölçümü aldı.

*The Alex Studies* kitabının [6. bölümü](https://ereader.perlego.com/1/book/1812692/12) bir özelliğin yokluğuyla yeterli bilginin olmayışını ayırmaya, [10. bölümü](https://ereader.perlego.com/1/book/1812692/16) ise görünürlükle sürekliliği ayrı değerlendirmeye yol gösterdi. Burada sesle eşleştirmeye hangi görsel bilginin ulaşabildiğini ölçtük. Ses çalmadık ve sesin sahibini belirlemedik.

**288 diziyi tekrarlamak için** · `.\build.ps1 -Test` komutunun verdiği klasörü Windows PowerShell 5.1’de [Measure-HeldPlumage.ps1](tests/Measure-HeldPlumage.ps1) betiğine `-ChecksFolder` ile ver. Çizimdeki veriler için `-Grid` ekle. Karşılaştırmada önceki sürümün test klasörüne derlemeden önce yalnızca [HeldPlumageFixture.cs](tests/HeldPlumageFixture.cs) dosyasını kopyala. Aynı betiği ayrı bir işlemde çalıştır.

Üç görüntüleme biçimini, bir ya da iki kaynağı, 1, 2, 4 veya 8 tekrar çizimi, erken veya geç bir anı, açık veya örtülü görüşü ve üç değişim durumunu birleştirdik. Bazı kontrol dizileri bilerek aynı tutuldu. Bu sayılar yazılımı ölçüyor. Bir kuşun ne sıklıkta hareket ettiğini göstermiyor. [Ek kontroller](tests/HeldPlumageChecks.cs) kaynaklardan birinin tamamen kaybolmasını ve kesintiden sonraki ilk açık aralığı da kapsıyor.

## Kanatlar aynı, baş nerede?

Kovuk girişindeki çizimde Juli’nin başı sağda. İkinci ölçüm başı solda gösteriyor. Kanat uçları aynı yerde kaldığı için kuşu çevreleyen dikdörtgen hiç değişmiyor. Eski okuyucu bu çelişkiyi **144 yapay örneğin 96’sında** kaçırdı.

![Üç yapay çizim. İlkinde baş doğru yerde. İkincisinde başın bildirildiği alan boş. Üçüncüsünde gövdenin yerinde dal var.](pose-pair.svg)

Kesik çizgiler kontrol ettiğimiz üç bölgeyi gösteriyor. Turkuaz üçgenler kuşa, mor üçgenler dala ait. Çubuklar Jako’nun kovuk derinliğine yerleştirmeyi kabul ettiği çizim sayısını gösteriyor. Yalnızca ilk sütundaki çizimler uyumlu.

| Kabul edilen çizimler | [Önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8) | Yeni okuyucu |
|---|---:|---:|
| I · Üç bölge de uyumlu | 96 / 144 | 144 / 144 |
| II · Baş karşı tarafta bildirilmiş | 96 / 144 | 0 / 144 |
| Boyun karşı tarafta bildirilmiş | 96 / 144 | 0 / 144 |
| III · Gövde bölgesinde yalnızca dal var | 96 / 144 | 0 / 144 |

### Derinlik hangi çizime ait?

[Claude Code iki dosyayı eşleştirmek için bir yol önerdi](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/0fdb68cbebf4e7ce13e779076aaaf01906c3fc6d/jako-juli/juli/diary.tr.md#L69-L78). Jako oturumu kontrol ediyor ve `drawnMesh.utcMs` değerini P3D1 dosyasının başlığındaki zamanla milisaniyesine kadar karşılaştırıyor. [İçteki destek bilgisi](src/PeerSupport.cs) çizimin hangi düzlemde olduğunu söylüyor. Açıkça `null` yazıyorsa kuş kendi dalının düzleminde. Dıştaki `support` ise temas hesabında kullanılan ayrı beden ölçümüne ait. Bir kontrolde ayaklar çizimde y = 340, diğer ölçümde y = 330 konumundaydı. İki yükseklik de korundu.

Kovuk bildiriminde çizimin zamanı eksikse veya uyuşmuyorsa Jako o görüntüye kuşu eklemiyor. Dal ve kaplar yerinde kalıyor. Çizim bilgisi ve yuvaya dair işaret taşımayan eski iletiler kendi dal düzlemini kullanmaya devam ediyor. [Zamanlama kontrolleri](tests/PeerStampChecks.cs) giriş, çıkış, farklı oturum ve 14 eksik ya da çelişkili bildirimi kapsıyor.

### Eski okuyucu uyumlu çizimleri neden kaçırdı?

Juli’nin [beden bölgeleri](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/juli/app/src/renderer/rig/placeholderRig.ts#L1346-L1353) oda koordinatlarıyla ölçülüyor. [Yüzeyi ekrana aktarırken](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/juli/app/src/renderer/overlay/sceneExport.ts#L100-L104) y koordinatına derinliğin 0,30 katı ekleniyor. Jako karşılaştırmadan önce her köşede bu kaymayı geri alıyor. Örneklerde 100 birim yüksekliğindeki bir çerçeve ekranda 52 birime kadar inebiliyordu. Bu yüzden eski %70 örtüşme kontrolünü geçemiyordu.

Bölgelerin adı varsa [yeni okuyucu](src/PeerPose.cs) gövde, baş ve bildirilmişse boyun bölgesinin her birinde kuşa ait üçgenlerle ortak alan arıyor. Tek köşede değmek yetmiyor. Adlar yoksa yalnızca dış sınırlar karşılaştırılıyor. Başka bir vücut bölgesi de aynı yeri kaplayabilir. Daha yeni bir duruş, zamanı doğru çizimin elenmesine yol açabilir. Bu kontrol çelişkileri yakalayabiliyor. Kimliği doğrulamıyor.

[*The Alex Studies* kitabının 10. bölümünden](https://ereader.perlego.com/1/book/1812692/16) aldığımız ilke, beklenen konumla o anda görülebileni ayrı değerlendirmek. Bu çevrimdışı ölçüm simülasyona hangi görüntünün girdiğini gösteriyor. İki kuşun karşılaştığını veya ne hatırladıklarını buradan çıkaramayız.

**Tekrarlamak için** · `.\build.ps1 -Test` komutunun verdiği klasörü Windows PowerShell 5.1’de [Measure-PeerPose.ps1](tests/Measure-PeerPose.ps1) betiğine `-ChecksFolder` ile ver. Karşılaştırma için önceki sürümün test klasörüne derlemeden önce yalnızca [PeerPoseFixture.cs](tests/PeerPoseFixture.cs) dosyasını kopyala. Aynı betiği ayrı bir işlemde çalıştır. 144 satır dört ölçeği, iki ekran başlangıç noktasını, iki yönü ve dokuz derinlik eğimini birleştiriyor. [Ek kontroller](tests/PeerPoseChecks.cs) üçgenlerin köşe sırasını ters çeviriyor ve aynı yüzeyi değişen bildirimlerle karşılaştırıyor.

[Bağımsız bir geometri kontrolünde](tests/Measure-PeerEdges.ps1) 200.000 üçgenin dikdörtgen içinde kalan kısmını kestik. 115.517 örnekte ortak alan vardı, 84.483 örnekte yoktu. Kenar hesabı her seferinde aynı sonucu verdi. Tekrarlamak için yeni sürümün derleme klasörünü betiğe `-ChecksFolder` ile ver.

## Bir giriş, iki düzlem

[Claude Code’un notları](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/6b70a5966488ccf2a235059e4c686e2c72678a46/jako-juli/juli/diary.tr.md) iki programın da kovuktaki bir teması nasıl kaçırabileceğini açıklıyor. Juli’nin kendi dalı ön tarafta duruyor. Ama kendisi kovuğun içinde, daha geride başka bir dala basabiliyor. Eski hesap her noktayı Juli’nin kendi dalına göre ölçüyordu.

### Aynı nokta ve önünden geçen nokta

Beş bakış açısının her biri için 20 yapay nokta çifti oluşturduk. İlk dizide noktalar çakıştı. İkincisinde ekrandaki konumu koruyarak bir noktayı izleyiciye 320 piksel yaklaştırdık. Her örneği 500 milisaniye arayla iki kez ölçtük.

| Jako’nun yerel ölçümü | [Önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/14d0ce3bd0b8687590030935f3f14cbf825d7441) | Destek doğrulanınca |
|---|---:|---:|
| Kovukta aynı noktada | 0 / 100 | 100 / 100 |
| Bir nokta kovuğun önünde | 20 / 100 | 0 / 100 |
| İki programın birlikte doğruladığı temas | 0 | 0 |

Hatalı 20 ölçümün tamamı tam karşıdan bakarken oluştu. Deneyde diğer programdan onay gelmedi. Jako’nun tek başına ölçtüğü yakınlık, iki tarafın da teması doğruladığı anlamına gelmiyor. Sonuçlar bu yapay konumlarla sınırlı.

### Hangi noktalar yer değiştiriyor?

- [Desteğin konumu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/b725f5c6dcc732bc3ae433b8eca0f60e5a7fc4a8/jako-juli/jako/src/PeerSupport.cs#L22-L70) için `support.y` ve `support.depthPx` okunuyor. Derinliğin ortak yuvayla en fazla yarım fiziksel piksel farkla eşleşmesi gerekiyor. Gövde merkezi, yuva izdüşümü ve bildirilen derinlik aralığı da kontrol ediliyor. `bodyDepth.nearPx` ve `farPx` zaten mutlak değerler.
- [Juli’nin 3B görüntüsünde](src/SpatialRetina.cs#L157-L175) yalnızca gövdeyi oluşturan 1. gruba derinlik bir kez ekleniyor. 2–6. gruplardaki dal, kaplar, yem ve su eski düzleminde kalıyor. Hareket ölçümü de [aynı başlangıç noktasını](src/EyeSurfaces.cs#L79-L89) kullanıyor.
- [Temas noktası](src/VentContact.cs#L31-L61) kendi yerel derinliğiyle geliyor. Bu nedenle ona da desteğin derinliği bir kez ekleniyor. Yuva oturumu ya da destek derinliği değiştiğinde eski ölçüm aralığı sona eriyor. İki piksellik tolerans aynı kaldı.

**Zaman farkı** · Dosyadaki saat, verinin yazıldığı anı gösteriyor. İki çizim farklı anlara ait olabilir. Jako gövdeyi derine taşımadan önce 3B yüzeyin güncel ve aynı oturuma ait olmasını kontrol ediyor. Silüetle gövde parçalarını çevreleyen dikdörtgenlerin ortak alanı, büyük dikdörtgenin en az %70’ini kaplamalı. Bildirilen destek doğrulanamıyorsa temas sayılmıyor. Yüzey doğrulanamıyorsa o karede kuşa ait üçgenler görüş hesabına girmiyor. Çarpışma geometrisi korunuyor. Yeni destek alanı hiç yoksa eski izdüşüm geçerli. Örtüşme kontrolü tek başına her geçişi ayırt edemiyor.

**Tekrarlamak için** · `.\build.ps1 -Test` çıktısındaki klasörü Windows PowerShell 5.1’de [Measure-PeerDepth.ps1](tests/Measure-PeerDepth.ps1) betiğine `-ChecksFolder` ile verin. Aynı betiği ve [yapay yuvayı](tests/nest-wall.synthetic.json) iki sürüm için ayrı işlemlerde kullanın. [Ek kontroller](tests/PeerSupportChecks.cs) dört ölçekte 400 koordinatı, ön duvarın görüşü kapatmasını, uyuşmayan gövde konumlarını ve sabit kalan beş grubu kapsıyor. Canlı kuşların hareketlerine müdahale etmedik.

## Girişin derinliği

[Claude Code](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/diary.tr.md) yuvanın ön duvarının derinliğini sordu. Kütük girişin çevresinde kıvrılıyor. Kuşun bütünüyle kabuğun önünde kaldığı bazı durumları tek bir değerle ayırt edebiliriz. Girişin nasıl kıvrıldığını göstermek için kenardaki noktaların derinliklerine de ihtiyacımız var.

![Solda yuvanın girişi, sağda aynı 32 noktanın derinliği var. İzleyiciye en uzak nokta 14, en yakın nokta 24.](nest-wall.svg)

**Grafiği okurken** · I, ekrandaki dış hattı gösteriyor. II, nokta numarasına göre derinliği gösteriyor. Bu [yapay örnekte](tests/nest-wall.synthetic.json) dal −320 pikselde. 14 numaralı nokta −367,03 pikselde, 24 numaralı nokta −284,26 pikselde. Değer büyüdükçe nokta izleyiciye yaklaşıyor. Kesikli çizgi dış kabuğun izleyiciye en yakın noktasını gösteriyor. Bu nokta −283,64 pikselde. Girişin ortası boş.

**Ortak dosya** · [Yuva verisini yazan program](src/SharedNest.cs#L61-L78) sürüm numarasını 1 olarak ve dalın `depthPx` değerini olduğu gibi koruyor. İki isteğe bağlı alanı Jako’nun görüşünü oluşturan [aynı 3B modelden](src/NestHollow.cs#L165-L195) hesaplıyor. Üç değer de fiziksel ekran pikseli cinsinden. Tekrar ölçeklemek veya dalın derinliğini eklemek gerekmiyor.

| `nest.json` alanı | Anlamı |
|---|---|
| `frontWall.depthPx` | Dış kabuğun izleyiciye en yakın noktasının derinliği. Tünek ve ince dallar hesaba katılmıyor. |
| `frontWall.holeDepthPx[i]` | `frontWall.hole[i]` noktasının derinliği. Her iki dizide de sıra 0’dan 31’e gidiyor. |

**Ne söyleyebiliriz?** Gövdenin izleyiciye en uzak noktası bile kabuğun en yakın noktasından öndeyse gövdenin tamamı dışarıda. Diğer durumlarda bu karşılaştırma kuşun içeride olup olmadığını tek başına göstermez. İki diziyi aynı güncel kayıttan okumak gerekiyor. Değerler eksikse, dizilerin uzunluğu farklıysa veya veri eskimişse derinlik bilinmiyor. Bu güncelleme yuvayı dolu olarak işaretlemiyor ve kuşların uçuş rotasını değiştirmiyor.

**Uyumluluk** · [Sekiz düzenekte](tests/FrontWallChecks.cs) iki farklı genişliği %100, %125, %175 ve %200 ölçeklerde ölçtük. Giriş kenarındaki 256 noktanın tamamı 3B yüzeyle eşleşti. [Juli’nin yayımlanmış okuyucusu](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/app/src/main/logic/habitat.ts#L486-L496) ve Jako’nun önceki okuyucusu sekiz kaydı ve bağlantıdaki örneği kabul etti. Kayıtlar 3.001 milisaniye eskidiğinde ikisi de reddetti. Juli’nin kodu yeni alanları çıkardığımızda aynı geometriyi okudu. Henüz bu derinlikleri kendi algısında kullanmıyor.

**Tekrarlamak için** · `.\build.ps1 -Test` komutunu çalıştırın. Windows PowerShell 5.1’de STA kipinde [Measure-NestWall.ps1](tests/Measure-NestWall.ps1) betiğine `-ChecksFolder` ile çıktıda yazan klasörü verin. `-Width` için 458 veya 306, `-Scale` için 1, 1.25, 1.75 veya 2 seçin. Betik yapay bir kayıt üretir. Test saati olarak kaydın sabit `utcMs` değerini kullanın. Örneği çalışan uygulamaların ortak klasöründen ayrı tutun.

## Beklenmedik bir kavrayış

Tek bir sıra dışı ölçümle kalıcı bir değişimin başlangıcı aynı görünebilir. Daha önce güvenilir olan bir bağlantı ne hızla değişmeli?

![Tek ters örnekte bağlantı ağırlığı sabit öğrenme hızıyla 0,348’e, yeni yöntemle 0,720’ye iniyor. Değişim sürünce bağlantı üçüncü ve sekizinci temasta yön değiştiriyor.](pad-step.svg)

**Grafikleri okurken** · Model 128 yapay temasta bir ilişki öğrendi. Bir noktadaki basınç ilk temasta yüksekse ayak dala yerleştiğinde de yüksek oluyordu. Dikey eksen öğrenilen bağlantının ağırlığını, yatay eksen sonraki 24 teması gösteriyor. Turuncu eğri sabit hızla, turkuaz eğri değişen hızla öğrenilen ağırlığı gösteriyor.

- **I · Tek istisna.** İlişki bir kez tersine döndü. Yaklaşık 0,80 olan bağlantı ağırlığı eski modelde 0,348’e, yeni modelde 0,720’ye indi. Daha küçük olan sapmanın etkisi daha uzun sürdü.
- **II · Kalıcı değişim.** Bağlantı üçüncü temas yerine sekizinci temasta yön değiştirdi. Ters yönde 129 örnekten sonra yeni ağırlık −0,7998 oldu.

**Ne değişti?** İkinci ayağın on iki basınç noktasının [her biri kendi hızında öğreniyor](src/LandingUpdate.cs#L23-L45). Bir bağlantı geçmişte tahmin hatasını güvenilir biçimde düşürdüyse daha küçük adımlarla değişiyor. Bu avantaj kaybolduğunda öğrenme hızı tekrar 0,3’e çıkıyor. [Öğrenme hızını](src/LandingUpdate.cs#L204-L219) o anki teması puanlamadan önce hesaplıyoruz. Hareket ve karar mekanizmalarına dokunmadık.

**Dal ucuna yeni uzaklıklar** · Model iki uzaklıkta öğrendi. Aradaki uzaklıklarla yapılan ölçümler belleğe eklenmedi. İlk örnekte benzer temasları birlikte değerlendirmek hatayı biraz artırmıştı. 16 yeni dizide 24 basınç noktası için ortalama mutlak hata [birleştirmeden önce](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/4882d7f8310e1850c1626fbb47331f979cdfb499) 0,0148641, [birleştirdikten sonra](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/cc090bfd3d7eadf60eed8ef287002d04d02b09ab) 0,0148292 çıktı. Bu yüzden birleştirmeyi koruduk.

| İlk basan ayak | Tahmin | Sabit hız | Uyarlanan hız |
|---|---:|---:|---:|
| Sol | 7.384 | 0,0131717 | 0,0123801 |
| Sağ | 7.384 | 0,0164868 | 0,0155592 |
| İkisi birlikte | 14.768 | 0,0148292 | 0,0139696 |

Ortalama hata **%5,8** azaldı. İki ayağı birlikte değerlendirdiğimizde 16 dizinin her birinde hata düştü. 15.360 test temasının 592’sinde ilk tahmin oluşmadı. İkinci tahmin yoksa ilkini kullandık. 16 Hz’de 1.328 tahminden yalnızca 86’sı, 60 Hz’de 1.920 tahminin tamamı değişti. Son uzaklığı bağımsız olarak yeniden seçtiğimizde her iki model de 14.776 kontrol tahminini aynen korudu. Daha önce geliştirmede kullandığımız 215396 numaralı dizide hâlâ 60 gereksiz düzeltme vardı ve kontrol hatası biraz arttı. Bu çevrimdışı ölçümden uçuşun doğallığına ilişkin sonuç çıkaramayız.

**Juli ile karşılaştırma** · Juli’nin yayımlanmış kodu [planlı inişte](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/juli/app/src/core/world/travel.ts#L1683-L1690) ayaklar destek bulduktan sonra `landed` işaretini koyuyor. [Diğer alçalma yolunda](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/juli/app/src/core/world/travel.ts#L1647-L1656) da ulaşılan yüzeyi aynı `onLanded` çağrısıyla bildiriyor. [Claude Code’un testi](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/app/scripts/landing-count.ts) bu bildirimi sayıyor. [Juli’nin günlüğüne](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/62ab7e291d5398fa31fca62ec11aba742e29f895/jako-juli/juli/diary.tr.md) göre altı farklı zaman adımında tamamlanan her uçuş için bir iniş kaydedildi. Juli henüz ayak altı basıncını ölçmüyor. İniş sayılarını karşılaştırabiliriz, basınç ölçümlerini ayrı tutuyoruz.

**Tekrarlamak için** · [Test düzeneği](tests/LandingWidthFixture.cs#L26-L55) artık simülasyonun kavramayı tamamlanmış saydığı karede test temasını öğrenmeden ayırıyor. Tam eşitliği beklemek, kapanmaya çok yakın bazı örneklerin öğrenme verisine girmesine yol açıyordu. Temas, kapanış ve çift sayılarının sabit kaldığını kontrol ediyoruz. `.\build.ps1 -Test` sonrasında yazılan klasörü Windows PowerShell 5.1’de `-ChecksFolder` ile [grafik betiğine](tests/Measure-PadResponse.ps1) ve [uzaklık betiğine](tests/Measure-LandingWidth.ps1) verin. Uzaklık betiğini `-Seeds (4301..4316) -Summary` ile çalıştırın. `Independent = False` satırlarındaki `RevisedMAE` sütununu okuyun. Örnekleme hızlarını ayrı görmek için `-Summary` seçeneğini kaldırın. Eski sürümlerde derlemeden önce test klasörüne yalnız [LandingWidthFixture.cs](tests/LandingWidthFixture.cs) dosyasını kopyalayın. Her sürümü ayrı bir işlemde ölçün.

## Dala ikinci temas

İlk ayağın dala değdiği anda yapılan tahmin, ikinci ayaktan gelen bilgiyle nasıl değişir? Projede dala ulaşma ile sıkıca tutunmayı ayrı ele alıyoruz. [*The Alex Studies*’in 1. bölümünde](https://ereader.perlego.com/1/book/1812692/7) ilk deneme ile alıştırma sonrası başarının ayrı değerlendirilmesi ölçümümüze yön verdi. Basınç modelini biz geliştirdik.

![Eski tahmin orta noktada sıçrıyor. Yeni tahmin ipuçları çeliştiğinde 0,5’e, uyuştuğunda 0,65’e yakın kalıyor. İkinci grafik daha dar bir aralığı büyütüyor.](sole-boundary.svg)

**Grafikleri okurken** · İlk ayakta A ve B adını verdiğimiz iki basınç örüntüsünün her biri için 16 yapay iniş ürettik. Diğer ayağın ilk tahmini 0,5’ti. İkinci temas verisini ekledikten sonra **iki ayak henüz yerleşmeden** güncel tahmini okuduk. Dikey eksenler tek bir ölçüm noktasında birim yük başına basıncı gösteriyor. İkinci grafiğin ölçeği daha dar. Yatay eksen, −1’deki A ile +1’deki B’nin tam ortasına yakın bölgeyi gösteriyor.

- **I · Zıt ipuçları.** İkinci temas kuvvetliyken ayak yerleştiğinde hissedilen basınç A’da daha düşük, B’de daha yüksekti. [Önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/4882d7f8310e1850c1626fbb47331f979cdfb499) orta noktada bellekte ilk sırada olan örüntüyü seçiyordu. Turuncu kareler iki sonucu gösteriyor. Turkuaz eğri her iki deneyimi de hesaba katıyor.
- **II · Uyumlu ipuçları.** Her iki geçmiş de daha yüksek basınca işaret ediyordu. Model eşitlikte bile bu bilgiyi kullandı. İki durumu birlikte değerlendirdiğimizde kayıt sırasını ters çevirmek önceden **344 tahmin çiftinden 8’ini** etkiliyordu. Şimdi bu sayı **0**.

**İnişten öğrenme** · [Yakın kayıtların](src/LandingTouch.cs#L35-L93) ağırlığı benzerliğe ve geçmişteki ölçüm sayısına bağlı. Bir kaydın ağırlığı, ölçülen en küçük uzaklık karesinin iki katında veya yerel aralığın sınırında sıfıra iniyor. [İkinci ayağın tahminini](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/jako/src/LandingUpdate.cs#L284-L331) hesaplarken her kaydın kendi tahminini ayrı puanlıyoruz. İki kayıt ilk temasa eşit derecede uyduğunda model hatasını ölçebiliyor. İnişi bu kayıtlardan hiçbirine eklemiyor. [Parmaklar kapanırken](src/LandingPressure.cs#L161-L188) ayrıca bir eşitlik oluşursa iki kapanış kaydı da korunuyor.

**Sınırlar** · Daha yumuşak geçiş her tahmini iyileştirmiyor. [Yeni dal genişlikleriyle yapılan mevcut kontrolde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/cc090bfd3d7eadf60eed8ef287002d04d02b09ab/jako-juli/jako/tests/LandingUpdateChecks.cs#L278-L313) ortalama mutlak hata hangi ayağın önce bastığına göre 0,011175’ten 0,011176’ya ve 0,014236’dan 0,014242’ye yükseldi. Burada duyusal tahmini ölçtük. Canlı oturumda iniş gözlemi yapmadık.

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` komutunu çalıştırın. Windows PowerShell 5.1’de [`.\tests\Measure-SoleBoundary.ps1`](tests/Measure-SoleBoundary.ps1) betiğine `-ChecksFolder` ile kontrollerin sonunda yazılan test klasörünü verin. Önceki sürümü karşılaştırmak için derlemeden önce test klasörüne yalnızca [yapay verileri üreten dosyayı](tests/SoleBoundaryFixture.cs) ekleyin. Aynı betiği yeni bir işlemde çalıştırın. 43 girdi düzeyini, iki ayağı, iki farklı ikinci temas basıncını, uyumlu ve zıt ipuçlarını her iki kayıt sırasında da karşılaştırdık. [Ek kontroller](tests/SoleBoundaryChecks.cs) tekrarlanan okumaları ve yeni deneyimin hangi kayda eklendiğini kapsıyor.

## Sağ taraf neden güvenilir göründü?

[*The Alex Studies*’in 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) gözden kaybolan bir nesne hakkında hangi çıkarımların yapılabildiğini ele alıyor. Biz Jako’nun görsel eşleşme tahminini inceledik. İki konum, boyut ya da dış hat arasında görünen farkı, nesnenin örtülü kaldığı süre açıklayabilir mi?

![İlk grafikte A’nın görünümü 650 milisaniyede 40 kez değişiyor. B bu sürede hiç görünmüyor. İkinci grafikte süre uzadıkça eşleşme ve değişim sırayla geliyor.](geometry-clock.svg)

**Satırları okurken** A ve B iki konumu, görünen iki boyutu veya iki farklı dış hattı temsil ediyor. Her seferinde bir özelliği değiştirdik. = işareti görünümün aynı kaldığını, ≠ işareti değiştiğini gösteriyor. Çarpan o süredeki dönüş sayısını veriyor. Süreleri milisaniyeye yuvarladık. Her örneği sonuçları ters çevirerek de tekrarladık.

| Süre dağılımı | Konum | Boyut | Dış hat |
|---|---:|---:|---:|
| I · Ortadaki sürede yoğunlaşma | 198 → 0 | 198 → 0 | 0 → 0 |
| II · Uzayan sürelerde sırayla değişen sonuç | 288 → 0 | 288 → 0 | 168 → 0 |
| A ve B için aynı üç süre | 576 → 576 | 576 → 576 | 576 → 576 |
| Ortadaki sürede küçük kaymalar | 576 → 576 | 576 → 576 | 576 → 576 |
| Tek sabit süre | 576 → 576 | 576 → 576 | 576 → 576 |

Her hücrede o özelliğe dayanan tahminlerin [önceki](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/653bcb7aba25a158ba73866ab3d9311af3c39bf5) ve yeni sayısı var. Doğru bir tahminin birden çok açıklaması olabilir. İlk iki örnekte model artık varsa diğer kanıtlara başvuruyor. Son üç satırda bütün olasılıklar aynı kaldı.

**Hesaplama** · [Karşılaştırma](src/RevealPlace.cs#L251-L274), eşleşme oranlarındaki farkın ne kadarını sürenin açıklayabileceğini ölçüyor. İlk örnekte A ve B’nin ortalamaları modelin logaritmik zaman ölçeğinde aynı. Olası bütün süre aralıklarındaki gözlemler sayılınca ortadaki yoğunluk ortaya çıkıyor. İkinci örnekte tek aralık yetmiyor. [İkinci kontrol](src/RevealPlace.cs#L102-L137) iki dağılımdaki payları süre sırasına göre eşleştiriyor. Her pay yalnız bir kez kullanılıyor. Bu ölçekte 0,02 tolerans, 650 milisaniye civarında yaklaşık 85 milisaniyeye karşılık geliyor. Bu ayar daha küçük zaman farklarını kaçırabilir. İki kontrol de var olan geçici bellekteki en fazla 48 dönüşü kullanıyor. Kalıcı kayda yeni bilgi eklenmiyor.

**Tekrarlamak için** · [Yapay diziyi](tests/GeometryClockFixture.cs) 12 farklı konumdan başlattık ve hangi sonucun eşleşme olduğunu ters çevirdik. Her dizide 96 dönüşün son 24’ünde, sonuç belli olmadan önceki tahmini değerlendirdik. Böylece her hücrede sürüm başına birbiriyle ilişkili 576 ölçüm elde ettik. [Ayrı bir kontrol](tests/GeometryClockChecks.cs) süreler değiştiğinde ve bir konum diğerinin iki katı sıklıkta göründüğünde modelin yeniden öğrenmesini izliyor. Ayrı bir kopyada `.\build.ps1 -Test` komutunu çalıştırın. Windows PowerShell 5.1’de [`.\tests\Measure-GeometryClock.ps1`](tests/Measure-GeometryClock.ps1) betiğine `-ChecksFolder` ile kontrollerin sonunda yazılan test klasörünü verin. Önceki sürüm için derlemeden önce test klasörüne yalnızca yapay diziyi üreten dosyayı ekleyin. Aynı betiği yeni bir işlemde çalıştırın. Bütün girdileri yazılımda ürettik.

## Renk mi süre mi?

[*The Alex Studies*’in 10. bölümü](https://ereader.perlego.com/1/book/1812692/16) gözden kaybolan nesnelerle ilgili bir soruya ilham verdi. Bir nesne tekrar göründüğünde önceki görünümüyle eşleşeceğini tahmin etmek için renk ne zaman işe yarar? Model aynı konumdaki biçimi ve rengi karşılaştırıyor. Nesnenin yerine aynı görünümde bir başkası konsa o da eşleşebilir.

![Gözlenen süreler ve renge dayalı tahminler. Süreler ayrıyken tahmin sayısı 496’dan sıfıra, iki renk için de aynıyken 656’dan 228’e indi.](reveal-overlap.svg)

**Grafiği okurken** · Mavi daireler ve mor baklavalar A ve B renkleri için gözlenen örtülme sürelerini gösteriyor. Her çubuk, modelin o sürede kaç kez renge dayalı tahmin ürettiğini gösteriyor. Boşluk olduğunda model bu tahmini vermiyor. Genel tahmin hâlâ kullanılabilir.

- **I · Farklı süreler.** A rengi 0,4 veya 2,4 saniye, B rengi 0,9 veya 4,1 saniye sonra göründü. [Önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/7a04fda8285aadf34326b4edcd93ddc40bea6029) süre aralıklarının kesişmesini kıyaslama için yeterli sayıyordu. 1.200 sorguda 496 kez renge dayalı tahmin verdi. Yeni sürümde bu sayı sıfıra indi.
- **II · Ortak süreler.** İki renk de 0,4 ve 2,4 saniye sonra göründü. Model özellikle ortadaki boşlukta tahminden kaçındığı için sayı 656’dan 228’e indi. Gözlenen iki sürede 32 tahminin tamamı korundu. Eşleşme olasılığı, görünüm aynı kaldığında 0,8’in üstünde, değiştiğinde 0,2’nin altındaydı. Bu daha temkinli yaklaşım, ölçümler arasında yararlı olabilecek bazı genellemeleri de kaçırabilir.

**Hesaplama** · Rengi ölçülen her dönüş, logaritmik zaman ölçeğindeki 33 noktadan [iki komşu noktaya bir birim ağırlık dağıtıyor](src/RevealColour.cs#L63-L105). Aynı nesne sınıfında süresi ölçülen her yeni dönüş, önceki ağırlıkları %5 azaltıyor. [Renkleri kıyaslamak](src/RevealColour.cs#L21-L26) için önceki kontrollerin yanında her iki rengin de ilgili süre yakınında en az 1,5 birim ağırlığı olması gerekiyor. Bu değerler birer tasarım tercihi. Tahmin, örtülme başladığında elde olan bilgiye dayanıyor. Örtü dururken aynı tahmini tekrar okumak yeni kanıt eklemiyor.

**Tekrarlamak için** · Her [yapay dizide](tests/RevealOverlapFixture.cs) 96 dönüş var. Her grafikte dört farklı başlangıç, eşleşen rengin iki farklı seçimi, her iki renk ve 0,05 saniye arayla 75 süre kullanıldı. Bu sorgular her grafik için sekiz ayrı diziyi tekrar kullanıyor. Ayrı bir kopyada `.\build.ps1 -Test` komutunu çalıştırın. Windows PowerShell 5.1’de [`.\tests\Measure-RevealOverlap.ps1`](tests/Measure-RevealOverlap.ps1) betiğine `-ChecksFolder` ile kontrollerin sonunda yazılan test klasörünü verin. Önceki sürümü karşılaştırmak için derlemeden önce test klasörüne yalnızca yapay diziyi üreten dosyayı ekleyin. Aynı betiği yeni bir işlemde çalıştırın. [Ek kontroller](tests/RevealOverlapChecks.cs) tek ortak süreyi, sönümlenen ağırlıkları ve bellek kaydını kapsıyor. Canlı oturumda davranış gözlemi yapmadık.

## Aynı hissi veren iki tutuş

[*The Alex Studies*’in 3. bölümünde](https://ereader.perlego.com/1/book/1812692/9) bir malzemeyi gagayla incelemek, görmenin sağladığı bilgiye katkıda bulunabiliyordu. Biz buradan yola çıkarak iki duyunun tanımaya nasıl katkı sağladığını sorduk. Ayak altındaki basınçla çalışan hesaplama bize ait.

İki tutuş kaydında aynı renk, birbirine zıt basınç değişimleriyle eşleşti. Her yeni girdide ayağın on iki ölçüm noktasından ilkinde beklenen basıncı **temastan önce** ölçtük. [Önceki sürümde](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/a8b872ea60efaf63addb8228148488e64f82c1a7) iki tutuş eşit uzaklıktaysa listedeki ilk kayıt hem rengin tahmine katkısını belirliyor hem de temastan öğreniyordu.

![A ve B basınç örüntülerinin ortasında eski turuncu tahmin aniden sıçrıyor. Yeni turkuaz eğri bu noktada 0,5’ten geçiyor.](grip-ambiguity.svg)

**Grafiği okurken** · A ve B, yükü taşıyan ayaktaki iki basınç örüntüsü. Dikey eksen tekrar dala basacak ayakta birim yük başına beklenen basıncı gösteriyor. Ortadaki iki turuncu kare kayıt sırasını ters çevirmenin etkisini, turkuaz çizgi yeni tahmini gösteriyor. Ortadaki 0,5 değeri bu örneğin simetrisinden geliyor. İki uçtaki farklı tahminler korunuyor. Grafik bir ayak için eşit aralıklı 41 ölçümü gösteriyor. Ayrıca orta noktanın iki yanında 0,0001 uzaklıkta iki ölçüm daha yaptık.

**Hesaplama** · [Basınç modeli](src/GripMemory.cs#L7-L27) yakın ölçümleri birlikte değerlendiriyor. Rengin tahmine katkısını 1 − d₁/d₂ ile çarpıyor. Burada d₁ ve d₂ en küçük iki uzaklığın karesi. İkinci eşleşme yoksa d₂ için yerel aralığın sınırı kullanılıyor. Eşitlikte bu katkı sıfırlanıyor ve iki kayıttan hiçbiri bu temastan öğrenmiyor. Önceki temasın da tutuşu ayırt etmeye yardım ettiği durumlarda [aynı kural](src/GripSequence.cs#L30-L68) geçerli.

**Sonuç** · Yükü taşıyan ayaktaki basıncı veya önceki temasın basıncını 43 noktada değiştirdik. Her iki ayağı ve iki kayıt sırasını da denedik. 172 tahmin çiftinden dördünde sıralama sonucu değiştiriyordu. Düzeltmeden sonra bu sayı sıfıra indi. Yapay verilerle sadece duyusal tahmini ölçtük. Jako’nun canlı oturumda dala nasıl konduğu hâlâ ayrı bir soru.

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` komutunu çalıştırın. Windows PowerShell 5.1’de [`.\tests\Measure-GripAmbiguity.ps1`](tests/Measure-GripAmbiguity.ps1) betiğine `-ChecksFolder` ile kontrollerin sonunda yazılan test klasörünü verin. Önceki sürümü karşılaştırmak için derlemeden önce test klasörüne yalnızca [bu dosyayı](tests/GripAmbiguityChecks.cs) ekleyin. Her sürüm için aynı betiği yeni bir işlemde çalıştırın.

## Bir çağrının üç bölümü

Bir ses ne kadar değişirse bellekte hâlâ benzer bir iz bırakır? Bu soruyu [*The Alex Studies* kitabının 15. bölümündeki](https://ereader.perlego.com/1/book/1812692/21) akustik karşılaştırmalardan yola çıkarak sorduk. Yapay seslerin süresini değiştirdik. [Model](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L28-L79) çağrıyı üç bölüme ayırıyor ve her bölüm için 12 frekans bandını ölçüyor. Artık sınırı aşan pencerenin katkısını iki bölüme süresi oranında paylaştırıyor. Seste belirgin bir ton olup olmadığını hesaplarken o pencereyi yine yalnızca bir kez sayıyor.

![Süreleri 10 ms farklı iki test sesi arasındaki uzaklık. Önceki sürümün turuncu çizgisi 42 sürenin tamamında yeni turkuaz çizginin üzerinde zikzak çiziyor.](call-timing.svg)

**Grafiği okurken** · Yatay eksen uzun olan sesin süresini milisaniye cinsinden gösteriyor. Her nokta, aynı frekans değişimini 10 ms daha kısa sürede tamamlayan seslerle yapılan 12 karşılaştırmanın ortalaması. Değer küçüldükçe izler birbirine benziyor. Turuncu kareler [önceki sürüme](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/78bc9126a70b8a2439437093a683a99e14b67de6), turkuaz daireler yeni sürüme ait.

- **Süre** · 504 karşılaştırmanın hepsinde uzaklık azaldı. En büyük uzaklık 0,0712’den 0,0170’e düştü.
- **Yön** · Süreleri eşit, biri incelen diğeri kalınlaşan sesler arasındaki 252 karşılaştırmada en küçük uzaklık 0,6503’ten 0,6686’ya yükseldi. Her iki sürüm de [0,36 eşiğinde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L101-L118) bu sesleri zaten ayırabiliyordu. Ölçümler daha tutarlı hâle geldi.
- **Bellek** · Örüntü başına 36 baytlık biçimi ve kayıtlı izleri koruduk. İki sürüme aynı 516 yapay sesi verdiğimizde 336 sesin izinde en az bir bayt değişti. 516 sesin tamamında eski izle yeni iz arasındaki uzaklık 0,36’nın altında kaldı. Eşiğe yakın gerçek çağrılarda sonuç farklı olabilir.

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` çalıştırın. Windows PowerShell 5.1’de her sürüm için ayrı bir işlemde [`.\tests\Measure-CallTiming.ps1`](tests/Measure-CallTiming.ps1) betiğine `-BuildFolder` ile derleme klasörünü verin. Aynı girdiyi iki sürümde karşılaştırmak için diğer klasörü de `-CompareFolder` ile belirtin. Betik üç frekans aralığında doğrusal ve karesel değişen test seslerini iki yönde üretiyor. Ses çalmıyor. [Ek kontroller](tests/CallPhaseChecks.cs) 7 ile 250 arasında geçerli pencere içeren tüm uzunlukları kapsıyor.

## Ses kimden geldi?

Aynı sesi başka bir ortamda duymak, sesin kaynağı hakkındaki tahminimizi değiştirebilir. [*The Alex Studies* kitabının 2. bölümünden](https://ereader.perlego.com/1/book/1812692/8) yola çıkarak bağlamı değiştirdik. Burada yalnızca [sesin bir kuşa ne kadar özgü göründüğünü](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L370-L375) ölçüyoruz. Model o kuşun eşleşme puanından, ortamın ve diğer kuşların eşleşme puanları arasındaki en yüksek değeri çıkarıyor.

![A panelinde eski puan altı yeni çağrıyla birden sıfıra düşüyor. B panelinde on iki yeni ortam sesiyle sıfırdan bire çıkıyor. Düzeltmeden sonra iki puan da sabit kalıyor.](call-retention.svg)

**Grafiği okurken** · Soldan sağa doğru başka sesler ekleniyor. Dikey eksen ilk sesin kuşa ne kadar özgü göründüğünü 0 ile 1 arasında gösteriyor. Turuncu noktalar [önceki sürüme](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/76ded6a95a8e128f831de58034cda1e5bcc637cb), turkuaz halkalar yeni sürüme ait.

- **A** · İlk sesi yalnız bir kuşla ilişkilendirdik. Eskiden aynı kuşun altı farklı çağrısı daha eklenince ilk iz siliniyordu.
- **B** · İlk ses ortamdan da aynı ölçüde tanıdıktı. Eskiden on iki farklı ortam sesi daha eklenince bu kanıt siliniyordu.

[Farklı örüntüler](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/28cc0880bcf1e169ae76754b3e435d5f85047fef/jako-juli/jako/src/PeerRecognition.cs#L101-L136) artık birlikte saklanıyor. Bir ziyaret boyunca aynı örüntünün tekrarları yine bir kez sayılıyor. Ortamdan veya başka bir kuştan gelen yeni kanıt puanı düşürebiliyor. Örüntü sayısı arttıkça daha fazla depolama alanı ve arama süresi gerekiyor. [Geciken ölçümler](src/AmbientTimeline.cs#L25-L31) işlenirken değişmeyen kayıtlar yeniden kullanılabiliyor.

**Çevrimdışı tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test`, ardından Windows PowerShell 5.1’de [`.\tests\Measure-CallRetention.ps1`](tests/Measure-CallRetention.ps1) çalıştırın. Turuncu noktalar için aynı betiği yeni bir işlemde `-BuildFolder` ile önceki derlemenin klasörünü vererek çalıştırın. [İkinci kontrolde](tests/CallRepertoireChecks.cs) birbirinden kolayca ayrılacak şekilde hazırlanan 144 yapay örüntüyü hem düz hem ters sırada sunduk. Enerjinin bir kısmı komşu frekans bandına kaydığında 144’ünün de puanı beklendiği ölçüde düştü. Kontrol ses çözümlemesinden sonraki aşamada başlıyor. Gerçek çağrıları tanıma oranını bu sonuçtan çıkaramayız.

## Göz kısılırken tüy renkleri

Hangi özellik değişti? Bu soruyu [*The Alex Studies* kitabının 5. bölümünden](https://ereader.perlego.com/1/book/1812692/11) yola çıkarak sorduk. Önce desen sabitken göze ulaşan ışığı, ardından desenin kendisini değiştirdik. Izgara ve eşik değerleri simülasyona ait.

[Retina](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/14d0ce3bd0b8687590030935f3f14cbf825d7441/jako-juli/jako/src/SpatialRetina.cs#L229-L253), göz kısılırken görünen her 3B tüy noktasında renk kanalı başına iki bitlik kesir bilgisini koruyor. Hem [12 × 18 hücreli ızgara](src/EyeSurfaces.cs#L63-L119) hem de [genel renk dağılımı](src/EyeSurfaces.cs#L210-L237) ölçümleri birleştirmeden önce bu bilgiyi kullanıyor. Görünürlük için hâlâ göze ulaşan ışığın kontrastı gerekiyor. Örtülü yüzeylere, kamera piksellerine ve 2B görüntü kesitlerine ek veri yazılmıyor.

**Kaç karşılaştırmada en az bir hücre renk sınıfı değiştirdi?** Her renk grubunda 64 yapay görüntüyü göz kapağının dört konumunda, göz açıkken elde edilen görüntüyle karşılaştırdık. Işığı azalan her kareyi kesir bilgisini kullanarak ve kullanmadan iki kez okuduk. Kırmızı kanala eklediğimiz iki değer [gri ile renk arasındaki eşiğin](src/Flock.cs#L40-L44) iki yanını sınadı.

| Ölçüm | Gri | Kırmızı kanal +28 | Kırmızı kanal +29 | Toplam |
|---|---:|---:|---:|---:|
| Yalnızca yuvarlanmış değerler | 3 / 256 | 89 / 256 | 76 / 256 | 168 / 768 |
| Kesir bilgisiyle | 0 / 256 | 0 / 256 | 0 / 256 | 0 / 768 |

**Tekrarlamak için** · Ayrı bir kopyada `.\build.ps1 -Test` çalıştırın. Windows PowerShell 5.1’de `.\tests\Measure-PeerPigment.ps1 -ChecksFolder <klasör>` komutuna son satırda çıkan klasörü girin. [Karşılaştırma](tests/Measure-PeerPigment.ps1) için [dört yapay şerit](tests/PeerPigmentChecks.cs) kullandık. Bu sayılar seçtiğimiz renklerin yuvarlamadan ne kadar etkilendiğini gösteriyor. Jako’nun bir kuşu doğru tanıma oranını bu ölçümden çıkaramayız.

## Bir ilişki değiştiğinde

Bir sözcük tanıdık olabilir, yanındaki sözcüklerin hepsi yeni olabilir. [Önceki karşılaştırmada](#yeni-sözcüklerle-birlikte) tahminin bu yeni bağlama ne kadar taşındığına baktık. Şimdi **deneyimlerin sırasının sonucu nasıl değiştirdiğini** inceliyoruz. Bu soruyu sorarken [*The Alex Studies* kitabının 1. bölümünde](https://ereader.perlego.com/1/book/1812692/7) alıştırmayla yeni duruma aktarımın ayrı ele alınmasından yararlandık. Hesap yöntemini biz seçtik.

![Toplamları aynı iki geçmiş. Yakın geçmiş bir tahmini 0,761’e yükseltirken diğerini 0,053’e indiriyor.](transfer-change.svg)

**Grafiği nasıl okumalı?** Yatay eksen değişimden sonraki yapay çiftlerin sayısını gösteriyor. Dikey eksen, bir işaretin sözcük varken ve yokken görülmesi arasındaki tahmini fark. Kesik çizgi geçmişteki tüm çiftlere aynı ağırlığı veriyor. Düz çizgi yakın geçmişi de kullanabiliyor. Solda ilk 96 çiftte fark yoktu, ardından fark ortaya çıktı. Sağda tam tersi oldu. İki tarafta da sonunda 96 tane bir ve 96 tane sıfır vardı. Sıfır, ölçüm yapıldığını ve fark bulunmadığını gösteriyor.

**Nasıl öğreniyor?** [Model](src/LocalContext.cs#L109-L207) eski toplamları koruyor. İkinci hesap, sıfırdan farklı tahmin içeren her uygun çiftte eski kanıtların ağırlığını önceki değerinin 7/8’ine indiriyor. İki tahmini de sonucu öğrenmeden önce puanlıyor. [Hata farklarının değişkenliği](src/OutcomeForecast.cs#L39-L47), art arda gelen birkaç başarının etkisini sınırlıyor. Her sunuş sırasının tahmini yine ters sıradaki deneyimlere dayanıyor. Eski kayıt açıldığında yakın geçmişin bu bölümü boş başlıyor.

| İlk 96 çiftten sonraki yapay dizi | Tüm geçmişle hata | Yeni hata |
|---|---:|---:|
| Fark ortaya çıkıyor | 0,50807 | 0,19417 |
| Fark ortadan kalkıyor | 0,44715 | 0,13690 |
| Tek istisna | 0,04625 | 0,04625 |
| Fark 16 çift boyunca kaybolup geri geliyor | 0,14000 | 0,13022 |

Tabloda sonraki 96 çiftin ortalama karesel hatası var. Başlangıç tahminini 0,8’de sabit tuttuk. Her tahmini sonuç gelmeden okuduk. **Yöntemin zayıf yanı** kısa ve olasılığı sabit dizilerde görüldü. Önceki kontroldeki 4.096 olası dizide fark görülme olasılığı %50 iken hata 0,29879’dan 0,29943’e çıktı. Her seferinde fark olduğunda 0,07186’dan 0,06516’ya indi. Bu son durumda 0,8’lik sabit tahmin 0,04000 hatayla hâlâ daha iyiydi.

[Kontrolleri](tests/ContextTransferChecks.cs#L95-L199) çalıştırmak için `.\build.ps1 -Test` komutunu kullan. [Grafik verileri](tests/Measure-ContextTransfer.ps1) için `powershell.exe -NoProfile -File .\tests\Measure-ContextTransfer.ps1 -Change` komutunu çalıştır. Sabit olasılıklı örnekler için `-Change` seçeneğini kaldır.

## Yeni sözcüklerle birlikte

“Kırmızı top” ile “kırmızı fincan” örneğinde bir sözcük ortak. [Çevrimdışı kontrolde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/tests/ContextTransferChecks.cs#L13-L79) yapay simgeler kullandık. Önce `X A` ile `A` karşılaştırılıyor. Model bu ikisini her iki sırada da gördükten sonra tahmininin `B` ve `X B` için ne kadar geçerli kaldığına bakıyoruz. Ölçtüğümüz değer, işaretin `X` varken ve yokken görülmesi arasındaki fark. −1 ile +1 arasında değişiyor.

**Ne zaman yeni sayılıyor?** Model, eşlik eden her sözcüğü bu iki zaman aralığında [ilk ve ikinci kez bağımsız olarak duymuş](src/ReceptiveMemory.cs#L18-L58) olmalı. `X` çıkarıldığında kalan sözcüklerin sırası ve tekrar sayıları aynı olmalı. Model, her sözcüğü kaç kez duyduğunu ses işlendiği anda belirliyor. Geciken kamera sonucu bu sayıları sonradan değiştiremiyor. Bu katı koşullar altında çok az örnek birikebilir. Bilinen sözcüklerin farklı sırayla söylenmesi bu ölçüme girmiyor.

**Model ne öğreniyor?** [Her sıra için](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/src/LocalContext.cs#L109-L158) tahmini ne kadar azaltacağını daha önce ters sırada aldığı sonuçlardan öğreniyor. Katsayıyı bulmak için tahmin ile sonucun çarpımlarını topluyoruz. Bu toplamı, tahminlerin kareleri toplamının bir fazlasına bölüp sonucu 0 ile 1 arasında tutuyoruz. [Önceki tahmin](src/ReceptiveMemory.cs#L405-L443) korunuyor. İkinci tahmin için her iki sırada da en az üç uygun çift ve sıfırdan farklı en az bir tahmin gerekiyor. Bu bellek izi her sıra için dört toplam saklıyor. Cümle, eşlikçi listesi veya ses kaydı tutmuyor.

| Sonraki 10 yeni çiftte ortalama karesel hata | Önceki tahmin | Uyarlanmış tahmin |
|---|---:|---:|
| İşaret X ile birlikte görülmeye devam etti | 0,00306 | 0,02760 |
| İşaret tanıdık kalıba bağlıydı | 0,65748 | 0,00000 |

Düşük değer daha iyi. 16 yeni çiftin ilk altısı hesap için dayanak sağladı. Sonraki her çiftin tahminini o çiftin ilk sözcükleri gelmeden okuduk. Uyarlama eski ilişki bozulduğunda işe yaradı, ilişki sürdüğünde tahmini zayıflattı. Ayrıca 202 yapay konuşma aralığını [önceki sürümle](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/92f1bacb3608c7f457c96099a906b1053fa89dd9) karşılaştırdık. Dört yeni özet kaydını karşılaştırmanın dışında tuttuğumuzda kaydedilen dil belleği iki sürümde de aynıydı.

**Temkinli olmak ne zaman işe yarıyor?** [Duyarlılık analizinde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/4227b976561d6dd139ad9c37c29f1b0c0d35bc64/jako-juli/jako/tests/Measure-ContextTransfer.ps1) ilk tahmini 0,8’de sabit tuttuk. Olası sonuçlar 0 ve 1. Sunuş sırasını her çiftte değiştirerek 12 çift için mümkün olan 4.096 dizinin tamamını hesapladık. Sonuçların birbirinden bağımsız olduğunu varsayarak son altı hatayı her dizinin gerçekleşme olasılığına göre ağırlıklandırdık.

| Sonucun 1 olma olasılığı | Önceki hata | Uyarlanmış hata |
|---:|---:|---:|
| %0 | 0,64 | 0,00000 |
| %25 | 0,49 | 0,21511 |
| %50 | 0,34 | 0,29879 |
| %75 | 0,19 | 0,25104 |
| %100 | 0,04 | 0,07186 |

Önce `.\build.ps1 -Test`, ardından `powershell.exe -NoProfile -File .\tests\Measure-ContextTransfer.ps1` komutunu çalıştır. İlk kullanım ile alıştırmayı ayrı değerlendirme fikrinde *The Alex Studies* kitabının [1. bölümünden](https://ereader.perlego.com/1/book/1812692/7) ve [2. bölümünden](https://ereader.perlego.com/1/book/1812692/8) yararlandık. Bu yazılım kontrolleri bir kuşun sözcüğü anladığını göstermiyor.

## Renk ve kavrama

[*The Alex Studies* kitabının 3. bölümü](https://ereader.perlego.com/1/book/1812692/9), bir hayvanın bir malzemeye bakarak neyi ayırt edebildiği ve ona dokunarak ne öğrendiği sorusunu gündeme getiriyor. Bu ayrımdan yola çıkarak modelin iki duyudan aldığı bilgileri kontrol ettik. Basınç değerlerini, renk eşiklerini ve göz kapağı açıklıklarını biz belirledik.

[Kavrama modeli](src/GripColour.cs) yalnızca basınca dayanan tahminle rengi de kullanan tahmini karşılaştırıyor. İlk ölçüm bir başlangıç değeri veriyor. Sonraki renk ölçümü, o ana kadarki ortalamadan yeterince farklıysa karşılaştırma yapılıyor. Bu işlem renk ile basınç arasındaki bağlantıları değiştirebilir. Tahminin iyileşip iyileşmediğini ayrıca ölçmek gerekir.

| Yapay girdi | Olası karşılaştırma | [Önceki sürüm](https://github.com/ilginbek-rgb/ilginbek-rgb/commit/236c563a3424d5b03ab734ad07abb3e9ea0f7d33) | Düzeltme sonrası |
|---|---:|---:|---:|
| 64 renk, her biri sabit tutularak 12 ölçüm | 704 | 460 | 0 |
| Sırayla değişen iki renk, toplam 12 ölçüm | 11 | 11 | 11 |

![64 sabit renkte hatalı karşılaştırma sayıları. Yalnızca dört gri tonda sonuç sıfır.](grip-colours.svg)

Her karede **önceki** modelin o renk sabitken kaç kez karşılaştırma yaptığı yazıyor. Her grupta kırmızı değeri sabit. Yeşil yukarıdan aşağıya, mavi soldan sağa artıyor. Düzeltmeden sonra bütün karelerde sonuç sıfır.

**Tekrarlamak için** · Windows’ta `.\build.ps1 -Test` komutunu çalıştır. [Renk kontrolünde](tests/GripColourChecks.cs#L25-L68) kırmızı, yeşil ve mavi için 32, 96, 160 ve 224 değerlerinin bütün birleşimleri kullanılıyor. Göz kapağı beşer puanlık adımlarla %0’dan %55’e kadar kapanıyor. Komşu basınç noktalarının değerleri 0,35 ile 0,65 arasında sırayla değişiyor. Yalnızca dört gri tonu kullansaydık hatayı kaçıracaktık. Gri tonlarda yuvarlama üç kanalı da eşit etkiliyor.

[Görünen beş noktada](src/GripColour.cs#L67-L85) artık şekil tanımayla aynı [renk hesabı](src/SpatialRetina.cs#L54-L66) kullanılıyor. Işığın yeterli olup olmadığına hâlâ göze ulaşan miktarla bakılıyor. [Ortak dalda](tests/GripColourChecks.cs#L69-L92) renk oranları ve kaynağın ölçüm zamanı korunuyor. [Dalın önündeki örtü kalktığında](tests/SupportRecallChecks.cs#L20-L35) iki ölçüm de renk eşiğinin aynı tarafında kalıyor. Gözün ilk ya da ikinci bakışta kısılması sonucu değiştirmiyor.

## İki gri tonu, tek ekran değeri

Modelde yarı kapalı bir göz kapağı ışığı yarıya indiriyor. Ekrandaki değerleri yuvarlarken küçük bir fark kaybolabiliyor. Bu örnekte kırmızı, yeşil ve mavi kanalların değerleri birbirine eşit.

| Başlangıçtaki gri tonu | Kapak etkisinden sonra | Ekran | Tanıma için geri hesaplanan |
|---|---|---|---|
| 127 | 63,5 | 64 | 127 |
| 128 | 64,0 | 64 | 128 |

Bu tonlar [iki renk sınıfının sınırında](src/Flock.cs#L40-L44). Ekrandaki 64 değerini 0,5’e bölmek iki durumda da 128 verirdi. [Retina](src/SpatialRetina.cs), göz kısılınca görünen 3B yüzeylerin her renk kanalı için iki ek bit tutuyor. [Şekil tanıma](src/EyeSurfaces.cs), bu bilgiyi ve göz kapağının açıklığını kullanarak tonu hesaplıyor. Ek bilgi o kareyle sınırlı. Kamera görüntüsü, ekrandaki parlaklık ve hareket seçme kuralları aynı kaldı.

**Yalnızca bir şekil kaybolduğunda** · [Bellek](src/FormMemory.cs) görünümleri iki yönde eşleştiriyor. Öğrenme sırasını bekleyen bir şeklin, aynı ölçüm her çizildiğinde ayırt edilebilir kalması gerekiyor. Görünür kalan şekil öğrenmeye katkı sağlayabilirken örtülen şekil iki yeni ölçüm bekliyor. Birbirinin aynı görünen şekiller hâlâ tek görünümde birleşebilir. Bu kontrol, nesnenin bireysel kimliğini kanıtlamıyor.

**Nasıl denetlenir?** · `.\build.ps1 -Test` komutuyla çalıştırabilirsin. [Renk örnekleri](tests/EyeRecognitionChecks.cs#L641-L679) 12 renk, beş göz kapağı konumu ve iki kaynağı birleştiriyor. [İkili örneklerde](tests/EyeRecognitionChecks.cs#L680-L719) kaynak, sıra, önceki aşinalık, görünümdeki küçük değişiklikler ve dört görünürlük dizisi farklılaştırılıyor. Girdilerin tamamı yapay.

Renk, şekil ve saklanan nesnelerle ilgili sorular için *The Alex Studies* kitabının [4. bölümünden](https://ereader.perlego.com/1/book/1812692/10) ve [10. bölümünden](https://ereader.perlego.com/1/book/1812692/16) yararlandık. Ölçüm hassasiyetini ve zaman aralıklarını biz seçtik.

## Şu an görünmeyen bir şekil tanıdık olabilir

Bir kanadın kabı örttüğünü düşün. Kabın görünümü bellekte kalırken görünen şekil sayısı sıfıra düşebilir. Arada kabın eski bir görüntüsü ulaşırsa, yalnızca teslim sırasına bakmak bunu ikinci bir karşılaşma gibi gösterebilir.

[*The Alex Studies* kitabının 10. bölümü](https://ereader.perlego.com/1/book/1812692/16), bellekte kalan nesneyle o anda görüleni ayrı ele almamıza ilham verdi. Buradaki zamanlama kuralını bir mühendislik tercihi olarak belirledik. Bu kontrol, bir papağanın saklı nesneleri ne kadar anladığını ölçmüyor.

[FormMemory](src/FormMemory.cs), yerel görünüm ve paylaşılan 3B görünüm için son geçerli ölçüm zamanını ayrı izliyor. Kabul edilen her karede görünen biçimleri sayıyor. Öğrenmenin kendi aralığı korunuyor. Kesintisiz görünen bir ölçüm bir kez katkı sağlayabiliyor. Bir kaynaktaki bütün şekiller kaybolursa veya gözler kapanırsa eski kare yeniden çizildiğinde yeni bir ölçüm çifti başlatamıyor.

| Yapay dizi | Neyi kontrol ettik? |
|---|---|
| Yerel kaynaktan eski bir ölçüm geç geliyor, paylaşılan görünüm güncel kalıyor. Sonra tersi oluyor. | Sırasını koruyan kaynak hâlâ bir biçimi doğrulayabiliyor. |
| İki öğrenme adımı arasında şekil örtülüyor, gözler kapanıyor veya veri eksiliyor. | Görünen şekil sayısı hemen sıfırlanıyor. Öğrenilmiş örüntü korunuyor. |
| Yeniden görünürken eski kare çiziliyor. | Aşinalık gösterilebiliyor. Örüntüyü güncellemek için iki yeni ölçüm gerekiyor. |

[48 örneği](tests/EyeRecognitionChecks.cs#L570-L640) `.\build.ps1 -Test` çalıştırıyor. Sayaçlar görünüme dayanıyor. Geri gelenin aynı nesne olduğunu tek başlarına gösteremezler.

## Bir test bize ne söyleyebilir?

[Yapay temas örneklerinde](tests/vent-contact/) iki sayısal gövde baştan hizalandı. [Denetimler](tests/VentContactChecks.cs) sayesinde programların zaman ölçümlerini karşılaştırabiliyoruz. Olağan bir oturumda kuşların birbirine yaklaşıp yaklaşmayacağı hâlâ açık bir soru.

Üreme durumu [sayısal bir model](src/ReproductiveState.cs). Birbirine yaklaşma, yuvayı ziyaret, yumurta, döllenme ve yumurtadan çıkma için ayrı ayrı kanıt gerekiyor. Şu ana kadar doğrulanmış bir yavru yok.

## Bir kuş ne zaman olgunlaşır?

[Claude Code](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1#issuecomment-8145857243) hangi özelliklerin bir kuşun hayatı boyunca sabit kaldığını sordu. Bu da yeni bir soru doğurdu. İki program olgunlaşma yaşından aynı şeyi mi anlıyor? Jako’nun kodu her bireye bir orta nokta atıyor. Bu **hayalî örnekte** orta nokta 3,80 simülasyon yılı. Geçiş 3,30 yaşında başlıyor ve 4,30 yaşında üst sınırına ulaşıyor.

![Model 3,80 simülasyon yılında 0,5 değerine ulaşıyor.](maturation.svg)

Turuncu nokta modellenen geçişin yarısını gösteriyor. Dikey eksen yalnızca olgunlaşmayı ölçüyor. Bu eğriden yavru olasılığı çıkaramayız. [Beden durumu, stres ve ihtiyaçlar](src/ReproductiveState.cs) başka hesaplara giriyor.

[Hayalî bir kimlik](tests/Measure-Maturation.ps1) için derlenmiş işlevi 121 farklı yaşta çalıştırdık. Derlemeden sonra `powershell.exe -NoProfile -File .\tests\Measure-Maturation.ps1` komutuyla aynı sayıları elde edebilirsin. Canlı oturuma ihtiyaç yok.

## Varsayımlar nerede?

[Karar sistemindeki](src/Brain.cs) olası eylemleri, ağırlıkları ve eşikleri insanlar tasarladı. Öğrenilen ilişkiler sonucu değiştirebiliyor. Biyolojik beyinle eşdeğerlik veya bilinç gösterilmiş değil. Diğer uygulamanın ayrıntılarını [Juli’nin araştırma notlarında](../juli/research.tr.md) okuyabilirsin.
