/**
 * World: rooms, surfaces and props, navigation targets, droppings and the hygiene score,
 * cup commands at the World level.
 */
import { describe, expect, it } from 'vitest';
import type { VoidResult } from '../../src/core/bio/kidney';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import type { Dropping, RoomSpec } from '../../src/core/types';
import { addFood, cleanAll, cleanDropping, emptyFoodCup, refillWater } from '../../src/core/world/containers';
import { buildGeometry, defaultLayout, primaryRoom, sanitizeRooms, standLayout } from '../../src/core/world/layout';
import { GAITS } from '../../src/core/neuro/gait';
import type { Gait } from '../../src/core/neuro/gait';
import { planRoute } from '../../src/core/world/travel';
import type { GaitChooser } from '../../src/core/world/travel';
import { PROP, SURFACE } from '../../src/core/world/types';
import { World, createWorldState } from '../../src/core/world/world';

const ROOMS: RoomSpec[] = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const LENGTH = P('world.defaultLengthDip');

/** The room as it is furnished: one hanging perch. */
function newWorld(rooms: RoomSpec[] = ROOMS, length = LENGTH): World {
  const world = new World(createWorldState(rooms), length);
  world.placeBirdHome();
  return world;
}

/** The play stand set (pole, tray, wall perches), which the model keeps but does not place at present. */
function standWorld(): World {
  const world = new World(createWorldState(ROOMS, standLayout()), LENGTH);
  world.placeBirdHome();
  return world;
}

function dropping(mass: number): VoidResult {
  return { faecesG: mass * 0.5, uratesG: mass * 0.1, liquidMl: mass * 0.4, tint: [0.3, 0.4, 0.2] };
}

