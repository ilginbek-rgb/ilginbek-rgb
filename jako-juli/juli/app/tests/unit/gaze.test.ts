/**
 * The gaze circuit (src/core/neuro/gaze.ts): where the head turns when the body asks where to
 * look. The bands are the design's (out/spec.md §9, newTests "gaze ..."); the measured values are
 * printed at the end of the run.
 *
 * A "trial" below is one look asked a minute after the one before, on one circuit per seed. By
 * then every slow state of the circuit has relaxed (the last winner's adaptation fades with
 * gaze.adaptTauS = 4 s, a trace with gaze.traceTauS = 1.5 s, the background input with
 * gaze.noiseTauS = 1 s), so each trial starts from a circuit at rest, as a fresh one would; only
 * the circuit's own stream goes on. (A brand-new circuit of the same seed per trial would repeat
 * the same trial 300 times: the circuit is deterministic.)
 */
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { afterAll, describe, expect, it } from 'vitest';
import { GAZE_COLUMNS, GAZE_POSTURES, GAZE_ROWS, GazeCircuit, gazeHead, gazePosture, gazeSide } from '../../src/core/neuro/gaze';
import type { GazeEye, GazeState } from '../../src/core/neuro/gaze';
import { GAZE_PARAMS } from '../../src/core/neuro/gazeParams';
import { P } from '../../src/core/params';

const measured: string[] = [];
afterAll(() => console.log(`\nMEASURED\n${measured.join('\n')}`));

const L = 205;
const EYE: GazeEye = { room: 'main', x: 900, y: 800 };
const SEEDS = [1, 2, 3];
const DIRS = P('near.dirs');
const YAW_STEPS = P('gaze.yawSteps');
const MIDDLE = Math.floor(GAZE_ROWS / 2);
const NEAR_FULL = P('gaze.near.full');
const CAM_FULL = P('gaze.cam.full');
const MINUTE = 60_000;
const pct = (x: number): string => `${(100 * x).toFixed(1)}%`;

/** TN spikes of one listen call: `n` in each of the given screen slices. */
function nearCounts(slices: number[], n = NEAR_FULL): number[] {
  const out = new Array<number>(DIRS).fill(0);
  for (const s of slices) out[s] = n;
  return out;
}
const NOTHING = nearCounts([]);

/** Looks 2.2 s apart with nothing seen, facing right: the winners (-1: none). */
function spontaneous(c: GazeCircuit, calls: number, first = 1): number[] {
  const out: number[] = [];
  for (let i = first; i < first + calls; i++) out.push(c.choose(EYE, 1, i * 2200, L));
  return out;
}

interface Input {
  near?: number[];
  camLeft?: number;
  camRight?: number;
}

/** One trial a minute: what the eyes saw goes in at the start of the minute, the look is asked `afterMs` later. */
function trials(facing: 1 | -1, input: Input | null, afterMs: number, perSeed: number, lookEye: GazeEye = EYE): number[] {
  const out: number[] = [];
  for (const seed of SEEDS) {
    const c = new GazeCircuit(seed, null);
    for (let i = 1; i <= perSeed; i++) {
      const t0 = i * MINUTE;
      if (input) c.see(input.near ?? NOTHING, input.camLeft ?? 0, input.camRight ?? 0, EYE, t0, L);
      out.push(c.choose(lookEye, facing, t0 + afterMs, L));
    }
  }
  return out;
}

const share = (looks: number[], pick: (g: number) => boolean): number => looks.filter((g) => g >= 0 && pick(g)).length / looks.length;

