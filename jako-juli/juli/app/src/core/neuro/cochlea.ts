/**
 * The ear's side of the brain: how sound is handed over. A stretch of sound is described by its
 * level in each frequency band; nothing else about it (no waveform, no words) reaches the bird.
 */
import { P } from '../params';

/** Number of frequency bands, logarithmically spaced between the two edges. */
export const BANDS = P('ear.bands');
export const EAR_LOW_HZ = P('ear.lowHz');
export const EAR_HIGH_HZ = P('ear.highHz');
/** Band level at which the most sensitive nerve fibre starts to fire, dBFS. */
export const AUDIBLE_DB = P('an.thrLowDb');
/** Longest single frame and most frames in one report. */
export const FRAME_MAX_S = 2;
export const FRAMES_MAX = 64;

/** `dtS` seconds of sound with the mean level of each band in dBFS. */
export interface SoundFrame {
  dtS: number;
  bands: number[];
}

/** Lower edge of band `b` in Hz (`b = BANDS` gives the upper edge of the last band). */
export function bandEdgeHz(b: number): number {
  return EAR_LOW_HZ * Math.pow(EAR_HIGH_HZ / EAR_LOW_HZ, b / BANDS);
}

export function validSound(f: unknown): f is SoundFrame {
  if (typeof f !== 'object' || f === null) return false;
  const r = f as { dtS?: unknown; bands?: unknown };
  if (typeof r.dtS !== 'number' || !(r.dtS > 0) || r.dtS > FRAME_MAX_S) return false;
  return Array.isArray(r.bands) && r.bands.length === BANDS && r.bands.every((x) => typeof x === 'number' && Number.isFinite(x) && x <= 20);
}
