/**
 * A bowl is solid for the hind part of the body too (23 December 2026, §278). The bird stands across its
 * perch, turned towards the viewer; its hip reaches behind the feet. Turned round with its back to a
 * bowl at the end of the perch it went into the steel by up to 15 DIP (§275). Now the hip meets the
 * bowl: the world stops the body there or pushes it. Nothing here says where the bird stands or which way it turns.
 *
 * `DRAWN` is not the core's shape but the outline of the drawn skin, measured on 37 recorded postures at 25 turns of the body
 * (.cache/gnf4/kapolc.ts): how far the feet have to be from the bowl's rim, DIP at body length 205, for
 * no point of the body to lie in the bowl, for each turn of the body (0: its back to the bowl in profile).
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBody } from '../../src/core/types';
import { chooseTurn, headingGoal } from '../../src/core/world/bodyYaw';
import { beginTravel, planFlight } from '../../src/core/world/travel';
import type { BirdPlace, Leg, Travel } from '../../src/core/world/types';
import type { World } from '../../src/core/world/world';

const DRAWN: [number, number][] = [
  [0.12, 96.7], [0.2, 93], [0.3, 82.8], [0.34, 76.9], [0.4, 68.9], [0.5, 58.5], [0.6, 53.2], [0.65, 50.9], [0.7, 48.2], [0.77, 45.5], [0.84, 41.8], [0.9, 40.1], [1, 36.1], [1.04, 34.7], [1.14, 32.5], [1.2, 31], [1.3, 28.6], [1.4, 26.8],
  [1.5, 26.1], [1.57, 26.3], [1.75, 26.3], [1.94, 25.7], [2.14, 24.4], [2.3, 23.4], [2.49, 21.5], [2.64, 19.2], [2.84, 17.6], [3.02, 14.9],
];
const LEN = 205;
const PERCH = 'stand-perch';
/** The bird's own limit (K1), m/s². */
const LIMIT = 10.08;
const H = 0.05;
const BOWLS = [['food', 'rim-food', -1], ['water', 'rim-water', 1]] as const;

type Brain = { reset(e: unknown[]): void; applyMeta(): void; hooks: never; st: { travel: Travel | null; cur: { id: string; phase: string } }; goTo(t: unknown): void };
type Inner = { world: World; brain: Brain };
const inner = (sim: Simulation): Inner => sim as unknown as Inner;
const place = (sim: Simulation): BirdPlace => inner(sim).world.state.bird;

function make(seed = 51, len = LEN): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: len });
  sim.advanceSim(8.5 * 3600, { coarse: true });
  return sim;
}
/** Stands the bird `gap` DIP (at body length 205) from the rim of the bowl on `side`, facing `facing`. */
function stand(sim: Simulation, side: -1 | 1, gap: number, facing: 1 | -1): void {
  const { world, brain } = inner(sim);
  const rim = world.surface(side < 0 ? 'rim-food' : 'rim-water')!;
  const edge = side < 0 ? rim.x1 : rim.x0;
  world.placeBird(PERCH, world.uAt(PERCH, edge - (side * gap * world.lengthDip) / LEN), facing);
  brain.reset([]);
  brain.applyMeta();
}
/** How far the drawn body is inside either bowl, DIP at body length 205 (0: in none). */
function inBowl(world: World): number {
  const b = world.state.bird;
  if (b.mode !== 'perched') return 0;
  const k = LEN / world.lengthDip;
  const h = b.heading ?? headingGoal(b.mode, b.facing, false);
  let deep = 0;
  for (const [, id, side] of BOWLS) {
    if (b.surfaceId === id) continue;
    const rim = world.surface(id)!;
    const gap = (side < 0 ? b.x - rim.x1 : rim.x0 - b.x) * k;
    const a = Math.min(3.02, Math.max(0.12, side < 0 ? h : Math.PI - h));
    let i = 0;
    while (i + 2 < DRAWN.length && DRAWN[i + 1]![0] < a) i++;
    const [p, q] = [DRAWN[i]!, DRAWN[i + 1]!];
    deep = Math.max(deep, p[1] + ((q[1] - p[1]) * (a - p[0])) / (q[0] - p[0]) - gap);
  }
  return deep;
}
interface Seen { deep: number; grew: number; accel: number; moved: number }
/** Lives on in single 50 ms steps; the deepest the body lay in a bowl, how much deeper it came in a step, its largest change of velocity. */
function live(sim: Simulation, seconds: number, each: () => boolean | void = () => undefined): Seen {
  const { world } = inner(sim);
  const middle = (): { x: number; y: number } => ({ x: world.state.bird.x, y: world.state.bird.y - (world.state.bird.surfaceId === null ? 0 : world.centreHeight) });
  let p = middle();
  const from = p.x;
  let v = { x: 0, y: 0 };
  let last = inBowl(world);
  const seen: Seen = { deep: last, grew: 0, accel: 0, moved: 0 };
  for (let i = 0; i < seconds / H; i++) {
    sim.advanceSim(H);
    const q = middle();
    const u = { x: (q.x - p.x) / world.dipPerM / H, y: (q.y - p.y) / world.dipPerM / H };
    if (i > 0) seen.accel = Math.max(seen.accel, Math.hypot(u.x - v.x, u.y - v.y) / H);
    const d = inBowl(world);
    seen.deep = Math.max(seen.deep, d);
    seen.grew = Math.max(seen.grew, d - last);
    last = d;
    p = q;
    v = u;
    seen.moved = q.x - from;
    if (each() === true) break;
  }
  return seen;
}
const facingNow = (sim: Simulation): number => place(sim).facing;
/** The body has come round to where it is turning to. */
const round = (sim: Simulation): boolean => {
  const b = place(sim);
  return Math.abs((b.heading ?? 0) - headingGoal(b.mode, b.turnTo ?? b.facing, b.toBowl ?? false)) < 0.06;
};

