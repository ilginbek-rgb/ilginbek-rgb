/**
 * Transparent Three.js scene of one room. Parallel projection with 1 world unit = 1 DIP:
 * world x = room x, world y = -(room y), z towards the viewer, seen a little from above
 * (VIEW_FROM_ABOVE). Draws only what the latest snapshot says is in this room.
 */
import { sceneTriangles } from './sceneExport';
import type { SceneGroup, SceneTriangles } from './sceneExport';
import {
  AddEquation,
  AmbientLight,
  CustomBlending,
  DirectionalLight,
  Matrix4,
  Mesh,
  MeshBasicMaterial,
  OrthographicCamera,
  PlaneGeometry,
  PMREMGenerator,
  Scene,
  SrcAlphaFactor,
  WebGLRenderer,
  ZeroFactor,
} from 'three';
import type { Object3D, WebGLRenderTarget } from 'three';
import type { FurniturePhotos } from './props';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import type { FoodItem, Snapshot } from '../../core/types';
import { createPlaceholderRig } from '../rig';
import type { BirdRig, HitCircle, SkinSource } from '../rig';
import type { PartBox } from '../rig/types';
import type { RestBox } from '../rig/types';
import { DroppingsView } from './droppings';
import { birdChanged, Playback } from './interp';
import type { DroppingDetail } from './layout';
import { PropsView } from './props';

/**
 * Opacity of everything that is not the bird (branch, bowls, toy, droppings). The furniture is
 * one short branch just above the bottom edge of the screen, so it is drawn solid, like the
 * bird; below 1 the whole furniture pass is faded as one layer.
 */
export const FURNITURE_OPACITY = 1;

const CAMERA_Z = 2000;
/**
 * How much the scene is seen from above: a point one DIP nearer to the viewer is drawn this
 * many DIP lower (0.3 is a view from about 17 degrees up). It lets the eye look into the bowls
 * and onto the top of the branch, as in the scene Jako is drawn in (21 degrees there).
 */
export const VIEW_FROM_ABOVE = 0.3;

type Rgb = [number, number, number];
interface LightRig {
  ambient: { colour: Rgb; intensity: number };
  /** `from`: where the light stands, seen from the scene (x right, y up, z towards the viewer). */
  key: { colour: Rgb; intensity: number; from: Rgb };
  fill: { colour: Rgb; intensity: number; from: Rgb } | null;
  /** Share of the surroundings' reflection (steel, water). */
  environment: number;
}

/** Tuned so that a matt surface facing the light shows its own colour. */
const FURNITURE_LIGHT: LightRig = {
  ambient: { colour: [1, 1, 1], intensity: 1.45 },
  key: { colour: [1, 1, 1], intensity: 2.1, from: [-0.5, 1, 0.9] },
  fill: null,
  environment: 1,
};

/**
 * The bird model's light, after the scene Jako is drawn in (same mesh, so the same light suits
 * it): a warm key light from the front left and a little above, a cool fill from the right and
 * behind, and a cool, low ambient. Directions are Jako's, turned into this scene's level view;
 * strengths were set by eye for this renderer, they are not measurements.
 */
const MODEL_LIGHT: LightRig = {
  ambient: { colour: [0.84, 0.9, 1], intensity: 0.62 },
  key: { colour: [1, 0.94, 0.84], intensity: 2.6, from: [-0.42, 0.39, 1.22] },
  fill: { colour: [0.66, 0.82, 1], intensity: 1.1, from: [1, 0.42, -0.32] },
  environment: 0.25,
};

/** Cap on rendered pixels: a 4K display at 150 % must not cost four times a 1080p one. */
const MAX_PIXELS = 4_000_000;

interface Stamped {
  snapshot: Snapshot;
  atMs: number;
}

/** The solid things of this room a tail can come against: the bowls and the toy (room DIP, y down). */
export function restBoxes(s: Snapshot, roomKey: string | null): RestBox[] {
  const out: RestBox[] = [];
  for (const p of s.props) {
    if (p.room !== roomKey || (p.kind !== 'foodCup' && p.kind !== 'waterCup' && p.kind !== 'toy')) continue;
    if (!(p.widthDip > 0) || !(p.heightDip > 0)) continue;
    out.push({ x: p.x - p.widthDip / 2, y: p.y - p.heightDip, width: p.widthDip, height: p.heightDip });
  }
  return out;
}

