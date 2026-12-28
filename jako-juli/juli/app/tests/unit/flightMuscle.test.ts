/**
 * The breast muscle in flight (§146, 18 December 2026). Below full speed the wings need more power
 * (the low-speed arm of the power curve, `flight.hoverPowerRatio`); what they need beyond full-speed
 * power comes from an anaerobic store (`bio.flightStore`), spent in `flight.anaerobicHoverS` at rest
 * in the air and filled again on the perch (`flight.anaerobicRefillMin`). At full speed nothing of
 * this changes what the bird spends, bit for bit.
 */
import { describe, expect, it } from 'vitest';
import { createBioState, setActivity, stepBio } from '../../src/core/bio/engine';
import type { BioEnv } from '../../src/core/bio/engine';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { BioState, OutsideBody, OutsidePerch, SimState } from '../../src/core/types';
import { advanceTravel, beginTravel, flightPower, legRemaining, planFlight, travelPhaseEnd } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { Travel, WorldState } from '../../src/core/world/types';
import { OUTSIDE_PREFIX, World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const LEN = 205;
const BRANCH: OutsidePerch = { id: 'branch', x0: 1295, y0: 954, x1: 1883, y1: 959 };
const BRANCH_ID = `${OUTSIDE_PREFIX}branch`;
const OPTIONS: SimState['options'] = { offlinePolicy: 'maintenance', birdLengthDip: 140, lightsOnHour: 7, lightsOffHour: 20, tzOffsetMin: 0, circadianOffsetMs: 0 };
const R = P('flight.hoverPowerRatio');
const T = P('flight.anaerobicHoverS');

function newWorld(): World {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: LEN });
  return new World(structuredClone(sim.getState().world) as WorldState, LEN);
}

const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

function newBio(): BioState {
  return createBioState({ hatchSimMs: 1000, rng: new Rng(42), idealMass: 460 });
}

function step(bio: BioState, s: number, power?: number): void {
  const env: BioEnv = { simTimeMs: 1000 + 400 * 86_400_000, options: OPTIONS, rng: new Rng(3), hygiene: 0.9 };
  if (power === undefined) stepBio(bio, s, env);
  else stepBio(bio, s, env, power);
}

/** Flies toward the branch; a wall from the top of the room to the bottom comes into the way in the cruise. */
function heldByWall(store: number): { stopT: number; sinkT: number; spentAtRest: number } {
  const world = newWorld();
  world.setOutside([], [BRANCH]);
  const travel = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
  const bird = world.state.bird;
  const muscle = { flightStore: store };
  let wall: OutsideBody | null = null;
  let t = 0;
  let stopT = Number.NaN;
  let sinkT = Number.NaN;
  let low = 0;
  let done = false;
  for (let i = 0; i < 16000 && !done; i++) {
    const h = Math.min(1 / 120, legRemaining(travel));
    if (h > 0) advanceTravel(world, travel, h, muscle);
    t += h;
    if (wall === null && travel.phase === 'cruise') {
      wall = { id: 'neighbour', x: bird.x + 150, y: 0, width: 60, height: 1032 };
      world.setOutside([wall], [BRANCH]);
    }
    if (travel.sinking !== true) {
      const pace = travel.pace ?? 1;
      if (pace < 1) {
        low += (1 - pace) * (1 - pace) * h;
        if (Number.isNaN(stopT)) stopT = t;
      }
    } else if (Number.isNaN(sinkT)) sinkT = t;
    if (legRemaining(travel) <= 1e-9) done = travelPhaseEnd(world, travel, hooks());
  }
  expect(done).toBe(true);
  expect(muscle.flightStore).toBe(0);
  return { stopT, sinkT, spentAtRest: low };
}

describe('the power of the wings and the anaerobic store of the breast muscle', () => {
  it('at full speed the flight costs what it did: energy and fatigue bit for bit as without the power given', () => {
    const a = newBio();
    const b = newBio();
    for (const bio of [a, b]) setActivity(bio, 'flight', false);
    for (let i = 0; i < 40; i++) {
      step(a, 3);
      step(b, 3, 1);
    }
    expect(b.ledger.energySpentKJ).toBe(a.ledger.energySpentKJ);
    expect(b.fatigue).toBe(a.fatigue);
    expect(JSON.stringify(b)).toBe(JSON.stringify(a));
  });

  it('at rest in the air the flight costs flight.hoverPowerRatio times as much, and tires the muscle that much faster', () => {
    const a = newBio();
    const b = newBio();
    for (const bio of [a, b]) setActivity(bio, 'flight', false);
    const e0 = a.ledger.energySpentKJ;
    step(a, 2, 1);
    step(b, 2, R);
    expect((b.ledger.energySpentKJ - e0) / (a.ledger.energySpentKJ - e0)).toBeCloseTo(R, 9);
    expect(b.fatigue / a.fatigue).toBeCloseTo(R, 9);
  });

  it('the store fills on the perch with its time constant and does not fill in the air', () => {
    const bio = newBio();
    expect(bio.flightStore).toBe(1);
    bio.flightStore = 0;
    setActivity(bio, 'flight', false);
    step(bio, 60, R);
    expect(bio.flightStore).toBe(0);
    setActivity(bio, 'restQuiet', false);
    step(bio, P('flight.anaerobicRefillMin') * 60);
    expect(bio.flightStore).toBeCloseTo(1 - Math.exp(-1), 9);
  });

  it('the power is 1 at full speed and for a bird coming down, flight.hoverPowerRatio at rest in the air', () => {
    const world = newWorld();
    world.setOutside([], [BRANCH]);
    const travel = beginTravel(world, planFlight({ surfaceId: BRANCH_ID, u: 0.9 }), 0, hooks()) as Travel;
    expect(flightPower(null)).toBe(1);
    for (let i = 0; i < 2000 && travel.phase !== 'cruise'; i++) {
      const h = Math.min(1 / 120, legRemaining(travel));
      if (h > 0) advanceTravel(world, travel, h, { flightStore: 1 });
      if (legRemaining(travel) <= 1e-9) travelPhaseEnd(world, travel, hooks());
    }
    expect(travel.phase).toBe('cruise');
    travel.pace = 1;
    expect(flightPower(travel)).toBe(1);
    travel.pace = 0.5;
    expect(flightPower(travel)).toBeCloseTo(1 + (R - 1) * 0.25, 12);
    travel.pace = 0;
    expect(flightPower(travel)).toBe(R);
    travel.sinking = true;
    expect(flightPower(travel)).toBe(1);
  });

  it('held in the air by a wall, a full store carries it flight.anaerobicHoverS at rest and half a store half that; then it comes down', () => {
    const full = heldByWall(1);
    const half = heldByWall(0.5);
    for (const [r, store] of [[full, 1], [half, 0.5]] as const) {
      expect(Number.isNaN(r.sinkT)).toBe(false);
      // What it held at rest in the air is the store and no more than one step of it.
      expect(r.spentAtRest).toBeLessThanOrEqual(store * T + 1 / 120 + 1e-9);
      expect(r.spentAtRest).toBeGreaterThanOrEqual(store * T - 1 / 120 - 1e-9);
    }
    expect(half.sinkT - half.stopT).toBeLessThan(full.sinkT - full.stopT);
    console.log(`MEASURED held at rest in the air: full store ${full.spentAtRest.toFixed(3)} s (${(full.sinkT - full.stopT).toFixed(3)} s from braking to coming down), half ${half.spentAtRest.toFixed(3)} s (${(half.sinkT - half.stopT).toFixed(3)} s)`);
  });
});
