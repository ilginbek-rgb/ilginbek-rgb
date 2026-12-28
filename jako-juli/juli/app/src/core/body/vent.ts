/**
 * Where the vent (cloaca) of the bird is, from its joints (22 December 2026): the point of the model's skin where
 * body and tail meet on the belly side, carried half by the body and half by the tail, as the drawing has it
 * (renderer/rig `ventPoint`; tests/unit/ventDrop.test.ts holds the two together). Before, a dropping left from a
 * fixed place 0.22 body lengths behind the feet and 0.12 above them, whatever the bird was doing.
 *
 * Pure: no three.js, no DOM. Model geometry, not parameters of the bird: the numbers are the drawn model's own.
 */
import type { BirdMode, PoseChannels } from '../types';
import { CENTRE_OVER_FEET, bodyAngleFromPitch, mapPose, rearedTurn } from './pose';
import { BEAK_CHAIN, TOE_RADIUS } from './reachPose';

type XY = [number, number];

/** The joint of the tail in the body's frame (bird units), and the vent with the tail in line with the body (a little off the midline: the skin's own). */
const TAIL: XY = [-0.1446, 0.0172];
const VENT: XY = [-0.1225, -0.0839];
const VENT_Z = 0.0083;
/** On the floor the drawn tail is held this much higher, rad, and in the air the back is tipped this much to the viewer (renderer/rig). */
const FLOOR_TAIL_LIFT = 0.5;
const AIR_BANK = 0.35;
/** Share of the tail in the skin at the vent: where it passes one half (renderer/rig `ventPoint`). */
const TAIL_SHARE = 0.5;
/** Holding on to an upright pole: the hips stand off it by this share of their height, and this much higher (renderer/rig `placeBody`). */
const CLIMB_OFF = 0.85;
const CLIMB_UP = 0.03;

/** The pose `k` of the way from `a` to `b` (past them for k outside 0..1); the feet's own channels as in `b`. */
export function poseAlong(a: PoseChannels, b: PoseChannels, k: number): PoseChannels {
  const out = { ...b };
  for (const key of Object.keys(b) as (keyof PoseChannels)[]) {
    const x = a[key];
    const y = b[key];
    if (typeof x === 'number' && typeof y === 'number') (out as unknown as Record<string, number>)[key] = x + (y - x) * k;
  }
  return out;
}

/**
 * The vent from the point the bird is at (its feet; its middle in the air), bird units: `x` along the room (+ right),
 * `y` up. `heading`: the body's turn in the floor plan, rad.
 */
export function ventFrom(pose: PoseChannels, mode: BirdMode, facing: 1 | -1, heading: number): { x: number; y: number } {
  const j = mapPose(pose, mode, 1);
  const tail = j.tailPitch - (mode === 'ground' ? FLOOR_TAIL_LIFT : 0);
  const tc = Math.cos(tail);
  const ts = Math.sin(tail);
  const dx = VENT[0] - TAIL[0];
  const dy = VENT[1] - TAIL[1];
  // The skin there goes with the body by one half and with the tail, turned about its joint, by the other.
  const px = (1 - TAIL_SHARE) * VENT[0] + TAIL_SHARE * (TAIL[0] + dx * tc - dy * ts);
  const py = (1 - TAIL_SHARE) * VENT[1] + TAIL_SHARE * (TAIL[1] + dx * ts + dy * tc);
  const flying = mode === 'flying';
  const turn = flying ? rearedTurn(1, bodyAngleFromPitch(pose.bodyPitch)) : 0;
  const alpha = heading + (Math.cos(heading) >= 0 ? turn : -turn);
  const ahead = Math.cos(alpha);
  const bank = flying ? AIR_BANK * ahead : 0;
  const cos = Math.cos(j.bodyAngle);
  const sin = Math.sin(j.bodyAngle);
  /** A point of the body's frame from the point `o` of its midline, turned as the body is: along the room, and up. */
  const from = (o: readonly number[]): XY => {
    const x = px - (o[0] as number);
    const y0 = py - (o[1] as number);
    const y = y0 * Math.cos(bank) - VENT_Z * Math.sin(bank);
    const z = y0 * Math.sin(bank) + VENT_Z * Math.cos(bank);
    return [ahead * (x * cos - y * sin) - Math.sin(alpha) * z, x * sin + y * cos];
  };
  const c = BEAK_CHAIN.centre;
  if (flying) {
    const at = from(c);
    return { x: at[0], y: at[1] };
  }
  const h = BEAK_CHAIN.hipMid;
  const at = from(h);
  if (mode === 'climbing') return { x: -facing * CLIMB_OFF * j.hipHeight + at[0], y: CLIMB_UP + at[1] };
  const hipX = j.forwardShift - CENTRE_OVER_FEET * ((c[0] - h[0]) * cos - (c[1] - h[1]) * sin);
  return { x: ahead * hipX + at[0], y: j.hipHeight + TOE_RADIUS + at[1] };
}
