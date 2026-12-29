/**
 * The shared nest hollow in this bird's world: physics and optics only. The hollow hangs just
 * behind the plane the birds move in; its hole opens into that plane. A body gets in only through
 * the hole (the rim, then down the inner face of the front wall to the floor) and out the same
 * way; inside, the cavity's walls are solid and there is no flying; in the room the nest's wood is
 * behind the body and not in its way. Nothing here checks what the bird chooses or makes it go
 * anywhere: every way below is asked of the room by the test.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBody, OutsidePerch } from '../../src/core/types';
import { lookAround } from '../../src/core/world/sight';
import { advanceTravel, beginTravel, legRemaining, planRoute, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { Target, WorldState } from '../../src/core/world/types';
import { SURFACE } from '../../src/core/world/types';
import { OUTSIDE_PREFIX, World } from '../../src/core/world/world';
import { buildOutside, buildPresence, parseNeighbour, parseNest } from '../../src/main/logic/habitat';
import type { NestInfo } from '../../src/main/logic/habitat';
import { buildRoomLayouts } from '../../src/main/logic/rooms';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const NOW = 1797004919276 + 400;

/**
 * The nest as the Jako project published it on 11 December 2026 at 17:01:59 (the outline of its
 * front wall left out: it is for drawing, not read here). Its floor is 54 px wide.
 */
const LIVE_NEST = JSON.stringify({
  version: 1,
  id: 'shared-hollow-v1',
  session: '0f8f5c2b215846b78ae4ddc8ae39ad21',
  utcMs: 1797004919276,
  body: { x: 4, y: 835, width: 154, height: 187 },
  entrance: { x: 48, y: 889, width: 63, height: 63 },
  floor: { x: 84, y: 1005 },
  entranceShape: { cx: 79.5, cy: 920.5, rx: 31.5, ry: 31.5 },
  interior: { floor: { x0: 55, y0: 1004, x1: 109, y1: 1006 }, clearHeight: 151.3870470842852 },
  perch: { x0: 87, y0: 953, x1: 130, y1: 954, radius: 5.910729328390417 },
  screen: '\\\\.\\DISPLAY2',
  opacity: 0.22,
  scaleFactor: 1,
});

/**
 * A hollow of the size proposed to the Jako project (AGENTS.md section 4, 11 December 2026): a
 * cavity 380 px wide and 410 px high (bird 205 px = 33 cm: about 61 x 66 cm), a hole of 70 px
 * (11 cm) whose lower rim is 250 px (40 cm) above the floor, the roof 160 px above the rim.
 */
const BIG_NEST = JSON.stringify({
  version: 1,
  id: 'shared-hollow-v1',
  session: '0f8f5c2b215846b78ae4ddc8ae39ad21',
  utcMs: 1797004919276,
  body: { x: 4, y: 570, width: 420, height: 452 },
  entrance: { x: 179, y: 680, width: 70, height: 70 },
  floor: { x: 214, y: 1000 },
  interior: { box: { x: 24, y: 590, width: 380, height: 410 }, floor: { x0: 24, y0: 1000, x1: 404, y1: 1000 }, clearHeight: 410 },
  perch: { x0: 262, y0: 790, x1: 322, y1: 791 },
  scaleFactor: 1,
});
const CAVITY = { x: 24, y: 590, width: 380, height: 410 };

/**
 * The shared log the Jako project published at 17:17 on 11 December 2026 (front outline left out):
 * a hollow log 440 x 292 px with a wide opening, a floor 366 px long, 241 px of clear height and a
 * branch across the inside (`interior.bough`, given as `perch` too). That file has no
 * `entranceRim`. The file of 17:30 is the same log with one: the crown of a low sill at the front
 * of the bedding, read from the live file (`LOG_NEST_WITH_RIM`).
 */
