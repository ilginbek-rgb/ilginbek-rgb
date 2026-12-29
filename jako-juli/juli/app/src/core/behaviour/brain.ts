/**
 * The Brain runs the behaviour system for one step of any length. It is event-driven inside
 * the step: time is consumed up to the next boundary (end of the main phase or travel leg
 * phase, end or effect time of a micro, arbitration), so a phase that ends inside a step hands
 * the remainder to the next phase and bites, sips and droppings are produced one by one
 * whatever the step size.
 *
 * Layers: decision circuit of the neural brain (asked every few seconds while an action runs,
 * after every bite and sip, and when an action ends) -> per-behaviour state machine (the motor
 * program) -> travel legs and pose targets.
 * Resource locks are acquired all-or-nothing at every phase change; the pose of a behaviour is
 * copied only for the resources it holds, so two actions can never drive the same body part.
 */
import { chooseTurn, headingGoal } from '../world/bodyYaw';
import { carriedPose, carryPose, contactShare, drive, followShape, ownJoints, restPose, settled, solveShape, tipInRoom } from '../body/reachPose';
import type { ReachBody } from '../body/reachPose';
import { basePose, neutralPose } from '../world/pose';
/** What is solid within this many body lengths of the feet is what the beak can meet. */
const NEAR_SOLIDS_LEN = P('body.nearSolidsLen');
/** How many stands and points found reachable or not are kept before they are found anew (memory only). Numerical (sayısal). */
const REACH_FROM_KEPT = 4096;
import { modelScale } from '../bio/body';
import { applyStressImpulse, computeSignals, setActivity, voidCloaca } from '../bio/engine';
import type { VoidResult } from '../bio/engine';
import { cloacaFill } from '../bio/body';
import { clamp01, darknessAt, hourOfDay } from '../bio/util';
import { P } from '../params';
import type { NeuralBrain } from '../neuro/circuit';
import { CHANNELS, isChannel } from '../neuro/decide';
import type { Channel, DecisionCircuit, DriveSignals, Outcome, Taste } from '../neuro/decide';
import { gazeHead, gazeLean } from '../neuro/gaze';
import type { GazeCircuit, GazeEye } from '../neuro/gaze';
import type { VoiceCircuit } from '../neuro/voice';
import { DRINK_PHASES } from '../neuro/motor';
import type { MotorCircuit, MotorProgram, MotorWorld } from '../neuro/motor';
import type { FeetCircuit } from '../neuro/feet';
import type { MorselCircuit } from '../neuro/morsel';
import type { StretchCircuit, StretchUse } from '../neuro/stretch';
import type { RouseCircuit } from '../neuro/rouse';
import type { FreezeCircuit } from '../neuro/freeze';
import type { GaitCircuit } from '../neuro/gait';
import type { SpotCircuit } from '../neuro/spot';
import { bodyDishevel, flapParts, rouseParts, stretchParts, tuckParts, wagTail } from '../bio/plumage';

/** The eating phases the motor circuit carries out (the foot phases are its working phase; the pause between morsels too). */
const EAT_MOTOR = ['reach', 'grasp', 'process', 'processFootL', 'processFootR', 'swallow', 'pause', 'wipe'];
import { aliveInSight } from '../neuro/voice';
import type { PlaceCircuit } from '../neuro/place';
import { bowlFields, bowlsGone, bowlsSeen, companyOf, facingToBowl, fieldAt, fieldReach, fieldThreat, flightFrom, lookAround, openSpots, reachSpots, spotsAtBowls } from '../world/sight';
import type { BowlSeen, Sight, Spot } from '../world/sight';
import { spotSenses } from '../world/spotSight';
import type { PlaceSignals } from '../neuro/place';
import { BANDS } from '../neuro/cochlea';
import { nearBoxesWay, nearBoxView, nearEmpty, nearEye, nearOver, nearView, nearWay } from '../neuro/near';
import type { NearBox } from '../neuro/near';
import type { SoundFrame } from '../neuro/cochlea';
import type { SightFrame } from '../neuro/retina';
import type { Rng } from '../rng';
import type { BeakReach, BehaviourInfo, BioSignals, BioState, HopView, PoseChannels, PreenContact, SimEvent, SimState, VocalKind, WingBeat } from '../types';
import { poseAlong, ventFrom } from '../body/vent';
import { wingBeat } from '../world/travelPose';
import type { GaitChooser, TravelHooks } from '../world/travel';
import { flightPower, heldByContact, hopView, retarget, wayVelocity } from '../world/travel';
import {
  advanceTravel,
  beginSinking,
  beginTravel,
  pushStanding,
  startSinking,
  carryFeet,
  canStopTravel,
  currentLeg,
  isAirborne,
  legRemaining,
  shoved,
  shoveRoom,
  planFlight,
  planRoute,
  travelPhaseEnd,
} from '../world/travel';
import { shedLag } from '../world/footing';
import { SURFACE } from '../world/types';
import type { BirdPlace, Leg, Target, Travel } from '../world/types';
import type { World } from '../world/world';
import { DEFS } from './arbiter';
import { lethargy } from './illness';
import { checkLocks, maskNames } from './locks';
import { COMFORT, DEFECATE, DEFECATE_AT_S, DEFECATE_LOCKS, DEFECATE_S, VOCAL, VOCAL_DEFS, idleMicro, microRequired } from './micro';
import { PoseWriter } from './poseWriter';
import { IDLE_ALERT } from './quiet';
import { freshCurrent } from './state';
import { travelMeta } from './travelMeta';
import type { BehaviourId, BehaviourState, Ctx, MicroState, PhaseMeta } from './types';
import { LABEL, RES } from './types';

const TRACE_TAU_S = P('arb.traceTauMin') * 60;
const VOID_MIN_FILL = P('void.minFillG');
/** Half the time the speed of the vent is read over, s; numerical (sayısal). */
const VENT_RATE_DT_S = 1e-4;
const VOCAL_JITTER = P('vocal.durJitter');
const NEAR_FRAME_MS = P('near.frameMs');
const NEAR_STILL_MS = P('near.stillS') * 1000;
const POINTER_RADIUS = P('near.pointerRadiusLen');
const NEAR_BIRD_CONTRAST = P('near.birdContrast');
const NEAR_THING_CONTRAST = P('near.thingContrast');
const ORIENT_AT = P('orient.arousalAt');
/** The novelty cells take in what is seen at least this often while the bird is awake (17 Dec 2026). */
const EAR_GAP_MS = P('orient.gapS') * 1000;
const HPA_GAIN = P('hpa.gain');
const HPA_FEAR = P('hpa.fearGain');
const STRESS_TAU_S = P('stress.decayTauMin') * 60;
const SELF_TAIL_S = P('cd.tailS');
/** Behaviours a sound can make the bird stop for a moment (a meal or a drink is not dropped for it). */
const ORIENT_FROM: ReadonlySet<BehaviourId> = new Set<BehaviourId>(['perchIdle', 'rest', 'preen', 'explore']);
/** What the ear delivers when it is closed: nothing, in every band. */
const SILENCE: readonly number[] = new Array<number>(BANDS).fill(-200);

const EPS = 1e-9;
/** Shortest phase, s: keeps a chain of empty phases from looping in zero time. */
const MIN_PHASE_S = 0.02;
/** One race of the place circuit lasts this long; on a way seen closed the next begins when it ends (§158). */
const RACE_MS = P('place.episodeMs');
const LAND_TRIES = P('world.landTries');
const COMPANY_TAU_S = P('social.companyTauMin') * 60;
const FREE_STEPS = P('world.freeSpotSteps');
/** Nearer than this to where it is, the body does not move at all (world/travel.ts). */
const ARRIVE_EPS = P('move.arriveEpsLen');
/** Phase of any behaviour whose way or place another body has taken: the bird stays where it is. */
const BALK = 'balk';
/** Upper bound of boundary events handled in one step before the step is abandoned. */
const MAX_EVENTS_PER_STEP = 10_000;
const ACTIVITY_INDEX = { sleep: 0, restQuiet: 1, maintenance: 2, locomotion: 3, flight: 4 } as const;
/** How long both wings are held up over the back. */
const BOTH_WINGS_S = P('micro.bothWingsS');
const BEAR_AT = P('feet.bearAt');

const FALLBACK_META: PhaseMeta = { locks: 0, activity: 'restQuiet', label: LABEL.idle, interruptible: true, yieldable: true };

export interface BrainDeps {
  bio: BioState;
  world: World;
  st: BehaviourState;
  options: SimState['options'];
  rng: Rng;
  rngBio: Rng;
  /** The neural brain; this class carries its motor output to the body. */
  neuro: NeuralBrain;
  /** The part of the neural brain that selects what to do. */
  decision: DecisionCircuit;
  /** The part of the neural brain that sees the room and selects where to go. */
  place: PlaceCircuit;
  /** The part of the neural brain that selects where the head looks. */
  gaze: GazeCircuit;
  /** The part of the neural brain that learns how the voice sounds. */
  voice: VoiceCircuit;
  /** The part of the neural brain that carries out an action. */
  motor: MotorCircuit;
  morsel: MorselCircuit;
  stretch: StretchCircuit;
  /** The part of the neural brain that sets off rouses and tail wags. */
  rouse: RouseCircuit;
  /** The part of the neural brain that keeps a frightened bird still. */
  freeze: FreezeCircuit;
  feet: FeetCircuit;
  /** The part of the neural brain that selects how the body goes: on foot, by a hop, on the wing. */
  gait: GaitCircuit;
  /** The part of the neural brain that selects which place to stand of the chosen field the feet take. */
  spot: SpotCircuit;
}

export class Brain implements Ctx {
  readonly bio: BioState;
  readonly world: World;
  readonly st: BehaviourState;
  readonly options: SimState['options'];
  readonly rng: Rng;
  sig: BioSignals;
  simTimeMs: number;
  /** true: an invariant violation throws (tests). false: it is only counted (production). */
  strict = false;

  private readonly rngBio: Rng;
  /** What the cloaca let go in the step in progress, and the bird as it did (never across the end of a step). */
  private leaving: { result: VoidResult; atMs: number; bird: BirdPlace; heading: number; carry: { x: number[]; v: number[] } | undefined; v: { x: number; y: number } } | null = null;
  private readonly neuro: NeuralBrain;
  private readonly decision: DecisionCircuit;
  private readonly place: PlaceCircuit;
  private readonly gaze: GazeCircuit;
  private readonly voice: VoiceCircuit;
  readonly motor: MotorCircuit;
  readonly morsel: MorselCircuit;
  readonly stretch: StretchCircuit;
  readonly rouse: RouseCircuit;
  readonly freeze: FreezeCircuit;
  readonly feet: FeetCircuit;
  readonly gait: GaitCircuit;
  readonly spot: SpotCircuit;
  /** The simulation steps coarsely (fast-forward, time the app was closed): the motor circuit then goes by what it has measured of itself. */
  coarse = false;
  /**
   * The share of the sim's time that passes in real time while the bird lives in front of someone
   * (command `live`): 1 / speed; 0 while it does not (closed time being caught up, a sim run without a shell). Set by the sim.
   */
  liveShare = 0;
  private events: SimEvent[] = [];
  private readonly poseWriter = new PoseWriter();
  /** Sim time at which the neural brain was last lived through by a sense (not saved: a loaded brain starts rested). */
  /** When the camera last handed over a view (sim ms). */
  private seenAtMs = Number.NEGATIVE_INFINITY;
  /** Where the eye was when it last saw the pointer (room DIP). */
  private nearEyeAt: { room: string; x: number; y: number } | null = null;
  /** The side whose gaze cells were ahead when the neural brain was last lived through (0: neither). */
  private gazeSide: -1 | 0 | 1 = 0;
  private readonly hooks: TravelHooks;

