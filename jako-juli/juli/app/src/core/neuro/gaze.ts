/**
 * The bird's neural brain, fourth part: where the head looks.
 *
 * As in the other circuits, what is written here is anatomy. Where the head turns at a given
 * moment is decided by the cells.
 *
 *   NDIR  one small group of cells per direction round the eye, in the bird's own frame: the
 *         directions of the near view (neuro/near.ts), turned with the body. A group fires with
 *         two traces of what moved in its direction: the trace that recent movement has left in
 *         the tectum of the surroundings (TN), which only sees what passes close to the eye, and
 *         the trace of the change of light in that direction of the near view, which also
 *         carries a pointer moving one to four body lengths away ("far motion" below)
 *   CAM   two small groups, one for the side of the room the bird faces and one for the side
 *         behind it, firing with the trace of the camera's gaze cells (GZL/GZR)
 *   LOOK  the motor map: one group per head posture, 7 yaw columns by 3 pitch rows. Its cells
 *         are always active (their resting current is above threshold), each somewhere in its
 *         cycle when the map is looked in on. A group excites itself; all of them drive the
 *         inhibitory cells LI, which hold all of them back, so the postures race. The group that
 *         is first to have fired a set number of spikes, alone in the lead, wins; where the head
 *         turns is read from the map's activity round it ("the head's target" below). If none
 *         gets there within the episode the head stays where it is
 *   LI    the shared inhibitory cells of the map
 *
 * With two cells a group and a bound of two spikes (`gaze.boundSpikes`), most looks are decided
 * in the map's first volley, before any LI cell has fired: the winner is the group whose two
 * cells have both fired first. That is set by where each cell was in its cycle, its resting
 * current, the slow background and the adaptation, with each cell's partner pulled forward by
 * the group's self-excitation. The competition through LI decides only the rest. (Measured on
 * 10 Dec 2026 with nothing seen, 6000 looks: LI had fired before the decision in 26% of the
 * decided looks; run without LI, the circuit chose the same posture in 87% of the looks, and
 * without the self-excitation in 74%.)
 *
 * The head's target. The race picks a posture group, and the head is not sent to that group's
 * grid point but to where the map's population round it points at the moment of the decision,
 * as a motor map is read out (a population vector): the yaw from the winner's row (the winner
 * and its neighbours k - 1 and k + 1), the pitch from the winner's column (the rows below and
 * above it), each group weighted by its spikes in the episode plus how far its cells are, on
 * average, on their way to threshold (clip(v, 0, 1); reset 0, threshold 1; read in steps of
 * 1 / `gaze.readLevels`). A spike weighs more than any state below threshold and the winner leads
 * alone, so no other group of the cross weighs as much as the winner: the target lies less than
 * half a step from the winner's grid point (at the map's edge it can only be pulled inwards). A
 * 3 x 3 neighbourhood was not taken: a column of three strong neighbours could pull the target
 * three quarters of a step, nearer to a group that lost the race than to the winner. No dice: the
 * target follows from the state of the cells.
 *
 * Wired at hatching, and fixed (nothing here learns): each NDIR group excites the postures whose
 * head faces its direction on the screen, sharply tuned; each CAM group excites the postures
 * that look into the room on its side, i.e. turned towards the viewer on that side. Postures
 * below and above the horizon, and the two outermost turns of the neck, are a little less
 * excitable than level looks: an innate gradient of the map, not a rule about where to look.
 * (Analogues, general knowledge without a source in this project: NDIR the superficial and
 * intermediate layers of the optic tectum, LOOK its deep orienting map, LI the competition
 * across the map through the isthmic nuclei.)
 *
 * The map is bird-centred. Column k > 0 is turned towards the viewer: the map is wired for the
 * body of a perched bird, turned `gaze.bodyTurnRad` from profile towards the viewer (the same
 * number the drawing uses, core/world/bodyTurn.ts), so the head of posture (k, pitch p) faces
 * along the floor-plan angle a = bodyTurn + k * yawStep (0 ahead in profile, pi/2 at the viewer),
 * and its forward axis (in the drawing the x axis of the head bone, pitched by p) is seen on the
 * screen along (cos a cos p, -sin p) (y down). NDIR is wired for that axis. The motor side
 * (`gazeHead`) executes a look against the body turn of the mode the bird is in: on the ground,
 * in flight or climbing the body is drawn turned less, and the head is turned that much further,
 * so the drawn head faces the floor-plan angle the map chose in every mode, within the neck's
 * limits (core/world/pose.ts). Known approximations, measured on the drawn bird
 * (tests/unit/gazeRig.test.ts) and not rewired:
 *  - the tip of the drawn, hooked beak (renderer/rig/skeleton.ts, DIM.beakTip) lies 21° below
 *    the head's forward axis at every posture. On the screen the drawn beak therefore points
 *    about 20-60° from the direction the posture is wired for (most where the head faces
 *    nearly towards or away from the viewer, so that little of its direction shows on the
 *    screen): a movement level with the eye ahead of the bird excites the level look whose
 *    drawn beak points about 18° below it;
 *  - a perched bird busy at a bowl on the end of its perch is drawn turned to the bowl (0.12 rad).
 *    The motor side turns the head against the perched turn: at the moment of a look it cannot
 *    know whether the phase that holds the look keeps the body at the bowl (eat's pause between
 *    two bites does, its search look does not). In that pause the drawn head faces 0.53 rad (30°)
 *    further from the viewer than the floor-plan angle the map chose.
 *
 * Far motion. The retina of the surroundings (RN, circuit.ts), which feeds the near tectum, does
 * not fire for a pointer moving two or more body lengths from the eye (measured 11 Dec 2026,
 * out/scratch/gaze/rnProbe.ts: a pointer passing at 2 and 4 L, 300 and 900 DIP/s, in front of and
 * behind the bird, 0 RN spikes; at 1 L 25-55 a pass, at 0.5 L 41-102): its contrast threshold is
 * that of the startle path, and a tap of it cannot carry what it does not fire for. So this
 * circuit transduces the near view itself (optics, `see`): the change of light in every direction
 * since the view handed over before, seen from the same place, is summed into the far trace,
 * which fades like the TN trace and is dropped when the eye moves. Only a change counts: a
 * pointer that stands still leaves nothing, and a view seen from another place is not compared
 * with the last one (the bird's own movement is no news, as with the near retina's efference
 * copy). The far trace drives NDIR (anatomy: a second input onto the same cells) above its own
 * threshold, growing with the logarithm of the trace up to its full level, with its own weight
 * (`gaze.far.*`); in each direction the stronger of the two inputs sets the cells' level. It
 * reaches neither the main circuit nor the escape (`nearNow` is the TN trace only). Its values
 * were chosen by measurement (out/scratch/gaze/nearLook.ts, out/round2-gaze-changes.md).
 *
 * Time: like the decision and place circuits this one is not simulated continuously. Each time
 * the body asks where to look it lives through one short episode (at most `gaze.episodeMs`; it
 * ends the moment a posture wins). What carries over between two looks is slow and advances
 * analytically from the time of the last look: the wandering background input of each posture
 * (why a bird with nothing to look at does not always look the same way), the adaptation of the
 * postures it has just looked from (it does not at once look back where it has just looked),
 * and the traces of what it has seen, which are fed once per stretch of listening (`see`) and
 * fade with `gaze.traceTauS`. There is no noise per millisecond: everything an episode draws
 * from its own stream (`deriveSeed(seed, 'gaze')`, saved) is drawn before it starts. Until the
 * first cell of an episode fires, nothing but constant inputs reaches any cell; that quiet start
 * is lived in one go along the cells' membrane curves (`quietSteps`), the rest step by step.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import type { BirdMode } from '../types';
import { POSE_RANGES } from '../world/pose';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

/** Directions round the eye: those of the near view (`near.dirs`, screen axes, slice 0 at +x, y down). */
const DIRS = P('near.dirs');
const SLICE = (2 * Math.PI) / DIRS;
const YAW_STEPS = P('gaze.yawSteps');
const YAW_STEP = P('gaze.yawStep');
const TILT = P('gaze.tiltRad');
const P_SENSE_TAU = P('dec.senseTauMs');
const P_REF = P('nx.refMs');
const P_EXC_TAU = P('nx.excTauMs');
const PITCH_LOWEST = P('gaze.pitchLowest');
const PITCH_STEP = P('gaze.pitchStep');
const BODY_TURN = P('gaze.bodyTurnRad');
/**
 * The body turn of each mode (core/world/bodyTurn.ts, as the drawing turns the body), against
 * which the motor side turns the head. The map itself is wired for the perched one.
 */
