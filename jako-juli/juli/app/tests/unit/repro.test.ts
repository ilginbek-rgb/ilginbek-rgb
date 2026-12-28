/**
 * The female reproductive body (bio/repro.ts), the laid eggs (bio/egg.ts) and the hypothalamus
 * (neuro/hypo.ts). Long processes are run by simulation, not assumed.
 *
 * In the body tests the hypothalamus is replaced by a fixed GnRH firing: they measure the ovary,
 * the oviduct and calcium, not what makes the cells fire. The circuit is measured on its own.
 */
import { afterAll, describe, expect, it } from 'vitest';
import { bodyMass, createBioState, stepBioSlow as stepSlow } from '../../src/core/bio/engine';
import { broodContact, eggsUnder, stepEggs } from '../../src/core/bio/egg';
import { YOLK_FULL_G, createReproState, e2Rise, eggBound, ionisedCa, maturity, pubertyDaysFor, reproEnergy, reproWater } from '../../src/core/bio/repro';
import { HypoCircuit } from '../../src/core/neuro/hypo';
import type { HypoInput } from '../../src/core/neuro/hypo';
import { P } from '../../src/core/params';
import { migrate } from '../../src/core/persist/migrate';
import { Rng } from '../../src/core/rng';
import type { BioState, Egg, Ledger } from '../../src/core/types';
import { MIXED_PLAN, ScriptedBird } from '../helpers/scriptedBird';
import type { DailyPlan } from '../helpers/scriptedBird';
import { makeFakeState } from '../helpers/fakeState';

const measured: string[] = [];
const DAY_S = 86_400;

/**
 * Runs a scripted bird and records what the body does. `gnrh` a number: the hypothalamus is cut
 * out; its GnRH cells fire at that level, raised by the progesterone of a complete follicle as the
 * circuit raises it (measured in 'the hypothalamus' below), so that the body's own timing can be
 * tested alone. `gnrh` 'pair' or 'alone': the bird's own hypothalamus runs every few minutes, as in
 * the simulation, for an adult hen that lives with a mate beside her in a cavity, or without
 * either (the senses held at that; what the body feeds back, oestradiol, progesterone, prolactin,
 * the day and the darkness, is the body's own).
 */
function layingRun(o: { days: number; gnrh: number | 'pair' | 'alone'; plan?: DailyPlan; seed?: number }) {
  const bird = new ScriptedBird({ seed: o.seed ?? 3, dtS: 10, plan: o.plan ?? MIXED_PLAN, options: { lightsOnHour: 6, lightsOffHour: 20 } });
  const r = bird.bio.repro;
  const laidAtDay: number[] = [];
  const shells: number[] = [];
  let minCa = Infinity;
  let ovulations = 0;
  let wasInOviduct = false;
  let firstMature = -1;
  const hypo = typeof o.gnrh === 'string' ? new HypoCircuit(o.seed ?? 3, null) : null;
  const pair = o.gnrh === 'pair' ? 1 : 0;
  let firstSelected = -1;
  const everyMin = Math.round(P('hypo.everyS') / 60);
  for (let min = 0; min < o.days * 24 * 60; min++) {
    if (hypo) {
      if (min % everyMin === 0) {
        const h = bird.hour();
        const out = hypo.episode({ maturity: 1, t3: r.t3, e2: e2Rise(r), p4: r.p4, prl: r.prl, stress: bird.bio.stress, dark: h >= 6 && h < 20 ? 0 : 1, mateNear: pair, cavity: pair, brood: 0 });
        r.gnrh = out.gnrh;
        r.vip = out.vip;
        r.pom = out.pom;
      }
    } else {
      r.gnrh = Math.min(1, (o.gnrh as number) + (o.gnrh as number > 0 ? r.p4 : 0));
    }
    const before = r.eggsLaid;
    const shell = r.oviduct?.shellCaG ?? 0;
    bird.run(60);
    if (r.oviduct && !wasInOviduct) ovulations++;
    wasInOviduct = r.oviduct !== null;
    if (firstSelected < 0 && r.follicles.length > 0) firstSelected = min / 1440;
    if (firstMature < 0 && r.follicles.some((f) => f.yolkG >= YOLK_FULL_G - 1e-9)) firstMature = min / 1440;
    if (r.eggsLaid > before) {
      laidAtDay.push(min / 1440);
      shells.push(shell / P('repro.shellCaG'));
    }
    minCa = Math.min(minCa, ionisedCa(r));
  }
  return { bird, laidAtDay, shells, minCa, ovulations, firstMature, firstSelected };
}

