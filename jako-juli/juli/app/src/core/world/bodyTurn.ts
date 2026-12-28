/**
 * How far the bird's body is turned from profile towards the viewer in each of its modes, rad
 * (0: in profile, pi/2: facing the viewer). A bird sits across its perch, so it is seen
 * three-quarter on; it walks near profile; flying it stays turned nearly as far as it sat (both
 * wings then show their spread and their stroke); busy at a bowl on the end of its perch it is
 * turned to the bowl, which lies in the plane of the perch, as the beak that goes into it must.
 *
 * One set of numbers for every user, so that they cannot drift apart:
 *  - the drawing turns the body this far (renderer/rig/pose.ts, headingTarget);
 *  - the gaze map (neuro/gaze.ts) is wired for the perched turn, so that each head posture is
 *    excited from the directions on the screen where the drawn head of a perched bird faces
 *    (registered in neuro/gazeParams.ts as `gaze.bodyTurnRad`, status V);
 *  - the motor side of a look (neuro/gaze.ts, gazeHead) turns the head against the turn of the
 *    mode the bird is in, so that the drawn head faces the floor-plan angle the map chose in
 *    every mode (registered as `gaze.bodyTurn.ground`, `.flying`, `.climbing`).
 *
 * This module imports nothing at run time (the mode is only a type): the renderer reads it
 * without pulling in the parameter registry, and the registry can read it without an import cycle.
 */
import type { BirdMode } from '../types';

export const PERCHED_BODY_TURN_RAD = 0.65;
export const FLYING_BODY_TURN_RAD = 0.6;
export const GROUND_BODY_TURN_RAD = 0.3;
export const CLIMBING_BODY_TURN_RAD = 0.12;
/** A perched bird busy at a bowl on the end of its perch. */
export const REACH_BODY_TURN_RAD = 0.12;

/** The body turn of a bird in `mode`; `reaching`: a perched bird turned to the bowl it eats or drinks from. */
export function bodyTurnRad(mode: BirdMode, reaching = false): number {
  if (reaching) return REACH_BODY_TURN_RAD;
  return mode === 'perched' ? PERCHED_BODY_TURN_RAD : mode === 'flying' ? FLYING_BODY_TURN_RAD : mode === 'ground' ? GROUND_BODY_TURN_RAD : CLIMBING_BODY_TURN_RAD;
}
