/**
 * The bird's neural brain, second part: what to do next.
 *
 * As in the hearing circuit, what is written here is anatomy: which cells sense which state of
 * the body, which action each of them pushes for at hatching, and how those synapses change
 * with what the action leads to. Which action wins at a given moment is decided by the cells.
 *
 *   senses   one small group of cells per body signal (hunger, food in the crop, the stretch of
 *            a full crop, thirst, sleep pressure, wakefulness, darkness, muscle fatigue,
 *            sickness, curiosity, stress, plumage, arousal, the taste in the beak, the
 *            memory of having found a cup empty, the sight of another bird, and the sight of
 *            food or water in a bowl: added 16 Dec 2026, whoever's bowl it is). A cell fires once the signal passes its own
 *            threshold, so the group's firing grows with the signal from the level at which
 *            its most excitable cell starts
 *   ACT      the action channels, one group of cells per thing the bird can set out to do. A
 *            channel excites itself; all of them drive the inhibitory cells GI, which hold all
 *            of them back, so the channels race and one comes out on top
 *   DA       reward cells with a steady resting discharge. Taste while hungry or thirsty makes
 *            them burst, an expected taste that does not come makes them pause
 *   PE       surprise cells (added 11 Dec 2026): like DA, and in addition the action channels
 *            reach them through inhibitory synapses that start silent and grow with every burst
 *            they took part in (shrink with every pause). What the action in progress has
 *            brought before is subtracted: a bite the bird has come to expect bursts them less
 *            and less (a reward prediction error). Their signal is what reaches the senses
 *            (`surprise`); the synapses onto the channels learn from DA, the worth of the bite
 *
 * The synapses from the senses to the channels learn: those that were active together with a
 * channel when a burst came grow, at a pause they shrink (within bounds around the weight they
 * were wired with, to which they slowly return).
 *
 * The same race also ends what the bird is doing: an action is over once its channel falls
 * silent or another channel clearly beats it. A meal goes on while the taste of the last bite
 * holds the eating channel up and ends when the stretch cells of the filling crop silence it;
 * drinking ends when the quench cells do the same to the drinking channel; the bird wakes when
 * its remaining sleep pressure no longer holds the sleep channel up against the wake cells in
 * the light of the morning. Hunger ends the night earlier once it is light; in the dark sleep
 * sustains itself, and the darkness cells hold the sleep channel up and hold eating and drinking
 * back. What ends it at any hour is arousal: the arousal cells silence the sleep channel (24 Dec
 * 2026; until then a startle stronger than a fixed number woke the bird, and arousal hardly did).
 *
 * Time: the circuit is not simulated continuously. Each time the body asks (every few seconds
 * while an action runs, once a minute while the bird sleeps, after every bite and every sip,
 * and whenever an action ends) it lives through one short episode: the senses fire as the body's
 * signals make them, the channels start from rest and race. What carries over between episodes
 * is slow: the learned weights, the slowly wandering background input of each channel, and the
 * slow adaptation of the channel whose action has been going on.
 */
import { wakeThreshold } from '../bio/sleep';
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PlasticSpec, PopSpec, ProjSpec } from './net';

export const CHANNELS = ['perchIdle', 'eat', 'drink', 'rest', 'sleep', 'preen', 'explore'] as const;
export type Channel = (typeof CHANNELS)[number];

export const CHANNEL_TR: Record<Channel, string> = {
  perchIdle: 'çevreyi izleme',
  eat: 'yeme',
  drink: 'içme',
  rest: 'dinlenme',
  sleep: 'uyku',
  preen: 'tüy bakımı',
  explore: 'keşif',
};

export function isChannel(id: string): id is Channel {
  return (CHANNELS as readonly string[]).includes(id);
}

/** What the body tells the circuit, each 0..1. */
export interface DriveSignals {
  hunger: number;
  satiety: number;
  thirst: number;
  sleepPropensity: number;
  darkness: number;
  fatigue: number;
  lethargy: number;
  curiosity: number;
  stress: number;
  /** How strongly the place cells of where the bird is answered in the last episode, 0..1 (place.ts `hereLevel`). */
  placeHere?: number;
  /** 1 - plumage care. */
  plumageNeed: number;
  /** 1 while the bird remembers having found the food (water) cup empty. */
  foodMissing: number;
  waterMissing: number;
  arousal: number;
  /** 1 while another bird is in sight (absent: 0). */
  company?: number;
  /** How much food and how much water the eyes see in the bowls now, 0..1 (world/sight.ts bowlsSeen; absent: 0). */
  foodSeen?: number;
  waterSeen?: number;
  /**
   * How strongly the place circuit's amygdala-like cells round where the bird is fired at its
   * last look, 0..1 (neuro/place.ts `waryNear`; absent: 0): something new is close by.
   */
  wary?: number;
}

/** What an action led to. */
export type Outcome = 'food' | 'water' | 'noFood' | 'noWater';
/** What the bird has in its beak while it is asked whether to go on. */
export type Taste = 'food' | 'water';

/** The individual differences that are wired in. */
export interface DecisionTraits {
  foodMotivation: number;
  exploration: number;
  boldness: number;
  impulsivity: number;
}

interface Sense {
  key: string;
  /** Signal level at which the first cell of the group starts to fire, and current per unit of signal above it. */
  at: number;
  gain: number;
  read(s: DriveSignals, outcome: Outcome | null): number;
  /** Cells that were added to this brain later (see the constructor for what that means). */
  late?: boolean;
  /** The need cells (`NEED`) whose firing sets the gain of this sense (neuromodulation). */
  gainBy?: NeedKey;
  /**
   * Added after every other sense (23 Dec 2026): its cells and its synapses are drawn last of
   * all, so not one synapse that was there before it moves. Such a sense is `late` too.
   */
  last?: boolean;
}

