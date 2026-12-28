import * as fs from 'node:fs';
import * as os from 'node:os';
import * as path from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import { canonicalJson } from '../../src/core/persist/canonicalJson';
import { parseEnvelope } from '../../src/core/persist/envelope';
import { stateChecksum } from '../../src/core/persist/migrate';
import { SCHEMA_VERSION } from '../../src/core/types';
import { SaveStore, SaveStoreError } from '../../src/main/persist/store';
import { makeFakeState, withTick } from '../helpers/fakeState';

const HOUR = 3_600_000;
const T0 = Date.UTC(2026, 11, 9, 8, 0, 0);
const base = makeFakeState();

const dirs: string[] = [];
function tempDir(): string {
  const d = fs.mkdtempSync(path.join(os.tmpdir(), 'papagan-store-'));
  dirs.push(d);
  return d;
}
afterEach(() => {
  for (const d of dirs.splice(0)) fs.rmSync(d, { recursive: true, force: true });
});

function clock(start = T0): { now: () => number; set: (ms: number) => void; add: (ms: number) => void } {
  let t = start;
  return { now: () => t, set: (ms) => (t = ms), add: (ms) => (t += ms) };
}

function files(dir: string): string[] {
  return fs.existsSync(dir) ? fs.readdirSync(dir).sort() : [];
}

function corrupt(file: string): void {
  fs.writeFileSync(file, fs.readFileSync(file, 'utf8').slice(0, 100));
}

describe('SaveStore basics', () => {
  it('first run: nothing to load, no problems', () => {
    const r = new SaveStore(tempDir()).load();
    expect(r).toEqual({ state: null, source: 'none', problemsTr: [] });
  });

  it('save/load round trip, prev rotation and first automatic backup', () => {
    const dir = tempDir();
    const c = clock();
    const s = new SaveStore(dir, { nowMs: c.now });
    s.save(withTick(base, 1));
    c.add(1000);
    s.save(withTick(base, 2));
    const r = new SaveStore(dir).load();
    expect(r.source).toBe('main');
    expect(r.problemsTr).toEqual([]);
    expect(r.state).toEqual(withTick(base, 2));
    expect(r.savedAtRealMs).toBe(T0 + 1000);
    const prev = parseEnvelope(fs.readFileSync(path.join(dir, 'state.prev.json'), 'utf8'));
    expect(prev.ok && prev.envelope.state.tick).toBe(1);
    expect(s.listBackups().length).toBe(1);
  });

  it('identity, name and RNG state survive a restart bit-identically', () => {
    const dir = tempDir();
    const st = makeFakeState({ seed: 99, name: 'Şakrak' });
    new SaveStore(dir).save(st);
    const r = new SaveStore(dir).load();
    // Values are bit-identical; the file stores keys in canonical (sorted) order.
    expect(r.state).toEqual(st);
    expect(canonicalJson(r.state)).toBe(canonicalJson(st));
    expect(r.state?.identity.name).toBe('Şakrak');
  });

  it('removes leftover temp files of interrupted writes', () => {
    const dir = tempDir();
    new SaveStore(dir).save(base);
    fs.writeFileSync(path.join(dir, 'state.json.tmp-123-4'), '{"half');
    new SaveStore(dir).load();
    expect(files(dir)).not.toContain('state.json.tmp-123-4');
  });
});

