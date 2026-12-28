/**
 * Showing a brain what a camera sees, with the fovea anywhere in the picture, for the tests of
 * slice 5 (recognition of the one in view, not of the room). Everything here reads the brain from
 * outside; nothing changes it but what it is shown.
 *
 * Coordinates as in faces.ts: x, y in 0..1 of the picture, y down. The coarse view is always the
 * whole picture (the camera does not move); the fovea is the square of the picture the eye's sharp
 * middle looks at, its centre the middle of that square.
 */
import { NeuralBrain, POPULATIONS, type BodySignals } from '../../src/core/neuro/circuit';
import { CENTRE_COLS, CENTRE_ROWS, CENTRE_SPAN, COLOUR_COLS, COLOUR_ROWS, EYE_COLS, EYE_ROWS, FOVEA_COLS, FOVEA_ROWS, FOVEA_SPAN, NO_LIGHT, foveaWindow } from '../../src/core/neuro/retina';
import { throughCamera, type CameraNoise } from './camera';
import { room, sample, withPerson, type Person, type Pose, type Scene } from './faces';

/** The fovea's left (and top) edge when the eye looks at the middle of the picture. */
export const MID = (1 - FOVEA_SPAN) / 2;
const CH = (CENTRE_SPAN * (4 / 3) * CENTRE_ROWS) / CENTRE_COLS;
export const AWAKE: BodySignals = { stress: 0, socialNeed: 0.4, asleep: false, vocalising: false, light: 1 };
export const QUIET: readonly number[] = new Array<number>(64).fill(-90);
/** A voice: loud bands in the middle of the hearing (as tests/unit/familiarSight.test.ts). */
export const VOICE: readonly number[] = Array.from({ length: 64 }, (_, b) => (b > 10 && b < 30 ? -30 - (b % 5) : -90));

type Inner = {
  net: {
    count: Int32Array;
    cellCount: Int32Array;
    popSlot(k: string): number;
    range(k: string): { start: number; n: number };
    weights(k: string): Float64Array;
    wiredWeights(k: string): Float64Array;
    senders(k: string): Int32Array;
    projs: Array<{ key: string; w: Float64Array }>;
  };
  change: number;
};
export const inner = (b: NeuralBrain): Inner => b as unknown as Inner;

export interface Run {
  /** Spikes of every population over the run. */
  spikes: Record<string, number>;
  /** Spikes of every large-field cell over the run. */
  lf: Float64Array;
  /** The change transmitter (the recognition memory's learning gate) after every tenth of a second. */
  change: number[];
  /** What the brain asked of the body, every tenth of a second. */
  out: string[];
}

export interface ShowOptions {
  /** The fovea's left edge at frame i (default: looking at the middle). */
  fx?: (i: number) => number;
  /**
   * Instead of `fx`: where the eye looks at frame i, as `foveaAim` gives it (B1, 22 December 2026):
   * the window at `foveaWindow`, also partly or wholly outside the picture; the squares of the fovea,
   * its colour squares and its centre that do not lie wholly inside the picture are `NO_LIGHT`.
   */
  aim?: (i: number) => readonly [number, number];
  /** What is heard at frame i (default: silence). */
  sound?: (i: number) => readonly number[];
  body?: BodySignals;
  /** Dopamine reaching the senses at frame i (a good bite; default none). */
  reward?: (i: number) => number;
  /** The camera's own unsteadiness on every frame (camera.ts; default none, the drawn picture as it is). */
  camera?: CameraNoise;
}

