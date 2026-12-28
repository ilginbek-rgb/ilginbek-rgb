/**
 * The bird's own furniture is solid: the branch, the two bowls and the toy. Its body never
 * comes to lie inside one of them, standing, walking, hopping or flying; a flight goes over
 * what is in its way, and there is no standing where there is no room for a body. Nothing
 * here checks what the bird chooses, only what the room allows.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBody, Snapshot } from '../../src/core/types';
import type { Box } from '../../src/core/world/body';
import { boxesOverlap, reaches } from '../../src/core/world/body';
import { advanceTravel, beginTravel, legRemaining, planFlight, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { Target, WorldState } from '../../src/core/world/types';
import { PROP, SURFACE } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return sim;
}

function newWorld(): World {
  return new World(structuredClone(newSim().getState().world) as WorldState, LEN);
}

const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

/** The room a prop takes up. */
function propBox(world: World, id: string): Box {
  const p = world.geo.props.find((q) => q.id === id);
  if (!p) throw new Error(`no prop ${id}`);
  return { x: p.x - p.widthDip / 2, y: p.y - p.heightDip, width: p.widthDip, height: p.heightDip };
}

/** The solid things of a snapshot, the wood of the surface `on` left out. */
function things(s: Snapshot, on: string | null): Array<Box & { what: string }> {
  const out: Array<Box & { what: string }> = [];
  for (const f of s.surfaces) {
    if (f.kind !== 'perch' || f.id === on) continue;
    out.push({ what: f.id, x: Math.min(f.x0, f.x1), y: Math.max(f.y0, f.y1), width: Math.abs(f.x1 - f.x0), height: 2 * f.radiusDip });
  }
  for (const p of s.props) {
    if (p.kind !== 'foodCup' && p.kind !== 'waterCup' && p.kind !== 'toy') continue;
    out.push({ what: p.id, x: p.x - p.widthDip / 2, y: p.y - p.heightDip, width: p.widthDip, height: p.heightDip });
  }
  return out;
}

/** What the bird of a snapshot is inside, or null. Measured on the snapshot alone, not with the world's own test. */
function insideThing(s: Snapshot): string | null {
  const b = s.bird;
  const flying = b.mode === 'flying';
  for (const thing of things(s, flying ? null : b.surfaceId)) {
    for (const r of reaches(flying, false, b.lengthDip)) {
      if (boxesOverlap({ x: b.x - r.half, y: b.y - r.lift - r.up, width: 2 * r.half, height: r.up + r.down }, thing)) return thing.what;
    }
  }
  return null;
}

/** Flies the leg to its end, checking at every step that the body is in nothing and never stands still in the air. */
function fly(world: World, to: Target): { lowestBelly: (box: Box) => number; steepest: number; levelY: number | undefined } {
  const tr = beginTravel(world, planFlight(to), 0, hooks());
  if (!tr) throw new Error('no flight');
  const bird = world.state.bird;
  const path: Array<{ x: number; y: number }> = [];
  let done = false;
  let steps = 0;
  const muscle = { flightStore: 1 };
  while (!done && steps++ < 40000) {
    const h = Math.min(1 / 240, legRemaining(tr));
    if (h > 0) advanceTravel(world, tr, h, muscle);
    expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
    expect(tr.heldS ?? 0).toBe(0);
    if (bird.mode === 'flying') path.push({ x: bird.x, y: bird.y });
    if (legRemaining(tr) <= 1e-9) done = travelPhaseEnd(world, tr, hooks());
  }
  expect(done).toBe(true);
  // Steepness of the way, looked at over stretches of a tenth of a body length.
  let steepest = 0;
  let from = path[0] as { x: number; y: number };
  for (const p of path) {
    if (Math.abs(p.x - from.x) < 0.1 * LEN) continue;
    steepest = Math.max(steepest, Math.abs(p.y - from.y) / Math.abs(p.x - from.x));
    from = p;
  }
  const belly = P('world.bellyDownLen') * LEN;
  const half = P('world.bellyHalfLen') * LEN;
  return {
    // How far above the top of `box` the belly stayed while it was over it (negative: it went into it).
    lowestBelly: (box) => Math.min(...path.filter((p) => p.x > box.x - half && p.x < box.x + box.width + half).map((p) => box.y - (p.y + belly))),
    steepest,
    levelY: tr.levelY,
  };
}

