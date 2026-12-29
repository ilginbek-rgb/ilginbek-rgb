/**
 * How the bird goes (24 Dec 2026): on foot, by a hop, or on the wing. Until then the route planner
 * drew lots (world/travel.ts: 0.5 to hop where the legs reach, 0.5 to fly a long way along the
 * ground, 0.6 to climb the pole up, 0.3 to climb it down).
 *
 *   KMT   cells that carry how strongly the running channel of the decision circuit fired at its
 *         last decision (the command that comes down): they fire at that share of their full rate
 *   UYN   cells that carry the arousal, firing at the share of their full rate the arousal is up
 *   YB    the place of the body: place cells in a row along the way on foot, firing where the body
 *         stands. Inhibitory. Two rows, one of small fields and one of large ones (YB0, YB1)
 *   YH    the place of the goal: cells in the same rows, firing where the goal is (YH0, YH1). Each
 *         is held by the YB cell of its own point, so a goal that lies where the body is leaves
 *         them silent. The small fields tell a goal a step away from one at the feet, the large
 *         ones a goal across the room from one a few steps away
 *   SUR   the descending drive (command cells of the reticular formation). KMT, UYN and every YH
 *         cell excite them. More cells than the other groups, standing at different points of
 *         their cycle: a few cells firing together would reach the pools in bursts, and which way
 *         came out would hang on when a burst fell
 *   ADM   step cells (walking, sidling, climbing)
 *   SIC   hop cells
 *   KNT   wing cells
 *   GI    the pool through which the three hold each other back
 *
 * The same drive reaches all three pools. The step cells fire most easily and get least of it, the
 * wing cells fire least easily and get most: a weak drive fires the step cells alone, a stronger
 * one brings the hop cells and then the wing cells ahead. Until the command to set out the three
 * pools are held at rest while the drive settles; the command reaches all three alike and alone
 * fires the step cells only. The pool that is then first to have fired a set number of spikes moves
 * the body (as the fields race in place.ts); when two get there at the same instant, or none does,
 * the bird does not set out. A way the body cannot go now (a hop the legs cannot take, a goal no
 * way on foot leads to) stays held.
 * Nothing here says "a short way is walked": a near goal's place code overlaps that of where the
 * body is, and what overlaps drives nothing.
 *
 * What it rests on (abstracts read 24 Dec 2026): Steeves, Sholomenko & Webster 1987, Brain Res
 * 401:205-212 (decerebrate geese and ducks): stimulating the pontomedullary reticular formation
 * evoked walking from 25-50 microA, and "at slightly higher current strengths (50-100 microA) wing
 * flapping ('flying') was initiated". Sholomenko, Funk & Steeves 1991, Neuroscience 40:257-266:
 * thresholds 69 +/- 22 microA for the hind limbs, 84 +/- 46 microA for wing flapping. Only the
 * order is taken from there. Not in them, and this program's own: that the pools hold each other
 * back, a hop between the two, climbing as stepping, a parrot, and that a far goal drives harder
 * (the mismatch of the two place codes). The cells do not learn.
 *
 * Nothing carries over between two races: the wiring comes from the seed, and the background
 * current of each pool is drawn anew from the stream the race is given (the behaviour stream, which
 * a save keeps).
 */
import { P } from '../params';
import { Rng, deriveSeed } from '../rng';
import { Net } from './net';
import type { PopSpec, ProjSpec } from './net';

const N = P('gait.cells');
const N_DRIVE = P('gait.driveCells');
const N_INH = 3;
const WARM_MS = P('gait.warmMs');
const SETTLE_MS = P('gait.settleMs');
const EPISODE_MS = P('gait.episodeMs');
const BOUND = P('gait.boundSpikes');
/** The two sizes of place field along the way on foot, in body lengths, and what each row gives the drive. */
const FIELD_LEN = [P('gait.fieldLen'), P('gait.farFieldLen')] as const;
const W_PLACE = [P('gait.w.place'), P('gait.w.farPlace')] as const;
const SCALES = FIELD_LEN.length;
const MAP_N = P('gait.mapCells');
const MAP_STEP = P('gait.mapStepFields');
const MAP_BEHIND = P('gait.mapBehindFields');
const MAP_BASE = P('gait.mapBase');
const MAP_GAIN = P('gait.mapGain');
const W_HOLD = P('gait.w.hold');
const DRIVE_REST = P('gait.driveRest');
const W_COMMAND = P('gait.w.command');
const W_AROUSAL = P('gait.w.arousal');
const CANNOT = P('gait.cannot');
const WANDER = P('gait.wander');
const CELL_SPREAD = P('gait.cellSpread');
const CELL_NOISE = P('gait.cellNoise');
const SENSE_MAX = P('dec.senseMaxCurrent');
const START_RAMP = P('nx.startRamp');
const SENSE_TAU = P('dec.senseTauMs');
const REF = P('nx.refMs');

