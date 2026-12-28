/**
 * Pose targets while travelling: stepping cycles for walk / sidestep / climb, the hop (its motion is hop.ts), and the
 * flight phases (pre-flight crouch, take-off, cruise with wingbeat, approach flare with fanned
 * tail and legs forward, touchdown with toe wrap, squeeze and a damped settle).
 * The curve constants here are animation shapes (aesthetic), not model parameters.
 */
import { P } from '../params';
import type { PoseChannels, WingBeat } from '../types';
import { ease, frac } from './pose';
import { hopNow } from './hop';
import { currentLeg, flightBraking, hopView } from './travel';
import type { Travel } from './types';
import type { World } from './world';

const WALK_HZ = P('move.walkCadenceHz');
const SIDESTEP_HZ = P('move.sidestepCadenceHz');
const CLIMB_HZ = P('move.climbCadenceHz');
const WINGBEAT_HZ = P('flight.wingbeatHz');
const WRAP_S = P('flight.wrapS');
const GROUND_GRIP = P('pose.groundGrip');
const PUSH_S = P('flight.legPushS');
const FLARE_DECEL = P('flight.flareDecelMps2');
const FLARE_S = P('flight.flareS');
const GRAVITY = P('world.gravityMps2');
/** How far back the wings' force leans in the flare of a plain approach: slowing at `flight.flareDecelMps2` while carrying the weight. */
const FLARE_LEAN = Math.atan2(FLARE_DECEL, GRAVITY);
/** How deep the bird crouches before it takes off (share of `crouch`). */
const CROUCH_READY = 0.85;

const TWO_PI = 2 * Math.PI;

// Body angles of the flight, as `bodyPitch` (0 = at rest on a perch, about 49 degrees above the
// horizontal; -0.6 = level; +0.9 = upright). Read off films of real grey parrots, frame by frame
// (docs/TEST-SONUCLARI.md, section 26):
/** Low and level before the push-off: 0-15 degrees. */
const PITCH_READY = -0.5;
/** Climbing out and flying a short way: 20-30 degrees nose up. */
const PITCH_CLIMB = -0.3;
const PITCH_FLY = -0.4;
/** Reared up to brake before the feet reach the perch: 70-80 degrees, not upright. */
const PITCH_REAR = 0.64;
/**
 * The feet come forward late in the approach: half way 0.15 s before they touch (before: 0.33 s).
 * Films of real greys show them later still (0.05-0.1 s before contact); an older test of this
 * project wants them more than 0.6 forward a tenth of a second before the end (with 0.5 here
 * it measured 0.599), and that band was left as it is.
 */
const FEET_FROM = 0.4;
/**
 * The same as time before the feet touch (§206): the feet come forward over the last `(1 - FEET_FROM)` of a
 * flare of the plain length, `flight.flareS`, whatever the length of this one. Before 22 Dec 2026 they came
 * forward over that share of every flare: in a short one (0.32 s) the drawn legs had not come forward when
 * the feet touched (0.594 against 0.6, flight.test).
 */
const FEET_S = (1 - FEET_FROM) * FLARE_S;
/** After the feet hold, the body tips forward over them (films: near level 0.15 s after contact) and rocks back. */
const TIP_S = 0.15;
const PITCH_TIP = -0.45;
const PITCH_TIP_GROUND = -0.2;

function clamp01(v: number): number {
  return v < 0 ? 0 : v > 1 ? 1 : v;
}

/** Body angle after the feet have touched: tipped forward by its own way, then back to rest. */
function landedPitch(t: number, dur: number, toGround: boolean): number {
  const tip = toGround ? PITCH_TIP_GROUND : PITCH_TIP;
  if (t <= TIP_S) return PITCH_REAR + (tip - PITCH_REAR) * ease(clamp01(t / TIP_S));
  return tip * (1 - ease(clamp01((t - TIP_S) / Math.max(1e-6, dur - TIP_S))));
}

function steps(p: PoseChannels, phase: number, lift: number): void {
  p.stepPhase = phase;
  const s = Math.sin(TWO_PI * phase);
  p.footL.lift = s > 0 ? s * lift : 0;
  p.footR.lift = s < 0 ? -s * lift : 0;
}

