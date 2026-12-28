/**
 * Parameter definitions of the behaviour system and of the simulation scheduler: utility
 * weights, hysteresis, phase durations, micro-behaviour rates, startle, vocal timing, traits,
 * time steps and the offline policies. Unless marked otherwise a value is a simulation
 * assumption (V); none of them is a measurement of African grey behaviour.
 */
import type { ParamDef } from '../types';
import { kz, v } from '../bio/paramDefsA';

export const BEHAVIOUR_PARAMS: ParamDef[] = [
  /* ---- arbiter ---- */
  v('arb.intervalS', 0.5, 's', 'Davranış seçicisinin çalışma aralığı (2 Hz).'),
  v('arb.traceTauMin', 20, 'dk', 'Yakın zamanda yapılmış olma izinin sönme zaman sabiti.'),

  /* ---- illness / exhaustion ---- */
  v('ill.healthStart', 0.85, '0..1', 'Sağlık bu düzeyin altına inince halsizlik davranışı başlar; koruyucu tabanda en güçlüdür.'),
  v('ill.sickRestFrom', 0.35, '0..1', 'Halsizlik bu düzeyi aşınca dinlenme kabarık tüylü, çökük, gözleri yarı kapalı duruşla geçer.'),
  v('search.hungerRecheckCut', 0.6, 'oran', 'Tam açlıkta boş yem kabının yeniden yoklanma aralığının kısalma oranı (aç kuş daha sık arar).'),

  /* ---- perch idle ---- */
  v('idle.minDwellS', 2, 's', 'Çevreyi izlemenin başka davranışa bırakılmadan önceki en kısa süresi.'),

  /* ---- rest ---- */
  v('rest.minDwellS', 20, 's', 'Dinlenmenin başka davranışa bırakılmadan önceki en kısa süresi.'),
  v('rest.fluffS', 3, 's', 'Dinlenmeye geçerken tüyleri kabartma süresi.'),
  v('rest.stirS', 1.5, 's', 'Dinlenmeden çıkarken gözlerin açılıp ayağın inme süresi.'),

  /* ---- preen ---- */
  v('preen.strokeMinS', 1.5, 's', 'Bir tüy tarama hareketinin en kısa süresi.'),
  v('preen.strokeMaxS', 3.5, 's', 'Bir tüy tarama hareketinin en uzun süresi.'),
  v('preen.selectS', 0.8, 's', 'Başın taranacak tüy bölgesine götürülme süresi.'),
  v('preen.minDwellS', 5, 's', 'Tüy bakımının başka davranışa bırakılmadan önceki en kısa süresi.'),
  v('preen.carePerStroke', 0.0006, 'oran', 'Bir tarama hareketinin tüy durumundaki eksiği kapatma oranı.'),

  /* ---- explore ---- */
  v('explore.minDwellS', 3, 's', 'Keşfin başka davranışa bırakılmadan önceki en kısa süresi.'),
  v('explore.maxDarkness', 0.3, '0..1', 'Karanlık bu düzeyi aşınca kuş keşfe çıkmaz.'),
  v('explore.curiosityUse', 0.45, 'oran', 'Yeni bir yere gitmenin merak dürtüsünü azaltma oranı.'),
  v('explore.inspectMinS', 2, 's', 'İncelemede bir bakışın en kısa süresi.'),
  v('explore.inspectMaxS', 6, 's', 'İncelemede bir bakışın en uzun süresi.'),
  v('explore.minLooks', 10, 'adet', 'Bir yerde yapılan en az inceleme hareketi sayısı.'),
  v('explore.maxLooks', 22, 'adet', 'Bir yerde yapılan en fazla inceleme hareketi sayısı.'),
  v('explore.touchProb', 0.2, 'olasılık', 'İnceleme hareketinin gagayla dokunma olma olasılığı.'),
  v('explore.touchS', 2.5, 's', 'Gagayla dokunma hareketinin süresi.'),
  v('explore.touchRiseS', 0.35, 's', 'Gagayla dokunmada gaganın ve başın dokunulan yere varma süresi (yumuşak çıkış); kaynağı yok.'),
  v('explore.touchFallS', 0.35, 's', 'Gagayla dokunmanın sonunda gaganın ve başın dokunulan yerden geri çekilme süresi (yumuşak iniş); kaynağı yok.'),
  v('explore.groundStrollProb', 0.35, 'olasılık', 'Zemindeki inceleme hareketinin kısa bir yürüyüş olma olasılığı.'),
  v('explore.groundStrollLen', 2, 'boy', 'Zemindeki kısa yürüyüşün en fazla uzunluğu.'),
  v('explore.groundMarginFrac', 0.06, 'oran', 'Zemindeki hedeflerin oda kenarlarından en az uzaklığı (oda genişliğine oranla).'),

  /* ---- eating ---- */
  v('eat.mealGapMin', 5, 'dk', 'Lokmalar arasında bu süreden uzun ara yeni öğün sayılır.'),
  v('taste.fatW', 1, 'ağırlık', 'Yağ tadının sürpriz hücrelerini uyarma gücünün doğuştan ölçeği (besleyicilik değil, hoşa gitme).'),
  v('taste.sugarW', 0.8, 'ağırlık', 'Tatlılığın sürpriz hücrelerini uyarma gücünün doğuştan ölçeği.'),
  v('taste.crunchW', 0.4, 'ağırlık', 'Çıtırlığın (gagada duyulan) sürpriz hücrelerini uyarma gücünün doğuştan ölçeği.'),
  v('taste.colourW', 0.3, 'ağırlık', 'Canlı rengin, tadılmadan önce de, yeme çekme gücünün doğuştan ölçeği.'),
  v('taste.individualSpread', 0.4, 'oran', 'Tat ağırlıklarının bireyden bireye oransal farkı (±).'),

  /* ---- empty cup search ---- */
  v('search.lookMinS', 2, 's', 'Ararken bir yöne bakmanın en kısa süresi.'),
  v('search.lookMaxS', 5, 's', 'Ararken bir yöne bakmanın en uzun süresi.'),
  v('search.groundProb', 0.5, 'olasılık', 'Kap boşsa kabın altındaki zemine inip arama olasılığı.'),
  v('search.groundLooks', 3, 'adet', 'Bir aramadaki bakınma sayısı.'),
  v('search.recheckMinMin', 8, 'dk', 'Boş bulunan kabın yeniden yoklanmasına kadar geçen en kısa süre.'),
  v('search.recheckMaxMin', 20, 'dk', 'Boş bulunan kabın yeniden yoklanmasına kadar geçen en uzun süre.'),

  /* ---- sleep routine ---- */
  v('sleepb.settleMinS', 20, 's', 'Uyku öncesi tünekte yerleşmenin en kısa süresi.'),
  v('sleepb.settleMaxS', 40, 's', 'Uyku öncesi tünekte yerleşmenin en uzun süresi.'),
  v('sleepb.grindMinS', 8, 's', 'Uyku öncesi gaga gıcırdatmanın en kısa süresi.'),
  v('sleepb.grindMaxS', 20, 's', 'Uyku öncesi gaga gıcırdatmanın en uzun süresi.'),
  v('sleepb.tuckS', 3, 's', 'Başı sırt tüylerine sokma ve bir ayağı çekme süresi.'),
  v('sleepb.wakeS', 2.5, 's', 'Uyanırken başı çıkarma ve gözleri açma süresi.'),

  /* ---- startle ---- */
  v('startle.flinchS', 0.35, 's', 'İrkilme anındaki ani çömelme süresi.'),
  v('startle.freezeMinS', 3, 's', 'İrkilme sonrası hareketsiz bekleyişin en kısa süresi.'),
  v('startle.freezeMaxS', 7, 's', 'İrkilme sonrası hareketsiz bekleyişin en uzun süresi.'),

  /* ---- comfort micro-behaviours ---- */
  v('micro.tailWagS', 0.8, 's', 'Kuyruk sallamanın süresi.'),
  v('micro.headShakeS', 0.6, 's', 'Baş silkmenin süresi.'),
  v('micro.headShakePerMin', 0.3, '1/dk', 'Uyanık kuşta dakikadaki ortalama baş silkme sayısı.'),
  kz('micro.wingStretchS', 5, 's', 'Bir yandaki kanadı ve bacağı germenin süresi (keada yaklaşık 5 s; jakoda ölçüm bulunmadı).', 'Potts 1976, Notornis 23:303 (kafeste kea; okundu 23 Aralık 2026)'),
  v('micro.bothWingsS', 3, 's', 'İki kanadı birden sırtın üstüne kaldırmanın süresi (keada birkaç saniye).'),
  v('micro.rouseS', 1.2, 's', 'Tüyleri kabartıp silkelemenin süresi.'),
  v('micro.yawnS', 1.2, 's', 'Esnemenin süresi.'),

  /* ---- natural vocal events ---- */
  v('vocal.durJitter', 0.3, 'oran', 'Ses sürelerinin oransal değişkenliği (±).'),
  v('vocal.contactS', 0.6, 's', 'İletişim çağrısının ortalama süresi.'),
  v('vocal.whistleS', 1, 's', 'Islığın ortalama süresi.'),
  v('vocal.chatterS', 2.5, 's', 'Mırıldanmanın ortalama süresi.'),
  v('vocal.grindS', 8, 's', 'Uyku öncesi gaga gıcırdatma sesinin ortalama süresi.'),
  v('vocal.alarmS', 0.4, 's', 'Alarm çığlığının ortalama süresi.'),
  v('vocal.contactLoud', 0.8, '0..1', 'İletişim çağrısının göreli ses düzeyi.'),
  v('vocal.whistleLoud', 0.6, '0..1', 'Islığın göreli ses düzeyi.'),
  v('vocal.chatterLoud', 0.35, '0..1', 'Mırıldanmanın göreli ses düzeyi.'),
  v('vocal.grindLoud', 0.1, '0..1', 'Gaga gıcırdatmanın göreli ses düzeyi.'),
  v('vocal.alarmLoud', 1, '0..1', 'Alarm çığlığının göreli ses düzeyi.'),

  /* ---- individual traits ---- */
  v('trait.sd', 0.15, '0..1', 'Kişilik özelliklerinin bireyler arası standart sapması (ortalama 0,5).'),
  v('trait.weightGain', 0.8, 'çarpan', 'Bir özelliğin fayda ağırlığına etkisi: ağırlık = 1 + bu değer × (özellik − 0,5).'),

  /* ---- scheduler ---- */
  v('sim.motionTickMs', 50, 'ms', 'Hareket adımının sim süresi (20 Hz).'),
  v('sim.bioTickS', 1, 's', 'Yaşam motorunun ince adımı.'),
  v('sim.slowTickS', 60, 's', 'Yavaş değişkenlerin (sağlık, duygu durumu, tüy) güncellenme aralığı.'),
  v('sim.coarseStepS', 2, 's', 'Kaba modda davranış ve hareket adımı.'),
  v('sim.coarseBioS', 60, 's', 'Kaba modda yaşam motoru adımı.'),
  v('sim.coarseSpeedMin', 30, '×', 'Bu hızdan itibaren kaba adımlar kullanılır.'),
  v('sim.maxAdvanceRealMs', 5000, 'ms', 'Tek çağrıda ilerletilen en fazla gerçek süre (daha uzun boşluklar kapalı kalma sayılır).'),
  v('sim.entrainHPerDay', 1.5, 'sa/gün', 'Günlük ritmin duvar saatine yeniden uyumlanmasının en yüksek hızı (yalnız ×1 hızda).'),
  v('sim.nameMaxLen', 24, 'karakter', 'Kuşa verilebilecek adın en fazla uzunluğu.'),
  v('lights.minNightH', 8, 'sa', 'Kullanıcının ayarlayabileceği en kısa karanlık süre.'),
  v('lights.maxNightH', 14, 'sa', 'Kullanıcının ayarlayabileceği en uzun karanlık süre.'),

  /* ---- offline policies ---- */
  v('offline.nearRealMaxDays', 14, 'gün', 'Gerçeğe yakın modda kapalı kalınan sürenin simüle edilen en fazla kısmı.'),
  v('offline.chunkS', 3600, 's', 'Gerçeğe yakın modda simüle edilen bakıcının kapları denetleme aralığı.'),
  v('offline.caretakerMinFoodG', 10, 'g', 'Simüle edilen bakıcı yem bu miktarın altına inince kabı tamamlar.'),
  v('offline.caretakerFoodG', 40, 'g', 'Simüle edilen bakıcının kabı tamamladığı pelet miktarı.'),
  v('offline.caretakerMinWaterMl', 60, 'mL', 'Simüle edilen bakıcı su bu miktarın altına inince kabı tazeler.'),
  v('offline.caretakerCleanHygiene', 0.6, '0..1', 'Simüle edilen bakıcı temizlik göstergesi bu düzeyin altına inince dışkıları temizler.'),
  v('offline.healthFloor', 0.5, '0..1', 'Kapalı kalınan süre sağlığı bu düzeyin altına düşüremez.'),
  v('offline.fatFloorFrac', 0.5, 'oran', 'Kapalı kalınan süre yağ deposunu referansın bu oranının altına düşüremez.'),
  v('offline.trustDecayPerDay', 0.002, '1/gün', 'Bakım modunda kalıcı güvenin günlük azalması.'),
  v('offline.trustDecayMax', 0.02, '0..1', 'Bakım modunda kalıcı güvenin toplam azalmasının üst sınırı.'),
];
