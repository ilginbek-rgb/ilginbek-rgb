/**
 * Bone hierarchy and rigid meshes of the code-built African grey ("GEÇİCİ MODEL").
 *
 * Canonical frame of every body bone: x forward (towards the head), y dorsal, z to the bird's
 * right. Sizes in bird units (1 = body length); the rig scales the root to DIP.
 * Wing bones point along their local +z, leg bones hang along their local -y.
 */
import { Bone, BufferGeometry, Group, Mesh, Object3D, SphereGeometry, Vector3 } from 'three';
import type { Material } from 'three';
import {
  bezierXY,
  capsuleAlongX,
  capsuleDown,
  clawGeometry,
  ellipsoid,
  featherPlane,
  latheAlongX,
  taperedTube,
} from './geometry';
import { createRigMaterials, disposeRigMaterials } from './materials';
import type { RigMaterials } from './materials';

export const DIM = {
  /** Body centre in the pelvis frame: the anchor while flying. */
  centre: new Vector3(0.1, 0, 0),
  spine: new Vector3(0.17, 0.012, 0),
  neck1: new Vector3(0.095, 0.045, 0),
  neckLen: 0.046,
  hip: new Vector3(0.035, -0.06, 0.05),
  thigh: 0.085,
  shank: 0.125,
  tarsus: 0.075,
  toeFront: [0.058, 0.05] as [number, number],
  toeBack: [0.05, 0.043] as [number, number],
  toeRadius: 0.013,
  shoulder: new Vector3(0.04, 0.062, 0.086),
  humerus: 0.13,
  forearm: 0.15,
  hand: 0.1,
  tailBase: new Vector3(-0.085, 0.004, 0),
  tailLen: 0.27,
  beakHinge: new Vector3(0.1, 0.006, 0),
  /** Beak tip in the head frame with the beak closed. */
  beakTip: new Vector3(0.17, -0.066, 0),
  /** Middle of the eye in the head frame. */
  eye: new Vector3(0.062, 0.02, 0),
} as const;

export const PRIMARY_COUNT = 7;
export const SECONDARY_COUNT = 6;
export const TAIL_COUNT = 7;

export interface WingBones {
  shoulder: Bone;
  elbow: Bone;
  wrist: Bone;
  primaries: Bone[];
  secondaries: Bone[];
}

export interface ToeBones {
  base: Bone;
  mid: Bone;
  /** Fixed splay about the foot's up axis. */
  splay: number;
  lengths: [number, number];
}

export interface LegBones {
  thigh: Bone;
  shank: Bone;
  tarsus: Bone;
  foot: Bone;
  /** Digits 2 and 3 point forward, 1 and 4 backward (zygodactyl). */
  front: [ToeBones, ToeBones];
  back: [ToeBones, ToeBones];
}

export interface ContourPart {
  node: Object3D;
  base: Vector3;
  /** Share of the fluff scale this part takes (flight feathers take none). */
  gain: number;
}

export interface Skeleton {
  root: Bone;
  bones: Map<string, Bone>;
  pelvis: Bone;
  spine: Bone;
  neck: [Bone, Bone, Bone];
  head: Bone;
  upperBeak: Bone;
  lowerBeak: Bone;
  lids: [Bone, Bone];
  wings: { L: WingBones; R: WingBones };
  legs: { L: LegBones; R: LegBones };
  tailBase: Bone;
  tailFeathers: Bone[];
  contour: ContourPart[];
  breathing: ContourPart;
  materials: RigMaterials;
  dispose(): void;
}

class Builder {
  readonly bones = new Map<string, Bone>();
  readonly geometries: BufferGeometry[] = [];
  readonly contour: ContourPart[] = [];

  bone(name: string, parent: Object3D, at?: Vector3): Bone {
    const b = new Bone();
    b.name = name;
    if (at) b.position.copy(at);
    parent.add(b);
    this.bones.set(name, b);
    return b;
  }

  mesh(parent: Object3D, geometry: BufferGeometry, material: Material, at?: Vector3): Mesh {
    this.geometries.push(geometry);
    const m = new Mesh(geometry, material);
    if (at) m.position.copy(at);
    parent.add(m);
    return m;
  }

