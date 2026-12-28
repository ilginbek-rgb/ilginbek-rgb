import { createHash } from 'node:crypto';
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS, migrate, stateChecksum } from '../../src/core/persist/migrate';
import { defaultLayout } from '../../src/core/world/layout';
import { sha256Hex } from '../../src/core/persist/sha256';
import { validateSimState } from '../../src/core/persist/validate';
import { SCHEMA_VERSION, type SimState } from '../../src/core/types';
import { makeFakeState } from '../helpers/fakeState';

describe('sha256', () => {
  it('matches FIPS 180-4 test vectors', () => {
    expect(sha256Hex('')).toBe('e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855');
    expect(sha256Hex('abc')).toBe('ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad');
    expect(sha256Hex('abcdbcdecdefdefgefghfghighijhijkijkljklmklmnlmnomnopnopq')).toBe(
      '248d6a61d20638b8e5c026930c3e6039a33ce45964ff2167f6ecedd419db06c1',
    );
    expect(sha256Hex('a'.repeat(1_000_000))).toBe('cdc76e5c9914fb9281a1c7e284d73e67f1809a48a497200e046d39ccc7112cd0');
  });

  it('agrees with node:crypto on padding boundaries and non-ASCII text', () => {
    const samples = ['ğüşıöç İĞÜŞÖÇ', 'papağan 🦜 jako', '\ud800 lone surrogate', 'x'.repeat(55), 'y'.repeat(56), 'z'.repeat(64), 'w'.repeat(119)];
    for (const s of samples) expect(sha256Hex(s)).toBe(createHash('sha256').update(s, 'utf8').digest('hex'));
  });
});

describe('canonicalJson', () => {
  it('is independent of key insertion order and round-trips through JSON.parse', () => {
    const a = { b: 1, a: [1, { y: 2, x: 'ç' }], c: { z: null, e: true } };
    const b = { c: { e: true, z: null }, a: [1, { x: 'ç', y: 2 }], b: 1 };
    expect(canonicalJson(a)).toBe(canonicalJson(b));
    expect(canonicalJson(a)).toBe('{"a":[1,{"x":"ç","y":2}],"b":1,"c":{"e":true,"z":null}}');
    const s = makeFakeState();
    const text = canonicalJson(s);
    expect(canonicalJson(JSON.parse(text))).toBe(text);
  });

  it('rejects values that are not plain JSON', () => {
    expect(() => canonicalJson({ a: Number.NaN })).toThrow();
    expect(() => canonicalJson({ a: Number.POSITIVE_INFINITY })).toThrow();
    expect(() => canonicalJson([1, undefined])).toThrow();
    expect(() => canonicalJson({ d: new Map() })).toThrow();
    expect(() => canonicalJson({ f: () => 1 })).toThrow();
    expect(canonicalJson({ a: undefined, b: 1 })).toBe('{"b":1}');
  });
});

describe('envelope', () => {
  const state = makeFakeState();
  const env = makeEnvelope(state, 1_765_000_000_000);
  const text = serializeEnvelope(env);

  it('round-trips a state exactly', () => {
    expect(env.app).toBe('papagan');
    expect(env.schemaVersion).toBe(SCHEMA_VERSION);
    const r = parseEnvelope(text);
    expect(r.ok).toBe(true);
    if (!r.ok) return;
    expect(r.envelope.state).toEqual(state);
    expect(r.envelope.savedAtRealMs).toBe(1_765_000_000_000);
    expect(r.migratedFrom).toBeUndefined();
    // Indented / reordered text with the same values is still valid.
    expect(parseEnvelope(JSON.stringify(JSON.parse(text), null, 2)).ok).toBe(true);
  });

  it('the fixture passes structural validation', () => {
    expect(validateSimState(state)).toEqual([]);
  });

  const failCases: Array<[string, string, string]> = [
    ['empty file', '', 'empty'],
    ['whitespace file', '  \n', 'empty'],
    ['truncated file', text.slice(0, Math.floor(text.length / 2)), 'json'],
    ['garbage', '\u0000\u0001garbage{{{', 'json'],
    ['wrong app', text.replace('"app":"papagan"', '"app":"baska"'), 'app'],
    ['JSON array', '[1,2,3]', 'app'],
    ['newer schema', text.replace(`"schemaVersion":${SCHEMA_VERSION}`, `"schemaVersion":${SCHEMA_VERSION + 1}`), 'newer'],
    ['bad schema value', text.replace(`"schemaVersion":${SCHEMA_VERSION}`, '"schemaVersion":"x"'), 'schema'],
    ['checksum mismatch (value changed)', text.replace('"name":"Boncuk"', '"name":"Bonçuk"'), 'checksum'],
    ['missing checksum', text.replace(/"checksum":"[0-9a-f]{64}",/, ''), 'checksum'],
  ];
  for (const [label, input, code] of failCases) {
    it(`refuses: ${label}`, () => {
      const r = parseEnvelope(input);
      expect(r.ok).toBe(false);
      if (r.ok) return;
      expect(r.code).toBe(code);
      expect(r.reasonTr.length).toBeGreaterThan(10);
    });
  }

  it('the newer-schema message is Turkish and says the file was not touched', () => {
    const r = parseEnvelope(text.replace(`"schemaVersion":${SCHEMA_VERSION}`, `"schemaVersion":${SCHEMA_VERSION + 1}`));
    expect(r.ok).toBe(false);
    if (r.ok) return;
    expect(r.reasonTr).toContain(`v${SCHEMA_VERSION + 1}`);
    expect(r.reasonTr).toContain('dokunulmadı');
  });

  it('refuses structurally invalid states even with a correct checksum', () => {
    const bad = JSON.parse(text) as { state: Record<string, unknown>; checksum: string };
    delete (bad.state.bio as Record<string, unknown>).lean;
    bad.checksum = stateChecksum(bad.state);
    const r = parseEnvelope(JSON.stringify(bad));
    expect(r.ok).toBe(false);
    if (!r.ok) {
      expect(r.code).toBe('invalid');
      expect(r.reasonTr).toContain('bio.lean');
    }
  });

  it('refuses numbers that overflow to Infinity', () => {
    const r = parseEnvelope(text.replace(/"simTimeMs":\d+/, '"simTimeMs":1e999'));
    expect(r.ok).toBe(false);
  });

  it('makeEnvelope refuses non-JSON state', () => {
    const s = { ...state, speed: Number.NaN } as SimState;
    expect(() => makeEnvelope(s, 1)).toThrow();
  });
});