describe('the hip meets the bowl', () => {
  for (const [name, , side] of BOWLS) {
    for (const len of [205, 140]) {
      for (const gap of [45.1, 34.9, 28]) {
        it(`${name} bowl, body ${len}, feet ${gap} from the rim: turning its back to the bowl it comes round, and no part of it goes into the steel`, () => {
          const sim = make(51, len);
          stand(sim, side, gap, side);
          expect(inBowl(inner(sim).world)).toBeLessThanOrEqual(0);
          chooseTurn(place(sim), -side as 1 | -1);
          const s = live(sim, 3, () => round(sim) && facingNow(sim) === -side);
          console.log(`MEASURED turn ${name} ${len} from ${gap}: deepest ${s.deep.toFixed(2)}, pushed ${s.moved.toFixed(1)} DIP, largest ${s.accel.toFixed(2)} m/s²`);
          expect(s.deep).toBeLessThanOrEqual(0);
          expect(s.accel).toBeLessThan(LIMIT);
          expect(facingNow(sim)).toBe(-side);
          expect(round(sim)).toBe(true);
        }, 60_000);
      }
    }

    it(`${name} bowl: a turn away from a bowl that is not in its way is the turn it always was`, () => {
      const sim = make();
      stand(sim, side, 120, side);
      const x = place(sim).x;
      chooseTurn(place(sim), -side as 1 | -1);
      live(sim, 2, () => {
        expect(place(sim).x === x || inner(sim).brain.st.travel !== null).toBe(true);
        return round(sim) && facingNow(sim) === -side;
      });
      expect(facingNow(sim)).toBe(-side);
    }, 60_000);

    it(`${name} bowl: sidling backwards towards it the bird is stopped by it, and its next way begins`, () => {
      const sim = make();
      stand(sim, side, 62, -side as 1 | -1);
      sim.setStrict(false);
      const { world, brain } = inner(sim);
      const u = world.uAt(PERCH, place(sim).x + side * 30);
      const legs: Leg[] = [{ kind: 'sidestep', sb: PERCH, ub: u }];
      brain.st.travel = beginTravel(world, legs, 0, brain.hooks);
      const s = live(sim, 5, () => brain.st.travel === null);
      expect(s.deep).toBeLessThanOrEqual(0);
      expect(s.accel).toBeLessThan(LIMIT);
      expect(brain.st.travel).toBeNull();
      const at = place(sim).x;
      brain.st.travel = beginTravel(world, [{ kind: 'sidestep', sb: PERCH, ub: world.uAt(PERCH, at - side * 60) }], 0, brain.hooks);
      const t = live(sim, 3, () => brain.st.travel === null);
      expect(t.moved * -side).toBeGreaterThan(20);
      expect(t.deep).toBeLessThanOrEqual(0);
    }, 60_000);

    for (const gap of [5, 20, 34.9, 45.1, 52, 70]) {
      it(`${name} bowl: a flight over it that comes down ${gap} from its rim, its back to it, comes to stand clear of it`, () => {
        const sim = make();
        const { world, brain } = inner(sim);
        const rim = world.surface(side < 0 ? 'rim-food' : 'rim-water')!;
        const edge = side < 0 ? rim.x1 : rim.x0;
        world.placeBird('ground', world.uAt('ground', edge + side * 500), -side as 1 | -1);
        brain.reset([]);
        brain.applyMeta();
        brain.st.travel = beginTravel(world, planFlight({ surfaceId: PERCH, u: world.uAt(PERCH, edge - side * gap) }), 0, brain.hooks);
        let stood = 0;
        const s = live(sim, 8, () => {
          if (place(sim).surfaceId === PERCH) stood += 1;
          return stood > 40;
        });
        console.log(`MEASURED flight ${name} to ${gap}: deepest ${s.deep.toFixed(2)}, largest ${s.accel.toFixed(2)} m/s²`);
        expect(stood).toBeGreaterThan(0);
        expect(s.deep).toBeLessThanOrEqual(0);
        expect(s.accel).toBeLessThan(LIMIT);
      }, 60_000);
    }

    it(`${name} bowl: a bird that is in it already (an older save) is pushed out, never deeper, and stays out`, () => {
      const sim = make();
      stand(sim, side, 34.9, -side as 1 | -1);
      const from = inBowl(inner(sim).world);
      expect(from).toBeGreaterThan(10);
      const s = live(sim, 1);
      console.log(`MEASURED in it ${name}: ${from.toFixed(1)} DIP deep at first, largest ${s.accel.toFixed(2)} m/s²`);
      expect(s.grew).toBeLessThanOrEqual(1e-6);
      expect(s.accel).toBeLessThan(LIMIT);
      expect(inBowl(inner(sim).world)).toBeLessThanOrEqual(0);
    }, 60_000);

    it(`${name} bowl: with another bird close in front of it there is no room to be pushed to: the turn stops at the steel, and goes on when the other has gone`, () => {
      const sim = make();
      stand(sim, side, 34.9, side);
      const { world } = inner(sim);
      const b = place(sim);
      // Its box begins where this body's ends once it is turned.
      const near = b.x - side * 0.26 * LEN;
      const other: OutsideBody = { id: 'neighbour', x: side < 0 ? near : near - 90, y: b.y - 150, width: 90, height: 190 };
      sim.command({ type: 'outside', room: 'main', bodies: [other], perches: [], bowls: [] });
      chooseTurn(b, -side as 1 | -1);
      const s = live(sim, 2);
      expect(s.deep).toBeLessThanOrEqual(0);
      expect(world.bodyBlocked(b.x, b.y, b.mode, b.surfaceId)).toBe(false);
      sim.command({ type: 'outside', room: 'main', bodies: [], perches: [], bowls: [] });
      chooseTurn(place(sim), -side as 1 | -1);
      const t = live(sim, 3, () => round(sim) && facingNow(sim) === -side);
      expect(t.deep).toBeLessThanOrEqual(0);
      expect(facingNow(sim)).toBe(-side);
    }, 60_000);

    it(`${name} bowl: from where the steel stopped it the bird turns to the bowl and has it under its beak`, () => {
      const sim = make();
      stand(sim, side, 34.9, -side as 1 | -1);
      live(sim, 1);
      const { world, brain } = inner(sim);
      const spot = world.spot(side < 0 ? 'eat' : 'drink');
      brain.goTo(spot);
      live(sim, 6, () => brain.st.travel === null);
      expect(facingNow(sim)).toBe(side);
      expect(world.beakPoint(side < 0 ? 'food' : 'water', 'look')).not.toBeNull();
    }, 60_000);
  }
});
