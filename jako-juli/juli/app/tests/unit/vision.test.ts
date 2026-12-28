/**
 * The finer eye (11 December 2026): the fovea's retina, colour cells, edge cells, motion cells
 * and the shape memory (neuro/retina.ts FoveaRetina, colourCurrents; neuro/circuit.ts
 * finerEye). Each is tried with a picture made for it, through the same `see` command the
 * camera uses.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimState } from '../../src/core/types';
import { COLOUR_COLS, COLOUR_ROWS, EYE_CELLS, EYE_COLS, EYE_ROWS, FOVEA_CELLS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN, validSight } from '../../src/core/neuro/retina';
import { foveaLevels, FOVEA_H, FOVEA_W } from '../../src/renderer/overlay/eye';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

type Rgb = [number, number, number];
type Scene = (x: number, y: number) => Rgb;
const clamp = (v: number): number => Math.min(1, Math.max(0, v));
const lum = (c: Rgb): number => clamp(0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]);

/** What the eye would send for `scene` (x, y in 0..1 of the whole view). */
function frame(scene: Scene): { cells: number[]; fovea: number[]; colour: number[] } {
  const cells: number[] = [];
  for (let r = 0; r < EYE_ROWS; r++) for (let c = 0; c < EYE_COLS; c++) cells.push(lum(scene((c + 0.5) / EYE_COLS, (r + 0.5) / EYE_ROWS)));
  const o = (1 - FOVEA_SPAN) / 2;
  const fovea: number[] = [];
  for (let r = 0; r < FOVEA_ROWS; r++) for (let c = 0; c < FOVEA_COLS; c++) fovea.push(lum(scene(o + (FOVEA_SPAN * (c + 0.5)) / FOVEA_COLS, o + (FOVEA_SPAN * (r + 0.5)) / FOVEA_ROWS)));
  const colour: number[] = [];
  for (let r = 0; r < COLOUR_ROWS; r++) for (let c = 0; c < COLOUR_COLS; c++) colour.push(...scene(o + (FOVEA_SPAN * (c + 0.5)) / COLOUR_COLS, o + (FOVEA_SPAN * (r + 0.5)) / COLOUR_ROWS).map(clamp));
  return { cells, fovea, colour };
}

function newSim(): Simulation {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'x' });
  sim.advanceSim(10 * 3600, { coarse: true });
  sim.command({ type: 'setSenses', camera: true });
  return sim;
}

function show(sim: Simulation, scene: (i: number) => Scene, n: number): ReturnType<Simulation['perception']> {
  for (let i = 0; i < n; i++) {
    const r = sim.command({ type: 'see', frames: [{ dtS: 0.1, ...frame(scene(i)) }] });
    expect(r.ok).toBe(true);
    sim.advanceSim(0.1);
  }
  return sim.perception();
}

const sum = (a: readonly number[], f: (i: number) => boolean): number => a.reduce((s, v, i) => (f(i) ? s + v : s), 0);
const grey: Scene = () => [0.4, 0.4, 0.4];