  constructor(deps: BrainDeps, simTimeMs: number) {
    this.bio = deps.bio;
    this.world = deps.world;
    this.st = deps.st;
    this.options = deps.options;
    this.rng = deps.rng;
    this.rngBio = deps.rngBio;
    this.neuro = deps.neuro;
    this.decision = deps.decision;
    this.place = deps.place;
    this.gaze = deps.gaze;
    this.voice = deps.voice;
    this.motor = deps.motor;
    this.morsel = deps.morsel;
    this.stretch = deps.stretch;
    this.rouse = deps.rouse;
    this.freeze = deps.freeze;
    this.feet = deps.feet;
    this.gait = deps.gait;
    this.spot = deps.spot;
    this.world.canReach = (x, y, facing) => this.canReach(x, y, facing);
    this.world.reachFrom = (stand, to) => this.reachFrom(stand, to);
    this.simTimeMs = simTimeMs;
    this.sig = computeSignals(this.bio, simTimeMs, this.options);
    const stats = this.st.stats;
    this.hooks = {
      rng: this.rng,
      onLeg: (kind) => {
        stats.legs[kind] = (stats.legs[kind] ?? 0) + 1;
        if (kind === 'fly') stats.flights += 1;
      },
      onLanded: (surfaceId) => {
        this.emit({ type: 'landed', surfaceId });
      },
    };
    // A loaded brain: the eye of the surroundings still sees what it last saw from where the bird
    // stands (the view the gaze circuit kept with its traces), not an empty view. Without this a
    // loaded bird took the difference between nothing and the room around it for a change of
    // light (the far trace) at its first look. Only if the eye is where that view was seen from.
    const view = this.gaze.lastView();
    const eye = this.eyeNow();
    if (view !== null && view.eye.room === eye.room && view.eye.x === eye.x && view.eye.y === eye.y) this.neuro.settleNear(view.light);
  }

  /* ------------------------------ Ctx ------------------------------ */

  refreshSignals(): void {
    this.sig = computeSignals(this.bio, this.simTimeMs, this.options);
  }

  emit(e: SimEvent): void {
    this.events.push(e);
  }

  phase(name: string, durS: number): void {
    const cur = this.st.cur;
    cur.phase = name;
    cur.t = 0;
    cur.dur = Math.max(MIN_PHASE_S, durS);
    this.applyMeta();
  }

  turnToBowl(): boolean {
    const bird = this.world.state.bird;
    if (bird.toBowl || bird.mode !== 'perched' || bird.surfaceId === null) return false;
    const st = this.st;
    const tr = beginTravel(this.world, [], bird.turnTo ?? bird.facing, this.hooks, true);
    // Turned to the bowl at once (no turn left to make): nothing to wait for.
    if (tr === null) return false;
    st.cur.phase = 'go';
    st.cur.t = 0;
    st.cur.dur = MIN_PHASE_S;
    st.travel = tr;
    this.applyMeta();
    return true;
  }

  turnToRub(): boolean {
    const bird = this.world.state.bird;
    if (bird.mode !== 'perched' || bird.surfaceId === null) return false;
    const now = bird.turnTo ?? bird.facing;
    const other = now === 1 ? -1 : 1;
    const there = (facing: 1 | -1): boolean => this.world.touchPoint(facing)?.bird === false;
    if (there(now) || !there(other) || !this.world.canTurn(other)) return false;
    const st = this.st;
    const tr = beginTravel(this.world, [], other, this.hooks, true);
    if (tr === null) return false;
    st.cur.phase = 'toRub';
    st.cur.t = 0;
    st.cur.dur = MIN_PHASE_S;
    st.travel = tr;
    this.applyMeta();
    return true;
  }

  /**
   * The way the body was on in the air when what the bird was doing ended. Its velocity is the body's,
   * not the behaviour's: the way it takes next, or its coming down, goes on from it (23 Dec 2026: a
   * behaviour begun in the air set off from rest, up to 0.7 m/s lost in one 50 ms step). It lives only
   * until then, within the same instant: no time passes for a body in the air that is on no way.
   */
  private wayLeft: Travel | null = null;

  private leaveWay(): void {
    if (this.st.travel !== null && this.world.state.bird.mode === 'flying') this.wayLeft = this.st.travel;
    this.st.travel = null;
  }

  goTo(target: Target, flee = false): void {
    const st = this.st;
    const cur = st.cur;
    cur.phase = 'go';
    cur.t = 0;
    cur.dur = MIN_PHASE_S;
    const world = this.world;
    // Bodies are solid: a place another bird's body takes up is not a place to go to.
    const to = world.freeTarget(target);
    if (to === null && !flee) return this.balk();
    let goal = to ?? target;
    const route = flee ? planFlight(goal) : planRoute(world, goal, this.gaitOf);
    // Its gait cells came out for no way (neuro/gait.ts): it does not set out. What it was doing ends
    // where it stands and the channels race again, as before a place that is taken.
    if (route === null) return this.balk();
    let legs = route;
    // What is solid is solid for a startled bird too: its escape is flown along a way the room
    // allows, like every other flight. A way that leads into a bowl or a branch is not flown.
    if (!this.wayClear(legs)) {
      const around = this.wayAround(goal);
      if (!around) {
        if (!flee) return this.balk();
        // No way out by air: it stays where it stands, and the startle goes on without the flight.
        this.leaveWay();
        this.applyMeta();
        return;
      }
      goal = around.goal;
      legs = around.legs;
    }
    st.travel = beginTravel(world, legs, goal.facing ?? 0, this.hooks, goal.exact === true && goal.facing !== undefined, st.travel ?? this.wayLeft);
    this.wayLeft = null;
    this.applyMeta();
    if (st.voidWanted) this.tryDefecate();
  }

  /**
   * Which of the ways the body can go its gait cells come out for (neuro/gait.ts): what drives them is
   * how strongly the running channel fired at the last decision, the arousal, and how long the way on
   * foot is against the body's own length. null: for none.
   */
  private readonly gaitOf: GaitChooser = (can, afootM) => {
    const channel = this.runningChannel();
    const command = channel === null ? 0 : (this.decision.channelFiring()[CHANNELS.indexOf(channel)] ?? 0);
    return this.gait.choose({ can, afootLen: (afootM * this.world.dipPerM) / this.world.lengthDip, command, arousal: this.st.arousal }, this.rng);
  };

  /** True when the first leg of the way passes nothing solid (through the air: over it). */
  private wayClear(legs: readonly Leg[]): boolean {
    const world = this.world;
    const first = legs[0];
    if (!first) return true;
    const bird = world.state.bird;
    if (first.kind === 'fly') return world.flightClear(bird.x, bird.surfaceId === null ? bird.y : bird.y - world.centreHeight, { surfaceId: first.sb, u: first.ub });
    const dest = world.point(first.sb, first.ub);
    if (first.kind === 'hop') return world.hopClear(bird.x, bird.y, dest.x, dest.y, bird.surfaceId, first.sb);
    if (first.sb !== bird.surfaceId) return true;
    return world.walkClear(bird.x, bird.y, dest.x, dest.y, bird.surfaceId);
  }

  /**
   * How far aside on the surface it stands on a way is looked for, nearest first, in parts of that
   * surface's length: near the feet in the smallest move the body makes at all (`move.arriveEpsLen`),
   * farther off in `world.freeSpotSteps` parts of the surface. The parts alone grow with the surface
   * (40 DIP on a floor 1920 wide): the room between a bowl and another bird was narrower than one of
   * them, and a bird in it stood there for a day with the air open three steps away (29 Dec 2026).
   */
  private asides(here: string): number[] {
    const a = this.world.point(here, 0);
    const b = this.world.point(here, 1);
    const fine = (ARRIVE_EPS * this.world.lengthDip) / Math.max(EPS, Math.hypot(b.x - a.x, b.y - a.y));
    const part = 1 / FREE_STEPS;
    const out: number[] = [];
    if (fine < part) for (let i = 1; i <= FREE_STEPS; i++) out.push(i * fine);
    const near = out[out.length - 1] ?? 0;
    for (let i = 1; i <= FREE_STEPS; i++) if (i * part > near) out.push(i * part);
    return out;
  }

  /**
   * A way past the bodies in between, as the room allows it: straight over them by air; to
   * another free place on the wanted surface (unless only the very place will do), on foot
   * when that place is within reach on foot, else by air; a few
   * steps aside on the surface the bird stands on and then over them; when only the very
   * place will do, by air to the nearest place on its surface where a bird can come down, and
   * from there on foot; or both: a few steps aside, by air to a place near the wanted one, and
   * on foot from there. Null: there is none.
   */
  private wayAround(goal: Target): { goal: Target; legs: Leg[] } | null {
    const world = this.world;
    const bird = world.state.bird;
    const ch = world.centreHeight;
    const y0 = bird.surfaceId === null ? bird.y : bird.y - ch;
    if (world.flightClear(bird.x, y0, goal)) return { goal, legs: planFlight(goal) };
    const here = bird.surfaceId;
    const s = world.surface(here);
    if (!goal.exact) {
      const afoot = here !== null && here === goal.surfaceId && s !== undefined && s.kind !== 'pole';
      for (let i = 1; i <= FREE_STEPS; i++) {
        for (const d of [-i, i]) {
          const u = goal.u + d / FREE_STEPS;
          if (u < 0 || u > 1) continue;
          const t: Target = { ...goal, u, exact: true };
          if (world.freeTarget(t) === null) continue;
          // A place on the surface it stands on that it can walk to is walked to, not flown to.
          if (afoot) {
            const p = world.point(here, u);
            if (world.walkClear(bird.x, bird.y, p.x, p.y, here)) return { goal: { ...goal, u }, legs: [{ kind: s.kind === 'ground' ? 'walk' : 'sidestep', sb: here, ub: u }] };
          }
          if (world.flightClear(bird.x, y0, t)) return { goal: { ...goal, u }, legs: planFlight(t) };
        }
      }
    }
    if (here === null || !s || s.kind === 'pole') return null;
    const asides = this.asides(here);
    let best: { off: number; u: number } | null = null;
    for (const dir of [-1, 1]) {
      for (const off of asides) {
        const u = bird.u + dir * off;
        if (u < 0 || u > 1) break;
        const p = world.point(here, u);
        // The steps aside are over as soon as a body stands in that direction too.
        if (!world.standFree(p.x, p.y, bird.mode, here)) break;
        if (!world.flightClear(p.x, p.y - ch, goal)) continue;
        if (best === null || off < best.off) best = { off, u };
        break;
      }
    }
    if (best !== null) return { goal, legs: [{ kind: s.kind === 'ground' ? 'walk' : 'sidestep', sb: here, ub: best.u }, ...planFlight(goal)] };
    if (goal.surfaceId === here) return null;
    const there = world.surface(goal.surfaceId);
    if (!there || there.kind === 'pole') return null;
    const afoot = (kind: string, id: string, u: number): Leg => ({ kind: kind === 'ground' ? 'walk' : 'sidestep', sb: id, ub: u });
    // The places near the wanted one where a bird can come down, nearest first; when only the
    // very place will do, those from which it can be reached on foot.
    const dest = world.point(goal.surfaceId, goal.u);
    const lands: Target[] = [];
    for (let i = 1; i <= FREE_STEPS && lands.length < LAND_TRIES; i++) {
      for (const d of [-i, i]) {
        const u = goal.u + d / FREE_STEPS;
        if (u < 0 || u > 1) continue;
        const t: Target = { surfaceId: goal.surfaceId, u, exact: true };
        if (world.freeTarget(t) === null) continue;
        const p = world.point(goal.surfaceId, u);
        if (goal.exact && !world.walkClear(p.x, p.y, dest.x, dest.y, goal.surfaceId)) continue;
        lands.push(t);
      }
    }
    const rest: Leg[] = goal.exact ? [afoot(there.kind, goal.surfaceId, goal.u)] : [];
    const reached = (t: Target): Target => (goal.exact ? goal : { ...goal, u: t.u });
    if (goal.exact) {
      for (const t of lands) if (world.flightClear(bird.x, y0, t)) return { goal, legs: [...planFlight(t), ...rest] };
    }
    // A few steps aside first, then by air to one of those places.
    for (const off of asides) {
      for (const dir of [-1, 1]) {
        const u = bird.u + dir * off;
        if (u < 0 || u > 1) continue;
        const p = world.point(here, u);
        if (!world.standFree(p.x, p.y, bird.mode, here) || !world.walkClear(bird.x, bird.y, p.x, p.y, here)) continue;
        for (const t of lands) {
          if (world.flightClear(p.x, p.y - ch, t)) return { goal: reached(t), legs: [afoot(s.kind, here, u), ...planFlight(t), ...rest] };
        }
      }
    }
    return null;
  }

  /**
   * The place the bird wanted, or the way to it, is taken by another body. What it was doing
   * ends where it stands; after a while the channels race again. Nothing here says what the
   * bird does about the other bird.
   */
  private balk(): void {
    const st = this.st;
    DEFS[st.cur.id].abort?.(this);
    this.leaveWay();
    this.place.forget();
    // The channels race at once (§158; before, it stayed where it was for a set time, world.balkS).
    this.phase(BALK, 0);
  }

