/**
 * Furniture of one room: the branch the bird lives on, the steel bowls mounted on its ends with
 * what is in them, the toy; plus the stand, pole and tray of the older layouts. Everything is
 * rebuilt only when the relevant part of the snapshot changes.
 */
import {
  BoxGeometry,
  BufferGeometry,
  CircleGeometry,
  Color,
  CylinderGeometry,
  DataTexture,
  Float32BufferAttribute,
  Group,
  LatheGeometry,
  Mesh,
  MeshStandardMaterial,
  PlaneGeometry,
  Quaternion,
  RepeatWrapping,
  SphereGeometry,
  SRGBColorSpace,
  TorusGeometry,
  Vector2,
  Vector3,
} from 'three';
import type { Material, Object3D, Texture } from 'three';
import type { FoodCategory, FoodItem, Prop, Snapshot, Surface } from '../../core/types';
import { barkMaps, hash2 } from '../rig/texgen';
import { P } from '../../core/params';
import { cupSurfaceDepth, foodHeapHeight } from '../../core/world/cup';
import { foodFill, waterFill } from './layout';

const CATEGORY_COLOUR: Record<FoodCategory, number> = {
  pellet: 0xc49a5a,
  seed: 0x4a4640,
  nut: 0x8a5a33,
  vegetable: 0xe07b24,
  fruit: 0xc8344a,
  legume: 0xd8c79a,
  treat: 0xe2b84a,
  toxic: 0x7a3fa0,
};


/** Brightness of the bark photograph under the furniture's light (1 = as photographed). */
const BARK_PHOTO_TONE = 0.5;
/** The same for the other photographs. */
const STEEL_PHOTO_TONE = 0.62;
const PELLET_PHOTO_TONE = 0.66;
const WATER_PHOTO_TONE = 0.78;
/** Average colour of the pellet photograph (linear), to tint it towards another food's colour. */
const PELLET_PHOTO_MEAN = new Color(0.57, 0.34, 0.15);
/** How far the photograph of pellets is tinted towards the colour of the food in the cup. */
const FOOD_TINT = 0.55;

/** Photographs of the furniture's materials (loaded by the page, see birdModel.ts). */
export interface FurniturePhotos {
  /** Bark, grain running up the picture; tiles in both directions. */
  bark: Texture;
  /** A bed of pellets seen from above. */
  pellets: Texture;
  /** Water in a steel cup seen from straight above; the cup's rim near the picture's edge. */
  water: Texture;
  /** Brushed steel for the holders. */
  steel: Texture;
  /** The light a pressed steel dish shows: around it across the picture, up its wall along it. */
  bowlSteel: Texture;
  /** Four droppings on a clear ground, two by two. */
  droppings: Texture;
}

/** A twisted cord: pale strands running at a slant, as a small repeating picture. */
function cordMap(): DataTexture {
  const n = 32;
  const data = new Uint8Array(n * n * 4);
  for (let y = 0; y < n; y++) {
    for (let x = 0; x < n; x++) {
      const strand = ((x + y * 2) % n) / n;
      const ridge = 0.5 + 0.5 * Math.cos(strand * Math.PI * 6);
      const fibre = 0.86 + 0.14 * hash2(x, y, 7);
      const v = Math.round(255 * (0.42 + 0.58 * ridge) * fibre);
      const i = (y * n + x) * 4;
      data[i] = v;
      data[i + 1] = v;
      data[i + 2] = v;
      data[i + 3] = 255;
    }
  }
  const t = new DataTexture(data, n, n);
  t.wrapS = RepeatWrapping;
  t.wrapT = RepeatWrapping;
  t.colorSpace = SRGBColorSpace;
  t.needsUpdate = true;
  return t;
}

function hash(text: string): number {
  let h = 2166136261;
  for (let i = 0; i < text.length; i++) {
    h ^= text.charCodeAt(i);
    h = Math.imul(h, 16777619);
  }
  // Final avalanche: without it, keys that differ only in their last character land close together.
  h ^= h >>> 16;
  h = Math.imul(h, 0x85ebca6b);
  h ^= h >>> 13;
  h = Math.imul(h, 0xc2b2ae35);
  h ^= h >>> 16;
  return (h >>> 0) / 4294967296;
}

/** Smooth noise along a line, -1..1. */
function noise1(x: number, seed: number): number {
  const i = Math.floor(x);
  const f = x - i;
  const s = f * f * (3 - 2 * f);
  const a = hash2(i, seed);
  const b = hash2(i + 1, seed);
  return (a + (b - a) * s) * 2 - 1;
}

