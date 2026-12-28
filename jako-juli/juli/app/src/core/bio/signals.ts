/**
 * Signals derived from the pools every tick. None of them is integrated on its own: hunger,
 * thirst, satiety, void urge and sleep propensity are pure functions of BioState and the clock.
 */
import { P } from '../params';
import type { BioSignals, BioState, LifeStage } from '../types';
import { bodyConditionScore, bodyMass, cloacaFill, fatRef, gutMass, refWater } from './body';
import { RESIDUE_WATER_HOLD, gastricWaterTarget } from './digestion';
import { voidThresholdG } from './kidney';
import { sleepPropensityAt } from './sleep';
import type { SimOptions } from './util';
import { ageDaysAt, clamp, clamp01, darknessAt, hourDistance, hourOfDay } from './util';

const W_ENERGY = P('hunger.wEnergy');
const W_GUT = P('hunger.wGut');
const W_FAT = P('hunger.wFat');
const GUT_FULL_G = P('hunger.gutFullG');
const FAT_DEF_MIN = P('hunger.fatDefMin');
const FAT_DEF_MAX = P('hunger.fatDefMax');
const CIRC_MIN = P('hunger.circMin');
const CIRC_MAX = P('hunger.circMax');
const PEAK1_AFTER_ON_H = P('hunger.circPeak1AfterOnH');
const PEAK2_BEFORE_OFF_H = P('hunger.circPeak2BeforeOffH');
const CIRC_WIDTH_H = P('hunger.circWidthH');
const ILL_APPETITE_MIN = P('hunger.illAppetiteMin');
const HEALTH_FLOOR = P('health.floor');
const W_HEALTH_NUTRITION = P('health.wNutrition');
const RESERVE_SET = P('energy.reserveSetKJ');
const RESERVE_FLOOR = P('energy.reserveFloorKJ');
const SATIETY_CROP_G = P('eat.satietyCropFrac') * P('gut.cropCapacityG');
const THIRST_ZERO = P('thirst.zeroDeficitFrac');
const THIRST_SPAN = P('thirst.spanFrac');
const VOID_REFRACTORY_MS = P('void.refractoryMin') * 60_000;
const VOID_HARD_CAP = P('void.hardCapG');
const SUBADULT_DAYS = P('stage.subadultMonths') * 30.4375;
const ADULT_DAYS = P('stage.adultYears') * 365.25;
const SENIOR_DAYS = P('stage.seniorYears') * 365.25;

/** Health at or above this level leaves appetite untouched. */
const APPETITE_FULL_HEALTH = 0.5;
/** Urge reported during the refractory period stays just below the request level. */
const REFRACTORY_URGE_CAP = 0.99;

export function lifeStage(ageDays: number): LifeStage {
  if (ageDays < SUBADULT_DAYS) return 'juvenile';
  if (ageDays < ADULT_DAYS) return 'subadult';
  if (ageDays < SENIOR_DAYS) return 'adult';
  return 'senior';
}

/** Bimodal daily feeding rhythm (dawn and late-afternoon peaks), `circMin`..`circMax`. */
function feedingRhythm(hour: number, options: SimOptions): number {
  const d1 = hourDistance(hour, options.lightsOnHour + PEAK1_AFTER_ON_H) / CIRC_WIDTH_H;
  const d2 = hourDistance(hour, options.lightsOffHour - PEAK2_BEFORE_OFF_H) / CIRC_WIDTH_H;
  const peak = Math.max(Math.exp(-0.5 * d1 * d1), Math.exp(-0.5 * d2 * d2));
  return CIRC_MIN + (CIRC_MAX - CIRC_MIN) * peak;
}

function hungerSignal(bio: BioState, hour: number, options: SimOptions): number {
  const energyDeficit = clamp01((RESERVE_SET - bio.reserve) / (RESERVE_SET - RESERVE_FLOOR));
  const gutEmpty = 1 - clamp01((gutMass(bio.crop) + gutMass(bio.gastric)) / GUT_FULL_G);
  const ref = fatRef(bio);
  const fatDeficit = clamp((ref - bio.fat) / ref, FAT_DEF_MIN, FAT_DEF_MAX);
  // Not clamped before the rhythm: a fasting bird's drive (> 1) stays near 1 at every hour.
  const base = Math.max(0, W_ENERGY * energyDeficit + W_GUT * gutEmpty + W_FAT * fatDeficit);
  // Illness lowers appetite, but the nutrition part of health (an empty store) never does:
  // a starving bird is hungry, a sick or dehydrated one is not.
  const sickness = Math.min(1, bio.health + W_HEALTH_NUTRITION * (1 - bio.healthParts.nutrition));
  const wellness = clamp01((sickness - HEALTH_FLOOR) / (APPETITE_FULL_HEALTH - HEALTH_FLOOR));
  const appetite = ILL_APPETITE_MIN + (1 - ILL_APPETITE_MIN) * wellness;
  return clamp01(base * feedingRhythm(hour, options) * appetite);
}

/**
 * Thirst from the body-water deficit. Free water already swallowed but not yet absorbed counts
 * as on its way, so a drinking bout ends when enough has been swallowed, not when it has arrived.
 */
function thirstSignal(bio: BioState): number {
  const ref = refWater(bio);
  const inTransit =
    bio.crop.w +
    Math.max(0, bio.gastric.w - gastricWaterTarget(bio.gastric)) +
    Math.max(0, bio.intestine.w - RESIDUE_WATER_HOLD * bio.intestine.r);
  const deficitFrac = (ref - bio.water - inTransit) / ref;
  return clamp01((deficitFrac - THIRST_ZERO) / THIRST_SPAN);
}

/** Crop-fill satiety: 1 at the fill at which the crop counts as full (`eat.satietyCropFrac`). */
function satietySignal(bio: BioState): number {
  return clamp01(gutMass(bio.crop) / SATIETY_CROP_G);
}

function voidUrgeSignal(bio: BioState, simTimeMs: number): number {
  const fill = cloacaFill(bio.cloaca);
  const urge = fill / voidThresholdG(bio);
  const refractory = simTimeMs - bio.lastVoidSimMs < VOID_REFRACTORY_MS && fill < VOID_HARD_CAP;
  return refractory ? Math.min(urge, REFRACTORY_URGE_CAP) : urge;
}

export function computeSignals(bio: BioState, simTimeMs: number, options: SimOptions): BioSignals {
  const hour = hourOfDay(simTimeMs, options);
  const ageDays = ageDaysAt(bio, simTimeMs);
  return {
    ageDays,
    stage: lifeStage(ageDays),
    mass: bodyMass(bio),
    bcs: bodyConditionScore(bio, ageDays),
    hunger: hungerSignal(bio, hour, options),
    thirst: thirstSignal(bio),
    satiety: satietySignal(bio),
    voidUrge: voidUrgeSignal(bio, simTimeMs),
    sleepPropensity: sleepPropensityAt(bio, hour, options),
    darkness: darknessAt(hour, options),
    hourOfDay: hour,
  };
}
