/**
 * Parameters of the feet (see feet.ts). That a standing bird draws up one foot and changes feet is
 * plain to see in any parrot; how fast a standing foot tires, and how often a grey changes feet,
 * was not looked up in a measurement. All numbers are V. Currents are in units of the firing
 * threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const FEET_PARAMS: ParamDef[] = [
  v('feet.cells', 6, 'adet', 'Her ayağın duyu hücresi ve kaldırma hücresi sayısı.'),
  v('feet.tireTauMin', 60, 'dk', 'Yük altındaki ayağın yorulma zaman sabiti (ulaştığı düzey taşıdığı ağırlık payıdır).'),
  v('feet.easeTauMin', 5, 'dk', 'Yükü kalkan ayağın dinlenme zaman sabiti.'),
  v('feet.askS', 15, 's', 'Kuş dururken ayak hücrelerinin yarışına kaç saniyede bir bakıldığı (yorulma dakikalar sürer).'),
  v('feet.episodeMs', 100, 'ms', 'Ayak hücrelerinin bir yarışının süresi.'),
  v('feet.senseGain', 0.8, 'akım', 'Bütünüyle yorulmuş ayağın duyu hücrelerine eşiğin üstünde verdiği akım.'),
  v('feet.w.sense', 0.5, 'akım', 'Bir ayağın duyu hücreleri tam etkinken kendi kaldırma hücrelerine ilettiği akım.'),
  v('feet.liftRest', 0.5, 'akım', 'Kaldırma hücrelerinin dinlenim akımı (eşiğin altında).'),
  v('feet.wander', 0.06, 'akım', 'Her ayağın kaldırma hücrelerine düşen, yavaşça gezinen arka plan akımının sapması.'),
  v('feet.wanderTauS', 60, 's', 'Bu arka plan akımının gezinme zaman sabiti.'),
  v('feet.cellNoise', 0.05, 'akım', 'Kaldırma hücrelerinin zar gürültüsü (milisaniye başına sapma).'),
  v('feet.newsAt', 0.1, '0..1', 'Uyarılma bu kadar değişince yarışa beklemeden yeniden bakılır (girdisi değişmiş yarışın sonucu eskimiştir).'),
  v('feet.keep', 0.4, 'akım', 'Karnına çekilmiş ayağın kendi duyusunun kendi kaldırma hücrelerine verdiği akım (ayak yukarıda kalır).'),
  v('feet.calm', 0.5, 'akım', 'Dinlenirken ve uyurken kaldırma hücrelerine eklenen akım (gevşeyen kuş tek ayakta durur).'),
  v('feet.alarm', 2, 'akım', 'Tam uyarılmışken kaldırma hücrelerini baskılayan akım (irkilen kuş iki ayağının üstündedir).'),
  v('feet.boundSpikes', 6, 'ateşleme', 'Bir ayağın kalkması için kaldırma hücrelerinin bir yarışta ulaşması gereken ateşleme sayısı.'),
  v('feet.moveS', 1.2, 's', 'Ayağın karna çekilme ya da tüneğe inme süresi.'),
  v('feet.bearAt', 0.15, '0..1', 'İnen ayağın ağırlık almaya başladığı kalkma payı: bundan yüksekteyken öbür bacak tünekten ayrılıp gerilemez.'),
  v('feet.sway', 0.18, '0..1', 'Ayak kalkar ya da inerken gövdenin ağırlığı aktarmak için çöktüğü pay.'),
];
