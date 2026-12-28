/**
 * Excretion depends on what was eaten and drunk earlier, not on a timer:
 *  - no food      => droppings shrink to urates + liquid and become rare,
 *  - double food  => faecal output about doubles, with a lag (gut transit),
 *  - +30 g apple  => the liquid part of the droppings grows, faecal dry mass barely changes.
 */
import { describe, expect, it } from 'vitest';
import type { DroppingRecord, TimedMeal } from '../helpers/scriptedBird';
import { PELLET_PLAN, ScriptedBird, meanOfDays } from '../helpers/scriptedBird';

const WATER_ONLY = { food: [], waterMl: 150, refillHour: 6.5 };
const MEAL_HOURS = [7.5, 8.5, 9.5, 11, 12.5, 14, 15.5, 17, 18, 19];
const PELLET_KEPT = 0.9; // 10 % of a taken pellet bite is dropped as crumbs

function pelletMeals(ingestedPerDayG: number): TimedMeal[] {
  return MEAL_HOURS.map((hour) => ({ hour, foodId: 'pellet', grams: ingestedPerDayG / MEAL_HOURS.length / PELLET_KEPT }));
}

function sum(list: DroppingRecord[], pick: (d: DroppingRecord) => number): number {
  return list.reduce((s, d) => s + pick(d), 0);
}

describe('zero intake', () => {
  const bird = new ScriptedBird({ seed: 3, dtS: 5, idealMass: 460, plan: PELLET_PLAN });
  bird.runDays(3);
  bird.plan = WATER_ONLY;
  bird.refill();
  bird.runDays(3);
  const fed = bird.days[2];
  const fast1 = bird.days[3];
  const fast2 = bird.days[4];
  const fast3 = bird.days[5];

  it('faecal output decays to nothing within two days', () => {
    expect(fed && fast1 && fast2 && fast3).toBeTruthy();
    if (!fed || !fast1 || !fast2 || !fast3) return;
    console.log(
      bird.days
        .map((d) => `gün ${d.day}: dışkı adedi ${d.droppings}, kuru dışkı ${d.faecalDryG.toFixed(2)} g, ürat ${d.uratesG.toFixed(2)} g, sıvı ${d.droppingLiquidMl.toFixed(2)} mL`)
        .join('\n'),
    );
    expect(fed.faecalDryG).toBeGreaterThan(3);
    expect(fast1.faecalDryG).toBeLessThan(0.5 * fed.faecalDryG);
    expect(fast2.faecalDryG).toBeLessThan(0.05 * fed.faecalDryG);
    expect(fast3.faecalDryG).toBeLessThan(0.01 * fed.faecalDryG);
  });

  it('the dropping count falls', () => {
    if (!fed || !fast1 || !fast2 || !fast3) return;
    expect(fast1.droppings).toBeLessThan(0.5 * fed.droppings);
    expect(fast2.droppings).toBeLessThan(0.3 * fed.droppings);
    expect(fast3.droppings).toBeLessThan(0.3 * fed.droppings);
  });

  it('what is still voided is urates and liquid only (protein catabolism continues)', () => {
    const late = bird.droppings.filter((d) => d.day >= 5);
    expect(late.length).toBeGreaterThan(0);
    const total = sum(late, (d) => d.totalG);
    expect(sum(late, (d) => d.uratesG)).toBeGreaterThan(0.2);
    expect((sum(late, (d) => d.uratesG) + sum(late, (d) => d.liquidMl)) / total).toBeGreaterThan(0.97);
    expect(sum(late, (d) => d.faecesG) / total).toBeLessThan(0.03);
  });

  it('the bird lives on its fat meanwhile, with no jump in health', () => {
    if (!fed || !fast3) return;
    expect(fast3.fatEndG).toBeLessThan(fed.fatEndG - 15);
    expect(fast3.healthEnd).toBeGreaterThan(0.85);
  });
});

