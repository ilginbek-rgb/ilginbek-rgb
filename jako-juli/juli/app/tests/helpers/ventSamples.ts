/**
 * Juli's side of the cross test of vent contact with Jako's program (Codex), 11 Dec 2026.
 *
 * Jako's sample (`tests/fixtures/ureme/jako-vent-v1.json`, copied from Codex's project: a 7-year-old
 * test male from its real drawer and publisher) is read by this program's own reader; Juli's body
 * then reports, BY HAND, her drawn vent where his is in the agreed common frame (mating.ts).
 * The alignment is artificial: it says nothing about behaviour, maturity or fertilisation. What
 * the samples show is this program's own publisher and contact measurement at three fixed times,
 * t0, t0 + 500 ms and t0 + 1000 ms, with his file read at each of those times.
 */
import * as fs from 'node:fs';
import * as path from 'node:path';
import { Simulation } from '../../src/core/sim/simulation';
import type { BodyReport } from '../../src/shared/ipc';
import { SURFACE } from '../../src/core/world/types';
import { buildPresence, ownVentAt, parseNeighbour } from '../../src/main/logic/habitat';
import type { NeighbourBird, Presence } from '../../src/main/logic/habitat';
import { buildRoomLayouts } from '../../src/main/logic/rooms';
import { PEER_TILT_DEG, VentContactTracker, ownCommon, peerCommon, ventDistance } from '../../src/main/logic/mating';

export const VENT_T0 = 1797008400000;
export const JULI_TEST_ID = 'juli-vent-test';
export const JULI_TEST_SESSION = 'juli-vent-test-session';
/** Relative to the project folder (tests and scripts run from there). */
export const FIXTURE_DIR = path.resolve('tests', 'fixtures', 'ureme');

export function jakoSampleAt(utcMs: number): NeighbourBird {
  const raw = JSON.parse(fs.readFileSync(path.join(FIXTURE_DIR, 'jako-vent-v1.json'), 'utf8')) as Record<string, unknown>;
  const read = parseNeighbour(JSON.stringify({ ...raw, utcMs }), utcMs, JULI_TEST_ID);
  if (!read) throw new Error("Jako's sample is not readable");
  return read;
}

export interface VentSample {
  file: string;
  presence: Presence;
  /** This program's own distance of the two vents in the common frame, physical px. */
  distancePx: number;
}

export function juliVentSamples(): VentSample[] {
  const layouts = buildRoomLayouts([{ id: 1, workArea: { x: 0, y: 0, width: 1920, height: 1032 }, scaleFactor: 1 }], 1);
  const sim = Simulation.createNew({ seed: 9, nowRealMs: Date.UTC(2026, 11, 1), rooms: layouts.map((l) => l.room), tzOffsetMin: 0, name: '' });
  sim.command({ type: 'setBirdSize', lengthDip: 205 });
  const s = structuredClone(sim.snapshot());
  const jako = jakoSampleAt(VENT_T0);
  const jv = jako.vent;
  if (!jv) throw new Error("Jako's sample has no vent");
  // Her branch's middle height chosen so that his vent lies at depth 0 in the common frame
  // (hers is at depth 0: she lives in her room's plane); then her vent is put on his.
  const t = (PEER_TILT_DEG * Math.PI) / 180;
  const p = jv.y + (Math.cos(t) * jv.z) / Math.sin(t);
  const target = peerCommon(jv, p);
  const perch = s.surfaces.find((f) => f.id === SURFACE.perch);
  if (!perch) throw new Error('no branch');
  perch.y0 = p;
  perch.y1 = p;
  // What the drawing reports: her vent put on his (room DIP = physical px here, depth 0).
  const drawn: BodyReport = { room: s.bird.room, parts: [], vent: { x: target.x, y: p + target.down, z: 0 } };
  const tracker = new VentContactTracker();
  const out: VentSample[] = [];
  for (let k = 0; k < 3; k++) {
    const at = VENT_T0 + 500 * k;
    const own = ownVentAt(s, layouts, (q) => q, drawn);
    if (!own) throw new Error('no vent');
    const his = jakoSampleAt(at);
    tracker.sample(at, own.vent, his, own.perchMidY);
    const presence = buildPresence(s, layouts, (q) => q, { id: JULI_TEST_ID, session: JULI_TEST_SESSION, utcMs: at, sex: 'Female', ventContact: tracker.current }, drawn);
    if (!presence) throw new Error('nothing published');
    const distancePx = his.vent ? ventDistance(ownCommon(own.vent, own.perchMidY), peerCommon(his.vent, own.perchMidY)) : Infinity;
    out.push({ file: `juli-vent-t${k}.json`, presence, distancePx });
  }
  return out;
}
