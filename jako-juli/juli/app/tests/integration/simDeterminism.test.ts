/**
 * Determinism: same seed + same commands + same step sequence => identical state; a saved state
 * restored into a new Simulation continues identically; the state is plain JSON.
 */
import { describe, expect, it } from 'vitest';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { validateSimState } from '../../src/core/persist/validate';
import { Simulation } from '../../src/core/sim/simulation';
import type { Command, SimEvent, SimState } from '../../src/core/types';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

const ENV = { rooms: CLI_ROOMS, tzOffsetMin: 0 };

function newSim(seed = 51): Simulation {
  return Simulation.createNew({ seed, nowRealMs: CLI_EPOCH_MS, ...ENV, name: 'Deneme' });
}

interface Step {
  seconds: number;
  coarse: boolean;
  commands?: Command[];
}

/** A day with owner care, a pointer pass and both step sizes. */
const SCRIPT: Step[] = [
  { seconds: 6.5 * 3600, coarse: true },
  { seconds: 600, coarse: false, commands: [{ type: 'emptyFoodCup' }, { type: 'addFood', foodId: 'pellet', grams: 40 }, { type: 'addFood', foodId: 'apple', grams: 6 }, { type: 'refillWater' }] },
  { seconds: 3 * 3600, coarse: true, commands: [{ type: 'cleanAll' }] },
  { seconds: 240, coarse: false, commands: [{ type: 'pointer', room: 'main', x: 900, y: 500, speedDipS: 4000 }] },
  { seconds: 4 * 3600, coarse: true },
  { seconds: 300, coarse: false, commands: [{ type: 'refillWater', ml: 50 }] },
  { seconds: 10 * 3600, coarse: true, commands: [{ type: 'setBirdSize', lengthDip: 200 }] },
];

function play(sim: Simulation, steps: Step[]): SimEvent[] {
  const events: SimEvent[] = [];
  for (const step of steps) {
    for (const cmd of step.commands ?? []) sim.command(cmd);
    events.push(...sim.advanceSim(step.seconds, { coarse: step.coarse }));
  }
  return events;
}

function isPlainJson(state: SimState): boolean {
  const text = JSON.stringify(state);
  if (text.includes('null')) {
    // null is allowed only where the contract says so (no NaN/Infinity turned into null).
    const walk = (value: unknown): boolean => {
      if (typeof value === 'number') return Number.isFinite(value);
      if (value === undefined) return false;
      if (value === null || typeof value !== 'object') return true;
      return Object.values(value as Record<string, unknown>).every(walk);
    };
    if (!walk(state)) return false;
  }
  expect(JSON.parse(text)).toEqual(state);
  return true;
}