/** Colour of a food item in the cup: by category when known, with a stable per-item variation. */
export function foodColour(foodId: string, foods: readonly FoodItem[]): Color {
  const item = foods.find((f) => f.id === foodId);
  const base = new Color(item ? CATEGORY_COLOUR[item.category] : 0xb9a57c);
  const hsl = { h: 0, s: 0, l: 0 };
  base.getHSL(hsl);
  const k = hash(foodId);
  return base.setHSL((hsl.h + (k - 0.5) * 0.05 + 1) % 1, hsl.s, Math.min(0.8, Math.max(0.2, hsl.l + (k - 0.5) * 0.12)));
}

function signature(s: Snapshot, roomKey: string): string {
  const parts: string[] = [];
  for (const f of s.surfaces) {
    // What another program draws (the neighbour's branch) is not drawn again here.
    if (f.room === roomKey && !f.outside) parts.push(`${f.id}:${f.kind}:${f.x0}:${f.y0}:${f.x1}:${f.y1}:${f.radiusDip}`);
  }
  for (const p of s.props) {
    if (p.room !== roomKey) continue;
    const food = p.food ? p.food.map((f) => `${f.foodId}=${f.grams.toFixed(1)}`).join(',') : '';
    parts.push(`${p.id}:${p.kind}:${p.x}:${p.y}:${p.widthDip}:${p.heightDip}:${food}:${(p.waterMl ?? 0).toFixed(0)}:${p.contaminated ? 1 : 0}`);
  }
  return parts.join('|');
}

interface BowlShape {
  /** Outer radius at the rim. */
  R: number;
  /** Radius of the flat bottom. */
  rb: number;
  h: number;
  /** Wall thickness. */
  t: number;
}

// The bowl's shape comes from the same numbers the core reaches into it with (core: world/cup.ts).
const CUP_BOTTOM = P('world.cupBottomFrac');
const CUP_WALL = P('world.cupWallFrac');
const CUP_WALL_MIN = P('world.cupWallMinDip');
const CUP_INSET = P('world.cupContentInsetDip');

function bowlShape(p: Prop): BowlShape {
  const R = p.widthDip / 2;
  return { R, rb: CUP_BOTTOM * R, h: p.heightDip, t: Math.max(CUP_WALL_MIN, CUP_WALL * R) };
}

/** Outer radius of the bowl `depth` below its rim. */
function bowlOuterAt(b: BowlShape, depth: number): number {
  const c = Math.min(1, Math.max(0, depth / b.h));
  return b.rb + (b.R - b.rb) * Math.sqrt(1 - c * c);
}

/** Inner radius of the bowl `depth` below its rim. */
function bowlInnerAt(b: BowlShape, depth: number): number {
  const c = Math.min(1, Math.max(0, depth / (b.h - b.t)));
  const rb = b.rb - b.t * 0.5;
  return rb + (b.R - b.t - rb) * Math.sqrt(1 - c * c);
}

/**
 * Profile of a pressed steel bowl, rim at y = 0 and bottom at y = -h: up the outside, over a
 * rolled lip, down the inside.
 */
function bowlProfile(b: BowlShape): Vector2[] {
  const pts: Vector2[] = [new Vector2(0.001, -b.h)];
  const n = 14;
  for (let i = 0; i <= n; i++) {
    const a = ((i / n) * Math.PI) / 2;
    pts.push(new Vector2(b.rb + (b.R - b.rb) * Math.sin(a), -b.h * Math.cos(a)));
  }
  const lip = Math.max(1, 0.07 * b.R);
  pts.push(new Vector2(b.R + lip * 0.75, lip * 0.35), new Vector2(b.R + lip * 0.8, lip * 1.05), new Vector2(b.R + lip * 0.2, lip * 1.45), new Vector2(b.R - b.t, lip * 0.9));
  const rb = b.rb - b.t * 0.5;
  const depth = b.h - b.t;
  for (let i = n; i >= 0; i--) {
    const a = ((i / n) * Math.PI) / 2;
    pts.push(new Vector2(rb + (b.R - b.t - rb) * Math.sin(a), -depth * Math.cos(a)));
  }
  pts.push(new Vector2(0.001, -depth));
  return pts;
}

/** How far the branch runs past each end of the part the bird walks on. */
interface BranchEnds {
  left: number;
  right: number;
  /** A bowl is mounted on this end. */
  bowlLeft: boolean;
  bowlRight: boolean;
}

