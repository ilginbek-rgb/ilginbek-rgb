/**
 * The room a bird's body takes up, as upright rectangles. Bodies and things are solid: nothing
 * solid can be inside these rectangles. Pure; the one rectangle against other birds is also
 * what is published to the neighbouring bird's program.
 *
 * Against another bird the rectangle is wide: it leaves room to turn round and for the wings.
 * Against a thing (a branch, a bowl, the toy) it follows the body as it is drawn: standing,
 * the feet and legs up to the top of the head; flying, the belly under the middle of the body
 * and, less deep, the head and the tail. The wings beat down on either side of a thing that is
 * as narrow as these are.
 */
import { P } from '../params';
import type { BirdKinematics } from '../types';

export interface Box {
  x: number;
  y: number;
  width: number;
  height: number;
}

const HALF = P('world.bodyHalfLen');
const FRONT = P('world.bodyFrontLen');
const UP = P('world.bodyUpLen');
const DOWN = P('world.bodyDownLen');
const FLIGHT_HALF = P('world.bodyFlightHalfLen');
const FLIGHT_UP = P('world.bodyFlightUpLen');
const FLIGHT_DOWN = P('world.bodyFlightDownLen');
const FEET_HALF = P('world.feetHalfLen');
const BELLY_HALF = P('world.bellyHalfLen');
const BELLY_DOWN = P('world.bellyDownLen');
const ENDS_DOWN = P('world.bodyEndsDownLen');
const CENTRE_HEIGHT = P('world.centreHeightLen');

/** A rectangle round a moving point: `half` to either side, `up` above it, `down` below it. */
export interface Reach {
  half: number;
  up: number;
  down: number;
  /** How far above the point the rectangle is hung (the body's middle above the feet of a standing bird). */
  lift: number;
  /**
   * How far the rectangle reaches in front of the point, the way the bird faces (breast, head,
   * beak); `half` is then how far it reaches behind (the tail). Unset: `half` both ways.
   */
  front?: number;
}

/** The hip and the root of the tail of a standing bird, seen from above: round pieces behind the feet, narrower towards the tail, body lengths. */
const HIP_PIECES = 16; // numerical (sayısal): how finely the outline is laid out
const HIP: { back: number; half: number }[] = [];
{
  const at = [
    { back: 0, half: P('world.hipHalfLen') },
    { back: P('world.hipBackLen'), half: P('world.hipBackHalfLen') },
    { back: P('world.hipEndLen'), half: P('world.hipEndHalfLen') },
  ] as const;
  for (let i = 0; i <= HIP_PIECES; i++) {
    const back = (at[2].back * i) / HIP_PIECES;
    const [a, b] = back <= at[1].back ? [at[0], at[1]] : [at[1], at[2]];
    HIP.push({ back, half: a.half + ((b.half - a.half) * (back - a.back)) / (b.back - a.back) });
  }
}
const HIP_DOWN = P('world.hipDownLen');

/**
 * How far the feet of a standing bird have to move along x for its hip to be out of a round bowl
 * (its middle `cx`, half its width `r`, rim at `top`, bottom at `bottom`), DIP: to the side of the bowl
 * the feet are on; 0 when no part of the hip is in it. The bowl stands in the plane of the perch and
 * the body is turned in the floor plan (`heading`, world/bodyYaw.ts), so this is a matter of the floor
 * plan and of the heights. The tail's feathers beyond the hip give way (the drawing lays them on the rim).
 */
export function hipOut(x: number, feetY: number, heading: number, len: number, cx: number, r: number, top: number, bottom: number): number {
  if (top >= feetY + HIP_DOWN * len || bottom <= feetY - CENTRE_HEIGHT * len) return 0;
  const side = x < cx ? -1 : 1;
  const c = Math.cos(heading);
  const s = Math.sin(heading);
  let out = 0;
  for (const p of HIP) {
    const q = (r + p.half * len) ** 2 - (p.back * len * s) ** 2;
    if (q > 0) out = Math.max(out, Math.sqrt(q) - side * (x - p.back * len * c - cx));
  }
  return side * out;
}

/** How far a rectangle reaches to the left and to the right of its point, for a bird facing `facing`. */
export function spanOf(r: Reach, facing: 1 | -1): { left: number; right: number } {
  const front = r.front ?? r.half;
  return facing > 0 ? { left: r.half, right: front } : { left: front, right: r.half };
}

