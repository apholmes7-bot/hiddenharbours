'use strict';
/* Small helpers shared by the bake, the checks and the review sheets: PNG in and out (the repository's own, plus 16-bit grey), a plain
   canvas and a 3 x 5 pixel letter face for labels. */
const fs = require('fs'), path = require('path'), zlib = require('zlib');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const PNG = require(path.join(ROOT, 'tools/flat-tones/png.cjs'));
function readPng(file) {
  const b = fs.readFileSync(file); if (b[0] !== 137) throw new Error(`${file} is a Git LFS pointer: git lfs pull --include "${path.relative(ROOT, file)}"`);
  return PNG.decode(b);
}
function readGrey16(file) {                                      // 16-bit greyscale, not interlaced
  const buf = fs.readFileSync(file); if (buf[0] !== 137) throw new Error(`${file} is a Git LFS pointer: git lfs pull --include "${path.relative(ROOT, file)}"`);
  let p = 8, w = 0, h = 0; const idat = [];
  while (p < buf.length) { const len = buf.readUInt32BE(p), t = buf.toString('ascii', p + 4, p + 8), d = buf.subarray(p + 8, p + 8 + len); p += 12 + len;
    if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); if (d[8] !== 16 || d[9] !== 0 || d[12]) throw new Error('not 16-bit grey'); } else if (t === 'IDAT') idat.push(d); }
  const raw = zlib.inflateSync(Buffer.concat(idat)), bpl = w * 2, px = Buffer.alloc(bpl * h);
  for (let y = 0; y < h; y++) { const f = raw[y * (bpl + 1)];
    for (let x = 0; x < bpl; x++) { const o = y * bpl + x, a = x > 1 ? px[o - 2] : 0, b = y ? px[o - bpl] : 0, c = x > 1 && y ? px[o - bpl - 2] : 0; let v = raw[y * (bpl + 1) + 1 + x];
      if (f === 1) v += a; else if (f === 2) v += b; else if (f === 3) v += (a + b) >> 1;
      else if (f === 4) { const q = a + b - c, pa = Math.abs(q - a), pb = Math.abs(q - b), pc = Math.abs(q - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      px[o] = v & 255; } }
  const out = new Uint16Array(w * h); for (let i = 0; i < w * h; i++) out[i] = px.readUInt16BE(i * 2);
  return { w, h, v: out };
}
const writePng = (file, im) => { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, PNG.encode(im.w, im.h, im.rgba)); };
const hex = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const image = (w, h, bg) => { const im = { w, h, rgba: new Uint8ClampedArray(w * h * 4) }; if (bg) rect(im, 0, 0, w, h, bg); return im; };
function rect(im, x, y, w, h, c) { const [r, g, b] = typeof c === 'string' ? hex(c) : c;
  for (let j = Math.max(0, y); j < Math.min(im.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(im.w, x + w); i++) { const o = (j * im.w + i) * 4; im.rgba[o] = r; im.rgba[o + 1] = g; im.rgba[o + 2] = b; im.rgba[o + 3] = 255; } }
/* draw src (or a part of it) on dst, each pixel s x s; alpha blends in plain colour, or in linear light with o.linear */
const LIN = new Float64Array(256); for (let i = 0; i < 256; i++) { const c = i / 255; LIN[i] = c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); }
const unlin = (v) => Math.round(255 * (v <= 0.0031308 ? v * 12.92 : 1.055 * Math.pow(v, 1 / 2.4) - 0.055));
function blit(dst, src, x, y, s, o) {
  o = o || {}; s = s || 1; const sx = o.sx || 0, sy = o.sy || 0, w = o.sw || src.w, h = o.sh || src.h;
  for (let j = 0; j < h * s; j++) for (let i = 0; i < w * s; i++) {
    const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= dst.w || Y >= dst.h) continue;
    const a = ((sy + ((j / s) | 0)) * src.w + sx + ((i / s) | 0)) * 4, al = src.rgba[a + 3] / 255; if (!al) continue; const d = (Y * dst.w + X) * 4;
    for (let k = 0; k < 3; k++) dst.rgba[d + k] = al === 1 ? (o.solid ? o.solid[k] : src.rgba[a + k]) : o.linear ? unlin(LIN[dst.rgba[d + k]] * (1 - al) + LIN[src.rgba[a + k]] * al) : dst.rgba[d + k] * (1 - al) + src.rgba[a + k] * al;
    dst.rgba[d + 3] = 255; }
}
const GLYPHS = { a: '757755', b: '656560', c: '744470', d: '655560', e: '746470', f: '746440', g: '745570', h: '557550', i: '722270', j: '111570', k: '556550', l: '444470', m: '577550', n: '655550', o: '755570', p: '757440', q: '755710', r: '756550', s: '747170', t: '722220', u: '555570', v: '555520', w: '557750', x: '552550', y: '557220', z: '712470',
  0: '755570', 1: '262270', 2: '717470', 3: '717170', 4: '557110', 5: '747170', 6: '747570', 7: '711220', 8: '757570', 9: '757170', '.': '000020', ',': '000024', '-': '007000', '+': '027200', '/': '112440', ':': '020200', '(': '244420', ')': '211120', '%': '512450', "'": '220000', '=': '070700' };
GLYPHS.a = '757550';
function text(im, x, y, str, c, s) { s = s || 1; let X = x;
  for (const ch of String(str).toLowerCase()) { const g = GLYPHS[ch]; if (g) for (let r = 0; r < 5; r++) for (let q = 0; q < 3; q++) if (+g[r] & (4 >> q)) rect(im, X + q * s, y + r * s, s, s, c); X += 4 * s; } return X; }
const cell = (sheet, W, H, r, c) => { const o = image(W, H); for (let y = 0; y < H; y++) o.rgba.set(sheet.rgba.subarray(((r * H + y) * sheet.w + c * W) * 4, ((r * H + y) * sheet.w + (c + 1) * W) * 4), y * W * 4); return o; };
function bounds(im, x0, y0, w, h) { x0 = x0 || 0; y0 = y0 || 0; w = w || im.w; h = h || im.h; let a = 1e9, b = 1e9, c = -1, d = -1;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (im.rgba[((y0 + y) * im.w + x0 + x) * 4 + 3]) { a = Math.min(a, x); c = Math.max(c, x); b = Math.min(b, y); d = Math.max(d, y); }
  return c < 0 ? null : { x0: a, y0: b, x1: c, y1: d, w: c - a + 1, h: d - b + 1 }; }
module.exports = { KIT, ROOT, PNG, readPng, readGrey16, writePng, hex, image, rect, blit, text, cell, bounds, LIN, unlin };
