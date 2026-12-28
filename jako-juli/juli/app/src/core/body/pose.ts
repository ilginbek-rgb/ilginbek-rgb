/**
 * Pure pose mathematics for the bird (18 Dec 2026, §170: moved here from renderer/rig/pose.ts, which
 * now only hands it on; the core solves the reach with it, the drawing draws with it): smoothing, channel -> joint angle mapping, toe wrap and
 * planar two-bone IK. No three.js, no DOM, so everything here is unit-testable in Node.
 *
 * Lengths are in "bird units": 1 = body length (beak tip to tail tip).
 */
import { P } from '../params';
import type { BirdMode, FootPose, PoseChannels, WingBeat } from '../types';
import { bodyTurnRad } from '../world/bodyTurn';

/* ------------------------------------------------------------------ */
/* Small helpers                                                       */
/* ------------------------------------------------------------------ */

export function clamp(v: number, lo: number, hi: number): number {
  return v < lo ? lo : v > hi ? hi : v;
}

export function lerp(a: number, b: number, t: number): number {
  return a + (b - a) * t;
}

export function smoothstep(e0: number, e1: number, x: number): number {
  const t = clamp((x - e0) / (e1 - e0), 0, 1);
  return t * t * (3 - 2 * t);
}

/** Shortest signed distance from phase a to phase b on a 0..1 cycle. */
export function phaseDelta(a: number, b: number): number {
  let d = (b - a) % 1;
  if (d > 0.5) d -= 1;
  if (d < -0.5) d += 1;
  return d;
}

/* ------------------------------------------------------------------ */
/* Critically damped smoothing                                         */
/* ------------------------------------------------------------------ */

export interface Spring {
  x: number;
  v: number;
}

/**
 * Exact step of a critically damped spring (no overshoot, stable for any dt).
 * `omega` is the natural frequency in rad/s; settling takes roughly 4/omega seconds.
 */
export function springStep(s: Spring, target: number, omega: number, dtS: number): number {
  if (!(dtS > 0)) return s.x;
  const c1 = s.x - target;
  const c2 = s.v + omega * c1;
  const e = Math.exp(-omega * dtS);
  s.x = target + (c1 + c2 * dtS) * e;
  s.v = (c2 - omega * (c1 + c2 * dtS)) * e;
  return s.x;
}

const SCALAR_CHANNELS = [
  'bodyPitch',
  'crouch',
  'fluff',
  'lean',
  'headYaw',
  'headPitch',
  'headRoll',
  'headTuck',
  'headReach',
  'beakOpen',
  'eyeClosed',
  'wingSpread',
  'wingSide',
  'wingFlap',
  'tailFan',
  'tailLift',
  'legsForward',
  'legBack',
] as const;
type ScalarChannel = (typeof SCALAR_CHANNELS)[number];

const FOOT_CHANNELS = ['grip', 'lift', 'reach'] as const;

/** Natural frequencies (rad/s). Fast channels must not smear a 6 Hz wingbeat or a blink. */
const OMEGA: Record<ScalarChannel, number> = Object.fromEntries(SCALAR_CHANNELS.map((k) => [k, P(`body.omega.${k}`)])) as Record<ScalarChannel, number>;
const OMEGA_FOOT = P('body.omega.foot');

/** How fast the body follows a pose channel (the spring the drawing smooths it with, rad/s). */
export function poseOmega(k: ScalarChannel): number {
  return OMEGA[k];
}

export interface PoseSmoother {
  primed: boolean;
  scalars: Record<ScalarChannel, Spring>;
  footL: Record<(typeof FOOT_CHANNELS)[number], Spring>;
  footR: Record<(typeof FOOT_CHANNELS)[number], Spring>;
}

function footSprings(): Record<(typeof FOOT_CHANNELS)[number], Spring> {
  return { grip: { x: 0, v: 0 }, lift: { x: 0, v: 0 }, reach: { x: 0, v: 0 } };
}

export function createPoseSmoother(): PoseSmoother {
  const scalars = {} as Record<ScalarChannel, Spring>;
  for (const k of SCALAR_CHANNELS) scalars[k] = { x: 0, v: 0 };
  return { primed: false, scalars, footL: footSprings(), footR: footSprings() };
}

function smoothFoot(
  springs: Record<(typeof FOOT_CHANNELS)[number], Spring>,
  target: FootPose,
  dtS: number,
  snap: boolean,
): FootPose {
  const out: FootPose = { grip: 0, lift: 0, reach: 0 };
  for (const k of FOOT_CHANNELS) {
    const s = springs[k];
    if (snap) {
      s.x = target[k];
      s.v = 0;
    } else {
      springStep(s, target[k], OMEGA_FOOT, dtS);
    }
    out[k] = s.x;
  }
  return out;
}

/**
 * Follow the target channels with critically damped springs. The first call snaps.
 * `stepPhase` is cyclic and passes through untouched.
 */
export function smoothPose(sm: PoseSmoother, target: PoseChannels, dtS: number): PoseChannels {
  const snap = !sm.primed;
  sm.primed = true;
  const out = { stepPhase: target.stepPhase } as PoseChannels;
  for (const k of SCALAR_CHANNELS) {
    const s = sm.scalars[k];
    if (snap) {
      s.x = target[k];
      s.v = 0;
    } else {
      springStep(s, target[k], OMEGA[k], dtS);
    }
    out[k] = s.x;
  }
  out.footL = smoothFoot(sm.footL, target.footL, dtS, snap);
  out.footR = smoothFoot(sm.footR, target.footR, dtS, snap);
  return out;
}

/* ------------------------------------------------------------------ */
/* Toe wrap                                                            */
/* ------------------------------------------------------------------ */

/**
 * Closed-form curl of a two-phalanx toe lying around a cylinder.
 * `wrapRadius` is the distance from the cylinder axis to the toe centre line. Both phalanges
 * become chords of that circle, so every joint stays exactly on it.
 * Returns the flexion (rad) at the toe base and at the middle joint.
 */
