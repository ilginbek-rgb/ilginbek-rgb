/**
 * Preening as it is drawn: the beak goes into the plumage and the feathers there stand up.
 *
 * The core says which part of its plumage the bird is busy with and for how long (`PreenContact`).
 * Here, on the drawn body: the neck unfolds and turns until the tip of the beak is under the
 * feathers of that part (see preenNeck.ts), the beak goes in at the root of a feather and is drawn
 * along it towards its tip, again and again, and the feathers of the place stand up one by one:
 * raised by the bird's own feather muscles around the beak, and lifted by the beak where it is
 * under them. When the beak leaves, they lie down again.
 *
 * Until 22 December 2026 only fixed angles of the head were drawn: the beak ended up to 16 mm in
 * front of the breast, whichever part of the plumage the bird was busy with.
 *
 * What it should look like was taken from photographs of preening parrots (Wikimedia Commons:
 * "Preening psittacus erithacus parrot", "Ara chloropterus -preening-6a", "African Grey Parrot,
 * peeking out from under its wing"): the beak out of sight in the feathers, the feathers around
 * it standing apart in rows with dark gaps between them, the neck long. The sizes are judged by eye.
 */
import { BufferAttribute, BufferGeometry, DynamicDrawUsage, Matrix3, Matrix4, Mesh, Quaternion, Vector2, Vector3 } from 'three';
import type { Bone, IUniform, MeshStandardMaterial, Object3D } from 'three';
import type { PreenContact } from '../../core/types';
import { MODEL, SKIN_BONES, fluffShare } from './modelSkin';
import { PreenNeck, neckAnswer } from './preenNeck';
import type { HeadBall, NeckAnswer, NeckRest } from './preenNeck';
import { clamp, lerp, smoothstep, springStep } from './pose';
import type { Spring } from './pose';

type V3 = readonly [number, number, number];

/** Places the beak goes to in each part of the plumage, model units, on the bird's right side. */
const SPOTS: ReadonlyArray<readonly V3[]> = [
  // breast
  [[0.47, 0.14, 0.07], [0.45, 0.06, 0.12], [0.49, 0.17, 0.02], [0.43, 0.01, 0.05]],
  // wing: the coverts of the shoulder and the wing's edge
  [[0.13, 0.22, 0.39], [0.2, 0.27, 0.38], [0.05, 0.16, 0.39], [0.1, 0.3, 0.36]],
  // back
  [[-0.08, 0.43, 0.1], [0.0, 0.48, 0.12], [-0.15, 0.36, 0.12], [-0.05, 0.44, 0.17]],
  // flank, in front of the wing's edge
  [[0.33, 0.04, 0.29], [0.36, 0.1, 0.27], [0.3, -0.02, 0.3], [0.38, 0.05, 0.22]],
];

/** One draw of the beak along a feather, s, and how its time is shared out. */
const DRAW_S = 0.95;
const DRAW_IN = 0.2;
const DRAW_OUT = 0.82;
/** How deep the tip goes in, and how far it is drawn along the feather, model units. */
const DEPTH = 0.105;
const DEPTH_END = 0.72;
const DRAW_LEN = 0.1;
/** The body's surface is read over a patch this wide, so the beak's way along it has no steps. */
const SETTLE_R = 0.045;
/** The beak's quick small bites while it is drawn along (rad/s; the lower beak moves in the core's pose at the same pace). */
const NIBBLE_OMEGA = 22;
const NIBBLE_LEN = 0.006;

const CONTACT_OMEGA = 8.5;
/**
 * The beak leaves a part more slowly than it comes to the next, and the head is on its way there
 * before the old posture has quite faded (`LET_GO`: the share of it left by then). With one pace for
 * both and 0.06, the beak of a living bird went up to 0.060 body lengths in a frame of 1/60 s
 * (band 0.05) and was late at the next part; now 0.042 (22 December 2026).
 */
const LEAVE_OMEGA = 6.5;
const GOAL_OMEGA = 17;
const LET_GO = 0.25;
/** Search steps on taking up a new part, and from frame to frame. */
const ROUNDS_NEW = 40;
const ROUNDS_ON = 3;
const FOLLOW_RATE = 20;
/** How far the beak points into the plumage, and how far along the feathers. */
const INTO = 0.72;
const ALONG = 0.69;