describe('the finer eye', () => {
  it('edge cells: an even surface leaves them silent, a vertical edge drives the vertical ones, a horizontal edge the horizontal ones', () => {
    const sim = newSim();
    let p = show(sim, () => grey, 20);
    expect(sum(p.edges, () => true)).toBe(0);
    p = show(sim, () => (x) => (x < 0.47 ? [0.1, 0.1, 0.1] : [0.8, 0.8, 0.8]), 20);
    const vertical = sum(p.edges, (i) => i % 4 === 0);
    expect(vertical).toBeGreaterThan(50);
    expect(vertical).toBeGreaterThan(3 * sum(p.edges, (i) => i % 4 === 2));
    p = show(sim, () => (_x, y) => (y < 0.53 ? [0.1, 0.1, 0.1] : [0.8, 0.8, 0.8]), 20);
    const horizontal = sum(p.edges, (i) => i % 4 === 2);
    expect(horizontal).toBeGreaterThan(50);
    expect(horizontal).toBeGreaterThan(3 * sum(p.edges, (i) => i % 4 === 0));
  });

  it('colour cells: a red patch on grey drives the redder cells under it, not the greener ones, and not elsewhere', () => {
    const sim = newSim();
    const p = show(sim, () => (x, y) => (Math.hypot(x - 0.5, y - 0.5) < 0.08 ? [0.8, 0.15, 0.1] : [0.4, 0.4, 0.4]), 10);
    const centre = Math.floor(COLOUR_ROWS / 2) * COLOUR_COLS + Math.floor(COLOUR_COLS / 2);
    expect(p.colourCells[4 * centre] as number).toBeGreaterThan(30);
    expect(p.colourCells[4 * centre + 1] as number).toBeLessThan(1);
    expect(p.colourCells[0] as number).toBeLessThan(1);
  });

  it('colour cells answer to colours against each other, not to the colour of the light', () => {
    const sim = newSim();
    const p = show(sim, () => () => [0.7, 0.5, 0.3], 10);
    expect(sum(p.colourCells, () => true)).toBe(0);
  });

  it('motion cells: a bar moving right drives the rightward cells, moving left the leftward ones', () => {
    const sim = newSim();
    show(sim, () => grey, 10);
    const bar = (dir: number, i: number): Scene => (x) => (Math.abs(x - (dir > 0 ? (i % 12) + 0.5 : 11.5 - (i % 12)) / 12) < 0.05 ? [0.9, 0.9, 0.9] : [0.2, 0.2, 0.2]);
    const run = (dir: number): { right: number; left: number } => {
      let right = 0;
      let left = 0;
      for (let i = 0; i < 24; i++) {
        const p = show(sim, () => bar(dir, i), 1);
        right += sum(p.motion, (k) => k % 4 === 0);
        left += sum(p.motion, (k) => k % 4 === 1);
      }
      return { right, left };
    };
    const r = run(1);
    expect(r.right).toBeGreaterThan(10 * Math.max(1, r.left));
    show(sim, () => grey, 20);
    const l = run(-1);
    expect(l.left).toBeGreaterThan(10 * Math.max(1, l.right));
  });

  it('shape memory: while looking its synapses learn, and two different shapes come to drive different cells', () => {
    const sim = newSim();
    const room: Scene = () => [0.3, 0.32, 0.35];
    const face: Scene = (x, y) => {
      if (Math.hypot((x - 0.5) / 0.7, y - 0.5) > 0.18) return [0.3, 0.32, 0.35];
      if (Math.hypot(x - 0.46, y - 0.45) < 0.02 || Math.hypot(x - 0.54, y - 0.45) < 0.02) return [0.05, 0.05, 0.05];
      return [0.75, 0.55, 0.45];
    };
    const other: Scene = (x, y) => (Math.abs(x - 0.5) < 0.12 && Math.abs(y - 0.5) < 0.12 ? (x < 0.5 ? [0.1, 0.4, 0.8] : [0.9, 0.9, 0.2]) : [0.3, 0.32, 0.35]);
    const cells = (sc: Scene): number[] => {
      show(sim, () => room, 30);
      const vm = new Array<number>(sim.perception().memory.length).fill(0);
      for (let i = 0; i < 20; i++) show(sim, () => sc, 1).memory.forEach((v, k) => (vm[k] = (vm[k] as number) + v / 20));
      return vm;
    };
    const overlap = (a: number[], b: number[]): number => {
      const dot = a.reduce((s, v, i) => s + v * (b[i] as number), 0);
      return dot / Math.sqrt(a.reduce((s, v) => s + v * v, 0) * b.reduce((s, v) => s + v * v, 0) || 1);
    };
    expect(sim.perception().shapeChange).toBe(0);
    show(sim, (i) => (x, y) => face(x - 0.02 * Math.sin(i / 7), y - 0.015 * Math.cos(i / 11)), 1200);
    expect(sim.perception().shapeChange).toBeGreaterThan(0.01);
    const f = cells(face);
    const o = cells(other);
    expect(f.reduce((a, b) => a + b, 0)).toBeGreaterThan(0);
    expect(o.reduce((a, b) => a + b, 0)).toBeGreaterThan(0);
    expect(overlap(f, o)).toBeLessThan(0.3);
  }, 120_000);

  it('an eye that sends only the coarse view still sees, and the finer cells stay silent', () => {
    const sim = newSim();
    for (let i = 0; i < 10; i++) {
      expect(sim.command({ type: 'see', frames: [{ dtS: 0.1, cells: Array.from({ length: EYE_CELLS }, (_v, c) => (c === 40 ? (i % 2 ? 0.15 : 0.9) : 0.5)) }] }).ok).toBe(true);
      sim.advanceSim(0.1);
    }
    const p = sim.perception();
    expect(p.foveaLight).toBeNull();
    expect(sum(p.brighter, () => true)).toBeGreaterThan(0);
    expect(sum(p.foveaBrighter, () => true) + sum(p.colourCells, () => true) + sum(p.edges, () => true)).toBe(0);
  });

  it('frames are checked: wrong lengths or values out of 0..1 are refused', () => {
    const f = frame(grey);
    expect(validSight({ dtS: 0.1, ...f })).toBe(true);
    expect(validSight({ dtS: 0.1, cells: f.cells, fovea: f.fovea.slice(1) })).toBe(false);
    expect(validSight({ dtS: 0.1, cells: f.cells, colour: f.colour.map(() => 2) })).toBe(false);
  });

  it('the eye reduces the middle of the picture to the fovea, mirrored, and to its colours', () => {
    const rgba = new Uint8ClampedArray(FOVEA_W * FOVEA_H * 4);
    for (let y = 0; y < FOVEA_H; y++) {
      for (let x = 0; x < FOVEA_W; x++) {
        const i = (y * FOVEA_W + x) * 4;
        // the camera's left half red, right half black
        rgba[i] = x < FOVEA_W / 2 ? 255 : 0;
        rgba[i + 3] = 255;
      }
    }
    const { fovea, colour } = foveaLevels(rgba);
    expect(fovea.length).toBe(FOVEA_CELLS);
    expect(colour.length).toBe(COLOUR_COLS * COLOUR_ROWS * 3);
    // Mirrored: the camera's left half is the bird's right.
    expect(fovea[0]).toBe(0);
    expect(fovea[FOVEA_COLS - 1] as number).toBeCloseTo(0.213, 3);
    expect(colour[3 * (COLOUR_COLS - 1)]).toBe(1);
    expect(colour[0]).toBe(0);
  });

  it('an old save without the shape synapses still loads, and the bird keeps what it had learned', () => {
    const sim = newSim();
    show(sim, () => grey, 5);
    const saved = JSON.parse(JSON.stringify(sim.getState())) as SimState;
    const w = (saved.behaviour as { neuro: { weights: Record<string, number[]> } }).neuro.weights;
    for (const key of Object.keys(w)) if (/^(WS>VM|CO>VM|VM>LC)/.test(key)) delete w[key];
    const kept = w['VE>LC'];
    expect(kept).toBeDefined();
    const back = Simulation.restore(saved, { rooms: CLI_ROOMS, tzOffsetMin: 0 });
    expect((back.getState().behaviour as { neuro: { weights: Record<string, number[]> } }).neuro.weights['VE>LC']).toEqual(kept);
    expect(back.perception().shapeChange).toBe(0);
  });
});