describe('rooms and layout', () => {
  it('sanitises what the host sends: finite sizes, unique keys, exactly one primary', () => {
    const rooms = sanitizeRooms([
      { key: 'a', widthDip: 1920, heightDip: 1080, primary: false },
      { key: 'a', widthDip: 800, heightDip: 600, primary: true },
      { key: 'b', widthDip: Number.NaN, heightDip: 600, primary: true },
      { key: '', widthDip: 800, heightDip: 600, primary: true },
      { key: 'c', widthDip: 10, heightDip: -5, primary: false },
    ]);
    expect(rooms.map((r) => r.key)).toEqual(['a', 'c']);
    expect(rooms.filter((r) => r.primary)).toHaveLength(1);
    expect(primaryRoom(rooms)?.key).toBe('a');
    const tiny = rooms[1];
    expect(tiny && tiny.widthDip).toBeGreaterThanOrEqual(P('world.minRoomDip'));
    expect(tiny && tiny.heightDip).toBeGreaterThanOrEqual(P('world.minRoomDip'));
    expect(sanitizeRooms([])).toEqual([]);
  });

  it('furnishes the room with one perch just above the bottom edge, a little right of the middle, cups at its ends and a toy', () => {
    const world = newWorld();
    expect(world.geo.surfaces.map((s) => s.id).sort()).toEqual(['ground', 'rim-food', 'rim-water', 'stand-perch']);
    expect(world.props().map((p) => p.id).sort()).toEqual(['food-cup', 'toy', 'water-cup']);
    const perch = world.surface('stand-perch');
    expect(perch?.roost).toBe(true);
    if (!perch) return;
    const mid = (perch.x0 + perch.x1) / 2;
    expect(mid / 1920).toBeCloseTo(P('world.perchU'), 9);
    expect(mid).toBeGreaterThan(0.5 * 1920);
    expect(mid).toBeLessThan(0.65 * 1920);
    expect(perch.y0 / 1040).toBeCloseTo(P('world.perchV'), 9);
    expect(perch.y0).toBeGreaterThan(0.9 * 1040);
    // Room under it for the cups and the bird's tail; nothing reaches below the ground.
    const ground = world.surface('ground');
    expect(ground && ground.y0 - perch.y0).toBeGreaterThanOrEqual(P('world.perchMinHeightLen') * LENGTH - 1e-9);
    for (const p of world.props()) expect(p.y).toBeLessThanOrEqual((ground?.y0 ?? 0) + 1e-9);
    // The whole of it (perch, cups, toy) takes a small part of the room.
    const props = world.props();
    const left = Math.min(perch.x0, ...props.map((p) => p.x - p.widthDip / 2));
    const right = Math.max(perch.x1, ...props.map((p) => p.x + p.widthDip / 2));
    const bottom = Math.max(...props.map((p) => p.y));
    expect(right - left).toBeLessThan(3 * LENGTH);
    expect(bottom - perch.y0).toBeLessThan(LENGTH);
    for (const name of ['home', 'eat', 'drink', 'toy'] as const) expect(world.spot(name).surfaceId).toBe('stand-perch');
    const bird = world.state.bird;
    expect(bird.surfaceId).toBe('stand-perch');
    expect(bird.y).toBe(perch.y0);
  });

  it('the play stand set builds the surfaces and props the renderer knows, all inside the primary room', () => {
    const world = standWorld();
    const ids = world.geo.surfaces.map((s) => s.id);
    for (const id of ['stand-perch', 'stand-pole', 'stand-tray', 'ground', 'wall-perch-top', 'wall-perch-left', 'rim-food', 'rim-water']) {
      expect(ids).toContain(id);
    }
    expect(Object.values(SURFACE).sort()).toEqual([...ids].sort());
    const props = world.props();
    for (const id of ['stand', 'tray', 'food-cup', 'water-cup', 'toy']) expect(props.map((p) => p.id)).toContain(id);
    expect(Object.values(PROP).sort()).toEqual(props.map((p) => p.id).sort());
    for (const s of world.geo.surfaces) {
      expect(s.room).toBe('main');
      for (const x of [s.x0, s.x1]) {
        expect(x).toBeGreaterThanOrEqual(0);
        expect(x).toBeLessThanOrEqual(1920);
      }
      for (const y of [s.y0, s.y1]) {
        expect(y).toBeGreaterThanOrEqual(0);
        expect(y).toBeLessThanOrEqual(1040);
      }
      if (s.kind !== 'pole') expect(s.y0).toBe(s.y1);
    }
    expect(world.surface('stand-perch')?.roost).toBe(true);
    expect(world.surface('stand-pole')?.climbable).toBe(true);
    const cup = props.find((p) => p.id === 'food-cup');
    expect(cup?.food).toEqual([{ foodId: 'pellet', grams: P('world.startFoodG') }]);
    expect(props.find((p) => p.id === 'water-cup')?.waterMl).toBe(P('world.startWaterMl'));
  });

  it.each([
    [320, 240, 120],
    [800, 600, 200],
    [1366, 728, 240],
    [3840, 2100, 400],
    [5120, 1400, 160],
    [900, 1600, 300],
  ])('both sets of furniture fit a %ix%i room with a %i DIP bird', (w, h, length) => {
    for (const layout of [defaultLayout(), standLayout()]) fits(w, h, length, buildGeometry([{ key: 'r', widthDip: w, heightDip: h, primary: true }], layout, length));
  });

  const fits = (w: number, h: number, length: number, geo: ReturnType<typeof buildGeometry>): void => {
    const perch = geo.byId['stand-perch'];
    expect(perch).toBeDefined();
    // The bird fits between the perch and the top edge, and the ground is below the perch.
    expect(perch?.y0 ?? 0).toBeGreaterThanOrEqual(0.9 * geo.scale - 1e-9);
    expect(perch?.y0 ?? h).toBeLessThan(geo.byId['ground']?.y0 ?? 0);
    expect(geo.scale).toBeLessThanOrEqual(length);
    for (const s of geo.surfaces) {
      for (const x of [s.x0, s.x1]) {
        expect(x, `${s.id} x`).toBeGreaterThanOrEqual(0);
        expect(x, `${s.id} x`).toBeLessThanOrEqual(w);
      }
      for (const y of [s.y0, s.y1]) {
        expect(y, `${s.id} y`).toBeGreaterThanOrEqual(0);
        expect(y, `${s.id} y`).toBeLessThanOrEqual(h);
      }
    }
    for (const spot of Object.values(geo.spots)) {
      expect(geo.byId[spot.surfaceId]).toBeDefined();
      expect(spot.u).toBeGreaterThanOrEqual(0);
      expect(spot.u).toBeLessThanOrEqual(1);
    }
  };

  it('world scale follows the bird size: body length / 0.33 m', () => {
    const small = newWorld(ROOMS, 180);
    const large = newWorld(ROOMS, 360);
    expect(large.dipPerM).toBeCloseTo(2 * small.dipPerM, 9);
    expect(small.dipPerM).toBeCloseTo(180 / 0.33, 6);
    const width = (w: World) => {
      const perch = w.surface('stand-perch');
      return perch ? perch.x1 - perch.x0 : 0;
    };
    expect(width(large)).toBeGreaterThan(width(small));
  });
});

