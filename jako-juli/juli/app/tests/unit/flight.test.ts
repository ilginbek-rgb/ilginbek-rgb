/**
 * Flight: phase order (preparation, take-off, cruise, flare, toe wrap, settling), the body-centre
 * anchor while airborne, pose channels in their documented ranges and a full grip after landing.
 */
import { describe, expect, it } from 'vitest';
import { LABEL } from '../../src/core/behaviour/types';
import { nearEye } from '../../src/core/neuro/near';
import { P } from '../../src/core/params';
import { Simulation } from '../../src/core/sim/simulation';
import type { Snapshot } from '../../src/core/types';
import { POSE_RANGES, SCALAR_CHANNELS, poseInRange } from '../../src/core/world/pose';
import { flightCovered, flightMotionFor, flightRun } from '../../src/core/world/travel';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];

interface Tick {
  phase: string;
  label: string;
  snap: Snapshot;
  landed: string[];
}

interface Flight {
  ticks: Tick[];
  before: Snapshot;
  after: Snapshot;
}

const LABEL_OF: Record<string, string> = {
  preflight: 'kalkışa hazırlık',
  takeoff: 'kalkış',
  cruise: 'uçuş',
  flare: 'iniş yaklaşması',
  touchdown: 'konma',
  runout: 'konma',
  turn: LABEL.sidestep,
};

function isFly(snap: Snapshot): boolean {
  return snap.behaviour.phase.startsWith('fly:');
}

/** Runs the bird at the motion tick and cuts out every flight it makes by itself. */
function collectFlights(sim: Simulation, simSeconds: number): Flight[] {
  const flights: Flight[] = [];
  let before = sim.snapshot();
  let elapsed = 0;
  while (elapsed < simSeconds) {
    sim.advanceSim(0.25);
    elapsed += 0.25;
    const now = sim.snapshot();
    if (!isFly(now)) {
      before = now;
      continue;
    }
    const ticks: Tick[] = [{ phase: now.behaviour.phase.slice(4), label: now.behaviour.labelTr, snap: now, landed: [] }];
    let after = now;
    for (let guard = 0; guard < 4000; guard++) {
      const events = sim.advanceSim(0.05);
      elapsed += 0.05;
      after = sim.snapshot();
      const landed = events.flatMap((e) => (e.type === 'landed' ? [e.surfaceId] : []));
      if (!isFly(after)) {
        const last = ticks[ticks.length - 1];
        if (last) last.landed.push(...landed);
        break;
      }
      ticks.push({ phase: after.behaviour.phase.slice(4), label: after.behaviour.labelTr, snap: after, landed });
    }
    flights.push({ ticks, before, after });
    before = after;
  }
  return flights;
}

function phaseOrder(f: Flight): string[] {
  const order: string[] = [];
  for (const t of f.ticks) if (order[order.length - 1] !== t.phase) order.push(t.phase);
  return order;
}

describe('flightMotionFor: the speed along the way comes from the forces on the body', () => {
  it.each([
    [0.1, false],
    [0.4, false],
    [1.2, false],
    [4, false],
    [0.1, true],
    [0.4, true],
    [1.2, true],
  ])('covers a %f m way from rest to rest (setting off in the air: %s), the speed never changing at once', (lengthM, fromAir) => {
    const m = flightMotionFor(lengthM, fromAir);
    expect(flightCovered(m, 0)).toBe(0);
    expect(flightCovered(m, -1)).toBe(0);
    expect(flightCovered(m, m.totalS)).toBeCloseTo(lengthM, 9);
    expect(flightCovered(m, m.totalS + 5)).toBeCloseTo(lengthM, 12);
    expect(flightCovered(m, m.totalS + 5)).toBeLessThanOrEqual(lengthM);
    // Speed in every ms; its change from one ms to the next is the acceleration.
    const dt = 0.001;
    const push = fromAir ? 0 : P('flight.legPushMps') / P('flight.legPushS');
    const most = Math.max(push, P('flight.wingThrustMps2'), P('flight.flareDecelMps2'));
    let previous = 0;
    let lastV = 0;
    let fastest = 0;
    for (let a = dt; a <= m.totalS + 1e-9; a += dt) {
      const covered = flightCovered(m, a);
      expect(covered).toBeGreaterThanOrEqual(previous - 1e-12);
      const v = (covered - previous) / dt;
      expect(Math.abs(v - lastV) / dt).toBeLessThan(most * 1.05);
      fastest = Math.max(fastest, v);
      lastV = v;
      previous = covered;
    }
    // Never faster than cruising, and at rest on the place.
    expect(fastest).toBeLessThanOrEqual(P('move.flightMps') + 1e-9);
    expect(lastV).toBeLessThan(P('flight.flareDecelMps2') * 2 * dt + 1e-6);
  });

  it('starts off the perch with the legs, not at full speed', () => {
    expect(flightRun(P('flight.legPushS')).v).toBeCloseTo(P('flight.legPushMps'), 9);
    expect(flightRun(0.05 / 2).v).toBeLessThan(P('flight.legPushMps'));
  });

  it('sets off from hanging in the air with the wings alone: nothing under the feet to push from', () => {
    const dt = 0.001;
    // In the first ms the speed comes up by the thrust of the wings at rest, not by the push of the legs.
    expect(flightRun(dt, true).v / dt).toBeCloseTo(P('flight.wingThrustMps2'), 2);
    expect(flightRun(dt, true).v).toBeLessThan(flightRun(dt).v);
    expect(flightRun(P('flight.legPushS'), true).v).toBeLessThan(P('flight.legPushMps'));
    expect(flightMotionFor(0.4, true).totalS).toBeGreaterThan(flightMotionFor(0.4).totalS);
  });
});