/** Builds a file in the synthetic v0 layout (see migrate.ts). */
function v0Text(state: SimState): string {
  const v0 = JSON.parse(JSON.stringify(state)) as Record<string, any>;
  v0.rngStreams = v0.rng;
  delete v0.rng;
  delete v0.identity.species;
  delete v0.options.tzOffsetMin;
  delete v0.options.circadianOffsetMs;
  return JSON.stringify({ app: 'papagan', schemaVersion: 0, savedAtRealMs: 42, checksum: stateChecksum(v0), state: v0 });
}

describe('migration', () => {
  it('has a contiguous table up to the current schema', () => {
    MIGRATIONS.forEach((m, i) => expect(m.from).toBe(i));
    expect(MIGRATIONS.length).toBe(SCHEMA_VERSION);
  });

  it('migrates a synthetic v0 file to the current schema', () => {
    const state = makeFakeState({ seed: 7 });
    const r = parseEnvelope(v0Text(state));
    expect(r.ok).toBe(true);
    if (!r.ok) return;
    expect(r.migratedFrom).toBe(0);
    expect(r.envelope.schemaVersion).toBe(SCHEMA_VERSION);
    expect(r.envelope.checksum).toBe(stateChecksum(r.envelope.state));
    // v0 -> v1 fills the options; v1 -> v2 gives the bird its neural brain and v2 -> v3 its decision
    // circuit, with nothing learned yet, and furnishes the room with the single perch; v3 -> v4
    // records the bird's sex (the fake state already has it) and moves the perch; v4 -> v5 gives it
    // its place circuit, with nothing learned yet; v6 -> v7 its gaze circuit, with nothing seen yet; v8 -> v9 its vocal learning circuit, with nothing heard yet; v9 -> v10 an empty egg list in the world and an
    // unwired hypothalamus (the body's reproductive state, gut calcium and ledger entries the fake state already has);
    // v12 -> v13 nothing seen yet of what another program draws round the head (16 Dec 2026);
    // v13 -> v14 changes nothing here: the bird has no learned recognition memory to put back (17 Dec 2026);
    // v15 -> v16 no weighed flight seconds yet (the fake state's bio already has its full flight store; 18 Dec 2026);
    // v18 -> v19 no circuit of stretching yet (23 Dec 2026).
    // v20 -> v21 no circuit of the feet yet (23 Dec 2026).
    const expected = {
      ...state,
      world: { ...(state.world as object), layout: defaultLayout(), eggs: [], nextEggId: 1 },
      options: { ...state.options, tzOffsetMin: 0, circadianOffsetMs: 0 },
      behaviour: { ...(state.behaviour as object), neuro: null, arousal: 0, heardAtMs: 0, livedAtMs: 0, alertSide: 1, selfVoiceUntilMs: 0, decision: null, place: null, gaze: null, voice: null, hypo: null, nearThings: null, flightWork: 0, morsel: null, stretch: null, feet: null },
    };
    expect(r.envelope.state).toEqual(expected);
  });

  it('migrate() refuses newer and foreign data', () => {
    expect(() => migrate({ app: 'papagan', schemaVersion: SCHEMA_VERSION + 1, state: {} })).toThrow(/daha yeni/);
    expect(() => migrate({ app: 'other', schemaVersion: 1, state: {} })).toThrow();
    expect(() => migrate('x')).toThrow();
  });
});
