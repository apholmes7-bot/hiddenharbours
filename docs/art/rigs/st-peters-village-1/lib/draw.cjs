'use strict';
/* draw.cjs: turns a rig's model into a sprite { w, h, px, py, rgba, emit, frame }: the kit's own pieces (NmcStores' builder), the
   houses, the wharf buildings, the outbuildings, the dooryard rig and the people. Facings are the GAME's cells: cell k looks
   45 k degrees clockwise from north, so cell 4 shows the front to the camera; the rigs' dir is (8 - cell) % 8.
   houseX() dresses a house with this kit's own faces before it is lit, so what is added shares its depth, shade and snow. */
const H = require('./host.cjs'), IY = require('../../island-yard-kit/bake.cjs');
const SKY = { time: 14, cloud: 0.1, wind: 0.3 }, dirOf = (cell) => (8 - cell) % 8, SRC = { kitchen: 1, parlour: 2, upper: 3, hall: 4, porch: 5 };
/* a render cache for working on scenes, off unless SPV1_CACHE names a folder. A picture's key holds the hash of every script it could have
   been drawn by, so an edited rig is never served stale. The bake and the checks that measure the kit run with it off. */
const fs = require('fs'), path = require('path'), CACHE = process.env.SPV1_CACHE || null; const tags = {};
const tagOf = (k) => { const g = k[0] === 't' ? 'T' : k[0] === 'c' ? 'C' : 'A'; if (tags[g]) return tags[g]; const F = []; const dir = (d) => { for (const f of fs.readdirSync(d).sort()) if (/\.(js|cjs)$/.test(f)) F.push(path.join(d, f)); };
  if (g === 'T') F.push(...H.TREE.map(f => path.join(H.RIGS, f))); else if (g === 'C') dir(path.join(H.RIGS, 'character/rig12/Art')); else { dir(path.join(H.KIT, 'parts')); F.push(...H.HOUSE.concat(H.SH.SCRIPTS, 'island-yard-kit/islandYardPieces.js', 'island-yard-kit/bake.cjs').map(f => path.join(H.RIGS, f))); } F.push(__filename);
  return (tags[g] = H.sha(Buffer.concat(F.filter(f => fs.existsSync(f)).map(f => fs.readFileSync(f))))); };
const mem = new Map(), memo = (k, f) => { if (mem.has(k)) return mem.get(k); let v = null, file = null;
  if (CACHE) { file = path.join(CACHE, H.sha(k + tagOf(k)).slice(0, 32) + '.bin'); if (fs.existsSync(file)) { const b = fs.readFileSync(file), n = b.readUInt32LE(0), h = JSON.parse(b.toString('utf8', 4, 4 + n)), z = b.subarray(4 + n), N = h.w * h.h; v = Object.assign(h, { rgba: new Uint8Array(z.subarray(0, N * 4)) }); if (h.hasEmit) v.emit = new Uint8Array(z.subarray(N * 4, N * 5)); } }
  if (!v) { v = f(); if (file) { fs.mkdirSync(CACHE, { recursive: true }); const h = Buffer.from(JSON.stringify({ w: v.w, h: v.h, px: v.px, py: v.py, hasEmit: !!v.emit })), n = Buffer.alloc(4); n.writeUInt32LE(h.length); const t = file + '.' + process.pid; fs.writeFileSync(t, Buffer.concat([n, h, Buffer.from(v.rgba)].concat(v.emit ? [Buffer.from(v.emit)] : []))); fs.renameSync(t, file); } }
  mem.set(k, v); return v; };
