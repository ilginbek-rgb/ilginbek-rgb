/**
 * Cups, owner commands and closed-time policies with the real behaviour system:
 * what leaves the cup is exactly what the bird swallowed plus the waste; an empty cup feeds nobody;
 * a refill changes the world only.
 */
import { describe, expect, it } from 'vitest';
import { irisToneAt } from '../../src/core/bio/slow';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimEvent, SimState } from '../../src/core/types';
import type { WorldState } from '../../src/core/world/types';
import { CLI_EPOCH_MS, CLI_ROOMS } from '../../scripts/sim-cli';

const DAY_S = 86_400;

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  sim.setStrict(true);
  return sim;
}

function world(sim: Simulation): WorldState {
  return sim.getState().world as WorldState;
}

function cupFoodG(sim: Simulation): number {
  return world(sim).foodCup.food.reduce((sum, p) => sum + p.grams, 0);
}

describe('cup mass conservation', () => {
  // Six fine hours since 23 Dec 2026 (four before): in four hours from six in the morning a bird drinks once
  // or not quite, and whether it comes to the 2 ml asked for below hung on when that was (six birds: 1.92 to
  // 3.01 ml before the change of that day, 1.72 to 2.24 after it, with the same 25 ml a day).
  it.each([
    ['coarse', true, DAY_S],
    ['fine', false, 6 * 3600],
  ])('food leaving the cup == ingested + waste + held, water leaving == drunk (%s steps)', (_name, coarse, seconds) => {
    const sim = newSim();
    sim.advanceSim(6 * 3600, { coarse: true });
    sim.command({ type: 'emptyFoodCup' });
    sim.command({ type: 'addFood', foodId: 'pellet', grams: 30 });
    sim.command({ type: 'addFood', foodId: 'sunflower', grams: 6 });
    sim.command({ type: 'addFood', foodId: 'apple', grams: 6 });
    sim.command({ type: 'refillWater' });
    const food0 = cupFoodG(sim);
    const water0 = world(sim).waterCup.waterMl;
    const ledger0 = sim.getState().bio.ledger;
    const stats0 = sim.getStats();
    let biteSum = 0;
    let sipSum = 0;
    for (let t = 0; t < seconds; t += 600) {
      for (const e of sim.advanceSim(600, { coarse })) {
        if (e.type === 'bite') biteSum += e.grams;
        else if (e.type === 'sip') sipSum += e.ml;
      }
      // The identity holds at every instant, including while a morsel is in the beak or foot.
      const stats = sim.getStats();
      const ledger = sim.getState().bio.ledger;
      const left = food0 - cupFoodG(sim);
      expect(left).toBeCloseTo(ledger.foodInG - ledger0.foodInG + (stats.foodWasteG - stats0.foodWasteG) + (stats.heldG - stats0.heldG), 9);
      expect(left).toBeCloseTo(stats.foodTakenG - stats0.foodTakenG, 9);
    }
    const ledger = sim.getState().bio.ledger;
    const stats = sim.getStats();
    const ingested = ledger.foodInG - ledger0.foodInG;
    expect(ingested).toBeGreaterThan(3);
    expect(biteSum).toBeCloseTo(ingested, 9);
    expect(stats.foodWasteG - stats0.foodWasteG).toBeGreaterThan(0);
    expect(world(sim).foodCup.debrisG).toBeCloseTo(stats.foodWasteG - stats0.foodWasteG, 9);
    const drunk = ledger.drinkInMl - ledger0.drinkInMl;
    expect(drunk).toBeGreaterThan(2);
    expect(water0 - world(sim).waterCup.waterMl).toBeCloseTo(drunk, 9);
    expect(sipSum).toBeCloseTo(drunk, 9);
    expect(stats.waterTakenMl - stats0.waterTakenMl).toBeCloseTo(drunk, 9);
    for (const portion of world(sim).foodCup.food) expect(portion.grams).toBeGreaterThanOrEqual(0);
  });
});

