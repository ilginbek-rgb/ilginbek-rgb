/**
 * Schema 20 (23 December 2026, §257): the place circuit keeps how strongly the cells of the field
 * the bird is in answered in its last episode that was not a race (`behaviour.place.here`). The
 * decision circuit's YER cells read it until the next such episode, which can be minutes of flying
 * away, so a bird loaded in the middle of a way needs it; without it, the same bird saved and
 * loaded chose otherwise than the one that was never saved. A bird saved before has none: it reads
 * as silent, as in a brain that has lived no episode yet. Nothing else of a saved bird changes.
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { unpackState } from '../../src/core/persist/weights64';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimState } from '../../src/core/types';
import { SCHEMA_VERSION } from '../../src/core/types';
import { CLI_ROOMS } from '../../scripts/sim-cli';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const DIR = path.join(__dirname, '..', 'fixtures', 'real-save');
const ENV = { rooms: CLI_ROOMS, tzOffsetMin: 0 };
const step20 = MIGRATIONS[19] as (typeof MIGRATIONS)[number];
type Loose = { behaviour: Record<string, unknown> } & Record<string, unknown>;

function upTo(file: string, to: number): Record<string, unknown> {
  const raw = JSON.parse(readFileSync(path.join(DIR, file), 'utf8')) as { schemaVersion: number; state: Record<string, unknown> };
  let s = unpackState(raw.state);
  for (let v = raw.schemaVersion; v < to; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
  return s;
}

/** How the place the bird is in answered, as the save holds it. */
const reading = (s: SimState): number | null | undefined => (s.behaviour as unknown as { place: { here?: number | null } }).place.here;

describe.skipIf(!PRIVATE_SAVE)('schema 20: the save keeps how the place the bird is in answered', () => {
  it('is the step from 19 to 20, in an unbroken chain; a reading already there is kept', () => {
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(20);
    expect(MIGRATIONS.length).toBe(SCHEMA_VERSION);
    MIGRATIONS.forEach((m, i) => expect(m.from).toBe(i));
    const s = { behaviour: { place: { here: 0.5 } } };
    expect(step20.up(s)).toEqual(s);
  });

  for (const file of ['juli-live.json', 'juli-v11.json', 'juli-v14.json']) {
    it(`${file}: opens with no reading; every other value as the step to 19 left it; the reading the bird then has goes through a save unchanged`, () => {
      const parsed = parseEnvelope(readFileSync(path.join(DIR, file), 'utf8'));
      if (!parsed.ok) throw new Error(parsed.reasonTr);
      const state = parsed.envelope.state as unknown as Loose;
      const place = state.behaviour.place as Record<string, unknown>;
      expect(place.here).toBeNull();
      const rest = JSON.parse(JSON.stringify(state)) as Loose;
      delete (rest.behaviour.place as Record<string, unknown>).here;
      // And the step to schema 21 (§253; checked in saveSchema21.test.ts).
      delete rest.behaviour.feet;
      if (rest.behaviour.gaze) delete (rest.behaviour.gaze as Record<string, unknown>).holding;
      expect(canonicalJson(rest)).toBe(canonicalJson(upTo(file, 19)));

      // A brain that opens with no reading reads as silent.
      const sim = Simulation.restore(parsed.envelope.state as SimState, ENV);
      expect(reading(sim.getState())).toBe(0);

      // It lives on, and whatever reading it then has comes back through a save bit for bit.
      sim.advanceSim(900);
      const lived = sim.getState();
      const here = reading(lived) as number;
      expect(Number.isFinite(here)).toBe(true);
      expect(here).toBeGreaterThanOrEqual(0);
      expect(here).toBeLessThanOrEqual(1);
      const back = Simulation.restore(JSON.parse(JSON.stringify(lived)) as SimState, ENV);
      expect(reading(back.getState())).toBe(here);

      // Out of range, or missing: silent or at most full, and nothing else of the bird is touched.
      const loud = JSON.parse(JSON.stringify(lived)) as Loose;
      (loud.behaviour.place as Record<string, unknown>).here = 7;
      expect(reading(Simulation.restore(loud as unknown as SimState, ENV).getState())).toBe(1);
      const none = JSON.parse(JSON.stringify(lived)) as Loose;
      (none.behaviour.place as Record<string, unknown>).here = null;
      expect(reading(Simulation.restore(none as unknown as SimState, ENV).getState())).toBe(0);
    });
  }
});