  /**
   * On a way the eyes see closed (§157, §158, §160): once the body is at rest before it, held in the
   * air (braked to rest) or on foot, or held by what it touches coming down. The place circuit races again, one race after another (each lasts `place.episodeMs`; one
   * begins in each such stretch of sim time the step crosses into). Only the race says where: a
   * field that comes out clearly on top other than the one the bird heads to is where it goes now,
   * a place in it to which the way lies open from where it is (which of them, its landing cells race
   * for, as in `choosePlace`; at a bowl when it went to eat or drink, as in `feedingPlace`). In the air it flies there (travel.ts
   * `retarget`); on foot it goes there as to any goal. A bird coming down that is held up by what it
   * touches pushes off from it to the winner, the same place again included; one coming down in free
   * air cannot: it has no store left and nothing to push off from. Before (18 Dec 2026) a bird held
   * for `world.blockedWaitS` on foot gave up its way and stood for `world.balkS`; in the air nothing
   * was asked of it at all.
   */
  private onTheWay(h: number): void {
    const st = this.st;
    const tr = st.travel;
    if (!tr || st.paused) return;
    const channel = this.runningChannel();
    const air = isAirborne(tr);
    const contact = heldByContact(this.world, tr);
    if (tr.sinking === true && !contact) return;
    // At rest before the way it saw closed: held there (in the air, after braking to rest, or on foot),
    // or held by what it touches, or braking in the air before it (§158). A flight begun in the air sets
    // off from the velocity the body has (travel.ts flightVelocity, §198), so the race may run while it
    // still brakes (§160 had held it back to the body at rest: its speed would have fallen to nothing at once).
    const closed = (tr.heldS ?? 0) > 0 || contact || (air && (tr.pace ?? 1) < 1);
    if (!closed) return;
    if (Math.floor(this.simTimeMs / RACE_MS) === Math.floor((this.simTimeMs - h * 1000) / RACE_MS)) return;
    const world = this.world;
    const sight = lookAround(world);
    const seen = bowlsSeen(world);
    const kind = channel === 'eat' ? 'food' : channel === 'drink' ? 'water' : null;
    const signals = kind ? this.soughtNeed(this.placeSignals(sight, seen)) : this.placeSignals(sight, seen);
    const goal = this.place.goal;
    const field = this.place.reconsider(signals, fieldReach(world, sight), this.simTimeMs, contact);
    if (field < 0 || (field === goal && !contact)) return;
    // A place in it the body goes to from here, by air or on foot along what it stands on (§190).
    const open = reachSpots(world, sight.spots[field] ?? []);
    if (open.length === 0) return;
    const at = kind ? spotsAtBowls(world, open, seen, kind) : [];
    const from = at.length > 0 ? at : open;
    const spot = this.spotOf(sight, from, true);
    if (spot === null) return;
    const facing = at.length > 0 && kind ? facingToBowl(world, spot, seen, kind) : null;
    const target: Target = facing === null ? { surfaceId: spot.surfaceId, u: spot.u } : { surfaceId: spot.surfaceId, u: spot.u, facing, exact: true };
    if (air || tr.sinking === true) {
      st.travel = retarget(world, target, this.hooks, tr);
      this.applyMeta();
    } else this.goTo(target);
  }

  /**
   * In the air with no way it is on and nothing under its feet: what it was doing ends, and it
   * comes straight down where it is (travel.ts `beginSinking`).
   */
  private comeDown(from: Travel | null = this.st.travel ?? this.wayLeft): void {
    this.wayLeft = null;
    const st = this.st;
    const world = this.world;
    const bird = world.state.bird;
    DEFS[st.cur.id].abort?.(this);
    this.place.forget();
    st.paused = false;
    // The dropping reflex goes on (nothing holds a dropping back in the air); its crouch, the tail and the
    // small step are those of a standing bird and end with nothing under its feet.
    const reflex = st.micro[0];
    if (reflex.id === DEFECATE) reflex.held = 0;
    st.cur.phase = BALK;
    const had = shedLag(bird);
    if (bird.mode !== 'flying') {
      bird.mode = 'flying';
      bird.surfaceId = null;
      bird.y -= world.centreHeight;
    }
    st.travel = beginSinking(world, this.hooks, from);
    if (had) {
      st.travel.svx = (st.travel.svx ?? 0) + had.x;
      st.travel.svy = (st.travel.svy ?? 0) + had.y;
    }
    this.applyMeta();
  }

  /**
   * Wood lies where the bird stands. Nothing is asked of the bird here: its body leaves the
   * wood by the shortest way. On foot to the nearest place on the surface it stands on where
   * it fits; where the room leaves no such place, up onto the wood itself (a hop when the legs
   * can take it there, a flight otherwise); failing that, it leaves as it
   * does when the way before it is closed, and at the last to its own branch. A body that is
   * inside wood may move out of it (travel.ts), so none of these ways is held up by that wood.
   */
  private giveWay(): void {
    const st = this.st;
    const world = this.world;
    const bird = world.state.bird;
    const here = bird.surfaceId;
    const s = world.surface(here);
    if (here === null || !s) return this.comeDown();
    // The wood it is inside is not in the way of leaving it (a sloping branch is solid in pieces).
    const wood = world.woodAt(bird.x, bird.y, bird.mode, here);
    const leave = (legs: Leg[]): void => {
      DEFS[st.cur.id].abort?.(this);
      this.place.forget();
      st.paused = false;
      st.cur.phase = BALK;
      st.travel = beginTravel(world, legs, 0, this.hooks, false, st.travel);
      this.applyMeta();
    };
    if (s.kind !== 'pole') {
      const through = [here, ...wood];
      for (const off of this.asides(here)) {
        for (const d of [-off, off]) {
          const u = bird.u + d;
          if (u < 0 || u > 1) continue;
          const p = world.point(here, u);
          if (!world.standFree(p.x, p.y, bird.mode, here) || !world.walkClear(bird.x, bird.y, p.x, p.y, through)) continue;
          return leave([{ kind: s.kind === 'ground' ? 'walk' : 'sidestep', sb: here, ub: u }]);
        }
      }
    }
    for (const id of wood) {
      const top = world.freeTarget({ surfaceId: id, u: world.uAt(id, bird.x) });
      if (top === null) continue;
      return leave(world.legsReach(top) ? [{ kind: 'hop', sb: id, ub: top.u }] : planFlight(top));
    }
    // Inside the nest hollow there is no flying away: the body gets out the way it came in, up
    // the wall and out through the hole onto its rim.
    if (world.inHollow(here, bird.mode)) {
      const rim = world.geo.surfaces.find((f) => f.hollow === 'entrance');
      const out = rim ? planRoute(world, { surfaceId: rim.id, u: 0.5 }, this.gaitOf) : null;
      if (out !== null && out.length > 0) return leave(out);
      return;
    }
    // Standing, it leaves the way a bird does whose way before it is closed: to its own perch, else
    // to the ground under it, each the nearest place there the room leaves a way to (until 18 Dec
    // 2026 by way of turnBack, which is gone; in the air there is no such choice any more).
    for (const c of [world.spot('home'), { surfaceId: SURFACE.ground, u: world.uAt(SURFACE.ground, bird.x) }]) {
      const around = this.wayAround(world.freeTarget(c) ?? c);
      if (around) return leave(around.legs);
    }
    leave(planFlight(world.freeTarget(world.spot('home')) ?? world.spot('home')));
  }

  /** The way that led to a place that turned out to lie elsewhere when the bird was opened: it is not gone on with. */
  private wayGone: Travel | null = null;

  /**
   * What is around the bird has changed. A branch another program drew may have moved or
   * gone: a bird standing on it moves with it, or finds itself in the air; a way that led to
   * a branch that is no longer there ends. A branch that has come to lie where the bird
   * stands pushes it out.
   */
  onOutside(events: SimEvent[]): void {
    this.events = events;
    this.seeThings();
    const st = this.st;
    const world = this.world;
    const bird = world.state.bird;
    const tr = st.travel;
    // The first look after the bird was opened: a place of the save that lies elsewhere now is not the
    // place it stands on or was going to (nobody carried the bird there while the program was closed).
    const shifted = world.drainShifted();
    if (shifted.size > 0) {
      if (tr && tr.legs.some((l) => shifted.has(l.sb))) this.wayGone = tr;
      const on = bird.surfaceId;
      if (on !== null && shifted.has(on)) {
        const still = world.underFeet(on, bird.x, bird.y);
        if (!still) return this.comeDown();
        bird.u = still.u;
      }
    }
    // The feet go with the wood they hold; wood that went farther than the legs reach is gone from under them.
    if (bird.surfaceId !== null && world.surface(bird.surfaceId)?.outside && !carryFeet(world, tr, this.hooks)) return this.comeDown(tr);
    if (tr) {
      if (tr !== this.wayGone && tr.legs.every((l) => world.surface(l.sb) !== undefined) && (bird.surfaceId === null || world.surface(bird.surfaceId) !== undefined)) {
        // The place is back before the bird came to rest: it picks up speed on its way again.
        delete tr.stopping;
        return;
      }
      // On the wing it cannot turn at once: it brakes to rest on its way first (travel.ts) and
      // turns from there. Before 16 Dec 2026 it turned at once and the new flight set off from
      // rest: up to 1.53 m/s lost in one 50 ms step, some 28 m/s².
      const leg = tr.legs[tr.index];
      if (leg?.kind === 'fly' && (tr.phase === 'takeoff' || tr.phase === 'cruise' || tr.phase === 'flare')) {
        tr.stopping = true;
        return;
      }
      if (isAirborne(tr)) return this.comeDown();
      if (bird.surfaceId !== null && world.surface(bird.surfaceId) !== undefined) return this.balk();
    } else if (bird.surfaceId === null || world.surface(bird.surfaceId) !== undefined) {
      if (bird.surfaceId !== null && world.surface(bird.surfaceId)?.outside) world.placeBird(bird.surfaceId, bird.u);
      // Wood has come to lie where the body is (the other program drew its branch anew): two
      // solid things are not in one place, so the body moves out of it.
      if (bird.surfaceId !== null && world.bodyBlocked(bird.x, bird.y, bird.mode, bird.surfaceId, true)) this.giveWay();
      return;
    }
    // Nothing under its feet any more: it is in the air, and comes down onto what is under it.
    st.travel = null;
    this.comeDown(tr);
  }

  finish(): void {
    this.refreshSignals();
    // The action has ended: nothing holds its channel up any more and the channels race.
    this.decision.decide(this.drives(), this.runningChannel(), false, this.simTimeMs);
    this.startBehaviour(this.decision.leader ?? 'perchIdle', 0);
  }

  holds(taste: Taste | null = null, paced = false): boolean {
    if (paced && !this.decision.due(this.simTimeMs, this.bio.asleep, this.st.arousal)) return true;
    this.refreshSignals();
    const running = this.runningChannel();
    const next = this.decision.decide(this.drives(), running, true, this.simTimeMs, taste);
    // Over when its own channel has fallen silent, or when another channel clearly beats it.
    if (running !== null && !this.decision.active(running)) return false;
    return next === null || next === this.st.cur.id;
  }

  outcome(kind: Outcome): void {
    this.decision.outcome(kind, this.drives(), this.runningChannel(), this.simTimeMs);
    // The surprise cells' dopamine reaches the senses too (neuro/circuit.ts, `reward`): what
    // came just before an unexpected good outcome comes to matter, before a disappointment less.
    this.neuro.reward(this.decision.surprise);
    // And the place circuit: where this bite, this sip (or this empty bowl) was is learned. Its
    // hunger (thirst) cells get what they get on the way there (`soughtNeed`): the body's need and
    // the drive of the channel that is eating (drinking). With the body's need alone they hardly
    // fired at a meal, which begins just above the hunger at which eating starts and goes below
    // it, and the memory of where food was found hardly grew (16 Dec 2026).
    const sight = lookAround(this.world);
    this.place.fed(this.soughtNeed(this.placeSignals(sight, bowlsSeen(this.world))), kind === 'food' || kind === 'noFood' ? 'food' : 'water', this.decision.surprise, this.simTimeMs);
  }

  /**
   * What the place circuit is told of the room now: what the eyes see of it (world/sight.ts
   * lookAround), how much food and water they see in the bowls within reach of the beak from each
   * field (bowlFields), and the body's hunger and thirst.
   */
  private placeSignals(sight: Sight, seen: readonly BowlSeen[]): PlaceSignals {
    const gone = bowlsGone(this.world, sight, seen);
    return {
      ...sight,
      food: bowlFields(this.world, sight, seen, 'food'),
      water: bowlFields(this.world, sight, seen, 'water'),
      foodGone: gone.food,
      waterGone: gone.water,
      hunger: this.sig.hunger,
      thirst: this.sig.thirst,
      lethargy: lethargy(this),
    };
  }