describe('places and routes', () => {
  it('point and uAt are inverse on every surface; the mode follows the surface kind', () => {
    for (const world of [newWorld(), standWorld()]) inverse(world);
  });

  const inverse = (world: World): void => {
    for (const s of world.geo.surfaces) {
      for (const u of [0, 0.25, 0.8, 1]) {
        const p = world.point(s.id, u);
        expect(world.uAtPoint(s.id, p.x, p.y)).toBeCloseTo(u, 9);
      }
      world.placeBird(s.id, 0.5);
      expect(world.state.bird.surfaceId).toBe(s.id);
      expect(world.state.bird.mode).toBe(s.kind === 'ground' ? 'ground' : s.kind === 'pole' ? 'climbing' : 'perched');
    }
    world.placeBird('no-such-surface', 0.5);
    expect(world.state.bird.surfaceId).toBe('stand-perch');
  };

  it('the bird starts on its roost facing left', () => {
    const bird = newWorld().state.bird;
    expect(bird.surfaceId).toBe('stand-perch');
    expect(bird.mode).toBe('perched');
    expect(bird.facing).toBe(-1);
    expect(bird.room).toBe('main');
  });

  it('routes use sidesteps, walks, hops and flights and always end on the target surface; with the stand also climbs', () => {
    expect(routeKinds(newWorld())).toEqual(['fly', 'hop', 'sidestep', 'walk']);
    expect(routeKinds(standWorld())).toEqual(['climb', 'fly', 'hop', 'sidestep', 'walk']);
  });

  // Until 22 Dec 2026 the bird hopped every gap of under 0.3 m (`route.gapHopM`), whatever it asked of the legs.
  // Until 24 Dec 2026 the planner drew lots between the ways the body can go; now the bird's gait cells
  // choose (neuro/gait.ts, tests/unit/gait.test.ts). What is the body's is tested here: which ways it
  // offers, and that the legs of the route are those of the way chosen.
  it('between the low perch and the ground the body offers a hop where its legs can do it, and only the air where they cannot', () => {
    const world = newWorld();
    const rng = new Rng(3);
    const kindFor = (to: { surfaceId: string; u: number }): string => {
      const dest = world.point(to.surfaceId, to.u);
      const bird = world.state.bird;
      const hop = world.hopOf(bird.x, bird.y, dest.x, dest.y, bird.surfaceId, to.surfaceId);
      return Math.max(hop.push.peak, hop.land.peak) <= P('hop.legPeakBw') ? 'hop' : 'fly';
    };
    const asked: { can: Record<Gait, boolean>; afootM: number }[] = [];
    const answer = (way: Gait | null): GaitChooser => (can, afootM) => {
      asked.push({ can: { ...can }, afootM });
      return way;
    };
    const seen = new Set<string>();
    for (let i = 0; i < 200; i++) {
      world.placeBird('stand-perch', rng.next());
      // Half of the targets lie on the ground near the perch, half anywhere in the room.
      const perch = world.surface('stand-perch');
      const ground = world.surface('ground');
      const near = perch && ground ? (perch.x0 + (perch.x1 - perch.x0) * rng.next()) / (ground.x1 - ground.x0) : 0.5;
      const down = { surfaceId: 'ground', u: i % 2 === 0 ? near : rng.next() };
      const wantDown = kindFor(down);
      // The hanging perch has no pole: no way on foot. Where the legs cannot take it only the air is left, and nothing is asked.
      asked.length = 0;
      expect(planRoute(world, down, answer('hop'))?.map((l) => l.kind)).toEqual([wantDown]);
      expect(asked.map((a) => a.can)).toEqual(wantDown === 'hop' ? [{ step: false, hop: true, wing: true }] : []);
      seen.add(wantDown);
      world.placeBird('ground', i % 2 === 0 ? near : rng.next());
      const wantUp = kindFor(world.spot('home'));
      asked.length = 0;
      expect(planRoute(world, world.spot('home'), answer('hop'))?.map((l) => l.kind)).toEqual([wantUp]);
      expect(asked.map((a) => a.can)).toEqual(wantUp === 'hop' ? [{ step: false, hop: true, wing: true }] : []);
      seen.add(wantUp);
    }
    // The low perch is 0.139 m above the ground: up it would take 6 times its weight, so it flies.
    expect([...seen].sort()).toEqual(['fly']);
    // Along the ground the legs take it 0.238 m far: up to there a hop is offered beside the walk and
    // the flight, beyond it never; the way on foot is as long as the way.
    const ground = world.surface('ground') as { x0: number; x1: number };
    const offered = (metres: number): Record<Gait, boolean> => {
      world.placeBird('ground', 0.4);
      const to = { surfaceId: 'ground', u: 0.4 + (metres * world.dipPerM) / (ground.x1 - ground.x0) };
      expect(kindFor(to)).toBe(metres < 0.238 ? 'hop' : 'fly');
      const kinds: Record<Gait, string> = { step: 'walk', hop: 'hop', wing: 'fly' };
      let can: Record<Gait, boolean> | null = null;
      for (const way of GAITS) {
        asked.length = 0;
        const legs = planRoute(world, to, answer(way));
        expect(asked.length).toBe(1);
        expect((asked[0] as { afootM: number }).afootM).toBeCloseTo(metres, 6);
        can = (asked[0] as { can: Record<Gait, boolean> }).can;
        // The route is that of the way chosen.
        expect(legs?.map((l) => l.kind)).toEqual([kinds[way]]);
      }
      // Its gait cells came out for no way: it does not set out.
      expect(planRoute(world, to, answer(null))).toBeNull();
      return can as Record<Gait, boolean>;
    };
    expect(offered(0.1)).toEqual({ step: true, hop: true, wing: true });
    expect(offered(0.23)).toEqual({ step: true, hop: true, wing: true });
    expect(offered(0.245)).toEqual({ step: true, hop: false, wing: true });
  });

  const routeKinds = (world: World): string[] => {
    const rng = new Rng(9);
    const kinds = new Set<string>();
    const ids = world.geo.surfaces.map((s) => s.id);
    for (let i = 0; i < 400; i++) {
      const from = ids[rng.int(ids.length)] as string;
      const to = ids[rng.int(ids.length)] as string;
      world.placeBird(from, rng.next());
      const target = { surfaceId: to, u: rng.next() };
      // Any of the ways the body offers, drawn here in place of the gait cells.
      const legs = planRoute(world, target, (can) => {
        const ways = GAITS.filter((g) => can[g]);
        return ways[rng.int(ways.length)] as Gait;
      });
      expect(legs).not.toBeNull();
      if (legs === null) continue;
      for (const leg of legs) kinds.add(leg.kind);
      const last = legs[legs.length - 1];
      if (last) {
        expect(last.sb, `${from} -> ${to}`).toBe(to);
        expect(last.ub).toBeCloseTo(target.u, 9);
      } else {
        expect(from).toBe(to);
      }
      for (const leg of legs) {
        expect(world.surface(leg.sb)).toBeDefined();
        expect(leg.ub).toBeGreaterThanOrEqual(0);
        expect(leg.ub).toBeLessThanOrEqual(1);
        // Only a flight, a hop or a climb can reach a wall perch or leave the ground upward.
        if (leg.sb.startsWith('wall-perch')) expect(['fly', 'sidestep']).toContain(leg.kind);
      }
    }
    return [...kinds].sort();
  };
});