  fluffy(node: Object3D, gain: number): ContourPart {
    const part = { node, base: node.scale.clone(), gain };
    this.contour.push(part);
    return part;
  }
}

function buildHead(b: Builder, head: Bone, mat: RigMaterials): { upper: Bone; lower: Bone; lids: [Bone, Bone] } {
  const skull = b.mesh(head, ellipsoid(0.088, 0.08, 0.076, 18), mat.head, new Vector3(0.04, 0.012, 0));
  b.fluffy(skull, 0.45);

  const upper = b.bone('upperBeak', head, DIM.beakHinge);
  const upperPath = bezierXY(
    [
      [-0.012, 0.012],
      [0.045, 0.022],
      [0.082, -0.012],
      [0.07, -0.072],
    ],
    9,
  );
  const upperHalf = upperPath.map((_, i): [number, number] => {
    const t = i / (upperPath.length - 1);
    return [0.034 * (1 - t) ** 0.8 + 0.003, 0.03 * (1 - t) ** 0.9 + 0.003];
  });
  b.mesh(upper, taperedTube(upperPath, upperHalf), mat.beak);

  const lower = b.bone('lowerBeak', head, new Vector3(0.094, -0.03, 0));
  const lowerPath = bezierXY(
    [
      [-0.01, 0],
      [0.02, -0.012],
      [0.04, -0.012],
      [0.052, 0.004],
    ],
    6,
  );
  const lowerHalf = lowerPath.map((_, i): [number, number] => {
    const t = i / (lowerPath.length - 1);
    return [0.02 * (1 - t) ** 0.7 + 0.004, 0.024 * (1 - t) ** 0.7 + 0.004];
  });
  b.mesh(lower, taperedTube(lowerPath, lowerHalf), mat.beak);

  const lids: Bone[] = [];
  for (const side of ['L', 'R'] as const) {
    // The left eye is the mirror image of the right one.
    const eye = b.bone(`eye${side}`, head, DIM.eye.clone());
    eye.scale.z = side === 'R' ? 1 : -1;
    // Bare white facial patch around the eye, reaching the base of the beak.
    b.mesh(eye, ellipsoid(0.056, 0.04, 0.012, 14), mat.face, new Vector3(0.014, -0.008, 0.066));
    b.mesh(eye, new SphereGeometry(0.0215, 12, 10), mat.eyeRing, new Vector3(0, 0, 0.0655));
    b.mesh(eye, new SphereGeometry(0.019, 12, 10), mat.iris, new Vector3(0, 0, 0.07));
    b.mesh(eye, new SphereGeometry(0.0115, 10, 8), mat.pupil, new Vector3(0.001, 0, 0.0805));
    const lid = b.bone(`lid${side}`, eye, new Vector3(0, 0, 0.07));
    // Half shell that swings up from below (the lower lid does most of the closing in birds).
    const shell = new SphereGeometry(0.0235, 12, 8, 0, Math.PI * 2, 0, Math.PI / 2);
    shell.rotateX(-Math.PI / 2);
    b.mesh(lid, shell, mat.lid);
    lids.push(lid);
  }
  return { upper, lower, lids: [lids[0] as Bone, lids[1] as Bone] };
}

