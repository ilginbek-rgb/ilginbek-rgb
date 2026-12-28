/**
 * dt robustness: every first-order transfer uses 1 - exp(-k dt), so daily totals must agree
 * between dt = 1 s and dt = 30 s within 3 %.
 *
 * Part 1 isolates the integrator: identical scheduled meals, drinks and sleep at both step sizes.
 * Part 2 repeats the comparison for the free-running bird (hunger / thirst / sleep thresholds
 * decide), on 6-day totals, because single free-running days differ by whole meals.
 */
import { describe, expect, it } from 'vitest';
import type { DayRecord, TimedDrink, TimedMeal } from '../helpers/scriptedBird';
import { PELLET_PLAN, ScriptedBird, meanOfDays } from '../helpers/scriptedBird';

const TOLERANCE = 0.03;
const MEAL_HOURS = [7.5, 8.5, 9.5, 11, 12.5, 14, 15.5, 17, 18, 19];
const DRINK_HOURS = [8, 9, 10.5, 12, 13.5, 15, 16.5, 18.5];

/**
 * Sum of a quantity over 1-based days [from, to]. Excretion is counted as PRODUCED (voided plus
 * the change of what waits in the cloaca), so the comparison does not depend on whether the last
 * dropping of the evening fell just before or just after midnight.
 */
type Total = (days: DayRecord[], from: number, to: number) => number;

function day(days: DayRecord[], n: number): DayRecord {
  const d = days[n - 1];
  if (!d) throw new Error(`day ${n} missing`);
  return d;
}

function voided(pick: (d: DayRecord) => number): Total {
  return (days, from, to) => meanOfDays(days, from, to, pick) * (to - from + 1);
}

function produced(pick: (d: DayRecord) => number, waiting: (d: DayRecord) => number): Total {
  return (days, from, to) => voided(pick)(days, from, to) + waiting(day(days, to)) - waiting(day(days, from - 1));
}

const QUANTITIES: Array<[string, Total]> = [
  ['energy absorbed kJ', voided((d) => d.energyAbsorbedKJ)],
  ['energy spent kJ', voided((d) => d.energySpentKJ)],
  ['food g', voided((d) => d.foodG)],
  ['drink mL', voided((d) => d.drinkMl)],
  ['metabolic water mL', voided((d) => d.metabolicWaterMl)],
  ['evaporation mL', voided((d) => d.evapMl)],
  ['excreted water mL', produced((d) => d.voidedWaterMl, (d) => d.cloacaEndWaterMl)],
  ['faecal dry g', produced((d) => d.faecalDryG, (d) => d.cloacaEndResidueG)],
  ['urates g', produced((d) => d.uratesG, (d) => d.cloacaEndUratesG)],
  ['sleep h', voided((d) => d.sleepH)],
];

function report(title: string, rows: Array<[string, number, number]>): void {
  console.log(
    [title, ...rows.map(([name, a, b]) => `  ${name.padEnd(22)} dt=1: ${a.toFixed(3).padStart(9)}  dt=30: ${b.toFixed(3).padStart(9)}  fark %${(((b - a) / a) * 100).toFixed(2)}`)].join('\n'),
  );
}

describe('daily totals, dt = 1 s vs dt = 30 s, scheduled day', () => {
  const meals: TimedMeal[] = MEAL_HOURS.map((hour) => ({ hour, foodId: 'pellet', grams: 2.9 }));
  const drinks: TimedDrink[] = DRINK_HOURS.map((hour) => ({ hour, ml: 3 }));
  const make = (dtS: number): ScriptedBird => {
    const bird = new ScriptedBird({
      seed: 4,
      dtS,
      idealMass: 460,
      plan: { food: [], waterMl: 200, refillHour: 6.5 },
      selfFeeding: false,
      timedMeals: meals,
      timedDrinks: drinks,
      fixedSleep: { fromHour: 20.25, toHour: 7 },
    });
    bird.runDays(3);
    return bird;
  };
  const fine = make(1);
  const coarse = make(30);

  it('totals of days 2-3 agree within 3 %', () => {
    const rows: Array<[string, number, number]> = QUANTITIES.map(([name, total]) => [
      name,
      total(fine.days, 2, 3),
      total(coarse.days, 2, 3),
    ]);
    report('Zaman adımı karşılaştırması — programlı gün (2.–3. gün toplamı)', rows);
    for (const [name, a, b] of rows) {
      expect(a, name).toBeGreaterThan(0);
      expect(Math.abs(b - a) / a, `${name}: ${a} vs ${b}`).toBeLessThanOrEqual(TOLERANCE);
    }
  });

  it('end states agree closely', () => {
    expect(Math.abs(fine.bio.fat - coarse.bio.fat)).toBeLessThan(0.3);
    expect(Math.abs(fine.bio.water - coarse.bio.water)).toBeLessThan(1.5);
    expect(Math.abs(fine.signals().mass - coarse.signals().mass)).toBeLessThan(2);
    expect(Math.abs(fine.bio.sleepPressure - coarse.bio.sleepPressure)).toBeLessThan(0.01);
  });
});

describe('daily totals, dt = 1 s vs dt = 30 s, free-running bird', () => {
  const make = (dtS: number): ScriptedBird => {
    const bird = new ScriptedBird({ seed: 7, dtS, idealMass: 460, plan: PELLET_PLAN });
    bird.runDays(7);
    return bird;
  };
  const fine = make(1);
  const coarse = make(30);

  it('totals of days 2-7 agree within 3 %', () => {
    const rows: Array<[string, number, number]> = QUANTITIES.map(([name, total]) => [
      name,
      total(fine.days, 2, 7),
      total(coarse.days, 2, 7),
    ]);
    report('Zaman adımı karşılaştırması — serbest kuş (2.–7. gün toplamı)', rows);
    for (const [name, a, b] of rows) {
      expect(Math.abs(b - a) / a, `${name}: ${a} vs ${b}`).toBeLessThanOrEqual(TOLERANCE);
    }
  });
});
