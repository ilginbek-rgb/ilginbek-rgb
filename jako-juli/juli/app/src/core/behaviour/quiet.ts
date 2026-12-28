/**
 * Quiet behaviours: PerchIdle (watching the surroundings, head tilt, weight shift), Rest / Doze
 * and Preen. All of them can be interrupted and yield to the defecation reflex.
 *
 * None of them has a length of its own. The program only says how the action is done (one look,
 * one stroke after another); while it runs the decision circuit goes on being asked, and the
 * action is over when its channel no longer holds against the others (Ctx.holds): because the
 * cells of a channel that has been driving for long tire, because what the action was for has
 * been met (the plumage is cared for, the fatigue is gone), or because a need has grown.
 */
import { P } from '../params';
import type { PoseChannels } from '../types';
import { bump, ease } from '../world/pose';
import { lethargy } from './illness';
import type { BehaviourDef, Ctx } from './types';
import { partIndex, preenPart } from '../bio/plumage';
import { FEET, LABEL, RES, meta } from './types';

const IDLE_MIN_DWELL_S = P('idle.minDwellS');
const ALERT_AT = P('orient.arousalAt');
const ALERT_HOLD_S = P('orient.holdS');
const ALERT_TILT = P('orient.tiltRad');
const ALERT_PITCH = P('orient.pitchRad');
/** `flag` of a perchIdle instance that starts with the orienting response. */
export const IDLE_ALERT = 2;

const REST_MIN_DWELL_S = P('rest.minDwellS');
const REST_FLUFF_S = P('rest.fluffS');
const REST_STIR_S = P('rest.stirS');
const SICK_REST_FROM = P('ill.sickRestFrom');

const PREEN_MIN_DWELL_S = P('preen.minDwellS');
const STROKE_MIN_S = P('preen.strokeMinS');
const STROKE_MAX_S = P('preen.strokeMaxS');
const PREEN_SELECT_S = P('preen.selectS');
const CARE_PER_STROKE = P('preen.carePerStroke');

/** Preened tracts: breast, wing, back / tail base, flank. */
const TRACTS = 4;
/** A phase that lasts until the decision circuit ends it. */
const OPEN_ENDED_S = 1e9;
/** `plan` of a preen whose channel no longer holds: the stroke in progress is its last. */
const PREEN_OVER = 1;

/**
 * Leaves the ground for the home perch before settling down: parrots watch, rest and preen up
 * high. (While watching lasted well under a minute the bird sometimes began it on the ground;
 * a whole spell of watching is not spent down there.)
 */
function leaveGround(c: Ctx): boolean {
  if (c.world.state.bird.mode !== 'ground') return false;
  c.goTo(c.world.spot('home'));
  return true;
}

/** Stands still and listens while the brain's arousal level stays up; false when it has fallen. */
function listen(c: Ctx): boolean {
  if (c.st.arousal < ALERT_AT) return false;
  c.phase('alert', ALERT_HOLD_S);
  return true;
}

/** Looks where the map of the gaze turns the head; the look lasts for as long as its cells hold it there. */
function look(c: Ctx): void {
  c.gazeAt(true);
  c.phase('look', OPEN_ENDED_S);
}

export const perchIdle: BehaviourDef = {
  id: 'perchIdle',
  labelTr: LABEL.idle,
  minDwellS: IDLE_MIN_DWELL_S,
  phases: {
    go: meta(0, 'locomotion', LABEL.walk, true, true),
    look: meta(RES.HEAD, 'restQuiet', LABEL.idle, true, true),
    alert: meta(RES.HEAD | RES.POSTURE, 'restQuiet', LABEL.listen, true, true),
  },
  label(c) {
    return c.st.cur.phase === 'look' && c.feet.moving(c.simTimeMs) ? LABEL.shift : null;
  },
  start(c) {
    if (c.st.cur.flag === IDLE_ALERT && listen(c)) return;
    if (!leaveGround(c)) look(c);
  },
  next(c) {
    if (!listen(c)) look(c);
  },
  tick(c) {
    const cur = c.st.cur;
    if (cur.phase === 'go' || cur.phase === 'alert' || c.st.paused) return;
    if (listen(c)) return;
    if (!c.gazeHeld()) c.gazeAt(true);
    if (cur.dwellS < IDLE_MIN_DWELL_S) return;
    // One look follows another for as long as the watching channel holds.
    if (!c.holds(null, true)) c.finish();
  },
  pose(c, p) {
    const cur = c.st.cur;
    if (cur.phase === 'alert') {
      // Sleeked, upright, head raised and tilted so that one eye faces the room: the eye that
      // looks out to the side `alertSide` of the screen is the raised one. The body is turned
      // towards the viewer whichever way the bird faces, so that eye is the bird's own left one
      // for side 1 and its right one for side -1 in both facings, and a positive roll raises
      // the left eye: the roll needs no facing term. Measured on the drawn bird
      // (tests/unit/alertRig.test.ts); with a facing term a bird facing left raised the other eye.
      const k = Math.min(1, c.st.arousal);
      p.fluff = 0;
      p.headPitch = ALERT_PITCH * k;
      p.headRoll = ALERT_TILT * c.st.alertSide * k;
      return;
    }
    p.headYaw = cur.a;
    p.headPitch = cur.b;
    p.headRoll = cur.c;
  },
};

