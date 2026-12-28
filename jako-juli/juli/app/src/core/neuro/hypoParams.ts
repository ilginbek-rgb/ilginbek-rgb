/**
 * Parameters of the hypothalamic circuit of reproduction (see hypo.ts). What the circuit is made
 * of (GnRH-I cells under photoperiodic, social and steroid drive; inhibitory GnIH cells; VIP cells
 * that drive prolactin; oestradiol-sensitive cells of the medial preoptic nucleus) is anatomy
 * described for birds (see docs/BIYOLOJIK-KAYNAKLAR.md, "Üreme"). The strengths are V: chosen so
 * that the circuit behaves as the sources describe a female parrot (a long day alone is not
 * enough; a mate and a cavity are, and since the grey parrot lives near the equator, where the day
 * is about 12 h all year, they are enough without a long day; the long day only helps; progesterone from a complete follicle brings the
 * surge; eggs under the brood patch end the clutch), not measured in a recording. Currents are in
 * units of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const HYPO_PARAMS: ParamDef[] = [
  v('hypo.cells', 12, 'adet', 'Hipotalamus devresinde her hücre grubunun hücre sayısı.'),
  v('hypo.episodeMs', 150, 'ms', 'Her yavaş adımda hipotalamus hücrelerinin ateşlemesinin sayıldığı süre.'),
  v('hypo.warmMs', 50, 'ms', 'Sayımdan önce hücrelerin o anki girdilerle ısındığı süre (sayılmaz).'),
  v('hypo.everyS', 300, 's', 'Hipotalamus hücrelerinin bir bölümünün aralığı (hormonların zaman sabitleri bir saat ve üstü; arada son ateşleme geçerli kalır).'),
  v('hypo.cellNoise', 0.08, 'akım', 'GnRH, VIP ve POM hücrelerinin akım gürültüsü (aynı girdiye her seferinde aynı yanıt olmasın).'),
  v('hypo.fullCurrent', 3, 'akım', 'GnRH ve VIP hücrelerinin çıktısının tam (1) sayıldığı sabit akımdaki ateşleme hızı bu akıma göre ölçülür.'),
  v('hypo.gnrhMatureDrive', 0.85, 'akım', 'Ergen GnRH-I hücresinin kendi uyarılabilirliği (olgunluk 1 iken); tek başına eşiğin altında.'),
  v('hypo.w.photo', 0.2, 'akım', 'Uzun gün (derin beyin fotoreseptörleri, T3) hücrelerinin tam etkinliğinin GnRH hücrelerine verdiği akım.'),
  v('hypo.w.photoVip', 0.3, 'akım', 'Uzun gün hücrelerinin VIP hücrelerine verdiği akım (uzun günde prolaktin biraz artar).'),
  v('hypo.w.pomGnrh', 0.85, 'akım', 'POM (medial preoptik) hücrelerinin tam etkinliğinin GnRH hücrelerine verdiği akım.'),
  v('hypo.w.pomVip', 0.2, 'akım', 'POM hücrelerinin VIP hücrelerine verdiği akım.'),
  v('hypo.pomBase', 0.55, 'akım', 'POM hücrelerinin oestradiolsüz kendi uyarılabilirliği.'),
  v('hypo.pomE2', 0.5, 'akım', 'Oestradiolün tepe düzeyinde POM hücrelerine eklediği uyarılabilirlik (steroid duyarlı hücreler).'),
  v('hypo.w.mate', 0.6, 'akım', 'Yakındaki eşin görüntüsünü taşıyan hücrelerin POM hücrelerine verdiği akım.'),
  v('hypo.w.cavity', 0.5, 'akım', 'Kovuğun içinde olmayı taşıyan hücrelerin POM hücrelerine verdiği akım.'),
  v('hypo.w.touch', 0.45, 'akım', 'Kloaka derisinden gelen aktarım hücrelerinin (TCH) POM hücrelerine verdiği akım.'),
  v('hypo.w.skin', 4, 'akım', 'Kloaka derisi mekanoreseptörlerinin aktarım hücrelerine (TCH) verdiği akım, sinaps yorulmadan önce.'),
  v('hypo.skin.pressCurrent', 2.5, 'akım', 'Kloaka derisine değen temasın mekanoreseptörlerde oluşturduğu uyarı akımı (sabit basınç; varsayım).'),
  v('hypo.skin.adaptInc', 0.25, 'akım', 'Mekanoreseptör her ateşlediğinde biriken uyum akımı: süren dokunmada ateşleme kendiliğinden azalır (kuşlarda hızlı uyumlu deri reseptörleri; kaynak açılmadı).'),
  v('hypo.skin.adaptTauMs', 800, 'ms', 'Mekanoreseptörlerin uyum akımının sönme zaman sabiti; dokunma bitince duyarlılığın geri gelişi.'),
  v('hypo.skin.use', 0.3, 'oran', 'Reseptörden aktarım hücresine sinapsın her ateşlemede tükettiği kaynak payı (sinaps yorgunluğu).'),
  v('hypo.skin.feelMaxS', 2, 's', 'Bir seferde hissedilen en uzun basınç: ana süreç temas büyüdükçe çeyrek saniyede bir bildirir; daha uzun bir bildirim (takılan program) bu kadar hissedilir, dakikalarca koşulmaz.'),
  v('hypo.skin.recoverMs', 3000, 'ms', 'Yorulan reseptör sinapsının kaynaklarını geri kazanma zaman sabiti.'),
  v('hypo.w.p4', 1.6, 'akım', 'Progesteron duyarlı hücrelerin tam etkinliğinin GnRH hücrelerine verdiği akım (olgun folikülün olumlu geri beslemesi, LH dalgası).'),
  v('hypo.w.gnih', 0.6, 'akım', 'GnIH hücrelerinin tam etkinliğinin GnRH hücrelerini baskılayan akımı.'),
  v('hypo.gnihBase', 0.6, 'akım', 'GnIH hücrelerinin kendi uyarılabilirliği (gündüz, sakin kuşta eşiğin altında).'),
  v('hypo.gnihStress', 0.8, 'akım', 'Stresin (kortikosteron) GnIH hücrelerine verdiği akım (stres 1 iken).'),
  v('hypo.gnihDark', 0.6, 'akım', 'Karanlığın (melatonin) GnIH hücrelerine verdiği akım.'),
  v('hypo.w.prl', 1.1, 'akım', 'Prolaktin duyarlı baskılayıcı hücrelerin tam etkinliğinin GnRH hücrelerini baskılayan akımı (kuluçkada yumurtlama durur).'),
  v('hypo.vipBase', 0.55, 'akım', 'VIP hücrelerinin kendi uyarılabilirliği.'),
  v('hypo.w.brood', 1.2, 'akım', 'Kuluçka lekesine değen yumurtaları taşıyan dokunma hücrelerinin VIP hücrelerine verdiği akım.'),
];
