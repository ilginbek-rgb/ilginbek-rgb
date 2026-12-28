/**
 * What a bird stands on can move under it (23 December 2026): another program draws its branch elsewhere. The feet
 * hold the wood and go with it at once; the body has mass, and hangs on the feet by the legs. It comes after them at
 * no more than the brake's rate (`move.flightMps` / `flight.brakeS`), and is over them again when it has come to rest
 * there. Until then `BirdPlace.lag` says how far it is from where it stands over its feet, and how fast it goes.
 *
 * The legs are as long as they are: from the hip to the foot at most `hop.legReachLen`, as in a hop. Where the
 * wood is farther from the body than that, or has come above its hips, the feet do not hold it: the bird is in the
 * air with nothing under its feet, as when the branch is gone (behaviour/brain.ts `comeDown`). Nothing here asks
 * anything of the bird or chooses a place.
 *
 * Before, the body was put where the wood was in one step: 38.6 m/s² for a branch 60 DIP higher.
 */
import { P } from '../params';
import type { BirdPlace } from './types';
import type { World } from './world';

const REACH_LEN = P('hop.legReachLen');
const TALL_LEN = P('body.hipHeightTall');
const GROUND_LEN = P('body.groundExtraHeight');
const FOLLOW_MPS2 = P('move.flightMps') / P('flight.brakeS');
/** Closer than this the wood has not moved, and the body is over its feet, DIP. */
const SAME_DIP = 1e-6;

/** Whether the legs reach from the body, `off` DIP from where it stands over feet on this surface, to those feet. */
export function legsSpan(world: World, surfaceId: string, off: { x: number; y: number }): boolean {
  const L = world.lengthDip;
  const mode = world.modeOn(surfaceId);
  // Clinging to an upright wall the hips are beside the feet: what the legs open further, any way.
  if (mode === 'climbing') return Math.hypot(off.x, off.y) <= (REACH_LEN - TALL_LEN) * L;
  const high = (TALL_LEN + (mode === 'ground' ? GROUND_LEN : 0)) * L - off.y;
  return high > 0 && Math.hypot(off.x, high) <= REACH_LEN * L;
}

/**
 * The feet are on `u` of a surface, and the body stays where it is (`lag`). A place that is where the feet are
 * already is stood on as ever. False: the legs do not reach there, and nothing has changed.
 */
export function standOn(world: World, surfaceId: string, u: number): boolean {
  const bird = world.state.bird;
  const p = world.point(surfaceId, u);
  const feetY = bird.mode === 'flying' ? bird.y + world.centreHeight : bird.y;
  if (Math.hypot(p.x - bird.x, p.y - feetY) >= SAME_DIP) {
    const was = bird.lag;
    const off = { x: bird.x + (was?.x ?? 0) - p.x, y: feetY + (was?.y ?? 0) - p.y };
    if (!legsSpan(world, surfaceId, off)) return false;
    bird.lag = { x: off.x, y: off.y, vx: was?.vx ?? 0, vy: was?.vy ?? 0 };
  }
  world.placeBird(surfaceId, u);
  return true;
}

/** The feet let go: the place of the bird is that of its body. Gives the velocity the body has, m/s; null: it was over its feet. */
export function shedLag(bird: BirdPlace): { x: number; y: number } | null {
  const lag = bird.lag;
  if (!lag) return null;
  bird.x += lag.x;
  bird.y += lag.y;
  delete bird.lag;
  return { x: lag.vx, y: lag.vy };
}

/** How long the body takes from rest to come to rest over its feet, s; 0: it is over them. */
export function followS(world: World): number {
  const lag = world.state.bird.lag;
  return lag ? 2 * Math.sqrt(Math.hypot(lag.x, lag.y) / world.dipPerM / FOLLOW_MPS2) : 0;
}

/**
 * `h` seconds of the body coming after its feet, from the speed it has, and to rest over them. A step that would
 * take it further into something solid is not made: it goes on along what it meets, or stays.
 */
export function followFeet(world: World, h: number): void {
  const bird = world.state.bird;
  const lag = bird.lag;
  if (!lag || !(h > 0)) return;
  const dpm = world.dipPerM;
  const d = Math.hypot(lag.x, lag.y) / dpm;
  const most = FOLLOW_MPS2 * h;
  // The fastest from which it still comes to rest over its feet, slowing by `most` in each such step.
  const want = d > 0 ? Math.min(d / h, most * (Math.sqrt(0.25 + (2 * d) / (most * h)) - 0.5)) : 0;
  const k = d > 0 ? want / (d * dpm) : 0;
  let ex = -lag.x * k - lag.vx;
  let ey = -lag.y * k - lag.vy;
  const e = Math.hypot(ex, ey);
  if (e > most) {
    ex *= most / e;
    ey *= most / e;
  }
  const vx = lag.vx + ex;
  const vy = lag.vy + ey;
  const on = bird.mode === 'flying' ? null : bird.surfaceId;
  const at = (x: number, y: number): { x: number; y: number; mode: BirdPlace['mode']; on: string | null } => ({ x: bird.x + x, y: bird.y + y, mode: bird.mode, on });
  const here = at(lag.x, lag.y);
  for (const [ux, uy] of [[vx, vy], [0, vy], [vx, 0], [0, 0]] as const) {
    const x = lag.x + ux * h * dpm;
    const y = lag.y + uy * h * dpm;
    if ((ux !== 0 || uy !== 0) && world.deeper(here, at(x, y))) continue;
    // Over its feet and at rest it is a standing bird again; it gets there with the last of its speed, a step before.
    const there = Math.hypot(x, y) < SAME_DIP;
    if (there && ux === 0 && uy === 0) delete bird.lag;
    else bird.lag = { x: there ? 0 : x, y: there ? 0 : y, vx: ux, vy: uy };
    return;
  }
}
