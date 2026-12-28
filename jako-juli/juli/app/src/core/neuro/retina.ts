/**
 * The eye's side of the brain: how what the camera shows is handed over. The whole view is
 * described by the light level of a few coarse squares. Since 11 December 2026 the middle of it
 * (the fovea, `eye.fovea.span` of the width and height) also arrives finer (`fovea`, light per
 * fine square) and in colour (`colour`, linear red, green and blue per colour square). The
 * fovea is fine enough to show a face as a blurred picture; nothing of it is recorded or saved,
 * only what the brain's synapses learn from it. The camera sees no ultraviolet, which a parrot
 * sees: that channel stays empty.
 *
 * Column 0 is the left edge of the screen the bird lives on and the last column its right edge,
 * as the person in front of the screen sees them (the camera's picture is mirrored for this by
 * the page that owns the camera); row 0 is the top.
 */
import { P } from '../params';
import type { BirdMode } from '../types';
import { bodyTurnRad } from '../world/bodyTurn';

export const EYE_COLS = P('eye.cols');
export const EYE_ROWS = P('eye.rows');
export const EYE_CELLS = EYE_COLS * EYE_ROWS;
export const FOVEA_COLS = P('eye.fovea.cols');
export const FOVEA_ROWS = P('eye.fovea.rows');
export const FOVEA_CELLS = FOVEA_COLS * FOVEA_ROWS;
export const FOVEA_SPAN = P('eye.fovea.span');
const HALF_HFOV_TAN = Math.tan((P('eye.camera.hfovDeg') * Math.PI) / 360);
const HALF_VFOV_TAN = Math.tan((P('eye.camera.vfovDeg') * Math.PI) / 360);
const MIN_DEPTH = P('eye.camera.minDepth');
const LATERAL = (P('eye.lateralDeg') * Math.PI) / 180;

/**
 * Where the fovea lies in the camera's picture: the point of the room the eye on the viewer's side
 * of the drawn head looks at, as the camera sees it. Geometry, no choice: where the head turns is
 * the gaze circuit's (gaze.ts) or the action's, and the eye turns with its head.
 *
 * The beak faces the floor-plan angle alpha = bodyTurn(mode) - facing * headYaw (the inverse of
 * `gazeHead`: 0 ahead in profile, pi/2 at the viewer) pitched by headPitch. A parrot's eyes look out
 * sideways: the eye on the viewer's side looks `eye.lateralDeg` further round toward the viewer,
 * alpha + lateral. On the screen that axis is (facing cos a cos p, sin p up, sin a cos p toward the
 * viewer). The camera in the screen looks the same way the room lies, so the point lies at
 * (x / z, y / z) over the tangent of half the camera's angle. Returned from the middle of the
 * picture, x + toward the right edge of the screen (as the person in front of it sees it), y + up,
 * in halves of the picture: at -1 and 1 the axis meets the picture's edge. The fovea's window
 * (`eye.fovea.span` of the picture) is centred where the axis meets the picture (`foveaWindow`).
 *
 * Not clamped (B1, 22 December 2026; TEST-SONUCLARI §179): an eye that looks where the camera does
 * not see has its window there, partly or wholly outside the picture, and the squares of it outside
 * get no light (`NO_LIGHT`). Before, the window stopped at the picture's edge, and an eye looking at
 * the bird's own feathers saw the edge of the room. An eye turned along the screen or into it (z
 * below `eye.camera.minDepth`) is taken at that depth: its window then lies wholly outside the
 * picture on its side (shown: with z at the floor either |x| is at least 3 or |y| is; the window
 * is wholly outside from 1 + `eye.fovea.span` on).
 *
 * Known approximations: only the eye on the viewer's side looks into the room (the other looks
 * into the screen); the eye does not turn in its socket; near things a parrot fixates with both
 * eyes along the beak are not followed.
 */
export function foveaAim(headYaw: number, headPitch: number, facing: 1 | -1, mode: BirdMode): { x: number; y: number } {
  if (!Number.isFinite(headYaw) || !Number.isFinite(headPitch)) return { x: 0, y: 0 };
  const alpha = bodyTurnRad(mode) - facing * headYaw + LATERAL;
  const c = Math.cos(headPitch);
  const z = Math.max(MIN_DEPTH, Math.sin(alpha) * c);
  return { x: (facing * Math.cos(alpha) * c) / z / HALF_HFOV_TAN, y: Math.sin(headPitch) / z / HALF_VFOV_TAN };
}