describe('empty cups', () => {
  it('an empty food cup: the bird visibly searches and calls, but ingests nothing', () => {
    const sim = newSim();
    sim.advanceSim(6 * 3600, { coarse: true });
    sim.command({ type: 'emptyFoodCup' });
    const ledger0 = sim.getState().bio.ledger;
    const stats0 = sim.getStats();
    const hunger0 = sim.snapshot().signals.hunger;
    const events: SimEvent[] = [];
    const seen = new Set<string>();
    for (let t = 0; t < 12 * 3600; t += 20) {
      // Its calls come from its brain, lived through while it lives in front of someone (command
      // `live`, 16 Dec 2026): the last ten minutes.
      if (t === 12 * 3600 - 600) sim.command({ type: 'live', on: true });
      events.push(...sim.advanceSim(20, { coarse: true }));
      seen.add(sim.snapshot().behaviour.labelTr);
    }
    const ledger = sim.getState().bio.ledger;
    const stats = sim.getStats();
    expect(ledger.foodInG - ledger0.foodInG).toBe(0);
    expect(ledger.energyAbsorbedKJ - ledger0.energyAbsorbedKJ).toBeLessThan(40); // only what was already in the gut
    expect(stats.bites - stats0.bites).toBe(0);
    expect(stats.foodTakenG - stats0.foodTakenG).toBe(0);
    expect(events.some((e) => e.type === 'bite')).toBe(false);
    expect(sim.snapshot().heldFoodId).toBeNull();
    expect((stats.labelS['yem arama'] ?? 0) - (stats0.labelS['yem arama'] ?? 0)).toBeGreaterThan(60);
    expect((stats.labelS['yem işleme'] ?? 0) - (stats0.labelS['yem işleme'] ?? 0)).toBe(0);
    expect(seen.has('yem arama')).toBe(true);
    expect(events.some((e) => e.type === 'vocal' && e.kind === 'contactCall')).toBe(true);
    expect(sim.snapshot().signals.hunger).toBeGreaterThan(hunger0);
    // Drinking goes on as usual.
    expect(ledger.drinkInMl - ledger0.drinkInMl).toBeGreaterThan(5);

    // Food comes back: the bird eats again by itself.
    sim.command({ type: 'addFood', foodId: 'pellet', grams: 40 });
    sim.advanceSim(1800, { coarse: true });
    expect(sim.getState().bio.ledger.foodInG - ledger.foodInG).toBeGreaterThan(1);
  });

  it('an empty water cup: the bird searches for water but drinks nothing', () => {
    const sim = newSim();
    sim.advanceSim(6 * 3600, { coarse: true });
    expect(sim.command({ type: 'refillWater', ml: 0 }).ok).toBe(true);
    const ledger0 = sim.getState().bio.ledger;
    const stats0 = sim.getStats();
    const events = sim.advanceSim(10 * 3600, { coarse: true });
    const ledger = sim.getState().bio.ledger;
    const stats = sim.getStats();
    expect(ledger.drinkInMl - ledger0.drinkInMl).toBe(0);
    expect(stats.sips - stats0.sips).toBe(0);
    expect(events.some((e) => e.type === 'sip')).toBe(false);
    expect((stats.labelS['su arama'] ?? 0) - (stats0.labelS['su arama'] ?? 0)).toBeGreaterThan(30);
    expect((stats.labelS['su içme'] ?? 0) - (stats0.labelS['su içme'] ?? 0)).toBe(0);
    expect(sim.snapshot().signals.thirst).toBeGreaterThan(P('drink.startThirst'));
    sim.command({ type: 'refillWater' });
    sim.advanceSim(1800, { coarse: true });
    expect(sim.getState().bio.ledger.drinkInMl - ledger.drinkInMl).toBeGreaterThan(1);
  });
});

