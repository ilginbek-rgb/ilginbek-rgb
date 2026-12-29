/**
 * Parameters of the decision circuit (see decide.ts). All of them are V: chosen so that the
 * circuit behaves like a bird in the measurements of tests/unit/decide.test.ts, not taken from
 * a recording. Currents are in units of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const DECISION_PARAMS: ParamDef[] = [
  /* cells */
  v('dec.senseCells', 6, 'adet', 'Her beden sinyalini algılayan hücre grubundaki hücre sayısı.'),
  v('dec.channelCells', 6, 'adet', 'Her eylem kanalındaki hücre sayısı.'),
  v('dec.inhCells', 6, 'adet', 'Eylem kanallarını yarıştıran baskılayıcı hücre sayısı.'),
  v('dec.daCells', 4, 'adet', 'Ödül hücresi sayısı.'),
  v('dec.senseTauMs', 10, 'ms', 'Algı hücresinin zar zaman sabiti.'),
  v('dec.senseSpread', 0.1, 'akım', 'Algı hücreleri arasındaki bireysel eşik farkı (±); grubun ateşlemesini sinyalle kademeli yapar.'),
  v('dec.senseMaxCurrent', 1.8, 'akım', 'Bir algı hücresine verilebilecek en yüksek akım (alıcının doygunluğu).'),
  v('dec.channelTauMs', 12, 'ms', 'Eylem kanalı hücresinin zar zaman sabiti.'),
  v('dec.channelSpread', 0.04, 'akım', 'Eylem kanalı hücreleri arasındaki bireysel eşik farkı (±).'),
  v('dec.channelRestCurrent', 0.6, 'akım', 'Eylem kanalı hücrelerinin dinlenim akımı (eşiğin altında).'),

  /* one episode */
  v('dec.episodeMs', 60, 'ms', 'Bir karar anının süresi: devre her soruda bu kadar yaşar.'),
  v('dec.everyS', 6, 's', 'Bir eylem sürerken devrenin sorulma aralığı (eylem bittiğinde hemen sorulur).'),
  v('dec.asleepEveryS', 60, 's', 'Uyuyan kuşta devrenin sorulma aralığı (uyanma kararı bu sıklıkta verilir).'),
  v('dec.arousedEveryS', 1, 's', 'Uyuyan kuşta, uyarılma hücreleri ateşlerken devrenin sorulma aralığı (sayısal; uyarılma birkaç saniyede söner).'),
  v('dec.readFromMs', 10, 'ms', 'Karar anının başında sayılmayan süre.'),
  v('dec.minSpikes', 6, 'ateşleme', 'Bir kanalın seçilmiş sayılması için gereken en az ateşleme.'),
  v('dec.marginSpikes', 4, 'ateşleme', 'Süren eylemi kesmek için kazanan kanalın ikinciden en az bu kadar fazla ateşlemesi gerekir.'),
  v('dec.fullSpikes', 30, 'ateşleme', 'Bir kanalın tam ateşleme sayılan düzeyi (yalnız görünüm için ölçek).'),

  /* slow background and slow tiring */
  v('dec.noise', 0.07, 'akım', 'Orta dürtüsellikteki bir kuşta her kanala gelen yavaş arka plan girdisinin standart sapması (seçimin kendiliğindenliği).'),
  v('dec.noiseCalm', 0.5, 'oran', 'En az dürtüsel kuşta bu arka plan dalgalanmasının orta değere oranı (en dürtüselde 2 eksi bu).'),
  v('dec.noiseTauS', 20, 's', 'Arka plan girdisinin dalgalanma zaman sabiti.'),
  v('dec.tirePerS', 0.0004, 'akım/s', 'Eylemi süren kanalın hücrelerinde saniyede biriken yavaş uyum akımı (hep aynı işi yapmaktan bıkma).'),
  v('dec.tireTauMin', 20, 'dk', 'Bu yavaş uyum akımının sönme zaman sabiti.'),

  /* wiring */
  v('dec.wiringJitter', 0.2, 'oran', 'Doğuştan sinaps ağırlıklarının sinapstan sinapsa rastgele yayılımı (±).'),
  v('dec.crossP', 0.05, 'olasılık', 'Bir algı hücresinin, doğuştan bağlı olmadığı bir eylem hücresine zayıf bağ kurma olasılığı.'),
  v('dec.crossCurrent', 0.05, 'akım', 'Bu zayıf bağların, algı tam etkinken ilettiği akım.'),
  v('dec.w.self', 0.1, 'akım', 'Aynı kanalın hücreleri arasındaki sinaps ağırlığı (kanal kendini güçlendirir).'),
  v('dec.w.toInh', 0.4, 'akım', 'Eylem hücresinden baskılayıcı hücreye sinaps ağırlığı.'),
  v('dec.w.fromInh', 0.15, 'akım', 'Baskılayıcı hücreden eylem hücresine sinaps ağırlığı (kanallar arası yarış).'),

  /* senses: the level at which the first cell starts to fire, and current per unit above it */
  v('dec.hungerGain', 4, 'akım', 'Açlık hücrelerine, açlığın eşiği aştığı birim başına verilen akım.'),
  v('dec.satietyGain', 5, 'akım', 'Tokluk hücrelerine, tokluğun eşiği aştığı birim başına verilen akım.'),
  v('dec.thirstGain', 12, 'akım', 'Susuzluk hücrelerine, susuzluğun eşiği aştığı birim başına verilen akım.'),
  v('dec.quenchFrom', 0.035, '0..1', 'Susuzluk bu düzeyin altına inince "susuzluk dindi" hücreleri ateşlemeye başlar (yeterince su yutulmuştur).'),
  v('dec.fullAt', 0.88, '0..1', 'Kursak gerginliği hücrelerinin ateşlemeye başladığı tokluk düzeyi (kursak dolmaya yaklaşmıştır).'),
  v('dec.wakeGain', 3, 'akım', 'Uyanıklık hücrelerine, uyku eğiliminin uyanma düzeyinin altına indiği birim başına verilen akım.'),
  v('dec.sleepGain', 8, 'akım', 'Uyku baskısı hücrelerine, uyku eğiliminin eşiği aştığı birim başına verilen akım.'),
  v('dec.darkAt', 0.25, '0..1', 'Karanlık hücrelerinin ateşlemeye başladığı karanlık düzeyi.'),
  v('dec.darkGain', 3, 'akım', 'Karanlık hücrelerine, karanlığın eşiği aştığı birim başına verilen akım.'),
  v('dec.fatigueAt', 0.5, '0..1', 'Yorgunluk hücrelerinin ateşlemeye başladığı kas yorgunluğu.'),
  v('dec.illAt', 0.15, '0..1', 'Halsizlik hücrelerinin ateşlemeye başladığı halsizlik düzeyi.'),
  v('dec.illGain', 1, 'akım', 'Halsizlik hücrelerine, halsizliğin eşiği aştığı birim başına verilen akım.'),
  v('dec.curiosityAt', 0.15, '0..1', 'Merak hücrelerinin ateşlemeye başladığı merak düzeyi.'),
  v('dec.curiosityGain', 3, 'akım', 'Merak hücrelerine, merakın eşiği aştığı birim başına verilen akım.'),
  v('dec.stressAt', 0.3, '0..1', 'Stres hücrelerinin ateşlemeye başladığı stres düzeyi.'),
  v('dec.stressGain', 2, 'akım', 'Stres hücrelerine, stresin eşiği aştığı birim başına verilen akım.'),
  v('dec.plumageAt', 0.1, '0..1', 'Tüy rahatsızlığı hücrelerinin ateşlemeye başladığı düzey (1 eksi tüy bakımı).'),
  v('dec.plumageGain', 2, 'akım', 'Tüy rahatsızlığı hücrelerine, rahatsızlığın eşiği aştığı birim başına verilen akım.'),
  v('dec.arousalGain', 2, 'akım', 'Uyarılma hücrelerine, işitme devresinin uyarılma düzeyinin eşiği aştığı birim başına verilen akım.'),

  /* what each channel gets without any drive, and while its own action is in progress */
  v('dec.tonic.idle', 0.53, 'akım', 'Çevreyi izleme kanalının sürekli akımı (yapacak başka şey yokken kuş etrafına bakar).'),
  v('dec.tonic.rest', 0.41, 'akım', 'Dinlenme kanalının sürekli akımı.'),
  v('dec.tonic.preen', 0.33, 'akım', 'Tüy bakımı kanalının sürekli akımı.'),
  v('dec.ongoing.other', 0.3, 'akım', 'Sürmekte olan izleme, dinlenme ya da tüy bakımının kendi kanalına verdiği akım.'),
  v('dec.ongoing.explore', 0.5, 'akım', 'Sürmekte olan keşfin kendi kanalına verdiği akım.'),
  v('dec.ongoing.need', 1, 'akım', 'Sürmekte olan yeme ya da içmenin (kaba gidiş dahil) kendi kanalına verdiği akım.'),
  v('dec.ongoing.sleep', 2, 'akım', 'Sürmekte olan uykunun kendi kanalına verdiği akım (uyku kendini sürdürür; halsiz bir kuşun dinlenme isteği karanlıkta uykuyu bölemeyecek kadar güçlüdür).'),

  /* innate wiring: current delivered when the sense is fully active */
  v('dec.w.hunger.eat', 2.4, 'akım', 'Açlık tam etkinken yeme kanalına ilettiği akım (yem isteği özelliğiyle çarpılır).'),
  v('dec.w.satiety.eat', 3, 'akım', 'Tokluk tam etkinken yeme kanalından çektiği akım (baskılama).'),
  v('dec.w.satiety.preen', 0.15, 'akım', 'Tokluk tam etkinken tüy bakımı kanalına ilettiği akım (yemekten sonra bakım).'),
  v('dec.w.missing', 4, 'akım', 'Kabı boş bulmuş olmanın ilgili kanaldan çektiği akım.'),
  v('dec.w.thirst.drink', 2.8, 'akım', 'Susuzluk tam etkinken içme kanalına ilettiği akım.'),
  v('dec.w.sleep.sleep', 3.6, 'akım', 'Uyku baskısı tam etkinken uyku kanalına ilettiği akım.'),
  v('dec.w.dark.rest', 0.5, 'akım', 'Karanlık tam etkinken dinlenme kanalına ilettiği akım.'),
  v('dec.w.dark.explore', 2, 'akım', 'Karanlık tam etkinken keşif kanalından çektiği akım.'),
  v('dec.w.fatigue.rest', 0.8, 'akım', 'Kas yorgunluğu tam etkinken dinlenme kanalına ilettiği akım.'),
  v('dec.w.fatigue.explore', 2, 'akım', 'Kas yorgunluğu tam etkinken keşif kanalından çektiği akım.'),
  v('dec.w.ill.rest', 1.1, 'akım', 'Halsizlik tam etkinken dinlenme kanalına ilettiği akım.'),
  v('dec.w.ill.preen', 0.6, 'akım', 'Halsizlik tam etkinken tüy bakımı kanalından çektiği akım.'),
  v('dec.w.ill.explore', 0.5, 'akım', 'Halsizlik tam etkinken keşif kanalından çektiği akım.'),
  v('dec.w.ill.sleep', 1.1, 'akım', 'Halsizlik tam etkinken uyku kanalına ilettiği akım (sonradan eklendi, öğrenmez): hasta hayvan daha çok uyur. Memelide IL-1 ve TNF NREM uykusunu artırır (Imeri ve Opp 2009); LPS verilen karatavuk akşam etkinliği erken bırakır (Lennon ve ark. 2023); iltihaplı tavukta gündüz yavaş dalga uykusu artar (Putyora ve ark. 2023). Değer kaynakta yok, varsayım (V).'),
  v('dec.w.curiosity.explore', 0.9, 'akım', 'Merak tam etkinken keşif kanalına ilettiği akım (keşfetme ve cesaret özellikleriyle çarpılır).'),
  v('dec.w.stress.explore', 1, 'akım', 'Stres tam etkinken keşif kanalından çektiği akım.'),
  v('dec.w.stress.sleep', 5, 'akım', 'Gerilim hücreleri tam etkinken uyku kanalından çektiği akım: korkmuş kuş, gerilimi inene dek uyuyamaz.'),
  v('dec.w.stress.idle', 2, 'akım', 'Gerilim hücreleri tam etkinken çevreyi izleme kanalına ilettiği akım: korkmuş kuş çevresini kollar (sonradan eklendi, öğrenmez).'),
  v('dec.w.plumage.preen', 0.32, 'akım', 'Tüy rahatsızlığı tam etkinken tüy bakımı kanalına ilettiği akım.'),
  v('dec.w.arousal.idle', 0.6, 'akım', 'Uyarılma tam etkinken çevreyi izleme kanalına ilettiği akım (tetikte kalma).'),
  v('dec.w.arousal.sleep', 6.5, 'akım', 'Uyarılma tam etkinken uyku kanalından çektiği akım: sesin uyandırdığı uyarılma çekirdeği uykuyu tutan hücreleri susturur. Memelide locus coeruleus uyarılınca hayvan saniyeler içinde uyanır ve sesle uyanma olasılığı artar (Carter ve ark. 2010, Hayat ve ark. 2020: yalnız arama özetinde görüldü, okunmadı). Kuşta okunmuş sayı yok; değer varsayım (V).'),
  v('dec.w.full.eat', 4, 'akım', 'Kursak gerginliği tam etkinken yeme kanalından çektiği akım: öğünü bitiren sinyal.'),
  v('dec.w.quench.drink', 3, 'akım', '"Susuzluk dindi" hücreleri tam etkinken içme kanalından çektiği akım: içmeyi bitiren sinyal.'),
  v('dec.w.taste.eat', 3.3, 'akım', 'Az önce yutulan lokmanın tadının yeme kanalına ilettiği akım (iştah yedikçe açılır): öğünü sürdüren sinyal.'),
  v('dec.w.wake.sleep', 3, 'akım', 'Uyanıklık hücreleri tam etkinken uyku kanalından çektiği akım: kuşu uyandıran sinyal.'),
  v('dec.w.dark.sleep', 1, 'akım', 'Karanlık tam etkinken uyku kanalına ilettiği akım (karanlık uykuyu sürdürür).'),
  v('dec.w.dark.eat', 2.5, 'akım', 'Karanlık tam etkinken yeme kanalından çektiği akım (kuş karanlıkta yem aramaz).'),
  v('dec.w.dark.drink', 2.5, 'akım', 'Karanlık tam etkinken içme kanalından çektiği akım.'),
  v('dec.w.sight.eat', 0.35, 'akım', 'Kapta görülen yem tam görülürken "yem görülüyor" hücrelerinin yeme kanalına ilettiği akım (kabın kimin olduğuna bakılmaz). Bu hücrelerin görmeye duyarlılığını açlık nöronları (ARC) ayarlar (dec.sightGain, dec.need.cellGain): görülen yemin etkisi ihtiyaçla sürekli ölçeklenir. Öğrenen bir bağ: tat ödülüyle büyür (yaşayan kuşta ilk günde doğuştanın yaklaşık 1,28 katına), boşa çıkınca küçülür. Doğuştan bağın gücü varsayım: papağanlarda yeme yönelik doğuştan bir yönelimin ölçüsünü bulamadım. Ölçüldü (16 Aralık 2026 akşam, 12 beyin x 25 an, tokluk 0,2; yem görülmüyor / görülüyor): açlık 0,1–0,18\'de 0 / 0; 0,2\'de %0,7 / %12; 0,22\'de %40 / %82; 0,25\'te %99,7 / %100; 0,3\'te %100 / %100. Eğri dik: dikliği yeme kanalının kendi kararından (açlık hücreleri) gelir; görme hücrelerinin ateşi açlıkla düzgün artar ama 0,18\'in altında kanalı tek başına kazandıramaz. Görme tek başına ateşletirken (çarpım yokken) tok kuş günde 9–14 kez eşiğin altında yemeye başlıyor, 14 günde 12–16 g alıyordu; çarpımla günde 29,5 g, 14 günde +2,8 g.'),
  v('dec.w.sight.drink', 0.35, 'akım', 'Kapta görülen su tam görülürken "su görülüyor" hücrelerinin içme kanalına ilettiği akım. Bu hücrelerin görmeye duyarlılığını susuzluk nöronları (SFO) ayarlar. Öğrenen bir bağ. Yeme bağıyla aynı değer (dec.w.sight.eat). Varsayım, kaynak yok.'),
  v('dec.need.cellGain', 0.5, 'akım', 'Açlık nöronlarına (arkuat, ARC) ve susuzluk nöronlarına (subfornikal organ, SFO) ihtiyacın kuşun ayar noktasını (eat.startHunger, drink.startThirst) aşan birimi başına verilen akım; ayar noktasında en uyarılabilir hücre tam eşikte, altında hepsi sessiz (17 Aralık; önce ihtiyaç 0 iken eşikteydi ve suyu gören kuş susuzluk 0,06–0,22 iken içiyordu). Bu nöronların kararlı ateşleme oranı (tam ateşlemenin payı) "yem (su) görülüyor" hücrelerinin kazancıdır. Değer 16 Aralık akşamı oranın 0–0,5 ihtiyaç aralığında ihtiyacın kendisine yakın çıkacağı biçimde seçildi; ayar noktası eklenince değişmedi; varsayım. SFO susuzluk hücreleri hipertonik tuzla doza bağlı etkinleşir (Zimmerman ve ark. 2016, Nature 537:680); ayar noktasının altında sessizlikleri varsayım. Kalıp kaynaklı: farede açlık, AgRP nöronları üzerinden insular korteksin besin ipucu yanıtlarını açar (Livneh ve ark. 2017, Nature 546:611); kuşta aynısı varsayım.'),
  v('dec.waryGain', 2, 'akım', 'Çekinme hücrelerine (YNK, 16 Aralık 2026) yer devresinin amigdala benzeri hücrelerinin kuşun çevresindeki ateşleme payının birimi başına giden akım; tam ateşlemede hücreler tam akım alır. Varsayım (V).'),
  v('dec.w.wary', 0.6, 'akım', 'Tam ateşleyen çekinme hücrelerinin yeme ve içme kanallarına verdiği baskılayıcı akım: yanında yeni bir şey olan kaba gelen kuş hemen yemez. Varsayım (V); yön ölçütüyle denetlenir (BIYOLOJIK-KAYNAKLAR §15.2).'),
  v('dec.sightGain', 2, 'akım', '"Yem (su) görülüyor" hücrelerine, kapta tam görülen yem (su) için verilen akım, ihtiyaç nöronları (ARC, SFO) tam ateşlerken (world/sight.ts bowlsSeen). Bu nöronların salgıladığı düzenleyici hücrelerin kazancını ayarlar (16 Aralık akşamdan beri; önce kod görmeyi açlıkla çarpıyordu): ihtiyaç kuşun ayar noktasının altındayken görmek onlara hiç akım vermez, ihtiyaç arttıkça görülen yemin etkisi düzgünce artar. Neden: tok hayvanda yiyecek ipucunun etkisi bastırılır, ipucunun gücü iç duruma bağlıdır (hipotalamusun duyusal yanıtı kazançla ayarlaması). Değer, bu hücrelerin 16 Aralık sabahki (çarpımsız) kazancıyla aynı; varsayım.'),

  /* reward and learning */
  v('dec.daTonicCurrent', 1.15, 'akım', 'Ödül hücrelerinin dinlenim boşalımını veren akım.'),
  v('dec.w.taste.da', 0.5, 'akım', 'Tat, tam etkinken ödül hücrelerine ilettiği akım.'),
  v('dec.w.need.da', 1.2, 'akım', 'Tam açlık (susuzluk), tat sırasında ödül hücrelerine eklenen akım: ihtiyaç ne kadar büyükse tat o kadar değerlidir.'),
  v('dec.w.omission.da', 3, 'akım', 'Beklenen tadın gelmemesinin ödül hücrelerinden çektiği akım (boşalım durur).'),
  v('dec.learnRate', 0.00002, 'akım', 'Öğrenme hızı: ödül sinyalinin ve birlikte etkinlik izinin birim değeri başına ağırlık değişimi.'),
  v('dec.nogo.learnRate', 0.01, '1/güncelleme', 'Boş kabı hatırlayan hücrelerden yeme (içme) kanalına giden baskılayıcı sinapsların öğrenme hızı: kuş kabı boş hatırlarken orada bir şey bulamayınca sürpriz hücreleri susar ve bu sinapslar büyür; yem (su) bulununca doğuştan ağırlıklarına döner (17 Aralık). Değer, kuşun kuru kaba bir iki kez dalıp bırakacağı biçimde seçildi; gerçek jakoda ölçülmüş bir oran değil, varsayım.'),
  v('dec.learnMaxGain', 1.3, 'çarpan', 'Bir sinapsın doğuştan ağırlığının en fazla kaç katına çıkabileceği.'),
  v('dec.learnMinGain', 0.85, 'çarpan', 'Bir sinapsın doğuştan ağırlığının en az kaç katına inebileceği (doğuştan dürtü tümüyle sönmez).'),
  v('dec.driftDays', 10, 'gün', 'Öğrenen sinapsın doğuştan ağırlığına geri dönme zaman sabiti.'),
  v('dec.expect.learnRate', 0.0001, '1/güncelleme', 'Beklenti öğrenme hızı: eylem kanalından sürpriz hücrelerine giden baskılayıcı temasların, sürpriz sinyalinin ve birlikte etkinlik izinin birim değeri başına değişimi.'),
  v('dec.expect.max', 3, 'akım', 'Bir eylem kanalının öğrenilmiş beklentisinin sürpriz hücrelerinden en çok çekebileceği akımın ölçeği (tam etkin bir duyu grubu kadar akım biriminde, sinaps başına üst sınır).'),
  v('dec.expect.driftDays', 10, 'gün', 'Öğrenilmiş ödül beklentisinin, ödül gelmedikçe sıfıra dönme zaman sabiti.'),
  v('dec.w.place.explore', 0.1, 'akım', 'Yer devresinin, kuşun bulunduğu alanın hücreleri tam ateşlerken keşif kanalına ilettiği akım: gidilecek yer hala cevap veriyorsa kanal bu akımı alır, yıpranmış bir yerde yitirir. Varsayım (V), ölçümdeki (bölüm 208) değer ile aynı; K3 için yeniden aranmadı (23 Aralık 2026).'),
];
