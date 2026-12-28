/**
 * Slow variables, updated every ~60 s of sim time (any larger step is valid): affect drift,
 * health and its parts, plumage and moult, iris tone, the daily roll of the intake history, and
 * (since 11 Dec 2026) the female reproductive body (./repro.ts).
 * Trust dynamics are NOT modelled here (later phase); the trust fields are left untouched.
 */
import { P } from '../params';
import type { BioState, FeatherTract } from '../types';
import type { Rng } from '../rng';
import { hydrationDeficitFrac, leanTarget } from './body';
import type { ReproEvents } from './repro';
import { dayLengthH, eggBound, hypocalcaemia, stepRepro } from './repro';
import { computeSignals } from './signals';
import type { SimOptions } from './util';
import { S_PER_DAY, ageDaysAt, clamp01, fracTau, localDayIndex } from './util';

export interface BioEnv {
  /** Sim time at the END of the step, ms. */
  simTimeMs: number;
  options: SimOptions;
  rng: Rng;
  /** Habitat cleanliness 0..1 (1 = clean). */
  hygiene: number;
}

const DAYS_PER_MONTH = 30.4375;
const DAYS_PER_YEAR = 365.25;
const S_PER_MIN = 60;
const S_PER_HOUR = 3600;
const BCS_IDEAL = 3;

const HEALTH_FLOOR = P('health.floor');
const W_NUTRITION = P('health.wNutrition');
const W_HYDRATION = P('health.wHydration');
const W_HYGIENE = P('health.wHygiene');
const HYGIENE_FREE = P('health.hygieneFreeLevel');
const W_SLEEP = P('health.wSleep');
const W_STRESS = P('health.wStress');
const W_DIET = P('health.wDietQuality');
const W_REPRO = P('repro.healthWeight');
const LEAN_FLOOR_FRAC = P('body.leanFloorFrac');
const RECOVERY_TAU_S = P('health.recoveryTauDays') * S_PER_DAY;
const DECLINE_TAU_S = P('health.declineTauDays') * S_PER_DAY;
const BCS_FREE = P('health.bcsFreeBand');
const BCS_FULL = P('health.bcsFullBand');
const HYD_START = P('health.hydrationDeficitStart');
const HYD_FULL = P('health.hydrationDeficitFull');
const SLEEP_NEED_S = P('health.sleepNeedH') * S_PER_HOUR;
const PART_TAU_S = P('health.partTauDays') * S_PER_DAY;
const STRESS_BASE = P('stress.baseline');
const STRESS_TAU_S = P('stress.decayTauMin') * S_PER_MIN;
const STRESS_HUNGER_TONIC = P('stress.hungerTonic');
const STRESS_HUNGER_THRESHOLD = P('stress.hungerThreshold');
const STRESS_HYGIENE_TONIC = P('stress.hygieneTonic');
const STRESS_HYGIENE_THRESHOLD = P('stress.hygieneThreshold');
const CURIOSITY_TAU_S = P('curiosity.riseTauMin') * S_PER_MIN;
const SOCIAL_TAU_S = P('social.riseTauH') * S_PER_HOUR;
const CARE_TAU_S = P('plumage.careTauDays') * S_PER_DAY;
const MOULT_MIN_DAYS = P('moult.firstStartMinMonths') * DAYS_PER_MONTH;
const MOULT_MAX_DAYS = P('moult.firstStartMaxMonths') * DAYS_PER_MONTH;
const MOULT_DURATION_DAYS = P('moult.firstDurationDays');
const MOULT_WING_START = P('moult.wingStartTailFrac');
const MOULT_GROWING = P('moult.growingFrac');
const ANNUAL_START_DAY = P('moult.annualStartDay');
const ANNUAL_DURATION_DAYS = P('moult.annualDurationDays');
const IRIS_12 = P('iris.tone12mo');
const IRIS_24 = P('iris.tone24mo');
const IRIS_ADULT_MONTHS = P('iris.adultMonths');
const PELLET_MIN = P('diet.pelletMinShare');
const FATTY_MAX = P('diet.fattyMaxShare');
const FRUIT_MAX = P('diet.fruitMaxShare');
const DIET_GAIN = P('diet.penaltyGain');
const DIET_MIN_G = P('diet.minWindowG');
const HISTORY_DAYS = P('diet.historyDays');

const MONTHS_12 = 12;
const MONTHS_24 = 24;

