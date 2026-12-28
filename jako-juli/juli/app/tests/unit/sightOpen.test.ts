/**
 * Which ways lie open to the bird: the optics the escape race is given at the moment of a startle
 * (src/core/world/sight.ts flightFrom, openSpots, fieldReach; spec amendment A10). For each place
 * field, the share of the places to stand seen there to which a flight from where the bird is can
 * get past everything solid in between (world.flightClear, the room's own test for every flight).
 * Optics, not a choice: nothing here says where the bird goes.
 *
 * The geometry: the default room of a new bird, a full-height wall of a body 20 DIP wide at
 * x 1600 (as the wall of escapeFlight.test's held flight). Measured once with
 * out/scratch/esc/wallProbe2.ts: from the bird's perch, its floor and points in between, the floor
 * at x 1425-1500 is reached, the floor at x 1725-1825 (behind the wall) is not.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import { PLACE_FIELDS, fieldReach, flightFrom, lookAround, openSpots } from '../../src/core/world/sight';
import type { Sight, Spot } from '../../src/core/world/sight';
import { SURFACE } from '../../src/core/world/types';
import type { WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const L = 205;
const WALL = { id: 'wall', x: 1600, y: 0, width: 20, height: 1032 };

/** The default room of a new bird (seed 51), the bird on its perch at 0.5. */
function room(): World {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: L });
  const world = new World(structuredClone(sim.getState().world) as WorldState, L);
  world.placeBird(SURFACE.perch, 0.5);
  return world;
}

/** The place on the floor at room x. */
function floorAt(world: World, x: number): Spot {
  const g = world.surface(SURFACE.ground);
  if (!g) throw new Error('no floor');
  return { surfaceId: SURFACE.ground, u: (x - g.x0) / (g.x1 - g.x0) };
}

/** A sight that sees exactly these places to stand per field (the first fields), and nothing else. */
function sightOf(fields: Spot[][]): Sight {
  const spots: Spot[][] = Array.from({ length: PLACE_FIELDS }, (_, f) => fields[f] ?? []);
  return { stand: spots.map((s) => (s.length > 0 ? 1 : 0)), bird: new Array<number>(PLACE_FIELDS).fill(0), here: -1, spots };
}

describe('open ways: where a flight starts', () => {
  it('is the middle of the body: the centre height above the feet while the bird stands, the body itself while it is in the air', () => {
    const world = room();
    const bird = world.state.bird;
    expect(flightFrom(world)).toEqual({ x: bird.x, y: bird.y - world.centreHeight });
    world.placeBird(SURFACE.ground, 0.3);
    expect(flightFrom(world)).toEqual({ x: bird.x, y: bird.y - world.centreHeight });
    bird.surfaceId = null;
    bird.mode = 'flying';
    bird.x = 700;
    bird.y = 400;
    expect(flightFrom(world)).toEqual({ x: 700, y: 400 });
  });
});

