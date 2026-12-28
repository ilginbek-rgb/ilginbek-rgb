/**
 * Reference-day bands from the build brief (after the second fact-check), asserted on the mean of
 * days 2-7 of a 7-day free run (scripted bird, ideal mass 460 g => about 450 g on the scale,
 * pellet diet, dt = 1 s). The same bands are then checked for individuals at the ends of the
 * ideal-mass clamp (410 g and 520 g); only the 450 g-specific values (mass, BMR, evaporation
 * ~20 mL/d) are scaled. The per-day budget table is printed so the numbers are visible in the log.
 */
import { beforeAll, describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import type { DayRecord } from '../helpers/scriptedBird';
import { MIXED_PLAN, PELLET_PLAN, ScriptedBird, formatBudgetTable, meanOfDays } from '../helpers/scriptedBird';

function inBand(value: number, lo: number, hi: number, label: string): void {
  expect(value, `${label} = ${value.toFixed(3)} not in [${lo}, ${hi}]`).toBeGreaterThanOrEqual(lo);
  expect(value, `${label} = ${value.toFixed(3)} not in [${lo}, ${hi}]`).toBeLessThanOrEqual(hi);
}

/** Water drunk + preformed food water + metabolic water, mL/d. */
const turnover = (d: DayRecord): number => d.drinkMl + d.foodWaterMl + d.metabolicWaterMl;

/** Whole-dropping moisture (faeces + urates + urine together), as in the grey parrot trial. */
function droppingMoisture(days: DayRecord[], from: number, to: number): number {
  const water = meanOfDays(days, from, to, (d) => d.voidedWaterMl);
  const solids = meanOfDays(days, from, to, (d) => d.faecalDryG + d.uratesG + d.solutesG);
  return water / (water + solids);
}

/** Evaporative loss at 450 g is ~20 mL/d (upper allometric value); scaled by M^0.701 for other sizes. */
function evapTargetMl(massG: number): number {
  return 20 * Math.pow(massG / 450, 0.701);
}

describe('reference day, pellet diet (mean of days 2-7)', () => {
  let bird: ScriptedBird;
  let days: DayRecord[];
  const mean = (pick: (d: DayRecord) => number): number => meanOfDays(days, 2, 7, pick);

  beforeAll(() => {
    bird = new ScriptedBird({ seed: 7, dtS: 1, idealMass: 460, plan: PELLET_PLAN });
    bird.runDays(7);
    days = bird.days;
    console.log(formatBudgetTable(days, 'Referans gün — pelet, dt = 1 s, 7 gün'));
  });

  it('ran seven complete days on a bird of about 450 g', () => {
    expect(days).toHaveLength(7);
    inBand(mean((d) => d.massEndG), 440, 460, 'body mass g');
  });

  it('energy absorbed 340-440 kJ/d', () => {
    inBand(mean((d) => d.energyAbsorbedKJ), 340, 440, 'energy absorbed kJ/d');
  });

  it('energy spent 340-440 kJ/d and DEE/BMR 1.9-2.5', () => {
    inBand(mean((d) => d.energySpentKJ), 340, 440, 'energy spent kJ/d');
    inBand(mean((d) => d.energySpentKJ) / mean((d) => d.bmrKJ), 1.9, 2.5, 'DEE/BMR');
    inBand(mean((d) => d.bmrKJ), 170, 185, 'BMR kJ/d');
  });

  it('energy in and out agree within 8 % of intake, with or without conversion heat', () => {
    const intake = mean((d) => d.energyAbsorbedKJ);
    const spent = mean((d) => d.energySpentKJ);
    const heat = mean((d) => d.conversionHeatKJ);
    expect(Math.abs(intake - spent) / intake).toBeLessThanOrEqual(0.08);
    expect(Math.abs(intake - spent - heat) / intake).toBeLessThanOrEqual(0.08);
  });

  it('weight is stable: |d mass| < 1.5 g/d averaged over days 2-7', () => {
    const first = days[0];
    const last = days[6];
    expect(first && last).toBeTruthy();
    if (!first || !last) return;
    expect(Math.abs(last.massEndG - first.massEndG) / 6).toBeLessThan(1.5);
    expect(Math.abs(last.fatEndG - first.fatEndG) / 6).toBeLessThan(0.5);
  });

  it('pellet intake 23-32 g/d', () => {
    inBand(mean((d) => d.foodG), 23, 32, 'pellet intake g/d');
  });

  it('water: turnover 30-65 mL/d, drinking 20-50 mL/d, evaporation ~20 mL/d, droppings 70-80 % water', () => {
    inBand(mean(turnover), 30, 65, 'water turnover mL/d');
    inBand(mean((d) => d.drinkMl), 20, 50, 'drinking mL/d');
    inBand(mean((d) => d.evapMl), 18, 22, 'evaporation mL/d');
    inBand(droppingMoisture(days, 2, 7), 0.7, 0.8, 'whole-dropping moisture');
    // Water out balances water in on average (exact balance is tested in bioConservation).
    const out = mean((d) => d.evapMl + d.voidedWaterMl);
    const into = mean((d) => d.drinkMl + d.foodWaterMl + d.metabolicWaterMl);
    expect(Math.abs(out - into) / into).toBeLessThan(0.05);
  });

  it('faecal dry mass 3-7 g/d and urates 0.6-2.0 g/d', () => {
    inBand(mean((d) => d.faecalDryG), 3, 7, 'faecal dry g/d');
    inBand(mean((d) => d.uratesG), 0.6, 2.0, 'urates g/d');
  });

  it('12-30 droppings per day, each made of faeces + urates + liquid', () => {
    inBand(mean((d) => d.droppings), 12, 30, 'droppings/d');
    for (const d of days.slice(1)) inBand(d.droppings, 12, 30, `droppings on day ${d.day}`);
    const daytime = bird.droppings.filter((x) => x.day >= 2 && !x.asleep);
    expect(daytime.length).toBeGreaterThan(60);
    for (const x of daytime) {
      expect(x.faecesG).toBeGreaterThan(0);
      expect(x.uratesG).toBeGreaterThan(0);
      expect(x.liquidMl).toBeGreaterThan(0);
    }
  });

  it('the first dropping after waking is at least twice the daytime median, every day', () => {
    for (const d of days.slice(1)) {
      expect(d.firstMorningG, `day ${d.day}`).not.toBeNull();
      expect(d.daytimeMedianG, `day ${d.day}`).toBeGreaterThan(0);
      expect(d.firstMorningG ?? 0, `day ${d.day}`).toBeGreaterThanOrEqual(2 * d.daytimeMedianG);
    }
  });

  it('sleeps 10-12.5 h/d', () => {
    inBand(mean((d) => d.sleepH), 10, 12.5, 'sleep h/d');
  });

  it('eats 6-14 meals in roughly 45-120 min of feeding time, ending meals by satiety', () => {
    inBand(mean((d) => d.meals), 6, 14, 'meals/d');
    inBand(mean((d) => d.feedingMin), 45, 120, 'feeding min/d');
    expect(bird.cupFoodG()).toBeGreaterThan(10);
  });

  it('prices flight at ~12 x BMR (sustained flapping flight 8-14 x BMR)', () => {
    inBand(P('energy.actFlight'), 10, 14, 'flight multiplier');
  });

  it('follows the reference time budget', () => {
    inBand(mean((d) => d.activityH.restQuiet), 4.5, 7, 'quiet rest h');
    inBand(mean((d) => d.activityH.maintenance), 4.5, 7.5, 'maintenance h');
    inBand(mean((d) => d.activityH.locomotion), 1, 2, 'locomotion h');
    inBand(mean((d) => d.activityH.flight) * 60, 4, 9, 'flight min');
  });

  it('stays healthy and at ideal condition', () => {
    for (const d of days) {
      expect(d.healthEnd).toBeGreaterThan(0.98);
      inBand(d.bcsEnd, 2.8, 3.2, `BCS day ${d.day}`);
    }
  });
});

describe.each([410, 520])('reference day, pellet diet, individual of ideal mass %i g (mean of days 2-7)', (idealMass) => {
  let bird: ScriptedBird;
  let days: DayRecord[];
  const mean = (pick: (d: DayRecord) => number): number => meanOfDays(days, 2, 7, pick);

  beforeAll(() => {
    bird = new ScriptedBird({ seed: 7, dtS: 1, idealMass, plan: PELLET_PLAN });
    bird.runDays(7);
    days = bird.days;
    console.log(formatBudgetTable(days, `Referans gün — pelet, ideal kütle ${idealMass} g, dt = 1 s, 7 gün`));
  });

  it('is near its own ideal mass and keeps it', () => {
    inBand(mean((d) => d.massEndG), idealMass - 15, idealMass + 5, 'body mass g');
    const first = days[0];
    const last = days[6];
    expect(first && last).toBeTruthy();
    if (!first || !last) return;
    expect(Math.abs(last.massEndG - first.massEndG) / 6).toBeLessThan(1.5);
    for (const d of days) inBand(d.bcsEnd, 2.8, 3.2, `BCS day ${d.day}`);
  });

  it('energy in the 340-440 kJ/d band, DEE/BMR 1.9-2.5, balanced within 8 %', () => {
    const intake = mean((d) => d.energyAbsorbedKJ);
    const spent = mean((d) => d.energySpentKJ);
    inBand(intake, 340, 440, 'energy absorbed kJ/d');
    inBand(spent, 340, 440, 'energy spent kJ/d');
    inBand(spent / mean((d) => d.bmrKJ), 1.9, 2.5, 'DEE/BMR');
    expect(Math.abs(intake - spent) / intake).toBeLessThanOrEqual(0.08);
  });

  it('intake and water stay in the pellet bands; evaporation scales with size', () => {
    inBand(mean((d) => d.foodG), 23, 32, 'pellet intake g/d');
    inBand(mean(turnover), 30, 65, 'water turnover mL/d');
    inBand(mean((d) => d.drinkMl), 20, 50, 'drinking mL/d');
    const target = evapTargetMl(mean((d) => d.massEndG));
    inBand(mean((d) => d.evapMl), 0.9 * target, 1.1 * target, 'evaporation mL/d');
    inBand(droppingMoisture(days, 2, 7), 0.7, 0.8, 'whole-dropping moisture');
  });

  it('excretion, droppings, sleep and meals stay in the reference bands', () => {
    inBand(mean((d) => d.faecalDryG), 3, 7, 'faecal dry g/d');
    inBand(mean((d) => d.uratesG), 0.6, 2.0, 'urates g/d');
    for (const d of days.slice(1)) inBand(d.droppings, 12, 30, `droppings on day ${d.day}`);
    for (const d of days.slice(1)) {
      expect(d.firstMorningG ?? 0, `day ${d.day}`).toBeGreaterThanOrEqual(2 * d.daytimeMedianG);
    }
    inBand(mean((d) => d.sleepH), 10, 12.5, 'sleep h/d');
    inBand(mean((d) => d.meals), 6, 14, 'meals/d');
    inBand(mean((d) => d.feedingMin), 45, 120, 'feeding min/d');
    for (const d of days) expect(d.healthEnd).toBeGreaterThan(0.98);
  });
});

describe('reference day, mixed diet (pellets + vegetables + fruit + walnut, mean of days 2-5)', () => {
  let bird: ScriptedBird;
  let days: DayRecord[];
  let pelletDays: DayRecord[];
  const mean = (pick: (d: DayRecord) => number): number => meanOfDays(days, 2, 5, pick);

  beforeAll(() => {
    bird = new ScriptedBird({ seed: 7, dtS: 2, idealMass: 460, plan: MIXED_PLAN });
    bird.runDays(5);
    days = bird.days;
    console.log(formatBudgetTable(days, 'Referans gün — karışık diyet, dt = 2 s, 5 gün'));
    const pellet = new ScriptedBird({ seed: 7, dtS: 2, idealMass: 460, plan: PELLET_PLAN });
    pellet.runDays(5);
    pelletDays = pellet.days;
  });

  it('eats every offered food', () => {
    for (const id of ['pellet', 'carrot', 'broccoli', 'apple', 'walnut']) {
      expect(mean((d) => d.foodByIdG[id] ?? 0), id).toBeGreaterThan(0.3);
    }
    expect(mean((d) => d.foodByIdG['pellet'] ?? 0)).toBeGreaterThan(15);
  });

  it('keeps energy in band and balanced', () => {
    const intake = mean((d) => d.energyAbsorbedKJ);
    const spent = mean((d) => d.energySpentKJ);
    inBand(intake, 340, 440, 'energy absorbed kJ/d');
    inBand(spent, 340, 440, 'energy spent kJ/d');
    expect(Math.abs(intake - spent) / intake).toBeLessThanOrEqual(0.08);
  });

  it('gets more water from food and drinks less than on pellets alone', () => {
    inBand(mean(turnover), 30, 65, 'water turnover mL/d');
    const foodWater = mean((d) => d.foodWaterMl);
    const pelletFoodWater = meanOfDays(pelletDays, 2, 5, (d) => d.foodWaterMl);
    const pelletDrink = meanOfDays(pelletDays, 2, 5, (d) => d.drinkMl);
    console.log(`Karışık diyet: içme ${mean((d) => d.drinkMl).toFixed(1)} mL/gün (yalnız pelet ${pelletDrink.toFixed(1)}), yem suyu ${foodWater.toFixed(1)} mL/gün`);
    expect(foodWater).toBeGreaterThan(8);
    // Extra food water replaces drinking at least half for half.
    expect(mean((d) => d.drinkMl)).toBeLessThan(pelletDrink - 0.5 * (foodWater - pelletFoodWater));
  });

  it('keeps excretion in the reference bands', () => {
    inBand(mean((d) => d.faecalDryG), 3, 7, 'faecal dry g/d');
    inBand(mean((d) => d.uratesG), 0.6, 2.0, 'urates g/d');
    inBand(mean((d) => d.droppings), 12, 30, 'droppings/d');
  });
});

describe('gut transit of a marked meal', () => {
  it('first residue (5 % of the marker) reaches the cloaca after 45-180 min', () => {
    // A fasted bird (empty gut) kept awake at quiet rest gets one 3 g pellet meal at 08:00.
    const bird = new ScriptedBird({
      seed: 3,
      dtS: 1,
      idealMass: 460,
      plan: null,
      activity: 'restQuiet',
      fixedSleep: { fromHour: 0, toHour: 7 },
    });
    bird.run(8 * 3600);
    expect(bird.bio.ledger.foodInG).toBe(0);
    bird.giveMeal('pellet', 3);
    const startMs = bird.simTimeMs;
    let first = -1;
    let half = -1;
    for (let i = 0; i < 10 * 3600 && half < 0; i++) {
      bird.step();
      const bio = bird.bio;
      if (bio.ledger.foodInG < 2.69) continue;
      const arrived = bio.cloaca.r + bio.ledger.faecalDryOutG;
      const total = arrived + bio.crop.r + bio.gastric.r + bio.intestine.r;
      const minutes = (bird.simTimeMs - startMs) / 60_000;
      if (first < 0 && arrived >= 0.05 * total) first = minutes;
      if (half < 0 && arrived >= 0.5 * total) half = minutes;
    }
    console.log(`İşaretli öğün: kalıntının %5'i ${first.toFixed(0)} dk, %50'si ${half.toFixed(0)} dk sonra kloakada`);
    inBand(first, 45, 180, 'first appearance min');
    inBand(half, 90, 360, 'median arrival min');
  });

  it('the crop of a fasted bird is (almost) empty 2-3 h after a 3 g meal, but not after 1 h', () => {
    // Comparison: the clinical rule that a 2-3 h fast empties a parrot's crop (not a measurement).
    const bird = new ScriptedBird({
      seed: 3,
      dtS: 1,
      idealMass: 460,
      plan: null,
      activity: 'restQuiet',
      fixedSleep: { fromHour: 0, toHour: 7 },
    });
    bird.run(8 * 3600);
    bird.giveMeal('pellet', 3);
    const cropG = (): number => bird.bio.crop.w + bird.bio.crop.d + bird.bio.crop.r;
    bird.run(3600);
    const at1h = cropG();
    bird.run(2 * 3600);
    const at3h = cropG();
    console.log(`Kursak: 3 g öğünden 1 sa sonra ${at1h.toFixed(2)} g, 3 sa sonra ${at3h.toFixed(2)} g`);
    expect(at1h).toBeGreaterThan(0.15 * 3);
    expect(at3h).toBeLessThan(0.05 * 3);
  });
});
