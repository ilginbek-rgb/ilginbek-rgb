/**
 * Spiking network engine: populations of leaky integrate-and-fire neurons joined by sparse
 * projections. Nothing in this file knows about birds or sounds; it only knows neurons.
 *
 *  neuron      membrane potential v (rest 0, threshold 1, reset 0), refractory time, a
 *              spike-triggered adaptation current, a constant per-neuron bias (individual
 *              differences between cells) and optional current noise
 *  synapse     a spike adds its weight to an exponentially decaying excitatory or inhibitory
 *              current of the target (so it arrives one step later). An excitatory synapse
 *              can be of the slow kind: its current outlasts the spike by a tenth of a second
 *              or more (as the current through NMDA-type receptors does), so what a cell
 *              heard a moment ago still pushes it when the next thing arrives
 *  depression  short-term: every spike uses up a fraction of the sender's resources, which
 *              recover with a time constant
 *  plasticity  long-term, three-factor: a synapse whose two cells were active together carries
 *              an eligibility trace; what happens to its weight is decided by a third signal
 *              (dw = rate * (third - baseline) * eligibility). Weights drift slowly back to
 *              the value they were wired with, or, where a projection consolidates, to a
 *              consolidated value that itself follows the weight on a much slower clock: a
 *              learned change that lasts long enough is not forgotten any more
 *  scaling     where a projection scales, the learned synapses onto one cell share a fixed
 *              total (the sum they were wired with): when some grow past it, all of that cell's
 *              synapses of the projection are scaled down together (heterosynaptic depression,
 *              synaptic scaling). What a cell learns to answer to, it answers to at the cost of
 *              the rest, so cells come to answer to different things
 *  silent      a projection can have, beside the synapses it is wired with, contacts that carry
 *              no current yet (weight 0). They mark eligibility like any synapse and can grow
 *              when the third signal says so: two cells that were never wired strongly can
 *              become linked. They form a projection of their own, keyed `<key>+`
 *
 * One step is one millisecond. The wiring is drawn from a seeded generator, so one seed is one
 * individual brain; the run is deterministic.
 */
import type { Rng } from '../rng';

export interface PopSpec {
  key: string;
  n: number;
  /** Membrane time constant, ms. */
  tauMs: number;
  /** Refractory time after a spike, ms. */
  refMs: number;
  /** Adaptation current added per spike and its decay time constant, ms. */
  adaptInc: number;
  adaptTauMs: number;
  /** Standard deviation of the current noise per step (0 = none). */
  noise: number;
  /** Half-width of the uniform spread of the constant bias current between cells. */
  biasSpread: number;
  /**
   * Most of its cells are at rest most of the time (the coarse eye): a cell whose every state is exactly
   * zero is not stepped until a spike or an outside current reaches it. Only without noise; the same result.
   */
  sparse?: boolean;
}

export interface PlasticSpec {
  /** Weight change per plasticity tick per unit of eligibility and of (third - baseline). */
  rate: number;
  /** Level of the third signal at which eligible synapses neither grow nor shrink. */
  baseline: number;
  /** Largest weight as a multiple of the wired weight. */
  maxGain: number;
  /** Smallest weight as a multiple of the wired weight (default 0). */
  minGain?: number;
  /** Decay of the eligibility trace, ms. */
  eligTauMs: number;
  /** Return of a weight to its wired (or consolidated) value, ms. */
  driftTauMs: number;
  /**
   * Consolidation, ms: the value a weight drifts back to moves towards the weight with this
   * time constant. Absent: weights drift back to the value they were wired with.
   */
  consolidateTauMs?: number;
  /** Largest weight in absolute terms, for synapses wired with weight 0 (silent contacts). */
  capAbs?: number;
  /**
   * Further modulators that gate the same synapses, each with its own rate and baseline:
   * dw = (rate * (third - baseline) + sum of mod.rate * (level - mod.baseline)) * eligibility,
   * the level read from `Net.mod[mod.slot]`. Different transmitters can so teach the same
   * synapse different things (a fright through one, a reward through another).
   */
  mods?: readonly ModGate[];
  /**
   * The synapses of this projection onto one cell share the total they were wired with (see
   * "scaling" above), checked every `scaleTotal` ms (a slow process; checking each update is
   * costly for large projections).
   */
  scaleTotal?: number;
}

export interface ModGate {
  slot: number;
  rate: number;
  baseline: number;
}

/** How many modulator levels a network carries (`Net.mod`). */
export const MOD_SLOTS = 4;

/** Silent contacts of a projection: pairs not wired, each present with probability `p`. */
export interface SilentSpec {
  p: number;
  /** Largest weight a silent contact can grow to. */
  cap: number;
}

export interface ProjSpec {
  key: string;
  pre: string;
  post: string;
  inhibitory: boolean;
  /** Fraction of resources used per spike (0 = no depression) and their recovery, ms. */
  use: number;
  recoverMs: number;
  plastic: PlasticSpec | null;
  /** Excitatory synapses of the slow kind (their current decays with `slowTauMs`). */
  slow?: boolean;
  /** Wired weight of the synapse from cell `i` of `pre` to cell `j` of `post`; 0 = no synapse. */
  weight(i: number, j: number, wiring: Rng): number;
  /** Silent contacts beside the wired synapses (plastic projections only). */
  silent?: SilentSpec;
}

/** The momentary state of a network (see `Net.exportLive`). */
export interface NetLive {
  t: number;
  v: number[];
  adapt: number[];
  gE: number[];
  gI: number[];
  gS: number[];
  ref: number[];
  trace: number[];
  mod: number[];
  /** Per projection: eligibility, then (depressing projections) the senders' resources and when they were last updated. */
  proj: Record<string, number[][]>;
}

export interface NetConsts {
  /** Decay of excitatory and inhibitory synaptic current, ms. */
  excTauMs: number;
  inhTauMs: number;
  /** Decay of the current of the slow excitatory synapses, ms (needed only when there are any). */
  slowTauMs?: number;
  /** Decay of the per-cell activity trace used for coincidence, ms. */
  traceTauMs: number;
  /** Plastic weights are updated every this many steps; 0 = only when `reinforce` is called. */
  plasticEveryMs: number;
  /**
   * Keeps the activity trace only of cells a learning projection sends or receives: nothing reads the others' (the
   * same bird). Only for a net whose momentary state is never saved: `exportLive` would write them undecayed.
   */
  learnerTracesOnly?: boolean;
}

