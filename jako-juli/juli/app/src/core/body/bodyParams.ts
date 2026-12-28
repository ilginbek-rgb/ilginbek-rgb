/**
 * Parameter definitions of the body's posture arithmetic in the core (core/body/pose.ts,
 * core/body/reachPose.ts) and of what the beak can meet (core/behaviour/brain.ts): the speeds at
 * which the body follows its pose channels, the bounds and the shares of a reach, the toes' grip
 * (22 Dec 2026, §22.23h). Until then these numbers stood in the code without the registry; their
 * values did not change in the move. Lengths are in body lengths ("bird units", beak tip to tail
 * tip). The solver's purely numerical settings (step, wall weights, the number of steps and
 * shares) are not here; they say "sayısal" where they stand.
 */
import type { ParamDef } from '../types';
import { kz, v } from '../bio/paramDefsA';
import { REACH_BODY_TURN_RAD } from '../world/bodyTurn';

/** Frame by frame reading of two greys eating and drinking at a bowl (pose.ts, "Reaching down into a bowl"). */
const REACH_VIDEOS =
  'YouTube VVnsZFKCvQQ (4,0–28,75 s) ve yYO1nBesLeY (34–37,75 s), kare kare okundu (18 Aralık 2026; motor oturum notu "motor-yeme-durus-tasarim"): iki kuş, on kare, yaklaşık 10° okuma duyarlığı.';

const omega = (channel: string, value: number, what: string): ParamDef =>
  v(`body.omega.${channel}`, value, 'rad/s', `Poz kanalı "${what}": vücudun bu kanalı izleme hızı (yayın doğal frekansı); çizim de çekirdek de aynı yayı kullanır. Hızlı kanallar 6 Hz kanat çırpışını ve göz kırpmayı yaymamalı; değer gözle seçildi.`);