/** Feathers drawn one by one: spacing of their roots, their size, how far from the beak they reach. */
const FEATHER_SPACING = 0.037;
const FEATHER_LEN: readonly number[] = [0.115, 0.14, 0.13, 0.12];
const FEATHER_HALF_WIDTH = 0.4;
const FIELD_R = 0.27;
const ROWS = 7;
const COLS = 3;
/** How far the picture between a feather's corners may lie from where the body has it (share of the picture's width). */
const PICTURE_SLACK = 0.009;
/** Raised by the bird's own feather muscles, rad at the beak; and at most when the beak lifts them. */
const ERECT = 0.75;
const LIFT_MAX = 1.35;
const FEATHER_OMEGA = 13;
/** The plumage swells where its feathers stand up, model units. */
export const SWELL = 0.035;

export interface PlumageUniforms {
  uPreenAt: IUniform<Vector3>;
  uPreenK: IUniform<number>;
}

export function plumageUniforms(): PlumageUniforms {
  return { uPreenAt: { value: new Vector3() }, uPreenK: { value: 0 } };
}

const PATCHED = new WeakSet<object>();

/**
 * The model's own surface around the beak: it swells a little and lies in the shade of the
 * feathers standing over it. Works on the resting shape, so it goes along with every pose.
 */
export function shadePlumage(material: MeshStandardMaterial, u: PlumageUniforms): void {
  if (PATCHED.has(material)) return;
  PATCHED.add(material);
  const before = material.onBeforeCompile;
  material.onBeforeCompile = (shader, renderer) => {
    before.call(material, shader, renderer);
    shader.uniforms.uPreenAt = u.uPreenAt;
    shader.uniforms.uPreenK = u.uPreenK;
    shader.vertexShader = shader.vertexShader
      .replace('#include <common>', '#include <common>\nuniform vec3 uPreenAt;\nuniform float uPreenK;\nattribute vec3 outward;\nvarying float vPreen;')
      .replace(
        '#include <begin_vertex>',
        `#include <begin_vertex>
  {
    float d = distance(position, uPreenAt) / ${FIELD_R.toFixed(3)};
    vPreen = uPreenK * exp(-3.0 * d * d);
    transformed += outward * ${SWELL.toFixed(4)} * vPreen * step(position.x, 0.56);
  }`,
      );
    shader.fragmentShader = shader.fragmentShader
      .replace('#include <common>', '#include <common>\nvarying float vPreen;')
      .replace('#include <color_fragment>', '#include <color_fragment>\n  diffuseColor.rgb *= 1.0 - 0.42 * smoothstep(0.12, 0.85, vPreen);');
  };
  material.customProgramCacheKey = () => 'preen';
  material.needsUpdate = true;
}

/** 0..1, always the same for the same two numbers (which feather, which draw). */
function mark(a: number, b: number): number {
  const s = Math.sin(a * 127.1 + b * 311.7) * 43758.5453;
  return s - Math.floor(s);
}

interface Spot {
  at: Vector3;
  n: Vector3;
  /** Along the feathers, from root to tip. */
  flow: Vector3;
  fluff: number;
}

interface Feather {
  root: Vector3;
  n: Vector3;
  flow: Vector3;
  hinge: Vector3;
  /** Lying flat: ROWS x COLS points relative to the root, model units. */
  flat: Float32Array;
  len: number;
  half: number;
  fluff: number;
  lift: Spring;
  jitter: number;
}

interface Field {
  mesh: Mesh;
  feathers: Feather[];
  position: BufferAttribute;
  normal: BufferAttribute;
}

/** What the rig hands over when the model is put on the skeleton. */
export interface PreenBody {
  geometry: BufferGeometry;
  material: MeshStandardMaterial;
  /** Model axes and units -> the frame of the first neck joint's parent, and -> the head's frame. */
  toParent: Matrix4;
  toHead: Matrix4;
  parent: Object3D;
  neck: readonly [Bone, Bone, Bone];
  head: Bone;
  rest: NeckRest;
}

const v1 = new Vector3();
const v2 = new Vector3();
const v3 = new Vector3();
const v4 = new Vector3();
const e1 = new Vector3();
const e2 = new Vector3();
const uvAt = new Vector2();

/** The tip of the upper beak, and places on the beak and face with their radius: model units. */
const BEAK_TIP: V3 = [0.867, 0.459, 0];
const BEAK_BALLS: ReadonlyArray<readonly [number, number, number, number]> = [
  [0.867, 0.47, 0, 0.02],
  [0.875, 0.52, 0, 0.04],
  [0.86, 0.58, 0, 0.055],
  [0.8, 0.56, 0, 0.055],
];
/** The skull and the face: they stay out of the body (the beak alone goes in). */
const SKULL_BALLS: ReadonlyArray<readonly [number, number, number, number]> = [
  [0.6, 0.72, 0, 0.15],
  [0.74, 0.7, 0, 0.1],
];

