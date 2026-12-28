/**
 * The habitat files: what this bird shows of itself (physical desktop pixels, the fields and
 * limits the neighbour's reader asks for) and what it takes from the neighbour's files (only
 * fresh, whole, well-formed samples). The samples are the ones the Jako project wrote on the
 * real desktop on 9 December 2026.
 */
import { describe, expect, it } from 'vitest';
import { Simulation } from '../../src/core/sim/simulation';
import { bodyBox } from '../../src/core/world/body';
import { Beat, HABITAT_MAX_BYTES, NEIGHBOUR_PARTS_MAX, HABITAT_PUBLISH_MS, HABITAT_READ_MS, HABITAT_STALE_MS, NEIGHBOUR_BOWL_DEPTH, buildOutside, buildPresence, noAnswer, parseNeighbour, parseNest, poseLabel, stillSeen } from '../../src/main/logic/habitat';
import { buildRoomLayouts } from '../../src/main/logic/rooms';

const EPOCH = Date.UTC(2026, 11, 1);
const JAKO =
  '{"version":1,"session":"2818bbc0c63b43e290b8fbce91d81041","id":"d5129eaabc054822ac502eed19582cfc","species":"Psittacus erithacus","sex":"Male","ageDays":365.75006944444442,"utcMs":1796853306133,"body":{"x":1335,"y":796,"width":204,"height":236},"pose":"perched","scaleFactor":1,"perch":{"x0":1295,"y0":954,"x1":1883,"y1":959}}';
const NEST =
  '{"version":1,"id":"shared-hollow-v1","session":"1d2c76fdb2ee4da680011e7b8d8fde32","utcMs":1796853305916,"body":{"x":3668,"y":835,"width":154,"height":187},"entrance":{"x":3712,"y":889,"width":63,"height":63},"floor":{"x":3748,"y":1005},"perch":{"x0":3751,"y0":953,"x1":3794,"y1":954},"opacity":0.22,"scaleFactor":1}';
const NOW = 1796853306133 + 400;
const OWN = 'papagan-1';