describe('gaze circuit: anatomy and registry', () => {
  it('has its cells, its posture table and a registered, marked assumption for every constant', () => {
    const one = new GazeCircuit(1, null);
    const two = new GazeCircuit(2, null);
    const cells = DIRS * P('gaze.nearCells') + 2 * P('gaze.camCells') + GAZE_POSTURES * P('gaze.cells') + P('gaze.inhCells');
    expect(cells).toBe(24 * 2 + 2 * 3 + 21 * 2 + 4);
    expect(one.readout().cells).toBe(100);
    expect(GAZE_POSTURES).toBe(21);
    // The posture table: yaw = -facing * k * 0.6, rows -0.35 / 0.05 / 0.45.
    const pitch = [-0.35, 0.05, 0.45];
    for (const facing of [1, -1] as const) {
      for (let g = 0; g < GAZE_POSTURES; g++) {
        const p = one.posture(g, facing);
        expect(p.k).toBe((g % 7) - 3);
        expect(p.row).toBe(Math.floor(g / 7));
        expect(p.headYaw).toBeCloseTo(-facing * p.k * 0.6, 12);
        expect(p.headPitch).toBeCloseTo(pitch[p.row] as number, 12);
        expect(p.alpha).toBeCloseTo(0.65 + 0.6 * p.k, 12);
        // Ahead of the bird for k <= 1, behind it for k >= 2.
        expect(p.side).toBe(p.k <= 1 ? facing : -facing);
      }
    }
    // Only a posture group has a posture: the -1 of a look that did not come about is none.
    for (const bad of [-1, GAZE_POSTURES, 0.5, Number.NaN]) expect(() => gazePosture(bad, 1), `${bad}`).toThrow(RangeError);
    // One seed is one individual: the cells' thresholds differ.
    expect(Array.from(two.net.bias)).not.toEqual(Array.from(one.net.bias));
    // Every constant is a registered, marked assumption with a Turkish explanation, read by the circuit.
    const source = readFileSync(join(__dirname, '..', '..', 'src', 'core', 'neuro', 'gaze.ts'), 'utf8');
    expect(new Set(GAZE_PARAMS.map((p) => p.key)).size).toBe(GAZE_PARAMS.length);
    for (const p of GAZE_PARAMS) {
      expect(p.status, p.key).toBe('V');
      expect(p.unit.length, p.key).toBeGreaterThan(0);
      expect(p.meaning.length, p.key).toBeGreaterThan(20);
      expect(source.includes(`'${p.key}'`), `${p.key} is read by gaze.ts`).toBe(true);
    }
    measured.push(`gaze circuit: ${one.readout().cells} cells; synapses seed 1: ${one.readout().synapses}, seed 2: ${two.readout().synapses}; saved state ${JSON.stringify(one.exportState()).length} characters`);
  });
});

describe('gaze: with nothing seen, the looks spread over the postures', () => {
  it('decides, spreads over rows and columns and seldom looks the same way twice', () => {
    const rows = new Array<number>(GAZE_ROWS).fill(0);
    const cols = new Array<number>(GAZE_COLUMNS).fill(0);
    let n = 0;
    let decided = 0;
    let pairs = 0;
    let repeats = 0;
    let front = 0;
    const perSeed: string[] = [];
    for (const seed of SEEDS) {
      const looks = spontaneous(new GazeCircuit(seed, null), 2000);
      let last = -1;
      for (const g of looks) {
        n++;
        if (g < 0) continue;
        decided++;
        const p = gazePosture(g, 1);
        rows[p.row] = (rows[p.row] as number) + 1;
        cols[p.k + YAW_STEPS] = (cols[p.k + YAW_STEPS] as number) + 1;
        if (p.side === 1) front++;
        // The look before it that came about: the head would stay where it already is.
        if (last >= 0) {
          pairs++;
          if (g === last) repeats++;
        }
        last = g;
      }
      perSeed.push(`seed ${seed} ${pct(looks.filter((g) => g >= 0).length / looks.length)}`);
    }
    const row = rows.map((r) => r / decided);
    const col = cols.map((c) => c / decided);
    expect(decided / n).toBeGreaterThanOrEqual(0.95);
    expect(row[MIDDLE]).toBeGreaterThanOrEqual(0.45);
    for (let r = 0; r < GAZE_ROWS; r++) if (r !== MIDDLE) expect(row[r], `row ${r}`).toBeGreaterThanOrEqual(0.1);
    for (let k = -YAW_STEPS; k <= YAW_STEPS; k++) {
      const c = col[k + YAW_STEPS] as number;
      if (Math.abs(k) <= 2) expect(c, `column ${k}`).toBeGreaterThanOrEqual(0.05);
      else expect(c, `column ${k}`).toBeLessThanOrEqual(0.1);
    }
    expect(repeats / pairs).toBeLessThanOrEqual(0.2);
    measured.push(
      `spontaneous, seeds 1-3 x 2000 looks 2.2 s apart: decided ${pct(decided / n)} (${perSeed.join(', ')}); rows down/level/up ${row.map(pct).join(' / ')}; ` +
        `columns k=-3..3 ${col.map(pct).join(' ')}; same posture twice ${pct(repeats / pairs)}; ahead of the bird ${pct(front / decided)} of decided looks`,
    );
  });

  it('the same seed gives the identical sequence, and a saved circuit goes on exactly where it stopped', () => {
    const whole = new GazeCircuit(1, null);
    const a = spontaneous(whole, 2000);
    expect(spontaneous(new GazeCircuit(1, null), 2000)).toEqual(a);
    expect(spontaneous(new GazeCircuit(2, null), 2000)).not.toEqual(a);
    const cut = new GazeCircuit(1, null);
    const before = spontaneous(cut, 1000);
    const saved = JSON.parse(JSON.stringify(cut.exportState())) as GazeState;
    const restored = new GazeCircuit(1, saved);
    const after = spontaneous(restored, 1000, 1001);
    expect([...before, ...after]).toEqual(a);
    expect(restored.exportState()).toEqual(whole.exportState());
    expect(restored.readout()).toEqual(whole.readout());
  });
});