describe('the reproductive body', () => {
  const run = layingRun({ days: 30, gnrh: 0.5 });
  const quiet = layingRun({ days: 10, gnrh: 0 });

  it('a silent hypothalamus drives nothing: no follicle, no egg, oestradiol stays at the non-breeding level', () => {
    const r = quiet.bird.bio.repro;
    expect(r.follicles.length).toBe(0);
    expect(r.eggsLaid).toBe(0);
    expect(r.e2).toBeLessThan(P('repro.e2BasePgMl') + 1);
  });

  it('a driven ovary yolks follicles, ovulates the complete ones and lays: first egg about two weeks after the drive starts, then eggs at intervals of days', () => {
    const gaps = run.laidAtDay.slice(1).map((d, i) => d - (run.laidAtDay[i] as number));
    measured.push(
      `GnRH 0.5 (+ progesterone), mixed diet, 14 h day, 30 days: first complete yolk on day ${run.firstMature.toFixed(1)}, eggs on days ${run.laidAtDay.map((d) => d.toFixed(1)).join(', ')} (gaps ${gaps.map((g) => g.toFixed(1)).join(', ')} d), shell ${run.shells.map((s) => (100 * s).toFixed(0)).join('/')} % of full, lowest iCa ${run.minCa.toFixed(2)} mmol/L`,
    );
    expect(run.laidAtDay.length).toBeGreaterThanOrEqual(3);
    expect(run.laidAtDay[0]).toBeGreaterThan(8);
    expect(run.laidAtDay[0]).toBeLessThan(20);
    // Grey parrot: 2-5 days between eggs (ADW), 8 days in Bockheim's pair.
    for (const g of gaps) {
      expect(g).toBeGreaterThanOrEqual(2);
      expect(g).toBeLessThanOrEqual(8);
    }
  });

  it('every egg that enters the oviduct is laid (one at a time; nothing is lost on the way)', () => {
    const r = run.bird.bio.repro;
    expect(run.ovulations - (r.oviduct ? 1 : 0)).toBe(r.eggsLaid);
  });

  it('a laid egg weighs what a grey parrot egg weighs (about 20 g) and the body is lighter by it', () => {
    const l = run.bird.bio.ledger;
    const perEgg = (l.eggDryOutG + l.eggWaterOutMl) / run.bird.bio.repro.eggsLaid;
    expect(perEgg).toBeGreaterThan(17);
    expect(perEgg).toBeLessThan(22);
  });

  it('a seed diet gives thinner shells than a mixed diet with pellets (calcium in the food)', () => {
    const seeds = layingRun({ days: 30, gnrh: 0.5, plan: { food: [{ foodId: 'sunflower', grams: 25 }, { foodId: 'millet', grams: 20 }], waterMl: 150, refillHour: 6.5 } });
    const mean = (xs: number[]) => xs.reduce((s, x) => s + x, 0) / Math.max(1, xs.length);
    measured.push(`seed diet: shells ${seeds.shells.map((s) => (100 * s).toFixed(0)).join('/')} % of full, lowest iCa ${seeds.minCa.toFixed(2)}; mixed diet mean ${(100 * mean(run.shells)).toFixed(0)} %`);
    expect(seeds.shells.length).toBeGreaterThan(0);
    expect(mean(seeds.shells)).toBeLessThan(mean(run.shells));
  });
});

describe('the whole cycle with her own hypothalamus', () => {
  it('with a mate and a cavity she comes into lay on her own and lays at intervals of days; alone she does not (12 h equator-like day plus 2 h)', () => {
    const pair = layingRun({ days: 70, gnrh: 'pair' });
    const alone = layingRun({ days: 30, gnrh: 'alone' });
    const gaps = pair.laidAtDay.slice(1).map((d, i) => d - (pair.laidAtDay[i] as number));
    measured.push(
      `own hypothalamus, mate and cavity, 14 h day, 70 days: first follicle selected on day ${pair.firstSelected.toFixed(1)}, first complete yolk day ${pair.firstMature.toFixed(1)}, eggs on days ${pair.laidAtDay.map((d) => d.toFixed(1)).join(', ')}; no eggs under her, so no prolactin and no end to the clutch. Alone 30 days: ${alone.bird.bio.repro.follicles.length} follicles, FSH ${alone.bird.bio.repro.fsh.toFixed(2)}`,
    );
    expect(pair.laidAtDay.length).toBeGreaterThanOrEqual(3);
    for (const g of gaps) {
      expect(g).toBeGreaterThanOrEqual(2);
      expect(g).toBeLessThanOrEqual(8);
    }
    // From the first selected follicle to the first egg: the yolk time and the oviduct, as above.
    expect((pair.laidAtDay[0] as number) - pair.firstSelected).toBeLessThan(20);
    expect(alone.bird.bio.repro.follicles.length).toBe(0);
    expect(alone.bird.bio.repro.eggsLaid).toBe(0);
  }, 120_000);
});

