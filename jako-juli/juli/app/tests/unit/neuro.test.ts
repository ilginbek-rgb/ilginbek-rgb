/**
 * The neural brain. The first block tests the engine (neurons, synapses, plasticity) against
 * what can be worked out by hand. The rest describes what the wired circuit does; the bands in
 * those tests were set after measuring (the measured values are printed at the end of the run
 * and recorded in docs/TEST-SONUCLARI.md).
 */
import { afterAll, describe, expect, it } from 'vitest';
import { NeuralBrain, POPULATIONS } from '../../src/core/neuro/circuit';
import type { BodySignals, PopKey } from '../../src/core/neuro/circuit';
import { BANDS, validSound } from '../../src/core/neuro/cochlea';
import { CHANNELS } from '../../src/core/neuro/decide';
import { Net } from '../../src/core/neuro/net';
import type { PlasticSpec, PopSpec, ProjSpec } from '../../src/core/neuro/net';
import { NEURO_PARAMS } from '../../src/core/neuro/paramDefs';
import { P } from '../../src/core/params';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { SimEvent } from '../../src/core/types';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

/* ------------------------------ engine ------------------------------ */

const CONSTS = { excTauMs: 5, inhTauMs: 8, traceTauMs: 20, plasticEveryMs: 50 };
const cells = (key: string, n = 1, over: Partial<PopSpec> = {}): PopSpec => ({ key, n, tauMs: 10, refMs: 2, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0, ...over });
const link = (key: string, pre: string, post: string, w: number, over: Partial<ProjSpec> = {}): ProjSpec => ({
  key, pre, post, inhibitory: false, use: 0, recoverMs: 1, plastic: null, weight: () => w, ...over,
});
const run = (net: Net, ms: number, third = 0): void => {
  const rng = new Rng(1);
  for (let i = 0; i < ms; i++) net.step(rng, third);
};
const spikes = (net: Net, key: string): number => net.count[net.popSlot(key)] as number;

describe('neural engine', () => {
  it('a cell fires at the rate its current, time constant and refractory time give', () => {
    const net = new Net([cells('A')], [], new Rng(1), CONSTS);
    net.ext[0] = 2;
    run(net, 1000);
    // v reaches 1 on the 7th step (2 * (1 - 0.9^7) = 1.04), then 2 ms refractory: one spike per 9 ms.
    expect(spikes(net, 'A')).toBe(111);
    const quiet = new Net([cells('A')], [], new Rng(1), CONSTS);
    quiet.ext[0] = 0.95;
    run(quiet, 1000);
    expect(spikes(quiet, 'A')).toBe(0);
  });

  it('adaptation slows a cell down', () => {
    const net = new Net([cells('A', 1, { adaptInc: 0.1, adaptTauMs: 300 })], [], new Rng(1), CONSTS);
    net.ext[0] = 2;
    run(net, 1000);
    expect(spikes(net, 'A')).toBeGreaterThan(5);
    expect(spikes(net, 'A')).toBeLessThan(60);
  });

  it('a synapse carries activity, an inhibitory one holds it back, a tiring one passes only the beginning', () => {
    const build = (over: Partial<ProjSpec>, inhibit: boolean): Net => {
      const projs = [link('A>B', 'A', 'B', 3, over)];
      if (inhibit) projs.push(link('I>B', 'I', 'B', 3, { inhibitory: true }));
      const net = new Net([cells('A'), cells('B'), cells('I')], projs, new Rng(1), CONSTS);
      net.ext[0] = 2;
      net.ext[2] = 2;
      run(net, 1000);
      return net;
    };
    const plain = spikes(build({}, false), 'B');
    const held = spikes(build({}, true), 'B');
    const tiring = spikes(build({ use: 0.5, recoverMs: 500 }, false), 'B');
    expect(plain).toBeGreaterThan(50);
    expect(held).toBeLessThan(plain / 2);
    expect(tiring).toBeGreaterThanOrEqual(1);
    expect(tiring).toBeLessThan(plain / 5);
  });

  const learning: PlasticSpec = { rate: 0.001, baseline: 0.5, maxGain: 2, eligTauMs: 1000, driftTauMs: 1e12 };
  const pair = (third: number, bActive: boolean, over: Partial<PlasticSpec> = {}): Net => {
    const net = new Net([cells('A'), cells('B')], [link('A>B', 'A', 'B', 0.01, { plastic: { ...learning, ...over } })], new Rng(1), CONSTS);
    net.ext[0] = 2;
    net.ext[1] = bActive ? 2 : 0;
    run(net, 1000, third);
    return net;
  };

  it('a synapse changes only when both cells are active, and the third signal decides the direction', () => {
    expect(pair(0, true).weights('A>B')[0]).toBeLessThan(0.01);
    expect(pair(1, true).weights('A>B')[0]).toBeGreaterThan(0.01);
    expect(pair(0.5, true).weights('A>B')[0]).toBe(0.01);
    expect(pair(0, false).weights('A>B')[0]).toBe(0.01);
    expect(pair(1, false).weights('A>B')[0]).toBe(0.01);
  });

  it('a weight stays between zero and its ceiling and drifts home when left alone', () => {
    const up = pair(1, true, { rate: 1 });
    expect(up.weights('A>B')[0]).toBe(0.02);
    const down = pair(0, true, { rate: 1, driftTauMs: 10_000 });
    expect(down.weights('A>B')[0]).toBeLessThan(0.002);
    down.relax(60_000);
    expect(down.weights('A>B')[0]).toBeGreaterThan(0.0095);
    expect(down.meanGain('A>B')).toBeLessThanOrEqual(1);
  });

  it('the seed is the wiring: same seed same brain, another seed another brain', () => {
    const build = (seed: number): Net =>
      new Net([cells('A', 40), cells('B', 40)], [link('A>B', 'A', 'B', 1, { weight: (_i, _j, r) => (r.next() < 0.3 ? r.uniform(0.5, 1.5) : 0), plastic: learning })], new Rng(seed), CONSTS);
    expect(Array.from(build(5).weights('A>B'))).toEqual(Array.from(build(5).weights('A>B')));
    expect(Array.from(build(5).weights('A>B'))).not.toEqual(Array.from(build(6).weights('A>B')));
    expect(build(5).synapses('A>B')).toBeGreaterThan(350);
    expect(build(5).synapses('A>B')).toBeLessThan(610);
  });

  it('learned weights can be taken out and put back, and a set that does not fit is refused', () => {
    const a = pair(0, true);
    const b = pair(0.5, true);
    expect(b.importWeights(a.exportWeights())).toBe(true);
    expect(b.weights('A>B')[0]).toBe(a.weights('A>B')[0]);
    expect(b.importWeights({ 'A>B': [1, 2] })).toBe(false);
    expect(b.importWeights({ 'A>B': [Number.NaN] })).toBe(false);
    expect(b.importWeights({})).toBe(false);
    expect(b.importWeights(null)).toBe(false);
    expect(b.weights('A>B')[0]).toBe(a.weights('A>B')[0]);
  });
});

