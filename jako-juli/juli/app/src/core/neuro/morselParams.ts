/**
 * Parameters of the circuit that chooses the morsel (see morsel.ts). That birds learn what food is
 * worth from its taste after they have eaten it, and that a food eaten much of lately is wanted
 * less for a while, are taken here as assumptions; no recording of a parrot was read for them. All
 * numbers are V. Currents are in units of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const MORSEL_PARAMS: ParamDef[] = [
  v('mor.cells', 10, 'adet', 'Lokma devresinde her yem türü için görme hücresi ve isteme hücresi sayısı.'),
  v('mor.tasteCells', 8, 'adet', 'Lokma devresinde her tat özelliğinin (yağ, şeker, çıtırlık) hücre sayısı.'),
  v('mor.episodeMs', 200, 'ms', 'Bir lokmaya bakışta görülen yemlerin hücrelerinin yarıştığı süre.'),
  v('mor.readFromMs', 60, 'ms', 'Yarışta ateşlemelerin sayılmaya başlandığı an (öncesi devrenin oturması).'),
  v('mor.seeBase', 0.50, 'akım', 'Kapta az da olsa görülen bir yemin görme hücrelerine eşiğin üstünde verdiği akım.'),
  v('mor.seeGain', 0.30, 'akım', 'Kabın görülen yüzünü bütünüyle kaplayan bir yemin görme hücrelerine buna eklediği akım.'),
  v('mor.w.see', 0.5, 'akım', 'Görülen yemin, hiç tadılmamışken, kendi isteme hücrelerine verdiği akım (renk çekiciliği ayrı).'),
  v('mor.w.colour', 0.2, 'akım', 'Canlı rengin doğuştan çekiciliği: renk canlılığı 1 olan yemin isteme hücrelerine eklenen akım.'),
  v('mor.optionRest', 0.6, 'akım', 'İsteme hücrelerinin dinlenim akımı (eşiğin altında).'),
  v('mor.cellNoise', 0.12, 'akım', 'İsteme hücrelerinin milisaniyelik akım gürültüsü (aynı kaba her bakışta aynı lokmayı seçmesin).'),
  v('mor.wander', 0.03, 'akım', 'Her bakışta her yemin isteme hücrelerine düşen ortak, rastgele arka plan akımının sapması (beynin sürüp giden etkinliği; bakıştan bakışa değişir).'),
  v('mor.w.taste', 0.6, 'akım', 'Bir tat özelliği tam uyarılmışken sürpriz hücrelerine ilettiği akım; bireyin doğuştan tat duyarlılığıyla çarpılır.'),
  v('mor.learnRate', 0.00012, '1/güncelleme', 'Görülen yemden isteme hücrelerine giden bağların, sürpriz sinyaliyle öğrenme hızı.'),
  v('mor.learnMaxGain', 3, 'kat', 'Bu bağların doğuştaki ağırlığının en çok kaç katına çıkabileceği.'),
  v('mor.learnMinGain', 0.4, 'kat', 'Bu bağların doğuştaki ağırlığının en az kaç katına inebileceği.'),
  v('mor.expectRate', 0.0001, '1/güncelleme', 'Görülen yemin sürpriz hücrelerini baskılayan beklenti temaslarının öğrenme hızı.'),
  v('mor.expectMax', 3, 'akım', 'Bir yemin öğrenilmiş beklentisinin sürpriz hücrelerinden en çok çekebileceği akımın ölçeği.'),
  v('mor.driftDays', 60, 'gün', 'Uzun süre görülmeyen bir yemin öğrenilmiş değerinin doğuştaki değere dönme zaman sabiti.'),
  v('mor.tirePerBite', 0.012, 'akım', 'Yutulan her lokmanın o yemin isteme hücrelerini yorduğu akım (çok yenen yem bir süre daha az istenir).'),
  v('mor.tireTauMin', 40, 'dk', 'O yorgunluğun geçme zaman sabiti.'),
];
