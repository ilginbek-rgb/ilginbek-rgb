// The core's chain from the feet to the tip of the beak is the drawn skeleton's (18 Dec 2026, §150; §170: the posture of the reach lives in the core).
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Uint16BufferAttribute } from 'three';
import { describe, expect, it } from 'vitest';
import { BEAK_CHAIN, TOE_RADIUS, drive, restPose } from '../../src/core/body/reachPose';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { SkinSource } from '../../src/renderer/rig';
import { DIM } from '../../src/renderer/rig/skeleton';

/** A skin with nothing to draw: attaching it moves the neck and the head to the living model's joints (as reach.test.ts). */
function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  const material = new MeshStandardMaterial();
  const feathers = new MeshStandardMaterial();
  return { geometry, material, feathers, dispose: () => { geometry.dispose(); material.dispose(); feathers.dispose(); } };
}

describe('the beak tip in the core', () => {
  it('has the living model joint for joint (the skin moves the neck and the head)', () => {
    const rig = createPlaceholderRig();
    rig.attachSkin(emptySkin());
    const drawn = (rig as unknown as { beakChain(): typeof BEAK_CHAIN }).beakChain();
    const flat = (c: typeof BEAK_CHAIN): number[] => [...c.hipMid, ...c.centre, ...c.spine, ...c.neck.flat(), ...c.head, ...c.tip, ...(c.eye ?? [])];
    const a = flat(drawn);
    const b = flat(BEAK_CHAIN);
    expect(a.length).toBe(b.length);
    for (let i = 0; i < a.length; i++) expect(a[i]).toBeCloseTo(b[i] as number, 12);
    expect(TOE_RADIUS).toBe(DIM.toeRadius);
    rig.dispose();
  });

  it('lets a reach go as the mass and the neck draw the beak back: no jump, the speed continuous', () => {
    const p = restPose();
    p.k = 1;
    p.y = 1;
    let k = p.k;
    let v = 0;
    for (let i = 0; i < 400; i++) {
      drive(p, 0, 0.001);
      // From rest at k = 1 the share sets off at no speed and gathers it (two lags one after the other).
      if (i === 0) expect(Math.abs(p.kV)).toBeLessThan(0.3);
      expect(Math.abs(p.kV - v)).toBeLessThan(0.3);
      expect(p.k).toBeLessThanOrEqual(k);
      k = p.k;
      v = p.kV;
    }
    expect(p.k).toBeLessThan(0.05);
  });

  it('moves the same over a piece of time cut in pieces of any length', () => {
    const a = restPose();
    const b = restPose();
    a.k = b.k = 0.8;
    a.y = b.y = 0.6;
    drive(a, 0.2, 0.137);
    for (let i = 0; i < 137; i++) drive(b, 0.2, 0.001);
    expect(a.k).toBeCloseTo(b.k, 10);
    expect(a.kV).toBeCloseTo(b.kV, 8);
  });
});