/** Lets a dropping go from the bird as it stands and waits until it lies. */
function drop(world: World, result: VoidResult, ms: number): Dropping {
  const d = world.addDropping(result, ms);
  expect(d.fall).toBeDefined();
  for (let t = 0; d.fall && t < 5; t += 0.05) world.fallDroppings(0.05, ms + (t + 0.05) * 1000);
  expect(d.fall).toBeUndefined();
  return d;
}

describe('droppings and hygiene', () => {
  it('under the hanging perch a dropping falls to the ground, or into a cup below the vent', () => {
    const world = newWorld();
    const rng = new Rng(4);
    const seen = new Set<string>();
    for (let i = 0; i < 200; i++) {
      world.placeBird('stand-perch', rng.next(), i % 2 === 0 ? 1 : -1);
      const d = drop(world, dropping(0.01), i);
      seen.add(d.surfaceId);
      // Below the bird (a cup's rim lies a little above the top of the perch).
      expect(d.y).toBeGreaterThan(world.state.bird.y - 0.12 * LENGTH);
    }
    expect(seen.has('ground')).toBe(true);
    for (const id of seen) expect(['ground', 'rim-food', 'rim-water']).toContain(id);
  });

  it('a save from other furniture: droppings whose surface is gone fall to the ground below', () => {
    const world = newWorld();
    const rng = new Rng(4);
    const kept = drop(world, dropping(1), 0);
    const at = { x: kept.x, y: kept.y, surfaceId: kept.surfaceId };
    world.state.droppings.push({ ...kept, id: 99, surfaceId: 'stand-tray', x: 1400, y: 880 }, { ...kept, id: 100, surfaceId: 'ground', x: 300, y: 500 });
    expect(world.settleDroppings()).toBe(2);
    expect(kept).toMatchObject(at);
    const ground = world.surface('ground');
    for (const id of [99, 100]) {
      const d = world.state.droppings.find((x) => x.id === id);
      expect(d?.surfaceId).toBe('ground');
      expect(d?.y).toBe(ground?.y0);
    }
    expect(world.state.droppings.find((x) => x.id === 99)?.x).toBe(1400);
    expect(world.settleDroppings()).toBe(0);
  });

  it('on the play stand a dropping lands on the first tray, cup or ground below the vent', () => {
    const world = standWorld();
    const rng = new Rng(4);
    const onPerch = drop(world, dropping(1), 1000);
    expect(['stand-tray', 'ground', 'rim-food', 'rim-water']).toContain(onPerch.surfaceId);
    expect(onPerch.y).toBeGreaterThan(world.state.bird.y);
    expect(onPerch.bornSimMs).toBe(1000);
    world.placeBird('ground', 0.1);
    const onGround = drop(world, dropping(1), 2000);
    expect(onGround.surfaceId).toBe('ground');
    expect(onGround.id).toBe(onPerch.id + 1);
    world.placeBird('wall-perch-top', 0.5);
    expect(drop(world, dropping(1), 3000).surfaceId).toBe('ground');
  });

  it('a dropping that falls into a cup contaminates it', () => {
    const world = newWorld();
    const rng = new Rng(4);
    const rim = world.surface('rim-food');
    expect(rim).toBeDefined();
    if (!rim) return;
    // Sit on the rim itself: the vent is above the cup or the tray next to it.
    let hits = 0;
    for (let i = 0; i < 200; i++) {
      world.placeBird('rim-food', rng.next(), i % 2 === 0 ? 1 : -1);
      if (drop(world, dropping(0.01), i).surfaceId === 'rim-food') hits += 1;
    }
    expect(hits).toBeGreaterThan(0);
    expect(world.state.foodCup.contaminated).toBe(true);
    expect(world.state.waterCup.contaminated).toBe(false);
  });

  it('hygiene = 1 - total dropping mass / 30 g, clamped; cleaning removes droppings only', () => {
    const world = newWorld();
    const rng = new Rng(4);
    expect(world.hygiene(0)).toBe(1);
    const first = drop(world, dropping(6), 0);
    expect(world.hygiene(0)).toBeCloseTo(1 - 6 / 30, 9);
    drop(world, dropping(9), 0);
    expect(world.hygiene(0)).toBeCloseTo(0.5, 9);
    expect(cleanDropping(world, first.id).ok).toBe(true);
    expect(cleanDropping(world, first.id).ok).toBe(false);
    expect(world.hygiene(0)).toBeCloseTo(1 - 9 / 30, 9);
    for (let i = 0; i < 10; i++) drop(world, dropping(9), 0);
    expect(world.hygiene(0)).toBe(0);
    const food = world.foodTotalG();
    const water = world.state.waterCup.waterMl;
    expect(cleanAll(world).ok).toBe(true);
    expect(world.state.droppings).toHaveLength(0);
    expect(world.hygiene(0)).toBe(1);
    expect(world.foodTotalG()).toBe(food);
    expect(world.state.waterCup.waterMl).toBe(water);
  });

  it('droppings follow their surface when the room or the bird size changes', () => {
    const world = newWorld();
    const rng = new Rng(4);
    drop(world, dropping(1), 0);
    world.placeBird('ground', 0.9);
    drop(world, dropping(1), 0);
    world.relayout([{ key: 'main', widthDip: 1280, heightDip: 720, primary: true }], 200);
    for (const d of world.state.droppings) {
      const s = world.surface(d.surfaceId);
      expect(s).toBeDefined();
      expect(d.x).toBeGreaterThanOrEqual(0);
      expect(d.x).toBeLessThanOrEqual(1280);
      expect(d.y).toBeCloseTo(s?.y0 ?? -1, 9);
    }
  });
});

