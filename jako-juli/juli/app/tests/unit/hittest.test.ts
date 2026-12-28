import { describe, expect, it } from 'vitest';
import { P } from '../../src/core/params';
import type { Dropping, Snapshot } from '../../src/core/types';
import { planVocal } from '../../src/renderer/overlay/audio';
import { hitTest } from '../../src/renderer/overlay/hitTest';
import { birdChanged, desiredFps, FPS_ACTIVE, FPS_IDLE, FPS_SLEEP, interpolateBird } from '../../src/renderer/overlay/interp';
import { droppingHit, droppingShape, foodFill, propRect, standAnchor, waterFill } from '../../src/renderer/overlay/layout';
import { createPlaceholderRig } from '../../src/renderer/rig';
import { MOCK_ROOM, MOCK_STILLS, mockTimeline } from '../fixtures/mockSnapshots';

const ROOM = MOCK_ROOM.key;
const still = (name: string): Snapshot => {
  const s = MOCK_STILLS[name];
  if (!s) throw new Error(`no still ${name}`);
  return s;
};
const idle = still('perchedIdle');
const prop = (s: Snapshot, kind: string) => {
  const p = s.props.find((it) => it.kind === kind);
  if (!p) throw new Error(`no ${kind}`);
  return p;
};
const centreOf = (s: Snapshot, kind: string): [number, number] => {
  const r = propRect(prop(s, kind));
  return [(r.x0 + r.x1) / 2, (r.y0 + r.y1) / 2];
};

describe('hitTest: empty desktop stays click-through', () => {
  it('returns null away from everything', () => {
    for (const [x, y] of [[20, 20], [640, 300], [300, 600], [1270, 10], [5, 715], [900, 250], [640, 715]] as const) {
      expect(hitTest(idle, ROOM, x, y), `${x},${y}`).toBeNull();
    }
  });

  it('returns null on furniture that has no action: perches, pole, tray, stand base', () => {
    const perch = idle.surfaces.find((f) => f.id === 'stand-perch');
    const pole = idle.surfaces.find((f) => f.kind === 'pole');
    const tray = idle.surfaces.find((f) => f.kind === 'tray');
    const wall = idle.surfaces.find((f) => f.id === 'wall-perch-left');
    if (!perch || !pole || !tray || !wall) throw new Error('fixture surfaces missing');
    expect(hitTest(idle, ROOM, perch.x0 + 60, perch.y0 + 8)).toBeNull();
    expect(hitTest(idle, ROOM, (wall.x0 + wall.x1) / 2, wall.y0 + 6)).toBeNull();
    expect(hitTest(idle, ROOM, pole.x0, (pole.y0 + pole.y1) / 2 + 40)).toBeNull();
    expect(hitTest(idle, ROOM, tray.x0 + 12, tray.y0 - 4)).toBeNull();
    expect(hitTest(idle, ROOM, prop(idle, 'stand').x + 80, prop(idle, 'stand').y - 3)).toBeNull();
  });

  it('keeps the interactive area a small part of the room in every still', () => {
    for (const [name, s] of Object.entries(MOCK_STILLS)) {
      let hits = 0;
      let n = 0;
      for (let y = 4; y < MOCK_ROOM.heightDip; y += 8) {
        for (let x = 4; x < MOCK_ROOM.widthDip; x += 8) {
          n++;
          if (hitTest(s, ROOM, x, y)) hits++;
        }
      }
      expect(hits / n, name).toBeLessThan(0.04);
      expect(hits, name).toBeGreaterThan(0);
    }
  });

  it('returns null for a room this window does not show and for bad coordinates', () => {
    const [fx, fy] = centreOf(idle, 'foodCup');
    expect(hitTest(idle, 'other-display', fx, fy)).toBeNull();
    expect(hitTest(idle, 'other-display', idle.bird.x, idle.bird.y - 30)).toBeNull();
    expect(hitTest(idle, ROOM, Number.NaN, 10)).toBeNull();
    expect(hitTest(idle, ROOM, 10, Number.POSITIVE_INFINITY)).toBeNull();
  });
});