const LOG_NEST_1717 = {
  version: 1,
  id: 'shared-hollow-v1',
  session: '04db026f234b41c29ee13806e493dfba',
  utcMs: 1797004919276,
  body: { x: 15, y: 733, width: 440, height: 292 },
  entrance: { x: 53, y: 777, width: 376, height: 228 },
  floor: { x: 243, y: 998 },
  entranceShape: { cx: 241, cy: 891, rx: 188, ry: 114 },
  interior: { floor: { x0: 51, y0: 992, x1: 417, y1: 994 }, clearHeight: 240.90024686720071, bough: { x0: 117, y0: 948, x1: 365, y1: 951, radius: 6.8770851330687037 } },
  perch: { x0: 117, y0: 948, x1: 365, y1: 951, radius: 6.8770851330687037 },
  opacity: 0.22,
  scaleFactor: 1,
};
const LOG_NEST = JSON.stringify(LOG_NEST_1717);
const LOG_NEST_WITH_RIM = JSON.stringify({ ...LOG_NEST_1717, entranceRim: { x0: 108, y0: 982, x1: 370, y1: 983 } });
const LOG_CAVITY = { x: 51, y: 994 - 240.90024686720071, width: 366, height: 240.90024686720071 };
const BOUGH = `${OUTSIDE_PREFIX}nest-bough`;

const FLOOR = `${OUTSIDE_PREFIX}nest-floor`;
const WALL = `${OUTSIDE_PREFIX}nest-wall`;
const RIM = `${OUTSIDE_PREFIX}nest-entrance`;

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return sim;
}

function worldWith(nestRaw: string, neighbour: OutsideBody[] = []): { world: World; nest: NestInfo } {
  const sim = newSim();
  const world = new World(structuredClone(sim.getState().world) as WorldState, LEN);
  const nest = parseNest(nestRaw, NOW) as NestInfo;
  const cmd = buildOutside('main', null, nest, (q) => q);
  world.setOutside([...neighbour, ...cmd.bodies], cmd.perches as OutsidePerch[]);
  return { world, nest };
}

const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

/** True when the standing body (feet, legs, head; the body as it would lift off) lies inside the cavity. */
function withinCavity(x: number, y: number, cavity: { x: number; y: number; width: number; height: number } = CAVITY): boolean {
  const half = P('world.bodyFlightHalfLen') * LEN;
  return x - half >= cavity.x - 1e-6 && x + half <= cavity.x + cavity.width + 1e-6 && y - P('world.bodyUpLen') * LEN >= cavity.y - 1e-6 && y <= cavity.y + cavity.height + 1e-6;
}

/** Runs a route to its end in steps of 1/120 s; checks every step. Returns the kinds of its legs. */
function walkRoute(world: World, to: Target, seed = 3, cavity = CAVITY): string[] {
  // Inside the hollow and through its hole the body leaves one way only: its gait cells are not asked.
  const legs = planRoute(world, to, () => {
    throw new Error(`a way the body leaves open was not expected here (seed ${seed})`);
  });
  expect(legs).not.toBeNull();
  if (legs === null) return [];
  const kinds = legs.map((l) => l.kind);
  const tr = beginTravel(world, legs, 0, hooks());
  expect(tr).not.toBeNull();
  const travel = tr as NonNullable<typeof tr>;
  const bird = world.state.bird;
  let done = false;
  let steps = 0;
  const muscle = { flightStore: 1 };
  while (!done && steps++ < 100000) {
    const h = Math.min(1 / 120, legRemaining(travel));
    if (h > 0) advanceTravel(world, travel, h, muscle);
    expect(Number.isFinite(bird.x) && Number.isFinite(bird.y)).toBe(true);
    // Never inside anything solid; never held up on the way.
    expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
    expect(travel.heldS ?? 0).toBe(0);
    // Inside the hollow, never through its walls, and never flying.
    if (world.inHollow(bird.surfaceId, bird.mode)) {
      expect(bird.mode).not.toBe('flying');
      expect(withinCavity(bird.x, bird.y, cavity)).toBe(true);
    }
    if (legRemaining(travel) <= 1e-9) done = travelPhaseEnd(world, travel, hooks());
  }
  expect(done).toBe(true);
  return kinds;
}

