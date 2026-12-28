/**
 * Living beside another bird: its body is solid (this bird's body never comes to lie inside
 * it, whatever this bird is doing), its branch and the nest's twig are places in the room, a
 * taken place is not a place to go to, and a branch that is withdrawn leaves the bird in the
 * air. Nothing here checks what the bird chooses, only what the room allows.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBody, OutsidePerch, SimState, Snapshot } from '../../src/core/types';
import { bodyBox, boxesOverlap } from '../../src/core/world/body';
import { advanceTravel, beginTravel, legRemaining, planFlight, travelPhaseEnd, wayVelocity } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { Target, Travel, WorldState } from '../../src/core/world/types';
import { OUTSIDE_PREFIX, World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const TICK_S = P('sim.motionTickMs') / 1000;
/** The neighbour as it sat on the real desktop on 9 December 2026 (physical pixels, scale 1). */
const NEIGHBOUR: OutsideBody = { id: 'neighbour', x: 1335, y: 796, width: 204, height: 236 };
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const TWIG: OutsidePerch = { id: 'nest-twig', x0: 60, y0: 953, x1: 103, y1: 954 };
const BRANCH_ID = `${OUTSIDE_PREFIX}branch`;

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return sim;
}

/**
 * Lets the bird live on until it stands and looks about with nothing on its way. The scenes
 * below put the bird somewhere and give it a place to go to; they must not hang on what a bird
 * happens to be doing at seven in the morning (since 10 December 2026 the decision circuit ends
 * the sitting actions, and bird 51 is in the middle of a meal at that hour).
 */
function atRest(sim: Simulation): void {
  for (let i = 0; i < 3600 * 4; i++) {
    const b = sim.snapshot().behaviour;
    // While it is on a way the phase carries the leg's name.
    if (b.id === 'perchIdle' && b.phase === 'look') return;
    sim.advanceSim(0.25);
  }
  throw new Error('the bird never stood and looked about');
}

function newWorld(): World {
  const sim = newSim();
  return new World(structuredClone(sim.getState().world) as WorldState, LEN);
}

const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

const inside = (s: Snapshot, body: OutsideBody): boolean => boxesOverlap(bodyBox(s.bird), body);

