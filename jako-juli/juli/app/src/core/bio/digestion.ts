/**
 * Gut transit and absorption: crop -> gastric -> intestine -> cloaca.
 *
 * Mass rules:
 *  - A bite of mass m adds exactly m to the crop (water + digestible dry matter + residue).
 *  - Metabolisable energy is computed once at ingestion and rides with the digestible fraction;
 *    it is credited in proportion as that fraction is absorbed (never discounted again).
 *  - All transfers are exact first-order fractions applied in a fixed order.
 */
import { foodMEkJPerG } from '../food';
import { P } from '../params';
import type { BioState, FoodItem, GutContent } from '../types';
import { gutMass, refWater } from './body';
import { foodCaMgPer100G } from './foodCalcium';
import { clamp01, fracHalfLife } from './util';

const CROP_SOLIDS_HL = P('gut.cropSolidsHalfLifeMin');
const CROP_WATER_HL = P('gut.cropWaterHalfLifeMin');
const GASTRIC_CAP = P('gut.gastricCapacityG');
const GASTRIC_HL = P('gut.gastricHalfLifeMin');
const GASTRIC_WATER_FRAC = P('gut.gastricWaterFrac');
const GASTRIC_FREE_WATER_HL = P('gut.gastricFreeWaterHalfLifeMin');
const SECRETION_HL = P('gut.secretionHalfLifeMin');
const ABSORPTION_HL = P('gut.absorptionHalfLifeMin');
const WATER_ABSORPTION_HL = P('gut.waterAbsorptionHalfLifeMin');
const TRANSIT_HL = P('gut.transitHalfLifeMin');
export const RESIDUE_WATER_HOLD = P('gut.residueWaterHoldMlPerG');
const MOT_SLEEP = P('gut.motilitySleep');
const MOT_REST = P('gut.motilityRest');
const MOT_ACTIVE = P('gut.motilityActive');
const MOT_STRESS = P('gut.motilityStress');
const MOT_STRESS_THRESHOLD = P('gut.motilityStressThreshold');
const WATER_FLOOR_FRAC = P('water.protectFloorFrac');
const CA_ABSORB = P('repro.caAbsorbFrac');
const MG_PER_G = 1000;

const PERCENT = 100;
const DEFAULT_TINT: [number, number, number] = [118, 104, 66];

/** What left the intestine by absorption during one step. */
export interface Absorbed {
  /** Dry matter, g. */
  d: number;
  /** Metabolisable energy, kJ. */
  e: number;
  /** Protein, g. */
  p: number;
  /** Minerals, g. */
  m: number;
  /** Calcium, g (a part of `m`). */
  ca: number;
}

export function emptyGut(): GutContent {
  return { w: 0, d: 0, r: 0, e: 0, p: 0, m: 0, ca: 0, tint: [...DEFAULT_TINT] };
}

/** Mass-weighted mixing of residue tints. */
function mixTint(into: [number, number, number], intoR: number, from: [number, number, number], addR: number): void {
  const total = intoR + addR;
  if (total <= 0 || addR <= 0) return;
  into[0] = (into[0] * intoR + from[0] * addR) / total;
  into[1] = (into[1] * intoR + from[1] * addR) / total;
  into[2] = (into[2] * intoR + from[2] * addR) / total;
}

/** Target water content of the gastric compartment for its current solids, mL. */
export function gastricWaterTarget(g: GutContent): number {
  return ((g.d + g.r) * GASTRIC_WATER_FRAC) / (1 - GASTRIC_WATER_FRAC);
}

/**
 * Adds one swallowed bite to the crop. The cup accounting (bite + waste) belongs to the caller.
 * Residue is taken by difference so that water + digestible + residue equals `grams` exactly.
 */
export function ingestBite(bio: BioState, food: FoodItem, grams: number): void {
  if (!(grams > 0)) return;
  if (!food.offerable) throw new Error(`ingestBite: "${food.id}" is not offerable`);
  const w = (grams * food.water) / PERCENT;
  const protein = ((grams * food.protein) / PERCENT) * food.digestP;
  const fat = ((grams * food.fat) / PERCENT) * food.digestF;
  const carb = ((grams * food.nfe) / PERCENT) * food.digestC;
  const mineral = ((grams * food.ash) / PERCENT) * food.digestAsh;
  // Calcium that the intestine will take up: a part of the absorbable minerals.
  const ca = Math.min(mineral, (grams * foodCaMgPer100G(food.id)) / PERCENT / MG_PER_G * CA_ABSORB);
  const d = protein + fat + carb + mineral;
  const r = Math.max(0, grams - w - d);
  const crop = bio.crop;
  mixTint(crop.tint, crop.r, food.faecesTint, r);
  crop.w += w;
  crop.d += d;
  crop.r += r;
  crop.e += grams * foodMEkJPerG(food);
  crop.p += protein;
  crop.m += mineral;
  crop.ca += ca;
  bio.ledger.foodInG += grams;
  bio.ledger.foodWaterInMl += w;
  let today = bio.intakeHistory[0];
  if (!today) {
    today = {};
    bio.intakeHistory.unshift(today);
  }
  today[food.category] = (today[food.category] ?? 0) + grams;
}

