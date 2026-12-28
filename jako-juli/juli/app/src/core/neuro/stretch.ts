/**
 * Stretching and yawning (23 Dec 2026, TEST-SONUCLARI §258): when the bird stretches a wing and the
 * leg under it, both wings, or its jaw. Until then the code drew lots at a fixed rate, whatever the
 * bird had been doing.
 *
 *   stiff      body, not brain: how stiff each wing's and the jaw's muscles have become. It nears 1
 *              while they are not used and is gone after seconds of use (flying, eating, a stretch)
 *   wake       how awake the bird is, and what that was on average of late; only the difference is felt
 *   SL SR SJ   cells that feel the stiffness of the left wing, the right wing, the jaw
 *   SW         cells that feel the wakefulness changing (falling asleep, waking)
 *   GL GR GB   cells that set off the stretch of the left side, of the right side, of both wings
 *   GY         cells that set off the yawn
 *   GI         the pool through which the three stretches hold each other back (the jaw has muscles of
 *              its own: a yawn neither holds a stretch back nor is held back by one)
 *
 * The stretch that wins a race moves the body, and so does the yawn whose cells fire enough. An aroused bird, or one busy with its food, holds all
 * of them back; a resting one helps them. A stretch leaves the stretching cells excited for a while
 * (`warm`), so that what is still stiff follows. No order of stretches is written here.
 *
 * What it rests on (read 23 Dec 2026): Potts 1976, Notornis 23:302-309 (captive kea): wing-and-leg
 * stretches after long inactivity; one side, both wings, the other side a common sequence; bouts
 * while resting. Gallup et al. 2009, Anim. Behav. 77:109-113 (budgerigars): stretching independent
 * of the ambient temperature and not correlated with yawning. The cells are this program's own.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

const N = P('stretch.cells');
const N_INH = 3;
const ASK_MS = P('stretch.askS') * 1000;
const EPISODE_MS = P('stretch.episodeMs');
const STIFF_MS = P('stretch.stiffTauMin') * 60_000;
const JAW_STIFF_MS = P('stretch.jawTauMin') * 60_000;
const EASE_MS = P('stretch.easeTauS') * 1000;
const LEFT_OVER = P('stretch.leftOver');
const BOTH_LEFT_OVER = P('stretch.bothLeftOver');
const WAKE_MS = P('stretch.wakeTauMin') * 60_000;
const WAKE_LEFT = P('stretch.wakeLeft');
const WARM_MS = P('stretch.warmTauS') * 1000;
const SENSE_BASE = P('stretch.senseBase');
const SENSE_GAIN = P('stretch.senseGain');
const REST = P('stretch.rest');
const CALM = P('stretch.calm');
const WARM = P('stretch.warm');
const ALARM = P('stretch.alarm');
const BUSY = P('stretch.busy');
const WANDER = P('stretch.wander');
const WANDER_MS = P('stretch.wanderTauS') * 1000;
const BOUND = P('stretch.boundSpikes');
const RUN_FROM = P('stretch.runFrom');
const W_ONE = P('stretch.w.one');
const W_BOTH = P('stretch.w.both');
const W_JAW = P('stretch.w.jaw');
const W_WAKE = P('stretch.w.wake');
const SENSE_MAX = P('dec.senseMaxCurrent');
const START_RAMP = P('nx.startRamp');

/** What moves: the left wing and leg, the right ones, both wings, the jaw. */
export type Stretch = 'left' | 'right' | 'both' | 'yawn';
const SIDES = ['left', 'right', 'both'] as const;
const SENSES = ['SL', 'SR', 'SJ', 'SW'] as const;
const GROUPS = ['GL', 'GR', 'GB', 'GY'] as const;

export interface StretchState {
  rng: number[];
  /** Stiffness of the left wing, the right wing and the jaw, 0..1. */
  stiff: [number, number, number];
  /** The average wakefulness of late (null: not yet felt), 0..1. */
  wake: number | null;
  /** How awake the bird was when the cells last felt it (a yawn ends between two such moments). */
  now: number;
  /** What is left of the last stretch's excitation, 0..1. */
  warm: number;
  /** The slow background input of GL, GR, GB and GY. */
  noise: [number, number, number, number];
  /** When it last lived and last raced (null: never). */
  lastMs: number | null;
  askedMs: number | null;
}

/** What the bird's body is doing with its muscles, and how awake it is (0..1). */
export interface StretchUse {
  wings: boolean;
  jaw: boolean;
  wake: number;
}

const lifRate = (current: number, tauMs: number, refMs: number): number =>
  current > 1 ? 1 / (refMs + tauMs * Math.log(current / (current - 1))) : 0;
