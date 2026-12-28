/**
 * How far the feathers have been pushed out of place (23 Dec 2026), apart from their wear (`care`).
 * Eight parts: breast, wing, back / tail base, flank, each on the left and the right (index
 * tract * 2, + 1 for the right), the same order as in the slice of the parts of the plumage (m9p5);
 * and the tail. Each is 0 (every feather in its place) .. 1.
 *
 * Flapping pushes the wing and flank feathers and the tail out of place (every second of flight);
 * sleeping with the head tucked into the back pushes the back feathers; a wing stretch spreads the
 * feathers of the wing it stretches. A beak stroke puts the part it works on back in place, a rouse
 * (the shake of the whole plumage) every part and the tail, a tail wag the tail. Nothing settles by
 * itself. The cells that feel it are in neuro/rouse.ts. No rate here comes from a measurement.
 */
import { P } from '../params';
import type { PlumageState } from '../types';

export const PLUMAGE_PARTS = 8;
/** Parts flying ruffles: both wings and both flanks. */
const FLIGHT_PARTS = [2, 3, 6, 7] as const;
/** Parts the tucked head lies in: the back on both sides (which side it is turned to the core does not know). */
const TUCK_PARTS = [4, 5] as const;
const FLAP_DISHEVEL = P('plumage.flapDishevelPerS');
const TAIL_FLAP_DISHEVEL = P('plumage.tailFlapDishevelPerS');
const TUCK_DISHEVEL = P('plumage.tuckDishevelPerS');
const STRETCH_DISHEVEL = P('plumage.stretchDishevel');
const STROKE_SETTLE = P('plumage.strokeSettlePerS');
const ROUSE_SETTLE = P('plumage.rouseSettlePerS');
const WAG_SETTLE = P('plumage.wagSettlePerS');

/** Moves `x` towards 1 by the share `f`. */
const towardOne = (x: number, f: number): number => x + (1 - x) * f;

function push(pl: PlumageState, parts: readonly number[], f: number): void {
  const m = pl.dishevel;
  for (const i of parts) m[i] = towardOne(m[i] as number, f);
}

/** The part a beak stroke works on: tract 0..3, side -1 (left) or 1 (right). */
export function partIndex(tract: number, side: number): number {
  return tract * 2 + (side > 0 ? 1 : 0);
}

/** The bird flaps its wings for `dtS` seconds. */
export function flapParts(pl: PlumageState, dtS: number): void {
  if (!(dtS > 0)) return;
  push(pl, FLIGHT_PARTS, 1 - Math.exp(-FLAP_DISHEVEL * dtS));
  pl.tailDishevel = towardOne(pl.tailDishevel, 1 - Math.exp(-TAIL_FLAP_DISHEVEL * dtS));
}

/** The bird sleeps with its head tucked into its back for `dtS` seconds. */
export function tuckParts(pl: PlumageState, dtS: number): void {
  if (!(dtS > 0)) return;
  push(pl, TUCK_PARTS, 1 - Math.exp(-TUCK_DISHEVEL * dtS));
}

/** A wing stretch has been carried through: side -1 the left wing, 1 the right one, 0 both. */
export function stretchParts(pl: PlumageState, side: number): void {
  const wings = side < 0 ? [2] : side > 0 ? [3] : [2, 3];
  push(pl, wings, STRETCH_DISHEVEL);
}

/** The beak works on part `part` for `dtS` seconds: its feathers settle back in place. */
export function preenPart(pl: PlumageState, part: number, dtS: number): void {
  if (!(dtS > 0) || part < 0 || part >= PLUMAGE_PARTS) return;
  pl.dishevel[part] = (pl.dishevel[part] as number) * Math.exp(-STROKE_SETTLE * dtS);
}

/** The bird rouses (shakes its whole plumage out) for `dtS` seconds: every part and the tail settle. */
export function rouseParts(pl: PlumageState, dtS: number): void {
  if (!(dtS > 0)) return;
  const k = Math.exp(-ROUSE_SETTLE * dtS);
  for (let i = 0; i < PLUMAGE_PARTS; i++) pl.dishevel[i] = (pl.dishevel[i] as number) * k;
  pl.tailDishevel *= k;
}

/** The bird wags its tail for `dtS` seconds: the tail feathers settle. */
export function wagTail(pl: PlumageState, dtS: number): void {
  if (!(dtS > 0)) return;
  pl.tailDishevel *= Math.exp(-WAG_SETTLE * dtS);
}

/** How far the body feathers are out of place on the whole (mean of the eight parts). */
export function bodyDishevel(pl: PlumageState): number {
  let sum = 0;
  for (const d of pl.dishevel) sum += d;
  return sum / PLUMAGE_PARTS;
}
