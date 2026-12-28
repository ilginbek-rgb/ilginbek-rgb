/**
 * B1 (22 December 2026, TEST-SONUCLARI §179): the fovea goes where the eye looks, also where the
 * camera does not see. Its window is not clamped to the picture or moved into it; the squares of it
 * the picture does not reach get no light (`NO_LIGHT`), are left out of every mean over the fovea,
 * and take what they show as it is when the picture reaches them again. Square by square.
 */
import { describe, expect, it } from 'vitest';
import {
  COLOUR_CELLS,
  COLOUR_COLS,
  COLOUR_ROWS,
  FIGURE_COLOUR_KINDS,
  FigureColourRetina,
  FOVEA_CELLS,
  FOVEA_COLS,
  FOVEA_ROWS,
  FOVEA_SPAN,
  FoveaRetina,
  EYE_CELLS,
  CENTRE_CELLS,
  NO_LIGHT,
  colourCurrents,
  contrasts,
  foveaAim,
  foveaWindow,
  validSight,
} from '../../src/core/neuro/retina';
import { foveaLevels, FOVEA_H, FOVEA_W, insidePart, squaresInside } from '../../src/renderer/overlay/eye';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import { PEOPLE, room, withPerson } from '../helpers/faces';
import { inner, show } from '../helpers/foveaView';

