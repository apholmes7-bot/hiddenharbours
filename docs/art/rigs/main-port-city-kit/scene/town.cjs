'use strict';
/* town.cjs: second- and third-row town buildings for Finnigan's Landing, as cells.
     const T = require('./town.cjs'); T.list(); T.make(name)
     node town.cjs <outDir> [names...]
   (px,py) = the pixel of the footprint's ground CENTRE; front = the row of the front wall's foot (front - py = d/2 * 20.57). */
const fs = require('fs'), path = require('path'), R = path.resolve(__dirname, '../..') + '/';
const S = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const DAY = { time: 14, cloud: .1, wind: .3 }, DUSK = { time: 20.75, cloud: .18, wind: .3 };
const Hst = require(R + 'nmc-main-street-plaza-kit/lib/host.cjs'), plaza = require(R + 'nmc-main-street-plaza-kit/lib/draw.cjs'), G = plaza.GLASS;
const hsh = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };

let HOST = null, CREEK = null, FISH = null, MISS = null;
const streetHost = () => { if (!HOST) { HOST = Hst.load(); require('./townExt.cjs')(HOST); } return HOST; };
const creekHost = () => { if (!CREEK) { const L = require(R + 'north-creek-bake/bakeLib.cjs'); CREEK = L.load(['north-creek-bake/shoreLaneLib.js', 'north-creek/nmcCreekHouses.js']); CREEK.SB = require(R + 'north-creek-bake/sceneBake.cjs'); require('./townHouses.cjs').ramps(CREEK, streetHost()); } return CREEK; };

/* the commonest tone a face, a material course (main-port-city-kit/render.cjs materialSteps) */
function materialSteps(fr, rgba) { const gb = fr.gb, counts = new Map(); for (let i = 0; i < gb.fid.length; i++) { if (!gb.a[i]) continue; const id = gb.fid[i] * 16 + gb.sb[i] + 8; let m = counts.get(id); if (!m) counts.set(id, m = new Map()); const j = 4 * i, t = rgba[j] << 16 | rgba[j + 1] << 8 | rgba[j + 2]; m.set(t, (m.get(t) || 0) + 1); }
  const best = new Map(); for (const [id, m] of counts) { let b = -1, bt = 0; for (const [t, n] of m) if (n > b) { b = n; bt = t; } best.set(id, bt); }
  for (let i = 0; i < gb.fid.length; i++) if (gb.a[i]) { const t = best.get(gb.fid[i] * 16 + gb.sb[i] + 8), j = 4 * i; rgba[j] = t >> 16; rgba[j + 1] = t >> 8 & 255; rgba[j + 2] = t & 255; } }

/* flat faces with clean shade: every face and course takes its commonest tone; on roofs, decks and walls a cast shadow is kept as one
   flat darker shape (its edge a majority vote, scraps under a size dropped), so the light pass's mottling goes and the shadow stays */
