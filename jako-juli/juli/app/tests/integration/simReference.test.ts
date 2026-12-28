/**
 * Seven sim days with the REAL behaviour system (no scripted bird): the bird has to feed, drink,
 * sleep, void, fly, climb and walk by itself, and the reference-day bands of the brief must hold.
 */
import { beforeAll, describe, expect, it } from 'vitest';
import { LABEL } from '../../src/core/behaviour/types';
import { P } from '../../src/core/params';
import { POSE_RANGES, poseInRange } from '../../src/core/world/pose';
import type { Snapshot } from '../../src/core/types';
import { meanOfRows, runOwnerDays } from '../../scripts/sim-cli';
import type { DayRow } from '../../scripts/sim-cli';

const HOUR_S = 3600;
// runOwnerDays keeps the default light schedule.
const LIGHTS_ON = P('sleep.defaultLightsOnH');
const LIGHTS_OFF = P('sleep.defaultLightsOffH');

function inBand(value: number, lo: number, hi: number, label: string): void {
  expect(value, `${label} = ${value.toFixed(3)}, band ${lo}..${hi}`).toBeGreaterThanOrEqual(lo);
  expect(value, `${label} = ${value.toFixed(3)}, band ${lo}..${hi}`).toBeLessThanOrEqual(hi);
}

/** Every value reachable from `value` is a finite number, string, boolean, null, array or plain object. */
function firstBadValue(value: unknown, path: string): string | null {
  if (value === null || typeof value === 'string' || typeof value === 'boolean') return null;
  if (typeof value === 'number') return Number.isFinite(value) ? null : `${path} = ${value}`;
  if (Array.isArray(value)) {
    for (let i = 0; i < value.length; i++) {
      const bad = firstBadValue(value[i], `${path}[${i}]`);
      if (bad) return bad;
    }
    return null;
  }
  if (typeof value === 'object') {
    for (const [key, child] of Object.entries(value as Record<string, unknown>)) {
      const bad = firstBadValue(child, `${path}.${key}`);
      if (bad) return bad;
    }
    return null;
  }
  return `${path} has type ${typeof value}`;
}

const KNOWN_LABELS = new Set<string>(Object.values(LABEL));

interface Sample {
  hour: number;
  day: number;
  id: string;
  mode: string;
}