export const BODY_PARAMS: ParamDef[] = [
  /* ---- how fast the body follows its pose channels ---- */
  omega('bodyPitch', 16, 'Gövdenin eğimi'),
  omega('crouch', 18, 'Çömelme'),
  omega('fluff', 6, 'Tüy kabartma'),
  omega('lean', 12, 'Öne/yana eğilme'),
  omega('headYaw', 22, 'Başın sağa-sola dönüşü'),
  omega('headPitch', 22, 'Başın aşağı-yukarı eğimi'),
  omega('headRoll', 22, 'Başın yana yatışı'),
  omega('headTuck', 7, 'Başı sırta gömme'),
  omega('headReach', 22, 'Başın kendi tüylerine uzanması'),
  omega('beakOpen', 40, 'Gaganın açılması'),
  omega('eyeClosed', 30, 'Göz kapağı'),
  omega('wingSpread', 22, 'Kanat açma'),
  omega('wingSide', 22, 'Hangi kanadın açıldığı'),
  omega('wingFlap', 90, 'Kanat çırpma (uçuş dışı)'),
  omega('tailFan', 14, 'Kuyruğu yelpaze gibi açma'),
  omega('tailLift', 14, 'Kuyruğu kaldırma'),
  omega('legsForward', 18, 'Bacakları öne alma'),
  omega('legBack', 14, 'Bacağı geriye uzatma'),
  omega('foot', 24, 'Ayağın kavrama, kaldırma ve uzanma'),

  /* ---- a reach: bounds and shares of the chain ---- */
  v('body.reach.lean', 0.04, 'boy', 'Tam uzanmada gövdenin ayakların üstünde kaba doğru öne kayması; kaynaksız, çizimde gözle seçildi.'),
  v('body.reach.bodyMinRad', -0.75, 'rad', 'Gagayı bir noktaya götüren çözücüde (solveBeak) gövde ekseninin en aşağı eğimi; kaynaksız sınır.'),
  v('body.reach.bodyMaxRad', 1.35, 'rad', 'Gagayı bir noktaya götüren çözücüde (solveBeak) gövde ekseninin en dik duruşu; kaynaksız sınır.'),
  v('body.reach.curlMinRad', -2.4, 'rad', 'Aynı çözücüde boynun üç ekleminin toplam bükülmesinin geriye en çok değeri; kaynaksız sınır.'),
  v('body.reach.curlMaxRad', 2.4, 'rad', 'Aynı çözücüde boynun üç ekleminin toplam bükülmesinin öne en çok değeri; kaynaksız sınır.'),
  v('body.reach.bendShare1', 0.5, 'oran', 'Aşağı uzanmada boynun karın yönüne bükülmesinin ilk (dipteki) ekleme düşen payı: S en çok tabanda açılır.'),
  v('body.reach.bendShare2', 0.3, 'oran', 'Aşağı uzanmada boynun karın yönüne bükülmesinin ikinci ekleme düşen payı.'),
  v('body.reach.bendShare3', 0.2, 'oran', 'Aşağı uzanmada boynun karın yönüne bükülmesinin üçüncü (başa yakın) ekleme düşen payı.'),
  kz('body.reach.stretchMax', 0.3, 'oran', 'Uzanırken boynun en çok uzaması, dinlenme uzunluğunun payı olarak (videolarda boy 1,03–1,30 katına çıktı).', REACH_VIDEOS),
  kz('body.reach.beakLineDeg', -57, 'derece', 'Gaga kaptayken gözden gaga ucuna çizginin ufka açısı; başka bir şey istemediğinde tutulan değer (videolarda ortanca).', REACH_VIDEOS),
  kz('body.reach.beakLineMinDeg', -81, 'derece', 'Gözden gaga ucuna çizginin ufka açısının aşağı sınırı (videolarda görülen en dik değer).', REACH_VIDEOS),
  kz('body.reach.beakLineMaxDeg', -42, 'derece', 'Gözden gaga ucuna çizginin ufka açısının yukarı sınırı (videolarda görülen en yatık değer).', REACH_VIDEOS),
  kz('body.reach.foldMinDeg', -20, 'derece', 'Uzanırken boynun gövdeden açılabileceği en çok açı, kuşun kendi duruşuna göre (videolarda boyun göğse katlanmıyor).', REACH_VIDEOS),
  kz('body.reach.foldMaxDeg', 15, 'derece', 'Uzanırken boynun gövdeye doğru katlanabileceği en çok açı, kuşun kendi duruşuna göre.', REACH_VIDEOS),
  v('body.reach.bendMaxRad', 1.2, 'rad', 'Aşağı uzanmada boynun karın yönüne bükülmesinin iki yöndeki sınırı; pratikte katlanma bandı daha önce sınırlar.'),
  v('body.reach.pullBody', 4e-4, 'ağırlık', 'Aşağı uzanma çözücüsünde gövde eğiminin kuşun kendi duruşuna geri çekilmesinin ağırlığı (kaçırılan mesafenin karesine karşı); oranlar seçildi: gövde en az kıpırdar.'),
  v('body.reach.pullBend', 1e-4, 'ağırlık', 'Aynı çözücüde boyun bükülmesinin kuşun kendi duruşuna geri çekilmesinin ağırlığı; seçilmiş oran, kaynaksız.'),
  v('body.reach.pullStretch', 2e-4, 'ağırlık', 'Aynı çözücüde boyun uzamasının dinlenme uzunluğuna geri çekilmesinin ağırlığı; seçilmiş oran, kaynaksız.'),
  v('body.reach.pullBeak', 1e-4, 'ağırlık', 'Aynı çözücüde göz-gaga çizgisinin tutulan açısına geri çekilmesinin ağırlığı; seçilmiş oran, kaynaksız.'),

  /* ---- the feet and the bowl ---- */
  v('body.toeRadius', 0.013, 'boy', 'Parmakların kavradıkları şeyin çevresindeki yarıçapı: kalçaların ortası bu kadar yukarıda durur.'),
  v('body.bowlTurnFrom', 0.2, 'oran', 'Gövde yana dönükken (dönüşün kosinüsünün mutlak değeri) yandan uzanmanın başladığı pay.'),
  v('body.bowlTurnFull', 0.95, 'oran', 'Gövde yana dönükken (dönüşün kosinüsünün mutlak değeri) yandan uzanmanın tam yapıldığı pay.'),
  v('body.reachTurnRad', REACH_BODY_TURN_RAD, 'rad', 'Konmuş kuş tüneğin ucundaki kaptan yer ya da içerken gövdesinin profilden izleyiciye dönük açısı: kap tüneğin düzleminde, gaga da onunla aynı düzlemde olmalı. Değer çizimle ortak tek sabitten gelir (core/world/bodyTurn.ts); gözle seçildi.'),
  v('body.turnRestRadS', 1e-3, 'rad/s', 'Gövdenin yönünü değiştirirken bundan yavaş dönen gövde durmuş sayılır (dönüşün sönümü burada sıfıra çekilir); kaynaksız eşik.'),

  /* ---- the drawn and solved body: pose constants moved from the drawing into the core (§170) ---- */
  v('body.toe.openProx', -0.12, 'rad', 'Gevşek açık bir parmağın ilk ekleminin bükülmesi (ayak havadayken); çizimde gözle seçildi.'),
  v('body.toe.openDist', 0.05, 'rad', 'Gevşek açık bir parmağın ikinci ekleminin bükülmesi (ayak havadayken); çizimde gözle seçildi.'),
  v('body.toe.flatProx', 0.04, 'rad', 'Düz zemine basan parmağın ilk ekleminin bükülmesi; çizimde gözle seçildi.'),
  v('body.toe.flatDist', 0.2, 'rad', 'Düz zemine basan parmağın ikinci ekleminin bükülmesi; çizimde gözle seçildi.'),
  v('body.toe.fistProx', 1.05, 'rad', 'Havada yumruk gibi kapanmış parmağın ilk ekleminin bükülmesi; çizimde gözle seçildi.'),
  v('body.toe.fistDist', 1.25, 'rad', 'Havada yumruk gibi kapanmış parmağın ikinci ekleminin bükülmesi; çizimde gözle seçildi.'),
  v('body.restBodyAngle', 0.85, 'rad', 'Gevşek konmuş duruşta gövde ekseninin yataydan yüksekliği (papağan dik oturur); çizimde gözle seçildi.'),
  v('body.levelFlightAngle', 0.05, 'rad', 'Düz uçuşta (bodyPitch = -0,6) gövde ekseninin yataydan yüksekliği; çizimde gözle seçildi.'),
  v('body.flareAngle', 1.5, 'rad', 'Konma frenlemesinde (bodyPitch = +0,9) gövde ekseninin yataydan yüksekliği; çizimde gözle seçildi.'),
  v('body.hipHeightTall', 0.14, 'boy', 'Dik duran kuşta kalçaların ayak tabanlarından yüksekliği; çizimde gözle seçildi.'),
  v('body.hipHeightCrouch', 0.085, 'boy', 'Tam çömelmiş kuşta kalçaların ayak tabanlarından yüksekliği; çizimde gözle seçildi.'),
  v('body.groundExtraHeight', 0.035, 'boy', 'Düz zeminde yürürken bacaklar tünektekinden daha düz: kalçalar bu kadar yüksekte; çizimde gözle seçildi.'),
  v('body.reach.headPitch', -1.1, 'rad', 'Gaga ucu kaptayken başın eğimi (gaga aşağı, kaba doğru); çizimde gözle seçildi.'),
  v('body.reach.neckLeanStretch', 0.35, 'oran', 'Uzanacak nokta yokken tam eğilmede (yeme ya da su için) boynun dinlenme uzunluğuna göre uzaması; ölçülmedi, çizilen modelde başın göğsü aşması için seçildi.'),
  v('body.reach.leanBody', 0.75, 'rad', 'Uzanacak nokta yokken tam eğilmede gövdenin bıraktığı eğim (dikten yaklaşık yataya); çizimde gözle seçildi.'),
  v('body.reach.leanHeadFollows', 0.5, 'oran', 'Tam eğilmede başın gövde eğimini izleyen payı (kalanını yatay tutar); çizimde gözle seçildi.'),
  v('body.wing.handLag', 0.6, 'rad', 'Uçuşta kanat çırpışında elin vuruşunun kolun vuruşunun ne kadar gerisinde kaldığı (vuruşun açısı olarak); çizimde gözle seçildi.'),
  v('body.rearedTurnMax', 0.6, 'rad', 'Havada gövde dikleşince (kalkış, konma frenlemesi) gövdenin izleyiciye fazladan dönüşünün en büyüğü: tam profilde açık kanatlar ve kuyruk kenardan okunmazdı; gözle seçildi.'),
  v('body.centreOverFeet', 0.8, 'oran', 'Gövde merkezinin ayakların üstünde tutulma payı: gövde eğildikçe merkezin öne kayan yolunun bu kadarı kalçalar geri alınarak karşılanır (çizimin placeBody hesabı ve çekirdeğin gaga zinciri aynı sayıyı kullanır); gözle seçildi.'),
  v('body.nearSolidsLen', 1.5, 'boy', 'Ayaklardan bu kadar boy içindeki katı nesneler gaganın değebileceği şeyler sayılır (uzanma yolunun çarpışma denetimi).'),
];