export function solveToeWrap(l1: number, l2: number, wrapRadius: number): [number, number] {
  const t1 = 2 * Math.asin(clamp(l1 / (2 * wrapRadius), 0, 1));
  const t2 = 2 * Math.asin(clamp(l2 / (2 * wrapRadius), 0, 1));
  return [t1 / 2, (t1 + t2) / 2];
}

/** Flexion of a relaxed open toe and of a closed fist (foot held in the air). */
const TOE_OPEN: [number, number] = [P('body.toe.openProx'), P('body.toe.openDist')];
const TOE_FLAT: [number, number] = [P('body.toe.flatProx'), P('body.toe.flatDist')];
const TOE_FIST: [number, number] = [P('body.toe.fistProx'), P('body.toe.fistDist')];

/**
 * Toe flexion for the current grip.
 * @param grip 0 open .. 1 wrapped
 * @param wrapRadius cylinder radius + half toe thickness, bird units; <= 0 means a flat surface
 * @param contact 1 = foot on the surface, 0 = foot in the air (grip then closes to a fist)
 */
export function toeCurl(
  grip: number,
  l1: number,
  l2: number,
  wrapRadius: number,
  contact: number,
): [number, number] {
  const g = clamp(grip, 0, 1);
  const onSurface = wrapRadius > 0 ? solveToeWrap(l1, l2, wrapRadius) : TOE_FLAT;
  const c = clamp(contact, 0, 1);
  const closed0 = lerp(TOE_FIST[0], onSurface[0], c);
  const closed1 = lerp(TOE_FIST[1], onSurface[1], c);
  // On a flat surface an open foot still rests flat; only a lifted foot really opens.
  const open0 = wrapRadius > 0 ? TOE_OPEN[0] : lerp(TOE_OPEN[0], TOE_FLAT[0], c);
  const open1 = wrapRadius > 0 ? TOE_OPEN[1] : lerp(TOE_OPEN[1], TOE_FLAT[1], c);
  return [lerp(open0, closed0, g), lerp(open1, closed1, g)];
}

/* ------------------------------------------------------------------ */
/* Planar two-bone IK                                                  */
/* ------------------------------------------------------------------ */

/**
 * Interior angle at the first joint of a two-bone chain (lengths a, b) whose end must be at
 * distance `d` from the start. Also returns the distance actually reachable.
 */
export function twoBoneAngle(a: number, b: number, d: number): { angle: number; reach: number } {
  const reach = clamp(d, Math.abs(a - b) + 1e-5, a + b - 1e-5);
  const cos = (a * a + reach * reach - b * b) / (2 * a * reach);
  return { angle: Math.acos(clamp(cos, -1, 1)), reach };
}

/* ------------------------------------------------------------------ */
/* Channel -> joint mapping                                            */
/* ------------------------------------------------------------------ */

/** Body axis elevation of the relaxed perched pose, rad above horizontal (parrots sit upright). */
export const REST_BODY_ANGLE = P('body.restBodyAngle');
/** Body axis elevation in level flight (bodyPitch = -0.6) and in the landing flare (+0.9). */
const LEVEL_FLIGHT_ANGLE = P('body.levelFlightAngle');
const FLARE_ANGLE = P('body.flareAngle');
/** Height of the hips above the foot pads, standing tall / fully crouched (bird units). */
export const HIP_HEIGHT_TALL = P('body.hipHeightTall');
export const HIP_HEIGHT_CROUCH = P('body.hipHeightCrouch');
/** Walking on flat ground the legs are straighter than on a perch. */
const GROUND_EXTRA_HEIGHT = P('body.groundExtraHeight');

/**
 * Body axis elevation for a `bodyPitch` channel value. The contract fixes three anchors
 * (0 = relaxed perched, about -0.6 = level flight, about +0.9 = landing flare); this skeleton
 * sits more upright than 0.6 rad, so the two sides are scaled to hit all three.
 */
export function bodyAngleFromPitch(bodyPitch: number): number {
  const k = bodyPitch >= 0 ? (FLARE_ANGLE - REST_BODY_ANGLE) / 0.9 : (REST_BODY_ANGLE - LEVEL_FLIGHT_ANGLE) / 0.6;
  return REST_BODY_ANGLE + bodyPitch * k;
}

export interface WingAngles {
  /** Roll of the wing plane about the body axis: + = hanging down against the flank. */
  roll: number;
  /** In-plane sweep of humerus, forearm (relative) and hand (relative); + = forward. */
  humerus: number;
  forearm: number;
  hand: number;
  /** In-plane feather angle relative to the carrying bone: inner and outer end of each fan. */
  secondaryInner: number;
  secondaryOuter: number;
  primaryInner: number;
  primaryOuter: number;
  /**
   * What a beating wing does out of its plane (all 0 in a wing that is only held open): the
   * forearm and the hand bent up (+) or down against the bone that carries them, rad.
   */
  foreLift: number;
  handLift: number;
  /** Forearm and hand turned about their length, rad: + = leading edge up (the upstroke), - = down. */
  foreTwist: number;
  handTwist: number;
  /** The outermost primary turned about its shaft, rad (the inner ones less): the slots of the upstroke. */
  featherTwist: number;
  /** The tip of the outermost primary bent up (+) by the air it pushes, rad (the inner ones less). */
  featherFlex: number;
}

export interface JointAngles {
  /** Body axis elevation above horizontal, rad. */
  bodyAngle: number;
  hipHeight: number;
  /** Forward shift of the body over the feet, bird units. */
  forwardShift: number;
  /** Scale of the contour feather volume, 1 = sleek. */
  contourScale: number;
  /** Rotation about the lateral axis (+ = up) of neck1..3 and head. */
  neckPitch: [number, number, number];
  headPitch: number;
  /**
   * How far the neck is drawn out of the shoulders, as a share of its length at rest (0: the
   * resting neck). A parrot's neck rests folded in an S under the feathers and unfolds when the
   * head goes down and forward to food or water; without it the reach is all body and the head
   * folds onto the breast (seen 11 Dec 2026 in a film of Juli drinking).
   */
  neckStretch: number;
  /** Rotation about the dorsal axis (+ = to the bird's left) of neck1..3 and head. */
  neckYaw: [number, number, number];
  headYaw: number;
  headRoll: number;
  /** 0 a look .. 1 a reach for its own feathers (see `PoseChannels.headReach`). */
  headReach: number;
  upperBeak: number;
  lowerBeak: number;
  /** 0 open .. 1 closed. */
  lid: number;
  /** Each wing by itself: a bird can open one of them. */
  wing: Record<'L' | 'R', WingAngles>;
  tailPitch: number;
  /** Half fan angle of the outermost tail feather, rad. */
  tailSpread: number;
  /** Turn of the fan to one side, rad (+ to the right): a tail opened with one wing opens on that side only. */
  tailSide: number;
}