export class PropsView {
  readonly group = new Group();
  private sig = '';
  private foods: readonly FoodItem[] = [];
  private readonly owned: Array<BufferGeometry | Material> = [];
  /** The drawn thickness of each branch along its length (room x -> radius, DIP). */
  private readonly branchRadius = new Map<string, (x: number) => number>();
  private readonly textures: Texture[] = [];
  private readonly bark: MeshStandardMaterial;
  private readonly cutWood = new MeshStandardMaterial({ color: 0xb3966a, roughness: 0.85, envMapIntensity: 0.3 });
  private readonly pith = new MeshStandardMaterial({ color: 0x8d6c45, roughness: 0.9, envMapIntensity: 0.3 });
  private readonly steel = new MeshStandardMaterial({ color: 0xdfe2e6, metalness: 1, roughness: 0.2, envMapIntensity: 1.3 });
  /** The holder's ring and arm. */
  private readonly holder = new MeshStandardMaterial({ color: 0xb9bdc2, metalness: 1, roughness: 0.32, envMapIntensity: 0.9 });
  private readonly metal = new MeshStandardMaterial({ color: 0x8c9199, metalness: 0.9, roughness: 0.45 });
  private pellets: Texture | null = null;
  private water: Texture | null = null;
  private readonly base = new MeshStandardMaterial({ color: 0x5b6067, roughness: 0.7, envMapIntensity: 0.4 });
  private readonly trayFloor = new MeshStandardMaterial({ color: 0xd9dce0, roughness: 0.8, envMapIntensity: 0.3 });
  private readonly trayLip = new MeshStandardMaterial({ color: 0xaeb3b9, roughness: 0.6, envMapIntensity: 0.4 });
  private readonly rope: MeshStandardMaterial;
  /** The pieces of branch on the toy's cord, and the vine ring under them. */
  private readonly twig: MeshStandardMaterial;
  private readonly vine: MeshStandardMaterial;

  constructor() {
    this.group.name = 'props';
    const bark = barkMaps();
    this.textures.push(bark.map, bark.normalMap);
    this.bark = new MeshStandardMaterial({ map: bark.map, normalMap: bark.normalMap, roughness: 0.93, envMapIntensity: 0.3 });
    this.bark.normalScale.set(1.2, 1.2);
    this.twig = new MeshStandardMaterial({ map: bark.map, normalMap: bark.normalMap, roughness: 0.95, envMapIntensity: 0.2 });
    this.vine = new MeshStandardMaterial({ map: bark.map, normalMap: bark.normalMap, color: 0xcbb592, roughness: 0.9, envMapIntensity: 0.2 });
    const cord = cordMap();
    cord.repeat.set(1, 7);
    this.textures.push(cord);
    this.rope = new MeshStandardMaterial({ map: cord, color: 0xa08a63, roughness: 1, envMapIntensity: 0.15 });
  }

  /**
   * Replace the code-made materials by photographs: bark on the branch and on the toy's pieces
   * of wood, the light of a real pressed dish on the bowls, pellets and water in them.
   */
  setPhotos(photos: FurniturePhotos): void {
    const lay = (t: Texture, alongU: number, alongV: number, turned = false): Texture => {
      t.wrapS = RepeatWrapping;
      t.wrapT = RepeatWrapping;
      t.center.set(0, 0);
      t.rotation = turned ? Math.PI / 2 : 0;
      t.repeat.set(alongU, alongV);
      t.needsUpdate = true;
      this.textures.push(t);
      return t;
    };
    const wood = (m: MeshStandardMaterial, map: Texture, tone: number): void => {
      m.map = map;
      m.normalMap = null;
      m.color.setScalar(tone);
      m.needsUpdate = true;
    };
    // The branch's own coordinates run along it first (one unit per two girths), then around it;
    // the grain of the photograph runs up the picture, so it is turned to run along the branch.
    wood(this.bark, lay(photos.bark, 2, 1, true), BARK_PHOTO_TONE);
    // A short log is wrapped once, grain along its length; the vine ring like a thin branch.
    wood(this.twig, lay(photos.bark.clone(), 1, 0.35), BARK_PHOTO_TONE * 1.15);
    wood(this.vine, lay(photos.bark.clone(), 0.5, 3, true), BARK_PHOTO_TONE * 1.7);
    this.vine.color.multiply(new Color(1, 0.9, 0.72));

    this.steel.map = lay(photos.bowlSteel, 1, 1);
    this.steel.color.setScalar(STEEL_PHOTO_TONE);
    this.steel.metalness = 0.45;
    this.steel.roughness = 0.38;
    this.steel.envMapIntensity = 0.45;
    this.steel.needsUpdate = true;
    this.holder.map = lay(photos.steel, 1, 1);
    this.holder.color.setScalar(STEEL_PHOTO_TONE);
    this.holder.metalness = 0.5;
    this.holder.envMapIntensity = 0.4;
    this.holder.needsUpdate = true;

    this.pellets = lay(photos.pellets, 1, 1);
    // The water's disc shows the middle of its photograph (the cup's own rim is left out).
    const water = photos.water;
    water.repeat.set(0.78, 0.78);
    water.offset.set(0.11, 0.11);
    water.needsUpdate = true;
    this.textures.push(water);
    this.water = water;
    this.sig = '';
  }

