/**
 * §190 (22 Dec 2026): what the eyes see open to the place circuit (world/sight.ts fieldReach) counts the
 * places on the surface the bird stands on that it walks to, along that surface from its feet up to the
 * first body, as well as those it flies to. Before, by air only: a bird breast to breast with another
 * one, its wings not free (world.wingsClear), saw no field open at all, and on its way it stood there for
 * hours (notes §17k: seed 51, 8 838 s). Here: such a bird sees places open on foot, only on its own
 * surface and only on the side away from the other body; and a place seen open on foot is one it really
 * walks to (brain.ts goTo, as onTheWay sends it), its body never inside the other one on the way.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsidePerch } from '../../src/core/types';
import { fieldReach, lookAround, openSpots, reachSpots, walkOpen } from '../../src/core/world/sight';
import type { Travel } from '../../src/core/world/types';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const W = 150;
const H = 230;

type Spot = { surfaceId: string; u: number };
interface Inner {
  world: Parameters<typeof lookAround>[0] & {
    state: { bird: { x: number; y: number; mode: string; facing: 1 | -1; surfaceId: string | null } };
    placeBird(id: string, u: number, facing?: 1 | -1): void;
    point(id: string, u: number): { x: number; y: number };
    wingsClear(x: number, feetY: number): boolean;
    bodyBlocked(x: number, y: number, mode: string, on: string | null): boolean;
  };
  brain: { st: { travel: Travel | null }; goTo(t: Spot): void; startBehaviour(id: string, flag: number): void; decision: { due: (...a: unknown[]) => boolean } };
}

/** A bird on the outside branch at `u` with the other bird's body against it on the side it faces. */
function scene(seed: number, u: number, side: 1 | -1): { sim: Simulation; inner: Inner } {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  sim.command({ type: 'outside', room: 'main', bodies: [], perches: [BRANCH] } as never);
  const inner = sim as unknown as Inner;
  const world = inner.world;
  world.placeBird('out:branch', u, side);
  const b = world.state.bird;
  // The body as near as it can be without being in this one: from far off, step by step towards it.
  const box = (x: number) => [{ id: 'neighbour', x, y: BRANCH.y0 + 10 - H, width: W, height: H }];
  let jx = side > 0 ? b.x + 3 * LEN : b.x - 3 * LEN - W;
  for (;;) {
    const nx = jx - side;
    sim.command({ type: 'outside', room: 'main', bodies: box(nx), perches: [BRANCH] } as never);
    if (world.bodyBlocked(b.x, b.y, b.mode, b.surfaceId)) break;
    jx = nx;
  }
  sim.command({ type: 'outside', room: 'main', bodies: box(jx), perches: [BRANCH] } as never);
  return { sim, inner };
}

describe('places seen open on foot (§190)', () => {
  it('breast to breast with another bird: no place open by air, places open on foot on its own surface on the far side only', () => {
    for (const [u, side] of [[0.5, 1], [0.6, -1], [0.45, 1]] as const) {
      const { inner } = scene(51, u, side);
      const world = inner.world;
      const b = world.state.bird;
      expect(world.bodyBlocked(b.x, b.y, b.mode, b.surfaceId)).toBe(false);
      expect(world.wingsClear(b.x, b.y)).toBe(false);
      const sight = lookAround(world);
      let byAir = 0;
      let onFoot = 0;
      for (const spots of sight.spots as Spot[][]) {
        byAir += openSpots(world, spots ?? []).length;
        for (const s of reachSpots(world, spots ?? [])) {
          onFoot += 1;
          expect(s.surfaceId).toBe(b.surfaceId);
          expect(walkOpen(world, s)).toBe(true);
          expect(Math.sign(world.point(s.surfaceId, s.u).x - b.x)).toBe(-side);
        }
      }
      expect(byAir).toBe(0);
      expect(onFoot).toBeGreaterThan(0);
      expect(Array.from(fieldReach(world, sight)).some((v) => v > 0)).toBe(true);
      expect(Array.from(fieldReach(world, sight, undefined, false)).every((v) => v === 0)).toBe(true);
    }
  });

  it('a place seen open on foot is one the bird walks to, never inside the other body on the way', () => {
    let walked = 0;
    for (const [seed, u, side] of [[51, 0.5, 1], [2, 0.6, -1], [3, 0.45, 1]] as const) {
      const { sim, inner } = scene(seed, u, side);
      const world = inner.world;
      // What is asked here is the walk, not what the bird would rather do meanwhile: the decision circuit
      // is not asked again during it (a stub of the test; with it, a new channel took over halfway). A
      // startle is a reflex, not a choice (seed 2: the other body put next to it all at once): the bird is
      // let finish it, and then sets off again to the farthest place it sees open from where it is then.
      inner.brain.decision.due = () => false;
      let arrived = false;
      for (let attempt = 0; attempt < 3 && !arrived; attempt++) {
        for (let t = 0; t < 30 && (inner.brain as unknown as { st: { cur: { id: string } } }).st.cur.id === 'startle'; t += 0.05) sim.advanceSim(0.05);
        const sight = lookAround(world);
        const open = (sight.spots as Spot[][]).flatMap((s) => reachSpots(world, s ?? []));
        expect(open.length).toBeGreaterThan(0);
        const x0 = world.state.bird.x;
        const far = open.reduce((a, s) => (Math.abs(world.point(s.surfaceId, s.u).x - x0) > Math.abs(world.point(a.surfaceId, a.u).x - x0) ? s : a));
        const to = world.point(far.surfaceId, far.u);
        inner.brain.startBehaviour('explore', 0);
        inner.brain.goTo(far);
        const tr = inner.brain.st.travel;
        expect(tr).not.toBeNull();
        expect((tr as Travel).legs.every((l) => l.kind !== 'fly' && l.kind !== 'hop')).toBe(true);
        let t = 0;
        while (inner.brain.st.travel === tr && t < 60) {
          sim.advanceSim(0.05);
          t += 0.05;
          const b = world.state.bird;
          expect(world.bodyBlocked(b.x, b.y, b.mode, b.surfaceId)).toBe(false);
        }
        const b = world.state.bird;
        expect(inner.brain.st.travel).not.toBe(tr);
        expect(b.surfaceId).toBe('out:branch');
        if (Math.abs(b.x - to.x) < 3) arrived = true;
        else expect((inner.brain as unknown as { st: { cur: { id: string } } }).st.cur.id).toBe('startle');
      }
      expect(arrived).toBe(true);
      walked += 1;
    }
    expect(walked).toBe(3);
  });
});