/** How far off profile a bird stands that is turned to the bowl it eats or drinks from, rad (core/world/bodyTurn.ts). */
export const REACH_OFF_PROFILE = P('body.reachTurnRad');
/** Pitch of the head when the tip of the beak is in the bowl, rad (the beak points down into it). */
export const REACH_HEAD_PITCH = P('body.reach.headPitch');
/** How far the body leans towards the bowl over its feet at full reach, body lengths. */
export const REACH_LEAN = P('body.reach.lean');
/**
 * How far the neck is drawn out at a full lean (down to food or water with no point to reach),
 * as a share of its resting length. Assumption, not measured: chosen so the head clears the
 * breast in the drawn model; no source gives the extended length of a grey's neck.
 */
export const NECK_REACH_STRETCH = P('body.reach.neckLeanStretch');
/** Pitch the body gives up at a full lean (no point to reach), rad: from upright (0.85) to about level. */
const LEAN_BODY = P('body.reach.leanBody');
/** Share of the body's pitch the head follows at a full lean (the rest it keeps level). */
const LEAN_HEAD_FOLLOWS = P('body.reach.leanHeadFollows');

/** Heading in the horizontal plane: 0 = profile to the right, pi/2 = facing the viewer. */
export function headingTarget(mode: BirdMode, facing: 1 | -1, reaching = false): number {
  // A bird sits across a perch, so it is shown three-quarter on; it walks near profile. Flying it
  // stays turned nearly as far as it sat: both wings then show their spread and their stroke,
  // where a bird in profile hides one wing behind its body and shows the other edge on.
  // Busy at a bowl on the end of its perch it is turned to the bowl: the bowl lies in the plane
  // of the perch, and so must the beak that goes into it.
  // Every turn is shared with the core (core/world/bodyTurn.ts): the gaze map is wired for the
  // perched one, and a look turns the head against the turn of the mode the bird is in.
  const offProfile = bodyTurnRad(mode, reaching);
  return facing === 1 ? offProfile : Math.PI - offProfile;
}

/**
 * Extra turn towards the viewer (rad) while the body is reared up in the air (take-off, landing
 * flare): in pure profile the spread wings and the fanned tail would be edge-on and unreadable.
 */
const REARED_TURN_MAX = P('body.rearedTurnMax');
export function rearedTurn(air: number, bodyAngle: number): number {
  // `air`: 1 in flight, 0 on a surface, and everything between while the bird leaves one or
  // comes down on it: a body cannot be turned at once.
  return REARED_TURN_MAX * clamp(air, 0, 1) * smoothstep(0.4, 1.2, bodyAngle);
}

/** How far the stroke of the hand runs behind the stroke of the arm, rad of the beat. */
const HAND_LAG = P('body.wing.handLag');

/**
 * Joint angles of one wing. `spread` opens it; the stroke comes from `beat` where the wings beat
 * in flight (a phase that runs on, so the hand can follow the arm and the wing can turn with the
 * direction of the stroke) and from the plain `flap` channel otherwise (a wing held or waved,
 * which stays in one plane). `beatShare` is how much of the wing's movement the beat is (1 in
 * flight); as the beat sets in and dies away the wing goes over from the one to the other
 * instead of jumping between them. `back` 1 is a wing stretched by itself: it opens along the flank,
 * down and back past the leg (Potts 1976), not out to the side as for flight.
 */
function wingAngles(spreadRaw: number, flap: number, beat?: WingBeat, beatShare = 1, back = 0): WingAngles {
  const s = clamp(spreadRaw, 0, 1);
  const w = beat ? clamp(beatShare, 0, 1) : 0;
  const f = clamp(beat ? w * (beat.bias + beat.amp * Math.sin(beat.phase)) + (1 - w) * flap : flap, -1, 1);
  // Stroke: +1 top of upstroke, -1 bottom of downstroke. The wrist flexes on the way up.
  const rise = (v: number): number => (v > 0 ? v * 1.1 : v * 0.75) * s;
  const stroke = rise(f);
  let flex = (1 - w) * Math.max(0, f) * 0.35 * s;
  let foreLift = 0;
  let handLift = 0;
  let foreTwist = 0;
  let handTwist = 0;
  let featherTwist = 0;
  let featherFlex = 0;
  if (beat && w > 0) {
    const amp = Math.abs(beat.amp) * w;
    // 1 in the middle of the upstroke, 0 in the middle of the downstroke.
    const recovery = 0.5 + 0.5 * Math.cos(beat.phase);
    // The hand is a little behind the arm and swings further: at the top the arm is already
    // on its way down while the hand still rises, and the wing bends at the wrist.
    const hand = clamp(w * (beat.bias + 1.25 * beat.amp * Math.sin(beat.phase - HAND_LAG)) + (1 - w) * flap, -1.2, 1.2);
    const behind = rise(hand) - stroke;
    foreLift = 0.4 * behind;
    handLift = 0.6 * behind;
    // Going up, the wing folds a little and turns its leading edge up so that the air slips
    // through; going down it is stretched and turned slightly into the stroke.
    flex += (0.1 + 0.5 * recovery) * amp * s;
    foreTwist = (0.24 * recovery - 0.06) * amp * s;
    handTwist = (0.5 * recovery - 0.12) * amp * s;
    featherTwist = 0.55 * recovery * recovery * amp * s;
    featherFlex = (0.3 * (1 - recovery) - 0.08 * recovery) * amp * s;
  }
  return {
    // The wing leaves the flank early in the spread, before the joints are fully open.
    roll: lerp(1.38, lerp(0, 0.6, back), smoothstep(0, 0.7, s)) - stroke,
    humerus: lerp(-1.0, lerp(-0.3, -1.2, back), s),
    forearm: lerp(2.9, lerp(0.6, 0.2, back), s) + flex * 0.5,
    hand: lerp(-3.2, lerp(-0.5, -0.15, back), s) - flex,
    secondaryInner: lerp(-2.9, -1.9, s),
    secondaryOuter: lerp(-2.7, -1.75, s),
    primaryInner: lerp(-0.2, -1.45, s),
    primaryOuter: lerp(-0.02, -0.12, s),
    foreLift,
    handLift,
    foreTwist,
    handTwist,
    featherTwist,
    featherFlex,
  };
}