/**
 * The fovea's window in the picture for an aim (`foveaAim`): its left and top edge as shares of the
 * picture's width and height (0 the picture's left or top edge; the picture as the camera takes it,
 * unmirrored, so the screen's right is its left), and its size, `FOVEA_SPAN` of each. Geometry, no
 * choice: the window's middle is where the eye's axis meets the picture, 0.5 - aim / 2 of it, so
 * the window moves as far as the axis does (B1b, 22 December 2026; TEST-SONUCLARI §194). Wholly
 * inside for |aim| up to 1 - `FOVEA_SPAN`; with the axis on the picture's edge (|aim| 1) half of it
 * is outside, and from 1 + `FOVEA_SPAN` on all of it. (Until B1b the middle went half as far as
 * the axis, 0.5 - aim / 4: as if the eye turned half as much as the head.)
 */
export function foveaWindow(aim: { x: number; y: number }): { x: number; y: number; span: number } {
  return { x: 0.5 * (1 - aim.x) - FOVEA_SPAN / 2, y: 0.5 * (1 - aim.y) - FOVEA_SPAN / 2, span: FOVEA_SPAN };
}

/**
 * The light of a square of the fovea (or of its centre, or the three colours of a colour square)
 * the camera's picture does not reach (B1): the eye looks there, but the camera does not see it.
 * Such a square gives its cells no current and is left out of every mean taken over the fovea;
 * when the picture reaches it again its retina takes what it shows as it is, as an eye opening
 * does (`Retina.reset`), so coming into the picture is no change.
 */
export const NO_LIGHT = -1;
/** true for a square the picture reaches (a light or colour in 0..1). */
export const lit = (v: number | undefined): boolean => v !== undefined && v >= 0;

/**
 * The centre of the fovea (16 December 2026): the middle `eye.centre.span` of the picture's width
 * around the fovea's middle, finer still (`centre`, light per square, row by row; the squares are
 * square in the camera's picture). Its cells reach no cell that existed before them.
 */
export const CENTRE_COLS = P('eye.centre.cols');
export const CENTRE_ROWS = P('eye.centre.rows');
export const CENTRE_CELLS = CENTRE_COLS * CENTRE_ROWS;
export const CENTRE_SPAN = P('eye.centre.span');

export const COLOUR_COLS = P('eye.colour.cols');
export const COLOUR_ROWS = P('eye.colour.rows');
export const COLOUR_CELLS = COLOUR_COLS * COLOUR_ROWS;
const SUSTAIN = P('fg.sustain');
const CO_GAIN = P('co.gain');
const DARK_FLOOR = P('eye.darkFloor');
const THR = P('rg.thr');
const RANGE = P('rg.range');
const DRIVE_MAX = P('rg.driveMax');
const ADAPT_TAU_MS = P('rg.adaptTauMs');
const FK_DRIVE = P('fk.drive');
const FK_RANGE = P('fk.range');
const POOL_LN = P('fx.poolLn');
const POOL_TAU_MS = P('fx.poolTauMs');
/** The figure's colour cells per colour square: redder, greener, bluer, yellower, lighter, darker. */
export const FIGURE_COLOUR_KINDS = 6;

/** Longest single frame and most frames in one report. */
export const SIGHT_FRAME_MAX_S = 2;
export const SIGHT_FRAMES_MAX = 32;

/**
 * `dtS` seconds of looking, with the mean light level (0 dark .. 1 full) of each square, row by
 * row. `fovea`: the light of every fine square of the middle of the view, row by row; `colour`:
 * linear red, green and blue (0..1) of every colour square of the same middle, three per square.
 * Both may be absent (an eye that sends only the coarse view). `centre`: the light of every square
 * of the centre of the fovea, row by row (absent from an eye that sends no centre).
 */
export interface SightFrame {
  dtS: number;
  cells: number[];
  fovea?: number[];
  colour?: number[];
  centre?: number[];
  /** Where the head pointed the fovea in this view (`foveaAim`: -1..1 while its window lies wholly in the picture; beyond, outside it). Absent from an eye that does not say. */
  aim?: number[];
}

