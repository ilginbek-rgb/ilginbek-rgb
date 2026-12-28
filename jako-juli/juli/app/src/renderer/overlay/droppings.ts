/**
 * Droppings as the three parts a bird really voids together: the dark faecal part (tinted by
 * the diet), the white urates and a ring of clear liquid. The detail level only changes how
 * they are drawn, never what the simulation produced.
 */
import {
  BufferGeometry,
  CircleGeometry,
  Color,
  DoubleSide,
  Group,
  Mesh,
  MeshBasicMaterial,
  MeshLambertMaterial,
  PlaneGeometry,
  RingGeometry,
  SphereGeometry,
} from 'three';
import type { Material, Texture } from 'three';
import { P } from '../../core/params';
import type { Dropping, Snapshot } from '../../core/types';
import { DROPPING_SQUASH, droppingShape } from './layout';
import type { DroppingDetail } from './layout';

/** Depth of the marks: in front of the tray floor, behind the tray lip and the bird's feet. */
const Z = -12;

/**
 * Where each of the four photographed droppings sits in its quarter of the sheet (two by two):
 * middle and width of the opaque part, as fractions of the quarter. Measured from the sheet.
 */
const PHOTO_MARKS = [
  { cx: 0.521, cy: 0.575, w: 0.708 },
  { cx: 0.463, cy: 0.581, w: 0.741 },
  { cx: 0.492, cy: 0.45, w: 0.567 },
  { cx: 0.475, cy: 0.45, w: 0.7 },
] as const;
/** Height of a quarter of the sheet over its width. */
const PHOTO_ASPECT = 160 / 240;
/** Width of a photographed mark, in liquid-ring radii (the ring itself is not drawn with it). */
const PHOTO_WIDTH = 1.5;
/** How far the diet's tint colours the photograph. */
const PHOTO_TINT = 0.3;
/** Brightness of the photograph on screen (it is not lit by the scene's lights). */
const PHOTO_TONE = 0.82;

const GRAVITY = P('world.gravityMps2');
const BODY_LENGTH_M = P('world.bodyLengthM');
const TICK_MS = P('sim.motionTickMs');
/** A dropping in the air is a drop, not a pool: narrower and higher than the mark it leaves. */
const AIR_WIDTH = 0.5;
const AIR_HEIGHT = 1.1;

interface Item {
  node: Group;
  owned: Material[];
  sig: string;
  /** Where the middle of the mark is, and how far above the point it lies at. */
  x: number;
  y: number;
  up: number;
  /** The last moment it was seen falling, on the bird's own time, and how: drawn along that way until it lies. */
  fall: { simMs: number; bornMs: number; x: number; y: number; vx: number; vy: number; dpm: number } | null;
  /** It lies in the newest snapshot. */
  lies: boolean;
}

function faecesColour(tint: [number, number, number]): Color {
  // The diet tints the faecal part; it stays dark whatever was eaten.
  return new Color(tint[0] / 255, tint[1] / 255, tint[2] / 255).multiplyScalar(0.62);
}

export class DroppingsView {
  readonly group = new Group();
  private detail: DroppingDetail = 'high';
  private readonly items = new Map<number, Item>();
  private readonly disc = new CircleGeometry(1, 28);
  private readonly discLow = new CircleGeometry(1, 12);
  private readonly ring = new RingGeometry(0.8, 1, 28);
  private readonly blob = new SphereGeometry(1, 10, 8);
  private readonly liquid = new MeshBasicMaterial({ color: 0xd4e6f1, transparent: true, opacity: 0.4, depthWrite: false });
  private readonly liquidEdge = new MeshBasicMaterial({ color: 0x8fb3c9, transparent: true, opacity: 0.7, depthWrite: false });
  private readonly urates = new MeshLambertMaterial({ color: 0xf6f4ec });
  private readonly uratesFlat = new MeshBasicMaterial({ color: 0xf6f4ec });
  private atlas: Texture | null = null;
  /** One flat card per photographed mark, showing its quarter of the sheet. */
  private readonly cards = PHOTO_MARKS.map((_, i) => {
    const g = new PlaneGeometry(1, 1);
    const uv = g.getAttribute('uv');
    // The sheet's first row is at the top (it is uploaded unflipped).
    for (let k = 0; k < uv.count; k++) uv.setXY(k, ((i % 2) + uv.getX(k)) / 2, (Math.floor(i / 2) + 1 - uv.getY(k)) / 2);
    return g;
  });

