/**
 * Pure interpolation of the bird between two snapshots (they arrive at ~20 Hz, frames are drawn
 * more often) and the frame-rate policy. No three.js, no DOM.
 */
import { P } from '../../core/params';
import type { BirdKinematics, FootPose, HopView, PoseChannels, Snapshot } from '../../core/types';
import { hopNow } from '../../core/world/hop';

const mix = (a: number, b: number, t: number): number => a + (b - a) * t;
/** How far the stroke of the wings runs on from one snapshot to the next, rad. */
const BEAT_PER_SNAPSHOT = 2 * Math.PI * P('flight.wingbeatHz') * (P('sim.motionTickMs') / 1000);
/** Body centre above the feet of a standing bird, share of the body length (the core's own value). */
const CENTRE_HEIGHT = P('world.centreHeightLen');

/**
 * Height of the body centre of a snapshot, room DIP. The anchor is the feet on a surface and the
 * body centre in flight; the centre is the one point both ways of moving share (the core takes off
 * and lands from it: travel `tr.y0 -= ch`), so it is the point a change of mode is drawn through.
 */
function centreY(b: BirdKinematics): number {
  const y = b.lag ? b.y + b.lag.y : b.y;
  return b.mode === 'flying' ? y : y - CENTRE_HEIGHT * b.lengthDip;
}

/** The body's place along x: it may not be over its feet (`BirdKinematics.lag`). */
const bodyX = (b: BirdKinematics): number => (b.lag ? b.x + b.lag.x : b.x);

/** `out` with the way from the feet to the body blended, its body kept at `x` and its centre at height `cy`. */
function withLag(out: BirdKinematics, a: BirdKinematics, b: BirdKinematics, k: number, x: number, cy: number): void {
  delete out.lag;
  if (a.lag || b.lag) out.lag = { x: mix(a.lag?.x ?? 0, b.lag?.x ?? 0, k), y: mix(a.lag?.y ?? 0, b.lag?.y ?? 0, k) };
  out.x = out.lag ? x - out.lag.x : x;
  out.y = anchorY(out, cy);
}

/** The anchor of `like`'s way of moving whose body centre is at height `cy`. */
function anchorY(like: BirdKinematics, cy: number): number {
  const y = like.mode === 'flying' ? cy : cy + CENTRE_HEIGHT * like.lengthDip;
  return like.lag ? y - like.lag.y : y;
}

/** The body of the drawn bird at `x`, its centre at height `cy`: the feet with it, or, where they hold wood that moved, where they are (`BirdKinematics.lag`). */
function moveBody(out: BirdKinematics, x: number, cy: number): void {
  if (!out.lag) {
    out.x = x;
    out.y = anchorY(out, cy);
    return;
  }
  const foot = out.y;
  out.lag = { x: x - out.x, y: 0 };
  out.lag.y = anchorY(out, cy) - foot;
}

function mixPhase(a: number, b: number, t: number): number {
  let d = (b - a) % 1;
  if (d > 0.5) d -= 1;
  if (d < -0.5) d += 1;
  const v = (a + d * t) % 1;
  return v < 0 ? v + 1 : v;
}

function mixFoot(a: FootPose, b: FootPose, t: number): FootPose {
  return { grip: mix(a.grip, b.grip, t), lift: mix(a.lift, b.lift, t), reach: mix(a.reach, b.reach, t) };
}

export function mixPose(a: PoseChannels, b: PoseChannels, t: number): PoseChannels {
  return {
    bodyPitch: mix(a.bodyPitch, b.bodyPitch, t),
    crouch: mix(a.crouch, b.crouch, t),
    fluff: mix(a.fluff, b.fluff, t),
    lean: mix(a.lean, b.lean, t),
    headYaw: mix(a.headYaw, b.headYaw, t),
    headPitch: mix(a.headPitch, b.headPitch, t),
    headRoll: mix(a.headRoll, b.headRoll, t),
    headTuck: mix(a.headTuck, b.headTuck, t),
    headReach: mix(a.headReach, b.headReach, t),
    beakOpen: mix(a.beakOpen, b.beakOpen, t),
    eyeClosed: mix(a.eyeClosed, b.eyeClosed, t),
    wingSpread: mix(a.wingSpread, b.wingSpread, t),
    wingSide: mix(a.wingSide, b.wingSide, t),
    wingFlap: mix(a.wingFlap, b.wingFlap, t),
    tailFan: mix(a.tailFan, b.tailFan, t),
    tailLift: mix(a.tailLift, b.tailLift, t),
    legsForward: mix(a.legsForward, b.legsForward, t),
    legBack: mix(a.legBack, b.legBack, t),
    stepPhase: mixPhase(a.stepPhase, b.stepPhase, t),
    footL: mixFoot(a.footL, b.footL, t),
    footR: mixFoot(a.footR, b.footR, t),
  };
}

