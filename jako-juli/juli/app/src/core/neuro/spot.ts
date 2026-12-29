/**
 * Where in the field the feet come down (24 Dec 2026). The place circuit (place.ts) chooses a field
 * of the room; which of the places to stand seen in it the bird went to was a dice until then
 * (behaviour/brain.ts: `rng.int(spots.length)`, in four places).
 *
 * One slot for each place to stand seen in the field, `spot.slots` of them. In each slot:
 *
 *   GEN   cells that carry how much free room to stand is seen round the place (world/spotSight.ts)
 *   YKN   cells that carry how near the place is to the eye
 *   ACK   cells that fire when the way to the place is seen open
 *   KON   landing cells: the group that races. The three groups of its own slot excite it
 *
 * and for all slots together
 *
 *   GI    the pool through which the places hold each other back
 *
 * The sense cells fire for `spot.settleMs` while the landing cells are held. Then the command to go
 * reaches all the slots alike, each on its own background of the moment, and lets go of them. The
 * place whose landing cells are first to have fired `spot.boundSpikes` spikes, alone in front at
 * that instant, is where the feet go. Two that get there together race on until one leads; when
 * none leads within `spot.episodeMs` no place is taken and the bird does not go now.
 *
 * The command alone takes every slot to the bound: a place seen alone is always taken. What the
 * senses add only changes which gets there first. Nothing here says "come down in the middle" or
 * "keep away from the end of the branch": a place at the end of a branch has free room on one side
 * only, so its GEN cells fire less, and no more than that; it is taken too, less often.
 *
 * The slots are alike: none is wired stronger than another, the cells do not learn, and nothing
 * carries over between two races (nothing of it is kept in a save). The background currents and
 * the membrane noise are drawn from the stream the race is given (the behaviour stream, which a
 * save keeps). Not from a measurement: every number is V (spotParams.ts).
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

const SLOTS = P('spot.slots');
const C = P('spot.cells');
const A = P('spot.senseCells');
const N_INH = 3;
const SETTLE_MS = P('spot.settleMs');
const EPISODE_MS = P('spot.episodeMs');
const BOUND = P('spot.boundSpikes');
const GO = P('spot.go');
const HOLD = P('spot.hold');
const WANDER = P('spot.wander');
const SENSE_MAX = P('dec.senseMaxCurrent');
const SENSE_TAU = P('dec.senseTauMs');
const START_RAMP = P('nx.startRamp');
const REF = P('nx.refMs');

/** What the eye gives of one place to stand, each 0..1 (world/spotSight.ts). */
export interface SpotSense {
  /** How much of the room round the place, along its surface, is seen free to stand on. */
  room: number;
  /** How near the place is. */
  near: number;
  /** 1 when the way to it is seen open, else 0. */
  open: number;
}

/** What the cells did in the last race (for the tests and the measurements; nothing reads it to decide). */
export interface SpotReadout {
  /** How many slots carried a place. */
  slots: number;
  /** Which of the places given each slot carried. */
  carried: number[];
  /** Spikes of each slot's landing cells until the race was over. */
  fired: number[];
  /** How long the race lasted, ms. */
  ms: number;
  /** The place taken (an index into the places given), -1: none. */
  won: number;
}

const SENSES = ['GEN', 'YKN', 'ACK'] as const;

const lifRate = (current: number, tauMs: number, refMs: number): number =>
  current > 1 ? 1 / (refMs + tauMs * Math.log(current / (current - 1))) : 0;
const clamp01 = (x: number): number => (x > 0 ? (x < 1 ? x : 1) : 0);
/** The current at which a sense cell fires at the share `x` of its full rate. */
const relayCurrent = (x: number): number => {
  const rate = clamp01(x) * lifRate(SENSE_MAX, SENSE_TAU, REF);
  return rate > 0 ? 1 / (1 - Math.exp(-(1 / rate - REF) / SENSE_TAU)) : 0;
};

export class SpotCircuit {
  readonly net: Net;
  private readonly sense: number[];
  private readonly land: number;
  private readonly last: SpotReadout = { slots: 0, carried: [], fired: [], ms: 0, won: -1 };

