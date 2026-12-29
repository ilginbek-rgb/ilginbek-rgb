/**
 * Two birds touching inside the shared nest hollow (28 December 2026). The hollow lies behind the plane the birds
 * otherwise move in (`depthPx` in its file). Jako's file puts his vent at that depth while he is in it; this bird's
 * drawing does not move back, and both programs measured heights from this bird's own branch. The same point came out
 * more than 300 px apart, so no touch in the hollow could ever have been counted. Bands, written before the code:
 *  a. two made-up vents at one point of the hollow are less than 0.01 px apart, whatever the height of the support
 *     and the depth of the hollow, by this program's measure and by Jako's (his published formulas, with the two new
 *     numbers read as proposed);
 *  b. one in the hollow and one in the room in front of it are as far apart as the hollow is deep, never in contact;
 *  c. outside the hollow nothing changes: the same numbers as before, and nothing new in the file.
 */
import { describe, expect, it } from 'vitest';
import { Rng } from '../../src/core/rng';
import { Simulation } from '../../src/core/sim/simulation';
import type { Snapshot } from '../../src/core/types';
import { OUTSIDE_PREFIX } from '../../src/core/world/world';
import type { RoomLayout } from '../../src/main/logic/rooms';
import { buildOutside, buildPresence, ownVentAt, parseNeighbour, parseNest, supportIn } from '../../src/main/logic/habitat';
import type { NeighbourBird, Vent } from '../../src/main/logic/habitat';
import { OWN_DEPTH_DROP, PEER_TILT_DEG, VENT_CONTACT_PX, VentContactTracker, ownCommon, peerCommon, ventDistance } from '../../src/main/logic/mating';

const T = (PEER_TILT_DEG * Math.PI) / 180;
const NOW = Date.UTC(2026, 11, 28, 22);

/** A point of a body, from the support it stands on: x, how far down, how far towards the viewer. */
interface Place {
  x: number;
  down: number;
  z: number;
}
/** How this program draws and publishes that point: its own depth stays the one it is drawn with. */
const hers = (p: Place, supportY: number): Vent => ({ x: p.x, y: supportY + p.down + OWN_DEPTH_DROP * p.z, z: p.z });
/** How Jako's program does (EyeView.ToDesktop after AtDepth): turned by 21 degrees, moved back along the view. */
const his = (p: Place, supportY: number, depthPx: number): Vent => ({ x: p.x, y: supportY + Math.cos(T) * p.down + Math.sin(T) * p.z, z: depthPx + Math.cos(T) * p.z - Math.sin(T) * p.down });

/** Jako's own measure (VentContact.Observe with EyeView.FromDesktop and FromJuli), in px, with the support read as proposed. */
function jakoMeasures(mine: Vent, juli: Vent, anchorY: number, minePlane: number, juliDepthPx: number): number {
  // His axes in his world: right (1,0,0), up on the screen (0, cos, -sin), towards the viewer (0, sin, cos).
  const desk = (x: number, y: number, z: number): [number, number, number] => {
    const up = anchorY - y;
    const to = z - minePlane;
    return [x, up * Math.cos(T) + to * Math.sin(T), -up * Math.sin(T) + to * Math.cos(T)];
  };
  const a = desk(mine.x, mine.y, mine.z);
  const o = desk(juli.x, anchorY, 0);
  // Her depth goes along the view as his own does; the shear of her drawing is undone with the depth she is drawn with.
  const back: [number, number, number] = [0, juliDepthPx * Math.sin(T), juliDepthPx * Math.cos(T)];
  const b = [o[0] + back[0], o[1] + back[1] + anchorY - juli.y + 0.3 * juli.z, o[2] + back[2] + juli.z];
  return Math.hypot(a[0] - (b[0] as number), a[1] - (b[1] as number), a[2] - (b[2] as number));
}

const rng = new Rng(20261228);
const between = (a: number, b: number): number => a + (b - a) * rng.next();
const cases = Array.from({ length: 400 }, () => ({ p: { x: between(1150, 1450), down: between(-70, 0), z: between(-25, 25) }, supportY: between(300, 1400), branchY: between(300, 1400), depthPx: -320 * [1, 1.25, 1.5, 2][rng.int(4)]! }));