describe('flights of the living bird', () => {
  const sim = Simulation.createNew({ seed: 51, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
  sim.setStrict(true);
  sim.advanceSim(8.5 * 3600, { coarse: true });
  const flights = collectFlights(sim, 3 * 3600);
  const complete = flights.filter((f) => phaseOrder(f).includes('touchdown'));
  const length = sim.snapshot().bird.lengthDip;

  it('flies several times in three waking hours', () => {
    expect(complete.length).toBeGreaterThanOrEqual(5);
    expect(sim.getStats().lockViolations).toBe(0);
  });

  it('phases come in the order preparation, take-off, cruise, flare, landing; a flight is never cut short in the air', () => {
    // Last, where the way ends turned the other way: the body comes round on its feet (schema 17, 17 Dec 2026;
    // in the living bird about 1 flight in 130, TEST-SONUCLARI §302). Only a bird that has landed and stands turns.
    const full = ['preflight', 'takeoff', 'cruise', 'flare', 'touchdown', 'runout', 'turn'];
    for (const f of flights) {
      const order = phaseOrder(f);
      const indexes = order.map((p) => full.indexOf(p));
      expect(indexes.every((i) => i >= 0), order.join('>')).toBe(true);
      expect(indexes.every((i, k) => k === 0 || i > (indexes[k - 1] ?? -1)), order.join('>')).toBe(true);
      // Once off the perch the whole sequence runs: only the preparation can be abandoned.
      if (order.includes('takeoff')) {
        for (const p of ['cruise', 'flare', 'touchdown']) expect(order, order.join('>')).toContain(p);
      }
      if (order.includes('turn')) expect(order, order.join('>')).toContain('touchdown');
      for (const t of f.ticks) {
        if (t.phase !== 'turn') continue;
        expect(t.snap.bird.mode).not.toBe('flying');
        expect(t.snap.bird.surfaceId).not.toBeNull();
      }
      for (const t of f.ticks) expect(t.label === LABEL_OF[t.phase] || t.label === 'dışkılama', `${t.phase}: ${t.label}`).toBe(true);
    }
  });

  it('is airborne exactly from take-off until the toes have wrapped, with the anchor inside the room', () => {
    for (const f of complete) {
      let airTicks = 0;
      for (const t of f.ticks) {
        const b = t.snap.bird;
        if (t.phase === 'preflight') {
          expect(b.mode).not.toBe('flying');
          expect(b.surfaceId).not.toBeNull();
        } else if (t.phase === 'takeoff' || t.phase === 'cruise' || t.phase === 'flare') {
          expect(b.mode).toBe('flying');
          expect(b.surfaceId).toBeNull();
          airTicks += 1;
        } else if (t.phase === 'runout') {
          expect(b.mode).toBe('ground');
          expect(b.surfaceId).toBe('ground');
        }
        expect(b.x).toBeGreaterThanOrEqual(0);
        expect(b.x).toBeLessThanOrEqual(1920);
        expect(b.y).toBeGreaterThanOrEqual(0);
        expect(b.y).toBeLessThanOrEqual(1040);
      }
      // 0.3 .. 8 s in the air for a room about 4.5 m wide.
      expect(airTicks * 0.05).toBeGreaterThan(0.3);
      expect(airTicks * 0.05).toBeLessThan(8);
      expect(f.after.bird.mode).not.toBe('flying');
      expect(f.after.bird.surfaceId).not.toBeNull();
    }
  });

  it('reports each landing once, on the surface the bird then stands on', () => {
    for (const f of complete) {
      const landed = f.ticks.flatMap((t) => t.landed);
      expect(landed).toHaveLength(1);
      const touchdown = f.ticks.filter((t) => t.phase === 'touchdown');
      const lastTouch = touchdown[touchdown.length - 1];
      expect(lastTouch?.snap.bird.surfaceId ?? f.after.bird.surfaceId).toBe(landed[0]);
    }
  });

  it('moves along a continuous path at a plausible speed and never jumps while airborne', () => {
    const dipPerM = length / 0.33;
    for (const f of complete) {
      const air = f.ticks.filter((t) => t.snap.bird.mode === 'flying');
      let path = 0;
      for (let i = 1; i < air.length; i++) {
        const a = air[i - 1]?.snap.bird;
        const b = air[i]?.snap.bird;
        if (!a || !b) continue;
        const step = Math.hypot(b.x - a.x, b.y - a.y);
        expect(step / dipPerM / 0.05).toBeLessThan(12); // m/s
        path += step;
      }
      const speed = path / dipPerM / (air.length * 0.05);
      expect(speed).toBeGreaterThan(0.3);
      expect(speed).toBeLessThan(10);
    }
  });

  it('wings, tail and legs do what the phase says, inside the documented channel ranges', () => {
    for (const f of complete) {
      const of = (phase: string) => f.ticks.filter((t) => t.phase === phase).map((t) => t.snap.bird.pose);
      for (const t of f.ticks) {
        expect(poseInRange(t.snap.bird.pose)).toBe(true);
        for (const key of SCALAR_CHANNELS) {
          const [lo, hi] = POSE_RANGES[key];
          expect(t.snap.bird.pose[key]).toBeGreaterThanOrEqual(lo);
          expect(t.snap.bird.pose[key]).toBeLessThanOrEqual(hi);
        }
      }
      const cruise = of('cruise');
      const flare = of('flare');
      const lastCruise = cruise[cruise.length - 1];
      const lastFlare = flare[flare.length - 1];
      expect(lastCruise?.wingSpread ?? 0).toBeGreaterThan(0.85);
      expect(lastCruise?.bodyPitch ?? 0).toBeLessThan(0);
      // Flare: nose up, tail fanned, legs thrown forward, toes open.
      expect(lastFlare?.bodyPitch ?? 0).toBeGreaterThan(0.4);
      expect(lastFlare?.tailFan ?? 0).toBeGreaterThan(0.6);
      expect(lastFlare?.legsForward ?? 0).toBeGreaterThan(0.6);
      expect(lastFlare?.footL.grip ?? 1).toBeLessThan(0.3);
      // Wingbeats are visible during the flight.
      const flaps = [...of('takeoff'), ...cruise].map((p) => p.wingFlap);
      expect(Math.max(...flaps) - Math.min(...flaps)).toBeGreaterThan(1);
    }
  });

  it('grips fully after landing on a perch and folds the wings again', () => {
    let perchLandings = 0;
    for (const f of complete) {
      if (f.after.bird.mode !== 'perched') continue;
      perchLandings += 1;
      expect(f.after.bird.pose.footL.grip).toBe(1);
      expect(f.after.bird.pose.footR.grip).toBe(1);
    }
    expect(perchLandings).toBeGreaterThan(0);
    // A few seconds later the wings are folded and the body is level again.
    sim.advanceSim(600, { coarse: true });
    for (let i = 0; i < 400 && isFly(sim.snapshot()); i++) sim.advanceSim(0.05);
    sim.advanceSim(3);
    const pose = sim.snapshot().bird.pose;
    if (!isFly(sim.snapshot())) expect(pose.wingSpread).toBeLessThan(0.5);
  });
});

describe('startle flight', () => {
  it('a pointer passing right over its head can send the bird off its perch; it lands and calms down', () => {
    // Whether it flies is up to its startle cells (tests/unit/near.test.ts): a bird that never saw
    // the pointer does, and less and less as it gets used to it. Here: that the flight it chooses
    // is flown, ends on something it can stand on, and breaks no lock.
    const sim = Simulation.createNew({ seed: 7, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: 'Deneme' });
    sim.setStrict(true);
    sim.advanceSim(9 * 3600, { coarse: true });
    let fled = 0;
    let passes = 0;
    for (let attempt = 0; attempt < 12 && fled === 0; attempt++) {
      // Wait for a quiet moment on a surface, then the pointer passes 0.1 body lengths over the eye.
      for (let i = 0; i < 4000 && (sim.snapshot().bird.mode === 'flying' || isFly(sim.snapshot())); i++) sim.advanceSim(0.05);
      const bird = sim.snapshot().bird;
      const L = bird.lengthDip;
      const eye = nearEye(bird, L);
      const y = eye.y - 0.1 * L;
      const x0 = eye.x - 3 * L;
      const v = 900;
      const durS = (6 * L) / v;
      passes += 1;
      sim.command({ type: 'pointer', room: bird.room, x: x0 + 2, y, speedDipS: 0 });
      for (let t = 0.15; t < durS + 4; t += 0.15) {
        sim.advanceSim(0.15);
        if (t < durS + 0.15) sim.command({ type: 'pointer', room: bird.room, x: x0 + v * Math.min(t, durS), y, speedDipS: v });
        if (sim.snapshot().bird.mode === 'flying' && sim.snapshot().behaviour.id === 'startle') {
          fled += 1;
          break;
        }
      }
      sim.advanceSim(30);
    }
    console.log(`startle flight: flew after ${passes} pass(es) over the head; startles ${sim.getStats().startles}`);
    expect(fled).toBeGreaterThan(0);
    expect(sim.getStats().startles).toBeGreaterThan(0);
    sim.advanceSim(60);
    expect(sim.snapshot().bird.surfaceId).not.toBeNull();
    expect(sim.getStats().lockViolations).toBe(0);
  });
});
