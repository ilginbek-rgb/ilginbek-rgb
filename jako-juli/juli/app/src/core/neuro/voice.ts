/**
 * The bird's neural brain, vocal learning: a voice that comes to sound like what the bird hears.
 *
 * What is written here is anatomy and its learning rules; what the voice sounds like is in the
 * synapses.
 *
 *   AU   hearing cells, a few per frequency band of the ear (cochlea.ts), each driven by the
 *        level of its band above the threshold of hearing
 *   TM   memory cells of heard sounds (a template, like the auditory forebrain of songbirds and
 *        parrots). Every AU cell reaches every TM cell with a weak synapse of random weight.
 *        While the bird hears a sound that is not its own voice, a transmitter of attention
 *        (`Net.mod[MOD_HEAR]`) lets the synapses between cells that fire together grow: the
 *        memory cells come to answer more to sounds that were heard often. Unheard, they slowly
 *        drift back (and keep what they held long enough: consolidation). The transmitter is
 *        released only while something alive is in sight: movement in the room (the firing of
 *        the camera's tectum, neuro/circuit.ts) or another bird. It outlasts the sight by
 *        seconds (`voice.attn.tauS`). A sound heard with nothing alive in view (a fan, a radio
 *        in an empty room) is heard but not learned: grey parrots taught from audio tapes alone
 *        learned nothing, not even to mimic (Pepperberg 1999, The Alex Studies, ch. 14)
 *   TI   inhibitory cells driven by all TM cells, holding all of them back: the memory cells race.
 *        Every AU cell also inhibits every TM cell by one fixed amount (feed-forward inhibition),
 *        so a band excites a memory cell only where its learned synapse is stronger than that:
 *        the memory answers to how a spectrum matches what it holds, not to how broad it is
 *   CK   premotor cells that start a call
 *   VM   vocal motor cells, a few per band; how much a band sounds in a call is how much its
 *        motor cells fire. At hatching the CK > VM synapses make an innate whistle (strongest
 *        around `voice.innateHz`). In every call each band's motor cells also receive a current
 *        of their own that varies from call to call (exploration, like the variability-making
 *        pathway of the songbird basal ganglia loop)
 *
 * A call: the premotor cells drive the motor cells for `voice.callMs`; the share of the call's
 * energy each band gets is its share of the motor spikes (one breath has one budget of air).
 * The bird hears its own call: the memory cells answer as they answer any sound, but nothing is
 * stored about the own voice. How strongly they answered, against what they answered to the
 * last calls (a running mean over `voice.avgCalls` calls), is the reinforcement. A CK > VM
 * synapse changes by the reinforcement times its premotor cell's spikes times how much more
 * (or less) its motor cell fired in this call than it usually does (each motor cell's own slow
 * mean, a sliding threshold): the bands that varied toward a better match grow. A call that came
 * out more like the remembered sounds makes those bands stronger in the next calls.
 *
 * Hand-written, and said so: the running mean of the match and the motor cells' slow means
 * (computed, not grown in cells), the motor rule written out here rather than by the network, and that the whole call is one spectrum (no timing within a call: a beep and a
 * whistle of the same pitch are the same to this circuit). Which call the bird makes and when
 * is decided elsewhere (behaviour/brain.ts); this circuit only shapes how the whistle sounds.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { AUDIBLE_DB, BANDS, bandEdgeHz } from './cochlea';
import { Net } from './net';
import type { PlasticSpec, PopSpec, ProjSpec } from './net';

/** Slot of the attention transmitter that lets the memory of heard sounds learn. */
const MOD_HEAR = 0;

