/* coast-11: PNG in and out and a few drawing helpers for the bake, the checks and the review sheets.
   Node's own zlib only, no packages. An image is {w, h, d}: d is RGBA bytes, rows top down, straight alpha. */
'use strict';
const fs = require('fs'), zlib = require('zlib');

const CRC = new Uint32Array(256);
for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? (0xedb88320 ^ (c >>> 1)) >>> 0 : c >>> 1; CRC[n] = c; }
function crc32(buf) { let c = 0xffffffff; for (let i = 0; i < buf.length; i++) c = (CRC[(c ^ buf[i]) & 255] ^ (c >>> 8)) >>> 0; return (c ^ 0xffffffff) >>> 0; }
function chunk(type, data) {
  const head = Buffer.alloc(4), tail = Buffer.alloc(4), td = Buffer.concat([Buffer.from(type, 'ascii'), data]);
  head.writeUInt32BE(data.length); tail.writeUInt32BE(crc32(td)); return Buffer.concat([head, td, tail]);
}
/* 8-bit RGBA; row filter 0 or Up, whichever packs smaller, so the bytes depend on the pixels alone */
function encode(im) {
  const { w, h, d } = im, row = w * 4 + 1, src = Buffer.from(d.buffer, d.byteOffset, d.byteLength);
  const a = Buffer.alloc(row * h), b = Buffer.alloc(row * h);
  for (let y = 0; y < h; y++) {
    src.copy(a, y * row + 1, y * w * 4, (y + 1) * w * 4);
    b[y * row] = 2;
    for (let x = 0; x < w * 4; x++) b[y * row + 1 + x] = (src[y * w * 4 + x] - (y ? src[(y - 1) * w * 4 + x] : 0)) & 255;
  }
  const za = zlib.deflateSync(a, { level: 9 }), zb = zlib.deflateSync(b, { level: 9 });
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', za.length <= zb.length ? za : zb), chunk('IEND', Buffer.alloc(0))]);
}
function decode(buf) {
  if (buf.slice(0, 40).toString('latin1').startsWith('version https://git-lfs')) throw new Error('a Git LFS pointer, not a picture: run git lfs pull for it first');
  let p = 8, w = 0, h = 0, bits = 0, ct = 0, plte = null, trns = null; const id = [];
  while (p < buf.length) {
    const len = buf.readUInt32BE(p), type = buf.toString('ascii', p + 4, p + 8), data = buf.slice(p + 8, p + 8 + len);
    if (type === 'IHDR') { w = data.readUInt32BE(0); h = data.readUInt32BE(4); bits = data[8]; ct = data[9]; if (data[12]) throw new Error('interlaced PNG'); }
    else if (type === 'PLTE') plte = data; else if (type === 'tRNS') trns = data; else if (type === 'IDAT') id.push(data);
    p += 12 + len;
  }
  const nc = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[ct], raw = zlib.inflateSync(Buffer.concat(id));
  if (bits !== 8 && !(ct === 3 || ct === 0) || bits === 16 && ct) throw new Error('PNG depth ' + bits);
  const bpp = Math.max(1, (nc * bits) >> 3), stride = Math.ceil(w * nc * bits / 8), out = new Uint8ClampedArray(w * h * 4);
  let prev = new Uint8Array(stride), cur = new Uint8Array(stride), q = 0;
  for (let y = 0; y < h; y++) {
    const f = raw[q++];
    for (let x = 0; x < stride; x++) {
      const v = raw[q++], a = x >= bpp ? cur[x - bpp] : 0, b = prev[x], c = x >= bpp ? prev[x - bpp] : 0;
      let r = v;
      if (f === 1) r += a; else if (f === 2) r += b; else if (f === 3) r += (a + b) >> 1;
      else if (f === 4) { const pp = a + b - c, pa = Math.abs(pp - a), pb = Math.abs(pp - b), pc = Math.abs(pp - c); r += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      cur[x] = r & 255;
    }
    for (let x = 0; x < w; x++) {
      const o = (y * w + x) * 4;
      if (bits === 16) { out[o] = cur[x * 2]; out[o + 1] = cur[x * 2 + 1]; out[o + 3] = 255; continue; }        /* 16-bit grey: high byte in red, low byte in green */
      const s = (k) => bits === 8 ? cur[x * nc + k] : (cur[(x * bits) >> 3] >> (8 - bits - ((x * bits) & 7))) & ((1 << bits) - 1);
      if (ct === 6) { out[o] = s(0); out[o + 1] = s(1); out[o + 2] = s(2); out[o + 3] = s(3); }
      else if (ct === 2) { out[o] = s(0); out[o + 1] = s(1); out[o + 2] = s(2); out[o + 3] = 255; }
      else if (ct === 3) { const i = s(0); out[o] = plte[i * 3]; out[o + 1] = plte[i * 3 + 1]; out[o + 2] = plte[i * 3 + 2]; out[o + 3] = trns && i < trns.length ? trns[i] : 255; }
      else { const g = bits === 8 ? s(0) : s(0) * 255 / ((1 << bits) - 1); out[o] = out[o + 1] = out[o + 2] = g; out[o + 3] = ct === 4 ? s(1) : 255; }
    }
    [prev, cur] = [cur, prev];
  }
  return { w, h, d: out };
}
const read = (f) => decode(fs.readFileSync(f));
const write = (f, im) => fs.writeFileSync(f, encode(im));

const image = (w, h, hex) => {
  const im = { w, h, d: new Uint8ClampedArray(w * h * 4) };
  if (hex) { const c = rgb(hex); for (let i = 0; i < w * h; i++) { im.d[i * 4] = c[0]; im.d[i * 4 + 1] = c[1]; im.d[i * 4 + 2] = c[2]; im.d[i * 4 + 3] = 255; } }
  return im;
};
const rgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const wrapRgba = (d, w, h) => ({ w, h, d: d instanceof Uint8ClampedArray ? d : new Uint8ClampedArray(d.buffer, d.byteOffset, d.byteLength) });
/* src over dst, with o = {sx, sy, w, h, z (whole number zoom), flip} */
function blit(dst, src, x0, y0, o) {
  o = o || {}; const sx = o.sx || 0, sy = o.sy || 0, w = o.w || src.w - sx, h = o.h || src.h - sy, z = o.z || 1;
  for (let y = 0; y < h * z; y++) for (let x = 0; x < w * z; x++) {
    const X = x0 + x, Y = y0 + y; if (X < 0 || Y < 0 || X >= dst.w || Y >= dst.h) continue;
    const ux = (x / z) | 0, i = (((sy + ((y / z) | 0)) % src.h) * src.w + ((sx + (o.flip ? w - 1 - ux : ux)) % src.w)) * 4, a = src.d[i + 3]; if (!a) continue;
    const j = (Y * dst.w + X) * 4, k = a / 255, b = dst.d[j + 3] / 255 * (1 - k);
    for (let c = 0; c < 3; c++) dst.d[j + c] = (src.d[i + c] * k + dst.d[j + c] * b) / (k + b);
    dst.d[j + 3] = (k + b) * 255;
  }
  return dst;
}
const crop = (im, x, y, w, h) => blit(image(w, h), im, 0, 0, { sx: x, sy: y, w, h });
const zoom = (im, z) => blit(image(im.w * z, im.h * z), im, 0, 0, { z });

/* a 3 x 5 letter set for the labels on the sheets */
const FONT = { A: '757555', B: '656556', C: '344443', D: '655556', E: '746447', F: '746444', G: '345553', H: '557555', I: '722227', J: '111153', K: '556655', L: '444447', M: '577555', N: '655555', O: '755557', P: '757444', Q: '755573', R: '656655', S: '342116', T: '722222', U: '555557', V: '555552', W: '555775', X: '552255', Y: '552222', Z: '712447',
  0: '755557', 1: '262227', 2: '616447', 3: '616117', 4: '557111', 5: '746117', 6: '347557', 7: '711222', 8: '757557', 9: '757117', '.': '000002', ',': '000024', '-': '007000', '/': '112244', ':': '020020', '(': '244442', ')': '211112', '%': '512245', '+': '027200', '=': '070700', ' ': '000000', '>': '421124', '#': '575757', "'": '220000', '*': '052500', '&': '252577' };
function text(im, s, x, y, hex, z) {
  const c = rgb(hex || '#e8e2d2'); z = z || 2; let X = x;
  for (const ch of String(s).toUpperCase()) {
    const g = FONT[ch] || FONT[' '];
    for (let r = 0; r < 6; r++) for (let b = 0; b < 3; b++) if ((+g[r] >> (2 - b)) & 1)
      for (let dy = 0; dy < z; dy++) for (let dx = 0; dx < z; dx++) {
        const px = X + b * z + dx, py = y + r * z + dy; if (px < 0 || py < 0 || px >= im.w || py >= im.h) continue;
        const j = (py * im.w + px) * 4; im.d[j] = c[0]; im.d[j + 1] = c[1]; im.d[j + 2] = c[2]; im.d[j + 3] = 255;
      }
    X += 4 * z;
  }
  return X;
}
module.exports = { encode, decode, read, write, image, rgb, wrapRgba, blit, crop, zoom, text, crc32 };
