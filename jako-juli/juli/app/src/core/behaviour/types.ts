/**
 * Behaviour system: shared types. The persistent part (`BehaviourState`) is plain JSON; the
 * definitions (`BehaviourDef`) are static tables plus small pure functions written against
 * elapsed time. A behaviour never moves a body part whose resource it has not locked.
 */
import type { World } from '../world/world';
import type { Target, Travel } from '../world/types';
import type { NeuroState } from '../neuro/circuit';
import type { DecisionState, Outcome, Taste } from '../neuro/decide';
import type { GazeState } from '../neuro/gaze';
import type { VoiceState } from '../neuro/voice';
import type { HypoState } from '../neuro/hypo';
import type { FeetCircuit, FeetState } from '../neuro/feet';
import type { MorselCircuit, MorselState } from '../neuro/morsel';
import type { StretchState } from '../neuro/stretch';
import type { RouseState } from '../neuro/rouse';
import type { MotorCircuit, MotorState } from '../neuro/motor';
import type { PlaceState } from '../neuro/place';
import type { Rng } from '../rng';
import type {
  ActivityLevel,
  BeakReach, PreenContact,
  BioSignals,
  BioState,
  BodyResource,
  PoseChannels,
  SimEvent,
  SimState,
  VocalKind,
} from '../types';

export type BehaviourId = 'perchIdle' | 'eat' | 'drink' | 'rest' | 'sleep' | 'preen' | 'explore' | 'startle';

export const BEHAVIOUR_IDS: readonly BehaviourId[] = [
  'perchIdle',
  'eat',
  'drink',
  'rest',
  'sleep',
  'preen',
  'explore',
  'startle',
];

/** Bit of each body resource in a lock mask. */
export const RES: Record<BodyResource, number> = {
  LOCO: 1,
  FOOT_L: 2,
  FOOT_R: 4,
  BEAK: 8,
  HEAD: 16,
  WINGS: 32,
  VOICE: 64,
  TAIL: 128,
  POSTURE: 256,
};

export const RESOURCE_ORDER: readonly BodyResource[] = [
  'LOCO',
  'FOOT_L',
  'FOOT_R',
  'BEAK',
  'HEAD',
  'WINGS',
  'VOICE',
  'TAIL',
  'POSTURE',
];

export const FEET = RES.FOOT_L | RES.FOOT_R;
export const ALL_BODY = RES.LOCO | FEET | RES.BEAK | RES.HEAD | RES.WINGS | RES.TAIL | RES.POSTURE;

/** Neutral ethogram labels (Turkish). Descriptions of what the body does, never of a feeling. */
export const LABEL = {
  idle: 'çevreyi izleme',
  shift: 'ağırlık aktarma',
  walk: 'yürüme',
  sidestep: 'tünekte yan adım',
  hop: 'sıçrama',
  climb: 'tırmanma',
  preflight: 'kalkışa hazırlık',
  takeoff: 'kalkış',
  fly: 'uçuş',
  flare: 'iniş yaklaşması',
  touchdown: 'konma',
  eat: 'yem işleme',
  wipe: 'gaga silme',
  searchFood: 'yem arama',
  drink: 'su içme',
  searchWater: 'su arama',
  preen: 'tüy bakımı',
  rest: 'dinlenme',
  sickRest: 'kabarık tüylü çökük dinlenme',
  settle: 'uykuya hazırlık',
  sleep: 'uyku',
  wake: 'uyanma',
  stretch: 'gerinme',
  inspect: 'çevreyi inceleme',
  beakTouch: 'nesneyle gaga teması',
  listen: 'sese yönelme',
  startle: 'irkilme',
  freeze: 'hareketsiz bekleme',
  defecate: 'dışkılama',
  vocal: 'seslenme',
} as const;

export interface PhaseMeta {
  /** Lock mask the phase needs (all-or-nothing). */
  locks: number;
  activity: ActivityLevel;
  label: string;
  /** The arbiter may switch to another behaviour during this phase. */
  interruptible: boolean;
  /** The phase may be paused for the defecation reflex (its locks are released meanwhile). */
  yieldable: boolean;
}

/** The running behaviour instance. The scratch fields are documented where a behaviour uses them. */
export interface Current {
  id: BehaviourId;
  phase: string;
  /** Elapsed time and duration of the phase, s. */
  t: number;
  dur: number;
  /** Time since the behaviour started, s. */
  dwellS: number;
  /** Planned length of the instance, s of dwell (idle, rest) or a count (strokes, sites). */
  plan: number;
  /** Units done so far (bites, sips, strokes, looks). */
  n: number;
  /** Phase pose parameters (gaze yaw / pitch / roll, tract index ...). */
  a: number;
  b: number;
  c: number;
  /** Mode flag of the instance (search instead of eat, flee instead of freeze ...). */
  flag: number;
  /** Food item being handled, '' if none. */
  foodId: string;
  /** Explore: id of the site being visited. */
  site: string;
}

