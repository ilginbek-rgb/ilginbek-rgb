/** Small pure helpers shared by the bio modules. */
import { P } from '../params';
import type { BioState, SimState } from '../types';

export type SimOptions = SimState['options'];

export const MS_PER_DAY = 86_400_000;
export const S_PER_DAY = 86_400;
const MS_PER_HOUR = 3_600_000;
const MS_PER_MIN = 60_000;
const HOURS_PER_DAY = 24;
const S_PER_MIN = 60;

const RAMP_H = P('sleep.rampMin') / S_PER_MIN;

export function clamp(x: number, lo: number, hi: number): number {
  return x < lo ? lo : x > hi ? hi : x;
}

export function clamp01(x: number): number {
  return x < 0 ? 0 : x > 1 ? 1 : x;
}

/** Exact first-order fraction transferred in `dtS` for a time constant `tauS`: 1 - exp(-dt/tau). */
export function fracTau(dtS: number, tauS: number): number {
  return 1 - Math.exp(-dtS / tauS);
}

/** Exact first-order fraction transferred in `dtS` for a half-life in minutes, sped up by `mult`. */
export function fracHalfLife(dtS: number, halfLifeMin: number, mult = 1): number {
  return 1 - Math.exp((-Math.LN2 * dtS * mult) / (halfLifeMin * S_PER_MIN));
}

function mod(x: number, m: number): number {
  return ((x % m) + m) % m;
}

/** Local time of the bird's day in ms since its (circadian) epoch. */
export function localMs(simTimeMs: number, options: SimOptions): number {
  return simTimeMs + options.circadianOffsetMs + options.tzOffsetMin * MS_PER_MIN;
}

/** Local hour of the sim day, 0..24. */
export function hourOfDay(simTimeMs: number, options: SimOptions): number {
  return mod(localMs(simTimeMs, options), MS_PER_DAY) / MS_PER_HOUR;
}

/** Index of the local sim day (changes at local midnight). */
export function localDayIndex(simTimeMs: number, options: SimOptions): number {
  return Math.floor(localMs(simTimeMs, options) / MS_PER_DAY);
}

/** Length of the dark period, h. */
function nightLengthH(options: SimOptions): number {
  return mod(options.lightsOnHour - options.lightsOffHour, HOURS_PER_DAY);
}

/**
 * Darkness 0 (day) .. 1 (night). Dusk ramps up during `sleep.rampMin` after lights-off;
 * dawn ramps down during the same span before lights-on.
 */
export function darknessAt(hour: number, options: SimOptions): number {
  const night = nightLengthH(options);
  const sinceOff = mod(hour - options.lightsOffHour, HOURS_PER_DAY);
  if (sinceOff >= night) return 0;
  return clamp01(Math.min(sinceOff / RAMP_H, (night - sinceOff) / RAMP_H));
}

/** Middle of the light period, local hour. */
export function midLightHour(options: SimOptions): number {
  const dayLen = HOURS_PER_DAY - nightLengthH(options);
  return mod(options.lightsOnHour + dayLen / 2, HOURS_PER_DAY);
}

/** Signed circular distance between two clock hours, in (-12, 12]. */
export function hourDistance(a: number, b: number): number {
  const d = mod(a - b, HOURS_PER_DAY);
  return d > HOURS_PER_DAY / 2 ? d - HOURS_PER_DAY : d;
}

export function ageDaysAt(bio: BioState, simTimeMs: number): number {
  return (simTimeMs - bio.hatchSimMs) / MS_PER_DAY;
}
