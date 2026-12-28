/** Step 1 of scripts/pad-plumage.mjs: the model's picture coordinates, triangles and places, and its own normal map. */
import * as fs from 'node:fs';
import { readGlb } from '../src/renderer/rig/glb';

const glb = readGlb(new Uint8Array(fs.readFileSync('assets/models/african-grey.glb')));
const out = '.cache/plumage';
fs.mkdirSync(out, { recursive: true });
const write = (name: string, a: Float32Array | Uint32Array): void => fs.writeFileSync(`${out}/${name}`, Buffer.from(a.buffer, a.byteOffset, a.byteLength));
write('uv.bin', Float32Array.from(glb.uv));
write('ix.bin', Uint32Array.from(glb.index));
write('pos.bin', Float32Array.from(glb.position));
if (glb.normalMap) fs.writeFileSync(`${out}/normal.jpg`, glb.normalMap.bytes);
