/**
 * Developer page: the raw bird model in one orthographic view with a coordinate grid, for
 * reading landmark positions. Not part of the app.
 *   ?view=side|front|back|top  &cx=&cy=&span=  (centre and width of the view, model units)
 * Axes shown are those of the rig: x forward (model +Z), y up (model +Y), z to the bird's right.
 */
import {
  AmbientLight,
  BufferAttribute,
  BufferGeometry,
  DirectionalLight,
  Mesh,
  MeshStandardMaterial,
  OrthographicCamera,
  PMREMGenerator,
  Scene,
  SRGBColorSpace,
  Texture,
  WebGLRenderer,
} from 'three';
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js';
import bytes from '../../assets/models/african-grey.glb';
import { readGlb } from '../../src/renderer/rig/glb';
import type { GlbImage } from '../../src/renderer/rig/glb';

const q = new URLSearchParams(location.search);
const view = q.get('view') ?? 'side';
const cx = Number(q.get('cx') ?? 0);
const cy = Number(q.get('cy') ?? 0);
const span = Number(q.get('span') ?? 2.2);
const SIZE = 740;
const amb = Number(q.get('amb') ?? 0.5);
const dir = Number(q.get('dir') ?? 1.8);
const env = Number(q.get('env') ?? 0.5);

async function texture(img: GlbImage | null, srgb: boolean): Promise<Texture | null> {
  if (!img) return null;
  const bitmap = await createImageBitmap(new Blob([img.bytes as BlobPart], { type: img.mime }), { premultiplyAlpha: 'none', colorSpaceConversion: 'none' });
  const t = new Texture(bitmap);
  t.flipY = false;
  if (srgb) t.colorSpace = SRGBColorSpace;
  t.needsUpdate = true;
  return t;
}

async function main(): Promise<void> {
  const glb = readGlb(bytes);
  const n = glb.position.length / 3;
  // Into the rig's axes: x = model Z, y = model Y, z = -model X.
  const pos = new Float32Array(n * 3);
  const nor = new Float32Array(n * 3);
  for (let i = 0; i < n; i++) {
    pos[i * 3] = glb.position[i * 3 + 2] as number;
    pos[i * 3 + 1] = glb.position[i * 3 + 1] as number;
    pos[i * 3 + 2] = -(glb.position[i * 3] as number);
    nor[i * 3] = glb.normal[i * 3 + 2] as number;
    nor[i * 3 + 1] = glb.normal[i * 3 + 1] as number;
    nor[i * 3 + 2] = -(glb.normal[i * 3] as number);
  }
  const g = new BufferGeometry();
  g.setAttribute('position', new BufferAttribute(pos, 3));
  g.setAttribute('normal', new BufferAttribute(nor, 3));
  g.setAttribute('uv', new BufferAttribute(glb.uv, 2));
  g.setIndex(new BufferAttribute(glb.index, 1));
  const [map, orm, normalMap] = await Promise.all([texture(glb.colour, true), texture(glb.orm, false), texture(glb.normalMap, false)]);
  const mat = new MeshStandardMaterial({ map, normalMap, roughnessMap: orm, metalnessMap: orm, aoMap: orm, roughness: 1, metalness: 1 });
  if (q.get('flat') === '1') {
    mat.map = null;
    mat.color.set(0xb0b4ba);
  }
  const mesh = new Mesh(g, mat);
  if (view === 'front') mesh.rotation.y = -Math.PI / 2;
  else if (view === 'back') mesh.rotation.y = Math.PI / 2;
  else if (view === 'top') mesh.rotation.x = Math.PI / 2;
  else if (view === 'left') mesh.rotation.y = Math.PI;

  const canvas = document.getElementById('gl') as HTMLCanvasElement;
  const renderer = new WebGLRenderer({ canvas, antialias: true, alpha: true });
  renderer.setPixelRatio(1);
  renderer.setSize(SIZE, SIZE, false);
  const scene = new Scene();
  const pmrem = new PMREMGenerator(renderer);
  scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.03).texture;
  scene.environmentIntensity = env;
  const key = new DirectionalLight(0xffffff, dir);
  key.position.set(-0.5, 1, 0.9);
  scene.add(new AmbientLight(0xffffff, amb), key, mesh);
  const cam = new OrthographicCamera(cx - span / 2, cx + span / 2, cy + span / 2, cy - span / 2, 0.1, 50);
  cam.position.set(0, 0, 10);
  renderer.render(scene, cam);

  const grid = document.getElementById('grid') as HTMLCanvasElement;
  grid.width = SIZE;
  grid.height = SIZE;
  const c = grid.getContext('2d') as CanvasRenderingContext2D;
  const step = span > 1.2 ? 0.1 : span > 0.5 ? 0.05 : 0.02;
  const px = (v: number, centre: number): number => ((v - (centre - span / 2)) / span) * SIZE;
  c.font = '11px sans-serif';
  for (let v = Math.ceil((cx - span / 2) / step) * step; v <= cx + span / 2; v += step) {
    const x = px(v, cx);
    const major = Math.abs(Math.round(v / (step * 5)) * step * 5 - v) < 1e-6;
    c.strokeStyle = major ? 'rgba(255,220,120,0.55)' : 'rgba(255,255,255,0.16)';
    c.beginPath();
    c.moveTo(x, 0);
    c.lineTo(x, SIZE);
    c.stroke();
    c.fillStyle = '#ffd';
    if (major || step >= 0.1) c.fillText(v.toFixed(2), x + 2, 11);
  }
  for (let v = Math.ceil((cy - span / 2) / step) * step; v <= cy + span / 2; v += step) {
    const y = SIZE - px(v, cy);
    const major = Math.abs(Math.round(v / (step * 5)) * step * 5 - v) < 1e-6;
    c.strokeStyle = major ? 'rgba(255,220,120,0.55)' : 'rgba(255,255,255,0.16)';
    c.beginPath();
    c.moveTo(0, y);
    c.lineTo(SIZE, y);
    c.stroke();
    c.fillStyle = '#ffd';
    if (major || step >= 0.1) c.fillText(v.toFixed(2), 2, y - 2);
  }
  (window as unknown as { modelInfo: unknown }).modelInfo = { vertices: n, triangles: glb.index.length / 3, view, cx, cy, span };
}

void main();
