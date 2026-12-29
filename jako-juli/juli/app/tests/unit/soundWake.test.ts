/**
 * What wakes a sleeping bird in the dark. Until 24 Dec 2026 a number did: a startle stronger than 0.3 woke
 * it, a weaker one did nothing, and arousal hardly reached the sleep channel. Now the arousal cells silence
 * the sleep channel, and the sleeping brain is asked at the sound whether that channel still holds: how
 * loud a sound has to be follows from how strongly sleep is driven at that hour, and how long the bird stays
 * awake from how much the sound frightened it.
 *
 * The bands were written before the change (.cache/scratch/k25/uyanma-bant.md); the synapse was set on seeds
 * 971-973, which are not used here. No measured odds of waking to a sound were found for a bird.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { BANDS } from '../../src/core/neuro/cochlea';
import { Simulation } from '../../src/core/sim/simulation';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const SEEDS = [51, 7, 123];
const quiet = Array.from({ length: BANDS }, () => -90);
const bio = (sim: Simulation): { asleep: boolean } => (sim as unknown as { brain: { bio: { asleep: boolean } } }).brain.bio;
const hear = (sim: Simulation, bands: number[], dtS: number): void => {
  sim.command({ type: 'hear', frames: [{ dtS, bands }] });
  sim.advanceSim(dtS);
};

/** Saves of a bird asleep at 23:30 and, the same night, an hour before light. */
function night(seed: number): { deep: string; late: string } {
  const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.advanceSim(23.5 * 3600, { coarse: true });
  for (let i = 0; i < 240 && !bio(sim).asleep; i++) sim.advanceSim(30);
  const deep = JSON.stringify(sim.getState());
  sim.advanceSim(6.5 * 3600, { coarse: true });
  expect(bio(sim).asleep).toBe(true);
  return { deep, late: JSON.stringify(sim.getState()) };
}

/** One knock of `db` dB: minutes until the bird sleeps again and stays so for a minute (0: it slept on; at most 30). */
function awakeFor(save: string, db: number): number {
  const sim = Simulation.restore(JSON.parse(save), { rooms: ROOMS, tzOffsetMin: 0 });
  sim.command({ type: 'setSenses', microphone: true });
  for (let i = 0; i < 20; i++) hear(sim, quiet, 0.05);
  expect(bio(sim).asleep).toBe(true);
  let woke = false;
  const heard = (bands: number[], dtS: number): void => {
    hear(sim, bands, dtS);
    woke ||= !bio(sim).asleep;
  };
  for (const d of [0, -6, -14, -24]) heard(quiet.map((q, b) => (b >= 2 && b <= 23 ? db + d : q)), 0.02);
  for (let i = 0; i < 160; i++) heard(quiet, 0.05);
  sim.command({ type: 'setSenses', microphone: false });
  if (!woke) return 0;
  let since = bio(sim).asleep ? 0 : -1;
  let t = 0;
  for (; t < 1800 && !(since >= 0 && t - since >= 60); t += 2) {
    sim.advanceSim(2);
    if (!bio(sim).asleep) since = -1;
    else if (since < 0) since = t;
  }
  return since < 0 ? 30 : (since + 8) / 60;
}

describe('a sound in the night', () => {
  it('a faint one does not wake the bird, a middling one for a moment, a loud one for minutes; towards morning it wakes more easily', () => {
    let lateWoken = 0;
    for (const seed of SEEDS) {
      const save = night(seed);
      const [faint, soft, middling, loud] = [-45, -35, -25, -10].map((db) => awakeFor(save.deep, db)) as [number, number, number, number];
      const softLate = awakeFor(save.late, -35);
      measured.push(`seed ${seed}: awake for ${faint.toFixed(1)} / ${soft.toFixed(1)} / ${middling.toFixed(1)} / ${loud.toFixed(1)} min after -45 / -35 / -25 / -10 dB at 23:30; ${softLate.toFixed(1)} min after -35 dB at 6:00`);
      expect(faint, `seed ${seed}, faint`).toBe(0);
      expect(soft, `seed ${seed}, soft`).toBe(0);
      expect(middling, `seed ${seed}, middling`).toBeGreaterThan(0);
      expect(middling, `seed ${seed}, middling`).toBeLessThan(5);
      expect(loud, `seed ${seed}, loud`).toBeGreaterThan(2 * middling);
      if (softLate > 0) lateWoken += 1;
    }
    expect(lateWoken).toBeGreaterThanOrEqual(2);
  });
});
