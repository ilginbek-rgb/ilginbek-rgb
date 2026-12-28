/**
 * Save store: one state file, the previous good save, rolling backups and quarantined corrupt
 * files, all inside `dir`:
 *
 *   state.json                      current save (envelope, canonical JSON)
 *   state.prev.json                 previous good save, rotated on every save
 *   backups/state-<UTC ts>[-label].json
 *   *.corrupt-<UTC ts>              files that failed verification (newest 3 kept)
 *
 * Load order: main -> prev -> newest valid backup. A file from a newer schema is never renamed,
 * rewritten or deleted; while the main file is newer the store refuses to write (`blockedReasonTr`).
 */
import * as path from 'node:path';
import { type ParseResult, makeEnvelope, parseEnvelope, serializeEnvelope } from '../../core/persist/envelope';
import type { SaveEnvelope, SimState } from '../../core/types';
import type { BackupInfo } from '../../shared/ipc';
import { type AtomicWriteOptions, atomicWriteFileSync } from './atomicWrite';
import { type FsLike, nodeFs } from './fsLike';
import {
  BACKUP_DIR,
  BACKUP_RE,
  CORRUPT_RE,
  LABEL_RE,
  MAIN_FILE,
  PREV_FILE,
  TMP_RE,
  backupName,
  dayKey,
  formatTs,
  isSafeBackupName,
  parseTs,
} from './names';

export interface LoadResult {
  state: SimState | null;
  source: 'main' | 'prev' | 'backup' | 'none';
  /** Store-relative path of the file the state was recovered from (prev or backup). */
  recoveredFrom?: string;
  /** Turkish explanation of everything unusual that happened. Empty on a clean load. */
  problemsTr: string[];
  savedAtRealMs?: number;
}

export interface SaveStoreOptions {
  fs?: FsLike;
  /** Newest backups always kept (default 10); the newest of each of the last 7 days is kept too. */
  maxBackups?: number;
  /** Real wall clock, epoch ms (default Date.now). */
  nowMs?: () => number;
  atomic?: AtomicWriteOptions;
}

/** Refusal with a Turkish message for the UI. */
export class SaveStoreError extends Error {
  readonly messageTr: string;

  constructor(messageTr: string) {
    super(messageTr);
    this.name = 'SaveStoreError';
    this.messageTr = messageTr;
  }
}

const HOUR_MS = 3_600_000;
const DAY_MS = 86_400_000;
const DAILY_KEEP_DAYS = 7;
const MAX_CORRUPT = 3;

interface Candidate {
  text: string;
  result: ParseResult;
}

interface BackupEntry {
  name: string;
  ms: number;
}

export class SaveStore {
  readonly dir: string;
  private readonly fs: FsLike;
  private readonly maxBackups: number;
  private readonly nowMs: () => number;
  private readonly atomicOpts: AtomicWriteOptions;
  private blocked: string | null = null;
  /** Text of the main file as last written or verified by this instance. */
  private knownGoodMain: string | null = null;
  /** Timestamp of the newest backup; undefined until first needed. */
  private lastBackupMs: number | null | undefined = undefined;

  constructor(dir: string, opts: SaveStoreOptions = {}) {
    this.dir = path.resolve(dir);
    this.fs = opts.fs ?? nodeFs;
    this.maxBackups = Math.max(1, Math.floor(opts.maxBackups ?? 10));
    this.nowMs = opts.nowMs ?? (() => Date.now());
    this.atomicOpts = opts.atomic ?? {};
  }

  /** Non-null while the main file belongs to a newer app version; saving is refused then. */
  get blockedReasonTr(): string | null {
    return this.blocked;
  }

  private get mainPath(): string {
    return path.join(this.dir, MAIN_FILE);
  }

  private get prevPath(): string {
    return path.join(this.dir, PREV_FILE);
  }

  private get backupDir(): string {
    return path.join(this.dir, BACKUP_DIR);
  }

  /* ------------------------------------------------------------------ */
  /* Load and recovery                                                   */
  /* ------------------------------------------------------------------ */