const N_SENSE = P('dec.senseCells');
const N_CHANNEL = P('dec.channelCells');
const N_GI = P('dec.inhCells');
const N_DA = P('dec.daCells');
const SENSE_MAX = P('dec.senseMaxCurrent');
const SENSE_SPREAD = P('dec.senseSpread');
/** Where the cells of an input group start an episode: spread over this share of the way to threshold (`nx.startRamp`). */
const START_RAMP = P('nx.startRamp');
const EPISODE_MS = P('dec.episodeMs');
const READ_FROM_MS = P('dec.readFromMs');
const REST_CURRENT = P('dec.channelRestCurrent');
const MIN_SPIKES = P('dec.minSpikes');
const MARGIN = P('dec.marginSpikes');
const FULL_SPIKES = P('dec.fullSpikes');
const NOISE = P('dec.noise');
const NOISE_CALM = P('dec.noiseCalm');
const NOISE_TAU_S = P('dec.noiseTauS');
const TIRE_TAU_S = P('dec.tireTauMin') * 60;
const TIRE_MAX = P('dec.tirePerS') * TIRE_TAU_S;
const DA_TONIC = P('dec.daTonicCurrent');
const NEED_TO_DA = P('dec.w.need.da');
/** The learned expectation: the channels' inhibitory contacts on the surprise cells. */
const EXPECT = 'ACT>PE';
const isExpect = (key: string): boolean => key.startsWith(EXPECT);
/**
 * The cells that remember an empty bowl (cup) hold back eating (drinking) through inhibitory
 * synapses that learn from the surprise cells (17 Dec 2026): each time the bird finds nothing
 * where it was eating (drinking) while it remembers the bowl empty, the surprise cells pause and
 * these synapses grow; when food (water) comes there after all, they shrink back to their wired
 * weight. Before, their weight was fixed and just balanced the drive of a bird that was still
 * drinking: at any thirst from 0.4 on, it dipped into the dry cup as long as the drinking channel
 * stayed exactly at its fewest spikes.
 */
const NOGO = new Set(['NOF>ACT-', 'NOW>ACT-']);
const isNoGo = (key: string): boolean => NOGO.has(key);
/** Weights drift home in steps of this much time (the drift is far slower). */
const DRIFT_STEP_MS = 60_000;
const EVERY_MS = P('dec.everyS') * 1000;
const EVERY_ASLEEP_MS = P('dec.asleepEveryS') * 1000;
const EVERY_AROUSED_MS = P('dec.arousedEveryS') * 1000;
/** The arousal at which the first of the arousal cells (ARO) fires. */
const AROUSED_AT = P('orient.arousalAt');

/** A sense that is either on or off. */
const flag = (key: string, read: Sense['read']): Sense => ({ key, at: 0.5, gain: 2 * (SENSE_MAX - 1), read });

const SENSES: Sense[] = [
  { key: 'HUN', at: P('eat.startHunger'), gain: P('dec.hungerGain'), read: (s) => s.hunger },
  { key: 'SAT', at: P('eat.resumeSatiety'), gain: P('dec.satietyGain'), read: (s) => s.satiety },
  { key: 'THI', at: P('drink.startThirst'), gain: P('dec.thirstGain'), read: (s) => s.thirst },
  { key: 'SLP', at: P('sleep.onsetPropensity'), gain: P('dec.sleepGain'), read: (s) => s.sleepPropensity },
  { key: 'DRK', at: P('dec.darkAt'), gain: P('dec.darkGain'), read: (s) => s.darkness },
  // Fully active at the fatigue at which the bird has to stop and rest.
  { key: 'FAT', at: P('dec.fatigueAt'), gain: (SENSE_MAX - 1) / (P('fatigue.restThreshold') - P('dec.fatigueAt')), read: (s) => s.fatigue },
  { key: 'ILL', at: P('dec.illAt'), gain: P('dec.illGain'), read: (s) => s.lethargy },
  { key: 'CUR', at: P('dec.curiosityAt'), gain: P('dec.curiosityGain'), read: (s) => s.curiosity },
  { key: 'STR', at: P('dec.stressAt'), gain: P('dec.stressGain'), read: (s) => s.stress },
  { key: 'PLU', at: P('dec.plumageAt'), gain: P('dec.plumageGain'), read: (s) => s.plumageNeed },
  { key: 'ARO', at: P('orient.arousalAt'), gain: P('dec.arousalGain'), read: (s) => s.arousal },
  flag('NOF', (s) => s.foodMissing),
  flag('NOW', (s) => s.waterMissing),
  flag('TF', (_s, o) => (o === 'food' ? 1 : 0)),
  flag('TW', (_s, o) => (o === 'water' ? 1 : 0)),
  flag('OF', (_s, o) => (o === 'noFood' ? 1 : 0)),
  flag('OW', (_s, o) => (o === 'noWater' ? 1 : 0)),
  // Stretch cells of the crop wall: silent until the crop is nearly full, fully active at `eat.stopSatiety`.
  { key: 'FUL', at: P('dec.fullAt'), gain: (SENSE_MAX - 1) / (P('eat.stopSatiety') - P('dec.fullAt')), read: (s) => s.satiety, late: true },
  // Wake cells: they start to fire once the sleep propensity is below the level at which a
  // sleeping bird wakes (0.5 on their own scale), more the further below.
  { key: 'WAK', at: 0.5, gain: P('dec.wakeGain'), read: (s) => 0.5 + wakeThreshold(s.darkness) - s.sleepPropensity, late: true },
  // Quench cells: silent while the bird is thirsty, they start to fire once enough water has
  // been swallowed (thirst below `dec.quenchFrom`) and are fully active at `drink.stopThirst`.
  {
    key: 'QUE',
    at: 1 - P('dec.quenchFrom'),
    gain: (SENSE_MAX - 1) / (P('dec.quenchFrom') - P('drink.stopThirst')),
    read: (s) => 1 - s.thirst,
    late: true,
  },
  // Another bird in sight. Nothing is wired from these cells but the sparse stray connections
  // every sense has; like all of those, they learn.
  { ...flag('BRD', (s) => s.company ?? 0), late: true },
  // Food, water, seen in a bowl (16 Dec 2026). They read what the eyes see. How strongly that
  // reaches them is set by the need cells (ARC for food, SFO for water; since the evening of 16 Dec,
  // before which the code multiplied the sight by the hunger): a bird that needs nothing sees the
  // food and its food cells do not answer, and they answer the more the more its need cells fire.
  { key: 'YEMG', at: 0, gain: P('dec.sightGain'), read: (s) => s.foodSeen ?? 0, late: true, gainBy: 'ARC' },
  { key: 'SUG', at: 0, gain: P('dec.sightGain'), read: (s) => s.waterSeen ?? 0, late: true, gainBy: 'SFO' },
  // What the place circuit's own cells did where the bird is (23 Dec 2026): a place that still
  // answers fires them, a worn-out one leaves them nearly silent. Last of every sense: its cells
  // and its one connection are drawn after everything older, so an older brain keeps every
  // synapse it had (before this it stood between ARO and NOF, which redrew the synapses of
  // twelve older senses onto the channels; see TEST-SONUCLARI).
  { key: 'YER', at: 0, gain: SENSE_MAX - 1, read: (s) => s.placeHere ?? 0, late: true, last: true },
];
/**
 * Need cells of the hypothalamus (16 Dec 2026, evening): hunger cells of the arcuate nucleus
 * (ARC) and thirst cells of the subfornical organ (SFO). They are silent in a sated bird and
 * start to fire at its set point, where the hunger and thirst cells of the senses (HUN, THI)
 * start too, more the greater the need (17 Dec 2026; until then they fired from the smallest need
 * on, and a bird that saw its water drank at thirst 0.06-0.22). SFO thirst cells are activated by
 * hypertonic saline dose-dependently (Zimmerman et al. 2016, Nature 537:680); that they are silent
 * below the set point is an assumption. Their transmitter is not a fast synapse but
 * a modulator that sets the gain of the cells that see food (water): the level it builds up
 * follows their firing over seconds, far longer than an episode, so it is the share of full
 * firing at which they fire steadily at the need of the moment (Livneh et al. 2017, Nature
 * 546:611: in mice, insular responses to food cues are opened by hunger via AgRP neurons; that
 * birds have the same is an assumption).
 */
