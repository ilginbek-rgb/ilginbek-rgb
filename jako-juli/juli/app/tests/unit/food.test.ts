import { describe, expect, it } from 'vitest';
import { FOODS, foodMEkJPerG, getFood } from '../../src/core/food';
import type { FoodItem } from '../../src/core/types';

const REQUIRED = [
  'pellet',
  'sunflower',
  'walnut',
  'almond',
  'millet',
  'carrot',
  'broccoli',
  'red_pepper',
  'apple',
  'banana',
  'grape',
  'chickpea_cooked',
];
const TOXIC = ['avocado', 'chocolate', 'caffeine', 'alcohol', 'onion_garlic', 'salty_snack', 'xylitol'];
/** Measured sunflower-kernel ME in Goffin's cockatoos, kJ/g (6207 kcal/kg; research note). */
const SUNFLOWER_MEASURED_KJ_PER_G = 26.0;

function must(id: string): FoodItem {
  const f = getFood(id);
  if (!f) throw new Error(`missing food ${id}`);
  return f;
}

describe('food database', () => {
  it('contains the starter list and the toxic items, with unique ids', () => {
    for (const id of [...REQUIRED, ...TOXIC]) expect(getFood(id), id).toBeDefined();
    const ids = FOODS.map((f) => f.id);
    expect(new Set(ids).size).toBe(ids.length);
    expect(getFood('nope')).toBeUndefined();
  });

  it('has compositions that sum to 100 g per 100 g', () => {
    for (const f of FOODS) {
      const sum = f.water + f.protein + f.fat + f.nfe + f.fibre + f.ash;
      expect(sum, f.id).toBeCloseTo(100, 6);
      for (const x of [f.water, f.protein, f.fat, f.nfe, f.fibre, f.ash]) expect(x, f.id).toBeGreaterThanOrEqual(0);
    }
  });

  it('has valid digestibility, handling and guidance fields', () => {
    for (const f of FOODS) {
      for (const d of [f.digestP, f.digestF, f.digestC, f.digestAsh]) {
        expect(d, f.id).toBeGreaterThanOrEqual(0);
        expect(d, f.id).toBeLessThanOrEqual(1);
      }
      expect(f.biteG, f.id).toBeGreaterThan(0);
      expect(f.handlingS, f.id).toBeGreaterThan(0);
      expect(f.wasteFrac, f.id).toBeGreaterThanOrEqual(0);
      expect(f.wasteFrac, f.id).toBeLessThan(1);
      expect(f.maxShare, f.id).toBeGreaterThanOrEqual(0);
      expect(f.maxShare, f.id).toBeLessThanOrEqual(1);
      for (const s of Object.values(f.sensory)) {
        expect(s, f.id).toBeGreaterThanOrEqual(0);
        expect(s, f.id).toBeLessThanOrEqual(1);
      }
      for (const c of f.faecesTint) {
        expect(c, f.id).toBeGreaterThanOrEqual(0);
        expect(c, f.id).toBeLessThanOrEqual(255);
      }
      expect(f.nameTr.trim().length, f.id).toBeGreaterThan(0);
    }
  });

  it('gives realistic handling times per bite', () => {
    const pellet = must('pellet');
    expect(pellet.biteG).toBeGreaterThanOrEqual(0.25);
    expect(pellet.biteG).toBeLessThanOrEqual(0.4);
    expect(pellet.handlingS).toBeGreaterThanOrEqual(6);
    expect(pellet.handlingS).toBeLessThanOrEqual(10);
    const sunflower = must('sunflower');
    expect(sunflower.handlingS).toBeGreaterThanOrEqual(8);
    expect(sunflower.handlingS).toBeLessThanOrEqual(15);
    for (const f of FOODS.filter((x) => x.category === 'vegetable' || x.category === 'fruit')) {
      expect(f.biteG, f.id).toBeGreaterThanOrEqual(0.5);
      expect(f.biteG, f.id).toBeLessThanOrEqual(0.8);
      expect(f.handlingS, f.id).toBeGreaterThanOrEqual(10);
      expect(f.handlingS, f.id).toBeLessThanOrEqual(20);
    }
  });

  it('computes ME with the formula (18·protein + 39·fat + 17·NFE)/100 and nothing else', () => {
    for (const f of FOODS) {
      expect(foodMEkJPerG(f), f.id).toBeCloseTo((18 * f.protein + 39 * f.fat + 17 * f.nfe) / 100, 9);
    }
  });

  it('yields about 14.9 kJ/g for pellets and is within 6 % of the measured sunflower value', () => {
    expect(foodMEkJPerG(must('pellet'))).toBeCloseTo(14.925, 3);
    const sunflower = foodMEkJPerG(must('sunflower'));
    expect(Math.abs(sunflower - SUNFLOWER_MEASURED_KJ_PER_G) / SUNFLOWER_MEASURED_KJ_PER_G).toBeLessThan(0.06);
  });

  it('marks toxic items as never offerable, with a Turkish reason', () => {
    for (const id of TOXIC) {
      const f = must(id);
      expect(f.offerable, id).toBe(false);
      expect(f.category, id).toBe('toxic');
      expect((f.toxicReasonTr ?? '').length, id).toBeGreaterThan(20);
    }
    for (const id of REQUIRED) {
      const f = must(id);
      expect(f.offerable, id).toBe(true);
      expect(f.toxicReasonTr, id).toBeUndefined();
    }
  });

  it('tags every item K-zayif or V with a non-empty source; V items claim no source', () => {
    for (const f of FOODS) {
      expect(['K-zayif', 'V'], f.id).toContain(f.status);
      expect(f.source.trim().length, f.id).toBeGreaterThan(0);
      if (f.status === 'V') expect(f.source, f.id).toBe('simülasyon varsayımı');
    }
    // Items for which the research notes hold no value at all must stay assumptions.
    for (const id of ['red_pepper', 'grape', 'banana']) expect(must(id).status, id).toBe('V');
  });

  it('uses the corrected USDA SR Legacy values of the second fact-check', () => {
    const apple = must('apple');
    expect(apple.water).toBeCloseTo(85.56, 2);
    expect(apple.nfe + apple.fibre).toBeCloseTo(13.81, 2);
    const sunflower = must('sunflower');
    expect(sunflower.protein).toBeCloseTo(20.8, 1);
    expect(sunflower.fat).toBeGreaterThan(50);
    expect(sunflower.fat).toBeLessThan(52);
  });

  it('lists alcohol and salty snacks as precautionary only (no psittacine data)', () => {
    for (const id of ['alcohol', 'salty_snack']) {
      const f = must(id);
      expect(f.status, id).toBe('V');
      expect(f.toxicReasonTr ?? '', id).toContain('Önlem amaçlı');
      expect(f.toxicReasonTr ?? '', id).toContain('papağanda veri bulunamadı');
    }
  });

  it('keeps taste and suitability separate: fatty seeds are tasty but capped', () => {
    const sunflower = must('sunflower');
    const pellet = must('pellet');
    expect(sunflower.sensory.fat).toBeGreaterThan(pellet.sensory.fat);
    expect(sunflower.maxShare).toBeLessThan(pellet.maxShare);
  });
});
