/**
 * Conservation. Gut dry mass and water balances are exact identities of the model and are tested
 * to 1e-6. Energy and body mass close through NAMED closure terms (conversion heat, respiratory
 * mass); those two checks verify the bookkeeping, they are not independent measurements.
 */
import { describe, expect, it } from 'vitest';
import {
  bodyMass,
  createBioState,
  drinkWater,
  ingestBite,
  setActivity,
  stepBio,
  stepBioSlow,
  voidCloaca,
} from '../../src/core/bio/engine';
import { reproEnergy, reproWater } from '../../src/core/bio/repro';
import { FOODS, foodMEkJPerG } from '../../src/core/food';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import type { ActivityLevel, BioState, Ledger, SimState } from '../../src/core/types';
import { MIXED_PLAN, ScriptedBird } from '../helpers/scriptedBird';

const TOL = 1e-6;
const DAY_S = 86_400;
const OPTIONS: SimState['options'] = {
  offlinePolicy: 'maintenance',
  birdLengthDip: 140,
  lightsOnHour: 7,
  lightsOffHour: 20,
  tzOffsetMin: 0,
  circadianOffsetMs: 0,
};
const ACTIVITIES: ActivityLevel[] = ['restQuiet', 'maintenance', 'locomotion', 'flight'];
const OFFERABLE = FOODS.filter((f) => f.offerable);

function gutDry(bio: BioState): number {
  return bio.crop.d + bio.crop.r + bio.gastric.d + bio.gastric.r + bio.intestine.d + bio.intestine.r + bio.cloaca.r;
}

function totalWater(bio: BioState): number {
  return bio.water + reproWater(bio.repro) + bio.crop.w + bio.gastric.w + bio.intestine.w + bio.cloaca.wFaecal + bio.cloaca.urine;
}

function gutEnergy(bio: BioState): number {
  return bio.crop.e + bio.gastric.e + bio.intestine.e;
}

function bodyEnergy(bio: BioState): number {
  const leanDry = 1 - P('body.leanWaterFrac');
  return (
    bio.reserve + P('energy.fatKJPerG') * bio.fat + P('energy.mePerGProteinKJ') * leanDry * bio.lean + reproEnergy(bio.repro)
  );
}

interface Baseline {
  dry: number;
  water: number;
  gutE: number;
  bodyE: number;
  mass: number;
  ledger: Ledger;
}

function baseline(bio: BioState): Baseline {
  return {
    dry: gutDry(bio),
    water: totalWater(bio),
    gutE: gutEnergy(bio),
    bodyE: bodyEnergy(bio),
    mass: bodyMass(bio),
    ledger: { ...bio.ledger },
  };
}

/** Residuals of every balance since the baseline; all should be ~0. */
function residuals(bio: BioState, b: Baseline, ingestedME: number) {
  const l = bio.ledger;
  const d = (k: keyof Ledger): number => l[k] - b.ledger[k];
  const ingestedDry = d('foodInG') - d('foodWaterInMl');
  const massIn = d('foodInG') + d('drinkInMl');
  const massOut =
    d('faecalDryOutG') + d('voidedWaterMl') + d('uratesOutG') + d('solutesOutG') + d('evapOutMl') + d('respiratoryMassOutG') + d('eggDryOutG') + d('eggWaterOutMl');
  return {
    gutDry: ingestedDry - d('absorbedDryG') - d('faecalDryOutG') - (gutDry(bio) - b.dry),
    water:
      totalWater(bio) -
      b.water -
      (d('drinkInMl') + d('foodWaterInMl') + d('metabolicWaterMl') - d('evapOutMl') - d('voidedWaterMl') - d('eggWaterOutMl')),
    gutEnergy: ingestedME - d('energyAbsorbedKJ') - (gutEnergy(bio) - b.gutE),
    // Laid eggs carry their energy away; calcium the skeleton lent (or got back) was booked with the
    // protein energy of the lean dry matter it is counted in.
    bodyEnergy:
      d('energyAbsorbedKJ') -
      d('energySpentKJ') -
      d('conversionHeatKJ') -
      d('eggEnergyOutKJ') -
      P('energy.mePerGProteinKJ') * (d('skeletonCaDrawnG') - d('skeletonCaRestoredG')) -
      (bodyEnergy(bio) - b.bodyE),
    bodyMass: bodyMass(bio) - b.mass - (massIn - massOut),
  };
}

