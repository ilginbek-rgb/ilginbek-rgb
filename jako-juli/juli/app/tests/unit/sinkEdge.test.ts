/**
 * A bird coming down with its middle just past the end of its water cup's rim (§199, 22 Dec 2026). Measured
 * in the closed-way scene (escapeFlight, seed 51): the rim x 1220.94–1282.44 at y 933.08, the bird's middle
 * at x 1284.23, y 890.92, 1.79 DIP past the end, its feet 7 DIP below the rim. Only the point under its middle
 * was looked at for support, the ground at 1028 was found, and the body one step lower was in the cup: held
 * in the air 3.5 s. The feet span `world.feetHalfLen` to either side: the rim is under them. The feet come up
 * onto it at the sinking speed, and the body comes over the end of the rim at that speed, never in one step.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { advanceTravel, beginSinking, legRemaining, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { WorldState } from '../../src/core/world/types';
import { SURFACE } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

describe('coming down beside the end of a rim (§199)', () => {
  it.each([1.79, 5, -1.79])('with its middle %f DIP past the end, its feet below the rim, it stands on the rim, the body moving no faster than flight.sinkMps', (past) => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: LEN });
    const world = new World(structuredClone(sim.getState().world) as WorldState, LEN);
    const rim = world.surface(SURFACE.rimWater);
    if (!rim) throw new Error('no water rim');
    const end = Math.max(rim.x0, rim.x1);
    const begin = Math.min(rim.x0, rim.x1);
    const bird = world.state.bird;
    bird.mode = 'flying';
    bird.surfaceId = null;
    // Past the far end (past > 0), or past the near end (past < 0), its feet 7 DIP below the rim.
    bird.x = past > 0 ? end + past : begin + past;
    bird.y = rim.y0 + 7 - world.centreHeight;
    expect(Math.abs(past)).toBeLessThan(world.feetHalf);
    expect(world.bodyBlocked(bird.x, bird.y, 'flying', null)).toBe(false);
    const tr = beginSinking(world, hooks());
    const h = 1 / 120;
    const most = P('flight.sinkMps') * world.dipPerM * h;
    let held = 0;
    let worst = 0;
    let done = false;
    let t = 0;
    for (let i = 0; i < 2400 && !done; i++) {
      const x = bird.x;
      const y = bird.y;
      const step = Math.min(h, legRemaining(tr));
      if (step > 0) advanceTravel(world, tr, step, { flightStore: 1 });
      t += step;
      if ((tr.heldS ?? 0) > 0) held += step;
      worst = Math.max(worst, Math.hypot(bird.x - x, bird.y - y));
      if (legRemaining(tr) <= 1e-9) done = travelPhaseEnd(world, tr, hooks());
    }
    console.log(`middle ${past} DIP past the rim's end: stood on ${bird.surfaceId} after ${t.toFixed(3)} s, held ${held.toFixed(3)} s, largest step ${worst.toFixed(3)} DIP (sinking speed ${most.toFixed(3)} DIP a step)`);
    expect(done).toBe(true);
    expect(bird.surfaceId).toBe(SURFACE.rimWater);
    expect(held).toBe(0);
    // Coming down and coming over the end of the rim are one step together (§202), not one of each.
    expect(worst).toBeLessThanOrEqual(most * (1 + 1e-9));
    expect(t).toBeLessThan(1);
  });
});

describe('coming down grazing the side of a cup (§199, §202)', () => {
  it.each([0.25, 0.5, 1])('with its body in the air %f DIP over the side of the cup, it is pushed past the cup aside and down within one step a step, and comes to stand', (over) => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: LEN });
    const world = new World(structuredClone(sim.getState().world) as WorldState, LEN);
    const rim = world.surface(SURFACE.rimWater);
    if (!rim) throw new Error('no water rim');
    const bird = world.state.bird;
    bird.mode = 'flying';
    bird.surfaceId = null;
    // Where the body in the air, wings spread, its lowest part 10 DIP lower than the top of the cup, is just
    // clear of the cup's side; then `over` DIP nearer: its wing comes down on the cup's top corner.
    const low = rim.y0 + 10 - Math.min(...(world as unknown as { reach(f: boolean, b: boolean): { down: number }[] }).reach(true, false).map((r) => r.down));
    let clear = (rim.x0 + rim.x1) / 2;
    expect(world.bodyBlocked(clear, low, 'flying', null)).toBe(true);
    while (world.bodyBlocked(clear, low, 'flying', null)) clear += 0.25;
    bird.x = clear - over;
    bird.y = rim.y0 - 40 - world.centreHeight;
    expect(world.bodyBlocked(bird.x, bird.y, 'flying', null)).toBe(false);
    expect(world.bodyBlocked(bird.x, low, 'flying', null)).toBe(true);
    const tr = beginSinking(world, hooks());
    const h = 1 / 120;
    const most = P('flight.sinkMps') * world.dipPerM * h;
    let worst = 0;
    let held = 0;
    let done = false;
    for (let i = 0; i < 2400 && !done; i++) {
      const x = bird.x;
      const y = bird.y;
      const step = Math.min(h, legRemaining(tr));
      if (step > 0) advanceTravel(world, tr, step, { flightStore: 1 });
      if ((tr.heldS ?? 0) > 0) held += step;
      worst = Math.max(worst, Math.hypot(bird.x - x, bird.y - y));
      if (legRemaining(tr) <= 1e-9) done = travelPhaseEnd(world, tr, hooks());
    }
    console.log(`body ${over} DIP over the cup's side (clear at x ${clear.toFixed(2)}): stood on ${bird.surfaceId} at x ${bird.x.toFixed(1)}, held ${held.toFixed(3)} s, largest step ${worst.toFixed(3)} DIP (a step ${most.toFixed(3)})`);
    expect(done).toBe(true);
    expect(bird.surfaceId).not.toBeNull();
    expect(held).toBe(0);
    expect(bird.x).toBeGreaterThanOrEqual(clear - over);
    expect(worst).toBeLessThanOrEqual(most * (1 + 1e-9));
  });
});
