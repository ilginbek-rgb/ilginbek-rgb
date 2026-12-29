/**
 * How long a frightened bird stays frozen (src/core/neuro/freeze.ts). Until 24 Dec 2026 the code drew
 * it by lot (3 to 7 s). Now it lasts for as long as the cells that hold the bird still go on firing,
 * and those live on the fear a startle left behind.
 *
 * The bands were written before the first run (.cache/scratch/k24/donma-bant.md); the resting current
 * and the background input were set on seeds 971-973, which are not used here. No freezing time of a
 * parrot was found, so the band of the length (D5) only keeps it where it was.
 */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { afterAll, describe, expect, it } from 'vitest';
import { FreezeCircuit } from '../../src/core/neuro/freeze';
import { BANDS } from '../../src/core/neuro/cochlea';
import { allParams } from '../../src/core/params';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const ASK_MS = 250;
const FADE_MS = 4000;
const median = (a: number[]): number => [...a].sort((x, y) => x - y)[a.length >> 1] as number;
const cv = (a: number[]): number => {
  const m = a.reduce((x, y) => x + y, 0) / a.length;
  return Math.sqrt(a.reduce((x, y) => x + (y - m) ** 2, 0) / a.length) / m;
};

/** How long a freeze lasts, s, when it begins with this much fear, which then fades (at most `limitS`). */
function lasts(c: FreezeCircuit, startMs: number, fear: number, stress: number, fades = true, limitS = 30): number {
  let t = ASK_MS;
  while (t < limitS * 1000 && c.holds(startMs + t, fades ? fear * Math.exp(-t / FADE_MS) : fear, stress)) t += ASK_MS;
  return t / 1000;
}
const SEEDS = Array.from({ length: 20 }, (_, i) => i + 1);
const series = (fear: number, stress: number): number[][] =>
  SEEDS.map((s) => {
    const c = new FreezeCircuit(s);
    return Array.from({ length: 12 }, (_, k) => lasts(c, 3_600_000 + k * 61_300, fear, stress));
  });

const quiet = Array.from({ length: BANDS }, () => -90);
const CLAP = [0, -6, -14, -24].map((d) => quiet.map((q, b) => (b >= 2 && b <= 23 ? -10 + d : q)));

/** A bird sitting in its room in the middle of the morning, its ear open. */
function sitting(seed: number): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setSenses', microphone: true });
  sim.advanceSim(9 * 3600, { coarse: true });
  for (let i = 0; i < 2400 && (cur(sim).id === 'eat' || travels(sim)); i++) hear(sim, quiet, 0.05);
  return sim;
}
const st = (sim: Simulation): { cur: { id: string; phase: string }; travel: unknown } => (sim as unknown as { brain: { st: { cur: { id: string; phase: string }; travel: unknown } } }).brain.st;
const cur = (sim: Simulation): { id: string; phase: string } => st(sim).cur;
const travels = (sim: Simulation): boolean => st(sim).travel !== null;
const frozen = (sim: Simulation): boolean => cur(sim).id === 'startle' && cur(sim).phase === 'freeze' && !travels(sim);
function hear(sim: Simulation, bands: number[], dtS: number): void {
  sim.command({ type: 'hear', frames: [{ dtS, bands }] });
  sim.advanceSim(dtS);
}
const clap = (sim: Simulation): void => CLAP.forEach((c) => hear(sim, c, 0.02));
/** Lives on in silence for `seconds`; for how long the bird was frozen and when it last was, s. */
function live(sim: Simulation, seconds: number): { still: number; last: number } {
  let still = 0;
  let last = -1;
  for (let t = 0; t < seconds; t += 0.05) {
    hear(sim, quiet, 0.05);
    if (frozen(sim)) {
      still += 0.05;
      last = t;
    }
  }
  return { still, last };
}

describe('freezing: the cells hold the bird still for as long as they fire', () => {
  it('no lot is drawn for it, and no length is written down', () => {
    const src = readFileSync(join(__dirname, '..', '..', 'src/core/behaviour/active.ts'), 'utf8');
    const body = src.slice(src.indexOf('export const startle'));
    expect(body.length).toBeGreaterThan(200);
    expect(body).not.toMatch(/rng/);
    expect(body).toContain('c.frozen()');
    expect(allParams().filter((p) => /^startle\.freeze/.test(p.key))).toEqual([]);
  });

  it('every freeze ends by itself, also in a bird under the greatest stress; without fear the cells do not hold', () => {
    const tense = series(0.95, 1).flat();
    measured.push(`fear 0.95, stress 1: median ${median(tense)} s, longest ${Math.max(...tense)} s`);
    expect(Math.max(...tense)).toBeLessThan(20);
    expect(Math.max(...series(0, 1).flat())).toBe(ASK_MS / 1000);
  });

  it('the fresher the fear, the longer it lasts; the same fright does not hold a bird for the same time each time', () => {
    const fresh = series(0.9, 0.1);
    const faded = series(0.4, 0.1);
    const ratio = median(fresh.flat()) / median(faded.flat());
    const spread = median(faded.map(cv));
    const spreadFresh = median(fresh.map(cv));
    measured.push(`median ${median(fresh.flat())} s at fear 0.9, ${median(faded.flat())} s at 0.4 (ratio ${ratio.toFixed(2)}); cv within a bird ${spreadFresh.toFixed(2)} and ${spread.toFixed(2)}`);
    expect(ratio).toBeGreaterThanOrEqual(1.3);
    expect(Math.min(spread, spreadFresh)).toBeGreaterThanOrEqual(0.1);
  });

  it('fear that does not fade holds it on', () => {
    expect(median(SEEDS.map((s) => lasts(new FreezeCircuit(s), 3_600_000, 0.6, 0.1, false)))).toBe(30);
  });
});

