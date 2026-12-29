/**
 * Parameters of the gait circuit (see gait.ts). What it rests on was read only as abstracts
 * (Steeves, Sholomenko & Webster 1987; Sholomenko, Funk & Steeves 1991: geese and ducks). Only the
 * order comes from there (stepping at a weaker stimulus than wing flapping); no number of the cells
 * comes from a measurement. All are V. Currents are in units of the firing threshold (a cell held
 * at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const GAIT_PARAMS: ParamDef[] = [
  v('gait.cells', 6, 'adet', 'Gidiş devresinde komut, uyarılmışlık, sürüş, adım, sıçrama ve kanat gruplarının her birindeki hücre sayısı.'),
  v('gait.driveCells', 24, 'adet', 'İnen sürüş hücrelerinin sayısı. Az hücre hep birlikte ateşler: sürüş havuzlara kesik kesik ulaşır, hangi biçimin çıkacağı sürüşün gücüne değil vuruların denk geldiği ana bağlı kalır.'),
  v('gait.warmMs', 40, 'ms', 'Bir gidiş yarışından önce bedenin kendi yerini taşıyan hücrelerin tek başına ateşlediği süre: kuş zaten orada duruyordu, hedef yeni seçildi.'),
  v('gait.settleMs', 40, 'ms', 'Hedef seçildikten sonra, üç havuz serbest bırakılmadan önce sürüş hücrelerinin duyulardan gelenle yerine oturduğu süre.'),
  v('gait.episodeMs', 100, 'ms', 'Adım, sıçrama ve kanat hücrelerinin bir yarışının en uzun süresi.'),
  v('gait.boundSpikes', 12, 'ateşleme', 'Yarışı, bu kadar ateşlemeye ilk ulaşan havuz kazanır; süre içinde hiçbiri ulaşamazsa ya da ikisi aynı anda ulaşırsa kuş yola çıkmaz (yer devresindeki kural).'),
  /* the place code of the way on foot */
  v('gait.fieldLen', 0.4, 'beden boyu', 'Gidiş devresindeki küçük alanlı yer hücrelerinin alan genişliği (çan eğrisinin sapması), ayakla gidilen yol boyunca. Hedef bundan çok yakınsa hedefin kodu bedenin kendi yerinin koduyla örtüşür ve sürüşe bir şey katmaz; birkaç katı uzaktaysa hiç örtüşmez. Varsayım (V): mesafeye bağımlılığın yakın ölçeği budur, ölçüm yok.'),
  v('gait.farFieldLen', 4, 'beden boyu', 'Büyük alanlı yer hücrelerinin alan genişliği: birkaç adımlık yolu odanın öbür ucundaki hedeften ayırır. Varsayım (V): mesafeye bağımlılığın uzak ölçeği budur, ölçüm yok.'),
  v('gait.mapCells', 33, 'adet', 'Ayakla gidilen yol boyunca dizili yer hücresi sayısı (bedenin yeri ve hedefin yeri için ayrı ayrı).'),
  v('gait.mapStepFields', 0.25, 'alan genişliği', 'Komşu iki yer hücresinin alan merkezleri arasındaki uzaklık, alan genişliği biriminde.'),
  v('gait.mapBehindFields', 2, 'alan genişliği', 'Yer hücresi dizisinin bedenin arkasına ve en uzak hedefin ötesine taşan kısmı, alan genişliği biriminde. Dizinin ucundan bu kadar içeride kalan yerden uzaktaki her hedef aynı yerde görülür (ayakla gidilemeyen yer de).'),
  v('gait.mapBase', 0.8, 'akım', 'Alanının dışındaki bir yer hücresine gelen taban akım (eşiğin altında).'),
  v('gait.mapGain', 1, 'akım', 'Alanının tam ortasındaki bir yer hücresine tabanın üstüne eklenen akım.'),
  v('gait.w.hold', 2, 'akım', 'Bedenin yerini taşıyan hücre tam ateşlerken aynı noktanın hedef hücresini baskıladığı akım: hedef bedenin olduğu yerdeyse hedef hücresi susar.'),
  /* the descending drive */
  v('gait.driveRest', 0.85, 'akım', 'İnen sürüş hücrelerinin dinlenim akımı (eşiğin altında).'),
  v('gait.w.place', 0.33, 'akım', 'Hedefin yeri bedenin yeriyle hiç örtüşmezken hedefin küçük alanlı yer hücrelerinin sürüş hücrelerine verdiği akım.'),
  v('gait.w.farPlace', 0.6, 'akım', 'Hedefin yeri bedenin yeriyle hiç örtüşmezken hedefin büyük alanlı yer hücrelerinin sürüş hücrelerine verdiği akım.'),
  v('gait.w.command', 0.14, 'akım', 'Karar devresinin süren kanalı tam ateşlemişken komut hücrelerinin sürüş hücrelerine verdiği akım; komut hücreleri kanalın ateşlediği oranda ateşler.'),
  v('gait.w.arousal', 0.6, 'akım', 'Tam uyarılmışken uyarılmışlık hücrelerinin sürüş hücrelerine verdiği akım; bu hücreler uyarılmışlık oranında ateşler.'),
  /* the three pools */
  v('gait.go', 1.15, 'akım', 'Yola çıkma komutunun adım, sıçrama ve kanat hücrelerinin üçüne de verdiği akım (eşiğin üstünde: sürüş olmadan da adım hücreleri ateşler, kuş yürür).'),
  v('gait.bias.hop', -0.27, 'akım', 'Sıçrama hücrelerini sürekli tutan akım: adım hücrelerinden zor ateşlerler.'),
  v('gait.bias.wing', -1.79, 'akım', 'Kanat hücrelerini sürekli tutan akım: en zor onlar ateşler.'),
  v('gait.w.step', 0.1, 'akım', 'Sürüş hücreleri tam ateşlerken adım hücrelerine verdiği akım.'),
  v('gait.w.hop', 0.8, 'akım', 'Sürüş hücreleri tam ateşlerken sıçrama hücrelerine verdiği akım.'),
  v('gait.w.wing', 2.18, 'akım', 'Sürüş hücreleri tam ateşlerken kanat hücrelerine verdiği akım. Sıra (adım en az, kanat en çok) Steeves ve ark. 1987 özetindeki eşik sırasından; sayılar varsayım.'),
  v('gait.cannot', 3, 'akım', 'Gövdenin o an yapamadığı biçimin hücrelerini tutan akım (bacağın yetmediği sıçrama, ayakla yolu olmayan hedef).'),
  v('gait.wander', 0.08, 'akım', 'Adım, sıçrama ve kanat hücrelerine düşen, her yarışta yeniden çekilen arka plan akımının sapması.'),
  v('gait.cellSpread', 0.04, 'akım', 'Sürüş, adım, sıçrama ve kanat hücreleri arasındaki bireysel eşik farkı (±).'),
  v('gait.cellNoise', 0.05, 'akım', 'Sürüş, adım, sıçrama ve kanat hücrelerinin zar gürültüsü (milisaniye başına sapma); hücreleri eşzamanlı ateşlemekten çıkarır.'),
];