describe('the nest hollow as its file gives it', () => {
  it('the live nest of 11 December: its inside is read from the floor and the clear height, the rim from the hole', () => {
    const nest = parseNest(LIVE_NEST, NOW);
    expect(nest?.inside).not.toBeNull();
    const inside = nest?.inside;
    expect(inside?.cavity.x).toBe(55);
    expect(inside?.cavity.width).toBe(54);
    expect(inside?.cavity.y).toBeCloseTo(1004 - 151.3870470842852, 6);
    expect(inside?.floor).toEqual({ x0: 55, y0: 1004, x1: 109, y1: 1006 });
    // The middle 60 % of the lower edge of the hole.
    expect(inside?.rim.y0).toBe(952);
    expect(inside?.rim.x0).toBeCloseTo(48 + 63 * 0.2, 6);
    expect(inside?.rim.x1).toBeCloseTo(48 + 63 * 0.8, 6);
    // The parts the bird is told: the rim, the floor, the wall from the rim down to the floor, and the cavity's wood.
    const cmd = buildOutside('main', null, nest, (q) => q);
    expect(cmd.perches.map((p) => [p.id, p.hollow])).toEqual([
      ['nest-twig', undefined],
      ['nest-entrance', 'entrance'],
      ['nest-floor', 'floor'],
      ['nest-wall', 'wall'],
    ]);
    const wall = cmd.perches.find((p) => p.id === 'nest-wall');
    expect(wall?.x0).toBeCloseTo(79.5, 6);
    expect(wall?.y0).toBe(952);
    expect(wall?.y1).toBeCloseTo(1004 + (2 * (79.5 - 55)) / 54, 6);
    expect(cmd.bodies.map((b) => b.id)).toEqual(['nest-side-left', 'nest-side-right', 'nest-roof', 'nest-bottom']);
    expect(cmd.bodies.every((b) => b.thing === true && b.hollow === true)).toBe(true);
  });

  it('a file that does not say enough of the inside, or whose parts do not fit together, gives no inside', () => {
    const v = JSON.parse(BIG_NEST) as Record<string, unknown>;
    const without = { ...v };
    delete without.interior;
    expect(parseNest(JSON.stringify(without), NOW)?.inside).toBeNull();
    // The hole beside the floor, not over it.
    expect(parseNest(JSON.stringify({ ...v, entrance: { x: 500, y: 680, width: 70, height: 70 } }), NOW)?.inside).toBeNull();
    // The hole under the floor.
    expect(parseNest(JSON.stringify({ ...v, entrance: { x: 179, y: 1001, width: 10, height: 10 } }), NOW)?.inside).toBeNull();
    // A rim the file gives is taken as it is.
    const rim = parseNest(JSON.stringify({ ...v, entranceRim: { x0: 200, y0: 748, x1: 230, y1: 748 } }), NOW)?.inside?.rim;
    expect(rim).toEqual({ x0: 200, y0: 748, x1: 230, y1: 748 });
    // A world told only a part of the inside leaves the inside out (the rim stays a place to stand).
    const world = worldWith(BIG_NEST).world;
    const cmd = buildOutside('main', null, parseNest(BIG_NEST, NOW), (q) => q);
    world.setOutside(cmd.bodies, cmd.perches.filter((p) => p.hollow !== 'wall'));
    expect(world.surface(FLOOR)).toBeUndefined();
    expect(world.surface(RIM)?.hollow).toBe('entrance');
  });
});

