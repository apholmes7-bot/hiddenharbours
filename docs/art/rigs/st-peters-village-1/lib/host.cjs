'use strict';
/* host.cjs: loads this kit and every rig it draws through, reads and writes PNG, and reads the game's own sprites.
   Node built-ins only. The rigs are read, never edited. Two contexts, because two copies of CoastalPass are pinned:
     yard()   NmcStores' builder with the shore kit and the island yard pieces: this kit's own pieces are drawn on it
     house()  the village return's houses, the wharf buildings (pass 2), the outbuildings and the dooryard rig */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const SH = require('../../nmc-shore-kit/lib/host.cjs');
const run = (ctx, rel) => vm.runInContext(fs.readFileSync(path.join(RIGS, rel), 'utf8'), ctx, { filename: rel });
const PARTS = ['parts/common.js', 'parts/houses.js', 'parts/addons.js', 'parts/buildings.js', 'parts/square.js', 'parts/yards.js'];
const HOUSE = ['building-lifecycle-kit/buildingLifecycleRig.js', 'interiorPropRig.js', 'village-return/houses-kit/Art/coastalPass.js', 'nmc-set-pieces-kit/lib/weatherSky.js',
  'village-return/houses-kit/Art/houseIsoRig.js', 'wharf-building-kit-v2/wharfBuildingRig2.geo.js', 'wharf-building-kit-v2/wharfBuildingRig2.js',
  'village-return/yard-landscaping-kit/outbuildingIsoRig.js', 'village-return/yard-landscaping-kit/yardIsoRig.js'];
const TREE = ['treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js']; let _t = null;
function trees() { if (_t) return _t; const c = vm.createContext({ console }); run(c, 'nmc-set-pieces-kit/lib/weatherSky.js'); for (const f of TREE) run(c, f); return (_t = c); }
const TREE7 = { path: 'docs/art/rigs/treeIsoRig7.js', commit: '56d0f4d24d98f3aa27c5e3b28e66ae778e552c3e' }; let _t7 = null;
function trees7() { if (_t7) return _t7; const f = path.join(ROOT, TREE7.path); let src; if (fs.existsSync(f)) src = fs.readFileSync(f, 'utf8'); else try { src = require('child_process').execFileSync('git', ['show', TREE7.commit + ':' + TREE7.path], { cwd: ROOT, encoding: 'utf8', maxBuffer: 1 << 26, stdio: ['ignore', 'pipe', 'ignore'] }); } catch (e) { throw new Error('tree pass 7 is not here yet: git fetch origin ' + TREE7.commit); }
  const c = vm.createContext({ console }); run(c, 'nmc-set-pieces-kit/lib/weatherSky.js'); vm.runInContext(src, c, { filename: TREE7.path }); return (_t7 = c); }
let _y = null, _h = null, _c = null;
function yard() { if (_y) return _y; const c = SH.load(); run(c, 'island-yard-kit/islandYardPieces.js');
  for (const p of PARTS) if (fs.existsSync(path.join(KIT, p))) run(c, 'st-peters-village-1/' + p); return (_y = c); }
function house() { if (_h) return _h; const c = vm.createContext({ console }); run(c, '_shared/edgeStep.js'); for (const f of HOUSE) run(c, f); return (_h = c); }
function people() { if (_c) return _c; const c = vm.createContext({ console }), D = 'character/rig12/Art/', B = 'characterIsoRig12';
  const files = fs.readdirSync(path.join(RIGS, D)).filter(f => f.endsWith('.js') && !/checks|weather/.test(f)).sort((a, b) => a.length - b.length);
  for (const f of files.sort((a, b) => (a === B + '.js' ? -1 : b === B + '.js' ? 1 : a < b ? -1 : 1))) run(c, D + f); return (_c = c); }

