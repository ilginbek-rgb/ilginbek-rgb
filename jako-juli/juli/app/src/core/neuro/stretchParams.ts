/**
 * Parameters of stretching and yawning (see stretch.ts). What brings them on was read in Potts 1976
 * (kea) and Gallup et al. 2009 (budgerigar); no number of the cells or of the stiffness comes from
 * a measurement. All are V. Currents are in units of the firing threshold (a cell held at 1 just fires).
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const STRETCH_PARAMS: ParamDef[] = [
  v('stretch.cells', 6, 'adet', 'Germe ve esneme devresinde her duyu ve her hareket grubunun hücre sayısı.'),
  v('stretch.stiffTauMin', 60, 'dk', 'Kullanılmayan kanadın kaslarının tutulma zaman sabiti (1\'e yaklaşır).'),
  v('stretch.jawTauMin', 30, 'dk', 'Kullanılmayan çenenin kaslarının tutulma zaman sabiti (1\'e yaklaşır).'),
  v('stretch.easeTauS', 3, 's', 'Kullanılan kasın (uçarken kanat, yerken çene) çözülme zaman sabiti.'),
  v('stretch.leftOver', 0.1, 'pay', 'Bir yanın gerilmesinden ya da esnemeden sonra o kasta kalan tutukluk payı.'),
  v('stretch.bothLeftOver', 0.4, 'pay', 'İki kanadın birlikte kalkmasından sonra her kanatta kalan tutukluk payı (bacak ve yan kaslar gerilmez).'),
  v('stretch.wakeTauMin', 15, 'dk', 'Uyanıklığın son zamanlardaki ortalamasının zaman sabiti; hücreler yalnız ortalamadan sapmayı duyar.'),
  v('stretch.wakeLeft', 0.5, 'pay', 'Bir esnemeden sonra duyulan uyanıklık değişiminden kalan pay.'),
  v('stretch.askS', 20, 's', 'Kuş serbestken germe ve esneme hücrelerinin yarışına kaç saniyede bir bakıldığı.'),
  v('stretch.episodeMs', 100, 'ms', 'Germe ve esneme hücrelerinin bir yarışının süresi.'),
  v('stretch.senseBase', 0.8, 'akım', 'Gevşek bir kasın duyu hücrelerine gelen taban akım (eşiğin altında): az tutuk kas duyulmaz.'),
  v('stretch.senseGain', 0.8, 'akım', 'Tam tutuk bir kasın duyu hücrelerine tabanın üstüne eklenen akım.'),
  v('stretch.w.one', 0.6, 'akım', 'Bir kanadın tutukluğunu duyan hücreler tam etkinken o yanı geren hücrelere ilettiği akım.'),
  v('stretch.w.both', 0.3, 'akım', 'Bir kanadın tutukluğunu duyan hücrelerin iki kanadı birden geren hücrelere ilettiği akım (iki yandan birden gelir).'),
  v('stretch.w.jaw', 0.9, 'akım', 'Çenenin tutukluğunu duyan hücrelerin esneme hücrelerine ilettiği akım.'),
  v('stretch.w.wake', 1.2, 'akım', 'Uyanıklığın değiştiğini duyan hücrelerin esneme hücrelerine ilettiği akım.'),
  v('stretch.rest', 0.55, 'akım', 'Germe ve esneme hücrelerinin dinlenim akımı (eşiğin altında).'),
  v('stretch.calm', 0.1, 'akım', 'Dinlenirken bu hücrelere eklenen akım.'),
  v('stretch.warm', 0.15, 'akım', 'Bir germenin hemen ardından germe hücrelerinde kalan uyarılma akımı (tutuk kalan yan da gerilir).'),
  v('stretch.warmTauS', 40, 's', 'Bir germeden kalan bu uyarılmanın sönme zaman sabiti.'),
  v('stretch.alarm', 2, 'akım', 'Tam uyarılmışken germe ve esneme hücrelerini baskılayan akım.'),
  v('stretch.busy', 2, 'akım', 'Kuş yerken, içerken ya da irkilmişken germe ve esneme hücrelerini baskılayan akım.'),
  v('stretch.wander', 0.06, 'akım', 'Bu hücrelere düşen, yavaşça gezinen arka plan akımının sapması.'),
  v('stretch.wanderTauS', 60, 's', 'Bu arka plan akımının gezinme zaman sabiti.'),
  v('stretch.runFrom', 0.75, 'akım', 'Bütün hareket gruplarının toplam girdisi bunun altındaysa yarış hesaplanmaz (sayısal: ölçümde bu girdilerde binde birden az kazanan çıktı).'),
  v('stretch.boundSpikes', 6, 'ateşleme', 'Bir hareketin başlaması için hücrelerinin bir yarışta ulaşması gereken ateşleme sayısı.'),
];
