/**
 * Structurally valid `SimState` fixture for persistence tests. Uses the real bio engine for the
 * `bio` part; the opaque module sub-states are small plain objects.
 */
import { createBioState } from '../../src/core/bio/engine';
import { Rng, deriveSeed } from '../../src/core/rng';
import type { SimState } from '../../src/core/types';

const DAY_MS = 86_400_000;

export interface FakeStateOptions {
  seed?: number;
  /** Sim time, ms epoch (default 2026-12-01T12:00Z). */
  simTimeMs?: number;
  name?: string;
  tick?: number;
}

export function makeFakeState(o: FakeStateOptions = {}): SimState {
  const seed = o.seed ?? 12345;
  const simTimeMs = o.simTimeMs ?? Date.UTC(2026, 11, 1, 12, 0, 0);
  const bioRng = new Rng(deriveSeed(seed, 'bio'));
  const bio = createBioState({ hatchSimMs: simTimeMs - 365 * DAY_MS, rng: bioRng, nowSimMs: simTimeMs });
  return {
    identity: { name: o.name ?? 'Boncuk', named: true, seed, createdRealMs: simTimeMs, species: 'Psittacus erithacus', sex: 'female' },
    simTimeMs,
    speed: 1,
    paused: false,
    tick: o.tick ?? 0,
    bio,
    behaviour: { current: 'rest', phase: 'idle', phaseT: 0, traces: [0.1, 0.2] },
    world: { droppings: [], props: [{ id: 'food', kind: 'foodCup', food: [{ foodId: 'pellet', grams: 20 }] }] },
    memory: { episodes: [], notes: { first: 'ilk gün' } },
    rng: { bio: bioRng.getState(), behaviour: new Rng(deriveSeed(seed, 'behaviour')).getState() },
    options: {
      offlinePolicy: 'maintenance',
      birdLengthDip: 140,
      lightsOnHour: 7,
      lightsOffHour: 20,
      tzOffsetMin: 180,
      circadianOffsetMs: 0,
    },
  };
}

/** Same state advanced by a marker so tests can tell saves apart. */
export function withTick(state: SimState, tick: number): SimState {
  return { ...state, tick, simTimeMs: state.simTimeMs + tick * 1000 };
}
