/**
 * Schema 14 (17 December 2026): the large-field cells of the recognition memory that the fovea's
 * light cells fed now take the colour of the figure in the fovea (`neuro/circuit.ts`,
 * `figureColour`). What a saved brain learned through them is about the old input; read through the
 * new one, Juli found three people she never saw x1.11-1.21 familiar. The step `v13ToV14`
 * (`persist/migrate.ts`) puts those synapses back as a newly wired brain of her seed has them and
 * keeps every other weight bit for bit, the recognition memory's synapses from the centre's
 * complex cells and the fovea's edge cells included (their cells and what feeds them did not change).
 *
 * `tests/fixtures/real-save/juli-live.json` is Juli's own save (schema 12, with what her
 * recognition memory has learned); `juli-v11.json` an older one written before it existed.
 */
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { packState, unpackState } from '../../src/core/persist/weights64';
import { LF_CELLS, LF_COLOUR_FIRST, NeuralBrain } from '../../src/core/neuro/circuit';
import { SCHEMA_VERSION } from '../../src/core/types';

/** The real bird's save is private (it holds what she learned from the people in her room), so it is not in this repository. */
const PRIVATE_SAVE = existsSync(path.join(__dirname, '..', 'fixtures', 'real-save'));
const DIR = path.join(__dirname, '..', 'fixtures', 'real-save');
type Weights = Record<string, number[]>;
type State = { identity: { seed: number }; behaviour: { neuro: { weights: Weights } | null } };

/** The file as read, and its state brought to schema 13 by the earlier steps (not by the one tested). */
function upTo13(file: string): { text: string; version: number; s13: Record<string, unknown> } {
  const text = readFileSync(path.join(DIR, file), 'utf8');
  const raw = JSON.parse(text) as { schemaVersion: number; state: Record<string, unknown> };
  let s = unpackState(raw.state);
  for (let v = raw.schemaVersion; v < 13; v++) s = (MIGRATIONS[v] as (typeof MIGRATIONS)[number]).up(s);
  return { text, version: raw.schemaVersion, s13: s };
}

const step14 = MIGRATIONS[13] as (typeof MIGRATIONS)[number];

/** The fields a later step (schema 15, `v14ToV15`: the short-term habituation of the place cells' novelty input) adds; none of this step's business. */
const LATER_FIELDS = ['seenMs', 'fast', 'fastMs'] as const;
/** What the step to 16 added (18 Dec 2026): the breast muscle's store and the weighed flight seconds. */
const FIELDS_16 = ['bio.flightStore', 'behaviour.flightWork'] as const;
/** What the step to schema 17 adds to world.bird (18 Dec 2026, §126; number §198). */
const TURN_FIELDS = ['heading', 'headingV', 'turnTo', 'toBowl', 'turnStep'] as const;

/** The state as this step leaves it: a later state without what the steps to 15 and 16 added. */
function without15(state: unknown): { rest: Record<string, unknown>; added: Record<string, unknown> } {
  const c = JSON.parse(JSON.stringify(state)) as { behaviour: { place?: Record<string, unknown> | null } & Record<string, unknown> } & Record<string, unknown>;
  const added: Record<string, unknown> = {};
  const place = c.behaviour.place;
  if (place) for (const k of LATER_FIELDS) if (k in place) { added[k] = place[k]; delete place[k]; }
  for (const key of FIELDS_16) {
    const [part, k] = key.split('.') as [string, string];
    const o = c[part] as Record<string, unknown>;
    if (k in o) { added[key] = o[k]; delete o[k]; }
  }
  // The step to 17 (§126) gives the bird's place the fields of its body's turn; split off as well.
  const bird = (c.world as { bird?: Record<string, unknown> } | undefined)?.bird;
  if (bird) for (const k of TURN_FIELDS) delete bird[k];
  // The step to 18 (§249) adds the circuit that chooses the morsel.
  delete c.behaviour.morsel;
  // What the step to schema 19 adds (§258, 23 Dec 2026; checked in saveSchema19.test.ts).
  delete c.behaviour.stretch;
  for (const k of ['wingSide', 'legBack']) delete (c as unknown as { world: { pose: Record<string, unknown> } }).world.pose[k];
  // And the step to schema 20 (§260; checked in saveSchema20.test.ts).
  delete ((c as unknown as { behaviour: { place: Record<string, unknown> | null } }).behaviour.place ?? {}).here;
  // And the step to schema 21 (§253; checked in saveSchema21.test.ts).
  delete c.behaviour.feet;
  if (c.behaviour.gaze) delete (c.behaviour.gaze as Record<string, unknown>).holding;
  return { rest: c, added };
}

/** The state without the two arrays the step may change. */
function withoutRecognitionInput(state: unknown): string {
  const c = JSON.parse(JSON.stringify(state)) as State;
  if (c.behaviour.neuro) {
    delete c.behaviour.neuro.weights['LF>RM'];
    delete c.behaviour.neuro.weights['LF>RM@c'];
  }
  return canonicalJson(c);
}