describe('what is around the bird', () => {
  it('takes in bodies and branches of the room and leaves out what is broken, outside or too short', () => {
    const world = newWorld();
    const before = world.geo.surfaces.length;
    const changed = world.setOutside(
      [NEIGHBOUR, { id: 'nan', x: Number.NaN, y: 0, width: 10, height: 10 }, { id: 'flat', x: 10, y: 10, width: 0, height: 10 }, { id: 'far', x: 5000, y: 0, width: 50, height: 50 }, { id: '', x: 1, y: 1, width: 5, height: 5 }],
      [BRANCH, TWIG, { id: 'stub', x0: 500, y0: 500, x1: 510, y1: 500 }, { id: 'out', x0: 1800, y0: 900, x1: 2400, y1: 900 }, { id: 'branch', x0: 100, y0: 100, x1: 400, y1: 100 }, { id: 'back', x0: 700, y0: 300, x1: 400, y1: 310 }],
    );
    expect(changed).toBe(true);
    expect(world.outside.bodies).toEqual([NEIGHBOUR]);
    expect(world.outside.perches.map((p) => p.id)).toEqual(['branch', 'nest-twig', 'back']);
    // A branch given right to left is turned round.
    expect(world.outside.perches[2]).toEqual({ id: 'back', x0: 400, y0: 310, x1: 700, y1: 300 });
    const added = world.geo.surfaces.filter((f) => f.outside);
    expect(world.geo.surfaces.length).toBe(before + 3);
    expect(added.map((f) => f.id)).toEqual([BRANCH_ID, `${OUTSIDE_PREFIX}nest-twig`, `${OUTSIDE_PREFIX}back`]);
    expect(added.every((f) => f.kind === 'perch' && f.perchable && !f.roost)).toBe(true);
    // The same things told again change nothing; a new size of the bird keeps them.
    expect(world.setOutside([NEIGHBOUR], [BRANCH, TWIG, { id: 'back', x0: 400, y0: 310, x1: 700, y1: 300 }])).toBe(false);
    world.relayout(null, LEN);
    expect(world.surface(BRANCH_ID)?.outside).toBe(true);
    // Told nothing, nothing is left.
    expect(world.setOutside([], [])).toBe(true);
    expect(world.geo.surfaces.length).toBe(before);
    expect(world.surface(BRANCH_ID)).toBeUndefined();
  });

  it('a taken place is not a place: the nearest free one beside it, or none where only the very place will do', () => {
    const world = newWorld();
    const home = world.spot('home');
    expect(world.freeTarget(home)).toBe(home);
    const at = world.point(home.surfaceId, home.u);
    const sitter: OutsideBody = { id: 'neighbour', x: at.x - 40, y: at.y - 150, width: 80, height: 200 };
    world.setOutside([sitter], []);
    const free = world.freeTarget(home);
    expect(free).not.toBeNull();
    const p = world.point(home.surfaceId, (free as { u: number }).u);
    expect(boxesOverlap(bodyBox({ x: p.x, y: p.y, mode: 'perched', lengthDip: LEN }), sitter)).toBe(false);
    // The nearest: one search step further in, the body would be inside the sitter.
    const perch = world.surface(home.surfaceId) as { x0: number; x1: number };
    const step = (perch.x1 - perch.x0) / P('world.freeSpotSteps');
    const nearer = p.x + (at.x > p.x ? step : -step);
    expect(boxesOverlap(bodyBox({ x: nearer, y: p.y, mode: 'perched', lengthDip: LEN }), sitter)).toBe(true);
    expect(world.freeTarget({ ...home, exact: true })).toBeNull();
    // The cup spots are of that kind.
    expect(world.spot('eat').exact).toBe(true);
    expect(world.spot('drink').exact).toBe(true);
  });

  it('flies over a body in the way, never through it, and lands on the branch behind it', () => {
    const world = newWorld();
    world.setOutside([NEIGHBOUR], [BRANCH]);
    // The middle of the branch is under the neighbour: the nearest free place is beside it.
    const want = world.freeTarget({ surfaceId: BRANCH_ID, u: 0.5 });
    expect(want).not.toBeNull();
    const near = want as { surfaceId: string; u: number };
    expect(world.point(BRANCH_ID, near.u).x).toBeGreaterThan(NEIGHBOUR.x + NEIGHBOUR.width);
    // Right behind the neighbour there is no room to come down; a little further along there is.
    const start = world.state.bird;
    const from = { x: start.x, y: start.y - world.centreHeight };
    expect(world.flightClear(from.x, from.y, near)).toBe(false);
    let u = near.u;
    while (u < 1 && !world.flightClear(from.x, from.y, { surfaceId: BRANCH_ID, u })) u += 1 / P('world.freeSpotSteps');
    expect(u).toBeLessThan(1);
    const to = { surfaceId: BRANCH_ID, u };
    expect(world.point(BRANCH_ID, u).x - world.point(BRANCH_ID, near.u).x).toBeLessThan(0.75 * LEN);
    // The same flight in an empty room keeps the plain low bow.
    const empty = newWorld();
    empty.setOutside([], [BRANCH]);
    const plain = beginTravel(empty, planFlight(to), 0, hooks()) as NonNullable<ReturnType<typeof beginTravel>>;
    expect(plain.levelFrom).toBeUndefined();
    const tr = beginTravel(world, planFlight(to), 0, hooks());
    expect(tr).not.toBeNull();
    const travel = tr as NonNullable<typeof tr>;
    // It climbs, flies level above the neighbour's head and comes down behind it.
    expect(travel.levelY).toBeLessThan(NEIGHBOUR.y);
    expect(travel.levelFrom).toBeGreaterThan(0);
    expect(travel.levelTo).toBeGreaterThanOrEqual(travel.levelFrom as number);
    const bird = world.state.bird;
    let done = false;
    let steps = 0;
    let highest = bird.y;
    const muscle = { flightStore: 1 };
    while (!done && steps++ < 20000) {
      const h = Math.min(1 / 120, legRemaining(travel));
      if (h > 0) advanceTravel(world, travel, h, muscle);
      expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
      expect(travel.heldS ?? 0).toBe(0);
      highest = Math.min(highest, bird.y);
      if (legRemaining(travel) <= 1e-9) done = travelPhaseEnd(world, travel, hooks());
    }
    expect(done).toBe(true);
    expect(bird.surfaceId).toBe(BRANCH_ID);
    expect(bird.mode).toBe('perched');
    // Over the neighbour's head with the whole body, and not much higher than that takes.
    const belly = highest + P('world.bodyFlightDownLen') * LEN;
    expect(belly).toBeLessThan(NEIGHBOUR.y);
    expect(NEIGHBOUR.y - belly).toBeLessThan(0.3 * LEN);
    const feet = world.point(BRANCH_ID, to.u);
    expect(bird.x).toBeCloseTo(feet.x, 6);
    expect(bird.y).toBeCloseTo(feet.y, 6);
  });

  it('a body that comes into the way stops the flight in the air instead of being flown through; without its speed it comes straight down onto what is under it', () => {
    // Before 18 Dec 2026 it stayed in the air where it had stopped (the brain then turned it to its
    // own perch or the ground, and where neither could be reached it hung there for hours).
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const travel = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as NonNullable<ReturnType<typeof beginTravel>>;
    const bird = world.state.bird;
    let wall: OutsideBody | null = null;
    let held = 0;
    let stopAt: { x: number; t: number } | null = null;
    let t = 0;
    let done = false;
    const muscle = { flightStore: 1 };
    for (let i = 0; i < 4000 * 4 && !done; i++) {
      const h = Math.min(1 / 120, legRemaining(travel));
      const before = { x: bird.x, y: bird.y };
      if (h > 0) advanceTravel(world, travel, h, muscle);
      t += h;
      if (wall) {
        expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
        if ((travel.heldS ?? 0) > 0 && travel.sinking !== true) {
          expect(bird.x).toBe(before.x);
          expect(bird.y).toBe(before.y);
          held = Math.max(held, travel.heldS ?? 0);
          if (stopAt === null) stopAt = { x: bird.x, t };
        }
        // Coming down it goes straight down: where it stopped, never sideways, never up.
        if (travel.sinking === true) {
          expect(bird.x).toBe(before.x);
          expect(bird.y).toBeGreaterThanOrEqual(before.y);
        }
      } else if (travel.phase === 'cruise') {
        // A wall of a body from the top of the room to the bottom, a little ahead.
        wall = { id: 'neighbour', x: bird.x + 150, y: 0, width: 60, height: 1032 };
        world.setOutside([wall], [BRANCH]);
      }
      if (legRemaining(travel) <= 1e-9) done = travelPhaseEnd(world, travel, hooks());
    }
    expect(wall).not.toBeNull();
    expect(held).toBeGreaterThan(0);
    expect(stopAt).not.toBeNull();
    // It did not stay in the air: its feet are on a surface right under where it stopped.
    expect(done).toBe(true);
    expect(bird.mode).not.toBe('flying');
    expect(bird.surfaceId).not.toBeNull();
    expect(bird.x).toBeCloseTo((stopAt as { x: number }).x, 6);
    expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
    // No longer than holding its height and the fall through the whole room at its sinking speed.
    const most = P('flight.anaerobicHoverS') + ROOMS[0]!.heightDip / (P('flight.sinkMps') * world.dipPerM) + 0.5;
    expect(t - (stopAt as { t: number }).t).toBeLessThanOrEqual(most);
  });
});

