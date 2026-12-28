/**
 * The habitat files on disk. This bird's file lives in the app's own data folder and is the
 * only thing written; the neighbour's files are only read. A presence file is rewritten twice
 * a second and is worthless three seconds later, so it is not synced to disk and a failed
 * write is simply tried again on the next turn (the neighbour may be reading the file).
 */
import * as fs from 'node:fs';
import * as path from 'node:path';
import { HABITAT_MAX_BYTES } from './logic/habitat';
import type { Presence } from './logic/habitat';

export class HabitatFiles {
  private readonly dir: string;
  private readonly own: string;
  private readonly tmp: string;
  private ready = false;
  private shown = false;
  private failing = false;
  /** This bird's other files now shown (and, with a leading "!", those whose writing failed once). */
  private readonly extra = new Set<string>();

  constructor(
    dataDir: string,
    session: string,
    /** Folder of the neighbour's files, or null when there is none on this system. */
    private readonly neighbourDir: string | null,
    private readonly log: (m: string) => void,
  ) {
    this.dir = path.join(dataDir, 'habitat', 'v1');
    this.own = path.join(this.dir, 'papagan.json');
    this.tmp = `${this.own}.${session}.tmp`;
  }

  /**
   * Shows this bird to its neighbour, or takes the file away when there is nothing to show.
   * False when the file could not be written this time (the caller tries again at once).
   */
  publish(p: Presence | null): boolean {
    if (!p) {
      this.withdraw();
      return true;
    }
    try {
      if (!this.ready) {
        fs.mkdirSync(this.dir, { recursive: true });
        this.ready = true;
      }
      fs.writeFileSync(this.tmp, JSON.stringify(p), 'utf8');
      fs.renameSync(this.tmp, this.own);
      if (!this.shown || this.failing) this.log(`habitat: showing this bird in ${this.own}`);
      this.shown = true;
      this.failing = false;
      return true;
    } catch (err) {
      if (!this.failing) this.log(`habitat: could not write this bird's file (${err instanceof Error ? err.message : String(err)}); trying again`);
      this.failing = true;
      try {
        fs.rmSync(this.tmp, { force: true });
      } catch {
        // Nothing to clean up.
      }
      return false;
    }
  }

  /**
   * Writes one more of this bird's files (`name`, in the same folder; temporary file and rename),
   * or takes it away when `data` is null. False when it could not be written this time.
   */
  publishFile(name: string, data: Uint8Array | null): boolean {
    const file = path.join(this.dir, name);
    const tmp = `${file}.tmp`;
    if (!data) {
      if (this.extra.delete(name)) {
        for (const f of [file, tmp]) {
          try {
            fs.rmSync(f, { force: true });
          } catch {
            // The neighbour drops a stale file by its date anyway.
          }
        }
      }
      return true;
    }
    try {
      fs.mkdirSync(this.dir, { recursive: true });
      fs.writeFileSync(tmp, data);
      fs.renameSync(tmp, file);
      if (!this.extra.has(name)) this.log(`habitat: showing ${name} in ${file} (${data.length} bytes)`);
      this.extra.add(name);
      return true;
    } catch (err) {
      try {
        fs.rmSync(tmp, { force: true });
      } catch {
        // Nothing to clean up.
      }
      if (!this.extra.has(`!${name}`)) this.log(`habitat: could not write ${name} (${err instanceof Error ? err.message : String(err)}); trying again`);
      this.extra.add(`!${name}`);
      return false;
    }
  }

  withdraw(): void {
    for (const name of [...this.extra].filter((n) => !n.startsWith('!'))) this.publishFile(name, null);
    if (!this.shown) return;
    this.shown = false;
    for (const f of [this.own, this.tmp]) {
      try {
        fs.rmSync(f, { force: true });
      } catch {
        // The neighbour drops a stale file by its date anyway.
      }
    }
  }

  /** Bytes of one of the neighbour's files, or null when it is missing, larger than `maxBytes` or unreadable. */
  readBytes(name: string, maxBytes: number): Uint8Array | null {
    if (!this.neighbourDir) return null;
    try {
      const file = path.join(this.neighbourDir, name);
      if (fs.statSync(file).size > maxBytes) return null;
      return fs.readFileSync(file);
    } catch {
      return null;
    }
  }

  /** Text of one of the neighbour's files, or null when it is missing, too large or unreadable. */
  read(name: string): string | null | undefined {
    if (!this.neighbourDir) return null;
    try {
      const file = path.join(this.neighbourDir, name);
      if (fs.statSync(file).size > HABITAT_MAX_BYTES) return null;
      return fs.readFileSync(file, 'utf8');
    } catch (err) {
      // Not there is an answer; there but held by its writer is none.
      const code = (err as NodeJS.ErrnoException).code;
      return code === 'ENOENT' || code === 'ENOTDIR' ? null : undefined;
    }
  }
}