function expectClosed(res: ReturnType<typeof residuals>, label: string): void {
  for (const [name, value] of Object.entries(res)) {
    expect(Math.abs(value), `${label}: ${name} residual ${value}`).toBeLessThan(TOL);
  }
}

/** Cumulative flows never decrease; the respiratory closure term (CO2 - O2 mass) may (fat oxidation). */
function expectMonotoneLedger(prev: Ledger, now: Ledger, label: string): void {
  for (const key of Object.keys(now) as Array<keyof Ledger>) {
    if (key === 'respiratoryMassOutG') continue;
    expect(now[key], `${label}: ledger.${key}`).toBeGreaterThanOrEqual(prev[key] - 1e-12);
  }
}

function expectFinite(bio: BioState): void {
  const walk = (v: unknown, pathName: string): void => {
    if (typeof v === 'number') expect(Number.isFinite(v), pathName).toBe(true);
    else if (v && typeof v === 'object') for (const [k, x] of Object.entries(v)) walk(x, `${pathName}.${k}`);
  };
  walk(bio, 'bio');
}

describe('conservation over a 3-day fuzz run with random meals, fasting and overfeeding', () => {
  const rng = new Rng(2024);
  const driver = new Rng(77);
  const startMs = 20_000 * 86_400_000;
  const bio = createBioState({ hatchSimMs: startMs - 365 * 86_400_000, rng, idealMass: 460 });
  const base = baseline(bio);
  let ingestedME = 0;
  let simMs = startMs;
  let prevLedger: Ledger = { ...bio.ledger };
  let slowAcc = 0;
  const hourly: Array<ReturnType<typeof residuals>> = [];
  let voids = 0;

  const dts = [1, 5, 30, 60];
  let nextCheckMs = simMs + 3_600_000;
  while (simMs < startMs + 3 * DAY_S * 1000) {
    const dayFrac = ((simMs - startMs) / 1000 / DAY_S) % 3;
    const dt = driver.pick(dts);
    // Day 1: frequent mixed bites. Day 2: long fast (water only). Day 3: heavy overfeeding.
    const biteChance = dayFrac < 1 ? 0.02 : dayFrac < 2 ? 0 : 0.2;
    if (driver.next() < biteChance * (dt / 5)) {
      const food = driver.pick(OFFERABLE);
      const grams = driver.uniform(0.05, 1.2);
      ingestBite(bio, food, grams);
      ingestedME += grams * foodMEkJPerG(food);
    }
    if (driver.next() < 0.01 * (dt / 5)) drinkWater(bio, driver.uniform(0.05, 0.6));
    if (driver.next() < 0.002) setActivity(bio, driver.pick(ACTIVITIES), driver.next() < 0.3);
    if (driver.next() < 0.004 * (dt / 5) && voidCloaca(bio, simMs, rng)) voids += 1;
    simMs += dt * 1000;
    const env = { simTimeMs: simMs, options: OPTIONS, rng, hygiene: 0.8 };
    stepBio(bio, dt, env);
    slowAcc += dt;
    if (slowAcc >= 60) {
      stepBioSlow(bio, slowAcc, env);
      slowAcc = 0;
    }
    if (simMs >= nextCheckMs) {
      nextCheckMs += 3_600_000;
      hourly.push(residuals(bio, base, ingestedME));
      expectMonotoneLedger(prevLedger, bio.ledger, `t=${(simMs - startMs) / 3_600_000} h`);
      prevLedger = { ...bio.ledger };
    }
  }

  it('actually exercised the engine', () => {
    expect(bio.ledger.foodInG).toBeGreaterThan(40);
    expect(bio.ledger.drinkInMl).toBeGreaterThan(5);
    expect(voids).toBeGreaterThan(20);
    expect(hourly.length).toBeGreaterThanOrEqual(71);
    expectFinite(bio);
  });

  it('gut dry mass: ingested dry = absorbed + voided residue + still in the gut (1e-6, every hour)', () => {
    for (const r of hourly) expect(Math.abs(r.gutDry)).toBeLessThan(TOL);
  });

  it('water: d(body + gut + cloaca) = drink + food water + metabolic - evaporation - voided (1e-6, every hour)', () => {
    for (const r of hourly) expect(Math.abs(r.water)).toBeLessThan(TOL);
  });

  it('gut energy: ME ingested = ME absorbed + ME still in the gut (energy is never discounted twice)', () => {
    for (const r of hourly) expect(Math.abs(r.gutEnergy)).toBeLessThan(TOL);
  });

  it('energy ledger closes through the named terms (spent, conversion heat, reserve, fat, lean)', () => {
    for (const r of hourly) expect(Math.abs(r.bodyEnergy)).toBeLessThan(TOL);
  });

  it('body mass closes through the computed respiratory closure term', () => {
    for (const r of hourly) expect(Math.abs(r.bodyMass)).toBeLessThan(TOL);
    expect(bio.ledger.respiratoryMassOutG).toBeGreaterThan(0);
  });
});

