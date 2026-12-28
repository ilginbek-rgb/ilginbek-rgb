/**
 * sim-cli: runs the real Simulation headless with a scripted owner and prints a per-day table.
 *
 *   npm run sim -- --days 7 [--seed N] [--speed coarse|fine] [--diet pellet|mixed]
 *
 * The owner refills food and water once a day (06:30 local) and cleans at the same time.
 * `runOwnerDays` is also used by the integration tests.
 */
import { bmrKJPerDay } from '../src/core/bio/engine';
import { Simulation } from '../src/core/sim/simulation';
import type { SimStats } from '../src/core/sim/simulation';
import type { FoodPortion, Ledger, SimEvent } from '../src/core/types';

const DAY_S = 86_400;
const CHUNK_S = 60;
/** Fixed start: 2026-12-01 00:00 UTC, time zone offset 0, so the run never reads a real clock. */
export const CLI_EPOCH_MS = Date.UTC(2026, 11, 1, 0, 0, 0);
export const CLI_ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];

export type Diet = 'pellet' | 'mixed';

export const DIETS: Record<Diet, FoodPortion[]> = {
  pellet: [{ foodId: 'pellet', grams: 55 }],
  mixed: [
    { foodId: 'pellet', grams: 34 },
    { foodId: 'carrot', grams: 6 },
    { foodId: 'broccoli', grams: 6 },
    { foodId: 'apple', grams: 4 },
    { foodId: 'walnut', grams: 1.5 },
  ],
};

export interface OwnerOptions {
  seed?: number;
  days: number;
  coarse?: boolean;
  diet?: Diet;
  /** Local hour of the daily refill. */
  refillHour?: number;
  /** Clean every n-th day (0 = never). */
  cleanEveryDays?: number;
  /** false: the owner never refills (the cups keep their starting contents). */
  refill?: boolean;
  strict?: boolean;
  /** Called after every chunk (tests sample snapshots here). */
  onChunk?: (sim: Simulation, events: SimEvent[]) => void;
  sim?: Simulation;
}

export interface DayRow {
  day: number;
  intakeG: number;
  energyInKJ: number;
  energyOutKJ: number;
  bmrKJ: number;
  drinkMl: number;
  foodWaterMl: number;
  metabolicWaterMl: number;
  evapMl: number;
  voidedWaterMl: number;
  faecalDryG: number;
  uratesG: number;
  droppings: number;
  /** Mass of the first dropping after the night's sleep, g (null if none). */
  firstMorningG: number | null;
  /** Median mass of the other droppings of the day, g. */
  daytimeMedianG: number;
  sleepH: number;
  feedingMin: number;
  meals: number;
  bites: number;
  sips: number;
  flights: number;
  climbs: number;
  walks: number;
  hops: number;
  sidesteps: number;
  vocals: number;
  mass: number;
  bcs: number;
  health: number;
  hygiene: number;
  lockViolations: number;
  rehomes: number;
  /** Minutes per ethogram label during the day. */
  labelMin: Record<string, number>;
}

export interface OwnerRun {
  sim: Simulation;
  rows: DayRow[];
}

function median(values: number[]): number {
  if (values.length === 0) return 0;
  const sorted = [...values].sort((a, b) => a - b);
  const mid = Math.floor(sorted.length / 2);
  return sorted.length % 2 === 1 ? (sorted[mid] as number) : ((sorted[mid - 1] as number) + (sorted[mid] as number)) / 2;
}

function diff(a: Record<string, number>, b: Record<string, number>, key: string): number {
  return (a[key] ?? 0) - (b[key] ?? 0);
}