  load(): LoadResult {
    const problems: string[] = [];
    this.blocked = null;
    this.knownGoodMain = null;
    this.removeTempLeftovers();
    const hasMain = this.fs.existsSync(this.mainPath);
    const hasPrev = this.fs.existsSync(this.prevPath);
    const backups = this.backupEntries();
    if (!hasMain && !hasPrev && backups.length === 0) return { state: null, source: 'none', problemsTr: [] };

    if (hasMain) {
      const c = this.readCandidate(this.mainPath);
      if (c.result.ok) return this.accept(c, c.result.envelope, c.result.migratedFrom, 'main', undefined, problems);
      if (c.result.code === 'newer') {
        this.blocked = c.result.reasonTr;
        problems.push(c.result.reasonTr, 'Bu sürüm kayıt dosyasına yazmayacak.');
        return { state: null, source: 'none', problemsTr: problems };
      }
      problems.push(`Ana kayıt dosyası (${MAIN_FILE}) kullanılamadı: ${c.result.reasonTr}`);
      this.quarantine(this.mainPath, problems);
    } else {
      problems.push(`Ana kayıt dosyası (${MAIN_FILE}) bulunamadı.`);
    }

    const fallbacks: Array<{ file: string; rel: string; label: string; source: 'prev' | 'backup' }> = [];
    if (hasPrev) fallbacks.push({ file: this.prevPath, rel: PREV_FILE, label: 'Önceki kayıt', source: 'prev' });
    for (const b of backups) {
      fallbacks.push({ file: path.join(this.backupDir, b.name), rel: `${BACKUP_DIR}/${b.name}`, label: 'Yedek', source: 'backup' });
    }
    for (const f of fallbacks) {
      const c = this.readCandidate(f.file);
      if (c.result.ok) {
        problems.push(`${f.label} (${f.rel}) yüklendi.`);
        return this.accept(c, c.result.envelope, c.result.migratedFrom, f.source, f.rel, problems);
      }
      problems.push(`${f.label} (${f.rel}) kullanılamadı: ${c.result.reasonTr}`);
      if (c.result.code !== 'newer') this.quarantine(f.file, problems);
    }
    problems.push('Geçerli hiçbir kayıt bulunamadı. Bozuk dosyalar silinmedi, yeniden adlandırılarak saklandı.');
    return { state: null, source: 'none', problemsTr: problems };
  }

  private accept(
    c: Candidate,
    envelope: SaveEnvelope,
    migratedFrom: number | undefined,
    source: 'main' | 'prev' | 'backup',
    recoveredFrom: string | undefined,
    problems: string[],
  ): LoadResult {
    if (migratedFrom !== undefined) {
      try {
        const name = this.writeBackupText(c.text, 'pre-migration');
        problems.push(`Kayıt şema v${migratedFrom} biçiminden güncel biçime dönüştürüldü; eski hali ${BACKUP_DIR}/${name} olarak yedeklendi.`);
      } catch {
        problems.push(`Kayıt şema v${migratedFrom} biçiminden dönüştürüldü, ancak eski halinin yedeği alınamadı.`);
      }
    }
    if (source === 'main' && migratedFrom === undefined) {
      this.knownGoodMain = c.text;
    } else if (source !== 'main') {
      try {
        this.writeMain(serializeEnvelope(envelope));
        problems.push(`Kurtarılan kayıt yeniden ${MAIN_FILE} olarak yazıldı.`);
      } catch {
        problems.push(`Kurtarılan kayıt ${MAIN_FILE} dosyasına yazılamadı; bir sonraki kayıtta yeniden denenecek.`);
      }
    }
    const out: LoadResult = { state: envelope.state, source, problemsTr: problems, savedAtRealMs: envelope.savedAtRealMs };
    if (recoveredFrom !== undefined) out.recoveredFrom = recoveredFrom;
    return out;
  }

  private readCandidate(file: string): Candidate {
    let text: string;
    try {
      text = Buffer.from(this.fs.readFileSync(file)).toString('utf8');
    } catch {
      return { text: '', result: { ok: false, code: 'invalid', reasonTr: 'Dosya okunamadı.' } };
    }
    return { text, result: parseEnvelope(text) };
  }

  /** Renames a bad file to `<name>.corrupt-<ts>` and keeps only the newest few of those. */
  private quarantine(file: string, problems: string[]): void {
    let ms = this.nowMs();
    let target = `${file}.corrupt-${formatTs(ms)}`;
    while (this.fs.existsSync(target)) target = `${file}.corrupt-${formatTs(++ms)}`;
    try {
      this.fs.renameSync(file, target);
      problems.push(`Bozuk dosya silinmedi, ${path.relative(this.dir, target).split(path.sep).join('/')} adıyla saklandı.`);
    } catch {
      problems.push(`Bozuk dosya (${path.basename(file)}) yeniden adlandırılamadı; olduğu gibi bırakıldı.`);
      return;
    }
    this.pruneCorrupt(problems);
  }

  private pruneCorrupt(problems: string[]): void {
    const all: Array<{ file: string; ms: number }> = [];
    for (const d of [this.dir, this.backupDir]) {
      for (const name of this.listDir(d)) {
        const m = CORRUPT_RE.exec(name);
        if (m) all.push({ file: path.join(d, name), ms: parseTs(m[2] ?? '') });
      }
    }
    all.sort((a, b) => b.ms - a.ms);
    for (const old of all.slice(MAX_CORRUPT)) {
      try {
        this.fs.unlinkSync(old.file);
        problems.push(`En fazla ${MAX_CORRUPT} bozuk dosya saklanır; en eskisi (${path.basename(old.file)}) silindi.`);
      } catch {
        // Keeping an extra corrupt file is harmless.
      }
    }
  }

