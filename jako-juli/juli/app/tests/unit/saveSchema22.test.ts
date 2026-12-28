/**
 * Schema 22 (22 December 2026, §198): a flight has a velocity. A travel may hold the speed a flight begun
 * in the air sets off with along its way (`v0Mps`), the part of the velocity its way did not take (`wx`,
 * `wy`), and a sinking body's velocity (`svx`, `svy`). The step `v21ToV22` (`persist/migrate.ts`) adds
 * nothing: absent, each reads as the motion before (from rest, nothing to the side; straight down at the
 * sinking speed), and the height a flight first rises to straight up (`riseY`, §18b; absent: it sets off along
 * its way). 17 -> 18 is the circuit that chooses the morsel (saveSchema18.test.ts).
 *
 * `tests/fixtures/real-save/juli-live.json` is Juli's own save (schema 12).
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { unpackState } from '../../src/core/persist/weights64';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';
import { advanceTravel, beginSinking, flightVelocity } from '../../src/core/world/travel';
import type { TravelHooks } from '../../src/core/world/travel';
import type { Travel, WorldState } from '../../src/core/world/types';
import { World } from '../../src/core/world/world';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const FILE = path.join(__dirname, '..', 'fixtures', 'real-save', 'juli-live.json');
const step17 = MIGRATIONS[16] as (typeof MIGRATIONS)[number];
const step22 = MIGRATIONS[21] as (typeof MIGRATIONS)[number];
const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
const hooks = (): TravelHooks => ({ rng: new Rng(7), onLeg: () => undefined, onLanded: () => undefined });

describe.skipIf(!PRIVATE_SAVE)('schema 22: the velocity of a flight', () => {
  it('is the step from 21 to 22, after the circuit that chooses the morsel (17 to 18)', () => {
    expect(step17.from).toBe(16);
    expect(step22.from).toBe(21);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(22);
  });

  it("Juli's save reaches schema 22 with every value the step to 21 left", () => {
    const raw = JSON.parse(readFileSync(FILE, 'utf8')) as { schemaVersion: number; state: Record<string, unknown> };
    expect(raw.schemaVersion).toBe(12);
    let s = unpackState(raw.state);
    for (let v = raw.schemaVersion; v < 21; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
    const parsed = parseEnvelope(readFileSync(FILE, 'utf8'));
    if (!parsed.ok) throw new Error(parsed.reasonTr);
    expect(parsed.migratedFrom).toBe(12);
    expect(parsed.envelope.schemaVersion).toBe(SCHEMA_VERSION);
    expect(canonicalJson(parsed.envelope.state)).toBe(canonicalJson(s));
  });

  it('a travel saved with a velocity keeps it; the steps are the same twice', () => {
    const travel = { riseY: 893.6, sinking: true, svx: 0.4, svy: -0.2, v0Mps: 1.1, wx: 0.3, wy: 0.1 };
    const s = { behaviour: { travel } };
    expect(step22.up(s)).toEqual(s);
    expect(step22.up(step22.up(s))).toEqual(s);
    expect(step17.up(s)).toEqual(s);
  });

  it('a bird saved sinking before schema 22 comes straight down at the sinking speed, as it did', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
    const world = new World(structuredClone(sim.getState().world) as WorldState, 205);
    const bird = world.state.bird;
    bird.mode = 'flying';
    bird.surfaceId = null;
    bird.x = 900;
    bird.y = 150;
    const tr = beginSinking(world, hooks());
    // As a travel of schema 21 holds it: no velocity of its own.
    const old = JSON.parse(JSON.stringify(tr)) as Travel;
    delete old.svx;
    delete old.svy;
    const back = (step22.up({ behaviour: { travel: old } }) as { behaviour: { travel: Travel } }).behaviour.travel;
    expect(back.svx).toBeUndefined();
    expect(back.svy).toBeUndefined();
    expect(flightVelocity(world, back)).toEqual({ x: 0, y: P('flight.sinkMps') });
    const x0 = bird.x;
    const y0 = bird.y;
    const h = 1 / 120;
    advanceTravel(world, back, h, { flightStore: 1 });
    expect(bird.x).toBe(x0);
    expect(bird.y - y0).toBeCloseTo(P('flight.sinkMps') * h * world.dipPerM, 9);
  });
});