  constructor() {
    this.group.name = 'droppings';
  }

  get detailLevel(): DroppingDetail {
    return this.detail;
  }

  /** Draw the marks from photographs of real droppings instead of code-made shapes. */
  setAtlas(sheet: Texture): void {
    this.atlas = sheet;
    this.removeAll();
  }

  setDetail(level: DroppingDetail): void {
    if (level === this.detail) return;
    this.detail = level;
    this.removeAll();
  }

  /** Adds new marks and removes cleaned ones. Returns true when the picture changed. */
  sync(s: Snapshot, roomKey: string): boolean {
    let changed = false;
    const seen = new Set<number>();
    if (this.detail !== 'hidden') {
      for (const d of s.droppings) {
        if (d.room !== roomKey) continue;
        seen.add(d.id);
        const sig = `${d.fall ? '' : `${d.x}:${d.y}`}:${d.faecesG}:${d.uratesG}:${d.liquidMl}:${s.bird.lengthDip}`;
        let have = this.items.get(d.id);
        if (!have || have.sig !== sig) {
          const fell = have?.fall ?? null;
          if (have) this.remove(d.id);
          have = this.add(d, s.bird.lengthDip, sig);
          have.fall = fell;
          changed = true;
        }
        have.lies = d.fall === undefined;
        if (d.fall) {
          const simMs = s.tick * TICK_MS;
          have.fall = { simMs, bornMs: simMs - (s.simTimeMs - d.bornSimMs), x: d.x, y: d.y, vx: d.fall.vx, vy: d.fall.vy, dpm: s.bird.lengthDip / BODY_LENGTH_M };
          changed = true;
        }
      }
    }
    for (const id of [...this.items.keys()]) {
      if (!seen.has(id)) {
        this.remove(id);
        changed = true;
      }
    }
    return changed;
  }

  /** Puts those in the air where they are at `simMs` of the bird's own time (null: as in the newest snapshot). */
  place(simMs: number | null): void {
    for (const it of this.items.values()) {
      const f = it.fall;
      if (f === null) continue;
      const t = simMs === null ? 0 : (simMs - f.simMs) / 1000;
      const y = f.y + (f.vy * t + (GRAVITY * t * t) / 2) * f.dpm;
      const down = it.lies && (simMs === null || (y >= it.y + it.up && f.vy + GRAVITY * t >= 0));
      if (down) it.fall = null;
      it.node.visible = down || simMs === null || simMs >= f.bornMs;
      it.node.position.set(down ? it.x : f.x + f.vx * t * f.dpm, down ? -it.y : -y, Z);
      it.node.scale.set(down ? 1 : AIR_WIDTH, down ? 1 : AIR_HEIGHT, 1);
    }
  }

