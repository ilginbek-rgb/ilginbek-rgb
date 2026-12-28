/**
 * Biological life engine: public entry points.
 *
 * Fast step (`stepBio`, 1..60 s): gut transit and absorption, metabolism, kidney, cloacal water,
 * evaporation, sleep pressure and fatigue, in that fixed order.
 * Slow step (`stepBioSlow`, every ~60 s or coarser): health, affect drift, plumage, iris,
 * intake-history roll.
 *
 * The engine never decides behaviour. Eating, drinking, sleeping and defecating happen only
 * through `ingestBite`, `drinkWater`, `setActivity` and `voidCloaca`, called by the behaviour
 * system using the thresholds in the parameter registry (`eat.*`, `drink.*`, `sleep.*`, `void.*`).
 */
import { P } from '../params';
import type { Rng } from '../rng';
import type { ActivityLevel, BioState, Ledger } from '../types';
import { bodyMass, leanTarget, modelScale, refWater } from './body';
import { drinkWater, emptyGut, ingestBite, stepGut } from './digestion';
import { stepCloacaWater, stepEvaporation, stepKidney, voidCloaca } from './kidney';
import { bmrKJPerDay, stepMetabolism } from './metabolism';
import { createReproState } from './repro';
import { computeSignals } from './signals';
import { stepSleep } from './sleep';
import type { BioEnv } from './slow';
import { FIRST_MOULT_DURATION_DAYS, FIRST_MOULT_WINDOW_DAYS, irisToneAt, stepBioSlow } from './slow';
import { PLUMAGE_PARTS } from './plumage';
import { MS_PER_DAY, ageDaysAt, clamp, clamp01 } from './util';

export type { BioEnv } from './slow';
export type { VoidResult } from './kidney';
export { bodyMass, bmrKJPerDay, computeSignals, drinkWater, ingestBite, modelScale, stepBioSlow, voidCloaca };

const START_AGE_DAYS = P('dev.startAgeDays');
const IDEAL_MEAN = P('body.idealMassMeanG');
const IDEAL_SD = P('body.idealMassSdG');
const IDEAL_MIN = P('body.idealMassMinG');
const IDEAL_MAX = P('body.idealMassMaxG');
const FAT_REF_FRAC = P('body.fatRefFrac');
const RESERVE_START = P('energy.reserveHiKJ');
const TRUST_START = P('trust.initialSlow');
const VOID_JITTER_MIN = P('void.jitterMin');
const VOID_JITTER_MAX = P('void.jitterMax');
const MOULT_GROWING = P('moult.growingFrac');
const MOULT_WING_START = P('moult.wingStartTailFrac');
const STRESS_FEEDBACK = P('stress.feedbackGain');

/** Plausible mid-day starting values for pools that have no better initial estimate. */
const START = {
  nPoolG: 0.4,
  mineralPoolG: 0.08,
  sleepPressure: 0.45,
  sleepSecToday: 11 * 3600,
  stress: 0.15,
  curiosity: 0.5,
  socialNeed: 0.3,
  plumageCare: 0.8,
} as const;

function emptyLedger(): Ledger {
  return {
    foodInG: 0,
    drinkInMl: 0,
    foodWaterInMl: 0,
    metabolicWaterMl: 0,
    evapOutMl: 0,
    voidedWaterMl: 0,
    faecalDryOutG: 0,
    uratesOutG: 0,
    solutesOutG: 0,
    absorbedDryG: 0,
    energyAbsorbedKJ: 0,
    energySpentKJ: 0,
    conversionHeatKJ: 0,
    respiratoryMassOutG: 0,
    droppings: 0,
    eggDryOutG: 0,
    eggWaterOutMl: 0,
    eggEnergyOutKJ: 0,
    skeletonCaDrawnG: 0,
    skeletonCaRestoredG: 0,
  };
}

export interface CreateBioOptions {
  /** Sim time of hatch, ms. */
  hatchSimMs: number;
  /** Seeded bio stream; consumed for the individual mass, the moult start and the first jitter. */
  rng: Rng;
  /** Fixes the individual ideal structural mass instead of drawing it (tests, tools). */
  idealMass?: number;
  /** Sim time of creation; defaults to hatch + 365 days. */
  nowSimMs?: number;
  /** The individual's seed; the age of puberty is drawn from it (not from `rng`, whose order is fixed). Default 0. */
  seed?: number;
}

/**
 * A new bird at ideal condition (BCS 3), fully hydrated, with an empty gut and a low starting
 * trust (wary of the owner). The draws are made in a fixed order so the same stream gives the
 * same individual.
 */