describe('gaze: a movement seen near the eye pulls the look to its side, for a while', () => {
  it('ahead of the bird, behind it, four seconds later, and mirrored', () => {
    const FRONT = [23, 0];
    const BEHIND = [11, 12];
    // The same directions for a bird facing left: slice s is seen as (11 - s) mod 24.
    const mirror = (slices: number[]): number[] => slices.map((s) => (((11 - s) % 24) + 24) % 24);
    const ahead = trials(1, { near: nearCounts(FRONT) }, 200, 300);
    const behind = trials(1, { near: nearCounts(BEHIND) }, 200, 300);
    const later = trials(1, { near: nearCounts(FRONT) }, 4000, 300);
    const unseen = trials(1, null, 200, 300);
    let spont: number[] = [];
    for (const seed of SEEDS) spont = spont.concat(spontaneous(new GazeCircuit(seed, null), 2000));
    const sideAhead = (g: number): boolean => gazePosture(g, 1).side === 1;
    const front = share(ahead, sideAhead);
    const back = share(behind, (g) => gazePosture(g, 1).k >= 2);
    const frontLater = share(later, sideAhead);
    const frontSpont = share(spont, sideAhead);
    expect(front).toBeGreaterThanOrEqual(0.7);
    expect(back).toBeGreaterThanOrEqual(0.6);
    expect(Math.abs(frontLater - frontSpont)).toBeLessThanOrEqual(0.1);
    // The movement does pull: more looks ahead than when nothing was seen at the same moments.
    expect(front).toBeGreaterThan(share(unseen, sideAhead));
    // Facing left, with the mirrored directions: the same postures, the yaw of the opposite sign.
    for (const [slices, right] of [
      [FRONT, ahead],
      [BEHIND, behind],
    ] as const) {
      const left = trials(-1, { near: nearCounts(mirror(slices)) }, 200, 300);
      expect(left).toEqual(right);
      for (let i = 0; i < left.length; i++) {
        const g = left[i] as number;
        if (g < 0) continue;
        const r = gazePosture(right[i] as number, 1);
        const l = gazePosture(g, -1);
        expect([l.k, l.row]).toEqual([r.k, r.row]);
        expect(l.headYaw + r.headYaw).toBe(0);
        expect(l.side).toBe(-r.side);
      }
    }
    measured.push(
      `near pull, seeds 1-3 x 300 trials, look 0.2 s after: ahead (slices 23, 0) side = facing ${pct(front)} (nothing seen at the same moments: ${pct(share(unseen, sideAhead))}); ` +
        `behind (slices 11, 12) k >= 2 ${pct(back)}; ahead, look 4 s after: ${pct(frontLater)} vs spontaneous ${pct(frontSpont)}; facing -1 mirrored: identical postures`,
    );
  });
});

describe("gaze: the camera's side turns the head toward the room on that side", () => {
  it('a movement on the right of the room turns the head toward the viewer on the right, facing either way', () => {
    const figures: string[] = [];
    for (const facing of [1, -1] as const) {
      const looks = trials(facing, { camRight: CAM_FULL }, 200, 100);
      expect(looks.length).toBe(300);
      const roomRight = share(looks, (g) => {
        const p = gazePosture(g, facing);
        return Math.sin(p.alpha) > 0.5 && p.side === 1;
      });
      const unseen = share(trials(facing, null, 200, 100), (g) => {
        const p = gazePosture(g, facing);
        return Math.sin(p.alpha) > 0.5 && p.side === 1;
      });
      expect(roomRight, `facing ${facing}`).toBeGreaterThanOrEqual(0.6);
      figures.push(`facing ${facing} ${pct(roomRight)} (nothing seen: ${pct(unseen)})`);
    }
    measured.push(`camera right (GZR = gaze.cam.full), 300 looks per facing: toward the viewer on the right ${figures.join(', ')}`);
  });
});

