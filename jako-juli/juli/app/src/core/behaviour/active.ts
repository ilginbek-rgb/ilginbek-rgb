/**
 * Sleep (go to roost, settle, beak grind, head tuck, one foot up, wake stretch; when the bird
 * wakes is decided by the decision circuit),
 * Explore / Wander (curiosity-driven visits to other places in the room; where to, the place
 * circuit of the neural brain decides) and Startle (reflex to a fast
 * pointer swoop: flinch, then a short escape flight or a freeze; where to, the escape race of
 * the place circuit decides). Where the head looks in a look phase, the gaze circuit decides
 * (Ctx.gazeAt).
 */
import { P } from '../params';
import { bump, ease } from '../world/pose';
import { SURFACE } from '../world/types';
import type { Target } from '../world/types';
import { lethargy } from './illness';
import type { BehaviourDef, Ctx } from './types';
import { ALL_BODY, FEET, LABEL, RES, meta } from './types';

const SETTLE_MIN_S = P('sleepb.settleMinS');
const SETTLE_MAX_S = P('sleepb.settleMaxS');
const GRIND_MIN_S = P('sleepb.grindMinS');
const GRIND_MAX_S = P('sleepb.grindMaxS');
const TUCK_S = P('sleepb.tuckS');
const WAKE_S = P('sleepb.wakeS');
/** Open-ended phase: ends by a state-driven transition, not by its timer. */
const OPEN_ENDED_S = 1e9;

const EXPLORE_MAX_DARK = P('explore.maxDarkness');
const CURIOSITY_USE = P('explore.curiosityUse');
const EXPLORE_MIN_DWELL_S = P('explore.minDwellS');
const INSPECT_MIN_S = P('explore.inspectMinS');
const INSPECT_MAX_S = P('explore.inspectMaxS');
const INSPECT_MIN_LOOKS = P('explore.minLooks');
const INSPECT_MAX_LOOKS = P('explore.maxLooks');
const TOUCH_PROB = P('explore.touchProb');
const TOUCH_S = P('explore.touchS');
const TOUCH_RISE_S = P('explore.touchRiseS');
const TOUCH_FALL_S = P('explore.touchFallS');
const GROUND_STROLL_PROB = P('explore.groundStrollProb');
const GROUND_STROLL_LEN = P('explore.groundStrollLen');
const GROUND_MARGIN = P('explore.groundMarginFrac');

const FLINCH_S = P('startle.flinchS');
/** How often a frozen bird's freezing cells are looked at, s (numerical). */
const FREEZE_ASK_S = P('freeze.askS');

function settle(c: Ctx): void {
  c.phase('settle', c.rng.uniform(SETTLE_MIN_S, SETTLE_MAX_S));
}

