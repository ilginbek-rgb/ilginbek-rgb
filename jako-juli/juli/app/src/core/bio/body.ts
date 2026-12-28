/**
 * Body composition readouts: reference water, lean target, structural mass, condition score,
 * total mass. All derived from pools; nothing here integrates state.
 *
 * Mass readout (consistent, derived):
 *   M = lean dry matter + adipose (fat / lipid fraction) + body water + reserve mass equivalent
 *       + nitrogen waste awaiting excretion + mineral pool + gut contents + cloaca contents
 * `lean` is wet mass at reference hydration, so lean dry matter = (1 - leanWaterFrac) * lean and
 * the actual water is carried by `water`.
 */
import { P } from '../params';
import type { BioState, CloacaContent, GutContent } from '../types';
import { reproSolids, reproWater } from './repro';
import { clamp } from './util';

const LEAN_WATER = P('body.leanWaterFrac');
export const LEAN_DRY = 1 - LEAN_WATER;
export const ADIPOSE_LIPID = P('body.adiposeLipidFrac');
const FAT_REF_FRAC = P('body.fatRefFrac');
const RESERVE_G_PER_KJ = P('energy.reserveGPerKJ');
const BCS_GAIN = P('body.bcsGain');
const LEAN_DEFICIT_12MO = P('dev.leanDeficitAt12mo');
const LEAN_GROWTH_TAU_D = P('dev.leanGrowthTauDays');
const START_AGE_D = P('dev.startAgeDays');
const N_FRAC = P('kidney.proteinNFrac');
const F_UA = P('kidney.uricAcidNFrac');
const UA_N = P('kidney.uricAcidNMassFrac');
const SOL_N = P('kidney.soluteNMassFrac');

const BCS_IDEAL = 3;
const BCS_MIN = 1;
const BCS_MAX = 5;

/** g urates produced per g of catabolised protein. */
export const URATE_PER_G_PROTEIN = (N_FRAC * F_UA) / UA_N;
/** g dissolved nitrogenous solutes produced per g of catabolised protein. */
export const SOLUTE_PER_G_PROTEIN = (N_FRAC * (1 - F_UA)) / SOL_N;
/**
 * Mass of excretable waste carried per g protein-equivalent in `nPool`. The carbon skeleton of
 * the catabolised protein is counted as oxidised (respiratory closure term) at catabolism.
 */
export const N_POOL_MASS_FRAC = URATE_PER_G_PROTEIN + SOLUTE_PER_G_PROTEIN;

export function refWater(bio: BioState): number {
  return LEAN_WATER * bio.lean;
}

/** Reference stored lipid at ideal condition, g. */
export function fatRef(bio: BioState): number {
  return FAT_REF_FRAC * bio.idealMass;
}

/** Fraction of the adult lean mass reached at a given age (>= 12 months). */
function leanFractionAt(ageDays: number): number {
  const since = Math.max(0, ageDays - START_AGE_D);
  return 1 - LEAN_DEFICIT_12MO * Math.exp(-since / LEAN_GROWTH_TAU_D);
}

/** Structural lean target for this individual at this age, g wet. */
export function leanTarget(idealMass: number, ageDays: number): number {
  const adultLean = idealMass - (FAT_REF_FRAC * idealMass) / ADIPOSE_LIPID;
  return adultLean * leanFractionAt(ageDays);
}

/** Geometric scale of the model, 0.99..1 from 12 months on (cube root of the lean fraction). */
export function modelScale(ageDays: number): number {
  return Math.cbrt(leanFractionAt(ageDays));
}

/** Lean + adipose, g. The basis of BMR and of the condition score. */
export function structuralMass(bio: BioState): number {
  return bio.lean + bio.fat / ADIPOSE_LIPID;
}

/** Keel / body condition score 1..5 (3 ideal; +20 % structural mass maps to 5). */
export function bodyConditionScore(bio: BioState, ageDays: number): number {
  const ideal = leanTarget(bio.idealMass, ageDays) + fatRef(bio) / ADIPOSE_LIPID;
  return clamp(BCS_IDEAL + BCS_GAIN * (structuralMass(bio) / ideal - 1), BCS_MIN, BCS_MAX);
}

export function gutMass(c: GutContent): number {
  return c.w + c.d + c.r;
}

export function cloacaFill(c: CloacaContent): number {
  return c.r + c.wFaecal + c.urates + c.urine + c.solutes;
}

/** Non-water body mass outside the gut, g (see the module comment). */
export function bodySolids(bio: BioState): number {
  return (
    LEAN_DRY * bio.lean +
    bio.fat / ADIPOSE_LIPID +
    bio.reserve * RESERVE_G_PER_KJ +
    bio.nPool * N_POOL_MASS_FRAC +
    bio.mineralPool +
    reproSolids(bio.repro)
  );
}

/** Total body mass readout, g. */
export function bodyMass(bio: BioState): number {
  return (
    bodySolids(bio) +
    bio.water +
    reproWater(bio.repro) +
    gutMass(bio.crop) +
    gutMass(bio.gastric) +
    gutMass(bio.intestine) +
    cloacaFill(bio.cloaca)
  );
}

/** Body water deficit relative to the reference, as a fraction (negative when over-hydrated). */
export function hydrationDeficitFrac(bio: BioState): number {
  const ref = refWater(bio);
  return (ref - bio.water) / ref;
}