function snapshotOn(displays: Parameters<typeof buildRoomLayouts>[0], primary: number) {
  const layouts = buildRoomLayouts(displays, primary);
  const sim = Simulation.createNew({ seed: 9, nowRealMs: EPOCH, rooms: layouts.map((l) => l.room), tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  return { layouts, s: sim.snapshot() };
}

describe('habitat: what this bird shows', () => {
  it('body, branch and cups in physical pixels of the desktop, with everything the neighbour reads', () => {
    const { layouts, s } = snapshotOn([{ id: 1, workArea: { x: 0, y: 0, width: 1920, height: 1032 }, scaleFactor: 1 }], 1);
    const p = buildPresence(s, layouts, (q) => q, { id: OWN, session: 'abc', utcMs: NOW + 0.4, sex: 'Female' });
    expect(p).not.toBeNull();
    if (!p) return;
    expect(p.version).toBe(1);
    expect(p.id).toBe(OWN);
    expect(p.session).toBe('abc');
    expect(Number.isInteger(p.utcMs)).toBe(true);
    expect(p.sex).toBe('Female');
    expect(p.scaleFactor).toBe(1);
    expect(p.pose).toBe(poseLabel(s));
    // The outer box is the body with the room to turn round, the same both ways (no facing).
    const box = bodyBox({ x: s.bird.x, y: s.bird.y, mode: s.bird.mode, lengthDip: s.bird.lengthDip }, s.appearance.scale);
    // Whole pixels, never smaller than the body.
    for (const v of [p.body.x, p.body.y, p.body.width, p.body.height]) expect(Number.isInteger(v)).toBe(true);
    expect(p.body.x).toBeLessThanOrEqual(box.x);
    expect(p.body.y).toBeLessThanOrEqual(box.y);
    expect(p.body.x + p.body.width).toBeGreaterThanOrEqual(box.x + box.width);
    expect(p.body.y + p.body.height).toBeGreaterThanOrEqual(box.y + box.height);
    expect(p.body.width).toBeLessThanOrEqual(box.width + 2);
    const perch = s.surfaces.find((f) => f.id === 'stand-perch');
    expect(p.perch).toEqual({ x0: perch?.x0, y0: perch?.y0, x1: perch?.x1, y1: perch?.y1 });
    expect(p.bowls.map((b) => b.kind)).toEqual(['food', 'water']);
    expect(p.bowls.every((b) => b.radius > 0 && b.amount > 0)).toBe(true);
    // How far a bowl reaches down from its rim is said too, so a neighbour need not guess it.
    const cup = s.props.find((q) => q.kind === 'foodCup') as { heightDip: number };
    expect(p.bowls.every((b) => b.depth === Math.round(cup.heightDip))).toBe(true);
    // The neighbour's limits: size of the file, of the body and of the branch.
    const text = JSON.stringify(p);
    expect(text.length).toBeLessThan(HABITAT_MAX_BYTES);
    expect(p.body.width > 0 && p.body.width <= 8192 && p.body.height > 0 && p.body.height <= 8192).toBe(true);
    const span = Math.hypot(p.perch.x1 - p.perch.x0, p.perch.y1 - p.perch.y0);
    expect(span).toBeGreaterThanOrEqual(4);
    expect(span).toBeLessThanOrEqual(8192);
    // And it reads back by the same rules this side applies to the neighbour.
    expect(parseNeighbour(text, p.utcMs + 100, 'someone-else')?.body).toEqual(p.body);
  });

  it('a display that does not start at the origin and is scaled: the place on the desktop, in its pixels', () => {
    const { layouts, s } = snapshotOn(
      [
        { id: 1, workArea: { x: 0, y: 0, width: 1920, height: 1032 }, scaleFactor: 1 },
        { id: 2, workArea: { x: 1920, y: 100, width: 1280, height: 720 }, scaleFactor: 1.5 },
      ],
      2,
    );
    const layout = layouts.find((l) => l.room.primary);
    expect(layout?.bounds.x).toBe(1920);
    // Windows maps DIP to pixels display by display; here: the second display's own scale about its origin.
    const toPhysical = (q: { x: number; y: number }) => ({ x: 1920 + (q.x - 1920) * 1.5, y: 100 + (q.y - 100) * 1.5 });
    const p = buildPresence(s, layouts, toPhysical, { id: OWN, session: 'abc', utcMs: NOW, sex: 'Female' });
    const perch = s.surfaces.find((f) => f.id === 'stand-perch') as { x0: number; y0: number; x1: number };
    expect(p?.scaleFactor).toBe(1.5);
    expect(p?.perch.x0).toBeCloseTo(1920 + perch.x0 * 1.5, 6);
    expect(p?.perch.y0).toBeCloseTo(100 + perch.y0 * 1.5, 6);
    expect((p?.perch.x1 ?? 0) - (p?.perch.x0 ?? 0)).toBeCloseTo((perch.x1 - perch.x0) * 1.5, 6);
    // A bird whose room has no display shows nothing.
    expect(buildPresence(s, [], toPhysical, { id: OWN, session: 'abc', utcMs: NOW, sex: 'Female' })).toBeNull();
  });
});

describe('habitat: the parts of the drawn body', () => {
  it('each part as an upright rectangle in physical pixels, only from the window of the bird\'s room, inside the outer box', () => {
    const { layouts, s } = snapshotOn([{ id: 1, workArea: { x: 0, y: 0, width: 1920, height: 1032 }, scaleFactor: 1 }], 1);
    const meta = { id: OWN, session: 'abc', utcMs: NOW, sex: 'Female' as const };
    const L = s.bird.lengthDip * s.appearance.scale;
    const x = s.bird.x;
    const y = s.bird.y;
    const parts = [
      { part: 'body' as const, x: x - 0.19 * L, y: y - 0.43 * L, width: 0.38 * L, height: 0.38 * L },
      { part: 'head' as const, x: x + 0.01 * L, y: y - 0.65 * L, width: 0.24 * L, height: 0.24 * L },
      { part: 'tail' as const, x: x - 0.31 * L, y: y - 0.13 * L, width: 0.2 * L, height: 0.2 * L },
      { part: 'foot' as const, x: x - 0.06 * L, y: y - 0.06 * L, width: 0.12 * L, height: 0.12 * L },
    ];
    const toPhysical = (q: { x: number; y: number }) => ({ x: q.x * 1.5, y: q.y * 1.5 });
    const p = buildPresence(s, layouts, toPhysical, meta, { room: s.bird.room, parts });
    expect(p?.bodyParts?.map((b) => b.part)).toEqual(['body', 'head', 'tail', 'foot']);
    const layout = layouts.find((l) => l.room.key === s.bird.room);
    const ox = layout?.bounds.x ?? 0;
    const oy = layout?.bounds.y ?? 0;
    for (const [i, b] of (p?.bodyParts ?? []).entries()) {
      const c = parts[i] as (typeof parts)[number];
      for (const v of [b.x, b.y, b.width, b.height]) expect(Number.isInteger(v)).toBe(true);
      // Whole pixels around the rectangle, at most a pixel more on each side.
      expect(b.x).toBeLessThanOrEqual((ox + c.x) * 1.5);
      expect(b.x).toBeGreaterThan((ox + c.x) * 1.5 - 1);
      expect(b.y).toBeLessThanOrEqual((oy + c.y) * 1.5);
      expect(b.y + b.height).toBeGreaterThanOrEqual((oy + c.y + c.height) * 1.5);
      expect(b.width).toBeLessThanOrEqual(Math.ceil(c.width * 1.5) + 1);
      // Inside the outer box, which also holds the room to turn round.
      expect(b.x).toBeGreaterThanOrEqual((p?.body.x ?? 0) - 1);
      expect(b.x + b.width).toBeLessThanOrEqual((p?.body.x ?? 0) + (p?.body.width ?? 0) + 1);
    }
    // Together they cover far less than the outer box: its empty corners are not the bird.
    const area = (p?.bodyParts ?? []).reduce((a, b) => a + b.width * b.height, 0);
    expect(area).toBeLessThan(0.6 * (p?.body.width ?? 0) * (p?.body.height ?? 0));
    // A report from another room's window, or none: no parts (the outer box stays).
    expect(buildPresence(s, layouts, toPhysical, meta, { room: 'elsewhere', parts })?.bodyParts).toBeUndefined();
    expect(buildPresence(s, layouts, toPhysical, meta)?.bodyParts).toBeUndefined();
    expect(buildPresence(s, layouts, toPhysical, meta)?.body).toEqual(p?.body);
  });
});

describe('habitat: what is taken from the neighbour', () => {
  it("its body's parts (bodyParts): usable ones are kept, broken ones left out; solid in the room, its outline only seen", () => {
    const parts = [
      { part: 'body', x: 1380, y: 850, width: 100, height: 120 },
      { part: 'head', x: 1450, y: 800, width: 45, height: 55 },
      { part: 'claw', x: 1, y: 2, width: 3, height: 4 },
      { part: 'tail', x: 1, y: 2, width: 0, height: 4 },
      { part: 'wing', x: 'a', y: 2, width: 3, height: 4 },
      'x',
    ];
    const withParts = (v: unknown) => JAKO.replace('"pose":"perched"', `"pose":"perched","bodyParts":${JSON.stringify(v)}`);
    const n = parseNeighbour(withParts(parts), NOW, OWN);
    expect(n?.bodyParts).toEqual([parts[0], parts[1]]);
    expect(n?.body).toEqual({ x: 1335, y: 796, width: 204, height: 236 });
    // None given, none usable, or more than one bird can have: the outline alone, solid.
    expect(parseNeighbour(JAKO, NOW, OWN)?.bodyParts).toBeUndefined();
    expect(parseNeighbour(withParts([parts[2]]), NOW, OWN)?.bodyParts).toBeUndefined();
    expect(parseNeighbour(withParts('x'), NOW, OWN)?.bodyParts).toBeUndefined();
    expect(parseNeighbour(withParts(Array.from({ length: NEIGHBOUR_PARTS_MAX + 1 }, () => parts[0])), NOW, OWN)?.bodyParts).toBeUndefined();
    if (!n) return;
    const toRoom = (q: { x: number; y: number }) => ({ x: q.x / 2, y: q.y / 2 });
    const cmd = buildOutside('7', n, null, toRoom);
    expect(cmd.bodies[0]).toEqual({ id: 'neighbour', x: 1335 / 2, y: 398, width: 102, height: 118, solid: false });
    const solid = cmd.bodies.filter((b) => b.part === true);
    expect(solid).toEqual([
      { id: 'neighbour-body-0', x: 690, y: 425, width: 50, height: 60, part: true },
      { id: 'neighbour-head-1', x: 725, y: 400, width: 22.5, height: 27.5, part: true },
    ]);
    // Without parts: exactly as before.
    const plain = parseNeighbour(JAKO, NOW, OWN);
    expect(plain && buildOutside('7', plain, null, toRoom).bodies[0]).toEqual({ id: 'neighbour', x: 1335 / 2, y: 398, width: 102, height: 118 });
  });

  it('reads the real samples', () => {
    const n = parseNeighbour(JAKO, NOW, OWN);
    expect(n?.id).toBe('d5129eaabc054822ac502eed19582cfc');
    expect(n?.body).toEqual({ x: 1335, y: 796, width: 204, height: 236 });
    expect(n?.perch).toEqual({ x0: 1295, y0: 954, x1: 1883, y1: 959 });
    expect(n?.pose).toBe('perched');
    const nest = parseNest(NEST, NOW);
    expect(nest?.perch).toEqual({ x0: 3751, y0: 953, x1: 3794, y1: 954 });
    expect(nest?.entrance).toEqual({ x: 3712, y: 889, width: 63, height: 63 });
    expect(nest?.floor).toEqual({ x: 3748, y: 1005 });
  });

  it('drops what says nothing about now or is not whole', () => {
    const sample = JSON.parse(JAKO) as Record<string, unknown>;
    const with_ = (patch: Record<string, unknown>): string => JSON.stringify({ ...sample, ...patch });
    expect(parseNeighbour(JAKO, 1796853306133 + HABITAT_STALE_MS, OWN)).not.toBeNull();
    const bad: Array<[string, string, number]> = [
      ['stale', JAKO, 1796853306133 + HABITAT_STALE_MS + 1],
      ['from the future', JAKO, 1796853306133 - 1],
      ['empty', '', NOW],
      ['not JSON', '{"version":1,', NOW],
      ['a list', '[1,2]', NOW],
      ['another version', with_({ version: 2 }), NOW],
      ['no id', with_({ id: ' ' }), NOW],
      ['no session', with_({ session: 7 }), NOW],
      ['time as text', with_({ utcMs: '1796853306133' }), NOW],
      ['no body', with_({ body: null }), NOW],
      ['body with text', with_({ body: { x: '1335', y: 796, width: 204, height: 236 } }), NOW],
      ['flat body', with_({ body: { x: 1335, y: 796, width: 0, height: 236 } }), NOW],
      ['body off the desktop', with_({ body: { x: 9e9, y: 796, width: 204, height: 236 } }), NOW],
      ['too large', with_({ note: 'x'.repeat(HABITAT_MAX_BYTES) }), NOW],
      ['this bird itself', with_({ id: OWN }), NOW],
    ];
    for (const [name, raw, now] of bad) expect(parseNeighbour(raw, now, OWN), name).toBeNull();
    // A body without a usable branch is still a body.
    expect(parseNeighbour(with_({ perch: { x0: 1, y0: 1, x1: 2, y1: 1 } }), NOW, OWN)?.perch).toBeNull();
    const nest = JSON.parse(NEST) as Record<string, unknown>;
    expect(parseNest(JSON.stringify({ ...nest, perch: null }), NOW)).toBeNull();
    expect(parseNest(JSON.stringify({ ...nest, floor: { x: 'a', y: 1 } }), NOW)).toBeNull();
    expect(parseNest(NEST, NOW + HABITAT_STALE_MS + 1)).toBeNull();
  });

  it('tells the bird where those things are in its own room', () => {
    const n = parseNeighbour(JAKO, NOW, OWN);
    const nest = parseNest(NEST, NOW);
    // A room that starts at (100, 20) on a display scaled 1.25.
    const toRoom = (q: { x: number; y: number }) => ({ x: q.x / 1.25 - 100, y: q.y / 1.25 - 20 });
    const cmd = buildOutside('7', n, nest, toRoom);
    expect(cmd.type).toBe('outside');
    expect(cmd.room).toBe('7');
    expect(cmd.bodies).toHaveLength(1);
    expect(cmd.bodies[0]?.x).toBeCloseTo(1335 / 1.25 - 100, 9);
    expect(cmd.bodies[0]?.y).toBeCloseTo(796 / 1.25 - 20, 9);
    expect(cmd.bodies[0]?.width).toBeCloseTo(204 / 1.25, 9);
    expect(cmd.bodies[0]?.height).toBeCloseTo(236 / 1.25, 9);
    expect(cmd.perches.map((p) => p.id)).toEqual(['branch', 'nest-twig']);
    expect(cmd.perches[0]?.x1).toBeCloseTo(1883 / 1.25 - 100, 9);
    expect(buildOutside('7', null, null, toRoom)).toEqual({ type: 'outside', room: '7', bodies: [], perches: [], bowls: [] });
    // The simulation takes the command; what lies outside the room is simply not there for the bird.
    const sim = Simulation.createNew({ seed: 9, nowRealMs: EPOCH, rooms: [{ key: '7', widthDip: 1920, heightDip: 1032, primary: true }], tzOffsetMin: 0, name: '' });
    expect(sim.command(buildOutside('7', n, nest, (q) => q)).ok).toBe(true);
    expect(sim.snapshot().surfaces.filter((f) => f.outside).map((f) => f.id)).toEqual(['out:branch']);
  });

  it("the neighbour's bowls are solid things: with the depth it gives, or with the proportion of this bird's own bowls", () => {
    // Constructed: the real sample above is from before the neighbour published its bowls.
    const withBowls = JSON.stringify({
      ...(JSON.parse(JAKO) as Record<string, unknown>),
      bowls: [
        { kind: 'food', x: 1365.5, y: 973, radius: 30, amount: 37.8, unit: 'g' },
        { kind: 'water', x: 1807.5, y: 973, radius: 30, depth: 21, amount: 38.9, unit: 'mL' },
        { kind: 'food', x: 'left', y: 973, radius: 30 },
        { kind: 'food', x: 1500, y: 973, radius: 0 },
      ],
    });
    const n = parseNeighbour(withBowls, NOW, OWN);
    expect(n?.bowls).toEqual([
      { x: 1365.5, y: 973, radius: 30, depth: null, bounds: null, kind: 'food', amount: 37.8 },
      { x: 1807.5, y: 973, radius: 30, depth: 21, bounds: null, kind: 'water', amount: 38.9 },
    ]);
    const cmd = buildOutside('7', n, null, (q) => q);
    expect(cmd.bodies.map((b) => b.id)).toEqual(['neighbour', 'bowl-0', 'bowl-1']);
    expect(cmd.bodies[0]?.thing).toBeUndefined();
    expect(cmd.bodies[1]).toEqual({ id: 'bowl-0', x: 1335.5, y: 973, width: 60, height: 30 * NEIGHBOUR_BOWL_DEPTH, thing: true });
    expect(cmd.bodies[2]).toEqual({ id: 'bowl-1', x: 1777.5, y: 973, width: 60, height: 21, thing: true });
    // The same bowls to look into and take from: nothing seen in them yet and nothing to take until
    // the neighbour says it keeps account of what is taken (`tookApplied`).
    expect(cmd.bowls).toEqual([
      { id: 'bowl-0', kind: 'food', x: 1365.5, rimY: 973, half: 30, depth: 30 * NEIGHBOUR_BOWL_DEPTH, contentY: null, available: 0, foodId: 'pellet' },
      { id: 'bowl-1', kind: 'water', x: 1807.5, rimY: 973, half: 30, depth: 21, contentY: null, available: 0 },
    ]);
    // No bowls said: none taken.
    expect(parseNeighbour(JAKO, NOW, OWN)?.bowls).toEqual([]);
  });

  it("a bowl whose outline the neighbour gives is solid exactly there (the file's x, y are the middle of that outline, not of the rim)", () => {
    // Body, pose and bowls as the neighbour's file gave them on the real desktop on 10 December
    // 2026 (read once, by hand); id, session and time are those of the sample above.
    const live = JSON.stringify({
      ...(JSON.parse(JAKO) as Record<string, unknown>),
      body: { x: 1604, y: 781, width: 200, height: 241 },
      pose: 'head-turned-back',
      bowls: [
        { kind: 'food', x: 1365.5, y: 973, radius: 30.5, amount: 33.4, unit: 'g', bounds: { x: 1335, y: 962, width: 61, height: 22 } },
        { kind: 'water', x: 1807.5, y: 973, radius: 30.5, amount: 33.7, unit: 'mL', bounds: { x: 1777, y: 962, width: 61, height: 22 } },
        { kind: 'food', x: 1500, y: 973, radius: 30.5, bounds: { x: 1470, y: 962, width: 0, height: 22 } },
      ],
    });
    const n = parseNeighbour(live, NOW, OWN);
    expect(n?.bowls.map((b) => b.bounds)).toEqual([{ x: 1335, y: 962, width: 61, height: 22 }, { x: 1777, y: 962, width: 61, height: 22 }, null]);
    const cmd = buildOutside('7', n, null, (q) => q);
    expect(cmd.bodies[1]).toEqual({ id: 'bowl-0', x: 1335, y: 962, width: 61, height: 22, thing: true });
    expect(cmd.bodies[2]).toEqual({ id: 'bowl-1', x: 1777, y: 962, width: 61, height: 22, thing: true });
    // Read from the rim instead, the same bowl lay 11 pixels lower: its top was not solid.
    expect(cmd.bodies[3]).toMatchObject({ id: 'bowl-2', x: 1469.5, y: 973, width: 61, thing: true });
    expect(cmd.bodies[3]?.height).toBeCloseTo(30.5 * NEIGHBOUR_BOWL_DEPTH, 9);
    // In a scaled room the outline is scaled like everything else.
    const half = buildOutside('7', n, null, (q) => ({ x: q.x / 2, y: q.y / 2 }));
    expect(half.bodies[1]).toEqual({ id: 'bowl-0', x: 667.5, y: 481, width: 30.5, height: 11, thing: true });
  });

  it('one failed read is not an absence: the last sample holds until it is too old', () => {
    const nest = parseNest(NEST, NOW);
    expect(nest).not.toBeNull();
    if (!nest) return;
    // The file is missing or half written at this instant (measured on 10 December 2026: the
    // nest file was not there at 6 of 3835 looks 25 ms apart, and 2 reads failed).
    expect(parseNest('', NOW + 300)).toBeNull();
    expect(stillSeen(parseNest('', NOW + 300), nest, NOW + 300)).toBe(nest);
    expect(stillSeen(null, nest, nest.utcMs + HABITAT_STALE_MS)).toBe(nest);
    // Its owner has gone: three seconds after its last sample nothing is seen any more.
    expect(stillSeen(null, nest, nest.utcMs + HABITAT_STALE_MS + 1)).toBeNull();
    expect(stillSeen(null, nest, nest.utcMs - 1)).toBeNull();
    expect(stillSeen(null, null, NOW)).toBeNull();
    // A new sample always replaces the old one.
    const newer = { ...nest, utcMs: nest.utcMs + 1000 };
    expect(stillSeen(newer, nest, NOW + 1000)).toBe(newer);
  });
});

describe('habitat: the first look after an opening', () => {
  it('no file and an old file are answers; one that cannot be read now or is not whole is none', () => {
    expect(noAnswer(null)).toBe(false);
    expect(noAnswer(JAKO)).toBe(false);
    expect(noAnswer(undefined)).toBe(true);
    expect(noAnswer('')).toBe(true);
    expect(noAnswer(JAKO.slice(0, 200))).toBe(true);
  });
});

describe('habitat: the beat of writing and reading', () => {
  // The host loop's 50 ms timer fired every 62.3 ms on the real desktop (10 December 2026: 193
  // files in 120 s, 623 ms apart, where 500 ms was meant).
  const TURN_MS = 62.3;
  const run = (periodMs: number, forMs: number): number[] => {
    const beat = new Beat(periodMs);
    const at: number[] = [];
    for (let t = 1000; t <= 1000 + forMs; t += TURN_MS) if (beat.due(t)) at.push(t);
    return at;
  };

  it('counts real time, not turns of the loop', () => {
    const shown = run(HABITAT_PUBLISH_MS, 60_000);
    const looked = run(HABITAT_READ_MS, 60_000);
    // Counting ten turns as 500 ms gave 96 files a minute.
    expect(shown.length).toBeGreaterThanOrEqual(119);
    expect(shown.length).toBeLessThanOrEqual(120);
    expect(looked.length).toBeGreaterThanOrEqual(239);
    expect(looked.length).toBeLessThanOrEqual(240);
    // No two files further apart than a period and one turn.
    for (let i = 1; i < shown.length; i++) expect((shown[i] ?? 0) - (shown[i - 1] ?? 0)).toBeLessThanOrEqual(HABITAT_PUBLISH_MS + TURN_MS + 1e-6);
    // The first call only starts the beat.
    expect(shown[0]).toBeGreaterThanOrEqual(1000 + HABITAT_PUBLISH_MS);
  });

  it('a failed write is due again on the next turn and does not move the beat; after a stall it starts again', () => {
    const beat = new Beat(500);
    expect(beat.due(0)).toBe(false);
    expect(beat.due(499)).toBe(false);
    expect(beat.due(500)).toBe(true);
    beat.again();
    expect(beat.due(562)).toBe(true);
    expect(beat.due(624)).toBe(false);
    expect(beat.due(1000)).toBe(true);
    // The loop stood still for five seconds: one turn is due, not ten in a row.
    expect(beat.due(6000)).toBe(true);
    expect(beat.due(6062)).toBe(false);
    expect(beat.due(6499)).toBe(false);
    expect(beat.due(6500)).toBe(true);
  });
});