describe('conservation while laying', () => {
  function bodyEnergy(bio: BioState): number {
    const leanDry = 1 - P('body.leanWaterFrac');
    return bio.reserve + P('energy.fatKJPerG') * bio.fat + P('energy.mePerGProteinKJ') * leanDry * bio.lean + reproEnergy(bio.repro);
  }
  function water(bio: BioState): number {
    return bio.water + reproWater(bio.repro) + bio.crop.w + bio.gastric.w + bio.intestine.w + bio.cloaca.wFaecal + bio.cloaca.urine;
  }

  it('mass, water and energy close every hour through 20 days of a driven ovary (eggs leave through their ledger)', () => {
    const bird = new ScriptedBird({ seed: 5, dtS: 10, plan: MIXED_PLAN, options: { lightsOnHour: 6, lightsOffHour: 20 } });
    const bio = bird.bio;
    const b = { mass: bodyMass(bio), water: water(bio), energy: bodyEnergy(bio), ledger: { ...bio.ledger } };
    let worst = { mass: 0, water: 0, energy: 0 };
    for (let h = 0; h < 20 * 24; h++) {
      for (let m = 0; m < 60; m++) {
        // GnRH high, and higher still under progesterone (what the circuit does; measured below).
        bio.repro.gnrh = Math.min(1, 0.5 + bio.repro.p4);
        bird.run(60);
      }
      const l = bio.ledger;
      const d = (k: keyof Ledger) => l[k] - b.ledger[k];
      const massIn = d('foodInG') + d('drinkInMl');
      const massOut = d('faecalDryOutG') + d('voidedWaterMl') + d('uratesOutG') + d('solutesOutG') + d('evapOutMl') + d('respiratoryMassOutG') + d('eggDryOutG') + d('eggWaterOutMl');
      const resMass = bodyMass(bio) - b.mass - (massIn - massOut);
      const resWater = water(bio) - b.water - (d('drinkInMl') + d('foodWaterInMl') + d('metabolicWaterMl') - d('evapOutMl') - d('voidedWaterMl') - d('eggWaterOutMl'));
      const resEnergy =
        d('energyAbsorbedKJ') - d('energySpentKJ') - d('conversionHeatKJ') - d('eggEnergyOutKJ') -
        P('energy.mePerGProteinKJ') * (d('skeletonCaDrawnG') - d('skeletonCaRestoredG')) - (bodyEnergy(bio) - b.energy);
      worst = { mass: Math.max(worst.mass, Math.abs(resMass)), water: Math.max(worst.water, Math.abs(resWater)), energy: Math.max(worst.energy, Math.abs(resEnergy)) };
    }
    expect(bio.repro.eggsLaid).toBeGreaterThan(0);
    measured.push(`laying conservation, 20 days, ${bio.repro.eggsLaid} eggs: worst residual mass ${worst.mass.toExponential(1)} g, water ${worst.water.toExponential(1)} mL, energy ${worst.energy.toExponential(1)} kJ`);
    expect(worst.mass).toBeLessThan(1e-6);
    expect(worst.water).toBeLessThan(1e-6);
    expect(worst.energy).toBeLessThan(1e-6);
  });
});

describe('egg binding', () => {
  it('a finished egg in a bird with severe low calcium does not come out in time: egg binding, health falls', () => {
    const bio = createBioState({ hatchSimMs: 0, rng: new Rng(1), seed: 1 });
    const r = bio.repro;
    r.oviduct = { stage: 'ready', hours: 0, yolkG: 4.6, albumenG: 0, shellCaG: 0.7, fertile: false, layProgress: 0, heldH: 0 };
    r.caBufferG = 0.05 * P('repro.caBufferG');
    r.medullaryCaG = 0;
    // Hold the calcium low: no food, the skeleton gives little.
    const ageMs = 6 * 365.25 * 86_400_000;
    const env = { simTimeMs: ageMs, options: { offlinePolicy: 'maintenance' as const, birdLengthDip: 140, lightsOnHour: 7, lightsOffHour: 20, tzOffsetMin: 0, circadianOffsetMs: 0 }, rng: new Rng(2), hygiene: 1 };
    bio.hatchSimMs = 0;
    let t = ageMs;
    for (let i = 0; i < 8 * 60; i++) {
      t += 60_000;
      r.caBufferG = Math.min(r.caBufferG, 0.05 * P('repro.caBufferG'));
      stepSlow(bio, 60, { ...env, simTimeMs: t });
    }
    expect(eggBound(r)).toBe(true);
    expect(bio.healthParts.reproduction).toBeLessThan(0.1);
  });
});