describe('7 sim days, coarse steps, pellet diet, 450 g bird (seed 51)', () => {
  let rows: DayRow[] = [];
  let wallS = 0;
  const samples: Sample[] = [];
  const problems: string[] = [];
  let snapshots = 0;
  /** Minutes asleep per day between lights-on + 1 h and lights-off - 0.5 h (daytime naps). */
  const napMin: number[] = [];

  beforeAll(() => {
    const t0 = performance.now();
    const run = runOwnerDays({
      seed: 51,
      days: 7,
      coarse: true,
      strict: true,
      onChunk: (sim) => {
        const snap: Snapshot = sim.snapshot();
        snapshots += 1;
        if (problems.length < 5) {
          const bad = firstBadValue(snap, 'snapshot');
          if (bad) problems.push(bad);
          if (!poseInRange(snap.bird.pose)) problems.push(`pose out of range at tick ${snap.tick}: ${JSON.stringify(snap.bird.pose)}`);
          if (snap.bird.mode === 'perched') {
            const feet = [snap.bird.pose.footL, snap.bird.pose.footR];
            const planted = feet.filter((f) => f.lift < 1e-6);
            if (planted.length === 0 || planted.some((f) => f.grip !== 1)) problems.push(`perched without a full grip at tick ${snap.tick}: ${JSON.stringify(feet)}`);
          }
          if (!KNOWN_LABELS.has(snap.behaviour.labelTr)) problems.push(`unknown label ${snap.behaviour.labelTr}`);
          if ((snap.bird.mode === 'flying') !== (snap.bird.surfaceId === null)) problems.push(`mode ${snap.bird.mode} with surface ${String(snap.bird.surfaceId)}`);
        }
        const hour = snap.signals.hourOfDay;
        if (snap.behaviour.labelTr === LABEL.sleep && hour > LIGHTS_ON + 1 && hour < LIGHTS_OFF - 0.5) {
          const day = Math.floor((snapshots - 1) / 1440);
          napMin[day] = (napMin[day] ?? 0) + 1;
        }
        const daySeconds = ((snap.simTimeMs / 1000) % 86_400 + 86_400) % 86_400;
        if (daySeconds % HOUR_S === 0) {
          samples.push({ hour: daySeconds / HOUR_S, day: Math.floor(snapshots / 1440) + 1, id: snap.behaviour.id, mode: snap.bird.mode });
        }
      },
    });
    rows = run.rows;
    wallS = (performance.now() - t0) / 1000;
  }, 120_000); // the hook runs the whole 7-day sim (~20 s); vitest's 10 s hook default is not a band. The speed band is the test below and is unchanged.

  const mean = (pick: (r: DayRow) => number) => meanOfRows(rows, 2, 7, pick);

  it('runs 7 coarse sim days in well under 20 s (including a snapshot every sim minute)', () => {
    console.log(`7 coarse sim days with ${snapshots} snapshots: ${wallS.toFixed(2)} s`);
    expect(rows).toHaveLength(7);
    expect(wallS).toBeLessThan(20);
  });

  it('every day the bird eats, drinks, voids, flies and walks by itself (its single perch has no pole to climb)', () => {
    for (const r of rows) {
      const where = `day ${r.day}`;
      expect(r.intakeG, where).toBeGreaterThan(15);
      expect(r.bites, where).toBeGreaterThan(50);
      expect(r.drinkMl, where).toBeGreaterThan(10);
      expect(r.sips, where).toBeGreaterThan(50);
      expect(r.droppings, where).toBeGreaterThan(8);
      expect(r.flights, where).toBeGreaterThan(5);
      expect(r.climbs, where).toBe(0);
      expect(r.walks, where).toBeGreaterThan(5);
      expect(r.labelMin['tüy bakımı'] ?? 0, where).toBeGreaterThan(30);
    }
  });

  it('sleeps at night and is awake in the middle of the day', () => {
    const night = samples.filter((s) => s.hour >= 0 && s.hour <= 4 && s.hour !== 0);
    const noon = samples.filter((s) => s.hour >= 10 && s.hour <= 16);
    expect(night.length).toBeGreaterThanOrEqual(28);
    expect(night.filter((s) => s.id === 'sleep').length / night.length).toBeGreaterThan(0.95);
    expect(noon.filter((s) => s.id === 'sleep').length / noon.length).toBeLessThan(0.1);
    for (const r of rows.slice(1)) inBand(r.sleepH, 10, 12.5, `sleep h on day ${r.day}`);
    inBand(mean((r) => r.sleepH), 10, 12.5, 'sleep h/d');
  });

  it('never violates the body-resource lock invariant and is never re-homed', () => {
    expect(rows.reduce((sum, r) => sum + r.lockViolations, 0)).toBe(0);
    expect(rows.reduce((sum, r) => sum + r.rehomes, 0)).toBe(0);
  });

  it('every sampled snapshot is plain finite JSON with poses in the documented ranges', () => {
    expect(snapshots).toBeGreaterThan(10_000);
    expect(problems).toEqual([]);
    expect(Object.keys(POSE_RANGES).length).toBeGreaterThan(15);
  });

  it('energy: absorbed and spent 340-440 kJ/d, DEE/BMR 1.9-2.5, in balance within 8 %', () => {
    const absorbed = mean((r) => r.energyInKJ);
    const spent = mean((r) => r.energyOutKJ);
    inBand(absorbed, 340, 440, 'energy absorbed kJ/d');
    inBand(spent, 340, 440, 'energy spent kJ/d');
    inBand(mean((r) => r.energyOutKJ / r.bmrKJ), 1.9, 2.5, 'DEE/BMR');
    expect(Math.abs(absorbed - spent) / absorbed).toBeLessThanOrEqual(0.08);
  });

  it('mass is stable (|d mass| < 1.5 g/d) and body condition stays near 3', () => {
    const first = rows[0];
    const last = rows[6];
    expect(first && last).toBeTruthy();
    if (!first || !last) return;
    expect(Math.abs(last.mass - first.mass) / 6).toBeLessThan(1.5);
    inBand(last.mass, 440, 460, 'mass g');
    inBand(last.bcs, 2.6, 3.4, 'BCS');
  });

  it('pellet intake 23-32 g/d in 6-14 meals and 45-120 min of food handling', () => {
    inBand(mean((r) => r.intakeG), 23, 32, 'intake g/d');
    inBand(mean((r) => r.meals), 6, 14, 'meals/d');
    inBand(mean((r) => r.feedingMin), 45, 120, 'feeding min/d');
  });

  it('water: turnover 30-65 mL/d, drinking 20-50 mL/d, evaporation 18-22 mL/d, in balance', () => {
    const into = mean((r) => r.drinkMl + r.foodWaterMl + r.metabolicWaterMl);
    inBand(into, 30, 65, 'water turnover mL/d');
    inBand(mean((r) => r.drinkMl), 20, 50, 'drinking mL/d');
    inBand(mean((r) => r.evapMl), 18, 22, 'evaporation mL/d');
    const out = mean((r) => r.evapMl + r.voidedWaterMl);
    expect(Math.abs(out - into) / into).toBeLessThan(0.05);
  });

  it('excretion: faecal dry 3-7 g/d, urates 0.6-2.0 g/d, 12-30 droppings every day', () => {
    inBand(mean((r) => r.faecalDryG), 3, 7, 'faecal dry g/d');
    inBand(mean((r) => r.uratesG), 0.6, 2.0, 'urates g/d');
    inBand(mean((r) => r.droppings), 12, 30, 'droppings/d');
    for (const r of rows.slice(1)) inBand(r.droppings, 12, 30, `droppings on day ${r.day}`);
  });

  it('the first dropping after the night is at least twice the daytime median, every day', () => {
    for (const r of rows.slice(1)) {
      expect(r.firstMorningG, `day ${r.day}`).not.toBeNull();
      expect(r.daytimeMedianG, `day ${r.day}`).toBeGreaterThan(0);
      expect(r.firstMorningG ?? 0, `day ${r.day}`).toBeGreaterThanOrEqual(2 * r.daytimeMedianG);
    }
  });

  it('daytime napping stays at or below about an hour (sleep counted between lights-on + 1 h and lights-off - 0.5 h)', () => {
    console.log(`daytime sleep, min/day: ${rows.map((_, i) => napMin[i] ?? 0).join(', ')}`);
    for (let day = 0; day < rows.length; day++) expect(napMin[day] ?? 0, `day ${day + 1}`).toBeLessThanOrEqual(60);
  });
});

