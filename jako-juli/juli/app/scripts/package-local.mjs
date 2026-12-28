// Puts together a self-contained copy of the app on this Windows machine, without downloading
// anything and without zip tools: release/Papagan-<version>-win32-x64/Papagan.exe.
//   1. copy node_modules/electron/dist (the Electron this project is developed and tested with)
//   2. stage dist/ + a minimal package.json into resources/app.asar (@electron/asar),
//      remove default_app.asar, rename electron.exe -> Papagan.exe, add OKU-BENI.txt
//   3. check the result.
// The copy uses the same data folder as `npm start` (%APPDATA%\Papagan): the same bird.
// No icon/version resources are edited and nothing is signed. Expects a fresh `npm run build`.
// The app must not be running from the release folder while this runs (its files are in use).
// (scripts/package-win.mjs makes the zip for handing the app to someone else; it needs the
// official Electron zip, curl, unzip and zip.)
import { createPackage, extractFile, listPackage } from '@electron/asar';
import { cpSync, existsSync, mkdirSync, readFileSync, readdirSync, renameSync, rmSync, statSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const pkg = JSON.parse(readFileSync(path.join(root, 'package.json'), 'utf8'));
const electronDist = path.join(root, 'node_modules', 'electron', 'dist');
const electronVersion = JSON.parse(readFileSync(path.join(root, 'node_modules', 'electron', 'package.json'), 'utf8')).version;
const folder = `Papagan-${pkg.version}-win32-x64`;
const releaseDir = path.join(root, 'release');
const target = path.join(releaseDir, folder);
const work = path.join(root, '.cache', 'package-local');
const appDir = path.join(work, 'app');

const log = (m) => console.log(`[paket] ${m}`);
const fail = (m) => {
  console.error(`[paket] HATA: ${m}`);
  process.exit(1);
};
const mb = (n) => `${(n / 1024 / 1024).toFixed(1)} MB`;

if (!existsSync(path.join(electronDist, 'electron.exe'))) fail('node_modules/electron/dist/electron.exe yok (npx install-electron)');
for (const need of ['dist/main/main.cjs', 'dist/preload/overlay.cjs', 'dist/preload/panel.cjs', 'dist/renderer/overlay/index.html', 'dist/renderer/panel/index.html']) {
  if (!existsSync(path.join(root, need))) fail(`${need} yok: önce npm run build`);
}

/* ---------------------------- 1. Electron ---------------------------- */
try {
  rmSync(target, { recursive: true, force: true });
} catch (err) {
  fail(`eski paket silinemedi (uygulama oradan çalışıyor olabilir; önce kapatın): ${err.message}`);
}
mkdirSync(releaseDir, { recursive: true });
cpSync(electronDist, target, { recursive: true });

/* ---------------------------- 2. the app ---------------------------- */
rmSync(work, { recursive: true, force: true });
mkdirSync(appDir, { recursive: true });
cpSync(path.join(root, 'dist'), path.join(appDir, 'dist'), { recursive: true, filter: (src) => !src.endsWith('.map') });
const appPkg = { name: 'papagan', productName: 'Papagan', version: pkg.version, description: pkg.description, main: 'dist/main/main.cjs', license: pkg.license, private: true };
writeFileSync(path.join(appDir, 'package.json'), `${JSON.stringify(appPkg, null, 2)}\n`);
const asarPath = path.join(target, 'resources', 'app.asar');
await createPackage(appDir, asarPath);
rmSync(path.join(target, 'resources', 'default_app.asar'), { force: true });
renameSync(path.join(target, 'electron.exe'), path.join(target, 'Papagan.exe'));
rmSync(work, { recursive: true, force: true });

const readme = [
  `Papağan ${pkg.version} — masaüstünde yaşayan sanal jako (Windows, 64 bit; Electron ${electronVersion})`,
  '',
  'Bu klasör uygulamanın kendi başına çalışan kopyasıdır: başka hiçbir programa bağlı değildir.',
  '',
  'BAŞLATMA',
  '- Bu klasördeki Papagan.exe dosyasını çift tıklayın. Aynı anda yalnızca bir kopya çalışır.',
  '- Kuş, önceki çalıştırmalardaki aynı kuştur: kayıt bu klasörde değil, veri klasöründedir.',
  '',
  'VERİLER NEREDE SAKLANIR',
  '- %APPDATA%\\Papagan klasöründe (ör. C:\\Users\\<ad>\\AppData\\Roaming\\Papagan).',
  '- save\\ kayıtlar ve yedekler; settings.json ayarlar; log\\papagan.log uygulamanın günlüğü',
  '  (en çok iki dosya, her biri en çok 2 MB; ses ya da görüntü içermez).',
  '- Uygulama internete bağlanmaz. Mikrofon açıksa ses yalnızca o an işlenir, kaydedilmez.',
  '',
  'ÇIKIŞ',
  '- Görev çubuğunun sağındaki bildirim alanında (saat yanında, gerekirse ^ okuna tıklayın) papağan simgesine',
  '  sağ tıklayın ve "Çıkış"ı seçin.',
  '',
  'GÜNCELLEME',
  '- Kod değişince bu klasör kendiliğinden yenilenmez: uygulamayı kapatın, proje klasöründe',
  '  "npm run package:local" çalıştırın, Papagan.exe dosyasını yeniden açın.',
  '',
  'İMZASIZ UYGULAMA',
  '- Papagan.exe dijital olarak imzalanmamıştır; simgesi ve sürüm bilgisi Electron\'un varsayılanıdır.',
  '',
].join('\r\n');
writeFileSync(path.join(target, 'OKU-BENI.txt'), `\ufeff${readme}`);

/* ---------------------------- 3. check ---------------------------- */
const problems = [];
const has = (e) => existsSync(path.join(target, e));
for (const e of ['Papagan.exe', 'resources/app.asar', 'OKU-BENI.txt', 'ffmpeg.dll', 'icudtl.dat', 'resources.pak', 'v8_context_snapshot.bin']) if (!has(e)) problems.push(`eksik: ${e}`);
for (const e of ['electron.exe', 'resources/default_app.asar']) if (has(e)) problems.push(`olmamalı: ${e}`);

const asarFiles = listPackage(asarPath, { isPack: false }).map((f) => f.replace(/\\/g, '/'));
for (const f of ['/package.json', '/dist/main/main.cjs', '/dist/preload/overlay.cjs', '/dist/preload/panel.cjs', '/dist/renderer/overlay/index.html', '/dist/renderer/overlay/main.js', '/dist/renderer/panel/index.html', '/dist/renderer/panel/main.js']) {
  if (!asarFiles.includes(f)) problems.push(`app.asar içinde eksik: ${f}`);
}
const packedPkg = JSON.parse(extractFile(asarPath, 'package.json').toString('utf8'));
if (packedPkg.main !== 'dist/main/main.cjs' || packedPkg.productName !== 'Papagan') problems.push('app.asar package.json beklenen gibi değil');
// The packed main bundle is byte for byte the one just built.
if (!extractFile(asarPath, path.join('dist', 'main', 'main.cjs')).equals(readFileSync(path.join(root, 'dist', 'main', 'main.cjs')))) problems.push('app.asar içindeki main.cjs, dist içindekiyle aynı değil');

const size = (dir) => readdirSync(dir, { withFileTypes: true }).reduce((n, e) => n + (e.isDirectory() ? size(path.join(dir, e.name)) : statSync(path.join(dir, e.name)).size), 0);
log(`yazıldı: ${path.relative(root, target)} (${mb(size(target))}; app.asar ${asarFiles.length} girdi, ${mb(statSync(asarPath).size)})`);
if (problems.length > 0) fail(problems.join('; '));
log(`doğrulama tamam. Başlatma: ${path.join(target, 'Papagan.exe')}`);
