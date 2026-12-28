/**
 * The fovea goes where the eye on the viewer's side of the head looks (core/neuro/retina.ts
 * foveaAim): geometry of the drawn head, the camera's angle and the sideways eye.
 */
import { describe, expect, it } from 'vitest';
import { foveaAim } from '../../src/core/neuro/retina';

describe('where the fovea lies in the camera picture', () => {
  it('lies near the middle for a perched bird resting its head (its side eye faces the room)', () => {
    const at = foveaAim(0, 0, 1, 'perched');
    expect(Math.abs(at.x)).toBeLessThan(0.35);
    expect(at.y).toBe(0);
  });

  it('follows the head: round toward the viewer one way, away the other, mirrored for a bird facing left', () => {
    const rest = foveaAim(0, 0, 1, 'perched').x;
    // A bird facing right turns toward the viewer with a negative head yaw (gaze.ts gazePosture).
    expect(foveaAim(-0.3, 0, 1, 'perched').x).toBeLessThan(rest);
    expect(foveaAim(0.3, 0, 1, 'perched').x).toBeGreaterThan(rest);
    // Mirrored: a bird facing left turns toward the viewer with a positive head yaw.
    expect(foveaAim(-0.3, 0, -1, 'perched').x).toBeCloseTo(-foveaAim(0.3, 0, 1, 'perched').x, 9);
    // Turned far away from the viewer: beyond the edge on the side it faces, its window outside the
    // picture (B1, 22 December 2026, TEST-SONUCLARI §179: before, it stopped at the edge).
    expect(foveaAim(1.5, 0, 1, 'perched').x).toBeGreaterThan(3);
    expect(foveaAim(-1.5, 0, -1, 'perched').x).toBeLessThan(-3);
  });

  it('goes up when the head looks up and down when it looks down', () => {
    expect(foveaAim(0, 0.3, 1, 'perched').y).toBeGreaterThan(0);
    expect(foveaAim(0, -0.3, 1, 'perched').y).toBeLessThan(0);
  });

  it('stays in the middle for a head that is not a number', () => {
    expect(foveaAim(Number.NaN, 0, 1, 'perched')).toEqual({ x: 0, y: 0 });
  });
});
