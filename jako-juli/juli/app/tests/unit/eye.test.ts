/**
 * The bird's eye: what the camera shows becomes the light levels of a coarse grid, the retina
 * signals what changes in it, and the visual side of the neural brain lives through that.
 *
 * As in neuro.test.ts, every band here was set after measuring; the measured values are printed
 * at the end of the run (MEASURED) and quoted in docs/TEST-SONUCLARI.md.
 */
import { afterAll, describe, expect, it } from 'vitest';
import type { BehaviourState } from '../../src/core/behaviour/types';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import type { NeuroState, PopKey } from '../../src/core/neuro/circuit';
import { BANDS } from '../../src/core/neuro/cochlea';
import { EYE_CELLS, EYE_COLS, EYE_ROWS, Retina, contrasts, retinaCurrent, validSight } from '../../src/core/neuro/retina';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import { FINE, SAMPLE_H, SAMPLE_W, camerasNamed, lightLevels } from '../../src/renderer/overlay/eye';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const SILENT = new Array<number>(BANDS).fill(-90);
const BODY = { stress: 0.1, socialNeed: 0.3, asleep: false, vocalising: false };
const ORIENT_AT = P('orient.arousalAt');
const SEEDS = [1, 2, 3, 4, 5, 6, 7, 8];

/** A room as the grid sees it: a bright window top right, a darker desk at the bottom, a little texture. */
function room(seed = 3): number[] {
  const rng = new Rng(seed);
  const cells: number[] = [];
  for (let r = 0; r < EYE_ROWS; r++) {
    for (let c = 0; c < EYE_COLS; c++) {
      let v = 0.32 + 0.1 * Math.sin(c * 0.7 + seed) + 0.08 * Math.cos(r * 0.9);
      if (r < 3 && c > 7) v = 0.8;
      if (r > 6) v *= 0.6;
      cells.push(Math.min(1, Math.max(0, v + 0.04 * (rng.next() - 0.5))));
    }
  }
  return cells;
}
/** The room with something `w` x `h` squares large of light level `lum` in it. */
function blob(base: readonly number[], col: number, row: number, w: number, h: number, lum: number): number[] {
  const out = base.slice();
  for (let r = row; r < row + h; r++) {
    for (let c = Math.round(col); c < Math.round(col) + w; c++) if (r >= 0 && r < EYE_ROWS && c >= 0 && c < EYE_COLS) out[r * EYE_COLS + c] = lum;
  }
  return out;
}
const noisy = (cells: readonly number[], rng: Rng, sigma: number): number[] => cells.map((v) => Math.min(1, Math.max(0, v * (1 + sigma * rng.normal(0, 1)))));

interface Tally {
  startles: number;
  flees: number;
  calls: number;
  peak: number;
  left: number;
  right: number;
}
const tally = (): Tally => ({ startles: 0, flees: 0, calls: 0, peak: 0, left: 0, right: 0 });
/** The brain looks at `cells` for a tenth of a second, in silence. */
function look(brain: NeuralBrain, cells: readonly number[], t: Tally, body = BODY): number {
  brain.see(cells, 0.1);
  const out = brain.listen(SILENT, 0.1, body);
  if (out.startle > 0) t.startles += 1;
  if (out.flee) t.flees += 1;
  if (out.call) t.calls += 1;
  if (out.gaze < 0) t.left += 1;
  if (out.gaze > 0) t.right += 1;
  t.peak = Math.max(t.peak, out.arousal);
  return out.arousal;
}
const spikes = (br: NeuralBrain, key: PopKey): number => br.net.count[br.net.popSlot(key)] as number;

