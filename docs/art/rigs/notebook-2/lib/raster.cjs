'use strict';
/* A picture in memory, read and written as PNG, with the few canvas calls the notebook kit makes. */
const zlib = require('zlib'), fs = require('fs');

const TABLE = (() => { const t = new Int32Array(256);
  for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xEDB88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = TABLE[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const o = Buffer.alloc(12 + data.length); o.writeUInt32BE(data.length, 0); o.write(type, 4, 'latin1');
  data.copy(o, 8); o.writeUInt32BE(crc(o.subarray(4, 8 + data.length)), 8 + data.length); return o; };

function encode(img) {
  const raw = Buffer.alloc((img.w * 4 + 1) * img.h);
  for (let y = 0; y < img.h; y++) Buffer.from(img.d.buffer, img.d.byteOffset + y * img.w * 4, img.w * 4).copy(raw, y * (img.w * 4 + 1) + 1);
  const head = Buffer.alloc(13); head.writeUInt32BE(img.w, 0); head.writeUInt32BE(img.h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

function decode(buf, name) {
  if (buf.length < 60 || buf.readUInt32BE(0) !== 0x89504E47) throw new Error((name || 'picture') + ' is not a PNG (a pointer? run git lfs pull)');
  let p = 8, w, h, bits, type, pal, trns; const parts = [];
  while (p < buf.length) { const n = buf.readUInt32BE(p), t = buf.toString('latin1', p + 4, p + 8), d = buf.subarray(p + 8, p + 8 + n); p += 12 + n;
    if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); bits = d[8]; type = d[9]; if (d[12]) throw new Error(name + ': interlaced'); }
    else if (t === 'PLTE') pal = d; else if (t === 'tRNS') trns = d; else if (t === 'IDAT') parts.push(d); }
  const raw = zlib.inflateSync(Buffer.concat(parts)), ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[type], bpp = Math.max(1, ch * bits >> 3), row = Math.ceil(w * ch * bits / 8);
  if (bits > 8) throw new Error(name + ': 16 bits');
  const out = image(w, h); let prev = Buffer.alloc(row);
  for (let y = 0; y < h; y++) { const f = raw[y * (row + 1)], cur = Buffer.from(raw.subarray(y * (row + 1) + 1, (y + 1) * (row + 1)));
    for (let i = 0; i < row; i++) { const a = i >= bpp ? cur[i - bpp] : 0, b = prev[i], c = i >= bpp ? prev[i - bpp] : 0;
      let q = 0; if (f === 1) q = a; else if (f === 2) q = b; else if (f === 3) q = (a + b) >> 1;
      else if (f === 4) { const e = a + b - c, x = Math.abs(e - a), z = Math.abs(e - b), v = Math.abs(e - c); q = x <= z && x <= v ? a : z <= v ? b : c; }
      cur[i] = (cur[i] + q) & 255; }
    for (let x = 0; x < w; x++) { const o = (y * w + x) * 4; let r, g, b, a = 255;
      const s = (k) => bits === 8 ? cur[x * ch + k] : (cur[x * bits >> 3] >> (8 - bits - (x * bits & 7))) & ((1 << bits) - 1);
      if (type === 3) { const i = s(0); r = pal[i * 3]; g = pal[i * 3 + 1]; b = pal[i * 3 + 2]; if (trns && i < trns.length) a = trns[i]; }
      else if (ch < 3) { r = g = b = bits === 8 ? s(0) : s(0) * 255 / ((1 << bits) - 1); if (ch === 2) a = s(1); }
      else { r = s(0); g = s(1); b = s(2); if (ch === 4) a = s(3); }
      out.d[o] = r; out.d[o + 1] = g; out.d[o + 2] = b; out.d[o + 3] = a; }
    prev = cur; }
  return out;
}

function image(w, h) { return { w, h, d: new Uint8Array(w * h * 4) }; }
function read(file) { return decode(fs.readFileSync(file), file); }
const rgb = (hex) => { const m = /^#([0-9a-f]{6})$/i.exec(hex); if (!m) throw new Error('not a colour: ' + hex); const n = parseInt(m[1], 16); return [n >> 16, n >> 8 & 255, n & 255]; };

/* the calls the kit makes: fillStyle, fillRect, save, restore */
function context(img) {
  let col = [0, 0, 0], name = '#000000';
  return { img, imageSmoothingEnabled: false, save() {}, restore() {},
    get fillStyle() { return name; }, set fillStyle(v) { if (v !== name) { col = rgb(v); name = v; } },
    fillRect(x, y, w, h) { x = Math.round(x); y = Math.round(y); const x1 = Math.min(img.w, x + Math.round(w)), y1 = Math.min(img.h, y + Math.round(h));
      for (let j = Math.max(0, y); j < y1; j++) for (let i = Math.max(0, x); i < x1; i++) { const o = (j * img.w + i) * 4;
        img.d[o] = col[0]; img.d[o + 1] = col[1]; img.d[o + 2] = col[2]; img.d[o + 3] = 255; } } };
}
/* lay a part of one picture on another, k times its size (a whole number) */
function put(dst, src, x, y, k, r) {
  k = k || 1; r = r || [0, 0, src.w, src.h];
  for (let j = 0; j < r[3] * k; j++) for (let i = 0; i < r[2] * k; i++) {
    const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= dst.w || Y >= dst.h) continue;
    const s = ((r[1] + Math.floor(j / k)) * src.w + r[0] + Math.floor(i / k)) * 4, o = (Y * dst.w + X) * 4, a = src.d[s + 3];
    if (!a) continue;
    for (let c = 0; c < 3; c++) dst.d[o + c] = a === 255 ? src.d[s + c] : Math.round((src.d[s + c] * a + dst.d[o + c] * (255 - a)) / 255);
    dst.d[o + 3] = Math.max(a, dst.d[o + 3]); }
}
/* the rectangle that holds everything drawn */
function bounds(img) { let a = img.w, b = img.h, c = -1, d = -1;
  for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) if (img.d[(y * img.w + x) * 4 + 3]) { if (x < a) a = x; if (x > c) c = x; if (y < b) b = y; if (y > d) d = y; }
  return c < 0 ? [0, 0, 0, 0] : [a, b, c - a + 1, d - b + 1]; }

module.exports = { image, read, encode, decode, context, put, bounds, rgb };