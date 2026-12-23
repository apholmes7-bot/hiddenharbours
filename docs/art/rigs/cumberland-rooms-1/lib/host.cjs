'use strict';
/* host.cjs: the room rig, the plan rig and the finishes in one context; and every kit a row may name, behind one door.
   A row names its piece as kit:key. rf: resort-and-harbour-fittings-1 (this work's own). home: home-furniture-1, shop: shop-fittings-1 (the two
   sister kits), ap: appliance-kit, tv: tavern-flat-and-bar-kit. The sister kits are looked for beside this folder first (once they have landed) and
   then under $ROOM_SISTERS/<branch folder>/docs/art/rigs. Baking needs neither: what the plans must know of a borrowed piece (footprint, height, places)
   is kept in data/borrowed.json, written by tools/borrow.cjs with the commits it was read from. Only the review sheets need their drawings. */
const fs = require('fs'), path = require('path'), vm = require('vm'), FH = require('../../resort-and-harbour-fittings-1/lib/host.cjs'), D = require('../../resort-and-harbour-fittings-1/lib/draw.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..'); let _r = null, _f = null;
function rooms() { if (_r) return _r; const c = vm.createContext({ console }); for (const f of ['interiorIsoRig.js', 'cumberland-rooms-1/roomPlanRig.js', 'cumberland-rooms-1/finishes.js']) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), c, { filename: f }); return (_r = c.RoomPlan); }
const ctx = () => _f || (_f = FH.load());
const shells = JSON.parse(fs.readFileSync(path.join(KIT, 'data/shells.json'), 'utf8')), BORROWED = path.join(KIT, 'data/borrowed.json'), kept = fs.existsSync(BORROWED) ? JSON.parse(fs.readFileSync(BORROWED, 'utf8')) : { pieces: {} };
const find = (branch, kit) => [path.join(RIGS, kit), path.join(process.env.ROOM_SISTERS || '/nowhere', branch, 'docs/art/rigs', kit)].find(p => fs.existsSync(p)) || null;
let _h, _s; const home = () => { if (_h === undefined) { const p = find('rooms-1', 'home-furniture-1'); _h = p ? require(path.join(p, 'lib/draw.cjs')) : null; } return _h; };
const shop = () => { if (_s === undefined) { const p = find('rooms-2-nine-mile-creek', 'shop-fittings-1'); _s = p ? { c: require(path.join(p, 'lib/host.cjs')).load(), D: require(path.join(p, 'lib/draw.cjs')) } : null; } return _s; };
const FACE = { S: 4, W: 2, E: 6, N: 0 }, strip = (o) => { const q = Object.assign({}, o); for (const k of ['z', 'id', 'night', 'electric']) delete q[k]; return q; }, idOf = (kk, o) => { const q = strip(typeof o === 'object' && o ? o : {}); return kk + (Object.keys(q).length ? '|' + JSON.stringify(Object.keys(q).sort().map(k => [k, q[k]])) : ''); };
/* what the plan has to know of a piece: { name, foot [e0, e1, n0, n1], h, mount ground|wall|table, walk solid|on|behind, use: { sit, sleep, stand, serve, browse, cook, wash, toilet: [[e, n, z?]] }, lamp [e, n, z] | null } */
function live(kk, o) { const [kit, key] = kk.split(':'), pts = (a) => !a ? null : Array.isArray(a[0]) ? a : [a], use = {}, put = (k, v) => { if (v) use[k] = (use[k] || []).concat(v); };
  if (kit === 'rf') { const R = ctx().ResortFittings, P = R.PIECES[key]; if (!P) throw new Error('no piece ' + kk); const f = R.foot(key, strip(o)), pl = R.places(key, strip(o)); for (const k in pl) put(k, pts(pl[k])); return { name: P.name, foot: f, h: R.height(key, strip(o)), mount: P.mount, walk: P.walk, use, lamp: P.lamp ? (typeof P.lamp === 'function' ? P.lamp(Object.assign({}, P.defaults, strip(o))) : P.lamp) : null, group: P.group, big: P.big }; }
  if (kit === 'shop') { const s = shop(); if (!s) return null; const SF = s.c.ShopFittings, q = strip(o), f = SF.foot(key, q), P = SF.PIECES[key], pl = SF.places(key, q) || {}, m = { seatSpots: null }; for (const k in pl) if (!(k in m)) put(k === 'sit' ? 'sit' : k, pl[k].map(p => p.slice(0, 2))); if (key === 'washStall') put('toilet', [[0, 0.1]]); const C = SF.make(key, q), l = C.lamps[0]; return { name: P.name, foot: [-f[0] / 2, f[0] / 2, -f[1] / 2, f[1] / 2], h: SF.height(key, q), mount: P.mount === 'hang' ? 'wall' : P.mount, walk: P.walk, use, lamp: l ? [-l.p[0], -l.p[1], l.p[2]] : null, group: P.group }; }
  const h = home(); if (!h) return null; const hk = kit === 'home' ? key : kit === 'ap' ? 'ap:' + key : 'tv:' + key, M = h.meta(hk), U = M.use || {}; put('sit', pts(U.seat)); if (U.lie && U.pillow) put('sleep', pts(U.lie)); put('stand', pts(U.stand));
  if (kit === 'ap') { const p = [0, -M.foot[3] - 0.32]; if (/toilet/.test(key)) put('toilet', [[0, 0, 0.43]]); else if (/Stove|microwave|range/i.test(key)) put('cook', [p]); else if (/basin|bath|shower|Sink/.test(key)) put('wash', [p]); }
  return { name: M.name, foot: M.foot.slice(), h: M.h, mount: M.mount || 'ground', walk: M.walk || 'solid', use, lamp: M.lamp || null, group: M.group || (kit === 'ap' ? 'appliance' : 'tavern') }; }
