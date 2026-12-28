/**
 * Schema 15 (17 December 2026): the step `v14ToV15` (`persist/migrate.ts`) adds three fields of the
 * place circuit as null: `seenMs` (read as `lastMs`), `fast` and `fastMs`. The slice they came with
 * (looks between choices, a fast part of the novelty cells' tiredness) was turned off before it went
 * in: `fast` and `fastMs` stay null, so an old bird goes on exactly from where its habituation stood.
 *
 * `tests/fixtures/real-save/juli-live.json` is Juli's own save (schema 12).
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { unpackState } from '../../src/core/persist/weights64';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimState } from '../../src/core/types';
import { SCHEMA_VERSION } from '../../src/core/types';
import { CLI_ROOMS } from '../../scripts/sim-cli';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const FILE = path.join(__dirname, '..', 'fixtures', 'real-save', 'juli-live.json');
const ENV = { rooms: CLI_ROOMS, tzOffsetMin: 0 };
const step15 = MIGRATIONS[14] as (typeof MIGRATIONS)[number];
type Place = { known: number[] | null; lastMs: number | null; seenMs?: number | null; fast?: number[] | null; fastMs?: number | null } & Record<string, unknown>;

function read(): { text: string; state: SimState } {
  const text = readFileSync(FILE, 'utf8');
  const parsed = parseEnvelope(text);
  if (!parsed.ok) throw new Error(parsed.reasonTr);
  expect(parsed.migratedFrom).toBe(12);
  expect(parsed.envelope.schemaVersion).toBe(SCHEMA_VERSION);
  return { text, state: parsed.envelope.state as SimState };
}

/** Every number in the tree that is not finite, by its path. */
function notFinite(x: unknown, p = ''): string[] {
  if (typeof x === 'number') return Number.isFinite(x) ? [] : [`${p} = ${x}`];
  if (Array.isArray(x)) return x.flatMap((v, i) => notFinite(v, `${p}[${i}]`)).slice(0, 20);
  if (x && typeof x === 'object') return Object.entries(x).flatMap(([k, v]) => notFinite(v, `${p}.${k}`)).slice(0, 20);
  return [];
}

const placeOf = (s: unknown): Place => (s as { behaviour: { place: Place } }).behaviour.place;

describe.skipIf(!PRIVATE_SAVE)('schema 15: short-term habituation of the place cells', () => {
  it('is the step from 14 to 15', () => {
    expect(step15.from).toBe(14);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(15);
  });

  it("Juli's save reaches schema 15 with the three new fields null and every other value as the step to 14 left it", () => {
    const raw = JSON.parse(readFileSync(FILE, 'utf8')) as { schemaVersion: number; state: Record<string, unknown> };
    expect(raw.schemaVersion).toBe(12);
    let s = unpackState(raw.state);
    for (let v = raw.schemaVersion; v < 14; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
    const { state } = read();
    const place = placeOf(state);
    expect(place).not.toBeNull();
    expect(place.seenMs).toBeNull();
    expect(place.fast).toBeNull();
    expect(place.fastMs).toBeNull();
    // Her slow habituation is what it was (in her save: null, from before she had any; the first look takes what she sees as known).
    expect(place.known).toEqual(placeOf(s).known);
    const rest = JSON.parse(JSON.stringify(state)) as SimState;
    for (const k of ['seenMs', 'fast', 'fastMs']) delete (placeOf(rest) as Record<string, unknown>)[k];
    // What the step to 16 adds after it (the breast muscle's store) is checked in saveSchema16.test.ts.
    delete (rest as unknown as { bio: Record<string, unknown> }).bio.flightStore;
    delete (rest as unknown as { behaviour: Record<string, unknown> }).behaviour.flightWork;
    // What the step to schema 17 adds to world.bird (§126, 18 Dec 2026): the body's turn.
    const bird = (rest as unknown as { world: { bird: Record<string, unknown> } }).world.bird;
    for (const k of ['heading', 'headingV', 'turnTo', 'toBowl', 'turnStep']) delete bird[k];
    // What the step to schema 18 adds (§249, 23 Dec 2026; checked in saveSchema18.test.ts).
    delete (rest as unknown as { behaviour: Record<string, unknown> }).behaviour.morsel;
    // What the step to schema 19 adds (§258, 23 Dec 2026; checked in saveSchema19.test.ts).
    delete (rest as unknown as { behaviour: Record<string, unknown> }).behaviour.stretch;
    for (const k of ['wingSide', 'legBack']) delete (rest as unknown as { world: { pose: Record<string, unknown> } }).world.pose[k];
    // And the step to schema 20 (§260; checked in saveSchema20.test.ts).
    delete ((rest as unknown as { behaviour: { place: Record<string, unknown> | null } }).behaviour.place ?? {}).here;
    const b21 = (rest as unknown as { behaviour: Record<string, unknown> }).behaviour;
    // And the step to schema 21 (§253; checked in saveSchema21.test.ts).
    delete b21.feet;
    if (b21.gaze) delete (b21.gaze as Record<string, unknown>).holding;
    expect(canonicalJson(rest)).toBe(canonicalJson(s));
  });

  it('the bird reads seenMs as her last choice and keeps fast, fastMs null; her first steps give no infinite or NaN value', () => {
    const { state } = read();
    const before = placeOf(state);
    const sim = Simulation.restore(state, ENV);
    const now = placeOf(sim.getState());
    expect(now.known).toEqual(before.known);
    expect(now.lastMs).toBe(before.lastMs);
    expect(now.seenMs).toBe(before.lastMs);
    const asleep = (state as unknown as { bio: { asleep: boolean } }).bio.asleep;
    expect(now.fastMs).toBeNull();
    expect(now.fast).toBeNull();
    console.log(`MEASURED Juli's save: asleep ${asleep}, known ${before.known === null ? 'null' : 'saved'}, ${((state.simTimeMs - (before.lastMs as number)) / 3600000).toFixed(2)} h since her last place choice`);
    expect(notFinite(sim.getState())).toEqual([]);
    sim.advanceSim(0.05);
    expect(notFinite(sim.getState())).toEqual([]);
    sim.advanceSim(60);
    const after = sim.getState();
    expect(notFinite(after)).toEqual([]);
    const p = placeOf(after);
    expect(p.fast).toBeNull();
    expect(p.fastMs).toBeNull();
    console.log(`MEASURED Juli's save after its first minute at schema ${SCHEMA_VERSION}: seenMs - lastMs ${((p.seenMs as number) - (before.lastMs as number)) / 1000} s`);
  });

  it('read again without being touched, the save gives the same bird: the file twice, and the written schema-15 file', () => {
    const a = read().state;
    const b = read().state;
    expect(canonicalJson(b)).toBe(canonicalJson(a));
    const first = parseEnvelope(readFileSync(FILE, 'utf8'));
    if (!first.ok) throw new Error(first.reasonTr);
    const again = parseEnvelope(serializeEnvelope(first.envelope));
    expect(again.ok).toBe(true);
    if (!again.ok) return;
    expect(again.migratedFrom).toBeUndefined();
    expect(canonicalJson(again.envelope.state)).toBe(canonicalJson(a));
    // Two birds from the same save live the same first minute, bit for bit.
    const x = Simulation.restore(a, ENV);
    const y = Simulation.restore(again.envelope.state as SimState, ENV);
    x.advanceSim(60);
    y.advanceSim(60);
    expect(canonicalJson(y.getState())).toBe(canonicalJson(x.getState()));
  });
});