describe('the eye: from a picture to light levels', () => {
  it('averages the picture into the grid, in linear light, mirrored left to right', () => {
    const rgba = new Uint8ClampedArray(SAMPLE_W * SAMPLE_H * 4);
    // Mid grey everywhere; the left quarter of the picture white; one sample of the top right square black.
    for (let y = 0; y < SAMPLE_H; y++) {
      for (let x = 0; x < SAMPLE_W; x++) {
        const v = x < SAMPLE_W / 4 ? 255 : 128;
        rgba.set([v, v, v, 255], (y * SAMPLE_W + x) * 4);
      }
    }
    rgba.set([0, 0, 0, 255], (SAMPLE_W - 1) * 4);
    const cells = lightLevels(rgba);
    expect(cells.length).toBe(EYE_CELLS);
    expect(validSight({ dtS: 0.1, cells })).toBe(true);
    // What the camera has on its left is in front of the right part of the screen.
    expect(cells[EYE_COLS - 1]).toBe(1);
    expect(cells[EYE_COLS * 4 + EYE_COLS - 3]).toBe(1);
    // sRGB 128 is 21.6 % of full light, not 50 %.
    expect(cells[EYE_COLS + 2]).toBeCloseTo(0.216, 3);
    // The one black sample darkens its square by a sixteenth: the top left one, after mirroring.
    expect(cells[0]).toBeCloseTo((0.2158 * (FINE * FINE - 1)) / (FINE * FINE), 3);
    // 192 numbers leave the page for a picture of 1728 samples; nothing else does.
    expect(Object.keys({ dtS: 0.1, cells })).toEqual(['dtS', 'cells']);
  });

  it('a frame is the light of exactly the squares of the grid, each between dark and full', () => {
    const cells = room();
    expect(validSight({ dtS: 0.1, cells })).toBe(true);
    expect(validSight({ dtS: 0.1, cells: cells.slice(1) })).toBe(false);
    expect(validSight({ dtS: 0.1, cells: [...cells, 0.5] })).toBe(false);
    expect(validSight({ dtS: 0.1, cells: cells.map((v, i) => (i === 5 ? -0.1 : v)) })).toBe(false);
    expect(validSight({ dtS: 0.1, cells: cells.map((v, i) => (i === 5 ? 1.01 : v)) })).toBe(false);
    expect(validSight({ dtS: 0, cells })).toBe(false);
    expect(validSight({ dtS: 3, cells })).toBe(false);
    expect(validSight(null)).toBe(false);
  });
});

describe('the eye: which camera', () => {
  // The two cameras of the machine the bird lives on, as the system names them.
  const devices = [
    { kind: 'audioinput', label: 'Mikrofon (Desk Cam Pro HD 1000)', deviceId: 'mic' },
    { kind: 'videoinput', label: 'Side Cam (3333:4444)', deviceId: 'a' },
    { kind: 'videoinput', label: 'Desk Cam Pro HD 1000 (1111:2222)', deviceId: 'b' },
    { kind: 'videoinput', label: 'Desk Cam Pro HD 1000 (1111:2222)', deviceId: '' },
  ];

  it('a chosen camera is found by part of its name, whatever the order and the case; a microphone of that name is no camera', () => {
    expect(camerasNamed(devices, 'Desk Cam Pro HD 1000')).toEqual(['b']);
    expect(camerasNamed(devices.slice().reverse(), 'desk cam')).toEqual(['b']);
    expect(camerasNamed(devices, ' Side Cam ')).toEqual(['a']);
    expect(camerasNamed(devices, '1111:2222')).toEqual(['b']);
  });

  it('a name no camera has finds nothing (the eye then stays shut instead of taking another camera), and no name is no choice', () => {
    expect(camerasNamed(devices, 'Creative')).toEqual([]);
    expect(camerasNamed(devices, '')).toEqual([]);
    expect(camerasNamed([], 'Side Cam')).toEqual([]);
    // Names hidden by the system: nothing can be chosen.
    expect(camerasNamed(devices.map((d) => ({ ...d, label: '' })), 'Side Cam')).toEqual([]);
  });
});

