/**
 * Made-up people and a made-up room, drawn as a camera would see them, for the tests of the
 * bird's seeing. No photograph of anybody is used: every face is drawn from a handful of numbers
 * (shape, skin, hair, eyes, brows, nose, mouth, glasses, beard). A pose moves, turns, tilts and
 * scales the head, closes the eyes and changes the light. A scene is sampled at the middle of
 * every square the eye averages (2 x 2 points per square, as a camera's blur), with a little
 * deterministic sensor noise.
 *
 * Coordinates: x, y in 0..1 of the picture's width and height, y down; the picture is 4:3.
 */
export type Rgb = [number, number, number];
export type Scene = (x: number, y: number) => Rgb;

export interface Person {
  /** Width of the face at scale 1, as a share of the picture's width. */
  faceW: number;
  /** Height over width of the face. */
  aspect: number;
  skin: Rgb;
  hair: Rgb;
  /** How far the hair comes down the forehead (0 bald .. 0.5 low fringe), and down the sides (0 .. 1). */
  hairTop: number;
  hairSide: number;
  /** Distance between the eyes, share of face width; eye size, share of face width. */
  eyeGap: number;
  eyeR: number;
  iris: Rgb;
  /** Darkness and thickness of the brows (0 .. 1). */
  brow: number;
  /** Length of the nose (share of face height) and width of the mouth (share of face width). */
  nose: number;
  mouthW: number;
  lip: Rgb;
  glasses: boolean;
  beard: Rgb | null;
}

export interface Pose {
  /** Middle of the head in the picture, 0..1. */
  cx: number;
  cy: number;
  /** Size (nearer is larger). */
  scale: number;
  /** Turn to the side and tilt, radians. */
  yaw: number;
  roll: number;
  /** 0 open .. 1 closed. */
  blink: number;
  /** Brightness of the light on the face, and from which side it comes (-1 left .. 1 right). */
  light: number;
  lightSide: number;
}

const ASPECT = 4 / 3;
const clamp = (v: number): number => (v < 0 ? 0 : v > 1 ? 1 : v);
const mix = (a: Rgb, b: Rgb, t: number): Rgb => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
const scaleRgb = (c: Rgb, k: number): Rgb => [c[0] * k, c[1] * k, c[2] * k];

/** Some people, as different from each other as people at one desk might be. */
export const PEOPLE: Record<'a' | 'b' | 'c' | 'd', Person> = {
  a: { faceW: 0.2, aspect: 1.3, skin: [0.72, 0.52, 0.42], hair: [0.12, 0.08, 0.06], hairTop: 0.3, hairSide: 0.45, eyeGap: 0.42, eyeR: 0.07, iris: [0.18, 0.12, 0.08], brow: 0.8, nose: 0.28, mouthW: 0.36, lip: [0.6, 0.32, 0.3], glasses: false, beard: null },
  b: { faceW: 0.18, aspect: 1.4, skin: [0.85, 0.68, 0.58], hair: [0.75, 0.6, 0.35], hairTop: 0.15, hairSide: 0.9, eyeGap: 0.36, eyeR: 0.06, iris: [0.25, 0.4, 0.55], brow: 0.35, nose: 0.22, mouthW: 0.3, lip: [0.75, 0.42, 0.42], glasses: true, beard: null },
  c: { faceW: 0.22, aspect: 1.25, skin: [0.45, 0.3, 0.22], hair: [0.05, 0.04, 0.04], hairTop: 0.05, hairSide: 0.1, eyeGap: 0.46, eyeR: 0.075, iris: [0.1, 0.07, 0.05], brow: 0.6, nose: 0.3, mouthW: 0.42, lip: [0.4, 0.22, 0.2], glasses: false, beard: [0.08, 0.06, 0.05] },
  d: { faceW: 0.19, aspect: 1.35, skin: [0.78, 0.6, 0.5], hair: [0.35, 0.22, 0.12], hairTop: 0.4, hairSide: 0.6, eyeGap: 0.4, eyeR: 0.065, iris: [0.3, 0.25, 0.15], brow: 0.55, nose: 0.25, mouthW: 0.33, lip: [0.65, 0.35, 0.33], glasses: false, beard: [0.3, 0.2, 0.12] },
};

