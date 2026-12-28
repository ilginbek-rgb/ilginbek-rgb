/**
 * Body-resource locks: the checker finds every kind of violation, a strict simulation throws on
 * one, a production simulation counts and repairs it, and a real run never produces one.
 */
import { describe, expect, it } from 'vitest';
import { DEFS } from '../../src/core/behaviour/arbiter';
import { checkLocks, maskNames } from '../../src/core/behaviour/locks';
import { COMFORT, DEFECATE_LOCKS, VOCAL_DEFS } from '../../src/core/behaviour/micro';
import { createBehaviourState } from '../../src/core/behaviour/state';
import { ALL_BODY, BEHAVIOUR_IDS, FEET, RES, RESOURCE_ORDER } from '../../src/core/behaviour/types';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimState } from '../../src/core/types';

const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const EPOCH = Date.UTC(2026, 11, 1);

function fresh(): BehaviourState {
  return createBehaviourState(new Rng(1), 'main', 0);
}

function newSim(): Simulation {
  return Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
}

describe('lock masks', () => {
  it('every body resource has its own bit and a name', () => {
    const bits = RESOURCE_ORDER.map((r) => RES[r]);
    expect(new Set(bits).size).toBe(9);
    for (const bit of bits) expect(bit & (bit - 1)).toBe(0);
    expect(maskNames(RES.BEAK | RES.HEAD)).toEqual(expect.arrayContaining(['BEAK', 'HEAD']));
    expect(maskNames(0)).toEqual([]);
    expect(maskNames(ALL_BODY | RES.VOICE)).toHaveLength(9);
    expect(FEET).toBe(RES.FOOT_L | RES.FOOT_R);
  });

  it('every phase of every behaviour declares locks inside the resource set', () => {
    for (const id of BEHAVIOUR_IDS) {
      const def = DEFS[id];
      expect(def.id).toBe(id);
      expect(Object.keys(def.phases).length).toBeGreaterThan(0);
      for (const [name, phase] of Object.entries(def.phases)) {
        expect(phase.locks & ~(ALL_BODY | RES.VOICE), `${id}/${name}`).toBe(0);
        expect(phase.label.length, `${id}/${name}`).toBeGreaterThan(3);
        // A feeding phase that yields to the defecation reflex is not holding food in beak or foot.
        if (phase.yieldable && (id === 'eat' || id === 'drink')) expect(phase.locks & (RES.BEAK | FEET), `${id}/${name}`).toBe(0);
      }
    }
  });

  it('micro actions never ask for the voice and the body at once except the open beak of a call', () => {
    expect(DEFECATE_LOCKS).toBe(RES.LOCO | RES.POSTURE | RES.TAIL);
    for (const c of COMFORT) {
      expect(c.locks).not.toBe(0);
      expect(c.locks & RES.VOICE).toBe(0);
    }
    for (const def of Object.values(VOCAL_DEFS)) expect(def.durS).toBeGreaterThan(0);
  });
});

