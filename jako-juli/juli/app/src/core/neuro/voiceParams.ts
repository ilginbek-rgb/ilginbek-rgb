/**
 * Parameters of the vocal learning circuit (see voice.ts). All of them are V: chosen so that the
 * circuit learns in the measurements of tests/unit/voice.test.ts, not taken from a recording.
 * Currents are in units of the firing threshold (a cell held at 1 just fires). No citation is
 * given for a number; the architecture (a memory of heard sounds, a motor pathway with its own
 * variability, a reinforcement signal from how well the own voice matches the memory) follows
 * the general picture of vocal learning in songbirds and parrots, not a measured parrot circuit.
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const VOICE_PARAMS: ParamDef[] = [
  /* hearing side: the memory of heard sounds */
  v('voice.auCells', 3, 'adet', 'Ses öğrenme devresinde her frekans bandından girdi alan işitme hücresi sayısı.'),
  v('voice.auPerDb', 0.05, '1/dB', 'İşitme hücresine bandın işitme eşiğinin üstündeki her desibel için verilen akım (eşiğin 20 dB üstü tam ateşleme eşiğine getirir).'),
  v('voice.auMax', 3, 'eşik', 'İşitme hücresine bir bandın verebileceği en büyük akım (çok yüksek seste hücreler doyar).'),
  v('voice.tmCells', 32, 'adet', 'Duyulan seslerin izini tutan ses belleği (şablon) hücresi sayısı.'),
  v('voice.tmRest', 0.98, 'eşik', 'Ses belleği hücrelerinin dinlenme akımı (eşiğin altında: ses gelmeden ateşlemezler).'),
  v('voice.tmAdapt', 0.08, 'eşik', 'Ses belleği hücresinin her ateşlemede kazandığı uyum akımı (uzun seste yanıt biraz azalır).'),
  v('voice.tmAdaptMs', 300, 'ms', 'Ses belleği hücrelerindeki uyum akımının sönme zaman sabiti.'),
  v('voice.tiCells', 4, 'adet', 'Ses belleği hücrelerini ortaklaşa baskılayan ara hücre sayısı (bellek hücreleri birbiriyle yarışır).'),
  v('voice.tm.ti.w', 0.04, 'eşik', 'Bir ses belleği hücresinden baskılayıcı ara hücreye giden sinapsın ağırlığı.'),
  v('voice.au.tm.inh', 0.17, 'eşik', 'Her etkin işitme hücresinin her ses belleği hücresine yerel ara hücreler üzerinden verdiği sabit baskı (bir bant belleği ancak öğrenilmiş sinapsı bundan güçlüyse uyarır).'),
  v('voice.ti.tm.w', 0.12, 'eşik', 'Baskılayıcı ara hücreden ses belleği hücresine giden sinapsın ağırlığı.'),
  v('voice.au.tm.w', 0.2, 'eşik', 'İşitme hücresinden ses belleği hücresine giden sinapsın doğuştan ortalama ağırlığı (her sinaps 0,25 ile 1,75 katı arasında rastgele).'),
  v('voice.au.tm.maxGain', 4, 'kat', 'İşitme–ses belleği sinapsının duyulan seslerle büyüyebileceği en büyük kat (doğuştan ağırlığına göre).'),
  v('voice.au.tm.minGain', 0.25, 'kat', 'İşitme–ses belleği sinapsının küçülebileceği en düşük kat (doğuştan ağırlığına göre).'),
  v('voice.au.tm.rate', 0.0002, '1/iz', 'Başkasının sesi duyulurken işitme–ses belleği sinapsının birlikte etkinlik izi başına büyüme hızı (kendi sesi duyulurken büyümez).'),
  v('voice.au.tm.eligMs', 50, 'ms', 'İşitme–ses belleği sinapsındaki birlikte etkinlik izinin sönme zaman sabiti.'),
  v('voice.memoryDays', 20, 'gün', 'Ses belleğinin duyulmayan seslerin izini doğuştan haline doğru unutma zaman sabiti.'),
  v('voice.consolidateDays', 30, 'gün', 'Ses belleğinde uzun süre tutulan izin kalıcı hale gelme (pekişme) zaman sabiti.'),
  v('voice.attn.teHz', 1, 'Hz', 'Ses belleğinin öğrenmesini açan dikkat vericisi, kameranın tektum hücrelerinin ortalama ateşlemesi bu değere ulaşınca tamdır (ölçüm: hareketsiz oda 0 Hz, önünden geçen bir insan 1,3–3 Hz). Pepperberg 1999, 14. bölüm: yalnız ses kaydından gri papağanlar hiçbir şey öğrenmedi; değer kitaptan değil.'),
  v('voice.practiceTauH', 24, 'sa', 'Ses belleğinin izini geriden izleyen yavaş kopyanın zaman sabiti: bellek bu kopyadan ne kadar uzaksa son bir günde o kadar yeni şey öğrenilmiştir (alıştırma isteği). Pepperberg 1999, 12. bölüm: "none" eğitiminin ilk akşamı Alex yalnızken ona yakın sesi en çok alıştırdı; değer kitaptan değil.'),
  v('voice.practiceFull', 0.02, 'oran', 'Ses belleği sinapslarının yavaş kopyadan toplam uzaklığı, kopyanın toplamının bu payına ulaşınca alıştırma isteği tamdır (ölçüm: biri görülürken 10 s duyulan yeni bir ton yaklaşık 0,012 uzaklık bırakır).'),
  v('voice.attn.arousalGain', 1, 'kat', 'Uyarılma (uyarılma çekirdeğinin vericisi) tamken ses belleğinin dikkat vericisine eklenen pay: heyecan veren bir karşılaşmada duyulan daha çabuk öğrenilir. Pepperberg 1999, 2. bölüm (yazarın çerçevesi): etkileşim ne kadar uyarıyorsa öğrenme o kadar etkili; değer kitaptan değil.'),
  v('voice.attn.fearCut', 1, 'oran', 'Önem sinyali (ürkmeyle yükselen, korku benzeri) tamken ses belleğinin dikkat vericisinden düşülen pay. Pepperberg 1999, 2. bölüm (yazarın çerçevesi): aşırı saldırgan bir model korkuyla girdinin işlenmesini engelliyor; değer kitaptan değil.'),
  v('voice.attn.tauS', 10, 's', 'Ses belleğinin dikkat vericisinin, canlı bir şey (hareket ya da öbür kuş) görülmez olduktan sonra sönme zaman sabiti: bakan kişi bir an başka yere dönse de konuşması öğrenilir.'),

  /* motor side: the voice */
  v('voice.ckCells', 8, 'adet', 'Bir ötüşü başlatan ses öncesi (premotor) hücre sayısı.'),
  v('voice.ckDrive', 1.4, 'eşik', 'Ötüş boyunca ses öncesi hücrelere verilen akım.'),
  v('voice.vmCells', 2, 'adet', 'Her frekans bandının ses kası (motor) hücre sayısı; bandın sesteki payı bu hücrelerin ateşlemesinden okunur.'),
  v('voice.vmRest', 0.7, 'eşik', 'Ses kası hücrelerinin dinlenme akımı (eşiğin altında: ses öncesi hücreler sürmeden ateşlemezler).'),
  v('voice.ck.vm.w', 0.12, 'eşik', 'Ses öncesi hücreden doğuştan ıslığın en güçlü bandındaki ses kası hücresine giden sinapsın ağırlığı.'),
  v('voice.innateHz', 1800, 'Hz', 'Doğuştan ıslığın en güçlü olduğu frekans (öğrenmeden önceki ses).'),
  v('voice.innateWidth', 3, 'bant', 'Doğuştan ıslığın en güçlü bandın iki yanına yayıldığı band sayısı (Gauss genişliği).'),
  v('voice.innateFloor', 0.15, 'oran', 'Doğuştan ıslıkta en zayıf bantlara giden sinapsın en güçlü banda göre oranı (her bant biraz ses verebilir).'),
  v('voice.ck.vm.maxGain', 6, 'kat', 'Ses öncesi–ses kası sinapsının pekiştirmeyle büyüyebileceği en büyük kat (doğuştan ağırlığına göre).'),
  v('voice.ck.vm.top', 0.3, 'eşik', 'Ses öncesi–ses kası sinapsının mutlak üst sınırı (doğuştan zayıf bantlar da bu kadar güçlenebilir).'),
  v('voice.ck.vm.minGain', 0.1, 'kat', 'Ses öncesi–ses kası sinapsının küçülebileceği en düşük kat (doğuştan ağırlığına göre).'),
  v('voice.ck.vm.rate', 0.0002, '1/ateşleme²', 'Bir ötüşten sonra ses öncesi–ses kası sinapsının değişim hızı: pekiştirme × ses öncesi hücrenin ateşlemesi × ses kası hücresinin her zamankinden fazla ya da az ateşlemesi başına.'),
  v('voice.motorDays', 60, 'gün', 'Öğrenilmiş sesin doğuştan ıslığa doğru unutulma zaman sabiti.'),
  v('voice.exploreSd', 0.2, 'eşik', 'Her ötüşte her bandın ses kası hücrelerine gelen değişkenlik akımının standart sapması (ses her seferinde biraz farklı çıkar; öğrenme bu farklardan olur).'),
  v('voice.callMs', 300, 'ms', 'Ses devresinin bir ötüşün sesini kurmak için yaşadığı süre.'),
  v('voice.loudDb', -24, 'dBFS', 'Kuşun kendi sesini kendi kulağında duyduğu toplam düzey (ses enerjisi bantlara paylaştırılır).'),
  v('voice.avgCalls', 20, 'ötüş', 'Kendi sesinin belleğe benzerliğinin beklenen değerini izleyen ortalamanın kaç ötüşü kapsadığı (pekiştirme bu beklentiye göre ölçülür).'),
  v('voice.matchFloor', 10, 'ateşleme', 'Pekiştirme, kendi sesine bellek yanıtının beklenenden farkının beklenene oranıdır; beklenen bundan azsa bu değere bölünür (birkaç ateşlemelik fark haber sayılmaz).'),
  v('voice.daMax', 2, 'oran', 'Bir ötüşten sonraki pekiştirme sinyalinin iki yöndeki en büyük değeri.'),
];