const sameHop = (a: HopView, b: HopView): boolean => a.x0 === b.x0 && a.y0 === b.y0 && a.x1 === b.x1 && a.y1 === b.y1 && a.t <= b.t;

/**
 * The hop between two snapshots, and where the body stands in it. A push of the legs takes about one step of
 * the core: a straight line between two steps would draw the feet along with the body before they have left.
 * The motion itself is known at every moment (core/world/hop.ts), so the time is blended, not the places.
 */
function hopBetween(a: BirdKinematics, b: BirdKinematics, k: number): { hop: HopView; x: number; y: number } | null {
  const at = (hop: HopView, offX: number, offY: number): { hop: HopView; x: number; y: number } => {
    const p = hopNow(hop);
    const dpm = b.lengthDip / hop.lengthM;
    return { hop, x: hop.x0 + Math.sign(hop.x1 - hop.x0) * p.x * dpm + offX, y: hop.y0 - p.y * dpm + offY };
  };
  if (a.hop && b.hop && sameHop(a.hop, b.hop)) return at({ ...b.hop, t: mix(a.hop.t, b.hop.t, k) }, 0, 0);
  // It lands (and stands up) before `b`, or began after `a`: what is left of the other way is small and blended in.
  if (a.hop) return at({ ...a.hop, t: mix(a.hop.t, a.hop.dur, k) }, b.mode === 'flying' ? 0 : (b.x - a.hop.x1) * k, b.mode === 'flying' ? 0 : (b.y - a.hop.y1) * k);
  if (b.hop && a.mode !== 'flying') return at({ ...b.hop, t: b.hop.t * k }, (a.x - b.hop.x0) * (1 - k), (a.y - b.hop.y0) * (1 - k));
  return null;
}

/**
 * Bird between snapshot `a` (t = 0) and `b` (t = 1). Position is not blended across a change of
 * room. Across a change of mode it is blended at the body centre: the anchor means "feet" on a
 * surface but "body centre" in flight, so the two anchors are not comparable, but the centre is
 * (§190, 22 Dec 2026: put at the newer snapshot at once, the drawn bird jumped 63.7 DIP at a
 * takeoff and stood there for 5 frames; note §17g, 1).
 */
export function interpolateBird(a: BirdKinematics, b: BirdKinematics, t: number): BirdKinematics {
  const k = t <= 0 ? 0 : t >= 1 ? 1 : t;
  if (k === 1 || a.room !== b.room) return b;
  if (a.hop || b.hop) {
    const h = hopBetween(a, b, k);
    if (h !== null) {
      const { hop: _hop, ...rest } = b;
      const out = betweenSteps({ ...a, mode: b.mode }, rest, k);
      // Until its feet are on the place it stands as it did where it set off.
      return { ...out, mode: a.hop ? a.mode : b.mode, x: h.x, y: h.y, hop: h.hop };
    }
  }
  return betweenSteps(a, b, k);
}

