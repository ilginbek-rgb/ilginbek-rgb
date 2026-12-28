/**
 * The motion of a hop (22 December 2026). The legs do it, in four parts:
 * - the bird sinks into a crouch on its feet (`hop.crouchS`);
 * - the legs open and push it off, the feet still down: along the ground the push is a·sin(πt/T), upwards
 *   g(1 - t/T) + b·sin(πt/T), so it carries the body at the start and has died away when the feet leave;
 * - in the air there is only gravity: the wings do not carry it;
 * - the feet touch and the legs bend, the push run backwards, and it stands up again.
 *
 * No speed and no time of the push is set. The way through the air is the one between its two ends that
 * asks the least speed (v² = g(H + √(H² + R²)), at 45° + ½·atan(H/R)); a parrotlet's legs push the way that
 * asks the least mechanical work (Chin & Lentink 2017, abstract read only). How long the push takes follows
 * from that speed and the way the legs have: from the crouched hips to the legs' length when the feet leave.
 * Set against the measured jump of a 551 g ptarmigan (Biology Open 2014) this gives 4.64 times its weight at
 * 48 ms, measured 4.21 at 48 ms. No measurement of a grey parrot was found.
 *
 * Before 22 December 2026 a hop took 0.35 s whatever its length, at one speed along and on a bow 0.12 body
 * lengths high: the speed was there at once and gone at once, and gravity in the air was a quarter of its own.
 *
 * Everything follows from the two ends and the time since the start: a hop needs no state of its own.
 * Lengths in metres, times in seconds; along = towards the place, up = up.
 */
import { P } from '../params';
import type { HopView } from '../types';

const G = P('world.gravityMps2');
const CROUCH_S = P('hop.crouchS');
const PEAK_BW = P('hop.legPeakBw');
const REACH_LEN = P('hop.legReachLen');
const TALL_LEN = P('body.hipHeightTall');
const LOW_LEN = P('body.hipHeightCrouch');
const GROUND_LEN = P('body.groundExtraHeight');

/** One push of the legs: its time, the speed it gives, the way of the hips, the largest force (body weights). */
export interface Push {
  T: number;
  ax: number;
  ay: number;
  sx: number;
  sy: number;
  peak: number;
}

export interface HopMotion {
  /** Horizontal and vertical distance of the feet, m (`rise` > 0: up). */
  along: number;
  rise: number;
  /** Height of the hips over the feet, standing and crouched, where it leaves and where it lands. */
  stand0: number;
  low0: number;
  stand1: number;
  low1: number;
  push: Push;
  land: Push;
  /** Speed the feet leave the ground with. */
  vx: number;
  vy: number;
  airS: number;
  totalS: number;
}

export type HopPart = 'crouch' | 'push' | 'air' | 'land' | 'rise';

export interface HopPlace {
  part: HopPart;
  /** Share of the way through the air, 0 before and 1 after. */
  air: number;
  /** The hips, from the feet's place at the start. */
  hipX: number;
  hipY: number;
  /** The feet. */
  footX: number;
  footY: number;
  /** The point the body stands over: under the hips by the height they have standing, never below what it stands on. */
  x: number;
  y: number;
  /** How deep the hips are below standing, share of the whole crouch (0 when they are not). */
  crouch: number;
}

/** The push that gives the speed (vx, vy) over a way `s` of the hips. */
export function pushFor(vx: number, vy: number, s: number): Push {
  let lo = 0;
  let hi = Math.sqrt((12 * s) / G);
  const way = (T: number): number => Math.hypot((vx * T) / 2, (vy * T) / 2 + (G * T * T) / 12);
  for (let i = 0; i < 50; i++) {
    const T = (lo + hi) / 2;
    if (way(T) > s) hi = T;
    else lo = T;
  }
  const T = (lo + hi) / 2;
  const ax = (vx * Math.PI) / (2 * T);
  const ay = ((vy + (G * T) / 2) * Math.PI) / (2 * T);
  let peak = 1;
  for (let i = 1; i < PEAK_SAMPLES; i++) {
    const u = i / PEAK_SAMPLES;
    const sin = Math.sin(Math.PI * u);
    peak = Math.max(peak, Math.hypot(ax * sin, G * (1 - u) + ay * sin) / G);
  }
  return { T, ax, ay, sx: (vx * T) / 2, sy: (vy * T) / 2 + (G * T * T) / 12, peak };
}
const PEAK_SAMPLES = 64;

