// Builds the portable Windows zip on Linux, without Wine and without editing the PE:
//   1. official electron-v45.6.2-win32-x64.zip (cached in .cache/electron), SHA-256 checked
//      against node_modules/electron/checksums.json
//   2. unpack, stage dist/ + a minimal package.json, write resources/app.asar (@electron/asar),
//      remove default_app.asar, rename electron.exe -> Papagan.exe, add OKU-BENI.txt
//   3. zip to release/Papagan-<version>-win32-x64.zip and verify the zip.
// No icon/version resources are edited and nothing is signed. Expects a fresh `npm run build`.
// Needs `curl`, `unzip` and `zip` on PATH.
import { createPackage, extractFile, listPackage } from '@electron/asar';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { cpSync, existsSync, mkdirSync, readFileSync, renameSync, rmSync, statSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const pkg = JSON.parse(readFileSync(path.join(root, 'package.json'), 'utf8'));
const electronVersion = JSON.parse(readFileSync(path.join(root, 'node_modules', 'electron', 'package.json'), 'utf8')).version;
const zipName = `electron-v${electronVersion}-win32-x64.zip`;
const url = `https://github.com/electron/electron/releases/download/v${electronVersion}/${zipName}`;
const cacheDir = path.join(root, '.cache', 'electron');
const cached = path.join(cacheDir, zipName);
const work = path.join(root, '.cache', 'package');
const folder = `Papagan-${pkg.version}-win32-x64`;
const stage = path.join(work, folder);
const appDir = path.join(work, 'app');
const releaseDir = path.join(root, 'release');
const releaseZip = path.join(releaseDir, `${folder}.zip`);

const log = (m) => console.log(`[paket] ${m}`);
const fail = (m) => {
  console.error(`[paket] HATA: ${m}`);
  process.exit(1);
};
const sha256 = (file) => createHash('sha256').update(readFileSync(file)).digest('hex');
const mb = (n) => `${(n / 1024 / 1024).toFixed(1)} MB`;

/* ---------------------------- 1. Electron zip ---------------------------- */
const checksums = JSON.parse(readFileSync(path.join(root, 'node_modules', 'electron', 'checksums.json'), 'utf8'));
const expected = checksums[zipName];
if (!expected) fail(`${zipName} için checksums.json içinde SHA-256 yok`);
mkdirSync(cacheDir, { recursive: true });
if (existsSync(cached) && sha256(cached) !== expected) {
  log('önbellekteki zip bozuk; yeniden indirilecek');
  rmSync(cached);
}
if (!existsSync(cached)) {
  const part = `${cached}.part`;
  if (!(existsSync(part) && sha256(part) === expected)) {
    log(`indiriliyor: ${url}`);
    execFileSync('curl', ['-fL', '--retry', '3', '--silent', '--show-error', '-o', part, url], { stdio: 'inherit' });
  }
  renameSync(part, cached);
}
const actual = sha256(cached);
if (actual !== expected) fail(`SHA-256 uyuşmuyor: ${actual} != ${expected}`);
log(`${zipName} doğrulandı (SHA-256 ${actual.slice(0, 16)}…, ${mb(statSync(cached).size)})`);

/* ---------------------------- 2. stage ---------------------------- */
for (const need of ['dist/main/main.cjs', 'dist/preload/overlay.cjs', 'dist/preload/panel.cjs', 'dist/renderer/overlay/index.html', 'dist/renderer/panel/index.html']) {
  if (!existsSync(path.join(root, need))) fail(`${need} yok: önce npm run build`);
}
rmSync(work, { recursive: true, force: true });
mkdirSync(stage, { recursive: true });
execFileSync('unzip', ['-q', cached, '-d', stage]);

mkdirSync(appDir, { recursive: true });
cpSync(path.join(root, 'dist'), path.join(appDir, 'dist'), { recursive: true, filter: (src) => !src.endsWith('.map') });
const appPkg = { name: 'papagan', productName: 'Papagan', version: pkg.version, description: pkg.description, main: 'dist/main/main.cjs', license: pkg.license, private: true };
writeFileSync(path.join(appDir, 'package.json'), `${JSON.stringify(appPkg, null, 2)}\n`);
const asarPath = path.join(stage, 'resources', 'app.asar');
await createPackage(appDir, asarPath);
rmSync(path.join(stage, 'resources', 'default_app.asar'), { force: true });
renameSync(path.join(stage, 'electron.exe'), path.join(stage, 'Papagan.exe'));

const readme = [
  `Papağan ${pkg.version} — masaüstünde yaşayan sanal jako (Windows, 64 bit)`,
  '',
  'BAŞLATMA',
  `- Zip dosyasını kısa bir yola çıkarın (ör. C:\\Papagan). Zip'in içindeki "${folder}" klasöründeki Papagan.exe'yi çift tıklayın.`,
  '- İlk açılışta bakım paneli açılır; papağana bir isim verin. Papağan ekranın sağ altındaki tüneğinde yaşar.',
  '- Boş masaüstü alanlarına tıklamalar papağan penceresinden geçer; yalnızca papağan, kaplar ve dışkılar tıklanabilir.',
  '',
  'İMZASIZ UYGULAMA UYARISI (SmartScreen)',
  '- Bu uygulama dijital olarak imzalanmamıştır. Windows "Windows bilgisayarınızı korudu" uyarısı gösterebilir.',
  '  "Ek bilgi" ve ardından "Yine de çalıştır" ile açabilirsiniz.',
  '- Gerekirse zip dosyasına sağ tıklayıp Özellikler > "Engellemeyi kaldır" seçeneğini işaretleyin, sonra çıkarın.',
  '- Papagan.exe simgesi ve sürüm bilgisi Electron\'un varsayılanıdır (dosya değiştirilmedi).',
  '',
  'VERİLER NEREDE SAKLANIR',
  '- %APPDATA%\\Papagan klasöründe (ör. C:\\Users\\<ad>\\AppData\\Roaming\\Papagan).',
  '- save\\state.json ana kayıt, save\\state.prev.json önceki kayıt, save\\backups\\ yedekler; settings.json ayarlar.',
  '- Panelin "Kayıt" bölümünden dışa aktarabilir, yedekten geri yükleyebilir ya da her şeyi silebilirsiniz.',
  '- Uygulama internete bağlanmaz; kamera ve mikrofon bu sürümde yoktur.',
  '',
  'ÇIKIŞ',
  '- Görev çubuğunun sağındaki bildirim alanında (saat yanında, gerekirse ^ okuna tıklayın) papağan simgesine sağ tıklayın ve "Çıkış"ı seçin.',
  '- Aynı menüden paneli açabilir, duraklatabilir ve sesi kapatabilirsiniz.',
  '',
  'ÖNEMLİ: Bu derleme gerçek bir Windows bilgisayarda TEST EDİLMEDİ. Linux üzerinde hazırlandı ve yalnızca Linux',
  'üzerinde (xvfb altında) çalıştırıldı. Saydam pencere, tıklamanın arkaya geçmesi, bildirim alanı simgesi ve',
  'farklı ekran ölçekleri Windows\'ta ilk kez denenecek. Sorun görürseniz lütfen bildirin.',
  '',
].join('\r\n');
writeFileSync(path.join(stage, 'OKU-BENI.txt'), `\ufeff${readme}`);

/* ---------------------------- 3. zip and verify ---------------------------- */
mkdirSync(releaseDir, { recursive: true });
rmSync(releaseZip, { force: true });
execFileSync('zip', ['-q', '-r', '-X', '-9', releaseZip, folder], { cwd: work });
log(`yazıldı: ${path.relative(root, releaseZip)} (${mb(statSync(releaseZip).size)})`);

const entries = execFileSync('unzip', ['-Z1', releaseZip], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).split('\n').filter(Boolean);
const has = (e) => entries.includes(`${folder}/${e}`);
const problems = [];
for (const e of ['Papagan.exe', 'resources/app.asar', 'OKU-BENI.txt', 'ffmpeg.dll', 'icudtl.dat', 'resources.pak', 'v8_context_snapshot.bin']) if (!has(e)) problems.push(`eksik: ${e}`);
for (const e of ['electron.exe', 'resources/default_app.asar']) if (has(e)) problems.push(`olmamalı: ${e}`);

const check = path.join(work, 'verify');
mkdirSync(check, { recursive: true });
const asarCopy = path.join(check, 'app.asar');
writeFileSync(asarCopy, execFileSync('unzip', ['-p', releaseZip, `${folder}/resources/app.asar`], { maxBuffer: 256 * 1024 * 1024 }));
const asarFiles = listPackage(asarCopy, { isPack: false }).map((f) => f.replace(/\\/g, '/'));
for (const f of ['/package.json', '/dist/main/main.cjs', '/dist/preload/overlay.cjs', '/dist/preload/panel.cjs', '/dist/renderer/overlay/index.html', '/dist/renderer/overlay/main.js', '/dist/renderer/panel/index.html', '/dist/renderer/panel/main.js']) {
  if (!asarFiles.includes(f)) problems.push(`app.asar içinde eksik: ${f}`);
}
const packedPkg = JSON.parse(extractFile(asarCopy, 'package.json').toString('utf8'));
if (packedPkg.main !== 'dist/main/main.cjs' || packedPkg.productName !== 'Papagan') problems.push('app.asar package.json beklenen gibi değil');

const exe = execFileSync('unzip', ['-p', releaseZip, `${folder}/Papagan.exe`], { maxBuffer: 512 * 1024 * 1024 });
const peOff = exe.length > 0x40 ? exe.readUInt32LE(0x3c) : 0;
const isPE = exe.subarray(0, 2).toString('latin1') === 'MZ' && exe.subarray(peOff, peOff + 4).toString('latin1') === 'PE\0\0';
const machine = isPE ? exe.readUInt16LE(peOff + 4) : 0;
if (!isPE) problems.push('Papagan.exe bir PE dosyası değil');
else if (machine !== 0x8664) problems.push(`Papagan.exe x64 değil (makine 0x${machine.toString(16)})`);
rmSync(check, { recursive: true, force: true });

log(`zip: ${entries.length} girdi; app.asar: ${asarFiles.length} girdi; Papagan.exe: ${isPE ? `PE, makine 0x${machine.toString(16)}, ${mb(exe.length)}` : 'PE DEĞİL'}`);
log(`zip SHA-256: ${sha256(releaseZip)}`);
if (problems.length > 0) fail(problems.join('; '));
log('doğrulama tamam. Simge/sürüm kaynakları düzenlenmedi, imza yok; Windows üzerinde test EDİLMEDİ.');
