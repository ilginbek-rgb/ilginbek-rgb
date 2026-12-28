/**
 * Engine entry points: creation, determinism, plain-JSON state that survives a save/load
 * round trip, and the small mutators the behaviour system will call.
 */
import { describe, expect, it } from 'vitest';
import {
  applyStressImpulse,
  bodyMass,
  computeSignals,
  createBioState,
  drinkWater,
  ingestBite,
  isActivityLevel,
  setActivity,
  stepBio,
  stepBioSlow,
  voidCloaca,
} from '../../src/core/bio/engine';
import type { BioEnv } from '../../src/core/bio/engine';
import { getFood } from '../../src/core/food';
import { P } from '../../src/core/params';
import { Rng, deriveSeed } from '../../src/core/rng';
import type { ActivityLevel, BioState, FoodItem, SimState } from '../../src/core/types';
import { MIXED_PLAN, ScriptedBird } from '../helpers/scriptedBird';

const DAY_MS = 86_400_000;
const OPTIONS: SimState['options'] = {
  offlinePolicy: 'maintenance',
  birdLengthDip: 140,
  lightsOnHour: 7,
  lightsOffHour: 20,
  tzOffsetMin: 0,
  circadianOffsetMs: 0,
};

function food(id: string): FoodItem {
  const item = getFood(id);
  if (!item) throw new Error(`test: unknown food ${id}`);
  return item;
}

function isPlainJson(value: unknown): boolean {
  if (value === null) return true;
  if (typeof value === 'number') return Number.isFinite(value);
  if (typeof value === 'string' || typeof value === 'boolean') return true;
  if (Array.isArray(value)) return value.every(isPlainJson);
  if (typeof value === 'object') {
    return Object.getPrototypeOf(value) === Object.prototype && Object.values(value).every(isPlainJson);
  }
  return false;
}

/** A small hand-written routine driving the raw engine API (no helper), for `hours` sim hours. */
function runRaw(bio: BioState, rng: Rng, startMs: number, hours: number, dtS = 5): number {
  const pellet = food('pellet');
  let t = startMs;
  const steps = Math.round((hours * 3600) / dtS);
  for (let i = 0; i < steps; i++) {
    const sig = computeSignals(bio, t, OPTIONS);
    if (sig.hunger > P('eat.startHunger') && sig.satiety < P('eat.stopSatiety') && i % 4 === 0) ingestBite(bio, pellet, pellet.biteG);
    if (sig.thirst > P('drink.startThirst')) drinkWater(bio, P('drink.sipMl'));
    if (sig.voidUrge >= 1) voidCloaca(bio, t, rng);
    const level: ActivityLevel = i % 50 === 0 ? 'locomotion' : 'restQuiet';
    setActivity(bio, level, false);
    t += dtS * 1000;
    const env: BioEnv = { simTimeMs: t, options: OPTIONS, rng, hygiene: 0.9 };
    stepBio(bio, dtS, env);
    if (i % 12 === 11) stepBioSlow(bio, dtS * 12, env);
  }
  return t;
}

