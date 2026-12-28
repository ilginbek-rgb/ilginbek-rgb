/**
 * The posture of a reach of the beak, as the body holds it (18 Dec 2026, §170).
 *
 * The behaviour gives a point for the tip of the beak and the share `k` of the way to it (the
 * motor circuit's own: the pull of the muscles and the mass of the neck, core/neuro/motor). The
 * chain from the feet to the tip (the living model's, as the drawing carries it) is solved here
 * for the whole reach: the body tips forward, the neck bends and lengthens, the head points the
 * beak down (pose.ts, solveBeakDown, from videos of greys at a bowl), or, to another bird, the
 * neck curls to the side (solveBeak). What is solid keeps the tip out (World.solidDepth).
 *
 * The posture is the bird's own pose plus `k` times the shape `d` of the whole reach, joint by
 * joint. The shape follows the solved one through the body's own inertia (a critically damped
 * second-order follow, `body.reachShapeOmega`): it never jumps where the answer of the chain
 * jumps. When the behaviour lets the reach go, `k` comes back by the same mass and neck as in
 * every draw-back of the beak (`mot.neckMassMs`, `mot.neckTauMs`), not at once.
 *
 * The tip touches what it reaches for where the posture's tip has come the share
 * `mot.contactReach` of the way from where the bird's own pose holds it to the point: read off
 * the posture, not off `k` (a tip held off by something solid does not touch).
 *
 * The drawing draws this posture and smooths none of it. Pure: no three.js, no DOM.
 */
import { P } from '../params';
import type { BirdMode, PoseChannels } from '../types';
import { CENTRE_OVER_FEET, REACH_BEAK_LINE, poseOmega, springStep, REACH_BEND_SPREAD, REACH_LEAN, REACH_STRETCH_MAX, beakDownAt, beakTipAt, eyeTipLine, lerp, mapPose, neckFold, reachBeakBounds, smoothstep, solveBeak, solveBeakDown } from './pose';
import type { BeakChain, BeakDown, BeakDownPoints, BeakStance, JointAngles } from './pose';

type XY = [number, number];

/**
 * The joints between the feet and the tip of the beak, each in its parent's frame (bird units):
 * the living bird's model as the drawing carries it (renderer/rig: the skeleton's hips, centre,
 * spine, tip and eye; the neck and the head where the model's skin puts them).
 * tests/unit/reachPose.test.ts holds the two equal. Model geometry (model geometrisi): the numbers are
 * the drawn model's own, not parameters of the bird.
 */
export const BEAK_CHAIN: BeakChain = {
  hipMid: [0.035, -0.06],
  centre: [0.1, 0],
  spine: [0.17, 0.012],
  neck: [
    [0.10388939165788946, -0.025139589632895726],
    [0.049490460372769995, -0.014904507106620068],
    [0.044264487742440184, -0.02668529791663113],
  ],
  head: [0.047755246344542424, -0.019770848402940952],
  tip: [0.17, -0.066],
  eye: [0.062, 0.02],
};

/** Radius of the toes round what they grip: the middle of the hips stands this much higher. */
export const TOE_RADIUS = P('body.toeRadius');
/** The curl of a neck reaching to the side is shared equally by its three joints (model geometry: three equal joints, no number of the body). */
export const SIDE_SPREAD: readonly [number, number, number] = [1 / 3, 1 / 3, 1 / 3];
/** Share of the body turned to the side (|cos| of its turn) from which a reach begins to be made, and from which in full. */
const BOWL_TURN_FROM = P('body.bowlTurnFrom');
const BOWL_TURN_FULL = P('body.bowlTurnFull');
/** Steps in which the side reach is followed out from the bird's own pose (one answer of the chain, the one its pose leads to). Numerical (sayısal). */
const SIDE_STEPS = 8;
/**
 * Shares of the way at which the tip's way in is kept out of what is solid (where it comes near the
 * point). Near the end they lie 0.005 of the way apart, a share in which the tip moves about half a
 * DIP there: spaced 0.03 apart (0.9, 0.93) the rim of a cup lay between two of them and the tip went
 * 0.5 DIP into it on its way in and out (T2, §195, probe of 22 Dec 2026, seed 7: at k 0.91 to 0.94).
 * Numerical (sayısal): where the solver checks, not a property of the body.
 */
