/**
 * The shared P3D1 file: the surfaces this bird's window draws (its branch, bowls, food, water and
 * the bird itself as posed now), as triangles, for the neighbouring bird's program. Agreed with
 * the Jako project on 11 December 2026 (its CLAUDE-ICIN.md, "Jako ve Juli için ortak 3B görme");
 * this app writes `papagan.p3d` next to `papagan.json`, Jako writes `jako.p3d`. Nothing of the
 * bird's inside, nor of the camera, microphone or desktop, goes into it.
 *
 * Binary, little-endian. Header of 52 bytes: 0 "P3D1"; 4 float64 utcMs (Unix ms); 12 the session
 * of the presence file, 32 ASCII hex characters; 44 uint32 vertex count V; 48 uint32 triangle
 * count T. Then V vertices of 16 bytes (float32 x, y, z; uint8 sRGB red, green, blue; uint8
 * group: 1 bird, 2 branch and hardware, 3 food bowl, 4 water bowl, 5 food, 6 water), then T
 * triangles of three uint32 vertex indices (from 0). x right, y down, in physical desktop
 * pixels; z towards the viewer at the same scale, 0 at the depth of the middle of the bird's own
 * branch. x and y are where the point is drawn on the screen. Pure: the shell supplies the
 * mapping and writes the file.
 */
export const P3D_MAGIC = 'P3D1';
export const P3D_HEADER_BYTES = 52;
export const P3D_MAX_VERTICES = 200_000;
export const P3D_MAX_TRIANGLES = 300_000;
/** A report of the drawn surfaces older than this is not written (the reader drops anything older than 3 s). */
export const SCENE_FRESH_MS = 2500;
/** How often the file is written: it is about 1 MB, and the reader takes it for 3 s. */
export const SCENE_WRITE_MS = 2000;

/** The drawn surfaces as an overlay reports them: room DIP, y down, z towards the viewer. */
export interface SceneReport {
  room: string;
  positions: Float32Array;
  colours: Uint8Array;
  indices: Uint32Array;
  /** The surface the bird stands on in this drawing (its id; null: on none). Not part of the P3D1 file. */
  place?: string | null;
}

/** Room DIP to physical pixels on the room's display: x' = ox + sx * x, y' = oy + sy * y; z' = sz * z. */
export interface SceneMap {
  ox: number;
  oy: number;
  sx: number;
  sy: number;
  sz: number;
}

/** A report as it came over IPC, or null when anything in it is out of shape. */
export function validSceneReport(raw: unknown): SceneReport | null {
  if (typeof raw !== 'object' || raw === null) return null;
  const r = raw as Record<string, unknown>;
  if (typeof r.room !== 'string' || r.room.length === 0 || r.room.length > 64) return null;
  const { positions, colours, indices } = r;
  if (!(positions instanceof Float32Array) || !(colours instanceof Uint8Array) || !(indices instanceof Uint32Array)) return null;
  const v = positions.length / 3;
  if (!Number.isInteger(v) || v < 1 || v > P3D_MAX_VERTICES || colours.length !== 4 * v) return null;
  const t = indices.length / 3;
  if (!Number.isInteger(t) || t > P3D_MAX_TRIANGLES) return null;
  for (let i = 0; i < positions.length; i++) if (!Number.isFinite(positions[i] as number)) return null;
  for (let i = 0; i < indices.length; i++) if ((indices[i] as number) >= v) return null;
  for (let i = 3; i < colours.length; i += 4) {
    const g = colours[i] as number;
    if (g < 1 || g > 6) return null;
  }
  const { place } = r;
  if (place !== undefined && place !== null && (typeof place !== 'string' || place.length === 0 || place.length > 200)) return null;
  return { room: r.room, positions, colours, indices, ...(place === undefined ? {} : { place }) };
}

/** The file's bytes for `report` drawn at `utcMs`, in the session `session` (32 hex characters). */
export function encodeP3D(report: SceneReport, map: SceneMap, utcMs: number, session: string): Uint8Array {
  if (!/^[0-9a-f]{32}$/i.test(session)) throw new Error('session must be 32 hex characters');
  const v = report.positions.length / 3;
  const t = report.indices.length / 3;
  const out = new Uint8Array(P3D_HEADER_BYTES + 16 * v + 12 * t);
  const d = new DataView(out.buffer);
  for (let i = 0; i < 4; i++) out[i] = P3D_MAGIC.charCodeAt(i);
  d.setFloat64(4, utcMs, true);
  for (let i = 0; i < 32; i++) out[12 + i] = session.charCodeAt(i);
  d.setUint32(44, v, true);
  d.setUint32(48, t, true);
  let o = P3D_HEADER_BYTES;
  const p = report.positions;
  const c = report.colours;
  for (let i = 0; i < v; i++) {
    d.setFloat32(o, map.ox + map.sx * (p[3 * i] as number), true);
    d.setFloat32(o + 4, map.oy + map.sy * (p[3 * i + 1] as number), true);
    d.setFloat32(o + 8, map.sz * (p[3 * i + 2] as number), true);
    out[o + 12] = c[4 * i] as number;
    out[o + 13] = c[4 * i + 1] as number;
    out[o + 14] = c[4 * i + 2] as number;
    out[o + 15] = c[4 * i + 3] as number;
    o += 16;
  }
  const ix = report.indices;
  for (let k = 0; k < ix.length; k++) {
    d.setUint32(o, ix[k] as number, true);
    o += 4;
  }
  return out;
}

