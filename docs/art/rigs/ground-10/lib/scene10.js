/* Hidden Harbours, ground pass 10: review scenes. A layout says what the ground is at each texel; floor() lays it from the
   built tiles, today's or this pass's, the way the game lays it (a kind to a texel, ragged at the edges, never blended), and
   render() lights it once under one sky with the shade of whatever stands on it.

     const S = require('./scene10.js');                                needs the kit, groundRig10.js and S.props() loaded
     fl  = S.floor(w, h, at, {set: 9 | 10, season})                    at(x, y) -> [kind, 0 to 1]   kinds: today's keys and ours
     lit = S.render(fl, sky, things, {season})                         things: tree, person, house, in scene texels, at their foot

   Review only: the game composes its own floor from the maps. */
'use strict';
const path = require('path'), L = require('./load10.js'), png = require('./png10.js');
const N = 256, REL = 2.4;
let P, K8, TL, G10, W;
function kit() { P = globalThis.PxLang; K8 = globalThis.PxKit8; TL = globalThis.TerrainLight6; G10 = globalThis.GroundRig10; W = globalThis.WeatherSky; }
function props() {
  for (const f of ['treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js', 'houseIsoRig.js', 'character/rig12/Art/characterIsoRig12.js', 'character/rig12/Art/characterIsoRig12.poses.js']) L.rig(f); kit();
}
const SKY = { noon: 12.5, sunset: 19.1, night: 22.75 };
const sky = (name) => { kit(); return W.at({ time: SKY[name] }); };

// ---- the tiles a scene can be laid from ----------------------------------------------------------------------------
const cache = new Map(), LAWN = path.join(L.RIGS, '..', '..', '..', 'Assets', '_Project', 'Art', 'Terrain');
/* what today's ground uses where this pass has a kind of its own: the woods stand on grass, the barrens are grass and sedge,
   a plot is a rectangle of dirt (read from the St Peters map) */
const TODAY = { woodsfloor: 'grass', heath: 'grass', tilled: 'dirt' };
function tile(set, key, step, variant, season) {
  const mine = set === 10 && G10.MATS[key], id = [mine ? 10 : 9, key, step, mine ? variant : 0, mine ? season : ''].join(); if (cache.has(id)) return cache.get(id);
  let o;
  if (mine) { const b = G10.build(key, step, { variant }); o = { t: b.tile, relief: b.relief, pals: b.roles.map(r => G10.ramp(r, season).map(P.h2r)), cls: b.roles.map(r => G10.ROLES[r][0]) }; }
  else if (key === 'lawn') { /* today's lawn has a colour map and nothing else: flat, and its colours laid on afterwards */ const im = png.read(path.join(LAWN, 'Lawn' + G10.STEPS[step] + '.png')).rgba, m = [0, 0, 0]; for (let i = 0; i < N * N; i++) for (let k = 0; k < 3; k++) m[k] += im[i * 4 + k] / N / N; const t = new P.Tile(N, N); t.fill(0, 2, 0); o = { t, relief: 1, pals: [Array(5).fill(m.map(Math.round))], cls: [TL.CL.VEG], raw: im, mean: m }; }
  else { const b = K8.build(TODAY[key] || key, step, { pass: 8 }), G = TL.gbuf(b.tile, { relief: b.relief }); o = { t: b.tile, relief: b.relief, pals: b.tile.pals, cls: Array.from(G.pc) }; }
  o.live = o.t.live || []; o.id = cache.size + 1; cache.set(id, o); return o;
}
// ---- the floor ---------------------------------------------------------------------------------------------------------
const vn = (x, y, s) => TL.vn ? TL.vn(x, y, s) : P.hash2(Math.floor(x), Math.floor(y), s);
/* ragged(x, y): plus or minus about 1, in clumps of a few texels: what frays every edge */
const ragged = (x, y, s) => (vn(x / 9, y / 7, 40 + s) - .5) * 1.3 + (vn(x / 3.2, y / 2.6, 50 + s) - .5) * .9;
function floor(w, h, at, o) {
  kit(); o = o || {}; const set = o.set || 10, season = o.season || 'summer', t = new P.Tile(w, h), cls = [], base = new Map(), raw = new Int32Array(w * h).fill(-1), raws = []; t.mark = new Uint32Array(w * h); t.live = []; const kinds = new Array(w * h);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = y * w + x, [key, v] = at(x, y), f = v + ragged(x, y, 3) * .16, step = f < .28 ? 0 : f < .75 ? 1 : 2, tx = x >> 8, ty = y >> 8;
    const s = tile(set, key, step, set === 10 && G10.MATS[key] ? Math.floor(P.hash2(tx, ty, 77) * G10.MATS[key].variants) : 0, season);
    let b = base.get(s); if (b == null) { b = t.pals.length; base.set(s, b); for (let p = 0; p < s.pals.length; p++) { t.pals.push(s.pals[p]); cls.push(s.cls[p]); t.live.push(s.live[p] ? 1 : 0); } if (s.raw) raws.push(s); }
    const j = (y & 255) * N + (x & 255); t.pal[i] = b + s.t.pal[j]; t.band[i] = s.t.band[j]; t.h[i] = s.t.h[j] * s.relief / REL; const k = s.t.mark[j]; t.mark[i] = k ? ((s.id * 64 + (ty & 7) * 8 + (tx & 7)) * 65536 + k) >>> 0 : 0;
    if (s.raw) raw[i] = raws.indexOf(s) * N * N + j; kinds[i] = key;
  }
  if (t.pals.length > 250) throw new Error('scene10: ' + t.pals.length + ' palettes');
  return { t, cls, w, h, raw, raws, kinds, season, set };
}
/* the maps of a floor. A road painted into fl.t first is in them */
function gbuf(fl) { return TL.gbuf(fl.t, { relief: REL, cls: fl.cls.concat(fl.t.pals.slice(fl.cls.length).map(() => null)), wrap: false }); }