function betweenSteps(a: BirdKinematics, b: BirdKinematics, k: number): BirdKinematics {
  // Taking off or landing the drawing goes over to the new way of moving at once; the body's
  // turn goes on through it, as the core turns it (§133: the turn jumped by 0.36 rad at a takeoff).
  if (a.mode !== b.mode) {
    const out: BirdKinematics = { ...b, x: mix(a.x, b.x, k), y: anchorY(b, mix(centreY(a), centreY(b), k)) };
    if (a.lag || b.lag) withLag(out, a, b, k, mix(bodyX(a), bodyX(b), k), mix(centreY(a), centreY(b), k));
    if (a.heading !== undefined && b.heading !== undefined) out.heading = mix(a.heading, b.heading, k);
    // So does the posture of a reach (§170): its channels are drawn as the core carries them, and
    // put there at once they moved a whole step of the core in one frame (motion film of 18 Dec
    // 2026, seed 2024, taking off as a reach was let go: the head 18 DIP in one frame).
    // The channels the body carries go on through it as well (§195).
    if (a.carry && b.carry) out.carry = mixCarry(a.carry, b.carry, k);
    return b.reachPose && a.reachPose ? { ...out, reachPose: mixReachPose(a.reachPose, b.reachPose, k) } : out;
  }
  const out: BirdKinematics = { ...b, x: mix(a.x, b.x, k), y: mix(a.y, b.y, k), pose: mixPose(a.pose, b.pose, k) };
  if (a.lag || b.lag) withLag(out, a, b, k, mix(bodyX(a), bodyX(b), k), mix(centreY(a), centreY(b), k));
  // The beak's way to a bowl: the point is the newer one, how far along it is is blended.
  if (b.reach) out.reach = { x: b.reach.x, y: b.reach.y, k: mix(a.reach ? a.reach.k : 0, b.reach.k, k), ...(b.reach.v !== undefined ? { v: b.reach.v } : {}), ...(b.reach.from ? { from: b.reach.from } : {}) };
  // The posture of the reach (§170): its share blended, its shape too.
  if (b.reachPose) {
    const pa = a.reachPose;
    out.reachPose = mixReachPose(pa, b.reachPose, k);
  }
  // The channels the body carries (§195).
  if (a.carry && b.carry) out.carry = mixCarry(a.carry, b.carry, k);
  // The body's turn, as the core turns it.
  if (a.heading !== undefined && b.heading !== undefined) out.heading = mix(a.heading, b.heading, k);
  // One stroke of the beak in the plumage runs on between the two; a new one starts at its start.
  if (b.preen) {
    const from = a.preen && a.preen.tract === b.preen.tract && a.preen.side === b.preen.side && a.preen.n === b.preen.n ? a.preen : { ...b.preen, k: 0, t: 0 };
    out.preen = { ...b.preen, k: mix(from.k, b.preen.k, k), t: mix(from.t, b.preen.t, k) };
  }
  // The beat of the wings runs on between the two: this is what gives the wing every position
  // of its stroke, and not only the three a beat has at the snapshots' rate.
  if (b.beat) {
    const from = a.beat && a.beat.phase <= b.beat.phase ? a.beat : { phase: b.beat.phase - BEAT_PER_SNAPSHOT, amp: b.beat.amp, bias: b.beat.bias };
    out.beat = { phase: mix(from.phase, b.beat.phase, k), amp: mix(from.amp, b.beat.amp, k), bias: mix(from.bias, b.beat.bias, k) };
  }
  return out;
}

/** One tick of the bird's own time, ms. */
const TICK_MS = P('sim.motionTickMs');
/**
 * How far behind the newest snapshot the drawn bird runs, ms of the bird's own time. A snapshot
 * holds one or two ticks of movement and arrives up to a tick late against the bird's time
 * (the main loop's timer does not fire on the ticks); this is the two ticks plus a margin, so
 * the snapshot after the moment being drawn has always arrived.
 */
export const PLAY_DELAY_MS = 120;
/** A step in the bird's time larger than this is a cut (time skipped), not a movement to draw. */
const PLAY_CUT_MS = 600;
/** Snapshots kept. */
const PLAY_KEEP = 8;
/** Share of a new arrival in the running estimate of "clock minus bird's time" once it has settled. */
const PLAY_OFFSET_SHARE = 0.02;

interface Take {
  bird: BirdKinematics;
  /** The bird's own time of this snapshot, ms. */
  simMs: number;
  /** When it arrived, ms of the drawing clock. */
  atMs: number;
}

/**
 * Plays the snapshots back on the bird's own time. Snapshots arrive at the main loop's rhythm,
 * which is not the rhythm of the ticks: one holds 50 ms of movement, the next 100 ms, and both
 * arrive 62 ms apart. Drawn from arrival to arrival, the bird moved at half speed and at double
 * speed in turn. Here every snapshot is put at its own time (its tick), the clock of the
 * drawing is tied to that time through the arrivals as a whole, and each frame shows the moment
 * `PLAY_DELAY_MS` before the present: a movement takes as long on the screen as it took the
 * bird, whenever its snapshots happened to arrive.
 */
export class Playback {
  private takes: Take[] = [];
  /** Running estimate of drawing clock minus bird's time, ms. */
  private offsetMs = 0;
  private counted = 0;

  /** Forget everything (the bird is somewhere else, or its time was cut). */
  reset(): void {
    this.takes = [];
    this.counted = 0;
  }

