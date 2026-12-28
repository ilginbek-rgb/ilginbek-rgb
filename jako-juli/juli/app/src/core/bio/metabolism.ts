/**
 * Energy metabolism: books absorbed nutrients into the body, pays the energy expenditure from the
 * short-term reserve and (below the low mark) from body stores, converts surplus to fat.
 *
 * Energy ledger (closes through the named terms):
 *   energyAbsorbed = energySpent + conversionHeat + d(reserve) + fatKJPerG * d(fat)
 *                    + mePerGProtein * leanDry * d(lean)
 * Mass: the carbon and hydrogen of oxidised substrate leave as respiratory gases; that mass is
 * booked in `ledger.respiratoryMassOutG` as a COMPUTED closure term (it is not measured and it is
 * not an independent check).
 */
import { P } from '../params';
import type { ActivityLevel, BioState } from '../types';
import { LEAN_DRY, bodySolids, fatRef, leanTarget, structuralMass } from './body';
import type { Absorbed } from './digestion';
import { absorbCalcium } from './repro';
import { S_PER_DAY, clamp01, fracHalfLife, fracTau } from './util';

const BMR_COEF_W = Math.pow(10, P('energy.bmrLogCoef'));
const BMR_EXP = P('energy.bmrExponent');
const ACTIVITY: Record<ActivityLevel, number> = {
  sleep: P('energy.actSleep'),
  restQuiet: P('energy.actRestQuiet'),
  maintenance: P('energy.actMaintenance'),
  locomotion: P('energy.actLocomotion'),
  flight: P('energy.actFlight'),
};
const MOULT_FACTOR = P('energy.moultFactor');
const STARVE_MIN = P('energy.starveFactorMin');
const STARVE_FAT_FRAC = P('energy.starveFatFrac');
const RESERVE_MAX = P('energy.reserveMaxKJ');
const RESERVE_HI = P('energy.reserveHiKJ');
const RESERVE_LO = P('energy.reserveLoKJ');
const LIPOGENESIS_EFF = P('energy.lipogenesisEff');
const LIPOGENESIS_HL = P('energy.lipogenesisHalfLifeMin');
const MOBILISATION_MAX_BMR = P('energy.mobilisationMaxBmr');
const FAT_KJ_PER_G = P('energy.fatKJPerG');
const PROTEIN_KJ_PER_G = P('energy.mePerGProteinKJ');
const CATAB_MIN = P('energy.proteinCatabFracMin');
const CATAB_MAX = P('energy.proteinCatabFracMax');
const SPARING_FAT_G = P('energy.proteinSparingFatG');
const METABOLIC_WATER = P('energy.metabolicWaterMlPerKJ');
const REPLETION_TAU_S = P('body.leanRepletionTauDays') * S_PER_DAY;
const DEPOSIT_MAX_FRAC = P('body.proteinDepositMaxFrac');
const LEAN_FLOOR_FRAC = P('body.leanFloorFrac');
const HYPO_START_FRAC = P('energy.hypoStartLeanFrac');
const HYPO_EXP = P('energy.hypoExponent');

const J_PER_KJ = 1000;

/** Basal metabolic rate, W, from structural mass (lean + adipose). */
export function bmrWatts(bio: BioState): number {
  return BMR_COEF_W * Math.pow(structuralMass(bio), BMR_EXP);
}

/** Basal metabolic rate, kJ per day. */
export function bmrKJPerDay(bio: BioState): number {
  return (bmrWatts(bio) * S_PER_DAY) / J_PER_KJ;
}

/** Expenditure multiplier that falls toward `starveFactorMin` as the fat store runs out. */
function starveFactor(bio: BioState): number {
  const mark = STARVE_FAT_FRAC * fatRef(bio);
  return 1 - (1 - STARVE_MIN) * clamp01((mark - bio.fat) / mark);
}

/**
 * Hypometabolism of a bird living on its lean tissue: 1 while lean is above `hypoStartLeanFrac`
 * of its target, falling as a power of the remaining margin to 0 at the protective lean floor.
 * Because the draw on lean shrinks with the margin, lean approaches the floor gradually and the
 * expenditure is never cut off abruptly (no energy is spent without a source to pay for it).
 */
export function hypometabolism(bio: BioState, ageDays: number): number {
  const target = leanTarget(bio.idealMass, ageDays);
  const floor = LEAN_FLOOR_FRAC * target;
  const start = HYPO_START_FRAC * target;
  if (bio.lean >= start) return 1;
  return Math.pow(clamp01((bio.lean - floor) / (start - floor)), HYPO_EXP);
}

/** Share of protein in the energy drawn from body stores (rises as fat runs out). */
function proteinShare(fat: number): number {
  if (fat >= SPARING_FAT_G) return CATAB_MIN;
  return CATAB_MAX - (CATAB_MAX - CATAB_MIN) * clamp01(fat / SPARING_FAT_G);
}