interface Pop {
  key: string;
  start: number;
  n: number;
  leak: number;
  refSteps: number;
  adaptInc: number;
  adaptDecay: number;
  adaptTauMs: number;
  tauMs: number;
  noise: number;
  /** Skipped by `step`: the caller knows none of its cells can fire. */
  dormant: boolean;
  /** `PopSpec.sparse` (and no noise). */
  sparse: boolean;
  /** Its cells' activity traces are kept while tagging: it sends or receives a projection that is being tagged. */
  traced: boolean;
  /**
   * A slow projection reaches it, or a loaded state gave it slow current. Otherwise its slow current is
   * always exactly zero and `step` leaves it out: the same result (adding a zero changes no current that matters).
   */
  slowIn: boolean;
}

interface Proj {
  key: string;
  pre: Pop;
  post: Pop;
  inhibitory: boolean;
  slow: boolean;
  use: number;
  recoverMs: number;
  /** CSR by sender: synapses of sender k are off[k] .. off[k + 1]. */
  off: Int32Array;
  target: Int32Array;
  w: Float64Array;
  /** Resources of each sender and the step they were last updated at. */
  x: Float64Array;
  xT: Float64Array;
  plastic: PlasticSpec | null;
  w0: Float64Array | null;
  /** Value the weights drift back to: `w0` itself unless the projection consolidates. */
  wc: Float64Array | null;
  e: Float64Array | null;
  /** Gathers eligibility while tagging (`tagOnly`). */
  tagged: boolean;
  /** By receiver (plastic projections only): synapse indices and their senders. */
  inOff: Int32Array | null;
  inSyn: Int32Array | null;
  sender: Int32Array | null;
  /** Wired total of the synapses onto each receiving cell (scaling projections; worked out when first needed). */
  inTotal0?: Float64Array;
  /** ms since the synapses onto each cell were last scaled. */
  sinceScaleMs?: number;
}

const ELIG_FLOOR = 1e-7;

/**
 * A sparse cell whose membrane and exciting currents are all below this has its steps put off (`drift`). Not a
 * number of the model: the threshold is 1, and the steps of such a cell stay below it by far more than their rounding,
 * so any value up to just below 1 gives the same spikes and the same state, bit for bit. It only decides which cells are
 * stepped later.
 */
const PUT_OFF_BELOW = 0.999;

/**
 * A number in [0, 1) fixed by four integers. Chooses the silent contacts without drawing from
 * the wiring generator, so a brain wired before they existed keeps every synapse it had.
 */
function hashUnit(a: number, b: number, c: number, d: number): number {
  let h = Math.imul(a ^ 0x9e3779b9, 0x85ebca6b) ^ Math.imul(b + 0x7f4a7c15, 0xc2b2ae35);
  h = Math.imul(h ^ (h >>> 15), 0x27d4eb2f) ^ Math.imul(c + 0x165667b1, 0x9e3779b1);
  h = Math.imul(h ^ (h >>> 13), 0x85ebca77) ^ Math.imul(d + 0x61c88647, 0xc2b2ae3d);
  h ^= h >>> 16;
  return (h >>> 0) / 4294967296;
}

function keyHash(key: string): number {
  let h = 0x811c9dc5;
  for (let i = 0; i < key.length; i++) h = Math.imul(h ^ key.charCodeAt(i), 0x01000193);
  return h >>> 0;
}

/** Top of a weight: a multiple of the wired weight, or the absolute cap of a silent contact. */
function topOf(pl: PlasticSpec, w0: number): number {
  const rel = w0 * pl.maxGain;
  return pl.capAbs !== undefined && pl.capAbs > rel ? pl.capAbs : rel;
}

export class Net {
  readonly size: number;
  readonly v: Float64Array;
  /** This millisecond's membrane noise of one population, drawn just before it is stepped (not saved). */
  private readonly white: Float64Array;
  readonly adapt: Float64Array;
  readonly gE: Float64Array;
  readonly gI: Float64Array;
  /** Current of the slow excitatory synapses. */
  readonly gS: Float64Array;
  readonly ref: Int32Array;
  readonly trace: Float64Array;
  readonly bias: Float64Array;
  /** External current per cell; owned by the caller. */
  readonly ext: Float64Array;
  /** Levels of the further modulators (`PlasticSpec.mods`), set by the caller before `step`. */
  readonly mod = new Float64Array(MOD_SLOTS);
  /** Spikes per population in the last step, and since `clearCounts()`. */
  readonly now: Int32Array;
  readonly count: Int32Array;
  /** Spikes per cell since `clearCounts()`. */
  readonly cellCount: Int32Array;
  /** One bit per cell, set while a cell of a sparse population is awake (`PopSpec.sparse`); unused for the others. */
  readonly awake: Uint32Array;
  /**
   * Cells of a sparse population whose steps are put off (bit set; their bit in `awake` clear): no outside
   * current, no refractory time, the membrane below `PUT_OFF_BELOW` and the exciting currents together below it, and
   * no current of the wrong sign. Its current can then only rise to what the exciting currents give, which only decay:
   * without a new spike or an outside current such a cell cannot fire and its state only decays. Its state is the state after step `since[i]`; the steps after it are taken, with the same
   * arithmetic in the same order, when a spike reaches it, when it is woken or when its state is read or replaced
   * (`settle`). The same numbers, without stepping a cell that nothing reaches.
   */
  private readonly drift: Uint32Array;
  private readonly since: Int32Array;

  /** Wakes cells `start`..`start + n` (before an outside current is given to cells of a sparse population). */
  wake(start: number, n: number): void {
    this.settleRange(start, n);
    for (let i = start; i < start + n; i++) this.awake[i >>> 5] = (this.awake[i >>> 5] as number) | (1 << (i & 31));
  }