describe('checkLocks', () => {
  it('accepts a consistent table', () => {
    const st = fresh();
    st.mainHeld = RES.BEAK | RES.HEAD;
    st.micro[0] = { ...st.micro[0], id: 'tailWag', held: RES.TAIL };
    st.micro[1] = { ...st.micro[1], id: 'vocal', held: RES.VOICE };
    expect(checkLocks(st, RES.BEAK | RES.HEAD, [RES.TAIL, RES.VOICE])).toBeNull();
  });

  it('reports a resource held twice', () => {
    const st = fresh();
    st.mainHeld = RES.BEAK | RES.HEAD;
    st.micro[0] = { ...st.micro[0], id: 'headShake', held: RES.HEAD };
    expect(checkLocks(st, RES.BEAK | RES.HEAD, [RES.HEAD, 0])).toContain('held twice: HEAD');
    const voice = fresh();
    voice.micro[0] = { ...voice.micro[0], id: 'yawn', held: RES.BEAK };
    voice.micro[1] = { ...voice.micro[1], id: 'vocal', held: RES.VOICE | RES.BEAK };
    expect(checkLocks(voice, 0, [RES.BEAK, RES.VOICE])).toContain('held twice: BEAK');
  });

  it('reports a phase that runs without its locks or holds what it does not need', () => {
    const st = fresh();
    st.mainHeld = RES.HEAD;
    expect(checkLocks(st, RES.BEAK | RES.HEAD, [0, 0])).toContain('runs without BEAK');
    st.mainHeld = RES.HEAD | RES.WINGS;
    expect(checkLocks(st, RES.HEAD, [0, 0])).toContain('holds unneeded WINGS');
  });

  it('reports a paused phase that still holds something', () => {
    const st = fresh();
    st.paused = true;
    st.mainHeld = RES.POSTURE;
    expect(checkLocks(st, 0, [0, 0])).toContain('paused phase still holds POSTURE');
    st.mainHeld = 0;
    expect(checkLocks(st, 0, [0, 0])).toBeNull();
  });

  it('reports micro slots that are idle but hold, or active without their locks', () => {
    const st = fresh();
    st.micro[0] = { ...st.micro[0], id: '', held: RES.TAIL };
    expect(checkLocks(st, 0, [0, 0])).toContain('idle micro slot 0 holds TAIL');
    const active = fresh();
    active.micro[0] = { ...active.micro[0], id: 'defecate', held: RES.LOCO };
    expect(checkLocks(active, 0, [DEFECATE_LOCKS, 0])).toContain('micro defecate runs without');
  });
});

describe('the invariant inside a running simulation', () => {
  function corrupted(): SimState {
    const sim = newSim();
    sim.advanceSim(9 * 3600, { coarse: true });
    const state = sim.getState();
    const st = state.behaviour as BehaviourState;
    st.micro[0] = { ...st.micro[0], id: '', held: RES.HEAD | RES.TAIL };
    return state;
  }

  it('strict mode throws at the first violation', () => {
    const sim = Simulation.restore(corrupted(), { rooms: ROOMS, tzOffsetMin: 0 });
    sim.setStrict(true);
    expect(() => sim.advanceSim(1)).toThrow(/behaviour invariant/);
  });

  it('production mode counts the violation once, repairs the table and goes on', () => {
    const sim = Simulation.restore(corrupted(), { rooms: ROOMS, tzOffsetMin: 0 });
    const before = sim.getStats().lockViolations;
    sim.advanceSim(1);
    expect(sim.getStats().lockViolations).toBe(before + 1);
    sim.advanceSim(3600);
    expect(sim.getStats().lockViolations).toBe(before + 1);
    sim.setStrict(true);
    expect(() => sim.advanceSim(600)).not.toThrow();
  });

  it('two waking hours at the motion tick: no violation, and no resource is listed twice', () => {
    const sim = newSim();
    sim.setStrict(true);
    sim.advanceSim(8 * 3600, { coarse: true });
    const seenLocks = new Set<string>();
    let microTicks = 0;
    // Its own sounds come from its brain, lived through while it lives in front of someone
    // (command `live`, 16 Dec 2026): the first half hour.
    sim.command({ type: 'live', on: true });
    for (let i = 0; i < 2 * 3600 * 4; i++) {
      if (i === 1800 * 4) sim.command({ type: 'live', on: false });
      sim.advanceSim(0.25);
      const info = sim.snapshot().behaviour;
      expect(new Set(info.locks).size).toBe(info.locks.length);
      for (const r of info.locks) seenLocks.add(r);
      if (info.locks.includes('VOICE')) microTicks += 1;
    }
    expect(sim.getStats().lockViolations).toBe(0);
    // The run exercised most of the body: locomotion, feet, beak, head, wings, tail, posture, voice.
    expect(seenLocks.size).toBeGreaterThanOrEqual(8);
    expect(microTicks).toBeGreaterThan(0);
  }, 300_000);
});