/** How much of the spread one wing takes: both the whole of it, unless only one of them opens. */
export function openShare(wingSide: number, wing: 'L' | 'R'): number {
  return 1 - clamp(wing === 'L' ? wingSide : -wingSide, 0, 1);
}

/** How far the outermost tail feather turns out when the tail is fanned fully, rad. */
const TAIL_FAN = 0.5;

/** The tail is carried flatter than an upright body, in line with a level one. */
export function tailPitchFor(bodyAngle: number, tailLift: number): number {
  return 0.1 - 0.45 * clamp(bodyAngle / REST_BODY_ANGLE, 0, 1.3) - 0.95 * clamp(tailLift, -0.3, 1);
}

/**
 * Map the (already smoothed) animation channels onto joint angles of the canonical bird.
 * `tuckSide` is +1 when the head tucks over the bird's left shoulder, -1 over the right.
 */
export function mapPose(p: PoseChannels, mode: BirdMode, tuckSide: 1 | -1, beat?: WingBeat, beatShare = 1): JointAngles {
  const crouch = clamp(p.crouch, 0, 1);
  const lean = clamp(p.lean, 0, 1);
  const tuck = clamp(p.headTuck, 0, 1);
  const fluff = clamp(p.fluff, 0, 1);

  const climbBias = mode === 'climbing' ? 0.45 : 0;
  // Leaning down (to food or water where no point is given) the body comes down to about level,
  // not below it: the rest of the way down is the neck's, which unfolds (`neckStretch`). Until
  // 11 Dec 2026 the lean took 1.2 rad off the body and the head followed it round under the
  // breast (film of Juli drinking on the neighbour's branch).
  const bodyAngle = bodyAngleFromPitch(p.bodyPitch) + climbBias - LEAN_BODY * lean - 0.1 * crouch;

  // The neck rises out of an upright body and stretches straight when the body is level
  // (flight), vertical (flare) or reaching down (feeding).
  const rise =
    smoothstep(0.1, 0.6, bodyAngle) * clamp((1.5 - bodyAngle) / 0.6, 0, 1) * (1 - 0.55 * tuck);
  const n1 = 0.45 * rise;
  const n2 = 0.25 * rise;
  let n3 = -0.15 * rise + 0.3 * p.headPitch;
  // The head stays level like a real bird's unless it reaches into a cup or is tucked away.
  const stabilise = (1 - LEAN_HEAD_FOLLOWS * lean) * (1 - tuck);
  const total = -stabilise * bodyAngle + p.headPitch - 0.2 * tuck;
  n3 = clamp(n3, -1.2, 1.2);
  const headPitch = total - (n1 + n2 + n3);

  const tuckYaw = tuckSide * tuck;
  return {
    bodyAngle,
    hipHeight: lerp(HIP_HEIGHT_TALL, HIP_HEIGHT_CROUCH, crouch) - 0.025 * lean + (mode === 'ground' ? GROUND_EXTRA_HEIGHT : 0),
    forwardShift: 0.07 * lean,
    contourScale: 1 + 0.17 * fluff,
    neckPitch: [n1, n2, n3],
    headPitch,
    neckStretch: NECK_REACH_STRETCH * lean * (1 - tuck),
    neckYaw: [0.8 * tuckYaw, 0.2 * p.headYaw + 0.8 * tuckYaw, 0.3 * p.headYaw + 0.65 * tuckYaw],
    headYaw: 0.5 * p.headYaw + 0.4 * tuckYaw,
    headRoll: p.headRoll,
    headReach: clamp(p.headReach, 0, 1),
    upperBeak: 0.12 * clamp(p.beakOpen, 0, 1),
    lowerBeak: -0.55 * clamp(p.beakOpen, 0, 1),
    lid: clamp(p.eyeClosed, 0, 1),
    wing: {
      L: wingAngles(p.wingSpread * openShare(p.wingSide, 'L'), p.wingFlap, beat, beatShare, clamp(-p.wingSide, 0, 1)),
      R: wingAngles(p.wingSpread * openShare(p.wingSide, 'R'), p.wingFlap, beat, beatShare, clamp(p.wingSide, 0, 1)),
    },
    tailPitch: tailPitchFor(bodyAngle, p.tailLift),
    tailSpread: 0.07 + TAIL_FAN * clamp(p.tailFan, 0, 1),
    // Turned by as much as it opens, the edge on the other side stays where it was.
    tailSide: TAIL_FAN * clamp(p.tailFan, 0, 1) * clamp(p.wingSide, -1, 1),
  };
}

/* ------------------------------------------------------------------ */
/* Step cycle                                                          */
/* ------------------------------------------------------------------ */

export interface FootStep {
  /** Offset along the direction of travel, in strides (-0.5 .. 0.5). */
  along: number;
  /** 0 on the surface .. 1 top of the swing. */
  lift: number;
}

/**
 * Foot placement within the stepping cycle. The left foot swings in the first half of the
 * cycle and the right foot in the second half; the stance foot slides back under the body.
 */
export function footStep(stepPhase: number, side: 'L' | 'R'): FootStep {
  const p = (((stepPhase + (side === 'L' ? 0 : 0.5)) % 1) + 1) % 1;
  if (p < 0.5) {
    const s = p / 0.5;
    return { along: -0.5 + s, lift: Math.sin(Math.PI * s) };
  }
  const s = (p - 0.5) / 0.5;
  return { along: 0.5 - s, lift: 0 };
}