  /** Takes the put-off steps of cell i now (see `drift`); it is awake again. */
  private settle(i: number): void {
    const wi = i >>> 5;
    const bit = 1 << (i & 31);
    if (!((this.drift[wi] as number) & bit)) return;
    this.drift[wi] = (this.drift[wi] as number) & ~bit;
    this.awake[wi] = (this.awake[wi] as number) | bit;
    const pop = this.pops[this.popOf[i] as number] as Pop;
    const slowP = this.hasSlow && pop.slowIn;
    const adapts = pop.adaptInc !== 0;
    const { leak, adaptDecay } = pop;
    const { dE, dI, dS } = this;
    // Its outside current was zero while its steps were put off: `wake` may come just after a new one is written.
    const e = 0;
    const bi = this.bias[i] as number;
    let vi = this.v[i] as number;
    let gEi = this.gE[i] as number;
    let gIi = this.gI[i] as number;
    let gSi = this.gS[i] as number;
    let ad = this.adapt[i] as number;
    // The same update as `step`'s for a cell out of its refractory time that does not fire.
    for (let n = this.t - (this.since[i] as number); n > 0; n--) {
      let current = e + bi + gEi - gIi - ad;
      if (slowP) current += gSi;
      vi = vi + (current - vi) * leak;
      if (adapts) ad = ad * adaptDecay;
      gEi = gEi * dE;
      gIi = gIi * dI;
      if (slowP) gSi = gSi * dS;
      // Every state exactly zero: `step` would have put it to sleep, and nothing changes any more.
      if (vi === 0 && gEi === 0 && gIi === 0 && ad === 0 && (!slowP || gSi === 0)) break;
    }
    this.v[i] = vi;
    this.gE[i] = gEi;
    this.gI[i] = gIi;
    this.gS[i] = gSi;
    this.adapt[i] = ad;
  }

  private settleRange(start: number, n: number): void {
    for (let wi = start >>> 5; wi <= (start + n - 1) >>> 5; wi++) {
      let word = this.drift[wi] as number;
      while (word !== 0) {
        const low = word & -word;
        word &= word - 1;
        const i = (wi << 5) + (31 - Math.clz32(low));
        if (i >= start && i < start + n) this.settle(i);
      }
    }
  }

  /** Takes every put-off step now: call before reading `v`, `gE`, `gI`, `gS` or `adapt` of a sparse population. */
  settleAll(): void {
    if (this.size > 0) this.settleRange(0, this.size);
  }
  /** Steps taken (ms of network time). */
  t = 0;
  /** false: `step` does not mark which synapses were active together (nothing will learn from it). */
  tagging = true;
  /**
   * While tagging, only these projections (by key) gather eligibility; null: every plastic one
   * (22 Dec 2026). The others' eligibility stays as it is.
   */
  get tagOnly(): ReadonlySet<string> | null {
    return this.only;
  }

  /** The traces of cells no tagged projection reads are not kept (23 Dec 2026): nothing reads them until they are cleared (`resetFast`). */
  set tagOnly(keys: ReadonlySet<string> | null) {
    this.only = keys;
    for (const pop of this.pops) pop.traced = keys === null && this.keepsTrace(pop);
    for (const proj of this.projs) {
      proj.tagged = keys === null || keys.has(proj.key);
      if (keys !== null && proj.tagged && proj.e) proj.pre.traced = proj.post.traced = true;
    }
  }

  private only: ReadonlySet<string> | null = null;
  /** false: `step` applies no learning rule (plastic weights and eligibility are left as they are). */
  learning = true;

  private readonly pops: Pop[] = [];
  private readonly popIndex = new Map<string, number>();
  private readonly popOf: Uint8Array;
  private readonly projs: Proj[] = [];
  private readonly bySender: Proj[][];
  private readonly plasticByReceiver: Proj[][];
  private readonly fired: Int32Array;
  private readonly dE: number;
  private readonly dI: number;
  private readonly dS: number;
  /** true when some projection is of the slow kind (otherwise their current is never touched). */
  private hasSlow = false;
  private readonly dTrace: number;
  private readonly learnerTracesOnly: boolean;
  private readonly every: number;

  constructor(pops: readonly PopSpec[], projs: readonly ProjSpec[], wiring: Rng, consts: NetConsts) {
    let start = 0;
    for (const s of pops) {
      if (this.popIndex.has(s.key)) throw new Error(`net: duplicate population "${s.key}"`);
      if (!(s.n > 0) || !(s.tauMs > 0)) throw new Error(`net: bad population "${s.key}"`);
      this.popIndex.set(s.key, this.pops.length);
      this.pops.push({
        key: s.key,
        start,
        n: s.n,
        leak: 1 / s.tauMs,
        refSteps: Math.max(0, Math.round(s.refMs)),
        adaptInc: s.adaptInc,
        adaptDecay: s.adaptTauMs > 0 ? Math.exp(-1 / s.adaptTauMs) : 0,
        adaptTauMs: s.adaptTauMs,
        tauMs: s.tauMs,
        noise: s.noise,
        dormant: false,
        sparse: s.sparse === true && s.noise === 0,
        traced: true,
        slowIn: false,
      });
      start += s.n;
    }
    if (this.pops.length > 255) throw new Error('net: too many populations');
    this.size = start;
    this.v = new Float64Array(start);
    this.white = new Float64Array(this.pops.reduce((m, q) => Math.max(m, q.n), 0));
    this.adapt = new Float64Array(start);
    this.gE = new Float64Array(start);
    this.gI = new Float64Array(start);
    this.gS = new Float64Array(start);
    this.ref = new Int32Array(start);
    this.trace = new Float64Array(start);
    this.bias = new Float64Array(start);
    this.ext = new Float64Array(start);
    this.popOf = new Uint8Array(start);
    this.fired = new Int32Array(start);
    this.now = new Int32Array(this.pops.length);
    this.count = new Int32Array(this.pops.length);
    this.cellCount = new Int32Array(start);
    this.awake = new Uint32Array((start >>> 5) + 1).fill(0xffffffff);
    this.drift = new Uint32Array((start >>> 5) + 1);
    this.since = new Int32Array(start);
    this.dE = Math.exp(-1 / consts.excTauMs);
    this.dI = Math.exp(-1 / consts.inhTauMs);
    this.dS = consts.slowTauMs !== undefined && consts.slowTauMs > 0 ? Math.exp(-1 / consts.slowTauMs) : 0;
    this.dTrace = Math.exp(-1 / consts.traceTauMs);
    this.learnerTracesOnly = consts.learnerTracesOnly === true;
    this.every = consts.plasticEveryMs > 0 ? Math.max(1, Math.round(consts.plasticEveryMs)) : 0;

    // Individual differences between cells, then the synapses, in declaration order.
    pops.forEach((s, p) => {
      const pop = this.pops[p] as Pop;
      for (let i = 0; i < pop.n; i++) {
        this.popOf[pop.start + i] = p;
        this.bias[pop.start + i] = s.biasSpread > 0 ? wiring.uniform(-s.biasSpread, s.biasSpread) : 0;
      }
    });
    this.bySender = this.pops.map(() => []);
    this.plasticByReceiver = this.pops.map(() => []);
    for (const s of projs) this.wire(s, wiring);
    // The silent contacts come after every wired synapse and draw nothing from `wiring`. Which
    // pairs they join differs between individuals: the cells' own bias currents (drawn above)
    // salt the choice.
    const salt = this.size > 0 ? Math.floor(Math.abs(this.bias[0] as number) * 1e9) : 0;
    for (const s of projs) if (s.silent && s.plastic && s.silent.p > 0) this.wireSilent(s, s.silent, salt);
    // A sparse population's cells have no activity trace (`step` passes most of them over): one a learning projection
    // sends or receives is stepped in full instead.
    for (const proj of this.projs) if (proj.plastic) proj.pre.sparse = proj.post.sparse = false;
    for (const pop of this.pops) pop.traced = this.keepsTrace(pop);
  }

