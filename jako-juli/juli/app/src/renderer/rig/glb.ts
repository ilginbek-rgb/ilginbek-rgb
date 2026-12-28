/**
 * Minimal reader for the one kind of GLB the bird model is: a single mesh with positions,
 * normals, one UV set, an index and embedded images. Pure (no DOM, no three.js), so the same
 * code runs in the renderer and in the unit tests. The images stay as encoded bytes; decoding
 * them is the renderer's job.
 */

export interface GlbImage {
  mime: string;
  bytes: Uint8Array;
}

export interface GlbMesh {
  position: Float32Array;
  normal: Float32Array;
  uv: Float32Array;
  index: Uint32Array;
  /** Base colour (sRGB). */
  colour: GlbImage | null;
  /** Occlusion (R), roughness (G), metalness (B). */
  orm: GlbImage | null;
  normalMap: GlbImage | null;
}

interface Json {
  accessors: Array<{ bufferView: number; byteOffset?: number; componentType: number; count: number; type: string }>;
  bufferViews: Array<{ byteOffset?: number; byteLength: number; byteStride?: number }>;
  meshes: Array<{ primitives: Array<{ attributes: Record<string, number>; indices?: number; material?: number }> }>;
  materials?: Array<{
    pbrMetallicRoughness?: { baseColorTexture?: { index: number }; metallicRoughnessTexture?: { index: number } };
    normalTexture?: { index: number };
  }>;
  textures?: Array<{ source?: number }>;
  images?: Array<{ bufferView?: number; mimeType?: string }>;
}

const MAGIC = 0x46546c67;
const CHUNK_JSON = 0x4e4f534a;
const CHUNK_BIN = 0x004e4942;
const WIDTH: Record<string, number> = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 };

export function readGlb(file: Uint8Array): GlbMesh {
  const view = new DataView(file.buffer, file.byteOffset, file.byteLength);
  if (file.byteLength < 20 || view.getUint32(0, true) !== MAGIC) throw new Error('not a GLB file');
  if (view.getUint32(4, true) !== 2) throw new Error('unsupported glTF version');
  let json: Json | null = null;
  let bin: Uint8Array | null = null;
  for (let at = 12; at + 8 <= file.byteLength; ) {
    const length = view.getUint32(at, true);
    const type = view.getUint32(at + 4, true);
    const body = file.subarray(at + 8, at + 8 + length);
    if (type === CHUNK_JSON) json = JSON.parse(new TextDecoder().decode(body)) as Json;
    else if (type === CHUNK_BIN) bin = body;
    at += 8 + length;
  }
  if (!json || !bin) throw new Error('GLB without a JSON or a binary chunk');
  const doc = json;
  const data = bin;

  const read = (index: number | undefined): { values: number[]; width: number } => {
    const acc = index === undefined ? undefined : doc.accessors[index];
    const bv = acc ? doc.bufferViews[acc.bufferView] : undefined;
    if (!acc || !bv) throw new Error('GLB accessor missing');
    const width = WIDTH[acc.type] ?? 1;
    const size = acc.componentType === 5126 || acc.componentType === 5125 ? 4 : acc.componentType === 5123 ? 2 : 1;
    const stride = bv.byteStride ?? width * size;
    const start = (bv.byteOffset ?? 0) + (acc.byteOffset ?? 0);
    const dv = new DataView(data.buffer, data.byteOffset + start);
    const values = new Array<number>(acc.count * width);
    for (let i = 0; i < acc.count; i++) {
      for (let k = 0; k < width; k++) {
        const o = i * stride + k * size;
        values[i * width + k] =
          acc.componentType === 5126 ? dv.getFloat32(o, true) : acc.componentType === 5125 ? dv.getUint32(o, true) : acc.componentType === 5123 ? dv.getUint16(o, true) : dv.getUint8(o);
      }
    }
    return { values, width };
  };

  const prim = doc.meshes[0]?.primitives[0];
  if (!prim) throw new Error('GLB without a mesh');
  const position = Float32Array.from(read(prim.attributes['POSITION']).values);
  const normal = Float32Array.from(read(prim.attributes['NORMAL']).values);
  const uv = Float32Array.from(read(prim.attributes['TEXCOORD_0']).values);
  const index = prim.indices === undefined ? Uint32Array.from({ length: position.length / 3 }, (_, i) => i) : Uint32Array.from(read(prim.indices).values);

  const image = (texture: { index: number } | undefined): GlbImage | null => {
    const source = texture ? doc.textures?.[texture.index]?.source : undefined;
    const img = source === undefined ? undefined : doc.images?.[source];
    const bv = img?.bufferView === undefined ? undefined : doc.bufferViews[img.bufferView];
    if (!img || !bv) return null;
    const start = bv.byteOffset ?? 0;
    return { mime: img.mimeType ?? 'image/jpeg', bytes: data.subarray(start, start + bv.byteLength) };
  };
  const material = prim.material === undefined ? undefined : doc.materials?.[prim.material];
  return {
    position,
    normal,
    uv,
    index,
    colour: image(material?.pbrMetallicRoughness?.baseColorTexture),
    orm: image(material?.pbrMetallicRoughness?.metallicRoughnessTexture),
    normalMap: image(material?.normalTexture),
  };
}