// ---- PNG ---------------------------------------------------------------------------------------------------------------
const crcT = (() => { const t = new Int32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c; } return t; })();
const crc = (b) => { let c = -1; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ -1) >>> 0; };
const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]), c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
function encode(w, h, px, bpp) { const src = Buffer.from(px.buffer, px.byteOffset, px.byteLength), st = w * bpp, raw = Buffer.alloc((st + 1) * h);
  for (let y = 0; y < h; y++) src.copy(raw, y * (st + 1) + 1, y * st, (y + 1) * st);
  const hd = Buffer.alloc(13); hd.writeUInt32BE(w); hd.writeUInt32BE(h, 4); hd[8] = 8; hd[9] = bpp === 4 ? 6 : 0;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', hd), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]); }
const png = (w, h, px) => encode(w, h, px, 4), grey = (w, h, px) => encode(w, h, px, 1);
function unpng(buf, what) { if (buf.readUInt32BE(0) !== 0x89504e47) throw new Error((what || 'file') + ': not a PNG (an LFS pointer? run: git lfs pull --include="' + what + '")');
  const w = buf.readUInt32BE(16), h = buf.readUInt32BE(20), ct = buf[25], n = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[ct]; let pal = null, tr = null; const id = []; let p = 8;
  while (p < buf.length) { const l = buf.readUInt32BE(p), t = buf.toString('ascii', p + 4, p + 8), d = buf.subarray(p + 8, p + 8 + l); if (t === 'IDAT') id.push(d); if (t === 'PLTE') pal = d; if (t === 'tRNS') tr = d; p += 12 + l; }
  const raw = zlib.inflateSync(Buffer.concat(id)), st = w * n, f = new Uint8Array(st * h);
  for (let y = 0; y < h; y++) { const k = raw[y * (st + 1)]; for (let i = 0; i < st; i++) { const x = raw[y * (st + 1) + 1 + i], a = i >= n ? f[y * st + i - n] : 0, b = y ? f[(y - 1) * st + i] : 0, c = y && i >= n ? f[(y - 1) * st + i - n] : 0;
    let v = x; if (k === 1) v += a; else if (k === 2) v += b; else if (k === 3) v += (a + b) >> 1; else if (k === 4) { const q = a + b - c, A = Math.abs(q - a), B = Math.abs(q - b), D = Math.abs(q - c); v += A <= B && A <= D ? a : B <= D ? b : c; } f[y * st + i] = v; } }
  const o = new Uint8Array(w * h * 4); for (let i = 0; i < w * h; i++) { const s = i * n, q = i * 4;
    if (ct === 6) { o[q] = f[s]; o[q + 1] = f[s + 1]; o[q + 2] = f[s + 2]; o[q + 3] = f[s + 3]; } else if (ct === 3) { const v = f[s] * 3; o[q] = pal[v]; o[q + 1] = pal[v + 1]; o[q + 2] = pal[v + 2]; o[q + 3] = tr && f[s] < tr.length ? tr[f[s]] : 255; }
    else if (ct === 2) { o[q] = f[s]; o[q + 1] = f[s + 1]; o[q + 2] = f[s + 2]; o[q + 3] = 255; } else { o[q] = o[q + 1] = o[q + 2] = f[s]; o[q + 3] = ct === 4 ? f[s + 1] : 255; } }
  return { w, h, rgba: o }; }

// ---- a sprite is { w, h, px, py, rgba [, emit] }: px, py = the ground point, from the top left ------------------------------------------
const cache = new Map(), pngs = new Map();
const readPng = (rel) => { if (!pngs.has(rel)) pngs.set(rel, unpng(fs.readFileSync(path.join(ROOT, rel)), rel)); return pngs.get(rel); };
/* one of the game's own sprites, cut and pivoted as its .meta says. `name` picks the cell of a sliced sheet (a number: its order) */
function game(rel, name) { const key = rel + '|' + (typeof name === 'object' ? JSON.stringify(name) : name); if (cache.has(key)) return cache.get(key);
  const meta = fs.readFileSync(path.join(ROOT, rel + '.meta'), 'utf8'), im = readPng(rel), cells = [];
  const re = /name: (\S+)\n\s+rect:\n\s+serializedVersion: 2\n\s+x: ([\d.]+)\n\s+y: ([\d.]+)\n\s+width: ([\d.]+)\n\s+height: ([\d.]+)\n\s+alignment: (\d+)\n\s+pivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}/g;
  let m; while ((m = re.exec(meta))) cells.push({ name: m[1], x: +m[2], y: +m[3], w: +m[4], h: +m[5], al: +m[6], pv: [+m[7], +m[8]] });
  if (!cells.length) { const q = /spritePivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}/.exec(meta), al = +(/\n\s+alignment: (\d+)/.exec(meta) || [0, 9])[1]; cells.push({ name: '', x: 0, y: 0, w: im.w, h: im.h, al, pv: q ? [+q[1], +q[2]] : [0.5, 0] }); }
  const c = name && typeof name === 'object' ? { name: '', x: name.rect[0], y: name.rect[1], w: name.rect[2], h: name.rect[3], al: 9, pv: name.pivot } : typeof name === 'number' ? cells[name] : name ? cells.find(k => k.name === name || k.name.endsWith(name)) : cells[0]; if (!c) throw new Error(rel + ': no sprite ' + name + ' in ' + cells.map(k => k.name));
  const pv = c.al === 9 ? c.pv : c.al === 7 ? [0.5, 0] : c.al === 0 ? [0.5, 0.5] : c.pv, top = im.h - c.y - c.h, cut = (I) => { const r = new Uint8Array(c.w * c.h * 4); for (let y = 0; y < c.h; y++) r.set(I.rgba.subarray(((top + y) * im.w + c.x) * 4, ((top + y) * im.w + c.x + c.w) * 4), y * c.w * 4); return r; };
  const s = { w: c.w, h: c.h, px: Math.round(pv[0] * c.w), py: Math.round((1 - pv[1]) * c.h), rgba: cut(im), src: rel };
  const em = rel.replace(/\.png$/, '_emit.png'); if (fs.existsSync(path.join(ROOT, em))) { const e = readPng(em); if (e.w === im.w && e.h === im.h) { const r = cut(e); s.emit = new Uint8Array(c.w * c.h); for (let i = 0; i < s.emit.length; i++) s.emit[i] = r[i * 4]; } }
  const sn = 'Assets/_Project/Art/Resources/HouseSnow/' + path.basename(rel); if (fs.existsSync(path.join(ROOT, sn))) { const e = readPng(sn); if (e.w === im.w && e.h === im.h) { const r = cut(e); s.snow = new Uint8Array(c.w * c.h); for (let i = 0; i < s.snow.length; i++) s.snow[i] = r[i * 4]; } }
  cache.set(key, s); return s; }
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
module.exports = { KIT, RIGS, ROOT, PARTS, HOUSE, TREE, yard, house, people, trees, trees7, png, grey, unpng, readPng, game, sha, SH };
