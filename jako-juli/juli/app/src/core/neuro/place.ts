/**
 * The bird's neural brain, third part: what it sees of the room, and where it goes.
 *
 * As in the other circuits, what is written here is anatomy. Where the bird goes at a given
 * moment is decided by the cells.
 *
 *   SEE   one small group of cells per place field (see world/sight.ts). A group fires with
 *         the room to stand that the eyes see in its field
 *   BRD   one group per column of fields that fires while another bird is seen in that part
 *         of the room
 *   GO    one group per place field. A group excites itself; all of them drive the inhibitory
 *         cells GI, which hold all of them back, so the fields race. The group that is first
 *         to have fired a set number of spikes is where the bird heads. If none gets there
 *         within the episode, or two get there at the same instant, it stays where it is
 *   CMP   cells that fire with the nearness of another bird
 *   DA    reward cells with a steady resting discharge. Arriving near another bird makes them
 *         burst, the more the lonelier the bird is
 *   HERE  one group per column of fields that fires on the column the bird itself is in: where
 *         it is, as a sense, like the room to stand that SEE carries
 *   THR   danger cells, one group per place field. They fire where it is not safe now: in the
 *         surround of where the bird is when it is startled, and in the direction from the eye
 *         in which the tectum last saw something change (world/sight.ts gives that level per
 *         field; it is optics)
 *   ALM   alarm cells that carry how strong the startle was, or that the feet carry nothing
 *   HUN   hunger cells, THI thirst cells (added 16 Dec 2026): they fire with the body's hunger,
 *         its thirst, from the level at which the decision circuit's do (neuro/decide.ts)
 *   YEM   one group per place field that gets what the eyes see of food in a bowl the beak
 *         reaches from that field (world/sight.ts bowlFields), SU the same for water. Whose bowl
 *         it is, nobody tells them
 *
 * Wired at hatching: each SEE group excites the GO group of its own field (branches more than
 * the floor); each BRD cell reaches a few GO cells anywhere, weakly and at random. Nothing is
 * wired that says "go to the other bird" or "keep away from it". Both sets of synapses learn:
 * those that were active together with the GO group of the place the bird went to grow when
 * the reward cells burst on arrival, within bounds around the weight they were wired with, to
 * which they slowly return.
 *
 * Wired at hatching and fixed: each HERE group excites the THR groups of its own column and of
 * the columns beside it, at every height (the receptive field of the danger cells); each THR
 * group inhibits the GO group of its own field; the ALM cells excite every GO group a little.
 * Nothing is wired from a danger to an "opposite" place or side: danger only holds back the
 * places that lie where it is. HERE, THR and ALM are awake only in the moment of a startle
 * (`escape`; ALM also in a race while the feet carry nothing, `reconsider`); in every other choice and arrival they are silent and draw nothing. In that moment
 * the SEE groups carry only the room to stand that lies open to the bird: the eyes also tell
 * to how much of each field's room a flight from where the bird is can get (world/sight.ts
 * fieldReach, optics), and a field whose ways are all closed drives nothing.
 *
 * What carries over between two choices is slow: the learned weights, the slowly wandering
 * background input of each GO group (it is why the same bird does not always pick the same
 * place), and the adaptation of the groups whose places the bird has been at.
 *
 * Food and water (16 Dec 2026). The YEM and SU cells get from the eyes a current that by itself
 * stays under their threshold; the hunger cells (thirst cells) reach every YEM (SU) cell with an
 * excitatory synapse that by itself stays under it too. Only the two together fire a YEM cell: a
 * coincidence of sight and need, as any cell sums its inputs. No line of code switches them on
 * or off for eating or drinking: a sated bird's YEM cells are silent because nothing drives its
 * hunger cells. Each YEM (SU) group excites the GO group of its own field. Where food was found
 * is learned: the hunger cells (thirst cells) reach every GO group through silent contacts that
 * grow when a bite (a sip) bursts the reward cells of the decision circuit while the bird is in
 * that field (`fed`), and shrink when the bowl there was found empty; so a hungry bird is drawn
 * to where it has eaten even when it does not see food from where it is.
 *
 * What is new (16 Dec 2026). The same novelty pulls and pushes (Greenberg & Mettke-Hofmann 2001:
 * attraction to novelty and wariness of it are two tendencies at work at once). The pull is the
 * sight cells' (above). The push:
 *
 *   YNS   novelty-of-thing cells, one group per place field. They get what the eyes see of a
 *         thing in that field (a bowl another program draws, or the outline of another bird)
 *         through a synapse that tires with use, slowly: for as long as the thing is seen there it
 *         drives them less and less (`place.thing.knowTauH` of seeing it), and without it the
 *         synapse slowly recovers (`place.thing.forgetDays`). So a thing never seen in a field
 *         drives its group hard, one seen there for days hardly at all
 *   AMG   amygdala-like cells (arcopallium / posterior pallial amygdala; Saint-Dizier et al. 2009),
 *         one group per field, fired by the YNS group of their field. Each excites the danger cells
 *         of its column and of the columns beside it, at every height (the receptive field the
 *         danger cells have round the bird in a startle), which hold back those fields' GO groups
 *
 * The danger cells are woken in a choice only when a YNS group gets something; otherwise they
 * stay silent as before. Nothing is wired that says "keep away from a new bowl" or "from the other
 * bird": a field with a new thing in it is held back as much as its AMG cells fire, against what
 * pulls the bird there (food seen, the room to stand, its newness).
 *
 * Turned off before it went in (17 Dec 2026): the YNS cells take in what is seen only at a choice;
 * the fields `seenMs`, `fast`, `fastMs` of the saved state stay (schema 15), the last two always null
 * (docs/TEST-SONUCLARI.md §89: looks between choices with a fast part of the tiredness broke two of the
 * slice's bands, B3 and B5).
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PlasticSpec, PopSpec, ProjSpec } from './net';

const COLS = P('place.columns');
/** Heights the fields lie on: the floor, low branches, high branches. */
const LEVELS = 3;
export const FIELDS = COLS * LEVELS;

const N = P('place.fieldCells');
const N_GI = P('place.inhCells');
const N_DA = P('place.daCells');
const SENSE_MAX = P('dec.senseMaxCurrent');
/** Where the cells of an input group start an episode: spread over this share of the way to threshold (`nx.startRamp`). */
const START_RAMP = P('nx.startRamp');
const SENSE_SPREAD = P('dec.senseSpread');
const SEE_AT = P('place.seeAt');
const SEE_GAIN = P('place.seeGain');
const NOVELTY_TAU_S = P('place.novelty.tauH') * 3600;
const NOVELTY_GAIN = P('place.novelty.gain');
const REST_CURRENT = P('place.restCurrent');
const GO_START = P('place.goStart');
const EPISODE_MS = P('place.episodeMs');
const READ_FROM_MS = P('place.readFromMs');
const BOUND = P('place.boundSpikes');
const NOISE = P('place.noise');
const NOISE_CALM = P('dec.noiseCalm');
const NOISE_TAU_S = P('place.noiseTauS');
const TIRE_MAX = P('place.tireMax');
const TIRE_TAU_S = P('place.tireTauMin') * 60;
const TIRE_VISIT = P('place.tireVisit');
const ONGOING = P('place.ongoing');
const W_ILL = P('place.w.ill');
const ILL_AT = P('dec.illAt');
const DA_TONIC = P('place.daTonicCurrent');
const NEED_TO_DA = P('place.w.need.da');
const THREAT_AT = P('escape.threatAt');
const SURROUND_COLS = P('escape.surroundCols');
/** Weights drift home in steps of this much time (the drift is far slower). */
const DRIFT_STEP_MS = 60_000;
/** The populations that are awake only while the bird is startled. */
const DANGER_POPS = ['HERE', 'THR', 'ALM'] as const;
/** The cells of food and water (16 Dec 2026), declared last; their thresholds come from a stream of their own. */
const FOOD_POPS = ['HUN', 'THI', 'YEM', 'SU'] as const;
const HUNGER_AT = P('eat.startHunger');
const HUNGER_GAIN = P('dec.hungerGain');
const THIRST_AT = P('drink.startThirst');
const W_SEEK = P('place.food.w.seek');
const THIRST_GAIN = P('dec.thirstGain');
const FOOD_SEE = P('place.food.seeCurrent');
/** The learned contacts of the hunger and the thirst cells onto the GO groups (the silent ones are `<key>+`). */
const MEMORY = { food: 'HUN>GO', water: 'THI>GO' } as const;
/** The cells of what is new (16 Dec 2026), declared after everything else; their thresholds come from a stream of their own. */
const NOVEL_POPS = ['YNS', 'AMG'] as const;
const KNOW_TAU_S = P('place.thing.knowTauH') * 3600;
/**
 * Where a bowl was (22 Dec 2026, §22.23), declared after everything else; their thresholds come
 * from a stream of their own. YER: place cells; SUB, YEB: "water (food) was here" cells; SUA, YEA:
 * memory and need together.
 */
