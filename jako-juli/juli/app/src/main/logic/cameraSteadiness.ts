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
 *   squares whose light or hue moved by more than the change cells' threshold (`rg.thr`).
 * The log line gives the median and the 90th percentile of each over the frames of the line.
 */
import { P } from '../../core/params';

const FLOOR = P('eye.darkFloor');
const THR = P('rg.thr');
const ln = (x: number | undefined): number => Math.log(FLOOR + Math.min(1, Math.max(0, x ?? 0)));

const NAMES = ['viewShift', 'view', 'lightShift', 'light', 'hueShift', 'hue', 'over'] as const;
type Name = (typeof NAMES)[number];

export class CameraSteadiness {
  private view: Float64Array | null = null;
  private colour: Float64Array | null = null;
  private pairs: Record<Name, number[]> = CameraSteadiness.empty();

  private static empty(): Record<Name, number[]> {
    return { viewShift: [], view: [], lightShift: [], light: [], hueShift: [], hue: [], over: [] };
  }

  /** One frame as the eye hands it over: the coarse squares' light, and the colour squares' red, green and blue (when sent). */
  add(cells: readonly number[], colour?: readonly number[]): void {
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
    if (p.viewShift.length === 0) return null;
    const q = (a: number[], d: number): string => (a.length === 0 ? '?' : `${quantile(a, 0.5).toFixed(d)} / ${quantile(a, 0.9).toFixed(d)}`);
    const pc = (a: number[]): string => (a.length === 0 ? '?' : `${Math.round(100 * quantile(a, 0.5))}% / ${Math.round(100 * quantile(a, 0.9))}%`);
    return (
      `camera: ${p.viewShift.length} frame pairs, frame to frame (median / 90th percentile, ln): view light shift ${q(p.viewShift, 3)}, view squares ${q(p.view, 3)}` +
      `, fovea colour squares: light shift ${q(p.lightShift, 3)}, light ${q(p.light, 3)}, hue shift ${q(p.hueShift, 3)}, hue ${q(p.hue, 3)}, past the change threshold ${pc(p.over)}`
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