describe('laid eggs and their embryos', () => {
  const egg = (o: Partial<Egg>): Egg => ({ id: 1, room: 'main', x: 100, y: 500, surfaceId: 'ground', laidSimMs: 0, massG: 20, fertile: true, shellFrac: 1, embryoDays: 0, coldH: 0, dead: false, broken: false, ...o });
  const body = { room: 'main', x: 110, surfaceId: 'ground', mode: 'perched' as const, settled: true, lengthDip: 200 };

  it('only a settled body over the egg on the same surface touches it', () => {
    const e = egg({});
    expect(broodContact(body, [e])).toBe(1);
    expect(broodContact({ ...body, settled: false }, [e])).toBe(0);
    expect(broodContact({ ...body, surfaceId: 'perch' }, [e])).toBe(0);
    expect(broodContact({ ...body, x: 400 }, [e])).toBe(0);
    expect(eggsUnder(body, [egg({ broken: true })]).length).toBe(0);
  });

  it('a fertile egg warmed day and night hatches after the incubation time; one left cold after it started dies', () => {
    const warm = egg({ id: 1 });
    const cold = egg({ id: 2 });
    let hatchedDay = -1;
    for (let h = 0; h < 32 * 24; h++) {
      const warmed = new Set([1]);
      if (h < 3 * 24) warmed.add(2);
      const out = stepEggs([warm, cold], 3600, warmed, h * 3_600_000);
      if (hatchedDay < 0 && out.some((e) => e.id === 1)) hatchedDay = h / 24;
    }
    expect(hatchedDay).toBeGreaterThan(P('repro.incubationDays') - 0.1);
    expect(hatchedDay).toBeLessThan(P('repro.incubationDays') + 0.1);
    expect(cold.dead).toBe(true);
    expect(cold.embryoDays).toBeCloseTo(3, 5);
  });

  it('an egg that is never warmed keeps for days, then dies', () => {
    const e = egg({});
    for (let h = 0; h < 10 * 24; h++) stepEggs([e], 3600, new Set(), (h + 1) * 3_600_000);
    expect(e.dead).toBe(true);
    expect(e.embryoDays).toBe(0);
  });
});

