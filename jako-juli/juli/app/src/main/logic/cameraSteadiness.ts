/**
 * How unsteady the camera's picture is from frame to frame, for the log only (17 December
 * 2026). Live, Juli's figure cells fired in a still, lit room far more than the tests' pictures
 * make them (docs/CANLI-TANIMA-IZLEME.md); the tests now put a camera's noise into their
 * pictures (tests/helpers/camera.ts), and these numbers tell how large it is live. Numbers
 * only: the last frame's squares are kept until the next one, nothing of a picture is written.
 *
 * Measured in the units the retina measures in (src/core/neuro/retina.ts): the natural log of
 * a square's light plus `eye.darkFloor`; hue as red against green and blue against yellow, log
 * differences. For every two frames that follow each other:
 * - the coarse view (the whole picture; the camera does not move): the shift of the mean of all
 *   its squares (the camera's exposure, or the room's light, changed) and the sd of the squares
 *   around that shift (noise, compression, or something moving in the room);
 * - the colour squares of the fovea (they move with the head): the same for their light, the
 *   shift of their mean hue (white balance) and the sd of their hue around it, and the share of
 *   squares whose light or hue moved by more than the change cells' threshold (`rg.thr`);
 * - the fovea's fine squares and the squares of its centre (29 December 2026, notebook §333:
 *   the dark floor is to be chosen from the noise of the squares it matters for, and those are
 *   the smallest ones), only over two frames between which the fovea did not move (its aim the
 *   same): the sd of their light around its shift, as above; and, for the dim squares (light
 *   below `DIM` in both frames), the sd of the change of their light itself, linear, with no
 *   floor, and the share of them whose light changed at all. The eye rounds the light it sends
 *   (renderer/overlay/eye.ts, 0.001); a noise smaller than one step shows only in that share
 *   (for a noise of sd s much smaller than the step q, about 1.13 s / q of the squares change).
 *   Squares the picture does not reach (`NO_LIGHT`) are left out.
 * The log line gives the median and the 90th percentile of each over the frames of the line.
 */
import { P } from '../../core/params';
import { lit } from '../../core/neuro/retina';

const FLOOR = P('eye.darkFloor');
const THR = P('rg.thr');
const ln = (x: number | undefined): number => Math.log(FLOOR + Math.min(1, Math.max(0, x ?? 0)));
/** Light below which a fine square counts as dim (linear, 0..1): dusk and a dim lamp, where the floor decides. */
export const DIM = 0.05;
/** Two aims closer than this are the same: the fovea did not move. */
const SAME_AIM = 1e-4;

const NAMES = ['viewShift', 'view', 'lightShift', 'light', 'hueShift', 'hue', 'over'] as const;
type Name = (typeof NAMES)[number];

/** The fine squares' part of a frame: the fovea's fine squares, its centre's squares, where the fovea was aimed. */
export interface FineFrame {
  fovea?: readonly number[];
  centre?: readonly number[];
  aim?: readonly number[];
}

/** One grid of fine squares (the fovea's, or its centre's): the last frame, and the numbers of the still pairs since the last line. */
class FineGrid {
  private last: readonly number[] | null = null;
  private lastAim: readonly number[] | undefined = undefined;
  light: number[] = [];
  dim: number[] = [];
  changed: number[] = [];

  add(now: readonly number[] | undefined, aim: readonly number[] | undefined): void {
    const before = this.last;
    const beforeAim = this.lastAim;
    this.last = now ?? null;
    this.lastAim = aim;
    if (!now || !before || before.length !== now.length || !sameAim(aim, beforeAim)) return;
    const a: number[] = [];
    const b: number[] = [];
    const dimNow: number[] = [];
    const dimBefore: number[] = [];
    let moved = 0;
    for (let i = 0; i < now.length; i++) {
      const x = now[i] as number;
      const y = before[i] as number;
      if (!lit(x) || !lit(y)) continue;
      a.push(ln(x));
      b.push(ln(y));
      if (x < DIM && y < DIM) {
        dimNow.push(x);
        dimBefore.push(y);
        if (x !== y) moved += 1;
      }
    }
    if (a.length === 0) return;
    this.light.push(spread(a, b).sd);
    if (dimNow.length > 0) {
      this.dim.push(spread(dimNow, dimBefore).sd);
      this.changed.push(moved / dimNow.length);
    }
  }

  /** The numbers since the last call, and a fresh start (the last frame is kept). */
  take(): { light: number[]; dim: number[]; changed: number[] } {
    const out = { light: this.light, dim: this.dim, changed: this.changed };
    this.light = [];
    this.dim = [];
    this.changed = [];
    return out;
  }
}

const sameAim = (a: readonly number[] | undefined, b: readonly number[] | undefined): boolean => {
  if (a === undefined || b === undefined) return a === b;
  if (a.length !== b.length) return false;
  for (let i = 0; i < a.length; i++) if (Math.abs((a[i] as number) - (b[i] as number)) > SAME_AIM) return false;
  return true;
};

export class CameraSteadiness {
  private view: Float64Array | null = null;
  private colour: Float64Array | null = null;
  private pairs: Record<Name, number[]> = CameraSteadiness.empty();
  private readonly fineGrid = new FineGrid();
  private readonly centreGrid = new FineGrid();