  /** Whether anything may read the activity trace of this population's cells (or save it). */
  private keepsTrace(pop: Pop): boolean {
    if (pop.sparse) return false;
    return !this.learnerTracesOnly || this.projs.some((p) => p.plastic !== null && (p.pre === pop || p.post === pop));
  }

  private wireSilent(s: ProjSpec, silent: SilentSpec, salt: number): void {
    const wired = this.projection(s.key);
    const kh = keyHash(s.key);
    const has = new Set<number>();
    for (let i = 0; i < wired.pre.n; i++) {
      for (let q = wired.off[i] as number; q < (wired.off[i + 1] as number); q++) has.add(i * wired.post.n + ((wired.target[q] as number) - wired.post.start));
    }
    const plastic = s.plastic as PlasticSpec;
    this.wire(
      {
        key: `${s.key}+`,
        pre: s.pre,
        post: s.post,
        inhibitory: s.inhibitory,
        use: s.use,
        recoverMs: s.recoverMs,
        slow: s.slow,
        plastic: { ...plastic, capAbs: silent.cap },
        weight: () => 0,
      },
      null,
      (i, j) => !has.has(i * wired.post.n + j) && hashUnit(kh, salt, i, j) < silent.p,
    );
  }

  private pop(key: string): Pop {
    const i = this.popIndex.get(key);
    if (i === undefined) throw new Error(`net: unknown population "${key}"`);
    return this.pops[i] as Pop;
  }

  /** `silentAt`: the projection is one of silent contacts, present where it says so (weight 0). */
  private wire(s: ProjSpec, wiring: Rng | null, silentAt?: (i: number, j: number) => boolean): void {
    if (this.projs.some((p) => p.key === s.key)) throw new Error(`net: duplicate projection "${s.key}"`);
    const pre = this.pop(s.pre);
    const post = this.pop(s.post);
    const slow = s.slow === true;
    if (slow && (s.inhibitory || !(this.dS > 0))) throw new Error(`net: projection "${s.key}" cannot be slow`);
    if (slow) {
      this.hasSlow = true;
      post.slowIn = true;
    }
    const off = new Int32Array(pre.n + 1);
    const targets: number[] = [];
    const weights: number[] = [];
    for (let i = 0; i < pre.n; i++) {
      for (let j = 0; j < post.n; j++) {
        if (silentAt) {
          if (!silentAt(i, j)) continue;
          targets.push(post.start + j);
          weights.push(0);
          continue;
        }
        const w = s.weight(i, j, wiring as Rng);
        if (!(w > 0)) continue;
        targets.push(post.start + j);
        weights.push(w);
      }
      off[i + 1] = targets.length;
    }
    const proj: Proj = {
      key: s.key,
      pre,
      post,
      inhibitory: s.inhibitory,
      slow,
      use: s.use,
      recoverMs: s.recoverMs,
      off,
      target: Int32Array.from(targets),
      w: Float64Array.from(weights),
      x: new Float64Array(pre.n).fill(1),
      xT: new Float64Array(pre.n),
      plastic: s.plastic,
      w0: null,
      wc: null,
      e: null,
      tagged: true,
      inOff: null,
      inSyn: null,
      sender: null,
    };
    if (s.plastic) {
      const m = targets.length;
      proj.w0 = Float64Array.from(weights);
      proj.wc = s.plastic.consolidateTauMs !== undefined && s.plastic.consolidateTauMs > 0 ? Float64Array.from(weights) : proj.w0;
      proj.e = new Float64Array(m);
      const sender = new Int32Array(m);
      const fill = new Int32Array(post.n + 1);
      for (let i = 0; i < pre.n; i++) {
        for (let q = off[i] as number; q < (off[i + 1] as number); q++) {
          sender[q] = pre.start + i;
          fill[(targets[q] as number) - post.start + 1] = (fill[(targets[q] as number) - post.start + 1] as number) + 1;
        }
      }
      for (let j = 0; j < post.n; j++) fill[j + 1] = (fill[j + 1] as number) + (fill[j] as number);
      const inOff = Int32Array.from(fill);
      const inSyn = new Int32Array(m);
      const cursor = Int32Array.from(fill.subarray(0, post.n));
      for (let q = 0; q < m; q++) {
        const j = (targets[q] as number) - post.start;
        inSyn[cursor[j] as number] = q;
        cursor[j] = (cursor[j] as number) + 1;
      }
      proj.sender = sender;
      proj.inOff = inOff;
      proj.inSyn = inSyn;
      (this.plasticByReceiver[this.popIndex.get(s.post) as number] as Proj[]).push(proj);
    }
    this.projs.push(proj);
    (this.bySender[this.popIndex.get(s.pre) as number] as Proj[]).push(proj);
  }

  /* ------------------------------ access ------------------------------ */

  /** First cell and size of a population. */
  range(key: string): { start: number; n: number } {
    const p = this.pop(key);
    return { start: p.start, n: p.n };
  }

  popSlot(key: string): number {
    const i = this.popIndex.get(key);
    if (i === undefined) throw new Error(`net: unknown population "${key}"`);
    return i;
  }

  synapses(key: string): number {
    return this.projection(key).w.length;
  }

  /** Mean weight of a plastic projection relative to how it was wired (1 = untouched). */
  meanGain(key: string): number {
    const p = this.projection(key);
    if (!p.w0 || p.w.length === 0) return 1;
    let a = 0;
    let b = 0;
    for (let s = 0; s < p.w.length; s++) {
      a += p.w[s] as number;
      b += p.w0[s] as number;
    }
    return b > 0 ? a / b : 1;
  }

  weights(key: string): Float64Array {
    return this.projection(key).w;
  }

  /** The weights a plastic projection was wired with (the same array as `weights` for a fixed one). */
  wiredWeights(key: string): Float64Array {
    const p = this.projection(key);
    return p.w0 ?? p.w;
  }

