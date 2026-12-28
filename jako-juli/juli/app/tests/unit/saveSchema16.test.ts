/**
 * Schema 16 (18 December 2026, §146): the step `v15ToV16` (`persist/migrate.ts`) gives the breast
 * muscle a full anaerobic store (`bio.flightStore` = 1) and the behaviour no weighed flight seconds
 * yet (`behaviour.flightWork` = 0). Nothing else of a saved bird changes.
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
const step16 = MIGRATIONS[15] as (typeof MIGRATIONS)[number];
type Loose = { bio: Record<string, unknown>; behaviour: Record<string, unknown> } & Record<string, unknown>;

function notFinite(x: unknown, p = ''): string[] {
  if (typeof x === 'number') return Number.isFinite(x) ? [] : [`${p} = ${x}`];
  if (Array.isArray(x)) return x.flatMap((v, i) => notFinite(v, `${p}[${i}]`)).slice(0, 20);
  if (x && typeof x === 'object') return Object.entries(x).flatMap(([k, v]) => notFinite(v, `${p}.${k}`)).slice(0, 20);
  return [];
}

describe.skipIf(!PRIVATE_SAVE)('schema 16: the anaerobic store of the breast muscle', () => {
  it('is the step from 15 to 16', () => {
    expect(step16.from).toBe(15);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(16);
  });

  it("Juli's save reaches schema 16 with a full store and no weighed flight seconds; every other value is what the step to 15 left", () => {
    const raw = JSON.parse(readFileSync(FILE, 'utf8')) as { schemaVersion: number; state: Record<string, unknown> };
    expect(raw.schemaVersion).toBe(12);
    let s = unpackState(raw.state);
    for (let v = raw.schemaVersion; v < 15; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
    const parsed = parseEnvelope(readFileSync(FILE, 'utf8'));
    if (!parsed.ok) throw new Error(parsed.reasonTr);
    expect(parsed.migratedFrom).toBe(12);
    const state = parsed.envelope.state as unknown as Loose;
    expect(state.bio.flightStore).toBe(1);
    expect(state.behaviour.flightWork).toBe(0);
    const rest = JSON.parse(JSON.stringify(state)) as Loose;
    delete rest.bio.flightStore;
    delete rest.behaviour.flightWork;
    // What the step to schema 17 adds to world.bird (§126, 18 Dec 2026; checked in saveSchema17.test.ts).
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

  it('a value already there is kept; the step is the same twice', () => {
    const s = { bio: { flightStore: 0.3 }, behaviour: { flightWork: 2.5 } };
    expect(step16.up(s)).toEqual(s);
    const once = step16.up({ bio: {}, behaviour: {} });
    expect(step16.up(once)).toEqual(once);
  });

  it('the bird lives on from the migrated save with no infinite or NaN value, and the written file reads back as the same bird', () => {
    const first = parseEnvelope(readFileSync(FILE, 'utf8'));
    if (!first.ok) throw new Error(first.reasonTr);
    const state = first.envelope.state as SimState;
    const sim = Simulation.restore(state, ENV);
    sim.advanceSim(60);
    expect(notFinite(sim.getState())).toEqual([]);
    const again = parseEnvelope(serializeEnvelope(first.envelope));
    expect(again.ok).toBe(true);
    if (!again.ok) return;
    expect(again.migratedFrom).toBeUndefined();
    expect(canonicalJson(again.envelope.state)).toBe(canonicalJson(state));
    const x = Simulation.restore(state, ENV);
    const y = Simulation.restore(again.envelope.state as SimState, ENV);
    x.advanceSim(60);
    y.advanceSim(60);
    expect(canonicalJson(y.getState())).toBe(canonicalJson(x.getState()));
  });
});
