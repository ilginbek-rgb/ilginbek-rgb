import { describe, expect, it } from 'vitest';
import { BIO_PARAMS_A } from '../../src/core/bio/paramDefsA';
import { BIO_PARAMS_B } from '../../src/core/bio/paramDefsB';
import { P, allParams, registerParams } from '../../src/core/params';

const ASSUMPTION = 'simülasyon varsayımı';

describe('parameter registry', () => {
  const params = allParams();

  it('is not empty and has unique keys', () => {
    expect(params.length).toBeGreaterThan(100);
    const keys = params.map((p) => p.key);
    expect(new Set(keys).size).toBe(keys.length);
  });

  it('gives every parameter a finite value, unit, Turkish meaning, status and source', () => {
    for (const p of params) {
      expect(Number.isFinite(p.value), p.key).toBe(true);
      expect(p.unit.trim().length, `${p.key} unit`).toBeGreaterThan(0);
      expect(p.meaning.trim().length, `${p.key} meaning`).toBeGreaterThan(10);
      expect(p.meaning.trim().endsWith('.'), `${p.key} meaning is a sentence`).toBe(true);
      expect(['K', 'K-zayif', 'V'], `${p.key} status`).toContain(p.status);
      expect(p.source.trim().length, `${p.key} source`).toBeGreaterThan(0);
    }
  });

  it('tags honestly: V means "simülasyon varsayımı", sourced tags name something else', () => {
    for (const p of params) {
      if (p.status === 'V') expect(p.source, p.key).toBe(ASSUMPTION);
      else expect(p.source, p.key).not.toBe(ASSUMPTION);
    }
    // Every sourced number of the life engine was seen only through search summaries or is
    // downgraded by the brief, so none of its parameters may claim the strong tag.
    const bio = [...BIO_PARAMS_A, ...BIO_PARAMS_B];
    expect(bio.filter((p) => p.status === 'K').map((p) => p.key)).toEqual([]);
  });

  it('exposes the thresholds the behaviour system reuses', () => {
    const shared = [
      'sleep.onsetPropensity',
      'sleep.wakePropensity',
      'sleep.wakeStressImpulse',
      'drink.startThirst',
      'drink.stopThirst',
      'drink.sipMl',
      'drink.sipPeriodS',
      'eat.startHunger',
      'eat.resumeSatiety',
      'eat.stopSatiety',
      'eat.interBitePauseS',
      'fatigue.restThreshold',
    ];
    for (const key of shared) expect(Number.isFinite(P(key)), key).toBe(true);
    expect(P('sleep.onsetPropensity')).toBeGreaterThan(P('sleep.wakePropensity'));
    expect(P('drink.startThirst')).toBeGreaterThan(P('drink.stopThirst'));
    expect(P('eat.stopSatiety')).toBeGreaterThan(P('eat.resumeSatiety'));
  });

  it('throws on an unknown key and on a duplicate registration', () => {
    expect(() => P('no.such.key')).toThrow(/unknown key/);
    const first = params[0];
    expect(first).toBeDefined();
    if (first) expect(() => registerParams([first])).toThrow(/duplicate/);
  });

  it('rejects incomplete definitions', () => {
    const bad = { key: 'test.incomplete', value: 1, unit: 's', meaning: '', status: 'V' as const, source: ASSUMPTION };
    expect(() => registerParams([bad])).toThrow(/incomplete/);
    expect(() => P('test.incomplete')).toThrow(/unknown key/);
  });

  it('returns copies, so callers cannot edit the registry', () => {
    const copy = allParams();
    const first = copy[0];
    expect(first).toBeDefined();
    if (!first) return;
    const before = P(first.key);
    first.value = before + 1;
    expect(P(first.key)).toBe(before);
  });
});