  /**
   * Hunger and thirst as they reach the place circuit while the bird goes for food or water:
   * through the decision circuit's eating and drinking channels, each need in proportion to how
   * strongly its channel fired at the last decision, relative to the stronger of the two (the
   * channel that won carries its need whole). A bird that set off to drink is not drawn to where
   * it ate by its hunger alone, nor the other way round; when both channels fired alike, both
   * needs pull. The firing of the two channels itself also reaches the place circuit's hunger and
   * thirst cells (`seekFood`, `seekWater`, neuro/place.ts): a bird that set out to eat looks for
   * food even when its hunger is low. Top-down from the cells that chose what to do; no rule
   * about where to go.
   */
  private soughtNeed(signals: PlaceSignals): PlaceSignals {
    const ch = this.decision.channelFiring();
    const eatA = ch[CHANNELS.indexOf('eat')] ?? 0;
    const drinkA = ch[CHANNELS.indexOf('drink')] ?? 0;
    const top = Math.max(eatA, drinkA);
    if (!(top > 0)) return signals;
    return { ...signals, hunger: (signals.hunger ?? 0) * (eatA / top), thirst: (signals.thirst ?? 0) * (drinkA / top), seekFood: eatA, seekWater: drinkA };
  }

  /** How much food and how much water the eyes see in the bowls now, the most of any one bowl. */
  private bowlSight(seen: readonly BowlSeen[] = bowlsSeen(this.world)): { food: number; water: number } {
    let food = 0;
    let water = 0;
    for (const b of seen) {
      if (b.bowl.kind === 'food') food = Math.max(food, b.seen);
      else water = Math.max(water, b.seen);
    }
    return { food, water };
  }

  /**
   * Where to go to eat (drink): the place circuit races as for any choice (`choosePlace`), with
   * what the eyes see of food and water and the body's need in it. Of the places to stand seen in
   * the field that wins, the feet take one from which the beak gets into a bowl of that kind with
   * something seen in it, if there is one (body geometry), else any; which of them, the landing
   * cells race for (as in choosePlace).
   * At such a place it stands turned to that bowl, at that very place (the beak reaches it only
   * from there). Null when the race sends the bird nowhere.
   *
   * The same after a look about (22 Dec 2026, §22.23k): until then a bird looking about was sent
   * only to a field where it saw a bowl of that kind, and when it saw none the race was not run;
   * the circuit's choice was thrown away by a rule, and a hungry bird stood looking for minutes in
   * one place (§22.23g). Now where it goes is the race's, wherever that is, its own place included.
   */
  feedingPlace(kind: 'food' | 'water'): Target | null {
    const sight = lookAround(this.world);
    const seen = bowlsSeen(this.world);
    const wanted = seen;
    const field = this.place.choose(this.soughtNeed(this.placeSignals(sight, seen)), this.simTimeMs);
    const spots = field < 0 ? undefined : sight.spots[field];
    if (!spots || spots.length === 0) {
      this.place.forget();
      return null;
    }
    const at = spotsAtBowls(this.world, spots, wanted, kind);
    const from = at.length > 0 ? at : spots;
    const spot = this.spotOf(sight, from);
    if (spot === null) {
      this.place.forget();
      return null;
    }
    const facing = at.length > 0 ? facingToBowl(this.world, spot, wanted, kind) : null;
    return facing === null ? { surfaceId: spot.surfaceId, u: spot.u } : { surfaceId: spot.surfaceId, u: spot.u, facing, exact: true };
  }

  choosePlace(): Target | null {
    const sight = lookAround(this.world);
    const field = this.place.choose(this.placeSignals(sight, bowlsSeen(this.world)), this.simTimeMs);
    const spots = field < 0 ? undefined : sight.spots[field];
    if (!spots || spots.length === 0) {
      this.place.forget();
      return null;
    }
    // Which of the places seen in that field the feet take: the landing cells race (`spotOf`).
    const spot = this.spotOf(sight, spots);
    if (spot === null) {
      this.place.forget();
      return null;
    }
    return { surfaceId: spot.surfaceId, u: spot.u };
  }

  /**
   * Which of `places` (places to stand of the field the place circuit chose) the feet take: the landing
   * cells race (neuro/spot.ts) on what the eye gives of each of them (world/spotSight.ts: the free room
   * seen round it, how near it is, whether the way to it is seen open; `open` true: the caller has asked
   * the room, the way to all of them is open). Null when none came out in front: the bird does not go
   * now. Until 24 Dec 2026 a dice (`rng.int`).
   */
  private spotOf(sight: Sight, places: readonly Spot[], open: boolean | null = null): Spot | null {
    const i = this.spot.choose(spotSenses(this.world, sight, places, open), this.rng);
    return i < 0 ? null : (places[i] as Spot);
  }

  arrived(): void {
    if (this.place.goal < 0) return;
    this.place.arrive(lookAround(this.world), this.bio.socialNeed, companyOf(this.world).near, this.simTimeMs);
  }

  escapeTarget(): Target | null {
    // The field the escape race chose when the startle began (see `startleNow`), as the bird
    // sees the room now: of the places to stand seen there, those to which the way lies open
    // from where it is now (optics, world/sight.ts openSpots: the point goTo's flight starts
    // from). None open: it does not fly.
    const field = this.place.goal;
    const sight = lookAround(this.world);
    const spots = field < 0 ? [] : openSpots(this.world, sight.spots[field] ?? []);
    if (spots.length === 0) {
      this.place.forget();
      return null;
    }
    // Which of those the feet take: the landing cells race, in this same step (as in `choosePlace`).
    const spot = this.spotOf(sight, spots, true);
    if (spot === null) {
      this.place.forget();
      return null;
    }
    return { surfaceId: spot.surfaceId, u: spot.u };
  }

  gazeHeld(): boolean {
    return this.gaze.held(this.eyeNow(), this.world.state.bird.facing, this.simTimeMs, this.world.lengthDip);
  }

  frozen(): boolean {
    const goneMs = this.senseLive() ? 0 : this.simTimeMs - Math.max(this.st.heardAtMs, this.st.livedAtMs);
    return this.freeze.holds(this.simTimeMs, this.neuro.fearAfter(goneMs), this.bio.stress);
  }

  gazeAt(hold = false): void {
    const cur = this.st.cur;
    const bird = this.world.state.bird;
    const facing = bird.facing;
    const g = this.gaze.choose(this.eyeNow(), facing, this.simTimeMs, this.world.lengthDip);
    const aim = this.gaze.aim();
    if (!hold) this.gaze.release();
    cur.c = 0;
    if (g < 0 || aim === null) {
      // No posture won: no saccade. The head stays where it is drawn now (the posture this
      // behaviour last held may be gone: a new behaviour starts with zeros, and a phase that
      // did not hold the head let it settle).
      const pose = this.world.state.pose;
      cur.a = pose.headYaw;
      cur.b = pose.headPitch;
      return;
    }
    // Motor execution (geometry and the neck's limits, no choice): the head turns to where the
    // map's population points, against the body's turn in the mode the bird is in.
    const head = gazeHead(aim.alpha, aim.pitch, facing, bird.mode);
    cur.a = head.headYaw;
    cur.b = head.headPitch;
    if (hold) cur.c = gazeLean(aim);
  }

  /** Where the eye is now, as the gaze circuit anchors its traces (room DIP). */
  private eyeNow(): GazeEye {
    const bird = this.world.state.bird;
    const eye = nearEye(bird, this.world.lengthDip);
    return { room: bird.room, x: eye.x, y: eye.y };
  }

  /**
   * One look of the gaze circuit, for the side of the screen the head would turn to (0: no
   * posture won): the side of the floor-plan angle the map's population points to (gaze.ts,
   * `gazeSide`), the same in every mode, since a look is executed against the body's turn of the
   * mode. The alert pose only rolls and pitches the head and never turns it to the look, so this
   * look is not shown as a look (the panel's gaze.last and gaze.looks, the log): the head is not
   * turned to it. Its winner still adapts, as the winner of every race of the map does (whether
   * a posture the head never took should tire is an open modelling question).
   */
  private lookSide(): -1 | 0 | 1 {
    const facing = this.world.state.bird.facing;
    const g = this.gaze.choose(this.eyeNow(), facing, this.simTimeMs, this.world.lengthDip, false);
    const aim = this.gaze.aim();
    return g < 0 || aim === null ? 0 : aim.side;
  }

  vocal(kind: VocalKind): boolean {
    const st = this.st;
    const slot = st.micro[1];
    const busy = st.mainHeld | st.micro[0].held;
    if (slot.id !== '' || (busy & RES.VOICE) !== 0) return false;
    const def = VOCAL_DEFS[kind];
    const durS = def.durS * this.rng.uniform(1 - VOCAL_JITTER, 1 + VOCAL_JITTER);
    slot.id = VOCAL;
    slot.t = 0;
    slot.dur = durS;
    slot.fireAt = -1;
    slot.fired = true;
    slot.held = def.opensBeak && (busy & RES.BEAK) === 0 ? RES.VOICE | RES.BEAK : RES.VOICE;
    slot.a = this.rng.uniform(0, 6.28);
    st.stats.vocals += 1;
    // The bird expects its own voice: what the ear picks up meanwhile is not news.
    st.selfVoiceUntilMs = Math.max(st.selfVoiceUntilMs, this.simTimeMs + (durS + SELF_TAIL_S) * 1000);
    const seed = this.rng.int(2147483647);
    // How a whistle sounds is what the vocal learning circuit has made of it (neuro/voice.ts).
    // Its own random stream is used, so the rest of the bird lives as it would without it.
    const shaped = kind === 'whistle' ? this.voice.call() : null;
    if (shaped !== null && shaped.hz.length > 0) {
      this.emit({ type: 'vocal', kind, durationS: durS, seed, loudness: def.loudness, voice: { hz: shaped.hz, amp: shaped.amp } });
    } else {
      this.emit({ type: 'vocal', kind, durationS: durS, seed, loudness: def.loudness });
    }
    return true;
  }

  /* ------------------------------ public control ------------------------------ */

  /** Starts the first behaviour of a new bird. */
  begin(events: SimEvent[]): void {
    this.events = events;
    this.startBehaviour('perchIdle', 0);
  }

  /**
   * Advances the behaviour system by `dtS` seconds starting at `startMs`. `arbS` is the
   * arbitration interval (0.5 s; the step length in coarse mode).
   */
  update(dtS: number, startMs: number, arbS: number, events: SimEvent[]): void {
    this.events = events;
    const st = this.st;
    // Company eases the social need: the nearer another bird is, the faster.
    if (this.world.outside.bodies.length > 0) {
      const near = companyOf(this.world).near;
      if (near > 0) this.bio.socialNeed *= Math.exp((-dtS * near) / COMPANY_TAU_S);
    }
    let left = dtS;
    let elapsed = 0;
    let guard = 0;
    while (left > EPS) {
      if (++guard > MAX_EVENTS_PER_STEP) {
        this.violation('step did not converge');
        break;
      }
      // The world does not let go of a body in the air: whatever the bird was doing, or stopped doing,
      // in the air and on no way it comes down where it is (§206, 22 Dec 2026: a bird held at a contact
      // stopped idling, the next behaviour dropped the way it was coming down on, and it hung there).
      if (st.travel === null && this.world.state.bird.mode === 'flying') this.comeDown();
      let h = left;
      if (!st.paused) h = Math.min(h, this.mainRemaining());
      for (const m of st.micro) {
        if (m.id !== '') h = Math.min(h, (m.fired ? m.dur : m.fireAt) - m.t);
      }
      h = Math.max(0, Math.min(h, st.arbT));
      // The motor circuit lives through this time; it hands back sooner when the phase it carries
      // out changes or a sip is swallowed.
      const motorLive = this.syncMotor();
      if (h > 0 && motorLive) h = this.motor.run(h, this.motorWorld(), this.coarse);
      if (h > 0) {
        elapsed += h;
        left -= h;
        this.simTimeMs = startMs + elapsed * 1000;
        this.spend(h);
        this.moveReachPose(h);
        if (st.travel) this.onTheWay(h);
      }
      for (const m of st.micro) {
        if (m.id === '') continue;
        if (!m.fired && m.t >= m.fireAt - EPS) this.fireMicro(m);
        if (m.fired && m.t >= m.dur - EPS) this.endMicro(m);
      }
      if (motorLive && !st.paused && !st.travel && this.motor.due()) st.cur.dur = st.cur.t;
      if (!st.paused && this.mainRemaining() <= EPS) this.mainBoundary();
      if (st.arbT <= EPS) {
        st.arbT = arbS;
        this.arbitrate(arbS);
      }
    }
    // Within this step still, so the way it left (`wayLeft`, not saved) is never needed after it.
    if (st.travel === null && this.world.state.bird.mode === 'flying') this.comeDown();
    this.simTimeMs = startMs + dtS * 1000;
    if (!this.bio.asleep && !this.earLive() && !this.eyeLive()) {
      if (this.neuro.nearBusy()) this.liveNear();
      else if (this.liveShare > 0) this.liveSilence();
    }
    this.checkInvariant();
  }

