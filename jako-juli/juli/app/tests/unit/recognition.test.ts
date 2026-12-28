/**
 * The recognition memory (16 December 2026): large-field cells (LF) sum the centre's complex cells
 * and the fovea's edge and light cells over large parts of the view; the memory's cells (RM, RMI)
 * learn from them what is seen often and in a row, while something in the view changes. Done when a
 * bird that has seen one person for a while finds unseen views of that person more familiar than
 * another person, and a bird that saw nobody prefers nobody: the difference comes from learning.
 * And the binding rule: none of these cells reaches a cell that existed before them but through
 * contacts that are silent at birth (slice 4, see `holdSilent`), so while they are silent nothing
 * the bird does changes because of them (user, 16 December 2026: "hicbir hareketine vs müdahale
 * etmeme kuralini asla es gecme").
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain, POPULATIONS } from '../../src/core/neuro/circuit';
import { CENTRE_COLS, CENTRE_ROWS, CENTRE_SPAN, COLOUR_COLS, COLOUR_ROWS, EYE_COLS, EYE_ROWS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN } from '../../src/core/neuro/retina';
import { PEOPLE, room, sample, withPerson, type Person, type Pose, type Scene } from '../helpers/faces';

/** The populations of the finer seeing added on 16 December 2026, the figure's cells with them (slice 5a); everything else existed before. */
const NEW = ['FC', 'WC', 'CX', 'LF', 'RM', 'RMI', 'FM', 'FMI', 'FE', 'FX', 'FD', 'FI', 'FK', 'FN'];

/**
 * Since 16 December 2026 (slice 4) the recognition memory reaches two regions that existed
 * before, arousal (LC) and the social drive (SOC), but only through silent contacts that start at
 * weight 0 and grow with experience. The binding rule holds while they are silent: here they are
 * held so (their cap set to 0, in this test only). What changes once they have grown, and only
 * through them: tests/unit/familiarSight.test.ts.
 */
const CONTACTS = ['RM>LC', 'RM>LC+', 'RM>SOC', 'RM>SOC+'];
function holdSilent(brain: NeuralBrain): NeuralBrain {
  const projs = (brain as unknown as { net: { projs: Array<{ key: string; plastic?: { capAbs?: number } }> } }).net.projs;
  for (const p of projs) if (p.key === 'RM>LC+' || p.key === 'RM>SOC+') (p.plastic as { capAbs?: number }).capAbs = 0;
  return brain;
}

type NetView = {
  count: Int32Array;
  popSlot(k: string): number;
  weights(k: string): Float64Array;
  wiredWeights(k: string): Float64Array;
  projs: Array<{ key: string; pre: { key: string }; post: { key: string }; w: Float64Array }>;
};
const netOf = (b: NeuralBrain): NetView => (b as unknown as { net: NetView }).net;

const awake = { stress: 0, socialNeed: 0.4, asleep: false, vocalising: false, light: 1 };
const quiet = new Array<number>(64).fill(-90);
const o = (1 - FOVEA_SPAN) / 2;
const ch = (CENTRE_SPAN * (4 / 3) * CENTRE_ROWS) / CENTRE_COLS;

/** Shows `scene(i)` for `n` tenths of a second from frame `from`, as the eye hands it over; spikes of every population, and what the brain asked of the body. */
function show(brain: NeuralBrain, scene: (i: number) => Scene, n: number, from = 0, withCentre = true): { counts: Record<string, number>; outputs: string[] } {
  const net = netOf(brain);
  const counts: Record<string, number> = {};
  const outputs: string[] = [];
  for (let k = 0; k < n; k++) {
    const i = from + k;
    const s = scene(i);
    brain.see(
      sample(s, 0, 0, 1, 1, EYE_COLS, EYE_ROWS, i, 0.01, false),
      0.1,
      sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, FOVEA_COLS, FOVEA_ROWS, i, 0.01, false),
      sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, COLOUR_COLS, COLOUR_ROWS, i, 0.01, true),
      withCentre ? sample(s, 0.5 - CENTRE_SPAN / 2, 0.5 - ch / 2, CENTRE_SPAN, ch, CENTRE_COLS, CENTRE_ROWS, i, 0.01, false) : undefined,
    );
    outputs.push(JSON.stringify(brain.listen(quiet, 0.1, awake)));
    for (const p of POPULATIONS) counts[p] = (counts[p] ?? 0) + (net.count[net.popSlot(p)] as number);
  }
  return { counts, outputs };
}

