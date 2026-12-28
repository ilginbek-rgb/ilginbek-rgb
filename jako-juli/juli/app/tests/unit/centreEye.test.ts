/**
 * The centre of the fovea (16 December 2026): a finer patch in the middle of the fovea, its edge
 * cells (WC) and complex cells (CX). And the binding rule of this work: none of these cells
 * reaches a population that existed before, so nothing the bird does changes because of them
 * (user, 16 December 2026: "hicbir hareketine vs müdahale etmeme kuralini asla es gecme").
 * Since slice 4 (same day) the recognition memory has silent contacts onto arousal and the social
 * drive; see `holdSilent` below.
 */
import { describe, expect, it } from 'vitest';
import { NeuralBrain, POPULATIONS } from '../../src/core/neuro/circuit';
import { CENTRE_CELLS, CENTRE_COLS, CENTRE_ROWS, CENTRE_SPAN, COLOUR_COLS, COLOUR_ROWS, EYE_COLS, EYE_ROWS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN, validSight } from '../../src/core/neuro/retina';
import { centreLevels, centreRegion, CENTRE_H, CENTRE_W } from '../../src/renderer/overlay/eye';
import { validateCommand } from '../../src/main/logic/validate';
import { PEOPLE, room, sample, withPerson, type Pose, type Scene } from '../helpers/faces';

/** The populations this work adds, and the figure's cells that came after them (slice 5a); everything else existed before it. */
const NEW = ['FC', 'WC', 'CX', 'LF', 'RM', 'RMI', 'FM', 'FMI', 'FE', 'FX', 'FD', 'FI', 'FK', 'FN'];

/**
 * Since 16 December 2026 (slice 4) the recognition memory reaches two regions that existed
 * before, arousal (LC) and the social drive (SOC), but only through silent contacts that start at
 * weight 0 and grow with experience. The binding rule holds while they are silent: here they are
 * held so (their cap set to 0, in this test only). What changes once they have grown, and only
 * through them: tests/unit/familiarSight.test.ts.
 */
const CONTACTS = ['RM>LC', 'RM>LC+', 'RM>SOC', 'RM>SOC+'];
function holdSilent(brain: NeuralBrain): NeuralBrain {
  const projs = (brain as unknown as { net: { projs: Array<{ key: string; plastic?: { capAbs?: number } }> } }).net.projs;
  for (const p of projs) if (p.key === 'RM>LC+' || p.key === 'RM>SOC+') (p.plastic as { capAbs?: number }).capAbs = 0;
  return brain;
}

/** What the eye sends for `scene`, the fovea and its centre in the middle of the view. */
function frame(scene: Scene, i: number, withCentre = true): { cells: number[]; fovea: number[]; colour: number[]; centre?: number[] } {
  const o = (1 - FOVEA_SPAN) / 2;
  const cw = CENTRE_SPAN;
  const ch = (CENTRE_SPAN * (4 / 3) * CENTRE_ROWS) / CENTRE_COLS;
  return {
    cells: sample(scene, 0, 0, 1, 1, EYE_COLS, EYE_ROWS, i, 0.01, false),
    fovea: sample(scene, o, o, FOVEA_SPAN, FOVEA_SPAN, FOVEA_COLS, FOVEA_ROWS, i, 0.01, false),
    colour: sample(scene, o, o, FOVEA_SPAN, FOVEA_SPAN, COLOUR_COLS, COLOUR_ROWS, i, 0.01, true),
    ...(withCentre ? { centre: sample(scene, 0.5 - cw / 2, 0.5 - ch / 2, cw, ch, CENTRE_COLS, CENTRE_ROWS, i, 0.01, false) } : {}),
  };
}

const awake = { stress: 0, socialNeed: 0.4, asleep: false, vocalising: false, light: 1 };
const quiet = new Array<number>(64).fill(-90);

type NetView = { count: Int32Array; cellCount: Int32Array; popSlot(k: string): number; range(k: string): { start: number; n: number } };

/**
 * Shows `scene(i)` for `n` tenths of a second; the spikes of every population, summed, what the
 * brain asked of the body after each tenth, and the spikes of every edge and complex cell.
 */