export function cappedPixelRatio(widthCss: number, heightCss: number, devicePixelRatio: number): number {
  const dpr = devicePixelRatio > 0 ? devicePixelRatio : 1;
  const area = Math.max(1, widthCss * heightCss);
  return Math.min(dpr, Math.sqrt(MAX_PIXELS / area));
}

export class OverlayScene {
  readonly rig: BirdRig;
  private readonly renderer: WebGLRenderer;
  private readonly scene = new Scene();
  private readonly camera = new OrthographicCamera(0, 1, 0, -1, 0.1, 4000);
  private readonly props = new PropsView();
  private readonly droppings = new DroppingsView();
  /** Full-screen pass that scales what has been drawn so far (colour and alpha) by `FURNITURE_OPACITY`. */
  private readonly fadeScene = new Scene();
  private readonly fadeCamera = new OrthographicCamera(-1, 1, 1, -1, 0, 1);
  private readonly fadeQuad = new Mesh(
    new PlaneGeometry(2, 2),
    new MeshBasicMaterial({
      color: 0x000000,
      transparent: true,
      opacity: FURNITURE_OPACITY,
      blending: CustomBlending,
      blendEquation: AddEquation,
      blendSrc: ZeroFactor,
      blendDst: SrcAlphaFactor,
      blendSrcAlpha: ZeroFactor,
      blendDstAlpha: SrcAlphaFactor,
      depthTest: false,
      depthWrite: false,
    }),
  );
  /** Studio surroundings that the steel and the water reflect; nothing of it is drawn. */
  private readonly environment: WebGLRenderTarget;
  private readonly ambient = new AmbientLight();
  private readonly key = new DirectionalLight();
  private readonly fill = new DirectionalLight();
  private roomKey: string | null = null;
  private prev: Stamped | null = null;
  private curr: Stamped | null = null;
  private lastFrameMs = 0;
  /** The bird's snapshots, played back on the bird's own time. */
  private readonly playback = new Playback();
  private widthCss = 1;
  private heightCss = 1;
  private sizeDirty = true;

  constructor(canvas: HTMLCanvasElement, rig: BirdRig = createPlaceholderRig()) {
    this.rig = rig;
    this.renderer = new WebGLRenderer({ canvas, alpha: true, antialias: true, premultipliedAlpha: true });
    this.renderer.setClearColor(0x000000, 0);
    this.renderer.autoClear = false;
    this.fadeQuad.frustumCulled = false;
    this.fadeScene.add(this.fadeQuad);
    this.camera.position.set(0, 0, CAMERA_Z);
    this.fill.visible = false;
    this.scene.add(this.ambient, this.key, this.fill);
    this.light(FURNITURE_LIGHT);
    const pmrem = new PMREMGenerator(this.renderer);
    const surroundings = new RoomEnvironment();
    this.environment = pmrem.fromScene(surroundings, 0.03);
    surroundings.dispose();
    pmrem.dispose();
    this.scene.environment = this.environment.texture;
    this.scene.add(this.props.group, this.droppings.group, this.rig.object3d);
    this.rig.object3d.visible = false;
  }

  get placeholder(): boolean {
    return this.rig.placeholder;
  }

  /** Use photographs for the furniture's materials (it starts with code-made ones). */
  setPhotos(photos: FurniturePhotos): void {
    this.props.setPhotos(photos);
    this.droppings.setAtlas(photos.droppings);
    this.sizeDirty = true;
  }

  /** Put the bird model on the rig (it starts as the code-built stand-in). */
  attachSkin(skin: SkinSource): void {
    this.rig.attachSkin?.(skin);
    this.sizeDirty = true;
  }

  get room(): string | null {
    return this.roomKey;
  }

  get size(): { width: number; height: number } {
    return { width: this.widthCss, height: this.heightCss };
  }

  setRoomKey(key: string): void {
    this.roomKey = key;
  }

  setFoods(foods: readonly FoodItem[]): void {
    this.props.setFoods(foods);
  }

  get droppingDetail(): DroppingDetail {
    return this.droppings.detailLevel;
  }

  setDroppingDetail(level: DroppingDetail): void {
    this.droppings.setDetail(level);
  }