describe('a touch inside the hollow', () => {
  it('a. two vents at one point of the hollow are at one point for both programs', () => {
    let worstOwn = 0;
    let worstHis = 0;
    let before = Infinity;
    for (const c of cases) {
      const a = hers(c.p, c.supportY);
      const b = his(c.p, c.supportY, c.depthPx);
      worstOwn = Math.max(worstOwn, ventDistance(ownCommon(a, c.supportY, c.depthPx), peerCommon(b, c.supportY, c.depthPx)));
      worstHis = Math.max(worstHis, jakoMeasures(b, a, c.supportY, c.depthPx, c.depthPx));
      before = Math.min(before, ventDistance(ownCommon(a, c.branchY), peerCommon(b, c.branchY)));
    }
    console.log(`the same point of the hollow, ${cases.length} places: this program ${worstOwn.toExponential(1)} px, Jako's ${worstHis.toExponential(1)} px apart; as measured until now at least ${before.toFixed(0)} px`);
    expect(worstOwn).toBeLessThan(0.01);
    expect(worstHis).toBeLessThan(0.01);
    expect(before).toBeGreaterThan(VENT_CONTACT_PX);
  });

  it('b. one in the hollow and one in front of it do not touch, and each is as far off as the hollow is deep', () => {
    for (const c of cases) {
      const inside = his(c.p, c.supportY, c.depthPx);
      const outside = hers(c.p, c.supportY);
      expect(ventDistance(ownCommon(outside, c.supportY), peerCommon(inside, c.supportY, c.depthPx))).toBeCloseTo(-c.depthPx, 6);
      expect(ventDistance(ownCommon(outside, c.supportY, c.depthPx), peerCommon(his(c.p, c.supportY, 0), c.supportY, 0))).toBeCloseTo(-c.depthPx, 6);
    }
  });

  it('the stretch of contact uses both depths; a neighbour that gives none is in the plane of the room', () => {
    const c = cases[0]!;
    const him = (utcMs: number, depthPx?: number): NeighbourBird => ({ id: 'jako', session: 'j', utcMs, body: { x: 0, y: 0, width: 10, height: 10 }, perch: null, pose: null, bowls: [], sex: 'Male', vent: his(c.p, c.supportY, c.depthPx), ...(depthPx === undefined ? {} : { depthPx }) });
    const stretch = (depthPx: number | undefined, own: number): boolean => {
      const tr = new VentContactTracker();
      tr.sample(1000, hers(c.p, c.supportY), him(1000, depthPx), c.supportY, own);
      tr.sample(1500, hers(c.p, c.supportY), him(1500, depthPx), c.supportY, own);
      return tr.current !== null;
    };
    expect(stretch(c.depthPx, c.depthPx)).toBe(true);
    expect(stretch(c.depthPx, 0)).toBe(false);
    expect(stretch(undefined, 0)).toBe(false);
  });
});

