'use strict';
/* host.cjs: loads the Rice Point kit and what it draws through into one vm context, and a PNG writer/reader. Node built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const GR = require('./groups.cjs'), SCRIPTS = GR.scripts(GR.GROUPS.A);
const lf = (file) => Buffer.from(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
const sha = (bytes) => crypto.createHash('sha256').update(bytes).digest('hex');
/* a group's scripts (lib/groups.cjs), group A's when none is named */
function load(G) { const ctx = vm.createContext({ console });
  for (const f of G ? GR.scripts(G) : SCRIPTS) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), ctx, { filename: f });
  return ctx; }
const scriptHashes = (G) => (G ? GR.scripts(G) : SCRIPTS).map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) }));
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
function png(w, h, rgba) { const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
/* reads a PNG: 8-bit RGBA or RGB, any filter, not interlaced */
function unpng(buf) { const w = buf.readUInt32BE(16), h = buf.readUInt32BE(20), depth = buf[24], ct = buf[25]; if (depth !== 8 || (ct !== 6 && ct !== 2)) throw new Error('need 8-bit RGB(A), got ' + depth + '/' + ct);
  const bpp = ct === 6 ? 4 : 3, idat = []; let p = 8; while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('ascii', p + 4, p + 8); if (type === 'IDAT') idat.push(buf.subarray(p + 8, p + 8 + len)); p += 12 + len; }
  const raw = zlib.inflateSync(Buffer.concat(idat)), stride = w * bpp, rgba = new Uint8Array(w * h * 4); let prev = Buffer.alloc(stride);
  for (let y = 0; y < h; y++) { const f = raw[y * (stride + 1)], line = Buffer.from(raw.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1)));
    for (let x = 0; x < stride; x++) { const a = x >= bpp ? line[x - bpp] : 0, b = prev[x], c = x >= bpp ? prev[x - bpp] : 0; let v = line[x];
      if (f === 1) v += a; else if (f === 2) v += b; else if (f === 3) v += (a + b) >> 1; else if (f === 4) { const pp = a + b - c, pa = Math.abs(pp - a), pb = Math.abs(pp - b), pc = Math.abs(pp - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; } line[x] = v & 255; }
    for (let x = 0; x < w; x++) { for (let k = 0; k < 3; k++) rgba[(y * w + x) * 4 + k] = line[x * bpp + k]; rgba[(y * w + x) * 4 + 3] = bpp === 4 ? line[x * bpp + 3] : 255; } prev = line; }
  return { w, h, rgba }; }
module.exports = { KIT, RIGS, ROOT, SCRIPTS, load, scriptHashes, lf, sha, png, unpng };