/** Iris tone expected at an age: light grey at 12 months, straw at 2 years, pale yellow later. */
export function irisToneAt(ageDays: number): number {
  const months = ageDays / DAYS_PER_MONTH;
  if (months <= MONTHS_12) return IRIS_12;
  if (months <= MONTHS_24) return IRIS_12 + ((IRIS_24 - IRIS_12) * (months - MONTHS_12)) / (MONTHS_24 - MONTHS_12);
  return IRIS_24 + (1 - IRIS_24) * clamp01((months - MONTHS_24) / (IRIS_ADULT_MONTHS - MONTHS_24));
}

function stepAffect(bio: BioState, dtS: number, hunger: number, hygiene: number): void {
  let base = STRESS_BASE;
  if (hunger > STRESS_HUNGER_THRESHOLD) base += STRESS_HUNGER_TONIC;
  if (hygiene < STRESS_HYGIENE_THRESHOLD) base += STRESS_HYGIENE_TONIC;
  bio.stress = clamp01(bio.stress + (base - bio.stress) * fracTau(dtS, STRESS_TAU_S));
  if (!bio.asleep) {
    bio.curiosity = clamp01(bio.curiosity + (1 - bio.curiosity) * fracTau(dtS, CURIOSITY_TAU_S));
    bio.socialNeed = clamp01(bio.socialNeed + (1 - bio.socialNeed) * fracTau(dtS, SOCIAL_TAU_S));
  }
}

/** Suitability of the rolling intake by category shares; null when too little was eaten to judge. */
function dietQualityOf(history: BioState['intakeHistory']): number | null {
  const totals: Record<string, number> = {};
  let total = 0;
  for (const day of history) {
    for (const [category, grams] of Object.entries(day)) {
      totals[category] = (totals[category] ?? 0) + grams;
      total += grams;
    }
  }
  if (total < DIET_MIN_G) return null;
  const share = (category: string): number => (totals[category] ?? 0) / total;
  const fatty = share('seed') + share('nut') + share('treat');
  const penalty =
    Math.max(0, PELLET_MIN - share('pellet')) + Math.max(0, fatty - FATTY_MAX) + Math.max(0, share('fruit') - FRUIT_MAX);
  return clamp01(1 - DIET_GAIN * penalty);
}

function stepHealth(bio: BioState, dtS: number, bcs: number, hygiene: number): void {
  const parts = bio.healthParts;
  const partFrac = fracTau(dtS, PART_TAU_S);
  parts.nutrition = 1 - clamp01((Math.abs(bcs - BCS_IDEAL) - BCS_FREE) / (BCS_FULL - BCS_FREE));
  parts.hydration = 1 - clamp01((hydrationDeficitFrac(bio) - HYD_START) / (HYD_FULL - HYD_START));
  // One day's (drying) droppings under daily cleaning is not a health hazard: only a habitat
  // dirtier than the free level counts, scaled to 0 at hygiene 0.
  const exposure = clamp01(hygiene / HYGIENE_FREE);
  parts.hygiene += (exposure - parts.hygiene) * partFrac;
  parts.sleep = clamp01(bio.sleepSecToday / SLEEP_NEED_S);
  const excessStress = clamp01((bio.stress - STRESS_BASE) / (1 - STRESS_BASE));
  parts.stress += (1 - excessStress - parts.stress) * partFrac;
  const diet = dietQualityOf(bio.intakeHistory);
  if (diet !== null) parts.dietQuality = diet;
  parts.reproduction = 1 - Math.max(hypocalcaemia(bio.repro), eggBound(bio.repro) ? 1 : 0);

  const target =
    1 -
    W_NUTRITION * (1 - parts.nutrition) -
    W_HYDRATION * (1 - parts.hydration) -
    W_HYGIENE * (1 - parts.hygiene) -
    W_SLEEP * (1 - parts.sleep) -
    W_STRESS * (1 - parts.stress) -
    W_DIET * (1 - parts.dietQuality) -
    W_REPRO * (1 - parts.reproduction);
  const tau = target < bio.health ? DECLINE_TAU_S : RECOVERY_TAU_S;
  const next = bio.health + (target - bio.health) * fracTau(dtS, tau);
  bio.health = Math.min(1, Math.max(HEALTH_FLOOR, next));
}

