/**
 * Turns the static bird model (one closed mesh of a grey parrot sitting on a dowel) into a skin
 * for the rig's skeleton: the dowel and the feet are cut away (the rig's own legs stand on the
 * real perch), and every remaining vertex is tied to the bones that carry it — body, the neck
 * chain, head, lower beak, tail.
 *
 * Coordinates here are the rig's axes in model units: x forward (the model's +Z), y up,
 * z to the bird's right (the model's -X). The landmarks were read off the model itself
 * (scripts/preview/model.html shows it on a grid) and agree with the ones the Jako project uses
 * for the same mesh (cut of the dowel, joint of the lower beak, eye, tail and wing roots); they
 * are positions on this one mesh, not measurements of a living bird.
 */
import { BufferGeometry, Float32BufferAttribute, Uint16BufferAttribute } from 'three';
import type { GlbMesh } from './glb';

/** Bones that carry skin, in the order of the skin indices. */
export const SKIN_BONES = ['pelvis', 'neck1', 'neck2', 'neck3', 'head', 'lowerBeak', 'tailBase'] as const;
const PELVIS = 0;
const NECK1 = 1;
const HEAD = 4;
const LOWER_BEAK = 5;
const TAIL = 6;

/** Order of the shape changes (morph targets) of the skin. */
export const MORPH_FLIGHT = { L: 0, R: 1 } as const;
export const MORPH_FLUFF = 2;
/** Across the middle of the body one side's shape for the open wing goes over into the other's (model units to each side). */
const SIDES_MEET = 0.05;

export const MODEL = {
  /** Body lengths per model unit: beak tip to tail tip of the model is about 2.2 units. */
  scale: 0.46,
  /** Top of the dowel between the feet: the point the rig stands on. */
  anchor: [0.07, -0.415] as [number, number],
  /** Where the neck leaves the shoulders, and the base of the skull. */
  neckBase: [0.34, 0.375] as [number, number],
  skullBase: [0.52, 0.66] as [number, number],
  tailRoot: [-0.31, -0.265] as [number, number],
  tailTip: [-0.86, -0.9] as [number, number],
  /**
   * Middle of the red feathers that show below the wing tips (mean of the vertices that are all tail,
   * x -0.6..-0.55): they hang steeper than the line from the tail's root to its tip.
   */
  tailMid: [-0.6, -0.56] as [number, number],
  /** Joint of the lower beak. */
  jaw: [0.67, 0.625] as [number, number],
  /** Centre of the right eye on the surface of the head, and its radius. */
  eye: [0.693, 0.758, 0.147] as [number, number, number],
  eyeRadius: 0.029,
  /** Root of the open right wing. */
  shoulder: [0.095, 0.314, 0.207] as [number, number, number],
  /** Dowel and feet: triangles whose centre lies below `cutY` and ahead of `cutX`. */
  cutY: -0.392,
  cutX: -0.104,
  /** How far the plumage stands off the body when fully fluffed up, model units. */
  fluffDepth: 0.04,
} as const;

function smooth(a: number, b: number, x: number): number {
  const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
  return t * t * (3 - 2 * t);
}

/** Position along the neck: 0 at the shoulders, 1 at the base of the skull (unclamped). */
export function neckParam(x: number, y: number): number {
  const dx = MODEL.skullBase[0] - MODEL.neckBase[0];
  const dy = MODEL.skullBase[1] - MODEL.neckBase[1];
  return ((x - MODEL.neckBase[0]) * dx + (y - MODEL.neckBase[1]) * dy) / (dx * dx + dy * dy);
}

/** Share of a point that belongs to the tail when no baked mask is at hand: a ramp past the tail's root. */
function tailShareByPlace(x: number, y: number): number {
  const dx = MODEL.tailTip[0] - MODEL.tailRoot[0];
  const dy = MODEL.tailTip[1] - MODEL.tailRoot[1];
  const along = ((x - MODEL.tailRoot[0]) * dx + (y - MODEL.tailRoot[1]) * dy) / Math.hypot(dx, dy);
  return smooth(-0.05, 0.22, along);
}

/**
 * How much of a point belongs to the lower beak (0..1). The model's beak is one closed surface,
 * so the lower half is picked by position alone: a soft box under and behind the hook.
 */
function lowerBeakShare(x: number, y: number): number {
  return smooth(0.64, 0.75, x) * (1 - smooth(0.8, 0.89, x)) * (1 - smooth(0.525, 0.64, y)) * smooth(0.375, 0.465, y);
}

