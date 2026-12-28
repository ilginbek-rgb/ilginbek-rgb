/**
 * A dropping leaves the bird's own vent as fast as the vent moves, in the air too, and falls (22 December 2026).
 * Nothing holds it back but the fill of the cloaca; what it falls onto it lies on.
 */
import * as fs from 'node:fs';
import * as path from 'node:path';
import { MeshStandardMaterial } from 'three';
import { describe, expect, it } from 'vitest';
import type { BehaviourState } from '../../src/core/behaviour/types';
import type { VoidResult } from '../../src/core/bio/kidney';
import { ventFrom } from '../../src/core/body/vent';
import { P } from '../../src/core/params';
import { makeEnvelope, parseEnvelope, serializeEnvelope } from '../../src/core/persist/envelope';
import { MIGRATIONS } from '../../src/core/persist/migrate';
import { Simulation } from '../../src/core/sim/simulation';
import { SCHEMA_VERSION } from '../../src/core/types';
import type { BioState, BirdKinematics, Dropping, SimEvent } from '../../src/core/types';
import { basePose, neutralPose } from '../../src/core/world/pose';
import { beginTravel, planFlight } from '../../src/core/world/travel';
import type { Travel } from '../../src/core/world/types';
import type { World } from '../../src/core/world/world';
import { createPlaceholderRig } from '../../src/renderer/rig';
import { readGlb } from '../../src/renderer/rig/glb';
import { buildSkinGeometry, readBakedBody } from '../../src/renderer/rig/modelSkin';

const EPOCH = Date.UTC(2026, 11, 1);
const ROOMS = [{ key: 'main', widthDip: 1920, heightDip: 1040, primary: true }];
const G = P('world.gravityMps2');
const RESULT = { faecesG: 0.5, uratesG: 0.2, liquidMl: 0.3, tint: [80, 90, 40] } as VoidResult;

interface Inner {
  world: World;
  brain: { bio: BioState; st: BehaviourState; hooks: never; applyMeta(): void; tryDefecate(): void };
}
const inner = (sim: Simulation): Inner => sim as unknown as Inner;
const newSim = (seed: number): Simulation => {
  const sim = Simulation.createNew({ seed, nowRealMs: EPOCH, rooms: ROOMS, tzOffsetMin: 0, name: '' });
  sim.setStrict(true);
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  sim.advanceSim(8.5 * 3600, { coarse: true });
  return sim;
};
/** Sends the bird on a flight to `u` of the ground. */
function fly(sim: Simulation, u: number): void {
  const { world, brain } = inner(sim);
  brain.st.travel = beginTravel(world, planFlight({ surfaceId: 'ground', u }), 0, brain.hooks);
  brain.applyMeta();
}
const fill = (sim: Simulation): void => {
  const c = inner(sim).brain.bio.cloaca;
  c.r += 0.3;
  c.wFaecal += 1;
};

describe('the vent of the core is the one drawn', () => {
  it('standing on wood, on the floor and flying, whatever the posture', () => {
    const root = path.resolve('assets', 'models');
    const glb = readGlb(new Uint8Array(fs.readFileSync(path.join(root, 'african-grey.glb'))));
    const { geometry } = buildSkinGeometry(glb, readBakedBody(new Uint8Array(fs.readFileSync(path.join(root, 'african-grey-baked.bin')))));
    const looks = { irisTone: 0.33, tailAdultFrac: 0, moulting: false, plumageCare: 1, scale: 1 } as never;
    let worst = 0;
    for (const mode of ['perched', 'ground', 'flying'] as const)
      for (const facing of [1, -1] as const)
        for (const [bodyPitch, crouch, tailLift, lean] of [[0, 0, 0, 0], [-0.12, 0.55, 0.8, 0], [-0.4, 0, 0, 0], [-0.6, 0, 0, 0], [0.64, 0, -0.2, 0], [0, 0, 1, 0], [0, 1, 0, 0], [0, 0, 0, 1]] as const) {
          const pose = neutralPose();
          basePose(pose, mode);
          Object.assign(pose, { bodyPitch, crouch, tailLift, lean });
          const heading = facing === 1 ? 0.5 : Math.PI - 0.5;
          const rig = createPlaceholderRig();
          rig.attachSkin!({ geometry, material: new MeshStandardMaterial(), feathers: new MeshStandardMaterial(), dispose: () => undefined } as never);
          rig.setPerchRadius!(0);
          const bird = { room: 'main', x: 600, y: 400, facing, heading, mode, surfaceId: 'p', lengthDip: 205, pose } as unknown as BirdKinematics;
          for (let i = 0; i < 90; i++) rig.update(bird, looks, 1 / 30);
          rig.object3d.updateWorldMatrix(true, true);
          const drawn = rig.ventPoint!()!;
          const v = ventFrom(pose, mode, facing, heading);
          worst = Math.max(worst, Math.hypot(600 + v.x * 205 - drawn.x, 400 - v.y * 205 - drawn.y));
        }
    // 1.5 DIP of 205 measured.
    expect(worst).toBeLessThan(2);
  });
});