/** The ways the body goes: on foot (walking, sidling, climbing), by a hop, on the wing. */
export const GAITS = ['step', 'hop', 'wing'] as const;
export type Gait = (typeof GAITS)[number];
const POOLS = ['ADM', 'SIC', 'KNT'] as const;
/** The command to set out, which all three pools get, and what holds the hop and the wing cells all the time. */
const GO = P('gait.go');
const BIAS = [0, P('gait.bias.hop'), P('gait.bias.wing')] as const;
const W_DRIVE = [P('gait.w.step'), P('gait.w.hop'), P('gait.w.wing')] as const;

/** Where the goal is seen on the row at the furthest, in field widths: this far inside its far end. */
const MAP_FAR = (MAP_N - 1) * MAP_STEP - 2 * MAP_BEHIND;

export interface GaitInput {
  /** Which of the ways the body can go now (the body's part: legs, wood, air). */
  can: Readonly<Record<Gait, boolean>>;
  /** How long the way on foot is, in body lengths; Infinity: no way on foot leads there. */
  afootLen: number;
  /** How strongly the running channel of the decision circuit fired at its last decision, 0..1. */
  command: number;
  /** The arousal, 0..1. */
  arousal: number;
}

/** What the cells did in the last race (for the tests and the measurements; nothing reads it to decide). */
export interface GaitReadout {
  /** Spikes of the step, hop and wing cells until the race was over. */
  fired: [number, number, number];
  /** How long the race lasted, ms. */
  ms: number;
  /** Spikes of the drive cells and of the goal's place cells (small fields, large fields) while the drive settled. */
  drive: number;
  place: [number, number];
}

const lifRate = (current: number, tauMs: number, refMs: number): number =>
  current > 1 ? 1 / (refMs + tauMs * Math.log(current / (current - 1))) : 0;
const clamp01 = (x: number): number => (x > 0 ? (x < 1 ? x : 1) : 0);
/**
 * The current at which a relay cell fires at the share `x` of its full rate: the command cells fire
 * as much as the channel's own cells did, the arousal cells as much as the arousal is up.
 */
const relayCurrent = (x: number): number => {
  const rate = clamp01(x) * lifRate(SENSE_MAX, SENSE_TAU, REF);
  return rate > 0 ? 1 / (1 - Math.exp(-(1 / rate - REF) / SENSE_TAU)) : 0;
};
/** How strongly a place cell whose field is centred `off` field widths away answers. */
const field = (off: number): number => Math.exp(-0.5 * off * off);

export class GaitCircuit {
  readonly net: Net;
  private readonly at: { command: number; arousal: number; body: number[]; goal: number[]; drive: number; driveSlot: number; goalSlot: number[] };
  private readonly pools: { start: number; slot: number }[];
  /** The current of each cell of the body's place: it stands at the row's own origin, always. */
  private readonly bodyCurrent: Float64Array;
  private readonly last: GaitReadout = { fired: [0, 0, 0], ms: 0, drive: 0, place: [0, 0] };

