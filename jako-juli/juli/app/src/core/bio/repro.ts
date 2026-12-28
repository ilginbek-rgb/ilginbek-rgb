/**
 * The female reproductive body (added 11 Dec 2026). Pure physiology: nothing here decides what
 * the bird does, and nothing is triggered by a date, a count or a "has a nest" check.
 *
 *   light       the deep-brain photoreceptors measure the length of the day; the long-day state
 *               of the hypothalamus (TSH, DIO2, T3) follows it over a day. A tropical species:
 *               no photorefractoriness
 *   axis        the hypothalamic cells (neuro/hypo.ts) fire; LH and FSH follow their GnRH firing,
 *               prolactin their VIP firing. What makes those cells fire (maturity, the long day,
 *               the sight of a mate, being in a cavity, eggs under the brood patch, stress) is in
 *               the circuit, not here
 *   ovary       FSH recruits small yellow follicles; they make oestradiol. One at a time a
 *               follicle is selected into rapid yolk deposition; the liver makes the yolk
 *               precursors as far as oestradiol drives it, and their fat, protein and water come
 *               out of the body. A follicle whose yolk stops growing for long is resorbed. A
 *               follicle whose yolk is complete secretes progesterone under LH; through the
 *               GnRH cells that brings the LH surge, and the surge brings ovulation hours later.
 *               Nothing stops a complete follicle: once its yolk is in, it is ovulated
 *   oviduct     fertilisation (by sperm stored from a contact both birds observed) in the
 *               infundibulum, albumen in the magnum, membranes in the isthmus, shell in the shell
 *               gland from blood calcium. A finished egg is pushed out by contractions whose force
 *               needs ionised calcium; while the bird is moving they wait. An egg that does not
 *               come out is egg binding
 *   calcium     absorbed calcium enters an exchangeable buffer that sets the ionised calcium;
 *               surplus is stored in medullary bone while oestradiol is high, otherwise
 *               excreted; a deficit is made up from medullary bone and, slowly, from the rest
 *               of the skeleton
 *
 * Mass, water and energy close: what goes into yolk, albumen and shell comes out of the body's
 * pools and leaves through the ledger when the egg is laid. The carbonate of the shell is carbon
 * dioxide that is not breathed out (booked against the respiratory closure term).
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import type { BioState, Follicle, OviductEgg, ReproState } from '../types';
import { S_PER_DAY, clamp01, fracTau } from './util';

// Read here rather than imported from ./body, which imports this module.
const LEAN_DRY = 1 - P('body.leanWaterFrac');
const ADIPOSE_LIPID = P('body.adiposeLipidFrac');
/** Non-lipid mass that the body-mass readout counts with each gram of stored lipid. */
const ADIPOSE_MATRIX_PER_LIPID = 1 / ADIPOSE_LIPID - 1;
const DAYS_PER_YEAR = 365.25;
const S_PER_H = 3600;

