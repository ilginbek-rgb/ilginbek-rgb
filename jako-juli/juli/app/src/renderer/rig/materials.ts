/**
 * Materials and procedural textures of the placeholder parrot. Textures are DataTextures so the
 * rig can be built in Node (unit tests) as well as in the browser.
 */
import { Color, DoubleSide, MeshLambertMaterial } from 'three';
import type { DataTexture } from 'three';
import { scallopMaps } from './texgen';
import type { TextureMaps } from './texgen';

export const COLOURS = {
  body: 0x9a9fa6,
  bodyEdge: 0xc0c4c9,
  head: 0xbcc0c5,
  headEdge: 0xe0e2e5,
  face: 0xedebe5,
  beak: 0x1b1b1e,
  covert: 0x858a91,
  covertEdge: 0xb2b6bc,
  lid: 0xcfd0cd,
  eyeRing: 0x70747a,
  secondary: 0x5c6067,
  primary: 0x3d4046,
  tail: 0xc8231c,
  tailJuvenileTip: 0x3b1714,
  leg: 0x4d4d52,
  claw: 0x242426,
  pupil: 0x0c0c0d,
  rump: 0xb6babf,
} as const;

/** Iris colour stops: dark (fledgling) -> light grey (12 months) -> straw -> pale yellow. */
const IRIS_STOPS: Array<[number, number]> = [
  [0, 0x39393c],
  [0.33, 0xa2a6a8],
  [0.66, 0xd9c887],
  [1, 0xf0e79e],
];

export function irisColour(tone: number, out: Color = new Color()): Color {
  const t = Math.min(1, Math.max(0, tone));
  let lo = IRIS_STOPS[0] as [number, number];
  let hi = IRIS_STOPS[IRIS_STOPS.length - 1] as [number, number];
  for (let i = 0; i + 1 < IRIS_STOPS.length; i++) {
    const a = IRIS_STOPS[i] as [number, number];
    const b = IRIS_STOPS[i + 1] as [number, number];
    if (t >= a[0] && t <= b[0]) {
      lo = a;
      hi = b;
      break;
    }
  }
  const span = hi[0] - lo[0];
  const f = span > 0 ? (t - lo[0]) / span : 0;
  return out.setHex(lo[1]).lerp(new Color(hi[1]), f);
}

/** Tail tip colour: juvenile dark tips fade into the adult red as the tail is replaced. */
export function tailTipColour(tailAdultFrac: number, out: Color = new Color()): Color {
  const t = Math.min(1, Math.max(0, tailAdultFrac));
  return out.setHex(COLOURS.tailJuvenileTip).lerp(new Color(COLOURS.tail), t);
}

export interface RigMaterials {
  body: MeshLambertMaterial;
  head: MeshLambertMaterial;
  face: MeshLambertMaterial;
  lid: MeshLambertMaterial;
  eyeRing: MeshLambertMaterial;
  rump: MeshLambertMaterial;
  beak: MeshLambertMaterial;
  covert: MeshLambertMaterial;
  secondary: MeshLambertMaterial;
  secondaryAlt: MeshLambertMaterial;
  primary: MeshLambertMaterial;
  primaryAlt: MeshLambertMaterial;
  tail: MeshLambertMaterial;
  tailAlt: MeshLambertMaterial;
  tailTip: MeshLambertMaterial;
  leg: MeshLambertMaterial;
  claw: MeshLambertMaterial;
  iris: MeshLambertMaterial;
  pupil: MeshLambertMaterial;
  textures: DataTexture[];
}

function shade(hex: number, k: number): number {
  return new Color(hex).multiplyScalar(k).getHex();
}

/**
 * Overlapping scallops: each feather is darker where it comes out from under the one ahead and
 * has a pale rounded edge, which is what makes an African grey look "scaled".
 */
function scallops(base: number, edge: number, repeatU: number, repeatV: number): TextureMaps {
  const maps = scallopMaps({ dark: shade(base, 0.85), base, edge }, 3);
  maps.map.repeat.set(repeatU, repeatV);
  maps.normalMap.repeat.set(repeatU, repeatV);
  return maps;
}

export function createRigMaterials(): RigMaterials {
  const body = scallops(COLOURS.body, COLOURS.bodyEdge, 13, 9);
  const head = scallops(COLOURS.head, COLOURS.headEdge, 14, 12);
  const covert = scallops(COLOURS.covert, COLOURS.covertEdge, 6, 6);
  const feather = (hex: number): MeshLambertMaterial =>
    new MeshLambertMaterial({ color: hex, side: DoubleSide });
  return {
    body: new MeshLambertMaterial({ map: body.map, normalMap: body.normalMap }),
    head: new MeshLambertMaterial({ map: head.map, normalMap: head.normalMap }),
    face: new MeshLambertMaterial({ color: COLOURS.face }),
    lid: new MeshLambertMaterial({ color: COLOURS.lid }),
    eyeRing: new MeshLambertMaterial({ color: COLOURS.eyeRing }),
    rump: new MeshLambertMaterial({ color: COLOURS.rump }),
    beak: new MeshLambertMaterial({ color: COLOURS.beak }),
    covert: new MeshLambertMaterial({ map: covert.map, normalMap: covert.normalMap }),
    secondary: feather(COLOURS.secondary),
    secondaryAlt: feather(shade(COLOURS.secondary, 1.14)),
    primary: feather(COLOURS.primary),
    primaryAlt: feather(shade(COLOURS.primary, 1.22)),
    tail: feather(COLOURS.tail),
    tailAlt: feather(shade(COLOURS.tail, 0.86)),
    tailTip: feather(COLOURS.tailJuvenileTip),
    leg: new MeshLambertMaterial({ color: COLOURS.leg }),
    claw: new MeshLambertMaterial({ color: COLOURS.claw }),
    iris: new MeshLambertMaterial({ color: 0xa2a6a8 }),
    pupil: new MeshLambertMaterial({ color: COLOURS.pupil }),
    textures: [body.map, body.normalMap, head.map, head.normalMap, covert.map, covert.normalMap],
  };
}

export function disposeRigMaterials(m: RigMaterials): void {
  for (const t of m.textures) t.dispose();
  for (const v of Object.values(m)) {
    if (v instanceof MeshLambertMaterial) v.dispose();
  }
}