  private removeTempLeftovers(): void {
    for (const d of [this.dir, this.backupDir]) {
      for (const name of this.listDir(d)) {
        if (!TMP_RE.test(name)) continue;
        try {
          this.fs.unlinkSync(path.join(d, name));
        } catch {
          // A leftover temp file is harmless.
        }
      }
    }
  }

  /* ------------------------------------------------------------------ */
  /* Save                                                                */
  /* ------------------------------------------------------------------ */

  save(state: SimState): void {
    if (this.blocked) throw new SaveStoreError(this.blocked);
    const text = serializeEnvelope(makeEnvelope(state, this.nowMs()));
    this.writeMain(text);
    this.maybeAutoBackup();
  }

  /** Rotates the current main file (if valid) to prev, then atomically replaces main. */
  private writeMain(text: string): void {
    this.fs.mkdirSync(this.dir);
    if (this.fs.existsSync(this.mainPath)) {
      let current: string | null = null;
      try {
        current = Buffer.from(this.fs.readFileSync(this.mainPath)).toString('utf8');
      } catch {
        current = null; // Unreadable right now: keep the existing prev instead of rotating.
      }
      if (current !== null) {
        const verdict = current === this.knownGoodMain ? null : parseEnvelope(current);
        if (verdict === null || verdict.ok) {
          atomicWriteFileSync(this.prevPath, current, this.fs, this.atomicOpts);
        } else if (verdict.code === 'newer') {
          this.blocked = verdict.reasonTr;
          throw new SaveStoreError(verdict.reasonTr);
        } else {
          this.quarantine(this.mainPath, []);
        }
      }
    }
    this.knownGoodMain = null;
    atomicWriteFileSync(this.mainPath, text, this.fs, this.atomicOpts);
    this.knownGoodMain = text;
  }

  private maybeAutoBackup(): void {
    if (this.lastBackupMs === undefined) this.lastBackupMs = this.backupEntries()[0]?.ms ?? null;
    const now = this.nowMs();
    const last = this.lastBackupMs;
    if (last !== null && now - last < HOUR_MS && now >= last) return;
    try {
      this.backupNow();
    } catch {
      // The save itself succeeded; the backup is retried on the next save.
    }
  }

  /* ------------------------------------------------------------------ */
  /* Backups                                                             */
  /* ------------------------------------------------------------------ */

  /**
   * Copies the current valid save (main, else prev) into backups/ and prunes old backups.
   * Returns the new backup's file name. Call before applying an offline policy.
   */
  backupNow(label?: string): string {
    if (label !== undefined && !LABEL_RE.test(label)) {
      throw new SaveStoreError('Geçersiz yedek etiketi (yalnızca küçük harf, rakam ve tire).');
    }
    const text = this.currentValidText();
    if (text === null) throw new SaveStoreError('Yedeklenecek geçerli bir kayıt yok.');
    return this.writeBackupText(text, label);
  }

  private writeBackupText(text: string, label?: string): string {
    this.fs.mkdirSync(this.backupDir);
    let ms = this.nowMs();
    let name = backupName(ms, label);
    while (this.fs.existsSync(path.join(this.backupDir, name))) name = backupName(++ms, label);
    atomicWriteFileSync(path.join(this.backupDir, name), text, this.fs, this.atomicOpts);
    this.lastBackupMs = ms;
    this.pruneBackups();
    return name;
  }

  /** Keeps the newest `maxBackups` plus the newest backup of each of the last 7 UTC days. */
  private pruneBackups(): void {
    const entries = this.backupEntries();
    const keep = new Set(entries.slice(0, this.maxBackups).map((e) => e.name));
    const now = this.nowMs();
    const days = new Set<string>();
    for (let i = 0; i < DAILY_KEEP_DAYS; i++) days.add(dayKey(now - i * DAY_MS));
    const seenDays = new Set<string>();
    for (const e of entries) {
      const d = dayKey(e.ms);
      if (days.has(d) && !seenDays.has(d)) {
        seenDays.add(d);
        keep.add(e.name);
      }
    }
    for (const e of entries) {
      if (keep.has(e.name)) continue;
      try {
        this.fs.unlinkSync(path.join(this.backupDir, e.name));
      } catch {
        // Retried at the next prune.
      }
    }
  }

  /** Backups newest first. */
  listBackups(): BackupInfo[] {
    const out: BackupInfo[] = [];
    for (const e of this.backupEntries()) {
      try {
        const st = this.fs.statSync(path.join(this.backupDir, e.name));
        if (st.isFile()) out.push({ file: e.name, savedAtRealMs: e.ms, sizeBytes: st.size });
      } catch {
        // Vanished between listing and stat.
      }
    }
    return out;
  }