const PUBERTY_MIN_D = P('repro.pubertyMinYears') * DAYS_PER_YEAR;
const PUBERTY_MAX_D = P('repro.pubertyMaxYears') * DAYS_PER_YEAR;
const PUBERTY_WIDTH_D = P('repro.pubertyWidthDays');
const PHOTO_CRIT = P('repro.photoCritH');
const PHOTO_FULL = P('repro.photoFullH');
const T3_TAU_S = P('repro.t3TauDays') * S_PER_DAY;
const LH_TAU_S = P('repro.lhTauH') * S_PER_H;
const FSH_TAU_S = P('repro.fshTauH') * S_PER_H;
const PRL_TAU_S = P('repro.prlTauDays') * S_PER_DAY;
const SMALL_MAX = P('repro.smallFollicleMax');
const SMALL_TAU_S = P('repro.smallFollicleTauDays') * S_PER_DAY;
const E2_BASE = P('repro.e2BasePgMl');
const E2_PEAK = P('repro.e2PeakPgMl');
const E2_FULL = P('repro.e2FullFollicles');
const E2_TAU_S = P('repro.e2TauH') * S_PER_H;
const SELECT_DAYS = P('repro.selectDays');
const SELECT_FSH = P('repro.selectFshAt');
const SELECT_FULL = P('repro.selectFshFull');
const YOLK_DAYS = P('repro.yolkDays');
const SUPPLY_E2 = P('repro.yolkSupplyE2At');
const STALL_DAYS = P('repro.atresiaStallDays');
const ATRESIA_TAU_S = P('repro.atresiaTauDays') * S_PER_DAY;
const HIER_MAX = P('repro.hierarchyMax');
const P4_TAU_S = P('repro.p4TauH') * S_PER_H;
const SURGE_LH = P('repro.surgeLh');
const SURGE_TO_OV_H = P('repro.surgeToOvulationH');
const EGG_G = P('repro.eggMassG');
const YOLK_FRAC = P('repro.yolkFrac');
const YOLK_WATER = P('repro.yolkWaterFrac');
const YOLK_LIPID = P('repro.yolkLipidFrac');
const ALB_WATER = P('repro.albumenWaterFrac');
const SHELL_CA = P('repro.shellCaG');
const CACO3_PER_CA = P('repro.shellCaCO3PerCa');
const INF_H = P('repro.infundibulumH');
const MAG_H = P('repro.magnumH');
const IST_H = P('repro.isthmusH');
const SHELL_H = P('repro.shellH');
const SHELL_FLOOR_FILL = P('repro.shellUptakeFloorFill');
const LAY_TAU_H = P('repro.layTauH');
const BINDING_H = P('repro.bindingAfterH');
const CA_LOW = P('repro.caIonLow');
const CA_HIGH = P('repro.caIonHigh');
const CA_EMPTY = P('repro.caIonEmpty');
const CA_SEVERE = P('repro.caIonSevere');
const CA_BUFFER = P('repro.caBufferG');
const CA_REG_TAU_S = P('repro.caRegTauH') * S_PER_H;
const CA_BASAL_G_PER_S = P('repro.caBasalLossMgDay') / 1000 / S_PER_DAY;
const MED_MAX = P('repro.medullaryMaxG');
const MED_MOBILE = P('repro.medullaryMobileFrac');
const STRUCT_MOBILE_G_PER_S = P('repro.structuralMobileMgH') / 1000 / S_PER_H;
const SPERM_TAU_S = P('repro.spermTauDays') * S_PER_DAY;
const SPERM_PER_CONTACT = P('repro.spermPerContact');
const SPERM_FERTILE = P('repro.spermFertileAt');
const FIRST_EGG_FORCE = P('repro.firstEggForce');
const OBESE_BCS = P('repro.obeseBcs');
const OBESE_FORCE = P('repro.obeseForce');
const FAT_KJ_PER_G = P('energy.fatKJPerG');
const PROTEIN_KJ_PER_G = P('energy.mePerGProteinKJ');

/** Wet yolk of a complete follicle, g. */
export const YOLK_FULL_G = EGG_G * YOLK_FRAC;
/** Shell mass of a complete egg (calcium carbonate), g. */
const SHELL_G = SHELL_CA * CACO3_PER_CA;
/** Wet albumen of a complete egg, g. */
export const ALBUMEN_FULL_G = EGG_G - YOLK_FULL_G - SHELL_G;
/** Calcium a shell gland lays down per second when blood calcium allows. */
const SHELL_CA_PER_S = SHELL_CA / (SHELL_H * S_PER_H);
/** Most calcium medullary bone gives per second: its share of the shell gland's demand. */
const MED_MOBILE_G_PER_S = MED_MOBILE * SHELL_CA_PER_S;

/** Individual age (days) at which this bird's axis is half way mature: one draw from its own seed. */
export function pubertyDaysFor(seed: number): number {
  return new Rng(deriveSeed(seed, 'puberty')).uniform(PUBERTY_MIN_D, PUBERTY_MAX_D);
}

export function createReproState(seed: number): ReproState {
  return {
    pubertyDays: pubertyDaysFor(seed),
    t3: 0,
    gnrh: 0,
    vip: 0,
    pom: 0,
    lh: 0,
    fsh: 0,
    prl: 0,
    e2: E2_BASE,
    p4: 0,
    smallFollicles: 0,
    selectDrive: 0,
    follicles: [],
    surgeH: -1,
    oviduct: null,
    caBufferG: CA_BUFFER / 2,
    medullaryCaG: 0,
    sperm: 0,
    eggsLaid: 0,
    broodContact: 0,
  };
}

