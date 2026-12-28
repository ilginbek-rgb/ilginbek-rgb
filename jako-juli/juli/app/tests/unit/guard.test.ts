/**
 * Guard invariant: whatever the host does with its screens, the bird's anchor stays inside an
 * existing room. Losing its room re-homes the bird to the stand with a 'rehomed' event.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { stateChecksum } from '../../src/core/persist/migrate';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { Command, RoomSpec, SimEvent, Snapshot } from '../../src/core/types';
import type { WorldState } from '../../src/core/world/types';

const EPOCH = Date.UTC(2026, 11, 1);
const MAIN: RoomSpec = { key: 'main', widthDip: 1920, heightDip: 1040, primary: true };

function newSim(seed = 51, rooms: RoomSpec[] = [MAIN]): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms, tzOffsetMin: 0, name: 'Deneme' });
  sim.setStrict(true);
  return sim;
}

function problem(snap: Snapshot): string | null {
  const room = snap.rooms.find((r) => r.primary);
  if (!room) return 'no primary room';
  const b = snap.bird;
  if (b.room !== room.key) return `bird in room ${b.room}, primary is ${room.key}`;
  if (!(b.x >= 0 && b.x <= room.widthDip && b.y >= 0 && b.y <= room.heightDip)) {
    return `bird at ${b.x},${b.y} outside ${room.widthDip}x${room.heightDip}`;
  }
  if (b.mode === 'flying') {
    if (b.surfaceId !== null) return 'flying with a surface';
  } else if (!snap.surfaces.some((s) => s.id === b.surfaceId)) {
    return `standing on unknown surface ${String(b.surfaceId)}`;
  }
  for (const s of snap.surfaces) {
    if (s.room !== room.key) return `surface ${s.id} in room ${s.room}`;
    if (Math.min(s.x0, s.x1) < 0 || Math.max(s.x0, s.x1) > room.widthDip) return `surface ${s.id} outside the room in x`;
    if (Math.min(s.y0, s.y1) < 0 || Math.max(s.y0, s.y1) > room.heightDip) return `surface ${s.id} outside the room in y`;
  }
  for (const d of snap.droppings) {
    if (!(d.x >= 0 && d.x <= room.widthDip && d.y >= 0 && d.y <= room.heightDip)) return `dropping ${d.id} outside the room`;
  }
  return null;
}

describe('setRooms', () => {
  it.each([1, 2, 3])('random add / remove / resize / scale sequences never leave the bird outside a room (seed %i)', (seed) => {
    const rng = new Rng(1000 + seed);
    const sim = newSim(50 + seed);
    sim.advanceSim(8 * 3600, { coarse: true });
    let rooms: RoomSpec[] = [{ ...MAIN }];
    let rehomes = 0;
    let layouts = 0;
    for (let step = 0; step < 250; step++) {
      const roll = rng.next();
      if (roll < 0.2 && rooms.length < 4) {
        rooms.push({ key: `ekran-${step}`, widthDip: 600 + rng.int(3000), heightDip: 400 + rng.int(1800), primary: false });
      } else if (roll < 0.4 && rooms.length > 1) {
        rooms.splice(rng.int(rooms.length), 1);
      } else if (roll < 0.6) {
        const room = rooms[rng.int(rooms.length)] as RoomSpec;
        room.widthDip = 200 + rng.int(4000);
        room.heightDip = 150 + rng.int(2200);
      } else if (roll < 0.75) {
        // DPI scale change: every size is multiplied.
        const k = [0.5, 0.8, 1.25, 1.5, 2][rng.int(5)] as number;
        rooms = rooms.map((r) => ({ ...r, widthDip: r.widthDip * k, heightDip: r.heightDip * k }));
      } else if (roll < 0.9) {
        const pick = rng.int(rooms.length);
        rooms = rooms.map((r, i) => ({ ...r, primary: i === pick }));
      } else {
        expect(sim.command({ type: 'setBirdSize', lengthDip: 80 + rng.int(181) }).ok).toBe(true);
      }
      const events = sim.setRooms(rooms.map((r) => ({ ...r })));
      layouts += 1;
      rehomes += events.filter((e) => e.type === 'rehomed').length;
      expect(problem(sim.snapshot()), `after layout ${step}`).toBeNull();
      // Let the bird move on in the new layout, sometimes mid-flight when the next change comes.
      const seconds = rng.next() < 0.5 ? 0.05 + rng.next() * 20 : 60 + rng.int(600);
      const more = seconds < 30 ? sim.advanceSim(seconds) : sim.advanceSim(seconds, { coarse: true });
      rehomes += more.filter((e) => e.type === 'rehomed').length;
      expect(problem(sim.snapshot()), `after advancing past layout ${step}`).toBeNull();
    }
    expect(layouts).toBe(250);
    // The guard itself never had to step in: every re-home came from a lost or changed primary room.
    expect(sim.getStats().rehomes).toBe(rehomes);
    expect(sim.getStats().lockViolations).toBe(0);
    // The bird still lives normally afterwards.
    sim.setRooms([MAIN]);
    const food0 = sim.getState().bio.ledger.foodInG;
    sim.command({ type: 'emptyFoodCup' });
    sim.command({ type: 'addFood', foodId: 'pellet', grams: 50 });
    sim.command({ type: 'refillWater' });
    sim.advanceSim(86_400, { coarse: true });
    expect(sim.getState().bio.ledger.foodInG - food0).toBeGreaterThan(10);
    expect(problem(sim.snapshot())).toBeNull();
  });

  it('fine-step fuzz: layouts change every few ticks while the bird is walking, climbing or flying', () => {
    const rng = new Rng(77);
    const sim = newSim();
    sim.advanceSim(9 * 3600, { coarse: true });
    const modes = new Set<string>();
    for (let step = 0; step < 1500; step++) {
      sim.advanceSim(0.05 * (1 + rng.int(40)));
      modes.add(sim.snapshot().bird.mode);
      const w = 300 + rng.int(3000);
      const h = 250 + rng.int(1500);
      sim.setRooms([{ key: 'main', widthDip: w, heightDip: h, primary: true }]);
      const bad = problem(sim.snapshot());
      if (bad) throw new Error(`step ${step}: ${bad}`);
    }
    expect(modes.has('perched')).toBe(true);
    expect(sim.getStats().lockViolations).toBe(0);
  });

  it('removing the primary room re-homes the bird to the perch of the new primary room', () => {
    const second: RoomSpec = { key: 'yan', widthDip: 1280, heightDip: 720, primary: false };
    const sim = newSim(51, [MAIN, second]);
    sim.advanceSim(10 * 3600, { coarse: true });
    const events = sim.setRooms([{ ...second, primary: true }]);
    const rehomed = events.filter((e): e is Extract<SimEvent, { type: 'rehomed' }> => e.type === 'rehomed');
    expect(rehomed).toHaveLength(1);
    expect(rehomed[0]?.reason).toMatch(/tüneğine taşındı/);
    const snap = sim.snapshot();
    expect(snap.bird.room).toBe('yan');
    expect(snap.bird.surfaceId).toBe('stand-perch');
    expect(snap.bird.mode).toBe('perched');
    expect(snap.behaviour.id).toBe('perchIdle');
    expect(problem(snap)).toBeNull();
  });

  it('a resize of the same room keeps the bird on its surface without a re-home', () => {
    const sim = newSim();
    sim.advanceSim(2 * 3600, { coarse: true });
    const before = sim.snapshot().bird;
    expect(before.surfaceId).toBe('stand-perch');
    const events = sim.setRooms([{ ...MAIN, widthDip: 1280, heightDip: 720 }]);
    expect(events.some((e) => e.type === 'rehomed')).toBe(false);
    const after = sim.snapshot();
    expect(after.bird.surfaceId).toBe('stand-perch');
    expect(after.rooms).toEqual([{ ...MAIN, widthDip: 1280, heightDip: 720 }]);
    expect(problem(after)).toBeNull();
    // The same rooms again: nothing happens at all.
    const state = sim.getState();
    expect(sim.setRooms([{ ...MAIN, widthDip: 1280, heightDip: 720 }])).toEqual([]);
    expect(sim.getState()).toEqual(state);
  });

  it('unusable room lists are refused with a note and the old layout stays', () => {
    const sim = newSim();
    const before = sim.snapshot();
    for (const bad of [[], [{ key: '', widthDip: 100, heightDip: 100, primary: true }], [{ key: 'x', widthDip: Number.NaN, heightDip: 5, primary: true }]]) {
      const events = sim.setRooms(bad);
      expect(events).toHaveLength(1);
      expect(events[0]?.type).toBe('note');
    }
    expect(sim.setRooms(null as unknown as RoomSpec[])[0]?.type).toBe('note');
    expect(sim.snapshot().rooms).toEqual(before.rooms);
    expect(sim.snapshot().surfaces).toEqual(before.surfaces);
  });
});

describe('guard and owner moves', () => {
  // 'bringHome' (the owner carried the bird to its roost) was removed on 11 Dec 2026 at the
  // user's word: "gercek ve kara alan bir papaganda nasil papagani yuvasina getir tusu olabilir
  // cok sacma". The command is refused now (shellValidate); the world's own re-homing stays.
  it('there is no command that carries the bird home', () => {
    const sim = newSim();
    expect(sim.command({ type: 'bringHome' } as unknown as Command).ok).toBe(false);
  });

  it('a saved state with the bird outside every room is repaired on the first step', () => {
    const sim = newSim();
    sim.advanceSim(3600, { coarse: true });
    for (const [x, y] of [
      [1e9, 100],
      [-50, 100],
      [100, -1],
      [100, 1e7],
    ]) {
      const state = sim.getState();
      const ws = state.world as WorldState;
      ws.bird.x = x as number;
      ws.bird.y = y as number;
      const broken = Simulation.restore(state, { rooms: [MAIN], tzOffsetMin: 0 });
      const events = broken.advanceSim(0.05);
      expect(events.some((e) => e.type === 'rehomed'), `${x},${y}`).toBe(true);
      expect(problem(broken.snapshot())).toBeNull();
      expect(broken.snapshot().bird.surfaceId).toBe('stand-perch');
    }
    // A position that became null in JSON (NaN) is repaired as well.
    const state = JSON.parse(JSON.stringify(sim.getState())) as ReturnType<Simulation['getState']>;
    (state.world as { bird: { x: unknown } }).bird.x = null;
    const broken = Simulation.restore(state, { rooms: [MAIN], tzOffsetMin: 0 });
    expect(broken.advanceSim(0.05).some((e) => e.type === 'rehomed')).toBe(true);
    expect(problem(broken.snapshot())).toBeNull();
  });

  it('setBirdSize rescales the world, keeps the bird seated and refuses sizes outside the limits', () => {
    const sim = newSim();
    sim.advanceSim(2 * 3600, { coarse: true });
    const perchBefore = sim.snapshot().surfaces.find((s) => s.id === 'stand-perch');
    expect(sim.command({ type: 'setBirdSize', lengthDip: 220 }).ok).toBe(true);
    const snap = sim.snapshot();
    const perchAfter = snap.surfaces.find((s) => s.id === 'stand-perch');
    expect(snap.bird.lengthDip).toBe(220);
    expect((perchAfter?.x1 ?? 0) - (perchAfter?.x0 ?? 0)).toBeGreaterThan((perchBefore?.x1 ?? 0) - (perchBefore?.x0 ?? 0));
    expect(snap.bird.surfaceId).toBe('stand-perch');
    expect(snap.bird.y).toBeCloseTo(perchAfter?.y0 ?? -1, 9);
    expect(problem(snap)).toBeNull();
    for (const bad of [1, 5000, Number.NaN]) {
      const result = sim.command({ type: 'setBirdSize', lengthDip: bad });
      expect(result.ok).toBe(false);
      expect(result.messageTr?.length ?? 0).toBeGreaterThan(5);
    }
    expect(sim.snapshot().bird.lengthDip).toBe(220);
    expect(sim.advanceSim(1).some((e) => e.type === 'rehomed')).toBe(false);
  });
});

describe('a save written with other furniture', () => {
  const ENV = { rooms: [MAIN], tzOffsetMin: 0 };
  /** A save as the schema migration hands it over: the new layout, the bird and a dropping still where the play stand was. */
  const oldSave = (change: (world: WorldState, behaviour: { travel: unknown }) => void): Simulation => {
    const sim = newSim();
    sim.advanceSim(3 * 3600, { coarse: true });
    const state = sim.getState();
    const world = state.world as WorldState;
    world.droppings.push({ id: world.nextDroppingId++, room: 'main', x: 1400, y: 880, surfaceId: 'stand-tray', bornSimMs: state.simTimeMs, faecesG: 0.5, uratesG: 0.1, liquidMl: 0.4, tint: [0.3, 0.4, 0.2] });
    change(world, state.behaviour as { travel: unknown });
    const back = Simulation.restore(state, ENV);
    back.setStrict(true);
    return back;
  };
  const settled = (sim: Simulation): void => {
    const events = sim.advanceSim(0.05);
    const rehomed = events.filter((e): e is Extract<SimEvent, { type: 'rehomed' }> => e.type === 'rehomed');
    expect(rehomed).toHaveLength(1);
    expect(rehomed[0]?.reason).toMatch(/eşyaları değişti/);
    const snap = sim.snapshot();
    const perch = snap.surfaces.find((f) => f.id === 'stand-perch');
    expect(snap.bird.surfaceId).toBe('stand-perch');
    expect(snap.bird.mode).toBe('perched');
    expect(snap.bird.y).toBeCloseTo(perch?.y0 ?? -1, 6);
    expect(snap.bird.x).toBeGreaterThan(perch?.x0 ?? Infinity);
    expect(snap.bird.x).toBeLessThan(perch?.x1 ?? -Infinity);
    expect(problem(snap)).toBeNull();
    const ground = snap.surfaces.find((f) => f.id === 'ground');
    for (const d of snap.droppings) {
      const on = snap.surfaces.find((f) => f.id === d.surfaceId);
      expect(on, `dropping ${d.id}`).toBeDefined();
      expect(d.y).toBeCloseTo(on?.y0 ?? -1, 6);
    }
    expect(snap.droppings.some((d) => d.surfaceId === 'ground' && d.x === 1400 && d.y === ground?.y0)).toBe(true);
    // It lives on from there.
    sim.advanceSim(6 * 3600, { coarse: true });
    expect(problem(sim.snapshot())).toBeNull();
    expect(sim.getStats().lockViolations).toBe(0);
    expect(sim.getStats().rehomes).toBe(1);
  };

  it('a bird that sat where the old perch was is put on the perch there is', () => {
    settled(
      oldSave((world) => {
        world.bird = { ...world.bird, surfaceId: 'stand-perch', mode: 'perched', u: 0.65, x: 1478.8, y: 719.6 };
      }),
    );
  });

  it('so is a bird that sat on a perch that no longer exists', () => {
    settled(
      oldSave((world) => {
        world.bird = { ...world.bird, surfaceId: 'wall-perch-top', mode: 'perched', u: 0.5, x: 915.8, y: 245.4 };
      }),
    );
  });

  it('and one that was on its way over furniture that no longer exists', () => {
    settled(
      oldSave((world, behaviour) => {
        world.bird = { ...world.bird, surfaceId: 'stand-pole', mode: 'climbing', u: 0.4, x: 1420.8, y: 800 };
        behaviour.travel = {
          legs: [{ kind: 'climb', sb: 'stand-pole', ub: 0 }, { kind: 'hop', sb: 'stand-perch', ub: 0.6 }],
          index: 0, phase: 'move', t: 0.2, dur: 3, x0: 1420.8, y0: 900, x1: 1420.8, y1: 738, airS: 0, landed: false, cruiseS: 0, arcDip: 0, endFacing: 0,
        };
      }),
    );
  });

  it('a schema 3 save (perch near the top, no sex on record) comes back with a female bird on the perch at the bottom', () => {
    const sim = newSim();
    sim.advanceSim(3 * 3600, { coarse: true });
    const state = JSON.parse(JSON.stringify(sim.getState())) as Record<string, any>;
    delete state.identity.sex;
    // The room as schema 3 furnished it: the perch hanging near the top, the bird sitting on it.
    state.world.layout = { furniture: 'perch', standU: 0.58, standV: 0.16, wallPerches: [] };
    state.world.bird = { ...state.world.bird, surfaceId: 'stand-perch', mode: 'perched', u: 0.65, x: 1155.6, y: 166.4 };
    state.behaviour.travel = null;
    const text = JSON.stringify({ app: 'papagan', schemaVersion: 3, savedAtRealMs: 42, checksum: stateChecksum(state), state });
    const parsed = parseEnvelope(text);
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    expect(parsed.migratedFrom).toBe(3);
    expect(parsed.envelope.state.identity.sex).toBe('female');
    const back = Simulation.restore(parsed.envelope.state, ENV);
    back.setStrict(true);
    const events = back.advanceSim(0.05);
    expect(events.filter((e) => e.type === 'rehomed')).toHaveLength(1);
    const snap = back.snapshot();
    const perch = snap.surfaces.find((f) => f.id === 'stand-perch');
    expect(perch?.y0).toBeCloseTo(P('world.perchV') * 1040, 6);
    expect(snap.bird.surfaceId).toBe('stand-perch');
    expect(snap.bird.y).toBeCloseTo(perch?.y0 ?? -1, 6);
    expect(problem(snap)).toBeNull();
    back.advanceSim(6 * 3600, { coarse: true });
    expect(problem(back.snapshot())).toBeNull();
    expect(back.getStats().lockViolations).toBe(0);
  });

  it('a save written with the furniture there is restores without a move', () => {
    const sim = newSim();
    sim.advanceSim(3 * 3600, { coarse: true });
    const back = Simulation.restore(sim.getState(), ENV);
    expect(back.advanceSim(0.05).some((e) => e.type === 'rehomed')).toBe(false);
    expect(back.getStats().rehomes).toBe(0);
  });
});
