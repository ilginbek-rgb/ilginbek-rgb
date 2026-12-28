/**
 * What is in a bowl, as geometry: how far below the rim its surface lies. The drawing and the
 * bird's beak take the same numbers from here, so the beak goes to what is drawn. Pure.
 */
import { P } from '../params';

const EMPTY = P('world.cupSurfaceEmptyFrac');
const RISE = P('world.cupSurfaceRiseFrac');
const HEAP = P('world.foodHeapFrac');
const HEAP_EMPTY = P('world.foodHeapEmptyShare');
const BOTTOM = P('world.cupBottomFrac');
const WALL = P('world.cupWallFrac');
const WALL_MIN = P('world.cupWallMinDip');
const INSET = P('world.cupContentInsetDip');

function unit(x: number): number {
  return !(x > 0) ? 0 : x > 1 ? 1 : x;
}

/**
 * Depth of the level surface in a bowl below its rim: the water, or the bed the food lies on.
 * `height` is the bowl's height, `fill` how full it is (0 empty .. 1 full).
 */
export function cupSurfaceDepth(height: number, fill: number): number {
  return height * (EMPTY - RISE * unit(fill));
}

/**
 * Half the width of what is in a bowl (the water, the bed of food) at `depth` below its rim:
 * the inside of the pressed steel bowl (a flat bottom, a wall rounding up to the rim), less a
 * little. `half` is half the width of the mouth, `height` the bowl's height.
 */
export function cupInnerHalf(half: number, height: number, depth: number): number {
  const t = Math.max(WALL_MIN, WALL * half);
  const c = unit(depth / (height - t));
  const rb = BOTTOM * half - 0.5 * t;
  return Math.max(0, rb + (half - t - rb) * Math.sqrt(1 - c * c) - INSET);
}

/**
 * The steel of a bowl (18 Dec 2026, §170): its wall's thickness, and half the width of its inside
 * at `depth` below the rim (the steel's inner face; what is in it keeps the inset off it). Deeper
 * than `height - wall` is the bottom. The beak's tip may be in the hollow, not in the steel.
 */
export function cupSteel(half: number, height: number, depth: number): { wall: number; inner: number } {
  const t = Math.max(WALL_MIN, WALL * half);
  const c = unit(depth / (height - t));
  const rb = BOTTOM * half - 0.5 * t;
  return { wall: t, inner: Math.max(0, rb + (half - t - rb) * Math.sqrt(1 - c * c)) };
}

/**
 * How far a point in the hollow of a bowl is at least from its steel (DIP; 0 at the steel): `below`
 * the rim, `off` from the middle (22 Dec 2026, §198). The inside is the one cupSteel gives: a flat
 * bottom `height - wall` below the rim, and the wall a quarter ellipse from the bottom's edge up to
 * the rim. The floor is `height - wall - below` away; the wall at least min(a, h) (1 - r) away, where
 * a and h are the ellipse's half axes and r how far out in it the point lies (1 at the wall): the
 * ellipse is a circle stretched no less than min(a, h) in any way. A point beside the bottom is
 * taken at the bottom's edge, nearer the wall than it is. Not in the hollow: 0.
 */
export function cupHollowRoom(half: number, height: number, below: number, off: number): number {
  const t = Math.max(WALL_MIN, WALL * half);
  const floor = height - t;
  if (!(below >= 0 && below < floor)) return 0;
  const rb = BOTTOM * half - 0.5 * t;
  const a = half - t - rb;
  const c = below / floor;
  const x = Math.max(0, Math.abs(off) - rb);
  if (!(a > 0)) return 0;
  const r = Math.sqrt((x / a) * (x / a) + c * c);
  if (!(r < 1)) return 0;
  return Math.min(floor - below, Math.min(a, floor) * (1 - r));
}

/** How high the food stands over its bed at the share `share` of the way from the middle to the edge of the bed (a dome; `heap` in the middle). */
export function foodHeapAt(heap: number, share: number): number {
  const s = unit(share);
  return heap * (1 - s * s);
}

/** How high the food stands over its bed in the middle of the bowl. */
export function foodHeapHeight(height: number, fill: number): number {
  return height * HEAP * (HEAP_EMPTY + (1 - HEAP_EMPTY) * unit(fill));
}
