// Builds the developer preview page (scripts/preview) into .cache/preview. Not part of the app.
// Usage: node scripts/preview/build.mjs
import { build } from 'esbuild';
import { cpSync, mkdirSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..', '..');
const out = path.join(root, '.cache', 'preview');
mkdirSync(out, { recursive: true });
for (const name of ['preview', 'model']) {
  await build({
    entryPoints: [path.join(here, `${name}.ts`)],
    outfile: path.join(out, `${name}.js`),
    bundle: true,
    format: 'iife',
    platform: 'browser',
    target: 'chrome130',
    sourcemap: true,
    logLevel: 'warning',
    absWorkingDir: root,
    loader: { '.glb': 'binary', '.jpg': 'binary', '.png': 'binary', '.bin': 'binary' },
  });
}
cpSync(path.join(here, 'index.html'), path.join(out, 'index.html'));
cpSync(path.join(here, 'model.html'), path.join(out, 'model.html'));
console.log('preview built');
