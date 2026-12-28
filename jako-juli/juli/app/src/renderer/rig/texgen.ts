/**
 * Procedural textures of the code-built bird and its furniture: feather scallops and bark, each
 * as a colour map and a relief (normal) map. Everything is computed from hashes (no random
 * source) into DataTextures, so the rig can be built in Node (unit tests) as well as in the
 * browser. The pixel data is computed once and shared by every texture made from it.
 */
import {
  Color,
  DataTexture,
  LinearFilter,
  LinearMipmapLinearFilter,
  NoColorSpace,
  RepeatWrapping,
  RGBAFormat,
  SRGBColorSpace,
  UnsignedByteType,
} from 'three';

export interface TextureMaps {
  map: DataTexture;
  normalMap: DataTexture;
}

/** Colours of one kind of contour feather: where it emerges from under its neighbour, its vane, its pale edge. */
export interface FeatherPalette {
  dark: number;
  base: number;
  edge: number;
}

interface Pixels {
  colour: Uint8Array;
  normal: Uint8Array;
  width: number;
  height: number;
}

const cache = new Map<string, Pixels>();

function clamp01(x: number): number {
  return x < 0 ? 0 : x > 1 ? 1 : x;
}

function smooth(a: number, b: number, x: number): number {
  const t = clamp01((x - a) / (b - a));
  return t * t * (3 - 2 * t);
}

/** Hash of an integer lattice point, 0..1. */
export function hash2(x: number, y: number, seed = 0): number {
  let h = Math.imul(x | 0, 374761393) ^ Math.imul(y | 0, 668265263) ^ Math.imul(seed | 0, 1274126177);
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  h ^= h >>> 16;
  return (h >>> 0) / 4294967296;
}

/** Smooth noise 0..1 that repeats every `px` by `py` lattice cells. */
export function tileNoise(x: number, y: number, px: number, py: number, seed = 0): number {
  const xi = Math.floor(x);
  const yi = Math.floor(y);
  const fx = x - xi;
  const fy = y - yi;
  const wrap = (i: number, p: number): number => ((i % p) + p) % p;
  const x0 = wrap(xi, px);
  const x1 = wrap(xi + 1, px);
  const y0 = wrap(yi, py);
  const y1 = wrap(yi + 1, py);
  const sx = fx * fx * (3 - 2 * fx);
  const sy = fy * fy * (3 - 2 * fy);
  const a = hash2(x0, y0, seed);
  const b = hash2(x1, y0, seed);
  const c = hash2(x0, y1, seed);
  const d = hash2(x1, y1, seed);
  return a + (b - a) * sx + (c - a) * sy + (a - b - c + d) * sx * sy;
}

/** Sum of octaves of `tileNoise`, 0..1; `u`, `v` in 0..1 of the tile. */
export function fbm(u: number, v: number, px: number, py: number, octaves: number, seed = 0): number {
  let sum = 0;
  let amp = 0.5;
  let norm = 0;
  let fx = px;
  let fy = py;
  for (let o = 0; o < octaves; o++) {
    sum += amp * tileNoise(u * fx, v * fy, fx, fy, seed + o * 17);
    norm += amp;
    amp *= 0.5;
    fx *= 2;
    fy *= 2;
  }
  return sum / norm;
}

/** Tangent-space normal map (RGBA bytes) of a height field that repeats in both directions. */
function normalsOf(height: Float32Array, w: number, h: number, strength: number): Uint8Array {
  const out = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) {
    const yu = ((y + 1) % h) * w;
    const yd = ((y + h - 1) % h) * w;
    for (let x = 0; x < w; x++) {
      const xr = (x + 1) % w;
      const xl = (x + w - 1) % w;
      const dx = ((height[y * w + xr] as number) - (height[y * w + xl] as number)) * strength;
      const dy = ((height[yu + x] as number) - (height[yd + x] as number)) * strength;
      const len = Math.hypot(dx, dy, 1);
      const i = (y * w + x) * 4;
      out[i] = Math.round((-dx / len) * 127.5 + 127.5);
      out[i + 1] = Math.round((-dy / len) * 127.5 + 127.5);
      out[i + 2] = Math.round((1 / len) * 127.5 + 127.5);
      out[i + 3] = 255;
    }
  }
  return out;
}

function texture(data: Uint8Array, w: number, h: number, srgb: boolean): DataTexture {
  const tex = new DataTexture(data, w, h, RGBAFormat, UnsignedByteType);
  tex.wrapS = RepeatWrapping;
  tex.wrapT = RepeatWrapping;
  tex.colorSpace = srgb ? SRGBColorSpace : NoColorSpace;
  tex.magFilter = LinearFilter;
  tex.minFilter = LinearMipmapLinearFilter;
  tex.generateMipmaps = true;
  tex.anisotropy = 4;
  tex.needsUpdate = true;
  return tex;
}

function maps(key: string, build: () => Pixels): TextureMaps {
  let p = cache.get(key);
  if (!p) {
    p = build();
    cache.set(key, p);
  }
  return { map: texture(p.colour, p.width, p.height, true), normalMap: texture(p.normal, p.width, p.height, false) };
}

interface Scale {
  /** 0 at the feather's base, 1 at its rounded edge. */
  t: number;
  /** Across the feather, -1..1. */
  across: number;
  /** Identity of the feather (for a small difference between neighbours). */
  id: number;
}

