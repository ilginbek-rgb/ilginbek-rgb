/**
 * The straight rise at the start of a flight (§18b, 22 December 2026): the last form of a way the search
 * looks for (`World.clearFlight`), where something stands so close beside the body that the steepest climb
 * does not get it over. It is only a form of the way: where to is asked from outside, and a way that was
 * there without it stays as it was.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { FlightWay } from '../../src/core/world/body';
import { flightX, flightY } from '../../src/core/world/body';
import { advanceTravel, beginSinking, beginTravel, legRemaining, planFlight, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { Travel, WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });
/** The heights beside the water bowl it came down to: the last three are held in the build of 22 Dec 2026 too. */
const HEIGHTS = [874.81, 880, 885, 890, 893, 895, 898.95, 902];

/** The room of "the moment of seed 2" (outside.test.ts): the bowl under one wing, the neighbour beside. */
function scene(y: number): { world: World; sim: Simulation; inner: { brain: { comeDown(): void; reset(e: unknown[]): void; st: { travel: Travel | null } } } } {
  const sim = Simulation.createNew({ seed: 2, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  const branch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
  sim.command({ type: 'outside', room: 'main', bodies: [{ id: 'neighbour', x: 1425.8, y: branch.y0 + 10 - 230, width: 150, height: 230 }], perches: [branch] } as never);
  const inner = sim as unknown as { world: World; brain: { comeDown(): void; reset(e: unknown[]): void; st: { travel: Travel | null } } };
  inner.brain.reset([]);
  const bird = inner.world.state.bird;
  bird.mode = 'flying';
  bird.surfaceId = null;
  bird.x = 1323.77;
  bird.y = y;
  bird.facing = 1;
  return { world: inner.world, sim, inner };
}

const inside = (world: World): { wayFrom(x0: number, y0: number, x1: number, y1: number, w: number, h: number): FlightWay | null; riseHeights(x: number, y: number, dir: number): number[] } => world as never;

describe('a flight that sets off straight up', () => {
  it('a bird that came down beside the rim of a bowl flies off it, from every height it was looked at', () => {
    for (const y of HEIGHTS) {
      const { world, sim, inner } = scene(y);
      const bird = world.state.bird;
      inner.brain.comeDown();
      let t = 0;
      let last = 0;
      while (bird.surfaceId === null && t < 10) {
        const x0 = bird.x;
        sim.advanceSim(0.05);
        t += 0.05;
        expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
        const dx = Math.sign(bird.x - x0);
        if (dx !== 0 && last !== 0 && bird.surfaceId === null) expect(dx).toBe(last);
        if (dx !== 0) last = dx;
      }
      expect(bird.surfaceId, `from y ${y}`).not.toBeNull();
    }
  });

  it('is looked for only where there is no other way, by the least that opens one, and the whole way is free', () => {
    const { world } = scene(898.95);
    const perch = world.surface('stand-perch') as { x0: number; x1: number; y0: number };
    const rng = new Rng(18);
    const most = P('flight.riseMaxLen') * LEN;
    let rises = 0;
    let plain = 0;
    for (let i = 0; i < 4000; i++) {
      // Half of them anywhere about the bowls, half close beside the water bowl.
      const x = i % 2 === 0 ? 700 + rng.next() * 900 : 1323.5 + rng.next() * 8;
      const y = i % 2 === 0 ? 700 + rng.next() * 270 : 870 + rng.next() * 34;
      if (world.bodyBlocked(x, y, 'flying', null)) continue;
      const tx = perch.x0 + rng.next() * (perch.x1 - perch.x0);
      const ty = perch.y0 - world.centreHeight;
      const top = Math.min(y, ty);
      const old = inside(world).wayFrom(x, y, tx, ty, 0, top);
      const way = world.clearFlight(x, y, tx, ty, 0, top);
      if (old !== null) {
        expect(way).toEqual(old);
        plain++;
        continue;
      }
      if (way === null) continue;
      rises++;
      const riseY = way.riseY as number;
      expect(riseY).toBeLessThan(y);
      expect(y - riseY).toBeLessThanOrEqual(most + 1e-9);
      // From none of the tops it would clear with less of a rise is there a way.
      for (const lower of inside(world).riseHeights(x, y, Math.sign(tx - x))) {
        if (lower > riseY) expect(inside(world).wayFrom(x, lower, tx, ty, 0, Math.min(lower, ty))).toBeNull();
      }
      for (let k = 0; k <= 400; k++) {
        const s = k / 400;
        expect(world.bodyBlocked(flightX(x, tx, s, way), flightY(y, ty, s, way), 'flying', null)).toBe(false);
      }
    }
    console.log(`ways: ${plain} without a rise, ${rises} with one`);
    expect(plain).toBeGreaterThan(100);
    expect(rises).toBeGreaterThan(20);
  });

  it('rises no faster than it can, without a jump in its speed, and lands where it was sent', () => {
    const { world } = scene(898.95);
    const bird = world.state.bird;
    const tr = beginTravel(world, planFlight({ surfaceId: 'stand-perch', u: 0.5 }), 0, hooks()) as Travel;
    expect(tr.riseY).toBeDefined();
    const h = 1 / 240;
    const muscle = { flightStore: 1 };
    let v = { x: 0, y: 0 };
    let done = false;
    let fastest = 0;
    let hardest = 0;
    for (let i = 0; i < 4000 && !done; i++) {
      const x0 = bird.x;
      const y0 = bird.y;
      const step = Math.min(h, legRemaining(tr));
      if (step > 0) advanceTravel(world, tr, step, muscle);
      if (step === h && bird.mode === 'flying') {
        const now = { x: (bird.x - x0) / h / world.dipPerM, y: (bird.y - y0) / h / world.dipPerM };
        if (now.x === 0) fastest = Math.max(fastest, -now.y);
        if (i > 0) hardest = Math.max(hardest, Math.hypot(now.x - v.x, now.y - v.y) / h);
        v = now;
      }
      if (legRemaining(tr) <= 1e-9) done = travelPhaseEnd(world, tr, hooks());
    }
    expect(done).toBe(true);
    expect(bird.surfaceId).toBe('stand-perch');
    expect(fastest).toBeGreaterThan(0);
    expect(fastest).toBeLessThanOrEqual(P('flight.riseMps') + 1e-6);
    console.log(`rise: at most ${fastest.toFixed(2)} m/s, velocity changes by at most ${hardest.toFixed(1)} m/s2`);
    // The wings' largest (travel.ts WING_MAX_MPS2), with the net the way is worked out on.
    expect(hardest).toBeLessThanOrEqual((P('move.flightMps') / P('flight.brakeS') + P('flight.flareDecelMps2')) * 1.05);
  });

  it('a bird that stands sets off as before', () => {
    const { world } = scene(898.95);
    const bird = world.state.bird;
    const from = { x: bird.x, y: bird.y };
    const goal = { surfaceId: 'stand-perch', u: 0.6 };
    expect(world.flightClear(from.x, from.y, goal)).toBe(true);
    world.placeBird('stand-perch', 0.2);
    expect(world.flightClear(from.x, from.y, goal)).toBe(false);
  });

  it('a bird with nowhere it goes does not rise', () => {
    const { world } = scene(850);
    const bird = world.state.bird;
    const tr = beginSinking(world, hooks());
    let y = bird.y;
    for (let i = 0; i < 600; i++) {
      advanceTravel(world, tr, 1 / 60, { flightStore: 0 });
      expect(bird.y).toBeGreaterThanOrEqual(y);
      y = bird.y;
    }
    expect(tr.riseY).toBeUndefined();
  });
});