const BIG = /^(roof\.(plane|membrane|end)|roof$|ms\.wall|house\.|dormer\.face|porch\.floor|patio|deck\.boards|wall\.)/, WALLY = /^(ms\.wall|house\.|wall\.|awning)/;
function cleanDay(fr, rgba, noShade) { const gb = fr.gb, m = fr.mdl, W = fr.W, H = fr.H, N = W * H, lum = (t) => (t >> 16) * .3 + (t >> 8 & 255) * .59 + (t & 255) * .11, col = (i) => rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2];
  const big = m.TAGS.map(t => BIG.test(t || '')), wally = m.TAGS.map(t => WALLY.test(t || '')), grp = new Float64Array(N).fill(-1); for (let i = 0; i < N; i++) if (gb.a[i]) grp[i] = wally[gb.tg[i]] ? 1e6 + gb.tg[i] * 64 + (Math.round(gb.nx[i] * 2) + 2) * 8 + gb.mi[i] * 65536 : gb.fid[i];
  const hist = new Map(), key = (i, l) => (grp[i] * 256 + gb.mi[i]) * 64 + (gb.sb[i] + 8) * 3 + l + 1; for (let i = 0; i < N; i++) { if (grp[i] < 0) continue; const k = key(i, 0), t = col(i); let q = hist.get(k); if (!q) hist.set(k, q = new Map()); q.set(t, (q.get(t) || 0) + 1); }
  const top = new Map(); for (const [k, q] of hist) { let b = 0, bn = -1; for (const [t, n] of q) if (n > bn) { bn = n; b = t; } top.set(k, b); }
  let L = new Int8Array(N); if (!noShade) for (let i = 0; i < N; i++) if (grp[i] >= 0 && big[gb.tg[i]]) { const b = lum(top.get(key(i, 0))), v = lum(col(i)); L[i] = v < b * .87 ? -1 : v > b * 1.15 ? 1 : 0; }
  for (let p = 0; p < 3; p++) { const A = new Int8Array(L); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (grp[i] < 0 || !big[gb.tg[i]]) continue; let a = 0, b = 0, c = 0; for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (grp[j] !== grp[i]) continue; const l = L[j]; if (l < 0) a++; else if (l > 0) c++; else b++; } A[i] = a > b && a > c ? -1 : c > a && c > b ? 1 : 0; } L = A; }
  /* open the shapes: what hangs on by a thread of a pixel or two is let go */
  { const E = new Uint8Array(N), D = new Int8Array(N); for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!L[i]) continue; let ok = 1; for (let dy = -2; ok && dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (grp[j] === grp[i] && L[j] !== L[i]) { ok = 0; break; } } E[i] = ok; }
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (!E[i]) continue; for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (grp[j] === grp[i] && L[j] === L[i]) D[j] = L[i]; } } L = D; }
  const comps = new Map(), seen = new Uint8Array(N); for (let s0 = 0; s0 < N; s0++) { if (seen[s0] || !L[s0]) continue; const st = [s0], comp = []; seen[s0] = 1; let x0 = W, x1 = 0, y0 = H, y1 = 0; while (st.length) { const i = st.pop(), x = i % W, y = (i - x) / W; comp.push(i); x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + dx, Y = y + dy, j = Y * W + X; if (X < 0 || Y < 0 || X >= W || Y >= H || seen[j] || L[j] !== L[i] || grp[j] !== grp[i]) continue; seen[j] = 1; st.push(j); } }
    const wl = wally[gb.tg[s0]]; if (comp.length < (wl ? 110 : m.TAGS[gb.tg[s0]] === 'roof.membrane' ? 150 : 300) || Math.min(x1 - x0, y1 - y0) < (wl ? 4 : 3) || comp.length / Math.max(x1 - x0 + 1, y1 - y0 + 1) < (wl ? 8 : m.TAGS[gb.tg[s0]] === 'roof.membrane' ? 4.5 : 9.5) || ragged(comp)) for (const i of comp) L[i] = 0; else { const g = grp[s0]; let q = comps.get(g); if (!q) comps.set(g, q = []); q.push(comp); } }
  for (const q of comps.values()) { const small = q.filter(k => k.length < 900); if (small.length > 5) for (const comp of small) for (const i of comp) L[i] = 0; }
  /* a small island left out of a shape joins it */
  { const seen0 = new Uint8Array(N); for (let s0 = 0; s0 < N; s0++) { if (seen0[s0] || L[s0] || grp[s0] < 0 || !comps.has(grp[s0])) continue; const st = [s0], c = []; let nb = 0; seen0[s0] = 1; while (st.length) { const i = st.pop(); c.push(i); for (const j of [i - 1, i + 1, i - W, i + W]) { if (grp[j] !== grp[i]) continue; if (L[j]) nb = nb || L[j]; else if (!seen0[j]) { seen0[j] = 1; st.push(j); } } } if (nb && c.length < 400) for (const i of c) L[i] = nb; } }
  function ragged(comp) { if (comp.length < 400) return false; let e = 0; const l = L[comp[0]], g = grp[comp[0]]; for (const i of comp) for (const j of [i - 1, i + 1, i - W, i + W]) if (L[j] !== l && grp[j] === g) e++; return e * e / comp.length > 90; }
  const h2 = new Map(); for (let i = 0; i < N; i++) if (L[i]) { const k = key(i, L[i]), t = col(i), b = lum(top.get(key(i, 0))), v = lum(t); if (L[i] < 0 ? v >= b * .87 : v <= b * 1.15) continue; let q = h2.get(k); if (!q) h2.set(k, q = new Map()); q.set(t, (q.get(t) || 0) + 1); }
  const t2 = new Map(); for (const [k, q] of h2) { let b = 0, bn = -1; for (const [t, n] of q) if (n > bn) { bn = n; b = t; } t2.set(k, b); }
  for (let i = 0; i < N; i++) { if (grp[i] < 0) continue; let t = top.get(key(i, 0)); if (L[i]) { const v = t2.get(key(i, L[i])); if (v != null) t = v; } const j = i * 4; rgba[j] = t >> 16; rgba[j + 1] = t >> 8 & 255; rgba[j + 2] = t & 255; } }

