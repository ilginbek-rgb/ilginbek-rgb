/**
 * No arbitrary jumps: with dt = 1 s the per-tick change of reserve, body water, hunger and thirst
 * is bounded for a whole free-running day, and no command-like action (refill) touches BioState.
 *
 * Why these bounds (all per 1 s tick):
 *  - reserve: flight costs about 0.021 kJ/s (10 x BMR of ~2.06 W); absorption after a meal adds
 *    at most a few 0.01 kJ/s. Bound 0.05 kJ.
 *  - body water: gastric secretion, absorption, diuresis and evaporation are all first-order
 *    flows of a few 0.001 mL/s at most. Bound 0.01 mL.
 *  - hunger: one swallowed pellet bite (0.225 g) lowers the gut-emptiness term by ~0.014. Bound 0.03.
 *  - thirst: one 0.15 mL sip lowers thirst by 0.15 / (0.02 x ~280 mL) = ~0.027. Bound 0.04.
 */
import { describe, expect, it } from 'vitest';
import { computeSignals, drinkWater, ingestBite } from '../../src/core/bio/engine';
import { getFood } from '../../src/core/food';
import { PELLET_PLAN, ScriptedBird } from '../helpers/scriptedBird';

const BOUND = { reserveKJ: 0.05, waterMl: 0.01, hunger: 0.03, thirst: 0.04 };

describe('no jumps at dt = 1 s (free-running day)', () => {
  const bird = new ScriptedBird({ seed: 5, dtS: 1, idealMass: 460, plan: PELLET_PLAN });
  bird.runDays(1);
  const max = { reserveKJ: 0, waterMl: 0, hunger: 0, thirst: 0 };
  const maxQuiet = { hunger: 0, thirst: 0 };
  let bites = 0;
  let sips = 0;
  let voids = 0;
  let prev = { reserve: bird.bio.reserve, water: bird.bio.water, ...pick(bird) };

  function pick(b: ScriptedBird): { hunger: number; thirst: number } {
    const s = b.signals();
    return { hunger: s.hunger, thirst: s.thirst };
  }

  for (let i = 0; i < 86_400; i++) {
    const info = bird.step();
    bites += info.bites;
    sips += info.sips;
    if (info.voided) voids += 1;
    const now = { reserve: bird.bio.reserve, water: bird.bio.water, ...pick(bird) };
    const dHunger = Math.abs(now.hunger - prev.hunger);
    const dThirst = Math.abs(now.thirst - prev.thirst);
    max.reserveKJ = Math.max(max.reserveKJ, Math.abs(now.reserve - prev.reserve));
    max.waterMl = Math.max(max.waterMl, Math.abs(now.water - prev.water));
    max.hunger = Math.max(max.hunger, dHunger);
    max.thirst = Math.max(max.thirst, dThirst);
    if (info.bites === 0 && info.sips === 0) {
      maxQuiet.hunger = Math.max(maxQuiet.hunger, dHunger);
      maxQuiet.thirst = Math.max(maxQuiet.thirst, dThirst);
    }
    prev = now;
  }

  it('the day contained meals, drinking and droppings', () => {
    console.log(
      `dt=1 s en büyük adım değişimleri: rezerv ${max.reserveKJ.toFixed(4)} kJ, su ${max.waterMl.toFixed(4)} mL, ` +
        `açlık ${max.hunger.toFixed(4)}, susuzluk ${max.thirst.toFixed(4)}; lokma/yudum olmayan adımlarda açlık ` +
        `${maxQuiet.hunger.toFixed(5)}, susuzluk ${maxQuiet.thirst.toFixed(5)} (lokma ${bites}, yudum ${sips}, dışkı ${voids})`,
    );
    expect(bites).toBeGreaterThan(60);
    expect(sips).toBeGreaterThan(60);
    expect(voids).toBeGreaterThan(10);
  });

  it('reserve changes by at most 0.05 kJ per tick', () => {
    expect(max.reserveKJ).toBeLessThan(BOUND.reserveKJ);
  });

  it('body water changes by at most 0.01 mL per tick', () => {
    expect(max.waterMl).toBeLessThan(BOUND.waterMl);
  });

  it('hunger and thirst change by bounded steps, and only bites / sips cause the larger ones', () => {
    expect(max.hunger).toBeLessThan(BOUND.hunger);
    expect(max.thirst).toBeLessThan(BOUND.thirst);
    expect(maxQuiet.hunger).toBeLessThan(0.005);
    expect(maxQuiet.thirst).toBeLessThan(0.005);
  });
});

