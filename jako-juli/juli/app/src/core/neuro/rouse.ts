/**
 * Rousing and tail wagging (23 Dec 2026): when the bird shakes its whole plumage out, and when it
 * wags its tail. Until then the code drew lots at a fixed rate, and every preening bout ended in a
 * rouse.
 *
 *   dishevel   body, not brain (bio/plumage.ts): how far the feathers of the body and of the tail
 *              are pushed out of place. Flying, sleeping with the head tucked and stretching a wing
 *              push them; a beak stroke, a rouse and a tail wag put them back
 *   SB ST      cells that feel how far the body feathers (on the whole) and the tail feathers are out
 *              of place
 *   GR         cells that set off the rouse (from SB, and a little from ST: a rouse shakes the tail too)
 *   GW         cells that set off the tail wag (from ST)
 *   GI         the pool through which the two hold each other back
 *
 * The movement whose group wins a race moves the body; two groups that fire alike hold each other
 * and neither moves. An aroused bird, or one busy with its food or on its way, holds both back.
 * Illness reaches them only through what the bird does: a sick bird rests, flies little, and its
 * feathers are pushed out of place less. No order of movements is written here, and none follows
 * preening by rule.
 *
 * What it rests on (read 23 Dec 2026): Brown & Fedde 1993, J Exp Biol 179:13-30 (abstract only):
 * receptors of the covert feathers fire the faster the further the feather is raised. Necker 1985,
 * J Comp Physiol A 156:391-394 (title only): a slowly adapting receptor with the filoplumes.
 * Hailman & Baylis 1991, J Field Ornithol 62:226-229 (search summary only): mallards wag their tails
 * after most flights, on land as on water. McKinney 1965, Behaviour 25:120-220 (search summary
 * only): ducks shake after alighting. No rate of rousing or tail wagging in a parrot was found. The
 * cells are this program's own.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

const N = P('rouse.cells');
const N_INH = 3;
const ASK_MS = P('rouse.askS') * 1000;
const EPISODE_MS = P('rouse.episodeMs');
const SENSE_BASE = P('rouse.senseBase');
const SENSE_GAIN = P('rouse.senseGain');
const TAIL_GAIN = P('rouse.tailSenseGain');
const REST = P('rouse.rest');
const ALARM = P('rouse.alarm');
const BUSY = P('rouse.busy');
const WANDER = P('rouse.wander');
const WANDER_MS = P('rouse.wanderTauS') * 1000;
const BOUND = P('rouse.boundSpikes');
const RUN_FROM = P('rouse.runFrom');
const W_BODY = P('rouse.w.body');
const W_TAIL_BODY = P('rouse.w.tailBody');
const W_TAIL = P('rouse.w.tail');
const SENSE_MAX = P('dec.senseMaxCurrent');
const START_RAMP = P('nx.startRamp');
const SENSE_TAU = P('dec.senseTauMs');
const REF = P('nx.refMs');

/** What moves: the whole plumage, or the tail. */
export type Shake = 'rouse' | 'wag';
const SENSES = ['SB', 'ST'] as const;
const GROUPS = ['GR', 'GW'] as const;

export interface RouseState {
  rng: number[];
  /** The slow background input of GR and GW. */
  noise: [number, number];
  /** When it last raced (null: never). */
  askedMs: number | null;
}

const lifRate = (current: number, tauMs: number, refMs: number): number =>
  current > 1 ? 1 / (refMs + tauMs * Math.log(current / (current - 1))) : 0;
const senseCurrent = (x: number, gain: number): number => Math.min(SENSE_MAX, SENSE_BASE + gain * x);
/** How active a group of sense cells is at `current`, as a share of full firing. */
const feltAt = (current: number): number => lifRate(current, SENSE_TAU, REF) / lifRate(SENSE_MAX, SENSE_TAU, REF);

export class RouseCircuit {
  readonly net: Net;
  private readonly rng: Rng;
  private readonly senseAt: number[];
  private readonly groups: { start: number; slot: number }[];
  private readonly noise: [number, number] = [0, 0];
  private askedMs = Number.NaN;