describe('the furniture is solid: places', () => {
  it('there is no standing under the branch, in a bowl or where the toy hangs; the spots the bird uses are free', () => {
    const world = newWorld();
    const perch = world.surface(SURFACE.perch) as { x0: number; x1: number; y0: number };
    const ground = world.surface(SURFACE.ground) as { y0: number };
    // The branch is lower over the ground than the bird is tall.
    expect(ground.y0 - perch.y0).toBeLessThan(P('world.bodyUpLen') * LEN);
    for (const x of [perch.x0 + 5, (perch.x0 + perch.x1) / 2, perch.x1 - 5, propBox(world, PROP.foodCup).x + 10, propBox(world, PROP.waterCup).x + 10]) {
      expect(world.bodyBlocked(x, ground.y0, 'ground', SURFACE.ground)).toBe(true);
    }
    // A place under the branch is moved to the nearest place beside it where a body fits.
    const under: Target = { surfaceId: SURFACE.ground, u: world.uAt(SURFACE.ground, (perch.x0 + perch.x1) / 2) };
    const beside = world.freeTarget(under);
    expect(beside).not.toBeNull();
    const at = world.point(SURFACE.ground, (beside as Target).u);
    expect(world.bodyBlocked(at.x, at.y, 'ground', SURFACE.ground)).toBe(false);
    expect(at.x < propBox(world, PROP.foodCup).x || at.x > propBox(world, PROP.waterCup).x + propBox(world, PROP.waterCup).width).toBe(true);
    expect(world.freeTarget({ ...under, exact: true })).toBeNull();
    // Home, the two cups and the toy are reached from places where the body fits.
    for (const name of ['home', 'eat', 'drink', 'toy'] as const) {
      const spot = world.spot(name);
      expect(world.freeTarget(spot)).toBe(spot);
    }
    // On the branch the feet cannot stand in the bowl at its end; a little further in they can.
    const cup = propBox(world, PROP.foodCup);
    expect(world.bodyBlocked(perch.x0 + 1, perch.y0, 'perched', SURFACE.perch)).toBe(true);
    expect(world.bodyBlocked(cup.x + cup.width + P('world.feetHalfLen') * LEN + 1, perch.y0, 'perched', SURFACE.perch)).toBe(false);
  });

  it('a thing leaves less room free around it than a bird does', () => {
    const world = newWorld();
    const bowl: OutsideBody = { id: 'bowl-0', x: 400, y: 500, width: 60, height: 24, thing: true };
    // A body flying with its middle a quarter of a body length above the top, right over it.
    const over = { x: 430, y: 500 - 0.25 * LEN };
    world.setOutside([bowl], []);
    expect(world.bodyBlocked(over.x, over.y, 'flying')).toBe(false);
    world.setOutside([{ ...bowl, thing: false }], []);
    expect(world.bodyBlocked(over.x, over.y, 'flying')).toBe(true);
    world.setOutside([{ id: 'bowl-0', x: 400, y: 500, width: 60, height: 24 }], []);
    expect(world.bodyBlocked(over.x, over.y, 'flying')).toBe(true);
    // Inside it, nothing fits.
    world.setOutside([bowl], []);
    expect(world.bodyBlocked(430, 500 - 0.1 * LEN, 'flying')).toBe(true);
  });
});