const unitArray = (a: unknown, n: number): boolean => Array.isArray(a) && a.length === n && a.every((x) => typeof x === 'number' && x >= 0 && x <= 1);
/** As `unitArray`, and a square the picture does not reach may be `NO_LIGHT` (B1); a colour square's three are all or none. */
const fineArray = (a: unknown, n: number, per = 1): boolean => {
  if (!Array.isArray(a) || a.length !== n || !a.every((x) => typeof x === 'number' && ((x >= 0 && x <= 1) || x === NO_LIGHT))) return false;
  for (let i = 0; i < n; i += per) for (let k = 1; k < per; k++) if ((a[i] === NO_LIGHT) !== (a[i + k] === NO_LIGHT)) return false;
  return true;
};

export function validSight(f: unknown): f is SightFrame {
  if (typeof f !== 'object' || f === null) return false;
  const r = f as { dtS?: unknown; cells?: unknown; fovea?: unknown; colour?: unknown; centre?: unknown; aim?: unknown };
  if (r.aim !== undefined && !(Array.isArray(r.aim) && r.aim.length === 2 && r.aim.every((x) => typeof x === 'number' && Number.isFinite(x)))) return false;
  if (typeof r.dtS !== 'number' || !(r.dtS > 0) || r.dtS > SIGHT_FRAME_MAX_S) return false;
  if (r.fovea !== undefined && !fineArray(r.fovea, FOVEA_CELLS)) return false;
  if (r.colour !== undefined && !fineArray(r.colour, COLOUR_CELLS * 3, 3)) return false;
  if (r.centre !== undefined && !fineArray(r.centre, CENTRE_CELLS)) return false;
  return unitArray(r.cells, EYE_CELLS);
}

/**
 * Contrast of every square: its light against the mean of the whole view, in natural-log units.
 * The mean is taken out, so the camera changing its exposure, or the room getting evenly
 * brighter, is not seen; the floor keeps the noise of a dark picture from counting as contrast.
 * A square the picture does not reach (`NO_LIGHT`, the fovea's only) is left out of the mean and
 * given 0; with no square reached, all are 0.
 */
export function contrasts(cells: ArrayLike<number>, out: Float64Array): Float64Array {
  const n = out.length;
  let mean = 0;
  let seen = 0;
  for (let i = 0; i < n; i++) {
    const v = cells[i] ?? 0;
    if (v === NO_LIGHT) {
      out[i] = 0;
      continue;
    }
    const l = Math.log(DARK_FLOOR + Math.min(1, Math.max(0, v)));
    out[i] = l;
    mean += l;
    seen += 1;
  }
  if (seen === 0) return out;
  mean /= seen;
  for (let i = 0; i < n; i++) if ((cells[i] ?? 0) !== NO_LIGHT) out[i] = (out[i] as number) - mean;
  return out;
}

/** Current of a retina cell for a change of contrast in its favour: nothing below its threshold. */
export function retinaCurrent(change: number): number {
  const over = change - THR;
  return over <= 0 ? 0 : 1 + DRIVE_MAX * Math.min(1, over / RANGE);
}

/**
 * The retina. Each square of the view adapts to the contrast it shows (within a fraction of a
 * second); what its two cells signal is the difference between what is there now and what the
 * square has adapted to: one cell fires when the square got brighter, the other when it got
 * darker. A view that does not change is, after a moment, silent.
 */
export class Retina {
  private readonly adapted: Float64Array;
  private readonly now: Float64Array;
  private fresh = true;

  /** `squares`: how many parts the view has (the camera's grid by default). */
  constructor(readonly squares: number = EYE_CELLS) {
    this.adapted = new Float64Array(squares);
    this.now = new Float64Array(squares);
  }

  /** The eye was closed: the next view is taken as it is, nothing in it counts as a change. */
  reset(): void {
    this.fresh = true;
  }

  /** The retina has long been looking at `cells`: it is adapted to them, they are no change. */
  adaptTo(cells: ArrayLike<number>): void {
    contrasts(cells, this.adapted);
    this.fresh = false;
  }