  /** Signals changed outside the behaviour system (bio step). */
  onBioStep(): void {
    this.refreshSignals();
  }

  /** Where the beak is going right now (for the drawing); null when the bird reaches into nothing. */
  reach(): BeakReach | null {
    const st = this.st;
    if (st.paused || st.travel || st.mainHeld === 0) return null;
    return DEFS[st.cur.id].reach?.(this) ?? null;
  }

  /** The part of its plumage the bird is preening right now (for the drawing); null when it does not. */
  preening(): PreenContact | null {
    const st = this.st;
    if (st.paused || st.travel || st.mainHeld === 0) return null;
    return DEFS[st.cur.id].preening?.(this) ?? null;
  }

  /**
   * Whether the tip of the beak gets to (x, y) on wood or a bowl from where the bird stands, with
   * its body round to it: the chain solved within its bands, kept out of what is solid, the tip
   * coming `mot.contactReach` of the way there (as it touches; §170).
   */
  /** Stands and points the beak was found to get to from there or not, the body at rest (`reachFrom`). */
  private reachFromKnown = new Map<string, boolean>();
  private reachFromAt = '';

  /**
   * Whether the tip gets to `to` from feet at `stand`, the body at rest on a perch and turned
   * to it (as it stands at a bowl), or standing on the floor: the whole chain solved within the video bands (§172).
   */
  private reachFrom(stand: { x: number; y: number; facing: 1 | -1 }, to: { x: number; y: number }, mode: 'perched' | 'ground' = 'perched'): boolean {
    // The size of the body is that of the day of its life (it grows by less than 1e-5 of its length a
    // day): the answer is the same for the whole day, and the same after a restart (with the size of
    // the moment it was solved anew every step, and nothing that was found was kept).
    const day = Math.floor(this.sig.ageDays);
    const at = `${day}|${this.world.lengthDip}|${this.world.solidsLaid}`;
    if (at !== this.reachFromAt || this.reachFromKnown.size > REACH_FROM_KEPT) {
      this.reachFromAt = at;
      this.reachFromKnown.clear();
    }
    const key = `${mode}|${stand.x}|${stand.y}|${stand.facing}|${to.x}|${to.y}`;
    const known = this.reachFromKnown.get(key);
    if (known !== undefined) return known;
    const rest = neutralPose();
    basePose(rest, mode);
    const own = ownJoints(rest, mode);
    const body: ReachBody = {
      x: stand.x,
      y: stand.y,
      facing: stand.facing,
      heading: headingGoal(mode, stand.facing, true),
      mode,
      scale: Math.max(1, this.world.lengthDip * modelScale(day)),
    };
    const near = NEAR_SOLIDS_LEN * this.world.lengthDip;
    const depth = this.world.solidDepthNear(stand.x, stand.y, near);
    const d = solveShape(own, body, { x: to.x, y: to.y, side: false }, null, depth, true, this.world.solidRoomNear(stand.x, stand.y, near));
    // It gets there when the tip touches, and is in nothing solid as it does (24 Dec 2026, §304).
    const share = contactShare(own, body, to, d);
    let ok = share <= 1;
    if (ok) {
      const tip = tipInRoom(own, body, share, d);
      ok = !(depth(tip.x, tip.y, tip.z) > 0);
    }
    this.reachFromKnown.set(key, ok);
    return ok;
  }

  private canReach(x: number, y: number, facing: 1 | -1): boolean {
    const bird = this.world.state.bird;
    // Standing on wood or on the floor (24 Dec 2026, §308: until then on wood only, and a bird on the floor pecked at the air).
    if (bird.mode !== 'perched' && bird.mode !== 'ground') return false;
    // Whether the beak gets there at all is the chain's from where the feet stand (§172, as for a
    // place at a bowl): the body's own momentary pose is not asked, the reach itself moves it. Asked
    // with that pose, the answer changed with every change of the pose and was solved anew each time
    // (18 Dec 2026: 7612 solves of 115 steps each in 48 h, the larger part of the reach's cost).
    return this.reachFrom({ x: bird.x, y: bird.y, facing }, { x, y }, bird.mode);
  }

  /** Where the bird stands for a reach of its beak, and how it is turned (core/body/reachPose). */
  private reachBody(): ReachBody {
    const b = this.world.state.bird;
    return {
      x: b.x,
      y: b.y,
      facing: b.facing,
      heading: b.heading ?? headingGoal(b.mode, b.facing, b.toBowl ?? false),
      mode: b.mode,
      scale: Math.max(1, this.world.lengthDip * modelScale(this.sig.ageDays)),
    };
  }

  /**
   * The posture of the beak's reach lives `h` seconds (§170, 18 Dec 2026): its shape follows the
   * reach the chain is solved to, through the body's inertia; its share is the motor circuit's,
   * or, for a reach no motor carries, the behaviour's as the mass and the neck follow it; a reach
   * let go comes back the same way. Nothing of it is put anywhere at once.
   */
  /** The pose with the channels a reach is put on as the body carries them (core/body/reachPose). */
  private carried(): PoseChannels {
    return carriedPose(this.world.state.pose, this.world.state.bird.reachCarry);
  }

  private moveReachPose(h: number): void {
    const bird = this.world.state.bird;
    const r = this.reach();
    let p = bird.reachPose;
    // The channels a reach is put on, as the body carries them (always: a reach taken up finds them where the body has them).
    bird.reachCarry = carryPose(bird.reachCarry, this.world.state.pose, h);
    if (r && (bird.mode === 'perched' || bird.mode === 'ground')) {
      if (!p) p = restPose();
      const own = ownJoints(this.carried(), bird.mode);
      // Sought from the shape solved the step before (the one answer the reach has followed so far,
      // and found again in a few steps), else from what the body holds.
      const to = this.shapeTo(own, r, p.to ?? (p.k > 1e-3 ? p.d : null));
      p.to = to.slice();
      if (p.k > 1e-3) followShape(p, to, h);
      else {
        // With nothing of a reach in the body its shape moves nothing: it is the one solved.
        p.d = to;
        p.dV = to.map(() => 0);
      }
      if (this.motor.isRunning()) {
        p.k = r.k;
        p.kV = r.v ?? 0;
        p.y = this.motor.reachPull();
      } else drive(p, r.k, h);
      bird.reachPose = p;
      return;
    }
    if (!p) return;
    delete p.to;
    // Let go: the share comes back, the shape comes to rest where it is.
    drive(p, 0, h);
    followShape(p, p.d.slice(), h);
    if (settled(p)) delete bird.reachPose;
  }

  /** The beat of the wings right now (for the drawing); null when they do not beat. */
  beat(): WingBeat | null {
    const st = this.st;
    if (st.paused || !st.travel || st.mainHeld === 0) return null;
    return wingBeat(st.travel);
  }

  /** The hop in progress (for the drawing); null when there is none. */
  hop(): HopView | null {
    return this.st.paused ? null : hopView(this.world, this.st.travel);
  }

  info(): BehaviourInfo {
    const st = this.st;
    const tr = st.travel;
    return {
      id: st.cur.id,
      phase: tr ? `${currentLeg(tr).kind}:${tr.phase}` : st.cur.phase,
      labelTr: this.label(),
      locks: maskNames(st.mainHeld | st.micro[0].held | st.micro[1].held),
    };
  }

  /**
   * The pointer moved (room DIP; DIP/s, the mean since the last sample). For the bird it is a
   * thing it sees in its own surroundings on the screen: what reaches the brain is how much of
   * each direction round the eye it takes up while it moves (neuro/near.ts). Whether the bird
   * startles at it, flees from it or gets used to it is up to the cells; nothing here decides it.
   */
  onPointer(room: string, x: number, y: number, speedDipS: number, events: SimEvent[]): void {
    this.events = events;
    const st = this.st;
    const before = st.pointer;
    st.pointer = { room, x, y, speedDipS, simMs: this.simTimeMs };
    // Asleep the eyes are shut.
    if (this.bio.asleep) return;
    // With the ear and the camera closed the brain lives through the view in the sim's own time
    // (see `update`), having rested since it last lived.
    if (!this.earLive() && !this.eyeLive() && !this.neuro.nearBusy()) this.restedSince(0);
    const frames = this.pointerViews(before, st.pointer);
    for (const f of frames) this.neuro.seeNear(f.cells, f.dtS);
  }

  /**
   * With the ear and the camera closed: the brain lives through what the eye still has to see of
   * the surroundings, up to now, and no further than until that has settled.
   */
  private liveNear(): void {
    let startled = false;
    while (this.neuro.nearBusy() && this.simTimeMs - this.st.livedAtMs > EPS) {
      const h = Math.min(NEAR_FRAME_MS, this.simTimeMs - this.st.livedAtMs) / 1000;
      startled = this.liveThrough(SILENCE, h) || startled;
      this.st.livedAtMs += h * 1000;
    }
    this.orient(startled);
  }

  /**
   * What the eye sees of the surroundings while the pointer goes from its last sample to this
   * one (see `nearWay`). A pointer that stood still, or was not in this room, appears where it
   * is now; one that leaves the room is gone from the view.
   */
  private pointerViews(
    before: BehaviourState['pointer'],
    now: BehaviourState['pointer'],
  ): { cells: number[]; dtS: number }[] {
    const bird = this.world.state.bird;
    const wasHere = before.room === bird.room;
    if (now.room !== bird.room) return wasHere ? [{ cells: nearEmpty(), dtS: NEAR_FRAME_MS / 1000 }] : [];
    const L = this.world.lengthDip;
    const eye = nearEye(bird, L);
    const radius = POINTER_RADIUS * L;
    // The bird moved since it last saw the pointer: the view from where it is now is no news.
    const seenFrom = this.nearEyeAt;
    const things = this.thingsView(eye);
    if (wasHere && seenFrom && seenFrom.room === bird.room && Math.hypot(seenFrom.x - eye.x, seenFrom.y - eye.y) > 0.5) {
      this.neuro.settleNear(nearOver(nearView(before.x - eye.x, before.y - eye.y, radius), things));
    }
    this.nearEyeAt = { room: bird.room, x: eye.x, y: eye.y };
    if (this.st.nearThings) this.st.nearThings.eye = { x: eye.x, y: eye.y };
    const moving = wasHere && now.simMs - before.simMs <= NEAR_STILL_MS && now.speedDipS > 0;
    const moveS = moving ? Math.min(NEAR_STILL_MS / 1000, Math.hypot(now.x - before.x, now.y - before.y) / now.speedDipS) : 0;
    // The other things in the view stay where they are while the pointer goes.
    return nearWay({ x: before.x - eye.x, y: before.y - eye.y }, { x: now.x - eye.x, y: now.y - eye.y }, moveS, radius).map((f) => ({ cells: nearOver(f.cells, things), dtS: f.dtS }));
  }

  /** The boxes of what another program draws next to the bird that the eye sees: the other bird's whole outline and its bowls (room DIP). */
  private thingBoxes(): (NearBox & { id: string; contrast: number })[] {
    const out: (NearBox & { id: string; contrast: number })[] = [];
    for (const b of this.world.outside.bodies) {
      // A part of a bird is seen with its whole outline; what is inside the nest hollow is out of sight.
      if (b.part === true || b.hollow === true) continue;
      out.push({ id: b.id, x: b.x, y: b.y, width: b.width, height: b.height, contrast: b.thing === true ? NEAR_THING_CONTRAST : NEAR_BIRD_CONTRAST });
    }
    return out;
  }

  /** The light the things last seen next to the bird leave in each direction round the eye at `eye` (room DIP). */
  private thingsView(eye: { x: number; y: number }): number[] {
    let view = nearEmpty();
    const seen = this.st.nearThings;
    if (!seen || seen.room !== this.world.state.bird.room) return view;
    for (const b of seen.boxes) view = nearOver(view, nearBoxView({ x: b.x - eye.x, y: b.y - eye.y, width: b.width, height: b.height }, b.contrast));
    return view;
  }