const MODE_TURN: Readonly<Record<BirdMode, number>> = {
  perched: BODY_TURN,
  ground: P('gaze.bodyTurn.ground'),
  flying: P('gaze.bodyTurn.flying'),
  climbing: P('gaze.bodyTurn.climbing'),
};
/** The neck's limits, as the pose channels keep them. */
const YAW_LIMIT = POSE_RANGES.headYaw;
const PITCH_LIMIT = POSE_RANGES.headPitch;
/** Steps in which the head's target reads how far a group's cells are on their way to threshold. */
const READ_LEVELS = P('gaze.readLevels');
/** Yaw columns (k = -yawSteps .. yawSteps) and pitch rows of the map. */
export const GAZE_COLUMNS = 2 * YAW_STEPS + 1;
export const GAZE_ROWS = P('gaze.pitchRows');
export const GAZE_POSTURES = GAZE_COLUMNS * GAZE_ROWS;
/** The row of level looks: the middle one. */
const LEVEL_ROW = Math.floor(GAZE_ROWS / 2);
const N_LOOK = P('gaze.cells');
const N_NEAR = P('gaze.nearCells');
const N_CAM = P('gaze.camCells');
const N_LI = P('gaze.inhCells');
const SENSE_MAX = P('dec.senseMaxCurrent');
/** Where the cells of an input group start an episode: spread over this share of the way to threshold (`nx.startRamp`). */
const START_RAMP = P('nx.startRamp');
const SENSE_SPREAD = P('dec.senseSpread');
/** The camera groups: the side of the room the bird faces, and the side behind it. */
const FRONT = 0;
const BACK = 1;

/**
 * The registered values that shape the race and its inputs. The circuit reads them from the
 * registry; a measurement may hand it other values to see how the bird would differ.
 */
export interface GazeTuning {
  restCurrent: number;
  horizonFall: number;
  edgeFall: number;
  noise: number;
  noiseTauS: number;
  start: number;
  episodeMs: number;
  boundSpikes: number;
  wSelf: number;
  wToInh: number;
  wFromInh: number;
  adaptMax: number;
  adaptVisit: number;
  adaptTauS: number;
  /** Lead of the group that holds the head, and how fast its adaptation builds up while it does. */
  holdGain: number;
  holdTauS: number;
  nearW: number;
  nearKappa: number;
  nearPrune: number;
  nearFull: number;
  camW: number;
  camFull: number;
  senseAt: number;
  traceTauS: number;
  eyeMovedLen: number;
  farW: number;
  farFull: number;
  farAt: number;
}

export function gazeTuning(): GazeTuning {
  return {
    restCurrent: P('gaze.restCurrent'),
    horizonFall: P('gaze.horizonFall'),
    edgeFall: P('gaze.edgeFall'),
    noise: P('gaze.noise'),
    noiseTauS: P('gaze.noiseTauS'),
    start: P('gaze.start'),
    episodeMs: P('gaze.episodeMs'),
    boundSpikes: P('gaze.boundSpikes'),
    wSelf: P('gaze.w.self'),
    wToInh: P('gaze.w.toInh'),
    wFromInh: P('gaze.w.fromInh'),
    adaptMax: P('gaze.adaptMax'),
    adaptVisit: P('gaze.adaptVisit'),
    adaptTauS: P('gaze.adaptTauS'),
    holdGain: P('gaze.holdGain'),
    holdTauS: P('gaze.holdTauS'),
    nearW: P('gaze.near.w'),
    nearKappa: P('gaze.near.kappa'),
    nearPrune: P('gaze.near.prune'),
    nearFull: P('gaze.near.full'),
    camW: P('gaze.cam.w'),
    camFull: P('gaze.cam.full'),
    senseAt: P('gaze.senseAt'),
    traceTauS: P('gaze.traceTauS'),
    eyeMovedLen: P('gaze.eyeMovedLen'),
    farW: P('gaze.far.w'),
    farFull: P('gaze.far.full'),
    farAt: P('gaze.far.at'),
  };
}

/** One head posture of the map: its grid point, as the map is wired for a perched bird. */
export interface GazePosture {
  /** Index of the posture group: row * columns + (k + yawSteps). */
  g: number;
  /** Yaw column, -yawSteps .. yawSteps; > 0 turned towards the viewer. */
  k: number;
  /** Pitch row, 0 (down) .. rows - 1 (up). */
  row: number;
  /** Bird-local head yaw that faces the grid point on a perched body (+ = the bird's own left), rad. */
  headYaw: number;
  /** Head pitch (+ = up), rad. */
  headPitch: number;
  /** Floor-plan angle of the beak in the bird's own frame: 0 ahead in profile, pi/2 at the viewer. */
  alpha: number;
  /** Side of the screen the beak points to: 1 right, -1 left. */
  side: 1 | -1;
}

/** The side of the screen a head facing the floor-plan angle `alpha` (bird frame) points to: ahead of the bird for cos(alpha) >= 0. */
export function gazeSide(alpha: number, facing: 1 | -1): 1 | -1 {
  return Math.cos(alpha) >= 0 ? facing : facing === 1 ? -1 : 1;
}

/**
 * Posture `g` for a bird facing `facing`. Turning towards the viewer is -yaw for a bird facing
 * right and +yaw for one facing left (the drawn beak turns by +headYaw on the floor plan, and
 * the camera is in front of the screen), hence headYaw = -facing * k * yawStep on a perched body.
 * Only a posture group of the map has a posture: anything else (the -1 of a look that did not
 * come about included) throws, rather than turning the head somewhere no posture is.
 */
