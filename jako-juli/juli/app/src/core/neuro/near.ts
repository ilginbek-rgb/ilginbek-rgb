/**
 * What the eye sees of the bird's own surroundings on the screen (the desktop around it), as
 * against the room beyond the screen that the camera shows (retina.ts).
 *
 * The eye looks out from the head in every direction of the screen's plane. The plane round the
 * eye is cut into `NEAR_DIRS` equal slices; the light of a slice is how much of it a thing takes
 * up (1: nothing there). A thing of a given size takes up more of the view the nearer it is to
 * the eye, so one that comes closer grows in the view as it would for a real eye.
 *
 * The things seen here are the pointer and, since 16 December 2026, what another program draws
 * next to the bird: the other bird's outline and its bowls (the boxes the world is told of). Nothing
 * in this file decides what the bird does about them: the light of the slices is all that reaches
 * the brain (circuit.ts, RN and TN).
 */
import { P } from '../params';
import type { BirdKinematics } from '../types';

export const NEAR_DIRS = P('near.dirs');
const SLICE = (2 * Math.PI) / NEAR_DIRS;
const EYE_FORWARD = P('near.eyeForwardLen');
const EYE_UP = P('near.eyeUpLen');
const EYE_FORWARD_FLY = P('near.eyeForwardFlyLen');
const EYE_UP_FLY = P('near.eyeUpFlyLen');
const POINTER_CONTRAST = P('near.pointerContrast');
const FRAME_MS = P('near.frameMs');
/** Points of the way within one view whose light is averaged (the blur of a moving thing). */
const BLUR_SAMPLES = 6;

/** Where the eye is in the room (DIP): ahead of and above the core's anchor (feet; body centre in flight). */
export function nearEye(bird: Pick<BirdKinematics, 'x' | 'y' | 'facing' | 'mode'>, lengthDip: number): { x: number; y: number } {
  const flying = bird.mode === 'flying';
  const forward = (flying ? EYE_FORWARD_FLY : EYE_FORWARD) * lengthDip;
  const up = (flying ? EYE_UP_FLY : EYE_UP) * lengthDip;
  return { x: bird.x + bird.facing * forward, y: bird.y - up };
}

/** A view with nothing in it. */
export function nearEmpty(): number[] {
  return new Array<number>(NEAR_DIRS).fill(1);
}

/** Length of the overlap of the angle intervals [a0, a1] and [b0, b1] (rad, a0 <= a1, b0 <= b1). */
function overlap(a0: number, a1: number, b0: number, b1: number): number {
  return Math.max(0, Math.min(a1, b1) - Math.max(a0, b0));
}

/**
 * The light of every slice (row of `NEAR_DIRS`, 0 dark .. 1 nothing there) with the pointer, a
 * round thing of radius `radius`, at (`dx`, `dy`) from the eye (DIP, screen axes). Slice 0 begins
 * at the direction of the screen's +x axis and the slices go round with the angle of (dx, dy).
 */
export function nearView(dx: number, dy: number, radius: number): number[] {
  const out = nearEmpty();
  const d = Math.hypot(dx, dy);
  if (!(radius > 0) || !Number.isFinite(d)) return out;
  // Half the angle it takes up; on the eye itself, half of everything.
  const half = d <= radius ? Math.PI / 2 : Math.asin(radius / d);
  let centre = Math.atan2(dy, dx);
  if (centre < 0) centre += 2 * Math.PI;
  const a0 = centre - half;
  const a1 = centre + half;
  for (let k = 0; k < NEAR_DIRS; k++) {
    const s0 = k * SLICE;
    const s1 = s0 + SLICE;
    // The interval may run over 0 / 2π: try it where it lies and one turn either way.
    const covered = overlap(a0, a1, s0, s1) + overlap(a0 - 2 * Math.PI, a1 - 2 * Math.PI, s0, s1) + overlap(a0 + 2 * Math.PI, a1 + 2 * Math.PI, s0, s1);
    out[k] = 1 - POINTER_CONTRAST * Math.min(1, covered / SLICE);
  }
  return out;
}

/**
 * The slice (0 .. `NEAR_DIRS` - 1) in which the direction (`dx`, `dy`) from the eye lies (DIP,
 * screen axes), laid out as in `nearView`: slice k spans the angles k..k+1 slices from the
 * screen's +x axis, going round with the angle of (dx, dy). -1 where there is no direction (the
 * eye itself, or not a number).
 */
export function nearSlice(dx: number, dy: number): number {
  if (!Number.isFinite(dx) || !Number.isFinite(dy) || (dx === 0 && dy === 0)) return -1;
  let angle = Math.atan2(dy, dx);
  if (angle < 0) angle += 2 * Math.PI;
  const k = Math.floor(angle / SLICE);
  // Just short of a full turn can round up to it: that is where slice 0 begins.
  return k >= NEAR_DIRS ? k - NEAR_DIRS : k;
}

/**
 * The views the eye gets while the pointer goes from `from` to `to` (DIP from the eye) in `durS`
 * seconds: one per `near.frameMs`, each the light the eye gathered over that time. A thing that
 * moves fast is a blur over the directions it crossed, as it is for a real eye. With `durS` 0 the
 * pointer is simply at `to` (it appeared there).
 */