const WAY_SHARES: readonly number[] = [0.6, 0.7, 0.8, ...Array.from({ length: 30 }, (_, i) => 0.85 + i * 0.005)];
/** The tip's greatest speed along the way is taken this much over its bound, against the rounding of the numbers (§198). Numerical (sayısal). */
const WAY_SPEED_MARGIN = 1 + 1e-9;
/** Lengths of a chain's parts, for waySpeed; `trunk`: all of it below the second joint of the neck. */
interface ChainLengths { n0: number; n1: number; n2: number; hd: number; tip: number; trunk: number }
function chainLengths(chain: BeakChain): ChainLengths {
  const len = (v: readonly number[]): number => Math.hypot(v[0] as number, v[1] as number);
  const n = chain.neck;
  const n0 = len(n[0]);
  return {
    n0,
    n1: len(n[1]),
    n2: len(n[2]),
    hd: len(chain.head),
    tip: len(chain.tip),
    trunk: CENTRE_OVER_FEET * Math.hypot(chain.centre[0] - chain.hipMid[0], chain.centre[1] - chain.hipMid[1]) + len(chain.hipMid) + len(chain.spine) + n0,
  };
}
const BEND_SPREAD_ABS = REACH_BEND_SPREAD.map(Math.abs) as [number, number, number];
/**
 * How fast the tip of the beak can move at most along the way in from `from` (share 0) to `to`
 * (share 1), bird units per share (§198, 22 Dec 2026). Along the way each angle and length of the
 * chain changes at a steady rate; a turn of a joint by an angle moves the tip no further than the
 * angle times the length of the chain beyond the joint, a lengthening of the neck no further than
 * the lengthening times the parts it draws out, the lean as far as it shifts the body. The sum of
 * these bounds the tip's speed (beakDownAt is the chain).
 */
/** How far the tip can move at most, bird units, when one of the four of `to` moves by up to `nudge`: the greatest of the bounds in waySpeed. */
function wayNudge(l: ChainLengths, from: BeakDown, to: BeakDown, nudge: number): number {
  const reach = l.n1 + l.n2 + l.hd;
  const f = 1 + Math.max(0, from.stretch, to.stretch + nudge);
  const [s0, s1, s2] = BEND_SPREAD_ABS;
  return nudge * Math.max(l.trunk + f * reach, f * reach * (s0 + s1 + s2), reach, l.tip);
}
function waySpeed(l: ChainLengths, from: BeakDown, to: BeakDown): number {
  const { n0, n1, n2, hd } = l;
  const f = 1 + Math.max(0, from.stretch, to.stretch);
  const [s0, s1, s2] = BEND_SPREAD_ABS;
  const body = l.trunk + f * (n1 + n2 + hd);
  const bend = f * (n1 * s0 + n2 * (s0 + s1) + hd * (s0 + s1 + s2));
  const stretch = n1 + n2 + hd;
  return Math.abs(REACH_LEAN) + Math.abs(to.bodyAngle - from.bodyAngle) * body + Math.abs(to.bend - from.bend) * bend + Math.abs(to.stretch - from.stretch) * stretch + Math.abs(to.beak - from.beak) * l.tip;
}

/**
 * Weight of the depth of the tip in something solid against the squared miss (as the fold's wall).
 * Stiffer (1e6) the straight way in of the joints could not get past a bowl's near wall to the
 * water at all, and the bird drank on without end (probe of 18 Dec 2026, seed 2024). Numerical (sayısal).
 */
const SOLID_WALL = 1e3;