describe('gaze: a trace laid down elsewhere is dropped when the bird moved', () => {
  it('looks from 0.2 body lengths away are those of a bird that saw nothing', () => {
    const A = EYE;
    const B: GazeEye = { ...EYE, x: EYE.x + 0.2 * L };
    const seen = new GazeCircuit(1, null);
    const blind = new GazeCircuit(1, null);
    const a: number[] = [];
    const b: number[] = [];
    for (let i = 1; i <= 1000; i++) {
      const t = i * 2200;
      seen.see(nearCounts([23, 0]), 0, 0, A, t - 200, L);
      a.push(seen.choose(B, 1, t, L));
      expect(seen.inputsAwake().near).toBe(false);
      b.push(blind.choose(B, 1, t, L));
    }
    // The trace is there, only not for an eye that is no longer where it was laid down.
    expect(Math.max(...seen.nearNow(B, 1000 * 2200, L))).toBe(0);
    expect(seen.nearNow(A, 1000 * 2200, L)[0]).toBeGreaterThan(0.8 * NEAR_FULL);
    let worst = 0;
    for (let g = -1; g < GAZE_POSTURES; g++) worst = Math.max(worst, Math.abs(a.filter((x) => x === g).length - b.filter((x) => x === g).length) / 1000);
    expect(worst).toBeLessThanOrEqual(0.05);
    measured.push(`eye moved 0.2 L: largest difference of a posture's share from the bird that saw nothing ${(100 * worst).toFixed(2)} points`);
  });

  it('keeps the books of what was seen: fading, the bird moving step by step, another room, nonsense in', () => {
    const c = new GazeCircuit(1, null);
    c.see(nearCounts([23, 0], 10), 0, 0, EYE, 1000, L);
    // Fading with gaze.traceTauS.
    const tau = P('gaze.traceTauS') * 1000;
    expect(c.nearNow(EYE, 1000 + tau, L)[23]).toBeCloseTo(10 * Math.exp(-1), 9);
    // Spikes handed over later add to what is left.
    c.see(nearCounts([0], 4), 0, 0, EYE, 1000 + tau, L);
    expect(c.nearNow(EYE, 1000 + tau, L)[0]).toBeCloseTo(10 * Math.exp(-1) + 4, 9);
    // Nonsense counts and times change nothing.
    const before = c.exportState();
    c.see(nearCounts([5], Number.NaN), Number.NaN, -3, EYE, 1000 + tau, L);
    c.see(nearCounts([5]), 1, 1, EYE, Number.NaN, L);
    expect(c.exportState().trace).toEqual(before.trace);
    // The bird moves in small steps (here 0.02 L a call, as a walk does between two listen calls):
    // the trace stays while the eye is within gaze.eyeMovedLen of where it was laid down, and goes
    // once it is further, however small each step was.
    const step = 0.02 * L;
    for (let i = 1; i <= 2; i++) {
      const eye = { ...EYE, x: EYE.x + i * step };
      c.see(NOTHING, 0, 0, eye, 1000 + tau + 50 * i, L);
      expect(c.nearNow(eye, 1000 + tau + 50 * i, L)[0], `step ${i}`).toBeGreaterThan(0);
    }
    const far = { ...EYE, x: EYE.x + 3 * step };
    c.see(NOTHING, 0, 0, far, 1000 + tau + 150, L);
    expect(Math.max(...c.nearNow(far, 1000 + tau + 150, L))).toBe(0);
    // New spikes are directions from here.
    c.see(nearCounts([6]), 0, 0, far, 1000 + tau + 200, L);
    expect(c.nearNow(far, 1000 + tau + 200, L)[6]).toBe(NEAR_FULL);
    // In another room the directions mean nothing.
    c.see(NOTHING, 0, 0, { ...far, room: 'other' }, 1000 + tau + 250, L);
    expect(Math.max(...c.nearNow({ ...far, room: 'other' }, 1000 + tau + 250, L))).toBe(0);
    // The camera's view of the room does not move with the bird.
    c.see(NOTHING, 8, 0, far, 2000 + tau, L);
    expect(c.exportState().trace.left).toBe(8);
    c.see(NOTHING, 0, 0, { ...far, x: far.x + L }, 2000 + tau, L);
    expect(c.exportState().trace.left).toBe(8);
    expect(c.exportState().trace.eye).toEqual({ ...far, x: far.x + L });
  });
});

