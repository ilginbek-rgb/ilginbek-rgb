/**
 * The bird's neural brain, sixth part: how a chosen action is carried out.
 *
 * The decision circuit (decide.ts) chooses what the bird sets out to do. This circuit carries it
 * out: which movement comes after which, how long each lasts and how far the head and the beak
 * go are what its cells and the body they move do. Nothing here says "dip for half a second" or
 * "lean 0.85": a phase lasts until its cells tire or what the beak feels hands over to the next.
 * It carries out drinking and taking a morsel (reach, grasp, work it in the beak, swallow); the
 * other actions follow (docs/TEST-SONUCLARI.md).
 *
 *   CMD   command cells of the action, held on while the decision circuit's channel holds
 *         (a brainstem command that sets how strongly the program runs; Grillner & El Manira
 *         2020, abstract: "brainstem command systems" set the level of the pattern generators,
 *         the basal ganglia select which program runs)
 *   DIP   pattern generator of drinking: one group of cells per phase (dip the beak, lap, raise
 *   LAP   the head). A group excites itself and, weakly, the group that follows it; all of them
 *   RAISE drive the inhibitory cells PGI, which hold all of them back, so one phase runs at a
 *   PGI   time. A phase's cells tire as they fire (adaptation current), so a phase ends by
 *         itself; what the beak feels ends it sooner (sensory feedback that acts by phase;
 *         Rossignol et al. 2006, abstract)
 *   TCH   touch cells of the beak tip, firing while the tip is in the water (trigeminal
 *         input; Zeigler & Miller 1975, abstract: the trigeminal nerve signals where food is at
 *         the beak and how far the mouth is open). They excite LAP
 *   MTH   mouth cells, firing more the fuller the mouth is. They excite RAISE
 *   SPU   spindles of the neck (added 17 Dec 2026): they fire while the head is still lower than
 *   SPD   the neck's muscles want it (SPU) or still higher (SPD), and fall silent once it has come
 *         where it is sent. A phase hands over to the next when its sense comes, not by a clock:
 *         SPU holds back dipping, lapping, reaching and grasping while the head is still on its way
 *         up; SPD holds back lapping, raising, grasping and swallowing while it is still on its way
 *         down. (Spindles that fire on the mismatch of intended and actual length, through the
 *         co-activation of their own fibres, are general physiology, not read in a source here;
 *         in a parrot not checked.)
 *   TI    inhibitory interneurons of the touch: the touch that opens lapping or grasping also
 *         ends the dip or the reach, so the reach does not race the grasp once the tip is there.
 *   RCH   motor pools: reach out, draw back, raise the head, open and close the beak (the jaw
 *   WDR   openers are the final common path of the opening; Klein et al. 1985, abstract). The
 *   HUP   two jaw pools hold each other back through interneurons and tire as they fire, so
 *   JO    under a steady drive from LAP they take turns: the beak opens and closes. (A pair of
 *   JC    half-centres; that organisation is general knowledge, not read in a source here.)
 *   JOI, JCI  the jaw interneurons
 *   EREACH  pattern generator of taking a morsel, wired as the drinking one: reach to the bowl,
 *   GRASP   close the beak on what the tip touches, work the morsel in the beak (the jaw
 *   PROC    half-centres beat under it), raise the head and swallow. Only one program's groups
 *   SWAL    are awake at a time.
 *   HELD    cells that fire while a morsel is held in the beak (trigeminal, as TCH). They
 *           excite PROC: the morsel in the beak holds the working phase on until it is worked.
 *   PHX     throat pool (tongue and pharynx), driven by SWAL: it pushes a worked bolus down.
 *   ING     stretch afferents of the gullet and crop (added 16 Dec 2026), firing as hard as the
 *           last bolus was pushed down and fading after it (`mot.ingestTauS`); the slow
 *           contraction waves of the crop make them fire more or less (`mot.gutWave*`). They
 *           hold the command cells back: after a swallow the bird pauses, its beak empty, until
 *           they have faded enough for the command to start the next reach. This is the pause
 *           between morsels (phase 'pause': no group leads, the command is silent, the beak is
 *           empty). Vagal stretch afferents of the crop and gut that end a meal are general
 *           knowledge; that they also pace the morsels within it is this model's reading.
 *
 * The body (here, not in the drawing): each pool's firing contracts its muscle with a time
 * constant; the head goes where reach and draw-back together send it, with the lag of its mass;
 * the beak is open as far as the openers beat the closers. The tip touches the water near the
 * end of its way to the cup's take point (`mot.contactReach`; the take point lies a little under
 * the surface, world.beakPoint). While the tip is in the water each opening and closing of the
 * beak brings water into the mouth; with the head raised it runs down by its weight, and once the
 * mouth is empty the sip is swallowed.
 *
 * A morsel is taken when the beak closes on it with the tip at the food. It is worked by the
 * beak's own movement: each opening and closing does a share of the work the morsel needs (a
 * seed's husk, a pellet's hardness: the food's handling time), and once it is worked it lies in
 * the mouth as a bolus that the throat pool pushes down, and it is swallowed whole once the
 * mouth is empty (16 Dec 2026; before, it ran down by its weight like water). The morsel turns in
 * the beak as it is worked (`mot.morselTurn*`): turned away from its seat, each movement of the
 * beak does less of the work, so the same food never takes exactly as long twice. With an empty
 * bowl under it the tip touches the bottom and the beak closes on nothing; the behaviour tells
 * the decision circuit of the disappointment (behaviour/feeding.ts).
 *
 * Learning (cerebellum-like correction; that the climbing fibres carry an error is general
 * knowledge, not what the source read here says, see Wylie 2013): the synapses from DIP onto the
 * reach pool grow while the tip stalls short of the water and shrink with the speed of a hard
 * touch. A reach that has grown weak (a weak bird, a deeper cup) is so made good over the next
 * dips. Everything else is wired at hatching and fixed.
 *
 * Time: the circuit lives through every millisecond while it carries out an action, and sleeps
 * (its populations dormant) while it does not. While its cells run it measures itself: how long a
 * sip takes and how full it is, how long a morsel takes to be grasped, how fast the beak works
 * it, how long from worked to swallowed (running means over its last `mot.quickWindow`). When
 * the simulation steps coarsely (fast-forward, the time the app was closed) and it has enough of
 * these measurements, it goes by them instead of running its cells (as a rough account of what
 * the cells would have done; nothing is drawn then). Until then the cells run, coarse or not.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { POSE_RANGES } from '../world/pose';
import { Net } from './net';
import type { NetLive, PlasticSpec, PopSpec, ProjSpec } from './net';

/** The phases of drinking, in the order the generator is wired; their names are the behaviour's phases. */
export const DRINK_PHASES = ['dip', 'lap', 'raise'] as const;
export type DrinkPhase = (typeof DRINK_PHASES)[number];

/** The phases of taking one morsel. */
export const EAT_PHASES = ['reach', 'grasp', 'process', 'swallow', 'pause', 'wipe'] as const;
export type EatPhase = (typeof EAT_PHASES)[number];

/** The actions the circuit can carry out. */
export type MotorProgram = 'drink' | 'eat';

/** What the body can feel of the world right now. */
export interface MotorWorld {
  /** The bird stands where its beak can be sent to the cup. */
  target: boolean;
  /** There is water in the cup. */
  water: boolean;
  /** There is food in the bowl under the beak (eating). */
  food?: boolean;
  /** Something solid is before the beak to rub it on (a branch, a bowl's rim). */
  wood?: boolean;
  /**
   * Share of the way at which the tip of the beak, as the posture holds it, meets what it reaches
   * for (core/body/reachPose.contactShare; above 1: it does not get there). Left out: `mot.contactReach`.
   */
  contactK?: number;
}

/** What the motor circuit hands to the body this moment. */
export interface MotorOut {
  /** Share of the beak's way to the cup's take point, 0..1. */
  reach: number;
  /** How fast that share changes, per second (the body's own speed, for drawing it between two steps). */
  reachV: number;
  beakOpen: number;
  headPitch: number;
  /** Turn of the head to one side (+) or the other, as the rubbing cells move it. */
  headYaw: number;
}