const NEED = [
  { key: 'ARC', at: P('eat.startHunger'), read: (s: DriveSignals): number => s.hunger },
  { key: 'SFO', at: P('drink.startThirst'), read: (s: DriveSignals): number => s.thirst },
] as const;
type NeedKey = (typeof NEED)[number]['key'];
const NEED_GAIN = P('dec.need.cellGain');
/**
 * Wariness cells (16 Dec 2026, night), after everything else: they get what the place circuit's
 * amygdala-like cells fire round the bird (Saint-Dizier et al. 2009: the arcopallium / posterior
 * pallial amygdala in fear behaviour) and hold back the eating and the drinking channels, so a
 * bird that comes to a bowl with something new by it does not at once eat from it. Their
 * synapses are fixed, wired at hatching; how long the wariness lasts is how long the thing stays
 * new (place.ts).
 */
const WARY_KEY = 'YNK';
const WARY_GAIN = P('dec.waryGain');
/** The senses of seen food and water (a save from before them has none); `YER` follows them. */
const SIGHT_SENSES = 2;
/** Senses added after them: `YER` (23 Dec 2026). A save from before it has none of its spikes. */
const LAST_SENSES = 1;
/**
 * Senses of the moment of an outcome: they reach the reward cells. The taste of food also
 * reaches the eating channel (TASTE below); none of them has learning synapses onto the channels.
 */
const OUTCOME_SENSES = new Set(['TF', 'TW', 'OF', 'OW']);

export const SENSE_TR: Record<string, string> = {
  HUN: 'açlık',
  SAT: 'tokluk',
  THI: 'susuzluk',
  SLP: 'uyku baskısı',
  DRK: 'karanlık',
  FAT: 'kas yorgunluğu',
  ILL: 'halsizlik',
  CUR: 'merak',
  STR: 'stres',
  PLU: 'tüy rahatsızlığı',
  ARO: 'uyarılma',
  NOF: 'yem kabı boştu',
  NOW: 'su kabı boştu',
  TF: 'yem tadı',
  TW: 'su tadı',
  OF: 'beklenen yem yok',
  OW: 'beklenen su yok',
  FUL: 'kursak gerginliği',
  WAK: 'uyanıklık',
  QUE: 'susuzluk dindi',
  BRD: 'öbür kuş görüş alanında',
  YEMG: 'yem görülüyor',
  SUG: 'su görülüyor',
  YER: 'bulunulan yer',
};
export const NEED_TR: Record<NeedKey, string> = { ARC: 'açlık nöronları (arkuat)', SFO: 'susuzluk nöronları (subfornikal organ)' };

/**
 * Innate wiring from the senses to the channels: current delivered when the sense is fully
 * active. `late` marks an excitatory connection that was added to this brain later.
 */
const INNATE: Array<{ sense: string; channel: Channel; current: number; late?: boolean }> = [
  { sense: 'HUN', channel: 'eat', current: P('dec.w.hunger.eat') },
  { sense: 'SAT', channel: 'eat', current: -P('dec.w.satiety.eat') },
  { sense: 'NOF', channel: 'eat', current: -P('dec.w.missing') },
  { sense: 'SAT', channel: 'preen', current: P('dec.w.satiety.preen') },
  { sense: 'THI', channel: 'drink', current: P('dec.w.thirst.drink') },
  { sense: 'NOW', channel: 'drink', current: -P('dec.w.missing') },
  { sense: 'SLP', channel: 'sleep', current: P('dec.w.sleep.sleep') },
  { sense: 'DRK', channel: 'rest', current: P('dec.w.dark.rest') },
  { sense: 'DRK', channel: 'explore', current: -P('dec.w.dark.explore') },
  { sense: 'FAT', channel: 'rest', current: P('dec.w.fatigue.rest') },
  { sense: 'FAT', channel: 'explore', current: -P('dec.w.fatigue.explore') },
  { sense: 'ILL', channel: 'rest', current: P('dec.w.ill.rest') },
  { sense: 'ILL', channel: 'preen', current: -P('dec.w.ill.preen') },
  { sense: 'ILL', channel: 'explore', current: -P('dec.w.ill.explore') },
  // Illness drives sleep too (added later; fixed, drawing nothing).
  { sense: 'ILL', channel: 'sleep', current: P('dec.w.ill.sleep'), late: true },
  { sense: 'CUR', channel: 'explore', current: P('dec.w.curiosity.explore') },
  { sense: 'STR', channel: 'explore', current: -P('dec.w.stress.explore') },
  // A frightened bird does not fall asleep: strain holds the sleep channel back until it has worn off (24 Dec 2026; drawing nothing).
  { sense: 'STR', channel: 'sleep', current: -P('dec.w.stress.sleep') },
  // It watches what is around it instead.
  { sense: 'STR', channel: 'perchIdle', current: P('dec.w.stress.idle'), late: true },
  { sense: 'PLU', channel: 'preen', current: P('dec.w.plumage.preen') },
  { sense: 'ARO', channel: 'perchIdle', current: P('dec.w.arousal.idle') },
  { sense: 'ARO', channel: 'sleep', current: -P('dec.w.arousal.sleep') },
  // A bird does not feed or drink in the dark, and darkness keeps it asleep.
  { sense: 'DRK', channel: 'eat', current: -P('dec.w.dark.eat') },
  { sense: 'DRK', channel: 'drink', current: -P('dec.w.dark.drink') },
  { sense: 'DRK', channel: 'sleep', current: P('dec.w.dark.sleep'), late: true },
  { sense: 'FUL', channel: 'eat', current: -P('dec.w.full.eat') },
  { sense: 'WAK', channel: 'sleep', current: -P('dec.w.wake.sleep') },
  { sense: 'QUE', channel: 'drink', current: -P('dec.w.quench.drink') },
  // The taste of the bite just swallowed: appetite comes with eating.
  { sense: 'TF', channel: 'eat', current: P('dec.w.taste.eat'), late: true },
  // Food seen pushes for eating, water seen for drinking; like every sense's synapses onto the channels, they learn.
  { sense: 'YEMG', channel: 'eat', current: P('dec.w.sight.eat'), late: true },
  { sense: 'SUG', channel: 'drink', current: P('dec.w.sight.drink'), late: true },
  // Where the bird is pushes for exploring (23 Dec 2026; added last, like its cells).
  { sense: 'YER', channel: 'explore', current: P('dec.w.place.explore'), late: true },
];

