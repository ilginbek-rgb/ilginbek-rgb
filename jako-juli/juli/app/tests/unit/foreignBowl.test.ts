/**
 * Every bowl is a bowl (16 Dec 2026): the bird's own two and the bowls another program draws are
 * seen, reached and taken from the same way, and nothing comes out of nothing.
 *
 * - world: the bowl under the beak on any branch, the amount that can leave a neighbour's bowl,
 *   what left it written down, what another bird took out of the bird's own bowl;
 * - optics (world/sight.ts bowlsSeen): one way of seeing for every bowl; the blind stretch
 *   behind the head, the rim, what stands in between;
 * - the place circuit: sight alone and need alone do not fire the food cells, the two together
 *   do; a hungry bird's race goes to where food is seen; where food was found is learned;
 * - the decision circuit: food seen pushes for eating;
 * - the books two programs keep (main/logic/took.ts) and what is read from the neighbour's file.
 *
 * Measured values are printed at the end of the run (docs/TEST-SONUCLARI.md).
 */
import { afterAll, describe, expect, it } from 'vitest';
import { DecisionCircuit } from '../../src/core/neuro/decide';
import type { DecisionTraits, DriveSignals } from '../../src/core/neuro/decide';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceSignals } from '../../src/core/neuro/place';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBowl, OutsidePerch } from '../../src/core/types';
import { bowlFields, bowlsSeen, fieldAt, lookAround } from '../../src/core/world/sight';
import type { WorldState } from '../../src/core/world/types';
import { PROP } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';
import { cupInnerHalf } from '../../src/core/world/cup';
import { buildOutside, parseNeighbour } from '../../src/main/logic/habitat';
import { TookBooks, TOOK_MAX } from '../../src/main/logic/took';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
/** The neighbour's branch and its two bowls, as Jako's file put them on 16 Dec 2026 (physical px = DIP here). */
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const FOOD: OutsideBowl = { id: 'bowl-0', kind: 'food', x: 1365.5, rimY: 973, half: 30.5, depth: 21, contentY: 980, available: 4.6, foodId: 'pellet' };
const WATER: OutsideBowl = { id: 'bowl-1', kind: 'water', x: 1807.5, rimY: 973, half: 30.5, depth: 21, contentY: 982, available: 38.3 };
/**
 * The same two bowls hung just past the ends of the branch, as the bird's own hang past the ends
 * of its stand (16 Dec 2026). Where Jako keeps them they hang under the wood, their mouths below
 * its top: a head above the branch does not get into them, the neck would go through the wood.
 */
const FOOD_END: OutsideBowl = { ...FOOD, x: BRANCH.x0 - 35 };
const WATER_END: OutsideBowl = { ...WATER, x: BRANCH.x1 + 35 };

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return sim;
}

function newWorld(bowls: OutsideBowl[] = [FOOD, WATER]): World {
  const world = new World(structuredClone(newSim().getState().world) as WorldState, LEN);
  world.setOutside(
    bowls.map((b) => ({ id: b.id, x: b.x - b.half, y: b.rimY - 11, width: 2 * b.half, height: b.depth + 11, thing: true })),
    [BRANCH],
    bowls,
  );
  return world;
}

/** Puts the bird on the neighbour's branch with its feet at `x`, facing `facing`. */
function onBranch(world: World, x: number, facing: 1 | -1): void {
  const id = 'out:branch';
  world.placeBird(id, world.uAt(id, x), facing);
}

