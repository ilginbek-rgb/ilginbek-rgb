/**
 * Feathers for the open wing of the model bird. They hang on the same wing bones the stand-in
 * bird uses, so the wing opens, folds and beats exactly as the pose says; only what is drawn on
 * the bones changes.
 *
 * A wing is built the way a wing is: ten primaries on the hand and ten secondaries on the
 * forearm, tertials on the upper arm, each flight feather with its greater and median covert
 * lying over its quill, rows of small coverts over a rounded arm (the thick leading edge),
 * three thumb feathers at the wrist, shoulder feathers that start on the back, and paler
 * coverts lining the underside. Every feather is arched across its width and droops towards
 * its tip, lies a little lower than its inner neighbour and is darker where that neighbour
 * covers it; that, and not the picture on it, is what gives the wing its depth under the light.
 *
 * The atlas has four feather pictures side by side (quill at the top): dark primary, secondary,
 * covert with a pale edge, pale covert.
 */
import { BackSide, BufferGeometry, Euler, Float32BufferAttribute, FrontSide, Group, Matrix4, Mesh, Quaternion, Vector3 } from 'three';
import type { MeshStandardMaterial, Object3D } from 'three';
import { DIM } from './skeleton';
import type { WingBones } from './skeleton';

const ATLAS_COLUMNS = 4;
const COLUMN = { primary: 0, secondary: 1, covert: 2, pale: 3 } as const;

export const WING_PRIMARIES = 10;
export const WING_SECONDARIES = 10;
export const WING_TERTIALS = 4;

/** How much each flight feather is turned about its shaft at rest: its outer edge lies higher, over the next feather. */
export const FEATHER_SLAT = 0.1;

function smooth(a: number, b: number, x: number): number {
  const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
  return t * t * (3 - 2 * t);
}

/** One feather: quill at the origin, tip at +z, upper side +y, outer (leading) vane at +x. */
export interface Vane {
  length: number;
  /** Half width of the outer (+x) and of the inner (-x) vane. */
  lead: number;
  trail: number;
  /** Which picture of the atlas. */
  column: number;
  /** Height of the arch across the feather, as a share of its half width. */
  arch?: number;
  /** How far the tip hangs below the quill, as a share of the length. */
  droop?: number;
  /** How pointed the tip is: 1 = rounded, larger = a longer taper (primaries). */
  point?: number;
  /** Darkening of the part the coverts lie on (near the quill), of the inner edge the neighbour covers, and of the tip. */
  rootShade?: number;
  edgeShade?: number;
  tipShade?: number;
  /** Overall tone. */
  tone?: number;
}

/** Collects feathers into one mesh (positions, pictures, shading), each placed by its own matrix. */
export class FeatherSheet {
  private readonly pos: number[] = [];
  private readonly uv: number[] = [];
  private readonly colour: number[] = [];
  private readonly index: number[] = [];
  private readonly v = new Vector3();

  get empty(): boolean {
    return this.index.length === 0;
  }

  vane(f: Vane, at: Matrix4): void {
    const rows = 10;
    const across = [-1, -0.5, 0, 0.5, 1];
    const arch = f.arch ?? 0.16;
    const droop = f.droop ?? 0.05;
    const point = f.point ?? 1;
    const tone = f.tone ?? 1;
    const base = this.pos.length / 3;
    for (let i = 0; i <= rows; i++) {
      const t = i / rows;
      // Narrow at the quill, full over most of the vane, then the tip.
      const root = Math.min(1, 0.32 + t / 0.2);
      const start = 1 - 0.22 * point;
      const tip = t > start ? Math.sqrt(Math.max(0, 1 - ((t - start) / (1 - start)) ** 2)) : 1;
      const w = root * Math.max(0.05, tip);
      for (const j of across) {
        const half = j < 0 ? f.trail : f.lead;
        const x = j * half * w;
        const y = arch * Math.max(f.lead, f.trail) * w * (1 - j * j) - droop * f.length * t * t;
        this.v.set(x, y, t * f.length).applyMatrix4(at);
        this.pos.push(this.v.x, this.v.y, this.v.z);
        this.uv.push((f.column + 0.5 + j * 0.42) / ATLAS_COLUMNS, 0.03 + 0.94 * t);
        let shade = tone;
        shade *= 1 - (f.rootShade ?? 0) * (1 - smooth(0.12, 0.5, t));
        shade *= 1 - (f.edgeShade ?? 0) * smooth(0.15, 1, -j);
        shade *= 1 - (f.tipShade ?? 0) * smooth(0.5, 1, t);
        // The shaft catches a little light.
        if (j === 0) shade *= 1.07;
        this.colour.push(shade, shade, shade * 1.01);
      }
    }
    const n = across.length;
    for (let i = 0; i < rows; i++) {
      for (let j = 0; j < n - 1; j++) {
        const a = base + i * n + j;
        this.index.push(a, a + n, a + 1, a + 1, a + n, a + n + 1);
      }
    }
  }