function advanceTract(tract: FeatherTract, dtDays: number): void {
  tract.adultFrac = Math.min(1, tract.adultFrac + dtDays / MOULT_DURATION_DAYS);
  tract.growingFrac = tract.adultFrac < 1 ? MOULT_GROWING : 0;
}

/**
 * First moult: starts at an individual age between the min and max months. The start is drawn
 * with hazard 1/(time left in the window), which makes the start age uniform over the window
 * without storing it. Each tract is then replaced slowly; wings follow the tail.
 * Later moults: a fixed window every age-year, no change of `adultFrac`.
 */
function stepPlumage(bio: BioState, dtS: number, ageDays: number, rng: Rng): void {
  const plumage = bio.plumage;
  const dtDays = dtS / S_PER_DAY;
  plumage.care -= plumage.care * fracTau(dtS, CARE_TAU_S);

  const { tail, wings, contour } = plumage;
  const firstDone = tail.adultFrac >= 1 && wings.adultFrac >= 1 && contour.adultFrac >= 1;
  if (firstDone) {
    const dayOfYear = ageDays % DAYS_PER_YEAR;
    const active = dayOfYear >= ANNUAL_START_DAY && dayOfYear < ANNUAL_START_DAY + ANNUAL_DURATION_DAYS;
    plumage.moulting = active;
    const growing = active ? MOULT_GROWING : 0;
    tail.growingFrac = growing;
    wings.growingFrac = growing;
    contour.growingFrac = growing;
    return;
  }
  if (!plumage.moulting) {
    if (ageDays >= MOULT_MAX_DAYS) {
      plumage.moulting = true;
    } else if (ageDays >= MOULT_MIN_DAYS) {
      const left = MOULT_MAX_DAYS - ageDays;
      if (rng.next() < Math.min(1, dtDays / Math.max(left, dtDays))) plumage.moulting = true;
    }
    if (!plumage.moulting) return;
  }
  advanceTract(tail, dtDays);
  advanceTract(contour, dtDays);
  if (tail.adultFrac >= MOULT_WING_START) advanceTract(wings, dtDays);
  if (tail.adultFrac >= 1 && wings.adultFrac >= 1 && contour.adultFrac >= 1) plumage.moulting = false;
}

/**
 * Starts a new intake day for every local midnight crossed between two sim times (a step, or a
 * clock jump over closed time: older days then leave the 7-day window).
 */
export function rollIntakeHistory(bio: BioState, fromSimMs: number, toSimMs: number, options: SimOptions): void {
  const crossed = localDayIndex(toSimMs, options) - localDayIndex(fromSimMs, options);
  const days = Math.min(HISTORY_DAYS, Math.max(0, crossed));
  for (let i = 0; i < days; i++) bio.intakeHistory.unshift({});
  if (bio.intakeHistory.length > HISTORY_DAYS) bio.intakeHistory.length = HISTORY_DAYS;
}

/**
 * One slow step. Returns what the reproductive body did (an ovulation, a laid egg) for the
 * simulation to place in the world; the hypothalamic firing must have been written before.
 */
export function stepBioSlow(bio: BioState, dtS: number, env: BioEnv): ReproEvents {
  if (!(dtS > 0)) return { ovulated: false, laid: null };
  const ageDays = ageDaysAt(bio, env.simTimeMs);
  const signals = computeSignals(bio, env.simTimeMs, env.options);
  const repro = stepRepro(
    bio,
    dtS,
    {
      ageDays,
      dayH: dayLengthH(env.options.lightsOnHour, env.options.lightsOffHour),
      bcs: signals.bcs,
      moving: bio.activity === 'locomotion' || bio.activity === 'flight',
    },
    LEAN_FLOOR_FRAC * leanTarget(bio.idealMass, ageDays),
  );
  stepAffect(bio, dtS, signals.hunger, env.hygiene);
  stepHealth(bio, dtS, signals.bcs, env.hygiene);
  stepPlumage(bio, dtS, ageDays, env.rng);
  bio.irisTone = Math.max(bio.irisTone, irisToneAt(ageDays));
  rollIntakeHistory(bio, env.simTimeMs - dtS * 1000, env.simTimeMs, env.options);
  return repro;
}

/** First-moult window (age in days) and tract duration, shared with state creation. */
export const FIRST_MOULT_WINDOW_DAYS: readonly [number, number] = [MOULT_MIN_DAYS, MOULT_MAX_DAYS];
export const FIRST_MOULT_DURATION_DAYS = MOULT_DURATION_DAYS;
