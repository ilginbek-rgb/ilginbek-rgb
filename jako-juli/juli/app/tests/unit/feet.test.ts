/**
 * The feet of a standing bird (src/core/neuro/feet.ts). Bands: docs/TEST-SONUCLARI.md §253, written
 * before the runs. The measured values are printed at the end.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { FeetCircuit } from '../../src/core/neuro/feet';
import type { FeetState } from '../../src/core/neuro/feet';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED (feet)\n${measured.join('\n')}`));

const SEEDS = Array.from({ length: 30 }, (_, i) => 1031 + i);
const STEP = 500;

/** Stands calmly from `t` until a foot is up and at rest there; the time then. */
function untilUp(c: FeetCircuit, t = 0): number {
  while (c.up === 0 || c.moving(t)) {
    t += STEP;
    c.stand(t, 0, true);
    if (t > 6 * 3_600_000) throw new Error('no foot went up in six hours');
  }
  return t;
}

describe('the feet of a standing bird', () => {
  it('a startled bird stands on both feet within two seconds', () => {
    let down = 0;
    for (const seed of SEEDS) {
      const c = new FeetCircuit(seed, null);
      let t = untilUp(c);
      const end = t + 2000;
      while (t < end) c.stand((t += STEP), 0.5, true);
      const [l, r] = c.lifted(t);
      if (c.up === 0 && l === 0 && r === 0) down++;
    }
    measured.push(`A5 both feet down 2 s after arousal 0.5: ${down}/${SEEDS.length}`);
    expect(down).toBe(SEEDS.length);
  });

  it('through a night it changes feet, uses both, and never lifts the foot it stands on', () => {
    const changes: number[] = [];
    for (const seed of SEEDS.slice(0, 6)) {
      const c = new FeetCircuit(seed, null);
      let last = 0;
      let n = 0;
      const time = [0, 0];
      for (let t = STEP; t <= 10 * 3_600_000; t += STEP) {
        c.stand(t, 0, true);
        const [l, r] = c.lifted(t);
        expect(l === 0 || r === 0).toBe(true);
        if (c.up === 0) continue;
        (time[c.up < 0 ? 0 : 1] as number)++;
        if (last !== 0 && c.up !== last) n++;
        last = c.up;
      }
      const left = (time[0] as number) / ((time[0] as number) + (time[1] as number));
      measured.push(`seed ${seed}: ${n} changes in 10 h, left foot up ${(100 * left).toFixed(0)}% of the time`);
      expect(left).toBeGreaterThanOrEqual(0.2);
      expect(left).toBeLessThanOrEqual(0.8);
      changes.push(n);
    }
    changes.sort((a, b) => a - b);
    expect(changes[3]).toBeGreaterThanOrEqual(2);
    expect(changes[3]).toBeLessThanOrEqual(40);
  });

  it('the tired foot is the one that goes up', () => {
    const state = new FeetCircuit(1, null).exportState();
    let right = 0;
    let n = 0;
    for (const seed of SEEDS)
      for (const side of [0, 1] as const) {
        const load: [number, number] = side === 0 ? [0.9, 0.1] : [0.1, 0.9];
        const c = new FeetCircuit(seed, { ...state, rng: new FeetCircuit(seed, null).exportState().rng, load });
        untilUp(c);
        n++;
        if (c.up === (side === 0 ? -1 : 1)) right++;
      }
    measured.push(`the tired foot went up: ${right}/${n}`);
    expect(right / n).toBeGreaterThanOrEqual(0.9);
  });

  it('comes down at once for anything that needs both feet, and rests while it is up', () => {
    const c = new FeetCircuit(3, null);
    let t = untilUp(c);
    const side = c.up < 0 ? 0 : 1;
    const tired = c.tiredness(side);
    for (let i = 0; i < 600; i++) c.stand((t += STEP), 0, true);
    if (c.up === (side === 0 ? -1 : 1)) expect(c.tiredness(side)).toBeLessThan(tired);
    c.down(t);
    expect(c.up).toBe(0);
    expect(c.lifted(t + 5000)).toEqual([0, 0]);
  });

  it('is saved and goes on the same; a damaged state starts it afresh', () => {
    const a = new FeetCircuit(9, null);
    let t = untilUp(a);
    const saved = JSON.parse(JSON.stringify(a.exportState())) as FeetState;
    const b = new FeetCircuit(9, saved);
    expect(b.exportState()).toEqual(saved);
    for (let i = 0; i < 20_000; i++) {
      t += STEP;
      a.stand(t, 0, true);
      b.stand(t, 0, true);
    }
    expect(b.exportState()).toEqual(a.exportState());
    const fresh = new FeetCircuit(9, null).exportState();
    for (const bad of [{ ...saved, load: [2, 0] }, { ...saved, up: 5 }, { ...saved, rng: null }, { ...saved, changedMs: null }]) {
      expect(new FeetCircuit(9, bad as unknown as FeetState).exportState()).toEqual(fresh);
    }
  });
});
