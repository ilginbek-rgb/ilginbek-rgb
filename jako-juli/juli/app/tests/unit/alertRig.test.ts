/**
 * The alert pose on the drawn bird (src/core/behaviour/quiet.ts, src/renderer/rig).
 *
 * A bird that stops to listen raises its head and tilts it so that one eye faces the room: the
 * eye that looks out to the side `alertSide` of the screen is the raised one (amendment A9 of the
 * gaze design). That side comes from the camera's gaze cells or, without a camera, from one look
 * of the gaze circuit; the pose only rolls and pitches the head.
 *
 * Measured here on the drawn bird, perched, with the model's skin and without, for both facings
 * and both sides: the core's own alert pose is posed and both eyes are found on the screen. The
 * body of a perched bird is turned towards the viewer whichever way it faces, so the eye that
 * looks out to the right of the screen is the bird's own left eye in both facings, and a
 * positive roll raises the left eye: the roll needs no facing term. The design guessed
 * `ALERT_TILT * alertSide * facing`; measured on 10 Dec 2026, that raised the other eye of a bird
 * facing left (by 7.7 DIP of a 205 DIP bird, as much as the right eye is raised now).
 * Not yet filmed on the real desktop.
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Uint16BufferAttribute, Vector3 } from 'three';
import { afterAll, describe, expect, it } from 'vitest';
import { perchIdle } from '../../src/core/behaviour/quiet';
import type { Ctx } from '../../src/core/behaviour/types';
import type { BirdKinematics, PoseChannels, Snapshot } from '../../src/core/types';
import { basePose, neutralPose } from '../../src/core/world/pose';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { DIM } from '../../src/renderer/rig/skeleton';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };
const L = 205;
const X = 600;
/** The raised eye must sit at least this much higher on the screen than the other one, body lengths (measured: 0.038 with the skin, 0.043 without). */
const RAISED = 0.01;
/** Mirror images agree to this, body lengths. */
const SAME = 1e-6;
/** Where the iris sits in the frame of its eye bone (renderer/rig/skeleton.ts). */
const IRIS = new Vector3(0, 0, 0.07);

function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  const material = new MeshStandardMaterial();
  const feathers = new MeshStandardMaterial();
  return { geometry, material, feathers, dispose: () => undefined } as SkinSource;
}

/** The pose the core writes for a perched bird in the alert phase, fully aroused, looking to `side`. */
function alertPose(facing: 1 | -1, side: 1 | -1): PoseChannels {
  const p = neutralPose();
  basePose(p, 'perched');
  const c = {
    st: { cur: { id: 'perchIdle', phase: 'alert', flag: 2, a: 0, b: 0, c: 0, t: 0.5, dur: 1 }, arousal: 1, alertSide: side, traits: {} },
    world: { state: { bird: { facing, mode: 'perched' } } },
  } as unknown as Ctx;
  perchIdle.pose(c, p);
  return p;
}

function posed(p: PoseChannels, facing: 1 | -1, skinned: boolean): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  if (skinned) rig.attachSkin(emptySkin());
  rig.setPerchRadius(9);
  const k: BirdKinematics = { room: 'a', x: X, y: 400, facing, mode: 'perched', surfaceId: 'perch', lengthDip: L, pose: p };
  rig.update(k, APPEARANCE, 0);
  rig.object3d.updateWorldMatrix(true, true);
  return rig;
}

function at(rig: PlaceholderBirdRig, bone: string, local = new Vector3()): Vector3 {
  const b = rig.bone(bone);
  if (!b) throw new Error(`missing bone ${bone}`);
  return local.clone().applyMatrix4(b.matrixWorld);
}

/** Both irises on the screen (x right, y up; the world frame of the drawing). */
const eyes = (rig: PlaceholderBirdRig): { l: Vector3; r: Vector3 } => ({ l: at(rig, 'eyeL', IRIS), r: at(rig, 'eyeR', IRIS) });

describe('the alert pose on the drawn bird', () => {
  for (const skinned of [true, false]) {
    const what = skinned ? 'with the model' : 'code-built';
    it(`raises the eye that looks out to the side it turned to, both facings, both sides (${what})`, () => {
      const rows: string[] = [];
      for (const facing of [1, -1] as const) {
        for (const side of [1, -1] as const) {
          const pose = alertPose(facing, side);
          // The pose only rolls and pitches the head.
          expect(pose.headYaw).toBe(0);
          expect(Math.abs(pose.headRoll)).toBeGreaterThan(0.1);
          const rig = posed(pose, facing, skinned);
          const { l, r } = eyes(rig);
          const mid = l.clone().add(r).multiplyScalar(0.5);
          // The eye that looks out to screen side `side` sits on that side of the head.
          const outward = Math.sign(l.x - mid.x) === side ? l : r;
          const other = outward === l ? r : l;
          expect(Math.sign(outward.x - mid.x)).toBe(side);
          const raised = (outward.y - other.y) / L;
          rows.push(`facing ${facing} side ${side}: headRoll ${pose.headRoll.toFixed(2)}, ${outward === l ? 'left' : 'right'} eye looks out that way, raised by ${raised.toFixed(4)} L`);
          expect(raised).toBeGreaterThan(RAISED);
          rig.dispose();
        }
      }
      measured.push(`alert pose (${what}): ${rows.join('; ')}`);
    });

    it(`is the mirror image for a bird facing the other way and looking to the other side (${what})`, () => {
      for (const side of [1, -1] as const) {
        const a = posed(alertPose(1, side), 1, skinned);
        const b = posed(alertPose(-1, -side as 1 | -1), -1, skinned);
        const mirror = (v: Vector3): Vector3 => new Vector3(2 * X - v.x, v.y, v.z);
        const ea = eyes(a);
        const eb = eyes(b);
        // Mirrored, the bird's own left eye is the other bird's right one.
        expect(mirror(ea.l).distanceTo(eb.r) / L).toBeLessThan(SAME);
        expect(mirror(ea.r).distanceTo(eb.l) / L).toBeLessThan(SAME);
        expect(mirror(at(a, 'head')).distanceTo(at(b, 'head')) / L).toBeLessThan(SAME);
        expect(mirror(at(a, 'head', DIM.beakTip.clone())).distanceTo(at(b, 'head', DIM.beakTip.clone())) / L).toBeLessThan(SAME);
        a.dispose();
        b.dispose();
      }
    });
  }
});
