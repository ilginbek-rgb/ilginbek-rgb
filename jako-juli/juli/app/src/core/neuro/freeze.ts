/**
 * What keeps a frightened bird still (24 Dec 2026). Until then the code drew the length of the freeze
 * by lot, 3 to 7 s, whatever the bird felt.
 *
 *   SF   cells that feel the fear: driven by the level of the significance transmitter that a startle
 *        releases (neuro/circuit.ts, SAL), which fades by itself
 *   FZ   cells that hold the bird still. They keep each other firing; the fear cells and the body's
 *        stress drive them, and at rest they are silent
 *
 * The bird stays frozen for as long as FZ fires and moves again when it has fallen silent. No length
 * is written anywhere: it follows from how much fear is left when the freeze begins (a bird that fled
 * first has less left than one that stayed), from the stress of the body, from a new fright in the
 * meantime, and from the slow background input of the cells.
 *
 * That background input is read from the bird's seed and the time, so nothing of this circuit has to
 * be saved. No freezing time of a parrot was found (two searches, 24 Dec 2026); the cells, the wiring
 * and every value are this program's own.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

const N = P('freeze.cells');
const EPISODE_MS = P('freeze.episodeMs');
const SENSE_BASE = P('freeze.senseBase');
const SENSE_GAIN = P('freeze.senseGain');
const W_FEAR = P('freeze.w.fear');
const W_STRESS = P('freeze.w.stress');
const REST = P('freeze.rest');
const WANDER = P('freeze.wander');
const WANDER_MS = P('freeze.wanderTauS') * 1000;
const BOUND = P('freeze.boundSpikes');
const SENSE_MAX = P('dec.senseMaxCurrent');
const SENSE_TAU = P('dec.senseTauMs');
const START_RAMP = P('nx.startRamp');
const REF = P('nx.refMs');

const clamp01 = (x: number): number => (x > 0 ? Math.min(1, x) : 0);

export class FreezeCircuit {
  readonly net: Net;
  private readonly still = new Rng(0);
  private readonly sf: number;
  private readonly fz: number;
  private readonly fzSlot: number;

  constructor(private readonly seed: number) {
    const excTau = P('nx.excTauMs');
    const plain = (key: string, tauMs: number): PopSpec => ({ key, n: N, tauMs, refMs: REF, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0 });
    // One unit: the current a fully active group of fear cells passes on.
    const full = 1 / (REF + SENSE_TAU * Math.log(SENSE_MAX / (SENSE_MAX - 1)));
    const perExc = (1 - Math.exp(-1 / excTau)) / (N * full);
    const jitter = P('dec.wiringJitter');
    const fixed = (key: string, pre: string, post: string, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory: false, use: 0, recoverMs: 1, plastic: null, weight });
    const projs: ProjSpec[] = [
      fixed('SF>FZ', 'SF', 'FZ', (_i, _j, r) => W_FEAR * perExc * r.uniform(1 - jitter, 1 + jitter)),
      fixed('FZ>self', 'FZ', 'FZ', (i, j) => (i !== j ? P('dec.w.self') : 0)),
    ];
    this.net = new Net([plain('SF', SENSE_TAU), plain('FZ', P('dec.channelTauMs'))], projs, new Rng(deriveSeed(seed, 'freeze-wiring')), { excTauMs: excTau, inhTauMs: P('nx.inhTauMs'), traceTauMs: P('nx.traceTauMs'), plasticEveryMs: 0 });
    this.net.tagging = false;
    this.sf = this.net.range('SF').start;
    this.fz = this.net.range('FZ').start;
    this.fzSlot = this.net.popSlot('FZ');
  }

  /** The cells are firing (the bird is frozen): do they still fire? `fear` and `stress` 0..1. */
  holds(simTimeMs: number, fear: number, stress: number): boolean {
    const net = this.net;
    net.resetFast();
    net.ext.fill(0);
    const felt = Math.min(SENSE_MAX, SENSE_BASE + SENSE_GAIN * clamp01(fear));
    const own = REST + W_STRESS * clamp01(stress) + WANDER * this.background(simTimeMs);
    for (let i = 0; i < N; i++) {
      net.ext[this.sf + i] = felt;
      net.ext[this.fz + i] = own;
      net.v[this.sf + i] = (START_RAMP * (i + 0.5)) / N;
      net.v[this.fz + i] = (START_RAMP * (i + 0.5)) / N;
    }
    let fired = 0;
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.still, 0);
      if (2 * t >= EPISODE_MS) fired += net.now[this.fzSlot] as number;
    }
    return fired >= BOUND;
  }

  /** The slow background input of FZ now, of standard deviation 1: it runs smoothly from one level to the next. */
  private background(simTimeMs: number): number {
    const at = simTimeMs / WANDER_MS;
    const k = Math.floor(at);
    const f = at - k;
    const level = (i: number): number => new Rng(deriveSeed(this.seed, `freeze-noise-${i}`)).normal(0, 1);
    return ((1 - f) * level(k) + f * level(k + 1)) / Math.hypot(1 - f, f);
  }
}
