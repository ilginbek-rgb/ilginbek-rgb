/**
 * Which morsel (neuro/morsel.ts, §249, 23 Dec 2026): the foods in the bowl race as cells, and what
 * they are worth is learned from their taste. The bands were written before the runs
 * (docs/TEST-SONUCLARI.md §249).
 */
import { describe, expect, it } from 'vitest';
import { getFood } from '../../src/core/food';
import { MorselCircuit } from '../../src/core/neuro/morsel';
import type { FoodItem } from '../../src/core/types';

const SEEDS = [111, 112, 113, 114, 115, 116, 117, 118, 119, 120];
const TRAITS = { taste: { fat: 1, sugar: 0.8, crunch: 0.4, colour: 0.3 } };
const cup = (sunflower: number, pellet: number) => [
  { foodId: 'sunflower', grams: sunflower },
  { foodId: 'pellet', grams: pellet },
];
const EVEN = cup(10, 10);
const food = (id: string): FoodItem => getFood(id) as FoodItem;
const mean = (a: readonly number[]): number => a.reduce((s, x) => s + x, 0) / a.length;
const HOUR = 3_600_000;

/** A bird at its bowls: looks and bites every 20 s, days of five meals of eight bites. */
class Eater {
  t = 0;
  constructor(readonly m: MorselCircuit) {}
  /** Share of sunflower among `n` looks into the bowl without eating. */
  looks(n: number, bowl = EVEN): number {
    let a = 0;
    for (let i = 0; i < n; i++) if (this.m.choose(bowl, (this.t += 20_000))?.id === 'sunflower') a++;
    return a / n;
  }
  /** Eats what it chooses; the absolute surprise of each bite. */
  days(n: number): number[] {
    const out: number[] = [];
    for (let meal = 0; meal < n * 5; meal++) {
      this.t += 2 * HOUR;
      for (let i = 0; i < 8; i++) {
        const f = this.m.choose(EVEN, (this.t += 20_000)) as FoodItem;
        this.m.tasted(f, this.t);
        out.push(Math.abs(this.m.surprise));
      }
    }
    return out;
  }
  rest(hours: number): void {
    this.t += hours * HOUR;
  }
}
const fresh = (seed: number): Eater => new Eater(new MorselCircuit(seed, TRAITS, null));

describe('which morsel', () => {
  it('takes only what lies in the bowl, and nothing from an empty one or from what it cannot eat', () => {
    const m = fresh(3).m;
    expect(m.choose([], 0)).toBeNull();
    expect(m.choose([{ foodId: 'pellet', grams: 0 }], 0)).toBeNull();
    expect(m.choose([{ foodId: 'nope', grams: 5 }], 0)).toBeNull();
    expect(m.choose([{ foodId: 'avocado', grams: 5 }], 0)).toBeNull();
    expect(m.choose([{ foodId: 'pellet', grams: 5 }], 0)?.id).toBe('pellet');
  });

  it('L1: a bird that has tasted neither does not know the fat one (same colour, same amount)', () => {
    const shares = Array.from({ length: 20 }, (_, i) => fresh(111 + i).looks(100));
    console.log(`L1 naive share of sunflower ${mean(shares).toFixed(3)} (${Math.min(...shares).toFixed(2)}..${Math.max(...shares).toFixed(2)})`);
    expect(mean(shares)).toBeGreaterThan(0.4);
    expect(mean(shares)).toBeLessThan(0.6);
  });

  it('L2, L6: after days of eating both it wants the one that tasted better, and is no longer surprised by it', () => {
    const shares: number[] = [];
    const first: number[] = [];
    const last: number[] = [];
    for (const seed of SEEDS) {
      const b = fresh(seed);
      const s = b.days(6);
      first.push(mean(s.slice(0, 5)));
      last.push(mean(s.slice(-20)));
      b.rest(12);
      shares.push(b.looks(100));
    }
    console.log(`L2 ${shares.map((x) => x.toFixed(2)).join(' ')} | L6 ${mean(first).toFixed(3)} -> ${mean(last).toFixed(3)}`);
    expect(shares.filter((x) => x >= 0.75).length).toBeGreaterThanOrEqual(9);
    expect(mean(last)).toBeLessThanOrEqual(mean(first) / 2);
  });

  it('L3: untasted, what there is more of is taken more', () => {
    const shares = SEEDS.map((seed) => fresh(seed).looks(100, cup(25, 5)));
    const other = SEEDS.map((seed) => 1 - fresh(seed).looks(100, cup(5, 25)));
    console.log(`L3 ${mean([...shares, ...other]).toFixed(3)}`);
    expect(mean([...shares, ...other])).toBeGreaterThan(0.6);
  });

  it('L9: having learned, it picks the one it likes out of a mix with five times as much of the other', () => {
    const shares = SEEDS.map((seed) => {
      const b = fresh(seed);
      b.days(6);
      b.rest(12);
      return b.looks(100, cup(5, 25));
    });
    console.log(`L9 ${shares.map((x) => x.toFixed(2)).join(' ')}`);
    expect(mean(shares)).toBeGreaterThanOrEqual(0.5);
  });

  it('L4: after twenty of the same it wants that one less', () => {
    const drop = SEEDS.map((seed) => {
      const b = fresh(seed);
      b.days(6);
      b.rest(12);
      const rested = b.looks(100);
      for (let i = 0; i < 20; i++) b.m.tasted(food('sunflower'), (b.t += 20_000));
      let a = 0;
      for (let i = 0; i < 100; i++) if (b.m.choose(EVEN, b.t)?.id === 'sunflower') a++;
      return rested - a / 100;
    });
    console.log(`L4 ${drop.map((x) => x.toFixed(2)).join(' ')}`);
    expect(mean(drop)).toBeGreaterThanOrEqual(0.2);
  });

  it('L5: a food that has lost its taste is given up', () => {
    const stale: FoodItem = { ...food('sunflower'), sensory: { ...food('sunflower').sensory, fat: 0, sugar: 0, crunch: 0 } };
    const after = SEEDS.map((seed) => {
      const b = fresh(seed);
      b.days(6);
      for (let i = 0; i < 200; i++) {
        if (i % 8 === 0) b.rest(2);
        const f = b.m.choose(EVEN, (b.t += 20_000)) as FoodItem;
        b.m.tasted(f.id === 'sunflower' ? stale : f, b.t);
      }
      b.rest(12);
      return b.looks(100);
    });
    console.log(`L5 ${after.map((x) => x.toFixed(2)).join(' ')}`);
    expect(after.filter((x) => x < 0.5).length).toBeGreaterThanOrEqual(8);
  });

  it('L7: saved and opened it chooses the same, bite for bite', () => {
    const a = fresh(114);
    a.days(2);
    const saved = JSON.parse(JSON.stringify(a.m.exportState())) as ReturnType<MorselCircuit['exportState']>;
    const b = new Eater(new MorselCircuit(114, TRAITS, saved));
    b.t = a.t;
    for (let i = 0; i < 200; i++) {
      const x = a.m.choose(EVEN, (a.t += 20_000)) as FoodItem;
      const y = b.m.choose(EVEN, (b.t += 20_000)) as FoodItem;
      expect(y.id).toBe(x.id);
      a.m.tasted(x, a.t);
      b.m.tasted(y, b.t);
    }
    expect(b.m.exportState()).toEqual(a.m.exportState());
  });
});