export class Preen {
  readonly uniforms = plumageUniforms();
  private readonly toModel = new Matrix4();
  private readonly headToModel = new Matrix4();
  private readonly unit: number;
  private readonly turnN = new Matrix3();
  private readonly neck: PreenNeck;
  private readonly answer = neckAnswer();
  private readonly shown = neckAnswer();
  /** The posture the beak has just left, and how much of it is still there. */
  private readonly before = neckAnswer();
  private readonly left: Spring = { x: 0, v: 0 };
  private readonly beak: Array<{ at: Vector3; r: number }>;
  /** Vertices only the body carries. */
  private readonly bodyVertex: number[] = [];
  private readonly spots = new Map<string, Spot[]>();
  private readonly fields = new Map<string, Field>();
  private chart: Int32Array | null = null;
  private triOfVertex: Array<number[] | undefined> | null = null;
  private held: { tract: number; side: 1 | -1 } | null = null;
  private last: PreenContact | null = null;
  private readonly w: Spring = { x: 0, v: 0 };
  private readonly goal = [{ x: 0, v: 0 }, { x: 0, v: 0 }, { x: 0, v: 0 }] as [Spring, Spring, Spring];
  private fresh = true;
  private readonly tipM = new Vector3();
  private time = 0;

  constructor(private readonly b: PreenBody) {
    const g = b.geometry;
    this.toModel.copy(b.toParent).invert();
    this.unit = new Vector3().setFromMatrixScale(b.toParent).x;
    this.turnN.setFromMatrix4(b.toParent);
    const pos = g.getAttribute('position');
    const nor = g.getAttribute('normal');
    const index = g.getAttribute('skinIndex');
    const weight = g.getAttribute('skinWeight');
    const pelvis = SKIN_BONES.indexOf('pelvis');
    for (let i = 0; i < pos.count; i++) {
      let w = 0;
      for (let k = 0; k < 4; k++) if (index.getComponent(i, k) === pelvis) w += weight.getComponent(i, k);
      if (w > 0.97) this.bodyVertex.push(i);
    }
    const points: number[] = [];
    for (let k = 0; k < this.bodyVertex.length; k += 3) {
      const i = this.bodyVertex[k] as number;
      v1.fromBufferAttribute(pos as BufferAttribute, i).applyMatrix4(b.toParent);
      v2.fromBufferAttribute(nor as BufferAttribute, i).transformDirection(b.toParent);
      points.push(v1.x, v1.y, v1.z, v2.x, v2.y, v2.z);
    }
    const inHead = (p: readonly number[]): Vector3 => new Vector3(p[0] as number, p[1] as number, p[2] as number).applyMatrix4(b.toHead);
    const balls: HeadBall[] = SKULL_BALLS.map((s) => ({ at: inHead(s), r: s[3] * this.unit }));
    this.beak = BEAK_BALLS.map((s) => ({ at: inHead(s), r: s[3] }));
    this.neck = new PreenNeck(b.rest, inHead(BEAK_TIP), new Vector3(0, 1, 0).transformDirection(b.toHead), balls, Float32Array.from(points));
    shadePlumage(b.material, this.uniforms);
  }

  /** How much of the neck's posture is the reach into the plumage now (0..1). */
  get share(): number {
    return clamp(this.w.x, 0, 1);
  }

  /** Where the tip of the beak is meant to be now, model units (for tests). */
  get aim(): Vector3 {
    return v4.set(this.goal[0].x, this.goal[1].x, this.goal[2].x).applyMatrix4(this.toModel);
  }

