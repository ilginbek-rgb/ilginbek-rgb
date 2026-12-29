/**
 * The log's measure of how unsteady the camera's picture is (src/main/logic/cameraSteadiness.ts,
 * 17 December 2026): a still picture gives nothing, the camera's exposure shows as a shift of
 * the view's light and not as squares, a square changing on its own shows as squares. The fovea's
 * fine squares and its centre (29 December 2026, notebook §333): only pairs of frames between
 * which the fovea did not move, and the noise of the dim squares in linear light, also when it is
 * smaller than the eye's rounding step.
 */
import { describe, expect, it } from 'vitest';
import { CameraSteadiness, DIM } from '../../src/main/logic/cameraSteadiness';
import { NO_LIGHT } from '../../src/core/neuro/retina';
import { P } from '../../src/core/params';

const F = P('eye.darkFloor');
const view = (k: number): number[] => Array.from({ length: 108 }, (_, i) => k * (0.2 + 0.5 * ((i * 37) % 108) / 108));
const colour = (k: number, hue = 0): number[] => Array.from({ length: 108 * 3 }, (_, j) => k * (0.15 + 0.4 * (((j * 53) % 324) / 324)) * (j % 3 === 0 ? Math.exp(hue) : 1));
const num = (line: string, name: string): number[] => {
  const m = new RegExp(`${name} ([0-9.]+)%? / ([0-9.]+)`).exec(line);
  if (!m) throw new Error(`${name} not in ${line}`);
  return [Number(m[1]), Number(m[2])];
};

describe('camera steadiness (log only)', () => {
  it('a still picture: every number is 0', () => {
    const c = new CameraSteadiness();
    for (let f = 0; f < 10; f++) c.add(view(1), colour(1));
    const line = c.line() as string;
    expect(line).toContain('9 frame pairs');
    for (const name of ['view light shift', 'view squares', 'light shift', 'light', 'hue shift', 'hue', 'past the change threshold']) expect(num(line, name)).toEqual([0, 0]);
  });

  it('the camera brightening the whole picture by 10% every other frame is a shift, not squares', () => {
    const c = new CameraSteadiness();
    for (let f = 0; f < 10; f++) c.add(view(f % 2 ? 1.1 : 1), colour(f % 2 ? 1.1 : 1));
    const line = c.line() as string;
    // Not exactly ln 1.1: the dark floor is added to every square's light.
    const shift = num(line, 'view light shift')[0] as number;
    expect(shift).toBeGreaterThan(0.07);
    expect(shift).toBeLessThan(Math.log(1.1) + 1e-3);
    expect(num(line, 'view squares')[0]).toBeLessThan(0.02);
    expect(num(line, 'hue shift')[1]).toBeLessThan(0.005);
  });

  it('one red channel moving is hue, and a strong one passes the change threshold', () => {
    const c = new CameraSteadiness();
    for (let f = 0; f < 6; f++) c.add(view(1), colour(1, f % 2 ? 0.3 : 0));
    const line = c.line() as string;
    expect(num(line, 'hue shift')[0]).toBeGreaterThan(0.2);
    expect(num(line, 'past the change threshold')[0]).toBeGreaterThan(50);
    expect(F).toBeGreaterThan(0);
  });

  it('starts afresh after every line; no line without two frames', () => {
    const c = new CameraSteadiness();
    c.add(view(1), colour(1));
    expect(c.line()).toBeNull();
    c.add(view(1.2), colour(1));
    expect(c.line()).toContain('1 frame pairs');
    expect(c.line()).toBeNull();
  });
});

// The fine squares: the eye's 24 x 18 fovea and 32 x 24 centre, rounded to 0.001 as the eye sends them.
const FOVEA = 24 * 18;
const CENTRE = 32 * 24;
const round = (x: number): number => Math.round(1000 * Math.max(0, Math.min(1, x))) / 1000;
const dimGrid = (n: number): number[] => Array.from({ length: n }, (_, i) => 0.002 + 0.018 * (((i * 29) % n) / n));
let seed = 20261229;
const gauss = (): number => {
  seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
  const u = (seed + 0.5) / 4294967296;
  seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
  const v = (seed + 0.5) / 4294967296;
  return Math.sqrt(-2 * Math.log(u)) * Math.cos(2 * Math.PI * v);
};
const noisy = (g: number[], sd: number): number[] => g.map((x) => round(x + sd * gauss()));
const fine = (line: string, grid: string): { pairs: number; light: number[]; linear: number[]; changed: number[] } => {
  const m = new RegExp(`${grid}, (\\d+) still pairs: light ([0-9.?]+)(?: / ([0-9.]+))?, dim squares \\(below ${DIM}\\) linear ([0-9.?]+)(?: / ([0-9.]+))?, dim squares changed ([0-9.?]+)%?(?: / ([0-9.]+)%)?`).exec(line);
  if (!m) throw new Error(`${grid} not in ${line}`);
  const two = (a?: string, b?: string): number[] => (a === '?' ? [] : [Number(a), Number(b)]);
  return { pairs: Number(m[1]), light: two(m[2], m[3]), linear: two(m[4], m[5]), changed: two(m[6], m[7]) };
};