  /** Receiving cell of every synapse of a projection, in the order of `weights`. */
  targets(key: string): Int32Array {
    return this.projection(key).target;
  }

  /** Sending cell (its index within the sending population) of every synapse of a projection, in the order of `weights`. A reading; nothing changes. */
  senders(key: string): Int32Array {
    const p = this.projection(key);
    const out = new Int32Array(p.w.length);
    for (let k = 0; k + 1 < p.off.length; k++) out.fill(k, p.off[k] as number, p.off[k + 1] as number);
    return out;
  }

  has(key: string): boolean {
    return this.projs.some((q) => q.key === key);
  }

  /**
   * Marks a population as silent for now: `step` skips it, its potentials and currents stay as
   * they are. Only for a population the caller knows cannot fire (no input, drive below
   * threshold) or whose spikes nobody reads; clear its state (`resetFast`) before waking it.
   */
  setDormant(slot: number, dormant: boolean): void {
    const pop = this.pops[slot] as Pop;
    // A dormant population takes no steps: its put-off steps are taken before.
    if (dormant) this.settleRange(pop.start, pop.n);
    pop.dormant = dormant;
  }

  /** true while the population in `slot` is dormant (`setDormant`). */
  isDormant(slot: number): boolean {
    return (this.pops[slot] as Pop).dormant;
  }

  /** Forgets which synapses were active together. */
  clearEligibility(only?: ReadonlySet<string>): void {
    for (const p of this.projs) if (p.e && (!only || only.has(p.key))) p.e.fill(0);
  }

  private projection(key: string): Proj {
    const p = this.projs.find((q) => q.key === key);
    if (!p) throw new Error(`net: unknown projection "${key}"`);
    return p;
  }

  clearCounts(): void {
    this.count.fill(0);
    this.cellCount.fill(0);
  }

  /* ------------------------------ dynamics ------------------------------ */

  /** One millisecond. `third` is the level of the signal that gates the plastic synapses. */
  step(noise: Rng, third: number): void {
    this.t += 1;
    const { v, adapt, gE, gI, gS, ref, trace, bias, ext, fired, white, awake, drift, since } = this;
    const { dE, dI, dS, dTrace, tagging, hasSlow } = this;
    let nFired = 0;
    for (let p = 0; p < this.pops.length; p++) {
      const pop = this.pops[p] as Pop;
      // A dormant population neither fires nor is read: its currents are left as they are.
      if (pop.dormant) {
        this.now[p] = 0;
        continue;
      }
      const end = pop.start + pop.n;
      const adapts = pop.adaptInc !== 0;
      // The population's constants read once (the same arithmetic).
      const slowP = hasSlow && pop.slowIn;
      const leak = pop.leak;
      const refSteps = pop.refSteps;
      const adaptInc = pop.adaptInc;
      const adaptDecay = pop.adaptDecay;
      const cellCount = this.cellCount;
      let spikes = 0;
      if (pop.noise > 0) noise.gaussFill(white, pop.n);
      // In a sparse population (no noise) a cell asleep (its bit in `awake` clear: every state of it exactly
      // zero, which the update below gives back unchanged) is passed over until a spike reaches it or it is woken
      // for an outside current (`wake`): the same result, without reading its state (most of the coarse eye's squares
      // get no light). The cells awake are stepped in the same ascending order, so the spikes go out as before.
      if (pop.sparse) {
        const w0 = pop.start >>> 5;
        const w1 = (end - 1) >>> 5;
        for (let wi = w0; wi <= w1; wi++) {
          let word = awake[wi] as number;
          if (word === 0) continue;
          if (wi === w0) word &= ~0 << (pop.start & 31);
          if (wi === w1 && ((end - 1) & 31) !== 31) word &= (1 << (((end - 1) & 31) + 1)) - 1;
          while (word !== 0) {
            const low = word & -word;
            word &= word - 1;
            const b = 31 - Math.clz32(low);
            const i = (wi << 5) + b;
          if ((ref[i] as number) > 0) {
            ref[i] = (ref[i] as number) - 1;
          } else {
            let current = (ext[i] as number) + (bias[i] as number) + (gE[i] as number) - (gI[i] as number) - (adapt[i] as number);
            if (slowP) current += gS[i] as number;
            const next = (v[i] as number) + (current - (v[i] as number)) * leak;
            if (next >= 1) {
              v[i] = 0;
              ref[i] = refSteps;
              adapt[i] = (adapt[i] as number) + adaptInc;
              fired[nFired++] = i;
              cellCount[i] = (cellCount[i] as number) + 1;
              spikes += 1;
            } else {
              v[i] = next;
            }
          }
          if (adapts) adapt[i] = (adapt[i] as number) * adaptDecay;
          gE[i] = (gE[i] as number) * dE;
          gI[i] = (gI[i] as number) * dI;
          if (slowP) gS[i] = (gS[i] as number) * dS;
          // Asleep again once every state is exactly zero.
          if (v[i] === 0 && gE[i] === 0 && gI[i] === 0 && ext[i] === 0 && bias[i] === 0 && adapt[i] === 0 && ref[i] === 0 && (!slowP || gS[i] === 0)) awake[wi] = (awake[wi] as number) & ~(1 << b);
          // A cell that cannot fire before something reaches it has its steps put off (see `drift`).
          else if (ref[i] === 0 && ext[i] === 0 && bias[i] === 0 && (gI[i] as number) >= 0 && (adapt[i] as number) >= 0 && (gE[i] as number) >= 0 && (v[i] as number) < PUT_OFF_BELOW && (slowP ? (gS[i] as number) >= 0 && (gE[i] as number) + (gS[i] as number) < PUT_OFF_BELOW : gS[i] === 0 && (gE[i] as number) < PUT_OFF_BELOW)) {
            awake[wi] = (awake[wi] as number) & ~(1 << b);
            drift[wi] = (drift[wi] as number) | (1 << b);
            since[i] = this.t;
          }
          }
        }
        this.now[p] = spikes;
        this.count[p] = (this.count[p] as number) + spikes;
        continue;
      }
      for (let i = pop.start; i < end; i++) {
        if ((ref[i] as number) > 0) {
          ref[i] = (ref[i] as number) - 1;
        } else {
          let current = (ext[i] as number) + (bias[i] as number) + (gE[i] as number) - (gI[i] as number) - (adapt[i] as number);
          if (slowP) current += gS[i] as number;
          if (pop.noise > 0) current += pop.noise * (white[i - pop.start] as number);
          const next = (v[i] as number) + (current - (v[i] as number)) * leak;
          if (next >= 1) {
            v[i] = 0;
            ref[i] = refSteps;
            adapt[i] = (adapt[i] as number) + adaptInc;
            fired[nFired++] = i;
            cellCount[i] = (cellCount[i] as number) + 1;
            spikes += 1;
          } else {
            v[i] = next;
          }
        }
        // A cell that never adapts has nothing to decay (its adaptation current stays zero).
        if (adapts) adapt[i] = (adapt[i] as number) * adaptDecay;
        // The synaptic currents decay after the cell has used them; the spikes of this
        // millisecond are added below, after every cell has been stepped.
        gE[i] = (gE[i] as number) * dE;
        gI[i] = (gI[i] as number) * dI;
        if (slowP) gS[i] = (gS[i] as number) * dS;
      }
      // The activity trace only serves the marking of synapses.
      if (tagging && pop.traced) for (let i = pop.start; i < end; i++) trace[i] = (trace[i] as number) * dTrace;
      this.now[p] = spikes;
      this.count[p] = (this.count[p] as number) + spikes;
    }
    for (let f = 0; f < nFired; f++) {
      const i = fired[f] as number;
      const p = this.popOf[i] as number;
      for (const proj of this.bySender[p] as Proj[]) {
        const k = i - proj.pre.start;
        let eff = 1;
        if (proj.use > 0) {
          const x = 1 - (1 - (proj.x[k] as number)) * Math.exp(-(this.t - (proj.xT[k] as number)) / proj.recoverMs);
          eff = x;
          proj.x[k] = x - proj.use * x;
          proj.xT[k] = this.t;
        }
        const g = proj.inhibitory ? gI : proj.slow ? gS : gE;
        const e = tagging && proj.tagged ? proj.e : null;
        const to = proj.off[k + 1] as number;
        // A spike wakes the cells of a sparse population it reaches.
        if (proj.post.sparse) {
          for (let s = proj.off[k] as number; s < to; s++) {
            const j = proj.target[s] as number;
            if ((drift[j >>> 5] as number) & (1 << (j & 31))) this.settle(j);
            awake[j >>> 5] = (awake[j >>> 5] as number) | (1 << (j & 31));
          }
        }
        for (let s = proj.off[k] as number; s < to; s++) {
          const j = proj.target[s] as number;
          g[j] = (g[j] as number) + (proj.w[s] as number) * eff;
          // The receiver was active just before: the pair counts as active together.
          if (e) e[s] = (e[s] as number) + (trace[j] as number);
        }
      }
      if (!tagging) continue;
      for (const proj of this.plasticByReceiver[p] as Proj[]) {
        if (!proj.tagged) continue;
        const k = i - proj.post.start;
        const e = proj.e as Float64Array;
        const inOff = proj.inOff as Int32Array;
        const inSyn = proj.inSyn as Int32Array;
        const sender = proj.sender as Int32Array;
        const to = inOff[k + 1] as number;
        for (let q = inOff[k] as number; q < to; q++) {
          const s = inSyn[q] as number;
          e[s] = (e[s] as number) + (trace[sender[s] as number] as number);
        }
      }
    }
    if (tagging) for (let f = 0; f < nFired; f++) trace[fired[f] as number] = (trace[fired[f] as number] as number) + 1;
    if (this.learning && this.every > 0 && this.t % this.every === 0) this.learn(third, this.every);
  }

