/**
 * Where the bird stands at a bowl, and who ends a meal (24 Dec 2026, §315). The places to stand lie
 * 0.1 body lengths apart; at the two outermost of those from which the beak got to the food it got
 * there only as high as the food lay then. A few bites later it got to nothing, and the meal ended
 * with the eating cells in full fire (12 of 52 hungry meals of three birds, after one to three bites).
 * - S1 from every place the feet are given at a bowl the beak gets to what is in it at every filling;
 * - S2 a bowl that no place reaches down to its bed is still gone to where the beak gets to the food;
 * - S3 out of reach with the eating (drinking) channel holding the bird goes on elsewhere; with it
 *   silent the meal is over;
 * - S4 two birds, three days: meals and drinks end on the circuit's word.
 * Measured before (six birds, five coarse days): meals the body ended 40 of 280, now 0 of 243; drinks 71, now 1
 * (nowhere else to go), so S4 leaves one drink in fifty to that.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { runOwnerDays } from '../../scripts/sim-cli';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimEvent } from '../../src/core/types';
import { bowlsSeen, facingToBowl, lookAround, spotsAtBowls } from '../../src/core/world/sight';
import type { Bowl, World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const measured: string[] = [];
afterAll(() => console.log(`MEASURED at the bowl:\n  ${measured.join('\n  ')}`));

interface Inner {
  brain: { st: { cur: { id: string; n: number; flag: number; phase: string } }; holds(...a: unknown[]): boolean; finish(): void; goTo(t: unknown): void };
  world: World;
}
const inner = (sim: Simulation): Inner => sim as unknown as Inner;

function bird(lengthDip: number, seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip });
  sim.advanceSim(1, { coarse: true });
  return sim;
}

describe('the stand at a bowl', () => {
  for (const len of [140, 205]) {
    for (const kind of ['food', 'water'] as const) {
      it(`S1 body ${len}, ${kind}: from each place the feet are given the beak gets in at every filling`, () => {
        const { world } = inner(bird(len));
        const spots = lookAround(world).spots.flat();
        const seen = bowlsSeen(world).map((b) => ({ ...b, rim: true }));
        const at = spotsAtBowls(world, spots, seen, kind);
        expect(at.length).toBeGreaterThanOrEqual(1);
        const cup = kind === 'food' ? world.state.foodCup : world.state.waterCup;
        let asked = 0;
        for (const spot of at) {
          const p = world.point(spot.surfaceId, spot.u);
          const facing = facingToBowl(world, spot, seen, kind) as 1 | -1;
          for (let share = 1; share > 0.02; share -= 0.05) {
            if (kind === 'food') (cup as { food: unknown }).food = [{ foodId: 'pellet', grams: 60 * share }];
            else (cup as { waterMl: number }).waterMl = 250 * share;
            const bowl = world.bowls().find((b) => b.kind === kind) as Bowl;
            expect(world.beakAhead(p.x, p.y, facing, bowl), `x ${p.x.toFixed(1)}, ${Math.round(100 * share)} % full`).not.toBeNull();
            asked += 1;
          }
        }
        measured.push(`body ${len}, ${kind}: ${at.length} places, ${asked} fillings, all reached`);
      });
    }
  }

  it('S2 where no place reaches the bed, the places from which the beak gets to the food are kept', () => {
    const { world } = inner(bird(140));
    const seen = bowlsSeen(world).map((b) => ({ ...b, rim: true }));
    const all = lookAround(world).spots.flat();
    const good = new Set(spotsAtBowls(world, all, seen, 'food').map((s) => s.u));
    const rest = all.filter((s) => !good.has(s.u));
    const gets = rest.filter((s) => {
      const p = world.point(s.surfaceId, s.u);
      return seen.some((b) => b.bowl.kind === 'food' && world.surface(s.surfaceId)?.kind === 'perch' && ([1, -1] as const).some((f) => world.beakAhead(p.x, p.y, f, b.bowl) !== null));
    });
    expect(gets.length).toBeGreaterThanOrEqual(1);
    expect(spotsAtBowls(world, rest, seen, 'food').map((s) => s.u)).toEqual(gets.map((s) => s.u));
  });
});

describe('who ends a meal', () => {
  /** Lives until the bird is `n` bites (sips) into a meal (a drink). */
  function into(sim: Simulation, id: 'eat' | 'drink', phase: string): void {
    const { brain } = inner(sim);
    for (let i = 0; i < 6 * 3600 * 20; i++) {
      sim.advanceSim(0.05);
      if (brain.st.cur.id === id && brain.st.cur.n >= 1 && brain.st.cur.phase === phase) return;
    }
    throw new Error(`no ${id} in six hours`);
  }

  for (const [id, phase, kind] of [['eat', 'pause', 'food'], ['drink', 'raise', 'water']] as const) {
    it(`S3 ${id}: the bowl out of the beak's reach, the channel holding: it goes on elsewhere; silent: it is over`, () => {
      for (const holds of [true, false]) {
        const sim = bird(140);
        sim.advanceSim(7 * 3600, { coarse: true });
        into(sim, id, phase);
        const { brain, world } = inner(sim);
        const said: string[] = [];
        const goTo = brain.goTo.bind(brain);
        const finish = brain.finish.bind(brain);
        brain.holds = () => holds;
        brain.goTo = (t) => { said.push('go'); goTo(t); };
        brain.finish = () => { said.push('finish'); finish(); };
        const x = world.state.bird.x;
        const real = world.beakAhead.bind(world);
        // From where it stands the beak gets to nothing any more; from every other place as before.
        world.beakAhead = (px, py, f, w) => (Math.abs(px - x) < 1e-6 && w.kind === kind ? null : real(px, py, f, w));
        for (let i = 0; i < 200 && said.length === 0; i++) sim.advanceSim(0.05);
        expect(said[0], `${id}, channel ${holds ? 'holding' : 'silent'}`).toBe(holds ? 'go' : 'finish');
        if (holds) expect(brain.st.cur.id).toBe(id);
      }
    });
  }

  it('S4 two birds, three days: every meal and all but one drink in fifty end on the circuit\'s word', () => {
    let meals = 0;
    let drinks = 0;
    let bodyMeals = 0;
    let bodyDrinks = 0;
    for (const seed of [123, 2024]) {
      let wired: unknown = null;
      let said = false;
      runOwnerDays({
        seed,
        days: 3,
        coarse: true,
        strict: true,
        onChunk: (sim: Simulation, _events: SimEvent[]) => {
          const { brain } = inner(sim);
          if (wired === brain) return;
          wired = brain;
          const holds = brain.holds.bind(brain);
          brain.holds = (...a) => {
            const r = holds(...a);
            said = !r;
            return r;
          };
          const finish = brain.finish.bind(brain);
          brain.finish = () => {
            const { id, n, flag } = brain.st.cur;
            if (n > 0 && flag === 0 && id === 'eat') { meals += 1; if (!said) bodyMeals += 1; }
            if (n > 0 && flag === 0 && id === 'drink') { drinks += 1; if (!said) bodyDrinks += 1; }
            said = false;
            finish();
          };
        },
      });
    }
    measured.push(`birds 123 and 2024, 3 days: ${meals} meals, ${bodyMeals} ended by the body; ${drinks} drinks, ${bodyDrinks} ended by the body`);
    expect(meals).toBeGreaterThanOrEqual(30);
    expect(bodyMeals).toBe(0);
    expect(bodyDrinks).toBeLessThanOrEqual(drinks / 50);
  }, 240_000);
});