export function gazePosture(g: number, facing: 1 | -1): GazePosture {
  if (!Number.isInteger(g) || g < 0 || g >= GAZE_POSTURES) throw new RangeError(`gazePosture: ${g} is no posture group (0..${GAZE_POSTURES - 1}; -1 means no look came about)`);
  const row = Math.floor(g / GAZE_COLUMNS);
  const k = (g % GAZE_COLUMNS) - YAW_STEPS;
  const alpha = BODY_TURN + k * YAW_STEP;
  return {
    g,
    k,
    row,
    // `+ 0` turns the -0 of the forward column into 0.
    headYaw: -facing * k * YAW_STEP + 0,
    headPitch: PITCH_LOWEST + row * PITCH_STEP,
    alpha,
    side: gazeSide(alpha, facing),
  };
}

/**
 * Where a look sends the head: the population readout of the motor map at the moment the race
 * was decided (bird frame, as `GazePosture`), and the posture group that won the race.
 */
export interface GazeAim {
  g: number;
  /** Floor-plan angle the head faces in the bird's own frame: 0 ahead in profile, pi/2 at the viewer, rad. */
  alpha: number;
  /** Head pitch (+ = up), rad. */
  pitch: number;
  /** Side of the screen the head faces: 1 right, -1 left (`gazeSide`). */
  side: 1 | -1;
}

/**
 * Motor execution of a look: the head turned so that it faces the floor-plan angle `alpha` (bird
 * frame) on a body turned as the drawing turns it in `mode` (core/world/bodyTurn.ts), and pitched
 * by `pitch`, within the neck's limits (core/world/pose.ts). Geometry and limits, no choice.
 * An angle that is not a number sends the head nowhere: it is held level, ahead (0, 0).
 */
export function gazeHead(alpha: number, pitch: number, facing: 1 | -1, mode: BirdMode): { headYaw: number; headPitch: number } {
  if (!finite(alpha) || !finite(pitch)) return { headYaw: 0, headPitch: 0 };
  const turn = MODE_TURN[mode] ?? MODE_TURN.climbing;
  // `+ 0` turns a -0 into 0.
  const yaw = -facing * (alpha - turn) + 0;
  return { headYaw: Math.min(YAW_LIMIT[1], Math.max(YAW_LIMIT[0], yaw)), headPitch: Math.min(PITCH_LIMIT[1], Math.max(PITCH_LIMIT[0], pitch)) };
}

/**
 * A look as the panel and the log show it (a reading; nothing steers by it): the side of the
 * screen the beak turned to (`side`, as the readout keeps it), how far the head is turned from
 * looking ahead in profile towards the viewer (0° ahead in profile, 90° at the viewer, 180° back
 * in profile; a turn the other way is into the screen), and its pitch: where the map's population
 * sent the head (`aim`), or, without it, the winning posture's grid point. '' for no look (-1).
 */
export function gazeLabelTr(g: number, side: number, aim: { alpha: number; pitch: number } | null = null): string {
  if (!Number.isInteger(g) || g < 0 || g >= GAZE_POSTURES) return '';
  const p = gazePosture(g, 1);
  const read = aim !== null && finite(aim.alpha) && finite(aim.pitch);
  const deg = (rad: number): number => Math.round((rad * 180) / Math.PI) + 0;
  const where = side === 1 ? 'sağa' : side === -1 ? 'sola' : 'ekrana';
  const turn = deg(read ? aim.alpha : p.alpha);
  const pitch = deg(read ? aim.pitch : p.headPitch);
  return `${where}, ${turn >= 0 ? `izleyiciye ${turn}°` : `ekranın içine ${-turn}°`}, ${pitch >= 0 ? `${pitch}° yukarı` : `${-pitch}° aşağı`}`;
}

/** Where the eye is: the room and the point (room DIP, see near.ts `nearEye`). */
export interface GazeEye {
  room: string;
  x: number;
  y: number;
}

export interface GazeState {
  /** Sim time of the last look (null: none yet). */
  lastMs: number | null;
  rng: number[];
  /** Slow background input and adaptation of each posture group. */
  noise: number[];
  adapt: number[];
  /**
   * What the eyes have left behind, decayed to `ms`: per direction of the near view (screen
   * axes) the TN trace (`near`) and the trace of the change of light (`far`), and the camera's
   * left and right gaze cells. `eye` is where the eye was when the near and far traces were
   * started; they are dropped once the eye is elsewhere. `view` is the near view as it was last
   * handed over (the light of every direction) and where it was seen from: the next view's change
   * is taken against it (null: none yet).
   */
  trace: { ms: number | null; near: number[]; far: number[]; left: number; right: number; eye: GazeEye | null; view: { eye: GazeEye; light: number[] } | null };
  /**
   * The last look the head turned to (-1: none yet), its screen side, and how many such looks this
   * brain has made (a look only read for its side, `choose(..., false)`, is not counted). Steers nothing.
   */
  last: { posture: number; side: number; looks: number };
  /** The posture group that holds the head now (-1: none; schema 21). */
  holding: number;
  /** Where that look sent the head (the population readout; null: none yet). Part of the same record. Steers nothing. */
  aim: { alpha: number; pitch: number } | null;
}

export interface GazeReadout {
  cells: number;
  synapses: number;
  /** Posture group that won the last look the head turned to (-1: none yet), and the screen side it looked to (0: none). */
  last: number;
  side: number;
  /** Where that look sent the head (null: none yet). */
  aim: { alpha: number; pitch: number } | null;
  looks: number;
}

const clamp01 = (x: number): number => (x < 0 ? 0 : x > 1 ? 1 : x);
function finite(x: unknown): x is number {
  return typeof x === 'number' && Number.isFinite(x);
}
/** A spike count as it is handed over: anything but a positive number counts as none. */
const spikes = (x: unknown): number => (finite(x) && x > 0 ? x : 0);
/** An eye with a position (handed over by the body). */
const placed = (eye: GazeEye | null | undefined): eye is GazeEye => typeof eye === 'object' && eye !== null && typeof eye.room === 'string' && finite(eye.x) && finite(eye.y);

/** Firing rate (per ms) of a cell held at a constant current; 0 at or below threshold. */
function lifRate(current: number, tauMs: number, refMs: number): number {
  return current > 1 ? 1 / (tauMs * Math.log(current / (current - 1)) + refMs) : 0;
}

interface Group {
  start: number;
  n: number;
  slot: number;
  maxBias: number;
  /** Current per unit of trace level above `gaze.senseAt`, so that a full trace gives `dec.senseMaxCurrent`. */
  gain: number;
  /** What is left of the distance to the input after one step of the engine (net.ts: v += (current - v) / tau). */
  stay: number;
  /** ln(stay). */
  lnStay: number;
}

/**
 * How the head leans with a look (rad, + raises the bird's left eye, as in the alert pose). Motor
 * execution, no choice: a bird with an eye on either side looks up or down with the eye of the
 * side it is turned to, so the further the map points off the horizon, the more the head leans.
 */