  setFoods(foods: readonly FoodItem[]): void {
    this.foods = foods;
    this.sig = '';
  }

  /** Rebuilds the room furniture when it changed. Returns true when something was rebuilt. */
  sync(s: Snapshot, roomKey: string): boolean {
    const sig = signature(s, roomKey);
    if (sig === this.sig) return false;
    this.sig = sig;
    this.clear();
    // The tray surface says where droppings land, so it wins over the tray prop's box.
    const hasTraySurface = s.surfaces.some((f) => f.kind === 'tray' && f.room === roomKey);
    const perches = s.surfaces.filter((f) => f.room === roomKey && f.kind === 'perch' && !f.outside);
    const cups = s.props.filter((p) => p.room === roomKey && (p.kind === 'foodCup' || p.kind === 'waterCup'));
    for (const f of s.surfaces) {
      if (f.room !== roomKey || f.outside) continue;
      if (f.kind === 'perch') this.addBranch(f, this.branchEnds(f, cups));
      else if (f.kind === 'pole') this.addPole(f);
      else if (f.kind === 'tray') this.addTray((f.x0 + f.x1) / 2, f.y0, Math.abs(f.x1 - f.x0));
    }
    for (const p of s.props) {
      if (p.room !== roomKey) continue;
      if (p.kind === 'stand') this.addStandBase(p);
      else if (p.kind === 'tray' && !hasTraySurface) this.addTray(p.x, p.y - p.heightDip, p.widthDip);
      else if (p.kind === 'foodCup' || p.kind === 'waterCup') this.addBowl(p, p.kind === 'foodCup', this.perchOf(p, perches));
      else if (p.kind === 'toy') this.addToy(p, this.perchAbove(p, perches));
    }
    return true;
  }

  /** The perch a hanging thing hangs from: the nearest one right above its top. */
  private perchAbove(p: Prop, perches: readonly Surface[]): Surface | undefined {
    const top = p.y - p.heightDip;
    let best: Surface | undefined;
    for (const f of perches) {
      if (p.x < Math.min(f.x0, f.x1) || p.x > Math.max(f.x0, f.x1)) continue;
      const axis = f.y0 + f.radiusDip;
      if (axis > top) continue;
      if (!best || axis > best.y0 + best.radiusDip) best = f;
    }
    return best;
  }

  private mesh(geometry: BufferGeometry, material: Material | Material[], x: number, yDip: number, z = 0, parent: Object3D = this.group): Mesh {
    this.owned.push(geometry);
    const m = new Mesh(geometry, material);
    m.position.set(x, -yDip, z);
    parent.add(m);
    return m;
  }

  private own<T extends Material>(material: T): T {
    this.owned.push(material);
    return material;
  }

  /** The perch a bowl hangs on: the one whose end is nearest, when the bowl is at its height. */
  private perchOf(p: Prop, perches: readonly Surface[]): Surface | undefined {
    let best: Surface | undefined;
    let bestD = Infinity;
    for (const f of perches) {
      const axis = f.y0 + f.radiusDip;
      if (axis < p.y - p.heightDip - f.radiusDip || axis > p.y + f.radiusDip) continue;
      const d = Math.min(Math.abs(p.x - f.x0), Math.abs(p.x - f.x1));
      if (d < bestD && d < p.widthDip * 2.5) {
        best = f;
        bestD = d;
      }
    }
    return best;
  }

  private branchEnds(f: Surface, cups: readonly Prop[]): BranchEnds {
    const r = Math.max(2, f.radiusDip);
    const x0 = Math.min(f.x0, f.x1);
    const x1 = Math.max(f.x0, f.x1);
    const ends: BranchEnds = { left: r * 1.5, right: r * 1.5, bowlLeft: false, bowlRight: false };
    for (const p of cups) {
      if (this.perchOf(p, [f]) !== f) continue;
      // The branch runs up to the wall of the bowl, which is bolted to its end.
      if (p.x >= x1) {
        ends.right = Math.max(r * 0.4, p.x - p.widthDip / 2 - 1 - x1);
        ends.bowlRight = true;
      } else if (p.x <= x0) {
        ends.left = Math.max(r * 0.4, x0 - (p.x + p.widthDip / 2 + 1));
        ends.bowlLeft = true;
      }
    }
    return ends;
  }

