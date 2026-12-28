// The way of the beak in, looked at only where it can matter (23 Dec 2026): the shape solved with the
// room about the tip known is bit for bit the one solved with every part of the way looked at.
import { describe, expect, it } from 'vitest';
import { applyReach, ownJoints, solveShape, tipOf } from '../../src/core/body/reachPose';
import type { ReachBody } from '../../src/core/body/reachPose';
import { headingGoal } from '../../src/core/world/bodyYaw';
import { basePose, neutralPose } from '../../src/core/world/pose';

const CASES = 400;
const SCALE = 94;
const FEET = { x: 600, y: 400 };

/** Numbers 0..1 of a fixed row (Park and Miller), for places that nobody picked. */
function row(seed: number): () => number {
  let s = seed;
  return () => {
    s = (s * 48271) % 2147483647;
    return s / 2147483647;
  };
}

/** One block: how deep a point is in it, and how far from it. */
function block(x0: number, y0: number, w: number, h: number): { depth: (x: number, y: number) => number; room: (x: number, y: number) => number } {
  return {
    depth: (x, y) => (x > x0 && x < x0 + w && y > y0 && y < y0 + h ? Math.min(x - x0, x0 + w - x, y - y0, y0 + h - y) : 0),
    room: (x, y) => Math.hypot(Math.max(x0 - x, 0, x - x0 - w), Math.max(y0 - y, 0, y - y0 - h)),
  };
}

describe('the way of the beak in', () => {
  it('with the room known the shape of a reach is the same, bit for bit, whatever stands by', () => {
    const rest = neutralPose();
    basePose(rest, 'perched');
    const own = ownJoints(rest, 'perched');
    const any = row(20261223);
    let close = 0;
    for (let c = 0; c < CASES; c++) {
      const facing = any() < 0.5 ? 1 : -1;
      const body: ReachBody = { x: FEET.x, y: FEET.y, facing, heading: headingGoal('perched', facing, true), mode: 'perched', scale: SCALE };
      const goal = { x: FEET.x + facing * (0.5 + 1.4 * any()) * SCALE, y: FEET.y + (0.3 - 0.9 * any()) * SCALE };
      // A block with a corner within a few DIP of the way the tip would go with nothing about: grazed, in it, or just missed.
      const open = solveShape(own, body, { ...goal, side: false }, null, () => 0, false);
      const tip = tipOf(applyReach({ ...own, neckPitch: [own.neckPitch[0], own.neckPitch[1], own.neckPitch[2]] }, 0.6 + 0.4 * any(), open));
      const edge = 4 * any() ** 2;
      const cx = FEET.x + Math.cos(body.heading) * tip[0] * SCALE + edge * (any() - 0.5) * 2;
      const cy = FEET.y - tip[1] * SCALE + edge * (any() - 0.5) * 2;
      const w = 4 + 40 * any();
      const h = 4 + 40 * any();
      const it0 = block(any() < 0.5 ? cx : cx - w, any() < 0.5 ? cy : cy - h, w, h);
      let looks = 0;
      const depth = (x: number, y: number): number => {
        const d = it0.depth(x, y);
        if (d > 0) looks++;
        return d;
      };
      // In every other case the bird is there already and the block comes in its way (it is sought from a shape whose way goes through it).
      const there = c % 2 === 0 ? null : open;
      let quick: number[] | null = there;
      let all: number[] | null = there;
      // As it is lived: sought anew from the shape of the step before, the point moving a little.
      for (let i = 0; i < 4; i++) {
        const at = { x: goal.x + 0.7 * i, y: goal.y + 0.3 * i, side: false };
        quick = solveShape(own, body, at, quick, it0.depth, false, it0.room);
        all = solveShape(own, body, at, all, depth, false);
        expect(quick, `${c} ${i}`).toEqual(all);
      }
      if (looks > 0) close++;
    }
    // Many of the ways go into something solid while the answer is sought (else the test would ask nothing).
    console.log(`the way met something solid in ${close} of ${CASES}`);
    expect(close).toBeGreaterThan(CASES / 5);
  });
});
