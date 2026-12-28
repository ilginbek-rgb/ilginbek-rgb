/**
 * Pure approximation of the area the bird covers, from kinematics alone (no rig, no three.js).
 * Used by the overlay hit test when no posed rig is at hand; the rig's own `hitProxies()` is
 * the precise version.
 */
import type { BirdKinematics } from '../../core/types';
import type { HitCircle } from './types';

/**
 * Height of the body centre above the feet in the relaxed standing pose, as a fraction of
 * `lengthDip`. The core's anchor jumps by this much when `mode` switches to or from 'flying'
 * (feet contact point <-> body centre).
 */
export const STAND_CENTRE_HEIGHT = 0.24;

const clamp01 = (v: number): number => Math.min(1, Math.max(0, v));

/** Offsets below are fractions of the body length, measured on the posed placeholder rig. */
export function approxBirdCircles(kin: BirdKinematics, scale = 1): HitCircle[] {
  const L = kin.lengthDip * scale;
  const f = kin.facing;
  const p = kin.pose;
  const at = (dx: number, dy: number, r: number): HitCircle => ({ x: kin.x + f * dx * L, y: kin.y + dy * L, r: r * L });
  if (kin.mode === 'flying') {
    // Anchor is the body centre. Level in cruise, reared up in take-off and flare.
    const up = clamp01((p.bodyPitch + 0.6) / 1.5);
    const out = [at(0, 0, 0.2), at(0.31 * (1 - up), -0.07 - 0.24 * up, 0.13), at(-0.31 * (1 - up), 0.02 + 0.31 * up, 0.12)];
    if (p.wingSpread > 0.25) out.push(at(0, -p.wingFlap * 0.3 * (1 - up), 0.3));
    return out;
  }
  if (kin.mode === 'climbing') {
    // Clinging beside a vertical pole: the anchor is where the feet hold it.
    return [at(-0.16, -0.11, 0.2), at(-0.12, -0.44, 0.13), at(-0.32, 0.18, 0.12), at(-0.03, 0, 0.1)];
  }
  const crouch = clamp01(p.crouch);
  const lean = clamp01(p.lean);
  const tuck = clamp01(p.headTuck);
  const ground = kin.mode === 'ground';
  const cy = -(ground ? 0.27 : STAND_CENTRE_HEIGHT) + 0.07 * crouch + 0.08 * lean;
  const cx = 0.06 * lean;
  // Head: above the shoulders when upright, forward and down when reaching into a cup, laid on
  // the back when tucked away for sleep.
  const hx = ((ground ? 0.23 : 0.13) + 0.21 * lean) * (1 - tuck);
  const hy = (cy - 0.29 + 0.35 * lean) * (1 - tuck) + (cy - 0.1) * tuck;
  return [at(cx, cy, 0.2), at(hx, hy, 0.13), at(ground ? -0.29 : -0.21, (ground ? -0.13 : -0.03) - 0.23 * lean, 0.12), at(0, -0.05, 0.1)];
}