export interface MotorState {
  weights: Record<string, number[]>;
  rng: number[];
  /** Sips swallowed and dips that stalled, in this brain's life (shown, not used). */
  sips: number;
  stalls: number;
  /**
   * Where it is in the action it carries out (null: it carries none out): the cells and synapses
   * as they are this millisecond and the body they move. Saved so that a bird saved while it
   * drinks goes on exactly as it would have.
   */
  live?: { net: NetLive; body: number[]; act: number[] } | null;
  /**
   * What is left on the edges of the beak, 0..1. It outlasts the action (`live`): what a meal left is there until it
   * is wiped off. Absent (saves from before schema 25): as in `live`, else none.
   */
  residue?: number;
  /** What the circuit has measured of itself: running mean and sample count per measure. */
  means?: Record<string, [number, number]>;
}

export interface MotorReadout {
  cells: number;
  synapses: number;
  running: boolean;
  program: MotorProgram;
  phase: DrinkPhase | EatPhase | null;
  out: MotorOut;
  /** How firmly a morsel is held (0..1) and the share of its work still to do. */
  held: number;
  work: number;
  mouth: number;
  /** Mean weight of the learning reach synapses relative to how they were wired. */
  reachGain: number;
  sips: number;
  stalls: number;
}

const N = P('mot.groupCells');
const PG = DRINK_PHASES.map((p) => p.toUpperCase());
const EG = ['EREACH', 'GRASP', 'PROC', 'SWAL'];
/** Place of the pause in the eating phases: no group of the program leads (the command is held back). */
const PAUSE_AT = EAT_PHASES.indexOf('pause');
const WIPE_AT = EAT_PHASES.indexOf('wipe');
/** Wiping the beak after a meal: the residue afferents, the left and right rubbing half-centres and their interneurons. */
const WG = ['RES', 'SWL', 'SWR', 'SWLI', 'SWRI'];
const GROUPS: Record<MotorProgram, readonly string[]> = { drink: PG, eat: EG };
const NAMES: Record<MotorProgram, readonly string[]> = { drink: DRINK_PHASES, eat: EAT_PHASES };
const POOLS = ['RCH', 'WDR', 'HUP', 'JO', 'JC'] as const;
const LEARN = 'DIP>RCH';
const EPS = 1e-9;

/**
 * How far a body moving at `v` with acceleration `a` (per ms, per ms²) goes before it comes to
 * rest with no acceleration left, slowing no harder than `most` and changing its acceleration
 * no faster than `jerk` (per ms³): the acceleration falls at `jerk` to the largest slowing it
 * needs (at most `most`), stays there, and dies away at `jerk` to nothing as the speed does.
 */
export function stopWay(v: number, a: number, most: number, jerk: number): number {
  if (v <= 0) return 0;
  // Already slowing harder than the rest of the speed needs: it lets go of it at once, and comes
  // to rest before the slowing has died away (when the speed, v + a·t + jerk·t²/2, is spent).
  if (a < 0 && jerk * v < (a * a) / 2) {
    const t = (-a - Math.sqrt(a * a - 2 * jerk * v)) / jerk;
    return v * t + (a * t * t) / 2 + (jerk * t * t * t) / 6;
  }
  let peak = Math.sqrt(jerk * v + (a * a) / 2);
  let hold = 0;
  if (peak > most) {
    peak = most;
    hold = (v + (a * a) / (2 * jerk) - (most * most) / jerk) / most;
  }
  let x = 0;
  let s = v;
  let acc = a;
  const run = (t: number, j: number): void => {
    x += s * t + (acc * t * t) / 2 + (j * t * t * t) / 6;
    s += acc * t + (j * t * t) / 2;
    acc += j * t;
  };
  run((a + peak) / jerk, -jerk);
  run(Math.max(0, hold), 0);
  run(peak / jerk, jerk);
  return x;
}

function clamp01(x: number): number {
  return x < 0 ? 0 : x > 1 ? 1 : x;
}

export class MotorCircuit {
  readonly net: Net;
  /**
   * A cut nerve of the beak tip (experiments only): the touch cells get nothing from the beak. As
   * after a trigeminal cut in pigeons (Zeigler & Miller 1975), the bird should still dip and swallow,
   * only less well.
   */
  touchCut = false;
  private readonly rng: Rng;
  private readonly slot: Record<string, number> = {};
  private readonly dormantKeys: string[];
  private readonly ranges: Record<string, { start: number; n: number }> = {};
  /** Activation of each pool's muscle and each phase group's level, 0..~1. */
  private readonly act: Record<string, number> = {};
  private readonly dMuscle: number;
  private readonly perSpike: number;
  private readonly dNeck: number;
  private readonly dMass: number;
  /** Share of the way to the pools' drive the muscles' force goes in a ms (`mot.activationMs`). */
  private readonly dAct: number;
  /** How hard the neck slows into the end of a reach, per ms² (as hard as its pull speeds it up from rest). */
  private readonly endDecel: number;
  /**
   * How quickly that slowing builds up and dies away, per ms³: the braking pull is the neck's own
   * muscles', built up through the head's mass (`mot.neckMassMs`) like any pull of theirs, so it
   * reaches its full strength over one mass lag and does not jump on or off (§190, 22 Dec 2026).
   */
  private readonly endJerk: number;
  private readonly spindleFull: number;
  private readonly contactAt: number;
  private readonly lapFill: number;
  private readonly drainPerMs: number;
  private readonly leadMin: number;
  private readonly stallGap: number;
  private readonly dSlow: number;
  private reachSlow = 0;
  /** Speed of the reach in the last step, per second. */
  private reachV = 0;
  /** Change of the reach's speed in the last step, per ms² (how hard the neck is speeding it up or slowing it). */
  private reachA = 0;

  private readonly neckMs: number;
  private stillMs = 0;
  private readonly impactGain: number;
  private readonly cmdCurrent: number;
  private readonly senseCurrent: number;
  private readonly pitchMax: number;
  /** What sticks to the edges of the beak after morsels, 0..1, and how the rubbing takes it off. */
  private residue = 0;
  private wipeMs = 0;
  /** This meal's wipe has been measured. */
  private wiped = false;
  private yaw = 0;
  private readonly yawMax: number;
  private readonly residuePerMorsel: number;
  private readonly residueCurrent: number;
  private readonly wipePerTurn: number;
  private running = false;
  /** The bird does not stand where its beak can be sent to the cup (seen at the last run). */
  private lost = false;
  private prog: MotorProgram = 'drink';
  private readonly graspFill: number;
  private readonly workPerS: number;
  /** How firmly a morsel is held, the work it still needs (beak travel), and whether the take was booked. */
  private held = 0;
  private work = 0;
  private taken = false;
  /** Self-measurement: ms since the last sip (drinking), stage of the morsel (0 to grasp, 1 worked, 2 to swallow) and ms in it, the morsel's whole work. */
  private cycleMs = 0;
  private stage = 0;
  private stageMs = 0;
  private workInit = 0;
  /** The swallowed morsel's afferent drive (1 at the swallow, fading as it passes down) and its fading per ms. */
  private ingest = 0;
  private readonly dIngest: number;
  private readonly pushPerMs: number;
  /** How the held morsel lies against the beak's touch receptors (slow wander around 0), its decay per ms and step. */
  private turn = 0;
  /** The slow contraction waves of the gullet and crop (log of the afferents' gain), its decay per ms and step. */
  private gut = 0;
  /** The reach now running started out of a pause between morsels (not at the start of a meal). */
  private afterPause = false;
  private readonly dGut: number;
  private readonly gutStep: number;
  private readonly dTurn: number;
  private readonly turnStep: number;
  private readonly means: Record<string, [number, number]> = {};
  private readonly quickMin: number;
  private readonly quickWindow: number;
  private cmdOn = false;
  private reachK = 0;
  /** Where the neck's muscles have brought their pull on the head so far (the neck's first stage, 17 Dec 2026). */
  private reachY = 0;
  private yawY = 0;
  /** Where the raising muscles have brought their pull on the head's pitch so far (its mass stage, 24 Dec 2026). */
  private pitchY = 0;
  /**
   * The force of the reaching and of the rubbing muscles (§195, 22 Dec 2026): it follows the
   * pools' drive with the muscle's activation time and the neck's mass follows it in turn. Put on
   * the mass at once, the drive gave the head its whole acceleration in the first millisecond.
   */
  private reachF = 0;
  private yawF = 0;
  private beak = 0;
  private pitch = 0;
  private mouth = 0;
  private drained = 0;
  private touching = false;
  private leader = -1;
  private impact = 0;
  /** Milliseconds owed to the next step (time comes in fractions of a millisecond). */
  private carryMs = 0;
  private pendingPhase = false;
  private swallowed = 0;
  private sips = 0;
  private stalls = 0;
  /** Level of the error cells (a reach that ended short) and whether the tip is on its way in. */
  private err = 0;
  private approaching = false;
  private readonly synapseCount: number;

