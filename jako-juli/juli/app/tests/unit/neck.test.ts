/**
 * The neck under the model's skin: a look to the side is a turn of the head (about the vertical),
 * not the head laid on its side. Before 10 Dec 2026 each neck joint turned about its own dorsal
 * axis, which in an upright neck points backwards: a look of 0.52 rad to the side dropped one eye
 * far below the other, and the user asked whether the neck was built right.
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Quaternion, Uint16BufferAttribute, Vector3 } from 'three';
import type { Bone } from 'three';
import { describe, expect, it } from 'vitest';
import type { BirdKinematics, PoseChannels, Snapshot } from '../../src/core/types';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { DIM } from '../../src/renderer/rig/skeleton';

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };
const L = 205;
/** A tilt of 0.3 rad must show: one eye this far above the other, body lengths (measured: 0.0066). */
const TILT_SEEN = 0.004;
/** Fastest a neck joint may turn, as a multiple of the head's own turn. */
const FASTEST = 1;

function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  const material = new MeshStandardMaterial();
  const feathers = new MeshStandardMaterial();
  return { geometry, material, feathers, dispose: () => undefined } as SkinSource;
}

function kin(p: Partial<PoseChannels>, facing: 1 | -1 = 1): BirdKinematics {
  const pose: PoseChannels = {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...p,
  };
  return { room: 'a', x: 600, y: 400, facing, mode: 'perched', surfaceId: 'perch', lengthDip: L, pose };
}

/** The bird as the desktop draws it (with the model's skin), settled in one pose. */
function posed(p: Partial<PoseChannels>, facing: 1 | -1 = 1, skinned = true): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  if (skinned) rig.attachSkin(emptySkin());
  rig.setPerchRadius(9);
  rig.update(kin(p, facing), APPEARANCE, 0);
  rig.object3d.updateWorldMatrix(true, true);
  return rig;
}

function at(rig: PlaceholderBirdRig, bone: string, local = new Vector3()): Vector3 {
  const b = rig.bone(bone);
  if (!b) throw new Error(`missing bone ${bone}`);
  return local.clone().applyMatrix4(b.matrixWorld);
}

/** How far the right eye stands above the left one, in body lengths. */
const eyeTilt = (rig: PlaceholderBirdRig): number => (at(rig, 'eyeR').y - at(rig, 'eyeL').y) / L;
/** Where the beak points: heading on the floor plan and elevation, rad. */
function beak(rig: PlaceholderBirdRig): { heading: number; up: number } {
  const d = at(rig, 'head', DIM.beakTip.clone()).sub(at(rig, 'head')).normalize();
  return { heading: Math.atan2(-d.z, d.x), up: Math.asin(d.y) };
}

describe('the neck under the skin', () => {
  it('turns the head for a look to the side and keeps the eyes level', () => {
    for (const facing of [1, -1] as const) {
      const rest = posed({}, facing);
      for (const yaw of [-0.8, -0.52, 0.52, 0.8]) {
        const look = posed({ headYaw: yaw }, facing);
        const turned = Math.atan2(Math.sin(beak(look).heading - beak(rest).heading), Math.cos(beak(look).heading - beak(rest).heading));
        // Measured: the turn asked for to three decimals, eyes level, beak not dipped. Before:
        // a look of 0.52 rad turned the beak by 0.18 rad and dipped it by 0.058 rad; one of
        // 0.8 rad turned it by 0.27 rad and dipped it by 0.135 rad.
        expect(Math.abs(turned - yaw)).toBeLessThan(0.05);
        expect(Math.abs(eyeTilt(look) - eyeTilt(rest))).toBeLessThan(0.002);
        expect(Math.abs(beak(look).up - beak(rest).up)).toBeLessThan(0.03);
      }
    }
  });

  it('keeps the head level and the beak where it was asked in a look, however far and with a nod', () => {
    // Before 10 Dec 2026 the head's own share of a look turned inside its nod, and a look of more
    // than 0.9 rad was partly bent like a reach: with no tilt asked, a nod of 0.7 rad with a look
    // of 1.2 rad dropped one eye 18° below the other; a look of 1.8 rad (at the pointer behind the
    // bird) laid the head 20° on its side and dipped the beak by 22°. Measured now: 0.0° and 0.0°.
    for (const facing of [1, -1] as const) {
      for (const nod of [-0.7, -0.4, 0, 0.3]) {
        const ahead = posed({ headPitch: nod }, facing);
        for (const yaw of [-1.8, -1.2, 0.6, 1.2, 1.8]) {
          const look = posed({ headYaw: yaw, headPitch: nod }, facing);
          expect(Math.abs(eyeTilt(look) - eyeTilt(ahead))).toBeLessThan(0.001);
          expect(Math.abs(beak(look).up - beak(ahead).up)).toBeLessThan(0.02);
        }
      }
    }
  });

  it('shares a tilt of the head with the upper neck', () => {
    const rest = posed({});
    const tilted = posed({ headRoll: 0.3 });
    const turn = (name: string): number => (rest.bone(name) as Bone).quaternion.angleTo((tilted.bone(name) as Bone).quaternion);
    expect(Math.abs(eyeTilt(tilted) - eyeTilt(rest))).toBeGreaterThan(TILT_SEEN);
    expect(turn('neck1')).toBeLessThan(1e-6);
    expect(turn('neck2')).toBeGreaterThan(0.03);
    expect(turn('neck3')).toBeGreaterThan(0.05);
    expect(turn('head')).toBeGreaterThan(turn('neck3'));
    // To the other side it is the mirror image.
    expect(eyeTilt(posed({ headRoll: -0.3 })) - eyeTilt(rest)).toBeCloseTo(-(eyeTilt(tilted) - eyeTilt(rest)), 6);
  });

  it('goes from a look to a reach for its own back without any joint running ahead of the head', () => {
    // From looking about (the neck twists) to preening the back (the neck bends round the
    // shoulder) nothing switches over: through the whole range, in steps of 0.05 rad of the
    // head's turn, no joint of the neck turns by more than `FASTEST` times the step (measured:
    // 0.79; 0.94 since 10 Dec 2026, when the reach is told by `headReach` and grows with the turn;
    // with a hand-over squeezed into 0.45 rad a joint turned 0.30 rad in one drawn frame).
    const names = ['neck1', 'neck2', 'neck3', 'head'];
    for (const side of [1, -1]) {
      let last: Quaternion[] | null = null;
      let worst = 0;
      for (let yaw = 0; yaw <= 2.4 + 1e-9; yaw += 0.05) {
        // As the preening program asks it: turn, nod and reach grow together.
        const rig = posed({ headYaw: side * yaw, headPitch: -0.2 * (yaw / 2.4), headReach: yaw / 2.4 });
        const now = names.map((n) => (rig.bone(n) as Bone).quaternion.clone());
        if (last) for (let i = 0; i < names.length; i++) worst = Math.max(worst, (last[i] as Quaternion).angleTo(now[i] as Quaternion) / 0.05);
        last = now;
        rig.dispose();
      }
      expect(worst).toBeLessThan(FASTEST);
    }
  });
});