describe('the furniture is solid: ways', () => {
  it('from the branch to the ground beyond the food bowl: over the bowl, not through it', () => {
    const world = newWorld();
    const cup = propBox(world, PROP.foodCup);
    const to = world.freeTarget({ surfaceId: SURFACE.ground, u: world.uAt(SURFACE.ground, cup.x - 0.9 * LEN) }) as Target;
    expect(to).not.toBeNull();
    const start = world.state.bird;
    expect(world.point(to.surfaceId, to.u).x).toBeLessThan(cup.x);
    expect(start.x).toBeGreaterThan(cup.x + cup.width);
    // The straight line would take the body through the bowl.
    expect(world.pathClear(start.x, start.y - world.centreHeight, world.point(to.surfaceId, to.u).x, world.point(to.surfaceId, to.u).y - world.centreHeight, { arc: 0 })).toBe(false);
    const flown = fly(world, to);
    expect(flown.lowestBelly(cup)).toBeGreaterThan(0);
    expect(flown.steepest).toBeLessThan(1.6 * Math.tan((P('world.flightMaxSlopeDeg') * Math.PI) / 180));
    expect(world.state.bird.surfaceId).toBe(SURFACE.ground);
    expect(world.state.bird.mode).toBe('ground');
    console.log(`\nMEASURED\nbranch to ground past the food bowl: belly ${flown.lowestBelly(cup).toFixed(1)} DIP above the rim at its lowest, steepest stretch ${((Math.atan(flown.steepest) * 180) / Math.PI).toFixed(0)} degrees`);
  });

  it('from the ground up to the branch: it climbs beside the bowl, crosses above it and settles on the branch', () => {
    const world = newWorld();
    const cup = propBox(world, PROP.foodCup);
    const from = world.freeTarget({ surfaceId: SURFACE.ground, u: world.uAt(SURFACE.ground, cup.x - 0.9 * LEN) }) as Target;
    world.placeBird(from.surfaceId, from.u, 1);
    const flown = fly(world, world.spot('home'));
    expect(flown.levelY).toBeDefined();
    expect(flown.lowestBelly(cup)).toBeGreaterThan(0);
    const perch = world.surface(SURFACE.perch) as { x0: number; x1: number; y0: number; radiusDip: number };
    expect(flown.lowestBelly({ x: perch.x0, y: perch.y0, width: perch.x1 - perch.x0, height: 2 * perch.radiusDip })).toBeGreaterThan(0);
    expect(world.state.bird.surfaceId).toBe(SURFACE.perch);
    const home = world.point(SURFACE.perch, world.spot('home').u);
    expect(world.state.bird.x).toBeCloseTo(home.x, 6);
    expect(world.state.bird.y).toBeCloseTo(home.y, 6);
    console.log(`ground to branch past the food bowl: belly ${flown.lowestBelly(cup).toFixed(1)} DIP above the rim at its lowest, steepest stretch ${((Math.atan(flown.steepest) * 180) / Math.PI).toFixed(0)} degrees`);
  });

  it('where the room is too short for a climb a bird can fly, there is no way; a hop does not go through a bowl either', () => {
    const world = newWorld();
    const cup = propBox(world, PROP.foodCup);
    const perch = world.surface(SURFACE.perch) as { x0: number; y0: number };
    const ground = world.surface(SURFACE.ground) as { y0: number };
    // The eating spot and the ground right beside the bowl are less than a hop apart in height, but the bowl is between them.
    const eat = world.point(SURFACE.perch, world.spot('eat').u);
    const beside = { x: cup.x - P('world.bodyFlightHalfLen') * LEN - 2, y: ground.y0 };
    expect(world.bodyBlocked(beside.x, beside.y, 'ground', SURFACE.ground)).toBe(false);
    expect(world.hopClear(eat.x, eat.y, beside.x, beside.y, SURFACE.perch, SURFACE.ground)).toBe(false);
    // Walking along the branch into the bowl is no way; walking to the eating spot is.
    const home = world.point(SURFACE.perch, world.spot('home').u);
    expect(world.walkClear(home.x, home.y, perch.x0 + 1, perch.y0, SURFACE.perch)).toBe(false);
    expect(world.walkClear(home.x, home.y, eat.x, eat.y, SURFACE.perch)).toBe(true);
    // A body the world has put inside something may move out of it.
    const under = { x: (cup.x + cup.width + world.point(SURFACE.perch, 1).x) / 2, y: ground.y0 };
    expect(world.bodyBlocked(under.x, under.y, 'ground', SURFACE.ground)).toBe(true);
    expect(world.walkClear(under.x, under.y, under.x - 30, under.y, SURFACE.ground)).toBe(true);
  });
});