/**
 * Overlapping contour feathers in a tile that repeats: two staggered rows per tile, each
 * feather a half disc whose rounded edge points towards +v. A point belongs to the feather
 * nearest the head that covers it (feathers lie over the bases of the row behind them).
 */
function scaleAt(u: number, v: number): Scale {
  for (let row = -1; row <= 2; row++) {
    const cy = row * 0.5;
    const cx = (row & 1) === 0 ? 0.5 : 0;
    for (let ox = -1; ox <= 1; ox++) {
      const dx = (u - (cx + ox)) / 0.5;
      const dy = (v - cy) / 0.74;
      if (dy < 0) continue;
      const d = Math.hypot(dx, dy);
      if (d <= 1) return { t: d, across: dx, id: (((row % 2) + 2) % 2) * 7 + 3 };
    }
  }
  return { t: 1, across: 0, id: 0 };
}

function shadeScale(s: Scale, u: number, v: number, cDark: Color, cBase: Color, cEdge: Color, out: Color): number {
  // The part emerging from under the feather ahead lies in its shadow; the edge is pale.
  const lit = smooth(0.5, 0.74, s.t);
  out.copy(cDark).lerp(cBase, lit);
  const rim = smooth(0.8, 0.985, s.t);
  out.lerp(cEdge, rim * rim);
  // Barbs fan out from the quill; a fine grain keeps flat areas from looking like plastic.
  const barbs = Math.sin(Math.atan2(s.across, Math.max(1e-3, Math.sqrt(Math.max(0, s.t * s.t - s.across * s.across)))) * 26);
  const grain = fbm(u, v, 48, 48, 2, 5) - 0.5;
  out.multiplyScalar(1 + 0.035 * barbs * (1 - rim) + 0.07 * grain);
  return 0.2 + 0.8 * s.t ** 0.85;
}

function put(data: Uint8Array, i: number, c: Color): void {
  data[i] = Math.round(clamp01(c.r) * 255);
  data[i + 1] = Math.round(clamp01(c.g) * 255);
  data[i + 2] = Math.round(clamp01(c.b) * 255);
  data[i + 3] = 255;
}

/** Scalloped contour feathers: colour and relief. */
export function scallopMaps(p: FeatherPalette, relief = 5, size = 256): TextureMaps {
  return maps(`scallop:${p.dark}:${p.base}:${p.edge}:${relief}:${size}`, () => {
    const colour = new Uint8Array(size * size * 4);
    const height = new Float32Array(size * size);
    const cDark = new Color(p.dark);
    const cBase = new Color(p.base);
    const cEdge = new Color(p.edge);
    const c = new Color();
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        const u = (x + 0.5) / size;
        const v = (y + 0.5) / size;
        height[y * size + x] = shadeScale(scaleAt(u, v), u, v, cDark, cBase, cEdge, c);
        put(colour, (y * size + x) * 4, c);
      }
    }
    return { colour, normal: normalsOf(height, size, size, relief), width: size, height: size };
  });
}

/**
 * Bark of a dry branch: u runs along the branch, v around it. Long fibres, darker furrows,
 * lighter weathered patches and a few knots.
 */
export function barkMaps(relief = 6): TextureMaps {
  const w = 512;
  const h = 256;
  return maps(`bark:${relief}`, () => {
    const colour = new Uint8Array(w * h * 4);
    const height = new Float32Array(w * h);
    const cBase = new Color(0x8c6b47);
    const cDark = new Color(0x4b3826);
    const cLight = new Color(0xb9986c);
    const c = new Color();
    const knots: Array<[number, number, number]> = [
      [0.17, 0.3, 0.035],
      [0.58, 0.72, 0.05],
      [0.86, 0.18, 0.028],
    ];
    for (let y = 0; y < h; y++) {
      for (let x = 0; x < w; x++) {
        const u = (x + 0.5) / w;
        const v = (y + 0.5) / h;
        // Fibres: slow along the branch, quick around it; warped a little so they are not ruler-straight.
        const warp = (fbm(u, v, 6, 4, 2, 21) - 0.5) * 0.08;
        const fibre = fbm(u, v + warp, 5, 40, 4, 1);
        const furrow = 1 - Math.abs(2 * fbm(u, v + warp, 7, 22, 3, 8) - 1);
        const crack = smooth(0.86, 0.97, furrow);
        const patch = smooth(0.55, 0.8, fbm(u, v, 5, 5, 3, 31));
        c.copy(cBase).lerp(cLight, 0.75 * patch * (1 - crack)).lerp(cDark, 0.85 * crack);
        c.multiplyScalar(0.82 + 0.36 * fibre);
        let lift = 0.55 * fibre + 0.25 * patch - 0.7 * crack;
        for (const [ku, kv, kr] of knots) {
          let du = Math.abs(u - ku);
          let dv = Math.abs(v - kv);
          du = Math.min(du, 1 - du) * 2;
          dv = Math.min(dv, 1 - dv);
          const d = Math.hypot(du, dv) / kr;
          if (d < 1.6) {
            const ring = smooth(1.6, 0.9, d) * (1 - smooth(0.0, 0.55, 1 - d));
            const eye = 1 - smooth(0.25, 0.6, d);
            c.lerp(cDark, 0.8 * ring).lerp(cLight, 0.5 * eye);
            lift += 0.5 * ring - 0.35 * eye;
          }
        }
        height[y * w + x] = lift;
        put(colour, (y * w + x) * 4, c);
      }
    }
    return { colour, normal: normalsOf(height, w, h, relief), width: w, height: h };
  });
}
