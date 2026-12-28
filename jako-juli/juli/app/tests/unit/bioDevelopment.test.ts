/**
 * Development: one clock for age, slow monotone change of iris and plumage over years,
 * no visible geometric growth after 12 months (model scale >= 0.99).
 */
import { describe, expect, it } from 'vitest';
import { computeSignals, createBioState, modelScale, stepBioSlow } from '../../src/core/bio/engine';
import { irisToneAt } from '../../src/core/bio/slow';
import { P } from '../../src/core/params';
import { Rng } from '../../src/core/rng';
import type { SimState } from '../../src/core/types';
import { PELLET_PLAN, ScriptedBird } from '../helpers/scriptedBird';

const DAY_MS = 86_400_000;
const DAYS_PER_MONTH = 30.4375;
const OPTIONS: SimState['options'] = {
  offlinePolicy: 'maintenance',
  birdLengthDip: 140,
  lightsOnHour: 7,
  lightsOffHour: 20,
  tzOffsetMin: 0,
  circadianOffsetMs: 0,
};

describe('age', () => {
  it('starts at exactly 365 days and advances exactly with sim time at any step size', () => {
    for (const dtS of [1, 7, 60]) {
      const bird = new ScriptedBird({ seed: 2, dtS, idealMass: 460, plan: PELLET_PLAN });
      expect(bird.signals().ageDays).toBe(365);
      const steps = 5000;
      for (let i = 0; i < steps; i++) bird.step();
      expect(bird.signals().ageDays).toBeCloseTo(365 + (steps * dtS) / 86_400, 9);
      expect(bird.signals().ageDays).toBe((bird.simTimeMs - bird.bio.hatchSimMs) / DAY_MS);
    }
  });

  it('maps to life stages', () => {
    const rng = new Rng(1);
    const hatch = 0;
    const bio = createBioState({ hatchSimMs: hatch, rng });
    const stageAt = (days: number): string => computeSignals(bio, hatch + days * DAY_MS, OPTIONS).stage;
    expect(stageAt(365)).toBe('juvenile');
    expect(stageAt(18 * DAYS_PER_MONTH + 1)).toBe('subadult');
    expect(stageAt(4 * 365.25 + 1)).toBe('adult');
    expect(stageAt(30 * 365.25 + 1)).toBe('senior');
  });
});

describe('model scale', () => {
  it('stays within 0.99..1 from 12 months on and never shrinks', () => {
    let prev = 0;
    for (let age = 365; age <= 365 * 40; age += 5) {
      const s = modelScale(age);
      expect(s).toBeGreaterThanOrEqual(0.99);
      expect(s).toBeLessThanOrEqual(1);
      expect(s).toBeGreaterThanOrEqual(prev);
      prev = s;
    }
    expect(modelScale(365)).toBeLessThan(0.995);
    expect(modelScale(365 * 3)).toBeGreaterThan(0.9999);
  });
});

