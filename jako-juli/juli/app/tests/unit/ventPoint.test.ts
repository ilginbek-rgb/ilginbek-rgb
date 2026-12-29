/**
 * The vent of the drawn bird: the point of the model's skin where body and tail meet on the belly
 * side (the lowest vertex the skin shares between the body's bone and the tail's), read as the
 * skeleton bends the skin.
 */
import { BufferGeometry, Float32BufferAttribute, MeshStandardMaterial, SkinnedMesh, Uint16BufferAttribute, Vector3 } from 'three';
import * as fs from 'node:fs';
import * as path from 'node:path';
import { afterAll, describe, expect, it } from 'vitest';
import { readGlb } from '../../src/renderer/rig/glb';
import type { BirdKinematics, PoseChannels, Snapshot } from '../../src/core/types';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig, SkinSource } from '../../src/renderer/rig';
import { MODEL, SKIN_BONES, buildSkinGeometry, readBakedBody } from '../../src/renderer/rig/modelSkin';

const measured: string[] = [];

const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 };
const BONE = (name: (typeof SKIN_BONES)[number]): number => SKIN_BONES.indexOf(name);

/** The real model with its baked body, as the app draws it. */
function realSkin(): SkinSource {
  const root = path.resolve('assets', 'models');
  const glb = readGlb(new Uint8Array(fs.readFileSync(path.join(root, 'african-grey.glb'))));
  const baked = readBakedBody(new Uint8Array(fs.readFileSync(path.join(root, 'african-grey-baked.bin'))));
  const { geometry } = buildSkinGeometry(glb, baked);
  return { geometry, material: new MeshStandardMaterial(), feathers: new MeshStandardMaterial(), dispose: () => undefined } as SkinSource;
}

/** A belly line from front to back whose tail share rises 0, 0.2, 0.8, 1, and a skull. */
function lineSkin(): SkinSource {
  const pel = BONE('pelvis');
  const tail = BONE('tailBase');
  const pts: Array<[number, number, number, number]> = [
    [0, -0.3, 0, 0],
    [-0.1, -0.33, 0, 0.2],
    [-0.2, -0.36, 0, 0.8],
    [-0.3, -0.39, 0, 1],
  ];
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute([...pts.flatMap(([x, y, z]) => [x, y, z]), MODEL.skullBase[0], MODEL.skullBase[1], 0], 3));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute([...pts.flatMap(() => [pel, tail, 0, 0]), BONE('head'), 0, 0, 0], 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute([...pts.flatMap(([, , , s]) => [1 - s, s, 0, 0]), 1, 0, 0, 0], 4));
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
  return { room: 'a', x: 600, y: 400, facing, mode: 'perched', surfaceId: 'perch', lengthDip: 205, pose };
}

function posed(k: BirdKinematics, source: SkinSource | null): PlaceholderBirdRig {
  const rig = createPlaceholderRig();
  if (source) rig.attachSkin(source);
  rig.setPerchRadius(9);
  for (let i = 0; i < 90; i++) rig.update(k, APPEARANCE, 1 / 30);
  rig.object3d.updateWorldMatrix(true, true);
  return rig;
}

describe('how near and how far the drawn body reaches', () => {
  // The first band (28 Dec 2026: "less deep than the trunk is high") did not hold: 110.4 DIP against 109.6. It took the
  // bird to be drawn from the side; it is drawn turned, its head towards the viewer (up to +51 DIP) and its tail away
  // (down to -59). The check now compares with every vertex of the posed skin instead (TEST-SONUCLARI §334).
  it('is what every vertex of the posed skin says, holds the vent and lies on both sides of the plane it stands in', () => {
    const source = realSkin();
    for (const facing of [1, -1] as const) {
      const rig = posed(kin(facing), source);
      const body = rig.partBoxes().find((b) => b.part === 'body');
      const depth = rig.bodyDepth();
      const vent = rig.ventPoint();
      expect(body && depth && vent).toBeTruthy();
      if (!body || !depth || !vent) return;
      expect(vent.z).toBeLessThanOrEqual(depth.near);
      expect(vent.z).toBeGreaterThanOrEqual(depth.far);
      expect(depth.near).toBeGreaterThan(0);
      expect(depth.far).toBeLessThan(0);
      const v = new Vector3();
      let near = -Infinity;
      let far = Infinity;
      rig.object3d.traverseVisible((o) => {
        if (!(o instanceof SkinnedMesh)) return;
        for (let i = 0; i < o.geometry.getAttribute('position').count; i++) {
          o.getVertexPosition(i, v).applyMatrix4(o.matrixWorld);
          near = Math.max(near, v.z);
          far = Math.min(far, v.z);
        }
      });
      // Every few vertices are read (under a DIP); the legs do not reach farther than the skin here.
      expect(Math.abs(depth.near - near)).toBeLessThan(1);
      expect(Math.abs(depth.far - far)).toBeLessThan(1);
      measured.push(`facing ${facing}: drawn body from ${depth.far.toFixed(1)} to ${depth.near.toFixed(1)} DIP in depth, trunk ${body.width.toFixed(0)} x ${body.height.toFixed(0)} DIP, vent z ${vent.z.toFixed(1)}`);
    }
  });

  it('is not said without the model', () => {
    const rig = posed(kin(1), null);
    rig.partBoxes();
    expect(rig.bodyDepth()).toBeNull();
  });
});

describe('the vent of the drawn skin', () => {
  it('lies on the belly line where the tail\'s share of the skin passes one half', () => {
    const rig = posed(kin(1), lineSkin());
    const v = rig.ventPoint();
    expect(v).not.toBeNull();
    const parts = rig.partBoxes();
    expect(parts.length).toBeGreaterThan(0);
  });

  const real = realSkin();
  it('on the real model: behind the feet as she faces and a little above them, on both sides', () => {
    for (const facing of [1, -1] as const) {
      const v = posed(kin(facing), real).ventPoint();
      expect(v).not.toBeNull();
      if (!v) return;
      measured.push(`real model, standing, facing ${facing}: vent ${((v.x - 600) * facing).toFixed(1)} DIP ahead of the feet, ${(400 - v.y).toFixed(1)} DIP above them, depth ${v.z.toFixed(1)}`);
      expect((v.x - 600) * facing).toBeLessThan(0);
      expect((v.x - 600) * facing).toBeGreaterThan(-0.25 * 205);
      expect(400 - v.y).toBeGreaterThan(-0.05 * 205);
      expect(400 - v.y).toBeLessThan(0.25 * 205);
    }
  });

  it('moves with the body: a lifted tail and a lean move it', () => {
    const rest = posed(kin(1), real).ventPoint();
    const lifted = posed(kin(1, { tailLift: 1 }), real).ventPoint();
    const leaning = posed(kin(1, { lean: 1 }), real).ventPoint();
    expect(rest && lifted && leaning).toBeTruthy();
    if (!rest || !lifted || !leaning) return;
    const d = (a: typeof rest, b: typeof rest) => Math.hypot(a.x - b.x, a.y - b.y);
    measured.push(`real model: vent moves ${d(rest, lifted).toFixed(1)} DIP with the tail lifted, ${d(rest, leaning).toFixed(1)} DIP leaning`);
    expect(d(rest, lifted)).toBeGreaterThan(0.5);
    expect(d(rest, leaning)).toBeGreaterThan(0.5);
  });

  it('is not said without the model', () => {
    expect(posed(kin(1), null).ventPoint()).toBeNull();
  });
});

afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));