const mc = new Map(), used = new Map();
function meta(kk, o) { const id = idOf(kk, o); if (mc.has(id)) return mc.get(id); let m = kk.startsWith('rf:') ? live(kk, o) : process.env.ROOM_BORROW ? live(kk, o) : kept.pieces[id] || live(kk, o); if (!m) throw new Error('borrowed piece not in data/borrowed.json and its kit is not here: ' + id); mc.set(id, m); if (!kk.startsWith('rf:')) used.set(id, m); return m; }
const sc = new Map();
/* a piece's picture { w, h, px, py, rgba }; a kit that is not here gives a grey box, so a sheet never fails silently */
function sprite(kk, way, o, f) { const id = idOf(kk, o) + '|' + way + '|' + f; if (sc.has(id)) return sc.get(id); const [kit, key] = kk.split(':'); let s = null;
  if (kit === 'rf') s = D.trim(D.draw(ctx(), [{ C: ctx().ResortFittings.make(key, Object.assign({ face: f }, strip(o))), face: f }]));
  else if (kit === 'shop') { const q = shop(); if (q) s = q.D.trim(q.D.draw(q.c, [{ C: q.c.ShopFittings.make(key, Object.assign({ face: f }, strip(o))), face: f }])); }
  else { const h = home(); if (h) s = h.sprite((kit === 'home' ? '' : kit + ':') + key, way || undefined, FACE[f]); }
  if (!s) { const m = meta(kk, o), w = Math.round((m.foot[1] - m.foot[0]) * 32), hh = Math.round((m.foot[3] - m.foot[2]) * 20.6 + m.h * 24.5), rgba = new Uint8Array(w * hh * 4).fill(150); for (let i = 3; i < rgba.length; i += 4) rgba[i] = 255; s = { w, h: hh, px: w >> 1, py: Math.round(hh - (m.foot[3] - m.foot[2]) * 10.3), rgba }; }
  sc.set(id, s); return s; }
module.exports = { KIT, RIGS, ROOT, FH, D, FACE, rooms, ctx, shells, meta, live, sprite, used, idOf, strip, BORROWED, find, png: FH.png, unpng: FH.unpng };
