/**
 * The velocity of the body in flight (§198, notes §17g part 2, §17n). Its change from one 50 ms frame to
 * the next is bounded by the wings (outside.test's step bound: 1.05 × the largest of the wings' thrust,
 * the flare and the brake before something in the way together with the flare), as a vector, and with
 * the frames of the take-off and the landing in: on a way that climbs over something and levels off,
 * where the bend took a turn of the velocity at once before (the speed along the way was the plain
 * profile, the bend's pull on the body was not); when a flight turns in the air onto a new way; and when
 * the bird begins to sink. Each is filmed from the perch to the perch.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBody, OutsidePerch } from '../../src/core/types';
import { advanceTravel, beginSinking, beginTravel, flightBraking, flightCounts, flightVelocity, legRemaining, planFlight, startSinking, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { Travel, WorldState } from '../../src/core/world/types';
import { OUTSIDE_PREFIX, World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const BRANCH_ID = `${OUTSIDE_PREFIX}branch`;
const H = 0.05;
const MOST = 1.05 * Math.max(P('flight.wingThrustMps2'), P('flight.flareDecelMps2'), P('move.flightMps') / P('flight.brakeS') + P('flight.flareDecelMps2'));

function newWorld(): World {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return new World(structuredClone(sim.getState().world) as WorldState, LEN);
}

const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

/** The middle of the body: the feet's point lifted by the centre height while it stands. */
function centre(world: World): { x: number; y: number } {
  const b = world.state.bird;
  return { x: b.x, y: b.mode === 'flying' ? b.y : b.y - world.centreHeight };
}

interface Film {
  /** Largest change of the velocity between two 50 ms frames, m/s². */
  worst: number;
  at: number;
  flewS: number;
  ended: string | null;
}

/**
 * Flies the travel to its end in steps of 1/120 s, and `turn` may put a new travel in its place once.
 * The body's middle is read on a 50 ms grid (between two steps, on the line between them); a second of
 * the body at rest before and after is in the film.
 */
function film(world: World, first: Travel, turn: (tr: Travel, t: number) => Travel | null = () => null): Film {
  const dpm = world.dipPerM;
  let tr = first;
  const pts: { x: number; y: number }[] = [];
  let t = 0;
  let prev = { t: 0, ...centre(world) };
  for (let k = 0; k < 20; k++) pts.push({ x: prev.x, y: prev.y });
  let next = H;
  let done = false;
  let flewS = 0;
  let turned = false;
  for (let i = 0; i < 40_000 && !done; i++) {
    const h = Math.min(1 / 120, legRemaining(tr));
    if (h > 0) advanceTravel(world, tr, h, { flightStore: 1 });
    t += h;
    if (world.state.bird.mode === 'flying') flewS += h;
    const now = { t, ...centre(world) };
    while (next <= t + 1e-12) {
      const f = now.t > prev.t ? (next - prev.t) / (now.t - prev.t) : 1;
      pts.push({ x: prev.x + (now.x - prev.x) * f, y: prev.y + (now.y - prev.y) * f });
      next += H;
    }
    prev = now;
    if (legRemaining(tr) <= 1e-9) done = travelPhaseEnd(world, tr, hooks());
    if (!done && !turned) {
      const n = turn(tr, t);
      if (n !== null) {
        tr = n;
        turned = true;
      }
    }
  }
  expect(done).toBe(true);
  const end = centre(world);
  for (let k = 0; k < 20; k++) pts.push(end);
  let worst = 0;
  let at = 0;
  for (let k = 2; k < pts.length; k++) {
    const a = pts[k - 2] as { x: number; y: number };
    const b = pts[k - 1] as { x: number; y: number };
    const c = pts[k] as { x: number; y: number };
    const dv = Math.hypot(c.x - 2 * b.x + a.x, c.y - 2 * b.y + a.y) / dpm / (H * H);
    if (dv > worst) {
      worst = dv;
      at = (k - 21) * H;
    }
  }
  return { worst, at, flewS, ended: world.state.bird.surfaceId };
}

/** A block standing on the floor half way to the branch: the way to it climbs over the block and levels off. */
function blockOnTheWay(world: World): OutsideBody {
  const to = world.point(BRANCH_ID, 0.9);
  const x = (world.state.bird.x + to.x) / 2;
  return { id: 'block', x: x - 40, y: 640, width: 80, height: 392 };
}