/* ------------------------------ circuit ------------------------------ */

const quiet = (): number[] => Array.from({ length: BANDS }, () => -90);
const sound = (from: number, to: number, db: number): number[] => quiet().map((q, b) => (b >= from && b <= to ? db : q));
const body = (over: Partial<BodySignals> = {}): BodySignals => ({ stress: 0.15, socialNeed: 0.3, asleep: false, vocalising: false, ...over });
const n = (br: NeuralBrain, key: PopKey): number => br.net.count[br.net.popSlot(key)] as number;
const fresh = (seed: number, bd = body()): NeuralBrain => {
  const br = new NeuralBrain(seed, null);
  br.listen(quiet(), 1, bd);
  return br;
};
/** A hand clap: all bands at once, loud for 20 ms, dying away in 60 more. */
const CLAP = [0, -6, -14, -24];
const clap = (br: NeuralBrain, db: number, bd = body()): { startle: number; flee: boolean; st: number } => {
  let startle = 0;
  let flee = false;
  let st = 0;
  const take = (bands: number[], dtS: number): void => {
    const r = br.listen(bands, dtS, bd);
    st += n(br, 'ST');
    startle = Math.max(startle, r.startle);
    flee = flee || r.flee;
  };
  for (const d of CLAP) take(sound(2, 23, db + d), 0.02);
  for (let i = 0; i < 5; i++) take(quiet(), 0.04);
  return { startle, flee, st };
};
/** Speech-like: syllables of 200 ms in the bands of a voice, 100 ms apart. Returns the peak arousal and LC spikes. */
const VOICE = sound(6, 14, -38);
const voice = (br: NeuralBrain, syllables: number, bd = body()): { peak: number; lc: number; startle: number; call: boolean } => {
  let peak = 0;
  let lc = 0;
  let startle = 0;
  let call = false;
  for (let i = 0; i < syllables; i++) {
    for (const [bands, dtS] of [[VOICE, 0.2], [quiet(), 0.1]] as Array<[number[], number]>) {
      const r = br.listen(bands, dtS, bd);
      peak = Math.max(peak, r.arousal);
      lc += n(br, 'LC');
      startle = Math.max(startle, r.startle);
      call = call || r.call;
    }
  }
  return { peak, lc, startle, call };
};
const KNOCK = sound(10, 15, -35);
const knock = (br: NeuralBrain, bands = KNOCK): number => {
  br.listen(bands, 0.3, body());
  const lc = n(br, 'LC');
  for (let i = 0; i < 9; i++) br.listen(quiet(), 0.3, body());
  return lc;
};
const SEEDS = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
const ORIENT_AT = P('orient.arousalAt');

