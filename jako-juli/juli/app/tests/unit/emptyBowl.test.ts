/**
 * An empty bowl is one the bird has seen empty (22 Dec 2026, §22.23 (c)). What the looks for a
 * bowl found is told to the decision circuit as an empty bowl (noWater, noFood) only when the eyes
 * see the bare bottom of a bowl of that kind over its rim (world/sight.ts `bottom`); a bowl not
 * seen, or seen only from below, is not an empty one. The beak closing on an empty bottom and the
 * tongue in an empty cup stay what they were. Bands written before the first run:
 * - optics: the bare bottom of an empty bowl ahead is seen from the branch (> 0); nothing of it
 *   from below its rim, and no bottom of a bowl that has something in it;
 * - the thirsty birds 4 and 7 of motor.test's B2 sentence (each learned the full water cup empty
 *   before, 22 Dec 2026): no noWater or noFood while a bowl of that kind has something in it;
 * - bird 51 with its own water cup empty, 4 h from 07:00: at least one noWater, all with the cup empty.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { OutsideBowl, OutsidePerch } from '../../src/core/types';
import { bowlsSeen } from '../../src/core/world/sight';
import type { WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const FOOD: OutsideBowl = { id: 'bowl-0', kind: 'food', x: 1365.5, rimY: 973, half: 30.5, depth: 21, contentY: 980, available: 4.6, foodId: 'pellet' };
const measured: string[] = [];
afterAll(() => console.log(`MEASURED empty bowls:\n  ${measured.join('\n  ')}`));

function newWorld(bowls: OutsideBowl[]): World {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  const world = new World(structuredClone(sim.getState().world) as WorldState, LEN);
  world.setOutside(
    bowls.map((b) => ({ id: b.id, x: b.x - b.half, y: b.rimY - 11, width: 2 * b.half, height: b.depth + 11, thing: true })),
    [BRANCH],
    bowls,
  );
  return world;
}

const seenOf = (world: World) => bowlsSeen(world).find((b) => b.bowl.id === 'out:bowl-0');

/** Every noWater / noFood the decision circuit is told, with what was left in the bowls of that kind then. */
function countEmpties(sim: Simulation): { right: number; wrong: number } {
  const s = sim as unknown as { brain: { outcome(k: string): void }; world: World };
  const told = { right: 0, wrong: 0 };
  const outcome = s.brain.outcome.bind(s.brain);
  s.brain.outcome = (k: string) => {
    if (k === 'noWater' || k === 'noFood') {
      const kind = k === 'noWater' ? 'water' : 'food';
      const left = s.world.bowls().filter((b) => b.kind === kind).reduce((a, b) => a + b.amount, 0);
      if (left > 1e-9) told.wrong += 1;
      else told.right += 1;
    }
    outcome(k);
  };
  return told;
}

describe('an empty bowl is one seen empty', () => {
  it('the bare bottom of an empty bowl is seen over its rim; nothing of it from below; no bottom of a bowl with something in it', () => {
    const empty = newWorld([{ ...FOOD, contentY: null }]);
    empty.placeBird('out:branch', empty.uAt('out:branch', FOOD.x + 0.4 * LEN), -1);
    const above = seenOf(empty);
    expect(above?.seen).toBe(0);
    expect(above?.bottom ?? 0).toBeGreaterThan(0);
    const high = { ...FOOD, rimY: FOOD.rimY - 300, contentY: null };
    const below = newWorld([high]);
    below.placeBird('ground', below.uAt('ground', FOOD.x + 2 * LEN), -1);
    expect(below.eye().y).toBeGreaterThan(high.rimY);
    expect(seenOf(below)?.bottom ?? 0).toBe(0);
    const full = newWorld([FOOD]);
    full.placeBird('out:branch', full.uAt('out:branch', FOOD.x + 0.4 * LEN), -1);
    expect(seenOf(full)?.seen ?? 0).toBeGreaterThan(0);
    expect(seenOf(full)?.bottom ?? 0).toBe(0);
    measured.push(`empty bowl from the branch: bottom ${(above?.bottom ?? 0).toFixed(3)}; from below its rim: ${(seenOf(below)?.bottom ?? 0).toFixed(3)}`);
  });

  it('thirsty birds that cannot see into the full cup do not learn it empty (motor.test B2 sentence, birds 4 and 7)', () => {
    for (const seed of [4, 7]) {
      const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0, name: 'Deneme' });
      sim.setStrict(true);
      const told = countEmpties(sim);
      sim.advanceSim(7 * 3600, { coarse: true });
      let drank = false;
      for (let t = 0; t < 4 * 3600 && !(drank && sim.snapshot().behaviour.id !== 'drink'); ) {
        const dt = sim.snapshot().behaviour.id === 'drink' ? 0.05 : 1;
        t += dt;
        if (sim.advanceSim(dt).some((e) => e.type === 'sip')) drank = true;
      }
      measured.push(`bird ${seed}: drank ${drank}; told empty with the bowls full ${told.wrong}, with them empty ${told.right}`);
      expect(told.wrong).toBe(0);
    }
  }, 300_000);

  it('a bird whose water cup is empty learns it empty', () => {
    const s0 = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1, 7), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0, name: '' });
    const st = s0.getState();
    (st.world as WorldState).waterCup.waterMl = 0;
    const sim = Simulation.restore(st, { rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0 });
    sim.setStrict(true);
    const told = countEmpties(sim);
    sim.advanceSim(4 * 3600, { coarse: true });
    measured.push(`bird 51, its water cup empty, 4 h: told empty ${told.right} times, with water left ${told.wrong}`);
    expect(told.right).toBeGreaterThan(0);
    expect(told.wrong).toBe(0);
  }, 300_000);
});
