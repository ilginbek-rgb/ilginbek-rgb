/**
 * The body's turn about the vertical, as the body does it (§126, 18 Dec 2026). Which way the bird
 * faces, and when it turns, the bird chooses (world/travel.ts: `turnTo`); how long the turn takes
 * is its body's: the feet step round, each step turns the body a share of the way, the body has
 * inertia and the feet's hold on the perch brakes it. A thick branch is turned on faster than a
 * thin perch, where each foot has to let go and grip again (BIYOLOJIK-KAYNAKLAR §13, V25).
 *
 * `heading` is the body's turn in the floor plan, rad: 0 faces right in profile, pi left in
 * profile, pi/2 the viewer (the drawing's convention, renderer/rig/pose.ts headingTarget). A bird
 * at rest is turned from profile towards the viewer as far as its mode has it (world/bodyTurn.ts);
 * standing at a bowl to eat or drink from it, it is turned to the bowl. `facing`, the way the
 * body's front points along the screen, follows from the heading. Pure.
 */
import { P } from '../params';
import type { BirdMode } from '../types';
import { bodyTurnRad } from './bodyTurn';
import type { BirdPlace } from './types';

const DEG = Math.PI / 180;
const RATE_THIN = P('world.turnRateThinDegS') * DEG;
const RATE_THICK = P('world.turnRateThickDegS') * DEG;
const R_THIN = P('world.turnThinRadiusLen');
const R_THICK = P('world.turnThickRadiusLen');
const RATE_GROUND = P('world.turnRateGroundDegS') * DEG;
const RATE_FLY = P('world.turnRateFlyDegS') * DEG;
const STEP = P('world.turnStepDeg') * DEG;
const INERTIA_S = P('world.turnInertiaMs') / 1000;
const SETTLE = P('world.turnSettleDeg') * DEG;
/** Longest piece of time the turn is moved on by at once, s. */
const DT = 1 / 120; // numerical (sayısal): the integration step
/** A body turning slower than this, rad/s, has come to rest. */
const REST_V = P('body.turnRestRadS');

/** The way the body is turned, where the bird has chosen to face. */
export function headingGoal(mode: BirdMode, turnTo: 1 | -1, toBowl: boolean): number {
  const off = bodyTurnRad(mode, toBowl && mode === 'perched');
  return turnTo === 1 ? off : Math.PI - off;
}

/** How fast the stepping feet turn the body, rad/s, on a surface of this cross-section radius (body lengths). */
export function turnRate(mode: BirdMode, radiusLen: number): number {
  if (mode === 'flying') return RATE_FLY;
  if (mode === 'ground') return RATE_GROUND;
  const s = Math.min(1, Math.max(0, (radiusLen - R_THIN) / (R_THICK - R_THIN)));
  return RATE_THIN + (RATE_THICK - RATE_THIN) * s;
}

/** The turn's state, as the bird's place holds it (absent fields: at rest, facing as it faces). */
interface Yaw {
  heading: number;
  headingV: number;
  turnTo: 1 | -1;
  toBowl: boolean;
  step: { t: number; dur: number; angle: number } | null;
}

function yawOf(b: BirdPlace): Yaw {
  const turnTo = b.turnTo ?? b.facing;
  const toBowl = b.toBowl ?? false;
  return { heading: b.heading ?? headingGoal(b.mode, b.facing, toBowl), headingV: b.headingV ?? 0, turnTo, toBowl, step: b.turnStep ? { ...b.turnStep } : null };
}

/** One piece `dt` of the turn: a step of the feet drives the body round, its inertia and the hold of the feet follow. */
function stepYaw(y: Yaw, mode: BirdMode, rate: number, dt: number): void {
  const goal = headingGoal(mode, y.turnTo, y.toBowl);
  if (!y.step) {
    // Where the body comes to by itself, with the way it still has on it.
    const left = goal - (y.heading + y.headingV * INERTIA_S);
    if (Math.abs(left) > SETTLE) {
      const angle = Math.min(STEP, Math.max(-STEP, left));
      y.step = { t: 0, dur: Math.abs(angle) / rate, angle };
    }
  }
  let drive = 0;
  if (y.step) {
    const s = y.step;
    const u = Math.min(1, (s.t + 0.5 * dt) / s.dur);
    // The foot pushes off, the body is carried round, the foot is put down: the push of one step.
    drive = (s.angle / s.dur) * 2 * Math.sin(Math.PI * u) ** 2;
    s.t += dt;
    if (s.t >= s.dur) y.step = null;
  }
  y.headingV += (drive - y.headingV) * (1 - Math.exp(-dt / INERTIA_S));
  y.heading += y.headingV * dt;
  if (!y.step && Math.abs(y.headingV) < REST_V && Math.abs(goal - y.heading) <= SETTLE) y.headingV = 0;
}

function busy(y: Yaw, mode: BirdMode): boolean {
  return y.step !== null || y.headingV !== 0 || Math.abs(headingGoal(mode, y.turnTo, y.toBowl) - y.heading) > SETTLE;
}

function store(b: BirdPlace, y: Yaw): void {
  b.heading = y.heading;
  b.headingV = y.headingV;
  b.turnTo = y.turnTo;
  b.toBowl = y.toBowl;
  b.turnStep = y.step;
  b.facing = y.heading < Math.PI / 2 ? 1 : -1;
}

/** Moves the body's turn on by `h` seconds on a surface of this radius (body lengths). */
export function advanceYaw(b: BirdPlace, radiusLen: number, h: number): void {
  const y = yawOf(b);
  if (!(h > 0) || !busy(y, b.mode)) {
    if (b.heading === undefined) store(b, y);
    return;
  }
  const rate = turnRate(b.mode, radiusLen);
  const n = Math.ceil(h / DT - 1e-9);
  for (let i = 0; i < n && busy(y, b.mode); i++) stepYaw(y, b.mode, rate, h / n);
  store(b, y);
}

/** The feet have done their last step and the body is round (what way it still has on it dies away by itself). */
function round(y: Yaw, mode: BirdMode): boolean {
  return y.step === null && Math.abs(headingGoal(mode, y.turnTo, y.toBowl) - y.heading) <= SETTLE;
}

/** How long the body still takes to come round to where it is turning to, s (0: it is there). */
export function turnLeft(b: BirdPlace, radiusLen: number): number {
  const y = yawOf(b);
  const rate = turnRate(b.mode, radiusLen);
  let t = 0;
  while (!round(y, b.mode) && t < 30) {
    stepYaw(y, b.mode, rate, DT);
    t += DT;
  }
  return t;
}

/** Chooses which way to turn to (the bird's own choice); the body comes round in its own time. */
export function chooseTurn(b: BirdPlace, to: 1 | -1, toBowl = false): void {
  const y = yawOf(b);
  y.turnTo = to;
  y.toBowl = toBowl;
  store(b, y);
}

/** Puts the body at rest turned the way it faces (placing the bird, an old save). */
export function settleYaw(b: BirdPlace, facing: 1 | -1, toBowl = false): void {
  store(b, { heading: headingGoal(b.mode, facing, toBowl), headingV: 0, turnTo: facing, toBowl, step: null });
}