describe('the bird among its furniture (whole simulation)', () => {
  it('a place it can walk to is walked to: no taking wing for a few steps beside the furniture', () => {
    const sim = newSim(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    // The test reaches into the simulation to put the bird somewhere and to give it a place to go to.
    const inner = sim as unknown as { world: World; brain: { goTo(target: Target): void } };
    const world = inner.world;
    const ground = world.surface(SURFACE.ground) as { y0: number };
    const perch = world.surface(SURFACE.perch) as { x0: number; x1: number };
    // On the floor just to the right of the furniture, where a body first fits.
    let x = perch.x1;
    while (world.bodyBlocked(x, ground.y0, 'ground', SURFACE.ground)) x += 1;
    world.placeBird(SURFACE.ground, world.uAt(SURFACE.ground, x + 2), -1);
    const from = world.state.bird.x;
    // It wants to the floor under the middle of the branch: no body fits there, the nearest free
    // floor in steps along it lies on the far side of the furniture, and from here no flight a
    // bird can fly rises over the furniture.
    const under = { surfaceId: SURFACE.ground, u: world.uAt(SURFACE.ground, (perch.x0 + perch.x1) / 2) };
    const wanted = world.freeTarget(under);
    expect(wanted).not.toBeNull();
    const far = world.point(SURFACE.ground, wanted?.u ?? 0);
    expect(far.x).toBeLessThan(perch.x0);
    expect(world.flightClear(from, ground.y0 - world.centreHeight, wanted as Target)).toBe(false);
    const flights = sim.getStats().flights;
    inner.brain.goTo(under);
    const travel = (sim.getState().behaviour as { travel: { legs: Array<{ kind: string; sb: string; ub: number }> } | null }).travel;
    expect(travel?.legs.map((l) => l.kind)).toEqual(['walk']);
    const to = world.point(SURFACE.ground, travel?.legs[0]?.ub ?? 0);
    expect(to.x).toBeGreaterThan(perch.x1);
    let inside = 0;
    const way = (): string => JSON.stringify((sim.getState().behaviour as { travel: { legs: unknown[] } | null }).travel?.legs ?? null);
    const walking = way();
    let prevX = sim.snapshot().bird.x;
    let reached = false;
    for (let i = 0; i < 30 * 20; i++) {
      sim.advanceSim(1 / 30);
      const snap = sim.snapshot();
      if (insideThing(snap) !== null) inside++;
      if (snap.bird.mode === 'ground' && Math.abs(snap.bird.x - to.x) < 0.5) {
        reached = true;
        break;
      }
      // The bird was eating; since 11 Dec 2026 eating ends where no bowl is under the beak, so on
      // arrival it may go on to something else within the same step. It reached the place when
      // this step took it past it on foot.
      if (way() !== walking) {
        reached = snap.bird.mode === 'ground' && (prevX - to.x) * (snap.bird.x - to.x) <= 0;
        break;
      }
      prevX = snap.bird.x;
    }
    expect(inside).toBe(0);
    expect(reached).toBe(true);
    expect(sim.getStats().flights).toBe(flights);
    console.log(`floor beside the furniture: from x ${from.toFixed(0)} it wanted x ${far.x.toFixed(0)} beyond the furniture; walked ${Math.abs(to.x - from).toFixed(0)} DIP to x ${to.x.toFixed(0)}, no flight`);
  });

  // Each of the two birds in a test of its own since 24 Dec 2026 (one after the other they took 217 to 270 s of the 240 there
  // were on a busy machine); what is asked of each bird is the same.
  for (const seed of [51, 7]) {
    it(`eight hours by itself, seed ${seed}: never inside the branch, a bowl or the toy; never held up; fed and watered`, () => {
      const sim = newSim(seed);
      // The night is slept through first: the eight hours are the morning and the middle of the day.
      sim.advanceSim(7 * 3600, { coarse: true });
      const before = sim.getState().world as WorldState;
      const food0 = before.foodCup.food.reduce((g, f) => g + f.grams, 0);
      const water0 = before.waterCup.waterMl;
      let inside: string | null = null;
      let stuckAir = 0;
      let air = 0;
      let balk = 0;
      let at = 0;
      let flights = 0;
      let wasFlying = false;
      let ground = 0;
      const STEP = 1 / 30;
      for (let t = 0; t < 8 * 3600 && inside === null; t += STEP) {
        sim.advanceSim(STEP);
        const s = sim.snapshot();
        inside = insideThing(s);
        at = t;
        const flying = s.bird.mode === 'flying';
        if (flying && !wasFlying) flights++;
        wasFlying = flying;
        if (s.bird.surfaceId === SURFACE.ground) ground += STEP;
        air = s.bird.surfaceId === null ? air + STEP : 0;
        stuckAir = Math.max(stuckAir, air);
        if (s.behaviour.phase === 'balk') balk += STEP;
      }
      expect(inside === null ? '' : `${inside} at ${at.toFixed(1)} s`).toBe('');
      const after = sim.getState().world as WorldState;
      const ate = food0 - after.foodCup.food.reduce((g, f) => g + f.grams, 0);
      const drank = water0 - after.waterCup.waterMl;
      // No flight lasts longer than a few seconds, and the bird is not left standing with nowhere to go.
      expect(stuckAir).toBeLessThan(10);
      expect(balk).toBeLessThan(60);
      expect(flights).toBeGreaterThan(5);
      expect(ground).toBeGreaterThan(0);
      expect(ate).toBeGreaterThan(3);
      expect(drank).toBeGreaterThan(1);
      console.log(`eight hours among its own furniture, checked 30 times a second, seed ${seed}: flights ${flights}, longest time in the air ${stuckAir.toFixed(1)} s, on the ground ${(ground / 60).toFixed(1)} min, stood with nowhere to go ${balk.toFixed(0)} s, ate ${ate.toFixed(1)} g, drank ${drank.toFixed(1)} mL`);
    }, 240_000);
  }
});