export function nearWay(from: { x: number; y: number }, to: { x: number; y: number }, durS: number, radius: number): { cells: number[]; dtS: number }[] {
  if (!(durS > 0)) return [{ cells: nearView(to.x, to.y, radius), dtS: FRAME_MS / 1000 }];
  const n = Math.max(1, Math.round((durS * 1000) / FRAME_MS));
  const out: { cells: number[]; dtS: number }[] = [];
  for (let k = 0; k < n; k++) {
    const cells = new Array<number>(NEAR_DIRS).fill(0);
    for (let i = 0; i < BLUR_SAMPLES; i++) {
      const t = (k + (i + 0.5) / BLUR_SAMPLES) / n;
      const view = nearView(from.x + (to.x - from.x) * t, from.y + (to.y - from.y) * t, radius);
      for (let c = 0; c < NEAR_DIRS; c++) cells[c] = (cells[c] as number) + (view[c] as number) / BLUR_SAMPLES;
    }
    out.push({ cells, dtS: durS / n });
  }
  return out;
}

/** A box seen from the eye (DIP, screen axes, relative to the eye): its corners. */
export interface NearBox {
  x: number;
  y: number;
  width: number;
  height: number;
}

/**
 * The light of every slice with a box at (`b.x`, `b.y`) .. (+width, +height) from the eye (DIP,
 * screen axes) that takes `contrast` of the light where it is: the angle it takes up is the
 * span of the directions to its corners as seen from the eye (all round when the eye is inside
 * it). Optics, like `nearView`: a box nearer the eye takes up more of the view.
 */
export function nearBoxView(b: NearBox, contrast: number): number[] {
  const out = nearEmpty();
  if (!(b.width > 0) || !(b.height > 0) || !(contrast > 0)) return out;
  if (![b.x, b.y, b.width, b.height].every(Number.isFinite)) return out;
  const inside = b.x <= 0 && b.x + b.width >= 0 && b.y <= 0 && b.y + b.height >= 0;
  let a0: number;
  let a1: number;
  if (inside) {
    a0 = 0;
    a1 = 2 * Math.PI;
  } else {
    // The corners' directions, each taken within half a turn of the direction to the middle.
    const mid = Math.atan2(b.y + b.height / 2, b.x + b.width / 2);
    a0 = Infinity;
    a1 = -Infinity;
    for (const [cx, cy] of [[b.x, b.y], [b.x + b.width, b.y], [b.x, b.y + b.height], [b.x + b.width, b.y + b.height]] as const) {
      let a = Math.atan2(cy, cx) - mid;
      while (a > Math.PI) a -= 2 * Math.PI;
      while (a < -Math.PI) a += 2 * Math.PI;
      a0 = Math.min(a0, mid + a);
      a1 = Math.max(a1, mid + a);
    }
    while (a0 < 0) {
      a0 += 2 * Math.PI;
      a1 += 2 * Math.PI;
    }
  }
  const k = Math.min(1, contrast);
  for (let s = 0; s < NEAR_DIRS; s++) {
    const s0 = s * SLICE;
    const s1 = s0 + SLICE;
    const covered = overlap(a0, a1, s0, s1) + overlap(a0 - 2 * Math.PI, a1 - 2 * Math.PI, s0, s1) + overlap(a0 + 2 * Math.PI, a1 + 2 * Math.PI, s0, s1);
    out[s] = 1 - k * Math.min(1, covered / SLICE);
  }
  return out;
}

/** Two views of the same eye laid over each other: each thing takes its share of the light that the others leave. */
export function nearOver(a: readonly number[], b: readonly number[]): number[] {
  const out = new Array<number>(NEAR_DIRS);
  for (let s = 0; s < NEAR_DIRS; s++) out[s] = (a[s] ?? 1) * (b[s] ?? 1);
  return out;
}

/**
 * The views the eye gets while the things round it (boxes, DIP from the eye) go from where they
 * were (`from`) to where they are (`to`) in `durS` seconds, laid over `rest` (what else is in the
 * view): one view per `near.frameMs`, each the light gathered over that time, as in `nearWay`.
 * Boxes are matched by their index; a box with no partner in `from` appears where it is.
 */
export function nearBoxesWay(from: readonly (NearBox & { contrast: number })[], to: readonly (NearBox & { contrast: number })[], durS: number, rest: readonly number[]): { cells: number[]; dtS: number }[] {
  const at = (t: number): number[] => {
    let view = rest.slice(0, NEAR_DIRS);
    to.forEach((b, i) => {
      const a = from[i] ?? b;
      const box = { x: a.x + (b.x - a.x) * t, y: a.y + (b.y - a.y) * t, width: a.width + (b.width - a.width) * t, height: a.height + (b.height - a.height) * t };
      view = nearOver(view, nearBoxView(box, b.contrast));
    });
    return view;
  };
  if (!(durS > 0)) return [{ cells: at(1), dtS: FRAME_MS / 1000 }];
  const n = Math.max(1, Math.round((durS * 1000) / FRAME_MS));
  const out: { cells: number[]; dtS: number }[] = [];
  for (let k = 0; k < n; k++) {
    const cells = new Array<number>(NEAR_DIRS).fill(0);
    for (let i = 0; i < BLUR_SAMPLES; i++) {
      const view = at((k + (i + 0.5) / BLUR_SAMPLES) / n);
      for (let c = 0; c < NEAR_DIRS; c++) cells[c] = (cells[c] as number) + (view[c] as number) / BLUR_SAMPLES;
    }
    out.push({ cells, dtS: durS / n });
  }
  return out;
}