describe('the bowl under the beak, whoever draws it', () => {
  it('on the neighbour\'s branch the beak gets into the neighbour\'s bowl, the same way as into its own', () => {
    const world = newWorld([FOOD_END, WATER_END]);
    onBranch(world, FOOD_END.x + 0.4 * LEN, -1);
    const bowl = world.beakBowl('food');
    expect(bowl?.id).toBe('out:bowl-0');
    // Inside the bowl where the beak comes down, beakDownAheadLen ahead of the feet (18 Dec 2026, §123), not the middle of the mouth.
    const inner = cupInnerHalf(FOOD_END.half, FOOD_END.depth, (FOOD_END.contentY as number) - FOOD_END.rimY);
    const down = FOOD_END.x + 0.4 * LEN - P('world.beakDownAheadLen') * LEN;
    expect(world.beakPoint('food', 'take')).toEqual({ x: Math.min(FOOD_END.x + inner, Math.max(FOOD_END.x - inner, down)), y: FOOD_END.contentY });
    expect(world.beakPoint('food', 'look')).toEqual({ x: FOOD_END.x, y: FOOD_END.rimY });
    // Turned away from it, or out of reach: none.
    onBranch(world, FOOD_END.x + 0.4 * LEN, 1);
    expect(world.beakBowl('food')).toBeNull();
    onBranch(world, FOOD_END.x + 0.7 * LEN, -1);
    expect(world.beakBowl('food')).toBeNull();
    // Where Jako hangs them, under the wood: from nowhere on the branch (16 Dec 2026, the user saw
    // the head go into the branch).
    const under = newWorld();
    for (const b of [FOOD, WATER]) {
      for (let x = BRANCH.x0; x <= BRANCH.x1; x += 4) {
        for (const facing of [1, -1] as const) {
          onBranch(under, x, facing);
          // (Its own water bowl, past the end of its own stand, is in reach from the left end.)
          expect(under.beakBowl(b.kind)?.id, `${b.id} from x ${x} facing ${facing}`).not.toBe(`out:${b.id}`);
        }
      }
    }
    // Its own bowl, from its own branch, as before.
    const own = newWorld([]);
    const t = own.spot('eat');
    own.placeBird(t.surfaceId, t.u, -1);
    expect(own.beakBowl('food')?.id).toBe(PROP.foodCup);
  });

  it('in front of the neighbour\'s bowl the beak has a place to go: no lean without a goal (feeding.ts `unaimed` is 0)', () => {
    // feeding.ts `unaimed` gives 1, and the pose then leans by itself, when `world.beakPoint(kind, 'look')`
    // is null. Before 16 Dec it was null at every bowl but the bird's own two.
    // The bowls past the ends of the branch, each faced from the branch (16 Dec 2026).
    const world = newWorld([FOOD_END, WATER_END]);
    for (const [bowl, toward] of [[FOOD_END, -1], [WATER_END, 1]] as const) {
      for (const facing of [toward] as const) {
        let reached = 0;
        let unaimedThere = 0;
        let places = 0;
        for (let d = 0; d <= LEN; d += 2) {
          onBranch(world, bowl.x - facing * d, facing);
          // Past the end of the branch the feet stay at its end: not this distance.
          if (Math.abs(world.state.bird.x - (bowl.x - facing * d)) > 1) continue;
          places += 1;
          const at = world.beakBowl(bowl.kind);
          const look = world.beakPoint(bowl.kind, 'look');
          // The goal and the bowl come together: a bowl under the beak always gives a place to look.
          expect(look === null, `${bowl.id} facing ${facing} at ${d}`).toBe(at === null);
          if (at?.id !== 'out:' + bowl.id) continue;
          reached += 1;
          if (look === null) unaimedThere += 1;
          expect(look).toEqual({ x: bowl.x, y: bowl.rimY });
        }
        expect(reached, `${bowl.id} facing ${facing}`).toBeGreaterThan(5);
        expect(unaimedThere).toBe(0);
        measured.push(`in front of ${bowl.id} facing ${facing}: the beak reaches it from ${reached} of ${places} places 0-${LEN} px away on the branch, unaimed at none`);
      }
    }
  });

  it('no more leaves the neighbour\'s bowl than can; what leaves is written down; its own bowls stay as they are', () => {
    const world = newWorld();
    const ownFood = world.foodTotalG();
    const ownWater = world.state.waterCup.waterMl;
    expect(world.bowlFood('out:bowl-0')).toEqual([{ foodId: 'pellet', grams: 4.6 }]);
    expect(world.takeFood('out:bowl-0', 'pellet', 3).held).toBeCloseTo(3, 9);
    // A quarter of the bite crumbles: it falls back among the neighbour's food and stays its own.
    const crumbled = world.takeFood('out:bowl-0', 'pellet', 1, 0.25);
    expect(crumbled.held).toBeCloseTo(0.75, 9);
    expect(crumbled.taken).toBeCloseTo(0.75, 9);
    expect(crumbled.crumbs).toBe(0);
    expect(world.takeFood('out:bowl-0', 'pellet', 3).held).toBeCloseTo(0.85, 9);
    expect(world.takeFood('out:bowl-0', 'pellet', 3)).toEqual({ taken: 0, crumbs: 0, held: 0 });
    expect(world.takeWater('out:bowl-1', 5)).toBe(5);
    expect(world.drainTook()).toEqual([
      { bowl: 'out:bowl-0', kind: 'food', amount: expect.closeTo(4.6, 9) as unknown as number },
      { bowl: 'out:bowl-1', kind: 'water', amount: 5 },
    ]);
    expect(world.drainTook()).toEqual([]);
    expect(world.foodTotalG()).toBe(ownFood);
    expect(world.state.waterCup.waterMl).toBe(ownWater);
    // Its own bowl: the crumbs lie in it as debris.
    const debris = world.state.foodCup.debrisG;
    const own = world.takeFood(PROP.foodCup, world.state.foodCup.food[0]?.foodId ?? '', 0.4, 0.25);
    expect(own.taken).toBeCloseTo(0.4, 12);
    expect(own.crumbs).toBeCloseTo(0.1, 12);
    expect(own.held).toBeCloseTo(0.3, 12);
    expect(world.state.foodCup.debrisG).toBeCloseTo(debris + 0.1, 12);
    expect(world.foodTotalG()).toBeCloseTo(ownFood - 0.4, 9);
  });

  it('while the owner does not take account, nothing leaves its bowl', () => {
    const world = newWorld([{ ...FOOD, available: 0 }, { ...WATER, available: 0 }]);
    expect(world.bowlFood('out:bowl-0')).toEqual([]);
    expect(world.takeFood('out:bowl-0', 'pellet', 1).held).toBe(0);
    expect(world.takeWater('out:bowl-1', 1)).toBe(0);
    expect(world.drainTook()).toEqual([]);
  });

  it('what another bird took out of the bird\'s own bowl leaves it', () => {
    const sim = newSim();
    const ws = (): WorldState => sim.getState().world as WorldState;
    const before = ws().waterCup.waterMl;
    expect(sim.command({ type: 'takenByOther', kind: 'water', amount: 2.5 }).ok).toBe(true);
    expect(ws().waterCup.waterMl).toBeCloseTo(before - 2.5, 9);
    const food = ws().foodCup.food.reduce((a, f) => a + f.grams, 0);
    sim.command({ type: 'takenByOther', kind: 'food', amount: 1 });
    expect(ws().foodCup.food.reduce((a, f) => a + f.grams, 0)).toBeCloseTo(food - 1, 9);
    expect(sim.command({ type: 'takenByOther', kind: 'water', amount: -1 }).ok).toBe(false);
  });
});

