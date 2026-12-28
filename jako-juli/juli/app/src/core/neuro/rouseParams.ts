/**
 * Parameters of rousing and tail wagging (see rouse.ts). What brings them on was read only as
 * abstracts, titles and search summaries (Brown & Fedde 1993, Necker 1985, Hailman & Baylis 1991,
 * McKinney 1965); no number of the cells comes from a measurement. All are V. Currents are in units
 * of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const ROUSE_PARAMS: ParamDef[] = [
  v('rouse.cells', 6, 'adet', 'Silkinme ve kuyruk sallama devresinde her duyu ve her hareket grubunun hücre sayısı.'),
  v('rouse.askS', 10, 's', 'Kuş serbestken silkinme ve kuyruk sallama hücrelerinin yarışına kaç saniyede bir bakıldığı.'),
  v('rouse.episodeMs', 100, 'ms', 'Silkinme ve kuyruk sallama hücrelerinin bir yarışının süresi.'),
  v('rouse.senseBase', 0.8, 'akım', 'Tüyleri yerinde bir kuşta tüy duyu hücrelerine gelen taban akım (eşiğin altında): az oynamış tüy duyulmaz.'),
  v('rouse.senseGain', 2, 'akım', 'Beden tüyleri tamamen yerinden oynamışken beden duyu hücrelerine tabanın üstüne eklenen akım. 0,8\'den 2\'ye, 23 Aralık\'ta ayar tohumlarına (971–973) ve tek başına devrenin taramasına bakılarak ayarlandı: ortalama 0,3 dağınıklık bir yarışta çoğunlukla silkinme başlatır.'),
  v('rouse.tailSenseGain', 3, 'akım', 'Kuyruk tüyleri tamamen yerinden oynamışken kuyruk duyu hücrelerine tabanın üstüne eklenen akım. 0,8\'den 3\'e, 23 Aralık\'ta ayar tohumlarına (971–973) ve tek başına devrenin taramasına bakılarak ayarlandı: iki saniyelik bir uçuşun bıraktığı 0,2 dağınıklık bir yarışta çoğunlukla kuyruk sallatır.'),
  v('rouse.w.body', 0.6, 'akım', 'Beden tüylerinin dağınıklığını duyan hücreler tam etkinken silkinme hücrelerine ilettiği akım.'),
  v('rouse.w.tailBody', 0.15, 'akım', 'Kuyruk tüylerinin dağınıklığını duyan hücreler tam etkinken silkinme hücrelerine ilettiği akım (silkinme kuyruğu da sallar).'),
  v('rouse.w.tail', 0.6, 'akım', 'Kuyruk tüylerinin dağınıklığını duyan hücreler tam etkinken kuyruk sallama hücrelerine ilettiği akım.'),
  v('rouse.rest', 0.55, 'akım', 'Silkinme ve kuyruk sallama hücrelerinin dinlenim akımı (eşiğin altında).'),
  v('rouse.alarm', 2, 'akım', 'Tam uyarılmışken silkinme ve kuyruk sallama hücrelerini baskılayan akım.'),
  v('rouse.busy', 2, 'akım', 'Kuş yerken, içerken, yoldayken ya da irkilmişken silkinme ve kuyruk sallama hücrelerini baskılayan akım.'),
  v('rouse.wander', 0.06, 'akım', 'Silkinme ve kuyruk sallama hücrelerine düşen, yavaşça gezinen arka plan akımının sapması.'),
  v('rouse.wanderTauS', 60, 's', 'Silkinme ve kuyruk sallama hücrelerinin arka plan akımının gezinme zaman sabiti.'),
  v('rouse.runFrom', 0.75, 'akım', 'İki hareket grubunun da toplam girdisi bunun altındaysa yarış hesaplanmaz (sayısal; germe devresindeki değer, burada ölçülmedi).'),
  v('rouse.boundSpikes', 6, 'ateşleme', 'Silkinmenin ya da kuyruk sallamanın başlaması için hücrelerinin bir yarışta ulaşması gereken ateşleme sayısı.'),
];
