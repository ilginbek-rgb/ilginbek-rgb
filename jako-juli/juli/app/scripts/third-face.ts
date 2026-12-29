/**
 * Does a third face change how far apart two others lie in the bird's recognition memory? Asked in the
 * public thread on 29 December 2026: with learning paused, does a partly masked third pattern change the
 * separation of two synthetic ones? A brain sees two drawn faces in turn for four minutes and learns.
 * Then copies of it look at the first and at the second, and the cells of the recognition memory (RM)
 * that fire are compared: as it stands, after the masked third face with learning paused, and after the
 * same third face with learning on. Drawn faces only (tests/helpers/faces.ts); no camera picture.
 * Usage: node scripts/run-ts.mjs scripts/third-face.ts
 */
import { NeuralBrain, type NeuroState } from '../src/core/neuro/circuit';
import { CENTRE_COLS, CENTRE_ROWS, CENTRE_SPAN, COLOUR_COLS, COLOUR_ROWS, EYE_COLS, EYE_ROWS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN } from '../src/core/neuro/retina';
import { PEOPLE, room, sample, withPerson, type Scene } from '../tests/helpers/faces';

type Net = { learning: boolean; cellCount: Int32Array; range(k: string): { start: number; n: number } };
const netOf = (b: NeuralBrain): Net => (b as unknown as { net: Net }).net;
const o = (1 - FOVEA_SPAN) / 2;
const ch = (CENTRE_SPAN * (4 / 3) * CENTRE_ROWS) / CENTRE_COLS;
const SILENT = new Array<number>(64).fill(-90);
const pose = (i: number) => ({ cx: 0.5 + 0.05 * Math.sin(i / 7), cy: 0.5, scale: 1, yaw: 0.3 * Math.sin(i / 11), roll: 0, blink: i % 30 === 0 ? 1 : 0, light: 1, lightSide: 0 });
const face = (who: 'a' | 'b' | 'c', shift: number) => (i: number): Scene => withPerson(PEOPLE[who], pose(i + shift), room());
/** The third face with its lower half behind something grey. */
const masked = (i: number): Scene => { const f = face('c', 90)(i); return (x, y) => (y > 0.5 && x > 0.3 && x < 0.7 ? [0.45, 0.45, 0.45] : f(x, y)); };
const ROOM = (): Scene => room();

/** Shows `scene` for `n` tenths of a second; how often each cell of RM fired. */
function show(brain: NeuralBrain, scene: (i: number) => Scene, n: number, from: number): number[] {
  const net = netOf(brain);
  const rm = net.range('RM');
  const count = new Array<number>(rm.n).fill(0);
  for (let k = 0; k < n; k++) {
    const i = from + k;
    const s = scene(i);
    brain.see(
      sample(s, 0, 0, 1, 1, EYE_COLS, EYE_ROWS, i, 0.01, false),
      0.1,
      sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, FOVEA_COLS, FOVEA_ROWS, i, 0.01, false),
      sample(s, o, o, FOVEA_SPAN, FOVEA_SPAN, COLOUR_COLS, COLOUR_ROWS, i, 0.01, true),
      sample(s, 0.5 - CENTRE_SPAN / 2, 0.5 - ch / 2, CENTRE_SPAN, ch, CENTRE_COLS, CENTRE_ROWS, i, 0.01, false),
    );
    brain.listen(SILENT, 0.1, { stress: 0.05, socialNeed: 0.4, asleep: false, vocalising: false, light: 1 });
    for (let c = 0; c < rm.n; c++) count[c] = (count[c] as number) + (net.cellCount[rm.start + c] as number);
  }
  return count;
}

/** 0: the same cells in the same proportions; 1: no cell in common. */
function apart(p: readonly number[], q: readonly number[]): number {
  let pq = 0;
  let pp = 0;
  let qq = 0;
  p.forEach((v, i) => {
    pq += v * (q[i] as number);
    pp += v * v;
    qq += (q[i] as number) * (q[i] as number);
  });
  return pp === 0 || qq === 0 ? NaN : 1 - pq / Math.sqrt(pp * qq);
}
const mean = (v: readonly number[]): number => v.reduce((x, y) => x + y, 0) / v.length;
const three = (v: readonly number[]): string => `${mean(v).toFixed(3)} (${Math.min(...v).toFixed(3)} to ${Math.max(...v).toFixed(3)})`;

const SEEDS = [7, 8, 9];
const LOOKS = [0, 1, 2];
const between: Record<string, (b: NeuralBrain, from: number) => void> = {
  'nothing but the room between': (b, from) => { netOf(b).learning = false; show(b, ROOM, 100, from); },
  'masked third face, learning paused': (b, from) => { netOf(b).learning = false; show(b, masked, 100, from); },
  'masked third face, learning on': (b, from) => { show(b, masked, 100, from); netOf(b).learning = false; },
};
const ab: Record<string, number[]> = {};
const aa: Record<string, number[]> = {};
const moved: Record<string, number[]> = {};
for (const seed of SEEDS) {
  const brain = new NeuralBrain(seed, null);
  let f = 0;
  for (let m = 0; m < 4; m++) {
    show(brain, face('a', 0), 250, f);
    show(brain, ROOM, 50, f + 250);
    show(brain, face('b', 50), 250, f + 300);
    show(brain, ROOM, 50, f + 550);
    f += 600;
  }
  const saved = JSON.stringify(brain.exportState());
  for (const look of LOOKS) {
    const from = f + 1000 * look;
    const seen: Record<string, number[]> = {};
    for (const [name, what] of Object.entries(between)) {
      const copy = new NeuralBrain(seed, JSON.parse(saved) as NeuroState);
      what(copy, from);
      show(copy, ROOM, 30, from + 100);
      const a = show(copy, face('a', 0), 30, from + 130);
      show(copy, ROOM, 30, from + 160);
      const b = show(copy, face('b', 50), 30, from + 190);
      show(copy, ROOM, 30, from + 220);
      const again = show(copy, face('a', 0), 30, from + 250);
      (ab[name] ??= []).push(apart(a, b));
      (aa[name] ??= []).push(apart(a, again));
      seen[name] = a;
      (moved[name] ??= []).push(apart(seen['nothing but the room between'] as number[], a));
    }
  }
}
console.log(`${SEEDS.length} brains, ${LOOKS.length} looks each; 0 = the same memory cells, 1 = none in common; mean (smallest to largest)`);
for (const name of Object.keys(between)) console.log(`${name}: first against second face ${three(ab[name] as number[])}; first face against itself 12 s later ${three(aa[name] as number[])}; first face against the same look without a third ${three(moved[name] as number[])}`);