/* the evening's rooms: a fixed seed deals every room window dark, dim, half-drawn or lit; shops go by the open list (one a shop bay) */
function rooms(fr, o) { const gb = fr.gb, m = fr.mdl, N = fr.W * fr.H, by = new Map(); for (let i = 0; i < N; i++) { const e = gb.em[i]; if (!gb.a[i] || !e) continue; const nm = m.EM[e] || ''; if (!/^(win|dim):/.test(nm)) continue; let q = by.get(e); if (!q) by.set(e, q = { e, nm, n: 0, x: 0, z0: 1e9, z1: -1e9, shop: false }); q.n++; q.x += -gb.X[i]; q.z0 = Math.min(q.z0, gb.Z[i]); q.z1 = Math.max(q.z1, gb.Z[i]); if (/^(shop|door)\./.test(m.TAGS[gb.tg[i]] || '')) q.shop = true; }
  const all = [...by.values()].map(q => Object.assign(q, { x: q.x / q.n })), room = all.filter(q => !q.shop && q.n > 3), st = new Map(), seed = o.seed || 1, dk = o.dark != null ? o.dark : .42;
  const ord = room.map(q => [hsh(Math.round(q.x * 10), Math.round(q.z0 * 10), seed), q]).sort((a, b) => a[0] - b[0]).map(q => q[1]), nd = Math.ceil(ord.length * dk); ord.forEach((q, k) => { if (k < nd) st.set(q.e, 'off'); else { const r = (k - nd) / Math.max(1, ord.length - nd); st.set(q.e, r < .27 ? 'blind' : r < .45 ? 'dim' : 'on'); } });
  let edge = -(o.w || 8) / 2; const shops = []; for (const b of o.bays || []) { if (b.s) shops.push([edge, edge + b.w]); edge += b.w || 0; } const open = o.open || [];
  for (const q of all.filter(q => q.shop)) { let k = shops.findIndex(([a, b]) => q.x >= a - .2 && q.x <= b + .2); const v = o.shopAll || (k >= 0 ? open[k] : o.doors) || 'off'; st.set(q.e, v); }
  return { st, by }; }
function glow(fr, o) { const { st, by } = rooms(fr, o), gb = fr.gb, N = fr.W * fr.H, keep = Uint16Array.from(gb.em), em = gb.em, out = {}; let any = 0;
  for (let i = 0; i < N; i++) { const s = st.get(em[i]); if (!em[i]) continue; if (!s || s === 'off') em[i] = 0; else any++; }
  if (!any) { for (let i = 0; i < N; i++) em[i] = keep[i]; return null; } const g = plaza.glassOverlay(fr).rgba; for (let i = 0; i < N; i++) em[i] = keep[i];
  const put = (i, c) => { g[i * 4] = c[0]; g[i * 4 + 1] = c[1]; g[i * 4 + 2] = c[2]; }, down = (i) => { const r = g[i * 4]; put(i, r === G.centre[0] ? G.mid : r === G.mid[0] ? G.edge : G.shade); };
  for (let i = 0; i < N; i++) { if (!g[i * 4 + 3]) continue; const s = st.get(em[i]), q = by.get(em[i]); if (s === 'dim') { down(i); } else if (s === 'blind') { const cut = q.z0 + (q.z1 - q.z0) * (.42 + .3 * hsh(q.e, 3, 9)); if (gb.Z[i] > cut) put(i, G.edge); } }
  return g; }

function shadowOf(ctx, fr, sky, zG, ax, ay) { const L = ctx.CoastalPass.light, pad = 440, f2 = { W: fr.W + 2 * pad, H: fr.H + 2 * pad, mdl: fr.mdl, C: Object.assign({}, fr.C, { ox: fr.C.ox + pad, oy: fr.C.oy + pad }) }, s = L.castShadow(f2, sky, { z: zG });
  let x0 = 1e9, x1 = -1, y0 = 1e9, y1 = -1; for (let y = 0; y < f2.H; y++) for (let x = 0; x < f2.W; x++) if (s.lv[y * f2.W + x] >= 2) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } if (x1 < 0) return null;
  const w = x1 - x0 + 1, h = y1 - y0 + 1, mask = new Uint8Array(w * h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) mask[y * w + x] = s.lv[(y + y0) * f2.W + x + x0] >= 2 ? 255 : 0; return { w, h, px: Math.round(ax + pad - x0), py: Math.round(ay + pad - y0), mask }; }

