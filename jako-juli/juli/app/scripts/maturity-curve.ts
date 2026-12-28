/**
 * When is a bird mature? The curve of one made-up bird (not Juli), from the program's own function.
 *   node scripts/run-ts.mjs scripts/maturity-curve.ts [seed] [file.svg]
 * Prints maturity against age. With a file name it also draws the curve next to Jako's, both laid
 * on their midpoints. Jako's shape is the reference formula in his published test
 * (jako/tests/Measure-Maturation.ps1): 3x² - 2x³ over one year around the midpoint.
 * Reads no save file and changes no bird.
 */
import { writeFileSync } from 'node:fs';
import { createReproState, maturity } from '../src/core/bio/repro';

const YEAR = 365.25;
const seed = Number(process.argv[2] ?? 2026);
const file = process.argv[3];
const state = createReproState(seed);
const mid = state.pubertyDays / YEAR;
const juli = (fromMid: number): number => maturity(state, (mid + fromMid) * YEAR);
const jako = (fromMid: number): number => {
  const x = Math.min(1, Math.max(0, fromMid + 0.5));
  return 3 * x * x - 2 * x * x * x;
};
/** Years from the midpoint at which the curve reaches a share. */
const reach = (f: (t: number) => number, share: number): number => {
  let a = -5;
  let b = 5;
  for (let i = 0; i < 80; i++) {
    const m = (a + b) / 2;
    if (f(m) < share) a = m;
    else b = m;
  }
  return (a + b) / 2;
};

console.log(`made-up bird, seed ${seed}: midpoint ${mid.toFixed(3)} years`);
console.log('years from midpoint | age | this program | Jako');
for (let i = -4; i <= 4; i++) {
  const t = i / 4;
  console.log(`${t.toFixed(2).padStart(6)} | ${(mid + t).toFixed(2)} | ${juli(t).toFixed(4)} | ${jako(t).toFixed(4)}`);
}
for (const [name, f] of [['this program', juli], ['Jako', jako]] as const) console.log(`${name}: from 10 % to 90 % in ${((reach(f, 0.9) - reach(f, 0.1)) * 12).toFixed(1)} months`);
console.log(`this program at one year of age: ${juli(1 - mid).toExponential(1)}`);

if (file) {
  const X = (t: number): number => 520 + t * 420;
  const Y = (m: number): number => 245 - m * 176;
  const path = (f: (t: number) => number): string => {
    let d = '';
    for (let i = -50; i <= 50; i++) d += `${i === -50 ? 'M' : ' L'}${X(i / 50).toFixed(1)} ${Y(f(i / 50)).toFixed(1)}`;
    return d;
  };
  const row = (m: number): string => `<path d="M100 ${Y(m)}H940" stroke="#2a4655"/><text x="84" y="${Y(m) + 6}" text-anchor="end">${m}</text>`;
  const col = (t: number): string => `<text x="${X(t)}" y="276" text-anchor="middle">${t > 0 ? '+' : t < 0 ? '−' : ''}${Math.abs(t)}</text>`;
  writeFileSync(
    file,
    `<svg xmlns="http://www.w3.org/2000/svg" width="1000" height="336" viewBox="0 0 1000 336" role="img" aria-labelledby="title description">
  <title id="title">Maturation: Juli's program and Jako's</title>
  <desc id="description">Two made-up birds laid on their midpoints. Jako's program goes from 0 to 1 within one year. Juli's rises more slowly and never quite reaches either end.</desc>
  <rect width="1000" height="336" rx="18" fill="#102632"/>
  <g font-family="Segoe UI,Arial,sans-serif" fill="#c6dce1" font-size="18">
    <path d="M100 34H132" stroke="JULI_C" stroke-width="3" stroke-linecap="round"/><text x="142" y="40" fill="#fff">Juli</text>
    <path d="M204 34H236" stroke="JAKO_C" stroke-width="3" stroke-linecap="round" stroke-dasharray="7 6"/><text x="246" y="40" fill="#fff">Jako</text>
    ${[0, 0.5, 1].map(row).join('\n    ')}
    <path d="M520 69V245" stroke="#2a4655"/>
    <path d="${path(jako)}" fill="none" stroke="JAKO_C" stroke-width="3" stroke-dasharray="7 6" stroke-linejoin="round"/>
    <path d="${path(juli)}" fill="none" stroke="JULI_C" stroke-width="3" stroke-linejoin="round" stroke-linecap="round"/>
    <circle cx="520" cy="157" r="6" fill="#fff" stroke="#102632" stroke-width="2"/>
    ${[-1, -0.5, 0, 0.5, 1].map(col).join('\n    ')}
    <text x="520" y="312" text-anchor="middle" font-size="16">years from the midpoint  ·  Jahre ab der Mitte  ·  orta noktadan yıl</text>
  </g>
</svg>
`.replaceAll('JULI_C', '#e0685f').replaceAll('JAKO_C', '#2fae9b'),
  );
}
