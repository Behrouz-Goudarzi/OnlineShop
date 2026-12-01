// Render the existing admin store mark to the PNG sizes needed by installed browsers and iOS.
// Run with: npm run icons
import { deflateSync } from 'node:zlib';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const out = join(root, 'public', 'icons');
mkdirSync(out, { recursive: true });

const crcTable = new Uint32Array(256);
for (let n = 0; n < 256; n++) {
  let value = n;
  for (let bit = 0; bit < 8; bit++) value = value & 1 ? 0xedb88320 ^ (value >>> 1) : value >>> 1;
  crcTable[n] = value >>> 0;
}

function crc32(bytes) {
  let crc = 0xffffffff;
  for (const byte of bytes) crc = crcTable[(crc ^ byte) & 255] ^ (crc >>> 8);
  return (crc ^ 0xffffffff) >>> 0;
}

function chunk(type, data) {
  const name = Buffer.from(type, 'ascii');
  const length = Buffer.alloc(4); length.writeUInt32BE(data.length);
  const checksum = Buffer.alloc(4); checksum.writeUInt32BE(crc32(Buffer.concat([name, data])));
  return Buffer.concat([length, name, data, checksum]);
}

function insidePolygon(x, y, points) {
  let inside = false;
  for (let i = 0, j = points.length - 1; i < points.length; j = i++) {
    const [xi, yi] = points[i]; const [xj, yj] = points[j];
    if ((yi > y) !== (yj > y) && x < ((xj - xi) * (y - yi)) / (yj - yi) + xi) inside = !inside;
  }
  return inside;
}

function render(size, { square = false, maskable = false } = {}) {
  const rgba = Buffer.alloc(size * size * 4);
  const teal = [15, 118, 110, 255]; const white = [255, 255, 255, 255];
  const scale = size / 512; const radius = square ? 0 : 112 * scale;
  for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
    const dx = Math.max(radius - x, 0, x - (size - radius));
    const dy = Math.max(radius - y, 0, y - (size - radius));
    if (!radius || dx * dx + dy * dy <= radius * radius) {
      const at = (y * size + x) * 4;
      rgba[at] = teal[0]; rgba[at + 1] = teal[1]; rgba[at + 2] = teal[2]; rgba[at + 3] = 255;
    }
  }

  // Same simplified store counter geometry as public/icons/admin.svg, centered in the maskable safe zone.
  const factor = (maskable ? 0.8 : 1) * scale;
  const point = ([x, y]) => [size / 2 + (x - 256) * factor, size / 2 + (y - 256) * factor];
  const roof = [[256,74],[86,160],[86,201],[426,201],[426,160],[256,74]].map(point);
  const minX = Math.max(0, Math.floor(Math.min(...roof.map(([x]) => x))));
  const maxX = Math.min(size, Math.ceil(Math.max(...roof.map(([x]) => x))));
  const minY = Math.max(0, Math.floor(Math.min(...roof.map(([, y]) => y))));
  const maxY = Math.min(size, Math.ceil(Math.max(...roof.map(([, y]) => y))));
  for (let y = minY; y < maxY; y++) for (let x = minX; x < maxX; x++) {
    if (insidePolygon(x + 0.5, y + 0.5, roof)) {
      const at = (Math.floor(y) * size + Math.floor(x)) * 4;
      rgba[at] = white[0]; rgba[at + 1] = white[1]; rgba[at + 2] = white[2]; rgba[at + 3] = 255;
    }
  }
  const rects = [[96,374,416,426],[128,231,178,374],[231,231,281,374],[334,231,384,374]];
  for (const [left, top, right, bottom] of rects) {
    const [x1, y1] = point([left, top]); const [x2, y2] = point([right, bottom]);
    for (let y = Math.max(0, Math.floor(y1)); y < Math.min(size, Math.ceil(y2)); y++)
      for (let x = Math.max(0, Math.floor(x1)); x < Math.min(size, Math.ceil(x2)); x++) {
        const at = (y * size + x) * 4;
        rgba[at] = 255; rgba[at + 1] = 255; rgba[at + 2] = 255; rgba[at + 3] = 255;
      }
  }

  const raw = Buffer.alloc((size * 4 + 1) * size);
  for (let y = 0; y < size; y++) rgba.copy(raw, y * (size * 4 + 1) + 1, y * size * 4, (y + 1) * size * 4);
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(size, 0); ihdr.writeUInt32BE(size, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([
    Buffer.from([137,80,78,71,13,10,26,10]), chunk('IHDR', ihdr),
    chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))
  ]);
}

writeFileSync(join(out, 'icon-192.png'), render(192));
writeFileSync(join(out, 'icon-512.png'), render(512));
writeFileSync(join(out, 'icon-maskable-512.png'), render(512, { square: true, maskable: true }));
writeFileSync(join(out, 'apple-touch-icon.png'), render(180, { square: true }));
writeFileSync(join(out, 'favicon.png'), render(32));
console.log('Admin PWA icons written to public/icons');
