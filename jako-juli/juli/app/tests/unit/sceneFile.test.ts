/**
 * The shared P3D1 file (main/logic/sceneFile.ts): the layout agreed with the Jako project, and the
 * check of what an overlay sends.
 */
import { describe, expect, it } from 'vitest';
import { encodeP3D, P3D_HEADER_BYTES, parseP3D, validSceneReport } from '../../src/main/logic/sceneFile';

const SESSION = 'a53e49a33acb438e8d6c2fc1111285eb';
const report = (): { room: string; positions: Float32Array; colours: Uint8Array; indices: Uint32Array } => ({
  room: 'main',
  positions: Float32Array.from([10, 20, 0, 30, 20, 5, 10, 40, -5]),
  colours: Uint8Array.from([255, 0, 0, 2, 0, 255, 0, 3, 0, 0, 255, 6]),
  indices: Uint32Array.from([0, 1, 2]),
});

describe('the P3D1 file', () => {
  it('has the agreed header, vertices mapped to physical pixels with colour and group, and the triangles', () => {
    const bytes = encodeP3D(report(), { ox: 100, oy: 200, sx: 1.5, sy: 1.5, sz: 1.5 }, 1796998230528, SESSION);
    expect(bytes.length).toBe(P3D_HEADER_BYTES + 3 * 16 + 12);
    const d = new DataView(bytes.buffer);
    expect(String.fromCharCode(...bytes.slice(0, 4))).toBe('P3D1');
    expect(d.getFloat64(4, true)).toBe(1796998230528);
    expect(String.fromCharCode(...bytes.slice(12, 44))).toBe(SESSION);
    expect(d.getUint32(44, true)).toBe(3);
    expect(d.getUint32(48, true)).toBe(1);
    const v1 = P3D_HEADER_BYTES + 16;
    expect(d.getFloat32(v1, true)).toBe(145);
    expect(d.getFloat32(v1 + 4, true)).toBe(230);
    expect(d.getFloat32(v1 + 8, true)).toBe(7.5);
    expect(Array.from(bytes.slice(v1 + 12, v1 + 16))).toEqual([0, 255, 0, 3]);
    const t = P3D_HEADER_BYTES + 48;
    expect([d.getUint32(t, true), d.getUint32(t + 4, true), d.getUint32(t + 8, true)]).toEqual([0, 1, 2]);
  });

  it('refuses a report with an index past the vertices, an unknown group, a value that is not finite or plain arrays', () => {
    expect(validSceneReport(report())).not.toBeNull();
    expect(validSceneReport(report())).not.toHaveProperty('place');
    for (const place of ['stand-perch', null]) expect(validSceneReport({ ...report(), place })?.place).toBe(place);
    for (const place of ['', 7, 'x'.repeat(201)]) expect(validSceneReport({ ...report(), place })).toBeNull();
    expect(validSceneReport({ ...report(), indices: Uint32Array.from([0, 1, 3]) })).toBeNull();
    expect(validSceneReport({ ...report(), colours: Uint8Array.from([255, 0, 0, 7, 0, 255, 0, 3, 0, 0, 255, 6]) })).toBeNull();
    expect(validSceneReport({ ...report(), positions: Float32Array.from([Number.NaN, 20, 0, 30, 20, 5, 10, 40, -5]) })).toBeNull();
    expect(validSceneReport({ ...report(), positions: [10, 20, 0, 30, 20, 5, 10, 40, -5] })).toBeNull();
  });

  it('will not write a session that is not 32 hex characters', () => {
    expect(() => encodeP3D(report(), { ox: 0, oy: 0, sx: 1, sy: 1, sz: 1 }, 1, 'not-a-session')).toThrow();
  });

  it('reads a neighbour file back: groups with their vertices, triangles and bounds; refuses a stale one, another session and a triangle across groups', () => {
    const one = { room: 'main', positions: Float32Array.from([0, 0, 0, 10, 0, 0, 0, 10, 0, 50, 50, 5, 60, 50, 5, 50, 60, -5]), colours: Uint8Array.from([1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 3, 1, 1, 1, 3, 1, 1, 1, 3]), indices: Uint32Array.from([0, 1, 2, 3, 4, 5]) };
    const map = { ox: 0, oy: 0, sx: 1, sy: 1, sz: 1 };
    const bytes = encodeP3D(one, map, 10_000, SESSION);
    const seen = parseP3D(bytes, 11_000, SESSION);
    expect(seen?.vertices).toBe(6);
    expect(seen?.triangles).toBe(2);
    expect(seen?.groups).toEqual([
      { group: 1, vertices: 3, triangles: 1, x0: 0, x1: 10, y0: 0, y1: 10, z0: 0, z1: 0 },
      { group: 3, vertices: 3, triangles: 1, x0: 50, x1: 60, y0: 50, y1: 60, z0: -5, z1: 5 },
    ]);
    expect(parseP3D(bytes, 14_000, SESSION)).toBeNull();
    expect(parseP3D(bytes, 11_000, 'b'.repeat(32))).toBeNull();
    const across = encodeP3D({ ...one, indices: Uint32Array.from([0, 1, 3, 3, 4, 5]) }, map, 10_000, SESSION);
    expect(parseP3D(across, 11_000, SESSION)).toBeNull();
    expect(parseP3D(bytes.slice(0, bytes.length - 4), 11_000, SESSION)).toBeNull();
  });
});