  private backupEntries(): BackupEntry[] {
    const out: BackupEntry[] = [];
    for (const name of this.listDir(this.backupDir)) {
      const m = BACKUP_RE.exec(name);
      if (m) out.push({ name, ms: parseTs(m[1] ?? '') });
    }
    return out.sort((a, b) => b.ms - a.ms || (a.name < b.name ? 1 : a.name > b.name ? -1 : 0));
  }

  /**
   * Replaces the current save with a verified backup. The current state is backed up first
   * (`pre-restore`). A bad name or an invalid backup changes nothing.
   */
  restoreBackup(file: string): LoadResult {
    const refuse = (msg: string): LoadResult => ({ state: null, source: 'none', problemsTr: [msg] });
    if (!isSafeBackupName(file)) return refuse('Geçersiz yedek dosyası adı.');
    if (this.blocked) return refuse(this.blocked);
    const full = path.join(this.backupDir, file);
    if (!this.fs.existsSync(full)) return refuse('Yedek dosyası bulunamadı.');
    const c = this.readCandidate(full);
    if (!c.result.ok) return refuse(`Yedek geri yüklenemedi: ${c.result.reasonTr}`);
    const envelope = c.result.envelope;

    const problems: string[] = [];
    try {
      const pre = this.backupNow('pre-restore');
      problems.push(`Geri yüklemeden önce mevcut durum ${BACKUP_DIR}/${pre} olarak yedeklendi.`);
    } catch (err) {
      if (!(err instanceof SaveStoreError)) throw err;
      problems.push('Geri yüklemeden önce yedeklenecek geçerli bir mevcut kayıt yoktu.');
    }
    if (c.result.migratedFrom !== undefined) {
      problems.push(`Yedek şema v${c.result.migratedFrom} biçiminden güncel biçime dönüştürüldü.`);
    }
    this.writeMain(serializeEnvelope(envelope));
    problems.push(`${BACKUP_DIR}/${file} geri yüklendi.`);
    return {
      state: envelope.state,
      source: 'backup',
      recoveredFrom: `${BACKUP_DIR}/${file}`,
      problemsTr: problems,
      savedAtRealMs: envelope.savedAtRealMs,
    };
  }

  /* ------------------------------------------------------------------ */
  /* Export and delete                                                   */
  /* ------------------------------------------------------------------ */

  /** Writes the current valid save as readable (indented) JSON. `destPath` must lie outside the store. */
  exportTo(destPath: string): void {
    const dest = path.resolve(destPath);
    const rel = path.relative(this.dir, dest);
    if (rel === '' || (!rel.startsWith('..') && !path.isAbsolute(rel))) {
      throw new SaveStoreError('Dışa aktarma hedefi kayıt klasörünün dışında olmalı.');
    }
    const text = this.currentValidText();
    if (text === null) throw new SaveStoreError('Dışa aktarılacak geçerli bir kayıt yok.');
    const parsed = parseEnvelope(text);
    if (!parsed.ok) throw new SaveStoreError(parsed.reasonTr);
    atomicWriteFileSync(dest, `${JSON.stringify(parsed.envelope, null, 2)}\n`, this.fs, this.atomicOpts);
  }

  /** Deletes every file this store created (and only those); foreign files are left untouched. */
  deleteAll(): void {
    for (const name of this.listDir(this.dir)) {
      if (name === MAIN_FILE || name === PREV_FILE || CORRUPT_RE.test(name) || TMP_RE.test(name)) {
        this.fs.unlinkSync(path.join(this.dir, name));
      }
    }
    for (const name of this.listDir(this.backupDir)) {
      if (BACKUP_RE.test(name) || CORRUPT_RE.test(name) || TMP_RE.test(name)) {
        this.fs.unlinkSync(path.join(this.backupDir, name));
      }
    }
    if (this.fs.existsSync(this.backupDir) && this.listDir(this.backupDir).length === 0) {
      this.fs.rmdirSync(this.backupDir);
    }
    this.blocked = null;
    this.knownGoodMain = null;
    this.lastBackupMs = null;
  }

  /* ------------------------------------------------------------------ */
  /* Helpers                                                             */
  /* ------------------------------------------------------------------ */

  /** Text of the newest valid save on disk (main, else prev), or null. */
  private currentValidText(): string | null {
    for (const file of [this.mainPath, this.prevPath]) {
      if (!this.fs.existsSync(file)) continue;
      const c = this.readCandidate(file);
      if (c.text !== '' && (c.text === this.knownGoodMain || c.result.ok)) return c.text;
    }
    return null;
  }

  private listDir(dir: string): string[] {
    try {
      return this.fs.readdirSync(dir);
    } catch {
      return [];
    }
  }
}