/** Shows `scene(i)` for `n` tenths of a second from frame `from`, as the eye hands it over. */
export function show(brain: NeuralBrain, scene: (i: number) => Scene, n: number, from: number, opt: ShowOptions = {}): Run {
  const net = inner(brain).net;
  const lf = net.range('LF');
  const run: Run = { spikes: {}, lf: new Float64Array(lf.n), change: [], out: [] };
  for (const p of POPULATIONS) run.spikes[p] = 0;
  for (let k = 0; k < n; k++) {
    const i = from + k;
    const s = scene(i);
    const fx = opt.fx ? opt.fx(i) : MID;
    const cam = opt.camera;
    const grid = (x0: number, y0: number, w: number, h: number, cols: number, rows: number, colour: boolean, g: number): number[] => {
      const v = sample(s, x0, y0, w, h, cols, rows, i, 0.01, colour);
      const out = cam ? throughCamera(cam, v, x0, y0, w, h, cols, rows, colour, i, g) : v;
      if (!opt.aim) return out;
      // B1: a square not wholly inside the picture gets no light.
      const per = colour ? 3 : 1;
      const eps = 1e-9;
      for (let r = 0; r < rows; r++) {
        for (let c = 0; c < cols; c++) {
          const a0 = x0 + (w * c) / cols;
          const a1 = x0 + (w * (c + 1)) / cols;
          const b0 = y0 + (h * r) / rows;
          const b1 = y0 + (h * (r + 1)) / rows;
          if (a0 >= -eps && b0 >= -eps && a1 <= 1 + eps && b1 <= 1 + eps) continue;
          for (let k = 0; k < per; k++) out[(r * cols + c) * per + k] = NO_LIGHT;
        }
      }
      return out;
    };
    const look = opt.aim ? opt.aim(i) : null;
    const win = look ? foveaWindow({ x: look[0], y: look[1] }) : { x: fx, y: MID };
    brain.see(
      grid(0, 0, 1, 1, EYE_COLS, EYE_ROWS, false, 0),
      0.1,
      grid(win.x, win.y, FOVEA_SPAN, FOVEA_SPAN, FOVEA_COLS, FOVEA_ROWS, false, 1),
      grid(win.x, win.y, FOVEA_SPAN, FOVEA_SPAN, COLOUR_COLS, COLOUR_ROWS, true, 2),
      grid(win.x + FOVEA_SPAN / 2 - CENTRE_SPAN / 2, win.y + FOVEA_SPAN / 2 - CH / 2, CENTRE_SPAN, CH, CENTRE_COLS, CENTRE_ROWS, false, 3),
      // Where the fovea points, as eye.ts hands it over (aim units; T1, T3a; B1: not clamped).
      look ? [look[0], look[1]] : [Math.max(-1, Math.min(1, 1 - fx / MID)), 0],
    );
    const r = opt.reward ? opt.reward(i) : 0;
    if (r !== 0) brain.reward(r);
    run.out.push(JSON.stringify(brain.listen(opt.sound ? opt.sound(i) : QUIET, 0.1, opt.body ?? AWAKE)));
    for (const p of POPULATIONS) run.spikes[p] = (run.spikes[p] as number) + (net.count[net.popSlot(p)] as number);
    for (let c = 0; c < lf.n; c++) run.lf[c] = (run.lf[c] as number) + (net.cellCount[lf.start + c] as number);
    run.change.push(inner(brain).change);
  }
  return run;
}

/**
 * Gives the test runner a moment: a worker that does not answer its main process for a minute is
 * reported as an error (vitest's "Timeout calling onTaskUpdate"), and a day of training takes longer.
 */
export const breathe = (): Promise<void> => new Promise((resolve) => setTimeout(resolve, 0));

/** `show` in stretches of half a minute with a breath between them: the same frames, the same result. */
export async function showLong(brain: NeuralBrain, scene: (i: number) => Scene, n: number, from: number, opt: ShowOptions = {}): Promise<Run> {
  const all: Run = { spikes: {}, lf: new Float64Array(inner(brain).net.range('LF').n), change: [], out: [] };
  for (const p of POPULATIONS) all.spikes[p] = 0;
  for (let k = 0; k < n; k += 300) {
    const r = show(brain, scene, Math.min(300, n - k), from + k, opt);
    for (const p of POPULATIONS) all.spikes[p] = (all.spikes[p] as number) + (r.spikes[p] as number);
    for (let c = 0; c < all.lf.length; c++) all.lf[c] = (all.lf[c] as number) + (r.lf[c] as number);
    all.change.push(...r.change);
    all.out.push(...r.out);
    await breathe();
  }
  return all;
}