describe('createBioState', () => {
  it('creates a one-year-old bird at ideal condition, hydrated, with an empty gut', () => {
    const bio = createBioState({ hatchSimMs: 1000, rng: new Rng(42) });
    const now = 1000 + 365 * DAY_MS;
    const sig = computeSignals(bio, now, OPTIONS);
    expect(sig.ageDays).toBe(365);
    expect(sig.stage).toBe('juvenile');
    expect(sig.bcs).toBeCloseTo(3, 1);
    expect(sig.mass).toBeCloseTo(bodyMass(bio), 12);
    expect(bio.idealMass).toBeGreaterThanOrEqual(P('body.idealMassMinG'));
    expect(bio.idealMass).toBeLessThanOrEqual(P('body.idealMassMaxG'));
    expect(bodyMass(bio)).toBeGreaterThan(0.95 * bio.idealMass);
    expect(bodyMass(bio)).toBeLessThan(1.02 * bio.idealMass);
    for (const part of [bio.crop, bio.gastric, bio.intestine]) expect(part.d + part.r + part.w).toBe(0);
    expect(sig.thirst).toBe(0);
    expect(bio.health).toBe(1);
    expect(bio.asleep).toBe(false);
    expect(bio.irisTone).toBeCloseTo(P('iris.tone12mo'), 9);
    expect(isPlainJson(bio)).toBe(true);
  });

  it('starts wary: slow trust is low, session trust zero, and the engine never moves them', () => {
    const rng = new Rng(3);
    const bio = createBioState({ hatchSimMs: 0, rng });
    expect(bio.trustSlow).toBe(P('trust.initialSlow'));
    expect(bio.trustSlow).toBeLessThan(0.2);
    expect(bio.trustSession).toBe(0);
    runRaw(bio, rng, 365 * DAY_MS, 30);
    expect(bio.trustSlow).toBe(P('trust.initialSlow'));
    expect(bio.trustSession).toBe(0);
  });

  it('is an individual: masses differ between seeds within the clamp, same seed gives the same bird', () => {
    const masses = Array.from({ length: 200 }, (_, i) => createBioState({ hatchSimMs: 0, rng: new Rng(deriveSeed(i, 'bio')) }).idealMass);
    const mean = masses.reduce((a, b) => a + b, 0) / masses.length;
    expect(mean).toBeGreaterThan(P('body.idealMassMeanG') - 8);
    expect(mean).toBeLessThan(P('body.idealMassMeanG') + 8);
    expect(Math.max(...masses) - Math.min(...masses)).toBeGreaterThan(40);
    for (const m of masses) {
      expect(m).toBeGreaterThanOrEqual(P('body.idealMassMinG'));
      expect(m).toBeLessThanOrEqual(P('body.idealMassMaxG'));
    }
    const a = createBioState({ hatchSimMs: 0, rng: new Rng(99) });
    const b = createBioState({ hatchSimMs: 0, rng: new Rng(99) });
    expect(a).toEqual(b);
  });
});

describe('determinism and persistence', () => {
  it('same seed, same script: identical state', () => {
    const run = (): BioState => {
      const rng = new Rng(11);
      const bio = createBioState({ hatchSimMs: 0, rng });
      runRaw(bio, rng, 365 * DAY_MS + 8 * 3_600_000, 20);
      return bio;
    };
    const a = run();
    expect(a).toEqual(run());
    expect(a.ledger.foodInG).toBeGreaterThan(5);
    expect(a.ledger.droppings).toBeGreaterThan(3);
  });

  it('BioState and the Rng survive a JSON round trip and continue identically', () => {
    const start = 365 * DAY_MS + 8 * 3_600_000;
    const rngA = new Rng(21);
    const bioA = createBioState({ hatchSimMs: 0, rng: rngA });
    const mid = runRaw(bioA, rngA, start, 10);

    const saved = JSON.stringify({ bio: bioA, rng: rngA.getState() });
    const loaded = JSON.parse(saved) as { bio: BioState; rng: number[] };
    expect(loaded.bio).toEqual(bioA);
    const rngB = new Rng(loaded.rng);

    runRaw(bioA, rngA, mid, 10);
    runRaw(loaded.bio, rngB, mid, 10);
    expect(loaded.bio).toEqual(bioA);
    expect(rngB.getState()).toEqual(rngA.getState());
  });

  it('stays plain finite JSON after days of a mixed diet (dt = 60 s)', () => {
    const bird = new ScriptedBird({ seed: 4, dtS: 60, plan: MIXED_PLAN });
    bird.runDays(4);
    expect(isPlainJson(bird.bio)).toBe(true);
    expect(JSON.parse(JSON.stringify(bird.bio))).toEqual(bird.bio);
  });

  it('a zero or negative step changes nothing', () => {
    const rng = new Rng(5);
    const bio = createBioState({ hatchSimMs: 0, rng });
    ingestBite(bio, food('pellet'), 1);
    const before = JSON.stringify(bio);
    const env: BioEnv = { simTimeMs: 365 * DAY_MS, options: OPTIONS, rng, hygiene: 1 };
    stepBio(bio, 0, env);
    stepBio(bio, -5, env);
    stepBioSlow(bio, 0, env);
    expect(JSON.stringify(bio)).toBe(before);
  });
});