function cut(fr, arrs, ax, ay, extra) { const W = fr.W, H = fr.H, a = arrs[0]; let x0 = W, x1 = -1, y0 = H, y1 = -1; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (a[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  x0--; y0--; x1++; y1++; const w = x1 - x0 + 1, h = y1 - y0 + 1; const o = arrs.map(b => { if (!b) return null; const c = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) c.set(b.subarray(((y + y0) * W + x0) * 4, ((y + y0) * W + x0 + w) * 4), y * w * 4); return c; }); return { w, h, px: Math.round(ax - x0), py: Math.round(ay - y0), x0, y0, o }; }

/* binary alpha, and any pixel alone in its colour inside a surface goes to the colour round it (dusk only; day has the kits' own pass) */
function finish(ctx, fr, day, o) { const L = ctx.CoastalPass.light, dusk = L.relight(fr, ctx.WeatherSky.at(DUSK), { emit: () => 0, lights: [], outline: false }); cleanDay(fr, dusk, true); heal(fr, dusk);
  const im = { w: fr.W, h: fr.H, rgba: dusk }; plaza.flatten(im, plaza.wordMask(fr), fr); for (let i = 0; i < fr.W * fr.H; i++) dusk[i * 4 + 3] = day[i * 4 + 3]; 
  for (let i = 0; i < fr.W * fr.H; i++) if (day[i * 4 + 3] && !fr.gb.a[i]) { dusk[i * 4] = day[i * 4] * .4; dusk[i * 4 + 1] = day[i * 4 + 1] * .42; dusk[i * 4 + 2] = day[i * 4 + 2] * .55; } return dusk; }

function fromStores(ctx, def, fr, day, o, geo) { const { ec, nc, d, w, zG } = geo, ax = fr.C.ox + ec * S, ay = fr.C.oy - (nc * SE + zG * CE) * S, dusk = finish(ctx, fr, day, o), g = glow(fr, o), sh = shadowOf(ctx, fr, ctx.WeatherSky.at(DAY), zG, ax, ay), c = cut(fr, [day, dusk, g], ax, ay);
  const lamps = (fr.mdl.lamps || []).map(l => ({ x: Math.round(fr.C.ox - l.p[0] * S - c.x0), y: Math.round(fr.C.oy - (-l.p[1] * SE + l.p[2] * CE) * S - c.y0), kind: def.lampKind || (Math.abs(l.r - 3) < .01 ? 'gooseneck' : 'porch') }));
  return { name: def.name, w: c.w, h: c.h, px: c.px, py: c.py, front: Math.round(ay + d / 2 * SE * S - c.y0), day: c.o[0], dusk: c.o[1], glow: c.o[2], shadow: sh, rig: def.rig, version: def.version, metres: { w, d, h: geo.h }, storeys: geo.storeys, lamps, note: def.note }; }

/* slivers of trim that show through a roof (a fascia's top edge, a wall's head): the shingles beside them run on */
const POKE = /^(roof\.(fascia|rake|soffit)|wall\.|ms\.wall|face\.|house\.|gable\.barge)/, PLANE = /^(roof(\.(plane|membrane))?|gable\.barge)$/;
function healMap(fr) { if (fr.heal) return fr.heal; const gb = fr.gb, T = fr.mdl.TAGS, W = fr.W, H = fr.H, out = []; for (let y = 5; y < H - 5; y++) for (let x = 0; x < W; x++) { const i = y * W + x; const ti = T[gb.tg[i]] || ''; if (!gb.a[i] || !(POKE.test(ti) || PLANE.test(ti))) continue; let u = -1, d = -1; for (let k = 1; k < 4 && u < 0; k++) { const j = i - k * W; if (gb.a[j] && gb.fid[j] !== gb.fid[i] && PLANE.test(T[gb.tg[j]] || '')) u = j; } for (let k = 1; k < 4 && d < 0; k++) { const j = i + k * W; if (gb.a[j] && gb.fid[j] !== gb.fid[i] && PLANE.test(T[gb.tg[j]] || '')) d = j; } if (u >= 0 && d >= 0 && gb.fid[u] === gb.fid[d] && gb.fid[u] !== gb.fid[i]) out.push(i, u); } return fr.heal = out; }
const heal = (fr, rgba) => { const m = healMap(fr); for (let k = 0; k < m.length; k += 2) { const i = m[k] * 4, j = m[k + 1] * 4; rgba[i] = rgba[j]; rgba[i + 1] = rgba[j + 1]; rgba[i + 2] = rgba[j + 2]; } };
function tidy(fr, rgba, o) { const k = plaza.wordMask(fr); cleanDay(fr, rgba, o && o.evenRoof); heal(fr, rgba); plaza.flatten({ w: fr.W, h: fr.H, rgba }, k, fr); }
function street(def) { const c = streetHost(), o = Object.assign({ town: 1 }, def.opts), v = { name: def.name, route: 'stores', kind: 'msBlock', piece: 'msBlock', dir: 4, opts: o, scenes: new Set(['nmcMainStreet']) }, fr = c.NmcStores.frame('msBlock', 4, o), r = plaza.render(c, v);
  tidy(fr, r.rgba, o); const D = fr.mdl.dims; return fromStores(c, def, fr, r.rgba, o, { ec: 0, nc: o.d / 2, d: o.d, w: o.w, zG: 0, h: +D.h.toFixed(2), storeys: o.fl.slice() }); }
function house(def) { const c = creekHost(), o = def.opts, r = c.NmcStores.render('creekHouse', 4, Object.assign({ sky: c.WeatherSky.at(DAY), need: 0 }, o)), fr = r.fr, im = { w: r.w, h: r.h, rgba: r.rgba }; plaza.flatten(im, plaza.wordMask(fr), fr); tidy(fr, r.rgba, o); const b = o.parts[0], zG = -.5 + (o.lift || 0);
  return fromStores(c, def, fr, r.rgba, o, { ec: (b.e0 + b.e1) / 2, nc: (b.n0 + b.n1) / 2, d: b.n1 - b.n0, w: b.e1 - b.e0, zG, h: +(fr.mdl.dims.h).toFixed(2), storeys: def.storeys }); }

const DEFS = new Map(); const add = (d) => DEFS.set(d.name, d);
for (const d of require('./townBlocks.cjs')) add(Object.assign({ kind: 'street', rig: 'main-street/nmcMainStreet.js msBlock + main-port-city-kit/scene/townExt.cjs', version: '10-05 kit via nmc-main-street-plaza-kit pass' }, d));
for (const d of require('./townHouses.cjs').list) add(Object.assign({ kind: 'house', rig: 'north-creek/nmcCreekHouses.js creekHouse', version: '2026-10-02 kit via north-creek-bake flat pass' }, d));
for (const d of require('./townOthers.cjs').list) add(d);
const list = () => [...DEFS.keys()];
function make(name) { const d = DEFS.get(name); if (!d) throw Error('no cell ' + name); return d.kind === 'street' ? street(d) : d.kind === 'house' ? house(d) : d.make({ fromStores, finish, glow, cut, shadowOf, materialSteps, cleanDay, heal, hsh, S, SE, CE, DAY, DUSK, plaza, G }); }
module.exports = { list, make, DEFS, cleanDay, dbg: { creekHost, streetHost, DAY, DUSK } };
if (require.main === module) { const out = process.argv[2], names = process.argv.slice(3); fs.mkdirSync(out, { recursive: true });
  for (const n of names.length ? names : list()) { const c = make(n), f = path.join(out, n); fs.writeFileSync(f + '.png', Hst.png(c.w, c.h, c.day)); fs.writeFileSync(f + '-dusk.png', Hst.png(c.w, c.h, c.dusk)); if (c.glow) fs.writeFileSync(f + '-glow.png', Hst.png(c.w, c.h, c.glow));
    let sj = null; if (c.shadow) { const s = c.shadow, a = new Uint8ClampedArray(s.w * s.h * 4); for (let i = 0; i < s.mask.length; i++) if (s.mask[i]) a[i * 4 + 3] = 255; fs.writeFileSync(f + '-shadow.png', Hst.png(s.w, s.h, a)); sj = { w: s.w, h: s.h, px: s.px, py: s.py, file: n + '-shadow.png' }; }
    fs.writeFileSync(f + '.json', JSON.stringify(Object.assign({}, c, { day: undefined, dusk: undefined, glow: !!c.glow, shadow: sj }), null, 1)); console.log(n, c.w + 'x' + c.h, 'pivot', c.px, c.py, 'front', c.front); } }
