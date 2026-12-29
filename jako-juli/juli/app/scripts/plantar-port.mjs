// Jako's foot-pressure circuit (jako/src/PlantarAfferents.cs at 9baa22e, by Codex), rebuilt in JavaScript from the source
// to ask it two questions: how well does it grade a steady load, and what does it make of a trembling branch?
// One digit, three pads. Pulses of the digit's relay cells: sustained, rising, falling.   node scripts/plantar-port.mjs
const STEP = 0.001;
const SKIN = 1 - Math.exp(-STEP / 0.012);
const ADAPT = 1 - Math.exp(-STEP / 0.06);
const LEAK = 1 - Math.exp(-STEP / 0.01);
const RETAIN = Math.exp(-STEP / 0.012);

class Cell {
  v = 0;
  dead = 0;
  step(input) {
    if (this.dead > 0) {
      this.dead--;
      return false;
    }
    this.v += (input - this.v) * LEAK;
    if (this.v < 1) return false;
    this.v = 0;
    this.dead = 4;
    return true;
  }
}

class Synapse {
  g = 0;
  pending = 0;
  advance(pulse) {
    this.pending = (this.pending << 1) | (pulse ? 1 : 0);
    this.g = this.g * RETAIN + (this.pending >> 3);
    this.pending &= 7;
  }
}

/** Relay pulses between `from` and `to` (ms) for the pad loads `load(ms)` gives. */
function digit(load, from, to) {
  const strain = [...load(0)];
  const reference = [...load(0)];
  const sensor = Array.from({ length: 9 }, () => new Cell());
  const synapse = Array.from({ length: 9 }, () => new Synapse());
  const relay = Array.from({ length: 3 }, () => new Cell());
  const pulses = [0, 0, 0];
  for (let t = 1; t <= to; t++) {
    const now = load(t);
    for (let pad = 0; pad < 3; pad++) {
      strain[pad] += SKIN * (now[pad] - strain[pad]);
      reference[pad] += ADAPT * (strain[pad] - reference[pad]);
      const change = strain[pad] - reference[pad];
      [6 * strain[pad], 12 * Math.max(0, change), 12 * Math.max(0, -change)].forEach((input, c) => {
        synapse[pad * 3 + c].advance(sensor[pad * 3 + c].step(input));
      });
    }
    for (let c = 0; c < 3; c++) {
      if (relay[c].step(synapse[c].g + synapse[3 + c].g + synapse[6 + c].g) && t > from) pulses[c]++;
    }
  }
  return pulses;
}

console.log('steady load on all three pads: sustained pulses in 250 ms');
for (const x of [0.1, 0.16, 0.17, 0.2, 0.3, 0.5, 0.8, 1]) console.log(`  ${x.toFixed(2)}  ${digit(() => [x, x, x], 1000, 1250)[0]}`);
console.log('load of 0.5 swinging by 0.2: sustained, rising, falling pulses in 1 s');
for (const hz of [5, 10, 20, 50, 100, 200, 400]) {
  const load = (t) => Array(3).fill(0.5 + 0.2 * Math.sin((2 * Math.PI * hz * t) / 1000));
  console.log(`  ${hz} Hz  ${digit(load, 1000, 2000).join('  ')}`);
}