  /** Window size in CSS pixels (= DIP) and the display's pixel ratio. */
  resize(widthCss: number, heightCss: number, devicePixelRatio: number): void {
    this.widthCss = Math.max(1, Math.round(widthCss));
    this.heightCss = Math.max(1, Math.round(heightCss));
    this.renderer.setPixelRatio(cappedPixelRatio(this.widthCss, this.heightCss, devicePixelRatio));
    this.renderer.setSize(this.widthCss, this.heightCss, false);
    this.camera.right = this.widthCss;
    this.camera.bottom = -this.heightCss;
    this.camera.updateProjectionMatrix();
    // Seen a little from above: what is nearer to the viewer is drawn lower. A slant of the
    // parallel projection, not a turned camera, so everything on the plane of the perches
    // (z = 0) stays exactly where the room coordinates put it.
    const slant = new Matrix4().set(1, 0, 0, 0, 0, 1, -VIEW_FROM_ABOVE, -VIEW_FROM_ABOVE * CAMERA_Z, 0, 0, 1, 0, 0, 0, 0, 1);
    this.camera.projectionMatrix.multiply(slant);
    this.camera.projectionMatrixInverse.copy(this.camera.projectionMatrix).invert();
    this.sizeDirty = true;
  }

  latest(): Snapshot | null {
    return this.curr ? this.curr.snapshot : null;
  }

  previous(): Snapshot | null {
    return this.prev ? this.prev.snapshot : null;
  }

  /**
   * Take a new snapshot. Returns true when it changes the picture (so a frame is needed even if
   * the frame loop is idle).
   */
  push(snapshot: Snapshot, nowMs: number): boolean {
    if (this.roomKey === null) {
      const primary = snapshot.rooms.find((r) => r.primary) ?? snapshot.rooms[0];
      this.roomKey = primary ? primary.key : snapshot.bird.room;
    }
    const before = this.curr;
    this.prev = before;
    this.curr = { snapshot, atMs: nowMs };
    this.playback.push(snapshot.bird, snapshot.tick, nowMs);
    const room = this.roomKey;
    let dirty = this.sizeDirty || !before;
    if (this.props.sync(snapshot, room)) dirty = true;
    if (this.droppings.sync(snapshot, room)) dirty = true;
    if (before) {
      const a = before.snapshot.bird;
      const b = snapshot.bird;
      const wasHere = a.room === room;
      const isHere = b.room === room;
      if (wasHere !== isHere || (isHere && birdChanged(a, b))) dirty = true;
      if (isHere && before.snapshot.appearance.irisTone !== snapshot.appearance.irisTone) dirty = true;
    }
    return dirty;
  }

  /** Draw the frame for wall-clock time `nowMs`. Returns the tick of the snapshot drawn. */
  frame(nowMs: number): number | null {
    const curr = this.curr;
    if (!curr) return null;
    const dtS = this.lastFrameMs > 0 ? Math.min(0.25, Math.max(0, (nowMs - this.lastFrameMs) / 1000)) : 0;
    this.lastFrameMs = nowMs;
    // The bird as it was a moment ago on its own time; furniture and the rest as of the newest snapshot.
    const bird = this.playback.at(nowMs) ?? curr.snapshot.bird;
    this.droppings.place(this.playback.timeAt(nowMs));
    this.draw(curr.snapshot, bird, dtS);
    return curr.snapshot.tick;
  }

  /**
   * Deterministic path for the dev harness and screenshots: show `snapshot` exactly, advancing
   * the rig's smoothing by `dtS`, without wall-clock interpolation.
   */
  stepDirect(snapshot: Snapshot, dtS: number): void {
    this.push(snapshot, 0);
    this.droppings.place(null);
    this.draw(snapshot, snapshot.bird, dtS);
  }