describe('gaze: the episode', () => {
  it('the quiet start lived in one go gives the same looks as stepping the engine every millisecond', () => {
    // The circuit carries its cells along their membrane curves up to just before the first spike
    // (GazeCircuit.quietSteps); here that is switched off and every millisecond is stepped.
    class Stepped extends GazeCircuit {
      protected override quietSteps(): number {
        return 0;
      }
    }
    let skipped = 0;
    class Counted extends GazeCircuit {
      protected override quietSteps(limit: number): number {
        const m = super.quietSteps(limit);
        skipped += m;
        return m;
      }
    }
    const inputs: Array<[string, Input | null]> = [
      ['nothing seen', null],
      ['near, ahead', { near: nearCounts([23, 0]) }],
      ['near, behind, weak', { near: nearCounts([11, 12], 0.5 * NEAR_FULL) }],
      ['camera', { camLeft: CAM_FULL, camRight: 0.4 * CAM_FULL }],
    ];
    let lived = 0;
    for (const [name, input] of inputs) {
      for (const seed of SEEDS) {
        const quick = new Counted(seed, null);
        const slow = new Stepped(seed, null);
        for (let i = 1; i <= 400; i++) {
          const t = i * 2200;
          const facing = i % 100 < 50 ? 1 : -1;
          if (input) {
            quick.see(input.near ?? NOTHING, input.camLeft ?? 0, input.camRight ?? 0, EYE, t - 200, L);
            slow.see(input.near ?? NOTHING, input.camLeft ?? 0, input.camRight ?? 0, EYE, t - 200, L);
          }
          const before = slow.net.t;
          expect(quick.choose(EYE, facing, t, L), `${name}, seed ${seed}, look ${i}`).toBe(slow.choose(EYE, facing, t, L));
          expect(quick.spikeCounts()).toEqual(slow.spikeCounts());
          lived += slow.net.t - before;
        }
        expect(quick.exportState()).toEqual(slow.exportState());
        expect(quick.net.t).toBe(slow.net.t);
      }
    }
    expect(skipped).toBeGreaterThan(0);
    const looks = inputs.length * SEEDS.length * 400;
    measured.push(`episode, four inputs x 1200 looks: ${(lived / looks).toFixed(1)} ms of circuit time per look, of which ${(skipped / looks).toFixed(1)} ms quiet start lived in one go; looks identical to stepping every ms`);
  });
});

describe('gaze: what the circuit keeps', () => {
  it('a saved circuit with traces in it goes on exactly where it stopped; a damaged save starts afresh', () => {
    // A history with everything in it: things seen near the eye and by the camera, looks facing
    // either way, the bird moving.
    const run = (c: GazeCircuit, from: number, to: number): number[] => {
      const out: number[] = [];
      for (let i = from; i < to; i++) {
        const t = i * 700;
        const eye = { ...EYE, x: EYE.x + (i % 40 < 20 ? 0 : 0.3 * L) };
        if (i % 3 === 0) c.see(nearCounts([i % 24, (i * 7) % 24], 3 + (i % 11)), i % 5, (i * 3) % 7, eye, t - 100, L);
        if (i % 2 === 0) out.push(c.choose(eye, i % 50 < 25 ? 1 : -1, t, L));
      }
      return out;
    };
    const whole = new GazeCircuit(4, null);
    const all = run(whole, 1, 1200);
    const cut = new GazeCircuit(4, null);
    const first = run(cut, 1, 600);
    const state = cut.exportState();
    expect(state.trace.eye).not.toBeNull();
    const restored = new GazeCircuit(4, JSON.parse(JSON.stringify(state)) as GazeState);
    expect([...first, ...run(restored, 600, 1200)]).toEqual(all);
    expect(restored.exportState()).toEqual(whole.exportState());
    // Damaged saves: the circuit starts as a new one.
    const fresh = JSON.stringify(new GazeCircuit(4, null).exportState());
    const broken: unknown[] = [
      { ...state, noise: state.noise.slice(1) },
      { ...state, adapt: state.adapt.map(() => -1) },
      { ...state, rng: [1, 2, 3] },
      { ...state, trace: { ...state.trace, near: state.trace.near.map(() => Number.NaN) } },
      { ...state, trace: { ...state.trace, eye: { room: 3, x: 0, y: 0 } } },
      { ...state, lastMs: 'soon' },
      { ...state, trace: null },
    ];
    for (const b of broken) expect(JSON.stringify(new GazeCircuit(4, b as GazeState).exportState())).toBe(fresh);
    // A damaged record of the last look only loses that record.
    const lost = new GazeCircuit(4, { ...state, last: { posture: 99, side: 0, looks: 1 } });
    expect(lost.exportState().last).toEqual({ posture: -1, side: 0, looks: 0 });
    expect(lost.exportState().noise).toEqual(state.noise);
    expect(lost.exportState().rng).toEqual(state.rng);
    // Readouts: the last look, its side and how many there were.
    const r = restored.readout();
    expect(r.looks).toBeGreaterThan(0);
    expect(r.last).toBeGreaterThanOrEqual(0);
    expect([1, -1]).toContain(r.side);
    expect(restored.spikeCounts().length).toBe(GAZE_POSTURES);
  });
});

