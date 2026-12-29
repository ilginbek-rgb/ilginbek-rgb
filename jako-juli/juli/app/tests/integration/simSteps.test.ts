/**
 * Stepping: fine (50 ms motion tick) against coarse steps, bounded per-tick changes, pause, speed
 * and step-split independence.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import { POSE_RANGES, SCALAR_CHANNELS, poseInRange } from '../../src/core/world/pose';
import { CLI_EPOCH_MS, CLI_ROOMS, meanOfRows, runOwnerDays } from '../../scripts/sim-cli';
import type { DayRow } from '../../scripts/sim-cli';

function newSim(seed = 51): Simulation {
  const sim = Simulation.createNew({ seed, nowRealMs: CLI_EPOCH_MS, rooms: CLI_ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  sim.setStrict(true);
  return sim;
}

/** Three days of one bird in fine and in coarse steps; each bird is run once per test file. */
const BOTH = new Map<number, { fine: DayRow[]; coarse: DayRow[] }>();

/**
 * The same three days as `runOwnerDays({ seed, days: 3 })`, run a day at a time. A fine day keeps
 * this process busy for many seconds, and the test runner gives up on a worker that is silent
 * for a minute: between two days it gets a word in.
 */
async function threeDays(seed: number, coarse: boolean): Promise<DayRow[]> {
  const rows: DayRow[] = [];
  let sim: Simulation | null = null;
  for (let day = 1; day <= 3; day++) {
    const run = runOwnerDays(sim ? { sim, days: 1, coarse, strict: true } : { seed, days: 1, coarse, strict: true });
    sim = run.sim;
    rows.push({ ...(run.rows[0] as DayRow), day });
    await new Promise<void>((resolve) => setTimeout(resolve, 20));
  }
  return rows;
}

describe('fine and coarse stepping agree', () => {
  it('3 fine sim days: each takes far less than 60 s, and daily totals are within 10 % of the coarse run', () => {
    const t0 = performance.now();
    const fine = runOwnerDays({ seed: 51, days: 3, coarse: false, strict: true }).rows;
    const fineWallS = (performance.now() - t0) / 1000;
    const t1 = performance.now();
    const coarse = runOwnerDays({ seed: 51, days: 3, coarse: true, strict: true }).rows;
    const coarseWallS = (performance.now() - t1) / 1000;
    BOTH.set(51, { fine, coarse });
    console.log(`fine: ${(fineWallS / 3).toFixed(2)} s per sim day; coarse: ${(coarseWallS / 3).toFixed(2)} s per sim day`);
    expect(fineWallS / 3).toBeLessThan(60);

    const columns: Array<[string, (r: DayRow) => number]> = [
      ['intake g', (r) => r.intakeG],
      ['energy absorbed kJ', (r) => r.energyInKJ],
      ['energy spent kJ', (r) => r.energyOutKJ],
      ['drinking mL', (r) => r.drinkMl],
      ['evaporation mL', (r) => r.evapMl],
      ['faecal dry g', (r) => r.faecalDryG],
      ['urates g', (r) => r.uratesG],
      ['sleep h', (r) => r.sleepH],
    ];
    for (const [name, pick] of columns) {
      const a = meanOfRows(fine, 2, 3, pick);
      const b = meanOfRows(coarse, 2, 3, pick);
      expect(Math.abs(a - b) / b, `${name}: fine ${a.toFixed(2)} vs coarse ${b.toFixed(2)}`).toBeLessThanOrEqual(0.1);
    }
    expect(Math.abs((fine[2]?.mass ?? 0) - (coarse[2]?.mass ?? 0))).toBeLessThan(2);
    expect(fine.reduce((sum, r) => sum + r.lockViolations + r.rehomes, 0)).toBe(0);
    for (const r of fine) {
      expect(r.flights, `fine day ${r.day}`).toBeGreaterThan(5);
      expect(r.climbs, `fine day ${r.day}`).toBe(0);
      expect(r.walks, `fine day ${r.day}`).toBeGreaterThan(5);
    }
    // Time budget, not a band (16 Dec 2026): alone 112 s on the bird's machine; fine eating runs the
    // motor cells every millisecond, the pause between morsels too since motor slice 2b.
  }, 240_000);

  // The number of droppings is a count of some forty events in two days, and when each of them
  // falls hangs on what the bird happens to do (it voids before a take-off, it holds on a cup
  // rim): one bird alone differs between two runs by more than the band (measured over eight
  // birds on 10 December 2026: -1.5 to +3.5 a day, mean +0.6). The band is the same 10 %; what
  // it is asked of is the mean over five birds. The birds are those the decision tests and
  // measurements use, in the order they were first used, not chosen by their result.
  //
  // The minutes of eating are asked of the same five birds since 24 Dec 2026 (§307): over eight birds one bird
  // alone differed by -11.4 to +9.7 %, their mean by 1.4 % (the version before: -10.0 to +3.4 %, mean 2.4 %).
  it('the number of droppings and the minutes of eating a day agree within 10 % of the coarse run over five birds', async () => {
    const rows: Array<{ seed: number; fine: number; coarse: number; fineEat: number; coarseEat: number }> = [];
    for (const seed of [51, 7, 3, 23, 77]) {
      let runs = BOTH.get(seed);
      if (!runs) {
        runs = { fine: await threeDays(seed, false), coarse: await threeDays(seed, true) };
        BOTH.set(seed, runs);
      }
      rows.push({
        seed,
        fine: meanOfRows(runs.fine, 2, 3, (r) => r.droppings),
        coarse: meanOfRows(runs.coarse, 2, 3, (r) => r.droppings),
        fineEat: meanOfRows(runs.fine, 2, 3, (r) => r.feedingMin),
        coarseEat: meanOfRows(runs.coarse, 2, 3, (r) => r.feedingMin),
      });
    }
    const mean = (pick: (r: (typeof rows)[number]) => number): number => rows.reduce((sum, r) => sum + pick(r), 0) / rows.length;
    const a = mean((r) => r.fine);
    const b = mean((r) => r.coarse);
    console.log(`droppings a day, days 2-3, fine / coarse: ${rows.map((r) => `bird ${r.seed} ${r.fine.toFixed(1)} / ${r.coarse.toFixed(1)}`).join(', ')}; mean ${a.toFixed(2)} / ${b.toFixed(2)}`);
    expect(Math.abs(a - b) / b, `droppings: fine ${a.toFixed(2)} vs coarse ${b.toFixed(2)}`).toBeLessThanOrEqual(0.1);
    const c = mean((r) => r.fineEat);
    const d = mean((r) => r.coarseEat);
    console.log(`minutes of eating a day, days 2-3, fine / coarse: ${rows.map((r) => `bird ${r.seed} ${r.fineEat.toFixed(1)} / ${r.coarseEat.toFixed(1)}`).join(', ')}; mean ${c.toFixed(2)} / ${d.toFixed(2)}`);
    expect(Math.abs(c - d) / d, `feeding min: fine ${c.toFixed(2)} vs coarse ${d.toFixed(2)}`).toBeLessThanOrEqual(0.1);
    // Time budget, not a band (16 Dec 2026): five birds, three fine days each; a fine day takes
    // about 37 s alone (fine eating runs the motor cells every millisecond, the pause between
    // morsels too since motor slice 2b), so about 620 s; the 600 s it had ran out at 629 s. Alone with this budget: 580 s.
  }, 1_300_000);
});