/** Bone indices and weights of one point of the model (at most three bones). `tail`: its share of the tail. */
export function skinWeights(x: number, y: number, tail: number): Array<[number, number]> {
  if (tail >= 1) return [[TAIL, 1]];
  const rest = 1 - Math.max(0, tail);
  const out: Array<[number, number]> = tail > 0 ? [[TAIL, tail]] : [];
  const t = neckParam(x, y);
  if (t <= 0) {
    out.push([PELVIS, rest]);
  } else if (t >= 1) {
    const jaw = lowerBeakShare(x, y);
    out.push([HEAD, rest * (1 - jaw)]);
    if (jaw > 0) out.push([LOWER_BEAK, rest * jaw]);
  } else {
    // Four equal steps: body -> neck1 -> neck2 -> neck3 -> head.
    const f = t * 4;
    const i = Math.min(3, Math.floor(f));
    const k = f - i;
    out.push([i === 0 ? PELVIS : NECK1 + i - 1, rest * (1 - k)], [i === 3 ? HEAD : NECK1 + i, rest * k]);
  }
  return out;
}

/** Where the plumage can stand up (1) and where it cannot (0: beak and face, tail feathers, wing tips, the cut edge). */
export function fluffShare(x: number, y: number, tail: number): number {
  return (1 - smooth(0.58, 0.7, x)) * (1 - Math.min(1, Math.max(0, tail))) * smooth(-0.8, -0.45, x) * smooth(-0.4, -0.3, y);
}

/**
 * Per-vertex data baked for the same mesh in the Jako project (its bake_wing_fold.py): the
 * resting body with the breast smoothed, its normals, the move of every vertex that turns the
 * body with folded wings into a body in flight (the folded wings drawn into the flanks), the
 * normals of that body, and how much of the vertex is red tail. In the model's own axes, with
 * the origin on top of the dowel.
 */
export interface BakedBody {
  count: number;
  /** 13 numbers per vertex: rest xyz, normal xyz, flight move xyz, flight normal xyz, tail share. */
  data: Float32Array;
}

const BAKED_STRIDE = 13;
/** The baked positions have their origin on top of the dowel; the model file has it at the body's middle. */
const BAKED_ORIGIN_Y = 0.415;
const BAKED_ORIGIN_Z = -0.07;

export function readBakedBody(file: Uint8Array): BakedBody {
  const view = new DataView(file.buffer, file.byteOffset, file.byteLength);
  const count = view.getUint32(0, true);
  if (file.byteLength !== 4 + count * BAKED_STRIDE * 4) throw new Error('baked body: unexpected size');
  const data = new Float32Array(count * BAKED_STRIDE);
  for (let i = 0; i < data.length; i++) data[i] = view.getFloat32(4 + i * 4, true);
  return { count, data };
}

/**
 * The way out of the body at each vertex, the same for every vertex at the same place. The model
 * stores a place on a seam of its picture several times, each with a normal of its own: moved out
 * along those, the plumage tore open along the seams whenever it was raised, and the inside of
 * the model showed as white, black and red scratches (seen in close-ups, 22 December 2026).
 */
function outwardAt(P: Float32Array, N: Float32Array): Float32Array {
  const at = new Map<string, number[]>();
  for (let i = 0; i < P.length / 3; i++) {
    const key = `${Math.round((P[i * 3] as number) * 1e5)},${Math.round((P[i * 3 + 1] as number) * 1e5)},${Math.round((P[i * 3 + 2] as number) * 1e5)}`;
    const same = at.get(key);
    if (same) same.push(i);
    else at.set(key, [i]);
  }
  const out = new Float32Array(P.length);
  for (const same of at.values()) {
    let x = 0;
    let y = 0;
    let z = 0;
    for (const i of same) {
      x += N[i * 3] as number;
      y += N[i * 3 + 1] as number;
      z += N[i * 3 + 2] as number;
    }
    const l = Math.hypot(x, y, z) || 1;
    for (const i of same) out.set([x / l, y / l, z / l], i * 3);
  }
  return out;
}

export interface SkinGeometry {
  geometry: BufferGeometry;
  /** Vertices kept from the model. */
  vertices: number;
  triangles: number;
}