describe('seeing what is in a bowl (one way for every bowl)', () => {
  it('a bowl ahead is seen; behind the head it is not; the same bowl at the same place is seen the same, whoever draws it', () => {
    const world = newWorld();
    onBranch(world, FOOD.x + 0.4 * LEN, -1);
    const ahead = bowlsSeen(world).find((b) => b.bowl.id === 'out:bowl-0')?.seen ?? 0;
    expect(ahead).toBeGreaterThan(0);
    // A bowl another program draws exactly where the bird's own food bowl is, with the same food
    // in it, is seen exactly as much.
    const own = newWorld([]);
    const cup = own.bowls().find((b) => b.id === PROP.foodCup);
    if (!cup) throw new Error('no food bowl');
    const twin = newWorld([]);
    twin.setOutside([], [], [{ id: 'twin', kind: 'food', x: cup.x, rimY: cup.rimY, half: cup.half, depth: cup.depth, contentY: cup.contentY, available: 1 }]);
    for (const [spot, facing] of [['home', -1], ['eat', -1], ['home', 1]] as const) {
      const t = twin.spot(spot);
      twin.placeBird(t.surfaceId, t.u, facing);
      const seen = bowlsSeen(twin);
      const a = seen.find((b) => b.bowl.id === PROP.foodCup)?.seen ?? -1;
      const b = seen.find((x) => x.bowl.id === 'out:twin')?.seen ?? -2;
      measured.push(`${spot} facing ${facing}: own food bowl seen ${a.toFixed(3)}, the same bowl drawn by another ${b.toFixed(3)}`);
      expect(b).toBe(a);
    }
    measured.push(`seen from the neighbour's branch: ${ahead.toFixed(3)}`);
  });

  it('nothing is seen of an empty bowl, from below the rim, or through something solid', () => {
    const empty = newWorld([{ ...FOOD, contentY: null }]);
    onBranch(empty, FOOD.x + 0.4 * LEN, -1);
    expect(bowlsSeen(empty).find((b) => b.bowl.id === 'out:bowl-0')?.seen).toBe(0);
    // From the ground: with the bowl where Jako keeps it the eye of a bird on the floor is above its
    // rim (the floor is 1032, the rim 973) and does see in; with the same bowl 300 px higher the eye
    // is below the rim and sees none of the food.
    const ground = newWorld();
    ground.placeBird('ground', ground.uAt('ground', FOOD.x + 2 * LEN), -1);
    const eyeY = ground.eye().y;
    expect(eyeY).toBeLessThan(FOOD.rimY);
    const high = { ...FOOD, rimY: FOOD.rimY - 300, contentY: (FOOD.contentY ?? 0) - 300 };
    const world = newWorld([high]);
    world.placeBird('ground', world.uAt('ground', FOOD.x + 2 * LEN), -1);
    expect(world.eye().y).toBeGreaterThan(high.rimY);
    expect(bowlsSeen(world).find((b) => b.bowl.id === 'out:bowl-0')?.seen).toBe(0);
    // A wall of wood between the eye and the bowl.
    const hidden = newWorld();
    hidden.setOutside([{ id: 'board', x: FOOD.x + 0.15 * LEN, y: 700, width: 8, height: 400, thing: true }], [BRANCH], [FOOD]);
    onBranch(hidden, FOOD.x + 0.4 * LEN, -1);
    expect(bowlsSeen(hidden).find((b) => b.bowl.id === 'out:bowl-0')?.seen).toBe(0);
  });

  it('the food is seen in the field from whose places to stand the beak reaches it', () => {
    const world = newWorld([FOOD_END, WATER_END]);
    onBranch(world, FOOD_END.x + 0.4 * LEN, -1);
    const sight = lookAround(world);
    const food = bowlFields(world, sight, bowlsSeen(world), 'food');
    const at = fieldAt(world, BRANCH.x0 + 0.2 * LEN, BRANCH.y0);
    expect(food[at]).toBeGreaterThan(0);
    measured.push(`food fields from the neighbour's branch: ${food.map((v, f) => (v > 0 ? `${f}:${v.toFixed(2)}` : '')).filter(Boolean).join(' ')}`);
  });
});

