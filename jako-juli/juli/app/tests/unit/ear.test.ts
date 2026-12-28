import { describe, expect, it } from 'vitest';
import { AUDIBLE_DB, BANDS, FRAMES_MAX, bandEdgeHz, validSound } from '../../src/core/neuro/cochlea';
import { BLOCK, EarMeter, bandLevels } from '../../src/renderer/overlay/ear';

const RATE = 48_000;
const sine = (hz: number, amp: number, n = BLOCK, dc = 0): Float32Array =>
  Float32Array.from({ length: n }, (_, i) => dc + amp * Math.sin((2 * Math.PI * hz * i) / RATE));
const bandOf = (hz: number): number => {
  for (let b = 0; b < BANDS; b++) if (hz >= bandEdgeHz(b) && hz < bandEdgeHz(b + 1)) return b;
  return -1;
};
const loudest = (levels: number[]): number => levels.indexOf(Math.max(...levels));
const totalDb = (levels: number[]): number => 10 * Math.log10(levels.reduce((a, l) => a + Math.pow(10, l / 10), 0));
const flat = (db: number): number[] => Array.from({ length: BANDS }, () => db);

describe('cochlea: frequency bands', () => {
  it('has 24 logarithmically spaced bands from 100 Hz to 8 kHz', () => {
    expect(BANDS).toBe(24);
    expect(bandEdgeHz(0)).toBeCloseTo(100, 6);
    expect(bandEdgeHz(BANDS)).toBeCloseTo(8000, 6);
    for (let b = 0; b < BANDS; b++) expect(bandEdgeHz(b + 1) / bandEdgeHz(b)).toBeCloseTo(Math.pow(80, 1 / 24), 9);
  });

  it('silence is silent in every band', () => {
    expect(bandLevels(new Float32Array(BLOCK), RATE)).toEqual(flat(-120));
  });

  it('a 1 kHz tone lands in its own band at its true level', () => {
    const levels = bandLevels(sine(1000, 0.5), RATE);
    expect(loudest(levels)).toBe(bandOf(1000));
    // Mean square of a sine of amplitude 0.5 is 0.125 = -9.03 dB.
    expect(totalDb(levels)).toBeGreaterThan(-9.6);
    expect(totalDb(levels)).toBeLessThan(-8.5);
    levels.forEach((l, b) => {
      if (Math.abs(b - bandOf(1000)) >= 4) expect(l).toBeLessThan(-60);
    });
  });

  it('ten times the amplitude is 20 dB more', () => {
    const b = bandOf(2000);
    const soft = bandLevels(sine(2000, 0.02), RATE)[b] as number;
    const loud = bandLevels(sine(2000, 0.2), RATE)[b] as number;
    expect(loud - soft).toBeGreaterThan(19.7);
    expect(loud - soft).toBeLessThan(20.3);
  });

  it('a low tone, narrower than one analysis bin, still lands next to its band at about its level', () => {
    const levels = bandLevels(sine(150, 0.5), RATE);
    expect(Math.abs(loudest(levels) - bandOf(150))).toBeLessThanOrEqual(1);
    expect(Math.abs(totalDb(levels) + 9.03)).toBeLessThan(1.5);
  });

  it('white noise fills every band, wider bands more', () => {
    let seed = 12345;
    const x = Float32Array.from({ length: BLOCK }, () => {
      seed = (Math.imul(seed, 1664525) + 1013904223) | 0;
      return (seed / 2147483648) * 0.3;
    });
    const levels = bandLevels(x, RATE);
    for (const l of levels) expect(l).toBeGreaterThan(-75);
    // Band 20 is 1.2^15 = 15.4 times as wide as band 5: 11.9 dB for white noise (one block is noisy).
    const low = ((levels[4] as number) + (levels[5] as number) + (levels[6] as number)) / 3;
    const high = ((levels[19] as number) + (levels[20] as number) + (levels[21] as number)) / 3;
    expect(high - low).toBeGreaterThan(6);
    expect(high - low).toBeLessThan(18);
  });

  it('a constant offset of the microphone is not sound', () => {
    const plain = bandLevels(sine(1000, 0.5), RATE);
    const offset = bandLevels(sine(1000, 0.5, BLOCK, 0.3), RATE);
    const b = bandOf(1000);
    expect(Math.abs((plain[b] as number) - (offset[b] as number))).toBeLessThan(0.2);
    expect(offset[0] as number).toBeLessThan(-40);
  });

  it('uses the newest samples of a longer buffer and accepts a shorter one', () => {
    const long = new Float32Array(BLOCK * 2);
    long.set(sine(1000, 0.5), BLOCK);
    expect(loudest(bandLevels(long, RATE))).toBe(bandOf(1000));
    const short = bandLevels(sine(1000, 0.5, BLOCK / 2), RATE);
    expect(loudest(short)).toBe(bandOf(1000));
    expect(short).toHaveLength(BANDS);
  });
});

describe('ear: what is handed to the brain', () => {
  it('a quiet stretch becomes one frame per second, band by band the loudest it saw', () => {
    const m = new EarMeter();
    const a = flat(-90);
    const b = flat(-95);
    b[3] = AUDIBLE_DB - 1;
    let cmd = null;
    let n = 0;
    while (cmd === null) {
      cmd = m.add(n % 2 === 0 ? a : b, 0.04);
      n += 1;
    }
    expect(n).toBe(25);
    expect(cmd.frames).toHaveLength(1);
    expect(cmd.frames[0]?.dtS).toBeCloseTo(1, 9);
    const expected = flat(-90);
    expected[3] = AUDIBLE_DB - 1;
    expect(cmd.frames[0]?.bands).toEqual(expected);
  });

  it('audible sound is passed on block by block, after the quiet that came before it', () => {
    const m = new EarMeter();
    const loud = flat(-90);
    loud[10] = -30;
    expect(m.add(flat(-90), 0.04)).toBeNull();
    expect(m.add(flat(-90), 0.04)).toBeNull();
    expect(m.add(loud, 0.04)).toBeNull();
    expect(m.add(loud, 0.04)).toBeNull();
    expect(m.add(flat(-90), 0.04)).toBeNull();
    const cmd = m.add(loud, 0.04);
    expect(cmd).not.toBeNull();
    if (!cmd) return;
    expect(cmd.frames.map((f) => f.dtS)).toEqual([0.08, 0.04, 0.04, 0.04, 0.04]);
    expect(cmd.frames.map((f) => f.bands[10])).toEqual([-90, -30, -30, -90, -30]);
    expect(cmd.frames.every(validSound)).toBe(true);
    // The meter starts afresh.
    expect(m.add(flat(-90), 0.04)).toBeNull();
  });

  it('never sends more frames than one report may hold, and nothing but durations and band levels', () => {
    const m = new EarMeter();
    const loud = flat(-20);
    let cmd = null;
    let n = 0;
    while (cmd === null && n < 1000) {
      cmd = m.add(loud, 0.001);
      n += 1;
    }
    expect(cmd).not.toBeNull();
    if (!cmd) return;
    expect(cmd.frames.length).toBeLessThanOrEqual(FRAMES_MAX);
    expect(Object.keys(cmd)).toEqual(['type', 'frames']);
    for (const f of cmd.frames) expect(Object.keys(f).sort()).toEqual(['bands', 'dtS']);
  });
});