/* ------------------------------------------------------------------ */
/* Reaching with the beak                                              */
/* ------------------------------------------------------------------ */

type XY = readonly [number, number];

/**
 * The joints between the feet and the tip of the beak, each as its place in its parent's frame
 * (bird units; all of them lie in the body's middle plane).
 */
export interface BeakChain {
  /** Middle of the hips and the body's centre, in the pelvis frame. */
  hipMid: XY;
  centre: XY;
  spine: XY;
  neck: readonly [XY, XY, XY];
  head: XY;
  /** Tip of the closed beak in the head's frame. */
  tip: XY;
  /** Middle of the eye in the head's frame. */
  eye?: XY;
}

/** How the standing body is carried while the beak is brought somewhere. */
export interface BeakStance {
  forwardShift: number;
  /** Height of the middle of the hips above the point the bird stands on. */
  hipY: number;
  /** Pitch of neck1..3 before the neck curls. */
  neck: readonly [number, number, number];
  /** Pitch of the head against the horizon (not against the neck). */
  head: number;
}

/** Share of the body centre's forward travel taken back at the hips, so that it stays roughly over the feet (the rig's placeBody uses the same number). */
export const CENTRE_OVER_FEET = P('body.centreOverFeet');

/** Furthest the body pitches and the neck curls for a reach, rad. */
const REACH_BODY: XY = [P('body.reach.bodyMinRad'), P('body.reach.bodyMaxRad')];
const REACH_CURL: XY = [P('body.reach.curlMinRad'), P('body.reach.curlMaxRad')];
/** Weight of the pull towards the rest pose in `solveBeak`, against the squared miss in bird units: small enough that the tip stays within a fraction of a pixel. Numerical (sayısal): a setting of the solver, not of the body. */
const REACH_REST_PULL = 1e-5;

/**
 * Where the tip of the beak is, in the body's middle plane: `out[0]` ahead of the point the bird
 * stands on (along its heading), `out[1]` above it. `curl` bends the neck, shared equally by its
 * three joints; the head keeps the pitch the stance gives it. The same arithmetic as the rig's
 * bones for a bird standing on a perch or on the ground.
 */
export function beakTipAt(chain: BeakChain, stance: BeakStance, bodyAngle: number, curl: number, out: [number, number]): [number, number] {
  let cos = Math.cos(bodyAngle);
  let sin = Math.sin(bodyAngle);
  // The body's centre is kept roughly above the feet (see the rig's placeBody).
  const centreAhead = (chain.centre[0] - chain.hipMid[0]) * cos - (chain.centre[1] - chain.hipMid[1]) * sin;
  let x = stance.forwardShift - CENTRE_OVER_FEET * centreAhead - (chain.hipMid[0] * cos - chain.hipMid[1] * sin);
  let y = stance.hipY - (chain.hipMid[0] * sin + chain.hipMid[1] * cos);
  x += chain.spine[0] * cos - chain.spine[1] * sin;
  y += chain.spine[0] * sin + chain.spine[1] * cos;
  let angle = bodyAngle;
  for (let i = 0; i < 3; i++) {
    const at = chain.neck[i] as XY;
    x += at[0] * cos - at[1] * sin;
    y += at[0] * sin + at[1] * cos;
    angle += (stance.neck[i] as number) + curl / 3;
    cos = Math.cos(angle);
    sin = Math.sin(angle);
  }
  x += chain.head[0] * cos - chain.head[1] * sin;
  y += chain.head[0] * sin + chain.head[1] * cos;
  cos = Math.cos(stance.head);
  sin = Math.sin(stance.head);
  out[0] = x + chain.tip[0] * cos - chain.tip[1] * sin;
  out[1] = y + chain.tip[0] * sin + chain.tip[1] * cos;
  return out;
}

export interface BeakSolution {
  bodyAngle: number;
  /** Extra pitch of the whole neck (a third of it in each joint). */
  curl: number;
  /** How far the tip stays from the goal, bird units (0 when it is reached). */
  miss: number;
}

const tipA: [number, number] = [0, 0];
const tipB: [number, number] = [0, 0];
const tipC: [number, number] = [0, 0];

/**
 * Pitch of the body and curl of the neck that bring the tip of the beak to the goal (`ahead` of
 * the feet, `up` above them), starting from the pose the bird is in. Two unknowns for two
 * coordinates: damped Newton steps on the chain itself. A goal out of reach is approached as far
 * as the body bends.
 */
