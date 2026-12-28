import { describe, expect, it } from 'vitest';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceSignals } from '../../src/core/neuro/place';

/*
 * The race on a way seen closed (`reconsider`) with a bowl in sight to which no way lies open. Until 23 Dec 2026 only
 * the room to stand was taken times what lies open, not the food seen: the field of the bowl won every race, nothing
 * could be done with it, and the bird stayed held in the air for up to 40 s (natural runs, branch dragged). It took
 * a slow background input of that field that was high too (2 SD in the traced case): so it is here.
 * Band written before the first run: a bird held by a closed way has somewhere else to go within 2 s of races, for
 * each of 12 individuals (the 2 s are the main session's choice, no source).
 */
const RACES_IN_2S = 20;
const CLOSED = 17;
const at = (f: number, v: number): number[] => {
  const out = new Array<number>(FIELDS).fill(0);
  out[f] = v;
  return out;
};

describe('the race on a way seen closed', () => {
  for (const kind of ['food', 'water'] as const) {
    it(`is not won for good by the sight of ${kind} no way leads to`, () => {
      const held: number[] = [];
      for (let seed = 1; seed <= 12; seed++) {
        const c = new PlaceCircuit(seed, { boldness: 1, impulsivity: 0.5 }, null);
        (c as unknown as { noise: number[] }).noise[CLOSED] = 2;
        const stand = new Array<number>(FIELDS).fill(0);
        for (const f of [9, 10, 11, 17, 18, 19, 27, 28, 29]) stand[f] = 1;
        const open = stand.map((s, f) => (f === CLOSED ? 0 : s));
        const signals: PlaceSignals = { stand, bird: new Array<number>(FIELDS).fill(0), here: -1, hunger: 0.9, thirst: 0.9, [kind]: at(CLOSED, 1) };
        let won = -1;
        for (let k = 1; k <= RACES_IN_2S && won < 0; k++) won = c.reconsider(signals, open, k * 100);
        if (won < 0) held.push(seed);
        else expect(open[won]).toBeGreaterThan(0);
      }
      expect(held).toEqual([]);
    });
    it(`gives the sight of ${kind} no way leads to no part in it`, () => {
      const stand = new Array<number>(FIELDS).fill(0);
      for (const f of [9, 10, 11, 17, 18, 19]) stand[f] = 1;
      const open = stand.map((s, f) => (f === CLOSED ? 0 : s));
      const plain: PlaceSignals = { stand, bird: new Array<number>(FIELDS).fill(0), here: -1, hunger: 0.9, thirst: 0.9 };
      for (let seed = 1; seed <= 4; seed++) {
        const a = new PlaceCircuit(seed, { boldness: 1, impulsivity: 0.5 }, null);
        const b = new PlaceCircuit(seed, { boldness: 1, impulsivity: 0.5 }, null);
        for (let k = 1; k <= 20; k++) expect(b.reconsider({ ...plain, [kind]: at(CLOSED, 1) }, open, k * 100)).toBe(a.reconsider({ ...plain, [kind]: at(CLOSED, 0) }, open, k * 100));
      }
    });
  }

  it('does not come out as staying where it is while the feet carry nothing', () => {
    // A sated, calm bird among places it knows, all worn (0.35 of at most 0.5): on a branch it stays (no group fires).
    const run = (unfooted: boolean): number[] => {
      const held: number[] = [];
      for (let seed = 1; seed <= 12; seed++) {
        const c = new PlaceCircuit(seed, { boldness: 1, impulsivity: 0 }, null);
        const inner = c as unknown as { noise: number[]; tired: number[] };
        for (let f = 0; f < FIELDS; f++) {
          inner.noise[f] = -1;
          inner.tired[f] = 0.35;
        }
        const stand = new Array<number>(FIELDS).fill(0);
        for (const f of [0, 1, 2, 3, 9, 10, 11, 17, 18, 19]) stand[f] = 1;
        const signals: PlaceSignals = { stand, bird: new Array<number>(FIELDS).fill(0), here: -1, hunger: 0.1, thirst: 0.1 };
        let won = -1;
        for (let k = 1; k <= RACES_IN_2S && won < 0; k++) won = c.reconsider(signals, stand, k * 100, unfooted);
        if (won < 0) held.push(seed);
      }
      return held;
    };
    expect(run(false).length).toBeGreaterThan(6);
    expect(run(true)).toEqual([]);
  });
});