const OMEGA = P('body.reachShapeOmega');
const CONTACT = P('mot.contactReach');
const TAU_NECK = P('mot.neckTauMs') / 1000;
const TAU_MASS = P('mot.neckMassMs') / 1000;

/**
 * The shape of the whole reach, indices of `d`: the pitch of the body and the angle of the head in
 * the room (rad, as the chain has them at the end of the reach), the bend, the curl and the
 * lengthening of the neck, and the share of the lean forward (as far as the body has come round).
 * The posture at the share k is the bird's own pose k of the way to it (`applyReach`): at k = 1
 * it is this shape, whatever the bird's own pose (the drawing's, smoothed, or the core's).
 */
export const D_BODY = 0;
export const D_BEND = 1;
export const D_CURL = 2;
export const D_STRETCH = 3;
export const D_HEAD = 4;
export const D_LEAN = 5;
const N = 6;

/** The posture of a reach, as the bird's place holds it (absent: the bird is in its own pose). */
export interface ReachPose {
  /** Share of the way (the motor's), its speed per second, and the muscles' pull behind it. */
  k: number;
  kV: number;
  y: number;
  /** The shape of the whole reach (`D_*`), and how fast each part of it changes, per second. */
  d: number[];
  dV: number[];
  /** The shape last solved for the reach under way, that `d` goes to (none when the reach is let go). */
  to?: number[];
}

/**
 * The pose channels a reach is put on (core/body/pose mapPose), as the body carries them: each
 * follows the channel the behaviour sets through the spring the drawing has always smoothed it
 * with (poseOmega). The behaviour sets them in steps (the head up to 0.66 rad in one 62 ms tick,
 * seed 123, 18 Dec 2026); a reach put on the steps themselves jerked the drawn head by 4-6 DIP a
 * frame, and taken up right after a landing by 10.8 DIP, where the drawing's own smoothing still
 * lagged (motion film, seeds 7, 51, 123). Carried here, the core's posture and the drawn one are
 * the same, and both move as a body moves.
 */
export const CARRY_CHANNELS = ['bodyPitch', 'crouch', 'lean', 'headPitch', 'headTuck'] as const;

/** The carried channels (CARRY_CHANNELS order) and how fast each moves, per second. */
export interface ReachCarry {
  x: number[];
  v: number[];
}

/** The carried channels `h` seconds on, following `pose` (a new carry starts where the pose is). */
export function carryPose(c: ReachCarry | undefined, pose: PoseChannels, h: number): ReachCarry {
  if (!c) return { x: CARRY_CHANNELS.map((k) => pose[k]), v: CARRY_CHANNELS.map(() => 0) };
  const s = { x: 0, v: 0 };
  for (let i = 0; i < CARRY_CHANNELS.length; i++) {
    const k = CARRY_CHANNELS[i] as (typeof CARRY_CHANNELS)[number];
    s.x = c.x[i] as number;
    s.v = c.v[i] as number;
    springStep(s, pose[k], poseOmega(k), h);
    c.x[i] = s.x;
    c.v[i] = s.v;
  }
  return c;
}

/** The pose with the carried channels in place of those the behaviour set. */
export function carriedPose(pose: PoseChannels, c: ReachCarry | undefined): PoseChannels {
  if (!c) return pose;
  const out = { ...pose };
  for (let i = 0; i < CARRY_CHANNELS.length; i++) out[CARRY_CHANNELS[i] as (typeof CARRY_CHANNELS)[number]] = c.x[i] as number;
  return out;
}

/** The bird's own joints as the core has them (the pose channels mapped as the drawing maps them, the model's head untucked). */
export function ownJoints(pose: PoseChannels, mode: BirdMode): JointAngles {
  return mapPose({ ...pose, headTuck: 0 }, mode, 1);
}