describe('doubled intake', () => {
  // Hand-fed fixed ration (no self-feeding): 13 g/d ingested for 4 days, then 26 g/d.
  const LOW = 13;
  const HIGH = 26;
  const bird = new ScriptedBird({
    seed: 3,
    dtS: 5,
    idealMass: 460,
    plan: WATER_ONLY,
    selfFeeding: false,
    timedMeals: pelletMeals(LOW),
  });
  bird.runDays(4);
  const faecalBeforeSwitch = bird.bio.ledger.faecalDryOutG + bird.bio.cloaca.r;
  bird.timedMeals = pelletMeals(HIGH);
  // First 2.5 h of the doubled diet (07:30-10:00): three doubled meals have been eaten.
  bird.run(10 * 3600);
  const arrivedEarlyHigh = bird.bio.ledger.faecalDryOutG + bird.bio.cloaca.r - faecalBeforeSwitch;
  bird.run(14 * 3600);
  bird.runDays(3);

  // Reference: the same window on the last low-ration day.
  const ref = new ScriptedBird({
    seed: 3,
    dtS: 5,
    idealMass: 460,
    plan: WATER_ONLY,
    selfFeeding: false,
    timedMeals: pelletMeals(LOW),
  });
  ref.runDays(4);
  const refBefore = ref.bio.ledger.faecalDryOutG + ref.bio.cloaca.r;
  ref.run(10 * 3600);
  const arrivedEarlyLow = ref.bio.ledger.faecalDryOutG + ref.bio.cloaca.r - refBefore;

  it('intake really doubled', () => {
    expect(meanOfDays(bird.days, 3, 4, (d) => d.foodG)).toBeCloseTo(LOW, 1);
    expect(meanOfDays(bird.days, 7, 8, (d) => d.foodG)).toBeCloseTo(HIGH, 1);
  });

  it('faecal dry output about doubles once the gut has caught up', () => {
    const low = meanOfDays(bird.days, 3, 4, (d) => d.faecalDryG);
    const high = meanOfDays(bird.days, 7, 8, (d) => d.faecalDryG);
    console.log(`Kuru dışkı: ${LOW} g/gün yemde ${low.toFixed(2)} g/gün, ${HIGH} g/gün yemde ${high.toFixed(2)} g/gün (oran ${(high / low).toFixed(2)})`);
    expect(high / low).toBeGreaterThan(1.8);
    expect(high / low).toBeLessThan(2.2);
  });

  it('but with a lag: by 10:00 on the first doubled day far less than double has arrived', () => {
    console.log(`İlk 10 saatte kloakaya ulaşan kalıntı: düşük ${arrivedEarlyLow.toFixed(3)} g, iki katına çıkınca ${arrivedEarlyHigh.toFixed(3)} g`);
    expect(arrivedEarlyLow).toBeGreaterThan(0.1);
    expect(arrivedEarlyHigh / arrivedEarlyLow).toBeGreaterThan(1.02);
    expect(arrivedEarlyHigh / arrivedEarlyLow).toBeLessThan(1.5);
    const firstHighDay = bird.days[4];
    const settled = bird.days[6];
    expect(firstHighDay && settled).toBeTruthy();
    if (!firstHighDay || !settled) return;
    expect(firstHighDay.faecalDryG).toBeLessThan(0.93 * settled.faecalDryG);
  });

  it('urates follow protein intake too', () => {
    const low = meanOfDays(bird.days, 3, 4, (d) => d.uratesG);
    const high = meanOfDays(bird.days, 7, 8, (d) => d.uratesG);
    expect(high).toBeGreaterThan(1.3 * low);
  });
});

describe('fruit day: +30 g apple on top of ad libitum pellets', () => {
  const apple: TimedMeal[] = [
    { hour: 9, foodId: 'apple', grams: 15 },
    { hour: 15, foodId: 'apple', grams: 15 },
  ];
  const base = new ScriptedBird({ seed: 7, dtS: 5, idealMass: 460, plan: PELLET_PLAN });
  const fruit = new ScriptedBird({ seed: 7, dtS: 5, idealMass: 460, plan: PELLET_PLAN, timedMeals: apple });
  base.runDays(6);
  fruit.runDays(6);
  const liquidFraction = (b: ScriptedBird): number =>
    meanOfDays(b.days, 2, 6, (d) => d.droppingLiquidMl) / meanOfDays(b.days, 2, 6, (d) => d.droppingTotalG);

  it('the apple was eaten', () => {
    expect(meanOfDays(fruit.days, 2, 6, (d) => d.foodByIdG['apple'] ?? 0)).toBeCloseTo(27, 0);
    expect(meanOfDays(fruit.days, 2, 6, (d) => d.foodWaterMl)).toBeGreaterThan(20);
  });

  it('the liquid fraction of the droppings rises by at least 30 %', () => {
    const a = liquidFraction(base);
    const b = liquidFraction(fruit);
    console.log(`Dışkıda sıvı oranı: pelet ${a.toFixed(3)}, +30 g elma ${b.toFixed(3)} (artış %${((b / a - 1) * 100).toFixed(0)})`);
    expect(b / a).toBeGreaterThanOrEqual(1.3);
  });

  it('faecal dry mass stays within +-10 %', () => {
    const a = meanOfDays(base.days, 2, 6, (d) => d.faecalDryG);
    const b = meanOfDays(fruit.days, 2, 6, (d) => d.faecalDryG);
    console.log(`Kuru dışkı: pelet ${a.toFixed(2)} g/gün, +30 g elma ${b.toFixed(2)} g/gün`);
    expect(Math.abs(b / a - 1)).toBeLessThanOrEqual(0.1);
  });

  it('the bird drinks less and eats fewer pellets (hunger compensates through the pools)', () => {
    expect(meanOfDays(fruit.days, 2, 6, (d) => d.drinkMl)).toBeLessThan(0.7 * meanOfDays(base.days, 2, 6, (d) => d.drinkMl));
    expect(meanOfDays(fruit.days, 2, 6, (d) => d.foodByIdG['pellet'] ?? 0)).toBeLessThan(
      meanOfDays(base.days, 2, 6, (d) => d.foodByIdG['pellet'] ?? 0),
    );
  });
});
