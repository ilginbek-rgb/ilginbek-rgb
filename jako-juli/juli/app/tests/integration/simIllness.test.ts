/**
 * Illness and exhaustion with the REAL behaviour system, and health under good care:
 *  - a bird whose food cup stays empty is hungry (hunger near 1), searches the empty cup more
 *    and more often, loses mass gradually down to a protective floor >= 340 g, and once its
 *    stores are spent it rests fluffed and crouched and hardly flies;
 *  - a bird without water shows the same lethargy as its health falls;
 *  - a bird whose owner refills and cleans every day keeps health >= 0.98 for 14 days.
 */
import { describe, expect, it } from 'vitest';
import { LABEL } from '../../src/core/behaviour/types';
import { bodyMass } from '../../src/core/bio/engine';
import { leanTarget } from '../../src/core/bio/body';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import { CLI_EPOCH_MS, CLI_ROOMS, runOwnerDays } from '../../scripts/sim-cli';

const DAY_S = 86_400;
const HOUR_S = 3600;

interface Day {
  mass: number;
  lean: number;
  leanTarget: number;
  spentKJ: number;
  flights: number;
  health: number;
  meanHungerLight: number;
  min: Record<string, number>;
}

function newSim(): Simulation {
  return Simulation.createNew({ seed: 51, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
}

/** Runs `days` coarse days; `care` is called at the start of each day. */
function runDays(sim: Simulation, days: number, care: (sim: Simulation) => void): Day[] {
  const out: Day[] = [];
  for (let d = 0; d < days; d++) {
    care(sim);
    const a = sim.getState();
    const sa = sim.getStats();
    let hungerSum = 0;
    let hungerN = 0;
    for (let h = 0; h < 24; h++) {
      sim.advanceSim(HOUR_S, { coarse: true });
      const snap = sim.snapshot();
      if (snap.signals.darkness < 0.05) {
        hungerSum += snap.signals.hunger;
        hungerN += 1;
      }
    }
    const b = sim.getState();
    const sb = sim.getStats();
    const min: Record<string, number> = {};
    for (const key of Object.keys(sb.labelS)) min[key] = ((sb.labelS[key] ?? 0) - (sa.labelS[key] ?? 0)) / 60;
    out.push({
      mass: bodyMass(b.bio),
      lean: b.bio.lean,
      leanTarget: leanTarget(b.bio.idealMass, (b.simTimeMs - b.bio.hatchSimMs) / (DAY_S * 1000)),
      spentKJ: b.bio.ledger.energySpentKJ - a.bio.ledger.energySpentKJ,
      flights: sb.flights - sa.flights,
      health: b.bio.health,
      meanHungerLight: hungerSum / Math.max(1, hungerN),
      min,
    });
  }
  return out;
}

const mean = (xs: number[]): number => xs.reduce((s, x) => s + x, 0) / xs.length;
const label = (d: Day, l: string): number => d.min[l] ?? 0;

describe('starvation: empty food cup for 11 days, water refilled daily', () => {
  const fedSim = newSim();
  const fed = runDays(fedSim, 4, (s) => {
    s.command({ type: 'emptyFoodCup' });
    s.command({ type: 'addFood', foodId: 'pellet', grams: 50 });
    s.command({ type: 'refillWater' });
  });
  const sim = newSim();
  sim.advanceSim(DAY_S, { coarse: true });
  sim.command({ type: 'emptyFoodCup' });
  const days = runDays(sim, 11, (s) => {
    s.command({ type: 'refillWater' });
  });

  it('prints the course', () => {
    for (const [i, d] of days.entries()) {
      console.log(
        `aç gün ${i + 1}: kütle ${d.mass.toFixed(1)} g, harcanan ${d.spentKJ.toFixed(0)} kJ, açlık ${d.meanHungerLight.toFixed(2)}, ` +
          `uçuş ${d.flights}, yem arama ${label(d, LABEL.searchFood).toFixed(0)} dk, kabarık dinlenme ${label(d, LABEL.sickRest).toFixed(0)} dk, ` +
          `tüy bakımı ${label(d, LABEL.preen).toFixed(0)} dk, sağlık ${d.health.toFixed(2)}`,
      );
    }
    expect(days).toHaveLength(11);
  });

  it('is hungry: daytime hunger near 1 from the third day of the fast on', () => {
    for (const d of days.slice(2)) expect(d.meanHungerLight).toBeGreaterThan(0.88);
    expect(mean(fed.slice(1).map((d) => d.meanHungerLight))).toBeLessThan(0.5);
  });

  it('searches the empty cup, more often than a fed bird ever does', () => {
    for (const d of days) expect(label(d, LABEL.searchFood)).toBeGreaterThan(15);
    for (const d of fed) expect(label(d, LABEL.searchFood)).toBeLessThan(1);
  });

  it('loses mass gradually (< 7 % a day) and stops at a floor >= 340 g, lean at or above its floor', () => {
    let prev = days[0]!.mass;
    for (const d of days.slice(1)) {
      expect((prev - d.mass) / prev).toBeLessThan(0.07);
      prev = d.mass;
    }
    for (const d of days) {
      expect(d.mass).toBeGreaterThan(340);
      expect(d.lean).toBeGreaterThanOrEqual(P('body.leanFloorFrac') * d.leanTarget - 1e-9);
    }
  });

  it('expenditure fades with the stores instead of being cut off at once', () => {
    for (let i = 1; i < days.length; i++) {
      const before = days[i - 1]!.spentKJ;
      expect(days[i]!.spentKJ).toBeLessThanOrEqual(before + 5);
      expect(days[i]!.spentKJ).toBeGreaterThan(0.08 * before);
    }
  });

  it('once the stores are spent it rests fluffed and crouched, hardly flies and stops preening', () => {
    const late = days.slice(-4);
    const fedFlights = mean(fed.map((d) => d.flights));
    const fedPreen = mean(fed.map((d) => label(d, LABEL.preen)));
    for (const d of late) {
      expect(label(d, LABEL.sickRest)).toBeGreaterThan(240);
      expect(label(d, LABEL.preen)).toBeLessThan(0.2 * fedPreen);
      expect(label(d, LABEL.inspect)).toBeLessThan(5);
    }
    // Flights over the four days together, not day by day: the exhausted bird flies in pairs
    // (down to search under the empty cup and back up) a few times a day, and one day's count is
    // too small a number to hold a band. Measured over 24 seeds: docs/TEST-SONUCLARI.md, 19.
    expect(mean(late.map((d) => d.flights))).toBeLessThan(0.15 * fedFlights);
    for (const d of fed) expect(label(d, LABEL.sickRest)).toBe(0);
  });

  it('recovers its routine within two weeks once food is back', () => {
    const back = runDays(sim, 14, (s) => {
      s.command({ type: 'emptyFoodCup' });
      s.command({ type: 'addFood', foodId: 'pellet', grams: 60 });
      s.command({ type: 'refillWater' });
    });
    const day8 = back[7]!;
    const settled = back.slice(-3);
    console.log(
      `yeniden beslenme 8. gün: kütle ${day8.mass.toFixed(1)} g, sağlık ${day8.health.toFixed(2)}, uçuş ${day8.flights}; ` +
        `günlük uçuş ${back.map((d) => d.flights).join(' ')}`,
    );
    expect(day8.mass).toBeGreaterThan(days[days.length - 1]!.mass + 20);
    // Flights on days 12-14, not on day 8: the eighth day is the first one without sick rest, the
    // steepest part of the way back, where one day earlier or later decides (same measurement).
    expect(mean(settled.map((d) => d.flights))).toBeGreaterThan(5 * mean(days.slice(-4).map((d) => d.flights)) + 5);
  });
});

describe('no water for 10 days (food topped up daily)', () => {
  const sim = newSim();
  sim.advanceSim(DAY_S, { coarse: true });
  sim.command({ type: 'refillWater', ml: 0 });
  const days = runDays(sim, 10, (s) => {
    s.command({ type: 'emptyFoodCup' });
    s.command({ type: 'addFood', foodId: 'pellet', grams: 50 });
  });

  it('becomes lethargic as health falls: sick rest appears, flights and preening drop', () => {
    const first = days[0]!;
    const late = days.slice(-3);
    console.log(days.map((d, i) => `susuz gün ${i + 1}: sağlık ${d.health.toFixed(2)}, uçuş ${d.flights}, kabarık dinlenme ${label(d, LABEL.sickRest).toFixed(0)} dk`).join('\n'));
    for (const d of late) {
      expect(d.health).toBeLessThan(0.65);
      expect(label(d, LABEL.sickRest)).toBeGreaterThan(60);
      expect(d.flights).toBeLessThan(0.6 * first.flights);
      expect(label(d, LABEL.preen)).toBeLessThan(0.6 * label(first, LABEL.preen));
    }
  });
});

describe('ideal care: refilled and cleaned every day', () => {
  const run = runOwnerDays({ days: 14, coarse: true, cleanEveryDays: 1 });

  it('keeps health >= 0.98 for 14 days, and droppings left for days do lower it', () => {
    for (const r of run.rows) expect(r.health, `day ${r.day}`).toBeGreaterThanOrEqual(0.98);
    const dirty = runOwnerDays({ days: 14, coarse: true, cleanEveryDays: 0 });
    const last = dirty.rows[dirty.rows.length - 1]!;
    console.log(`hiç temizlenmeyen ortam 14. gün: temizlik ${last.hygiene.toFixed(2)}, sağlık ${last.health.toFixed(3)}`);
    expect(last.hygiene).toBeLessThan(0.1);
    expect(last.health).toBeLessThan(0.95);
  });
});