/** Maturity of the hypothalamic–pituitary axis at an age, 0 (juvenile) .. 1. */
export function maturity(r: ReproState, ageDays: number): number {
  return 1 / (1 + Math.exp(-(ageDays - r.pubertyDays) / PUBERTY_WIDTH_D));
}

/** How long the light is on, h (from the room's light schedule). */
export function dayLengthH(lightsOnHour: number, lightsOffHour: number): number {
  return (((lightsOffHour - lightsOnHour) % 24) + 24) % 24;
}

/** The long-day signal the photoreceptors give for a day length, 0..1. */
export function photoDrive(dayH: number): number {
  return clamp01((dayH - PHOTO_CRIT) / (PHOTO_FULL - PHOTO_CRIT));
}

/** Ionised calcium, mmol/L, from the fill of the exchangeable buffer (half full = middle of the normal range). */
export function ionisedCa(r: ReproState): number {
  const f = r.caBufferG / CA_BUFFER;
  const mid = (CA_LOW + CA_HIGH) / 2;
  if (f >= 0.5) return mid + (CA_HIGH - mid) * Math.min(1, (f - 0.5) / 0.5);
  return CA_EMPTY + (mid - CA_EMPTY) * Math.max(0, f / 0.5);
}

/** Muscular weakness from low ionised calcium, 0 (none, at the bottom of the normal range) .. 1 (severe). */
export function hypocalcaemia(r: ReproState): number {
  return clamp01((CA_LOW - ionisedCa(r)) / (CA_LOW - CA_SEVERE));
}

/** A finished egg has stayed in past the time of a normal laying. */
export function eggBound(r: ReproState): boolean {
  return r.oviduct !== null && r.oviduct.stage === 'ready' && r.oviduct.heldH > BINDING_H;
}

/** Oestradiol above the non-breeding level, as a share of the way to the peak, 0..1. */
export function e2Rise(r: ReproState): number {
  return clamp01((r.e2 - E2_BASE) / (E2_PEAK - E2_BASE));
}

/** Wet mass inside the body that belongs to follicles and the egg in the oviduct, split into water and solids. */
export function reproWater(r: ReproState): number {
  let w = 0;
  for (const f of r.follicles) w += f.yolkG * YOLK_WATER;
  if (r.oviduct) w += r.oviduct.yolkG * YOLK_WATER + r.oviduct.albumenG * ALB_WATER;
  return w;
}

export function reproSolids(r: ReproState): number {
  let d = r.caBufferG + r.medullaryCaG;
  for (const f of r.follicles) d += f.yolkG * (1 - YOLK_WATER);
  if (r.oviduct) d += r.oviduct.yolkG * (1 - YOLK_WATER) + r.oviduct.albumenG * (1 - ALB_WATER) + r.oviduct.shellCaG * CACO3_PER_CA;
  return d;
}

/** Energy held in yolk and albumen inside the body, kJ. */
export function reproEnergy(r: ReproState): number {
  const yolkKJ = (g: number) => g * (1 - YOLK_WATER) * (YOLK_LIPID * FAT_KJ_PER_G + (1 - YOLK_LIPID) * PROTEIN_KJ_PER_G);
  let e = 0;
  for (const f of r.follicles) e += yolkKJ(f.yolkG);
  if (r.oviduct) e += yolkKJ(r.oviduct.yolkG) + r.oviduct.albumenG * (1 - ALB_WATER) * PROTEIN_KJ_PER_G;
  return e;
}

/**
 * Calcium the intestine took up (a part of the absorbed minerals; the share of the food's calcium
 * that is absorbed was applied when the bite was swallowed). It enters the exchangeable buffer.
 */
export function absorbCalcium(bio: BioState, caG: number): void {
  if (caG > 0) bio.repro.caBufferG += caG;
}

/** A cloacal contact both birds observed: sperm enters the storage tubules. */
export function receiveSperm(bio: BioState): void {
  bio.repro.sperm = Math.min(1, bio.repro.sperm + SPERM_PER_CONTACT * (1 - bio.repro.sperm));
}

/** What the body did in one step that the rest of the simulation has to know. */
export interface ReproEvents {
  ovulated: boolean;
  /** A laid egg: what leaves the body. */
  laid: { massG: number; fertile: boolean; shellFrac: number } | null;
}