  /** Applies the three-factor rule and the drift to every plastic projection for `ms` of time. */
  private learn(third: number, ms: number): void {
    for (const proj of this.projs) {
      const pl = proj.plastic;
      if (!pl) continue;
      const e = proj.e as Float64Array;
      const w0 = proj.w0 as Float64Array;
      const wc = proj.wc as Float64Array;
      const w = proj.w;
      let factor = pl.rate * (third - pl.baseline);
      if (pl.mods) for (const g of pl.mods) factor += g.rate * ((this.mod[g.slot] as number) - g.baseline);
      const eDecay = Math.exp(-ms / pl.eligTauMs);
      const drift = 1 - Math.exp(-ms / pl.driftTauMs);
      const cons = wc !== w0 ? 1 - Math.exp(-ms / (pl.consolidateTauMs as number)) : 0;
      // Read once per projection, not per synapse (the same bounds as topOf).
      const maxGain = pl.maxGain;
      const capAbs = pl.capAbs;
      const minGain = pl.minGain ?? 0;
      for (let s = 0; s < w.length; s++) {
        let ws = w[s] as number;
        const es = e[s] as number;
        if (es !== 0) {
          ws += factor * es;
          e[s] = es * eDecay < ELIG_FLOOR ? 0 : es * eDecay;
        }
        ws += ((wc[s] as number) - ws) * drift;
        const w0s = w0[s] as number;
        const rel = w0s * maxGain;
        const top = capAbs !== undefined && capAbs > rel ? capAbs : rel;
        const bottom = w0s * minGain;
        w[s] = ws < bottom ? bottom : ws > top ? top : ws;
        if (cons !== 0) wc[s] = (wc[s] as number) + ((w[s] as number) - (wc[s] as number)) * cons;
      }
      if (pl.scaleTotal) {
        proj.sinceScaleMs = (proj.sinceScaleMs ?? 0) + ms;
        if (proj.sinceScaleMs >= pl.scaleTotal) {
          proj.sinceScaleMs = 0;
          this.scale(proj);
        }
      }
    }
  }

  /** Scales the synapses onto every receiving cell of `proj` down to their wired total where they have grown past it. */
  private scale(proj: Proj): void {
    const inOff = proj.inOff as Int32Array;
    const inSyn = proj.inSyn as Int32Array;
    const w = proj.w;
    const w0 = proj.w0 as Float64Array;
    const cells = inOff.length - 1;
    if (!proj.inTotal0) {
      const t0 = new Float64Array(cells);
      for (let k = 0; k < cells; k++) for (let q = inOff[k] as number; q < (inOff[k + 1] as number); q++) t0[k] = (t0[k] as number) + (w0[inSyn[q] as number] as number);
      proj.inTotal0 = t0;
    }
    const t0 = proj.inTotal0;
    const bottomGain = proj.plastic?.minGain ?? 0;
    for (let k = 0; k < cells; k++) {
      const from = inOff[k] as number;
      const to = inOff[k + 1] as number;
      let total = 0;
      for (let q = from; q < to; q++) total += w[inSyn[q] as number] as number;
      const cap = t0[k] as number;
      if (!(total > cap) || total <= 0) continue;
      const f = cap / total;
      for (let q = from; q < to; q++) {
        const s = inSyn[q] as number;
        const bottom = (w0[s] as number) * bottomGain;
        const v = (w[s] as number) * f;
        w[s] = v < bottom ? bottom : v;
      }
    }
  }