  /** The light the pointer leaves in each direction round the eye at `eye` (room DIP): none when it is in another room. */
  private pointerLight(eye: { x: number; y: number }): number[] {
    const p = this.st.pointer;
    if (p.room !== this.world.state.bird.room) return nearEmpty();
    return nearView(p.x - eye.x, p.y - eye.y, POINTER_RADIUS * this.world.lengthDip);
  }

  /**
   * What another program draws next to the bird has changed (16 Dec 2026). For the eye these are
   * things in the bird's own surroundings on the screen, as the pointer is: what reaches the brain
   * is how much of each direction round the eye they take up while they move or appear (near.ts),
   * laid over the pointer. Whether the bird startles, and whether it gets used to them, is up to
   * the cells (TN, ST); nothing here decides it. A thing that has not moved, seen from where the
   * eye is, is no news and is not handed over again.
   */
  private seeThings(): void {
    const bird = this.world.state.bird;
    const eye = nearEye(bird, this.world.lengthDip);
    const boxes = this.thingBoxes();
    const prev = this.st.nearThings;
    // Nothing seen yet and nothing there: the bird lives as if it had not been told.
    if (prev === null && boxes.length === 0) return;
    const same = (a: NearBox, b: NearBox): boolean => Math.max(Math.abs(a.x - b.x), Math.abs(a.y - b.y), Math.abs(a.width - b.width), Math.abs(a.height - b.height)) <= 0.5;
    const unchanged = prev !== null && prev.room === bird.room && prev.boxes.length === boxes.length && boxes.every((b) => prev.boxes.some((p) => p.id === b.id && p.contrast === b.contrast && same(p, b)));
    // `simMs`: when what is there last changed.
    this.st.nearThings = { room: bird.room, eye: { x: eye.x, y: eye.y }, boxes: unchanged ? prev.boxes : boxes, simMs: unchanged ? prev.simMs : this.simTimeMs };
    // Asleep the eyes are shut: what is there on waking is taken as it is.
    if (this.bio.asleep) return;
    const rel = (b: NearBox & { contrast: number }): NearBox & { contrast: number } => ({ x: b.x - eye.x, y: b.y - eye.y, width: b.width, height: b.height, contrast: b.contrast });
    const pointer = this.pointerLight(eye);
    const fresh = prev === null || prev.room !== bird.room;
    if (fresh) {
      if (boxes.length > 0) this.neuro.settleNear(nearOver(pointer, this.thingsView(eye)));
      return;
    }
    // The bird itself moved since it last saw them: the view from where it is now is no news.
    if (Math.hypot(prev.eye.x - eye.x, prev.eye.y - eye.y) > 0.5) {
      let before = pointer;
      for (const b of prev.boxes) before = nearOver(before, nearBoxView(rel(b), b.contrast));
      this.neuro.settleNear(before);
    }
    if (unchanged) return;
    const from = boxes.map((b) => prev.boxes.find((p) => p.id === b.id) ?? null);
    // A thing that was there moved over the time since it was last seen (at most `near.stillS`); one that was not appears where it is.
    const durS = Math.min(NEAR_STILL_MS, this.simTimeMs - prev.simMs) / 1000;
    const moved = from.some((p) => p !== null);
    if (!this.earLive() && !this.eyeLive() && !this.neuro.nearBusy()) this.restedSince(0);
    const frames = nearBoxesWay(from.map((p, i) => rel(p ?? (boxes[i] as NearBox & { contrast: number }))), boxes.map(rel), moved ? durS : 0, pointer);
    for (const f of frames) this.neuro.seeNear(f.cells, f.dtS);
  }

  /**
   * Sound from the ear. The neural brain lives through it (together with what the eye handed
   * over for the same time); this method only carries what its motor side asks for to the body:
   * a startle, a call, and the watchful posture while the arousal level is up.
   */
  onHear(frames: readonly SoundFrame[], events: SimEvent[]): void {
    this.events = events;
    const st = this.st;
    let total = 0;
    for (const f of frames) total += f.dtS;
    this.restedSince(total);
    st.heardAtMs = this.simTimeMs;
    let startled = false;
    for (const f of frames) startled = this.liveThrough(f.bands, f.dtS) || startled;
    this.orient(startled);
  }

  /**
   * The view from the eye (the camera). While the ear is open the view waits for the sound of
   * the same time and is lived through with it; with the ear closed the brain lives through it
   * here, in silence. Asleep the eyes are shut.
   */
  onSee(frames: readonly SightFrame[], events: SimEvent[]): void {
    this.events = events;
    if (this.bio.asleep) return;
    this.seenAtMs = this.simTimeMs;
    const alone = !this.earLive();
    if (alone) {
      let total = 0;
      for (const f of frames) total += f.dtS;
      this.restedSince(total);
    }
    let startled = false;
    for (const f of frames) {
      this.neuro.see(f.cells, f.dtS, f.fovea, f.colour, f.centre, f.aim);
      if (alone) startled = this.liveThrough(SILENCE, f.dtS) || startled;
    }
    if (alone) this.orient(startled);
  }

  /**
   * A bird living in real time (command `live`) with the ear and the camera closed: its brain is
   * not switched off, it hears silence and sees darkness, and all its own sounds come from it. It
   * lives through as much of the time since it last lived as passed in real time (all of it at
   * speed 1; at a higher speed the rest is a rest, as it is for the ear, which hands over sound
   * in real time).
   */
  private liveSilence(): void {
    const st = this.st;
    const sinceS = (this.simTimeMs - Math.max(st.heardAtMs, st.livedAtMs)) / 1000;
    if (sinceS <= EPS) return;
    const totalS = sinceS * this.liveShare;
    this.restedSince(totalS);
    this.orient(this.liveThrough(SILENCE, totalS));
  }

  /** The senses were closed for a while before the `totalS` seconds that arrive now: the neural brain has rested meanwhile. */
  private restedSince(totalS: number): void {
    const gapS = (this.simTimeMs - Math.max(this.st.heardAtMs, this.st.livedAtMs)) / 1000 - totalS;
    // The light of the room went on through the gap; the waking cells of the brain live by it.
    const gapStartMs = this.simTimeMs - (totalS + gapS) * 1000;
    const options = this.options;
    const lightAt = (msInto: number): number => 1 - darknessAt(hourOfDay(gapStartMs + msInto, options), options);
    if (gapS > 0) this.voice.rest(gapS);
    // The generators of its own acts went on being driven by the body: they live through the end of the gap.
    const body = {
      stress: this.bio.stress,
      socialNeed: this.bio.socialNeed,
      asleep: this.bio.asleep,
      vocalising: false,
      practiceUrge: this.voice.practiceDrive(),
      company: this.voice.company,
      light: 1 - this.sig.darkness,
    };
    if (this.neuro.awake && gapS * 1000 > EAR_GAP_MS) this.neuro.rest(gapS, lightAt, body);
    else if (!this.neuro.awake && gapS > 0) this.neuro.wakeUp(gapS, lightAt, body);
    // The strain of the fear that faded in the gap has worn off since like any other.
    if (gapS > 0) applyStressImpulse(this.bio, HPA_FEAR * this.neuro.takeFear() * Math.exp(-gapS / STRESS_TAU_S));
    this.st.livedAtMs = this.simTimeMs;
  }

  /** The neural brain lives through `dtS` seconds of sound (and of the view handed to it); true if it startled. */
  private liveThrough(bands: readonly number[], dtS: number): boolean {
    const st = this.st;
    const out = this.neuro.listen(bands, dtS, {
      stress: this.bio.stress,
      socialNeed: this.bio.socialNeed,
      asleep: this.bio.asleep,
      vocalising: this.simTimeMs < st.selfVoiceUntilMs,
      practiceUrge: this.voice.practiceDrive(),
      company: this.voice.company,
      light: 1 - this.sig.darkness,
      novelty: this.waryHere(),
    });
    // The memory of heard sounds hears the same; the own voice it hears without storing it, and
    // it learns only while something alive is in sight (movement in the room, another bird).
    const company = this.world.outside.bodies.length > 0 ? companyOf(this.world).seen : 0;
    this.voice.hear(bands, dtS, this.simTimeMs < st.selfVoiceUntilMs, aliveInSight(this.neuro.regionRate('TE'), company), this.neuro.arousalLevel, this.neuro.fearLevel);
    // What the eyes saw near the head and in the room in that time leaves its trace in the gaze
    // circuit before anything is done about it: a startle at the pointer sees its own direction.
    // With it the view of the surroundings the eye shows now, whose change of light the gaze
    // circuit takes itself (a pointer moving too far off for the near tectum).
    const cam = this.neuro.gazeSpikes();
    this.gaze.see(this.neuro.nearSpikes(), cam.left, cam.right, this.eyeNow(), this.simTimeMs, this.world.lengthDip, this.neuro.nearLight());
    st.arousal = out.arousal;
    // Arousal drives the stress axis for as long as it lasts.
    applyStressImpulse(this.bio, HPA_GAIN * out.arousal * dtS + HPA_FEAR * this.neuro.takeFear());
    // The side whose gaze cells are ahead right now: where the head turns to if the bird looks up.
    this.gazeSide = out.gaze;
    let startled = false;
    if (out.startle > 0) {
      this.startleNow(out.startle, out.flee);
      startled = true;
    }
    if (out.call && !this.bio.asleep && st.cur.id !== 'eat' && st.cur.id !== 'drink' && st.cur.id !== 'startle') this.vocal('contactCall');
    // The head-shake generator fired: the head is shaken if it is free and the bird is not listening.
    if (out.shake && !this.bio.asleep) this.startComfort('headShake', true);
    // The practice generator fired: a whistle, which the vocal learning circuit shapes (Pepperberg 1999, ch. 12).
    // The bird's own whistles and chatter, and its practice whistles, come from generators of the neural brain.
    const free = !this.bio.asleep && st.cur.id !== 'eat' && st.cur.id !== 'drink' && st.cur.id !== 'startle';
    if (free && (out.practice || out.whistle)) this.vocal('whistle');
    else if (free && out.chatter) this.vocal('chatter');
    return startled;
  }

  /** With the arousal level up, the bird stops what it is doing and looks up. */
  private orient(startled: boolean): void {
    const st = this.st;
    const gaze = this.gazeSide;
    if (startled || this.bio.asleep || st.arousal < ORIENT_AT) return;
    if (st.paused || st.travel || !ORIENT_FROM.has(st.cur.id) || !this.interruptible()) return;
    if (st.cur.id === 'perchIdle' && st.cur.phase === 'alert') return;
    // Towards what it saw move, if it saw anything. A sound has no side for this ear: then the
    // side is where the head's own cells turn it (one look of the gaze circuit); if no posture
    // wins, the side stays what it was.
    const side = gaze !== 0 ? gaze : this.lookSide();
    if (side !== 0) st.alertSide = side;
    this.leaveCurrent();
    this.startBehaviour('perchIdle', IDLE_ALERT);
  }

  /** true while the ear is delivering sound. */
  private earLive(): boolean {
    return this.neuro.awake && this.simTimeMs - this.st.heardAtMs <= EAR_GAP_MS;
  }

  /** true while the camera is delivering views. */
  private eyeLive(): boolean {
    return this.neuro.awake && this.simTimeMs - this.seenAtMs <= EAR_GAP_MS;
  }

  /** true while a sense is delivering, i.e. while the neural brain is lived through (and is the one that calls). */
  private senseLive(): boolean {
    return this.neuro.awake && this.simTimeMs - Math.max(this.st.heardAtMs, this.st.livedAtMs) <= EAR_GAP_MS;
  }

  /**
   * true while the neural brain is in a rest: it has not been lived through for longer than the
   * gap after which it rests (`orient.gapS`). What it fired the last time it was lived through is
   * then no longer its firing; the next time it is lived through, the rest begins by clearing it.
   */
  neuralResting(): boolean {
    return !this.senseLive();
  }

  /**
   * Unless the bird is airborne or mid-reflex, the startle behaviour. `impulse`: how strongly the startle cells fired;
   * it reaches the alarm cells of the escape race. A sleeping bird wakes when its sleep channel no longer holds against the
   * arousal of that moment (neuro/decide.ts), and sleeps on when it does. The stress of the body rises with the fear
   * itself, for as long as it lasts (`liveThrough`), not with this number.
   */
  startleNow(impulse: number, flee: boolean): void {
    const st = this.st;
    const wasAsleep = this.bio.asleep;
    st.stats.startles += 1;
    if (st.travel && isAirborne(st.travel)) return;
    if (st.micro[0].id === DEFECATE && st.micro[0].held !== 0) return;
    if (wasAsleep && this.holds()) return;
    this.leaveCurrent();
    this.startBehaviour('startle', flee ? 1 : 0);
    if (flee) {
      // Where to: the place fields race, those round the bird's own place and those lying the
      // way the tectum last saw something change near the head held back, the alarm pushing; a
      // field drives the race only with the share of its room to stand to which the way lies
      // open from where the bird is (optics, world/sight.ts fieldReach). The flight itself
      // starts at the end of the flinch (`escapeTarget`).
      const world = this.world;
      const sight = lookAround(world);
      const eye = this.eyeNow();
      const near = this.gaze.nearNow(eye, this.simTimeMs, world.lengthDip);
      this.place.escape(sight, fieldThreat(world, sight, eye, near), clamp01(impulse), this.simTimeMs, fieldReach(world, sight, flightFrom(world), false));
    }
    this.vocal('alarm');
  }

