import { readFileSync, readdirSync, statSync } from 'node:fs';
import path from 'node:path';
import { describe, expect, it } from 'vitest';

const CORE_DIR = path.resolve(__dirname, '../../src/core');

/** Things the pure simulation core must never use: ambient time, ambient randomness, host APIs. */
const FORBIDDEN: Array<[string, RegExp]> = [
  ['Date.now', /\bDate\s*\.\s*now\b/],
  ['new Date()', /\bnew\s+Date\s*\(\s*\)/],
  ['Math.random', /\bMath\s*\.\s*random\b/],
  ['performance.now', /\bperformance\s*\.\s*now\b/],
  ['setTimeout / setInterval / setImmediate', /\bset(?:Timeout|Interval|Immediate)\b/],
  ['require()', /\brequire\s*\(/],
  ['node: import', /['"]node:[^'"]*['"]/],
  [
    'Node / Electron module import',
    /\bfrom\s+['"](?:fs|path|os|crypto|child_process|worker_threads|http|https|net|electron)(?:\/[^'"]*)?['"]/,
  ],
  ['dynamic import of a host module', /\bimport\s*\(\s*['"](?:node:|fs|path|os|electron)/],
  ['document.', /(?<![\w.])document\s*\./],
  ['window.', /(?<![\w.])window\s*\./],
  ['process.', /(?<![\w.])process\s*\./],
  ['globalThis', /\bglobalThis\b/],
];

function listTsFiles(dir: string): string[] {
  const out: string[] = [];
  for (const name of readdirSync(dir)) {
    const full = path.join(dir, name);
    if (statSync(full).isDirectory()) out.push(...listTsFiles(full));
    else if (name.endsWith('.ts')) out.push(full);
  }
  return out;
}

/** Removes comments so that rules written in prose (e.g. "no Date.now()") do not trip the scan. */
function stripComments(source: string): string {
  return source.replace(/\/\*[\s\S]*?\*\//g, ' ').replace(/(^|[^:'"`\\])\/\/.*$/gm, '$1');
}

describe('core purity', () => {
  const files = listTsFiles(CORE_DIR);

  it('finds the core sources', () => {
    const rel = files.map((f) => path.relative(CORE_DIR, f).split(path.sep).join('/'));
    for (const expected of ['params.ts', 'rng.ts', 'food.ts', 'bio/engine.ts', 'types.ts']) expect(rel).toContain(expected);
  });

  it('uses no ambient time, randomness, timers, Node, Electron or DOM APIs', () => {
    const hits: string[] = [];
    for (const file of files) {
      const lines = stripComments(readFileSync(file, 'utf8')).split('\n');
      lines.forEach((line, i) => {
        for (const [label, pattern] of FORBIDDEN) {
          if (pattern.test(line)) hits.push(`${path.relative(CORE_DIR, file)}:${i + 1} ${label}: ${line.trim()}`);
        }
      });
    }
    expect(hits).toEqual([]);
  });

  it('the scanner itself catches violations and ignores comments', () => {
    const bad = stripComments('const t = Date.now(); // fine\nconst r = Math.random();\nimport fs from "node:fs";');
    const labels = FORBIDDEN.filter(([, p]) => bad.split('\n').some((l) => p.test(l))).map(([l]) => l);
    expect(labels).toEqual(expect.arrayContaining(['Date.now', 'Math.random', 'node: import']));
    const commented = stripComments('/** no Date.now(), no Math.random() */\n// setTimeout is banned\nconst x = 1;');
    expect(FORBIDDEN.some(([, p]) => p.test(commented))).toBe(false);
  });
});