/** Steady current of each channel on top of the resting current, and while it is the action in progress. */
const TONIC: Record<Channel, number> = {
  perchIdle: P('dec.tonic.idle'),
  eat: 0,
  drink: 0,
  rest: P('dec.tonic.rest'),
  sleep: 0,
  preen: P('dec.tonic.preen'),
  explore: 0,
};
const ONGOING: Record<Channel, number> = {
  perchIdle: P('dec.ongoing.other'),
  eat: P('dec.ongoing.need'),
  drink: P('dec.ongoing.need'),
  rest: P('dec.ongoing.other'),
  sleep: P('dec.ongoing.sleep'),
  preen: P('dec.ongoing.other'),
  explore: P('dec.ongoing.explore'),
};

/** Firing rate (per ms) of a cell held at a constant current; 0 at or below threshold. */
function lifRate(current: number, tauMs: number, refMs: number): number {
  return current > 1 ? 1 / (tauMs * Math.log(current / (current - 1)) + refMs) : 0;
}

export interface DecisionState {
  /** Sim time of the last episode (null: none yet). */
  lastMs: number | null;
  /** Slow adaptation current and slow background input of each channel. */
  tired: number[];
  noise: number[];
  rng: number[];
  weights: Record<string, number[]>;
  /**
   * What the last episode looked like (spikes of each channel and of each sense, who led and
   * whether clearly), the last reward signal, and how many outcomes and episodes this brain
   * has lived. Nothing in here steers the bird; it is what the panel shows.
   */
  last: { counts: number[]; senses: number[]; leader: number; clear: boolean; reward: number; outcomes: number; episodes: number };
}

export interface DecisionReadout {
  cells: number;
  synapses: number;
  /** Channel that fired most in the last episode (null: none fired). */
  leader: Channel | null;
  /** Share of full firing of each channel and of each sense in the last episode, 0..1. */
  channels: number[];
  senses: Array<{ key: string; firing: number }>;
  tired: number[];
  /** Mean weight of all learning synapses relative to how they were wired. */
  gain: number;
  /** The same for the wired-in synapses of hunger onto eating and of thirst onto drinking. */
  gainEat: number;
  gainDrink: number;
  /** Last reward signal: > 0 burst, < 0 pause. */
  lastReward: number;
  /** Last surprise signal (the reward signal less what was expected). */
  lastSurprise: number;
  /** Outcomes the reward cells have answered, and episodes lived, in this brain's life. */
  outcomes: number;
  episodes: number;
}

const clamp01 = (x: number): number => (x < 0 ? 0 : x > 1 ? 1 : x);

export class DecisionCircuit {
  readonly net: Net;
  private readonly rng: Rng;
  private readonly sense: Array<{ start: number; n: number; slot: number; maxBias: number }>;
  private readonly need: Array<{ start: number; n: number; slot: number; maxBias: number }>;
  private readonly wary: { start: number; n: number; slot: number; maxBias: number };
  /** The gain each need population sets in the last episode, 0..1. */
  private readonly needGain: Record<NeedKey, number> = { ARC: 0, SFO: 0 };
  private readonly act: { start: number; n: number };
  private readonly da: { start: number; n: number };
  private readonly daSlot: number;
  private readonly pe: { start: number; n: number };
  private readonly peSlot: number;
  private peSpikes = 0;
  private readonly peTonicSpikes: number;
  private lastSurprise = 0;
  private readonly noiseSd: number;
  private readonly tired: number[] = CHANNELS.map(() => 0);
  private readonly noise: number[] = CHANNELS.map(() => 0);
  private readonly counts: number[] = CHANNELS.map(() => 0);
  private readonly senseSpikes: number[] = SENSES.map(() => 0);
  private readonly senseFullSpikes: number;
  private readonly daTonicSpikes: number;
  private readonly synapseCount: number;
  private lastMs = Number.NaN;
  private driftDebtMs = 0;
  private leaderIdx = -1;
  private clear = false;
  private lastReward = 0;
  private outcomes = 0;
  private episodes = 0;