export const sleep: BehaviourDef = {
  id: 'sleep',
  labelTr: LABEL.settle,
  minDwellS: 0,
  phases: {
    go: meta(0, 'locomotion', LABEL.walk, false, true),
    settle: meta(RES.POSTURE | RES.HEAD, 'restQuiet', LABEL.settle, false, true),
    grind: meta(RES.POSTURE | RES.HEAD | RES.BEAK, 'restQuiet', LABEL.settle, false, true),
    tuck: meta(ALL_BODY, 'restQuiet', LABEL.settle, false, false),
    asleep: meta(ALL_BODY, 'sleep', LABEL.sleep, false, true),
    wake: meta(RES.POSTURE | RES.HEAD, 'restQuiet', LABEL.wake, false, true),
    // Only in a save from before 23 Dec 2026: waking birds stretch when their cells do (neuro/stretch.ts).
    stretch: meta(RES.POSTURE | RES.WINGS | FEET | RES.TAIL, 'maintenance', LABEL.stretch, false, false),
  },
  start(c) {
    c.goTo(c.world.spot('home'));
  },
  next(c) {
    const cur = c.st.cur;
    switch (cur.phase) {
      case 'go':
        return settle(c);
      case 'settle':
        c.vocal('beakGrind');
        return c.phase('grind', c.rng.uniform(GRIND_MIN_S, GRIND_MAX_S));
      case 'grind':
        return c.phase('tuck', TUCK_S);
      case 'tuck':
      case 'asleep':
        return c.phase('asleep', OPEN_ENDED_S);
      default:
        return c.finish();
    }
  },
  tick(c) {
    const cur = c.st.cur;
    if (cur.phase !== 'asleep' || c.st.paused) return;
    // Asleep, the circuit goes on being asked: the bird wakes once its sleep channel no longer holds.
    if (!c.holds(null, true)) c.phase('wake', WAKE_S);
  },
  pose(c, p) {
    const cur = c.st.cur;
    switch (cur.phase) {
      case 'settle':
      case 'grind': {
        const k = cur.phase === 'settle' ? ease(cur.t / 6) : 1;
        p.fluff = 0.25 + 0.45 * k;
        p.crouch = 0.3 * k;
        p.eyeClosed = cur.phase === 'grind' ? 0.6 : 0.3 * k;
        if (cur.phase === 'grind') p.beakOpen = 0.06 * (0.5 + 0.5 * Math.sin(cur.t * 12));
        break;
      }
      case 'tuck': {
        const k = ease(cur.t / cur.dur);
        p.fluff = 0.7 + 0.15 * k;
        p.crouch = 0.3 + 0.1 * k;
        p.headTuck = k;
        p.eyeClosed = 0.6 + 0.4 * k;
        break;
      }
      case 'asleep': {
        p.fluff = 0.85;
        p.crouch = 0.4;
        p.headTuck = 1;
        p.eyeClosed = 1;
        // Slow breathing.
        p.bodyPitch = 0.015 * Math.sin((c.simTimeMs / 1000) * 1.4);
        break;
      }
      case 'wake': {
        const k = 1 - ease(cur.t / cur.dur);
        p.fluff = 0.3 + 0.55 * k;
        p.crouch = 0.4 * k;
        p.headTuck = k;
        p.eyeClosed = k;
        break;
      }
      case 'stretch': {
        // Wing stretch, tail fanned; the leg that was drawn up stays off the perch (neuro/feet.ts).
        const k = bump(cur.t, cur.dur, 0.8, 0.8);
        p.wingSpread = 0.7 * k;
        p.tailFan = 0.6 * k;
        p.bodyPitch = -0.15 * k;
        break;
      }
      default:
        break;
    }
  },
};

function inspect(c: Ctx): void {
  c.gazeAt();
  c.phase('inspect', c.rng.uniform(INSPECT_MIN_S, INSPECT_MAX_S));
}

/**
 * The bird looks around and its place circuit picks where to go. If no place comes out on
 * top, it looks about from where it is.
 */
function visit(c: Ctx): void {
  const cur = c.st.cur;
  const to: Target | null = c.choosePlace();
  cur.site = to ? to.surfaceId : '';
  cur.n = 0;
  cur.flag = INSPECT_MIN_LOOKS + c.rng.int(INSPECT_MAX_LOOKS - INSPECT_MIN_LOOKS + 1);
  // Each new site uses up part of the curiosity drive.
  c.bio.curiosity *= 1 - CURIOSITY_USE;
  if (to) c.goTo(to);
  else inspect(c);
}