  /** After the neck and head are posed: turn them into the reach, by its share. `fluff` 0..1. */
  update(asked: PreenContact | undefined, fluff: number, dt: number): void {
    this.time += dt;
    const c = asked ?? null;
    const same = c !== null && this.held !== null && this.held.tract === c.tract && this.held.side === c.side;
    if (c && !same && this.w.x < LET_GO) {
      this.held = { tract: c.tract, side: c.side };
      this.fresh = true;
      // What is left of the posture before fades on its own, so the head does not jump to the new one.
      for (let i = 0; i < 4; i++) (this.before.turn[i] as Quaternion).copy(this.shown.turn[i] as Quaternion);
      this.before.stretch = this.shown.stretch;
      this.left.x = this.w.x;
      this.left.v = this.w.v;
      this.w.x = 0;
      this.w.v = 0;
    }
    const on = c !== null && this.held !== null && this.held.tract === c.tract && this.held.side === c.side;
    // The same part again: the beak stays in the plumage and goes on to the next feather.
    const want = on ? (this.w.x > 0.5 ? 1 : c.k) : 0;
    if (on) this.last = c;
    springStep(this.w, want, on ? CONTACT_OMEGA : LEAVE_OMEGA, dt);
    const w = this.share;
    springStep(this.left, 0, LEAVE_OMEGA, dt);
    if (this.left.x > 1e-4) this.turnNeck(this.before, this.left.x);
    if (this.held && this.last && (w > 1e-3 || on)) this.reach(this.held, this.last, fluff, w, dt);
    if (this.held && w <= 1e-3 && !on) this.held = null;
    this.feathers(w, fluff, dt);
  }

  private reach(part: { tract: number; side: 1 | -1 }, c: PreenContact, fluff: number, w: number, dt: number): void {
    const spots = this.spotsOf(part.tract, part.side);
    const spot = spots[Math.floor(mark(c.n, part.tract) * spots.length) % spots.length] as Spot;
    // One draw after another: in at the root, along the feather, out near its tip.
    const at = Math.max(0, c.t) / DRAW_S;
    const draw = Math.floor(at);
    const f = at - draw;
    const along = smoothstep(DRAW_IN, DRAW_OUT, f) - 0.35;
    const back = smoothstep(DRAW_OUT, 1, f);
    // Deepest at the root; at the feather's end it is still under the plumage, and goes on to the next from there.
    const depth = DEPTH * (f < DRAW_IN ? lerp(DEPTH_END, 1, smoothstep(0, DRAW_IN, f)) : lerp(1, DEPTH_END, smoothstep(DRAW_IN, 1, f)));
    const across = 0.07 * (mark(c.n * 17 + draw, 3) - 0.5) * (1 - back) + 0.07 * (mark(c.n * 17 + draw + 1, 3) - 0.5) * back;
    const nibble = NIBBLE_LEN * Math.sin(c.t * NIBBLE_OMEGA);
    v1.crossVectors(spot.n, spot.flow);
    v2.copy(spot.at)
      .addScaledVector(spot.flow, DRAW_LEN * along * (1 - back) - DRAW_LEN * 0.35 * back + nibble)
      .addScaledVector(v1, across);
    // The feather lies on the body's curve, not on a plane through its root: down to the surface there, and under it.
    this.settle(v2, v3);
    v2.addScaledVector(v3, MODEL.fluffDepth * spot.fluff * fluff + SWELL * w - depth).applyMatrix4(this.b.toParent);
    const goal = this.goal;
    if (this.fresh) {
      goal[0].x = v2.x;
      goal[1].x = v2.y;
      goal[2].x = v2.z;
      for (const s of goal) s.v = 0;
    } else {
      springStep(goal[0], v2.x, GOAL_OMEGA, dt);
      springStep(goal[1], v2.y, GOAL_OMEGA, dt);
      springStep(goal[2], v2.z, GOAL_OMEGA, dt);
    }
    // Into the plumage and along the lie of the feathers, the crown away from the body: as in the
    // photographs, on the back and the wing as well as on the breast.
    const to = {
      tip: v4.set(goal[0].x, goal[1].x, goal[2].x),
      into: v3.copy(spot.n).multiplyScalar(-INTO).addScaledVector(spot.flow, ALONG).transformDirection(this.b.toParent),
      crown: v2.copy(spot.n).multiplyScalar(ALONG).addScaledVector(spot.flow, INTO).transformDirection(this.b.toParent),
    };
    if (this.fresh) this.neck.find(to, ROUNDS_NEW, this.answer);
    else this.neck.solve(to, ROUNDS_ON, this.answer);
    const follow = this.fresh ? 1 : 1 - Math.exp(-FOLLOW_RATE * dt);
    for (let i = 0; i < 4; i++) (this.shown.turn[i] as Quaternion).slerp(this.answer.turn[i] as Quaternion, follow);
    this.shown.stretch += (this.answer.stretch - this.shown.stretch) * follow;
    this.fresh = false;
    this.turnNeck(this.shown, w);
  }

