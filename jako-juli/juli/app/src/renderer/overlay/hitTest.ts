/**
 * Pure hit testing for the click-through overlay. Anything that is not the bird, a cup, a
 * dropping or the toy is empty desktop and must return null, so clicks pass through.
 */
import type { Snapshot } from '../../core/types';
import { approxBirdCircles } from '../rig/proxies';
import type { HitCircle } from '../rig/types';
import { droppingHit, inRect, propRect } from './layout';

export type HitKind = 'bird' | 'foodCup' | 'waterCup' | 'dropping' | 'toy';

export type Hit =
  | { kind: 'bird'; id: string }
  | { kind: 'foodCup' | 'waterCup' | 'toy'; id: string }
  | { kind: 'dropping'; id: number };

export interface HitOptions {
  /** Circles from the posed rig (room DIP). Falls back to an estimate from the kinematics. */
  birdCircles?: HitCircle[];
  /** true when droppings are not drawn: invisible marks must not catch the pointer. */
  droppingsHidden?: boolean;
}

/** Extra reach around the cups and the toy so small targets are easy to hit, DIP. */
const PROP_PAD = 3;

/**
 * @param roomKey room shown by this overlay window
 * @param x pointer in room DIP
 * @param y pointer in room DIP (y down)
 */
export function hitTest(s: Snapshot, roomKey: string, x: number, y: number, opts: HitOptions = {}): Hit | null {
  if (!Number.isFinite(x) || !Number.isFinite(y)) return null;

  if (s.bird.room === roomKey) {
    const circles = opts.birdCircles ?? approxBirdCircles(s.bird, s.appearance.scale);
    for (const c of circles) {
      const dx = x - c.x;
      const dy = y - c.y;
      if (dx * dx + dy * dy <= c.r * c.r) return { kind: 'bird', id: 'bird' };
    }
  }

  if (!opts.droppingsHidden) {
    // Newest first: a fresh dropping lies on top of older ones.
    for (let i = s.droppings.length - 1; i >= 0; i--) {
      const d = s.droppings[i];
      if (d && d.room === roomKey && droppingHit(d, s.bird.lengthDip, x, y)) return { kind: 'dropping', id: d.id };
    }
  }

  for (const kind of ['foodCup', 'waterCup', 'toy'] as const) {
    for (const p of s.props) {
      if (p.kind === kind && p.room === roomKey && inRect(propRect(p), x, y, PROP_PAD)) return { kind, id: p.id };
    }
  }
  return null;
}
