'use strict';
/* Shared by the checks and the proof sheets: PNG in and out, a pixel canvas, a small label font, the game's plant
   light (a Node twin of HiddenHarboursPlant.shader's level), a sky grade and a simple stand-in for the water.
   Node 18+, built-in modules only. Nothing here is part of the rig. */
const fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.join(__dirname, '..'), RIGS = path.join(KIT, '..'), REPO = path.join(KIT, '..', '..', '..', '..');

// ---- PNG ------------------------------------------------------------------------------------------------------
const crcTable = Array.from({ length: 256 }, (_, i) => { let c = i; for (let k = 0; k < 8; k++) c = (c & 1) ? 0xedb88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
const crc32 = (b) => { let c = 0xffffffff; for (const x of b) c = crcTable[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
function chunk(type, data) {
  const body = Buffer.concat([Buffer.from(type), data]), out = Buffer.alloc(body.length + 8);
  out.writeUInt32BE(data.length); body.copy(out, 4); out.writeUInt32BE(crc32(body), body.length + 4); return out;
}
function png(w, h, rgba) {
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  const rows = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(rows, y * (w * 4 + 1) + 1);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(rows, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
function readPng(file) {
  const b = fs.readFileSync(file);
  if (b.length < 200 && b.toString('utf8', 0, 7) === 'version') return null;       // an LFS pointer, not a picture
  let p = 8, w = 0, h = 0, type = 0, depth = 8, plte = null, trns = null; const idat = [];
  while (p < b.length) {
    const n = b.readUInt32BE(p), t = b.toString('latin1', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + n); p += n + 12;
    if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); depth = d[8]; type = d[9]; if (d[12]) throw Error('interlaced PNG ' + file); }
    else if (t === 'PLTE') plte = d; else if (t === 'tRNS') trns = d; else if (t === 'IDAT') idat.push(d);
  }
  const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[type], bpp = Math.max(1, ch * depth / 8), stride = Math.ceil(w * ch * depth / 8), raw = zlib.inflateSync(Buffer.concat(idat));
  const px = Buffer.alloc(stride * h);
  for (let y = 0; y < h; y++) {
    const f = raw[y * (stride + 1)];
    for (let x = 0; x < stride; x++) {
      const a = x >= bpp ? px[y * stride + x - bpp] : 0, u = y ? px[(y - 1) * stride + x] : 0, c = y && x >= bpp ? px[(y - 1) * stride + x - bpp] : 0;
      let v = raw[y * (stride + 1) + 1 + x];
      if (f === 1) v += a; else if (f === 2) v += u; else if (f === 3) v += (a + u) >> 1;
      else if (f === 4) { const q = a + u - c, pa = Math.abs(q - a), pb = Math.abs(q - u), pc = Math.abs(q - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? u : c; }
      px[y * stride + x] = v & 255;
    }
  }
  const out = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const o = (y * w + x) * 4; let r, g, bl, a = 255;
    if (type === 3) { const bit = depth === 8 ? px[y * stride + x] : (px[y * stride + (x * depth >> 3)] >> (8 - depth - (x * depth & 7))) & ((1 << depth) - 1); r = plte[bit * 3]; g = plte[bit * 3 + 1]; bl = plte[bit * 3 + 2]; if (trns && bit < trns.length) a = trns[bit]; }
    else { const i = y * stride + x * ch * depth / 8; r = px[i]; g = ch > 2 ? px[i + depth / 8] : r; bl = ch > 2 ? px[i + depth / 4] : r; if (ch === 4) a = px[i + 3 * depth / 8]; else if (ch === 2) a = px[i + depth / 8]; }
    out[o] = r; out[o + 1] = g; out[o + 2] = bl; out[o + 3] = a;
  }
  return { w, h, rgba: out };
}

// ---- a pixel canvas -------------------------------------------------------------------------------------------
const h2r = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];
const FONT = {};
('A:69f99 B:e9e9e C:78887 D:e999e E:f8e8f F:f8e88 G:78b97 H:99f99 I:e444e J:3119 6 K:9aca9 L:8888f M:9ff99 N:9db99 O:69996 P:e9e88 Q:699a5 R:e9ea9 S:7861e T:e4444 U:99996 V:99952 W:99ff9 X:99699 Y:aa444 Z:f124f ' +
 '0:69996 1:4c44e 2:e124f 3:e161e 4:99f11 5:f8e1e 6:68e96 7:f1244 8:69696 9:69716 .:00004 ,:00048 -:00e00 +:04e40 /:11248 |:44444 (:24442 ):42224 =:0e0e0 %:91248').replace('3119 6', '31196').split(' ').forEach(t => { const i = t.indexOf(':', 1) < 0 ? 1 : t.indexOf(':', t[0] === ':' ? 1 : 0); FONT[t.slice(0, i)] = t.slice(i + 1); });
class Canvas {
  constructor(w, h, bg) { this.w = w; this.h = h; this.d = new Uint8ClampedArray(w * h * 4); if (bg) this.rect(0, 0, w, h, bg); }
  rect(x0, y0, w, h, c) { const r = typeof c === 'string' ? h2r(c) : c; for (let y = Math.max(0, y0); y < Math.min(this.h, y0 + h); y++) for (let x = Math.max(0, x0); x < Math.min(this.w, x0 + w); x++) { const o = (y * this.w + x) * 4; this.d[o] = r[0]; this.d[o + 1] = r[1]; this.d[o + 2] = r[2]; this.d[o + 3] = 255; } }
  /* binary-alpha blit; s = whole-number scale; f(r,g,b,x,y) may recolour */
  blit(rgba, w, h, x0, y0, s, f) {
    s = s || 1;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const i = (y * w + x) * 4; if (rgba[i + 3] < 128) continue;
      let c = [rgba[i], rgba[i + 1], rgba[i + 2]]; if (f) { c = f(c, x, y); if (!c) continue; }
      for (let j = 0; j < s; j++) for (let k = 0; k < s; k++) { const X = x0 + x * s + k, Y = y0 + y * s + j; if (X < 0 || Y < 0 || X >= this.w || Y >= this.h) continue; const o = (Y * this.w + X) * 4; this.d[o] = c[0]; this.d[o + 1] = c[1]; this.d[o + 2] = c[2]; this.d[o + 3] = 255; }
    }
  }
  text(s, x, y, c, k) {
    k = k || 1; const r = h2r(c || '#e8e6dc'); s = String(s).toUpperCase();
    for (const ch of s) { const g = FONT[ch]; if (g) for (let j = 0; j < 5; j++) { const v = parseInt(g[j], 16); for (let i = 0; i < 4; i++) if (v & (8 >> i)) this.rect(x + i * k, y + j * k, k, k, r); } x += 5 * k; }
    return x;
  }
  scaled(s) { const c = new Canvas(this.w * s, this.h * s); c.blit(this.d, this.w, this.h, 0, 0, s); return c; }
  save(file) { fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, png(this.w, this.h, this.d)); }
}

// ---- the game's light, in Node --------------------------------------------------------------------------------
/* Twin of HiddenHarboursPlant.shader's Frag: unlit colour x one level from the normal, the sky byte and the
   transmission byte. Defaults are the shader's own (_SkyAmount .8, _SunAmount 1.1, _Bounce .12). `sun` is in the
   rig's view space (x right, y up in the normal map's sense, z to the camera). */
const CE = Math.cos(40 * Math.PI / 180), SE = Math.sin(40 * Math.PI / 180);
function gameLit(unlit, normal, light, sun, sunAmount) {
  const out = new Uint8ClampedArray(unlit.length);
  for (let i = 0; i < unlit.length; i += 4) {
    if (!unlit[i + 3]) continue;
    let nx = normal[i] / 127.5 - 1, ny = normal[i + 1] / 127.5 - 1, nz = normal[i + 2] / 127.5 - 1; const L = Math.hypot(nx, ny, nz) || 1; nx /= L; ny /= L; nz /= L;
    const up = Math.min(1, Math.max(0, ny * CE + nz * SE)), nl = nx * sun[0] + ny * sun[1] + nz * sun[2];
    const lv = 0.8 * (0.3 + 0.7 * light[i] / 255) * (0.45 + 0.55 * up) + 1.1 * sunAmount * Math.pow(Math.max(0, nl), 1.25) + light[i + 1] / 255 * sunAmount * Math.pow(Math.max(0, -nl), 0.7) * 0.24 + 0.12 * (0.5 - 0.5 * up);
    const k = Math.min(1.6, Math.max(0.2, lv));
    out[i] = unlit[i] * k; out[i + 1] = unlit[i + 1] * k; out[i + 2] = unlit[i + 2] * k; out[i + 3] = 255;
  }
  return out;
}
const dirV = (az, el) => { const c = Math.cos(el * Math.PI / 180), e = Math.sin(az * Math.PI / 180) * c, s = -Math.cos(az * Math.PI / 180) * c, u = Math.sin(el * Math.PI / 180); return [e, u * CE - s * SE, u * SE + s * CE]; };
/* three times of day: the sun the plants take and the grade the whole scene takes afterwards */
const SKIES = {
  noon: { sun: dirV(320, 58), amt: 0.62, grade: [1.02, 1.0, 0.95], add: [0, 0, 0] },
  sunset: { sun: dirV(285, 14), amt: 0.55, grade: [1.02, 0.74, 0.60], add: [20, 6, 10] },
  night: { sun: dirV(125, 45), amt: 0.10, grade: [0.30, 0.38, 0.56], add: [3, 6, 16] },
};
const grade = (c, sky) => [c[0] * sky.grade[0] + sky.add[0], c[1] * sky.grade[1] + sky.add[1], c[2] * sky.grade[2] + sky.add[2]];

/* The stand-in for the water: a colour seen through a column of `d` metres loses red first and gains the sea's own
   colour, in flat steps, as the game's banded absorption does. Not the game's shader: a plain guide for the eye. */
const SEA = [38, 92, 104], ABS = [0.62, 0.24, 0.17];
function through(c, d, clarity) {
  if (d <= 0) return c;
  const q = Math.ceil(d * 4) / 4 * (1 - (clarity || 0)), out = [0, 0, 0];
  for (let k = 0; k < 3; k++) { const T = Math.exp(-ABS[k] * q), v = Math.exp(-0.30 * q); out[k] = c[k] * T * (0.55 + 0.45 * v) + SEA[k] * (1 - v) * 0.92 + 4; }
  return out;
}

const mulberry = (a) => () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
module.exports = { KIT, RIGS, REPO, png, readPng, Canvas, h2r, gameLit, SKIES, grade, through, dirV, mulberry, sha, crc32 };