  /** Turn the posed neck and head by a share towards a posture, and draw the neck out by as much. */
  private turnNeck(to: NeckAnswer, share: number): void {
    const drawn = 1 + to.stretch * share;
    [...this.b.neck, this.b.head].forEach((bone, i) => {
      bone.quaternion.slerp(to.turn[i] as Quaternion, share);
      // Only along the neck: its place across the body is not set anew each frame.
      if (i > 0) bone.position.set(bone.position.x * drawn, bone.position.y * drawn, bone.position.z);
    });
  }

  private spotsOf(tract: number, side: 1 | -1): Spot[] {
    const key = `${tract}:${side}`;
    let spots = this.spots.get(key);
    if (!spots) {
      // side 1 = the bird's left (the model's z points to its right).
      spots = (SPOTS[tract] ?? (SPOTS[0] as readonly V3[])).map(([x, y, z]) => this.spotAt(x, y, -side * z));
      this.spots.set(key, spots);
    }
    return spots;
  }

  /** The place on the body's surface nearest to a point: where, which way is out, which way the feathers lie. */
  private spotAt(x: number, y: number, z: number): Spot {
    const pos = this.b.geometry.getAttribute('position');
    const nor = this.b.geometry.getAttribute('normal');
    let best = Infinity;
    let at = this.bodyVertex[0] as number;
    for (const i of this.bodyVertex) {
      const d = (pos.getX(i) - x) ** 2 + (pos.getY(i) - y) ** 2 + (pos.getZ(i) - z) ** 2;
      if (d < best) {
        best = d;
        at = i;
      }
    }
    const n = new Vector3().fromBufferAttribute(nor as BufferAttribute, at).normalize();
    return { at: new Vector3().fromBufferAttribute(pos as BufferAttribute, at), n, flow: lie(n), fluff: fluffShare(pos.getX(at), pos.getY(at), 0) };
  }

  /** Move a point near the body along the way out until it lies on the body's surface; `out`: the way out there. */
  private settle(p: Vector3, out: Vector3): void {
    const pos = this.b.geometry.getAttribute('position');
    const way = this.b.geometry.getAttribute('outward');
    let sum = 0;
    let high = 0;
    out.set(0, 0, 0);
    for (const i of this.bodyVertex) {
      const dx = p.x - pos.getX(i);
      const dy = p.y - pos.getY(i);
      const dz = p.z - pos.getZ(i);
      const d = dx * dx + dy * dy + dz * dz;
      if (d > 9 * SETTLE_R * SETTLE_R) continue;
      const k = Math.exp(-d / (SETTLE_R * SETTLE_R)) + 1e-9;
      const x = way.getX(i);
      const y = way.getY(i);
      const z = way.getZ(i);
      sum += k;
      high += k * (dx * x + dy * y + dz * z);
      out.x += k * x;
      out.y += k * y;
      out.z += k * z;
    }
    if (sum === 0) return;
    out.normalize();
    p.addScaledVector(out, -high / sum);
  }

  /* -------------------------------------------------------------- */

  private feathers(w: number, fluff: number, dt: number): void {
    const u = this.uniforms;
    if (this.held && this.last) {
      const key = `${this.held.tract}:${this.held.side}`;
      if (!this.fields.has(key) && w > 0.02) this.fields.set(key, this.grow(this.held.tract, this.held.side));
      // The beak as it is drawn now, in the model's resting frame.
      this.b.head.updateWorldMatrix(true, false);
      this.b.parent.updateWorldMatrix(true, false);
      this.headToModel.copy(this.b.parent.matrixWorld).invert().multiply(this.b.head.matrixWorld).premultiply(this.toModel);
      this.tipM.copy((this.beak[0] as { at: Vector3 }).at).applyMatrix4(this.headToModel);
      u.uPreenAt.value.copy(this.tipM);
    }
    const near = this.held ? smoothstep(0.35, 0.95, w) : 0;
    u.uPreenK.value = near;
    for (const [key, field] of this.fields) {
      const mine = this.held !== null && key === `${this.held.tract}:${this.held.side}`;
      let up = 0;
      for (const f of field.feathers) {
        const want = mine ? this.wanted(f, near) : 0;
        springStep(f.lift, want, FEATHER_OMEGA, dt);
        up = Math.max(up, f.lift.x);
      }
      field.mesh.visible = up > 0.03;
      if (field.mesh.visible) this.lay(field, mine ? near : 0, fluff);
    }
  }