export interface ReproEnv {
  ageDays: number;
  dayH: number;
  bcs: number;
  /** The bird is flying or walking: contractions wait. */
  moving: boolean;
}

/**
 * Takes material for `g` grams of wet yolk or albumen out of the body; returns the share of `g`
 * that the body could give (fat, lean protein and water each limit it).
 */
function drawMaterial(bio: BioState, g: number, waterFrac: number, lipidFrac: number, leanFloor: number): number {
  if (g <= 0) return 0;
  const dry = g * (1 - waterFrac);
  const lipid = dry * lipidFrac;
  const protein = dry - lipid;
  const water = g * waterFrac;
  const leanProtein = Math.max(0, bio.lean - leanFloor) * LEAN_DRY;
  let share = 1;
  if (lipid > 0) share = Math.min(share, bio.fat / lipid);
  if (protein > 0) share = Math.min(share, leanProtein / protein);
  if (water > 0) share = Math.min(share, Math.max(0, bio.water) / water);
  share = clamp01(share);
  bio.fat -= lipid * share;
  bio.lean -= (protein * share) / LEAN_DRY;
  bio.water -= water * share;
  // The readout counts adipose tissue, not lipid alone: the matrix of the emptied fat cells is
  // booked against the closure term, as when fat is oxidised.
  bio.ledger.respiratoryMassOutG += lipid * share * ADIPOSE_MATRIX_PER_LIPID;
  return share;
}

/** Gives resorbed yolk back: lipid to fat, protein to the body's protein (lean), water to body water. */
function resorb(bio: BioState, yolkG: number): void {
  const dry = yolkG * (1 - YOLK_WATER);
  bio.fat += dry * YOLK_LIPID;
  bio.ledger.respiratoryMassOutG -= dry * YOLK_LIPID * ADIPOSE_MATRIX_PER_LIPID;
  bio.lean += (dry * (1 - YOLK_LIPID)) / LEAN_DRY;
  bio.water += yolkG * YOLK_WATER;
}

function stepCalcium(bio: BioState, dtS: number, leanFloor: number): void {
  const r = bio.repro;
  const target = CA_BUFFER / 2;
  // Obligatory loss.
  const basal = Math.min(r.caBufferG, CA_BASAL_G_PER_S * dtS);
  r.caBufferG -= basal;
  bio.mineralPool += basal;
  const k = fracTau(dtS, CA_REG_TAU_S);
  if (r.caBufferG > target) {
    // Surplus: first given back to a skeleton that lent calcium before, then stored in medullary
    // bone as far as oestradiol drives it, the rest excreted.
    const surplus = (r.caBufferG - target) * k;
    const debt = Math.max(0, bio.ledger.skeletonCaDrawnG - bio.ledger.skeletonCaRestoredG);
    const toSkeleton = Math.min(surplus, debt, STRUCT_MOBILE_G_PER_S * dtS);
    bio.lean += toSkeleton / LEAN_DRY;
    bio.ledger.skeletonCaRestoredG += toSkeleton;
    const toBone = Math.min((surplus - toSkeleton) * e2Rise(r), Math.max(0, MED_MAX - r.medullaryCaG));
    r.medullaryCaG += toBone;
    r.caBufferG -= surplus;
    bio.mineralPool += surplus - toSkeleton - toBone;
  } else {
    // Deficit: made up from medullary bone, then slowly from the rest of the skeleton.
    const want = (target - r.caBufferG) * k;
    const fromMed = Math.min(want, r.medullaryCaG, MED_MOBILE_G_PER_S * dtS);
    r.medullaryCaG -= fromMed;
    // The skeleton is part of the lean (structural) mass: what it gives comes out of lean dry matter.
    const leanSpare = Math.max(0, bio.lean - leanFloor) * LEAN_DRY;
    const fromStruct = Math.min(want - fromMed, STRUCT_MOBILE_G_PER_S * dtS, leanSpare);
    bio.lean -= fromStruct / LEAN_DRY;
    bio.ledger.skeletonCaDrawnG += fromStruct;
    r.caBufferG += fromMed + fromStruct;
  }
}