describe('five simulated years of a living bird (dt = 60 s, slow step = 1 h)', () => {
  const bird = new ScriptedBird({ seed: 12, dtS: 60, slowStepS: 3600, idealMass: 460, plan: PELLET_PLAN });
  interface Sample {
    ageDays: number;
    iris: number;
    tail: number;
    wings: number;
    contour: number;
    moulting: boolean;
    lean: number;
    scale: number;
    health: number;
  }
  const samples: Sample[] = [];
  const take = (): void => {
    const s = bird.signals();
    const p = bird.bio.plumage;
    samples.push({
      ageDays: s.ageDays,
      iris: bird.bio.irisTone,
      tail: p.tail.adultFrac,
      wings: p.wings.adultFrac,
      contour: p.contour.adultFrac,
      moulting: p.moulting,
      lean: bird.bio.lean,
      scale: modelScale(s.ageDays),
      health: bird.bio.health,
    });
  };
  take();
  const MONTHS = 60;
  for (let m = 0; m < MONTHS; m++) {
    bird.run(DAYS_PER_MONTH * 86_400);
    take();
  }

  it('prints the trajectory', () => {
    console.log(
      samples
        .filter((_, i) => i % 6 === 0)
        .map(
          (s) =>
            `yaş ${(s.ageDays / DAYS_PER_MONTH).toFixed(0).padStart(3)} ay: iris ${s.iris.toFixed(3)}, kuyruk ${s.tail.toFixed(2)}, kanat ${s.wings.toFixed(2)}, ` +
            `gövde ${s.contour.toFixed(2)}, tüy değişimi ${s.moulting ? 'evet' : 'hayır'}, yağsız ${s.lean.toFixed(1)} g, ölçek ${s.scale.toFixed(4)}, sağlık ${s.health.toFixed(3)}`,
        )
        .join('\n'),
    );
    expect(samples).toHaveLength(MONTHS + 1);
  });

  it('age advanced exactly five years of sim time', () => {
    const last = samples[MONTHS]!;
    expect(last.ageDays).toBeCloseTo(365 + MONTHS * DAYS_PER_MONTH, 6);
  });

  it('iris tone changes slowly and monotonically: light grey -> straw (~2 y) -> pale yellow (3-4 y)', () => {
    for (let i = 1; i < samples.length; i++) {
      const d = samples[i]!.iris - samples[i - 1]!.iris;
      expect(d).toBeGreaterThanOrEqual(0);
      expect(d).toBeLessThan(0.04);
    }
    expect(samples[0]!.iris).toBeCloseTo(P('iris.tone12mo'), 6);
    expect(samples[12]!.iris).toBeCloseTo(P('iris.tone24mo'), 2);
    expect(samples[24]!.iris).toBeLessThan(1);
    expect(samples[36]!.iris).toBe(1);
  });

  it('tail (and the other tracts) are replaced slowly and monotonically by adult feathers', () => {
    const maxMonthly = DAYS_PER_MONTH / P('moult.firstDurationDays') + 0.01;
    for (const key of ['tail', 'wings', 'contour'] as const) {
      for (let i = 1; i < samples.length; i++) {
        const d = samples[i]![key] - samples[i - 1]![key];
        expect(d, `${key} month ${i}`).toBeGreaterThanOrEqual(0);
        expect(d, `${key} month ${i}`).toBeLessThanOrEqual(maxMonthly);
      }
    }
    const started = samples.findIndex((s) => s.tail > 0);
    const done = samples.findIndex((s) => s.tail >= 1);
    expect(started).toBeGreaterThanOrEqual(0);
    expect(samples[started]!.ageDays / DAYS_PER_MONTH).toBeLessThanOrEqual(P('moult.firstStartMaxMonths') + 1);
    expect(done).toBeGreaterThan(started);
    expect(done - started).toBeGreaterThanOrEqual(8);
    expect(samples[MONTHS]!.tail).toBe(1);
    expect(samples[MONTHS]!.wings).toBe(1);
    expect(samples[MONTHS]!.contour).toBe(1);
  });

  it('structural growth after 12 months is tiny: lean within 3 % of its start, scale >= 0.99', () => {
    const first = samples[0]!;
    for (const s of samples) {
      expect(s.scale).toBeGreaterThanOrEqual(0.99);
      expect(Math.abs(s.lean / first.lean - 1)).toBeLessThan(0.035);
    }
    expect(samples[MONTHS]!.lean).toBeGreaterThan(first.lean);
  });

  it('the bird stays healthy on ad libitum pellets for five years', () => {
    for (const s of samples) expect(s.health).toBeGreaterThan(0.95);
    expect(bird.signals().stage).toBe('adult');
    expect(bird.signals().bcs).toBeGreaterThan(2.7);
    expect(bird.signals().bcs).toBeLessThan(3.3);
  });
});

describe('first moult start is individual and seeded', () => {
  const MIN = P('moult.firstStartMinMonths');
  const MAX = P('moult.firstStartMaxMonths');

  function startMonth(seed: number): number {
    const rng = new Rng(seed);
    const hatch = 0;
    const bio = createBioState({ hatchSimMs: hatch, rng });
    if (bio.plumage.moulting) return 12; // already inside its moult at creation
    const stepDays = 1;
    for (let day = 365 + stepDays; day < 365 * 3; day += stepDays) {
      stepBioSlow(bio, stepDays * 86_400, { simTimeMs: hatch + day * DAY_MS, options: OPTIONS, rng, hygiene: 1 });
      if (bio.plumage.moulting) return day / DAYS_PER_MONTH;
    }
    return Number.POSITIVE_INFINITY;
  }

  it('starts between 11 and 24 months for every seed, and differs between seeds', () => {
    const starts = Array.from({ length: 40 }, (_, i) => startMonth(100 + i));
    for (const m of starts) {
      expect(m).toBeGreaterThanOrEqual(MIN);
      expect(m).toBeLessThanOrEqual(MAX + 0.05);
    }
    expect(Math.max(...starts) - Math.min(...starts)).toBeGreaterThan(5);
    expect(startMonth(100)).toBe(startMonth(100));
  });

  it('iris target curve is monotone in age', () => {
    let prev = 0;
    for (let age = 365; age < 365 * 6; age += 3) {
      const tone = irisToneAt(age);
      expect(tone).toBeGreaterThanOrEqual(prev);
      prev = tone;
    }
    expect(prev).toBe(1);
  });
});