  private static empty(): Record<Name, number[]> {
    return { viewShift: [], view: [], lightShift: [], light: [], hueShift: [], hue: [], over: [] };
  }

  /**
   * One frame as the eye hands it over: the coarse squares' light, the colour squares' red, green
   * and blue, and the fine squares with the fovea's aim (each when sent).
   */
  add(cells: readonly number[], colour?: readonly number[], fine?: FineFrame): void {
    this.fineGrid.add(fine?.fovea, fine?.aim);
    this.centreGrid.add(fine?.centre, fine?.aim);
    const view = Float64Array.from(cells, (c) => ln(c));
    const last = this.view;
    if (last && last.length === view.length && view.length > 0) {
      const { shift, sd } = spread(view, last);
      this.pairs.viewShift.push(Math.abs(shift));
      this.pairs.view.push(sd);
    }
    this.view = view;
    if (!colour || colour.length < 3) {
      this.colour = null;
      return;
    }
    const n = Math.floor(colour.length / 3);
    const now = new Float64Array(3 * n);
    for (let i = 0; i < n; i++) {
      const r = colour[3 * i] as number;
      const g = colour[3 * i + 1] as number;
      const b = colour[3 * i + 2] as number;
      now[i] = ln(0.2126 * r + 0.7152 * g + 0.0722 * b);
      now[n + i] = ln(r) - ln(g);
      now[2 * n + i] = ln(b) - (ln(r) + ln(g)) / 2;
    }
    const before = this.colour;
    if (before && before.length === now.length) {
      const light = spread(now.subarray(0, n), before.subarray(0, n));
      const rg = spread(now.subarray(n, 2 * n), before.subarray(n, 2 * n));
      const by = spread(now.subarray(2 * n), before.subarray(2 * n));
      this.pairs.lightShift.push(Math.abs(light.shift));
      this.pairs.light.push(light.sd);
      this.pairs.hueShift.push(Math.hypot(rg.shift, by.shift));
      this.pairs.hue.push(Math.sqrt((rg.sd * rg.sd + by.sd * by.sd) / 2));
      let over = 0;
      for (let i = 0; i < n; i++) {
        let moved = 0;
        for (let k = 0; k < 3; k++) moved = Math.max(moved, Math.abs((now[k * n + i] as number) - (before[k * n + i] as number)));
        if (moved > THR) over += 1;
      }
      this.pairs.over.push(over / n);
    }
    this.colour = now;
  }

  /** The numbers since the last call, for the log line, and a fresh start; null when no two frames followed each other. */
  line(): string | null {
    const p = this.pairs;
    this.pairs = CameraSteadiness.empty();
    const fovea = this.fineGrid.take();
    const centre = this.centreGrid.take();
    if (p.viewShift.length === 0) return null;
    const q = (a: number[], d: number): string => (a.length === 0 ? '?' : `${quantile(a, 0.5).toFixed(d)} / ${quantile(a, 0.9).toFixed(d)}`);
    const pc = (a: number[]): string => (a.length === 0 ? '?' : `${Math.round(100 * quantile(a, 0.5))}% / ${Math.round(100 * quantile(a, 0.9))}%`);
    const pc1 = (a: number[]): string => (a.length === 0 ? '?' : `${(100 * quantile(a, 0.5)).toFixed(1)}% / ${(100 * quantile(a, 0.9)).toFixed(1)}%`);
    const grid = (name: string, g: { light: number[]; dim: number[]; changed: number[] }): string =>
      `; ${name}, ${g.light.length} still pairs: light ${q(g.light, 3)}, dim squares (below ${DIM}) linear ${q(g.dim, 4)}, dim squares changed ${pc1(g.changed)}`;
    return (
      `camera: ${p.viewShift.length} frame pairs, frame to frame (median / 90th percentile, ln): view light shift ${q(p.viewShift, 3)}, view squares ${q(p.view, 3)}` +
      `, fovea colour squares: light shift ${q(p.lightShift, 3)}, light ${q(p.light, 3)}, hue shift ${q(p.hueShift, 3)}, hue ${q(p.hue, 3)}, past the change threshold ${pc(p.over)}` +
      grid('fovea fine squares', fovea) +
      grid('centre squares', centre)
    );
  }
}

/** The mean of now - before over the squares, and the sd of the squares' differences around it. */
function spread(now: ArrayLike<number>, before: ArrayLike<number>): { shift: number; sd: number } {
  const n = now.length;
  let mean = 0;
  for (let i = 0; i < n; i++) mean += (now[i] as number) - (before[i] as number);
  mean /= n;
  let v = 0;
  for (let i = 0; i < n; i++) {
    const d = (now[i] as number) - (before[i] as number) - mean;
    v += d * d;
  }
  return { shift: mean, sd: Math.sqrt(v / n) };
}

function quantile(a: readonly number[], q: number): number {
  const s = [...a].sort((x, y) => x - y);
  return s[Math.min(s.length - 1, Math.floor(q * (s.length - 1) + 0.5))] as number;
}
