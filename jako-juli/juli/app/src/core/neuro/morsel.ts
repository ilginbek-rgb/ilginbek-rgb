/**
 * Which morsel (23 Dec 2026): the food kinds that lie in the bowl before the bird race in its
 * brain. Until then the code gave every food a score of its fat, sugar, crunch and colour and drew
 * lots by it: the bird knew the fat of a nut it had never tasted.
 *
 *   S:<food>   cells that answer to the sight of this food, more the more of the bowl it covers
 *   O:<food>   cells that want it; those of all foods hold each other back through GI. The food whose
 *              cells fire most is taken.
 *   TF TS TC   taste: fat, sugar, crunch (felt in the beak), driven when the morsel is swallowed. How
 *              strongly each excites the surprise cells is the bird's own inborn taste.
 *   F          cells that answer to any food in the bowl
 *   PE         surprise cells: they burst when a morsel tastes better than the sight of it promised
 *              and pause when it tastes worse
 *
 * What is learned, all by the surprise: S>O (what it wants when it sees it) and the silent inhibitory
 * contacts S>PE (what it expects of this food) and F>PE (what it expects of food at all: one below
 * that disappoints). A food never tasted is wanted for its colour and its amount only.
 * The wanting cells of a food eaten much of lately are tired for a while.
 *
 * What is not neural: which foods the bowl holds and how much of it each covers (the world), and that
 * foods are told apart at sight without fail. Not here: what a food does to the body an hour later.
 */
import { FOODS } from '../food';
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import type { FoodItem, FoodPortion } from '../types';
import { Net } from './net';
import type { PlasticSpec, PopSpec, ProjSpec } from './net';

const N = P('mor.cells');
const N_TASTE = P('mor.tasteCells');
const N_GI = P('dec.inhCells');
const N_PE = P('dec.daCells');
const EPISODE_MS = P('mor.episodeMs');
const READ_FROM_MS = P('mor.readFromMs');
const SEE_BASE = P('mor.seeBase');
const SEE_GAIN = P('mor.seeGain');
const REST = P('mor.optionRest');
const SENSE_MAX = P('dec.senseMaxCurrent');
const START_RAMP = P('nx.startRamp');
const WANDER = P('mor.wander');
const TONIC = P('dec.daTonicCurrent');
const TIRE = P('mor.tirePerBite');
const TIRE_TAU_MS = P('mor.tireTauMin') * 60_000;
const EPS = 1e-9;
/** Weights drift home in steps of this much time (the drift is far slower). */
const DRIFT_STEP_MS = 3_600_000;

const TASTES = ['TF', 'TS', 'TC'] as const;
type TasteKey = (typeof TASTES)[number];

/** The inborn sensitivity to each taste, and to colour. */
export interface MorselTraits {
  taste: { fat: number; sugar: number; crunch: number; colour: number };
}

export interface MorselState {
  rng: number[];
  /** Simulation time it last ran at, ms (null: never). */
  lastMs: number | null;
  /** Tiredness of the wanting cells, by food. */
  tired: Record<string, number>;
  weights: Record<string, number[]>;
}

/** The foods a bowl can hold, in the order of the table. */
const KINDS: readonly FoodItem[] = FOODS.filter((f) => f.offerable);

const lifRate = (current: number, tauMs: number, refMs: number): number =>
  current > 1 ? 1 / (refMs + tauMs * Math.log(current / (current - 1))) : 0;

interface Kind {
  food: FoodItem;
  see: { start: number; slot: number };
  want: { start: number; slot: number };
}

export class MorselCircuit {
  readonly net: Net;
  private readonly kinds: Kind[];
  private readonly byId = new Map<string, number>();
  private readonly tasteAt: Record<TasteKey, { start: number; slot: number }>;
  private readonly any: { start: number; slot: number };
  private readonly pe: { start: number; slot: number };
  private readonly tired: Float64Array;
  private readonly rng: Rng;
  private readonly peTonic: number;
  private lastMs = Number.NaN;
  private driftDebtMs = 0;
  /** The surprise cells' answer to the last morsel, relative to their rest (> 0 burst, < 0 pause). */
  surprise = 0;
  /** Spikes of the wanting cells of each kind in the last race (0 for what was not in the bowl). */
  readonly wants: Float64Array;