/** A short action that takes only free resources. Slot 0 = body, slot 1 = voice. */
export interface MicroState {
  /** '' when the slot is idle. */
  id: string;
  t: number;
  dur: number;
  /** Time of the discrete effect inside the action (the void), s; negative = none. */
  fireAt: number;
  fired: boolean;
  held: number;
  /** Pose parameter (direction, amplitude). */
  a: number;
}

export interface Traits {
  boldness: number;
  exploration: number;
  activity: number;
  vocality: number;
  foodMotivation: number;
  impulsivity: number;
  /** Preferred foot for holding food: 1 = left, -1 = right (random individual trait). */
  footedness: 1 | -1;
  /** Individual taste weights on the sensory features of food. */
  taste: { fat: number; sugar: number; crunch: number; colour: number };
}

export interface BehaviourStats {
  /** Seconds spent per ethogram label since creation. */
  labelS: Record<string, number>;
  meals: number;
  bites: number;
  sips: number;
  voids: number;
  vocals: number;
  startles: number;
  flights: number;
  legs: Record<string, number>;
  /** Debug counter: lock-invariant violations (must stay 0). */
  lockViolations: number;
}

export interface BehaviourState {
  cur: Current;
  travel: Travel | null;
  /** Main phase paused for the defecation reflex (its timer is frozen, its locks released). */
  paused: boolean;
  mainHeld: number;
  micro: [MicroState, MicroState];
  /** Seconds until the next arbitration. */
  arbT: number;
  /**
   * No longer written: the place circuit keeps its own adaptation of the places the bird has
   * been at. The field stays so that the shape of a saved bird does not change more than needed.
   */
  traces: Record<string, number>;
  traits: Traits;
  /** The bird found the cup empty and will not check again before this sim time, ms. */
  foodRecheckMs: number;
  waterRecheckMs: number;
  /** A void before take-off was requested and is still due. */
  voidWanted: boolean;
  heldFoodId: string;
  heldG: number;
  lastBiteMs: number;
  lastMealEndMs: number;
  /** The pointer's last sample: where the bird saw it last and when (sim ms). */
  pointer: { room: string; x: number; y: number; speedDipS: number; simMs: number };
  senses: { camera: boolean; microphone: boolean };
  /** What the neural brain has learned; null until it has heard anything. Written when the state is taken. */
  neuro: NeuroState | null;
  /** The decision circuit's learned weights and slow state. Written when the state is taken. */
  decision: DecisionState | null;
  /** The place circuit's learned weights and slow state. Written when the state is taken. */
  place: PlaceState | null;
  /** The gaze circuit's slow state and the traces of what the eyes have seen. Written when the state is taken. */
  gaze: GazeState | null;
  /** The vocal learning circuit: the memory of heard sounds and what the voice has learned. Written when the state is taken. */
  voice: VoiceState | null;
  /** The hypothalamus of reproduction: its noise stream and the time to its next episode (schema 10). Written when the state is taken. */
  hypo: HypoState | null;
  /** The motor circuit: its learned reach and its noise stream. Written when the state is taken (null: wired afresh from the seed). */
  motor: MotorState | null;
  /** The circuit that chooses the morsel: what the bird learned of each food (schema 18). Written when the state is taken. */
  morsel: MorselState | null;
  /** The circuit that sets off stretches and yawns: how stiff the muscles are (schema 19). Written when the state is taken. */
  stretch: StretchState | null;
  /** The circuit that sets off rouses and tail wags (schema 28). Written when the state is taken. */
  rouse: RouseState | null;
  /** The feet: how tired each is and which one is drawn up (schema 21). Written when the state is taken. */
  feet: FeetState | null;
  /** Arousal transmitter level the neural brain last reported (0..1) and the sim time it did (ms). */
  arousal: number;
  heardAtMs: number;
  /** Sim time up to which the neural brain last lived through the view with the ear closed (ms). */
  livedAtMs: number;
  /**
   * What the eye last saw of the things another program draws next to the bird (the other bird's
   * outline, its bowls; room DIP, with the share of light each changes), where the eye was then,
   * and when (sim ms). Null until it has seen any (schema 13): what it sees first it takes as it is,
   * without seeing it as a change.
   */
  nearThings: { room: string; eye: { x: number; y: number }; boxes: { id: string; x: number; y: number; width: number; height: number; contrast: number }[]; simMs: number } | null;
  /** Which eye the bird turns to a sound: 1 or -1. */
  alertSide: 1 | -1;
  /** The bird's own voice is sounding until this sim time (ms). */
  selfVoiceUntilMs: number;
  /** Seconds per activity level since the last bio step (sleep, restQuiet, maintenance, locomotion, flight). */
  tally: [number, number, number, number, number];
  /** The flight seconds of `tally` each weighed by the power of the wings then (travel.ts `flightPower`; §146). */
  flightWork: number;
  stats: BehaviourStats;
}