describe('a body and the nest hollow', () => {
  it('the live nest is too small for this bird: there is no place inside it where its body fits', () => {
    const { world } = worldWith(LIVE_NEST);
    expect(world.surface(FLOOR)?.kind).toBe('ground');
    expect(world.surface(WALL)?.kind).toBe('pole');
    for (let u = 0; u <= 1; u += 0.05) expect(world.freeTarget({ surfaceId: FLOOR, u, exact: true })).toBeNull();
    expect(world.freeTarget({ surfaceId: FLOOR, u: 0.5 })).toBeNull();
    // Not even at the top of the wall, half in the hole: the cavity's sides are closer than its body is wide.
    const top = world.point(WALL, 0);
    expect(world.standFree(top.x, top.y, 'climbing', WALL)).toBe(false);
  });

  it('into the proposed hollow and out again: by the rim and the wall, never through wood, never flying inside', () => {
    const { world } = worldWith(BIG_NEST);
    const bird = world.state.bird;
    expect(bird.surfaceId).toBe(SURFACE.perch);
    const goal = world.freeTarget({ surfaceId: FLOOR, u: 0.3 });
    expect(goal).not.toBeNull();
    // From the room there is no flight into the hollow: the front wall is in between.
    expect(world.flightClear(bird.x, bird.y - world.centreHeight, goal as Target)).toBe(false);
    expect(walkRoute(world, goal as Target)).toEqual(['fly', 'climb', 'walk']);
    expect(bird.surfaceId).toBe(FLOOR);
    expect(bird.mode).toBe('ground');
    expect(world.inHollow(bird.surfaceId, bird.mode)).toBe(true);
    // Inside, no flight anywhere; the way out is on foot.
    const home = world.spot('home');
    expect(world.flightClear(bird.x, bird.y - world.centreHeight, home)).toBe(false);
    // A place against the far wall is not a place for this body: the nearest where it fits is walked to.
    expect(world.freeTarget({ surfaceId: FLOOR, u: 0.9, exact: true })).toBeNull();
    const across = world.freeTarget({ surfaceId: FLOOR, u: 0.9 }) as Target;
    expect(world.point(FLOOR, across.u).x + P('world.bodyFlightHalfLen') * LEN).toBeLessThanOrEqual(CAVITY.x + CAVITY.width + 1e-6);
    expect(walkRoute(world, across)).toEqual(['walk']);
    expect(walkRoute(world, home)).toEqual(['walk', 'climb', 'sidestep', 'fly']);
    expect(bird.surfaceId).toBe(home.surfaceId);
    expect(world.inHollow(bird.surfaceId, bird.mode)).toBe(false);
  });

  it('in the room the nest is behind the body; inside, its walls are solid and the room is not', () => {
    const { world } = worldWith(BIG_NEST);
    // Flying across the nest's outline (above the twig in front of it): nothing in the way.
    expect(world.bodyBlocked(214, 660, 'flying', null)).toBe(false);
    expect(world.pathClear(40, 660, 600, 660, { arc: 0 })).toBe(true);
    // Standing inside against a side wall: the wall is in the way; in the middle of the floor it is not.
    expect(world.standFree(100, 1000, 'ground', FLOOR)).toBe(false);
    expect(world.standFree(214, 1000, 'ground', FLOOR)).toBe(true);
    // The same point in the room, in front of the nest: its side wall is not in the way there.
    expect(world.bodyBlocked(100, 1000 - world.centreHeight, 'flying', null)).toBe(false);
  });

  it('the inside is seen through the hole: from its rim or from within, not from the room; from within only the rim of the room', () => {
    const { world } = worldWith(BIG_NEST);
    const seen = (): Set<string> => new Set(lookAround(world).spots.flat().map((s) => s.surfaceId));
    expect(seen().has(FLOOR)).toBe(false);
    expect(seen().has(RIM)).toBe(true);
    world.placeBird(RIM, 0.5);
    expect(seen().has(FLOOR)).toBe(true);
    world.placeBird(FLOOR, 0.5);
    expect([...seen()].sort()).toEqual([RIM, FLOOR].sort());
  });

  it('another bird inside: solid for a body inside, not for one in the room; one of which this is not known is solid both ways', () => {
    // A narrow body at the right of the floor (the parts of a bird are narrower than its turning room).
    const inNest: OutsideBody = { id: 'neighbour', x: 250, y: 860, width: 80, height: 140, hollow: true };
    const { world } = worldWith(BIG_NEST, [inNest]);
    expect(world.standFree(290, 1000, 'ground', FLOOR)).toBe(false);
    const beside = world.freeTarget({ surfaceId: FLOOR, u: 0.7 });
    expect(beside).not.toBeNull();
    expect(world.point(FLOOR, (beside as Target).u).x).toBeLessThan(250);
    expect(world.bodyBlocked(290, 900, 'flying', null)).toBe(false);
    const unknown = worldWith(BIG_NEST, [{ ...inNest, hollow: undefined }]).world;
    expect(unknown.standFree(290, 1000, 'ground', FLOOR)).toBe(false);
    expect(unknown.bodyBlocked(290, 900, 'flying', null)).toBe(true);
  });

  it('a dropping inside falls to the floor of the hollow; one in the room never falls into it', () => {
    const { world } = worldWith(BIG_NEST);
    const result = { faecesG: 0.5, uratesG: 0.2, liquidMl: 0.3, tint: [0.4, 0.5, 0.3] as [number, number, number] };
    world.placeBird(FLOOR, 0.5);
    const lands = (): string => {
      const d = world.addDropping(result as never, 0);
      for (let i = 1; d.fall && i < 100; i++) world.fallDroppings(0.05, i * 50);
      return d.surfaceId;
    };
    expect(lands()).toBe(FLOOR);
    world.placeBird(RIM, 0.5);
    expect(lands()).toBe(SURFACE.ground);
  });
});