  push(bird: BirdKinematics, tick: number, nowMs: number): void {
    const simMs = tick * TICK_MS;
    const last = this.takes[this.takes.length - 1];
    // The same moment again (a command answered between two ticks): the newer picture of it.
    if (last && simMs === last.simMs) {
      last.bird = bird;
      return;
    }
    if (last && (simMs < last.simMs || simMs - last.simMs > PLAY_CUT_MS || bird.room !== last.bird.room)) this.reset();
    this.takes.push({ bird, simMs, atMs: nowMs });
    if (this.takes.length > PLAY_KEEP) this.takes.shift();
    this.counted += 1;
    const offset = nowMs - simMs;
    this.offsetMs = this.counted === 1 ? offset : this.offsetMs + (offset - this.offsetMs) * Math.max(1 / this.counted, PLAY_OFFSET_SHARE);
  }

  /** The bird's own time drawn at `nowMs`, ms; null while it runs at another rate than the clock, or nothing came yet. */
  timeAt(nowMs: number): number | null {
    const n = this.takes.length;
    if (n < 2) return null;
    const newest = this.takes[n - 1] as Take;
    const oldest = this.takes[0] as Take;
    if (n >= 6 && this.otherRate(oldest, newest)) return null;
    return Math.min(newest.simMs, Math.max(oldest.simMs, nowMs - this.offsetMs - PLAY_DELAY_MS));
  }

  private otherRate(oldest: Take, newest: Take): boolean {
    const rate = (newest.simMs - oldest.simMs) / Math.max(1, newest.atMs - oldest.atMs);
    return rate < 0.7 || rate > 1.4;
  }