// Round 2 (A11, A12): the population readout of the race's winner, and the far motion path.

/** A near view's light per direction: `base` everywhere, `level` in the given slices. */
function lightOf(slices: number[], level: number, base = 0.3): number[] {
  const out = new Array<number>(DIRS).fill(base);
  for (const s of slices) out[s] = level;
  return out;
}

/**
 * One trial a minute, as `trials`, with what the eye saw handed over as two views of the near
 * view 100 ms apart (the second one at the start of the minute): the change of light between them
 * is what the far trace takes. No TN spikes, no camera.
 */
function farTrials(facing: 1 | -1, before: number[] | null, after: number[] | null, afterMs: number, perSeed: number): number[] {
  const out: number[] = [];
  for (const seed of SEEDS) {
    const c = new GazeCircuit(seed, null);
    for (let i = 1; i <= perSeed; i++) {
      const t0 = i * MINUTE;
      if (before && after) {
        // Back to the first view long before (the change back from the last trial's second view fades out by then).
        c.see(NOTHING, 0, 0, EYE, t0 - 30_000, L, before);
        c.see(NOTHING, 0, 0, EYE, t0 - 100, L, before);
        c.see(NOTHING, 0, 0, EYE, t0, L, after);
      }
      out.push(c.choose(EYE, facing, t0 + afterMs, L));
    }
  }
  return out;
}

describe('gaze: the far motion path (change of light in the near view)', () => {
  it('keeps the books: the change between two views from the same place, nothing for a still view, a view from elsewhere only replaces the old one', () => {
    const c = new GazeCircuit(1, null);
    // The first view is no news.
    c.see(NOTHING, 0, 0, EYE, 1000, L, lightOf([11], 0.3));
    expect(Math.max(...c.farNow(EYE, 1000, L))).toBe(0);
    // The same view again (a still pointer): nothing.
    for (let i = 1; i <= 20; i++) c.see(NOTHING, 0, 0, EYE, 1000 + 10 * i, L, lightOf([11], 0.3));
    expect(Math.max(...c.farNow(EYE, 1200, L))).toBe(0);
    // A change: both ways count (brighter, then darker again).
    c.see(NOTHING, 0, 0, EYE, 1210, L, lightOf([11, 12], 0.5));
    c.see(NOTHING, 0, 0, EYE, 1210, L, lightOf([11], 0.3));
    const f = c.farNow(EYE, 1210, L);
    expect(f[11]).toBeCloseTo(0.4, 12);
    expect(f[12]).toBeCloseTo(0.4, 12);
    expect(f[0]).toBe(0);
    // The TN trace is not touched by it (what the escape reads stays TN only).
    expect(Math.max(...c.nearNow(EYE, 1210, L))).toBe(0);
    // It fades as the near trace does.
    const tau = P('gaze.traceTauS') * 1000;
    expect(c.farNow(EYE, 1210 + tau, L)[11]).toBeCloseTo(0.4 * Math.exp(-1), 9);
    // Nonsense in changes nothing.
    const before = c.exportState().trace;
    c.see(NOTHING, 0, 0, EYE, 1210, L, lightOf([3], Number.NaN));
    c.see(NOTHING, 0, 0, EYE, 1210, L, [0.1, 0.2]);
    expect(c.exportState().trace).toEqual(before);
    // The bird moves a little (0.02 L, within gaze.eyeMovedLen): the far trace stays, but the
    // change between a view from there and one from here is not counted (the view only moves).
    const near = { ...EYE, x: EYE.x + 0.02 * L };
    c.see(NOTHING, 0, 0, near, 1220, L, lightOf([5], 0.9));
    const g = c.farNow(near, 1220, L);
    expect(g[11]).toBeGreaterThan(0.39);
    expect(g[5]).toBe(0);
    // Further than gaze.eyeMovedLen: dropped, as the near trace is.
    const gone = { ...EYE, x: EYE.x + 0.2 * L };
    c.see(NOTHING, 0, 0, gone, 1230, L, lightOf([5], 0.9));
    expect(Math.max(...c.farNow(gone, 1230, L))).toBe(0);
    // Another room: nothing.
    c.see(NOTHING, 0, 0, { ...gone, room: 'other' }, 1240, L, lightOf([5], 0.1));
    expect(Math.max(...c.farNow({ ...gone, room: 'other' }, 1240, L))).toBe(0);
  });

  it('pulls the look to its side, graded with the size of the change; a still view pulls nothing; mirrored facing left', () => {
    const BEHIND = [11, 12];
    const mirror = (slices: number[]): number[] => slices.map((s) => (((11 - s) % 24) + 24) % 24);
    const behindSide = (g: number): boolean => gazePosture(g, 1).side === -1;
    const still = farTrials(1, lightOf(BEHIND, 0.6), lightOf(BEHIND, 0.6), 200, 300);
    const unseen = farTrials(1, null, null, 200, 300);
    // A still view: the very looks of a circuit that saw nothing.
    expect(still).toEqual(unseen);
    const shares: number[] = [];
    const figures: string[] = [];
    for (const change of [0.02, 0.05, 0.1, 0.2, 0.4]) {
      const looks = farTrials(1, lightOf(BEHIND, 0.3), lightOf(BEHIND, 0.3 + change), 200, 300);
      shares.push(share(looks, behindSide));
      figures.push(`${change}: ${pct(share(looks, behindSide))}`);
    }
    const none = share(unseen, behindSide);
    // Below gaze.far.at nothing; above it, more looks to that side the larger the change.
    expect(shares[0]).toBe(none);
    for (let i = 2; i < shares.length; i++) expect(shares[i] as number).toBeGreaterThanOrEqual((shares[i - 1] as number) - 0.02);
    expect(shares[3] as number).toBeGreaterThan(none + 0.15);
    // Never all of them: the race stays a race.
    expect(shares[4] as number).toBeLessThanOrEqual(0.9);
    // Facing left, with the mirrored directions: the same postures, mirrored.
    const right = farTrials(1, lightOf(BEHIND, 0.3), lightOf(BEHIND, 0.5), 200, 100);
    const left = farTrials(-1, lightOf(mirror(BEHIND), 0.3), lightOf(mirror(BEHIND), 0.5), 200, 100);
    expect(left).toEqual(right);
    measured.push(`far pull, seeds 1-3 x 300 trials, look 0.2 s after: change of light behind (slices 11, 12) -> side behind ${figures.join(', ')} (nothing seen ${pct(none)}; still view: looks identical to nothing seen); facing -1 mirrored: identical postures`);
  });
});

