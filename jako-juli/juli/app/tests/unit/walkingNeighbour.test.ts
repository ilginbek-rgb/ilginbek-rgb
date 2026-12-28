import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { BehaviourState } from '../../src/core/behaviour/types';
import type { OutsideBody, OutsidePerch } from '../../src/core/types';
import { advanceTravel, beginTravel, flightVelocity, legRemaining, planFlight, travelPhaseEnd } from '../../src/core/world/travel';
import type { Travel, WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';
import { HABITAT_READ_MS } from '../../src/main/logic/habitat';

/*
 * The other bird is looked for every quarter of a second. Between two looks it walked; until 23 Dec 2026
 * its body stood at the new place at once, and a bird in flight beside it lost all its speed in one step.
 */
const LEN = 205;
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const W = 150;
const TALL = 230;
/** The band of the long runs (K1), m/s². */
const BAND = 10.08;
const at = (x: number): OutsideBody[] => [{ id: 'neighbour', x, y: BRANCH.y0 + 10 - TALL, width: W, height: TALL }];

function newSim(): Simulation {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return sim;
}
const worldOf = (sim: Simulation): World => (sim as unknown as { world: World }).world;

describe('the body of a neighbour between two looks', () => {
  it('comes to where it is seen now in the time between two looks, and stands there', () => {
    const w = worldOf(newSim());
    w.setOutside(at(1400), [BRANCH]);
    w.moveOutside(at(1450), [BRANCH], [], 0.25);
    const xs = [w.outside.bodies[0]?.x];
    for (let i = 0; i < 12; i++) {
      w.advanceOutside(0.05);
      xs.push(w.outside.bodies[0]?.x);
    }
    [1400, 1410, 1420, 1430, 1440].forEach((x, i) => expect(xs[i]).toBeCloseTo(x, 6));
    for (const x of xs.slice(5)) expect(x).toBe(1450);
  });

  it('is looked for ahead where its walk takes it, and what is there now is as it was', () => {
    const w = worldOf(newSim());
    w.setOutside(at(1400), [BRANCH]);
    w.moveOutside(at(1450), [BRANCH], [], 0.25);
    const solidAt = (x: number): boolean => w.bodyBlocked(x, 850, 'flying', null);
    const before = [1300, 1600, 1680].map(solidAt);
    expect(w.whenIn(0.5, () => w.outside.bodies[0]?.x)).toBeCloseTo(1500, 6);
    expect(w.whenIn(1, () => solidAt(1680))).toBe(true);
    expect(before).toEqual([1300, 1600, 1680].map(solidAt));
    expect(before[2]).toBe(false);
    expect(w.outside.bodies[0]?.x).toBe(1400);
  });

  it('one not seen before, and everything told by setOutside, is there at once', () => {
    const w = worldOf(newSim());
    w.moveOutside(at(1400), [BRANCH], [], 0.25);
    expect(w.outside.bodies[0]?.x).toBe(1400);
    w.setOutside(at(1500), [BRANCH]);
    expect(w.outside.bodies[0]?.x).toBe(1500);
    expect(w.whenIn(1, () => w.outside.bodies[0]?.x)).toBe(1500);
  });

  it('the glide lasts as long as the looks of the app are apart', () => {
    expect(P('world.outsideGlideS') * 1000).toBe(HABITAT_READ_MS);
  });
});

/** Flights to and from the branch the neighbour walks on (as in the long runs); how many change their velocity faster than the band. */
function flights(count: number, glide: boolean): { over: number; landed: number; worst: number } {
  const base = structuredClone(newSim().getState().world) as WorldState;
  const rng = new Rng(4242);
  let over = 0;
  let landed = 0;
  let worst = 0;
  for (let n = 0; n < count; n++) {
    const w = new World(structuredClone(base), LEN);
    let jx = rng.uniform(BRANCH.x0, BRANCH.x1 - W);
    let target = jx;
    let speed = 0;
    let still = rng.uniform(0, 2.5);
    w.setOutside(at(jx), [BRANCH]);
    const b = w.state.bird;
    const outward = rng.next() < 0.7;
    if (!outward) {
      w.placeBird('out:branch', rng.next(), 1);
      if (w.bodyBlocked(b.x, b.y, 'perched', 'out:branch')) continue;
    }
    const to = outward ? w.freeTarget({ surfaceId: 'out:branch', u: rng.next() }) : { surfaceId: rng.next() < 0.5 ? 'ground' : 'perch', u: rng.next() };
    if (!to || !w.surface(to.surfaceId)) continue;
    const hooks = { rng: new Rng(n + 1), onLeg: () => undefined, onLanded: () => undefined };
    const tr = beginTravel(w, planFlight(to), 0, hooks);
    if (tr === null) continue;
    const mid = (): { x: number; y: number } => ({ x: b.x, y: b.mode === 'flying' ? b.y : b.y - w.centreHeight });
    const phase = Math.floor(rng.next() * 5);
    let p = mid();
    let v = { x: 0, y: 0 };
    let max = 0;
    for (let i = 0; i < 400; i++) {
      if ((i + phase) % 5 === 0) {
        if (jx === target) {
          still -= 0.25;
          if (still <= 0) {
            target = Math.max(BRANCH.x0, Math.min(BRANCH.x1 - W, jx + rng.uniform(40, 300) * (rng.next() < 0.5 ? -1 : 1)));
            speed = Math.abs(target - jx) / rng.uniform(1, 3);
            still = rng.uniform(0, 2.5);
          }
        } else {
          // It does not walk into the bird.
          const nx = jx + Math.sign(target - jx) * Math.min(Math.abs(target - jx), speed * 0.25);
          const now = w.outside.bodies;
          const was = w.bodyBlocked(b.x, b.y, b.mode, b.surfaceId);
          const probe = new World(structuredClone(w.state), LEN);
          probe.setOutside(at(nx), [BRANCH]);
          if (probe.bodyBlocked(b.x, b.y, b.mode, b.surfaceId) && !was) target = jx;
          else jx = nx;
          expect(w.outside.bodies).toBe(now);
        }
        if (glide) w.moveOutside(at(jx), [BRANCH], [], 0.25);
        else w.setOutside(at(jx), [BRANCH]);
      }
      w.advanceOutside(0.05);
      let left = 0.05;
      let done = false;
      while (left > 1e-9 && !done) {
        const h = Math.min(left, Math.max(1e-6, legRemaining(tr)));
        advanceTravel(w, tr, h, { flightStore: 1 });
        left -= h;
        if (legRemaining(tr) <= 1e-9) done = travelPhaseEnd(w, tr, hooks);
      }
      const q = mid();
      const nv = { x: (q.x - p.x) / 0.05 / w.dipPerM, y: (q.y - p.y) / 0.05 / w.dipPerM };
      max = Math.max(max, Math.hypot(nv.x - v.x, nv.y - v.y) / 0.05);
      p = q;
      v = nv;
      if (done) landed++;
      if (done || tr.sinking === true || ((tr.heldS ?? 0) > 0 && b.mode === 'flying')) break;
    }
    if (max > BAND) over++;
    worst = Math.max(worst, max);
  }
  return { over, landed, worst };
}

describe('flights beside a neighbour that walks', () => {
  it('lose their speed no faster than the band allows but for one in a thousand at most; beside one that jumps, some fifteen in a thousand did', { timeout: 120_000 }, () => {
    const walks = flights(3000, true);
    const jumps = flights(3000, false);
    console.log(`MEASURED 3000 flights: beside one that walks over ${walks.over}, worst ${walks.worst.toFixed(2)}, landed ${walks.landed}; that jumps over ${jumps.over}, worst ${jumps.worst.toFixed(2)}, landed ${jumps.landed}`);
    expect(walks.over).toBeLessThanOrEqual(3);
    expect(walks.landed).toBeGreaterThan(0.9 * jumps.landed);
  });
});

describe('what the bird was doing ends in the air', () => {
  it('and the way it takes next goes on from the velocity its body has', () => {
    const sim = newSim();
    const brain = (sim as unknown as { brain: { st: BehaviourState; goTo(t: { surfaceId: string; u: number }): void; startBehaviour(id: string, flag: number): void; balk(): void } }).brain;
    const w = worldOf(sim);
    let seen = 0;
    for (const how of ['next', 'balk'] as const) {
      for (const u of [0.1, 0.5, 0.9]) {
        w.placeBird('perch', 0.5, 1);
        brain.st.travel = null;
        brain.goTo({ surfaceId: 'ground', u });
        for (let i = 0; i < 60 && !((brain.st.travel as Travel | null)?.phase === 'cruise' && w.state.bird.mode === 'flying'); i++) sim.advanceSim(0.05);
        const tr = brain.st.travel as Travel | null;
        if (tr?.phase !== 'cruise' || w.state.bird.mode !== 'flying') continue;
        const v = flightVelocity(w, tr);
        if (Math.hypot(v.x, v.y) < 0.3) continue;
        if (how === 'balk') brain.balk();
        brain.startBehaviour('explore', 0);
        const next = brain.st.travel as Travel | null;
        expect(next).not.toBeNull();
        expect(next).not.toBe(tr);
        const n = flightVelocity(w, next);
        // What is left is the direction of the way's first piece of its net: 0.005 m/s at most seen, a hundredth of the band.
        expect(Math.hypot(n.x - v.x, n.y - v.y)).toBeLessThan(0.01);
        seen++;
      }
    }
    console.log(`MEASURED ways taken over in the air: ${seen}`);
    expect(seen).toBeGreaterThanOrEqual(3);
  });
});

/*
 * K1, seed 6 (23 Dec 2026): coming down beside the neighbour, which had just begun to walk, the bird braked for
 * 0.1 s and lost no speed: only the way's time ran slower, and the way itself gained speed there. Then it stood
 * still in one step at the neighbour's body.
 */
describe('the brake before something in the way', () => {
  it('takes its speed off the body wherever on the way it begins, also where the way gains speed, and no faster than the wings can', () => {
    const base = structuredClone(newSim().getState().world) as WorldState;
    const H = 0.05;
    const brake = P('move.flightMps') / P('flight.brakeS');
    let gaining = 0;
    let begun = 0;
    // The least speed lost in a step, m/s²: in whole steps, and in those cut in two where a phase of the flight ends.
    let whole = Number.POSITIVE_INFINITY;
    let cut = Number.POSITIVE_INFINITY;
    for (let from = 0; ; from++) {
      const w = new World(structuredClone(base), LEN);
      w.setOutside(at(1443.85), [BRANCH]);
      const b = w.state.bird;
      const hooks = { rng: new Rng(1), onLeg: () => undefined, onLanded: () => undefined };
      const tr = beginTravel(w, planFlight({ surfaceId: 'out:branch', u: 0.9 }), 0, hooks) as Travel;
      const step = (): { v: { x: number; y: number }; over: boolean; parts: number } => {
        const x = b.x;
        const y = b.mode === 'flying' ? b.y : b.y - w.centreHeight;
        let left = H;
        let over = false;
        let parts = 0;
        while (left > 1e-9 && !over) {
          const h = Math.min(left, Math.max(1e-6, legRemaining(tr)));
          advanceTravel(w, tr, h, { flightStore: 1 });
          left -= h;
          parts++;
          if (legRemaining(tr) <= 1e-9) over = travelPhaseEnd(w, tr, hooks);
        }
        return { v: { x: (b.x - x) / H / w.dipPerM, y: ((b.mode === 'flying' ? b.y : b.y - w.centreHeight) - y) / H / w.dipPerM }, over, parts };
      };
      let v = { x: 0, y: 0 };
      let over = false;
      for (let i = 0, air = 0; !over && air <= from; i++) {
        ({ v, over } = step());
        if (b.mode === 'flying') air++;
      }
      if (over || b.mode !== 'flying' || tr.phase === 'touchdown') break;
      // The speed its way would give it, not braking.
      const free = Math.hypot(flightVelocity(w, tr).x, flightVelocity(w, tr).y);
      if (free > Math.hypot(v.x, v.y) + 0.05) gaining++;
      begun++;
      tr.stopping = true;
      for (let i = 0; i < 12 && Math.hypot(v.x, v.y) > 0; i++) {
        const was = v;
        const now = step();
        v = now.v;
        const lost = Math.hypot(was.x, was.y) - Math.hypot(v.x, v.y);
        if (Math.hypot(v.x, v.y) > 0.01) {
          if (now.parts === 1) whole = Math.min(whole, lost / H);
          else cut = Math.min(cut, lost / H);
        }
        expect(Math.hypot(v.x - was.x, v.y - was.y) / H).toBeLessThan(BAND);
      }
      expect(Math.hypot(v.x, v.y)).toBe(0);
    }
    expect(begun).toBeGreaterThan(15);
    expect(gaining).toBeGreaterThan(3);
    expect(whole).toBeGreaterThan(0.9 * brake);
    expect(cut).toBeGreaterThan(0.5 * brake);
    console.log(`MEASURED brake begun at ${begun} moments, ${gaining} where the way gains speed; least braking ${whole.toFixed(2)} m/s² in whole steps, ${cut.toFixed(2)} in cut ones`);
  });
});
