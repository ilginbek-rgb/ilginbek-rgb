/**
 * What this bird's eye can see of the neighbouring bird's things, from the neighbour's own
 * drawn surfaces (its P3D1 file, sceneFile.ts), and where those surfaces are solid.
 *
 * Coordinates: the room's DIP, x right, y down, z toward the viewer, the screen plane at z 0 —
 * the plane both birds live in (both P3D1 files put the middle of their own branch at z 0). x and
 * y are where a surface shows on the screen, as the format has them; z is its depth.
 *
 * Seeing (`viewFrom`): the eye looks all round in the screen plane (each column a direction of
 * the plane, as the near view counts them: 0 along +x, going round toward +y) and up to
 * `VIEW_ELEVATION_DEG` out of it (top row toward the viewer). Each pixel holds the nearest surface
 * along its direction: what lies behind another surface is hidden, its own branch hiding part of
 * the neighbour as much as this bird's own branch and bowls do (`occluders`). This is optics, not
 * a choice: what the bird does about what it sees is its brain's.
 *
 * Solid (`silhouette`): the outline the neighbour's body shows on the screen, cut into upright
 * rectangles, so that this bird's world can be stopped by the real shape and not by a box.
 */

/** A mesh in room DIP: x, y, z per vertex, sRGB per vertex, a group per vertex (1 bird .. 6 water), the triangles. */
export interface RoomMesh {
  positions: Float32Array;
  colours: Uint8Array;
  groups: Uint8Array;
  indices: Uint32Array;
}

/** Columns of the view: one per 5° round the screen plane. */
export const VIEW_COLS = 72;
/** Rows of the view: 5° each, from 60° toward the viewer to 60° away from them. */
export const VIEW_ROWS = 24;
export const VIEW_ELEVATION_DEG = 60;
/** Added to the group of a surface of this bird's own (its branch, its bowls) in the view. */
export const OWN = 8;
/** Grid of the outline, in DIP; doubled until the outline needs at most `SHAPE_MAX_BOXES` rectangles. */
export const SHAPE_CELL_DIP = 6;
export const SHAPE_MAX_BOXES = 40;
/** Surfaces nearer than this to the eye are taken as the eye's own head and not drawn. */
const NEAR_DIP = 2;

/** What the eye sees: per pixel the nearest surface's group (0 nothing), colour, distance and place. */
export interface NeighbourView {
  cols: number;
  rows: number;
  group: Uint8Array;
  rgb: Uint8Array;
  depth: Float32Array;
  /** x and y (room DIP) of the surface a pixel shows. */
  at: Float32Array;
}

/** A linear map from physical desktop pixels to room DIP (z is scaled with `sz`). */
export interface PhysicalToRoom {
  ox: number;
  oy: number;
  sx: number;
  sy: number;
  sz: number;
}

/** Room for what viewFrom works out per vertex, kept from one view to the next (written anew each time). */
let seenAz = new Float64Array(0);
let seenFy = new Float64Array(0);
let seenDist = new Float64Array(0);
let seenDone = new Uint8Array(0);

/** The neighbour's surfaces (physical px) moved into the room (DIP). */
export function meshToRoom(mesh: RoomMesh, map: PhysicalToRoom): RoomMesh {
  const n = mesh.positions.length / 3;
  const positions = new Float32Array(3 * n);
  for (let i = 0; i < n; i++) {
    positions[3 * i] = map.ox + map.sx * (mesh.positions[3 * i] as number);
    positions[3 * i + 1] = map.oy + map.sy * (mesh.positions[3 * i + 1] as number);
    positions[3 * i + 2] = map.sz * (mesh.positions[3 * i + 2] as number);
  }
  return { positions, colours: mesh.colours, groups: mesh.groups, indices: mesh.indices };
}