  constructor(seed: number, traits: MorselTraits, saved: MorselState | null) {
    const senseTau = P('dec.senseTauMs');
    const cellTau = P('dec.channelTauMs');
    const ref = P('nx.refMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const plain = (key: string, n: number, tauMs: number, noise = 0): PopSpec => ({ key, n, tauMs, refMs: ref, adaptInc: 0, adaptTauMs: 0, noise, biasSpread: 0 });
    // GI, the tastes and the surprise cells first: a food added to the table later comes after everything that was there.
    const pops: PopSpec[] = [plain('GI', N_GI, P('nx.fastCellTauMs')), ...TASTES.map((k) => plain(k, N_TASTE, senseTau)), plain('F', N, senseTau), plain('PE', N_PE, P('nx.cellTauMs'))];
    for (const f of KINDS) pops.push(plain(`S:${f.id}`, N, senseTau), plain(`O:${f.id}`, N, cellTau, P('mor.cellNoise')));
    const full = lifRate(SENSE_MAX, senseTau, ref);
    const perExc = (n: number): number => (1 - Math.exp(-1 / excTau)) / (n * full);
    const perInh = (n: number): number => (1 - Math.exp(-1 / inhTau)) / (n * full);
    const jitter = P('dec.wiringJitter');
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const driftTauMs = P('mor.driftDays') * 86_400_000;
    const wanting: PlasticSpec = { rate: P('mor.learnRate'), baseline: 0, maxGain: P('mor.learnMaxGain'), minGain: P('mor.learnMinGain'), eligTauMs: 1e12, driftTauMs };
    const expecting: PlasticSpec = { rate: P('mor.expectRate'), baseline: 0, maxGain: 1, minGain: 0, eligTauMs: 1e12, driftTauMs };
    const wTaste = P('mor.w.taste');
    const sensitivity: Record<TasteKey, number> = { TF: traits.taste.fat, TS: traits.taste.sugar, TC: traits.taste.crunch };
    const projs: ProjSpec[] = TASTES.map((k) => fixed(`${k}>PE`, k, 'PE', false, () => wTaste * sensitivity[k] * perExc(N_TASTE)));
    const expect = (key: string, pre: string): ProjSpec => ({ key, pre, post: 'PE', inhibitory: true, use: 0, recoverMs: 1, plastic: expecting, weight: () => 0, silent: { p: 1, cap: P('mor.expectMax') * perInh(N) } });
    projs.push(expect('F>PE', 'F'));
    for (const f of KINDS) {
      const s = `S:${f.id}`;
      const o = `O:${f.id}`;
      const w = (P('mor.w.see') + P('mor.w.colour') * traits.taste.colour * f.sensory.colour) * perExc(N);
      projs.push(
        { key: `${s}>O`, pre: s, post: o, inhibitory: false, use: 0, recoverMs: 1, plastic: wanting, weight: (_i, _j, r) => w * r.uniform(1 - jitter, 1 + jitter) },
        expect(`${s}>PE`, s),
        fixed(`${o}>self`, o, o, false, (i, j) => (i !== j ? P('dec.w.self') : 0)),
        fixed(`${o}>GI`, o, 'GI', false, () => P('dec.w.toInh')),
        fixed(`GI>${o}`, 'GI', o, true, () => P('dec.w.fromInh')),
      );
    }
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'morsel-wiring')), { excTauMs: excTau, inhTauMs: inhTau, traceTauMs: P('nx.traceTauMs'), plasticEveryMs: 0 });
    const net = this.net;
    net.tagging = false;
    const at = (key: string): { start: number; slot: number } => ({ start: net.range(key).start, slot: net.popSlot(key) });
    this.kinds = KINDS.map((food, k) => {
      this.byId.set(food.id, k);
      return { food, see: at(`S:${food.id}`), want: at(`O:${food.id}`) };
    });
    this.tasteAt = { TF: at('TF'), TS: at('TS'), TC: at('TC') };
    this.any = at('F');
    this.pe = at('PE');
    this.tired = new Float64Array(KINDS.length);
    this.wants = new Float64Array(KINDS.length);
    let rng = new Rng(deriveSeed(seed, 'morsel-noise'));
    if (saved && Array.isArray(saved.rng) && saved.weights && typeof saved.weights === 'object') {
      // A food the save does not know (added to the table since) starts as wired.
      const grown = this.kinds.flatMap((k) => [`S:${k.food.id}>O`, `S:${k.food.id}>PE`]);
      if (net.importWeights(saved.weights, grown)) {
        rng = new Rng(saved.rng);
        this.lastMs = typeof saved.lastMs === 'number' && Number.isFinite(saved.lastMs) ? saved.lastMs : Number.NaN;
        for (const [id, x] of Object.entries(saved.tired ?? {})) {
          const k = this.byId.get(id);
          if (k !== undefined && Number.isFinite(x) && x >= 0) this.tired[k] = x;
        }
      }
    }
    this.rng = rng;
    this.peTonic = this.resting();
  }

  /** The food the bird takes from this bowl; null when nothing it could take lies there. */
  choose(portions: readonly FoodPortion[], simTimeMs: number): FoodItem | null {
    const present: Array<{ k: number; grams: number }> = [];
    let total = 0;
    for (const p of portions) {
      const k = p.grams > EPS ? this.byId.get(p.foodId) : undefined;
      if (k === undefined) continue;
      present.push({ k, grams: p.grams });
      total += p.grams;
    }
    this.wants.fill(0);
    if (present.length === 0) return null;
    this.elapse(simTimeMs);
    const net = this.net;
    this.quiet();
    for (const { k, grams } of present) this.show(k, grams / total, WANDER * this.rng.normal(0, 1));
    const slots = present.map(({ k }) => (this.kinds[k] as Kind).want.slot);
    for (let t = 0; t < EPISODE_MS; t++) {
      net.step(this.rng, 0);
      if (t >= READ_FROM_MS) for (let i = 0; i < present.length; i++) (this.wants[(present[i] as { k: number }).k] as number) += net.now[slots[i] as number] as number;
    }
    // The food whose cells fired most; of equals, the one whose cells are nearest to firing again.
    let best = -1;
    let bestScore = -Infinity;
    for (const { k } of present) {
      const w = (this.kinds[k] as Kind).want.start;
      let v = 0;
      for (let i = 0; i < N; i++) v += net.v[w + i] as number;
      const score = (this.wants[k] as number) + (0.5 * v) / N;
      if (score > bestScore) {
        bestScore = score;
        best = k;
      }
    }
    return (this.kinds[best] as Kind).food;
  }

  /** A morsel of this food was swallowed: its taste, against what its sight had promised, teaches. */
  tasted(food: FoodItem, simTimeMs: number): void {
    const k = this.byId.get(food.id);
    if (k === undefined) return;
    this.elapse(simTimeMs);
    const net = this.net;
    this.quiet();
    this.show(k, 1);
    const s = food.sensory;
    const level: Record<TasteKey, number> = { TF: s.fat, TS: s.sugar, TC: s.crunch };
    for (const key of TASTES) {
      const x = Math.min(1, Math.max(0, level[key]));
      const cells = this.tasteAt[key];
      if (x <= 0) continue;
      net.setDormant(cells.slot, false);
      for (let i = 0; i < N_TASTE; i++) {
        net.ext[cells.start + i] = 1 + (SENSE_MAX - 1) * x;
        net.v[cells.start + i] = (START_RAMP * (i + 0.5)) / N_TASTE;
      }
    }
    net.tagging = true;
    net.clearEligibility();
    this.surprise = this.peTonic > 0 ? (this.surpriseSpikes() - this.peTonic) / this.peTonic : 0;
    net.reinforce(this.surprise);
    net.clearEligibility();
    net.tagging = false;
    this.tired[k] = (this.tired[k] as number) + TIRE;
  }

  /** Mean of the weights from the sight of a food to the cells that want it, relative to hatching. */
  gain(foodId: string): number {
    return this.byId.has(foodId) ? this.net.meanGain(`S:${foodId}>O`) : 1;
  }

  exportState(): MorselState {
    this.settle();
    const tired: Record<string, number> = {};
    for (let k = 0; k < this.kinds.length; k++) if ((this.tired[k] as number) > 1e-6) tired[(this.kinds[k] as Kind).food.id] = this.tired[k] as number;
    return { rng: this.rng.getState(), lastMs: Number.isFinite(this.lastMs) ? this.lastMs : null, tired, weights: this.net.exportWeights() };
  }

  /** Everything still and no food in sight; the surprise cells at their resting discharge. */
  private quiet(): void {
    const net = this.net;
    net.resetFast();
    net.ext.fill(0);
    for (const k of this.kinds) {
      net.setDormant(k.see.slot, true);
      net.setDormant(k.want.slot, true);
    }
    for (const key of TASTES) net.setDormant(this.tasteAt[key].slot, true);
    net.setDormant(this.any.slot, true);
    for (let i = 0; i < N_PE; i++) {
      net.ext[this.pe.start + i] = TONIC;
      // Not in step with each other.
      net.v[this.pe.start + i] = (START_RAMP * (i + 0.5)) / N_PE;
    }
  }

  /** This food in sight, covering `share` of what is seen of the bowl; `wander`: what the cells that want it get besides, this once. */
  private show(k: number, share: number, wander = 0): void {
    const net = this.net;
    const kind = this.kinds[k] as Kind;
    net.setDormant(kind.see.slot, false);
    net.setDormant(kind.want.slot, false);
    net.setDormant(this.any.slot, false);
    for (let i = 0; i < N; i++) {
      net.ext[this.any.start + i] = 1 + SEE_BASE + SEE_GAIN;
      net.v[this.any.start + i] = (START_RAMP * (i + 0.5)) / N;
      net.ext[kind.see.start + i] = Math.min(SENSE_MAX, 1 + SEE_BASE + SEE_GAIN * share);
      net.v[kind.see.start + i] = (START_RAMP * (i + 0.5)) / N;
      net.ext[kind.want.start + i] = REST + wander - (this.tired[k] as number);
    }
  }

  private surpriseSpikes(): number {
    let spikes = 0;
    for (let t = 0; t < EPISODE_MS; t++) {
      this.net.step(this.rng, 0);
      if (t >= READ_FROM_MS) spikes += this.net.now[this.pe.slot] as number;
    }
    return spikes;
  }

  /** Spikes of the undisturbed surprise cells in the counted part of an episode. */
  private resting(): number {
    this.quiet();
    return this.surpriseSpikes();
  }

  /** The time since it last ran: tired cells recover, what was learned drifts home. */
  private elapse(simTimeMs: number): void {
    const ms = Number.isFinite(this.lastMs) ? Math.max(0, simTimeMs - this.lastMs) : 0;
    this.lastMs = simTimeMs;
    if (ms <= 0) return;
    const keep = Math.exp(-ms / TIRE_TAU_MS);
    for (let k = 0; k < this.tired.length; k++) this.tired[k] = (this.tired[k] as number) * keep;
    this.driftDebtMs += ms;
    if (this.driftDebtMs >= DRIFT_STEP_MS) this.settle();
  }

  private settle(): void {
    if (this.driftDebtMs <= 0) return;
    this.net.relax(this.driftDebtMs);
    this.driftDebtMs = 0;
  }
}