  /**
   * A dry branch. The bird stands on the straight top line between the surface's ends, so the
   * unevenness of the wood (swellings at the knots, a thinner or thicker stretch) goes to the
   * underside: the top of every cross-section stays at the surface height.
   */
  private addBranch(f: Surface, ends: BranchEnds): void {
    const r = Math.max(2, f.radiusDip);
    const xa = Math.min(f.x0, f.x1) - ends.left;
    const xb = Math.max(f.x0, f.x1) + ends.right;
    const len = xb - xa;
    const knots = [0.19, 0.46, 0.7, 0.91].map((k, i) => ({
      x: xa + len * (k + 0.06 * (hash2(i, 91) - 0.5)),
      w: r * (0.5 + 0.35 * hash2(i, 92)),
      a: 0.1 + 0.13 * hash2(i, 93),
    }));
    const radius = (x: number): number => {
      let k = 1 + 0.07 * noise1(x / (r * 3.4), 11) + 0.03 * noise1(x / (r * 1.1), 12);
      for (const kn of knots) {
        const d = (x - kn.x) / kn.w;
        k += kn.a * Math.exp(-d * d);
      }
      return r * k;
    };
    this.branchRadius.set(f.id, radius);
    const along = Math.max(24, Math.round(len / 2.5));
    const around = 22;
    const tile = 4 * Math.PI * r;
    const pos: number[] = [];
    const nor: number[] = [];
    const uv: number[] = [];
    const idx: number[] = [];
    const dPhi = new Vector3();
    const dX = new Vector3();
    const n = new Vector3();
    for (let i = 0; i <= along; i++) {
      const x = xa + (len * i) / along;
      const R = radius(x);
      const dR = radius(x + 0.5) - radius(x - 0.5);
      for (let j = 0; j <= around; j++) {
        const phi = (j / around) * Math.PI * 2;
        const c = Math.cos(phi);
        const s = Math.sin(phi);
        pos.push(x, -(f.y0 + R) + R * c, R * s);
        dPhi.set(0, -R * s, R * c);
        dX.set(1, -dR + dR * c, dR * s);
        n.crossVectors(dPhi, dX).normalize();
        nor.push(n.x, n.y, n.z);
        uv.push((x - xa) / tile, j / around);
      }
    }
    const row = around + 1;
    for (let i = 0; i < along; i++) {
      for (let j = 0; j < around; j++) {
        const a = i * row + j;
        const b = a + row;
        idx.push(a, a + 1, b, b, a + 1, b + 1);
      }
    }
    const g = new BufferGeometry();
    g.setAttribute('position', new Float32BufferAttribute(pos, 3));
    g.setAttribute('normal', new Float32BufferAttribute(nor, 3));
    g.setAttribute('uv', new Float32BufferAttribute(uv, 2));
    g.setIndex(idx);
    this.mesh(g, this.bark, 0, 0);

    // Sawn ends: pale wood with a darker heart.
    for (const [x, dir, bowl] of [[xa, -1, ends.bowlLeft], [xb, 1, ends.bowlRight]] as Array<[number, number, boolean]>) {
      const R = radius(x);
      const cut = new CircleGeometry(R, 20);
      cut.rotateY((dir * Math.PI) / 2);
      this.mesh(cut, this.cutWood, x, f.y0 + R);
      const heart = new CircleGeometry(R * 0.22, 10);
      heart.rotateY((dir * Math.PI) / 2);
      this.mesh(heart, this.pith, x + dir * 0.05, f.y0 + R * 1.05);
      if (bowl) {
        // Steel band of the bowl's mount.
        const band = new CylinderGeometry(R * 1.1, R * 1.1, r * 0.7, 24);
        band.rotateZ(Math.PI / 2);
        this.mesh(band, this.steel, x - dir * r * 0.55, f.y0 + R);
      }
    }

    // Stubs of side twigs, cut short, on the underside and the far side so that no foot meets them.
    const stubs: Array<{ k: number; phi: number; lean: number; long: number }> = [
      { k: 0.3, phi: 2.15, lean: -0.55, long: 1.5 },
      { k: 0.78, phi: 2.75, lean: 0.5, long: 1.15 },
      { k: 0.56, phi: -2.3, lean: 0.3, long: 0.9 },
    ];
    for (const st of stubs) {
      const x = xa + len * st.k;
      const R = radius(x);
      const out = new Vector3(st.lean, Math.cos(st.phi), Math.sin(st.phi)).normalize();
      const L = r * st.long;
      const twig = new Group();
      twig.position.set(x, -(f.y0 + R) + Math.cos(st.phi) * R * 0.7, Math.sin(st.phi) * R * 0.7);
      twig.quaternion.copy(new Quaternion().setFromUnitVectors(new Vector3(0, 1, 0), out));
      const body = new CylinderGeometry(r * 0.24, r * 0.4, L, 10);
      body.translate(0, L / 2, 0);
      const end = new CircleGeometry(r * 0.24, 10);
      end.rotateX(-Math.PI / 2);
      end.translate(0, L + 0.02, 0);
      this.owned.push(body, end);
      twig.add(new Mesh(body, this.bark), new Mesh(end, this.cutWood));
      this.group.add(twig);
    }
  }

