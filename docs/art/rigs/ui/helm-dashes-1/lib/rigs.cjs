'use strict';
// rigs: loads a hull rig in a sandbox and reads from it: her picture, her cabin seen from astern, her
// panes and her paints. The rigs are never changed.
const fs = require('fs'), vm = require('vm'), path = require('path');
const { Canvas, mk } = require('./px.cjs');
const RIGS = path.resolve(__dirname, '../../..'), REF = path.resolve(__dirname, '../reference'), cache = {};
function load(files, sym) { const key = files.join() + sym; if (cache[key]) return cache[key]; const box = { console: { log() {}, warn() {}, error() {} }, Math, Uint8ClampedArray, Uint8Array, Uint16Array, Uint32Array, Float32Array, Float64Array, Int32Array, Int16Array, Int8Array, Map, Set, JSON, Object, Array }; box.globalThis = box; box.window = box; box.self = box; vm.createContext(box); for (const f of files) { const p = f[0] === '/' ? f : path.join(RIGS, f); vm.runInContext(fs.readFileSync(p, 'utf8'), box, { filename: f }); } return (cache[key] = sym ? box[sym] : box); }
function picture(px, W, H) { const c = new Canvas(W, H); let x0 = W, x1 = 0, y0 = H, y1 = 0; for (let i = 0; i < W * H; i++) if (px[i * 4 + 3] > 127) { c.a[i] = mk(px[i * 4], px[i * 4 + 1], px[i * 4 + 2]); const x = i % W, y = (i / W) | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } c.box = [x0, y0, x1 - x0 + 1, y1 - y0 + 1]; return c; }
// view: { files, sym, cut, opts, hull }: hull picks one of a rig's several hulls
function view(v) { let r = load(v.files, v.sym); if (v.hull) r = (r.HULLS && (r.HULLS[v.hull] || r.byId && r.byId(v.hull))) || r[v.hull] || r; const o = v.opts || {}, px = v.cut ? r.renderCut(0, v.cut, o) : r.render(0, o); let W = r.W, H = r.H; if (px.length !== W * H * 4) { const cs = [r.cell, r.cells && Object.values(r.cells)].flat().filter(Boolean); for (const c of cs) { const q = typeof c === 'function' ? c(o) : c; const w = q.W || q.w, h = q.H || q.h; if (w * h * 4 === px.length) { W = w; H = h; } } } return picture(px, W, H); }
function interior(hull, opts) { const K = 'boat-cutaway-kit-5/hull-rigs/', B = load([K + 'capeIslanderIsoRig.js', K + 'lobsterBoatIsoRig.js', K + 'lobsterBoatVariantsIsoRig.js', 'boat-cutaway-kit-5/boatInteriorRig.js'], 'BoatInterior'), c = B.cellOf(hull); return picture(B.render(0, Object.assign({ hull, level: 'house' }, opts || {})), c.W, c.H); }
// her front panes in metres, as the rig writes them: the W_FRONT list, or the frontGlass record
function panesOf(files) { const f = files[files.length - 1], t = fs.readFileSync(f[0] === '/' ? f : path.join(RIGS, f), 'utf8'), m = t.match(/W_FRONT *= *(\[\[.*?\]\])/) || t.match(/frontGlass: *\{[^}]*?panes: *(\[\[.*?\]\])/); return m ? JSON.parse(m[1]) : null; }
module.exports = { panesOf, load, view, interior, picture, RIGS, REF };