describe('recovery chain', () => {
  function threeSaves(dir: string): SaveStore {
    const c = clock();
    const s = new SaveStore(dir, { nowMs: c.now });
    for (let i = 1; i <= 3; i++) {
      s.save(withTick(base, i));
      c.add(2 * HOUR);
    }
    return s;
  }

  it('corrupt main -> prev; the bad file is quarantined, not deleted', () => {
    const dir = tempDir();
    threeSaves(dir);
    corrupt(path.join(dir, 'state.json'));
    const r = new SaveStore(dir, { nowMs: () => T0 + 10 * HOUR }).load();
    expect(r.source).toBe('prev');
    expect(r.recoveredFrom).toBe('state.prev.json');
    expect(r.state?.tick).toBe(2);
    expect(r.problemsTr.join(' ')).toMatch(/Ana kayıt dosyası \(state\.json\) kullanılamadı/);
    expect(files(dir).filter((f) => f.startsWith('state.json.corrupt-')).length).toBe(1);
    // Main was rewritten from the recovered state.
    expect(new SaveStore(dir).load().source).toBe('main');
  });

  it('missing main -> prev', () => {
    const dir = tempDir();
    threeSaves(dir);
    fs.unlinkSync(path.join(dir, 'state.json'));
    const r = new SaveStore(dir).load();
    expect(r.source).toBe('prev');
    expect(r.problemsTr[0]).toContain('bulunamadı');
  });

  it('corrupt main and prev -> newest valid backup, skipping a corrupt newer backup', () => {
    const dir = tempDir();
    const s = threeSaves(dir);
    const backups = s.listBackups();
    expect(backups.length).toBe(3);
    corrupt(path.join(dir, 'state.json'));
    fs.writeFileSync(path.join(dir, 'state.prev.json'), '');
    corrupt(path.join(dir, 'backups', backups[0]!.file));
    const r = new SaveStore(dir, { nowMs: () => T0 + 10 * HOUR }).load();
    expect(r.source).toBe('backup');
    expect(r.recoveredFrom).toBe(`backups/${backups[1]!.file}`);
    expect(r.state?.tick).toBe(2);
    expect(r.problemsTr.some((p) => p.includes('boş'))).toBe(true);
    expect(files(path.join(dir, 'backups')).some((f) => f.includes('.corrupt-'))).toBe(true);
  });

  it('nothing valid: returns none, keeps at most 3 corrupt files and reports the pruning', () => {
    const dir = tempDir();
    const s = threeSaves(dir);
    for (const b of s.listBackups()) corrupt(path.join(dir, 'backups', b.file));
    corrupt(path.join(dir, 'state.json'));
    corrupt(path.join(dir, 'state.prev.json'));
    const r = new SaveStore(dir, { nowMs: () => T0 + 10 * HOUR }).load();
    expect(r.state).toBeNull();
    expect(r.source).toBe('none');
    const corruptFiles = [...files(dir), ...files(path.join(dir, 'backups'))].filter((f) => f.includes('.corrupt-'));
    expect(corruptFiles.length).toBe(3);
    expect(r.problemsTr.some((p) => p.includes('en eskisi'))).toBe(true);
    expect(r.problemsTr[r.problemsTr.length - 1]).toContain('Geçerli hiçbir kayıt');
  });

  it('a file from a newer schema is refused and never touched; saving is blocked', () => {
    const dir = tempDir();
    threeSaves(dir);
    const main = path.join(dir, 'state.json');
    const env = JSON.parse(fs.readFileSync(main, 'utf8'));
    env.schemaVersion = SCHEMA_VERSION + 1;
    env.state.futureField = { x: 1 };
    env.checksum = stateChecksum(env.state);
    const text = JSON.stringify(env);
    fs.writeFileSync(main, text);
    const before = files(dir);
    const s = new SaveStore(dir);
    const r = s.load();
    expect(r.state).toBeNull();
    expect(r.problemsTr[0]).toContain('daha yeni');
    expect(s.blockedReasonTr).not.toBeNull();
    expect(() => s.save(base)).toThrow(SaveStoreError);
    expect(s.restoreBackup(s.listBackups()[0]!.file).state).toBeNull();
    expect(fs.readFileSync(main, 'utf8')).toBe(text);
    expect(files(dir)).toEqual(before);
  });

  it('migrates a v0 main file on load and keeps a pre-migration backup', () => {
    const dir = tempDir();
    const v0 = JSON.parse(JSON.stringify(base));
    v0.rngStreams = v0.rng;
    delete v0.rng;
    delete v0.identity.species;
    delete v0.options.tzOffsetMin;
    delete v0.options.circadianOffsetMs;
    const text = JSON.stringify({ app: 'papagan', schemaVersion: 0, savedAtRealMs: 5, checksum: stateChecksum(v0), state: v0 });
    fs.writeFileSync(path.join(dir, 'state.json'), text);
    const s = new SaveStore(dir, { nowMs: () => T0 });
    const r = s.load();
    expect(r.source).toBe('main');
    expect(r.state?.options.circadianOffsetMs).toBe(0);
    expect(r.state?.identity.species).toBe('Psittacus erithacus');
    const pre = s.listBackups().find((b) => b.file.endsWith('-pre-migration.json'));
    expect(pre).toBeDefined();
    expect(fs.readFileSync(path.join(dir, 'backups', pre!.file), 'utf8')).toBe(text);
    s.save(r.state!);
    expect(new SaveStore(dir).load().problemsTr).toEqual([]);
  });
});