  private addPole(f: Surface): void {
    const r = Math.max(3, f.radiusDip);
    const top = Math.min(f.y0, f.y1);
    const len = Math.abs(f.y1 - f.y0);
    this.mesh(new CylinderGeometry(r, r, len, 16), this.metal, (f.x0 + f.x1) / 2, top + len / 2, -r - 2);
  }

  private addStandBase(p: Prop): void {
    const w = Math.min(240, p.widthDip * 0.55);
    this.mesh(new BoxGeometry(w, 9, 60), this.base, p.x, p.y - 4.5, -4);
  }

  /** Shallow tray seen slightly from above: a pale floor with a darker front lip. */
  private addTray(x: number, topY: number, width: number): void {
    this.mesh(new PlaneGeometry(width - 6, 16), this.trayFloor, x, topY - 6, -30);
    this.mesh(new BoxGeometry(width, 8, 6), this.trayLip, x, topY + 6, 4);
    for (const side of [-1, 1]) {
      this.mesh(new BoxGeometry(5, 22, 6), this.trayLip, x + (side * (width - 5)) / 2, topY - 1, 4);
    }
  }

  /** A pressed steel bowl in a ring holder, leaning towards the viewer, with its contents. */
  private addBowl(p: Prop, isFood: boolean, perch: Surface | undefined): void {
    const b = bowlShape(p);
    // The bowl hangs upright (the water in it lies level); the scene's view from above shows what is in it.
    const tilted = new Group();
    tilted.position.set(p.x, -(p.y - b.h), 0);
    // What the neighbour's program is told each mesh is (sceneExport.ts): the bowl and what is in it.
    tilted.userData.p3d = isFood ? 3 : 4;
    this.group.add(tilted);
    this.mesh(new LatheGeometry(bowlProfile(b), 48), this.steel, 0, 0, 0, tilted);
    const ringDepth = b.h * 0.24;
    const tube = Math.max(0.9, b.R * 0.05);
    const ringRadius = bowlOuterAt(b, ringDepth) + tube * 0.7;
    const ring = new TorusGeometry(ringRadius, tube, 8, 40);
    ring.rotateX(Math.PI / 2);
    this.mesh(ring, this.holder, 0, ringDepth, 0, tilted).userData.p3d = 2;

    if (perch) {
      // The arm of the holder: from the band on the end of the branch to the nearest point of
      // the ring (it holds the bowl from outside and does not reach into it).
      const r = Math.max(2, perch.radiusDip);
      const side = p.x >= (perch.x0 + perch.x1) / 2 ? 1 : -1;
      const from = new Vector3(side > 0 ? Math.max(perch.x0, perch.x1) : Math.min(perch.x0, perch.x1), -(perch.y0 + r), 0);
      const to = new Vector3(p.x - side * ringRadius, -(p.y - b.h + ringDepth), 0);
      const span = from.distanceTo(to);
      if (span > 0.5) {
        const thick = Math.max(1.2, r * 0.17);
        const arm = new CylinderGeometry(thick, thick, span, 10);
        const strut = this.mesh(arm, this.holder, (from.x + to.x) / 2, -(from.y + to.y) / 2);
        strut.quaternion.setFromUnitVectors(new Vector3(0, 1, 0), to.clone().sub(from).normalize());
      }
    }

    const fill = isFood ? foodFill(p) : waterFill(p);
    if (fill > 0.01) {
      // The same level the bird's beak is sent to (core: world/cup.ts).
      const depth = Math.min(b.h - b.t, cupSurfaceDepth(b.h, fill));
      const ri = bowlInnerAt(b, depth) - CUP_INSET;
      if (isFood) this.addFood(p, tilted, depth, ri, fill);
      else {
        // With the photograph the disc shows real water over the steel bottom; without it, a tinted glaze.
        const water = this.own(
          this.water
            ? new MeshStandardMaterial({
                map: this.water,
                color: new Color(p.contaminated ? 0xb9b27a : 0xffffff).multiplyScalar(WATER_PHOTO_TONE),
                roughness: 0.06,
                envMapIntensity: 0.9,
              })
            : new MeshStandardMaterial({ color: p.contaminated ? 0x8d9366 : 0x7fb4d8, roughness: 0.05, transparent: true, opacity: p.contaminated ? 0.8 : 0.6, envMapIntensity: 1.7 }),
        );
        const disc = new CircleGeometry(ri, 40);
        disc.rotateX(-Math.PI / 2);
        this.mesh(disc, water, 0, depth, 0, tilted).userData.p3d = 6;
        if (p.contaminated) {
          const dirt = this.own(new MeshStandardMaterial({ color: 0x4f4a30, roughness: 0.9 }));
          const speck = this.mesh(new SphereGeometry(Math.max(1.5, b.R * 0.14), 8, 6), dirt, b.R * 0.2, depth - 0.3, b.R * 0.15, tilted);
          speck.scale.y = 0.5;
          speck.userData.p3d = 6;
        }
      }
    }
  }