describe('a dropping falls', () => {
  it('as gravity has it, the same in small steps and in large ones, and lies on the first thing under it', () => {
    const ends: { x: number; y: number }[] = [];
    for (const h of [0.01, 0.05, 2]) {
      const { world } = inner(newSim(3));
      world.state.droppings.length = 0;
      const d = world.addDropping(RESULT, 0, { x: 1200, y: 200, vx: 0.8, vy: -0.6, on: null, mode: 'flying' });
      const dpm = world.dipPerM;
      const seen: { t: number; x: number; y: number }[] = [];
      let t = 0;
      while (d.fall && t < 10) {
        t += h;
        world.fallDroppings(h, t * 1000);
        if (d.fall) seen.push({ t, x: d.x, y: d.y });
      }
      for (const s of seen) {
        expect(s.x).toBeCloseTo(1200 + 0.8 * s.t * dpm, 6);
        expect(s.y).toBeCloseTo(200 + (-0.6 * s.t + (G * s.t * s.t) / 2) * dpm, 6);
      }
      expect(d.fall).toBeUndefined();
      expect(d.surfaceId).toBe('ground');
      expect(d.y).toBe(world.surface('ground')!.y0);
      ends.push({ x: d.x, y: d.y });
    }
    // Where it lies differs by no more than its way in one piece of the fall.
    for (const e of ends) expect(Math.abs(e.x - ends[0]!.x)).toBeLessThan(0.8 * P('world.dropFallStepS') * 700);
  });

  it('onto a branch in its way, and into a bowl: the bowl is soiled', () => {
    const { world } = inner(newSim(3));
    const lands = (x: number, y: number): Dropping => {
      const d = world.addDropping(RESULT, 0, { x, y, vx: 0, vy: 0, on: null, mode: 'flying' });
      for (let i = 1; d.fall && i < 200; i++) world.fallDroppings(0.05, i * 50);
      return d;
    };
    const perch = world.surface('stand-perch')!;
    const mid = (perch.x0 + perch.x1) / 2;
    expect(lands(mid, perch.y0 - 200)).toMatchObject({ surfaceId: 'stand-perch', y: perch.y0 });
    const rim = world.surface('rim-water')!;
    expect(world.state.waterCup.contaminated).toBe(false);
    expect(lands((rim.x0 + rim.x1) / 2, rim.y0 - 200)).toMatchObject({ surfaceId: 'rim-water', y: rim.y0 });
    expect(world.state.waterCup.contaminated).toBe(true);
    expect(world.state.foodCup.contaminated).toBe(false);
  });

  it('a branch of the neighbour goes from under it: it falls on from there', () => {
    const sim = newSim(3);
    const { world } = inner(sim);
    world.setOutside([], [{ id: 'twig', x0: 300, y0: 500, x1: 500, y1: 500 }]);
    const d = world.addDropping(RESULT, 0, { x: 400, y: 300, vx: 0, vy: 0, on: null, mode: 'flying' });
    for (let i = 1; d.fall && i < 200; i++) world.fallDroppings(0.05, i * 50);
    expect(d).toMatchObject({ surfaceId: 'out:twig', y: 500 });
    world.setOutside([], [{ id: 'twig', x0: 300, y0: 500, x1: 500, y1: 500 }]);
    expect(d.fall).toBeUndefined();
    world.setOutside([], []);
    expect(d.fall).toEqual({ vx: 0, vy: 0 });
    for (let i = 1; d.fall && i < 200; i++) world.fallDroppings(0.05, i * 50);
    expect(d.surfaceId).toBe('ground');
  });
});