/** A mesh from what this bird's own overlay draws (already room DIP), its bird left out (the eye is in it). */
export function ownMesh(report: { positions: Float32Array; colours: Uint8Array; indices: Uint32Array }): RoomMesh {
  const n = report.positions.length / 3;
  const colours = new Uint8Array(3 * n);
  const groups = new Uint8Array(n);
  for (let i = 0; i < n; i++) {
    colours[3 * i] = report.colours[4 * i] as number;
    colours[3 * i + 1] = report.colours[4 * i + 1] as number;
    colours[3 * i + 2] = report.colours[4 * i + 2] as number;
    groups[i] = report.colours[4 * i + 3] as number;
  }
  const kept: number[] = [];
  for (let k = 0; k < report.indices.length; k += 3) {
    if (groups[report.indices[k] as number] !== 1) kept.push(report.indices[k] as number, report.indices[k + 1] as number, report.indices[k + 2] as number);
  }
  return { positions: report.positions, colours, groups, indices: Uint32Array.from(kept) };
}

/**
 * The view from `eye` (room DIP) of the `seen` mesh, with `occluders` (this bird's own surfaces)
 * hiding what lies behind them; their pixels carry their group + `OWN`.
 */
export function viewFrom(seen: RoomMesh, eye: { x: number; y: number; z: number }, occluders: RoomMesh | null = null): NeighbourView {
  const cols = VIEW_COLS;
  const rows = VIEW_ROWS;
  const elev = (VIEW_ELEVATION_DEG * Math.PI) / 180;
  const view: NeighbourView = { cols, rows, group: new Uint8Array(cols * rows), rgb: new Uint8Array(3 * cols * rows), depth: new Float32Array(cols * rows).fill(Infinity), at: new Float32Array(2 * cols * rows) };
  const { group, rgb, depth, at } = view;
  const turn = 2 * Math.PI;
  const half = cols / 2;
  // The bounds of the columns in `fx` are the same divisions as before; nothing is allocated per triangle (24 Dec 2026, §309).
  const draw = (mesh: RoomMesh, own: boolean): void => {
    const p = mesh.positions;
    const ix = mesh.indices;
    const colours = mesh.colours;
    const groups = mesh.groups;
    const add = own ? OWN : 0;
    // A corner belongs to about four and a half triangles: its angles are worked out once (the same numbers).
    const n = p.length / 3;
    if (seenAz.length < n) {
      seenAz = new Float64Array(n);
      seenFy = new Float64Array(n);
      seenDist = new Float64Array(n);
      seenDone = new Uint8Array(n);
    } else seenDone.fill(0, 0, n);
    const vAz = seenAz;
    const vFy = seenFy;
    const vDist = seenDist;
    const vDone = seenDone;
    const look = (i: number): void => {
      const dx = (p[3 * i] as number) - eye.x;
      const dy = (p[3 * i + 1] as number) - eye.y;
      const dz = (p[3 * i + 2] as number) - eye.z;
      const flat = Math.hypot(dx, dy);
      vDist[i] = Math.hypot(flat, dz);
      vAz[i] = Math.atan2(dy, dx);
      vFy[i] = ((elev - Math.atan2(dz, flat)) / (2 * elev)) * rows;
      vDone[i] = 1;
    };
    const put = (col: number, row: number, d: number, a: number, b: number, c: number): void => {
      if (row < 0 || row >= rows) return;
      const q = row * cols + (((col % cols) + cols) % cols);
      if (d >= (depth[q] as number)) return;
      depth[q] = d;
      group[q] = (groups[a] as number) + add;
      for (let ch = 0; ch < 3; ch++) rgb[3 * q + ch] = Math.round(((colours[3 * a + ch] as number) + (colours[3 * b + ch] as number) + (colours[3 * c + ch] as number)) / 3);
      at[2 * q] = ((p[3 * a] as number) + (p[3 * b] as number) + (p[3 * c] as number)) / 3;
      at[2 * q + 1] = ((p[3 * a + 1] as number) + (p[3 * b + 1] as number) + (p[3 * c + 1] as number)) / 3;
    };
    for (let k = 0; k < ix.length; k += 3) {
      const a = ix[k] as number;
      const b = ix[k + 1] as number;
      const c = ix[k + 2] as number;
      if (vDone[a] === 0) look(a);
      if (vDone[b] === 0) look(b);
      if (vDone[c] === 0) look(c);
      const da = vDist[a] as number;
      const db = vDist[b] as number;
      const dc = vDist[c] as number;
      if (da < NEAR_DIP || db < NEAR_DIP || dc < NEAR_DIP) continue;
      const ya = vFy[a] as number;
      const yb = vFy[b] as number;
      const yc = vFy[c] as number;
      const xa = (((vAz[a] as number) + Math.PI) / turn) * cols;
      // The three corners on one side of the seam behind the eye (columns past the last wrap round).
      const az0 = (xa / cols) * 2 * Math.PI - Math.PI;
      let az = vAz[b] as number;
      if (az - az0 > Math.PI) az -= turn;
      else if (az - az0 < -Math.PI) az += turn;
      const xb = ((az + Math.PI) / turn) * cols;
      az = vAz[c] as number;
      if (az - az0 > Math.PI) az -= turn;
      else if (az - az0 < -Math.PI) az += turn;
      const xc = ((az + Math.PI) / turn) * cols;
      const d = (da + db + dc) / 3;
      const x0 = Math.floor(Math.min(xa, xb, xc));
      const x1 = Math.floor(Math.max(xa, xb, xc));
      const y0 = Math.floor(Math.min(ya, yb, yc));
      const y1 = Math.floor(Math.max(ya, yb, yc));
      // A triangle smaller than a pixel shows at its middle.
      put(Math.floor((xa + xb + xc) / 3), Math.floor((ya + yb + yc) / 3), d, a, b, c);
      if (x1 - x0 > half) continue;
      const area = (xb - xa) * (yc - ya) - (xc - xa) * (yb - ya);
      if (area === 0) continue;
      for (let row = Math.max(0, y0); row <= Math.min(rows - 1, y1); row++) {
        for (let col = x0; col <= x1; col++) {
          const px = col + 0.5;
          const py = row + 0.5;
          const w0 = ((xb - px) * (yc - py) - (xc - px) * (yb - py)) / area;
          const w1 = ((xc - px) * (ya - py) - (xa - px) * (yc - py)) / area;
          if (w0 >= 0 && w1 >= 0 && w0 + w1 <= 1) put(col, row, d, a, b, c);
        }
      }
    }
  };
  draw(seen, false);
  if (occluders) draw(occluders, true);
  return view;
}