  /**
   * Currents of the two cells of every square (brighter, darker) while the view `cells` is
   * shown for `dtS` seconds; written to `out` (two per square), which is returned.
   */
  currents(cells: ArrayLike<number>, dtS: number, out: Float64Array): Float64Array {
    contrasts(cells, this.now);
    if (this.fresh) {
      this.adapted.set(this.now);
      this.fresh = false;
    }
    const follow = 1 - Math.exp((-dtS * 1000) / ADAPT_TAU_MS);
    for (let i = 0; i < this.squares; i++) {
      const d = (this.now[i] as number) - (this.adapted[i] as number);
      out[2 * i] = retinaCurrent(d);
      out[2 * i + 1] = retinaCurrent(-d);
      this.adapted[i] = (this.adapted[i] as number) + d * follow;
    }
    return out;
  }
}

/**
 * The fovea's retina. As the coarse retina, each fine square has a cell that fires when it is
 * brighter and one when it is darker; here what they signal is partly the change against what
 * the square has adapted to (as there) and partly, `fg.sustain`, the square's contrast against
 * the mean of the fovea as it is now: a still face goes on being seen, an even surface is not.
 * The centre of the fovea has a retina of the same kind (`squares`: CENTRE_CELLS).
 *
 * A square the picture does not reach (`NO_LIGHT`, B1) gives its two cells no current, and its
 * adapted level waits; when the picture reaches it again it takes what it shows as it is.
 */
export class FoveaRetina {
  private readonly adapted: Float64Array;
  private readonly now: Float64Array;
  /** 1 for a square the picture did not reach in the last view (B1). */
  private readonly unlit: Uint8Array;
  private fresh = true;

  constructor(readonly squares: number = FOVEA_CELLS) {
    this.adapted = new Float64Array(squares);
    this.now = new Float64Array(squares);
    this.unlit = new Uint8Array(squares);
  }

  reset(): void {
    this.fresh = true;
  }

  /** Currents of the two cells of every fine square (brighter, darker) while `light` is shown for `dtS` seconds, into `out`. */
  currents(light: ArrayLike<number>, dtS: number, out: Float64Array): Float64Array {
    contrasts(light, this.now);
    if (this.fresh) {
      this.adapted.set(this.now);
      this.fresh = false;
      this.unlit.fill(0);
    }
    const follow = 1 - Math.exp((-dtS * 1000) / ADAPT_TAU_MS);
    for (let i = 0; i < this.squares; i++) {
      if (!lit(light[i])) {
        out[2 * i] = 0;
        out[2 * i + 1] = 0;
        this.unlit[i] = 1;
        continue;
      }
      if (this.unlit[i]) {
        this.adapted[i] = this.now[i] as number;
        this.unlit[i] = 0;
      }
      const c = this.now[i] as number;
      const d = c - (this.adapted[i] as number);
      const x = (1 - SUSTAIN) * d + SUSTAIN * c;
      out[2 * i] = retinaCurrent(x);
      out[2 * i + 1] = retinaCurrent(-x);
      this.adapted[i] = (this.adapted[i] as number) + d * follow;
    }
    return out;
  }
}

/**
 * Currents of the colour cells of every colour square, four per square: red against green
 * (redder, greener) and blue against yellow (bluer, yellower). Each is the square's colour
 * against the mean colour of the whole fovea, in natural-log units (so the colour of the light
 * in the room is not seen, only the colours of things against each other), times `co.gain`.
 * Colour cells answer for as long as the colour is there. A colour square the picture does not
 * reach (`NO_LIGHT`, B1) gives its cells no current and is left out of the mean.
 */
export function colourCurrents(rgb: ArrayLike<number>, out: Float64Array): Float64Array {
  const n = COLOUR_CELLS;
  const rg = new Float64Array(n);
  const by = new Float64Array(n);
  let mRg = 0;
  let mBy = 0;
  let seen = 0;
  for (let i = 0; i < n; i++) {
    if (!lit(rgb[3 * i])) continue;
    const r = Math.log(DARK_FLOOR + Math.min(1, Math.max(0, rgb[3 * i] ?? 0)));
    const g = Math.log(DARK_FLOOR + Math.min(1, Math.max(0, rgb[3 * i + 1] ?? 0)));
    const b = Math.log(DARK_FLOOR + Math.min(1, Math.max(0, rgb[3 * i + 2] ?? 0)));
    rg[i] = r - g;
    by[i] = b - (r + g) / 2;
    mRg += rg[i] as number;
    mBy += by[i] as number;
    seen += 1;
  }
  if (seen > 0) {
    mRg /= seen;
    mBy /= seen;
  }
  for (let i = 0; i < n; i++) {
    if (!lit(rgb[3 * i])) {
      out.fill(0, 4 * i, 4 * i + 4);
      continue;
    }
    const x = CO_GAIN * ((rg[i] as number) - mRg);
    const y = CO_GAIN * ((by[i] as number) - mBy);
    out[4 * i] = retinaCurrent(x);
    out[4 * i + 1] = retinaCurrent(-x);
    out[4 * i + 2] = retinaCurrent(y);
    out[4 * i + 3] = retinaCurrent(-y);
  }
  return out;
}