describe('nothing but the fill of the cloaca holds the reflex', () => {
  it('in the air it comes in the air, with the speed of the body, and the flight is the same as without it', () => {
    const track = (full: boolean): { path: string[]; drops: Dropping[]; speeds: number[]; body: { t: number; x: number; y: number }[]; born: number; inAir: boolean } => {
      const sim = newSim(5);
      sim.advanceSim(1);
      fly(sim, 0.15);
      const { world, brain } = inner(sim);
      const out = { path: [] as string[], drops: [] as Dropping[], speeds: [] as number[], body: [] as { t: number; x: number; y: number }[], born: 0, inAir: false };
      let asked = false;
      // This flight, not one the bird begins as soon as it has landed (24 Dec 2026, §304).
      const flight = brain.st.travel;
      for (let i = 0; i < 200 && brain.st.travel === flight; i++) {
        const tr = brain.st.travel as Travel;
        if (full && !asked && tr.phase === 'takeoff') {
          fill(sim);
          brain.tryDefecate();
          asked = true;
          expect(brain.st.micro[0]).toMatchObject({ id: 'defecate', held: 0 });
          expect(brain.st.paused).toBe(false);
        }
        const events: SimEvent[] = sim.advanceSim(0.05);
        const b = world.state.bird;
        out.path.push(`${tr.phase}:${b.x}:${b.y}:${b.heading}`);
        out.body.push({ t: sim.getState().simTimeMs, x: b.x, y: b.y });
        for (const e of events) if (e.type === 'dropping') {
          out.drops.push(e.dropping);
          out.born = e.dropping.bornSimMs;
          out.inAir = b.mode === 'flying';
        }
      }
      return out;
    };
    const a = track(false);
    const b = track(true);
    expect(a.drops).toHaveLength(0);
    expect(b.drops).toHaveLength(1);
    expect(b.inAir).toBe(true);
    expect(b.path).toEqual(a.path);
    // The speed it leaves with: that of the body, and the little the body's turning about its middle adds.
    const i = b.body.findIndex((p) => p.t >= b.born);
    const p0 = b.body[i - 1]!;
    const p1 = b.body[i]!;
    const dpm = 205 / P('world.bodyLengthM');
    const v = { x: (p1.x - p0.x) / dpm / ((p1.t - p0.t) / 1000), y: (p1.y - p0.y) / dpm / ((p1.t - p0.t) / 1000) };
    const f = b.drops[0]!.fall!;
    expect(Math.hypot(v.x, v.y)).toBeGreaterThan(1);
    expect(Math.hypot(f.vx - v.x, f.vy - v.y)).toBeLessThan(0.5);
  });

  it('on the rim of its bowl it comes at the threshold like anywhere else', () => {
    const sim = newSim(5);
    const { world, brain } = inner(sim);
    world.placeBird('rim-food', 0.5, 1);
    fill(sim);
    const voids = brain.st.stats.voids;
    for (let i = 0; i < 60 && brain.st.stats.voids === voids; i++) {
      expect(world.state.bird.surfaceId).toBe('rim-food');
      sim.advanceSim(0.05);
    }
    expect(brain.st.stats.voids).toBe(voids + 1);
  });
});

describe('schema 24: a dropping in the air is saved in the air', () => {
  it('saved in the middle of its fall it falls on as if nothing had been', () => {
    const sim = newSim(5);
    fly(sim, 0.15);
    let voided = false;
    for (let i = 0; i < 100 && !voided; i++) {
      if (inner(sim).brain.st.travel?.phase === 'takeoff' && inner(sim).brain.st.micro[0].id !== 'defecate') {
        fill(sim);
        inner(sim).brain.tryDefecate();
      }
      voided = sim.advanceSim(0.05).some((e) => e.type === 'dropping');
    }
    expect(voided).toBe(true);
    expect(sim.getState().world).toMatchObject({ droppings: expect.arrayContaining([expect.objectContaining({ surfaceId: '', fall: expect.anything() })]) });
    const parsed = parseEnvelope(serializeEnvelope(makeEnvelope(sim.getState(), EPOCH)));
    if (!parsed.ok) throw new Error(parsed.reasonTr);
    const back = Simulation.restore(parsed.envelope.state, { rooms: ROOMS, tzOffsetMin: 0 });
    for (let i = 0; i < 40; i++) expect(back.advanceSim(0.25)).toEqual(sim.advanceSim(0.25));
    expect(back.getState()).toEqual(sim.getState());
    for (const d of (back.getState().world as { droppings: Dropping[] }).droppings) expect(d.fall).toBeUndefined();
  });

  it('is the step from 23 to 24 and adds nothing: a dropping saved before lies', () => {
    const step = MIGRATIONS[23]!;
    expect(step.from).toBe(23);
    expect(SCHEMA_VERSION).toBeGreaterThanOrEqual(24);
    const old = { world: { droppings: [{ id: 1, x: 3, y: 4, surfaceId: 'ground' }] } };
    expect(step.up(old)).toEqual(old);
  });
});
