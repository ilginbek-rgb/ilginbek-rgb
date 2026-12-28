/**
 * Preening on the drawn bird (the real model): the beak is in the plumage of the part the core
 * names, the feathers there stand up, the skull stays out of the body and nothing jumps.
 *
 * The bands were written down on 22 December 2026 before the first run. Until that day the beak
 * stood up to 16 mm in front of the breast, whichever part the bird was busy with (user: "gaga
 * ile tüy arasında boşluk görünüyor").
 *
 * Changed after the first runs, with the bands as they were: whether the tip is under the surface
 * is now worked out from the whole surface (winding number). The first version asked the one
 * nearest corner of the mesh which way is out; in the crease in front of the wing that corner
 * faces along the body, and a tip well inside was called 1 mm out.
 *
 * Added the same day: the living bird's own movements. The made-up strokes above gave 0.033 body
 * lengths in a frame, the living bird's 0.060, over the band of 0.05; the drawing was changed, not
 * the band.
 */
import * as fs from 'node:fs';
import * as path from 'node:path';
import { Matrix4, MeshStandardMaterial, Quaternion, SkinnedMesh, Triangle, Vector3 } from 'three';
import type { BufferAttribute } from 'three';
import { describe, expect, it } from 'vitest';
import { preen } from '../../src/core/behaviour/quiet';
import { Simulation } from '../../src/core/sim/simulation';
import type { BirdKinematics, PoseChannels, PreenContact, Snapshot } from '../../src/core/types';
import { interpolateBird } from '../../src/renderer/overlay/interp';
import { createPlaceholderRig } from '../../src/renderer/rig';
import type { PlaceholderBirdRig } from '../../src/renderer/rig';
import { readGlb } from '../../src/renderer/rig/glb';
import { buildSkinGeometry, readBakedBody } from '../../src/renderer/rig/modelSkin';

const L = 205;
/** Millimetres of a real bird (33 cm) per DIP of the drawn one. */
const MM = 330 / L;
const STEP = 1 / 60;
const APPEARANCE: Snapshot['appearance'] = { irisTone: 0.33, tailAdultFrac: 1, moulting: false, plumageCare: 1, scale: 1 };
const read = (name: string): Uint8Array => new Uint8Array(fs.readFileSync(path.resolve('assets', 'models', name)));
const { geometry } = buildSkinGeometry(readGlb(read('african-grey.glb')), readBakedBody(read('african-grey-baked.bin')));
const pos = geometry.getAttribute('position');

function idle(): PoseChannels {
  return {
    bodyPitch: 0, crouch: 0, fluff: 0, lean: 0, headYaw: 0, headPitch: 0, headRoll: 0, headTuck: 0, headReach: 0, beakOpen: 0, eyeClosed: 0,
    wingSpread: 0, wingSide: 0, wingFlap: 0, tailFan: 0, tailLift: 0, legsForward: 0, legBack: 0, stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
  };
}

interface Bird {
  rig: PlaceholderBirdRig;
  mesh: SkinnedMesh;
}

function bird(): Bird {
  const rig = createPlaceholderRig();
  rig.attachSkin({ geometry, material: new MeshStandardMaterial(), feathers: new MeshStandardMaterial(), dispose: () => undefined });
  rig.setPerchRadius(0.045 * L);
  let mesh: SkinnedMesh | null = null;
  rig.object3d.traverse((o) => {
    if (o instanceof SkinnedMesh) mesh = o;
  });
  if (!mesh) throw new Error('no skin');
  return { rig, mesh };
}

function draw(b: Bird, facing: 1 | -1, pose: PoseChannels, contact: PreenContact | null): void {
  const kin: BirdKinematics = { room: 'a', x: 0, y: 0, facing, mode: 'perched', surfaceId: 'p', lengthDip: L, pose, ...(contact ? { preen: contact } : {}) };
  b.rig.update(kin, APPEARANCE, STEP);
}

