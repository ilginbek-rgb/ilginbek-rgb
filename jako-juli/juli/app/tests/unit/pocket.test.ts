/**
 * Written down on 29 December 2026 before the correction, from four long runs that never ended: a bird on
 * the floor beside a neighbour that does not move, in the room left between the water bowl and the
 * neighbour's tail, wanted to its perch, to the food, to the water, and stood there for a day. From a few
 * steps aside the air was open; the steps aside were looked for in 48ths of the floor (40 DIP), and the
 * room was narrower than that. Whether there is a way is a matter of the room, not of how wide the floor is.
 */
import { describe, expect, it } from 'vitest';
import type { OutsideBody } from '../../src/core/types';
import { Simulation } from '../../src/core/sim/simulation';

const EPOCH = Date.UTC(2026, 11, 1);
/** The neighbour as its file gave it on the desktop on 9 December (tests/unit/neighbourParts.test.ts). */
const NEIGHBOUR: OutsideBody[] = [
  { id: 'neighbour', x: 1335, y: 796, width: 204, height: 236, solid: false },
  { id: 'neighbour-body-0', x: 1400, y: 860, width: 100, height: 110, part: true },
  { id: 'neighbour-head-1', x: 1470, y: 810, width: 45, height: 55, part: true },
  { id: 'neighbour-tail-2', x: 1370, y: 950, width: 50, height: 60, part: true },
  { id: 'neighbour-foot-3', x: 1430, y: 930, width: 25, height: 30, part: true },
  { id: 'neighbour-foot-4', x: 1455, y: 930, width: 25, height: 30, part: true },
];
type Goal = { surfaceId: string; u: number; exact?: boolean };
type Leg = { kind: string; sb: string; ub: number };
type Inner = {
  wayAround(goal: Goal): { goal: Goal; legs: Leg[] } | null;
  world: {
    centreHeight: number;
    state: { bird: { x: number; y: number; surfaceId: string | null; u: number; mode: string; facing: number } };
    uAt(id: string, x: number): number;
    point(id: string, u: number): { x: number; y: number };
    standFree(x: number, y: number, mode: string, id: string): boolean;
    walkClear(x0: number, y0: number, x1: number, y1: number, id: string): boolean;
    flightClear(x: number, y: number, to: Goal): boolean;
  };
};

const inPocket = (tailX: number): Inner => {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0, name: 'Deneme' });
  const bodies = NEIGHBOUR.map((b) => ({ ...b, x: b.x + tailX - 1370 }));
  expect(sim.command({ type: 'outside', room: 'main', bodies, perches: [] }).ok).toBe(true);
  return (sim as unknown as { brain: Inner }).brain;
};

describe('a narrow room on a wide floor', () => {
  it('wherever a way out exists a few steps aside, it is found', () => {
    let places = 0;
    let asked = 0;
    for (const tailX of [1366, 1370, 1376, 1384, 1395]) {
      const brain = inPocket(tailX);
      const { world } = brain;
      const bird = world.state.bird;
      const floor = world.point('ground', 0.5).y;
      const ch = world.centreHeight;
      for (const facing of [-1, 1]) {
        bird.facing = facing;
        const free: number[] = [];
        for (let x = 1230; x < tailX; x++) if (world.standFree(x, floor, 'ground', 'ground')) free.push(x);
        for (const goal of [{ surfaceId: 'stand-perch', u: 0.3, exact: true }, { surfaceId: 'stand-perch', u: 0.8 }, { surfaceId: 'rim-water', u: 0.5 }, { surfaceId: 'rim-food', u: 0.5 }]) {
          const open = free.filter((x) => world.flightClear(x, floor - ch, goal));
          for (let i = 0; i < free.length; i += 3) {
            const x = free[i] as number;
            Object.assign(bird, { x, y: floor, surfaceId: 'ground', u: world.uAt('ground', x), mode: 'ground' });
            const reach = open.filter((to) => world.walkClear(x, floor, to, floor, 'ground'));
            places++;
            // Four DIP side by side: a room narrower than the smallest move of the body (2.8 DIP) is no room.
            if (!reach.some((to) => reach.includes(to + 1) && reach.includes(to + 2) && reach.includes(to + 3))) continue;
            asked++;
            const way = brain.wayAround(goal);
            expect(way, `tail ${tailX}, facing ${facing}, from ${x} to ${goal.surfaceId} ${goal.u}`).not.toBeNull();
            const first = way?.legs[0];
            if (first?.kind === 'walk') {
              const to = world.point('ground', first.ub).x;
              expect(world.standFree(to, floor, 'ground', 'ground')).toBe(true);
              expect(world.walkClear(x, floor, to, floor, 'ground')).toBe(true);
            }
          }
        }
      }
    }
    expect(places).toBeGreaterThan(100);
    expect(asked).toBeGreaterThan(100);
  });
});