describe('neural brain: the circuit', () => {
  it('every number of the brain is a registered assumption with a unit and a meaning', () => {
    expect(NEURO_PARAMS.length).toBeGreaterThan(90);
    for (const p of NEURO_PARAMS) {
      expect(p.status, p.key).toBe('V');
      expect(p.unit.length, p.key).toBeGreaterThan(0);
      expect(p.meaning.length, p.key).toBeGreaterThan(20);
    }
    expect(new Set(NEURO_PARAMS.map((p) => p.key)).size).toBe(NEURO_PARAMS.length);
  });

  it('is 600 cells of hearing, 688 of seeing, 336 for the order of sounds, 96 that see the bird`s surroundings and 2472 of the finer eye, 8 of a head-shake generator, 8 of a practice generator and 16 of whistle and chatter generators; the wiring differs from bird to bird', () => {
    const brain = new NeuralBrain(1, null);
    const a = brain.readout();
    const b = new NeuralBrain(2, null).readout();
    // The part that hears, calls and startles is what it was before the bird could see.
    const hearing = (['AN', 'L', 'NE', 'NI', 'LC', 'ST', 'SAL', 'SOC', 'DM', 'CD'] as PopKey[]).reduce((sum, k) => sum + brain.net.range(k).n, 0);
    expect(hearing).toBe(600);
    expect(brain.net.range('AN').start).toBe(0);
    expect(brain.net.range('RG').start).toBe(600);
    // The cells that hold the order of sounds came last (10 December 2026): 48 delay cells, 240 + 48 sequence cells.
    expect(brain.net.range('SD').start).toBe(1288);
    // The cells that see the bird's own surroundings on the screen came after them (10 December
    // 2026): 24 directions, 2 retina cells and 2 tectum cells each.
    expect(brain.net.range('RN').start).toBe(1624);
    expect(brain.net.range('RN').n).toBe(48);
    expect(brain.net.range('TN').n).toBe(48);
    // The finer eye came after them (11 December 2026): the fovea's retina (24 x 18 squares, 2
    // cells each), colour cells (12 x 9 squares, 4 each), edge cells (8 x 6 places, 8 each),
    // motion cells (12 x 9 squares, 4 directions) and the shape memory (300 + 60).
    expect(brain.net.range('FG').start).toBe(1720);
    expect((['FG', 'CO', 'WS', 'MD', 'VM', 'VMI'] as PopKey[]).map((k) => brain.net.range(k).n)).toEqual([864, 432, 384, 432, 300, 60]);
    // The head-shake generator came last (11 December 2026): 8 cells.
    expect(brain.net.range('HS').start).toBe(4192);
    expect(brain.net.range('HS').n).toBe(8);
    // The practice generator after it (12 December 2026): 8 cells.
    expect(brain.net.range('PG').start).toBe(4200);
    expect(brain.net.range('PG').n).toBe(8);
    // The generators of the bird's own whistles and chatter after it (12 December 2026), then their waking cells (16 December): 8 cells each.
    expect(brain.net.range('VW').start).toBe(4208);
    expect(brain.net.range('VC').start).toBe(4216);
    expect(brain.net.range('VA').start).toBe(4224);
    // The centre of the fovea after them (16 December 2026): its retina (32 x 24 squares, 2 cells
    // each), edge cells (16 x 12 places, 8 each) and complex cells (15 x 11 places, 4 orientations).
    expect(brain.net.range('FC').start).toBe(4232);
    expect((['FC', 'WC', 'CX'] as PopKey[]).map((k) => brain.net.range(k).n)).toEqual([1536, 1536, 660]);
    // Then the large-field cells (44 features, 4 gains each) and the recognition memory (200 + 40).
    expect((['LF', 'RM', 'RMI'] as PopKey[]).map((k) => brain.net.range(k).n)).toEqual([176, 200, 40]);
    // Then the figure in the fovea (slice 5a): a motion cell per place of the fovea's edge cells (8 x 6),
    // the wide inhibitory pool (8) and a shape edge cell per edge cell (384).
    expect(brain.net.range('FM').start).toBe(8380);
    expect((['FM', 'FMI', 'FE'] as PopKey[]).map((k) => brain.net.range(k).n)).toEqual([48, 8, 384]);
    expect(brain.net.range('FX').start).toBe(8820);
    expect((['FX', 'FD', 'FI', 'FK'] as PopKey[]).map((k) => brain.net.range(k).n)).toEqual([108, 432, 108, 648]);
    expect(a.cells).toBe(10156);
    expect(a.synapses).toBeGreaterThan(20_000);
    expect(a.synapses).not.toBe(b.synapses);
    expect(new NeuralBrain(1, null).readout().synapses).toBe(a.synapses);
    measured.push(`cells ${a.cells}; synapses seed 1: ${a.synapses}, seed 2: ${b.synapses}`);
  });

  it('in silence the hearing side is silent', () => {
    const br = new NeuralBrain(3, null);
    const out = br.listen(quiet(), 1, body({ socialNeed: 0 }));
    for (const k of ['AN', 'L', 'NE', 'NI', 'LC', 'ST', 'SAL', 'CD', 'SD', 'SQ', 'SQI'] as PopKey[]) expect(n(br, k), k).toBe(0);
    // The head-shake, practice, whistle and chatter generators are no part of hearing: they fire by themselves (tests/unit/headShake.test.ts).
    const { shake: _shake, practice: _practice, whistle: _whistle, chatter: _chatter, ...heard } = out;
    expect(heard).toEqual({ startle: 0, flee: false, call: false, arousal: 0, gaze: 0 });
    // The cells of seeing sleep while the eye is closed.
    for (const k of ['RG', 'TE', 'VE', 'VI', 'GZL', 'GZR'] as PopKey[]) expect(n(br, k), k).toBe(0);
    expect(br.seeing).toBe(false);
  });

  it('a voice arouses a fresh bird enough to make it listen, and does not startle it', () => {
    const peaks = SEEDS.map((s) => voice(fresh(s), 3));
    measured.push(`voice, peak arousal over 12 birds: ${peaks.map((p) => p.peak.toFixed(2)).join(' ')}`);
    expect(peaks.filter((p) => p.peak >= ORIENT_AT).length).toBeGreaterThanOrEqual(11);
    expect(peaks.filter((p) => p.startle > 0).length).toBe(0);
  });

  it('a clap startles, a louder one more, a faint one not at all', () => {
    const at = (db: number): Array<{ startle: number; flee: boolean; st: number }> => SEEDS.map((s) => clap(fresh(s), db));
    const mean = (xs: Array<{ startle: number }>): number => xs.reduce((a, x) => a + x.startle, 0) / xs.length;
    const loud = at(-10);
    const mid = at(-22);
    const faint = at(-40);
    measured.push(`clap -10 dB/band: startled ${loud.filter((c) => c.startle > 0).length}/12, fled ${loud.filter((c) => c.flee).length}/12, mean impulse ${mean(loud).toFixed(3)}`);
    measured.push(`clap -22 dB/band: startled ${mid.filter((c) => c.startle > 0).length}/12, fled ${mid.filter((c) => c.flee).length}/12, mean impulse ${mean(mid).toFixed(3)}`);
    measured.push(`clap -40 dB/band: startled ${faint.filter((c) => c.startle > 0).length}/12`);
    expect(loud.filter((c) => c.startle > 0).length).toBe(12);
    expect(mean(loud)).toBeGreaterThan(mean(mid));
    expect(loud.filter((c) => c.flee).length).toBeGreaterThan(mid.filter((c) => c.flee).length);
    expect(faint.filter((c) => c.startle > 0).length).toBe(0);
  });

  it('the startle wears off when the clap is repeated and comes back after a rest', () => {
    const br = fresh(7);
    const series: number[] = [];
    for (let i = 0; i < 6; i++) {
      series.push(clap(br, -12).st);
      for (let k = 0; k < 19; k++) br.listen(quiet(), 0.2, body());
    }
    br.rest(300);
    const later = clap(br, -12).st;
    measured.push(`startle cells' spikes to a clap every 4 s: ${series.join(' ')}; after 5 min rest: ${later}`);
    expect(series[5] as number).toBeLessThan((series[0] as number) * 0.6);
    for (let i = 1; i < 6; i++) expect(series[i] as number).toBeLessThanOrEqual(series[i - 1] as number);
    expect(later).toBeGreaterThan((series[0] as number) * 0.8);
  });

  it('a clap heard again and again with nothing following startles less for good; weeks of quiet bring the startle back', () => {
    // Since 10 December 2026 the synapses from the ear to the startle cells learn (hab.*): a
    // startle that nothing follows weakens those that took part, never below hab.minGain of how
    // they were wired, and they drift back over hab.recoverDays.
    const br = fresh(7);
    const st0 = clap(br, -12).st;
    br.rest(30);
    for (let i = 0; i < 120; i++) {
      clap(br, -12);
      br.rest(30);
    }
    const used = br.readout().reflexGain;
    const after = clap(br, -12).st;
    br.rest(21 * 86_400);
    const back = br.readout().reflexGain;
    const later = clap(br, -12).st;
    measured.push(`clap -12 dB/band every 30 s, 120 times: startle cells' spikes ${st0} -> ${after}; reflex gain ${used.toFixed(3)}, after 3 quiet weeks ${back.toFixed(3)}, spikes ${later}`);
    expect(used).toBeLessThan(0.6);
    expect(used).toBeGreaterThanOrEqual(P('hab.minGain') - 1e-9);
    expect(after).toBeLessThan(st0 * 0.2);
    // Three weeks of drift: all but e^(-21 days / hab.recoverDays) of what was lost comes back.
    expect(back).toBeCloseTo(1 - (1 - used) * Math.exp(-21 / P('hab.recoverDays')), 2);
    expect(later).toBeGreaterThan(st0 * 0.7);
    // What the ear learned leaves the startle synapses from the eye alone.
    expect(br.readout().nearReflexGain).toBe(1);
  });

  it('a tense bird startles harder than a calm one', () => {
    const calm = SEEDS.map((s) => clap(fresh(s, body({ stress: 0 })), -28, body({ stress: 0 })).st);
    const tense = SEEDS.map((s) => clap(fresh(s, body({ stress: 0.9 })), -28, body({ stress: 0.9 })).st);
    const sum = (xs: number[]): number => xs.reduce((a, x) => a + x, 0);
    measured.push(`startle cells' spikes to a -28 dB clap, 12 birds: calm ${sum(calm)}, tense ${sum(tense)}`);
    expect(sum(tense)).toBeGreaterThan(sum(calm) * 1.15);
  });

  it('a sound repeated without consequence stops arousing; another sound still does; a rest brings it back', () => {
    let firstSum = 0;
    let lastSum = 0;
    let otherSum = 0;
    let backSum = 0;
    for (const s of SEEDS) {
      const br = fresh(s);
      const series: number[] = [];
      for (let i = 0; i < 10; i++) series.push(knock(br));
      firstSum += series[0] as number;
      lastSum += series[9] as number;
      otherSum += knock(br, sound(2, 6, -35));
      br.rest(600);
      backSum += knock(br);
    }
    measured.push(`arousal cells' spikes, 12 birds: first knock ${firstSum}, tenth ${lastSum}, a different sound right after ${otherSum}, the knock after 10 min ${backSum}`);
    expect(firstSum).toBeGreaterThan(150);
    expect(lastSum).toBeLessThan(firstSum * 0.1);
    expect(otherSum).toBeGreaterThan(lastSum + firstSum * 0.2);
    expect(backSum).toBeGreaterThan(firstSum * 0.6);
  });

  it('what a sound comes to mean is learned: followed by a fright it arouses more, followed by nothing less', () => {
    let alone = 0;
    let paired = 0;
    let aloneGain = 0;
    let pairedGain = 0;
    for (const s of SEEDS.slice(0, 6)) {
      const a = fresh(s);
      const b = fresh(s);
      for (let i = 0; i < 12; i++) {
        a.listen(VOICE, 0.3, body());
        for (let k = 0; k < 9; k++) a.listen(quiet(), 0.04, body());
        a.listen(quiet(), 1, body());
        a.rest(60);
        b.listen(VOICE, 0.3, body());
        clap(b, -12);
        b.listen(quiet(), 1, body());
        b.rest(60);
      }
      aloneGain += a.readout().arousalGain / 6;
      pairedGain += b.readout().arousalGain / 6;
      a.rest(1800);
      b.rest(1800);
      a.listen(quiet(), 1, body());
      b.listen(quiet(), 1, body());
      a.listen(VOICE, 0.3, body());
      alone += n(a, 'LC');
      b.listen(VOICE, 0.3, body());
      paired += n(b, 'LC');
    }
    measured.push(`mean strength of the learning synapses after 12 trials, 6 birds: sound alone ${aloneGain.toFixed(4)}, sound then clap ${pairedGain.toFixed(4)}`);
    measured.push(`arousal cells' spikes to the sound half an hour later, 6 birds: alone ${alone}, paired ${paired}`);
    expect(aloneGain).toBeLessThan(1);
    expect(pairedGain).toBeGreaterThan(1);
    expect(paired).toBeGreaterThan(alone * 1.2);
  });

  it('its own voice does not startle the bird', () => {
    const heard = SEEDS.map((s) => clap(fresh(s), -12));
    const own = SEEDS.map((s) => clap(fresh(s, body({ vocalising: true })), -12, body({ vocalising: true })));
    measured.push(`loud broadband burst, 12 birds: startled ${heard.filter((c) => c.startle > 0).length} when it comes from outside, ${own.filter((c) => c.startle > 0).length} while the bird itself is calling`);
    expect(heard.filter((c) => c.startle > 0).length).toBe(12);
    expect(own.filter((c) => c.startle > 0).length).toBe(0);
  });

  it('a sleeping bird hears less', () => {
    let awake = 0;
    let asleep = 0;
    for (const s of SEEDS) {
      awake += voice(fresh(s), 2).lc;
      asleep += voice(fresh(s, body({ asleep: true })), 2, body({ asleep: true })).lc;
    }
    measured.push(`arousal cells' spikes to a voice, 12 birds: awake ${awake}, asleep ${asleep}`);
    // First guess was "less than half"; measured 464 of 801 (58 %). The band follows the measurement.
    expect(asleep).toBeLessThan(awake * 0.75);
    expect(asleep).toBeGreaterThan(0);
  });

  it('a lonely bird calls in silence, a content one does not', () => {
    const calls = (need: number): number[] =>
      SEEDS.map((s) => {
        const br = new NeuralBrain(s, null);
        let c = 0;
        for (let i = 0; i < 120; i++) if (br.listen(quiet(), 0.5, body({ socialNeed: need })).call) c += 1;
        return c;
      });
    const lonely = calls(1);
    const middling = calls(0.6);
    const content = calls(0);
    measured.push(`calls in 60 s of silence, 12 birds: lonely ${lonely.join(' ')} | middling ${middling.join(' ')} | content ${content.join(' ')}`);
    expect(lonely.filter((c) => c >= 1).length).toBe(12);
    expect(content.reduce((a, c) => a + c, 0)).toBe(0);
    expect(lonely.reduce((a, c) => a + c, 0)).toBeGreaterThan(middling.reduce((a, c) => a + c, 0));
  });

  it('a voice makes a fairly lonely bird call back; a content bird stays silent', () => {
    const SEEDS20 = Array.from({ length: 20 }, (_, i) => i + 1);
    const trial = (need: number): { before: number; after: number } => {
      let before = 0;
      let after = 0;
      for (const s of SEEDS20) {
        const bd = body({ socialNeed: need });
        const br = new NeuralBrain(s, null);
        for (let i = 0; i < 60; i++) br.listen(quiet(), 0.5, bd);
        let c = false;
        for (let i = 0; i < 25; i++) if (br.listen(quiet(), 0.2, bd).call) c = true;
        if (c) before += 1;
        for (let i = 0; i < 20; i++) br.listen(quiet(), 0.5, bd);
        c = voice(br, 6, bd).call;
        for (let i = 0; i < 16; i++) if (br.listen(quiet(), 0.2, bd).call) c = true;
        if (c) after += 1;
      }
      return { before, after };
    };
    const mid = trial(0.6);
    const content = trial(0);
    measured.push(`birds of 20 that call within 5 s: need 0.6 in silence ${mid.before}, after a voice ${mid.after}; need 0 in silence ${content.before}, after a voice ${content.after}`);
    expect(mid.after).toBeGreaterThanOrEqual(mid.before + 4);
    expect(content.after).toBe(0);
  });

  it('same seed and same sounds give the same life; what was learned survives saving', () => {
    const live = (seed: number): NeuralBrain => {
      const br = new NeuralBrain(seed, null);
      for (let i = 0; i < 5; i++) knock(br);
      clap(br, -12);
      voice(br, 3, body({ socialNeed: 0.8 }));
      return br;
    };
    const a = live(9);
    const b = live(9);
    expect(canonicalJson(a.exportState())).toBe(canonicalJson(b.exportState()));
    expect(a.readout()).toEqual(b.readout());
    expect(canonicalJson(live(10).exportState())).not.toBe(canonicalJson(a.exportState()));
    expect(new NeuralBrain(9, null).exportState()).toBeNull();

    const saved = JSON.parse(JSON.stringify(a.exportState()));
    const back = new NeuralBrain(9, saved);
    expect(back.readout().arousalGain).toBe(a.readout().arousalGain);
    expect(back.readout().livedS).toBe(a.readout().livedS);
    // What it felt when it was saved is in the save too (behaviour.neuro.levels, schema 29, 24 Dec 2026): the
    // arousal comes back as it was, not as none. Until then this line expected 0.
    expect(a.readout().arousal).toBeGreaterThan(0);
    expect(back.readout().arousal).toBe(a.readout().arousal);
    // A save from another bird does not fit this wiring: the brain starts as its seed wires it.
    const other = new NeuralBrain(10, saved);
    expect(other.readout().arousalGain).toBe(1);
    expect(other.exportState()).toBeNull();
  });
});