describe('camera steadiness: the fine squares (log only)', () => {
  it('a still fovea on a still picture: every number is 0', () => {
    const c = new CameraSteadiness();
    const fov = dimGrid(FOVEA).map(round);
    const cen = dimGrid(CENTRE).map(round);
    for (let f = 0; f < 10; f++) c.add(view(1), colour(1), { fovea: fov, centre: cen, aim: [0.2, -0.1] });
    const line = c.line() as string;
    for (const grid of ['fovea fine squares', 'centre squares']) {
      const g = fine(line, grid);
      expect(g.pairs).toBe(9);
      expect(g.light).toEqual([0, 0]);
      expect(g.linear).toEqual([0, 0]);
      expect(g.changed).toEqual([0, 0]);
    }
  });

  it('pairs between which the fovea moved are left out; so is a frame with no fine squares', () => {
    const c = new CameraSteadiness();
    for (let f = 0; f < 6; f++) c.add(view(1), colour(1), { fovea: noisy(dimGrid(FOVEA), 0.01), centre: noisy(dimGrid(CENTRE), 0.01), aim: [0.01 * f, 0] });
    c.add(view(1), colour(1));
    const line = c.line() as string;
    expect(fine(line, 'fovea fine squares')).toEqual({ pairs: 0, light: [], linear: [], changed: [] });
    expect(fine(line, 'centre squares').pairs).toBe(0);
  });

  it('a noise smaller than one rounding step shows in the share of dim squares that change', () => {
    const c = new CameraSteadiness();
    const g = dimGrid(FOVEA);
    for (let f = 0; f < 40; f++) c.add(view(1), colour(1), { fovea: noisy(g, 0.0002), centre: dimGrid(CENTRE).map(round), aim: [0, 0] });
    const line = c.line() as string;
    const fv = fine(line, 'fovea fine squares');
    expect(fv.pairs).toBe(39);
    // About 1.13 x 0.0002 / 0.001 = 23% of them change by one step.
    expect(fv.changed[0]).toBeGreaterThan(15);
    expect(fv.changed[0]).toBeLessThan(30);
    expect(fv.linear[0]).toBeGreaterThan(0.0002);
    expect(fv.linear[0]).toBeLessThan(0.001);
    // The centre was still: its numbers stay 0.
    expect(fine(line, 'centre squares').changed).toEqual([0, 0]);
  });

  it('a noise larger than the step: the linear sd is that of the change of two frames', () => {
    const c = new CameraSteadiness();
    const g = dimGrid(CENTRE);
    for (let f = 0; f < 40; f++) c.add(view(1), colour(1), { fovea: dimGrid(FOVEA).map(round), centre: noisy(g, 0.002), aim: [0, 0] });
    const cn = fine(c.line() as string, 'centre squares');
    expect(cn.linear[0]).toBeGreaterThan(0.0024);
    expect(cn.linear[0]).toBeLessThan(0.0034);
    expect(cn.changed[0]).toBeGreaterThan(60);
    expect(cn.light[0]).toBeGreaterThan(0);
  });

  it('squares the picture does not reach are left out', () => {
    const c = new CameraSteadiness();
    const g = dimGrid(FOVEA).map(round);
    for (let f = 0; f < 6; f++) {
      // Half the fovea outside the picture, and which half changes from frame to frame: not a change of light.
      const fov = g.map((x, i) => ((i + f) % 2 === 0 ? NO_LIGHT : x));
      c.add(view(1), colour(1), { fovea: fov, aim: [1.2, 0] });
    }
    const fv = fine(c.line() as string, 'fovea fine squares');
    expect(fv.pairs).toBe(0);
    const d = new CameraSteadiness();
    for (let f = 0; f < 6; f++) d.add(view(1), colour(1), { fovea: g.map((x, i) => (i % 2 === 0 ? NO_LIGHT : x)), aim: [1.2, 0] });
    const still = fine(d.line() as string, 'fovea fine squares');
    expect(still.pairs).toBe(5);
    expect(still.changed).toEqual([0, 0]);
  });
});