describe('B1: the fovea where the camera does not see', () => {
  it('B1b: the window\'s middle is where the eye\'s axis meets the picture; half outside with the axis on the edge, wholly outside from 1.5', () => {
    // The axis in the middle: the window in the middle, as before B1b.
    expect(foveaWindow({ x: 0, y: 0 })).toEqual({ x: (1 - FOVEA_SPAN) / 2, y: (1 - FOVEA_SPAN) / 2, span: FOVEA_SPAN });
    // The window moves as far as the axis: its middle at 0.5 - aim / 2 of the picture.
    for (const a of [-2, -1.2, -0.5, 0.3, 0.9, 1.7]) {
      const w = foveaWindow({ x: a, y: -a });
      expect(w.x + w.span / 2).toBeCloseTo(0.5 - a / 2, 12);
      expect(w.y + w.span / 2).toBeCloseTo(0.5 + a / 2, 12);
    }
    // The axis on the picture's edge (|aim| 1): exactly half the window outside, on each of the four edges.
    const share = (w: { x: number; y: number; span: number }): number =>
      (Math.max(0, Math.min(1, w.x + w.span) - Math.max(0, w.x)) * Math.max(0, Math.min(1, w.y + w.span) - Math.max(0, w.y))) / (w.span * w.span);
    for (const [x, y] of [[1, 0], [-1, 0], [0, 1], [0, -1]] as const) expect(share(foveaWindow({ x, y }))).toBeCloseTo(0.5, 12);
    // |aim| 1.5 and beyond: none of it inside; just short of 1.5: some of it still inside.
    for (const [x, y] of [[1.5, 0], [-1.5, 0], [0, 1.5], [0, -1.5], [2.2, 0.3], [-0.4, -3]] as const) expect(share(foveaWindow({ x, y }))).toBe(0);
    expect(share(foveaWindow({ x: 1.49, y: 0 }))).toBeGreaterThan(0);
    // Wholly inside up to |aim| 0.5, not beyond.
    expect(share(foveaWindow({ x: 0.5, y: -0.5 }))).toBeCloseTo(1, 12);
    expect(share(foveaWindow({ x: 0.51, y: 0 }))).toBeLessThan(1);
    // Preening the breast (quiet.ts preenReach, tract 0, head pitched -0.85): the window wholly below the picture.
    const breast = foveaWindow(foveaAim(0.3, -0.85, 1, 'perched'));
    expect(breast.y).toBeGreaterThanOrEqual(1);
  });

  it('the renderer takes only the squares wholly inside the picture, and draws only the part inside', () => {
    // A 640 x 480 picture, the window half outside to the left.
    const inside = squaresInside(640, 480, -160, 0, 320, 240, 4, 2);
    expect(inside).toEqual([false, false, true, true, false, false, true, true]);
    expect(insidePart(640, 480, 0, 0, 320, 240, 32, 24)?.whole).toBe(true);
    const part = insidePart(640, 480, -160, 0, 320, 240, 32, 24);
    expect(part).toMatchObject({ whole: false, sx: 0, sw: 160, dx: 16, dw: 16 });
    expect(insidePart(640, 480, -400, 0, 320, 240, 32, 24)).toBeNull();
    // Squares outside come out as NO_LIGHT, mirrored as the rest: the picture's left is the screen's right.
    const rgba = new Array<number>(FOVEA_W * FOVEA_H * 4).fill(128);
    const fine = squaresInside(640, 480, -160, 0, 320, 240, FOVEA_COLS, FOVEA_ROWS);
    const colour = squaresInside(640, 480, -160, 0, 320, 240, COLOUR_COLS, COLOUR_ROWS);
    const lv = foveaLevels(rgba, { fine, colour });
    expect(lv.fovea[0]).toBeGreaterThan(0);
    expect(lv.fovea[FOVEA_COLS - 1]).toBe(NO_LIGHT);
    expect(lv.colour.slice(3 * (COLOUR_COLS - 1), 3 * COLOUR_COLS)).toEqual([NO_LIGHT, NO_LIGHT, NO_LIGHT]);
    expect(lv.fovea.filter((v) => v === NO_LIGHT).length).toBe(FOVEA_CELLS / 2);
  });

  it('what arrives from the eye may carry NO_LIGHT squares and an aim outside -1..1, nothing else outside 0..1', () => {
    const cells = new Array<number>(EYE_CELLS).fill(0.5);
    const fovea = new Array<number>(FOVEA_CELLS).fill(0.5);
    fovea[3] = NO_LIGHT;
    const colour = new Array<number>(COLOUR_CELLS * 3).fill(0.4);
    colour.fill(NO_LIGHT, 0, 3);
    const centre = new Array<number>(CENTRE_CELLS).fill(NO_LIGHT);
    expect(validSight({ dtS: 0.1, cells, fovea, colour, centre, aim: [2.5, -4] })).toBe(true);
    expect(validSight({ dtS: 0.1, cells, fovea: fovea.map((v, i) => (i === 3 ? -0.5 : v)) })).toBe(false);
    expect(validSight({ dtS: 0.1, cells, colour: colour.map((v, i) => (i === 1 ? 0.4 : v)) })).toBe(false);
    expect(validSight({ dtS: 0.1, cells: cells.map((v, i) => (i === 0 ? NO_LIGHT : v)) })).toBe(false);
    expect(validSight({ dtS: 0.1, cells, aim: [Number.POSITIVE_INFINITY, 0] })).toBe(false);
  });

  it('a square without light gives no current and stays out of the mean; coming back it is no change', () => {
    const lightAll = Array.from({ length: FOVEA_CELLS }, (_, i) => 0.2 + 0.6 * ((i * 7) % 11) / 10);
    const half = lightAll.map((v, i) => (i % FOVEA_COLS < FOVEA_COLS / 2 ? v : NO_LIGHT));
    // The mean over the lit half only: each lit square's contrast is as if the fovea were that half.
    const c = new Float64Array(FOVEA_CELLS);
    contrasts(half, c);
    let sum = 0;
    for (let i = 0; i < FOVEA_CELLS; i++) if (half[i] !== NO_LIGHT) sum += c[i] as number;
    expect(Math.abs(sum)).toBeLessThan(1e-9);
    for (let i = 0; i < FOVEA_CELLS; i++) if (half[i] === NO_LIGHT) expect(c[i]).toBe(0);
    // The retina: no current where there is no light.
    const r = new FoveaRetina();
    const out = new Float64Array(FOVEA_CELLS * 2);
    r.currents(lightAll, 0.1, out);
    for (let k = 0; k < 20; k++) r.currents(half, 0.1, out);
    for (let i = 0; i < FOVEA_CELLS; i++) if (half[i] === NO_LIGHT) expect([out[2 * i], out[2 * i + 1]]).toEqual([0, 0]);
    // The picture reaches the other half again, showing something else there: as an eye opening, no change; only the lasting contrast (fg.sustain) that a still view goes on giving.
    const other = lightAll.map((v, i) => (i % FOVEA_COLS < FOVEA_COLS / 2 ? v : 1 - v));
    const back = new FoveaRetina();
    for (let k = 0; k < 20; k++) back.currents(half, 0.1, out);
    const backOut = new Float64Array(FOVEA_CELLS * 2);
    back.currents(other, 0.1, backOut);
    const still = new FoveaRetina();
    const stillOut = new Float64Array(FOVEA_CELLS * 2);
    still.currents(other, 0.1, stillOut);
    for (let i = 0; i < FOVEA_CELLS; i++) if (half[i] === NO_LIGHT) expect([backOut[2 * i], backOut[2 * i + 1]]).toEqual([stillOut[2 * i], stillOut[2 * i + 1]]);
  });

  it('colour squares without light give no current, stay out of the means, and are no change when they come back', () => {
    const rgb = Array.from({ length: COLOUR_CELLS * 3 }, (_, j) => 0.1 + 0.8 * ((j * 5) % 13) / 12);
    const some = rgb.map((v, j) => (Math.floor(j / 3) % COLOUR_COLS < 4 ? NO_LIGHT : v));
    const co = colourCurrents(some, new Float64Array(COLOUR_CELLS * 4));
    for (let i = 0; i < COLOUR_CELLS; i++) if (i % COLOUR_COLS < 4) expect(Array.from(co.slice(4 * i, 4 * i + 4))).toEqual([0, 0, 0, 0]);
    const cells = new Array<number>(EYE_CELLS).fill(0.4);
    const f = new FigureColourRetina();
    const fk = new Float64Array(COLOUR_CELLS * FIGURE_COLOUR_KINDS);
    const fx = new Float64Array(COLOUR_CELLS);
    for (let k = 0; k < 20; k++) f.currents(some, cells, 0.1, fk, fx);
    for (let i = 0; i < COLOUR_CELLS; i++) {
      if (i % COLOUR_COLS >= 4) continue;
      expect(Array.from(fk.slice(FIGURE_COLOUR_KINDS * i, FIGURE_COLOUR_KINDS * (i + 1)))).toEqual([0, 0, 0, 0, 0, 0]);
      expect(fx[i]).toBe(0);
    }
    // Back in the picture with colours never seen there: no change cell fires for them.
    f.currents(rgb.map((v) => 1 - v), cells, 0.1, fk, fx);
    for (let i = 0; i < COLOUR_CELLS; i++) if (i % COLOUR_COLS < 4) expect(fx[i]).toBe(0);
  });

  it('an eye looking wholly outside the picture: the fovea\'s cells are silent and the learning gate stays shut while a person moves in the room', () => {
    const brain = new NeuralBrain(7, null);
    const net = inner(brain).net;
    // Looking at the room first, then at the bird's own breast while a person walks through the picture.
    show(brain, () => room(), 20, 0, { aim: () => [0, 0] });
    const counts: Record<string, number> = {};
    let gate = 0;
    const walk = (i: number) => withPerson(PEOPLE.a, { cx: 0.1 + 0.8 * ((i % 60) / 60), cy: 0.5, scale: 1, yaw: 0.3 * Math.sin(i / 4), roll: 0, blink: 0, light: 1, lightSide: 0 }, room());
    const breast = foveaAim(0.3, -0.85, 1, 'perched');
    for (let k = 0; k < 60; k++) {
      const run = show(brain, walk, 1, 20 + k, { aim: () => [breast.x, breast.y] });
      for (const p of ['FG', 'CO', 'FK', 'FX', 'FI', 'FN', 'FC']) counts[p] = (counts[p] ?? 0) + (run.spikes[p] as number);
      gate = Math.max(gate, inner(brain).change);
    }
    expect(net.range('FG').n).toBeGreaterThan(0);
    // The first tenth of a second after the window left still lives through the last view.
    expect(counts.FN).toBe(0);
    expect(counts.FI).toBe(0);
    expect(gate).toBe(0);
  });
});
