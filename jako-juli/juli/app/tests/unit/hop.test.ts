/**
 * The hop as the legs do it (22 December 2026, core/world/hop.ts). The bands S1-S4 were written before the code
 * (design note `sicrama-tasarim.md`, section 5).
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { hopAt, hopMotion, legsCan, pushFor } from '../../src/core/world/hop';
import type { HopMotion } from '../../src/core/world/hop';
import { advanceTravel, beginTravel, hopView, legRemaining, travelPhaseEnd } from '../../src/core/world/travel';
import type { Travel, WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const G = P('world.gravityMps2');
const L = 0.33;
const PEAK = P('hop.legPeakBw');
/** Every hop the legs can do on a grid of ways: along 0..0.3 m, up and down 0.2 m, ground and branch. */
const GRID: HopMotion[] = [];
for (const g0 of [true, false])
  for (const g1 of [true, false])
    for (let along = 0; along <= 0.3001; along += 0.02)
      for (let rise = -0.2; rise <= 0.2001; rise += 0.02) {
        const m = hopMotion(along, rise, L, g0, g1);
        if (legsCan(m)) GRID.push(m);
      }

describe('the motion of a hop', () => {
  it('there are hops the legs can do, and the longest flat one is 0.238 m', () => {
    expect(GRID.length).toBeGreaterThan(200);
    expect(legsCan(hopMotion(0.238, 0, L, true, true))).toBe(true);
    expect(legsCan(hopMotion(0.24, 0, L, true, true))).toBe(false);
    // The low perch, 0.139 m above the ground: not up, and not down (the landing).
    expect(legsCan(hopMotion(0, 0.139, L, true, false))).toBe(false);
    expect(legsCan(hopMotion(0, -0.139, L, false, true))).toBe(false);
  });

  it('S1: in the air there is only gravity', () => {
    for (const m of GRID) {
      const t0 = P('hop.crouchS') + m.push.T;
      const d = 1e-3;
      if (m.airS < 4 * d) continue;
      for (const q of [0.2, 0.5, 0.8]) {
        const t = t0 + d + q * (m.airS - 2 * d);
        const [a, b, c] = [hopAt(m, t - d), hopAt(m, t), hopAt(m, t + d)];
        expect(b.part).toBe('air');
        expect(Math.abs((a.hipY - 2 * b.hipY + c.hipY) / (d * d) + G)).toBeLessThan(0.01 * G);
        expect(Math.abs(c.hipX - 2 * b.hipX + a.hipX) / (d * d)).toBeLessThan(0.01 * G);
      }
    }
  });

  it('S2: on the ground the feet push and never pull, at most as hard as the legs can', () => {
    let most = 0;
    let least = 9;
    for (const m of GRID) {
      const t1 = P('hop.crouchS') + m.push.T;
      const t2 = t1 + m.airS;
      const d = 1e-4;
      for (let t = d; t < m.totalS - d; t += m.totalS / 400) {
        const [a, b, c] = [hopAt(m, t - d), hopAt(m, t), hopAt(m, t + d)];
        if (a.part !== c.part || b.part === 'air') continue;
        const up = (a.hipY - 2 * b.hipY + c.hipY) / (d * d) + G;
        const along = (a.hipX - 2 * b.hipX + c.hipX) / (d * d);
        most = Math.max(most, Math.hypot(up, along) / G);
        least = Math.min(least, up / G);
      }
      expect(t2).toBeLessThan(m.totalS);
    }
    console.log(`hop: force on the ground ${least.toFixed(3)} .. ${most.toFixed(3)} times the weight over ${GRID.length} hops`);
    expect(least).toBeGreaterThanOrEqual(0);
    expect(most).toBeLessThanOrEqual(PEAK * 1.001);
  });

  it('S3: the speed never changes at once where one part goes over into the next; it starts and ends at rest on its place', () => {
    let worst = 0;
    for (const m of GRID) {
      const e = 1e-6;
      const c = P('hop.crouchS');
      const edges = [c, c + m.push.T, c + m.push.T + m.airS, c + m.push.T + m.airS + m.land.T];
      for (const t of edges) {
        const v = (s: number): [number, number] => {
          const a = hopAt(m, s - e);
          const b = hopAt(m, s + e);
          return [(b.hipX - a.hipX) / (2 * e), (b.hipY - a.hipY) / (2 * e)];
        };
        const before = v(t - 2 * e);
        const after = v(t + 2 * e);
        worst = Math.max(worst, Math.hypot(after[0] - before[0], after[1] - before[1]));
      }
      const start = hopAt(m, 0);
      const end = hopAt(m, m.totalS);
      expect(Math.hypot(start.x, start.y)).toBeLessThan(1e-9);
      expect(Math.hypot(end.x - m.along, end.y - m.rise)).toBeLessThan(1e-9);
      expect(end.crouch).toBeCloseTo(0, 9);
    }
    console.log(`hop: largest jump of the speed at an edge ${worst.toExponential(1)} m/s`);
    expect(worst).toBeLessThan(0.05);
  });

  it('S7: every hop is one unbroken way, the shortest too (24 December 2026: under about 20 DIP the body was put over at the top in one step)', () => {
    const dip = L / 205;
    let open = 0;
    let n = 0;
    for (const g0 of [true, false])
      for (const g1 of [true, false])
        for (const rise of [-60, -10, -3, 0, 3, 10, 60])
          for (let along = 0.5; along <= 200; along += along < 40 ? 0.5 : 8) {
            const m = hopMotion(along * dip, rise * dip, L, g0, g1);
            open = Math.max(open, Math.abs(m.push.sx + m.vx * m.airS + m.land.sx - m.along), Math.abs(m.low0 + m.push.sy + m.vy * m.airS - (G * m.airS * m.airS) / 2 - (m.rise + m.low1 + m.land.sy)));
            n += 1;
          }
    console.log(`hop: ${n} ways, largest gap between the way through the air and the legs' ways ${open.toExponential(1)} m`);
    expect(open).toBeLessThan(1e-6);
  });

  it('S4: against the measured jumps of a ptarmigan (Biology Open 2014): force within 15 %, its moment within 10 ms', () => {
    for (const [vx, vy, T, bw, ms] of [[0.44, 2.13, 0.102, 4.21, 48], [0.18, 1.23, 0.125, 2.73, 49]] as const) {
      const p = pushFor(vx, vy, Math.hypot((vx * T) / 2, (vy * T) / 2 + (G * T * T) / 12));
      expect(p.T).toBeCloseTo(T, 9);
      let peak = 0;
      let at = 0;
      for (let t = 0; t <= T; t += 1e-4) {
        const f = (G * (1 - t / T) + p.ay * Math.sin((Math.PI * t) / T)) / G;
        if (f > peak) [peak, at] = [f, t * 1000];
      }
      expect(Math.abs(peak / bw - 1)).toBeLessThan(0.15);
      expect(Math.abs(at - ms)).toBeLessThan(10);
    }
  });

  it('S6: the leg is never longer than the drawing can open it', () => {
    let most = 0;
    for (const m of GRID)
      for (let i = 0; i <= 200; i++) {
        const at = hopAt(m, (m.totalS * i) / 200);
        most = Math.max(most, Math.hypot(at.footX - at.hipX, at.footY - at.hipY) / L);
      }
    console.log(`hop: longest leg ${most.toFixed(4)} body lengths`);
    expect(most).toBeLessThanOrEqual(0.281);
  });
});