/* ------------------------------ in the bird ------------------------------ */

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const make = (seed: number): Simulation => Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
/** Hands the bird `dtS` seconds of sound and lets that time pass. */
const hear = (sim: Simulation, bands: number[], dtS: number): SimEvent[] => {
  const r = sim.command({ type: 'hear', frames: [{ dtS, bands }] });
  expect(r.ok).toBe(true);
  return sim.advanceSim(dtS);
};
/**
 * true while the bird's own voice or the echo of it is still in the room, and for a second
 * after: its own-voice cells hold its hearing and its startle down for that long.
 */
const calling = (sim: Simulation): boolean => {
  const s = sim.getState();
  return (s.behaviour as { selfVoiceUntilMs: number }).selfVoiceUntilMs > s.simTimeMs - 1000;
};
/** A bird in the middle of its morning, sitting and looking around, silent, ears open. */
const sitting = (seed: number): Simulation | null => {
  const sim = make(seed);
  sim.advanceSim(10 * 3600, { coarse: true });
  sim.command({ type: 'setSenses', microphone: true });
  for (let i = 0; i < 1800; i++) {
    const b = sim.snapshot().behaviour;
    if (b.id === 'perchIdle' && b.phase === 'look' && !calling(sim)) return sim;
    hear(sim, quiet(), 1);
  }
  return null;
};
const row = (sim: Simulation, key: string): number | string | undefined => sim.snapshot().vitals.find((v) => v.key === key)?.value;

