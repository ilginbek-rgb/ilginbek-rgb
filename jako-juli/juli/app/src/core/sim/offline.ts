/**
 * Offline policies: what happens to the bird for the time the application was closed.
 *
 *  maintenance (default)  The clock (and therefore the age) advances; nothing else is simulated.
 *                         Body mass, reserves, gut content, health and container levels stay as
 *                         saved, no droppings accumulate, trust decays by a small bounded amount.
 *  nearReal               The closed time (at most 14 days) is simulated in coarse steps with a
 *                         simulated caretaker who keeps food and water above a minimum and
 *                         cleans. Safe floors: the PC being off can never push health below 0.5
 *                         (held there) or fat below half its reference (the simulation stops
 *                         before that; nothing is created).
 *
 * Either way the report says in Turkish that these values were SIMULATED, not observed.
 */
import { fatRef } from '../bio/body';
import { bmrKJPerDay, bodyMass } from '../bio/engine';
import { P } from '../params';
import type { Command, CommandResult, OfflineReport, SimState } from '../types';
import type { World } from '../world/world';

const MAX_DAYS = P('offline.nearRealMaxDays');
const CHUNK_S = P('offline.chunkS');
const MIN_FOOD_G = P('offline.caretakerMinFoodG');
const FILL_FOOD_G = P('offline.caretakerFoodG');
const MIN_WATER_ML = P('offline.caretakerMinWaterMl');
const CLEAN_HYGIENE = P('offline.caretakerCleanHygiene');
const HEALTH_FLOOR = P('offline.healthFloor');
const FAT_FLOOR_FRAC = P('offline.fatFloorFrac');
const MOBILISATION_MAX_BMR = P('energy.mobilisationMaxBmr');
const FAT_KJ_PER_G = P('energy.fatKJPerG');
const TRUST_PER_DAY = P('offline.trustDecayPerDay');
const TRUST_MAX = P('offline.trustDecayMax');
const TRUST_START = P('trust.initialSlow');

export interface OfflineHost {
  state: SimState;
  world: World;
  advanceCoarse(simSeconds: number): void;
  /** Moves the sim clock without simulating anything. */
  jumpClock(simMs: number): void;
  command(cmd: Command): CommandResult;
}

function tr(x: number, digits = 1): string {
  const f = Math.pow(10, digits);
  return (Math.round(x * f) / f).toString().replace('.', ',');
}

function durationTr(seconds: number): string {
  const days = Math.floor(seconds / 86_400);
  const hours = Math.floor((seconds - days * 86_400) / 3600);
  const minutes = Math.floor((seconds - days * 86_400 - hours * 3600) / 60);
  const parts: string[] = [];
  if (days > 0) parts.push(`${days} gün`);
  if (hours > 0) parts.push(`${hours} saat`);
  if (days === 0 && (minutes > 0 || parts.length === 0)) parts.push(`${minutes} dakika`);
  return parts.join(' ');
}

function maintenance(host: OfflineHost, elapsedS: number): OfflineReport {
  const bio = host.state.bio;
  host.jumpClock(elapsedS * 1000);
  // Trust: the session part ends with the session; the lasting part loses a small bounded amount
  // and never falls below the starting level of a new bird.
  const before = bio.trustSlow;
  const loss = Math.min(TRUST_MAX, (TRUST_PER_DAY * elapsedS) / 86_400);
  bio.trustSlow = Math.max(Math.min(before, TRUST_START), before - loss);
  bio.trustSession = 0;
  return {
    policy: 'maintenance',
    elapsedRealS: elapsedS,
    advancedSimS: elapsedS,
    linesTr: [
      `Uygulama ${durationTr(elapsedS)} kapalıydı.`,
      'Bakım modu: bu süre SİMÜLE EDİLMEDİ; yalnızca saat ve kuşun yaşı ilerletildi.',
      'Vücut kütlesi, enerji deposu, sindirim içeriği, sağlık ile yem ve su düzeyleri kapanıştaki değerlerinde korundu; dışkı birikmedi.',
      `Kalıcı güven yalnızca küçük ve sınırlı bir miktar azaldı (${tr(before, 3)} → ${tr(bio.trustSlow, 3)}).`,
      'Bu değerler gözlem değildir: kapalıyken hiçbir şey ölçülmedi, yukarıdaki durum bir simülasyon varsayımıdır.',
    ],
  };
}