  /**
   * A burst (factor > 0) or a pause (factor < 0) of the third signal, applied at once: every
   * plastic synapse changes by rate * factor * its eligibility. `only`: the projections this
   * signal reaches (by key; all plastic ones when absent).
   */
  reinforce(factor: number, only?: (key: string) => boolean): void {
    if (factor === 0) return;
    for (const proj of this.projs) {
      const pl = proj.plastic;
      if (!pl) continue;
      if (only && !only(proj.key)) continue;
      const e = proj.e as Float64Array;
      const w0 = proj.w0 as Float64Array;
      const w = proj.w;
      const k = pl.rate * factor;
      for (let s = 0; s < w.length; s++) {
        const es = e[s] as number;
        if (es === 0) continue;
        const ws = (w[s] as number) + k * es;
        const top = topOf(pl, w0[s] as number);
        const bottom = (w0[s] as number) * (pl.minGain ?? 0);
        w[s] = ws < bottom ? bottom : ws > top ? top : ws;
      }
    }
  }

  /**
   * An instructive signal that reaches each receiving cell on its own (22 Dec 2026): every plastic
   * synapse of the projection `key` changes by rate * factor(receiver) * its eligibility, within
   * the same bounds as `reinforce`. As a plateau in one cell potentiates the inputs that were
   * active with it and leaves its neighbours' alone (Bittner et al. 2017). `factor` is read once
   * per receiving cell, by its index in the net.
   */
  teach(key: string, factor: (cell: number) => number): void {
    for (const proj of this.projs) {
      const pl = proj.plastic;
      if (!pl || proj.key !== key) continue;
      const e = proj.e as Float64Array;
      const w0 = proj.w0 as Float64Array;
      const w = proj.w;
      for (let s = 0; s < w.length; s++) {
        const es = e[s] as number;
        if (es === 0) continue;
        const k = factor(proj.target[s] as number);
        if (k === 0) continue;
        const ws = (w[s] as number) + pl.rate * k * es;
        const top = topOf(pl, w0[s] as number);
        const bottom = (w0[s] as number) * (pl.minGain ?? 0);
        w[s] = ws < bottom ? bottom : ws > top ? top : ws;
      }
    }
  }

  /** Clears the momentary state of one population (before it is woken from being dormant). */
  resetPop(slot: number): void {
    const pop = this.pops[slot] as Pop;
    const end = pop.start + pop.n;
    this.v.fill(0, pop.start, end);
    this.adapt.fill(0, pop.start, end);
    this.gE.fill(0, pop.start, end);
    this.gI.fill(0, pop.start, end);
    this.gS.fill(0, pop.start, end);
    this.ref.fill(0, pop.start, end);
    this.trace.fill(0, pop.start, end);
    this.dropDrift(pop.start, pop.n);
  }

  /** Forgets the put-off steps of cells whose state is replaced. */
  private dropDrift(start: number, n: number): void {
    for (let i = start; i < start + n; i++) {
      const wi = i >>> 5;
      const bit = 1 << (i & 31);
      if ((this.drift[wi] as number) & bit) {
        this.drift[wi] = (this.drift[wi] as number) & ~bit;
        this.awake[wi] = (this.awake[wi] as number) | bit;
      }
    }
  }

  /** Clears the momentary state (potentials, currents, refractoriness, activity traces). */
  resetFast(): void {
    this.v.fill(0);
    this.adapt.fill(0);
    this.gE.fill(0);
    this.gI.fill(0);
    this.gS.fill(0);
    this.ref.fill(0);
    this.trace.fill(0);
  }

  /**
   * Time passing without activity (the senses were closed): potentials and currents decay,
   * eligibility fades unused, depressed synapses recover, weights drift home.
   */
  relax(ms: number): void {
    if (!(ms > 0)) return;
    this.settleAll();
    for (const pop of this.pops) {
      const dv = Math.exp(-ms / pop.tauMs);
      const da = pop.adaptTauMs > 0 ? Math.exp(-ms / pop.adaptTauMs) : 0;
      for (let i = pop.start; i < pop.start + pop.n; i++) {
        this.v[i] = (this.v[i] as number) * dv;
        this.adapt[i] = (this.adapt[i] as number) * da;
        this.ref[i] = Math.max(0, (this.ref[i] as number) - Math.round(ms));
      }
    }
    const dE = Math.pow(this.dE, ms);
    const dI = Math.pow(this.dI, ms);
    const dS = Math.pow(this.dS, ms);
    const dTrace = Math.pow(this.dTrace, ms);
    for (let i = 0; i < this.size; i++) {
      this.gE[i] = (this.gE[i] as number) * dE;
      this.gI[i] = (this.gI[i] as number) * dI;
      this.gS[i] = (this.gS[i] as number) * dS;
      this.trace[i] = (this.trace[i] as number) * dTrace;
    }
    for (const proj of this.projs) {
      const pl = proj.plastic;
      if (!pl) continue;
      const e = proj.e as Float64Array;
      const w0 = proj.w0 as Float64Array;
      const wc = proj.wc as Float64Array;
      const eDecay = Math.exp(-ms / pl.eligTauMs);
      if (wc === w0) {
        const drift = 1 - Math.exp(-ms / pl.driftTauMs);
        for (let s = 0; s < e.length; s++) {
          e[s] = (e[s] as number) * eDecay < ELIG_FLOOR ? 0 : (e[s] as number) * eDecay;
          proj.w[s] = (proj.w[s] as number) + ((w0[s] as number) - (proj.w[s] as number)) * drift;
        }
        continue;
      }
      // Weight and consolidated value relax together (two coupled first-order processes): the
      // pair is solved exactly for the gap, since without activity nothing else moves them.
      const a = 1 / pl.driftTauMs;
      const b = 1 / (pl.consolidateTauMs as number);
      const keep = Math.exp(-(a + b) * ms);
      for (let s = 0; s < e.length; s++) {
        e[s] = (e[s] as number) * eDecay < ELIG_FLOOR ? 0 : (e[s] as number) * eDecay;
        const ws = proj.w[s] as number;
        const cs = wc[s] as number;
        // The weighted mean (b*w + a*c)/(a+b) stays; the gap w - c shrinks by `keep`.
        const mean = (b * ws + a * cs) / (a + b);
        const gap = (ws - cs) * keep;
        proj.w[s] = mean + (a / (a + b)) * gap;
        wc[s] = mean - (b / (a + b)) * gap;
      }
    }
    this.t += Math.round(ms);
  }