function stepFollicles(bio: BioState, dtS: number, leanFloor: number): void {
  const r = bio.repro;
  const dtDays = dtS / S_PER_DAY;
  const fshEff = clamp01((r.fsh - SELECT_FSH) / (SELECT_FULL - SELECT_FSH));
  r.smallFollicles += (fshEff * SMALL_MAX - r.smallFollicles) * fracTau(dtS, SMALL_TAU_S);
  const growing = r.follicles.filter((f) => !f.atretic);
  if (r.smallFollicles >= 1 && growing.length < HIER_MAX && fshEff > 0) {
    r.selectDrive += (dtDays / SELECT_DAYS) * fshEff;
    if (r.selectDrive >= 1) {
      r.selectDrive -= 1;
      r.smallFollicles -= 1;
      r.follicles.push({ yolkG: 0, stallDays: 0, atretic: false });
    }
  } else {
    r.selectDrive = Math.max(0, r.selectDrive - dtDays / SELECT_DAYS);
  }
  const supply = clamp01((r.e2 - E2_BASE) / (SUPPLY_E2 - E2_BASE));
  const ratePerDay = YOLK_FULL_G / YOLK_DAYS;
  for (const f of r.follicles) {
    if (f.atretic) {
      const back = f.yolkG * fracTau(dtS, ATRESIA_TAU_S);
      f.yolkG -= back;
      resorb(bio, back);
      continue;
    }
    if (f.yolkG >= YOLK_FULL_G) continue;
    const want = Math.min(YOLK_FULL_G - f.yolkG, ratePerDay * supply * dtDays);
    const got = want * drawMaterial(bio, want, YOLK_WATER, YOLK_LIPID, leanFloor);
    f.yolkG += got;
    const nominal = ratePerDay * dtDays;
    f.stallDays = got < 0.2 * nominal ? f.stallDays + dtDays : 0;
    if (f.stallDays > STALL_DAYS) f.atretic = true;
  }
  r.follicles = r.follicles.filter((f) => !f.atretic || f.yolkG > 1e-3);
  for (const f of r.follicles) if (f.atretic && f.yolkG <= 1e-3) resorb(bio, f.yolkG);
  r.follicles.sort((a, b) => b.yolkG - a.yolkG);
  // Oestradiol from the small follicles and those being filled.
  const yolky = r.smallFollicles + growing.length;
  const e2Target = E2_BASE + (E2_PEAK - E2_BASE) * clamp01(yolky / E2_FULL);
  r.e2 += (e2Target - r.e2) * fracTau(dtS, E2_TAU_S);
}

/** The complete follicle, if any (the largest, not being resorbed, its yolk in). */
function matureFollicle(r: ReproState): Follicle | null {
  const f = r.follicles[0];
  return f && !f.atretic && f.yolkG >= YOLK_FULL_G - 1e-9 ? f : null;
}

function ovulate(bio: BioState, f: Follicle): OviductEgg {
  const r = bio.repro;
  r.follicles.splice(r.follicles.indexOf(f), 1);
  return {
    stage: 'infundibulum',
    hours: 0,
    yolkG: f.yolkG,
    albumenG: 0,
    shellCaG: 0,
    fertile: r.sperm >= SPERM_FERTILE,
    layProgress: 0,
    heldH: 0,
  };
}