describe('a hop on its way', () => {
  const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
  const hooks = { rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined };
  const hopping = (): { world: World; tr: Travel; goal: { x: number; y: number } } => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
    const world = new World(structuredClone(sim.getState().world) as WorldState, 205);
    // Clear of the stand: under its branch a hop meets the wood, and is held there.
    // It looks the way it goes: a hop to the other side waits for the turn first (hopTurn.test.ts).
    world.placeBird('ground', 0.15, 1);
    const u = 0.15 + (0.2 * world.dipPerM) / 1920;
    const tr = beginTravel(world, [{ kind: 'hop', sb: 'ground', ub: u }], 0, hooks) as Travel;
    return { world, tr, goal: world.point('ground', u) };
  };
  const finish = (world: World, tr: Travel, h: number): void => {
    let guard = 0;
    for (let done = false; !done && guard < 1e5; guard++) {
      const step = Math.min(h, legRemaining(tr));
      if (step > 1e-9) advanceTravel(world, tr, step, { flightStore: 1 });
      if (legRemaining(tr) <= 1e-9) done = travelPhaseEnd(world, tr, hooks);
      expect(Number.isFinite(world.state.bird.x) && Number.isFinite(world.state.bird.y)).toBe(true);
    }
    expect(guard).toBeLessThan(1e5);
  };

  it('lands on its place whatever the step, and the drawing is told of it until then', () => {
    for (const h of [0.05, 1 / 240]) {
      const { world, tr, goal } = hopping();
      expect(hopView(world, tr)?.t).toBe(0);
      finish(world, tr, h);
      expect(world.state.bird.x).toBeCloseTo(goal.x, 6);
      expect(world.state.bird.y).toBeCloseTo(goal.y, 6);
      expect(hopView(world, tr)).toBeNull();
    }
  });

  it('a hop saved half way by an older version (0.35 s long) goes on by its ends and lands on its place', () => {
    const { world, tr, goal } = hopping();
    tr.t = 0.2;
    tr.dur = 0.35;
    const old = JSON.parse(JSON.stringify(tr)) as Travel;
    finish(world, old, 0.05);
    expect(world.state.bird.x).toBeCloseTo(goal.x, 6);
    expect(world.state.bird.y).toBeCloseTo(goal.y, 6);
  });
});
