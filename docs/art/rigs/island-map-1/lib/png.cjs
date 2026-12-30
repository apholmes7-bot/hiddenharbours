'use strict';
/* png.cjs: reads and writes PNG with Node's own zlib. read() keeps sixteen-bit greys whole, for the height pictures. */
const fs = require('fs'), zlib = require('zlib');
const T = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = b => { let c = -1; for (let i = 0; i < b.length; i++) c = T[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (t, d) => { const l = Buffer.alloc(4), c = Buffer.alloc(4), td = Buffer.concat([Buffer.from(t), d]); l.writeUInt32BE(d.length); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };

/** { w, h, rgba } to PNG bytes. */
function encode(im) {
  const st = im.w * 4, src = Buffer.from(im.rgba.buffer, im.rgba.byteOffset, im.rgba.byteLength), raw = Buffer.alloc((st + 1) * im.h);
  for (let y = 0; y < im.h; y++) src.copy(raw, y * (st + 1) + 1, y * st, (y + 1) * st);
  const hd = Buffer.alloc(13); hd.writeUInt32BE(im.w); hd.writeUInt32BE(im.h, 4); hd[8] = 8; hd[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

/** PNG file to { w, h, n (channels), deep (16 bit), v (every sample) }. */
function read(file) {
  const b = fs.readFileSync(file);
  if (b.readUInt32BE(0) !== 0x89504e47) throw new Error(file + ' is not a picture yet: git lfs pull --include="' + file + '"');
  const w = b.readUInt32BE(16), h = b.readUInt32BE(20), deep = b[24] === 16, ct = b[25], n = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[ct], id = []; let pal = null, p = 8;
  while (p < b.length) { const l = b.readUInt32BE(p), t = b.toString('ascii', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + l); if (t === 'IDAT') id.push(d); if (t === 'PLTE') pal = d; p += 12 + l; }
  const raw = zlib.inflateSync(Buffer.concat(id)), bp = n * (deep ? 2 : 1), st = w * bp, f = new Uint8Array(st * h);
  for (let y = 0; y < h; y++) { const k = raw[y * (st + 1)]; for (let i = 0; i < st; i++) {
    const a = i >= bp ? f[y * st + i - bp] : 0, u = y ? f[(y - 1) * st + i] : 0, c = y && i >= bp ? f[(y - 1) * st + i - bp] : 0; let v = raw[y * (st + 1) + 1 + i];
    if (k === 1) v += a; else if (k === 2) v += u; else if (k === 3) v += (a + u) >> 1; else if (k === 4) { const q = a + u - c, A = Math.abs(q - a), B = Math.abs(q - u), D = Math.abs(q - c); v += A <= B && A <= D ? a : B <= D ? u : c; }
    f[y * st + i] = v; } }
  let v = f; if (deep) { v = new Uint16Array(w * h * n); for (let i = 0; i < v.length; i++) v[i] = f[i * 2] << 8 | f[i * 2 + 1]; }
  if (ct === 3) { v = new Uint8Array(w * h * 3); for (let i = 0; i < w * h; i++) for (let c = 0; c < 3; c++) v[i * 3 + c] = pal[f[i] * 3 + c]; }
  return { w, h, n: ct === 3 ? 3 : n, deep, v };
}
/** PNG file to { w, h, rgba }. */
function rgba(file) { const p = read(file), o = new Uint8Array(p.w * p.h * 4), s = p.deep ? 8 : 0; for (let i = 0; i < p.w * p.h; i++) { for (let c = 0; c < 3; c++) o[i * 4 + c] = p.v[i * p.n + (p.n > 2 ? c : 0)] >> s; o[i * 4 + 3] = p.n === 4 ? p.v[i * 4 + 3] >> s : 255; } return { w: p.w, h: p.h, rgba: o }; }
module.exports = { encode, read, rgba };