  constructor(seed: number) {
    const cellTau = P('dec.channelTauMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number): PopSpec => ({ key, n, tauMs, refMs: REF, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0 });
    const pops: PopSpec[] = [
      ...SENSES.map((k) => plain(k, SLOTS * A, SENSE_TAU)),
      // The landing cells have a membrane noise; no cell is wired to fire more easily than another.
      { ...plain('KON', SLOTS * C, cellTau), noise: P('spot.cellNoise') },
      plain('GI', N_INH, P('nx.fastCellTauMs')),
    ];
    // One unit: the current a fully active group of sense cells passes on (as in the other circuits).
    const perSense = (1 - Math.exp(-1 / excTau)) / (A * lifRate(SENSE_MAX, SENSE_TAU, REF));
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const own = (w: number): ProjSpec['weight'] => (i, j) => (Math.floor(i / A) === Math.floor(j / C) ? w : 0);
    const projs: ProjSpec[] = [
      fixed('GEN>KON', 'GEN', 'KON', false, own(P('spot.w.room') * perSense)),
      fixed('YKN>KON', 'YKN', 'KON', false, own(P('spot.w.near') * perSense)),
      fixed('ACK>KON', 'ACK', 'KON', false, own(P('spot.w.open') * perSense)),
      fixed('KON>self', 'KON', 'KON', false, (i, j) => (i !== j && Math.floor(i / C) === Math.floor(j / C) ? P('spot.w.self') : 0)),
      fixed('KON>GI', 'KON', 'GI', false, () => P('spot.w.toInh')),
      fixed('GI>KON', 'GI', 'KON', true, () => P('spot.w.fromInh')),
    ];
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'spot-wiring')), { excTauMs: excTau, inhTauMs: inhTau, traceTauMs: P('nx.traceTauMs'), plasticEveryMs: 0 });
    this.net.tagging = false;
    this.sense = SENSES.map((k) => this.net.range(k).start);
    this.land = this.net.range('KON').start;
  }

  /**
   * The places race. `places`: what the eye gives of each place to stand of the field. Returns
   * the index of the one taken, -1 when none came out in front. One place alone is taken without
   * a race (the command alone takes its cells to the bound). `noise` is the stream the background
   * currents and the membrane noise are drawn from.
   */
  choose(places: readonly SpotSense[], noise: Rng): number {
    const n = places.length;
    const last = this.last;
    if (n <= 1) {
      last.slots = n;
      last.carried = n === 1 ? [0] : [];
      last.fired = [];
      last.ms = 0;
      last.won = n - 1;
      return n - 1;
    }
    const net = this.net;
    const used = Math.min(n, SLOTS);
    // More places than slots: evenly thinned out (what the eye takes in at one look).
    const carried: number[] = [];
    for (let k = 0; k < used; k++) carried.push(n <= SLOTS ? k : Math.floor(((k + 0.5) * n) / SLOTS));
    net.resetFast();
    net.clearCounts();
    net.ext.fill(0);
    for (let k = 0; k < used; k++) {
      const p = places[carried[k] as number] as SpotSense;
      const level = [p.room, p.near, p.open];
      for (let s = 0; s < SENSES.length; s++) {
        const current = relayCurrent(level[s] as number);
        const start = (this.sense[s] as number) + k * A;
        for (let a = 0; a < A; a++) {
          net.ext[start + a] = current;
          // Cells of a group do not all stand at the same point of their cycle.
          net.v[start + a] = current > 0 ? (START_RAMP * (a + 0.5)) / A : 0;
        }
      }
    }
    // Until the command to go the landing cells are held; a slot that carries no place stays held.
    for (let i = 0; i < SLOTS * C; i++) net.ext[this.land + i] = -HOLD;
    for (let t = 0; t < SETTLE_MS; t++) net.step(noise, 0);
    for (let k = 0; k < used; k++) {
      const own = GO + WANDER * noise.normal(0, 1);
      for (let c = 0; c < C; c++) {
        const i = this.land + k * C + c;
        net.ext[i] = own;
        net.v[i] = (START_RAMP * (c + 0.5)) / C;
      }
    }
    net.clearCounts();
    const fired = new Array<number>(used).fill(0);
    const count = net.cellCount;
    let won = -1;
    let ms = 0;
    while (ms < EPISODE_MS && won === -1) {
      net.step(noise, 0);
      ms += 1;
      let top = 0;
      let lead = -1;
      let tied = false;
      for (let k = 0; k < used; k++) {
        let f = 0;
        const start = this.land + k * C;
        for (let c = 0; c < C; c++) f += count[start + c] as number;
        fired[k] = f;
        if (f > top) {
          top = f;
          lead = k;
          tied = false;
        } else if (f === top) tied = true;
      }
      if (top >= BOUND && !tied) won = lead;
    }
    last.slots = used;
    last.carried = carried;
    last.fired = fired;
    last.ms = ms;
    last.won = won < 0 ? -1 : (carried[won] as number);
    return last.won;
  }

  /** What the cells did in the last race. */
  readout(): SpotReadout {
    return { slots: this.last.slots, carried: [...this.last.carried], fired: [...this.last.fired], ms: this.last.ms, won: this.last.won };
  }
}
