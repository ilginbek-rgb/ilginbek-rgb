/**
 * Tray and window icon drawn in code (no binary asset files): a small grey parrot head with a
 * pale face patch, a dark beak and a red tail wedge, encoded as PNG with node:zlib.
 * No Electron import, so the encoder is unit testable.
 */
import { deflateSync } from 'node:zlib';

const CRC_TABLE = (() => {
  const t = new Uint32Array(256);
  for (let n = 0; n < 256; n++) {
    let c = n;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    t[n] = c >>> 0;
  }
  return t;
})();

export function crc32(buf: Uint8Array): number {
  let c = 0xffffffff;
  for (const b of buf) c = (CRC_TABLE[(c ^ b) & 0xff] as number) ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}

function chunk(type: string, data: Uint8Array): Buffer {
  const len = Buffer.alloc(4);
  len.writeUInt32BE(data.length);
  const td = Buffer.concat([Buffer.from(type, 'ascii'), Buffer.from(data)]);
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(td));
  return Buffer.concat([len, td, crc]);
}

/** Encodes straight (non-premultiplied) RGBA pixels as an 8-bit RGBA PNG. */
export function encodePng(width: number, height: number, rgba: Uint8Array): Buffer {
  if (rgba.length !== width * height * 4) throw new Error('encodePng: buffer size mismatch');
  const raw = Buffer.alloc((width * 4 + 1) * height);
  for (let y = 0; y < height; y++) {
    raw[y * (width * 4 + 1)] = 0; // filter: none
    Buffer.from(rgba.buffer, rgba.byteOffset + y * width * 4, width * 4).copy(raw, y * (width * 4 + 1) + 1);
  }
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8; // bit depth
  ihdr[9] = 6; // colour type RGBA
  const sig = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
  return Buffer.concat([sig, chunk('IHDR', ihdr), chunk('IDAT', deflateSync(raw)), chunk('IEND', new Uint8Array(0))]);
}

type RGBA = [number, number, number, number];

/** Draws the parrot icon at `size` x `size` pixels (straight RGBA). */
export function drawParrotIcon(size: number): Uint8Array {
  const px = new Uint8Array(size * size * 4);
  const s = size / 32;
  const put = (x: number, y: number, c: RGBA): void => {
    const i = (y * size + x) * 4;
    px[i] = c[0];
    px[i + 1] = c[1];
    px[i + 2] = c[2];
    px[i + 3] = c[3];
  };
  const inCircle = (x: number, y: number, cx: number, cy: number, r: number): boolean => (x - cx) ** 2 + (y - cy) ** 2 <= r * r;
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const fx = (x + 0.5) / s;
      const fy = (y + 0.5) / s;
      // Red tail wedge, bottom right.
      if (fx > 18 && fy > 20 && fx - 18 + (fy - 20) < 13 && fx < 31 && fy < 31) put(x, y, [204, 32, 40, 255]);
      // Head and body: grey disc with a darker rim.
      if (inCircle(fx, fy, 14, 14, 12)) put(x, y, inCircle(fx, fy, 14, 14, 10.8) ? [150, 154, 160, 255] : [92, 96, 102, 255]);
      // Pale face patch, eye, beak.
      if (inCircle(fx, fy, 9.5, 12, 4.6)) put(x, y, [236, 236, 232, 255]);
      if (inCircle(fx, fy, 9.5, 12, 1.8)) put(x, y, [250, 236, 160, 255]);
      if (inCircle(fx, fy, 9.5, 12, 0.9)) put(x, y, [20, 20, 20, 255]);
      if (fx < 6.5 && fx > 1.5 && fy > 13 && fy < 20 && inCircle(fx, fy, 6.5, 16, 4.2)) put(x, y, [28, 28, 30, 255]);
    }
  }
  return px;
}

/** PNG bytes of the parrot icon. */
export function parrotIconPng(size: number): Buffer {
  return encodePng(size, size, drawParrotIcon(size));
}