/**
 * Draws `need` kJ from fat and lean. Returns the energy actually delivered. Catabolised protein
 * goes to `nPool`; lean never falls below the protective floor.
 */
function drawBodyStores(bio: BioState, need: number, ageDays: number): number {
  const share = proteinShare(bio.fat);
  let fromFat = need * (1 - share);
  let fromLean = need * share;
  const fatAvail = bio.fat * FAT_KJ_PER_G;
  if (fromFat > fatAvail) {
    fromLean += fromFat - fatAvail;
    fromFat = fatAvail;
  }
  const leanFloor = LEAN_FLOOR_FRAC * leanTarget(bio.idealMass, ageDays);
  const leanAvail = Math.max(0, bio.lean - leanFloor) * LEAN_DRY * PROTEIN_KJ_PER_G;
  if (fromLean > leanAvail) fromLean = leanAvail;
  const protein = fromLean / PROTEIN_KJ_PER_G;
  bio.fat -= fromFat / FAT_KJ_PER_G;
  bio.lean -= protein / LEAN_DRY;
  bio.nPool += protein;
  return fromFat + fromLean;
}

/** One metabolism step for what the intestine absorbed during the same step. */
export function stepMetabolism(bio: BioState, dtS: number, absorbed: Absorbed, ageDays: number, flightPower = 1): void {
  const ledger = bio.ledger;
  const solidsBefore = bodySolids(bio);

  // Book the absorbed nutrients. Protein is deposited only to rebuild lean toward its target.
  bio.mineralPool += absorbed.m - absorbed.ca;
  absorbCalcium(bio, absorbed.ca);
  const leanGap = Math.max(0, leanTarget(bio.idealMass, ageDays) - bio.lean);
  const demand = leanGap * LEAN_DRY * fracTau(dtS, REPLETION_TAU_S);
  const deposited = Math.min(absorbed.p * DEPOSIT_MAX_FRAC, demand);
  bio.lean += deposited / LEAN_DRY;
  bio.nPool += absorbed.p - deposited;
  bio.reserve += absorbed.e - PROTEIN_KJ_PER_G * deposited;
  ledger.energyAbsorbedKJ += absorbed.e;

  // Expenditure: reserve above the low mark first, then body stores (rate-limited), then the rest
  // of the reserve. The part that must come from the body is scaled down by hypometabolism as
  // lean nears its floor, so in a long fast the demand fades with the last store instead of
  // being cut off; what is paid from food is never scaled. Whatever still cannot be met is NOT
  // spent (protective mode, no death in v1); with the fading demand this residual only occurs
  // while the mobilisation cap binds.
  const bmr = bmrWatts(bio);
  const moult = bio.plumage.moulting ? MOULT_FACTOR : 1;
  // Flight below full speed costs more (§146): its mean power, 1 at full speed.
  const power = bio.activity === 'flight' ? flightPower : 1;
  const wanted = (bmr * ACTIVITY[bio.activity] * power * moult * starveFactor(bio) * dtS) / J_PER_KJ;
  const fromTop = Math.min(wanted, Math.max(0, bio.reserve - RESERVE_LO));
  bio.reserve -= fromTop;
  let need = (wanted - fromTop) * hypometabolism(bio, ageDays);
  const fromBody = need;
  if (need > 0) {
    const cap = (MOBILISATION_MAX_BMR * bmr * dtS) / J_PER_KJ;
    need -= drawBodyStores(bio, Math.min(need, cap), ageDays);
  }
  if (need > 0) {
    const fromRest = Math.min(need, Math.max(0, bio.reserve));
    bio.reserve -= fromRest;
    need -= fromRest;
  }
  const spent = fromTop + fromBody - need;
  ledger.energySpentKJ += spent;

  // Surplus reserve becomes fat; the inefficiency is conversion heat.
  if (bio.reserve > RESERVE_HI) {
    let x = fracHalfLife(dtS, LIPOGENESIS_HL) * (bio.reserve - RESERVE_HI);
    if (bio.reserve - x > RESERVE_MAX) x = bio.reserve - RESERVE_MAX;
    bio.reserve -= x;
    bio.fat += (LIPOGENESIS_EFF * x) / FAT_KJ_PER_G;
    ledger.conversionHeatKJ += (1 - LIPOGENESIS_EFF) * x;
  }

  const metabolicWater = METABOLIC_WATER * spent;
  bio.water += metabolicWater;
  ledger.metabolicWaterMl += metabolicWater;

  // Closure: dry mass that entered or left the body solids without another exit is respiratory.
  ledger.respiratoryMassOutG += solidsBefore + absorbed.d - bodySolids(bio) - metabolicWater;
}
