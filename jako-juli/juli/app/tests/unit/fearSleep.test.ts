/**
 * How soon a frightened bird sleeps again. Until 24 Dec 2026 a bird that a clap had woken and sent off
 * in the night was asleep again a minute later, its body strained to 0.55. Now the cells of the decision
 * circuit that feel the strain also hold the sleep channel back and drive the watching one.
 *
 * The bands were written before the synapses (.cache/scratch/k24/korku-uyku-bant.md); the weights were
 * set on seeds 971-973, which are not used here. No such time was found for a bird (rats stay awake for
 * about two hours after being put into another rat's cage: Cano, Mochizuki & Saper 2008, seen in a search
 * summary only), so the band of U1 is a choice.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { BANDS } from '../../src/core/neuro/cochlea';
import { Simulation } from '../../src/core/sim/simulation';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const quiet = Array.from({ length: BANDS }, () => -90);
const CLAP = [0, -6, -14, -24].map((d) => quiet.map((q, b) => (b >= 2 && b <= 23 ? -10 + d : q)));
const inside = (sim: Simulation): { bio: { asleep: boolean; stress: number }; st: { cur: { id: string } } } => (sim as unknown as { brain: { bio: { asleep: boolean; stress: number }; st: { cur: { id: string } } } }).brain;
const hear = (sim: Simulation, bands: number[], dtS: number): void => {
  sim.command({ type: 'hear', frames: [{ dtS, bands }] });
  sim.advanceSim(dtS);
};

/** The save of a bird asleep in the middle of the night. */
function night(seed: number): string {
  const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.advanceSim(23.5 * 3600, { coarse: true });
  for (let i = 0; i < 240 && !inside(sim).bio.asleep; i++) sim.advanceSim(30);
  return JSON.stringify(sim.getState());
}

/** Claps `times` at a sleeping bird, 20 s apart; minutes from the last clap until it is asleep and stays so for a minute (at most 95). */
function sleepsAgain(save: string, times: number): { min: number; strain: number; watched: number } {
  const sim = Simulation.restore(JSON.parse(save), { rooms: ROOMS, tzOffsetMin: 0 });
  sim.command({ type: 'setSenses', microphone: true });
  for (let i = 0; i < 20; i++) hear(sim, quiet, 0.05);
  expect(inside(sim).bio.asleep).toBe(true);
  for (let k = 0; k < times; k++) {
    for (const f of CLAP) hear(sim, f, 0.02);
    for (let i = 0; i < 80; i++) hear(sim, quiet, 0.05);
    if (k < times - 1) sim.advanceSim(16);
  }
  const strain = inside(sim).bio.stress;
  expect(inside(sim).bio.asleep).toBe(false);
  sim.command({ type: 'setSenses', microphone: false });
  let since = -1;
  let watched = 0;
  let t = 0;
  for (; t < 5700 && !(since >= 0 && t - since >= 60); t += 2) {
    sim.advanceSim(2);
    if (!inside(sim).bio.asleep) since = -1;
    else if (since < 0) since = t;
    if (inside(sim).st.cur.id === 'perchIdle') watched += 2 / 60;
  }
  return { min: since < 0 ? 95 : since / 60, strain, watched };
}

describe('a frightened bird does not go straight back to sleep', () => {
  it('woken by a clap it stays awake and watches until the strain has worn off, longer after many claps, and sleeps again the same night', () => {
    const once: number[] = [];
    const often: number[] = [];
    for (const seed of [51, 7, 123, 2024]) {
      const save = night(seed);
      const a = sleepsAgain(save, 1);
      const b = sleepsAgain(save, 8);
      measured.push(`seed ${seed}: one clap, strain ${a.strain.toFixed(2)}, asleep after ${a.min.toFixed(1)} min (watching ${a.watched.toFixed(1)}); eight claps, strain ${b.strain.toFixed(2)}, ${b.min.toFixed(1)} min (watching ${b.watched.toFixed(1)})`);
      once.push(a.min);
      often.push(b.min);
      expect(b.min, `seed ${seed}`).toBeGreaterThan(a.min);
      expect(b.min, `seed ${seed}`).toBeLessThanOrEqual(90);
      expect(a.watched, `seed ${seed}`).toBeGreaterThan(0.5 * a.min);
    }
    const mid = [...once].sort((x, y) => x - y);
    expect(((mid[1] as number) + (mid[2] as number)) / 2).toBeGreaterThanOrEqual(3);
    expect(((mid[1] as number) + (mid[2] as number)) / 2).toBeLessThanOrEqual(45);
    expect(often).toHaveLength(4);
  });
});
