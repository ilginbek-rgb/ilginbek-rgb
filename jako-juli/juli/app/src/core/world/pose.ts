/**
 * Pose channels: neutral postures per mode, documented ranges, channel groups owned by body
 * resources, smoothing and small curve helpers. The curve constants in pose code are animation
 * shapes (aesthetic), not model parameters.
 */
import { P } from '../params';
import type { BirdMode, BodyResource, FootPose, PoseChannels } from '../types';

export type ScalarChannel = Exclude<keyof PoseChannels, 'footL' | 'footR'>;

/** Documented range of every scalar channel; the core never emits a value outside it. */
export const POSE_RANGES: Record<ScalarChannel, readonly [number, number]> = {
  bodyPitch: [-1, 1.2],
  crouch: [0, 1],
  fluff: [0, 1],
  lean: [0, 1],
  headYaw: [-2.4, 2.4],
  headPitch: [-1, 1],
  headRoll: [-0.8, 0.8],
  headTuck: [0, 1],
  headReach: [0, 1],
  beakOpen: [0, 1],
  eyeClosed: [0, 1],
  wingSpread: [0, 1],
  wingSide: [-1, 1],
  wingFlap: [-1, 1],
  tailFan: [0, 1],
  tailLift: [-0.3, 1],
  legsForward: [0, 1],
  legBack: [-1, 1],
  stepPhase: [0, 1],
};

export const SCALAR_CHANNELS = Object.keys(POSE_RANGES) as ScalarChannel[];

/** Scalar channels driven by each body resource (feet are handled separately). */
export const RESOURCE_CHANNELS: Record<BodyResource, readonly ScalarChannel[]> = {
  POSTURE: ['bodyPitch', 'crouch', 'fluff', 'lean'],
  HEAD: ['headYaw', 'headPitch', 'headRoll', 'headTuck', 'headReach', 'eyeClosed'],
  BEAK: ['beakOpen'],
  WINGS: ['wingSpread', 'wingSide', 'wingFlap'],
  TAIL: ['tailFan', 'tailLift'],
  LOCO: ['legsForward', 'legBack', 'stepPhase'],
  FOOT_L: [],
  FOOT_R: [],
  VOICE: [],
};

const SMOOTH_TAU_S = P('pose.smoothTauS');
const GROUND_GRIP = P('pose.groundGrip');
const BASE_FLUFF = P('pose.baseFluff');
const GROUND_PITCH = P('pose.groundBodyPitch');
const BLINK_PERIOD_S = P('pose.blinkPeriodS');
const BLINK_S = P('pose.blinkS');

/** Channels that are copied, not smoothed (cyclic or already continuous by construction). */
const DIRECT: ReadonlySet<ScalarChannel> = new Set(['wingFlap', 'stepPhase']);

export function neutralPose(): PoseChannels {
  return {
    bodyPitch: 0,
    crouch: 0,
    fluff: BASE_FLUFF,
    lean: 0,
    headYaw: 0,
    headPitch: 0,
    headRoll: 0,
    headTuck: 0,
    headReach: 0,
    beakOpen: 0,
    eyeClosed: 0,
    wingSpread: 0,
    wingSide: 0,
    wingFlap: 0,
    tailFan: 0,
    tailLift: 0,
    legsForward: 0,
    legBack: 0,
    stepPhase: 0,
    footL: { grip: 1, lift: 0, reach: 0 },
    footR: { grip: 1, lift: 0, reach: 0 },
  };
}

function setFoot(f: FootPose, grip: number, lift: number, reach: number): void {
  f.grip = grip;
  f.lift = lift;
  f.reach = reach;
}

/** Relaxed posture for a mode: toes wrapped on a perch or pole, flat on the ground, open in the air. */
export function basePose(out: PoseChannels, mode: BirdMode): void {
  for (const k of SCALAR_CHANNELS) out[k] = 0;
  out.fluff = BASE_FLUFF;
  const grip = mode === 'ground' ? GROUND_GRIP : mode === 'flying' ? 0 : 1;
  if (mode === 'ground') out.bodyPitch = GROUND_PITCH;
  setFoot(out.footL, grip, 0, 0);
  setFoot(out.footR, grip, 0, 0);
}