export const rest: BehaviourDef = {
  id: 'rest',
  labelTr: LABEL.rest,
  minDwellS: REST_MIN_DWELL_S,
  phases: {
    go: meta(0, 'locomotion', LABEL.walk, true, true),
    fluff: meta(RES.POSTURE, 'restQuiet', LABEL.rest, true, true),
    doze: meta(RES.POSTURE | RES.HEAD | FEET, 'restQuiet', LABEL.rest, true, true),
    sickFluff: meta(RES.POSTURE, 'restQuiet', LABEL.sickRest, true, true),
    sickDoze: meta(RES.POSTURE | RES.HEAD | FEET, 'restQuiet', LABEL.sickRest, true, true),
    stir: meta(RES.POSTURE | RES.HEAD | FEET, 'restQuiet', LABEL.rest, true, true),
    sickStir: meta(RES.POSTURE | RES.HEAD | FEET, 'restQuiet', LABEL.sickRest, true, true),
  },
  start(c) {
    const cur = c.st.cur;
    cur.flag = lethargy(c) > SICK_REST_FROM ? 1 : 0;
    if (!leaveGround(c)) fluffUp(c);
  },
  next(c) {
    const cur = c.st.cur;
    if (cur.phase === 'go') fluffUp(c);
    else if (cur.phase === 'fluff' || cur.phase === 'sickFluff') c.phase(cur.flag === 1 ? 'sickDoze' : 'doze', OPEN_ENDED_S);
    else c.finish();
  },
  tick(c) {
    const cur = c.st.cur;
    if ((cur.phase !== 'doze' && cur.phase !== 'sickDoze') || cur.dwellS < REST_MIN_DWELL_S || c.st.paused) return;
    // The doze lasts for as long as the rest channel holds; then the bird stirs.
    if (!c.holds(null, true)) c.phase(cur.flag === 1 ? 'sickStir' : 'stir', REST_STIR_S);
  },
  pose(c, p) {
    const cur = c.st.cur;
    const sick = cur.flag === 1;
    const k = cur.phase === 'fluff' || cur.phase === 'sickFluff' ? ease(cur.t / cur.dur) : 1;
    // Sick: plumage fully fluffed, body low on the perch, eyes mostly shut, head drawn in.
    p.fluff = sick ? 0.3 + 0.65 * k : 0.25 + 0.4 * k;
    p.crouch = (sick ? 0.45 : 0.25) * k;
    const stirring = cur.phase === 'stir' || cur.phase === 'sickStir';
    if (cur.phase !== 'doze' && cur.phase !== 'sickDoze' && !stirring) return;
    // Settling into the doze; stirring, the eyes open. (Which foot is up: neuro/feet.ts.)
    const settle = stirring ? 1 - ease(cur.t / cur.dur) : ease(cur.t / 2);
    p.eyeClosed = (sick ? 0.85 : 0.65) * settle;
    p.headPitch = (sick ? -0.25 : -0.1) * settle;
  },
};

function fluffUp(c: Ctx): void {
  c.phase(c.st.cur.flag === 1 ? 'sickFluff' : 'fluff', REST_FLUFF_S);
}

function nextStroke(c: Ctx): void {
  const cur = c.st.cur;
  cur.a = c.rng.int(TRACTS);
  cur.b = c.rng.next() < 0.5 ? -1 : 1;
  c.phase('select', PREEN_SELECT_S);
}

