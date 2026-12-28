/**
 * Schema 23 (22 December 2026): the draw that made a bird let a dropping go before it took off is gone, and
 * with it the flight phase `prevoid`. A save written in that phase loads: the bird gets ready (`preflight`)
 * and takes off. Droppings come only from the fill of the cloaca against its threshold.
 */
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS, stateChecksum } from '../../src/core/persist/migrate';
import { packState } from '../../src/core/persist/weights64';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { P, allParams } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';
import type { BioState } from '../../src/core/types';
import { beginTravel, planFlight } from '../../src/core/world/travel';
import type { WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

const step23 = MIGRATIONS[22] as (typeof MIGRATIONS)[number];
const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const live = (sim: Simulation): BehaviourState => sim.getState().behaviour as BehaviourState;

describe('schema 23: no dropping made up before take-off', () => {
  it('is the step from 22 to 23, and the constants of the draw are gone', () => {
    expect(step23.from).toBe(22);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(23);
    const keys = allParams().map((p) => p.key);
    for (const key of ['flight.prevoidProb', 'flight.prevoidS', 'void.preflightFrac']) expect(keys).not.toContain(key);
  });

  it('changes only a travel in the phase prevoid; twice is the same as once', () => {
    const other = { behaviour: { voidWanted: true, travel: { phase: 'cruise', t: 0.3, dur: 1 } } };
    expect(step23.up(other)).toEqual(other);
    expect(step23.up({ behaviour: { travel: null } })).toEqual({ behaviour: { travel: null } });
    const old = { behaviour: { voidWanted: true, travel: { phase: 'prevoid', t: 0.02, dur: 0.05, index: 1 } } };
    const dur = (P('flight.preflightMinS') + P('flight.preflightMaxS')) / 2;
    const now = { behaviour: { voidWanted: true, travel: { phase: 'preflight', t: 0, dur, index: 1 } } };
    expect(step23.up(old)).toEqual(now);
    expect(step23.up(step23.up(old))).toEqual(now);
  });

  it('a bird saved in that phase, its dropping under way, loads, lets it go and flies to its place', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.setStrict(true);
    sim.advanceSim(8.5 * 3600, { coarse: true });
    const state = structuredClone(sim.getState()) as unknown as { behaviour: BehaviourState; world: WorldState; bio: BioState };
    const saved = state.behaviour;
    expect(state.world.bird.mode).toBe('perched');
    // About to fly from its perch to the ground beneath it.
    const world = new World(state.world, sim.snapshot().bird.lengthDip);
    const hooks = { rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined };
    saved.travel = beginTravel(world, planFlight({ surfaceId: 'ground', u: 0.5 }), 0, hooks);
    const travel = saved.travel as unknown as Record<string, unknown>;
    expect(travel.phase).toBe('preflight');
    // As schema 22 wrote it: waiting to let the dropping go, which it was asked for.
    travel.phase = 'prevoid';
    travel.t = 0.02;
    travel.dur = 0.05;
    saved.voidWanted = true;
    state.bio.cloaca.urine += 0.5;
    const fly = (back: Simulation): void => {
      const voids = live(back).stats.voids;
      const flown = new Set<string>();
      for (let i = 0; i < 15 * 20; i++) {
        back.advanceSim(0.05);
        const p = live(back).travel?.phase;
        if (p) flown.add(p);
      }
      expect(live(back).stats.voids).toBe(voids + 1);
      for (const p of ['takeoff', 'touchdown']) expect(flown).toContain(p);
    };
    // The step alone: the way it was on goes on.
    const back = Simulation.restore(step23.up(state as never) as never, { rooms: ROOMS, tzOffsetMin: 0 });
    expect(live(back).travel?.phase).toBe('preflight');
    fly(back);
    // The whole file: it loads and the bird goes on living (it stands where it stood, or is on its way).
    const packed = packState(JSON.parse(canonicalJson(state)));
    const parsed = parseEnvelope(JSON.stringify({ app: 'papagan', schemaVersion: 22, savedAtRealMs: EPOCH, checksum: stateChecksum(packed), state: packed }));
    if (!parsed.ok) throw new Error(parsed.reasonTr);
    expect(parsed.migratedFrom).toBe(22);
    const file = Simulation.restore(parsed.envelope.state, { rooms: ROOMS, tzOffsetMin: 0 });
    expect(live(file).travel?.phase).not.toBe('prevoid');
    expect(file.getState().world).toMatchObject({ bird: { surfaceId: state.world.bird.surfaceId } });
    file.advanceSim(5);
  });
});
