/**
 * Schema 21 (23 December 2026, §253): which foot carries a standing bird, and how long a look is
 * held, is decided by cells (`behaviour.feet`, neuro/feet.ts; `behaviour.gaze.holding`). A bird saved
 * before has neither: it stands on both feet, rested, and begins with a new look. Nothing else of a
 * saved bird changes, bit for bit.
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { unpackState } from '../../src/core/persist/weights64';
import { FeetCircuit } from '../../src/core/neuro/feet';
import { Simulation } from '../../src/core/sim/simulation';
import type { BehaviourState } from '../../src/core/behaviour/types';
import type { SimState } from '../../src/core/types';
import { SCHEMA_VERSION } from '../../src/core/types';
import { CLI_ROOMS } from '../../scripts/sim-cli';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const DIR = path.join(__dirname, '..', 'fixtures', 'real-save');
const ENV = { rooms: CLI_ROOMS, tzOffsetMin: 0 };
const step21 = MIGRATIONS[20] as (typeof MIGRATIONS)[number];
type Loose = { behaviour: Record<string, unknown> } & Record<string, unknown>;

function upTo(file: string, to: number): Record<string, unknown> {
  const raw = JSON.parse(readFileSync(path.join(DIR, file), 'utf8')) as { schemaVersion: number; state: Record<string, unknown> };
  let s = unpackState(raw.state);
  for (let v = raw.schemaVersion; v < to; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
  return s;
}

describe.skipIf(!PRIVATE_SAVE)('schema 21: the feet and the held look', () => {
  it('is the step from 20 to 21, in an unbroken chain; what is already there is kept', () => {
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(21);
    expect(MIGRATIONS.length).toBe(SCHEMA_VERSION);
    MIGRATIONS.forEach((m, i) => expect(m.from).toBe(i));
    const s = { behaviour: { feet: new FeetCircuit(1, null).exportState(), gaze: { holding: 4 } } };
    expect(step21.up(s)).toEqual(s);
    // Saved between two looks: looking, with nothing held but the head (nothing at all while the reflex holds the phase up).
    for (const phase of ['tilt', 'shift', 'look'])
      for (const paused of [false, true]) {
        const held = paused ? 0 : phase === 'shift' ? 262 : 16;
        const cur = { id: 'perchIdle', phase, t: 0.4, dur: 2, dwellS: 9, a: 0.1, b: 0.2, c: -1 };
        const to = phase === 'look' ? { ...cur, c: 0 } : { ...cur, phase: 'look', t: 0, dur: 1e9, c: 0 };
        expect(step21.up({ behaviour: { cur, paused, mainHeld: held } })).toEqual({ behaviour: { cur: to, paused, mainHeld: paused ? 0 : 16, feet: null } });
      }
    // A bird without a gaze circuit yet gets none from the step.
    expect(step21.up({ behaviour: { gaze: null } })).toEqual({ behaviour: { gaze: null, feet: null } });
  });

  for (const file of ['juli-live.json', 'juli-v11.json', 'juli-v14.json']) {
    it(`${file}: opens on rested feet with no look held; every other value as the step to 20 left it; the bird lives on and is read back the same`, () => {
      const parsed = parseEnvelope(readFileSync(path.join(DIR, file), 'utf8'));
      if (!parsed.ok) throw new Error(parsed.reasonTr);
      const state = parsed.envelope.state as unknown as Loose;
      expect(state.behaviour.feet).toBeNull();
      const rest = JSON.parse(JSON.stringify(state)) as Loose;
      delete rest.behaviour.feet;
      const gaze = rest.behaviour.gaze as Record<string, unknown> | null;
      if (gaze) {
        expect(gaze.holding).toBe(-1);
        delete gaze.holding;
      }
      expect(canonicalJson(rest)).toBe(canonicalJson(upTo(file, 20)));

      const sim = Simulation.restore(parsed.envelope.state as SimState, ENV);
      sim.advanceSim(60);
      const lived = sim.getState();
      const { feet } = lived.behaviour as BehaviourState;
      expect(feet).not.toBeNull();
      expect(new FeetCircuit(lived.identity.seed, feet).exportState()).toEqual(feet);
      // The same saved bird lives the same minute twice.
      const x = Simulation.restore(lived, ENV);
      const y = Simulation.restore(JSON.parse(JSON.stringify(lived)) as SimState, ENV);
      x.advanceSim(60);
      y.advanceSim(60);
      expect(canonicalJson(x.getState())).toBe(canonicalJson(y.getState()));
    });
  }
});