/** What the core gives `t` seconds into a stroke (before 0: the head on its way, 0.8 s). */
function core(tract: number, side: 1 | -1, n: number, t: number): { pose: PoseChannels; contact: PreenContact | null } {
  const pose = idle();
  const cur = { phase: t < 0 ? 'select' : 'stroke', t: t < 0 ? t + 0.8 : t, dur: t < 0 ? 0.8 : 3, a: tract, b: side, n };
  const c = { st: { cur } } as unknown as Parameters<typeof preen.pose>[0];
  preen.pose(c, pose);
  return { pose, contact: preen.preening?.(c) ?? null };
}

/** Places of the resting model near a point, and how the body's bone carries them now. */
const bodyVertices = ((): number[] => {
  const index = geometry.getAttribute('skinIndex');
  const weight = geometry.getAttribute('skinWeight');
  const out: number[] = [];
  for (let i = 0; i < pos.count; i++) {
    let w = 0;
    for (let k = 0; k < 4; k++) if (index.getComponent(i, k) === 0) w += weight.getComponent(i, k);
    if (w > 0.97) out.push(i);
  }
  return out;
})();
const vertexNear = (x: number, y: number, z: number): number => {
  let best = Infinity;
  let at = 0;
  for (let i = 0; i < pos.count; i++) {
    const d = (pos.getX(i) - x) ** 2 + (pos.getY(i) - y) ** 2 + (pos.getZ(i) - z) ** 2;
    if (d < best) {
      best = d;
      at = i;
    }
  }
  return at;
};
/** Is a point inside the resting model's closed surface (winding number: 1 inside, 0 outside)? */
const inside = (p: Vector3): boolean => {
  const faces = geometry.getIndex();
  if (!faces) throw new Error('no index');
  const a = new Vector3();
  const b = new Vector3();
  const c = new Vector3();
  const bc = new Vector3();
  let w = 0;
  for (let k = 0; k < faces.count; k += 3) {
    a.fromBufferAttribute(pos as BufferAttribute, faces.getX(k)).sub(p);
    b.fromBufferAttribute(pos as BufferAttribute, faces.getX(k + 1)).sub(p);
    c.fromBufferAttribute(pos as BufferAttribute, faces.getX(k + 2)).sub(p);
    const la = a.length();
    const lb = b.length();
    const lc = c.length();
    w += Math.atan2(a.dot(bc.crossVectors(b, c)), la * lb * lc + a.dot(b) * lc + b.dot(c) * la + c.dot(a) * lb);
  }
  return w / (2 * Math.PI) > 0.5;
};
/** How far a point is from the surface of the body: to the nearest of its triangles. */
const toSurface = (p: Vector3): number => {
  const faces = geometry.getIndex();
  if (!faces) throw new Error('no index');
  const tri = new Triangle();
  const at = new Vector3();
  let best = Infinity;
  for (let k = 0; k < faces.count; k += 3) {
    tri.setFromAttributeAndIndices(pos as BufferAttribute, faces.getX(k), faces.getX(k + 1), faces.getX(k + 2));
    if (tri.a.distanceToSquared(p) > 0.09) continue;
    best = Math.min(best, tri.closestPointToPoint(p, at).distanceTo(p));
  }
  return best;
};
const TIP = vertexNear(0.867, 0.459, 0);
const CROWN = [vertexNear(0.6, 0.72, 0.17), vertexNear(0.6, 0.72, -0.17)] as const;

