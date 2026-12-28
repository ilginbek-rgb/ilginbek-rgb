/**
 * Long-term body condition (dt = 60 s):
 *  - a hand-fed ration about 40 kJ/d above expenditure raises fat slowly and monotonically;
 *    the bird is not obese (BCS 5) before about three months,
 *  - a 50 % ration lowers fat day by day; there is no health penalty within 12 h, there is one
 *    within about 10 days, health never falls below the protective floor, nothing becomes NaN.
 */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import type { BioState } from '../../src/core/types';
import type { DayRecord, TimedMeal } from '../helpers/scriptedBird';
import { ScriptedBird, meanOfDays } from '../helpers/scriptedBird';

/** Cup holds water only: the bird drinks by thirst, all food is hand-fed at fixed hours. */
const WATER_ONLY = { food: [], waterMl: 150, refillHour: 6.5 };
const MEAL_HOURS = [7.5, 8.5, 9.5, 11, 12.5, 14, 15.5, 17, 18, 19];
const PELLET_KEPT = 0.9;
const PELLET_ME = 14.925;
/** Ingested pellets that balance the reference day (see bioReferenceDay), g/d. */
const BALANCED_INTAKE_G = 26;
const SURPLUS_KJ = 40;

function allFinite(bio: BioState): boolean {
  let ok = true;
  const walk = (v: unknown): void => {
    if (typeof v === 'number') ok = ok && Number.isFinite(v);
    else if (v && typeof v === 'object') Object.values(v).forEach(walk);
  };
  walk(bio);
  return ok;
}

function line(d: DayRecord): string {
  return `gün ${String(d.day).padStart(3)}: alınan ${d.energyAbsorbedKJ.toFixed(0)} kJ, harcanan ${d.energySpentKJ.toFixed(0)} kJ, yağ ${d.fatEndG.toFixed(2)} g, yağsız ${d.leanEndG.toFixed(1)} g, kütle ${d.massEndG.toFixed(1)} g, BCS ${d.bcsEnd.toFixed(2)}, sağlık ${d.healthEnd.toFixed(3)}`;
}

describe('+40 kJ/d surplus for 120 days', () => {
  const perDay = BALANCED_INTAKE_G + SURPLUS_KJ / PELLET_ME;
  const meals: TimedMeal[] = MEAL_HOURS.map((hour) => ({ hour, foodId: 'pellet', grams: perDay / MEAL_HOURS.length / PELLET_KEPT }));
  const bird = new ScriptedBird({ seed: 7, dtS: 60, idealMass: 460, plan: WATER_ONLY, timedMeals: meals });
  bird.runDays(120);
  const days = bird.days;

  it('the surplus is about 40 kJ/d at the start', () => {
    console.log(days.filter((d) => d.day === 1 || d.day % 15 === 0).map(line).join('\n'));
    const surplus = meanOfDays(days, 2, 8, (d) => d.energyAbsorbedKJ - d.energySpentKJ);
    expect(surplus).toBeGreaterThan(30);
    expect(surplus).toBeLessThan(50);
  });

  it('fat rises monotonically, day after day', () => {
    for (let i = 1; i < days.length; i++) {
      const prev = days[i - 1];
      const now = days[i];
      if (!prev || !now) continue;
      expect(now.fatEndG, `day ${now.day}`).toBeGreaterThan(prev.fatEndG);
    }
  });

  it('and slowly: well under 1 g/d, with the gain shrinking as the heavier bird spends more', () => {
    const early = (days[13]!.fatEndG - days[0]!.fatEndG) / 13;
    const late = (days[119]!.fatEndG - days[106]!.fatEndG) / 13;
    expect(early).toBeGreaterThan(0.2);
    expect(early).toBeLessThan(1.0);
    expect(late).toBeLessThan(early);
    expect(days[119]!.energySpentKJ).toBeGreaterThan(days[1]!.energySpentKJ);
  });

  it('BCS climbs but is not 5 before three months (nor at four)', () => {
    for (const d of days) expect(d.bcsEnd, `day ${d.day}`).toBeLessThan(4.5);
    expect(days[89]!.bcsEnd).toBeGreaterThan(3.3);
    for (let i = 1; i < days.length; i++) expect(days[i]!.bcsEnd).toBeGreaterThanOrEqual(days[i - 1]!.bcsEnd - 1e-9);
  });

  it('no NaN, health stays above the floor', () => {
    expect(allFinite(bird.bio)).toBe(true);
    for (const d of days) expect(d.healthEnd).toBeGreaterThan(0.8);
  });
});