/** Runs `days` sim days with the scripted owner and returns one row per day. */
export function runOwnerDays(o: OwnerOptions): OwnerRun {
  const sim =
    o.sim ??
    Simulation.createNew({ seed: o.seed ?? 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  if (o.strict) sim.setStrict(true);
  const diet = DIETS[o.diet ?? 'pellet'];
  const refillHour = o.refillHour ?? 6.5;
  const cleanEvery = o.cleanEveryDays ?? 1;
  const rows: DayRow[] = [];

  let ledger0: Ledger = sim.getState().bio.ledger;
  let stats0: SimStats = sim.getStats();
  let bmrSum = 0;
  let chunks = 0;
  let dropMasses: number[] = [];
  let firstMorning: number | null = null;
  let sleepAtLastDrop = stats0.labelS['uyku'] ?? 0;

  for (let day = 1; day <= o.days; day++) {
    for (let second = 0; second < DAY_S; second += CHUNK_S) {
      if (o.refill !== false && Math.abs(second - refillHour * 3600) < CHUNK_S / 2) {
        sim.command({ type: 'emptyFoodCup' });
        for (const portion of diet) sim.command({ type: 'addFood', foodId: portion.foodId, grams: portion.grams });
        sim.command({ type: 'refillWater' });
        if (cleanEvery > 0 && day % cleanEvery === 0) sim.command({ type: 'cleanAll' });
      }
      const events = sim.advanceSim(CHUNK_S, { coarse: o.coarse === true });
      const slept = sim.getStats().labelS['uyku'] ?? 0;
      for (const e of events) {
        if (e.type !== 'dropping') continue;
        const mass = e.dropping.faecesG + e.dropping.uratesG + e.dropping.liquidMl;
        if (slept - sleepAtLastDrop > 3 * 3600 && firstMorning === null) firstMorning = mass;
        else dropMasses.push(mass);
        sleepAtLastDrop = slept;
      }
      o.onChunk?.(sim, events);
      if (second % 3600 === 0) {
        bmrSum += bmrKJPerDay(sim.getState().bio);
        chunks += 1;
      }
    }
    const snap = sim.snapshot();
    const stats = sim.getStats();
    const ledger = sim.getState().bio.ledger;
    const labelMin: Record<string, number> = {};
    for (const key of Object.keys(stats.labelS)) {
      const minutes = diff(stats.labelS, stats0.labelS, key) / 60;
      if (minutes > 0) labelMin[key] = minutes;
    }
    rows.push({
      day,
      intakeG: ledger.foodInG - ledger0.foodInG,
      energyInKJ: ledger.energyAbsorbedKJ - ledger0.energyAbsorbedKJ,
      energyOutKJ: ledger.energySpentKJ - ledger0.energySpentKJ,
      bmrKJ: bmrSum / Math.max(1, chunks),
      drinkMl: ledger.drinkInMl - ledger0.drinkInMl,
      foodWaterMl: ledger.foodWaterInMl - ledger0.foodWaterInMl,
      metabolicWaterMl: ledger.metabolicWaterMl - ledger0.metabolicWaterMl,
      evapMl: ledger.evapOutMl - ledger0.evapOutMl,
      voidedWaterMl: ledger.voidedWaterMl - ledger0.voidedWaterMl,
      faecalDryG: ledger.faecalDryOutG - ledger0.faecalDryOutG,
      uratesG: ledger.uratesOutG - ledger0.uratesOutG,
      droppings: ledger.droppings - ledger0.droppings,
      firstMorningG: firstMorning,
      daytimeMedianG: median(dropMasses),
      sleepH: (labelMin['uyku'] ?? 0) / 60,
      feedingMin: labelMin['yem işleme'] ?? 0,
      meals: stats.meals - stats0.meals,
      bites: stats.bites - stats0.bites,
      sips: stats.sips - stats0.sips,
      flights: stats.flights - stats0.flights,
      climbs: diff(stats.legs, stats0.legs, 'climb'),
      walks: diff(stats.legs, stats0.legs, 'walk'),
      hops: diff(stats.legs, stats0.legs, 'hop'),
      sidesteps: diff(stats.legs, stats0.legs, 'sidestep'),
      vocals: stats.vocals - stats0.vocals,
      mass: snap.signals.mass,
      bcs: snap.signals.bcs,
      health: sim.getState().bio.health,
      hygiene: snap.hygiene,
      lockViolations: stats.lockViolations - stats0.lockViolations,
      rehomes: stats.rehomes - stats0.rehomes,
      labelMin,
    });
    ledger0 = ledger;
    stats0 = stats;
    bmrSum = 0;
    chunks = 0;
    dropMasses = [];
    firstMorning = null;
  }
  return { sim, rows };
}

/** Mean of a numeric column over days `from`..`to` (1-based, inclusive). */
export function meanOfRows(rows: DayRow[], from: number, to: number, pick: (r: DayRow) => number): number {
  const part = rows.filter((r) => r.day >= from && r.day <= to);
  return part.reduce((sum, r) => sum + pick(r), 0) / Math.max(1, part.length);
}

function pad(text: string, width: number): string {
  return text.length >= width ? text : ' '.repeat(width - text.length) + text;
}

function fx(x: number, digits = 1): string {
  return x.toFixed(digits);
}

export function formatTable(rows: DayRow[]): string {
  const cols: Array<[string, number, (r: DayRow) => string]> = [
    ['gün', 3, (r) => String(r.day)],
    ['yem g', 6, (r) => fx(r.intakeG)],
    ['E giren kJ', 10, (r) => fx(r.energyInKJ, 0)],
    ['E çıkan kJ', 10, (r) => fx(r.energyOutKJ, 0)],
    ['DEE/BMR', 7, (r) => fx(r.energyOutKJ / r.bmrKJ, 2)],
    ['su mL', 6, (r) => fx(r.drinkMl)],
    ['dışkı', 5, (r) => String(r.droppings)],
    ['uyku sa', 7, (r) => fx(r.sleepH, 2)],
    ['yeme dk', 7, (r) => fx(r.feedingMin)],
    ['öğün', 4, (r) => String(r.meals)],
    ['uçuş', 4, (r) => String(r.flights)],
    ['tırm.', 5, (r) => String(r.climbs)],
    ['yürü.', 5, (r) => String(r.walks)],
    ['kütle g', 7, (r) => fx(r.mass)],
    ['BCS', 4, (r) => fx(r.bcs, 2)],
    ['sağlık', 6, (r) => fx(r.health, 3)],
    ['temizlik', 8, (r) => fx(r.hygiene, 2)],
    ['kilit ihl.', 10, (r) => String(r.lockViolations)],
  ];
  const lines = [cols.map(([name, width]) => pad(name, width)).join(' | ')];
  for (const r of rows) lines.push(cols.map(([, width, get]) => pad(get(r), width)).join(' | '));
  return lines.join('\n');
}

export function formatLabelTable(rows: DayRow[]): string {
  const labels = new Set<string>();
  for (const r of rows) for (const key of Object.keys(r.labelMin)) labels.add(key);
  const total = (label: string) => rows.reduce((sum, r) => sum + (r.labelMin[label] ?? 0), 0);
  const sorted = [...labels].sort((a, b) => total(b) - total(a));
  const lines = [pad('etogram etiketi (dk/gün)', 26) + ' | ' + rows.map((r) => pad(`gün ${r.day}`, 7)).join(' | ')];
  for (const label of sorted) {
    lines.push(pad(label, 26) + ' | ' + rows.map((r) => pad(fx(r.labelMin[label] ?? 0), 7)).join(' | '));
  }
  return lines.join('\n');
}

function arg(name: string, fallback: string): string {
  const i = process.argv.indexOf(`--${name}`);
  const value = i >= 0 ? process.argv[i + 1] : undefined;
  return value ?? fallback;
}

function main(): void {
  const days = Math.max(1, Math.floor(Number(arg('days', '7'))));
  const seed = Number(arg('seed', '51'));
  const speed = arg('speed', 'coarse');
  const diet = arg('diet', 'pellet');
  if (!Number.isFinite(days) || !Number.isFinite(seed) || (speed !== 'coarse' && speed !== 'fine') || (diet !== 'pellet' && diet !== 'mixed')) {
    console.error('kullanım: npm run sim -- --days 7 [--seed N] [--speed coarse|fine] [--diet pellet|mixed]');
    process.exit(2);
  }
  const t0 = performance.now();
  const { rows } = runOwnerDays({ days, seed, coarse: speed === 'coarse', diet: diet as Diet });
  const wallS = (performance.now() - t0) / 1000;
  console.log(`Papağan simülasyonu: ${days} gün, tohum ${seed}, adım ${speed}, diyet ${diet}`);
  console.log(formatTable(rows));
  console.log('');
  console.log(formatLabelTable(rows));
  console.log('');
  console.log(`Hesap süresi: ${wallS.toFixed(1)} s (${(wallS / days).toFixed(2)} s / sim günü)`);
}

if (typeof process !== 'undefined' && (process.argv[1] ?? '').includes('sim-cli')) main();
