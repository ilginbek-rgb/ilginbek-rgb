/**
 * Schema 19 (23 December 2026, §258): stretches and yawns are set off by cells that feel how stiff
 * the muscles have become (`behaviour.stretch`, neuro/stretch.ts), and the pose says which wing opens and
 * which leg is stretched back (`world.pose.wingSide`, `legBack`). A bird saved
 * before has no such circuit: it begins with loose muscles and no limb stretched. Nothing else of a
 * saved bird changes, bit for bit.
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { unpackState } from '../../src/core/persist/weights64';
import { StretchCircuit } from '../../src/core/neuro/stretch';
import { Simulation } from '../../src/core/sim/simulation';
import type { BehaviourState } from '../../src/core/behaviour/types';
import type { SimState } from '../../src/core/types';
import { SCHEMA_VERSION } from '../../src/core/types';
import { CLI_ROOMS } from '../../scripts/sim-cli';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const DIR = path.join(__dirname, '..', 'fixtures', 'real-save');
const ENV = { rooms: CLI_ROOMS, tzOffsetMin: 0 };
const step19 = MIGRATIONS[18] as (typeof MIGRATIONS)[number];
type Loose = { behaviour: Record<string, unknown> } & Record<string, unknown>;

function upTo(file: string, to: number): Record<string, unknown> {
  const raw = JSON.parse(readFileSync(path.join(DIR, file), 'utf8')) as { schemaVersion: number; state: Record<string, unknown> };
  let s = unpackState(raw.state);
  for (let v = raw.schemaVersion; v < to; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
  return s;
}

describe.skipIf(!PRIVATE_SAVE)('schema 19: the cells that set off stretches and yawns', () => {
  it('is the step from 18 to 19, in an unbroken chain; what is already there is kept', () => {
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(19);
    expect(MIGRATIONS.length).toBe(SCHEMA_VERSION);
    MIGRATIONS.forEach((m, i) => expect(m.from).toBe(i));
    const s = { behaviour: { stretch: new StretchCircuit(1, null).exportState() } };
    expect(step19.up(s)).toEqual(s);
    expect(step19.up({ behaviour: {} })).toEqual({ behaviour: { stretch: null } });
  });

  for (const file of ['juli-live.json', 'juli-v11.json', 'juli-v14.json']) {
    it(`${file}: opens with no such circuit; every other value as the step to 18 left it; the bird lives on and is read back the same`, () => {
      const parsed = parseEnvelope(readFileSync(path.join(DIR, file), 'utf8'));
      if (!parsed.ok) throw new Error(parsed.reasonTr);
      const state = parsed.envelope.state as unknown as Loose;
      expect(state.behaviour.stretch).toBeNull();
      expect((state as unknown as { world: { pose: Record<string, unknown> } }).world.pose).toMatchObject({ wingSide: 0, legBack: 0 });
      const rest = JSON.parse(JSON.stringify(state)) as Loose;
      delete rest.behaviour.stretch;
      for (const k of ['wingSide', 'legBack']) delete (rest as unknown as { world: { pose: Record<string, unknown> } }).world.pose[k];
      // And the step to schema 20 (§260; checked in saveSchema20.test.ts).
      delete ((rest as unknown as { behaviour: { place: Record<string, unknown> | null } }).behaviour.place ?? {}).here;
      // And the step to schema 21 (§253; checked in saveSchema21.test.ts).
      delete rest.behaviour.feet;
      if (rest.behaviour.gaze) delete (rest.behaviour.gaze as Record<string, unknown>).holding;
      expect(canonicalJson(rest)).toBe(canonicalJson(upTo(file, 18)));

      const sim = Simulation.restore(parsed.envelope.state as SimState, ENV);
      sim.advanceSim(60);
      const lived = sim.getState();
      const { stretch } = lived.behaviour as BehaviourState;
      expect(stretch).not.toBeNull();
      expect(new StretchCircuit(lived.identity.seed, stretch).exportState()).toEqual(stretch);
      // The same saved bird lives the same minute twice.
      const x = Simulation.restore(lived, ENV);
      const y = Simulation.restore(JSON.parse(JSON.stringify(lived)) as SimState, ENV);
      x.advanceSim(60);
      y.advanceSim(60);
      expect(canonicalJson(x.getState())).toBe(canonicalJson(y.getState()));
    });
  }
});
