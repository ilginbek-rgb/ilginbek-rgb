/**
 * Renal output, cloacal water handling, evaporation and defecation.
 *
 * One cloaca compartment holds faecal residue with its bound water, urates, liquid urine and
 * dissolved solutes. Water saving under dehydration is modelled only as (a) less urine per g of
 * urate and (b) drier faeces. Nothing disappears: catabolised protein nitrogen becomes urates and
 * solutes, absorbed minerals become solutes.
 */
import { P } from '../params';
import type { ActivityLevel, BioState } from '../types';
import type { Rng } from '../rng';
import {
  SOLUTE_PER_G_PROTEIN,
  URATE_PER_G_PROTEIN,
  bodyMass,
  cloacaFill,
  hydrationDeficitFrac,
  refWater,
} from './body';
import { S_PER_DAY, clamp01, fracHalfLife } from './util';

const URATE_LAG_HL = P('kidney.urateLagHalfLifeMin');
const URINE_PER_URATE = P('kidney.urineMlPerGUrate');
const URINE_PER_URATE_DRY = P('kidney.urineMlPerGUrateDry');
const DIURESIS_HL = P('kidney.diuresisHalfLifeMin');
const DIURESIS_ONSET = P('kidney.diuresisOnsetFrac');
const MINERAL_HL = P('kidney.mineralHalfLifeMin');
const CLOACA_WATER_HL = P('cloaca.waterHalfLifeMin');
const FAECAL_WATER = P('cloaca.faecalWaterFrac');
const FAECAL_WATER_DRY = P('cloaca.faecalWaterFracDry');
const FAECAL_WATER_WET = P('cloaca.faecalWaterFracWet');
const DEHYDRATION_SPAN = P('water.dehydrationSpanFrac');
const OVERHYDRATION_SPAN = P('water.overhydrationSpanFrac');
const PROTECT_FLOOR = P('water.protectFloorFrac');
const PROTECT_SPAN = P('water.protectSpanFrac');
const EVAP_COEF = P('water.evapCoef');
const EVAP_EXP = P('water.evapExponent');
const EVAP: Record<ActivityLevel, number> = {
  sleep: P('water.evapSleep'),
  restQuiet: P('water.evapRestQuiet'),
  maintenance: P('water.evapMaintenance'),
  locomotion: P('water.evapLocomotion'),
  flight: P('water.evapFlight'),
};
const VOID_THRESHOLD = P('void.thresholdG');
const VOID_SLEEP_FACTOR = P('void.sleepFactor');
const VOID_HARD_CAP = P('void.hardCapG');
const VOID_STRESS_GAIN = P('void.stressGain');
const VOID_LOCO_FACTOR = P('void.locomotionFactor');
const VOID_JITTER_MIN = P('void.jitterMin');
const VOID_JITTER_MAX = P('void.jitterMax');
const VOID_MIN_FILL = P('void.minFillG');
const MOT_STRESS_THRESHOLD = P('gut.motilityStressThreshold');

/** 0 = normally hydrated .. 1 = water saving fully engaged. */
function dehydrationIndex(bio: BioState): number {
  return clamp01(hydrationDeficitFrac(bio) / DEHYDRATION_SPAN);
}

/** 1 normally; falls to 0 as body water approaches the protective floor. */
function waterLossGuard(bio: BioState): number {
  return clamp01((bio.water / refWater(bio) - PROTECT_FLOOR) / PROTECT_SPAN);
}

/** Protein nitrogen -> urates + solutes, minerals -> solutes, obligatory urine and diuresis. */
export function stepKidney(bio: BioState, dtS: number): void {
  const cloaca = bio.cloaca;
  const catabolised = bio.nPool * fracHalfLife(dtS, URATE_LAG_HL);
  bio.nPool -= catabolised;
  const urates = catabolised * URATE_PER_G_PROTEIN;
  cloaca.urates += urates;
  cloaca.solutes += catabolised * SOLUTE_PER_G_PROTEIN;

  const minerals = bio.mineralPool * fracHalfLife(dtS, MINERAL_HL);
  bio.mineralPool -= minerals;
  cloaca.solutes += minerals;

  const perUrate = URINE_PER_URATE - (URINE_PER_URATE - URINE_PER_URATE_DRY) * dehydrationIndex(bio);
  const ref = refWater(bio);
  const excess = Math.max(0, bio.water - (1 + DIURESIS_ONSET) * ref);
  const wanted = perUrate * urates * waterLossGuard(bio) + fracHalfLife(dtS, DIURESIS_HL) * excess;
  const urine = Math.min(wanted, Math.max(0, bio.water - PROTECT_FLOOR * ref));
  bio.water -= urine;
  cloaca.urine += urine;
}