// ---- what stands on it ------------------------------------------------------------------------------------------------------
const YEAR = { spring: 22, summer: 48, autumn: 68, winter: 104 };       // days of the tree rig's own year of 112
/* thing: {kind: 'tree', key, x, y, variant, u, size} · {kind: 'person', build, dir, x, y} · {kind: 'house', opts, dir, x, y, w, d, up} */
function stand(q, season, sk) {
  if (q.kind === 'tree') { const T = globalThis.TreeRig6, s = T.seasonAt(q.key, YEAR[season], q.u == null ? .5 : q.u), fr = T.frame(q.key, { variant: q.variant | 0, size: q.size, stage: q.stage, state: s.state }); return { rgba: T.light(fr, sk, { from: s.from, to: s.to, turn: s.turn, state: s.state }), w: fr.w, h: fr.h, px: fr.pivot[0], py: fr.pivot[1], sh: T.castShadow(fr, sk) }; }
  if (q.kind === 'person') { const C = globalThis.CharacterIso12, r = C.render({ build: q.build || 'fisher', clip: 'idle', frame: 0, dir: q.dir == null ? 4 : q.dir }); return { rgba: shade(r.rgba, sk), w: C.W, h: C.H, px: 40, py: 90, sh: silhouette(r.rgba, C.W, C.H, 40, 90, sk) }; }
  if (q.kind === 'house') { const H = globalThis.HouseIso, r = H.render(q.dir | 0, q.opts), a = r.rgba || r.data || r; return { rgba: shade(a, sk), w: H.W, h: H.H, px: 496, py: 676, sh: null }; }
  if (q.kind === 'yard') { const Y = globalThis.YardIso, r = Y.render(q.key, q.dir | 0, q.opts), a = r.rgba || r.data || r; return { rgba: shade(a, sk), w: Y.W, h: Y.H, px: Y.pivot.x, py: Y.pivot.y, sh: silhouette(a, Y.W, Y.H, Y.pivot.x, Y.pivot.y, sk) }; }
  throw new Error('scene10: ' + q.kind);
}
/* older sprites carry their own light: give them the hour's grade only, so they sit in the picture */
function shade(a, sk) {
  if (sk.grade === false) return a; const out = Uint8ClampedArray.from(a), h = (c) => P.h2r(c || '#ffffff'), kc = h(sk.kc), ac = h(sk.ac || '#000000'), wc = h(sk.wash), dim = Math.min(1, ((sk.sunI || 0) * .55 + (sk.skyI == null ? .6 : sk.skyI) * .75) * (sk.expo || 1)), low = Math.max(.42, Math.min(1, dim * 1.15));
  for (let i = 0; i < a.length; i += 4) { if (!a[i + 3]) continue; const u = (.3 * a[i] + .59 * a[i + 1] + .11 * a[i + 2]) / 255; for (let k = 0; k < 3; k++) { let v = a[i + k] * low; v += (ac[k] - v) * (sk.aa || 0) * (1 - u); v += (kc[k] - v) * (sk.ka || 0) * u; if (sk.wa) v += (wc[k] - v) * sk.wa; out[i + k] = v; } }
  return out;
}
const shear = (sk) => { const s = sk.sunF || [0, 0, 1]; if (!(sk.sunI > .02) || s[2] < .05) return null; const l = Math.min(2.4, Math.hypot(s[0], s[1]) / s[2]), m = Math.hypot(s[0], s[1]) || 1; return [-s[0] / m * l, -s[1] / m * l]; };
function silhouette(a, w, h, px, py, sk) { const q = shear(sk); if (!q) return null; const m = new Map(); for (let y = 0; y < py; y++) for (let x = 0; x < w; x++) if (a[(y * w + x) * 4 + 3]) m.set(Math.round(x - px + (py - y) * q[0]) + ',' + Math.round((py - y) * q[1]), 1); return { list: [...m.keys()].map(s => s.split(',').map(Number)) }; }
function render(fl, sk, things, o) {
  kit(); o = o || {}; const { w, h } = fl, lv = new Uint8Array(w * h), G = o.G || gbuf(fl), done = (things || []).map(q => [q, stand(q, fl.season, sk)]);
  const dark = (x, y, v) => { x = Math.round(x); y = Math.round(y); if (x >= 0 && y >= 0 && x < w && y < h && lv[y * w + x] < v) lv[y * w + x] = v; };
  for (const [q, s] of done) {
    if (s.sh && s.sh.list) for (const [x, y] of s.sh.list) dark(q.x + x, q.y + y, 2);
    else if (s.sh) for (let y = 0; y < s.sh.h; y++) for (let x = 0; x < s.sh.w; x++) if (s.sh.a[y * s.sh.w + x]) dark(q.x + s.sh.x0 + x, q.y + s.sh.y0 + y, 2);
    if (q.kind === 'house') { const e = shear(sk); for (let k = 0; k <= (e ? q.up : 0); k++) { const X = q.x + (e ? e[0] * k : 0), Y = q.y + (e ? e[1] * k : 0); for (let y = -q.d / 2; y <= q.d / 2; y++) for (const x of k % 6 ? [-q.w / 2, q.w / 2, -q.w / 2 + 1, q.w / 2 - 1] : Array.from({ length: q.w + 1 }, (_, n) => n - q.w / 2)) dark(X + x, Y + y, 2); } }
  }
  const lit = TL.relight(G, sk, { w, h, lv, frame: 0 });
  /* today's lawn: its own colours over the light its flat stand-in took */
  for (let i = 0; i < w * h; i++) if (fl.raw[i] >= 0) { const s = fl.raws[Math.floor(fl.raw[i] / N / N)], j = fl.raw[i] % (N * N); for (let k = 0; k < 3; k++) lit[i * 4 + k] = lit[i * 4 + k] * s.raw[j * 4 + k] / s.mean[k]; }
  const pic = o.over ? o.over(lit, lv, G) : lit, sh = new png.Sheet(w, h); sh.put(pic, w, h, 0, 0);
  for (const [q, s] of done.sort((a, b) => a[0].y - b[0].y)) sh.put(s.rgba, s.w, s.h, Math.round(q.x) - s.px, Math.round(q.y) - s.py);
  return sh.rgba;
}
module.exports = { floor, gbuf, render, props, sky, tile, ragged, SKY, REL, vn: (...a) => vn(...a), kit };
