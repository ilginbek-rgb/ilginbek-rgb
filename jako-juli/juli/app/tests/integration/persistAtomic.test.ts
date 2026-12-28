/**
 * Fault injection: atomic writes and the save store under a crash, a transient error or a torn
 * write at every single fs step always leave a loadable store (main or prev).
 */
import * as fs from 'node:fs';
import * as os from 'node:os';
import * as path from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import { atomicWriteFileSync } from '../../src/main/persist/atomicWrite';
import type { FsLike, FsStatLike } from '../../src/main/persist/fsLike';
import { nodeFs } from '../../src/main/persist/fsLike';
import { SaveStore } from '../../src/main/persist/store';
import { makeFakeState, withTick } from '../helpers/fakeState';

type FaultMode = 'crash' | 'transient' | 'tornWrite';

/**
 * Fault-injecting FsLike over the real fs. Every call is one step; at step `failAt` it simulates
 * a process crash (this and every later call throws, so no cleanup runs), a single transient
 * errno failure, or a torn write (half the bytes reach the disk, then the process dies).
 */

class CrashError extends Error {}

class FaultFs implements FsLike {
  steps = 0;
  crashed = false;
  readonly log: string[] = [];

  constructor(
    public failAt = -1,
    public mode: FaultMode = 'crash',
    public code = 'EIO',
    private readonly inner: FsLike = nodeFs,
  ) {}

  private step(op: string): boolean {
    this.steps++;
    this.log.push(op);
    if (this.crashed) throw new CrashError(`dead process (${op})`);
    if (this.steps !== this.failAt) return false;
    if (this.mode === 'tornWrite' && (op === 'writeSync' || op === 'copyFileSync')) return true;
    if (this.mode === 'transient') {
      throw Object.assign(new Error(`injected ${this.code} at ${op}`), { code: this.code });
    }
    this.crashed = true;
    throw new CrashError(`injected crash at ${op}`);
  }

  openSync(p: string, flags: string): number {
    this.step('openSync');
    return this.inner.openSync(p, flags);
  }
  writeSync(fd: number, buf: Uint8Array, off: number, len: number): number {
    if (this.step('writeSync')) {
      this.inner.writeSync(fd, buf, off, Math.max(1, Math.floor(len / 2)));
      this.crashed = true;
      throw new CrashError('torn write');
    }
    return this.inner.writeSync(fd, buf, off, len);
  }
  fsyncSync(fd: number): void {
    this.step('fsyncSync');
    this.inner.fsyncSync(fd);
  }
  closeSync(fd: number): void {
    // Closing is not counted: the OS closes descriptors of a dead process anyway.
    this.inner.closeSync(fd);
  }
  renameSync(a: string, b: string): void {
    this.step('renameSync');
    this.inner.renameSync(a, b);
  }
  copyFileSync(a: string, b: string): void {
    if (this.step('copyFileSync')) {
      const bytes = this.inner.readFileSync(a);
      fs.writeFileSync(b, bytes.subarray(0, Math.floor(bytes.length / 2)));
      this.crashed = true;
      throw new CrashError('torn copy');
    }
    this.inner.copyFileSync(a, b);
  }
  readFileSync(p: string): Uint8Array {
    this.step('readFileSync');
    return this.inner.readFileSync(p);
  }
  unlinkSync(p: string): void {
    this.step('unlinkSync');
    this.inner.unlinkSync(p);
  }
  readdirSync(p: string): string[] {
    this.step('readdirSync');
    return this.inner.readdirSync(p);
  }
  statSync(p: string): FsStatLike {
    this.step('statSync');
    return this.inner.statSync(p);
  }
  existsSync(p: string): boolean {
    this.step('existsSync');
    return this.inner.existsSync(p);
  }
  mkdirSync(p: string): void {
    this.step('mkdirSync');
    this.inner.mkdirSync(p);
  }
  rmdirSync(p: string): void {
    this.step('rmdirSync');
    this.inner.rmdirSync(p);
  }
}

const dirs: string[] = [];
function tempDir(): string {
  const d = fs.mkdtempSync(path.join(os.tmpdir(), 'papagan-persist-'));
  dirs.push(d);
  return d;
}
afterEach(() => {
  for (const d of dirs.splice(0)) fs.rmSync(d, { recursive: true, force: true });
});

const noSleep = { sleep: (): void => {} };