describe('the shared log of 11 December (17:17 without a rim, 17:30 with one)', () => {
  it('as published (no rim): no inside; its branch stays a branch in the room, as before', () => {
    const nest = parseNest(LOG_NEST, NOW);
    // The lower edge of the opening is under the floor: no rim to go in by.
    expect(nest?.inside).toBeNull();
    expect(buildOutside('main', null, nest, (q) => q).perches.map((p) => p.id)).toEqual(['nest-twig']);
  });

  it('17:30, with its rim: in over the sill, onto the branch inside, and out again; inside never through the log', () => {
    const { world, nest } = worldWith(LOG_NEST_WITH_RIM);
    expect(nest.inside?.bough).toEqual({ x0: 117, y0: 948, x1: 365, y1: 951 });
    const cmd = buildOutside('main', null, nest, (q) => q);
    // The branch is inside, once; the twig of the first form is that branch, so there is no twig.
    expect(cmd.perches.map((p) => [p.id, p.hollow])).toEqual([
      ['nest-entrance', 'entrance'],
      ['nest-floor', 'floor'],
      ['nest-wall', 'wall'],
      ['nest-bough', 'bough'],
    ]);
    // The branch is held only where the body fits between the ends of the log: not at its ends.
    expect(world.freeTarget({ surfaceId: BOUGH, u: 0.02, exact: true })).toBeNull();
    const goal = world.freeTarget({ surfaceId: BOUGH, u: 0.5 }) as Target;
    expect(goal).not.toBeNull();
    expect(walkRoute(world, goal, 3, LOG_CAVITY)).toEqual(['fly', 'hop']);
    const bird = world.state.bird;
    expect(bird.surfaceId).toBe(BOUGH);
    expect(bird.mode).toBe('perched');
    expect(world.inHollow(bird.surfaceId, bird.mode)).toBe(true);
    // The floor of this log is too near under the branch for a standing body anywhere along it:
    // no place there (the head would be in the branch's wood).
    expect(world.freeTarget({ surfaceId: FLOOR, u: 0.5 })).toBeNull();
    // Along the branch, and out over the rim.
    const along = world.freeTarget({ surfaceId: BOUGH, u: 0.4 }) as Target;
    expect(walkRoute(world, along, 3, LOG_CAVITY)).toEqual(['sidestep']);
    const home = world.spot('home');
    expect(walkRoute(world, home, 3, LOG_CAVITY)).toEqual(['hop', 'fly']);
    expect(bird.surfaceId).toBe(home.surfaceId);
  });
});

describe('what the habitat files say of the hollow', () => {
  it('this bird says when it is inside; a neighbour that says it is inside is solid only inside', () => {
    const layouts = buildRoomLayouts([{ id: 1, workArea: { x: 0, y: 0, width: 1920, height: 1032 }, scaleFactor: 1 }], 1);
    const sim = Simulation.createNew({ seed: 9, nowRealMs: EPOCH, rooms: layouts.map((l) => l.room), tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: LEN });
    const s = sim.snapshot();
    const meta = { id: 'papagan-1', session: 'abc', utcMs: NOW, sex: 'Female' as const };
    expect(buildPresence(s, layouts, (q) => q, meta)?.inNest).toBeUndefined();
    const floor = { id: FLOOR, room: s.bird.room, kind: 'ground' as const, x0: 24, y0: 1000, x1: 404, y1: 1000, radiusDip: 0, perchable: false, climbable: false, roost: false, outside: true, hollow: 'floor' as const };
    const inside = { ...s, surfaces: [...s.surfaces, floor], bird: { ...s.bird, surfaceId: FLOOR, mode: 'ground' as const, x: 214, y: 1000 } };
    expect(buildPresence(inside, layouts, (q) => q, meta)?.inNest).toBe(true);
    const jako = JSON.stringify({ version: 1, id: 'jako', session: 's', utcMs: NOW - 100, body: { x: 150, y: 860, width: 130, height: 140 }, perch: { x0: 1295, y0: 954, x1: 1883, y1: 959 }, inNest: true });
    const n = parseNeighbour(jako, NOW, 'papagan-1');
    expect(n?.inNest).toBe(true);
    const nest = parseNest(BIG_NEST, NOW);
    const cmd = buildOutside('main', n, nest, (q) => q);
    expect(cmd.bodies.find((b) => b.id === 'neighbour')?.hollow).toBe(true);
    // Without a hollow to be inside of, the neighbour is where its body is, as before.
    expect(buildOutside('main', n, null, (q) => q).bodies.find((b) => b.id === 'neighbour')?.hollow).toBeUndefined();
  });
});