  constructor(seed: number) {
    const cellTau = P('dec.channelTauMs');
    const excTau = P('nx.excTauMs');
    const inhTau = P('nx.inhTauMs');
    const fastTau = P('nx.fastCellTauMs');
    const plain = (key: string, n: number, tauMs: number): PopSpec => ({ key, n, tauMs, refMs: REF, adaptInc: 0, adaptTauMs: 0, noise: 0, biasSpread: 0 });
    // The drive cells and the three pools differ a little from cell to cell and have a membrane noise:
    // cells of a group that all fired at the same instant would count in steps of the group's size.
    const own = (key: string): PopSpec => ({ ...plain(key, N, cellTau), noise: CELL_NOISE, biasSpread: CELL_SPREAD });
    const rows = FIELD_LEN.map((_len, r) => r);
    const pops: PopSpec[] = [
      plain('KMT', N, SENSE_TAU),
      plain('UYN', N, SENSE_TAU),
      ...rows.map((r) => plain(`YB${r}`, MAP_N, fastTau)),
      ...rows.map((r) => plain(`YH${r}`, MAP_N, SENSE_TAU)),
      { ...own('SUR'), n: N_DRIVE },
      ...POOLS.map((k) => own(k)),
      plain('GI', N_INH, fastTau),
    ];
    this.bodyCurrent = new Float64Array(MAP_N);
    for (let j = 0; j < MAP_N; j++) this.bodyCurrent[j] = MAP_BASE + MAP_GAIN * field(j * MAP_STEP - MAP_BEHIND);
    // One unit: the current a fully active group passes on (as in the other circuits).
    const senseFull = lifRate(SENSE_MAX, SENSE_TAU, REF);
    const perSense = (1 - Math.exp(-1 / excTau)) / (N * senseFull);
    const perDrive = (1 - Math.exp(-1 / excTau)) / (N_DRIVE * lifRate(SENSE_MAX, cellTau, REF));
    // The goal's place cells at their fullest: a goal whose code does not overlap the body's at all.
    let goalFull = 0;
    for (let j = 0; j < MAP_N; j++) goalFull += lifRate(Math.min(SENSE_MAX, MAP_BASE + MAP_GAIN * field(j * MAP_STEP - MAP_BEHIND - MAP_FAR)), SENSE_TAU, REF);
    const perGoal = (1 - Math.exp(-1 / excTau)) / goalFull;
    const perHold = (1 - Math.exp(-1 / inhTau)) / lifRate(Math.min(SENSE_MAX, MAP_BASE + MAP_GAIN), fastTau, REF);
    const jitter = P('dec.wiringJitter');
    const fixed = (key: string, pre: string, post: string, inhibitory: boolean, weight: ProjSpec['weight']): ProjSpec => ({ key, pre, post, inhibitory, use: 0, recoverMs: 1, plastic: null, weight });
    const spread = (w: number): ProjSpec['weight'] => (_i, _j, r) => w * r.uniform(1 - jitter, 1 + jitter);
    const projs: ProjSpec[] = [
      fixed('KMT>SUR', 'KMT', 'SUR', false, spread(W_COMMAND * perSense)),
      fixed('UYN>SUR', 'UYN', 'SUR', false, spread(W_AROUSAL * perSense)),
    ];
    for (const r of rows) {
      projs.push(
        fixed(`YH${r}>SUR`, `YH${r}`, 'SUR', false, spread((W_PLACE[r] as number) * perGoal)),
        // Each cell of the body's place holds the goal's cell of its own point, and no other.
        fixed(`YB${r}>YH${r}`, `YB${r}`, `YH${r}`, true, (i, j) => (i === j ? W_HOLD * perHold : 0)),
      );
    }
    POOLS.forEach((g, k) => {
      projs.push(
        fixed(`SUR>${g}`, 'SUR', g, false, spread((W_DRIVE[k] as number) * perDrive)),
        fixed(`${g}>self`, g, g, false, (i, j) => (i !== j ? P('dec.w.self') : 0)),
        fixed(`${g}>GI`, g, 'GI', false, () => P('dec.w.toInh')),
        fixed(`GI>${g}`, 'GI', g, true, () => P('dec.w.fromInh')),
      );
    });
    this.net = new Net(pops, projs, new Rng(deriveSeed(seed, 'gait-wiring')), { excTauMs: excTau, inhTauMs: inhTau, traceTauMs: P('nx.traceTauMs'), plasticEveryMs: 0 });
    this.net.tagging = false;
    const net = this.net;
    this.at = {
      command: net.range('KMT').start,
      arousal: net.range('UYN').start,
      body: rows.map((r) => net.range(`YB${r}`).start),
      goal: rows.map((r) => net.range(`YH${r}`).start),
      drive: net.range('SUR').start,
      driveSlot: net.popSlot('SUR'),
      goalSlot: rows.map((r) => net.popSlot(`YH${r}`)),
    };
    this.pools = POOLS.map((k) => ({ start: net.range(k).start, slot: net.popSlot(k) }));
  }

