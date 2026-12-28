/**
 * 23 December 2026 (docs §246): a bird rubbed its beak in the air for hours, at 17:32 and in the dark.
 * The wood it had picked lay at the edge of its reach; the tip, as its body stood, did not get to it, so
 * nothing was rubbed off and the rubbing never ended. A beak that touches nothing has nothing to rub on.
 */
import { beforeAll, describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimState } from '../../src/core/types';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

/** As long as five of the longest wipes measured in `motor.test` (one takes up to about 6 s). */
const LONGEST_S = 30;
type Inside = { s: { world: { bird: { x: number; facing: 1 | -1; heading: number; reachPose?: unknown } } }; brain: { st: { cur: { id: string; phase: string } } }; getState(): SimState; advanceSim(s: number, o?: { coarse: boolean }): void };

describe('the wipe of the beak ends wherever the bird stands', () => {
  let atWipe: SimState;
  beforeAll(() => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' }) as unknown as Inside;
    sim.advanceSim(7 * 3600, { coarse: true });
    for (let t = 0; t < 12 * 3600 && !(sim.brain.st.cur.id === 'eat' && sim.brain.st.cur.phase === 'wipe'); t += 0.05) sim.advanceSim(0.05);
    expect(sim.brain.st.cur.phase).toBe('wipe');
    atWipe = sim.getState();
  }, 600_000);

  it('round the stands where it did not, facing either way', () => {
    const stuck: string[] = [];
    let stands = 0;
    // Half a pixel apart round two stands at which birds were found rubbing on (934.84 to the left, 986.84 to the right).
    for (const x of [934.84, 986.84].flatMap((c) => Array.from({ length: 17 }, (_, i) => c + (i - 8) / 2))) {
      for (const facing of [1, -1] as const) {
        const sim = Simulation.restore(JSON.parse(JSON.stringify(atWipe)) as SimState, { rooms: CLI_ROOMS, tzOffsetMin: 0 }) as unknown as Inside;
        const bird = sim.s.world.bird;
        bird.x = x;
        if (facing !== bird.facing) Object.assign(bird, { facing, turnTo: facing, heading: Math.PI - bird.heading });
        delete bird.reachPose;
        if (sim.brain.st.cur.phase !== 'wipe') continue;
        stands += 1;
        let t = 0;
        while (t < LONGEST_S && sim.brain.st.cur.id === 'eat' && sim.brain.st.cur.phase === 'wipe') {
          sim.advanceSim(0.05);
          t += 0.05;
        }
        if (t >= LONGEST_S) stuck.push(`${x.toFixed(2)}/${facing}`);
      }
    }
    console.log(`MEASURED wipes: ${stands} stands, still rubbing after ${LONGEST_S} s at ${stuck.length}: ${stuck.join(' ')}`);
    expect(stands).toBeGreaterThan(50);
    expect(stuck).toEqual([]);
  }, 600_000);
});