describe('no arbitrary jumps at the motion tick', () => {
  it('reserve, water, hunger, thirst, position and pose change by bounded amounts per 50 ms tick', () => {
    const sim = newSim();
    sim.advanceSim(7 * 3600, { coarse: true });
    const worst: Record<string, number> = {};
    const note = (key: string, value: number): void => {
      if (!(value <= (worst[key] ?? 0))) worst[key] = value;
    };
    let ticks = 0;
    let flyingTicks = 0;
    let bites = 0;
    let sips = 0;
    let droppings = 0;
    let poseProblems = 0;
    // Windows of 2.5 sim minutes at the motion tick, each opened while a chosen behaviour runs.
    const wanted = ['eat', 'drink', 'explore', 'preen', 'perchIdle', 'rest'];
    // The last window opens when the cloaca is nearly due, so a voiding tick is always covered.
    // "Nearly due" is judged at rest: while the bird walks the threshold is lower
    // (`void.locoFactor`), so an urge read in mid-walk falls back when it stops (0.974 -> 0.838
    // in the run that showed this, and the next dropping came more than 300 s later).
    // Fourteen since 23 Dec 2026 (thirteen before): a third eating window. A window opens whenever the
    // bird is eating, also at the last second of a meal: over 14 birds the first one held 0 to 7 bites
    // both before and after the change of that day (56 and 54 in all), and with two of them one bird
    // came to 5 bites, too few to say that biting ticks were looked at.
    const WINDOWS = 14;
    const due = (): boolean => {
      const snap = sim.snapshot();
      return snap.signals.voidUrge >= 0.98 && snap.behaviour.id !== 'sleep' && sim.getState().bio.activity !== 'locomotion';
    };
    for (let window = 0; window < WINDOWS; window++) {
      const id = wanted[window % wanted.length];
      const ready = window === WINDOWS - 1 ? due : () => sim.snapshot().behaviour.id === id;
      let opened = false;
      for (let guard = 0; guard < 43_200 && !opened; guard++) {
        if (!ready()) {
          sim.advanceSim(2, { coarse: true });
          continue;
        }
        // The first fine bio step also settles the time left over from the coarse stretch.
        sim.advanceSim(1);
        // That second goes unwatched. On 29 Dec 2026 the bird voided in it (urge 0.000 when the
        // window opened), so a window meant for a dropping opens only if it is still due after it.
        opened = window < WINDOWS - 1 || ready();
      }
      expect(opened).toBe(true);
      let prevSnap = sim.snapshot();
      let prevBio = sim.getState().bio;
      const length = prevSnap.bird.lengthDip;
      for (let i = 0; i < 3000; i++) {
        const events = sim.advanceSim(0.05);
        const snap = sim.snapshot();
        const bio = sim.getState().bio;
        ticks += 1;
        expect(snap.tick).toBe(prevSnap.tick + 1);
        let bite = 0; // grams swallowed or sipped in this tick
        let dropped = false;
        for (const e of events) {
          if (e.type === 'bite') {
            bites += 1;
            bite += e.grams;
          } else if (e.type === 'sip') {
            sips += 1;
            bite += e.ml;
          } else if (e.type === 'dropping') {
            droppings += 1;
            dropped = true;
          }
        }
        note('reserve kJ', Math.abs(bio.reserve - prevBio.reserve));
        note('water mL', Math.abs(bio.water - prevBio.water));
        note('fat g', Math.abs(bio.fat - prevBio.fat));
        note('lean g', Math.abs(bio.lean - prevBio.lean));
        note('health', Math.abs(bio.health - prevBio.health));
        note('hunger', Math.abs(snap.signals.hunger - prevSnap.signals.hunger));
        note('thirst', Math.abs(snap.signals.thirst - prevSnap.signals.thirst));
        // Mass changes in a tick only by what was swallowed, sipped or voided in that tick.
        if (!dropped) note('mass g beyond bite and sip', Math.abs(snap.signals.mass - prevSnap.signals.mass) - bite);
        const moved = Math.hypot(snap.bird.x - prevSnap.bird.x, snap.bird.y - prevSnap.bird.y) / length;
        const flying = snap.bird.mode === 'flying';
        const wasFlying = prevSnap.bird.mode === 'flying';
        if (flying) flyingTicks += 1;
        if (!flying && !wasFlying) note('position off the wing, body lengths', moved);
        else if (flying && wasFlying) note('position in flight, body lengths', moved);
        else note('anchor change at take-off or toe wrap, body lengths', moved);
        if (!poseInRange(snap.bird.pose)) poseProblems += 1;
        for (const key of SCALAR_CHANNELS) {
          if (key === 'wingFlap' || key === 'stepPhase' || key === 'eyeClosed') continue;
          const [lo, hi] = POSE_RANGES[key];
          note('pose step, fraction of the channel range', Math.abs(snap.bird.pose[key] - prevSnap.bird.pose[key]) / (hi - lo));
        }
        prevSnap = snap;
        prevBio = bio;
      }
      sim.advanceSim(20 * 60, { coarse: true });
    }
    console.log(`per-tick maxima over ${ticks} fine ticks:`, JSON.stringify(worst));
    expect(ticks).toBe(WINDOWS * 3000);
    expect(flyingTicks).toBeGreaterThan(20);
    expect(bites).toBeGreaterThan(5);
    expect(sips).toBeGreaterThan(5);
    expect(droppings).toBeGreaterThan(0);
    expect(poseProblems).toBe(0);
    expect(worst['reserve kJ']).toBeLessThan(0.1);
    expect(worst['water mL']).toBeLessThan(0.01);
    expect(worst['fat g']).toBeLessThan(0.002);
    expect(worst['lean g']).toBeLessThan(0.002);
    expect(worst['health']).toBeLessThan(0.001);
    expect(worst['hunger']).toBeLessThan(0.03);
    expect(worst['thirst']).toBeLessThan(0.05);
    expect(worst['mass g beyond bite and sip']).toBeLessThan(0.05);
    expect(worst['position off the wing, body lengths']).toBeLessThan(0.12);
    expect(worst['position in flight, body lengths']).toBeLessThan(0.5);
    // The anchor moves from the feet to the body centre (and back) once per flight.
    expect(worst['anchor change at take-off or toe wrap, body lengths']).toBeLessThan(0.6);
    expect(worst['pose step, fraction of the channel range']).toBeLessThan(0.45);
  });
});