  /** How far a feather stands up now: by the bird's own muscles around the beak, and by the beak under it. */
  private wanted(f: Feather, near: number): number {
    if (near <= 0) return 0;
    const d = v1.copy(this.tipM).sub(f.root).length() / FIELD_R;
    let want = near * ERECT * Math.exp(-2.2 * d * d) * (0.45 + 1.1 * f.jitter);
    for (const ball of this.beak) {
      v1.copy(ball.at).applyMatrix4(this.headToModel).sub(f.root);
      const a = v1.dot(f.flow);
      const h = v1.dot(f.n) + ball.r;
      const side = Math.abs(v1.dot(f.hinge));
      if (h <= 0 || a <= 0 || Math.hypot(a, h) > f.len + ball.r) continue;
      const beside = 1 - smoothstep(f.half * 0.6, f.half + ball.r, side);
      want = Math.max(want, near * beside * Math.min(LIFT_MAX, Math.atan2(h, a)));
    }
    return want;
  }

  /** Put the feathers of a field where they are now. */
  private lay(field: Field, near: number, fluff: number): void {
    const p = field.position.array as Float32Array;
    const nn = field.normal.array as Float32Array;
    let o = 0;
    for (const f of field.feathers) {
      const angle = f.lift.x;
      const shown = angle > 0.02 ? 1 : 0;
      const d = v1.copy(f.root).distanceTo(this.uniforms.uPreenAt.value) / FIELD_R;
      const out = MODEL.fluffDepth * f.fluff * fluff + SWELL * near * Math.exp(-3 * d * d) + 0.002 + 0.002 * f.jitter;
      for (let r = 0; r < ROWS; r++) {
        // The free end bends back a little under its own weight: the feather is a curve, not a board.
        const s = r / (ROWS - 1);
        const a = angle * (1 - 0.28 * s);
        const cos = Math.cos(a);
        const sin = Math.sin(a);
        for (let c = 0; c < COLS; c++) {
          const k = (r * COLS + c) * 3;
          v2.set(f.flat[k] as number, f.flat[k + 1] as number, f.flat[k + 2] as number);
          const x = v2.dot(f.flow);
          const y = v2.dot(f.n);
          const z = v2.dot(f.hinge);
          v3.copy(f.root)
            .addScaledVector(f.flow, (x * cos - y * sin) * shown)
            .addScaledVector(f.n, (x * sin + y * cos) * shown + out - (c === 1 ? 0 : 0.012 * s * Math.min(1, angle * 2)))
            .addScaledVector(f.hinge, z * shown)
            .applyMatrix4(this.b.toParent);
          p[o] = v3.x;
          p[o + 1] = v3.y;
          p[o + 2] = v3.z;
          v3.copy(f.n).multiplyScalar(cos).addScaledVector(f.flow, -sin).addScaledVector(f.hinge, (c - 1) * 0.35).transformDirection(this.b.toParent);
          nn[o] = v3.x;
          nn[o + 1] = v3.y;
          nn[o + 2] = v3.z;
          o += 3;
        }
      }
    }
    field.position.needsUpdate = true;
    field.normal.needsUpdate = true;
  }