/**
 * A person at the desk in front of the camera, as in a day: sits for 40 s moving the head
 * (turning, nodding, leaning in and back, blinking, the light drifting), leaves for 10 s.
 */
const atDesk = (who: Person) => (i: number): Scene => {
  if (i % 500 >= 400) return room();
  const pose: Pose = {
    cx: 0.5 + 0.04 * Math.sin(i / 23),
    cy: 0.5 + 0.03 * Math.sin(i / 31),
    scale: 1 + 0.08 * Math.sin(i / 37),
    yaw: 0.35 * Math.sin(i / 17),
    roll: 0.05 * Math.sin(i / 29),
    blink: i % 37 === 0 ? 1 : 0,
    light: 0.95 + 0.1 * Math.sin(i / 300),
    lightSide: 0,
  };
  return withPerson(who, pose, room());
};

/** Views never shown while learning: the light from one side, the head tilted further, nearer or farther, still. */
const UNSEEN: Pose[] = [
  { cx: 0.5, cy: 0.5, scale: 1.12, yaw: 0.2, roll: 0.12, blink: 0, light: 1.05, lightSide: 0.6 },
  { cx: 0.47, cy: 0.52, scale: 0.92, yaw: -0.25, roll: -0.1, blink: 0, light: 0.9, lightSide: -0.6 },
  { cx: 0.53, cy: 0.48, scale: 1.05, yaw: 0.05, roll: 0.15, blink: 0, light: 1.1, lightSide: 0.3 },
];

/**
 * How a bird answers one view: on a fresh copy of it (its learned synapses, nothing else), so
 * looking teaches the bird itself nothing. A second of the empty room, then two seconds of the
 * view (a face never stands perfectly still: it sways a little). The familiarity the panel reads
 * and the recognition memory's spikes in those two seconds.
 */
function answer(brain: NeuralBrain, seed: number, view: Scene, from: number): { familiar: number; spikes: number } {
  const copy = new NeuralBrain(seed, brain.exportState());
  show(copy, () => room(), 10, from);
  const s = show(copy, (i) => (x, y) => view(x + 0.004 * Math.sin(i / 3), y), 20, from + 10);
  return { familiar: copy.perception().recognitionGain as number, spikes: s.counts.RM as number };
}