  /**
   * The food in the cup: a bed of pieces with single pieces lying on it, in the colours of the
   * items in proportion to the grams of each. With the photograph the bed shows real pellets.
   */
  private addFood(p: Prop, bowl: Group, depth: number, ri: number, fill: number): void {
    const food = (p.food ?? []).filter((f) => f.grams > 0);
    const total = food.reduce((a, f) => a + f.grams, 0);
    if (!(total > 0)) return;
    const mixed = new Color(0, 0, 0);
    for (const f of food) mixed.add(foodColour(f.foodId, this.foods).multiplyScalar(f.grams / total));
    const photo = this.pellets;
    // The photograph keeps its own grain; its colour moves part of the way to the food's colour.
    const tinted = (c: Color, tone: number): Color => {
      const k = (a: number, mean: number): number => 1 + (Math.min(1.5, Math.max(0.35, a / mean)) - 1) * FOOD_TINT;
      return new Color(k(c.r, PELLET_PHOTO_MEAN.r), k(c.g, PELLET_PHOTO_MEAN.g), k(c.b, PELLET_PHOTO_MEAN.b)).multiplyScalar(tone);
    };
    const heapMat = this.own(
      photo
        ? new MeshStandardMaterial({ map: photo, color: tinted(mixed, PELLET_PHOTO_TONE * 0.8), roughness: 0.95, envMapIntensity: 0.15 })
        : new MeshStandardMaterial({ color: mixed.clone().multiplyScalar(0.6), roughness: 0.95, envMapIntensity: 0.2 }),
    );
    const bulge = foodHeapHeight(p.heightDip, fill);
    const profile: Vector2[] = [];
    for (let i = 0; i <= 8; i++) {
      const s = 1 - i / 8;
      profile.push(new Vector2(Math.max(0.001, ri * s), bulge * (1 - s * s)));
    }
    const heap = new LatheGeometry(profile, 28);
    // The photograph was taken from above: lay it flat over the bed.
    const at = heap.getAttribute('position');
    const uv = heap.getAttribute('uv');
    for (let i = 0; i < at.count; i++) uv.setXY(i, 0.5 + at.getX(i) / (2 * ri), 0.5 + at.getZ(i) / (2 * ri));
    this.mesh(heap, heapMat, 0, depth, 0, bowl).userData.p3d = 5;

    // Single pieces on the bed: short lengths of extruded pellet, lying every way.
    const pieces = Math.round(26 + 60 * fill);
    const shapes = [0, 1, 2].map((k) => {
      const g = new CylinderGeometry(1, 1, 2.2 + 0.5 * k, 7, 1);
      g.rotateZ(Math.PI / 2);
      const guv = g.getAttribute('uv');
      // Each shape shows its own small patch of the photograph.
      for (let i = 0; i < guv.count; i++) guv.setXY(i, 0.18 + 0.3 * k + guv.getX(i) * 0.1, 0.2 + 0.27 * k + guv.getY(i) * 0.07);
      this.owned.push(g);
      return g;
    });
    // Two shades per item so single pieces stay readable against the bed.
    const materials = food.map((f) =>
      [1.08, 0.86].map((k) => {
        const c = foodColour(f.foodId, this.foods);
        return this.own(
          photo
            ? new MeshStandardMaterial({ map: photo, color: tinted(c, PELLET_PHOTO_TONE * k), roughness: 0.9, envMapIntensity: 0.15 })
            : new MeshStandardMaterial({ color: c.multiplyScalar(k), roughness: 0.7, envMapIntensity: 0.35 }),
        );
      }),
    );
    let acc = 0;
    const bounds = food.map((f) => (acc += f.grams / total));
    // A pellet for a grey is about a twentieth of the cup's width thick.
    const unit = p.widthDip / 44;
    for (let i = 0; i < pieces; i++) {
      const pick = hash(`${p.id}#${i}`);
      const which = Math.max(0, bounds.findIndex((bnd) => pick <= bnd));
      const rho = Math.sqrt(hash(`${p.id}u${i}`)) * 0.9;
      const theta = hash(`${p.id}v${i}`) * Math.PI * 2;
      const size = (0.8 + 0.45 * hash(`${p.id}s${i}`)) * unit;
      const m = new Mesh(shapes[i % shapes.length], materials[which]?.[i % 2] as Material);
      m.position.set(ri * rho * Math.cos(theta), -depth + bulge * (1 - rho * rho) + size * 0.45, ri * rho * Math.sin(theta));
      m.scale.setScalar(size);
      m.rotation.set(0, hash(`${p.id}r${i}`) * Math.PI, (hash(`${p.id}t${i}`) - 0.5) * 0.7);
      m.userData.p3d = 5;
      bowl.add(m);
    }
  }