  constructor(seed: number, saved: RouseState | null) {
    const cellTau = P('dec.channelTauMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number): PopSpec => ({ key, n, tauMs, refMs: REF, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0 });
    const pops: PopSpec[] = [...SENSES.map((k) => plain(k, N, SENSE_TAU)), ...GROUPS.map((k) => plain(k, N, cellTau)), plain('GI', N_INH, P('nx.fastCellTauMs'))];
    // One unit: the current a fully active group of sense cells passes on.
    const perExc = (1 - Math.exp(-1 / excTau)) / (N * lifRate(SENSE_MAX, SENSE_TAU, REF));
    const jitter = P('dec.wiringJitter');
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const from = (pre: string, post: string, w: number): ProjSpec => fixed(`${pre}>${post}`, pre, post, false, (_i, _j, r) => w * perExc * r.uniform(1 - jitter, 1 + jitter));
    const projs: ProjSpec[] = [from('SB', 'GR', W_BODY), from('ST', 'GR', W_TAIL_BODY), from('ST', 'GW', W_TAIL)];
    for (const g of GROUPS) {
      projs.push(
        fixed(`${g}>self`, g, g, false, (i, j) => (i !== j ? P('dec.w.self') : 0)),
        fixed(`${g}>GI`, g, 'GI', false, () => P('dec.w.toInh')),
        fixed(`GI>${g}`, 'GI', g, true, () => P('dec.w.fromInh')),
      );
    }
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'rouse-wiring')), { excTauMs: excTau, inhTauMs: inhTau, traceTauMs: P('nx.traceTauMs'), plasticEveryMs: 0 });
    this.net.tagging = false;
    this.senseAt = SENSES.map((k) => this.net.range(k).start);
    this.groups = GROUPS.map((k) => ({ start: this.net.range(k).start, slot: this.net.popSlot(k) }));
    let rng = new Rng(deriveSeed(seed, 'rouse-noise'));
    if (saved && Array.isArray(saved.rng)) {
      rng = new Rng(saved.rng);
      if (Array.isArray(saved.noise) && saved.noise.length === 2 && saved.noise.every((x) => Number.isFinite(x))) for (const k of [0, 1] as const) this.noise[k] = saved.noise[k];
      if (Number.isFinite(saved.askedMs)) this.askedMs = saved.askedMs as number;
    }
    this.rng = rng;
  }

  /**
   * The bird is awake and free to move: every few seconds the groups race. `body` and `tail` are
   * how far the body feathers (on the whole) and the tail feathers are out of place, 0..1.
   */
  ask(simTimeMs: number, body: number, tail: number, arousal: number, busy: boolean): Shake | null {
    const since = simTimeMs - this.askedMs;
    if (Number.isFinite(this.askedMs) && since < ASK_MS) return null;
    this.wander(Number.isFinite(this.askedMs) ? since : Infinity);
    this.askedMs = simTimeMs;
    return this.race(body, tail, arousal, busy);
  }

  exportState(): RouseState {
    return {
      rng: this.rng.getState(),
      noise: [this.noise[0], this.noise[1]],
      askedMs: Number.isFinite(this.askedMs) ? this.askedMs : null,
    };
  }

  private wander(ms: number): void {
    const keep = Math.exp(-ms / WANDER_MS);
    const fresh = Math.sqrt(1 - keep * keep);
    for (const k of [0, 1] as const) this.noise[k] = this.noise[k] * keep + fresh * this.rng.normal(0, 1);
  }

  private race(body: number, tail: number, arousal: number, busy: boolean): Shake | null {
    const current = [senseCurrent(body, SENSE_GAIN), senseCurrent(tail, TAIL_GAIN)];
    const common = REST - ALARM * arousal - (busy ? BUSY : 0);
    const own = GROUPS.map((_g, k) => common + WANDER * (this.noise[k] as number));
    const [b, t] = current.map(feltAt) as [number, number];
    const input = [W_BODY * b + W_TAIL_BODY * t, W_TAIL * t];
    // Cells held this far below their threshold stay silent (numerical: such a race is not run).
    if (own.every((x, k) => x + (input[k] as number) < RUN_FROM)) return null;
    const net = this.net;
    net.resetFast();
    net.ext.fill(0);
    this.senseAt.forEach((start, k) => {
      for (let i = 0; i < N; i++) {
        net.ext[start + i] = current[k] as number;
        net.v[start + i] = (START_RAMP * (i + 0.5)) / N;
      }
    });
    this.groups.forEach((g, k) => {
      for (let i = 0; i < N; i++) net.ext[g.start + i] = own[k] as number;
    });
    const fired = [0, 0];
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.rng, 0);
      this.groups.forEach((g, k) => {
        fired[k] = (fired[k] as number) + (net.now[g.slot] as number);
      });
    }
    const [r, w] = fired as [number, number];
    // Two groups that fired alike hold each other: neither moves the body.
    if (r === w || Math.max(r, w) < BOUND) return null;
    return r > w ? 'rouse' : 'wag';
  }
}