  /** The bird to draw at `nowMs`; null before the first snapshot. */
  at(nowMs: number): BirdKinematics | null {
    const n = this.takes.length;
    if (n === 0) return null;
    const newest = this.takes[n - 1] as Take;
    if (n === 1) return newest.bird;
    const oldest = this.takes[0] as Take;
    // The bird's time runs at another rate than the clock (sped up): arrival to arrival, as before.
    if (n >= 6) {
      if (this.otherRate(oldest, newest)) {
        const before = this.takes[n - 2] as Take;
        const interval = Math.min(200, Math.max(20, newest.atMs - before.atMs));
        return interpolateBird(before.bird, newest.bird, (nowMs - newest.atMs) / interval);
      }
    }
    const play = nowMs - this.offsetMs - PLAY_DELAY_MS;
    if (play >= newest.simMs) return newest.bird;
    if (play <= oldest.simMs) return oldest.bird;
    let i = n - 2;
    while (i > 0 && (this.takes[i] as Take).simMs > play) i -= 1;
    const a = this.takes[i] as Take;
    const b = this.takes[i + 1] as Take;
    const u = (play - a.simMs) / (b.simMs - a.simMs);
    const out = interpolateBird(a.bird, b.bird, u);
    if (out === b.bird || u <= 0) return out;
    const sameMode = a.bird.mode === b.bird.mode;
    const before = i > 0 ? (this.takes[i - 1] as Take) : null;
    const next = i + 2 < n ? (this.takes[i + 2] as Take) : null;
    const dur = (b.simMs - a.simMs) / 1000;
    // A value the core gives with its speed (`val`, `vel`, per second) between two steps: its value,
    // its speed and its acceleration at both ends, the acceleration at a step the one the pieces on
    // both sides have there as cubics, taken together (`joinAcc`): the same for the piece that ends
    // there and the one that starts there (§195, 22 Dec 2026: joined with the speed alone, the
    // acceleration broke at every step, 50 ms apart).
    const withSpeed = <T>(get: (b: BirdKinematics) => T | undefined, val: (x: T) => number, vel: (x: T) => number | undefined): number | null => {
      const xa = get(a.bird);
      const xb = get(b.bird);
      if (!sameMode || xa === undefined || xb === undefined) return null;
      const va = vel(xa);
      const vb = vel(xb);
      if (va === undefined || vb === undefined) return null;
      const pt = (t: Take | null, at: Take): { x: number; v: number; s: number } | null => {
        if (t === null || t.bird.mode !== at.bird.mode || t.bird.room !== at.bird.room) return null;
        const q = get(t.bird);
        const v = q === undefined ? undefined : vel(q);
        return q === undefined || v === undefined ? null : { x: val(q), v, s: t.simMs / 1000 };
      };
      const A = pt(a, a) as { x: number; v: number; s: number };
      const B = pt(b, a) as { x: number; v: number; s: number };
      const accA = joinAcc(pt(before, a), A, B);
      const accB = joinAcc(A, B, pt(next, b));
      return quintic(A.x, B.x, A.v * dur, B.v * dur, accA * dur * dur, accB * dur * dur, u);
    };
    // The reach between two steps follows the motor's own curve (§126, 18 Dec 2026). Joined by a
    // straight piece, the speed of the beak broke at every step.
    const rk = withSpeed((x) => x.reach, (r) => r.k, (r) => r.v);
    if (out.reach && rk !== null) out.reach.k = rk < 0 ? 0 : rk > 1 ? 1 : rk;
    // The posture's share the same way (§170).
    const pk = withSpeed((x) => x.reachPose, (p) => p.k, (p) => p.kV);
    if (out.reachPose && pk !== null) out.reachPose = { ...out.reachPose, k: pk < 0 ? 0 : pk > 1 ? 1 : pk };
    // The channels the body carries the same way, one by one (§195).
    const ca = a.bird.carry;
    const cb = b.bird.carry;
    if (out.carry && ca && cb) {
      const x = out.carry.x.slice();
      for (let c = 0; c < x.length; c++) {
        const v = withSpeed((q) => (q.carry && q.carry.x[c] !== undefined ? { x: q.carry.x[c] as number, v: q.carry.v[c] ?? 0 } : undefined), (q) => q.x, (q) => q.v);
        if (v !== null) x[c] = v;
      }
      out.carry = { x, v: out.carry.v };
      // The posture's own channels are these same channels (core/sim/simulation: reachPose.own is
      // reachCarry.x): they are drawn as one, not blended twice in two ways.
      if (out.reachPose?.own) out.reachPose = { ...out.reachPose, own: x.slice() };
    }
    // The body's turn the same way.
    const hk = withSpeed((x) => (x.heading !== undefined && x.headingV !== undefined ? { h: x.heading, v: x.headingV } : undefined), (x) => x.h, (x) => x.v);
    if (hk !== null) out.heading = hk;
    // In a hop the place is that of the hop's own motion at this moment (hopBetween), not a curve through the snapshots.
    if (out.hop) return out;
    // The path between two snapshots is not a straight piece at constant speed: the bird keeps
    // the speed it arrived with and changes it over the piece, so its speed has no steps at
    // the snapshots (a body cannot change its speed at once). It is the body centre that moves so,
    // also across a takeoff or a landing (§190): its speed there is taken from the pieces on both
    // sides as anywhere else, and only then put back onto the anchor of the mode drawn.
    const same = before !== null && before.bird.room === a.bird.room;
    const span = b.simMs - a.simMs;
    if (next !== null && next.bird.room === b.bird.room) {
      // The snapshot after `b` is known (it nearly always is, `PLAY_DELAY_MS` behind): the speed at
      // each snapshot is taken from the pieces on both sides of it, the same for the piece that
      // ends there and the one that starts there. A bird that stops at a snapshot comes to rest
      // over the piece before it, instead of losing the speed it carried in one frame (motion
      // film of 16 Dec 2026, seed 51: at a landing the drawn body went from 2.9 DIP a frame to 0).
      const h0 = same ? a.simMs - (before as Take).simMs : 0;
      const h2 = next.simMs - b.simMs;
      // The position stays a cubic between two snapshots (C1): joined with an acceleration at each
      // snapshot as well, the drawn body went harder where the core's path bends (§195, motion film
      // of 22 Dec 2026: seed 7, a landing's flare 3.49 → 5.80; E6 measures how much the drawn way per
      // frame changes from one frame to the next, the acceleration itself).
      const along = (p: (t: Take) => number): number => {
        const ta = same ? nodeSpeed(p(before as Take), p(a), p(b), h0, span) : 0;
        const tb = nodeSpeed(p(a), p(b), p(next), span, h2);
        return hermite(p(a), p(b), ta * span, tb * span, u);
      };
      moveBody(out, along((t) => bodyX(t.bird)), along((t) => centreY(t.bird)));
      return out;
    }
    const k = same ? span / (a.simMs - (before as Take).simMs) : 0;
    const x = carried(same ? bodyX((before as Take).bird) : bodyX(a.bird), bodyX(a.bird), bodyX(b.bird), k, u);
    moveBody(out, x, carried(same ? centreY((before as Take).bird) : centreY(a.bird), centreY(a.bird), centreY(b.bird), k, u));
    return out;
  }
}

