'use strict';
/* host.cjs: loads the shore kit and what it draws through into one vm context, and a PNG writer/reader. Node built-ins only. */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const SCRIPTS = ['nmc-set-pieces-kit/lib/weatherSky.js', 'nmc-set-pieces-kit/lib/coastalPass.js', 'nmc-set-pieces-kit/nmcSetPieces.js', 'plaza-stores/nmcStores.js',
  'nmc-shore-kit/lib/shoreLaneLib.js', 'north-creek/nmcCreekHouses.js', 'south-shore/nmcShoreEstates.js', 'nmc-shore-kit/nmcShorePieces.js'];
const lf = (file) => Buffer.from(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'), 'utf8');
const sha = (bytes) => crypto.createHash('sha256').update(bytes).digest('hex');
function load(only) { const ctx = vm.createContext({ console });
  for (const f of SCRIPTS) { if (only && !only(f)) continue; const p = path.join(RIGS, f); if (!fs.existsSync(p)) continue; vm.runInContext(fs.readFileSync(p, 'utf8'), ctx, { filename: f }); }
  return ctx; }
const scriptHashes = () => SCRIPTS.map(f => ({ path: f, sha256Lf: sha(lf(path.join(RIGS, f))) }));

const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type), data]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
function png(w, h, rgba) { const src = Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (w * 4 + 1) + 1, y * w * 4, (y + 1) * w * 4);
  const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
/* reads back a PNG this writer wrote (8-bit RGBA, filter 0 on every row) */
function unpng(buf) { const w = buf.readUInt32BE(16), h = buf.readUInt32BE(20); if (buf[24] !== 8 || buf[25] !== 6) throw new Error('not 8-bit RGBA'); const idat = []; let p = 8;
  while (p < buf.length) { const len = buf.readUInt32BE(p), type = buf.toString('ascii', p + 4, p + 8); if (type === 'IDAT') idat.push(buf.subarray(p + 8, p + 8 + len)); p += 12 + len; }
  const raw = zlib.inflateSync(Buffer.concat(idat)), rgba = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) { if (raw[y * (w * 4 + 1)] !== 0) throw new Error('filtered row'); raw.copy(rgba, y * w * 4, y * (w * 4 + 1) + 1, (y + 1) * (w * 4 + 1)); }
  return { w, h, rgba }; }
module.exports = { KIT, RIGS, ROOT, SCRIPTS, load, scriptHashes, lf, sha, png, unpng };
