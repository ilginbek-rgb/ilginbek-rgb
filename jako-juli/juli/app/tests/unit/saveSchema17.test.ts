/**
 * Schema 17 (18 December 2026, §126, copy mot2; number set 22 Dec 2026, §198): the body's turn
 * about the vertical has a time of its own (core/world/bodyYaw.ts). An old save reads in with the
 * bird at rest, turned the way it faced (heading from facing), and with nothing it learned changed:
 * every value the step to 16 left stays bit for bit.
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
import { headingGoal } from '../../src/core/world/bodyYaw';
import { CLI_ROOMS } from '../../scripts/sim-cli';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const DIR = path.join(__dirname, '..', 'fixtures', 'real-save');
const ENV = { rooms: CLI_ROOMS, tzOffsetMin: 0 };
const TURN_FIELDS = ['heading', 'headingV', 'turnTo', 'toBowl', 'turnStep'] as const;
type Bird = Record<string, unknown> & { facing: 1 | -1; mode: 'perched' | 'flying' | 'ground' | 'climbing' };

/** The save as the chain of steps up to `to` leaves it. */
function upTo(file: string, to: number): Record<string, unknown> {
  const raw = JSON.parse(readFileSync(path.join(DIR, file), 'utf8')) as { schemaVersion: number; state: Record<string, unknown> };
  let s = unpackState(raw.state);
  for (let v = raw.schemaVersion; v < to; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
  return s;
}

describe.skipIf(!PRIVATE_SAVE)('schema 17: the body turns in its own time', () => {
  it('is the step from 16 to 17, in an unbroken chain', () => {
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(17);
    expect(MIGRATIONS.length).toBe(SCHEMA_VERSION);
    expect((MIGRATIONS[16] as (typeof MIGRATIONS)[number]).from).toBe(16);
    MIGRATIONS.forEach((m, i) => expect(m.from).toBe(i));
  });

  for (const file of ['juli-live.json', 'juli-v11.json', 'juli-v14.json']) {
    it(`${file}: opens; the bird stands turned the way it faced, at rest; every other value as the step to 16 left it, bit for bit`, () => {
      const text = readFileSync(path.join(DIR, file), 'utf8');
      const parsed = parseEnvelope(text);
      expect(parsed.ok).toBe(true);
      if (!parsed.ok) return;
      // The steps after it add nothing to the body's turn, so all below holds at the newest schema too.
      expect(parsed.envelope.schemaVersion).toBe(SCHEMA_VERSION);
      const state = parsed.envelope.state as unknown as { world: { bird: Bird } };
      const bird = state.world.bird;
      expect(bird.heading).toBe(headingGoal(bird.mode, bird.facing, false));
      expect(bird.facing === 1 ? (bird.heading as number) < Math.PI / 2 : (bird.heading as number) > Math.PI / 2).toBe(true);
      expect(bird.headingV).toBe(0);
      expect(bird.turnTo).toBe(bird.facing);
      expect(bird.toBowl).toBe(false);
      expect(bird.turnStep).toBeNull();
      const rest = JSON.parse(JSON.stringify(state)) as { world: { bird: Record<string, unknown> } };
      for (const k of TURN_FIELDS) delete rest.world.bird[k];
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
      const at16 = upTo(file, 16);
      expect(canonicalJson(rest)).toBe(canonicalJson(at16));
      // What it learned, named: the brain's weights, bit for bit.
      const w = (state as unknown as { behaviour: { neuro?: { weights?: unknown } } }).behaviour.neuro?.weights;
      const w16 = (at16 as unknown as { behaviour: { neuro?: { weights?: unknown } } }).behaviour.neuro?.weights;
      expect(w).toBeDefined();
      expect(canonicalJson(w)).toBe(canonicalJson(w16));
      console.log(`MEASURED ${file}: ${Object.keys(w ?? {}).length} weight arrays bit for bit; bird ${bird.mode}, facing ${bird.facing}, heading ${(bird.heading as number).toFixed(3)} rad`);
      // She lives on from it: a minute of her time, nothing infinite or NaN.
      const sim = Simulation.restore(parsed.envelope.state as SimState, ENV);
      for (let i = 0; i < 1200; i++) sim.advanceSim(0.05);
      const b = sim.getState().world as unknown as { bird: Bird };
      expect(Number.isFinite(b.bird.heading as number)).toBe(true);
      expect(Number.isFinite(b.bird.x as number)).toBe(true);
    });
  }
});