/* crop to what is drawn, one clear pixel round it */
function crop(s) { let x0 = s.w, x1 = -1, y0 = s.h, y1 = -1; for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) if (s.rgba[(y * s.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  x0--; y0--; x1++; y1++; const w = x1 - x0 + 1, h = y1 - y0 + 1, o = { w, h, px: s.px - x0, py: s.py - y0, rgba: new Uint8Array(w * h * 4), x0, y0, W: s.w, H: s.h, frame: s.frame };
  if (s.emit) o.emit = new Uint8Array(w * h); if (s.mi) o.mi = new Int32Array(w * h).fill(-1);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x + x0, Y = y + y0; if (X < 0 || Y < 0 || X >= s.w || Y >= s.h) continue; const i = Y * s.w + X, j = y * w + x; for (let c = 0; c < 4; c++) o.rgba[j * 4 + c] = s.rgba[i * 4 + c]; if (s.emit) o.emit[j] = s.emit[i]; if (s.mi) o.mi[j] = s.mi[i]; }
  return o; }
const lin = (v) => { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); }, lum = (r, g, b) => 0.2126 * lin(r) + 0.7152 * lin(g) + 0.0722 * lin(b), TOP = lum(0xff, 0xf0, 0xc2);
const even = (v) => { const f = Math.floor(v), d = v - f; return d > 0.5 ? f + 1 : d < 0.5 ? f : f + (f & 1); };
/* the emitter byte of the building sheets: source * 32 + level (0..31), from the rig's own night picture (BuildingLightChannels' law) */
function emitOf(fr, night, level, source) { const N = fr.W * fr.H, e = new Uint8Array(N); for (let i = 0; i < N; i++) { const k = fr.gb.em[i]; if (!fr.gb.a[i] || !k) continue; const nm = fr.mdl.EM[k], l = level(nm); if (!(l > 0.04)) continue;
    const q = Math.min(31, even(Math.fround(Math.fround(Math.min(1, lum(night[i * 4], night[i * 4 + 1], night[i * 4 + 2]) / TOP)) * 31))); e[i] = q ? source(nm) * 32 + q : 0; } return e; }

/* one of this kit's pieces (or any NmcStores kind) */
function piece(kind, o, cell) { cell = cell == null ? 4 : cell; o = o || {}; return memo('p|' + kind + '|' + JSON.stringify(o) + '|' + cell, () => { const c = H.yard(), NS = c.NmcStores; if (!NS.B[kind]) throw new Error('no piece ' + kind);
    const { sky: so, ...q } = o, fr = NS.frame(kind, dirOf(cell), q); fr.flatLight = true; const sky = c.WeatherSky.at(Object.assign({}, SKY, so || {})), lit = NS.relight(fr, sky, { lit: 0, need: 0 });
    const N = fr.W * fr.H, a = new Uint8Array(N), mi = new Int32Array(N), px = new Uint8Array(N * 4); for (let i = 0; i < N; i++) { if (!fr.gb.a[i]) continue; a[i] = 1; mi[i] = fr.gb.mi[i]; px.set([lit[i * 4], lit[i * 4 + 1], lit[i * 4 + 2], 255], i * 4); }
    const r = IY.finish({ w: fr.W, h: fr.H, ox: fr.C.ox, oy: fr.C.oy, a, mi, px, st: [] }); let emit = null;
    if (fr.mdl.EM.some(n => n && n.startsWith('win'))) { const C = c.CoastalPass.light, ng = NS.relight(fr, C.NIGHT_SKY, { need: 1 }); emit = emitOf(fr, ng, n => n && n.startsWith('win') ? 1 : 0, n => SRC[n.split(':')[1]] || 4); for (let i = 0; i < N; i++) if (!r.px[i * 4 + 3]) emit[i] = 0; }
    return crop({ w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, rgba: r.px, emit, mi: r.mi, frame: fr }); }); }

/* a house rig frame, lit as the game bakes it; add = { key, build(C, lib) }: this kit's faces in plan metres, the front at south */
function houseX(opts, cell, add, so) { cell = cell == null ? 4 : cell; return memo('h|' + JSON.stringify(opts) + '|' + cell + '|' + (add ? add.key : '') + JSON.stringify(so || 0), () => { const c = H.house(), R = c.HouseIso, d = dirOf(cell), L = c.CoastalPass.light, o = Object.assign({}, opts); let undo = null;
    if (add) { o._add = add.key; const y = H.yard(), lib = y.NmcStores.lib, RP = y.NmcStores.RAMP, C = { out: [], lamps: [], st: [], s: { o: {}, weather: 0.25 }, dims: {} }; add.build(C, y); const m0 = L.model; undo = () => { L.model = m0; };
      L.model = (faces, MATS, q) => { const M = Object.assign({}, MATS); for (const f of C.out) { const n = f.mat.startsWith('x:') ? f.mat : 'x:' + f.mat; if (!M[n]) { const r = RP[f.mat.replace('x:', '')]; if (!r) throw new Error('no ramp ' + f.mat); M[n] = { ramp: r.map(k => lib.mix(k, '#5f584c', 0.04)) }; } f.mat = n; } return m0(faces.concat(C.out), M, q); }; }
    try { const sky = so ? L.skyOf(Object.assign({}, so)) : null, fr = R.frame(d, o), rgba = so ? R.relight(fr, sky, {}) : R.render(d, o), OCC = { rooms: { kitchen: 1, parlour: 1, upper: 1, hall: 1 }, lantern: 1 };
      const LT = R.lights(d, Object.assign({}, o, { occupancy: OCC, sky: L.NIGHT_SKY })), lv = {}, sr = {}; for (const l of LT.lamps) { lv[l.id] = l.level; sr[l.id] = SRC[l.room] || 0; } const ng = R.relight(fr, L.NIGHT_SKY, { occupancy: OCC, lights: [] });
      return crop({ w: fr.W, h: fr.H, px: R.pivot.x, py: R.pivot.y, rgba: new Uint8Array(rgba.buffer, rgba.byteOffset, rgba.length), emit: emitOf(fr, ng, n => lv[n] || 0, n => sr[n] || 0), frame: fr }); } finally { if (undo) undo(); } }); }