const MEM_POPS = ['YER', 'SUB', 'YEB', 'SUA', 'YEA'] as const;
/** The learning contacts of the place cells onto the "water (food) was here" cells. */
const PLACE_MEMORY = { food: 'YER>YEB', water: 'YER>SUB' } as const;
const MAP_CURRENT = P('place.mem.mapCurrent');
const MEM_SEE = P('place.mem.seeCurrent');
/** The weight the learning place-memory contacts are wired with, as a share of one full excitatory synapse: next to nothing. */
const MEM_WIRED = 1e-9;
/** The projections that learn in a choice (`choose`). */
const PLACE_MEMORY_KEYS: ReadonlySet<string> = new Set(Object.values(PLACE_MEMORY));
const FORGET_TAU_S = P('place.thing.forgetDays') * 86_400;

/** What the eyes tell the circuit (see world/sight.ts). */
export interface PlaceSignals {
  stand: readonly number[];
  bird: readonly number[];
  /** The field the bird is in, -1 in the air. */
  here: number;
  /**
   * Per place field: how much food (water) the eyes see in a bowl the beak reaches from there,
   * 0..1 (world/sight.ts bowlFields). Absent: none seen.
   */
  food?: readonly number[];
  water?: readonly number[];
  /**
   * Per place field: 1 where the eyes see that no bowl of this kind is reached from the field: all
   * of where one would hang is in sight and none is there (world/sight.ts bowlsGone; 22 Dec 2026).
   * Absent: nothing told.
   */
  foodGone?: readonly number[];
  waterGone?: readonly number[];
  /** Per place field: 1 where a thing another program draws is seen (world/sight.ts; absent: none). */
  things?: readonly number[];
  /** The body's hunger and thirst, 0..1 (absent: 0). */
  hunger?: number;
  thirst?: number;
  /**
   * How strongly the decision circuit's eat (drink) channel fired at its last choice, 0..1
   * (absent: 0): what the bird has set out to get drives the cells that look for it, top-down.
   */
  seekFood?: number;
  seekWater?: number;
  /**
   * How listless the body is (illness, exhaustion; behaviour/illness.ts lethargy), 0..1 (absent:
   * 0): from the level at which the decision circuit's listlessness cells fire, it takes from
   * the resting drive of every GO group, so that a sick bird is driven less to go anywhere.
   */
  lethargy?: number;
}

/** The individual differences that are wired in. */
export interface PlaceTraits {
  boldness: number;
  impulsivity: number;
}

export interface PlaceState {
  /** Sim time of the last episode (null: none yet). */
  lastMs: number | null;
  /** Slow adaptation current and slow background input of each GO group. */
  tired: number[];
  noise: number[];
  rng: number[];
  weights: Record<string, number[]>;
  /** The field the bird is on its way to (-1: none). */
  goal: number;
  /**
   * How far the synapse from the sight of a thing onto each field's YNS group has tired, 0..1
   * (1: a thing seen there is fully known). Absent or null (saves from before 16 Dec 2026, or a
   * brain that has not looked yet): the first look takes what it sees as known.
   */
  known?: number[] | null;
  /**
   * How strongly each field's amygdala-like group fired in the last episode, 0..1 (what the
   * decision circuit's wariness cells read until the next episode). Absent or null: silent.
   */
  amg?: number[] | null;
  /**
   * What the sight cells of each field have got used to, 0..1: the slow copy of the room to stand seen in it
   * (`place.novelty.tauH`). Absent or null (saves from before schema 25, or a brain that has not looked yet): the
   * first look takes the room it sees as the one it is used to.
   */
  familiar?: number[] | null;
  /**
   * Sim time at which `known` last took in what was seen, at a choice (17 Dec 2026). Written, not
   * read: `known` takes in the time since the last episode (`lastMs`), as before. Absent or null
   * (saves from before it): `lastMs`.
   */
  seenMs?: number | null;
  /**
   * How strongly the place cells of the field the bird is in answered in the last episode that was
   * not a race, 0..1 (what the decision circuit's YER cells read until the next such episode;
   * schema 19, 23 Dec 2026). Absent, null or not a number: silent, as it reads in a brain that has
   * lived no episode yet.
   */
  here?: number | null;
  /**
   * Kept for a fast part of the same synapse's tiredness (short-term habituation; schema 15, 17 Dec
   * 2026). Turned off before it went in: always written null and not read.
   */
  fast?: number[] | null;
  /** As `fast`: always written null and not read. */
  fastMs?: number | null;
  /**
   * What the last episode looked like and how many this brain has lived. Shown in the panel;
   * steers nothing. `escapes` (startles whose race sent the bird somewhere) and `escape` (where
   * the last startle's race sent it, -1: nowhere) are absent from saves written before the
   * danger cells existed; they read as 0 and -1.
   */
  last: { leader: number; clear: boolean; count: number; reward: number; outcomes: number; episodes: number; birdSeen: number; escapes?: number; escape?: number };
}

export interface PlaceReadout {
  cells: number;
  synapses: number;
  /** Field whose GO group came out on top in the last choice (-1: none), and its share of full firing. */
  leader: number;
  firing: number;
  /** Field in which another bird was last seen by the BRD cells (-1: none in sight at the last look). */
  birdSeen: number;
  /** Mean weight of the learning synapses relative to how they were wired. */
  gainSee: number;
  gainBird: number;
  lastReward: number;
  outcomes: number;
  /** Races lived, startles included. */
  episodes: number;
  /** Where the last startle's race sent the bird (-1: nowhere or no startle yet), and how many startles sent it somewhere. */
  escape: number;
  escapes: number;
}

const clamp01 = (x: number): number => (x < 0 ? 0 : x > 1 ? 1 : x);
const isMemory = (key: string): boolean =>
  key.startsWith(`${MEMORY.food}`) || key.startsWith(`${MEMORY.water}`) || key === PLACE_MEMORY.food || key === PLACE_MEMORY.water;
/** A field's open-way share as the escape race takes it: 0..1; one that is not a number (or missing) counts as no way open. */
const openShare = (x: number | undefined): number => (typeof x === 'number' && Number.isFinite(x) ? clamp01(x) : 0);

/** Firing rate (per ms) of a cell held at a constant current; 0 at or below threshold. */
function lifRate(current: number, tauMs: number, refMs: number): number {
  return current > 1 ? 1 / (tauMs * Math.log(current / (current - 1)) + refMs) : 0;
}

export class PlaceCircuit {
  readonly net: Net;
  private readonly rng: Rng;
  private readonly see: { start: number; slot: number; maxBias: number };
  private readonly brd: { start: number; slot: number; maxBias: number };
  private readonly cmp: { start: number; n: number; slot: number; maxBias: number };
  private readonly go: { start: number };
  private readonly da: { start: number; n: number };
  private readonly daSlot: number;
  private readonly here: { start: number; slot: number; maxBias: number };
  private readonly thr: { start: number; slot: number; maxBias: number };
  private readonly alm: { start: number; n: number; slot: number; maxBias: number };
  private readonly hun: { start: number; n: number; slot: number; maxBias: number };
  private readonly thi: { start: number; n: number; slot: number; maxBias: number };
  private readonly yem: { start: number; n: number; slot: number; maxBias: number };
  private readonly su: { start: number; n: number; slot: number; maxBias: number };
  private readonly yns: { start: number; n: number; slot: number; maxBias: number };
  private readonly amg: { start: number; n: number; slot: number; maxBias: number };
  private readonly yer: { start: number; n: number; slot: number; maxBias: number };
  private readonly sub: { start: number; n: number; slot: number; maxBias: number };
  private readonly yeb: { start: number; n: number; slot: number; maxBias: number };
  private readonly sua: { start: number; n: number; slot: number; maxBias: number };
  private readonly yea: { start: number; n: number; slot: number; maxBias: number };
  private readonly bur: { start: number; n: number; slot: number; maxBias: number };
  /** How known a thing seen in each field is (the YNS input synapse's tiredness). */
  private known: number[] | null = null;
  /** Share of full firing of each field's AMG group in the last episode. */
  private readonly amgFiring: number[] = new Array<number>(FIELDS).fill(0);
  /** When `known` last took in what was seen (NaN: never). */
  private seenMs = Number.NaN;
  private readonly fullRate: number;
  private readonly noiseSd: number;
  private readonly tired: number[] = new Array<number>(FIELDS).fill(0);
  private readonly noise: number[] = new Array<number>(FIELDS).fill(0);
  /**
   * What the sight cells of each field have got used to: a slow copy of the room to stand seen
   * in it (`place.novelty.tauH`). Room to stand above it is new and drives them harder; as days go
   * by they adapt to it. Null: nothing seen yet, it is used to what it sees first.
   */
  private familiar: number[] | null = null;
  private readonly counts: number[] = new Array<number>(FIELDS).fill(0);
  private readonly daTonicSpikes: number;
  private readonly synapseCount: number;
  private lastMs = Number.NaN;
  private driftDebtMs = 0;
  private leaderIdx = -1;
  private leaderCount = 0;
  private clear = false;
  private goalIdx = -1;
  private birdSeen = -1;
  private lastReward = 0;
  private outcomes = 0;
  private episodes = 0;
  /** This race is run with the feet carrying nothing (`reconsider`). */
  private unfooted = false;
  private escapes = 0;
  /** In a choice or a reconsidering race: the place cells and the memory of bowls are awake only then. */
  private racing = false;
  private lastEscape = -1;
  /** Spikes of the place cells of the field the bird was in, in the last episode that was not a race. */
  /** Firing of the place cells of where the bird is in the last episode that was not a race, 0..1. */
  private hereFiring = 0;

