/**
 * The tail is solid like the rest of the body. On 11 Dec 2026 the user saw the bird standing at
 * the end of its perch with its back to the water bowl, the tail going through the bowl ("kuyruk
 * su tasinin icine giriyor"). A tail that comes against a thing now rests on it: it is pushed up
 * until it is clear (`restTail`). This decides nothing; it is the body meeting a solid thing.
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Uint16BufferAttribute, Vector3 } from 'three';
import { describe, expect, it } from 'vitest';
import type { BirdKinematics, PoseChannels, Snapshot } from '../../src/core/types';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { MODEL } from '../../src/renderer/rig/modelSkin';
import type { RestBox } from '../../src/renderer/rig/types';

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 1, moulting: false, plumageCare: 1, scale: 1 };
const L = 205;
const FEET = { x: 600, y: 400 };

function emptySkin(): SkinSource {
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([0, 0, 0, 0.1, 0, 0, 0, 0.1, 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(new Array(12).fill(0), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0], 4));
  return { geometry, material: new MeshStandardMaterial(), feathers: new MeshStandardMaterial(), dispose: () => undefined } as SkinSource;
}

function kin(facing: 1 | -1, p: Partial<PoseChannels> = {}): BirdKinematics {
  const pose: PoseChannels = {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...p,
  };
  return { room: 'a', x: FEET.x, y: FEET.y, facing, mode: 'perched', surfaceId: 'perch', lengthDip: L, pose };
}

/** The bird as the desktop draws it (with the model's skin), settled where it stands. */
function settled(facing: 1 | -1, skinned: boolean, p: Partial<PoseChannels> = {}): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  if (skinned) rig.attachSkin(emptySkin());
  rig.setPerchRadius(9);
  for (let i = 0; i < 120; i++) rig.update(kin(facing, p), APPEARANCE, i === 0 ? 0 : 1 / 60);
  return rig;
}

/** Points along the tail from a third of its length to its tip, room DIP (y down). */
function tail(rig: PlaceholderBirdRig): Array<{ x: number; y: number }> {
  rig.object3d.updateWorldMatrix(true, true);
  const base = rig.bone('tailBase');
  if (!base) throw new Error('no tail bone');
  const tip = (rig as unknown as { tailTipLocal: Vector3 }).tailTipLocal;
  const out: Array<{ x: number; y: number }> = [];
  for (let k = 0.3; k <= 1.0001; k += 0.05) {
    const p = tip.clone().multiplyScalar(k).applyMatrix4(base.matrixWorld);
    out.push({ x: p.x, y: -p.y });
  }
  return out;
}

const inside = (pts: Array<{ x: number; y: number }>, b: RestBox): number =>
  pts.filter((p) => p.x > b.x && p.x < b.x + b.width && p.y > b.y && p.y < b.y + b.height).length;

/**
 * A bowl as the layout hangs it at the end of the perch, behind a bird that stands at its eating
 * place (0.8 L from the middle; the bowl's rim begins 1.02 L out): rim 0.043 L above the perch,
 * 0.3 L wide, 0.12 L deep. `gap`: from the feet to the near side of the rim, body lengths.
 */
function bowlBehind(facing: 1 | -1, gap: number): RestBox {
  const near = FEET.x - facing * gap * L;
  const width = 0.3 * L;
  return { x: facing > 0 ? near - width : near, y: FEET.y - 0.043 * L, width, height: 0.12 * L };
}