describe('the velocity of the body in flight (§198)', () => {
  it('changes no faster than the wings allow on a way over something solid, take-off and landing in', () => {
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const block = blockOnTheWay(world);
    world.setOutside([block], [BRANCH]);
    const tr = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    expect(tr.levelY).toBeDefined();
    const f = film(world, tr);
    console.log(`way over a block: largest change of the velocity ${f.worst.toFixed(2)} m/s² at ${f.at.toFixed(2)} s (bound ${MOST.toFixed(2)}), in the air ${f.flewS.toFixed(2)} s`);
    expect(f.ended).toBe(BRANCH_ID);
    expect(f.worst).toBeLessThan(MOST);
  });

  it('and on a plain bow', () => {
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const tr = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    expect(tr.levelY).toBeUndefined();
    const f = film(world, tr);
    console.log(`plain bow: largest change ${f.worst.toFixed(2)} m/s² at ${f.at.toFixed(2)} s`);
    expect(f.worst).toBeLessThan(MOST);
  });

  it('slows as much in the last instant of the flare as before it: the rest after the end of its way is not read as slowing (§303)', () => {
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const tr = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    let seen = 0;
    for (let i = 0; i < 40_000 && tr.phase !== 'touchdown'; i++) {
      const left = legRemaining(tr);
      if (tr.phase === 'flare' && tr.dur - tr.t < 0.02) {
        seen++;
        expect(flightBraking(world, tr) / P('flight.flareDecelMps2'), `${(tr.dur - tr.t).toFixed(4)} s`).toBeGreaterThan(0.95);
      }
      if (left > 0) advanceTravel(world, tr, Math.min(1 / 960, left), { flightStore: 1 });
      else if (travelPhaseEnd(world, tr, hooks())) break;
    }
    expect(seen).toBeGreaterThan(10);
  });

  it('a flight that turns in the air onto a new way sets off from the velocity it has', () => {
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const home = world.state.bird.surfaceId as string;
    const homeU = world.state.bird.u;
    const tr = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    let before = { x: 0, y: 0 };
    let after = { x: 0, y: 0 };
    const noStop = flightCounts.noStop;
    const f = film(world, tr, (cur, t) => {
      if (cur.phase !== 'cruise' || t < 1.2) return null;
      before = flightVelocity(world, cur);
      const n = beginTravel(world, planFlight({ surfaceId: home, u: homeU }), 0, hooks(), false, cur) as Travel;
      after = flightVelocity(world, n);
      return n;
    });
    console.log(`turned in the air: velocity before ${before.x.toFixed(3)},${before.y.toFixed(3)} after ${after.x.toFixed(3)},${after.y.toFixed(3)} m/s; largest change ${f.worst.toFixed(2)} m/s² at ${f.at.toFixed(2)} s`);
    expect(Math.hypot(before.x, before.y)).toBeGreaterThan(0.5);
    expect(Math.hypot(after.x - before.x, after.y - before.y)).toBeLessThan(1e-3);
    expect(flightCounts.noStop).toBe(noStop);
    expect(f.ended).toBe(home);
    expect(f.worst).toBeLessThan(MOST);
  });

  it('a bird that begins to sink in the cruise keeps its velocity and comes to rest on what is under it', () => {
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const tr = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    let before = { x: 0, y: 0 };
    let after = { x: 0, y: 0 };
    const f = film(world, tr, (cur, t) => {
      if (cur.phase !== 'cruise' || t < 1.2) return null;
      before = flightVelocity(world, cur);
      startSinking(world, cur);
      after = flightVelocity(world, cur);
      return cur;
    });
    console.log(`began to sink: velocity before ${before.x.toFixed(3)},${before.y.toFixed(3)} after ${after.x.toFixed(3)},${after.y.toFixed(3)} m/s; largest change ${f.worst.toFixed(2)} m/s² at ${f.at.toFixed(2)} s; came down on ${f.ended}`);
    expect(Math.hypot(before.x, before.y)).toBeGreaterThan(0.5);
    expect(Math.hypot(after.x - before.x, after.y - before.y)).toBeLessThan(1e-9);
    expect(f.ended).not.toBeNull();
    expect(f.worst).toBeLessThan(MOST);
  });

  it('a bird whose way is dropped in the cruise comes down from the velocity it has, not from rest (§206)', () => {
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const tr = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    let before = { x: 0, y: 0 };
    let after = { x: 0, y: 0 };
    let rest = { x: 0, y: 0 };
    const f = film(world, tr, (cur, t) => {
      if (cur.phase !== 'cruise' || t < 1.2) return null;
      before = flightVelocity(world, cur);
      // What brain.ts comeDown does with the way it was on (§206), and what it did before: from rest.
      rest = flightVelocity(world, beginSinking(world, hooks()));
      const n = beginSinking(world, hooks(), cur);
      after = flightVelocity(world, n);
      return n;
    });
    console.log(`way dropped in the cruise: velocity before ${before.x.toFixed(3)},${before.y.toFixed(3)} after ${after.x.toFixed(3)},${after.y.toFixed(3)} m/s (from rest it would be ${rest.x.toFixed(3)},${rest.y.toFixed(3)}); largest change ${f.worst.toFixed(2)} m/s² at ${f.at.toFixed(2)} s; came down on ${f.ended}`);
    expect(Math.hypot(before.x, before.y)).toBeGreaterThan(0.5);
    expect(Math.hypot(after.x - before.x, after.y - before.y)).toBeLessThan(1e-9);
    expect(f.ended).not.toBeNull();
    expect(f.worst).toBeLessThan(MOST);
  });
});
