/**
 * The parts of the drawn bird as screen rectangles (published for the neighbouring bird's
 * program in the habitat file, `bodyParts`): read from the vertices of the model as the skeleton
 * bends them, each vertex counted to the part of the bone that carries most of it.
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, Uint16BufferAttribute, Vector3 } from 'three';
import { describe, expect, it } from 'vitest';
import type { BirdKinematics, PoseChannels, Snapshot } from '../../src/core/types';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { MODEL, SKIN_BONES } from '../../src/renderer/rig/modelSkin';

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };
const L = 205;
const BONE = (name: (typeof SKIN_BONES)[number]): number => SKIN_BONES.indexOf(name);

/** A skin of three points, each carried by one bone: the middle of the body, the skull, the tail tip. */
function threePointSkin(): SkinSource {
  const pts: Array<[number, number, number, number]> = [
    [0, 0, 0, BONE('pelvis')],
    [MODEL.skullBase[0], MODEL.skullBase[1], 0, BONE('head')],
    [MODEL.tailTip[0], MODEL.tailTip[1], 0, BONE('tailBase')],
  ];
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute(pts.flatMap(([x, y, z]) => [x, y, z]), 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(pts.flatMap(([, , , b]) => [b, 0, 0, 0]), 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute(pts.flatMap(() => [1, 0, 0, 0]), 4));
  return { geometry, material: new MeshStandardMaterial(), feathers: new MeshStandardMaterial(), dispose: () => undefined } as SkinSource;
}

function kin(mode: BirdKinematics['mode'], facing: 1 | -1, p: Partial<PoseChannels> = {}): BirdKinematics {
  const pose: PoseChannels = {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
    ...p,
  };
  return { room: 'a', x: 600, y: 400, facing, mode, surfaceId: mode === 'flying' ? null : 'perch', lengthDip: L, pose };
}

function posed(k: BirdKinematics): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  rig.attachSkin(threePointSkin());
  rig.setPerchRadius(9);
  for (let i = 0; i < 90; i++) rig.update(k, APPEARANCE, 1 / 30);
  rig.object3d.updateWorldMatrix(true, true);
  return rig;
}

const centre = (b: { x: number; y: number; width: number; height: number }) => ({ x: b.x + b.width / 2, y: b.y + b.height / 2 });

describe('parts of the drawn bird', () => {
  for (const facing of [1, -1] as const) {
    it(`standing, facing ${facing > 0 ? 'right' : 'left'}: head ahead of and above the body, tail behind it, two legs at the feet; no wings while folded`, () => {
      const rig = posed(kin('perched', facing));
      const parts = rig.partBoxes();
      const one = (name: string) => {
        const p = parts.filter((b) => b.part === name);
        expect(p.length, name).toBe(1);
        return p[0] as (typeof parts)[number];
      };
      const body = centre(one('body'));
      const head = centre(one('head'));
      const tail = centre(one('tail'));
      expect(facing * (head.x - body.x)).toBeGreaterThan(0);
      expect(head.y).toBeLessThan(body.y);
      expect(facing * (tail.x - body.x)).toBeLessThan(0);
      expect(tail.y).toBeGreaterThan(body.y);
      // The head point lies where the head bone carried it.
      const skull = new Vector3();
      (rig.bone('head') as NonNullable<ReturnType<typeof rig.bone>>).getWorldPosition(skull);

      expect(Math.hypot(head.x - skull.x, head.y + skull.y)).toBeLessThan(0.2 * L);
      const feet = parts.filter((b) => b.part === 'foot');
      expect(feet.length).toBe(2);
      for (const f of feet) {
        // The legs reach down to the feet at the anchor (the top of the branch) and no further than the toes.
        expect(f.y + f.height).toBeGreaterThan(400 - 0.02 * L);
        expect(f.y + f.height).toBeLessThan(400 + 0.12 * L);
        expect(Math.abs(centre(f).x - 600)).toBeLessThan(0.2 * L);
      }
      expect(parts.some((b) => b.part === 'wing')).toBe(false);
      for (const b of parts) for (const v of [b.x, b.y, b.width, b.height]) expect(Number.isFinite(v)).toBe(true);
    });
  }

  it('flying with open wings: each wing is a part of its own, wider than the body', () => {
    const rig = posed(kin('flying', 1, { bodyPitch: -0.6, wingSpread: 1, wingFlap: 1 }));
    const wings = rig.partBoxes().filter((b) => b.part === 'wing');
    expect(wings.length).toBe(2);
    for (const w of wings) expect(Math.max(w.width, w.height)).toBeGreaterThan(0.3 * L);
  });

  it('without the model (the code-built stand-in) the hit circles stand in for the parts', () => {
    const rig = createPlaceholderRig();
    rig.update(kin('perched', 1), APPEARANCE, 0);
    const parts = rig.partBoxes();
    expect(parts.length).toBe(rig.hitProxies().length);
    expect(new Set(parts.map((b) => b.part))).toEqual(new Set(['body', 'head', 'neck', 'tail', 'foot']));
  });
});