describe('gaze: the population readout of the winner', () => {
  it('sends the head within half a step of the winning posture, its side from the continuous angle', () => {
    const yawStep = P('gaze.yawStep');
    const pitchStep = P('gaze.pitchStep');
    let worstYaw = 0;
    let worstPitch = 0;
    let n = 0;
    let moved = 0;
    const distinct = new Set<string>();
    const inputs: Array<Input | null> = [null, { near: nearCounts([23, 0]) }, { near: nearCounts([11, 12], 0.5 * NEAR_FULL) }, { camLeft: CAM_FULL }];
    for (const input of inputs) {
      for (const seed of SEEDS) {
        const c = new GazeCircuit(seed, null);
        for (let i = 1; i <= 400; i++) {
          const t = i * 2200;
          const facing = i % 100 < 50 ? 1 : -1;
          if (input) c.see(input.near ?? NOTHING, input.camLeft ?? 0, input.camRight ?? 0, EYE, t - 200, L);
          const g = c.choose(EYE, facing, t, L);
          const aim = c.aim();
          if (g < 0) {
            expect(aim).toBeNull();
            continue;
          }
          expect(aim).not.toBeNull();
          if (aim === null) continue;
          const p = gazePosture(g, facing);
          expect(aim.g).toBe(g);
          const dy = Math.abs(aim.alpha - p.alpha) / yawStep;
          const dp = Math.abs(aim.pitch - p.headPitch) / pitchStep;
          expect(dy).toBeLessThan(0.5);
          expect(dp).toBeLessThan(0.5);
          expect(aim.side).toBe(gazeSide(aim.alpha, facing));
          expect(c.readout().side).toBe(aim.side);
          expect(c.readout().aim).toEqual({ alpha: aim.alpha, pitch: aim.pitch });
          worstYaw = Math.max(worstYaw, dy);
          worstPitch = Math.max(worstPitch, dp);
          if (dy > 0 || dp > 0) moved += 1;
          distinct.add(`${facing}/${aim.alpha}/${aim.pitch}`);
          n += 1;
        }
      }
    }
    expect(n).toBeGreaterThan(4000);
    // The readout does what it is for: most heads are not sent to the grid point itself.
    expect(moved / n).toBeGreaterThan(0.5);
    measured.push(`population readout, ${n} looks (nothing, near ahead, near behind weak, camera): largest offset from the winner's grid point ${worstYaw.toFixed(3)} yaw steps, ${worstPitch.toFixed(3)} pitch steps; off the grid point ${pct(moved / n)}; distinct targets ${distinct.size}`);
  });

  it('a saved circuit with a far trace and a last aim goes on exactly where it stopped; damaged far rows start afresh, a damaged aim loses only the last look', () => {
    const run = (c: GazeCircuit, from: number, to: number): number[] => {
      const out: number[] = [];
      for (let i = from; i < to; i++) {
        const t = i * 700;
        const eye = { ...EYE, x: EYE.x + (i % 40 < 20 ? 0 : 0.3 * L) };
        c.see(NOTHING, 0, 0, eye, t - 100, L, lightOf([i % 24, (i * 5) % 24], 0.3 + 0.05 * (i % 4)));
        if (i % 2 === 0) out.push(c.choose(eye, i % 50 < 25 ? 1 : -1, t, L));
      }
      return out;
    };
    const whole = new GazeCircuit(5, null);
    const all = run(whole, 1, 800);
    const cut = new GazeCircuit(5, null);
    const first = run(cut, 1, 400);
    const state = cut.exportState();
    expect(state.trace.view).not.toBeNull();
    expect(Math.max(...state.trace.far)).toBeGreaterThan(0);
    expect(state.aim).not.toBeNull();
    const restored = new GazeCircuit(5, JSON.parse(JSON.stringify(state)) as GazeState);
    expect([...first, ...run(restored, 400, 800)]).toEqual(all);
    expect(restored.exportState()).toEqual(whole.exportState());
    const fresh = JSON.stringify(new GazeCircuit(5, null).exportState());
    const broken: unknown[] = [
      { ...state, trace: { ...state.trace, far: state.trace.far.slice(1) } },
      { ...state, trace: { ...state.trace, far: state.trace.far.map(() => -1) } },
      { ...state, trace: { ...state.trace, far: undefined } },
      { ...state, trace: { ...state.trace, view: { eye: state.trace.view?.eye, light: [1] } } },
      { ...state, trace: { ...state.trace, view: { eye: { room: 'main', x: 'here', y: 0 }, light: state.trace.view?.light } } },
      { ...state, trace: { ...state.trace, view: undefined } },
    ];
    for (const b of broken) expect(JSON.stringify(new GazeCircuit(5, b as GazeState).exportState())).toBe(fresh);
    const lost = new GazeCircuit(5, { ...state, aim: { alpha: Number.NaN, pitch: 0 } });
    expect(lost.exportState().last).toEqual({ posture: -1, side: 0, looks: 0 });
    expect(lost.exportState().aim).toBeNull();
    expect(lost.exportState().trace).toEqual(state.trace);
  });
});