function buildWing(b: Builder, spine: Bone, side: 'L' | 'R', mat: RigMaterials): WingBones {
  // Authored as a right wing (span along +z); the left wing is mirrored through its root.
  const mount = new Group();
  mount.name = `wingMount${side}`;
  mount.position.set(DIM.shoulder.x, DIM.shoulder.y, side === 'R' ? DIM.shoulder.z : -DIM.shoulder.z);
  mount.scale.z = side === 'R' ? 1 : -1;
  spine.add(mount);

  const shoulder = b.bone(`shoulder${side}`, mount);
  const elbow = b.bone(`elbow${side}`, shoulder, new Vector3(0, 0, DIM.humerus));
  const wrist = b.bone(`wrist${side}`, elbow, new Vector3(0, 0, DIM.forearm));

  // Covert shells hide the bones and the feather quills.
  b.mesh(shoulder, ellipsoid(0.05, 0.02, 0.085), mat.covert, new Vector3(-0.012, 0.004, 0.06));
  b.mesh(elbow, ellipsoid(0.055, 0.018, 0.09), mat.covert, new Vector3(-0.022, 0.006, 0.07));
  b.mesh(wrist, ellipsoid(0.034, 0.014, 0.06), mat.covert, new Vector3(-0.012, 0.006, 0.045));

  const secondaries: Bone[] = [];
  for (let i = 0; i < SECONDARY_COUNT; i++) {
    const t = i / (SECONDARY_COUNT - 1);
    const f = b.bone(`secondary${side}${i}`, elbow, new Vector3(0, -0.004 - 0.0016 * i, 0.012 + t * (DIM.forearm - 0.02)));
    b.mesh(f, featherPlane(0.22 + 0.04 * t, 0.058), i % 2 === 0 ? mat.secondary : mat.secondaryAlt);
    secondaries.push(f);
  }
  const primaries: Bone[] = [];
  for (let i = 0; i < PRIMARY_COUNT; i++) {
    const t = i / (PRIMARY_COUNT - 1);
    const f = b.bone(`primary${side}${i}`, wrist, new Vector3(0, -0.015 - 0.0016 * i, 0.008 + t * (DIM.hand - 0.012)));
    const len = 0.28 + 0.1 * Math.sin(Math.PI * Math.min(1, t * 1.25) * 0.8);
    b.mesh(f, featherPlane(len, 0.05), i % 2 === 0 ? mat.primary : mat.primaryAlt);
    primaries.push(f);
  }
  return { shoulder, elbow, wrist, primaries, secondaries };
}

function buildToe(b: Builder, name: string, parent: Object3D, lengths: [number, number], splay: number, mat: RigMaterials): ToeBones {
  const base = b.bone(`${name}a`, parent);
  const mid = b.bone(`${name}b`, base, new Vector3(lengths[0], 0, 0));
  const r = DIM.toeRadius;
  b.mesh(base, capsuleAlongX(r, lengths[0]), mat.leg);
  b.mesh(mid, capsuleAlongX(r * 0.9, lengths[1]), mat.leg);
  b.mesh(mid, clawGeometry(r * 0.8, 0.026), mat.claw, new Vector3(lengths[1], 0, 0));
  return { base, mid, splay, lengths };
}

function buildLeg(b: Builder, pelvis: Bone, side: 'L' | 'R', mat: RigMaterials): LegBones {
  const z = side === 'R' ? DIM.hip.z : -DIM.hip.z;
  const thigh = b.bone(`thigh${side}`, pelvis, new Vector3(DIM.hip.x, DIM.hip.y, z));
  const shank = b.bone(`shank${side}`, thigh, new Vector3(0, -DIM.thigh, 0));
  const tarsus = b.bone(`tarsus${side}`, shank, new Vector3(0, -DIM.shank, 0));
  const foot = b.bone(`foot${side}`, tarsus, new Vector3(0, -DIM.tarsus, 0));

  // Feathered "trousers" over thigh and upper shank; bare scaly tarsus and toes below.
  b.fluffy(b.mesh(thigh, ellipsoid(0.05, 0.066, 0.05), mat.body, new Vector3(0, -DIM.thigh * 0.5, 0)), 0.6);
  b.fluffy(b.mesh(shank, capsuleDown(0.046, 0.02, DIM.shank * 0.8), mat.body), 0.5);
  b.mesh(shank, capsuleDown(0.017, 0.015, DIM.shank), mat.leg);
  b.mesh(tarsus, capsuleDown(0.016, 0.0155, DIM.tarsus), mat.leg);
  b.mesh(foot, ellipsoid(0.022, 0.014, 0.022, 8), mat.leg);

  const back = new Group();
  back.name = `footBack${side}`;
  back.rotation.y = Math.PI;
  foot.add(back);
  // Digit numbering: 1 (hallux) and 4 back, 2 and 3 forward. The outer toes are the longer ones.
  const outer = side === 'R' ? 1 : -1;
  return {
    thigh,
    shank,
    tarsus,
    foot,
    front: [
      buildToe(b, `toe${side}2`, foot, [DIM.toeFront[0] * 0.9, DIM.toeFront[1] * 0.9], 0.24 * outer, mat),
      buildToe(b, `toe${side}3`, foot, DIM.toeFront, -0.2 * outer, mat),
    ],
    back: [
      buildToe(b, `toe${side}1`, back, [DIM.toeBack[0] * 0.85, DIM.toeBack[1] * 0.85], 0.26 * outer, mat),
      buildToe(b, `toe${side}4`, back, DIM.toeBack, -0.22 * outer, mat),
    ],
  };
}