/** Where the part of the neighbour's body the eye sees lies (room DIP), and how many pixels it fills; null when none of it is seen. */
export function seenBody(view: NeighbourView): { x0: number; y0: number; x1: number; y1: number; pixels: number } | null {
  let out: { x0: number; y0: number; x1: number; y1: number; pixels: number } | null = null;
  for (let q = 0; q < view.group.length; q++) {
    if (view.group[q] !== 1) continue;
    const x = view.at[2 * q] as number;
    const y = view.at[2 * q + 1] as number;
    if (!out) out = { x0: x, y0: y, x1: x, y1: y, pixels: 0 };
    out.x0 = Math.min(out.x0, x);
    out.x1 = Math.max(out.x1, x);
    out.y0 = Math.min(out.y0, y);
    out.y1 = Math.max(out.y1, y);
    out.pixels += 1;
  }
  return out;
}

/**
 * The outline `group` shows on the screen (x, y), as at most `SHAPE_MAX_BOXES` upright
 * rectangles: the triangles are filled into a grid, each row's runs become rectangles, and a run
 * just like the one above it lengthens that one.
 */
export function silhouette(mesh: RoomMesh, group: number): Array<{ x: number; y: number; width: number; height: number }> {
  const p = mesh.positions;
  let bx0 = Infinity;
  let by0 = Infinity;
  let bx1 = -Infinity;
  let by1 = -Infinity;
  for (let i = 0; i < mesh.groups.length; i++) {
    if (mesh.groups[i] !== group) continue;
    bx0 = Math.min(bx0, p[3 * i] as number);
    bx1 = Math.max(bx1, p[3 * i] as number);
    by0 = Math.min(by0, p[3 * i + 1] as number);
    by1 = Math.max(by1, p[3 * i + 1] as number);
  }
  if (!(bx1 >= bx0)) return [];
  for (let cell = SHAPE_CELL_DIP; ; cell *= 2) {
    const w = Math.max(1, Math.ceil((bx1 - bx0) / cell));
    const h = Math.max(1, Math.ceil((by1 - by0) / cell));
    const grid = new Uint8Array(w * h);
    const mark = (x: number, y: number): void => {
      const c = Math.min(w - 1, Math.max(0, Math.floor((x - bx0) / cell)));
      const r = Math.min(h - 1, Math.max(0, Math.floor((y - by0) / cell)));
      grid[r * w + c] = 1;
    };
    for (let k = 0; k < mesh.indices.length; k += 3) {
      const a = mesh.indices[k] as number;
      if (mesh.groups[a] !== group) continue;
      const b = mesh.indices[k + 1] as number;
      const c = mesh.indices[k + 2] as number;
      const ax = p[3 * a] as number;
      const ay = p[3 * a + 1] as number;
      const ex = (p[3 * b] as number) - ax;
      const ey = (p[3 * b + 1] as number) - ay;
      const fx = (p[3 * c] as number) - ax;
      const fy = (p[3 * c + 1] as number) - ay;
      // Samples across the triangle, at least one per cell along its longer edge.
      const n = Math.max(1, Math.ceil(Math.max(Math.hypot(ex, ey), Math.hypot(fx, fy)) / (cell / 2)));
      for (let i = 0; i <= n; i++) for (let j = 0; i + j <= n; j++) mark(ax + (ex * i + fx * j) / n, ay + (ey * i + fy * j) / n);
    }
    const boxes: Array<{ x: number; y: number; width: number; height: number }> = [];
    let open = new Map<string, { x: number; y: number; width: number; height: number }>();
    for (let r = 0; r < h; r++) {
      const next = new Map<string, { x: number; y: number; width: number; height: number }>();
      for (let c = 0; c < w; c++) {
        if (grid[r * w + c] !== 1) continue;
        let e = c;
        while (e + 1 < w && grid[r * w + e + 1] === 1) e++;
        const key = `${c}:${e}`;
        const above = open.get(key);
        if (above) {
          above.height += cell;
          next.set(key, above);
        } else {
          const box = { x: bx0 + c * cell, y: by0 + r * cell, width: (e - c + 1) * cell, height: cell };
          boxes.push(box);
          next.set(key, box);
        }
        c = e;
      }
      open = next;
    }
    if (boxes.length <= SHAPE_MAX_BOXES) return boxes;
  }
}

