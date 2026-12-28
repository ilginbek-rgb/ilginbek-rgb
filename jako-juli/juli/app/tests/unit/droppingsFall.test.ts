/** A falling dropping is drawn along its way at every moment, not from step to step, and then lies where it lies. */
import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import type { Dropping, Snapshot } from '../../src/core/types';
import { droppingShape } from '../../src/renderer/overlay/layout';
import { DroppingsView } from '../../src/renderer/overlay/droppings';
import { desiredFps, FPS_ACTIVE } from '../../src/renderer/overlay/interp';
import { mockTimeline } from '../fixtures/mockSnapshots';

const TICK = P('sim.motionTickMs');
const G = P('world.gravityMps2');
const L = 205;
const dpm = L / P('world.bodyLengthM');
const base = { id: 7, room: 'main', bornSimMs: 1010, faecesG: 0.5, uratesG: 0.2, liquidMl: 0.3, tint: [80, 90, 40] as [number, number, number] };
/** As gravity has it, from (500, 300) with (0.8, -0.3) m/s at 1010 ms. */
const at = (ms: number): { x: number; y: number; vx: number; vy: number } => {
  const t = (ms - base.bornSimMs) / 1000;
  return { x: 500 + 0.8 * t * dpm, y: 300 + (-0.3 * t + (G * t * t) / 2) * dpm, vx: 0.8, vy: -0.3 + G * t };
};
const falling = (ms: number): Dropping => {
  const p = at(ms);
  return { ...base, x: p.x, y: p.y, surfaceId: '', fall: { vx: p.vx, vy: p.vy } };
};
const snap = (ms: number, d: Dropping): Snapshot => {
  const s = mockTimeline(0);
  return { ...s, tick: ms / TICK, simTimeMs: ms, paused: false, droppings: [d], bird: { ...s.bird, room: 'main', lengthDip: L } };
};

describe('a dropping on the screen', () => {
  it('is where gravity has it at any moment, hidden before it left, and lies on its mark after', () => {
    const view = new DroppingsView();
    expect(view.sync(snap(1050, falling(1050)), 'main')).toBe(true);
    const node = (): { x: number; y: number; shown: boolean; sx: number } => {
      const n = view.group.children[0]!;
      return { x: n.position.x, y: -n.position.y, shown: n.visible, sx: n.scale.x };
    };
    view.place(1000);
    expect(node().shown).toBe(false);
    for (const ms of [1012, 1031, 1050]) {
      view.place(ms);
      expect(node().shown).toBe(true);
      expect(node().x).toBeCloseTo(at(ms).x, 6);
      expect(node().y).toBeCloseTo(at(ms).y, 6);
    }
    // The next step has it on the ground already: until the moment drawn is there, it is still on its way.
    const ground = 400;
    const lying: Dropping = { ...base, x: 560, y: ground, surfaceId: 'ground' };
    view.sync(snap(1300, lying), 'main');
    view.place(1100);
    expect(node().y).toBeCloseTo(at(1100).y, 6);
    expect(node().y).toBeLessThan(ground);
    view.place(1300);
    const mark = droppingShape(lying, L);
    expect(node()).toEqual({ x: mark.cx, y: mark.cy, shown: true, sx: 1 });
    expect(view.group.children).toHaveLength(1);
    expect(view.sync(snap(1350, lying), 'main')).toBe(false);
    view.dispose();
  });

  it('is drawn at the full frame rate while it falls', () => {
    const s = snap(1050, falling(1050));
    expect(desiredFps(s, s, 'main')).toBe(FPS_ACTIVE);
    const lying = snap(1050, { ...falling(1050), fall: undefined });
    expect(desiredFps(lying, lying, 'main')).toBeLessThan(FPS_ACTIVE);
  });
});