describe('pause, speed and step splitting', () => {
  it('a paused simulation does not change at all', () => {
    const sim = newSim();
    sim.advanceSim(9 * 3600, { coarse: true });
    expect(sim.command({ type: 'setPaused', paused: true }).ok).toBe(true);
    const before = sim.getState();
    for (let i = 0; i < 200; i++) expect(sim.advance(100, CLI_EPOCH_MS + i * 100)).toEqual([]);
    expect(sim.snapshot().paused).toBe(true);
    expect(sim.getState()).toEqual(before);
    sim.command({ type: 'setPaused', paused: false });
    sim.advance(100);
    expect(sim.getState().simTimeMs).toBe(before.simTimeMs + 100);
  });

  it('age and sim time are the same at speeds 1, 10 and 60 and in coarse steps', () => {
    const simSeconds = 600;
    const ages: number[] = [];
    const times: number[] = [];
    for (const speed of [1, 10, 60]) {
      const sim = newSim();
      expect(sim.command({ type: 'setSpeed', speed }).ok).toBe(true);
      const frames = (simSeconds * 1000) / speed / 100;
      for (let i = 0; i < frames; i++) sim.advance(100);
      ages.push(sim.snapshot().signals.ageDays);
      times.push(sim.getState().simTimeMs);
      expect(sim.snapshot().tick).toBe(simSeconds * 20);
    }
    const coarse = newSim();
    coarse.advanceSim(simSeconds, { coarse: true });
    ages.push(coarse.snapshot().signals.ageDays);
    times.push(coarse.getState().simTimeMs);
    for (const t of times) expect(t).toBe(CLI_EPOCH_MS + simSeconds * 1000);
    for (const a of ages) expect(a).toBe(ages[0]);
    expect(newSim().command({ type: 'setSpeed', speed: 7 }).ok).toBe(false);
  });

  it('one long real frame is capped instead of producing a huge step', () => {
    const sim = newSim();
    sim.advance(3_600_000);
    expect(sim.getState().simTimeMs - CLI_EPOCH_MS).toBeLessThanOrEqual(5000);
  });

  it('advanceSim(a) then advanceSim(b) equals advanceSim(a + b) on tick boundaries (fine)', () => {
    const one = newSim();
    const two = newSim();
    for (const sim of [one, two]) sim.advanceSim(9 * 3600, { coarse: true });
    const eventsOne = [...one.advanceSim(7.35), ...one.advanceSim(292.65)];
    const eventsTwo = two.advanceSim(300);
    expect(one.getState()).toEqual(two.getState());
    expect(eventsOne).toEqual(eventsTwo);
    // Sub-tick remainders are carried, not lost: 3 x 0.125 s = 7.5 ticks -> 7 ticks + 25 ms.
    const three = newSim();
    for (let i = 0; i < 3; i++) three.advanceSim(0.125);
    expect(three.snapshot().tick).toBe(7);
    three.advanceSim(0.025);
    expect(three.snapshot().tick).toBe(8);
  });

  it('advanceSim(a) then advanceSim(b) equals advanceSim(a + b) on the coarse grid', () => {
    const one = newSim();
    const two = newSim();
    const eventsOne = [...one.advanceSim(4 * 3600, { coarse: true }), ...one.advanceSim(8 * 3600, { coarse: true })];
    const eventsTwo = two.advanceSim(12 * 3600, { coarse: true });
    expect(one.getState()).toEqual(two.getState());
    expect(eventsOne).toEqual(eventsTwo);
  });

  it('re-entrains the circadian day toward the wall clock by at most 1.5 h per sim day at speed 1', () => {
    const sim = newSim();
    // Six hours of accelerated time: the sim clock is now 6 h ahead of the wall clock.
    sim.advanceSim(6 * 3600, { coarse: true });
    const wallStart = CLI_EPOCH_MS;
    const offset0 = sim.getState().options.circadianOffsetMs;
    const realS = 3600;
    for (let i = 0; i < realS * 10; i++) sim.advance(100, wallStart + i * 100);
    const shiftH = Math.abs(sim.getState().options.circadianOffsetMs - offset0) / 3_600_000;
    expect(shiftH).toBeGreaterThan(0);
    expect(shiftH).toBeLessThanOrEqual((1.5 * realS) / 86_400 + 1e-9);
    // At another speed the phase is left alone.
    sim.command({ type: 'setSpeed', speed: 10 });
    const held = sim.getState().options.circadianOffsetMs;
    for (let i = 0; i < 100; i++) sim.advance(100, wallStart + i * 100);
    expect(sim.getState().options.circadianOffsetMs).toBe(held);
  });
});