describe('the hypothalamus', () => {
  const base: HypoInput = { maturity: 1, t3: 0, e2: 0, p4: 0, prl: 0, stress: 0.15, dark: 0, mateNear: 0, cavity: 0, brood: 0 };
  const mean = (h: HypoCircuit, x: Partial<HypoInput>, k: 'gnrh' | 'vip' | 'pom') => {
    let s = 0;
    for (let i = 0; i < 12; i++) s += h.episode({ ...base, ...x })[k];
    return s / 12;
  };
  const brains = [1, 2, 3, 4, 5].map((seed) => new HypoCircuit(seed, null));

  it('in every brain: silent in a juvenile, a long day alone stays below what recruits follicles, a mate and a cavity raise it (also at the 12 h day of the equator, more than a long day alone), oestradiol raises it further', () => {
    const fshSelect = P('repro.selectFshAt');
    const rows: string[] = [];
    for (const h of brains) {
      const juvenile = mean(h, { maturity: 0, t3: 1, mateNear: 1, cavity: 1 }, 'gnrh');
      const short = mean(h, {}, 'gnrh');
      const long = mean(h, { t3: 1 }, 'gnrh');
      const pair = mean(h, { t3: 1, mateNear: 1, cavity: 1 }, 'gnrh');
      const equator = mean(h, { t3: 0, mateNear: 1, cavity: 1 }, 'gnrh');
      const primed = mean(h, { t3: 1, mateNear: 1, cavity: 1, e2: 1 }, 'gnrh');
      rows.push([juvenile, short, long, equator, pair, primed].map((x) => x.toFixed(2)).join('/'));
      expect(juvenile).toBe(0);
      expect(short).toBeLessThan(0.05);
      expect(long).toBeLessThan(fshSelect);
      expect(pair).toBeGreaterThan(fshSelect);
      expect(equator).toBeGreaterThan(long);
      expect(primed).toBeGreaterThan(pair);
    }
    measured.push(`GnRH juvenile/short day/long day/12 h day+mate+cavity/long day+mate+cavity/same+E2, five brains: ${rows.join('; ')}`);
  });

  it('progesterone from a complete follicle drives GnRH past the LH surge level, also at night', () => {
    for (const h of brains) {
      expect(mean(h, { t3: 1, e2: 1, p4: 1, dark: 1 }, 'gnrh')).toBeGreaterThan(P('repro.surgeLh'));
    }
  });

  it('eggs under the brood patch drive VIP (prolactin); prolactin holds GnRH back below follicle recruitment', () => {
    for (const h of brains) {
      expect(mean(h, { t3: 1, brood: 1 }, 'vip')).toBeGreaterThan(0.4);
      expect(mean(h, { t3: 1, mateNear: 1, cavity: 1, e2: 1, prl: 1 }, 'gnrh')).toBeLessThan(P('repro.selectFshAt'));
    }
  });

  it('darkness and stress hold GnRH back (GnIH)', () => {
    for (const h of brains) {
      const day = mean(h, { t3: 1, mateNear: 1, cavity: 1, e2: 1 }, 'gnrh');
      expect(mean(h, { t3: 1, mateNear: 1, cavity: 1, e2: 1, dark: 1 }, 'gnrh')).toBeLessThan(day);
      expect(mean(h, { t3: 1, mateNear: 1, cavity: 1, e2: 1, stress: 1 }, 'gnrh')).toBeLessThan(day);
    }
  });

  it('is cheap enough to run every few minutes', () => {
    const h = new HypoCircuit(9, null);
    for (let i = 0; i < 20; i++) h.episode({ ...base, t3: 1 });
    // The fastest of five batches: the cost of the circuit, not of whatever else the machine runs
    // at the same time (the whole suite runs in parallel workers).
    let ms = Infinity;
    for (let batch = 0; batch < 5; batch++) {
      const t0 = performance.now();
      for (let i = 0; i < 40; i++) h.episode({ ...base, t3: 1, mateNear: 1 });
      ms = Math.min(ms, (performance.now() - t0) / 40);
    }
    const perDay = (ms * DAY_S) / P('hypo.everyS') / 1000;
    measured.push(`hypothalamus: ${ms.toFixed(3)} ms per episode, ${perDay.toFixed(3)} s of CPU per simulated day`);
    expect(perDay).toBeLessThan(0.5);
  });
});

describe('age and the save file', () => {
  it('a bird of one year is far from puberty whatever its seed; the age of puberty is its own and fixed by its seed', () => {
    const minD = P('repro.pubertyMinYears') * 365.25;
    const maxD = P('repro.pubertyMaxYears') * 365.25;
    for (let seed = 0; seed < 200; seed++) {
      const r = createReproState(seed);
      expect(r.pubertyDays).toBeGreaterThanOrEqual(minD);
      expect(r.pubertyDays).toBeLessThanOrEqual(maxD);
      expect(r.pubertyDays).toBe(pubertyDaysFor(seed));
      expect(maturity(r, 365)).toBeLessThan(1e-3);
    }
  });

  it('schema 9 -> 10: a bird saved before gets a resting reproductive body with the puberty of its seed, empty egg entries and no eggs', () => {
    const state = makeFakeState({ seed: 42 }) as unknown as Record<string, any>;
    const v9 = JSON.parse(JSON.stringify(state));
    delete v9.bio.repro;
    for (const g of ['crop', 'gastric', 'intestine']) delete v9.bio[g].ca;
    for (const k of ['eggDryOutG', 'eggWaterOutMl', 'eggEnergyOutKJ', 'skeletonCaDrawnG', 'skeletonCaRestoredG']) delete v9.bio.ledger[k];
    delete v9.bio.healthParts.reproduction;
    delete v9.world.eggs;
    delete v9.world.nextEggId;
    delete v9.behaviour.hypo;
    const env = migrate({ app: 'papagan', schemaVersion: 9, savedAtRealMs: 1, checksum: '', state: v9 });
    const s = env.state as unknown as Record<string, any>;
    expect(s.bio.repro).toEqual(createReproState(v9.identity.seed));
    expect(s.bio.crop.ca).toBe(0);
    expect(s.bio.ledger.eggDryOutG).toBe(0);
    expect(s.bio.ledger.skeletonCaRestoredG).toBe(0);
    expect(s.bio.healthParts.reproduction).toBe(1);
    expect(s.world.eggs).toEqual([]);
    expect(s.world.nextEggId).toBe(1);
    expect(s.behaviour.hypo).toBeNull();
  });
});

afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));