/** A room behind a desk: wall with a window's light, a shelf, a poster, the desk's edge. `shift`: the camera nudged a little. */
export function room(shift = 0, light = 1): Scene {
  return (x0, y) => {
    const x = x0 + shift;
    let c: Rgb = mix([0.55, 0.53, 0.5], [0.4, 0.4, 0.42], clamp(x)); // the wall, lighter toward the window
    if (x > 0.68 && x < 0.9 && y > 0.12 && y < 0.38) c = [0.62, 0.66, 0.72]; // window
    if (x > 0.06 && x < 0.3 && y > 0.22 && y < 0.25) c = [0.32, 0.22, 0.14]; // shelf
    if (x > 0.08 && x < 0.13 && y > 0.12 && y < 0.22) c = [0.6, 0.15, 0.12]; // a red box on it
    if (x > 0.17 && x < 0.27 && y > 0.14 && y < 0.22) c = [0.2, 0.3, 0.45]; // books
    if (x > 0.4 && x < 0.56 && y > 0.08 && y < 0.3) c = mix([0.8, 0.75, 0.55], [0.3, 0.5, 0.35], clamp((y - 0.08) / 0.22)); // poster
    if (y > 0.82) c = [0.42, 0.3, 0.2]; // desk
    if (y > 0.82 && y < 0.84) c = [0.25, 0.17, 0.11]; // its edge
    return scaleRgb(c, light);
  };
}

/** Another room, for the tests of what is learned of the room (slice 5): a green wall, a door with its handle on the left, a clock, a lamp, a potted plant, a grey desk; no window, shelf or poster. */
export function roomB(): Scene {
  return (x, y) => {
    let c: Rgb = [0.38 + 0.1 * y, 0.46 + 0.05 * y, 0.36];
    if (x > 0.04 && x < 0.22 && y > 0.05 && y < 0.82) c = [0.5, 0.36, 0.24]; // door
    if (x > 0.18 && x < 0.2 && y > 0.42 && y < 0.46) c = [0.8, 0.75, 0.4]; // its handle
    if (x > 0.62 && x < 0.66 && y > 0.12 && y < 0.18) c = [0.92, 0.92, 0.88]; // clock
    if (Math.hypot((x - 0.82) * 1.33, y - 0.55) < 0.09) c = [0.18, 0.42, 0.16]; // plant
    if (x > 0.79 && x < 0.85 && y > 0.62 && y < 0.82) c = [0.55, 0.3, 0.18]; // its pot
    if (x > 0.34 && x < 0.38 && y > 0.1 && y < 0.3) c = [0.95, 0.9, 0.7]; // lamp
    if (y > 0.82) c = [0.6, 0.6, 0.62]; // a grey desk
    return c;
  };
}