  constructor(seed: number, traits: PlaceTraits, saved: PlaceState | null) {
    const ref = P('nx.refMs');
    const senseTau = P('dec.senseTauMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number, biasSpread: number): PopSpec => ({ key, n, tauMs, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread });
    // A brain that is already living keeps the brain it has: thresholds and synapses are drawn
    // from the seed in the order in which they are declared. The cells that came later (where
    // the bird is, danger, alarm) are declared after everything that was there before, draw no
    // threshold from that stream (their thresholds come from a stream of their own, below), and
    // their connections come last and draw nothing.
    const pops: PopSpec[] = [
      plain('SEE', N * FIELDS, senseTau, SENSE_SPREAD),
      plain('BRD', N * COLS, senseTau, SENSE_SPREAD),
      { ...plain('GO', N * FIELDS, P('dec.channelTauMs'), P('dec.channelSpread')), noise: P('place.cellNoise') },
      plain('GI', N_GI, P('nx.fastCellTauMs'), 0),
      plain('CMP', N, senseTau, SENSE_SPREAD),
      plain('DA', N_DA, P('nx.cellTauMs'), 0),
      plain('HERE', N * COLS, senseTau, 0),
      plain('THR', N * FIELDS, senseTau, 0),
      plain('ALM', N, senseTau, 0),
      plain('HUN', N, senseTau, 0),
      plain('THI', N, senseTau, 0),
      plain('YEM', N * FIELDS, senseTau, 0),
      plain('SU', N * FIELDS, senseTau, 0),
      plain('YNS', N * FIELDS, senseTau, 0),
      plain('AMG', N * FIELDS, senseTau, 0),
      ...MEM_POPS.map((key) => plain(key, N * FIELDS, senseTau, 0)),
      // Where the bird is, field by field (23 Dec 2026): what the shell reports as `signals.here`.
      // Declared last, so it draws nothing from the wiring stream of everything that was there before.
      plain('BUR', N * FIELDS, senseTau, 0),
    ];
    // A fully active group delivers the wired current: the weight of one synapse follows from that.
    const fullRate = lifRate(SENSE_MAX, senseTau, ref);
    this.fullRate = fullRate;
    const perExc = (1 - Math.exp(-1 / excTau)) / (N * fullRate);
    const perInh = (1 - Math.exp(-1 / inhTau)) / (N * fullRate);
    const jitter = P('place.wiringJitter');
    const field = (cell: number): number => Math.floor(cell / N);
    const level = (f: number): number => Math.floor(f / COLS);
    const wSee = [P('place.w.see.ground') * traits.boldness, P('place.w.see.low'), P('place.w.see.high')].map((c) => c * perExc);
    const pBird = P('place.birdP');
    // The mean current a fully active BRD group delivers to a GO group through its sparse synapses.
    const wBird = (P('place.birdCurrent') * perExc) / pBird;
    const learning: PlasticSpec = {
      rate: P('place.learnRate'),
      baseline: 0,
      maxGain: P('place.learnMaxGain'),
      minGain: P('place.learnMinGain'),
      eligTauMs: 1e12,
      driftTauMs: P('place.driftDays') * 86_400_000,
    };
    // The synapses from the sight of another bird start out next to nothing; what they can become is wide open.
    const birdLearning: PlasticSpec = { ...learning, maxGain: P('place.birdMaxGain'), minGain: P('place.birdMinGain') };
    const wSelf = P('place.w.self');
    const wToInh = P('place.w.toInh');
    const wFromInh = P('place.w.fromInh');
    const wHere = P('escape.w.here') * perExc;
    const wThreat = P('escape.w.threat') * perInh;
    const wAlarm = P('escape.w.alarm') * perExc;
    const wGate = P('place.food.w.need') * perExc;
    const wFood = P('place.food.w.go') * perExc;
    const memory: PlasticSpec = { rate: P('place.food.learnRate'), baseline: 0, maxGain: 1, minGain: 0, eligTauMs: 1e12, driftTauMs: P('place.food.driftDays') * 86_400_000 };
    // Where a bowl was: the place cells fire at the rate the map current gives them; a full memory
    // gives the "was here" cells `place.mem.recallMax` from them.
    const mapRate = lifRate(MAP_CURRENT, senseTau, ref);
    const placeMemory: PlasticSpec = {
      rate: P('place.mem.learnRate') * perExc,
      baseline: 0,
      maxGain: 1,
      minGain: 0,
      eligTauMs: 1e12,
      driftTauMs: P('place.mem.forgetDays') * 86_400_000,
      capAbs: mapRate > 0 ? (P('place.mem.recallMax') * perExc * fullRate) / mapRate : 0,
    };
    const wRecall = P('place.mem.w.recall') * perExc;
    const wHereGo = P('place.w.here.go') * perExc;
  const wMemGo = P('place.mem.w.go') * perExc;
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const projs: ProjSpec[] = [
      {
        key: 'SEE>GO',
        pre: 'SEE',
        post: 'GO',
        inhibitory: false,
        use: 0,
        recoverMs: 1,
        plastic: learning,
        weight: (i, j, r) => (field(i) === field(j) ? (wSee[level(field(i))] as number) * r.uniform(1 - jitter, 1 + jitter) : 0),
      },
      {
        key: 'BRD>GO',
        pre: 'BRD',
        post: 'GO',
        inhibitory: false,
        use: 0,
        recoverMs: 1,
        plastic: birdLearning,
        weight: (_i, _j, r) => (r.next() < pBird ? wBird * r.uniform(1 - jitter, 1 + jitter) : 0),
      },
      fixed('GO>GO', 'GO', 'GO', false, (i, j) => (i !== j && field(i) === field(j) ? wSelf : 0)),
      fixed('GO>GI', 'GO', 'GI', false, () => wToInh),
      fixed('GI>GO', 'GI', 'GO', true, () => wFromInh),
      fixed('CMP>DA', 'CMP', 'DA', false, () => P('place.w.company.da') * perExc),
      // The receptive field of the danger cells: the column the bird is in and the columns
      // beside it, at every height. A fully active HERE group fires them by itself.
      fixed('HERE>THR', 'HERE', 'THR', false, (i, j) => (Math.abs(Math.floor(i / N) - (field(j) % COLS)) <= SURROUND_COLS ? wHere : 0)),
      // A field in danger is held back in the race; no connection leads anywhere else.
      fixed('THR>GO', 'THR', 'GO', true, (i, j) => (field(i) === field(j) ? wThreat : 0)),
      // The alarm reaches every field alike: the same race, run harder.
      fixed('ALM>GO', 'ALM', 'GO', false, () => wAlarm),
      // Food and water (16 Dec 2026). None of these draws from the wiring stream.
      fixed('HUN>YEM', 'HUN', 'YEM', false, () => wGate),
      fixed('THI>SU', 'THI', 'SU', false, () => wGate),
      fixed('YEM>GO', 'YEM', 'GO', false, (i, j) => (field(i) === field(j) ? wFood : 0)),
      fixed('SU>GO', 'SU', 'GO', false, (i, j) => (field(i) === field(j) ? wFood : 0)),
      { key: MEMORY.food, pre: 'HUN', post: 'GO', inhibitory: false, use: 0, recoverMs: 1, plastic: memory, weight: () => 0, silent: { p: 1, cap: P('place.food.memoryMax') * perExc } },
      { key: MEMORY.water, pre: 'THI', post: 'GO', inhibitory: false, use: 0, recoverMs: 1, plastic: memory, weight: () => 0, silent: { p: 1, cap: P('place.food.memoryMax') * perExc } },
      // What is new (16 Dec 2026). None of these draws from the wiring stream.
      fixed('YNS>AMG', 'YNS', 'AMG', false, (i, j) => (field(i) === field(j) ? P('place.thing.w.amg') * perExc : 0)),
      // The same receptive field as the danger cells have round the bird (HERE>THR): the column
      // of the new thing and the columns beside it, at every height. A new thing by a bowl holds
      // back the place of the bowl too, as in the tests of neophobia, where the new object stands
      // next to the familiar food (Miller et al. 2025).
      fixed('AMG>THR', 'AMG', 'THR', false, (i, j) => (Math.abs((field(i) % COLS) - (field(j) % COLS)) <= SURROUND_COLS ? P('place.thing.w.thr') * perExc : 0)),
      // Where a bowl was (22 Dec 2026, §22.23). None of these draws from the wiring stream. The place
      // cells of a field reach the "water (food) was here" cells of the same field through contacts
      // wired next to nothing, that learn from what the eyes teach those cells; the memory reaches the
      // race only through cells that need it together with the thirst (hunger).
      { key: PLACE_MEMORY.water, pre: 'YER', post: 'SUB', inhibitory: false, use: 0, recoverMs: 1, plastic: placeMemory, weight: (i, j) => (field(i) === field(j) ? MEM_WIRED * perExc : 0) },
      { key: PLACE_MEMORY.food, pre: 'YER', post: 'YEB', inhibitory: false, use: 0, recoverMs: 1, plastic: placeMemory, weight: (i, j) => (field(i) === field(j) ? MEM_WIRED * perExc : 0) },
      fixed('SUB>SUA', 'SUB', 'SUA', false, (i, j) => (field(i) === field(j) ? wRecall : 0)),
      fixed('YEB>YEA', 'YEB', 'YEA', false, (i, j) => (field(i) === field(j) ? wRecall : 0)),
      fixed('THI>SUA', 'THI', 'SUA', false, () => wGate),
      fixed('HUN>YEA', 'HUN', 'YEA', false, () => wGate),
      fixed('SUA>GO', 'SUA', 'GO', false, (i, j) => (field(i) === field(j) ? wMemGo : 0)),
      fixed('YEA>GO', 'YEA', 'GO', false, (i, j) => (field(i) === field(j) ? wMemGo : 0)),
      // The place cells of where the bird is (23 Dec 2026). Draws nothing from the wiring stream:
      // the cells of a field reach the gitme cells of that same field and no other.
      fixed('BUR>GO', 'BUR', 'GO', false, (i, j) => (field(i) === field(j) ? wHereGo : 0)),
    ];
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'place-wiring')), {
      excTauMs: excTau,
      inhTauMs: inhTau,
      traceTauMs: P('nx.traceTauMs'),
      plasticEveryMs: 0,
    });
    const net = this.net;
    // The thresholds of the cells that came later, from a stream of their own.
    const lateRng = new Rng(deriveSeed(seed, 'place-wiring-late'));
    for (const key of DANGER_POPS) {
      const r = net.range(key);
      for (let i = 0; i < r.n; i++) net.bias[r.start + i] = lateRng.uniform(-SENSE_SPREAD, SENSE_SPREAD);
    }
    for (const key of FOOD_POPS) {
      const r = net.range(key);
      for (let i = 0; i < r.n; i++) net.bias[r.start + i] = lateRng.uniform(-SENSE_SPREAD, SENSE_SPREAD);
    }
    const novelRng = new Rng(deriveSeed(seed, 'place-wiring-novel'));
    for (const key of NOVEL_POPS) {
      const r = net.range(key);
      for (let i = 0; i < r.n; i++) net.bias[r.start + i] = novelRng.uniform(-SENSE_SPREAD, SENSE_SPREAD);
    }
    const memRng = new Rng(deriveSeed(seed, 'place-wiring-mem'));
    for (const key of MEM_POPS) {
      const r = net.range(key);
      for (let i = 0; i < r.n; i++) net.bias[r.start + i] = memRng.uniform(-SENSE_SPREAD, SENSE_SPREAD);
    }
    const group = (key: string): { start: number; n: number; slot: number; maxBias: number } => {
      const r = net.range(key);
      let maxBias = -1;
      for (let i = 0; i < r.n; i++) maxBias = Math.max(maxBias, net.bias[r.start + i] as number);
      return { start: r.start, n: r.n, slot: net.popSlot(key), maxBias };
    };
    this.see = group('SEE');
    this.brd = group('BRD');
    this.cmp = group('CMP');
    this.go = net.range('GO');
    this.da = net.range('DA');
    this.daSlot = net.popSlot('DA');
    this.here = group('HERE');
    this.thr = group('THR');
    this.alm = group('ALM');
    this.hun = group('HUN');
    this.thi = group('THI');
    this.yem = group('YEM');
    this.su = group('SU');
    this.yns = group('YNS');
    this.amg = group('AMG');
    this.yer = group('YER');
    this.sub = group('SUB');
    this.yeb = group('YEB');
    this.sua = group('SUA');
    this.yea = group('YEA');
    this.bur = group('BUR');
    // Silent until the bird is startled, or sees something new.
    for (const key of DANGER_POPS) net.setDormant(net.popSlot(key), true);
    for (const key of NOVEL_POPS) net.setDormant(net.popSlot(key), true);
    let synapses = 0;
    for (const p of projs) synapses += net.synapses(p.key);
    this.synapseCount = synapses;
    this.noiseSd = NOISE * (NOISE_CALM + 2 * (1 - NOISE_CALM) * clamp01(traits.impulsivity));

    let rng = new Rng(deriveSeed(seed, 'place'));
    const fits = (a: unknown): a is number[] => Array.isArray(a) && a.length === FIELDS && a.every((x) => typeof x === 'number' && Number.isFinite(x));
    const whole = (x: unknown): x is number => typeof x === 'number' && Number.isInteger(x) && x >= 0;
    const fieldOr = (x: unknown): number => (typeof x === 'number' && Number.isInteger(x) && x >= 0 && x < FIELDS ? x : -1);
    // A save from before the food cells existed has no learned contacts for them: they start as wired (silent).
    const weights = saved && saved.weights && typeof saved.weights === 'object' ? { ...saved.weights } : null;
    if (weights) for (const key of Object.values(MEMORY)) if (!(key in weights)) weights[key] = Array.from(net.weights(key));
    if (saved && Array.isArray(saved.rng) && fits(saved.tired) && fits(saved.noise) && net.importWeights(weights, Object.values(PLACE_MEMORY))) {
      rng = new Rng(saved.rng);
      this.lastMs = typeof saved.lastMs === 'number' && Number.isFinite(saved.lastMs) ? saved.lastMs : Number.NaN;
      for (let f = 0; f < FIELDS; f++) {
        this.tired[f] = saved.tired[f] as number;
        this.noise[f] = saved.noise[f] as number;
      }
      this.goalIdx = fieldOr(saved.goal);
      this.known = fits(saved.known) ? saved.known.map(clamp01) : null;
      this.familiar = fits(saved.familiar) ? saved.familiar.map(clamp01) : null;
      if (fits(saved.amg)) for (let f = 0; f < FIELDS; f++) this.amgFiring[f] = clamp01(saved.amg[f] as number);
      // A save from before the cells of where the bird is (schema 19, 23 Dec 2026), or a broken
      // value: they read as silent until the next episode that is not a race.
      this.hereFiring = typeof saved.here === 'number' && Number.isFinite(saved.here) ? clamp01(saved.here) : 0;
      // A save from before the field (17 Dec 2026): `known` last took in what was seen at the last episode.
      this.seenMs = typeof saved.seenMs === 'number' && Number.isFinite(saved.seenMs) ? saved.seenMs : this.lastMs;
      const last = saved.last;
      if (last && whole(last.outcomes) && whole(last.episodes) && whole(last.count)) {
        this.leaderIdx = fieldOr(last.leader);
        this.leaderCount = last.count;
        this.clear = last.clear === true && this.leaderIdx >= 0;
        this.birdSeen = fieldOr(last.birdSeen);
        this.lastReward = typeof last.reward === 'number' && Number.isFinite(last.reward) ? last.reward : 0;
        this.outcomes = last.outcomes;
        this.episodes = last.episodes;
        // Saves from before the danger cells existed have neither: no startle has sent the bird anywhere yet.
        this.escapes = whole(last.escapes) ? last.escapes : 0;
        this.lastEscape = fieldOr(last.escape);
      }
    }
    this.rng = rng;
    // What the reward cells do when nothing happens: the level a burst is measured against.
    this.daTonicSpikes = this.restingReward();
  }

  /**
   * One choice: the fields race. Returns the field whose GO group came out clearly on top and
   * in which the eyes see room to stand, or -1: then the bird goes nowhere.
   */
  choose(signals: PlaceSignals, simTimeMs: number): number {
    const net = this.net;
    // What the eyes teach the "water (food) was here" cells reaches the place cells' contacts onto
    // them that were active together in this choice; no other synapse learns in it.
    net.tagging = true;
    net.tagOnly = PLACE_MEMORY_KEYS;
    net.clearEligibility(PLACE_MEMORY_KEYS);
    this.racing = true;
    this.episode(signals, simTimeMs, -1, null, null);
    this.racing = false;
    this.teachPlaces(signals);
    net.clearEligibility(PLACE_MEMORY_KEYS);
    net.tagOnly = null;
    net.tagging = false;
    const f = this.clear && (signals.stand[this.leaderIdx] ?? 0) > 0 ? this.leaderIdx : -1;
    this.goalIdx = f;
    // The burst that won the race leaves its group adapted.
    if (f >= 0) this.tired[f] = (this.tired[f] as number) + TIRE_VISIT * (TIRE_MAX - (this.tired[f] as number));
    return f;
  }

  /**
   * The moment of a startle: the same race as a choice, with the cells of where the bird is,
   * the danger cells and the alarm cells awake.
   *
   * escape(signals, threat, alarm, simTimeMs, open):
   * - `signals`: what the eyes see of the room (world/sight.ts lookAround).
   * - `threat`: the level of change the tectum last saw in the direction of each field (0..1 per
   *   field, world/sight.ts fieldThreat; null: none seen).
   * - `alarm`: how strong the startle was (0..1).
   * - `open`: how much of each field's room to stand lies open to the bird, the share of the
   *   field's places to stand to which a flight from where the bird is can get (0..1 per field,
   *   world/sight.ts fieldReach; null: every way counts as open). In this race the sight cells of
   *   a field get its room to stand times that share; a share that is not a number counts as 0.
   *   A field whose ways are all closed drives nothing and can only lose.
   *
   * Returns the field whose GO group came out clearly on top and in which the eyes see room to
   * stand that lies open, or -1: then the race sent the bird nowhere. Where it flees to becomes
   * the goal; an escape teaches the circuit nothing (it is never followed by `arrive`).
   */
  escape(signals: PlaceSignals, threat: ArrayLike<number> | null, alarm: number, simTimeMs: number, open: ArrayLike<number> | null = null): number {
    const net = this.net;
    net.tagging = false;
    // The room to stand the eyes see lying open: that is what the sight cells carry in this race.
    const seen: PlaceSignals = open === null ? signals : { ...signals, stand: signals.stand.map((s, f) => s * openShare(open[f])) };
    // A race like any other, so the cells of the place the bird is in sleep through it (`racing`,
    // 23 Dec 2026): awake, they drove the startled bird to the field it was standing in, which is
    // the one field a flight must not end in (measured: 598 of 900 startles of three individuals
    // ended in their own column, where none may; see TEST-SONUCLARI).
    this.racing = true;
    this.episode(seen, simTimeMs, -1, null, { threat, alarm });
    this.racing = false;
    for (const slot of [this.here.slot, this.thr.slot, this.alm.slot]) net.setDormant(slot, true);
    const f = this.clear && (seen.stand[this.leaderIdx] ?? 0) > 0 ? this.leaderIdx : -1;
    this.goalIdx = f;
    this.lastEscape = f;
    // Unlike the burst that wins a choice, the burst that wins an escape leaves its group
    // unadapted: it is fired in the alarm of a startle, whose arousal holds back the slow
    // adaptation current. So a bird that is startled again soon is not driven from its refuge
    // by having just fled there; the place it fled to is no less a refuge (spec amendment A5;
    // measured: with the adaptation, races 10 s apart stayed undecided in 12-27%, without it
    // in 0.3%).
    if (f >= 0) this.escapes += 1;
    return f;
  }

  /**
   * On the way, while the eyes see it closed (§157–§159): the same race as a choice, run again from
   * the eyes alone. The sight cells of each field get its room to stand times the share of it that lies
   * open from where the body is now (`open`, world/sight.ts fieldReach, optics; as in `escape`), and so do
   * the cells that see food and water. No
   * drive holds the field the bird heads to (§159; with `ONGOING` on it, a field with no open way won
   * every race and the bird stayed held, notes §17b): where the way stays open, that field wins again
   * from what the eyes see. Returns the field that came out clearly on top with open room to stand, or
   * -1; a field that wins becomes the goal. Every burst that wins adapts its group, as in a choice.
   *
   * `unfooted`: the body is held where it is and its feet carry nothing. The alarm cells carry that, whole, and
   * excite every GO group alike: a sated, calm bird's race among places it knows comes out with no group firing
   * at all, which is staying where it is, and there is nothing here to stay on (23 Dec 2026: 40 s so in the air).
   */
  reconsider(signals: PlaceSignals, open: ArrayLike<number>, simTimeMs: number, unfooted = false): number {
    this.net.tagging = false;
    const lying = (seen: readonly number[]): number[] => seen.map((s, f) => s * openShare(open[f]));
    const seen: PlaceSignals = { ...signals, stand: lying(signals.stand) };
    // The food and the water seen, too: of a bowl no way leads to there is nothing to be had (23 Dec 2026). Before, a
    // field with a bowl and no open way won race after race and the bird stayed held in the air, 40 s at the longest.
    if (signals.food) seen.food = lying(signals.food);
    if (signals.water) seen.water = lying(signals.water);
    this.racing = true;
    this.unfooted = unfooted;
    this.episode(seen, simTimeMs, -1, null, null);
    this.unfooted = false;
    if (unfooted) this.net.setDormant(this.alm.slot, true);
    this.racing = false;
    // The burst that won the race leaves its group adapted, whether or not the eyes see room open there
    // and whether or not it is the field the bird already heads to: the cells fired all the same.
    const won = this.clear ? this.leaderIdx : -1;
    if (won >= 0) this.tired[won] = (this.tired[won] as number) + TIRE_VISIT * (TIRE_MAX - (this.tired[won] as number));
    const f = won >= 0 && (seen.stand[won] ?? 0) > 0 ? won : -1;
    if (f >= 0) this.goalIdx = f;
    return f;
  }

  /** The field the bird is on its way to (-1: none). */
  get goal(): number {
    return this.goalIdx;
  }

  /** The way was given up: there is nothing to arrive at. */
  forget(): void {
    this.goalIdx = -1;
  }

  /**
   * The bird has arrived where it was heading. The reward cells answer the nearness of another
   * bird (`company`, 0..1), the more the higher the bird's social need; the synapses onto the
   * GO group of this place that are active now grow with a burst. Returns the reward signal
   * (relative to the resting discharge).
   */
  arrive(signals: PlaceSignals, socialNeed: number, company: number, simTimeMs: number): number {
    const goal = this.goalIdx;
    this.goalIdx = -1;
    if (goal < 0 || signals.here !== goal) return 0;
    const net = this.net;
    net.tagging = true;
    net.clearEligibility();
    const spikes = this.episode(signals, simTimeMs, goal, { need: clamp01(socialNeed), company: clamp01(company) }, null);
    this.lastReward = this.daTonicSpikes > 0 ? (spikes - this.daTonicSpikes) / this.daTonicSpikes : 0;
    // The reward of arriving reaches the synapses of the sight of the room and of the other bird;
    // the learned place of food and water answers the taste (`fed`).
    net.reinforce(this.lastReward, (key) => !isMemory(key));
    net.clearEligibility();
    net.tagging = false;
    this.outcomes += 1;
    return this.lastReward;
  }

  /**
   * What a bite or a sip did, where the bird is now (`signals.here`): `reward` is the decision
   * circuit's reward signal at it (its surprise: > 0 a burst, < 0 a pause, as for an empty bowl).
   * It reaches the learned contacts of the hunger cells (`kind` 'food') or the thirst cells
   * ('water') onto the GO groups, in the moment the bird lives through here: those of the field
   * that fires together with the need grow with a burst and shrink with a pause.
   */
  fed(signals: PlaceSignals, kind: 'food' | 'water', reward: number, simTimeMs: number): void {
    if (!Number.isFinite(reward) || reward === 0 || signals.here < 0 || signals.here >= FIELDS) return;
    const net = this.net;
    net.tagging = true;
    net.clearEligibility();
    this.episode(signals, simTimeMs, signals.here, null, null);
    const key = `${MEMORY[kind]}+`;
    net.reinforce(reward, (k) => k === key);
    net.clearEligibility();
    net.tagging = false;
  }

  /**
   * Sets what the cells of food and water get in an episode: the hunger and the thirst cells
   * their need (as the decision circuit's hunger and thirst cells do), the YEM and SU cells of
   * each field what the eyes see there. Each fed sense group starts somewhere in its cycle.
   */
  private feedFood(signals: PlaceSignals): void {
    const net = this.net;
    const ext = net.ext;
    const v = net.v;
    // Two inputs add up on these cells: the body's need (as on the decision circuit's hunger and
    // thirst cells) and the top-down drive of the channel that set out for food (water).
    const unit = (y: number | undefined): number => (typeof y === 'number' && Number.isFinite(y) ? clamp01(y) : 0);
    const need = (g: { maxBias: number }, level: number | undefined, at: number, gain: number, seek: number | undefined): number => {
      const body = Math.max(0, 1 - g.maxBias + gain * (unit(level) - at));
      const current = Math.min(SENSE_MAX, body + W_SEEK * unit(seek));
      return current + g.maxBias <= 1 ? 0 : current;
    };
    for (const [g, current] of [
      [this.hun, need(this.hun, signals.hunger, HUNGER_AT, HUNGER_GAIN, signals.seekFood)],
      [this.thi, need(this.thi, signals.thirst, THIRST_AT, THIRST_GAIN, signals.seekWater)],
    ] as const) {
      for (let i = 0; i < g.n; i++) {
        ext[g.start + i] = current;
        v[g.start + i] = current > 0 ? (START_RAMP * (i + 0.5)) / g.n : 0;
      }
      // Cells that get nothing at all fire nothing: they need not be stepped.
      net.setDormant(g.slot, current <= 0);
    }
    for (const [g, seen] of [
      [this.yem, signals.food],
      [this.su, signals.water],
    ] as const) {
      let most = 0;
      for (let f = 0; f < FIELDS; f++) {
        const level = seen && Number.isFinite(seen[f]) ? clamp01(seen[f] as number) : 0;
        if (level > most) most = level;
        for (let i = 0; i < N; i++) {
          ext[g.start + f * N + i] = FOOD_SEE * level;
          v[g.start + f * N + i] = 0;
        }
      }
      // With the need cells silent these get only what the eyes see; below their threshold they
      // fire nothing and need not be stepped (23 Dec 2026).
      const need = g === this.yem ? this.hun : this.thi;
      net.setDormant(g.slot, net.isDormant(need.slot) && FOOD_SEE * most + g.maxBias < 1);
    }
  }

  /**
   * Where a bowl was (22 Dec 2026, §22.23). The place cells of every field get the map current;
   * the SUB (YEB) cells of a field the eyes' teaching current while water (food) is seen in a bowl
   * the beak reaches from there. They are awake only in the races of a choice and of reconsidering
   * on the way; in a startle, an arrival and after a bite or a sip they stay silent and draw nothing.
   */
  private feedPlaces(signals: PlaceSignals, awake: boolean): void {
    const net = this.net;
    for (const g of [this.yer, this.sub, this.yeb]) net.setDormant(g.slot, !awake);
    // Memory alone is below the threshold of the cells that need it together with the thirst (hunger)
    // (`place.mem.w.recall`): with the need cells silent they fire nothing and need not be stepped (23 Dec 2026).
    net.setDormant(this.sua.slot, !awake || net.isDormant(this.thi.slot));
    net.setDormant(this.yea.slot, !awake || net.isDormant(this.hun.slot));
    if (!awake) return;
    const ext = net.ext;
    const v = net.v;
    for (const [g, current] of [
      [this.yer, () => MAP_CURRENT],
      [this.sub, (f: number) => ((signals.water?.[f] ?? 0) > 0 ? MEM_SEE : 0)],
      [this.yeb, (f: number) => ((signals.food?.[f] ?? 0) > 0 ? MEM_SEE : 0)],
      [this.sua, () => 0],
      [this.yea, () => 0],
    ] as const) {
      for (let f = 0; f < FIELDS; f++) {
        const c = current(f);
        for (let i = 0; i < N; i++) {
          ext[g.start + f * N + i] = c;
          v[g.start + f * N + i] = c > 0 ? (START_RAMP * (i + 0.5)) / N : 0;
        }
      }
    }
  }

  /**
   * What the eyes teach each "water (food) was here" cell after a choice: +1 in a field from which
   * water (food) is seen in a bowl the beak reaches, -1 in a field from which the eyes see that no
   * bowl of that kind is reached (all of where one would hang in sight, none there), nothing
   * elsewhere: a place not seen teaches nothing (net.teach).
   */
  /**
   * The cells of the field the bird is in (23 Dec 2026): they fire while it is there, so the place
   * cells of that field fire with them (`place.w.here.go`). In a race (`racing`) the group sleeps:
   * the race that picks where to go next must not be pulled towards where the bird already is.
   * How strongly they answer is not read here; whoever asks reads it (`hereLevel`).
   */
  private feedHere(signals: PlaceSignals): void {
    const net = this.net;
    const here = signals.here;
    const awake = !this.racing && here >= 0 && here < FIELDS;
    net.setDormant(this.bur.slot, !awake);
    if (!awake) return;
    const current = this.senseCurrent(1, this.bur.maxBias);
    const ext = net.ext;
    const v = net.v;
    for (let f = 0; f < FIELDS; f++) {
      const c = f === here ? current : 0;
      for (let i = 0; i < N; i++) {
        ext[this.bur.start + f * N + i] = c;
        v[this.bur.start + f * N + i] = c > 0 ? (START_RAMP * (i + 0.5)) / N : 0;
      }
    }
  }

  private teachPlaces(signals: PlaceSignals): void {
    for (const [kind, g, seen, gone] of [
      ['water', this.sub, signals.water, signals.waterGone],
      ['food', this.yeb, signals.food, signals.foodGone],
    ] as const) {
      this.net.teach(PLACE_MEMORY[kind], (cell) => {
        const f = Math.floor((cell - g.start) / N);
        if ((seen?.[f] ?? 0) > 0) return 1;
        return (gone?.[f] ?? 0) > 0 ? -1 : 0;
      });
    }
  }

  /**
   * What is new among the things seen (`things`, `bird`): how far what is seen in each field
   * exceeds how tired the YNS input synapse of that field is. The synapse then tires toward what
   * is seen now (over `dtS`, the time since the last episode, as before 17 Dec 2026) and recovers
   * while nothing is seen there. The first look of a brain takes what it sees as known.
   */
  private takeIn(signals: Pick<PlaceSignals, 'things' | 'bird'>, simTimeMs: number, dtS: number): number[] {
    const seenNow = new Array<number>(FIELDS).fill(0);
    for (let f = 0; f < FIELDS; f++) {
      const t = signals.things?.[f] ?? 0;
      const b = signals.bird[f] ?? 0;
      seenNow[f] = clamp01(Math.max(Number.isFinite(t) ? t : 0, Number.isFinite(b) ? b : 0));
    }
    this.seenMs = simTimeMs;
    if (this.known === null) this.known = seenNow.slice();
    const known = this.known;
    const novel = new Array<number>(FIELDS).fill(0);
    for (let f = 0; f < FIELDS; f++) {
      const k = known[f] as number;
      const seen = seenNow[f] as number;
      novel[f] = Math.max(0, seen - k);
      if (dtS > 0) known[f] = seen + (k - seen) * Math.exp(-dtS / (seen > k ? KNOW_TAU_S : FORGET_TAU_S));
    }
    return novel;
  }

  /** How strongly each field's AMG group fired since the counts were cleared (`fired` false: silent). */
  private readAmg(fired: boolean): void {
    const net = this.net;
    for (let f = 0; f < FIELDS; f++) {
      let c = 0;
      if (fired) for (let i = 0; i < N; i++) c += net.cellCount[this.amg.start + f * N + i] as number;
      this.amgFiring[f] = Math.min(1, c / (N * this.fullRate * EPISODE_MS));
    }
  }

  /** The current the YNS cells of each field got at the last `feedNovelCells(novel)`. */
  private readonly ynsCurrent: number[] = new Array<number>(FIELDS).fill(0);

  /**
   * Sets what the YNS cells of each field get (how new the thing seen there is), each fed group
   * somewhere in its cycle. Returns whether any of them could fire; when none can, the AMG cells
   * are silent (`amgFiring` 0). `null`: the currents set last, again.
   */
  private feedNovelCells(novel: readonly number[] | null): boolean {
    const net = this.net;
    const ext = net.ext;
    const v = net.v;
    let any = false;
    for (let f = 0; f < FIELDS; f++) {
      const current = novel === null ? (this.ynsCurrent[f] as number) : this.senseCurrent(novel[f] ?? 0, this.yns.maxBias);
      this.ynsCurrent[f] = current;
      if (current > 0) any = true;
      for (let i = 0; i < N; i++) {
        const k = this.yns.start + f * N + i;
        ext[k] = current;
        v[k] = current > 0 ? (START_RAMP * (i + 0.5)) / N : 0;
      }
    }
    if (!any) this.amgFiring.fill(0);
    return any;
  }

  /**
   * Sets what the YNS cells of each field get (how new the thing seen there is) and, when any of
   * them gets something, wakes them, the AMG cells and the danger cells, which then get nothing
   * but what the AMG cells give them. Returns whether they were woken.
   */
  private feedNovel(novel: readonly number[]): boolean {
    const net = this.net;
    const ext = net.ext;
    const v = net.v;
    if (!this.feedNovelCells(novel)) return false;
    for (const g of [this.amg, { start: this.thr.start, n: N * FIELDS }]) {
      for (let i = 0; i < g.n; i++) {
        ext[g.start + i] = 0;
        v[g.start + i] = 0;
      }
    }
    for (const slot of [this.yns.slot, this.amg.slot, this.thr.slot]) net.setDormant(slot, false);
    return true;
  }

  /**
   * How strongly the AMG cells of field `f` fired in the last episode, 0..1: what is new there
   * as the amygdala-like cells took it. -1 or out of range: 0.
   */
  wary(f: number): number {
    return f >= 0 && f < FIELDS ? (this.amgFiring[f] as number) : 0;
  }

  /**
   * How strongly the place cells of where the bird is answered in the last episode that was not a
   * race, 0..1: full when they fired as hard as a field that wins a race (`place.boundSpikes` per
   * cell), 0 when they stayed silent. It is kept in a save (schema 19, 23 Dec 2026), as the firing
   * of the amygdala-like cells is: the decision circuit's YER cells read it until the next episode
   * that is not a race, which can be minutes of flying away, so a bird that is loaded in the middle
   * of a way must go on with the reading it had. While it was not kept, the same bird saved and
   * loaded chose otherwise than the one that was never saved (TEST-SONUCLARI §257).
   */
  get hereLevel(): number {
    return this.hereFiring;
  }

  /**
   * The strongest firing of the AMG groups round field `here` in the last episode, 0..1: the
   * fields of its column and of the columns beside it (`escape.surroundCols`), at every height,
   * the receptive field the danger cells have round the bird. -1 (in the air): 0.
   */
  waryNear(here: number): number {
    if (here < 0 || here >= FIELDS) return 0;
    const col = here % COLS;
    let most = 0;
    for (let f = 0; f < FIELDS; f++) if (Math.abs((f % COLS) - col) <= SURROUND_COLS) most = Math.max(most, this.amgFiring[f] as number);
    return most;
  }

  /** Spikes of the undisturbed reward cells in the counted part of an episode. */
  private restingReward(): number {
    const net = this.net;
    net.resetFast();
    net.ext.fill(0);
    for (const slot of [this.see.slot, this.brd.slot, this.cmp.slot, net.popSlot('GO'), net.popSlot('GI')]) net.setDormant(slot, true);
    net.setDormant(this.daSlot, false);
    for (let i = 0; i < this.da.n; i++) net.ext[this.da.start + i] = DA_TONIC;
    let spikes = 0;
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.rng, 0);
      if (t >= READ_FROM_MS) spikes += net.now[this.daSlot] as number;
    }
    for (const slot of [net.popSlot('GO'), net.popSlot('GI')]) net.setDormant(slot, false);
    return spikes;
  }

  /** Current of the cells of a sense group at a signal level; 0 when none of them could fire. */
  private senseCurrent(level: number, maxBias: number): number {
    const current = Math.min(SENSE_MAX, 1 - maxBias + SEE_GAIN * (clamp01(level) - SEE_AT));
    return current + maxBias <= 1 ? 0 : current;
  }

  /**
   * Current of a field's danger cells at the level of change seen in its direction (0..1),
   * transduced linearly: at `escape.threatAt` it just reaches the threshold of the most excitable
   * of them, at 1 it is the full current of a sense cell. A fainter change (the pale change in
   * every direction that any movement leaves in the tectum) fires none of them: 0.
   */
  private dangerCurrent(level: number): number {
    const seen = Number.isFinite(level) ? clamp01(level) : 0;
    const maxBias = this.thr.maxBias;
    const current = 1 - maxBias + ((SENSE_MAX - 1 + maxBias) * (seen - THREAT_AT)) / (1 - THREAT_AT);
    return current + maxBias <= 1 ? 0 : current;
  }

  /**
   * Wakes the cells of the moment of a startle and sets what they get: the cells of the column
   * the bird is in (none in the air), the danger cells of each field with the change seen in its
   * direction, the alarm cells with the strength of the startle. Each starts somewhere in its
   * cycle, as the senses do.
   */
  private wakeDanger(signals: PlaceSignals, danger: { threat: ArrayLike<number> | null; alarm: number }): void {
    const net = this.net;
    const ext = net.ext;
    const v = net.v;
    const col = signals.here >= 0 ? signals.here % COLS : -1;
    const hereCurrent = this.senseCurrent(1, this.here.maxBias);
    for (let c = 0; c < COLS; c++) {
      for (let i = 0; i < N; i++) {
        const k = this.here.start + c * N + i;
        ext[k] = c === col ? hereCurrent : 0;
        v[k] = c === col ? (START_RAMP * (i + 0.5)) / N : 0;
      }
    }
    let seen = false;
    for (let f = 0; f < FIELDS; f++) {
      const current = this.dangerCurrent(danger.threat ? (danger.threat[f] ?? 0) : 0);
      if (current > 0) seen = true;
      // As for every sense group: the cells that see change in their field's direction are met
      // somewhere in their cycle; the others start at rest. What the cells of where the bird is
      // give them arrives through the HERE>THR synapses during the race, not here.
      for (let i = 0; i < N; i++) {
        const k = this.thr.start + f * N + i;
        ext[k] = current;
        v[k] = current > 0 ? (START_RAMP * (i + 0.5)) / N : 0;
      }
    }
    this.wakeAlarm(danger.alarm);
    net.setDormant(this.here.slot, col < 0);
    net.setDormant(this.thr.slot, col < 0 && !seen);
  }

  /** Sets what the alarm cells get, `level` 0..1; they excite every GO group alike. */
  private wakeAlarm(level: number): void {
    const { ext, v } = this.net;
    const alarmCurrent = this.senseCurrent(Number.isFinite(level) ? level : 0, this.alm.maxBias);
    for (let i = 0; i < this.alm.n; i++) {
      ext[this.alm.start + i] = alarmCurrent;
      v[this.alm.start + i] = alarmCurrent > 0 ? (START_RAMP * (i + 0.5)) / this.alm.n : 0;
    }
    this.net.setDormant(this.alm.slot, alarmCurrent <= 0);
  }

  private episode(
    signals: PlaceSignals,
    simTimeMs: number,
    sustain: number,
    outcome: { need: number; company: number } | null,
    danger: { threat: ArrayLike<number> | null; alarm: number } | null,
  ): number {
    const net = this.net;
    const ext = net.ext;
    const v = net.v;
    this.episodes += 1;
    // The time since the last episode: the background input wanders, the group of the place the
    // bird is at adapts, the others recover, the learned weights drift home.
    const dtS = Number.isFinite(this.lastMs) ? Math.max(0, (simTimeMs - this.lastMs) / 1000) : -1;
    this.lastMs = simTimeMs;
    const keepNoise = dtS < 0 ? 0 : Math.exp(-dtS / NOISE_TAU_S);
    const fresh = Math.sqrt(1 - keepNoise * keepNoise);
    const keepTired = dtS < 0 ? 1 : Math.exp(-dtS / TIRE_TAU_S);
    for (let f = 0; f < FIELDS; f++) {
      this.noise[f] = (this.noise[f] as number) * keepNoise + (fresh > 0 ? fresh * this.rng.normal(0, 1) : 0);
      const target = f === signals.here ? TIRE_MAX : 0;
      this.tired[f] = target + ((this.tired[f] as number) - target) * keepTired;
    }
    if (dtS > 0) {
      this.driftDebtMs += dtS * 1000;
      if (this.driftDebtMs >= DRIFT_STEP_MS || outcome !== null) this.settleDrift();
    }

    // The slow adaptation of the sight cells to the room to stand of their field. In the alarm of
    // an escape what is new counts for nothing, and the sight there (only the open ways) is not
    // what the cells get used to.
    const novel = new Array<number>(FIELDS).fill(0);
    if (danger === null) {
      if (this.familiar === null) this.familiar = signals.stand.map((s) => clamp01(Number.isFinite(s) ? s : 0)).concat(new Array<number>(Math.max(0, FIELDS - signals.stand.length)).fill(0)).slice(0, FIELDS);
      const fam = this.familiar;
      const keep = dtS > 0 ? Math.exp(-dtS / NOVELTY_TAU_S) : 1;
      for (let f = 0; f < FIELDS; f++) {
        const s = clamp01(Number.isFinite(signals.stand[f]) ? (signals.stand[f] as number) : 0);
        novel[f] = Math.max(0, s - (fam[f] as number));
        fam[f] = s + ((fam[f] as number) - s) * keep;
      }
    }

    const novelThing = danger === null ? this.takeIn(signals, simTimeMs, dtS) : new Array<number>(FIELDS).fill(0);

    // Listlessness takes from the resting drive of every GO group alike.
    const ill = typeof signals.lethargy === 'number' && Number.isFinite(signals.lethargy) ? clamp01(signals.lethargy) : 0;
    const listless = W_ILL * Math.max(0, (ill - ILL_AT) / (1 - ILL_AT));
    net.resetFast();
    for (let f = 0; f < FIELDS; f++) {
      const stand = signals.stand[f] ?? 0;
      const seeCurrent = this.senseCurrent(stand > 0 ? Math.min(1, stand + NOVELTY_GAIN * (novel[f] as number)) : stand, this.see.maxBias);
      const go = REST_CURRENT + (f === sustain ? ONGOING : 0) - (this.tired[f] as number) - listless + this.noiseSd * (this.noise[f] as number);
      for (let i = 0; i < N; i++) {
        const k = f * N + i;
        ext[this.see.start + k] = seeCurrent;
        ext[this.go.start + k] = go;
        // The cells are always on; the episode only looks in on them, each somewhere in its cycle.
        v[this.go.start + k] = GO_START * this.rng.next();
        v[this.see.start + k] = seeCurrent > 0 ? (START_RAMP * (i + 0.5)) / N : 0;
      }
    }
    let anyBird = false;
    this.birdSeen = -1;
    for (let c = 0; c < COLS; c++) {
      let seen = 0;
      for (let l = 0; l < LEVELS; l++) {
        if ((signals.bird[l * COLS + c] ?? 0) <= seen) continue;
        seen = signals.bird[l * COLS + c] as number;
        this.birdSeen = l * COLS + c;
      }
      const birdCurrent = this.senseCurrent(seen, this.brd.maxBias);
      if (birdCurrent > 0) anyBird = true;
      for (let i = 0; i < N; i++) {
        ext[this.brd.start + c * N + i] = birdCurrent;
        v[this.brd.start + c * N + i] = birdCurrent > 0 ? (START_RAMP * (i + 0.5)) / N : 0;
      }
    }
    net.setDormant(this.see.slot, false);
    net.setDormant(this.brd.slot, !anyBird);
    // Only an arrival is read off the reward cells. The need reaches them directly: the lonelier
    // the bird, the more company is worth.
    const companyCurrent = outcome === null ? 0 : this.senseCurrent(outcome.company, this.cmp.maxBias);
    net.setDormant(this.cmp.slot, companyCurrent <= 0);
    net.setDormant(this.daSlot, outcome === null);
    for (let i = 0; i < this.cmp.n; i++) {
      ext[this.cmp.start + i] = companyCurrent;
      v[this.cmp.start + i] = companyCurrent > 0 ? (START_RAMP * (i + 0.5)) / this.cmp.n : 0;
    }
    if (outcome !== null) {
      const need = companyCurrent > 0 ? outcome.need : 0;
      for (let i = 0; i < this.da.n; i++) ext[this.da.start + i] = DA_TONIC + NEED_TO_DA * need;
    }
    // The cells of the moment of a startle; in every other episode they stay silent.
    if (danger !== null) this.wakeDanger(signals, danger);
    this.feedFood(signals);
    this.feedPlaces(signals, this.racing);
    this.feedHere(signals);
    const novelSeen = danger === null && this.feedNovel(novelThing);
    if (this.unfooted) this.wakeAlarm(1);
    // In a startle the race is read on until one group leads alone: two groups reaching the
    // count in the same millisecond is an artefact of counting in whole milliseconds.
    const tiesGoOn = danger !== null;

    let daSpikes = 0;
    let best = -1;
    let bestCount = 0;
    let tied = false;
    let decided = false;
    net.clearCounts();
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.rng, 0);
      if (outcome !== null) {
        if (t >= READ_FROM_MS) daSpikes += net.now[this.daSlot] as number;
        continue;
      }
      if (decided) continue;
      // The race is over the moment a group has fired the set number of spikes.
      for (let f = 0; f < FIELDS; f++) {
        let c = 0;
        for (let i = 0; i < N; i++) c += net.cellCount[this.go.start + f * N + i] as number;
        this.counts[f] = c;
        if (c > bestCount) {
          bestCount = c;
          best = f;
          tied = false;
        } else if (c === bestCount && c > 0) {
          tied = true;
        }
      }
      if (bestCount >= BOUND && !(tied && tiesGoOn)) decided = true;
      else {
        best = -1;
        bestCount = 0;
        tied = false;
      }
    }
    if (outcome === null) {
      this.leaderIdx = decided ? best : -1;
      this.leaderCount = decided ? bestCount : 0;
      this.clear = decided && !tied;
    }
    // What the place cells of the field the bird is in did in this episode. A place that still
    // answers fires them; one the bird has worn out leaves them nearly silent (the field's own
    // tiredness is taken off the same current). Read by whoever asks; nothing here decides.
    if (!this.racing && signals.here >= 0 && signals.here < FIELDS) {
      let fired = 0;
      for (let i = 0; i < N; i++) fired += net.cellCount[this.go.start + signals.here * N + i] as number;
      this.hereFiring = Math.min(1, fired / (BOUND * N));
    }
    if (danger === null) {
      this.readAmg(novelSeen);
      // Back to silence: the danger cells wake in a choice only for what is new.
      for (const slot of [this.thr.slot, this.yns.slot, this.amg.slot]) net.setDormant(slot, true);
    }
    return daSpikes;
  }

  private settleDrift(): void {
    if (this.driftDebtMs <= 0) return;
    this.net.relax(this.driftDebtMs);
    this.driftDebtMs = 0;
  }

  /** Spikes of each GO group in the counted part of the last episode. */
  spikeCounts(): number[] {
    return this.counts.slice();
  }

  /** Mean weight of the synapses of a projection relative to how they were wired. */
  private gain(key: string): number {
    const w = this.net.weights(key);
    const w0 = this.net.wiredWeights(key);
    let now = 0;
    let then = 0;
    for (let i = 0; i < w.length; i++) {
      now += w[i] as number;
      then += w0[i] as number;
    }
    return then > 0 ? now / then : 1;
  }

  readout(): PlaceReadout {
    return {
      cells: this.net.size,
      synapses: this.synapseCount,
      leader: this.clear ? this.leaderIdx : -1,
      firing: Math.min(1, this.leaderCount / BOUND),
      birdSeen: this.birdSeen,
      gainSee: this.gain('SEE>GO'),
      gainBird: this.gain('BRD>GO'),
      lastReward: this.lastReward,
      outcomes: this.outcomes,
      episodes: this.episodes,
      escape: this.lastEscape,
      escapes: this.escapes,
    };
  }

  exportState(): PlaceState {
    this.settleDrift();
    return {
      lastMs: Number.isFinite(this.lastMs) ? this.lastMs : null,
      tired: this.tired.slice(),
      noise: this.noise.slice(),
      rng: this.rng.getState(),
      weights: this.net.exportWeights(),
      goal: this.goalIdx,
      known: this.known ? this.known.slice() : null,
      amg: this.amgFiring.slice(),
      here: this.hereFiring,
      familiar: this.familiar ? this.familiar.slice() : null,
      seenMs: Number.isFinite(this.seenMs) ? this.seenMs : null,
      fast: null,
      fastMs: null,
      last: {
        leader: this.leaderIdx,
        clear: this.clear,
        count: this.leaderCount,
        reward: this.lastReward,
        outcomes: this.outcomes,
        episodes: this.episodes,
        birdSeen: this.birdSeen,
        escapes: this.escapes,
        escape: this.lastEscape,
      },
    };
  }
}
