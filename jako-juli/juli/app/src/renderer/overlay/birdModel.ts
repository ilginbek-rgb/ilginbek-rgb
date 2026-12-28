/**
 * Loads the bird model and the photographs of the furniture's materials that ship with the app.
 * The files are bundled into the script (no network, no file access at run time).
 *
 * Mesh: "African Grey Parrot" from Mint (mint.gg), CC0 1.0. The plumage texture, the feather
 * atlas and the baked flight body were made for the same mesh in the Jako project and are used
 * here with its support (see assets/KAYNAKLAR.md). The plumage picture and the model's own normal
 * map are used with every piece continued past its edge: where the skin of the neck is stretched,
 * the filler between the pieces showed as white and black scratches (22 December 2026).
 */
import { DoubleSide, MeshStandardMaterial, SRGBColorSpace, Texture } from 'three';
import bakedBytes from '../../../assets/models/african-grey-baked.bin';
import modelBytes from '../../../assets/models/african-grey.glb';
import barkBytes from '../../../assets/textures/bark.jpg';
import bowlSteelBytes from '../../../assets/textures/bowl-steel.jpg';
import droppingsBytes from '../../../assets/textures/droppings.png';
import featherBytes from '../../../assets/textures/flight-feathers.jpg';
import footSkinBytes from '../../../assets/textures/foot-skin.jpg';
import pelletBytes from '../../../assets/textures/pellets.jpg';
import plumageNormalBytes from '../../../assets/textures/plumage-normal.jpg';
import plumageBytes from '../../../assets/textures/plumage.jpg';
import steelBytes from '../../../assets/textures/steel.jpg';
import waterBytes from '../../../assets/textures/water.jpg';
import type { SkinSource } from '../rig';
import type { FurniturePhotos } from './props';
import { readGlb } from '../rig/glb';
import { buildSkinGeometry, readBakedBody } from '../rig/modelSkin';

async function texture(bytes: Uint8Array, mime: string, srgb: boolean): Promise<Texture> {
  const bitmap = await createImageBitmap(new Blob([bytes as BlobPart], { type: mime }), { premultiplyAlpha: 'none', colorSpaceConversion: 'none' });
  const t = new Texture(bitmap);
  // glTF texture coordinates start at the top left; an ImageBitmap is uploaded as it is.
  t.flipY = false;
  if (srgb) t.colorSpace = SRGBColorSpace;
  t.anisotropy = 4;
  t.needsUpdate = true;
  return t;
}

/**
 * Photographs for the furniture: bark ("Bark Brown 02", Poly Haven, CC0), and the pictures the
 * Jako project made for its own dishes, pellets, water and droppings (see assets/KAYNAKLAR.md).
 */
export async function loadFurniturePhotos(): Promise<FurniturePhotos> {
  const [bark, pellets, water, steel, bowlSteel, droppings] = await Promise.all([
    texture(barkBytes, 'image/jpeg', true),
    texture(pelletBytes, 'image/jpeg', true),
    texture(waterBytes, 'image/jpeg', true),
    texture(steelBytes, 'image/jpeg', true),
    texture(bowlSteelBytes, 'image/jpeg', true),
    texture(droppingsBytes, 'image/png', true),
  ]);
  return { bark, pellets, water, steel, bowlSteel, droppings };
}

export async function loadBirdSkin(): Promise<SkinSource> {
  const glb = readGlb(modelBytes);
  const { geometry } = buildSkinGeometry(glb, readBakedBody(bakedBytes));
  const [map, normalMap, featherMap, legSkin] = await Promise.all([
    texture(plumageBytes, 'image/jpeg', true),
    texture(plumageNormalBytes, 'image/jpeg', false),
    texture(featherBytes, 'image/jpeg', true),
    texture(footSkinBytes, 'image/jpeg', true),
  ]);
  // Cutting the dowel and the feet away leaves the body open underneath: draw both sides.
  const material = new MeshStandardMaterial({ map, normalMap, roughness: 0.82, metalness: 0, side: DoubleSide });
  const feathers = new MeshStandardMaterial({ map: featherMap, roughness: 0.72, metalness: 0, side: DoubleSide });
  return {
    geometry,
    material,
    feathers,
    legSkin,
    dispose: () => {
      legSkin.dispose();
      geometry.dispose();
      material.dispose();
      feathers.dispose();
      map.dispose();
      normalMap.dispose();
      featherMap.dispose();
    },
  };
}