  /** Drops whatever is going on and stands idle (after a rehome or a new layout). */
  reset(events: SimEvent[]): void {
    this.events = events;
    this.leaveCurrent(true);
    this.st.voidWanted = false;
    this.startBehaviour('perchIdle', 0);
  }

  /* ------------------------------ pose ------------------------------ */

  /** Pose targets of the locked resources, smoothed into the persistent pose. */
  writePose(dtS: number): void {
    const before = this.leaving === null ? null : { ...this.world.state.pose };
    this.poseWriter.write(this, dtS);
    if (before !== null) this.letGo(before, dtS);
  }

  /* ------------------------------ invariant ------------------------------ */

  checkInvariant(): void {
    const st = this.st;
    const msg = checkLocks(st, st.paused ? 0 : this.meta().locks, [microRequired(st.micro[0]), microRequired(st.micro[1])]);
    if (msg) this.violation(msg);
  }

  private violation(msg: string): void {
    this.st.stats.lockViolations += 1;
    if (this.strict) throw new Error(`behaviour invariant: ${msg}`);
    // Production: counted, then repaired, so one fault cannot repeat on every tick.
    for (const slot of this.st.micro) this.clearMicro(slot);
    this.applyMeta();
  }

  /* ------------------------------ internals ------------------------------ */

  /** The name of what the bird is seen doing: the phase's, unless the behaviour names it by what is seen. */
  private label(): string {
    const st = this.st;
    if (st.paused) return LABEL.defecate;
    if (st.travel) return this.meta().label;
    return DEFS[st.cur.id].label?.(this) ?? this.meta().label;
  }

  private meta(): PhaseMeta {
    const st = this.st;
    if (st.travel) return travelMeta(st.travel);
    return DEFS[st.cur.id].phases[st.cur.phase] ?? FALLBACK_META;
  }

  private interruptible(): boolean {
    const st = this.st;
    const def = DEFS[st.cur.id];
    if (st.travel) return canStopTravel(st.travel) && (def.phases.go?.interruptible ?? false);
    return this.meta().interruptible;
  }

  /**
   * Wakes the motor circuit when the action in progress is one it carries out (drinking, standing
   * at the cup) and lets it sleep otherwise. True while it carries the action out.
   */
  private syncMotor(): boolean {
    const st = this.st;
    let prog: MotorProgram | null = null;
    if (!st.paused && !st.travel) {
      if (st.cur.id === 'drink' && (DRINK_PHASES as readonly string[]).includes(st.cur.phase)) prog = 'drink';
      else if (st.cur.id === 'eat' && EAT_MOTOR.includes(st.cur.phase)) prog = 'eat';
    }
    if (prog) {
      const was = this.motor.isRunning() && this.motor.program() === prog;
      this.motor.start(prog);
      // The neck may still be out from a reach just let go: the new one starts from there.
      const rp = this.world.state.bird.reachPose;
      if (!was && rp) this.motor.seedReach(rp.k, rp.y);
      // So may the head be raised or lowered: its pitch starts from where it is (24 Dec 2026).
      if (!was) this.motor.seedPitch(this.world.state.pose.headPitch);
      // Turned round to what it rubs its beak on: the meal is over, no command to eat comes with it.
      if (!was && st.cur.phase === 'wipe') this.motor.commandEnds();
    } else this.motor.stop();
    return prog !== null;
  }

  /** What the motor circuit's senses can feel of the world now. */
  private motorWorld(): MotorWorld {
    const w = this.motorSenses();
    // Where the tip, as the posture holds it, meets the point it goes to (§170).
    const bird = this.world.state.bird;
    const r = this.reach();
    if (r && (bird.mode === 'perched' || bird.mode === 'ground')) w.contactK = bird.reachPose ? contactShare(ownJoints(this.carried(), bird.mode), this.reachBody(), r, bird.reachPose.d) : 2;
    return w;
  }

  private motorSenses(): MotorWorld {
    // The bowl under the beak, whoever's it is (world.beakBowl), and whether there is anything in it.
    if (this.motor.program() === 'eat') {
      const bowl = this.world.beakBowl('food');
      // What there is to rub the beak on is felt for once the meal is over (the wipe; §170: finding it is a reach solved).
      const at = this.st.cur.phase === 'wipe' ? this.world.touchPoint() : null;
      return { target: bowl !== null && this.tipGets('food'), water: false, food: bowl !== null && bowl.amount > EPS, wood: at !== null && !at.bird && this.tipAt(at) };
    }
    const bowl = this.world.beakBowl('water');
    return { target: bowl !== null && this.tipGets('water'), water: bowl !== null && bowl.amount > EPS };
  }

  /**
   * Whether the tip gets to the take point in the bowl under the beak from where the bird stands
   * now, as its body is (§172): a beak that does not get there touches nothing, and the circuit
   * finds nothing there (`motor.nothingThere`), as it does with no bowl at all.
   */
  private tipGets(kind: 'food' | 'water'): boolean {
    const at = this.world.beakPoint(kind, 'take');
    return at !== null && this.tipAt(at);
  }

  /**
   * The same for any point the beak is going to: the wood it is to be wiped on too. (Until 23 Dec 2026
   * the wipe did not ask: at the edge of its reach the tip stayed in the air, nothing was rubbed off and
   * the bird rubbed on for hours, §246.)
   */
  private tipAt(at: { x: number; y: number }): boolean {
    // The shape the posture goes to now, solved for this very point from the body as it is (the
    // one drawn): before the first such solve the beak has not yet tried. Solved here, not taken as it was left:
    // until 24 Dec 2026 a wipe was asked with the shape of the reach into the food bowl, and at one stand by the bowl
    // a bird that gets to the wood was told it does not (20 of 27 meals, §307).
    const bird = this.world.state.bird;
    const to = bird.reachPose?.to;
    const r = this.reach();
    if (!to || !r || r.x !== at.x || r.y !== at.y || (bird.mode !== 'perched' && bird.mode !== 'ground')) return true;
    const own = ownJoints(this.carried(), bird.mode);
    return contactShare(own, this.reachBody(), at, this.shapeTo(own, r, to)) <= 1;
  }

  /** The shape of the body whose tip gets nearest to where the beak is going, sought from the shape `from`. */
  private shapeTo(own: ReturnType<typeof ownJoints>, r: BeakReach, from: number[] | null): number[] {
    const bird = this.world.state.bird;
    const near = NEAR_SOLIDS_LEN * this.world.lengthDip;
    return solveShape(own, this.reachBody(), { x: r.x, y: r.y, side: r.from === 'side' }, from, this.world.solidDepthNear(bird.x, bird.y, near), false, this.world.solidRoomNear(bird.x, bird.y, near));
  }

  private mainRemaining(): number {
    const st = this.st;
    return st.travel ? legRemaining(st.travel) : st.cur.dur - st.cur.t;
  }

  /** Books `h` seconds: activity tally, label time, phase / travel / micro timers. */
  private spend(h: number): void {
    const st = this.st;
    // A body held up by what it touches is not flying (§157 (i)): it rests there, and its store fills.
    const act = heldByContact(this.world, st.travel) ? 'restQuiet' : this.bio.activity;
    st.tally[ACTIVITY_INDEX[act]] += h;
    if (act === 'flight') st.flightWork += h * flightPower(st.travel);
    // Flapping pushes the wing, flank and tail feathers out of place; the head tucked into the back the back feathers.
    if (act === 'flight') flapParts(this.bio.plumage, h);
    else if (st.cur.id === 'sleep' && st.cur.phase === 'asleep') tuckParts(this.bio.plumage, h);
    const label = this.label();
    st.stats.labelS[label] = (st.stats.labelS[label] ?? 0) + h;
    // Another body has come onto it where it stands: the world pushes it out (travel.ts). On a way
    // it is on, the way goes on (its steps may not take it deeper; in the air it is pushed there).
    if (!st.travel) pushStanding(this.world, h);
    if (!st.paused) {
      st.cur.t += h;
      st.cur.dwellS += h;
      if (st.travel) advanceTravel(this.world, st.travel, h, this.bio);
    }
    // Done at the bowl, the body turns back from it (the bird chooses only the way it faces).
    const bird = this.world.state.bird;
    // To wood or a bowl it only feels with its beak it turns as to the bowl it eats from (24 Dec 2026, §307: turned as it
    // sits, the beak ended 10 DIP short of the wood at every touch of an exploring bird).
    const feels = st.cur.id === 'explore' && st.cur.phase === 'touch' && bird.mode === 'perched' && this.world.touchPoint()?.bird === false;
    if (!st.travel && feels && !bird.toBowl) chooseTurn(bird, bird.turnTo ?? bird.facing, true);
    if (bird.toBowl && !st.travel && !feels && st.cur.id !== 'eat' && st.cur.id !== 'drink') chooseTurn(bird, bird.turnTo ?? bird.facing, false);
    // The body's turn runs on in its own time, whatever the bird is doing.
    const turned = this.world.advanceBody(h, shoveRoom(this.world, st.travel, h));
    if (st.travel) {
      if (turned.moved !== 0) shoved(this.world, st.travel);
      // A bowl keeps it from turning to where it goes: a closed way.
      if (turned.stopped && (st.travel.phase === 'turn' || st.travel.phase === 'move')) st.travel.heldS = (st.travel.heldS ?? 0) + h;
    }
    for (const m of st.micro) if (m.id !== '') m.t += h;
    st.arbT -= h;
  }

  private mainBoundary(): void {
    const st = this.st;
    if (st.travel) {
      // Its place went while it flew: at the end of the flare it is at rest above where the place
      // was, and turns from there instead of landing on nothing.
      const was = st.travel;
      if (was.stopping === true && was.sinking !== true && was.phase === 'flare' && was.legs[was.index]?.kind === 'fly') {
        startSinking(this.world, was);
        return;
      }
      const sank = was.sinking === true;
      if (!travelPhaseEnd(this.world, st.travel, this.hooks)) {
        this.applyMeta();
        if (st.voidWanted) this.tryDefecate();
        return;
      }
      st.travel = null;
      // It came down where its speed left it, not where it was going: what it was doing ends there.
      if (sank && st.cur.phase !== BALK) {
        DEFS[st.cur.id].abort?.(this);
        this.place.forget();
        st.cur.phase = BALK;
      }
    }
    this.refreshSignals();
    // What it was doing ended at a taken place or a closed way: the channels race afresh.
    if (st.cur.phase === BALK) return this.finish();
    DEFS[st.cur.id].next(this);
  }

  /** Acquires the locks of the phase in progress (all-or-nothing) and sets the activity level. */
  private applyMeta(): void {
    const st = this.st;
    const m = this.meta();
    st.mainHeld = 0;
    st.paused = false;
    for (const slot of st.micro) {
      if ((slot.held & m.locks) === 0) continue;
      if (slot.id === DEFECATE) {
        // The reflex cannot be cut short: the phase waits for it with nothing held.
        st.paused = true;
        if (!this.bio.asleep) setActivity(this.bio, 'restQuiet', false);
        return;
      }
      this.clearMicro(slot);
    }
    st.mainHeld = m.locks;
    setActivity(this.bio, m.activity, m.activity === 'sleep');
  }

  private clearMicro(slot: MicroState): void {
    // A shake that ran, to its end or cut short, has put the feathers back for as long as it ran.
    if (slot.id === 'rouse') rouseParts(this.bio.plumage, Math.min(slot.t, slot.dur));
    if (slot.id === 'tailWag') wagTail(this.bio.plumage, Math.min(slot.t, slot.dur));
    Object.assign(slot, idleMicro());
  }