describe('the bird beside a neighbour (whole simulation)', () => {
  it('told nothing is around, it lives exactly as if it had not been told', () => {
    const a = newSim(33);
    const b = newSim(33);
    for (let i = 0; i < 240; i++) {
      a.advanceSim(15);
      b.command({ type: 'outside', room: 'main', bodies: [], perches: [] });
      b.advanceSim(15);
    }
    expect(JSON.stringify(b.getState())).toBe(JSON.stringify(a.getState()));
  });

  it('ten hours beside a sitting neighbour: never inside its body, on its branch and on the nest twig at times, fed and watered', () => {
    const sim = newSim(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    sim.command({ type: 'outside', room: 'main', bodies: [NEIGHBOUR], perches: [BRANCH, TWIG] });
    const stood: Record<string, number> = {};
    let overlaps = 0;
    let stuckAir = 0;
    let air = 0;
    let balks = 0;
    const start = sim.getState().world as WorldState;
    const food0 = start.foodCup.food.reduce((g, f) => g + f.grams, 0);
    const water0 = start.waterCup.waterMl;
    for (let i = 0; i < 10 * 3600 * 4; i++) {
      sim.advanceSim(0.25);
      const s = sim.snapshot();
      const on = s.bird.surfaceId ?? 'air';
      stood[on] = (stood[on] ?? 0) + 1;
      if (inside(s, NEIGHBOUR)) overlaps++;
      air = s.bird.surfaceId === null ? air + 1 : 0;
      stuckAir = Math.max(stuckAir, air);
      if (s.behaviour.phase === 'balk') balks++;
    }
    expect(overlaps).toBe(0);
    // No flight lasts longer than a few seconds.
    expect(stuckAir * 0.25).toBeLessThan(10);
    expect(stood[BRANCH_ID] ?? 0).toBeGreaterThan(0);
    expect(stood[`${OUTSIDE_PREFIX}nest-twig`] ?? 0).toBeGreaterThan(0);
    expect(stood['stand-perch'] ?? 0).toBeGreaterThan(0);
    // The neighbour sits far from the cups: nothing kept the bird from them.
    const end = sim.getState().world as WorldState;
    expect(end.foodCup.food.reduce((g, f) => g + f.grams, 0)).toBeLessThan(food0);
    expect(end.waterCup.waterMl).toBeLessThan(water0);
    expect(balks * 0.25).toBeLessThan(600);
  }, 120_000);

  it('where no flight can end at the very place it needs, it comes down where a bird can and walks the rest', () => {
    const sim = newSim(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    atRest(sim);
    sim.command({ type: 'outside', room: 'main', bodies: [NEIGHBOUR], perches: [BRANCH, TWIG] });
    // The test reaches into the simulation to put the bird somewhere and to give it a place to go to;
    // which place a bird wants is not what is tested here, only the way the room leaves it.
    const inner = sim as unknown as { world: World; brain: { goTo(target: Target): void } };
    const travelNow = (): Travel | null => (sim.getState().behaviour as { travel: Travel | null }).travel;
    const world = inner.world;
    const fromX = NEIGHBOUR.x + NEIGHBOUR.width + 0.95 * LEN;
    const bird = world.state.bird;
    // On the neighbour's branch, beyond the neighbour: the drinking place lies on the other side of it.
    world.placeBird(BRANCH_ID, world.uAt(BRANCH_ID, fromX), -1);
    const drink = world.spot('drink');
    const at = world.point(drink.surfaceId, drink.u);
    expect(at.x).toBeLessThan(NEIGHBOUR.x);
    // Straight to the drinking place it would have to drop from above the neighbour's head steeper than a bird flies.
    expect(world.flightClear(bird.x, bird.y - world.centreHeight, drink)).toBe(false);
    inner.brain.goTo(drink);
    const travel = travelNow();
    expect(travel?.legs.map((l) => l.kind)).toEqual(['fly', 'sidestep']);
    expect(travel?.legs.map((l) => l.sb)).toEqual(['stand-perch', 'stand-perch']);
    const down = world.point('stand-perch', travel?.legs[0]?.ub ?? 0);
    expect(down.x).toBeLessThan(at.x);
    let overlaps = 0;
    let arrived = false;
    let flew = false;
    for (let i = 0; i < 60 * 30 && !arrived; i++) {
      sim.advanceSim(1 / 30);
      const s = sim.snapshot();
      if (inside(s, NEIGHBOUR)) overlaps++;
      if (s.bird.mode === 'flying') flew = true;
      arrived = s.bird.surfaceId === 'stand-perch' && Math.abs(s.bird.x - at.x) < 0.5 && travelNow() === null;
    }
    expect(overlaps).toBe(0);
    expect(flew).toBe(true);
    expect(arrived).toBe(true);
    console.log(`from the neighbour's branch (x ${fromX.toFixed(0)}) to the drinking place (x ${at.x.toFixed(0)}): came down at x ${down.x.toFixed(0)} and walked ${(at.x - down.x).toFixed(0)} DIP`);
  });

  it('too close behind the neighbour to rise over it: it steps aside first, comes down near the place it needs and walks the rest', () => {
    const sim = newSim(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    atRest(sim);
    sim.command({ type: 'outside', room: 'main', bodies: [NEIGHBOUR], perches: [BRANCH, TWIG] });
    const inner = sim as unknown as { world: World; brain: { goTo(target: Target): void } };
    const travelNow = (): Travel | null => (sim.getState().behaviour as { travel: Travel | null }).travel;
    const world = inner.world;
    // Where the bird stood for 37 minutes without a way before this was mended (x 1650).
    const fromX = 1650;
    const bird = world.state.bird;
    world.placeBird(BRANCH_ID, world.uAt(BRANCH_ID, fromX), -1);
    const drink = world.spot('drink');
    const at = world.point(drink.surfaceId, drink.u);
    expect(world.flightClear(bird.x, bird.y - world.centreHeight, drink)).toBe(false);
    inner.brain.goTo(drink);
    const travel = travelNow();
    expect(travel?.legs.map((l) => l.kind)).toEqual(['sidestep', 'fly', 'sidestep']);
    expect(travel?.legs.map((l) => l.sb)).toEqual([BRANCH_ID, 'stand-perch', 'stand-perch']);
    const aside = world.point(BRANCH_ID, travel?.legs[0]?.ub ?? 0);
    const down = world.point('stand-perch', travel?.legs[1]?.ub ?? 0);
    // Away from the neighbour, not towards it.
    expect(aside.x).toBeGreaterThan(fromX);
    let overlaps = 0;
    let arrived = false;
    for (let i = 0; i < 60 * 30 && !arrived; i++) {
      sim.advanceSim(1 / 30);
      const s = sim.snapshot();
      if (inside(s, NEIGHBOUR)) overlaps++;
      arrived = s.bird.surfaceId === 'stand-perch' && Math.abs(s.bird.x - at.x) < 0.5 && travelNow() === null;
    }
    expect(overlaps).toBe(0);
    expect(arrived).toBe(true);
    console.log(`from x ${fromX} on the neighbour's branch: stepped aside to x ${aside.x.toFixed(0)}, came down at x ${down.x.toFixed(0)}, walked ${Math.abs(at.x - down.x).toFixed(0)} DIP to the drinking place (x ${at.x.toFixed(0)})`);
  });

  it('a neighbour sitting at the food cup keeps the bird from the cup, and the bird from being inside it', () => {
    const sim = newSim(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    atRest(sim);
    let snap = sim.snapshot();
    const cup = snap.props.find((p) => p.kind === 'foodCup') as { x: number; y: number };
    const perch = snap.surfaces.find((f) => f.id === 'stand-perch') as { x0: number; y0: number };
    // On the left end of the branch, over the spot from which the cup is reached.
    const sitter: OutsideBody = { id: 'neighbour', x: perch.x0 - 20, y: perch.y0 - 190, width: 150, height: 230 };
    // The neighbour comes while the bird stands somewhere else: a bird that has just eaten may
    // still stand at the cup (16 Dec 2026: it goes where it sees its food), so wait until it has left.
    for (let i = 0; i < 240 && inside(snap, sitter); i++) {
      sim.advanceSim(30);
      atRest(sim);
      snap = sim.snapshot();
    }
    expect(cup.x).toBeLessThan(sitter.x + sitter.width);
    expect(inside(snap, sitter)).toBe(false);
    sim.command({ type: 'outside', room: 'main', bodies: [sitter], perches: [] });
    const food0 = (sim.getState().world as WorldState).foodCup.food.reduce((g, f) => g + f.grams, 0);
    let overlaps = 0;
    let balked = 0;
    let searched = 0;
    const tried = new Set<string>();
    for (let i = 0; i < 4 * 3600 * 4; i++) {
      const events = sim.advanceSim(0.25);
      for (const e of events) if (e.type === 'behaviour') tried.add(e.id);
      const s = sim.snapshot();
      if (inside(s, sitter)) overlaps++;
      if (s.behaviour.id === 'eat' && s.behaviour.phase === 'balk') balked++;
      if (s.behaviour.id === 'eat' && s.behaviour.phase === 'searchLook') searched++;
    }
    console.log(`neighbour at the food cup: eating tried, ${balked} ticks balked, ${searched} ticks looking for food elsewhere`);
    expect(overlaps).toBe(0);
    expect(tried.has('eat')).toBe(true);
    // The cup is taken: the bird did not eat there; it balked at it or looked for food elsewhere.
    // Since 16 Dec 2026 where to eat is the place circuit's choice, and it does not see a place to
    // stand where the neighbour sits, so it may not fly at the cup at all (a change of design, not
    // of the band; TEST-SONUCLARI §63).
    expect(balked + searched).toBeGreaterThan(0);
    expect((sim.getState().world as WorldState).foodCup.food.reduce((g, f) => g + f.grams, 0)).toBe(food0);
    // The neighbour leaves: the bird eats again.
    sim.command({ type: 'outside', room: 'main', bodies: [], perches: [] });
    sim.advanceSim(2 * 3600);
    expect((sim.getState().world as WorldState).foodCup.food.reduce((g, f) => g + f.grams, 0)).toBeLessThan(food0);
  }, 120_000);

  /**
   * Until 22 December 2026 the real branch was expected to be hopped onto (`hop:out:branch`): the hop of that time
   * was a drawn arc that asked nothing of the legs. Since the legs push the body (hop.ts), the 0.116 m straight up
   * onto it ask 5.48 times the body's weight of them, and they have 4.2 (`hop.legPeakBw`): it goes by air. This
   * expectation was changed after the result had been seen (23 December 2026).
   */
  // One test for each of the three branches since 24 Dec 2026 (§308; the nine scenes in one took 118 s of the 120 there are); what is asked of each scene is the same.
  for (const which of ['short', 'real', 'low']) it(`a branch that comes to lie where the bird stands pushes it out (${which}): on foot where the floor is free, else up onto the wood, with its legs where they can and by air where they cannot`, () => {
    const lines: string[] = [];
    /** A short branch with free floor at its right end, the neighbour's real one, which closes the floor in, and that one as low as the legs can take the bird. */
    const SHORT: OutsidePerch = { id: 'branch', x0: 1380, y0: 954, x1: 1560, y1: 954 };
    const LOW_M = 0.065;
    const low = (LOW_M * LEN) / P('world.bodyLengthM');
    const LOW: OutsidePerch = { ...BRANCH, y0: ROOMS[0]!.heightDip - 4 - low, y1: ROOMS[0]!.heightDip - 4 - low };
    const WAY: Record<string, string> = { short: 'walk:ground', real: `fly:${BRANCH_ID}`, low: `hop:${BRANCH_ID}` };
    for (const [name, branch] of [['short', SHORT], ['real', BRANCH], ['low', LOW]] as Array<[string, OutsidePerch]>) {
      if (name !== which) continue;
      for (const seed of [51, 52, 53]) {
        const sim = newSim(seed);
        sim.advanceSim(7 * 3600, { coarse: true });
        const inner = sim as unknown as { world: World };
        const world = inner.world;
        const travelNow = (): Travel | null => (sim.getState().behaviour as { travel: Travel | null }).travel;
        atRest(sim);
        // On the floor where the neighbour's branch is drawn while its program runs (the real desktop,
        // 10 December 2026, 15:04: that program came back and its branch lay across the bird).
        world.placeBird('ground', world.uAt('ground', 1485), 1);
        const from = { ...world.state.bird };
        expect(world.bodyBlocked(from.x, from.y, 'ground', 'ground')).toBe(false);

        // The other bird's body is not wood: nothing here moves the bird because of it.
        sim.command({ type: 'outside', room: 'main', bodies: [{ id: 'neighbour', x: from.x - 60, y: from.y - 200, width: 120, height: 200 }], perches: [] });
        expect(travelNow()).toBeNull();
        // A branch high above its head is not in its body either.
        sim.command({ type: 'outside', room: 'main', bodies: [], perches: [{ ...branch, y0: 600, y1: 600 }] });
        expect(world.bodyBlocked(from.x, from.y, 'ground', 'ground', true)).toBe(false);
        expect(travelNow()).toBeNull();
        expect(sim.snapshot().bird.x).toBeCloseTo(from.x, 6);

        sim.command({ type: 'outside', room: 'main', bodies: [], perches: [branch] });
        expect(world.bodyBlocked(from.x, from.y, 'ground', 'ground', true)).toBe(true);
        const legs = travelNow()?.legs.map((l) => `${l.kind}:${l.sb}`);
        expect(legs, `${name}, seed ${seed}`).toEqual([WAY[name]]);
        let push = 0;
        if (name !== 'short') {
          // What the legs would have to give for the hop between the same two ends decides which it is.
          const top = world.point(BRANCH_ID, (travelNow() as Travel).legs[0]!.ub);
          const hop = world.hopOf(from.x, from.y, top.x, top.y, 'ground', BRANCH_ID);
          push = hop.push.peak;
          if (name === 'real') expect(push).toBeGreaterThan(P('hop.legPeakBw'));
          else {
            expect(from.y - top.y).toBeLessThanOrEqual((0.07 * LEN) / P('world.bodyLengthM'));
            expect(Math.max(push, hop.land.peak)).toBeLessThanOrEqual(P('hop.legPeakBw'));
          }
        }
        // Followed until this way is over (what the bird does next is its own affair).
        const way = (t: Travel | null): string => (t ? t.legs.map((l) => `${l.kind}:${l.sb}:${l.ub}`).join('|') : '');
        const first = way(travelNow());
        let prev = sim.snapshot().bird;
        let farthest = 0;
        let frames = 0;
        let flew = false;
        // The place of the body's middle (a perched bird is told by its feet, a flying one by its middle), and the speed its way gives it, DIP/s.
        const middle = (b: { x: number; y: number; mode: string }): { x: number; y: number } => ({ x: b.x, y: b.mode === 'flying' ? b.y : b.y - world.centreHeight });
        // A hop is fastest within a step (as the legs let go), so its speed is looked at all through the step that begins now.
        const speed = (): number => {
          const tr = travelNow();
          const within = tr?.legs[tr.index]?.kind === 'hop' && tr.phase === 'move' ? 20 : 0;
          let most = 0;
          for (let i = 0; i <= within; i++) {
            const v = wayVelocity(world, tr && within > 0 ? { ...tr, t: Math.min(tr.dur, tr.t + (TICK_S * i) / within) } : tr);
            most = Math.max(most, Math.hypot(v.x, v.y));
          }
          return most * world.dipPerM;
        };
        let at = middle(prev);
        let v = speed();
        let beyond = 0;
        while (way(travelNow()) === first && frames < 60 * 30) {
          sim.advanceSim(1 / 60);
          const now = sim.snapshot().bird;
          const to = middle(now);
          const vNow = speed();
          const moved = Math.hypot(to.x - at.x, to.y - at.y);
          // It is nowhere put there: no step of the simulation is longer than its speed at that moment makes it.
          const allowed = Math.max(v, vNow) * TICK_S;
          if (moved > 1e-9) beyond = Math.max(beyond, allowed > 0 ? moved / allowed : Infinity);
          at = to;
          v = vNow;
          farthest = Math.max(farthest, Math.hypot(now.x - prev.x, now.y - prev.y));
          if (now.mode === 'flying') flew = true;
          prev = now;
          frames += 1;
        }
        expect(way(travelNow()), `${name}, seed ${seed}`).not.toBe(first);
        // Where the way ended (whatever it does next has not moved it yet).
        const end = sim.snapshot().bird;
        // It went there a step at a time (it was not put there) and stands free of all wood.
        expect(flew).toBe(name === 'real');
        // Measured: a walk 3.7 DIP per step of the simulation (50 ms).
        if (name === 'short') expect(farthest).toBeLessThan(0.15 * LEN);
        else expect(beyond, `${name}, seed ${seed}: step against speed`).toBeLessThanOrEqual(1.05);
        if (name === 'real') expect(frames / 60).toBeLessThanOrEqual(3);
        expect(world.bodyBlocked(end.x, end.y, end.mode, end.surfaceId)).toBe(false);
        if (name === 'short') {
          expect(end.surfaceId).toBe('ground');
          expect(end.x).toBeGreaterThan(SHORT.x1);
          expect(end.x - SHORT.x1).toBeLessThan(LEN);
        } else {
          // The floor under the real branch is closed in by the bird's own bowl and the wall: it ends up on the branch.
          expect(end.surfaceId).toBe(BRANCH_ID);
          expect(Math.abs(end.x - from.x)).toBeLessThan(LEN);
          expect(end.y).toBeLessThan(from.y - (name === 'real' ? 60 : low - 1));
        }
        lines.push(`${name} branch, seed ${seed}: ${legs?.[0]}, moved ${(end.x - from.x).toFixed(0)} DIP sideways and ${(from.y - end.y).toFixed(0)} up in ${(frames / 60).toFixed(2)} s, largest step in a frame ${farthest.toFixed(1)} DIP, at most ${beyond.toFixed(3)} of its speed, push of a hop ${push.toFixed(2)} of its weight`);
      }
    }
    console.log(`pushed out by a branch\n${lines.join('\n')}`);
  }, 120_000);

  it('pushed out by a branch on which the neighbour sits right above it: it still gets out, by air, and is never inside the neighbour', () => {
    const lines: string[] = [];
    for (const seed of [51, 52, 53]) {
      const sim = newSim(seed);
      sim.advanceSim(7 * 3600, { coarse: true });
      atRest(sim);
      const world = (sim as unknown as { world: World }).world;
      const travelNow = (): Travel | null => (sim.getState().behaviour as { travel: Travel | null }).travel;
      world.placeBird('ground', world.uAt('ground', 1485), 1);
      const from = { ...world.state.bird };
      // The neighbour on its branch, over the bird's head.
      const above: OutsideBody = { id: 'neighbour', x: 1383, y: BRANCH.y0 - 236, width: 204, height: 236 };
      sim.command({ type: 'outside', room: 'main', bodies: [above], perches: [BRANCH] });
      const legs = travelNow()?.legs.map((l) => `${l.kind}:${l.sb}`) ?? [];
      expect(legs.length, `seed ${seed}`).toBeGreaterThan(0);
      let prev = sim.snapshot().bird;
      let farthest = 0;
      // The neighbour's body reaches down to its branch and the bird's head up past it: the two
      // overlap from the start. What counts is that the bird leaves it and never goes back in.
      expect(inside(sim.snapshot(), above)).toBe(true);
      let leftAfter = -1;
      let backIn = 0;
      let out: Snapshot | null = null;
      let frames = 0;
      for (; frames < 20 * 20 && !out; frames++) {
        sim.advanceSim(0.05);
        const s = sim.snapshot();
        farthest = Math.max(farthest, Math.hypot(s.bird.x - prev.x, s.bird.y - prev.y));
        if (!inside(s, above) && leftAfter < 0) leftAfter = frames + 1;
        if (inside(s, above) && leftAfter >= 0) backIn++;
        prev = s.bird;
        if (s.bird.surfaceId !== null && !s.behaviour.phase.includes(':') && !world.bodyBlocked(s.bird.x, s.bird.y, s.bird.mode, s.bird.surfaceId)) out = s;
      }
      expect(out, `seed ${seed}`).not.toBeNull();
      expect(leftAfter).toBeGreaterThan(0);
      expect(backIn).toBe(0);
      // It flies or hops; it is not put somewhere else (the bound of the flight test above).
      expect(farthest).toBeLessThan(120);
      const end = (out as Snapshot).bird;
      lines.push(`seed ${seed}: ${legs.join(', ')}; out of the neighbour's body after ${(leftAfter * 0.05).toFixed(2)} s; free after ${(frames * 0.05).toFixed(2)} s on ${end.surfaceId} at x ${end.x.toFixed(0)} (from x ${from.x.toFixed(0)}), largest step ${farthest.toFixed(1)} DIP`);
    }
    console.log(`pushed out under the neighbour\n${lines.join('\n')}`);
  }, 120_000);

  it('a branch that is taken away under the bird leaves it in the air; it comes straight down onto what is under it', () => {
    // Before 18 Dec 2026 it flew from the air to its own perch or the ground (`turnBack`). Where it
    // goes once it stands again is its own affair, not this test's.
    const sim = newSim(51);
    sim.advanceSim(7 * 3600, { coarse: true });
    sim.command({ type: 'outside', room: 'main', bodies: [NEIGHBOUR], perches: [BRANCH] });
    let on = false;
    for (let i = 0; i < 10 * 3600 * 4 && !on; i++) {
      sim.advanceSim(0.25);
      const s = sim.snapshot();
      on = s.bird.surfaceId === BRANCH_ID && !s.behaviour.phase.includes(':');
    }
    expect(on).toBe(true);
    const before = sim.snapshot().bird;
    // A save taken while it stands on the neighbour's branch can be loaded where there is no neighbour.
    const saved = structuredClone(sim.getState()) as SimState;
    sim.command({ type: 'outside', room: 'main', bodies: [NEIGHBOUR], perches: [] });
    const lifted = sim.snapshot().bird;
    expect(lifted.surfaceId).toBeNull();
    expect(lifted.mode).toBe('flying');
    expect(lifted.x).toBeCloseTo(before.x, 6);
    let prev = lifted;
    let landed: Snapshot | null = null;
    let overlaps = 0;
    let t = 0;
    for (let i = 0; i < 400 && !landed; i++) {
      sim.advanceSim(0.05);
      t += 0.05;
      const s = sim.snapshot();
      if (inside(s, NEIGHBOUR)) overlaps++;
      // It comes down; it is not put somewhere else, and not sideways.
      expect(Math.hypot(s.bird.x - prev.x, s.bird.y - prev.y)).toBeLessThan(120);
      if (s.bird.surfaceId === null) expect(s.bird.x).toBeCloseTo(lifted.x, 6);
      prev = s.bird;
      if (s.bird.surfaceId !== null) landed = s;
    }
    expect(overlaps).toBe(0);
    expect(landed).not.toBeNull();
    const end = (landed as Snapshot).bird;
    // Right under where it was: the ground under the branch (nothing else lies there).
    expect(end.surfaceId).not.toBe(BRANCH_ID);
    expect(end.x).toBeCloseTo(lifted.x, 6);
    const world = (sim as unknown as { world: World }).world;
    expect(world.bodyBlocked(end.x, end.y, end.mode, end.surfaceId)).toBe(false);
    expect(t).toBeLessThanOrEqual(P('flight.anaerobicHoverS') + ROOMS[0]!.heightDip / (P('flight.sinkMps') * world.dipPerM) + 0.5);
    const again = Simulation.restore(saved, { rooms: ROOMS, tzOffsetMin: 0 });
    // Since schema 26 (§269) it is opened on the branch the save remembers, and told there is no neighbour it
    // comes down from there; before, it was put on its own perch.
    expect(again.snapshot().bird.surfaceId).toBe(BRANCH_ID);
    again.command({ type: 'outside', room: 'main', bodies: [], perches: [] });
    expect(again.snapshot().surfaces.some((f) => f.outside)).toBe(false);
    expect(again.snapshot().bird.surfaceId).toBeNull();
    expect(again.snapshot().bird.x).toBeCloseTo(before.x, 6);
    again.advanceSim(60);
  }, 120_000);
});

describe('the branch it flies to is taken away while it flies', () => {
  // §161 (18 Dec 2026): since §158 a bird braked to rest may also fly on by its own race; the title says both.
  it('it brakes in the air, its speed never vanishing at once, and comes straight down onto what is under it or flies on by its own choice', () => {
    // Before 16 Dec 2026 it turned at once and the new flight set off from rest: up to 1.53 m/s
    // lost in one 50 ms step, some 28 m/s². From 16 to 18 Dec 2026 it braked to rest and then flew
    // from the air to a place of its own (`turnBack`); now, without its speed, it comes down.
    const H = 0.05;
    const most = P('move.flightMps') / P('flight.brakeS') + P('flight.flareDecelMps2');
    let fastest = 0;
    let sank = 0;
    let newWays = 0;
    let flewOn = 0;
    for (const [fromU, toX] of [
      [0.1, 1500],
      [0.3, 1700],
      [0.5, 1850],
      [0.1, 1350],
    ] as const) {
      const sim = newSim(51);
      sim.advanceSim(9 * 3600, { coarse: true });
      sim.command({ type: 'outside', room: 'main', bodies: [], perches: [BRANCH] });
      const inner = sim as unknown as { world: World; brain: { goTo(target: Target): void; reset(events: unknown[]): void; st: { travel: Travel | null } } };
      const world = inner.world;
      const st = inner.brain.st;
      const bird = world.state.bird;
      inner.brain.reset([]);
      world.placeBird('stand-perch', fromU);
      const to = world.uAt(BRANCH_ID, toX);
      inner.brain.goTo(world.freeTarget({ surfaceId: BRANCH_ID, u: to }) ?? { surfaceId: BRANCH_ID, u: to });
      // On its way to the branch, in full flight.
      let flying = false;
      for (let k = 0; k < 400 && !flying; k++) {
        sim.advanceSim(H);
        const tr = st.travel;
        flying = tr !== null && tr.legs[tr.index]?.sb === BRANCH_ID && tr.phase === 'cruise' && tr.airS > 0.3;
      }
      expect(flying).toBe(true);
      let x = bird.x;
      let y = bird.y;
      sim.advanceSim(H);
      let v = Math.hypot(bird.x - x, bird.y - y) / H / world.dipPerM;
      fastest = Math.max(fastest, v);
      const was = st.travel as Travel;
      sim.command({ type: 'outside', room: 'main', bodies: [], perches: [] });
      let air = true;
      let prevWay: Travel | null = was;
      const waysBefore = newWays;
      let downAt: number | null = null;
      let t = 0;
      for (let k = 0; k < 400; k++) {
        x = bird.x;
        y = bird.y;
        const sinking = was.sinking === true;
        sim.advanceSim(H);
        t += H;
        const next = Math.hypot(bird.x - x, bird.y - y) / H / world.dipPerM;
        const stillAir = bird.mode === 'flying';
        // While it flies on its way (the anchor moves from the body to the feet as it lands).
        if (air && stillAir && !sinking) expect((v - next) / H).toBeLessThan(most * 1.05);
        // §160 (18 Dec 2026): a new way in the air comes only from the place circuit's race
        // (tests/unit/retarget.test.ts); before §158 no new way was chosen in the air at all
        // (`expect(st.travel).toBe(was)`). Here: whatever way it takes, the speed never jumps.
        if (stillAir && st.travel !== prevWay && st.travel !== null && st.travel.sinking !== true) newWays += 1;
        prevWay = st.travel;
        if (was.sinking === true && !sinking) {
          sank += 1;
          downAt = bird.x;
          // It came to rest, or nearly, before it came down: no more than one step of braking is left.
          expect(v).toBeLessThan(most * H * 1.05);
        }
        // Coming down it goes down, or is pushed aside by what it touches, never faster than it sinks:
        // no jump (§130).
        if (sinking && stillAir) expect(Math.hypot(bird.x - x, bird.y - y)).toBeLessThanOrEqual(P('flight.sinkMps') * world.dipPerM * H * (1 + 1e-9));
        v = next;
        air = stillAir;
        if (!stillAir) break;
      }
      expect(bird.mode).not.toBe('flying');
      expect(bird.surfaceId).not.toBeNull();
      expect(world.surface(bird.surfaceId as string)).toBeDefined();
      // §161 (18 Dec 2026): braked to rest, the bird either comes straight down or, its place circuit's race
      // having chosen, flies on from rest by its own flight (§158); before, only the first could happen.
      // Coming down, it came down where it braked (`downAt`, and no speed left when it began, above).
      const ownWay = newWays > waysBefore && downAt === null;
      if (ownWay) flewOn += 1;
      else expect(downAt).not.toBeNull();
      expect(world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)).toBe(false);
      expect(t).toBeLessThanOrEqual(P('flight.brakeS') + P('flight.anaerobicHoverS') + ROOMS[0]!.heightDip / (P('flight.sinkMps') * world.dipPerM) + 0.5 + 1);
    }
    expect(fastest).toBeGreaterThan(1);
    console.log(`branch taken away: came down ${sank} of 4, flew on by its own race ${flewOn}, new ways in the air ${newWays}`);
    // §161: each of the four ends one of the two ways (before: `expect(sank).toBe(4)`).
    expect(sank + flewOn).toBe(4);
  }, 300_000);
});

describe('the moment of seed 8 (18 Dec 2026): the neighbour walks into the way of a flight from its branch', () => {
  it('without its speed it does not hang in the air: it comes down onto the branch under it, never inside the neighbour', () => {
    // In the scripted runs of 17–18 Dec 2026 (seed 8, hour 12) Juli flew from the neighbour's branch
    // (u 0.708) towards her perch (u 0.725); the neighbour walked to the left end of its branch
    // (x 1295) across her way; she braked at x 1602 and hung in the air for 77 hours, finding no way
    // to her perch or the ground. Here the same: the neighbour steps in once she is in the air.
    const sim = newSim(8);
    sim.advanceSim(9 * 3600, { coarse: true });
    sim.command({ type: 'outside', room: 'main', bodies: [], perches: [BRANCH] });
    const inner = sim as unknown as { world: World; brain: { goTo(target: Target): void; reset(events: unknown[]): void; st: { travel: Travel | null } } };
    const world = inner.world;
    const st = inner.brain.st;
    const bird = world.state.bird;
    inner.brain.reset([]);
    world.placeBird(BRANCH_ID, 0.708, -1);
    inner.brain.goTo(world.freeTarget({ surfaceId: 'stand-perch', u: 0.725 }) ?? { surfaceId: 'stand-perch', u: 0.725 });
    let up = false;
    for (let k = 0; k < 400 && !up; k++) {
      sim.advanceSim(0.05);
      up = bird.mode === 'flying' && bird.x < 1650;
    }
    expect(up).toBe(true);
    const jako: OutsideBody = { id: 'neighbour', x: 1295, y: BRANCH.y0 + 10 - 230, width: 150, height: 230 };
    sim.command({ type: 'outside', room: 'main', bodies: [jako], perches: [BRANCH] });
    let landed: Snapshot | null = null;
    let overlaps = 0;
    let t = 0;
    let prev = sim.snapshot().bird;
    for (let k = 0; k < 2000 && !landed; k++) {
      sim.advanceSim(0.05);
      t += 0.05;
      const s = sim.snapshot();
      if (inside(s, jako)) overlaps++;
      expect(Math.hypot(s.bird.x - prev.x, s.bird.y - prev.y)).toBeLessThan(120);
      prev = s.bird;
      if (s.bird.surfaceId !== null) landed = s;
    }
    expect(overlaps).toBe(0);
    expect(landed).not.toBeNull();
    const end = (landed as Snapshot).bird;
    expect(world.bodyBlocked(end.x, end.y, end.mode, end.surfaceId)).toBe(false);
    // Its flight, the brake and the fall: well under a minute, not hours.
    expect(t).toBeLessThanOrEqual(10 + P('flight.anaerobicHoverS') + ROOMS[0]!.heightDip / (P('flight.sinkMps') * world.dipPerM) + 0.5);
    console.log(`seed 8 moment: came down on ${end.surfaceId} at x ${end.x.toFixed(1)} after ${t.toFixed(2)} s`);
  }, 120_000);
});

/**
 * §160 (18 Dec 2026): the bound on one 50 ms step of a body in the air. Coming down (or held), no further
 * than it sinks in a step (§130, as before). In its own flight, the bounds of tests/unit/flight.test.ts and
 * of the braking test above, unchanged: the speed never above `move.flightMps`, and its change from step
 * to step no more than the wings' thrust or the flare's braking (`flight.wingThrustMps2`,
 * `flight.flareDecelMps2`), or the brake before what is in the way (`move.flightMps / flight.brakeS +
 * flight.flareDecelMps2`), +5% as there. Before §158
 * the sinking bound held for the whole time in the air: the bird only ever fell.
 */
function stepBound(world: World, step: number): (d: number, tr: Travel | null) => void {
  const H = 0.05;
  // flight.test.ts (from the air: no push of the legs) and the braking test above, each as it is there.
  const most = Math.max(Math.max(P('flight.wingThrustMps2'), P('flight.flareDecelMps2')), P('move.flightMps') / P('flight.brakeS') + P('flight.flareDecelMps2'));
  let last = 0;
  return (d, tr) => {
    const v = d / H / world.dipPerM;
    if (tr === null || tr.sinking === true) expect(d).toBeLessThanOrEqual(step);
    else {
      expect(v).toBeLessThanOrEqual(P('move.flightMps') + 1e-9);
      expect(Math.abs(v - last) / H).toBeLessThan(most * 1.05);
    }
    last = v;
  };
}

describe('the moment of seed 1 (18 Dec 2026): coming down at the end of the perch beside the neighbour', () => {
  // §160 (18 Dec 2026): before §158 the world pushed it off to the side first; now it is held where it
  // touches and goes on by its own flight (the place circuit's race). Title and step bound follow.
  // §199, §202 (22 Dec 2026): the feet are a span, not a point. The rim of the water bowl begins 7 DIP beside
  // her middle and lies 9 DIP higher than the perch, so her toes meet the rim first and she stands on it.
  it('its feet come down on the first thing under them and its standing body never goes into the neighbour: held where it touches, it goes on by its own flight', () => {
    // In the scripted runs of 18 Dec 2026 (seed 1, hour 0.53) Juli lost her speed in the air over
    // the right end of her perch (x 1214, y 855), the neighbour standing at x 1323 on its branch.
    // She came down onto the perch, and her standing body, taller and longer than in the air, went
    // into the neighbour's. Here the same moment.
    const sim = newSim(1);
    const jako: OutsideBody = { id: 'neighbour', x: 1323, y: BRANCH.y0 + 10 - 230, width: 150, height: 230 };
    sim.command({ type: 'outside', room: 'main', bodies: [jako], perches: [BRANCH] });
    const inner = sim as unknown as { world: World; brain: { comeDown(): void; reset(events: unknown[]): void; st: { travel: Travel | null } } };
    const world = inner.world;
    const bird = world.state.bird;
    inner.brain.reset([]);
    bird.mode = 'flying';
    bird.surfaceId = null;
    bird.x = 1214;
    bird.y = 855.38;
    bird.facing = 1;
    expect(world.bodyBlocked(bird.x, bird.y, bird.mode, null)).toBe(false);
    inner.brain.comeDown();
    const step = P('flight.sinkMps') * world.dipPerM * 0.05 * (1 + 1e-9);
    const flightStep = stepBound(world, step);
    let t = 0;
    let blocked = 0;
    let landed = false;
    for (let k = 0; k < 2000 && !landed; k++) {
      const x0 = bird.x, y0 = bird.y;
      sim.advanceSim(0.05);
      t += 0.05;
      if (world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)) blocked++;
      if (bird.surfaceId === null) flightStep(Math.hypot(bird.x - x0, bird.y - y0), inner.brain.st.travel);
      landed = bird.surfaceId !== null;
    }
    expect(landed).toBe(true);
    expect(blocked).toBe(0);
    expect(bird.surfaceId).toBe('rim-water');
    expect(t).toBeLessThanOrEqual(ROOMS[0]!.heightDip / (P('flight.sinkMps') * world.dipPerM) + 0.5);
    console.log(`seed 1 moment: stood on ${bird.surfaceId} at x ${bird.x.toFixed(1)} after ${t.toFixed(2)} s`);
  }, 60_000);
});

describe('the moment of seed 2 (18 Dec 2026): coming down with a bowl under one wing and the neighbour beside', () => {
  // §160 (18 Dec 2026): before §158 the world pushed it off the bowl to the side; now it is held where it
  // touches and goes on by its own flight. Title and step bound follow.
  it('it goes off the bowl one way only, never back and forth, and stands within the time of a fall', () => {
    // In the scripted runs of 18 Dec 2026 (seed 2, hour 74.1) Juli lost her speed in the air at
    // x 1324, y 875, the water bowl under one wing and the neighbour at x 1426. Pushed off the bowl
    // to the right she would go into the neighbour; to the left, the next step the right was the
    // shorter way again: she shook from side to side for 55 s. Here the same moment.
    const sim = newSim(2);
    const jako: OutsideBody = { id: 'neighbour', x: 1425.8, y: BRANCH.y0 + 10 - 230, width: 150, height: 230 };
    sim.command({ type: 'outside', room: 'main', bodies: [jako], perches: [BRANCH] });
    const inner = sim as unknown as { world: World; brain: { comeDown(): void; reset(events: unknown[]): void; st: { travel: Travel | null } } };
    const world = inner.world;
    const bird = world.state.bird;
    inner.brain.reset([]);
    bird.mode = 'flying';
    bird.surfaceId = null;
    bird.x = 1323.77;
    bird.y = 874.81;
    bird.facing = 1;
    expect(world.bodyBlocked(bird.x, bird.y, bird.mode, null)).toBe(false);
    inner.brain.comeDown();
    const step = P('flight.sinkMps') * world.dipPerM * 0.05 * (1 + 1e-9);
    const flightStep = stepBound(world, step);
    let t = 0;
    let blocked = 0;
    let turns = 0;
    let lastDx = 0;
    let landed = false;
    for (let k = 0; k < 2000 && !landed; k++) {
      const x0 = bird.x, y0 = bird.y;
      sim.advanceSim(0.05);
      t += 0.05;
      if (world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId)) blocked++;
      landed = bird.surfaceId !== null;
      if (landed) break;
      flightStep(Math.hypot(bird.x - x0, bird.y - y0), inner.brain.st.travel);
      const dx = Math.sign(bird.x - x0);
      if (dx !== 0 && lastDx !== 0 && dx !== lastDx) turns++;
      if (dx !== 0) lastDx = dx;
    }
    expect(landed).toBe(true);
    expect(blocked).toBe(0);
    expect(turns).toBe(0);
    expect(t).toBeLessThanOrEqual(P('flight.anaerobicHoverS') + ROOMS[0]!.heightDip / (P('flight.sinkMps') * world.dipPerM) + 0.5);
    console.log(`seed 2 moment: stood on ${bird.surfaceId} at x ${bird.x.toFixed(1)} after ${t.toFixed(2)} s`);
  }, 60_000);
});
