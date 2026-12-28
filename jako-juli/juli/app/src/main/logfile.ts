/**
 * The shell's log lines, kept in the app's own data folder as well: started on its own (not
 * from a terminal) the app has no console, and what it says would be lost.
 *
 * `<dir>/papagan.log`. When the file would pass `LOG_MAX_BYTES` it becomes `papagan.prev.log`
 * (the one before that is dropped) and a new one is begun, so at most twice that much is kept.
 * Only the lines the shell prints go here: never sound, never an image.
 */
import { appendFileSync, mkdirSync, renameSync, statSync } from 'node:fs';
import path from 'node:path';

/** One log file is at most this long. */
export const LOG_MAX_BYTES = 2 * 1024 * 1024;

const two = (n: number): string => String(n).padStart(2, '0');

/** Local date and time of day, e.g. `2026-12-10 08:28:45`. */
export function logStamp(d: Date): string {
  return `${d.getFullYear()}-${two(d.getMonth() + 1)}-${two(d.getDate())} ${two(d.getHours())}:${two(d.getMinutes())}:${two(d.getSeconds())}`;
}

export class LogFile {
  readonly file: string;
  readonly prev: string;
  private bytes: number | null = null;

  constructor(
    private readonly dir: string,
    private readonly now: () => Date = () => new Date(),
    private readonly maxBytes = LOG_MAX_BYTES,
    /** The file's name without '.log' (the gaze trace has its own file beside the log). */
    name = 'papagan',
  ) {
    this.file = path.join(dir, `${name}.log`);
    this.prev = path.join(dir, `${name}.prev.log`);
  }

  /** Appends one line. A log that cannot be written must never stop the bird: errors are swallowed. */
  write(line: string): void {
    try {
      const text = `${logStamp(this.now())} ${line.replace(/\r?\n/g, ' ')}\n`;
      const add = Buffer.byteLength(text);
      if (this.bytes === null) {
        mkdirSync(this.dir, { recursive: true });
        try {
          this.bytes = statSync(this.file).size;
        } catch {
          this.bytes = 0;
        }
      }
      if (this.bytes > 0 && this.bytes + add > this.maxBytes) {
        renameSync(this.file, this.prev);
        this.bytes = 0;
      }
      appendFileSync(this.file, text);
      this.bytes += add;
    } catch {
      // Looked at afresh on the next line.
      this.bytes = null;
    }
  }
}