function solve(along: number, rise: number, L: number, ground0: boolean, ground1: boolean): HopMotion {
  const stand0 = (TALL_LEN + (ground0 ? GROUND_LEN : 0)) * L;
  const low0 = (LOW_LEN + (ground0 ? GROUND_LEN : 0)) * L;
  const stand1 = (TALL_LEN + (ground1 ? GROUND_LEN : 0)) * L;
  const low1 = (LOW_LEN + (ground1 ? GROUND_LEN : 0)) * L;
  const s0 = REACH_LEN * L - low0;
  const s1 = REACH_LEN * L - low1;
  // The hips fly between where the legs let go and where they touch, and those lie by how fast it goes:
  // found by turns.
  let gone = 0;
  let up = rise;
  let push = pushFor(0, 0, s0);
  let land = pushFor(0, 0, s1);
  let vx = 0;
  let vy = 0;
  let vl = 0;
  const throwOver = (R: number): void => {
    const c = Math.hypot(up, R);
    const v = Math.sqrt(Math.max(0, G * (up + c)));
    const w = Math.sqrt(Math.max(0, G * (c - up)));
    const bend = Math.atan2(up, R) / 2;
    vx = v * Math.cos(Math.PI / 4 + bend);
    vy = v * Math.sin(Math.PI / 4 + bend);
    // The way of least speed leaves and lands at right angles: as fast along, and down by the rest.
    vl = w * Math.sin(Math.PI / 4 - bend);
    push = pushFor(vx, vy, s0);
    land = pushFor(vx, vl, s1);
  };
  let settled = false;
  for (let i = 0; i < 200 && !settled; i++) {
    throwOver(Math.max(0, along - gone));
    const nextGone = push.sx + land.sx;
    const nextUp = rise + low1 + land.sy - low0 - push.sy;
    const off = Math.abs(nextGone - gone) + Math.abs(nextUp - up);
    gone += (nextGone - gone) / 2;
    up += (nextUp - up) / 2;
    settled = off < 1e-10;
  }
  // A hop about as short as the way the hips go with the feet down: a little less left for the air asks far less
  // speed, and the turns swing past each other and never settle. They ended anywhere, mostly straight up, and the
  // body was put over at the top in one step, up to 21 DIP (24 December 2026, §309). The way through the air
  // is then found by halving: none asks no speed along, all of it leaves the legs too much.
  if (!settled) {
    let lo = 0;
    let hi = along;
    for (let i = 0; i < 60; i++) {
      const R = (lo + hi) / 2;
      for (let j = 0; j < 100; j++) {
        throwOver(R);
        const nextUp = rise + low1 + land.sy - low0 - push.sy;
        const off = Math.abs(nextUp - up);
        up += (nextUp - up) / 2;
        if (off < 1e-12) break;
      }
      if (R + push.sx + land.sx > along) hi = R;
      else lo = R;
    }
  }
  const airS = (vy + vl) / G;
  return { along, rise, stand0, low0, stand1, low1, push, land, vx, vy, airS, totalS: 2 * CROUCH_S + push.T + airS + land.T };
}

/** The last hops worked out (the same one is asked for at every step of it, and by every look at a way). */
const known = new Map<string, HopMotion>();
const KNOWN_MAX = 64;

/** The hop of a bird `L` metres long over `along` >= 0 and up by `rise`, m; from and onto the ground or a branch. */
export function hopMotion(along: number, rise: number, L: number, ground0: boolean, ground1: boolean): HopMotion {
  const key = `${along}|${rise}|${L}|${ground0 ? 1 : 0}${ground1 ? 1 : 0}`;
  let m = known.get(key);
  if (m === undefined) {
    m = solve(along, rise, L, ground0, ground1);
    if (known.size >= KNOWN_MAX) known.clear();
    known.set(key, m);
  }
  return m;
}

/** Whether the legs can do it: neither the push off nor the landing asks more of them than they have. */
export function legsCan(m: HopMotion): boolean {
  return m.push.peak <= PEAK_BW && m.land.peak <= PEAK_BW;
}

/** The hips over the feet, `t` seconds into a push from the crouch. */
function pushed(p: Push, t: number, low: number): { x: number; y: number } {
  const k = Math.PI / p.T;
  const swing = t - Math.sin(k * t) / k;
  return { x: (p.ax / k) * swing, y: low + (p.ay / k) * swing - (G * t * t * t) / (6 * p.T) };
}

/** Where the hips and the feet of the hop a snapshot tells of are now. */
export function hopNow(v: HopView): HopPlace {
  return hopAt(hopMotion(v.along, v.rise, v.lengthM, v.ground0, v.ground1), v.t);
}

const smooth = (u: number): number => (1 - Math.cos(Math.PI * u)) / 2;

/** Where the hips and the feet are `t` seconds after the start. */
export function hopAt(m: HopMotion, t: number): HopPlace {
  const { along, rise, push, land } = m;
  const t1 = CROUCH_S;
  const t2 = t1 + push.T;
  const t3 = t2 + m.airS;
  const t4 = t3 + land.T;
  let part: HopPart;
  const air = Math.min(1, Math.max(0, (t - t2) / m.airS));
  let hipX = 0;
  let hipY = 0;
  let footX = 0;
  let footY = 0;
  let stand = m.stand0;
  let floor = 0;
  let depth = m.stand0 - m.low0;
  if (t < t1) {
    part = 'crouch';
    hipY = m.stand0 - depth * smooth(Math.max(0, t) / t1);
  } else if (t < t2) {
    part = 'push';
    const at = pushed(push, t - t1, m.low0);
    hipX = at.x;
    hipY = at.y;
  } else if (t < t3) {
    part = 'air';
    const a = t - t2;
    const q = air;
    hipX = push.sx + m.vx * a;
    hipY = m.low0 + push.sy + m.vy * a - (G * a * a) / 2;
    // The legs trail as the feet leave and are held out ahead as they touch.
    const e = q * q * (3 - 2 * q);
    footX = hipX - push.sx + (push.sx + land.sx) * e;
    footY = hipY - (m.low0 + push.sy + (m.low1 + land.sy - m.low0 - push.sy) * e);
    stand = m.stand0 + (m.stand1 - m.stand0) * q;
    floor = Number.NEGATIVE_INFINITY;
  } else {
    footX = along;
    footY = rise;
    stand = m.stand1;
    floor = rise;
    depth = m.stand1 - m.low1;
    if (t < t4) {
      part = 'land';
      const at = pushed(land, t4 - t, m.low1);
      hipX = along - at.x;
      hipY = rise + at.y;
    } else {
      part = 'rise';
      hipX = along;
      hipY = rise + m.stand1 - depth * smooth(1 - Math.min(1, (t - t4) / CROUCH_S));
    }
  }
  const y = Math.max(floor, hipY - stand);
  return { part, air, hipX, hipY, footX, footY, x: hipX, y, crouch: Math.max(0, y + stand - hipY) / depth };
}