describe('determinism', () => {
  it('two runs with the same seed, commands and steps end in identical states and events', () => {
    const a = newSim();
    const b = newSim();
    const eventsA = play(a, SCRIPT);
    const eventsB = play(b, SCRIPT);
    expect(eventsA.length).toBeGreaterThan(100);
    expect(eventsA).toEqual(eventsB);
    expect(a.getState()).toEqual(b.getState());
    expect(a.snapshot()).toEqual(b.snapshot());
  });

  it('coarse steps: the same span split into irregular calls (as frame timings at x30/x60 do) gives the same state', () => {
    const a = newSim(9);
    const b = newSim(9);
    a.advanceSim(6 * 3600, { coarse: true });
    let left = 6 * 3600;
    let i = 0;
    while (left > 1e-9) {
      const chunk = Math.min(left, [0.53, 61, 7.35, 0.016 * 30, 3.3][i++ % 5] as number);
      b.advanceSim(chunk, { coarse: true });
      left -= chunk;
    }
    // Close the last partial grid step on both, then compare.
    a.advanceSim(2, { coarse: true });
    b.advanceSim(2, { coarse: true });
    expect(b.getState().simTimeMs).toBe(a.getState().simTimeMs);
    expect(b.getState()).toEqual(a.getState());
  });

  it('another seed gives another bird and another day', () => {
    const a = newSim(51);
    const b = newSim(52);
    expect(a.getState().bio.idealMass).not.toBe(b.getState().bio.idealMass);
    a.advanceSim(12 * 3600, { coarse: true });
    b.advanceSim(12 * 3600, { coarse: true });
    expect(a.getState().bio.ledger.energySpentKJ).not.toBe(b.getState().bio.ledger.energySpentKJ);
    expect(a.getStats().labelS).not.toEqual(b.getStats().labelS);
  });

  it('getState() is a deep copy of plain JSON with finite numbers', () => {
    const sim = newSim();
    play(sim, SCRIPT.slice(0, 4));
    const state = sim.getState();
    expect(isPlainJson(state)).toBe(true);
    const frozen = JSON.stringify(state);
    sim.advanceSim(600);
    expect(JSON.stringify(state)).toBe(frozen);
    (state.bio as { reserve: number }).reserve = -1;
    expect(sim.getState().bio.reserve).not.toBe(-1);
  });

  it.each([
    ['in the morning, mid-behaviour', 2],
    ['after the pointer pass', 4],
    ['in the evening', 6],
  ])('restore(getState()) continues identically %s', (_name, cut) => {
    const original = newSim();
    play(original, SCRIPT.slice(0, cut));
    // Cut in the middle of whatever the bird is doing, off the coarse grid.
    original.advanceSim(37.35);
    const saved = JSON.parse(JSON.stringify(original.getState())) as SimState;
    const restored = Simulation.restore(saved, ENV);
    expect(restored.getState()).toEqual(original.getState());
    expect(restored.snapshot()).toEqual(original.snapshot());

    const rest: Step[] = [{ seconds: 122.65, coarse: false }, ...SCRIPT.slice(cut), { seconds: 3600, coarse: true }, { seconds: 120, coarse: false }];
    const eventsOriginal = play(original, rest);
    const eventsRestored = play(restored, rest);
    expect(eventsRestored).toEqual(eventsOriginal);
    expect(restored.getState()).toEqual(original.getState());
    expect(restored.getStats()).toEqual(original.getStats());
  });

  it('a real state passes the save-file validation and survives the envelope round trip', () => {
    const original = newSim();
    play(original, SCRIPT.slice(0, 5));
    original.advanceSim(12.3);
    const state = original.getState();
    expect(validateSimState(state)).toEqual([]);
    const text = serializeEnvelope(makeEnvelope(state, CLI_EPOCH_MS + 1));
    const parsed = parseEnvelope(text);
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    expect(parsed.envelope.state).toEqual(state);
    const restored = Simulation.restore(parsed.envelope.state, ENV);
    const rest = SCRIPT.slice(5);
    expect(play(restored, rest)).toEqual(play(original, rest));
    expect(restored.getState()).toEqual(original.getState());
  });

  it('restore does not touch the object it was given and rejects a malformed state', () => {
    const sim = newSim();
    sim.advanceSim(3600, { coarse: true });
    const saved = sim.getState();
    const text = JSON.stringify(saved);
    const restored = Simulation.restore(saved, ENV);
    restored.advanceSim(600);
    expect(JSON.stringify(saved)).toBe(text);
    expect(() => Simulation.restore({ ...saved, world: null }, ENV)).toThrow();
    expect(() => Simulation.restore({ ...saved, behaviour: {} }, ENV)).toThrow();
    expect(() => Simulation.restore({ ...saved, rng: {} }, ENV)).toThrow();
  });

  it('restore onto a host with other screens keeps the bird inside a room', () => {
    const sim = newSim();
    sim.advanceSim(10 * 3600, { coarse: true });
    const restored = Simulation.restore(sim.getState(), { rooms: [{ key: 'laptop', widthDip: 1366, heightDip: 728, primary: true }], tzOffsetMin: 180 });
    const events = restored.advanceSim(1);
    const snap = restored.snapshot();
    expect(snap.bird.room).toBe('laptop');
    expect(snap.bird.x).toBeGreaterThanOrEqual(0);
    expect(snap.bird.x).toBeLessThanOrEqual(1366);
    expect(snap.bird.y).toBeGreaterThanOrEqual(0);
    expect(snap.bird.y).toBeLessThanOrEqual(728);
    expect(events.some((e) => e.type === 'rehomed')).toBe(true);
    expect(restored.getState().options.tzOffsetMin).toBe(180);
  });
});
