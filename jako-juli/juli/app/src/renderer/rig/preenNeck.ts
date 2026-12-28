/**
 * The neck of a preening bird: brings the tip of the beak to a place in the bird's own plumage.
 *
 * The core says which part of the plumage the bird is busy with; where the feathers of that part
 * are is a matter of the drawn body. The three joints of the neck and the joint of the skull are
 * solved together so that the tip lies at the place asked for, the beak points into the plumage,
 * and the head stays outside the body (a damped least-squares search, started where the last
 * answer ended). The neck is drawn out as far as it needs to: a grey parrot's neck is folded
 * under its feathers and unfolds when the bird turns to its own back (photograph "Preening
 * psittacus erithacus parrot", Wikimedia Commons). Nothing here chooses anything.
 *
 * All coordinates are in the frame of the first neck joint's parent, in bird units.
 */
import { Quaternion, Vector3 } from 'three';

/** The joints between the shoulders and the tip of the beak as they are at rest. */
export interface NeckRest {
  /** Where each joint lies in the frame of the one before: neck1 (in the parent), neck2, neck3, head. */
  at: readonly [Vector3, Vector3, Vector3, Vector3];
  /** How each joint is turned at rest. */
  turn: readonly [Quaternion, Quaternion, Quaternion, Quaternion];
}

/** A ball of the head that must not enter the body: centre in the head's frame, radius. */
export interface HeadBall {
  at: Vector3;
  r: number;
}

export interface NeckGoal {
  tip: Vector3;
  /** The way the beak points at the goal, unit length (from the skull to the tip). */
  into: Vector3;
  /** The way the crown of the head faces there, unit length. */
  crown: Vector3;
}

export interface NeckAnswer {
  turn: [Quaternion, Quaternion, Quaternion, Quaternion];
  /** How far the neck is drawn out, share of its resting length. */
  stretch: number;
  /** How far the tip stays from the goal. */
  miss: number;
}

/** 4 joints x 3 turns, and the stretch. */
const N = 13;
/** Largest turn of each joint away from its rest, rad. */
const TURN_MAX: readonly [number, number, number, number] = [1, 1, 1, 0.95];
/** How strongly each joint is drawn back to its rest: the joints share a turn evenly. */
const TURN_STIFF: readonly [number, number, number, number] = [0.03, 0.03, 0.03, 0.05];
export const NECK_STRETCH_MAX = 0.85;
const STRETCH_STIFF = 0.03;
const TIP_WEIGHT = 25;
const INTO_WEIGHT = 0.16;
const CROWN_WEIGHT = 0.1;
const SOLID_WEIGHT = 25;
const LIMIT_WEIGHT = 2;
const DAMP = 1e-3;
/** Where a fresh search starts: every joint turned to a side, and bowed, by this much (rad). */
const STARTS: ReadonlyArray<readonly [number, number]> = [[0, 0], [0.7, -0.2], [-0.7, -0.2], [0, -0.7]];
const STEP_MAX = 0.25;
const EPS = 1e-4;

const q1 = new Quaternion();
const v1 = new Vector3();
const v2 = new Vector3();

export class PreenNeck {
  private readonly x = new Float64Array(N);
  private readonly joint = [new Quaternion(), new Quaternion(), new Quaternion(), new Quaternion()] as [Quaternion, Quaternion, Quaternion, Quaternion];
  private readonly headAt = new Vector3();
  private readonly headTurn = new Quaternion();
  private readonly tipNow = new Vector3();
  private readonly near: Int32Array;
  private readonly rows: number;
  private readonly r0: Float64Array;
  private readonly r1: Float64Array;
  private readonly J: Float64Array;
  private cost = Infinity;

  /**
   * `tip`: the tip of the beak in the head's frame, `crown`: the way its crown faces there. `body`: points of the body's surface with
   * their outward normals, six numbers each.
   */
  constructor(
    private readonly rest: NeckRest,
    private readonly tip: Vector3,
    private readonly crown: Vector3,
    private readonly balls: readonly HeadBall[],
    private readonly body: Float32Array,
  ) {
    this.near = new Int32Array(balls.length);
    this.rows = 3 + 3 + 3 + balls.length + N + 4;
    this.r0 = new Float64Array(this.rows);
    this.r1 = new Float64Array(this.rows);
    this.J = new Float64Array(this.rows * N);
  }