describe('50 % ration for 45 days', () => {
  const offered = (0.5 * BALANCED_INTAKE_G) / PELLET_KEPT;
  const bird = new ScriptedBird({
    seed: 7,
    dtS: 60,
    idealMass: 460,
    plan: { food: [{ foodId: 'pellet', grams: offered }], waterMl: 150, refillHour: 6.5 },
  });
  const floor = P('health.floor');
  let minHealth = 1;
  let finite = true;
  bird.run(12 * 3600);
  const healthAt12h = bird.bio.health;
  const fatAt12h = bird.bio.fat;
  for (let hour = 12; hour < 45 * 24; hour++) {
    bird.run(3600);
    minHealth = Math.min(minHealth, bird.bio.health);
    finite = finite && allFinite(bird.bio);
  }
  const days = bird.days;

  it('eats the whole half ration every day', () => {
    console.log(days.filter((d) => d.day <= 12 || d.day % 5 === 0).map(line).join('\n'));
    for (const d of days) expect(d.foodG, `day ${d.day}`).toBeCloseTo(0.5 * BALANCED_INTAKE_G, 1);
    expect(bird.cupFoodG()).toBeLessThan(1e-6);
  });

  it('no health penalty within 12 h', () => {
    expect(healthAt12h).toBeGreaterThan(0.995);
    expect(fatAt12h).toBeGreaterThan(28);
  });

  it('fat falls every day until the store is gone (about 4-5 g/d at first)', () => {
    const rate = (days[0]!.fatEndG - days[4]!.fatEndG) / 4;
    expect(rate).toBeGreaterThan(3);
    expect(rate).toBeLessThan(6);
    const gone = days.findIndex((d) => d.fatEndG < 1);
    expect(gone).toBeGreaterThan(4);
    for (let i = 1; i < days.length; i++) {
      const prev = days[i - 1]!;
      const now = days[i]!;
      if (i <= gone) expect(now.fatEndG, `day ${now.day}`).toBeLessThan(prev.fatEndG);
      expect(now.fatEndG).toBeGreaterThanOrEqual(0);
    }
  });

  it('after the store is gone, hypometabolism settles at the ration: no store is rebuilt, mass stays >= 340 g', () => {
    const tail = days.slice(-10);
    for (const d of tail) {
      expect(d.fatEndG, `day ${d.day}`).toBeLessThan(3);
      expect(d.massEndG, `day ${d.day}`).toBeGreaterThan(340);
      expect(Math.abs(d.energySpentKJ - d.energyAbsorbedKJ) / d.energyAbsorbedKJ, `day ${d.day}`).toBeLessThan(0.1);
    }
  });

  it('a clear health penalty appears within about 10 days', () => {
    expect(days[2]!.healthEnd).toBeGreaterThan(0.97);
    expect(days[9]!.healthEnd).toBeLessThan(0.9);
    expect(days[9]!.bcsEnd).toBeLessThan(2.5);
  });

  it('health never falls below the protective floor, lean stops at its floor, nothing is NaN', () => {
    expect(finite).toBe(true);
    expect(minHealth).toBeGreaterThanOrEqual(floor);
    const last = days[days.length - 1]!;
    expect(last.leanEndG).toBeGreaterThan(0.69 * 420);
    expect(last.massEndG).toBeGreaterThan(250);
    expect(bird.bio.reserve).toBeGreaterThanOrEqual(0);
    expect(bird.bio.water).toBeGreaterThan(0);
  });

  it('once the stores are exhausted the bird spends only what it gets (protective mode)', () => {
    const tail = days.slice(-5);
    for (const d of tail) expect(d.energySpentKJ).toBeLessThanOrEqual(d.energyAbsorbedKJ + 1);
  });
});
