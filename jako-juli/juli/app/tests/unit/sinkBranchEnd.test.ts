/**
 * A bird coming straight down beside the end of a still branch, the end under the widest part of its body
 * (a wing) by 1 to 40 DIP (24 Dec 2026). Until then the body slowed only for what was under its feet: it
 * met the branch's end at the sinking speed, was moved aside all at once or stopped in one step, and what
 * the travel kept as its velocity went to zero. Measured before the change (205 DIP bird, either side):
 *
 *   step 0.05 s   N 1: 13.60 m/s², N 5: 13.72, N 10: 14.09 (moved aside); N 19, N 40: 20.00 (held)
 *   step 1/120 s  N 1: 113.73 (moved aside); N 5, 10, 19, 40: 120.00 (held)
 *
 * Bands, written before the code (TASARIM-SURTUNME.md §3, band 5):
 *   (a) the velocity of the body's middle never changes by more than `MOST` in a step (footing's limit);
 *   (b) no step takes the body further into anything solid;
 *   (c) in the air, what the travel keeps as its velocity is how the body went in the step (in the step that
 *       brings its feet onto a surface it keeps none, as before: on its feet it is at rest);
 *   (d) it is held in the air no longer than before: where it was not held before, it is not held.
 */
import { describe, expect, it } from 'vitest';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { advanceTravel, beginSinking, legRemaining, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';
import type { BodyAt } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const BRANCH = { id: 'branch', x0: 300, y0: 600, x1: 700, y1: 600 };
const ON = 'out:branch';
/** The most the wings and the brake change its velocity by, m/s², with the 5 % of `footing.test.ts`. */
const MOST = 10.08;
/** Where it was not held before the change (measured in the tree before it): the overlaps, by step. */
const FREE_BEFORE: Record<string, readonly number[]> = { coarse: [1, 5, 10], fine: [1] };
const STEPS = [
  { name: 'coarse', h: 0.05 },
  { name: 'fine', h: 1 / 120 },
] as const;
const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

function scene(): World {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  sim.command({ type: 'outside', room: 'main', bodies: [], perches: [BRANCH], bowls: [] });
  return new World(structuredClone(sim.getState().world) as WorldState, LEN);
}

interface Seen { accel: number; at: string; deeper: number; off: number; held: number; t: number; done: boolean; on: string | null; aside: number }

/** It comes straight down from 260 DIP above the branch, the branch's end `n` DIP under the widest part of its body. */
function comeDown(side: 1 | -1, n: number, h: number): Seen {
  const world = scene();
  const s = world.surface(ON);
  if (!s) throw new Error('no branch');
  const top = Math.min(s.y0, s.y1);
  const end = side > 0 ? Math.max(s.x0, s.x1) : Math.min(s.x0, s.x1);
  const bird = world.state.bird;
  bird.mode = 'flying';
  bird.surfaceId = null;
  // Where the body, lying across the top of the branch, just clears its end: found, not taken from the body's measures.
  let clearX = end;
  for (let i = 0; i < 4000 && world.bodyBlocked(clearX, top - 5, 'flying', null); i++) clearX += side * 0.25;
  expect(world.bodyBlocked(clearX, top - 5, 'flying', null)).toBe(false);
  expect(world.bodyBlocked(clearX - side * 0.5, top - 5, 'flying', null)).toBe(true);
  bird.x = clearX - side * n;
  bird.y = top - 260;
  expect(world.bodyBlocked(bird.x, bird.y, 'flying', null)).toBe(false);
  // The end is under a wing, not under its feet.
  expect(world.supportUnder(bird.x, bird.y, top + 1)).toBeNull();
  const x0 = bird.x;
  const ch = world.centreHeight;
  const middle = (): { x: number; y: number } => ({ x: bird.x, y: bird.y - (bird.mode === 'flying' ? 0 : ch) });
  const tr = beginSinking(world, hooks());
  const out: Seen = { accel: 0, at: '', deeper: 0, off: 0, held: 0, t: 0, done: false, on: null, aside: 0 };
  let p = middle();
  let v = { x: 0, y: 0 };
  for (let i = 0; i < 6000 && !out.done && out.held < 2; i++) {
    const from: BodyAt = { x: bird.x, y: bird.y, mode: bird.mode, on: bird.surfaceId };
    const step = Math.min(h, legRemaining(tr));
    if (step > 0) advanceTravel(world, tr, step, { flightStore: 1 });
    const dt = step > 0 ? step : h;
    out.t += dt;
    if ((tr.heldS ?? 0) > 0) out.held += dt;
    const to: BodyAt = { x: bird.x, y: bird.y, mode: bird.mode, on: bird.surfaceId };
    if (from.mode === to.mode && from.on === to.on && world.deeper(from, to)) out.deeper += 1;
    const q = middle();
    const u = { x: (q.x - p.x) / world.dipPerM / dt, y: (q.y - p.y) / world.dipPerM / dt };
    const a = Math.hypot(u.x - v.x, u.y - v.y) / dt;
    if (a > out.accel) {
      out.accel = a;
      out.at = `${i} x ${q.x.toFixed(1)} y ${q.y.toFixed(1)}`;
    }
    // In the air and still coming down, its feet on nothing: what the travel keeps is how the body went.
    const feetDown = world.supportUnder(bird.x, bird.y, bird.y + ch + 1e-6) !== null;
    if (bird.mode === 'flying' && tr.sinking === true && step > 0 && !feetDown) out.off = Math.max(out.off, Math.hypot((tr.svx ?? 0) - u.x, (tr.svy ?? 0) - u.y));
    p = q;
    v = u;
    if (legRemaining(tr) <= 1e-9) out.done = travelPhaseEnd(world, tr, hooks());
  }
  // Standing, it is at rest: the last of its velocity went in the step after.
  if (out.done) {
    const a = Math.hypot(v.x, v.y) / h;
    if (a > out.accel) {
      out.accel = a;
      out.at = 'standing';
    }
  }
  out.on = bird.surfaceId;
  out.aside = bird.x - x0;
  return out;
}

describe('coming down beside the end of a still branch (24 Dec 2026)', () => {
  for (const { name, h } of STEPS) {
    for (const side of [1, -1] as const) {
      it.each([1, 5, 10, 19, 40])(`${name} steps, ${side > 0 ? 'right' : 'left'} end, %i DIP under its body: its velocity never changes at once`, (n) => {
        const s = comeDown(side, n, h);
        console.log(`${name} ${side > 0 ? 'right' : 'left'} N ${n}: largest change ${s.accel.toFixed(2)} m/s² (step ${s.at}), ${s.done ? `stood on ${s.on}` : 'held in the air'} after ${s.t.toFixed(2)} s, held ${s.held.toFixed(2)} s, aside ${s.aside.toFixed(1)} DIP, record off by ${s.off.toExponential(1)} m/s, deeper ${s.deeper}`);
        // (a)
        expect(s.accel).toBeLessThanOrEqual(MOST);
        // (b)
        expect(s.deeper).toBe(0);
        // (c)
        expect(s.off).toBeLessThan(1e-9);
        // (d)
        if (FREE_BEFORE[name]!.includes(n)) {
          expect(s.held).toBe(0);
          expect(s.done).toBe(true);
          expect(s.on).not.toBeNull();
          // Pushed away from the branch, not onto it.
          expect(s.on).not.toBe(ON);
          expect(Math.sign(s.aside)).toBe(side);
        } else expect(s.done || s.held > 0).toBe(true);
      });
    }
  }
});