/** The P3D1 file a neighbour publishes, read back: per group, how many vertices and triangles and where. */
export interface SceneSeen {
  utcMs: number;
  session: string;
  vertices: number;
  triangles: number;
  /** Per group (1 bird .. 6 water) present: vertex count, triangle count and the bounds in physical pixels. */
  groups: Array<{ group: number; vertices: number; triangles: number; x0: number; x1: number; y0: number; y1: number; z0: number; z1: number }>;
  /** The surfaces themselves: x, y, z per vertex (physical px), its sRGB colour and group, and the triangles. */
  mesh: { positions: Float32Array; colours: Uint8Array; groups: Uint8Array; indices: Uint32Array };
}

/** Largest file read: the most vertices and triangles the format allows. */
export const P3D_MAX_BYTES = P3D_HEADER_BYTES + 16 * P3D_MAX_VERTICES + 12 * P3D_MAX_TRIANGLES;
/** A neighbour's file older than this (or from the future) says nothing about now. */
export const P3D_STALE_MS = 3000;

/**
 * A neighbour's P3D1 file, or null when it is not one: wrong magic or size, a session that is not
 * the one of its presence file (`session`), older than 3 s or dated in the future, a value that is
 * not finite, an index past the vertices, a group out of 1..6 or a triangle across two groups.
 */
export function parseP3D(bytes: Uint8Array, nowMs: number, session: string): SceneSeen | null {
  if (bytes.length < P3D_HEADER_BYTES || bytes.length > P3D_MAX_BYTES) return null;
  const d = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
  if (String.fromCharCode(bytes[0] as number, bytes[1] as number, bytes[2] as number, bytes[3] as number) !== P3D_MAGIC) return null;
  const utcMs = d.getFloat64(4, true);
  if (!Number.isFinite(utcMs) || utcMs > nowMs + 1000 || nowMs - utcMs > P3D_STALE_MS) return null;
  let sess = '';
  for (let i = 12; i < 44; i++) sess += String.fromCharCode(bytes[i] as number);
  if (sess !== session) return null;
  const v = d.getUint32(44, true);
  const t = d.getUint32(48, true);
  if (v < 1 || v > P3D_MAX_VERTICES || t > P3D_MAX_TRIANGLES || bytes.length !== P3D_HEADER_BYTES + 16 * v + 12 * t) return null;
  const groupOf = new Uint8Array(v);
  const positions = new Float32Array(3 * v);
  const colours = new Uint8Array(3 * v);
  const by = new Map<number, SceneSeen['groups'][number]>();
  for (let i = 0; i < v; i++) {
    const o = P3D_HEADER_BYTES + 16 * i;
    const x = d.getFloat32(o, true);
    const y = d.getFloat32(o + 4, true);
    const z = d.getFloat32(o + 8, true);
    const g = bytes[o + 15] as number;
    if (!Number.isFinite(x) || !Number.isFinite(y) || !Number.isFinite(z) || g < 1 || g > 6) return null;
    groupOf[i] = g;
    positions[3 * i] = x;
    positions[3 * i + 1] = y;
    positions[3 * i + 2] = z;
    colours[3 * i] = bytes[o + 12] as number;
    colours[3 * i + 1] = bytes[o + 13] as number;
    colours[3 * i + 2] = bytes[o + 14] as number;
    let b = by.get(g);
    if (!b) by.set(g, (b = { group: g, vertices: 0, triangles: 0, x0: x, x1: x, y0: y, y1: y, z0: z, z1: z }));
    b.vertices += 1;
    b.x0 = Math.min(b.x0, x);
    b.x1 = Math.max(b.x1, x);
    b.y0 = Math.min(b.y0, y);
    b.y1 = Math.max(b.y1, y);
    b.z0 = Math.min(b.z0, z);
    b.z1 = Math.max(b.z1, z);
  }
  const base = P3D_HEADER_BYTES + 16 * v;
  const indices = new Uint32Array(3 * t);
  for (let k = 0; k < t; k++) {
    const a = d.getUint32(base + 12 * k, true);
    const b = d.getUint32(base + 12 * k + 4, true);
    const c = d.getUint32(base + 12 * k + 8, true);
    if (a >= v || b >= v || c >= v) return null;
    indices[3 * k] = a;
    indices[3 * k + 1] = b;
    indices[3 * k + 2] = c;
    const g = groupOf[a] as number;
    if (groupOf[b] !== g || groupOf[c] !== g) return null;
    (by.get(g) as SceneSeen['groups'][number]).triangles += 1;
  }
  return { utcMs, session: sess, vertices: v, triangles: t, groups: [...by.values()].sort((p, q) => p.group - q.group), mesh: { positions, colours, groups: groupOf, indices } };
}