export const preen: BehaviourDef = {
  id: 'preen',
  labelTr: LABEL.preen,
  minDwellS: PREEN_MIN_DWELL_S,
  phases: {
    go: meta(0, 'locomotion', LABEL.walk, true, true),
    select: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.preen, true, true),
    stroke: meta(RES.BEAK | RES.HEAD | RES.POSTURE, 'maintenance', LABEL.preen, false, true),
    strokeWing: meta(RES.BEAK | RES.HEAD | RES.POSTURE | RES.WINGS, 'maintenance', LABEL.preen, false, true),
    // Only in a save from before 23 Dec 2026: a bout no longer ends in a rouse by rule (neuro/rouse.ts).
    rouse: meta(RES.POSTURE | RES.WINGS | RES.TAIL, 'maintenance', LABEL.preen, false, false),
  },
  start(c) {
    c.st.cur.plan = 0;
    // The head starts from its own posture; after a stroke it is at the part it worked on (`reachedPart`).
    c.st.cur.c = 0;
    if (!leaveGround(c)) nextStroke(c);
  },
  next(c) {
    const cur = c.st.cur;
    switch (cur.phase) {
      case 'go':
        return nextStroke(c);
      case 'select':
        if (cur.plan === PREEN_OVER) return c.finish();
        return c.phase(cur.a === 1 ? 'strokeWing' : 'stroke', c.rng.uniform(STROKE_MIN_S, STROKE_MAX_S));
      case 'stroke':
      case 'strokeWing': {
        const plumage = c.bio.plumage;
        plumage.care = Math.min(1, plumage.care + CARE_PER_STROKE * (1 - plumage.care));
        // The beak has put the feathers of the part it worked on back in place.
        preenPart(plumage, partIndex(cur.a, cur.b), cur.dur);
        cur.n += 1;
        // The head stays at the feathers it has just worked on: the next part is reached from there.
        cur.c = reachedPart(cur.a, cur.b);
        if (cur.plan === PREEN_OVER) return c.finish();
        return nextStroke(c);
      }
      default:
        return c.finish();
    }
  },
  tick(c) {
    const cur = c.st.cur;
    if (cur.phase === 'go' || cur.phase === 'rouse' || cur.plan === PREEN_OVER || cur.dwellS < PREEN_MIN_DWELL_S || c.st.paused) return;
    // One stroke follows another for as long as the preen channel holds; then the stroke in
    // progress is the last.
    if (!c.holds(null, true)) cur.plan = PREEN_OVER;
  },
  pose(c, p) {
    const cur = c.st.cur;
    if (cur.phase === 'rouse') {
      // Rouse: the whole plumage is raised and shaken out.
      const k = bump(cur.t, cur.dur, 0.3, 0.4);
      p.fluff = 0.9 * k;
      p.wingSpread = 0.15 * k;
      p.tailFan = 0.4 * k;
      p.bodyPitch = 0.08 * k * Math.sin(cur.t * 40);
      return;
    }
    const k = cur.phase === 'select' ? ease(cur.t / cur.dur) : 1;
    const nibble = cur.phase === 'select' ? 0 : 0.5 + 0.5 * Math.sin(cur.t * 22);
    // Between two strokes the head goes on from the part it is at (cur.c), not back through its own posture.
    preenReach(p, cur.a, cur.b, k, cur.c);
    // Nor do the eyes open and the plumage settle between two strokes of one bout.
    const kept = cur.c > 0 ? 1 : k;
    p.beakOpen = 0.3 * nibble;
    p.eyeClosed = 0.3 * kept;
    p.fluff = 0.3 + 0.15 * kept;
  },
  resume(c) {
    const cur = c.st.cur;
    if (cur.phase !== 'select' && cur.phase !== 'stroke' && cur.phase !== 'strokeWing') return;
    // The movement that paused the bout had the head; it has left it in its own posture. From there the
    // head reaches the part it was going to again (a stroke cut short is begun anew), not from the part
    // it was at before the pause.
    cur.c = 0;
    c.phase('select', PREEN_SELECT_S);
  },
  preening(c) {
    const cur = c.st.cur;
    const stroke = cur.phase === 'stroke' || cur.phase === 'strokeWing';
    if (!stroke && cur.phase !== 'select') return null;
    return { tract: cur.a, side: cur.b < 0 ? -1 : 1, k: stroke ? 1 : ease(cur.t / cur.dur), t: stroke ? cur.t : 0, n: cur.n };
  },
};

/** Head reach, yaw, pitch, roll and wing spread for one tract and side, in the order of `HEAD_REACH`. */
type Reach = readonly [number, number, number, number, number];

/** Where the head is to preen each tract: 0 breast, 1 wing, 2 back / tail base, 3 flank (side +1). */
const TRACT_REACH: readonly Reach[] = [
  [1, 0.3, -0.85, 0, 0],
  [1, 2.1, -0.5, 0.3, 0.14],
  [1, 2.35, -0.2, 0, 0],
  [1, 1.3, -0.7, -0.2, 0],
];

/** `cur.c` of a preen bout: 0 while the head is in its own posture, else this for the part it is at. */
function reachedPart(tract: number, side: number): number {
  return tract * 2 + (side > 0 ? 1 : 0) + 1;
}

function reachOf(tract: number, side: number): Reach {
  const r = TRACT_REACH[tract] ?? (TRACT_REACH[3] as Reach);
  // Yaw and roll turn with the side; reach, pitch and the spread of the wing do not.
  return [r[0], r[1] * side, r[2], r[3] * side, r[4]];
}

/**
 * Head position for a tract, `k` of the way from where it is: from its own posture (all head channels 0,
 * world/pose.ts basePose) or, with `from` = `reachedPart`, from the part it has just worked on.
 */
function preenReach(p: PoseChannels, tract: number, side: number, k: number, from = 0): void {
  // The beak goes to the bird's own feathers: the neck bends round the shoulder (a look turns it).
  const to = reachOf(tract, side);
  const at: Reach = from > 0 ? reachOf(Math.floor((from - 1) / 2), (from - 1) % 2 === 1 ? 1 : -1) : [0, 0, 0, 0, 0];
  p.headReach = at[0] + (to[0] - at[0]) * k;
  p.headYaw = at[1] + (to[1] - at[1]) * k;
  p.headPitch = at[2] + (to[2] - at[2]) * k;
  p.headRoll = at[3] + (to[3] - at[3]) * k;
  p.wingSpread = at[4] + (to[4] - at[4]) * k;
}