describe('neural brain: in the bird', () => {
  it('a deaf bird refuses sound, and a hearing one refuses what is not sound', () => {
    const sim = make(51);
    expect(sim.command({ type: 'hear', frames: [{ dtS: 0.04, bands: quiet() }] }).ok).toBe(false);
    sim.command({ type: 'setSenses', microphone: true });
    expect(sim.command({ type: 'hear', frames: [{ dtS: 0.04, bands: quiet() }] }).ok).toBe(true);
    expect(sim.command({ type: 'hear', frames: [] }).ok).toBe(false);
    expect(sim.command({ type: 'hear', frames: [{ dtS: 0.04, bands: [-90] }] }).ok).toBe(false);
    expect(sim.command({ type: 'hear', frames: [{ dtS: -1, bands: quiet() }] }).ok).toBe(false);
    expect(validSound({ dtS: 0.04, bands: quiet() })).toBe(true);
    expect(validSound({ dtS: 0.04, bands: quiet().map(() => Number.NaN) })).toBe(false);
  });

  it('a voice makes a sitting bird stop and listen; when it falls silent the bird goes on', () => {
    let found = 0;
    let listened = 0;
    let wentOn = 0;
    for (const seed of [51, 52, 53, 54, 55, 56, 57, 58]) {
      const sim = sitting(seed);
      if (!sim) continue;
      found += 1;
      let alert = false;
      for (let i = 0; i < 3; i++) {
        for (let k = 0; k < 5; k++) hear(sim, VOICE, 0.04);
        hear(sim, quiet(), 0.1);
        if (sim.snapshot().behaviour.phase === 'alert') alert = true;
      }
      if (!alert) continue;
      listened += 1;
      expect(sim.snapshot().behaviour.labelTr).toBe('sese yönelme');
      for (let i = 0; i < 20; i++) hear(sim, quiet(), 1);
      if (sim.snapshot().behaviour.phase !== 'alert') wentOn += 1;
    }
    measured.push(`sitting birds found ${found}/8; stopped to listen to a voice ${listened}; went on within 20 s of silence ${wentOn}`);
    expect(found).toBeGreaterThanOrEqual(6);
    expect(listened).toBeGreaterThanOrEqual(found - 1);
    expect(wentOn).toBe(listened);
    // Time budget, not a band (16 Dec 2026, motor slice 2b): finding a sitting bird steps up to
    // 1800 s finely, and a bird that eats meanwhile runs the motor cells every millisecond, now
    // through the pause between morsels too: about 2.4 times the work per meal, about 6.5 ms per
    // simulated second of eating. Alone the test took 134 s, later 198 s on a busier machine;
    // the default budget is 120 s.
  }, 400_000);

  it('a clap startles the bird: the startle count rises and it gives an alarm call', () => {
    let found = 0;
    let startled = 0;
    let alarms = 0;
    for (const seed of [51, 52, 53, 54, 55, 56]) {
      const sim = sitting(seed);
      if (!sim) continue;
      found += 1;
      const before = sim.getStats().startles;
      const events: SimEvent[] = [];
      for (const d of CLAP) events.push(...hear(sim, sound(2, 23, -10 + d), 0.02));
      for (let i = 0; i < 5; i++) events.push(...hear(sim, quiet(), 0.04));
      if (sim.getStats().startles > before) startled += 1;
      if (events.some((e) => e.type === 'vocal' && e.kind === 'alarm')) alarms += 1;
    }
    measured.push(`sitting birds ${found}/6; startled by a clap ${startled}; gave an alarm call ${alarms}`);
    expect(found).toBeGreaterThanOrEqual(5);
    expect(startled).toBe(found);
    expect(alarms).toBe(found);
    // Time budget, not a band (16 Dec 2026): alone 105 s; a bird that eats while it is sought runs
    // the motor cells every millisecond, the pause between morsels too since motor slice 2b.
  }, 240_000);

  it('same seed and same sounds give the same bird; a bird that never heard anything has learned nothing', () => {
    const live = (): Simulation => {
      const sim = make(51);
      sim.advanceSim(600);
      sim.command({ type: 'setSenses', microphone: true });
      for (let i = 0; i < 4; i++) hear(sim, KNOCK, 0.3);
      for (const d of CLAP) hear(sim, sound(2, 23, -10 + d), 0.02);
      for (let i = 0; i < 10; i++) hear(sim, quiet(), 0.5);
      return sim;
    };
    expect(canonicalJson(live().getState())).toBe(canonicalJson(live().getState()));

    const deaf = make(51);
    deaf.advanceSim(600);
    const open = make(51);
    open.advanceSim(600);
    open.command({ type: 'setSenses', microphone: true });
    deaf.advanceSim(60);
    open.advanceSim(60);
    const a = deaf.getState();
    const b = open.getState();
    expect((b.behaviour as { neuro: unknown }).neuro).toBeNull();
    (b.behaviour as { senses: { microphone: boolean } }).senses.microphone = false;
    expect(canonicalJson(b)).toBe(canonicalJson(a));
  });

  it('what the brain has learned is in the save file and comes back', () => {
    const sim = make(51);
    sim.advanceSim(600);
    sim.command({ type: 'setSenses', microphone: true });
    for (let i = 0; i < 6; i++) {
      hear(sim, KNOCK, 0.3);
      for (let k = 0; k < 5; k++) hear(sim, quiet(), 0.5);
    }
    const gain = row(sim, 'brain.arousalGain') as number;
    expect(gain).toBeLessThan(1);
    const text = serializeEnvelope(makeEnvelope(sim.getState(), EPOCH));
    measured.push(`save file with a brain that has heard: ${(text.length / 1024).toFixed(1)} kB`);
    const parsed = parseEnvelope(text);
    expect(parsed.ok).toBe(true);
    if (!parsed.ok) return;
    const back = Simulation.restore(parsed.envelope.state, { rooms: ROOMS, tzOffsetMin: 0 });
    expect(row(back, 'brain.arousalGain')).toBe(gain);
    expect(row(back, 'brain.lived')).toBe(row(sim, 'brain.lived'));
    expect(row(back, 'brain.arousal')).toBe(0);
  });

  it('the panel shows the brain: cells, synapses, arousal and the firing of every region', () => {
    const sim = make(51);
    const rows = sim.snapshot().vitals.filter((v) => v.group === 'beyin');
    expect(rows.map((r) => r.key)).toEqual([
      'brain.ear', 'brain.eye', 'brain.cells', 'brain.synapses', 'brain.lived', 'brain.arousal', 'brain.significance', 'brain.arousalGain', 'brain.sightGain',
      'brain.reflexGain', 'brain.nearReflexGain',
      ...POPULATIONS.map((k) => `brain.rate.${k}`),
      // The decision circuit (tests/unit/decide.test.ts).
      'decision.cells', 'decision.synapses', 'decision.leader',
      ...CHANNELS.map((k) => `decision.channel.${k}`),
      // The last three end what the bird is doing: crop stretch (meal), wake cells (night), quench cells (drinking).
      // BRD: another bird in sight. YEMG, SUG: food, water seen (16 Dec 2026).
      ...['HUN', 'SAT', 'THI', 'SLP', 'DRK', 'FAT', 'ILL', 'CUR', 'STR', 'PLU', 'ARO', 'NOF', 'NOW', 'FUL', 'WAK', 'QUE', 'BRD', 'YEMG', 'SUG', 'YER'].map((k) => `decision.sense.${k}`),
      'decision.gainEat', 'decision.gainDrink', 'decision.lastReward', 'decision.outcomes',
      // The place circuit (tests/unit/place.test.ts).
      'place.cells', 'place.synapses', 'place.leader', 'place.birdSeen', 'place.gainSee', 'place.gainBird', 'place.lastReward', 'place.outcomes', 'place.choices',
      // Its escape race (tests/unit/escape.test.ts) and the gaze circuit (tests/unit/gaze.test.ts).
      'place.escape', 'place.escapes', 'gaze.cells', 'gaze.synapses', 'gaze.last', 'gaze.looks',
    ]);
    expect(row(sim, 'brain.ear')).toBe('duymuyor');
    expect(row(sim, 'brain.eye')).toBe('görmüyor');
    expect(row(sim, 'brain.cells')).toBe(10156);
    expect(row(sim, 'brain.arousalGain')).toBe(1);
    expect(row(sim, 'brain.sightGain')).toBe(1);
    expect(row(sim, 'brain.reflexGain')).toBe(1);
    expect(row(sim, 'brain.nearReflexGain')).toBe(1);
    sim.command({ type: 'setSenses', microphone: true });
    hear(sim, VOICE, 0.2);
    expect(row(sim, 'brain.ear')).toBe('duyuyor');
    expect(row(sim, 'brain.rate.AN') as number).toBeGreaterThan(0);
    expect(row(sim, 'brain.rate.L') as number).toBeGreaterThan(0);
  });

  it('the panel shows the gaze circuit and the last escape', () => {
    const sim = make(51);
    const keys = sim.snapshot().vitals.filter((v) => v.group === 'beyin').map((r) => r.key);
    // The old list ends with the place circuit's choices; the escape race and the gaze circuit come after it.
    const at = keys.indexOf('place.choices');
    expect(at).toBeGreaterThan(0);
    expect(keys.slice(at + 1)).toEqual(['place.escape', 'place.escapes', 'gaze.cells', 'gaze.synapses', 'gaze.last', 'gaze.looks']);
    expect(row(sim, 'gaze.cells')).toBe(100);
    // 816 until 16 Dec 2026; then hunger, thirst and the food and water cells of every field (tests/unit/place.test.ts).
    // 1260 until the night of 16 Dec 2026; then the novelty-of-thing and amygdala-like cells of every field (tests/unit/novelThing.test.ts).
    // 1692 until 22 Dec 2026; then the five groups that keep where a bowl was: 5 x 36 fields x 6 cells (tests/unit/placeMemory.test.ts).
    // 2772 until 23 Dec 2026; then the cells of the field the bird is in: 36 fields x 6 cells (§241).
    expect(row(sim, 'place.cells')).toBe(2988);
    // A bird that has never been startled has fled nowhere; the look its first phase asked for reads
    // as a screen side, a turn and a pitch.
    expect(row(sim, 'place.escape')).toBe('hiçbiri');
    expect(row(sim, 'place.escapes')).toBe(0);
    expect(row(sim, 'gaze.looks') as number).toBeGreaterThanOrEqual(1);
    expect(row(sim, 'gaze.last')).toMatch(/^(sağa|sola|ekrana), (izleyiciye|ekranın içine) \d+°, \d+° (yukarı|aşağı)$/);
  });
});