function feet(p: PoseChannels, grip: number, lift: number): void {
  p.footL.grip = grip;
  p.footR.grip = grip;
  p.footL.lift = lift;
  p.footR.lift = lift;
}

/** Phase of the wing stroke at this moment of a flight, rad (it runs on; see WingBeat). */
function strokePhase(tr: Travel): number {
  // The wings beat through the time a flight spends braking or held up, too.
  return TWO_PI * WINGBEAT_HZ * (tr.airS + (tr.lagS ?? 0)) + 1.2;
}

/**
 * How far a bird that brakes in the air (something solid has come into its way) has gone into
 * it: 0 flying on at full speed, 1 hovering where it is.
 */
function braking(tr: Travel): number {
  if (tr.phase !== 'takeoff' && tr.phase !== 'cruise' && tr.phase !== 'flare') return 0;
  return ease(Math.min(1, Math.max(0, 1 - (tr.pace ?? 1))));
}

/**
 * The beat of the wings in the phases of a flight that have one: how large the stroke is and
 * about which middle it swings. The `wingFlap` channel of those phases is this stroke. A bird
 * held up in the air beats with full strokes: nothing but the wings carries it there.
 */
export function wingBeat(tr: Travel): WingBeat | null {
  if (currentLeg(tr).kind !== 'fly') return null;
  const phase = strokePhase(tr);
  switch (tr.phase) {
    case 'takeoff':
    case 'cruise':
      return { phase, amp: 1, bias: 0 };
    case 'flare': {
      const b = braking(tr);
      return { phase, amp: 0.6 + 0.4 * b, bias: -0.1 * (1 - b) };
    }
    default:
      return null;
  }
}

/**
 * How far the body rears up in the flare, 0..1: by how far back the wings' force leans now (`atan` of the
 * slowing against the weight it carries, the direction of what the wings give: the slowing and gravity
 * together, §206), against how far it leans in the plain approach. Before 22 Dec 2026 it was a share of the
 * flare's time (from half to 0.78 of it): in a short flare the drawn body, following at `pose.smoothTauS`,
 * had not come up when the feet touched (0.336 against 0.4, flight.test).
 */
function rear(tr: Travel, world: World | null): number {
  const slowing = world ? flightBraking(world, tr) : FLARE_DECEL;
  return clamp01(Math.atan2(slowing, GRAVITY) / FLARE_LEAN);
}