/**
 * The figure's colour retina (slice 5a, 17 December 2026). For every colour square of the fovea it
 * gives two things. (1) Currents of the figure's colour cells, six per square: redder, greener,
 * bluer, yellower (as the colour cells), lighter and darker. Unlike the colour cells they are not
 * measured against the rest of the fovea: hue against the camera's own neutral (red, green and blue
 * equal; log differences, so the light growing or dimming evenly is not seen), lightness against
 * the mean light of the whole view (the coarse squares). The wall behind a face then changes nothing
 * of what they say of the face (measured, the made-up people of the tests in front of two rooms: hue
 * within 0.01, lightness within 0.02). Lightness is luminance with the weights of the page's light
 * (ITU-R BT.709). Each current is `fk.drive` times its log difference over `fk.range`, at most
 * `fk.drive`: below a cell's threshold, so colour alone brings none of them to fire. (2) The
 * current of the square's change cell: it fires while the square's hue or lightness, so measured,
 * moves away from what the square has adapted to (as the retina cells, `rg.adaptTauMs`,
 * `rg.thr`, `rg.range`). The fovea's light cells measure light against the mean of the fovea, so
 * a dark head moving in front of a light wall makes the whole wall seem to change; measured hue and
 * lightness do not (measured, seed 7: the motion cells over the wall at 14 Hz while a dark-haired
 * person sat at the desk, none with a fair-haired one).
 *
 * The change cells' gain (17 December 2026): a retina's ganglion cells become less sensitive when
 * the light around them fluctuates more, within 0.1 s of the change and further over about 10 s
 * (contrast adaptation; Baccus & Meister 2002, Neuron 36:909, salamander and rabbit retina: it
 * arises in bipolar, amacrine and ganglion cells, not in the cones), and in the owl's optic
 * tectum anything outside a cell's field suppresses its answer divisively (global divisive
 * inhibition; Mysore, Asadollahi & Knudsen 2010, J Neurosci 30:1727). Here each change cell's
 * measure of how far its square moved is divided by sqrt(1 + pool / fx.poolLn^2): the pool is
 * the mean square of what all colour squares of the fovea moved, for each measure (red against
 * green, blue against yellow, lightness) on its own, as it is now and as it was over the last
 * moments (it follows a rise at once and falls back with `fx.poolTauMs`, the fast part of the
 * adaptation; the slow part is not modelled). A change of every square alike, as when the
 * camera's white balance or exposure moves, then stays below the cells' threshold however large
 * it is (fx.poolLn is the threshold, rg.thr); a change of a few squares, as a head turning in
 * front of the wall, is passed on, a little weaker the more of the fovea changes with it.
 *
 * A colour square the picture does not reach (`NO_LIGHT`, B1) gives its cells no current, is left
 * out of the pool's mean, and its adapted levels wait; when the picture reaches it again it takes
 * what it shows as it is.
 */
export class FigureColourRetina {
  private readonly adapted = new Float64Array(COLOUR_CELLS * 3);
  private readonly now = new Float64Array(COLOUR_CELLS * 3);
  private readonly moved = new Float64Array(COLOUR_CELLS * 3);
  /** The recent change of the whole fovea, mean square over the colour squares, per measure (ln^2). */
  private readonly pool = new Float64Array(3);
  /** 1 for a colour square the picture did not reach in the last view (B1). */
  private readonly unlit = new Uint8Array(COLOUR_CELLS);
  private fresh = true;

  reset(): void {
    this.fresh = true;
    this.pool.fill(0);
  }