  private add(d: Dropping, birdLengthDip: number, sig: string): Item {
    const shape = droppingShape(d, birdLengthDip);
    const node = new Group();
    node.position.set(shape.cx, -shape.cy, Z);
    const owned: Material[] = [];
    const item: Item = { node, owned, sig, x: shape.cx, y: shape.cy, up: d.y - shape.cy, fall: null, lies: true };
    if (this.atlas) {
      // A photograph of a real dropping, chosen and mirrored by the mark's number; the diet tints it a little.
      const pick = Math.imul(d.id + 1, 2654435761) >>> 0;
      const i = pick % PHOTO_MARKS.length;
      const mark = PHOTO_MARKS[i] as (typeof PHOTO_MARKS)[number];
      const peak = Math.max(1, d.tint[0], d.tint[1], d.tint[2]);
      const colour = new Color(1, 1, 1).lerp(new Color(d.tint[0] / peak, d.tint[1] / peak, d.tint[2] / peak), PHOTO_TINT).multiplyScalar(PHOTO_TONE);
      const mat = new MeshBasicMaterial({ map: this.atlas, color: colour, transparent: true, depthWrite: false, side: DoubleSide });
      owned.push(mat);
      const w = (shape.ringR * PHOTO_WIDTH) / mark.w;
      const hgt = w * PHOTO_ASPECT;
      const flip = (pick >>> 8) % 2 === 0 ? 1 : -1;
      const card = new Mesh(this.cards[i], mat);
      card.position.set(-flip * (mark.cx - 0.5) * w, (mark.cy - 0.5) * hgt, 0.5);
      card.scale.set(flip * w, hgt, 1);
      node.add(card);
      this.group.add(node);
      this.items.set(d.id, item);
      return item;
    }
    const high = this.detail === 'high';
    const flat = (geometry: BufferGeometry, material: Material, rx: number, x = 0, y = 0, z = 0): void => {
      const m = new Mesh(geometry, material);
      m.position.set(x, y, z);
      m.scale.set(rx, rx * DROPPING_SQUASH, 1);
      node.add(m);
    };

    // 1. Clear liquid: a faint pool with a slightly denser edge.
    flat(high ? this.disc : this.discLow, this.liquid, shape.ringR);
    if (high) flat(this.ring, this.liquidEdge, shape.ringR, 0, 0, 0.2);

    // 2. White urates: an off-centre cap.
    const ux = -shape.ringR * 0.12;
    if (high) {
      const m = new Mesh(this.blob, this.urates);
      m.position.set(ux, shape.uratesR * 0.1, 0.6);
      m.scale.set(shape.uratesR, shape.uratesR * 0.5, shape.uratesR * 0.5);
      node.add(m);
    } else {
      flat(this.discLow, this.uratesFlat, shape.uratesR, ux, 0, 0.4);
    }

    // 3. Faecal part: a short dark coil lying on the urates.
    const colour = faecesColour(d.tint);
    if (high) {
      const mat = new MeshLambertMaterial({ color: colour });
      owned.push(mat);
      const n = 3;
      for (let i = 0; i < n; i++) {
        const t = i / (n - 1) - 0.5;
        const m = new Mesh(this.blob, mat);
        m.position.set(shape.ringR * 0.12 + t * shape.faecesLen * 0.7, shape.faecesThick * (0.25 + 0.25 * Math.cos(t * Math.PI)), 1.2);
        m.scale.set(shape.faecesLen * 0.24, shape.faecesThick * 0.5, shape.faecesThick * 0.5);
        node.add(m);
      }
    } else {
      const mat = new MeshBasicMaterial({ color: colour });
      owned.push(mat);
      const m = new Mesh(this.discLow, mat);
      m.position.set(shape.ringR * 0.12, 0, 0.8);
      m.scale.set(shape.faecesLen * 0.5, shape.faecesThick * 0.5, 1);
      node.add(m);
    }
    this.group.add(node);
    this.items.set(d.id, item);
    return item;
  }

  private remove(id: number): void {
    const it = this.items.get(id);
    if (!it) return;
    it.node.removeFromParent();
    for (const m of it.owned) m.dispose();
    this.items.delete(id);
  }

  private removeAll(): void {
    for (const id of [...this.items.keys()]) this.remove(id);
  }

  dispose(): void {
    this.removeAll();
    for (const g of [this.disc, this.discLow, this.ring, this.blob, ...this.cards]) g.dispose();
    for (const m of [this.liquid, this.liquidEdge, this.urates, this.uratesFlat]) m.dispose();
    this.group.removeFromParent();
  }
}
