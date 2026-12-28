/**
 * Schema 25 (23 December 2026): three slow traces of the brain outlast a save. What a meal left on the edges of the
 * beak (`behaviour.motor.residue`; it was in the file only while the bird ate or drank), the room to stand the sight
 * cells have got used to (`behaviour.place.familiar`, a day) and the slow copy of the memory of heard sounds
 * (`behaviour.voice.trail`, a day). Before, closing and opening the program wiped the beak clean and made a day's new
 * branch and a day's new sound old at once. An older save has none of them and begins as it always did.
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { MotorCircuit } from '../../src/core/neuro/motor';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceState } from '../../src/core/neuro/place';
import { BANDS } from '../../src/core/neuro/cochlea';
import { VoiceCircuit } from '../../src/core/neuro/voice';
import type { VoiceState } from '../../src/core/neuro/voice';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const throughText = <T>(x: T): T => JSON.parse(JSON.stringify(x)) as T;
const behaviour = (sim: Simulation): BehaviourState => sim.getState().behaviour as BehaviourState;

function throughAFile(sim: Simulation): Simulation {
  const parsed = parseEnvelope(serializeEnvelope(makeEnvelope(sim.getState(), EPOCH + 1)));
  if (!parsed.ok) throw new Error(parsed.reasonTr);
  return Simulation.restore(parsed.envelope.state, { rooms: ROOMS.map((r) => ({ ...r })), tzOffsetMin: 0 });
}

describe('schema 25: what the brain carries from one hour to the next is saved', () => {
  it('is the step from 24 to 25 and adds nothing', () => {
    const step = MIGRATIONS[24]!;
    expect(step.from).toBe(24);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(25);
    const old = { behaviour: { motor: { sips: 3 }, place: { goal: -1 }, voice: { calls: 2 } } };
    expect(step.up(old)).toEqual(old);
  });

  it('a bird saved between two meals with a soiled beak is, minutes later, the bird that was never saved', () => {
    const never = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    never.advanceSim(8 * 3600, { coarse: true });
    const left = (): number => {
      const m = behaviour(never).motor;
      return m && !m.live ? (m.residue ?? 0) : 0;
    };
    let waited = 0;
    for (; left() === 0 && waited < 4 * 3600; waited += 5) never.advanceSim(5, { coarse: true });
    const soiled = left();
    expect(soiled).toBeGreaterThan(0);
    const loaded = throughAFile(never);
    expect(loaded.getState()).toEqual(never.getState());
    for (let i = 0; i < 20; i++) expect(loaded.advanceSim(30)).toEqual(never.advanceSim(30));
    expect(loaded.getState()).toEqual(never.getState());
    console.log(`MEASURED seed 51: beak soiled ${soiled.toFixed(3)} between two meals, saved ${(8 + waited / 3600).toFixed(2)} h into the run; 10 min on it is the same bird`);
  }, 240_000);

  it('the room its sight cells are used to is kept: a branch that has just appeared is still new after a load', () => {
    const stand = new Array<number>(FIELDS).fill(0.5);
    const none = new Array<number>(FIELDS).fill(0);
    const traits = { boldness: 1, impulsivity: 0.5 };
    const c = new PlaceCircuit(3, traits, null);
    let t = 0;
    const live = (x: PlaceCircuit, room: number[], at: number): number => x.choose({ stand: room, bird: none, here: 0 }, at);
    for (let i = 0; i < 6; i++) live(c, stand, (t += 1_200_000));
    const more = stand.slice();
    more[FIELDS - 2] = 1;
    live(c, more, (t += 1_200_000));
    const saved = throughText(c.exportState());
    expect(saved.familiar).toHaveLength(FIELDS);
    expect((saved.familiar as number[])[FIELDS - 2]).toBeLessThan(0.52);
    const back = new PlaceCircuit(3, traits, saved);
    for (let i = 0; i < 12; i++) {
      t += 1_200_000;
      expect(live(back, more, t)).toBe(live(c, more, t));
    }
    expect(back.exportState()).toEqual(c.exportState());
    // As a save from before: used to what it sees first.
    const { familiar: _gone, ...older } = saved;
    const old = new PlaceCircuit(3, traits, older as PlaceState);
    expect(old.exportState().familiar).toBeNull();
    live(old, more, t);
    expect((old.exportState().familiar as number[])[FIELDS - 2]).toBe(1);
  });

  it('what was newly heard is still new after a load, and fades as it would have', () => {
    const v = new VoiceCircuit(7, null);
    const bands = new Array<number>(BANDS).fill(-90);
    bands[17] = -30;
    for (let k = 0; k < 20; k++) v.hear(bands, 0.5, false, 1);
    v.rest(3600);
    const urge = v.practiceDrive();
    expect(urge).toBeGreaterThan(0.2);
    const saved = throughText(v.exportState());
    const back = new VoiceCircuit(7, saved);
    expect(back.practiceDrive()).toBe(urge);
    v.rest(6 * 3600);
    back.rest(6 * 3600);
    expect(back.practiceDrive()).toBe(v.practiceDrive());
    expect(back.exportState()).toEqual(v.exportState());
    // As a save from before, or one whose copy does not fit: the copy lies on the memory.
    const { trail, ...older } = saved;
    expect(new VoiceCircuit(7, older as VoiceState).practiceDrive()).toBe(0);
    expect(new VoiceCircuit(7, { ...saved, trail: (trail as number[]).slice(1) }).practiceDrive()).toBe(0);
  });

  it.skipIf(!PRIVATE_SAVE)("Juli's own save, written before: it loads, its beak is clean, it is used to what it sees, nothing is newly heard", () => {
    const parsed = parseEnvelope(readFileSync(path.join(__dirname, '..', 'fixtures', 'real-save', 'juli-v14.json'), 'utf8'));
    if (!parsed.ok) throw new Error(parsed.reasonTr);
    expect(parsed.envelope.schemaVersion).toBe(SCHEMA_VERSION);
    const state = parsed.envelope.state as unknown as { identity: { seed: number }; behaviour: BehaviourState };
    const b = state.behaviour;
    expect(b.motor).not.toHaveProperty('residue');
    expect(new MotorCircuit(state.identity.seed, b.motor ?? null).exportState().residue).toBe(0);
    expect(new PlaceCircuit(state.identity.seed, b.traits, b.place ?? null).exportState().familiar).toBeNull();
    expect(new VoiceCircuit(state.identity.seed, b.voice ?? null).practiceDrive()).toBe(0);
  });

  it('a save from before in the middle of a meal still has its beak as it was', () => {
    const m = new MotorCircuit(9, null);
    m.start('eat');
    const saved = throughText(m.exportState());
    (saved.live as { body: number[] }).body[27] = 0.75;
    delete saved.residue;
    expect(new MotorCircuit(9, saved).exportState().residue).toBe(0.75);
  });
});