describe('atomicWriteFileSync', () => {
  it('replaces the file and leaves no temp file', () => {
    const d = tempDir();
    const f = path.join(d, 'a.json');
    fs.writeFileSync(f, 'old');
    atomicWriteFileSync(f, 'new content ç');
    expect(fs.readFileSync(f, 'utf8')).toBe('new content ç');
    expect(fs.readdirSync(d)).toEqual(['a.json']);
  });

  it('retries EPERM/EBUSY renames with bounded backoff', () => {
    const d = tempDir();
    const f = path.join(d, 'a.json');
    let fails = 2;
    const sleeps: number[] = [];
    const flaky: FsLike = {
      ...nodeFs,
      renameSync: (a, b) => {
        if (fails-- > 0) throw Object.assign(new Error('locked'), { code: fails % 2 ? 'EPERM' : 'EBUSY' });
        nodeFs.renameSync(a, b);
      },
    };
    atomicWriteFileSync(f, 'x', flaky, { sleep: (ms) => sleeps.push(ms) });
    expect(fs.readFileSync(f, 'utf8')).toBe('x');
    expect(sleeps).toEqual([10, 20]);
  });

  it('falls back to copy + verify when the rename stays locked', () => {
    const d = tempDir();
    const f = path.join(d, 'a.json');
    fs.writeFileSync(f, 'old');
    const sleeps: number[] = [];
    const locked: FsLike = {
      ...nodeFs,
      renameSync: () => {
        throw Object.assign(new Error('locked'), { code: 'EPERM' });
      },
    };
    atomicWriteFileSync(f, 'fallback', locked, { sleep: (ms) => sleeps.push(ms) });
    expect(fs.readFileSync(f, 'utf8')).toBe('fallback');
    expect(fs.readdirSync(d)).toEqual(['a.json']);
    expect(sleeps.length).toBe(6);
    expect(sleeps.reduce((a, b) => a + b, 0)).toBeLessThan(1000);
  });

  it('does not retry non-transient errors and keeps the old target intact', () => {
    const d = tempDir();
    const f = path.join(d, 'a.json');
    fs.writeFileSync(f, 'old');
    let renames = 0;
    const broken: FsLike = {
      ...nodeFs,
      renameSync: () => {
        renames++;
        throw Object.assign(new Error('io'), { code: 'EIO' });
      },
    };
    expect(() => atomicWriteFileSync(f, 'new', broken, noSleep)).toThrow();
    expect(renames).toBe(1);
    expect(fs.readFileSync(f, 'utf8')).toBe('old');
    expect(fs.readdirSync(d)).toEqual(['a.json']);
  });

  it('handles short writes by looping', () => {
    const d = tempDir();
    const f = path.join(d, 'a.json');
    const shorty: FsLike = { ...nodeFs, writeSync: (fd, b, off, len) => nodeFs.writeSync(fd, b, off, Math.min(len, 7)) };
    const text = 'kısa yazmalar '.repeat(50);
    atomicWriteFileSync(f, text, shorty);
    expect(fs.readFileSync(f, 'utf8')).toBe(text);
  });
});

describe('save store under injected faults at every step', () => {
  const base = makeFakeState();
  const t0 = Date.UTC(2026, 11, 9, 8, 0, 0);

  /** Two good saves, then the third save (two hours later, so it also takes a backup) is faulted. */
  function prepare(): { dir: string; good: number } {
    const dir = tempDir();
    let now = t0;
    const s = new SaveStore(dir, { nowMs: () => now });
    s.save(withTick(base, 1));
    now += 60_000;
    s.save(withTick(base, 2));
    return { dir, good: 2 };
  }

  function faultedSave(dir: string, ffs: FaultFs, lockedRename = false): void {
    const fsImpl: FsLike = lockedRename
      ? {
          ...ffs,
          openSync: ffs.openSync.bind(ffs),
          writeSync: ffs.writeSync.bind(ffs),
          fsyncSync: ffs.fsyncSync.bind(ffs),
          closeSync: ffs.closeSync.bind(ffs),
          copyFileSync: ffs.copyFileSync.bind(ffs),
          readFileSync: ffs.readFileSync.bind(ffs),
          unlinkSync: ffs.unlinkSync.bind(ffs),
          readdirSync: ffs.readdirSync.bind(ffs),
          statSync: ffs.statSync.bind(ffs),
          existsSync: ffs.existsSync.bind(ffs),
          mkdirSync: ffs.mkdirSync.bind(ffs),
          rmdirSync: ffs.rmdirSync.bind(ffs),
          renameSync: (a: string, b: string) => {
            ffs.renameSync(a, a); // counts as a step and can fault, but never succeeds
            throw Object.assign(new Error('locked'), { code: 'EBUSY' });
          },
        }
      : ffs;
    const s = new SaveStore(dir, { fs: fsImpl, nowMs: () => t0 + 2 * 3_600_000, atomic: noSleep });
    try {
      s.save(withTick(base, 3));
    } catch {
      // Expected for injected faults.
    }
  }

  function countSteps(lockedRename: boolean): number {
    const { dir } = prepare();
    const probe = new FaultFs();
    faultedSave(dir, probe, lockedRename);
    const after = new SaveStore(dir).load();
    expect(after.state?.tick).toBe(3);
    return probe.steps;
  }

  for (const lockedRename of [false, true]) {
    for (const mode of ['crash', 'transient', 'tornWrite'] as const) {
      it(`${mode}${lockedRename ? ' (rename locked, copy fallback)' : ''}`, () => {
        const total = countSteps(lockedRename);
        expect(total).toBeGreaterThan(10);
        let tornTargets = 0;
        for (let k = 1; k <= total; k++) {
          const { dir, good } = prepare();
          const ffs = new FaultFs(k, mode, 'EIO');
          faultedSave(dir, ffs, lockedRename);
          const r = new SaveStore(dir).load();
          const where = `step ${k} (${ffs.log[k - 1] ?? '?'})`;
          if (mode === 'tornWrite' && ffs.log[k - 1] === 'copyFileSync') tornTargets++;
          expect(r.state, where).not.toBeNull();
          expect(['main', 'prev'], where).toContain(r.source);
          expect([good, 3], where).toContain(r.state?.tick);
          // After recovery the store is consistent again: a save + reload works.
          const s2 = new SaveStore(dir, { nowMs: () => t0 + 3 * 3_600_000 });
          s2.load();
          s2.save(withTick(base, 4));
          expect(new SaveStore(dir).load().state?.tick, where).toBe(4);
        }
        // With the rename locked, torn copies over the real targets were really exercised.
        if (mode === 'tornWrite' && lockedRename) expect(tornTargets).toBeGreaterThan(0);
      });
    }
  }
});
