/** The highest rates in the log line of the eye (src/main/logic/ratePeaks.ts), and that reading them leaves the bird alone. */
import { describe, expect, it } from 'vitest';
import { EYE_COLS, EYE_ROWS } from '../../src/core/neuro/retina';
import { Simulation } from '../../src/core/sim/simulation';
import { RatePeaks } from '../../src/main/logic/ratePeaks';

const REGIONS = [['RG', 'retina'], ['TE', 'tectum']] as const;

describe('the highest rates since the last log line', () => {
  it('keeps the highest reading of each region and starts afresh after the line', () => {
    const p = new RatePeaks(REGIONS);
    for (const [rg, te] of [[1, 0.2], [8.66, 0.1], [2, Number.NaN]] as const) p.add((k) => (k === 'RG' ? rg : te));
    expect(p.line()).toBe('highest since last line: retina 8.7 Hz, tectum 0.2 Hz');
    expect(p.line()).toBe('highest since last line: retina 0.0 Hz, tectum 0.0 Hz');
  });

  it('a short change of the picture shows in it though the retina is silent again when the line is written; the bird is the same with and without', () => {
    const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
    const live = (read: boolean): { save: string; line: string; now: number } => {
      const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1, 11), rooms: ROOMS, tzOffsetMin: 0, name: '' });
      sim.command({ type: 'setSenses', camera: true });
      const p = new RatePeaks(REGIONS);
      const grey = Array.from({ length: EYE_COLS * EYE_ROWS }, () => 0.2);
      const other = grey.map((v, i) => (i % EYE_COLS < EYE_COLS / 2 ? 0.6 : v));
      for (let k = 0; k < 90; k++) {
        const cells = k >= 40 && k < 44 ? other : grey;
        expect(sim.command({ type: 'see', frames: [{ dtS: 0.13, cells: [...cells] }] }).ok).toBe(true);
        sim.advanceSim(0.13);
        if (read) p.add((key) => sim.regionRate(key));
      }
      return { save: JSON.stringify(sim.getState()), line: p.line(), now: sim.regionRate('RG') };
    };
    const a = live(true);
    const b = live(false);
    console.log(a.line, '| at the end', a.now);
    expect(a.save).toBe(b.save);
    expect(a.now).toBeLessThan(0.1);
    expect(Number(a.line.match(/retina ([\d.]+) Hz/)?.[1])).toBeGreaterThan(1);
  });
});
