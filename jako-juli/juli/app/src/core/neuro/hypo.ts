/**
 * The bird's neural brain, the hypothalamus of reproduction (added 11 Dec 2026).
 *
 * As in the other circuits, what is written here is anatomy. Whether the ovary is driven, and
 * when the surge that releases the egg comes, is decided by the firing of the cells.
 *
 *   PHO   the long-day cells: the deep-brain photoreceptors and the thyroid-hormone switch of
 *         the mediobasal hypothalamus (T3 in the body model) fire with the length of the day
 *   MATE  cells that fire with the nearness of another bird (the eyes, world/sight.ts)
 *   CAV   cells that fire while the bird is inside a cavity (the nest hollow)
 *   TCH   cells that fire with body contact with another bird (skin)
 *   POM   cells of the medial preoptic nucleus. Oestradiol makes them excitable (steroid-sensitive
 *         cells): a female whose follicles are growing answers more to her mate and her cavity
 *   PR    cells that fire with progesterone (from a follicle whose yolk is complete)
 *   PRS   inhibitory cells that fire with prolactin
 *   BRO   touch cells of the brood patch: they fire while the bare skin lies on eggs
 *   GNIH  inhibitory cells (gonadotropin-inhibitory hormone) driven by stress hormone and by
 *         darkness (melatonin)
 *   GNRH  the GnRH-I cells. Their firing is what the pituitary answers with LH and FSH. At
 *         hatching they are not excitable enough to fire on anything but progesterone; their
 *         own excitability grows with the maturity of the axis (puberty, years)
 *   VIP   the cells whose firing drives prolactin
 *
 * Wired at hatching and fixed (this part of the brain does not learn here): PHO, POM and PR
 * excite GNRH; GNIH and PRS hold GNRH back; MATE, CAV and TCH excite POM; POM, PHO and BRO
 * excite VIP. Nothing is wired that says "lay now" or "stop now": the ovary is driven when the
 * cells fire enough; the surge comes when a complete follicle's progesterone drives GNRH past
 * what LH needs for it; a clutch ends when eggs under the brood patch raise prolactin, which
 * holds GNRH back until the follicles stall.
 *
 * One episode per slow step of the body: the momentary state is cleared, the cells warm up for a
 * moment under the present inputs, then their spikes are counted. Only the stream of the noise
 * carries over.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

const N = P('hypo.cells');
const COUNT_MS = P('hypo.episodeMs');
const WARM_MS = P('hypo.warmMs');
const NOISE = P('hypo.cellNoise');
const EVERY_S = P('hypo.everyS');
const FULL_I = P('hypo.fullCurrent');
const SENSE_MAX = P('dec.senseMaxCurrent');
const SENSE_SPREAD = P('dec.senseSpread');

/** Firing rate (per ms) of a cell held at a constant current; 0 at or below threshold. */
function lifRate(current: number, tauMs: number, refMs: number): number {
  return current > 1 ? 1 / (tauMs * Math.log(current / (current - 1)) + refMs) : 0;
}

/** The constant current at which a cell fires at `rate` per ms (inverse of `lifRate`). */
function currentFor(rate: number, tauMs: number, refMs: number): number {
  if (!(rate > 0)) return 0;
  const free = 1 / rate - refMs;
  return free > 0 ? 1 / (1 - Math.exp(-free / tauMs)) : Number.POSITIVE_INFINITY;
}

/** What the hypothalamus is told in one episode; all 0..1. */
export interface HypoInput {
  /** Maturity of the axis (body model). */
  maturity: number;
  /** Long-day state (T3). */
  t3: number;
  /** Oestradiol above the non-breeding level. */
  e2: number;
  /** Progesterone. */
  p4: number;
  /** Prolactin. */
  prl: number;
  /** Stress hormone. */
  stress: number;
  /** Darkness. */
  dark: number;
  /** Nearness of another bird. */
  mateNear: number;
  /** Inside a cavity. */
  cavity: number;
  /** Eggs under the brood patch. */
  brood: number;
}

/** Firing of the output cells, 0..1 of their full rate. */
export interface HypoOutput {
  gnrh: number;
  vip: number;
  pom: number;
}

export interface HypoState {
  rng: number[];
  /** Seconds of body time since the last episode. */
  accS: number;
}

/** Sense cells driven at a rate (TCH is not: it hears only the skin, below). */
const SENSES = ['PHO', 'MATE', 'CAV', 'PR', 'PRS', 'BRO'] as const;
type Sense = (typeof SENSES)[number];

