/**
 * The shell's log file in the app's own data folder: every line with its local time, a file
 * that never grows past its limit, and a log that cannot be written never throws.
 */
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import { LOG_MAX_BYTES, LogFile, logStamp } from '../../src/main/logfile';
import { brainLogLine, lookCode } from '../../src/main/host';
import { LABEL } from '../../src/core/behaviour/types';
import { GAZE_POSTURES } from '../../src/core/neuro/gaze';

const made: string[] = [];
function tmp(): string {
  const d = fs.mkdtempSync(path.join(os.tmpdir(), 'papagan-log-'));
  made.push(d);
  return d;
}
afterEach(() => {
  for (const d of made.splice(0)) fs.rmSync(d, { recursive: true, force: true });
});

describe('shell: log file', () => {
  it('stamps with the local date and time of day', () => {
    expect(logStamp(new Date(2026, 11, 10, 8, 28, 45))).toBe('2026-12-10 08:28:45');
    expect(logStamp(new Date(2027, 0, 3, 0, 5, 9))).toBe('2027-01-03 00:05:09');
  });

  it('makes its folder and appends one stamped line per call; a line break inside a line does not make two', () => {
    const dir = path.join(tmp(), 'log');
    const log = new LogFile(dir, () => new Date(2026, 11, 10, 8, 28, 45));
    log.write('[papagan] started');
    log.write('[papagan] two\nlines');
    const text = fs.readFileSync(path.join(dir, 'papagan.log'), 'utf8');
    expect(text).toBe('2026-12-10 08:28:45 [papagan] started\n2026-12-10 08:28:45 [papagan] two lines\n');
  });

  it('goes on in the file a run before it left', () => {
    const dir = tmp();
    new LogFile(dir).write('first run');
    new LogFile(dir).write('second run');
    const lines = fs.readFileSync(path.join(dir, 'papagan.log'), 'utf8').trim().split('\n');
    expect(lines).toHaveLength(2);
    expect(lines[0]).toMatch(/ first run$/);
    expect(lines[1]).toMatch(/ second run$/);
  });

  it('never passes its limit: the full file becomes the previous one, and only one previous one is kept', () => {
    const dir = tmp();
    const max = 1000;
    const log = new LogFile(dir, () => new Date(2026, 11, 10, 8, 0, 0), max);
    const line = 'x'.repeat(79);
    // 100 bytes a line with the stamp: 35 lines are three and a half files.
    for (let i = 0; i < 35; i++) {
      log.write(line);
      expect(fs.statSync(log.file).size).toBeLessThanOrEqual(max);
    }
    expect(fs.readdirSync(dir).sort()).toEqual(['papagan.log', 'papagan.prev.log']);
    expect(fs.statSync(log.prev).size).toBe(max);
    expect(fs.statSync(log.file).size).toBe(500);
  });

  it('a limit that keeps days of the bird: four days of a line every 20 s fit in the two files', () => {
    const brainLine = '[papagan] brain: heard 759.8 min, loudest band since last line -34.6 dBFS, arousal 0, nerve 0 Hz, field L 0 Hz, memory 0 Hz, doing: yem işleme';
    const perLine = Buffer.byteLength(`2026-12-10 08:28:45 ${brainLine}\n`);
    expect((4 * 24 * 3600 * perLine) / 20).toBeLessThan(2 * LOG_MAX_BYTES);
  });

  it('the brain line as the host writes it now, with the longest value each of its fields can take, still fits four days in the two files', () => {
    const bytes = (s: string): number => Buffer.byteLength(s);
    const longest = (xs: readonly string[]): string => xs.reduce((a, b) => (bytes(b) > bytes(a) ? b : a), '');
    const looks: string[] = ['-'];
    for (let g = 0; g < GAZE_POSTURES; g++) for (const side of [-1, 0, 1]) looks.push(lookCode(g, side));
    const line = brainLogLine({
      // Seven digits of minutes heard: some nineteen years of hearing.
      livedMin: '9999999.9',
      // Longer than any band level the ear hands over (rounded to 0.1 dB, at most '-120.0 dBFS').
      peak: longest(['nothing arrived', '-120.0 dBFS']),
      arousal: '0.999',
      // A region's mean rate with one decimal stays below 1000 Hz (a cell fires at most once per refractory time).
      nerveHz: '999.9',
      fieldLHz: '999.9',
      memoryHz: '999.9',
      orderHz: '999.9',
      look: longest(looks),
      doing: longest(Object.values(LABEL)),
    });
    const perLine = bytes(`2026-12-10 08:28:45 [papagan] ${line}\n`);
    console.log(`\nMEASURED\nlongest brain line: ${perLine} B (budget ${((2 * LOG_MAX_BYTES * 20) / (4 * 24 * 3600)).toFixed(1)} B): ${line}`);
    expect((4 * 24 * 3600 * perLine) / 20).toBeLessThan(2 * LOG_MAX_BYTES);
  });

  it('a log that cannot be written does not throw, and writes again once it can', () => {
    const base = tmp();
    const blocker = path.join(base, 'not-a-folder');
    fs.writeFileSync(blocker, 'a file where the folder should be');
    const log = new LogFile(blocker);
    expect(() => log.write('lost')).not.toThrow();
    fs.rmSync(blocker);
    log.write('kept');
    expect(fs.readFileSync(log.file, 'utf8')).toMatch(/ kept\n$/);
  });
});