function nearReal(host: OfflineHost, elapsedS: number): OfflineReport {
  const { state, world } = host;
  const bio = state.bio;
  const simS = Math.min(elapsedS, MAX_DAYS * 86_400);
  const healthBefore = bio.health;
  const fatBefore = bio.fat;
  const massBefore = bodyMass(bio);
  const ledger0 = { ...bio.ledger };
  let foodRefills = 0;
  let waterRefills = 0;
  let cleanings = 0;

  const caretaker = (): void => {
    const food = world.foodTotalG();
    if (food < MIN_FOOD_G && host.command({ type: 'addFood', foodId: 'pellet', grams: FILL_FOOD_G - food }).ok) foodRefills += 1;
    if (world.state.waterCup.waterMl < MIN_WATER_ML && host.command({ type: 'refillWater' }).ok) waterRefills += 1;
    if (world.hygiene(host.state.simTimeMs) < CLEAN_HYGIENE && host.command({ type: 'cleanAll' }).ok) cleanings += 1;
  };

  // Safe fat floor, enforced WITHOUT creating mass or energy: before each chunk, if the fat
  // store could fall below the floor within that chunk (at the largest mobilisation rate), the
  // simulation stops there and the rest of the closed time is only a clock jump.
  const fatFloor = Math.min(fatBefore, FAT_FLOOR_FRAC * fatRef(bio));
  let left = simS;
  let stoppedAtS = -1;
  while (left > 0) {
    caretaker();
    const chunk = Math.min(left, CHUNK_S);
    const maxFatDrawG = (MOBILISATION_MAX_BMR * bmrKJPerDay(bio) * (chunk / 86_400)) / FAT_KJ_PER_G;
    if (bio.fat - maxFatDrawG < fatFloor) {
      stoppedAtS = simS - left;
      break;
    }
    host.advanceCoarse(chunk);
    left -= chunk;
  }
  caretaker();
  const simulatedS = simS - left;
  if (elapsedS > simulatedS) host.jumpClock((elapsedS - simulatedS) * 1000);

  // Health is an indicator, not a conserved quantity: it is simply held at its floor.
  const lines: string[] = [];
  const healthFloor = Math.min(healthBefore, HEALTH_FLOOR);
  let floored = stoppedAtS >= 0;
  if (bio.health < healthFloor) {
    bio.health = healthFloor;
    floored = true;
  }
  bio.trustSession = 0;

  const l = bio.ledger;
  lines.push(`Uygulama ${durationTr(elapsedS)} kapalıydı.`);
  lines.push(
    `Gerçeğe yakın mod: bu sürenin ${durationTr(simS)} kadarı kaba adımlarla SİMÜLE EDİLDİ` +
      (elapsedS > simS ? ` (en fazla ${MAX_DAYS} gün simüle edilir; kalan sürede yalnızca saat ilerletildi).` : '.'),
  );
  lines.push(
    `Simüle edilen bakıcı yem kabını ${foodRefills} kez tamamladı, suyu ${waterRefills} kez tazeledi, ${cleanings} kez temizlik yaptı.`,
  );
  lines.push(
    `Simülasyona göre kuş ${tr(l.foodInG - ledger0.foodInG)} g yem yedi, ${tr(l.drinkInMl - ledger0.drinkInMl)} mL su içti ve ` +
      `${l.droppings - ledger0.droppings} kez dışkıladı.`,
  );
  lines.push(
    `Simülasyona göre vücut kütlesi ${tr(massBefore)} g → ${tr(bodyMass(bio))} g, sağlık göstergesi ${tr(healthBefore, 2)} → ${tr(bio.health, 2)}.`,
  );
  if (stoppedAtS >= 0) {
    lines.push(
      `Koruma sınırı: yağ deposu referansın yüzde ${tr(FAT_FLOOR_FRAC * 100, 0)} düzeyine yaklaştığı için simülasyon ` +
        `${durationTr(stoppedAtS)} sonra durduruldu; kalan sürede yalnızca saat ilerletildi.`,
    );
  }
  if (floored) {
    lines.push(
      `Koruma sınırı uygulandı: bilgisayarın kapalı olması sağlık göstergesini ${tr(HEALTH_FLOOR, 2)} değerinin, ` +
        `yağ deposunu referans deponun yüzde ${tr(FAT_FLOOR_FRAC * 100, 0)} düzeyinin altına düşüremez.`,
    );
  }
  lines.push('Bu değerler gözlem değildir: kapalıyken hiçbir şey ölçülmedi, hepsi simülasyonla üretildi.');
  return { policy: 'nearReal', elapsedRealS: elapsedS, advancedSimS: elapsedS, linesTr: lines };
}

export function runOffline(host: OfflineHost, elapsedRealMs: number): OfflineReport {
  const policy = host.state.options.offlinePolicy;
  const elapsedS = Number.isFinite(elapsedRealMs) && elapsedRealMs > 0 ? elapsedRealMs / 1000 : 0;
  if (elapsedS <= 0) {
    return { policy, elapsedRealS: 0, advancedSimS: 0, linesTr: ['Uygulama kapalı kalmadı; hiçbir şey simüle edilmedi.'] };
  }
  return policy === 'nearReal' ? nearReal(host, elapsedS) : maintenance(host, elapsedS);
}