describe('backups', () => {
  it('rotation keeps the newest 10 plus the newest of each of the last 7 days', () => {
    const dir = tempDir();
    const c = clock();
    const s = new SaveStore(dir, { nowMs: c.now });
    for (let i = 0; i < 24 * 10; i++) {
      s.save(withTick(base, i));
      c.add(HOUR);
    }
    const list = s.listBackups();
    const now = c.now();
    const recentDays = new Set(Array.from({ length: 7 }, (_, i) => new Date(now - i * 86_400_000).toISOString().slice(0, 10)));
    const days = new Set(list.map((b) => new Date(b.savedAtRealMs).toISOString().slice(0, 10)));
    for (const d of days) expect(recentDays.has(d)).toBe(true);
    expect(list.length).toBeLessThanOrEqual(17);
    expect(list.length).toBeGreaterThanOrEqual(10);
    // The newest 10 are hourly backups of the last 10 hours.
    for (let i = 0; i < 9; i++) expect(list[i]!.savedAtRealMs - list[i + 1]!.savedAtRealMs).toBe(HOUR);
    // Every one of the last 7 days that had saves still has a backup.
    const lastDay = now - HOUR;
    for (let i = 0; i < 7; i++) expect(days.has(new Date(lastDay - i * 86_400_000).toISOString().slice(0, 10))).toBe(true);
  });

  it('automatic backups happen at most once per hour of saves', () => {
    const dir = tempDir();
    const c = clock();
    const s = new SaveStore(dir, { nowMs: c.now });
    for (let i = 0; i < 59; i++) {
      s.save(withTick(base, i));
      c.add(60_000);
    }
    expect(s.listBackups().length).toBe(1);
    c.add(60_000);
    s.save(withTick(base, 99));
    expect(s.listBackups().length).toBe(2);
  });

  it('backupNow with a label, and invalid labels are refused', () => {
    const dir = tempDir();
    const s = new SaveStore(dir, { nowMs: () => T0 });
    s.save(base);
    const name = s.backupNow('pre-offline');
    expect(name).toMatch(/^state-\d{8}T\d{9}Z-pre-offline\.json$/);
    expect(s.listBackups().map((b) => b.file)).toContain(name);
    expect(() => s.backupNow('../x')).toThrow(SaveStoreError);
    expect(() => s.backupNow('BÜYÜK')).toThrow(SaveStoreError);
    expect(() => new SaveStore(tempDir()).backupNow()).toThrow(/Yedeklenecek/);
  });

  it('2000 consecutive saves keep the directory size bounded', () => {
    const dir = tempDir();
    const c = clock();
    const s = new SaveStore(dir, { nowMs: c.now });
    for (let i = 0; i < 2000; i++) {
      s.save(withTick(base, i));
      c.add(5 * 60_000); // ~7 days of saves every 5 minutes
    }
    const top = files(dir);
    const bk = files(path.join(dir, 'backups'));
    expect(top).toEqual(['backups', 'state.json', 'state.prev.json']);
    expect(bk.length).toBeLessThanOrEqual(17);
    const one = fs.statSync(path.join(dir, 'state.json')).size;
    const total = [...top.filter((f) => f !== 'backups').map((f) => path.join(dir, f)), ...bk.map((f) => path.join(dir, 'backups', f))]
      .reduce((sum, f) => sum + fs.statSync(f).size, 0);
    expect(total).toBeLessThan(one * 20);
    expect(new SaveStore(dir).load().state?.tick).toBe(1999);
  });
});