export const explore: BehaviourDef = {
  id: 'explore',
  labelTr: LABEL.inspect,
  minDwellS: EXPLORE_MIN_DWELL_S,
  phases: {
    go: meta(0, 'locomotion', LABEL.walk, true, true),
    inspect: meta(RES.HEAD, 'locomotion', LABEL.inspect, true, true),
    touch: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'locomotion', LABEL.beakTouch, true, false),
  },
  start(c) {
    c.st.cur.plan = 0;
    visit(c);
  },
  next(c) {
    const cur = c.st.cur;
    const world = c.world;
    // `n` counts the looks, touches and strolls done at this site; arriving does not count.
    if (cur.phase !== 'go') cur.n += 1;
    else c.arrived();
    if (cur.n < cur.flag) {
      const onGround = world.state.bird.mode === 'ground';
      const r = c.rng.next();
      if (r < TOUCH_PROB) {
        // With nothing its beak gets to there is nothing to feel: it looks on (24 Dec 2026, §307: before, it
        // leaned out and pecked into the air, half of all touches).
        if (!world.touchPoint()) return inspect(c);
        return c.phase('touch', TOUCH_S);
      }
      if (onGround && r < TOUCH_PROB + GROUND_STROLL_PROB) {
        // A short stroll on the ground to the next spot.
        const span = GROUND_STROLL_LEN * world.lengthDip * (c.rng.next() < 0.5 ? -1 : 1) * c.rng.uniform(0.4, 1);
        const u = world.uAt(SURFACE.ground, world.state.bird.x + span);
        cur.n += 1;
        return c.goTo({ surfaceId: SURFACE.ground, u: Math.min(1 - GROUND_MARGIN, Math.max(GROUND_MARGIN, u)) });
      }
      return inspect(c);
    }
    // The looks at this site are done. Each site has used up part of the curiosity: the bird goes
    // on to another only while its explore channel still holds without it.
    if (c.holds() && c.sig.darkness <= EXPLORE_MAX_DARK) return visit(c);
    return c.finish();
  },
  tick(c) {
    const cur = c.st.cur;
    if (cur.phase !== 'inspect' || cur.dwellS < EXPLORE_MIN_DWELL_S || c.st.paused) return;
    // In the middle of a site too, exploring is over once its channel no longer holds.
    if (!c.holds(null, true)) c.finish();
  },
  reach(c) {
    const cur = c.st.cur;
    if (cur.phase !== 'touch') return null;
    // The beak goes to what is really in front of it: the wood, a bowl, the toy, or the other
    // bird's head or body. On it the beak does not rest still: it nibbles and feels.
    const at = c.world.touchPoint();
    if (!at) return null;
    const k = bump(cur.t, cur.dur, TOUCH_RISE_S, TOUCH_FALL_S) * (0.93 + 0.07 * Math.sin(cur.t * 11));
    return { x: at.x, y: at.y, k: k < 0 ? 0 : k > 1 ? 1 : k, from: at.bird ? 'side' : 'above' };
  },
  pose(c, p) {
    const cur = c.st.cur;
    if (cur.phase === 'touch') {
      const k = bump(cur.t, cur.dur, TOUCH_RISE_S, TOUCH_FALL_S);
      p.beakOpen = 0.25 * k * (0.5 + 0.5 * Math.sin(cur.t * 12));
      // With something in front of the beak, the reach bends the body to it (the drawing);
      // with nothing there, the bird leans out and pecks into the air before it.
      if (c.world.touchPoint()) return;
      p.lean = 0.6 * k;
      p.headPitch = -0.5 * k;
      p.crouch = 0.15 * k;
      return;
    }
    p.headYaw = cur.a;
    p.headPitch = cur.b;
  },
};

export const startle: BehaviourDef = {
  id: 'startle',
  labelTr: LABEL.startle,
  minDwellS: 0,
  phases: {
    go: meta(0, 'flight', LABEL.fly, false, false),
    flinch: meta(ALL_BODY, 'locomotion', LABEL.startle, false, false),
    freeze: meta(RES.POSTURE | RES.HEAD | RES.WINGS | RES.TAIL, 'restQuiet', LABEL.freeze, false, true),
  },
  start(c) {
    c.phase('flinch', FLINCH_S);
  },
  next(c) {
    const cur = c.st.cur;
    if (cur.phase === 'flinch' && cur.flag === 1) {
      // Off to where the escape race sent it when the startle began. Where no field won, the
      // bird does not fly: it stays crouched, then freezes and looks.
      const target = c.escapeTarget();
      if (target) return c.goTo(target, true);
    }
    if (cur.phase === 'freeze') {
      // It stays still for as long as the cells that hold it still fire (neuro/freeze.ts).
      if (!c.frozen()) return c.finish();
      cur.dur = cur.t + FREEZE_ASK_S;
      return;
    }
    c.gazeAt();
    return c.phase('freeze', FREEZE_ASK_S);
  },
  pose(c, p) {
    const cur = c.st.cur;
    p.fluff = 0;
    if (cur.phase === 'flinch') {
      const k = ease(cur.t / cur.dur);
      p.crouch = 0.6 * k;
      p.wingSpread = 0.2 * k;
      p.tailFan = 0.4 * k;
      return;
    }
    // Sleek and tall, watching.
    p.headYaw = cur.a;
    p.headPitch = cur.b;
    p.crouch = 0;
  },
};
