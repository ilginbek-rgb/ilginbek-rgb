/**
 * What the eye gives the landing circuit (neuro/spot.ts) of each place to stand it is asked about:
 * how much free room to stand is seen round it, how near it is, and whether the way to it is seen
 * open. Optics and the body's own test of a way (transduction, hand-written): which place is taken
 * is the circuit's.
 */
import { P } from '../params';
import type { SpotSense } from '../neuro/spot';
import { flightFrom, walkOpen } from './sight';
import type { Sight, Spot } from './sight';
import type { World } from './world';

const SAMPLE_LEN = P('place.sampleLen');
const GROUND_MARGIN = P('explore.groundMarginFrac');
const ROOM_LEN = P('spot.roomLen');
const NEAR_LEN = P('spot.nearLen');

/**
 * How far apart along a surface the places `lookAround` looks at lie, DIP: the same count of
 * places as there (sight.ts: a branch along its whole length, the floor up to a margin from the
 * walls). 0 for a surface the room does not have.
 */
export function sampleGap(world: World, surfaceId: string): number {
  const f = world.surface(surfaceId);
  if (!f) return 0;
  const along = Math.hypot(f.x1 - f.x0, f.y1 - f.y0) * (f.kind === 'ground' ? 1 - 2 * GROUND_MARGIN : 1);
  return along / Math.max(1, Math.round(along / (SAMPLE_LEN * world.lengthDip)));
}

/**
 * Of each of `places`, as seen from `from` (a body-centre point, by default where the bird is now):
 *
 * - `room`: the free room to stand seen round it. Every place seen free on the same surface
 *   (`sight.spots`, of whatever field) counts by how far it lies from this one, a bell curve
 *   `spot.roomLen` body lengths wide; 1 when the surface is free all the way on both sides. A place
 *   at the end of a branch, or beside a body, has part of that field empty.
 * - `near`: how large it looks, 1 / (1 + distance / `spot.nearLen`), the distance in body lengths.
 * - `open`: 1 when a flight from `from` gets there past everything solid (world.flightClear) or the
 *   bird walks there along the surface it stands on (`walkOpen`), else 0. `open` given: the caller
 *   has asked the room already (true: the way to every one of them is open).
 */
export function spotSenses(world: World, sight: Sight, places: readonly Spot[], open: boolean | null = null, from: { x: number; y: number } = flightFrom(world)): SpotSense[] {
  const len = world.lengthDip;
  const sigma = ROOM_LEN * len;
  const full = sigma * Math.sqrt(2 * Math.PI);
  const here = Number.isFinite(from.x) && Number.isFinite(from.y);
  const seen = new Map<string, { x: number; y: number }[]>();
  for (const s of places) if (!seen.has(s.surfaceId)) seen.set(s.surfaceId, []);
  for (const field of sight.spots) {
    for (const s of field) seen.get(s.surfaceId)?.push(world.point(s.surfaceId, s.u));
  }
  return places.map((s) => {
    const p = world.point(s.surfaceId, s.u);
    let sum = 0;
    for (const q of seen.get(s.surfaceId) ?? []) {
      const d = Math.hypot(q.x - p.x, q.y - p.y) / sigma;
      sum += Math.exp(-0.5 * d * d);
    }
    const room = Math.min(1, (sum * sampleGap(world, s.surfaceId)) / full);
    const far = Math.hypot(p.x - from.x, p.y - from.y) / len;
    const near = here ? 1 / (1 + far / NEAR_LEN) : 0;
    const way = open ?? (here && (world.flightClear(from.x, from.y, { surfaceId: s.surfaceId, u: s.u }) || walkOpen(world, s)));
    return { room, near, open: way ? 1 : 0 };
  });
}