describe('gaze: guards added in fix round 2 (review nits)', () => {
  it('a view with light below 0 changes nothing, and what is saved still loads back unchanged', () => {
    const c = new GazeCircuit(1, null);
    c.see(NOTHING, 0, 0, EYE, 1000, L, lightOf([11], 0.3));
    c.see(NOTHING, 0, 0, EYE, 1010, L, lightOf([11, 12], 0.5));
    const before = c.exportState();
    c.see(NOTHING, 0, 0, EYE, 1010, L, lightOf([4], -0.5));
    expect(c.exportState().trace).toEqual(before.trace);
    const back = new GazeCircuit(1, JSON.parse(JSON.stringify(c.exportState())) as GazeState);
    expect(back.exportState()).toEqual(c.exportState());
  });

  it('the view kept for a loaded brain (lastView) is the view last handed over, with where it was seen from; none before any', () => {
    const c = new GazeCircuit(1, null);
    expect(c.lastView()).toBeNull();
    const light = lightOf([7], 0.6);
    c.see(NOTHING, 0, 0, EYE, 1000, L, light);
    expect(c.lastView()).toEqual({ eye: EYE, light });
    const back = new GazeCircuit(1, JSON.parse(JSON.stringify(c.exportState())) as GazeState);
    expect(back.lastView()).toEqual({ eye: EYE, light });
  });

  it('gazeHead: an angle that is not a number sends the head nowhere (level, ahead); finite ones are clamped to the neck', () => {
    for (const mode of ['perched', 'ground', 'flying', 'climbing'] as const) {
      for (const facing of [1, -1] as const) {
        expect(gazeHead(Number.NaN, 0.1, facing, mode)).toEqual({ headYaw: 0, headPitch: 0 });
        expect(gazeHead(0.4, Number.POSITIVE_INFINITY, facing, mode)).toEqual({ headYaw: 0, headPitch: 0 });
        const h = gazeHead(10, 5, facing, mode);
        expect(Number.isFinite(h.headYaw) && Number.isFinite(h.headPitch)).toBe(true);
        expect(Math.abs(h.headYaw)).toBeLessThanOrEqual(2.4);
        expect(Math.abs(h.headPitch)).toBeLessThanOrEqual(1);
      }
    }
  });
});