describe('hitTest: targets', () => {
  it('finds the bird on its body and head', () => {
    const L = idle.bird.lengthDip;
    expect(hitTest(idle, ROOM, idle.bird.x, idle.bird.y - 0.24 * L)).toEqual({ kind: 'bird', id: 'bird' });
    expect(hitTest(idle, ROOM, idle.bird.x + 0.13 * L, idle.bird.y - 0.5 * L)).toEqual({ kind: 'bird', id: 'bird' });
    expect(hitTest(idle, ROOM, idle.bird.x, idle.bird.y - 1.2 * L)).toBeNull();
    expect(hitTest(idle, ROOM, idle.bird.x + 0.8 * L, idle.bird.y - 0.3 * L)).toBeNull();
  });

  it('finds the flying bird at its body centre anchor', () => {
    const s = still('cruiseDownstroke');
    expect(s.bird.mode).toBe('flying');
    expect(hitTest(s, ROOM, s.bird.x, s.bird.y)).toEqual({ kind: 'bird', id: 'bird' });
    expect(hitTest(s, ROOM, s.bird.x, s.bird.y + s.bird.lengthDip)).toBeNull();
  });

  it('uses the circles of the posed rig when they are supplied', () => {
    const circles = [{ x: 100, y: 100, r: 10 }];
    expect(hitTest(idle, ROOM, 104, 103, { birdCircles: circles })).toEqual({ kind: 'bird', id: 'bird' });
    expect(hitTest(idle, ROOM, idle.bird.x, idle.bird.y - 30, { birdCircles: circles })).toBeNull();
    expect(hitTest(idle, 'other-display', 104, 103, { birdCircles: circles })).toBeNull();
  });

  it('agrees with the real rig on the whole silhouette of every still', () => {
    const rig = createPlaceholderRig();
    for (const [name, s] of Object.entries(MOCK_STILLS)) {
      for (let i = 0; i < 90; i++) rig.update(s.bird, s.appearance, 1 / 30);
      const circles = rig.hitProxies();
      for (const c of circles) {
        expect(hitTest(s, ROOM, c.x, c.y, { birdCircles: circles }), name).toEqual({ kind: 'bird', id: 'bird' });
      }
    }
  });

  it('finds both cups and the toy with their prop ids', () => {
    const [fx, fy] = centreOf(idle, 'foodCup');
    const [wx, wy] = centreOf(idle, 'waterCup');
    const [tx, ty] = centreOf(idle, 'toy');
    expect(hitTest(idle, ROOM, fx, fy)).toEqual({ kind: 'foodCup', id: 'food-cup' });
    expect(hitTest(idle, ROOM, wx, wy)).toEqual({ kind: 'waterCup', id: 'water-cup' });
    expect(hitTest(idle, ROOM, tx, ty)).toEqual({ kind: 'toy', id: 'toy' });
    const r = propRect(prop(idle, 'foodCup'));
    expect(hitTest(idle, ROOM, r.x0 - 8, fy)).toBeNull();
    expect(hitTest(idle, ROOM, fx, r.y1 + 8)).toBeNull();
  });

  it('finds each dropping by id and nothing just beside it', () => {
    expect(idle.droppings.length).toBeGreaterThanOrEqual(5);
    for (const d of idle.droppings) {
      const shape = droppingShape(d, idle.bird.lengthDip);
      expect(hitTest(idle, ROOM, shape.cx, shape.cy)).toEqual({ kind: 'dropping', id: d.id });
      expect(hitTest(idle, ROOM, shape.cx + shape.ringR + 8, shape.cy)).toBeNull();
      expect(hitTest(idle, ROOM, shape.cx, shape.cy - 14)).toBeNull();
    }
  });

  it('ignores droppings that are not drawn', () => {
    const d = idle.droppings[0] as Dropping;
    const shape = droppingShape(d, idle.bird.lengthDip);
    expect(hitTest(idle, ROOM, shape.cx, shape.cy, { droppingsHidden: true })).toBeNull();
  });

  it('prefers the bird over what lies under it, and a dropping over a cup', () => {
    const d: Dropping = { id: 77, room: ROOM, x: idle.bird.x, y: idle.bird.y - 30, surfaceId: 'x', bornSimMs: 0, faecesG: 1, uratesG: 0.1, liquidMl: 1, tint: [90, 90, 60] };
    const [wx, wy] = centreOf(idle, 'waterCup');
    const inCup: Dropping = { ...d, id: 78, x: wx, y: wy + 3 };
    const s: Snapshot = { ...idle, droppings: [...idle.droppings, d, inCup] };
    expect(hitTest(s, ROOM, d.x, d.y - 4)?.kind).toBe('bird');
    expect(hitTest(s, ROOM, wx, wy)).toEqual({ kind: 'dropping', id: 78 });
  });

  it('is pure: the snapshot is not modified', () => {
    const before = JSON.stringify(idle);
    for (let x = 0; x < 1280; x += 40) hitTest(idle, ROOM, x, 400);
    expect(JSON.stringify(idle)).toBe(before);
  });
});