export function gazeLean(aim: GazeAim): number {
  const off = (aim.pitch - (PITCH_LOWEST + LEVEL_ROW * PITCH_STEP)) / PITCH_STEP;
  return TILT * Math.max(-1, Math.min(1, off)) * aim.side;
}

export class GazeCircuit {
  readonly net: Net;
  private readonly tuning: GazeTuning;
  private readonly rng: Rng;
  private readonly ndir: Group;
  private readonly cam: Group;
  private readonly look: Group;
  private readonly li: Group;
  /** Resting current of each posture group: the innate excitability gradient of the map. */
  private readonly rest: number[] = new Array<number>(GAZE_POSTURES).fill(0);
  private readonly noise: number[] = new Array<number>(GAZE_POSTURES).fill(0);
  private readonly adapt: number[] = new Array<number>(GAZE_POSTURES).fill(0);
  private readonly counts: number[] = new Array<number>(GAZE_POSTURES).fill(0);
  private readonly synapseCount: number;
  private readonly nearBuf = new Float64Array(DIRS);
  private readonly farBuf = new Float64Array(DIRS);
  private readonly pushBuf = new Float64Array(GAZE_POSTURES);
  private readonly levelBuf = new Float64Array(DIRS);
  /** Current one fully firing input cell adds to a posture, per direction and per side of the room (the wiring). */
  private readonly nearCurrent = new Float64Array(DIRS * GAZE_POSTURES);
  private readonly camCurrent = new Float64Array(2 * GAZE_POSTURES);
  private lastMs = Number.NaN;
  private readonly trace: { ms: number; near: Float64Array; far: Float64Array; left: number; right: number; eye: GazeEye | null } = {
    ms: Number.NaN,
    near: new Float64Array(DIRS),
    far: new Float64Array(DIRS),
    left: 0,
    right: 0,
    eye: null,
  };
  /** The near view as last handed over, and where it was seen from (eye null: no view yet). */
  private readonly view: { eye: GazeEye | null; light: Float64Array } = { eye: null, light: new Float64Array(DIRS) };
  private lastPosture = -1;
  private holding = -1;
  private lastSide = 0;
  private lastAim: { alpha: number; pitch: number } | null = null;
  private looks = 0;
  /** The readout of the last race that was decided (momentary, not saved: the body reads it at once). */
  private aimNow: GazeAim | null = null;
  private nearAwake = false;
  private camAwake = false;
  private farAwake = false;

