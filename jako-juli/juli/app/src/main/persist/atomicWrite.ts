/**
 * Crash-safe file replacement: write a temp file in the target's directory, fsync it, rename it
 * over the target, then fsync the directory where the platform allows it. A crash at any point
 * leaves either the old or the new complete file at `path` (rename is atomic on one volume).
 *
 * Windows: antivirus scanners and indexers briefly lock files, so a rename can fail with
 * EPERM / EBUSY / EACCES. Those are retried with a short bounded backoff; if the target stays
 * locked, the temp file is copied over the target and read back to verify. The copy fallback is
 * NOT atomic: a crash in the middle of it can damage the target, which is why the store always
 * keeps `state.prev.json` as a second complete copy.
 */
import * as path from 'node:path';
import { type FsLike, errCode, nodeFs } from './fsLike';

export interface AtomicWriteOptions {
  /** Rename attempts after the first failure (default 6). */
  renameRetries?: number;
  /** First backoff delay, ms; doubles each retry (default 10, so at most ~630 ms in total). */
  retryDelayMs?: number;
  /** Synchronous sleep; injectable for tests. */
  sleep?: (ms: number) => void;
}

/** Codes of transient Windows locking failures worth retrying. */
const RETRYABLE = new Set(['EPERM', 'EBUSY', 'EACCES']);

/** Temp files are named `<target>.tmp-<pid>-<n>`; the store removes leftovers (names.ts TMP_RE). */
let tmpCounter = 0;

export function sleepSync(ms: number): void {
  if (ms <= 0) return;
  Atomics.wait(new Int32Array(new SharedArrayBuffer(4)), 0, 0, ms);
}

export class AtomicWriteError extends Error {
  constructor(message: string, cause?: unknown) {
    super(message, { cause });
    this.name = 'AtomicWriteError';
  }
}

export function atomicWriteFileSync(
  target: string,
  data: string | Uint8Array,
  fsLike: FsLike = nodeFs,
  opts: AtomicWriteOptions = {},
): void {
  const bytes = typeof data === 'string' ? Buffer.from(data, 'utf8') : data;
  tmpCounter = (tmpCounter + 1) % 1_000_000_000;
  const tmp = `${target}.tmp-${process.pid}-${tmpCounter}`;
  try {
    writeAndSync(fsLike, tmp, bytes);
    renameWithRetry(fsLike, tmp, target, bytes, opts);
  } catch (err) {
    tryUnlink(fsLike, tmp);
    throw err;
  }
  fsyncDir(fsLike, path.dirname(target));
}

function writeAndSync(fsLike: FsLike, file: string, bytes: Uint8Array): void {
  const fd = fsLike.openSync(file, 'w');
  try {
    let off = 0;
    while (off < bytes.length) {
      const n = fsLike.writeSync(fd, bytes, off, bytes.length - off);
      if (!(n > 0)) throw new AtomicWriteError(`write made no progress on ${file}`);
      off += n;
    }
    fsLike.fsyncSync(fd);
  } finally {
    fsLike.closeSync(fd);
  }
}

function renameWithRetry(fsLike: FsLike, tmp: string, target: string, bytes: Uint8Array, opts: AtomicWriteOptions): void {
  const retries = opts.renameRetries ?? 6;
  const sleep = opts.sleep ?? sleepSync;
  let delay = opts.retryDelayMs ?? 10;
  let lastErr: unknown;
  for (let attempt = 0; attempt <= retries; attempt++) {
    try {
      fsLike.renameSync(tmp, target);
      return;
    } catch (err) {
      lastErr = err;
      if (!RETRYABLE.has(errCode(err) ?? '')) throw err;
      if (attempt < retries) {
        sleep(delay);
        delay *= 2;
      }
    }
  }
  copyAndVerify(fsLike, tmp, target, bytes, lastErr);
}

function copyAndVerify(fsLike: FsLike, tmp: string, target: string, bytes: Uint8Array, renameErr: unknown): void {
  try {
    fsLike.copyFileSync(tmp, target);
  } catch (err) {
    throw new AtomicWriteError(`rename and copy both failed for ${target}`, err ?? renameErr);
  }
  const back = fsLike.readFileSync(target);
  if (!sameBytes(back, bytes)) throw new AtomicWriteError(`copy fallback verification failed for ${target}`);
  tryUnlink(fsLike, tmp);
}

function sameBytes(a: Uint8Array, b: Uint8Array): boolean {
  if (a.length !== b.length) return false;
  for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) return false;
  return true;
}

/** Makes the rename durable on POSIX. Windows cannot open directories this way; that is fine. */
function fsyncDir(fsLike: FsLike, dir: string): void {
  let fd: number | undefined;
  try {
    fd = fsLike.openSync(dir, 'r');
    fsLike.fsyncSync(fd);
  } catch {
    // Not supported on this platform / file system.
  } finally {
    if (fd !== undefined) {
      try {
        fsLike.closeSync(fd);
      } catch {
        // Ignore: the data itself is already synced.
      }
    }
  }
}

function tryUnlink(fsLike: FsLike, file: string): void {
  try {
    if (fsLike.existsSync(file)) fsLike.unlinkSync(file);
  } catch {
    // Best effort; leftovers are removed by the store on the next load.
  }
}
