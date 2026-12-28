/**
 * A hop goes the way the body faces (22 December 2026): the legs push it there. Before, the push began at once and
 * the body came round in the air: the bird hopped to the right while it still looked left.
 */
import { describe, expect, it } from 'vitest';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { P } from '../../src/core/params';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { BioState } from '../../src/core/types';
import { headingGoal, turnLeft } from '../../src/core/world/bodyYaw';
import { beginTravel } from '../../src/core/world/travel';
import type { Leg } from '../../src/core/world/types';
import type { World } from '../../src/core/world/world';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
interface Inner {
  world: World;
  brain: { st: BehaviourState; bio: BioState; hooks: never; applyMeta(): void; reset(e: unknown[]): void };
}
const inner = (sim: Simulation): Inner => sim as unknown as Inner;

function awake(): Simulation {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.advanceSim(9 * 3600, { coarse: true });
  // A twig a leg's push above the floor.
  const w = inner(sim).world;
  const y = w.surface('ground')!.y0 - 0.12 * w.dipPerM;
  sim.command({ type: 'outside', room: 'main', bodies: [], perches: [{ id: 'twig', x0: 1300, y0: y, x1: 1700, y1: y }], bowls: [] });
  return sim;
}

function setOff(sim: Simulation, from: { id: string; u: number; facing: 1 | -1 }, leg: Leg): void {
  const { world, brain } = inner(sim);
  brain.reset([]);
  // It has just let a dropping go: the reflex holds up whatever the bird is doing, a turn too, and how long the
  // turn alone keeps the hop waiting is what is measured (23 December 2026: in one life it fell into the third hop).
  Object.assign(brain.bio.cloaca, { r: 0, wFaecal: 0, urates: 0, urine: 0, solutes: 0 });
  world.placeBird(from.id, from.u, from.facing);
  brain.st.travel = beginTravel(world, [leg], 0, brain.hooks);
  brain.applyMeta();
}

describe('a hop waits until the body is round', () => {
  it('100 of 100 hops, from either side, on the floor and down from wood: the push starts facing the way of the hop', () => {
    const sim = awake();
    const { world, brain } = inner(sim);
    const rng = new Rng(9);
    const dpm = world.dipPerM;
    let hops = 0;
    let turned = 0;
    for (let n = 0; n < 400 && hops < 100; n++) {
      const facing = rng.next() < 0.5 ? 1 : -1;
      const dx = (rng.next() < 0.5 ? 1 : -1) * rng.uniform(0.05, 0.2) * dpm;
      const off = n % 3 === 0;
      // Clear of the stand: under its branch a hop meets the wood.
      const x = off ? 1500 : rng.uniform(300, 700);
      const leg: Leg = { kind: 'hop', sb: 'ground', ub: world.uAt('ground', x + dx) };
      const from = off ? { id: 'out:twig', u: world.uAt('out:twig', x), facing } as const : { id: 'ground', u: world.uAt('ground', x), facing } as const;
      const to = world.point(leg.sb, leg.ub);
      const at = world.point(from.id, from.u);
      if (!world.hopClear(at.x, at.y, to.x, to.y, from.id, leg.sb)) continue;
      setOff(sim, from, leg);
      hops += 1;
      const bird = world.state.bird;
      const want = Math.sign(dx) as 1 | -1;
      if (facing !== want) {
        expect(brain.st.travel?.phase).toBe('turn');
        turned += 1;
      } else expect(brain.st.travel?.phase).toBe('move');
      // How long the body needs for this turn is all it waits.
      const needs = turnLeft(bird, world.radiusLenOf(bird.surfaceId));
      let waited = 0;
      for (; brain.st.travel?.phase === 'turn' && waited < 5; waited += 0.01) {
        expect([bird.x, bird.y]).toEqual([at.x, at.y]);
        sim.advanceSim(0.05);
        waited += 0.04;
      }
      expect(Math.abs(waited - needs)).toBeLessThan(0.1);
      expect(brain.st.travel?.phase).toBe('move');
      // Its first moment.
      expect(bird.facing).toBe(want);
      expect(Math.sign(Math.cos(bird.heading as number))).toBe(want);
      expect(Math.abs((bird.heading as number) - headingGoal(bird.mode, want, false))).toBeLessThanOrEqual((P('world.turnSettleDeg') * Math.PI) / 180 + 1e-9);
      // Until it lands (what it does next is its own, and may begin in the same step).
      const tr = brain.st.travel;
      for (let i = 0; i < 60 && brain.st.travel === tr; i++) sim.advanceSim(0.05);
      expect(brain.st.travel).not.toBe(tr);
      expect(bird.surfaceId).toBe(leg.sb);
      expect(Math.abs(bird.x - to.x)).toBeLessThan(10);
    }
    expect(hops).toBe(100);
    expect(turned).toBeGreaterThan(30);
  });

  it('saved while it turns, it hops as the bird that was never saved', () => {
    const sim = awake();
    const { world, brain } = inner(sim);
    setOff(sim, { id: 'ground', u: 0.2, facing: -1 }, { kind: 'hop', sb: 'ground', ub: 0.2 + (0.2 * world.dipPerM) / 1920 });
    sim.advanceSim(0.1);
    expect(brain.st.travel?.phase).toBe('turn');
    const parsed = parseEnvelope(serializeEnvelope(makeEnvelope(sim.getState(), EPOCH)));
    if (!parsed.ok) throw new Error(parsed.reasonTr);
    const back = Simulation.restore(parsed.envelope.state, { rooms: ROOMS, tzOffsetMin: 0 });
    let hop = false;
    for (let i = 0; i < 60; i++) {
      sim.advanceSim(0.05);
      back.advanceSim(0.05);
      hop ||= back.snapshot().bird.hop !== undefined;
      expect(back.getState()).toEqual(sim.getState());
    }
    expect(hop).toBe(true);
  });
});