/** Place signals for a test room: room to stand in a row of low fields, the bird in one of them. */
function signals(over: Partial<PlaceSignals> = {}): PlaceSignals {
  const stand = new Array<number>(FIELDS).fill(0);
  for (let f = 14; f <= 21; f++) stand[f] = 0.6;
  return { stand, bird: new Array<number>(FIELDS).fill(0), here: 15, ...over };
}
const foodAt = (field: number, seen = 1): number[] => {
  const out = new Array<number>(FIELDS).fill(0);
  out[field] = seen;
  return out;
};
const TRAITS = { boldness: 1, impulsivity: 0.5 };
const BRAINS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];

function share(make: (seed: number) => PlaceCircuit, s: PlaceSignals, field: number, moments = 25): number {
  let hit = 0;
  let n = 0;
  for (const seed of BRAINS) {
    const c = make(seed);
    for (let i = 0; i < moments; i++) {
      if (c.choose(s, (i + 1) * 20 * 60_000) === field) hit += 1;
      n += 1;
    }
  }
  return hit / n;
}

function spikes(c: PlaceCircuit, key: string): number {
  const r = c.net.range(key);
  let sum = 0;
  for (let i = 0; i < r.n; i++) sum += c.net.cellCount[r.start + i] as number;
  return sum;
}

