/**
 * The bird's own surroundings on the screen as its eye sees them (src/core/neuro/near.ts), and
 * what its brain makes of the pointer there (RN, TN in src/core/neuro/circuit.ts).
 *
 * Until 10 December 2026 a hand-written rule decided it: a pointer faster than 900 DIP/s within
 * 0.8-2.2 body lengths startled the bird, and dice chose between freezing and flight. The rule is
 * gone. The pointer is now a thing the eye sees; whether a pass startles the bird, sends it off
 * or is ignored comes from the startle cells and from what their synapses have learned. Nothing
 * here checks a rule of behaviour: the tests measure what the cells do with a pass, and that it
 * is the same for the same seed.
 */
import { describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { NeuralBrain } from '../../src/core/neuro/circuit';
import { BANDS } from '../../src/core/neuro/cochlea';
import { NEAR_DIRS, nearEmpty, nearEye, nearView, nearWay } from '../../src/core/neuro/near';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';

const L = 205;
const R = P('near.pointerRadiusLen') * L;
const FRAME_S = P('near.frameMs') / 1000;
/** The overlay sends the pointer at most this often (src/renderer/overlay/interaction.ts). */
const SAMPLE_S = 0.15;
const QUIET = Array.from({ length: BANDS }, () => -90);
const BODY = { stress: P('stress.baseline'), socialNeed: 0.2, asleep: false, vocalising: false };
const dark = (v: readonly number[]): number => v.reduce((s, c) => s + (1 - c), 0);

describe('what the eye sees of its surroundings', () => {
  it('a far pointer is a speck; a near one takes up more of the view, in the direction it is in', () => {
    expect(nearEmpty()).toEqual(new Array<number>(NEAR_DIRS).fill(1));
    expect(nearView(1e9, 0, R).every((c) => c > 0.999999)).toBe(true);
    // Straight above the eye (screen y grows downwards): 270°, the border of slices 17 and 18.
    const above = nearView(0, -2 * L, R);
    expect(above[17]).toBeCloseTo(above[18] as number, 12);
    expect(Math.min(above[17] as number, above[18] as number)).toBe(Math.min(...above));
    expect(above[0]).toBe(1);
    // Ten times nearer, far more of the view.
    expect(dark(nearView(0, -0.2 * L, R))).toBeGreaterThan(8 * dark(above));
    // Right of the eye: across the 0 / 360° border, both sides alike.
    const right = nearView(0.3 * L, 0, R);
    expect(right[0]).toBeCloseTo(right[NEAR_DIRS - 1] as number, 12);
    expect(right[0]).toBeLessThan(1);
    // On the eye itself it fills half of everything.
    expect(nearView(0, 0, R).filter((c) => c < 0.5).length).toBe(NEAR_DIRS / 2);
  });

  it('a way is cut into views of the eye`s time; a moving thing is a blur over what it crossed', () => {
    const from = { x: -L, y: -0.2 * L };
    const to = { x: L, y: -0.2 * L };
    const still = nearWay(from, to, 0, R);
    expect(still).toHaveLength(1);
    expect(still[0]?.cells).toEqual(nearView(to.x, to.y, R));
    expect(still[0]?.dtS).toBeCloseTo(FRAME_S, 12);
    const way = nearWay(from, to, SAMPLE_S, R);
    expect(way).toHaveLength(Math.round(SAMPLE_S / FRAME_S));
    expect(way.reduce((s, f) => s + f.dtS, 0)).toBeCloseTo(SAMPLE_S, 12);
    // Above the eye, halfway: the pointer crossed several slices in that view, none of them fully.
    const mid = way[Math.floor(way.length / 2)]?.cells ?? [];
    expect(mid.filter((c) => c < 1).length).toBeGreaterThan(2);
    expect(Math.min(...mid)).toBeGreaterThan(Math.min(...nearView(0, -0.2 * L, R)));
  });

  it('the eye is where the head is: ahead of and above the feet, and of the body in flight', () => {
    const at = { x: 1000, y: 900 };
    const right = nearEye({ ...at, facing: 1, mode: 'perched' }, L);
    const left = nearEye({ ...at, facing: -1, mode: 'perched' }, L);
    const flying = nearEye({ ...at, facing: 1, mode: 'flying' }, L);
    expect(right.x - at.x).toBeCloseTo(P('near.eyeForwardLen') * L, 9);
    expect(left.x - at.x).toBeCloseTo(-P('near.eyeForwardLen') * L, 9);
    expect(at.y - right.y).toBeCloseTo(P('near.eyeUpLen') * L, 9);
    expect(flying.x - at.x).toBeCloseTo(P('near.eyeForwardFlyLen') * L, 9);
    expect(at.y - flying.y).toBeCloseTo(P('near.eyeUpFlyLen') * L, 9);
  });
});

/** A brain that has lived 5 s in quiet. */
function freshBird(seed: number): NeuralBrain {
  const br = new NeuralBrain(seed, null);
  for (let i = 0; i < 5; i++) br.listen(QUIET, 1, BODY);
  return br;
}

/**
 * One pass of the pointer past the eye as the overlay sends it: from 3 body lengths on one side to
 * 3 on the other, `d` body lengths above the eye, at `v` DIP/s; then 1 s more. Counts startles.
 */
function pass(br: NeuralBrain, d: number, v: number): { startles: number; flees: number } {
  let startles = 0;
  let flees = 0;
  const step = (cells: number[], dtS: number): void => {
    br.seeNear(cells, dtS);
    const out = br.listen(QUIET, dtS, BODY);
    if (out.startle > 0) {
      startles += 1;
      if (out.flee) flees += 1;
    }
  };
  const at = (t: number): { x: number; y: number } => ({ x: -3 * L + v * t, y: -d * L });
  const durS = (6 * L) / v;
  let prev = at(0);
  step(nearView(prev.x, prev.y, R), FRAME_S);
  for (let t = SAMPLE_S; t < durS + SAMPLE_S; t += SAMPLE_S) {
    const next = at(Math.min(t, durS));
    for (const f of nearWay(prev, next, SAMPLE_S, R)) step(f.cells, f.dtS);
    prev = next;
  }
  for (let i = 0; i < 100; i++) step(nearView(prev.x, prev.y, R), FRAME_S);
  return { startles, flees };
}

describe('the pointer in the brain', () => {
  it('a bird that never saw it startles when it passes close and fast; not when it passes far off', () => {
    const rows: string[] = [];
    for (let seed = 1; seed <= 6; seed++) {
      const close = pass(freshBird(seed), 0.1, 900);
      const near = pass(freshBird(seed), 0.25, 900);
      const far = pass(freshBird(seed), 1, 900);
      const farther = pass(freshBird(seed), 2, 3000);
      rows.push(`seed ${seed}: 0.1 L ${close.startles}/${close.flees}, 0.25 L ${near.startles}/${near.flees}, 1 L ${far.startles}, 2 L ${farther.startles}`);
      expect(close.startles, `seed ${seed}`).toBeGreaterThan(0);
      expect(far.startles, `seed ${seed}`).toBe(0);
      expect(farther.startles, `seed ${seed}`).toBe(0);
    }
    console.log(`a pass at 900 DIP/s (startles/flights): ${rows.join('; ')}`);
  });

  it('seen again and again with nothing following, it startles no more; days without it bring the startle back', () => {
    const br = freshBird(1);
    const gap = (): void => br.rest(30);
    const first: number[] = [];
    for (let k = 0; k < 10; k++) {
      first.push(pass(br, 0.15, 900).startles > 0 ? 1 : 0);
      gap();
    }
    for (let k = 0; k < 50; k++) {
      pass(br, 0.15, 900);
      gap();
    }
    let late = 0;
    for (let k = 0; k < 10; k++) {
      late += pass(br, 0.15, 900).startles > 0 ? 1 : 0;
      gap();
    }
    const used = br.readout().nearReflexGain;
    // The startle synapses from the ear learn nothing from what the eye saw.
    expect(br.readout().reflexGain).toBe(1);
    expect(first.reduce((s, x) => s + x, 0)).toBeGreaterThanOrEqual(8);
    expect(late).toBe(0);
    expect(used).toBeLessThan(0.95);
    // Ten days without it (the synapses drift back with hab.recoverDays).
    br.rest(10 * 86_400);
    const back = br.readout().nearReflexGain;
    expect(back - used).toBeGreaterThan(0.6 * (1 - used));
    let again = 0;
    for (let k = 0; k < 5; k++) {
      again += pass(br, 0.15, 900).startles > 0 ? 1 : 0;
      gap();
    }
    expect(again).toBeGreaterThan(0);
    console.log(`passes 1-10 startled ${first.join('')}, 61-70: ${late}; gain ${used.toFixed(3)}, after 10 days ${back.toFixed(3)}, then startled ${again} of 5`);
  });

  it('a brain saved before it could see its surroundings loads with untouched synapses; the same passes give the same brain', () => {
    const a = freshBird(3);
    for (let k = 0; k < 6; k++) {
      pass(a, 0.15, 900);
      a.rest(30);
    }
    const saved = a.exportState();
    expect(saved).not.toBeNull();
    if (!saved) return;
    const { 'TN>ST': learned, ...older } = saved.weights;
    expect(learned).toBeDefined();
    const old = new NeuralBrain(3, { ...saved, weights: older });
    expect(old.awake).toBe(true);
    expect(old.readout().nearReflexGain).toBe(1);
    expect(new NeuralBrain(3, saved).readout().nearReflexGain).toBeCloseTo(a.readout().nearReflexGain, 12);
    const b = freshBird(3);
    for (let k = 0; k < 6; k++) {
      pass(b, 0.15, 900);
      b.rest(30);
    }
    expect(canonicalJson(b.exportState())).toBe(canonicalJson(saved));
  });
});

describe('the pointer and the bird', () => {
  const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }];

  /** The pointer passes the eye of the bird where it stands, as the overlay sends it; true if the bird startled, and whether it flew. */
  function swoop(sim: Simulation, d: number, v: number, dir: 1 | -1): { startled: boolean; flew: boolean } {
    const bird = sim.snapshot().bird;
    const eye = nearEye(bird, bird.lengthDip);
    const y = eye.y - d * bird.lengthDip;
    const x0 = eye.x - dir * 3 * bird.lengthDip;
    const durS = (6 * bird.lengthDip) / v;
    const s0 = sim.getStats().startles;
    let flew = false;
    sim.command({ type: 'pointer', room: bird.room, x: x0 + dir * 2, y, speedDipS: 0 });
    for (let t = SAMPLE_S; t < durS + SAMPLE_S; t += SAMPLE_S) {
      sim.advanceSim(SAMPLE_S);
      if (sim.snapshot().bird.mode === 'flying') flew = true;
      expect(sim.command({ type: 'pointer', room: bird.room, x: x0 + dir * v * Math.min(t, durS), y, speedDipS: v }).ok).toBe(true);
    }
    for (let i = 0; i < 30; i++) {
      sim.advanceSim(0.1);
      if (sim.snapshot().bird.mode === 'flying') flew = true;
    }
    const startled = sim.getStats().startles > s0;
    return { startled, flew: flew && startled };
  }

  it('with ear and camera closed, a pointer passing again and again over its head startles and sends off a bird that never saw it, then less and less', () => {
    const sim = Simulation.createNew({ seed: 1, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.setStrict(true);
    sim.command({ type: 'setBirdSize', lengthDip: L });
    sim.advanceSim(9 * 3600, { coarse: true });
    const startles: number[] = [];
    let flights = 0;
    let dir: 1 | -1 = 1;
    for (let k = 0; k < 90; k++) {
      // A moment when it stands on something and is not startled.
      let waited = 0;
      while (waited < 20 && (sim.snapshot().bird.mode === 'flying' || sim.snapshot().behaviour.id === 'startle')) {
        sim.advanceSim(0.5);
        waited += 0.5;
      }
      const r = swoop(sim, 0.15, 900, dir);
      startles.push(r.startled ? 1 : 0);
      if (r.flew) flights += 1;
      dir = dir === 1 ? -1 : 1;
      sim.advanceSim(Math.max(0.5, 30 - 4 - waited - (6 * L) / 900));
    }
    const sum = (a: number[]): number => a.reduce((s, x) => s + x, 0);
    const byTen = Array.from({ length: 9 }, (_, i) => sum(startles.slice(10 * i, 10 * i + 10)));
    const gain = sim.snapshot().vitals.find((r) => r.key === 'brain.nearReflexGain')?.value as number;
    console.log(`pass over the head every 30 s: startles per 10 passes ${byTen.join(' ')}; flights ${flights}; pointer startle synapses ${gain}`);
    expect(byTen[0]).toBeGreaterThanOrEqual(8);
    expect(flights).toBeGreaterThan(0);
    expect(sum(startles.slice(60))).toBe(0);
    expect(gain).toBeLessThan(0.9);
    expect(sim.getStats().lockViolations).toBe(0);
  }, 120_000);

  it('the bird`s own move is no news: a pointer standing still where it was does not startle it from its new place', () => {
    const sim = Simulation.createNew({ seed: 2, nowRealMs: Date.UTC(2026, 11, 1), rooms: ROOMS, tzOffsetMin: 0, name: '' });
    sim.setStrict(true);
    sim.command({ type: 'setBirdSize', lengthDip: L });
    sim.advanceSim(9 * 3600, { coarse: true });
    const inner = sim as unknown as { world: { placeBird(surfaceId: string, u: number): void }; brain: { reset(events: unknown[]): void } };
    inner.brain.reset([]);
    inner.world.placeBird('stand-perch', 0.25);
    sim.advanceSim(0.5);
    // The pointer comes to rest 0.3 body lengths above the eye and stays there.
    const bird0 = sim.snapshot().bird;
    const eye0 = nearEye(bird0, L);
    sim.command({ type: 'pointer', room: bird0.room, x: eye0.x, y: eye0.y - 0.3 * L, speedDipS: 0 });
    sim.advanceSim(5);
    const s0 = sim.getStats().startles;
    // The bird is now further along its perch (as if it had walked there): seen from there the
    // pointer lies in another direction. Then the pointer twitches by 2 DIP.
    inner.brain.reset([]);
    inner.world.placeBird('stand-perch', 0.75);
    sim.advanceSim(0.05);
    const moved = sim.snapshot().bird;
    expect(Math.abs(moved.x - bird0.x)).toBeGreaterThan(0.5 * L);
    sim.command({ type: 'pointer', room: bird0.room, x: eye0.x + 2, y: eye0.y - 0.3 * L, speedDipS: 0 });
    sim.advanceSim(3);
    expect(sim.getStats().startles).toBe(s0);
  });
});