export function buildSkinGeometry(glb: GlbMesh, baked: BakedBody | null = null): SkinGeometry {
  const n = glb.position.length / 3;
  const b = baked && baked.count === n ? baked.data : null;
  // Model axes (X right-to-left, Y up, Z forward) -> rig axes (x forward, y up, z right).
  const P = new Float32Array(n * 3);
  const N = new Float32Array(n * 3);
  for (let i = 0; i < n; i++) {
    if (b) {
      const o = i * BAKED_STRIDE;
      P.set([(b[o + 2] as number) - BAKED_ORIGIN_Z, (b[o + 1] as number) - BAKED_ORIGIN_Y, -(b[o] as number)], i * 3);
      N.set([b[o + 5] as number, b[o + 4] as number, -(b[o + 3] as number)], i * 3);
    } else {
      P.set([glb.position[i * 3 + 2] as number, glb.position[i * 3 + 1] as number, -(glb.position[i * 3] as number)], i * 3);
      N.set([glb.normal[i * 3 + 2] as number, glb.normal[i * 3 + 1] as number, -(glb.normal[i * 3] as number)], i * 3);
    }
  }

  // The dowel and the feet go: the rig's own legs stand on the real perch.
  const used = new Uint8Array(n);
  const faces: number[] = [];
  for (let i = 0; i + 2 < glb.index.length; i += 3) {
    const a = glb.index[i] as number;
    const c = glb.index[i + 1] as number;
    const d = glb.index[i + 2] as number;
    const cx = ((P[a * 3] as number) + (P[c * 3] as number) + (P[d * 3] as number)) / 3;
    const cy = ((P[a * 3 + 1] as number) + (P[c * 3 + 1] as number) + (P[d * 3 + 1] as number)) / 3;
    if (cy < MODEL.cutY && cx > MODEL.cutX) continue;
    faces.push(a, c, d);
    used[a] = 1;
    used[c] = 1;
    used[d] = 1;
  }

  const remap = new Int32Array(n).fill(-1);
  const pos: number[] = [];
  const nor: number[] = [];
  const uv: number[] = [];
  const skinIndex: number[] = [];
  const skinWeight: number[] = [];
  const flightMove = { L: [] as number[], R: [] as number[] };
  const flightTurn = { L: [] as number[], R: [] as number[] };
  const outward: number[] = [];
  const out = outwardAt(P, N);
  const fluffMove: number[] = [];
  let kept = 0;
  for (let i = 0; i < n; i++) {
    if (!used[i]) continue;
    remap[i] = kept++;
    const x = P[i * 3] as number;
    const y = P[i * 3 + 1] as number;
    const z = P[i * 3 + 2] as number;
    const nx = N[i * 3] as number;
    const ny = N[i * 3 + 1] as number;
    const nz = N[i * 3 + 2] as number;
    pos.push(x, y, z);
    nor.push(nx, ny, nz);
    uv.push(glb.uv[i * 2] as number, glb.uv[i * 2 + 1] as number);
    const tail = b ? Math.min(1, Math.max(0, b[i * BAKED_STRIDE + 12] as number)) : tailShareByPlace(x, y);
    const w = skinWeights(x, y, tail);
    for (let k = 0; k < 4; k++) {
      skinIndex.push(w[k]?.[0] ?? 0);
      skinWeight.push(w[k]?.[1] ?? 0);
    }
    // Flight: the head and neck keep their shape.
    const body = b ? 1 - smooth(0, 1, neckParam(x, y)) : 0;
    const o = i * BAKED_STRIDE;
    // Each side is drawn in with its own wing; the two together are the whole shape.
    const right = smooth(-SIDES_MEET, SIDES_MEET, z);
    for (const side of ['L', 'R'] as const) {
      const own = body * (side === 'R' ? right : 1 - right);
      flightMove[side].push(b ? own * (b[o + 8] as number) : 0, b ? own * (b[o + 7] as number) : 0, b ? -own * (b[o + 6] as number) : 0);
      flightTurn[side].push(b ? own * ((b[o + 11] as number) - nx) : 0, b ? own * ((b[o + 10] as number) - ny) : 0, b ? own * (-(b[o + 9] as number) - nz) : 0);
    }
    const fluff = MODEL.fluffDepth * fluffShare(x, y, tail);
    const ox = out[i * 3] as number;
    const oy = out[i * 3 + 1] as number;
    const oz = out[i * 3 + 2] as number;
    fluffMove.push(ox * fluff, oy * fluff, oz * fluff);
    outward.push(ox, oy, oz);
  }
  const geometry = new BufferGeometry();
  geometry.setAttribute('position', new Float32BufferAttribute(pos, 3));
  geometry.setAttribute('normal', new Float32BufferAttribute(nor, 3));
  geometry.setAttribute('uv', new Float32BufferAttribute(uv, 2));
  geometry.setAttribute('skinIndex', new Uint16BufferAttribute(skinIndex, 4));
  geometry.setAttribute('skinWeight', new Float32BufferAttribute(skinWeight, 4));
  // Which way the plumage moves when it stands up (see outwardAt).
  geometry.setAttribute('outward', new Float32BufferAttribute(outward, 3));
  geometry.setIndex(faces.map((v) => remap[v] as number));
  // Shape changes are stored as moves from the resting shape (MORPH_FLIGHT, MORPH_FLUFF).
  geometry.morphTargetsRelative = true;
  geometry.morphAttributes.position = [new Float32BufferAttribute(flightMove.L, 3), new Float32BufferAttribute(flightMove.R, 3), new Float32BufferAttribute(fluffMove, 3)];
  geometry.morphAttributes.normal = [new Float32BufferAttribute(flightTurn.L, 3), new Float32BufferAttribute(flightTurn.R, 3), new Float32BufferAttribute(new Float32Array(kept * 3), 3)];
  return { geometry, vertices: kept, triangles: faces.length / 3 };
}