export function buildSkeleton(): Skeleton {
  const mat = createRigMaterials();
  const b = new Builder();

  const root = new Bone();
  root.name = 'root';
  b.bones.set('root', root);
  const pelvis = b.bone('pelvis', root);
  const spine = b.bone('spine', pelvis, DIM.spine);

  // Torso: egg-shaped, deepest at the chest, tapering into the tail coverts.
  const torso = b.mesh(
    pelvis,
    latheAlongX([
      [-0.135, 0],
      [-0.12, 0.034],
      [-0.07, 0.074],
      [-0.01, 0.102],
      [0.07, 0.122],
      [0.15, 0.126],
      [0.22, 0.112],
      [0.27, 0.088],
      [0.305, 0.05],
      [0.318, 0],
    ]),
    mat.body,
    new Vector3(0, -0.006, 0),
  );
  torso.scale.set(1, 1, 0.92);
  b.fluffy(torso, 1);
  // Pale lower back / rump just ahead of the tail.
  b.mesh(pelvis, ellipsoid(0.075, 0.03, 0.055), mat.rump, new Vector3(-0.04, 0.05, 0));

  const chest = b.mesh(spine, ellipsoid(0.105, 0.108, 0.1, 18), mat.body, new Vector3(0.02, -0.012, 0));
  const breathing = b.fluffy(chest, 1);

  const n1 = b.bone('neck1', spine, DIM.neck1);
  const n2 = b.bone('neck2', n1, new Vector3(DIM.neckLen, 0, 0));
  const n3 = b.bone('neck3', n2, new Vector3(DIM.neckLen, 0, 0));
  b.fluffy(b.mesh(n1, ellipsoid(0.074, 0.08, 0.076, 14), mat.body), 0.9);
  b.fluffy(b.mesh(n2, ellipsoid(0.066, 0.072, 0.07, 14), mat.head), 0.8);
  b.fluffy(b.mesh(n3, ellipsoid(0.062, 0.068, 0.066, 14), mat.head), 0.7);
  const head = b.bone('head', n3, new Vector3(DIM.neckLen, 0, 0));
  const headParts = buildHead(b, head, mat);

  const wings = { L: buildWing(b, spine, 'L', mat), R: buildWing(b, spine, 'R', mat) };
  const legs = { L: buildLeg(b, pelvis, 'L', mat), R: buildLeg(b, pelvis, 'R', mat) };

  const tailBase = b.bone('tailBase', pelvis, DIM.tailBase);
  // Red tail coverts cover the quills.
  b.mesh(tailBase, ellipsoid(0.07, 0.022, 0.05), mat.tail, new Vector3(-0.035, 0, 0));
  const tailFeathers: Bone[] = [];
  const mid = (TAIL_COUNT - 1) / 2;
  for (let i = 0; i < TAIL_COUNT; i++) {
    const off = Math.abs(i - mid);
    // Central feathers lie on top and are slightly longer: a short, square tail.
    const f = b.bone(`tailFeather${i}`, tailBase, new Vector3(0, 0.006 - 0.003 * off, 0));
    const len = DIM.tailLen - 0.012 * off;
    const m = i % 2 === 0 ? mat.tail : mat.tailAlt;
    b.mesh(f, featherPlane(len, 0.06, 0, 0.74), m);
    b.mesh(f, featherPlane(len, 0.06, 0.74, 1), mat.tailTip);
    tailFeathers.push(f);
  }

  const dispose = (): void => {
    for (const g of b.geometries) g.dispose();
    disposeRigMaterials(mat);
    root.removeFromParent();
  };

  return {
    root,
    bones: b.bones,
    pelvis,
    spine,
    neck: [n1, n2, n3],
    head,
    upperBeak: headParts.upper,
    lowerBeak: headParts.lower,
    lids: headParts.lids,
    wings,
    legs,
    tailBase,
    tailFeathers,
    contour: b.contour,
    breathing,
    materials: mat,
    dispose,
  };
}