/** The chain with the neck drawn out by `stretch` (share of its length): the joints above the first move out along it. */
export function stretchedChain(stretch: number): BeakChain {
  const c = BEAK_CHAIN;
  const k = 1 + Math.max(0, stretch);
  const n = c.neck;
  return { ...c, neck: [n[0], [n[1][0] * k, n[1][1] * k], [n[2][0] * k, n[2][1] * k]], head: [c.head[0] * k, c.head[1] * k] };
}

function headOf(j: JointAngles): number {
  return j.bodyAngle + j.neckPitch[0] + j.neckPitch[1] + j.neckPitch[2] + j.headPitch;
}

/**
 * The joints of the posture: the bird's own `j` with the share `k` of the shape `d` put on it, in
 * place. The drawing does the same with its own `j` (renderer/rig/placeholderRig).
 */
export function applyReach(j: JointAngles, k: number, d: readonly number[]): JointAngles {
  const head0 = headOf(j);
  const head = head0 + k * ((d[D_HEAD] as number) - head0);
  const body = j.bodyAngle + k * ((d[D_BODY] as number) - j.bodyAngle);
  j.bodyAngle = body;
  let neck = 0;
  for (let i = 0; i < 3; i++) {
    j.neckPitch[i] = (j.neckPitch[i] as number) + k * ((d[D_BEND] as number) * (REACH_BEND_SPREAD[i] as number) + (d[D_CURL] as number) * (SIDE_SPREAD[i] as number));
    neck += j.neckPitch[i] as number;
  }
  j.neckStretch = (1 + j.neckStretch) * (1 + Math.max(0, k * (d[D_STRETCH] as number))) - 1;
  j.headPitch = head - (body + neck);
  j.forwardShift += REACH_LEAN * k * (d[D_LEAN] as number);
  return j;
}

const pts: BeakDownPoints = { n1: [0, 0], head: [0, 0], eye: [0, 0], tip: [0, 0] };
const tipOut: XY = [0, 0];

/** Where the tip of the beak is for these joints: ahead of the feet and above them, bird units, in the body's middle plane. */
export function tipOf(j: JointAngles, out: XY = tipOut): XY {
  const chain = stretchedChain(j.neckStretch);
  const neckSum = j.neckPitch[0] + j.neckPitch[1] + j.neckPitch[2];
  const stance: BeakStance = { forwardShift: j.forwardShift, hipY: j.hipHeight + TOE_RADIUS, neck: j.neckPitch, head: j.bodyAngle + neckSum + j.headPitch };
  return beakTipAt(chain, stance, j.bodyAngle, 0, out);
}

function cloneJ(j: JointAngles): JointAngles {
  return { ...j, neckPitch: [j.neckPitch[0], j.neckPitch[1], j.neckPitch[2]] };
}

/** Where a reach goes, as the core sees it. */
export interface ReachGoal {
  /** The point for the tip, in the room (DIP). */
  x: number;
  y: number;
  /** From the side (another bird), or from above (a bowl, wood). */
  side: boolean;
}

/** Where the bird stands and how it is turned. */
export interface ReachBody {
  x: number;
  y: number;
  facing: 1 | -1;
  /** The body's turn in the floor plan (world/bodyYaw), rad. */
  heading: number;
  mode: BirdMode;
  /** DIP per bird unit (the bird's length in DIP times its model scale). */
  scale: number;
}

/** Share of the middle plane's way that shows across the room, signed (cos of the heading). */
function alongOf(b: ReachBody): number {
  return Math.cos(b.heading);
}

/** How far the body is turned to the point: the reach is made as far as the body has come round to it (0..1). */
export function turnShare(b: ReachBody): number {
  return smoothstep(BOWL_TURN_FROM, BOWL_TURN_FULL, alongOf(b) * b.facing);
}

/** The point in the chain's frame: ahead of the feet in the middle plane, and above them (bird units). */
function local(b: ReachBody, x: number, y: number): XY {
  const along = alongOf(b);
  const a = Math.abs(along) < 1e-3 ? (along < 0 ? -1e-3 : 1e-3) : along;
  return [(x - b.x) / (b.scale * a), (b.y - y) / b.scale];
}