/** The room with `person` in front of it in `pose`. */
export function withPerson(person: Person, pose: Pose, behind: Scene): Scene {
  const w = person.faceW * pose.scale; // face width, share of the picture's width
  const cosR = Math.cos(pose.roll);
  const sinR = Math.sin(pose.roll);
  const turn = Math.sin(pose.yaw);
  const narrow = 0.75 + 0.25 * Math.cos(pose.yaw);
  return (x, y) => {
    // Face coordinates: u across (-1 .. 1 over the width), v down (-1 .. 1 over the height); isotropic in the picture.
    const dx = ((x - pose.cx) * ASPECT) / (w * ASPECT);
    const dy = (y - pose.cy) / (w * ASPECT * person.aspect);
    const u0 = (dx * cosR + dy * sinR * person.aspect) * 2;
    const v = (-dx * sinR / person.aspect + dy * cosR) * 2;
    const u = u0 / narrow;
    const r = Math.hypot(u, v);
    // Shoulders and body below the head.
    if (v > 1.05 && Math.abs(u0) < 2.6 - 0.6 * Math.max(0, 2 - v)) {
      return shade(mix([0.2, 0.25, 0.35], person.skin, 0.1), pose, u0, 0.85);
    }
    // Hair around and above the head.
    const inHead = r < 1;
    const hairR = Math.hypot(u, (v + 0.08) / 1.02);
    if (!inHead) {
      if (hairR < 1.12 && (v < 0.15 + person.hairSide * 0.8 || v < -0.2)) return shade(person.hair, pose, u, 0.9);
      if (person.beard && v > 0.3 && Math.hypot(u, v) < 1.06) return shade(person.beard, pose, u, 0.9);
      // Neck.
      if (v > 0.9 && v < 1.1 && Math.abs(u0) < 0.45) return shade(scaleRgb(person.skin, 0.85), pose, u0, 1);
      return behind(x, y);
    }
    if (v < -1 + person.hairTop * 1.4) return shade(person.hair, pose, u, 0.9);
    if (Math.abs(u) > 0.92 - person.hairSide * 0.15 && v < 0.1 + person.hairSide * 0.5) return shade(person.hair, pose, u, 0.9);
    const ft = turn * 0.45; // the features slide toward the side the head turns to
    let c: Rgb = person.skin;
    // Beard on the lower face.
    if (person.beard && v > 0.35 && Math.abs(u - ft) > person.mouthW * 0.9 - 0.15 * (v - 0.35)) c = person.beard;
    if (person.beard && v > 0.62) c = person.beard;
    // Eyes, brows, glasses.
    const eyeY = -0.12;
    for (const side of [-1, 1]) {
      const ex = side * person.eyeGap + ft;
      const ey = (v - eyeY) / Math.max(0.05, 1 - pose.blink);
      const de = Math.hypot((u - ex) / (person.eyeR * 2.6), ey / (person.eyeR * 1.4 * 2));
      if (de < 1) c = pose.blink > 0.7 ? scaleRgb(person.skin, 0.7) : Math.hypot((u - ex) / (person.eyeR * 1.1), ey / (person.eyeR * 1.1 * 2)) < 1 ? person.iris : [0.88, 0.86, 0.82];
      if (Math.abs(u - ex) < person.eyeR * 2.8 && v > eyeY - 0.2 && v < eyeY - 0.2 + 0.03 + 0.05 * person.brow) c = mix(c, person.hair, 0.4 + 0.6 * person.brow);
      if (person.glasses) {
        const dg = Math.hypot((u - ex) / (person.eyeR * 4), (v - eyeY) / (person.eyeR * 3.2 * 2));
        if (dg > 0.85 && dg < 1) c = [0.1, 0.1, 0.12];
        if (side === 1 && Math.abs(u - ft) < person.eyeGap - person.eyeR * 4 && Math.abs(v - eyeY) < 0.02) c = [0.1, 0.1, 0.12];
      }
    }
    // Nose: a shaded ridge with a darker end.
    if (Math.abs(u - ft * 1.2) < 0.08 && v > eyeY + 0.05 && v < eyeY + 0.05 + person.nose * 2) c = scaleRgb(c, u - ft * 1.2 > 0 ? 0.85 : 0.95);
    if (Math.abs(u - ft * 1.2) < 0.14 && Math.abs(v - (eyeY + 0.05 + person.nose * 2)) < 0.04) c = scaleRgb(person.skin, 0.65);
    // Mouth.
    const my = 0.5;
    if (Math.hypot((u - ft) / person.mouthW, (v - my) / 0.07) < 1) c = person.lip;
    return shade(c, pose, u, 0.75 + 0.25 * Math.sqrt(Math.max(0, 1 - r * r)));
  };
}

function shade(c: Rgb, pose: Pose, u: number, form: number): Rgb {
  const k = pose.light * form * (1 + 0.3 * pose.lightSide * Math.max(-1, Math.min(1, u)));
  return [clamp(c[0] * k), clamp(c[1] * k), clamp(c[2] * k)];
}

/** A small number from a place and a frame, -0.5 .. 0.5 (the same every run). */
function grain(x: number, y: number, frame: number): number {
  let h = Math.imul(Math.floor(x * 4099) ^ Math.imul(Math.floor(y * 3001), 0x9e3779b1), 0x85ebca6b) ^ Math.imul(frame + 1, 0xc2b2ae35);
  h = Math.imul(h ^ (h >>> 13), 0x27d4eb2d);
  h ^= h >>> 16;
  return (h >>> 0) / 4294967296 - 0.5;
}

/**
 * The mean of `scene` over a `cols` x `rows` grid laid over the part of the picture from (x0, y0)
 * spanning (w, h), row by row: light levels (luminance, linear) or colours (three per square).
 * Sensor noise of `noise` (share of full scale) per sample.
 */
export function sample(scene: Scene, x0: number, y0: number, w: number, h: number, cols: number, rows: number, frame: number, noise: number, colour: boolean): number[] {
  const out: number[] = [];
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      const acc = [0, 0, 0];
      for (const [ox, oy] of [[0.25, 0.25], [0.75, 0.25], [0.25, 0.75], [0.75, 0.75]] as const) {
        const x = x0 + (w * (c + ox)) / cols;
        const y = y0 + (h * (r + oy)) / rows;
        const p = scene(x, y);
        const n = noise * grain(x, y, frame);
        for (let k = 0; k < 3; k++) acc[k] = (acc[k] as number) + clamp((p[k] as number) + n) / 4;
      }
      if (colour) out.push(...acc.map((v) => Math.round(1000 * v) / 1000));
      else out.push(Math.round(1000 * clamp(0.2126 * (acc[0] as number) + 0.7152 * (acc[1] as number) + 0.0722 * (acc[2] as number))) / 1000);
    }
  }
  return out;
}