describe('the retina', () => {
  it('sees contrast, not brightness: the camera changing its exposure is not a change', () => {
    const a = contrasts(room(), new Float64Array(EYE_CELLS));
    let sum = 0;
    for (const v of a) sum += v;
    expect(sum).toBeCloseTo(0, 9);
    const b = contrasts(room().map((v) => v * 1.2), new Float64Array(EYE_CELLS));
    let worst = 0;
    for (let i = 0; i < EYE_CELLS; i++) worst = Math.max(worst, Math.abs((a[i] as number) - (b[i] as number)));
    measured.push(`exposure x1.2: largest change of contrast in a square ${worst.toFixed(3)} ln (cells answer from ${P('rg.thr')})`);
    expect(worst).toBeLessThan(P('rg.thr') / 3);
  });

  it('a cell needs a change above its threshold and saturates', () => {
    expect(retinaCurrent(0)).toBe(0);
    expect(retinaCurrent(P('rg.thr'))).toBe(0);
    expect(retinaCurrent(P('rg.thr') + 0.01)).toBeGreaterThan(1);
    expect(retinaCurrent(5)).toBeCloseTo(1 + P('rg.driveMax'), 9);
    expect(retinaCurrent(-1)).toBe(0);
  });

  it('is silent on a still view, answers a square that changes and gets used to it', () => {
    const retina = new Retina();
    const out = new Float64Array(EYE_CELLS * 2);
    const base = room();
    // The first view is taken as it is: opening the eye is not a change.
    expect(Array.from(retina.currents(base, 0.1, out)).every((x) => x === 0)).toBe(true);
    expect(Array.from(retina.currents(base, 0.1, out)).every((x) => x === 0)).toBe(true);
    const at = 4 * EYE_COLS + 2;
    const brighter = base.slice();
    brighter[at] = Math.min(1, (base[at] as number) * 2.5);
    retina.currents(brighter, 0.1, out);
    expect(out[2 * at]).toBeGreaterThan(1);
    expect(out[2 * at + 1]).toBe(0);
    // Its neighbours hardly notice (only the mean of the view moved).
    expect(out[2 * (at + 1)]).toBe(0);
    let frames = 1;
    while ((retina.currents(brighter, 0.1, out)[2 * at] as number) > 0 && frames < 100) frames += 1;
    measured.push(`a square 2.5 times brighter: its cell stays active for ${frames} frames of 0.1 s`);
    expect(frames).toBeGreaterThanOrEqual(3);
    expect(frames).toBeLessThanOrEqual(15);
    // Back to what it was: now the "darker" cell answers.
    retina.currents(base, 0.1, out);
    expect(out[2 * at]).toBe(0);
    expect(out[2 * at + 1]).toBeGreaterThan(1);
    // After the eye was closed nothing counts as a change.
    retina.reset();
    expect(Array.from(retina.currents(brighter, 0.1, out)).every((x) => x === 0)).toBe(true);
  });
});