/**
 * The shape of the whole reach to `goal` against the bird's own joints `own`, scaled by how far
 * the body has come round to it. `from` is the shape the posture has now: the answer is sought
 * from there (the one the posture leads to). `depth(x, y, z)` is how deep a point in the room is in
 * something solid (DIP; `z` how far it is beside the plane the feet are in, by the body's turn); `room(x, y, z)`, if given, how far a point is at least from it (DIP), the
 * way in then stepping along by it (the same answer, fewer looks).
 */
export function solveShape(own: JointAngles, b: ReachBody, goal: ReachGoal, from: readonly number[] | null, depth: (x: number, y: number, z: number) => number, whole = false, room?: (x: number, y: number, z: number) => number): number[] {
  // `whole`: the reach as it is once the body is round to the point (whether the beak gets there at all).
  const share = whole ? 1 : turnShare(b);
  const out = new Array(N).fill(0);
  if (!(share > 1e-3)) {
    out[D_BODY] = own.bodyAngle;
    out[D_HEAD] = headOf(own);
    return out;
  }
  const [ahead, up] = local(b, goal.x, goal.y);
  const chain = stretchedChain(own.neckStretch);
  const neckSum = own.neckPitch[0] + own.neckPitch[1] + own.neckPitch[2];
  const headFree = own.bodyAngle + neckSum + own.headPitch;
  const hipY = own.hipHeight + TOE_RADIUS;
  if (goal.side) {
    // To another bird's head or body the beak comes from the side, held as the pose holds it and
    // pointing the way it goes: the neck curls, it is not drawn out.
    const stance: BeakStance = { forwardShift: own.forwardShift, hipY, neck: own.neckPitch, head: headFree };
    const free = beakTipAt(chain, stance, own.bodyAngle, 0, [0, 0]);
    const toward = Math.atan2(up - free[1], ahead - free[0]);
    const rest: XY = [own.bodyAngle, 0];
    let sol = { bodyAngle: own.bodyAngle, curl: 0, miss: 0 };
    for (let s = 1; s <= SIDE_STEPS; s++) {
      const ws = s / SIDE_STEPS;
      stance.head = lerp(headFree, toward, ws);
      stance.forwardShift = own.forwardShift + REACH_LEAN * ws;
      sol = solveBeak(chain, stance, lerp(free[0], ahead, ws), lerp(free[1], up, ws), sol.bodyAngle, sol.curl, rest);
    }
    out[D_BODY] = sol.bodyAngle;
    out[D_CURL] = sol.curl;
    out[D_HEAD] = toward;
    out[D_LEAN] = 1;
  } else {
    // Into a bowl or onto wood the head comes down from above.
    const stance: BeakStance = { forwardShift: own.forwardShift + REACH_LEAN, hipY, neck: own.neckPitch, head: headFree };
    const ownDown: BeakDown = { bodyAngle: own.bodyAngle, bend: 0, stretch: 0, beak: headFree + eyeTipLine(chain) };
    const freePts = beakDownAt(chain, { ...stance, forwardShift: own.forwardShift }, ownDown, pts);
    const restFold = neckFold(freePts, own.bodyAngle);
    const rest: BeakDown = { ...ownDown, beak: REACH_BEAK_LINE };
    // Sought from the shape the posture has (as a whole reach), or from the bird's own pose.
    const lean = from ? (from[D_LEAN] as number) : 0;
    const s0 = from && lean > 0.5 && from[D_CURL] === 0 ? { bodyAngle: own.bodyAngle + ((from[D_BODY] as number) - own.bodyAngle) / lean, bend: (from[D_BEND] as number) / lean, stretch: (from[D_STRETCH] as number) / lean, beak: ownDown.beak + ((from[D_HEAD] as number) - headFree) / lean } : ownDown;
    const along = alongOf(b);
    const aside = Math.sin(b.heading);
    const solid = (tx: number, ty: number): number => {
      return depth(b.x + tx * b.scale * along, b.y - ty * b.scale, tx * b.scale * aside) / b.scale;
    };
    // The tip's way in is kept out of what is solid too (the last part of it, where it comes near):
    // the posture at the share k is the bird's own pose k of the way to this one (applyReach).
    // With the room about the tip known, the shares the tip cannot reach anything solid by are not
    // looked at (§198): where it was `r` from everything at the share k0, it has not gone `r` by k
    // while (k - k0) times its greatest speed is less than r, and it is in nothing there.
    const wayPts: BeakDownPoints = { n1: [0, 0], head: [0, 0], eye: [0, 0], tip: [0, 0] };
    const lengths = chainLengths(chain);
    const wayStance: BeakStance = { ...stance };
    const at: BeakDown = { bodyAngle: 0, bend: 0, stretch: 0, beak: 0 };
    let wayFree = false;
    const way = (p: BeakDown, nudge: number): number => {
      let deepest = 0;
      // The way is free for small moves of the posture too where every point of it has more room than they can use up.
      const spare = room ? wayNudge(lengths, ownDown, p, nudge) * WAY_SPEED_MARGIN : 0;
      wayFree = room !== undefined;
      const speed = room ? waySpeed(lengths, ownDown, p) * WAY_SPEED_MARGIN : 0;
      let freeK = 0;
      let free = 0;
      for (const k of WAY_SHARES) {
        if ((k - freeK) * speed < free - spare) continue;
        at.bodyAngle = lerp(ownDown.bodyAngle, p.bodyAngle, k);
        at.bend = k * p.bend;
        at.stretch = k * p.stretch;
        at.beak = lerp(ownDown.beak, p.beak, k);
        wayStance.forwardShift = own.forwardShift + REACH_LEAN * k;
        beakDownAt(chain, wayStance, at, wayPts);
        const d = solid(wayPts.tip[0], wayPts.tip[1]);
        deepest = Math.max(deepest, d);
        if (room && !(d > 0)) {
          freeK = k;
          free = room(b.x + wayPts.tip[0] * b.scale * along, b.y - wayPts.tip[1] * b.scale, wayPts.tip[0] * b.scale * aside) / b.scale;
        } else free = 0;
        if (!(free > spare)) wayFree = false;
      }
      return deepest;
    };
    const sol = solveBeakDown(chain, stance, ahead, up, s0, rest, restFold, REACH_STRETCH_MAX, reachBeakBounds(ownDown.beak, 1), { depth: solid, wall: SOLID_WALL, way, wayFree: () => wayFree });
    out[D_BODY] = sol.bodyAngle;
    out[D_BEND] = sol.bend;
    out[D_STRETCH] = sol.stretch;
    out[D_HEAD] = sol.beak - eyeTipLine(chain);
    out[D_LEAN] = 1;
  }
  // As far as the body has come round to the point: that share of the way from its own pose.
  out[D_BODY] = own.bodyAngle + share * ((out[D_BODY] as number) - own.bodyAngle);
  out[D_HEAD] = headFree + share * ((out[D_HEAD] as number) - headFree);
  for (const i of [D_BEND, D_CURL, D_STRETCH, D_LEAN]) out[i] = (out[i] as number) * share;
  return out;
}