/** The rectangles of a body of length `len` against another bird (`bird`) or against a thing. */
export function reaches(flying: boolean, bird: boolean, len: number): Reach[] {
  const inAir: Reach[] = bird
    ? [{ half: FLIGHT_HALF * len, up: FLIGHT_UP * len, down: FLIGHT_DOWN * len, lift: 0 }]
    : [
        { half: BELLY_HALF * len, up: FLIGHT_UP * len, down: BELLY_DOWN * len, lift: 0 },
        { half: FLIGHT_HALF * len, up: FLIGHT_UP * len, down: ENDS_DOWN * len, lift: 0 },
      ];
  if (flying) return inAir;
  // Against another bird, standing: the breast and the head in front, the tail behind.
  if (bird) return [{ half: HALF * len, front: FRONT * len, up: UP * len, down: DOWN * len, lift: 0 }];
  // Standing among things: the legs, and the body as it will be the moment it takes off.
  const lift = CENTRE_HEIGHT * len;
  return [{ half: FEET_HALF * len, up: UP * len, down: 0, lift: 0 }, ...inAir.map((r) => ({ ...r, lift }))];
}

/**
 * The rectangle around the bird, in the units of `kin.x`/`kin.y` (y downwards). Standing, the
 * anchor is the feet; the rectangle reaches as far as the breast and the head in front, the way
 * the bird faces, and as far as the tail behind (without `facing`: the tail both ways, the room
 * the body needs to turn round). A bird turns only where its tail has that room
 * (`World.canTurn`). Flying, the anchor is the body's centre.
 */
export function bodyBox(kin: Pick<BirdKinematics, 'x' | 'y' | 'mode' | 'lengthDip'> & { facing?: 1 | -1 }, scale = 1): Box {
  const len = kin.lengthDip * scale;
  if (kin.mode === 'flying') {
    return { x: kin.x - FLIGHT_HALF * len, y: kin.y - FLIGHT_UP * len, width: 2 * FLIGHT_HALF * len, height: (FLIGHT_UP + FLIGHT_DOWN) * len };
  }
  const span = kin.facing === undefined ? { left: HALF * len, right: HALF * len } : spanOf({ half: HALF * len, front: FRONT * len, up: 0, down: 0, lift: 0 }, kin.facing);
  return { x: kin.x - span.left, y: kin.y - UP * len, width: span.left + span.right, height: (UP + DOWN) * len };
}

/**
 * How far a flight is lifted above the straight line at fraction `s` of the way, as a share of
 * its bow height. Without `a` and `b` it is the plain bow, highest half-way. With them the
 * bird climbs until `a`, flies level until `b` and comes down from there: the way over
 * another body, no higher than it has to be.
 */
export function bowAt(s: number, a?: number, b?: number): number {
  if (a === undefined || b === undefined) return 4 * s * (1 - s);
  if (s < a) return 1 - ((a - s) / a) ** 2;
  if (s > b) return 1 - ((s - b) / (1 - b)) ** 2;
  return 1;
}

/**
 * The way of a flight between two heights: the plain bow of height `arc`; or, with `a` and
 * `b`, a climb until fraction `a` of the way, level flight until `b` and the descent from
 * there. With `levelY` the level stretch is at that height in the room and the climb and the
 * descent ease in and out; without it the bow is laid over the straight line (flights begun
 * by an older version).
 * With `riseY` the body first goes straight up, to that height in the room, and takes the rest of the
 * way from there (§18b): the first `RISE_PART` of the way's parameter is the rise.
 */
export interface FlightWay {
  arc: number;
  a?: number;
  b?: number;
  levelY?: number;
  riseY?: number;
}

/** The part of the way's parameter that is the straight rise at its start (`FlightWay.riseY`); how the way is written down, not how long the rise takes. */
export const RISE_PART = 1 / 8;

const ease = (t: number): number => t * t * (3 - 2 * t);

/** Height of the body's middle at fraction `s` of a flight from height `y0` to height `y1`. */
export function flightY(y0: number, y1: number, s: number, way: FlightWay): number {
  if (way.riseY !== undefined) {
    if (s <= RISE_PART) return y0 + ((way.riseY - y0) * s) / RISE_PART;
    y0 = way.riseY;
    s = (s - RISE_PART) / (1 - RISE_PART);
  }
  if (way.levelY !== undefined && way.a !== undefined && way.b !== undefined) {
    if (s < way.a) return y0 + (way.levelY - y0) * ease(s / way.a);
    if (s > way.b) return y1 + (way.levelY - y1) * ease((1 - s) / (1 - way.b));
    return way.levelY;
  }
  return y0 + (y1 - y0) * s - way.arc * bowAt(s, way.a, way.b);
}

/** Where the body's middle is across the room at fraction `s` of a flight from `x0` to `x1`. */
export function flightX(x0: number, x1: number, s: number, way: FlightWay): number {
  if (way.riseY === undefined) return x0 + (x1 - x0) * s;
  return s <= RISE_PART ? x0 : x0 + ((x1 - x0) * (s - RISE_PART)) / (1 - RISE_PART);
}

/** True when the two rectangles share any area (touching edges do not count). */
export function boxesOverlap(a: Box, b: Box): boolean {
  return a.x < b.x + b.width && b.x < a.x + a.width && a.y < b.y + b.height && b.y < a.y + a.height;
}