describe('neural brain: seeing', () => {
  it('a still room, the noise of the camera and a change of exposure leave the brain quiet', () => {
    for (const seed of SEEDS.slice(0, 4)) {
      const brain = new NeuralBrain(seed, null);
      const base = room();
      const rng = new Rng(seed + 100);
      const t = tally();
      for (let i = 0; i < 30; i++) look(brain, base, t);
      expect(brain.seeing).toBe(true);
      for (let i = 0; i < 100; i++) look(brain, noisy(base, rng, 0.015), t);
      for (let i = 0; i < 30; i++) look(brain, base.map((v) => v * 1.2), t);
      expect(t).toEqual(tally());
      for (const k of ['TE', 'VE', 'LC', 'ST'] as PopKey[]) expect(spikes(brain, k), k).toBe(0);
    }
  });

  it('somebody walking through the view arouses a fresh bird enough to look, and does not startle it', () => {
    const peaks: number[] = [];
    for (const seed of SEEDS) {
      const brain = new NeuralBrain(seed, null);
      const base = room();
      const t = tally();
      for (let i = 0; i < 20; i++) look(brain, base, t);
      for (let i = 0; i < 40; i++) look(brain, blob(base, 11 - i * 0.3, 3, 3, 6, 0.12), t);
      peaks.push(t.peak);
      expect(t.startles).toBe(0);
    }
    measured.push(`a walk through the view, peak arousal of ${SEEDS.length} birds: ${peaks.map((p) => p.toFixed(2)).join(' ')}`);
    expect(peaks.filter((p) => p >= ORIENT_AT).length).toBeGreaterThanOrEqual(SEEDS.length - 1);
  });

  it('the gaze cells of the side where something moved win', () => {
    let rightOk = 0;
    let leftOk = 0;
    for (const seed of SEEDS) {
      for (const side of [1, -1]) {
        const brain = new NeuralBrain(seed, null);
        const base = room();
        const t = tally();
        for (let i = 0; i < 20; i++) look(brain, base, t);
        // Something appears near that edge and moves a little.
        const col = side > 0 ? EYE_COLS - 4 : 1;
        for (let i = 0; i < 15; i++) look(brain, blob(base, col + (i % 6 < 3 ? 0 : 1), 2, 3, 6, 0.12), t);
        if (side > 0 && t.right > 0 && t.left === 0) rightOk += 1;
        if (side < 0 && t.left > 0 && t.right === 0) leftOk += 1;
      }
    }
    measured.push(`gaze to the side of the movement, of ${SEEDS.length} birds: right ${rightOk}, left ${leftOk}`);
    expect(rightOk).toBeGreaterThanOrEqual(SEEDS.length - 1);
    expect(leftOk).toBeGreaterThanOrEqual(SEEDS.length - 1);
  });

  it('the same walk again and again stops arousing; the learning synapses weaken', () => {
    const first: number[] = [];
    const last: number[] = [];
    const gains: number[] = [];
    for (const seed of SEEDS.slice(0, 4)) {
      const brain = new NeuralBrain(seed, null);
      const base = room();
      const peaks: number[] = [];
      for (let pass = 0; pass < 12; pass++) {
        const t = tally();
        for (let i = 0; i < 40; i++) look(brain, blob(base, -2 + i * 0.4, 3, 3, 6, 0.12), t);
        for (let i = 0; i < 260; i++) look(brain, base, t);
        expect(t.startles).toBe(0);
        peaks.push(t.peak);
      }
      first.push(peaks[0] as number);
      last.push(peaks[11] as number);
      gains.push(brain.readout().sightGain);
      expect(peaks[11] as number).toBeLessThan((peaks[0] as number) * 0.7);
      expect(brain.readout().sightGain).toBeLessThan(1);
    }
    measured.push(`a walk every 30 s, peak arousal: first ${first.map((p) => p.toFixed(2)).join(' ')} | twelfth ${last.map((p) => p.toFixed(2)).join(' ')} | learned gain ${gains.map((g) => g.toFixed(3)).join(' ')}`);
  });

  it('somebody at the desk for ten minutes does not keep the bird aroused and never startles it', () => {
    const lines: string[] = [];
    for (const seed of SEEDS.slice(0, 3)) {
      const brain = new NeuralBrain(seed, null);
      const base = room();
      const rng = new Rng(seed * 3 + 1);
      const means: number[] = [];
      const t = tally();
      for (let min = 0; min < 10; min++) {
        let sum = 0;
        let lean = 0;
        let hand = 0;
        for (let q = 0; q < 600; q++) {
          if (rng.next() < 0.05) lean = rng.next() < 0.5 ? 0 : rng.next() < 0.5 ? 1 : -1;
          if (rng.next() < 0.08) hand = Math.floor(rng.next() * 4);
          let f = blob(base, 5 + lean, 2, 3, 7, 0.15);
          if (hand > 0) f = blob(f, 3 + hand, 6, 1, 1, 0.55);
          sum += look(brain, noisy(f, rng, 0.01), t);
        }
        means.push(sum / 600);
      }
      lines.push(`${means.map((m) => m.toFixed(2)).join(' ')} (gain ${brain.readout().sightGain.toFixed(2)})`);
      expect(t.startles).toBe(0);
      expect(means[0] as number).toBeLessThan(0.3);
      // The last three minutes are calmer than the first.
      expect(((means[7] as number) + (means[8] as number) + (means[9] as number)) / 3).toBeLessThan(Math.max(0.08, means[0] as number));
      expect(brain.readout().sightGain).toBeLessThan(1);
    }
    measured.push(`somebody at the desk, mean arousal per minute: ${lines.join(' | ')}`);
    // Time budget, not a band (16 Dec 2026): alone 140 s; a bird that eats in these minutes runs
    // the motor cells every millisecond, the pause between morsels too since motor slice 2b.
  }, 300_000);

  it('only a large part of the view changing at once startles; the same change spread over half a second does not', () => {
    const run = (seed: number, percent: number, frames: number): Tally => {
      const brain = new NeuralBrain(seed, null);
      const base = room();
      const t = tally();
      for (let i = 0; i < 20; i++) look(brain, base, t);
      const n = Math.round((EYE_CELLS * percent) / 100);
      const order = Array.from({ length: EYE_CELLS }, (_, i) => i).sort((a, b) => (a % EYE_COLS) - (b % EYE_COLS) || a - b);
      for (let k = 0; k < 20; k++) {
        const f = base.slice();
        const upTo = Math.round(n * Math.min(1, (k + 1) / frames));
        for (let q = 0; q < upTo; q++) f[order[q] as number] = (base[order[q] as number] as number) > 0.3 ? 0.06 : 0.85;
        look(brain, f, t);
      }
      return t;
    };
    const count = (percent: number, frames: number): number => SEEDS.filter((s) => run(s, percent, frames).startles > 0).length;
    const atOnce = [10, 20, 30, 50, 100].map((p) => count(p, 1));
    const spread = [30, 50, 100].map((p) => count(p, 5));
    measured.push(`birds of ${SEEDS.length} startled when 10 / 20 / 30 / 50 / 100 % of the view changes within 0.1 s: ${atOnce.join(' / ')}; when 30 / 50 / 100 % changes over 0.5 s: ${spread.join(' / ')}`);
    expect(atOnce[0]).toBe(0);
    expect(atOnce[1]).toBe(0);
    expect(atOnce[4] as number).toBeGreaterThanOrEqual(SEEDS.length - 2);
    expect(spread).toEqual([0, 0, 0]);
  });

  it('measured, everyday sudden changes: the lens covered, the light switched off, somebody appearing at once', () => {
    const scene = (seed: number, change: (base: number[]) => number[]): Tally => {
      const brain = new NeuralBrain(seed, null);
      const base = room();
      const t = tally();
      for (let i = 0; i < 20; i++) look(brain, base, t);
      const after = change(base);
      for (let i = 0; i < 20; i++) look(brain, after, t);
      return t;
    };
    const report = (name: string, change: (base: number[]) => number[]): Tally[] => {
      const all = SEEDS.map((s) => scene(s, change));
      measured.push(`${name}: startled ${all.filter((t) => t.startles > 0).length}/${SEEDS.length}, fled ${all.filter((t) => t.flees > 0).length}/${SEEDS.length}, peak arousal ${Math.min(...all.map((t) => t.peak)).toFixed(2)} .. ${Math.max(...all.map((t) => t.peak)).toFixed(2)}`);
      return all;
    };
    const covered = report('the lens covered at once (every square nearly black)', (base) => base.map(() => 0.01));
    const lightsOff = report('the light switched off (every square a tenth as bright)', (base) => base.map((v) => v * 0.1));
    const appears = report('somebody appearing at once (17 % of the view)', (base) => blob(base, 4, 3, 3, 6, 0.12));
    // What was measured, kept: none of these makes the bird flee, and somebody appearing does not startle it.
    for (const t of [...covered, ...lightsOff, ...appears]) expect(t.flees).toBe(0);
    for (const t of appears) expect(t.startles).toBe(0);
    for (const t of appears) expect(t.peak).toBeGreaterThanOrEqual(ORIENT_AT);
  });

  it('the eye closes when no view arrives: the cells of seeing sleep, and reopening on another view is not a change', () => {
    const brain = new NeuralBrain(5, null);
    const t = tally();
    for (let i = 0; i < 20; i++) look(brain, room(), t);
    expect(brain.seeing).toBe(true);
    // Sound goes on, the camera is gone.
    brain.listen(SILENT, 1, BODY);
    expect(brain.seeing).toBe(true);
    brain.listen(SILENT, 1, BODY);
    expect(brain.seeing).toBe(false);
    brain.listen(SILENT, 1, BODY);
    for (const k of ['RG', 'TE', 'VE', 'VI', 'GZL', 'GZR'] as PopKey[]) expect(spikes(brain, k), k).toBe(0);
    const other = blob(room(9), 2, 1, 6, 6, 0.9);
    const again = tally();
    for (let i = 0; i < 20; i++) look(brain, other, again);
    expect(brain.seeing).toBe(true);
    expect(again).toEqual(tally());
  });

  it('with the ear open the view waits for the sound of the same time; what nobody lives through is dropped', () => {
    const brain = new NeuralBrain(6, null);
    const base = room();
    for (let i = 0; i < 10; i++) brain.see(base, 0.1);
    brain.listen(SILENT, 1, BODY);
    expect(brain.seeing).toBe(true);
    // A second of walking arrives before the sound of that second does.
    for (let i = 0; i < 10; i++) brain.see(blob(base, 9 - i * 0.5, 3, 3, 6, 0.12), 0.1);
    expect(spikes(brain, 'TE')).toBe(0);
    brain.listen(SILENT, 1, BODY);
    expect(spikes(brain, 'RG')).toBeGreaterThan(0);
    expect(spikes(brain, 'TE')).toBeGreaterThan(0);
    // A minute of views that nobody lives through: only the newest few seconds are kept.
    for (let i = 0; i < 600; i++) brain.see(base, 0.1);
    let steps = 0;
    while (brain.seeing && steps < 30) {
      brain.listen(SILENT, 1, BODY);
      steps += 1;
    }
    expect(steps).toBeLessThanOrEqual(6);
  });

  it('what it has learned about sights is saved; a brain saved before it could see keeps what it had learned about sounds', () => {
    const brain = new NeuralBrain(4, null);
    const base = room();
    const t = tally();
    for (let pass = 0; pass < 4; pass++) {
      for (let i = 0; i < 40; i++) look(brain, blob(base, -2 + i * 0.4, 3, 3, 6, 0.12), t);
      for (let i = 0; i < 100; i++) look(brain, base, t);
    }
    const saved = brain.exportState() as NeuroState;
    // The learning synapses: sounds and sights to arousal, and (since 10 December 2026) those of
    // the startle reflex from the ear and from the view of the bird's surroundings.
    // Since 11 Dec 2026 (schema 8) the learning projections also save their silent contacts (`+`)
    // and the values they drift back to (`@c`).
    // Since 11 Dec 2026 also the shape memory of the finer eye (tests/unit/vision.test.ts): edges
    // and colour onto it (`WS>VM`, `CO>VM`) and it onto arousal (`VM>LC`).
    // Since 11 Dec 2026 also the synapses that make the contact call (`SOC>DM`), which learn from
    // whether a call is answered (tests/unit/callReply.test.ts).
    // Since 16 Dec 2026 also the recognition memory (`LF>RM`, `RM>RM`, tests/unit/recognition.test.ts)
    // and its silent contacts onto arousal and the social drive (`RM>LC`, `RM>SOC`, tests/unit/familiarSight.test.ts).
    expect(Object.keys(saved.weights).sort()).toEqual(['AN>ST', 'CO>VM', 'CO>VM@c', 'LF>RM', 'LF>RM@c', 'NE>LC', 'NE>LC+', 'NE>LC+@c', 'NE>LC@c', 'RM>LC', 'RM>LC+', 'RM>LC+@c', 'RM>LC@c', 'RM>RM', 'RM>RM@c', 'RM>SOC', 'RM>SOC+', 'RM>SOC+@c', 'RM>SOC@c', 'SOC>DM', 'TN>ST', 'VE>LC', 'VE>LC+', 'VE>LC+@c', 'VE>LC@c', 'VM>LC', 'VM>LC+', 'VM>LC+@c', 'VM>LC@c', 'WS>VM', 'WS>VM@c']);
    const again = new NeuralBrain(4, saved);
    expect(again.readout().sightGain).toBeCloseTo(brain.readout().sightGain, 12);
    expect(again.readout().sightGain).toBeLessThan(1);

    // A save from before 10 December 2026 knows only the synapses of hearing.
    const heard = (saved.weights['NE>LC'] as number[]).map((w, i) => (i % 7 === 0 ? w * 0.5 : w));
    const old: NeuroState = { livedS: saved.livedS, rng: saved.rng, weights: { 'NE>LC': heard } };
    const grown = new NeuralBrain(4, old);
    expect(grown.awake).toBe(true);
    expect((grown.exportState() as NeuroState).weights['NE>LC']).toEqual(heard);
    expect(grown.readout().sightGain).toBe(1);
    expect(grown.readout().reflexGain).toBe(1);
    expect(grown.readout().nearReflexGain).toBe(1);
    expect(grown.readout().arousalGain).toBeLessThan(1);
    // The call synapses a save does not know yet start as the seed wired them.
    expect((grown.exportState() as NeuroState).weights['SOC>DM']).toEqual(Array.from(new NeuralBrain(4, null).net.weights('SOC>DM')));
    // Weights that do not fit are still refused: that brain starts as the seed wires it.
    const broken = new NeuralBrain(4, { ...saved, weights: { ...saved.weights, 'VE>LC': [1, 2, 3] } });
    expect(broken.awake).toBe(false);
  });
});