const AU_CELLS = P('voice.auCells');
const AU_PER_DB = P('voice.auPerDb');
const AU_MAX = P('voice.auMax');
const VM_CELLS = P('voice.vmCells');
const CALL_MS = Math.round(P('voice.callMs'));
const LOUD_DB = P('voice.loudDb');
const AVG_RATE = 1 / P('voice.avgCalls');
const DA_MAX = P('voice.daMax');
const MATCH_FLOOR = P('voice.matchFloor');
const ATTN_TE_HZ = P('voice.attn.teHz');
const ATTN_TAU_S = P('voice.attn.tauS');
const ATTN_AROUSAL_GAIN = P('voice.attn.arousalGain');
const ATTN_FEAR_CUT = P('voice.attn.fearCut');
const TRAIL_TAU_S = P('voice.practiceTauH') * 3600;
const PRACTICE_FULL = P('voice.practiceFull');
const MOTOR_RATE = P('voice.ck.vm.rate');
const SPREAD = 0.05;

/** What the voice circuit keeps between runs of the program. */
export interface VoiceState {
  weights: Record<string, number[]>;
  rng: number[];
  /** Running mean of how strongly the memory cells answered the own calls (null: no call yet). */
  expected: number | null;
  calls: number;
  /** The last call: how strongly the memory answered it, and the reinforcement that followed. */
  last: { match: number; reinforcement: number; peakHz: number };
  /** Slow mean of each motor cell's spikes per call (-1: no call yet). */
  motorMean: number[];
  /** The slowly trailing copy of the memory synapses (AU > TM). Absent (saves from before schema 25): on the memory. */
  trail?: number[];
}

/** One call as the circuit shaped it: frequency and share of energy of every band that sounds. */
export interface VoiceCall {
  hz: number[];
  amp: number[];
  match: number;
  reinforcement: number;
}

/**
 * How much of something alive the bird sees, 0..1, for the attention transmitter of the memory of
 * heard sounds: movement in the room (`tectumHz`, mean firing of the camera's tectum cells over
 * the last half second) or another bird (`company`, how much of it is in view, 0..1).
 */
export function aliveInSight(tectumHz: number, company: number): number {
  const moving = Number.isFinite(tectumHz) ? Math.min(1, Math.max(0, tectumHz) / ATTN_TE_HZ) : 0;
  const bird = Number.isFinite(company) ? Math.min(1, Math.max(0, company)) : 0;
  return Math.max(moving, bird);
}

/** Centre frequency of band `b`, Hz (geometric mean of its edges). */
export function bandCentreHz(b: number): number {
  return Math.sqrt(bandEdgeHz(b) * bandEdgeHz(b + 1));
}

/** Band whose range holds `hz` (clamped to the ear's range). */
function bandOf(hz: number): number {
  for (let b = 0; b < BANDS; b++) if (hz < bandEdgeHz(b + 1)) return b;
  return BANDS - 1;
}

export class VoiceCircuit {
  readonly net: Net;
  private readonly rng: Rng;
  private readonly au: { start: number; n: number };
  private readonly vm: { start: number; n: number };
  private readonly ck: { start: number; n: number };
  private readonly slot: { AU: number; TM: number; TI: number; CK: number; VM: number };
  private readonly auMaxBias: number;
  private expected: number | null = null;
  /** Level of the attention transmitter (0..1); momentary, not saved: a loaded bird starts at 0. */
  private attention = 0;
  /**
   * A slowly trailing copy of the memory synapses (AU > TM), following them over
   * `voice.practiceTauH`. How far the memory now stands from it is how much was newly learned in
   * the last day or so: the urge to practise (`practiceDrive`). A bird saved before
   * schema 25 starts with the trail on its memory, as if nothing were new.
   */
  private trail: Float64Array = new Float64Array(0);
  private calls = 0;
  private last = { match: 0, reinforcement: 0, peakHz: 0 };
  private readonly motorBand: Int32Array;
  private readonly bandSpikes = new Float64Array(BANDS);
  /** Slow mean of each motor cell's spikes per call: the sliding threshold of its synapses. */
  private readonly vmMean: Float64Array;
  private readonly vmCall: Float64Array;
  private readonly ckCall: Float64Array;

