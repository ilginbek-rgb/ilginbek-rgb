import { describe, expect, it } from 'vitest';
import type { FoodItem, ParamDef, Prop, VitalRow } from '../../src/core/types';
import { FOODS, foodMEkJPerG } from '../../src/core/food';
import { allParams } from '../../src/core/params';
import {
  countByStatus,
  cupSummary,
  filterParams,
  findProp,
  foodEnergyKJPerG,
  formatVitalValue,
  gramPresets,
  groupVitals,
  offerableByCategory,
  suitabilityHint,
  tabFromHash,
  validateGrams,
  validateLights,
  validateName,
  vitalsLayoutKey,
  vitalUnit,
} from '../../src/renderer/panel/logic';
import { mockTimeline } from '../fixtures/mockSnapshots';

const food = (id: string): FoodItem => {
  const f = FOODS.find((x) => x.id === id);
  if (!f) throw new Error(id);
  return f;
};

describe('routing', () => {
  it('maps hashes to tabs', () => {
    expect(tabFromHash('#durum')).toBe('durum');
    expect(tabFromHash('HAKKINDA')).toBe('hakkinda');
    expect(tabFromHash('#yok')).toBeNull();
    expect(tabFromHash('')).toBeNull();
  });
});

describe('name validation', () => {
  it('accepts 1..24 visible characters after trimming', () => {
    expect(validateName('  Zeytin  ')).toEqual({ ok: true, value: 'Zeytin' });
    expect(validateName('Gri   Bey')).toEqual({ ok: true, value: 'Gri Bey' });
    expect(validateName('ğüşiöçĞÜŞİÖÇ123456789012')).toMatchObject({ ok: true });
    expect(validateName('🦜'.repeat(24))).toMatchObject({ ok: true });
  });
  it('refuses empty and too long names with Turkish messages', () => {
    const empty = validateName('   ');
    expect(empty.ok).toBe(false);
    if (!empty.ok) expect(empty.messageTr).toBe('Lütfen bir isim yaz.');
    const long = validateName('a'.repeat(25));
    expect(long.ok).toBe(false);
    if (!long.ok) expect(long.messageTr).toContain('24');
  });
});

describe('food cup', () => {
  const props = mockTimeline(0).props;
  it('finds the cup in the primary room and merges lines', () => {
    const cup = findProp(mockTimeline(0), 'foodCup') as Prop;
    const merged: Prop = { ...cup, food: [...(cup.food ?? []), { foodId: 'pellet', grams: 2 }, { foodId: 'apple', grams: 0 }] };
    const sum = cupSummary(merged, FOODS);
    expect(sum.lines[0]).toEqual({ foodId: 'pellet', nameTr: 'Bakım peleti', grams: 18 + 2 });
    expect(sum.lines.some((l) => l.foodId === 'apple')).toBe(false);
    expect(sum.totalG).toBeCloseTo(32, 9);
    expect(sum.capacityG).toBe(60);
    expect(sum.freeG).toBeCloseTo(28, 9);
    expect(props.length).toBeGreaterThan(0);
  });
  it('handles a missing cup', () => {
    expect(cupSummary(undefined, FOODS)).toEqual({ lines: [], totalG: 0, capacityG: 0, freeG: 0 });
  });
  it('validates grams against the free space', () => {
    expect(validateGrams('2,5', 10)).toEqual({ ok: true, grams: 2.5 });
    expect(validateGrams('0', 10).ok).toBe(false);
    expect(validateGrams('abc', 10).ok).toBe(false);
    const over = validateGrams('12', 10.25);
    expect(over.ok).toBe(false);
    if (!over.ok) expect(over.messageTr).toBe('Kapta yalnızca 10,2 g yer var.');
  });
  it('offers presets per category and never lists toxic foods', () => {
    expect(gramPresets(food('pellet'))).toEqual([10, 20, 30]);
    expect(gramPresets(food('sunflower'))).toEqual([1, 2, 5]);
    const groups = offerableByCategory(FOODS);
    const ids = groups.flatMap((g) => g.items.map((f) => f.id));
    expect(ids).toContain('pellet');
    expect(ids).not.toContain('avocado');
    expect(ids).not.toContain('chocolate');
    expect(groups.every((g) => g.category !== 'toxic')).toBe(true);
  });
});

