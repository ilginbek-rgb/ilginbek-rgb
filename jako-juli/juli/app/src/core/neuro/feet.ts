/**
 * The feet of a standing bird (23 Dec 2026): which foot carries it and which is drawn up. Until
 * then the code drew lots for a short lift of either foot between two looks, and a resting or
 * sleeping bird always drew up the same one.
 *
 *   load       body, not brain: how tired each foot is of the weight on it. It nears the share of
 *              the weight the foot carries (both feet down: half; on one foot: all; drawn up: none)
 *   FSL FSR    cells that feel it
 *   FLL FLR    cells that lift the foot. Those of the two feet hold each other back through FI. A
 *              foot that is up keeps its own cells firing; the arousal of a startled bird holds both
 *              back, the calm of a resting one helps both
 *
 * The foot whose cells win the race goes up. A bird cannot lift the foot it stands on: when the cells
 * of the standing foot win, the other one first comes down.
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

const N = P('feet.cells');
const N_FI = 3;
const ASK_MS = P('feet.askS') * 1000;
const EPISODE_MS = P('feet.episodeMs');
const SENSE_GAIN = P('feet.senseGain');
const REST = P('feet.liftRest');
const WANDER = P('feet.wander');
const WANDER_MS = P('feet.wanderTauS') * 1000;
const NEWS_AT = P('feet.newsAt');
const SWAY = P('feet.sway');
const KEEP = P('feet.keep');
const CALM = P('feet.calm');
const ALARM = P('feet.alarm');
const BOUND = P('feet.boundSpikes');
const TIRE_MS = P('feet.tireTauMin') * 60_000;
const EASE_MS = P('feet.easeTauMin') * 60_000;
const MOVE_MS = P('feet.moveS') * 1000;
const SENSE_MAX = P('dec.senseMaxCurrent');
const START_RAMP = P('nx.startRamp');

/** -1 the left foot is up, 1 the right one, 0 both are down. */
export type FootUp = -1 | 0 | 1;

export interface FeetState {
  rng: number[];
  /** Tiredness of the left and of the right foot, 0..1. */
  load: [number, number];
  /** The slow background input of either foot's lifting cells. */
  noise: [number, number];
  up: FootUp;
  /** The foot that was up before `up`, and when that changed (simulation time, ms). */
  was: FootUp;
  changedMs: number;
  /** When it last ran and last asked (null: never), and what it asked with. */
  lastMs: number | null;
  askedMs: number | null;
  askedArousal: number;
  askedCalm: boolean;
}

const lifRate = (current: number, tauMs: number, refMs: number): number =>
  current > 1 ? 1 / (refMs + tauMs * Math.log(current / (current - 1))) : 0;
const isUp = (x: unknown): x is FootUp => x === -1 || x === 0 || x === 1;

export class FeetCircuit {
  readonly net: Net;
  private readonly rng: Rng;
  private readonly sense: [number, number];
  private readonly lift: [{ start: number; slot: number }, { start: number; slot: number }];
  private readonly load: [number, number] = [0, 0];
  private readonly noise: [number, number] = [0, 0];
  private upNow: FootUp = 0;
  private was: FootUp = 0;
  private changedMs = -Infinity;
  private lastMs = Number.NaN;
  private askedMs = Number.NaN;
  private askedArousal = 0;
  private askedCalm = false;