/** How active a group of sense cells is that feels `x` (0..1), as a share of full firing. */
const SENSE_TAU = P('dec.senseTauMs');
const REF = P('nx.refMs');
const feltAs = (x: number): number => lifRate(Math.min(SENSE_MAX, SENSE_BASE + SENSE_GAIN * x), SENSE_TAU, REF) / lifRate(SENSE_MAX, SENSE_TAU, REF);
const share = (x: unknown): x is number => typeof x === 'number' && x >= 0 && x <= 1;

export class StretchCircuit {
  readonly net: Net;
  private readonly rng: Rng;
  private readonly senseAt: number[];
  private readonly groups: { start: number; slot: number }[];
  private readonly stiff: [number, number, number] = [0, 0, 0];
  private readonly noise: [number, number, number, number] = [0, 0, 0, 0];
  private wakeMean = Number.NaN;
  private wakeNow = 0;
  private warm = 0;
  private lastMs = Number.NaN;
  private askedMs = Number.NaN;

  constructor(seed: number, saved: StretchState | null) {
    const senseTau = SENSE_TAU;
    const cellTau = P('dec.channelTauMs');
    const ref = REF;
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number): PopSpec => ({ key, n, tauMs, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0 });
    const pops: PopSpec[] = [
      ...SENSES.map((k) => plain(k, N, senseTau)),
      ...GROUPS.map((k) => plain(k, N, cellTau)),
      plain('GI', N_INH, P('nx.fastCellTauMs')),
    ];
    // One unit: the current a fully active group of sense cells passes on.
    const perExc = (1 - Math.exp(-1 / excTau)) / (N * lifRate(SENSE_MAX, senseTau, ref));
    const jitter = P('dec.wiringJitter');
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const from = (pre: string, post: string, w: number): ProjSpec => fixed(`${pre}>${post}`, pre, post, false, (_i, _j, r) => w * perExc * r.uniform(1 - jitter, 1 + jitter));
    const projs: ProjSpec[] = [
      from('SL', 'GL', W_ONE),
      from('SR', 'GR', W_ONE),
      from('SL', 'GB', W_BOTH),
      from('SR', 'GB', W_BOTH),
      from('SJ', 'GY', W_JAW),
      from('SW', 'GY', W_WAKE),
    ];
    for (const g of GROUPS) {
      projs.push(fixed(`${g}>self`, g, g, false, (i, j) => (i !== j ? P('dec.w.self') : 0)));
      if (g === 'GY') continue;
      projs.push(
        fixed(`${g}>GI`, g, 'GI', false, () => P('dec.w.toInh')),
        fixed(`GI>${g}`, 'GI', g, true, () => P('dec.w.fromInh')),
      );
    }
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'stretch-wiring')), { excTauMs: excTau, inhTauMs: inhTau, traceTauMs: P('nx.traceTauMs'), plasticEveryMs: 0 });
    this.net.tagging = false;
    this.senseAt = SENSES.map((k) => this.net.range(k).start);
    this.groups = GROUPS.map((k) => ({ start: this.net.range(k).start, slot: this.net.popSlot(k) }));
    let rng = new Rng(deriveSeed(seed, 'stretch-noise'));
    if (saved && Array.isArray(saved.rng) && Array.isArray(saved.stiff) && saved.stiff.length === 3 && saved.stiff.every(share)) {
      rng = new Rng(saved.rng);
      for (const k of [0, 1, 2] as const) this.stiff[k] = saved.stiff[k];
      if (Array.isArray(saved.noise) && saved.noise.length === 4 && saved.noise.every((x) => Number.isFinite(x))) for (const k of [0, 1, 2, 3] as const) this.noise[k] = saved.noise[k];
      if (share(saved.wake)) this.wakeMean = saved.wake;
      if (share(saved.now)) this.wakeNow = saved.now;
      if (share(saved.warm)) this.warm = saved.warm;
      if (Number.isFinite(saved.lastMs)) this.lastMs = saved.lastMs as number;
      if (Number.isFinite(saved.askedMs)) this.askedMs = saved.askedMs as number;
    }
    this.rng = rng;
  }

  /** Stiffness of the left wing (0), the right wing (1), the jaw (2). */
  stiffness(k: 0 | 1 | 2): number {
    return this.stiff[k];
  }

  /** The time since it last lived: muscles in use loosen, the others stiffen; what the bird felt fades. */
  live(simTimeMs: number, use: StretchUse): void {
    const ms = Number.isFinite(this.lastMs) ? Math.max(0, simTimeMs - this.lastMs) : 0;
    this.lastMs = simTimeMs;
    this.wakeNow = use.wake;
    if (!Number.isFinite(this.wakeMean)) this.wakeMean = use.wake;
    if (ms <= 0) return;
    const ease = Math.exp(-ms / EASE_MS);
    for (const k of [0, 1, 2] as const) {
      const used = k === 2 ? use.jaw : use.wings;
      this.stiff[k] = used ? this.stiff[k] * ease : 1 + (this.stiff[k] - 1) * Math.exp(-ms / (k === 2 ? JAW_STIFF_MS : STIFF_MS));
    }
    this.wakeMean = use.wake + (this.wakeMean - use.wake) * Math.exp(-ms / WAKE_MS);
    this.warm *= Math.exp(-ms / WARM_MS);
  }

  /** The bird is free to move: every few seconds the groups race. The stretch that won, then the yawn, if any. */
  ask(simTimeMs: number, arousal: number, calm: boolean, busy: boolean): Stretch[] {
    const since = simTimeMs - this.askedMs;
    if (Number.isFinite(this.askedMs) && since < ASK_MS) return [];
    this.wander(Number.isFinite(this.askedMs) ? since : Infinity);
    this.askedMs = simTimeMs;
    return this.race(arousal, calm, busy);
  }

  /** The stretch has been carried through: what it reached is loose, and its cells stay excited. */
  done(move: Stretch): void {
    if (move === 'yawn') {
      this.stiff[2] *= LEFT_OVER;
      // The change it was felt from is partly spent: the bird has yawned itself into its new state.
      this.wakeMean = this.wakeNow + (this.wakeMean - this.wakeNow) * WAKE_LEFT;
      return;
    }
    if (move === 'both') {
      this.stiff[0] *= BOTH_LEFT_OVER;
      this.stiff[1] *= BOTH_LEFT_OVER;
    } else this.stiff[move === 'left' ? 0 : 1] *= LEFT_OVER;
    this.warm = 1;
  }

  exportState(): StretchState {
    return {
      rng: this.rng.getState(),
      stiff: [this.stiff[0], this.stiff[1], this.stiff[2]],
      wake: Number.isFinite(this.wakeMean) ? this.wakeMean : null,
      now: this.wakeNow,
      warm: this.warm,
      noise: [this.noise[0], this.noise[1], this.noise[2], this.noise[3]],
      lastMs: Number.isFinite(this.lastMs) ? this.lastMs : null,
      askedMs: Number.isFinite(this.askedMs) ? this.askedMs : null,
    };
  }

  private wander(ms: number): void {
    const keep = Math.exp(-ms / WANDER_MS);
    const fresh = Math.sqrt(1 - keep * keep);
    for (const k of [0, 1, 2, 3] as const) this.noise[k] = this.noise[k] * keep + fresh * this.rng.normal(0, 1);
  }

  private race(arousal: number, calm: boolean, busy: boolean): Stretch[] {
    const felt = [this.stiff[0], this.stiff[1], this.stiff[2], Math.abs(this.wakeNow - this.wakeMean)];
    const common = REST + (calm ? CALM : 0) - ALARM * arousal - (busy ? BUSY : 0);
    const own = GROUPS.map((_g, k) => common + (k < 3 ? WARM * this.warm : 0) + WANDER * (this.noise[k] as number));
    // Cells held this far below their threshold stay silent (numerical: such a race is not run).
    const [l, r, j, w] = felt.map(feltAs) as [number, number, number, number];
    const input = [W_ONE * l, W_ONE * r, W_BOTH * (l + r), W_JAW * j + W_WAKE * w];
    if (own.every((x, k) => x + (input[k] as number) < RUN_FROM)) return [];
    const net = this.net;
    net.resetFast();
    net.ext.fill(0);
    this.senseAt.forEach((start, k) => {
      const current = Math.min(SENSE_MAX, SENSE_BASE + SENSE_GAIN * (felt[k] as number));
      for (let i = 0; i < N; i++) {
        net.ext[start + i] = current;
        net.v[start + i] = (START_RAMP * (i + 0.5)) / N;
      }
    });
    this.groups.forEach((g, k) => {
      for (let i = 0; i < N; i++) net.ext[g.start + i] = own[k] as number;
    });
    const fired = [0, 0, 0, 0];
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.rng, 0);
      this.groups.forEach((g, k) => {
        fired[k] = (fired[k] as number) + (net.now[g.slot] as number);
      });
    }
    const won: Stretch[] = [];
    const most = Math.max(fired[0] as number, fired[1] as number, fired[2] as number);
    // Two groups that fired alike hold each other: neither moves the body.
    const first = SIDES.filter((_s, k) => fired[k] === most);
    if (most >= BOUND && first.length === 1) won.push(first[0] as Stretch);
    if ((fired[3] as number) >= BOUND) won.push('yawn');
    return won;
  }
}