export function solveBeak(chain: BeakChain, stance: BeakStance, ahead: number, up: number, bodyAngle0: number, curl0 = 0, rest?: XY): BeakSolution {
  let body = clamp(bodyAngle0, REACH_BODY[0], REACH_BODY[1]);
  let curl = clamp(curl0, REACH_CURL[0], REACH_CURL[1]);
  const h = 1e-3;
  // Levenberg-Marquardt: a step that does not bring the tip closer is not taken, and the next
  // one is shorter. A goal out of reach has its nearest point where the chain is stretched out
  // and the plain Newton step there is long and points anywhere: started from the same pose it
  // ended in one place or another as the goal moved, and the drawn head jumped (16 Dec 2026).
  // With a rest pose the answer is the one nearest it: two answers of the chain (the neck curled
  // forward or back) no longer tie, and the one taken does not swap as the goal moves.
  const pull = rest ? REACH_REST_PULL : 0;
  const restBody = rest ? rest[0] : 0;
  const restCurl = rest ? rest[1] : 0;
  const costOf = (dx: number, dy: number, bo: number, cu: number): number =>
    dx * dx + dy * dy + pull * ((bo - restBody) ** 2 + (cu - restCurl) ** 2);
  let lambda = 1e-4;
  beakTipAt(chain, stance, body, curl, tipA);
  let miss = Math.hypot(ahead - tipA[0], up - tipA[1]);
  let cost = costOf(ahead - tipA[0], up - tipA[1], body, curl);
  for (let i = 0; i < 24 && miss >= 1e-5; i++) {
    const ex = ahead - tipA[0];
    const ey = up - tipA[1];
    beakTipAt(chain, stance, body + h, curl, tipB);
    beakTipAt(chain, stance, body, curl + h, tipC);
    const a = (tipB[0] - tipA[0]) / h;
    const c = (tipB[1] - tipA[1]) / h;
    const b = (tipC[0] - tipA[0]) / h;
    const d = (tipC[1] - tipA[1]) / h;
    // (JtJ + damping) step = Jt e
    const m00 = a * a + c * c + pull + lambda;
    const m01 = a * b + c * d;
    const m11 = b * b + d * d + pull + lambda;
    const r0 = a * ex + c * ey + pull * (restBody - body);
    const r1 = b * ex + d * ey + pull * (restCurl - curl);
    const det = m00 * m11 - m01 * m01;
    if (!(Math.abs(det) > 1e-12)) break;
    const nextBody = clamp(body + clamp((m11 * r0 - m01 * r1) / det, -0.4, 0.4), REACH_BODY[0], REACH_BODY[1]);
    const nextCurl = clamp(curl + clamp((m00 * r1 - m01 * r0) / det, -0.8, 0.8), REACH_CURL[0], REACH_CURL[1]);
    beakTipAt(chain, stance, nextBody, nextCurl, tipB);
    const nextCost = costOf(ahead - tipB[0], up - tipB[1], nextBody, nextCurl);
    if (nextCost < cost) {
      body = nextBody;
      curl = nextCurl;
      cost = nextCost;
      miss = Math.hypot(ahead - tipB[0], up - tipB[1]);
      tipA[0] = tipB[0];
      tipA[1] = tipB[1];
      lambda = Math.max(1e-6, lambda / 4);
    } else {
      lambda *= 8;
    }
  }
  beakTipAt(chain, stance, body, curl, tipA);
  return { bodyAngle: body, curl, miss: Math.hypot(ahead - tipA[0], up - tipA[1]) };
}

/**
 * Reaching down into a bowl or onto wood (18 Dec 2026). Measured frame by frame on videos of
 * greys eating and drinking at a bowl (YouTube VVnsZFKCvQQ 4.0-28.75 s, yYO1nBesLeY 34-37.75 s;
 * motor session notes, "motor-yeme-durus-tasarim"): the body tips forward over the gripping feet
 * (-24..+4 deg), the neck opens forward and down out of its S and does not fold back onto the
 * breast (neck against body -20..+15 deg about the upright bird's), it may lengthen a little
 * (1.03-1.30 of its length), and the line from the eye to the tip of the beak points forward and
 * down (-81..-42 deg, median -57). Two birds, ten frames, read to about 10 deg.
 */
/** How the ventral bend of the neck is shared by neck1..3: most at the base, where the S opens. */
export const REACH_BEND_SPREAD: readonly [number, number, number] = [P('body.reach.bendShare1'), P('body.reach.bendShare2'), P('body.reach.bendShare3')];
/** Furthest the neck lengthens for a reach, share of its length (videos: up to 1.30). */
export const REACH_STRETCH_MAX = P('body.reach.stretchMax');
/** Line from the eye to the tip of the beak in the bowl against the horizon, rad: the one held when nothing else asks, and its bounds (videos). */
export const REACH_BEAK_LINE = (P('body.reach.beakLineDeg') * Math.PI) / 180;
const REACH_BEAK_LINE_BOUNDS: XY = [(P('body.reach.beakLineMinDeg') * Math.PI) / 180, (P('body.reach.beakLineMaxDeg') * Math.PI) / 180];
/** How far the neck may fold onto the body (+) or open away from it (-) against the bird's own pose for a reach, rad (videos). */
const REACH_FOLD: XY = [(P('body.reach.foldMinDeg') * Math.PI) / 180, (P('body.reach.foldMaxDeg') * Math.PI) / 180];
/** Ventral bend of the neck within these, rad (the fold above bounds it in practice). */
const REACH_BEND: XY = [-P('body.reach.bendMaxRad'), P('body.reach.bendMaxRad')];
/**
 * Pull of the body, the bend of the neck, its length and the line of the beak back to the bird's
 * own pose, against the squared miss in bird units. The tip has two coordinates and the chain four
 * ways to move: these choose among the answers, the body moving least (a grey at a bowl keeps its
 * body and lets its neck do the reaching). Small enough that a reachable tip is within a tenth of
 * a pixel. The ratios are chosen, no source.
 */
const DOWN_PULL = { body: P('body.reach.pullBody'), bend: P('body.reach.pullBend'), stretch: P('body.reach.pullStretch'), beak: P('body.reach.pullBeak') };
/** Weight of the wall the fold band puts up, against the squared miss: high enough that it is not crossed by a degree. Numerical (sayısal). */
const DOWN_FOLD_WALL = 1e3;

/** The parts of a chain reaching down: the base of the neck (after neck1), the head joint, the eye and the tip, ahead of the feet and above them. */
export interface BeakDownPoints {
  n1: [number, number];
  head: [number, number];
  eye: [number, number];
  tip: [number, number];
}

/** The pose of a reach down: body pitch, ventral bend of the neck, its lengthening and the eye-to-tip line, rad (stretch: share). */
export interface BeakDown {
  bodyAngle: number;
  bend: number;
  stretch: number;
  beak: number;
}

/** Angle of the line from the eye to the tip of the beak against the head's own pitch. */
export function eyeTipLine(chain: BeakChain): number {
  // A chain is not changed once made: the line of the one asked last is kept (one reach asks it thousands of times).
  if (chain === lineChain) return lineKept;
  const eye = chain.eye ?? [0, 0];
  lineKept = Math.atan2(chain.tip[1] - eye[1], chain.tip[0] - eye[0]);
  lineChain = chain;
  return lineKept;
}
let lineChain: BeakChain | null = null;
let lineKept = 0;

/**
 * Where the parts of the chain are for a reach down (see beakTipAt for the frame): the neck bends
 * by bend in REACH_BEND_SPREAD, the joints above the first move out by stretch along the neck (as
 * the rig's stretchedChain does), and the head is held so that the eye-to-tip line is beak.
 */
