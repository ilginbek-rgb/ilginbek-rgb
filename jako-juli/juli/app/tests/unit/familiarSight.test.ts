/**
 * A familiar sight comes to matter (slice 4, 16 December 2026). The recognition memory (RM) reaches
 * arousal (LC) and the social drive (SOC) only through silent contacts: at birth none carries any
 * current, so nothing the bird does changes (tests/unit/recognition.test.ts holds them silent and
 * finds the bird the same, spike for spike). They grow by the rules those regions already learn by,
 * the contacts onto the social drive like the contact call's synapses: while a voice answers or
 * something alive moves in view (the reply cells, `MOD_REPLY`), the memory cells that fire with the
 * social drive strengthen their contacts onto it.
 *
 * Done when a fairly lonely bird that has seen A at its desk while a voice talked now and then
 * finds its social drive raised by the sight of A and calls; less so for B, whom it never saw; not
 * at all in the empty room. And the difference comes only through those contacts: the same trained
 * brain with them emptied is back where an untrained one is. Nothing here names a person or says
 * what to do on seeing one; whether the bird calls is the call generator's own doing (`SOC>DM`).
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain, type NeuroState } from '../../src/core/neuro/circuit';
import { CENTRE_COLS, CENTRE_ROWS, CENTRE_SPAN, COLOUR_COLS, COLOUR_ROWS, EYE_COLS, EYE_ROWS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN } from '../../src/core/neuro/retina';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { P } from '../../src/core/params';
import { PEOPLE, room, sample, withPerson, type Scene } from '../helpers/faces';

type NetView = { count: Int32Array; popSlot(k: string): number; weights(k: string): Float64Array };
const netOf = (b: NeuralBrain): NetView => (b as unknown as { net: NetView }).net;
type Saved = NeuroState & { weights: Record<string, number[]> };

const SEED = 7;
const o = (1 - FOVEA_SPAN) / 2;
const ch = (CENTRE_SPAN * (4 / 3) * CENTRE_ROWS) / CENTRE_COLS;
const pose = (i: number) => ({ cx: 0.5 + 0.05 * Math.sin(i / 7), cy: 0.5, scale: 1, yaw: 0.3 * Math.sin(i / 11), roll: 0, blink: i % 30 === 0 ? 1 : 0, light: 1, lightSide: 0 });
const A = (i: number): Scene => withPerson(PEOPLE.a, pose(i), room());
const B = (i: number): Scene => withPerson(PEOPLE.b, pose(i + 50), room());
const ROOM = (): Scene => room();
/** A voice now and then (loud bands in the middle for 0.6 s of every 4 s), or silence. */
const voice = (i: number, on: boolean): number[] => Array.from({ length: 64 }, (_, b) => (on && i % 40 < 6 && b > 10 && b < 30 ? -30 - (b % 5) : -90));

/** Shows `scene` for `n` tenths of a second from frame `from`; spikes of the social drive (SOC) and the call generator (DM), and what the brain asked of the body. */
function live(brain: NeuralBrain, scene: (i: number) => Scene, n: number, talk: boolean, need: number, from: number): { soc: number; dm: number; out: string[] } {
  const net = netOf(brain);
  const r = { soc: 0, dm: 0, out: [] as string[] };
  for (let k = 0; k < n; k++) {
    const i = from + k;
    const s = scene(i);
    brain.see(
      sample(s, 0, 0, 1, 1, EYE_COLS, EYE_ROWS, i, 0.01, false),
      0.1,
      sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, FOVEA_COLS, FOVEA_ROWS, i, 0.01, false),
      sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, COLOUR_COLS, COLOUR_ROWS, i, 0.01, true),
      sample(s, 0.5 - CENTRE_SPAN / 2, 0.5 - ch / 2, CENTRE_SPAN, ch, CENTRE_COLS, CENTRE_ROWS, i, 0.01, false),
    );
    r.out.push(canonicalJson(brain.listen(voice(i, talk), 0.1, { stress: 0.05, socialNeed: need, asleep: false, vocalising: false, light: 1 })));
    r.soc += net.count[net.popSlot('SOC')] as number;
    r.dm += net.count[net.popSlot('DM')] as number;
  }
  return r;
}