describe('containers and feeding never touch physiology directly', () => {
  it('refilling the virtual cup changes no BioState field and no signal', () => {
    const bird = new ScriptedBird({ seed: 5, dtS: 5, idealMass: 460, plan: PELLET_PLAN });
    bird.run(10 * 3600);
    const bioBefore = JSON.stringify(bird.bio);
    const signalsBefore = JSON.stringify(bird.signals());
    const cupBefore = bird.cupFoodG();
    bird.refill({ food: [{ foodId: 'walnut', grams: 80 }], waterMl: 500, refillHour: 6.5 });
    expect(bird.cupFoodG()).not.toBe(cupBefore);
    expect(bird.cup.waterMl).toBe(500);
    expect(JSON.stringify(bird.bio)).toBe(bioBefore);
    expect(JSON.stringify(bird.signals())).toBe(signalsBefore);
    bird.refill(null);
    expect(bird.cupFoodG()).toBe(0);
    expect(JSON.stringify(bird.bio)).toBe(bioBefore);
  });

  it('a swallowed bite or sip goes to the crop only: reserve, body water and fat are untouched', () => {
    const bird = new ScriptedBird({ seed: 5, dtS: 5, idealMass: 460, plan: null });
    bird.run(9 * 3600);
    const bio = bird.bio;
    const pellet = getFood('pellet');
    expect(pellet).toBeDefined();
    if (!pellet) return;
    const before = { reserve: bio.reserve, water: bio.water, fat: bio.fat, lean: bio.lean, crop: bio.crop.w + bio.crop.d + bio.crop.r };
    const hungerBefore = computeSignals(bio, bird.simTimeMs, bird.options).hunger;
    ingestBite(bio, pellet, 0.3);
    drinkWater(bio, 0.15);
    expect(bio.reserve).toBe(before.reserve);
    expect(bio.water).toBe(before.water);
    expect(bio.fat).toBe(before.fat);
    expect(bio.lean).toBe(before.lean);
    expect(bio.crop.w + bio.crop.d + bio.crop.r).toBeCloseTo(before.crop + 0.45, 12);
    // Hunger responds only through the pools (gut fill), by a small bounded step.
    const hungerAfter = computeSignals(bio, bird.simTimeMs, bird.options).hunger;
    expect(hungerAfter).toBeLessThanOrEqual(hungerBefore);
    expect(hungerBefore - hungerAfter).toBeLessThan(0.05);
  });

  it('the cup loses exactly what was taken: ingested + husk / crumb waste', () => {
    const bird = new ScriptedBird({
      seed: 5,
      dtS: 5,
      idealMass: 460,
      plan: { food: [{ foodId: 'pellet', grams: 40 }], waterMl: 100, refillHour: 6.5 },
    });
    bird.run(6.5 * 3600 + 5);
    const foodStart = bird.cupFoodG();
    const waterStart = bird.cup.waterMl;
    const ledgerStart = { ...bird.bio.ledger };
    bird.run(12 * 3600);
    const eaten = bird.bio.ledger.foodInG - ledgerStart.foodInG;
    const drunk = bird.bio.ledger.drinkInMl - ledgerStart.drinkInMl;
    expect(eaten).toBeGreaterThan(10);
    expect(drunk).toBeGreaterThan(5);
    expect(foodStart - bird.cupFoodG()).toBeCloseTo(eaten + bird.cup.debrisG, 9);
    expect(waterStart - bird.cup.waterMl).toBeCloseTo(drunk, 9);
    expect(bird.cup.debrisG).toBeCloseTo(eaten / 9, 6);
  });

  it('an empty cup means no intake at all', () => {
    const bird = new ScriptedBird({ seed: 5, dtS: 10, idealMass: 460, plan: null });
    bird.runDays(1);
    expect(bird.bio.ledger.foodInG).toBe(0);
    expect(bird.bio.ledger.drinkInMl).toBe(0);
    expect(bird.signals().hunger).toBeGreaterThan(0.3);
  });
});