describe('7 sim days on the mixed diet and with other individuals', () => {
  it('mixed diet: same bands for energy, water and sleep; no lock violations', () => {
    const { rows } = runOwnerDays({ seed: 51, days: 7, coarse: true, strict: true, diet: 'mixed' });
    const mean = (pick: (r: DayRow) => number) => meanOfRows(rows, 2, 7, pick);
    inBand(mean((r) => r.energyInKJ), 340, 440, 'energy absorbed kJ/d');
    inBand(mean((r) => r.energyOutKJ), 340, 440, 'energy spent kJ/d');
    inBand(mean((r) => r.drinkMl + r.foodWaterMl + r.metabolicWaterMl), 30, 65, 'water turnover mL/d');
    inBand(mean((r) => r.sleepH), 10, 12.5, 'sleep h/d');
    inBand(mean((r) => r.droppings), 12, 30, 'droppings/d');
    expect(rows.reduce((sum, r) => sum + r.lockViolations, 0)).toBe(0);
    const last = rows[6];
    expect(last && Math.abs(last.mass - (rows[0]?.mass ?? 0)) / 6).toBeLessThan(1.5);
  });

  it.each([2, 7, 23])('seed %i: an individual of another size lives a normal week by itself', (seed) => {
    const { rows } = runOwnerDays({ seed, days: 7, coarse: true, strict: true });
    const mean = (pick: (r: DayRow) => number) => meanOfRows(rows, 2, 7, pick);
    inBand(mean((r) => r.energyOutKJ / r.bmrKJ), 1.9, 2.5, 'DEE/BMR');
    inBand(mean((r) => r.sleepH), 10, 12.5, 'sleep h/d');
    inBand(mean((r) => r.droppings), 12, 30, 'droppings/d');
    inBand(mean((r) => r.meals), 6, 14, 'meals/d');
    expect(mean((r) => r.flights)).toBeGreaterThan(5);
    expect(rows.reduce((sum, r) => sum + r.lockViolations + r.rehomes, 0)).toBe(0);
    const first = rows[0];
    const last = rows[6];
    expect(first && last && Math.abs(last.mass - first.mass) / 6).toBeLessThan(1.5);
  });
});
