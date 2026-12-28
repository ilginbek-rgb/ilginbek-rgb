/**
 * Parameter definitions, part B: derived signals (hunger, thirst, satiety), meal and drink rules,
 * sleep, fatigue, health, affect, plumage, iris, life stages, diet quality.
 * The behaviour system reuses the `eat.*`, `drink.*`, `sleep.*` and `void.*` keys.
 */
import type { ParamDef } from '../types';
import { kz, v } from './paramDefsA';

const SRC_DIET =
  'VCA jako besleme rehberi: pelet %75–80, sebze %20–25, meyve ≤ %10, tohum çok az; kaynakların çoğu %60–80 pelet der. Hepsi uzman önerisidir, besleme denemesi yoktur; payların ağırlık mı hacim mi olduğu belirtilmez (model ağırlık kullanır). Arama özetleri';
const SRC_DEHYD =
  'Kuş yoğun bakım kaynağı (VIN): %5 su eksiği kısa deri kıvrımı ve kuru göz, %10 kalıcı deri kıvrımı ve hafif hipotermi, %15 derin halsizlik ve çöküş. Klinik tahminlerdir, deney eşiği değildir; eşik olarak kullanımı varsayım. Arama özetleri';

export const BIO_PARAMS_B: ParamDef[] = [
  /* ---- hunger, satiety, meals ---- */
  v('hunger.wEnergy', 0.55, 'ağırlık', 'Açlık sinyalinde kısa süreli enerji rezervi eksiğinin ağırlığı.'),
  v('hunger.wGut', 0.3, 'ağırlık', 'Açlık sinyalinde kursak ve mide boşluğunun ağırlığı.'),
  v('hunger.wFat', 0.6, 'ağırlık', 'Açlık sinyalinde yağ deposu eksiğinin (veya fazlasının) ağırlığı; uzun dönem kilo dengesini sağlar.'),
  v('hunger.gutFullG', 6, 'g', 'Kursak + mide içeriği bu kütleye ulaşınca boşluk bileşeni sıfır olur.'),
  v('hunger.fatDefMin', -0.5, 'oran', 'Yağ fazlası bileşeninin alt sınırı (iştahı azaltır).'),
  v('hunger.fatDefMax', 0.5, 'oran', 'Yağ eksiği bileşeninin üst sınırı.'),
  v('hunger.circMin', 0.8, 'çarpan', 'Gün içi beslenme ritminin en düşük çarpanı.'),
  v('hunger.circMax', 1.25, 'çarpan', 'Gün içi beslenme ritminin zirve çarpanı (sabah ve ikindi sonu). Yabani jakolarda sayısal sabah/akşam beslenme zirvesi bulunamadı; yalnız şafak ve alacakaranlıkta toplu tüneme ve ötme nitel olarak bilinir. İki zirveli eğri Meyer papağanına benzetmeyle varsayımdır.'),
  v('hunger.circPeak1AfterOnH', 0.75, 'sa', 'Sabah beslenme zirvesinin ışıklar açıldıktan sonraki zamanı.'),
  v('hunger.circPeak2BeforeOffH', 3, 'sa', 'İkindi beslenme zirvesinin ışıklar kapanmadan önceki zamanı.'),
  v('hunger.circWidthH', 1.5, 'sa', 'Beslenme zirvelerinin genişliği (Gauss standart sapması).'),
  v('hunger.illAppetiteMin', 0.6, 'çarpan', 'Sağlık koruyucu tabandayken iştah çarpanı (hastalıkta iştahsızlık).'),
  v('eat.startHunger', 0.19, '0..1', 'Açlık bu düzeyi aşınca kuş yemeye gitmek ister.'),
  v('eat.resumeSatiety', 0.4, '0..1', 'Tokluk bu düzeyin üstündeyken yeni öğüne başlanmaz.'),
  v('eat.stopSatiety', 0.95, '0..1', 'Kursak gerginliği hücrelerinin tam ateşlediği tokluk düzeyi; öğün bu düzeye varmadan ya da varınca, yeme kanalı susunca biter.'),
  v('eat.satietyCropFrac', 0.22, 'oran', 'Tokluğun 1 olduğu kursak doluluğu (kursak kapasitesine oranla).'),
  v('eat.interBitePauseS', 18, 's', 'Test yardımcısındaki (tests/helpers/scriptedBird.ts) elle yürütülen kuşun lokmalar arası duraklaması. Simüle edilen kuşun duraklaması bu sayıdan değil, motor devreden çıkar (neuro/motor.ts: yutulan lokmanın duyu hücreleri komutu baskılar; ortalaması bu sayıya göre ayarlandı).'),

  /* ---- thirst and drinking ---- */
  v('thirst.zeroDeficitFrac', 0.002, 'oran', 'Susuzluğun sıfır olduğu su eksiği (referans vücut suyuna oranla).'),
  v('thirst.spanFrac', 0.02, 'oran', 'Susuzluğun 0’dan 1’e çıktığı su eksiği aralığı.'),
  v('drink.startThirst', 0.3, '0..1', 'Susuzluk bu düzeyi aşınca susuzluk hücreleri ateşlemeye başlar: kuş su içmeye gitmek ister.'),
  v('drink.stopThirst', 0.02, '0..1', '"Susuzluk dindi" hücrelerinin tam ateşlediği düzey; içme buraya varmadan ya da varınca, içme kanalı susunca biter.'),
  v('drink.sipMl', 0.15, 'mL', 'Bir yudumda alınan su.'),
  v('drink.sipPeriodS', 1.5, 's', 'Test yardımcısındaki (tests/helpers/scriptedBird.ts) elle yürütülen kuşun bir yudumunun süresi. Simüle edilen kuşun yudumu bu sayıdan değil, motor devreden çıkar (neuro/motor.ts).'),

  /* ---- sleep and fatigue ---- */
  v('sleep.tauWakeH', 13.5, 'sa', 'Uyanıkken uyku baskısının 1’e yaklaşma zaman sabiti.'),
  v('sleep.sicknessGain', 2, 'kat', 'Hastalık tam iken uyanıkken uyku baskısının birikme hızına eklenen kat (yalnız hastalık; bitkinlik ve kalsiyum düşüklüğü değil): hasta beden uyku baskısını daha hızlı toplar, gündüz de kısa uykular gelir. Memelide IL-1 ve TNF NREM uykusunu artırır (Imeri ve Opp 2009), etkin evrede verilen LPS NREM uykusunu ~12 sa artırır (Kapás ve ark. 1998, özet); ayak tabanı iltihabı olan tavukta gündüz yavaş dalga uykusu artar (Putyora ve ark. 2023). Kuşta sayı yok; değer varsayım (V), tohum 3/4’te seçildi.'),
  v('sleep.tauSleepH', 8.6, 'sa', 'Uykuda uyku baskısının sıfıra inme zaman sabiti.'),
  v('sleep.darknessWeight', 0.5, 'ağırlık', 'Uyku eğiliminde karanlığın ağırlığı.'),
  v('sleep.circadianWeight', 0.15, 'ağırlık', 'Uyku eğiliminde günlük uyanıklık ritminin ağırlığı.'),
  v('sleep.circadianPeakOffsetH', 0.5, 'sa', 'Uyanıklık zirvesinin aydınlık dönemin ortasına göre gecikmesi.'),
  v('sleep.rampMin', 30, 'dk', 'Alacakaranlık ve şafak geçişlerinin süresi.'),
  v('sleep.onsetPropensity', 0.85, 'eğilim', 'Uyku eğilimi bu düzeyi aşınca kuş tünekte uykuya geçer.'),
  v('sleep.wakePropensity', 0.33, 'eğilim', 'Uyku eğilimi bu düzeyin altına inince uyanıklık hücreleri ateşlemeye başlar.'),
  v('sleep.lightWakeBonus', 0.12, 'eğilim', 'Tam aydınlıkta bu düzeye eklenen pay: ışık açılınca, kısa bir geceden sonra da uyanıklık hücreleri ateşler.'),
  v('sleep.wakeStressImpulse', 0.3, '0..1', 'Bu büyüklükten fazla ani stres uyuyan kuşu uyandırır.'),
  v('sleep.defaultLightsOnH', 7, 'sa', 'Varsayılan ışık açılma saati.'),
  v('sleep.defaultLightsOffH', 20, 'sa', 'Varsayılan ışık kapanma saati (11 saat karanlık). Papağanların 10–12 saat karanlığa ihtiyaç duyduğu yalnız bakım önerisidir; kontrollü çalışma bulunamadı.'),
  v('fatigue.flightPerMin', 0.25, '1/dk', 'Uçuşta kas yorgunluğunun dakikadaki artışı.'),
  v('fatigue.locomotionPerMin', 0.017, '1/dk', 'Yürüme ve tırmanmada kas yorgunluğunun dakikadaki artışı.'),
  v('fatigue.recoveryTauMin', 10, 'dk', 'Dinlenirken kas yorgunluğunun azalma zaman sabiti.'),
  v('fatigue.restThreshold', 0.8, '0..1', 'Yorgunluk bu düzeye varınca yorgunluk hücreleri tam ateşler: keşif kanalı bütünüyle baskılanır, kuş konup dinlenir.'),

  /* ---- health ---- */
  v('health.floor', 0.15, '0..1', 'Sağlık göstergesinin koruyucu tabanı (v1’de ölüm yok; hastalık davranışı görünür).'),
  v('health.wNutrition', 0.45, 'ağırlık', 'Genel sağlıkta beslenme durumunun ağırlığı.'),
  v('health.wHydration', 0.35, 'ağırlık', 'Genel sağlıkta su durumunun ağırlığı.'),
  v('health.wHygiene', 0.1, 'ağırlık', 'Genel sağlıkta ortam temizliğinin ağırlığı.'),
  v('health.hygieneFreeLevel', 0.5, '0..1', 'Ortam temizliği bu düzeyin üstündeyken sağlığı etkilemez (günlük temizlenen bir ortamda bir günlük, kurumakta olan dışkı); altında doğrusal olarak 0’a iner.'),
  v('health.wSleep', 0.1, 'ağırlık', 'Genel sağlıkta uyku yeterliliğinin ağırlığı.'),
  v('health.wStress', 0.1, 'ağırlık', 'Genel sağlıkta süregen stresin ağırlığı.'),
  v('health.wDietQuality', 0.1, 'ağırlık', 'Genel sağlıkta 7 günlük diyet kalitesinin ağırlığı.'),
  v('health.recoveryTauDays', 5, 'gün', 'Sağlığın iyileşme zaman sabiti.'),
  v('health.declineTauDays', 2, 'gün', 'Sağlığın kötüleşme zaman sabiti.'),
  v('health.bcsFreeBand', 0.5, 'puan', 'Kondisyon puanının 3’ten bu kadar sapması sağlığı etkilemez.'),
  v('health.bcsFullBand', 2, 'puan', 'Kondisyon puanının 3’ten bu kadar sapması beslenme göstergesini sıfırlar.'),
  kz('health.hydrationDeficitStart', 0.05, 'oran', 'Su eksiği bu oranı aşınca su durumu göstergesi düşmeye başlar.', SRC_DEHYD),
  kz('health.hydrationDeficitFull', 0.1, 'oran', 'Su eksiği bu orana ulaşınca su durumu göstergesi sıfırdır.', SRC_DEHYD),
  v('health.sleepNeedH', 9, 'sa', 'Kayan günlük uyku bu sürenin altına inerse uyku göstergesi düşer. Papağanda uyku süresi ile sağlık arasında ölçülmüş bir ilişki bulunamadı.'),
  v('health.sleepWindowH', 24, 'sa', 'Kayan uyku toplamının üstel pencere uzunluğu.'),
  v('health.partTauDays', 1.5, 'gün', 'Temizlik ve stres göstergelerinin maruziyete yaklaşma zaman sabiti.'),

  /* ---- affect drift ---- */
  v('stress.baseline', 0.1, '0..1', 'Sakin ortamda stresin döndüğü taban düzey.'),
  v('stress.decayTauMin', 20, 'dk', 'Stresin taban düzeye dönme zaman sabiti.'),
  v('stress.feedbackGain', 1, 'çarpan', 'Stres ekseninin kendini frenlemesi: yeni bir dürtüden alınan pay (1 − bu çarpan × o anki stres) kadardır. 1 = stres tamken yeni dürtü hiçbir şey eklemez; 0 = dürtüler düz toplanır.'),
  v('stress.hungerTonic', 0.2, '0..1', 'Şiddetli açlıkta stres tabanına eklenen pay.'),
  v('stress.hungerThreshold', 0.8, '0..1', 'Bu açlık düzeyinin üstünde açlık stresi eklenir.'),
  v('stress.hygieneTonic', 0.1, '0..1', 'Kirli ortamda stres tabanına eklenen pay.'),
  v('stress.hygieneThreshold', 0.4, '0..1', 'Temizlik bu düzeyin altına inince kirlilik stresi eklenir.'),
  v('curiosity.riseTauMin', 90, 'dk', 'Uyanıkken merak dürtüsünün 1’e yaklaşma zaman sabiti.'),
  v('social.riseTauH', 4, 'sa', 'Uyanıkken etkileşim olmadan sosyal ihtiyacın 1’e yaklaşma zaman sabiti.'),
  v('trust.initialSlow', 0.08, '0..1', 'Yeni kuşun sahibine başlangıçtaki kalıcı güveni (çekingen).'),

  /* ---- plumage, moult, iris ---- */
  v('plumage.careTauDays', 2, 'gün', 'Tüy bakımı yapılmazsa tüy durumunun bozulma zaman sabiti.'),
  v('plumage.flapDishevelPerS', 0.1, '1/s', 'Uçulan (kanat çırpılan) her saniyede kanat ve böğür tüylerinin yerinde kalan payından yerinden oynayan oran; üç saniyelik bir uçuş yaklaşık dörtte birini oynatır. Kaynağı yok.'),
  v('plumage.tailFlapDishevelPerS', 0.1, '1/s', 'Uçulan her saniyede kuyruk tüylerinin yerinde kalan payından yerinden oynayan oran (kuyruk uçuşta dümen ve frendir). Kaynağı yok; yeşilbaşta uçuştan sonra kuyruk sallandığı yalnız arama özetinden bilinir.'),
  v('plumage.tuckDishevelPerS', 0.00002, '1/s', 'Baş sırta sokulu uyunan her saniyede sırt tüylerinin yerinde kalan payından yerinden oynayan oran; on saatlik bir gece yaklaşık yarısını oynatır. Kaynağı yok.'),
  v('plumage.stretchDishevel', 0.3, 'pay', 'Bir kanat gerinmesinin o kanadın yerinde kalan tüylerinden yerinden oynattığı pay (iki kanat gerilince ikisinde de). Kaynağı yok.'),
  v('plumage.strokeSettlePerS', 0.5, '1/s', 'Gaganın çalıştığı bölge-yanda yerinden oynamış tüylerin saniyede yerine oturan oranı; iki buçuk saniyelik bir vuruş üçte ikisini oturtur. Kaynağı yok.'),
  v('plumage.rouseSettlePerS', 1, '1/s', 'Kuş bütün tüylerini silkelerken (kabartıp sallarken) her bölgede ve kuyrukta yerinden oynamış tüylerin saniyede yerine oturan oranı. Kaynağı yok.'),
  v('plumage.wagSettlePerS', 2, '1/s', 'Kuyruk sallanırken yerinden oynamış kuyruk tüylerinin saniyede yerine oturan oranı; bir sallama beşte dördünü oturtur. Kaynağı yok.'),
  v('moult.firstStartMinMonths', 11, 'ay', 'İlk tüy değişiminin başlayabileceği en erken yaş.'),
  v('moult.firstStartMaxMonths', 24, 'ay', 'İlk tüy değişiminin başlayacağı en geç yaş (bireysel, tohumlu rastgele).'),
  v('moult.firstDurationDays', 270, 'gün', 'İlk tüy değişiminde bir tüy bölgesinin tamamen yenilenme süresi.'),
  v('moult.wingStartTailFrac', 0.15, 'oran', 'Kuyruk yenilenmesi bu orana ulaşınca kanat tüyleri de değişmeye başlar.'),
  v('moult.growingFrac', 0.12, 'oran', 'Tüy değişimi sürerken bir bölgede eksik veya büyüyen tüylerin payı.'),
  v('moult.annualStartDay', 150, 'gün', 'Sonraki yıllık tüy değişimlerinin yaş yılı içindeki başlangıç günü.'),
  v('moult.annualDurationDays', 120, 'gün', 'Sonraki yıllık tüy değişimlerinin süresi.'),
  v('iris.tone12mo', 0.35, '0..1', '12 aylık kuşta iris tonu (açık gri).'),
  v('iris.tone24mo', 0.65, '0..1', '24 aylık kuşta iris tonu (saman rengi).'),
  v('iris.adultMonths', 42, 'ay', 'İris tonunun erişkin soluk sarıya (1,0) ulaştığı yaş.'),

  /* ---- life stages ---- */
  v('stage.subadultMonths', 18, 'ay', 'Yavruluk evresinin bittiği yaş.'),
  v('stage.adultYears', 4, 'yıl', 'Erişkin evresinin başladığı yaş.'),
  v('stage.seniorYears', 30, 'yıl', 'Yaşlılık evresinin başladığı yaş.'),

  /* ---- diet quality (suitability, separate from taste) ---- */
  kz('diet.pelletMinShare', 0.5, 'oran', '7 günlük alımda peletin bu oranın altında kalması diyet kalitesini düşürür.', SRC_DIET),
  kz('diet.fattyMaxShare', 0.15, 'oran', '7 günlük alımda tohum + kuruyemiş + ödül payının üst sınırı.', SRC_DIET),
  kz('diet.fruitMaxShare', 0.15, 'oran', '7 günlük alımda meyve payının üst sınırı.', SRC_DIET),
  v('diet.penaltyGain', 2, 'çarpan', 'Pay sınırlarının aşılmasının diyet kalitesine etkisinin eğimi.'),
  v('diet.minWindowG', 20, 'g', '7 günlük alım bundan azsa diyet kalitesi değerlendirilmez (beslenme göstergesi devrededir).'),
  v('diet.historyDays', 7, 'gün', 'Diyet kalitesi için tutulan günlük alım geçmişinin uzunluğu.'),
];