/** A sip goes to the crop as free water. */
export function drinkWater(bio: BioState, ml: number): void {
  if (!(ml > 0)) return;
  bio.crop.w += ml;
  bio.ledger.drinkInMl += ml;
}

function moveSolids(from: GutContent, to: GutContent, f: number): void {
  if (f <= 0) return;
  const r = from.r * f;
  mixTint(to.tint, to.r, from.tint, r);
  const d = from.d * f;
  const e = from.e * f;
  const p = from.p * f;
  const m = from.m * f;
  const ca = from.ca * f;
  from.r -= r;
  from.d -= d;
  from.e -= e;
  from.p -= p;
  from.m -= m;
  from.ca -= ca;
  to.r += r;
  to.d += d;
  to.e += e;
  to.p += p;
  to.m += m;
  to.ca += ca;
}

function moveWater(from: GutContent, to: GutContent, f: number): void {
  const w = from.w * f;
  from.w -= w;
  to.w += w;
}

function motility(bio: BioState): number {
  let mot = MOT_REST;
  if (bio.asleep) mot = MOT_SLEEP;
  else if (bio.activity === 'locomotion' || bio.activity === 'flight') mot = MOT_ACTIVE;
  return bio.stress > MOT_STRESS_THRESHOLD ? mot * MOT_STRESS : mot;
}

/** One gut step. Returns what was absorbed; the caller (metabolism) books it into the body. */
export function stepGut(bio: BioState, dtS: number): Absorbed {
  const { crop, gastric, intestine, cloaca } = bio;
  const mot = motility(bio);

  // Crop -> gastric: solids are throttled by gastric fill, free water passes quickly.
  const gate = clamp01(1 - gutMass(gastric) / GASTRIC_CAP);
  moveSolids(crop, gastric, fracHalfLife(dtS, CROP_SOLIDS_HL, mot * gate));
  moveWater(crop, gastric, fracHalfLife(dtS, CROP_WATER_HL));

  // Gastric secretion from body water toward the target water fraction.
  const want = fracHalfLife(dtS, SECRETION_HL) * Math.max(0, gastricWaterTarget(gastric) - gastric.w);
  const spare = Math.max(0, bio.water - WATER_FLOOR_FRAC * refWater(bio));
  const secretion = Math.min(want, spare);
  bio.water -= secretion;
  gastric.w += secretion;

  // Gastric -> intestine. Water above the target fraction is free liquid and leaves quickly;
  // the rest travels with the solids.
  const fGastric = fracHalfLife(dtS, GASTRIC_HL, mot);
  const freeGastric = Math.max(0, gastric.w - gastricWaterTarget(gastric));
  const waterOut = (gastric.w - freeGastric) * fGastric + freeGastric * fracHalfLife(dtS, GASTRIC_FREE_WATER_HL);
  moveSolids(gastric, intestine, fGastric);
  gastric.w -= waterOut;
  intestine.w += waterOut;

  // Intestinal absorption of the digestible fraction (energy, protein, minerals ride with it).
  const fAbs = fracHalfLife(dtS, ABSORPTION_HL);
  const absorbed: Absorbed = {
    d: intestine.d * fAbs,
    e: intestine.e * fAbs,
    p: intestine.p * fAbs,
    m: intestine.m * fAbs,
    ca: intestine.ca * fAbs,
  };
  intestine.d -= absorbed.d;
  intestine.e -= absorbed.e;
  intestine.p -= absorbed.p;
  intestine.m -= absorbed.m;
  intestine.ca -= absorbed.ca;
  bio.ledger.absorbedDryG += absorbed.d;

  // Water not held by the residue is absorbed into body water.
  const freeWater = Math.max(0, intestine.w - RESIDUE_WATER_HOLD * intestine.r);
  const waterAbsorbed = fracHalfLife(dtS, WATER_ABSORPTION_HL) * freeWater;
  intestine.w -= waterAbsorbed;
  bio.water += waterAbsorbed;

  // Residue and the water travelling with it move on to the cloaca.
  const fTransit = fracHalfLife(dtS, TRANSIT_HL, mot);
  const r = intestine.r * fTransit;
  const w = intestine.w * fTransit;
  mixTint(cloaca.tint, cloaca.r, intestine.tint, r);
  intestine.r -= r;
  intestine.w -= w;
  cloaca.r += r;
  cloaca.wFaecal += w;

  return absorbed;
}