  /**
   * A search that owes nothing to the last answer: from the resting neck, and from a neck already
   * turned round to either side (a search from one start alone can end in a posture that does not
   * get there); the best of them is kept, and the next search goes on from it.
   */
  find(goal: NeckGoal, rounds: number, out: NeckAnswer): NeckAnswer {
    const best = new Float64Array(N);
    let least = Infinity;
    for (const [turn, bow] of STARTS) {
      this.x.fill(0);
      for (let i = 0; i < 4; i++) {
        this.x[i * 3 + 1] = turn;
        this.x[i * 3 + 2] = bow;
      }
      this.x[12] = 0.4;
      this.solve(goal, rounds, out);
      if (this.cost < least) {
        least = this.cost;
        best.set(this.x);
      }
    }
    this.x.set(best);
    return this.solve(goal, 1, out);
  }

  private pose(x: Float64Array): void {
    const stretch = 1 + (x[12] as number);
    this.headAt.copy(this.rest.at[0]);
    this.headTurn.identity();
    for (let i = 0; i < 4; i++) {
      const j = this.joint[i] as Quaternion;
      v1.set(x[i * 3] as number, x[i * 3 + 1] as number, x[i * 3 + 2] as number);
      const a = v1.length();
      if (a > 1e-9) j.setFromAxisAngle(v1.multiplyScalar(1 / a), a);
      else j.identity();
      j.multiply(this.rest.turn[i] as Quaternion);
      if (i > 0) this.headAt.add(v2.copy(this.rest.at[i] as Vector3).multiplyScalar(stretch).applyQuaternion(this.headTurn));
      this.headTurn.multiply(j);
    }
    this.tipNow.copy(this.tip).applyQuaternion(this.headTurn).add(this.headAt);
  }

  /** The body point nearest to each ball of the head, for the pose the bones are in now. */
  private findNear(): void {
    const b = this.body;
    this.balls.forEach((ball, k) => {
      v1.copy(ball.at).applyQuaternion(this.headTurn).add(this.headAt);
      let best = Infinity;
      for (let i = 0; i < b.length; i += 6) {
        const dx = v1.x - (b[i] as number);
        const dy = v1.y - (b[i + 1] as number);
        const dz = v1.z - (b[i + 2] as number);
        const d = dx * dx + dy * dy + dz * dz;
        if (d < best) {
          best = d;
          this.near[k] = i;
        }
      }
    });
  }

  private residual(goal: NeckGoal, x: Float64Array, out: Float64Array): void {
    this.pose(x);
    let n = 0;
    out[n++] = TIP_WEIGHT * (this.tipNow.x - goal.tip.x);
    out[n++] = TIP_WEIGHT * (this.tipNow.y - goal.tip.y);
    out[n++] = TIP_WEIGHT * (this.tipNow.z - goal.tip.z);
    v1.copy(this.tipNow).sub(this.headAt).normalize();
    out[n++] = INTO_WEIGHT * (v1.x - goal.into.x);
    out[n++] = INTO_WEIGHT * (v1.y - goal.into.y);
    out[n++] = INTO_WEIGHT * (v1.z - goal.into.z);
    v1.copy(this.crown).applyQuaternion(this.headTurn);
    out[n++] = CROWN_WEIGHT * (v1.x - goal.crown.x);
    out[n++] = CROWN_WEIGHT * (v1.y - goal.crown.y);
    out[n++] = CROWN_WEIGHT * (v1.z - goal.crown.z);
    const b = this.body;
    for (let k = 0; k < this.balls.length; k++) {
      const ball = this.balls[k] as HeadBall;
      const i = this.near[k] as number;
      v1.copy(ball.at).applyQuaternion(this.headTurn).add(this.headAt);
      const out1 = (v1.x - (b[i] as number)) * (b[i + 3] as number) + (v1.y - (b[i + 1] as number)) * (b[i + 4] as number) + (v1.z - (b[i + 2] as number)) * (b[i + 5] as number);
      out[n++] = SOLID_WEIGHT * Math.max(0, ball.r - out1);
    }
    for (let i = 0; i < 4; i++) {
      const s = TURN_STIFF[i] as number;
      for (let c = 0; c < 3; c++) out[n++] = s * (x[i * 3 + c] as number);
    }
    out[n++] = STRETCH_STIFF * (x[12] as number);
    for (let i = 0; i < 4; i++) {
      const a = Math.hypot(x[i * 3] as number, x[i * 3 + 1] as number, x[i * 3 + 2] as number);
      out[n++] = LIMIT_WEIGHT * Math.max(0, a - (TURN_MAX[i] as number));
    }
  }