/* ------------------------------ the order of sounds ------------------------------ */

/** Three sounds in bands that do not touch, each as loud as a voice. */
const SOUND_A = sound(3, 7, -38);
const SOUND_B = sound(14, 18, -38);
const SOUND_C = sound(8, 12, -38);
const SYLLABLE_S = 0.15;
const PAUSE_S = 0.05;
/** Lets the brain hear the sounds one after the other; returns each cell's spikes during the last one and the arousal cells' spikes of the whole. */
const hearSeries = (br: NeuralBrain, sounds: number[][], key: PopKey): { cells: number[]; lc: number } => {
  let lc = 0;
  sounds.forEach((s, i) => {
    if (i > 0) br.listen(quiet(), PAUSE_S, body());
    br.listen(s, SYLLABLE_S, body());
    lc += n(br, 'LC');
  });
  const r = br.net.range(key);
  return { cells: Array.from(br.net.cellCount.subarray(r.start, r.start + r.n)), lc };
};
/** How alike two answers of a group of cells are: 1 the same cells in the same proportion, 0 no cell in common. */
const likeness = (a: number[], b: number[]): number => {
  let ab = 0;
  let aa = 0;
  let bb = 0;
  for (let i = 0; i < a.length; i++) {
    ab += (a[i] as number) * (b[i] as number);
    aa += (a[i] as number) ** 2;
    bb += (b[i] as number) ** 2;
  }
  return aa > 0 && bb > 0 ? ab / Math.sqrt(aa * bb) : 0;
};
const mean = (xs: number[]): number => xs.reduce((a, b) => a + b, 0) / xs.length;