  /**
   * The bird sets out: the pools race. Returns the way whose cells were first to have fired
   * `gait.boundSpikes` spikes; null when two got there at the same instant or none did within
   * `gait.episodeMs`: then it does not set out. `noise` is the stream the background currents and
   * the membrane noise of the race are drawn from.
   */
  choose(input: GaitInput, noise: Rng): Gait | null {
    const net = this.net;
    const at = this.at;
    net.resetFast();
    net.ext.fill(0);
    // Until the command to set out the three pools are held, as a way the body cannot go is held
    // throughout: their cells stand at rest whatever the drive.
    this.pools.forEach((g, k) => {
      for (let i = 0; i < N; i++) net.ext[g.start + i] = (BIAS[k] as number) - CANNOT;
    });
    // The body's own place has been firing all along; the goal has only just been chosen.
    for (let r = 0; r < SCALES; r++) {
      const body = at.body[r] as number;
      for (let j = 0; j < MAP_N; j++) {
        net.ext[body + j] = this.bodyCurrent[j] as number;
        net.v[body + j] = (START_RAMP * (j + 0.5)) / MAP_N;
      }
    }
    for (let t = 0; t < WARM_MS; t++) net.step(noise, 0);

    for (let r = 0; r < SCALES; r++) {
      const far = input.afootLen / (FIELD_LEN[r] as number);
      const goalAt = far < MAP_FAR ? Math.max(0, far) : MAP_FAR;
      const goal = at.goal[r] as number;
      for (let j = 0; j < MAP_N; j++) net.ext[goal + j] = Math.min(SENSE_MAX, MAP_BASE + MAP_GAIN * field(j * MAP_STEP - MAP_BEHIND - goalAt));
    }
    const command = relayCurrent(input.command);
    const arousal = relayCurrent(input.arousal);
    for (let i = 0; i < N; i++) {
      const ramp = (START_RAMP * (i + 0.5)) / N;
      net.ext[at.command + i] = command;
      net.v[at.command + i] = command > 0 ? ramp : 0;
      net.ext[at.arousal + i] = arousal;
      net.v[at.arousal + i] = arousal > 0 ? ramp : 0;
    }
    for (let i = 0; i < N_DRIVE; i++) {
      net.ext[at.drive + i] = DRIVE_REST;
      // Cells of a group do not all stand at the same point of their cycle.
      net.v[at.drive + i] = (DRIVE_REST * START_RAMP * (i + 0.5)) / N_DRIVE;
    }
    // The drive settles on what the senses give it; the pools are not released yet.
    let drive = 0;
    const place: [number, number] = [0, 0];
    for (let t = 0; t < SETTLE_MS; t++) {
      net.step(noise, 0);
      drive += net.now[at.driveSlot] as number;
      for (let r = 0; r < SCALES; r++) place[r] = (place[r] as number) + (net.now[at.goalSlot[r] as number] as number);
    }
    // The command to set out reaches the three pools and lets go of them, each on its own background
    // of the moment; a way the body cannot go stays held. All start from rest.
    this.pools.forEach((g, k) => {
      const own = (BIAS[k] as number) + GO + WANDER * noise.normal(0, 1) - (input.can[GAITS[k] as Gait] ? 0 : CANNOT);
      for (let i = 0; i < N; i++) {
        net.ext[g.start + i] = own;
        net.v[g.start + i] = 0;
      }
    });
    const fired: [number, number, number] = [0, 0, 0];
    let won = -1;
    let ms = 0;
    while (ms < EPISODE_MS && won === -1) {
      net.step(noise, 0);
      ms += 1;
      let there = 0;
      for (let k = 0; k < 3; k++) {
        fired[k] = (fired[k] as number) + (net.now[(this.pools[k] as { slot: number }).slot] as number);
        if ((fired[k] as number) >= BOUND) {
          there += 1;
          won = k;
        }
      }
      // Two pools that get there at the same instant hold each other: neither moves the body.
      if (there > 1) won = -2;
    }
    this.last.fired = fired;
    this.last.ms = ms;
    this.last.drive = drive;
    this.last.place = place;
    if (won < 0 || !input.can[GAITS[won] as Gait]) return null;
    return GAITS[won] as Gait;
  }

  /** What the cells did in the last race. */
  readout(): GaitReadout {
    return { fired: [...this.last.fired], ms: this.last.ms, drive: this.last.drive, place: [...this.last.place] };
  }
}