/**
 * How strongly what the large-field cells saw over a run drives the recognition memory through its
 * synapses as they are, against as they were wired (the panel's familiarity, `recognitionGain`,
 * taken over the whole run instead of the last tenth of a second): 1 as innate, above 1 familiar;
 * 1 when the large-field cells did not fire at all.
 */
export function familiarity(brain: NeuralBrain, lf: Float64Array): number {
  const net = inner(brain).net;
  const senders = net.senders('LF>RM');
  const w = net.weights('LF>RM');
  const w0 = net.wiredWeights('LF>RM');
  let now = 0;
  let wired = 0;
  for (let s = 0; s < w.length; s++) {
    const n = lf[senders[s] as number] as number;
    if (n === 0) continue;
    now += n * (w[s] as number);
    wired += n * (w0[s] as number);
  }
  return wired > 0 ? now / wired : 1;
}

/** A person at the desk: wanders between x 0.38 and 0.62, turns, nods, leans in and back, blinks; the light drifts. */
export const deskPose = (i: number, x = 0.5, wander = 0.1): Pose => ({
  cx: x + wander * Math.sin(i / 97) + 0.02 * Math.sin(i / 23),
  cy: 0.5 + 0.03 * Math.sin(i / 31),
  scale: 1 + 0.08 * Math.sin(i / 37),
  yaw: 0.35 * Math.sin(i / 17),
  roll: 0.05 * Math.sin(i / 29),
  blink: i % 37 === 0 ? 1 : 0,
  light: 0.95 + 0.1 * Math.sin(i / 300),
  lightSide: 0,
});

/** Sits for 40 s, away for 10 s (frames counted from a multiple of 500 sit first). */
export const atDesk = (who: Person, behind: () => Scene = room, x = 0.5, wander = 0.1) => (i: number): Scene =>
  i % 500 >= 400 ? behind() : withPerson(who, deskPose(i, x, wander), behind());

/** Views never shown while learning: the light from one side, the head tilted further, nearer or farther, still (as tests/unit/recognition.test.ts). */
export const UNSEEN: readonly Pose[] = [
  { cx: 0.5, cy: 0.5, scale: 1.12, yaw: 0.2, roll: 0.12, blink: 0, light: 1.05, lightSide: 0.6 },
  { cx: 0.47, cy: 0.52, scale: 0.92, yaw: -0.25, roll: -0.1, blink: 0, light: 0.9, lightSide: -0.6 },
  { cx: 0.53, cy: 0.48, scale: 1.05, yaw: 0.05, roll: 0.15, blink: 0, light: 1.1, lightSide: 0.3 },
];

/**
 * How a bird answers one view, on a fresh copy of it (its learned synapses, nothing else), so
 * looking teaches the bird nothing: a second of `empty`, then two seconds of `view` (a face never
 * stands perfectly still: it sways a little). The familiarity over those two seconds, and the
 * spikes of the large-field cells and the recognition memory.
 */
export function answer(brain: NeuralBrain, seed: number, view: Scene, empty: Scene, from: number, fx = MID): { familiar: number; lf: number; rm: number } {
  const copy = new NeuralBrain(seed, brain.exportState());
  show(copy, () => empty, 10, from, { fx: () => fx });
  const r = show(copy, (i) => (x, y) => view(x + 0.004 * Math.sin(i / 3), y), 20, from + 10, { fx: () => fx });
  return { familiar: familiarity(copy, r.lf), lf: r.lf.reduce((s, x) => s + x, 0), rm: r.spikes.RM as number };
}

export const mean = (a: readonly number[]): number => a.reduce((s, x) => s + x, 0) / a.length;