describe('ingestBite / drinkWater', () => {
  it('a bite adds exactly its mass to the crop and to the ledger, nothing else moves', () => {
    const bio = createBioState({ hatchSimMs: 0, rng: new Rng(1) });
    const apple = food('apple');
    const massBefore = bodyMass(bio);
    const waterBefore = bio.water;
    ingestBite(bio, apple, 0.8);
    expect(bodyMass(bio) - massBefore).toBeCloseTo(0.8, 9);
    expect(bio.crop.d + bio.crop.r + bio.crop.w).toBeCloseTo(0.8, 9);
    expect(bio.crop.w).toBeCloseTo((0.8 * apple.water) / 100, 9);
    expect(bio.ledger.foodInG).toBeCloseTo(0.8, 12);
    expect(bio.water).toBe(waterBefore);
    expect(bio.reserve).toBe(P('energy.reserveHiKJ'));
    expect(bio.intakeHistory[0]?.[apple.category]).toBeCloseTo(0.8, 12);
  });

  it('refuses toxic (non-offerable) food and non-positive amounts', () => {
    const bio = createBioState({ hatchSimMs: 0, rng: new Rng(1) });
    const before = JSON.stringify(bio);
    expect(() => ingestBite(bio, food('avocado'), 0.5)).toThrow();
    ingestBite(bio, food('pellet'), 0);
    ingestBite(bio, food('pellet'), -1);
    ingestBite(bio, food('pellet'), Number.NaN);
    drinkWater(bio, 0);
    drinkWater(bio, -2);
    drinkWater(bio, Number.NaN);
    expect(JSON.stringify(bio)).toBe(before);
  });

  it('a drink goes to the crop first, not straight into body water', () => {
    const bio = createBioState({ hatchSimMs: 0, rng: new Rng(1) });
    const waterBefore = bio.water;
    drinkWater(bio, 2);
    expect(bio.water).toBe(waterBefore);
    expect(bio.crop.w).toBeCloseTo(2, 12);
    expect(bio.ledger.drinkInMl).toBeCloseTo(2, 12);
  });
});

describe('voidCloaca', () => {
  it('returns null on an empty cloaca and touches nothing', () => {
    const rng = new Rng(8);
    const bio = createBioState({ hatchSimMs: 0, rng });
    const before = JSON.stringify(bio);
    const rngBefore = rng.getState();
    expect(voidCloaca(bio, 365 * DAY_MS, rng)).toBeNull();
    expect(JSON.stringify(bio)).toBe(before);
    expect(rng.getState()).toEqual(rngBefore);
  });

  it('empties the cloaca into one dropping, books it, redraws the jitter and stamps the time', () => {
    const rng = new Rng(8);
    const bio = createBioState({ hatchSimMs: 0, rng });
    bio.cloaca = { r: 0.4, wFaecal: 1.5, urates: 0.1, urine: 0.5, solutes: 0.02, tint: [120.4, 90.6, 40] };
    const massBefore = bodyMass(bio);
    const jitterBefore = bio.voidJitter;
    const at = 365 * DAY_MS + 1234;
    const result = voidCloaca(bio, at, rng);
    expect(result).not.toBeNull();
    if (!result) return;
    expect(result.faecesG + result.uratesG + result.liquidMl).toBeCloseTo(0.4 + 1.5 + 0.1 + 0.5, 12);
    expect(result.uratesG).toBeCloseTo(0.1, 12);
    expect(result.faecesG).toBeGreaterThan(0.4);
    expect(result.liquidMl).toBeGreaterThanOrEqual(0.5);
    expect(result.tint).toEqual([120, 91, 40]);
    expect(massBefore - bodyMass(bio)).toBeCloseTo(0.4 + 1.5 + 0.1 + 0.5 + 0.02, 9);
    expect(bio.cloaca.r + bio.cloaca.wFaecal + bio.cloaca.urates + bio.cloaca.urine + bio.cloaca.solutes).toBe(0);
    expect(bio.ledger.droppings).toBe(1);
    expect(bio.ledger.faecalDryOutG).toBeCloseTo(0.4, 12);
    expect(bio.ledger.voidedWaterMl).toBeCloseTo(2.0, 12);
    expect(bio.ledger.uratesOutG).toBeCloseTo(0.1, 12);
    expect(bio.ledger.solutesOutG).toBeCloseTo(0.02, 12);
    expect(bio.lastVoidSimMs).toBe(at);
    expect(bio.voidJitter).not.toBe(jitterBefore);
    expect(bio.voidJitter).toBeGreaterThanOrEqual(P('void.jitterMin'));
    expect(bio.voidJitter).toBeLessThanOrEqual(P('void.jitterMax'));
    expect(computeSignals(bio, at + 1000, OPTIONS).voidUrge).toBe(0);
  });
});

