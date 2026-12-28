/**
 * A bird that never drinks (water cup always empty, pellets ad libitum), 10 days at dt = 10 s.
 * The engine has no death in v1: body water must settle on the protective floor, the state must
 * stay finite, health must fall clearly but stay above its floor, and droppings must turn drier.
 */
import { describe, expect, it } from 'vitest';
import { refWater } from '../../src/core/bio/body';
import { P } from '../../src/core/params';
import { PELLET_PLAN, ScriptedBird, meanOfDays } from '../helpers/scriptedBird';

const DAYS = 10;

function allFinite(value: unknown): boolean {
  if (typeof value === 'number') return Number.isFinite(value);
  if (Array.isArray(value)) return value.every(allFinite);
  if (value !== null && typeof value === 'object') return Object.values(value).every(allFinite);
  return true;
}

function liquidFraction(bird: ScriptedBird, fromDay: number): number {
  const late = bird.droppings.filter((x) => x.day >= fromDay && !x.asleep);
  const liquid = late.reduce((sum, x) => sum + x.liquidMl, 0);
  const total = late.reduce((sum, x) => sum + x.totalG, 0);
  return liquid / total;
}

describe('a bird that never drinks', () => {
  const dry = new ScriptedBird({ seed: 5, dtS: 10, idealMass: 460, plan: { ...PELLET_PLAN, waterMl: 0 } });
  const wet = new ScriptedBird({ seed: 5, dtS: 10, idealMass: 460, plan: PELLET_PLAN });
  const waterFrac: number[] = [];
  const health: number[] = [];
  let finite = true;
  for (let d = 0; d < DAYS; d++) {
    dry.runDays(1);
    waterFrac.push(dry.bio.water / refWater(dry.bio));
    health.push(dry.bio.health);
    finite = finite && allFinite(dry.bio);
  }
  wet.runDays(4);
  const massStart = wet.days[0]?.massEndG ?? 0;

  it('drinks nothing and keeps a finite state every day', () => {
    expect(meanOfDays(dry.days, 1, DAYS, (d) => d.drinkMl)).toBe(0);
    expect(finite).toBe(true);
    expect(allFinite(dry.days)).toBe(true);
  });

  it('body water falls to the protective floor and stays there (bounded, no further loss)', () => {
    const floor = P('water.protectFloorFrac');
    console.log(`Su içmeyen kuş, vücut suyu / referans: ${waterFrac.map((x) => x.toFixed(3)).join(' ')}`);
    for (const x of waterFrac) expect(x).toBeGreaterThanOrEqual(floor - 1e-6);
    expect(waterFrac[0]).toBeLessThan(0.95);
    for (const x of waterFrac.slice(3)) expect(x).toBeLessThan(floor + 0.01);
    expect(dry.signals().thirst).toBe(1);
  });

  it('loses body water mass, not tissue: mass falls by the water deficit and condition holds', () => {
    const last = dry.days[DAYS - 1];
    expect(last).toBeDefined();
    if (!last) return;
    const drop = massStart - last.massEndG;
    console.log(`Su içmeyen kuş: kütle ${massStart.toFixed(1)} -> ${last.massEndG.toFixed(1)} g, BCS ${last.bcsEnd.toFixed(2)}`);
    expect(drop).toBeGreaterThan(25);
    expect(drop).toBeLessThan(50);
    for (const d of dry.days) expect(d.bcsEnd).toBeGreaterThan(2.8);
  });

  it('pays a clear health penalty that stays above the protective floor', () => {
    console.log(`Su içmeyen kuş, sağlık: ${health.map((x) => x.toFixed(3)).join(' ')}`);
    expect(dry.bio.healthParts.hydration).toBe(0);
    expect(health[DAYS - 1]).toBeLessThan(0.75);
    for (const h of health) expect(h).toBeGreaterThanOrEqual(P('health.floor'));
    for (let i = 1; i < DAYS; i++) expect(health[i] ?? 0).toBeLessThanOrEqual((health[i - 1] ?? 0) + 1e-9);
    expect(wet.bio.health).toBeGreaterThan(0.98);
  });

  it('keeps voiding, with drier droppings and less evaporation than a drinking bird', () => {
    expect(meanOfDays(dry.days, 4, DAYS, (d) => d.droppings)).toBeGreaterThanOrEqual(10);
    const dryFrac = liquidFraction(dry, 4);
    const wetFrac = liquidFraction(wet, 2);
    console.log(`Dışkının sıvı payı: su içen ${wetFrac.toFixed(3)}, içmeyen ${dryFrac.toFixed(3)}`);
    expect(dryFrac).toBeLessThan(0.6 * wetFrac);
    expect(meanOfDays(dry.days, 4, DAYS, (d) => d.evapMl)).toBeLessThan(meanOfDays(wet.days, 2, 4, (d) => d.evapMl));
  });
});
