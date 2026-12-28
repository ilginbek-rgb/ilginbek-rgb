/**
 * What a cheap USB camera adds to every picture of a room, for the tests of the figure cells
 * (17 December 2026). Live, Juli's figure cells fired in a still, lit room several times as
 * often as when a made-up person sits at the desk in the tests (docs/CANLI-TANIMA-IZLEME.md);
 * the tests' pictures had no camera in them. This puts one in: three kinds of unsteadiness,
 * each drawn from a seeded hash (the same every run, no Math.random).
 *
 * 1. Noise of every pixel, independent from pixel to pixel, channel to channel and frame to
 *    frame, in grey levels of the 8-bit picture (`pixelDn`). A square of the eye averages all
 *    pixels it covers (src/renderer/overlay/eye.ts), so its share of it is pixelDn / sqrt(pixels).
 * 2. The compression's blocks. A camera sending MJPEG codes every 8 x 8 pixel block of
 *    luminance and every 16 x 16 block of colour difference (4:2:0) on its own; the mean of a
 *    block (its DC coefficient, 8 x the mean) is rounded to a step of the quantization table
 *    (ITU-T T.81 Annex K: 16 for luminance, 17 for colour difference at quality 50; libjpeg's
 *    jcparam.c). The noise moves a block's mean over the steps from frame to frame: the error
 *    of a block's mean is taken as uniform over one step, sd step / sqrt(12) (`blockDn`,
 *    `chromaDn`), the same for all pixels of the block, new every frame.
 * 3. The camera's exposure and white balance: a gain on the whole picture (`gainLn`), and a gain
 *    on red and one on blue against green (`balanceLn`; a camera balances white by the gains of
 *    red and blue, green's stays), sd of their natural logarithm, new every frame.
 *
 * Applied in the picture's own coding (sRGB grey levels 0..255), at the mean colour of each
 * square: a square's light is turned into grey levels, the noise added, and turned back into
 * linear light (the eye's squares are means of linear light). A grid of light only (the coarse
 * view, the fovea, its centre) is taken as grey: it gets the luminance's share of the noise.
 * The picture is 640 x 480, as the live camera delivers it.
 */

export const CAMERA_W = 640;
export const CAMERA_H = 480;

export interface CameraNoise {
  /** Temporal noise of one pixel, grey levels (sd), every channel. */
  pixelDn: number;
  /** Frame-to-frame error of the mean of an 8 x 8 luminance block, grey levels (sd). */
  blockDn: number;
  /** Same for a 16 x 16 block of colour difference (Cb, Cr). */
  chromaDn: number;
  /** Frame-to-frame sd of the natural log of the camera's gain (exposure). */
  gainLn: number;
  /** Frame-to-frame sd of the natural log of the gains of red and of blue against green (white balance). */
  balanceLn: number;
  /** Seed of the hash. */
  seed: number;
}

/** Rounding of a block's mean at quality 50 (Annex K tables, DC = 8 x mean): one step / sqrt(12). */
const BLOCK_Q50 = 16 / 8 / Math.sqrt(12);
const CHROMA_Q50 = 17 / 8 / Math.sqrt(12);

const toDn = (v: number): number => 255 * (v <= 0.0031308 ? 12.92 * v : 1.055 * Math.pow(v, 1 / 2.4) - 0.055);
const toLinear = (dn: number): number => {
  const c = Math.min(1, Math.max(0, dn / 255));
  return c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4);
};
/** One grey level at mid grey (128 to 129 of the 8-bit picture), in the natural log of linear light: 0.0168. */
export const GREY_STEP = Math.log(toLinear(129) / toLinear(128));

/**
 * Levels of a camera, three steps from a good one in good light to a poor one in a dim room.
 * - Pixel noise: the most a camera may have and still meet Skype's preferred level for 640 x
 *   480 (Skype certification spec, desktop API video 5.0, 2011, 2.3.8-2.3.11: spatial noise
 *   deviation of the grey patches below 1.7 grey levels at 300 lux, below 2.7 at 30 lux); and a
 *   sensor at the limit Windows sets for choosing one (HLK, troubleshooting Device.Streaming:
 *   SNR 10 on a 0.7 density grey patch at 50 lux with no de-noising; a grey patch is to come out
 *   at 128 +/- 40 grey levels, so about 12.8).
 * - Blocks: quality 50; the poor camera quality 25 (libjpeg's scaling: the steps twice as large).
 * - Exposure: one grey level at mid grey, the least a camera can show, at every level. Live,
 *   in quiet 25 s lines of 17 December, at most 3% of the coarse squares changed by more than
 *   0.06 between two frames; with the room's mean light at 0.3 and its lighter squares at 0.5-0.6,
 *   a frame-to-frame sd of the exposure of 0.05 would have changed all the lighter squares
 *   together in some frames of every line. So the camera's exposure was steadier than that.
 * - White balance: no source gives how much a camera's control moves it from frame to frame,
 *   and the coarse squares hardly see it (red and blue carry 29% of the light). One, three and
 *   six grey levels; with six, a still room makes the figure cells fire about as live in a quiet
 *   line (measured, today's code before 17 December's change: FX 19, FD 137, FI 24 Hz; live
 *   FX 25-43, FD 44-141, FI 13-20 Hz; three: FX 2, FD 27, FI 7 Hz). The log's "camera:" numbers (eye line,
 *   from the next package) measure it live; the levels are to be checked against them.
 */