describe.skipIf(!PRIVATE_SAVE)('schema 14: the recognition memory forgets what it learned through the old light cells', () => {
  it('is the step from 13 to 14, in an unbroken chain of steps up to the current schema', () => {
    expect(step14.from).toBe(13);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(14);
    // Every schema below the current one has exactly one step, in order: a save of any of them reaches the current one through this step.
    expect(MIGRATIONS.length).toBe(SCHEMA_VERSION);
    MIGRATIONS.forEach((m, i) => expect(m.from).toBe(i));
  });

  it("Juli's save: the synapses from the colour cells go back to the wired weights; every other weight and value stays bit for bit", () => {
    const { text, version, s13 } = upTo13('juli-live.json');
    expect(version).toBe(12);
    const parsed = parseEnvelope(text);
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    expect(parsed.migratedFrom).toBe(12);
    expect(parsed.envelope.schemaVersion).toBe(SCHEMA_VERSION);
    // Read in, the save goes on past 14; what came after this step is only the later step's three
    // place fields. They are split off here: the rest of the read state is this step's result, bit for bit.
    const read = without15(parsed.envelope.state);
    expect(canonicalJson(read.rest)).toBe(canonicalJson(step14.up(s13)));
    if (SCHEMA_VERSION >= 15) expect(Object.keys(read.added).sort()).toEqual([...LATER_FIELDS, ...(SCHEMA_VERSION >= 16 ? FIELDS_16 : [])].sort());
    console.log(`MEASURED Juli's save, schema 12 -> ${SCHEMA_VERSION}: besides this step, only ${Object.keys(read.added).sort().join(', ')} added by the later steps`);
    const s14 = read.rest as unknown as State;
    const old = (s13 as unknown as State).behaviour.neuro?.weights as Weights;
    const now = s14.behaviour.neuro?.weights as Weights;
    const seed = s14.identity.seed;
    const { senders, w0 } = NeuralBrain.wired(seed, 'LF>RM');

    // Everything but the recognition memory's input, the whole state: the same text.
    expect(withoutRecognitionInput(s14)).toBe(withoutRecognitionInput(s13));
    // Every other array of the neural brain, value by value (Object.is: even the sign of a zero).
    const otherDiffs: string[] = [];
    for (const [k, a] of Object.entries(old)) {
      if (k === 'LF>RM' || k === 'LF>RM@c') continue;
      const b = now[k] as number[];
      let d = 0;
      for (let i = 0; i < a.length; i++) if (!Object.is(a[i], b[i])) d++;
      if (b.length !== a.length || d > 0) otherDiffs.push(`${k}: ${d}`);
    }
    expect(otherDiffs).toEqual([]);

    // The recognition memory's input, synapse by synapse, by the large-field cells it comes from.
    const groups = [
      { name: "centre's complex cells", from: 0, to: 16 },
      { name: "fovea's edge cells", from: 16, to: LF_COLOUR_FIRST },
      { name: 'colour of the figure (before: the light cells)', from: LF_COLOUR_FIRST, to: LF_CELLS },
    ];
    expect(groups[1]?.to).toBe(80);
    const lines: string[] = [];
    let wrong = 0;
    for (const key of ['LF>RM', 'LF>RM@c']) {
      const a = old[key] as number[];
      const b = now[key] as number[];
      expect(a.length).toBe(w0.length);
      expect(b.length).toBe(w0.length);
      for (const g of groups) {
        let n = 0;
        let learned = 0;
        let reset = 0;
        for (let k = 0; k < w0.length; k++) {
          const c = senders[k] as number;
          if (c < g.from || c >= g.to) continue;
          n++;
          if (a[k] !== w0[k]) learned++;
          const back = c >= LF_COLOUR_FIRST;
          if (back && !Object.is(b[k], w0[k])) wrong++;
          if (!back && !Object.is(b[k], a[k])) wrong++;
          if (back && a[k] !== w0[k]) reset++;
        }
        lines.push(`${key} from the ${g.name}: ${n} synapses, ${learned} learned in the save, ${g.from >= LF_COLOUR_FIRST ? `${reset} put back as wired` : 'all kept'}`);
      }
    }
    console.log(`MEASURED Juli's save, schema 12 -> ${SCHEMA_VERSION}:\n  ${lines.join('\n  ')}`);
    expect(wrong).toBe(0);
    // The save really had learned there (else the test would show nothing).
    let learnedColour = 0;
    for (let k = 0; k < w0.length; k++) if ((senders[k] as number) >= LF_COLOUR_FIRST && (old['LF>RM'] as number[])[k] !== w0[k]) learnedColour++;
    expect(learnedColour).toBeGreaterThan(1000);

    // The brain takes the migrated weights back as they are.
    const brain = new NeuralBrain(seed, s14.behaviour.neuro as never).exportState() as unknown as { weights: Weights };
    expect(brain.weights['LF>RM']).toEqual(now['LF>RM']);
    expect(brain.weights['LF>RM@c']).toEqual(now['LF>RM@c']);
  });

  it('a save written before the recognition memory (schema 11) keeps its neural weights as they were', () => {
    const { s13 } = upTo13('juli-v11.json');
    expect(((s13 as unknown as State).behaviour.neuro?.weights as Weights)['LF>RM']).toBeUndefined();
    expect(canonicalJson(step14.up(s13))).toBe(canonicalJson(s13));
    // Nor does a bird with no neural brain yet, or a state with no seed, change.
    const bare = { identity: {}, behaviour: { neuro: null } };
    expect(step14.up(bare)).toEqual(bare);
  });

  it('works the same on a file as read (weights as base64) as on one in memory', () => {
    const { s13 } = upTo13('juli-live.json');
    expect(canonicalJson(unpackState(step14.up(packState(s13))))).toBe(canonicalJson(step14.up(s13)));
  });

  it('a schema-14 save is read back as it was written: nothing is put back twice', () => {
    const first = parseEnvelope(readFileSync(path.join(DIR, 'juli-live.json'), 'utf8'));
    if (!first.ok) throw new Error(first.reasonTr);
    const again = parseEnvelope(serializeEnvelope(first.envelope));
    expect(again.ok).toBe(true);
    if (!again.ok) return;
    expect(again.migratedFrom).toBeUndefined();
    expect(canonicalJson(again.envelope.state)).toBe(canonicalJson(first.envelope.state));
  });
});
