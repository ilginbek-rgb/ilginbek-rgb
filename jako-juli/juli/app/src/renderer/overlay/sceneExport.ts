/**
 * The surfaces this window draws, as triangles, for the neighbouring bird's program (the shared
 * P3D1 file, written by main; see main/logic/sceneFile.ts). Taken from the drawn Three.js meshes
 * themselves, as posed now (the bird's skinned mesh with its skeleton), each vertex with the
 * colour its material gives it there (the material's colour times its photograph at the
 * vertex's texture point, times the mesh's own vertex colours) and the group it belongs to.
 *
 * Coordinates: room DIP, x right, y down, z towards the viewer. The scene is drawn with an
 * oblique view from a little above (scene.ts VIEW_FROM_ABOVE): a point at depth z is drawn
 * `slant * z` lower on the screen. That shift is applied here, so x and y are where the point is
 * drawn on the screen (as the shared format asks) and the true height is y - slant * z.
 */
import { BufferGeometry, Color, Material, Mesh, MeshStandardMaterial, Object3D, Texture, Vector2, Vector3 } from 'three';

/** The P3D1 groups: 1 bird, 2 branch and hardware, 3 food bowl, 4 water bowl, 5 food, 6 water. */
export type SceneGroup = 1 | 2 | 3 | 4 | 5 | 6;

export interface SceneTriangles {
  /** x, y, z per vertex (room DIP, y down, z towards the viewer; y as drawn on the screen). */
  positions: Float32Array;
  /** sRGB red, green, blue and the group, per vertex. */
  colours: Uint8Array;
  /** Three vertex indices per triangle. */
  indices: Uint32Array;
}

/** Most vertices and triangles one export holds (the shared format reads no more). */
export const SCENE_MAX_VERTICES = 200_000;
export const SCENE_MAX_TRIANGLES = 300_000;

/** Pixels of a photograph read per side to find its colour at a vertex. */
const SAMPLE = 128;
const samples = new Map<string, { data: Uint8ClampedArray; w: number; h: number } | null>();

function pixelsOf(t: Texture): { data: Uint8ClampedArray; w: number; h: number } | null {
  const known = samples.get(t.uuid);
  if (known !== undefined) return known;
  let out: { data: Uint8ClampedArray; w: number; h: number } | null = null;
  try {
    const img = t.image as CanvasImageSource & { width?: number; height?: number };
    if (img && (img.width ?? 0) > 0 && (img.height ?? 0) > 0) {
      const c = new OffscreenCanvas(SAMPLE, SAMPLE);
      const g = c.getContext('2d', { willReadFrequently: true });
      if (g) {
        g.drawImage(img, 0, 0, SAMPLE, SAMPLE);
        out = { data: g.getImageData(0, 0, SAMPLE, SAMPLE).data, w: SAMPLE, h: SAMPLE };
      }
    }
  } catch {
    out = null;
  }
  samples.set(t.uuid, out);
  return out;
}

const toLinear = (c: number): number => (c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4));
const toSrgb = (c: number): number => (c <= 0.0031308 ? c * 12.92 : 1.055 * Math.pow(c, 1 / 2.4) - 0.055);
const byte = (c: number): number => Math.max(0, Math.min(255, Math.round(255 * c)));

const v = new Vector3();
const uv = new Vector2();
const base = new Color();

/** Collects the triangles of the visible meshes under the roots, each root with the group of its meshes (`groupOf` may override per mesh). */
export function sceneTriangles(roots: ReadonlyArray<{ root: Object3D; group: (mesh: Mesh) => SceneGroup }>, slant: number): SceneTriangles | null {
  const pos: number[] = [];
  const col: number[] = [];
  const idx: number[] = [];
  let vertices = 0;
  for (const { root, group } of roots) {
    if (!root.visible) continue;
    root.updateWorldMatrix(true, true);
    let full = false;
    root.traverseVisible((o) => {
      if (full || !(o instanceof Mesh)) return;
      const g = o.geometry as BufferGeometry;
      const p = g.getAttribute('position');
      if (!p) return;
      const n = p.count;
      const index = g.getIndex();
      const tris = index ? Math.floor(index.count / 3) : Math.floor(n / 3);
      if (vertices + n > SCENE_MAX_VERTICES || idx.length / 3 + tris > SCENE_MAX_TRIANGLES) {
        full = true;
        return;
      }
      const materials: Material[] = Array.isArray(o.material) ? o.material : [o.material];
      // The material of each vertex: the first triangle that uses it decides.
      const matOf = new Int16Array(n).fill(-1);
      const at = (k: number): number => (index ? index.getX(k) : k);
      const ranges = g.groups.length > 0 && materials.length > 1 ? g.groups : [{ start: 0, count: index ? index.count : n, materialIndex: 0 }];
      for (const r of ranges) {
        for (let k = r.start; k < r.start + r.count; k++) {
          const i = at(k);
          if (i < n && (matOf[i] as number) < 0) matOf[i] = r.materialIndex ?? 0;
        }
      }
      const kind = group(o);
      const uvs = g.getAttribute('uv');
      const vcol = g.getAttribute('color');
      for (let i = 0; i < n; i++) {
        o.getVertexPosition(i, v).applyMatrix4(o.matrixWorld);
        const roomY = -v.y;
        pos.push(v.x, roomY + slant * v.z, v.z);
        const m = materials[Math.max(0, matOf[i] as number)] as Material & Partial<MeshStandardMaterial>;
        if (m.color instanceof Color) base.copy(m.color);
        else base.setRGB(0.5, 0.5, 0.5);
        let r = base.r;
        let gr = base.g;
        let b = base.b;
        if (m.map && uvs) {
          const px = pixelsOf(m.map);
          if (px) {
            m.map.updateMatrix();
            m.map.transformUv(uv.set(uvs.getX(i), uvs.getY(i)));
            const x = Math.min(px.w - 1, Math.max(0, Math.floor(uv.x * px.w)));
            const y = Math.min(px.h - 1, Math.max(0, Math.floor(uv.y * px.h)));
            const q = (y * px.w + x) * 4;
            r *= toLinear((px.data[q] as number) / 255);
            gr *= toLinear((px.data[q + 1] as number) / 255);
            b *= toLinear((px.data[q + 2] as number) / 255);
          }
        }
        if (vcol && m.vertexColors) {
          r *= vcol.getX(i);
          gr *= vcol.getY(i);
          b *= vcol.getZ(i);
        }
        col.push(byte(toSrgb(r)), byte(toSrgb(gr)), byte(toSrgb(b)), kind);
      }
      for (let t = 0; t < tris; t++) idx.push(vertices + at(3 * t), vertices + at(3 * t + 1), vertices + at(3 * t + 2));
      vertices += n;
    });
  }
  if (vertices === 0) return null;
  return { positions: Float32Array.from(pos), colours: Uint8Array.from(col), indices: Uint32Array.from(idx) };
}