/** A copy of a saved brain looks at the room for 1 s, then at `scene` for 3 s; a moderately lonely bird, silence. */
function look(saved: Saved, scene: (i: number) => Scene): { soc: number; dm: number; out: string[] } {
  const b = new NeuralBrain(SEED, saved);
  live(b, ROOM, 10, false, 0.4, 9000);
  return live(b, scene, 30, false, 0.4, 9100);
}

describe('a familiar sight', () => {
  it('a face seen while a voice talks comes to raise the social drive and bring calls, an unseen face less, the room not at all; only through the recognition memory`s contacts', () => {
    const naive = new NeuralBrain(SEED, null);
    live(naive, ROOM, 50, false, 0.6, 0);
    const born = naive.exportState() as Saved;
    for (const k of ['RM>SOC+', 'RM>LC+']) expect([k, (born.weights[k] as number[]).every((w) => w === 0)]).toEqual([k, true]);

    // Three minutes: A at the desk for 50 s while a voice talks now and then, 10 s away; a fairly lonely bird.
    const trained = new NeuralBrain(SEED, born);
    let f = 50;
    for (let m = 0; m < 3; m++) {
      live(trained, A, 500, true, 0.6, f);
      live(trained, ROOM, 100, false, 0.6, f + 500);
      f += 600;
    }
    const after = trained.exportState() as Saved;
    const grown = (after.weights['RM>SOC+'] as number[]).filter((w) => w > 0);
    expect(grown.length).toBeGreaterThan(0);
    expect(Math.max(...grown)).toBeLessThanOrEqual(P('rm.soc.cap'));

    // The same trained brain with the recognition memory's contacts emptied.
    const emptied = JSON.parse(JSON.stringify(after)) as Saved;
    for (const k of ['RM>SOC+', 'RM>SOC+@c', 'RM>LC+', 'RM>LC+@c']) emptied.weights[k] = (emptied.weights[k] as number[]).map(() => 0);

    const seen = { naive: look(born, A), trained: look(after, A), emptied: look(emptied, A) };
    const other = { naive: look(born, B), trained: look(after, B) };
    const rooms = { naive: look(born, ROOM), trained: look(after, ROOM), emptied: look(emptied, ROOM) };

    // A raises the social drive of the trained bird, and it calls; the untrained one does not.
    expect(seen.trained.soc).toBeGreaterThan(seen.naive.soc);
    expect(seen.naive.dm).toBe(0);
    expect(seen.trained.dm).toBeGreaterThan(0);
    // B, never seen, raises it less and brings fewer calls.
    expect(seen.trained.soc - seen.naive.soc).toBeGreaterThan(other.trained.soc - other.naive.soc);
    expect(other.trained.dm).toBeLessThan(seen.trained.dm);
    // The empty room is the same to all three.
    expect(rooms.trained.soc).toBe(rooms.naive.soc);
    expect(rooms.trained.out).toEqual(rooms.emptied.out);
    // Only through the contacts: emptied, the trained brain's drive at the sight of A is back
    // within a tenth of what it had learned from where the untrained one is.
    expect(seen.emptied.soc).toBeLessThan(seen.naive.soc + 0.1 * (seen.trained.soc - seen.naive.soc));
    expect(seen.emptied.dm).toBe(0);
    console.log(
      `MEASURED: RM>SOC+ ${grown.length}/${(after.weights['RM>SOC+'] as number[]).length} grown, max ${Math.max(...grown).toFixed(3)}; ` +
        `A: SOC naive ${seen.naive.soc} trained ${seen.trained.soc} emptied ${seen.emptied.soc}, DM ${seen.naive.dm}/${seen.trained.dm}/${seen.emptied.dm}; ` +
        `B: SOC ${other.naive.soc}/${other.trained.soc}, DM ${other.naive.dm}/${other.trained.dm}; room SOC ${rooms.naive.soc}/${rooms.trained.soc}/${rooms.emptied.soc}`,
    );
  }, 900_000);
});
