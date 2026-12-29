/**
 * How much a sound frightens (24 Dec 2026). The significance cells always fired the more the louder the sound was, but
 * their transmitter was added up without limit and cut off at 1 after 50 spikes, so that a faint startle frightened as
 * much as the loudest. It now comes from a finite store, as the arousal transmitter does. And the stress of the body no
 * longer gets a hand-written impulse at a startle: the fear drives it for as long as it lasts.
 *
 * The bands were written before the code (.cache/scratch/k24/korku-siddet-bant.md). That plasma corticosterone rises
 * with the loudness of noise was read for rats only, and only as a search summary (PMC2409188); nothing was found for a
 * parrot, so the levels themselves are assumptions.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { BANDS } from '../../src/core/neuro/cochlea';
import { Simulation } from '../../src/core/sim/simulation';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const SEEDS = [51, 7, 123, 2024];
const LOUD = [-40, -30, -25, -20, -10];
const quiet = Array.from({ length: BANDS }, () => -90);
const median = (a: number[]): number => {
  const b = [...a].sort((x, y) => x - y);
  return ((b[(b.length - 1) >> 1] as number) + (b[b.length >> 1] as number)) / 2;
};
type Inner = { brain: { bio: { stress: number }; neuro: { fearLevel: number }; st: { cur: { id: string }; travel: unknown; stats: { startles: number } } } };
const inner = (sim: Simulation): Inner['brain'] => (sim as unknown as Inner).brain;
function hear(sim: Simulation, bands: number[], dtS: number): void {
  sim.command({ type: 'hear', frames: [{ dtS, bands }] });
  sim.advanceSim(dtS);
}

interface Heard { startles: number; fear: number; stress: number; movesAt: number }
/** One bird in the same moment of its morning, once for each loudness: what one clap does to it. */
function claps(seed: number): Heard[] {
  const base = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
  base.command({ type: 'setSenses', microphone: true });
  base.advanceSim(9 * 3600, { coarse: true });
  for (let i = 0; i < 600 && (inner(base).st.travel !== null || ['eat', 'drink'].includes(inner(base).st.cur.id)); i++) base.advanceSim(1);
  const saved = JSON.stringify(base.getState());
  return LOUD.map((db) => {
    const sim = Simulation.restore(JSON.parse(saved), { rooms: ROOMS, tzOffsetMin: 0 });
    const b = inner(sim);
    for (let i = 0; i < 20; i++) hear(sim, quiet, 0.05);
    const before = b.st.stats.startles;
    let fear = 0;
    let movesAt = 0;
    for (const d of [0, -6, -14, -24]) {
      hear(sim, quiet.map((q, i) => (i >= 2 && i <= 23 ? db + d : q)), 0.02);
      fear = Math.max(fear, b.neuro.fearLevel);
    }
    for (let t = 0.08; t < 20; t += 0.05) {
      hear(sim, quiet, 0.05);
      fear = Math.max(fear, b.neuro.fearLevel);
      if (b.st.cur.id === 'startle') movesAt = t;
    }
    return { startles: b.st.stats.startles - before, fear, stress: b.bio.stress, movesAt };
  });
}

describe('the louder the sound, the greater the fear, and the fear is what strains the body', () => {
  it('fear, stress 20 s later and the time until the bird moves again rise with the loudness; a sound that does not startle frightens nobody', () => {
    const birds = SEEDS.map(claps);
    const at = (k: number, f: (h: Heard) => number): number => median(birds.map((b) => f(b[k] as Heard)));
    LOUD.forEach((db, k) => measured.push(`${db} dB: startled ${birds.filter((b) => (b[k] as Heard).startles > 0).length}/${SEEDS.length}, fear ${at(k, (h) => h.fear).toFixed(2)}, stress 20 s later ${at(k, (h) => h.stress).toFixed(2)}, moves again after ${at(k, (h) => h.movesAt).toFixed(1)} s`));
    for (const b of birds) {
      expect((b[0] as Heard).startles).toBe(0);
      expect((b[0] as Heard).fear).toBeLessThan(0.02);
      for (let k = 1; k < LOUD.length; k++) expect((b[k] as Heard).startles).toBeGreaterThan(0);
    }
    for (let k = 1; k < LOUD.length; k++) {
      expect(at(k, (h) => h.fear)).toBeGreaterThan(at(k - 1, (h) => h.fear));
      expect(at(k, (h) => h.stress)).toBeGreaterThan(at(k - 1, (h) => h.stress));
    }
    const last = LOUD.length - 1;
    expect(at(last, (h) => h.fear) / at(1, (h) => h.fear)).toBeGreaterThanOrEqual(1.5);
    expect(Math.abs(at(last, (h) => h.stress) - 0.6)).toBeLessThanOrEqual(0.1);
    expect(at(last, (h) => h.stress) - at(1, (h) => h.stress)).toBeGreaterThanOrEqual(0.08);
    expect(at(last, (h) => h.movesAt) / at(1, (h) => h.movesAt)).toBeGreaterThanOrEqual(1.2);
  });
});