function flightPose(tr: Travel, p: PoseChannels, toGround: boolean, world: World | null): void {
  const k = Math.min(1, tr.t / tr.dur);
  const flap = Math.sin(strokePhase(tr));
  switch (tr.phase) {
    case 'preflight': {
      const c = ease(k);
      p.crouch = CROUCH_READY * c;
      p.bodyPitch = PITCH_READY * c;
      p.wingSpread = 0.12 * c;
      p.tailFan = 0.2 * c;
      p.headPitch = 0.1;
      p.fluff = 0;
      break;
    }
    case 'takeoff':
      // Leg push out of the low posture, the wings up at once; the nose comes up as it climbs out.
      p.bodyPitch = PITCH_READY + (PITCH_CLIMB - PITCH_READY) * ease(k);
      // The legs push it off by straightening out of the crouch, over the time of the push (`flightRun`),
      // not at once (motion film of 16 Dec 2026, seed 2024: the neck turned 0.39 rad in one frame).
      p.crouch = tr.fromAir ? 0 : CROUCH_READY * (1 - ease(Math.min(1, tr.t / PUSH_S)));
      p.wingSpread = 0.6 + 0.4 * k;
      p.wingFlap = flap;
      p.tailFan = 0.6;
      p.legsForward = 0.2 * (1 - k);
      p.fluff = 0;
      feet(p, 0.3 + 0.7 * k, 1);
      break;
    case 'cruise':
      p.bodyPitch = PITCH_FLY;
      p.wingSpread = 1;
      p.wingFlap = flap;
      p.tailFan = 0.15;
      p.fluff = 0;
      feet(p, 1, 1);
      break;
    case 'flare': {
      const e = ease(k * 1.6);
      // It rears up as it slows (the wings' force leans back against its way); the feet come forward last.
      p.bodyPitch = PITCH_FLY + (PITCH_REAR - PITCH_FLY) * rear(tr, world);
      p.wingSpread = 1;
      p.wingFlap = flap * 0.6 - 0.1;
      p.tailFan = 0.15 + 0.85 * e;
      p.tailLift = -0.2 * e;
      p.legsForward = ease(clamp01(1 - Math.max(0, tr.dur - tr.t) / FEET_S));
      p.fluff = 0;
      feet(p, 1 - e, 1);
      break;
    }
    case 'touchdown': {
      if (!tr.landed) {
        // Contact: the open toes close around the surface.
        const w = Math.min(1, tr.t / WRAP_S);
        p.bodyPitch = landedPitch(tr.t, tr.dur, toGround);
        p.wingSpread = 1;
        p.wingFlap = -0.2;
        p.tailFan = 1;
        p.tailLift = -0.2;
        p.legsForward = 1 - 0.3 * w;
        p.fluff = 0;
        feet(p, w, 1 - w);
        break;
      }
      // Squeeze, then relax: a deep crouch that rocks back with one or two settling flaps.
      const rest = Math.max(0, tr.dur - WRAP_S);
      const s = rest > 0 ? Math.min(1, (tr.t - WRAP_S) / rest) : 1;
      const rock = Math.exp(-5 * s) * Math.sin(s * Math.PI * 3);
      p.crouch = Math.max(0, 0.55 * (1 - ease(s)) + 0.1 * rock);
      p.bodyPitch = landedPitch(tr.t, tr.dur, toGround) - 0.1 * rock;
      p.wingSpread = 0.8 * (1 - ease(s * 1.4));
      p.wingFlap = 0.3 * (1 - s) * Math.sin(TWO_PI * 3 * s);
      p.tailFan = 0.7 * (1 - s);
      p.legsForward = 0.7 * (1 - ease(s * 2));
      p.fluff = 0;
      break;
    }
    case 'runout':
      steps(p, frac(tr.t * WALK_HZ * 2), 0.6);
      p.wingSpread = 0.3 * (1 - k);
      p.bodyPitch = -0.2 * (1 - k);
      break;
    default:
      break;
  }
  const b = braking(tr);
  if (b > 0) {
    // Held up in the air it cannot go on as it flew: the body rears up against its own speed,
    // the tail is fanned, the legs come down, and the wings beat with full strokes.
    p.bodyPitch += (PITCH_REAR - p.bodyPitch) * b;
    p.tailFan += (1 - p.tailFan) * b;
    p.tailLift += (-0.2 - p.tailLift) * b;
    p.legsForward += (0.6 - p.legsForward) * b;
    p.wingFlap += (flap - p.wingFlap) * b;
    feet(p, 1 - 0.7 * b, 1);
  }
  if (toGround && tr.landed) {
    p.footL.grip = GROUND_GRIP;
    p.footR.grip = GROUND_GRIP;
  }
}

/** Writes the pose targets of the leg in progress over the base pose already in `p`. */
export function travelPose(tr: Travel, p: PoseChannels, toGround: boolean, world: World | null = null): void {
  const kind = currentLeg(tr).kind;
  const k = Math.min(1, tr.t / tr.dur);
  switch (kind) {
    case 'walk':
      steps(p, frac(tr.t * WALK_HZ), 0.6);
      break;
    case 'sidestep':
      steps(p, frac(tr.t * SIDESTEP_HZ), 0.4);
      break;
    case 'climb':
      // Placeholder for tripedal climbing: alternating feet, beak touching the pole.
      steps(p, frac(tr.t * CLIMB_HZ), 0.5);
      p.bodyPitch = 1.1;
      p.headPitch = 0.3;
      p.beakOpen = 0.2;
      p.tailFan = 0.2;
      break;
    case 'hop': {
      // The legs do it: how deep it crouches is the hop's own motion (hop.ts); how far they open and where
      // the feet are, the drawing takes from there itself (`BirdKinematics.hop`).
      const v = world === null ? null : hopView(world, tr);
      if (v === null) break;
      const at = hopNow(v);
      p.crouch = at.crouch;
      if (at.part === 'air') {
        p.wingSpread = 0.25;
        p.footL.grip = 0;
        p.footR.grip = 0;
      }
      break;
    }
    case 'fly':
      flightPose(tr, p, toGround, world);
      break;
  }
}