  constructor(seed: number, saved: GazeState | null, tuning: GazeTuning = gazeTuning()) {
    this.tuning = { ...tuning };
    const t = this.tuning;
    const ref = P('nx.refMs');
    const senseTau = P('dec.senseTauMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number, biasSpread: number): PopSpec => ({ key, n, tauMs, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread });
    const pops: PopSpec[] = [
      plain('NDIR', N_NEAR * DIRS, senseTau, SENSE_SPREAD),
      plain('CAM', N_CAM * 2, senseTau, SENSE_SPREAD),
      plain('LOOK', N_LOOK * GAZE_POSTURES, P('dec.channelTauMs'), P('dec.channelSpread')),
      plain('LI', N_LI, P('nx.fastCellTauMs'), 0),
    ];
    // A fully active input group delivers the wired current: the weight of one synapse follows from that.
    const fullRate = lifRate(SENSE_MAX, senseTau, ref);
    const perExc = (n: number): number => (1 - Math.exp(-1 / excTau)) / (n * fullRate);

    // Where each posture's head faces on the screen, in the bird's own frame (facing right): its
    // forward axis, not the tip of the drawn beak, which lies 21° below it (see the header).
    const nearW = this.nearCurrent;
    const camW = this.camCurrent;
    let strongest = 0;
    for (let g = 0; g < GAZE_POSTURES; g++) {
      const p = gazePosture(g, 1);
      const across = Math.cos(p.alpha) * Math.cos(p.headPitch);
      const up = Math.sin(p.headPitch);
      // Screen angle (y down) and length of the head's forward axis projected onto the screen.
      const phi = Math.atan2(-up, across);
      const proj = Math.hypot(across, up);
      for (let b = 0; b < DIRS; b++) {
        const w = proj * Math.pow(Math.max(0, Math.cos((b + 0.5) * SLICE - phi)), t.nearKappa);
        nearW[b * GAZE_POSTURES + g] = w;
        strongest = Math.max(strongest, w);
      }
      // The room in front of the screen is looked at by turning towards the viewer on its side
      // (2 cos sin is 1 for a look half-way between profile and the viewer).
      const towards = Math.max(0, Math.sin(p.alpha));
      camW[FRONT * GAZE_POSTURES + g] = 2 * Math.max(0, Math.cos(p.alpha)) * towards * t.camW * perExc(N_CAM);
      camW[BACK * GAZE_POSTURES + g] = 2 * Math.max(0, -Math.cos(p.alpha)) * towards * t.camW * perExc(N_CAM);
      this.rest[g] = t.restCurrent - (p.row !== LEVEL_ROW ? t.horizonFall : 0) - (Math.abs(p.k) === YAW_STEPS ? t.edgeFall : 0);
    }
    for (let s = 0; s < nearW.length; s++) {
      const w = nearW[s] as number;
      nearW[s] = w < t.nearPrune * strongest ? 0 : w * t.nearW * perExc(N_NEAR);
    }

    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const posture = (cell: number): number => Math.floor(cell / N_LOOK);
    const projs: ProjSpec[] = [
      fixed('NDIR>LOOK', 'NDIR', 'LOOK', false, (i, j) => nearW[Math.floor(i / N_NEAR) * GAZE_POSTURES + posture(j)] as number),
      fixed('CAM>LOOK', 'CAM', 'LOOK', false, (i, j) => camW[Math.floor(i / N_CAM) * GAZE_POSTURES + posture(j)] as number),
      fixed('LOOK>LOOK', 'LOOK', 'LOOK', false, (i, j) => (i !== j && posture(i) === posture(j) ? t.wSelf : 0)),
      fixed('LOOK>LI', 'LOOK', 'LI', false, () => t.wToInh),
      fixed('LI>LOOK', 'LI', 'LOOK', true, () => t.wFromInh),
    ];
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'gaze-wiring')), {
      excTauMs: excTau,
      inhTauMs: inhTau,
      traceTauMs: P('nx.traceTauMs'),
      plasticEveryMs: 0,
    });
    const net = this.net;
    // Nothing in this circuit learns: no synapse needs to know which cells fired together.
    net.tagging = false;
    const group = (key: string): Group => {
      const r = net.range(key);
      const spec = pops.find((p) => p.key === key) as PopSpec;
      let maxBias = -1;
      for (let i = 0; i < r.n; i++) maxBias = Math.max(maxBias, net.bias[r.start + i] as number);
      const stay = 1 - 1 / spec.tauMs;
      return { start: r.start, n: r.n, slot: net.popSlot(key), maxBias, gain: (SENSE_MAX - 1 + maxBias) / (1 - t.senseAt), stay, lnStay: Math.log(stay) };
    };
    this.ndir = group('NDIR');
    this.cam = group('CAM');
    this.look = group('LOOK');
    this.li = group('LI');
    let synapses = 0;
    for (const p of projs) synapses += net.synapses(p.key);
    this.synapseCount = synapses;

    let rng = new Rng(deriveSeed(seed, 'gaze'));
    if (saved && GazeCircuit.fits(saved)) {
      rng = new Rng(saved.rng);
      this.lastMs = saved.lastMs === null ? Number.NaN : saved.lastMs;
      for (let g = 0; g < GAZE_POSTURES; g++) {
        this.noise[g] = saved.noise[g] as number;
        this.adapt[g] = saved.adapt[g] as number;
      }
      const tr = saved.trace;
      this.trace.ms = tr.ms === null ? Number.NaN : tr.ms;
      for (let s = 0; s < DIRS; s++) {
        this.trace.near[s] = tr.near[s] as number;
        this.trace.far[s] = tr.far[s] as number;
      }
      this.trace.left = tr.left;
      this.trace.right = tr.right;
      this.trace.eye = tr.eye === null ? null : { room: tr.eye.room, x: tr.eye.x, y: tr.eye.y };
      if (tr.view !== null) {
        this.view.eye = { room: tr.view.eye.room, x: tr.view.eye.x, y: tr.view.eye.y };
        for (let s = 0; s < DIRS; s++) this.view.light[s] = tr.view.light[s] as number;
      }
      // The record of the last look (posture, side, count, where it sent the head): a damaged one only loses itself.
      const last = saved.last as Partial<GazeState['last']> | null | undefined;
      const aim = (saved as { aim?: unknown }).aim as Partial<NonNullable<GazeState['aim']>> | null | undefined;
      const aimFits = aim === null || (typeof aim === 'object' && aim !== undefined && finite(aim.alpha) && finite(aim.pitch));
      if (aimFits && last && Number.isInteger(last.posture) && (last.posture as number) >= -1 && (last.posture as number) < GAZE_POSTURES && (last.side === -1 || last.side === 0 || last.side === 1) && Number.isInteger(last.looks) && (last.looks as number) >= 0) {
        this.lastPosture = last.posture as number;
        this.lastSide = last.side;
        this.looks = last.looks as number;
        this.lastAim = aim === null ? null : { alpha: aim.alpha as number, pitch: aim.pitch as number };
      }
      if (Number.isInteger(saved.holding) && saved.holding >= -1 && saved.holding < GAZE_POSTURES) this.holding = saved.holding;
    }
    this.rng = rng;
  }

  /** true when a saved state has the shape this circuit keeps (anything else starts the circuit afresh). */
  private static fits(s: GazeState): boolean {
    const row = (a: unknown, n: number, min: number): boolean => Array.isArray(a) && a.length === n && a.every((x) => finite(x) && x >= min);
    if (typeof s !== 'object' || s === null) return false;
    if (!(s.lastMs === null || finite(s.lastMs))) return false;
    if (!Array.isArray(s.rng) || s.rng.length !== 4 || !s.rng.every(finite)) return false;
    if (!row(s.noise, GAZE_POSTURES, -Infinity) || !row(s.adapt, GAZE_POSTURES, 0)) return false;
    const tr = s.trace as GazeState['trace'] | null | undefined;
    if (typeof tr !== 'object' || tr === null) return false;
    if (!(tr.ms === null || finite(tr.ms))) return false;
    if (!row(tr.near, DIRS, 0) || !row(tr.far, DIRS, 0) || !finite(tr.left) || tr.left < 0 || !finite(tr.right) || tr.right < 0) return false;
    const view = tr.view as GazeState['trace']['view'] | undefined;
    if (!(view === null || (typeof view === 'object' && view !== undefined && placed(view.eye) && row(view.light, DIRS, 0)))) return false;
    const eye = tr.eye as GazeEye | null | undefined;
    return eye === null || placed(eye);
  }

  /**
   * The look goes on: the group that turned the head keeps firing and, by its own excitation, holds
   * the others back. It loses the head when its adaptation has eaten that lead, or when something
   * that moves drives another group past it. No spikes are run here: the currents of the groups are
   * compared, which is what the race between them comes down to while one of them is firing.
   */
  held(eye: GazeEye, facing: 1 | -1, simTimeMs: number, lengthDip: number): boolean {
    if (!finite(simTimeMs)) return true;
    const h = this.holding;
    this.wander(simTimeMs);
    if (h < 0) return false;
    const t = this.tuning;
    const lead = this.standing(h) + t.holdGain;
    const near = this.traceInto(this.trace.near, this.nearBuf, eye, simTimeMs, lengthDip);
    const far = this.traceInto(this.trace.far, this.farBuf, eye, simTimeMs, lengthDip);
    const push = this.pushBuf;
    push.fill(0);
    const nd = this.ndir;
    const tau = P_SENSE_TAU;
    const ref = P_REF;
    const synapse = 1 / (1 - Math.exp(-1 / P_EXC_TAU));
    for (let s = 0; s < DIRS; s++) {
      const current = this.senseCurrent(this.inputLevel(near[s] as number, far[s] as number), nd);
      if (!(current > 0)) continue;
      const b = facing === 1 ? s : (((DIRS / 2 - 1 - s) % DIRS) + DIRS) % DIRS;
      const drive = N_NEAR * lifRate(current, tau, ref) * synapse;
      for (let g = 0; g < GAZE_POSTURES; g++) (push[g] as number) += drive * (this.nearCurrent[b * GAZE_POSTURES + g] as number);
    }
    const keep = this.keep(simTimeMs);
    for (let c = 0; c < 2; c++) {
      const camLevel = (c === FRONT) === (facing === 1) ? this.trace.right : this.trace.left;
      const current = this.senseCurrent((camLevel * keep) / t.camFull, this.cam);
      if (!(current > 0)) continue;
      const drive = N_CAM * lifRate(current, tau, ref) * synapse;
      for (let g = 0; g < GAZE_POSTURES; g++) (push[g] as number) += drive * (this.camCurrent[c * GAZE_POSTURES + g] as number);
    }
    const mine = lead + (push[h] as number);
    for (let g = 0; g < GAZE_POSTURES; g++) if (g !== h && this.standing(g) + (push[g] as number) > mine) return false;
    return true;
  }

  /** The current of a posture group without what is seen. */
  private standing(g: number): number {
    return (this.rest[g] as number) - (this.adapt[g] as number) + this.tuning.noise * (this.noise[g] as number);
  }

  /** The time since the map last ran: the background input wanders, the adaptation fades, in the group that holds the head it builds up. */
  private wander(simTimeMs: number): void {
    const t = this.tuning;
    const dtS = Number.isFinite(this.lastMs) ? Math.max(0, (simTimeMs - this.lastMs) / 1000) : -1;
    this.lastMs = simTimeMs;
    const keepNoise = dtS < 0 ? 0 : Math.exp(-dtS / t.noiseTauS);
    const fresh = Math.sqrt(1 - keepNoise * keepNoise);
    const keepAdapt = dtS < 0 ? 1 : Math.exp(-dtS / t.adaptTauS);
    const keepHold = dtS < 0 ? 1 : Math.exp(-dtS / t.holdTauS);
    for (let g = 0; g < GAZE_POSTURES; g++) {
      this.noise[g] = (this.noise[g] as number) * keepNoise + fresh * this.rng.normal(0, 1);
      const a = this.adapt[g] as number;
      this.adapt[g] = g === this.holding ? t.adaptMax + (a - t.adaptMax) * keepHold : a * keepAdapt;
    }
  }

  /** The head is held for something else (the bird moves, eats, sleeps): no group holds it. */
  release(): void {
    this.holding = -1;
  }

  /** Posture `g`'s grid point (see `gazePosture`). */
  posture(g: number, facing: 1 | -1): GazePosture {
    return gazePosture(g, facing);
  }

  /** true when the eye is no longer where the near and far traces were started (another room, or further than `gaze.eyeMovedLen`). */
  private moved(eye: GazeEye, lengthDip: number): boolean {
    const at = this.trace.eye;
    if (at === null || at.room !== eye.room) return true;
    // Written so that a non-finite position or length counts as moved.
    return !(Math.hypot(eye.x - at.x, eye.y - at.y) <= this.tuning.eyeMovedLen * lengthDip);
  }

  /**
   * What one stretch of listening left behind (called once per NeuralBrain.listen call): the
   * spikes of the near view's tectum per direction (`nearCounts`, screen slices) and of the
   * camera's left and right gaze cells, the near view the eye shows at its end (`light`, the light
   * of every direction, screen slices; null: none handed over), with the eye where it is now.
   * Bookkeeping, in order:
   *  1. the bird's own movement: if the eye is no longer where the near and far traces were
   *     started (more than `gaze.eyeMovedLen` body lengths away, or in another room) they are
   *     dropped and started afresh here, because directions seen from there are not where things
   *     are from here (the camera's view of the room does not move with the bird);
   *  2. the traces fade to now with `gaze.traceTauS`;
   *  3. the new spikes are added, and the change of light since the last view (`transduce`);
   *  4. the traces are stamped with the time.
   */
  see(nearCounts: ArrayLike<number>, camLeft: number, camRight: number, eye: GazeEye, simTimeMs: number, lengthDip: number, light: ArrayLike<number> | null = null): void {
    if (!finite(simTimeMs)) return;
    const tr = this.trace;
    if (this.moved(eye, lengthDip)) {
      tr.near.fill(0);
      tr.far.fill(0);
      // An eye with no position (never handed over by the body) anchors nothing.
      tr.eye = placed(eye) ? { room: eye.room, x: eye.x, y: eye.y } : null;
    }
    if (Number.isFinite(tr.ms)) {
      const keep = Math.exp(-Math.max(0, simTimeMs - tr.ms) / (this.tuning.traceTauS * 1000));
      for (let s = 0; s < DIRS; s++) {
        tr.near[s] = (tr.near[s] as number) * keep;
        tr.far[s] = (tr.far[s] as number) * keep;
      }
      tr.left *= keep;
      tr.right *= keep;
    }
    for (let s = 0; s < DIRS; s++) tr.near[s] = (tr.near[s] as number) + spikes(nearCounts[s]);
    this.transduce(light, eye);
    tr.left += spikes(camLeft);
    tr.right += spikes(camRight);
    tr.ms = Number.isFinite(tr.ms) ? Math.max(tr.ms, simTimeMs) : simTimeMs;
  }

  /**
   * Optics, not a choice: the change of light in every direction of the near view since the view
   * handed over before (the sum of both ways, brighter and darker), added to the far trace; the new
   * view is kept to be compared with the next. Taken only between two views seen from the same
   * place: a view from elsewhere (the bird moved, however little) is no news and only replaces the
   * old one. A view with anything but numbers of light in it (not finite, or below 0: there is no
   * light darker than none) changes nothing.
   */
  private transduce(light: ArrayLike<number> | null, eye: GazeEye): void {
    if (light === null || light === undefined || !(light.length >= DIRS)) return;
    for (let s = 0; s < DIRS; s++) if (!finite(light[s]) || (light[s] as number) < 0) return;
    const view = this.view;
    const from = view.eye;
    const here = placed(eye);
    if (from !== null && here && from.room === eye.room && from.x === eye.x && from.y === eye.y) {
      const far = this.trace.far;
      for (let s = 0; s < DIRS; s++) far[s] = (far[s] as number) + Math.abs((light[s] as number) - (view.light[s] as number));
    }
    for (let s = 0; s < DIRS; s++) view.light[s] = light[s] as number;
    view.eye = here ? { room: eye.room, x: eye.x, y: eye.y } : null;
  }

  /**
   * The near trace as it is now, per direction of the near view (screen axes, as `nearCounts`
   * was handed over): faded to `simTimeMs`, and all zeros if the eye is no longer where it was
   * laid down. A reading; nothing changes. (The TN trace only: what the escape reads.)
   */
  nearNow(eye: GazeEye, simTimeMs: number, lengthDip: number): Float64Array {
    return this.traceInto(this.trace.near, new Float64Array(DIRS), eye, simTimeMs, lengthDip);
  }

  /** The far trace (the change of light) as it is now, per direction of the near view, as `nearNow`. A reading; nothing changes. */
  farNow(eye: GazeEye, simTimeMs: number, lengthDip: number): Float64Array {
    return this.traceInto(this.trace.far, new Float64Array(DIRS), eye, simTimeMs, lengthDip);
  }

  private traceInto(from: Float64Array, out: Float64Array, eye: GazeEye, simTimeMs: number, lengthDip: number): Float64Array {
    out.fill(0);
    const tr = this.trace;
    if (!Number.isFinite(tr.ms) || this.moved(eye, lengthDip)) return out;
    const keep = this.keep(simTimeMs);
    for (let s = 0; s < DIRS; s++) out[s] = (from[s] as number) * keep;
    return out;
  }

  /** How much of the traces is left at `simTimeMs`. */
  private keep(simTimeMs: number): number {
    const dt = simTimeMs - this.trace.ms;
    return Number.isFinite(dt) ? Math.exp(-Math.max(0, dt) / (this.tuning.traceTauS * 1000)) : 0;
  }

  /** Current of the cells of an input group at a trace level (0..1); 0 when none of them could fire. */
  private senseCurrent(level: number, g: Group): number {
    const current = Math.min(SENSE_MAX, 1 - g.maxBias + g.gain * (clamp01(level) - this.tuning.senseAt));
    return current + g.maxBias <= 1 ? 0 : current;
  }

  /**
   * How far the far trace drives the near-direction cells (perception: the transduction's
   * compression): nothing up to its threshold `gaze.far.at`, then growing with the logarithm of
   * the trace, `gaze.far.w` from its full level `gaze.far.full` on. A change of light half as
   * large (a pointer twice as far) takes the same step off the drive wherever it lies.
   */
  private farDrive(far: number): number {
    const t = this.tuning;
    if (!(far > t.farAt)) return 0;
    const span = Math.log(t.farFull / t.farAt);
    return span > 0 ? t.farW * clamp01(Math.log(far / t.farAt) / span) : t.farW;
  }

  /**
   * The input level of the near-direction cells of one direction, on the scale of the TN trace
   * (`gaze.senseAt` the threshold, 1 the full level): the stronger of the TN trace and the far
   * trace's drive, which counts from the threshold up (two inputs onto the same cells, each with
   * its own threshold; the weaker adds nothing). Taken as the stronger, not the sum: the far trace
   * lies all along a pointer's path, the TN trace where it came close, and a sum would let the
   * path drown the place where the pointer came close (measured: simGazeSave's near pass, the
   * look then went 128° from the TN peak).
   */
  private inputLevel(near: number, far: number): number {
    const t = this.tuning;
    const level = near / t.nearFull;
    const drive = this.farDrive(far);
    if (!(drive > 0)) return level;
    return Math.max(level, t.senseAt + drive * (1 - t.senseAt));
  }

  /**
   * One look: the postures race. Returns the posture group that came out on top (see
   * `gazePosture`), or -1: then no posture won, and the head stays where it is. Where the head is
   * sent is read from the map round the winner at the moment of the decision (`aim`).
   * `saccade` false: the body only reads which side of the screen the head would face and does
   * not turn the head to it (Brain.lookSide, for the alert pose). The race, its readout and the
   * adaptation of its winner are the same; the record of the last look (posture, side, where it
   * sent the head, the number of looks) is left with the last look the head did turn to, so the
   * panel and the log never name a look that was not drawn.
   */
  choose(eye: GazeEye, facing: 1 | -1, simTimeMs: number, lengthDip: number, saccade = true): number {
    this.aimNow = null;
    // A moment that is no moment (never handed over by the body): nothing is lived, nothing drawn.
    if (!finite(simTimeMs)) return -1;
    const t = this.tuning;
    const net = this.net;
    const ext = net.ext;
    const v = net.v;
    // The time since the last look: the background input wanders, the adaptation fades.
    this.wander(simTimeMs);

    net.resetFast();
    // The near view, in the bird's own frame: the retina turns with the body, so for a bird
    // facing left direction b is seen in the mirrored slice of the screen.
    const near = this.traceInto(this.trace.near, this.nearBuf, eye, simTimeMs, lengthDip);
    const far = this.traceInto(this.trace.far, this.farBuf, eye, simTimeMs, lengthDip);
    const level = this.levelBuf;
    const nd = this.ndir;
    // A cell's current grows with the input level in its direction, so the strongest direction
    // tells whether any of them can fire (mostly none: nothing has moved in the eye's view).
    let strongest = 0;
    let anyFar = false;
    for (let s = 0; s < DIRS; s++) {
      const l = this.inputLevel(near[s] as number, far[s] as number);
      level[s] = l;
      if (l > strongest) strongest = l;
      // The far trace took part where it, not the TN trace, set the level.
      if (!anyFar && l > (near[s] as number) / t.nearFull) anyFar = true;
    }
    const anyNear = this.senseCurrent(strongest, nd) > 0;
    if (anyNear) {
      for (let b = 0; b < DIRS; b++) {
        const s = facing === 1 ? b : (((DIRS / 2 - 1 - b) % DIRS) + DIRS) % DIRS;
        const current = this.senseCurrent(level[s] as number, nd);
        for (let i = 0; i < N_NEAR; i++) {
          ext[nd.start + b * N_NEAR + i] = current;
          // The input cells are always on; the episode only looks in on them, each somewhere in its cycle.
          v[nd.start + b * N_NEAR + i] = current > 0 ? (START_RAMP * (i + 0.5)) / N_NEAR : 0;
        }
      }
    }
    net.setDormant(nd.slot, !anyNear);
    // The camera: its right half is the room in front of a bird facing right.
    const keep = this.keep(simTimeMs);
    const cg = this.cam;
    let anyCam = false;
    for (let c = 0; c < 2; c++) {
      const camLevel = (c === FRONT) === (facing === 1) ? this.trace.right : this.trace.left;
      const current = this.senseCurrent((camLevel * keep) / t.camFull, cg);
      if (current > 0) anyCam = true;
      for (let i = 0; i < N_CAM; i++) {
        ext[cg.start + c * N_CAM + i] = current;
        v[cg.start + c * N_CAM + i] = current > 0 ? (START_RAMP * (i + 0.5)) / N_CAM : 0;
      }
    }
    net.setDormant(cg.slot, !anyCam);
    this.nearAwake = anyNear;
    this.camAwake = anyCam;
    this.farAwake = anyNear && anyFar;
    // The map: always on, each cell somewhere in its cycle.
    const lk = this.look;
    for (let g = 0; g < GAZE_POSTURES; g++) {
      const current = (this.rest[g] as number) - (this.adapt[g] as number) + t.noise * (this.noise[g] as number);
      for (let i = 0; i < N_LOOK; i++) {
        ext[lk.start + g * N_LOOK + i] = current;
        v[lk.start + g * N_LOOK + i] = t.start * this.rng.next();
      }
    }

    // The race is over the moment one group has fired the set number of spikes, alone in the lead.
    const cellCount = net.cellCount;
    const counts = this.counts;
    counts.fill(0);
    net.clearCounts();
    let winner = -1;
    for (let ms = this.quietSteps(t.episodeMs); ms < t.episodeMs && winner < 0; ms++) {
      net.step(this.rng, 0);
      if ((net.now[lk.slot] as number) === 0) continue;
      let best = -1;
      let bestCount = 0;
      let tied = false;
      for (let g = 0; g < GAZE_POSTURES; g++) {
        let c = 0;
        for (let i = 0; i < N_LOOK; i++) c += cellCount[lk.start + g * N_LOOK + i] as number;
        counts[g] = c;
        if (c > bestCount) {
          bestCount = c;
          best = g;
          tied = false;
        } else if (c === bestCount && c > 0) {
          tied = true;
        }
      }
      if (bestCount >= t.boundSpikes && !tied) winner = best;
    }
    if (saccade) this.holding = winner;
    if (winner >= 0) {
      // Read where the map points while it is as the decision left it.
      const aim = this.readAim(winner, facing);
      this.aimNow = aim;
      // The burst that won leaves its group adapted.
      this.adapt[winner] = (this.adapt[winner] as number) + t.adaptVisit * (t.adaptMax - (this.adapt[winner] as number));
      if (saccade) {
        this.lastPosture = winner;
        this.lastSide = aim.side;
        this.lastAim = { alpha: aim.alpha, pitch: aim.pitch };
        this.looks += 1;
      }
    }
    return winner;
  }

  /**
   * The head's target, read from the motor map at the moment of the decision (see the header):
   * the yaw from the winner's row, the pitch from its column, each group of the cross weighted by
   * its spikes in the episode plus the mean of its cells' clip(v, 0, 1), read in steps of
   * 1 / `gaze.readLevels` (so that the target does not hang on the last bits of a membrane
   * potential). A reading of the cells; nothing changes.
   */
  private readAim(winner: number, facing: 1 | -1): GazeAim {
    const row = Math.floor(winner / GAZE_COLUMNS);
    const col = winner % GAZE_COLUMNS;
    let sum = 0;
    let off = 0;
    for (let d = -1; d <= 1; d++) {
      const c = col + d;
      if (c < 0 || c >= GAZE_COLUMNS) continue;
      const w = this.weight(row * GAZE_COLUMNS + c);
      sum += w;
      off += d * w;
    }
    const yawOff = off / sum;
    sum = 0;
    off = 0;
    for (let d = -1; d <= 1; d++) {
      const r = row + d;
      if (r < 0 || r >= GAZE_ROWS) continue;
      const w = this.weight(r * GAZE_COLUMNS + col);
      sum += w;
      off += d * w;
    }
    const pitchOff = off / sum;
    const alpha = BODY_TURN + (col - YAW_STEPS + yawOff) * YAW_STEP;
    return { g: winner, alpha, pitch: PITCH_LOWEST + (row + pitchOff) * PITCH_STEP, side: gazeSide(alpha, facing) };
  }

  /** A posture group's weight in the readout: its spikes in the episode plus its cells' mean clip(v, 0, 1), in steps of 1 / `gaze.readLevels`. */
  private weight(g: number): number {
    const v = this.net.v;
    const start = this.look.start + g * N_LOOK;
    let depol = 0;
    for (let i = 0; i < N_LOOK; i++) {
      const x = v[start + i] as number;
      depol += x <= 0 ? 0 : x >= 1 ? 1 : x;
    }
    return (this.counts[g] as number) + Math.round((depol / N_LOOK) * READ_LEVELS) / READ_LEVELS;
  }

  /**
   * The quiet start of an episode, lived in one go. Until the first cell fires nothing reaches
   * any cell but its own constant input (every synaptic current starts at zero), so each awake
   * cell's membrane follows the engine's step (net.ts: v += (current - v) / tau) exactly as
   * v(m) = current - (current - v(0)) * (1 - 1/tau)^m. The cells are carried along that curve to
   * two steps before the first of them would fire, and the engine takes over from there; nothing
   * fires, and nothing is read, in between. This only saves the engine's per-ms bookkeeping.
   * Returns the steps lived this way (0: none).
   */
  protected quietSteps(limit: number): number {
    let first = Infinity;
    if (this.nearAwake) first = Math.min(first, this.firstSpike(this.ndir));
    if (this.camAwake) first = Math.min(first, this.firstSpike(this.cam));
    first = Math.min(first, this.firstSpike(this.look), this.firstSpike(this.li));
    const m = Math.min(limit, first) - 2;
    if (!(m >= 1)) return 0;
    if (this.nearAwake) this.carry(this.ndir, m);
    if (this.camAwake) this.carry(this.cam, m);
    this.carry(this.look, m);
    this.carry(this.li, m);
    this.net.t += m;
    return m;
  }

  /** The step at which the first cell of a group would fire on its constant input (Infinity: never). */
  private firstSpike(g: Group): number {
    const { v, ext, bias } = this.net;
    // A cell fires at the first m with current - (current - v) * stay^m >= 1, i.e.
    // m = ceil(ln(r) / ln(stay)) with r = (current - 1) / (current - v), the share of its distance
    // to the input that may be left when it fires. The larger r, the sooner: so the group's first
    // spike is that of its largest r, and one logarithm per group does instead of one per cell.
    let most = 0;
    for (let i = g.start, end = g.start + g.n; i < end; i++) {
      const current = (ext[i] as number) + (bias[i] as number);
      if (current <= 1) continue;
      const r = (current - 1) / (current - (v[i] as number));
      if (r > most) most = r;
    }
    return most > 0 ? Math.ceil(Math.log(most) / g.lnStay) : Infinity;
  }

  /** Carries the cells of a group `m` steps along their membrane curve. */
  private carry(g: Group, m: number): void {
    const { v, ext, bias } = this.net;
    const left = Math.pow(g.stay, m);
    for (let i = g.start, end = g.start + g.n; i < end; i++) {
      const current = (ext[i] as number) + (bias[i] as number);
      v[i] = current - (current - (v[i] as number)) * left;
    }
  }

  /** Spikes of each posture group in the last episode, up to the decision. */
  spikeCounts(): number[] {
    return this.counts.slice();
  }

  /**
   * The near view as it was last handed over (the light of every direction) and where the eye
   * saw it from; null if none yet. A reading (a copy); nothing changes. A loaded brain's retina
   * of the surroundings starts from it (behaviour/brain.ts), so that the first view after a load
   * is compared with the view the eye really had, not with an empty one.
   */
  lastView(): { eye: GazeEye; light: number[] } | null {
    const view = this.view;
    return view.eye === null ? null : { eye: { room: view.eye.room, x: view.eye.x, y: view.eye.y }, light: Array.from(view.light) };
  }

  /** Where the last race that came about sent the head (its population readout), or null if the last race came to nothing (momentary, not saved). */
  aim(): GazeAim | null {
    return this.aimNow === null ? null : { ...this.aimNow };
  }

  /**
   * Whether the near-direction and the camera cells took part in the last episode, and whether
   * the far trace, not the TN trace, set the level of the near-direction cells of some direction in it (momentary, not saved).
   */
  inputsAwake(): { near: boolean; cam: boolean; far: boolean } {
    return { near: this.nearAwake, cam: this.camAwake, far: this.farAwake };
  }

  readout(): GazeReadout {
    return {
      cells: this.net.size,
      synapses: this.synapseCount,
      last: this.lastPosture,
      side: this.lastSide,
      aim: this.lastAim === null ? null : { ...this.lastAim },
      looks: this.looks,
    };
  }

  exportState(): GazeState {
    const tr = this.trace;
    const view = this.view;
    return {
      lastMs: Number.isFinite(this.lastMs) ? this.lastMs : null,
      rng: this.rng.getState(),
      noise: this.noise.slice(),
      adapt: this.adapt.slice(),
      trace: {
        ms: Number.isFinite(tr.ms) ? tr.ms : null,
        near: Array.from(tr.near),
        far: Array.from(tr.far),
        left: tr.left,
        right: tr.right,
        eye: tr.eye === null ? null : { room: tr.eye.room, x: tr.eye.x, y: tr.eye.y },
        view: view.eye === null ? null : { eye: { room: view.eye.room, x: view.eye.x, y: view.eye.y }, light: Array.from(view.light) },
      },
      last: { posture: this.lastPosture, side: this.lastSide, looks: this.looks },
      holding: this.holding,
      aim: this.lastAim === null ? null : { alpha: this.lastAim.alpha, pitch: this.lastAim.pitch },
    };
  }
}