  /** Search `rounds` steps on from the last answer. */
  solve(goal: NeckGoal, rounds: number, out: NeckAnswer): NeckAnswer {
    const { x, r0, r1, J, rows } = this;
    const A = new Float64Array(N * N);
    const g = new Float64Array(N);
    const y = new Float64Array(N);
    let damp = DAMP;
    this.pose(x);
    this.findNear();
    this.residual(goal, x, r0);
    let cost = dot(r0);
    for (let round = 0; round < rounds; round++) {
      for (let c = 0; c < N; c++) {
        const keep = x[c] as number;
        x[c] = keep + EPS;
        this.residual(goal, x, r1);
        x[c] = keep;
        for (let r = 0; r < rows; r++) J[r * N + c] = ((r1[r] as number) - (r0[r] as number)) / EPS;
      }
      for (let a = 0; a < N; a++) {
        let s = 0;
        for (let r = 0; r < rows; r++) s += (J[r * N + a] as number) * (r0[r] as number);
        g[a] = -s;
        for (let b = a; b < N; b++) {
          let t = 0;
          for (let r = 0; r < rows; r++) t += (J[r * N + a] as number) * (J[r * N + b] as number);
          A[a * N + b] = t;
          A[b * N + a] = t;
        }
      }
      let better = false;
      for (let tries = 0; tries < 4 && !better; tries++) {
        const step = solveSymmetric(A, g, damp);
        let big = 0;
        for (let c = 0; c < N; c++) big = Math.max(big, Math.abs(step[c] as number));
        const k = big > STEP_MAX ? STEP_MAX / big : 1;
        for (let c = 0; c < N; c++) y[c] = (x[c] as number) + k * (step[c] as number);
        y[12] = Math.min(NECK_STRETCH_MAX, Math.max(0, y[12] as number));
        this.residual(goal, y, r1);
        if (dot(r1) < cost) {
          better = true;
          x.set(y);
          damp = Math.max(1e-6, damp * 0.4);
        } else damp *= 6;
      }
      this.pose(x);
      this.findNear();
      this.residual(goal, x, r0);
      cost = dot(r0);
      if (!better) break;
    }
    this.cost = cost;
    this.pose(x);
    for (let i = 0; i < 4; i++) (out.turn[i] as Quaternion).copy(this.joint[i] as Quaternion);
    out.stretch = x[12] as number;
    out.miss = this.tipNow.distanceTo(goal.tip);
    return out;
  }
}

function dot(r: Float64Array): number {
  let s = 0;
  for (let i = 0; i < r.length; i++) s += (r[i] as number) * (r[i] as number);
  return s;
}

/** (A + damp I) step = g, by elimination (13 unknowns). */
function solveSymmetric(A: Float64Array, g: Float64Array, damp: number): Float64Array {
  const M = Float64Array.from(A);
  const b = Float64Array.from(g);
  for (let i = 0; i < N; i++) M[i * N + i] = (M[i * N + i] as number) + damp;
  for (let i = 0; i < N; i++) {
    const p = M[i * N + i] as number;
    for (let r = i + 1; r < N; r++) {
      const f = (M[r * N + i] as number) / p;
      if (f === 0) continue;
      for (let c = i; c < N; c++) M[r * N + c] = (M[r * N + c] as number) - f * (M[i * N + c] as number);
      b[r] = (b[r] as number) - f * (b[i] as number);
    }
  }
  for (let i = N - 1; i >= 0; i--) {
    let s = b[i] as number;
    for (let c = i + 1; c < N; c++) s -= (M[i * N + c] as number) * (b[c] as number);
    b[i] = s / (M[i * N + i] as number);
  }
  return b;
}

/** Scratch answer to solve into. */
export function neckAnswer(): NeckAnswer {
  return { turn: [q1.clone(), q1.clone(), q1.clone(), q1.clone()], stretch: 0, miss: Infinity };
}
