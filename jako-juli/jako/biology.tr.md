# Dokudan sinir sinyaline

[English](biology.md) · [Deutsch](biology.de.md) · **Türkçe**

[← Jako](README.tr.md) · [Günlük](diary.tr.md) · [Sayısal kontroller](research.tr.md#yük-ve-yük-değişimi) · [Jupyter](plantar.ipynb) · [GitHub #1](https://github.com/ilginbek-rgb/ilginbek-rgb/issues/1)

**Bir parmak dal hakkında ne anlatabilir?** Basınç artık artmasa bile parmak hâlâ yük taşıyabilir. Temas geometrisinden bu iki sinyali ve yükün azalmasını ayrı hesaplıyoruz. Sinyaller şimdilik yalnızca izleme paneline gidiyor. Bu küçük devre, doku mekaniği ile duyu hücrelerini birleştiren ilk adım.

[Ortak ölçümler](body-evidence.md) · [Eşik karşılaştırması](research.tr.md#üç-eşik)

Her yastıkta yükün artış ve azalışına ek olarak üç sürekli bası sinyali var. Çizim ve defter ilk üç kanalı gösteriyor. Bir milisaniyelik adımlarla 500 Hz titreşimi güvenilir biçimde ölçemeyiz. Sinüs dalgası hep sıfırdan geçerken örneklenirse tamamen kaybolabilir. Modelin iki kare arasında titreşim ölçümü yok.

## Her iki ayak da enerji açığını kapattığında

202 numaralı yapay karşılaştırmada ikinci ayağın 17 ms geç temas ettiği modelde 250. milisaniyede **42,85 ng/kg daha fazla su** kalmıştı. Aynı modelde 340. milisaniyede **32,22 ng/kg daha az su** vardı. Fark ilk kez 307. milisaniyede eksiye düştü. O sırada iki denemede de enerji açığı sürüyordu.

![Su dengesi farkı 307. milisaniyede eksiye düşüyor. 340. milisaniyede bekleyen buharlaşma farkıyla birleşiyor.](quiet-exchange.svg)

**ΔW**, ikinci ayağın geç temas ettiği durumdaki su dengesinden eşzamanlı temastaki su dengesini çıkarınca kalan fark. **ΔP** aynı karşılaştırmayı henüz buharlaşmamış su için gösteriyor. İki eğri de [duyu sinyallerinin yeniden hesaplanmasına](tests/TwoFootSupplyStudy.cs) dayanıyor. İkinci ayağın sinyallerini zaman içinde kaydırdık. Sayıları ve şiddetleri aynı kaldı. 250. milisaniyeden sonra yeni enerji talebi gelmediğini varsaydık.

[Yeni hesap](src/QuietExchange.cs) iki ayağın kalan enerji açığını ve gecikmeli su kaybını birlikte izliyor. Sinir etkinliği azaldıkça kullanılabilir güç bir alt sınıra doğru düşüyor. Enerji açığını önce kapatan ayak, son adımın kullanılmayan kısmında bile boşta kalan kapasitesinin yarısını diğerine aktarabiliyor. 202. çiftte iki ayak da gecikmeli temasta 337. milisaniyede, eşzamanlı temasta ise 340. milisaniyede açığını kapattı. Bu ortak karşılaştırma anında harcanan toplam enerji eşitti. Aradaki su farkını yalnızca bekleyen buharlaşma açıklıyordu. 40 ms sonra fark **−11,85 ng/kg** oldu.

**Sıralama kaç kez değişti?** Her satırda aynı 256 çift kullanıldı. Tüm gecikmelerde 250. milisaniyedeki fark her çift için artıydı. Son sütunda, enerji açığı kapandığında artık görünmeyen geçici yön değişimleri de var.

| İkinci ayağın gecikmesi | 250 ms’de ortalama ΔW, ng/kg | Tüm açıklar kapanınca ortalama ΔW, ng/kg | Sonunda işareti tersine dönen çift | Birden fazla işaret değişimi görülen çift |
|---|---:|---:|---:|---:|
| 1 ms | 4,78 | 7,41 | 0 | 0 |
| 3 ms | 12,17 | 17,42 | 0 | 3 |
| 6 ms | 21,98 | 29,44 | 4 | 7 |
| 17 ms | 54,33 | 62,03 | 36 | 19 |
| 41 ms | 130,30 | 140,89 | 27 | 9 |

17 ms gecikmede temas alanı başına örnek sayısı 64’ten 256’ya çıktığında sonuç **aynı 36 çiftte** tersine döndü. Birden fazla işaret değişimi görülen çift sayısı 19’dan 17’ye indi. [Bağımsız hesap](tests/QuietExchangeStudy.cs), 17 ms karşılaştırmasındaki 512 kaydın tamamında ilk çözünürlükte her geçmiş milisaniyenin katkısını ayrı ayrı topladı. [32.203 ek ölçüm](tests/QuietExchangeChecks.cs) solunum girdisinin bir milisaniye içine üç farklı dağılımını kapsadı.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) eşli incelemeye esin verdi. [Pasifik papağancıklarının](https://elifesciences.org/articles/46415) iki ayağı birkaç milisaniye arayla temas etti. [Sinapslarda yerel ATP üretimi](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklerde incelendi. Gecikmeler, güç paylaşımı ve güç için 32 ms, solunum için 40 ms zaman sabitleri model varsayımları. Bu katsayılarla J/kg cinsinden ısı farkı, mg/kg cinsinden ΔW’nin iki katı. İki farkın işareti bu nedenle matematiksel olarak birbirine bağlı. Bu ayrı hesap bir Afrika grisinin susuzluğunu ölçmüyor ve Jako’nun dalı kavrayışını değiştirmiyor.

## Tutunma sırasında ikinci geçiş

Bir kuvvet dalı yana çekiyor. **A** koşulunda parmak kaymayı bırakır bırakmaz çekiş bitiyor. **B** koşulunda ise çekiş kaymadan tutunmanın sonuna kadar sürüyor. İki durumda da parmak toplam **74,6 µm** kayıyor. B’de temas izi 10. milisaniyede geri dönüyor ve kabuktaki aynı doku sınırını ikinci kez geçiyor.

![A ve B kabuk üzerindeki konumu gösteriyor. Yatay kesikli çizgi 90 µm’deki sınırı, S iki koşuldaki ortak kaymayı gösteriyor. Çekiş yalnızca gölgeli sürede farklı.](driven-pad.svg)

[Bu örnekte](tests/DrivenPadChecks.cs) iki yüzey de dönebiliyor. B’de 4 m/s²’lik dış ivme 16,32 ms daha uzun sürüyor. Bu sürede temas izinin A’ya göre ivmesi −0,8 m/s². Ardından hız farkı temas kesilene kadar korunuyor. İzler arasında **115 µm** fark oluşuyor. [Hesap](src/DrivenFootprint.cs) temas izinin yön değiştirdiği anları kayma yönünden bağımsız buluyor. [Basınç modeli](src/SurfaceBands.cs) her geçişi izliyor.

**[Bu farkın ne kadarı sinir iletimine ulaşıyor?](tests/DrivenPadStudy.cs)**

[128 yaklaşma çiftinde](tests/ToeApproachChecks.cs) parmak hızı temastan önce sabit kaldı veya değişti. Temastan sonra her ikisinde de aynı teğetsel ivmeyi uyguladık. Her yaklaşmada yalnızca çekişin ne zaman bittiğini değiştirdik. Yüzeye dik kuvvet, kayma geçmişi ve sürtünme kaybı aynı kaldı. İki dizinin her birinde 123 yaklaşmada kaymadan tutunma gerçekleşti. Fark oluşmayan beş durumu da ortalamalara kattık.

| Temas öncesi parmak hızı | Ortalama mutlak konum farkı | Gelen sinyaller farklı | İletim sonucu farklı | Sinyaller için enerji girdisi | Depolanan ısı | Net su |
|---|---:|---:|---:|---:|---:|---:|
| Sabit | 24,68 µm | 472 | 65 | 0,2084 | 0,1302 | 13,02 |
| Değişken | 24,64 µm | 477 | 77 | 0,1971 | 0,1232 | 12,32 |

Her satırda temas alanı başına 256 örnek ve yaklaşma başına sekiz zaman kaymasıyla 1.024 karşılaştırma var. Son üç sütun, depoların yenilenmesi ve buharlaşma sonrasında ortalama mutlak farkları sırasıyla mJ/kg, mJ/kg ve ng/kg cinsinden gösteriyor. Hem 64 hem 256 örnekle tüm zaman kaymalarında iletim sonucu farklı çıkan yaklaşma sayısı sabit hızda **üç**, değişken hızda **beş** oldu. Hiçbirinde işaretler her ölçümde zıt kalmadı. 1.024 karşılaştırmanın 11’inde yaklaşma hızındaki değişiklik, çekişin sinyal enerjisine etkisini tersine çevirdi. Sayım için iki farkın da mutlak değeri en az 0,1 mJ/kg olmalıydı.

512 bağımsız sayısal kontrolde 207 temas izi yön değiştirdi. Bunların üçü birden fazla kez döndü. Toplam yol hesabında en büyük fark 7 × 10⁻¹² metrenin altında kaldı. Dış kuvvetin yaptığı iş ile iki cismin öteleme ve dönme enerjilerindeki değişim ve kayma kaybı arasındaki fark 4 × 10⁻¹⁶ J/kg’dan küçüktü. Bu mekanik denge ile sinir iletiminin enerji maliyeti ayrı hesaplandı.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) eşleştirilmiş kontrollere esin verdi. [Pasifik papağancıklarının inişleri](https://elifesciences.org/articles/46415), [sinapslarda ATP kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [Avustralya papağanlarında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklerde bilgi sağlıyor. Dış ivme, eylemsizlik ve sinyal maliyetleri teğet düzlemdeki ayrı modelin varsayımları. Yapay veriler kullandık. Canlı iniş gözlemi yapmadık ve davranışlara müdahale etmedik.

## Parmak kaymadan yuvarlandığında

İki parmak yastığı da temastan **7,553 ms** sonra kaymayı bırakıyor. A’da temas izinin merkezi kabuğun aynı noktasında kalıyor. B’de parmak hâlâ yuvarlanıyor ve iz **9,267 ms** sonra bir doku sınırını geçiyor. İki temasta sürtünmeyle kaybedilen enerji aynı.

![Kabuk üzerinde alınan yol. A 614 µm’de duruyor. B 929 µm’ye ulaşıyor. Gölgeli bölüm kaymanın bittiği anda başlıyor.](pad-roll.svg)

[Örnekte](tests/RollingPadChecks.cs) sıkışma süresi 10 ms, geri sekme katsayısı 0,5, sürtünme katsayısı 0,4, yaklaşma hızı 0,25 m/s ve teğetsel hız 0,125 m/s. İki cismin kütlesi eşit. Başlangıçta ikisi de dönmüyor. Her eksen için dönüş katsayısı kütle × yarıçap² / eylemsizlik momenti olarak hesaplanıyor. A’da dalın katsayısı 2, parmağın ekseni kilitli ve katsayısı 0. B’de iki katsayı da 1. Böylece temas boyunca [kayma hızı ve kesme kuvveti](src/ObliqueContact.cs) aynı kalıyor.

[Kabuk üzerindeki konumu](src/RollingPad.cs) bulmak için kayma mesafesinden parmak yüzeyinin dönüşle aldığı yay uzunluğunu çıkarıyoruz. İkisinin de yönünü hesaba katıyoruz. Kayma tek yönde sürerken iz geri dönebiliyor. [Basınç hesabı](src/SurfaceBands.cs) yolun iki kısmında geçilen sınırları ayrı ayrı sayıyor. Bağımsız bir hesapta 512 temasın 121’inde iz yön değiştirdi. Örneklenen anlardaki en büyük konum farkı 1,4 × 10⁻¹¹ metrenin altında kaldı.

**[Sinyal iletiminde ne değişti](tests/PadTurnStudy.cs)**

[Hareketli dala 128 yaklaşmayı](tests/ToeApproachChecks.cs) yeniden inceledik. Kayma geçmişi aynı olmasına rağmen temas kesildiğinde izler arasında kabuk boyunca ortalama **339 µm** vardı. 118 yaklaşmada kayma bittikten sonra B’nin izi ilerlemeyi sürdürdü.

| Karşılaştırma | İletim sonucu değişti | İşaretler zıt | Sinyaller için enerji girdisi | Depolanan ısı | Net su |
|---|---:|---:|---:|---:|---:|
| A ve B, aynı kayma geçmişi | 34 | 12 | 1,898 | 1,186 | 118,6 |
| Dalın katsayısı 2 kalırken parmak serbest bırakıldı | 26 | 12 | 1,361 | 0,850 | 85,0 |
| İki eksen de serbestken temas öncesi sabit ve değişken parmak hızı | 14 | 3 | 0,808 | 0,505 | 50,5 |

İlk iki sayı için sonuç sekiz farklı zaman kaymasında ve temas alanı başına hem 64 hem 256 örnekte tutarlı olmalı. Zıt işaret sayısında eşitlikler hariç tutuldu ve tersine dönüşün yönü her ölçümde aynı kaldı. Son üç sütun 256 örnekle hesaplanan 1.024 çiftin ortalama mutlak farklarını sırasıyla mJ/kg, mJ/kg ve ng/kg cinsinden gösteriyor. Bunlar sinir iletimi, depoların yenilenmesi ve buharlaşmayı kapsıyor. Ayrı hesaplanan mekanik sürtünme kaybı ikinci satırda ortalama 0,559 mJ/kg azaldı.

[Pasifik papağancıklarıyla yapılan deneyler](https://elifesciences.org/articles/46415) parmak yastıkları için bir sürtünme modelini destekliyor. [Kuşlarda ayak tabanı anatomisi](https://pubmed.ncbi.nlm.nih.gov/33098345/), [sinapslarda enerji kullanımı](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) ve [iki Avustralya papağanı türünde soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklerde bilgi sağlıyor. Dönüş katsayıları ve maliyetler model varsayımı. Bunları belirlerken Afrika grilerinden alınmış ölçümler kullanmadık. Hesap sabit bir teğet düzlem ve yastık merkezi altındaki basınç bölgelerini kullanıyor. Tek tek deri reseptörlerini izlemiyor. Bu ilk karşılaştırmada dal temas sonrasında dışarıdan ivme almadan hareket etti. Bu ayrı model uçuşa ve davranışlara müdahale etmiyor.

## Parmağın hangi kısmı önce değiyor

Bir ayak parmağı, yarıçapı 14 mm olan daldan **0,5 mm** uzakta. Başlangıçta dala en yakın nokta, yüzeyi 33,4 µm farkla ıskalıyor. Yarıçapı 2,5 mm olan yuvarlak parmak yastığının başka bir noktası ise **9,785 ms** sonra dala değiyor. İkisi de başlangıçtaki yüzeye dik yönde dala doğru 78 mm/sn, yana doğru 300 mm/sn hızla ilerliyor.

![24 ms boyunca açıklık. Mavi nokta dalı ıskalıyor. Kahverengi yastık 9,785 ms sonra değiyor. Kesikli çizgi çarpışma olmasaydı izleyeceği yolu gösteriyor.](pad-entry.svg)

[Yaklaşma hesabı](src/RoundEntry.cs) ilk temas için **iki yarıçapın toplamını** kullanıyor. Temas açısını kabuk üzerindeki mesafeye çevirirken **yalnızca dalın yarıçapı** geçerli. Yastık dönmeden ilerliyor. Temastan sonra mevcut model sabit bir teğet düzlem kullanıyor. [Bağımsız geometri kontrolleri](tests/PadEntryChecks.cs) doğrusal göreli harekette 1.964 temas ve 84 ıskalamayı, ayrıca [hız değişirken yeniden hesaplanan 2.048 teması](tests/ToeApproachChecks.cs) kapsadı.

**Bu küçük kayma duyu modeline yansıyor mu?** Hareketli bir dala 128 yaklaşmada başlangıç açıklığını eşit tuttuk. Yaklaşırken parmağın hızı değiştiğinde yuvarlak yastık noktadan ortalama **11,1 µs önce** değdi. Kabuk üzerindeki konum farkının mutlak değeri ortalama **105,4 µm** oldu. İlk kayma yönü hiçbirinde tersine dönmedi.

| Eşleştirilen koşullar | Aktarım sonucu değişti | Puanın işareti tersine döndü | Metabolik enerji girdisinde ortalama mutlak fark |
|---|---:|---:|---:|
| Nokta ve yastık, aynı değişken hız | 52 | 15 | 2,610 mJ/kg |
| Aynı karşılaştırma, temas anında doku deseni eşlendi | 7 | 1 | 0,474 mJ/kg |
| Yastık, sabit hız ve değişken hız | 23 | 8 | 1,371 mJ/kg |

İlk iki sayı 128 yaklaşma içindeki sayımları gösteriyor. [Sinir iletimindeki sıralama puanı](src/RelayOrder.cs) pozitif, negatif veya sıfır olabiliyor. Farkın sekiz örnekleme zamanında ve temas bölgesi başına hem 64 hem 256 örnekte sürmesini şart koştuk. Kesin tersine dönüş için iki puanın her ölçümde aynı zıt işaretleri taşıması gerekti. İkinci satırda yalnızca kabuk deseninin başlangıç konumunu kaydırdık. Böylece temas anında nokta ve yastığın altında aynı desen vardı.

Son sütun 256 örnekle alınan 1.024 ölçüm çiftinin ortalaması. İlk satırda depolar dolup buharlaşma tamamlandığında ortalama mutlak fark **depolanan ısıda 1,631 mJ/kg**, **net suda 163,1 ng/kg** oldu. Hesap sinyal iletiminin maliyetini kapsıyor. Yaklaşma hızındaki değişiklik, 272 ölçüm çiftinde nokta ve yastığın enerji girdilerini zıt yönde etkiledi. İki tarafta da en az 0,1 mJ/kg fark aradık.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) koşulları eşleştirme fikrini verdi. [Pasifik papağancıklarının inişleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/), [sinapslarda enerji tüketimi](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) ve [iki Avustralya papağanında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklerde incelendi. Yastığın yarıçapı, hareket ve maliyetler model varsayımları. Bu ayrı çalışma canlı oturumdaki inişleri ölçmüyor ve uçuş kararını etkilemiyor.

## Buharlaşma ne zaman başlıyor

Hangi temastan sonra modelde daha fazla su kalıyor? [341. çiftte](tests/BreathInputChecks.cs) 250 ms sonunda verilen yanıt, bir milisaniyenin küçük bir bölümüne bağlı. [İki temasta da](#dalın-dönüşü-durduğunda) parmak yüzeye değdiğinde dal dönmüyordu. B’de kabuk önceden 180 µm yol almıştı. Her temasın kendi sinir sinyallerini ve metabolik enerji girdisini tekrarlar boyunca sabit tuttuk.

| Her milisaniyede solunum yanıtına gelen girdi | 250 ms sonunda su dengesi farkı, B eksi A |
|---|---:|
| Tamamı başta | −2,155 ng/kg |
| Süreye eşit dağılmış | +1,152 ng/kg |
| Tamamı sonda | +4,486 ng/kg |

Depolar dolup ek buharlaşma tamamlandığında üç hesap da **−264,486 ng/kg** sonucunu verdi. Tablodaki değerler iki simülasyon arasındaki çok küçük farklar. Pozitif değer o anda B’de A’ya göre daha fazla su kaldığını gösteriyor.

[Solunum hesabı](src/HeatWaterBalance.cs) daha önce yeni girdinin tamamını zaman adımının başına koyuyordu. Bu durumda her yeni girdi tam bir milisaniye boyunca etkili oluyordu. Yeni hesap, girdi eşit dağıldığında üstel yanıtı farklı etki süreleri üzerinden topluyor. Adım süresinin zaman sabitine oranı `x` ise bekleyen pay `(1 − exp(−x)) / x` oluyor. Önceki girdilerin etkisi adımın tamamı boyunca sürüyor. Isı ancak su buharlaştığında uzaklaşıyor.

**Farkın işareti kaç kez değişti?** [96 yaklaşma yolunu sekizer farklı zaman kaymasıyla](tests/RimMotionStudy.cs) ve temas alanı başına 256 örnekle inceledik. Her iki temasta da baştaki tek atım yerine eşit dağılım kullandığımızda 768 karşılaştırmanın **4’ünde** daha fazla su kalan taraf değişti. İki atımı da baştan sona taşıdığımızda **7** karşılaştırmada bu oldu. İki durumda da ısı farkının işareti değişmedi. İki temasın zamanlaması birbirinden bağımsız değişebilirse **63 su** ve **20 ısı** karşılaştırmasında her iki işaret de mümkün. Bu son sayılar olasılık sınırlarını gösteriyor. Her yol toplamda sekiz kez yer alıyor.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) koşulları eşleştirme fikrine dayanak oldu. [Sinapslarda ATP deneyleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) ile [iki Avustralya papağanında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklerde çalışmalar. 40 ms zaman sabiti, 0,1875 mg/J ek kayıp ve 2 J/mg soğutma değerlerini varsaydık. Bu ayrı hesap duyusal sinyallerin maliyetiyle sınırlı. Afrika grisine ait sabitler vermiyor ve Jako’nun susuzluğunu ölçmüyor.

## Dalın dönüşü durduğunda

Bir ayak parmağı 6 ms sonra yuvarlak bir dala değiyor. **A** örneğinde dal hiç dönmedi. **B** örneğinde kısa süre dönüp tam temas anında durdu. Temas zamanı, yüzeye dik hız ve ilk kayma hızı aynı. B’de parmağın altına kabuğun başka bir bölgesi geliyor.

![Solda kabuğun aldığı yay uzunluğu, sağda çevresel hızı var. B 180 µm sonra duruyor. C ilk konuma 60 mm/sn hızla dönüyor. D 180 µm sonunda 60 mm/sn hıza ulaşıyor.](rim-motion.svg)

[Temas modeli](src/RoundEntry.cs) dalın dönüşünü ilk içe geçişe kadar hesaplıyor. Yay uzunluğu, parmağın altına gelen kabuk bölgesini belirliyor. Sürtünme hesabına o andaki çevresel hız giriyor. Temasla birlikte dışarıdan uygulanan tork kesiliyor ve sürtünme devreye giriyor. [Bağımsız hesap](tests/RimMotionChecks.cs) 2.048 yaklaşmada konumu, hızı, işi ve itkiyi doğruladı.

**[İki duyu noktasına ne ulaştı?](tests/RimMotionStudy.cs)**

96 grubun her birinde parmağın ve dal merkezinin izlediği yolları sabit tuttuk. Grafik bir dönüş yönünü gösteriyor. Grupların yarısında yön tersiydi. Her durumu A ile karşılaştırırken 1 ms aralıklı ölçüm saatini sekiz farklı noktadan başlattık. Her temas alanında 64 ve 256 örnek kullandık.

| Temas anındaki durum | İlk kayma yönü tersine döndü | Aktarım sonucu değişti | Tutarlı biçimde ters işaret |
|---|---:|---:|---:|
| B · 180 µm, durmuş | 0 | 46 | 11 |
| C · İlk konum, 60 mm/sn | 48 | 49 | 4 |
| D · 180 µm, 60 mm/sn | 48 | 41 | 3 |

Sayılar 96 grup üzerinden hesaplandı. [Aktarım puanı](src/RelayOrder.cs) atım çiftlerini kutuplarına ve zaman farkına göre ağırlıklandırıyor. Pozitif, negatif ve eşit sonuçlar arasındaki değişimi yalnız 16 ölçümün hepsinde gördüysek saydık. Son sütunda iki puanın da sıfırdan farklı olması ve tersine dönüş yönünün korunması gerekiyordu. B’de 11 tutarlı tersine dönüşün tamamında **kayma yönü aynı kaldı**. C’de dört tersine dönüşün yalnız üçünde kayma yönü de değişti.

256 örnekle A’dan B’ye geçince, rezervlerin yenilenmesi ve buharlaşma tamamlandığında ortalama mutlak farklar sinyal enerjisinde **3,979 mJ/kg**, depolanan ısıda **2,487 mJ/kg**, net suda **249 ng/kg** oldu. 768 karşılaştırmanın 428’inde C’den D’ye enerji değişimi A’dan B’ye değişimin ters yönündeydi. Bu sayımda iki fark da en az 0,1 mJ/kg idi. Mekanik iş ve darbe kaybı ayrı hesaplanıyor.

[Alex’in karşılaştırma çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) eşleştirilmiş örneklere esin verdi. [Pasifik papağancıkları](https://elifesciences.org/articles/46415) ayak temasını yüzeye göre ayarladı. [Sinapsların enerji ihtiyacı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [Avustralya papağanlarında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı karşılaştırma kaynakları. Buradaki yollar, sinir yanıtları ve maliyetler model varsayımları. Çalışma uçuş motorundan ayrı yürütüldü. Canlı oturumda ölçüm yapılmadı.

## Açı sabitken değişen sinyal

Bacak açısı sabit kalsa bile son hareketin duyusal etkisi azalabilir. [Eklem modeli](src/HockAfferents.cs) eskiden bir milisaniyenin sonundaki yanıtı o sürenin tamamına uyguluyordu. [Yeni kaynakta](src/Cognition.cs) referans değer 60 ms zaman sabitiyle değişirken duyu hücresinin zarı 10 ms zaman sabitiyle yükleniyor. Bir yön aralığın ortasında sinyal üretmeye başlarsa yalnızca kalan süre hesaba giriyor. Atımların zaman çözünürlüğü hâlâ bir milisaniye. 202 sıfır geçişini ve 500’er milisaniyelik iki diziyi bağımsız sayısal integralle karşılaştırdık. Normalleştirilmiş girdideki en büyük mutlak fark 1,3 × 10⁻⁹’un altındaydı.

**Konarken ne değişti?** [20 yapay uçuşta](tests/HockIntegrationChecks.cs) iki hesaba da aynı eklem açılarını ve ayak tabanı ölçümlerini verdik. Saniyede 40 karede aktarma hücrelerinin atım dizisi 20 uçuşun tamamında, toplam atım sayısı 14 uçuşta değişti. İlk yük dağılımını öngörmek için kullanılan sol ve sağ bacak sinyalleri arasındaki fark dört uçuşta değişti. **Tahminlerin hepsi aynı kaldı.** İlk ölçülen yükü her seferinde yalnız sol ayak taşıdı. Sağ ayağın önce konduğu bir durumda hangi hesabın daha iyi tahmin yapacağını bu uçuşlardan çıkaramayız.

| 20 uçuşta iki bacağın toplamı | Önceki hesap | Sürekli uyum |
|---|---:|---:|
| Duyu hücresi atımı | 20.504 | 20.537 |
| Aktarma hücresi atımı | 2.515 | 2.532 |

Deri sinyallerini sabit tuttuk ve [her uçuşun dengesini ayrı hesapladık](tests/SkinBalanceChecks.cs). Sinyallerin tükettiği rezervi yenilemek için gereken enerji 16 uçuşta arttı, dördünde azaldı. Yenileme tamamlanana kadar gereken enerji ortalama 5,53 mJ/kg arttı. İkinci saniyenin sonunda depolanan ısı farkı ortalama +3,66 mJ/kg, net su farkı −0,242 µg/kg oldu. Varsayımsal sinyal maliyetleri uçuşu, kavrayışı veya su miktarını değiştirmiyor.

[Alex’in karşılaştırma çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) sinyaldeki değişimle sonuçtaki değişimi ayrı incelememize esin verdi. [Ördeklerdeki kas ölçümleri](https://pubmed.ncbi.nlm.nih.gov/5500993/) ve [iki Avustralya papağanı türünde buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) başka türlere ait. Açıyı kasın gerilmesine yaklaşık bir gösterge olarak kullanıyoruz. Bu süreler ve maliyetler için Afrika grisine özgü ölçümümüz yok. Aşağıdaki eski karşılaştırmalar kendi dönemlerindeki hesabı koruyor.

## Kareler arasındaki temas

Parmak ucundaki bir nokta sabit dalın **150 µm üzerinde** duruyor. Hızı kısa bir süre değişirse **6,46 ms sonra** dala çarpıyor. Dal olmasaydı nokta 20 ms sonunda aynı konuma ve hıza dönecekti. Serbest hareketin yalnızca başına ve sonuna bakarsak çarpmayı kaçırıyoruz.

![20 ms boyunca yüzeye uzaklık. Mavi çizgi sabit noktayı gösteriyor. Yeşil çizgi ilk temasta bitiyor. Kesikli çizgi dal olmasaydı izlenecek yolu gösteriyor.](toe-entry.svg)

Bu örnekte yüzeye doğru ivme 5, 10 ve 5 ms boyunca sırasıyla +8, −8 ve +8 m/s². Başlangıç uzaklığı 200 µm olsaydı nokta yüzeye tam hızı sıfırlandığında değecek, darbe oluşmayacaktı. [Temas hesabında](src/RoundEntry.cs) parmak ve dal artık birbirinden bağımsız hız değiştirebiliyor. Darbe hesabına ikisinin de ilk temas anındaki hızı giriyor. [2.048 bilinen temastan](tests/ToeApproachChecks.cs) geriye doğru hesap yaparak zamanı, yönü, momentumu ve enerjiyi kontrol ettik.

**Duyu sinyallerinin sırası değişiyor mu?** Ayrı bir karşılaştırmada serbest hareket süresini 10 ms aldık. Dalın 4 m/s² büyüklüğündeki ivmesi 3. milisaniyede yön değiştirdi. 128 çiftin her birinde iki yaklaşımda da dal aynı yolu izledi. Birinde parmağın hızı sabit kaldı. Diğerinde yukarıdaki ivmeleri 2,5, 5 ve 2,5 ms boyunca uyguladık. İlk temas zamanı ortalama 122 µs kaydı. Bu değer mutlak farkların ortalaması. Hiçbir çiftte ilk kayma yönü tersine dönmedi.

Ölçümleri 1 ms aralıkla sekiz farklı başlangıç zamanında tekrarladık. [Sıra puanı](src/RelayOrder.cs) iki noktadan iletilen sinyallerin işaretini ve aralarındaki gecikmeyi 3 ms zaman sabitiyle hesaba katıyor. Temas alanını hem 64 hem 256 noktada örnekledik. **128 çiftin 22’sinde** her iki çözünürlükte ve sekiz zaman ayarının tamamında sıra puanı değişik bir sonuç verdi. Puan pozitif, negatif veya sıfıra çok yakın olabiliyor. Yalnızca **iki çiftte** puanın işareti bütün ölçümlerde aynı yönde tersine döndü. Puanın işaret değiştirmesi tek başına parmağın ters yönde kaydığını göstermiyor.

256 noktada yapılan 1.024 eşleştirmede ortalama mutlak farklar metabolik girdide **1,106 mJ/kg**, depolanan ısıda **0,691 mJ/kg**, net su dengesinde **69,1 ng/kg** oldu. [Hesap](tests/RoundEntryStudy.cs) daha sonra enerji depolarının dolmasını ve buharlaşmayı da içeriyor. Seçtiğimiz dönüşüm katsayıları bu üç sonucu birbirine bağlıyor. Yalnızca sinyal iletiminin maliyeti hesaba katıldı. Kasların yaptığı iş ve çarpışmada kaybolan enerji bunun dışında.

[Pasifik papağancıkları](https://elifesciences.org/articles/46415#fig3) dala değmeden önce parmaklarını kapatmaya başlıyor. [Alex’in karşılaştırma çalışmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) koşulları eşleştirme fikrine kaynak oldu. Buradaki yollar, sinir sinyalleri ve maliyetler yapay örneklere dayanıyor. Bu ayrı hesap Jako’nun ayaklarını yönetmiyor ve açık oturumdaki inişleri ölçmüyor.

## Bir parmakta üç yastık

Bir parmaktaki basınçların toplamı bir farkı gizleyebiliyor. **144 yapay karşılaştırmanın 120’sinde** duyu devresinin enerji deposunu doldurmak için gereken enerji en az 0,01 mJ/kg değişti. **Bu 120 örneğin 52’sinde** çıkan, ulaşan ve aktarılan sinyallerin sayıları aynıydı. Sinir uçlarındaki toplam salım miktarı farklıydı. Eşiği farkın büyüklüğünü göstermek için seçtik.

![64 ms boyunca dıştaki iki yastığın basınç düşüşleri yer değiştiriyor. Ortadaki yastık ve basınç toplamı aynı kalıyor.](pad-release.svg)

**Neyi sabit tuttuk?** Eğrilerin başlangıç düzeyleri aynı. A ve B’de basınçların toplamı her milisaniyede eşit. Her yastığın eğrisinin altında kalan alan da korunuyor. Basınç düşmeye başlamadan önce yük bir döngü boyunca 1. ve 3. yastık arasında kaymıştı. Bu kaymayı kaldırdığımızda 48 simetrik kontrolün tamamında sonuçlar eşleşti.

[Dört dal hareketi](tests/PadRollStudy.cs) · Üç döngü süresi (12, 24 ve 48 ms), üç genlik ve dört düşüş süresi (8, 16, 32 ve 64 ms). Tablo için sinyal sayıları eşit olan çiftler arasından mutlak enerji farkı en büyük olanı seçtik. Her iki durumda da 646 yeni duyu sinyali ve 195 aktarma hücresi sinyali oluştu. Toplam salım 363,768’den 363,863 model birimine çıktı.

| Basınç düşmeye başladıktan sonra | Ek enerji girişi B − A (mJ/kg) | Tutulan ısı B − A (mJ/kg) | Su B − A (µg/kg) |
|---|---:|---:|---:|
| 64 ms | 0 | +0,0529 | 0 |
| 223 ms | 0 | +0,0942 | 0 |
| Depolar dolduğunda, 44,094 saniye | +0,1257 | +0,1245 | +0,0151 |
| 1,2 saniye sonra | +0,1257 | +0,0785 | −0,0079 |

Başlangıçta iki ayak da depolanmış enerjiyi kullanabildi. Depolar dolduğunda ek buharlaşmanın bir bölümü henüz gerçekleşmemişti. [Hesapta](src/HeatWaterBalance.cs) solunum için 40 ms zaman sabiti, ayak başına 1 W/kg giriş sınırı ve %75 verim kullandık. Süreleri ve büyüklükleri bu varsayımlar belirliyor.

**Bir milisaniye sıralamayı tersine çevirebiliyor.** Basınç 1.024 ms daha sabit tutulduğunda dıştaki yastıkların doku şekil değişimleri arasındaki fark 10⁻¹⁰’un altındaydı. 36 geçmişin 32’sinde sürekli bası kanallarından birindeki iletkenlik farkı hâlâ 10⁻⁶’dan büyüktü. Basınç düşüşünü bir milisaniye geciktirince 144 çiftin 30’unda daha çok enerji gerektiren taraf değişti. Her iki fark da en az 0,01 mJ/kg idi. Bu hassasiyet, deterministik modelin sonuçlarını yorumlarken dikkate alınmalı.

[48 doğrudan tekrarda](tests/PadRollChecks.cs) 336 ara hesap ve tüm son değerler eşleşti. [24 basınç eğrisi](src/PlantarAfferents.cs) bir kopyada işleniyor. Ayaklara komut gitmiyor. Kontrol fikri [Alex’in karşılaştırma görevlerinden](https://pubmed.ncbi.nlm.nih.gov/16812572/) geldi. [Pasifik papağanlarında ayak teması](https://elifesciences.org/articles/46415), [sinapslarda enerji tüketimi](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde buharlaşma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı türlerden karşılaştırmalar sağlıyor. Bu çalışmalar Afrika grisinde bu maliyetleri ölçmüyor.

## Yük kaymadan önce bir ölçüm daha

[İlk tahminde](#bir-parmağın-altındaki-dört-atım) dört durumda da yükün %59,22’si ilk ayağa düşüyordu. Ardından dal hareket etti. Hedef ana 25 ms kala doku biçimindeki değişimler artık farklıydı. İkinci tahmin dört durumun üçünde sonuca daha yakındı. Artı yöndeki hızlı harekette ilk tahmin 0,28 yüzde puan daha isabetliydi.

![Dört yapay temasta ilk ayağın yük payı. Baklava ilk tahmini, halka sonraki tahmini, koyu nokta ölçümü gösteriyor.](grip-revision.svg)

[Her milisaniyede ölçülen dört yol](tests/GripHistoryBranch.cs) · İşaret yükün kaydığı yönü gösteriyor. Hızlı dalın temasa giriş hızı diğerinin beş katı. Baklava işaretindeki tahmin hareket değişmeden önce sabitlendi. Halkadaki tahmin 225 ms daha fazla gözlemden yararlandı. Sinyalleri okumak enerji, ısı ve su hesabına giren değerleri değiştirmedi.

**Tek bir ek ölçüm ne kazandırdı?** [128 dal yolunu](tests/GripRevisionStudy.cs) önce 25 ms aralıkla ölçtük, sonra yalnızca 3.225’inci milisaniyedeki ölçümü çıkararak tekrarladık. Her iki durumda da 3.250’nci milisaniyede ölçülen son yük aynıydı. Her satır 32 çift içeriyor. Hata, sekiz parmağın yük paylarındaki mutlak farklar toplamının yarısı ve birimi yüzde puan.

| Temasın bitiş ölçümünden ne kadar önce başladığı | 50 ms kala hata | 25 ms kala hata | İyileşen çift |
|---|---:|---:|---:|
| 18 ms | 2,39 | 2,39 | 16 |
| 34 ms | 4,78 | 3,10 | 32 |
| 58 ms | 6,82 | 2,10 | 32 |
| 77 ms | 4,73 | 1,35 | 28 |

İlk satırda her iki tahmin de temastan önce yapıldı. Bir yöndeki kazanç diğerindeki kayıpla dengelendi. Temas 3.225’inci milisaniyedeki ek ölçümden önce başladığında **96 tahminin 92’si iyileşti**, dördünde hata arttı.

**[Duyu modeli](src/GripRevision.cs) ne öğreniyor?** Hızlı ve yavaş doku tepkileri arasındaki farkı ve hızlı tepkinin son milisaniyedeki değişimini bir sonraki yükle ilişkilendiriyor. Bu son adım, ulaşmış iki ölçüm arasından hesaplanabiliyor. İkinci tahmin için hedef ana 25–50 ms kala veri gelmesi gerekiyor. Hedef anda veya sonrasında gelen ilk gerçek ölçüm iki tahmini de değerlendiriyor ve tek öğrenme örneği sağlıyor. Geç gelen veriyle geçmişe dönük tahmin üretilmiyor. Temas kesilince bu tutuşta öğrenilen katsayılar siliniyor.

[Hedefe aynı süre kala](tests/GripHistoryStudy.cs) son değişimi hesaba katmak, salınımlı 45 yapay tutuşta ortalama hatayı 15,67’den 2,14 puana düşürdü. Bağımsız yüklerde hata 13,46’dan 13,61’e çıktı. [Ani bir yön değişiminde](tests/GripRevisionChecks.cs) tahmin fiziksel sınıra ulaştı ve 98 puan yanıldı. Negatif paylar sıfırlandığında panel bunu belirtiyor. Tahminler ayakların hareketlerini yönetmiyor.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) tek seferde bir girdiyi değiştirme fikrine kaynak oldu. [Küçük papağanlarda ayak teması](https://elifesciences.org/articles/46415), [sallanan tüneğe inen sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) ve [insan derisinin gerilmeye duyarlılığı](https://pubmed.ncbi.nlm.nih.gov/15548636/) farklı türlerden karşılaştırmalar sağlıyor. Zaman aralıkları ve denklemler model varsayımları. Çalışma ayrı bir geometrik modelde yapıldı.

## Bir parmağın altındaki dört atım

İki parmak da dört atım gönderdi. Atımların ortalama zamanı, zamana yayılışı ve çeyrek saniyenin her yarısına düşen sayısı aynıydı. Yine de atımların dizilişinden bir sonraki yükün hangi parmağa kayacağı anlaşılabilir mi?

![A dizisindeki atımlar 20, 110, 170 ve 200. B dizisindekiler 50, 80, 140 ve 230. Kesikli çizgiler beş referans zamanını gösteriyor.](grip-pulse-profile.svg)

[Kurgulanmış örnekte](tests/GripPulseProfileChecks.cs) 32 zaman aralığı boyunca bu iki dizinin ardından farklı yükler geldi. Sonra ayrımı iki ayak arasından her ayağın kendi parmakları arasına taşıdık. Yalnızca sayıyı kullanan ek hesabın hatası 10,00 puandı. Zamanlama eklenince hata **0,98** puana düştü. Bir sonraki denemede ilişki tersine dönünce aynı geçmiş hatayı **19,02** puana çıkardı. Temas kesilince bu bağlantı silindi.

**Başka hangi koşullarda işe yaradı?** [Ayak geometrisi çalışmasında](tests/GripHistoryStudy.cs) atımları basınç üretti. Tabloda ilk tahmin dahil tüm tahminlerin ortalama hatası var. Hata, sekiz parmağın yük paylarındaki mutlak farklar toplamının yarısı ve birimi yüzde puan. İlk satırda 45 tutuş ve 1.305 tahmin, sonraki her satırda 32 tutuş ve 1.888 tahmin var. Son iki koşulu filtreyi seçtikten sonra yeni bir rastgele sayı dizisiyle ekledik.

| Yük | Önceki tahmin | Atım sayısıyla | Zamanlamayla |
|---|---:|---:|---:|
| İlk salınımlar | 6,63 | 6,11 | 4,70 |
| Farklı periyotlar | 2,99 | 2,48 | 2,12 |
| Yarıda değişen periyot | 6,77 | 5,89 | 4,00 |
| İki dalga | 7,74 | 7,62 | 7,10 |
| Bağımsız örnekler | 12,28 | 12,39 | 12,40 |
| Rastgele kayma | 6,68 | 6,80 | 6,78 |
| Duran salınım | 3,45 | 3,02 | 2,71 |
| Gürültülü dalga | 7,13 | 6,97 | 6,91 |
| Ani faz değişimleri | 11,64 | 10,80 | 10,27 |

Ani faz değişimlerinde zamanlama 32 tutuşun 30’unda önceki tahmini iyileştirdi. Rastgele kaymada 32 tutuşun 29’unda hata arttı. [Hareketli dalın dört ayrı yolunda](tests/GripHistoryBranch.cs) yollar ayrılmadan önce ilk ayağın beklenen payı %58,28’den **%59,22’ye** çıktı. Dört sonuç da bunun altında kaldı ve dört tahmin de kötüleşti. Atımları okumak enerji, ısı ve su hesabına giren verileri hiçbir milisaniyede değiştirmedi. Tahmin hesabının kendi metabolik maliyetine ilişkin ölçümümüz yok.

**Tutuş sırasında ne değişiyor?** [Filtre](src/GripPulseProfile.cs) sürekli basınç kanalındaki her atımı en yakın iki kesikli çizgiye uzaklığına göre paylaştırıyor. Sekiz parmağın paylaştığı beş ağırlık sonraki hatalardan öğreniyor. Ağırlıklar eşit tutulduğunda yalnızca atım sayısının katkısını ölçüyoruz. Bilgi taşıyan her güncellemede önceki kanıtın %50’si korunuyor. Düzeltmenin ne kadar kullanılacağını öğrenen ikinci hesapta bu oran %95. [Panel](src/CareReading.cs) doğrulanmış hataları gösteriyor. İki tahmin de harekete komut vermiyor.

[Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) eşleştirilmiş örneklere fikir verdi. [İnsan parmak ucunda sinyal zamanlaması](https://pubmed.ncbi.nlm.nih.gov/14730306/), [ördek gagasında dokunma reseptörleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) ve [sallanan tüneğe inen sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) başka türlerden karşılaştırmalar sunuyor. Beş zaman noktası ve öğrenme hızları model varsayımları. Çalışma ayrı kopyada yapıldı.

## Önce hangi ayaktaki yük azalıyor

[Hareketli dal karşılaştırmasında](#yükteki-son-iki-değişim) yönlerden birinde hızlı temasın ardından 12 sinyal hâlâ yoldaydı. Yeni atım oluşmadığını varsayıp yoldaki sinyalleri ve aktarıcı hücrelerde süren etkinliği ekleyince hızlı temasın ek enerji gereksinimi 15,64’ten **42,23 mJ/kg** düzeyine çıktı. Ayaklardaki basınç azalırken alıcılar yeniden ateşleyebiliyor. O zaman farkın **işareti** bile değişebiliyor.

**[Alanları eşit iki eğri](tests/PressureBranchStudy.cs)** · A’da basınç hemen düşmeye başlıyor. B’de daha geç başlayıp daha erken sıfırlanıyor. İçi boş daire son ölçüm. İki eğrinin altında kalan alan da başlangıç basıncında 8 milisaniyeye eşit. Sonraki 16 örneğin toplamı her iki durumda da başlangıç değerinin 7,5 katı.

![A’da basınç 16 milisaniyede sıfırlanıyor. B’de 4 milisaniye sabit kalıp 8 milisaniyede düşüyor. İkisi de 8. milisaniyede yarıya iniyor.](pressure-fall.svg)

Bu örnekte dalın hareket yönünü ters çevirdik. Her ayağın kendi temas noktalarında basınç eşitti. Başlangıçtan 3.250 milisaniye sonra daha yüklü ayağa A, diğerine B eğrisini uyguladık. Sonra eğrilerin yerini değiştirdik. Tabloda depolar yeniden dolup buharlaşma tamamlandığında hızlı temasın değerinden yavaş temasın değerini çıkardık. Suda artı işareti daha az kayıp demek.

| Daha yüklü ayak | Enerji girişi (mJ/kg) | Tutulan ısı (mJ/kg) | Su dengesi (µg/kg) |
|---|---:|---:|---:|
| A | +44,96 | +28,10 | −2,81 |
| B | −3,62 | −2,26 | +0,23 |

**İşaret kaç kez değişti?** 4, 16, 32 ve 64 milisaniyelik süreleri denedik. Basıncı *h* tam milisaniye sabit tuttuğumuzda düşüşü en az bir adım kalacak şekilde *2h* kadar kısalttık. İki yön ve parmak başına iki farklı yük dağılımında **216 karşılaştırmanın 41’inde** hangi temasın daha çok enerji gerektirdiği değişti. Bunların 31’inde her iki farkın büyüklüğü en az 1 mJ/kg idi. Örnekteki yönde aynı parmak yükünü üç temas noktasına eşit olmayan biçimde dağıtınca tersine dönüş sayısı 54’te 22’den 54’te 2’ye indi. Sayılar seçtiğimiz koşullara ait.

[Ayak devresinin kopyası](src/PlantarAfferents.cs) tamamlanmış bir zaman adımındaki basınç ölçümünden başlıyor. Dokunun şekil değişimi, yoldaki sinyaller ve sinapsların yerel toparlanması hesaba katılıyor. [Enerji hesabı](src/HeatWaterBalance.cs) iki ayakta da basınç sıfırlandıktan sonraki etkinliği toplam içinde bir kez sayıyor. [72 ayrı yapay kayıttan hesaplanan sonuçlarla](tests/PressureFallChecks.cs) sinyal zamanlarını, enerji, ısı ve suyu doğruladık. Tahminler tutuş belleğini veya hareketi değiştirmiyor.

*The Alex Studies* kapsamındaki [Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) bir özelliği sabit tutma fikrine esin verdi. [Afrika grisi verileri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük tüketimi kapsıyor. [Küçük papağanların inişleri](https://elifesciences.org/articles/46415), [ördek gagasındaki ölçümler](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/), [sinapsların enerji ihtiyacı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [Avustralya papağanlarında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) karşılaştırma sağlıyor. Basınç eğrileri ve enerji katsayıları model varsayımları. Tablo yalnızca duyusal iletimin maliyetini kapsıyor.

## Yükteki son iki değişim

Önceki [zaman karşılaştırmasında](#sonraki-atımın-zamanı) 45 yapay kavramada genel bir kazanç görmemiştik. Ayak geometrisini ve yükleri aynı tuttuk. Bu kez model her parmağın yük payının son iki aralıkta nasıl değiştiğini de hesaba kattı. **40 kavramada hata azaldı, beşinde aynı kaldı.** Toplam 1.305 tahminde ortalama hata 20,00 puandan 6,63 puana indi.

[Kısa süreli bellek](src/GripHistory.cs) son iki değişimden bir sonrakini kestiriyor. Sekiz parmak için ortak iki katsayı öğreniyor. İkinci hesap bu kestirime, yakın geçmişin ortalamasına ve mevcut sinyal tahminine ne kadar ağırlık vereceğini öğreniyor. Her tahminin hatası ancak tahmin yapıldıktan sonra öğrenmeye katılıyor. Destek kesildiğinde bu geçmiş siliniyor. Tahminler duyu ölçümü sayılmıyor ve hareketlere yön vermiyor.

**[Yeni koşullarda ne oldu?](tests/GripHistoryStudy.cs)** Her yeni satırda ilk denemeler dahil 32 kavrama ve 1.888 tahmin var. Hata, parmakların yük paylarındaki mutlak farkların toplamının yarısı. Değerler yüzde puan cinsinden.

| Yapay yük | Sinyaller | Yakın ortalama | Yalnızca değişimler | Birleşik |
|---|---:|---:|---:|---:|
| İlk 45 kavrama | 20,00 | 18,47 | 4,07 | 6,63 |
| Yeni periyotlar ve fazlar | 23,20 | 15,44 | 1,84 | 2,99 |
| Periyot yarıda değişiyor | 23,65 | 15,47 | 5,93 | 6,77 |
| İki dalga birlikte | 15,23 | 9,76 | 8,77 | 7,74 |
| Bağımsız örnekler | 15,51 | 11,97 | 14,09 | 12,28 |
| Merkeze dönme eğilimli rastgele kayma | 6,78 | 7,93 | 7,29 | 6,68 |
| Salınım yarıda duruyor | 11,59 | 7,94 | 2,44 | 3,45 |

Bağımsız örneklerde yakın geçmişin ortalaması birleşik tahminden daha iyi çıktı. Rastgele kaymada birleşik tahmin 32 kavramanın 12’sinde sinyal tahmininin gerisinde kaldı. [Bağımsız hesap](tests/GripHistoryChecks.cs) 120 tahmini yeniden üretti. Bilgi taşıyan her adımda eski ağırlığın %95’i korunuyor. Düzenlileştirme katsayısı 0,0001. Modele salınım süresi verilmiyor.

**[Aynı kavramadan sonra dört olasılık](tests/GripHistoryBranch.cs)** · Üçüncü saniyede model, 250 ms sonra yükün %58,28’ini ilk ayağın taşıyacağını öngördü. Dal bu tahminden 200 ms sonra temas etti. Grafik son 50 milisaniyeyi gösteriyor. Hızlı yük aktarımının yönü tersine dönünce hata 0,35 puandan 16,20 puana çıktı.

![%58,28’lik tek tahmin ve %42,07 ile %57,93 arasındaki dört sonuç.](grip-history.svg)

Yükselen iki eğriyi karşılaştırdığımızda hızlı temasın duyu modeline ek maliyeti 15,64 mJ/kg enerji girişi, 9,78 mJ/kg ısı birikimi ve 0,98 µg/kg su kaybı oldu. Hesap ilk 3,25 saniyede oluşan maliyetleri karşılıyor. Hızlı temasta henüz yolda olan 12 sinyal sonradan ek maliyet getirebilir. Yavaş teması üç kez okumak maliyeti değiştirmedi.

*The Alex Studies* kapsamındaki [Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) yeni düzenleri sınama fikrini verdi. [Sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan tüneğe kondu. [İnsanlarla yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/17989964/) elde tutulan nesneye dönemsel yük uygulandı. Denklemler ve maliyetler model varsayımları. Açık kaynağı canlı oturumdan ayrı sınadık.

## Sonraki atımın zamanı

Her parmakta basınç artışını ve azalışını izleyen iki kanal da ikişer atım verdi. İlk atımlar aynı milisaniyedeydi. Kanalları birbirinden çıkarınca iki dizinin de izi kayboldu. **Bir gruptaki ikinci atım diğer gruptakinden 28 ms geç geldi.**

![A ve B aynı anda başlıyor. İkinci atım, ortalamayı 108,5 ms’den 122,5 ms’ye taşıyor.](grip-centre.svg)

[Ayak duyusu](src/PlantarAfferents.cs) her kanalın atım zamanlarını ayrı ayrı ortalıyor. İki ortalamaya eşit ağırlık veriyor. [Tahmin devresi](src/GripOpposition.cs) yalnızca iki yönde de sinyal veren parmakların zamanlarını karşılaştırıyor. Bütün parmaklara aynı gecikme eklenirse fark değişmiyor. Diğer parmakların yük payı korunuyor. Kısa ve uzun süreli iki bellek, sayıya dayalı tahminden geriye kalan hatayı öğreniyor. Güncelleme ancak daha sonra gelen geçerli bir ölçümle kesinleşiyor.

**[Hareketli dalda yeni bir düzen](tests/GripCentreStudy.cs)** · 32 yapay kavramadan sonra iki ayak arasındaki zaman farkını her ayağın kendi parmakları arasına taşıdık. Tek basınç değişiminin yerini iki değişim aldı. Model 250. milisaniyede yükün geç sinyal veren gruba doğru 2,30 yüzde puan kayacağını öngördü. Dalın yeni bölümü 450. milisaniyede parmaklara değdi. Tabloda 500. milisaniyedeki hata yüzde puan olarak veriliyor. Bu değer, parmakların yük paylarındaki mutlak hataların toplamının yarısı.

| Temas hızı | Ortalama zaman olmadan | Bağlantı aynı kaldığında | Bağlantı tersine döndüğünde |
|---|---:|---:|---:|
| 1× | 4,77 | 2,46 | 7,07 |
| 5× | 7,93 | 5,63 | 10,23 |

**[45 salınımlı yük dizisinde](tests/GripCentreChecks.cs) genel bir iyileşme olmadı.** Uygulamanın ayak geometrisiyle 1.305 aralığın 258’inde parmakların zamanları ayrıştı. Dört dizide tahmin iyileşti, altısında kötüleşti. Ortalama hata 20,0039 puandan 20,0046 puana çıktı. [Panel](src/CareReading.cs) karşılaştırmayı gösteriyor. Kavramayı yönlendirmiyor.

**Enerji, ısı ve su.** Bağlantı aynı kaldığında iki hızda da atım sayıları ve 500. milisaniyedeki su dengesi aynıydı. Toparlanan sinapslarda salınan miktarı hesaba katınca, mevcut maliyetler karşılandıktan sonra yavaş temasta 0,595 mJ/kg ek enerji girişi, 0,372 mJ/kg ek ısı birikimi ve 0,037 µg/kg ek su kaybı çıktı. Yoldaki 12 atımın ilerideki varış maliyeti bu hesabın dışında. Olay başına sabit maliyette enerji farkı kayboldu.

*The Alex Studies* kapsamındaki [Alex’in karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/16812572/) düzeni değiştirme fikrini verdi. [Pasifik papağancıklarında](https://pubmed.ncbi.nlm.nih.gov/31385573/) temas anındaki parmak hareketi yüzeye göre değişti. [İnsan parmak ucundaki ölçümler](https://pubmed.ncbi.nlm.nih.gov/14730306/) ilk atımları inceledi. Zaman ortalaması ve enerji maliyetleri model varsayımları. Açık kaynağı canlı oturumdan ayrı sınadık.

## Son sinyal ulaştığında

Parmak daldan ayrıldı. Gönderdiği bütün sinyaller ulaştı. **Başka bir hücre hâlâ ateşleyebilir mi?** Simülasyonda 512 temasın 122’sinde bir ara hücre daha sonra ateşledi. 11’inde başlangıçta gereken asgari enerji rezervi arttı. Son sinyal ulaştıktan sonra ara hücreyi uyaran akım bir süre daha sürebiliyor.

[128 yaklaşmayı](tests/ContactLimitStudy.cs) ayrı geometride hesapladık. Dalın 4 ve 16 m/s² ivmelendiği iki grupta 64’er yaklaşma vardı. Her biri için ilk temas zamanını ve dal üzerindeki noktayı sabit tuttuk. İlk tahminle birlikte dört durum elde etmek için yüzeye paralel hızı, dik hızı veya ikisini birden değiştirdik. Her dörtlüde tüm temasların ve sinyal varışlarının bittiği ortak anı geriye dönük belirledik.

**Su dengesi ters yönde görünebilir.** İki hız bileşenini birlikte düzelttiğimizde, 32 ms sonra ölçülen su farkı **128 karşılaştırmanın 82’sinde** toparlanma sonundaki farkın ters işaretini taşıdı. Enerji girişi aynı kalıp buharlaşma anında gerçekleştiğinde bu sayı **15** oldu. 79 çiftte gecikmeli ölçüm yönü ters gösterirken anlık hesap sonucun yönüyle uyuştu.

![Toparlanma sonuna göre su dengesinin sıralaması 67, 82, 8 ve 0 çiftte ters. Anında buharlaşmada 32 ms sonra sayı 15’e iniyor.](contact-limit.svg)

İki farktan birinin mutlak değeri 10⁻¹⁰ mg/kg veya altındaysa eşit saydık. İlk dört satırda solunum yoluyla su kaybının zaman sabiti 40 ms. Yalnızca dik hız değiştiğinde 32. milisaniyedeki ters sıralama sayısı anlık buharlaşmayla 57’den 8’e, yalnızca paralel hız değiştiğinde 74’ten 9’a indi. İki hız da değiştiğinde yüzeyi 256 yerine 64 noktada örneklemek 32. milisaniyede üç sınıflandırmayı değiştirdi.

[Yeni hesap](src/ContactLimit.cs) ancak tüm sinyaller ulaştığında, bir sonraki adımda ara hücreleri uyaran akımlar eşik altında kaldığında ve ayağın rezervi kalan işe yettiğinde sonuç veriyor. Her sinir ucunun yenilenme maliyeti bu aşamadan sonra her adımda düşüyor. Bir sonraki adımın enerji maliyeti ve sağlanabilen asgari güç, gerekli rezervin üst sınırını belirliyor. Ortak anda 26 kayıtta, 32 ms sonra 512 kaydın tamamında hesap kapanabildi. Toparlanmanın biteceği zamanı varsaymadan temel düzeyin üzerindeki toplam maliyeti bulabiliyoruz.

[Üç saniyelik adım adım hesap](tests/ContactLimitChecks.cs) 36 sonucu doğruladı. Modelde her ek joule 0,125 mg su üretiyor. Sonunda 0,1875 mg su buharlaşıyor ve her mg 2 J ısı götürüyor. Bu değerler ve süreler varsayım. [Afrika grisi verileri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=2) günlük su alımını ölçüyor. [Pasifik papağancıklarının inişleri](https://elifesciences.org/articles/46415), [sinir uçlarında ATP kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağan türünde buharlaşma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı tür ve ölçeklerde incelendi. Bu ayrı hesap uçuş ve su içme kararlarını etkilemiyor.

## Tek parmağın altındaki iki sinyal

Aynı parmağın altındaki iki temas noktası arasında yük kaydırdık. [Yapay kavramada](tests/GripOppositionStudy.cs) basınç artışı ve azalışına duyarlı kanallar ikişer atım üretti. Atımların zamanları da aynıydı. İki sinyali birbirinden çıkarınca geriye hiçbir şey kalmadı. Hiç atım üretmeyen parmak da aynı sonucu veriyordu.

[Basınç devresi](src/PlantarAfferents.cs) artık 250 ms boyunca iki kanalın ürettiği atım sayılarından küçük olanı da saklıyor. Böylece atımlar farklı anlarda gelse bile iki yöndeki etkinliği izleyebiliyoruz. [Gözlemci](src/GripOpposition.cs) her parmağı sekiz parmağın ortalamasıyla karşılaştırıyor. Aradaki farkın [önceki tahminin](src/GripRelay.cs) hatasını açıklayıp açıklamadığını öğreniyor. Bütün parmaklarda aynı değer çıkarsa ek kanıt oluşmuyor.

**Öğrenilen bağ başka parmaklara taşınıyor mu?** İlk 32 yapay kavramada yük iki ayak arasında değişti. Sonra örüntüyü her ayağın iki parmağına taşıdık. Tahmin 250. milisaniyede yapıldı. Ayrı bir dal kesiti 450. milisaniyede ayağa değdi. İki giriş hızında da ilk tahmin daha etkin parmakların yük payını 7,87 yüzde puanı artırdı. İlişki tersine dönünce bu beklenti ilk hatayı büyüttü.

![Bağlantı tersine döndüğünde iki geçmişi birleştiren tahmin, her iki giriş hızında da yalnız uzun geçmişi kullanandan daha erken toparlanıyor.](grip-opposition.svg)

Grafikte 500. milisaniyedeki hata yüzde puanıyla gösteriliyor. Sekiz parmağın yük paylarındaki mutlak hataları toplayıp ikiye bölüyoruz. **n** tersine dönüşten sonra doğrulanmış kavrama sayısı. **S** iki kanalın farkını ve zamanlamasını kullanıyor. **L** iki yönlü etkinliğin uzun geçmişini de ekliyor. **M** ise S, L ve daha kısa bir geçmişin tahmine ne ölçüde katılacağını öğreniyor.

| Giriş hızı | S | Tersine dönüşte ilk M | M ne zaman S’nin altına indi? | L ne zaman S’nin altına indi? |
|---|---:|---:|---:|---:|
| 1× | 4,77 | 12,63 | 4 kavrama sonra | 17 kavrama sonra |
| 5× | 7,93 | 15,79 | 3 kavrama sonra | 12 kavrama sonra |

**Yanıltıcı ipucunun bedeli.** Basınç değişimiyle bağlantı yokken M, [48 yeni dizinin](tests/GripOppositionChecks.cs) yalnızca 6’sında S’yi geçti. Ortalama hata 2,485 puandan 2,505’e çıktı. Bağlantı sabitken 6,171’den 2,546’ya indi. Her dizide 48 başlangıç gözleminin ardından 96 tahmin puanlandı.

Bilgi taşıyan her gözlemde geçmişin %95’i veya %75’i korunuyor. Düzenlileştirme katsayısı 1. Negatif payları sıfırlayıp toplamı bire getiriyoruz. Karışımın ağırlıkları daha önce yapılmış tahminlerden öğreniliyor. Burada geçmişin %95’i korunuyor ve iki düzeltmenin katsayısına 0,0001 ağırlıkla ceza uygulanıyor. Yalnızca sonraki geçerli ölçüm öğrenmeyi kesinleştiriyor. [Panel](src/CareReading.cs) son kavramanın hatalarını karşılaştırıyor. Bu tahminler oturumla sınırlı ve hareketleri yönetmiyor.

*The Alex Studies* kapsamındaki [Alex’in karşılaştırmaları](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/), öğrenilen ilişkiyi yeni bir düzende sınama fikrine kaynak oldu. [Pasifik papağancıkları](https://elifesciences.org/articles/46415) inişte ayak hareketlerini yüzeye göre ayarlıyordu. Buradaki atım sayıları, süreler ve öğrenme hızları simülasyon sonuçları ya da model varsayımları. Canlı oturumda bir iniş gözlemlemedik.

## Parmaktan çıkan son sinyalden sonra

Son duyu hücresi sinyalini gönderdi. Geriye ne kadar iş kaldı? Simülasyondaki 256 temasın 233’ünde sinir uçlarına doğru hâlâ sinyaller ilerliyordu. Hesabı sürdürünce **111 temasta** başlangıç için hesaplanan en düşük enerji rezervi yükseldi. 167 temasta iletim zincirindeki bir sonraki hücre bu andan sonra sinyal üretti.

[Hesabı sürdürürken](src/ContactTail.cs) 24 sinir ucunun her birini ayrı kopyalıyoruz. Yoldaki sinyalleri, iletici madde açığını ve önceki etkinliğin izini koruyoruz. Duyu hücrelerine yeni akım gelmese ve mekanik ısı eklenmese bile yoldaki sinyaller ulaşıp sonraki hücreleri uyarabiliyor. [Beden hesabı](src/ContactTrace.cs) enerji desteğini ve gecikmeli buharlaşmayı kaldığı yerden sürdürüyor. İletici madde salımının enerji maliyetini eksilen miktar yenilenirken hesaba katıyoruz. Henüz ulaşmamış sinyallerin maliyeti önceki salımların yenilenme giderine dahil değil.

**Biraz daha bekleyince karşılaştırma değişir mi?** Hareketli bir dala [ilk tahminle ve düzeltilmiş girişle yaklaşımı](tests/OnsetStudy.cs) karşılaştırdık. 4 ve 16 m/s² ivme için 64’er çift kullandık. Düzeltme, iki giriş hızını, temas anını ve dalın hangi noktasına temas edildiğini değiştiriyor. Her çift için iki temasın da bittiği ve duyu hücrelerinin son sinyallerini göndermiş olduğu ilk milisaniyeyi bulduk. Bu anı ancak sonradan belirleyebildik.

![128 çiftte su dengesine ilişkin düzeltmenin işareti 32, 128 ve 512 milisaniye sonra sırasıyla 29, 95 ve 81 çiftte değişti.](contact-tail.svg)

Çubuklar, düzeltilmiş yaklaşım ile ilk tahmin arasındaki farkın başlangıç ölçümüne göre ters işarete geçtiği çiftleri sayıyor. **R** gerekli en düşük başlangıç rezervini, **M** metabolik enerjiyi, **H** depolanan ısıyı, **W** net su değişimini gösteriyor. İki farkın da mutlak değeri 10⁻¹⁰ J/kg veya mg/kg üzerinde olmalı. W’deki işaret değişimi hangi yaklaşımda daha çok su kaldığını gösterir. Buradan susuzluk tanısı çıkarılamaz.

4 m/s² ivmede 134 numaralı çiftin rezerv farkı 32 ms içinde +152’den −399 µJ/kg’a geçti. Sonuç örnekleme anına duyarlı. [Sekiz farklı zaman kaymasını](tests/ContactTailStudy.cs) her iki yaklaşıma birlikte uyguladık. 512 ms sonunda 18 çiftte en az bir kez rezerv farkı tersine döndü. Bu durumun sekiz ölçümde de tekrarlandığı bir çift olmadı. Su için aynı sayılar 123 ve 24 oldu.

**Kontroller ve sınırlar.** Teması 250 ms’lik kayıt aralığının sonuna kaydırıp hesabı oradan sürdürdük. Fazladan geçen dinlenme süresini çıkardığımızda sonuçlar kesintisiz hesapla uyuştu. [Ayrı kontroller](tests/ContactTailChecks.cs) 30 ms’ye kadar iletim gecikmelerini, iki ayağı, salım maliyetinin üç farklı zamanlamasını ve devamına enerjinin yetmediği durumu kapsıyor.

[Afrika grisi ölçümleri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=2) günlük su tüketimini ele alıyor. Başka çalışmalarda [Avustralya papağanlarının sıcakta buharlaşmayla kaybettiği su](https://pubmed.ncbi.nlm.nih.gov/29440360/), [Pasifik papağancıklarının inişte dalı kavrayışı](https://elifesciences.org/articles/46415) ve [hipokampustaki sinapslarda keseciklerin geri dönüşümü için gereken enerji](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) incelendi. Buradaki 2–4 ms iletim gecikmesi, solunumla buharlaşmada 40 ms gecikme ve enerji maliyetleri model varsayımları. Bu ayrı hesap uçuşa ve kavramaya komut vermiyor.

## Aynı iniş farklı örnekleme anları

Parmak dala iki ölçüm arasında değiyor. **119 numaralı örnekte** dalın ivme büyüklüğü 4 m/s² iken temas beklenenden 115 µs erken gerçekleşti. Yalnızca zamanı düzeltince ayakta gereken en düşük başlangıç rezervi ortalama 2 µJ/kg azaldı. Tek tek ölçümlerde ise değişim −1.214 ile +1.177 µJ/kg arasındaydı.

**[Aynı yaklaşmanın üç hesabı](tests/OnsetStudy.cs)**

- **A** dal merkezinin sabit hızla ilerleyeceğini varsayarak ilk teması öngörüyor.
- **B** [ivmelenen dalda](src/RoundEntry.cs) yüzeye dik ve teğet hızları ve parmağın değdiği noktayı güncelliyor. Temas anı A’daki gibi kalıyor.
- **C** temas anını da güncelliyor. **C − B** yalnızca zamanın etkisini, **C − A** üç düzeltmenin toplam etkisini gösteriyor.

![İki farklı ivmede aynı yaklaşma için gereken en düşük rezervin değişimi. Çizgi gözlenen uç değerleri birleştiriyor, nokta ortalamayı gösteriyor.](contact-clock.svg)

Her satırda bir milisaniye içine dağıtılmış 128 örnekleme anı var. Nokta ortalamayı gösteriyor. İki dizide de zaman düzeltmesinin en geniş aralıkta sonuç verdiği örnek 119’du. [Hesap](src/ContactClock.cs) her karşılaştırmada A, B ve C’nin saatini eşit miktarda kaydırıyor. Her seferinde 24 sinir ucunu, sinapsların toparlanmasını ve bedenin enerji, ısı ve su dengesini ayrı ayrı hesaplıyor. Önce sinyallerin ortalamasını alsaydık geliş sırasını kaybederdik. Bir örnek hesaplanamazsa karşılaştırma geçersiz kalıyor. Yalnız ısı verisi eksikse diğer sonuçlar korunuyor.

**[Hangi sonuçlar yönünü korudu](tests/DrivenSlipStudy.cs)**

Her ivme için sekiz farklı geçmişin her birinden sekiz yaklaşmada birini aldık. Başlangıç sırasını değiştirerek dalın iki dönüş yönüne eşit yer verdik. Basıncın ölçüldüğü her bölgeyi 64 noktadan örnekledik. İlk temastan sonra dala ek ivme uygulamadık. Sinaptik salımın tüm enerji maliyetini toparlanma sırasında hesaba kattık. 250 ms sonunda enerji kullanımını, depolanan ısıyı ve net su değişimini ölçtük.

| İvme | C − A rezerv yönü sabit | C − B rezerv ± | Ulaşan sinyaller ± | Isı ± | Su ± |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 30 | 64 | 44 | 64 | 64 |
| 16 m/s² | 41 | 64 | 43 | 64 | 63 |

Her satırda 64 yaklaşma var. İlk sayı C − A için rezerv değişiminin **tüm örnekleme anlarında aynı yönde** kaldığı yaklaşmaları gösteriyor. Kalan sütunlar C − B hesabında ilgili büyüklüğün kimi ölçümlerde artıp kimilerinde azaldığı yaklaşmaları sayıyor. J/kg veya mg/kg cinsinden mutlak değeri 10⁻¹⁰ ve altında olan farkları sıfır kabul ettik. İlk sütundaki sayılar 32 örnekle 31 ve 43’tü. Daha sık ölçüm için `FineCount=128` kullandık. İki ölçüm arasında yön yine değişebilir. Toplam rezerv düzeltmesinde 128 yaklaşmanın 14’ünde tek ölçüm ile 128 ölçümün ortalaması ters işaret verdi.

[Pasifik papağancıkları](https://pubmed.ncbi.nlm.nih.gov/31385573/) temas sırasında parmak ve tırnak hareketlerini yüzeye göre ayarladı. [Sinaps deneyleri](https://pubmed.ncbi.nlm.nih.gov/26126824/) keseciklerin yeniden kullanımındaki ATP ihtiyacını inceledi. [Afrika grisi ölçümleri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su tüketimini kapsıyor. Milisaniyelik saat ve enerji maliyetleri model varsayımı. Bu ayrı hesap canlı oturumdaki bir inişin nedenini belirleyemez ve kavramayı yönetmez.

## Son salımdan sonra

Sinapsın enerjiyi **ne zaman** kullandığı, aynı iniş için gereken en düşük enerji rezervini değiştirdi. 10. örnekte iki hızı düzeltince, salımın bütün maliyeti sinyalin ulaştığı an hesaba katıldığında gereken rezerv 111 µJ/kg azaldı. Enerji tüketimini sinir uçlarının toparlanmasına yaydığımızda ise 90 µJ/kg arttı. İki yaklaşmayı da çeyrek milisaniye kaydırınca bu yön değişimi kayboldu.

![İki hız düzeltildikten sonra gereken en düşük rezervdeki fark. Toparlanma sırasında harcanan pay yüzde sıfırdan yüzde yüze yükseldikçe 10 ve 42 numaralı örneklerde fark eksiden artıya geçiyor.](terminal-cost.svg)

**[Enerji ne zaman harcanıyor?](src/ContactTrace.cs)**

İki basınç bölgesinde ve kayma kuvvetine duyarlı iki yolda toplam 24 sinir ucu var. Her [sinir ucu](src/ShearTrace.cs) kendi geçmiş sinyallerine göre toparlanıyor. Her milisaniyede başlangıçtaki açığa yeni salımı ekleyip sondaki açığı çıkardığımızda yenilenen miktarı buluyoruz. Model artık salım maliyetinin bir bölümünü bu yenilenmeye bağlayabiliyor. Yeni gelen sinyal sonraki toparlanmayı hızlandırabiliyor. Aynı aralıkta daha önce gerçekleşen toparlanma değişmiyor.

250. milisaniyede sinir uçlarının yenilenmesi için ileride gerekecek enerjiyle ayağın rezervinden o ana kadar kullanılan enerjiyi ayrı tutuyoruz. Yalnızca kullanılan enerji o ana kadar ısıya katkıda bulundu. [Beden hesabı](src/HeatWaterBalance.cs) oksijen tüketimini, depolanan ısıyı ve gecikmeli buharlaşmayı birlikte izliyor. 4 m/s² serisinde salım maliyetinin tamamını toparlanmaya yaydığımızda ortalama 0,713 mJ/kg iş hâlâ bekliyordu. Bu iş, rezervin yeniden dolması ve buharlaşma hesaba katıldığında üç zamanlamanın sonuçları arasındaki fark J/kg ve mg/kg cinsinden 10⁻¹⁰’un altında kaldı.

**[Farkın yönü kaç kez değişti?](tests/ContactRefillStudy.cs)**

[Hareketli dal karşılaştırmasını](#temas-anında-iki-hız) her ivme için 512 tahmin ve düzeltilmiş yaklaşma çiftiyle tekrarladık. Her yaklaşmanın sinir atımlarını, salım miktarlarını ve mekanik ısısını sabit tuttuk. Tablo, maliyetin hemen hesaba katıldığı duruma kıyasla hız düzeltmesinin etkisinin kaç kez tersine döndüğünü gösteriyor. Her iki farkın mutlak değerinin de J/kg veya mg/kg cinsinden 10⁻¹⁰’u aşmasını şart koştuk. Grafikte her seri için iki mutlak farktan küçüğünün en büyük olduğu örneği seçtik.

| İvme | Toparlanma sırasındaki pay | En düşük rezerv | Metabolik enerji girişi | Depolanan ısı | Net su dengesi |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | %50 | 12 | 29 | 12 | 47 |
| 4 m/s² | %100 | 17 | 62 | 15 | 101 |
| 16 m/s² | %50 | 5 | 32 | 1 | 81 |
| 16 m/s² | %100 | 12 | 63 | 4 | 165 |

Maliyetin tamamını toparlanmaya yaydığımızda rezervdeki 29 yön değişiminin 27’sini bölge başına 256 yerine 64 noktada da gördük. Dört zaman kaydırmasının (0, 0,25, 0,50 ve 0,75 ms) tamamında aynı yönde süren **tek bir örnek çıkmadı**. Sonuç örnekleme anına duyarlı. Sinyallerin varış zamanlarından yapılan [bağımsız hesap](tests/ContactRefillChecks.cs) her zamanlama için 16.000 adımı denetledi.

[Afrika grisi ölçümleri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su tüketimini gösteriyor. Dalla temas konusunda [Pasifik papağancıklarıyla yapılan çalışma](https://elifesciences.org/articles/46415) karşılaştırma sağlıyor. [Hipokampus nöronlarında](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) vezikül geri dönüşümünün enerji ihtiyacı, [beyincik sinapslarında](https://www.jneurosci.org/content/jneuro/18/16/6147.full.pdf) iletimin toparlanması incelendi. İki süreci birbirine bağlamak model varsayımı. Afrika grisinin ayağındaki süreleri ve enerji paylarını bilmiyoruz. Bu ayrı hesap uçuşa, kavramaya veya davranışa müdahale etmiyor.

## Temas anında iki hız

İki hız değişiminin etkilerini ayrı hesaplayıp topladığımızda 250. milisaniyede **791 µJ/kg daha fazla** ısı depolanacağını öngördük. İki hızı birlikte güncellediğimizde ise **838 µJ/kg daha az** ısı depolandı. İki değişimin mutlak değerlerinden küçük olanı esas aldığımızda bu, 4 m/s² serisindeki en büyük yön değişimiydi. Temas zamanını dört farklı noktaya kaydırdığımızda da sürdü.

![313 numaralı örnek. Etkiler ayrı ayrı −59,14 ve +850,20 µJ/kg. Birlikte hesaplandığında değişim −837,91.](entry-heat.svg)

**[Aynı yaklaşmanın dört hali](tests/DrivenSlipStudy.cs)**

Önce sabit hızla hareket eden yuvarlak bir dala teması hesapladık. Ardından dala ivme verdik ve 3 milisaniye sonra ivmenin yönünü ters çevirdik. Yeni temas hesabından yüzeye dik bağıl hızı (N), yüzey boyunca bağıl hızı (T) veya ikisini birden (N, T) aldık. Her değişimi ilk tahmine göre ölçtük. N + T, iki ayrı değişimin toplamı. Temas zamanı, dalın dokunulan kısmı ve duyu devresinin önceki kazancı aynı kaldı. Dal temastan sonra serbestçe hareket etti.

**[Fark nereden geldi](tests/ImpactHeatStudy.cs)**

313 numaralı örnekte rezervler yenilenip gecikmeli buharlaşma tamamlandığında bile ayrı hesapların toplamı +686 µJ/kg, ortak hesap −738 µJ/kg verdi. Basıncı ileten sinir yolları, ayrı hesapların öngördüğünden 2,279 mJ/kg daha az metabolik enerji harcadı. Modeldeki maliyetlerle bu fark hem depolanan ısıdaki sapmayı hem de net su dengesinin 142,4 ng/kg daha yüksek çıkmasını açıklıyor. Bu örnekte çekme sinyalleri ve kayma sapmaya katkı yapmadı. Dik darbenin ısısı yalnızca N’ye bağlı olduğundan iki hesabın farkını etkilemiyor.

| İvme | 250 ms sonunda ters işaret | İki çözünürlükte de aynı terslik | Dört zamanlamada da aynı terslik | Yenilenme ve buharlaşma sonrası ters işaret |
|---|---:|---:|---:|---:|
| 4 m/s² | 25 / 512 | 21 | 3 | 21 / 512 |
| 16 m/s² | 43 / 512 | 39 | 16 | 41 / 512 |

Ana hesapta basınç bölgesi başına 256 örnek kullandık. Karşılaştırma için 64 örnekle tekrarladık. Ayrıca 256 örnekle dört durumu birlikte 0, 0,25, 0,5 ve 0,75 ms kaydırdık. Tersliklerin çoğu zamanlamaya bağlıydı. Son sütunda 512 örneğin tümünü bağımsız olarak yeniden saydık.

**[Ayaktaki enerji](src/ContactTrace.cs)**

İsteğe bağlı ısı hesabı, sıkışma sırasında o milisaniyeye kadar geri kazanılamayan işi izliyor. Geri esnemede elastik enerji geri dönüyor. Darbe ve kayma kayıplarının ayrı ayrı dörtte birini ayağa aktardık. Yalnızca sinyaller ve kayma hesaba katıldığında elde edilen sonuca darbe ısısını da ekleyince ortak değişimin işareti sırasıyla 85 ve 50 örnekte tersine döndü. Bu ısı ek sinir atımı veya buharlaşma üretmedi. Bağıl hareket enerjisinden yapılan [bağımsız hesap](tests/ImpactHeatChecks.cs) 32.000 zaman noktasında 3 × 10⁻¹⁷ J/kg’dan az fark verdi. Bunların arasında sıkışma bitmeden gözlemi kesilen 43 temas da vardı.

[Afrika grisi verileri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su alımını ölçüyor. [Pasifik papağancıklarının inişleri](https://elifesciences.org/articles/46415) sürtünme için, [iki Avustralya papağanı türü](https://pubmed.ncbi.nlm.nih.gov/29440360/) buharlaşma için karşılaştırma sağlıyor. Isı payları ve sinyal maliyetleri model varsayımları. Bu ayrı hesaplar canlı oturumdaki bir iniş sorununun nedenini gösteremez. Uçuş ve kavrama kararları değişmedi.

## Parmak kayarken oluşan ısı

İki inişte ayak modeli her milisaniyede aynı sayıda sinir atımı üretse bile vücudun depoladığı ısı farklı olabilir. 4 m/s² serisindeki **512 çiftin 181’inde** her adımda çıkan, ulaşan ve aktarılan atımların sayıları ile toplam salım ağırlığı aynıydı. Kaymada kaybolan enerjinin dörtte birinin ayağa geçtiğini varsaydığımızda bu çiftlerde ısı farkı oluştu.

![14. çiftte yatay eksen kayma kaybının ayağa geçen payını, düşey eksen depolanan ısı farkını gösteriyor. Fark yaklaşık %13,30’da sıfırlanıyor.](sliding-heat.svg)

**14. çift.** Yalnız sinyal maliyetini hesaba kattığımızda güncel yaklaşımda 250 ms sonunda 28,95 µJ/kg daha az ısı depolandı. Net su dengesi 14,48 ng/kg daha düşüktü. Toplam metabolik enerji girişi aynıydı. Ek sürtünme kaybının dörtte biri 54,44 µJ/kg ekleyince fark **+25,49 µJ/kg** oldu. Su farkı aynı kaldı. İşaret değiştiren çiftleri iki farkın mutlak değerlerinden küçük olanına göre sıraladık. Bu seride 14. çift ilk sıradaydı. Sıfır geçişi bu çifte özgü.

**[Temasta ne değişiyor](src/DrivenSlip.cs)**

Sürtünme kuvvetiyle bağıl kayma hızının çarpımını her kayma yönü için ayrı ayrı zamana göre topluyoruz. Parmak kaymadan dala tutunurken gerilme sinir uçlarını uyarabiliyor. Bu sırada kayma ısısı oluşmuyor. [Temas hesabı](src/ContactTrace.cs) ayağa giren ısıyı her milisaniyede, sinyallerin enerji hesabıyla aynı anda, dışarı giden kuru ısıdan düşüyor. Yalnızca geçen temas süresi hesaba giriyor. Bu ısı girişi tek başına oksijen tüketimini, su kaybını veya atımları değiştirmiyor. Yüzeye dik çarpışmanın kaybını ayrı tutuyoruz.

**[Giriş hızı değişince](tests/SlidingHeatStudy.cs)**

Yalnızca tahmin edilen teğetsel hızın yerine [ivmelenen yuvarlak dal](tests/DrivenSlipStudy.cs) için hesaplanan değeri koyduk. Yüzeye dik hareket, temas zamanı, daldaki temas noktası ve daha önce öğrenilen sinyal kazancı sabit kaldı. Dal temastan sonra serbestçe hareket etti. Tablo, ayağa hiç ısı geçmeyen hesaba göre 250 ms sonunda depolanan ısı farkının kaç kez yön değiştirdiğini gösteriyor. Her basınç bölgesinde 256 nokta kullandık. Son sütunda aynı yön değişiminin 64 noktada da görülmesini şart koştuk.

| Yaklaşma ivmesi | %10 aktarım | %25 | %50 | %100 | İki çözünürlükte de %25 |
|---|---:|---:|---:|---:|---:|
| 4 m/s² | 12 / 512 | 20 | 29 | 37 | 18 |
| 16 m/s² | 20 / 512 | 25 | 31 | 42 | 25 |

Gerçek aktarım payını bilmiyoruz. %25 için iki hesabı yeniden çalıştırdık. Diğer payları kayma ısısının doğrusal katkısından hesapladık. 4 m/s² serisinde yön değiştiren 20 çiftin yalnız 7’sinde her iki fark da mutlak değerce en az 10 µJ/kg oldu. Kalan enerji açığının kapatılması ve gecikmeli buharlaşma eklenince yalnız 4 çiftte aynı zıt işaretler korundu. [Mekanik iş ve ısı birikimi](tests/SlidingHeatChecks.cs) hesabı 24.000 zaman adımında bağımsız toplamlarla uyuştu. Bunların içinde kayma bitmeden ölçümün kesildiği 30 örnek de vardı.

[Pasifik papağancıklarının inişleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) sürtünme sorusuna dayanak sağlıyor. [Afrika grisi ölçümleri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su alımını, [iki Avustralya papağanı türündeki çalışma](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcakta buharlaşmayla soğumayı ele alıyor. Bu çalışmalar Jako için ayağa geçen ısı payını veya sinyal maliyetini vermiyor. Ayrı yürütülen hesap, vücut kütlesi başına enerjiyi tahmin ediyor. Sıcaklık veya uçuş komutu üretmiyor.

## Ortak enerji deposu

Parmak kaymayı bıraktıktan sonra dalı çekmeye devam etmek, modelin başta ihtiyaç duyduğu enerjiyi artırabiliyor ya da azaltabiliyor. **459 tutunmanın 58’inde** iki koşula da aynı basınç sinyallerini ekleyince değişimin yönü tersine döndü. Bu örneklerin 44’ünde **iki** değişimin de büyüklüğü en az 0,01 mJ/kg oldu. Bu eşiği küçük farkları ayırmak için kullandık.

![Yalnız gerinim yollarında gereken enerji azalıyor, basınç da hesaba katıldığında artıyor.](contact-reserve.svg)

4 m/s²’de 384 numaralı çiftte yalnız gerinim yollarını (T) hesaba katınca gereken enerji 2,617 mJ/kg düzeyinden 2,403 mJ/kg düzeyine düştü. Basıncı da ekleyince (P + T) 8,683 mJ/kg düzeyinden 9,192 mJ/kg düzeyine çıktı. İki yön de açıkça görülsün diye her çiftte küçük olan değişimi aldık ve bu değerlerin en yüksek olduğu örneği seçtik.

**[Hangi sinyaller birleşiyor](src/ContactTrace.cs)**

İki bölge basınç farkının değişimine duyarlı. Diğer iki yol, dokunun teğet yöndeki gerinimine ve gerinimin değişim hızına yanıt veriyor. Modeldeki 24 sinir ucunun zar durumu, iletim gecikmesi ve salım geçmişi ayrı tutuluyor. Her milisaniyede yola çıkan ve ulaşan atımların, sinir iletici madde salımının ve aktarma hücrelerinin ürettiği atımların maliyeti toplanıyor. Sonra eldeki enerji kontrol ediliyor. Önceki etkinlik yenileme gücünü artırabiliyor. O adımda yalnızca önceki açık kapanabiliyor. Bu hesap Jako’nun uçuş ve kavrama kontrolünden bağımsız çalışıyor.

**[İki karşılaştırma](tests/ContactSupplyStudy.cs)**

İlkinde hareketli dala temas anındaki hızın yalnızca dik ve teğet bileşenlerini güncelledik. Temas zamanı, dalın temas edilen bölgesi ve sonraki serbest hareketin denklemleri aynı kaldı. Yalnız basınç yollarından gelen sonucu dört yolun toplamıyla karşılaştırdık. İkincisinde basınç geçmişi ve kayma mesafesi aynıydı. Çekme kuvveti tutunma başında ya da sonunda kesildi. Burada yalnız gerinim yollarını dört yolun toplamıyla karşılaştırdık. Tablo, gereken en düşük başlangıç enerjisindeki değişimin ters yönlü çıktığı çiftleri sayıyor.

| Karşılaştırma | Yaklaşma ivmesi | Bölge başına 256 noktada ters yön | 64 ve 256 noktada aynı ters yön | 256 noktada iki fark da ≥ 0,01 mJ/kg |
|---|---:|---:|---:|---:|
| Temas hızı | 4 m/s² | 21 / 512 | 19 | 13 |
| Tutunma | 4 m/s² | 58 / 459 | 58 | 44 |
| Temas hızı | 16 m/s² | 31 / 512 | 29 | 25 |
| Tutunma | 16 m/s² | 26 / 393 | 26 | 21 |

**Zamanlama etkisi.** Enerji yenileme gücünü sürekli en yüksek düzeyde tutunca 4 m/s²’de 459 tutunmanın 2’sinde, 16 m/s²’de 393 tutunmanın 16’sında yön tersine döndü. Bölge başına 64 noktada ilk gruptaki ikisinden biri, ikinci gruptaki 16 örneğin tamamı tekrarlandı. Etkinliğe bağlı model en yüksek gücün %25’iyle başlıyor ve 32 ms zaman sabitiyle yanıt veriyor. 4 m/s²’de 250 ms sonunda çekmenin etkisini iki yöntemle hesapladığımızda ortalama mutlak fark enerji girişinde 0,0914 mJ/kg, depolanan ısıda 0,0208 mJ/kg ve suda 10,41 ng/kg oldu. Eksik enerji tamamlanıp buharlaşma sona erdiğinde iki hesap da tutunmalar arasındaki **farkı** aynı buldu. Basınç yolları atım ürettiğinde dört yolun toplam maliyeti yine daha yüksekti.

[Bağımsız toplama hesabıyla](tests/ContactSupplyChecks.cs) 16.000 milisaniyeyi kontrol ettik. Bunların 65’inde iki grupta da maliyet oluştu. 16 denemede pencere kapandığında hâlâ yolda olan atımlar vardı. Temas geometrisinde [Pasifik papağancıklarının inişlerinden](https://elifesciences.org/articles/46415) yararlandık. [Farelerin sinir uçlarında](https://pmc.ncbi.nlm.nih.gov/articles/PMC12415541/) etkinlikle birlikte ATP miktarı değişti. [Afrika grisi verileri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su tüketimine, [iki Avustralya papağanı türünden gelen veriler](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin soğumasına ait. Ortak enerji deposu, sinyal kazancı, maliyetler ve süreler model varsayımları.

## Kayma durunca kuvvet sürerse

İki simülasyonda parmak dalın aynı noktasında durdu. Yüzeydeki basınç dağılımından gelen sinyal aynıydı. Buna rağmen doku gerinimine duyarlı sinir uçları bir durumda **üç ek atım** gönderdi. Sonuncusu temas bittikten 8 ms sonra ulaştı.

![Her iki örnekte parmak 0,315 mm kayıyor. Tutunma sırasında yalnızca B’de 3 N/kg teğet kuvvet sürüyor. Gerinim yolundaki atımlar 16, 20 ve 28 ms’de ulaşıyor.](hold-shear.svg)

**[Örnek temas çifti](tests/HoldWaveStudy.cs)**

A’da parmağın kayması 7,88 ms’de durunca dalı çeken kuvvet kesiliyor. B’de çekme, sürtünmenin kaymayı önleyebildiği son an olan 17,50 ms’ye kadar sürüyor. İki temas da 20 ms’de bitiyor. Gerinimin değişim hızına duyarlı ayrı yoldaki iki atım her iki durumda da 10 ms’de ulaşıyor. Beyaz çizgiler kuvvetlerin eşit olduğu bölümleri, oklar yalnızca gerinim yolundaki varışları gösteriyor.

**[Kuvvet sinir uçlarına nasıl yansıyor](src/ShearWave.cs)**

Kayma sırasında dala uygulanan teğet kuvvet, yüzeye dik yükle orantılı ve kayma yönünde. Tutunma sırasında dalın ötelenmesi ve dönüşü hesaba katılarak dış ivmeyi dengeliyor. [Çekmeyi iki ayrı anda kesmek](src/DrivenSlip.cs) aynı kayma mesafesini ve sürtünme kaybını veriyor. Her milisaniyenin içinde dokunun iki yöndeki tepkisi ayrı hesaplanıyor. Sinir uçlarına hız veya tutunmanın başlangıç ve bitiş zamanları verilmiyor.

**[Aynı yaklaşmaların yeniden hesaplanması](tests/DrivenSlipStudy.cs)**

Tabloda hangi atımların ulaştığı veya varış zamanları değişen temasları saydık. Örnekleme saatini 0, 0,25, 0,5 ve 0,75 ms kaydırdık. Sütunlar aynı yapay temaslara ait. Son sütunda [geç kaymayı](#dal-hızlanmaya-devam-edince) ayrı incelemek için B ile tutunmadan sonra da çekmenin sürdüğü durumu karşılaştırdık.

| Yaklaşma ivmesi | Tutunma sayısı | İlk zamanlamada A ve B farklı | Dört zamanlamada da A ve B farklı | Geç kayma dört zamanlamada da fark yarattı |
|---|---:|---:|---:|---:|
| 4 m/s² | 459 | 163 | 145 | 1 |
| 16 m/s² | 393 | 297 | 287 | 90 |

4 m/s²’de 1.836 tekrarın 680’inde varışlar farklıydı. Yalnızca 96’sında aktarma hücrelerinin atımları değişti. Rezervler dolup buharlaşma tamamlandığında tüm tekrarlardaki ortalama mutlak fark enerji girişinde 0,146 mJ/kg, depolanan ısıda 0,091 mJ/kg ve suda 9,12 ng/kg oldu. Teğet kuvveti algılayan iki yolun maliyeti basınç deneyinden ayrı hesaplandı.

[Momentum değişimine dayanan bağımsız hesapta](tests/HoldWaveChecks.cs) 768 hücre zarı karşılaştırmasında ölçeklenmiş girdi farkı 6 × 10⁻⁸’in altında kaldı. [Pasifik papağancıklarının inişleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) sürtünme sorusuna esin verdi. [İnsan parmak ucundaki ölçümler](https://pmc.ncbi.nlm.nih.gov/articles/PMC6763843/) yön duyarlılığı için karşılaştırma sağlıyor. [Afrika grisi verileri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su alımını kapsıyor. Duyu kazançları, gecikmeler ve maliyetler varsayım. Bu hesap uçuş ve kavrama kontrolünden ayrı çalışıyor.

## Dal hızlanmaya devam edince

Parmak dalda kaymayı bıraktı, kısa süre tutundu ve yüzeye dik kuvvet azalınca yeniden kaydı. **Simülasyondaki 459 temasta bu son kayma, sinir uçlarına ulaşan atımların hiçbirini değiştirmedi.** Kuvvetin ilk temastan itibaren sürmesi ise 512 karşılaştırmanın 435’inde atımların gelişini değiştirdi. Dalın ne zaman ivmelendiği önemli.

**[İlk temastan sonra](src/DrivenSlip.cs).** [Yuvarlak dal hesabında](src/RoundEntry.cs) dal merkezinin ivmesi 3 ms sonra yön değiştiriyor. Temasla birlikte serbestçe hareket eden dalı, teğet doğrultusunda çekilmeye devam eden dalla karşılaştırıyoruz. Başlangıç hızı, temas noktası, dönüş hızı ve yüzeye dik kuvvetin zaman içindeki seyri aynı. Sürtünme sınırı, yüzeye dik kuvvetle sürtünme katsayısının çarpımı. Göreli hız sıfıra indiğinde bu kuvvet uygulanan ivmeye ayak uydurmaya yettiği sürece parmak kaymıyor. [Basınç hesabı](src/SurfaceBands.cs) aynı ahşap şeritten geri geçişi de izliyor. İlk temasın teğet düzlemini sabit tutuyoruz. Parmağın etkin olarak bükülmesini hesaba katmıyoruz.

**[İki karşılaştırma](tests/DrivenSlipStudy.cs).** Her satırda 512 yaklaşma ve her basınç bölgesinde 256 örnek noktası var. Önceki temaslardan öğrenilen sinyal kazancı her çiftte aynı. İlk sütun yaklaşma ivmesinin teğet doğrultusuna izdüşümü alınmadan önceki büyüklüğünü veriyor. Sonraki üç sütunda çekmeye devam edilen dalla serbest dalı karşılaştırıyoruz. Son sütunda yalnızca geç kaymanın etkisini ayırmak için kuvveti ilk tutunma anında kesiyoruz.

| İvme | Atımların gelişi değişti | Zamanlama sinyali işaret değiştirdi | Sinyaller için sağlanan enerjide ortalama mutlak fark | Geç kayma atımların gelişini değiştirdi |
|---|---:|---:|---:|---:|
| 4 m/s² | 435 | 79 | 1,436 mJ/kg | 459’da 0 |
| 16 m/s² | 483 | 90 | 2,361 mJ/kg | 393’te 3 |

Geç kayma mesafesi 4 m/s²’de ortalama 0,127 µm, 16 m/s²’de 6,35 µm oldu. Fark görülen üç diziden yalnızca ikisinde bölge başına 64 noktayla da fark çıktı. Geç kayma tek başına iki çözünürlükte de zamanlama sinyalinin işaretini değiştirmedi. İlk temastan başlayan 4 m/s² karşılaştırmasında rezervler dolup buharlaşma tamamlandığında ortalama mutlak fark depolanan ısıda 0,898 mJ/kg, suda 89,8 ng/kg oldu. Bu değerler varsayılan sinyal maliyetlerinden geliyor. Sürtünme kaybı ayrı hesaplanıyor.

[Bağımsız hesapta](tests/DrivenSlipChecks.cs) her temas için 32.768 zaman adımı kullanıldı. 256 temasta ölçülen en büyük konum farkı 8 × 10⁻¹² m’nin altında kaldı. Bu sonuç sayısal hesabı denetliyor. [Pasifik papağancıkları](https://pmc.ncbi.nlm.nih.gov/articles/PMC6684272/) parmak ve tırnak hareketlerini kondukları yüzeye göre ayarladı. [Afrika grisi ölçümleri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su alımını kapsıyor. Buradaki ivme, duyu eşikleri ve maliyetler iki çalışmadan da çıkarılamaz. Hesap uçuş ve kavrama kontrolünden ayrı çalışıyor.

## Dala ikinci ayak değdiğinde

İkinci ayağın bütün sinyallerini üç milisaniye geciktirdik. Her sinir ucunun gönderdiği darbeler, salım miktarları ve sonraki hücrelerin darbeleri aynı kaldı. Yine de iki ayağın ihtiyaç duyduğu başlangıç rezervlerinden **büyük olanı 130 çiftte azaldı, 54 çiftte arttı, 72 çiftte değişmedi**. Güç kaynaklarını ayırınca 256 çiftin hiçbirinde rezerv ihtiyacı değişmedi.

**[Güç paylaşımı](src/RefillPower.cs).** Modelde her ayağın kendi enerji deposu var. Depoları doldurabilecek güç başlangıçta eşit bölünüyor. Her milisaniyede iki ayak da kendi payı içinde, o anki etkinliğine göre mevcut açığını kapatacak kadar kapasite ayırıyor. Kullanılmayan kapasitenin yarısından diğer ayak kendi etkinliği ölçüsünde yararlanabiliyor. İki hesap da aynı anın başlangıç değerlerini kullanıyor. Yeni bir darbe kullanılabilir gücü en erken bir sonraki adımda artırabiliyor.

**[Kaymalı temaslar](tests/TwoFootSupplyStudy.cs).** Hareketli yuvarlak dallarda birbirinden bağımsız iki yerel yük kullandık. Önceki temaslardan öğrenilen sinyal kazancını sabit tuttuk. Tablo, her bölgede 64 noktadan örnek alarak farklı gecikmeleri eşzamanlı temasla karşılaştırıyor. İlk üç sayı daha büyük rezervin nasıl değiştiğini, son üç sütun 250 ms sonundaki ortalama farkları gösteriyor.

| Gecikme | Azaldı | Aynı | Arttı | Enerji girişi (mJ/kg) | Depolanan ısı (mJ/kg) | Su (ng/kg) |
|---|---:|---:|---:|---:|---:|---:|
| 1 ms | 119 | 83 | 54 | −0,0346 | +0,0096 | +4,78 |
| 3 ms | 130 | 72 | 54 | −0,0811 | +0,0243 | +12,17 |
| 6 ms | 131 | 71 | 54 | −0,1371 | +0,0440 | +21,98 |
| 17 ms | 133 | 69 | 54 | −0,2818 | +0,1087 | +54,33 |
| 41 ms | 185 | 48 | 23 | −0,6701 | +0,2606 | +130,30 |

3 ms gecikmede 205 çiftin enerji açığı henüz kapanmamıştı. Dolum gecikince buharlaşma da gecikti. Ölçüm bittiğinde modelde daha fazla ısı ve su kaldı. Seçilen katsayılarla J/kg cinsinden ısı farkı, mg/kg cinsinden su farkının iki katı. Dolum ve buharlaşma tamamlandığında iki fark da kayboldu. Bölge başına 256 noktaya çıktığımızda 3 ms satırında iki çift sınıf değiştirdi, üç sınıfın toplamları aynı kaldı.

**İkinci karşılaştırma.** 3 ms arayla temas tahmininden sonra yaklaşma sırasında ikinci dalın hızını değiştirdik. İlk ayağın sinyalleri aynı kaldı. Ortak güç kullanıldığında ilk ayağın rezerv ihtiyacı 256 çiftin 41’inde değişti. Ayrı kaynaklarda değişim olmadı. Yalnızca giriş hızlarını güncellemek 13, temas anını güncellemek 26, ahşapta temas edilen yeri güncellemek 23 değişime yol açtı. Bu etkiler örtüşüyor. [Bağımsız hesap](tests/TwoFootSupplyChecks.cs) 12.000 adımı ve yeni sinyal gelmezse iki ayağın da ne zaman dolacağına ilişkin 816 tahmini denetledi.

[Pasifik papağancıklarının](https://elifesciences.org/articles/46415) ayakları dala birkaç milisaniye arayla değdi. [Farelerde](https://pmc.ncbi.nlm.nih.gov/articles/PMC12415541/) etkinlik sırasında sinir uçlarındaki ATP ölçüldü. [Afrika grisi verileri](https://backoffice.biblio.ugent.be/download/1919373/1919759#page=3) günlük su tüketimini, [iki Avustralya papağanı türündeki veriler](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin buharlaşmayla su kaybını anlatıyor. Buradaki süreler, paylaşım kuralı ve maliyetler model varsayımları. Bu [ayrı hesap](src/ShearTrace.cs) Jako’nun konmasını ve dalı kavrayışını değiştirmiyor.

## Parmağın dala ilk değdiği yer

Ayak aynı yönde ve aynı mesafede kaydı. Yalnızca ilk anda parmağın altına gelen ahşap bölgesi değişti. **512 yapay temasın 43’ünde** [iki bölgenin sinirsel iletim sırasını gösteren işaret](src/RelayOrder.cs) tersine döndü. Bu yüzden konma tahmini güncellenirken yüzeydeki temas yerini de izlemek gerekiyor. Sinyalin tek başına tersine dönmesi, ayağın yön değiştirdiğini göstermiyor.

**[İlk teması bulmak](src/RoundEntry.cs)** için yuvarlak bir dalın enine kesitinde parmak ucunu sabit hızla hareket eden bir nokta olarak ele aldık. Dal merkezinin ivmesi 3 ms sonra yön değiştiriyor. Dönme nedeniyle yüzeyin merkeze göre hızı +0,06 veya −0,06 m/s. Yaklaşmanın son 10 milisaniyesini merkeze uzaklığın artıştan azalışa ya da azalıştan artışa geçtiği yerlerde bölüp içeri doğru ilk geçişi buluyoruz. Böylece iki ölçümde de dışarıda kalan bir parmağın aradaki temasını yakalayabiliyoruz. Temas anındaki bağıl hızı yüzeye dik ve teğet bileşenlere ayırıyoruz. Yarıçap ile açı değişiminin çarpımından yüzeyin dönerek aldığı yolu çıkarınca ahşap üzerindeki yer değişimini buluyoruz. [Darbe modeli](src/ObliqueContact.cs) bundan sonra ilk temasın teğet düzlemini kullanıyor. Sonraki eğrilik ve etkin kavrama bu hesaba girmiyor.

**[Tahmin ile karşılaştırma](tests/RoundEntryStudy.cs)** için ilk hesapta dal merkezinin sabit hızla ilerleyeceğini varsaydık. Güncellenmiş darbeyi iki kez hesapladık. Birinde yüzeyde ilk tahmin edilen bölgeyi koruduk, diğerinde temas edilen bölgeyi de güncelledik. İki hesapta temas anı, hızlar ve kuvvetler aynıydı. Desen dalın çevresinde 1,35 mm arayla 64 kez tekrarlanıyor. Birbirinden 0,25 mm uzaktaki iki basınç bölgesi on iki sinir ucuna sinyal gönderiyor. [Aktarım kazancı](tests/SiteGainStudy.cs) önceki temaslardan öğrenildi ve her karşılaştırmada sabit tutuldu.

| İvme büyüklüğü | Ortalama mutlak zaman farkı | Yüzeyde ortalama mutlak konum farkı | Darbe varışları değişti | Sıra sinyali değişti | İşaret tersine döndü |
|---|---:|---:|---:|---:|---:|
| 0,4 m/s² | 9,16 μs | 2,49 μm | 170 | 17 | 9 |
| 4 m/s² | 91,63 μs | 24,90 μm | 420 | 113 | 43 |

Her satırda bölge başına 256 noktadan örneklenen 512 çift var. 4 m/s² ivmede ortalama mutlak hız farkı yüzeye dik yönde 2,14 mm/s, teğet yönde 2,29 mm/s oldu. Zaman farkı iki yaklaşmayı karşılaştırıyor. Son üç sütun yalnızca ahşap üzerindeki konumun etkisini gösteriyor. Sinyalin belirmesi veya kaybolması da değişim sayılıyor. 4 m/s² ivmede eski konumu koruyunca ilk tahmine göre 76 fark gizlendi, 23 ek fark oluştu ve 14 örnekte üçüncü bir sonuç çıktı.

64 noktada ve 4 m/s² ivmede ilk tahminin her bir bileşenini ayrı ayrı güncelledik. Yalnızca hızlar değiştiğinde 89, yalnızca zaman değiştiğinde 30, yalnızca yüzey konumu değiştiğinde 115 sıra sinyali değişti. Üçünü birlikte güncellediğimizde 151 sinyal değişti. Bu etkiler örtüşüyor.

**[Örnekleme sıklığı](src/SurfaceBands.cs)** ikinci satırda sonucu etkiledi. Bölge başına 8, 64 ve 256 nokta kullanınca sırasıyla 123, 118 ve 113 değişim gördük. 256 noktada gördüğümüz **43 ters dönüşün tamamında** iki işaret de 64 noktadakiyle aynıydı. İlk satırda ise 9 ters dönüşten 7’si bu koşulu sağladı. [Bağımsız hesap](tests/RoundEntryChecks.cs) temas noktası bilinen 4.096 yaklaşmayı yeniden kurdu ve yüzeyin parmağa göre bağıl hızının kayma hesabına kesintisiz geçtiğini doğruladı.

**[Sinirsel enerji hesabında](src/RefillPower.cs)** ikinci satırdaki 318 çiftte gereken başlangıç enerjisi en az 0,1 mJ/kg değişti. Depo dolup ek buharlaşma tamamlandığında ortalama mutlak farklar enerji girişinde 0,809 mJ/kg, tutulan ısıda 0,506 mJ/kg ve suda 50,55 ng/kg oldu. Üç değer aynı model katsayılarından türedi. Her çiftte mekanik kayıplar eşitti.

[Sallanan tüneğe konan sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) ile [farklı yüzeylere konan Pasifik papağancıkları](https://elifesciences.org/articles/46415) üzerine çalışmalar, yaklaşma ve teması ayrı incelememize dayanak oldu. [Alex’in öğrendiği bir ilişkiyi yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) önceki deneyimi yeni örneklerde kullanmamıza fikir verdi. Desen, ivmeler ve sinir yanıtları Afrika grisi ölçümleriyle kalibre edilmemiş model varsayımları. Tüm yaklaşımlar yapay ve uçuş denetiminden bağımsız.

## Ayağın enerji deposu ne zaman doluyor

Ortalama güç aynı kalsa bile ayağın başlangıçta ihtiyaç duyduğu enerji değişebiliyor. [1.536 karşılaştırmanın 1.534’ünde](tests/RefillPowerStudy.cs) ikmal gücü önceki sinir etkinliğini 32 ms zaman sabitiyle izlediğinde, aynı ortalama gücü sürekli sunan modele kıyasla daha küçük bir depo yetti. Güç bir sonraki adımda hedefe ulaştığında **1.536 örneğin tamamında** 32 ms’lik yanıta göre daha az enerjiyle başlamak mümkün oldu.

Hareketli bir dal modelinde her yaklaşma aralığı için [512 çift kayma temasını](tests/RecontactChecks.cs) tekrarladık. Aynı ayağın iki bölgesi tek depoyu paylaştı. Her çift için sinir darbelerini ve sinaptik salım miktarlarını sabit tuttuk. Tablo, başlangıçta gereken en az enerjinin ortalamasını mJ/kg cinsinden gösteriyor. Son sütun 250 ms sonunda hâlâ açığı olan kayıtları sayıyor.

| Aralık | Sürekli tam güç | Sonraki adım | 32 ms yanıt | 32 ms modelinin sunduğu ortalamada sabit güç | Açık kalan kayıtlar, sonraki adım / 32 ms |
|---|---:|---:|---:|---:|---:|
| 32 ms | 4,510 | 7,342 | 10,011 | 11,580 | 58 / 58 |
| 64 ms | 3,633 | 5,011 | 6,861 | 8,056 | 41 / 45 |
| 128 ms | 3,597 | 4,156 | 5,789 | 6,096 | 187 / 214 |

**[Birer milisaniyelik adımlar](src/RefillPower.cs).** Her harcama o anda depoda bulunan enerjiden karşılanıyor. Yalnızca önceki açık kapatılabiliyor. Güç %25’ten başlıyor. Bir adımda 0,275 mJ/kg ve üzeri harcama hedefi %100’e çıkarıyor. Daha küçük harcamalarda artış orantılı. Güç bir sonraki adım için hedefe ya tek seferde ya da 32 ms zaman sabitiyle yaklaşıyor. Yalnızca kullanılan güç enerji hesabına giriyor. Sabit güç karşılaştırması için 250 ms’lik kaydın tamamını bilmek gerekiyor. [Bağımsız hesapla](tests/RefillPowerChecks.cs) 10.500 adımı ve yeni harcama olmazsa deponun kaç milisaniyede dolacağını gösteren 672 tahmini kontrol ettik.

**Tahminden sonra değişen yaklaşma.** Yaklaşma aralığı da yanıtın zaman sabiti de 32 ms iken ikinci yaklaşmadaki değişim, 512 çiftin 31’inde gereken enerjiyi en az 0,1 mJ/kg değiştirdi. Hızı ve temas anını ayrı ayrı değiştirince bu 31 örneğin 12’sinde yalnızca hız, 12’sinde yalnızca zaman bu eşiğe ulaştı. Üçünde her biri tek başına yeterliydi. Dördünde ancak ikisi birlikte etkiliydi. Başka yedi örnekte iki etki birbirini zayıflattı ve fark eşiğin altına indi. 128 ms aralıkta, yeni harcama olmazsa ölçüm sonrasında deponun dolması ortalama 6,74 ms daha sürecekti. Bu ortalamaya dolmuş depolar da dahil.

128 ms aralıkta yavaş yanıt veren model ölçüm sonuna kadar ortalama 0,165 mJ/kg daha az enerji kullanırken 0,252 mJ/kg daha fazla ısı ve 126 ng/kg daha fazla su tuttu. Yalnızca ek buharlaşmayı kaldırınca iki fark da yön değiştirdi (−0,041 mJ/kg ve −21 ng/kg). Seçtiğimiz katsayılar nedeniyle J/kg cinsinden ısı farkı, mg/kg cinsinden su farkının iki katı. İki değer tek bir tutarlılık kontrolü sağlıyor. Depo dolup ek buharlaşma tamamlandığında toplam maliyetler eşitleniyor.

[Fare sinapslarında](https://pubmed.ncbi.nlm.nih.gov/40916622/) etkinlik sırasında sinir ucundaki ATP azalabiliyor. [İki Avustralya papağanı türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcak ortamda metabolizma ve buharlaşma ölçülmüş. Buradaki güç sınırları, sinyal maliyetleri ve zaman sabitleri model varsayımları. Afrika grisinin ayak parmakları için karşılık gelen ölçümler elimizde yok. Hesap uçuş ve kavrama denetiminden ayrı çalışıyor.

## Bir önceki temasın izi

Simülasyondaki **512 kaymanın 508’inde** ikinci ölçüm sırasında on iki sinir ucuna da tek başına temastaki darbelerin aynısı, aynı anlarda ulaştı. Bu eşleşmelerin **222’sinde** aktarım hücrelerinin sıra sinyali değişti. Sinyal 150 kez kayboldu, 30 kez ortaya çıktı ve 42 kez yön değiştirdi. İlk temas tek başına bu 222 ölçüm aralığında hiçbir aktarım darbesi üretmedi.

**[İki teması nasıl ayırdık?](tests/RecontactChecks.cs)** Hareketli dalda iki basınç profili yüzey deseninin aynı noktasından başladı. [Önceden öğrenilen kazancı](tests/SiteGainStudy.cs) sabit tuttuk. İkinci yaklaşmanın hızı ve temas anı tahminden sonra değişebildi. İkinci yaklaşma başlarken yalnızca [sıra karşılaştırmasını](src/RelayOrder.cs) sıfırdan başlattık. 250 ms’lik kaydın sonuna kadar her sinir ucunu her milisaniyede karşılaştırdık. İlk paragraftaki sonuç 128 ms satırına ait. Yükleri ayrı bir geometride tanımladık. Uçuşa veya kavramaya komut vermedik.

| Yaklaşmalar arası süre | Aynı varışlar | Sinyal değişti | Yalnız salımla tekrarlanabildi | Kaymasız yuvarlanmada aynı varışlar | Yuvarlanmada sinyal değişti |
|---|---:|---:|---:|---:|---:|
| 32 ms | 0 | — | — | 0 | — |
| 64 ms | 143 | 77 | 75 | 177 | 20 |
| 128 ms | 508 | 222 | 222 | 509 | 74 |

**[Geçmiş nerede etkili oldu?](src/ShearTrace.cs)** Her sinir ucu elindeki kaynağın dörtte birini salıyor. Yeni karşılaştırmada aynı uca daha önce ulaşan darbeler toparlanmayı hızlandırıyor. Yerel etkinlik izi 40 ms zaman sabitiyle sönüyor. Her birim etkinlik temel toparlanma hızını (1/80 ms⁻¹) %25 artırıyor. İkinci aralığın salım miktarlarını geçmişi olmayan aktarım hücrelerine verdik. 128 ms’de sıfıra geçişler ve sıfırdan çıkışlar dahil tüm değişimler tekrarlandı. Kaymasız yuvarlanmadaki 74 değişimin tümünde varışlar aynıyken sinyal kayboldu. 32 ms’de ilk kayma tek başına 60 kez sıra sinyali üretti. Varışları eşleşen örnek bulamadık.

**İki ayrı karşılaştırma.** 222 değişimi hesaplarken iki temasla yalnız ikinci teması karşılaştırdık. İkisinde de toparlanma etkinliğe bağlıydı. Her iki teması da koruyup sabit toparlanmadan etkinliğe bağlı toparlanmaya geçtiğimizde 128 ms aralıkta 512 kayma sinyalinden yalnız 14’ü yön değiştirdi. İşaret tek başına güvenilir bir kayma göstergesi değil. Bu hesap Jako’nun normal duyularından ayrı çalışıyor.

**Hız ve maliyet.** 128 ms aralıkta ilk yükü sabit tutunca tahminden üç sapmayı yalnız hız, birini yalnız zamanlama, birini de ikisi birlikte açıkladı. 512 kayma çiftinde yeni toparlanma hesabıyla rezervi yenilemek için gereken ortalama enerji 20,983’ten 21,036 mJ/kg’a çıktı. Gecikmeli buharlaşma tamamlandığında modelde ek 0,033 mJ/kg ısı kaldı ve 3,31 ng/kg daha fazla su kaybedildi. Her hesap tek bir sinyal yolunun giderini bir kez içeriyor. [Bağımsız toplamlar](tests/SiteDiversityChecks.cs) etkinliğe bağlı toparlanmanın 36.000 kanal adımını doğruladı.

[Alex’in boyut karşılaştırmasını yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) öğrenilmiş bir değeri değişen koşullarda sınamaya ilham verdi. [Pasifik papağancıkları](https://elifesciences.org/articles/46415) ayak temaslarını yüzeye göre uyarladı. [Sıçan beyinciğindeki sinapslarda](https://pmc.ncbi.nlm.nih.gov/articles/PMC6793194/) toparlanmanın bir bileşeni kalsiyuma duyarlıydı. [Sinapsların enerji kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ile [Avustralya papağanlarında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı karşılaştırmalar sunuyor. Etkinlik izi, süreler ve maliyetler model varsayımları. Afrika grisi parmaklarına özgü ölçülerle kalibrasyon yapamadık.

## Ortalama iletim süresi aynı olan üç lif

Ayak iki kez aynı yönde kaydı. Sinyallerin zaman sırası tersine döndü. İletim süreleri 4, 2 ve 3 ms olduğunda **71 tersine dönüşün 41’inde** toplam enerji gideri de aynı kaldı. Yalnızca darbe sayısına veya toplam gidere baksaydık bu değişimleri kaçıracaktık.

**[Ne değişti](src/ShearTrace.cs)** — Duyarlılıkları 12, 24 ve 36 olan üç sinir ucuna farklı [iletim süreleri](src/PlantarAfferents.cs) atanabiliyor. Her uç kendi iletim kuyruğunu ve salım geçmişini tutuyor. Her iki ölçüm noktasında ve her iki sinyal yönünde aynı dağılım kullanılıyor. Normal gözlem yolunda süre 3 ms olarak kaldı. Süreleri yalnızca ayrı hesapta değiştirdik.

**[Hareketli dal](tests/FibreDelayStudy.cs)** — 16 dizinin her birinde [önceden öğrenilen kazancı](tests/SiteGainStudy.cs) sabit tuttuk. Her satırda 1,35 mm aralıklarla tekrarlayan yüzey deseni üzerinde aynı 1.024 kayma ve 1.024 kaymasız yuvarlanma temasını kullandık. Aktarım hücrelerinin darbe sırasını 250 ms sonunda okuduk. İlk iki sayı kayma yönüyle uyumu, kalanlar sıfır puanı gösteriyor. İşaret değişimi yalnızca 3 / 3 / 3 düzenine göre artıdan eksiye veya eksiden artıya geçişleri sayıyor. Kaymasız kontrolde her iki yönü de saydık. Tepe sütunu her kaymada gereken en düşük yerel enerji rezervinin ortalamasını veriyor.

| Duyarlılığa göre süreler (ms) | Aynı yön | Ters yön | İşaret değişimi | Bunlardan gideri aynı kalan | Kayma yokken sinyal | Tepe (mJ/kg) |
|---|---:|---:|---:|---:|---:|---:|
| 3 / 3 / 3 | 476 | 231 | 0 | 0 | 249 | 3,552 |
| 4 / 4 / 4 | 476 | 231 | 0 | 0 | 249 | 3,371 |
| 2 / 3 / 4 | 519 | 261 | 47 | 38 | 252 | 3,610 |
| 2 / 4 / 3 | 509 | 201 | 32 | 28 | 222 | 3,470 |
| 3 / 2 / 4 | 478 | 227 | 27 | 16 | 277 | 3,563 |
| 3 / 4 / 2 | 461 | 213 | 52 | 22 | 193 | 3,489 |
| 4 / 2 / 3 | 453 | 331 | 71 | 41 | 252 | 3,635 |
| 4 / 3 / 2 | 443 | 268 | 62 | 33 | 222 | 3,550 |

**Enerjiye ne zaman ihtiyaç duyuldu?** Üç lifin de iletim süresini 1 ms uzatınca son işaretler aynı kaldı. Temas bitmeden kayma yönüyle uyuşan sinyal sayısı 249’dan 184’e düştü. Darbelerin çıkış giderleri aynı anda, varış giderleri daha geç oluştu. Gereken rezerv 888 kaymada azaldı, 35’inde arttı. Bağımsız doğrulamada her iki harcama arasındaki toplamı hesapladık. Rezervin yenilenmesine yalnızca aradaki adımlarda izin verdik. Yenilenme ve buharlaşma tamamlandığında eşit süreli iki düzende de kayma başına ortalama ek enerji girişi 10,740 mJ/kg, depolanan ısı 6,713 mJ/kg, net su kaybı 671 ng/kg oldu. Model olaylara ve salım miktarına maliyet biçiyor. Akson uzunluğuna ayrı maliyet yüklemiyor.

**Tahmin sonrasında** 2 / 3 / 4 düzeninde sıfıra geçişler ve sıfırdan çıkışlar dahil 22 yaklaşmada son işaret değişti. Bunların dördünde yalnızca giriş hızını, on birinde yalnızca temas zamanını değiştirmek yeterliydi. Beşinde iki değişiklikten herhangi biri yetti. İkisinde ikisi birlikte gerekti. Üç ayrı yaklaşmada ise ikisi birlikte uygulanınca tek başına görülen fark kayboldu. Uçuş rotası ve kavrama değişmedi.

[Bağımsız hesap](tests/FibreDelayChecks.cs) 72.000 kanal adımını doğruladı. [Alex’in büyüklük karşılaştırmasını yeni koşullara taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) koşulları değiştirme fikrine kaynaklık etti. [Pasifik papağancıklarının inişleri](https://elifesciences.org/articles/46415), [tavukta ayak bileğinden gelen duyu lifleri](https://pubmed.ncbi.nlm.nih.gov/1436491/), [sinapsların enerji kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [Avustralya papağanlarında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı karşılaştırmalar sunuyor. İletim süreleri, duyarlılıkla eşleşmeleri ve giderler simülasyon varsayımları. Afrika grisinin ayak parmaklarına özgü ölçümlerle kalibre edilmediler.

## Sessizlik hatayı örttüğünde

[Yuvarlanan dalda](#parmağın-hangi-bölgesi-önce-sinyal-verdi) sonuç ilk bakışta daha iyiydi. Üç sinir ucunun duyarlılığı eşitken, kayma olmadığı hâlde 5.712 temasta yön sinyali çıktı. Duyarlılıkları birbirinden uzaklaştırınca bu sayı 432’ye düştü. Ancak kalan **6.912** temasın tamamında iki bölgeden en az birinin aktarım hücresi hiç atım üretmemişti.

**[Sinyal nerede değişti](tests/SiteDiversityStudy.cs)** Her bölgenin pozitif ve negatif kanallarında üçer sinir ucunun toplam kazancını sabit tuttuk. Her ucun zar gerilimi, iletim hattı ve salım geçmişi ayrı. Üçü [aynı aktarım hücresine bağlanıyor](src/ShearTrace.cs). Desen aralığı 1 mm iken her satırda 7.344 kayma ve 7.344 kaymasız yuvarlanma var. İlk dört sayı kayma sırasında 250 ms boyunca izlenen [sıra ölçüsüne](src/RelayOrder.cs) ait. İki bölge de etkin olsa bile yön belirsiz kalabiliyor.

| Kazançlar | Salım aynı yönde | Aktarım aynı yönde | Aktarım ters yönde | Bir bölge sessiz | Kaymasız temasta sinyal |
|---|---:|---:|---:|---:|---:|
| 24 / 24 / 24 | 7216 | 7216 | 124 | 4 | 5712 |
| 18 / 24 / 30 | 7344 | 5780 | 108 | 1408 | 3024 |
| 12 / 24 / 36 | 7344 | 2492 | 176 | 4624 | 432 |

**[Etkinlikten öğrenme](src/RelayGain.cs)** 16 koşuda önce duyarlılıkları eşit tutup 64 temas boyunca birim salım başına aktarım atımlarını ölçtük. Aynı yükleri en geniş duyarlılık farkıyla dört kez tekrarladık. Tamamlanan her 16 temastan sonra kazancı exp(0,25 × (E − A)/(E + A)) ile çarpıp 0,5–2 aralığında tuttuk. E beklenen, A gerçekleşen atım sayısı. Hareket yönü öğrenmeye girmedi. Ortalama kazanç 1,202’ye ulaştı. Duyarlılıklar değişmediğinde son kazanç birden en fazla 0,002 saptı.

**[Yeni yüzey ve yaklaşma hızları](tests/SiteGainStudy.cs)** Son öğrenilen kazancı sabitleyip bire ayarlanmış kazançla aynı yeni temaslar üzerinde karşılaştırdık. İki hesapta da en geniş duyarlılık farkını, 1,35 mm desen aralığını ve yeni başlangıç konumlarını kullandık. 1.024 kaymada doğru yön sayısı 458’den 476’ya, ters yön sayısı ise **34’ten 231’e** çıktı. 1.024 kaymasız kontrolde yanıltıcı sinyaller 137’den 249’a yükseldi. Etkinliğin toparlanması tek başına daha güvenilir bir kavramayı kanıtlamıyor. Hesap uçuş ve kararlardan ayrı çalışıyor.

Yenilenme ve buharlaşma sonrası kayma başına ortalama ek enerji 10,524’ten 10,740 mJ/kg’a, depolanan ısı 6,577’den 6,713 mJ/kg’a, su kaybı 658’den 671 ng/kg’a çıktı. Model atımları ve salımı hesaba katıyor. Sinyali yükseltmenin kendisine ayrı maliyet atanmadı. [Bağımsız hesap](tests/SiteDiversityChecks.cs) 24.000 kanal adımını doğruladı. Koşulları değiştirme fikri [Alex’in büyüklük karşılaştırmalarını yeni durumlara taşımasından](https://pubmed.ncbi.nlm.nih.gov/1935007/) geldi. [Ördek gagasındaki duyu sinirleri](https://pubmed.ncbi.nlm.nih.gov/29109250/), [hücre kültüründe sinaps gücünün düzenlenmesi](https://pubmed.ncbi.nlm.nih.gov/9495341/), [sinaps enerjisi](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [papağanlarda serinleme](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı konuları ele alıyor. Kazançlar, maliyetler ve öğrenme aralıkları Afrika grisinde ölçülmemiş model varsayımları.

## Parmağın hangi bölgesi önce sinyal verdi

**Kayma olmadan da zaman farkı oluşabiliyor.** Yüzey deseni 1 mm arayla tekrarlandığında, dalın kaymadan yuvarlandığı 7.344 yapay temasın 5.712’sinde parmağın iki bölgesi farklı sırada sinyal verdi. İki bölgedeki basınç farklarının zamana göre değişimi aynı biçimdeydi ama genlikleri farklıydı. Sinir hücresi eşiğinden önce sıra ölçüsü sıfırdı. Bölgeler eşiği farklı anlarda aşabildi.

[Yeni gözlemci](src/RelayOrder.cs) birbirinden 0,25 mm uzaktaki iki [basınç farkını](src/SurfaceBands.cs) karşılaştırıyor. Her bölgede pozitif kanaldaki aktarım atımlarından negatif kanaldakileri çıkarıyor. Her zaman çifti için çarpımı exp(−zaman farkı / 3 ms) ile ağırlıklandırıyor. Koordinatı büyük bölge önceyse sonucu topluyor, küçük bölge önceyse çıkarıyor. Eşzamanlı atımların katkısı sıfır. [Doğrudan toplamla](tests/RelayOrderChecks.cs) arasındaki fark 960 karşılaştırmada 10⁻¹⁰ altında kaldı. Gözlemci hareket yönünü girdi olarak almıyor.

**[Ayrı hareketli dal hesabı](tests/RelayOrderStudy.cs).** Her satırda 918 kayma temasını sekiz başlangıç konumunda ve aynı sayıda kaymasız yuvarlanma örneğiyle inceledik. Tabloda kayma pozitif yönde. Ters yönü ayrıca sınadık. İlk sayı yalnızca ayrılmadan önce tamamlanan adımları kapsıyor. Sonraki ikisi gecikmiş atımlarla birlikte 250 ms’yi kapsıyor. Son sütun kayma yokken iki yöndeki sinyalleri de sayıyor. Mutlak değeri 10⁻¹⁰ altındaki sonuçlar sıfır kabul edildi.

| Desen aralığı (mm) | Ayrılmadan önce aynı yön | 250 ms sonunda aynı yön | 250 ms sonunda ters yön | Kayma yokken sinyal |
|---:|---:|---:|---:|---:|
| 0,50 | 0 | 0 | 0 | 0 |
| 0,75 | 2508 | 6946 | 62 | 3264 |
| 1,00 | 3108 | 7216 | 124 | 5712 |
| 2,00 | 3088 | 6406 | 542 | 0 |

1 mm aralıkta kayma sürerken yalnızca **1.080** sonuç aynı yöndeydi. Kanal işaretlerini yok sayınca 250 ms sonunda iki yönde de 3.526 sonuç çıktı. Yarım milimetrede iki bölgedeki basınç değişimi tam zıttı ve sıra ölçüsü sıfır kaldı. 1 mm aralıktaki 4.896 karşılaştırmada, ilk tahminden sonra yaklaşma değişince sıfır dâhil son işaret 24 kez değişti. Değişkenleri ayrı ayrı incelediğimizde bu 24 örneğin 12’sinde yalnızca giriş hızı, dördünde yalnızca temas anı işareti değiştirdi. Dördünde iki değişkenden herhangi biri yeterliydi. Kalan dördünde ikisinin birlikte değişmesi gerekti.

**Maliyet ve sınırlar.** 1 mm aralıkta sırasıyla kayma ve kaymasız yuvarlanmada ek enerji 10,852 ve 9,984 mJ/kg, toparlanma sonrası depolanan ısı 6,783 ve 6,240 mJ/kg, su kaybı 678 ve 624 ng/kg oldu. [Ortak rezerv](src/ShearTrace.cs) her olayı bir kez karşılıyor. Sıra hesabına ayrıca maliyet atanmadı. Ölçek değiştirme fikri [Alex’in büyüklük karşılaştırmalarını yeni durumlara taşımasından](https://pubmed.ncbi.nlm.nih.gov/1935007/) geldi. [Pasifik papağancığı inişleri](https://elifesciences.org/articles/46415), [makaklarda dokunmayla hareket algısı](https://pmc.ncbi.nlm.nih.gov/articles/PMC2814823/), [sinaps enerjisi](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [Avustralya papağanlarında serinleme](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı konuları inceliyor. Mesafe, gecikme ve maliyetler Afrika grisinde ölçülmemiş model varsayımları. Bu ölçü uçuşu veya kavramayı yönetmiyor.

## Atımlar birbirine yakın mı uzak mı

Bir parmakta 61 ve 190. milisaniyede gelen iki atımla 100 ve 151. milisaniyede gelen iki atımın sayısı, iki yarıya dağılımı ve zaman toplamı aynı. [Önceki hesap](#kavrayışın-ortasında-bir-milisaniye) bu çiftleri ayıramıyordu. Jako’nun [basınç tahmini](src/GripRelay.cs) artık atımların zaman aralığının ortasına uzaklığının, 250 milisaniye sonra her parmağa düşecek yükü öngörmeye katkısını da öğreniyor.

**Bağ değiştiğinde** ilk 32 yapay örnekte aralıklı atımların geldiği parmaklar daha fazla yük taşıyordu. Sonra atımları aynı tutup yük dağılımını tersine çevirdik. İlk tahminin hatası 15,89 yüzde puana çıktı. **12 doğrulanmış güncellemeden sonra** daha basit tahminin 8 puanlık hatasının altına indi. 32 güncellemeden sonra 2,66 puana düştü. Bu süre, modelin bilgi sağlayan her güncellemede önceki kanıtın %95’ini korumasından kaynaklanıyor. Buradan bir papağanın öğrenme süresi çıkarılamaz.

**[Hareketli dalda yeni bir kavrayış](tests/GripQuadraticStudy.cs).** Ayrı bir hesapta [parmak devresine](src/PlantarAfferents.cs) her biri 30 ms süren iki basınç değişimi verdik. İki ayak arasındaki 32 yük değişiminde başlangıçlar 86 veya 146 ms aralıklıydı. İlk yeni kavrayışta yük her ayağın kendi parmakları arasında değişti. Bu kez aralıklar 80 veya 140 ms idi. Artış ve azalış atımlarının sayıları arasındaki fark, iki yarının farkı ve işaretli zaman toplamı iki örüntüde aynıydı. Tahminden sonra hareketli dal kesiti 450. milisaniyede ayağa ulaştı. Hızlı girişte temas hızı yavaş girişin beş katıydı. Tabloda 500. milisaniyede sekiz parmağın yük paylarındaki mutlak hataların toplamının yarısını iki aralık üzerinden ortaladık. Birim yüzde puan.

| Öğrenilen bağ | Giriş | Sayı ve doğrusal zaman | Zamanın karesi de hesaba katıldığında |
|---|---|---:|---:|
| Korundu | Yavaş | 4,77 | 2,78 |
| Korundu | Hızlı | 7,93 | 1,64 |
| Tersine döndü | Yavaş | 4,77 | 12,31 |
| Tersine döndü | Hızlı | 7,93 | 15,48 |

**[Kontroller](tests/GripQuadraticChecks.cs).** 1 ile 250 arasındaki *t* adımı için yeni ağırlık `3(2t − 251)² − 62499` ile orantılı. Ölçeklemeden sonra ağırlıkların karelerinin ortalaması bir. Basınç artışı ve azalışı zıt işaretlerle hesaba giriyor. İki tahminde de aynı geçmiş ve aynı düzenlileştirme kullanılıyor. 101 hesapta bağımsız QR çözümünden sapma 10⁻¹⁰’un altında kaldı. [Panel](src/CareReading.cs) yeni sinyal parmaklar arasında farklıysa iki hatayı karşılaştırıyor. Bellek oturum boyunca korunuyor. Aynı ölçümü tekrar okumak yeni örnek eklemiyor. Tahminler hareketleri yönetmiyor.

**Enerji ve dayanaklar.** Bağ korunduğunda, iki ayağın her birindeki üç asıl kanalın 500 ms boyunca toplam enerji ihtiyacı rezervin yeniden dolmasıyla birlikte yavaş ve hızlı girişte sırasıyla 6,221 ve 6,229 J/kg oldu. Gecikmeli buharlaşma tamamlandığında temel düzeyin üzerinde 3,888 ve 3,893 J/kg ısı depolandı, 0,3888 ve 0,3893 mg/kg su kaybedildi. Sabit ve etkinliğe bağlı toparlanma hesapları ayrı ayrı 4,843/4,851 ve 5,247/5,255 J/kg verdi. Bu seçenekler toplanmıyor. Aynı atımları bir kez hesaba katıyoruz. Tahmini hesaplamanın enerji maliyeti bilinmiyor.

Yeni örneğe aktarım fikri [Alex’in büyüklük karşılaştırmasından](https://pubmed.ncbi.nlm.nih.gov/1935007/) geldi. [Pasifik papağancıklarının inişleri](https://pubmed.ncbi.nlm.nih.gov/31385573/) ve [insan parmak uçlarındaki sinyallerin zamanlaması](https://pubmed.ncbi.nlm.nih.gov/14730306/) başka türlere ait. Zaman ölçeği, katsayılar ve enerji değerleri model varsayımları. Bu katsayılar için Afrika grisinden alınmış ölçümümüz yok.

## Parmağın altında ne değişiyor

[Dönen tünek hesabında](#yüzey-döndüğünde) kayma mesafesi iki katına çıktığı hâlde 918 çiftin tamamında teğetsel kuvvet aynı kalmıştı. Parmağın iki bölgesindeki basınç farkı bu kez kaymayı ayırt etmeye yarayabilir mi?

**[Yerel basınç sinyali](src/SurfaceBands.cs).** Yapay temasta iki bölge yüzeye dik yükü paylaşıyor. Birbirini izleyen şeritlerde toplam sabit kalırken yük dağılımı 80/20 ile 20/80 arasında değişiyor. Her milimetrede tekrarlanan desenin 0,25 mm uzunluğundaki bir bölümünde sekiz noktanın ortalamasını alıyoruz. Yüzey üzerindeki kayma mesafesinden her şerit geçişinin zamanını buluyoruz. Doku gerinimini ve zarın elektrik yükünü geçişten önce ve sonra ayrı hesaplıyoruz. Sinir modeli basınç farkını alıyor ve her milisaniyede eşikleri denetliyor. İki kanal gerinim farkının artış ve azalış hızlarına ayrı yanıt veriyor (kazanç 24, kuvvet ölçeği 40 N/kg). Kayma yönü aynı kalırken de sinyal işaret değiştirebiliyor.

**[Zamanlamanın katkısı](tests/SurfaceBandStudy.cs).** Her çift için sekiz başlangıç konumu kullandık. Aynı konumdan başlayan 7.344 karşılaştırmanın 7.212’sinde iletilen sinyallerin dizisi değişti. Bunların **3.666’sında her iki kanaldaki darbe sayısı aynıydı**. İlk fark 1.346 karşılaştırmada kayma bitmeden, bunlar da dahil olmak üzere 3.906 karşılaştırmada temas kesilmeden ortaya çıktı. Bu sayılar tamamlanmış iki kaydın karşılaştırmasına dayanıyor. Tek bir inişte erken uyarı alındığını göstermiyor.

Başlangıç konumlarını eşleştirince 918 çiftin 862’sinde denediğimiz her konumda farklı diziler çıktı. Konumları birbirinden bağımsız seçince 64 olası eşleşmenin hiçbirinde ortak dizi vermeyen **520 çift** kaldı. Ayrı bir kontrolde kayma mesafesiyle birlikte desen aralığını ve temas uzunluğunu da iki katına çıkardık. Çift başına bir konumda 918 sinir kaydı yeniden eşleşti. Devrede mutlak bir uzunluk ölçüsü yok.

**Ek sinyalin maliyeti.** Kısa ve uzun kaymalarda [yenilenme modeline](#ayak-daldan-ayrıldıktan-sonra-gelen-sinyal) göre ortalama enerji girişi sırasıyla 5,426 ve 5,876 mJ/kg, depolanan ısı 3,391 ve 3,672 mJ/kg, su kaybı 339,1 ve 367,2 ng/kg oldu. Bu değerler yalnızca ek kanal çiftini kapsıyor. [192 sayısal kontrolde](tests/SurfaceBandChecks.cs) doğrudan uzamsal örnekleme ile hesaplanan ölçeklenmiş zar akımından en büyük mutlak sapma 0,00001’in altında kaldı.

**Dayanak ve sınırlar.** [Pasifik papağancıklarının inişleri](https://pubmed.ncbi.nlm.nih.gov/31385573/) parmak yastığı ile tırnağı ayrı ele almamıza dayanak sağlıyor. [Rhesus maymunlarının parmak uçlarından alınan kayıtlar](https://pubmed.ncbi.nlm.nih.gov/24082087/) yüzey desenini ve tarama hızını sinyallerin zamanlamasıyla ilişkilendiriyor. Ölçeği değiştirme fikri [Alex’in büyüklük karşılaştırmasını yeni örneklere taşımasından](https://pubmed.ncbi.nlm.nih.gov/1935007/) geldi. Desen, zaman sabitleri ve maliyetler model varsayımı. Afrika grisinin parmağından alınmış ölçülerle kalibrasyon yapılmadı. Hesap uçuş ve kararlardan bağımsız.

## Yüzey döndüğünde

**Ayak ne kadar kaydı?** [918 yapay temas çiftinde](tests/RollingContactStudy.cs) kuvvet aynı kaldı. Ayağın ve eksenin son hızları iki koşulda da eşleşti. Yine de birinde ayak yüzey üzerinde **iki kat yol kaydı**. 250 milisaniye boyunca bütün duyu sinyalleri, sinapslardaki salımlar ve sonraki hücrelerin ilettiği darbeler aynıydı. Tek başına kuvveti daha hassas ölçmek bu çiftleri ayırt etmeye yetmezdi.

**[Hesap](src/ObliqueContact.cs).** Sabit bir teğet düzlemde dalın ekseni yer değiştirebilir, yüzeyi de eksenin çevresinde dönebilir. Kayma hızını bulmak için ayağın hızından eksenin hızını ve yüzeyin dönmeden gelen hızını çıkarıyoruz. İlk koşulda dönme kilitliydi. İkinci koşulda gövdeyle eşit kütleli dolu silindirin yüzeyi başlangıçta ayağa ters yönde 0,13 m/s hızla dönüyordu. İlk kayma hızı 0,13'ten 0,26 m/s'ye çıktı. Aynı itkinin hızda yarattığı azalma da iki katına çıktı. Teğetsel kuvvet aynı anda sona erdi. Sürtünmeyle kaybedilen enerji iki katına çıktı.

**Başlangıçta dönme yokken** silindiri yalnız sürtünmenin döndürmesine izin verdik. En geç temasın kesildiği anda kayma 918 örneğin 832'sinde durmuştu. Dönme kilitliyken bu sayı 526'ydı. Ek 306 duruşun ikisi tam ayrılma anına denk geldi. Geri kalan 304 örneğin 250'sinde itki değiştiği hâlde duyu uçlarının ürettiği darbeler bile aynıydı. Ortak bir tahminden sonra yaklaşma hızının değiştiği 612 karşılaştırmada dokuz aktarım dizisi değişti. Kaymanın durup durmadığına ilişkin sonucun değiştiği iki örnek de tam ayrılma sınırındaydı.

| Temas başına ortalama | Dönme kilitli | İlk dönüş hızı sıfır | Başlangıçta ters dönüş |
|---|---:|---:|---:|
| Kayma mesafesi (mm) | 1,098 | 0,747 | 2,196 |
| Sürtünme kaybı (mJ/kg) | 3,954 | 2,105 | 7,909 |
| Sinir iletimi için enerji girişi (mJ/kg) | 2,816 | 2,072 | 2,816 |
| İletimden kalan ısı (mJ/kg) | 1,760 | 1,295 | 1,760 |
| İletime bağlı su kaybı (ng/kg) | 176,0 | 129,5 | 176,0 |

Son üç satırda [önceki varsayımlarla](#ayak-daldan-ayrıldıktan-sonra-gelen-sinyal) rezervin dolmasını ve gecikmeli buharlaşmayı hesaba kattık. Sürtünme kaybını ayrı tuttuk. Kütle, eylemsizlik, sürtünme, geri sekme ve ilk hızların 729 birleşimini [bağımsız bir hesapla](tests/RollingContactChecks.cs) denetledik. Bu hesap etkin kavramayı ve yüzey eğriliğini kapsamıyor. Uçuş kararlarını etkilemiyor.

**Bilimsel dayanak.** Koşulları değiştirme fikri [Alex’in büyüklük karşılaştırmasını yeni örneklere taşımasından](https://pubmed.ncbi.nlm.nih.gov/1935007/) geldi. [Pasifik papağancıklarının inişlerinde](https://pubmed.ncbi.nlm.nih.gov/31385573/) parmak yastığı ile tırnağın katkıları ayrılıyor. [İnsan parmak ucundaki ölçümler](https://pubmed.ncbi.nlm.nih.gov/33884951/) yerel gerinim hızları için karşılaştırma sağlıyor. Bu araştırmalar Afrika grisinde bu devreyi ölçmüyor. Dönen yüzey ve bütün maliyetler model varsayımı.

## Ayak daldan ayrıldıktan sonra gelen sinyal

**918 yapay temasın 162’sinde** uygulanan kuvvetin ters yönüne duyarlı aktarım hücresi sinyal verdi. Bu atımların hepsi ayağın daldan ayrıldığı anda veya sonrasında geldi. Ayak hiç yön değiştirmedi. Teğetsel yük azalırken doku gevşedi. Bu sinyali geriye kaymayı düzeltme komutu olarak yorumlamak yanıltıcı olurdu.

**[Bir milisaniyenin içinde](src/ShearWave.cs).** Her milisaniyede kuvveti ortalamasında sabit tutan [önceki hesapta](#ayak-kaymayı-ne-kadar-erken-algılayabilir) bu tür 72 atım vardı. Yeni hesapta kayma sürtünmesi sona erene kadar [temas kuvvetinin](src/ObliqueContact.cs) yükselişini ve düşüşünü izliyoruz. Her aralıkta gerinimi ve hücre zarında biriken yükü hesaplıyor, akım yön değiştirdiği anda iki yönü ayırıyoruz. [Aktarım hücresi](src/ShearTrace.cs) eşiği yine milisaniyede bir kontrol ediyor. [Bağımsız sayısal hesapla](tests/ShearWaveChecks.cs) yapılan 1.280 karşılaştırmada ölçeklenmiş girdideki en büyük mutlak fark 10⁻⁸’in altında kaldı.

**[Hareketli dal](tests/ShearWaveStudy.cs).** Kazanç 24 iken kuvvetin seyrini izlemek, gerinim hızına duyarlı devrede 157 temasın atım zamanlarını veya sayısını değiştirdi. Bunların 147’sinde yalnızca ters yöndeki sinyal değişti. İlk ölçüm düzeninde aynı 20 temasta erken atım geldi. Ölçüm saatini sekiz farklı konuma kaydırınca 918 temasın 16’sında her seferinde erken atım görüldü. Yalnızca gerinimi izleyen devrede dokuz dizi değişti, erken atım gelmedi.

Aynı tahminden sonra ivmeyi değiştirdik. 612 karşılaştırmanın 15’inde gerinim hızı devresinin atım dizisi değişti. Giriş hızını ve ilk temas anını ayrı ayrı da değiştirdik. Beşinde yalnız hız, üçünde yalnız temas anı, yedisinde her biri tek başına fark yarattı. Kaymanın durup durmadığının değiştiği iki karşılaştırmayı iki devre de ayırt edemedi.

**Yinelenen yük.** Dokunun ve sinapsların durumunu koruyarak aynı kuvveti iki kez uyguladık. Her satır 306 eşleştirilmiş karşılaştırma içeriyor. Maliyetler, rezervlerin yenilenmesi ve gecikmeli buharlaşma tamamlandığında kg başına ortalamalar. Depolanan ek ısı ve ek su kaybı ortalama kuvvetle yapılan hesaba göre verildi. Son sütun, salınan miktara bakmadan her varışa sabit maliyet verildiğinde gözden kaçan enerji farklarını sayıyor.

| Başlangıçlar arası süre (ms) | Değişen atım dizisi | Ortalama kuvvetle maliyet (mJ) | Kuvvet eğrisiyle maliyet (mJ) | Ek ısı (mJ) | Ek su kaybı (ng) | Gözden kaçan fark |
|---:|---:|---:|---:|---:|---:|---:|
| 32 | 131 | 6,0042 | 6,3024 | 0,1864 | 18,64 | 19 |
| 64 | 70 | 5,1355 | 5,6108 | 0,2971 | 29,71 | 19 |
| 128 | 48 | 5,0127 | 5,5541 | 0,3384 | 33,84 | 0 |

Bir atımın çıkışına, varışına ve bir tam salıma ayrı ayrı 1/4096 J/kg maliyet verdik. Aktarım hücresinin bir atımı bunun yarısı. Yenilenme verimi %75. Bunlar model varsayımları. [Alex’in büyüklük ilişkilerini yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) koşulları değiştirme fikrine esin verdi. [Pasifik papağancıklarının ayak mekaniği](https://elifesciences.org/articles/46415), [insan parmak ucundan gelen sinyaller](https://elifesciences.org/articles/64679), [sinapsların enerji kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçekleri inceliyor. Hiçbiri bu devreyi Afrika grisinin ayağına göre ayarlamak için ölçüm sağlamıyor. Hesap uçuş ve karar süreçlerinden ayrı çalışıyor.

## Ayak kaymayı ne kadar erken algılayabilir

[Önceki hesapta](#ayak-dal-boyunca-kayarken) ilk aktarım atımlarının hepsi geç gelmişti. Bu kez 918 yapay temasta dal boyunca etkiyen kuvveti yönüyle birlikte [iki devreye](src/ShearTrace.cs) verdik. Biri dokunun gerinimine, diğeri gerinimin değişim hızına duyarlı. En yüksek kazançta ikinci devre **20 temasta** kayma sürerken atım üretti. En büyük zaman farkı **1,51 ms** idi. Yalnızca 12 örnekte en az bir milisaniye kaldı. Bu 20 örneğin ikisinde kayma en geç ayrılma anında durdu. Diğer 18’inde ayak daldan ayrılırken hâlâ kayıyordu. Erken gelen atım tek başına güvenli kavramayı göstermiyor.

**[Eş koşullarda karşılaştırma](tests/ShearStudy.cs).** Ortadaki sütunlarda önce yük yönünde atım gelen temas sayısı, sonra bunların kaçında atımın kayma bitmeden geldiği yazıyor. Maliyet iki yönü ve enerji rezervinin yenilenmesini kapsıyor. Her satır 918 temasın tamamını içeriyor. Burada iki devre de akımı her adımın süresi boyunca topluyor. Önceki beş kanallı karşılaştırmada akım adımın sonunda ölçülüyor ve diğer kanalların maliyeti de hesaba katılıyordu. Bu yüzden iki çalışmanın maliyetlerini ayrı gösterdik.

| Kazanç | Gerinim, toplam / erken | Değişim hızı, toplam / erken | Ortalama mJ/kg, gerinim / değişim hızı |
| ---: | ---: | ---: | ---: |
| 6 | 0 / 0 | 0 / 0 | 0 / 0 |
| 12 | 0 / 0 | 186 / 0 | 0 / 0,627 |
| 24 | 622 / 0 | 673 / 20 | 2,095 / 2,510 |

**Ölçüm zamanı.** Ölçüm saatini milisaniyenin sekizde biri kadar adımlarla kaydırdık. Sekiz farklı konumda 26 temasta en az bir kez, yalnızca 15’inde her seferinde erken atım geldi. İlk saat ayarında ve 24 kazançta, doku gevşerken değişim hızına duyarlı devre 72 temasta ters yönde de atım üretti. Ayak hiç yön değiştirmedi. Tahmin sonrası ivmeyi değiştirdiğimiz 612 karşılaştırmanın beşinde ileri yöndeki atım sayısı değişti. Bunların hiçbiri kaymanın durup durmadığının değiştiği iki örnekle örtüşmedi.

**[Yük yinelendiğinde](tests/ShearChecks.cs).** Ardışık iki kuvvet darbesinde sinaps hesaplarının ikisine de aynı çıkış ve varış zamanlarını verdik. %25 kullanım ve 80 ms toparlanma süresiyle ikinci aktarım yanıtı gecikti. 32 ms arayla 306 çiftin 112’sinde, 64 ms arayla 123’ünde gecikme oldu. En büyük gecikme 2 ms idi. 128 ms arayla 123 çiftte salım hâlâ azalmıştı ama hiçbirinde aktarım zamanı değişmedi. Her aralıkta iki hesabın toplam atım sayısı, rezerv yenilendikten ve gecikmeli buharlaşma tamamlandıktan sonraki enerji, depolanan ısı ve su dengesi aynıydı. Model her olay için maliyet hesaplıyor. Salım miktarına ayrı bir maliyet yüklemiyor.

**Varsayımlar.** Kilogram başına yönlü kuvveti 40 N/kg’a bölerek *u* girdisini elde ettik. Gerinim *s* için 12 ms × *ds/dt* = *u* − *s*. Devreler *s* veya *u* − *s* değerinin iki yönünü ayırıp 10 ms zaman sabitli hücre zarında biriktiriyor. Her yönde üç özdeş sinir ucu, 3 ms iletim gecikmesiyle tek bir aktarım hücresini besliyor. Bu ayrı hesap hiçbir hareketi yönetmiyor. [Pasifik papağancıklarının inişi](https://elifesciences.org/articles/46415), [ördek gagasındaki hızlı uyum sağlayan alıcılar](https://pmc.ncbi.nlm.nih.gov/articles/PMC1350217/), [insan parmak ucunda gerinim hızı](https://elifesciences.org/articles/64679) ve [sıçanın işitme yolunda sinaps toparlanması](https://pmc.ncbi.nlm.nih.gov/articles/PMC2278747/) farklı karşılaştırmalara dayanak sağlıyor. Bu çalışmaların hiçbiri kullandığımız değerleri Afrika grisinin ayak parmağında ölçmüyor.

## Ayak dal boyunca kayarken

**Kaymanın ne zaman durduğunu yalnız basınçtan anlayabilir miyiz?** [306 yapay yaklaşmanın](tests/SlipSignals.cs) her birinde dala dik kuvvetin zaman içindeki değişimini sabit tuttuk. **294 çiftte** sürtünme katsayısı 0,2 iken ayak daldan ayrılırken hâlâ kayıyordu. Katsayı 0,6 iken kayma en geç ayrılma anında durdu. Kayma dursa bile ayak geri sekebilir.

| Sürtünme | 306 temasta ayrılma anına kadar duran kayma | Ortalama kayma (mm) | Ek aktarım atımı gelen temas | Ek sinyalin ortalama enerji maliyeti (mJ/kg) |
| ---: | ---: | ---: | ---: | ---: |
| 0,2 | 6 | 1,482 | 40 | 0,404 |
| 0,4 | 220 | 1,014 | 276 | 2,789 |
| 0,6 | 300 | 0,798 | 306 | 3,092 |

**Devrenin kaçırdığı an.** Beş [ayak tabanı kanalından](src/PlantarAfferents.cs) oluşan ikinci bir gruba, dala paralel kuvvetin büyüklüğünü 1 ms boyunca ortalayıp 40 N/kg’a bölerek verdik. 294 çiftin 34’ünde her kanalın atım sayısı aynıydı. İlk atımın zamanı bu 34 çiftin tamamını sonradan ayırmaya yetti. Toplam 918 temasın 296’sında ek aktarım atımı gelmedi. İlk atımların 622’si de en erken kayma bittiği anda geldi. Bunların 514’ünde ayak daldan ayrılma anına ulaşmıştı. Bu sinyal aynı kayma sürerken uyarı veremedi.

**Tahminden sonra hız değişince.** [Yaklaşma hesabında](tests/ReturnedRailChecks.cs) 17 dik hız (0,17–0,33 m/s), iki öngörülen temas zamanı (4 ve 7 ms) ve üç geri sekme katsayısı (0,25, 0,5 ve 1) kullandık. Sabit hızlı 102 yaklaşmanın her birine başlangıç ivmeleri zıt yönde ve 0,4 m/s² büyüklüğünde iki örnek ekledik. İvme 3 ms sonra yön değiştirdi. Üç yüzeydeki 612 karşılaştırmanın ikisinde kaymanın durup durmadığı değişti. Başka iki örnekte ek atım sayısı değişti. Hesaba, kaymanın tam ayrılma anında durduğu sınır durumu da dahil.

**[Fizik hesabı](src/ObliqueContact.cs).** Eşit kütleli iki cisim serbestçe hareket ediyor. Başlangıçta dal doğrultusundaki hız farkı 0,13 m/s. Bağıl hız veya dik kuvvet sıfırlanana kadar sürtünme kaymayı yavaşlatıyor. Kütle oranını ve yönü de değiştiren [bağımsız hesapta](tests/SlipChecks.cs) 252 örnekte farklar 7 × 10⁻⁹ m/s ve 3 × 10⁻¹¹ m altında kaldı. Sürtünme kaybını ayrı tuttuk. Atımın çıkışı, varışı ve aktarım hücresinin ateşlenmesi sırasıyla 1, 2 ve 0,5 birim enerji harcıyor. Bir birim 1/4096 J/kg, rezerv yenileme verimi %75. Bu örnekte rezerv yenilenip gecikmeli buharlaşma tamamlandığında her ek joule metabolik enerji için 0,625 J ısı depolanıyor ve 0,0625 mg su kaybediliyor.

**Kanıtın sınırı.** [Pasifik papağancıkları](https://elifesciences.org/articles/46415) ayak yastıkçıklarını ve tırnaklarını birlikte kullanıyor. [Sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) deneyde sallanan tüneğe kondu. [İnsan parmak ucundaki ölçümler](https://elifesciences.org/articles/64679) doku şekil değişiminin zamanını incelemeye gerekçe sağlıyor. [İki Avustralya papağanı türündeki ısı ve buharlaşma çalışması](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedeni ele alıyor. Buradaki duyu eşlemesi ve sayılar model varsayımı. Ayrı hesapta tırnak, dönme ve etkin kavrama yok. Uçuşa veya kavramaya komut vermiyor. Afrika grisinde ölçülmüş bir tepki süresi sunmuyor.

## Yük ölçümünden önceki ilk sinyal

**Aktarma hücresi ne zaman ateşledi?** [20 yapay inişte](tests/PadDoseStudy.cs) her ayağı, yastıkla dalın ilk kez örtüştüğü gözlemden ilk yük ölçümüne kadar izledik. 40 ayağın 15’inde iki hesapta da bu aralıkta aktarma atımı yoktu. Diğer 25 ayakta iki hesap da atım verdi. İlk atım on ayakta aynı anda kaldı, **15 ayakta bir milisaniye daha geç** geldi. İniş pozları ve basınç değerleri aynıydı. Modelde temas iki gözlem arasında başlamış olabilir.

**Bir milisaniyenin içinde.** [Deri modeli](src/PadOnset.cs) eskiden son akım değerini bütün milisaniyeye yayıyordu. Şimdi [devre](src/Cognition.cs), parmak yastığı biçim değiştirirken pozitif akımın zara katkısını süre boyunca hesaplıyor. Geç yükselen akımın zarı yüklemek için daha az zamanı var. Adım bitmeden sönen kısa bir akım da iz bırakabiliyor. Eşik hâlâ milisaniyede bir kontrol ediliyor.

Sabit girinti derinliğine *h*, başlangıçtaki şekil değişimine *s*, ona uyum sağlayan referansa *r* diyelim. *a* = 1,25(*s* − *h*) için *t* milisaniye sonra fark *a* exp(−*t*/12) + (*s* − *r* − *a*) exp(−*t*/60) olur. [Hesap](src/PlantarAfferents.cs) işaretin değiştiği anda aralığı bölüyor. Önceki katkıların 10 ms zaman sabitiyle sönmesini hesaba katıyor. 4.096 kısmi aralıkta normalize edilmiş yük ile bağımsız [Runge–Kutta çözümü](tests/PadDoseChecks.cs) arasındaki fark 4 × 10⁻¹²’nin altında kaldı.

**Ayrı bir hareketli dal modeli.** Aynı ilk tahminden sonra iki hareket de 100 ms’de teğet noktaya ulaştı. Biri o anda diğerinden beş kat hızlıydı. On hareket süresini yirmi derinlikle eşleştirdik. Hareket sırasında ölçümler birer milisaniye arayla ve tabloda belirtilen gecikmeyle geldi. Dal iki durumda da 200,25 ms’de geri çekildi. Her satır 250 ms süren 400 izi kapsıyor. Sayılarda önce adım sonu hesabı, sonra süre boyunca yapılan hesap yer alıyor.

| Gecikme | Duyusal atım | Aktarma atımı | Aktarma zamanı veya sayısı değişen iz | Aktarma sayısı değişen iz |
|---|---:|---:|---:|---:|
| 0 ms | 10.252 → 10.248 | 2.165 → 2.167 | 275 | 38 |
| 0,75 ms | 10.196 → 10.194 | 2.161 → 2.167 | 280 | 26 |

**Enerji, ısı ve su.** İlk satırda rezervi yenilemek için gereken tahmini enerji 155 izde arttı, 138 izde azaldı. Tam uçuşların 20’sinde de azaldı. Ortalama azalma 0,00830 J/kg oldu. İki saniye sonunda ortalama depolanan ısı 0,00622 J/kg daha düşük, su dengesi 0,00000207 mg/kg daha yüksekti. Her [hesapta](tests/SkinSeriesChecks.cs) tek deri modeli ve aynı iki eklem sinyali var. Yenileme hesabına henüz karşılanmamış enerji de dahil. Isı ve su değerleri gözlem sonuna ait. Karşılaştırma hareketleri ve rezervleri değiştirmiyor.

[Alex’in boyut ilişkisini yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) ikinci bir geometride karşılaştırma fikrini verdi. Doku için [ördek gagasındaki kayıtları](https://pubmed.ncbi.nlm.nih.gov/36607222/) inceledik. [Sallanan tüneğe konan sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/), [sinapslarda enerji kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı sorulara ışık tutuyor. Zaman sabitleri, eşikler ve maliyetler model varsayımları. Afrika grisinin ayağında bu sinyallerin karşılıklarını gösteren ölçümler elimizde yok.

## Kavrayışın ortasında bir milisaniye

Dört sinir atımını bir milisaniye ileri kaydırdık. İçlerinden biri [önceki hesabın](src/GripRelay.cs) kullandığı 125 milisaniyelik iki yarının sınırını geçti. Bir parmak grubuna düşeceği tahmin edilen basınç payı **3,998 yüzde puan** değişti. Yeni zaman hesabında aynı kaymanın etkisi **0,091 yüzde puan** oldu. Bu fark tahmine ait.

**[Devre nasıl öğreniyor?](src/GripForecast.cs)** İki hesap da sekiz parmağın ortak kullandığı ikişer katsayı öğreniyor. İlk girdi basınç artarken ve azalırken oluşan atım sayılarının farkı. İkinci girdi için eski hesap atımın zamanına göre −1 veya +1 ağırlık kullanıyor. Yeni hesapta 1 ile 250 arasındaki *t* milisaniyesinin ağırlığı (2 × *t* − 251) × √(3 / 62499). Her ana eşit olasılıkla düşen tek atım için iki ölçekte de ortalama sıfır, karelerin ortalaması bir. Her parmağın değerinden sekiz parmağın ortalamasını çıkarıyoruz. [Ayak tabanı devresinin](src/PlantarAfferents.cs) atım zamanları modelde hesaplanıyor. Kareler arasındaki basınçlar ara değer olabiliyor.

İki hesap da 250 ms sonra basınç paylarının nasıl değişeceğini tahmin ediyor. Bilgi taşıyan her örnekte önceki ağırlığın %95’i korunuyor. Ridge katsayısı bir. Öğrenmek için sonucu daha sonraki bir ölçümün doğrulaması gerekiyor. [Panel](src/CareReading.cs) atımlar parmakları ayırt etmeye yetmediğinde bunu belirtiyor. Modelin parmak geometrisiyle yükü iki ayak arasında 500 ms dönemli bir sinüs eğrisine göre değiştirdik. Eşit dağılım çevresinde 0,22 genlikte zamanlama için örnek oluşmadı. 0,45 genlikte beş örnek oluştu. Son tahminde hata önceki dağılımı koruyunca 35,03, iki yarıyla 17,29 ve doğrusal zaman ağırlığıyla 17,42 yüzde puandı.

**[Hareketli destek](tests/GripMomentChecks.cs).** İki ayak arasında yük aktarımı olan 32 yapay kavrayıştan sonra sinyali her ayağın iki parmağına taşıdık. Atım dizileri 35 veya 95 ms’de başladı. Dört atımın tamamı ilk yarıya düştü. 250 ms’deki tahminden sonra ayrı bir dal kesiti hareket etti ve 450 ms’de temas başladı. Basınç payındaki değişimi, ölçeklenmiş temas derinliğinin onda biri olarak aldık. Bir giriş hızı diğerinin beş katıydı. Hata, sekiz payın mutlak farkları toplamının yarısı. Tabloda 500 ms’deki iki zamanlamanın ortalama hatası yüzde puan olarak veriliyor.

| Yeni tutuşta ilişki | Giriş | Son dağılım | İki yarı | Doğrusal ağırlık |
|---|---|---:|---:|---:|
| Korundu | Yavaş | 4,766 | 4,766 | 3,202 |
| Korundu | Hızlı | 7,930 | 7,930 | 0,038 |
| Tersine döndü | Yavaş | 4,766 | 4,766 | 12,733 |
| Tersine döndü | Hızlı | 7,930 | 7,930 | 15,897 |

**İlişki tersine dönünce hata büyüdü.** İlk paragraftaki ayrı karşılaştırmada öğrenme sırasında atımlar 35 ve 210 ms’de, ardından 125 ve 126 ms’de başladı. Orta sınırdaki değişimin yumuşaması her koşulda daha doğru tahmin sağlamıyor.

**Enerji ve sınırlar.** Üç özgün kanalda [aynı sinyallerin maliyetini bir kez hesapladık](tests/PadConductionChecks.cs). Dört satırda da depoların yeniden dolması ortalama 6 J/kg gerektirdi. Dolum ve gecikmeli buharlaşma tamamlandığında temel düzeye göre depolanan ısıya katkı +3,75 J/kg, su dengesine katkı −0,375 mg/kg oldu. Tahmin hesaplarının kendisine metabolik maliyet atamadık.

[Pasifik papağancıkları](https://pubmed.ncbi.nlm.nih.gov/31385573/) parmak ve tırnak hareketlerini yüzeye uyarlıyor. [Sevda papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan tüneklerde incelendi. [İnsan parmak ucunda yapılan ölçümler](https://pubmed.ncbi.nlm.nih.gov/14730306/) ilk atımların zamanının bilgi taşıyabildiğini gösteriyor. [Serinleme ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) Avustralya’daki iki papağan türüne ait. [Alex’in büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) aktarım sorusuna esin verdi. Zaman ağırlığı ve maliyetler Afrika grisinin ayağında doğrulanmamış sayısal varsayımlar. Gözlem devresi parmakları oynatmıyor, uçuşu değiştirmiyor.

## Boyun iki ölçüm arasında gevşerken

Gaga bir kenara değdiğinde boyun esniyor. Kenar çekilince boyun dinlenme konumuna dönüyor. Daha o konuma ulaşmadan duyu sinyali yön değiştirebiliyor. Çünkü yer değiştirmeyi karşılaştırdığımız referans da hareket ediyor.

[Boyun duyusunu izleyen devre](src/NeckAfferents.cs) eskiden bir milisaniyenin son değerini sürenin tamamına uyguluyordu. Şimdi ölçülen her aralığın katkısını hesaplıyor. Konum sabitken referansla arasındaki fark 60 ms zaman sabitiyle sönüyor. Serbest gevşemede başlangıçtaki yer değiştirme *x*, referans *r* ve milisaniye cinsinden süre *t* için bu fark 6 × *x* exp(−*t*/50) − (5 × *x* + *r*) exp(−*t*/60). Fark en fazla bir kez işaret değiştirebiliyor. O noktada süreyi ikiye bölüp her yönün katkısını 10 ms zar zaman sabitiyle ayrı hesaplıyoruz. Atım ve sinaps hesabı yine tam milisaniyelerde ilerliyor.

**[Bağımsız kontrol](tests/NeckDoseChecks.cs).** Sıfırdan 62 geçişte her milisaniyeyi 1.024 adıma bölen sayısal çözüm iki yönün katkısını doğruladı. İkinci hesap iki ekseni yarım saniye izledi. Yinelenen ölçümler ve aynı andaki düzeltmeler hiçbir atımı veya salım miktarını değiştirmedi. [Panel](src/CareReading.cs) önce gözlem başladığından beri biriken atımları gösteriyor. Yeterli veri oluşunca yalnızca son 250 tam milisaniyedeki atımları gösteriyor.

**Hareketli destek.** Ayrı bir geometride hareketli destek gagayı sabit bir kenara yaklaştırdı. Boynun pasif esnemesini [temas hesabından](src/HeadContact.cs) aldık. Ortak bir başlangıç tahmininden sonra iki yaklaşma aynı temas noktasına ulaştı. Birinin giriş hızı diğerinin beş katıydı. On hareket süresini yirmi derinlikle eşledik ve ardından desteği geri çektik. Her satır eski ve yeni hesabı 250 ms süren aynı 400 kayıtta karşılaştırıyor.

| Ölçüm aralığı | Gecikme | Aktarım dizisi değişen | Atım sayısı değişen | Toplam aktarım atımı |
|---|---:|---:|---:|---:|
| 1 ms | 0 ms | 81 | 25 | 508 → 529 |
| 1 ms | 0,75 ms | 161 | 26 | 512 → 526 |
| 5 ms | 0,75 ms | 153 | 27 | 499 → 512 |
| 25 ms | 0,75 ms | 178 | 22 | 400 → 420 |

Ölçümler tam milisaniyeye denk geldiğinde bile değişen sinyalin süre boyunca katkısı ile son değeri farklı çıktı. 1 ms aralık ve 0,75 ms gecikmeyle depoların yeniden dolması için gereken enerji ortalama 0,283 mJ/kg arttı. 250 ms sonunda depolanan ısı ortalama 0,193 mJ/kg arttı, su dengesi 9,55 ng/kg düştü. Solunumun 40 ms geciktiği modelde kalan dolum ve buharlaşma tamamlandığında 60 kayıtta su farkı yön değiştirdi. 200 çiftin 20’sinde hangi yaklaşma hızının daha çok enerji gerektirdiği değişti. Bunlardan yalnızca birinde fark iki hesapta da en az 0,1 mJ/kg oldu.

**Sınırlar.** [Afrika grisi anatomisi üzerine çalışma](https://pubmed.ncbi.nlm.nih.gov/37253450/) gagadaki sinirleri ve papillaları inceliyor. [Güvercin deneyleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC5633612/) başın yer değiştirmesiyle dönmesini ayrı ele alıyor. [Alex’in büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) aynı ilişkiyi farklı örneklerde inceleme fikrine esin verdi. [Sinapsta enerji](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [papağanlarda buharlaşmayla serinleme](https://pubmed.ncbi.nlm.nih.gov/29440360/) maliyet hesabına dayanak sağlıyor. Bu araştırmalar burada kullanılan boyun parametrelerini veya dönüşüm katsayılarını vermiyor. Devre izdüşümdeki yer değiştirmeyi okuyor. Basıncı ölçmüyor, niyet çıkarmıyor ve duruşa karışmıyor.

## Bir milisaniyede iki yön

Modelde bacak eklemi 10,99 ms’de 90°’den 180°’ye açıldı. Eski hesap yeni açıyı 10 ms’den itibaren geçerli sayıyor ve 11 ms’de iki fazla duyu atımı üretiyordu. Gerçek ölçüm zamanıyla ilk yeni atımlar 12 ms’de geldi. Bu büyük açı değişimini hesabı sınamak için kullandık.

**İki zaman sabiti.** [Eklem gözlemcisi](src/HockAfferents.cs) ölçülen her açıyı sonraki ölçüme kadar koruyor. Bir milisaniyenin her parçasında açılma ve kapanma sinyallerini o milisaniyenin başlangıcındaki referansa göre hesaplıyor. Toplamadan önce her yönün pozitif kısmını ayrı alıyor. Değişim milisaniyenin *p* kadarı geçince olursa önceki açının zar girdisindeki payı (exp(*p*/10) − 1) / (exp(1/10) − 1) oluyor. Daha yavaş değişen referans ise açıları 60 ms zaman sabitiyle izliyor. Atım ve iletim hesabı yine milisaniyede bir ilerliyor. Aynı andaki düzeltme süre eklemiyor.

**[Hareketli dal](tests/AngularExposureChecks.cs).** Ayrı bir geometride, temastan sonraki radyal yer değiştirmeyi parmak yastığının sıkışması ile kalça ve ayak arasındaki mesafenin kısalmasına eşit paylaştırdık. İki bacak parçasının boyu aynı kaldı. Ortak bir başlangıç tahmininden sonra iki yaklaşma aynı temas noktasına biri diğerinin beş katı olan hızlarla ulaştı. 200 çiftte deri ölçümlerinin zamanını sabit tuttuk. Yalnızca eklem açısını önceki adıma çekmekle kendi zamanında kullanmak arasındaki farkı ölçtük.

| Ölçüm aralığı | Gecikme | Aktarım dizisi değişen / 400 | Atım sayısı değişen / 400 | Üç ayrı alt sınırda enerji sırası değişen / 200 |
|---|---|---:|---:|---:|
| 1 ms | 0,25 ms | 34 | 2 | 23 / 11 / 2 |
| 1 ms | 0,75 ms | 117 | 8 | 51 / 21 / 13 |
| 5 ms | 0,75 ms | 116 | 8 | 35 / 9 / 5 |
| 25 ms | 0,75 ms | 102 | 0 | 16 / 3 / 1 |

Son sütunda önce 10⁻¹⁰ J/kg toleransla sıralamanın kaç kez tersine döndüğünü saydık. Sonra enerji farkının **iki hesapta da** en az 0,1 ve 1 mJ/kg olmasını istedik. 1 ms aralık ve 0,75 ms gecikmeyle toplam aktarım sayısı 498’de kaldı. Depoları doldurma maliyetindeki mutlak farkın ortalaması 0,515 mJ/kg oldu. Gecikmeyi koruyunca 250 ms sonunda depolanan ısı ortalama 0,0236 mJ/kg, su dengesi 2,32 ng/kg daha düşüktü. Kalan dolum ve buharlaşma tamamlandığında 130 yaklaşmada su farkı yön değiştirdi. [Ayrı hesapta](src/SkinSeries.cs) solunum gecikmesi 40 ms.

**[Yirmi yapay uçuş](tests/HockReturnChecks.cs).** İki gözlemci aynı basınç ölçümlerini alıp aynı anlarda tahminde bulundu. 0,75 ms gecikme ve 25 ms ölçüm aralığında sekiz uçuşta bacaklar arasındaki sinyal farkı değişti. Hiçbir tahmin değişmedi. [Yerel uçuş modeli](src/BirdMotion.cs) iki saniyelik bir rotada sol ayağın temasını zaten [44 ms erkene](src/FlightMotor.cs) alıyor. Yirmi uçuşta da ilk ölçülen yükün tamamı sol ayaktaydı. Öğrenilecek bir çeşitlilik yoktu. 100 ms aralıkta dokuz sinyal farkı ve on sekiz tahmin değişti. Ortalama karesel hata 0,011329244’ten 0,011329319’a hafifçe yükseldi. Gözlemci uçuşu veya kavramayı değiştirmiyor. Bu sonuçlar ekrandaki sıçramanın nedenini göstermiyor.

**Dayanaklar.** [Tavuk ekleminden alınan kayıtlar](https://pubmed.ncbi.nlm.nih.gov/1436491/) ve [hareketli tüneğe konan cennet papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) farklı soruları ele alıyor. [Sinapsta enerji](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde buharlaşmayla serinleme](https://pubmed.ncbi.nlm.nih.gov/29440360/) çalışmaları ayrı hesaplara dayanak sağlıyor. [Alex’in büyüklük karşılaştırmalarını yeni durumlara aktarması](https://pubmed.ncbi.nlm.nih.gov/1935007/) aynı ilişkiyi ikinci bir ortamda inceleme fikrine esin verdi. Paylaştırma, kazançlar, gecikmeler ve maliyetler model varsayımı. Afrika grisinin bacağında bunlara karşılık gelen ölçümler elimizde yok.

## Parmağın dala ilk değdiği an

Parmak dala **10,99 ms** anında değerse 11 ms dolana kadar dokunun biçim değiştirmesi için yalnızca 0,01 ms geçer. [Ayak duyusunu izleyen devre](src/PadOnset.cs) eskiden bu teması bir tam milisaniye sayıyordu. İki ölçüm adımı arasında başlayıp biten kısa bir teması da kaçırabiliyordu. Temas derinliğini sıfırdan bire çıkardığımız hesapta ilk duyu sinyali artık 15 ms’de oluşuyor. Başlangıç 10,00 ms olduğunda sonuç hâlâ 14 ms.

[Doku modeli](src/PlantarAfferents.cs) her derinlik ölçümünü sonraki ölçüme kadar koruyor. Doku gerinimini ve daha yavaş değişen referansını o derinlikte geçen süreye göre hesaplıyor. Yeni temasın olmadığı karşılaştırmada da aynı süre geçiyor. Sinir atımları, iletim ve enerji hesabı 0,5 µs toleransla yalnızca tam milisaniyelerde ilerliyor. Aynı andaki düzeltme temas süresini uzatmıyor. 125 ms’yi aşan boşluk kaydı kesiyor.

**Bağımsız kontrol.** Her Δ derinlik değişiminin *a* milisaniye sonraki katkısı 15 Δ (exp(−*a*/60) − exp(−*a*/12)). [Bu katkıların toplamı](tests/PadExposureChecks.cs) her adımda iki ayaktaki sinyalleri ayrı ayrı doğruladı. Tam milisaniyelerde temasın sıfır olduğu 60 ayrı 0,8 ms’lik temas, ek ölçümler, düzeltmeler ve önceki temastan kalan etkinlik de kontrol edildi.

**Hareketli dal.** Aynı başlangıç tahmininden sonra dal, parmak yastığına 100 ms’de, biri diğerinin beş katı olan iki farklı hızla ulaştı. 10 hareket süresini 20 derinlikle eşledik. Birer milisaniye arayla alınan aynı ölçümleri önceki adıma çektiğimizde ve gerçek 0,75 ms’lik gecikmeyi koruduğumuzda şu sonuçları aldık.

| 250 ms boyunca 400 yaklaşma | Önceki adım | Gecikme korununca | Zamanı veya sayısı değişen kayıt | Sayısı değişen kayıt |
|---|---:|---:|---:|---:|
| Duyu atımları | 12.691 | 12.674 | 379 | 75 |
| Aktarım hücresinin atımları | 2.289 | 2.289 | 340 | 28 |

**Enerji, ısı ve su.** Her gönderim, varış ve salınan birim için ayrı ayrı 1 mJ/kg, aktarımdaki her atım için 0,5 mJ/kg ve depoyu doldurma verimi için %75 varsaydık. 200 çiftin 34’ünde hangi hızın daha fazla enerji gerektirdiği değişti. Gecikmeyi koruyunca depoları yeniden doldurmak için gereken enerji ortalama 0,167 mJ/kg azaldı. 250 ms sonunda depolanan ısı ortalama 0,036 mJ/kg daha düşük, su dengesi 44,7 ng/kg daha yüksekti. Solunumun 40 ms geciktiği modelde depolar dolup kalan buharlaşma tamamlanınca 144 kayıtta su farkı yön değiştirdi. Hesap yalnızca kaydedilen atımları kapsıyor.

[20 yapay inişte](tests/ConductionLandingChecks.cs) ilk duruşu koruyup sonraki ölçümlere aynı gecikmeyi uyguladık. Birer milisaniyelik örneklemede 450 ms sonuna kadar 20 inişin hepsinde aktarım hücrelerinin atım dizisi değişti. Yalnızca üçünün toplamı değişti. Bu devre kavramayı, uçuşu, kararları veya bakımı etkilemiyor. Ekrandaki sıçramanın nedenini de göstermiyor.

**Dayanaklar.** [Pasifik papağancıkları](https://pubmed.ncbi.nlm.nih.gov/31385573/) ayak temasını hızla ayarlayabiliyor. [Cennet papağanları](https://pubmed.ncbi.nlm.nih.gov/40260591/) sallanan tüneklere kondu. [Sinapsta enerji](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde serinleme](https://pubmed.ncbi.nlm.nih.gov/29440360/) çalışmaları ayrı hesapları gerekçelendiriyor. [Alex’in büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) aynı ilişkiyi ikinci bir ortamda da sınama fikrine esin verdi. Sayısal sabitler model varsayımı. Bu araştırmaların hiçbiri onları Afrika grisinin ayağında ölçmedi.

## Üçüncü sinyalin gösterdiği fark

İkinci sinyale daha zayıf yanıt gelmesinin en az iki açıklaması var. Sinir ucu daha az iletici madde salmış olabilir. Alıcı hücrenin duyarlılığı da henüz toparlanmamış olabilir. [Ayrı ayak modelinde](src/PadSensitivity.cs) artık üç sinir ucunun her birinde bu iki süreci ayrı izliyoruz. İletici maddenin enerji hesabına salınan miktar giriyor. [Aktarma hücresine](src/PadConduction.cs) ise duyarlılığa göre zayıflayan sinyal ulaşıyor.

**İlk iki yanıt aynı.** Başlangıçta stok ve duyarlılık birer birim. Sinyal geldiğinde mevcut *r* payı salınıyor. Duyarlılık *s* ise aktarma hücresine *r × s* ulaşıyor. Stok 0,25 × *r*, duyarlılık 0,25 × *r × s* kadar azalıyor. İki açık da üstel olarak kapanıyor. Stok için 80 ms, duyarlılık için 20 ms toparlanma süresi seçtik ve bu iki sürenin yerini değiştirdik. Milisaniye cinsinden herhangi bir *d* aralığında ikinci yanıt iki durumda da (1 − 0,25 exp(−*d*/80)) × (1 − 0,25 exp(−*d*/20)) oluyor. Salınan miktar ise şimdiden farklı.

**[Üçüncü sinyal](tests/PadSensitivityChecks.cs)** incelenen aralıklarda iki modeli ayırt ediyor. Aralar önce 10 sonra 50 ms olduğunda stok yavaş yenilenirse yanıt 0,7574, hızlı yenilenirse 0,7697 oldu. Araları ters çevirince değerler 0,5933 ve 0,5829’a dönüştü. 5 ile 100 ms arasındaki tam sayılardan oluşturulan 9.216 aralık çiftinde yavaş yenilenen stok 4.445 kez daha büyük, 4.771 kez daha küçük üçüncü yanıt verdi. Kayıp oranlarının eşitliği önemli. Duyarlılık katsayısını 0,125 veya 0,375 seçtiğimizde incelenen her aralıkta ikinci yanıtlar da ayrıştı.

**[Hareketli dal](tests/SkinBalanceChecks.cs).** 200 yaklaşma çiftinde temas anını ve son bası derinliğini sabit tuttuk. Birinde temas hızı diğerinin beş katıydı. Üç sinir ucunun iletim süresi de 3 ms idi. İlk 50 ms sonunda yeni sinyal üretimini kestik ve kalan etkinliği 100 ms’ye kadar izledik. İlk iki sonuç sütununda aktarma hücresinin toplam atım sayısı, son sütunda ise 400 yaklaşmadan kaçında zamanlamanın farklı olduğu yer alıyor.

| Birim yanıt başına duyarlılık kaybı | Stok yavaş yenilenirse | Stok hızlı yenilenirse | Sayı aynı, zamanlama farklı |
|---|---:|---:|---:|
| 0,125 | 999 | 1117 | 202 |
| 0,250 | 910 | 924 | 55 |
| 0,375 | 805 | 723 | 218 |

**Enerji, ısı ve su.** Orta satırda temas hızı, 200 çiftin 157’sinde iki modelin enerji farkını değiştirdi. 361 yaklaşmada atım sayıları aynı kaldı ama salım maliyetleri farklıydı. Salınan birim başına 0,001 J/kg ve %75 yenileme verimi varsayımıyla hızlı stok yenilenmesi ortalama 1,995 mJ/kg ek enerji gerektirdi. Her varışa salım miktarından bağımsız sabit maliyet verdiğimizde fark 0,023 mJ/kg’a indi. Alıcıların toparlanmasına ayrıca bir maliyet eklemedik.

100 ms sonunda hızlı yenilenen stokla modelde ortalama 1,642 mJ/kg daha fazla ısı ve 72,9 ng/kg daha fazla su kaldı. Gecikmiş buharlaşma tamamlandığında farklar +1,247 mJ/kg ve **−124,7 ng/kg** oldu. 273 yaklaşmada su farkının yönü değişti. Hesapta solunum için 40 ms zaman sabiti kullandık. Bu küçük sayısal farklardan su içme ihtiyacı çıkarılamaz.

**[Yirmi iniş yolu](tests/ConductionLandingChecks.cs).** İki ayağı 400 ms izledik. Son duruş tam bu sürenin sonunda ölçülüyor. Bir hesapta yeni sinyal üretimini o anda durdurduk. İki ayrı hesapta ise bir önceki veya son duruşu 50 ms sabit tuttuk. Üçünde de yoldaki sinyaller için ayrıca 50 ms tanıdık. Tabloda 0,25 kayıp katsayısıyla stok yavaş / hızlı yenilendiğinde çıkan atım toplamları var.

| Duruş ölçüm aralığı | Uzatmasız | Önceki duruşla | Son duruşla |
|---|---:|---:|---:|
| 1 ms | 101 / 105 | 101 / 105 | 101 / 105 |
| 25 ms | 97 / 100 | 100 / 103 | 100 / 107 |
| 100 ms | 0 / 0 | 0 / 0 | 203 / 203 |

İki uzatma da aynı süreyi kapsıyor. En seyrek ölçümde son duruşa ani geçiş peş peşe sinyaller oluşturdu. Bu durumda iki toparlanma modelinin atım toplamları eşitti ama 20 yolun 12’sinde zamanlama farklıydı. İki uzatma da ölçümler arasında ayağın nasıl hareket ettiğini gösteremez.

**Kanıt ve sınırlar.** [Civcivlerin işitme sistemindeki kayıtlar](https://pmc.ncbi.nlm.nih.gov/articles/PMC6579098/) sinapsın alıcı tarafında duyarlılık kaybı gösteriyor. [Sinir ucundaki ATP ölçümleri](https://pubmed.ncbi.nlm.nih.gov/24529383/) enerji kullanımıyla kesecik döngüsünü ilişkilendiriyor. [Sevda papağanları sallanan tüneklerde](https://pubmed.ncbi.nlm.nih.gov/40260591/), [iki Avustralya papağan türü](https://pubmed.ncbi.nlm.nih.gov/29440360/) ise tüm bedende ısı kaybı açısından incelendi. [Alex’in yeni örneklere aktarımı](https://pubmed.ncbi.nlm.nih.gov/1935007/) farklı geometrilerde karşılaştırma fikrine dayanak oldu. Bu çalışmalar Afrika grisinin ayağında kullandığımız katsayıları ölçmüyor. Hesap hareket, karar veya bakımı etkilemiyor.

## Tek ayakta üç sinyal

Ayak hareketli dala dokunduğunda hangi sinyallerin sinir hücresine birlikte ulaştığı önemli mi? İki simülasyon grubunda **her milisaniyede** hücreye varan toplam atım sayısını ve sinapslardan salınan toplam miktarı aynı tuttuk. Yalnızca atımların grup içinde nasıl dağıldığı değişti.

**[Karşılaştırma](src/PadConduction.cs).** Duyarlılıkları farklı üç sinir ucundan çıkan [aynı atımları](src/NeckAfferents.cs) aktarma hücresinin ayrı kopyalarına gönderdik. Bir grupta üç iletim yolu için de aynı süreyi kullandık. Süre 3, 4 veya 5 ms idi ve her örneği iki kez saydık. Diğer grupta üç süreyi üç yola altı farklı şekilde dağıttık. Böylece her sinir ucu her süreyi iki kez aldı. Her iki grupta altışar denemenin çıkış atımlarını topladık. Bu hesap uçuşu yönlendirmiyor.

**[Hareketli dal](tests/PadConductionChecks.cs).** 200 yapay yaklaşma çiftinde dal aynı anda parmak yastığına değdi ve son bası derinliği aynı kaldı. Aynı başlangıç konumundan sonra temas anındaki hızlar beş kat farklıydı. Derinliği her milisaniyede ölçtük. 50 ms sonra sinir uçlarından yeni atım çıkışını durdurduk ve kalan etkinliği 50 ms daha izledik. Ana karşılaştırmada eşik gerilime göre 0,25 katsayısıyla değişti. Sinapsların toparlanma süresi sabitti.

| İletim sürelerini farklı dağıtmanın etkisi | 400 yaklaşmada sayı |
|---|---:|
| Daha az çıkış atımı | 37 |
| Daha çok çıkış atımı | 32 |
| Aynı sayı, farklı zamanlama | 259 |
| Aynı sayı ve zamanlama | 72 |

İki grupta toplam 6.696 ve 6.694 atım vardı. İlk 50 ms sonunda 62 yaklaşmada sayılar farklıydı. Kalan etkinlik sona erdiğinde 69 yaklaşmada fark vardı. İki kümede ortak olan yalnızca 14 yaklaşma vardı. Toparlanma hızını sinir etkinliğine bağladığımızda toplamlar 6.936 ve 6.986 oldu. Farkın yönü bile toparlanma modeline bağlı.

**Ölçüm neyi kaçırdı?** Hız değişimini temas anının çevresindeki kısa bir aralıkla sınırladık. Yavaş yol, ±*w* aralığında hızlı yolun *t × [1 − 0,8 × (1 − (t/w)²)³]* anındaki konumundan geçiyor. Yollar iki sınırda tam olarak birleşiyor. *w* en fazla yaklaşma süresinin yarısı. İlk temasta hız oranı yine 1’e 5. Hız değişince iki iletim düzeni arasındaki atım sayısı farkının kaç çiftte değiştiğine baktık.

| Temasın iki yanındaki süre *w* | Ölçüm aralığı | Farkın değiştiği çift sayısı, toplam 200 |
|---|---:|---:|
| 1 ms | 1 ms | 0 |
| 5 ms | 1 ms | 21 |
| 10 ms | 1 ms | 38 |
| 20 ms | 1 ms | 45 |
| 5 ms | 5 ms | 0 |

Son satırda temastan sonraki ilk ölçüm tam yolların yeniden birleştiği ana denk geldi. Ölçüm zamanlarını 1, 2, 3 veya 4 ms kaydırdığımızda sırasıyla **32, 31, 26 ve 7** çiftte fark değişti. Sıfır sonucu, değişimin tamamının iki ölçüm arasında kalmasından kaynaklanabiliyor.

**[Yirmi iniş geometrisi](tests/ConductionLandingChecks.cs).** Her ayakta parmak yastığıyla dalın ilk örtüşmesinden ilk yük ölçümüne kadar geçen süreyi inceledik. 1 ms aralıkla ölçtüğümüzde 40 ayak aralığında iki grupta da toplam 184 çıkış atımı saydık. Bir aralıkta sayı arttı, diğerinde azaldı. Başka 11 aralıkta sayı aynı kalırken zamanlama değişti. 25 ms aralıkla ölçtüğümüzde bu sayı yediye düştü. 100 ms aralıkla ölçtüğümüzde yalnızca yedi aralıkta tam bir sinir adımı vardı.

**[Enerji, ısı ve su](src/HeatWaterBalance.cs).** Ana karşılaştırmada atım sayıları eşit olan 331 yaklaşmanın 281’inde gereken en yüksek enerji rezervi, 188’inde ise 100 ms sonundaki su dengesi farklıydı. Altışar denemenin toplamlarını 10⁻¹⁰ J/kg veya mg/kg toleransla karşılaştırdık. Çıkış atımı başına 0,0005 J/kg maliyet ve rezervin yenilenmesinde %75 verim varsayımıyla, 2.400 denemede iki atımın eksilmesi enerji girdisini ortalama 0,56 µJ/kg azalttı. Model 100 ms sonunda hâlâ ortalama 9,64 µJ/kg daha fazla ısı tutuyordu. Rezerv dolup buharlaşma tamamlandığında 0,35 µJ/kg daha az ısı ve 0,035 ng/kg daha fazla su kaldı. İletimin uzun sürmesine ayrıca maliyet eklemedik.

**Dayanak ve sınırlar.** [Tavuk ayak bileği ölçümlerinde](https://www.sciencedirect.com/science/article/pii/030645229290374B) eklemden gelen duyu liflerinin iletim hızları değişiyordu. [Sevda papağanlarının sallanan tüneğe inişi](https://pubmed.ncbi.nlm.nih.gov/40260591/) ayrı bir çalışmada incelendi. [İki Avustralya papağanı türündeki soğuma ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedene ait. [Alex’in öğrendiği bir ilişkiyi yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) ayrı iniş geometrilerinde karşılaştırma fikrine ilham verdi. Bu çalışmaların hiçbiri Afrika grisinin ayağındaki iletim süresini veya enerji maliyetini ölçmüyor. Sayısal ayarlar simülasyon varsayımları.

**Tekrarlamak için** ayrı bir çalışma kopyasında `./build.ps1 -Test` komutunu çalıştırıp `Window`, `Transit` ve `Transit feet` satırlarına bakabilirsiniz. [Dal geometrisi](tests/SkinBalanceChecks.cs) 10 ile 100 ms arasında on süre ve parmak yastığı yarıçapının %5’i ile %100’ü arasında yirmi derinlik içeriyor. `Window 0` yaklaşmanın tamamını kapsayan değişimleri gösteriyor. Ek karşılaştırmada (`new True`) süreler 9 ile 99 ms, derinlikler %2,5 ile %97,5 arasında. Bu dizide iki grupta 6.498 ve 6.493 atım saydık. Daha kısa değişimlerde hızlı yolun zamanını yukarıdaki gibi ayarlıyoruz. Hız değiştiğinde her karşılaştırmanın kendi iletim süreleri, toparlanma kuralı ve ölçüm aralığı sabit kalıyor.

## Kısa süreli belleği olan bir eşik

Aynı sinyali alan iki sinir hücresi aynı sayıda ama farklı anlarda atım üretebilir mi? [Ayrı bir modelde](src/RelayThreshold.cs) aktarma hücresinin eşiği, yakın geçmişteki zar gerilimiyle yükseliyor. Atım gerilimi sıfırlıyor. Gerilimin izi sonraki dört sessiz adımda da sönmeye devam ediyor. Ana devrenin eşiği sabit kaldı. Karşılaştırma ayak hareketlerini yönetmiyor.

**Hareketli dal.** Aynı başlangıç konumundan sonra hızı değiştirdik. 200 çiftin her birinde deri ahşaba aynı anda değdi ve son örtüşme derinliği aynı kaldı. İlk temastaki hızların oranı bire beşti. Sonraki 50 ms içinde ilk atımın zamanına baktık. Ardından ayrı kopyalarda yeni sinyal üretimini durdurup yoldaki atımların ulaşmasını bekledik. Yalnızca deriden gelen sinyali aktaran hücrenin eşiği değişti. Üç model de aynı sinaptik girdiyi aldı.

| Eşik | 400 yaklaşmadan ilk 50 ms içinde atım görülenler | İki hızda da atım görülen çiftler | Bunların içinde hızlı yaklaşımda ilk atımın daha erken geldiği çiftler |
|---|---:|---:|---:|
| Başlangıç modeli, 1 | 352 | 174 | 171 |
| Gerilime bağlı, 1 + 0,25 A | 346 | 170 | 168 |
| Kararlı durum sınırında sabit, 4/3 | 327 | 160 | 157 |

Gerilim izi *A*, zarla aynı 10 ms’lik zaman sabitiyle gerilimi izliyor. Bu süre bir model varsayımı. Sabit *I* girdisinde sıfırlama öncesi iki değer de *I*’ya yaklaşıyor. Sınırda *I* = 1 + 0,25 *I* oluyor. Geometriyi her milisaniye yerine 5 ms arayla örnekleyince orta satırın son iki değeri 167 ve 149’a düştü.

**Sabit bir eşik aynı sonucu verebilir mi?** Ayarlama için ayrılan 200 yaklaşmadaki toplam atım sayısına göre [501 sabit değer arasından seçim yaptık](tests/AccommodationChecks.cs). En yakın sonuç 570’e karşı 571 atımdı. Seçilen yaklaşık 1,133 eşiğini sabit tutup farklı süre ve derinliklerde 360 yeni yaklaşmayı inceledik. Sabit eşikte 984, değişken eşikte 981 atım saydık. 289 örnekte iki model de ilk 50 ms içinde atım üretti ve son toplamları eşitti. Bunların 78’inde ilk atımlar farklı milisaniyelere düştü. Bu fark 36 yavaş, 42 hızlı yaklaşımda görüldü.

**Zaman çözünürlüğü.** Bu 78 farkın hepsi birer hesap adımıydı. Her adımın içinde eşiğin ilk aşıldığı anı hesapladığımızda değişken eşikteki atım sabit eşiğe göre en çok 0,35 ms öne geldi veya 1,08 ms gecikti. Geri kalan 211 eşleşmenin 156’sında aynı adıma düşen iki zaman arasındaki hesaplanan fark 0,1 ms’yi aştı. Hesap her adım boyunca ölçülen girdiyi sabit tutuyor. Arada eksik kalan ölçümleri geri getiremiyor.

**[Yirmi yapay uçuş](tests/SkinRoute.cs).** İki modelde de aynı beden konumlarını ve bacak sinyallerini kullandık. Kalan sinyaller de iletildiğinde değişken eşik, seçilen sabit eşiğe göre uçuş başına 3–11 daha az atım üretti. Atım başına 0,0005 J/kg maliyet ve rezerv yenilenmesinde %75 verim varsayımıyla model 0,0020–0,0073 J/kg daha az enerji gerektirdi. Yenilenme ve buharlaşma tamamlandığında 0,00125–0,00458 J/kg daha az ısı ve 0,000125–0,000458 mg/kg daha fazla su tuttu. Eşiğin değişmesinin kendisine ayrıca maliyet vermedik.

**[Ayaklara yük binmeden önce](tests/PadOnsetChecks.cs).** Aynı 20 yapay inişte iki model de 1 ms aralıkla örneklemede altı, 25 ms aralıkla örneklemede dört inişte iki ayaktan da yük ölçümünden önce sinyal aldı. Toplamlar tek tek ayaklardaki farkları gizledi. 1 ms aralıkla bakıldığında 20 ayrı ayak ölçümünde iki model de atım verdi. Dördünde değişken eşikle ilk atım gecikti. Bir başka ayakta yalnızca seçilen sabit eşikle atım görüldü. 100 ms aralıkla örneklemede hiçbir inişte iki ayağın birden temas ile yük arasındaki süresi ölçülemedi. Eksik süreyi sessizlik saymadık.

**Kanıt sınırı.** [Civcivlerin işitme yolundaki sinir hücrelerinde](https://pmc.ncbi.nlm.nih.gov/articles/PMC3390778/) depolarizasyon atım eşiğini yükseltti. [Ördek gagasındaki ölçümler](https://pubmed.ncbi.nlm.nih.gov/36607222/) mekanik değişime hızlı yanıtı gösteriyor. [İki Avustralya papağanı türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin soğuması ölçüldü. Bu çalışmalardan Afrika grisinin ayağına özgü sabitler çıkmıyor. Yeni örneklere geçme fikrini [Alex’in büyüklük karşılaştırmalarından](https://pubmed.ncbi.nlm.nih.gov/1935007/) aldık. Bu çalışma modelleri karşılaştırıyor ve kuşların kararlarını etkilemiyor.

## Her iki durumda da tek atım

Parmak yastığı dala ikinci kez değdiğinde bir aktarma hücresi ateşlendi. Yeni temas olmasa da ateşlenir miydi? [Deri devresi](src/PadOnset.cs) artık her ayak için ilk örtüşmeden ilk yük ölçümüne kadar ayrı bir kopyayı izliyor. Dokunun şekli, yoldaki sinyaller, sinapsların durumu ve hücre zarlarının gerilimi korunuyor. Kopyada yalnızca yeni örtüşme yok. [Panel](src/CareReading.cs) önceki etkinlikten kalan sinyalleri ve ilk atımların zaman farkını gösterebiliyor. İki atımın eşleşmesi için aynı bölgede ve aynı milisaniyede oluşmaları gerekiyor. Bu karşılaştırma tek bir atımın nedenini kanıtlamıyor.

**[Hareketli dala iki hızda yaklaşma](tests/PadResidualChecks.cs).** İlk temasta yastık yarıçapının %65’i kadar sıkışma 16 ms sürdü ve bir sonraki teğet anından 8 ms önce bitti. On hareket süresini ve yirmi son derinliği ikişer hızda denedik. İlk görünür örtüşmeden sonraki 16 model adımını karşılaştırdık. Son iki satırdaki 200 yeni çiftte ilk temasın derinliğini ve süresini, aradaki boşluğu ve yaklaşma yollarını değiştirdik.

| İlk temas ve toparlanma | İkisi de sessiz | Atımlar aynı | Sayı aynı, zaman farklı | Temasla daha çok atım |
|---|---:|---:|---:|---:|
| İlk temas sabit, toparlanma hızı sabit | 213 | 0 | 0 | 187 |
| İlk temas sabit, etkinlik toparlanmayı hızlandırıyor | 0 | 292 | 108 | 0 |
| İlk temas değişken, toparlanma hızı sabit | 182 | 163 | 9 | 46 |
| İlk temas değişken, etkinlik toparlanmayı hızlandırıyor | 179 | 162 | 9 | 50 |

İkinci satırda her denemede iki hesap da birer atım üretti. Temas varken atım 31 yavaş ve 77 hızlı yaklaşmada **1–4 ms erken** geldi. 46 çiftte yalnızca bir hızda zamanlama değişti. İlk teması ve gözlem süresini birkaç aralığı denedikten sonra seçtik. Son iki satır sonucun bu seçime ne kadar duyarlı olduğunu gösteriyor.

**Isı ve su.** Bu 108 durumda ilk yük ölçümünde modelde 0,00328–0,01560 J/kg daha fazla ısı ve 0,000380–0,000401 mg/kg daha fazla su vardı. Ardından ayrı kopyalarda yeni atım üretimini durdurduk. Yoldaki sinyaller ulaştı, rezervler doldu ve gecikmiş buharlaşma tamamlandı. Ek enerji gereksinimi 0,00336–0,02450 J/kg oldu. Su farkı her seferinde tersine döndü. Devam eden enerji hesabına yalnızca asıl devre giriyor.

**Sınırlar.** [20 yapay uçuşta](tests/HockReturnChecks.cs) 1 ve 25 ms aralıkla örnekleme yaptığımızda yeni teması çıkardığımız kopyada ölçüm boyunca sinapsa varış veya aktarma atımı görülmedi. 100 ms aralıkla hiçbir rotada iki ayağın da temas süresi ayırt edilemedi. Ölçülemeyen aralıklar belirsiz kalıyor. Varsayılan devrede toparlanma hızı sabit. Hareketler ve kararlar değişmedi. [Ördek gagasındaki kayıtlar](https://pubmed.ncbi.nlm.nih.gov/36607222/), [işitme sinapsı deneyleri](https://pubmed.ncbi.nlm.nih.gov/21409439/) ve [iki papağan türündeki soğuma ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı süreçleri inceliyor. Süreler ve maliyetler Afrika grisinin ayağına özgü ölçümlerle doğrulanmamış model varsayımları.

## Sinir ucu yenilenirken harcanan enerji

[Hareketli dal örneğinde](tests/RefillChecks.cs) salımın maliyetini hemen hesaba kattığımızda hızlı yaklaşım **daha az** ayak rezervi gerektirdi. Aynı maliyeti sinir ucundaki kaynak yenilendikçe hesaba kattığımızda hızlı yaklaşım **daha fazla** rezerv gerektirdi. Her hız için iki hesap da aynı sinir atımlarını kullandı.

| Tek ayağın başlangıçta ihtiyaç duyduğu en düşük rezerv (J/kg) | Yavaş yaklaşım | Hızlı yaklaşım |
|---|---:|---:|
| Salım sırasında | 0,012301 | 0,012021 |
| Yarısı salımda, yarısı yenilenirken | 0,008906 | 0,009408 |
| Kaynak yenilenirken | 0,006285 | 0,006818 |

Dal 100 ms boyunca hareket etti. İki yolda da ilk temas sürenin yarısında gerçekleşti. Son çökme yastık yarıçapının %45’iydi. Tablo sabit toparlanma hızına ait. 200 hız çiftini karşılaştırdık. Maliyeti ikiye bölünce 9 çiftte, tamamını kaydırınca 20 çiftte sıralama tersine döndü. Toparlanma önceki etkinliğe bağlı olduğunda bu sayılar 11 ve 21 oldu. Farkların çoğu çok küçüktü. İki farkın da en az 0,0001 J/kg olmasını istediğimizde tam kaydırmada sırasıyla yalnızca 3 ve 4 çift kaldı.

**[20 yapay uçuş](tests/SkinRoute.cs).** İki saniyenin sonunda maliyeti tamamen kaydırdığımızda, aynı rotada iki ayağın gerektirdiği başlangıç rezervlerinden büyük olanı 0,0629–0,0667 J/kg azaldı. Modelde 0,0965–0,1015 J/kg daha az ısı ve 0,00126–0,00140 mg/kg daha fazla su kaldı. Sinir uçlarında daha sonra harcanacak enerji 0,0992–0,1042 J/kg idi. Yeni duyu atımları kesildikten 48 ms sonra, yoldaki sinyaller ulaştığında, bunun 0,0556–0,0579 J/kg kadarı hâlâ bekliyordu. Yenilenme, depoların dolması ve buharlaşma tamamlandığında iki hesabın toplamı model gereği eşit.

**[Hesap](src/RefillTrial.cs).** Her varışta kaynak, salım ağırlığının dörtte biri kadar azalıyor. Her milisaniyede yenilenen miktarı salım birimiyle bulmak için yeni salım ağırlığına toplam açıktaki azalmanın dört katını ekliyoruz. Sadece salım birimi başına 0,001 J/kg maliyetin zamanı değişiyor. Atımın çıkış, varış ve sonraki hücreye iletim maliyetleri kendi anlarında kalıyor. Ayakların depoları ayrı. Hesap dinlenmiş sinir uçlarıyla başlıyor, eksik zaman aralıklarını kabul etmiyor ve hareketle öğrenmeyi etkilemiyor.

**Kanıt.** [Kemirgenlerin hipokampus hücrelerindeki ölçümler](https://pmc.ncbi.nlm.nih.gov/articles/PMC4566209/) endositozun önemli miktarda ATP gerektirdiğini gösteriyor. [Kuşlarda işitme kayıtları](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) sinapsın toparlanmasını, [iki Avustralya papağanı türündeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin soğumasını inceliyor. Bunların hiçbiri Afrika grisinin ayağında bu maliyetleri veya süreleri ölçmedi. Maliyetin paylaşımı ve sinir ucundaki kaynakla ilişkisi model varsayımları.

## Sinir uçları daha erken, enerji depoları daha geç toparlandı

İlk yapay uçuşu iki farklı sinaps modeliyle inceledik. Yakın geçmişteki etkinliğin toparlanmayı hızlandırdığı modelde 84 sinir ucunun tamamı eşiğe **56 ms önce** ulaştı. İki enerji deposunun da dolması ise **108 ms daha uzun** sürdü. İkinci hesapta sinir uçları toplamda daha fazla salım yaptı ve sonraki hücrelerde 186 ek atım oluştu. İki modelin enerji hesabını ayrı tuttuk.

**[20 uçuş çifti](tests/ActivityTerminalChecks.cs).** İki saniyelik uçuşları saniyede 40 kareyle örnekledik. İki hesapta da parmak yastıklarının çökme derinlikleri, eklem açıları ve sinir uçlarına ulaşan atımlar aynıydı. Son kareden sonra ayrı kopyalarda yeni duyu atımı üretimini durdurduk. Yola çıkmış atımların ulaşmasına izin verdik. Tablodaki süreler son karede başlıyor. Bir sinir ucunda kaynağın en az %95’i yeniden kullanılabildiğinde o uç eşiğe ulaşıyor. Ölçüm 48. milisaniyede başlıyor.

| Ölçüm | Sabit toparlanma hızı | Son etkinlikle hızlanan toparlanma |
|---|---:|---:|
| Tüm sinir uçları eşiğe ulaştı | 221–224 ms | 163–171 ms |
| İki ayağın enerji deposu da doldu | 907–1.084 ms | 983–1.191 ms |

Aynı rotaları karşılaştırınca son sinir ucu 53–61 ms erken toparlandı, son depo 66–108 ms geç doldu. Sonraki hücrelerdeki 159–187 ek atım ve artan salım 0,346–0,405 J/kg ek enerji gerektirdi. Depolar dolup gecikmeli buharlaşma tamamlandığında 0,216–0,253 J/kg daha fazla ısı ve 0,0216–0,0253 mg/kg daha az su kaldı. Bunlar yalnızca modellenen sinyallerin maliyeti. Salıma enerji bedeli verdik. Toparlanmanın hızlanmasına ayrıca bedel eklemedik.

**Hangi uçlar belirleyici?** Yalnızca eklemdeki 12 sinir ucunun hesabını değiştirmek her rotada ek enerjinin %74–81’ini açıkladı. Buna rağmen tüm uçların eşiğe ulaşma zamanı hiçbir rotada değişmedi. Yalnızca derideki 72 sinir ucunun hesabını değiştirince süre 1–7 ms kısaldı. Enerji maliyetleri toplanıyor. Süreyi en son toparlanan uç belirliyor.

**[Hareketli dal](tests/SkinBalanceChecks.cs).** Tek parmak yastığına iki farklı hızda yaklaşan 200 dal çiftinde ilk temas anını ve son çökme derinliğini eşitledik. Toparlanma hesabı değişince hangi hızda %95 eşiğine daha erken ulaşıldığı 64 çiftte tersine döndü. Toplam enerji maliyeti sıralamasıysa yalnızca bir çiftte tersine döndü. Hareketin 10 ms sürdüğü, son çökmenin yastık yarıçapının yarısı olduğu örnekte yavaş ve hızlı yaklaşma için süreler sabit hesapta 218 ve 224 ms, etkinliği hesaba katınca 167 ve 166 ms oldu. Bir milisaniye, modelde tek hesap adımı.

**Hesap yöntemi.** [İkinci hesap](src/NeckAfferents.cs) her sinir ucunun etkinliğini ayrı izliyor. Yeni bir atım gelince önce geride kalan süre hesaplanıyor, sonra etkinliğe bir ekleniyor. Etkinlik arada 40 ms zaman sabitiyle sönüyor. Başlangıç etkinliği *A* ise yeni atım gelmeden geçen *t* milisaniye sonunda başlangıçtaki açığın `exp(−[t + 0,25 × 40 × A × (1 − exp(−t/40))]/80)` kadarı kalıyor. Her varışta kullanılabilir kaynağın dörtte biri harcanıyor. [Her adımı](src/PlantarAfferents.cs) tek tek varış zamanlarından hesaplanan toplamla, [toparlanma tahminini](src/SkinSeries.cs) birer milisaniyelik 400 adımla karşılaştırdık. Son olası varıştan eşiğe ulaşmadan bir adım öncesine kadar geçen sürede yedi rotada en büyük açığın bulunduğu bölge deri ile eklem arasında değişti.

**Kanıt ve sınırlar.** [Tavuk embriyolarının işitme sisteminde](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/) farklı uyarı dizilerinden sonra toparlanma eğrileri kesişebiliyor. Ölçülen yanıtlar toparlanma sırasında yükselip tekrar düşebiliyor. Bizim modelde yeni atım gelmedikçe açık hep azalıyor. [Sinir ucundaki ATP ölçümleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) kesecik döngüsünü, [iki Avustralya papağanı türündeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin soğumasını inceliyor. Bunlar Afrika grisinin ayağına özgü hızları vermiyor. Modeldeki sabitler sayısal varsayımlar. Karşılaştırma Jako’nun hareketlerine, bakımına veya kararlarına müdahale etmiyor.

## Enerji deposu dolunca sinir uçları da toparlanmış oluyor mu?

[Hareketli dal karşılaştırmasında](tests/SkinRecoveryChecks.cs) derinin aynı bölgesi ahşaba iki farklı hızda değdi. İki durumda da depoları doldurmak için 0,0113133 J/kg enerji gerekti. Son sinir ucu aynı toparlanma düzeyine yavaş temasta 168 ms, hızlı temasta 158 ms sonra ulaştı. Süreyi simülasyonun bir kopyasında yeni duyu atımlarının kesildiği andan başlattık.

**Neyi ölçüyoruz?** Her atım ulaştığında [sinir ucunun](src/PlantarAfferents.cs) o an kullanılabilir olan payı salım ağırlığını belirliyor. Model ardından bu payın dörtte birini tüketiyor. Artık [kanal başına üç sinir ucunun](src/NeckAfferents.cs) her birindeki açığı okuyabiliyoruz. Açık %5 ise o anda %95 kullanılabilir pay var. Bunu ölçmek için yeni bir atım göndermiyoruz.

[Ayrı hesap](src/SkinSeries.cs) önce yoldaki atımların ulaşması için 3 ms bekliyor. Her ayakta deriye ait 36 sinir ucunun ve ölçüm varsa ekleme ait altı sinir ucunun ortalama ve en büyük açıklarını ayrı ayrı izliyor. Yeni atım gelmeyince her açık aynı 80 ms zaman sabitiyle azalıyor. Bu bir model varsayımı. Bu hesapta 48 ms sonrasında ara hücre yeni bir atım üretemiyor. Bu yüzden 48 ms’den başlayarak gözlenen bütün uçların seçilen sınır içinde kaldığı ilk tam milisaniyeyi buluyoruz.

**Tek yastık.** İlk temas anı ve son örtüşme miktarı eşit olan 200 yaklaşım çiftini karşılaştırdık. Yalnızca bir parmak yastığı yük aldı. 49 ms sonra 400 örneğin tümünde iki enerji deposu da doluydu. Salımın görüldüğü 380 örnekte en büyük yerel açık %46,7’ye kadar çıktı. Yük alan ayağın ortalaması ise %3,65’in altında kaldı. Bu 380 örneğin her birinde en az bir sinir ucunun açığı hâlâ %5’in üzerindeydi. Kalan 20 örnekte salım olmadı.

Temas hızı yükseldiğinde son sinir ucu %5 sınırına 94 çiftte daha erken, 75 çiftte daha geç, 31 çiftte ise aynı anda ulaştı. 32 çiftte toplam enerji girdileri 10⁻¹⁰ J/kg hassasiyetle aynı olmasına rağmen süreler farklıydı. Baştaki örnekte hareket 100 ms sürdü ve son örtüşme yastık yarıçapının %10’u kadardı.

**[Yirmi yapay uçuşta](tests/TerminalRecoveryChecks.cs) sıra tersine döndü.** Her iki depoda hâlâ enerji açığı varken 84 sinir ucunun tamamı %5 sınırına ulaşmıştı. Her rotada bu sınıra en son ulaşan sinir ucu derideydi.

| Toparlanma ölçüsü | Son kareden itibaren geçen süre |
|---|---:|
| Her sinir ucunda en fazla %10 açık | 165–169 ms |
| Her sinir ucunda en fazla %5 açık | 221–224 ms |
| Her sinir ucunda en fazla %1 açık | 350–353 ms |
| Her iki enerji deposu da dolu | 907–1.084 ms |

%5 sınırından sonra modelin hâlâ 1,066–1,469 J/kg enerjiye ihtiyacı vardı. Ortak arka planı çıkardığımızda, metabolik su üretimi ve gecikmeli buharlaşmayla net su miktarı 0,0815–0,1067 mg/kg daha azaldı. Depolanan ısı 0,163–0,213 J/kg düştü. Bu değişimleri [birer milisaniyelik adımlarla](tests/SkinRecoveryChecks.cs) doğruladık.

[Civcivlerin işitme sinapslarında](https://pubmed.ncbi.nlm.nih.gov/21409439/) birden fazla toparlanma hızı ve önceki etkinliğin etkisi gözlendi. [Sinir uçlarında yapılan ölçümler](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) ATP kullanımıyla kesecik döngüsü arasında bağlantı gösterdi. [İki Avustralya papağanı türüyle yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin soğuması incelendi. Bu çalışmalar Afrika grisinin ayağına özgü sayısal değerler vermiyor. Seçilen sınırlar yalnızca karşılaştırma için kullanılıyor. Hareketlere ve bakıma etkileri yok.

## Ayakların enerji açığı farklı zamanlarda kapanınca

Sanal bir uçuşun ardından [ilk 48 ms boyunca](#hâlâ-yolda-olan-sinyaller) son sinir iletimleri enerji harcadı. İki ayak da depolarını doldurmak için mevcut gücün tamamını kullandığından iki kopyanın su dengesi aynı kaldı. Peki bir ayağın deposu daha önce dolarsa ne olur?

[20 rotanın her birini iki kopyada](tests/SkinRecoveryChecks.cs) izledik. Uçuş bitince ikisine de yeni reseptör atımı gelmedi. İlk kopyada yoldaki sinyaller iletimini tamamladı. Kontrol kopyasında bu sinyalleri çıkardık. İki kopyanın ortak temel harcamalarını dışarıda tutarak net su değişimlerini karşılaştırdık. Pozitif fark, ilk kopyada biraz daha fazla su kaldığını gösteriyor.

| İlk rotada uçuş bitiminden sonra geçen süre | Su dengesindeki fark |
|---|---|
| 0–829 ms | 10⁻¹⁰ mg/kg hesap eşiğinin altında |
| 830–874 ms | Pozitif |
| 875–1.060 ms | Negatif |
| 1.061–1.092 ms | Yeniden pozitif |
| 1.093 ms ile karşılaştırmanın bittiği 2.448 ms arası | Negatif |

**Neden iki kez?** Kontrol kopyasında bir ayağın deposu dolduğunda diğer kopya aynı ayak için hâlâ enerji harcayabiliyor. Metabolik su hemen üretiliyor, buharlaşma gecikiyor. İkinci ayakta aynı süreç tekrarlanabiliyor. 20 rotada ilk fark 604–1.077 ms sonra ortaya çıktı. On rotada fark iki ayrı aralıkta pozitifti. Ayrı bir hesapta 48. milisaniyedeki toplam enerji açığını her kopyanın kendi iki ayağına eşit dağıttık. Bu kez 20 rotanın tamamında tek pozitif aralık kaldı. Son su farkı 10⁻¹⁰ mg/kg hassasiyetle aynıydı.

**Gecikmenin etkisi.** 48. milisaniyedeki durumu sabit tutup sonraki altı saniye için buharlaşma hızını değiştirdik. Anında buharlaşmada fark hiç pozitif olmadı. 10, 40 ve 160 ms zaman sabitlerinin her birinde on rotada ikinci yükseliş görüldü. 320 ms’de bu sayı üçe düştü.

**[Hareketli dalda](#hareketli-dalın-iki-ölçüm-arasındaki-hızı) ayrı hesap.** Ortak ilk gözlemden sonra hızı değiştirdik. 200 çiftin 34’ünde su dengesine göre iki hızın 298. milisaniyedeki sıralaması toparlanma sonundakinin tersiydi. 299. milisaniyede her örnekte iki ayak da enerji açığını kapatmıştı. 314. milisaniyede 15 çiftte sıralama hâlâ tersti. Eşitlikleri tersine dönüş saymadık. 2.298. milisaniyedeki son hesabı enerji, ısı ve su dengelerinin uzun vadeli toplamlarıyla doğruladık.

[Çevrimdışı hesap](src/SkinSeries.cs) [eşit enerji girdisi olan milisaniyeleri](src/HeatWaterBalance.cs) birleştiriyor. Her rotada iki kopyayı da 2.401 zaman noktasında tek tek ilerleyen bağımsız hesapla karşılaştırdık. Ayak başına en fazla 1 W/kg güç ve %75 verim varsaydık. Her joule girdiyle 0,125 mg su üretiliyor, 40 ms zaman sabitiyle toplam 0,1875 mg su buharlaşıyor. Su ancak buharlaştığında 2 J/mg ısı uzaklaştırıyor. Bunlar sayısal varsayımlar. [Sinapslarda ATP kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklerde incelendi. Bu süreler Afrika grisi için doğrulanmış değil. Hesap susuzluğu, beslenmeyi veya hareketi değiştirmiyor.

## Hâlâ yolda olan sinyaller

Deri ve bacak eklemlerindeki alıcıların yeni atım göndermeyi bıraktığını varsayalım. Yola çıkmış bir atım yine de sinir ucuna ulaşabilir. Hatta yolda hiç atım kalmadığında bile süren sinaptik akım bir aktarma hücresini ateşleme eşiğinin üzerine çıkarabilir. 20 yapay uçuşun her birinde 71 ayrı anda [duyu kanallarının kopyasını aldık](src/SkinSeries.cs). Hareket ve duyusal geçmiş değişmedi.

**İlk 3 ms.** Modelde iletim süresi sabit. Yeni bir atım en erken dördüncü adımda ulaşabiliyor. 1.400 anda aldığımız kopyaları [sonraki ölçümlerle karşılaştırabildik](tests/SkinContinuationChecks.cs). İki ayak ve üç zaman adımı için yapılan 8.400 karşılaştırmanın tamamında varışlar, salım ağırlıkları ve aktarma hücrelerinin atımları uyuştu. Bu aralıkların 1.217’sinde alıcılar yeni atımlar da üretti. Ayrı bir karşılaştırmada bacak açısını ölçüm sınırında değiştirince dördüncü adımda iki ek atım ulaştı. İlk üç adım yine aynı kaldı.

**3 ms sonrasında.** Kopyaları yeni alıcı atımı olmadan çalıştırdık. 1.420 başlangıç anının 213’ünde iletim süresi geçtikten sonra da bir aktarma hücresi ateşlendi. En geç atım 13 ms sonra geldi. Bu 213 örneğin beşinde devam süresince sinir ucuna tek bir atım bile ulaşmadı. İncelediğimiz aralıklar örtüşüyor. Bu hesap devrenin belirli bir varsayım altında nasıl çalıştığını gösteriyor. Sonraki hareketleri öngörmüyor.

**Enerji, ısı ve su.** İkinci kopyada kalan sinyalleri çıkardık. İki ayağın enerji açığı ve bekleyen buharlaşma aynı kaldı. Tablo 20 rotadaki ortalama farkları gösteriyor. Enerji girdisi depoların tamamen dolmasına kadar gereken miktarı kapsıyor. Isı ve su hesabı ise 48 ms sonunda bitiyor. Bu süre sonunda modelde kalan akım yeni bir atım üretmeye yetmiyor.

| Uçuşta geçen süre | 3 ms sonrasında aktarma hücresi ateşlenen rota sayısı | Ek enerji girdisi (J/kg) | Ek depolanan ısı (J/kg) | Su farkı (mg/kg) |
|---|---:|---:|---:|---:|
| 0,25 sn | 3 | 0,004000 | 0,003492 | +0,000246 |
| 1,00 sn | 0 | 0,003452 | 0,002566 | −0,000012 |
| 1,75 sn | 18 | 0,007905 | 0,006119 | +0,000095 |
| 2,00 sn | 1 | 0,010221 | 0,007666 | 0 |

İkinci saniyede tüm rotalarda iki ayağın da önceki enerji açığı, izleyen 48 ms boyunca yenileme kapasitesinin tamamını kullanıyordu. Ek atımlar depolardan enerji çekti. İki kopyada su üretimi ve buharlaşma aynı kaldı. %75 verim, 0,125 mg/J metabolik su ve 0,1875 mg/J gecikmeli kayıp varsayımlarıyla depolar dolup buharlaşma tamamlandığında ortalama su farkı −0,000639 mg/kg olurdu.

Bu [hesapta](tests/SkinContinuationChecks.cs) her ayağın başlangıç rezervi 4 J/kg, yenileme için alabileceği güç 1 W/kg. J/kg cinsinden maliyetler her çıkış için 0,001, her varış için 0,001 × (1 + salım ağırlığı), aktarma hücresinin her atımı için 0,0005. Solunum yanıtının zaman sabitini 40 ms, buharlaşmayla kaybedilen ısıyı 2 J/mg kabul ettik.

[Civcivlerin işitme nöronlarında](https://pubmed.ncbi.nlm.nih.gov/20826669/) eşik değişebiliyor ve sinyaller doğrusal olmayan biçimde birleşiyor. Buradaki modelde eşik sabit. [Sinapsların ATP tüketimi](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı sistemlere ait bulgular. Süreler ve maliyetler sayısal varsayım. Bu çevrimdışı hesap Afrika grisi ölçümleriyle kalibre edilmedi.

## Bir atım ne kadar salıma yol açıyor?

Aynı sayıda sinir atımı farklı miktarlarda sinaptik salıma yol açabilir. [Hareketli dalın kullanıldığı 200 yaklaşma çiftinde](tests/SkinReleaseChecks.cs) parmak yastığı dala aynı anda iki farklı hızla değdi. 250 ms sonunda 38 çiftte çıkan, ulaşan ve aktarılan atım sayıları eşitti. **Bunların 10’unda salım miktarları farklıydı.** Son temas derinliğini yarım saniye daha koruduk. Üç sayı da 38 çiftin her birinde eşit kaldı. Salım miktarı bu kez 17 çiftte farklıydı.

Bir çiftte sıralama tersine döndü. Hareket 10 ms sürdü ve son temas derinliği yastık yarıçapının %40’ına ulaştı. İlk 250 ms içinde her iki yolda da 16 atım çıktı, 15’i ulaştı ve aktarma hücresi dört atım üretti. O ana kadar sayılan sinyallerin harcadığı enerjiyi geri koymak, hızlı temasta 0,000478 J/kg daha az enerji gerektirdi. 750 ms sonunda her iki yolda da sayılar sırasıyla 28, 28 ve beş oldu. Bu kez hızlı temas 0,000026 J/kg daha fazla enerji gerektirdi.

[Duyu kanalında](src/NeckAfferents.cs) atım sinir ucuna 3 ms sonra ulaşıyor. Salım ağırlığı *w* kullanılabilir paya eşit. Her varışta bu payın dörtte biri tüketiliyor. Açık 80 ms zaman sabitiyle azalıyor. Her yeni salımı bir kez sayıyoruz. Ardından süren iletkenlik aktarma hücresini etkilemeye devam ediyor. [Çevrimdışı hesap](src/SkinSeries.cs) bu ağırlıkları her ayak için ayrı izliyor ve ölçüm varsa eklem sinyallerini de hesaba katıyor.

| İkişer saniyelik [20 yapay uçuş](tests/HockReturnChecks.cs) | Varış başına sabit maliyet | Bir bölümü salıma bağlı maliyet |
|---|---:|---:|
| Varış başına maliyet (J/kg) | 0,002 | 0,001 + 0,001 × *w* |
| Tek ayak için gereken en yüksek başlangıç rezervi (J/kg) | 1,19825 | 0,81176 |
| Ayak başına varsayılan 1 J/kg sınırını aşan rota | 10 | 0 |

**Zamanlamanın payı ne?** İkinci formülde *w* birin altına düştüğünde toplam maliyet azalıyor. [Ayrı bir karşılaştırmada](tests/SkinRoute.cs) her ayağın deri ve eklem sinyallerinin toplam maliyetini ayrı ayrı koruduk. Her salım ağırlığının yerine aynı kaynağın rota boyunca hesaplanan ortalamasını koyduk. Tek tek ağırlıklarla hesaplandığında bu ortalamaya göre gereken rezerv üç rotada arttı, 17 rotada azaldı. İki saniye sonunda depolanan ısı ve net su dengesi 20 rotanın tamamında daha düşüktü. Sonraki gözlemleri de içeren ortalamayı yalnızca karşılaştırmada kullandık.

[Kültürdeki sıçan sinir hücreleriyle yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/24529383/), etkinlikle artan ATP gereksiniminin büyük bölümünü sinaptik kesecik döngüsüyle ilişkilendirdi. [İki Avustralya papağanı türündeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) buharlaşmayla soğumayı inceliyor. Salım kuralı, maliyetler ve solunum gecikmesi model varsayımı. Uçuş kaslarının işi bu iki hesabın da dışında. Hesaplar hareketi etkilemiyor. Afrika grisi için kalibrasyon yok.

## Parmakların yeri biliniyor, yük bilinmiyor

[Yana kaymadan](research.tr.md#kendi-dalında-daha-kısa-kayma) sonra model, ayağın ne kadar kuvvet uyguladığını ölçemese de parmakların daldaki yerini belirleyebiliyor. Önceden yük ölçümü eksikse deri sinyalleri de siliniyordu. Artık son duruş doğrulanabildiği sürece [deri devresi](src/PadOnset.cs) doku tepkisini ve sinapslara doğru yola çıkmış atımları koruyor. Basınç ölçümü eksildiğinde yükün geri dönüşünü öğrenen dizi yine kesiliyor. [Görsel eşleştirme](src/FeatherRenderer.cs) kare alınırken ayakların dal üzerindeki son konumlarını kullanıyor.

[Aynı kanat hareketini](tests/ShiftedSoleChecks.cs) iki farklı yerleşim hesabıyla inceledik. İkisi de ayakları dala uyarladı. Yalnız biri kayma mesafesini belirlemeden önce bacakların erişimini kontrol etti. 25 ms arayla alınan 14 karede, parmak eklemlerinin görünen uçlarından 24 yastık bölgesinin merkezini yeniden hesapladık. Sayımlar ilk düzeltmeyle başlayan son 250 ms’yi kapsıyor. Her satır tek bir benzetim.

| Yerleşim ve ölçek | Deriden çıkan / sinapsa varan / aktarma hücresinden çıkan atımlar | Deri ve eklemler birlikte | Tam yenilenme için enerji (J/kg) | Son anda depolanan ısı (J/kg) | Son andaki su değişimi (mg/kg) |
|---|---:|---:|---:|---:|---:|
| Uzun kayma, 1× | 125 / 125 / 21 | 248 / 248 / 32 | 1,01333 | 0,91486 | −0,01632 |
| Uzun kayma, 2× | 124 / 124 / 20 | 256 / 254 / 33 | 1,04067 | 0,93536 | −0,01632 |
| Kısa kaymalar, 1× | 4 / 4 / 0 | 156 / 156 / 20 | 0,63733 | 0,63372 | −0,01589 |
| Kısa kaymalar, 2× | 4 / 4 / 0 | 156 / 156 / 20 | 0,63733 | 0,63372 | −0,01589 |

Kısa kaymalarda deriden çıkan dört atım da sinapslara ulaştı. Deri devresindeki aktarma hücreleri ateşlenmedi. Bacak eklemlerinden gelen sinyaller ise 20 aktarma atımı üretti. Kare aralarındaki hareketi bilmiyoruz. Tek karede yapılan düzeltme bile sinyali değiştirebilir.

[Çevrimdışı hesap](tests/SkinBalanceChecks.cs) bu aralığa dolu enerji depolarıyla başlıyor. Enerji sütunu sayılan deri ve eklem sinyalleri için depoları tamamen doldurma maliyetini kapsıyor. Isı ve su hesabına son ana kadarki temel metabolizma bir kez giriyor. Daha sonra ulaşan sinyaller ve kasların yaptığı iş hesaba katılmıyor. [Pasifik papağancıklarının inişi](https://pubmed.ncbi.nlm.nih.gov/31385573/), [sinapslara enerji sağlanması](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçümlere dayanıyor. [Maliyet ve gecikme varsayımları](#uçuş-boyunca-tek-enerji-hesabı) Afrika grisi verileriyle kalibre edilmedi.

## Uçuş boyunca tek enerji hesabı

Tek bir 250 ms’lik aralık, başlangıçta depolar doluysa o sürenin maliyetini verir. Bu hesabı sekiz kez ayrı ayrı yapınca ayaklar her defasında dolu depoyla başlıyor. [Kesintisiz hesap](src/SkinSeries.cs) artık her ayağın enerji açığını ve vücudun henüz buharlaştırmadığı suyu sonraki aralığa taşıyor. Örtüşen okumalarda yalnızca yeni milisaniyeler ekleniyor. Arada veri kaybı, sensörün yeniden başlaması veya yetersiz rezerv varsa o dizi sürdürülemiyor. Çevrimdışı çalışan bu hesap uçuşu durduramaz.

**[Yirmi yapay uçuş](tests/HockReturnChecks.cs).** İki saniyelik her rotada deri ve bacak eklemlerinden gelen sinyalleri saydık. Ayak başına 1 J/kg varsaydığımızda her aralık tek başına bu bütçeye sığdı. Toparlanmayı kesintisiz izleyince **yirmi rotanın onunda bu rezerv yetmedi**. Tüm rotaları değerlendirmek için hesabı ayak başına 4 J/kg ile tekrarladık. Bütün değerler aynı vücut kütlesine göre hesaplandı.

| Ölçüm | Sekiz ayrı başlangıç | Kesintisiz hesap |
|---|---:|---:|
| Tüm rotalarda tek ayak için gereken en yüksek başlangıç rezervi | 0,982 J/kg | 1,19825 J/kg |
| İki saniye sonundaki net su kaybı | 20 rotanın tamamında daha az | 0,1041 ile 0,1161 mg/kg arası daha fazla |
| Sayılan sinyaller için tam toparlanmaya kadar gereken toplam enerji girdisi | Aynı | Aynı |

[Bağımsız hesap](tests/SkinRoute.cs) olası bütün kesintisiz aralıkları 1/4000 J/kg büyüklüğünde tam sayı birimleriyle kontrol etti. Her ayak bir milisaniyede üç birim geri kazanabiliyordu. Enerjinin o adımın dolumundan önce hazır olması gerekiyordu. Önceki enerji girdilerinden kalan buharlaşmayı ayrıca topladık. İlk aralıktan sonra 25 ms’de bir okumakla 250 ms’de bir okumak aynı sonucu verdi.

**[Hareketli dal](tests/SkinSeriesChecks.cs).** Aşağıdaki 400 yaklaşmanın her birinde son temas geometrisini 250 ms daha sabit tuttuk. Derideki sinir uçları 355 durumda yeni atımlar üretti. 229 durumda kesintisiz hesabın gerektirdiği rezerv iki ayrı tahmini de aştı. Bir parmak yastığında ayrı hesaplar 0,03975 ve 0,02875 J/kg verirken kesintisiz hesap 0,067 J/kg verdi. 380 durumda 500 ms sonunda hem depolanan ısı hem net su dengesi kesintisiz hesapta daha düşüktü.

Geri kazanım verimini %75, solunumun zaman sabitini 40 ms aldık. Bir sinyalin çıkışına 0,001, varışına 0,002 ve bir sonraki hücrede oluşan atıma 0,0005 J/kg ayırdık. [Sinapslardaki ATP ölçümleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) ve [iki Avustralya papağanı türündeki ısı ve su ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçekleri inceliyor. Sayılar Afrika grisi için doğrulanmış değerler değil. Hesap yalnızca seçili duyu sinyallerini kapsıyor. Uçuş kaslarının yaptığı işi içermiyor.

## Hareketli dalın iki ölçüm arasındaki hızı

Dal, parmak yastığına aynı anda ve aynı noktada iki farklı hızla ulaşabilir. [200 yapay hareket çiftinde](tests/SkinBalanceChecks.cs) dal durgun başladı, sürenin yarısında yastığa değdi ve aynı son derinlikte durdu. İlk temas hızı birinde diğerinin beş katıydı. Hareketi ortak başlangıç ölçümünden sonra ayrı bir dal kesitinde değiştirdik. Kuşlara bu yolları seçtirmedik veya uçurmadık.

Her derinlik ölçümü bir sonraki örneğe kadar geçerli kaldı. Referans hesapta her milisaniyede bir ölçüm aldık. Hareket sırasında alınan üç ölçüm iki yol için de aynı girdiyi verdi. **200 çiftin 186’sında** her iki yolun enerji maliyeti de düşük tahmin edildi. Son çeyreğin başına yakın bir ek ölçüm, ortalama mutlak hatayı 0,01945’ten 0,00749 J/kg’a düşürdü. 400 yolun 355’inde hata azaldı, 44’ünde aynı kaldı, birinde arttı.

| Milisaniyelik ölçümlerin karşılaştırması | Çift sayısı |
|---|---:|
| Hızlı temas daha çok enerji gerektirdi | 159 |
| Maliyet aynı kaldı | 38 |
| Hızlı temas daha az enerji gerektirdi | 3 |

**Su dengesindeki sıralama değişebiliyor.** Gönderilen, ulaşan ve aktarılan atımları 250 ms boyunca saydık. Her iki tarafta enerji deposu başlangıçta doluydu. Kalan enerji açığının kapanmasını ve gecikmeli buharlaşmayı hesaba katınca yedi çiftte iki yolun su dengeleri arasındaki fark yön değiştirdi. Bu son hesap yalnız sayılan olayları kapsıyor. Daha sonra gelebilecek sinyalleri içermiyor. Seçilen varsayımlarda eklenen her 1 J/kg metabolik enerji, depolanan ısıyı 0,625 J/kg artırdı ve su dengesini 0,0625 mg/kg düşürdü.

Karşılaştırma için enerji deposunun dolum hızını koruyup ek suyun anında buharlaştığını varsaydık. Yedi çiftin birinde sıralama yine değişti. Gözlem bittiğinde enerji açığı hâlâ kapanmamış olabiliyor.

[Ayrı hesapta](src/HeatWaterBalance.cs) enerji deposunun dolum verimini %75, solunum yanıtının zaman sabitini 40 ms aldık. [Sinapslardaki yerel enerji kaynağı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ile [iki Avustralya papağanında buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı sistemlerde ve ölçeklerde incelendi. Buradaki maliyet ve gecikme değerleri model varsayımları. Afrika grisinde bunlara karşılık gelen ölçümler elimizde yok.

**Temas kontrolü.** Yuvarlama nedeniyle 5.043 tam teğet noktasının 1.641’i ahşabın çok az içinde görünüyordu. [Deri duyusu](src/PadOnset.cs) artık yastık yarıçapının 10⁻¹⁴’üne kadar olan örtüşmeleri yok sayıyor. Aynı noktaların tümünde yarıçapın 10⁻¹²’si kadar yer değiştirmeyi algıladı. [20 ayrı uçuş simülasyonunda](tests/HockReturnChecks.cs) deri kanalları 1,55–1,80 saniye arasında 34–77 atım gönderdi. Bacak sinyallerini aynı zaman aralığında eklerken temel enerji giderini bir kez saydık. Basınç ve hareket modelleri değişmedi.

## Ayak yük almadan önce

[Uçuş modelinde](research.tr.md#yükü-önce-hangi-ayak-alıyor) iki saniyelik bir uçuşta ayakların yük almaya başlaması arasında 44 ms var. Parmak yastıkları dalın yüzeyine ne zaman ulaşıyor? [20 yapay yerel rotada](tests/PadOnsetChecks.cs) birer milisaniye arayla baktığımızda iki ayağın ilk örtüşme ölçümleri arasında **17–41 ms** vardı. İki ayakta da ilk örtüşme, yükün ilk kez ölçülmesinden önce görüldü.

[Yeni duyu devresi](src/PadOnset.cs) sekiz parmağın her birinde üç yumuşak parçanın orta noktasını [duruşun son hâlinden](src/Plumage.cs) okuyor. Her yastığın yarıçapının ne kadarının dalın kesiti içine girdiğini hesaplıyoruz. Dalın ucunda kesit düzlemine olan uzaklığı da hesaba katıyoruz. Bu yaklaşık hesapla kuvveti, derinin tamamını veya temasın kesin anını ölçemiyoruz. Tırnaklar bu devreye sinyal vermiyor.

Her ölçüm alındığı andan itibaren geçerli. Doku yanıtının zaman sabiti 12 ms, ona uyum sağlayan referansınki 60 ms. Aralarındaki farkın pozitif kısmının 12 katı, her yastıktaki üç duyu ucunu besliyor. Her yastığın ayrı gecikmeli sinapsları ve aktarma hücresi var. Bunlar sayısal varsayımlar. [*Forpus coelestis* türünün yüksek hızlı çekimlerinde](https://pubmed.ncbi.nlm.nih.gov/31385573/) temas sırasındaki ayak ve tırnak hareketleri ayrı ayrı izlenmiş. Bu çalışmadan Afrika grisine özgü sinir hücresi ayarları çıkaramayız.

| Ölçüm aralığı | Sırası ayırt edilebilen rotalar | İki ayakta da yükten önce örtüşme görülen rotalar | Bunların içinde ilk yük ölçümüne kadar iki tarafta da aktarma atımı görülenler |
|---|---:|---:|---:|
| 1 ms | 20 / 20 | 20 / 20 | 12 / 20 |
| 25 ms | 19 / 20 | 20 / 20 | 9 / 20 |
| 100 ms | 7 / 20 | 0 / 20 | Uygun çift yok |

Aynı yaklaşmanın her 25. veya 100. ölçümünü tuttuk. 25 ms aralıkta çizilen bacakları ayrıca bağımsız hesaplanan parmak konumlarıyla karşılaştırdık. Her ayakta ilk örtüşme ölçümünden sonra başlayıp ilk yük ölçümünü de kapsayan aralıktaki atımları saydık. Bu aralıkta sinapsa varan bir atım daha önceki bir girdiden kaynaklanabilir.

[Panel](src/CareReading.cs) başlangıcı son boşluk ile ilk örtüşme ölçümü arasına yerleştiriyor. İki ayak aynı aralıkta görünürse sıra belirsiz kalıyor. Örtüşme ve yük aynı karede başlarsa aradaki sinyali de bilemiyoruz. Devre yalnızca Jako’nun kendi dalını izliyor. Basınç girdisi, sabit iniş sırası ve hareket kararları değişmedi.

## Uçuşta bacaktan gelen sinyal

Parmaklar yük taşımazken bacaktan sinyal gelebilir mi? Zıt yönlerdeki [iki yapay uçuşta](tests/HockAfferentChecks.cs) duruşu 25 ms arayla okuduk. Her uçuşta, 11 ölçümün hiçbirinde yük taşıyan parmak saptanmayan 52 adet 250 ms’lik aralık bulduk. Bu aralıklar birbiriyle örtüşüyor. 52 aralığın tamamında iki bacaktan da duyusal atımlar ulaştı. Uçuş başına 38 aralıkta her iki bacakta da en az bir aktarma hücresi ateşledi. Ölçümler arasında temas olup olmadığını bilmiyoruz.

[Yeni devre](src/HockAfferents.cs) iki bacak parçası arasındaki açıyı [duruş son hâlini aldıktan sonra](src/FeatherRenderer.cs) okuyor. [Daldaki 72 duruş düzeltmesinde](tests/ShiftedSoleChecks.cs) aynı açıyı bir de kalça ile ayak arasındaki uzaklıktan hesapladık. İki yöntem uyuştu. Bir parça eklemden ayrılmış ya da uzamışsa o bacaktan ölçüm alınmıyor. 125 ms’yi aşan kesinti o bacağın sinyal geçmişini temizliyor.

[Evcil ördeklerdeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/5500993/) kas iğciklerinin ve tendon organlarının yanıtlarını ayrı ayrı ele aldı. Modelde gerilmeyi eklem açısıyla yaklaşık olarak temsil ediyoruz. Kas uzunluğunu veya tendon kuvvetini ölçmüyoruz. Bu ayarları Afrika grisine özgü ölçümlerle doğrulamadık.

* x, eklem açıklığının 180°’ye bölümüdür. Her milisaniyede r değeri 60 ms’lik zaman sabitiyle x’e yaklaşır. Açılma ve kapanma kanalları sırasıyla 2x + 32(x − r) ve 2(1 − x) − 32(x − r) ifadelerinin pozitif kısmını alır.
* Her kanalda [üç duyu ucu ve bir aktarma hücresi](src/NeckAfferents.cs) var. İletim 3 ms sürüyor. 90°’den 110°’ye ve 90°’den 70°’ye geçişlerde yönler yer değiştirirken atım zamanları aynı kaldı. Dört örnekleme düzeninde de değişim anını koruduk. [Panel](src/CareReading.cs) son 250 ms için göreli maliyeti gösteriyor. Her gönderim 1, varış 2, aktarma hücresi atımı 0,5 birim.

**Zamanlama ve ısı.** [Ayrı hesapta](src/HeatWaterBalance.cs) iki eklem de 90°’den başladı. 250 ms sonra ilki 110°’ye açıldı. İkinci eklemin gecikmesini 0 ile 249 ms arasında birer milisaniye artırdık. Sonraki 250 ms boyunca olay sayıları ve aralık sınırlarını aşan atım sayıları eşleşen en az ikişer örnekten 39 grup oluştu. Bunların 33’ünde depolanan ısının tepe değeri değişti. Aşağıdaki iki örnek aynı gruptan.

| Gecikme | Sonda depolanan ısı (J/kg) | En yüksek değer (J/kg) | Son su değişimi (mg/kg) |
|---|---:|---:|---:|
| 95 ms | 0,06450 | 0,06975 | −0,015375 |
| 170 ms | 0,06450 | 0,06450 | −0,015375 |

Örnek hesapta maliyet birimi başına 0,001 J/kg, sıfır temel oksijen tüketimi, ml oksijen başına 4 J ve 0,5 mg metabolik su, 0,25 W/kg mekanik güç, 0,5 W/kg kuru ısı kaybı ve 2 J/mg ile 0,25 mg/kg/sn buharlaşma kullandık. Diğer su akışları sıfır. Bu varsayımlar kuşun enerji ve su depolarını, kararlarını veya hareketlerini değiştirmiyor.

## Boyundan gelen sinyal

Dalda duran kuşun boynu, temas hesabı sonucunda ne kadar esniyor? [Görüntü motoru](src/FeatherRenderer.cs) başa uygulanan pasif yer değiştirmeyi model birimiyle [dört yön kanalına](src/NeckAfferents.cs) iletiyor. Kuşun başını kendisinin çevirmesi ya da olası bir yolun hesaplanması bu kanallara girdi sağlamıyor.

Her yönde duyarlılık katsayıları model birimi başına 32, 64 ve 128 olan üç sanal duyu ucu var. Bunlar yer değiştirmeyi 60 ms zaman sabitiyle uyum sağlayan bir referansla karşılaştırıyor. Yük kalkarken mevcut boyun modelinin 50 ms gevşeme süresini kullanıyoruz. Atımlar [ayrı sinapslardan](src/PlantarAfferents.cs) gecikmeli olarak bir aktarma hücresine ulaşıyor. Yeni ölçüm yalnızca sonraki adımları etkiliyor. Ölçüm arası 125 ms’yi geçerse, kamera yönü değişirse veya diğer kuş yeni oturuma geçerse iz sıfırlanıyor.

[Sayısal kontrolde](tests/NeckAfferentChecks.cs) baş 350 ms boyunca 0,05 model birimi ötede kaldı. O yöndeki kanal 17 atım gönderdi, aktarma hücresi dört kez ateşledi. 300 ms’lik gevşeme sırasında ters yöndeki kanal 15 atım gönderdi, aktarma hücresi iki kez ateşledi. Dört yönde de 1, 20 ve 100 ms aralıklarla ve düzensiz ölçümlerde sayılar aynı çıktı. Her dizi yükün başladığı ve kalktığı anı içeriyordu. Ölçümler arasındaki değişimler yine de kaçabilir.

[Hareketli tünekte güvercinlerle yapılan çalışmada](https://pmc.ncbi.nlm.nih.gov/articles/PMC5633612/) baş, gövde ve tünek ayrı izlendi. Güvercinler başlarını dönmeye karşı doğrusal yer değiştirmeye kıyasla daha iyi sabitledi. Burada yalnızca temas hesabının oluşturduğu yer değiştirmenin izdüşümünü ölçüyoruz. Süreler, katsayılar ve hücre sayıları model varsayımları. Bu gösterge hareket komutu vermiyor.

## Dört atım erken mi geldi geç mi?

Tahmin anında sekiz parmak yükü eşit paylaşıyordu. Her parmağın ara nöronlarından dört atım gelmişti. Atımların zamanı, 250 ms sonra hangi parmakların daha çok yük taşıyacağını öngörmeye yardım edebilir mi?

[Ayak duyu devresi](src/PlantarAfferents.cs) basınç artışına ve azalışına duyarlı kanalların verilerini bir sonraki adım üzerlerine yazmadan alıyor. [Yeni bağlantılar](src/GripRelay.cs) her parmak için iki kanalın atım sayıları arasındaki farkı kullanıyor. İkinci hesap ayrıca bu farkın ilk ve son 125 ms arasında nasıl değiştiğine bakıyor. Ağırlıklar sıfırdan başlıyor. İki hesap da parmakların yük paylarının daha sonra nasıl değiştiğinden öğreniyor. Tüm parmaklarda ortak olan sinyalin etkisi birbirini götürüyor.

[64 yapay tutuşta](tests/GripRelayChecks.cs) yük iki ayak arasında kaydı. İlk yeni tutuşta ise **her ayağın kendi parmakları arasında** kaydı. Başlangıçtaki basınç değişiminin büyüklüğü ve süresi de farklıydı. Ayrı dizilerde birbirine zıt iki ilişki öğrenildi. Her hücre iki ilişki ve iki zamanlama için toplam dört ilk tahminin ortalamasını gösteriyor. Hata, sekiz paydaki mutlak farklar toplamının yarısının yüzde karşılığı.

| Yeni tutuşta parmak başına atım | Yalnız sayı farkı | Zamanlamayla, ilişki korununca | Zamanlamayla, ilişki tersine dönünce |
|---|---:|---:|---:|
| 0 | %10 | %10 | %10 |
| 2 | %10 | %5,002 | %14,998 |
| 4 | %10 | %0,004 | %19,996 |

Son dağılımı tekrarlamanın hatası %10’du. [Önceki doku modelinin](src/GripForecast.cs) dört atımdaki hatası sırasıyla %8,924 ve %11,076 oldu. İlişki korunduğunda zamanlama işe yaradı. İlişki tersine döndüğünde hata, son dağılımı tekrarlamanın neredeyse iki katına çıktı. Örneklerde atım sayılarını özellikle eşleştirdik. Sonuçlar bu hesapla sınırlı.

[Panel](src/CareReading.cs) dört tahmini de aynı sekiz parmak üzerinden karşılaştırıyor. Bir görüntü düzeltmesi henüz doğrulanmamış öğrenmeyi iptal edebiliyor. Ağırlıklar oturum belleğinde kalıyor ve hareketleri yönetmiyor. 125 ms’lik ayrım, bilgi taşıyan her aralıkta eski katkıları 0,95 ile çarpma ve 1 birimlik düzenlileştirme katsayısı model seçimleri. [Pepperberg, Alex’i eğitimde kullanılmayan nesne çiftleriyle sınadı.](https://pubmed.ncbi.nlm.nih.gov/16812572/) Biz de öğrenilen ilişkinin yeni örneğe aktarılıp aktarılmadığı sorusunu aldık. Çalışma ayaklara özgü zamanlama değerleri vermiyor.

## Ayak daldan ayrıldıktan sonra

Basınç artışına duyarlı kanaldan gelen bir atım, parmak daldan ayrıldıktan sonra ulaşabilir. **72 yapay temasın 14’ünde** bu kanal, basınç içeren son aralık bittikten sonra bile yeni atım üretti. [Duyu hücresi](src/PlantarAfferents.cs) dokunun şekil değişimini daha yavaş değişen bir referansla karşılaştırıyor. İki değer azalırken aralarındaki fark hâlâ pozitif kalabiliyor. Tek bir atımdan ayağın dala değmeye devam ettiği sonucunu çıkaramayız.

[Her yaklaşmayı](tests/UnloadedTransmissionChecks.cs) aynı parmağa daha önce 20 ms yük uygulayarak tekrarladık. Bu kez basınç azalışına duyarlı kanal 72 temasın tamamından sonra atım üretti. Dal temasını çıkarıp yalnızca önceki yükü bıraktığımızda da aynı 72 zaman aralığının hepsinde bu kanalda atım vardı. Dal teması 51 durumda bu atımların sayısını artırdı, 21 durumda sayı aynı kaldı. Ön yük varken tahminden sonra yaklaşma hızını değiştirmek 48 karşılaştırmanın ikisinde sonraki toplam duyusal atım sayısını değiştirdi.

[Bedensel denge hesabı](src/HeatWaterBalance.cs) aynı milisaniye sınırından başlayan iki durumu karşılaştırıyor. Birinde basınç sıfırlanıyor, diğerinde yeni duyusal atım üretimi duruyor. İki kopyada da yoldaki atımlar ve ara nöronların durumu korunuyor. Tüm parmak yastıklarında iki doku değeri de 1/32’nin altına indiğinde en güçlü uyarım en fazla 24/32 oluyor. Basınç sıfırda kaldıkça eşiğe ulaşamıyor. Hesap son atımların ulaşmasını bekliyor ve ara nöron girişlerini kontrol ediyor. Bir ayağın rezervi yetmiyorsa sonuç vermiyor.

| Sinapsın toparlanması | En yüksek ek enerji girdisi (J/kg) | Tutulan ek ısı (J/kg) | Net su farkı (mg/kg) |
|---|---:|---:|---:|
| Sabit | 0,05128 | 0,03205 | −0,003205 |
| Etkinliğe bağlı | 0,05703 | 0,03564 | −0,003564 |

Her satır iki yükten sonra ek enerji girdisinin en yüksek olduğu durumu gösteriyor. [Önceki maliyet varsayımlarını](#bir-dokunuştan-geriye-ne-kalıyor) koruduk. İki modelde de ek enerji girdisi 29 durumda iki ayrı etkinin toplamının üstünde, 43 durumda altında kaldı. Her tahmini 400 ms sıfır basınç vererek doğruladık. Kalan enerji açığını ve henüz buharlaşmamış suyu da hesaba kattık.

[Ördek gagası derisindeki ölçümlerde](https://pubmed.ncbi.nlm.nih.gov/36607222/) mekanik uyaran değişirken hızla uyum sağlayan duyusal atımlar gözlendi. Bu çalışmadan Afrika grisinin ayağına özgü süre veya enerji değeri çıkaramayız. Hesap ayrı çalışıyor. Uçuş ve kavrama değişmedi.

## Hangi basınç izine daha çok ağırlık veriliyor?

[Yeni bağlantı](src/GripForecast.cs), 24 noktadaki üç dağılımı birleştirmeyi öğreniyor. Girdileri son basınç örüntüsü, daha hızlı değişen doku tepkisi ve daha yavaş değişen uyum izi. Başlangıçta üçü eşit ağırlıkta. Ağırlıklar sıfırın altına inmiyor ve toplamları bir. Model her tahmini, yapıldığı andaki ağırlıklarla değerlendiriyor. Sonuç ancak bundan sonra yeni tahmini etkileyebiliyor.

[Ayak tabanındaki duyu devresi](src/PlantarAfferents.cs) kendi saatine göre 250 ms arayla örnek sağlıyor. İki ölçüm arasındaki bir değer ancak ikinci ölçüm geldiğinde hesaplanabiliyor. Panel bu durumu belirtiyor. Tutuş kesilirse bekleyen örnek iptal ediliyor. Aynı kareyi tekrar okumak yeni kanıt eklemiyor. Tahminlerin birbirinden ayrıldığı her örnekte eski hataların karelerinin ağırlığı 0,95 ile çarpılıyor. Eşit ağırlıktan sapmanın karesi için 0,0001 katsayısı kullanılıyor. Bunlar model varsayımları. Bağlantı ağırlıkları çalışma belleğinde kalıyor ve hareket kararlarına katılmıyor.

### Farklı bir tutuşta ilk tahmin

[Ayrı hesapta](tests/GripForecastChecks.cs) 96 tahmin boyunca basınç iki ayak arasında yer değiştirdi. Sonra doku geçmişini temizleyip bağlantı ağırlıklarını koruduk. Bu kez basınç **her ayağın kendi içinde**, karşılıklı parmaklar arasında yer değiştirdi. İki ayağın toplamları hep eşitti. Basınç değişiminin büyüklüğünü de değiştirdik. Tabloda her yeni örüntüdeki ilk hata, toplamı bire eşitlenmiş dağılımın yüzdesi olarak veriliyor.

| Aralık içindeki yön | Öğrenilen ağırlıklar | Eşit ağırlıklar | Son örüntüyü tekrarlama |
|---|---:|---:|---:|
| Korundu | %1,65 | %5,22 | %9,00 |
| Tersine döndü | %15,25 | %12,31 | %9,00 |

Aynı deneyim ilk durumda yardımcı oldu, ikincisinde hata büyüdü. Yönün değiştiği ayrı bir dizide 49. tahminde hata %16,36’ya çıktı. 96. tahminde model bütün ağırlığı son basınç örüntüsüne vermişti. Hata hâlâ %12’ydi.

## Ayaklardan gelen sinyal bellekten farklıysa

Ölçüm kesintisinin iki yanında da bir ayağın toplam basınç sinyalindeki payı %75’ti. Yakın geçmişe dayanan tahmin hâlâ %50’ydi. [İzleme paneli](src/CareReading.cs) artık ölçülen dağılımdaki değişimi ve tahmin hatasını ayrı gösteriyor.

[Tutuş belleği](src/GripContinuity.cs), [duyu hücrelerine](src/PlantarAfferents.cs) ulaşan doku deformasyonunun ve daha yavaş değişen uyum izinin birer kopyasını tutuyor. Her iz, 24 noktadaki bir sonraki dağılım için ayrı bir tahmin sağlıyor. Her örüntüyü kendi toplamına bölüp mutlak farkların toplamının yarısını alıyoruz. Tüm sinyaller yarıya inse de dağılım aynı kalıyor. Bu ölçü tek başına kavramanın gücünü gösteremiyor.

[Ayrı hesapta](tests/GripComparisonChecks.cs) bir ayağın payı 100 ms içinde %50’den %75’e yükseldi. Yükselişin başında ve sonunda ölçüm aldık. 100 ms aradan sonra tekrar ölçtük. Bütün değerler yüzde cinsinden. Son üç sütun tahmin hatalarını gösteriyor.

| Sonraki pay | Ölçülen değişim | Yakın geçmiş | Doku | Yavaş uyum |
|---:|---:|---:|---:|---:|
| 75 | 0 | 25 | 2,88 | 14,27 |
| 50 | 25 | 0 | 22,12 | 10,73 |
| 60 | 15 | 10 | 12,12 | 0,73 |
| 87,5 | 12,5 | 37,5 | 15,38 | 26,77 |

Hangi tahminin daha yakın olduğu sonraki ölçüme göre değişti. Biri düzensiz dört örnekleme düzeninde, aynı doğrusal yükseliş için iki doku izi de 64 örnekte bağımsız hesapla eşleşti. Yakın geçmiş hesabı iki ölçüm arasında son değeri sabit tuttuğundan örnekleme sıklığından etkilenebiliyor. Ölçüm boşluğunda fazladan sinir atımı veya adım üretilmiyor. Karşılaştırma yalnızca çalışma belleğinde kalıyor ve hareket kararlarına bağlanmıyor.

[Pasifik papağancıklarında temas anında parmak ve tırnak hareketleri yüzeye göre değişti](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Tavuk ayak bileğindeki ölçümlerde hızlı uyum gösteren duyu lifleri gözlendi](https://pubmed.ncbi.nlm.nih.gov/1436491/). Bunlar farklı tür ve dokulara ait bulgular. 12, 60 ve 250 ms değerleri model varsayımları. Afrika grisinin parmak yastıkları için elimizde böyle bir ölçüm yok.

## Son sinyal ulaştıktan sonra

Bir simülasyonda parmak 5 ms boyunca yük taşıdı. Kopyada yeni sinyal üretimini durdurduk. Yolda hiç sinyal kalmamıştı. Yine de 3 ms geçtikten sonra ara nöronlar iki kez daha ateşledi. Son atım durdurmadan 5 ms sonra geldi. Atım başına 12/4096 J/kg tüketim ve %75 verim varsayımıyla bu iki atımın tükettiği enerjiyi yerine koymak için 0,0078125 J/kg ek enerji gerekti.

[Yeni hesap](src/HeatWaterBalance.cs) tamamlanan son milisaniyeden başlıyor. İki ayakta yoldaki sinyalleri, sinaptik salımı ve ara nöronların ateşlemesini izliyor. Üç milisaniyelik iletim süresi geçince her ara nörona gelen uyarım yalnızca azalabiliyor. Hepsi eşik altına düştüğünde [zar gerilimi modeli](src/PlantarAfferents.cs) artık eşiği aşamıyor. Hesap her milisaniyede yerel rezervleri kontrol ediyor. Enerji yetmezse tahmin vermiyor. Basıncın kalkması yeni sinyaller üretebileceği için onu ayrı ele alıyoruz.

[Hareketli dala 216 yaklaşımı](tests/QuietTransmissionChecks.cs) önce doğrudan, sonra aynı parmağa önceden 20 ms yük uygulayarak hesapladık. Yaklaşma başladıktan 9, 15 veya 22 ms sonra yeni sinyal üretimini durdurduk. Her satır **durdurmadan 3 ms sonra hâlâ yeni atım üreten** örnekleri sayıyor.

| Ön yük | Sabit hızla toparlanma | Etkinliğe bağlı toparlanma | Geç atım sayısı farklı olan örnekler |
|---|---:|---:|---:|
| Yok | 104 | 104 | 0 |
| Var | 32 | 123 | 122 |

Fark çıkan 122 örneğin tümünde etkinliğe bağlı model daha fazla geç atım üretti. Yalnızca ön yük uygulandığında her üç kesim anında da iki modelin geç atım sayıları eşitti. İlk tahminin ardından yaklaşma hızının değişmesi, etkinliğe bağlı modelde her satırdaki 144 karşılaştırmanın yalnızca birinde geç atım sayısını değiştirdi. Toplam 864 hesapta ara nöronların zar gerilimini ayrıca doğrudan sinyallerin çıkış zamanlarından hesapladık.

İki ayağın birlikte incelendiği 24 ayrı örneğin dördünde iki saniye sonra hâlâ enerji açığı vardı. Altı saniyede, adım adım hesaplanan enerji, ısı ve su değişimleri 24 örneğin tümünde tahminle eşleşti. Buharlaşma ısısı sabitken depolanan ısıdaki kalan değişimi bulmak için dolum enerjisinden başlangıçtaki açığı ve buharlaşmayla kaybedilen ısıyı çıkarıyoruz. Yalnızca başlangıçtaki açığın ısısı önceden hesaba girmişti.

[Civcivlerin işitme sinapsları](https://pmc.ncbi.nlm.nih.gov/articles/PMC3257163/), [sinir uçlarında ATP kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) çalışmaları modelin ayrı bölümlerine dayanak sağlıyor. Süreler ve maliyetler simülasyon varsayımları. Afrika grisinin ayağına özgü eşdeğer ölçümlerimiz yok. Hesap ayrı çalışıyor ve hareket ya da karar üretmiyor.

## Bir dokunuştan geriye ne kalıyor?

Bilgisayarda oluşturduğumuz ayak modelinde parmak, hareketli dala değmeden önce kısa süreli bir yük taşıdı. İlk temas, bir sonrakinin enerji maliyetini değiştirebilir mi? [Her ayağın enerji hesabında](src/HeatWaterBalance.cs) iki modeli karşılaştırdık. İlkinde sinaps sabit hızla toparlanıyor. İkincisinde sinapsa yakın zamanda ulaşan atımlar toparlanmayı bir süre hızlandırıyor. İki model de [aynı beş basınç kanalını](src/PlantarAfferents.cs) kullanıyor. Maliyetlerini ayrı hesapladık.

[Karşılaştırmada](tests/FootTransmissionChecks.cs) 126 yapay yaklaşmanın her birini önce tek başına, sonra aynı parmağa 20 ms basınç uyguladıktan sonra hesapladık. İlk basıncı tek başına da inceledik. İniş içeren 252 kaydın hepsinde daha hızlı toparlanma toplam salım ağırlığını artırdı. Bunların 126’sında ara nöronların atım sayısı aynı kaldı. Sinyal güçlense de bir sonraki atım için gereken eşiğe ulaşmayabiliyor.

Her kayıtta etkinliğe bağlı modelin sonucundan sabit modelin sonucunu çıkardık. İki temasın birlikte yarattığı farktan da her birinin tek başına yarattığı farkı çıkardık. **126 çiftin 84’ünde bu işlemden sonra da ek ara nöron atımı kaldı.** Diğer 42’sinde salım değişti, ek atım oluşmadı. Sabit hızlı yaklaşma ile değişken hızlı yaklaşmayı karşılaştırdığımız 168 örneğin 14’ünde iki model arasındaki maliyet farkı değişti.

| İki kontrolün etkisi çıkarıldıktan sonra | En düşük ek maliyet | En yüksek ek maliyet |
|---|---:|---:|
| Depoyu doldurmak için gereken enerji (J/kg) | 0,00179 | 0,01150 |
| Tutulan ısı (J/kg) | 0,00112 | 0,00719 |
| Net su değişimi (mg/kg) | −0,000112 | −0,000719 |

Hesap, 144 ms sonrasında kalan enerji açığının kapanmasını ve gecikmeli buharlaşmayı da içeriyor. Atımın çıkışı, varışı, salım ağırlığı ve ara nöron atımı için sırasıyla 1, 2, 4 ve 12 birim kullandık. Bir birim 1/4096 J/kg, dolum verimi %75. Çarpışma ısısını hesaba katmadık.

Ayrı bir çalışmada 64 yük değişimi için kopyalarla hesaplanan enerji depoları ve beden dengesi, aynı girdinin devamında elde edilen değerlerle uyuştu. Bunların 32’sinde 250 ms süren kayıt penceresi eski örnekleri silmeye başlamıştı. Bir zaman aralığının ortalamasından basıncın son değerini çıkarmıyoruz. Daha önce yola çıkan atımlar yine de sinapsa ulaşabiliyor.

[Civcivlerin işitme sinapsları](https://pubmed.ncbi.nlm.nih.gov/21409439/), [sinaps uçlarında ATP kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) modelin farklı bölümlerine dayanak sağlıyor. Sayılar simülasyondan geliyor. Afrika grisinin ayağına ait karşılık gelen ölçümler elimizde yok. Bu hesap çevrimdışı çalışıyor ve uçuş ya da kavrama kararlarına karışmıyor.

## Ayakta iki ek sinyal

Bir temas örneğinde yaklaşma hızı biraz değiştiğinde ilk üç basınç kanalının maliyeti 9,5 birimde kaldı. İki ek hücre grubunu da hesaba katınca aynı karşılaştırmada maliyet 28,5 birimden 38,5 birime çıktı. İkisi de süren basınca duyarlı, ancak farklı yüklerde uyarılma eşiğine ulaşıyorlar.

[Her ayak için ayrı yürütülen isteğe bağlı hesap](src/HeatWaterBalance.cs), [sinyalin](src/PlantarAfferents.cs) çıkışını, varışını ve sonraki hücreye iletimini izliyor. Basıncın kalktığı ya da yükün öbür ayağa geçtiği 16 öngörü, aynı girdilerle ilerleyen asıl akışla uyuştu. Yeni sinyaller kesildiğinde yolda olanların varışını ayrıca denetledik.

[Hareketli destek hesabında](tests/FullPadChecks.cs) 102 başlangıç temasıyla ilk tahminden sonra hızın değiştiği 204 durumu karşılaştırdık. İki ek grup 306 koşunun tamamında maliyeti artırdı. **Başlangıç durumuna göre fark** yalnızca iki karşılaştırmada değişti. İkisinde de ilk hız 190 piksel/sn, geri sekme katsayısı 0,5 idi. Hiçbir fark yön değiştirmedi.

En büyük ek maliyet 48 birimdi. Çıkış, varış ve sonraki iletim için sırasıyla 1, 2 ve 0,5 ağırlık, birim başına 1/4096 J/kg ve %75 yenilenme verimi varsaydık. Bu durumda 0,015625 J/kg ek enerji gerekiyor. Yenilenme ve gecikmeli buharlaşma tamamlandığında modelde yaklaşık 0,00977 J/kg daha fazla ısı kalıyor ve 0,000977 mg/kg daha fazla su kayboluyor. Çarpışma ısısı bu karşılaştırmanın dışında.

[Sinapslarda enerji tüketimi](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türünde serinleme](https://pubmed.ncbi.nlm.nih.gov/29440360/) çalışmaları hesabın farklı bölümlerine dayanak sağlıyor. Eşikler, maliyetler ve solunuma ait gecikme model varsayımları. Bu değerler için elimizde Afrika grisine ait ölçüm yok. Hesap uçuşu veya kavramayı yönlendirmiyor.

## Basınç kalktıktan sonra

[Hareketli dalda 569. örnekte](tests/ReturnedRailChecks.cs) zaman kayması 0,375 ms, sıra 0, döngü 0. Basınç 19. milisaniyede bitmişti. [Doku ve hücre zarlarının durumunu](src/PlantarAfferents.cs) sıfır yükle ilerlettiğimizde üç sinyal çıktı, üç sinyal ulaştı ve iki röle atımı oluştu. Toplam on sinyal birimi. Önceki tahmin 0,33 iken öğrenilen payla tahmin 9,61 oldu.

[Enerji hesabına](src/HeatWaterBalance.cs) gerçekleşen on birim giriyor. Modeldeki varsayımlara göre toparlanmak için 0,003255 J/kg gerekiyor. Isı 0,002035 J/kg artıyor, net su kaybı 0,000203 mg/kg oluyor. Tahminin kendisi enerji harcatmıyor.

İkinci bir yük bu tahmini bozabilir. Üstteki grafikte en yüksek dönüş hızında iki basınç dalgası görülüyor. 24. milisaniyede yalnızca ilki biliniyor. Altta kesik çizgiler 56. milisaniyeye kadar gözlenen maliyeti, noktalar ikinci dalga gelmeden yapılmış tahminleri gösteriyor. Gölgeli bölümde ikinci yük artık gelmiyor.

![Tahminler aynı noktadan başlıyor, 16 temasta ayrışıyor ve ikinci yük kalktıktan sonraki sekiz temas boyunca sıfırın üzerinde kalıyor.](return-pressure.svg)

[Ördek gagasındaki sinir uçları mekanik uyarının başında ve sonunda yanıt verdi](https://elifesciences.org/articles/84179). [Pasifik papağancıkları dala değerken tutuşlarını yüzeye göre ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). Başka deneylerde [sinapslarda ATP kullanımı](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [Avustralya papağanlarında sıcakta buharlaşmayla su kaybı](https://pubmed.ncbi.nlm.nih.gov/29440360/) ölçüldü. Dokunma, enerji ve suyla ilgili bu bulgular Afrika grisinin bu yüklere vereceği yanıtı ölçmüyor.

## Bir milisaniye sonra

![Basınç artışı kanalı ilk iki koşulda 16, diğer ikisinde 17. milisaniyede ateşleniyor. Şeritler hangi ölçüm anlarında maliyetin değiştiğini gösteriyor.](entry-phase.svg)

[89. örnekte](tests/ReturnedRailChecks.cs) bir nokta hareketli bir desteğe yaklaşıyor. Son gözlemden sonra bağıl ivmedeki değişim 3. milisaniyede işaret değiştiriyor. Temas anı 4'ten 4,011706 ms'ye kayıyor, hız 240'tan 239,205 mm/s'ye düşüyor. Burada 1.000 piksel bir metreyi temsil ediyor. Dört satır sırasıyla başlangıç koşulunu, yalnız zamanın, yalnız hızın ve ikisinin birlikte değiştiği durumları gösteriyor.

Üstteki V, basınç artışını algılayan hücrenin sıfırlanmadan hemen önceki gerilimi. Grafikte bu değer V* eşiğine bölündü. Yalnızca hızı değiştirince 16. milisaniyedeki oran 1,00298'den 0,99965'e iniyor. İlk sinyalin çıkış anı t1 bir adım gecikiyor. 26. milisaniyedeki yeni çıkış kayboluyor. Üç çıkış, üç varış ve iki röle atımı eksilince 96 ms içindeki toplam maliyet Σ 29'dan 19'a düşüyor. Alttaki şeritler her φ kaymasında başlangıç koşuluna göre farkı gösteriyor. Gri alanlarda fark yok. İki teması da yarım milisaniye kaydırınca ikisinin de maliyeti 28,5 oluyor.

[Modelin varsayımlarıyla](src/HeatWaterBalance.cs) on birimlik azalma, toparlanma sonunda yerine konacak enerjiyi 0,003255 J/kg, ısıyı 0,002035 J/kg ve net su kaybını 0,000203 mg/kg azaltıyor. Dengeye yalnızca gerçekleşen olaylar giriyor.

[Pasifik papağancıkları temas anında ayak hareketlerini yüzeye göre ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Tavukların ayak bileğindeki bazı algılayıcılar uyarının başında kısa yanıt verebiliyor](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Sinaps etkinliği yerel ATP üretimi gerektiriyor](https://pubmed.ncbi.nlm.nih.gov/24529383/). [İki Avustralya papağanı türünde sıcak altında buharlaşmayla su kaybı arttı](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu çalışmalar Afrika grisinin ayağına özgü eşik, zaman adımı veya dönüşüm katsayılarını belirlemiyor.

## Üç sinyal ve ardından iki atım

![21 ile 32. milisaniye arasında biriken maliyet. Üç sinyalin çıkışı üç, varışı altı birim tutuyor. Sonraki iki atımla toplam ona ulaşıyor.](bounded-cost.svg)

[801. temasta](tests/Measure-SupportEdge.ps1) zaman kayması 0,875 ms, sıra 2 ve döngü 2. Bir sonraki basınç en düşük düzeyde bile olsa üç hücre 22. milisaniyede eşiğe ulaşıyor. Turkuaz basamaklar 21. milisaniyede kesin olan kısmı gösteriyor. O sırada yolda sinyal yoktu, ancak üç yeni sinyalin 25. milisaniyede ulaşacağı belliydi. Turuncu basamaklar bu örnekte 26. ve 29. milisaniyelerde oluşan iki röle atımını gösteriyor.

[Ayak modeli](src/PlantarAfferents.cs) her parmak yastığında sıfır ve tam basıncı ayrı ayrı hesaplıyor. Basınç arttıkça sürekli basınç ve artış kanallarının yanıtı güçleniyor, azalma kanalının yanıtı zayıflıyor. Kanalların ayrı sınırları bir sonraki sinyal sayısını dıştan sınırlıyor. Bu sinyaller röleye ulaşana kadar hücrenin başlangıç durumunu önceki sinyaller belirliyor. Sonraki adımlarda hücrelerin farklı anlarda sıfırlanması sonucu değiştirebiliyor.

[Enerji, ısı ve su dengesine](src/HeatWaterBalance.cs) yalnızca gerçekleşen olaylar giriyor. Bu örnekte on birimi yerine koymak için 0,003255 J/kg gerekiyor. Toparlanma sonunda ısı değişimi +0,002035 J/kg, su değişimi −0,000203 mg/kg. Zaman sabitleri ve dönüşüm katsayıları simülasyona ait varsayımlar.

[Pasifik papağancıkları dala değdiklerinde parmak ve pençe hareketlerini yüzeye göre ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). Başka çalışmalarda [ördek gagasında dokunmayla oluşan akımlar](https://pubmed.ncbi.nlm.nih.gov/36607222/), [civcivlerin işitme nöronlarında sinyallerin birikmesi](https://pubmed.ncbi.nlm.nih.gov/7983529/) ve [iki Avustralya papağanı türünde sıcak altında buharlaşma ve metabolizma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ölçüldü. Bu çalışmalar Afrika grisinin ayağındaki tek bir duyu sinyalinin süresini veya maliyetini vermiyor.

## Temas bittikten sonra gelen atım

![18. milisaniyede basınç sıfır. 19. milisaniyede üç sinyal ulaşıyor. Sinaptik girdi azalırken röle 24. milisaniyede eşiği aşıyor.](relay-window.svg)

Grafik [hareketli dal hesabında](tests/Measure-SupportEdge.ps1) 0,875 ms kayma, 2 numaralı sıralama ve 2 numaralı döngüdeki 827. teması gösteriyor. P her milisaniyenin ortalama basıncı. Sürekli basınç kanalında üç sinyal 19. milisaniyede ulaşıyor. Toplam iletkenlik g azalırken röle hücresinin zar gerilimi V yükselmeyi sürdürüyor. Grafik, eşik değerine göre ölçeklenen gerilimi sıfırlamadan hemen önce gösteriyor.

Veriler 21. milisaniyede geldiğinde yolda sinyal yok ve V değeri 0,713. 22. milisaniyede çıkacak yeni bir sinyal en erken 25. milisaniyede ulaşabilir. Bu nedenle [sinaps ve hücre zarı hesabı](src/PlantarAfferents.cs) üç adım sonrasına kadar uzanabiliyor. V değeri 24. milisaniyede 1,084'e ulaşıyor, hücre ateşliyor ve gerilim sıfırlanıyor. Sonraki yükü farklı biçimlerde değiştirdiğimiz 600 yapay devam dizisinde de aynı atım oluştu.

Kalan sürede maliyet oluşturan tek olay bu röle atımıydı. Modeldeki varsayımlarla yarım birimlik harcamayı yerine koymak için 0,000163 J/kg gerekiyor. Toparlanma sonunda ısı değişimi +0,000102 J/kg, su değişimi −0,000010 mg/kg. Tahminler bu dengeye girmiyor.

[Civcivlerin işitme nöronlarında yavaş yanıtların toplandığı görüldü](https://pubmed.ncbi.nlm.nih.gov/7983529/). [Pasifik papağancıkları temasta parmak ve tırnaklarını yüzeye göre ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Sinaptik etkinliğin ATP maliyeti var](https://pubmed.ncbi.nlm.nih.gov/24529383/). [İki Avustralya papağanı türünde sıcak ortamda buharlaşma ve metabolizma ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu çalışmalarda farklı dokular veya türler incelendi. Buradaki gecikme, gerilim eşiği ve maliyet dönüşümleri simülasyon için seçilen sayısal varsayımlar.

## Basınç sürerken sinyaller kesilirse

[Anlık ölçüm dizisinde](tests/Measure-PressurePoints.ps1) 4 ms aralıklı 380. temasa bakalım. Basınç artışını ileten ilk atım 71. milisaniyede geldi. Ayak modeli 72. milisaniyede basıncın sürmesi için 0,926 tahminini verdi. 76. milisaniyede parmak hâlâ yük taşıyordu. Buna rağmen 72. milisaniyenin hemen ardından 103. milisaniyenin sonuna dek izlediğimiz üç kanalda yeni sinyal yoktu.

[Yeni bağlantı](src/HeatWaterBalance.cs) veri geldiği anda basıncın kaç parmakta süreceğine dair **tahmini** kullanıyor. Sonraki ölçümler basınç belleğini eğitebiliyor. Eski tahmini geriye dönük değiştiremiyor. Her ayak, sinyal maliyetiyle ilişkiyi ancak ilk atımdan sonraki 32 ms tamamlandığında öğreniyor.

[Hareketli dal hesabında](tests/Measure-SupportEdge.ps1) 0,375 ms kayma, 2. sıralama ve 0. döngüdeki 156. temasta yoldaki üç sinyalin maliyeti zaten altı birimdi. Düşük basınç beklentisi tahmini en fazla altıya kadar indirebildi. Gerçekleşen maliyet yedi birimdi. Bu örnekte depoyu yenilemek 0,002279 J/kg gerektiriyor. Süreç tamamlandığında ısı 0,001424 J/kg artıyor, su 0,000142 mg/kg azalıyor. Bu hesaba yalnızca gerçekleşen sinyaller giriyor.

[Sinir uçlarında etkinliğin yerel ATP ihtiyacıyla bağlantısı ölçüldü](https://pubmed.ncbi.nlm.nih.gov/24529383/). [Pasifik papağancıkları temasta parmak ve tırnak hareketlerini yüzeye göre ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [İki Avustralya papağanı türünde sıcak ortamda metabolizma ve buharlaşma incelendi](https://pubmed.ncbi.nlm.nih.gov/29440360/). Buradaki 32 ms süre, sinyal ağırlıkları ve dönüşüm katsayıları model varsayımları. Afrika grisinin ayağına özgü karşılıkları için elimizde ölçüm yok.

## Basınç düşüşü ne kadar sürdü?

[Her ayak](src/PlantarAfferents.cs) basınç verisini aldığında iki süreyi izliyor. İlk yükselen sinyalin üzerinden ne kadar geçti? Son iki ölçüm arasında ne kadar zaman vardı? Toplamları tahmin için yaklaşık bir zaman ölçeği veriyor. Model bir sonraki ölçümün değerini ve zamanını önceden bilmiyor.

Model, [aynı parmakların](#sonraki-ölçüm-bize-ne-söylüyor) ne kadarında basıncın süreceğini tahmin ediyor. Bir örneği ancak yeni bir ölçüm tamamlayabiliyor. Her ayak oturum boyunca tamamlanan örneklerden ağırlıkları öğreniyor. Eksik ölçüm, basıncın sıfıra düştüğü anlamına gelmiyor.

![Değişken ölçüm aralığı kullanılan iki dizide de birikimli ortalama kare hata önceki tahminin altına iniyor.](pressure-clock.svg)

[Anlık ölçüm karşılaştırmasında](tests/Measure-PressurePoints.ps1) `-Cadence` seçeneğiyle 384 üçgen yük eğrisi kullanılıyor. Solda her eğri dört farklı ölçüm sıklığında aynı belleğe giriyor. Sağda aralıklar her temas sırasında değişiyor. Turuncu eğri yalnızca basınç düşüşünü, yeşil eğri zamanı da hesaba katıyor. Yatay eksen değerlendirilen tahmin sayısını gösteriyor. Eğriler onuncu tahminden başlıyor ve ilk dokuz hatayı da içeriyor.

[Pasifik papağancıkları konarken parmak ve tırnak hareketlerini yüzeye göre ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Avustralya'da iki papağan türünde sıcakta buharlaşma ve metabolizma ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29440360/). Afrika grisinde bu zaman ağırlıkları ve tek bir duyu sinyalinin enerji maliyeti için iki çalışma da ölçüm sunmuyor. Bu değerler model varsayımları.

## Sonraki ölçüm bize ne söylüyor?

[Ayak modeli](src/PlantarAfferents.cs), o ayakta 32 ms’den uzun süre basınç artışı atımı iletilmedikten sonra başlayan sinyal dizisini izliyor. Başlangıçta birlikte sinyal veren ve veri paketi ulaştığında hâlâ pozitif basınç girdisi olan parmakları seçiyor. Üçü bu koşulu sağlıyor ve sonraki ölçümde ikisinde basınç kalıyorsa sonuç 2/3 oluyor. Ayak bundan tek örnek olarak öğreniyor.

Eksik ölçüm sonuç vermiyor. Ölçülen sıfır geçerli bir sonuç. Ara değerler, diğer parmaklar ve aynı andaki tekrarlar ek örnek oluşturmuyor. Her ayakta anlık ölçümler ve farklı sürelerdeki aralık ortalamaları ayrı tutuluyor. Kesintide yarım tahminler iptal ediliyor. Tamamlanmış örneklerden öğrenilenler oturum belleğinde kalıyor.

![Dört ölçüm aralığındaki hata. Basınç düşüşü 1, 4 ve 8 ms’de yararlı. 16 ms’de hata biraz artıyor.](pressure-persistence.svg)

[Anlık ölçüm karşılaştırması](tests/Measure-PressurePoints.ps1) her aralıkta aynı 384 üçgen yükü örnekliyor. Turuncu A geçmiş ortalamayı, yeşil B ayrıca basınç düşüşünü kullanıyor. Çubuklar geçmiş veriye dayanan n tahminin ortalama kare hatasını gösteriyor. 4 ms’de hata **0,2078’den 0,0609’a** düştü. 16 ms’de **0,0262’den 0,0275’e** çıktı. 16 ms arayla alınan 122 uygun örneğin yalnız üçünde sonraki ölçümde basınç vardı. Aralığı uzatınca hem tahminin kapsadığı süre hem de hesaba girebilen temaslar değişiyor.

[Pasifik papağancıkları parmak hareketlerini yüzeye göre ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Ördek gagasında hızla uyum sağlayan duyu lifleri ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29109250/). Bunlar farklı tür ve dokulara ait bulgular. Tahmin yöntemi, zaman aralığı ve ağırlıklar model için seçildi. Tek bir pozitif ölçüm güvenli kavramayı kanıtlamıyor.

## Temas sırasında enerji nereye gidiyor?

[Temas modeli](src/HeatWaterBalance.cs) artık bağıl hareket enerjisini, esnek biçim değişiminde depolanan enerjiyi ve kalıcı biçim değişimindeki kaybı ayırıyor. Üçünün toplamı her an başlangıçtaki bağıl hareket enerjisine eşit. Yük azalırken geri verilen enerji harekete katılıyor. Tekrar eklersek iki kez saymış oluruz.

![İki kuvvet eğrisi. 21. milisaniyede üstteki sıfıra inmiş, alttakinde hâlâ yük var.](contact-energy.svg)

Örnekte dal ile gövdenin kütleleri eşit. Birbirlerine göre 0,245833 m/s hızla yaklaşıyorlar. Tam esnek olan bu örnekte yük 20,5 ms sürüyor. Turuncu nokta yükün bittiği anı gösteriyor. Taralı alan sarı sinyalden önceki son milisaniyede aktarılan itmeyi gösteriyor. Sağdaki sayılar kuşun kütlesinin kilogramı başına ortalama kuvvet ve son andaki kuvvet.

- **Üstte** temas 0,375 ms’de başladı. Sinyal geldiğinde arada 30,73 µm açıklık vardı. Son milisaniyenin ortalama kuvveti hâlâ 1,103 N/kg idi.
- **Altta** temas 0,875 ms’de başladı. Sinyal geldiğinde yük 1,082 N/kg idi ve 49,84 µJ/kg enerji hâlâ depolanmıştı.

O ana kadar iki örnekte de 12,5 birim sinyal maliyeti oluştu. Modelde başlangıç düzeyine ek olarak 0,003645 J/kg sinyal ısısı birikti ve 0,000054 mg/kg su buharlaştı. Daha sonra buharlaşması beklenen 0,000472 mg/kg suyu o anki kayba eklemedik.

[Pasifik papağancıkları temasta ayaklarını yüzeye göre ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Hindilerde iniş sırasında kas enerjiyi soğurmadan önce tendon geçici olarak enerji depoluyor](https://pubmed.ncbi.nlm.nih.gov/21957134/). [Avustralya’daki iki papağan türünde sıcakta metabolizma hızı ve buharlaşmayla su kaybı arttı](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu çalışmalar Afrika grisinin ayağına özgü zamanlama, sertlik veya metabolik maliyet değerleri vermiyor.

## Gecikmeye ne kadar ağırlık verilmeli?

İlk sinyal hem kısa ve keskin hem de daha uzun süren bir yük altında erken gelebiliyor. [Ayaktan gelen sinyallerin maliyeti](src/HeatWaterBalance.cs) için aynı süre sonuna kadar dört tahmini karşılaştırıyoruz. A, ilk yükselen sinyal anında parmakta basınç olup olmadığını kullanıyor. B, basıncın başlamasından bu yana geçen süreyi de hesaba katıyor. C, ikisinin ortalaması. D, tamamlanmış sinyal dizilerinden her ayak ve basınç durumu için ayrı bir ağırlık öğreniyor.

![Dört tahminin ortalama kare hatası. Birinci ve üçüncü sırada B, ikinci sırada C en düşük hatayı verdi.](signal-calibration.svg)

Yukarıdan aşağıya 20 ms süren yarım sinüs, 9–42 ms süren üçgenler ve süresi 13 ms’den 33 ms’ye çıkan üçgenler kullandık. Yatay eksen puanlanan temaslardaki ortalama kare hatayı gösteriyor. Ortadaki grupta D, B’nin **77,782** olan hatasını **75,349** değerine indirdi. C’nin hatası **74,499** oldu. Diğer iki grupta D’nin hatası B’den biraz yüksek kaldı.

[Basınç karşılaştırmasını](tests/Measure-PressureTransfer.ps1) `-Calibrated -Details` ile 732’den 747’ye kadar her başlangıç değeri için çalıştırıp puanlanan tahminleri dalga biçimine göre birleştirin. Her dizi boş bellekle başlıyor ve 384 girdi içeriyor. Önceki 731 bu karşılaştırmanın dışında. [Hareketli dal hesabında](tests/Measure-SupportEdge.ps1) `-LagCalibration` ile hata 0,375 ms’de 2,667’den 2,678’e, 0,875 ms’de 0,992’den 1,002’ye çıktı. 55.242 satırın tamamında sinyaller, enerji, ısı ve su değerleri aynı kaldı. Yalnızca oluşan sinyallerin maliyeti var.

[Pasifik papağancıkları temasta parmak ve tırnak hareketlerini yüzeye göre değiştiriyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Avustralya’daki iki papağan türünde sıcakta metabolizma hızı ve buharlaşmayla su kaybı ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu çalışmalarda Afrika grisinin ayağındaki tek bir sinyalin maliyeti ölçülmedi. Yükler, maliyetler ve öğrenme kuralı model varsayımları.

## Basıncın ilk anı

[Ayak algılayıcısı](src/PlantarAfferents.cs), artış atımı geldiğinde o anı da içeren son 32 adımı inceliyor. Atımın geldiği parmakta basıncın sıfırdan pozitif değere geçtiği tek bir an arıyor. Birkaç parmak aynı anda sinyal verirse hepsinde tek ve ortak bir başlangıç bulunması gerekiyor. Bulunamazsa önceki basınç gruplamasını kullanıyor. Başlangıç ve atım aynı aralıktaysa süre sıfır. Başlangıç belirsizse süre bilinmiyor.

![Karışık sıranın 804, 819 ve 831. örneklerinde süreler 18, 17 ve 18 ms. Süre bilgisi son iki tahmini iyileştiriyor. İlk örnekte maliyet daha da düşük tahmin ediliyor.](pressure-lag.svg)

Yatay eksen kalan sinyal maliyetini gösteriyor. Turuncu daire eski tahmin, yeşil kare süre bilgisini de kullanan tahmin. Sarı çizgi sonradan ölçülen maliyeti gösteriyor. Üçü de ilk temasın 0,375 ms’de gerçekleştiği ve paket sınırının 20 ms kaydırıldığı karışık diziden.

804. ve 831. örneklerde süre 18 ms’ydi ve üç atım yoldaydı. Kalan maliyetler **16,5 ve 7 birim** çıktı. 804. örnekte tahmin 11,13’ten 7,92’ye düşünce hata büyüdü. [Modelde](src/HeatWaterBalance.cs) gerçekleşen harcamayı karşılamak için 0,005371 J/kg gerekti. Son ısı katkısı +0,003357 J/kg, su dengesine katkı −0,000336 mg/kg oldu. Tahmin hatası enerji tüketmiyor.

[Pasifik papağancıkları temastan sonra parmak ve tırnak hareketlerini yüzeye göre değiştiriyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). Buradaki süreler sayısal basınç girdilerinden geliyor. Algılayıcı iki ölçüm arasını hesapladığında süreye bu ara değerler de giriyor. Afrika grisinin ayağına özgü ölçülmüş bir gecikme veya atım maliyeti elimizde yok. Zaman aralıkları, enerji dönüşümü ve ortalama kuralı model varsayımları.

## Aynı saatte iki atım dizisi

Her iki örnekte de basınç artışını ileten hücre ilk kez 18. milisaniyede ateşliyor. 20. milisaniyede 5. örnekte üç atım zaten yolda. 9. örnekte ise üç atım 21. milisaniyede yola çıkacak. Tahmin anında model ilk üç atımın varacağını biliyor. Diğer üçünü ancak önceki deneyimlerinden tahmin edebilir.

![5. ve 9. örnekte 20. milisaniyeden sonra kalan maliyet 7 ve 10 birim. 24. milisaniyeden sonra ikisinde de 0,5 birim kalıyor. 28. milisaniyede ikisi de sıfır.](pulse-deadline.svg)

Turuncu baklava atımların çıkışını, yeşil kareler varışını, mor noktalar aktarım hücresinin ateşlemesini gösteriyor. Çizgilerin üstündeki sayılar o anda oluşan maliyetler. Sarı kutularda işaretli andan **sonra** 50. milisaniye sonuna kadar oluşacak toplam maliyet var. Saat temastan 0,375 ms önce başlıyor. İki örnek, hızın büyükten küçüğe sıralandığı diziden.

5. örnekte 20. milisaniyeden sonra kalan yedi birimi yerine koymak için 0,002279 J/kg gerekiyor. [Önceki varsayımlarla](#yola-çıkmış-üç-atım) son ısı katkısı +0,001424 J/kg, su dengesine katkı −0,000142 mg/kg. 24. milisaniyeden sonra yalnızca yarım birim kalıyor. İki tahmin de yalnızca panelde bilgi veriyor. Enerji deposundan harcama yapmıyorlar.

[Ördek gagasındaki sinir kayıtları](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) mekanik değişime hızla uyum sağlayan yanıtlar gösteriyor. [Pasifik papağancıkları temasta parmak ve tırnak hareketlerini yüzeye göre ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). Bu gözlemler zamanlamayı incelememize gerekçe sağlıyor. [Modeldeki](src/HeatWaterBalance.cs) 3 ms iletim gecikmesi, 32 ms aralık ve maliyet katsayıları sayısal varsayım. Afrika grisinin ayağına özgü ölçümlerle henüz doğrulanmadılar.

## Yola çıkmış üç atım

Hızın küçükten büyüğe sıralandığı ve temasın gecikmediği dizinin 150. örneğinde ayak yüzeyden 20,5 ms’de ayrılıyor. Basınç artışını ileten hücre ilk kez 21 ms’de ateşliyor. [Son basınç aralığının](#basıncın-son-milisaniyesi) yarım milisaniyesinde temas hâlâ sürüyor.

Sinir uçlarına doğru yola çıkmış üç atımın varış maliyeti altı birim. Ayak modeli kalan maliyeti tamamlanmış gözlemlerden öğreniyor. Sonraki 32 ms için tüm geçmişi kullanınca 6,012 birim, basıncın pozitif olduğu önceki dört örneği kullanınca 6,375 birim öngördü. Hesaplanan toplam 6,5 birimdi. Yarım birim, aktarım hücresinin bir atımından geldi.

[Enerji hesabında](src/HeatWaterBalance.cs) varsayılan verimle 6,5 birimi yerine koymak için 0,002116 J/kg gerekiyor. Yenilenme tamamlanıp solunumun gecikmeli etkisi sona erdiğinde modelde aynı sinyallerin ısıya katkısı **+0,001322 J/kg**, su dengesine katkısı **−0,000132 mg/kg**. Tahminler bedenin enerji deposundan harcama yapmıyor.

[Pasifik papağancıkları yüzeye değdikten sonra parmak ve tırnak hareketlerini yüzeye göre ayarlıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Avustralya’daki iki papağan türüyle yapılan çalışmada](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcakta metabolizma ve buharlaşmayla su kaybı ölçüldü. Afrika grisi için 32 ms’lik öğrenme aralığı ve atım başına maliyet bu çalışmalardan çıkarılamaz. İkisi de model varsayımı.

## Basıncın son milisaniyesi

Birinci sayısal yaklaşmada kuvvet 20,5 ms sonunda sıfıra iniyor. Çerçeve, her okumanın dayandığı bir milisaniyelik basınç aralığını gösteriyor. Turuncu nokta basınç artışını ileten hücrenin ilk çıkış atımı. Yeşil alan yük kalktığında bitiyor. Solda yaklaşma hızı ve ölçüm saatinin başlangıcından ilk temasa kadar geçen süre var.

![19,750 ms anında atım yük varken geliyor. 20,625 ms anında basınç ölçüm aralığının bir kısmında sürmüş. 22,000 ms anında aralığın tamamı yüksüz.](support-window.svg)

Ortadaki örnek önemli. Atım anında kuvvet sıfır olsa da ortalama basınç pozitif olabilir. [Dokunun zaman içindeki değişimini izleyen hesabı](#bir-milisaniyenin-içinde-ne-değişiyor) 4.770 yaklaşmanın iki hız sınırında, sekiz örnekleme zamanında tekrarladık. Her satır 76.320 durumun tamamını kapsıyor.

| Geri sekme katsayısı | İlk atım yük varken | Yük aralık içinde veya tam sonunda kalktı | Tüm aralık yüksüz | Artış atımı yok |
|---|---:|---:|---:|---:|
| 0,25 | 0 | 0 | 71.940 | 4.380 |
| 0,50 | 0 | 0 | 76.320 | 0 |
| 1,00 | 58.560 | 9.030 | 8.730 | 0 |

Tam esnek çarpışmada sonraki atımları da sayınca 151.370 artış atımının 83.780’inde aynı parmakta basınç girdisi sıfırdı. [Ölçüm betiği](tests/Measure-SupportEdge.ps1) `-RelaySupport` ile her hız için 128 ms süren sekiz ayrı hesabın sonuçlarını topluyor. Üç kanalın sinyal maliyetini, ısı ve su değişimlerini veriyor. Yük kalktıktan sonra gelen atımlar da enerji hesabında kalıyor.

[Panelin kaynak kodunda](src/CareReading.cs) ayak göstergesinin açıklaması son 250 ms’yi kapsıyor. Her artış atımı kendi parmağının üç yastığıyla eşleştiriliyor. Ölçüm anları, iki ölçüm arasındaki ara değerler ve aralık ortalamaları ayrı tutuluyor. Geçmiş eksikse sayı gösterilmiyor. Tek bir ortalamadan fiziksel yükün tam ne zaman kalktığını çıkaramayız. [Küçük papağanlarda parmak yastıkları ve pençeler birlikte çalışıyor](https://pubmed.ncbi.nlm.nih.gov/31385573/). Buradaki sayılardan Afrika grilerinin dalı kavrama başarısını tahmin edemeyiz.

## Bir milisaniyenin içinde ne değişiyor?

Basınç algılayıcısı ayak yastığının o andaki biçim değişimini daha yavaş değişen bir referansla karşılaştırıyor. Önceki hesap, her milisaniyenin sonundaki doku değerini aralığın tamamında referansa veriyordu. [İkinci hesap](src/PlantarAfferents.cs) dokunun bu aralık boyunca nasıl değiştiğini de izliyor. İkisi de her ölçüm aralığında aynı ortalama basıncı sabit tutuyor. Doku ve referansın zaman sabitleri sırasıyla 12 ve 60 ms.

![17. milisaniyede turuncu çizgi eşiğin 0,99792 katına, yeşil çizgi 1,00617 katına ulaşıyor. Algılayıcı atım ürettiği anda yeşil çizgi bitiyor.](threshold.svg)

51 numaralı yaklaşmanın alt hız sınırında yük 12,8125 ms sonunda kalktı. Grafik, atım kontrolünden hemen önceki gerilimin eşiğe oranını gösteriyor. 17. milisaniyede turuncu hesap 0,99792’ye, yeşil hesap 1,00617’ye ulaştı. Yeşil örnekte sinyal 20. milisaniyede aktarma hücresine vardı. Hücre 25. milisaniyede atım üretti. Bu örneklemede 128 ms içindeki sinyal maliyeti sıfırdan 9,5 birime çıktı. Enerji yenileme ve buharlaşma sonucunda 0,00193 J/kg ek ısı oluştu ve 0,000193 mg/kg su harcandı.

| Geri sekme katsayısı | Önceden yokken atım oluştu | İlk atım erkene geldi | Sinyal maliyeti arttı | Sinyal maliyeti azaldı |
|---|---:|---:|---:|---:|
| 0,25 | 340 | 4.210 | 1.020 | 0 |
| 0,50 | 0 | 3.900 | 2.740 | 0 |
| 1,00 | 0 | 3.570 | 2.300 | 1.250 |

Her satırda 4.770 sayısal yaklaşmanın iki hız sınırını [sekiz örnekleme zamanında](#aynı-inişin-sekiz-farklı-zamanda-örneklenmesi) karşılaştırdık. İlk iki sonuç sütunu basınç artışını ileten hücrenin çıkış atımlarını gösteriyor. Zamanı yalnızca iki hesapta da atım varsa karşılaştırdık. Maliyet üç basınç kanalını kapsıyor. [Ölçümü](tests/Measure-SupportEdge.ps1) `-TissueLag` ile çalıştırabilirsin.

[Ördek gagasından alınan kayıtlar](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) mekanik uyaranın değiştiği evrelerin dokunma algısındaki rolünü gösteriyor. Afrika grisinin ayağı için elimizde karşılık gelen ölçümler yok. İki zaman sabiti, eşik ve metabolizma katsayıları model varsayımı. Burada hesap yönteminin etkisini ölçtük. İniş fiziğini değiştirmedik.

## Aynı inişin sekiz farklı zamanda örneklenmesi

Ayak dala ilk değdiğinde algılayıcının ölçüm aralığının neresindeyiz? [Önceki hesapta](#sinyal-ulaştığında-ayak-nerede) iki saat birlikte başlıyordu. Şimdi ilk teması 0 ile 0,875 ms arasında 0,125 ms aralıklarla kaydırıyoruz. Her basınç ölçümü o milisaniyenin yüksüz bölümünü de içeriyor. Toplam itki değişmiyor.

![İlk temasın sekiz farklı zamanında altı çıkış atımı yük kalkmadan önce, biri tam o anda, biri de sonrasında geliyor.](contact-phase.svg)

Yatay eksen ilk temasın gecikmesini gösteriyor. Dikey eksende **temastan itibaren** basınç artışını ileten hücrenin ilk çıkış atımına kadar geçen süre var. Birinci yaklaşmada 0,251 m/s hızda yük 20,5 ms sonunda kalkıyor. Temasın gecikmesi 0,250 ms’den 0,375 ms’ye çıkınca atım 19,750 ms’den 20,625 ms’ye kayıyor. İkinci durumda atım geldiğinde 0,0314 mm boşluk açılmış durumda.

| Geri sekme katsayısı | Atımın geldiği evre değişti | Hem yük varken hem ayrıldıktan sonra atım görüldü | Sinyal maliyeti değişti |
|---|---:|---:|---:|
| 0,25 | 0 | 0 | 840 |
| 0,50 | 0 | 0 | 1.920 |
| 1,00 | 2.590 | 2.010 | 2.980 |

Her satırda 4.770 sayısal yaklaşmanın iki hız sınırını inceledik. Yükün sürdüğü, tam kalktığı ve yüzeylerin ayrıldığı anları ayrı tuttuk. Hiç atım oluşmamasını da ayrıca saydık. Sekiz zaman seçimi olasılıkların bir örneği. Bu sayılar canlı kuşlarda görülme sıklığı vermiyor.

1.514 numaralı yaklaşmanın üst hızında tam esnek çarpışmayı ele aldık. Sekiz ölçümde de ilk atım yük varken geldi. Üç basınç kanalının 128 ms içindeki maliyeti ise 38 ile 48,5 birim arasında değişti. Enerji yenilendikten ve buharlaşma tamamlandıktan sonra ek ısı 0,00773–0,00987 J/kg, su kaybı 0,000773–0,000987 mg/kg aralığındaydı. Bu farklar hesabın ölçüm zamanına duyarlılığını gösteriyor.

[Ölçüm betiğini](tests/Measure-SupportEdge.ps1) `-ContactPhase` ile çalıştırabilirsin. [Roderick ve ekibi](https://pubmed.ncbi.nlm.nih.gov/31385573/) küçük bir papağan türünde 1–2 ms süren pençe hareketleri gözlemledi. Bu bulgu zaman çözünürlüğünü incelememize gerekçe sağlıyor. Basınç ölçüm aralığı, sinyal maliyeti ve soğuma katsayıları model varsayımı. Bunları Afrika grisine ait ölçümlerle henüz doğrulamadık.

## Sinyal ulaştığında ayak nerede?

[Temas modeli](src/HeatWaterBalance.cs) artık ilk değme anından itibaren hem ayağın hem de hareketli dalın konumunu izliyor. Grafik 10. milisaniyeden başlıyor. Yeşil alan yükün sürdüğü aralığı gösteriyor. **E** basınç artışını algılayan kanalın ilk atımı, **A** bu atımın aktarma hücresine ulaşması, **R** ise o hücrenin ilk çıkış atımı. Süreler ilk temastan itibaren ölçülüyor.

![0,190 m/s hızda hücre 22. milisaniyede atım ürettiğinde boşluk 0,285 mm. 0,251 m/s hızda 20. milisaniyede hâlâ 1,473 N/kg yük var. Yük 20,5 milisaniyede kalkıyor.](signal-time.svg)

Tam esnek çarpışmayı modellediğimiz 4.770 yaklaşmanın 1.810’unda ilk çıkış atımı bir hız sınırında yük kalkmadan önce, diğerinde sonra geldi. Bu sınırlar ilk tahminden sonra hızın değişebilmesini hesaba katıyor. Belirli bir uçuşta her iki hıza da ulaşılabileceği henüz gösterilmiş değil.

| Geri sekme katsayısı | Yükün kalktığı an | Yük varken R | Yük kalktıktan sonra R | R yok | Yük kalktıktan sonraki maliyet payı |
|---|---:|---:|---:|---:|---:|
| 0,25 | 12,8125 ms | 0 | 8.950 | 590 | %78,70 |
| 0,50 | 15,375 ms | 0 | 9.540 | 0 | %48,32 |
| 1,00 | 20,5 ms | 7.650 | 1.890 | 0 | %31,16 |

Her satırda 9.540 hız sınırı değerlendirildi. Son sütunda üç basınç kanalının yük kalktıktan sonraki toplam sinyal maliyetini 128 milisaniyenin toplamına böldük. Algılayıcılar her milisaniye boyunca basıncı topluyor. Yük ve boşluk o aralığın sonunda ölçülüyor. Basınç sıfırlandıktan sonra da sinyal gelebiliyor. Sinyal çıkmaması da tek başına temas olmadığını göstermiyor.

[Ölçüm betiği](tests/Measure-SupportEdge.ps1) `-SignalTime` ile çalıştırıldığında sinyal için harcanan enerjiyi yenilemenin ısı ve su dengesine etkisini de veriyor. Tek boyutlu hesapta yüzeyler ayrılırken kalan biçim değişimini sabit tutuyoruz. Buradan ayağın dalı kavrayıp kavramadığı çıkmıyor. [Küçük papağanlarda iniş](https://pubmed.ncbi.nlm.nih.gov/31385573/) ve [güvercinlerde bacak sinirlerinin izlediği yollar](https://pubmed.ncbi.nlm.nih.gov/7496821/) karşılaştırma sağlıyor. Kütleler, sinyal gecikmeleri ve enerji maliyetleri model varsayımı. Bu değerler için elimizde Afrika grisine özgü ölçüm yok.

## Yük en yüksek değerine daha geç ulaşırsa

77. sanal yaklaşmada ilk tahminden sonra ayağın hareketli dalla karşılaşma hızı değişebiliyordu. Üst sınır olan 0,31910 m/s hızda, yüzeye dik iki yükü karşılaştırdık. İkisi de 15,375 ms sürdü, 24,45 N/kg değerine ulaştı ve 0,23932 N·s/kg toplam itki verdi.

![Turkuaz yük 7,688 ms, turuncu yük 10,250 ms sonunda en yüksek değerine ulaşıyor. Basınç artışını ileten ilk atımlar 18 ve 19. milisaniyede görülüyor.](contact-load.svg)

Turkuaz eğri simetrik bir yarım sinüs. Turuncu eğride [temas modeli](src/HeatWaterBalance.cs) 10,25 ms süren sıkışmayı ve ardından daha kısa süren gevşemeyi hesaplıyor. Alttaki çizgiler yalnızca basınç artışını ileten ilk atımı işaretliyor. Üç basınç kanalının 128 ms boyunca toplam maliyeti sırasıyla **28,5 ve 19 birim** oldu. Enerji depoları dolup buharlaşma tamamlandığında ek ısı 0,00580 ve 0,00387 J/kg, su dengesindeki değişim −0,000580 ve −0,000387 mg/kg oldu. İki durumda da 0,00477 J/kg olan temas ısısı ayrı hesaplandı.

| Geri sekme katsayısı e | İlk atım gecikti | Sinyal maliyeti arttı | Sinyal maliyeti azaldı |
|---|---:|---:|---:|
| 0,25 | 8.950 | 20 | 0 |
| 0,50 | 8.240 | 0 | 1.160 |
| 1,00 | 0 | 0 | 0 |

Her satırda 4.770 sanal yaklaşmanın iki hız sınırında 9.540 karşılaştırma var. İlk artış atımının oluşup oluşmadığı hiçbir örnekte değişmedi. Tam esnek temas kontrolünde iki eğri çakıştı. [Ölçüm betiğini](tests/Measure-SupportEdge.ps1) ayrı test derlemesinde `-Yielding` ile çalıştırabilirsiniz.

*e* = 0,50 değerinde her iki eğride de daha yüksek hız 4.770 çiftin hepsinde ilk atımı erkene aldı. Bu farkın büyüklüğü 1.220 çiftte eğriye göre değişti. Örneğin 75. yaklaşmada düşük hızda iki model de 20. milisaniyede ilk atımı üretti. Yüksek hızda ise simetrik eğride ilk atım 18, turuncu eğride 19. milisaniyede geldi.

Sıkışma süresi *C* ise gevşeme *eC* sürüyor. Her evre bir çeyrek dalga. En büyük sıkışmanın *e²* kadarı geri alındığında kuvvet sıfırlanıyor. Kuvvet ile yer değiştirme grafiğinde yükleme ve boşaltma doğruları arasındaki alan, kaybedilen mekanik enerjiye eşit. Model temas sırasında iki yüzeyin birbirine ne kadar yaklaştığını hesaplıyor. Bu değer doku hasarı, kalıcı şekil değişimi veya dalın kavrandığı konusunda kanıt sunmuyor.

[Pasifik papağancıkları iniş yüzeyine göre ayak hareketlerini uyarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Avustralya papağanlarının serinlemesi](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı bir çalışmada incelendi. Etkin kütlelerin eşitliği, yük eğrileri, %25 ısı payı ve [duyu sisteminin enerji ve su katsayıları](#enerji-depoları-dolduktan-sonra) model varsayımları. Bu değerler için elimizde Afrika grisinden alınmış ölçüm yok.

## Su dengesi ne zaman eksiye düşüyor?

[Önceki hesapta](#enerji-depoları-dolduktan-sonra) duyu sisteminin harcadığı enerji yerine konurken oluşan ek buharlaşma için 40 ms zaman sabiti kullanmıştık. Her hızda basınç örneklerini sabit tutup yalnız bu katsayıyı değiştirdik. Tabloda 75. yaklaşmada, 16 ms süren yük altında, ek su dengesinin −10⁻¹² mg/kg altına ilk kez düştüğü milisaniye görülüyor.

| Zaman sabiti | Alt hız sınırı | Üst hız sınırı |
|---|---:|---:|
| Anında | 18 | 14 |
| 10 ms | 33 | 29 |
| 40 ms | 65 | 61 |
| 160 ms | Gözlemden sonra | Gözlemden sonra |

Zaman sabiti 160 ms olduğunda gözlem süresinin sonundaki 128. milisaniyede denge hâlâ artıdaydı. Yeni sinyal maliyeti eklenmezse her iki hızda da sonunda **−0,00019328 mg/kg** düzeyine indi. Son ek ısı iki durumda da yaklaşık **0,001933 J/kg** oldu. Zaman sabiti kaybın ne zaman ortaya çıktığını değiştirdi. Toplamlar aynı kaldı.

[İki hız sınırını karşılaştırmak](tests/Measure-RecoveryLag.ps1) için `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin. 48 örnek, 75. ve 79. yaklaşmaları, üç yük süresini ve dört zaman sabitini kapsıyor. Zaman sütununun boş kalması 128. milisaniyeye kadar eşiğin aşılmadığını gösteriyor. Bazı temaslarda model hiç sinyal maliyeti hesaplamadı.

[Pasifik papağancıklarının inişleri](https://pubmed.ncbi.nlm.nih.gov/31385573/) ve [Avustralya papağanlarında buharlaşmayla soğutma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı çalışmalarda incelendi. Buradaki süreler, modelin duyarlılığını görmek için seçilmiş varsayımlar. Afrika grilerinin solunum zamanlaması bu çalışmayla belirlenemez.

## Enerji depoları dolduktan sonra

20. milisaniyede 7.850 sanal temasta henüz yerine konmamış enerji vardı. 128. milisaniyede tüm örneklerde iki depo da dolmuştu. Buna rağmen 28.620 hız sınırının **20.520’sinde** solunuma bağlı ek buharlaşmanın bir bölümü hâlâ bekliyordu. Bu miktar henüz modeldeki vücuttan çıkmadı.

| Yük süresi | 20 ms sonunda enerji açığı var | 20 ms sonrasında ek sinyal maliyeti var | 128 ms sonunda buharlaşma bekliyor |
|---|---:|---:|---:|
| 8 ms | 370 | 160 | 8.130 |
| 16 ms | 7.440 | 5.760 | 7.500 |
| 32 ms | 40 | 4.890 | 4.890 |

Her satır hareketli dala 4.770 sanal yaklaşmanın iki hız sınırını kapsıyor. [Önceki kısmi sayımı](#aynı-dala-iki-yaklaşma-hızı) ve [tüm aralığı](tests/Measure-SupportEdge.ps1) karşılaştırmak için `-Fourth` ve `-RecoveryCost` seçeneklerini ayrı ayrı çalıştırın. Yaklaşma numarası, yük süresi ve hız sınırına göre eşleştirin. Örneğin 16 ms süren 75. çiftte kısmi maliyetler 9 ve 0 birimdi. 128. milisaniyede ikisi de 9,5 birime ulaştı. O anda bekleyen su kayıpları arasındaki fark yaklaşık 0,00000381 mg/kg idi.

[Yeni hesap](src/HeatWaterBalance.cs), ölçüm anından sonra ek sinyal maliyeti oluşmazsa temel düzeyin üzerinde ne kalacağını soruyor. Yoldaki sinyallerin ilerideki varış maliyeti de bu varsayımın dışında. Ayrı bir hesapta sonraki basınç örneklerini vermeyi sürdürdük. Temas ısısı ve bu ısının soğutma karşılığını ayrıca izliyoruz.

Enerji açığı *D*, bekleyen buharlaşma *P* ise depoların dolması için gereken enerji *I = D / 0,75*. Sonraki buharlaşma *E = P + 0,1875 I*. Su dengesindeki ek değişim *0,125 I − E* mg/kg, depolanan ısıdaki ek değişim *I − D − 2 E* J/kg. Depodan çekilen *D* daha önce ısıya katılmıştı. Sonuçları hem anlık hem gecikmeli buharlaşmada 2.000 ayrı adımla karşılaştırdık.

Katsayılar, 40 ms zaman sabiti ve birimi 1/4096 J/kg olan 1, 2 ve 0,5 birimlik sinyal maliyetleri sayısal varsayımlar. [Pasifik papağancıklarının ayak teması](https://pubmed.ncbi.nlm.nih.gov/31385573/) ve [iki Avustralya papağanı türünde soğutma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ayrı karşılaştırma kaynakları. Bu değerler bir Afrika grisinde ölçülmedi.

## Aynı dala iki yaklaşma hızı

İlk tahminden sonra bağıl hızın değişebildiği her sanal inişte alt ve üst hız sınırlarını eşleştirdik. Basınç artışını ileten hücrenin ilk atımı 20. milisaniyeye kadar geldi mi? Bazı hız sınırlarına uygulamada ulaşılamayabilir.

| Yük süresi | İkisinde de | Yalnız hızlıda | Yalnız yavaşta | İkisinde de yok | Hızlıda daha çok ısı ama daha düşük kısmi sinyal maliyeti |
|---|---:|---:|---:|---:|---:|
| 8 ms | 3.220 | 1.550 | 0 | 0 | 190 |
| 16 ms | 0 | 1.740 | 0 | 3.030 | 350 |
| 32 ms | 0 | 0 | 0 | 4.770 | 0 |

[Eşleştirmeyi tekrarlamak](tests/Measure-PerchEndpoints.ps1) için `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin. Her satır 4.770 çifti kapsıyor. Son sütun ayrı bir sayım. Daha hızlı temas bir atımı söz konusu maliyet hesabının kapsadığı anların dışına taşıyabilir. Bundan inişin tamamında enerji tasarrufu olduğu çıkarılamaz.

Model, m/s cinsinden bağıl hız *v* için *v²/16* J/kg ısı ve bu ısının soğutma karşılığı olarak *v²/32* mg/kg su varsayıyor. Su tüketimi ölçülmedi. [Roderick ve çalışma arkadaşları](https://pubmed.ncbi.nlm.nih.gov/31385573/) Pasifik papağancıklarının ayak ve pençe hareketlerinin temas yüzeyine göre değiştiğini gösterdi. Buradaki atım zamanları ve enerji katsayıları Afrika grisinde ölçülmedi.

## Sıradaki basınç ölçümü ne zaman fark yaratır?

Bir sonraki milisaniyede çıkacak sinyal üç milisaniye sonra aktarma hücresine ulaşabilir. [Duyu modeli](src/PlantarAfferents.cs) yeni ölçüm gelmeden her basınç algılayıcısının kopyasında mümkün olan en düşük ve en yüksek yükü deniyor. Sinyalleri mevcut sinapslardan geçiriyor. İki kopyada da aktarma hücresinin durumu dördüncü adıma kadar aynı kalıyor.

[Panel](src/CareReading.cs) dördüncü adımda atımın kesin olduğu, mümkün olmadığı ve yeni basınca bağlı olduğu durumları ayırıyor. Dördüncü adımın sessiz geçeceği kesinse [bellek](src/ToeSequence.cs) geçmiş gözlemleri bir milisaniye daha daraltabiliyor. İki sonuç da mümkünse yalnızca ilk üç adımı bilinen süreye katıyor. Tahminler gözlem olarak kaydedilmiyor. Dördüncü adımdan sonra hücreler farklı anlarda sıfırlanabildiğinden aynı hesap ileriye taşınmıyor.

![18. ms’de iki noktaya uygulanan yük değiştiğinde 464 örnekte ilk atım 22. ms’de, 537 örnekte 21. ms’de geldi.](pressure-step.svg)

[Grafiği yeniden hesaplamak](tests/Measure-FourthPressure.ps1) için `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin. İki temas noktası yüksüz başlıyor. 1–17. adımlarda yük 0,4. 18. adımda eşit aralıklı 1.001 değerden biri uygulanıyor, ardından yük sıfırlanıyor. Yatay eksen 0 ile 1 arasındaki yükü, dikey eksen aktarma hücresinin ilk atım zamanını gösteriyor. İki grupta da yanıt geldi.

[Pepperberg’in deneyinde](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) Alex, karşılaştırılan özelliklerden hiçbirinin iki nesnede ortak olmadığını bildirebiliyordu. *The Alex Studies* kitabındaki bir ayrımı gözlemlerin değerlendirmesine uyarladık. Henüz gelmemiş bir yanıtla, ölçüm süresi boyunca hiç yanıt alınmamasını ayrı tutuyoruz. [Ördek gagasından alınan kayıtlar](https://pubmed.ncbi.nlm.nih.gov/36607222/) başka bir tür ve dokuda mekanik değişim sırasında oluşan sinir atımlarını gösteriyor. Buradaki üç milisaniyelik gecikme ve yük ölçeği sayısal varsayımlar.

## Hücrenin yanıtını ne kadar önceden hesaplayabiliriz?

Modelde bir atımın sonraki hücreye ulaşması üç adım sürüyor. 14. adımın sonunda, ilk yeni sinyal en erken 15. adımda çıkıp 18. adımda ulaşabilir. Bu yüzden 15–17. adımları hesaplamak için [aktarma hücresinin kopyasına](src/PlantarAfferents.cs) yoldaki sinyaller, önceki atımlardan kalan iletkenlik, zar gerilimi ve toparlanma süresi yetiyor. Hesap, ölçümün kesintisiz süreceğini varsayıyor.

![Sıfırlama öncesi gerilim iki durumda da 14. ms’de 0,361’den 17. ms’de 0,823’e yükseliyor. 18. ms’de mavi çizgi 1’in altında kalırken turuncu çizgi eşiği aşıyor.](relay-delay.svg)

Grafikte her adımda sıfırlama öncesi gerilimin eşiğe oranı var. [Örnek hesapta](tests/ReturnedRailChecks.cs) üç temas noktasındaki başlangıç yükleri 0,420, 0,245 ve 0,235. 15. ms’de ilk noktanın yükü mavide 0,420’de kalıyor, turuncuda 1’e çıkıyor. Sürekli basınç kanalındaki hücre 18. ms’de yalnızca turuncu durumda ateşliyor.

[Panel](src/CareReading.cs) geçmiş temaslara dayalı tahmini ve mevcut durumdan hesaplanabilen kısmı ayrı gösteriyor. Kopyadaki hücre sessiz kaldığında [bellek](src/ToeSequence.cs), kalan süreyi geçmişte o ana kadar sessiz kalmış örneklerle karşılaştırıyor. Örnek yoksa yüzde vermiyor. Burada *The Alex Studies* kitabındaki eksik gözlem ile yokluğun gözlenmesi ayrımını kullandık. [Alex’in deneyi](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) nesnelerin ortak özellikleriyle ilgiliydi. Sinir iletim süresi ölçülmedi.

[Ördek gagasından alınan kayıtlarda](https://pubmed.ncbi.nlm.nih.gov/36607222/) mekanik uyaran değişirken elektrik akımı ve sinir atımları gözlendi. Tür, doku ve ölçüm farklı. Buradaki gecikme ve gerilim eşiği sayısal varsayımlar.

## Sıradaki ölçümden önce neyi tahmin edebiliriz?

Diğer ayakta basınç artışını ileten hücre henüz yanıt vermemişken [panel](src/CareReading.cs) iki olasılık gösteriyor. İlk atım önümüzdeki 3 ms içinde gelir mi? Başlangıçtaki 125 ms dolmadan gelir mi? Son 1 ms kaldığında iki hesap da aynı süreyi kapsıyor.

[Bellek](src/ToeSequence.cs) ilk sinyali veren ayağı, etkin parmakları ve öbür ayaktan gelen bir artış sinyalinin o sırada yolda olup olmadığını eşleştiriyor. Örneğin 6 ms geçmişse bu sürede yanıt vermiş eski örnekleri ayırıyor. Tamamı gözlenip yanıtsız kalanlar hesaba katılıyor. Benzer geçmiş yoksa panel yüzde göstermiyor. İlk atım geldiğinde, ölçüm kesildiğinde ya da süre dolduğunda gösterge kapanıyor. Paneli okumak yeni deneyim eklemiyor.

[Pepperberg’in çalışmasında](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) Alex, karşılaştırılan özelliklerden hiçbirinin iki nesnede ortak olmadığını bildirebiliyordu. *The Alex Studies* kitabındaki bir ayrımı ölçüme uyarladık. Eksik gözlem, yokluğu kanıtlamaz. Ayak hesabında yalnızca zamanlamayı sınadık.

| Geçen süre | Puanlanan | Kısa, tümü | Kısa, sessiz kalanlar | 125 ms’ye kadar, tümü | 125 ms’ye kadar, sessiz kalanlar |
|---:|---:|---:|---:|---:|---:|
| 0 ms | 126 | 0,00601 | 0,00601 | 0,10930 | 0,10930 |
| 4 ms | 94 | 0,12168 | 0,12363 | 0,15123 | 0,12363 |
| 6 ms | 62 | 0,11061 | 0,01149 | 0,33076 | 0,18684 |
| 8 ms | 47 | 0,00407 | 0,00797 | 0,29448 | 0,23929 |
| 19 ms | 47 | 0,29448 | 0,23929 | 0,29448 | 0,23929 |
| 20 ms | 15 | 0,00180 | 0,02252 | 0,00180 | 0,02252 |
| 124 ms | 15 | 0,00180 | 0,02252 | 0,00180 | 0,02252 |

[Karşılaştırmayı tekrarlamak](tests/Compare-Upcoming.ps1) için `-ChecksFolder` ile ayrı test derlemesinin klasörünü belirtin. Aynı 128 yapay olayı yedi anda okuduk, ardından ayakların yerini değiştirdik. İki yönde de ortalama karesel hatalar aynı çıktı. Düşük değer daha iyi. Her iki tahmin de aynı gelecek aralığına düşen ilk yanıtları sayıyor. İlkinde bölen, eşleşen tüm eski gözlemlerin sayısı. İkincisinde yalnız o ana kadar sessiz kalanların sayısı. İki hesap da paya bir, paydaya iki ekliyor.

**20. ms’de** geçmişi daraltmak hatayı artırdı. Geriye yalnızca yanıtsız denemeler kaldığından eklenen birimin etkisi büyüdü. Deneme dizisi tekrarlı ve her olayın yedi ölçümü birbiriyle ilişkili. Bu değerlerden gerçek bir konma başarısı çıkaramayız.

## Hangi yanıt hâlâ gelecekte?

[Schloegl ve arkadaşlarının çalışmasında](https://pmc.ncbi.nlm.nih.gov/articles/PMC3441070/) gri papağanlar sallanan kaptan ses gelmemesini ipucu olarak kullanabildi. Başarı, kabın nasıl sallandığına bağlıydı. Bu ayrıntıyı *The Alex Studies* kitabındaki [yokluğun gösterilmesi](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) ile eksik gözlem arasındaki ayrımla birlikte ele aldık. Burada zamanlama hesabını inceliyoruz. Bu hesap Jako’nun eleme yoluyla akıl yürüttüğünü göstermez.

![Her satırda 128 deneme var. Turuncu zaten ulaşmış yanıtları, yeşil puanlanabilen tahminleri, gri ilk örnekleri gösteriyor.](packet-window.svg)

Her satırda aynı 128 yapay temas var. Turuncu, başlangıç paketinde zaten bulunan yanıtları gösteriyor. Yeşil, hâlâ puanlanabilen tahminleri, gri ise geçmişi olmayan iki ilk örneği gösteriyor. Birer milisaniyelik ölçümlerin sırası bütün satırlarda aynı.

[Yeni karşılaştırma](src/ToeSequence.cs) ikinci ayağın aktarma hücresinin ne kadar süredir sessiz kaldığını hesaba katıyor. Örneğin 7 ms geçtiyse geçmişte 6. ms’de gelen bir yanıt artık sıradaki olasılıklar arasında yer almıyor. İlk tahmini, 7. ms’de hâlâ sessiz olan geçmiş örneklerden öğrenilen tahminle karşılaştırıyoruz. Hiç yanıt gelmeyen tam gözlemler de hesaba katılıyor. Ölçüm kesilirse o gözlem iptal ediliyor. Başlangıçtaki 125 ms sınırı değişmiyor.

16 ms’lik paketlerde puanlanabilen **66** denemenin ortalama karesel hatası **0,02579’dan 0,02032’ye** düştü. 32 ms’lik serinin ilk yarısında ise 0,06574’ten 0,06596’ya çıktı. Kalan süre ve puanlanan denemeler değiştiği için iki yöntemi aynı satır içinde karşılaştırın. [Panel](src/CareReading.cs) önceden ulaşan yanıtları sonrakilerden ayırıyor. Burada yalnızca paket içinde geçen süreyi ölçüyoruz. Masaüstü sürümü hâlâ duruşları tek tek iletiyor.

## Ayaklardan tek paket geldiğinde

Her 16 ms’de bir veri geldiğini düşünün. Bu veri tek bir basınç değeri, aralığın ortalaması ya da her biri 1 ms’yi kapsayan on altı ayrı ortalama olabilir. Aralık içinde ölçülen değişimlerin sırasını yalnız sonuncusu koruyor.

[Yeni giriş](src/PlantarAfferents.cs) ilk satırı işlemeden önce bütün paketi denetliyor. Paket tekrarlanmışsa, sırada eksik varsa veya son satır bozuksa paketin tamamını reddediyor. Kaynak eksik veriyi gönderebilir ya da yeni bir akış başlatabilir. Zamanlama belleği her geçerli satırı ölçüm sırasıyla bir kez alıyor. [Panel](src/CareReading.cs) en geniş ölçüm aralığını gösteriyor. İki ölçüm arasında tahmin edilen adımlarla aralık ortalamasından gelen adımları ayrı sayıyor.

| 16 ms arayla iletilen 128 yapay temas çifti | Başlangıç yok | Birlikte başlangıç | Önce bir ayak | Ardından ikinci ayaktan yanıt |
|---|---:|---:|---:|---:|
| Tek anlık değer | 56 | 20 | 52 | 0 |
| Tek aralık ortalaması | 16 | 32 | 80 | 0 |
| On altı ayrı ortalama | 0 | 0 | 128 | 128 |

Son sütun bir öncekinin alt kümesi. İlk örneğin bitiminden sonraki 125 ms içinde ikinci ayağın aktarma hücresinden gelen yanıtları sayıyor. Bu sıra hangi ayağın önce dala değdiğini kanıtlamıyor. Ayrı bir çalışmada 256 penceredeki aynı 1 ms’lik kayıtları tek tek, on altışarlı ve değişken büyüklükte paketlerle ilettik. Aktarma hücrelerinin atım geçmişleri ve zamanlama hataları aynı kaldı. İletim gecikmesi ortadan kalkmıyor.

[Ördek gagasından alınan kayıtlar](https://pmc.ncbi.nlm.nih.gov/articles/PMC9833821/) değişen uyarana kısa süreli yanıtlar gösteriyor. Buradan Afrika grisinin ayak duyusu için sayısal değer çıkaramayız. [Alex’in yoklukla ilgili çalışmasından](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) aldığımız yöntemsel ders burada da geçerli. Gözden kaçan bir olayın hiç yaşanmadığını söyleyemeyiz.

## Hangi sinyal henüz yolda?

Bir ayakta aktarma hücresi ateşlediğinde diğer ayaktan çıkan bir sinyal hâlâ yolda olabilir. [Duyu modeli](src/PlantarAfferents.cs) ilk basınç örneğinin sonunda son üç milisaniyede çıkan sinyalleri kontrol ediyor. Tam o anda ulaşan sinyal artık yolda sayılmıyor. İki ayağın aktarma hücreleri aynı örnekte ateşlerse hiçbirine öncelik verilmiyor.

[Yeni bellek](src/ToeSequence.cs) diğer ayaktaki yük artışını ileten hücrenin ilk ateşleme zamanını öğreniyor. İzleyen 125 milisaniyenin her biri için o ana kadar ateşleme olup olmayacağını tahmin ediyor. Ölçüm eksiksizse sessizlik hesaba katılıyor. Ölçüm kesilirse o gözlem iptal ediliyor. Hataları ancak aynı ayak ve parmak grubuyla başlayan örneklerde iki durum da yaşandıktan sonra karşılaştırıyoruz. *The Alex Studies* ve [Pepperberg’in yoklukla ilgili çalışmasından](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) aldığımız yöntemsel ders, eksik gözlemin yokluğu kanıtlayamayacağı. Bu ölçümden kavram öğrenildiği sonucu çıkmaz.

![İkişer denemede ortalama karesel zamanlama hatası. Yoldaki sinyali hesaba katmak 33. denemeden önce yararlı, değişimin hemen ardından yanıltıcı.](relay-timing.svg)

**A** iki durumu birlikte değerlendiriyor. **B** yolda sinyal olup olmamasına göre ayırıyor. **C** aynı ayrımı yapıp her dört benzer karşılaşmada eski kanıtın ağırlığını yarıya indiriyor. Her nokta iki denemenin ortalaması. Düşük değer daha iyi.

| Denemeler | A | B | C |
|---|---:|---:|---:|
| 3–32 | 0,03761 | 0,02252 | 0,03312 |
| 33–64, düzen değişti | 0,02307 | 0,03706 | 0,02822 |
| 33–64, düzenin korunduğu ayrı seri | 0,02899 | 0,00170 | 0,01510 |

[`-Transit` ile tekrarlayın](tests/Measure-SupportEdge.ps1). Başta iki yük aynı anda başlıyordu. 33. denemeden itibaren 8 ms’lik yüke göre 16 ms’lik yük 2 ms, 32 ms’lik yük 12 ms erken başladı. Ayakların yerini değiştirince sonuçlar aynı kaldı. [İzleme paneli](src/CareReading.cs) A ve B’yi gösteriyor. Üç milisaniyelik iletim süresi model varsayımı. [Ördek gagasındaki ölçümler](https://pmc.ncbi.nlm.nih.gov/articles/PMC1350217/) başka bir tür ve dokuda hızla uyum sağlayan duyu birimlerini gösteriyor. Afrika grisinin parmakları için iletim süresi vermiyor.

## Tek bir sürpriz kendi kendini doğrulayabilir mi?

Bir ses duyulduğunda genellikle iki şekil birlikte beliriyor. Bu defa biri eksik. Tek bir karşılaşma, o şeklin bir sonraki sefer görülme olasılığını ne kadar düşürmeli? [Pepperberg’in çalışmasında](https://pmc.ncbi.nlm.nih.gov/articles/PMC1338917/) Alex, gördüğü iki nesnenin incelenen özelliklerden hiçbirini paylaşmadığını bildirebiliyordu. *The Alex Studies* kitabındaki bu ayrımdan yola çıktık. Görüntü eksikse sonuç belirsiz kalıyor ve o karşılaşmada öğrenme hesabını güncellemiyoruz. Yazılım tahmin hatasını ölçüyor. Kavrayış hakkında buradan sonuç çıkaramayız.

[Yeni hesap](src/SightForecast.cs) her ses ve hedef için ayrı işliyor. Sonucu belli olan karşılaşmalarda sesin tahminde yarattığı değişimi, yalnız görüntüye dayanan tahminin hatasıyla çarpıyoruz. Zamanla ağırlığı azalan bu katkıların toplamı `S`, tek tek karelerinin toplamı `Q`. Negatif ağırlığın `max(0, 1 − Q/S²)` kadarını koruyoruz. Böylece her gözlemin kendisiyle çarpımı dışarıda kalıyor. Tek gözlem ters ilişkiye destek sağlayamıyor. Birbiriyle tutarlı iki gözlem destek sağlayabiliyor. Ayrı karşılaşmalar yine de birbirine bağımlı olabilir.

| 200 tekrarın ortalama karesel hatası | Negatif ağırlık yok | İki yönlü | Ek kanıtla |
|---|---:|---:|---:|
| Sabit ilişkiler | 0,194828 | 0,172726 | 0,175174 |
| Rastgele hedefler | 0,255153 | 0,255203 | 0,255182 |

Ek kanıt arayınca iki yönlü tahmine göre rastgele dizilerin **200’ünden 129’unda** hata azaldı. Sabit ilişkilerin 200’ünde de arttı. [Panel](src/CareReading.cs) bu hatayı ayrı gösteriyor. Tekrarlamak için [gürültü betiğinde](tests/Measure-TargetNoise.ps1) `-CoherentTarget -FirstSeed 477000`, [eşli karşılaştırmada](tests/Measure-SightForecast.ps1) `-CoherentTarget` kullanın. Ayrı bir hesapla 8.192 satırın tamamında fark 10⁻¹²’nin altında kaldı.

## Ses tahmini ters yönde etkilerse

Yalnızca görüntüye bakıldığında hedefin belirme olasılığı 0,50 olsun. Ses de hesaba katıldığında ilk tahmin 0,75’e çıkıyor. [Önceki model](#her-ses-için-hedefin-payı) bu tahmini en fazla 0,50’ye kadar indirebiliyordu. Yeni hesapta bunun altına da inilebiliyor. Örneğin öğrenilen ağırlık −0,4 ise sonuç `0,50 − 0,4 × (0,75 − 0,50) = 0,40` oluyor.

[İki tahmin](src/SightForecast.cs) aynı gözlemleri ve negatif olmayan aynı başlangıç ağırlığını kullanıyor. İkinci hesapta ağırlığın alt sınırını 0’dan −1’e indirdik. Yalnız o sözcük ve hedef için biriken kanıt işareti tersine çevirebiliyor. Olasılıklar 0 ile 1 arasında kalıyor. Bir hedef bile belirsizse o karşılaştırmayı güncellemiyoruz. [Panel](src/CareReading.cs) tahmin hatalarını ve iki tahminin kaç dönüşte farklılaştığını gösteriyor.

[`-SignedTarget` ile tek değişim örneğinde](tests/Measure-SightForecast.ps1) ilk fark 9. dönüşte ortaya çıktı. Eşleşmelerin tersine döndüğü 65. dönüşte karesel hata **0,3663’ten 0,4133’e çıktı**. 128 dönüşün ortalamasında ise 0,1909’dan 0,1659’a düştü. Eşleşmeler sekiz dönüşte bir değiştiğinde bu avantaj kayboldu.

![Hedefler rastgele seçildiğinde yeni tahmin 54 dizide hatayı azalttı, 146 dizide artırdı. Çubuklar farka göre sıralandı.](opposing-cues.svg)

Her çubuk, **hedeflerin rastgele seçildiği** 200 diziden birini gösteriyor. Dizileri ortalama karesel hatadaki değişime göre sıraladık. Sıfırın altında ters ilişkiye izin vermek işe yaradı. Bu kontrolün tamamında ortalama hata yaklaşık 0,000083 arttı.

| İkinci veri grubu, her dizide 256 gözlem aralığı | Önceki ağırlık | Negatif de olabilen ağırlık | Hatası azalan dizi |
|---|---:|---:|---:|
| Sabit eşleşmeler | 0,19493 | 0,17296 | 200/200 |
| Rastgele hedefler | 0,25521 | 0,25529 | 54/200 |
| İki eşleşme de değişebiliyor | 0,24288 | 0,24083 | 194/200 |
| Yalnız B’nin hedefi rastgele | 0,22508 | 0,21415 | 200/200 |

[`-SignedTarget -FirstSeed 877000` ile tekrar hesapla](tests/Measure-TargetNoise.ps1). İki tahmini de aynı rastgele dizilerle sınadık. Yapay verilerde hangi görsel sınıfın belireceğine bakıyoruz. [Pepperberg’in Alex ile çalışması](https://pubmed.ncbi.nlm.nih.gov/16812572/) ve [kitabın 6. bölümü](https://ereader.perlego.com/1/book/1812692/12), yokluğa ilişkin kanıtla eksik gözlemi ayırma fikrini verdi. Bu sonuç bir kavramın anlaşıldığını veya biyolojik bir baskılama mekanizması oluştuğunu göstermiyor.

## Her ses için hedefin payı

[Önceki karşılaştırmada](#aynı-ses-ve-iki-farklı-hedef) her görsel sınıf için iki tahminimiz vardı. Birinde sınıfların tümü aynı ağırlığı kullanıyor, diğerinde her sınıfın ayrı ağırlığı var. [Yeni hesap](src/SightForecast.cs) her sözcük için bu iki olasılığı hangi oranda birleştireceğini öğreniyor. Önce yaptığı tahminin hatasını ölçüyor, sonra sonucu öğrenmeye katıyor.

![A sesi için hedefin bir sonraki tahmindeki payı 1’de kalıyor. B için dalgalanarak düşüyor ve 0,116’ya geliyor.](target-share.svg)

Yatay eksen sahnenin kaç kez geri geldiğini gösteriyor. Dikey eksen, **ses bir daha duyulduğunda** sınıfa özgü tahminin alacağı payı gösteriyor. Gölgeli aralıklarda B sesi de A ile aynı hedefi öngörüyor. 128. dönüşte B için kullanılan pay sıfırdı. O gözlemden sonra bir sonraki tahminin payı 0,116’ya yükseldi. Bu sayı B’yi tanıma olasılığını göstermiyor.

| 128 yapay dönüşte ortalama karesel hata | Ortak | Hedefe özgü | Öğrenilen birleşim |
|---|---:|---:|---:|
| Yalnız B’nin hedefi değişiyor | 0,25634 | 0,21779 | 0,21750 |
| Yalnız B’nin hedefi değişiyor ve B dört dönüşte bir duyuluyor | 0,25703 | 0,19592 | 0,19424 |
| İkisi de sekiz dönüşte bir değişiyor | 0,25634 | 0,25970 | 0,25869 |
| İkisi de yalnızca 64. dönüşten sonra değişiyor | 0,25634 | 0,19089 | 0,19132 |

Her ses için iki tahmin başlangıçta eşit pay alıyor. Karesel hataya göre hesaplanan payı 0 ile 1 arasında tutuyoruz. Başlangıç tahmininin ağırlığı 1/16. Aynı sesle ilişkili 16 tam ve ayırt edici dönüşten sonra önceki kanıtın ağırlığı yarıya iniyor. Hedef sayısı ne olursa olsun her gözlem aralığı bir kez sayılıyor. Gözlem eksikse veya iki tahmin aynıysa bu süre ilerlemiyor. Sayılar model için seçildi. [`-AdaptiveTarget` ile yeniden hesapla](tests/Measure-SightForecast.ps1).

[Alex’in göreli büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [kitabın 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) bir ilişkiyi sabit tutup diğerini değiştirme fikrini verdi. Burada ölçtüğümüz, hangi görsel sınıfın belireceğine ilişkin tahmin. Bu ölçüm büyüklük, sözcük veya ilişki kavramlarının anlaşıldığını göstermiyor.

**Gürültülü veride ek kontrol.** [İkinci hesapta](tests/Measure-TargetNoise.ps1) seslerin sırasını değiştirdik. Dört koşulda aynı 200 rastgele sayı dizisini kullandık. Her dizide 256 gözlem aralığı vardı. Başlangıç olasılıkları sesle 0,75 ve ses olmadan 0,50 idi. Seçilen hedefi 0,08 olasılıkla tersine çevirdik. İkinci sonucu 0,15 olasılıkla belirsiz bıraktık. Birleşik tahminin **dört koşulda da ortalama hatası hedefe özgü tahminden yüksekti**. Yalnız B’nin hedefi rastgele seçildiğinde birleşik tahmin 200 dizinin sadece 32’sinde daha başarılı oldu. Bu farkı takip edebilmek için panelde iki hatayı da gösteriyoruz.

## Aynı ses ve iki farklı hedef

[Her sözcüğün](#her-sözcük-için-ayrı-karşılaştırma) zaten bir geçmişi vardı. [Tahmin modeli](src/SightForecast.cs) şimdi her görsel sınıf için o sözcüğe ne kadar güvenebileceğini de öğreniyor. Yeni bir eşleşme ortak tahminle başlıyor. Sözcük, sınıflardan birinin belireceğini tek başına görüntüden daha iyi öngördükçe o sınıf için ağırlığı artabiliyor. Diğer sınıf için aynı sözcüğün ağırlığı azalabiliyor.

![Kesintisiz çizgi 65. dönüşte eşleşmeler değişince kesikli çizginin üstüne çıkıyor. 73. dönüşte tekrar altına iniyor.](target-reversal.svg)

Her nokta **tek bir dönüşte** iki hedefin karesel hatalarının ortalamasını gösteriyor. Kesikli çizgi ortak ağırlığı kullanan tahmine ait. Kırmızı noktalar ayrı ağırlıkların daha fazla hataya yol açtığı sekiz dönüşü gösteriyor. Sesler sırayla geldiği için bu sürede her biri dört kez duyuldu.

| 128 yapay dönüş | Ortak ağırlık | Hedefe özgü ağırlık |
|---|---:|---:|
| Her ses kendi hedefini öngörüyor | 0,2563 | 0,1759 |
| İki hedef birlikte dönüyor | 0,0654 | 0,0644 |
| Eşleşmeler 64. dönüşten sonra değişiyor | 0,2563 | 0,1909 |
| Eşleşmeler sekiz dönüşte bir değişiyor | 0,2563 | 0,2597 |

Her hedefte sözcüklü tahminden yalnız görüntüye dayalı tahmini çıkarıp `x` değerini buluyoruz. Gözlenen sonuçtan aynı görüntü tahminini çıkarınca `r` değerini elde ediyoruz. Yeni ağırlık için `(ortak ağırlık + Σxr) / (1 + Σx²)` sonucunu 0 ile 1 arasında tutuyoruz. Aynı eşleşmeye ilişkin dört yeni ayırt edici gözlemden sonra önceki kanıtın ağırlığını yarıya indirmeyi seçtik. İki tahmin aynıysa yerel geçmiş korunuyor. Tek bir hedef bile belirsiz kalsa o karşılaştırmada hiçbir hedefin ağırlığı güncellenmiyor. [Panel](src/CareReading.cs) iki hatayı aynı tamamlanmış dönüşlerde karşılaştırıyor.

[The Alex Studies’in 8. bölümü](https://ereader.perlego.com/1/book/1812692/14) ve [Pepperberg’in deneyi](https://pubmed.ncbi.nlm.nih.gov/1395498/) ilgili nesneyi bulmakla onu tarif etmeyi ayırıyor. [`-TargetGain` ölçümü](tests/Measure-SightForecast.ps1) hangi görsel sınıfın algılanacağını tahmin etme becerisini sınıyor. Bu sonuç sözcüğün anlaşıldığını veya belirli bir bireyin tanındığını kanıtlamıyor.

## Her sözcük için ayrı karşılaştırma

[Pepperberg’in Alex ile yaptığı çalışmada](https://pubmed.ncbi.nlm.nih.gov/1395498/) soru, nesneyi iki özelliğiyle tarif ediyor ve üçüncü bir özelliğini soruyordu. [The Alex Studies’in 8. bölümünden](https://ereader.perlego.com/1/book/1812692/14) yola çıkarak daha dar bir soru sorduk. Tanıdık bir sahne yeniden göründüğünde belirli bir sözcüğü hesaba katmak görsel hedefin belireceğini tahmin etmeye yardımcı oluyor mu?

![Yapay örnekte A için hata farkı hep negatif. B için önce pozitif, sonra belirsiz olan fark 146. dönüşte negatife geçiyor.](cue-evidence.svg)

Yatay eksen her iki sesin toplam dönüş sayısını gösteriyor. Dikey eksende her ses için **sözcüklü tahminin ortalama karesel hatasından yalnız görüntüyle yapılan tahminin hatasını çıkardık**. Sıfırın altında sözcüklü tahmin daha başarılı. Turuncu alan, yalnızca bir kez görülen hedeflerin iki olası sonucunu kapsıyor. Genişliği eksik gözlemlerden kaynaklanıyor. İstatistiksel bir güven düzeyi taşımıyor.

Tek hedefli örnekte 64. gözlem aralığından sonra B sesiyle birlikte hedef de geri dönmeye başlıyor. 65 ile 128 arasında her dördüncü aralıkta hedef yalnızca bir kez görülüyor. 128. dönüşte B için fark −0,05678 ile +0,02607 arasında. 146. dönüşte üst sınır bile sıfırın altında. A’nın sonucu B için belirsizliği gideremiyor.

[Model](src/SightForecast.cs) sonuçtan önce iki tahmini de sabitliyor. İkisini aynı olası sonuçla karşılaştırıyor, önce hedeflerin ortalamasını alıyor ve uygun her aralığı karşılaştırma başına bir kez sayıyor. Eksik gözlemler öğrenilen ağırlıkları değiştirmiyor. [Panel](src/CareReading.cs) araya tek sahne girenlerle birden fazla sahne girenleri ayrı sayıyor. Bu ölçüm sözcüğün anlaşıldığını göstermez ve tepki üretmez.

[`-CueBounds` ile verileri çıkar](tests/Measure-SightForecast.ps1). 12.800 satır, farklı başlangıç zamanları, sahne geçmişleri ve hedef sayılarıyla yapılan tekrarları içeriyor.

## Maliyet tahmini ne kadar yanılabilir?

[Önceki hesap](#hangi-sinyaller-zaten-yoldaydı) her ayak için ayrı maliyet tahmini veriyor. 125 ms sonunda iki ayağın tahminlerinde ne kadar eksik kaldığımıza bakıyoruz. Daha büyük eksiği alıyoruz. İki tahmin de gerçekleşen maliyeti karşılıyorsa sıfır kaydediyoruz. [Model](src/HeatWaterBalance.cs) bu değeri yarım birime yukarı yuvarlıyor. Tamamlanan her çift bir kez sayılıyor.

![17. olayda 25 birimlik paya karşılık maliyet 111,3 birim eksik tahmin edildi. Dört nokta çizgiyi aştı.](demand-errors.svg)

Yeşil çizgi her olaydan **önce** eldeki verilerden hesaplanan hata payını gösteriyor. Noktalar maliyetin kaç birim eksik tahmin edildiğini, kırmızı noktalar payın aşıldığını gösteriyor. 17. olayda iki ayağın taşıdığı yükler arasındaki ilişki tersine döndü. Hata payı ancak bu olayın sonucu geldikten sonra yükseldi.

| 17–32. olaylar, 1 ms örnekleme aralığı | Ortalama hata payı | Payın aşıldığı olaylar |
|---|---:|---:|
| Sabit ilişki | 20,09 | 16 olaydan 1’i |
| Tek değişim | 50,44 | 16 olaydan 4’ü |
| Dört olayda bir değişim | 79,63 | Hiçbiri |
| İpucu yalnızca yükü değişen ayakta | 3,50 | Hiçbiri |

Payın hiç aşılmadığı iki dizide hata paylarının büyüklükleri çok farklı. [Panel](src/CareReading.cs) aynı basınç örüntüsünde dört eski tahminin sonucu belli olana kadar bekliyor. Küçükten büyüğe sıralanmış *n* değer arasında, birden başlayarak `0,8 × (n + 1)` sonucunu yukarı yuvarlayıp o sıradaki değeri alıyoruz. Koşullar değiştiğinde bu payın sonuçların %80’ini kapsayacağı garanti edilemez. [`-MarginDemand` ile yeniden hesaplanabilir](tests/Measure-ToeSequence.ps1). Sağ ve sol ayağı değiştirerek ve ölçümleri yineleyerek tutarlılığı kontrol ettik.

[Alex’in büyüklük karşılaştırmasını yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [kitabın 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) tanıdık ve değişmiş ilişkileri karşılaştırmamıza esin verdi. [Sıçan aksonlarındaki ölçümler](https://pubmed.ncbi.nlm.nih.gov/19745156/) iyon akımlarını inceledi. Bu kaynaklar modeldeki maliyetleri vermiyor. Hata payı enerji depolarını veya [ısı ve su dengesini](research.tr.md#depolar-dolduktan-sonra) değiştirmiyor.

## Hangi sinyaller zaten yoldaydı?

[Ölçümün sonunda](src/PlantarAfferents.cs) duyu ağı son üç milisaniyede yola çıkan atımları sayıyor. Akış sürerse bu atımlar sonraki 125 ms içinde ulaşacak. Akış kesilirse karşılaştırma iptal ediliyor. [Panel](src/CareReading.cs) ancak süre dolduktan sonra ilk tahminle gerçekleşen maliyeti yan yana gösteriyor.

[Maliyet hesabında](src/HeatWaterBalance.cs) her yeni atım 1, varış 2, ara nöron atımı 0,5 birim. Başlangıç değeri [beklenen yeni atım sayısının](#yakın-geçmiş-ne-zaman-daha-ağır-basıyor) üç katı. Buna zaten yolda olan atımların sayısının iki katı ekleniyor. Model aynı basınç örüntüsüyle tamamlanan eski olaylardan ortalama bir düzeltme öğreniyor. Düzeltme ara nöronların maliyetini ekliyor ve süre sonunda hâlâ yolda olan atımların varış maliyetini düşüyor. Tahmin enerji depolarından harcama yapmıyor.

| Göreli birimle ortalama mutlak hata | Geçmiş maliyet ortalaması | Yalnızca yeni atımlar | Yoldakiler dahil | Öğrenilen düzeltmeyle |
|---|---:|---:|---:|---:|
| İki ayak arasında sabit ilişki | 58,66 | 16,01 | 14,24 | 14,29 |
| Tek değişim | 58,66 | 51,12 | 51,12 | 49,82 |
| Dört olayda bir değişim | 58,66 | 60,98 | 60,98 | 61,00 |
| İpucu yalnızca yükü değişen ayakta | 65,90 | 12,50 | 9,50 | 0,17 |

Tablo [`-ExpectedDemand`](tests/Measure-ToeSequence.ps1) çıktısında 25 ms arayla örneklenen dizilerin 17–32. olaylarını ve yükü değişen ayağı kapsıyor. Son satırın 17. olayında 39 yeni atım, 42 varış ve 19 ara nöron atımı toplam 132,5 birim tuttu. Tahmin 132,69’du. Örnekleme aralığı 1 ms olduğunda bu ayakta tahmin başlarken yolda atım yoktu. Ölçüm aralığının nerede başladığı sonucu etkiliyor.

[Sıçan hipokampusundaki aksonlarda](https://pubmed.ncbi.nlm.nih.gov/19745156/) atım sırasındaki iyon akımları incelendi. Birim maliyetler bizim varsayımımız. [Isı ve su hesabı](research.tr.md#depolar-dolduktan-sonra) modelde gerçekleşen olaylara dayanıyor. [Alex’in büyüklük karşılaştırmaları](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [kitabın 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) ipuçları arasındaki ilişkileri nasıl değiştirebileceğimize fikir verdi. Bu kaynaklardan fizyolojik sabit çıkarmadık.

## Yakın geçmiş ne zaman daha ağır basıyor?

[Önceki karşılaştırmada](#eski-bir-basınç-örüntüsünün-etkisi-ne-kadar-sürmeli) yakın geçmişe ağırlık vermek tek değişimden sonra işe yaradı. İlişki sık sık tersine döndüğünde ise hata arttı. [Yeni hesap](src/ToeSequence.cs) önümüzdeki 125 ms için yapılan iki tahmini hangi oranda birleştireceğini öğreniyor.

![İlişki 17. olayda değişiyor. Yakın geçmişin payı ancak 19. olayda sıfırdan yükseliyor ve birleşik tahmin bu kez yüksek kalıyor.](combined-demand.svg)

**I** her sonuç gelmeden önce yakın geçmişe verilen ağırlığı gösteriyor. **II** yükü değişen ayakta tahmin edilen atım sayısından gerçekleşen sayının çıkarılmasıyla bulundu. İlişki 17. olayda tersine döndü. Yakın geçmişin payı 19. olayda 0,71’e, 21. olayda 1’e ulaştı. Bu pay 1 olduğunda bile eski örneklerin daha düşük ağırlıkla etkisi sürüyor.

Her yeni basınç örüntüsünde iki tahminin payı eşit başlıyor. İki ayak için ortak bir ağırlık kullanıyoruz. Önceki hataların kareleri toplamına ağırlığın 0,5’ten uzaklığının karesini ekliyoruz. Bu toplamı en aza indiren 0 ile 1 arasındaki ağırlığı seçiyoruz. Her tahminin hatası, ağırlık güncellenmeden önce ölçülüyor. İki tahmin aynıysa ağırlık değişmiyor.

| Ayak başına ortalama mutlak hata, 17–32. olaylar | Olaylar eşit ağırlıklı | Son olaylar daha ağırlıklı | Öğrenilen karışım |
|---|---:|---:|---:|
| Sabit ilişki | 2,00 | 2,34 | 2,00 |
| Tek değişim | 11,69 | 6,78 | 6,86 |
| Dört olayda bir değişim | 8,37 | 9,67 | 8,37 |

Tablo [`-CombinedDemand`](tests/Measure-ToeSequence.ps1) çıktısının 1 ms arayla örneklenen bölümünden hesaplandı. [Panel](src/CareReading.cs) o ana kadarki ortalama hatayı veriyor. Birleşik tahmin, iki tahminden daha iyi olanının gerisinde kalabiliyor. [Alex’in büyüklük karşılaştırmasını yeni örneklere taşıması](https://pubmed.ncbi.nlm.nih.gov/1935007/) ve [kitabın 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) ilk karşılaşmayı sonraki sonuçlardan ayırmamıza esin verdi. [Tavukların ayak bileği eklemindeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/1436491/) mekanik uyarılara verilen duyusal yanıtları tarif ediyor. İki çalışma da Afrika grisinin ayakları için bir öğrenme kuralı ortaya koymuyor.

## Eski bir basınç örüntüsünün etkisi ne kadar sürmeli?

[Alex göreli büyüklük karşılaştırmasını yeni örneklere taşıyabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). [*The Alex Studies* kitabının 9. bölümünden](https://ereader.perlego.com/1/book/1812692/15) yola çıkarak bir ilişki değiştiğinde ilk karşılaşmayı sonraki sonuçlardan ayrı değerlendirdik. Basınç dizilerini ve zaman sabitlerini biz seçtik.

[İki tahmin de](src/ToeSequence.cs) iki ayağın sinyallerini kullanıyor. **B** aynı artış ve azalış örüntüsüyle tamamlanmış bütün olaylara eşit ağırlık veriyor. **C** ise her dört yeni eşleşmede eski bir olayın ağırlığını yarıya indiriyor. Yarıda kalan gözlemler, yinelenen kareler ve başka örüntüler bu ağırlığı değiştirmiyor. [Panel](src/CareReading.cs) önümüzdeki 125 ms içinde üretilecek yeni duyu atımı sayısı için her iki tahminin ortalama mutlak hatasını gösteriyor.

![Sekiz blokta ayak başına hata. I’deki tek değişimden sonra C daha hızlı toparlanıyor. II’de sık değişim olduğunda B çoğu kez daha isabetli.](recent-demand.svg)

Her blokta 1 ms arayla örneklenen dört olay var. İlk olay başlangıç verisini sağlıyor. Gölgeli alanlarda ilişki tersine dönüyor. **I** dizisinin 17. olayında hatalar ayak başına 17,61 ve 17,84 atımdı. İyileşme daha sonra geldi.

| 17–32. olaylardaki ortalama hata | B | C |
|---|---:|---:|
| Sabit ilişki | 2,00 | 2,34 |
| I · Tek değişim | 11,69 | 6,78 |
| II · Dört olayda bir değişim | 8,37 | 9,67 |

[`-RecentDemand`](tests/Measure-ToeSequence.ps1) sağ ve sol ayağın yer değiştirdiği diziler, tekrarlanan gözlemler ve 25 ms arayla örneklenen diziler dahil 1.024 olayı yeniden üretiyor. Tabloyu tek tek tahminlerden hesapladık. Dışa aktarılan dosyadaki hata sütunları o ana kadarki ortalamayı gösteriyor.

İki hesapta da katsayılara uygulanan ceza sabiti bir atımın karesi. C’de önceki örneklerin toplam ağırlığı daha düşük olduğu için ceza daha etkili. Kontrol için her tahminden önce ağırlıkları, toplamları o ana kadarki örnek sayısına eşit olacak şekilde ölçekledik. I ve II için ortalama hatalar bu kez 6,77 ve 9,67 oldu. Tek değişimdeki avantaj ve sık değişimdeki kayıp sürdü.

## Bir ayak diğeri hakkında ne söyleyebilir?

[*The Alex Studies* kitabının 9. bölümü](https://ereader.perlego.com/1/book/1812692/15) ve [Alex ile yapılan göreli büyüklük çalışması](https://pubmed.ncbi.nlm.nih.gov/1935007/) bağlamı değiştirmek için bir fikir verdi. İlk sinyali sabit tutup eşlik eden sinyali değiştirdik. Burada ikinci sinyalin sayısal tahmini iyileştirip iyileştirmediğine bakıyoruz. Alex’in deneyinde nesneler karşılaştırılmıştı. O deney ayak refleksleri hakkında ölçüm sunmuyor.

[Yapay basınç dizilerimizde](tests/Measure-ToeSequence.ps1) bir ayaktaki değer 0,50 veya 0,75’te sabit kalıyor. Diğer ayakta 0,25 veya 0,40’tan başlayıp her seferinde 0,25 artıyor. İkinci ayağın yükü yeniden değişmeden önce tahmin yapıyoruz. **A** ayağın kendi geçmişindeki sürekli bası sinyalini kullanıyor. **B** buna öteki ayağın sinyalinden, ilk ayağın verileriyle kurulan doğrusal ilişkinin açıklayamadığı kısmı ekliyor. Sabit veya kopya bilgi A’nın sonucunu değiştirmiyor. İki hesap da yalnızca aynı artış ve azalış örüntüsüyle daha önce tamamlanan olaylardan öğreniyor.

![Ayak başına ortalama mutlak atım hatası. II dizisinde beşinci grupta ilişki tersine dönünce B avantajını kaybediyor.](paired-demand.svg)

**I** dizisinde sabit ayaktaki daha yüksek yükün ardından diğer ayakta artış geliyor. **II** dizisinde 16. olaydan sonra bu ilişki tersine dönüyor. Yatay eksen dörder olaylık sekiz grubu gösteriyor. Ölçüm aralığı 1 ms. İlk olay başlangıç değerini oluşturuyor. Her nokta, sonraki 125 ms’de ayak başına yeni duyu atımı sayısının tahminindeki ortalama mutlak hatayı gösteriyor.

| 17–32. olaylar | A | B |
|---|---:|---:|
| Sabit ilişki | 8,22 | 2,00 |
| Tersine dönen ilişki | 8,22 | 11,69 |
| Dört olayda bir tersine dönüş | 8,22 | 8,37 |
| Değişen ayağın kendi sinyali yeterli | 0,02 | 0,02 |

`-PairedDemand` seçeneği ayakların yer değiştirdiği, aynı ölçümün tekrarlandığı ve ikinci örnekleme aralığının kullanıldığı durumlarla birlikte 1.024 olayı gösteriyor. [Öğrenme sistemi](src/ToeSequence.cs) oturum boyunca ortalamaları ve sinyallerin birlikte nasıl değiştiğini saklıyor. Doğrusal modeli ve katsayıları sınırlama yöntemini biz seçtik. Tersine dönüşte artan hata, tekrarlı örneklerden çıkarılabilecek sonuçların sınırını gösteriyor.

## Basınç değişmeden önce

[Pepperberg’in göreli büyüklük çalışmasında](https://pubmed.ncbi.nlm.nih.gov/1935007/) Alex bir nesneyi diğeriyle karşılaştırabiliyordu. [*The Alex Studies* kitabının 9. bölümünden](https://ereader.perlego.com/1/book/1812692/15) bir karşılaştırma fikri aldık. Bir sinyali sabit tutup bağlamını değiştirdik. Buradaki amaç ayaklardan gelecek sinyalleri tahmin etmek. Sonuçlar modelin göreli büyüklüğü anladığını göstermiyor.

[Tavukların ayak bileğinden alınan kayıtlarda](https://pubmed.ncbi.nlm.nih.gov/1436491/) hızlı ve yavaş uyum gösteren duyu yanıtları ayırt edildi. [Ayak modelinde](src/PlantarAfferents.cs) sürekli basınç, artış ve azalış ayrı kanallarda işleniyor. Zamanlar ve atım hızları sayısal varsayımlar. Afrika grisi için elimizde eşdeğer ölçüm yok.

250 ms boyunca değişim sinyali gelmezse [öğrenme sistemi](src/ToeSequence.cs) ilk etkin ölçümdeki bütün artış ve azalışları bir arada değerlendiriyor. **A** aynı örüntünün geçmişteki sonuçlarından sonraki 125 ms’de ayak başına kaç yeni duyu atımı oluşacağını tahmin ediyor. **B** ayrıca her ayakta önceki 125 ms’deki sürekli bası sinyalleriyle sonraki atım sayısı arasındaki ilişkiyi öğreniyor. Geçmiş aralığı ilk etkin ölçüm başlamadan bitiyor. Ölçüm kesilirse iki hesap da o olaydan öğrenmiyor.

![Ayak başına atım hatası. B tekrarlı dizide A’dan daha az, beklenmedik değişimin hemen ardından daha fazla hata yapıyor.](signed-demand.svg)

**I** dört basınç örüntüsünü iki tarafta da tekrarlıyor. **II** üçüncü ve dördüncü grupta iki tahmin yapıldıktan sonra, 375. milisaniyede yükü yeniden değiştiriyor. Çubuklar 1 ms aralıklı ölçümlerde ayak başına ortalama mutlak hatayı gösteriyor. Yalnızca daha önce görülen örüntüleri karşılaştırdık. İlk grupta 3, sonraki her grupta 8 karşılaştırma var. Üçüncü grupta B, I dizisinde hatayı 1,65’ten 0,01’e düşürdü. II dizisinde ise 4,65’ten 4,95’e yükseltti.

Her ayak ve örüntü için ayrı bir eğim öğreniliyor. Küçük farkların etkisini sınırlamak için paydadaki kareler toplamına 1 ekliyoruz. Tahminin alt sınırı sıfır. [Salt okunur panel](src/CareReading.cs) yalnız etkin ayaklara veya yalnız artışlara göre yapılan iki tahmini de karşılaştırıyor. Bellek tek oturum boyunca korunuyor. [384 yapay olayı `-SignedDemand` ile incele.](tests/Measure-ToeSequence.ps1)

## Eksik görüntüler sonucu ne zaman değiştirebilir?

[Alex iki nesnenin ortak özelliği olmadığını bildirebiliyordu.](https://pubmed.ncbi.nlm.nih.gov/16812572/) [*The Alex Studies* kitabının 6. bölümü](https://ereader.perlego.com/1/book/1812692/12) Jako için daha dar bir soru düşündürdü. Bir nesneyi belirsiz görmek, bir sese ilişkin iki bellek hesabını karşılaştırırken sonucu ne kadar değiştirir? Bu hesap Jako’nun yokluk kavramını anladığını göstermez.

[Önceki dizide](#hangi-dönüşlerde-eski-kanıtın-etkisi-azalmalı) iki ses 65. dönüşten itibaren aynı sonucu haber veriyordu. Bu kez 65 ile 128 arasında her dördüncü dönüşte hedefi yalnızca bir kez gösterdik. [Hesap](src/SightForecast.cs) bir hedef bile belirsizse o dönüşte ağırlıkları güncellemiyor. [Panel](src/CareReading.cs) hata farkının alabileceği değerleri de gösteriyor.

![128. dönüşte aralık sıfırın iki yanına uzanıyor. 142 ile 320 arasında sıfırın altında kalıyor.](clock-bounds.svg)

**A** bütün dönüşlerdeki olası ortalama hata farkını, **B** yalnızca eksiksiz dönüşlerdeki farkı gösteriyor. Yatay eksen 64–320 arasındaki dönüşleri sayıyor. Eksi değerler yakın geçmişin lehine. 128. dönüşte B değeri −0,00285. A ise −0,00402 ile +0,00140 arasında. Hangi hesabın daha iyi olduğu henüz belli değil. İki hedeften yalnızca biri belirsiz olduğunda A aralığı −0,00402 ile −0,00131 arasına daralıyor.

Yakın geçmişin tahmini *p*, tüm geçmişin tahmini *q* ve sonuç *y* ise karesel hata farkı `(p−q)(p+q−2y)`. İki tahmini de aynı sonuçla karşılaştırıyoruz. Belirsiz bir hedefte 0 ve 1 için hesaplanan farkların küçüğünü ve büyüğünü alıyoruz. Önce her dönüşteki hedeflerin, ardından dönüşlerin ortalamasını hesaplıyoruz. Tahminler eşitse belirsizlik artmıyor. Bu sınırlar yapılmış tahminler için geçerli. Eksik sonuçlar öğrenmeye katılsaydı sonraki tahminler değişebilirdi.

[`-ClockBounds` ile 12.800 yapay dönüşü incele.](tests/Measure-SightForecast.ps1) Karşılaştırmada yakın ve uzak dönüşler, iki açılış zamanı, bir veya iki hedef ve beş görünürlük düzeni var.

## Hangi dönüşlerde eski kanıtın etkisi azalmalı?

[Alex iki nesnenin ortak veya farklı özellikleri olup olmadığını bildirebildi](https://pubmed.ncbi.nlm.nih.gov/16812572/). [*The Alex Studies* kitabının altıncı bölümünden](https://ereader.perlego.com/1/book/1812692/12) hareketle modelde bir ayrım yaptık. Görüş açıksa hedefin görünmemesi bir sonuç sayılabilir. Eksik görüntüyle bu sonuca varılamaz. Sonuç açık olsa bile iki tahmin aynıysa hangisine güvenmek gerektiği konusunda kanıt elde edemeyiz. Bu karşılaştırma tahmin hatasını ölçüyor. Yokluk kavramının öğrenildiğini göstermiyor.

[İki tahminden biri](src/SightForecast.cs) sözcüğün kendi geçmişini kullanıyor. Diğeri başka sözcüklerin sunduğu bilgiyi de hesaba katıyor. İkinci tahmine verilen payı izliyoruz. **A** [birikimli hesabı](#bir-sözcük-kendi-kendini-doğrulayabilir-mi) koruyor. **B** tahminlerin farklı olduğu 16 tam dönüşte eski kanıtın etkisini yarıya indiriyor. Bu süreyi ve 10⁻¹² sayısal toleransı model için biz seçtik. Bir dönüşte gözlenen hedef sayısı kaç olursa olsun o dönüş bir kez sayılıyor. Tahminler eşit olduğunda da tamamlanmış gözlemler ortalama hata hesabına giriyor. [Panel](src/CareReading.cs) tahminlerin kaç dönüşte ayrıştığını gösteriyor.

![65. dönüşten itibaren iki ses aynı şeyi haber veriyor. B, 92. dönüşte, A ise 244. dönüşte yarıyı geçiyor.](transfer-clock.svg)

Grafikte 60–320. dönüşler var. Hedef birinci sesten sonra hep göründü. İkinci sesten sonra başlangıçta görünmedi, 65. dönüşten itibaren görünmeye başladı. Her tahmin sonuçtan önce sabitlendi. %50’nin aşılması, diğer sözcükleri kullanan tahmine daha fazla ağırlık verilmesi anlamına geliyor. Bu bir tanıma eşiği olarak yorumlanamaz.

[`-TransferClock` ile 17.920 yapay dönüşü inceleyebilirsiniz](tests/Measure-SightForecast.ps1). Tabloda 65–128. dönüşlerin ortalama karesel hatası var. Düşük değer daha iyi.

| 65. dönüşten itibaren | A · Birikimli | B · Yakın geçmiş |
|---|---:|---:|
| Uyum bitiyor | 0,19368 | 0,18191 |
| Uyum başlıyor | 0,09063 | 0,08338 |
| Her 16 dönüşte değişiyor | 0,16262 | 0,16329 |

Uyum 65. dönüşte başlayıp 129. dönüşte sona erdiğinde B, 129–192. dönüşlerde daha çok hata yaptı. A’nın hatası 0,17811, B’ninki 0,18130 oldu. Karşılaştırma için iki hesabı da koruyoruz. Bu hesaplar konuşmayı veya hareketi belirlemiyor.

## Bir sözcük kendi kendini doğrulayabilir mi?

[Alex, iki özelliğiyle tarif edilen nesneyi seçip başka bir özelliğini söyleyebildi](https://pubmed.ncbi.nlm.nih.gov/1395498/). [*The Alex Studies* kitabının dördüncü bölümünde](https://ereader.perlego.com/1/book/1812692/10) yeni birleşimlerin nasıl ele alındığından yola çıktık. Bir sesin kendi geçmişinden çıkan tahmini diğer seslerin katkısından ayırdık. Model yalnızca hedefin görünüp görünmeyeceğini tahmin ediyor. Buradan Alex’te incelenen kategori becerilerine sahip olduğu sonucu çıkmaz.

[Önceki hesapta](#bir-sözcükten-öğrenilen-diğerine-ne-kadar-aktarılmalı) o an duyulan sözcük hem ortak hem de kendine özgü geçmişte yer alıyordu. [Yeni hesap](src/SightForecast.cs), ortak tahmini başlangıç değeri olarak kullanmadan önce o sözcüğün katkısını çıkarıyor. Her sözcüğün kendi geçmişi korunuyor. Başka sözcüklere ait eski kanıtların etkisi, o anki sözcüğün duyulduğu dönüşlerde de azalıyor. Eksik gözlem iki geçmişin de zamanını ilerletmiyor.

Model biri yalnızca sözcüğün geçmişinden, diğeri başka sözcüklerin de katkısıyla hesaplanan iki tahmini birleştiriyor. İkincinin payını önceki hatalardan öğreniyor. Her hedef için *x* ikinci tahminle ilkinin farkı, *e* ise gözlenen sonuçla ilk tahminin farkı. Her dönüşte *xe* ve *x²* ortalamalarını ayrı ayrı topluyoruz. Sonraki pay (0,03125 + Σxe) / (0,0625 + Σx²) ile hesaplanıp [0, 1] aralığında tutuluyor. Başlangıç payının ½ olması için bu sabitleri biz seçtik. [Panel](src/CareReading.cs) son payı, aktarım kullanıldığında ve kullanılmadığında oluşan hataları gösteriyor.

![Her dönüş öncesinde aktarımın payı. İki ses uyuştuğunda artıyor, çeliştiğinde düşüyor, tek ses olduğunda yarıda kalıyor.](separate-cues.svg)

**+** hedefin göründüğünü, **−** ise görünmediğinin doğrulandığını gösteriyor. Üçüncü dönüşten önce aktarım payı A+ B+ sonrasında %62,7, A+ B− sonrasında %27,7 oldu. Yalnızca A varsa iki tahmin zaten aynı. Bu durumda %50 pay, aktarımın yararı hakkında bilgi vermiyor.

[`-SplitCue` ile 7.168 yapay dönüşü inceleyebilirsiniz](tests/Measure-SightForecast.ps1). Tabloda 65–128. dönüşlerin ortalama karesel hatası var. Düşük değer daha iyi.

| Hedefin görünme düzeni | Yalnız kendi geçmişi | Diğerleri hep dâhil | Öğrenilen pay | Önceki örtüşen geçmiş |
|---|---:|---:|---:|---:|
| A+ B+ | 0,07252 | 0,06250 | 0,06250 | 0,06250 |
| A+ B− | 0,16126 | 0,18563 | 0,16126 | 0,17101 |
| A+ B− ardından A− B+ | 0,19630 | 0,22381 | 0,19630 | 0,20293 |
| A+ B+ ardından A− B− | 0,28387 | 0,27461 | 0,27461 | 0,27299 |
| Her B− için üç A+ | 0,11687 | 0,14000 | 0,11687 | 0,11036 |
| Yalnız A+ | 0,07249 | 0,07249 | 0,07249 | 0,06250 |
| Dört A+ ve dört B− tekrarı | 0,16126 | 0,18504 | 0,16126 | 0,17004 |

Dizilerin ikinci yarısında öğrenilen pay, iki tahminden daha iyi olanının hatasına ulaştı. Üç satırda eski hesabın hatası daha düşüktü. İlişkilerin tersine döndüğü iki dizide de seslerin birbiriyle uyuşup uyuşmadığı değişmedi.

**Uyumun kendisi değişirse ne olur?** Ayrı bir hesapta A ve B’yi 320 dönüş boyunca sırayla kullandık. A’dan sonra hedef hep göründü. 64. dönüşün ardından B’den sonra görünen hedef kayboldu veya bunun tersi oldu. Temel tahminleri 0,75 ve 0,50’de tuttuk. Sesler çelişmeye başladığında öğrenilen pay ilk kez 90. dönüşte yarının altına indi. Sesler uyuşmaya başladığında ise yarıyı ancak 244. dönüşte geçti. Birikmiş hataları kullanan bu hesap, başka sözcüklerden yeniden yararlanmakta gecikebiliyor. Tahminler konuşmayı yönlendirmiyor.

## Bir sözcükten öğrenilen diğerine ne kadar aktarılmalı?

[Eğitim alan bir Afrika grisi, bir nesnenin adını söylemekle onu istemeyi ayırt edebildi](https://doi.org/10.1017/S014271640000045X). [*The Alex Studies* kitabının üçüncü bölümü](https://ereader.perlego.com/1/book/1812692/9) bizi her sesin geçmişini ayrı tutmaya yöneltti. Buradaki soru daha dar. Belirli bir sözcüğü duymak, birazdan neyin görüneceğini tahmin etmeye yardımcı oluyor mu? Sonuçlardan niyet veya sözcüğün anlamını kavrama çıkarımı yapamayız.

[Görsel tahmin modeli](src/SightForecast.cs) yeni bir sözcüğe önce yakın geçmişteki sahne dönüşlerinden öğrendiği ortak ağırlığı veriyor. Sözcüğe özgü kanıtlar biriktikçe ağırlık ortak değerden uzaklaşabiliyor. [Önceki hesapta](#sözcük-tahmine-ne-katıyor) ½ yerine güncel ortak ağırlığı kullanıp her sözcüğün toplamlarını ayrı tutuyoruz. Başka sözcükler ortak başlangıç değerini değiştirebiliyor. Aynı dönüş her iki hesaba da girebildiğinden iki tahminin uyuşması bağımsız doğrulama sayılmıyor. Bir sözcüğün kendi kanıtlarının etkisi ise ancak o sözcükle dört tam dönüş daha gözlendiğinde yarıya iniyor. Model ağırlıkları sonuçtan önce sabitliyor. Oturum geçmişi temizlenince ağırlıklar başlangıç değerlerine dönüyor.

[`-CueReturn` ile 5.120 yapay gözlemi inceleyebilirsiniz](tests/Measure-SightForecast.ps1). İki sesi sırayla kullandık. Sözcüğü kullanan tahmini 0,75’te, sahne tahminini 0,50’de tuttuk. Son koşulda her B için üç kez A duyuldu. Tabloda 65–128. dönüşlerin ortalama karesel hatası var. Düşük değer daha iyi.

| Hedef ne zaman göründü? | Ortak geçmiş | Ortak ve sözcüğe özgü geçmiş |
|---|---:|---:|
| İki sesten sonra da | 0,07249 | 0,06250 |
| Yalnızca A’dan sonra | 0,27039 | 0,17101 |
| Önce yalnızca A, sonra yalnızca B’den sonra | 0,26978 | 0,20293 |
| İlk yarıda her iki sesten sonra, ikinci yarıda hiç | 0,26697 | 0,27299 |
| Yalnızca daha sık duyulan A’dan sonra | 0,20431 | 0,11036 |

![Her gözlem öncesinde A ve B için kullanılan ağırlıklar. 65. dönüşte ilişki tersine dönüyor. Altıncı çiftte B öne geçiyor.](cue-return.svg)

Grafik üçüncü satırı gösteriyor. 65. dönüşte A’nın ağırlığı hâlâ %78,5’ti. 75. dönüşte A’nın ağırlığı %19,0, 76. dönüşte B’ninki %30,3 oldu. Ağırlık sıfıra indiğinde yalnızca sahne tahmini kullanılıyor. Sözcük silinmiyor. [Panel](src/CareReading.cs) son ağırlığı ve ortalama hatayı gösteriyor. Bu hesaplar Jako’nun ne söyleyeceğini belirlemiyor.

## Sözcük tahmine ne katıyor?

[İki Afrika grisiyle yapılan bir çalışmada ortak dikkat, nesne adlarını öğrenmede etkiliydi](https://pubmed.ncbi.nlm.nih.gov/8858848/). [*The Alex Studies* kitabının ikinci bölümünden](https://ereader.perlego.com/1/book/1812692/8) yola çıkarak önce sahnenin tek başına ne kadar bilgi verdiğini sorduk. Model, duyulan sözcüğün görsel tahmine katkısını ölçüyor. Sözcüğün anlamını kavradığını veya konuşan kişiyle ortak dikkat kurduğunu göstermek için başka kanıtlar gerekir.

[Bir sahne yeniden görüldüğünde](src/SightForecast.cs) bir tahmin aynı sözcüğün duyulduğu önceki örnekleri kullanıyor. Diğeri sözcük ayrımı yapmadan örnekleri birleştiriyor. Her ikisi de ilk sahneyi ve aradaki sahneyi hesaba katıyor. Model artık ilk tahmine ne kadar ağırlık vereceğini öğreniyor. Doğrudan dönüşler ve araya fazladan bir sahnenin girdiği dönüşler ayrı tutuluyor. **A** bu oturumun tüm tamamlanmış dönüşlerini kullanıyor. **B** her dört tam dönüşte eski kanıtların etkisini yarıya indiriyor. Bu süreyi model için biz seçtik.

İki ağırlık da ½ ile başlıyor. Her dönüşte hedefler görülmeden önce ağırlıkları sabitliyoruz. Her hedef için *d* iki tahminin farkı, *e* ise gözlenen sonuçtan sözcük ayrımı yapmayan tahmin çıkarıldığında kalan fark. Her gözlem aralığında *de* ve *d²* ortalamalarını ayrı toplamlara ekliyoruz. B için önce eski toplamların etkisini azaltıyoruz. Sonraki ağırlık (½ + Σde) / (1 + Σd²) ile hesaplanıyor ve [0, 1] aralığında tutuluyor. Aynı aralıkta iki hedef, toplamda tek hedef kadar katkı yapıyor. Eksik gözlemlerde ağırlıklar ve eski kanıtların etkisi korunuyor.

[`-ReturnSound` ile 2.048 yapay dönüşü inceleyebilirsiniz](tests/Measure-SightForecast.ps1). İki tahmini 0,75 ve 0,50 değerlerinde sabit tuttuk. Grafik her dönüşten **önce** ilk tahmine verilen ağırlığı gösteriyor. Hedef 33. dönüşte kayboluyor. 43. dönüşte A hâlâ %89,7 ağırlık verirken B sıfıra iniyor.

![A bütün geçmişi kullanıyor. Yakın geçmişi kullanan B, 36. dönüşte yarının altına iniyor.](return-sound.svg)

| Sözcükten sonra hedef | A · 33–64. dönüşlerde ortalama karesel hata | B · Aynı ölçüm |
|---|---:|---:|
| Hep var | 0,06250 | 0,07252 |
| 33. dönüşte kayboluyor | 0,44045 | 0,28387 |
| 33. dönüşte beliriyor | 0,24882 | 0,10873 |
| Bir var, bir yok | 0,25508 | 0,27040 |

Düşük hata daha iyi. Yakın geçmişe ağırlık vermek, ilişki bir kez değiştiğinde hatayı azalttı. Hedef bir görünüp bir kaybolduğunda hatayı artırdı. [Gözlem panelinde](src/CareReading.cs) iki ağırlık ve iki hata değeri de gösteriliyor. Bu hesaplar Jako’nun ne söyleyeceğini belirlemiyor.

## Sıradaki sinyali hangi ipucu daha iyi öngörüyor?

[Alex, iki özelliğiyle tarif edilen bir nesnenin başka bir özelliğini belirleyebiliyordu](https://pubmed.ncbi.nlm.nih.gov/1395498/). [*The Alex Studies* kitabının kategoriler bölümünden](https://ereader.perlego.com/1/book/1812692/10) esinlenerek hangi özelliğin bilgi taşıdığını değiştirdik. Basınç tahmininde başarı, modelin kategori kavramını anladığını göstermez.

[Dört tahmin](src/ToeSequence.cs) diğer ayakta 125 ms içinde basınç artışı olup olmayacağını öngörüyor. **A** ilk basan parmak grubunu kullanıyor. **B** hem grubu hem önceki yükü eşleştiriyor. **C** aynı yükle ilgili tüm geçmişi kullanıyor. **D** aynı yükte dört gözlem sonra eski kanıtın ağırlığını yarıya indiriyor. Başlangıç ayağına göre iki ayrı geçmiş tutuluyor.

Her tahminin ilk ağırlığı dörtte bir. Sonucu görmeden önce olasılıkları birleştiriyoruz. Geçerli bir ölçüm aralığının ardından her ağırlığı o tahminin gerçekleşen sonuca verdiği olasılıkla çarpıyoruz. Toplamı bire getirip ağırlığın 1/64’ünü dördüne eşit dağıtıyoruz. [Herbster ve Warmuth’un yönteminden](https://doi.org/10.1023/A:1007424614876) uyarlanan bu işlem, her tahmine ileride yeniden ağırlık kazanma olanağı veriyor. Oranı model için seçtik. Eksik gözlemler ağırlıkları değiştirmiyor.

[`-CueHistory` ile 7.200 ölçüm aralığını çıkar](tests/Measure-ToeSequence.ps1). Grafik yük ilişkisinin tersine dönmesinden sonraki ilk 61 gözlemin her birinden önceki ağırlıkları gösteriyor. İlk iki gözlemde C, 3–33 arasında A, 34’ten itibaren D önde. Geçici olarak öne çıkan bir ipucu yalnızca diğerlerinden daha az yanılmış olabilir.

![Tüm yük geçmişinin ağırlığı başlangıçta yüzde 93’e yakın. Yakın geçmiş 34. gözlemde parmak grubunu geçiyor.](cue-history.svg)

| Ortalama karesel olasılık hatası, 7–12. turlar | Önceki yük birleşimi | Dört tahmin birlikte | Sonuçlara göre en iyi tek tahmin |
|---|---:|---:|---:|
| Her seferinde yanıt | 0,00348 | 0,00032 | C · 0,00006 |
| Hep aynı iki yük durumunda yanıt | 0,00348 | 0,00036 | C · 0,00006 |
| Yük ilişkisi tersine dönüyor | 0,05558 | 0,04809 | D · 0,04919 |
| Yalnızca 0 numaralı parmak önemli | 0,26318 | 0,00153 | A · 0,00079 |
| Yükten 0 numaralı parmağa geçiş | 0,31005 | 0,14266 | A · 0,13386 |

Düşük hata daha iyi. Dört tahmin birlikte bu beş dizide önceki birleşimden daha iyi sonuç verdi. Dört dizide ise tek bir tahmin yeni birleşimi geçti. Son dizide 6. turun sonuna kadar iki ayak da yük taşırken veya ikisi de boşken yanıt geldi. Ardından yanıtı ilk basan grupta 0 numaralı parmağın bulunması belirledi. [Panel](src/CareReading.cs) hataları gösteriyor. Tahminler tutuş seçmiyor.

**Sıra da etkili.** Ayrı bir kontrolde her turdaki 60 parmak grubu ve yük eşleşmesinin sırasını karıştırdık. İlişki tersine döndüğünde birleşik hata 0,04781 ile 0,04992 arasındaydı. Birleşim 40 koşunun 36’sında D’yi geçti. Yeniden hesaplamak için .NET Framework’te tek bir `Random(73112)` akışıyla tablodaki sırayı izleyip her koşuda öğrenme modelini sıfırla. Her turda 0–59 arası indeksleri art arda gelen `Next()` değerlerine göre sırala. i indeksi, 1 + floor(i/4) numaralı grubu ve i’nin 4’e bölümünden kalan yük kodunu temsil ediyor.

## Bir tutuştan diğerine ne aktarılabilir?

[Alex göreli büyüklük karşılaştırmasını yeni nesnelere aktarabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) çalışmasında ilk yanıtla sonraki öğrenmenin ayrı değerlendirilmesi modele bir soru sormamıza yardımcı oldu. Bir başlangıç örüntüsü diğeri hakkında ne anlatabilir? Burada ölçtüğümüz şey bir basınç sinyalinin belirli sürede gelip gelmediği. Düşük hata tek başına kavram öğrenildiğini göstermez.

[Yeni karşılaştırma](src/ToeSequence.cs), başlangıçtaki parmak grupları arasında **125 ms içinde diğer ayakta herhangi bir basınç artışı olasılığını** paylaşıyor. Başlangıç tarafı ve önceki yük eşleşmeli. Hangi parmağın katılacağına ilişkin tahminler kendi grubunun geçmişini kullanıyor. Kesintiler ve eksik ölçümler yeni kanıt sayılmıyor.

- **A** her başlangıç grubu ve yük için ayrı geçmiş tutuyor.
- **B** yük aynıysa tüm başlangıç gruplarının geçmişinden yararlanıyor.
- **C** B’yi daha kısa bir geçmişle birleştiriyor. Kısa geçmişte her gözlemin ağırlığı eşleşen dört pencereden sonra yarıya iniyor. İki tahmine ne kadar güvenileceğini yakın zamandaki karesel hatalar belirliyor. Yeni sonucu eklemeden önce iki tahminin exp(−2 × ağırlıklı hata toplamı) değerlerini toplamları bir olacak şekilde ölçekliyoruz. Hata toplamlarında da aynı yarılanma süresi geçerli.

[`-SharedLoad` ile 5.760 pencereyi çıkar](tests/Measure-ToeSequence.ps1). Grafik 7. turda ilişkinin tersine döndüğü andan sonrasını gösteriyor. Her nokta tek başlangıç ayağı için art arda 20 tahminin ortalaması. Yatay eksen pencere sayısı, dikey eksen ortalama karesel olasılık hatası. Düşük değer daha iyi.

![Değişimden sonra C ilk 20 pencerede 0,566 iken üçüncü grupta 0,048’e iniyor. Aynı grupta A ve B 0,75’in üzerinde.](shared-load.svg)

| 7–12. turlar | A | B | Yalnız kısa geçmiş | C |
|---|---:|---:|---:|---:|
| Her seferinde yanıt | 0,00985 | 0,00006 | 0,01457 | 0,00348 |
| Hep aynı iki yük durumunda yanıt | 0,00985 | 0,00006 | 0,01457 | 0,00348 |
| Yük ilişkisi tersine dönüyor | 0,48262 | 0,49863 | 0,04919 | 0,05558 |
| Yanıtı yalnızca 0 numaralı parmak belirliyor | 0,00985 | 0,25078 | 0,28206 | 0,26318 |

Son dizide yalnızca başlangıç grubunda 0 numaralı parmak varsa yanıt geliyor. Bu, maskenin en düşük bitine karşılık geliyor. Gruplar arasında paylaşım önemli ayrımı kaybettiriyor. İlişkinin tersine döndüğü dizide bile kısa geçmiş tek başına C’den daha iyi. [Panel](src/CareReading.cs) B’nin, kısa geçmişin ve C’nin hatalarını gösteriyor. Hiçbir hesap hareket seçmiyor.

## Diğer ayakta basınç artmayınca

[Alex iki nesnede sorulan özelliklerden hiçbirinin ortak olmadığını bildirebiliyordu](https://pubmed.ncbi.nlm.nih.gov/16812572/). [*The Alex Studies* kitabının 6. bölümünden](https://ereader.perlego.com/1/book/1812692/12) daha dar bir ölçüm sorusu çıkardık. Sinyal gelmemesi ne zaman kanıt sayılır? Artışsız bir ölçüm yalnızca o kanaldaki etkinliği gösterir. Jako’nun yokluk kavramını anladığını göstermez.

Bir ayakta artış başladıktan sonra [duyu modeli](src/ToeSequence.cs) 125 ms boyunca iki tahmini karşılaştırıyor. **A** aynı ayakta aynı parmak grubuyla başlayan örnekleri önceki yükten bağımsız değerlendiriyor. **B** artıştan önce hangi ayakların sürekli yük taşıdığını da eşleştiriyor. İkisi de yük bilgisi olan aynı tamamlanmış örnekleri kullanıyor.

Her iki yöntemde yanıt olasılığı (yanıt sayısı + 1) / (pencere sayısı + 2). Yanıt geldiğinde bir parmağın ilk grupta bulunma olasılığı (katılım sayısı + 1) / (yanıt sayısı + 2). İkisinin çarpımı o parmağın ilk grupta görülme olasılığını veriyor. Birkaç parmak aynı anda katılabilir. Artışsız tamamlanan aralık yalnızca pencere sayısını artırıyor. Ölçüm kesilirse, önceki yük bilinmiyorsa veya ilk grup yarım kalırsa örnek karşılaştırmaya girmiyor. [Panel](src/CareReading.cs) yanıt ve parmak tahminlerinin hatalarını ayrı gösteriyor.

[`-Response` ile 4.320 yapay ölçüm aralığını çıkar](tests/Measure-ToeSequence.ps1). Her turda 15 başlangıç örüntüsü ve sırası değişen dört yük durumu var. Grafik **yanıt gelme olasılığındaki** ortalama karesel hatayı gösteriyor. I’de iki ayak da yük taşırken veya ikisi de boşken yanıt geliyor. II’de yalnızca bir ayak yük taşımışsa yanıt geliyor. Düşük hata daha iyi.

![B’nin hatası 6. turda 0,020’ye iniyor ve ilişki tersine dönünce 0,766’ya çıkıyor. A yaklaşık 0,26’da kalıyor.](quiet-response.svg)

| 7–12. turlar | Yanıt A | Yanıt B | Parmak başına A | Parmak başına B |
|---|---:|---:|---:|---:|
| Her seferinde yanıt | 0,0008 | 0,0098 | 0,1926 | 0,0148 |
| Hep aynı iki yük durumunda yanıt | 0,2569 | 0,0098 | 0,0966 | 0,0086 |
| Yük ilişkisi 7. turda tersine dönüyor | 0,2569 | 0,4826 | 0,1262 | 0,1238 |

Üç dizide de parmakları 0–3 arasında numaralandırdık. Yapay veride yanıt veren parmağı, başlangıç maskesi ile yük kodu toplamının 4’e bölümünden kalanla belirledik. İlk karşılaşma dahil her tahmini örneği belleğe eklemeden önce değerlendirdik. İlişki değiştiğinde parmak başına hatalar birbirine yakın kaldığı halde B’nin yanıt gelip gelmeyeceğine ilişkin hatası çok daha yüksekti. İki tahmin de ayakları yönlendirmiyor.

## Hangi hatalar daha çok sayılmalı?

[Alex göreli büyüklük karşılaştırmasını yeni nesnelere aktarabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). [*The Alex Studies*](https://ereader.perlego.com/1/book/1812692/7) çalışmasında ilk denemeyle tekrarların ayrı ele alınmasından yararlandık. Yeni bir basınç örüntüsünü belleğe eklemeden önce tahmini değerlendiriyoruz. Parmaklara uyarlama bizim model seçimimiz.

[İki hesap](src/ToeSequence.cs) aynı üç tahmini kullanıyor. Biri ilk ayağın geçmişine, biri öteki ayağın ayna görüntüsüne, biri de parmaklar arasında öğrenilen ilişkiye dayanıyor. **A** geçmişteki tüm hataları eşit sayıyor. **B** hesabında bir hatanın etkisi aynı yönde değerlendirilen dört yeni ilk denemeden sonra yarıya iniyor. Yeni hatayı eklemeden önce eski toplamı 2⁻¹ᐟ⁴ ile çarpıyoruz. İki yöntemde de üç tahmin için exp(−2 × toplam hata) değerlerini toplamları bir olacak şekilde ölçekliyoruz. Tekrarlar ve eksik ölçümler eski hataların ağırlığını azaltmıyor. [Panelde](src/CareReading.cs) iki ortalama hata yan yana görünüyor.

[`-RecentTransfer` ile 480 karşılaştırmayı çıkar](tests/Measure-ToeSequence.ps1). Grafik her ilk denemeden **önce ayna tahmininin ağırlığını** gösteriyor. I’de aynı parmak yanıt veriyor. II’de yanıt bir parmak kayıyor. Ayna tahmininin son kez en yüksek ağırlığı aldığı deneme A’da 52, B’de 37. B değişimden önce de aynaya daha az ağırlık veriyor.

![33. denemede aynanın ağırlığı A’da yüzde 92,7 ve B’de yüzde 44,6.](recent-errors.svg)

| 33–60. denemelerde ortalama karesel hata | A | B |
|---|---:|---:|
| Hep aynı parmak | 0,0241 | 0,0175 |
| Başından beri bir parmak kayma | 0,0064 | 0,0129 |
| İlk basınç örüntüsüne göre değişen kayma | 0,1925 | 0,2042 |
| 33. denemede başlayan kayma | 0,3067 | 0,2261 |

Düşük hata daha iyi. Yakın geçmişe ağırlık vermek dört durumun ikisinde yararlı oldu. İki hesap da tutuş seçmiyor.

**Basınç azalınca ne kadar enerji harcanıyor?** [Tavuk ayak bileğinde hızlı ve yavaş uyum gösteren alıcılar kaydedildi](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pasifik papağancıkları temasta tutuşlarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [İki Avustralya papağanı türünde metabolizma ve buharlaşmayla su kaybı ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29440360/). Basınç kanalları, zaman sabitleri ve maliyetler bu modelin varsayımları. Bu türler arası karşılaştırmalar Afrika grisinin sayısal değerlerini vermiyor.

[Enerji hesabı](src/HeatWaterBalance.cs) sabit ve artan basınçla birlikte azalan basıncın sinyallerini de sayıyor. Her ayakta üç kanal aynı yerel kaynağı kullanıyor. [`-Unloading` ile alınan 1.000 gözlemde](tests/Measure-ToeSequence.ps1) her 1,25 saniyelik dizide ek kanalda 117 çıkış, 117 varış ve 45 ara nöron darbesi görüldü. Sırasıyla 1, 2 ve 0,5 birimlik bedellerle önceki 1.889,5 birime 373,5 eklendi. Bir birim 1/4096 J/kg.

Kullanılmayan yenileme hızının yarısı diğer ayağa aktarılabildiğinde eşit bölünen 1.626,125 birimlik toplam kapasite her iki yük dağılımına da yetiyor. Hesapta 2.048 kullandık. Sinyallerin toplam bedeli aynı olsa da ayakların enerjiyi geri kazanma zamanları değiştiği için kalan açık farklı.

| Sürekli yük taşıyan ayak | Kalan açık, birim | Metabolik girdi J/kg | Depolanan ısı J/kg | Net su kazanımı mg/kg |
|---|---:|---:|---:|---:|
| İlk | 569 | 3,05143 | 1,62785 | 0,06893 |
| Yanıt veren | 736,3125 | 2,99697 | 1,61423 | 0,06212 |

## Eski bir örüntünün etkisi ne kadar sürer?

[Alex göreli büyüklük karşılaştırmasını yeni nesnelere aktarabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). [*The Alex Studies* kitabının ilk bölümünden](https://ereader.perlego.com/1/book/1812692/7) ilk denemeyi ayrıca değerlendirme fikrini aldık. [Basınç modelimiz](src/ToeSequence.cs) artık sonuç ortaya çıkmadan önce [üç tahmine](#başlangıç-ayağı-ilk-kez-değiştiğinde) ne kadar ağırlık vereceğini de hesaplıyor.

**A** başlangıç ayağıyla daha önce görülen ilk yanıtları kullanıyor. **B** karşı tarafın ayna görüntüsünü alıyor. **C** hangi parmakların birbiriyle eşleştiğini öğreniyor. Üçü de eşit ağırlıkla başlıyor. Her yeni karşılaştırmadan sonra her ağırlığı exp(−2 × dört parmağın olasılık tahminlerindeki ortalama karesel hata) ile çarpıp toplamı bire getiriyoruz. Tekrarlar, geçen kare sayısı veya eksik yanıtlar ağırlıkları güncellemiyor. İki yönün geçmişi ayrı tutuluyor. [Panel](src/CareReading.cs) birleşik tahminin hatasını da gösteriyor.

[480 ilk denemeyi `-TransferWeights` ile dışa aktar](tests/Measure-ToeSequence.ps1). Grafik tek bir yönde her denemeden **önceki** ağırlıkları gösteriyor. **I** boyunca aynı parmak yanıt veriyor. **II** bölümünde yanıt veren parmak bir sıra kayıyor, dördüncüden sonra birinci geliyor.

![33. denemede eşleşme değiştiğinde aynanın ağırlığı hâlâ %92,7. Öğrenilen eşleşme 53. denemede öne geçiyor.](transfer-weight.svg)

| Denemeler | A | B | C | Birleşik |
|---|---:|---:|---:|---:|
| 1–32 | 0,210 | 0,028 | 0,067 | 0,041 |
| 33–60 | 0,192 | 0,361 | 0,261 | 0,307 |

Düşük hata daha iyi. Uzun süre doğru çıkan tahminin ağırlığı değişimden sonra yavaş azaldı. Kayma en başından beri geçerli olduğunda ise son 28 denemedeki birleşik hata 0,006 oldu. Fark önceki deneyimden kaynaklanıyor.

**Parmak yük taşımaya devam ederse ne olur?** [Önceki hesapta](#başlangıç-ayağı-ilk-kez-değiştiğinde) 500 ms sonrasında yeni sinyal maliyeti oluşmadığını varsaymıştık. [Yeni hesap](src/HeatWaterBalance.cs) ilk milisaniyeden başlıyor, iki yerel depodaki açığı bir sonraki okumaya taşıyor ve 1.250 ms boyunca sabit yükün ürettiği sinyalleri izliyor. Aynı ölçümü yeniden okumak maliyet eklemiyor. Basınç geçmişi kaybolursa yeni bir kesintisiz kayıt başlayana kadar hesap geçersiz kalıyor.

[1.000 gözlemi `-SteadyFoot` ile dışa aktar](tests/Measure-ToeSequence.ps1). Her ayak diğerinin boşta kalan yenileme gücünün yarısından yararlanabildi. 500 ile 1.250 ms arasında iki düzende de depolar aynı anda tamamen dolmadı. Her ikisinde de sinyallerin maliyeti birimi 1/4096 J/kg olan 1.889,5 birimdi. Sonunda bu enerjinin farklı miktarları yerine konmuştu.

| Önceden yük taşıyan ayak | Eksik birim | Metabolik enerji J/kg | Depolanan ısı J/kg | Net su kazancı mg/kg |
|---|---:|---:|---:|---:|
| Artışın başladığı ayak | 310,375 | 3,01404 | 1,52731 | 0,06425 |
| Yanıt veren ayak | 425,0625 | 2,97670 | 1,51798 | 0,05959 |

[Tavukların eklem almaçlarında sürekli yanıtlar ölçüldü](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pasifik papağancıkları temasta parmaklarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [İki Avustralya papağanı türünde metabolizma ve buharlaşmayla su kaybı incelendi](https://pubmed.ncbi.nlm.nih.gov/29440360/). Yapay yük, öğrenme hızı ve enerji maliyetleri model varsayımları. Bu deneylerden Afrika grisinin fizyolojik değerlerini çıkaramayız. Hesaplar hareketleri yönetmiyor.

## Başlangıç ayağı ilk kez değiştiğinde

[Alex göreli büyüklük karşılaştırmasını yeni örneklere aktarabildi](https://pubmed.ncbi.nlm.nih.gov/1935007/). [*The Alex Studies* kitabının ilk bölümünden](https://ereader.perlego.com/1/book/1812692/7) bir ölçüm fikri aldık. Yeni bir örneği öğrenmeye katmadan önce ilk tahmini değerlendirdik. Bizim görevimiz basınç dizileriyle ilgili. Alex’in gösterdiği beceri farklıydı.

[Bir ayakta basınç artınca](#basınç-artmadan-önce-ayaklar-ne-hissetti) [duyu devresi](src/ToeSequence.cs) karşı ayakta önce hangi parmakların yanıt verdiğine bakıyor. Başlangıç parmakları ve önceki yükün bu birleşimi yalnızca diğer tarafta görülmüşse yük dağılımını sağdan sola çevirip önceki yanıtları karşılaştırıyoruz. En sık katılan parmağın tek başına önde olması ve ilk yanıtların yarısından fazlasına katılması gerekiyor. Eşitlikte, geçmiş eksikken veya yanıt yarıda kaldığında karşılaştırma yapılmıyor. Yeni tarafta yalnızca ilk tamamlanmış yanıt bu hesaba giriyor.

[360 ilk denemeyi `-AcrossTransfer` ile dışa aktar](tests/Measure-ToeSequence.ps1). Her yönde 15 başlangıç grubu ve dört yük dağılımı var. Her birleşimi kaynak tarafta dört kez sunuyoruz. **A** yeni başlangıç ayağıyla daha önce görülen ilk yanıtları kullanıyor. **B** karşı taraftaki benzer durumun olasılıklarını doğrudan alıyor. **C** karşı tarafta öne çıkan parmakla hangi parmakların eşleştiğini önceki karşılaştırmalardan öğreniyor. İki yön ayrı öğreniliyor. [Panel](src/CareReading.cs) parmak başına olasılık tahmininin ortalama karesel hatasını gösteriyor. Küçük değer daha iyi.

![Her sütun 20 yeni durumun hatasını gösteriyor. Öğrenilen eşleşmenin hatası iki sabit kuralda da 0,005’e iniyor. Değişen kuralda son hata 0,204 iken yalnız tarafı kullanan tahminin hatası 0,191.](side-transfer.svg)

**I** dizisinde parmak numarası korunuyor. **II** dizisinde numara bir sıra kayıyor, dördüncüden sonra birinci geliyor. **III** dizisinde kayma her başlangıç grubuyla değişiyor. Sonuç III’te aktarımın sınırını gösteriyor. Tutarlı örneklerde işe yarayan bir bağlantı yeni bir örnekte hatayı artırabiliyor.

**Önceki yük neye mal oldu?** [Aynı iki depodan](src/HeatWaterBalance.cs) artık hem sürekli sinyalin hem de basınç artışlarının maliyetini düşüyoruz. Sürekli kanalda 250 ms boyunca 183 çıkış, 183 varış ve 70 aktarma atımı vardı. Bunların 584 birimlik maliyeti toplamı 927,5 birime çıkardı. Bir birim 1/4096 J/kg. [20 karşılaştırmayı `-LoadedReserve` ile dışa aktar](tests/Measure-ToeSequence.ps1).

| Önceden yük taşıyan ayak | İki eşit deponun gerekli toplam kapasitesi | Ek toparlanma süresi, ms | Depolanan ısının zaman integrali, J·s/kg |
|---|---:|---:|---:|
| Artışın başladığı ayak | 695,5 | 413,89 | 0,62075 |
| Yanıt veren ayak | 1.008 | 486,06 | 0,61959 |

Burada her ayak diğerinin boşta kalan yenileme gücünün yarısını kullanabiliyor. Denemedeki depoların her biri 600 birim alıyor. Sonraki 750 ms boyunca yeni sinyal maliyeti oluşmadığını varsaydık. Bir saniye sonunda iki durumda da temel metabolizma dahil harcanan enerji 2,30192 J/kg, depolanan ısı 1,05192 J/kg ve net su kazancı 0,03774 mg/kg oldu. Basınç sürseydi ek maliyet oluşurdu.

[Tavuklarda eklem almaçları farklı hızlarda uyum sağlıyor](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Pasifik papağancıkları temasta parmaklarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [İki Avustralya papağanı türünde metabolizma ve su kaybı ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29440360/). Yapay yükler, eşleşme kuralı ve enerji varsayımları Afrika grisi ölçümleriyle kalibre edilmedi. Bu hesaplar hareket komutu vermiyor.

## Basınç artmadan önce ayaklar ne hissetti?

250 ms boyunca basınç artışı kaydedilmedikten sonra bir ayakta artış başlıyor. İzleyen 125 ms içinde karşı ayakta önce hangi parmaklar yanıt veriyor? [Basınç algılayıcıları](src/PlantarAfferents.cs) artık daha önce hangi ayaklarda sürekli sinyal bulunduğunu da bildiriyor. Bunun için artıştan önceki son tamamlanmış ölçümden 75 ms geriye gidip orada biten 50 ms’lik aralığa bakıyoruz. Artışı başlatan ölçüm kendi geçmişine katılmıyor. Eksik veri sessizlik sayılmıyor.

[Tahmin devresi](src/ToeSequence.cs) tamamlanan gözlemlerden öğreniyor. Her tahminde yalnızca önceki örnekler kullanılıyor. [Panel](src/CareReading.cs) ilk yanıtı tam ölçülen ve daha önce karşılaşılan aynı durumları karşılaştırıyor. Yanıt gelmemesi sıra hakkında bilgi vermiyor.

[480 yapay örneği `-SupportContext` ile dışa aktar](tests/Measure-ToeSequence.ps1). Aynı iki parmak 20 ve 80 ms sonra yanıt veriyor. Sıraları ilk artışa ve önceden taşınan sabit yüke bağlı. Grafik 81–160. olaylar arasında her parmak için tahmin edilen olasılığın ortalama karesel hatasını gösteriyor. Küçük değer daha iyi.

![Önceki yük hesaba katıldığında sabit dizide hata 0,130’dan 0,004’e düşüyor. İlişki tersine dönünce 0,246’ya çıkıyor.](prior-pressure.svg)

**I** boyunca ilişki sabit. **II** dizisinde 80. olaydan sonra, **III** dizisinde her sekiz olayda bir tersine dönüyor. **A** ilk ayağı ve başlangıç parmaklarını biliyor. **B** önceki sürekli sinyali de kullanıyor. **C** ayrıca her dört benzer karşılaşmada eski örneklerin ağırlığını yarıya indiriyor. Bu son değişiklik II’de hatayı 0,246’dan 0,144’e düşürdü. III’te ise 0,135’ten 0,152’ye çıkardı.

[Enerji modelinde](src/HeatWaterBalance.cs) her ayak diğerinin kullanmadığı yenileme gücünün bir bölümünden yararlanabiliyor. Depolanmış enerji yerinde kalıyor. Üç artışın maliyeti 343,5 birim. Bir birim 1/4096 J/kg. Sürekli sinyal ve öğrenme maliyetleri bu hesabın dışında. İki eşit deponun toplam kapasitesi 512 birim. %75 verimle birlikte en fazla 1,5 birim/ms yenileyebiliyorlar.

| Boşta kalan gücün kullanılabilen payı | Yanıt veren ayakta en az kapasite | 250 ms sonunda eksik birim | Ek toparlanma süresi, ms |
|---|---:|---:|---:|
| %0 | 127,50 | 103,75 | 138,33 |
| %25 | 126,31 | 96,38 | 102,80 |
| %50 | 123,44 | 87,31 | 77,61 |
| %75 | 120,02 | 76,70 | 58,44 |
| %100 | 117,50 | 65,50 | 43,67 |

Gücün tamamı paylaşılınca toparlanma süresi [ortak depoyla](#önce-hangi-parmaklar-yanıt-verdi) aynı oldu. İki eşit yerel depo toplamda en az 235 birim kapasite gerektirirken tek depoya 119 birim yetti. Sonraki 150 ms için yeni sinyal maliyeti eklemedik. 400 ms sonunda tüm örneklerde temel metabolizma dahil harcanan enerji 0,91182 J/kg, depolanan ısı 0,41182 J/kg ve net su kazancı 0,01398 mg/kg oldu. Pay arttıkça depolanan ısının zaman integrali 0,08786’dan 0,08854 J·s/kg’a yükseldi.

[Pasifik papağancıkları temasta parmaklarını ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Tavuk ayak bileğindeki almaçlarda kısa ve sürekli yanıtlar kaydedildi](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Avustralya papağanlarında metabolizma ve buharlaşmayla su kaybı ölçüldü](https://pubmed.ncbi.nlm.nih.gov/29440360/). Buradaki süreler, öğrenme kuralları ve depo büyüklükleri model varsayımları. Afrika grisi için elimizde bunlara karşılık gelen ölçümler yok. Bu tahminler hareketleri yönetmiyor.

## Önce hangi parmaklar yanıt verdi?

[Önceki model](#hangi-parmaklar-yanıt-verdi) diğer ayakta 125 ms içinde hangi parmakların yanıt verdiğini öğreniyordu. [Yeni hesap](src/ToeSequence.cs) ilk yanıtı içeren basınç örneğindeki parmakları da ayırt ediyor. Ara değerler hesaplanırken sinir atımları arasında birkaç milisaniye fark oluşsa bile aynı örnekteki iki parmak birlikte ilk sayılıyor. Sessizlik, yanıtın varlığına ilişkin bilgi veriyor. Sıralama hakkında kanıt sağlamıyor. Süre dolduğunda ilk örnek hâlâ tamamlanmamışsa sıra öğrenilmiyor. [Panel](src/CareReading.cs) bu tahminin hatasını ve olay sayısını ayrı gösteriyor.

[480 olayı `-AcrossOrder` ile dışa aktar](tests/Measure-ToeSequence.ps1). Üçüncü ve dördüncü parmaklardan biri 20 ms, diğeri 80 ms sonra yanıt verdi. Önceki toplamlar ve zamanlama puanları üç dizide de aynı kaldı. Tabloda ilk yanıta katılma olasılığının dört parmak üzerinden ortalama karesel hatası yer alıyor. Her tahmin yalnızca önceki tamamlanmış gözlemleri kullanıyor. Düşük değer daha iyi.

| 81–160. olaylar | Yalnızca ilk ayak | İlk ayak ve başlangıçtaki parmaklar | Yakın geçmişe daha çok ağırlık |
|---|---:|---:|---:|
| Her başlangıç grubu için sıra sabit | 0,127 | 0,001 | 0,015 |
| Sıra 80. olaydan sonra tersine dönüyor | 0,127 | 0,248 | 0,090 |
| Sıra her dört olayda bir tersine dönüyor | 0,127 | 0,130 | 0,149 |

[Enerji hesabı](src/HeatWaterBalance.cs) artık 250 ms’lik gözlem bittikten sonraki toparlanmayı da izliyor. Üç basınç sinyalinin toplam maliyeti 343,5 birim. Bir birim 1/4096 J/kg. Kapasite 512 birim, en yüksek geri kazanım hızı milisaniyede 1,5 birim ve verim %75. Son gözlemi izleyen 150 ms boyunca yeni sinyal maliyeti olmadığını varsayıyoruz. Temel metabolizma ve buharlaşma sürüyor.

![Ortak rezerv 43,67 ms, ayrı rezervler 138,33 ms daha geçince doluyor.](foot-recovery.svg)

Dikey eksen kalan enerji açığını gösteriyor. Gölgeli alan modelin öngörüsü. 250. milisaniyede ortak rezerv A’da 65,5 birim eksik kaldı. Eşit bölünen rezervler B’de 103,75 birimlik açığın tamamı ikinci ayaktaydı. A’nın dolması **43,67 ms**, B’nin dolması **138,33 ms** daha sürdü. 400. milisaniyede iki hesapta da temel gereksinim dahil 0,91182 J/kg enerji kullanıldı, 0,41182 J/kg ısı depolandı ve 0,01398 mg/kg su kazanıldı. Depolanan ısının zaman boyunca integrali ise A’da 0,08854, B’de 0,08786 J·s/kg oldu. Hesap, her rezerv tam dolduğu anda geri kazanım hızını değiştiriyor.

[Pasifik papağancıkları temas anında parmak hareketlerini yüzeye göre ayarladı](https://pubmed.ncbi.nlm.nih.gov/31385573/). [Tavukların ayak bileği ekleminde kısa ve uzun süreli sinir yanıtları ölçüldü](https://pubmed.ncbi.nlm.nih.gov/1436491/). [Avustralya papağanlarında metabolizma ve buharlaşmayla su kaybı incelendi](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu araştırmalar farklı türleri ve dokuları kapsıyor. Buradaki öğrenme kuralı, süreler ve enerji değerleri simülasyon varsayımları. Hiçbiri hareket seçmiyor.

## Hangi parmaklar yanıt verdi?

[İki ayağın sinyallerini izleyen model](src/ToeSequence.cs) artık diğer ayaktaki her parmak için ayrı bir yanıt olasılığı hesaplıyor. 125 ms içinde birden fazla parmak yanıt verebiliyor. Her parmak bir kez sayılıyor. Süre boyunca hiç yanıt gelmezse dört parmağın da sessiz kaldığı kaydediliyor. Ölçüm kesilirse o olay sayılmıyor. [Panel](src/CareReading.cs) dört parmağın ortalama karesel tahmin hatasını gösteriyor. Her tahmin sonuç öğrenilmeden önce puanlanıyor. Puanlar hareket seçimine girmiyor.

[`-AcrossDigits` ile incelenen 480 yapay olayda](tests/Measure-ToeSequence.ps1) diğer ayak her seferinde 60 ms sonra yanıt verdi. Basıncı üçüncü ya da dördüncü parmak aldı. Yanıtın varlığı ve zamanlaması için önceki puanlar üç dizide de aynıydı. Aşağıdaki tabloda düşük değer, **hangi parmakların** yanıt verdiğinin daha iyi tahmin edildiğini gösteriyor. Her dizideki ilk dört olay geçmiş bilgisi sağlıyor.

| 81–160. olaylar | Yalnızca ilk ayak | İlk ayak ve başlangıçtaki parmaklar | Yakın geçmişe daha çok ağırlık |
|---|---:|---:|---:|
| Düzen sabit | 0,127 | 0,001 | 0,015 |
| 80. olaydan sonra tersine dönüyor | 0,127 | 0,248 | 0,090 |
| Her dört olayda bir tersine dönüyor | 0,127 | 0,130 | 0,149 |

[Enerji hesabı](src/HeatWaterBalance.cs) aynı basınç sinyallerini kullanıyor. Her ayakta 13 sinir atımı oluştu. Toplam kapasiteyi 512 birim, en yüksek geri kazanım hızını milisaniyede 1,5 birim ve verimi %75 aldık. Bu örnekte bir birim 1/4096 J/kg.

![250 ms sonunda ortak rezerv doldu. İki ayrı rezervin toplam açığı 19,25 birim kaldı.](foot-reserves.svg)

Grafik her milisaniyenin sonunda kalan enerji açığını gösteriyor. Dikey çizgiler her ayağın ilk sinir atımını işaretliyor. A’da iki ayak aynı rezervi kullanıyor. B’de kapasite ve geri kazanım hızı iki ayağa eşit bölünüyor. Bu durumda bir ayağın kullanmadığı payı diğer ayak kullanamıyor.

| 250 ms sonunda | A · Ortak | B · Ayrı |
|---|---:|---:|
| Sinyallerin maliyeti, birim | 229 | 229 |
| Temel gereksinimin üstünde sağlanan enerji, birim | 305,33 | 279,67 |
| Kalan açık, birim | 0 | 19,25 |
| Depolanan ısı, J/kg | 0,26204 | 0,26048 |
| Net su kazanımı, mg/kg | 0,00932 | 0,00853 |

İkinci ayaktaki 19,25 birimlik açığı %75 verimle kapatmak için 25,67 birim daha enerji gerekiyor. Görünürdeki tasarruf, hesabın toparlanma tamamlanmadan bitmesinden kaynaklanıyor. Her iki hesapta da temel metabolizma ve buharlaşma gövde için bir kez hesaba katıldı. Öğrenmenin enerji maliyeti dışarıda kaldı.

[Pasifik papağancıklarının farklı yüzeyleri kavrayışı](https://elifesciences.org/articles/46415) ve [iki Avustralya papağanı türünün metabolizma hızıyla buharlaşma yoluyla su kaybı](https://pubmed.ncbi.nlm.nih.gov/29440360/) araştırıldı. Bu çalışmalar Afrika grisinin ayakları arasında enerjinin nasıl paylaşıldığını göstermiyor. Buradaki iki düzen ve sayısal değerler karşılaştırma için seçilmiş varsayımlar.

## Diğer ayağın yanıt zamanı

[Önceki hesap](src/ToeSequence.cs) diğer ayaktan 125 ms içinde yanıt gelip gelmeyeceğini tahmin ediyordu. Şimdi 1. milisaniyeden 125. milisaniyeye kadar her adımda o ana dek yanıt gelme olasılığı hesaplanıyor. İlk basınç örneğinin ardından diğer ayakta basınç artışını bildiren ilk sinyal sayılıyor. Ölçüm kesilirse yarım kalan olay iptal ediliyor. Tahmin yalnızca daha önce tamamlanmış olaylara dayanıyor. [Panel](src/CareReading.cs) oturum ortalamalarını gösteriyor. Bu puanlar hareket seçimine girmiyor.

![80. olaydan sonra zamanlama hatası artıyor. Yakın geçmişi kullanan eğri, yalnızca ilk ayağı kullanan eğrinin altına daha erken iniyor.](response-time.svg)

Her nokta dört olaylık bir grubun sonunu gösteriyor. Dikey eksen 125 zaman noktasındaki olasılık tahminlerinin ortalama karesel hatası. Düşük değer daha iyi. A yalnızca ilk ayağı, B ayrıca ilk sinyali veren parmak grubunu hesaba katıyor. C aynı ayak ve parmak grubuyla tamamlanan her dört karşılaşmada eski kanıtın ağırlığını yarıya indiriyor. Her grubun ilk karşılaşması puanlanmıyor. İki gecikme yalnızca 60 zaman noktasında farklı sonuç veriyor.

| Yapay dizi | Olaylar | A | B | C |
|---|---:|---:|---:|---:|
| Düzen değişmeden önce | 5–80 | 0,131 | 0,018 | 0,029 |
| Düzen tersine döndükten sonra | 81–100 | 0,123 | 0,372 | 0,231 |
| Düzen tersine döndükten sonra | 141–160 | 0,122 | 0,140 | 0,020 |
| Düzen hep aynı | 81–160 | 0,122 | 0,001 | 0,015 |
| Her dört olayda bir tersine dönüyor | 81–160 | 0,122 | 0,125 | 0,144 |

[480 olayı `-AcrossTiming` ile dışa aktar](tests/Measure-ToeSequence.ps1). Yakın geçmişe ağırlık vermek tek değişimden sonra yarar sağladı. Düzen sürekli tersine döndüğünde hatayı artırdı. Sadece yanıtın varlığına bakan puanlar üç dizide de aynıydı.

[Ayrı enerji hesabında](src/HeatWaterBalance.cs) her 250 ms’lik aralık dolu rezervle başlıyor. Her ayakta 13 sinir atımı oluşuyor. İki ayağın toplam maliyeti 229 birim. Bir birim 1/4096 J/kg. Her milisaniyede daha önce harcanmış en çok 1,5 birim %75 verimle geri kazanılıyor. Yanıtların arası 80 ms iken gereken en küçük başlangıç rezervi **10,5 birim**. Aralık 20 ms’ye indiğinde bu değer **92 birime** çıkıyor. Her iki durumda da rezerv tamamen doldu. Buharlaşma sabitken depolanan ısı (0,26204 J/kg) ve net su kazanımı (0,00932 mg/kg) eşit çıktı. Öğrenmenin enerji maliyeti hesaba katılmadı.

[Pasifik papağancıklarının farklı yüzeylere inişi](https://elifesciences.org/articles/46415) ve [iki Avustralya papağanı türünün metabolizma hızıyla buharlaşma yoluyla su kaybı](https://pubmed.ncbi.nlm.nih.gov/29440360/) araştırıldı. Bu çalışmalar hangi büyüklükleri inceleyeceğimize ışık tutuyor. Buradaki süreler, maliyetler, geri kazanım ve öğrenme kuralları model varsayımı. Afrika grisi için bu değerleri doğrulayan bir ölçümümüz yok.

## Ayaklar arasındaki zaman ilişkisini öğrenmek

İki ayakta da 250 ms boyunca basınç artışı sinyali görülmezse [yeni tahmin hesabı](src/ToeSequence.cs) ilk etkin parmak grubunu bekliyor. O basınç örneğinde yalnız bir ayak yanıt verirse diğerinin sonraki 125 ms içinde yanıt verme olasılığını hesaplıyor. Bunun için [iki toparlanma modelinden](#bir-milisaniye-arayla) ayrı tutulan basınç artışı kanalının doğrudan ara nöron atımlarını kullanıyor.

Her grubun ilk gözlemi kanıt sağlıyor. İkinci gözlemden itibaren tahmin, **sonuç öğrenilmeden önce** puanlanıyor. Tekrarlanan atımlar bir kez sayılıyor. Erken yanıt gelse bile veri kesilirse tamamlanmamış gözlem iptal ediliyor. İlk basınç örneğinde iki ayak birlikte yanıt verirse başlangıç tek bir ayağa yüklenmiyor. Yavaş örnekleme bu yüzden daha fazla olayı değerlendirme dışında bırakabilir. [Panel](src/CareReading.cs) oturumdaki hataları ve olay sayılarını gösteriyor. Tahminler hareket seçimine girmiyor.

![80. olaydan sonra düzen tersine dönüyor. Yakın geçmişe dayalı tahmin, tüm grup geçmişini kullanan tahminden daha çabuk uyum sağlıyor.](opposite-foot.svg)

Yatay eksen her dört olayın sonuncusunu gösteriyor. Dikey eksende ortalama karesel olasılık hatası var. Düşük değer daha iyi. A yalnızca ilk ayağı, B ayrıca ilk parmak grubunu kullanıyor. C aynı ayak ve grupta tamamlanan her dört karşılaşmada eski kanıtın ağırlığını yarıya indiriyor.

| Yapay dizi | Olaylar | A | B | C |
|---|---:|---:|---:|---:|
| Düzen değişmeden önce | 5–80 | 0,266 | 0,018 | 0,029 |
| Tersine döndükten sonra | 81–100 | 0,255 | 0,774 | 0,465 |
| Tersine döndükten sonra | 141–160 | 0,253 | 0,291 | 0,026 |
| Düzen hep aynı | 81–160 | 0,254 | 0,001 | 0,015 |
| Her dört olayda bir değişiyor | 81–160 | 0,254 | 0,258 | 0,284 |

[480 olayı `-AcrossFeet` ile incele](tests/Measure-ToeSequence.ps1). Her dizinin ilk dört puanı boş. Bir parmağın üç yastığına basınç uygulandığında 36 sinyal çıktı, 36 sinyal ulaştı ve ara nöron 13 atım üretti. Diğer ayağa 60 ms sonra gelen ikinci basınç [sinyal maliyetini](src/HeatWaterBalance.cs) 114,5 birimden 229’a çıkardı. Buharlaşmayı sabit tutunca aynı 250 ms içinde depolanan ısı 0,21545’ten 0,24341 J/kg’a, net su kazanımı 0,00349’dan 0,00699 mg/kg’a yükseldi. Öğrenmenin kendi maliyeti bu hesaba dahil değil.

[Pasifik papağancıklarının temas sonrasında parmaklarını ve pençelerini tüneğe göre ayarladığı gözlendi](https://elifesciences.org/articles/46415). [Avustralya’daki iki papağan türünde ısı ve su dengesi incelendi](https://pubmed.ncbi.nlm.nih.gov/29440360/). Bu çalışmalar Afrika grisinde bu zaman aralıklarını, maliyetleri veya ayaklar arasındaki öğrenme kuralını doğrulamıyor. Sayılar model varsayımlarından ve yapay girdilerden geliyor.

## Bir milisaniye arayla

[Ortak milisaniye sayısı](#her-ayakta-aynı-sayıda-atım) hem bir milisaniye arayla gelen hem de birbirinden çok uzak atımlar için sıfır olabiliyor. [Ayak paneli](src/CareReading.cs) artık son 250 ms’deki atımların zamanlarını da karşılaştırıyor.

![Her ayakta dört atım var. Hiçbiri aynı anda değil. Zaman benzerliği 99 ms kaydırmada 0,387, 127 ms kaydırmada 0,925.](foot-traces.svg)

Noktalar atımları gösteriyor. Yeşil çizgi sol ayağa, turuncu kesikli çizgi sağ ayağa ait. 128 ms’lik basınç döngüsünü 127 ms kaydırınca bu örnekte sağ ayak atımları bir milisaniye öne geçiyor. **S** zamanla sönen izleri karşılaştırıyor. Aralıktaki her atımın sönümü sonuna kadar hesaba katılıyor. Bir taraf sessizse S gösterilmiyor.

[Van Rossum’un atımlar arası uzaklık hesabından](https://pubmed.ncbi.nlm.nih.gov/11255567/) ve [Schreiber ile çalışma arkadaşlarının zamanlama ölçümünden](https://pubmed.ncbi.nlm.nih.gov/20740049/) yararlandık. Sol ve sağ atımların her eşleşmesi için exp(−|Δt|/12 ms) değerlerini topluyoruz. Sonucu, her ayağın kendi içindeki toplamların geometrik ortalamasına bölüyoruz. Atımın kendisiyle eşleşmesi de bu toplamlara dahil. 12 ms bir varsayım. Atım sıklığı S’yi etkiliyor. Benzerlik iki taraf arasında sinirsel bağlantı bulunduğunu kanıtlamıyor.

| Sağdaki gecikme, sabit toparlanma | S | En az gereken rezerv, model birimi | Depolanan ısı, J/kg | Net su, mg/kg |
|---|---:|---:|---:|---:|
| 0 ms | 1,000 | 23,34 | 0,890310 | +0,040470 |
| 99 ms | 0,387 | 17,99 | 0,893730 | +0,041182 |
| 127 ms | 0,925 | 21,84 | 0,890677 | +0,040531 |

[480 satırı `-FootTrace` ile incele](tests/Measure-Release.ps1). İki toparlanma modelinde 432 satırda her iki ayakta da atım vardı. Hiçbir atımın aynı ana denk gelmediği 325 satırın dokuzunda benzerlik en az 0,9’du. Her sonucu atım çiftlerini ayrı ayrı toplayarak doğruladık.

[Enerji hesabı](src/HeatWaterBalance.cs) 750 ms’nin tamamını kapsıyor. Daha önce harcanan rezervi yüzde 75 verimle milisaniyede en fazla 1,5 birim yenileyebiliyoruz. Buharlaşmayı sabit tuttuk. [İki Avustralya papağanı türünün ısı ve su ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) karşılaştırma sağlıyor. Bu simülasyon değerlerini Afrika grisinin ayağında doğrulayacak ölçümümüz yok.

## Her ayakta aynı sayıda atım

[Önceki basınç karşılaştırmasında](#aynı-toplam-yük-altında-iki-parmak-yastığı) iki ayak aynı sinyalleri alıyordu. Bu kez her ayaktaki iki parmak yastığına uygulanan basıncı birlikte artırıp azalttık. Yalnız sağ ayaktaki basıncın zamanını kaydırdık. [Ayak paneli](src/CareReading.cs) bir milisaniyeyi ortak saymak için her iki tarafta da en az bir ara nöronun atım üretmesini arıyor. Tek ayakta birden çok atım olması yetmiyor.

![Her ayakta A modelinde dört, B modelinde on dört atım var. Gecikme sıfırken hepsi aynı anda, 99 ms olduğunda hepsi ayrı zamanlarda.](foot-overlap.svg)

Üstteki yeşil noktalar sol ayağı, alttaki turuncu noktalar sağ ayağı gösteriyor. Dikey çizgiler aynı ana denk gelen atımları birleştiriyor. Sağ sütunda ortak milisaniye sayısı var. A sabit, B etkinliğe bağlı toparlanmayı ayrı ayrı hesaplıyor. Grafik 128 ms’lik döngülerle geçen 750 ms’nin son 250 ms’sini gösteriyor.

| Sağ ayak gecikmesi, B modeli | Atım görülen ms | Ortak ms | Bir ms’de en yüksek maliyet | Depolanan ısı, J/kg | Net su, mg/kg |
|---|---:|---:|---:|---:|---:|
| 0 ms | 14 | 14 | 9,564 | 0,275494 | +0,010999 |
| 99 ms | 28 | 0 | 8,996 | 0,275501 | +0,011000 |

İki durumda da 108 sinyal çıktı, 112 sinyal ulaştı. İlk ve son ara nöron atımları 13. ve 250. milisaniyedeydi. En yüksek anlık maliyet azalırken toplam harcama biraz arttı. Salım ağırlıkları da değişti. Her milisaniyede ve tüm aralıkta [aynı varsayımsal maliyetleri](src/HeatWaterBalance.cs) model birimleriyle kullandık.

[240 diziyi `-FootPhase` ile incele](tests/Measure-Release.ps1). Döngü süresi, basınç toplamı ve giriş sayıları eşleşen 49 çiftin 29’unda iki modeldeki toplam atım sayıları da eşleşti. Bu 29 çiftin 16’sında en az bir modelde ortak milisaniye sayısı farklıydı. [Sevda papağanlarında kavrama kuvveti](https://pubmed.ncbi.nlm.nih.gov/36106504/) ve [iki Avustralya papağanı türünde ısı ve su alışverişi](https://pubmed.ncbi.nlm.nih.gov/29440360/) ölçüldü. Bu çalışmalar Afrika grisinin ayak sinirleri için buradaki sayısal değerleri vermiyor.

## Aynı toplam yük altında iki parmak yastığı

Her ayakta iki parmak yastığından birine gelen basıncın zamanını kaydırdık. İki basınç da 0,1 ile 0,9 arasında üçgen dalga biçiminde değişti. 750 ms süren hesabın son 250 ms’sinde aşağıdaki iki örneğin de basınç toplamı 499,4 oldu. 112 sinyal çıktı, 116 sinyal ulaştı. Gelenler arasında ölçüm aralığından önce yola çıkanlar da olabiliyor.

![5 ve 30 ms kaydırmada A modeli sırasıyla 8 ve 0, B modeli 30 ve 32 atım üretti.](pad-timing.svg)

Düz ve kesikli çizgiler 64 ms aralıkla tekrarlanan iki basıncı gösteriyor. Üst üste iki nokta, sol ve sağ ayaktaki ara nöronların aynı anda ürettiği atımlar. Σ iki ayağın toplamı. A’da toparlanma sabit, B’de etkinliğe bağlı. İki model ayrı hesaplanıyor.

| Gecikme ve model | Atım | Atım olan ms sayısı | İlk ve son atım, ms | Taban üstü enerji, model birimi | Depolanan ısı, J/kg | Net su, mg/kg |
|---|---:|---:|---:|---:|---:|---:|
| 5 ms A | 8 | 4 | 3–197 | 357,212 | 0,274710 | +0,010901 |
| 30 ms A | 0 | 0 | — | 353,212 | 0,273733 | +0,010779 |
| 5 ms B | 30 | 15 | 9–245 | 373,888 | 0,278781 | +0,011410 |
| 30 ms B | 32 | 16 | 4–244 | 374,888 | 0,279025 | +0,011441 |

[240 basınç dizisini `-PressurePhase` ile incele](tests/Measure-Release.ps1). 16, 32, 64 ve 128 ms’lik döngülerde her milisaniyede bir ölçüm aldık. Döngü süresi, basınç toplamı, çıkan ve ulaşan sinyal sayıları eşit olan 49 çift bulduk. Bu çiftlerden 39’unda en az bir modelin atım sayısı değişti. [Enerji hesabında](src/HeatWaterBalance.cs) buharlaşmayı sabit tuttuk. Sinyal çıkışına 1, varışına 2, her salım birimine 0,25 ve her ara nöron atımına 0,5 birim maliyet verdik.

[Salt okunur ayak paneli](src/CareReading.cs) iki ayaktaki atımları ve atım görülen ayrı milisaniyeleri sayıyor. İlk ve son atımın zamanı en yakın 250 ms’lik aralıkta 1’den 250’ye kadar gösteriliyor. “Atım yok” ölçüm yapıldığı ve atım görülmediği anlamına geliyor. Güncel ölçüm yoksa zaman bilgisi gösterilmiyor.

[Ördek gagasındaki sinir kayıtları](https://pubmed.ncbi.nlm.nih.gov/36607222/) ile [iki Avustralya papağanı türünün ısı ve su ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) karşılaştırma sağlıyor. Bu çalışmalar Afrika grisinin ayakları için bu sayısal değerleri vermiyor.

## Bir milisaniye farkla iki ayrı sonuç

Dört sanal parmak yastığı toplam 100 atım gönderdi. Her ayakta etkin iki yastığın sinyalleri bir ara nöronda birleşti. Girdiler 16 milisaniyede bir tekrarlandı. Her ayaktaki ikinci atım dizisini zaman içinde kaydırdık. Atım sayısı ve toplam salım ağırlığı aynı kaldı.

![5 ve 6 milisaniyelik kaymalarda ara nöronlar 12 ve 4 atım üretti. Son atımlar 396 ve 55 milisaniyede gerçekleşti.](relay-phase.svg)

**Δt** kayma süresi. Çubuklar iki ara nöronun toplam atım sayısını gösteriyor. İçi boş ve dolu daireler ilk ve son atımın zamanlarını belirtiyor. Aralarındaki çizgi sessiz aralıkları da kapsıyor. Grafikte etkinliğe bağlı toparlanma modelini kullandık.

| Kayma | Atım sayısı | Son atım | Temel düzeyin üzerinde enerji, model birimi | Depolanan ısı, J/kg | Net su, mg/kg |
|---|---:|---:|---:|---:|---:|
| 0 ms | 18 | 360 ms | 324,84 | 0,64181 | +0,009913 |
| 5 ms | 12 | 396 ms | 321,84 | 0,64107 | +0,009822 |
| 6 ms | 4 | 55 ms | 317,84 | 0,64010 | +0,009700 |
| 15 ms | 18 | 375 ms | 324,84 | 0,64181 | +0,009913 |

[`-DigitPhase` ile 1.620 örneği incele](tests/Measure-Release.ps1). Kayma, yanıtı artırabildiği gibi azaltabildi. 36 farklı tekrar süresinin sabit toparlanmada 10’unda, etkinliğe bağlı toparlanmada 17’sinde atım sayısı değişti. Kaydırılan dizilerin son atımı da hesaba girdi. [Yeni hesap](src/HeatWaterBalance.cs) zamanı ve enerjiyi aynı sinyaller üzerinden ölçüyor. Sessiz nörona ilk veya son atım zamanı yazılmıyor. Rezerv yetmezse toplam bildirilmiyor.

[Sıçanların somatik duyu korteksindeki deneyler](https://pubmed.ncbi.nlm.nih.gov/16778049/) eşzamanlı girdilerin birleşik etkisini inceledi. [İki Avustralya papağanı türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) yüksek sıcaklıkta metabolik ısı ve buharlaşma birlikte ölçüldü. Burada buharlaşmayı sabit tuttuk ve [önceki maliyet varsayımlarını](#sinyaller-nerede-buluşuyor) kullandık. 5 ile 6 milisaniye arasındaki keskin fark, modeldeki eşiklere ve zaman adımlarına bağlı. Afrika grilerinin ayaklarında buna karşılık gelen bir ölçümümüz yok.

## Sinyaller nerede buluşuyor?

Özdeş duyusal girdiler farklı miktarlarda enerji harcatabilir mi? İki ayakta ikişer tane olmak üzere dört sanal parmak yastığına aynı atımları verdik. Her ayakta iki yastığın sinyalleri ya aynı ara nöronda birleşti ya da ayrı parmaklara dağıldı. [Ayrı hesapta](src/PlantarAfferents.cs) nöronun zar gerilimini, yeniden ateşlenebilmesi için kalan süreyi ve önceki sinyallerden kalan etkiyi koruduk. Son etki, yeni atım gelmediğinde de sürebiliyor.

![6 ms aralıklı 268 giriş atımı sabit toparlanmada 20 veya 4, etkinliğe bağlı toparlanmada 68 veya 4 ara nöron atımı üretti. Son iki atım 407 ms’de oluştu.](digit-relay.svg)

Her nokta bir atım. Üst sıra girişi gösteriyor. **A** sabit, **B** etkinliğe bağlı toparlanmayı temsil ediyor. **1** her ayaktaki iki yastığın aynı ara nörona, **2** ayrı nöronlara bağlandığı düzen. B1’de son sinyaller 400 milisaniyede ulaştı, ara nöronlar 407 milisaniyede yeniden ateşlendi.

| 6 ms aralıkta | Ara nöron atımı | Temel düzeyin üzerinde enerji, model birimi | Depolanan ısı, J/kg | Net su, mg/kg |
|---|---:|---:|---:|---:|
| A1 | 20 | 832,42 | 0,76573 | +0,025403 |
| A2 | 4 | 824,42 | 0,76377 | +0,025159 |
| B1 | 68 | 869,90 | 0,77488 | +0,026547 |
| B2 | 4 | 837,90 | 0,76706 | +0,025571 |

[`-DigitCost` ile 144 örneği incele](tests/Measure-Release.ps1). Aynı nöronda birleşme, 36 farklı atım aralığının A’da 20’sinde, B’de 21’inde atım sayısını artırdı. Diğer karşılaştırmalarda sayılar eşitti. Etkin nöronların kopyalarını kesintisiz yapay basınçla da karşılaştırdık. 980 ayrı milisaniyede enerji, ısı ve su değerleri aynı çıktı.

[Kedilerdeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/23409195/) birkaç dokunma girdisinin bir ara nöronun yanıtında baskın olabildiğini gösteriyor. [İki Avustralya papağanı türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcak ortamda metabolizma ve buharlaşmayla soğuma ölçüldü. Bu çalışmalardan Afrika grilerinin parmak bağlantılarını veya enerji maliyetlerini çıkaramayız. [Enerji hesabında](src/HeatWaterBalance.cs) her ara nöron atımı için 0,5 birim ve anında enerji sağlandığını varsaydık. Denge hesabı 250 milisaniye sessizliği ve 500 milisaniye karşılaştırmayı kapsıyor. Buharlaşma sabit olduğundan su farkı modeldeki metabolik üretimden geliyor.

## Daha güçlü bir yanıtın maliyeti

[Önceki karşılaştırmada](#tek-rezerv-ve-iki-atım-dizisi) her atıma ve varışına bir maliyet vermiştik. Sinir ucundan salınan miktarın da enerji maliyeti olursa ne değişir?

[Yeni hesap](src/HeatWaterBalance.cs) her [sinir ucunun ayrı bir kopyasını](src/PlantarAfferents.cs) kullanıyor. Yoldaki atımlar ve duyusal hücrenin yeniden ateşlenebilmesi için kalan süre de kopyalanıyor. Atım ulaştığında her birim salım ağırlığı için 0,25 göreli birim ekliyoruz. Tek başına atım sayısı hangi ucun etkinleştiğini göstermiyor. Kopyaların, kesintisiz yapay bir basınç kaydının sonraki 70 milisaniyesini asıl sinyalleri değiştirmeden yeniden ürettiğini doğruladık.

500 milisaniyelik iki atım dizisini 2 ile 100 milisaniye arasında değişen aralarla karşılaştırdık. Tabloda gereken rezervi 150 birim içinde tutan en kısa ara ile ikinci dizi başlarken rezervi tamamen doldurmuş olan en kısa ara görülüyor.

| Toparlanma modeli | Ayaklar arası fark | En yüksek ihtiyaç 150 veya altında | İkinci başlangıçta rezerv dolu |
|---|---:|---:|---:|
| Sabit | 0 ms | 80 ms | 94 ms |
| Sabit | 1 ms | 74 ms | 90 ms |
| Etkinliğe bağlı | 0 ms | 99 ms | 100 ms’ye kadar hiçbiri |
| Etkinliğe bağlı | 1 ms | 93 ms | 99 ms |

Eşzamanlı sinyallerde ve etkinliğe bağlı toparlanmada, arayı 2’den 100 milisaniyeye çıkarmak en yüksek ihtiyacı 294,57’den 148,59 birime düşürdü. Ara uzadığında ikinci dizinin yanıtı güçlendi. Bu yüzden temel ihtiyacın üzerindeki toplam enerji girişi 2.398,10’dan 2.398,67 birime **yükseldi**. 1,5 saniye sonunda depolanan ısı 1,71047’den 1,71061 J/kg’a, net su +0,073184’ten +0,073202 mg/kg’a çıktı.

[`-WeightedBurst` ile 396 örneği incele](tests/Measure-Release.ps1). Hesapta 300 birimlik rezerv kullandık. 150 birimi karşılaştırma için seçtik. Ayaklar arasındaki zaman farkı kayıt aralığına giren atım sayısını değiştiriyor.

[Sıçanlarda belirli bir sinaps üzerinde yapılan deneyler](https://pubmed.ncbi.nlm.nih.gov/9698309/) yakın geçmişteki etkinlikle toparlanma arasında ilişki gösteriyor. [Sinir ucundaki ATP ölçümleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) sinaptik kesecik döngüsünün enerji ihtiyacına katkısını ortaya koyuyor. [Avustralya’daki iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) ısı ve buharlaşmayla soğuma birlikte incelendi. Buradaki süreler ve dönüşüm katsayıları model varsayımları. Afrika grilerinin yorgunluğunu ölçmüyorlar.

## Tek rezerv ve iki atım dizisi

İki duyusal atım dizisi arasında ne kadar ara olursa aynı enerji rezervi ikisini de karşılayabilir? Her ayakta iki etkin temas noktasından gelen 500 milisaniyelik atım dizisini tekrarladık. [Hesap](src/HeatWaterBalance.cs) yoldaki atımları, henüz tamamlanmamış harcamaları ve kalan enerji açığını ikinci diziye taşıdı.

![Eşzamanlı sinyallerde 76 milisaniye arayla gereken kapasite 113 birime iniyor. İki iletim ağırlığı da artmaya devam ediyor.](burst-gap.svg)

Eşzamanlı sinyallerde **A** gereken en yüksek rezervi göreli birimle gösteriyor. **B** ve **C** sağ ayaktaki bir sinir ucunda ikinci dizinin ilk iletim ağırlıkları. B’de toparlanma hızı sabit, C’de geçmiş etkinliğe bağlı. Yatay eksen iki dizi arasındaki süreyi gösteriyor. İki ağırlığı ayrı karşılaştırdık. Enerji hesabını bu ağırlıklar belirlemiyor.

75 milisaniye arayla en yüksek ihtiyaç 114,5 birime çıktı. Ara 76 milisaniyeye uzadığında ikinci dizi başlarken beş birim eksik olmasına rağmen 113 birim yetti. Yeni dizinin ilk atımı üçüncü milisaniyede geldi. 80 milisaniyelik arada enerji rezervi tam doluydu. Buna rağmen başlangıçta 1 olan iki iletim ağırlığı 0,717 ve 0,886 düzeyindeydi.

| Ayaklar arasındaki fark | 113 birimin yettiği en kısa ara | 1,18 sn’de depolanan ısı (J/kg) | 1,18 sn’de net su (mg/kg) |
|---|---:|---:|---:|
| 0 ms | 76 ms | 1,44750 | +0,07031 |
| 1 ms | 71 ms | 1,44359 | +0,06982 |

[`-BurstGap` ile 198 örneği incele](tests/Measure-Release.ps1). Modelde bir hücre atımdan sonra dört adım boyunca yeniden ateşlenemediği için araları 2 ile 100 milisaniye arasında tuttuk. 113 birimin yetmediği örnekleri de sonuna kadar hesaplamak için ayrı bir 300 birimlik rezerv kullandık. Zaman kayması bazı atımları sürenin dışına taşıdığından iki satırdaki toplam atım sayısı farklı.

[Sıçan sinapslarında yapılan deneylerde](https://pubmed.ncbi.nlm.nih.gov/9698309/) yakın geçmişteki etkinlik toparlanmayı hızlandırabildi. [Avustralya’daki iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) metabolik ısı ve buharlaşmayla soğuma birlikte ölçüldü. Buradaki kapasiteler, süreler ve enerji dönüşümleri sayısal varsayımlar. Bu karşılaştırmadan bir Afrika grisinin ne kadar dinlenmesi gerektiği çıkarılamaz.

## Son atımdan sonra

Modelde ayak duyusundan 500. milisaniyeden sonra yeni atım gelmediğini varsayalım. Aşağıdaki örnekte her ayakta bir etkin temas noktası var. 502. milisaniyede enerji rezervi dolu, ancak iki atım hâlâ yolda. İkisi de 503. milisaniyede ulaşıyor. 506. milisaniyede hem bekleyen harcama hem de yerine konacak enerji sıfıra iniyor.

![502. milisaniyede rezerv dolu, dört birim harcama bekliyor. 503. milisaniyede iki birim harcanmış durumda.](in-transit.svg)

**A** daha önce gönderilmiş sinyallerin ilerideki maliyetini, **B** harcanmış ve henüz yerine konmamış enerjiyi gösteriyor. İkisi aynı göreli birimi kullanıyor. Bu kaynaktan derlenen sürümde, paneldeki [ayak teması satırının](src/CareWindow.cs#L200-L201) üzerine gelince yoldaki atım sayısı ve bunları içeren [bekleyen toplam maliyet](src/CareReading.cs) görünüyor. [Ayrı hesap](src/HeatWaterBalance.cs) yeni atım üretilmediğini varsayıyor. Ölçümün kesilmesi bu varsayımı doğrulamaz.

Dört örüntünün her birinde yeni atım üretiminin 494 ile 500. milisaniyeler arasında yedi farklı anda son bulduğunu varsaydık. Tabloda sonuncusunu gösteriyoruz. Tüm hesaplar sıfırıncı milisaniyede başlıyor. Bir göreli birim 1/4096 J/kg değerine karşılık geliyor. Model her milisaniyede temel ihtiyacın üstünde en fazla iki birimi önceki harcamayı %75 verimle karşılamak için kullanabiliyor.

| Her ayakta etkin temas noktası | Zaman farkı | Son dolum | 580 ms’de depolanan ısı (J/kg) | 580 ms’de net su (mg/kg) |
|---|---:|---:|---:|---:|
| 1 | 0 ms | 506 ms | 0,57563 | +0,01758 |
| 1 | 1 ms | 506 ms | 0,57465 | +0,01746 |
| 2 | 0 ms | 580 ms | 0,71625 | +0,03516 |
| 2 | 1 ms | 576 ms | 0,71430 | +0,03491 |

İki ayakta ikişer nokta eşzamanlı çalıştığında gereken en yüksek rezerv, son atım gönderildikten **sonra** 112,5 birimden 113’e çıktı. Tek ayağı 1 milisaniye kaydırmak o ayaktaki her etkin noktanın bir atımını sürenin dışına taşıdı. Böylece iki örnekteki toplam iş de değişti. [`-InFlight` ile 28 senaryodaki 2.548 ölçümü incele](tests/Measure-Release.ps1).

[Sinir uçlarında yapılan ATP ölçümleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC3955179/) etkinlik ile yerel enerji üretimi arasında ilişki gösteriyor. [Avustralya’daki iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) metabolik ısı ve buharlaşmayla soğuma birlikte ölçüldü. Buradaki 3 milisaniyelik iletim süresi, maliyetler, yenilenme hızı ve ısı ile suya dönüşüm katsayıları sayısal varsayımlar. Bu değerler bir Afrika grisinin ne kadar sürede toparlandığını göstermiyor.

## Enerjiyi yenilemek ne kadar sürüyor?

[Ayak basıncı modelinde](src/PlantarAfferents.cs) bir ayaktan gelen sinyalleri 1 milisaniye kaydırınca gereken en yüksek rezerv 3 birimden 2,5 birime düştü. Buna karşılık, sonunda hâlâ enerji açığı kalan en uzun ardışık ölçüm dizisi 3 milisaniyeden 6 milisaniyeye çıktı. [İzleme paneli](src/CareReading.cs) son 250 milisaniyedeki bu süreyi gösteriyor.

Modelde her milisaniyede temel ihtiyacın üstünde iki birim enerji var. Bunun %75’i önceki harcamayı karşılayabiliyor. Yeni maliyetler önce rezervden düşülüyor. Bu yüzden ölçümün başında rezervin ne durumda olduğu önemli. Aşağıda her ayakta iki etkin temas noktasıyla 500. milisaniyede biten son 250 milisaniyeyi inceliyoruz.

| Sinyaller | Başlangıç açığı | En yüksek ihtiyaç | Başlangıçta rezerv dolu sayılsaydı | Depolanan ısı (J/kg) | Net su (mg/kg) |
|---|---:|---:|---:|---:|---:|
| Eşzamanlı | 54 | 112,5 | 60 | 0,32349 | +0,01526 |
| 1 ms arayla | 54 | 110,5 | 58 | 0,32300 | +0,01526 |

[Kesintisiz hesapta](src/HeatWaterBalance.cs) rezervin kapasitesi 300 birim, her birim 1/4096 J/kg. İki örnekte de metabolik enerji girişi aynıydı. Rezervdeki değişim iki birim farklıydı. Depolanan ısıdaki fark buradan geliyor.

[`-Supply` ile 1.004 kayar aralığı incele](tests/Measure-Release.ps1). Her ayakta tek temas noktası varken hesabı her seferinde dolu rezervle başlatmak, 502 aralığın 394’ünde yenilenen miktarı değiştirdi. İki temas noktasında ise 502 aralığın tümünde en yüksek ihtiyacı düşük gösterdi. Bu karşılaştırmada temas noktası sayısı ikiye katlanırken enerji sağlama hızı sabit kaldı.

[Sinir uçları dinlenirken de enerji harcıyor](https://pubmed.ncbi.nlm.nih.gov/34860552/). [Avustralya’daki iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) metabolizma ve buharlaşma birlikte ölçüldü. Buradaki maliyet ve yenilenme hızları sayısal varsayımlar. Hesaplanan açık tek başına yorgunluk göstergesi olamaz ve Jako’nun davranışını değiştirmiyor.

## Çeyrek saniyenin başında

[Ayak duyusu paneli](src/CareReading.cs) son 250 milisaniye için modellenen enerji ihtiyacını gösteriyor. Bu sürenin hemen öncesinde ulaşan bir sinyalin maliyeti sonraki ölçüme taşınabiliyor. Her gönderim bir birim. Her varışın iki birimlik maliyeti üç milisaniyeye yayılıyor. [Duyu devresi](src/PlantarAfferents.cs), panel açılmasa bile önceki iki milisaniyeden kalan payı koruyor.

| Ölçümün sonu | Yeni olayların maliyeti | Önceden devreden | Sonraya kalan | Bu aralıkta harcanan |
|---|---:|---:|---:|---:|
| 500 ms | 216 | 0 | 0 | 216 |
| 501 ms | 212 | 2 | 0 | 214 |
| 502 ms | 212 | 1 | 0 | 213 |
| 503 ms | 216 | 0 | 2 | 214 |

Tabloda iki temas noktasından eşzamanlı gelen sinyaller var. İki zamanlama örüntüsünü birlikte incelediğimizde [502 kayar aralığın](tests/Measure-Release.ps1) 324’ünde harcama yeni olayların maliyetinden farklı çıktı. Verileri `-RollingDemand` seçeneğiyle üretebilirsin.

**Isı ve su.** [Çevrimdışı hesap](src/HeatWaterBalance.cs) kesintisiz tutulan dengede iki okumanın farkını alıyor. Aralığın başında rezervin bir kısmı zaten harcanmış olabiliyor. 500. milisaniyede biten aralıkta her iki örüntüde de net su kazanımı 0,008708 mg/kg oldu. Depolanan ısı eşzamanlı sinyallerde 0,257650 J/kg, aralarında 1 milisaniye olanlarda 0,257406 J/kg arttı. İlk örüntü rezervden bir birim daha fazla çekti.

Paneldeki birimler göreli. Çevrimdışı örnekte bir birim 1/4096 J/kg kabul edildi. [Sinir uçlarında ATP ölçümleri](https://pubmed.ncbi.nlm.nih.gov/24529383/) ile [Avustralya’daki iki papağan türünde ısı ve su ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklere ait. Bir Afrika grisinin ayağı için ölçülmüş bir dönüşüm katsayımız yok.

## Duyu sinyali ne zaman enerji harcıyor?

Bir sinyal modeldeki sinir ucuna ulaştı. Enerji harcaması birkaç milisaniyeye yayılırsa ne değişir? [Ayrı yürütülen enerji hesabında](src/HeatWaterBalance.cs) maliyetin yarısını sinyalin ulaştığı anda, kalan iki çeyreği de izleyen iki milisaniyede hesaba katabiliyoruz. Önceki hesap maliyetin tamamını ilk anda işliyor. İkisinde de üretilen ve ulaşan sinyallerle toplam maliyet aynı.

[Sinir uçlarında yapılan ATP ölçümleri](https://www.sciencedirect.com/science/article/pii/S0092867414000130) sinirsel etkinlikle enerji ihtiyacı arasındaki bağı gösteriyor. [Avustralya’daki iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin metabolizması ve buharlaşmayla soğuması incelendi. Bu çalışmalar bir Afrika grisinde sinyal başına maliyeti veya buradaki zaman dağılımını vermiyor. Oranları zamanlamanın etkisini ayırmak için seçtik.

| İki temas noktası için gereken en az rezerv | Eşzamanlı | Bir ayak 1 ms geç |
|---|---:|---:|
| Anlık maliyet | 4 | 4 |
| Üç milisaniyeye yayılan maliyet | 3 | 2,5 |

Bir birim 1/4096 J/kg. Dört örnekte de 250 milisaniyede sinyallere 212 birim harcandı. Rezerv %75 verimle dolduğu için temel düzeyin üzerinde 282⅔ birim metabolik enerji gerekti. Her birinde depolanan ısı 0,25651 J/kg, net su kazanımı 0,00863 mg/kg oldu.

251. milisaniyede birlikte ulaşan iki sinyalin maliyeti dört birim. Zamana yayılan hesapta iki birim harcandı, iki birim henüz harcanmayı bekliyor. Bekleyen kısım henüz ısı veya metabolik su üretmiyor. Ölçüm geçmişi kesildiğinde denge belirsiz kalıyor. [`-ArrivalCost` ile 1.004 okumayı incele](tests/Measure-Release.ps1).

## Her iki ayaktan aynı anda gelen sinyaller

[Panelin ayak bölümü](src/CareReading.cs) sürekli bası kanalında simülasyondaki sinapslara ulaşan atımları sayıyor. Önce iki ayağın her milisaniyedeki varışlarını topluyor, ardından en yüksek sayıyı buluyor. Bu sayıyı son 250 ms’de milisaniye başına düşen ortalama varış sayısına bölüyor. Atım yoksa oran hesaplanmıyor. Ölçüm eksikse değer gösterilmiyor.

![Daire ve kareler iki ayaktan gelen sinyalleri gösteriyor. Aynı 70 varışın zamanlamasına göre bir milisaniyede en çok iki veya bir atım oluyor.](arrival-peaks.svg)

Şekilde ilk 35 ms görünüyor. Çubuklar iki ayağın toplamını, sağdaki oranlar çeyrek saniyenin tamamını gösteriyor. Üstte iki ayağın birer yastığında başlangıç yükü 0,8. Altta bir yastıkta yük 0,6’dan başlayıp 5 ms sonra 0,8’e ulaşıyor. Ondan gelen ilk sinyal altıncı milisaniyeden yedinciye kayıyor. [Duyu modelinde](src/PlantarAfferents.cs) iki durumda da ayak başına 35 varış görülüyor.

**En yoğun andaki sayı iki katına çıkınca gereken enerji de iki katına çıkıyor mu?** Bu örnekte iki diziye de dört birimlik depo yetiyor. Bir birimi 1/4096 J/kg kabul ettik. Gönderim bir birim, varış iki birim harcıyor. Temel tüketimin üzerinde her milisaniyede en çok iki birim dolum enerjisi var. %75 verimde iki dizinin sonunda da 0,25651 J/kg ısı birikiyor ve net su artışı 0,00863 mg/kg oluyor. Sinyaller aynı anda geldiğinde ısı biraz daha erken birikiyor. Bu değerler [ayrı enerji hesabına](src/HeatWaterBalance.cs) ait. Panel, atım sayıları ve zamanlamayla birlikte [üç milisaniyeye yayılan göreli maliyeti](#çeyrek-saniyenin-başında) gösteriyor. Buradaki dört birimlik rezerv hesabında maliyetin tamamı anında karşılanıyor.

[372 zaman aralığını `-TonicTiming` ile dışa aktar](tests/Measure-Release.ps1). Atımlar son 250 ms’ye, enerji değerleri ise başlangıçtan itibaren geçen süreye ait. [Tavuk ayak bileğindeki kayıtlar](https://pubmed.ncbi.nlm.nih.gov/1436491/) hızlı ve yavaş uyumu ayırt ediyor. [Sinir ucu ölçümleri](https://pubmed.ncbi.nlm.nih.gov/24529383/) etkinlikle ATP üretiminin bağını gösteriyor. [İki Avustralya papağanı türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) ısı ve su dengesi tüm beden ölçeğinde incelendi. Buradaki süreler ve enerji giderleri model varsayımları. Afrika grisinin ayağına özgü bir kalibrasyonumuz yok.

## Aynı enerjiyi farklı anlarda harcamak

[Basınç modelinde](src/PlantarAfferents.cs) iki ayak yastığının başlangıç yükü 0 ile 1 arasındaki ölçekte 0,8. İkinci hesapta yastıklardan birinin yükü 0,4’ten başlayıp 2 ms sonra 0,8’e ulaşıyor. Bu yastığa bağlı duyu hücresi ilk sinyalini bir milisaniye daha geç gönderiyor. Basıncın zaman içindeki seyri farklı. Yalnızca hassas kanaldaki olay sayılarını eşitledik.

Her dizide 250 ms boyunca birer birim enerji harcayan 100 gönderim ve ikişer birim harcayan 100 varış var. Bir birim 1/4096 J/kg. Aşağıdaki beş değer toplam 50 kez tekrarlanıyor.

| Zamanlama | Her milisaniyedeki harcama | %75 verimde gereken en küçük kapasite | İlk tepe |
|---|---|---:|---:|
| Eşzamanlı | 2, 0, 0, 4, 0 | 4,5 | 6 ms |
| 1 ms arayla | 1, 1, 0, 2, 2 | 4 | 5 ms |

[Enerji hesabı](src/HeatWaterBalance.cs) artık önceki açıkla yeni ihtiyacın toplamının **dolumdan önce** ulaştığı en yüksek değeri izliyor. Temel tüketimin üzerinde her milisaniyede en çok iki birim enerji sağlanıyor. Yeterli kapasiteyle iki örnekte de 0,284953 J/kg ısı birikiyor ve net su artışı 0,012105 mg/kg oluyor. Isının hangi anlarda biriktiği ise farklı.

448 kapasite ve verim çiftinin altısı yalnızca aralıklı sinyallere, 311’i her iki diziye de yetti. Kalan 131’i iki diziye de yetmedi. [Sonuçları `-PadPhase` ile dışa aktar](tests/Measure-Release.ps1). Dizinin tamamını gösteren sütunlar için ayrı bir 300 birimlik depo kullanıldı. [Sinapslardaki ATP ölçümleri](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [iki Avustralya papağanı türündeki metabolizma ve buharlaşma ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklere ait. Buradaki enerji giderleri, verimler ve süreler model varsayımları.

## Depoyu doldurmanın enerji maliyeti

[Sinir uçlarında etkinlik](https://pubmed.ncbi.nlm.nih.gov/24529383/) yerel ATP üretimini artırabiliyor. [Dinlenme sırasında da enerji tüketiliyor](https://pubmed.ncbi.nlm.nih.gov/34860552/). İki Avustralya papağanı türünde ise [tüm bedenin metabolizması ve buharlaşmayla soğuması](https://pubmed.ncbi.nlm.nih.gov/29440360/) ölçülmüş. Bu çalışmalardan farklı ölçekteki enerji giderlerini ayrı izleme fikrini aldık. Aşağıdaki sayısal değerler model varsayımları.

[İsteğe bağlı hesapta](src/HeatWaterBalance.cs) depoyu doldurmak için **temel tüketimin üzerinde** her milisaniyede en çok iki birim metabolik enerji harcanabiliyor. Verim %75 ise bunun en çok 1,5 birimi depoya giriyor. Geri kalanı ısıya dönüşüyor. Oksijen tüketimi ve metabolik su üretimi toplam harcamaya bağlı. Depoda kalan enerjiyi ısı hesabından çıkarınca kayıp yalnız bir kez sayılıyor.

İki ayak yastığından gelen sinyaller 250 ms boyunca 300 birim harcıyor. Her birim 1/4096 J/kg. En küçük kapasite bu sinyal dizisini karşılayabilen en küçük dolu depoyu gösteriyor. Sağdaki üç sütun başlangıçta 54 birim bulunan bir depo için hesaplandı.

| Verim | En küçük kapasite | 250 ms sonunda eksik miktar | Biriken ısı (J/kg) | Net su değişimi (mg/kg) |
|---:|---:|---:|---:|---:|
| %50 | 54 | 52 | 0,321289 | 0,015137 |
| %60 | 5,2 | 2,8 | 0,309115 | 0,015116 |
| %75 | 4,5 | 2,5 | 0,284953 | 0,012105 |
| %100 | 4 | 2 | 0,260742 | 0,009094 |

%75 verimde dolum hızı ortalama tüketimi karşılıyor. Yine de dört birimlik depo altıncı milisaniyede yetersiz kalıyor. İki birim gerektiren sinyal geldiğinde depoda yalnızca 1,5 birim var. [448 örneği `-Efficiency` ile dışa aktar](tests/Measure-Release.ps1). [Bağımsız doğrulama](tests/ReleaseChecks.cs) birimleri onda birlik parçalara ayırıp tam sayılarla hesaplıyor. Bu karşılaştırma açlığı, susuzluğu veya sinir etkinliğini değiştirmiyor.

## Duyu sinyalleri enerji deposunu kullandığında

Kısa bir sinyal dizisi enerji harcadığında deponun dolması zaman alabilir. [Sinir uçlarında yapılan ölçümler](https://pubmed.ncbi.nlm.nih.gov/24529383/) etkinlikle yerel ATP üretimi arasındaki bağı gösteriyor. [İki Avustralya papağanı türünde yapılan ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) tüm bedenin metabolizmasını ve buharlaşmayla soğumasını inceliyor. Aşağıdaki sayısal varsayımları bu çalışmalardan Afrika grisine aktaramayız.

[İsteğe bağlı hesap](src/HeatWaterBalance.cs) dolu bir enerji deposuyla başlıyor. Her milisaniyede yalnızca o aralığın başında bulunan enerji kullanılabiliyor. Oksijen tüketimiyle sadece önceki aralıklardan kalan açık kapatılıyor. Sinyalin ürettiği ısı harcama anında bir kez hesaba giriyor. Metabolik su üretimi oksijen tüketimini izliyor. Arada eksik ölçüm varsa sonuç belirsiz kalıyor.

[Örnekte](tests/ReleaseChecks.cs) iki ayak yastığından gelen sinyaller ardışık beş milisaniyede 2, 0, 0, 4 ve 0 birim harcıyor. Bu dizi toplam 50 kez tekrarlanıyor. Depo dört birim alıyor. Bir birim 1/4096 J/kg.

| En yüksek dolum hızı (birim/ms) | İlk yetersizlik | 250 ms sonunda geri konan | Kalan açık |
|---:|---|---:|---:|
| 1 | 6 ms | — | — |
| 2 | Yok | 298 | 2 |
| 4 | Yok | 300 | 0 |

Tamamlanan iki hesapta da bedende 0,1875 + 300/4096 J/kg ısı birikiyor. Bir mL oksijenden 4 J enerji ve 0,5 mg metabolik su üretildiği varsayımıyla depoya geri konan her birim 1/32768 mg/kg su sağlıyor. Model depoyu kayıpsız dolduruyor. [1.505 farklı kapasite ve hız çiftini `-Reserve` ile dışa aktar](tests/Measure-Release.ps1). Yetersizlik, seçilen kapasite ve dolum hızının bu sinyal dizisine yetmediğini gösteriyor. Buradan bir kuşun sağlığı hakkında sonuç çıkarılamaz.

## Tek beden, birden fazla duyu kanalı

Simülasyonda aynı basınca iki duyu hücresi grubu yanıt verebiliyor. İki grubun enerji hesabını ayrı ayrı yapıp toplarsak aynı zaman diliminde bedenin temel gereksinimini iki kez sayıyoruz. [Yeni hesap](src/HeatWaterBalance.cs) önce sinyalleri birleştiriyor. Ardından oksijen tüketimini, depolanan ısıyı ve su değişimini her milisaniye için bir kez hesaplıyor. Her ayakta beş kanal var. Aynı kanalı tekrar seçmek sonucu değiştirmiyor.

Sabit yük altındaki iki parmak yastığı için [modelin](src/PlantarAfferents.cs) ilk 250 milisaniyede ürettiği değerler aşağıda.

| Hücre grubu | Gönderilen atım | Varış | Ek enerji (J/kg) |
|---|---:|---:|---:|
| Sürekli basıncı izleyen | 72 | 70 | 0,0517578125 |
| Daha duyarlı | 100 | 100 | 0,0732421875 |
| Birlikte | 172 | 170 | 0,125 |

Örnekte bir atımın gönderilmesine 1/4096 J/kg, varışına iki katı maliyet verdik. Salımın ve sonraki hücrenin atım maliyeti sıfır. Bu sinyaller olmadan depolanan ısı 0,1875 J/kg. İki hesabı doğrudan toplayınca 0,5 J/kg elde ediyoruz. Temel gereksinimi bir kez sayınca **0,3125 J/kg** çıkıyor. Temel su açığı 0,25 mg/kg. Her mL oksijen için 4 J enerji ve 0,5 mg metabolik su varsayarsak ek 0,125 J/kg enerji üretimi bu açığı 0,234375 mg/kg’a düşürüyor.

[168 ölçümü `-Populations` ile çıkar](tests/Measure-Release.ps1). [Kontroller](tests/ReleaseChecks.cs), iki ayrı toparlanma modelinde salım ve iletim maliyetleriyle birlikte on kanalın tamamını da kapsıyor. [Sinaps öncesi ATP ölçümleri](https://pubmed.ncbi.nlm.nih.gov/24529383/) ile [iki Avustralya papağanı türündeki metabolizma ve buharlaşma ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı ölçeklere ait. Örnekteki sayılardan tek bir Afrika grisinin enerji veya su dengesi çıkarılamaz.

## Aynı sinyal iki zaman aralığında

Model 250. milisaniyede 72 gönderim ve 70 varış bildiriyor. 375. milisaniyede de sayılar aynı. **Arada 36 yeni sinyal gönderildi ve 36 sinyal ulaştı.** İki ölçümün farkını alırsak bu sinyaller kayboluyor. Toplarsak sarı bölümü iki kez sayıyoruz.

![Her sayı çiftinde önce gönderimler, sonra varışlar var. İki ölçümde ortak olan 36 gönderim ve 34 varış var. Tüm sürede toplam 108 gönderim ve 106 varış gerçekleşiyor.](signal-overlap.svg)

Her sayı çiftinde önce gönderimler, sonra varışlar gösteriliyor. Basınç altındaki iki parmak yastığının her biri 3. milisaniyede ve ardından her 7 milisaniyede bir sinyal gönderiyor. Sinyal 3 milisaniye sonra ulaşıyor. [Duyu belleği](src/PlantarAfferents.cs) tamamlanan son 250 milisaniyeyi tutuyor. [Çevrimdışı hesap](src/HeatWaterBalance.cs) her yeni milisaniyeyi sırayla bir kez işliyor. Tek bir milisaniye bile kayıpsa veya ölçüm sıfırlanırsa eldeki aralık için yeni bir hesap başlıyor. Tekrar okumak sonucu değiştirmiyor.

Basit bir örnekte gönderimin maliyetini 1/4096 J/kg, varışın maliyetini 2/4096 J/kg alalım. Salım ve sonraki hücrenin atım maliyetleri sıfır olsun. 375. milisaniyedeki toplam ek maliyet (108 + 2 × 106) / 4096 = 0,078125 J/kg. Aralıkları toplasaydık 0,103515625 J/kg bulacaktık. [Örnekteki diğer değerleri](tests/ReleaseChecks.cs) kullandığımızda 0,828125 J/kg metabolik enerji, 0,359375 J/kg depolanmış ısı ve 0,009765625 mg/kg net su kazanımı elde ediyoruz.

[168 ölçümü `-Overlap` ile çıkar](tests/Measure-Release.ps1). 25, 125 veya 250 milisaniyede bir okuduğumuzda ortak zaman noktalarında sonuçlar aynı kaldı. Buna depolanan ısının zaman boyunca integrali de dahil. [Sinapslarda ATP ölçümleri](https://pubmed.ncbi.nlm.nih.gov/24529383/) ve [Avustralya papağanlarında metabolizma ile su kaybı](https://pubmed.ncbi.nlm.nih.gov/29440360/) bu büyüklükleri ayrı izlememize dayanak sağlıyor. Örnek maliyetler ve gecikmeler varsayım. Bu değerlerle bir Afrika grisinin metabolizmasını ölçemeyiz.

## Geciken sinyalin maliyeti

Bir zaman aralığının sonunda gönderilen sinyal, sonraki aralıkta varabilir. Modelde iletim 3 ms sürüyor. Basınç altındaki iki parmak yastığı ilk 250 ms’de toplam 72 sinyal gönderiyor, bunların 70’i ulaşıyor. Üçüncü aralıkta sayılar yer değiştiriyor. [Duyu modeli](src/PlantarAfferents.cs) artık ikisini de sayıyor.

[Ayrı hesap](src/HeatWaterBalance.cs) tek ayağın tek kanalında tamamlanmış bir zaman aralığını ele alıyor. E gönderim sayısını, A varış sayısını, S salım ağırlıklarının toplamını, R ise sonraki hücrelerin ürettiği atım sayısını gösteriyor. Örnekte bu maliyetleri dışarıda bırakan temel enerji harcamasına Q = (E + 2A + 4S + 12R) / 4096 J/kg ekliyoruz. Her hesapta tek toparlanma modeli kullanılıyor. İki alternatifin sonuçları veya örtüşen aralıklar birbiriyle toplanmıyor.

| Bir saniyenin son 250 ms’si | Varış | Çıkış atımı | Depolanan ısı (J/kg) | Net su kazanımı (mg/kg) |
|---|---:|---:|---:|---:|
| Sabit toparlanma, iki yerleşimde de | 72 | 0 | 0,259065 | 0,008946 |
| Etkinliğe bağlı, iki yastık aynı parmakta | 72 | 18 | 0,327169 | 0,017459 |
| Etkinliğe bağlı, yastıklar ayrı parmaklarda | 72 | 0 | 0,274435 | 0,010867 |

Ek maliyet yokken her aralıkta 0,1875 J/kg ısı depolanıyor ve net su değişimi sıfır. Ek enerjinin hemen oksijenli metabolizmayla karşılandığını, her mL oksijen için 4 J enerji ve 0,5 mg metabolik su üretildiğini varsaydık. Mekanik iş ve kayıplar sabitken artışlar Q J/kg ve Q/8 mg/kg oluyor. [16 örneği `-Budget` ile çıkar](tests/Measure-Release.ps1). Eksik veri ile ölçülmüş sessizlik ayrı kalıyor.

[Sinaps öncesi ATP ölçümleri](https://pubmed.ncbi.nlm.nih.gov/24529383/), [civcivlerin işitme yolundaki toparlanma](https://pubmed.ncbi.nlm.nih.gov/21409439/) ve [iki Avustralya papağanı türünde buharlaşmayla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) farklı sistemlere ait. Örnek katsayılarla bir Afrika grisinin kavrama maliyetini belirleyemeyiz. Bu hesap Jako’nun susuzluğunu değiştirmiyor.

## Son ölçümden önceki su açığı

Modelin su dengesi yeniden sıfıra gelene kadar ne kadar açık oluşmuş olabilir? [İki adımlı hesap](src/FlightWork.cs) buharlaşan sudan metabolizmanın ürettiği suyu çıkarıyor. İlk ve ikinci adımın kayıpları W₁ ve W₂ ise üç ölçüm noktasındaki en büyük açık max(0, W₁, W₁ + W₂) olur. Her adımda kayıp hızı sabitse en büyük açık bu noktalardan birinde gerçekleşir. Hız değişiyorsa arada daha yüksek bir değer gözden kaçabilir.

Örnekte mekanik enerji 0’dan 2 J/kg’a çıkıyor. Toplam oksijen tüketimi 1,5 mL/kg. Her iki adımda da bir mL oksijenden 4 J enerji elde ediliyor. Buharlaşma için suyun miligramı başına 2 J gerekiyor. Sırasıyla 0,5 ve 0,75 mg/kg su buharlaşıyor. Bir mL oksijen başına 0,5 ve 1 mg su üretiliyor. Kuru ısı aktarımı ile ısı depolamanın toplamı ilk adımda 1, ikincide 0,5 J/kg.

| Ara enerji (J/kg) | İlk kayıp (mg/kg) | Sondaki net kayıp (mg/kg) | En büyük açık (mg/kg) |
|---:|---:|---:|---:|
| 0 | 0,25 | 0 | 0,25 |
| 1 | 0,125 | 0,125 | 0,125 |
| 2 | 0 | 0,25 | 0,25 |

Yalnızca iki uç enerji değerine bakarsak en düşük tepeyi kaçırırız. Bu değer, ikinci adımda net su kazanımının kayba dönüştüğü noktada ortaya çıkıyor. [51.840 yapay örneğin](tests/CoolingPairChecks.cs) 1.381’inde aynı uçuşta önce açık oluşması ve sonunda net kaybın sıfır veya altında kalması mümkündü. 65 örnekte olası tepe değerleri iki ayrı aralığa düştü. [Örneği `-Peak` ile çıkar](tests/Measure-Oxygen.ps1).

[Muhabbet kuşlarıyla yapılan rüzgâr tüneli çalışması](https://doi.org/10.1242/jeb.48.1.67) ve [iki Avustralya papağanı türündeki soğuma ölçümleri](https://pubmed.ncbi.nlm.nih.gov/29440360/) karşılaştırma sağlıyor. Katsayıları örnek için seçtik. Bu kısmi dengeden bir Afrika grisinin vücudundaki su miktarını veya susama hissini çıkaramayız.

## Olası iki hız aralığı

Kuş iki uçuş adımı arasında saniyede 1,1 metre hızla gidiyor olabilir mi? Yanıt, yüksekliğini ne kadar kesin bildiğimize bağlı.

[Önceki örnekteki](#aynı-uçuşa-uyan-iki-toplam) ısı, oksijen ve su sınırlarını koruduk. İlk adımda buharlaşan sudan metabolizmanın ürettiği suyu çıkarınca kalan miktarı −0,375 ile −0,125 mg/kg arasında tuttuk. Böylece mekanik enerji için 1,5–1,75 ve 2,25–2,5 J/kg aralıkları kaldı. [Hesap](src/FlightWork.cs) her aralıktan olası yerçekimi potansiyel enerjisini çıkarıyor. Sıfır ve üzerindeki kinetik enerji değerlerinden hızı buluyor. K, kilogram başına joule cinsindeyken v = √(2K).

| Potansiyel enerji (J/kg) | Olası ara hız (m/s) | 1,1 m/s mümkün mü? |
|---|---|---|
| 1,25–1,50 | 0–1 veya √1,5–√2,5 | Hayır |
| 1,25–1,75 | 0–√2,5 | Evet |
| 2,50 | Yalnızca 0 | Hayır |
| 2,75 | Çözüm yok | Hayır |

[28 yükseklik aralığının](tests/CoolingPairChecks.cs) altısında iki ayrı hız aralığı kaldı. İkisinde yalnızca sıfır mümkündü, birinde çözüm yoktu. Yüksekliği ölçtüğümüz başlangıç düzlemini değiştirmek sonucu etkilemedi. [Verileri `-Speed` ile çıkar](tests/Measure-Oxygen.ps1).

[Güvercinlerde](https://pubmed.ncbi.nlm.nih.gov/9817828/) kinetik enerji ve konma kuvvetleri, [iki Avustralya papağanı türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcak ortamda metabolizma ve buharlaşmayla soğuma incelendi. Buradaki örnek yapay verilerle ve noktasal kütleyle hesaplandı. Aerodinamik enerji giderini kapsamıyor ve uçuş hızını belirlemiyor.

## Aynı uçuşa uyan iki toplam

Oksijen tüketimi bir uçuş yoluna, su kaybı başka bir yola uyabilir. [Hesap](src/FlightWork.cs) artık iki adım arasındaki hangi enerji değerlerinin her iki gözlemi birlikte açıklayabildiğini buluyor. Olası değerlerin arasındaki boşlukları koruyor.

Örnekte başlangıç enerjisi 1, bitiş enerjisi 2 J/kg. Her adımda kuru ısı aktarımı ile depolanan ısının toplamı 1 J/kg. Her adımda 0,5 mg/kg su buharlaşıyor ve bunun için miligram başına 2 J gerekiyor. Bir mL oksijenden ilk adımda 4 J enerji ve 1 mg su, ikinci adımda 2 J enerji ve 0,25 mg su elde ediliyor. Net kaybı hesaplarken buharlaşan sudan metabolizmanın ürettiği suyu çıkarıyoruz.

| İki adımın toplamı | Olası ara enerji değerleri (J/kg) |
|---|---|
| Oksijen 1,8125–2,5 mL/kg | 0–1,75 veya 2,25–3 |
| Net su kaybı −0,25 ile 0,0625 mg/kg arası | 0–0,5 veya 1,5–3 |
| İkisi birlikte | 0–0,5, 1,5–1,75 veya 2,25–3 |

[Bağımsız hesap](tests/CoolingPairChecks.cs) 51.840 yapay örnekte aynı aralıkları buldu. Ayrı ayrı bakınca 8.808 birleşim mümkün görünüyordu. İkisine birden uyan bir yol 7.784 örnekte vardı. Böylece 1.024 birleşim elendi. 230 örnekte birden fazla enerji aralığı kaldı. Ayrıca 6.000 örnekte toplamlar yuvarlandığında da bilinen enerji değeri korundu. [Verileri `-Middle` ile çıkar](tests/Measure-Oxygen.ps1).

[Uçan muhabbet kuşlarında yapılan ölçümler](https://doi.org/10.1242/jeb.48.1.67) ve [iki Avustralya papağanı türündeki sıcaklık çalışması](https://pubmed.ncbi.nlm.nih.gov/29440360/) karşılaştırma sağlıyor. Buradaki katsayıları hesap örneği için seçtik. Bu kısmi su dengesinden bir Afrika grisinin ne kadar susadığını çıkaramayız.

## Su dengesinde iki ayrı aralık

İki uçuş bölümünde kullanılan toplam oksijeni bildiğimizi düşünelim. Buharlaşan su ile metabolizmanın ürettiği su arasında ne kadar fark var? [Yeni hesap](src/FlightWork.cs) iki ayrı aralık verebiliyor. Arada kalan bir değer fiziksel varsayımlarla çelişebiliyor.

[Önceki örnekte](#oksijen-tüketiminde-iki-adımın-toplamı) her adımda 0,5 mg/kg su buharlaşsın. Bir mililitre oksijen başına ilk adımda 0,5 mg, ikinci adımda 1 mg su üretildiğini varsayalım. Toplam oksijen tam 2 mL/kg olduğunda iki olasılık kalıyor.

| Ara enerji, J/kg | Adım başına oksijen, mL/kg | Buharlaşma eksi üretim, mg/kg |
|---:|:---:|---:|
| 1 | 0,5 + 1,5 | −0,5 |
| 3 | 1 + 1 | −0,75 |

Eksi değer, metabolizmanın buharlaşandan daha fazla su ürettiğini gösteriyor. Diğer su giriş ve çıkışları bu hesabın dışında. Toplam oksijen 1,875 ile 2 mL/kg arasındaysa sonuçlar −0,75 ile −0,5625 veya −0,5 ile −0,4375 mg/kg arasında kalıyor. [Isı ve su hesabı](src/HeatWaterBalance.cs) bu aralıklar arasındaki boşluğu koruyor.

[Bağımsız tarama](tests/CoolingPairChecks.cs) 17.280 yapay durumda aynı sonucu verdi. Çözümü olan 7.020 durumun 168’inde iki ayrı aralık çıktı. [`-WaterGap` ile sonuçları görüntüleyebilirsin](tests/Measure-Oxygen.ps1). [Tucker, uçan muhabbet kuşlarında solunumu ve buharlaşmayı inceledi](https://doi.org/10.1242/jeb.48.1.67). Bu örnekte hesabı kolay izlemek için basit katsayılar seçtik. Bunlardan bir Afrika grisinin vücudundaki su miktarını çıkaramayız.

## Oksijen tüketiminde iki adımın toplamı

Önceki örnekte bir mililitre oksijen başına elde edilen enerji sabitti. Şimdi iki adımda farklı değerler kullanabiliyoruz. Başlangıç ve bitiş aynı kalsa bile **enerjinin hangi adımda arttığı** toplamı değiştiriyor.

| Ara enerji, J/kg | Birinci adım, mL/kg | İkinci adım, mL/kg | Toplam, mL/kg |
|---:|---:|---:|---:|
| 0 | 0,50 | 2 | 2,50 |
| 1 | 0,50 | 1,5 | 2 |
| 2 | 0,75 | 1 | 1,75 |
| 3 | 1 | 1 | 2 |

Mekanik enerji başlangıçta 1, sonda 2 J/kg. Her adımda buharlaşma dahil ısı alışverişi ve depolanan ısının toplamı 2 J/kg. Hesap kolay izlenebilsin diye 4 ve 2 J/mL değerlerini seçtik. İki bağımsız oksijen aralığını topladığımızda 1,5 ile 3 mL/kg arasında bir sonuç çıkıyor. Ortak ara enerjiyi hesaba katınca aralık **1,75 ile 2,5** arasına daralıyor. En düşük değer tablonun ortasında.

[Hesap](src/FlightWork.cs) erişilebilir iki sınırı ve enerji artışının düşüşe dönüşebileceği iki noktayı inceliyor. [Isı ve su dengesinde](src/HeatWaterBalance.cs) her adımın buharlaşma miktarı ile kuru ısı alışverişi ve depolamanın toplamı sabit. [Tam tarama](tests/CoolingPairChecks.cs) 144.000 yapay durumda aynı sonucu verdi. Bunların 29.650’sinde çözüm vardı. [`-TotalAir` ile tabloyu açabilirsin](tests/Measure-Oxygen.ps1).

[Muhabbet kuşlarıyla yapılan rüzgâr tüneli çalışmasında](https://pubmed.ncbi.nlm.nih.gov/17740104/) oksijen gereksiniminin bir kısmı uçuştan sonra karşılandı. [Avustralya’daki iki papağan türünde](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcağa bağlı olarak buharlaşmayla su kaybı değişti. Bu örnekte oksijen alımındaki gecikmeyi hesaba katmıyoruz ve kayıpları biliniyor kabul ediyoruz. Jako’ya özgü bir tüketim değeri çıkaramayız.

## Ardışık iki adımda oksijen

Örneğin bir ucunda ilk adımda kilogram başına 1,875 mL, ikinci adımda 2 mL oksijen harcanıyor. Diğer uçta bu değerler yer değiştiriyor. İki adım da tek başına her iki değere izin veriyor. İkisinde birden 2 mL kullanmak ise aynı anda iki farklı mekanik enerji değeri gerektiriyor.

| Ortak ara enerji, J/kg | Birinci adım, mL/kg | İkinci adım, mL/kg |
|---:|---:|---:|
| 1,50 | 1,875 | 2 |
| 1,75 | 1,9375 | 1,9375 |
| 2,00 | 2 | 1,875 |

[Yol hesabı](src/FlightWork.cs) her adımda yolun tamamıyla uyumlu iş aralığını buluyor. [Isı ve su dengesi](src/HeatWaterBalance.cs) bu aralıktan olası oksijen miktarlarını çıkarıyor. İşin sınırları ile kuru ısı alışverişi ve depolanan ısının toplamına ait sınırları birbirinden bağımsız kabul ediyoruz. İki oksijen değerinin toplamı yalnızca bu örnekte 3,875 mL/kg olmak zorunda. [`-LinkedAir` ile dokuz örnek çifti görüntüleyebilirsin](tests/Measure-Oxygen.ps1).

[Tam taramada](tests/CoolingPairChecks.cs) çözümü olan 40.096 durumun 31.577’sinde en az bir iş aralığı, 11.283’ünde her ikisi daraldı. Bağımsız bir tamsayı hesabıyla 99.476 durumda oksijen sınırlarını kontrol ettik. Sayılar yapay örneklere ait. [Avustralya’daki iki papağan türüyle yapılan çalışma](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcakta dinlenme metabolizmasını ve buharlaşmayla su kaybını ölçtü. Bu ölçülerden uçuştaki bir Afrika grisinin katsayıları çıkarılamaz.

## Birden fazla enerji hesabına uyan tek yol

[Isı ve su dengesi](src/HeatWaterBalance.cs) iş miktarına hem alt hem üst sınır getirebiliyor. [Hareket hesabı](src/FlightWork.cs) artık ardışık ölçümlerde iki sınırı da gözetiyor. Burada yalnız mekanik enerjinin arttığı kısım iş sayılıyor. Alt sınır sıfırsa enerji geri kazanılmadan düşebiliyor. Alt sınır pozitifse enerjinin artması gerekiyor.

Enerji başlangıçta 0, sonraki iki ölçümde de 0 ile 1 J/kg arasında olsun. Her adım tam 1 J/kg iş gerektirsin. İki adım tek başına mümkün görünüyor. Oysa ilk adımın sonunda ara değer 1, ikinci adımın başında 0 olmak zorunda. İki koşula birden uyan tek bir yol yok.

Hesap önce erişilebilen enerji aralıklarını ileriye taşıyor. Sonra hangi değerlerle sona ulaşılabildiğini geriye doğru denetliyor. [Bağımsız tarama](tests/CoolingPairChecks.cs) üç ölçüm ve iki iş aralığının 100.000 yapay birleşimini kapsadı. Uyumlu 40.096 örneğin 17.839'unda ortadaki ölçümün aralığı daraldı. 12.456'sında en az bir enerji düşüşü gerekti. Hesaplanan yolların toplam işi taramada bulunan en düşük değerle eşleşti. [`-HeatWork` çıktısı](tests/Measure-Oxygen.ps1) önceki örnekteki her uyumlu ısı çifti için artık olası bir ara enerji değeri de veriyor.

[Avustralya'da iki papağan türüyle yapılan ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcakta su kaybıyla metabolizma arasındaki ilişkiyi gösteriyor. Örnekteki iş aralıkları yapay. Hesap aerodinamik kayıpları ve kasların enerji maliyetini içermiyor. Uçuş kararı vermiyor.

## Yapılan işin alt sınırı

İki zaman aralığında da oksijen tüketimini 2 mL/kg olarak sabitleyelim. Buharlaşan su ile vücuttan çıkabilecek veya vücutta depolanabilecek ısıyı biliyorsak **gereğinden az iş** yapıldığında da enerjinin bir kısmı açıklanamayabilir. [Hesap](src/HeatWaterBalance.cs) artık bu koşullara uyan iş miktarının iki sınırını da veriyor.

| Kilogram başına model değerleri | İlk aralık | İkinci aralık |
|---|---:|---:|
| Sağlanan enerji, J | 8 | 8 |
| Buharlaşma, mg | 0,25 | 2 |
| Buharlaşmayla kaybedilen ısı, J | 0,5 | 4 |
| Kuru ısı kaybı + depolanan ısı, J | 6–6,25 | 1–1,25 |
| İş, J | 1,25–1,5 | 2,75–3 |

Bu örnekte işin tamamı mekanik enerjiyi 0,5'ten 4,5 J/kg'a yükseltiyor. İki alt sınırın toplamı zaten 4. Dolayısıyla ara noktada yalnız **1,75 J/kg** mümkün. Uçuşun diğer enerji maliyetleri hesaba katıldığında sonuç değişebilir.

[Bağımsız taramada](tests/CoolingPairChecks.cs) denge kurulabilen 99.476 yapay örneğin 41.041'inde işin alt sınırı sıfırdan büyüktü. Tablodaki iki ısı üst sınırını değiştirince 81 birleşimin 45'inde ortak bir ara enerji bulundu. Dokuzunda tek bir değer mümkündü. [Çıktı için `-HeatWork`](tests/Measure-Oxygen.ps1).

[Avustralya'da iki papağan türünün buharlaşmayla soğumasına ilişkin ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) su ve enerjiyi birlikte izleme gerekçesini destekliyor. Örnekteki sayılar model varsayımı. Bu hesap kuşa uçma zorunluluğu getirmiyor.

## Artan enerji nereye gider?

[Önceki örneğin](#bir-uçuş-birden-fazla-oksijen-değeri) ilk bölümünde iş 1 J/kg, buharlaşma 0,25 mg/kg idi. Birden fazla oksijen miktarı bu koşullara uyuyordu. Çünkü kuru yolla verilen ısı ile vücutta depolanan ısının toplamı artabiliyordu. Şimdi yapılan işi sabit tutup bu toplama bir üst sınır koyabiliyoruz.

| İlk bölüm | Yalnız alt sınır | İki sınır birlikte |
|---|---:|---:|
| Kuru ısı kaybı + depolanan ısı, J/kg | ≥6 | 6–6,25 |
| Uyumlu oksijen miktarı, mL/kg | 1,875–2 | 1,875–1,9375 |
| 2 mL/kg oksijen için gereken ısı toplamı, J/kg | 6,5 | sınırı aşıyor |

[Hesap](src/HeatWaterBalance.cs), üst sınırı aşmamak için gereken ek buharlaşmanın hem ölçülen kayıpla hem de mevcut suyla uyumuna bakıyor. Oksijen tüketimi sabitken fazla enerjiyi dışarı vermek ya da depolamak mümkün değilse **sıfır iş** bile denklemleri sağlamayabilir.

[Bağımsız tam sayı taramasında](tests/CoolingPairChecks.cs) 99.476 yapay örnekte işi önceki üst sınırının yarısında tuttuk. Isı toplamının alt sınırına 1 J/kg ekleyerek üst sınırı belirledik. 76.584 örnekte denge kurulabildi. Bunların 27.183'ünde tek bir oksijen miktarı mümkündü. [İki bölümlü örneğin çıktısı için `-Pair`](tests/Measure-Oxygen.ps1).

[Avustralya'da iki papağan türüyle yapılan ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcakta buharlaşmayla soğumayı karşılaştırma imkânı veriyor. Buradaki sayılar model varsayımı. Bu hesaptan Jako için vücut sıcaklığı çıkarmıyoruz veya uçuş sınırı koymuyoruz.

## Bir uçuş, birden fazla oksijen değeri

[Aynı iki aralığın](#kalan-yarım-jul-nereye-gitti) ilkinde oksijen hacmi **1,875 ile 2 mL/kg** arasında değişebiliyor. İkincisinde ise tek olası değer 2. İlk aralığın iki ucunda başka neler değişiyor?

| İlk aralık, kilogram başına | Daha az oksijen | Daha fazla oksijen |
|---|---:|---:|
| Oksijen, mL | 1,875 | 2 |
| Buharlaşan su, mg | 0,25 | 0,25 |
| İşaretli net su terimi, mg | −1,625 | −1,75 |
| Pozitif iş, J | 1 | 1 |
| Kuru ısı kaybı ve ısı depolamasının toplamı, J | 6 | 6,5 |

Her sütundaki değerler birbirine bağlı. Su terimlerinin yerini değiştirsek denge bozulur. [Hesap](src/HeatWaterBalance.cs) önce suyla ilgili iki sınırı birlikte karşılayan oksijen hacimlerini buluyor. Her hacimde mümkün olan en az buharlaşma da kalan enerjiye sığmalı. Ek metabolik suyun buharlaşması, ek oksijenin sağladığından fazla enerji gerektiriyorsa bu son koşul oksijene üst sınır da getirebiliyor. Bu durumu hesabı sınamak için ekledik.

11 × 11 tablodaki geçerli 66 çiftin 55’inde ilk aralık için birden çok, 11’inde tek oksijen değeri mümkündü. [Tam sayılarla bağımsız tarama](tests/CoolingPairChecks.cs) 99.476 geçerli durumda iş tavanının yarısı kullanıldığında her iki sınırı da doğruladı. [Verileri `-Pair` ile dışa aktar](tests/Measure-Oxygen.ps1).

[İki Avustralya papağanı türündeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) sıcağa maruz kalındığında buharlaşma ve metabolizmayı birlikte ele alıyor. Tablodaki katsayıları belirli bir uçuş yolu için örnek olarak seçtik. Jako’nun gerçek oksijen ihtiyacını ölçmedik.

## Kalan yarım jul nereye gitti?

Artık bir uçuş için [birbiriyle uyumlu oksijen, su ve ısı değerleri](src/HeatWaterBalance.cs) de hesaplanabiliyor. Örnekte ilk aralığın pozitif iş sınırı 1,5 J/kg. Uçuş 1 J/kg gerektiriyor. Kalan 0,5 J/kg nereye gitti?

| Kilogram başına değer | İlk aralık | İkinci aralık |
|---|---:|---:|
| Oksijen hacmi, mL | 2 | 2 |
| Buharlaşan su, mg | 0,25 | 2 |
| Metabolik su hariç net su terimi, mg | −1,75 | 0 |
| Pozitif mekanik iş, J | 1 | 3 |
| Buharlaşmayla soğuma, J | 0,5 | 4 |
| Kuru ısı kaybı ve ısı depolamasının toplamı, J | 6,5 | 1 |

Hesabı sınamak için her mL oksijene 4 J enerji ve 1 mg metabolik su, buharlaşan her mg suya da 2 J soğuma karşılığı verdik. Böylece iki aralığın her birinde 8 J/kg enerjinin hesabını tutuyoruz. İlk aralıkta kuru ısı kaybıyla depolanan ısının toplamı 6 olan alt sınırdan 6,5’e çıkabiliyor. İkisinin ayrı ayrı payını bilmiyoruz. Tablodaki net su terimi buharlaşan sudan metabolik su çıkarılarak bulunuyor. Tek başına susuzluk göstergesi olamaz.

[66 geçerli çiftin](tests/CoolingPairChecks.cs) 55’inde ilk aralığın ısı toplamı alt sınırını aştı. Tablodaki çözüm olasılıklardan biri. İlk aralıkta su dengesi farklı olsaydı 1,875 mL/kg oksijen de yeterli olabilirdi. [Verileri `-Pair` ile dışa aktar](tests/Measure-Oxygen.ps1).

[İki Avustralya papağanı türünde soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ve [Pasifik papağancıklarının uçuş mekaniği](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) ayrı deneylerde ölçüldü. Buradaki örnek katsayılardan Afrika grisinin fizyolojisine ilişkin sayısal bir tahmin çıkaramayız.

## Bütün aralıklardan geçen tek bir uçuş

[İki soğuma aralığı örneğinde](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/de8f173d93fb1b28134b4bc2dffed8487a1c3277/jako-juli/jako/biology.tr.md#L26) ilk aralık en az 1 J/kg, ikincisi en az 2 J/kg iş gerektiriyor. Ancak bu iki alt sınır, aralıkların birleştiği anda iki farklı hız varsayıyor. Başlangıç ve bitişi hangi enerji değerleriyle birleştirebiliriz?

[Yeni hesap](src/FlightWork.cs) her andaki enerji aralığını iki yönden daraltıp tek bir yol çıkarıyor. Üst sınır sonluysa izin verilen en yüksek enerjiyle başlıyor. Bir alt veya üst sınır değişim gerektirene kadar bu düzeyi koruyor. Geriye doğru hesap, sona ulaşmak için gereken artışı hesaba katıyor. Enerji geri kazanımı yoksa erken yapılan ek iş ileride en fazla kendi miktarı kadar iş tasarrufu sağlayabiliyor.

| İki aralıkta buharlaşmayla kaybedilen su, mg/kg | Uyumlu bir enerji dizisi, J/kg | Pozitif iş, J/kg |
|---|---|---|
| 0–0,5 ve 1,5–2 | 0,5 → 1,5 → 4,5 | 1 + 3 |
| 0,25–0,5 ve 1,5–1,75 | 0,5 → 2 → 4,5 | 1,5 + 2,5 |

Toplam 4 J/kg kalıyor. Su kaybı aralığı daralınca ilk aralığa 0,5 J/kg iş kayıyor. [Bağımsız bir hesap](tests/FlightEnvelopeChecks.cs) 34.992 durumda uçuşun mümkün olup olmadığını ve sona ulaşabilen yollar arasında her noktaya kadar gereken en düşük toplam işi denetledi. [Soğuma çiftlerini `-Pair` ile dışa aktar](tests/Measure-Oxygen.ps1).

[İki Avustralya papağanı türünde buharlaşma yoluyla soğuma](https://pubmed.ncbi.nlm.nih.gov/29440360/) ve [Pasifik papağancıklarında uçuş mekaniği ölçümleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) bu sınırlara ayrı ayrı bakmamıza dayanak sağlıyor. Örnek değerler çevrimdışı bir noktasal kütle modelinden geliyor. Hesapta ekran mesafesi veya canlı ölçüm kullanılmadı.

## Farklar birbirini dengelediğinde

Yapay bir öğünde gaga, önceki iki dönüşün ortalamasına çok yakın bir yüksekliğe çıktı. Bu kez gövde dönüşünün payı artmış, gövdeye göre hareketin payı azalmıştı. [Beden belleği](src/BillLift.cs) artık üç ortalamayı birlikte güncellemeden önce her bileşeni kendi geçmiş ortalamasıyla karşılaştırıyor. Her dönüş bir kez sayılıyor. [Panel](src/CareReading.cs) zıt yönlü farkların ne kadarının birbirini dengelediğini gösteriyor.

| Önceki ortalamadan fark | Kap çapına göre yüzde puan |
|---|---:|
| Leğen kemiği | +0,0001 |
| Gövde dönüşü | +2,4654 |
| Baş düzeltmeleri dahil boyun | −2,4882 |
| Toplam | −0,0227 |

Bu örnek, 72 karşılaştırmada farkların birbirini en çok dengelediği andı. 100 Hz’de, doluluk 1 ve başlangıç 1193 olan dizinin üçüncü dönüşünde görüldü. Pozitif ve negatif farkları ayrı topladık. Mutlak değerce küçük olan toplam 2,4655 puandı. [Verileri `-Lift` ile çıkar](tests/Measure-MealWindow.ps1). [Güvercinlerde baş ve gövdenin ayrı ölçülmesi](https://www.frontiersin.org/journals/neuroscience/articles/10.3389/fnins.2017.00551/full) bu ayrıma esin verdi. Ortalama alma kuralı bir model varsayımı. Kas kuvvetini ölçmüyor ve hareket komutu vermiyor.

### İki soğuma tahmini birlikte mümkün mü?

[Önceki örnekte](#soğuma-bir-sonraki-adıma-bağlıysa) iki uçuş aralığı için ayrı buharlaşma sınırları vardı. Artık [her aralığa](src/HeatWaterBalance.cs) buharlaşma için ölçüm sınırı da verilebiliyor. Oksijen tüketimi hem ölçülen kayıpla hem su dengesiyle uyumlu olmalı. Enerji hesabı buharlaşmayla soğumayı, kuru ısı alışverişini, depolanan ısıyı ve mekanik işi birlikte kapsıyor.

Kayıplar mg/kg cinsinden X ve Y olduğunda bu örnekte iki iş tavanı 2 − 2X ve 2Y − 1 J/kg. Ortak ara enerji 5,5 − 2Y ile 2,5 − 2X J/kg arasında olmalı. Bu yüzden Y − X en az 1,5 mg/kg olmalı. 0,05 mg/kg adımlarla kurulan 121 çiftin 66’sı uyumlu. X’i 0,25–0,50 ve Y’yi 1,50–1,75 ile sınırladığımızda yalnızca X = 0,25 ve Y = 1,75 kalıyor. Bu durumda ara enerji 2 J/kg.

[Bağımsız tarama](tests/CoolingPairChecks.cs) 226.800 sınır ve katsayı birleşiminin tamamında aynı sonucu verdi. [Çiftleri `-Pair` ile çıkar](tests/Measure-Oxygen.ps1). Araştırmacılar [iki Avustralya papağanı türünde dinlenme sırasında soğumayı](https://pubmed.ncbi.nlm.nih.gov/29440360/) ve [dört Pasifik papağancığında uçuş mekaniğini](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) ölçtü. Bu ayrı hesaptaki bütün sayılar örnek değerler. Burada bir Afrika grisinin uçuşunu ölçmedik.

## Yükselişin üç bileşeni

**Bulgular.** [Lessner ve çalışma arkadaşları](https://pubmed.ncbi.nlm.nih.gov/37253450/) iki Afrika grisinin gagasındaki papillaları ve sinirleri inceledi. [Hareketli bir platformdaki güvercinleri inceleyen araştırmacılar](https://www.frontiersin.org/journals/neuroscience/articles/10.3389/fnins.2017.00551/full) baş ve gövde hareketlerini ayrı ayrı ölçtü. Bu iki çalışmadan yem yerken gövdenin hangi açıda duracağını veya boynun yükselişteki payını çıkaramıyoruz.

**Model.** [Yeni ölçüm](src/BillLift.cs) başın konumundaki düzeltmeleri de içeren [son duruşu](src/Plumage.cs) kullanıyor. Gaga yemle kesişirken üst gaga ucunun en alçak, sonraki temassız aralıkta en yüksek örneğini alıyor. Yeni bir kesişme gözlemi tamamlıyor. [Panel](src/CareReading.cs) yükselişi ve önceki yükselişlerin ortalamasından farkını gösteriyor. Ortalama bu karşılaştırmadan sonra güncelleniyor. İlk yükselişte tahmin hatası yok. Bu oturum belleği eklemleri yönetmiyor.

Ucun yüksekliği, leğen kemiğinin yüksekliği ile u · r toplamı. Burada u gövde koordinatlarında dikey yönü, r ise leğen kemiğinden uca uzanan vektörü gösteriyor. Yükseklik değişimi leğen kemiğinin dikey yer değiştirmesi, Δu · ortalama(r) ve ortalama(u) · Δr toplamına tam olarak eşit. Böylece önce gövdeyi ve önce boynu hareket ettirerek yapılan iki hesabın ortalamasını alıyoruz. Son terim başın gövdeye göre konumundaki düzeltmeleri de içeriyor. Bu işaretli mesafelerden kas kuvvetini çıkaramayız.

25 ve 100 Hz’deki [90 yapay dönüşte](tests/BillLiftChecks.cs) leğen kemiği ve gövde dönüşü birlikte yükselişin %51,0–58,9’unu açıkladı. En alçak ve en yüksek noktalar arasında modelin ileri ekseninin eğimi yaklaşık 30° değişti. [Medyan karşılaştırması](research.tr.md#dört-ziyaret-ve-üç-ara) farklı anları örnekliyor. [Verileri `-Lift` ile çıkar](tests/Measure-MealWindow.ps1).

### Soğuma bir sonraki adıma bağlıysa

[İkinci yapay uçuş örneğinde](#enerji-geç-gelirse-ne-olur) ilk aralığın sonunda enerji en çok 2,5 J/kg olabiliyor. Son hıza ulaşmak için ikinci aralığın başında en az 1,5 J/kg gerekiyor. [Geriye doğru hesap](src/FlightWork.cs) artık yalnızca yolun tamamıyla uyumlu enerji değerlerini tutuyor. Hesap ayrı çalışıyor. Aralıkların bütçeleri birbirinden bağımsız, kaybolan enerji geri kazanılmıyor. Mekanik karşılaştırmaya [Pasifik papağancıkları üzerine çalışma](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) esin verdi. Dönüşüm katsayıları örnek değerler.

| Aralık | Bu aralıkta gereken en az iş, J/kg | Uyumlu buharlaşma, mg/kg |
|---|---:|---:|
| Birinci | 1 | 0–0,5 |
| İkinci | 2 | 1,5–2 |

1 ile 2’yi toplamak gerçekte gereken 4 J/kg değerinin altında kalır. İki alt sınır farklı ara hızlar gerektiriyor. Aynı nedenle önce 0,5 ardından 1,5 mg/kg buharlaşma birlikte gerçekleşemez. [34.992 dizinin bağımsız taraması](tests/FlightEnvelopeChecks.cs) · [Verileri `-Envelope` ile çıkar](tests/Measure-Oxygen.ps1).

## Yem yüzeyi değişince ne kalıyor

[Lessner ve arkadaşları](https://pubmed.ncbi.nlm.nih.gov/37253450/) iki Afrika grisinin gagasındaki papillaları ve sinirleri inceledi. Bu anatomi çalışması duyusal uyum süresini vermiyor. [Modeldeki](src/BillAdaptation.cs) 40 ms zaman sabiti bir varsayım.

Önceden yem yüzeyi yeniden çizildiğinde duyusal iz tamamen siliniyordu. Şimdi eski taneyle kurulan bağ kesilirken duyusal referansın bir bölümü korunuyor. Δt boyunca q = exp(−Δt / 40 ms) olsun. Gözlenmeyen girdi sıfır ile bir arasında kaldığı sürece eski A değerinden sonraki referans qA ile qA + 1 − q arasında kalır. İki olumlu örnek arasına sığabilecek ayrılma ve yeniden temas da bu hesaba girer.

[Bir örnekte](tests/BillChangeChecks.cs) 160 ms boyunca kesişme gözlendi. Sonraki 10 ms içinde yem yüzeyi değişince sinyalin üst sınırı yaklaşık 0,235 oldu. Tam sıfırlama bu üst sınırı 1’e çıkarıyordu. İki değer de birimsiz. Eksik gözlem veya sahne değişikliği hâlâ izi kesiyor.

### Enerji geç gelirse ne olur?

[Chin ve Lentink](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/) Pasifik papağancıklarının uçuşunda kuvvet ve hareketi inceledi. Aşağıdaki **yapay aerobik hesap** herhangi bir türe göre ayarlanmadı. Enerji depolarını, oksijensiz enerji üretimini ve mekanik enerjinin geri kazanımını kapsamıyor.

Yatay uçuşta hız 1 → [1, 3] → 3 m/sn olsun. Tüm değerler bir kilogram için. Modelde her aralıkta V = 1–2 mL oksijen, 4V J enerji ve V mg metabolik su sağlıyor. Buharlaşma E = V + N sıfırın altına inemiyor ve 2E J ısı götürüyor. N, vücut suyundaki değişim çıkarıldıktan sonra kalan diğer net su girişini gösteriyor. Kuru ısı kaybıyla depolanan ısının toplamı önce en az 6 J, sonra en az 1 J.

| İki aralıkta N, mg | İşin üst sınırları, J | Ara noktada ulaşılabilen en yüksek enerji, J | Ara noktada gereken en düşük enerji, J |
|---|---|---:|---:|
| [−3, 0] sonra 1 | 2 sonra 1 | 2,5 | 3,5 |
| [−2, 1] sonra 0 | 2 sonra 3 | 2,5 | 1,5 |

İki aralığı birleştirince her iki örnekte de 5 J kullanılabilir görünüyor. Hızlanma 4 J gerektiriyor. Yalnızca ikinci satırda her iki aralığa da uyan bir ara hız var. [Hesap](src/HeatWaterBalance.cs) her aralıkta ısı ve su için aynı oksijeni kullanarak yapılabilecek en yüksek işi buluyor. [Sonraki adıma](src/FlightWork.cs) yalnızca ulaşılabilen mekanik enerji aktarılıyor. [`-Budget` ile sonuçları al](tests/Measure-Oxygen.ps1) · [Bağımsız hesap](tests/FlightBudgetChecks.cs).

## Ara noktada tek hız

[Chin ve Lentink](https://pubmed.ncbi.nlm.nih.gov/28560342/) *Forpus coelestis* türünden dört papağanda kuvvet ve hareket ölçümlerini bir araya getirdi. [Kalkış modelleri](https://pmc.ncbi.nlm.nih.gov/articles/PMC5435416/pdf/#page=7) kinetik enerjiyle yerçekimi potansiyel enerjisindeki değişimleri hesaba katıyor. Bu çalışma Afrika grisine özgü katsayı vermiyor.

[Oturumdan bağımsız model](src/FlightWork.cs) hız ve yükseklik aralıklarını metre ve saniye cinsinden alıyor. Noktasal kütlenin kilogram başına enerjisi E = v²/2 + 9,81h. Dışarıdan enerji gelmediğini ve örnekler arasında kaybedilen enerjinin tekrar kullanılamadığını varsayarak yalnızca pozitif değişimleri topluyoruz. Aerodinamik maliyetler, kanat hareketleri ve kas verimi bu hesapta yok. Arada gözden kaçan zirveler gerçek ihtiyacı artırabilir. Ekrandaki pikselleri vata çevirmiyoruz.

En düşük işi bulmak için izin verilen en yüksek enerjiyle başlıyoruz. Her adımda bu düzey hâlâ mümkünse koruyoruz, değilse yeni aralığın en yakın ucuna geçiyoruz. Erken bir artışın ileride kazandırabileceği enerji en fazla o artış kadar. Sabit yükseklikte 1 → [1, 3] → 3 m/s dizisinin iki adımını ayrı ayrı ele alırsak aynı ara noktaya iki farklı hız verip iki kez sıfır iş bulabiliriz. Ara noktada tek hız kullanınca en az 4 J/kg gerekiyor. [Bağımsız tarama](tests/FlightWorkChecks.cs) dörder hız aralığından oluşan 1.296 dizide aynı sınırı verdi.

**Yapay ısı ve su hesabı.** Bir kilogram için V = 9–11 mL oksijenden 4V J enerji ve V mg metabolik su elde edildiğini varsaydık. Vücutta tutulan su dâhil diğer su terimlerinin netini sıfır aldık. Böylece V mg su buharlaşıyor ve 2V J enerji götürüyor. Kuru ısı alışverişi ile depolanan ısının toplamına en az 15 J ayırınca [ortak hesapta](src/HeatWaterBalance.cs) işe en fazla 2V − 15 J kalıyor.

| 1 m/s’den 3 m/s’ye | İşin alt sınırı (J/kg) | Hesapla uyumlu buharlaşma (mg/kg) |
|---|---:|---:|
| 0,5 m alçalma | 0 | 9–11 |
| Sabit yükseklik | 4 | 9,5–11 |
| 0,5 m yükselme | 8,905 | Çözüm yok |

Alt sınırın sıfır olması gerçek harcamayı belirlemiyor. [Altı örneği `-Work` ile dışa aktar](tests/Measure-Oxygen.ps1).

## Temasa uyum

**Afrika grisi.** [Lessner ve çalışma arkadaşları](https://pubmed.ncbi.nlm.nih.gov/37253450/) iki Afrika grisinin gagasındaki papillaları ve bunlara bağlı sinirleri inceledi. [Bu anatomik bulgulardan](body-evidence.md) tepki süresini çıkaramıyoruz.

**Diğer türlerden bulgular.** Ördek embriyolarından alınan dokuda, gagaya aniden uygulanan basıya yanıt veren on nöronun tamamında hızlı uyum görüldü. [Schneider ve çalışma arkadaşları, Şekil 1F–G](https://bpb-us-w2.wpmucdn.com/campuspress.yale.edu/dist/1/443/files/2017/12/Schneider-Anderson-et-al-PNAS-2017-1bnyk78.pdf#page=2). Bu sonuç, temasın değişimini süregelen temastan ayrı inceleme fikrini destekliyor. İki çalışmada türler ve yöntemler farklı.

**Model.** [İki kanal](src/BillAdaptation.cs) üç boyutlu gaga modelinin sabit ve esneyen bölümlerini izliyor. Bu bölgeler alt ve üst gagayla birebir örtüşmüyor. Bir bölge herhangi bir yem yüzeyiyle kesişiyorsa o bölgenin c girdisi bir, diğer durumlarda sıfır. A değeri, bu karşılaştırma için seçtiğimiz 40 milisaniyelik zaman sabitiyle c’ye yaklaşıyor. R = c − A sinyali temasta yükseliyor, ayrılmada eksiye geçiyor. Durum aynı kaldıkça sinyalin büyüklüğü azalıyor. Aynı bölgede bir taneden diğerine geçmek girdiyi değiştirmeyebiliyor.

[Panelde eylemin üzerine gelince](src/CareReading.cs) gözlenen bir değişimden sonra sinyalin tahmini aralığı görünüyor. Çizgi, o kanalda henüz değişim gözlenmediğini gösteriyor. Değerler birimsiz. Bunlardan basıncı veya sinir hücrelerinin ateşleme hızını çıkaramıyoruz. [Kayıt](src/BillSense.cs) oturumla sınırlı.

## Dengede geçen altmış saniye

[Sayısal örnekte](tests/BalancedExposureChecks.cs) bir kilogramlık referans kütle için oksijen akışından 4 W güç elde ediyoruz. İş, kuru ısı kaybı ve buharlaşma sırasıyla 0,5, 1,5 ve 2 W götürüyor. İçme ve metabolizma saniyede 0,25 ve 1 mg su sağlıyor. Diğer kayıplar ve buharlaşma saniyede 0,25 ve 1 mg su götürüyor. İki net hız da tam sıfır. Bu değerleri ikili sistemde tam gösterilebildikleri için seçtik. Herhangi bir türe ait ölçüm kullanmadık.

[Önceki hesap](https://github.com/ilginbek-rgb/ilginbek-rgb/blob/616b5ce1e1571370178ebff1e0c6256c694847a3/jako-juli/jako/src/HeatWaterBalance.cs) birikmiş toplamları birbirinden çıkarıyordu. 10 Hz’de iki dengedeki sapma da kendi biriminde 10⁻¹²’den küçüktü. Yine de sayıların işaretlerine bakınca 60 saniyenin 43,7’sinde ısı birikimiyle su açığı birlikte görünüyordu. En uzun kesintisiz süre 40,9 saniyeydi. On örnekleme hızının sekizinde böyle bir hata görüldü.

[Yeni hesap](src/HeatWaterBalance.cs) her aralıkta yönlerine göre akış hızlarını topluyor, sonucu süreyle çarpıyor ve yuvarlamadan kalan farkı koruyor. [Ölçümü `-Balanced` ile çalıştır](tests/Measure-Oxygen.ps1). 1, 4, 10, 20, 25, 30, 50, 60, 100 ve 120 Hz’de ortak süre sıfır. 10 Hz’de net hızları +2⁻³⁵ W ve −2⁻³⁵ mg/s yapınca 60 saniyenin tamamı ölçülüyor. Küçük farkları silen bir eşik yok. Girdiler yine de yuvarlanabilir. Bu hesap canlı oturumdan bağımsız.

## Tek tane mi birkaç tane mi

[Lessner ve çalışma arkadaşları](https://pubmed.ncbi.nlm.nih.gov/37253450/) iki Afrika grisinin üst ve alt gagasındaki papillaları ve bunlarla ilişkili sinirleri inceledi. Bu anatomik veriler bir kuşun belirli bir yem tanesini nasıl ayırt ettiğini açıklamıyor.

[Modeldeki](src/Plumage.cs) gaga üçgenlerinin bir bölümü sabit, bir bölümü [çene hareketiyle](src/GreyMesh.cs) esniyor. İki bölge birleşim çizgisinde birbirine değiyor. Bir tane, çenelerin arasında kalmadan bu çizgide iki bölgeyle de kesişebilir. [Gaga duyusu](src/BillPatch.cs) kesişmeleri görünür her tane için ayrı sayıyor. Pelet tabakasını ayrıca izliyor. Aynı üç boyutlu şeklin farklı konumlardaki kopyaları ayrı taneler sayılıyor.

[Kısa süreli bellek](src/BillSense.cs) ölçüm dizisinin her örneğinde gaganın en az bir bölgesiyle kesişmiş taneleri tutuyor. Aynı andaki ikinci okuma ilkini düzeltiyor. Ayrılma, doluluğun değişmesi, ayrıntı eksikliği veya 100 milisaniyeyi aşan boşluk karşılaştırmayı kesiyor. [Panelde](src/CareReading.cs) örneklerin kapsadığı süre ve kalan ortak tane sayısı görünüyor. Belirli bir taneyi kaptan kursağa kadar henüz izleyemiyoruz.

## Altı saniyenin iki farklı dağılımı

[Bedensel dengeleri hesaplarken](src/HeatWaterBalance.cs) başlangıca göre vücutta biriken ısı pozitifken vücut suyunun başlangıç düzeyinin altında kaldığı süreyi izliyoruz. Toplam süre aradaki kesintileri gizleyebiliyor. Artık devam eden kesintisiz süreyi ve şimdiye kadarki en uzun süreyi de tutuyoruz.

| Birer saniyelik yedi adım | Toplam örtüşme | En uzun bölüm | Örtüşmede ısı integrali | Örtüşmede su açığı integrali |
|---|---:|---:|---:|---:|
| `+00-0+-` | 6 sn | 4 sn | 4 J·sn/kg | 4 mg·sn/kg |
| `+0-0+0-` | 6 sn | 3 sn | 4 J·sn/kg | 4 mg·sn/kg |

[Bu hesap örneğinde](tests/JointRunChecks.cs) +, 0 ve − işaretleri r için 1, 0 ve −1 anlamına geliyor. Her saniye kilogram başına 1 mL oksijenden 4 J enerji ve 1 mg su elde edildiğini varsaydık. 1 mg su buharlaşırken 2 J ısı taşıyor. Kuru ısı kaybı 2 − r J, içilen su 1 − r mg, diğer su kaybı 1 mg. Dışarıya yapılan iş ve besinle alınan su sıfır. Depolanan ısı r J, vücut suyu −r mg değişiyor.

Sayıları hesap denetimi için seçtik. [Williams’ın Dune Lark çalışmasındaki](https://the-eis.com/elibrary/sites/default/files/downloads/literature/Heat%20production%20and%20evaporative%20water%20loss%20of%20dune%20larks%20from%20the%20Namib%20desert.pdf#page=3) dönüşüm katsayıları farklı. Burada Afrika grisi için ölçülmüş bir eşik yok.

Her adımda akışları sabit alıp iki dengeyi adım içinde doğrusal hesaplıyoruz. İkisinden biri başlangıç düzeyine bir anlığına dönerse süre kesiliyor. Eksik veri süreyi belirsiz bırakabiliyor. Yedi adımın 2.187 olası dizisinde bir saniyelik ve çeyrek saniyelik hesaplar bağımsız işaret kontrolüyle uyuştu. [`-Runs` seçeneği](tests/Measure-Oxygen.ps1) tablodaki iki örneği veriyor. Bu hesap çevrimdışı çalışıyor. Su içme veya dinlenme kararı üretmiyor.

## Ortak oksijen hacmi

Yapay bir zaman aralığında oksijen tüketimini (V) 10–12 mL/kg alıyoruz. Dışarıya yapılan işi, ısı depolamayı, içilen suyu, yemden gelen suyu, diğer su kayıplarını ve vücut suyundaki değişimi sıfır varsayıyoruz. Yalnız kuru ısı kaybı (Q) değişiyor. [Williams’ın Dune Lark çalışmasındaki dönüşüm katsayılarını](https://the-eis.com/elibrary/sites/default/files/downloads/literature/Heat%20production%20and%20evaporative%20water%20loss%20of%20dune%20larks%20from%20the%20Namib%20desert.pdf#page=3) kullanıyoruz. Su üretimi katsayısı yağların parçalanmasına dayanıyor. Bu örnekte Afrika grisine ait bir ölçüm kullanmıyoruz.

Buharlaşan su (E) mg/kg cinsinden ifade edildiğinde iki denklem elde ediyoruz. 20,08 V = 2,427 E + Q ve E = 0,528 V. Her denkleme ayrı bir oksijen hacmi seçme imkânı verirsek aralıklar kesişse bile [ortak hesapta](src/HeatWaterBalance.cs) çözüm bulunmayabilir.

| Q (J/kg) | Ayrı aralıkların kesişimi (mg/kg) | Ortak V ile buharlaşma (mg/kg) |
|---|---:|---:|
| 186,238 | 6,000–6,336 | Çözüm yok |
| 200,8 | 5,280–6,336 | 5,640 |
| 198–202 | 5,280–6,336 | 5,561–5,674 |

İlk satırda denklemler yalnızca yaklaşık 9,91 mL/kg değerinde uyuşuyor. Bu değer seçtiğimiz aralığın dışında. [Bağımsız kontrol](tests/SharedOxygenChecks.cs) 4.000 yapay örneği tam sayılarla tarıyor. [Verileri `-Shared` ile çıkarabilirsiniz](tests/Measure-Oxygen.ps1). Eksik sınırlar açık kalıyor. Bu hesap Jako’dan ayrı çalışıyor ve susama sinyali üretmiyor.

## Temas boyunca en yüksek ölçüm

[Afrika grisi üzerinde yapılan anatomi çalışması](https://doi.org/10.2460/ajvr.23.03.0059) üst ve alt gaganın kesici kenarlarının altında papillalar bulunduğunu gösteriyor. [Ölçülen uzunluklardan](body-evidence.md) yola çıkarak modeldeki kesişmeyi basınca veya sinir tepkisine çeviremiyoruz.

[Algılayıcı](src/BillSense.cs) kendi kabında kesişme gördükçe o dizideki en yüksek [dikey mesafeyi](src/BillClearance.cs) tutuyor. Aynı görüntünün tekrarlanması değeri artırmıyor. Aynı andaki düzeltme önceki ölçümün yerine geçiyor. Yüzeyler ayrıldığında, doluluk değiştiğinde veya ölçüm kesildiğinde bir sonraki kesişmeyle yeni bir karşılaştırma başlıyor. [Bakım paneli](src/CareReading.cs) en yüksek değeri kabın dış çapına oranlıyor.

Bu değer duruşa ve çizilen yem yüzeylerine bağlı. Kursağa aktarım ayrı hesaplanıyor. İki çene arasındaki bir parça da ölçüme katkıda bulunabilir. Bu sinyal baş hareketini yönetmiyor.

## Gaganın yeme değdiği bölge

[Lessner ve ekibi](https://doi.org/10.2460/ajvr.23.03.0059) Afrika grilerinin gagasındaki kesici kenarlar boyunca papillalar gözlemledi. Bir nokta bu bölgenin çok azını kapsıyor. [Modelde](src/BillPatch.cs) 144 sabit ve 437 hareketli üçgeni izliyoruz. Üç köşenin de başlangıçta [gaga sınırları](src/HeadContact.cs) içinde olması gerekiyor. Aynı üçgenler daha sonra çeneyi, düzeltilmiş boyun konumunu ve gövdeyi izliyor. Bu sayılar çizim geometrisine ait. Alıcıların sayısı ya da duyarlılığı hakkında bilgi vermiyor.

[Algılayıcı](src/BillSense.cs) iki örnek arasında gaga ucunun geçtiği yolu ve her örnekte gaga yüzeyinin yemle kesişip kesişmediğini ayrı tutuyor. Kesişme olmayan son örnek ile kesişme gördüğümüz ilk örnek arasına bir başlangıç aralığı koyuyoruz. Aynı durum sürdükçe bu aralık değişmiyor. Kap doluluğu değişirse, ölçüm eksikse veya ara 100 ms’yi aşarsa kesintinin iki yanından başlangıç zamanı çıkarmıyoruz.

[Bakım paneli](src/CareReading.cs) iki ölçümü de kursağa aktarımdan ayrı gösteriyor. Aktarımla yalnızca o sırada zaten elde bulunan ölçümler karşılaştırılıyor. Bu algılayıcı hareketi veya aktarımı yönetmiyor. Yüzeylerden basıncı ya da yutmayı çıkaramıyoruz.

## Üst gagada bir nokta

[Lessner ve ekibi](https://doi.org/10.2460/ajvr.23.03.0059) Afrika grilerinin üst ve alt gagasının kesici kenarlarında sinir içeren papillalar tanımladı. [Anatomi bulguları](body-evidence.md) gaganın kendisini incelemek için dayanak sağlıyor. Kuşun nasıl tepki vereceğini göstermiyor.

[Algılayıcı](src/BillSense.cs) boyun, gövde ve son konum düzeltmelerinden sonra [tek bir noktayı](src/Plumage.cs) izliyor. İki duruş arasındaki düz çizgiyi kendi kabında bulunan yemin üçgenleriyle karşılaştırıyor. Ortak kenar bir kez sayılıyor. Yüzey boyunca kaymak yeni bir kesişme oluşturmuyor. Çelik kap ve gagada çizilen tane hesaba katılmıyor. Doluluk değiştiğinde yeni bir çizgi başlıyor. 100 ms üzerindeki boşluk kaydı kesiyor. Bunlar model tercihleri.

Bu sürümde bakım panelinde güncel eylemin üzerine gelince [son kesişme ve ölçüm aralığı](src/CareReading.cs) görünüyor. Kursağa aktarılan toplam miktar arttığında, o adımda biten bir saniyede daha önce ölçülmüş bir kesişme olup olmadığına bakılıyor. Sonradan gelen sinyal geriye dönük kanıt sayılmıyor. Kesişme tek başına kavrama, yutma, besin emilimi ya da kuvvet ölçümü anlamına gelmiyor. [Hareket döngüsü](src/FeedingPose.cs) ve [yem aktarımı](src/Life.cs) bu sinyalden bağımsız çalışıyor.

## Her parmakta basıncın ilk artışı

[Johansson ve Birznieks](https://doi.org/10.1038/nn1177) insan parmak ucundaki duyu sinirlerinin ilk atımları arasındaki zaman farklarının kuvvet yönü ve temas yüzeyinin şekli hakkında bilgi taşıdığını gösterdi. Bizim örneğimiz ayaktaki aktarım hücrelerinin yapay atımlarını kullanıyor. Afrika grileri için karşılık gelen zaman ölçümleri elimizde yok. 1 ms adım ve 125 ms tahmin süresi model tercihleri.

250 ms boyunca basınç artışı atımı gelmezse sonraki ilk artışın ölçüldüğü örnekte sinyal veren parmaklar bir grup oluşturuyor. [Bellek](src/ToeSequence.cs) diğer her parmak için 1’den 125. milisaniyeye kadar her adımda ilk artış atımının o ana dek gelmiş olma olasılığını hesaplıyor. Kareli hatayı parmaklar ve zamanlar üzerinden ortaladıktan sonra belleği bir kez güncelliyoruz. Tekrarlar ikinci bir olay sayılmıyor. Atımsız tamamlanan süre hesaba katılıyor. Ölçüm kesilirse yarım olay iptal ediliyor. [Panel](src/CareReading.cs) zamanlama hatasını ve süre sonundaki hatayı ayrı gösteriyor. Ara değerler örnekleme aralığına bağlı. [Zamanlama karşılaştırmasına bak](research.tr.md#yalnızca-gecikmeyi-değiştirince).

## Tek kayıp için iki sınır

[`-Coupled` ile hesapla](tests/Measure-HeatWater.ps1). [Hesap](src/HeatWaterBalance.cs) aynı günün enerji ve su bütçelerinin izin verdiği buharlaşma aralıklarını kesiştiriyor. [490 g referansı](body-evidence.md) yalnız birim dönüşümünde kullanılıyor. [2,4 J/mg katsayısı](https://doi.org/10.1242/jeb.229930) başka papağan türleriyle yapılan çalışmadan geliyor. Aşağıdaki akışların tamamı yapay.

Ortalama gücü 2 W, dış işi ve net ısı depolamasını sıfır varsayalım. Günlük toplam su kazanımı 50–55 g, diğer kayıplar 20–25 g, vücuttaki su değişimi −2 ile +1 g arasında. Su dengesi 24–37 g buharlaşmaya izin veriyor. Kuru ısı kaybı 1–1,5 W ise ısı hesabı 18–36 g veriyor. Kesişim **24–36 g**. Yalnızca kuru kaybı 1,5–1,75 W yapınca ısı hesabı 9–18 g veriyor. Artık kesişim yok. Bu, varsayımlar arasında çelişki olduğunu gösteriyor. Suyun nereden kaybolduğunu söylemiyor. Boş sınırlar bilinmiyor. Kesişim olması da bütün girdilerin birlikte gerçekleşebileceğini kanıtlamıyor.

## Suyun izini sürmek

[Sekiz Afrika grisi](body-evidence.md) P15 yemiyle günde ortalama 52 mL su içti. Toplanan dışkıdaki %74,3 su bir oran. İki ölçüm de deriden ve solunumdan ne kadar su kaybedildiğini göstermiyor. Dışkı tepside kururken buharlaşan su kuşun vücudundan ısı çekmiyor.

[Isı hesabı](src/HeatWaterBalance.cs) metabolik enerjinin üst sınırından dış iş, kuru ısı kaybı ve depolanan ısı değişiminin alt sınırlarını çıkarıyor. Kalanı, birim su kütlesini buharlaştırmak için gereken ısının pozitif alt sınırına bölünce buharlaşma için bir üst sınır elde ediyoruz. Eksik veri varsa sonuç bilinmiyor. Çelişen girdiler hata veriyor.

[`-Bounds` ile hesapla](tests/Measure-HeatWater.ps1). Referans kütle 490 g. [Cooper ve ekibinin iki başka papağan türünde](https://doi.org/10.1242/jeb.229930) kullandığı dönüşüm 2,4 J/mg. Kuşun tamamı için günlük ortalama gücü 2 W, dış işi ve net ısı depolamasını sıfır varsaydık. Bu güç bir ölçüm değil. Kuru yolla en az 1 W kaybediliyorsa buharlaşma en fazla 36 g/gün olur. Alt sınırı sıfıra indirirsek üst sınır 72 g/güne çıkar. Günde 20 ve 40 g buharlaşma için gereken kuru ısı kaybı sırasıyla 1,444 ve 0,889 W. İkisi de dengeyi sağlıyor. Ayırmak için aynı güne ait metabolik güç ve kuru ısı alışverişi verisi gerekir. Kısa bir dinlenme ölçümü tüm günü temsil edemez.

[`-Overlap` ile zamanlamayı karşılaştır](tests/Measure-Oxygen.ps1). Sekiz saniyelik iki yapay örnekte depolanan ısı üç saniye boyunca saniyede 2 J/kg artıp aynı hızla azalıyor. Su açığı iki saniye boyunca saniyede 2 mg/kg artıp aynı hızla azalıyor. Su açığını bir saniye geciktirince toplam alanlar (18 J·s/kg ve 8 mg·s/kg) ve dört saniyelik ortak süre korunuyor. O dört saniyedeki ısı alanı 14’ten 16 J·s/kg’a çıkıyor. Her iki koşulun da sağlandığı kısmı ayrı hesaplıyoruz. Bu hesaplar susama ve beslenme kararlarını etkilemiyor.

## Bir parmağa iki giriş

[Alex nesne çiftlerinin özelliklerini karşılaştırıyordu](https://doi.org/10.1901/jeab.1988.50-553). [Beşinci bölümden](https://ereader.perlego.com/1/book/1812692/11) bazı özellikleri sabit tutup diğerini değiştirme fikrini aldık. Burada simülasyondaki dokunma sinyallerinin nasıl birleştiğine baktık.

[Denemede](tests/ReleaseChecks.cs) iki temas noktasının yükü bir saniye boyunca 0,8 model biriminde kaldı. Son 250 ms içinde iki düzende de aynı zaman ve ağırlıklarla 72 atım ulaştı. Etkinliğe bağlı toparlanma modelinde iki giriş aynı parmağa gidince sonraki hücre eşiği 18 kez aştı. Girişler iki parmağa dağılınca iki hücre de eşiğin altında kaldı. Sabit hızlı model iki düzende de çıkış üretmedi. Aynı parmakta saniyede 10 ve 40 ölçümle sonuç değişmedi. Panel iki çıkış sayısını ayrı gösteriyor. Bu sayılar hareketleri yönetmiyor. [Seçilen eşik ve zaman sabitlerine](src/PlantarAfferents.cs) bağlı bu sonuçlardan gerçek bir papağanın dokunma hassasiyetini çıkaramayız.

## Süre ve birikim

[Ayrı hesap](src/HeatWaterBalance.cs) başlangıç değerinin üstünde kalan ısının ve altında kalan suyun zaman içindeki alanlarını, bir de iki durumun birlikte sürdüğü saniyeleri ölçüyor. Her doğrusal aralığı sıfırı geçtiği yerden bölüyor. Isı bilgisi eksikse su alanı hesaplanabiliyor, ortak süre belirsiz kalıyor.

[Hesabı `-Area` ile çalıştır](tests/Measure-Oxygen.ps1). Artı işaretli sürelerde ısı birikim hızı +3 W/kg, su değişimi −2 mg/(s kg). Eksi işaretli sürelerde iki hızın da yönü tersine dönüyor. İki yapay geçmiş de sıfırda bitiyor. İkisinde de en yüksek ısı değişimi +12 J/kg, en düşük su değişimi −8 mg/kg. İki koşul 12 saniye birlikte sürüyor.

| İşaretli süreler, saniye | Isı alanı (J·s/kg) | Su açığı alanı (mg·s/kg) |
|---|---:|---:|
| +4 −2 +2 −4 | 84 | 56 |
| +4 −1 +1 −1 +1 −4 | 90 | 60 |

İkinci örnek tepeye yakın daha uzun zaman geçiriyor. Alanlar sürecin seyrini anlatıyor, sağlık eşiği vermiyor. [Muhabbet kuşu ölçümlerini](body-evidence.md#oxygen-and-evaporation) bu yapay hızlardan ayrı tutuyoruz.

## Bir atım dizisinden sonra toparlanma

Yakın geçmişte gelen atımlar bir bağlantının toparlanmasını hızlandırabilir mi? [MacLeod ve Horiuchi](https://pubmed.ncbi.nlm.nih.gov/21409439/) tavuk embriyosunun işitme sisteminde kesişen toparlanma eğrileri gözledi. Bu bulgudan yola çıkarak benzer bir soruyu simülasyondaki basınç algılayıcısı için sorduk. Afrika grisinin ayağına özgü bir ölçümümüz yok.

[İkinci hesapta](src/PlantarAfferents.cs) her atım, kendi sinir ucundaki etkinliği **iletimden sonra** bir birim artırıyor. Etkinlik 40 ms zaman sabitiyle sönüyor ve sürdüğü sürece toparlanmayı hızlandırıyor. İki model aynı atımları alıyor. Komşu sinir uçları birbirinden bağımsız toparlanıyor. Panel son 250 ms için iki modelin ortalama ağırlıklarını ve çıkış sayılarını ayrı gösteriyor.

## Son toplamın gizlediği fark

[Denge hesabı](src/HeatWaterBalance.cs) artık başlangıca göre depolanan ısının en yüksek değerini, su değişiminin en düşük değerini ve bu değerlere ilk ulaşılan anları tutuyor. Başlangıçtaki sıfırı da hesaba katıyoruz. Her aralıkta akış hızlarını sabit varsayıyoruz. Isı verisi eksikse en yüksek ısıyı bilemiyoruz ama suyun en düşük değeri hâlâ hesaplanabiliyor.

[Katsayıları](body-evidence.md) Williams’ın [1999 tarihli çalışmasından](https://doi.org/10.2307/1370011) aldık. İki yapay aralık da 12,5 saniye sürüyor. A’da oksijen tüketimi 10 mL/kg, içilen su sıfır. B’de oksijen tüketimi 5 mL/kg, içilen su 10 mg/kg. Her iki aralıkta da buharlaşmayla 10 mg/kg su ve kuru ısı aktarımıyla 150 J/kg enerji kaybediliyor.

| Sıra | Depolanan ısının en yüksek değeri | Su değişiminin en düşük değeri |
|---|---:|---:|
| Önce A sonra B | 12,5 saniyede +26,53 J/kg | 12,5 saniyede −4,72 mg/kg |
| Önce B sonra A | Başlangıçta 0 J/kg | 25 saniyede −2,08 mg/kg |

İki sırada da sonunda metabolik enerji 301,2 J/kg, depolanan ısı −47,34 J/kg ve su değişimi −2,08 mg/kg. [Ölçüm betiği](tests/Measure-Oxygen.ps1) `-Order` ile aralık sonlarını gösteriyor. Zamanlar ve akışlar yapay. Jako’nun susuzluk ve beslenme düzeni değişmedi.

## Oksijenden enerji ve su hesabı

[Denge hesabı](src/HeatWaterBalance.cs) aynı oksijen tüketiminden hem enerji hem metabolik su üretimini çıkarabiliyor. Aynı üretim ikinci kez girilirse hesabı reddediyor. Su katsayısı eksikse ısı hesabı yine yapılabiliyor. Buharlaşmayı bilmiyorsak iki net sonuç da belirsiz kalıyor.

[Williams’ın çalışmasında](https://doi.org/10.2307/1370011) dinlenme hâlindeki kuşlar için kullanılan katsayılar arasında yağların parçalanmasına dayalı bir su verimi var. [Yapay örnekte](body-evidence.md) 10 mL/kg oksijen tüketimi 200,8 J/kg enerji ve 5,28 mg/kg su üretimine karşılık geliyor. Kuru ısı kaybı 150 J/kg, buharlaşmayla kaybedilen ısı 24,27 J/kg. Böylece **26,53 J/kg ısı depolanırken 4,72 mg/kg su kaybediliyor**. Kayıplar aynı kalır ve oksijen tüketimi yarıya inerse sonuçlar −73,87 J/kg ve −7,36 mg/kg oluyor. Bu verilerden Afrika grisinin ihtiyacını çıkaramayız. [Yedi örneği](tests/Measure-Oxygen.ps1) karar sisteminden ayrı hesapladık.

## Su nereden geliyor

Yapay bir zaman aralığında içilen sudan 3,75 mg/kg, yemin neminden 1,25 mg/kg, oksitlenme yoluyla da 6,675 mg/kg su geliyor. Kayıp 70 mg/kg olunca net değişim −58,325 mg/kg. Hiç su içilmediğini biliyorsak sonuç −62,075 mg/kg oluyor. İçilen miktarı bilmiyorsak toplamı hesaplayamıyoruz. Enerji akışlarıyla buharlaşmayı sabit tuttuğumuz için üç hesapta da depolanan ısı 262,5 J/kg.

Oksitlenen her gramdan ne kadar su çıkacağına ilişkin varsayımlar [gece papağanı modelinden](https://doi.org/10.1186/s40665-016-0027-y) geliyor. [Beş örnekteki](body-evidence.md) hızları hesap için biz seçtik. Afrika grisine özgü bir ölçümümüz yok. Aynı suyu iki kez saymamak için hesap ya toplamı ya da tek tek kaynakları kabul ediyor. Jako’nun susuzluk düzeyi, yem seçimi ve su içme kararı değişmedi.

## Aynı ısınma, farklı su kaybı

12,5 saniyelik iki yapay örnekte model 262,5 J/kg ısı depoluyor. İkinci örnekte buharlaşma dışındaki ısı kaybı 12 W/kg azalırken buharlaşma 5 mg/(kg s) artıyor. 2,4 J/mg katsayısıyla bu iki değişim ısı hesabında birbirini dengeliyor. Buna rağmen vücut 62,5 mg/kg daha fazla su kaybediyor. Buharlaşma dışındaki ısı alışverişi eksikse su hesabı korunuyor, depolanan ısı belirsiz kalıyor. [Hesapta](body-evidence.md) tepeli toygar çalışmasındaki özgül ısı varsayımını yapay akışlardan ayrı tuttuk. Bu verilerden Afrika grisi için sıcaklık çıkarmıyoruz.

**Zamanlama.** [Zeigler ve Miller](https://doi.org/10.1037/h0077169), güvercinlerin trigeminal sinir sisteminde elektrikle uyarılan sekiz dokunma biriminde en kısa yanıt sürelerinin ortalamasını 0,6 ms olarak bildirdi. Ölçüm yeri ve uyarı biçimi farklı olduğundan bu sayıyı papağan parmağına aktarmadık. [Tahminin başlangıcını](src/ToeSequence.cs#L53-L82) ölçümün programa ulaştığı an belirliyor. 1 ms’lik ızgara 0,6 ms’lik aralığı ayırt edemez.

## Buharlaşan su ve ısı

[McWhorter ve arkadaşları](https://doi.org/10.1242/jeb.168930), iki papağan türünde hızlı soluma başlamadan hemen önce ve başladıktan sonra dinlenme metabolizmasını ve buharlaşmayı inceledi. [Hesapta](body-evidence.md#whole-birds--ganze-vögel--kuş-başına-değerler) makalenin 2,406 J/mg dönüşüm katsayısını ve örnek olarak seçtiğimiz 60 saniyeyi kullandık. Pembe kakadularda ortalama 2,51 W soğutma gücü bu süre içinde yaklaşık 62,59 mg suya karşılık geliyor. Vücut kütlesi ortalaması yedi kuştan, güç karşılaştırması dört kuştan geliyor. Kuş başına değerleri koruduk. Depolanan ısı ve net su değişimi belirsiz kaldı. Aynı ölçüme ait kütle biliniyorsa [model](src/RestingExchange.cs) kilogram başına değerlere geçebiliyor.

**Duyusal zamanlama.** [Bengal ispinozlarında yapılan bir çalışmada](https://pmc.ncbi.nlm.nih.gov/articles/PMC5003256/) işitsel yanıtın zirvesi heceler arasındaki süreyle ilişkiliydi. Üçüncü şekilde üç kuştan 27 kayıt noktası ve altı geçiş inceleniyor. [Parmak tahmininde](src/ToeSequence.cs) olay sırasını dikkate almak farklı duyular arasında kurduğumuz bir benzetme. Çalışma Afrika grilerinin dokunma zamanlamasını vermiyor. Sessizlik süresini, tahmin aralığını ve geçmişin ağırlığını model için seçtik.

## Su hangi yoldan kayboluyor

İki kuş aynı miktarda su buharlaştırsa bile derinin payı farklı olabilir. [Hesap](src/HeatWaterBalance.cs) yalnızca toplam ölçümle çalışabiliyor. Toplam sıfırdan büyükse iki yolun payı bilinmiyor. Sadece deriden kayıp ölçülmüşse o değer korunuyor, toplam belirsiz kalıyor. Toplamla birlikte bir bileşen daha girilirse hesap hata veriyor. Böylece aynı kaybı ısı ve su dengesinden iki kez düşmüyoruz.

[Tabloda](body-evidence.md) muhabbet kuşlarındaki model tahminini, ak kanatlı güvercinlerde iki bölmeden alınan düzeltilmiş ölçümlerden ayrı tuttuk. En yüksek hava sıcaklığında sıcağa alışmış güvercinler ortalama olarak deriden daha çok, solunumla daha az su kaybetti. [Araştırmacılar](https://doi.org/10.1242/jeb.00757) bu sıcaklıkta toplam buharlaşmada gruplar arasında istatistiksel olarak anlamlı bir fark bulmadı. Bu verilerden Afrika grisine özgü katsayılar, tüylerin ayrı payı veya Jako’nun susuzluk düzeyi çıkarılamaz.

**Dokunma.** [Güvercin talamusunda](https://pubmed.ncbi.nlm.nih.gov/8817267/) kaydedilen 459 birimin 429’u bedensel uyaranlara yanıt verdi. En küçük alıcı alanlar ayak parmaklarındaydı. Özet, parmaklara özgü birim sayısını vermiyor. Beyindeki yerleşim, vücuttaki konumu ancak sınırlı ölçüde yansıtıyordu. [Her parmağın zaman bilgisini saklamak](research.tr.md#aynı-toplam-iki-parmak) bir tasarım tercihi. Aktarım hücrelerinin sayısı ve gecikmeleri model varsayımı.

## Bir su akışı, iki denge

[Çevrimdışı hesap](src/HeatWaterBalance.cs) vücut kütlesinin kilogramı başına enerji ve suyu izliyor. Her aralıkta buharlaşan suyun miktarını o aralığa ait buharlaşma ısısıyla çarpıyoruz. Metabolik enerjiden dışarıya yapılan işi, çevreye kuru ısı geçişini ve buharlaşmayla taşınan ısıyı çıkarınca depolanan ısıyı buluyoruz. Çevreden vücuda ısı geçişi de mümkün. Su değişimi için metabolik su dahil tüm girdilerden buharlaşmayı ve diğer kayıpları çıkarıyoruz. Eksik veri yalnız ona bağlı sonuçları belirsiz bırakıyor. Ölçülmüş sıfır geçerliliğini koruyor.

[İki yapay aralıkta](body-evidence.md) depolanan ısı +241,5 J/kg, su değişimi −15,75 mg/kg çıktı. Aralıkları 2.000 parçaya bölünce sonuçlar korundu. Yalnızca ikinci aralığın katsayısını 2,4’ten 2,0 J/mg’a düşürünce depolanan ısı +270 J/kg oldu. Su değişimi aynı kaldı.

**Diğer türlerle karşılaştırma.** [Eto ve arkadaşları](https://pmc.ncbi.nlm.nih.gov/articles/PMC5719167/) yedi muhabbet kuşunda dinlenirken ortalama buharlaşmayı 20 ve 30 °C’de sırasıyla 1,28 ± 0,067 ve 2,25 ± 0,086 mg/g/saat ölçtü. Belirsizlikler standart hata. [Tucker](https://doi.org/10.1242/jeb.48.1.67) iki başka muhabbet kuşuyla uçuşta buharlaşmayı ölçtü. Bildirdiği net kayıp diğer su akışlarını da içeriyor. Bu grupları birleştirmedik ve Afrika grisine değer atamadık. Depolanan ısı tek başına vücut sıcaklığını vermiyor.

## Afrika grilerinde doğrudan ölçülenler

| Kaynak | Bulgular | Açık kalan soru |
|---|---|---|
| [Olkowicz ve ark. · S1, S4](https://doi.org/10.1073/pnas.1517131113) | İncelenen iki *Psittacus erithacus* beyninde ortalama kütle 8,827 g, nöron sayısı yaklaşık 1,566 milyardı. Yaklaşık 1,148 milyarı telensefalonda, 387 milyonu beyincikteydi. | Bu sayılardan tek tek sinapsları, hücre tiplerini ve deneyimle gelişmiş bağlantıları çıkaramayız. |
| [Chakraborty ve ark. · 15–17](https://doi.org/10.1371/journal.pone.0118496) | İncelenen Afrika grisinde ses üretimiyle ilgili NLC ve AAC bölgelerinde çekirdek ve onu çevreleyen kabuk yapısı görüldü. | Bölge sınırları bağlantı güçlerini vermiyor. [Ses üretimi sırasında kaydedilen nöron etkinliği](https://doi.org/10.1038/s41586-025-08695-8) muhabbet kuşlarına ait. |
| [Nap ve ark.](https://pubmed.ncbi.nlm.nih.gov/18670914/) | EKG çalışmasındaki 45 Afrika grisinden 31’i anestezi altındaydı. Ortanca kalp hızı ölçüm koşuluna göre değişti. | Jako’nun rahatsız edilmeden dinlenirken veya uyurken kalp hızının kaç olması gerektiğini buradan belirleyemeyiz. |
| [Beekmans ve ark.](https://doi.org/10.1016/j.applanim.2023.105986) | Analize alınan on kuşta yem arama ve işleme süresi kontrol koşulunda günde ortalama 121 dakika, iki görevin birleştiği koşulda 234 dakikaydı. | Süre tek başına alınan enerjiyi göstermiyor. Bu sayılar bir besleme takvimi belirlemiyor. |

## Başka kuşlardan öğrenebildiklerimiz

- **Ayak yapısı.** [21 türü karşılaştıran çalışma](https://pubmed.ncbi.nlm.nih.gov/33098345/) deriyle iskeletin kavramaya birlikte katkıda bulunduğunu gösteriyor. [Jako’nun 24 ölçüm noktası](src/PerchContact.cs#L128-L153) parmak geometrisinden geliyor. Afrika grisinde alıcı hücrelerin yoğunluğunu bilmiyoruz.
- **Dokunma.** [Tavuk ayak bileğinde](https://pubmed.ncbi.nlm.nih.gov/1436491/) hem hızlı hem yavaş uyum gösteren duyu yanıtları var. [Ördek gagasındaki sinir uçları](https://doi.org/10.7554/eLife.84179) temasın değiştiği evrelerde yanıt veriyor. [Hücre akımı ölçümlerinde](https://doi.org/10.1073/pnas.1708793114) farklı sönüm süreleri görülüyor. Tür, doku ve ölçülen büyüklük farklı olduğu için yalnızca bu nitel ayrımı kullandık. Zaman sabitlerini model için seçtik.
- **Denge.** [Hareketli destek üzerindeki güvercinler](https://doi.org/10.3389/fnins.2017.00551) dönme ile doğrusal yer değiştirmeyi farklı biçimlerde dengeledi. İleride bu iki durumu ve desteğin hareketiyle duruşun değişmesi arasındaki gecikmeyi ayrı incelemek gerekiyor.
- **Uçuş ve ısı.** [Sultan papağanlarında uçuşun enerji maliyeti](https://pubmed.ncbi.nlm.nih.gov/20675549/) hıza göre doğrusal olmayan bir eğri izledi. [İki Avustralya papağanı türündeki ölçümler](https://pubmed.ncbi.nlm.nih.gov/29440360/) buharlaşmayla soğuma, su kaybı ve ısı arasındaki bağlantıyı gösteriyor. Fiziksel ölçek ve uygun bir model olmadan ekrandaki hızı watt cinsinden güce çeviremeyiz.
- **Uyku.** [Muhabbet kuşu uyku kayıtlarında](https://doi.org/10.1371/journal.pbio.3000929) farklı beyin durumları ayırt edildi. Yalnızca göz kapağına veya hareketsizliğe bakarak bu evreleri saptayamayız.

## Kaynak koddaki ilk devre

![Yük sabit kalırken artış kanalı susuyor. Yük kalkarken azalış kanalı etkinleşiyor.](plantar.svg)

Üstteki çizgi bir parmağın üç yastığına uygulanan, sıfır ile bir arasında değişen yapay yükü gösteriyor. Her sütundaki sayılar üç aktarım hücresinin 250 milisaniyedeki atım sayıları. Değerler [C# hesaplamasından](tests/PlantarAfferentFixture.cs) geliyor. Grafikte canlı kayıt kullanılmadı.

1. [Parmak geometrisi](src/BirdMotion.cs#L160-L185) 24 noktanın her biri için yükü hesaplıyor. Dalın ucunda yalnızca ahşabın üzerine denk gelen kısım hesaba katılıyor. Ölçüm eksikse sinyal kesiliyor. Sıfır ölçüldüğünde yastık üzerindeki yükün kalktığını biliyoruz.
2. Modelde dokunun şekil değişimi yükü izliyor. Daha yavaş değişen bir referans da dokuyu izliyor. Aralarındaki farkın işareti yükün artmasını ve azalmasını ayırıyor. Sürekli bası kanalı doğrudan doku değişimini alıyor.
3. [120 duyu hücresi](src/PlantarAfferents.cs) gelen sinyali biriktiriyor, eşiğe ulaştığında atım üretiyor. Kısa bir iletim gecikmesinden sonra sinapsın iletkenliği artıp zamanla sönüyor. 40 aktarım hücresinin her biri aynı parmakta, aynı kanala ait üç yastığın sinyalini alıyor.
4. Panelde ayak teması satırının üzerine gelince iki ayak için son kesintisiz 250 milisaniyedeki aktarım atımlarını ayrı görebilirsin. Paneli yeniden okumak süreyi ilerletmiyor. 125 milisaniyeyi aşan boşlukta yeni bir ölçüm penceresi gerekiyor.

**Varsayımlar.** Hesap adımı 1 ms. Doku ve referansın zaman sabitleri 12 ve 60 ms. Hücre zarının zaman sabiti 10 ms. Atımdan sonra hücre dört adım boyunca tekrar ateşleyemiyor. İletim 3 ms sürüyor. Sinaptik iletkenlik 12 ms zaman sabitiyle sönüyor. Sürekli bası kanallarının kazançları 24, 6 ve 2,25. İki değişim kanalının kazancı 12. Bu değerlerin hepsi model için seçildi. Devrenin karar, öğrenme, beslenme, uyku veya üremeye doğrudan bir çıkışı yok.

**Hangi veriler eksik?** Bilinen yükler ve örnekleme hızları altında dokunun şekil değişimini ve sinir etkinliğini gösteren bağımsız ölçümlere ihtiyacımız var. Önce aynı parametrelerin daha önce görmediğimiz bir yük değişimini öngörebildiğini göstermek gerekiyor. Aynı hayvanda aynı aralıkta alınmış ölçümlere hâlâ ihtiyaç var. Çevrimdışı hesap [mevcut beden durumundan](src/VitalState.cs) ayrı tutuluyor. Bu çalışmalardan bütün hücrelerin haritasını, Afrika grisinin eksiksiz bağlantı ağını veya bir kuşun bireysel anılarını çıkarmak mümkün değil.