describe('seeing: in the bird', () => {
  const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];
  const make = (seed: number): Simulation => {
    const sim = Simulation.createNew({ seed, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
    sim.setStrict(true);
    return sim;
  };
  const see = (sim: Simulation, cells: number[], dtS = 0.1): void => {
    expect(sim.command({ type: 'see', frames: [{ dtS, cells }] }).ok).toBe(true);
    sim.advanceSim(dtS);
  };
  const row = (sim: Simulation, key: string): number | string | undefined => sim.snapshot().vitals.find((v) => v.key === key)?.value;

  it('a bird whose eye is closed refuses a view, and a seeing one refuses what is not a view', () => {
    const sim = make(51);
    expect(sim.command({ type: 'see', frames: [{ dtS: 0.1, cells: room() }] }).ok).toBe(false);
    sim.command({ type: 'setSenses', camera: true });
    expect(sim.snapshot().senses).toEqual({ camera: true, microphone: false });
    expect((sim.getState().behaviour as BehaviourState).senses.camera).toBe(true);
    expect(sim.command({ type: 'see', frames: [{ dtS: 0.1, cells: room() }] }).ok).toBe(true);
    expect(sim.command({ type: 'see', frames: [] }).ok).toBe(false);
    expect(sim.command({ type: 'see', frames: [{ dtS: 0.1, cells: [0.5] }] }).ok).toBe(false);
    expect(row(sim, 'brain.eye')).toBe('görüyor');
  });

  it('asleep, its eyes are shut: nothing is seen at night', () => {
    const sim = make(51);
    sim.command({ type: 'setSenses', camera: true });
    // The record starts at midnight: within the hour the bird sleeps.
    sim.advanceSim(3600, { coarse: true });
    expect(sim.snapshot().behaviour.id).toBe('sleep');
    const base = room();
    for (let i = 0; i < 20; i++) see(sim, i < 10 ? base : blob(base, 2, 1, 8, 7, 0.9));
    expect(row(sim, 'brain.eye')).toBe('açık, görüntü bekliyor');
    expect(row(sim, 'brain.rate.RG')).toBe(0);
    expect(sim.snapshot().behaviour.id).toBe('sleep');
  });

  it('awake, with the ear closed, the brain lives through what the eye sees: the bird looks up to the side where something moved', () => {
    let lookedUp = 0;
    let toTheSide = 0;
    const seeds = [51, 52, 53, 54, 55, 56];
    for (const seed of seeds) {
      const sim = make(seed);
      sim.advanceSim(9 * 3600, { coarse: true });
      sim.command({ type: 'setSenses', camera: true });
      const base = room();
      let alert = false;
      let side = 0;
      // Up to two minutes: a still room, then something moving at the right edge, again and again.
      for (let i = 0; i < 1200 && !alert; i++) {
        const moving = i % 100 >= 60;
        see(sim, moving ? blob(base, EYE_COLS - 4 + (i % 6 < 3 ? 0 : 1), 2, 3, 6, 0.12) : base);
        const b = sim.snapshot().behaviour;
        if (b.id === 'perchIdle' && (sim.getState().behaviour as BehaviourState).cur.phase === 'alert') {
          alert = true;
          side = (sim.getState().behaviour as BehaviourState).alertSide;
        }
      }
      if (alert) lookedUp += 1;
      if (alert && side === 1) toTheSide += 1;
      expect(row(sim, 'brain.lived') as number).toBeGreaterThan(0);
    }
    measured.push(`in the bird, ear closed: looked up within two minutes ${lookedUp}/${seeds.length}, to the side of the movement ${toTheSide}/${lookedUp}`);
    expect(lookedUp).toBeGreaterThanOrEqual(seeds.length - 2);
    expect(toTheSide).toBe(lookedUp);
  });

  it('same seed, same views: same bird', () => {
    const run = (): string => {
      const sim = make(77);
      sim.advanceSim(9 * 3600, { coarse: true });
      sim.command({ type: 'setSenses', camera: true });
      const base = room();
      for (let i = 0; i < 300; i++) see(sim, i % 50 > 30 ? blob(base, 2 + (i % 5), 3, 3, 5, 0.1) : base);
      const s = sim.snapshot();
      return JSON.stringify([s.bird, s.behaviour, row(sim, 'brain.arousal'), row(sim, 'brain.sightGain'), row(sim, 'brain.rate.TE')]);
    };
    expect(run()).toBe(run());
  });
});
