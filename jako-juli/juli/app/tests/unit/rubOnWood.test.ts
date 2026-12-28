/**
 * 24 December 2026 (docs §307): what the beak is rubbed on is touched. The place it was sent to was sought no further
 * from the head at rest than a bowl's middle may be, which ended just short of where the tip gets to the bird's own perch;
 * the points nearer the feet that were asked instead were "touched" with the tip 12 to 21 DIP away from them, in the air.
 * And a bird that has eaten at a bowl on the end of its perch has the wood behind it: it turns round to it.
 */
import { beforeAll, describe, expect, it } from 'vitest';
import { applyReach, ownJoints, solveShape, tipInRoom, tipOf } from '../../src/core/body/reachPose';
import type { ReachBody } from '../../src/core/body/reachPose';
import type { PoseChannels } from '../../src/core/types';
import { Simulation } from '../../src/core/sim/simulation';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { headingGoal } from '../../src/core/world/bodyYaw';
import { basePose, neutralPose } from '../../src/core/world/pose';
import type { World } from '../../src/core/world/world';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

type Inside = { world: World; brain: { st: BehaviourState; reachBody(): ReachBody; carried(): PoseChannels; motor: { residue: number } } };
/** A touch ends within this much of the point, body lengths (the tip of the beak is about as thick). Test measure, set before the first run. */
const TOUCHES = 0.02;

function fresh(seed: number): Simulation {
  return Simulation.createNew({ seed, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
}

describe('what the beak goes to on wood or a bowl is touched', () => {
  it('from stands all along the perch, turned either way, the tip ends on the point; and wood the tip gets to is found', () => {
    const { world, brain } = fresh(1201) as unknown as Inside;
    const perch = world.geo.surfaces.find((s) => s.kind === 'perch');
    if (!perch) throw new Error('no perch');
    const rest = neutralPose();
    basePose(rest, 'perched');
    const own = ownJoints(rest, 'perched');
    const len = world.lengthDip;
    let found = 0;
    const off: string[] = [];
    const missed: string[] = [];
    for (let x = perch.x0 + 20; x <= perch.x1 - 20; x += 5) {
      for (const facing of [1, -1] as const) {
        world.placeBird(perch.id, world.uAt(perch.id, x), facing);
        const { x: bx, y: by } = world.state.bird;
        const at = world.touchPoint();
        if (at === null) {
          // Half a body length ahead the tip gets to its own perch: with wood there, something is found.
          const ahead = bx + facing * 0.5 * len;
          if (ahead > perch.x0 && ahead < perch.x1) missed.push(`${x.toFixed(0)}/${facing}`);
          continue;
        }
        if (at.bird) continue;
        found++;
        const scale = brain.reachBody().scale;
        const body: ReachBody = { x: bx, y: by, facing, heading: headingGoal('perched', facing, true), mode: 'perched', scale };
        const d = solveShape(own, body, { x: at.x, y: at.y, side: false }, null, world.solidDepthNear(bx, by, 2 * len), true, world.solidRoomNear(bx, by, 2 * len));
        const t = tipOf(applyReach({ ...own, neckPitch: [...own.neckPitch] }, 1, d), [0, 0]);
        const miss = Math.hypot(bx + t[0] * scale * Math.cos(body.heading) - at.x, by - t[1] * scale - at.y);
        if (miss > TOUCHES * len) off.push(`${x.toFixed(0)}/${facing}: ${miss.toFixed(1)}`);
      }
    }
    console.log(`found to touch at ${found} stands; not touched: ${off.length}; wood not found: ${missed.length}`);
    expect(found).toBeGreaterThan(40);
    expect(off).toEqual([]);
    expect(missed).toEqual([]);
  }, 120_000);
});

describe('after a meal at the bowl', () => {
  let sim: Simulation;
  beforeAll(() => {
    sim = fresh(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    const { st } = (sim as unknown as Inside).brain;
    for (let t = 0; t < 12 * 3600 && !(st.cur.id === 'eat' && st.cur.phase === 'wipe'); t += 0.05) sim.advanceSim(0.05);
  }, 600_000);

  it('the bird turns round to the wood and rubs the beak on it until nothing is felt there', () => {
    const { world, brain } = sim as unknown as Inside;
    const { st } = brain;
    expect(st.cur.phase).toBe('wipe');
    const at = world.touchPoint();
    expect(at?.bird).toBe(false);
    const before = brain.motor.residue;
    expect(before).toBeGreaterThan(0.2);
    let t = 0;
    for (; t < 30 && st.cur.id === 'eat' && st.cur.phase === 'wipe'; t += 0.05) sim.advanceSim(0.05);
    console.log(`rubbed for ${t.toFixed(1)} s: residue ${before.toFixed(2)} -> ${brain.motor.residue.toFixed(2)}`);
    expect(t).toBeLessThan(30);
    expect(brain.motor.residue).toBeLessThan(before - 0.05);
  }, 120_000);
});

describe('an exploring bird that feels something with its beak', () => {
  // Before 24 December 2026 the tip ended 9 to 10 DIP short at every touch (128 touches of three birds): the body
  // stayed turned as it sits. The measure here (0.03 of a body length) was set after that count and its repeat (2.0 DIP).
  it('is turned to it, and the tip gets there', () => {
    const sim = fresh(1201);
    sim.advanceSim(7 * 3600, { coarse: true });
    const { world, brain } = sim as unknown as Inside;
    const near: number[] = [];
    let best = Infinity;
    let open = false;
    for (let t = 0; t < 3 * 3600 && near.length < 15; t += 0.05) {
      sim.advanceSim(0.05);
      const { cur, travel } = brain.st;
      const bird = world.state.bird;
      const at = cur.id === 'explore' && cur.phase === 'touch' && !travel && bird.mode === 'perched' ? world.touchPoint() : null;
      if (at && !at.bird && bird.reachPose) {
        const tip = tipInRoom(ownJoints(brain.carried(), bird.mode), brain.reachBody(), bird.reachPose.k, bird.reachPose.d);
        best = Math.min(best, Math.hypot(tip.x - at.x, tip.y - at.y));
        open = true;
      } else if (open) {
        near.push(best);
        best = Infinity;
        open = false;
      }
    }
    const got = near.filter((d) => d <= 0.03 * world.lengthDip).length;
    console.log(`touches: ${near.length}, reached ${got}; nearest ${near.map((d) => d.toFixed(1)).join(' ')}`);
    expect(near.length).toBe(15);
    expect(got).toBeGreaterThanOrEqual(13);
  }, 300_000);
});