describe('the recognition memory', () => {
  it('none of its cells, nor those of the centre of the fovea, reaches a population that existed before, but through silent contacts', () => {
    const projs = netOf(new NeuralBrain(7, null)).projs;
    const fromNew = projs.filter((p) => NEW.includes(p.pre.key));
    expect(fromNew.map((p) => p.post.key)).toContain('RMI');
    // Out of the new cells into the old ones: only the recognition memory's contacts onto arousal and
    // the social drive; no wired synapse, and every contact silent at birth.
    const out = fromNew.filter((p) => !NEW.includes(p.post.key));
    expect(out.map((p) => p.key).sort()).toEqual(CONTACTS);
    for (const p of out) expect([p.key, p.key.endsWith('+') ? p.w.length > 0 : p.w.length === 0, Array.from(p.w).every((w) => w === 0)]).toEqual([p.key, true, true]);
    // What reaches the memory's cells: the large-field cells and the memory itself, nothing else.
    expect([...new Set(projs.filter((p) => p.post.key === 'RM').map((p) => p.pre.key))].sort()).toEqual(['LF', 'RM', 'RMI']);
  });

  it('what the bird does is the same, spike for spike, whether its recognition memory sees and learns or not, while its contacts are silent', () => {
    // Same seed, same views; one brain gets the centre of the fovea (and with it the recognition memory's input), one does not.
    const a = holdSilent(new NeuralBrain(11, null));
    const b = holdSilent(new NeuralBrain(11, null));
    const ra = show(a, atDesk(PEOPLE.a), 600, 0, true);
    const rb = show(b, atDesk(PEOPLE.a), 600, 0, false);
    expect(ra.outputs).toEqual(rb.outputs);
    for (const p of POPULATIONS) if (!NEW.includes(p)) expect([p, ra.counts[p]]).toEqual([p, rb.counts[p]]);
    expect(ra.counts.RM as number).toBeGreaterThan(0);
    expect(rb.counts.RM).toBe(0);
    // It learned meanwhile.
    expect(a.perception().recognitionChange as number).toBeGreaterThan(0.01);
    expect(b.perception().recognitionChange).toBe(0);
  }, 600_000);

  it('a bird that has seen A at its desk finds unseen views of A more familiar than B or C, and the other way round; a bird that saw nobody prefers nobody', () => {
    const SEED = 7;
    const MIN = 3;
    const naive = new NeuralBrain(SEED, null);
    show(naive, () => room(), 10);
    const trained = (who: Person): NeuralBrain => {
      const b = new NeuralBrain(SEED, null);
      show(b, atDesk(who), MIN * 600);
      return b;
    };
    const brains = { naive, sawA: trained(PEOPLE.a), sawB: trained(PEOPLE.b) };
    const people = { A: PEOPLE.a, B: PEOPLE.b, C: PEOPLE.c };
    type Row = Record<'A' | 'B' | 'C', { familiar: number[]; spikes: number }> & { room: { familiar: number; spikes: number } };
    const table = {} as Record<keyof typeof brains, Row>;
    let from = 100_000;
    for (const [name, brain] of Object.entries(brains) as Array<[keyof typeof brains, NeuralBrain]>) {
      const row = {} as Row;
      for (const [who, person] of Object.entries(people) as Array<['A' | 'B' | 'C', Person]>) {
        const seen = UNSEEN.map((pose) => answer(brain, SEED, withPerson(person, pose, room()), (from += 40)));
        row[who] = { familiar: seen.map((s) => s.familiar), spikes: seen.reduce((t, s) => t + s.spikes, 0) / seen.length };
      }
      row.room = answer(brain, SEED, room(), (from += 40));
      table[name] = row;
    }
    const f = (x: number): string => x.toFixed(3);
    for (const [name, row] of Object.entries(table)) {
      console.log(
        `MEASURED ${name}: familiarity A ${row.A.familiar.map(f).join('/')}, B ${row.B.familiar.map(f).join('/')}, C ${row.C.familiar.map(f).join('/')}, room ${f(row.room.familiar)}; ` +
          `recognition memory spikes per 2 s A ${row.A.spikes.toFixed(0)}, B ${row.B.spikes.toFixed(0)}, C ${row.C.spikes.toFixed(0)}, room ${row.room.spikes}`,
      );
    }
    const min = (a: number[]): number => Math.min(...a);
    const max = (a: number[]): number => Math.max(...a);
    const mean = (a: number[]): number => a.reduce((s, x) => s + x, 0) / a.length;
    // Seen A: even the least familiar unseen view of A is more familiar than any view of B or C, and
    // on the mean A is more familiar than B and C by more than 0.03. Seen B: the same for B. (First
    // measurement, seeds 7, 11, 23: mean margins 0.064 to 0.123; the least familiar view of the
    // person seen beat the most familiar view of anybody else by 0.012 to 0.093.)
    const means = (b: 'sawA' | 'sawB'): Record<'A' | 'B' | 'C', number> => ({ A: mean(table[b].A.familiar), B: mean(table[b].B.familiar), C: mean(table[b].C.familiar) });
    const ma = means('sawA');
    const mb = means('sawB');
    console.log(`MEASURED margins: saw A ${(ma.A - Math.max(ma.B, ma.C)).toFixed(3)} (views ${(min(table.sawA.A.familiar) - max([...table.sawA.B.familiar, ...table.sawA.C.familiar])).toFixed(3)}), saw B ${(mb.B - Math.max(mb.A, mb.C)).toFixed(3)} (views ${(min(table.sawB.B.familiar) - max([...table.sawB.A.familiar, ...table.sawB.C.familiar])).toFixed(3)})`);
    expect(ma.A - Math.max(ma.B, ma.C)).toBeGreaterThan(0.03);
    expect(mb.B - Math.max(mb.A, mb.C)).toBeGreaterThan(0.03);
    expect(min(table.sawA.A.familiar)).toBeGreaterThan(max([...table.sawA.B.familiar, ...table.sawA.C.familiar]));
    expect(min(table.sawB.B.familiar)).toBeGreaterThan(max([...table.sawB.A.familiar, ...table.sawB.C.familiar]));
    // Saw nobody: nobody is more familiar than another (first measurement: means 1.038, 1.032, 1.043).
    const naiveMeans = (['A', 'B', 'C'] as const).map((w) => mean(table.naive[w].familiar));
    expect(max(naiveMeans) - min(naiveMeans)).toBeLessThan(0.03);
    // What learning added to the answer, against the bird that saw nobody, is largest for the person seen.
    const gain = (b: 'sawA' | 'sawB', w: 'A' | 'B' | 'C'): number => table[b][w].spikes - table.naive[w].spikes;
    expect(gain('sawA', 'A')).toBeGreaterThan(Math.max(gain('sawA', 'B'), gain('sawA', 'C')));
    expect(gain('sawB', 'B')).toBeGreaterThan(Math.max(gain('sawB', 'A'), gain('sawB', 'C')));
    // A face drives the memory, the empty room hardly at all.
    for (const row of Object.values(table)) {
      expect(row.room.spikes).toBeLessThan(0.05 * Math.min(row.A.spikes, row.B.spikes, row.C.spikes));
      expect(Math.min(row.A.spikes, row.B.spikes, row.C.spikes)).toBeGreaterThan(100);
    }
  }, 1_200_000);

  it('keeps what it learned through a save; a brain saved before it existed comes back with every synapse it had and the memory as wired', () => {
    const a = new NeuralBrain(5, null);
    show(a, atDesk(PEOPLE.a), 300);
    const saved = JSON.parse(JSON.stringify(a.exportState()));
    const back = new NeuralBrain(5, saved);
    expect(Array.from(netOf(back).weights('LF>RM'))).toEqual(Array.from(netOf(a).weights('LF>RM')));
    expect(Array.from(netOf(back).weights('RM>RM'))).toEqual(Array.from(netOf(a).weights('RM>RM')));
    expect(back.perception().recognitionChange).toBe(a.perception().recognitionChange);
    // A save from before the recognition memory: none of its keys.
    const old = JSON.parse(JSON.stringify(saved));
    for (const k of Object.keys(old.weights)) if (/^(LF>RM|RM>RM)/.test(k)) delete old.weights[k];
    const restored = new NeuralBrain(5, old);
    expect(restored.readout().livedS).toBe(a.readout().livedS);
    expect(Array.from(netOf(restored).weights('WS>VM'))).toEqual(Array.from(netOf(a).weights('WS>VM')));
    expect(Array.from(netOf(restored).weights('LF>RM'))).toEqual(Array.from(netOf(restored).wiredWeights('LF>RM')));
    expect(restored.perception().recognitionChange).toBe(0);
  }, 300_000);
});