/** Target water fraction of the faecal part for the current hydration and stress. */
function faecalWaterFraction(bio: BioState): number {
  const dry = dehydrationIndex(bio);
  const over = clamp01((-hydrationDeficitFrac(bio) - DIURESIS_ONSET) / OVERHYDRATION_SPAN);
  const stressed = clamp01((bio.stress - MOT_STRESS_THRESHOLD) / (1 - MOT_STRESS_THRESHOLD));
  const wet = Math.max(over, stressed);
  return FAECAL_WATER - (FAECAL_WATER - FAECAL_WATER_DRY) * dry + (FAECAL_WATER_WET - FAECAL_WATER) * wet;
}

/** Faecal water above what the residue binds is reabsorbed into body water. */
export function stepCloacaWater(bio: BioState, dtS: number): void {
  const cloaca = bio.cloaca;
  const fw = faecalWaterFraction(bio);
  const bound = (cloaca.r * fw) / (1 - fw);
  const back = fracHalfLife(dtS, CLOACA_WATER_HL) * Math.max(0, cloaca.wFaecal - bound);
  cloaca.wFaecal -= back;
  bio.water += back;
}

/** Evaporative (respiratory + cutaneous) water loss. */
export function stepEvaporation(bio: BioState, dtS: number): void {
  const perDay = EVAP_COEF * Math.pow(bodyMass(bio), EVAP_EXP);
  const wanted = (perDay / S_PER_DAY) * EVAP[bio.activity] * dtS * waterLossGuard(bio);
  const loss = Math.min(wanted, Math.max(0, bio.water));
  bio.water -= loss;
  bio.ledger.evapOutMl += loss;
}

/** Cloaca fill that requests defecation in the current state, g. */
export function voidThresholdG(bio: BioState): number {
  let threshold = VOID_THRESHOLD * bio.voidJitter * (1 - VOID_STRESS_GAIN * bio.stress);
  if (bio.asleep) threshold *= VOID_SLEEP_FACTOR;
  else if (bio.activity === 'locomotion') threshold *= VOID_LOCO_FACTOR;
  return Math.min(threshold, VOID_HARD_CAP);
}

export interface VoidResult {
  /** Wet faecal part: residue + the water it binds, g. */
  faecesG: number;
  /** White urate part, g. */
  uratesG: number;
  /** Clear liquid part: urine + faecal water the residue does not bind, mL. Solutes are booked in the ledger only. */
  liquidMl: number;
  tint: [number, number, number];
}

/**
 * Empties the cloaca into one three-part dropping, books it in the ledger, redraws the threshold
 * jitter. Returns null when the cloaca is (practically) empty.
 */
export function voidCloaca(bio: BioState, simTimeMs: number, rng: Rng): VoidResult | null {
  const cloaca = bio.cloaca;
  if (cloacaFill(cloaca) < VOID_MIN_FILL) return null;
  const fw = faecalWaterFraction(bio);
  const boundWater = Math.min(cloaca.wFaecal, (cloaca.r * fw) / (1 - fw));
  const result: VoidResult = {
    faecesG: cloaca.r + boundWater,
    uratesG: cloaca.urates,
    liquidMl: cloaca.urine + (cloaca.wFaecal - boundWater),
    tint: [Math.round(cloaca.tint[0]), Math.round(cloaca.tint[1]), Math.round(cloaca.tint[2])],
  };
  const ledger = bio.ledger;
  ledger.faecalDryOutG += cloaca.r;
  ledger.voidedWaterMl += cloaca.wFaecal + cloaca.urine;
  ledger.uratesOutG += cloaca.urates;
  ledger.solutesOutG += cloaca.solutes;
  ledger.droppings += 1;
  cloaca.r = 0;
  cloaca.wFaecal = 0;
  cloaca.urates = 0;
  cloaca.urine = 0;
  cloaca.solutes = 0;
  bio.voidJitter = rng.uniform(VOID_JITTER_MIN, VOID_JITTER_MAX);
  bio.lastVoidSimMs = simTimeMs;
  return result;
}