export function beakDownAt(chain: BeakChain, stance: BeakStance, p: BeakDown, out: BeakDownPoints): BeakDownPoints {
  const k = 1 + Math.max(0, p.stretch);
  let cos = Math.cos(p.bodyAngle);
  let sin = Math.sin(p.bodyAngle);
  const centreAhead = (chain.centre[0] - chain.hipMid[0]) * cos - (chain.centre[1] - chain.hipMid[1]) * sin;
  let x = stance.forwardShift - CENTRE_OVER_FEET * centreAhead - (chain.hipMid[0] * cos - chain.hipMid[1] * sin);
  let y = stance.hipY - (chain.hipMid[0] * sin + chain.hipMid[1] * cos);
  x += chain.spine[0] * cos - chain.spine[1] * sin;
  y += chain.spine[0] * sin + chain.spine[1] * cos;
  let angle = p.bodyAngle;
  for (let i = 0; i < 3; i++) {
    const at = chain.neck[i] as XY;
    const f = i === 0 ? 1 : k;
    x += at[0] * f * cos - at[1] * f * sin;
    y += at[0] * f * sin + at[1] * f * cos;
    if (i === 0) {
      out.n1[0] = x;
      out.n1[1] = y;
    }
    angle += (stance.neck[i] as number) + p.bend * (REACH_BEND_SPREAD[i] as number);
    cos = Math.cos(angle);
    sin = Math.sin(angle);
  }
  x += chain.head[0] * k * cos - chain.head[1] * k * sin;
  y += chain.head[0] * k * sin + chain.head[1] * k * cos;
  out.head[0] = x;
  out.head[1] = y;
  const head = p.beak - eyeTipLine(chain);
  cos = Math.cos(head);
  sin = Math.sin(head);
  const eye = chain.eye ?? [0, 0];
  out.eye[0] = x + eye[0] * cos - eye[1] * sin;
  out.eye[1] = y + eye[0] * sin + eye[1] * cos;
  out.tip[0] = x + chain.tip[0] * cos - chain.tip[1] * sin;
  out.tip[1] = y + chain.tip[0] * sin + chain.tip[1] * cos;
  return out;
}

/** Angle of the neck (base to head) against the body, for a reach down. */
export function neckFold(pts: BeakDownPoints, bodyAngle: number): number {
  return Math.atan2(pts.head[1] - pts.n1[1], pts.head[0] - pts.n1[0]) - bodyAngle;
}

export interface BeakDownSolution extends BeakDown {
  /** How far the tip stays from the goal, bird units. */
  miss: number;
}

const dnA: BeakDownPoints = { n1: [0, 0], head: [0, 0], eye: [0, 0], tip: [0, 0] };
const dnB: BeakDownPoints = { n1: [0, 0], head: [0, 0], eye: [0, 0], tip: [0, 0] };

/**
 * The reach down that brings the tip of the beak to the goal (ahead, up) or, out of reach, as
 * near it as the bounds let it come: body pitch within REACH_BODY, the neck's fold within
 * REACH_FOLD of the bird's own (restFold), its lengthening up to stretchMax, the beak line within
 * beakBounds. Among the answers the one nearest the bird's own pose (rest) by DOWN_PULL.
 * Levenberg-Marquardt on the chain, from start.
 */