export const CAMERA_LEVELS: Readonly<Record<'bright' | 'dim' | 'poor', CameraNoise>> = {
  bright: { pixelDn: 1.7, blockDn: BLOCK_Q50, chromaDn: CHROMA_Q50, gainLn: GREY_STEP, balanceLn: GREY_STEP, seed: 11 },
  dim: { pixelDn: 2.7, blockDn: BLOCK_Q50, chromaDn: CHROMA_Q50, gainLn: GREY_STEP, balanceLn: 3 * GREY_STEP, seed: 12 },
  poor: { pixelDn: 12.8, blockDn: 2 * BLOCK_Q50, chromaDn: 2 * CHROMA_Q50, gainLn: GREY_STEP, balanceLn: 6 * GREY_STEP, seed: 13 },
};

/** A whole number from the given ones (a hash: the same every run). */
function hash(a: number, b: number, c: number, d: number, e: number): number {
  let h = Math.imul(a ^ 0x9e3779b9, 0x85ebca6b);
  h = Math.imul(h ^ (h >>> 13) ^ b, 0xc2b2ae35);
  h = Math.imul(h ^ (h >>> 16) ^ c, 0x27d4eb2d);
  h = Math.imul(h ^ (h >>> 15) ^ d, 0x165667b1);
  h = Math.imul(h ^ (h >>> 13) ^ e, 0x85ebca6b);
  h ^= h >>> 16;
  return h >>> 0;
}

/** A normal number (mean 0, sd 1) from the hash of the given ones (Box-Muller). */
export function gauss(seed: number, a: number, b: number, c: number, d: number): number {
  const u1 = (hash(seed, a, b, c, d) + 1) / 4294967297;
  const u2 = hash(seed + 7919, a, b, c, d) / 4294967296;
  return Math.sqrt(-2 * Math.log(u1)) * Math.cos(2 * Math.PI * u2);
}

/** Mean over the part (x0..x1, y0..y1, pixels) of a picture of the offsets of its blocks of `size` pixels (channel `ch`, frame `frame`), weighted by how much of each block it covers. */
function blockMean(n: CameraNoise, size: number, ch: number, frame: number, x0: number, y0: number, x1: number, y1: number): number {
  let sum = 0;
  let area = 0;
  for (let by = Math.floor(y0 / size); by * size < y1; by++) {
    const h = Math.min(y1, (by + 1) * size) - Math.max(y0, by * size);
    if (h <= 0) continue;
    for (let bx = Math.floor(x0 / size); bx * size < x1; bx++) {
      const w = Math.min(x1, (bx + 1) * size) - Math.max(x0, bx * size);
      if (w <= 0) continue;
      sum += w * h * gauss(n.seed, 100 + size * 10 + ch, frame, bx, by);
      area += w * h;
    }
  }
  return area > 0 ? sum / area : 0;
}

/**
 * The squares of a grid as the camera delivers them: `values` (as faces.ts `sample` gives them:
 * light per square, or red, green and blue per square when `colour`) of a grid of `cols` x
 * `rows` laid over the part of the picture from (x0, y0) spanning (w, h), all 0..1 of the
 * picture, with the camera's unsteadiness of frame `frame`. `grid` tells the grids of one
 * frame apart (their pixel noise is their own). Rounded to 0.001, as the eye hands them over.
 */
export function throughCamera(n: CameraNoise, values: readonly number[], x0: number, y0: number, w: number, h: number, cols: number, rows: number, colour: boolean, frame: number, grid: number): number[] {
  const gain = Math.exp(n.gainLn * gauss(n.seed, 1, frame, 0, 0));
  const bal = [Math.exp(n.balanceLn * gauss(n.seed, 2, frame, 0, 0)), 1, Math.exp(n.balanceLn * gauss(n.seed, 2, frame, 2, 0))];
  const lumBal = 0.2126 * (bal[0] as number) + 0.7152 * (bal[1] as number) + 0.0722 * (bal[2] as number);
  const sw = (w * CAMERA_W) / cols;
  const sh = (h * CAMERA_H) / rows;
  const perSquare = n.pixelDn / Math.sqrt(Math.max(1, sw * sh));
  const out: number[] = [];
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      const i = r * cols + c;
      const px0 = x0 * CAMERA_W + c * sw;
      const py0 = y0 * CAMERA_H + r * sh;
      const luma = n.blockDn * blockMean(n, 8, 0, frame, px0, py0, px0 + sw, py0 + sh);
      if (!colour) {
        const v = (values[i] as number) * gain * lumBal;
        // The luminance of independent noise in three channels: sd x sqrt(0.2126^2 + 0.7152^2 + 0.0722^2).
        const dn = toDn(Math.min(1, v)) + luma + 0.75 * perSquare * gauss(n.seed, 3, frame, grid, i);
        out.push(Math.round(1000 * toLinear(dn)) / 1000);
        continue;
      }
      const cb = n.chromaDn * blockMean(n, 16, 1, frame, px0, py0, px0 + sw, py0 + sh);
      const cr = n.chromaDn * blockMean(n, 16, 2, frame, px0, py0, px0 + sw, py0 + sh);
      // From YCbCr back to red, green and blue (JFIF): what the colour blocks' error does to each.
      const add = [1.402 * cr, -0.344136 * cb - 0.714136 * cr, 1.772 * cb];
      for (let k = 0; k < 3; k++) {
        const v = (values[3 * i + k] as number) * gain * (bal[k] as number);
        const dn = toDn(Math.min(1, v)) + luma + (add[k] as number) + perSquare * gauss(n.seed, 4 + k, frame, grid, i);
        out.push(Math.round(1000 * toLinear(dn)) / 1000);
      }
    }
  }
  return out;
}