describe('owner commands change the world only', () => {
  it('refilling, emptying and cleaning change no BioState field and no signal', () => {
    const sim = newSim();
    sim.advanceSim(11 * 3600, { coarse: true });
    const bio0 = sim.getState().bio;
    const signals0 = sim.snapshot().signals;
    const first = world(sim).droppings[0];
    expect(first).toBeDefined();
    expect(sim.command({ type: 'cleanDropping', id: first?.id ?? -1 }).ok).toBe(true);
    expect(sim.command({ type: 'emptyFoodCup' }).ok).toBe(true);
    expect(sim.command({ type: 'addFood', foodId: 'pellet', grams: 40 }).ok).toBe(true);
    expect(sim.command({ type: 'addFood', foodId: 'walnut', grams: 3 }).ok).toBe(true);
    expect(sim.command({ type: 'refillWater' }).ok).toBe(true);
    expect(sim.command({ type: 'refillWater', ml: 80 }).ok).toBe(true);
    expect(sim.command({ type: 'cleanAll' }).ok).toBe(true);
    expect(sim.getState().bio).toEqual(bio0);
    expect(sim.snapshot().signals).toEqual(signals0);
    expect(cupFoodG(sim)).toBeCloseTo(43, 9);
    expect(world(sim).waterCup.waterMl).toBe(80);
    expect(world(sim).droppings).toHaveLength(0);
    expect(sim.snapshot().hygiene).toBe(1);
  });

  it('refuses toxic, unknown and overfilling food with a Turkish message and leaves the cup alone', () => {
    const sim = newSim();
    const before = JSON.stringify(world(sim).foodCup);
    const toxic = sim.command({ type: 'addFood', foodId: 'avocado', grams: 5 });
    expect(toxic.ok).toBe(false);
    expect(toxic.messageTr).toContain('Avokado yem kabına konamaz');
    expect(toxic.messageTr).toContain('persin');
    const chocolate = sim.command({ type: 'addFood', foodId: 'chocolate', grams: 1 });
    expect(chocolate.ok).toBe(false);
    expect(chocolate.messageTr).toContain('Çikolata');
    const unknown = sim.command({ type: 'addFood', foodId: 'pizza', grams: 5 });
    expect(unknown).toEqual({ ok: false, messageTr: 'Bu yem listede yok.' });
    const capacity = P('world.foodCapacityG');
    const tooMuch = sim.command({ type: 'addFood', foodId: 'pellet', grams: capacity });
    expect(tooMuch.ok).toBe(false);
    expect(tooMuch.messageTr).toContain('Yem kabı bu kadarını almaz');
    for (const grams of [0, -3, Number.NaN, Number.POSITIVE_INFINITY]) {
      expect(sim.command({ type: 'addFood', foodId: 'pellet', grams }).ok).toBe(false);
    }
    expect(JSON.stringify(world(sim).foodCup)).toBe(before);
    expect(sim.command({ type: 'refillWater', ml: P('world.waterCapacityMl') + 1 }).ok).toBe(false);
    expect(sim.command({ type: 'refillWater', ml: -1 }).ok).toBe(false);
    expect(sim.command({ type: 'cleanDropping', id: 123456 }).ok).toBe(false);
    expect(sim.command({ type: 'setName', name: '   ' }).ok).toBe(false);
    expect(sim.command({ type: 'setLights', onHour: 7, offHour: 0 }).ok).toBe(false);
    expect(sim.command({ type: 'setLights', onHour: 7, offHour: 20 }).ok).toBe(true);
    expect(sim.command({ type: 'setBirdSize', lengthDip: 5 }).ok).toBe(false);
  });

  it('a dropping in a cup contaminates it until the cup is emptied or refilled', () => {
    const sim = newSim();
    sim.advanceSim(8 * 3600, { coarse: true });
    const state = sim.getState();
    const ws = state.world as WorldState;
    ws.foodCup.contaminated = true;
    ws.waterCup.contaminated = true;
    const dirty = Simulation.restore(state, { rooms: CLI_ROOMS, tzOffsetMin: 0 });
    expect(dirty.snapshot().hygiene).toBeLessThan(1);
    for (const d of world(dirty).droppings) dirty.command({ type: 'cleanDropping', id: d.id });
    // Wiping the droppings away restores the habitat score, but the cups stay marked.
    expect(dirty.snapshot().hygiene).toBe(1);
    expect(world(dirty).foodCup.contaminated).toBe(true);
    expect(world(dirty).waterCup.contaminated).toBe(true);
    const cups = dirty.snapshot().props.filter((p) => p.contaminated === true);
    expect(cups).toHaveLength(2);
    dirty.command({ type: 'emptyFoodCup' });
    dirty.command({ type: 'refillWater' });
    expect(world(dirty).foodCup.contaminated).toBe(false);
    expect(world(dirty).waterCup.contaminated).toBe(false);
  });
});