describe('restoreBackup', () => {
  it('restores a valid backup after backing up the current state', () => {
    const dir = tempDir();
    const c = clock();
    const s = new SaveStore(dir, { nowMs: c.now });
    s.save(withTick(base, 1));
    const first = s.listBackups()[0]!.file;
    c.add(2 * HOUR);
    s.save(withTick(base, 2));
    c.add(1000);
    const r = s.restoreBackup(first);
    expect(r.source).toBe('backup');
    expect(r.state?.tick).toBe(1);
    expect(r.recoveredFrom).toBe(`backups/${first}`);
    expect(s.listBackups().some((b) => b.file.endsWith('-pre-restore.json'))).toBe(true);
    const reload = new SaveStore(dir).load();
    expect(reload.state?.tick).toBe(1);
    const prev = parseEnvelope(fs.readFileSync(path.join(dir, 'state.prev.json'), 'utf8'));
    expect(prev.ok && prev.envelope.state.tick).toBe(2);
  });

  it('rejects path traversal and foreign names without touching anything', () => {
    const dir = tempDir();
    const s = new SaveStore(dir, { nowMs: () => T0 });
    s.save(base);
    fs.writeFileSync(path.join(os.tmpdir(), 'state-20260101T000000000Z.json'), 'x');
    const mainBefore = fs.readFileSync(path.join(dir, 'state.json'), 'utf8');
    const bad = [
      '../state.json',
      '..\\state.json',
      'state.json',
      'backups/state-20261209T080000000Z.json',
      '../../state-20260101T000000000Z.json',
      path.join(os.tmpdir(), 'state-20260101T000000000Z.json'),
      'state-20261209T080000000Z.json/../../x',
      'state-20261209T080000000Z.json\u0000',
      '',
    ];
    for (const name of bad) {
      const r = s.restoreBackup(name);
      expect(r.state, name).toBeNull();
      expect(r.problemsTr[0], name).toBe('Geçersiz yedek dosyası adı.');
    }
    expect(s.restoreBackup(123 as unknown as string).state).toBeNull();
    expect(s.restoreBackup('state-20200101T000000000Z.json').problemsTr[0]).toBe('Yedek dosyası bulunamadı.');
    expect(fs.readFileSync(path.join(dir, 'state.json'), 'utf8')).toBe(mainBefore);
    fs.unlinkSync(path.join(os.tmpdir(), 'state-20260101T000000000Z.json'));
  });

  it('a corrupt backup is refused and the current state stays', () => {
    const dir = tempDir();
    const s = new SaveStore(dir, { nowMs: () => T0 });
    s.save(withTick(base, 5));
    const b = s.listBackups()[0]!.file;
    corrupt(path.join(dir, 'backups', b));
    const before = files(path.join(dir, 'backups'));
    const r = s.restoreBackup(b);
    expect(r.state).toBeNull();
    expect(r.problemsTr[0]).toMatch(/^Yedek geri yüklenemedi/);
    expect(files(path.join(dir, 'backups'))).toEqual(before);
    expect(new SaveStore(dir).load().state?.tick).toBe(5);
  });
});

describe('export and deleteAll', () => {
  it('exports readable JSON that verifies; refuses a target inside the store', () => {
    const dir = tempDir();
    const out = tempDir();
    const s = new SaveStore(dir);
    expect(() => s.exportTo(path.join(out, 'x.json'))).toThrow(/Dışa aktarılacak/);
    s.save(base);
    const dest = path.join(out, 'papagan-yedek.json');
    s.exportTo(dest);
    const text = fs.readFileSync(dest, 'utf8');
    expect(text).toContain('\n  "state"');
    const r = parseEnvelope(text);
    expect(r.ok && r.envelope.state).toEqual(base);
    expect(() => s.exportTo(path.join(dir, 'state.json'))).toThrow(SaveStoreError);
    expect(() => s.exportTo(path.join(dir, 'backups', 'a.json'))).toThrow(SaveStoreError);
  });

  it('deleteAll removes only store files; foreign files are untouched', () => {
    const dir = tempDir();
    const c = clock();
    const s = new SaveStore(dir, { nowMs: c.now });
    for (let i = 0; i < 3; i++) {
      s.save(withTick(base, i));
      c.add(2 * HOUR);
    }
    corrupt(path.join(dir, 'state.json'));
    new SaveStore(dir, { nowMs: c.now }).load(); // creates a .corrupt- file
    const foreign = ['notes.txt', 'state.json.bak', 'state-mine.json', 'settings.json'];
    for (const f of foreign) fs.writeFileSync(path.join(dir, f), f);
    fs.writeFileSync(path.join(dir, 'backups', 'readme.txt'), 'kullanıcı dosyası');
    fs.mkdirSync(path.join(dir, 'models'));
    fs.writeFileSync(path.join(dir, 'models', 'bird.glb'), 'glb');
    s.deleteAll();
    expect(files(dir)).toEqual(['backups', 'models', ...foreign].sort());
    expect(files(path.join(dir, 'backups'))).toEqual(['readme.txt']);
    expect(files(path.join(dir, 'models'))).toEqual(['bird.glb']);
    expect(new SaveStore(dir).load()).toEqual({ state: null, source: 'none', problemsTr: [] });
  });

  it('deleteAll removes the empty backups directory and the store keeps working', () => {
    const dir = tempDir();
    const s = new SaveStore(dir);
    s.save(base);
    s.deleteAll();
    expect(files(dir)).toEqual([]);
    s.save(base);
    expect(new SaveStore(dir).load().source).toBe('main');
  });
});