/** The tip of the beak and the middle of the skull in the resting model's own frame, and the part of the body nearest to the tip. */
function measure(b: Bird): { depthMm: number; at: Vector3; skullMm: number } {
  b.rig.object3d.updateMatrixWorld(true);
  const pelvis = b.mesh.skeleton.bones[0] as unknown as { matrixWorld: Matrix4 };
  const carry = new Matrix4().copy(pelvis.matrixWorld).multiply(b.mesh.skeleton.boneInverses[0] as Matrix4).multiply(b.mesh.bindMatrix);
  const back = carry.clone().invert();
  const inBody = (i: number): Vector3 => b.mesh.getVertexPosition(i, new Vector3()).applyMatrix4(b.mesh.matrixWorld).applyMatrix4(back);
  const unitMm = new Vector3().setFromMatrixScale(carry).x * MM;
  const outward = geometry.getAttribute('outward');
  const over = (p: Vector3): { out: number; at: Vector3 } => {
    let best = Infinity;
    let at = 0;
    for (const i of bodyVertices) {
      const d = (pos.getX(i) - p.x) ** 2 + (pos.getY(i) - p.y) ** 2 + (pos.getZ(i) - p.z) ** 2;
      if (d < best) {
        best = d;
        at = i;
      }
    }
    const q = new Vector3(pos.getX(at), pos.getY(at), pos.getZ(at));
    return { out: (p.x - q.x) * outward.getX(at) + (p.y - q.y) * outward.getY(at) + (p.z - q.z) * outward.getZ(at), at: q };
  };
  const point = inBody(TIP);
  const tip = over(point);
  const skull = over(inBody(CROWN[0]).add(inBody(CROWN[1])).multiplyScalar(0.5));
  return { depthMm: (inside(point) ? 1 : -1) * toSurface(point) * unitMm, at: tip.at, skullMm: skull.out * unitMm };
}

/** From the middle of the skull to the nearest place on the body, mm of a real bird; on its way through the body this would pass 0. */
function skullFromBody(b: Bird, lengthDip: number): number {
  const pelvis = b.mesh.skeleton.bones[0] as unknown as { matrixWorld: Matrix4 };
  const carry = new Matrix4().copy(pelvis.matrixWorld).multiply(b.mesh.skeleton.boneInverses[0] as Matrix4).multiply(b.mesh.bindMatrix);
  const p = b.mesh.getVertexPosition(CROWN[0], new Vector3()).add(b.mesh.getVertexPosition(CROWN[1], new Vector3())).multiplyScalar(0.5);
  p.applyMatrix4(b.mesh.matrixWorld).applyMatrix4(carry.clone().invert());
  let best = Infinity;
  for (const i of bodyVertices) best = Math.min(best, (pos.getX(i) - p.x) ** 2 + (pos.getY(i) - p.y) ** 2 + (pos.getZ(i) - p.z) ** 2);
  return Math.sqrt(best) * new Vector3().setFromMatrixScale(carry).x * (330 / lengthDip);
}

const feathersUp = (b: Bird): { shown: boolean; feathers: number } => {
  const mesh = b.rig.object3d.getObjectsByProperty('name', 'preenFeathers').find((o) => o.visible) as unknown as { geometry: { getAttribute(n: string): { count: number } } } | undefined;
  return { shown: mesh !== undefined, feathers: mesh ? mesh.geometry.getAttribute('position').count / 21 : 0 };
};

const NAMES = ['breast', 'wing', 'back', 'flank'];
/** Where each part of the plumage is, model units, on the bird's right (z to its right). */
const inPart: ReadonlyArray<(p: Vector3, side: 1 | -1) => boolean> = [
  (p) => p.x > 0.3 && Math.abs(p.z) < 0.28,
  (p, side) => -side * p.z > 0.28 && p.y > 0.02,
  (p) => p.x < 0.12 && p.y > 0.25,
  (p, side) => p.x > 0.18 && -side * p.z > 0.12 && p.y < 0.2,
];