  private draw(snapshot: Snapshot, bird: Snapshot['bird'], dtS: number): void {
    const here = bird.room === this.roomKey;
    this.drawnPlace = here ? (bird.mode === 'flying' ? null : (bird.surfaceId ?? null)) : undefined;
    if (here) {
      const surface = bird.surfaceId ? snapshot.surfaces.find((f) => f.id === bird.surfaceId) : undefined;
      this.rig.setPerchRadius?.(surface ? surface.radiusDip : 0);
      this.rig.update(bird, snapshot.appearance, dtS);
      // The rig draws a flying bird nearer to the viewer; that depth must not also lower it.
      this.rig.object3d.position.y += VIEW_FROM_ABOVE * this.rig.object3d.position.z;
      // The tail is solid like the rest of the body: on a bowl's rim or the toy it rests on them.
      this.rig.restTail?.(restBoxes(snapshot, this.roomKey), dtS);
    }
    // Pass 1: furniture and droppings, then faded as a whole (no double blending where parts
    // overlap). Pass 2: the bird, opaque. The depth buffer is kept, so a perch still hides the
    // toes behind it.
    const r = this.renderer;
    r.clear(true, true, true);
    this.rig.object3d.visible = false;
    r.render(this.scene, this.camera);
    if (FURNITURE_OPACITY < 1) r.render(this.fadeScene, this.fadeCamera);
    this.props.group.visible = false;
    this.droppings.group.visible = false;
    this.rig.object3d.visible = here;
    if (here) {
      // The stand-in bird was tuned under the furniture's light; the model has its own.
      if (!this.rig.placeholder) this.light(MODEL_LIGHT);
      r.render(this.scene, this.camera);
      this.light(FURNITURE_LIGHT);
    }
    this.props.group.visible = true;
    this.droppings.group.visible = true;
    this.sizeDirty = false;
  }

  private light(rig: LightRig): void {
    this.ambient.color.setRGB(...rig.ambient.colour);
    this.ambient.intensity = rig.ambient.intensity;
    this.key.color.setRGB(...rig.key.colour);
    this.key.intensity = rig.key.intensity;
    this.key.position.set(...rig.key.from);
    this.fill.visible = rig.fill !== null;
    if (rig.fill) {
      this.fill.color.setRGB(...rig.fill.colour);
      this.fill.intensity = rig.fill.intensity;
      this.fill.position.set(...rig.fill.from);
    }
    this.scene.environmentIntensity = rig.environment;
  }

  /** The parts of the bird as drawn, as screen rectangles, or undefined when it is not in this room. */
  birdParts(): PartBox[] | undefined {
    const s = this.latest();
    if (!s || s.bird.room !== this.roomKey || !this.rig.object3d.visible || !this.rig.partBoxes) return undefined;
    return this.rig.partBoxes();
  }

  private drawnPlace: string | null | undefined;

  /** The surface the bird stands on as last drawn (null: on none, it flies); undefined when it is not drawn here. */
  birdPlace(): string | null | undefined {
    return this.drawnPlace;
  }

  /** How near to and far from the viewer the drawn bird reaches (room DIP, larger is nearer), as of the last birdParts. */
  birdDepth(): { near: number; far: number } | undefined {
    return this.rig.bodyDepth?.() ?? undefined;
  }

  /** The vent of the drawn bird (room DIP), when it is drawn in this window. */
  birdVent(): { x: number; y: number; z: number } | undefined {
    const s = this.latest();
    if (!s || s.bird.room !== this.roomKey || !this.rig.object3d.visible || !this.rig.ventPoint) return undefined;
    return this.rig.ventPoint() ?? undefined;
  }

  /**
   * The surfaces drawn in this room as triangles, for the neighbouring bird's program: the
   * furniture always, the bird when it is in this room (sceneExport.ts).
   */
  sceneTriangles(): SceneTriangles | null {
    const s = this.latest();
    const roots: Array<{ root: Object3D; group: (mesh: Mesh) => SceneGroup }> = [{ root: this.props.group, group: (m) => groupOf(m, this.props.group) }];
    if (s && s.bird.room === this.roomKey && this.rig.object3d.visible) roots.push({ root: this.rig.object3d, group: () => 1 });
    return sceneTriangles(roots, VIEW_FROM_ABOVE);
  }

  /** Circles covering the bird as drawn, or undefined when it is not in this room. */
  birdCircles(): HitCircle[] | undefined {
    const s = this.latest();
    if (!s || s.bird.room !== this.roomKey || !this.rig.object3d.visible) return undefined;
    return this.rig.hitProxies();
  }

  dispose(): void {
    this.props.dispose();
    this.droppings.dispose();
    this.rig.dispose();
    this.fadeQuad.geometry.dispose();
    this.fadeQuad.material.dispose();
    this.environment.dispose();
    this.renderer.dispose();
  }
}

/** The group of a furniture mesh: the nearest `userData.p3d` up to the furniture's root; the branch and hardware otherwise. */
function groupOf(mesh: Object3D, root: Object3D): SceneGroup {
  for (let o: Object3D | null = mesh; o && o !== root; o = o.parent) {
    const g = o.userData.p3d as unknown;
    if (g === 2 || g === 3 || g === 4 || g === 5 || g === 6) return g;
  }
  return 2;
}
