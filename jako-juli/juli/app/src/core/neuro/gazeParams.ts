/**
 * Parameters of the gaze circuit (see gaze.ts): the map of head postures, the race between them
 * and what reaches it from the tectum and from the camera's gaze cells. All of them are V: chosen
 * so that the circuit behaves like a looking bird in the measurements of tests/unit/gaze.test.ts,
 * not taken from a recording. Currents are in units of the firing threshold (a cell held at 1
 * just fires). The only cited fact is the size of a head saccade (`gaze.yawStep`).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';
import { CLIMBING_BODY_TURN_RAD, FLYING_BODY_TURN_RAD, GROUND_BODY_TURN_RAD, PERCHED_BODY_TURN_RAD } from '../world/bodyTurn';

export const GAZE_PARAMS: ParamDef[] = [
  /* the map of head postures */
  v('gaze.yawSteps', 3, 'adet', 'Baş duruşu haritasının öne bakıştan her iki yana uzandığı sütun sayısı (toplam 7 sütun; en uçta baş 1,8 rad döner).'),
  v('gaze.yawStep', 0.6, 'rad', 'Komşu iki duruş sütunu arasındaki baş dönüşü (34°). İki ve dört sütunluk sıçramalar videodaki 60–70° ve 120–150° baş sıçramalarına denk gelir (BIYOLOJIK-KAYNAKLAR 13. bölüm, "Baş"); değerin kendisi varsayımdır.'),
  v('gaze.pitchRows', 3, 'adet', 'Baş duruşu haritasının satır sayısı: aşağı, ufuk, yukarı.'),
  v('gaze.pitchLowest', -0.35, 'rad', 'En alt satırın baş eğimi (eksi: aşağı). Eski elle yazılmış rastgele bakışın aralığı −0,25..0,3 rad idi. Varsayım.'),
  v('gaze.pitchStep', 0.4, 'rad', 'Komşu iki satır arasındaki eğim farkı; satırlar −0,35, 0,05 ve 0,45 rad olur. Varsayım.'),
  v('gaze.bodyTurnRad', PERCHED_BODY_TURN_RAD, 'rad', 'Konmuş kuşun gövdesinin profilden izleyiciye dönük açısı; duruşların ekranda nereye baktığı buna göre bağlanır. Değer çizimle ortak tek sabitten gelir (core/world/bodyTurn.ts). Kuş yerdeyken, uçarken ya da tırmanırken gövdesi başka açıda çizilir; bakış yürütülürken baş o kipin açısına göre çevrilir (gaze.bodyTurn.ground, .flying, .climbing), böylece çizilen baş her kipte haritanın seçtiği yöne bakar. Kalan tek yanılgı: kabının başında yiyen konmuş kuşun gövdesi kaba dönüktür (0,12 rad); iki lokma arasındaki bakışta baş haritanın seçtiğinden 30° daha az izleyiciye döner. Duruşlar başın ileri eksenine göre bağlıdır; çizilen gaganın ucu bu eksenin 21° altındadır.'),
  v('gaze.bodyTurn.ground', GROUND_BODY_TURN_RAD, 'rad', 'Yerdeki kuşun gövdesinin profilden izleyiciye dönük açısı (çizimle ortak tek sabit, core/world/bodyTurn.ts). Bakış yürütülürken baş bu açıya göre çevrilir; harita yine konmuş kuşun açısıyla bağlıdır.'),
  v('gaze.bodyTurn.flying', FLYING_BODY_TURN_RAD, 'rad', 'Uçan kuşun gövdesinin profilden izleyiciye dönük açısı (çizimle ortak tek sabit, core/world/bodyTurn.ts). Bakış yürütülürken baş bu açıya göre çevrilir.'),
  v('gaze.bodyTurn.climbing', CLIMBING_BODY_TURN_RAD, 'rad', 'Tırmanan kuşun gövdesinin profilden izleyiciye dönük açısı (çizimle ortak tek sabit, core/world/bodyTurn.ts). Bakış yürütülürken baş bu açıya göre çevrilir.'),
  v('gaze.readLevels', 64, 'basamak', 'Başın hedefi okunurken bir duruş grubunun hücrelerinin eşiğe ortalama ne kadar yaklaştığının ayırt edildiği basamak sayısı. Hedef, yarışı kazanan grubun ve komşularının ateşlemesinden ve eşik altı uyarılmasından okunur (kazananın sırasından yatay, sütunundan dikey açı); basamak, okumanın hücre potansiyelinin son hanelerindeki yuvarlama farklarına takılmaması içindir ve başın açısında en çok 0,3°lik bir fark yapar. Varsayım.'),

  /* cells */
  v('gaze.cells', 2, 'adet', 'Her baş duruşu grubundaki hücre sayısı (bakış çok sık sorulduğu için maliyet yüzünden az tutuldu).'),
  v('gaze.nearCells', 2, 'adet', 'Kuşun kendi çerçevesindeki her yakın yön için bakış haritasına girdi veren hücre sayısı (tektumdaki gibi yön başına iki hücre).'),
  v('gaze.camCells', 3, 'adet', 'Kameranın her yanı (kuşun baktığı yan ve arkası) için bakış haritasına girdi veren hücre sayısı.'),
  v('gaze.inhCells', 4, 'adet', 'Duruş haritasının ortak baskılayıcı hücre sayısı: aynı anda yalnız bir duruş kazanır.'),

  /* spontaneous activity and the race */
  v('gaze.restCurrent', 1.25, 'akım', 'Duruş hücrelerinin dinlenme akımı: eşiğin üstündedir, hücreler hep etkindir; soru anında hangisinin önde olduğuna bakılır. Varsayım.'),
  v('gaze.horizonFall', 0.05, 'akım', 'Ufuk satırının altındaki ve üstündeki satırların hücrelerinin kaybettiği akım: kendiliğinden bakışlar çoğunlukla ufka yakındır. Varsayım.'),
  v('gaze.edgeFall', 0.1, 'akım', 'En uç iki sütundaki (baş 1,8 rad dönük) hücrelerin eksik uyarılabilirliği: boynun uç dönüşü çoğunlukla bir şey görünce kazanır. Varsayım.'),
  v('gaze.noise', 0.08, 'akım', 'Her duruş grubunun yavaş arka plan girdisinin standart sapması. Kendiliğinden bakışların rastlantısı zar değil, bu girdidir. Varsayım.'),
  v('gaze.noiseTauS', 1, 's', 'Bu arka plan girdisinin zaman sabiti: iki bakış sorusu arasında ne kadarının unutulduğu. Varsayım.'),
  v('gaze.start', 0.6, 'eşiğin payı', 'Soru anında duruş hücrelerinin zar potansiyellerinin dağıldığı üst sınır: her hücre ateşleme döngüsünün bir yerindedir. Varsayım.'),
  v('gaze.episodeMs', 60, 'ms', 'Bir bakış sorusunun en uzun süresi; bir duruş kazanınca hemen biter.'),
  v('gaze.boundSpikes', 2, 'ateşleme', 'Bir duruş grubunun yarışı kazanması için bu kadar ateşlemeye tek başına önde ulaşması gerekir (iki hücreli grupta: ikisi de ateşlemiş olmalı). Varsayım; tasarımdaki 3 ile hiçbir şey görmeyen kuşun bakış sorularının yalnız %90\'ı karara varıyordu, 2 ile %96–98. Bedeli: 2 ile bakışların çoğu haritanın ilk ateşleme dalgasında, ortak baskılayıcı hücreler daha ateşlemeden belirlenir (hiçbir şey görmeyen kuşta baskılayıcılar karardan önce, karara varan bakışların yalnız %26\'sında ateşledi).'),
  v('gaze.w.self', 0.25, 'akım', 'Aynı duruş grubundaki hücreler arasındaki uyarıcı sinaps ağırlığı.'),
  v('gaze.w.toInh', 0.4, 'akım', 'Duruş hücresinden ortak baskılayıcı hücreye giden sinapsın ağırlığı.'),
  v('gaze.w.fromInh', 0.3, 'akım', 'Ortak baskılayıcı hücreden duruş hücrelerine giden baskılayıcı sinapsın ağırlığı.'),
  v('gaze.adaptMax', 0.3, 'akım', 'Kazanan duruş grubunda biriken uyumun en yüksek akım kaybı: kuş az önce baktığı yere hemen yeniden bakmaz. Varsayım.'),
  v('gaze.adaptVisit', 0.6, 'oran', 'Bir bakışta kazanan grubun uyumunun en yüksek değere yaklaştığı pay.'),
  v('gaze.tiltRad', 0.22, 'rad', 'Harita ufkun bir satır üstünü ya da altını gösterdiğinde başın yana yatışı: gözleri yanda olan kuş yukarı ya da aşağı o yandaki gözünü çevirerek bakar. Varsayım.'),
  v('gaze.holdGain', 0.4, 'akım', 'Bakışı süren duruş grubunun kendi kendini uyarmasının öteki gruplara karşı verdiği üstünlük: uyum bunu yiyince ya da başka yönde bir şey kıpırdayınca bakış biter. Varsayım.'),
  v('gaze.holdTauS', 2.5, 's', 'Bakış sürerken o duruş grubunda uyumun birikme zaman sabiti. Varsayım.'),
  v('gaze.adaptTauS', 4, 's', 'Kazanan duruş grubundaki uyumun sönme zaman sabiti. Varsayım.'),

  /* what reaches the map */
  v('gaze.near.w', 0.45, 'akım', 'Tam ateşleyen bir yakın-yön grubunun, o yöne en iyi bakan duruş grubuna verdiği akım. Ölçüldü (10 Aralık 2026, entegre kuş, gözün 0,25 boy yanından 900 DIP/s ile geçen imleç, 20 kuş, yakın iz tamı 6 ve eşik 0,35 ile): geçişten 0,2 s sonra kuşun arkasında kalan imlece bakışların payı 0,3 ile %40, 0,45 ile %49, 0,6 ile %58 (izsiz %16-19); önündekine %82, %87, %90 (izsiz %71-73); her üçünde de çekim 1 s içinde söner. Hedef verilmediği için değer değişmedi. Varsayım.'),
  v('gaze.near.kappa', 6, 'üs', 'Yakın-yön hücrelerinden duruşlara giden bağlantının yön keskinliği: yön farkının kosinüsünün kuvveti (yarı genişlik yaklaşık 27°).'),
  v('gaze.near.prune', 0.01, 'oran', 'Yakın-yön hücrelerinden duruşlara giden bağlardan en güçlüsünün bu payından zayıf olanlar hiç kurulmaz (etkisi olmayan bağlar maliyet yüzünden yok).'),
  v('gaze.near.full', 6, 'ateşleme', 'Kuşun çevresini gören tektumun bir yöndeki ateşleme izinin tam sayıldığı düzey. Ölçümle ayarlandı (10 Aralık 2026, entegre kuş, 1440 imleç geçişi: gözden 0,1/0,25/0,5/1/2 boy, 300/900/4000 DIP/s, 8 yön, iki yüz, 6 kuş): gözün 0,25-0,5 boy yanından geçen imleçlerde izin en güçlü yöndeki tepe değerinin ortancası 5,93 (0,25 boyda 900 DIP/s ile 6,0, 300 DIP/s ile 10,7; 0,5 boyda 900 DIP/s ile 3,9). Önceki 12 ile böyle bir geçiş yakın-yön hücrelerine tamın ancak yarısı kadar ulaşıyor, bakışı geçişten 0,2 s sonra yalnız 4 puan çekiyordu; 6 ile önündeki imlece %87 (izsiz %71), arkasındakine %49 (izsiz %17).'),
  v('gaze.cam.w', 0.35, 'akım', 'Tam ateşleyen kamera-yanı grubunun, o yanda izleyiciye (odaya) dönük duruşlara verdiği akım. Varsayım.'),
  v('gaze.cam.full', 20, 'ateşleme', 'Kameranın bakış hücrelerinin bir yandaki ateşleme izinin tam sayıldığı düzey. Ölçüldü (10 Aralık 2026, entegre kuş, 6 kuş, eye.test\'in odanın bir kenarında kıpırdayan lekesi ve aynası, 12\'şer döngü): kıpırdayan yandaki izin ortancası 23,7 (%10\'u 8,2\'nin altında, en çok 82,6), durgun odada en çok 4,1. 20 ile, eşik 0,35 iken, durgun odada kamera hücreleri hiç ateşlemedi, kıpırdayan karelerin %95,8\'inde ateşledi ve beynin bakış yanı (out.gaze) gösterdiği karelerin %97,2\'sinde aynı yanı verdi; değer bu yüzden değişmedi.'),
  v('gaze.senseAt', 0.35, 'oran', 'Giriş hücrelerinin (yakın yön, kamera yanı) ateşlemeye başladığı iz düzeyi, tamın payı olarak. Ölçümle ayarlandı (10 Aralık 2026, gaze.near.full ile aynı 1440 geçiş): imlecin geçmediği yönlerde (geçişin en yakın noktasından 112,5°\'den çok ayrı) iz en çok 1,87 (yalnız 0,1 boydan 300 DIP/s ile geçişlerde), 1 boy uzaktan geçişlerde en güçlü yönde en çok 2,0. 0,35 × 6 = 2,1 ile o yönlerin hücreleri geçişlerin %100\'ünde susar (0,3 ile %93,3) ve 1-2 boy uzaktaki imleç bakışı hiç çekmez; kamerada eşik 0,35 × 20 = 7, durgun odanın izi en çok 4,1.'),
  v('gaze.traceTauS', 1.5, 's', 'Görülen bir hareketin bakışı çekebildiği izin sönme zaman sabiti (elle yazılmış 3 saniyelik imleç belleğinin yerine gelir). Varsayım.'),
  v('gaze.eyeMovedLen', 0.05, 'boy', 'Göz, yakın çevrenin yön izinin bırakıldığı yerden bu kadar uzaklaştıysa iz silinir: kuş kendisi hareket ettikten sonra eski yönler artık doğru değildir.'),
  v('gaze.far.w', 0.55, 'oran', 'Gözün çevresindeki görüntüde ışığın değişiminden kalan iz tamken yakın-yön hücrelerine verdiği sürüş, tektum izinin tam sürüşünün payı olarak. Bu yol gözden uzakta kıpırdayan imleci taşır: çevreyi gören retina (RN) ve tektum (TN) hücreleri 2 boy ve daha uzakta hiç ateşlemez (ölçüldü 11 Aralık 2026). Değer ölçümle seçildi (6 kuş, her hücrede yaklaşık 50 bakış): imleç kuşun arkasından 900 DIP/s ile geçince sonraki bakış o yana yarım boyda %79, 1 boyda %62, 2 boyda %47 gider (geçiş yokken %17); 4 boyda %20, yani bu sayıda denemeyle geçiş yokkenkinden ayırt edilemez (bir standart hata yaklaşık 5 puan). 300 DIP/s ile arkadan %51, %44, %40, %29 (geçiş yokken %27). Kuşun önünden geçen imleçte çekim ölçülemez: kuş zaten bakışlarının yaklaşık %83\'ünde önüne bakar (yarım boyda %100, 1 boyda %96, 2 boyda %85, 4 boyda %82). Bakış imlecin yanına gider, imlecin tam yönüne değil (arkadan geçişte imlecin durduğu yerin 45° yakınına giden bakışlar 900 ve 300 DIP/s ile %2-29). Arkadan geçişte pay %80\'i aşmaz. Varsayım.'),
  v('gaze.far.full', 1, 'ışık değişimi', 'Bir yöndeki ışık değişimi izinin (o yönün ışığındaki değişimlerin toplamı, ışık 0..1) sürüşü tam yaptığı düzey. Eşikle tam arasında sürüş izin logaritmasıyla büyür: iki kat uzaktaki imlecin yarı büyüklükteki değişimi sürüşten her yerde aynı adımı düşer. Varsayım.'),
  v('gaze.far.at', 0.025, 'ışık değişimi', 'Işık değişimi izinin yakın-yön hücrelerini sürmeye başladığı düzey; altında iz bakışı hiç çekmez. Duran imleç ışığı değiştirmez, iz bırakmaz: ölçümde 6 s önce konmuş duran imleç bakışı geçiş yokkenkinden fazla çekmedi. Varsayım; değer ölçümle seçildi.'),
];
