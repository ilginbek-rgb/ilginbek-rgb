/**
 * What rounding the light to 0.001 (renderer/overlay/eye.ts) does to the bird's retina. Asked in
 * the public diary on 28 December 2026: does the retina still leave out an even dimming when every
 * colour is rounded on its own, and would finer steps keep useful contrast? Made-up colours only;
 * no camera picture. Usage: node scripts/run-ts.mjs scripts/eye-rounding.ts
 */
import { COLOUR_CELLS, EYE_CELLS, FIGURE_COLOUR_KINDS, FigureColourRetina, Retina, retinaCurrent } from '../src/core/neuro/retina';
import { P } from '../src/core/params';

const FLOOR = P('eye.darkFloor');
const THR = P('rg.thr');
const lin = (v: number): number => (v / 255 <= 0.04045 ? v / 255 / 12.92 : Math.pow((v / 255 + 0.055) / 1.055, 2.4));
const rounders: Array<[string, (x: number) => number]> = [
  ['exact', (x) => x],
  ['0.001', (x) => Math.round(1000 * x) / 1000],
  ['0.0001', (x) => Math.round(10000 * x) / 10000],
];

// A small generator of its own: the same numbers every time.
let s = 20261228;
const rnd = (): number => {
  s = (Math.imul(s, 1664525) + 1013904223) >>> 0;
  return s / 4294967296;
};

// 1. The largest error of one square's red against green, over every pair of camera values.
for (const [name, r] of rounders.slice(1)) {
  let worst = 0;
  let at = [0, 0];
  let hidden = 0;
  let pairs = 0;
  for (let a = 0; a < 256; a++) {
    for (let b = 0; b < 256; b++) {
      const exact = Math.log(FLOOR + lin(a)) - Math.log(FLOOR + lin(b));
      const seen = Math.log(FLOOR + r(lin(a))) - Math.log(FLOOR + r(lin(b)));
      if (Math.abs(seen - exact) > worst) {
        worst = Math.abs(seen - exact);
        at = [a, b];
      }
      if (a !== b) pairs += 1;
      if (a !== b && r(lin(a)) === r(lin(b))) hidden += 1;
    }
  }
  console.log(`step ${name}: largest error ${worst.toFixed(4)} ln at sRGB ${at.join('/')} = ${((100 * worst) / THR).toFixed(1)} % of a cell's threshold; ${hidden} of ${pairs} different pairs look alike`);
}

// 2. An even dimming of a made-up view: how many cells answer, with and without rounding.
const LOOKS = 10;
const DT = 0.1;
for (const top of [1, 0.1, 0.02]) {
  for (const to of [0.8, 0.5, 0.1]) {
    const change = [0, 0, 0];
    const coarse = [0, 0, 0];
    const differ = [0, 0, 0];
    let total = 0;
    let coarseTotal = 0;
    for (let scene = 0; scene < 200; scene++) {
      const rgb = Array.from({ length: 3 * COLOUR_CELLS }, () => top * lin(Math.floor(256 * rnd())));
      const cells = Array.from({ length: EYE_CELLS }, () => top * lin(Math.floor(256 * rnd())));
      const eyes = rounders.map(() => ({ figure: new FigureColourRetina(), light: new Retina() }));
      const col = new Float64Array(FIGURE_COLOUR_KINDS * COLOUR_CELLS);
      const ch = rounders.map(() => new Float64Array(COLOUR_CELLS));
      const out = rounders.map(() => new Float64Array(2 * EYE_CELLS));
      for (let look = 0; look <= LOOKS; look++) {
        const k = 1 + ((to - 1) * look) / LOOKS;
        rounders.forEach(([, r], j) => {
          const e = eyes[j]!;
          const v = cells.map((x) => r(k * x));
          e.figure.currents(rgb.map((x) => r(k * x)), v, DT, col, ch[j]!);
          e.light.currents(v, DT, out[j]!);
        });
        for (let j = 0; j < rounders.length; j++) {
          for (let i = 0; i < COLOUR_CELLS; i++) {
            if (ch[j]![i]! > 0) change[j]! += 1;
            if (ch[j]![i]! > 0 !== ch[0]![i]! > 0) differ[j]! += 1;
          }
          for (let i = 0; i < 2 * EYE_CELLS; i++) {
            if (out[j]![i]! > 0) coarse[j]! += 1;
            if (out[j]![i]! > 0 !== out[0]![i]! > 0) differ[j]! += 1;
          }
        }
        total += COLOUR_CELLS;
        coarseTotal += 2 * EYE_CELLS;
      }
    }
    console.log(`brightest square ${top}, light falls to ${100 * to} % in 1 s: change cells answering ${rounders.map(([n], j) => `${n} ${change[j]}`).join(', ')} of ${total}; light cells ${rounders.map(([n], j) => `${n} ${coarse[j]}`).join(', ')} of ${coarseTotal}; answers changed by rounding ${differ[1]} (0.001), ${differ[2]} (0.0001)`);
  }
}

// 3. How far apart two greys have to be, side by side, for a cell to notice at a given light.
for (const level of [0.2, 0.05, 0.02, 0.005, 0.002]) {
  let need = NaN;
  for (let x = level; x < 1; x += level / 1000) {
    if (retinaCurrent(Math.log(FLOOR + x) - Math.log(FLOOR + level)) > 0) {
      need = x / level;
      break;
    }
  }
  console.log(`light ${level}: a square has to get ${need.toFixed(2)} times as bright before its cell answers (with no floor ${Math.exp(THR).toFixed(2)})`);
}
