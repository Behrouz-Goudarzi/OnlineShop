// Generates the PWA icon set and the Open Graph cover with no external dependency.
// Run with: node scripts/make-icons.mjs
import { deflateSync } from 'node:zlib';
import { mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const outDir = join(root, 'public', 'icons');
mkdirSync(outDir, { recursive: true });

const crcTable = (() => {
  const table = new Int32Array(256);
  for (let n = 0; n < 256; n++) {
    let c = n;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    table[n] = c;
  }
  return table;
})();

function crc32(buffer) {
  let c = -1;
  for (const byte of buffer) c = crcTable[(c ^ byte) & 0xff] ^ (c >>> 8);
  return (c ^ -1) >>> 0;
}

function chunk(type, data) {
  const length = Buffer.alloc(4);
  length.writeUInt32BE(data.length);
  const typeBuffer = Buffer.from(type, 'ascii');
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(Buffer.concat([typeBuffer, data])));
  return Buffer.concat([length, typeBuffer, data, crc]);
}

function encodePng(width, height, rgba) {
  const raw = Buffer.alloc((width * 4 + 1) * height);
  for (let y = 0; y < height; y++) {
    raw[y * (width * 4 + 1)] = 0;
    rgba.copy(raw, y * (width * 4 + 1) + 1, y * width * 4, (y + 1) * width * 4);
  }
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8;
  ihdr[9] = 6;
  return Buffer.concat([
    Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]),
    chunk('IHDR', ihdr),
    chunk('IDAT', deflateSync(raw, { level: 9 })),
    chunk('IEND', Buffer.alloc(0))
  ]);
}

const mix = (a, b, t) => a.map((value, index) => Math.round(value + (b[index] - value) * t));
const CREAM = [246, 243, 236];
const GOLD = [217, 164, 65];
const DEEP = [47, 74, 38];
const BRAND = [77, 124, 58];

/** Ellipse hit test in a rotated frame. */
function inEllipse(x, y, cx, cy, rx, ry, rotation) {
  const dx = x - cx;
  const dy = y - cy;
  const cos = Math.cos(rotation);
  const sin = Math.sin(rotation);
  const u = dx * cos + dy * sin;
  const v = -dx * sin + dy * cos;
  return (u * u) / (rx * rx) + (v * v) / (ry * ry) <= 1;
}

/**
 * A wheat sheaf: one stem with six paired grains and a leaf. Drawn in a unit square so the same
 * painter serves every size and the maskable safe zone.
 */
function paintMark(pixels, width, height, scale, offsetX, offsetY, color) {
  const size = Math.min(width, height) * scale;
  const cx = width / 2 + offsetX;
  const cy = height / 2 + offsetY;
  const put = (x, y, rgb, alpha = 1) => {
    if (x < 0 || y < 0 || x >= width || y >= height) return;
    const index = (y * width + x) * 4;
    pixels[index] = Math.round(pixels[index] * (1 - alpha) + rgb[0] * alpha);
    pixels[index + 1] = Math.round(pixels[index + 1] * (1 - alpha) + rgb[1] * alpha);
    pixels[index + 2] = Math.round(pixels[index + 2] * (1 - alpha) + rgb[2] * alpha);
  };

  // Stem
  for (let y = -0.34; y <= 0.36; y += 0.0015) {
    for (let x = -0.018; x <= 0.018; x += 0.0015) {
      put(Math.round(cx + x * size), Math.round(cy + y * size), color);
    }
  }

  // Grain pairs
  for (let row = 0; row < 4; row++) {
    const y = -0.3 + row * 0.13;
    for (const side of [-1, 1]) {
      for (let t = 0; t <= 1; t += 0.004) {
        const gx = side * (0.05 + t * 0.16);
        const gy = y + t * 0.1;
        for (let dx = -0.045; dx <= 0.045; dx += 0.004) {
          for (let dy = -0.028; dy <= 0.028; dy += 0.004) {
            const px = cx + (gx + dx) * size;
            const py = cy + (gy + dy) * size;
            if (inEllipse(px, py, cx + gx * size, cy + gy * size, 0.05 * size, 0.026 * size, side * 0.5)) {
              put(Math.round(px), Math.round(py), color);
            }
          }
        }
      }
    }
  }

  // Leaf
  for (let y = -0.05; y <= 0.2; y += 0.002) {
    for (let x = 0.02; x <= 0.24; x += 0.002) {
      if (inEllipse(cx + x * size, cy + y * size, cx + 0.13 * size, cy + 0.07 * size, 0.11 * size, 0.035 * size, -0.6)) {
        put(Math.round(cx + x * size), Math.round(cy + y * size), color);
      }
    }
  }
}