  /**
   * A rounded body along +z from `z0` to `z1`: an ellipse `chord(k)` wide (along x) and
   * `thick(k)` high, its middle `back(k)` behind the bone. Closed at both ends.
   */
  limb(z0: number, z1: number, chord: (k: number) => number, thick: (k: number) => number, back: (k: number) => number, tone: number): void {
    const rings = 9;
    const around = 12;
    const base = this.pos.length / 3;
    for (let i = 0; i <= rings; i++) {
      const k = i / rings;
      // Rounded ends.
      const cap = Math.sqrt(Math.max(0, 1 - (2 * k - 1) ** 6));
      const a = chord(k) * Math.max(0.12, cap);
      const b = thick(k) * Math.max(0.12, cap);
      for (let j = 0; j <= around; j++) {
        const phi = (j / around) * Math.PI * 2;
        const x = Math.cos(phi) * a - back(k);
        const y = Math.sin(phi) * b;
        this.pos.push(x, y, z0 + (z1 - z0) * k);
        // Small feathers of the covert picture, wrapped round the limb.
        this.uv.push((COLUMN.covert + 0.2 + 0.6 * (0.5 + 0.5 * Math.cos(phi))) / ATLAS_COLUMNS, 0.25 + 0.5 * k);
        // Darker underneath and behind, where the wing shades itself.
        const shade = tone * (0.82 + 0.18 * (0.5 + 0.5 * Math.sin(phi)));
        this.colour.push(shade, shade, shade * 1.01);
      }
    }
    for (let i = 0; i < rings; i++) {
      for (let j = 0; j < around; j++) {
        const a = base + i * (around + 1) + j;
        const b = a + around + 1;
        this.index.push(a, a + 1, b, a + 1, b + 1, b);
      }
    }
  }

  build(): BufferGeometry {
    const g = new BufferGeometry();
    g.setAttribute('position', new Float32BufferAttribute(this.pos, 3));
    g.setAttribute('uv', new Float32BufferAttribute(this.uv, 2));
    g.setAttribute('color', new Float32BufferAttribute(this.colour, 3));
    g.setIndex(this.index);
    g.computeVertexNormals();
    return g;
  }
}

/** One feather as its own mesh (kept for the pictures of single feathers and for tests). */
export function quillFeather(length: number, width: number, column: number, arch = 0.12): BufferGeometry {
  const sheet = new FeatherSheet();
  sheet.vane({ length, lead: width / 2, trail: width / 2, column, arch, droop: 0 }, new Matrix4());
  return sheet.build();
}

const euler = new Euler();
const quat = new Quaternion();
const ONE = new Vector3(1, 1, 1);

/** Places a feather: quill at (x, y, z), turned by `yaw` about the upright, its tip tipped down by `dip`, rolled by `roll` about its shaft. */
function place(x: number, y: number, z: number, yaw: number, dip = 0, roll = 0): Matrix4 {
  quat.setFromEuler(euler.set(dip, yaw, roll, 'YXZ'));
  return new Matrix4().compose(new Vector3(x, y, z), quat, ONE);
}