describe('the place circuit\'s food and water cells', () => {
  it('sight alone and need alone stay under the threshold of the food cells', () => {
    // The two currents a food cell can get, each with the most excitable cell's share, are under 1.
    expect(P('place.food.seeCurrent') + P('dec.senseSpread')).toBeLessThan(1);
    expect(P('place.food.w.need') + P('dec.senseSpread')).toBeLessThan(1);
    const c = new PlaceCircuit(3, TRAITS, null);
    c.choose(signals({ food: foodAt(19), hunger: 0 }), 60_000);
    expect(spikes(c, 'YEM')).toBe(0);
    c.choose(signals({ hunger: 1 }), 2 * 60_000);
    expect(spikes(c, 'YEM')).toBe(0);
    c.choose(signals({ food: foodAt(19), hunger: 1 }), 3 * 60_000);
    const both = spikes(c, 'YEM');
    measured.push(`food cells' spikes, sight and need together: ${both}`);
    expect(both).toBeGreaterThan(0);
  });

  it('a hungry bird\'s race goes where food is seen; a sated one\'s does not', () => {
    const make = (seed: number): PlaceCircuit => new PlaceCircuit(seed, TRAITS, null);
    const base = share(make, signals({ hunger: 0 }), 19);
    const sated = share(make, signals({ food: foodAt(19), hunger: 0 }), 19);
    const hungry = share(make, signals({ food: foodAt(19), hunger: 0.9 }), 19);
    const thirsty = share(make, signals({ water: foodAt(19), thirst: 0.9 }), 19);
    measured.push(`share of races won by the field with food: nothing seen ${base.toFixed(3)}, seen sated ${sated.toFixed(3)}, seen hungry ${hungry.toFixed(3)}; water seen thirsty ${thirsty.toFixed(3)}`);
    expect(sated).toBeCloseTo(base, 6);
    expect(hungry).toBeGreaterThan(Math.max(0.5, 3 * base));
    expect(thirsty).toBeGreaterThan(Math.max(0.5, 3 * base));
  });

  it('where food was found is learned: a hungry bird that does not see it is drawn back there', () => {
    const fedAt = 19;
    const learnt = (seed: number): PlaceCircuit => {
      const c = new PlaceCircuit(seed, TRAITS, null);
      for (let i = 0; i < 60; i++) c.fed(signals({ here: fedAt, food: foodAt(fedAt), hunger: 0.9 }), 'food', 1, i * 30_000);
      return c;
    };
    const naive = share((seed) => new PlaceCircuit(seed, TRAITS, null), signals({ hunger: 0.9 }), fedAt);
    const after = share(learnt, signals({ hunger: 0.9 }), fedAt);
    const sated = share(learnt, signals({ hunger: 0 }), fedAt);
    measured.push(`hungry, no food in sight, share of races to where it ate 60 times: before ${naive.toFixed(3)}, after ${after.toFixed(3)}; sated after ${sated.toFixed(3)}`);
    expect(after).toBeGreaterThan(naive + 0.1);
    expect(sated).toBeLessThan(after);
  });

  it('a brain saved before the food cells came keeps its learned weights and starts with no memory of food', () => {
    const c = new PlaceCircuit(5, TRAITS, null);
    const state = c.exportState();
    const old = { ...state, weights: Object.fromEntries(Object.entries(state.weights).filter(([k]) => !k.startsWith('HUN>') && !k.startsWith('THI>'))) };
    const back = new PlaceCircuit(5, TRAITS, old);
    expect(back.exportState().weights['SEE>GO']).toEqual(state.weights['SEE>GO']);
    expect(back.readout().episodes).toBe(c.readout().episodes);
    expect(Math.max(...(back.exportState().weights['HUN>GO+'] ?? [1]))).toBe(0);
  });
});