export function solveBeakDown(
  chain: BeakChain,
  stance: BeakStance,
  ahead: number,
  up: number,
  start: BeakDown,
  rest: BeakDown,
  restFold: number,
  stretchMax: number,
  beakBounds: XY,
  solid?: {
    depth: (ahead: number, up: number) => number;
    wall: number;
    /** Deepest the tip's way in goes into something solid; after it `wayFree` says whether the way stays in nothing when any one of the four moves by up to `nudge`. */
    way?: (p: BeakDown, nudge: number) => number;
    wayFree?: () => boolean;
  },
): BeakDownSolution {
  // With something solid about, its depth at the tip is one more residual (§170, 18 Dec 2026): the tip does not go into it.
  const R = solid ? (solid.way ? 9 : 8) : 7;
  const lo = [REACH_BODY[0], REACH_BEND[0], 0, beakBounds[0]];
  const hi = [REACH_BODY[1], REACH_BEND[1], Math.max(0, stretchMax), beakBounds[1]];
  const pull = [Math.sqrt(DOWN_PULL.body), Math.sqrt(DOWN_PULL.bend), Math.sqrt(DOWN_PULL.stretch), Math.sqrt(DOWN_PULL.beak)];
  const foldWall = Math.sqrt(DOWN_FOLD_WALL);
  const solidWall = solid ? Math.sqrt(solid.wall) : 0;
  const restV = [rest.bodyAngle, rest.bend, rest.stretch, rest.beak];
  const x = [start.bodyAngle, start.bend, start.stretch, start.beak].map((v, i) => clamp(v, lo[i] as number, hi[i] as number));
  const pose = (v: number[]): BeakDown => ({ bodyAngle: v[0] as number, bend: v[1] as number, stretch: v[2] as number, beak: v[3] as number });
  const asked: BeakDown = { bodyAngle: 0, bend: 0, stretch: 0, beak: 0 };
  // Residuals: the miss (2), the pulls (4), the fold beyond its band (1).
  const residuals = (v: number[], pts: BeakDownPoints, out: number[], withWay: boolean): number[] => {
    asked.bodyAngle = v[0] as number;
    asked.bend = v[1] as number;
    asked.stretch = v[2] as number;
    asked.beak = v[3] as number;
    beakDownAt(chain, stance, asked, pts);
    out[0] = pts.tip[0] - ahead;
    out[1] = pts.tip[1] - up;
    for (let i = 0; i < 4; i++) out[2 + i] = (pull[i] as number) * ((v[i] as number) - (restV[i] as number));
    const fold = neckFold(pts, v[0] as number) - restFold;
    const over = fold > REACH_FOLD[1] ? fold - REACH_FOLD[1] : fold < REACH_FOLD[0] ? fold - REACH_FOLD[0] : 0;
    out[6] = foldWall * over;
    if (solid) out[7] = solidWall * solid.depth(pts.tip[0], pts.tip[1]);
    if (withWay && solid?.way) out[8] = solidWall * solid.way(asked, h);
    return out;
  };
  const sumSq = (r: number[], n: number): number => {
    let s = 0;
    for (let i = 0; i < n; i++) s += (r[i] as number) * (r[i] as number);
    return s;
  };
  const h = 1e-4;
  const r = residuals(x, dnA, new Array(R).fill(0), true);
  let cost = sumSq(r, R);
  // The way in of the point last moved to is in nothing, and stays so for the small moves its slope is measured by.
  let free = solid?.wayFree?.() ?? false;
  const rb = new Array(R).fill(0);
  const J: number[][] = [0, 1, 2, 3].map(() => new Array(R).fill(0));
  const M: number[][] = [0, 1, 2, 3].map(() => [0, 0, 0, 0]);
  const diag = [0, 0, 0, 0];
  const g = [0, 0, 0, 0];
  const v = [0, 0, 0, 0];
  const next = [0, 0, 0, 0];
  let lambda = 1e-4;
  // The Jacobian is that of the point last moved to: a step turned down leaves it as it was (and is
  // not measured again; 18 Dec 2026, half the steps of a reach's solve were turned down).
  let fresh = false;
  for (let it = 0; it < 200; it++) {
    for (let c = 0; c < 4 && !fresh; c++) {
      for (let i = 0; i < 4; i++) v[i] = x[i] as number;
      v[c] = (v[c] as number) + h;
      residuals(v, dnB, rb, !free);
      if (free) rb[8] = 0;
      for (let i = 0; i < R; i++) (J[c] as number[])[i] = ((rb[i] as number) - (r[i] as number)) / h;
    }
    // (JtJ + lambda diag) step = -Jt r, solved by elimination.
    for (let a = 0; a < 4 && !fresh; a++) {
      const ja = J[a] as number[];
      for (let b = a; b < 4; b++) {
        const jb = J[b] as number[];
        let s = 0;
        for (let i = 0; i < R; i++) s += ja[i]! * jb[i]!;
        (M[a] as number[])[b] = s;
        (M[b] as number[])[a] = s;
      }
      let s = 0;
      for (let i = 0; i < R; i++) s -= ja[i]! * (r[i] as number);
      g[a] = s;
      diag[a] = (M[a] as number[])[a] as number;
    }
    fresh = true;
    for (let a = 0; a < 4; a++) (M[a] as number[])[a] = (diag[a] as number) * (1 + lambda) + 1e-12;
    const step = solve4(M, g);
    if (!step) break;
    // Solved to well under a thousandth of a pixel: a step this small moves the tip by nothing to be seen.
    if (step.every((v) => Math.abs(v) < 1e-7)) break;
    for (let i = 0; i < 4; i++) next[i] = clamp((x[i] as number) + clamp(step[i] as number, -0.4, 0.4), lo[i] as number, hi[i] as number);
    // No better before its way in is counted (which only adds): turned down without looking at the way.
    residuals(next, dnB, rb, false);
    let nextCost = sumSq(rb, Math.min(R, 8));
    if (nextCost < cost && R > 8) {
      rb[8] = solidWall * (solid?.way?.(asked, h) ?? 0);
      nextCost += (rb[8] as number) * (rb[8] as number);
    }
    if (nextCost < cost) {
      free = solid?.wayFree?.() ?? false;
      const moved = next.reduce((s, v, i) => Math.max(s, Math.abs(v - (x[i] as number))), 0);
      for (let i = 0; i < 4; i++) x[i] = next[i] as number;
      for (let i = 0; i < R; i++) r[i] = rb[i] as number;
      cost = nextCost;
      fresh = false;
      lambda = Math.max(1e-7, lambda / 4);
      if (moved < 1e-6) break;
    } else {
      lambda *= 8;
      if (lambda > 1e8) break;
    }
  }
  beakDownAt(chain, stance, pose(x), dnA);
  return { ...pose(x), miss: Math.hypot(dnA.tip[0] - ahead, dnA.tip[1] - up) };
}

/** Room for solve4 (and its answer, good until it is asked again). */
const elim: number[][] = [0, 1, 2, 3].map(() => [0, 0, 0, 0, 0]);
const solved = [0, 0, 0, 0];
/** M v = g for a 4 x 4 M, by elimination with the largest pivot; null when M is singular. */
function solve4(M: number[][], g: number[]): number[] | null {
  const a = elim;
  for (let i = 0; i < 4; i++) {
    const from = M[i] as number[];
    const row = a[i] as number[];
    for (let k = 0; k < 4; k++) row[k] = from[k] as number;
    row[4] = g[i] as number;
  }
  for (let c = 0; c < 4; c++) {
    let p = c;
    for (let i = c + 1; i < 4; i++) if (Math.abs((a[i] as number[])[c]!) > Math.abs((a[p] as number[])[c]!)) p = i;
    if (!(Math.abs((a[p] as number[])[c]!) > 1e-14)) return null;
    if (p !== c) {
      const row = a[c] as number[];
      a[c] = a[p] as number[];
      a[p] = row;
    }
    const pr = a[c] as number[];
    for (let i = c + 1; i < 4; i++) {
      const row = a[i] as number[];
      const f = row[c]! / pr[c]!;
      for (let k = c; k < 5; k++) row[k] = row[k]! - f * pr[k]!;
    }
  }
  const v = solved;
  for (let i = 3; i >= 0; i--) {
    const row = a[i] as number[];
    let s = row[4]!;
    for (let k = i + 1; k < 4; k++) s -= row[k]! * v[k]!;
    v[i] = s / row[i]!;
  }
  return v;
}

/** Bounds of the beak line at the share ws of the way from the bird's own line (free) to the bowl's. */
export function reachBeakBounds(free: number, ws: number): XY {
  return [lerp(free, REACH_BEAK_LINE_BOUNDS[0], ws), lerp(free, REACH_BEAK_LINE_BOUNDS[1], ws)];
}