/** Runtime context handed to behaviour code (implemented by the Brain). */
export interface Ctx {
  readonly bio: BioState;
  readonly world: World;
  readonly st: BehaviourState;
  readonly options: SimState['options'];
  /** Seeded behaviour stream. */
  readonly rng: Rng;
  /** Signals as of the last refresh. */
  sig: BioSignals;
  /** Sim time at the current point inside the step, ms. */
  simTimeMs: number;
  refreshSignals(): void;
  /** Enters a phase of the current behaviour (acquires its locks, sets the activity level). */
  phase(name: string, durS: number): void;
  /** Travels to a target in phase 'go'; `next` is called on arrival (at once when already there). */
  goTo(target: Target, flee?: boolean): void;
  /**
   * At a bowl the body is not yet turned to: the way's last leg, the turn to it, in phase 'go'
   * (`next` is called once the body is round). False: it is turned to it already.
   */
  turnToBowl(): boolean;
  /**
   * The beak gets to nothing solid on the side the body is turned to, but to something on the other: the turn round
   * to it, in phase 'toRub' (`next` is called once the body is round). False: it does not turn.
   */
  turnToRub(): boolean;
  /** Ends the current behaviour; the decision circuit's channels race for the next one. */
  finish(): void;
  /**
   * Asks the decision circuit whether the action in progress still holds its channel against
   * the others: false once the channel has fallen silent or another clearly beats it. `taste`: what the bird has just
   * swallowed. With `paced` the circuit is asked only as often as it is for any running action
   * (true in between).
   */
  holds(taste?: Taste | null, paced?: boolean): boolean;
  /** Something the action in progress led to (a taste, an empty cup): told to the reward cells. */
  outcome(kind: Outcome): void;
  /**
   * Asks the place circuit where to go: the bird looks around and the place fields race.
   * Null: none came out on top, the bird stays where it is.
   */
  choosePlace(): Target | null;
  /**
   * Where to go to eat ('food') or drink ('water'): the place circuit's race with what the eyes
   * see of food and water in the bowls and the body's need in it (brain.ts). Null: nowhere.
   */
  feedingPlace(kind: 'food' | 'water'): Target | null;
  /** The bird has arrived where the place circuit sent it: told to that circuit's reward cells. */
  arrived(): void;
  /**
   * Where a startled bird flies to: a spot of the field the place circuit's escape race chose
   * when the startle began, as the bird sees the room now. Null: no field won, or there is no
   * spot left in it; the bird does not fly.
   */
  escapeTarget(): Target | null;
  /**
   * One look: the gaze circuit's postures race and the head takes the winner's posture
   * (`cur.a` yaw, `cur.b` pitch, `cur.c` roll). If none wins, the head stays where it is drawn now.
   * With `hold` the look lasts for as long as the winner's cells keep the head (`gazeHeld`).
   */
  gazeAt(hold?: boolean): void;
  /** true while the posture group that turned the head still holds it (after `gazeAt(true)`). */
  gazeHeld(): boolean;
  /** true while the cells that hold a frightened bird still go on firing (neuro/freeze.ts). */
  frozen(): boolean;
  /** The motor circuit that carries out the action in progress (neuro/motor.ts). */
  readonly motor: MotorCircuit;
  /** The circuit that chooses the morsel (neuro/morsel.ts). */
  readonly morsel: MorselCircuit;
  /** The circuit of the standing feet (neuro/feet.ts). */
  readonly feet: FeetCircuit;
  emit(e: SimEvent): void;
  /** Starts a vocalisation if the voice is free. */
  vocal(kind: VocalKind): boolean;
}

export interface BehaviourDef {
  id: BehaviourId;
  /** Label reported when the behaviour starts. */
  labelTr: string;
  minDwellS: number;
  phases: Record<string, PhaseMeta>;
  start(c: Ctx): void;
  /** The phase timer ran out or the travel arrived: enter a phase, travel, or finish. */
  next(c: Ctx): void;
  /** Called at every arbitration while current (state-driven transitions such as waking). */
  tick?(c: Ctx): void;
  /** Leaves at once in a physically consistent way (e.g. a held item falls as waste). */
  abort?(c: Ctx): void;
  /** A comfort movement or the defecation reflex that paused the phase in progress has handed it back. */
  resume?(c: Ctx): void;
  pose(c: Ctx, p: PoseChannels): void;
  /** Where the beak is going in this phase, if the behaviour reaches into something (see BeakReach). */
  reach?(c: Ctx): BeakReach | null;
  /** The part of its own plumage the beak is in, if the behaviour is one of that kind (see PreenContact). */
  preening?(c: Ctx): PreenContact | null;
  /**
   * The name of what an onlooker sees now, when it is not the phase's own (`PhaseMeta.label`).
   * Only the name: it changes nothing the bird does.
   */
  label?(c: Ctx): string | null;
}

export function meta(
  locks: number,
  activity: ActivityLevel,
  label: string,
  interruptible: boolean,
  yieldable: boolean,
): PhaseMeta {
  return { locks, activity, label, interruptible, yieldable };
}
