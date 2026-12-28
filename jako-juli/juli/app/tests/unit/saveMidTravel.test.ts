/**
 * A save file written in the middle of a flight or a hop (22 December 2026): the bird that is loaded from it goes on
 * where it was, and a minute later it is bit for bit the bird that was never saved. Before, the rooms the save held
 * and those the screen gave were compared as text; a save file has its keys sorted, so every load took the room for
 * another one, and the way the bird was on was dropped.
 */
import { describe, expect, it } from 'vitest';
import type { Brain } from '../../src/core/behaviour/brain';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { hopNow } from '../../src/core/world/hop';
import { beginTravel } from '../../src/core/world/travel';
import type { Leg } from '../../src/core/world/types';
import type { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];

/** An awake bird on the ground, clear of the stand, that has just set off along one leg. */
function onItsWay(leg: (w: World) => Leg): Simulation {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  sim.advanceSim(9 * 3600, { coarse: true });
  const { world, brain } = sim as unknown as { world: World; brain: Brain };
  world.placeBird('ground', 0.15);
  brain.reset([]);
  const inner = brain as unknown as { st: { travel: unknown }; applyMeta(): void };
  inner.st.travel = beginTravel(world, [leg(world)], 0, { rng: new Rng(3), onLeg: () => undefined, onLanded: () => undefined });
  inner.applyMeta();
  return sim;
}

/** Fine steps until `there`; how long it took, s. */
function until(sim: Simulation, there: (s: Simulation) => boolean): number {
  let t = 0;
  for (; !there(sim) && t < 10; t += 0.05) sim.advanceSim(0.05);
  expect(there(sim)).toBe(true);
  return t;
}

function throughAFile(sim: Simulation): Simulation {
  const parsed = parseEnvelope(serializeEnvelope(makeEnvelope(sim.getState(), EPOCH + 1)));
  if (!parsed.ok) throw new Error(parsed.reasonTr);
  return Simulation.restore(parsed.envelope.state, { rooms: ROOMS.map((r) => ({ ...r })), tzOffsetMin: 0 });
}

describe('a save in the middle of a way', () => {
  it.each([
    ['a flight', (): Leg => ({ kind: 'fly', sb: 'ground', ub: 0.6 }), (s: Simulation): boolean => s.snapshot().bird.mode === 'flying' && Math.abs(s.snapshot().bird.x - 0.15 * 1920) > 200],
    ['a hop', (w: World): Leg => ({ kind: 'hop', sb: 'ground', ub: 0.15 + (0.2 * w.dipPerM) / 1920 }), (s: Simulation): boolean => {
      const hop = s.snapshot().bird.hop;
      return hop !== undefined && hopNow(hop).part === 'air';
    }],
  ])('%s goes on, and a minute later it is the bird that was never saved', (_name, leg, there) => {
    const never = onItsWay(leg);
    until(never, there);
    const loaded = throughAFile(never);
    expect(loaded.getState()).toEqual(never.getState());
    for (let i = 0; i < 60; i++) {
      const a = never.advanceSim(1);
      const b = loaded.advanceSim(1);
      expect(b).toEqual(a);
    }
    expect(loaded.getState()).toEqual(never.getState());
    expect(loaded.snapshot()).toEqual(never.snapshot());
  });

  it('a room that really is another one still ends the way', () => {
    const sim = onItsWay(() => ({ kind: 'fly', sb: 'ground', ub: 0.6 }));
    until(sim, (s) => s.snapshot().bird.mode === 'flying');
    sim.setRooms([{ ...(ROOMS[0] as (typeof ROOMS)[0]), widthDip: 1800 }]);
    expect(sim.snapshot().bird.mode).not.toBe('flying');
  });
});