  constructor(seed: number, saved: MotorState | null) {
    const tau = P('mot.cellTauMs');
    const ref = P('nx.refMs');
    const spread = P('mot.cellSpread');
    const noise = P('mot.noise');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const fullPerMs = P('mot.fullRateHz') / 1000;
    const pop = (key: string, adaptInc = 0, adaptTauMs = 0, tauMs = tau, biasSpread = spread): PopSpec => ({ key, n: N, tauMs, refMs: ref, adaptInc, adaptTauMs, noise, biasSpread });
    const pops: PopSpec[] = [
      pop('CMD'),
      ...PG.map((k) => pop(k, P('mot.phaseAdaptInc'), P('mot.phaseAdaptTauMs'))),
      pop('PGI', 0, 0, P('nx.fastCellTauMs')),
      pop('TCH'),
      pop('MTH'),
      pop('RCH'),
      pop('WDR'),
      pop('HUP'),
      pop('JO', P('mot.jawAdaptInc'), P('mot.jawAdaptTauMs')),
      pop('JC', P('mot.jawAdaptInc'), P('mot.jawAdaptTauMs')),
      pop('JOI', 0, 0, P('nx.fastCellTauMs')),
      pop('JCI', 0, 0, P('nx.fastCellTauMs')),
      // Taking a morsel (added after the drinking cells, so their wiring is drawn as before).
      // Their cells' own differences are drawn below from a seed of their own.
      ...EG.map((k) => pop(k, P('mot.phaseAdaptInc'), P('mot.phaseAdaptTauMs'), tau, 0)),
      pop('HELD', 0, 0, tau, 0),
      pop('ING', 0, 0, tau, 0),
      pop('PHX', 0, 0, tau, 0),
      // Wiping the beak (added last, so the cells above are wired as before).
      pop('RES', 0, 0, tau, 0),
      pop('SWL', P('mot.wipeAdaptInc'), P('mot.wipeAdaptTauMs'), tau, 0),
      pop('SWR', P('mot.wipeAdaptInc'), P('mot.wipeAdaptTauMs'), tau, 0),
      pop('SWLI', 0, 0, P('nx.fastCellTauMs'), 0),
      pop('SWRI', 0, 0, P('nx.fastCellTauMs'), 0),
      // The neck's spindles (added last, 17 Dec 2026, so the cells above are wired as before).
      pop('SPU', 0, 0, tau, 0),
      pop('SPD', 0, 0, tau, 0),
      pop('TI', 0, 0, P('nx.fastCellTauMs'), 0),
    ];
    // A group of N cells firing at the full rate delivers the named current to each receiver.
    const exc = (current: number): number => (current * (1 - Math.exp(-1 / excTau))) / (N * fullPerMs);
    const inh = (current: number): number => (current * (1 - Math.exp(-1 / inhTau))) / (N * fullPerMs);
    const jitter = P('mot.wiringJitter');
    const all = (w: number) => (_i: number, _j: number, r: Rng) => w * r.uniform(1 - jitter, 1 + jitter);
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, w: number): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight: all(w) });
    const learning: PlasticSpec = {
      rate: P('mot.learnRate'),
      baseline: 0,
      maxGain: P('mot.learnMaxGain'),
      minGain: P('mot.learnMinGain'),
      eligTauMs: P('mot.eligTauMs'),
      driftTauMs: P('mot.driftDays') * 86_400_000,
    };
    const pool = P('mot.w.pool');
    const projs: ProjSpec[] = [
      fixed('CMD>DIP', 'CMD', 'DIP', false, exc(P('mot.w.cmd'))),
      fixed('CMD>LAP', 'CMD', 'LAP', false, exc(P('mot.w.cmdOther'))),
      fixed('CMD>RAISE', 'CMD', 'RAISE', false, exc(P('mot.w.cmdOther'))),
      ...PG.map((k) => fixed(`${k}>${k}`, k, k, false, exc(P('mot.w.self')))),
      ...PG.map((k, i) => fixed(`${k}>${PG[(i + 1) % PG.length]}`, k, PG[(i + 1) % PG.length] as string, false, exc(P('mot.w.chain')))),
      ...PG.map((k) => fixed(`${k}>PGI`, k, 'PGI', false, exc(P('mot.w.toInh')))),
      ...PG.map((k) => fixed(`PGI>${k}`, 'PGI', k, true, inh(P('mot.w.fromInh')))),
      fixed('TCH>LAP', 'TCH', 'LAP', false, exc(P('mot.w.touch'))),
      fixed('MTH>RAISE', 'MTH', 'RAISE', false, exc(P('mot.w.mouth'))),
      { key: LEARN, pre: 'DIP', post: 'RCH', inhibitory: false, use: 0, recoverMs: 1, plastic: learning, weight: all(exc(pool)) },
      // While it laps the head stays down: the lap phase holds the reach (it does not learn).
      fixed('LAP>RCH', 'LAP', 'RCH', false, exc(pool)),
      fixed('LAP>JO', 'LAP', 'JO', false, exc(P('mot.w.jawDrive'))),
      fixed('LAP>JC', 'LAP', 'JC', false, exc(P('mot.w.jawDrive'))),
      fixed('RAISE>WDR', 'RAISE', 'WDR', false, exc(pool)),
      fixed('RAISE>HUP', 'RAISE', 'HUP', false, exc(pool)),
      fixed('JO>JOI', 'JO', 'JOI', false, exc(P('mot.w.jawInter'))),
      fixed('JOI>JC', 'JOI', 'JC', true, inh(P('mot.w.jawCross'))),
      fixed('JC>JCI', 'JC', 'JCI', false, exc(P('mot.w.jawInter'))),
      fixed('JCI>JO', 'JCI', 'JO', true, inh(P('mot.w.jawCross'))),
      // Taking a morsel: the same plan as drinking.
      fixed('CMD>EREACH', 'CMD', 'EREACH', false, exc(P('mot.w.cmd'))),
      ...EG.slice(1).map((k) => fixed(`CMD>${k}`, 'CMD', k, false, exc(P('mot.w.cmdOther')))),
      ...EG.map((k) => fixed(`${k}>${k}`, k, k, false, exc(P('mot.w.self')))),
      ...EG.map((k, i) => fixed(`${k}>${EG[(i + 1) % EG.length]}`, k, EG[(i + 1) % EG.length] as string, false, exc(P('mot.w.chain')))),
      ...EG.map((k) => fixed(`${k}>PGI`, k, 'PGI', false, exc(P('mot.w.toInh')))),
      ...EG.map((k) => fixed(`PGI>${k}`, 'PGI', k, true, inh(P('mot.w.fromInh')))),
      fixed('TCH>GRASP', 'TCH', 'GRASP', false, exc(P('mot.w.touch'))),
      fixed('HELD>PROC', 'HELD', 'PROC', false, exc(P('mot.w.held'))),
      fixed('MTH>SWAL', 'MTH', 'SWAL', false, exc(P('mot.w.bolus'))),
      fixed('EREACH>RCH', 'EREACH', 'RCH', false, exc(pool)),
      fixed('EREACH>JO', 'EREACH', 'JO', false, exc(pool)),
      fixed('GRASP>RCH', 'GRASP', 'RCH', false, exc(pool)),
      fixed('GRASP>JC', 'GRASP', 'JC', false, exc(pool)),
      fixed('PROC>JO', 'PROC', 'JO', false, exc(P('mot.w.jawDrive'))),
      fixed('PROC>JC', 'PROC', 'JC', false, exc(P('mot.w.jawDrive'))),
      fixed('PROC>WDR', 'PROC', 'WDR', false, exc(pool)),
      fixed('SWAL>WDR', 'SWAL', 'WDR', false, exc(pool)),
      fixed('SWAL>HUP', 'SWAL', 'HUP', false, exc(pool)),
      // After the swallow the swallowed morsel's afferents hold the command back: the bird pauses
      // (no phase leads) until they have faded enough for the command to start the next reach.
      fixed('ING>CMD', 'ING', 'CMD', true, inh(P('mot.w.ingestHold'))),
      // The swallow drives the tongue and throat, which push a solid bolus down.
      fixed('SWAL>PHX', 'SWAL', 'PHX', false, exc(pool)),
      // Wiping the beak: the afferents of what sticks to its edges drive the neck down to what is
      // before it and both rubbing half-centres; each half-centre silences the other through its
      // interneurons until it tires, so the beak is rubbed to one side, then the other.
      fixed('RES>RCH', 'RES', 'RCH', false, exc(pool)),
      fixed('RES>SWL', 'RES', 'SWL', false, exc(P('mot.w.wipeDrive'))),
      fixed('RES>SWR', 'RES', 'SWR', false, exc(P('mot.w.wipeDrive'))),
      fixed('SWL>SWLI', 'SWL', 'SWLI', false, exc(P('mot.w.jawInter'))),
      fixed('SWLI>SWR', 'SWLI', 'SWR', true, inh(P('mot.w.wipeCross'))),
      fixed('SWR>SWRI', 'SWR', 'SWRI', false, exc(P('mot.w.jawInter'))),
      fixed('SWRI>SWL', 'SWRI', 'SWL', true, inh(P('mot.w.wipeCross'))),
      ...['DIP', 'LAP', 'EREACH', 'GRASP'].map((k) => fixed(`SPU>${k}`, 'SPU', k, true, inh(P('mot.w.spindle')))),
      ...['LAP', 'RAISE', 'GRASP', 'SWAL'].map((k) => fixed(`SPD>${k}`, 'SPD', k, true, inh(P('mot.w.spindle')))),
      // The touch that opens the next phase also ends the reach (through inhibitory interneurons).
      fixed('TCH>TI', 'TCH', 'TI', false, exc(P('mot.w.touch'))),
      ...['DIP', 'EREACH'].map((k) => fixed(`TI>${k}`, 'TI', k, true, inh(P('mot.w.touchEnd')))),
    ];
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'motor-wiring')), {
      excTauMs: excTau,
      inhTauMs: inhTau,
      traceTauMs: P('nx.traceTauMs'),
      plasticEveryMs: 10,
    });
    const own = new Rng(deriveSeed(seed, 'motor-wiring-eat'));
    for (const k of [...EG, 'HELD', 'ING', 'PHX']) {
      const r = this.net.range(k);
      for (let i = 0; i < r.n; i++) this.net.bias[r.start + i] = own.uniform(-spread, spread);
    }
    const ownWipe = new Rng(deriveSeed(seed, 'motor-wiring-wipe'));
    for (const k of WG) {
      const r = this.net.range(k);
      for (let i = 0; i < r.n; i++) this.net.bias[r.start + i] = ownWipe.uniform(-spread, spread);
    }
    const ownSpindle = new Rng(deriveSeed(seed, 'motor-wiring-spindle'));
    for (const k of ['SPU', 'SPD', 'TI']) {
      const r = this.net.range(k);
      for (let i = 0; i < r.n; i++) this.net.bias[r.start + i] = ownSpindle.uniform(-spread, spread);
    }
    for (const p of pops) {
      this.slot[p.key] = this.net.popSlot(p.key);
      this.ranges[p.key] = this.net.range(p.key);
      this.act[p.key] = 0;
    }
    this.dormantKeys = pops.map((p) => p.key);
    let syn = 0;
    for (const s of projs) syn += this.net.synapses(s.key);
    this.synapseCount = syn;
    const muscleTau = P('mot.muscleTauMs');
    this.dMuscle = Math.exp(-1 / muscleTau);
    this.perSpike = (1 - this.dMuscle) / (N * fullPerMs);
    this.dNeck = 1 - Math.exp(-1 / P('mot.neckTauMs'));
    this.dMass = 1 - Math.exp(-1 / P('mot.neckMassMs'));
    this.dAct = 1 - Math.exp(-1 / P('mot.activationMs'));
    this.endDecel = 1 / (P('mot.neckMassMs') * P('mot.neckTauMs'));
    this.endJerk = this.endDecel / P('mot.neckMassMs');
    this.spindleFull = P('mot.spindleFull');
    this.contactAt = P('mot.contactReach');
    this.lapFill = P('mot.lapFill');
    this.drainPerMs = P('mot.drainPerS') / 1000;
    this.leadMin = P('mot.leadMin');
    this.neckMs = P('mot.neckTauMs');
    this.stallGap = P('mot.stallGap');
    this.dSlow = 1 - Math.exp(-1 / this.neckMs);
    this.impactGain = P('mot.impactGain') * 1000;
    this.cmdCurrent = P('mot.cmdCurrent');
    this.senseCurrent = P('mot.senseCurrent');
    this.pitchMax = POSE_RANGES.headPitch[1];
    this.yawMax = POSE_RANGES.headYaw[1] * P('mot.wipeYawShare');
    this.residuePerMorsel = P('mot.residuePerMorsel');
    this.residueCurrent = P('mot.residueCurrent');
    this.wipePerTurn = P('mot.wipePerTurn');
    this.graspFill = P('mot.graspFill');
    this.workPerS = P('mot.workPerS');
    this.dIngest = Math.exp(-1 / (P('mot.ingestTauS') * 1000));
    this.pushPerMs = P('mot.swallowPerS') / 1000;
    this.dTurn = 1 / P('mot.morselTurnTauMs');
    this.turnStep = P('mot.morselTurnSd') * Math.sqrt(2 * this.dTurn);
    this.dGut = 1 / P('mot.gutWaveTauMs');
    this.gutStep = P('mot.gutWaveSd') * Math.sqrt(2 * this.dGut);
    this.quickMin = P('mot.quickMinSamples');
    this.quickWindow = P('mot.quickWindow');
    let rngState: number[] | null = null;
    if (saved && Array.isArray(saved.rng) && this.net.importWeights(saved.weights)) {
      rngState = saved.rng;
      this.sips = typeof saved.sips === 'number' ? saved.sips : 0;
      this.stalls = typeof saved.stalls === 'number' ? saved.stalls : 0;
      for (const [k, v] of Object.entries(saved.means ?? {})) {
        if (Array.isArray(v) && v.length === 2 && v.every((x) => typeof x === 'number' && Number.isFinite(x) && x >= 0)) this.means[k] = [v[0] as number, v[1] as number];
      }
    }
    this.rng = rngState ? new Rng(rngState) : new Rng(deriveSeed(seed, 'motor'));
    this.sleep();
    if (rngState && typeof saved?.residue === 'number' && Number.isFinite(saved.residue)) this.residue = clamp01(saved.residue);
    if (rngState && saved?.live) this.resume(saved.live);
  }

  /** Begins carrying out an action from its first phase (the body at rest: head up, beak shut). */
  start(program: MotorProgram = 'drink'): void {
    if (this.running && this.prog === program) return;
    this.running = true;
    this.prog = program;
    this.cmdOn = true;
    this.lost = false;
    this.wake();
    // Each action starts from cells at rest: nothing of the last one is left in them (not even
    // which synapses were active together, nor where the learning clock stood).
    this.net.resetFast();
    this.net.clearEligibility();
    this.net.t = 0;
    for (const k of this.dormantKeys) this.act[k] = 0;
    this.reachK = 0;
    this.reachY = 0;
    this.reachF = 0;
    this.beak = 0;
    this.pitch = 0;
    this.pitchY = 0;
    this.mouth = 0;
    this.drained = 0;
    this.touching = false;
    this.leader = -1;
    this.impact = 0;
    this.carryMs = 0;
    this.stillMs = 0;
    this.reachSlow = 0;
    this.reachV = 0;
    this.reachA = 0;
    this.err = 0;
    this.approaching = false;
    this.pendingPhase = false;
    this.swallowed = 0;
    this.held = 0;
    this.work = 0;
    this.taken = false;
    this.cycleMs = 0;
    this.stage = 0;
    this.stageMs = 0;
    this.workInit = 0;
    this.ingest = 0;
    this.turn = 0;
    this.gut = 0;
    this.yaw = 0;
    this.yawY = 0;
    this.yawF = 0;
    this.wipeMs = 0;
    this.wiped = false;
    this.afterPause = false;
  }

  /** The pull of the muscles behind the reach (what the neck is drawn towards; §170). */
  reachPull(): number {
    return this.reachY;
  }

  /**
   * A reach started while the neck is still out from the last one: it starts from where the neck
   * is and from the pull it still has, not from rest (§170: the body cannot be put back at once).
   */
  seedReach(k: number, pull: number): void {
    this.reachK = k < 0 ? 0 : k > 1 ? 1 : k;
    this.reachY = pull;
    this.reachF = pull;
  }

  /**
   * An action started while the head is not level (24 Dec 2026): its pitch starts from where the head
   * is, the pull of its muscles standing where the head stands, and goes on through the neck's mass,
   * as the reach does (`seedReach`; §170: the body cannot be put back at once). Before, the pitch
   * started at 0 whatever the head was doing: from a raised head it fell in one step (vision note §18.44a).
   */
  seedPitch(p: number): void {
    this.pitch = p;
    this.pitchY = p;
  }

  /** The action it carries out now. */
  program(): MotorProgram {
    return this.prog;
  }

  /**
   * The morsel just taken needs this much working: the food's handling time, in seconds of the
   * beak's ordinary work on it.
   */
  setMorsel(handlingS: number): void {
    this.work = Math.max(0, handlingS) * this.workPerS;
    this.workInit = this.work;
  }

  /** What it has measured of itself (mean, samples) under `<program>:<measure>`. */
  measured(key: string): [number, number] | null {
    const m = this.means[key];
    return m ? [m[0], m[1]] : null;
  }

  /** True once when the beak has closed on a morsel (the bowl then loses it). */
  takeGrasp(): boolean {
    if (!this.running || this.prog !== 'eat' || this.held < 1 || this.taken) return false;
    this.taken = true;
    return true;
  }

  /** Ends the action: the cells fall quiet and the circuit sleeps. */
  stop(): void {
    if (!this.running) return;
    this.running = false;
    this.sleep();
  }

  isRunning(): boolean {
    return this.running;
  }

  /** The command stays on while the decision circuit's channel holds. */
  command(on: boolean): void {
    this.cmdOn = on;
  }

  /**
   * The rubbing of the beak begun with the circuit just woken (the body turned round to the wood first, 24 Dec 2026):
   * as at the end of a meal where the bird stands, the command to eat falls silent now, and the level its cells had
   * fades with the muscles' time. Without that level the first gap between the cells' volleys, 10 ms after they
   * began, ended the rubbing before a stroke was made (§307).
   */
  commandEnds(): void {
    this.cmdOn = false;
    this.act.CMD = 1;
  }

  /**
   * Lives through up to `maxS` seconds. Returns the time lived, which is shorter when a phase
   * changed or a sip was swallowed (read with `phase` and `takeSwallow`).
   */
  run(maxS: number, world: MotorWorld, coarse = false): number {
    if (!this.running || maxS <= 0) return maxS;
    // Away from the cup there is nothing for the movement to go to: the behaviour is told at once.
    // A morsel already in the beak (or in the mouth to be swallowed) is worked on wherever the bird is.
    // With the command off (the meal is over) the circuit no longer goes for the cup.
    // (Water in the mouth needs no beak at the cup: a beak that gets to no water is lost with it, §172.)
    this.lost = !world.target && this.held === 0 && (this.mouth === 0 || this.prog === 'drink') && this.cmdOn;
    // The same with the meal over: nothing solid the beak gets to, nothing to rub it on (§170).
    if (this.prog === 'eat' && !this.cmdOn && world.wood === false && this.residue > 0) this.lost = true;
    if (this.lost) return 0;
    if (coarse && this.knows()) return this.quick(maxS, world);
    let owed = maxS * 1000 + this.carryMs;
    let lived = 0;
    while (owed >= 1) {
      this.step(world);
      owed -= 1;
      lived += 1;
      if (this.due()) break;
    }
    if (this.due()) {
      this.carryMs = 0;
      return Math.min(maxS, lived / 1000);
    }
    this.carryMs = owed;
    return maxS;
  }

  /** A phase changed or a sip was swallowed since the behaviour last looked. */
  due(): boolean {
    return this.running && (this.lost || this.pendingPhase || this.swallowed > 0 || (this.held >= 1 && !this.taken));
  }

  /** The movement has nowhere to go (no cup before the beak; with the meal over, nothing it gets to to rub it on). */
  nothingThere(): boolean {
    return this.running && this.lost;
  }

  /** The phase that runs now (null: none leads, e.g. at the very start). Clears the change flag. */
  phase(): DrinkPhase | EatPhase | null {
    this.pendingPhase = false;
    return this.phaseName();
  }

  private phaseName(): DrinkPhase | EatPhase | null {
    return this.leader < 0 ? null : (NAMES[this.prog][this.leader] as DrinkPhase | EatPhase);
  }

  /** Share of a full mouthful just swallowed (0: none); taking it clears it. */
  takeSwallow(): number {
    const s = this.swallowed;
    this.swallowed = 0;
    return s;
  }

  out(): MotorOut {
    return { reach: this.reachK, reachV: this.reachV, beakOpen: this.beak, headPitch: this.pitch, headYaw: this.yaw };
  }

  readout(): MotorReadout {
    const w = this.net.weights(LEARN);
    const w0 = this.net.wiredWeights(LEARN);
    let a = 0;
    let b = 0;
    for (let i = 0; i < w.length; i++) {
      a += w[i] as number;
      b += w0[i] as number;
    }
    return {
      cells: this.net.size,
      synapses: this.synapseCount,
      running: this.running,
      program: this.prog,
      phase: this.phaseName(),
      out: this.out(),
      held: this.held,
      work: this.work,
      mouth: this.mouth,
      reachGain: b > 0 ? a / b : 1,
      sips: this.sips,
      stalls: this.stalls,
    };
  }

  exportState(): MotorState {
    const live = this.running ? { net: this.net.exportLive(), body: this.body0(), act: this.dormantKeys.map((k) => this.act[k] as number) } : null;
    const means: Record<string, [number, number]> = {};
    for (const [k, v] of Object.entries(this.means)) means[k] = [v[0], v[1]];
    return { weights: this.net.exportWeights(), rng: this.rng.getState(), sips: this.sips, stalls: this.stalls, live, residue: this.residue, means };
  }

  /* ------------------------------ internals ------------------------------ */

  /** The body's momentary values, in a fixed order (saved with the cells). */
  private body0(): number[] {
    return [
      this.cmdOn ? 1 : 0, this.reachK, this.beak, this.pitch, this.mouth, this.drained, this.touching ? 1 : 0, this.leader,
      this.impact, this.carryMs, this.pendingPhase ? 1 : 0, this.swallowed, this.err, this.approaching ? 1 : 0, this.stillMs, this.reachSlow,
      this.prog === 'eat' ? 1 : 0, this.held, this.work, this.taken ? 1 : 0,
      this.cycleMs, this.stage, this.stageMs, this.workInit, this.ingest, this.turn, this.gut,
      this.residue, this.yaw,
      // Added 16 Dec 2026: a bird restored in a meal measured its next reach as the first of the
      // meal and its wipe afresh (simDeterminism, seed 51: `eat:toGraspMs` 2670.1 over 29 samples
      // against 2809.9 over 30 five and a half seconds after the restore).
      this.afterPause ? 1 : 0, this.wipeMs, this.wiped ? 1 : 0, this.lost ? 1 : 0,
      // Added 17 Dec 2026: the neck's first stage (its mass).
      this.reachY, this.yawY,
      // Added 18 Dec 2026: the speed of the reach (MotorOut.reachV).
      this.reachV,
      // Added 22 Dec 2026: how hard the neck is slowing the reach (§190).
      this.reachA,
      // Added 22 Dec 2026: the force of the neck's muscles (§195).
      this.reachF, this.yawF,
      // Added 24 Dec 2026: the mass stage of the head's pitch (the pitch goes through the neck's mass).
      this.pitchY,
    ];
  }

  private resume(live: NonNullable<MotorState['live']>): void {
    const body = live.body;
    // 29 values were saved before 16 Dec 2026, 33 until 17 Dec 2026, 35 since; 36, 37 and 39 from
    // 18 and 22 Dec 2026, 40 since 24 Dec 2026 (the mass stage of the pitch). (A body saved with
    // fewer cells than the circuit has now does not load: importLive fails and the circuit sleeps.)
    const ok = Array.isArray(body) && (body.length === 29 || body.length === 33 || body.length === 35 || body.length === 36 || body.length === 37 || body.length === 39 || body.length === 40) && body.every((x) => typeof x === 'number' && Number.isFinite(x)) &&
      Array.isArray(live.act) && live.act.length === this.dormantKeys.length && live.act.every((x) => typeof x === 'number' && Number.isFinite(x));
    if (!ok) return;
    this.prog = body[16] === 1 ? 'eat' : 'drink';
    this.wake();
    if (!this.net.importLive(live.net)) {
      this.sleep();
      return;
    }
    const b = body as number[];
    this.running = true;
    this.cmdOn = b[0] === 1;
    this.reachK = b[1] as number;
    this.beak = b[2] as number;
    this.pitch = b[3] as number;
    this.mouth = b[4] as number;
    this.drained = b[5] as number;
    this.touching = b[6] === 1;
    this.leader = b[7] as number;
    this.impact = b[8] as number;
    this.carryMs = b[9] as number;
    this.pendingPhase = b[10] === 1;
    this.swallowed = b[11] as number;
    this.err = b[12] as number;
    this.approaching = b[13] === 1;
    this.stillMs = b[14] as number;
    this.reachSlow = b[15] as number;
    this.held = b[17] as number;
    this.work = b[18] as number;
    this.taken = b[19] === 1;
    this.cycleMs = b[20] as number;
    this.stage = b[21] as number;
    this.stageMs = b[22] as number;
    this.workInit = b[23] as number;
    this.ingest = b[24] as number;
    this.turn = b[25] as number;
    this.gut = b[26] as number;
    this.residue = b[27] as number;
    this.yaw = b[28] as number;
    this.afterPause = b[29] === 1;
    this.wipeMs = b[30] ?? 0;
    this.wiped = b[31] === 1;
    this.lost = b[32] === 1;
    // Before 17 Dec 2026 the neck had one stage: its pull stood where the head stood.
    this.reachY = b[33] ?? this.reachK;
    this.yawY = b[34] ?? this.yaw;
    this.reachV = b[35] ?? 0;
    this.reachA = b[36] ?? 0;
    // Before 22 Dec 2026 the force stood where the pull of the mass was drawn to.
    this.reachF = b[37] ?? this.reachY;
    this.yawF = b[38] ?? this.yawY;
    // Before 24 Dec 2026 the pitch had no mass stage: its pull stood where the head stood.
    this.pitchY = b[39] ?? this.pitch;
    this.dormantKeys.forEach((k, i) => {
      this.act[k] = live.act[i] as number;
    });
  }

  /** Adds a measurement of itself to a running mean over the last `mot.quickWindow` samples. */
  private note(key: string, x: number): void {
    const m = this.means[key] ?? [0, 0];
    const n = Math.min(m[1] + 1, this.quickWindow);
    m[0] += (x - m[0]) / n;
    m[1] = Math.min(m[1] + 1, 1e9);
    this.means[key] = m;
  }

  private mean(key: string): number {
    return (this.means[key] as [number, number])[0];
  }

  /** It has measured enough of the action it carries out to go by its measurements. */
  private knows(): boolean {
    const keys = this.prog === 'drink' ? ['drink:cycleMs', 'drink:share'] : ['eat:toGraspMs', 'eat:msPerWork', 'eat:toSwallowMs', 'eat:pauseMs'];
    return keys.every((k) => (this.means[k]?.[1] ?? 0) >= this.quickMin);
  }

  /** Sets the leading phase (by its place in the program) as the cells would have. */
  private leadAt(i: number): void {
    if (i !== this.leader) {
      this.leader = i;
      this.pendingPhase = true;
    }
  }

  /**
   * Coarse time: goes by the circuit's own measurements instead of running its cells. Returns
   * early, as `run` does, when a morsel is grasped, a phase changes or something is swallowed.
   */
  private quick(maxS: number, world: MotorWorld): number {
    let left = maxS * 1000 + this.carryMs;
    this.carryMs = 0;
    let lived = 0;
    const until = (ms: number): number => Math.max(0, Math.min(left, ms));
    if (this.prog === 'drink') {
      if (this.leader < 0) this.leadAt(0);
      if (world.target && world.water) {
        const d = until(this.mean('drink:cycleMs') - this.cycleMs);
        this.cycleMs += d;
        lived += d;
        if (this.cycleMs >= this.mean('drink:cycleMs')) {
          this.swallowed = this.mean('drink:share');
          this.sips += 1;
          this.cycleMs = 0;
        }
      } else if (world.target) {
        // An empty cup: the beak dips to the bottom and the tongue laps it dry, then dips again.
        if (this.leader === 1) {
          this.leadAt(0);
          this.cycleMs = 0;
        } else {
          const d = until(this.mean('drink:cycleMs') - this.cycleMs);
          this.cycleMs += d;
          lived += d;
          if (this.cycleMs >= this.mean('drink:cycleMs')) this.leadAt(1);
        }
      } else lived = left;
    } else if (!this.cmdOn) {
      // The meal is over: the beak is wiped for as long as the circuit measured its wipes to last,
      // and left as clean as they left it (until it has measured enough of them, it is not wiped).
      const n = this.means['eat:wipeMs']?.[1] ?? 0;
      if (n >= this.quickMin && this.leader !== PAUSE_AT) {
        if (this.leader !== WIPE_AT) {
          this.leadAt(WIPE_AT);
          this.stageMs = 0;
        } else {
          const d = until(this.mean('eat:wipeMs') - this.stageMs);
          this.stageMs += d;
          lived += d;
          if (this.stageMs >= this.mean('eat:wipeMs')) {
            this.residue = Math.min(this.residue, this.mean('eat:wipeLeft'));
            this.leadAt(PAUSE_AT);
          }
        }
      } else if (this.leader !== PAUSE_AT) this.leadAt(PAUSE_AT);
      else lived = left;
    } else if (this.stage === 0) {
      this.leadAt(0);
      if (world.target) {
        const d = until(this.mean('eat:toGraspMs') - this.stageMs);
        this.stageMs += d;
        lived += d;
        if (this.stageMs >= this.mean('eat:toGraspMs')) {
          // The beak closes on the food, or on the bottom of an empty bowl.
          if (world.food === true) this.held = 1;
          this.leadAt(1);
          this.stage = 1;
          this.stageMs = 0;
        }
      } else lived = left;
    } else if (this.stage === 1) {
      if (this.work > 0) {
        this.leadAt(2);
        // Time per unit of work, averaged as time (not as speed: the mean of the speeds would make
        // the shortcut work a morsel faster than the cells do when the speed varies).
        const per = this.mean('eat:msPerWork');
        const d = until(this.work * per);
        this.work = per > 0 ? Math.max(0, this.work - d / per) : 0;
        if (this.work < EPS) this.work = 0;
        lived += d;
        if (this.work === 0) {
          this.mouth = 1;
          this.leadAt(3);
          this.stage = 2;
          this.stageMs = 0;
        }
      } else if ((this.taken && this.workInit === 0) || this.held === 0) {
        // The beak closed on nothing the bird took (or on the bottom of an empty bowl): it reaches again.
        this.held = 0;
        this.taken = false;
        this.stage = 0;
        this.leadAt(0);
      } else lived = left;
    } else if (this.stage === 3) {
      // The pause after the swallow, then the next reach.
      this.leadAt(PAUSE_AT);
      const d = until(this.mean('eat:pauseMs') - this.stageMs);
      this.stageMs += d;
      lived += d;
      this.ingest *= Math.pow(this.dIngest, d);
      if (this.stageMs >= this.mean('eat:pauseMs')) {
        this.leadAt(0);
        this.stage = 0;
        this.stageMs = 0;
      }
    } else {
      this.leadAt(3);
      const d = until(this.mean('eat:toSwallowMs') - this.stageMs);
      this.stageMs += d;
      lived += d;
      if (this.stageMs >= this.mean('eat:toSwallowMs')) {
        this.swallowed = 1;
        this.mouth = 0;
        this.residue = Math.min(1, this.residue + this.residuePerMorsel);
        // The morsel is gone, as in the fine path: the beak is empty for the next one.
        this.held = 0;
        this.taken = false;
        this.work = 0;
        this.workInit = 0;
        this.ingest = 1;
        this.stage = 3;
        this.stageMs = 0;
      }
    }
    if (lived <= 0 && !this.due()) lived = left;
    if (this.due()) return Math.min(maxS, lived / 1000);
    // Fractions of a millisecond are owed to the next step, as in `run`.
    this.carryMs = left - lived;
    return maxS;
  }

  /** Wakes the shared cells and the groups of the program it carries out; the other program's groups sleep. */
  private wake(): void {
    // The cells of the other program sleep (the held-morsel cells belong to eating).
    const other = this.prog === 'eat' ? PG : [...EG, 'HELD', 'ING', 'PHX', ...WG];
    for (const k of this.dormantKeys) this.net.setDormant(this.slot[k] as number, other.includes(k));
  }

  private sleep(): void {
    for (const k of this.dormantKeys) this.net.setDormant(this.slot[k] as number, true);
  }

  private setInput(key: string, current: number): void {
    const r = this.ranges[key] as { start: number; n: number };
    for (let i = 0; i < r.n; i++) this.net.ext[r.start + i] = current;
  }

  private step(world: MotorWorld): void {
    const net = this.net;
    // The senses read the body and the world as they are at the start of this millisecond.
    this.setInput('CMD', this.cmdOn ? this.cmdCurrent : 0);
    this.setInput('TCH', this.touching && !this.touchCut ? this.senseCurrent : 0);
    // The neck's spindles: how far the head still is from where its muscles want it (the cup or
    // the bottom stops it at the take point, so no further than that is wanted).
    const off = Math.min(1, Math.max(0, (this.act.RCH as number) - (this.act.WDR as number))) - this.reachK;
    this.setInput('SPU', this.senseCurrent * clamp01(-off / this.spindleFull));
    this.setInput('SPD', this.senseCurrent * clamp01(off / this.spindleFull));
    // Water fills the mouth by degrees; a solid bolus presses on the palate wherever it lies, whole.
    this.setInput('MTH', this.senseCurrent * (this.prog === 'eat' ? (this.mouth > 0 ? 1 : 0) : this.mouth));
    // The gullet and crop contract in slow waves; their stretch afferents fire with the waves.
    if (this.ingest > EPS) this.gut += -this.gut * this.dGut + this.gutStep * this.rng.normal(0, 1);
    this.setInput('ING', this.senseCurrent * this.ingest * Math.exp(this.gut));
    this.setInput('HELD', this.held >= 1 && this.work > 0 && !this.touchCut ? this.senseCurrent : 0);
    // What sticks to the beak's edges is felt; while the command to eat is on, the descending
    // command holds its relay back (the bird does not wipe between morsels).
    if (this.prog === 'eat') this.setInput('RES', this.cmdOn ? 0 : this.residueCurrent * this.residue);
    {
      // The spindles of the rubbing muscles (24 Dec 2026): while the head is still short of the side
      // its muscles pull it to, that side's spindles fire, and through its own interneurons hold the
      // other half-centre back, so the stroke is handed over when the head has come round, not when the
      // cells have tired. (The reciprocal inhibition of the antagonist through the spindles' interneurons
      // is general physiology, as for SPU and SPD above; in a parrot's neck not checked.) Before, the
      // half-centres took turns faster (half-periods of 0.11-0.14 s in the living bird) than the neck
      // could follow (mot.neckMassMs, mot.neckTauMs): pulled 26-37° each way, the head turned 6-9°.
      // Read in every program, so nothing is left in them from the last meal (while drinking the head does not turn: 0).
      const yawOff = Math.max(-1, Math.min(1, (this.act.SWL as number) - (this.act.SWR as number))) - this.yaw / this.yawMax;
      this.setInput('SWLI', this.senseCurrent * clamp01(yawOff / this.spindleFull));
      this.setInput('SWRI', this.senseCurrent * clamp01(-yawOff / this.spindleFull));
    }
    // The third factor of the reach synapses: a stall short of the water, or a hard touch.
    const third = this.err - this.impact;
    net.step(this.rng, third);
    this.impact *= this.dMuscle;
    this.err *= this.dMuscle;
    // Muscles and the level of each phase group follow the spikes.
    for (const k of this.dormantKeys) {
      const a = this.act[k] as number;
      this.act[k] = a * this.dMuscle + (net.now[this.slot[k] as number] as number) * this.perSpike;
    }
    this.body(world);
    this.lead();
    this.measure();
  }

  /** The circuit's measurements of itself, from what its cells just did. */
  private measure(): void {
    if (this.prog === 'drink') {
      this.cycleMs += 1;
      if (this.swallowed > 0) {
        this.note('drink:cycleMs', this.cycleMs);
        this.note('drink:share', this.swallowed);
        this.cycleMs = 0;
      }
      return;
    }
    if (!this.cmdOn) {
      // A wipe: from the command falling silent to the rubbing cells falling quiet (a meal that
      // left nothing felt on the beak counts too, as a wipe that took no time).
      if (this.wiped) return;
      this.wipeMs += 1;
      if (this.leader === PAUSE_AT) {
        this.note('eat:wipeMs', this.wipeMs);
        this.note('eat:wipeLeft', this.residue);
        this.wiped = true;
      }
      return;
    }
    this.stageMs += 1;
    if (this.stage === 0 && this.held >= 1) {
      // Only a reach out of a pause between morsels is measured: the first of a meal starts without
      // the swallowed morsel's afferents holding the command back and is quicker (the shortcut
      // would otherwise take the meal's first reaches for all of them).
      if (this.afterPause) this.note('eat:toGraspMs', this.stageMs);
      this.stage = 1;
      this.stageMs = 0;
    } else if (this.stage === 1 && this.workInit > 0 && this.work === 0) {
      this.note('eat:msPerWork', this.stageMs / this.workInit);
      this.stage = 2;
      this.stageMs = 0;
    } else if (this.stage === 2 && this.swallowed > 0) {
      this.note('eat:toSwallowMs', this.stageMs);
      this.stage = 3;
      this.stageMs = 0;
    } else if (this.stage === 3 && this.leader === 0) {
      this.note('eat:pauseMs', this.stageMs);
      this.afterPause = true;
      this.stage = 0;
      this.stageMs = 0;
    }
  }

  /**
   * The step towards the end of the reach (per ms) at most as large as `free` (what the pull would
   * take), from `k`: the largest one after which the head can still come to rest at the end with
   * the slowing it can build up (`endDecel`, `endJerk`), and no smaller than the slowing can grow
   * to in one step.
   */
  private endStep(k: number, free: number): number {
    const v0 = this.reachV / 1000;
    // The slowing the neck is putting on (the speeding up of the pull is not the brake's: it falls
    // away by itself as the head comes up to the pull, the brake only adds to it).
    const a0 = Math.min(0, this.reachA);
    const fits = (v: number): boolean => stopWay(v, Math.min(0, v - v0), this.endDecel, this.endJerk) <= 1 - (k + v);
    if (fits(free)) return free;
    // The slowing grows by no more than `endJerk` in a step.
    const least = Math.min(free, Math.max(0, v0 + a0 - this.endJerk));
    if (!fits(least)) return least;
    let lo = least;
    let hi = free;
    for (let i = 0; i < 40; i++) {
      const m = (lo + hi) / 2;
      if (fits(m)) lo = m;
      else hi = m;
    }
    return lo;
  }

  private body(world: MotorWorld): void {
    const act = this.act;
    // The muscles can push further than the take point; the cup stops the beak there (the bottom is solid).
    const want = Math.max(0, (act.RCH as number) - (act.WDR as number));
    const before = this.reachK;
    // The head has mass (17 Dec 2026): the muscles' pull builds up first and the head follows it,
    // so it sets off at no speed and gathers speed, rather than jumping off at full speed.
    // Without a cup before it the beak has no way to go: it reaches into nothing.
    this.reachF += (want - this.reachF) * this.dAct;
    this.reachY += (this.reachF - this.reachY) * this.dMass;
    let next = before + (this.reachY - before) * this.dNeck;
    // The whole of the posture (the beak at the point) is as far as the neck goes. It slows into
    // that end no harder than the pull of the neck speeds it up from rest (the two lags: at most
    // 1/(mass lag · neck lag) per ms²), instead of running into it at full speed (§172: stopped
    // within one millisecond, E6 6.95). And the slowing itself builds up and dies away through the
    // head's mass (§190): it comes on no faster than `endJerk`, and it has died away when the head
    // gets to the end, so the head arrives there without speed and without a jolt (with the
    // slowing put on and off at once it arrived with the whole of it: E6 6.03 at k = 1).
    if (next - before > 0) next = before + this.endStep(before, next - before);
    this.reachK = clamp01(next);
    // With nothing driving it the neck comes to rest: the last vanishing remainder is no reach.
    if (want === 0 && this.reachK < EPS && this.reachY < EPS && this.reachF < EPS) {
      this.reachK = 0;
      this.reachY = 0;
      this.reachF = 0;
    }
    const speed = this.reachK - before;
    this.reachA = speed - this.reachV / 1000;
    this.reachV = speed * 1000;
    const eating = this.prog === 'eat';
    // The tip touches what lies at the take point: the water, the food, or the bottom of an empty bowl.
    // (With the command off the beak goes down onto the wood to be wiped, not into the cup.)
    // Where the posture's tip meets it (§170, 18 Dec 2026), not a share of the way written down.
    const contactK = world.contactK ?? this.contactAt;
    const touching = world.target && this.cmdOn && this.reachK >= contactK;
    if (touching && !this.touching) this.impact = Math.max(0, speed) * this.impactGain;
    this.touching = touching;
    if (eating) {
      // The rubbing half-centres turn the head to one side or the other; with the beak down on
      // something solid each bit of the way rubs a share of what sticks to it off.
      // The head turns towards where the rubbing muscles pull it, with the neck's own time constant.
      const pull = Math.max(-1, Math.min(1, (act.SWL as number) - (act.SWR as number))) * this.yawMax;
      this.yawF += (pull - this.yawF) * this.dAct;
      this.yawY += (this.yawF - this.yawY) * this.dMass;
      const yaw = this.yaw + (this.yawY - this.yaw) * this.dNeck;
      if (world.wood && !this.cmdOn && this.reachK >= contactK) this.residue = Math.max(0, this.residue - (this.wipePerTurn * Math.abs(yaw - this.yaw)) / this.yawMax);
      this.yaw = yaw;
    }
    // The beak, and the water each movement of it brings into the mouth while the tip is in it.
    const beak = clamp01((act.JO as number) - (act.JC as number));
    const moved = Math.abs(beak - this.beak);
    const closing = beak < this.beak;
    this.beak = beak;
    if (!eating && touching && world.water) this.mouth = Math.min(1, this.mouth + this.lapFill * moved);
    if (eating) {
      // The beak closing on the food with the tip at it takes hold of a morsel; once held, each
      // movement of the beak works it; a worked morsel lies in the mouth as a bolus.
      if (this.held < 1 && touching && closing && world.food === true) this.held = Math.min(1, this.held + this.graspFill * moved);
      else if (this.held >= 1 && this.work > 0) {
        // The morsel turns in the beak as the tongue and the beak work it: seated, each movement of
        // the beak does its full share; turned away, less, until the tongue seats it again.
        this.turn += -this.turn * this.dTurn + this.turnStep * this.rng.normal(0, 1);
        this.work = Math.max(0, this.work - moved / (1 + Math.abs(this.turn)));
        if (this.work === 0) this.mouth = 1;
      }
    }
    // The head is raised and lowered through the neck's mass, as it reaches and turns (24 Dec 2026):
    // the pull of the raising muscles builds up with the mass (`mot.neckMassMs`) and the head follows
    // it (`mot.neckTauMs`). Before, the pitch stood at once where the cells put it.
    const raise = clamp01(act.HUP as number) * this.pitchMax;
    this.pitchY += (raise - this.pitchY) * this.dMass;
    let pitch = this.pitch + (this.pitchY - this.pitch) * this.dNeck;
    // With nothing raising it the head comes to rest level: the last vanishing remainder is no pitch
    // (as with the reach), so the water stops running once the head is down.
    // (Either way: a head that started lowered comes up to level the same way, 24 Dec 2026.)
    if (raise === 0 && Math.abs(pitch) < EPS && Math.abs(this.pitchY) < EPS) {
      pitch = 0;
      this.pitchY = 0;
    }
    this.pitch = pitch;
    // With the head raised the water runs down by its weight; what has run down is swallowed
    // once it stops running (the mouth is empty or the head came down).
    // A solid bolus is not poured: the tongue and throat push it down as they contract.
    const flow = eating
      ? (this.mouth > 0 ? Math.min(this.mouth, this.pushPerMs * clamp01(act.PHX as number)) : 0)
      : !touching && this.mouth > 0 && pitch > 0 ? Math.min(this.mouth, this.drainPerMs * Math.sin(pitch)) : 0;
    if (flow > 0) {
      // A bolus pushed down stirs the afferents of the gullet and crop as hard as it is pushed;
      // they fade once it is down.
      if (eating) this.ingest = Math.max(this.ingest, flow / this.pushPerMs);
      this.mouth -= flow;
      this.drained += flow;
      if (this.mouth < EPS) this.mouth = 0;
    }
    // A bolus goes down whole: what of it has run down waits in the throat until the mouth is empty.
    if ((flow === 0 || this.mouth === 0) && this.drained > 0 && (!eating || this.mouth === 0)) {
      this.swallowed = this.drained;
      this.drained = 0;
      this.sips += 1;
      if (eating) {
        // The morsel is gone: the beak is empty for the next one, a little of it left on its edges.
        this.residue = Math.min(1, this.residue + this.residuePerMorsel);
        this.held = 0;
        this.taken = false;
        this.work = 0;
      }
    }
    this.ingest *= this.dIngest;
    // The error cells fire when the tip, dipping, stops or turns back short of the water: its way in
    // ended without a touch, or it has stood still short of the water for a time constant of the neck.
    this.reachSlow += (this.reachK - this.reachSlow) * this.dSlow;
    const rising = this.reachK - this.reachSlow > this.stallGap;
    if (!eating && this.leader === 0 && world.target && !touching) {
      this.stillMs = rising ? 0 : this.stillMs + 1;
      if ((this.approaching && !rising) || this.stillMs === this.neckMs) {
        this.err = 1;
        this.stalls += 1;
      }
    } else {
      this.stillMs = 0;
    }
    this.approaching = rising && !touching;
  }

  private lead(): void {
    let best = -1;
    let bestA = this.leadMin;
    const groups = GROUPS[this.prog];
    for (let i = 0; i < groups.length; i++) {
      const a = this.act[groups[i] as string] as number;
      if (a > bestA + EPS) {
        best = i;
        bestA = a;
      }
    }
    // Rubbing the beak leads when one of its half-centres is the most active group.
    if (this.prog === 'eat') {
      const a = Math.max(this.act.SWL as number, this.act.SWR as number);
      if (a > bestA + EPS) {
        best = WIPE_AT;
        bestA = a;
      }
    }
    // A phase is handed over only when another group clearly leads: the one running keeps it on a tie.
    if (best >= 0 && best !== this.leader) {
      this.leader = best;
      this.pendingPhase = true;
    } else if (best < 0 && this.prog === 'eat' && this.leader >= 0 && this.leader !== PAUSE_AT && (this.act.CMD as number) < this.leadMin && this.held === 0 && this.mouth === 0) {
      // The beak is empty, the command has fallen silent and no phase runs: the bird pauses between
      // morsels. (With a morsel in the beak the phase running keeps it while the cells waver.)
      this.leader = PAUSE_AT;
      this.pendingPhase = true;
    }
  }
}