describe('closed-time policies', () => {
  function prepared(): Simulation {
    const sim = newSim();
    sim.advanceSim(15 * 3600, { coarse: true });
    return sim;
  }

  it('maintenance (default): only the clock and the age move; nothing is harmed', () => {
    const sim = prepared();
    const before = sim.getState();
    const age0 = sim.snapshot().signals.ageDays;
    const report = sim.applyOffline(9 * DAY_S * 1000);
    const after = sim.getState();
    expect(report.policy).toBe('maintenance');
    expect(report.elapsedRealS).toBe(9 * DAY_S);
    expect(after.simTimeMs - before.simTimeMs).toBe(9 * DAY_S * 1000);
    expect(sim.snapshot().signals.ageDays - age0).toBeCloseTo(9, 6);
    const strip = (s: SimState) => ({ ...s.bio, trustSlow: 0, trustSession: 0, intakeHistory: [], irisTone: 0 });
    expect(strip(after)).toEqual(strip(before));
    // Bookkeeping of the age only: the 7-day intake window moved past the 9 days crossed, and
    // the iris shows the tone of the new age.
    expect(after.bio.intakeHistory).toHaveLength(P('diet.historyDays'));
    for (const day of after.bio.intakeHistory) expect(day).toEqual({});
    expect(after.bio.irisTone).toBeGreaterThanOrEqual(before.bio.irisTone);
    expect(after.world).toEqual(before.world);
    expect(after.bio.trustSlow).toBeLessThanOrEqual(before.bio.trustSlow);
    expect(before.bio.trustSlow - after.bio.trustSlow).toBeLessThanOrEqual(P('offline.trustDecayMax') + 1e-12);
    expect(report.linesTr.join(' ')).toContain('SİMÜLE EDİLMEDİ');
    expect(report.linesTr.join(' ')).toContain('simülasyon varsayımı');
    // The bird simply goes on living afterwards.
    sim.advanceSim(DAY_S, { coarse: true });
    expect(sim.getState().bio.ledger.foodInG).toBeGreaterThan(before.bio.ledger.foodInG);
  });

  it('nearReal: at most 14 days are simulated with a caretaker; health and mass are not harmed', () => {
    const sim = prepared();
    expect(sim.command({ type: 'setOfflinePolicy', policy: 'nearReal' }).ok).toBe(true);
    const before = sim.getState();
    const mass0 = sim.snapshot().signals.mass;
    const t0 = performance.now();
    const report = sim.applyOffline(30 * DAY_S * 1000);
    const wallS = (performance.now() - t0) / 1000;
    console.log(`nearReal catch-up of 14 sim days: ${wallS.toFixed(2)} s`);
    const after = sim.getState();
    expect(report.policy).toBe('nearReal');
    expect(after.simTimeMs - before.simTimeMs).toBe(30 * DAY_S * 1000);
    const ledger = after.bio.ledger;
    const eaten = ledger.foodInG - before.bio.ledger.foodInG;
    // 14 simulated days of normal eating, not 30.
    expect(eaten).toBeGreaterThan(14 * 18);
    expect(eaten).toBeLessThan(14 * 36);
    expect(after.bio.health).toBeGreaterThanOrEqual(Math.min(before.bio.health, P('offline.healthFloor')));
    expect(after.bio.health).toBeGreaterThan(0.85);
    expect(Math.abs(sim.snapshot().signals.mass - mass0)).toBeLessThan(15);
    expect(sim.snapshot().signals.bcs).toBeGreaterThan(2.5);
    const text = report.linesTr.join(' ');
    expect(text).toContain('SİMÜLE EDİLDİ');
    expect(text).toContain('en fazla 14 gün');
    expect(text).toContain('gözlem değildir');
    expect(sim.getStats().lockViolations).toBe(0);
  });

  it('nearReal protects a bird whose cups ran dry: the caretaker fills them and the floors hold', () => {
    const sim = prepared();
    sim.command({ type: 'setOfflinePolicy', policy: 'nearReal' });
    sim.command({ type: 'emptyFoodCup' });
    sim.command({ type: 'refillWater', ml: 0 });
    const before = sim.getState();
    const report = sim.applyOffline(5 * DAY_S * 1000);
    const after = sim.getState();
    expect(after.bio.ledger.foodInG - before.bio.ledger.foodInG).toBeGreaterThan(5 * 18);
    expect(after.bio.ledger.drinkInMl - before.bio.ledger.drinkInMl).toBeGreaterThan(5 * 15);
    expect(after.bio.health).toBeGreaterThan(0.85);
    expect(report.linesTr.some((line) => line.includes('bakıcı'))).toBe(true);
  });

  it('maintenance over 400 days: the iris tone matches the new age at once, the intake window is empty', () => {
    const sim = prepared();
    sim.applyOffline(400 * DAY_S * 1000);
    const state = sim.getState();
    const ageDays = (state.simTimeMs - state.bio.hatchSimMs) / (DAY_S * 1000);
    expect(state.bio.irisTone).toBeCloseTo(irisToneAt(ageDays), 12);
    const iris = state.bio.irisTone;
    sim.advanceSim(120, { coarse: true });
    expect(sim.getState().bio.irisTone - iris).toBeLessThan(1e-4);
    expect(sim.getState().bio.intakeHistory.slice(1).every((d) => Object.keys(d).length === 0)).toBe(true);
  });

  it('nearReal fat floor: the simulation stops before the floor instead of creating fat (energy still closes)', () => {
    const base = prepared().getState();
    const floor = P('offline.fatFloorFrac') * P('body.fatRefFrac') * base.bio.idealMass;
    base.bio.fat = floor + 0.3;
    base.options.offlinePolicy = 'nearReal';
    const sim = Simulation.restore(base, { rooms: CLI_ROOMS, tzOffsetMin: 0 });
    const before = sim.getState();
    const report = sim.applyOffline(3 * DAY_S * 1000);
    const after = sim.getState();
    expect(after.simTimeMs - before.simTimeMs).toBe(3 * DAY_S * 1000);
    expect(after.bio.fat).toBeGreaterThanOrEqual(floor);
    expect(report.linesTr.join(' ')).toContain('simülasyon');
    expect(report.linesTr.some((l) => l.includes('durduruldu'))).toBe(true);
    // Energy ledger identity (see metabolism.ts): nothing was booked outside the named terms.
    const l0 = before.bio.ledger;
    const l1 = after.bio.ledger;
    const leanDry = 1 - P('body.leanWaterFrac');
    const stored =
      after.bio.reserve - before.bio.reserve +
      P('energy.fatKJPerG') * (after.bio.fat - before.bio.fat) +
      P('energy.mePerGProteinKJ') * leanDry * (after.bio.lean - before.bio.lean);
    const residual = l1.energyAbsorbedKJ - l0.energyAbsorbedKJ - (l1.energySpentKJ - l0.energySpentKJ) - (l1.conversionHeatKJ - l0.conversionHeatKJ) - stored;
    expect(Math.abs(residual)).toBeLessThan(1e-6);
  });

  it('zero or invalid closed time does nothing', () => {
    const sim = prepared();
    const before = sim.getState();
    for (const ms of [0, -5, Number.NaN]) {
      const report = sim.applyOffline(ms);
      expect(report.advancedSimS).toBe(0);
    }
    expect(sim.getState()).toEqual(before);
  });
});