/** A number that differs from feather to feather but is always the same for the same feather. */
function jitter(i: number, salt: number): number {
  const s = Math.sin(i * 12.9898 + salt * 78.233) * 43758.5453;
  return (s - Math.floor(s)) * 2 - 1;
}

export interface WingDress {
  /** One group to a flight feather; the pose turns them (fan, twist about the shaft, lift of the tip). */
  primaries: Group[];
  secondaries: Group[];
  tertials: Group[];
  /** Shoulder feathers: they start on the back and follow the wing halfway. */
  scapular: Group;
  geometries: BufferGeometry[];
  materials: MeshStandardMaterial[];
}

/** Length of a primary: the wing of a grey parrot is rounded, its longest primaries a little outside the middle of the hand. */
function primaryLength(t: number): number {
  return 0.27 + 0.105 * Math.sin(Math.PI * Math.min(1, t * 1.25) * 0.8);
}

export function dressWing(wing: WingBones, feathers: MeshStandardMaterial): WingDress {
  const geometries: BufferGeometry[] = [];
  // Upper sides are drawn from above only and undersides from below only, each with its own
  // tone: the underside of a wing is paler and duller than its top.
  const upper = feathers.clone();
  upper.side = FrontSide;
  upper.vertexColors = true;
  const under = feathers.clone();
  under.side = BackSide;
  under.vertexColors = true;
  under.roughness = 0.82;
  under.color.setRGB(1.04, 1.05, 1.08);
  const materials = [upper, under];

  const hang = (parent: Object3D, top: FeatherSheet, bottom: FeatherSheet): void => {
    for (const [sheet, material] of [[top, upper], [bottom, under]] as const) {
      if (sheet.empty) continue;
      const g = sheet.build();
      geometries.push(g);
      parent.add(new Mesh(g, material));
    }
  };

  /**
   * A flight feather in its group: the feather itself (seen from above and from below), its
   * greater and median covert over the quill, and a pale covert under it.
   */
  const flightFeather = (parent: Object3D, x: number, y: number, z: number, f: Vane, i: number, covert: number): Group => {
    const group = new Group();
    group.position.set(x, y, z);
    parent.add(group);
    const top = new FeatherSheet();
    const bottom = new FeatherSheet();
    const flat = new Matrix4();
    top.vane(f, flat);
    // From below a flight feather is a little paler than from above, and silkier.
    bottom.vane({ ...f, rootShade: 0.12, edgeShade: 0.2, tipShade: (f.tipShade ?? 0) * 0.5, tone: (f.tone ?? 1) * 1.22 }, flat);
    const w = Math.max(f.lead, f.trail);
    // The coverts do not end in one line: each is a little longer or shorter and lies a little askew.
    top.vane(
      { length: f.length * (0.47 + 0.05 * jitter(i, 1)), lead: w * 0.86, trail: w * 0.98, column: covert, arch: 0.2, droop: 0.04, rootShade: 0.2, edgeShade: 0.3, tone: 1.02 },
      place(0.002 * jitter(i, 2), 0.0045, -0.004, 0.05 * jitter(i, 3), 0.02, 0.05),
    );
    top.vane(
      { length: f.length * (0.27 + 0.04 * jitter(i, 4)), lead: w * 0.84, trail: w * 0.94, column: COLUMN.covert, arch: 0.22, droop: 0.04, rootShade: 0.15, edgeShade: 0.28, tone: 1.06 },
      place(0.002 * jitter(i, 5), 0.0085, -0.006, 0.07 * jitter(i, 6), 0.03, 0.05),
    );
    // Under coverts: paler than the flight feathers but no white sheet; they end in a ragged line.
    bottom.vane(
      { length: f.length * (0.36 + 0.07 * jitter(i, 7)), lead: w * 0.9, trail: w * 0.95, column: COLUMN.pale, arch: 0.22, droop: 0.05, rootShade: 0.1, edgeShade: 0.34, tone: 0.8 + 0.04 * jitter(i, 9) },
      place(0, -0.004, -0.004, 0.06 * jitter(i, 8), 0, 0),
    );
    bottom.vane(
      { length: f.length * (0.2 + 0.04 * jitter(i, 10)), lead: w * 0.86, trail: w * 0.9, column: COLUMN.pale, arch: 0.24, droop: 0.04, edgeShade: 0.3, tone: 0.86 + 0.04 * jitter(i, 11) },
      place(0, -0.0075, -0.006, 0.08 * jitter(i, 12), 0, 0),
    );
    hang(group, top, bottom);
    return group;
  };

  // Primaries: narrow outer vane, wide inner vane, dark towards the tip; the outer ones lie lower.
  const primaries: Group[] = [];
  for (let i = 0; i < WING_PRIMARIES; i++) {
    const t = i / (WING_PRIMARIES - 1);
    primaries.push(
      flightFeather(
        wing.wrist,
        0,
        -0.012 - 0.0013 * i,
        0.006 + t * (DIM.hand - 0.012),
        { length: primaryLength(t), lead: 0.023 - 0.007 * t, trail: 0.05 - 0.012 * t, column: COLUMN.primary, arch: 0.22, droop: 0.085, point: 1.6 + 0.8 * t, rootShade: 0.25, edgeShade: 0.4, tipShade: 0.22 },
        i,
        COLUMN.secondary,
      ),
    );
  }
  // Secondaries: broad, rounded, the trailing edge of the arm.
  const secondaries: Group[] = [];
  for (let i = 0; i < WING_SECONDARIES; i++) {
    const t = i / (WING_SECONDARIES - 1);
    secondaries.push(
      flightFeather(
        wing.elbow,
        0,
        -0.004 - 0.0012 * i,
        0.008 + t * (DIM.forearm - 0.014),
        { length: 0.21 + 0.05 * t, lead: 0.036, trail: 0.047, column: COLUMN.secondary, arch: 0.2, droop: 0.12, rootShade: 0.25, edgeShade: 0.38, tipShade: 0.08 },
        i + 20,
        COLUMN.covert,
      ),
    );
  }
  // Tertials on the upper arm close the wing towards the body.
  const tertials: Group[] = [];
  for (let i = 0; i < WING_TERTIALS; i++) {
    const t = i / (WING_TERTIALS - 1);
    tertials.push(
      flightFeather(
        wing.shoulder,
        0,
        -0.003 - 0.0014 * i,
        0.012 + t * (DIM.humerus - 0.02),
        { length: 0.165 + 0.02 * i, lead: 0.042, trail: 0.05, column: COLUMN.secondary, arch: 0.22, droop: 0.13, rootShade: 0.25, edgeShade: 0.36, tone: 1.03 },
        i + 40,
        COLUMN.covert,
      ),
    );
  }

  /**
   * The arm under its small coverts: a rounded body (thick in front, at the shoulder; thin at
   * the hand) with rows of small feathers over it and a pale lining under it.
   */
  const arm = (bone: Object3D, length: number, chord: [number, number], thick: [number, number], salt: number): void => {
    const top = new FeatherSheet();
    const bottom = new FeatherSheet();
    const a = (k: number): number => chord[0] + (chord[1] - chord[0]) * k;
    const b = (k: number): number => thick[0] + (thick[1] - thick[0]) * k;
    const back = (k: number): number => 0.35 * a(k);
    top.limb(-0.022, length + 0.022, a, b, back, 0.98);
    // Three rows from the leading edge back, each overlapping the next; a row is offset by half a feather against the one before.
    const rows = [
      { at: 0.45, len: 0.05, dip: 0.1 },
      { at: -0.15, len: 0.064, dip: 0.24 },
      { at: -0.8, len: 0.08, dip: 0.3 },
    ];
    rows.forEach((row, r) => {
      const step = 0.021;
      const count = Math.max(2, Math.round((length + 0.03) / step));
      for (let i = 0; i < count; i++) {
        const z = -0.012 + (i + (r % 2) * 0.5) * step;
        const k = Math.min(1, Math.max(0, z / length));
        const x = row.at * a(k) - back(k);
        const u = Math.min(0.98, Math.abs(x + back(k)) / a(k));
        const y = b(k) * Math.sqrt(1 - u * u) + 0.0025 + 0.0012 * (2 - r);
        const size = 0.75 + 0.25 * (b(k) / thick[0]);
        top.vane(
          { length: row.len * size * (1 + 0.1 * jitter(i + r * 31, salt)), lead: 0.017 * size, trail: 0.017 * size, column: COLUMN.covert, arch: 0.3, droop: 0.1, rootShade: 0.12, edgeShade: 0.2, tone: 1.04 + 0.03 * (2 - r) },
          place(x, y, z, -Math.PI / 2 + 0.28 + 0.08 * jitter(i + r * 17, salt + 1), row.dip, 0.04),
        );
      }
    });
    // Lining of the underside: two rows of pale coverts under the arm, pointing back.
    [
      { at: 0.5, len: 0.05 },
      { at: -0.1, len: 0.065 },
      { at: -0.75, len: 0.085 },
    ].forEach((row, r) => {
      const step = 0.026;
      const count = Math.max(2, Math.round((length + 0.03) / step));
      for (let i = 0; i < count; i++) {
        const z = -0.01 + (i + (r % 2) * 0.5) * step;
        const k = Math.min(1, Math.max(0, z / length));
        const x = row.at * a(k) - back(k);
        bottom.vane(
          { length: row.len * (1 + 0.1 * jitter(i + r * 13, salt + 2)), lead: 0.02, trail: 0.02, column: COLUMN.pale, arch: 0.26, droop: 0.03, rootShade: 0.1, edgeShade: 0.3, tone: 0.84 + 0.05 * jitter(i + r * 3, salt + 4) },
          place(x, -b(k) - 0.003 - 0.001 * (2 - r), z, -Math.PI / 2 + 0.25 + 0.08 * jitter(i + r * 7, salt + 3), -0.05, 0),
        );
      }
    });
    hang(bone, top, bottom);
  };
  arm(wing.shoulder, DIM.humerus, [0.05, 0.046], [0.027, 0.022], 1);
  arm(wing.elbow, DIM.forearm, [0.046, 0.034], [0.022, 0.014], 2);
  arm(wing.wrist, DIM.hand * 0.92, [0.032, 0.013], [0.013, 0.006], 3);

  // Thumb feathers (alula): three short stiff feathers at the wrist, along the leading edge of the hand.
  const thumb = new FeatherSheet();
  for (let i = 0; i < 3; i++) {
    thumb.vane(
      { length: 0.062 + 0.016 * i, lead: 0.008, trail: 0.014, column: COLUMN.primary, arch: 0.2, droop: 0.03, point: 1.8, edgeShade: 0.25, tone: 1.05 },
      place(0.014 - 0.004 * i, 0.006 - 0.0015 * i, 0.004, -0.28 - 0.12 * i, 0.02, 0.1),
    );
  }
  hang(wing.wrist, thumb, new FeatherSheet());

  // Shoulder feathers: rooted on the back beside the wing, lying back over where it joins the body.
  const scapular = new Group();
  (wing.shoulder.parent as Object3D).add(scapular);
  const mantle = new FeatherSheet();
  for (let row = 0; row < 2; row++) {
    for (let i = 0; i < 5; i++) {
      const t = i / 4;
      mantle.vane(
        { length: (0.1 + 0.05 * row) * (1 + 0.08 * jitter(i + row * 9, 11)), lead: 0.03, trail: 0.03, column: COLUMN.covert, arch: 0.26, droop: 0.12, rootShade: 0.15, edgeShade: 0.22, tone: 1.05 },
        place(0.02 - 0.03 * row - 0.012 * t, 0.012 - 0.003 * row, -0.03 + 0.07 * t, -Math.PI / 2 - 0.3 + 0.6 * t + 0.06 * jitter(i + row * 5, 12), 0.2 + 0.1 * row, 0),
      );
    }
  }
  hang(scapular, mantle, new FeatherSheet());

  return { primaries, secondaries, tertials, scapular, geometries, materials };
}