describe('setActivity / applyStressImpulse', () => {
  it("keeps the invariant activity === 'sleep' exactly when asleep", () => {
    const bio = createBioState({ hatchSimMs: 0, rng: new Rng(1) });
    setActivity(bio, 'flight', false);
    expect([bio.activity, bio.asleep]).toEqual(['flight', false]);
    setActivity(bio, 'restQuiet', true);
    expect([bio.activity, bio.asleep]).toEqual(['sleep', true]);
    setActivity(bio, 'sleep', false);
    expect([bio.activity, bio.asleep]).toEqual(['restQuiet', false]);
  });

  it('an invalid activity string falls back to quiet rest and never produces NaN', () => {
    const rng = new Rng(1);
    const bio = createBioState({ hatchSimMs: 0, rng, idealMass: 460 });
    expect(isActivityLevel('flight')).toBe(true);
    expect(isActivityLevel('restAlert')).toBe(false);
    expect(isActivityLevel(undefined)).toBe(false);
    for (const bad of ['restAlert', '', 'FLIGHT', undefined, null, 3]) {
      setActivity(bio, bad as unknown as ActivityLevel, false);
      expect([bio.activity, bio.asleep], String(bad)).toEqual(['restQuiet', false]);
      setActivity(bio, bad as unknown as ActivityLevel, true);
      expect([bio.activity, bio.asleep], String(bad)).toEqual(['sleep', true]);
    }
    setActivity(bio, 'flight', 'yes' as unknown as boolean);
    expect([bio.activity, bio.asleep]).toEqual(['flight', false]);

    // A state edited outside the type system (e.g. a hand-edited save) is repaired by stepBio.
    (bio as unknown as { activity: string }).activity = 'restAlert';
    bio.asleep = false;
    let t = 365 * DAY_MS;
    for (let i = 0; i < 600; i++) {
      t += 1000;
      stepBio(bio, 1, { simTimeMs: t, options: OPTIONS, rng, hygiene: 1 });
    }
    expect(bio.activity).toBe('restQuiet');
    expect(isPlainJson(bio)).toBe(true);
    expect(bio.ledger.energySpentKJ).toBeGreaterThan(0);
  });

  it('activity level sets the spending rate: flight > locomotion > rest > sleep', () => {
    const spent = (level: ActivityLevel, asleep: boolean): number => {
      const rng = new Rng(1);
      const bio = createBioState({ hatchSimMs: 0, rng, idealMass: 460 });
      setActivity(bio, level, asleep);
      for (let i = 1; i <= 60; i++) stepBio(bio, 1, { simTimeMs: 365 * DAY_MS + i * 1000, options: OPTIONS, rng, hygiene: 1 });
      return bio.ledger.energySpentKJ;
    };
    const sleep = spent('sleep', true);
    const rest = spent('restQuiet', false);
    const walk = spent('locomotion', false);
    const fly = spent('flight', false);
    expect(rest).toBeGreaterThan(sleep);
    expect(walk).toBeGreaterThan(rest);
    expect(fly).toBeGreaterThan(walk);
    expect(fly / sleep).toBeCloseTo(P('energy.actFlight') / P('energy.actSleep'), 6);
  });

  it('a stress impulse adds less the higher the level already is, clamps to 0..1, ignores NaN, and decays back in the slow step', () => {
    const rng = new Rng(1);
    const bio = createBioState({ hatchSimMs: 0, rng });
    const s0 = bio.stress;
    // The axis holds itself back (stress.feedbackGain): of an impulse it takes up (1 - gain * level).
    const s1 = s0 + 0.3 * (1 - P('stress.feedbackGain') * s0);
    applyStressImpulse(bio, 0.3);
    expect(bio.stress).toBeCloseTo(s1, 12);
    applyStressImpulse(bio, Number.NaN);
    expect(bio.stress).toBeCloseTo(s1, 12);
    applyStressImpulse(bio, 5);
    expect(bio.stress).toBe(1);
    // At the top a further impulse adds nothing.
    applyStressImpulse(bio, 0.5);
    expect(bio.stress).toBe(1);
    applyStressImpulse(bio, -9);
    expect(bio.stress).toBe(0);
    applyStressImpulse(bio, 0.7);
    let t = 365 * DAY_MS + 10 * 3_600_000;
    for (let i = 0; i < 180; i++) {
      t += 60_000;
      stepBioSlow(bio, 60, { simTimeMs: t, options: OPTIONS, rng, hygiene: 1 });
    }
    expect(bio.stress).toBeLessThan(0.2);
    expect(bio.stress).toBeGreaterThanOrEqual(P('stress.baseline') - 1e-9);
  });
});