function icon(size, { maskable = false, rounded = true } = {}) {
  const pixels = Buffer.alloc(size * size * 4);
  const radius = rounded ? size * 0.22 : 0;

  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const index = (y * size + x) * 4;
      // Rounded square mask
      if (radius > 0) {
        const dx = Math.max(radius - x, 0, x - (size - radius));
        const dy = Math.max(radius - y, 0, y - (size - radius));
        if (dx * dx + dy * dy > radius * radius) {
          pixels[index + 3] = 0;
          continue;
        }
      }
      const t = (x / size) * 0.35 + (y / size) * 0.65;
      const base = mix(BRAND, DEEP, t);
      pixels[index] = base[0];
      pixels[index + 1] = base[1];
      pixels[index + 2] = base[2];
      pixels[index + 3] = 255;
    }
  }

  // Soft halo behind the mark
  const haloRadius = size * (maskable ? 0.3 : 0.34);
  for (let y = 0; y < size; y++) {
    for (let x = 0; x < size; x++) {
      const dx = x - size / 2;
      const dy = y - size / 2;
      const distance = Math.sqrt(dx * dx + dy * dy);
      if (distance <= haloRadius) {
        const index = (y * size + x) * 4;
        const alpha = 0.1 * (1 - distance / haloRadius);
        pixels[index] = Math.round(pixels[index] * (1 - alpha) + CREAM[0] * alpha);
        pixels[index + 1] = Math.round(pixels[index + 1] * (1 - alpha) + CREAM[1] * alpha);
        pixels[index + 2] = Math.round(pixels[index + 2] * (1 - alpha) + CREAM[2] * alpha);
      }
    }
  }

  paintMark(pixels, size, size, maskable ? 0.5 : 0.72, 0, 0, CREAM);
  return encodePng(size, size, pixels);
}

function cover(width, height) {
  const pixels = Buffer.alloc(width * height * 4);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const index = (y * width + x) * 4;
      const t = (x / width) * 0.5 + (y / height) * 0.5;
      const base = mix(BRAND, DEEP, t);
      pixels[index] = base[0];
      pixels[index + 1] = base[1];
      pixels[index + 2] = base[2];
      pixels[index + 3] = 255;
    }
  }
  // Warm glow on the right, matching the storefront accent
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const dx = x - width * 0.78;
      const dy = y - height * 0.4;
      const distance = Math.sqrt(dx * dx + dy * dy);
      const radius = height * 0.55;
      if (distance <= radius) {
        const index = (y * width + x) * 4;
        const alpha = 0.18 * (1 - distance / radius);
        pixels[index] = Math.round(pixels[index] * (1 - alpha) + GOLD[0] * alpha);
        pixels[index + 1] = Math.round(pixels[index + 1] * (1 - alpha) + GOLD[1] * alpha);
        pixels[index + 2] = Math.round(pixels[index + 2] * (1 - alpha) + GOLD[2] * alpha);
      }
    }
  }
  paintMark(pixels, width, height, 0.62, width * 0.26, 0, CREAM);
  return encodePng(width, height, pixels);
}

writeFileSync(join(outDir, 'icon-192.png'), icon(192));
writeFileSync(join(outDir, 'icon-512.png'), icon(512));
writeFileSync(join(outDir, 'icon-maskable-512.png'), icon(512, { maskable: true, rounded: false }));
writeFileSync(join(outDir, 'apple-touch-icon.png'), icon(180, { rounded: false }));
writeFileSync(join(outDir, 'og-cover.png'), cover(1200, 630));

console.log('icons written to public/icons');