describe('overlay layout', () => {
  it('sizes a dropping from its three components', () => {
    const base: Dropping = { id: 1, room: ROOM, x: 100, y: 500, surfaceId: 's', bornSimMs: 0, faecesG: 1, uratesG: 0.1, liquidMl: 1, tint: [0, 0, 0] };
    const a = droppingShape(base, 140);
    expect(droppingShape({ ...base, liquidMl: 3 }, 140).ringR).toBeGreaterThan(a.ringR);
    expect(droppingShape({ ...base, uratesG: 0.3 }, 140).uratesR).toBeGreaterThan(a.uratesR);
    expect(droppingShape({ ...base, faecesG: 3 }, 140).faecesLen).toBeGreaterThan(a.faecesLen);
    expect(droppingShape(base, 260).ringR).toBeGreaterThan(a.ringR);
    // The mark lies ON the surface: its lower edge touches the surface line.
    expect(a.cy).toBeLessThan(base.y);
    const tiny = droppingShape({ ...base, faecesG: 0, uratesG: 0, liquidMl: 0 }, 80);
    expect(tiny.ringR).toBeGreaterThanOrEqual(8);
    expect(droppingHit({ ...base, faecesG: 0, uratesG: 0, liquidMl: 0 }, 80, tiny.cx + 5, tiny.cy)).toBe(true);
  });

  it('reads the cup levels', () => {
    expect(foodFill(prop(idle, 'foodCup'))).toBeCloseTo(0.5, 6);
    expect(waterFill(prop(idle, 'waterCup'))).toBeCloseTo(0.45, 6);
    expect(foodFill({ ...prop(idle, 'foodCup'), food: [] })).toBe(0);
    expect(foodFill({ ...prop(idle, 'foodCup'), food: [{ foodId: 'pellet', grams: 500 }] })).toBe(1);
    expect(waterFill({ ...prop(idle, 'waterCup'), waterCapacityMl: 0 })).toBe(0);
  });

  it('anchors the tag at the stand, or the lower right corner without one', () => {
    expect(standAnchor(idle, ROOM, 1280, 720)).toEqual({ x: prop(idle, 'stand').x, y: prop(idle, 'stand').y });
    expect(standAnchor(idle, 'other-display', 1000, 700)).toEqual({ x: 910, y: 694 });
  });
});

describe('snapshot interpolation and frame policy', () => {
  it('blends position and pose between snapshots of the same mode', () => {
    const a = mockTimeline(5).bird;
    const b = mockTimeline(5.05).bird;
    const m = interpolateBird(a, b, 0.5);
    expect(m.x).toBeCloseTo((a.x + b.x) / 2, 9);
    expect(m.pose.headPitch).toBeCloseTo((a.pose.headPitch + b.pose.headPitch) / 2, 9);
    expect(interpolateBird(a, b, 0).x).toBe(a.x);
    expect(interpolateBird(a, b, 1)).toBe(b);
    expect(interpolateBird(a, b, 7)).toBe(b);
  });

  it('takes the short way round the step cycle', () => {
    const a = mockTimeline(5).bird;
    const p = interpolateBird({ ...a, pose: { ...a.pose, stepPhase: 0.95 } }, { ...a, pose: { ...a.pose, stepPhase: 0.05 } }, 0.5).pose.stepPhase;
    expect(Math.min(p, 1 - p)).toBeLessThan(1e-9);
  });

  // Rewritten 22 Dec 2026 (TEST-SONUCLARI §190, §195): the change asked for in §190 itself. Until then
  // the newer snapshot was put at once ("never blends across a mode change"), and the drawn bird jumped
  // 63.7 DIP at a takeoff and stood there for 5 frames (note §17g, 1).
  it('across a mode change the body centre is blended and the anchor is the newer mode\'s; across rooms the newer snapshot is put at once', () => {
    const before = still('preFlightCrouch').bird;
    const after = still('takeOff').bird;
    expect(before.mode).not.toBe(after.mode);
    const centre = (b: typeof before): number => (b.mode === 'flying' ? b.y : b.y - P('world.centreHeightLen') * b.lengthDip);
    const mid = interpolateBird(before, after, 0.3);
    expect(mid.mode).toBe(after.mode);
    expect(mid.x).toBeCloseTo(before.x + (after.x - before.x) * 0.3, 9);
    expect(centre(mid)).toBeCloseTo(centre(before) + (centre(after) - centre(before)) * 0.3, 9);
    const other = { ...before, room: 'other' };
    expect(interpolateBird(before, other, 0.3)).toBe(other);
  });

  it('asks for frames only as fast as the bird needs', () => {
    const idleA = mockTimeline(1.0);
    const sleepA = mockTimeline(58);
    const sleepB = mockTimeline(58.05);
    expect(desiredFps(null, idleA, ROOM)).toBe(FPS_IDLE);
    expect(desiredFps(sleepA, sleepB, ROOM)).toBe(FPS_SLEEP);
    expect(desiredFps(mockTimeline(5), mockTimeline(5.05), ROOM)).toBe(FPS_ACTIVE);
    expect(desiredFps(null, still('cruiseDownstroke'), ROOM)).toBe(FPS_ACTIVE);
    expect(desiredFps(null, still('walkGround'), ROOM)).toBe(FPS_ACTIVE);
    expect(desiredFps(null, { ...idleA, paused: true }, ROOM)).toBe(0);
    expect(desiredFps(null, idleA, 'other-display')).toBe(0);
    expect(FPS_SLEEP).toBeLessThanOrEqual(5);
  });

  it('detects visible change only', () => {
    const a = mockTimeline(58).bird;
    expect(birdChanged(a, { ...a })).toBe(false);
    expect(birdChanged(a, { ...a, x: a.x + 1 })).toBe(true);
    expect(birdChanged(a, { ...a, facing: -1 })).toBe(true);
    expect(birdChanged(a, { ...a, pose: { ...a.pose, beakOpen: a.pose.beakOpen + 0.05 } })).toBe(true);
    expect(birdChanged(a, { ...a, pose: { ...a.pose, footR: { ...a.pose.footR, lift: 0.3 } } })).toBe(true);
  });
});