export function createBioState(o: CreateBioOptions): BioState {
  const drawnMass = clamp(o.rng.normal(IDEAL_MEAN, IDEAL_SD), IDEAL_MIN, IDEAL_MAX);
  const moultStartDays = o.rng.uniform(FIRST_MOULT_WINDOW_DAYS[0], FIRST_MOULT_WINDOW_DAYS[1]);
  const voidJitter = o.rng.uniform(VOID_JITTER_MIN, VOID_JITTER_MAX);

  const idealMass = o.idealMass ?? drawnMass;
  const nowSimMs = o.nowSimMs ?? o.hatchSimMs + START_AGE_DAYS * MS_PER_DAY;
  const ageDays = (nowSimMs - o.hatchSimMs) / MS_PER_DAY;
  const lean = leanTarget(idealMass, ageDays);

  // A bird whose individual moult start already passed begins part-way through its first moult.
  const moultProgress = clamp01((ageDays - moultStartDays) / FIRST_MOULT_DURATION_DAYS);
  const moultStarted = ageDays >= moultStartDays;
  const tract = (progress: number) => ({
    adultFrac: progress,
    growingFrac: moultStarted && progress < 1 ? MOULT_GROWING : 0,
  });

  const bio: BioState = {
    hatchSimMs: o.hatchSimMs,
    lean,
    fat: FAT_REF_FRAC * idealMass,
    reserve: RESERVE_START,
    water: 0,
    nPool: START.nPoolG,
    mineralPool: START.mineralPoolG,
    crop: emptyGut(),
    gastric: emptyGut(),
    intestine: emptyGut(),
    cloaca: { r: 0, wFaecal: 0, urates: 0, urine: 0, solutes: 0, tint: emptyGut().tint },
    idealMass,
    sleepPressure: START.sleepPressure,
    fatigue: 0,
    flightStore: 1,
    activity: 'restQuiet',
    asleep: false,
    health: 1,
    healthParts: { nutrition: 1, hydration: 1, hygiene: 1, sleep: 1, stress: 1, dietQuality: 1, reproduction: 1 },
    stress: START.stress,
    curiosity: START.curiosity,
    socialNeed: START.socialNeed,
    trustSlow: TRUST_START,
    trustSession: 0,
    plumage: {
      tail: tract(moultProgress),
      wings: tract(Math.max(0, moultProgress - MOULT_WING_START)),
      contour: tract(moultProgress),
      care: START.plumageCare,
      moulting: moultStarted && moultProgress < 1,
      dishevel: new Array<number>(PLUMAGE_PARTS).fill(0),
      tailDishevel: 0,
    },
    irisTone: irisToneAt(ageDays),
    intakeHistory: [{}],
    sleepSecToday: START.sleepSecToday,
    voidJitter,
    lastVoidSimMs: nowSimMs,
    ledger: emptyLedger(),
    repro: createReproState(o.seed ?? 0),
  };
  bio.water = refWater(bio);
  return bio;
}

/** Fast physiology for one step of `dtS` seconds ending at `env.simTimeMs`. */
/**
 * `flightPower`: the mean power of the flight seconds of this step against full-speed flight
 * (travel.ts `flightPower`); 1 for any other activity.
 */
export function stepBio(bio: BioState, dtS: number, env: BioEnv, flightPower = 1): void {
  if (!(dtS > 0)) return;
  // A state loaded from outside the type system may carry a bad level; repair it the same way.
  if (!isActivityLevel(bio.activity) || (bio.activity === 'sleep') !== bio.asleep) {
    setActivity(bio, bio.activity, bio.asleep);
  }
  const absorbed = stepGut(bio, dtS);
  stepMetabolism(bio, dtS, absorbed, ageDaysAt(bio, env.simTimeMs), flightPower);
  stepKidney(bio, dtS);
  stepCloacaWater(bio, dtS);
  stepEvaporation(bio, dtS);
  stepSleep(bio, dtS, flightPower);
}

const ACTIVITY_LEVELS: readonly ActivityLevel[] = ['sleep', 'restQuiet', 'maintenance', 'locomotion', 'flight'];

/** true for one of the five activity levels (runtime check for untyped input such as a save file). */
export function isActivityLevel(value: unknown): value is ActivityLevel {
  return typeof value === 'string' && (ACTIVITY_LEVELS as readonly string[]).includes(value);
}

/**
 * Set by behaviour phases only. Invariant: `activity === 'sleep'` exactly when `asleep`;
 * an awake bird asked for 'sleep' is booked as quiet rest. A value that is not an activity level
 * (untyped caller, edited save) falls back to quiet rest instead of poisoning the rates with NaN;
 * anything but `true` for `asleep` counts as awake.
 */
export function setActivity(bio: BioState, activity: ActivityLevel, asleep: boolean): void {
  const awakeLevel: ActivityLevel = isActivityLevel(activity) && activity !== 'sleep' ? activity : 'restQuiet';
  bio.asleep = asleep === true;
  bio.activity = bio.asleep ? 'sleep' : awakeLevel;
}

/**
 * Adds an acute stress impulse (startle, loud sound). The axis holds itself back: the higher the
 * level already is, the less of a further impulse is taken up (the stress hormone's negative
 * feedback on its own release). Decay happens in the slow step.
 */
export function applyStressImpulse(bio: BioState, amount: number): void {
  if (!Number.isFinite(amount)) return;
  const taken = amount > 0 ? amount * Math.max(0, 1 - STRESS_FEEDBACK * clamp01(bio.stress)) : amount;
  bio.stress = clamp01(bio.stress + taken);
}