function show(brain: NeuralBrain, scene: (i: number) => Scene, n: number, withCentre = true, from = 0): { counts: Record<string, number>; outputs: string[]; cells: { WC: number[]; CX: number[] } } {
  const counts: Record<string, number> = {};
  const outputs: string[] = [];
  const net = (brain as unknown as { net: NetView }).net;
  const cells = { WC: new Array<number>(net.range('WC').n).fill(0), CX: new Array<number>(net.range('CX').n).fill(0) };
  for (let k = 0; k < n; k++) {
    const f = frame(scene(from + k), from + k, withCentre);
    brain.see(f.cells, 0.1, f.fovea, f.colour, f.centre);
    outputs.push(JSON.stringify(brain.listen(quiet, 0.1, awake)));
    for (const p of POPULATIONS) counts[p] = (counts[p] ?? 0) + (net.count[net.popSlot(p)] as number);
    for (const p of ['WC', 'CX'] as const) {
      const r = net.range(p);
      for (let c = 0; c < r.n; c++) cells[p][c] = (cells[p][c] as number) + (net.cellCount[r.start + c] as number);
    }
  }
  return { counts, outputs, cells };
}

/**
 * Of all spikes of `spikes` (one entry per cell, `kinds` cells per place), the share of the cells of
 * each orientation: vertical edges, rising diagonal, horizontal, falling diagonal.
 */
const orientationShares = (spikes: number[], kinds: number): number[] => {
  const by = [0, 0, 0, 0];
  spikes.forEach((s, i) => {
    by[(i % kinds) % 4] = (by[(i % kinds) % 4] as number) + s;
  });
  const all = by.reduce((a, b) => a + b, 0);
  return by.map((x) => (all > 0 ? x / all : 0));
};

/** How alike two answers of a population are (cosine of the spike counts of its cells). */
const alike = (a: number[], b: number[]): number => {
  let ab = 0;
  let aa = 0;
  let bb = 0;
  for (let i = 0; i < a.length; i++) {
    ab += (a[i] as number) * (b[i] as number);
    aa += (a[i] as number) ** 2;
    bb += (b[i] as number) ** 2;
  }
  return aa > 0 && bb > 0 ? ab / Math.sqrt(aa * bb) : 0;
};

/** One square of the centre, as a share of the picture's width. */
const SQ = CENTRE_SPAN / CENTRE_COLS;

const still: Pose = { cx: 0.5, cy: 0.5, scale: 1, yaw: 0, roll: 0, blink: 0, light: 1, lightSide: 0 };
const grey: Scene = () => [0.4, 0.4, 0.4];