/**
 * Where the top of what the neighbour draws in one of its bowls lies (room DIP y), from its drawn
 * surfaces: group 5 (food) or 6 (water) within the bowl's mouth (x within `half` of its middle,
 * depth within half of `half` of the plane the birds live in, from a little above the rim to the
 * bottom). Food: the highest point of the heap there. Water: the mean height of its surface there.
 * Null when nothing of that group is drawn in it. Geometry of what is drawn; nothing about who
 * owns it.
 */
export function contentTop(mesh: RoomMesh, group: 5 | 6, bowl: { x: number; rimY: number; half: number; depth: number }): number | null {
  const p = mesh.positions;
  let top = Infinity;
  let sum = 0;
  let n = 0;
  for (let i = 0; i < mesh.groups.length; i++) {
    if (mesh.groups[i] !== group) continue;
    const x = p[3 * i] as number;
    const y = p[3 * i + 1] as number;
    const z = p[3 * i + 2] as number;
    if (Math.abs(x - bowl.x) > bowl.half || Math.abs(z) > bowl.half / 2 || y < bowl.rimY - bowl.depth || y > bowl.rimY + bowl.depth) continue;
    top = Math.min(top, y);
    sum += y;
    n += 1;
  }
  if (n === 0) return null;
  return group === 5 ? top : sum / n;
}