  /** The currents while `rgb` (the colour squares) and `cells` (the coarse view) are shown for `dtS` seconds: colour cells into `colour` (six per square), change cells into `change` (one per square). */
  currents(rgb: ArrayLike<number>, cells: ArrayLike<number>, dtS: number, colour: Float64Array, change: Float64Array): void {
    const lnOf = (x: number | undefined): number => Math.log(DARK_FLOOR + Math.min(1, Math.max(0, x ?? 0)));
    let view = 0;
    for (let i = 0; i < EYE_CELLS; i++) view += lnOf(cells[i]);
    view /= EYE_CELLS;
    const cur = (x: number): number => (x <= 0 ? 0 : FK_DRIVE * Math.min(1, x / FK_RANGE));
    let seen = 0;
    for (let i = 0; i < COLOUR_CELLS; i++) {
      if (!lit(rgb[3 * i])) {
        this.unlit[i] = 1;
        continue;
      }
      seen += 1;
      const r0 = Math.min(1, Math.max(0, rgb[3 * i] ?? 0));
      const g0 = Math.min(1, Math.max(0, rgb[3 * i + 1] ?? 0));
      const b0 = Math.min(1, Math.max(0, rgb[3 * i + 2] ?? 0));
      const r = Math.log(DARK_FLOOR + r0);
      const g = Math.log(DARK_FLOOR + g0);
      const b = Math.log(DARK_FLOOR + b0);
      this.now[3 * i] = r - g;
      this.now[3 * i + 1] = b - (r + g) / 2;
      // The square's own lightness: the change cells follow it, the colour cells take it against the whole view's.
      this.now[3 * i + 2] = Math.log(DARK_FLOOR + 0.2126 * r0 + 0.7152 * g0 + 0.0722 * b0);
      // Back in the picture (B1): what it shows now is taken as it is.
      if (this.unlit[i]) {
        for (let k = 0; k < 3; k++) this.adapted[3 * i + k] = this.now[3 * i + k] as number;
        this.unlit[i] = 0;
      }
    }
    if (this.fresh) {
      this.adapted.set(this.now);
      this.fresh = false;
    }
    const follow = 1 - Math.exp((-dtS * 1000) / ADAPT_TAU_MS);
    // How far every square moved from what it has adapted to, and the fovea's change now (mean square per measure, over the squares the picture reaches).
    const now3 = [0, 0, 0];
    for (let j = 0; j < 3 * COLOUR_CELLS; j++) {
      if (this.unlit[Math.floor(j / 3)]) {
        this.moved[j] = 0;
        continue;
      }
      const d = (this.now[j] as number) - (this.adapted[j] as number);
      this.moved[j] = d;
      now3[j % 3] = (now3[j % 3] as number) + d * d;
    }
    const keep = Math.exp((-dtS * 1000) / POOL_TAU_MS);
    const gain = [0, 0, 0];
    for (let k = 0; k < 3; k++) {
      const e = seen > 0 ? (now3[k] as number) / seen : 0;
      this.pool[k] = Math.max(e, (this.pool[k] as number) * keep + e * (1 - keep));
      gain[k] = 1 / Math.sqrt(1 + (this.pool[k] as number) / (POOL_LN * POOL_LN));
    }
    for (let i = 0; i < COLOUR_CELLS; i++) {
      if (this.unlit[i]) {
        colour.fill(0, FIGURE_COLOUR_KINDS * i, FIGURE_COLOUR_KINDS * (i + 1));
        change[i] = 0;
        continue;
      }
      const rg = this.now[3 * i] as number;
      const by = this.now[3 * i + 1] as number;
      const light = (this.now[3 * i + 2] as number) - view;
      const o = FIGURE_COLOUR_KINDS * i;
      colour[o] = cur(rg);
      colour[o + 1] = cur(-rg);
      colour[o + 2] = cur(by);
      colour[o + 3] = cur(-by);
      colour[o + 4] = cur(light);
      colour[o + 5] = cur(-light);
      let moved = 0;
      for (let k = 0; k < 3; k++) {
        const d = this.moved[3 * i + k] as number;
        moved = Math.max(moved, Math.abs(d) * (gain[k] as number));
        this.adapted[3 * i + k] = (this.adapted[3 * i + k] as number) + d * follow;
      }
      change[i] = retinaCurrent(moved);
    }
  }
}
