/**
 * A bird standing on the floor feels the floor with its beak (24 December 2026, §308): the chain of the body that
 * reaches into a bowl and onto a perch is solved for the floor before it too. Before, it leaned out and pecked into
 * the air above the floor, at every touch (192 of 192 in four birds, six hours each).
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';
import { ownJoints, tipInRoom } from '../../src/core/body/reachPose';
import type { ReachBody } from '../../src/core/body/reachPose';
import type { PoseChannels } from '../../src/core/types';
import type { BehaviourState } from '../../src/core/behaviour/types';
import type { World } from '../../src/core/world/world';

interface Inside {
  world: World;
  brain: { st: BehaviourState; reachBody(): ReachBody; carried(): PoseChannels };
}

describe('a bird on the floor that explores', () => {
  it('puts the tip of its beak on the floor, never under it, and never pecks where there is nothing', () => {
    const sim = Simulation.createNew({ seed: 1202, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
    sim.advanceSim(7 * 3600, { coarse: true });
    const { world, brain } = sim as unknown as Inside;
    const near: number[] = [];
    let best = Infinity;
    let open = false;
    let nothing = 0;
    let deepest = -Infinity;
    for (let t = 0; t < 6 * 3600 && near.length < 12; t += 0.05) {
      sim.advanceSim(0.05);
      const { cur, travel } = brain.st;
      const bird = world.state.bird;
      const now = cur.id === 'explore' && cur.phase === 'touch' && !travel;
      const at = now ? world.touchPoint() : null;
      if (now && !open && at === null) nothing += 1;
      if (now && at && bird.mode === 'ground' && bird.reachPose) {
        const tip = tipInRoom(ownJoints(brain.carried(), bird.mode), brain.reachBody(), bird.reachPose.k, bird.reachPose.d);
        best = Math.min(best, Math.hypot(tip.x - at.x, tip.y - at.y));
        deepest = Math.max(deepest, tip.y - bird.y);
        open = true;
      } else if (open && !now) {
        near.push(best);
        best = Infinity;
        open = false;
      }
    }
    const got = near.filter((d) => d <= 0.03 * world.lengthDip).length;
    console.log(`floor touches: ${near.length}, reached ${got}; nearest ${near.map((d) => d.toFixed(1)).join(' ')}; deepest ${deepest.toFixed(2)} DIP; touches of nothing ${nothing}`);
    expect(near.length).toBe(12);
    expect(got).toBeGreaterThanOrEqual(11);
    expect(deepest).toBeLessThanOrEqual(0.5);
    expect(nothing).toBe(0);
  }, 300_000);
});