  /** Cut the feathers of a part of the plumage out of the model's own surface, picture and all. */
  private grow(tract: number, side: 1 | -1): Field {
    const g = this.b.geometry;
    const pos = g.getAttribute('position') as BufferAttribute;
    const nor = g.getAttribute('normal') as BufferAttribute;
    const uv = g.getAttribute('uv') as BufferAttribute;
    this.charts();
    const spots = this.spotsOf(tract, side);
    const reach = FIELD_R * 1.05;
    const around = this.bodyVertex.filter((i) => spots.some((s) => v1.fromBufferAttribute(pos, i).distanceTo(s.at) < reach));
    const roots: number[] = [];
    // Spread evenly, in an order that does not depend on how the mesh is stored.
    const order = [...around].sort((a, b) => mark(a, 1) - mark(b, 1));
    for (const i of order) {
      v1.fromBufferAttribute(pos, i);
      if (roots.every((r) => v2.fromBufferAttribute(pos, r).distanceTo(v1) > FEATHER_SPACING)) roots.push(i);
    }
    const len = FEATHER_LEN[tract] ?? 0.11;
    const wide = this.bodyVertex.filter((i) => spots.some((s) => v1.fromBufferAttribute(pos, i).distanceTo(s.at) < reach + len * 1.3));
    const feathers: Feather[] = [];
    const uvs: number[] = [];
    const colours: number[] = [];
    for (const i of roots) {
      const n = new Vector3().fromBufferAttribute(nor, i).normalize();
      const flow = lie(n);
      const hinge = new Vector3().crossVectors(n, flow).normalize();
      const root = new Vector3().fromBufferAttribute(pos, i);
      const jitter = mark(i, 2);
      const l = len * (0.85 + 0.3 * jitter);
      const half = l * FEATHER_HALF_WIDTH;
      const flat = new Float32Array(ROWS * COLS * 3);
      const mine: number[] = [];
      let whole = true;
      for (let r = 0; r < ROWS && whole; r++) {
        const s = r / (ROWS - 1);
        const width = half * FEATHER_OUTLINE[r]!;
        for (let c = 0; c < COLS && whole; c++) {
          v3.copy(root).addScaledVector(flow, l * s * (c === 1 ? 1 : 0.93)).addScaledVector(hinge, (c - 1) * width);
          if (!this.onSurface(v3, i, wide, uvAt)) whole = false;
          v3.sub(root);
          flat.set([v3.x, v3.y, v3.z], (r * COLS + c) * 3);
          mine.push(uvAt.x, uvAt.y);
        }
      }
      // Between its corners the picture must run on as on the body: a piece with a bay in its edge
      // would show the colour of what lies in the bay (a red feather on the grey back).
      for (let r = 0; r + 1 < ROWS && whole; r++) {
        for (let c = 0; c + 1 < COLS && whole; c++) {
          const corners = [r * COLS + c, r * COLS + c + 1, (r + 1) * COLS + c, (r + 1) * COLS + c + 1];
          let u = 0;
          let v = 0;
          v3.set(0, 0, 0);
          for (const k of corners) {
            v3.x += (flat[k * 3] as number) / 4;
            v3.y += (flat[k * 3 + 1] as number) / 4;
            v3.z += (flat[k * 3 + 2] as number) / 4;
            u += (mine[k * 2] as number) / 4;
            v += (mine[k * 2 + 1] as number) / 4;
          }
          v3.add(root);
          if (!this.onSurface(v3, i, wide, uvAt) || Math.hypot(uvAt.x - u, uvAt.y - v) > PICTURE_SLACK) whole = false;
        }
      }
      if (!whole) continue;
      feathers.push({ root, n, flow, hinge, flat, len: l, half, fluff: fluffShare(root.x, root.y, 0), lift: { x: 0, v: 0 }, jitter });
      uvs.push(...mine);
      for (let r = 0; r < ROWS; r++) {
        const s = r / (ROWS - 1);
        // Dark where the feather comes out from under the one above it, a paler rim at its end.
        const shade = (0.42 + 0.58 * smoothstep(0.35, 0.9, s) + 0.14 * smoothstep(0.86, 1, s)) * (0.9 + 0.2 * jitter);
        for (let c = 0; c < COLS; c++) {
          const t = shade * (c === 1 ? 0.97 : 1.05);
          colours.push(t, t, t);
        }
      }
    }
    const tris: number[] = [];
    feathers.forEach((_f, k) => {
      const base = k * ROWS * COLS;
      for (let r = 0; r + 1 < ROWS; r++) {
        for (let c = 0; c + 1 < COLS; c++) {
          const a = base + r * COLS + c;
          tris.push(a, a + COLS, a + 1, a + 1, a + COLS, a + COLS + 1);
        }
      }
    });
    const geometry = new BufferGeometry();
    const count = feathers.length * ROWS * COLS;
    const position = new BufferAttribute(new Float32Array(count * 3), 3).setUsage(DynamicDrawUsage);
    const normal = new BufferAttribute(new Float32Array(count * 3), 3).setUsage(DynamicDrawUsage);
    geometry.setAttribute('position', position);
    geometry.setAttribute('normal', normal);
    geometry.setAttribute('uv', new BufferAttribute(Float32Array.from(uvs), 2));
    geometry.setAttribute('color', new BufferAttribute(Float32Array.from(colours), 3));
    geometry.setIndex(tris);
    const material = this.b.material.clone();
    material.vertexColors = true;
    material.color = this.b.material.color;
    material.onBeforeCompile = () => undefined;
    material.customProgramCacheKey = () => 'preenFeather';
    const mesh = new Mesh(geometry, material);
    mesh.name = 'preenFeathers';
    mesh.frustumCulled = false;
    mesh.visible = false;
    this.b.parent.add(mesh);
    return { mesh, feathers, position, normal };
  }