/**
 * A point between `a` (u = 0) and `b` (u = 1) on a path that leaves `a` with the speed the body
 * had on its way from `before` to `a` (`k` = how long this piece is against that one) and
 * reaches `b` with the mean speed of this piece. Pieces put end to end this way have the same
 * speed on both sides of every snapshot, and no snapshot after `b` is needed.
 */
export function carried(before: number, a: number, b: number, k: number, u: number): number {
  const d = b - a;
  // Never past `b` and back (a stopping bird would step backwards): the speed carried in is
  // kept only as far as the piece can take it up without overshooting.
  let m0 = (a - before) * k;
  if (m0 * d <= 0) m0 = 0;
  else if (Math.abs(m0) > 2.8 * Math.abs(d)) m0 = 2.8 * d;
  const u2 = u * u;
  const u3 = u2 * u;
  return a + (u3 - 2 * u2 + u) * m0 + (-2 * u3 + 3 * u2) * d + (u3 - u2) * d;
}

/**
 * Speed (per ms) at a snapshot `at` between `before` (`h0` ms earlier) and `after` (`h1` ms later):
 * a mean of the two pieces' speeds weighted so that the path never goes past a snapshot and
 * back (Fritsch and Butland 1984). It is 0 where the bird stops or turns back.
 */
export function nodeSpeed(before: number, at: number, after: number, h0: number, h1: number): number {
  const s0 = (at - before) / h0;
  const s1 = (after - at) / h1;
  if (!(s0 * s1 > 0)) return 0;
  return (3 * (h0 + h1)) / ((2 * h1 + h0) / s0 + (h1 + 2 * h0) / s1);
}

/**
 * Acceleration at the middle point `m` where two pieces drawn as cubics meet (value `x`, speed `v` and
 * time `s` of each point, in one unit of time): the mean of the acceleration the piece before has at
 * its end and the one after has at its start. Joined with it the pieces have one acceleration there,
 * and none higher than the cubics themselves have (with the change of the two pieces' speeds
 * over the time between them instead, the drawn beak of seed 123 went to 5.17 against 4.64 in E6,
 * motion film of 22 Dec 2026).
 */
export function joinAcc(l: { x: number; v: number; s: number } | null, m: { x: number; v: number; s: number }, r: { x: number; v: number; s: number } | null): number {
  const end = l === null ? null : ((): number => { const h = m.s - l.s; return (-6 * (m.x - l.x) + 2 * l.v * h + 4 * m.v * h) / (h * h); })();
  const start = r === null ? null : ((): number => { const h = r.s - m.s; return (6 * (r.x - m.x) - 4 * m.v * h - 2 * r.v * h) / (h * h); })();
  if (end === null && start === null) return 0;
  if (end === null) return start as number;
  if (start === null) return end;
  return (end + start) / 2;
}

/**
 * Quintic from `a` (u = 0) to `b` (u = 1) leaving `a` with speed `m0` and acceleration `c0` and
 * reaching `b` with `m1` and `c1` (per piece, per piece²): pieces put end to end this way have
 * the same speed and the same acceleration on both sides of every snapshot.
 */
export function quintic(a: number, b: number, m0: number, m1: number, c0: number, c1: number, u: number): number {
  const u2 = u * u;
  const u3 = u2 * u;
  const u4 = u3 * u;
  const u5 = u4 * u;
  const h0 = 1 - 10 * u3 + 15 * u4 - 6 * u5;
  const h1 = u - 6 * u3 + 8 * u4 - 3 * u5;
  const h2 = 0.5 * u2 - 1.5 * u3 + 1.5 * u4 - 0.5 * u5;
  const h3 = 0.5 * u3 - u4 + 0.5 * u5;
  const h4 = -4 * u3 + 7 * u4 - 3 * u5;
  const h5 = 10 * u3 - 15 * u4 + 6 * u5;
  return h0 * a + h1 * m0 + h2 * c0 + h3 * c1 + h4 * m1 + h5 * b;
}

/** Cubic from `a` (u = 0) to `b` (u = 1) leaving `a` with speed `m0` and reaching `b` with `m1` (per piece). */
export function hermite(a: number, b: number, m0: number, m1: number, u: number): number {
  const u2 = u * u;
  const u3 = u2 * u;
  return a + (u3 - 2 * u2 + u) * m0 + (-2 * u3 + 3 * u2) * (b - a) + (u3 - u2) * m1;
}