describe('conservation over a 3-day scripted-bird run (mixed diet, dt = 5 s)', () => {
  const bird = new ScriptedBird({ seed: 11, dtS: 5, idealMass: 460, plan: MIXED_PLAN });
  const base = baseline(bird.bio);
  const checks: Array<ReturnType<typeof residuals>> = [];
  let prevLedger: Ledger = { ...bird.bio.ledger };
  let monotone = true;
  for (let hour = 0; hour < 72; hour++) {
    bird.run(3600);
    const l = bird.bio.ledger;
    // The respiratory closure term (CO2 - O2 mass) may fall: oxidising fat consumes more O2 mass
    // than it releases as CO2. Every other entry is a cumulative flow and must not decrease.
    for (const key of Object.keys(l) as Array<keyof Ledger>) {
      if (key !== 'respiratoryMassOutG' && l[key] < prevLedger[key] - 1e-12) monotone = false;
    }
    prevLedger = { ...l };
    // The driver does not expose per-hour ME, so the gut-energy identity is used here to get the
    // ME ingested; it is checked independently against the food composition in the last test.
    const ingestedME = l.energyAbsorbedKJ - base.ledger.energyAbsorbedKJ + gutEnergy(bird.bio) - base.gutE;
    checks.push(residuals(bird.bio, base, ingestedME));
  }

  it('closes gut dry mass, water, energy and mass every hour', () => {
    checks.forEach((r, i) => expectClosed(r, `hour ${i + 1}`));
  });

  it('keeps every cumulative ledger entry non-decreasing (the respiratory closure term may fall)', () => {
    expect(monotone).toBe(true);
  });

  it('ate several foods; ME absorbed + ME in the gut equals grams x composition formula', () => {
    const eaten = bird.days.reduce<Record<string, number>>((acc, d) => {
      for (const [id, g] of Object.entries(d.foodByIdG)) acc[id] = (acc[id] ?? 0) + g;
      return acc;
    }, {});
    expect(Object.keys(eaten).length).toBeGreaterThanOrEqual(4);
    let me = 0;
    for (const [id, g] of Object.entries(eaten)) {
      const food = FOODS.find((f) => f.id === id);
      expect(food).toBeDefined();
      if (food) me += g * foodMEkJPerG(food);
    }
    const absorbedPlusGut = bird.bio.ledger.energyAbsorbedKJ + gutEnergy(bird.bio);
    expect(Math.abs(me - absorbedPlusGut)).toBeLessThan(1e-6);
  });
});