  constructor(seed: number, traits: DecisionTraits, saved: DecisionState | null) {
    const ref = P('nx.refMs');
    const senseTau = P('dec.senseTauMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number, biasSpread: number): PopSpec => ({ key, n, tauMs, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread });
    // A brain that is already living keeps the brain it has: the thresholds of its cells and
    // its synapses are drawn from the seed in the order in which they are declared. Cells and
    // connections that were added later therefore come after everything that was there before,
    // and the thresholds of the later cells are drawn from a stream of their own (below).
    const pops: PopSpec[] = [
      ...SENSES.filter((s) => !s.late).map((s) => plain(s.key, N_SENSE, senseTau, SENSE_SPREAD)),
      plain('ACT', N_CHANNEL * CHANNELS.length, P('dec.channelTauMs'), P('dec.channelSpread')),
      plain('GI', N_GI, P('nx.fastCellTauMs'), 0),
      plain('DA', N_DA, P('nx.cellTauMs'), 0),
      ...SENSES.filter((s) => s.late).map((s) => plain(s.key, N_SENSE, senseTau, 0)),
      // Added last; their thresholds are all alike, so they draw nothing from the wiring stream.
      plain('PE', N_DA, P('nx.cellTauMs'), 0),
      // The need cells (16 Dec 2026, evening): after everything, thresholds from a stream of their own.
      ...NEED.map((d) => plain(d.key, N_SENSE, senseTau, 0)),
      // The wariness cells (16 Dec 2026, night): after everything, thresholds from a stream of their own.
      plain(WARY_KEY, N_SENSE, senseTau, 0),
    ];
    // A fully active sense delivers the wired current: the weight of one synapse follows from that.
    const fullRate = lifRate(SENSE_MAX, senseTau, ref);
    const perExc = (1 - Math.exp(-1 / excTau)) / (N_SENSE * fullRate);
    const perInh = (1 - Math.exp(-1 / inhTau)) / (N_SENSE * fullRate);
    const trait = (sense: string, channel: Channel): number =>
      sense === 'HUN' && channel === 'eat' ? traits.foodMotivation : sense === 'CUR' && channel === 'explore' ? traits.exploration * traits.boldness : 1;
    const jitter = P('dec.wiringJitter');
    const pCross = P('dec.crossP');
    const wCross = P('dec.crossCurrent') * perExc;
    const learning: PlasticSpec = {
      rate: P('dec.learnRate'),
      baseline: 0,
      maxGain: P('dec.learnMaxGain'),
      minGain: P('dec.learnMinGain'),
      eligTauMs: 1e12,
      driftTauMs: P('dec.driftDays') * 86_400_000,
    };
    // Learns from the surprise cells: a pause (rate below their rest) makes them stronger.
    const noGo: PlasticSpec = { ...learning, rate: -P('dec.nogo.learnRate'), minGain: 1 };
    const channelOf = (j: number): Channel => CHANNELS[Math.floor(j / N_CHANNEL)] as Channel;
    const projs: ProjSpec[] = [];
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const lateKeys: string[] = [];
    const wireSense = (s: Sense): void => {
      const exc = new Map<Channel, number>();
      const inh = new Map<Channel, number>();
      for (const k of INNATE) {
        if (k.sense !== s.key || (k.late === true && !s.late)) continue;
        if (k.current > 0) exc.set(k.channel, k.current * trait(k.sense, k.channel) * perExc);
        else if (k.current < 0) inh.set(k.channel, -k.current * perInh);
      }
      if (s.late) lateKeys.push(`${s.key}>ACT`);
      projs.push({
        key: `${s.key}>ACT`,
        pre: s.key,
        post: 'ACT',
        inhibitory: false,
        use: 0,
        recoverMs: 1,
        plastic: learning,
        weight: (_i, j, r) => {
          const w = exc.get(channelOf(j));
          if (w !== undefined) return w * r.uniform(1 - jitter, 1 + jitter);
          return r.next() < pCross ? wCross * r.uniform(1 - jitter, 1 + jitter) : 0;
        },
      });
      if (inh.size > 0) {
        const key = `${s.key}>ACT-`;
        // A save from before they learned has no weights for them: they start as wired.
        if (isNoGo(key)) lateKeys.push(key);
        projs.push({
          key,
          pre: s.key,
          post: 'ACT',
          inhibitory: true,
          use: 0,
          recoverMs: 1,
          plastic: isNoGo(key) ? noGo : null,
          weight: (_i, j) => inh.get(channelOf(j)) ?? 0,
        });
      }
    };
    for (const s of SENSES) if (!s.late && !OUTCOME_SENSES.has(s.key)) wireSense(s);
    const wSelf = P('dec.w.self');
    const wToInh = P('dec.w.toInh');
    const wFromInh = P('dec.w.fromInh');
    projs.push(fixed('ACT>ACT', 'ACT', 'ACT', false, (i, j) => (i !== j && Math.floor(i / N_CHANNEL) === Math.floor(j / N_CHANNEL) ? wSelf : 0)));
    projs.push(fixed('ACT>GI', 'ACT', 'GI', false, () => wToInh));
    projs.push(fixed('GI>ACT', 'GI', 'ACT', true, () => wFromInh));
    const taste = P('dec.w.taste.da') * perExc;
    const omit = P('dec.w.omission.da') * perInh;
    projs.push(fixed('TF>DA', 'TF', 'DA', false, () => taste));
    projs.push(fixed('TW>DA', 'TW', 'DA', false, () => taste));
    projs.push(fixed('OF>DA', 'OF', 'DA', true, () => omit));
    projs.push(fixed('OW>DA', 'OW', 'DA', true, () => omit));
    // What came later: the new cells, and the new excitatory connections of older cells (these do not learn).
    for (const s of SENSES) if (s.late && s.last !== true) wireSense(s);
    for (const s of SENSES) {
      if (s.late) continue;
      const added = new Map<Channel, number>();
      for (const k of INNATE) if (k.sense === s.key && k.late === true && k.current > 0) added.set(k.channel, k.current * perExc);
      if (added.size > 0) projs.push(fixed(`${s.key}>ACT+`, s.key, 'ACT', false, (_i, j) => added.get(channelOf(j)) ?? 0));
    }
    // The surprise cells (11 Dec 2026): the same inputs as the reward cells, and the learned
    // expectation from the channels. None of these draws from the wiring stream.
    projs.push(fixed('TF>PE', 'TF', 'PE', false, () => taste));
    projs.push(fixed('TW>PE', 'TW', 'PE', false, () => taste));
    projs.push(fixed('OF>PE', 'OF', 'PE', true, () => omit));
    projs.push(fixed('OW>PE', 'OW', 'PE', true, () => omit));
    lateKeys.push(EXPECT);
    projs.push({
      key: EXPECT,
      pre: 'ACT',
      post: 'PE',
      inhibitory: true,
      use: 0,
      recoverMs: 1,
      plastic: { rate: P('dec.expect.learnRate'), baseline: 0, maxGain: 1, minGain: 0, eligTauMs: 1e12, driftTauMs: P('dec.expect.driftDays') * 86_400_000 },
      weight: () => 0,
      silent: { p: 1, cap: P('dec.expect.max') * perInh },
    });
    // The wariness cells hold back eating and drinking; fixed, drawing nothing.
    const wWary = P('dec.w.wary') * perInh;
    projs.push(fixed(`${WARY_KEY}>ACT-`, WARY_KEY, 'ACT', true, (_i, j) => (channelOf(j) === 'eat' || channelOf(j) === 'drink' ? wWary : 0)));
    // Last of all (23 Dec 2026): the senses added after every other one. Their synapses are drawn
    // after every older synapse, so nothing an older brain was wired with is drawn again.
    for (const s of SENSES) if (s.last === true) wireSense(s);

    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'decision-wiring')), {
      excTauMs: excTau,
      inhTauMs: inhTau,
      traceTauMs: P('nx.traceTauMs'),
      plasticEveryMs: 0,
    });
    const net = this.net;
    const lateRng = new Rng(deriveSeed(seed, 'decision-wiring-late'));
    for (const s of SENSES) {
      if (!s.late) continue;
      const r = net.range(s.key);
      for (let i = 0; i < r.n; i++) net.bias[r.start + i] = lateRng.uniform(-SENSE_SPREAD, SENSE_SPREAD);
    }
    const needRng = new Rng(deriveSeed(seed, 'decision-wiring-need'));
    this.need = NEED.map((d) => {
      const r = net.range(d.key);
      let maxBias = -1;
      for (let i = 0; i < r.n; i++) {
        const b = needRng.uniform(-SENSE_SPREAD, SENSE_SPREAD);
        net.bias[r.start + i] = b;
        maxBias = Math.max(maxBias, b);
      }
      return { start: r.start, n: r.n, slot: net.popSlot(d.key), maxBias };
    });
    const waryRng = new Rng(deriveSeed(seed, 'decision-wiring-wary'));
    {
      const r = net.range(WARY_KEY);
      let maxBias = -1;
      for (let i = 0; i < r.n; i++) {
        const b = waryRng.uniform(-SENSE_SPREAD, SENSE_SPREAD);
        net.bias[r.start + i] = b;
        maxBias = Math.max(maxBias, b);
      }
      this.wary = { start: r.start, n: r.n, slot: net.popSlot(WARY_KEY), maxBias };
    }
    this.sense = SENSES.map((s) => {
      const r = net.range(s.key);
      let maxBias = -1;
      for (let i = 0; i < r.n; i++) maxBias = Math.max(maxBias, net.bias[r.start + i] as number);
      return { start: r.start, n: r.n, slot: net.popSlot(s.key), maxBias };
    });
    this.act = net.range('ACT');
    this.da = net.range('DA');
    this.daSlot = net.popSlot('DA');
    this.pe = net.range('PE');
    this.peSlot = net.popSlot('PE');
    this.senseFullSpikes = N_SENSE * fullRate * (EPISODE_MS - READ_FROM_MS);
    let synapses = 0;
    for (const p of projs) synapses += net.synapses(p.key);
    this.synapseCount = synapses;
    this.noiseSd = NOISE * (NOISE_CALM + 2 * (1 - NOISE_CALM) * clamp01(traits.impulsivity));

    let rng = new Rng(deriveSeed(seed, 'decision'));
    const fits = (a: unknown): a is number[] => Array.isArray(a) && a.length === CHANNELS.length && a.every((x) => typeof x === 'number' && Number.isFinite(x));
    // A save from before the later cells existed has no weights for them: they start as wired.
    const weights = saved && saved.weights && typeof saved.weights === 'object' ? { ...saved.weights } : null;
    if (weights) for (const key of lateKeys) if (!(key in weights)) weights[key] = Array.from(net.weights(key));
    if (saved && Array.isArray(saved.rng) && fits(saved.tired) && fits(saved.noise) && net.importWeights(weights)) {
      rng = new Rng(saved.rng);
      this.lastMs = typeof saved.lastMs === 'number' && Number.isFinite(saved.lastMs) ? saved.lastMs : Number.NaN;
      for (let a = 0; a < CHANNELS.length; a++) {
        this.tired[a] = saved.tired[a] as number;
        this.noise[a] = saved.noise[a] as number;
      }
      const last = saved.last;
      const whole = (x: unknown): x is number => typeof x === 'number' && Number.isInteger(x) && x >= 0;
      const tally = (a: unknown, n: number): a is number[] => Array.isArray(a) && a.length === n && a.every(whole);
      // A save from before the senses of seen food and water (YEMG, SUG; 16 Dec 2026) has none of
      // their spikes, and one from before the place sense (YER; 23 Dec 2026, after them) none of
      // its: the senses it does not know count as silent. They were all added at the end, so the
      // spikes a save does have are those of the senses before them, in order.
      const older = last && Array.isArray(last.senses) ? SENSES.length - last.senses.length : -1;
      const senses =
        last && Array.isArray(last.senses) && (older === LAST_SENSES || older === SIGHT_SENSES + LAST_SENSES)
          ? [...last.senses, ...new Array<number>(older).fill(0)]
          : last?.senses;
      if (last && tally(last.counts, CHANNELS.length) && tally(senses, SENSES.length) && whole(last.outcomes) && whole(last.episodes)) {
        for (let a = 0; a < CHANNELS.length; a++) this.counts[a] = last.counts[a] as number;
        for (let k = 0; k < SENSES.length; k++) this.senseSpikes[k] = senses[k] as number;
        this.leaderIdx = Number.isInteger(last.leader) && last.leader >= 0 && last.leader < CHANNELS.length ? last.leader : -1;
        this.clear = last.clear === true && this.leaderIdx >= 0;
        this.lastReward = typeof last.reward === 'number' && Number.isFinite(last.reward) ? last.reward : 0;
        this.outcomes = last.outcomes;
        this.episodes = last.episodes;
      }
    }
    this.rng = rng;
    // What the reward cells do when nothing happens: the level a burst or a pause is measured against.
    this.daTonicSpikes = this.restingReward(this.daSlot, this.da);
    this.peTonicSpikes = this.restingReward(this.peSlot, this.pe);
  }

  /**
   * One episode. `running` is the action that has been going on since the last episode (null:
   * none of the channels'). With `sustain` it still holds its own channel excited; without, it
   * has just ended and the channels race freely. `taste`: what the bird has just swallowed.
   * Returns the channel that came out clearly on top, or null.
   */
  decide(signals: DriveSignals, running: Channel | null, sustain: boolean, simTimeMs: number, taste: Taste | null = null): Channel | null {
    this.net.tagging = false;
    this.episode(signals, running, sustain, null, simTimeMs, taste);
    return this.clear ? (CHANNELS[this.leaderIdx] as Channel) : null;
  }

  /**
   * true once enough time has passed since the last episode for the action in progress to be
   * questioned again (a sleeping brain is looked in on less often, unless its arousal cells
   * fire: arousal fades within seconds).
   */
  due(simTimeMs: number, asleep = false, arousal = 0): boolean {
    const every = !asleep ? EVERY_MS : arousal > AROUSED_AT ? EVERY_AROUSED_MS : EVERY_ASLEEP_MS;
    return !Number.isFinite(this.lastMs) || simTimeMs - this.lastMs >= every - 1e-6;
  }

  /** true when `channel` fired enough in the last episode to count as active. */
  active(channel: Channel): boolean {
    return (this.counts[CHANNELS.indexOf(channel)] as number) >= MIN_SPIKES;
  }

  /** The surprise cells' answer to the last outcome, relative to their rest (> 0 burst, < 0 pause). */
  get surprise(): number {
    return this.lastSurprise;
  }

  /** The channel that fired most in the last episode, clearly or not (null: none fired enough to count). */
  get leader(): Channel | null {
    return this.leaderIdx >= 0 ? (CHANNELS[this.leaderIdx] as Channel) : null;
  }

  /**
   * Something the action in progress led to. The reward cells answer; the synapses between the
   * senses and the channel that are active at this moment grow with a burst and shrink with a
   * pause. Returns the reward signal (relative to the resting discharge).
   */
  outcome(kind: Outcome, signals: DriveSignals, running: Channel | null, simTimeMs: number): number {
    const net = this.net;
    net.tagging = true;
    net.clearEligibility();
    const spikes = this.episode(signals, running, true, kind, simTimeMs);
    this.lastReward = this.daTonicSpikes > 0 ? (spikes - this.daTonicSpikes) / this.daTonicSpikes : 0;
    this.lastSurprise = this.peTonicSpikes > 0 ? (this.peSpikes - this.peTonicSpikes) / this.peTonicSpikes : 0;
    // The channels learn from the worth of what came, the expectation from the surprise.
    net.reinforce(this.lastReward, (key) => !isExpect(key) && !isNoGo(key));
    net.reinforce(this.lastSurprise, (key) => isExpect(key) || isNoGo(key));
    net.clearEligibility();
    net.tagging = false;
    this.outcomes += 1;
    return this.lastReward;
  }

  /** Spikes of the undisturbed reward cells in the counted part of an episode. */
  private restingReward(slot: number, cells: { start: number; n: number }): number {
    const net = this.net;
    net.resetFast();
    net.ext.fill(0);
    for (const s of this.sense) net.setDormant(s.slot, true);
    net.setDormant(slot, false);
    for (let i = 0; i < cells.n; i++) net.ext[cells.start + i] = DA_TONIC;
    let spikes = 0;
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.rng, 0);
      if (t >= READ_FROM_MS) spikes += net.now[slot] as number;
    }
    return spikes;
  }

  private episode(signals: DriveSignals, running: Channel | null, sustain: boolean, outcome: Outcome | null, simTimeMs: number, taste: Taste | null = null): number {
    const net = this.net;
    const ext = net.ext;
    const v = net.v;
    this.episodes += 1;
    // The time since the last episode: the background input wanders, the channel whose action
    // went on tires, the others recover, the learned weights drift home.
    const dtS = Number.isFinite(this.lastMs) ? Math.max(0, (simTimeMs - this.lastMs) / 1000) : -1;
    this.lastMs = simTimeMs;
    const keepNoise = dtS < 0 ? 0 : Math.exp(-dtS / NOISE_TAU_S);
    const fresh = Math.sqrt(1 - keepNoise * keepNoise);
    const keepTired = dtS < 0 ? 1 : Math.exp(-dtS / TIRE_TAU_S);
    for (let a = 0; a < CHANNELS.length; a++) {
      this.noise[a] = (this.noise[a] as number) * keepNoise + (fresh > 0 ? fresh * this.rng.normal(0, 1) : 0);
      const target = CHANNELS[a] === running ? TIRE_MAX : 0;
      this.tired[a] = target + ((this.tired[a] as number) - target) * keepTired;
    }
    if (dtS > 0) {
      this.driftDebtMs += dtS * 1000;
      if (this.driftDebtMs >= DRIFT_STEP_MS || outcome !== null) this.settleDrift();
    }

    net.resetFast();
    const senseTau = P('dec.senseTauMs');
    const ref = P('nx.refMs');
    const fullRate = lifRate(SENSE_MAX, senseTau, ref);
    for (let k = 0; k < NEED.length; k++) {
      const d = NEED[k] as (typeof NEED)[number];
      const r = this.need[k] as { start: number; n: number; slot: number; maxBias: number };
      // Silent while the need is below the bird's set point; at the set point the most excitable cell is exactly at threshold.
      const current = Math.min(SENSE_MAX, 1 - r.maxBias + NEED_GAIN * (clamp01(d.read(signals)) - d.at));
      const silent = current + r.maxBias <= 1;
      net.setDormant(r.slot, silent);
      // The modulator they release: the share of full firing at which they fire steadily now.
      let rate = 0;
      for (let i = 0; i < r.n; i++) rate += lifRate(current + (net.bias[r.start + i] as number), senseTau, ref);
      this.needGain[d.key] = rate / (r.n * fullRate);
      if (silent) continue;
      for (let i = 0; i < r.n; i++) {
        ext[r.start + i] = current;
        v[r.start + i] = (START_RAMP * (i + 0.5)) / r.n;
      }
    }
    for (let k = 0; k < SENSES.length; k++) {
      const s = SENSES[k] as Sense;
      const r = this.sense[k] as { start: number; n: number; slot: number; maxBias: number };
      const level = clamp01(s.read(signals, outcome ?? taste));
      const gain = s.gainBy ? s.gain * this.needGain[s.gainBy] : s.gain;
      // At the level `at` the most excitable cell of the group is exactly at threshold.
      const current = Math.min(SENSE_MAX, 1 - r.maxBias + gain * (level - s.at));
      // None of its cells can reach threshold: the group is silent in this episode.
      const silent = current + r.maxBias <= 1;
      net.setDormant(r.slot, silent);
      if (silent) continue;
      for (let i = 0; i < r.n; i++) {
        ext[r.start + i] = current;
        // The senses are always on; the episode only looks in on them, each cell somewhere in its cycle.
        v[r.start + i] = (START_RAMP * (i + 0.5)) / r.n;
      }
    }
    {
      // The wariness cells: at no wariness the most excitable of them is exactly at threshold.
      const r = this.wary;
      const level = typeof signals.wary === 'number' && Number.isFinite(signals.wary) ? clamp01(signals.wary) : 0;
      const current = Math.min(SENSE_MAX, 1 - r.maxBias + WARY_GAIN * level);
      const silent = current + r.maxBias <= 1;
      net.setDormant(r.slot, silent);
      if (!silent) {
        for (let i = 0; i < r.n; i++) {
          ext[r.start + i] = current;
          v[r.start + i] = (START_RAMP * (i + 0.5)) / r.n;
        }
      }
    }
    for (let a = 0; a < CHANNELS.length; a++) {
      const id = CHANNELS[a] as Channel;
      const current = REST_CURRENT + TONIC[id] + (sustain && id === running ? ONGOING[id] : 0) - (this.tired[a] as number) + this.noiseSd * (this.noise[a] as number);
      for (let i = 0; i < N_CHANNEL; i++) ext[this.act.start + a * N_CHANNEL + i] = current;
    }
    // Only an outcome is read off the reward cells. The need reaches them directly: the hungrier
    // the bird, the more a taste is worth.
    net.setDormant(this.daSlot, outcome === null);
    net.setDormant(this.peSlot, outcome === null);
    if (outcome !== null) {
      const need = outcome === 'food' ? clamp01(signals.hunger) : outcome === 'water' ? clamp01(signals.thirst) : 0;
      for (let i = 0; i < this.da.n; i++) ext[this.da.start + i] = DA_TONIC + NEED_TO_DA * need;
      for (let i = 0; i < this.pe.n; i++) ext[this.pe.start + i] = DA_TONIC + NEED_TO_DA * need;
    }

    let daSpikes = 0;
    let peSpikes = 0;
    for (let t = 0; t < EPISODE_MS; t++) {
      if (t === READ_FROM_MS) net.clearCounts();
      net.step(this.rng, 0);
      if (outcome !== null && t >= READ_FROM_MS) {
        daSpikes += net.now[this.daSlot] as number;
        peSpikes += net.now[this.peSlot] as number;
      }
    }
    this.peSpikes = peSpikes;
    let best = -1;
    let bestCount = 0;
    let second = 0;
    for (let a = 0; a < CHANNELS.length; a++) {
      let c = 0;
      for (let i = 0; i < N_CHANNEL; i++) c += net.cellCount[this.act.start + a * N_CHANNEL + i] as number;
      this.counts[a] = c;
      if (c > bestCount) {
        second = bestCount;
        bestCount = c;
        best = a;
      } else if (c > second) {
        second = c;
      }
    }
    for (let k = 0; k < SENSES.length; k++) this.senseSpikes[k] = net.count[(this.sense[k] as { slot: number }).slot] as number;
    // A few stray spikes are not a decision: the bird then simply stays as it is.
    this.leaderIdx = bestCount >= MIN_SPIKES ? best : -1;
    this.clear = bestCount >= MIN_SPIKES && bestCount - second >= MARGIN;
    return daSpikes;
  }

  private settleDrift(): void {
    if (this.driftDebtMs <= 0) return;
    this.net.relax(this.driftDebtMs);
    this.driftDebtMs = 0;
  }

  /** Mean weight of the wired-in synapses from `sense` to `channel` relative to how they were wired. */
  private pairGain(sense: string, channel: Channel | null): number {
    const key = `${sense}>ACT`;
    const w = this.net.weights(key);
    const w0 = this.net.wiredWeights(key);
    const targets = this.net.targets(key);
    const a = channel === null ? -1 : CHANNELS.indexOf(channel);
    let now = 0;
    let then = 0;
    for (let s = 0; s < w.length; s++) {
      if (a >= 0 && Math.floor(((targets[s] as number) - this.act.start) / N_CHANNEL) !== a) continue;
      now += w[s] as number;
      then += w0[s] as number;
    }
    return then > 0 ? now / then : 1;
  }

  /** How strongly each action channel fired at the last decision, 0..1, in `CHANNELS` order (cheap; `readout` has it too). */
  channelFiring(): number[] {
    return this.counts.map((c) => Math.min(1, c / FULL_SPIKES));
  }

  /** Spikes of each channel in the counted part of the last episode. */
  spikeCounts(): number[] {
    return this.counts.slice();
  }

  readout(): DecisionReadout {
    let now = 0;
    let then = 0;
    for (const s of SENSES) {
      const key = `${s.key}>ACT`;
      if (!this.net.has(key)) continue;
      const w = this.net.weights(key);
      const w0 = this.net.wiredWeights(key);
      for (let i = 0; i < w.length; i++) {
        now += w[i] as number;
        then += w0[i] as number;
      }
    }
    return {
      cells: this.net.size,
      synapses: this.synapseCount,
      leader: this.leader,
      channels: this.counts.map((c) => Math.min(1, c / FULL_SPIKES)),
      senses: SENSES.map((s, k) => ({ key: s.key, firing: Math.min(1, (this.senseSpikes[k] as number) / this.senseFullSpikes) })),
      tired: this.tired.slice(),
      gain: then > 0 ? now / then : 1,
      gainEat: this.pairGain('HUN', 'eat'),
      gainDrink: this.pairGain('THI', 'drink'),
      lastReward: this.lastReward,
      lastSurprise: this.lastSurprise,
      outcomes: this.outcomes,
      episodes: this.episodes,
    };
  }

  exportState(): DecisionState {
    this.settleDrift();
    return {
      lastMs: Number.isFinite(this.lastMs) ? this.lastMs : null,
      tired: this.tired.slice(),
      noise: this.noise.slice(),
      rng: this.rng.getState(),
      weights: this.net.exportWeights(),
      last: {
        counts: this.counts.slice(),
        senses: this.senseSpikes.slice(),
        leader: this.leaderIdx,
        clear: this.clear,
        reward: this.lastReward,
        outcomes: this.outcomes,
        episodes: this.episodes,
      },
    };
  }
}