  /** Which connected piece of the model's picture each vertex belongs to, and the triangles at each vertex. */
  private charts(): void {
    if (this.chart) return;
    const index = this.b.geometry.getIndex() as BufferAttribute;
    const n = this.b.geometry.getAttribute('position').count;
    const up = new Int32Array(n).map((_, i) => i);
    const top = (i: number): number => {
      let r = i;
      while (up[r] !== r) r = up[r] as number;
      while (up[i] !== r) {
        const next = up[i] as number;
        up[i] = r;
        i = next;
      }
      return r;
    };
    const tri: Array<number[] | undefined> = new Array<number[] | undefined>(n);
    for (let k = 0; k < index.count; k += 3) {
      const a = index.getX(k);
      const b = index.getX(k + 1);
      const c = index.getX(k + 2);
      up[top(a)] = top(b);
      up[top(b)] = top(c);
      for (const i of [a, b, c]) (tri[i] ??= []).push(k);
    }
    this.chart = new Int32Array(n).map((_, i) => top(i));
    this.triOfVertex = tri;
  }

  /**
   * Put `p` on the model's surface near it, within the piece of the picture that vertex `from`
   * belongs to, and read the picture's coordinates there. False if that piece does not reach there.
   */
  private onSurface(p: Vector3, from: number, among: readonly number[], uvOut: Vector2): boolean {
    const g = this.b.geometry;
    const pos = g.getAttribute('position') as BufferAttribute;
    const uv = g.getAttribute('uv') as BufferAttribute;
    const index = g.getIndex() as BufferAttribute;
    const chart = this.chart as Int32Array;
    const mine = chart[from];
    let best = Infinity;
    let at = -1;
    for (const i of among) {
      if (chart[i] !== mine) continue;
      const d = (pos.getX(i) - p.x) ** 2 + (pos.getY(i) - p.y) ** 2 + (pos.getZ(i) - p.z) ** 2;
      if (d < best) {
        best = d;
        at = i;
      }
    }
    if (at < 0) return false;
    let off = Infinity;
    const hit = new Vector3();
    for (const k of (this.triOfVertex as Array<number[] | undefined>)[at] ?? []) {
      const a = index.getX(k);
      const b = index.getX(k + 1);
      const c = index.getX(k + 2);
      v1.fromBufferAttribute(pos, a);
      e1.fromBufferAttribute(pos, b).sub(v1);
      e2.fromBufferAttribute(pos, c).sub(v1);
      v2.copy(p).sub(v1);
      const d00 = e1.dot(e1);
      const d01 = e1.dot(e2);
      const d11 = e2.dot(e2);
      const d20 = v2.dot(e1);
      const d21 = v2.dot(e2);
      const den = d00 * d11 - d01 * d01;
      if (Math.abs(den) < 1e-14) continue;
      let s = Math.max(0, (d11 * d20 - d01 * d21) / den);
      let t = Math.max(0, (d00 * d21 - d01 * d20) / den);
      if (s + t > 1) {
        const sum = s + t;
        s /= sum;
        t /= sum;
      }
      v2.copy(v1).addScaledVector(e1, s).addScaledVector(e2, t);
      const d = v2.distanceTo(p);
      if (d < off) {
        off = d;
        hit.copy(v2);
        uvOut.set(
          uv.getX(a) + s * (uv.getX(b) - uv.getX(a)) + t * (uv.getX(c) - uv.getX(a)),
          uv.getY(a) + s * (uv.getY(b) - uv.getY(a)) + t * (uv.getY(c) - uv.getY(a)),
        );
      }
    }
    // Where the piece ends a little short, the picture is carried on past its edge.
    if (off > 0.06) return false;
    if (off < 0.03) p.copy(hit);
    return true;
  }

  dispose(): void {
    for (const f of this.fields.values()) {
      f.mesh.removeFromParent();
      f.mesh.geometry.dispose();
      (f.mesh.material as MeshStandardMaterial).dispose();
    }
    this.fields.clear();
  }
}

/** Half width of a feather from its root to its rounded tip, share of its widest. */
const FEATHER_OUTLINE: readonly number[] = [0.4, 0.72, 0.92, 1, 0.97, 0.78, 0.36];

/** The way the feathers lie on a surface that faces `n`: back and down, towards the tail. */
function lie(n: Vector3): Vector3 {
  const f = new Vector3(MODEL.tailTip[0] - MODEL.tailRoot[0], MODEL.tailTip[1] - MODEL.tailRoot[1], 0).normalize();
  f.addScaledVector(n, -f.dot(n));
  return f.lengthSq() < 1e-6 ? new Vector3(-1, 0, 0) : f.normalize();
}