describe('schema 29: the fear left in the brain is saved', () => {
  it('is the step from 28 to 29 and adds nothing; a bird saved before is opened without fear', () => {
    const step = MIGRATIONS[28]!;
    expect(step.from).toBe(28);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(29);
    const old = { behaviour: { neuro: { livedS: 3 } } };
    expect(step.up(old)).toEqual(old);
    const sim = sitting(51);
    clap(sim);
    live(sim, 0.5);
    const fear = (s: Simulation): number => (s as unknown as { brain: { neuro: { fearLevel: number } } }).brain.neuro.fearLevel;
    expect(fear(sim)).toBeGreaterThan(0.5);
    const state = JSON.parse(JSON.stringify(sim.getState()));
    expect(fear(Simulation.restore(JSON.parse(JSON.stringify(state)), { rooms: ROOMS, tzOffsetMin: 0 }))).toBe(fear(sim));
    delete state.behaviour.neuro.levels;
    expect(fear(Simulation.restore(state, { rooms: ROOMS, tzOffsetMin: 0 }))).toBe(0);
  });
});

describe('freezing in the living bird', () => {
  it('startled by a clap it freezes for 2 to 7 s (median), and a second clap meanwhile keeps it frightened longer', () => {
    const once: number[] = [];
    let later = 0;
    let pairs = 0;
    for (const seed of [51, 7, 123, 2024]) {
      const sim = sitting(seed);
      clap(sim);
      let i = 0;
      while (!frozen(sim) && i++ < 200) hear(sim, quiet, 0.05);
      expect(frozen(sim)).toBe(true);
      const twin = Simulation.restore(JSON.parse(JSON.stringify(sim.getState())), { rooms: ROOMS, tzOffsetMin: 0 });
      twin.command({ type: 'setSenses', microphone: true });
      const alone = live(sim, 25);
      clap(twin);
      const again = live(twin, 25);
      once.push(alone.still);
      pairs += 1;
      if (again.last > alone.last) later += 1;
      measured.push(`seed ${seed}: frozen ${alone.still.toFixed(2)} s, until ${alone.last.toFixed(1)} s; clapped at again, until ${again.last.toFixed(1)} s`);
    }
    expect(median(once)).toBeGreaterThanOrEqual(2);
    expect(median(once)).toBeLessThanOrEqual(7);
    expect(later).toBe(pairs);
  });

  it('its ear closed in the middle of a freeze, it comes out of it all the same: fear fades without a sense delivering', () => {
    for (const seed of [7, 51, 123]) {
      const sim = sitting(seed);
      for (const f of CLAP) hear(sim, f, 0.02);
      for (let i = 0; i < 200 && !frozen(sim); i++) hear(sim, quiet, 0.05);
      expect(frozen(sim), `seed ${seed}`).toBe(true);
      sim.command({ type: 'setSenses', microphone: false });
      let t = 0;
      while (t < 60 && frozen(sim)) {
        sim.advanceSim(0.25);
        t += 0.25;
      }
      measured.push(`seed ${seed}: ear closed in the freeze, free ${t.toFixed(2)} s later`);
      expect(t, `seed ${seed}`).toBeLessThan(12);
    }
  });

  it('saved in the middle of a freeze and opened again, it goes on as it would have', () => {
    const sim = sitting(51);
    clap(sim);
    let i = 0;
    while (!frozen(sim) && i++ < 200) hear(sim, quiet, 0.05);
    live(sim, 0.6);
    expect(frozen(sim)).toBe(true);
    const saved = JSON.stringify(sim.getState());
    const ends = [0, 1].map(() => {
      const b = Simulation.restore(JSON.parse(saved), { rooms: ROOMS, tzOffsetMin: 0 });
      const r = live(b, 12);
      return JSON.stringify([r, b.getState()]);
    });
    expect(ends[0]).toBe(ends[1]);
    // The fear is saved with the bird: opened again it is not over sooner than if nobody had closed it.
    const on = live(sim, 12).still;
    const reopened = (JSON.parse(ends[0] as string) as [{ still: number }])[0].still;
    measured.push(`frozen on for ${on.toFixed(2)} s; closed and opened again for ${reopened.toFixed(2)} s`);
    expect(Math.abs(reopened - on)).toBeLessThanOrEqual(0.5);
  });
});
