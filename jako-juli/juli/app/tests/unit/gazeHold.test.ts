/**
 * How long a look is held (src/core/neuro/gaze.ts, `held`): by the cells of the posture that turned
 * the head, until they have adapted or something moves elsewhere. Bands: docs/TEST-SONUCLARI.md
 * §253, written before the runs. The measured values are printed at the end.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { GazeCircuit, gazeLean } from '../../src/core/neuro/gaze';
import type { GazeAim, GazeEye } from '../../src/core/neuro/gaze';
import { P } from '../../src/core/params';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED (held looks)\n${measured.join('\n')}`));

const L = 205;
const EYE: GazeEye = { room: 'main', x: 900, y: 800 };
const DIRS = P('near.dirs');
const SEEDS = Array.from({ length: 20 }, (_, i) => 2001 + i);
const STEP = 500;

/** Length of one look asked at `t`, ms (at most a minute). */
function length(c: GazeCircuit, t: number): number {
  for (let ms = STEP; ms <= 60_000; ms += STEP) if (!c.held(EYE, 1, t + ms, L)) return ms;
  return 60_000;
}

describe('a held look', () => {
  it('ends by itself after a few seconds, never after the same time', () => {
    const all: number[] = [];
    for (const seed of SEEDS) {
      const c = new GazeCircuit(seed, null);
      let t = 0;
      for (let i = 0; i < 40; i++) {
        if (c.choose(EYE, 1, t, L) < 0) {
          t += STEP;
          continue;
        }
        const ms = length(c, t);
        all.push(ms / 1000);
        t += ms;
      }
    }
    all.sort((a, b) => a - b);
    const at = (q: number): number => all[Math.floor(q * all.length)] as number;
    const mean = all.reduce((a, b) => a + b, 0) / all.length;
    const cv = Math.sqrt(all.reduce((a, b) => a + (b - mean) ** 2, 0) / all.length) / mean;
    measured.push(`B1 ${all.length} looks: median ${at(0.5)} s, 90% ${at(0.9)} s, cv ${cv.toFixed(2)}`);
    expect(at(0.5)).toBeGreaterThanOrEqual(1);
    expect(at(0.5)).toBeLessThanOrEqual(4);
    expect(at(0.9)).toBeLessThanOrEqual(12);
    expect(cv).toBeGreaterThanOrEqual(0.4);
  });

  it('ends when something moves on the other side', () => {
    const share = (moves: boolean): number => {
      let ended = 0;
      let n = 0;
      for (const seed of SEEDS)
        for (let i = 1; i <= 10; i++) {
          const c = new GazeCircuit(seed * 100 + i, null);
          const t = 60_000;
          if (c.choose(EYE, 1, t, L) < 0) continue;
          const side = (c.aim() as GazeAim).side;
          const counts = new Array<number>(DIRS).fill(0);
          // Level with the eye, on the side the head is turned away from (slices run from the right, y down).
          for (const s of side === 1 ? [DIRS / 2 - 1, DIRS / 2] : [0, DIRS - 1]) counts[s] = moves ? P('gaze.near.full') : 0;
          c.see(counts, 0, 0, EYE, t + 200, L);
          n++;
          if (!c.held(EYE, 1, t + 500, L) || !c.held(EYE, 1, t + 1000, L)) ended++;
        }
      return ended / n;
    };
    const moved = share(true);
    const still = share(false);
    measured.push(`B2 ended within 1 s: ${(100 * moved).toFixed(0)}% when something moved, ${(100 * still).toFixed(0)}% when nothing did`);
    expect(moved).toBeGreaterThanOrEqual(0.8);
    expect(still).toBeLessThanOrEqual(moved / 2);
  });

  it('no look is held after the head was let go, and the look held is saved', () => {
    const c = new GazeCircuit(5, null);
    let t = 0;
    while (c.choose(EYE, 1, t, L) < 0) t += 1000;
    const b = new GazeCircuit(5, c.exportState());
    expect(b.exportState()).toEqual(c.exportState());
    expect(b.held(EYE, 1, t + 100, L)).toBe(c.held(EYE, 1, t + 100, L));
    // A damaged save starts the whole circuit afresh, the held look included (23 Dec 2026).
    const state = c.exportState();
    expect(state.holding).toBeGreaterThanOrEqual(0);
    expect(new GazeCircuit(5, { ...state, noise: state.noise.slice(1) }).exportState()).toEqual(new GazeCircuit(5, null).exportState());
    c.release();
    expect(c.held(EYE, 1, t + 200, L)).toBe(false);
  });

  it('the head leans with a look off the horizon: the eye of the side it is turned to goes up or down', () => {
    const level = P('gaze.pitchLowest') + Math.floor(P('gaze.pitchRows') / 2) * P('gaze.pitchStep');
    const aim = (pitch: number, side: 1 | -1): GazeAim => ({ g: 0, alpha: 0, pitch, side });
    expect(gazeLean(aim(level, 1))).toBeCloseTo(0, 12);
    expect(gazeLean(aim(level + 0.2, 1))).toBeGreaterThan(0);
    expect(gazeLean(aim(level - 0.2, 1))).toBeLessThan(0);
    expect(gazeLean(aim(level + 0.2, -1))).toBeCloseTo(-gazeLean(aim(level + 0.2, 1)), 12);
    expect(Math.abs(gazeLean(aim(level + 5, 1)))).toBeCloseTo(P('gaze.tiltRad'), 12);
  });
});