describe('the tail rests on a bowl instead of going through it', () => {
  for (const skinned of [true, false]) {
    for (const facing of [1, -1] as const) {
      const who = `${skinned ? 'model' : 'stand-in'}, facing ${facing > 0 ? 'right' : 'left'}`;

      it(`${who}: the bowl is in the tail's way without it, and clear of it with it`, () => {
        const bowl = bowlBehind(facing, 0.22);
        const rig = settled(facing, skinned);
        const before = inside(tail(rig), bowl);
        rig.restTail(([bowl]), 1 / 60);
        const after = inside(tail(rig), bowl);
        console.log(`[tailRest] ${who}: tail points in the bowl ${before} -> ${after}, pushed up ${rig.tailRestLift.toFixed(3)} rad`);
        // The case the user saw must be one the test makes: without the rest the tail is in it.
        expect(before).toBeGreaterThan(0);
        expect(after).toBe(0);
        expect(rig.tailRestLift).toBeGreaterThan(0);
        expect(rig.tailRestLift).toBeLessThanOrEqual(1.1 + 1e-9);
      });

      it(`${who}: nothing in the way, nothing changes; the tail sinks back once the bowl is gone`, () => {
        const rig = settled(facing, skinned);
        const free = tail(rig);
        rig.restTail([], 1 / 60);
        expect(rig.tailRestLift).toBe(0);
        expect(tail(rig)).toEqual(free);
        // A bowl on the side the bird faces is not in the tail's way.
        rig.restTail([bowlBehind(-facing as 1 | -1, 0.22)], 1 / 60);
        expect(rig.tailRestLift).toBe(0);

        rig.restTail([bowlBehind(facing, 0.22)], 1 / 60);
        const pushed = rig.tailRestLift;
        expect(pushed).toBeGreaterThan(0);
        // Gone: no jump down within a frame, settled within a second.
        rig.update(kin(facing), APPEARANCE, 1 / 60);
        rig.restTail([], 1 / 60);
        expect(rig.tailRestLift).toBeGreaterThan(0.8 * pushed);
        for (let i = 0; i < 60; i++) {
          rig.update(kin(facing), APPEARANCE, 1 / 60);
          rig.restTail([], 1 / 60);
        }
        expect(rig.tailRestLift).toBeLessThan(0.02);
      });
    }
  }

  it('in the air the tail is not held up by a bowl', () => {
    const rig = settled(1, true);
    const flying: BirdKinematics = { ...kin(1), mode: 'flying', surfaceId: null };
    for (let i = 0; i < 30; i++) {
      rig.update(flying, APPEARANCE, 1 / 60);
      rig.restTail([bowlBehind(1, 0.22)], 1 / 60);
    }
    expect(rig.tailRestLift).toBeLessThan(0.02);
  });
});

/**
 * At the bowl (videos of greys, 18 Dec 2026: the tail -24..0 deg against the horizon, never above
 * it, while the body lies -24..+4 deg). What lies there are the feathers that show: the model's
 * hang below the tail's root bone, and stood 24 deg (28..38 while it dipped) below the horizon
 * while the bone lay level. Level is held to 10 deg, the error of reading an angle off a video.
 */
describe('the tail of a bird bent over a bowl', () => {
  const deg = 180 / Math.PI;
  /** The red feathers that show, against the horizon, deg (+ above it). */
  function feathers(rig: PlaceholderBirdRig): number {
    rig.object3d.updateWorldMatrix(true, true);
    const base = rig.bone('tailBase');
    if (!base) throw new Error('no tail bone');
    const own = rig as unknown as { tailTipLocal: Vector3; tailHang: number };
    const tip = own.tailTipLocal.clone();
    const mid = tip.clone().add(new Vector3(Math.cos(own.tailHang), Math.sin(own.tailHang), 0).multiplyScalar(0.1));
    const a = mid.applyMatrix4(base.matrixWorld);
    const b = tip.applyMatrix4(base.matrixWorld);
    return Math.atan2(b.y - a.y, Math.hypot(b.x - a.x, b.z - a.z)) * deg;
  }

  for (const facing of [1, -1] as const) {
    it(`the feathers that show lie level (to 10 deg, never above) at any point it bends down to, facing ${facing > 0 ? 'right' : 'left'}`, () => {
      for (const [ahead, down] of [[0.8, 0.02], [0.7, 0.02], [0.6, 0.02], [0.55, 0.05], [0.5, 0.02], [0.45, 0.05], [0.35, 0]] as const) {
        const rig = createPlaceholderRig();
        rig.attachSkin(emptySkin());
        rig.setPerchRadius(9);
        const at: BirdKinematics = { ...kin(facing), reach: { x: FEET.x + facing * ahead * L, y: FEET.y + down * L, k: 1, from: 'above' } } as BirdKinematics;
        for (let i = 0; i < 200; i++) rig.update(at, APPEARANCE, i === 0 ? 0 : 1 / 60);
        const angle = feathers(rig);
        expect(angle, `${ahead} ${down}`).toBeGreaterThanOrEqual(-10);
        expect(angle, `${ahead} ${down}`).toBeLessThanOrEqual(0.01);
        rig.dispose();
      }
    });
  }

  it('perched, it hangs as the model has it', () => {
    const rig = settled(1, true);
    expect(feathers(rig)).toBeCloseTo((-Math.atan2(MODEL.tailMid[1] - MODEL.tailTip[1], MODEL.tailMid[0] - MODEL.tailTip[0])) * deg, 0);
    rig.dispose();
  });
});