describe('the decision circuit: food seen', () => {
  const T: DecisionTraits = { foodMotivation: 1, exploration: 1, boldness: 1, impulsivity: 0.5 };
  const S: DriveSignals = {
    hunger: 0.2,
    satiety: 0.2,
    thirst: 0.1,
    sleepPropensity: 0.3,
    darkness: 0,
    fatigue: 0.03,
    lethargy: 0,
    curiosity: 0.05,
    stress: 0.1,
    plumageNeed: 0.15,
    foodMissing: 0,
    waterMissing: 0,
    arousal: 0,
  };
  it('with the same hunger, eating wins more often when food is seen', () => {
    // Seen food moves the bird only together with its hunger (the hunger cells open the cells that
    // see food: decide.ts). Measured over a range of hunger around the one at which eating starts
    // (16 Dec 2026, the main session's decision): at no point does seeing food make eating win
    // less often, and at the point where it helps most it wins at least 0.1 more often. The
    // measure changed on 16 Dec from the mean over the range to the largest lift: the mean was a
    // measure the main session set without a source, and it clashed with the sourced band of meals
    // per day (6-14). Not a looser band: a made-up measure put right. Curve: TEST-SONUCLARI §63.
    const tally = (hunger: number, seen: number): number => {
      let eat = 0;
      let n = 0;
      for (const seed of BRAINS) {
        const c = new DecisionCircuit(seed, T, null);
        for (let i = 0; i < 25; i++) {
          if (c.decide({ ...S, hunger, foodSeen: seen }, null, false, (i + 1) * 600_000) === 'eat') eat += 1;
          n += 1;
        }
      }
      return eat / n;
    };
    const rows = [0.18, 0.2, 0.22, 0.25, 0.3].map((hunger) => ({ hunger, none: tally(hunger, 0), seen: tally(hunger, 1) }));
    measured.push(`eating wins (not seen / seen): ${rows.map((r) => `hunger ${r.hunger} ${r.none.toFixed(3)} / ${r.seen.toFixed(3)}`).join(', ')}`);
    for (const r of rows) expect(r.seen).toBeGreaterThanOrEqual(r.none);
    expect(Math.max(...rows.map((r) => r.seen - r.none))).toBeGreaterThanOrEqual(0.1);
    // Not hungry: seeing food does not make it eat.
    const sated = (() => {
      let eat = 0;
      for (const seed of BRAINS) {
        const c = new DecisionCircuit(seed, T, null);
        for (let i = 0; i < 25; i++) if (c.decide({ ...S, hunger: 0.1, foodSeen: 1 }, null, false, (i + 1) * 600_000) === 'eat') eat += 1;
      }
      return eat;
    })();
    expect(sated).toBe(0);
  });
});

