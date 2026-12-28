/**
 * A bowl is round and solid on every side (24 Dec 2026, §304). A bird at a bowl is turned a little out of
 * the plane of its perch, so the tip of its beak comes down beside the bowl's middle line, the further
 * ahead the more. The place the tip was sent to and the steel it was kept out of were both reckoned along
 * the perch alone: reaching from afar to the near side, or over to the far side, the beak went through the
 * wall (the drinking film of 24 Dec, seed 51, feet at x 1125); and with the bowl close before the feet the
 * neck, folded as far as it goes, "touched" the water with the tip beyond the far wall. From every stand
 * round a bowl from which the bird says it gets into it, the tip that touches is in the hollow.
 */
import { describe, expect, it } from 'vitest';
import { applyReach, contactShare, ownJoints, solveShape, tipOf } from '../../src/core/body/reachPose';
import type { ReachBody } from '../../src/core/body/reachPose';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBowl, OutsidePerch } from '../../src/core/types';
import { headingGoal } from '../../src/core/world/bodyYaw';
import { cupSteel } from '../../src/core/world/cup';
import { basePose, neutralPose } from '../../src/core/world/pose';
import type { World } from '../../src/core/world/world';

const LEN = 205;
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const FOREIGN: OutsideBowl = { id: 'k', kind: 'food', x: BRANCH.x0 - 35, rimY: 973, half: 30.5, depth: 21, contentY: 980, available: 4.6, foodId: 'pellet' };
/** Between two stands looked at, DIP (the count of §304 went by 0.5; the wall was gone through over 1 to 20 DIP of stands). */
const STEP = 1;

describe('a bowl is solid all round', () => {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  const { world, brain } = sim as unknown as { world: World; brain: { reachBody(): ReachBody } };
  world.setOutside([{ id: FOREIGN.id, x: FOREIGN.x - FOREIGN.half, y: FOREIGN.rimY - 11, width: 2 * FOREIGN.half, height: FOREIGN.depth + 11, thing: true }], [BRANCH], [FOREIGN]);
  const rest = neutralPose();
  basePose(rest, 'perched');
  const own = ownJoints(rest, 'perched');
  const scale = brain.reachBody().scale;

  for (const [name, id, stands] of [['food', 'food-cup', 40], ['water', 'water-cup', 100], ['neighbour\'s', 'out:k', 8]] as const) {
    it(`${name} bowl: from wherever the beak gets into it, the tip that touches is in its hollow`, () => {
      const bowl = world.bowls().find((b) => b.id === id);
      if (!bowl) throw new Error(id);
      let reached = 0;
      let same = 0;
      const bad: string[] = [];
      for (const f of world.geo.surfaces) {
        if (f.kind !== 'perch') continue;
        for (let x = Math.max(f.x0, bowl.x - LEN); x <= Math.min(f.x1, bowl.x + LEN); x += STEP) {
          const facing = bowl.x > x ? 1 : -1;
          world.placeBird(f.id, world.uAt(f.id, x), facing);
          if (world.beakBowl(bowl.kind)?.id !== id) continue;
          const to = world.beakPoint(bowl.kind, 'take');
          if (!to) throw new Error(`no point from ${x}`);
          reached++;
          const { x: bx, y: by } = world.state.bird;
          const body: ReachBody = { x: bx, y: by, facing, heading: headingGoal('perched', facing, true), mode: 'perched', scale };
          const goal = { ...to, side: false };
          const d = solveShape(own, body, goal, null, world.solidDepthNear(bx, by, 2 * LEN), true, world.solidRoomNear(bx, by, 2 * LEN));
          const k = contactShare(own, body, to, d);
          const t = tipOf(applyReach({ ...own, neckPitch: [...own.neckPitch] }, k, d), [0, 0]);
          const off = Math.hypot(bx + t[0] * scale * Math.cos(body.heading) - bowl.x, t[0] * scale * Math.sin(body.heading));
          const below = by - t[1] * scale - bowl.rimY;
          const steel = cupSteel(bowl.half, bowl.depth, below);
          if (k > 1 || (below > 0 && (off > steel.inner || below > bowl.depth - steel.wall))) bad.push(`${x.toFixed(1)}: ${off.toFixed(1)} from the middle, ${below.toFixed(1)} below the rim, inside ${steel.inner.toFixed(1)}`);
          // The room told round the bowl is never more than there is: the shape is the one solved with every look.
          if (reached % 10 === 0) {
            expect(d).toEqual(solveShape(own, body, goal, null, world.solidDepthNear(bx, by, 2 * LEN), true));
            same++;
          }
        }
      }
      console.log(`${name}: ${reached} stands, ${bad.length} through the steel or beside the bowl`);
      expect(bad).toEqual([]);
      expect(reached).toBeGreaterThan(stands);
      if (stands > 10) expect(same).toBeGreaterThan(4);
    });
  }

  it('beside its middle line a bowl is as solid as along the perch', () => {
    const bowl = world.bowls().find((b) => b.id === 'water-cup');
    if (!bowl) throw new Error('water-cup');
    const below = 0.3 * bowl.depth;
    const { wall, inner } = cupSteel(bowl.half, bowl.depth, below);
    for (const turn of [0, 0.4, 1, Math.PI / 2, 2.5, -1]) {
      const at = (r: number): number => world.solidDepth(bowl.x + r * Math.cos(turn), bowl.rimY + below, r * Math.sin(turn));
      expect(at(inner - 0.01)).toBe(0);
      expect(at(inner + 0.4 * wall)).toBeGreaterThan(0);
      expect(at(bowl.half + 0.01)).toBe(0);
    }
  });
});
