import { describe, expect, it } from 'vitest';
import { Rng, deriveSeed } from '../../src/core/rng';

describe('Rng', () => {
  it('is deterministic for a seed and differs between seeds', () => {
    const a = new Rng(42);
    const b = new Rng(42);
    const c = new Rng(43);
    const seqA = Array.from({ length: 20 }, () => a.next());
    const seqB = Array.from({ length: 20 }, () => b.next());
    const seqC = Array.from({ length: 20 }, () => c.next());
    expect(seqA).toEqual(seqB);
    expect(seqA).not.toEqual(seqC);
  });

  it('returns values in [0, 1) with a sane mean', () => {
    const rng = new Rng(7);
    let sum = 0;
    const n = 20_000;
    for (let i = 0; i < n; i++) {
      const x = rng.next();
      expect(x).toBeGreaterThanOrEqual(0);
      expect(x).toBeLessThan(1);
      sum += x;
    }
    expect(sum / n).toBeGreaterThan(0.48);
    expect(sum / n).toBeLessThan(0.52);
  });

  it('serialises to plain JSON and a restored generator continues the same sequence', () => {
    const rng = new Rng(123);
    for (let i = 0; i < 57; i++) rng.next();
    rng.normal(0, 1);
    const state = JSON.parse(JSON.stringify(rng.getState())) as number[];
    expect(state).toHaveLength(4);
    for (const v of state) expect(Number.isInteger(v) && v >= 0 && v <= 0xffffffff).toBe(true);
    const restored = new Rng(state);
    const expected = Array.from({ length: 50 }, () => rng.next());
    const actual = Array.from({ length: 50 }, () => restored.next());
    expect(actual).toEqual(expected);
  });

  it('gaussFill draws the standard normal: moments and tails of two million deviates within five standard errors', () => {
    const n = 2_000_000;
    const rng = new Rng(11);
    const out = new Float64Array(1000);
    let m1 = 0;
    let m2 = 0;
    let m4 = 0;
    let serial = 0;
    let before = 0;
    // Two-sided tail shares of the normal distribution; the third cut is where the ziggurat's tail begins.
    const tails: Array<[number, number]> = [[1, 0.31731050786291415], [2, 0.04550026389635842], [3.442619855899, 5.76096e-4], [4, 6.334248366623996e-5]];
    const beyond = tails.map(() => 0);
    for (let k = 0; k < n / out.length; k++) {
      rng.gaussFill(out, out.length);
      for (const x of out) {
        m1 += x;
        m2 += x * x;
        m4 += x ** 4;
        serial += x * before;
        before = x;
        for (let i = 0; i < tails.length; i++) if (Math.abs(x) > (tails[i] as [number, number])[0]) beyond[i] = (beyond[i] as number) + 1;
      }
    }
    expect(Math.abs(m1 / n)).toBeLessThan(5 / Math.sqrt(n));
    expect(Math.abs(m2 / n - 1)).toBeLessThan(5 * Math.sqrt(2 / n));
    expect(Math.abs(m4 / n - 3)).toBeLessThan(5 * Math.sqrt(96 / n));
    expect(Math.abs(serial / n)).toBeLessThan(5 / Math.sqrt(n));
    tails.forEach(([cut, share], i) => {
      expect(Math.abs((beyond[i] as number) - n * share), `beyond ${cut}`).toBeLessThan(5 * Math.sqrt(n * share * (1 - share)));
    });
  });

  it('gaussFill in parts gives what one fill gives, and a restored generator goes on with it', () => {
    const whole = new Float64Array(600);
    new Rng(21).gaussFill(whole, 600);
    const rng = new Rng(21);
    const part = new Float64Array(400);
    rng.gaussFill(part, 400);
    const restored = new Rng(JSON.parse(JSON.stringify(rng.getState())) as number[]);
    const rest = new Float64Array(400);
    restored.gaussFill(rest, 200);
    expect([...part, ...rest.slice(0, 200)]).toEqual([...whole]);
    // Only the first n places are written.
    expect(rest.slice(200).every((x) => x === 0)).toBe(true);
  });

  it('getState returns a copy', () => {
    const rng = new Rng(5);
    const state = rng.getState();
    state[0] = 0;
    const twin = new Rng(5);
    expect(rng.next()).toBe(twin.next());
  });

  it('uniform, int, pick and normal behave', () => {
    const rng = new Rng(9);
    for (let i = 0; i < 2000; i++) {
      const u = rng.uniform(-2, 3);
      expect(u).toBeGreaterThanOrEqual(-2);
      expect(u).toBeLessThan(3);
      const k = rng.int(6);
      expect(Number.isInteger(k) && k >= 0 && k < 6).toBe(true);
      expect(['a', 'b', 'c']).toContain(rng.pick(['a', 'b', 'c'] as const));
    }
    let sum = 0;
    let sumSq = 0;
    const n = 40_000;
    for (let i = 0; i < n; i++) {
      const z = rng.normal(10, 2);
      sum += z;
      sumSq += z * z;
    }
    const mean = sum / n;
    const sd = Math.sqrt(sumSq / n - mean * mean);
    expect(mean).toBeGreaterThan(9.95);
    expect(mean).toBeLessThan(10.05);
    expect(sd).toBeGreaterThan(1.95);
    expect(sd).toBeLessThan(2.05);
  });

  it('rejects bad input', () => {
    expect(() => new Rng([1, 2, 3])).toThrow();
    expect(() => new Rng([1, 2, 3, Number.NaN])).toThrow();
    expect(() => new Rng(Number.NaN)).toThrow();
    expect(() => new Rng(1).pick([])).toThrow();
    expect(() => new Rng(1).int(0)).toThrow();
  });
});

describe('deriveSeed', () => {
  it('is stable, label-dependent and seed-dependent', () => {
    expect(deriveSeed(1, 'bio')).toBe(deriveSeed(1, 'bio'));
    expect(deriveSeed(1, 'bio')).not.toBe(deriveSeed(1, 'behaviour'));
    expect(deriveSeed(1, 'bio')).not.toBe(deriveSeed(2, 'bio'));
    const s = deriveSeed(99, 'world');
    expect(Number.isInteger(s) && s >= 0 && s <= 0xffffffff).toBe(true);
  });

  it('gives sub-streams that do not start identically', () => {
    const a = new Rng(deriveSeed(5, 'a'));
    const b = new Rng(deriveSeed(5, 'b'));
    expect(a.next()).not.toBe(b.next());
  });
});
