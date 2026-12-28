/**
 * The log's measure of how unsteady the camera's picture is (src/main/logic/cameraSteadiness.ts,
 * 17 December 2026): a still picture gives nothing, the camera's exposure shows as a shift of
 * the view's light and not as squares, a square changing on its own shows as squares.
 */
import { describe, expect, it } from 'vitest';
import { CameraSteadiness } from '../../src/main/logic/cameraSteadiness';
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