/** The shape follows the solved one `to` for `h` seconds as a critically damped body does (exact for a goal held over the piece). */
export function followShape(p: ReachPose, to: readonly number[], h: number): void {
  if (!(h > 0)) return;
  const w = OMEGA;
  const e = Math.exp(-w * h);
  for (let i = 0; i < N; i++) {
    const x0 = (p.d[i] as number) - (to[i] as number);
    const v0 = p.dV[i] as number;
    const c = v0 + w * x0;
    p.d[i] = (to[i] as number) + (x0 + c * h) * e;
    p.dV[i] = (c - w * (x0 + c * h)) * e;
  }
}

/**
 * The share follows `want` for `h` seconds as the mass and the neck move every reach and every
 * draw-back of the beak (the motor circuit's own dynamics, ms steps): a reach no motor carries,
 * and a reach let go (want 0).
 */
export function drive(p: ReachPose, want: number, h: number): void {
  if (!(h > 0)) return;
  // The pull goes to what is wanted with the mass's time, the neck follows the pull with its own:
  // two lags one after the other, moved on exactly over the piece (any length of it).
  const em = Math.exp(-h / TAU_MASS);
  const en = Math.exp(-h / TAU_NECK);
  const y0 = p.y - want;
  const b = Math.abs(TAU_MASS - TAU_NECK) < 1e-9 ? 0 : (y0 * TAU_MASS) / (TAU_MASS - TAU_NECK);
  const a = p.k - want - b;
  p.y = want + y0 * em;
  const k = want + a * en + b * em;
  p.kV = -(a / TAU_NECK) * en - (b / TAU_MASS) * em;
  p.k = k < 0 ? 0 : k > 1 ? 1 : k;
}

