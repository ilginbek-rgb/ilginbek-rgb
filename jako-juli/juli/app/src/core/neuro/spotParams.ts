/**
 * Parameters of the landing circuit (see spot.ts). No number of it comes from a measurement: all
 * are V. Currents are in units of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const SPOT_PARAMS: ParamDef[] = [
  v('spot.slots', 32, 'adet', 'İniş devresinin bir bakışta taşıdığı durma yeri sayısı. Seçilen alanda bundan çok yer görülürse eşit aralıkla seyreltilir (elle: gözün bir bakışta aldığı yer sayısı).'),
  v('spot.cells', 4, 'adet', 'Bir durma yerinin iniş hücresi sayısı (yarışan grup).'),
  v('spot.senseCells', 2, 'adet', 'Bir durma yerinin üç duyusunun (çevresindeki boş yer, yakınlık, yolun açıklığı) her birini taşıyan hücre sayısı.'),
  v('spot.settleMs', 30, 'ms', 'Duyu hücrelerinin, iniş hücreleri serbest bırakılmadan önce ateşlediği süre.'),
  v('spot.episodeMs', 120, 'ms', 'İniş hücrelerinin bir yarışının en uzun süresi.'),
  v('spot.boundSpikes', 8, 'ateşleme', 'Yarışı, bu kadar ateşlemeye ilk ulaşan ve o an tek başına önde olan yerin hücreleri kazanır; süre içinde öne geçen olmazsa yer seçilmez, kuş o an gitmez.'),
  /* what the eye gives of each place (transduction, hand-written) */
  v('spot.roomLen', 0.3, 'beden boyu', 'Bir yerin çevresindeki boş durma yerini taşıyan hücrelerin alıcı alanının genişliği (çan eğrisinin sapması), yüzey boyunca. Dalın ucundaki ya da bir bedenin yanındaki yerin alanının bir kısmı boş kalır: hücreleri daha az ateşler.'),
  v('spot.nearLen', 2, 'beden boyu', 'Yakınlık hücreleri bu uzaklıktaki bir yer için yarı hızda ateşler: yer göze 1 / (1 + uzaklık / bu) kadar büyük görünür.'),
  /* onto the landing cells */
  v('spot.w.room', 0.2, 'akım', 'Çevresi tümüyle boş görülen bir yerin boş yer hücrelerinin o yerin iniş hücrelerine verdiği akım.'),
  v('spot.w.near', 0.2, 'akım', 'Kuşun tam dibindeki bir yerin yakınlık hücrelerinin o yerin iniş hücrelerine verdiği akım.'),
  v('spot.w.open', 0.15, 'akım', 'Yolu açık görülen bir yerin hücrelerinin o yerin iniş hücrelerine verdiği akım.'),
  v('spot.go', 1.15, 'akım', 'Gitme komutunun her yerin iniş hücrelerine verdiği akım (eşiğin üstünde: duyular olmadan da her yerin hücreleri ateşler; duyular yalnız hangisinin önce varacağını değiştirir).'),
  v('spot.hold', 3, 'akım', 'Gitme komutuna dek iniş hücrelerini tutan akım; yer görülmeyen yuvaları hep tutar.'),
  v('spot.wander', 0.06, 'akım', 'Her yerin iniş hücrelerine düşen, her yarışta yeniden çekilen arka plan akımının sapması.'),
  v('spot.cellNoise', 0.05, 'akım', 'İniş hücrelerinin zar gürültüsü (milisaniye başına sapma).'),
  v('spot.w.self', 0.05, 'akım', 'Aynı yerin iniş hücreleri arasındaki sinaps ağırlığı.'),
  v('spot.w.toInh', 0.05, 'akım', 'İniş hücresinden ortak baskılayıcı hücreye sinaps ağırlığı.'),
  v('spot.w.fromInh', 0.05, 'akım', 'Ortak baskılayıcı hücreden iniş hücresine sinaps ağırlığı (yerler birbirini tutar).'),
];