  constructor(seed: number, saved: FeetState | null) {
    const senseTau = P('dec.senseTauMs');
    const cellTau = P('dec.channelTauMs');
    const ref = P('nx.refMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number, noise = 0): PopSpec => ({ key, n, tauMs, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise, biasSpread: 0 });
    const noise = P('feet.cellNoise');
    const pops = [plain('FSL', N, senseTau), plain('FSR', N, senseTau), plain('FLL', N, cellTau, noise), plain('FLR', N, cellTau, noise), plain('FI', N_FI, P('nx.fastCellTauMs'))];
    const perExc = (1 - Math.exp(-1 / excTau)) / (N * lifRate(SENSE_MAX, senseTau, ref));
    const w = P('feet.w.sense') * perExc;
    const jitter = P('dec.wiringJitter');
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const projs: ProjSpec[] = [];
    for (const f of ['L', 'R']) {
      projs.push(
        fixed(`FS${f}>FL`, `FS${f}`, `FL${f}`, false, (_i, _j, r) => w * r.uniform(1 - jitter, 1 + jitter)),
        fixed(`FL${f}>self`, `FL${f}`, `FL${f}`, false, (i, j) => (i !== j ? P('dec.w.self') : 0)),
        fixed(`FL${f}>FI`, `FL${f}`, 'FI', false, () => P('dec.w.toInh')),
        fixed(`FI>FL${f}`, 'FI', `FL${f}`, true, () => P('dec.w.fromInh')),
      );
    }
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'feet-wiring')), { excTauMs: excTau, inhTauMs: inhTau, traceTauMs: P('nx.traceTauMs'), plasticEveryMs: 0 });
    this.net.tagging = false;
    this.sense = [this.net.range('FSL').start, this.net.range('FSR').start];
    this.lift = [
      { start: this.net.range('FLL').start, slot: this.net.popSlot('FLL') },
      { start: this.net.range('FLR').start, slot: this.net.popSlot('FLR') },
    ];
    let rng = new Rng(deriveSeed(seed, 'feet-noise'));
    if (saved && Array.isArray(saved.rng) && Array.isArray(saved.load) && saved.load.length === 2 && saved.load.every((x) => x >= 0 && x <= 1) && isUp(saved.up) && isUp(saved.was) && Number.isFinite(saved.changedMs)) {
      rng = new Rng(saved.rng);
      this.load[0] = saved.load[0];
      this.load[1] = saved.load[1];
      if (Array.isArray(saved.noise) && saved.noise.length === 2 && saved.noise.every((x) => Number.isFinite(x))) {
        this.noise[0] = saved.noise[0];
        this.noise[1] = saved.noise[1];
      }
      if (Number.isFinite(saved.askedArousal)) this.askedArousal = saved.askedArousal;
      this.askedCalm = saved.askedCalm === true;
      this.upNow = saved.up;
      this.was = saved.was;
      this.changedMs = saved.changedMs;
      if (Number.isFinite(saved.lastMs)) this.lastMs = saved.lastMs as number;
      if (Number.isFinite(saved.askedMs)) this.askedMs = saved.askedMs as number;
    }
    this.rng = rng;
  }

  get up(): FootUp {
    return this.upNow;
  }

  /** Tiredness of the left (0) and the right (1) foot. */
  tiredness(side: 0 | 1): number {
    return this.load[side];
  }

  /** How far each foot is drawn up now, 0..1 (left, right): a foot takes its time up and down. */
  lifted(simTimeMs: number): [number, number] {
    const k = Math.min(1, Math.max(0, (simTimeMs - this.changedMs) / MOVE_MS));
    const s = k * k * (3 - 2 * k);
    const of = (side: FootUp): number => (this.upNow === side ? (this.was === side ? 1 : s) : this.was === side ? 1 - s : 0);
    return [of(-1), of(1)];
  }

  /** How far the body sinks while the weight goes over to the other foot, 0..`feet.sway`. */
  sway(simTimeMs: number): number {
    const k = (simTimeMs - this.changedMs) / MOVE_MS;
    return k > 0 && k < 1 ? SWAY * Math.sin(Math.PI * k) : 0;
  }

  /** true while a foot is on its way up or down. */
  moving(simTimeMs: number): boolean {
    return simTimeMs - this.changedMs < MOVE_MS;
  }

  /** The bird stands: its feet tire, and every few seconds their cells race. true when a foot has just begun to move. */
  stand(simTimeMs: number, arousal: number, calm: boolean): boolean {
    this.live(simTimeMs);
    if (this.moving(simTimeMs)) return false;
    // The cells race all the time; a race is run only when enough has changed to end it otherwise.
    const news = calm !== this.askedCalm || Math.abs(arousal - this.askedArousal) >= NEWS_AT;
    if (Number.isFinite(this.askedMs) && simTimeMs - this.askedMs < ASK_MS && !news) return false;
    this.askedMs = simTimeMs;
    this.askedArousal = arousal;
    this.askedCalm = calm;
    const won = this.race(arousal, calm);
    if (won === this.upNow) return false;
    // The other foot's cells won: this one first comes down, and the race is run again as soon as it stands.
    if (this.upNow !== 0 && won !== 0) this.askedMs = Number.NaN;
    return this.put(this.upNow !== 0 ? 0 : won, simTimeMs);
  }

  /** The bird needs both feet (it moves, eats, preens): they are down. */
  down(simTimeMs: number): void {
    this.live(simTimeMs);
    this.put(0, simTimeMs);
  }

  exportState(): FeetState {
    return {
      rng: this.rng.getState(),
      load: [this.load[0], this.load[1]],
      noise: [this.noise[0], this.noise[1]],
      up: this.upNow,
      was: this.was,
      changedMs: Number.isFinite(this.changedMs) ? this.changedMs : -1e15,
      lastMs: Number.isFinite(this.lastMs) ? this.lastMs : null,
      askedMs: Number.isFinite(this.askedMs) ? this.askedMs : null,
      askedArousal: this.askedArousal,
      askedCalm: this.askedCalm,
    };
  }

  private put(next: FootUp, simTimeMs: number): boolean {
    if (next === this.upNow) return false;
    this.was = this.upNow;
    this.upNow = next;
    this.changedMs = simTimeMs;
    return true;
  }

  /** The time since it last ran: the background input wanders, and each foot nears the share of the weight it has been carrying. */
  private live(simTimeMs: number): void {
    const ms = Number.isFinite(this.lastMs) ? Math.max(0, simTimeMs - this.lastMs) : 0;
    this.lastMs = simTimeMs;
    if (ms <= 0) return;
    const keep = Math.exp(-ms / WANDER_MS);
    const fresh = Math.sqrt(1 - keep * keep);
    for (const side of [0, 1] as const) {
      const own: FootUp = side === 0 ? -1 : 1;
      const share = this.upNow === 0 ? 0.5 : this.upNow === own ? 0 : 1;
      const was = this.load[side];
      this.noise[side] = this.noise[side] * keep + fresh * this.rng.normal(0, 1);
      this.load[side] = share + (was - share) * Math.exp(-ms / (share > was ? TIRE_MS : EASE_MS));
    }
  }

  private race(arousal: number, calm: boolean): FootUp {
    const net = this.net;
    net.resetFast();
    net.ext.fill(0);
    for (const side of [0, 1] as const) {
      const own: FootUp = side === 0 ? -1 : 1;
      const sense = 1 + SENSE_GAIN * this.load[side];
      const lift = REST + (calm ? CALM : 0) + (this.upNow === own ? KEEP : 0) - ALARM * arousal + WANDER * this.noise[side];
      for (let i = 0; i < N; i++) {
        net.ext[(this.sense[side] as number) + i] = Math.min(SENSE_MAX, sense);
        net.v[(this.sense[side] as number) + i] = (START_RAMP * (i + 0.5)) / N;
        net.ext[this.lift[side].start + i] = lift;
      }
    }
    let left = 0;
    let right = 0;
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.rng, 0);
      left += net.now[this.lift[0].slot] as number;
      right += net.now[this.lift[1].slot] as number;
    }
    if (Math.max(left, right) < BOUND || left === right) return 0;
    return left > right ? -1 : 1;
  }
}
