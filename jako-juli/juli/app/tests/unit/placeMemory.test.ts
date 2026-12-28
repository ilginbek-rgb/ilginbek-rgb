/**
 * Where a bowl was (22 Dec 2026, §22.23): the place cells of a field (YER) reach its "water was
 * here" cells (SUB) through contacts that learn from what the eyes teach those cells; the memory
 * reaches the race only through cells that need it together with the thirst (SUA). Bands written
 * before the first run:
 * - one look at water in a field writes 0.3-0.7 of the memory's top there, nothing elsewhere;
 * - standing in that field and seeing no water bowl under the beak takes a full memory below 0.8
 *   (below it the memory no longer fires its cells by itself);
 * - a sated bird's races with a memory are the races without it, to the last bit;
 * - a thirsty bird that sees no water wins the remembered field's race more often than a bird
 *   without the memory: more than twice as often, and by at least 0.1.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { FIELDS, PlaceCircuit } from '../../src/core/neuro/place';
import type { PlaceSignals } from '../../src/core/neuro/place';

const TRAITS = { boldness: 1, impulsivity: 0.5 };
const BRAINS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
const AT = 19;
const measured: string[] = [];
afterAll(() => console.log(`MEASURED place memory:\n  ${measured.join('\n  ')}`));

function signals(over: Partial<PlaceSignals> = {}): PlaceSignals {
  const stand = new Array<number>(FIELDS).fill(0);
  for (let f = 14; f <= 21; f++) stand[f] = 0.6;
  return { stand, bird: new Array<number>(FIELDS).fill(0), here: 15, ...over };
}
const at = (field: number): number[] => {
  const out = new Array<number>(FIELDS).fill(0);
  out[field] = 1;
  return out;
};

/** Mean weight of the YER>SUB contacts onto each field's SUB cells, as a share of their top. */
function memory(c: PlaceCircuit): number[] {
  const net = c.net as unknown as { weights(k: string): Float64Array; targets(k: string): Int32Array; range(k: string): { start: number; n: number }; projs: { key: string; plastic: { capAbs: number } | null }[] };
  const w = net.weights('YER>SUB');
  const tg = net.targets('YER>SUB');
  const post = net.range('SUB');
  const cap = (net.projs.find((p) => p.key === 'YER>SUB')?.plastic?.capAbs ?? 1) as number;
  const sum = new Array<number>(FIELDS).fill(0);
  const n = new Array<number>(FIELDS).fill(0);
  for (let s = 0; s < w.length; s++) {
    const f = Math.floor(((tg[s] as number) - post.start) / (post.n / FIELDS));
    sum[f] = (sum[f] as number) + (w[s] as number);
    n[f] = (n[f] as number) + 1;
  }
  return sum.map((x, f) => x / (n[f] as number) / cap);
}

function share(make: (seed: number) => PlaceCircuit, s: PlaceSignals, field: number, moments = 25): number {
  let hit = 0;
  let n = 0;
  for (const seed of BRAINS) {
    const c = make(seed);
    for (let i = 0; i < moments; i++) {
      if (c.choose(s, (100 + i) * 20 * 60_000) === field) hit += 1;
      n += 1;
    }
  }
  return hit / n;
}

/** A brain that has seen water in a bowl reached from field AT three times, sated. */
function taught(seed: number): PlaceCircuit {
  const c = new PlaceCircuit(seed, TRAITS, null);
  for (let i = 0; i < 3; i++) c.choose(signals({ water: at(AT), thirst: 0 }), (i + 1) * 60_000);
  return c;
}

/** The control: the same brain through the same three choices, with no water seen. */
function naiveBrain(seed: number): PlaceCircuit {
  const c = new PlaceCircuit(seed, TRAITS, null);
  for (let i = 0; i < 3; i++) c.choose(signals({ thirst: 0 }), (i + 1) * 60_000);
  return c;
}

describe('place memory: where a bowl was', () => {
  it('one look writes about half the top in the field where water is seen, nothing elsewhere; seeing no bowl where it stands takes it down', () => {
    const c = new PlaceCircuit(7, TRAITS, null);
    c.choose(signals({ water: at(AT), thirst: 0 }), 60_000);
    const one = memory(c);
    measured.push(`one look: field ${AT} ${(one[AT] as number).toFixed(3)} of the top, the most anywhere else ${Math.max(...one.filter((_x, f) => f !== AT)).toExponential(2)}`);
    expect(one[AT]).toBeGreaterThan(0.3);
    expect(one[AT]).toBeLessThan(0.7);
    for (let f = 0; f < FIELDS; f++) if (f !== AT) expect(one[f]).toBeLessThan(1e-6);
    for (let i = 0; i < 3; i++) c.choose(signals({ water: at(AT), thirst: 0 }), (i + 2) * 60_000);
    const full = memory(c)[AT] as number;
    c.choose(signals({ here: AT, waterGone: at(AT), thirst: 0 }), 10 * 60_000);
    const gone = memory(c)[AT] as number;
    measured.push(`after four looks ${full.toFixed(3)}; after one look standing there with no bowl under the beak ${gone.toFixed(3)}`);
    expect(gone).toBeLessThan(0.8);
  });

  it('a sated bird is not drawn by the memory: its races are as without it', () => {
    const naive = share(naiveBrain, signals({ thirst: 0 }), AT);
    const remembered = share(taught, signals({ thirst: 0 }), AT);
    measured.push(`sated, nothing seen: share of races won by field ${AT} without memory ${naive.toFixed(4)}, with ${remembered.toFixed(4)}`);
    expect(remembered).toBe(naive);
  });

  it('a thirsty bird that does not see the water is drawn back to where it saw it', () => {
    const naive = share(naiveBrain, signals({ thirst: 0.9 }), AT);
    const remembered = share(taught, signals({ thirst: 0.9 }), AT);
    measured.push(`thirsty, nothing seen: share of races won by field ${AT} without memory ${naive.toFixed(4)}, with ${remembered.toFixed(4)}`);
    expect(remembered).toBeGreaterThan(2 * naive);
    expect(remembered - naive).toBeGreaterThanOrEqual(0.1);
  });
});
