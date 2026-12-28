/**
 * The neural brain's weights in the save file as base64 doubles (schema 12, 16 December 2026;
 * src/core/persist/weights64.ts, docs/GORME-TANIMA-TASARIM.md, slice 3).
 *
 * What must hold: nothing is rounded (every weight comes back as the same double), a brain loaded
 * from the new file lives on exactly as one loaded from the old file, Juli's own schema-11 save
 * opens and is written anew in the new form, and a broken file is refused with a reason.
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { NeuralBrain, type NeuroState } from '../../src/core/neuro/circuit';
import { CENTRE_COLS, CENTRE_ROWS, CENTRE_SPAN, COLOUR_COLS, COLOUR_ROWS, EYE_COLS, EYE_ROWS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN } from '../../src/core/neuro/retina';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { stateChecksum } from '../../src/core/persist/migrate';
import { decodeDoubles, encodeDoubles, packState, unpackState } from '../../src/core/persist/weights64';
import { SCHEMA_VERSION, type SimState } from '../../src/core/types';
import { PEOPLE, room, sample, withPerson } from '../helpers/faces';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
// Juli's last schema-11 save (16 December 2026, 17:53:05), kept apart: juli-live.json follows the living bird and is now schema 12.
const FILE = path.join(__dirname, '..', 'fixtures', 'real-save', 'juli-v11.json');

/** Same doubles, element by element (`Object.is`: 0 and -0 differ, as they do in the brain's arithmetic). */
function sameDoubles(a: readonly number[], b: readonly number[]): boolean {
  return a.length === b.length && a.every((x, i) => Object.is(x, b[i]));
}

type Behaviour = { neuro: NeuroState | null } & Record<string, unknown>;
const behaviourOf = (s: SimState): Behaviour => (s as unknown as { behaviour: Behaviour }).behaviour;
const seedOf = (s: SimState): number => (s as unknown as { identity: { seed: number } }).identity.seed;

function parseOk(text: string): { state: SimState; migratedFrom?: number } {
  const r = parseEnvelope(text);
  if (!r.ok) throw new Error(`save does not parse: ${r.reasonTr}`);
  return { state: r.envelope.state, migratedFrom: r.migratedFrom };
}