describe('procedural call plans', () => {
  const kinds = ['contactCall', 'whistle', 'squawk', 'chatter', 'beakGrind', 'alarm'] as const;

  it('are deterministic for a seed and vary between seeds', () => {
    for (const kind of kinds) {
      expect(planVocal(kind, 0.8, 42, 0.7)).toEqual(planVocal(kind, 0.8, 42, 0.7));
      expect(planVocal(kind, 0.8, 42, 0.7)).not.toEqual(planVocal(kind, 0.8, 43, 0.7));
    }
  });

  it('stay inside the requested duration with audible, finite parameters', () => {
    for (const kind of kinds) {
      for (const seed of [1, 2, 3, 99]) {
        const notes = planVocal(kind, 1.2, seed, 0.8);
        expect(notes.length, kind).toBeGreaterThan(0);
        for (const n of notes) {
          expect(n.at).toBeGreaterThanOrEqual(0);
          expect(n.at + n.durS).toBeLessThanOrEqual(1.2 + 0.2);
          expect(n.f0).toBeGreaterThan(200);
          expect(n.f0).toBeLessThan(8000);
          expect(n.f1).toBeGreaterThan(200);
          expect(n.gain).toBeGreaterThan(0);
          expect(n.gain).toBeLessThanOrEqual(1);
          expect(Number.isFinite(n.durS) && n.durS > 0).toBe(true);
        }
      }
    }
  });

  it('scale with loudness and are silent at zero', () => {
    const loud = planVocal('squawk', 0.5, 7, 1);
    const soft = planVocal('squawk', 0.5, 7, 0.25);
    expect(soft[0]?.gain).toBeCloseTo((loud[0]?.gain ?? 0) * 0.25, 9);
    expect(planVocal('alarm', 0.5, 7, 0).every((n) => n.gain === 0)).toBe(true);
  });

  it('sound different by kind: harsh calls are rough, grinding is quiet noise', () => {
    expect(planVocal('alarm', 0.6, 5, 1).some((n) => n.roughHz > 0 && n.wave === 'sawtooth')).toBe(true);
    expect(planVocal('whistle', 0.6, 5, 1).every((n) => n.source === 'tone' && n.wave === 'sine' && n.roughHz === 0)).toBe(true);
    const grind = planVocal('beakGrind', 1, 5, 1);
    expect(grind.every((n) => n.source === 'noise')).toBe(true);
    expect(Math.max(...grind.map((n) => n.gain))).toBeLessThan(0.15);
    expect(Math.max(...planVocal('alarm', 0.6, 5, 1).map((n) => n.gain))).toBeGreaterThan(0.4);
  });
});