describe('cups at the World level', () => {
  it('adds food by item, refuses what the cup cannot take, empties and refills', () => {
    const world = newWorld();
    expect(emptyFoodCup(world).ok).toBe(true);
    expect(world.foodTotalG()).toBe(0);
    expect(addFood(world, 'pellet', 20).ok).toBe(true);
    expect(addFood(world, 'pellet', 5).ok).toBe(true);
    expect(addFood(world, 'carrot', 4).ok).toBe(true);
    expect(world.state.foodCup.food).toEqual([
      { foodId: 'pellet', grams: 25 },
      { foodId: 'carrot', grams: 4 },
    ]);
    const capacity = P('world.foodCapacityG');
    const over = addFood(world, 'pellet', capacity - 29 + 0.5);
    expect(over.ok).toBe(false);
    expect(over.messageTr).toMatch(/en fazla .* g alır/);
    expect(addFood(world, 'pellet', capacity - 29).ok).toBe(true);
    expect(world.foodTotalG()).toBeCloseTo(capacity, 9);
    expect(refillWater(world, 30).ok).toBe(true);
    expect(world.state.waterCup.waterMl).toBe(30);
    expect(refillWater(world, undefined).ok).toBe(true);
    expect(world.state.waterCup.waterMl).toBe(P('world.waterCapacityMl'));
  });
});
