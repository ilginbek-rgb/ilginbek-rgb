/**
 * Prepares the model's two pictures (plumage and normal map): every piece is continued past its
 * edge, so that no filler colour shows at a seam, and the few triangles of the grey body that the
 * model paints in the red of the tail become grey (they showed as red specks on the shoulder).
 *
 *   node scripts/run-ts.mjs scripts/plumage-uv.ts
 *   node_modules/electron/dist/electron.exe scripts/pad-plumage.mjs <plumage picture before>
 *
 * Writes assets/textures/plumage.jpg and assets/textures/plumage-normal.jpg.
 */
import { app, nativeImage } from 'electron'; import fs from 'node:fs'; import path from 'node:path';
const QUALITY = 96;
function pad(source, target, grey) {
  const img = nativeImage.createFromPath(source); const { width: W, height: H } = img.getSize(); const px = img.toBitmap();
  const f = (p, T) => { const b = fs.readFileSync(p); return new T(b.buffer.slice(b.byteOffset, b.byteOffset + b.length)); };
  const uv = f('.cache/plumage/uv.bin', Float32Array), ix = f('.cache/plumage/ix.bin', Uint32Array), pos = f('.cache/plumage/pos.bin', Float32Array);
  const n = uv.length / 2; const up = Int32Array.from({ length: n }, (_, i) => i); const top = (i) => { while (up[i] !== i) i = up[i] = up[up[i]]; return i; };
  for (let k = 0; k < ix.length; k += 3) { up[top(ix[k])] = top(ix[k + 1]); up[top(ix[k + 1])] = top(ix[k + 2]); }
  const own = new Int32Array(W * H).fill(-1);
  for (let k = 0; k < ix.length; k += 3) { const P = [0, 1, 2].map((j) => [uv[ix[k + j] * 2] * W - 0.5, uv[ix[k + j] * 2 + 1] * H - 0.5]); const id = top(ix[k]);
    const [a, b, c] = P; const area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]); if (Math.abs(area) < 1e-9) continue;
    const x0 = Math.max(0, Math.floor(Math.min(a[0], b[0], c[0]))), x1 = Math.min(W - 1, Math.ceil(Math.max(a[0], b[0], c[0]))), y0 = Math.max(0, Math.floor(Math.min(a[1], b[1], c[1]))), y1 = Math.min(H - 1, Math.ceil(Math.max(a[1], b[1], c[1])));
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const s = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / area, t = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / area; if (s >= 0 && t >= 0 && s + t <= 1) own[y * W + x] = id; } }
  const first = own.slice();
  // How far inside its piece each texel lies (city blocks, capped).
  const E = 3; const deep = new Uint8Array(W * H); for (let i = 0; i < W * H; i++) deep[i] = own[i] >= 0 ? 1 : 0;
  for (let r = 1; r < E; r++) { const prev = deep.slice(); for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (prev[i] === r && [i - 1, i + 1, i - W, i + W].every((j) => prev[j] >= r && own[j] === own[i])) deep[i] = r + 1; } }
  const most = new Map(); for (let i = 0; i < W * H; i++) if (own[i] >= 0) most.set(own[i], Math.max(most.get(own[i]) ?? 0, deep[i]));
  const from = new Int32Array(W * H).fill(-1); let front = []; let covered = 0;
  for (let i = 0; i < W * H; i++) if (own[i] >= 0) { covered++; if (deep[i] >= most.get(own[i])) { from[i] = i; front.push(i); } }
  for (let r = 0; r < 26; r++) { const next = []; for (const i of front) { const x = i % W; for (const j of [x > 0 ? i - 1 : -1, x < W - 1 ? i + 1 : -1, i - W, i + W]) if (j >= 0 && j < W * H && from[j] < 0 && (own[j] < 0 || own[j] === own[i] || r > 3)) { from[j] = from[i]; if (own[j] < 0) own[j] = own[i]; next.push(j); } } front = next; }
  const out = Buffer.from(px); for (let i = 0; i < W * H; i++) if (from[i] >= 0 && from[i] !== i) px.copy(out, i * 4, from[i] * 4, from[i] * 4 + 4);
  let specks = 0;
  if (grey) for (let k = 0; k < ix.length; k += 3) {
    const v = [ix[k], ix[k + 1], ix[k + 2]];
    // Above the tail and its coverts the bird has no red.
    if ((pos[v[0] * 3 + 1] + pos[v[1] * 3 + 1] + pos[v[2] * 3 + 1]) / 3 < -0.25) continue;
    const X = v.map((i) => uv[i * 2] * W), Y = v.map((i) => uv[i * 2 + 1] * H);
    for (let y = Math.max(0, Math.floor(Math.min(...Y)) - 4); y <= Math.min(H - 1, Math.max(...Y) + 4); y++) for (let x = Math.max(0, Math.floor(Math.min(...X)) - 4); x <= Math.min(W - 1, Math.max(...X) + 4); x++) {
      // Never on a place that another piece really shows (only where it was continued past its edge).
      if (first[y * W + x] >= 0 && first[y * W + x] !== top(v[0])) continue;
      const o = (y * W + x) * 4; const [b, g, r] = [out[o], out[o + 1], out[o + 2]]; if (r - g <= 24) continue;
      const l = Math.round(0.45 * r + 0.55 * g); out[o] = Math.min(255, Math.round(l * 1.04)); out[o + 1] = l; out[o + 2] = l; specks++;
    }
  }
  fs.writeFileSync(target, nativeImage.createFromBitmap(out, { width: W, height: H }).toJPEG(QUALITY));
  console.log(target, 'kirmizi->gri nokta', specks, W, H, 'dolu %', (100 * covered / W / H).toFixed(1), 'parca', most.size, 'bayt', fs.statSync(target).size);
}
app.whenReady().then(() => {
  const before = process.argv.slice(1).find((a) => a.endsWith('.jpg'));
  if (!before) throw new Error('which picture?');
  pad(path.resolve(before), 'assets/textures/plumage.jpg', true);
  pad(path.resolve('.cache/plumage/normal.jpg'), 'assets/textures/plumage-normal.jpg', false);
  app.exit(0);
}).catch((e) => { console.log('HATA', e); app.exit(1); });