describe('preening on the drawn bird', () => {
  it('the measure itself: inside, outside, and a place where the beak used to come out', () => {
    expect(inside(new Vector3(0.2, 0.1, 0))).toBe(true);
    expect(inside(new Vector3(1.5, 0.1, 0))).toBe(false);
    // The flank before the beak followed the body's curve (22 December 2026).
    expect(inside(new Vector3(0.426, 0.053, 0.273))).toBe(false);
  });

  it('in every part of the plumage the beak is under the feathers, and the skull is out of the body', () => {
    const report: string[] = [];
    for (let tract = 0; tract < 4; tract++) {
      let shallow = Infinity;
      let skull = Infinity;
      let away = 0;
      let frames = 0;
      let few = Infinity;
      for (const side of [1, -1] as const) {
        for (const n of [0, 1, 2, 3, 5]) {
          const b = bird();
          const facing = n % 2 === 0 ? 1 : -1;
          for (let i = 0; i < 30; i++) draw(b, facing, idle(), null);
          for (let i = 0; i <= 60 * 3; i++) {
            const t = -0.8 + i * STEP;
            const c = core(tract, side, n, t);
            draw(b, facing, c.pose, c.contact);
            if (t < 0.5 || i % 6 !== 0) continue;
            const m = measure(b);
            frames++;
            shallow = Math.min(shallow, m.depthMm);
            skull = Math.min(skull, m.skullMm);
            if (!(inPart[tract] as (p: Vector3, s: 1 | -1) => boolean)(m.at, side)) away++;
            few = Math.min(few, feathersUp(b).feathers);
          }
          b.rig.dispose();
        }
      }
      report.push(`${NAMES[tract]}: least depth ${shallow.toFixed(1)} mm, skull at least ${skull.toFixed(1)} mm off, ${away}/${frames} frames elsewhere, ${few} feathers`);
      // Under the surface of the resting plumage all through the stroke: no gap in any frame.
      expect(shallow, report.join('\n')).toBeGreaterThan(0);
      // The skull has a radius of 22 mm here; its middle stays at least that far off, less the depth of plumage it may press (4 mm).
      expect(skull, report.join('\n')).toBeGreaterThan(18);
      expect(away, report.join('\n')).toBe(0);
      expect(few, report.join('\n')).toBeGreaterThan(30);
    }
    console.log(report.join('\n'));
  });

  it('from one part to the next nothing jumps, and the feathers lie down again afterwards', () => {
    const b = bird();
    const bones = ['neck1', 'neck2', 'neck3', 'head'].map((name) => b.rig.bone(name) as unknown as { quaternion: Quaternion; position: Vector3 });
    for (let i = 0; i < 60; i++) draw(b, -1, idle(), null);
    let before = bones.map((q) => q.quaternion.clone());
    let tip = new Vector3();
    b.rig.object3d.updateMatrixWorld(true);
    b.mesh.getVertexPosition(TIP, tip).applyMatrix4(b.mesh.matrixWorld);
    let turn = 0;
    let way = 0;
    const strokes: Array<[number, 1 | -1, number]> = [[0, 1, 1.6], [2, -1, 2.4], [1, 1, 1.5], [1, 1, 2], [3, -1, 1.5], [2, 1, 3], [0, -1, 1.5]];
    const step = (pose: PoseChannels, contact: PreenContact | null): void => {
      draw(b, -1, pose, contact);
      const now = bones.map((q) => q.quaternion.clone());
      now.forEach((q, i) => (turn = Math.max(turn, q.angleTo(before[i] as Quaternion))));
      before = now;
      b.rig.object3d.updateMatrixWorld(true);
      const at = b.mesh.getVertexPosition(TIP, new Vector3()).applyMatrix4(b.mesh.matrixWorld);
      way = Math.max(way, at.distanceTo(tip));
      tip = at;
    };
    strokes.forEach(([tract, side, s], n) => {
      for (let t = -0.8; t < s; t += STEP) {
        const c = core(tract, side, n, t);
        step(c.pose, c.contact);
      }
    });
    for (let i = 0; i < 90; i++) step(idle(), null);
    console.log(`largest turn of a joint ${turn.toFixed(3)} rad, largest way of the beak ${way.toFixed(1)} DIP in one frame of 1/60 s`);
    expect(turn).toBeLessThan(0.2);
    expect(way).toBeLessThan(0.05 * L);
    expect(feathersUp(b).shown).toBe(false);
    b.rig.dispose();
  });

  it('nor on the way of a living bird, whose head also stays out of its body', () => {
    const sim = Simulation.createNew({ seed: 51, nowRealMs: Date.UTC(2026, 11, 1), rooms: [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }], tzOffsetMin: 0, name: 'Deneme' });
    sim.setStrict(true);
    sim.advanceSim(7 * 3600, { coarse: true });
    for (let i = 0; i < 6 * 3600 && sim.snapshot().bird.preen === undefined; i++) sim.advanceSim(1);
    let last = sim.snapshot();
    expect(last.bird.preen).toBeDefined();
    const b = bird();
    const place = (k: BirdKinematics): BirdKinematics => ({ ...k, x: 0, y: 0 });
    for (let i = 0; i < 120; i++) b.rig.update(place(last.bird), APPEARANCE, STEP);
    let tip: Vector3 | null = null;
    let way = 0;
    let skull = Infinity;
    let parts = 0;
    let strokes = 0;
    let late = 0;
    // 50 ms from picture to picture, three frames each, as on the screen; up to 25 changes of part.
    for (let i = 0; i < 6000 && parts < 25; i++) {
      sim.advanceSim(0.05);
      const next = sim.snapshot();
      const from = last.bird.preen;
      const to = next.bird.preen;
      if (from && to && (from.tract !== to.tract || from.side !== to.side)) parts++;
      for (let f = 1; f <= 3; f++) {
        const k = place(interpolateBird(last.bird, next.bird, f / 3));
        b.rig.update(k, APPEARANCE, STEP);
        b.rig.object3d.updateMatrixWorld(true);
        const at = b.mesh.getVertexPosition(TIP, new Vector3()).applyMatrix4(b.mesh.matrixWorld);
        if (tip && k.preen) way = Math.max(way, at.distanceTo(tip) / k.lengthDip);
        tip = k.preen ? at : null;
        if (k.preen && f === 3) skull = Math.min(skull, skullFromBody(b, k.lengthDip));
        if (k.preen && k.preen.t > 0) {
          strokes++;
          if ((b.rig as unknown as { preen: { share: number } }).preen.share < 0.9) late++;
        }
      }
      last = next;
    }
    b.rig.dispose();
    console.log(`living bird: ${parts} changes of part, way of the beak at most ${way.toFixed(4)} body lengths in a frame, skull at least ${skull.toFixed(1)} mm from the body, beak not yet there in ${((100 * late) / strokes).toFixed(1)}% of the stroke frames`);
    expect(parts).toBeGreaterThan(10);
    expect(way).toBeLessThan(0.05);
    expect(skull).toBeGreaterThan(18);
  });

  it('a bird that does not preen is drawn exactly as before', () => {
    const a = bird();
    const c = bird();
    // `a` has preened and is done; `c` never has.
    for (let t = -0.8; t < 2; t += STEP) {
      const k = core(2, 1, 0, t);
      draw(a, 1, k.pose, k.contact);
      draw(c, 1, idle(), null);
    }
    for (let i = 0; i < 60 * 6; i++) {
      draw(a, 1, idle(), null);
      draw(c, 1, idle(), null);
    }
    for (const name of ['neck1', 'neck2', 'neck3', 'head']) {
      const p = a.rig.bone(name) as unknown as { quaternion: Quaternion; position: Vector3 };
      const q = c.rig.bone(name) as unknown as { quaternion: Quaternion; position: Vector3 };
      expect(p.quaternion.angleTo(q.quaternion)).toBeLessThan(1e-3);
      expect(p.position.distanceTo(q.position)).toBeLessThan(1e-6);
    }
    a.rig.dispose();
    c.rig.dispose();
  });

  it('raised plumage does not tear along the seams of the picture', () => {
    const raise = geometry.morphAttributes.position?.[1];
    if (!raise) throw new Error('no fluff');
    const seen = new Map<string, number>();
    let apart = 0;
    let shared = 0;
    for (let i = 0; i < pos.count; i++) {
      const key = [pos.getX(i), pos.getY(i), pos.getZ(i)].map((v) => Math.round(v * 1e5)).join(',');
      const j = seen.get(key);
      if (j === undefined) {
        seen.set(key, i);
        continue;
      }
      shared++;
      apart = Math.max(apart, Math.hypot(raise.getX(i) - raise.getX(j), raise.getY(i) - raise.getY(j), raise.getZ(i) - raise.getZ(j)));
    }
    expect(shared).toBeGreaterThan(1000);
    expect(apart).toBeLessThan(1e-6);
  });
});