describe('the centre of the fovea', () => {
  it('the eye reduces the centre to its grid, mirrored like the rest of the view', () => {
    const rgba = new Uint8ClampedArray(CENTRE_W * CENTRE_H * 4);
    // Left half of the sampled picture bright: after mirroring the right half of the grid is bright.
    for (let y = 0; y < CENTRE_H; y++) for (let x = 0; x < CENTRE_W; x++) for (let k = 0; k < 3; k++) rgba[(y * CENTRE_W + x) * 4 + k] = x < CENTRE_W / 2 ? 255 : 0;
    const out = centreLevels(rgba);
    expect(out.length).toBe(CENTRE_CELLS);
    expect(out[0]).toBe(0);
    expect(out[CENTRE_COLS - 1]).toBe(1);
  });

  it('a frame with a centre of the wrong size is refused; one without a centre is still taken', () => {
    const f = frame(grey, 0);
    expect(validSight({ dtS: 0.1, ...f })).toBe(true);
    expect(validSight({ dtS: 0.1, ...f, centre: (f.centre as number[]).slice(1) })).toBe(false);
    const { centre: _c, ...without } = f;
    expect(validSight({ dtS: 0.1, ...without })).toBe(true);
  });

  it('its edge cells are silent on an even surface; a vertical edge drives the vertical edge and complex cells', () => {
    const brain = new NeuralBrain(7, null);
    const flat = show(brain, () => grey, 10);
    expect([flat.counts.FC, flat.counts.WC, flat.counts.CX]).toEqual([0, 0, 0]);
    const edge = show(brain, () => (x) => (x < 0.49 ? [0.1, 0.1, 0.1] : [0.8, 0.8, 0.8]), 10);
    const pct = (a: number[]): string => a.map((x) => `${(100 * x).toFixed(1)}%`).join(' / ');
    const ws = orientationShares(edge.cells.WC, 8);
    const xs = orientationShares(edge.cells.CX, 4);
    console.log(`MEASURED vertical edge, 1 s: edge cells ${edge.counts.WC} spikes (vertical / rising / horizontal / falling ${pct(ws)}), complex cells ${edge.counts.CX} (${pct(xs)})`);
    // Measured on 16 December 2026: 2165 and 3963 spikes. Four orientations 45 degrees apart are
    // broadly tuned: a diagonal cell's field lies half along a vertical edge.
    expect(edge.counts.WC as number).toBeGreaterThan(1000);
    expect(edge.counts.CX as number).toBeGreaterThan(2000);
    for (const s of [ws, xs]) {
      expect(s[0] as number).toBeGreaterThan(1.5 * Math.max(s[1] as number, s[3] as number));
      expect(s[2] as number).toBeLessThan(0.05);
    }
  });

  it('a complex cell keeps its answer when the edge shifts a little or turns from dark to light; a simple edge cell does not; another orientation is another answer', () => {
    // A dark vertical bar three squares wide in the middle of the centre.
    const bar = (shift: number, dark = true): Scene => (x) => ((Math.abs(x - 0.5 - shift * SQ) < (3 * SQ) / 2) === dark ? [0.08, 0.08, 0.08] : [0.6, 0.6, 0.6]);
    const answer = (scene: Scene): { WC: number[]; CX: number[] } => show(new NeuralBrain(7, null), () => scene, 10).cells;
    const base = answer(bar(0));
    const one = answer(bar(1));
    const two = answer(bar(2));
    const light = answer(bar(0, false));
    // The same bar lying (three squares high: a square is 4/3 as tall a share of the 4:3 picture's height as of its width).
    const lying = answer((_x, y) => (Math.abs(y - 0.5) < 2 * SQ ? [0.08, 0.08, 0.08] : [0.6, 0.6, 0.6]));
    const rows = { one, two, light, lying };
    console.log(`MEASURED alike to the bar: ${Object.entries(rows).map(([k, r]) => `${k} edge ${alike(base.WC, r.WC).toFixed(3)} complex ${alike(base.CX, r.CX).toFixed(3)}`).join('; ')}`);
    // Measured on 16 December 2026 (seed 7): shifted one square 0.473 / 0.778, two squares 0.000 / 0.633, light bar 0.000 / 0.660, lying bar 0 / 0.
    expect(alike(base.CX, one.CX)).toBeGreaterThan(0.7);
    expect(alike(base.CX, one.CX)).toBeGreaterThan(alike(base.WC, one.WC) + 0.2);
    expect(alike(base.CX, two.CX)).toBeGreaterThan(0.5);
    expect(alike(base.WC, two.WC)).toBeLessThan(0.1);
    expect(alike(base.CX, light.CX)).toBeGreaterThan(0.5);
    expect(alike(base.WC, light.WC)).toBeLessThan(0.1);
    expect(alike(base.CX, lying.CX)).toBeLessThan(0.1);
  });

  it('the eye takes the centre around the middle of the fovea, inside the picture, its squares square', () => {
    const w = 640;
    const h = 480;
    const fx = (w * (1 - FOVEA_SPAN)) / 2;
    const fy = (h * (1 - FOVEA_SPAN)) / 2;
    const mid = centreRegion(w, h, fx, fy);
    expect(mid.w).toBeCloseTo(w * CENTRE_SPAN, 9);
    expect(mid.w / CENTRE_COLS).toBeCloseTo(mid.h / CENTRE_ROWS, 9);
    expect(mid.x + mid.w / 2).toBeCloseTo(w / 2, 9);
    expect(mid.y + mid.h / 2).toBeCloseTo(h / 2, 9);
    // The head turned so far that the fovea lies in a corner of the picture: the centre stays in
    // the fovea's middle, and so inside the picture.
    for (const [x, y] of [[0, 0], [w * (1 - FOVEA_SPAN), h * (1 - FOVEA_SPAN)]] as const) {
      const r = centreRegion(w, h, x, y);
      expect(r.x + r.w / 2).toBeCloseTo(x + (w * FOVEA_SPAN) / 2, 9);
      expect(r.y + r.h / 2).toBeCloseTo(y + (h * FOVEA_SPAN) / 2, 9);
      expect(r.x).toBeGreaterThanOrEqual(x);
      expect(r.y).toBeGreaterThanOrEqual(y);
      expect(r.x + r.w).toBeLessThanOrEqual(x + w * FOVEA_SPAN);
      expect(r.y + r.h).toBeLessThanOrEqual(y + h * FOVEA_SPAN);
    }
    // A picture so wide that the centre sticks out at the top: it stays around the fovea's middle,
    // its squares square, and the squares outside the picture get no light (B1, 22 December 2026,
    // TEST-SONUCLARI §179: before, it was moved inside and squeezed to the picture's height).
    const wide = centreRegion(1000, 100, 0, 0);
    expect(wide.y + wide.h / 2).toBeCloseTo((100 * FOVEA_SPAN) / 2, 9);
    expect(wide.w / CENTRE_COLS).toBeCloseTo(wide.h / CENTRE_ROWS, 9);
    expect(wide.y).toBeLessThan(0);
  });

  it('a frame with a centre passes the check of what arrives from the eye, and the centre is handed on', () => {
    const f = frame(grey, 0);
    const r = validateCommand({ type: 'see', frames: [{ dtS: 0.1, ...f, extra: 1 }] });
    expect(r.ok).toBe(true);
    if (!r.ok || r.value.type !== 'see') throw new Error('refused');
    expect(r.value.frames[0]?.centre).toEqual(f.centre);
    expect(Object.keys(r.value.frames[0] as object).sort()).toEqual(['cells', 'centre', 'colour', 'dtS', 'fovea']);
  });

  it('none of its cells reaches a population that existed before, but through silent contacts', () => {
    const brain = new NeuralBrain(7, null);
    const projs = (brain as unknown as { net: { projs: Array<{ key: string; pre: { key: string }; post: { key: string }; w: Float64Array }> } }).net.projs;
    const fromNew = projs.filter((p) => NEW.includes(p.pre.key));
    expect(fromNew.length).toBeGreaterThan(0);
    // Out of the new cells into the old ones: only the recognition memory's contacts onto arousal and
    // the social drive; no wired synapse, and every contact silent at birth.
    const out = fromNew.filter((p) => !NEW.includes(p.post.key));
    expect(out.map((p) => p.key).sort()).toEqual(CONTACTS);
    for (const p of out) expect([p.key, p.key.endsWith('+') ? p.w.length > 0 : p.w.length === 0, Array.from(p.w).every((w) => w === 0)]).toEqual([p.key, true, true]);
  });

  it('what the bird does is the same, spike for spike, whether the eye sends the centre or not', () => {
    const a = holdSilent(new NeuralBrain(11, null));
    const b = holdSilent(new NeuralBrain(11, null));
    const person = (i: number): Scene => withPerson(PEOPLE.a, { ...still, cx: 0.5 + 0.05 * Math.sin(i / 7), yaw: 0.3 * Math.sin(i / 11), blink: i % 30 === 0 ? 1 : 0 }, room());
    const ra = show(a, person, 60, true);
    const rb = show(b, person, 60, false);
    expect(ra.outputs).toEqual(rb.outputs);
    for (const p of POPULATIONS) if (!NEW.includes(p)) expect([p, ra.counts[p]]).toEqual([p, rb.counts[p]]);
    expect(ra.counts.FC as number).toBeGreaterThan(0);
    expect(rb.counts.FC).toBe(0);
  });
});