describe('open ways: the share of each field', () => {
  it('a field in which no place to stand is seen gets 0, and of no places none is open', () => {
    const world = room();
    expect(Array.from(fieldReach(world, sightOf([])))).toEqual(new Array<number>(PLACE_FIELDS).fill(0));
    expect(openSpots(world, [])).toEqual([]);
    const sight = lookAround(world);
    const reach = fieldReach(world, sight);
    expect(reach).toHaveLength(PLACE_FIELDS);
    let empty = 0;
    for (let f = 0; f < PLACE_FIELDS; f++) {
      expect(reach[f], `field ${f}`).toBeGreaterThanOrEqual(0);
      expect(reach[f], `field ${f}`).toBeLessThanOrEqual(1);
      if ((sight.spots[f] ?? []).length > 0) continue;
      empty++;
      expect(reach[f], `field ${f}`).toBe(0);
    }
    // The default room has fields with nothing to stand on (the high level, for one).
    expect(empty).toBeGreaterThan(10);
  });

  it('from a point that is not a place no way is open', () => {
    const world = room();
    const sight = lookAround(world);
    // Seen from the perch, ways are open.
    expect(Math.max(...fieldReach(world, sight))).toBe(1);
    world.state.bird.x = Number.NaN;
    expect(Array.from(fieldReach(world, sight))).toEqual(new Array<number>(PLACE_FIELDS).fill(0));
    expect(openSpots(world, sight.spots.flat())).toEqual([]);
    world.state.bird.x = 1000;
    expect(openSpots(world, sight.spots.flat(), { x: 1000, y: Number.NaN })).toEqual([]);
    expect(Array.from(fieldReach(world, sight, { x: Number.POSITIVE_INFINITY, y: 800 }))).toEqual(new Array<number>(PLACE_FIELDS).fill(0));
  });

  it('a field whose places all lie behind a wall gets 0, one before it 1, one the wall cuts the share before it', () => {
    const world = room();
    world.setOutside([WALL], []);
    const before = [floorAt(world, 1450), floorAt(world, 1500)];
    const behind = [floorAt(world, 1750), floorAt(world, 1800)];
    // Each of them is a place a body fits: behind the wall is not taken by the wall itself.
    for (const s of [...before, ...behind]) {
      const p = world.point(s.surfaceId, s.u);
      expect(world.bodyBlocked(p.x, p.y, 'ground', s.surfaceId), `x ${p.x}`).toBe(false);
    }
    const sight = sightOf([before, behind, [...before, ...behind], [before[0] as Spot, before[1] as Spot, behind[1] as Spot]]);
    // From the perch, from the floor far left of the wall and from the perch's far end: the same.
    for (const [surface, u] of [
      [SURFACE.perch, 0.5],
      [SURFACE.perch, 0.1],
      [SURFACE.ground, floorAt(world, 400).u],
    ] as const) {
      world.placeBird(surface, u);
      const reach = fieldReach(world, sight);
      const at = `bird on ${surface} at ${u.toFixed(3)}`;
      expect(reach[0], at).toBe(1);
      expect(reach[1], at).toBe(0);
      expect(reach[2], at).toBe(0.5);
      expect(reach[3], at).toBe(2 / 3);
      expect(Array.from(reach.slice(4))).toEqual(new Array<number>(PLACE_FIELDS - 4).fill(0));
      // The open places are those before the wall, in the order they were seen.
      expect(openSpots(world, [...behind, ...before])).toEqual(before);
    }
  });

  it('in the room the wall takes the fields behind it from the bird and leaves those far before it as they were', () => {
    const world = room();
    const open = fieldReach(world, lookAround(world));
    world.setOutside([WALL], []);
    const sight = lookAround(world);
    const walled = fieldReach(world, sight);
    let behind = 0;
    let far = 0;
    for (let f = 0; f < PLACE_FIELDS; f++) {
      const xs = (sight.spots[f] ?? []).map((s) => world.point(s.surfaceId, s.u).x);
      if (xs.length === 0) continue;
      if (Math.min(...xs) > WALL.x + WALL.width) {
        behind++;
        expect(open[f], `field ${f} without the wall`).toBeGreaterThan(0);
        expect(walled[f], `field ${f}`).toBe(0);
      } else if (Math.max(...xs) < 1250) {
        far++;
        expect(walled[f], `field ${f}`).toBe(open[f]);
      }
    }
    expect(behind).toBeGreaterThanOrEqual(2);
    expect(far).toBeGreaterThanOrEqual(5);
  });

  it('is a reading: the room and the bird are left as they were, and the same room gives the same shares', () => {
    const world = room();
    world.setOutside([WALL], []);
    const sight = lookAround(world);
    const state = JSON.stringify(world.state);
    const a = fieldReach(world, sight);
    const b = fieldReach(world, sight);
    expect(Array.from(b)).toEqual(Array.from(a));
    expect(JSON.stringify(world.state)).toBe(state);
  });
});