describe('what the files say of it', () => {
  const NEST = {
    version: 1, id: 'shared-hollow-v1', session: 'n', utcMs: NOW, depthPx: -320,
    body: { x: 4, y: 560, width: 440, height: 472 }, entrance: { x: 100, y: 760, width: 270, height: 224 }, floor: { x: 214, y: 1000 },
    perch: { x0: 60, y0: 1010, x1: 420, y1: 1012 }, entranceRim: { x0: 108, y0: 982, x1: 370, y1: 983 },
    interior: { box: { x: 24, y: 590, width: 380, height: 410 }, floor: { x0: 24, y0: 1000, x1: 404, y1: 1000 }, clearHeight: 410 },
  };
  const layouts: RoomLayout[] = [];
  const sim = Simulation.createNew({ seed: 51, nowRealMs: NOW, rooms: [{ key: 'main', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  const nest = parseNest(JSON.stringify(NEST), NOW);
  sim.command(buildOutside('main', null, nest, (p) => p));
  const s = sim.snapshot();
  layouts.push({ room: { key: 'main', widthDip: 1920, heightDip: 1032, primary: true }, bounds: { x: 0, y: 0, width: 1920, height: 1032 }, scaleFactor: 1 } as unknown as RoomLayout);
  const meta = { id: 'juli', session: 's', utcMs: NOW, sex: 'Female' as const };
  const floor = s.surfaces.find((f) => f.id === `${OUTSIDE_PREFIX}nest-floor`)!;
  const inside: Snapshot = { ...s, bird: { ...s.bird, mode: 'perched', surfaceId: floor.id, x: 200, y: floor.y0 } };
  const drawn = { room: 'main', parts: [], vent: { x: 205, y: 960, z: -12 } };

  it('the depth of the hollow is read; one that is no usable number is not', () => {
    expect(nest?.depthPx).toBe(-320);
    for (const bad of [undefined, null, 'x', 1e9, Number.NaN]) expect(parseNest(JSON.stringify({ ...NEST, depthPx: bad }), NOW)?.depthPx).toBeUndefined();
  });

  it('a neighbour says how deep the support under it lies; one that does not say has none', () => {
    const raw = { version: 1, id: 'jako', session: 'j', utcMs: NOW, body: { x: 0, y: 0, width: 10, height: 10 } };
    expect(parseNeighbour(JSON.stringify({ ...raw, depthPx: -320 }), NOW, 'juli')?.depthPx).toBe(-320);
    for (const bad of [undefined, null, '5', 1e9]) expect(parseNeighbour(JSON.stringify({ ...raw, depthPx: bad }), NOW, 'juli')?.depthPx).toBeUndefined();
  });

  it('inside, this bird publishes the height and the depth of its support and measures from there; its vent stays as drawn', () => {
    const p = buildPresence(inside, layouts, (q) => q, { ...meta, nestDepthPx: -320 }, drawn);
    expect(p?.inNest).toBe(true);
    expect(p?.support).toEqual({ y: floor.y0, depthPx: -320 });
    expect(p?.vent).toEqual({ x: 205, y: 960, z: -12 });
    expect(ownVentAt(inside, layouts, (q) => q, drawn, -320)).toEqual({ vent: { x: 205, y: 960, z: -12 }, anchorY: floor.y0, depthPx: -320 });
    // The hollow's depth is not known: nothing is said of it.
    expect(buildPresence(inside, layouts, (q) => q, meta, drawn)?.support).toBeUndefined();
  });

  it('says how near and how far its drawn body reaches, on the axis of the hollow; not while that is unknown', () => {
    const parts = [{ part: 'body' as const, x: 190, y: 900, width: 40, height: 80 }];
    const seen = { ...drawn, parts, depth: { near: 22, far: -25 } };
    expect(buildPresence(s, layouts, (q) => q, { ...meta, nestDepthPx: -320 }, seen)?.bodyDepth).toEqual({ nearPx: 22, farPx: -25 });
    expect(buildPresence(inside, layouts, (q) => q, { ...meta, nestDepthPx: -320 }, seen)?.bodyDepth).toEqual({ nearPx: -298, farPx: -345 });
    expect(buildPresence(inside, layouts, (q) => q, meta, seen)?.bodyDepth).toBeUndefined();
    expect(buildPresence(s, layouts, (q) => q, meta, { ...drawn, parts })?.bodyDepth).toBeUndefined();
    // Another scale of the display: depth grows with the drawing.
    const wide = [{ ...layouts[0]!, scaleFactor: 1.5 }];
    expect(buildPresence(s, wide, (q) => ({ x: 1.5 * q.x, y: 1.5 * q.y }), meta, seen)?.bodyDepth).toEqual({ nearPx: 33, farPx: -37.5 });
  });

  it('the support is the one in the drawing, not where the bird is by now', () => {
    const parts = [{ part: 'body' as const, x: 190, y: 900, width: 40, height: 80 }];
    const seen = { ...drawn, parts, depth: { near: 22, far: -25 } };
    const all = { ...meta, nestDepthPx: -320 };
    const branch = s.surfaces.find((f) => f.id === 'stand-perch') ?? s.surfaces.find((f) => f.kind === 'perch')!;
    // Just gone in: the drawing still shows it on its branch, or in the air before.
    for (const place of [branch.id, null]) {
      const p = buildPresence(inside, layouts, (q) => q, all, { ...seen, place });
      expect(p?.inNest).toBe(true);
      expect(p?.support).toBeUndefined();
      expect(p?.bodyDepth).toEqual({ nearPx: 22, farPx: -25 });
      expect(ownVentAt(inside, layouts, (q) => q, { ...seen, place }, -320)).toMatchObject({ anchorY: (branch.y0 + branch.y1) / 2, depthPx: 0 });
    }
    // Just gone out: the drawing still shows it inside.
    const out = buildPresence(s, layouts, (q) => q, all, { ...seen, place: floor.id });
    expect(out?.inNest).toBeUndefined();
    expect(out?.support).toEqual({ y: floor.y0, depthPx: -320 });
    expect(out?.bodyDepth).toEqual({ nearPx: -298, farPx: -345 });
    expect(ownVentAt(s, layouts, (q) => q, { ...seen, place: floor.id }, -320)).toMatchObject({ anchorY: floor.y0, depthPx: -320 });
    // What it stood on is gone: nothing is said and nothing measured.
    const gone = buildPresence(inside, layouts, (q) => q, all, { ...seen, place: 'out:not-there' });
    expect(gone?.support).toBeUndefined();
    expect(gone?.bodyDepth).toBeUndefined();
    expect(ownVentAt(inside, layouts, (q) => q, { ...seen, place: 'out:not-there' }, -320)).toBeNull();
  });

  it('says of the file with the surfaces, by its time stamp, what the bird stands on in it; nothing when that is not known', () => {
    const branch = s.surfaces.find((f) => f.id === 'stand-perch') ?? s.surfaces.find((f) => f.kind === 'perch')!;
    expect(supportIn(s, layouts, (q) => q, floor.id, -320)).toEqual({ y: floor.y0, depthPx: -320 });
    for (const place of [branch.id, null]) expect(supportIn(inside, layouts, (q) => q, place, -320)).toBeNull();
    expect(supportIn(inside, layouts, (q) => q, floor.id)).toBeUndefined();
    expect(supportIn(inside, layouts, (q) => q, 'out:not-there', -320)).toBeUndefined();
    expect(supportIn(inside, [], (q) => q, floor.id, -320)).toBeUndefined();
    const mesh = { utcMs: NOW - 1700, support: { y: floor.y0, depthPx: -320 } };
    expect(buildPresence(s, layouts, (q) => q, { ...meta, drawnMesh: mesh }, drawn)?.drawnMesh).toEqual(mesh);
    expect(buildPresence(s, layouts, (q) => q, { ...meta, drawnMesh: { utcMs: NOW, support: null } }, drawn)?.drawnMesh).toEqual({ utcMs: NOW, support: null });
    expect(buildPresence(s, layouts, (q) => q, { ...meta, drawnMesh: null }, drawn)).not.toHaveProperty('drawnMesh');
  });

  it('inside, with the depth of the hollow unknown, no touch is measured', () => {
    expect(ownVentAt(inside, layouts, (q) => q, drawn)).toBeNull();
  });

  it('c. on its branch and in flight nothing changes: no support in the file, heights from the branch, no depth', () => {
    const perch = s.surfaces.find((f) => f.id === 'stand-perch') ?? s.surfaces.find((f) => f.kind === 'perch')!;
    for (const bird of [s.bird, { ...inside.bird, mode: 'flying' as const, surfaceId: null }]) {
      const at = { ...s, bird };
      expect(buildPresence(at, layouts, (q) => q, { ...meta, nestDepthPx: -320 }, drawn)?.support).toBeUndefined();
      expect(ownVentAt(at, layouts, (q) => q, drawn, -320)).toEqual({ vent: { x: 205, y: 960, z: -12 }, anchorY: (perch.y0 + perch.y1) / 2, depthPx: 0 });
    }
  });
});
