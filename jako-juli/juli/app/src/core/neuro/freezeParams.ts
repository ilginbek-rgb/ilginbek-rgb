/**
 * Parameters of the cells that hold a frightened bird still (neuro/freeze.ts, 24 Dec 2026). Every
 * number is an assumption (V): no freezing time of a parrot was found.
 */
import type { ParamDef } from '../types';
import { v } from '../bio/paramDefsA';

export const FREEZE_PARAMS: ParamDef[] = [
  v('freeze.cells', 10, 'adet', 'Donma devresinde korkuyu duyan grubun ve donmayı tutan grubun hücre sayısı.'),
  v('freeze.askS', 0.25, 's', 'Donmuş kuşta donmayı tutan hücrelerin hâlâ ateşleyip ateşlemediğine kaç saniyede bir bakıldığı (sayısal).'),
  v('freeze.episodeMs', 100, 'ms', 'Donmayı tutan hücrelerin her bakışta kaç milisaniye çalıştırıldığı.'),
  v('freeze.senseBase', 0.8, 'akım', 'Korku yokken korkuyu duyan hücrelere gelen taban akım (eşiğin altında).'),
  v('freeze.senseGain', 2, 'akım', 'Korku tamken korkuyu duyan hücrelere tabanın üstüne eklenen akım.'),
  v('freeze.w.fear', 0.6, 'akım', 'Korkuyu duyan hücreler tam etkinken donmayı tutan hücrelere ilettiği akım.'),
  v('freeze.w.stress', 0.1, 'akım', 'Beden gerilimi tamken donmayı tutan hücrelere eklenen akım: gergin kuş daha uzun donar.'),
  v('freeze.rest', 0.65, 'akım', 'Donmayı tutan hücrelerin dinlenim akımı (eşiğin altında: korku yoksa susarlar).'),
  v('freeze.wander', 0.08, 'akım', 'Donmayı tutan hücrelere düşen, yavaşça gezinen arka plan akımının sapması.'),
  v('freeze.wanderTauS', 3, 's', 'Donmayı tutan hücrelerin arka plan akımının gezinme süresi.'),
  v('freeze.boundSpikes', 5, 'ateşleme', 'Donmanın sürmesi için hücrelerin bir bakışın ikinci yarısında ulaşması gereken ateşleme sayısı.'),
];