export function copyPose(dst: PoseChannels, src: PoseChannels): void {
  for (const k of SCALAR_CHANNELS) dst[k] = src[k];
  setFoot(dst.footL, src.footL.grip, src.footL.lift, src.footL.reach);
  setFoot(dst.footR, src.footR.grip, src.footR.lift, src.footR.reach);
}

/** Copies the channels of one body resource. */
export function copyResource(dst: PoseChannels, src: PoseChannels, res: BodyResource): void {
  if (res === 'FOOT_L') setFoot(dst.footL, src.footL.grip, src.footL.lift, src.footL.reach);
  else if (res === 'FOOT_R') setFoot(dst.footR, src.footR.grip, src.footR.lift, src.footR.reach);
  else for (const k of RESOURCE_CHANNELS[res]) dst[k] = src[k];
}

function clampUnit(x: number): number {
  return x < 0 ? 0 : x > 1 ? 1 : x;
}

function clampFoot(f: FootPose): void {
  f.grip = clampUnit(f.grip);
  f.lift = clampUnit(f.lift);
  f.reach = clampUnit(f.reach);
}

/** Forces every channel into its documented range (non-finite values become the range minimum). */
export function clampPose(p: PoseChannels): void {
  for (const k of SCALAR_CHANNELS) {
    const [lo, hi] = POSE_RANGES[k];
    const x = p[k];
    p[k] = !(x >= lo) ? lo : x > hi ? hi : x;
  }
  if (p.stepPhase >= 1) p.stepPhase = 0;
  clampFoot(p.footL);
  clampFoot(p.footR);
}

/**
 * Moves `cur` toward `target` with a short first-order lag so that a change of phase never shows
 * as a one-tick jump. Wingbeat and step phase are copied; toe grip follows the target at once
 * (a perched foot is always fully wrapped).
 */
export function smoothPose(cur: PoseChannels, target: PoseChannels, dtS: number): void {
  const a = 1 - Math.exp(-dtS / SMOOTH_TAU_S);
  for (const k of SCALAR_CHANNELS) {
    cur[k] = DIRECT.has(k) ? target[k] : approach(cur[k], target[k], a);
  }
  for (const side of ['footL', 'footR'] as const) {
    const c = cur[side];
    const t = target[side];
    c.grip = t.grip;
    c.lift = approach(c.lift, t.lift, a);
    c.reach = approach(c.reach, t.reach, a);
  }
}

/** Numerical tolerance below which a lagging channel is set onto its target (no endless tail). */
const SETTLE_EPS = 1e-4;

function approach(cur: number, target: number, a: number): number {
  const d = target - cur;
  return Math.abs(d) < SETTLE_EPS ? target : cur + d * a;
}

export function ease(t: number): number {
  const c = t < 0 ? 0 : t > 1 ? 1 : t;
  return c * c * (3 - 2 * c);
}

/** 0 -> 1 over `rise` seconds, holds, then 1 -> 0 over the last `fall` seconds of `dur`. */
export function bump(t: number, dur: number, rise: number, fall: number): number {
  return ease(t / rise) * (1 - ease((t - (dur - fall)) / fall));
}

export function frac(x: number): number {
  return x - Math.floor(x);
}

/**
 * Blink as a pure function of sim time: one short closure at a pseudo-random offset inside every
 * `pose.blinkPeriodS` window (no state, deterministic).
 */
export function blinkAt(simTimeS: number): number {
  const slot = Math.floor(simTimeS / BLINK_PERIOD_S);
  const offset = frac(Math.sin(slot * 12.9898) * 43758.5453) * (BLINK_PERIOD_S - BLINK_S);
  const p = simTimeS - slot * BLINK_PERIOD_S - offset;
  return p >= 0 && p < BLINK_S ? Math.sin((p / BLINK_S) * Math.PI) : 0;
}

/** Every channel finite and inside its documented range. */
export function poseInRange(p: PoseChannels): boolean {
  for (const k of SCALAR_CHANNELS) {
    const [lo, hi] = POSE_RANGES[k];
    const x = p[k];
    if (!Number.isFinite(x) || x < lo || x > hi) return false;
  }
  for (const f of [p.footL, p.footR]) {
    for (const x of [f.grip, f.lift, f.reach]) if (!Number.isFinite(x) || x < 0 || x > 1) return false;
  }
  return true;
}