  /**
   * A chewing toy of untreated wood, hanging under the branch: a twisted cord threaded through
   * two short pieces of branch, knotted under each, with a ring wound of vine at its end. The
   * cord is tied round the branch it hangs from: it goes up to the wood and is wound round it
   * (the toy's box starts a little under the branch; drawn from there it hung in the air).
   */
  private addToy(p: Prop, perch?: Surface): void {
    const h = p.heightDip;
    if (!(h > 6)) return;
    const top = p.y - h;
    const ringR = Math.min(p.widthDip * 0.5, h * 0.3);
    const tube = Math.max(1.2, ringR * 0.17);
    const cord = Math.max(0.9, ringR * 0.09);
    const ropeLen = h - 2 * ringR + tube;
    this.mesh(new CylinderGeometry(cord, cord, ropeLen, 8), this.rope, p.x, top + ropeLen / 2, 0);
    if (perch) {
      // The wood as drawn: its thickness changes along the branch, its top stays level.
      const r = this.branchRadius.get(perch.id)?.(p.x) ?? Math.max(2, perch.radiusDip);
      const axis = perch.y0 + r;
      const up = top - axis;
      // The cord up into the wood, and two turns round it, side by side.
      if (up > 0) this.mesh(new CylinderGeometry(cord, cord, up + cord, 8), this.rope, p.x, axis + (up - cord) / 2, 0);
      for (const dx of [-cord * 1.1, cord * 1.1]) {
        const turn = this.mesh(new TorusGeometry(r + cord * 0.6, cord, 8, 40), this.rope, p.x + dx, axis, 0);
        turn.rotation.y = Math.PI / 2;
      }
    }
    const knot = (y: number): void => {
      this.mesh(new SphereGeometry(cord * 1.9, 10, 8), this.rope, p.x, y, 0).scale.y = 0.8;
    };

    const logR = Math.min(p.widthDip * 0.27, h * 0.1);
    const free = ropeLen - tube * 2;
    let y = top + free * 0.16;
    for (const [girth, length] of [
      [1, 1.9],
      [0.78, 1.5],
    ] as const) {
      const r = logR * girth;
      const len = r * length;
      if (y + len + cord * 3 > top + free) break;
      const log = this.mesh(new CylinderGeometry(r, r * 0.92, len, 18, 1), [this.twig, this.cutWood, this.cutWood], p.x, y + len / 2, 0);
      // Threaded off-centre, a piece hangs a little askew.
      log.rotation.z = (hash(`${p.id}askew${girth}`) - 0.5) * 0.3;
      knot(y + len + cord * 1.3);
      y += len + cord * 4.5;
    }

    // The ring: wound vine is never a perfect circle nor evenly thick.
    const ring = new TorusGeometry(ringR - tube, tube, 14, 72);
    const at = ring.getAttribute('position');
    const k1 = hash(`${p.id}vine1`) * 6.28;
    const k2 = hash(`${p.id}vine2`) * 6.28;
    for (let i = 0; i < at.count; i++) {
      const x = at.getX(i);
      const yv = at.getY(i);
      const a = Math.atan2(yv, x);
      const grow = 1 + 0.035 * Math.sin(2 * a + k1) + 0.015 * Math.sin(3 * a + k2);
      at.setXYZ(i, x * grow, yv * grow, at.getZ(i) * (1 + 0.1 * Math.sin(2 * a + k2)));
    }
    ring.computeVertexNormals();
    this.mesh(ring, this.vine, p.x, p.y - ringR, 0);
    knot(p.y - 2 * ringR + tube * 0.6);
  }

  private clear(): void {
    this.group.clear();
    this.branchRadius.clear();
    for (const o of this.owned) o.dispose();
    this.owned.length = 0;
  }

  dispose(): void {
    this.clear();
    for (const m of [this.bark, this.cutWood, this.pith, this.steel, this.holder, this.metal, this.base, this.trayFloor, this.trayLip, this.rope, this.twig, this.vine]) m.dispose();
    for (const t of this.textures) t.dispose();
    this.group.removeFromParent();
  }
}