/**
 * Written down on 28 December 2026 before the first run, after the Jako project asked for it: with
 * made-up frames, a file that says `inNest` while the body is entirely outside the nest. Until that
 * day the word alone was believed, and a bird three nests away was solid only inside the hollow:
 * another body could pass through it. Where a body is, is what its place says.
 */
describe('a word about the hollow and the place of the body', () => {
  const claim = (x: number, y: number, inNest: boolean, parts: boolean): string => {
    const at = (dx: number, dy: number, width: number, height: number): { x: number; y: number; width: number; height: number } => ({ x: x + dx - width / 2, y: y + dy - height / 2, width, height });
    return JSON.stringify({
      version: 1,
      id: 'jako',
      session: 's',
      utcMs: NOW - 100,
      body: at(0, 0, 130, 140),
      perch: { x0: 1295, y0: 954, x1: 1883, y1: 959 },
      ...(parts ? { bodyParts: [{ part: 'body', ...at(0, 0, 80, 90) }, { part: 'head', ...at(40, -45, 50, 50) }, { part: 'tail', ...at(-40, 45, 50, 50) }] } : {}),
      ...(inNest ? { inNest: true } : {}),
    });
  };
  const told = (raw: string, nest: string): OutsideBody[] => buildOutside('main', parseNeighbour(raw, NOW, 'papagan-1'), parseNest(nest, NOW), (q) => q).bodies.filter((b) => b.id.startsWith('neighbour'));

  it.each([
    ['the proposed hollow', BIG_NEST, CAVITY],
    ['the shared log', LOG_NEST_WITH_RIM, LOG_CAVITY],
  ])('%s: "inside" holds for a body that is there, never for one entirely outside; without the word it is in the room', (_name, raw, cavity) => {
    const wood = (parseNest(raw, NOW) as NestInfo).body;
    let outside = 0;
    let within = 0;
    for (const parts of [false, true]) {
      for (let x = 5; x < 1920; x += 35) {
        for (let y = 5; y < 1032; y += 35) {
          const bodies = told(claim(x, y, true, parts), raw);
          expect(bodies.length).toBe(parts ? 4 : 1);
          // All of one bird is in one place: its outline and every part of it.
          expect(new Set(bodies.map((b) => b.hollow === true)).size).toBe(1);
          const hollow = bodies[0]?.hollow === true;
          const apart = x + 65 < wood.x || x - 65 > wood.x + wood.width || y + 70 < wood.y || y - 70 > wood.y + wood.height;
          if (apart) {
            outside++;
            expect(hollow).toBe(false);
          }
          if (x > cavity.x && x < cavity.x + cavity.width && y > cavity.y && y < cavity.y + cavity.height) {
            within++;
            expect(hollow).toBe(true);
          }
          expect(told(claim(x, y, false, parts), raw).some((b) => b.hollow === true)).toBe(false);
        }
      }
    }
    expect(outside).toBeGreaterThan(1000);
    expect(within).toBeGreaterThan(50);
  });

  it('a bird that says it is inside and is out in the room is in the way there', () => {
    const { world } = worldWith(BIG_NEST, told(claim(1200, 500, true, false), BIG_NEST));
    expect(world.bodyBlocked(1200, 500, 'flying', null)).toBe(true);
    const inside = worldWith(BIG_NEST, told(claim(214, 900, true, false), BIG_NEST)).world;
    expect(inside.bodyBlocked(214, 900, 'flying', null)).toBe(false);
  });

  it.each([
    ['the proposed hollow', BIG_NEST, CAVITY],
    ['the shared log', LOG_NEST_WITH_RIM, LOG_CAVITY],
  ])('%s: wherever this bird says it is inside, the place it publishes bears it out', (_name, raw, cavity) => {
    const layouts = buildRoomLayouts([{ id: 1, workArea: { x: 0, y: 0, width: 1920, height: 1032 }, scaleFactor: 1 }], 1);
    const sim = Simulation.createNew({ seed: 9, nowRealMs: EPOCH, rooms: layouts.map((l) => l.room), tzOffsetMin: 0, name: '' });
    sim.command({ type: 'setBirdSize', lengthDip: LEN });
    expect(sim.command(buildOutside(layouts[0]?.room.key ?? '', null, parseNest(raw, NOW), (q) => q)).ok).toBe(true);
    const s = sim.snapshot();
    const { world } = worldWith(raw);
    let places = 0;
    for (const [surfaceId, mode] of [[FLOOR, 'ground'], [WALL, 'climbing'], [BOUGH, 'perched']] as const) {
      if (!world.surface(surfaceId)) continue;
      for (let u = 0; u <= 1.0001; u += 0.05) {
        const p = world.point(surfaceId, Math.min(1, u));
        if (!world.standFree(p.x, p.y, mode, surfaceId)) continue;
        const said = buildPresence({ ...s, bird: { ...s.bird, surfaceId, mode, x: p.x, y: p.y } }, layouts, (q) => q, { id: 'papagan-1', session: 'abc', utcMs: NOW - 100, sex: 'Female' });
        expect(said?.inNest).toBe(true);
        const b = said?.body as { x: number; y: number; width: number; height: number };
        expect(b.x + b.width / 2).toBeGreaterThan(cavity.x);
        expect(b.x + b.width / 2).toBeLessThan(cavity.x + cavity.width);
        expect(b.y + b.height / 2).toBeGreaterThan(cavity.y);
        expect(b.y + b.height / 2).toBeLessThan(cavity.y + cavity.height);
        // Another program that asks the same question believes it.
        const heard = buildOutside('main', parseNeighbour(JSON.stringify(said), NOW, 'jako'), parseNest(raw, NOW), (q) => q).bodies;
        expect(heard.find((o) => o.id === 'neighbour')?.hollow).toBe(true);
        places++;
      }
    }
    expect(places).toBeGreaterThan(5);
  });
});

