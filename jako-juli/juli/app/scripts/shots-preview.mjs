// Frame sequences of the developer preview page (scripts/preview) as PNG files, for looking at
// a movement frame by frame and for showing it to somebody else.
//
// Runs in Electron (the project's own; nothing else is needed): builds the preview, opens
// .cache/preview/index.html in a window that is never shown, has `window.pv` find the moment and
// film it, and writes a contact sheet (and, with --frames, every cut-out at full size) into
// .cache/shots/preview/. Electron's own data goes to .cache/shots/electron-data.
//
// Usage: node_modules/electron/dist/electron scripts/shots-preview.mjs <name> <seek> <frames> <everySteps> [options]
//   <seek>         a mode ('flying') or '~text' for a label that has that text in it ('~kalkış')
//                  ('~text@mode': the same while the bird is in that mode, '~teması@ground')
//                  or '^mode' for the moment the bird turns round in that mode ('^ground')
//                  or '#field>x' for a perched bird whose pose has that part at least x to either side ('#headRoll>0.25'),
//                  '#field>x@text' for the same while the label has that text in it ('#headRoll>0.3@izleme'),
//                  '#a>x&b<-y' for several parts at once ('>+x': at least x, '<-x': at most -x, one side only)
//   --size WxH     the cut-out around the bird, in room units (default 520x420)
//   --room WxH     the room (default 1920x1032, the real desktop)
//   --len N        the bird's length (default 205)   --seed N (51)   --hour N (10)
//   --cols N (6)   --zoom Z (0.5)   --dpr N (2)   --skip N: fine steps after the seek, before filming
//   --frames       also every cut-out as its own file   --no-build
//   --pointer X,Y  a still pointer held at that place of the room while seeking (the bird may look at it)
import { app, BrowserWindow } from 'electron';
import { spawnSync } from 'node:child_process';
import { mkdirSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const outDir = path.join(root, '.cache', 'shots', 'preview');
const args = process.argv.slice(2).filter((a) => a !== '.' && !a.endsWith('shots-preview.mjs'));
const flag = (name) => args.includes(`--${name}`);
const opt = (name, fallback) => (args.includes(`--${name}`) ? args[args.indexOf(`--${name}`) + 1] : fallback);
const pair = (text) => text.split('x').map(Number);
const [name, seek, framesArg, everyArg] = args;
if (!name || !seek || !framesArg || !everyArg) {
  console.error('usage: electron scripts/shots-preview.mjs <name> <seek> <frames> <everySteps> [options]');
  app.exit(2);
}
const [cutW, cutH] = pair(opt('size', '520x420'));
const [roomW, roomH] = pair(opt('room', '1920x1032'));

app.setPath('userData', path.join(root, '.cache', 'shots', 'electron-data'));
app.commandLine.appendSwitch('ignore-gpu-blocklist');

if (!flag('no-build')) {
  // ELECTRON_RUN_AS_NODE: this very binary as plain Node, for the build script.
  const r = spawnSync(process.execPath, [path.join(root, 'scripts', 'preview', 'build.mjs')], {
    stdio: 'inherit',
    cwd: root,
    env: { ...process.env, ELECTRON_RUN_AS_NODE: '1' },
  });
  if (r.status !== 0) app.exit(r.status ?? 1);
}

const png = (dataUrl) => Buffer.from(dataUrl.slice(dataUrl.indexOf(',') + 1), 'base64');
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

async function main() {
  mkdirSync(outDir, { recursive: true });
  const win = new BrowserWindow({ show: false, width: 1280, height: 800, webPreferences: { backgroundThrottling: false } });
  const errors = [];
  win.webContents.on('console-message', (_e, level, message) => {
    if (level >= 3) errors.push(message);
  });
  const js = (code) => win.webContents.executeJavaScript(code, true);
  await win.loadFile(path.join(root, '.cache', 'preview', 'index.html'), {
    search: `w=${roomW}&h=${roomH}&dpr=${opt('dpr', '2')}&seed=${opt('seed', '51')}&hour=${opt('hour', '10')}`,
  });
  for (let i = 0; i < 600 && !(await js('!!window.pv')); i++) await sleep(200);
  // The model and the photographs are decoded after the page starts.
  await sleep(2500);
  await js(`window.pv.cmd({ type: 'setBirdSize', lengthDip: ${Number(opt('len', '205'))} })`);
  if (opt('pointer', '')) await js(`window.pv.hold(${opt('pointer', '').split(',').map(Number).join(', ')})`);
  const found = await js(`window.pv.seek(${JSON.stringify(seek)}, 8 * 3600)`);
  const skip = Number(opt('skip', '0'));
  if (skip > 0) await js(`window.pv.film(2, ${skip}, -1, 0, 10, 10)`);
  const lines = await js(`window.pv.film(${Number(framesArg)}, ${Number(everyArg)}, -1, 0, ${cutW}, ${cutH})`);
  const compose = (cols, zoom) =>
    js(`(() => {
      window.pv.sheet(0, ${cols}, ${zoom});
      const cuts = [...document.querySelectorAll('body > div canvas')];
      const w = cuts[0].width;
      const h = cuts[0].height;
      const out = document.createElement('canvas');
      out.width = ${cols} * w + (${cols} - 1) * 2;
      out.height = Math.ceil(cuts.length / ${cols}) * (h + 2) - 2;
      const g = out.getContext('2d');
      g.fillStyle = '#000';
      g.fillRect(0, 0, out.width, out.height);
      cuts.forEach((cut, i) => g.drawImage(cut, (i % ${cols}) * (w + 2), Math.floor(i / ${cols}) * (h + 2)));
      return out.toDataURL('image/png');
    })()`);
  writeFileSync(path.join(outDir, `${name}.png`), png(await compose(Number(opt('cols', '6')), Number(opt('zoom', '0.5')))));
  writeFileSync(path.join(outDir, `${name}.txt`), `${found}\n${lines}\n`);
  if (flag('frames')) {
    const each = await js(`(() => {
      window.pv.sheet(0, 1, 1);
      return [...document.querySelectorAll('body > div canvas')].map((c) => c.toDataURL('image/png'));
    })()`);
    each.forEach((url, i) => writeFileSync(path.join(outDir, `${name}-${String(i).padStart(2, '0')}.png`), png(url)));
  }
  console.log(`[shots] ${found}`);
  console.log(`[shots] ${framesArg} kare -> ${path.relative(root, path.join(outDir, `${name}.png`))}`);
  if (errors.length) console.log(`[shots] konsol hataları:\n  ${errors.join('\n  ')}`);
  return errors.length ? 1 : 0;
}

app.on('window-all-closed', () => {});
app
  .whenReady()
  .then(main)
  .then(
    (code) => app.exit(code),
    (err) => {
      console.error(err);
      app.exit(1);
    },
  );