function poseChange(a: PoseChannels, b: PoseChannels): number {
  let d = 0;
  d = Math.max(d, Math.abs(a.bodyPitch - b.bodyPitch), Math.abs(a.crouch - b.crouch), Math.abs(a.fluff - b.fluff));
  d = Math.max(d, Math.abs(a.lean - b.lean), Math.abs(a.headYaw - b.headYaw), Math.abs(a.headPitch - b.headPitch));
  d = Math.max(d, Math.abs(a.headRoll - b.headRoll), Math.abs(a.headTuck - b.headTuck), Math.abs(a.beakOpen - b.beakOpen));
  d = Math.max(d, Math.abs(a.eyeClosed - b.eyeClosed), Math.abs(a.wingSpread - b.wingSpread), Math.abs(a.wingFlap - b.wingFlap));
  d = Math.max(d, Math.abs(a.tailFan - b.tailFan), Math.abs(a.tailLift - b.tailLift), Math.abs(a.legsForward - b.legsForward));
  d = Math.max(d, Math.abs(a.stepPhase - b.stepPhase), Math.abs(a.wingSide - b.wingSide), Math.abs(a.legBack - b.legBack));
  for (const side of ['footL', 'footR'] as const) {
    d = Math.max(d, Math.abs(a[side].grip - b[side].grip), Math.abs(a[side].lift - b[side].lift), Math.abs(a[side].reach - b[side].reach));
  }
  return d;
}

/** true when the bird visibly changed between two snapshots. */
export function birdChanged(a: BirdKinematics, b: BirdKinematics): boolean {
  return (
    a.room !== b.room ||
    a.mode !== b.mode ||
    a.facing !== b.facing ||
    a.hop?.t !== b.hop?.t ||
    a.lengthDip !== b.lengthDip ||
    Math.abs(a.x - b.x) > 0.05 ||
    Math.abs(a.y - b.y) > 0.05 ||
    poseChange(a.pose, b.pose) > 0.003 ||
    Math.abs((a.reach?.k ?? -1) - (b.reach?.k ?? -1)) > 0.003 ||
    Math.abs((a.reachPose?.k ?? -1) - (b.reachPose?.k ?? -1)) > 0.003 ||
    (a.preen?.t ?? -1) !== (b.preen?.t ?? -1)
  );
}

export const FPS_ACTIVE = 60;
export const FPS_IDLE = 15;
export const FPS_SLEEP = 5;

/**
 * Frames per second worth drawing for this room right now. 0 means: draw only when a snapshot
 * changes something (bird elsewhere, simulation paused).
 */
export function desiredFps(prev: Snapshot | null, curr: Snapshot, roomKey: string): number {
  const b = curr.bird;
  if (curr.paused) return 0;
  if (curr.droppings.some((d) => d.fall !== undefined && d.room === roomKey)) return FPS_ACTIVE;
  if (b.room !== roomKey) return 0;
  if (b.mode !== 'perched') return FPS_ACTIVE;
  if (prev && prev.bird.room === roomKey && birdChanged(prev.bird, b)) return FPS_ACTIVE;
  const asleep = b.pose.eyeClosed > 0.9 && b.pose.headTuck > 0.5;
  return asleep ? FPS_SLEEP : FPS_IDLE;
}

/** The channels the body carries between two snapshots: blended, and the speeds blended too. */
function mixCarry(a: NonNullable<BirdKinematics['carry']>, b: NonNullable<BirdKinematics['carry']>, k: number): NonNullable<BirdKinematics['carry']> {
  return { x: b.x.map((v, i) => mix(a.x[i] ?? v, v, k)), v: b.v.map((v, i) => mix(a.v[i] ?? v, v, k)) };
}

/** The posture of a reach between two snapshots: share, shape and the channels it is put on, blended. */
function mixReachPose(pa: BirdKinematics['reachPose'] | undefined, pb: NonNullable<BirdKinematics['reachPose']>, k: number): NonNullable<BirdKinematics['reachPose']> {
  const own = pb.own;
  return {
    k: mix(pa ? pa.k : 0, pb.k, k),
    kV: pb.kV,
    d: pb.d.map((v, i) => (pa ? mix(pa.d[i] ?? v, v, k) : v)),
    ...(own ? { own: own.map((v, i) => (pa?.own ? mix(pa.own[i] ?? v, v, k) : v)) } : {}),
  };
}