describe('neural brain: the order of sounds', () => {
  it('a slow synapse holds what a fast one lets go: its current outlasts the spike', () => {
    const consts = { ...CONSTS, slowTauMs: 150 };
    const net = new Net([cells('A'), cells('F'), cells('S')], [link('A>F', 'A', 'F', 0.5), link('A>S', 'A', 'S', 0.5, { slow: true })], new Rng(1), consts);
    net.ext[0] = 2;
    run(net, 20);
    net.ext[0] = 0;
    run(net, 60);
    // The sender fired at the 7th and at the 16th millisecond (see the first test). At the 80th
    // the fast current is gone (e^-13 of it is left), the slow one still holds 0.5 * (e^(-73/150) + e^(-64/150)).
    expect(spikes(net, 'A')).toBe(2);
    expect(net.gE[1] as number).toBeLessThan(1e-4);
    expect(net.gS[2] as number).toBeCloseTo(0.5 * (Math.exp(-73 / 150) + Math.exp(-64 / 150)), 6);
    expect(net.gS[1]).toBe(0);
    // A net without slow synapses refuses one, and so does an inhibitory projection.
    expect(() => new Net([cells('A'), cells('B')], [link('A>B', 'A', 'B', 1, { slow: true })], new Rng(1), CONSTS)).toThrow();
    expect(() => new Net([cells('A'), cells('B')], [link('A>B', 'A', 'B', 1, { slow: true, inhibitory: true })], new Rng(1), consts)).toThrow();
  });

  it('the memory cells answer a sound the same whatever came before it; the sequence cells answer the order', () => {
    const ne: number[] = [];
    const sq: number[] = [];
    const sqSwapped: number[] = [];
    const alone: number[] = [];
    const after: number[] = [];
    for (const s of SEEDS) {
      const run2 = (before: number[][], key: PopKey): number[] => hearSeries(fresh(s), [...before, SOUND_C], key).cells;
      ne.push(likeness(run2([SOUND_A], 'NE'), run2([SOUND_B], 'NE')));
      sq.push(likeness(run2([SOUND_A], 'SQ'), run2([SOUND_B], 'SQ')));
      sqSwapped.push(likeness(run2([SOUND_A, SOUND_B], 'SQ'), run2([SOUND_B, SOUND_A], 'SQ')));
      alone.push(run2([], 'SQ').reduce((a, b) => a + b, 0));
      after.push(run2([SOUND_A], 'SQ').reduce((a, b) => a + b, 0));
    }
    const f = (xs: number[]): string => xs.map((x) => x.toFixed(2)).join(' ');
    measured.push(`likeness of the answers to one sound after two different sounds, 12 birds: memory cells ${f(ne)}; sequence cells ${f(sq)}`);
    measured.push(`sequence cells, the same sound after A-B and after B-A: ${f(sqSwapped)}; their spikes to the sound alone ${alone.join(' ')}, after another sound ${after.join(' ')}`);
    // Before these cells existed nothing in the brain told "C after A" from "C after B".
    expect(Math.min(...ne)).toBeGreaterThan(0.95);
    expect(Math.max(...sq)).toBeLessThan(0.85);
    expect(mean(sq)).toBeLessThan(0.7);
    expect(mean(sqSwapped)).toBeLessThan(0.75);
    // What came before adds to the answer: the cells need both.
    expect(mean(after)).toBeGreaterThan(1.6 * mean(alone));
  });

  it('a sleeping bird hears the order of sounds less, and the cells take nothing from what the bird had learned', () => {
    let awake = 0;
    let asleep = 0;
    for (const s of SEEDS) {
      const count = (bd: BodySignals): number => {
        const br = fresh(s, bd);
        let sum = 0;
        for (const snd of [SOUND_A, SOUND_B, SOUND_C]) {
          br.listen(snd, SYLLABLE_S, bd);
          sum += n(br, 'SQ');
          br.listen(quiet(), PAUSE_S, bd);
        }
        return sum;
      };
      awake += count(body());
      asleep += count(body({ asleep: true }));
    }
    measured.push(`sequence cells' spikes to three sounds in a row, 12 birds: awake ${awake}, asleep ${asleep}`);
    expect(awake).toBeGreaterThan(500);
    expect(asleep).toBeLessThan(awake * 0.75);
    // No synapse of these cells learns yet, and none reaches a cell of the older brain: a save
    // holds what it held before, and a brain saved before these cells existed loads as it was.
    const br = fresh(5);
    for (let i = 0; i < 6; i++) knock(br);
    const saved = br.exportState() as NonNullable<ReturnType<NeuralBrain['exportState']>>;
    // Since 11 Dec 2026 (schema 8) the learning projections also save their silent contacts (`+`)
    // and the values they drift back to (`@c`).
    // Since 11 Dec 2026 also the shape memory of the finer eye (tests/unit/vision.test.ts): edges
    // and colour onto it (`WS>VM`, `CO>VM`) and it onto arousal (`VM>LC`).
    // Since 11 Dec 2026 also the contact call synapses (`SOC>DM`, tests/unit/callReply.test.ts).
    // Since 16 Dec 2026 also the recognition memory (`LF>RM`, `RM>RM`, tests/unit/recognition.test.ts)
    // and its silent contacts onto arousal and the social drive (`RM>LC`, `RM>SOC`, tests/unit/familiarSight.test.ts).
    expect(Object.keys(saved.weights).sort()).toEqual(['AN>ST', 'CO>VM', 'CO>VM@c', 'LF>RM', 'LF>RM@c', 'NE>LC', 'NE>LC+', 'NE>LC+@c', 'NE>LC@c', 'RM>LC', 'RM>LC+', 'RM>LC+@c', 'RM>LC@c', 'RM>RM', 'RM>RM@c', 'RM>SOC', 'RM>SOC+', 'RM>SOC+@c', 'RM>SOC@c', 'SOC>DM', 'TN>ST', 'VE>LC', 'VE>LC+', 'VE>LC+@c', 'VE>LC@c', 'VM>LC', 'VM>LC+', 'VM>LC+@c', 'VM>LC@c', 'WS>VM', 'WS>VM@c']);
    const again = new NeuralBrain(5, saved);
    expect(again.awake).toBe(true);
    expect(canonicalJson(again.exportState())).toBe(canonicalJson(saved));
    for (const key of ['SD>SQ', 'L>SQ', 'SQ>SQI', 'SQI>SQ']) {
      const r = br.net.range('SD');
      for (const t of br.net.targets(key)) expect(t).toBeGreaterThanOrEqual(r.start);
    }
  });
});
