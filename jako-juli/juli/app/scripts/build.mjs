// Bundles the Electron main process, the preload scripts and both renderers with esbuild.
// Everything (Three.js included) is bundled locally: no CDN, no remote fonts.
//
// Usage: node scripts/build.mjs [--watch]
// Entry points that do not exist yet are skipped with a notice. Exit code 1 on build errors.
import { build, context } from 'esbuild';
import { cpSync, existsSync, mkdirSync, readdirSync, rmSync, statSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dist = path.join(root, 'dist');
const watch = process.argv.includes('--watch');
const rel = (p) => path.relative(root, p);

const common = {
  bundle: true,
  sourcemap: true,
  logLevel: 'warning',
  legalComments: 'none',
  absWorkingDir: root,
};

/** Node side: CommonJS, Electron provided by the runtime. */
const nodeTarget = (entry, outfile) => ({
  ...common,
  entryPoints: [entry],
  outfile,
  platform: 'node',
  format: 'cjs',
  target: 'node22',
  external: ['electron'],
});

/** Browser side: one classic script per window so it also loads from file://. */
const browserTarget = (entry, outfile) => ({
  ...common,
  entryPoints: [entry],
  outfile,
  platform: 'browser',
  format: 'iife',
  target: 'chrome130',
  minify: !watch,
  // The bird model and its textures travel inside the script: no file or network access at run time.
  loader: { '.glb': 'binary', '.jpg': 'binary', '.png': 'binary', '.bin': 'binary' },
});

const targets = [
  { name: 'main', options: nodeTarget('src/main/main.ts', 'dist/main/main.cjs') },
  { name: 'preload/overlay', options: nodeTarget('src/preload/overlay.ts', 'dist/preload/overlay.cjs') },
  { name: 'preload/panel', options: nodeTarget('src/preload/panel.ts', 'dist/preload/panel.cjs') },
  { name: 'renderer/overlay', options: browserTarget('src/renderer/overlay/main.ts', 'dist/renderer/overlay/main.js'), assets: 'src/renderer/overlay' },
  { name: 'renderer/panel', options: browserTarget('src/renderer/panel/main.ts', 'dist/renderer/panel/main.js'), assets: 'src/renderer/panel' },
];

/** Copy the static files of a renderer (html, css, images) next to its bundle. */
function copyAssets(srcDir, outDir) {
  const from = path.join(root, srcDir);
  if (!existsSync(from)) return 0;
  let n = 0;
  mkdirSync(outDir, { recursive: true });
  for (const name of readdirSync(from)) {
    const file = path.join(from, name);
    if (!statSync(file).isFile() || /\.(ts|tsx)$/.test(name)) continue;
    cpSync(file, path.join(outDir, name));
    n++;
  }
  return n;
}

async function run() {
  if (!watch) rmSync(dist, { recursive: true, force: true });
  let failed = false;
  const contexts = [];
  for (const t of targets) {
    const entry = path.join(root, t.options.entryPoints[0]);
    if (!existsSync(entry)) {
      console.log(`[build] atlandı: ${t.name} (${rel(entry)} henüz yok)`);
      continue;
    }
    const outDir = path.dirname(path.join(root, t.options.outfile));
    try {
      if (watch) {
        const ctx = await context(t.options);
        await ctx.watch();
        contexts.push(ctx);
      } else {
        await build(t.options);
      }
      const copied = t.assets ? copyAssets(t.assets, outDir) : 0;
      console.log(`[build] tamam: ${t.name} -> ${rel(path.join(root, t.options.outfile))}${copied ? ` (+${copied} dosya)` : ''}`);
    } catch (err) {
      failed = true;
      // esbuild has already printed the diagnostics; keep going so every error is reported.
      console.error(`[build] HATA: ${t.name}: ${err instanceof Error ? err.message.split('\n')[0] : String(err)}`);
    }
  }
  if (failed) {
    for (const ctx of contexts) await ctx.dispose();
    process.exit(1);
  }
  if (watch) console.log('[build] değişiklikler izleniyor (Ctrl+C ile çık)');
}

run().catch((err) => {
  console.error(err);
  process.exit(1);
});