export class HypoCircuit {
  readonly net: Net;
  private readonly rng: Rng;
  private readonly sense: Record<Sense, number>;
  private readonly gnrh: { start: number; slot: number };
  private readonly vip: { start: number; slot: number };
  private readonly pom: { start: number; slot: number };
  private readonly gnih: { start: number };
  private readonly senseTau: number;
  private readonly ref: number;
  private readonly senseFull: number;
  private readonly outFull: number;
  private readonly synapseCount: number;
  /** The last episode's output, for the panel and the log. */
  last: HypoOutput = { gnrh: 0, vip: 0, pom: 0 };
  private accS = 0;

  constructor(seed: number, saved: HypoState | null) {
    const ref = P('nx.refMs');
    const senseTau = P('dec.senseTauMs');
    const cellTau = P('nx.cellTauMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    this.ref = ref;
    this.senseTau = senseTau;
    const sense = (key: string): PopSpec => ({ key, n: N, tauMs: senseTau, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: SENSE_SPREAD });
    const cell = (key: string): PopSpec => ({ key, n: N, tauMs: cellTau, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise: NOISE, biasSpread: SENSE_SPREAD });
    // The skin of the vent: mechanoreceptors that adapt as they fire (an adaptation current), and the
    // relay cells (TCH) they reach through synapses that tire with use.
    // Their individual differences are drawn from a seed of their own after the net is built, so that
    // every other cell and synapse draws the same wiring as before the skin was grown.
    const skin: PopSpec = { key: 'VMR', n: N, tauMs: senseTau, refMs: ref, adaptInc: P('hypo.skin.adaptInc'), adaptTauMs: P('hypo.skin.adaptTauMs'), noise: 0, biasSpread: 0 };
    const pops: PopSpec[] = [sense('PHO'), sense('MATE'), sense('CAV'), sense('TCH'), sense('PR'), sense('PRS'), sense('BRO'), cell('POM'), cell('GNIH'), cell('GNRH'), cell('VIP'), skin];
    this.senseFull = lifRate(SENSE_MAX, senseTau, ref);
    this.outFull = lifRate(FULL_I, cellTau, ref);
    // A fully active group delivers its coefficient as a steady current to each target cell.
    const per = (pre: string, inhibitory: boolean): number =>
      (1 - Math.exp(-1 / (inhibitory ? inhTau : excTau))) / (N * (([...SENSES, 'VMR', 'TCH'] as readonly string[]).includes(pre) ? this.senseFull : this.outFull));
    const jitter = 0.2;
    const all = (key: string, pre: string, post: string, coef: number, inhibitory = false): ProjSpec => {
      const w = coef * per(pre, inhibitory);
      return { key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight: (_i, _j, wiring) => w * (1 + jitter * (2 * wiring.next() - 1)) };
    };
    const projs: ProjSpec[] = [
      all('PHO>GNRH', 'PHO', 'GNRH', P('hypo.w.photo')),
      all('PHO>VIP', 'PHO', 'VIP', P('hypo.w.photoVip')),
      all('MATE>POM', 'MATE', 'POM', P('hypo.w.mate')),
      all('CAV>POM', 'CAV', 'POM', P('hypo.w.cavity')),
      all('TCH>POM', 'TCH', 'POM', P('hypo.w.touch')),
      all('POM>GNRH', 'POM', 'GNRH', P('hypo.w.pomGnrh')),
      all('POM>VIP', 'POM', 'VIP', P('hypo.w.pomVip')),
      all('PR>GNRH', 'PR', 'GNRH', P('hypo.w.p4')),
      all('GNIH>GNRH', 'GNIH', 'GNRH', P('hypo.w.gnih'), true),
      all('PRS>GNRH', 'PRS', 'GNRH', P('hypo.w.prl'), true),
      all('BRO>VIP', 'BRO', 'VIP', P('hypo.w.brood')),
      // Last, so that the wiring drawn for the projections above stays what it was before the skin.
      { ...all('VMR>TCH', 'VMR', 'TCH', P('hypo.w.skin')), use: P('hypo.skin.use'), recoverMs: P('hypo.skin.recoverMs') },
    ];
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'hypo-wiring')), {
      excTauMs: excTau,
      inhTauMs: inhTau,
      traceTauMs: P('nx.traceTauMs'),
      plasticEveryMs: 0,
    });
    this.net.tagging = false;
    const skinCells = this.net.range('VMR');
    const skinWiring = new Rng(deriveSeed(seed, 'hypo-skin'));
    for (let i = skinCells.start; i < skinCells.start + skinCells.n; i++) this.net.bias[i] = skinWiring.uniform(-SENSE_SPREAD, SENSE_SPREAD);
    const at = (key: string) => ({ start: this.net.range(key).start, slot: this.net.popSlot(key) });
    this.sense = Object.fromEntries(SENSES.map((k) => [k, this.net.range(k).start])) as Record<Sense, number>;
    this.gnrh = at('GNRH');
    this.vip = at('VIP');
    this.pom = at('POM');
    this.gnih = { start: this.net.range('GNIH').start };
    this.synapseCount = projs.reduce((s, p) => s + this.net.synapses(p.key), 0);
    this.rng = new Rng(saved && Array.isArray(saved.rng) && saved.rng.length > 0 ? saved.rng : deriveSeed(seed, 'hypo-noise'));
    // A loaded brain is due at once: the levels it wrote are kept in the body, its last firing is not.
    this.accS = saved && Number.isFinite(saved.accS) ? saved.accS : EVERY_S;
  }

  /** Counts body time; true when an episode is due (then the count starts again). */
  due(dtS: number): boolean {
    if (dtS > 0) this.accS += dtS;
    if (this.accS < EVERY_S) return false;
    this.accS = 0;
    return true;
  }

  get synapses(): number {
    return this.synapseCount;
  }

  /** Current that makes a sense cell fire at `level` of its full rate (linear rate code). */
  private senseCurrent(level: number): number {
    const l = Math.min(1, Math.max(0, Number.isFinite(level) ? level : 0));
    return Math.min(SENSE_MAX, currentFor(l * this.senseFull, this.senseTau, this.ref));
  }

  private fill(start: number, current: number): void {
    this.net.ext.fill(current, start, start + N);
  }

  /** One episode: the firing of GNRH, VIP and POM under these inputs (the skin untouched). */
  episode(input: HypoInput): HypoOutput {
    const net = this.net;
    this.inputs(input, 0);
    net.resetFast();
    for (let t = 0; t < WARM_MS; t++) net.step(this.rng, 0);
    return this.measure(COUNT_MS);
  }

  /**
   * The vent's skin pressed for `pressMs` (a contact as it goes on), `sinceMs` after the circuit
   * last ran: in between, its cells' adaptation and the tired synapses recover as the time allows
   * (nothing is reset). The firing over the press is the output.
   */
  feel(input: HypoInput, pressMs: number, sinceMs: number): HypoOutput {
    const net = this.net;
    if (Number.isFinite(sinceMs)) net.relax(Math.max(0, sinceMs));
    else net.resetFast();
    this.inputs(input, P('hypo.skin.pressCurrent'));
    return this.measure(Math.max(1, Math.round(pressMs)));
  }

  /** Spike counts over `ms` steps of the net as it stands, as levels. */
  private measure(ms: number): HypoOutput {
    const net = this.net;
    net.clearCounts();
    for (let t = 0; t < ms; t++) net.step(this.rng, 0);
    const level = (slot: number) => Math.min(1, (net.count[slot] as number) / (N * ms * this.outFull));
    this.last = { gnrh: level(this.gnrh.slot), vip: level(this.vip.slot), pom: level(this.pom.slot) };
    return this.last;
  }

  /** Firing of the skin's receptors and of the relay cells over the last measure, 0..1 of a sense cell's full rate. */
  skinLevels(ms: number): { receptors: number; relay: number } {
    const n = (key: string) => (this.net.count[this.net.popSlot(key)] as number) / (N * Math.max(1, ms) * this.senseFull);
    return { receptors: n('VMR'), relay: n('TCH') };
  }

  private inputs(input: HypoInput, press: number): void {
    const c = (x: number) => Math.min(1, Math.max(0, Number.isFinite(x) ? x : 0));
    this.fill(this.net.range('VMR').start, press);
    this.fill(this.net.range('TCH').start, 0);
    this.fill(this.sense.PHO, this.senseCurrent(input.t3));
    this.fill(this.sense.MATE, this.senseCurrent(input.mateNear));
    this.fill(this.sense.CAV, this.senseCurrent(input.cavity));
    this.fill(this.sense.PR, this.senseCurrent(input.p4));
    this.fill(this.sense.PRS, this.senseCurrent(input.prl));
    this.fill(this.sense.BRO, this.senseCurrent(input.brood));
    this.fill(this.pom.start, P('hypo.pomBase') + P('hypo.pomE2') * c(input.e2));
    this.fill(this.gnih.start, P('hypo.gnihBase') + P('hypo.gnihStress') * c(input.stress) + P('hypo.gnihDark') * c(input.dark));
    this.fill(this.gnrh.start, P('hypo.gnrhMatureDrive') * c(input.maturity));
    this.fill(this.vip.start, P('hypo.vipBase'));
  }

  exportState(): HypoState {
    return { rng: this.rng.getState(), accS: this.accS };
  }
}