describe('the living bird at the neighbour\'s bowl', () => {
  it('with its own food bowl empty, a hungry bird finds the food in the neighbour\'s bowl by itself and eats it; what it eats leaves that bowl and is written down', () => {
    const sim = newSim(51);
    // The bowls hung past the ends of the branch (test setup, 16 Dec 2026; where Jako hangs them,
    // under the wood, the beak does not get in: see the first test).
    const FOOD = FOOD_END;
    const WATER = WATER_END;
    const bowls = [FOOD, WATER];
    const bodies = bowls.map((b) => ({ id: b.id, x: b.x - b.half, y: b.rimY - 11, width: 2 * b.half, height: b.depth + 11, thing: true }));
    // The neighbour shows what is in its bowls; it takes off what was taken (took.ts), so what
    // can leave them is what it shows. Here it shows 30 g and 30 mL, read anew every 10 minutes.
    const state = sim.getState();
    (state.world as WorldState).foodCup.food = [];
    const live = Simulation.restore(state, { rooms: ROOMS, tzOffsetMin: 0 });
    live.setStrict(true);
    expect(live.command({ type: 'outside', room: 'main', bodies, perches: [BRANCH], bowls: [{ ...FOOD, available: 30 }, { ...WATER, available: 30 }] }).ok).toBe(true);
    let tookFood = 0;
    let tookWater = 0;
    let bites = 0;
    let firstS = -1;
    const stood: Record<string, number> = {};
    for (let t = 0; t < 12 * 3600; t += 2) {
      for (const e of live.advanceSim(2, { coarse: true })) {
        if (e.type === 'took') {
          expect(e.bowl.startsWith('out:')).toBe(true);
          if (e.kind === 'food') tookFood += e.amount;
          else tookWater += e.amount;
          if (firstS < 0) firstS = t;
        }
        if (e.type === 'bite') bites += 1;
      }
      const on = live.snapshot().bird.surfaceId ?? 'air';
      stood[on] = (stood[on] ?? 0) + 2;
      if (t % 600 === 0) live.command({ type: 'outside', room: 'main', bodies, perches: [BRANCH], bowls: [{ ...FOOD, available: 30 }, { ...WATER, available: 30 }] });
    }
    // Its own bowl stayed empty: every bite it swallowed came out of the neighbour's bowl.
    expect((live.getState().world as WorldState).foodCup.food).toEqual([]);
    expect(bites).toBeGreaterThan(0);
    expect(tookFood).toBeGreaterThan(0);
    expect(stood['out:branch'] ?? 0).toBeGreaterThan(0);
    expect(live.getStats().lockViolations).toBe(0);
    measured.push(`own food bowl empty, the neighbour's full (seed 51, 12 h): first taken at ${(firstS / 3600).toFixed(2)} h; ${bites} bites; ${tookFood.toFixed(2)} g food and ${tookWater.toFixed(2)} mL water out of the neighbour's bowls; ${((stood['out:branch'] ?? 0) / 60).toFixed(0)} min on its branch`);
  }, 300_000);
});

describe('the books of the bowls (took.ts)', () => {
  it('each taking is taken off once, in order; the taker drops what was taken off; nothing leaves while the owner does not take account', () => {
    const juli = new TookBooks();
    juli.record('jako', 0, 'food', 0.3);
    juli.record('jako', 0, 'food', 0.2);
    juli.record('jako', 1, 'water', 1);
    expect(juli.available('jako', 0, 4.6, false)).toBe(0);
    expect(juli.available('jako', 0, 4.6, true)).toBeCloseTo(4.1, 9);
    expect(juli.available('jako', 1, 38.3, true)).toBeCloseTo(37.3, 9);
    // The owner's side: each entry once.
    const jako = new TookBooks();
    const sent = juli.fields().took;
    const first = jako.incoming('juli', sent, 'jako');
    expect(first.map((e) => e.seq)).toEqual([1, 2, 3]);
    expect(jako.incoming('juli', sent, 'jako')).toEqual([]);
    expect(jako.fields().tookApplied).toEqual([{ from: 'juli', seq: 3 }]);
    // The taker reads that back: nothing waits any more.
    juli.acknowledge('jako', jako.fields().tookApplied, 'juli');
    expect(juli.fields().took).toEqual([]);
    expect(juli.available('jako', 0, 4.1, true)).toBeCloseTo(4.1, 9);
    // Entries of another owner or for another taker are not touched.
    juli.record('someone', 0, 'food', 1);
    juli.acknowledge('jako', [{ from: 'juli', seq: 99 }], 'juli');
    expect(juli.fields().took.length).toBe(1);
  });

  it('what waits is read back after a restart, and the seq goes on', () => {
    const a = new TookBooks();
    a.record('jako', 0, 'food', 0.3);
    a.record('jako', 0, 'food', 0.2);
    const saved = JSON.parse(JSON.stringify(a.fields())) as { took: unknown; tookApplied: unknown };
    const b = new TookBooks();
    b.restore(saved.took, saved.tookApplied);
    expect(b.waiting('jako', 0)).toBeCloseTo(0.5, 9);
    b.record('jako', 0, 'food', 0.1);
    expect(b.fields().took.map((e) => e.seq)).toEqual([1, 2, 3]);
  });

  it('while too many entries wait, nothing more leaves; nothing is ever merged or dropped', () => {
    const a = new TookBooks();
    for (let i = 0; i < TOOK_MAX + 3; i++) a.record('jako', 0, 'food', 0.1);
    expect(a.fields().took.length).toBe(TOOK_MAX + 3);
    expect(a.available('jako', 0, 100, true)).toBe(0);
  });
});