describe('the bird beside the hollow (whole simulation)', () => {
  it.each([
    ['the proposed hollow', BIG_NEST, CAVITY],
    ['the shared log of 17:30 (with its rim)', LOG_NEST_WITH_RIM, LOG_CAVITY],
  ])('eight hours beside %s: inside it only within its walls and never flying, no flight that does not end, fed and watered', (name, raw, cavity) => {
    const sim = newSim(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    const cmd = buildOutside('main', null, parseNest(raw, NOW), (q) => q);
    expect(sim.command(cmd).ok).toBe(true);
    const before = sim.getState().world as WorldState;
    const food0 = before.foodCup.food.reduce((g, f) => g + f.grams, 0);
    const water0 = before.waterCup.waterMl;
    const STEP = 1 / 30;
    let wrong = '';
    let insideS = 0;
    let rimS = 0;
    let entries = 0;
    let wasInside = false;
    let air = 0;
    let stuckAir = 0;
    for (let t = 0; t < 8 * 3600 && wrong === ''; t += STEP) {
      sim.advanceSim(STEP);
      const s = sim.snapshot();
      const b = s.bird;
      const part = s.surfaces.find((f) => f.id === b.surfaceId)?.hollow;
      const inside = part === 'floor' || part === 'wall' || part === 'bough';
      if (inside) {
        insideS += STEP;
        if (b.mode === 'flying') wrong = `flying inside at ${t.toFixed(1)} s`;
        else if (!withinCavity(b.x, b.y, cavity)) wrong = `through the wall at ${t.toFixed(1)} s (x ${b.x.toFixed(1)}, y ${b.y.toFixed(1)})`;
      }
      if (part === 'entrance') rimS += STEP;
      if (inside && !wasInside) entries++;
      wasInside = inside;
      air = b.surfaceId === null ? air + STEP : 0;
      stuckAir = Math.max(stuckAir, air);
    }
    expect(wrong).toBe('');
    expect(stuckAir).toBeLessThan(10);
    const after = sim.getState().world as WorldState;
    const ate = food0 - after.foodCup.food.reduce((g, f) => g + f.grams, 0);
    const drank = water0 - after.waterCup.waterMl;
    expect(ate).toBeGreaterThan(3);
    expect(drank).toBeGreaterThan(3);
    // What it did there is the bird's own; it is written down, not asked for.
    console.log(`eight hours beside ${name} (seed 51): inside ${(insideS / 60).toFixed(1)} min in ${entries} visits, on the rim ${(rimS / 60).toFixed(1)} min, ate ${ate.toFixed(1)} g, drank ${drank.toFixed(1)} mL`);
  }, 600_000);
});