function stepOviduct(bio: BioState, dtS: number, env: ReproEnv, leanFloor: number): ReproEvents['laid'] {
  const r = bio.repro;
  const egg = r.oviduct;
  if (!egg) return null;
  const dtH = dtS / S_PER_H;
  egg.hours += dtH;
  switch (egg.stage) {
    case 'infundibulum':
      if (egg.hours >= INF_H) {
        egg.stage = 'magnum';
        egg.hours = 0;
      }
      return null;
    case 'magnum': {
      const want = Math.min(ALBUMEN_FULL_G - egg.albumenG, (ALBUMEN_FULL_G / MAG_H) * dtH);
      egg.albumenG += want * drawMaterial(bio, want, ALB_WATER, 0, leanFloor);
      if (egg.hours >= MAG_H) {
        egg.stage = 'isthmus';
        egg.hours = 0;
      }
      return null;
    }
    case 'isthmus':
      if (egg.hours >= IST_H) {
        egg.stage = 'shell';
        egg.hours = 0;
      }
      return null;
    case 'shell': {
      // The shell gland takes blood calcium at its full rate while the buffer is at least half full,
      // less and less as it empties, none below the floor: the blood's calcium is defended and
      // a shell that the diet and bone cannot supply stays thin.
      const fill = r.caBufferG / CA_BUFFER;
      const rate = clamp01((fill - SHELL_FLOOR_FILL) / (0.5 - SHELL_FLOOR_FILL));
      const want = Math.min(SHELL_CA - egg.shellCaG, SHELL_CA_PER_S * rate * dtS);
      const took = Math.max(0, Math.min(want, r.caBufferG - SHELL_FLOOR_FILL * CA_BUFFER));
      r.caBufferG -= took;
      egg.shellCaG += took;
      // The carbonate is carbon dioxide kept instead of breathed out.
      bio.ledger.respiratoryMassOutG -= took * (CACO3_PER_CA - 1);
      // The time of laying is set by the clock that ovulation started, not by the shell.
      if (egg.hours >= SHELL_H) {
        egg.stage = 'ready';
        egg.hours = 0;
      }
      return null;
    }
    case 'ready': {
      egg.heldH += dtH;
      if (env.moving) return null;
      const muscle = 1 - hypocalcaemia(r);
      const first = r.eggsLaid === 0 ? FIRST_EGG_FORCE : 1;
      const obese = env.bcs > OBESE_BCS ? OBESE_FORCE : 1;
      egg.layProgress += (muscle * first * obese * dtH) / LAY_TAU_H;
      if (egg.layProgress < 1) return null;
      return layEgg(bio, egg);
    }
  }
  return null;
}

function layEgg(bio: BioState, egg: OviductEgg): NonNullable<ReproEvents['laid']> {
  const r = bio.repro;
  const yolkDry = egg.yolkG * (1 - YOLK_WATER);
  const albDry = egg.albumenG * (1 - ALB_WATER);
  const shell = egg.shellCaG * CACO3_PER_CA;
  const water = egg.yolkG * YOLK_WATER + egg.albumenG * ALB_WATER;
  const energy = yolkDry * (YOLK_LIPID * FAT_KJ_PER_G + (1 - YOLK_LIPID) * PROTEIN_KJ_PER_G) + albDry * PROTEIN_KJ_PER_G;
  bio.ledger.eggDryOutG += yolkDry + albDry + shell;
  bio.ledger.eggWaterOutMl += water;
  bio.ledger.eggEnergyOutKJ += energy;
  r.oviduct = null;
  r.eggsLaid += 1;
  return { massG: yolkDry + albDry + shell + water, fertile: egg.fertile, shellFrac: egg.shellCaG / SHELL_CA };
}

/**
 * One slow step of the reproductive body (any length up to an hour or so). The hypothalamic
 * firing (`gnrh`, `vip`) must have been written by the circuit for this step.
 */
export function stepRepro(bio: BioState, dtS: number, env: ReproEnv, leanFloor: number): ReproEvents {
  const r = bio.repro;
  const events: ReproEvents = { ovulated: false, laid: null };
  if (!(dtS > 0)) return events;
  r.t3 += (photoDrive(env.dayH) - r.t3) * fracTau(dtS, T3_TAU_S);
  r.lh += (r.gnrh - r.lh) * fracTau(dtS, LH_TAU_S);
  r.fsh += (r.gnrh - r.fsh) * fracTau(dtS, FSH_TAU_S);
  r.prl += (r.vip - r.prl) * fracTau(dtS, PRL_TAU_S);
  r.sperm *= Math.exp(-dtS / SPERM_TAU_S);

  stepFollicles(bio, dtS, leanFloor);
  const mature = matureFollicle(r);
  r.p4 += ((mature ? r.lh : 0) - r.p4) * fracTau(dtS, P4_TAU_S);
  if (mature) {
    if (r.surgeH < 0 && r.lh >= SURGE_LH) r.surgeH = 0;
    if (r.surgeH >= 0) r.surgeH += dtS / S_PER_H;
    // One egg at a time goes down the oviduct: the next ovum waits until the last egg is laid.
    if (r.surgeH >= SURGE_TO_OV_H && r.oviduct === null) {
      r.oviduct = ovulate(bio, mature);
      r.surgeH = -1;
      events.ovulated = true;
    }
  } else {
    r.surgeH = -1;
  }
  events.laid = stepOviduct(bio, dtS, env, leanFloor);
  stepCalcium(bio, dtS, leanFloor);
  return events;
}