  /* ------------------------------ save and load ------------------------------ */

  /**
   * The learned weights of the plastic projections. Everything else is either implied by the
   * seed (the wiring) or momentary (potentials, currents, tired synapses).
   */
  exportWeights(): Record<string, number[]> {
    const out: Record<string, number[]> = {};
    for (const p of this.projs) {
      if (!p.plastic) continue;
      out[p.key] = Array.from(p.w);
      if (p.wc && p.wc !== p.w0) out[`${p.key}@c`] = Array.from(p.wc);
    }
    return out;
  }

  /** Loads learned weights; false (and nothing changed) when they do not fit this wiring. */
  /**
   * `grownLater` names plastic projections that a save may not know yet (parts of the brain
   * added after that save was written): absent, they keep the weights they were wired with. So
   * do silent contacts (`<key>+`) and consolidated values (`<key>@c`) a save does not have:
   * those start at the wired weights.
   */
  importWeights(saved: Record<string, number[]> | null | undefined, grownLater: readonly string[] = []): boolean {
    if (!saved || typeof saved !== 'object') return false;
    for (const p of this.projs) {
      if (!p.plastic) continue;
      const w = saved[p.key];
      if (w === undefined && (grownLater.includes(p.key) || p.key.endsWith('+'))) continue;
      if (!fitsArray(w, p.w.length)) return false;
      const c = saved[`${p.key}@c`];
      if (c !== undefined && p.wc !== p.w0 && !fitsArray(c, p.w.length)) return false;
    }
    for (const p of this.projs) {
      if (!p.plastic) continue;
      if (saved[p.key] !== undefined) p.w.set(saved[p.key] as number[]);
      const c = saved[`${p.key}@c`];
      if (p.wc && p.wc !== p.w0) p.wc.set(c !== undefined ? c : (p.w0 as Float64Array));
    }
    return true;
  }

  /**
   * The momentary state: potentials, currents, adaptation, refractory steps, activity traces,
   * modulator levels, the eligibility of every synapse and the resources of depressing ones.
   * Only a network that is saved in the middle of what it does needs it (the motor circuit while
   * it carries out an action); the others start rested.
   */
  /**
   * The momentary state of the cells of one population: membrane, adaptation, synaptic currents and
   * refractory time, one array each. For a circuit whose cells keep a state across saves (a
   * generator that fires by itself); the synapses' own state is not included.
   */
  exportCells(key: string): number[][] {
    const { start, n } = this.range(key);
    this.settleRange(start, n);
    return [this.v, this.adapt, this.gE, this.gI, this.gS, this.ref].map((a) => Array.from(a.subarray(start, start + n)));
  }

  /** Loads what `exportCells` gave; false (and nothing changed) when it does not fit the population. */
  importCells(key: string, saved: unknown): boolean {
    const { start, n } = this.range(key);
    const arrays = [this.v, this.adapt, this.gE, this.gI, this.gS, this.ref];
    if (!Array.isArray(saved) || saved.length !== arrays.length || !saved.every((a) => finiteArray(a, n))) return false;
    this.dropDrift(start, n);
    arrays.forEach((a, i) => a.set(saved[i] as number[], start));
    this.wake(start, n);
    this.slowFromState();
    return true;
  }

  exportLive(): NetLive {
    if (this.learnerTracesOnly) throw new Error('net: the momentary state of a net without all its traces is not saved');
    this.settleAll();
    const proj: Record<string, number[][]> = {};
    for (const p of this.projs) {
      const parts: number[][] = [p.e ? Array.from(p.e) : []];
      if (p.use > 0) parts.push(Array.from(p.x), Array.from(p.xT));
      proj[p.key] = parts;
    }
    return {
      t: this.t,
      v: Array.from(this.v),
      adapt: Array.from(this.adapt),
      gE: Array.from(this.gE),
      gI: Array.from(this.gI),
      gS: Array.from(this.gS),
      ref: Array.from(this.ref),
      trace: Array.from(this.trace),
      mod: Array.from(this.mod),
      proj,
    };
  }

  /** A population whose loaded slow current is not all zero has it stepped from now on. */
  private slowFromState(): void {
    for (const pop of this.pops) {
      if (pop.slowIn) continue;
      for (let i = pop.start; i < pop.start + pop.n; i++) {
        if (this.gS[i] !== 0) {
          pop.slowIn = true;
          break;
        }
      }
    }
  }

  /** Loads a momentary state; false (and nothing changed) when it does not fit this network. */
  importLive(saved: NetLive | null | undefined): boolean {
    if (!saved || typeof saved !== 'object' || typeof saved.t !== 'number' || !Number.isFinite(saved.t)) return false;
    const n = this.size;
    for (const k of ['v', 'adapt', 'gE', 'gI', 'gS', 'ref', 'trace'] as const) if (!finiteArray(saved[k], n)) return false;
    if (!finiteArray(saved.mod, MOD_SLOTS) || !saved.proj || typeof saved.proj !== 'object') return false;
    for (const p of this.projs) {
      const parts = saved.proj[p.key];
      if (!Array.isArray(parts) || !finiteArray(parts[0], p.e ? p.e.length : 0)) return false;
      if (p.use > 0 && (!finiteArray(parts[1], p.x.length) || !finiteArray(parts[2], p.xT.length))) return false;
    }
    this.t = saved.t;
    this.awake.fill(0xffffffff);
    this.drift.fill(0);
    this.v.set(saved.v);
    this.adapt.set(saved.adapt);
    this.gE.set(saved.gE);
    this.gI.set(saved.gI);
    this.gS.set(saved.gS);
    this.ref.set(saved.ref);
    this.trace.set(saved.trace);
    this.mod.set(saved.mod);
    this.slowFromState();
    for (const p of this.projs) {
      const parts = saved.proj[p.key] as number[][];
      if (p.e) p.e.set(parts[0] as number[]);
      if (p.use > 0) {
        p.x.set(parts[1] as number[]);
        p.xT.set(parts[2] as number[]);
      }
    }
    return true;
  }
}

function finiteArray(w: unknown, n: number): w is number[] {
  return Array.isArray(w) && w.length === n && w.every((x) => typeof x === 'number' && Number.isFinite(x));
}

function fitsArray(w: unknown, n: number): w is number[] {
  return Array.isArray(w) && w.length === n && w.every((x) => typeof x === 'number' && Number.isFinite(x) && x >= 0);
}