/** The reach has come all the way back and the body is still: nothing is left of it. */
export function settled(p: ReachPose): boolean {
  return p.k < 1e-4 && Math.abs(p.y) < 1e-4 && Math.abs(p.kV) < 1e-3;
}

/**
 * The share of `k` at which the posture's tip has come `mot.contactReach` of the way from where
 * the bird's own pose holds it to the point (bisection on the posture with the shape `d`); above 1
 * when it does not get there (something solid in the way, or the shape not yet come round to it): the
 * whole reach has to end no further from the point, whatever way, than the share of the way that a touch
 * leaves (24 Dec 2026, §304: only how far it had come along the way was asked, and a neck folded over a bowl
 * close before the feet "touched" its water with the tip 30 DIP beyond the far wall).
 */
export function contactShare(own: JointAngles, b: ReachBody, goal: { x: number; y: number }, d: readonly number[]): number {
  const [ahead, up] = local(b, goal.x, goal.y);
  const free = tipOf(own, [0, 0]);
  const dx = ahead - free[0];
  const dy = up - free[1];
  const len2 = dx * dx + dy * dy;
  if (!(len2 > 1e-12)) return 0;
  const shareAt = (k: number): number => {
    const t = tipOf(applyReach(cloneJ(own), k, d));
    return ((t[0] - free[0]) * dx + (t[1] - free[1]) * dy) / len2;
  };
  if (shareAt(1) < CONTACT) return 2;
  const end = tipOf(applyReach(cloneJ(own), 1, d), [0, 0]);
  if (Math.hypot(end[0] - ahead, end[1] - up) > (1 - CONTACT) * Math.sqrt(len2)) return 2;
  let lo = 0;
  let hi = 1;
  for (let i = 0; i < 24; i++) {
    const m = 0.5 * (lo + hi);
    if (shareAt(m) >= CONTACT) hi = m;
    else lo = m;
  }
  return hi;
}

/** Where the posture puts the tip of the beak, in the room (DIP); `z`: how far beside the plane the feet are in, by the body's turn. */
export function tipInRoom(own: JointAngles, b: ReachBody, k: number, d: readonly number[]): { x: number; y: number; z: number } {
  const t = tipOf(applyReach(cloneJ(own), k, d));
  return { x: b.x + t[0] * b.scale * alongOf(b), y: b.y - t[1] * b.scale, z: t[0] * b.scale * Math.sin(b.heading) };
}

/** A posture at rest (nothing of a reach in it). */
export function restPose(): ReachPose {
  return { k: 0, kV: 0, y: 0, d: new Array(N).fill(0), dV: new Array(N).fill(0) };
}
