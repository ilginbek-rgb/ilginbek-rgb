/**
 * What the bird's eye sees of the neighbour's drawn surfaces, and their solid outline
 * (main/logic/neighbourView.ts).
 */
import { describe, expect, it } from 'vitest';
import { meshToRoom, OWN, ownMesh, seenBody, silhouette, viewFrom } from '../../src/main/logic/neighbourView';
import type { RoomMesh } from '../../src/main/logic/neighbourView';

/** Two triangles: an upright square of `group` across the line of sight at x = `x`, half-size `r` (y and z). */
function wall(x: number, r: number, group: number, cy = 0): RoomMesh {
  return {
    positions: Float32Array.from([x, cy - r, -r, x, cy + r, -r, x, cy + r, r, x, cy - r, r]),
    colours: Uint8Array.from([200, 10, 10, 200, 10, 10, 200, 10, 10, 200, 10, 10]),
    groups: Uint8Array.from([group, group, group, group]),
    indices: Uint32Array.from([0, 1, 2, 0, 2, 3]),
  };
}

/** Two meshes as one. */
function both(a: RoomMesh, b: RoomMesh): RoomMesh {
  const n = a.groups.length;
  return {
    positions: Float32Array.from([...a.positions, ...b.positions]),
    colours: Uint8Array.from([...a.colours, ...b.colours]),
    groups: Uint8Array.from([...a.groups, ...b.groups]),
    indices: Uint32Array.from([...a.indices, ...Array.from(b.indices, (i) => i + n)]),
  };
}

const EYE = { x: 0, y: 0, z: 0 };

describe('the neighbour seen from this bird’s head', () => {
  it('sees the body where it is, in its colour, and not when something stands in front of it', () => {
    const view = viewFrom(wall(100, 20, 1), EYE);
    const seen = seenBody(view);
    expect(seen).not.toBeNull();
    expect(seen?.x0).toBeCloseTo(100, 3);
    expect(seen?.pixels).toBeGreaterThan(10);
    const q = view.group.indexOf(1);
    expect([view.rgb[3 * q], view.rgb[3 * q + 1], view.rgb[3 * q + 2]]).toEqual([200, 10, 10]);
    // Its own branch in front of it (nearer to the eye) hides it.
    expect(seenBody(viewFrom(both(wall(100, 20, 1), wall(50, 40, 2)), EYE))).toBeNull();
    // So does this bird's own bowl; the pixels it fills are marked as its own.
    const hidden = viewFrom(wall(100, 20, 1), EYE, wall(50, 40, 3));
    expect(seenBody(hidden)).toBeNull();
    expect(hidden.group.includes(3 + OWN)).toBe(true);
    // Behind the body, the bowl hides nothing.
    expect(seenBody(viewFrom(wall(100, 20, 1), EYE, wall(150, 40, 3)))).not.toBeNull();
  });

  it('sees all round: behind the eye too, across the seam of the view', () => {
    const seen = seenBody(viewFrom(wall(-100, 20, 1), EYE));
    expect(seen?.x0).toBeCloseTo(-100, 3);
    expect(seen?.pixels).toBeGreaterThan(10);
  });

  it('leaves out this bird’s own body from its own surfaces (the eye is in it)', () => {
    const own = ownMesh({ positions: Float32Array.from([0, 0, 0, 1, 0, 0, 0, 1, 0, 5, 5, 0, 6, 5, 0, 5, 6, 0]), colours: Uint8Array.from([1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 1, 1, 1, 2, 1, 1, 1, 2]), indices: Uint32Array.from([0, 1, 2, 3, 4, 5]) });
    expect(Array.from(own.indices)).toEqual([3, 4, 5]);
    expect(own.groups[3]).toBe(2);
  });

  it('moves the surfaces from physical pixels into the room', () => {
    const m = meshToRoom(wall(100, 20, 1), { ox: -10, oy: 5, sx: 0.5, sy: 0.5, sz: 0.5 });
    expect(Array.from(m.positions.slice(0, 3))).toEqual([40, -5, -10]);
  });
});

describe('the outline of the neighbour’s body', () => {
  it('follows the shape (an L), not its box, in few rectangles', () => {
    // An L: a bar along the top (0..60 x 0..12) and one down the left (0..12 x 0..60).
    const bar = (x0: number, y0: number, x1: number, y1: number): RoomMesh => ({
      positions: Float32Array.from([x0, y0, 0, x1, y0, 0, x1, y1, 0, x0, y1, 0]),
      colours: new Uint8Array(12),
      groups: Uint8Array.from([1, 1, 1, 1]),
      indices: Uint32Array.from([0, 1, 2, 0, 2, 3]),
    });
    const boxes = silhouette(both(bar(0, 0, 60, 12), bar(0, 0, 12, 60)), 1);
    const covered = (x: number, y: number): boolean => boxes.some((b) => x >= b.x && x <= b.x + b.width && y >= b.y && y <= b.y + b.height);
    expect(boxes.length).toBeGreaterThan(0);
    expect(boxes.length).toBeLessThanOrEqual(40);
    expect(covered(6, 6)).toBe(true);
    expect(covered(54, 6)).toBe(true);
    expect(covered(6, 54)).toBe(true);
    expect(covered(45, 45)).toBe(false);
    expect(silhouette(bar(0, 0, 10, 10), 3)).toEqual([]);
  });
});