describe('foods table', () => {
  it('computes ME from the registry factors exactly like the core', () => {
    const params = allParams();
    for (const f of FOODS) expect(foodEnergyKJPerG(f, params)).toBeCloseTo(foodMEkJPerG(f), 9);
    expect(foodEnergyKJPerG(food('pellet'), [])).toBeNull();
  });
  it('turns maxShare into a short hint', () => {
    expect(suitabilityHint(1)).toBe('Temel besin');
    expect(suitabilityHint(0.1)).toBe('Ölçülü · en çok %10');
    expect(suitabilityHint(0.05)).toBe('Ara sıra · en çok %5');
    expect(suitabilityHint(0)).toBe('Verilmez');
  });
});

describe('vitals', () => {
  const row = (key: string, group: VitalRow['group'], value: number | string = 1, unit = 'g'): VitalRow => ({ key, group, labelTr: key, value, unit, meaningTr: 'x' });
  it('groups in contract order and keeps row order', () => {
    const rows = [row('b1', 'beden'), row('k1', 'kimlik'), row('b2', 'beden'), row('z', 'defter'), row('odd', 'kimlik')];
    const groups = groupVitals(rows);
    expect(groups.map((g) => g.id)).toEqual(['kimlik', 'beden', 'defter']);
    expect(groups[1]?.rows.map((r) => r.key)).toEqual(['b1', 'b2']);
  });
  it('puts unknown groups last', () => {
    const odd = { ...row('q', 'beden'), group: 'gizem' } as unknown as VitalRow;
    expect(groupVitals([odd, row('a', 'bag')]).map((g) => g.titleTr)).toEqual(['Bağ', 'Diğer']);
  });
  it('layout key changes only when rows change, not values', () => {
    expect(vitalsLayoutKey([row('a', 'beden', 1)])).toBe(vitalsLayoutKey([row('a', 'beden', 2)]));
    expect(vitalsLayoutKey([row('a', 'beden')])).not.toBe(vitalsLayoutKey([row('a', 'beden'), row('b', 'beden')]));
  });
  it('shows option rows in readable Turkish', () => {
    expect(formatVitalValue(row('options.offlinePolicy', 'durum', 'nearReal', ''))).toBe('Gerçeğe yakın');
    expect(formatVitalValue(row('options.lightsOnHour', 'durum', 7, 'saat'))).toBe('07:00');
    expect(vitalUnit(row('options.lightsOnHour', 'durum', 7, 'saat'))).toBe('');
    expect(formatVitalValue(row('body.mass', 'beden', 452.34, 'g'))).toBe('452');
  });
});

describe('parameters', () => {
  const params: ParamDef[] = [
    { key: 'sleep.tauWakeH', value: 18, unit: 'sa', meaning: 'Uyanıklıkta uyku baskısının zaman sabiti.', status: 'V', source: 'simülasyon varsayımı' },
    { key: 'energy.bmr', value: 1, unit: 'W', meaning: 'Bazal metabolizma.', status: 'K-zayif', source: 'McKechnie & Wolf 2004' },
    { key: 'water.İçme', value: 1, unit: 'mL', meaning: 'Su.', status: 'K', source: 'X' },
  ];
  it('filters by text (Turkish case folding) and status', () => {
    expect(filterParams(params, '', 'all')).toHaveLength(3);
    expect(filterParams(params, 'UYKU', 'all').map((p) => p.key)).toEqual(['sleep.tauWakeH']);
    expect(filterParams(params, 'içme', 'all').map((p) => p.key)).toEqual(['water.İçme']);
    expect(filterParams(params, 'mckechnie', 'K-zayif')).toHaveLength(1);
    expect(filterParams(params, 'mckechnie', 'V')).toHaveLength(0);
    expect(filterParams(params, '', 'V')).toHaveLength(1);
  });
  it('counts by status', () => {
    expect(countByStatus(params)).toEqual({ K: 1, 'K-zayif': 1, V: 1 });
  });
});

describe('lights', () => {
  it('refuses equal or out-of-range hours', () => {
    expect(validateLights(7, 20).ok).toBe(true);
    expect(validateLights(20, 7).ok).toBe(true);
    expect(validateLights(7, 7).ok).toBe(false);
    expect(validateLights(7, 24).ok).toBe(false);
    expect(validateLights(7.5, 20).ok).toBe(false);
  });
});