describe('the neighbour\'s file', () => {
  const now = 1_797_415_620_528;
  const file = {
    version: 1,
    session: 'd2f52a5a17024482aa14e29e1bef167b',
    id: 'd5129eaabc054822ac502eed19582cfc',
    species: 'Psittacus erithacus',
    sex: 'Male',
    utcMs: now,
    body: { x: 1648, y: 838, width: 143, height: 146 },
    pose: 'perched',
    scaleFactor: 1,
    perch: { x0: 1295, y0: 954, x1: 1883, y1: 959 },
    bowls: [
      { kind: 'food', x: 1365.5, y: 973, radius: 30.5, depth: 21, amount: 4.6, unit: 'g', bounds: { x: 1335, y: 962, width: 61, height: 32 } },
      { kind: 'water', x: 1807.5, y: 973, radius: 30.5, depth: 21, amount: 38.3, unit: 'mL', bounds: { x: 1777, y: 962, width: 61, height: 32 } },
    ],
  };
  const id = (p: { x: number; y: number }): { x: number; y: number } => p;

  it('its bowls are read with what is in them; without `tookApplied` nothing can leave them', () => {
    const n = parseNeighbour(JSON.stringify(file), now + 100, 'papagan-1');
    expect(n?.bowls.map((b) => [b.kind, b.amount])).toEqual([
      ['food', 4.6],
      ['water', 38.3],
    ]);
    expect(n?.tookApplied).toBeUndefined();
    const books = new TookBooks();
    const cmd = buildOutside('main', n, null, id, { contentY: () => 980, available: (i) => books.available(n?.id ?? '', i, n?.bowls[i]?.amount ?? null, n?.tookApplied !== undefined) });
    expect(cmd.bowls?.map((b) => [b.id, b.kind, b.x, b.rimY, b.half, b.depth, b.available])).toEqual([
      ['bowl-0', 'food', 1365.5, 973, 30.5, 21, 0],
      ['bowl-1', 'water', 1807.5, 973, 30.5, 21, 0],
    ]);
  });

  it('with `tookApplied` the owner takes account: what it shows less what waits can leave', () => {
    const n = parseNeighbour(JSON.stringify({ ...file, tookApplied: [] }), now + 100, 'papagan-1');
    expect(n?.tookApplied).toEqual([]);
    const books = new TookBooks();
    books.record(n?.id ?? '', 0, 'food', 0.6);
    const cmd = buildOutside('main', n, null, id, { contentY: () => null, available: (i) => books.available(n?.id ?? '', i, n?.bowls[i]?.amount ?? null, n?.tookApplied !== undefined) });
    expect(cmd.bowls?.[0]?.available).toBeCloseTo(4.0, 9);
    expect(cmd.bowls?.[1]?.available).toBeCloseTo(38.3, 9);
    // What it says it took out of this bird's bowls is read too.
    const m = parseNeighbour(JSON.stringify({ ...file, took: [{ owner: 'papagan-1', bowl: 1, kind: 'water', amount: 0.7, seq: 4 }] }), now + 100, 'papagan-1');
    expect(m?.took).toEqual([{ owner: 'papagan-1', bowl: 1, kind: 'water', amount: 0.7, seq: 4 }]);
  });
});