  private startBehaviour(id: BehaviourId, flag: number): void {
    const st = this.st;
    const def = DEFS[id];
    st.cur = freshCurrent(id, flag);
    this.leaveWay();
    this.gaze.release();
    // Whatever the bird was heading for is given up with what it was doing.
    this.place.forget();
    this.emit({ type: 'behaviour', id, labelTr: def.labelTr });
    def.start(this);
    // A body in the air that was on a way and is on none now comes down from where it is, with the
    // velocity it has there (§206; the next step would bring it down all the same, from rest).
    if (st.travel === null && this.wayLeft !== null && this.world.state.bird.mode === 'flying') this.comeDown();
  }

  /**
   * Abandons the running behaviour where the bird stands (its abort path) and cancels the
   * comfort and voice micros. A defecation reflex in progress is kept unless `clearReflex`.
   */
  private leaveCurrent(clearReflex = false): void {
    const st = this.st;
    DEFS[st.cur.id].abort?.(this);
    st.travel = null;
    this.wayLeft = null;
    st.paused = false;
    st.mainHeld = 0;
    for (const slot of st.micro) if (clearReflex || slot.id !== DEFECATE) this.clearMicro(slot);
    const bird = this.world.state.bird;
    if (bird.surfaceId === null) {
      // Only reachable from outside (rehome while airborne): put the bird on its roost.
      this.world.placeBirdHome();
    }
  }

  /** A bird that only stands (watching, resting, asleep) leaves its feet to their cells; for anything else it has both down. */
  private stand(): void {
    const st = this.st;
    const id = st.cur.id;
    const still = !st.travel && !st.paused && this.world.state.bird.mode === 'perched' && (id === 'perchIdle' || id === 'rest' || id === 'sleep');
    // A leg on its way back from a stretch bears nothing yet: the other foot stays where it is.
    const bears = Math.abs(this.world.state.pose.legBack) <= BEAR_AT;
    if (still && bears) this.feet.stand(this.simTimeMs, st.arousal, id !== 'perchIdle');
    else this.feet.down(this.simTimeMs);
  }

  private arbitrate(dtS: number): void {
    const st = this.st;
    const decay = Math.exp(-dtS / TRACE_TAU_S);
    for (const key in st.traces) st.traces[key] = (st.traces[key] as number) * decay;
    if (st.arousal > 0 && !this.senseLive()) st.arousal = 0;
    this.refreshSignals();
    this.stand();
    if (!st.paused) DEFS[st.cur.id].tick?.(this);
    if (this.sig.voidUrge >= 1 || st.voidWanted) this.tryDefecate();
    this.stretch.live(this.simTimeMs, this.muscleUse());
    if (!this.bio.asleep) this.spawnMicros(dtS);
    if (st.paused) return;
    if (st.cur.dwellS < DEFS[st.cur.id].minDwellS || !this.interruptible()) return;
    if (!this.decision.due(this.simTimeMs)) return;
    // The action in progress holds its own channel up; another channel has to beat it clearly.
    const next = this.decision.decide(this.drives(), this.runningChannel(), true, this.simTimeMs);
    if (next === null || next === st.cur.id) return;
    this.leaveCurrent();
    this.startBehaviour(next, 0);
  }

  /** The channel of the action in progress (a startle is a reflex, not one of the channels). */
  private runningChannel(): Channel | null {
    const id = this.st.cur.id;
    return isChannel(id) ? id : null;
  }

  /** What the body tells the decision circuit's sense cells. */
  private drives(): DriveSignals {
    const st = this.st;
    const sig = this.sig;
    const seen = this.bowlSight();
    return {
      hunger: sig.hunger,
      satiety: sig.satiety,
      thirst: sig.thirst,
      sleepPropensity: sig.sleepPropensity,
      darkness: sig.darkness,
      fatigue: this.bio.fatigue,
      lethargy: lethargy(this),
      curiosity: this.bio.curiosity,
      placeHere: this.place.hereLevel,
      stress: this.bio.stress,
      plumageNeed: 1 - this.bio.plumage.care,
      foodMissing: this.simTimeMs < st.foodRecheckMs ? 1 : 0,
      waterMissing: this.simTimeMs < st.waterRecheckMs ? 1 : 0,
      arousal: st.arousal,
      company: this.world.outside.bodies.length > 0 ? companyOf(this.world).seen : 0,
      foodSeen: seen.food,
      waterSeen: seen.water,
      wary: this.waryHere(),
    };
  }

  /** How strongly the amygdala-like cells round where the bird is fired at the last look or choice (neuro/place.ts waryNear); 0 in the air. */
  private waryHere(): number {
    const bird = this.world.state.bird;
    return this.place.waryNear(bird.surfaceId === null ? -1 : fieldAt(this.world, bird.x, bird.y));
  }

  /**
   * Starts the defecation reflex. A main phase that can yield the body waits for it (the bird crouches); one that
   * cannot, a flight above all, goes on, and the reflex runs beside it holding nothing.
   */
  private tryDefecate(): void {
    const st = this.st;
    const slot = st.micro[0];
    if (cloacaFill(this.bio.cloaca) < VOID_MIN_FILL) {
      st.voidWanted = false;
      return;
    }
    if (slot.id === DEFECATE) return;
    const beside = (st.mainHeld & DEFECATE_LOCKS) !== 0 && !this.meta().yieldable;
    if (!beside && (st.mainHeld & DEFECATE_LOCKS) !== 0) {
      st.paused = true;
      st.mainHeld = 0;
      if (!this.bio.asleep) setActivity(this.bio, 'restQuiet', false);
    }
    if (slot.id !== '') this.clearMicro(slot);
    slot.id = DEFECATE;
    slot.t = 0;
    slot.dur = DEFECATE_S;
    slot.fireAt = DEFECATE_AT_S;
    slot.fired = false;
    slot.held = beside ? 0 : DEFECATE_LOCKS;
    slot.a = 0;
    st.voidWanted = false;
  }

  private fireMicro(m: MicroState): void {
    m.fired = true;
    if (m.id !== DEFECATE) return;
    const result = voidCloaca(this.bio, this.simTimeMs, this.rngBio);
    if (!result) return;
    this.st.stats.voids += 1;
    this.refreshSignals();
    const bird = this.world.state.bird;
    const carry = bird.reachCarry;
    this.leaving = {
      result,
      atMs: this.simTimeMs,
      bird: { ...bird },
      heading: bird.heading ?? headingGoal(bird.mode, bird.facing, bird.toBowl ?? false),
      carry: carry ? { x: carry.x.slice(), v: carry.v.slice() } : undefined,
      v: this.st.paused ? { x: 0, y: 0 } : wayVelocity(this.world, this.st.travel),
    };
  }

  /**
   * The cloaca opened during this step (`fireMicro`): the dropping leaves the vent from where it was then, as fast as
   * it moved: with the body on its way, the body's turn, and its posture between the two ends of the step.
   */
  private letGo(before: PoseChannels, dtS: number): void {
    const l = this.leaving;
    this.leaving = null;
    if (l === null) return;
    const world = this.world;
    const after = world.state.pose;
    const tS = dtS - (this.simTimeMs - l.atMs) / 1000;
    const L = world.lengthDip * modelScale(this.sig.ageDays);
    const at = (d: number): { x: number; y: number } => {
      const c = l.carry;
      const pose = poseAlong(before, after, dtS > 0 ? (tS + d) / dtS : 1);
      return ventFrom(c ? carriedPose(pose, { ...c, x: c.x.map((x, i) => x + (c.v[i] as number) * d) }) : pose, l.bird.mode, l.bird.facing, l.heading + (l.bird.headingV ?? 0) * d);
    };
    const p = at(0);
    const p0 = at(-VENT_RATE_DT_S);
    const p1 = at(VENT_RATE_DT_S);
    const k = L / (2 * VENT_RATE_DT_S * world.dipPerM);
    const dropping = world.addDropping(l.result, l.atMs, {
      x: l.bird.x + p.x * L,
      y: l.bird.y - p.y * L,
      vx: l.v.x + (p1.x - p0.x) * k,
      vy: l.v.y - (p1.y - p0.y) * k,
      on: l.bird.surfaceId,
      mode: l.bird.mode,
    });
    this.emit({ type: 'dropping', dropping: { ...dropping, tint: [dropping.tint[0], dropping.tint[1], dropping.tint[2]], ...(dropping.fall ? { fall: { ...dropping.fall } } : {}) } });
  }

  private endMicro(m: MicroState): void {
    if (m.id === 'wingStretch') {
      this.stretch.done(m.a < 0 ? 'left' : m.a > 0 ? 'right' : 'both');
      stretchParts(this.bio.plumage, m.a);
    }
    if (m.id === 'yawn') this.stretch.done('yawn');
    // The defecation reflex, and a comfort movement that paused the main phase, hand it back.
    const handsBack = m === this.st.micro[0] && m.id !== '' && m.id !== VOCAL;
    this.clearMicro(m);
    if (handsBack && this.st.paused) {
      this.applyMeta();
      if (!this.st.paused) DEFS[this.st.cur.id].resume?.(this);
    }
  }

  /**
   * Starts comfort movement `id` if the body slot and its resources are free and the bird is not
   * listening. `fromCells`: the movement was set off by a generator of the neural brain; like the
   * defecation reflex it may then pause a main phase that can yield the resources it needs, and the
   * phase goes on when it ends.
   */
  private startComfort(id: string, fromCells = false, side = 0): void {
    const st = this.st;
    const body = st.micro[0];
    const def = COMFORT.find((d) => d.id === id);
    if (!def || body.id !== '' || st.paused || st.arousal >= ORIENT_AT) return;
    if ((def.locks & st.micro[1].held) !== 0) return;
    if ((def.locks & st.mainHeld) !== 0) {
      if (!fromCells || !this.meta().yieldable) return;
      st.paused = true;
      st.mainHeld = 0;
      if (!this.bio.asleep) setActivity(this.bio, 'restQuiet', false);
    }
    body.id = def.id;
    body.t = 0;
    body.dur = id === 'wingStretch' && side === 0 ? BOTH_WINGS_S : def.durS;
    body.fireAt = -1;
    body.fired = true;
    body.held = def.locks;
    body.a = side;
  }

  /** Which muscles the bird is using, and how awake it is (for the cells that feel them, neuro/stretch.ts). */
  private muscleUse(): StretchUse {
    const st = this.st;
    const id = st.cur.id;
    return {
      wings: this.world.state.bird.mode === 'flying',
      jaw: (id === 'eat' || id === 'drink' || id === 'preen' || (st.micro[1].held & RES.BEAK) !== 0) && !st.travel,
      wake: this.bio.asleep ? 0 : 1 - Math.min(1, Math.max(0, this.sig.sleepPropensity)),
    };
  }

  /**
   * Stretches and yawns, set off by their cells (neuro/stretch.ts); rouses and tail wags, set off by
   * the cells that feel how far the feathers are out of place (neuro/rouse.ts).
   */
  private spawnMicros(dtS: number): void {
    const st = this.st;
    const body = st.micro[0];
    const busy = st.travel !== null || st.cur.id === 'eat' || st.cur.id === 'drink' || st.cur.id === 'startle';
    // A bird that is listening keeps still.
    if (body.id === '' && !st.paused && st.arousal < ORIENT_AT) {
      // One movement at a time in the body slot: a yawn that finds it taken stays due.
      for (const move of this.stretch.ask(this.simTimeMs, st.arousal, st.cur.id === 'rest', busy)) {
        if (move === 'yawn') this.startComfort('yawn', true);
        else this.startComfort('wingStretch', true, move === 'left' ? -1 : move === 'right' ? 1 : 0);
      }
      if (body.id !== '') return;
      const pl = this.bio.plumage;
      const shake = this.rouse.ask(this.simTimeMs, bodyDishevel(pl), pl.tailDishevel, st.arousal, busy);
      if (shake !== null) this.startComfort(shake === 'rouse' ? 'rouse' : 'tailWag', true);
      if (body.id !== '') return;
      const held = st.mainHeld | st.micro[1].held;
      const u = this.rng.next();
      let acc = 0;
      // While the senses live, head shakes come from the head-shake generator of the neural brain
      // (neuro/circuit.ts, HS), not from this draw.
      const neural = this.senseLive();
      for (const def of COMFORT) {
        if (neural && def.id === 'headShake') continue;
        acc += (def.perMin * dtS * st.traits.activity) / 60;
        if (u >= acc) continue;
        if ((def.locks & held) === 0) this.startComfort(def.id);
        break;
      }
    }
    // All its spontaneous sounds come from generators of the neural brain (neuro/circuit.ts: DM,
    // VW, VC, PG; see liveThrough), and only while it is lived through. Time that is caught up
    // with nobody there has none (16 Dec 2026: before, a draw over a hand-written day curve made
    // them while the brain was not lived through).
  }
}