describe('the neural weights in the save file', () => {
  it('base64 doubles give back every value exactly', () => {
    const odd = [0, -0, 5e-324, -5e-324, 2.2250738585072014e-308, 1.7976931348623157e308, -1.5, 0.1 + 0.2, 1 / 3, 123456.789];
    // Many doubles from an integer recurrence (deterministic): every byte pattern position used.
    const many: number[] = [];
    let x = 12345;
    for (let i = 0; i < 4099; i++) {
      x = (x * 1103515245 + 12345) % 2147483648;
      many.push((x / 2147483648 - 0.5) * 10 ** ((i % 9) - 4));
    }
    for (const values of [[], odd, many, odd.slice(0, 1), odd.slice(0, 2), odd.slice(0, 3)]) {
      const text = encodeDoubles(values);
      expect(text.length).toBe(Math.ceil((values.length * 8) / 3) * 4);
      expect(sameDoubles(decodeDoubles(text), values)).toBe(true);
    }
    expect(() => encodeDoubles([1, Number.NaN])).toThrow();
    expect(() => encodeDoubles([Number.POSITIVE_INFINITY])).toThrow();
    expect(() => encodeDoubles(['1' as unknown as number])).toThrow();
    expect(() => decodeDoubles('AAAA')).toThrow(); // three bytes: not a whole double
    expect(() => decodeDoubles('AAA')).toThrow(); // not a multiple of four characters
    expect(() => decodeDoubles(encodeDoubles([1]).replace('A', '*'))).toThrow();
    expect(() => decodeDoubles('AAAAAAAA+H8=')).toThrow(); // the bytes of a NaN
  });

  it('packing and unpacking touch only the neural weights and change nothing they are given', () => {
    const state = { behaviour: { neuro: { weights: { 'A>B': [0.5, -0.25], 'A>B@c': [0.5, 0] }, rng: [1, 2] }, voice: { weights: { x: [1] } } }, tick: 3 };
    const before = canonicalJson(state);
    const packed = packState(state);
    expect(canonicalJson(state)).toBe(before);
    expect(typeof packed.behaviour.neuro.weights['A>B']).toBe('string');
    expect(packed.behaviour.voice).toBe(state.behaviour.voice);
    expect(packed.behaviour.neuro.rng).toBe(state.behaviour.neuro.rng);
    expect(canonicalJson(unpackState(packed))).toBe(before);
    expect(unpackState(state)).toEqual(state);
    expect(packState(packed)).toEqual(packed);
    for (const s of [null, 7, { behaviour: null }, { behaviour: { neuro: null } }, { behaviour: { neuro: { weights: null } } }]) {
      expect(packState(s)).toBe(s);
      expect(unpackState(s)).toBe(s);
    }
  });

  it.skipIf(!PRIVATE_SAVE)("Juli's own schema-11 save opens, is written in the new form, and every weight survives", () => {
    const oldText = readFileSync(FILE, 'utf8');
    expect((JSON.parse(oldText) as { schemaVersion: number }).schemaVersion).toBe(11);
    const old = parseOk(oldText);
    expect(old.migratedFrom).toBe(11);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(12);

    const newText = serializeEnvelope(makeEnvelope(old.state, 1_797_000_000_000));
    const file = JSON.parse(newText) as { schemaVersion: number; state: { behaviour: { neuro: { weights: Record<string, unknown> } } } };
    expect(file.schemaVersion).toBe(SCHEMA_VERSION);
    const inFile = Object.values(file.state.behaviour.neuro.weights);
    expect(inFile.length).toBeGreaterThan(0);
    expect(inFile.every((v) => typeof v === 'string')).toBe(true);

    const back = parseOk(newText);
    expect(back.migratedFrom).toBeUndefined();
    const a = behaviourOf(old.state).neuro as NeuroState;
    const b = behaviourOf(back.state).neuro as NeuroState;
    expect(Object.keys(b.weights).sort()).toEqual(Object.keys(a.weights).sort());
    for (const k of Object.keys(a.weights)) expect(sameDoubles(b.weights[k] as number[], a.weights[k] as number[]), k).toBe(true);
    // Everything but the neural weights is the same JSON as before.
    const rest = (s: SimState): string => canonicalJson({ ...(s as object), behaviour: { ...behaviourOf(s), neuro: { ...(behaviourOf(s).neuro as object), weights: null } } });
    expect(rest(back.state)).toBe(rest(old.state));
    // Written again it is the same text (the form is fixed: same state, same file).
    expect(serializeEnvelope(makeEnvelope(back.state, 1_797_000_000_000))).toBe(newText);
    console.log(`MEASURED save file: schema 11 ${(oldText.length / 1e6).toFixed(3)} MB, schema ${SCHEMA_VERSION} ${(newText.length / 1e6).toFixed(3)} MB (${((100 * newText.length) / oldText.length).toFixed(1)}%)`);
    expect(newText.length).toBeLessThan(0.62 * oldText.length);
  });

  it.skipIf(!PRIVATE_SAVE)('a brain loaded from the new file lives on exactly as one loaded from the old file', () => {
    const old = parseOk(readFileSync(FILE, 'utf8'));
    const back = parseOk(serializeEnvelope(makeEnvelope(old.state, 1_797_000_000_000)));
    const seed = seedOf(old.state);
    const fromOld = new NeuralBrain(seed, behaviourOf(old.state).neuro);
    const fromNew = new NeuralBrain(seed, behaviourOf(back.state).neuro);
    expect(fromOld.awake).toBe(true);
    expect(fromNew.awake).toBe(true);
    // 20 s of a face swaying at the desk and of a quiet room, the same for both.
    const body = { stress: 0, socialNeed: 0.4, asleep: false, vocalising: false, light: 1 };
    const bands = new Array<number>(64).fill(-90);
    const o = (1 - FOVEA_SPAN) / 2;
    const ch = (CENTRE_SPAN * (4 / 3) * CENTRE_ROWS) / CENTRE_COLS;
    let steps = 0;
    for (let i = 0; i < 200; i++) {
      const s = withPerson(PEOPLE.a, { cx: 0.5 + 0.05 * Math.sin(i / 7), cy: 0.5, scale: 1, yaw: 0.3 * Math.sin(i / 11), roll: 0, blink: i % 30 === 0 ? 1 : 0, light: 1, lightSide: 0 }, room());
      const cells = sample(s, 0, 0, 1, 1, EYE_COLS, EYE_ROWS, i, 0.01, false);
      const fovea = sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, FOVEA_COLS, FOVEA_ROWS, i, 0.01, false);
      const colour = sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, COLOUR_COLS, COLOUR_ROWS, i, 0.01, true);
      const centre = sample(s, 0.5 - CENTRE_SPAN / 2, 0.5 - ch / 2, CENTRE_SPAN, ch, CENTRE_COLS, CENTRE_ROWS, i, 0.01, false);
      for (const brain of [fromOld, fromNew]) brain.see(cells, 0.1, fovea, colour, centre);
      const a = fromOld.listen(bands, 0.1, body);
      const b = fromNew.listen(bands, 0.1, body);
      expect(canonicalJson(b), `step ${i}`).toBe(canonicalJson(a));
      steps++;
    }
    expect(steps).toBe(200);
    expect(canonicalJson(fromNew.exportState())).toBe(canonicalJson(fromOld.exportState()));
  });

  it.skipIf(!PRIVATE_SAVE)('a file whose weight text is broken is refused with a reason, even with a fitting checksum', () => {
    const old = parseOk(readFileSync(FILE, 'utf8'));
    const file = JSON.parse(serializeEnvelope(makeEnvelope(old.state, 1_797_000_000_000))) as {
      checksum: string;
      state: { behaviour: { neuro: { weights: Record<string, string> } } };
    };
    const key = Object.keys(file.state.behaviour.neuro.weights)[0] as string;
    for (const broken of ['AAAA', `*${(file.state.behaviour.neuro.weights[key] as string).slice(1)}`, 'AAAAAAAA+H8=']) {
      const bad = structuredClone(file);
      bad.state.behaviour.neuro.weights[key] = broken;
      bad.checksum = stateChecksum(bad.state);
      const r = parseEnvelope(JSON.stringify(bad));
      expect(r.ok).toBe(false);
      if (!r.ok) {
        expect(r.code).toBe('invalid');
        expect(r.reasonTr).toMatch(/ağırlık/);
      }
    }
  });
});