function wharf(opts, cell, so) { return memo('w|' + JSON.stringify(opts) + '|' + cell + JSON.stringify(so || 0), () => { const c = H.house(), R = c.WharfBuilding2, d = dirOf(cell == null ? 4 : cell), fr = R.frame(d, opts), L = c.CoastalPass.light, rgba = so ? R.relight(fr, L.skyOf(so), {}) : R.relight(fr, L.REF_SKY, {}); return crop({ w: fr.W, h: fr.H, px: fr.pivot.x, py: fr.pivot.y, rgba: new Uint8Array(rgba), frame: fr }); }); }
function outb(kind, opts, cell, so) { return memo('o|' + kind + JSON.stringify(opts) + '|' + cell + JSON.stringify(so || 0), () => { const c = H.house(), R = c.Outbuilding, d = dirOf(cell == null ? 4 : cell), fr = R.frame(kind, d, opts || {}), L = c.CoastalPass.light; fr.flatLight = true; const rgba = R.relight(fr, so ? L.skyOf(so) : L.REF_SKY, {}); return crop({ w: fr.W, h: fr.H, px: R.pivot.x, py: R.pivot.y, rgba: new Uint8Array(rgba), frame: fr }); }); }
function dooryard(name, opts, cell) { return memo('y|' + name + JSON.stringify(opts || 0) + '|' + cell, () => { const c = H.house(), R = c.YardIso, d = dirOf(cell == null ? 4 : cell), fr = R.frame(name, d, opts || {}), rgba = c.CoastalPass.light.relight(fr, c.CoastalPass.light.skyOf(opts || {}), {}); return crop({ w: R.W, h: R.H, px: R.pivot.x, py: R.pivot.y, rgba: new Uint8Array(rgba), frame: fr }); }); }
/* a villager of rig 12: cast key, what they are doing, which way they look (cell) */
function person(build, clip, cell, frame) { return memo('c|' + JSON.stringify(build) + clip + cell + frame, () => { const C = H.people().CharacterIso12, r = C.render({ build: typeof build === 'string' ? C.withPerson(build, { headSize: 'big', stance: 'plain' }) : build, clip: clip || 'idle', frame: frame || 0, dir: cell == null ? 4 : cell });
    return crop({ w: r.W, h: r.H, px: C.pivot.x, py: C.pivot.y, rgba: new Uint8Array(r.rgba) }); }); }
/* a tree of pass 6: today's trees, at any stage and season (a stand-in for the plants' own session) */
function tree(key, o) { o = o || {}; return memo('t|' + key + JSON.stringify(o), () => { const c = H.trees(), T = c.TreeRig6, sm = { summer: 'summer', winter: 'bare', fall: 'peak', spring: 'leafout' }[o.season || 'summer'], fr = T.frame(key, { variant: o.variant || 0, stage: o.stage || 'mature', state: sm }), px = T.light(fr, c.WeatherSky.at(SKY), { state: sm, snow: o.snow || 0 });
    return crop({ w: fr.w, h: fr.h, px: fr.pivot[0], py: fr.pivot[1], rgba: new Uint8Array(px) }); }); }
module.exports = { tree, SKY, dirOf, SRC, piece, houseX, wharf, outb, dooryard, person, crop, emitOf, memo, lum };