  constructor(seed: number, saved: VoiceState | null) {
    const plain = (key: string, n: number, tauMs: number, adaptInc = 0, adaptTauMs = 0): PopSpec => ({ key, n, tauMs, refMs: 2, adaptInc, adaptTauMs, noise: 0, biasSpread: SPREAD });
    const pops: PopSpec[] = [
      plain('AU', BANDS * AU_CELLS, 10),
      plain('TM', P('voice.tmCells'), 20, P('voice.tmAdapt'), P('voice.tmAdaptMs')),
      plain('TI', P('voice.tiCells'), 8),
      plain('CK', P('voice.ckCells'), 10),
      plain('VM', BANDS * VM_CELLS, 15),
    ];
    const hearing: PlasticSpec = {
      rate: 0,
      baseline: 0,
      maxGain: P('voice.au.tm.maxGain'),
      minGain: P('voice.au.tm.minGain'),
      eligTauMs: P('voice.au.tm.eligMs'),
      driftTauMs: P('voice.memoryDays') * 86_400_000,
      consolidateTauMs: P('voice.consolidateDays') * 86_400_000,
      mods: [{ slot: MOD_HEAR, rate: P('voice.au.tm.rate'), baseline: 0 }],
    };
    // The motor synapses change only after a call (`call`, step 3), not by the network's own rule.
    const motor: PlasticSpec = {
      rate: 0,
      baseline: 0,
      maxGain: P('voice.ck.vm.maxGain'),
      minGain: P('voice.ck.vm.minGain'),
      capAbs: P('voice.ck.vm.top'),
      eligTauMs: 1e12,
      driftTauMs: P('voice.motorDays') * 86_400_000,
    };
    const wAT = P('voice.au.tm.w');
    const wCV = P('voice.ck.vm.w');
    const innate = bandOf(P('voice.innateHz'));
    const width = P('voice.innateWidth');
    const floor = P('voice.innateFloor');
    const shape = (b: number): number => floor + (1 - floor) * Math.exp(-0.5 * ((b - innate) / width) ** 2);
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, w: number): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight: () => w });
    const projs: ProjSpec[] = [
      { key: 'AU>TM', pre: 'AU', post: 'TM', inhibitory: false, use: 0, recoverMs: 1, plastic: hearing, weight: (_i, _j, r) => wAT * r.uniform(0.25, 1.75) },
      fixed('TM>TI', 'TM', 'TI', false, P('voice.tm.ti.w')),
      // Feed-forward inhibition (through local interneurons, drawn as one inhibitory projection):
      // every active hearing cell also holds every memory cell back by the same amount. A band
      // excites a memory cell only as far as its learned synapse is stronger than that, so the
      // memory cells answer to how a spectrum matches what they hold, not to how much of the ear
      // is active.
      fixed('AU>TM-', 'AU', 'TM', true, P('voice.au.tm.inh')),
      fixed('TI>TM', 'TI', 'TM', true, P('voice.ti.tm.w')),
      { key: 'CK>VM', pre: 'CK', post: 'VM', inhibitory: false, use: 0, recoverMs: 1, plastic: motor, weight: (_i, j) => wCV * shape(Math.floor(j / VM_CELLS)) },
    ];
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'voice-wiring')), { excTauMs: 5, inhTauMs: 8, traceTauMs: 20, plasticEveryMs: 10 });
    const net = this.net;
    this.au = net.range('AU');
    this.vm = net.range('VM');
    this.ck = net.range('CK');
    this.slot = { AU: net.popSlot('AU'), TM: net.popSlot('TM'), TI: net.popSlot('TI'), CK: net.popSlot('CK'), VM: net.popSlot('VM') };
    let maxBias = -1;
    for (let i = 0; i < this.au.n; i++) maxBias = Math.max(maxBias, net.bias[this.au.start + i] as number);
    this.auMaxBias = maxBias;
    this.vmMean = new Float64Array(this.vm.n).fill(-1);
    this.vmCall = new Float64Array(this.vm.n);
    this.ckCall = new Float64Array(this.ck.n);
    this.motorBand = new Int32Array(this.vm.n);
    for (let i = 0; i < this.vm.n; i++) this.motorBand[i] = Math.floor(i / VM_CELLS);
    const tmRest = P('voice.tmRest');
    const tm = net.range('TM');
    for (let i = 0; i < tm.n; i++) net.ext[tm.start + i] = tmRest;
    const vmRest = P('voice.vmRest');
    for (let i = 0; i < this.vm.n; i++) net.ext[this.vm.start + i] = vmRest;
    let rng = new Rng(deriveSeed(seed, 'voice'));
    if (saved && typeof saved === 'object') {
      if (Array.isArray(saved.rng) && saved.rng.length === 4 && saved.rng.every((x) => Number.isFinite(x))) rng = new Rng(saved.rng);
      const learned = net.importWeights(saved.weights);
      const t = saved.trail;
      if (learned && Array.isArray(t) && t.length === net.weights('AU>TM').length && t.every((x) => typeof x === 'number' && Number.isFinite(x))) this.trail = Float64Array.from(t);
      if (typeof saved.expected === 'number' && Number.isFinite(saved.expected)) this.expected = saved.expected;
      if (typeof saved.calls === 'number' && Number.isFinite(saved.calls)) this.calls = saved.calls;
      const m = saved.motorMean;
      if (Array.isArray(m) && m.length === this.vm.n && m.every((x) => typeof x === 'number' && Number.isFinite(x))) this.vmMean.set(m);
      const l = saved.last;
      if (l && [l.match, l.reinforcement, l.peakHz].every((x) => typeof x === 'number' && Number.isFinite(x))) this.last = { ...l };
    }
    this.rng = rng;
    if (this.trail.length === 0) this.trail = Float64Array.from(net.weights('AU>TM'));
    // Between calls nothing drives the motor side.
    net.setDormant(this.slot.CK, true);
    net.setDormant(this.slot.VM, true);
    net.tagging = true;
  }

  /**
   * `dtS` seconds of sound (band levels in dBFS). `own`: the bird's own voice is in it (it
   * expects to hear itself); the memory cells answer, but the attention transmitter that lets
   * them learn is off. `alive`: how much of something alive the bird saw in that time (0..1,
   * `aliveInSight`); it raises the attention transmitter, which then decays.
   */
  /**
   * `arousal` (0..1): the arousal nucleus's transmitter, which raises the learning; `fear` (0..1):
   * the significance signal a startle raises, which holds it back (Pepperberg 1999, ch. 2).
   */
  hear(bands: readonly number[], dtS: number, own: boolean, alive: number, arousal = 0, fear = 0): void {
    const ms = Math.round(dtS * 1000);
    if (!(ms > 0) || bands.length !== BANDS) return;
    const net = this.net;
    // The attention transmitter: raised at once by what is alive in sight, decaying after it.
    const seen = Number.isFinite(alive) ? Math.max(0, Math.min(1, alive)) : 0;
    this.attention = Math.max(seen, this.attention * Math.exp(-dtS / ATTN_TAU_S));
    // No hearing cell can reach its threshold: nothing fires, time only passes.
    let loudest = -Infinity;
    for (const db of bands) if (db > loudest) loudest = db;
    if (this.auCurrent(loudest) + this.auMaxBias < 1) {
      net.relax(ms);
      this.follow(dtS);
      return;
    }
    this.setSound(bands);
    const lift = 1 + ATTN_AROUSAL_GAIN * (Number.isFinite(arousal) ? Math.max(0, Math.min(1, arousal)) : 0);
    const hold = Math.max(0, 1 - ATTN_FEAR_CUT * (Number.isFinite(fear) ? Math.max(0, Math.min(1, fear)) : 0));
    net.mod[MOD_HEAR] = own ? 0 : this.attention * lift * hold;
    for (let t = 0; t < ms; t++) net.step(this.rng, 0);
    net.mod[MOD_HEAR] = 0;
    this.follow(dtS);
  }

  /** The trailing copy of the memory moves toward the memory over `dtS` seconds. */
  private follow(dtS: number): void {
    const w = this.net.weights('AU>TM');
    const k = 1 - Math.exp(-dtS / TRAIL_TAU_S);
    const tr = this.trail;
    for (let i = 0; i < tr.length; i++) tr[i] = (tr[i] as number) + ((w[i] as number) - (tr[i] as number)) * k;
  }

  /**
   * How much the memory of heard sounds has newly taken in, 0..1: the summed distance of its
   * synapses from their trailing copy, as a share of the trail, against `voice.practiceFull`.
   * Something new heard (with something alive in sight) raises it; over a day or so it dies away.
   */
  /** Level of the attention transmitter, 0..1: high while something alive is in sight and for seconds after. */
  get company(): number {
    return this.attention;
  }

  practiceDrive(): number {
    const w = this.net.weights('AU>TM');
    const tr = this.trail;
    let diff = 0;
    let sum = 0;
    for (let i = 0; i < tr.length; i++) {
      diff += Math.abs((w[i] as number) - (tr[i] as number));
      sum += tr[i] as number;
    }
    return sum > 0 ? Math.min(1, diff / sum / PRACTICE_FULL) : 0;
  }

  /** Time in which the ear was closed: activity dies down, the memory drifts. */
  rest(dtS: number): void {
    if (!(dtS > 0)) return;
    this.attention *= Math.exp(-dtS / ATTN_TAU_S);
    this.net.relax(dtS * 1000);
    this.follow(dtS);
  }

  /** One call. Returns how it sounds, or null if the motor cells stayed silent. */
  call(): VoiceCall {
    const net = this.net;
    const { AU, TM, TI, CK, VM } = this.slot;
    // 1. The voice: the premotor cells drive the motor cells; each band varies a little.
    net.clearEligibility();
    net.tagging = true;
    for (const s of [AU, TM, TI]) net.setDormant(s, true);
    for (const s of [CK, VM]) {
      net.setDormant(s, false);
      net.resetPop(s);
    }
    const vmRest = P('voice.vmRest');
    const sd = P('voice.exploreSd');
    const drive = P('voice.ckDrive');
    for (let i = 0; i < this.ck.n; i++) net.ext[this.ck.start + i] = drive;
    for (let b = 0; b < BANDS; b++) {
      const vary = this.rng.normal(0, sd);
      for (let c = 0; c < VM_CELLS; c++) net.ext[this.vm.start + b * VM_CELLS + c] = vmRest + vary;
    }
    const before = Float64Array.from(net.cellCount.subarray(this.vm.start, this.vm.start + this.vm.n));
    const ckBefore = Float64Array.from(net.cellCount.subarray(this.ck.start, this.ck.start + this.ck.n));
    for (let t = 0; t < CALL_MS; t++) net.step(this.rng, 0);
    for (let i = 0; i < this.ck.n; i++) this.ckCall[i] = (net.cellCount[this.ck.start + i] as number) - (ckBefore[i] as number);
    this.bandSpikes.fill(0);
    let total = 0;
    for (let i = 0; i < this.vm.n; i++) {
      const s = (net.cellCount[this.vm.start + i] as number) - (before[i] as number);
      this.vmCall[i] = s;
      { const b = this.motorBand[i] as number; this.bandSpikes[b] = (this.bandSpikes[b] as number) + s; }
      total += s;
    }
    for (let i = 0; i < this.ck.n; i++) net.ext[this.ck.start + i] = 0;
    net.setDormant(CK, true);
    net.setDormant(VM, true);
    if (total === 0) {
      net.clearEligibility();
      for (const s of [AU, TM, TI]) net.setDormant(s, false);
      return { hz: [], amp: [], match: 0, reinforcement: 0 };
    }
    // 2. The bird hears its own call; nothing is stored about it, the eligibility of the call waits.
    net.tagging = false;
    for (const s of [AU, TM, TI]) {
      net.setDormant(s, false);
      net.resetPop(s);
    }
    const heard: number[] = [];
    for (let b = 0; b < BANDS; b++) {
      const share = (this.bandSpikes[b] as number) / total;
      heard.push(share > 0 ? LOUD_DB + 10 * Math.log10(share) : -120);
    }
    this.setSound(heard);
    net.mod[MOD_HEAR] = 0;
    const tmBefore = net.count[TM] as number;
    for (let t = 0; t < CALL_MS; t++) net.step(this.rng, 0);
    const match = (net.count[TM] as number) - tmBefore;
    this.quiet();
    // 3. Against what the own calls usually raised: the reinforcement of this call.
    const expected = this.expected ?? match;
    const r = Math.max(-DA_MAX, Math.min(DA_MAX, (match - expected) / Math.max(MATCH_FLOOR, expected)));
    this.reinforceMotor(r);
    net.clearEligibility();
    net.tagging = true;
    this.expected = expected + (match - expected) * AVG_RATE;
    this.calls += 1;
    const hz: number[] = [];
    const amp: number[] = [];
    let peak = 0;
    let peakHz = 0;
    for (let b = 0; b < BANDS; b++) {
      const share = (this.bandSpikes[b] as number) / total;
      if (share <= 0) continue;
      hz.push(bandCentreHz(b));
      amp.push(share);
      if (share > peak) {
        peak = share;
        peakHz = bandCentreHz(b);
      }
    }
    this.last = { match, reinforcement: r, peakHz };
    return { hz, amp, match, reinforcement: r };
  }

  /**
   * The motor synapses of the call change with the reinforcement: a synapse grows when its
   * premotor cell fired and its motor cell fired more than it usually does in a call, and the
   * call was reinforced (shrinks when it was not; the other way round when the motor cell fired
   * less than usual). The usual firing is each motor cell's slow mean over calls, a sliding
   * threshold, so what is credited is the variation of this call, not the call itself.
   */
  private reinforceMotor(r: number): void {
    const w = this.net.weights('CK>VM');
    const w0 = this.net.wiredWeights('CK>VM');
    const nPost = this.vm.n;
    const k = MOTOR_RATE * r;
    const lo = P('voice.ck.vm.minGain');
    const top = P('voice.ck.vm.top');
    const hi = P('voice.ck.vm.maxGain');
    for (let j = 0; j < nPost; j++) {
      const mean = this.vmMean[j] as number;
      const dev = mean < 0 ? 0 : (this.vmCall[j] as number) - mean;
      this.vmMean[j] = mean < 0 ? (this.vmCall[j] as number) : mean + ((this.vmCall[j] as number) - mean) * AVG_RATE;
      if (k === 0 || dev === 0) continue;
      for (let i = 0; i < this.ck.n; i++) {
        const s = i * nPost + j;
        const ws = (w[s] as number) + k * (this.ckCall[i] as number) * dev;
        const wz = w0[s] as number;
        const upper = Math.max(wz * hi, top);
        w[s] = Math.min(upper, Math.max(wz * lo, ws));
      }
    }
  }

  /** Share of the energy of an innate-free readout: how much each band's motor synapses weigh now. */
  motorProfile(): number[] {
    const w = this.net.weights('CK>VM');
    const out = new Array<number>(BANDS).fill(0);
    const nPost = this.vm.n;
    for (let s = 0; s < w.length; s++) {
      const j = s % nPost;
      { const b = this.motorBand[j] as number; out[b] = (out[b] as number) + (w[s] as number); }
    }
    return out;
  }

  readout(): { calls: number; expected: number | null; last: { match: number; reinforcement: number; peakHz: number } } {
    return { calls: this.calls, expected: this.expected, last: { ...this.last } };
  }

  exportState(): VoiceState {
    return { weights: this.net.exportWeights(), rng: this.rng.getState(), expected: this.expected, calls: this.calls, last: { ...this.last }, motorMean: Array.from(this.vmMean), trail: Array.from(this.trail) };
  }

  private auCurrent(db: number): number {
    return Math.min(AU_MAX, Math.max(0, (db - AUDIBLE_DB) * AU_PER_DB));
  }

  private setSound(bands: readonly number[]): void {
    const ext = this.net.ext;
    for (let b = 0; b < BANDS; b++) {
      const c = this.auCurrent(bands[b] as number);
      for (let k = 0; k < AU_CELLS; k++) ext[this.au.start + b * AU_CELLS + k] = c;
    }
  }

  private quiet(): void {
    const ext = this.net.ext;
    for (let i = 0; i < this.au.n; i++) ext[this.au.start + i] = 0;
  }
}
