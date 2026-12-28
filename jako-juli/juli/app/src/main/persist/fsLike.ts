/**
 * The subset of synchronous `fs` the persistence layer uses. Injectable so tests can simulate
 * crashes, failed renames and partial writes at every step.
 */
import * as fs from 'node:fs';

export interface FsStatLike {
  size: number;
  isFile(): boolean;
  isDirectory(): boolean;
}

export interface FsLike {
  openSync(path: string, flags: string): number;
  /** Returns the number of bytes actually written (may be fewer than `length`). */
  writeSync(fd: number, buffer: Uint8Array, offset: number, length: number): number;
  fsyncSync(fd: number): void;
  closeSync(fd: number): void;
  renameSync(oldPath: string, newPath: string): void;
  copyFileSync(src: string, dest: string): void;
  readFileSync(path: string): Uint8Array;
  unlinkSync(path: string): void;
  readdirSync(path: string): string[];
  statSync(path: string): FsStatLike;
  existsSync(path: string): boolean;
  mkdirSync(path: string): void;
  rmdirSync(path: string): void;
}

export const nodeFs: FsLike = {
  openSync: (p, flags) => fs.openSync(p, flags),
  writeSync: (fd, buf, off, len) => fs.writeSync(fd, buf, off, len),
  fsyncSync: (fd) => fs.fsyncSync(fd),
  closeSync: (fd) => fs.closeSync(fd),
  renameSync: (a, b) => fs.renameSync(a, b),
  copyFileSync: (a, b) => fs.copyFileSync(a, b),
  readFileSync: (p) => fs.readFileSync(p),
  unlinkSync: (p) => fs.unlinkSync(p),
  readdirSync: (p) => fs.readdirSync(p),
  statSync: (p) => fs.statSync(p),
  existsSync: (p) => fs.existsSync(p),
  mkdirSync: (p) => {
    fs.mkdirSync(p, { recursive: true });
  },
  rmdirSync: (p) => fs.rmdirSync(p),
};

/** Error code of a Node fs error, if any. */
export function errCode(err: unknown): string | undefined {
  if (typeof err === 'object' && err !== null && 'code' in err) {
    const code = (err as { code: unknown }).code;
    return typeof code === 'string' ? code : undefined;
  }
  return undefined;
}
