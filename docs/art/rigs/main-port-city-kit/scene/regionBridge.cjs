'use strict';
/* The region's two road bridges and the racetrack's fittings, as cells.   node regionBridge.cjs <outDir> [names...]
   Both road bridges are one design: the Nine Mile Creek road bridge (nmc-set-pieces-kit NmcSetPieces.routeBridge) turned east-west, its width
   opened out so that its road and walks meet the streets. It climbs from the street at either end to a 24 m middle span that a 12 m lobster
   boat passes under at the highest spring tide with her aerials up: 84 m of spans on six piers, and 42 m of stone-faced ramp at each end.
   The rig draws it level. Its deck is then lifted column by column along RISE, one pixel in sixteen on the slopes, so the steps are clean and
   every upright stays upright; piers, abutments and ramp walls are drawn at their own heights and laid under it. Two cells on one pivot:
   bridge goes under the traffic, bridge_near (the south parapet with its railing, lamps and newels) over it. The pivot is the middle of the
   roadway, on the water. rise(x) gives the metres a thing on the deck stands above the street, x metres from the middle.
   The racetrack's rail, grandstand, judges' stand and finishing post are built from the stores' shapes (plaza-stores/nmcStores.js) in
   the village houses' own trim, boards and shingles (north-creek-bake/shoreLaneLib.js). They stand on land. */
const fs = require('fs'), path = require('path');
const { RIGS, D, DAY, DUSK, steady, glowOf, trim, write } = require('./cells.cjs');
const lazy = (f) => { let v, d; return () => { if (!d) { v = f(); d = 1; } return v; }; };
const S = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const h2r = (h) => [1, 3, 5].map(k => parseInt(h.slice(k, k + 2), 16));
/* the shade a drawn piece throws by day on the level plane at height z: each of its faces (those `who` lets through) laid along the sun's ray onto that plane,
   so that a rail, a lamp or a flag throws its own shape with a clean edge. The mask's (px, py) is the frame's pixel (ax, ay). */
function castOn(L, fr, sky, z, ax, ay, who, bars) { const C = fr.C, s = L.toLocal(C, sky.sunW), T = fr.mdl.TAGS, kx = -s[0] / s[2], ky = -s[1] / s[2], polys = []; let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
  for (const f of fr.mdl.faces) { if (who && !who(T[f.ti] || '')) continue; const v = []; for (let k = 0; k < f.v.length; k++) { const a = f.v[k], b = f.v[(k + 1) % f.v.length], u = a[2] - z - .004, w = b[2] - z - .004; if (u >= 0) v.push(a); if (u * w < 0) { const t = u / (u - w); v.push([0, 1, 2].map(j => a[j] + (b[j] - a[j]) * t)); } } if (v.length < 3) continue;
    const q = v.map(p => { const X = p[0] + (p[2] - z) * kx, Y = p[1] + (p[2] - z) * ky; return [C.ox + (X * C.ct - Y * C.st) * C.S - ax, C.oy - ((X * C.st + Y * C.ct) * C.se + z * C.ce) * C.S - ay]; }); polys.push(q); for (const [x, y] of q) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } }
  if (!polys.length) return null; x0 = Math.floor(x0); y0 = Math.floor(y0); const w = Math.ceil(x1) - x0 + 1, h = Math.ceil(y1) - y0 + 1, mask = new Uint8Array(w * h);
  for (const q of polys) { let a = 1e9, b = -1e9; for (const p of q) { a = Math.min(a, p[1]); b = Math.max(b, p[1]); }
    for (let y = Math.ceil(a - .5); y <= b - .5; y++) { const Y = y + .5, X = []; for (let k = 0; k < q.length; k++) { const m = q[k], n = q[(k + 1) % q.length]; if ((m[1] <= Y) !== (n[1] <= Y)) X.push(m[0] + (n[0] - m[0]) * (Y - m[1]) / (n[1] - m[1])); } X.sort((m, n) => m - n); for (let k = 0; k + 1 < X.length; k += 2) { const e0 = Math.ceil(X[k] - .5), e1 = Math.ceil(X[k + 1] - .5); if (e1 > e0) mask.fill(255, (y - y0) * w + e0 - x0, (y - y0) * w + e1 - x0); } } }
  /* a chink or a pinhole between two shapes is closed, a whisker one row thick is cut (but not from a rail, whose bars are that thin), and a speck thrown by a finial or a bar's end is let go */
  const runs = (n, k, at, v, most) => { for (let a = 0; a < n; a++) for (let b = 0, s0 = -1; b <= k; b++) { if (b < k && mask[at(a, b)] === v) { if (s0 < 0) s0 = b; continue; } if (s0 > (v ? -1 : 0) && (v || b < k) && b - s0 <= most) for (let q = s0; q < b; q++) mask[at(a, q)] = 255 - v; s0 = -1; } }, row = (y, x) => y * w + x, col = (x, y) => y * w + x;
  runs(w, h, col, 0, 2); runs(h, w, row, 0, 2); if (!bars) runs(w, h, col, 255, 1); runs(w, h, col, 0, 2);
  for (const v of [0, 255]) { const seen = new Uint8Array(w * h); for (let k0 = 0; k0 < w * h; k0++) { if (mask[k0] !== v || seen[k0]) continue; const q = [k0]; let edge = false; seen[k0] = 1;
    for (let k = 0; k < q.length; k++) { const x = q[k] % w, y = q[k] / w | 0; if (!x || !y || x === w - 1 || y === h - 1) edge = true; for (const j of [x ? q[k] - 1 : -1, x < w - 1 ? q[k] + 1 : -1, q[k] - w, q[k] + w]) if (j >= 0 && j < w * h && mask[j] === v && !seen[j]) { seen[j] = 1; q.push(j); } } if (q.length < 16 && (v || !edge)) for (const k of q) mask[k] = 255 - v; } }
  return { w, h, px: -x0, py: -y0, mask }; }

/* the same frame with nothing in the sun's way: each face takes the light its own slope gives it. For parts thinner than the light maps can tell apart. */
const unshaded = (fr) => Object.assign({}, fr, { mdl: Object.assign({}, fr.mdl, { faces: [], sun: new Map() }) }), PLAIN = { emit: () => 0, lights: [], outline: false };

// ============================ THE BRIDGES ===================================================================================
/* heights above mean sea level: the street at 3.2, the water drawn at 0.9 (harbour.cjs), so 2.3 m shows, as at every quay wall. All of these before the deck is lifted */
const WL = .9, DECK = 3.2, SOFFIT = 2.5, SPAN = 84, LEN = 168, PIERS = [-36, -24, -12, 12, 24, 36], LAMPS = [...Array(13)].map((_, k) => k * 12 - 72), STREET = { w: 5.2, gutter: .3, walk: 1.5 };
/* the lift of the deck in pixels, x metres from the middle (regionLand.cjs has the rule, for everything that stands on it). CE * S pixels make a metre of height */
const { crown: RISE } = require('./regionLand.cjs'), rise = (x) => Math.round(RISE(x)) / (CE * S);
/* clear height over the highest and the lowest design tide, under the lowest point of the middle span */
const CLEAR = { at: SOFFIT + rise(12), springHigh: +(SOFFIT + rise(12) - 2.2).toFixed(2), mean: +(SOFFIT + rise(12)).toFixed(2), between: 24 - 1.2 };
/* the evening sky without its low rim of sun, as harbour.cjs has it: no bright line along a rail's top */
const evening = (h) => { const k = h.WeatherSky.at(DUSK); return Object.assign({}, k, { sunV: [k.sunV[0], k.sunV[1], 0] }); };
const GLASS = { lamp: '#ffe7ad', 'lamp:red': '#ff3a2a', 'lamp:green': '#2ee05a', 'lamp:white': '#ffffff' };       // the bridge's lanterns; the marker lamps of nmc-warm-glass
/* the marked passage is the middle span. Going up river, red is on the right hand (east) and green on the left. */
const NAV = [{ y: -10.6, c: 'green', m: 'lampG' }, { y: 0, c: 'white', m: 'lampW' }, { y: 10.6, c: 'red', m: 'lampR' }];
const setPieces = lazy(() => { const c = require(path.join(RIGS, 'nmc-buildings-bake/bake.cjs')).load(), P = c.NmcSetPieces, B = P.PIECES.routeBridge;
  /* the set pieces' box and stick, as that file writes them (local +x is the south face here, +y is east) */
  const F = (o, v, mat, b, tag, em) => o.push({ v, mat, b, db: 0, tag, em: em || null });
  const box = (o, x0, x1, y0, y1, z0, z1, mat, tag, em) => { F(o, [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]], mat, -.15, tag, em); F(o, [[x1, y1, z0], [x0, y1, z0], [x0, y1, z1], [x1, y1, z1]], mat, .15, tag, em);
    F(o, [[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]], mat, 0, tag, em); F(o, [[x0, y1, z0], [x0, y0, z0], [x0, y0, z1], [x0, y1, z1]], mat, -.3, tag, em); F(o, [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], mat, .1, tag, em); };
  /* a hooded lamp hung on the parapet's outer face: a back plate, an arm, a hood with a deeper brim, the lens in a cage of two bars, a foot */
  const navLamp = (o, x, y, z, m, c) => { const t = 'nav.' + c, a = x + .3; box(o, x, x + .06, y - .17, y + .17, z - .2, z + .3, 'cast', t + '.plate'); box(o, x + .04, a, y - .045, y + .045, z + .16, z + .24, 'cast', t + '.arm');
    box(o, a - .19, a + .19, y - .19, y + .19, z + .1, z + .19, 'cast', t + '.hood'); box(o, a - .12, a + .12, y - .12, y + .12, z + .19, z + .27, 'cast', t + '.hood');
    box(o, a - .125, a + .125, y - .125, y + .125, z - .22, z + .1, m, t + '.lens', 'lamp:' + c); box(o, a - .16, a + .16, y - .16, y + .16, z - .3, z - .22, 'cast', t + '.foot'); };
  /* the rig's abutments end on a dry bench at 2.2. These banks have none, so their stone goes down into the water, its courses level with the river wall's (harbour.cjs wall_granite) */
  const footings = (o, q) => { const top = o.filter(f => /^abutment/.test(f.tag)), z0 = Math.min(...top.flatMap(f => f.v.map(v => v[2])));
    for (const f of top) if (f.v.some(v => v[2] === z0)) { f.v = f.v.map(v => [v[0], v[1], v[2] === z0 ? q.pierBed : v[2]]); f.uv = f.uv.map((t, i) => [t[0], f.v[i][2] + .95]); } else { f.tex = f.uv = null; f.tag += '.cap'; } };
  /* the rig's lamp standards hold their cross-arm square to the road, for a road that runs away from the camera. On this one the near lantern would hide the far one behind the
     post, so each standard is given a quarter turn on its own foot: the arm lies along the parapet, both lanterns are seen, the basket hangs under the east one */
  const quarter = (o, q) => { const at = q.width / 2 - .22; for (const f of o) if (/^lamp\./.test(f.tag)) { const s = f.v[0][0] > 0 ? 1 : -1, m = f.v.reduce((a, v) => a + v[1], 0) / f.v.length, y = q.piers.reduce((a, b) => Math.abs(b - m) < Math.abs(a - m) ? b : a); f.v = f.v.map(v => [s * at - s * (v[1] - y), y + s * (v[0] - s * at), v[2]]); } };
  P.PIECES.cityBridge = Object.assign({}, B, { defaults: Object.assign({}, B.defaults, { nav: false, part: 'all', wall: 0 }), build(o) { const r = B.build(o); footings(r.faces, o); quarter(r.faces, o);
    if (o.part === 'deck') r.faces = r.faces.filter(f => !/^(pier|abutment|gauge)/.test(f.tag)); if (o.part === 'pier') r.faces = r.faces.filter(f => !/^newel/.test(f.tag));
    /* a ramp's south wall, in the rig's own ashlar, its courses level with the river wall's */
    if (o.wall) { const t = r.faces.find(f => /^pier/.test(f.tag) && f.tex), x = o.width / 2 + .06, v = [[x, -o.len / 2, DECK - .1], [x, o.len / 2, DECK - .1], [x, o.len / 2, DECK + o.wall], [x, -o.len / 2, DECK + o.wall]]; r.faces = [{ v, mat: 'granite', b: 0, db: 0, tag: 'ramp.wall', em: null, tex: t.tex, uv: v.map(p => [p[1] + o.len / 2, p[2] + .95]) }]; }
    for (const f of r.faces) if (f.tag === 'deck.sidewalk' && f.v.every(v => v[0] > 0)) f.tag = 'deck.southWalk'; if (o.nav) { for (const n of NAV) { navLamp(r.faces, o.width / 2, n.y, o.deck + .02, n.m, n.c); r.mats[n.m] = { ramp: P.RAMPS[n.m].slice() }; } } return r; } });
  P.FLAT.listed.cityBridge = P.FLAT.listed.routeBridge; P.FLAT.sunRes = 40;     // the thrown shapes are drawn by castOn, so the light maps need no finer grid than this
  return c; });
/* the pixels of each lantern's own glass: their middle, one lamp a lantern */
function lampsOf(fr, keep) { const gb = fr.gb, W = fr.W, by = new Map(), EM = fr.mdl.EM, T = fr.mdl.TAGS;
  for (let i = 0; i < W * fr.H; i++) { if (!gb.a[i] || !gb.em[i] || !keep(i)) continue; const t = T[gb.tg[i]], k = t + '|' + Math.round(gb.X[i] / .2) + '|' + Math.round(gb.Y[i] / .2); let q = by.get(k); if (!q) by.set(k, q = { t, e: EM[gb.em[i]], n: 0, x: 0, y: 0, X: 0, Y: 0 }); q.n++; q.x += i % W; q.y += i / W | 0; q.X += gb.X[i]; q.Y += gb.Y[i]; }
  const out = []; for (const q of by.values()) { const v = { t: q.t, e: q.e, n: q.n, x: q.x, y: q.y, X: q.X / q.n, Y: q.Y / q.n }, p = out.find(p => p.t === v.t && Math.hypot(p.X - v.X, p.Y - v.Y) < .5); if (p) { p.X = (p.X * p.n + v.X * v.n) / (p.n + v.n); p.Y = (p.Y * p.n + v.Y * v.n) / (p.n + v.n); p.n += v.n; p.x += v.x; p.y += v.y; } else out.push(v); }
  return out.map(q => ({ x: Math.round(q.x / q.n), y: Math.round(q.y / q.n), kind: /^nav/.test(q.t) ? 'navigation ' + q.e.slice(5) : /^newel/.test(q.t) ? 'newel lantern' : 'bridge lantern', lit: true, colour: GLASS[q.e] })).sort((a, b) => a.x - b.x || a.y - b.y); }
/* the level tops that take a shade by day, and what throws it there. The light maps are too coarse for a lamp's arm or a rail, so on these the lit and the shaded tone are drawn as two whole pictures and the
   thrown shape (castOn) says which of the two shows. The parapet's top leaves out its own railing, whose bars would be a line of ticks there. */
const TOPS = (D) => [[/^deck\.(sidewalk|southWalk)$/, D + .14, null], [/^deck\.parapet$/, D + .5, (t) => /^(lamp|newel)/.test(t)], [/^pier\..*cap$/, D - .72, null], [/^abutment.*cap$/, D - .27, null]];
function shadeTops(L, fr, sky, day, D) { const gb = fr.gb, W = fr.W, N = W * fr.H, T = fr.mdl.TAGS, open = unshaded(fr), draw = (k) => { const p = L.relight(open, k, PLAIN); steady(fr, p); return p; }, lit = draw(sky), dim = draw(Object.assign({}, sky, { sunW: [sky.sunW[0], sky.sunW[1], 0] }));
  for (const [re, z, who] of TOPS(D)) { const ok = T.map(t => re.test(t || '')), m = castOn(L, fr, sky, z, 0, 0, who) || { w: 0, h: 0, px: 0, py: 0 }; for (let i = 0; i < N; i++) if (gb.a[i] && ok[gb.tg[i]] && gb.nz[i] > .9 && Math.abs(gb.Z[i] - z) < .03) { const x = i % W + m.px, y = (i / W | 0) + m.py, s = x >= 0 && y >= 0 && x < m.w && y < m.h && m.mask[y * m.w + x] ? dim : lit; for (let a = i * 4, k = 0; k < 3; k++) day[a + k] = s[a + k]; } } }
/* its shade: on the water between the abutments, and on the ground beside the ramps, which is level with the street. Every face is lifted with the deck first, the long ones cut
   where the slope changes. What the bridge itself covers on the picture is left out, so that nothing is darkened twice. */
const BENDS = [-84, -82, -80, -42, -13, -9, -5, 5, 9, 13, 42, 80, 82, 84];
const slices = (v) => { const y0 = Math.min(...v.map(p => p[1])), y1 = Math.max(...v.map(p => p[1])), at = [y0, ...BENDS.filter(b => b > y0 + .01 && b < y1 - .01), y1], out = []; if (at.length < 3) return [v];
  const half = (v, c, s) => { const o = []; for (let k = 0; k < v.length; k++) { const a = v[k], b = v[(k + 1) % v.length], u = s * (a[1] - c), w = s * (b[1] - c); if (u >= 0) o.push(a); if (u * w < 0) { const t = u / (u - w); o.push(a.map((n, i) => n + (b[i] - n) * t)); } } return o; };
  for (let k = 0; k + 1 < at.length; k++) { const q = half(half(v, at[k], 1), at[k + 1], -1); if (q.length > 2) out.push(q); } return out; };
function bridgeShade(L, fr, sky, px, py, cover) { const T = fr.mdl.TAGS, near = (y) => LAMPS.reduce((a, b) => Math.abs(b - y) < Math.abs(a - y) ? b : a), faces = [];
  for (const f of fr.mdl.faces) { const t = T[f.ti] || '', up = /^lamp/.test(t); if (/^nav/.test(t)) continue; for (const v of up ? [f.v] : slices(f.v)) { const y = up ? near(v.reduce((a, p) => a + p[1], 0) / v.length) : 0; faces.push({ ti: f.ti, v: v.map(p => [p[0], p[1], p[2] + RISE(up ? y : p[1]) / (CE * S)]) }); } }
  for (const s of [-1, 1]) { const x = fr.built.s.width / 2, a = s * SPAN / 2, b = s * LEN / 2; for (const X of [-x, x]) faces.push({ ti: 0, v: [[X, a, DECK - .3], [X, b, DECK - .3], [X, b, DECK], [X, a, DECK + rise(a)]] }); }
  const f2 = { C: fr.C, mdl: { TAGS: T, faces } }, a = castOn(L, f2, sky, WL, px, py), b = castOn(L, f2, sky, DECK - .02, px, py), h = SPAN / 2 * S - 38, pts = [];          // the ground's shade begins at the abutment's inner face, 38 px in
  let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; const put = (q, ok) => { for (let y = 0; y < q.h; y++) for (let x = 0; x < q.w; x++) { if (!q.mask[y * q.w + x]) continue; const X = x - q.px, Y = y - q.py; if (!ok(X) || cover(X, Y)) continue; if (X < x0) x0 = X; if (X > x1) x1 = X; if (Y < y0) y0 = Y; if (Y > y1) y1 = Y; pts.push(X, Y); } };
  put(a, X => X >= -h && X < h); put(b, X => X < -h || X >= h);
  const w = x1 - x0 + 1, H = y1 - y0 + 1, mask = new Uint8Array(w * H); for (let i = 0; i < pts.length; i += 2) mask[(pts[i + 1] - y0) * w + pts[i] - x0] = 255; return { w, h: H, px: -x0, py: -y0, mask }; }
/* the whole bridge on one sheet: under it the piers, the abutments and the ramps' walls, then the level deck lifted into place */
function bridge(name) { const c = setPieces(), P = c.NmcSetPieces, L = c.CoastalPass.light, road = (STREET.w + 2 * STREET.gutter) / SE, width = road + 2 * (.15 + STREET.walk / SE + .45), day = c.WeatherSky.at(DAY), dusk = evening(c);
  const draw = (o) => { const D = o.deck || DECK, q = Object.assign({ len: LEN, piers: LAMPS, road, width, deck: D, soffit: D - DECK + SOFFIT, pierLen: width + 2, pierBed: -1.2, lamps: true, baskets: true, nav: false, gauge: false, flat: true, flatPass: true, lit: 0, outline: false }, o), fr = P.frame('cityBridge', 6, q), gb = fr.gb;
    /* the frame lets a face as long as this one run a pixel past its end */
    for (let i = 0; i < fr.W * fr.H; i++) if (gb.a[i] && Math.abs(gb.Y[i]) > q.len / 2 && !/^newel/.test(fr.mdl.TAGS[gb.tg[i]])) gb.a[i] = 0;
    const A = P.relight(fr, day, { lit: 0, flatPass: true }), B = P.relight(fr, dusk, { lit: 0, flatPass: true }); steady(fr, A); steady(fr, B); if (!o.wall) shadeTops(L, fr, day, A, D);
    return { fr, gb, A, B, W: fr.W, H: fr.H, px: fr.cell.px, py: fr.cell.py - Math.round(WL * CE * S), tag: (i) => fr.mdl.TAGS[gb.tg[i]] || '' }; };
  const done = (d) => { d.fr.mdl.sun.clear(); d.fr.mdl.ao = null; };          // the light maps are let go: they are the most of its memory
  const full = draw({ part: 'deck', nav: true }), bare = draw({ part: 'deck', lamps: false }), W = full.W, up = Math.ceil(RISE(0)) + 4, down = Math.ceil(3.4 * S), H = full.H + up + down, px = full.px, py = full.py + up, N = W * H;
  const layer = () => ({ A: new Uint8ClampedArray(N * 4), B: new Uint8ClampedArray(N * 4), G: new Uint8ClampedArray(N * 4), wet: new Uint8Array(N), lamps: [] }), far = layer(), near = layer();
  /* one pixel of a drawing laid on a layer, `lift` pixels up and `dx` along */
  const lay = (to, d, i, dx, lift) => { const x = i % d.W - d.px + px + dx, y = (i / d.W | 0) - d.py + py - lift; if (x < 0 || y < 0 || x >= W || y >= H) return; const j = y * W + x, a = j * 4; for (let k = 0; k < 3; k++) { to.A[a + k] = d.A[i * 4 + k]; to.B[a + k] = d.B[i * 4 + k]; } to.A[a + 3] = to.B[a + 3] = 255; to.wet[j] = d.gb.Z[i] < WL && !lift ? 1 : 0; const e = d.gb.em[i]; if (e) to.G.set([...h2r(GLASS[d.fr.mdl.EM[e]]), 255], a); else to.G[a + 3] = 0; };
  const col = (d, i) => (i % d.W - d.px + .5) / S, each = (d, f) => { for (let i = 0; i < d.W * d.H; i++) if (d.gb.a[i]) f(i, col(d, i), d.tag(i)); };
  /* piers, each drawn at the height the deck has there */
  for (const y of [12, 24, 36]) { const d = draw({ part: 'pier', len: 20, piers: [0], deck: DECK + rise(y), gauge: true }); each(d, (i, x, t) => { if (/^(pier|gauge)/.test(t)) for (const s of [-1, 1]) lay(far, d, i, s * y * S, 0); }); done(d); }
  { const n = 12, d = draw({ part: 'pier', len: 2 * n, piers: [], deck: DECK + rise(SPAN / 2) }); each(d, (i, x, t) => { if (/^abutment/.test(t) && d.gb.Z[i] >= DECK) lay(far, d, i, (x < 0 ? -1 : 1) * (SPAN / 2 - n) * S, 0); }); done(d); }
  { const len = (LEN - SPAN) / 2, d = draw({ part: 'pier', len, piers: [0], deck: DECK, wall: 4 }), s = (SPAN + len) / 2; each(d, (i, x) => { for (const m of [-s, s]) if ((d.gb.Z[i] - DECK) * CE * S <= RISE(m + x) + 1) lay(far, d, i, m * S, 0); }); done(d); }
  /* the deck: its girders and slab show between the abutments only, on the ramps the wall stands in their place */
  const south = (d) => d.fr.mdl.faces.map(f => { const t = d.fr.mdl.TAGS[f.ti] || ''; return /^nav/.test(t) || (/^(lamp|newel|deck\.railing|deck\.parapet)/.test(t) && f.v.every(v => v[0] > 0)); });
  const sf = south(full), sb = south(bare), post = (t) => /^(lamp|nav)/.test(t), skip = (x, t) => Math.abs(x) > SPAN / 2 && /^deck\.(girder|slab)/.test(t);
  each(bare, (i, x, t) => { if (!skip(x, t)) lay(sb[bare.gb.fid[i]] ? near : far, bare, i, 0, Math.round(RISE(x))); }); each(full, (i, x, t) => { if (!post(t) && !skip(x, t)) lay(sf[full.gb.fid[i]] ? near : far, full, i, 0, Math.round(RISE(x))); });
  const lift = (i, t) => { const y = full.gb.Y[i], of = /^nav/.test(t) ? NAV.map(n => n.y) : LAMPS; return Math.round(RISE(of.reduce((a, b) => Math.abs(b - y) < Math.abs(a - y) ? b : a))); };
  each(full, (i, x, t) => { if (post(t)) lay(sf[full.gb.fid[i]] ? near : far, full, i, 0, lift(i, t)); });
  for (const [to, m] of [[far, false], [near, true]]) to.lamps = lampsOf(full.fr, i => sf[full.gb.fid[i]] === m).map(l => { const x = (l.x - full.px + .5) / S, of = /^nav/.test(l.kind) ? NAV.map(n => n.y) : LAMPS, q = /^newel/.test(l.kind) ? x : of.reduce((a, b) => Math.abs(b - x) < Math.abs(a - x) ? b : a); return Object.assign(l, { y: l.y + up - Math.round(RISE(q)) }); });
  const half = (nm, q, m) => { let x0 = W, x1 = -1, y0 = H, y1 = -1; for (let j = 0; j < N; j++) if (q.A[j * 4 + 3]) { const x = j % W, y = j / W | 0; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } y0 = Math.min(y0, py); y1 = Math.max(y1, py);
    const w = x1 - x0 + 1, h = y1 - y0 + 1, pick = (a, n, T) => { const o = new T(w * h * n); for (let y = 0; y < h; y++) o.set(a.subarray(((y + y0) * W + x0) * n, ((y + y0) * W + x0 + w) * n), y * w * n); return o; };
    return { name: nm, w, h, px: px - x0, py: py - y0, front: py - y0, day: pick(q.A, 4, Uint8ClampedArray), dusk: pick(q.B, 4, Uint8ClampedArray), glow: pick(q.G, 4, Uint8ClampedArray), below: m ? null : pick(q.wet, 1, Uint8Array), shadow: null, lamps: q.lamps.map(l => Object.assign(l, { x: l.x - x0, y: l.y - y0 })),
      rig: 'nmc-set-pieces-kit NmcSetPieces.routeBridge dir 6, lifted to a crown', version: P.VERSION, metres: { L: LEN, W: +(width * SE).toFixed(2), H: +(DECK + rise(0)).toFixed(2) }, storeys: [],
      waterline: m ? null : { kind: 'mask', aboveMeanSeaM: WL, showingM: +(DECK - WL).toFixed(2) }, clearanceM: CLEAR, pivotIs: 'the middle of the roadway, on the water plane' }; };
  const a = half(name, far, false), b = half(name + '_near', near, true); b.shadow = bridgeShade(L, full.fr, day, full.px, full.py, (X, Y) => { const x = X + px, y = Y + py; return x >= 0 && y >= 0 && x < W && y < H && (far.A[(y * W + x) * 4 + 3] > 0 || near.A[(y * W + x) * 4 + 3] > 0); });
  done(full); done(bare); return [a, b]; }
/* both halves come out of one drawing: the one not asked for is kept until it is */
const kept = new Map(), SPANS = ['bridge'];
const span = (n) => { if (!kept.has(n)) { const base = n.replace(/_near$/, ''); for (const c of bridge(base)) kept.set(c.name, c); } const c = kept.get(n); kept.delete(n); return c; };

// ============================ THE RACETRACK =================================================================================
/* e east, n north, z up, metres; the front wall's foot is on n = 0. Trim, boards and shingles are the village houses' own. */
const track = lazy(() => { const front = require('./front.cjs'), h = front.host(), NS = h.NmcStores, V = require(path.join(RIGS, 'north-creek-bake/bakeLib.cjs')).load(['north-creek-bake/shoreLaneLib.js']).NmcStores;
  const { F, box, plate, flat, stick } = NS.lib, { def, slope } = h.CityLandmarks.lib, { roofSh } = V.lib.TEX, { vboard } = NS.lib.TEX;
  for (const [k, v] of [['trim', 'trimW'], ['boards', 'barn'], ['roof', 'roofA'], ['clap', 'clapW'], ['plank', 'cedarN'], ['door', 'navy'], ['foot', 'stoneW']]) NS.RAMP['race.' + k] = V.RAMP[v] || NS.RAMP[v];
  const px = 1 / (S * CE), clap = (u, v) => (v / (5 * px) % 1 + 1) % 1 < .2 ? -1 : 0, plankE = (u) => (u % .22 + .22) % .22 < .032 ? -1 : 0, plankN = (u, v) => plankE(v);     // clapboards five pixel rows to the weather
  const TR = 'race.trim', BD = 'race.boards', PL = 'race.plank', RF = 'race.roof';
  /* the white inside rail: 4 m of it on two posts, `turn` degrees from east toward north. It follows the line painted on the ground, so its
     length and its turn are the plan's: the ground is 32 px to the metre both ways, and what the camera takes off its north-south run is put back.
     The bars run 7 cm past each end, so that a chain whose steps come out at anything from 4 to 4.14 m still joins */
  def('race_rail', 'Racetrack rail', [-2.2, 2.2, -2.2, 2.2], function (C) { const a = (C.s.o.turn || 0) * Math.PI / 180, L = 4, P = (u, z) => [Math.cos(a) * u, Math.sin(a) * u / SE, z];
    for (const u of [-1, 1]) { const [e, n] = P(u, 0); box(C, e - .095, e + .095, n - .095, n + .095, 0, 1.14, TR, { tag: 'rail.post', topB: 1 }); } for (const [z, t] of [[1, .1], [.52, .08]]) stick(C, P(-L / 2 - .07, z), P(L / 2 + .07, z), t, TR, { tag: 'rail.bar' + (z < 1 ? '.low' : '') }); C.dims = { w: L, d: .19, h: 1.14, floor: 0 }; });
  /* the grandstand: five benches in two blocks either side of a stair, on a boarded base, under a shed roof that falls to the back */
  def('race_stand', 'Racetrack grandstand', [-7.6, 7.6, -1.2, 5.8], function (C) { const W = 7, zf = .6, n0 = 1.1, go = .62, up = .32, rows = 5, D = 4.95, zr = 5.98, zb = 5.05, Z = (n) => zr + (zb - zr) * (n - .45) / (D - .45);
    box(C, -W - .02, W + .02, 0, .1, 0, zf - .08, BD, { tag: 'wall.base', s: { tex: vboard, b: 1 } }); box(C, -W - .05, W + .05, -.06, n0, zf - .08, zf, PL, { tag: 'floor.walk', topTex: plankN, s: { mat: TR } });
    for (let i = 0; i < rows; i++) { const n = n0 + go * i, z = zf + up * i; if (i) box(C, -W, W, n, n + .06, z - up, z, BD, { tag: 'floor.riser', b: -1 }); flat(C, -W, W, n, i < rows - 1 ? n + go : D, z, PL, { tag: 'floor.tier', b: -1 });
      for (const [a, b] of [[-W + .25, -.75], [.75, W - .25]]) { box(C, a, b, n + .26, n + .56, z + .38, z + .45, PL, { tag: 'bench.seat', topB: 1 }); for (let k = 0; k <= 4; k++) { const e = a + .15 + (b - a - .3) * k / 4; box(C, e - .04, e + .04, n + .32, n + .5, z, z + .38, PL, { tag: 'bench.leg', b: -1 }); } }
      if (i) box(C, -.55, .55, n - .32, n, z - up, z - up / 2, PL, { tag: 'stair.tread', topB: 1 }); }
    for (const s of [-1, 1]) { const e = s * (W - .09); for (let i = -1; i < rows; i++) box(C, e - .05, e + .05, i < 0 ? .1 : n0 + go * i, i < 0 ? n0 : i < rows - 1 ? n0 + go * (i + 1) : D, 0, zf + up * Math.max(0, i) + .82, BD, { tag: 'wall.end', top: TR, s: i < 0 ? { mat: TR } : null }); }
    box(C, -W, W, D - .08, D, 0, zb - .1, BD, { tag: 'wall.back' });
    for (let i = 0; i < 3; i++) box(C, -.7, .7, -.84 + i * .28, 0, i * .2, .2 + i * .2, PL, { tag: 'stair.front', topB: 1 });
    for (const s of [-1, 1]) { for (const e of [.75, 2.45, 3.93, 5.42, W - .1]) stick(C, [s * e, .06, zf], [s * e, .06, zf + .95], .09, TR, { tag: 'rail.post' }); for (const z of [.42, .92]) stick(C, [s * .75, .06, zf + z], [s * (W - .05), .06, zf + z], z > .5 ? .1 : .07, TR, { tag: 'rail.bar' }); }
    for (const e of [-W + .1, -2.45, 2.45, W - .1]) { box(C, e - .1, e + .1, .4, .6, zf, zr - .1, TR, { tag: 'post.front' }); for (const s of [-1, 1]) if (Math.abs(e + s * .7) < W) stick(C, [e, .5, zr - .95], [e + s * .7, .5, zr - .22], .09, TR, { tag: 'post.brace' }); }
    /* seen this flat a shingle course is about three pixel rows: drawn at four, one of them the joint, so that no course loses its line */
    const fall = Math.atan2(zr - zb, D - .45), row = 4 / (S * (SE * Math.cos(fall) - CE * Math.sin(fall))), courses = (u, v) => { const k = Math.floor(v / row); return roofSh(u, k * .2 + (v / row - k < .25 ? .01 : .1)); };
    box(C, -W - .1, W + .1, .4, .55, zr - .3, zr - .08, TR, { tag: 'roof.beam' }); slope(C, [[-W - .4, .1, Z(.1)], [W + .4, .1, Z(.1)], [W + .4, D + .4, Z(D + .4)], [-W - .4, D + .4, Z(D + .4)]], RF, courses);
    box(C, -W - .4, W + .4, .03, .1, Z(.1) - .22, Z(.1) + .02, TR, { tag: 'roof.fascia' }); for (const s of [-1, 1]) stick(C, [s * (W + .4), .08, Z(.08) - .06], [s * (W + .4), D + .4, Z(D + .4) - .06], .14, TR, { tag: 'roof.rake' }); C.dims = { w: 14, d: 5, h: +Z(.1).toFixed(2), floor: zf }; });
  /* the judges' stand: a clapboarded room below, an open gallery over it with a rail and a hipped roof, a stair up the east side */
  def('race_judge', 'Judges\u2019 stand', [-2.2, 3.2, -1, 4], function (C) { const w = 1.5, D = 3, z1 = 2.55, zr = 5.1;
    box(C, -w - .05, w + .05, -.05, D + .05, 0, .16, 'race.foot', { tag: 'wall.foot' }); box(C, -w, w, 0, D, .16, z1 - .1, 'race.clap', { tag: 'wall.lower', tex: clap }); for (const e of [-w, w - .14]) box(C, e, e + .14, -.03, 0, .16, z1 - .1, TR, { tag: 'wall.corner' });
    box(C, -.98, -.02, -.05, 0, .16, 2.26, TR, { tag: 'door.case' }); plate(C, -.88, -.12, -.055, .16, 2.16, 'race.door', { tag: 'door.leaf', tex: vboard }); box(C, -1.02, .02, -.35, 0, 0, .16, 'race.foot', { tag: 'steps' });
    box(C, .3, 1.22, -.05, 0, 1.05, 1.98, TR, { tag: 'win.case' }); plate(C, .38, 1.14, -.055, 1.13, 1.9, 'glass', { tag: 'win.glass', em: 'win:' + (C.win++) }); box(C, .74, .78, -.07, -.05, 1.13, 1.9, TR, { tag: 'win.sash' }); box(C, .38, 1.14, -.07, -.05, 1.5, 1.54, TR, { tag: 'win.sash' });
    box(C, -w - .22, w + .22, -.25, D + .1, z1 - .1, z1, PL, { tag: 'floor.gallery', topB: -2, topTex: plankE, s: { mat: TR } }); box(C, -w - .1, w + .1, -.18, -.12, z1, z1 + .56, 'race.clap', { tag: 'wall.panel', tex: clap });
    for (const e of [-w - .15, w + .15]) for (const n of [-.15, D]) box(C, e - .07, e + .07, n - .07, n + .07, z1, zr, TR, { tag: 'post.corner' });
    const bar = (a, b) => { for (const z of [.58, .92]) stick(C, [a[0], a[1], z1 + z], [b[0], b[1], z1 + z], z > .9 ? .1 : .06, TR, { tag: 'rail.bar' }); }; bar([-w - .15, -.15], [w + .15, -.15]); bar([-w - .15, -.15], [-w - .15, D]); bar([-w - .15, D], [w + .15, D]); bar([w + .15, -.15], [w + .15, 1.95]);
    for (const e of [-.83, 0, .83]) stick(C, [e, -.15, z1], [e, -.15, z1 + .92], .07, TR, { tag: 'rail.post' });
    box(C, -1.15, 1.15, .5, .95, z1 + .72, z1 + .78, PL, { tag: 'table.top' }); for (const e of [-1.05, .97]) box(C, e, e + .08, .6, .85, z1, z1 + .72, PL, { tag: 'table.leg' }); box(C, -.75, -.4, .6, .85, z1 + .78, z1 + .8, TR, { tag: 'table.book' }); box(C, .5, .72, .62, .84, z1 + .78, z1 + 1, 'brass', { tag: 'table.bell' });
    const k = 11, run = 2.2; for (let i = 0; i < k; i++) box(C, w + .335, w + 1.115, -.2 + run * i / k, -.2 + run * (i + 1) / k + .03, z1 * (i + 1) / (k + 1) - .07, z1 * (i + 1) / (k + 1), PL, { tag: 'stair.tread', topB: 1 }); box(C, w + .19, w + 1.15, 2, D + .1, z1 - .1, z1, PL, { tag: 'stair.landing' }); for (const e of [w + .3, w + 1.1]) for (const n of [2.1, D]) box(C, e - .06, e + .06, n - .06, n + .06, 0, z1 - .1, TR, { tag: 'stair.post' });
    for (const e of [w + .28, w + 1.17]) stick(C, [e, -.2, .1], [e, 2, z1 - .08], .1, TR, { tag: 'stair.string' }); { const e = w + 1.17; for (const [n, z] of [[-.15, .15], [.95, z1 / 2 + .02], [2.05, z1]]) stick(C, [e, n, z], [e, n, z + .95], .08, TR, { tag: 'stair.rail' }); stick(C, [e, -.15, 1.08], [e, 2.05, z1 + .92], .08, TR, { tag: 'stair.rail' }); stick(C, [e, 2.05, z1 + .92], [e, D, z1 + .92], .08, TR, { tag: 'stair.rail' }); stick(C, [w + .15, D, z1 + .92], [e, D, z1 + .92], .08, TR, { tag: 'stair.rail' }); }
    const o = .32, x = w + .15 + o, na = -.15 - o, nb = D + o, q = { m: (na + nb) / 2, zr: zr + 1.05 }, K = [[-x, na, zr], [x, na, zr], [x, nb, zr], [-x, nb, zr]], A = [0, q.m, q.zr]; for (let i = 0; i < 4; i++) { slope(C, [K[i], K[(i + 1) % 4], A], RF, roofSh); stick(C, [K[i][0] * .94, q.m + (K[i][1] - q.m) * .94, zr + (i < 2 ? .09 : .015)], [0, q.m, q.zr + .02], .08, RF, { tag: 'roof.ridge', b: -2 }); }
    box(C, -x, x, na - .06, na, zr - .24, zr, TR, { tag: 'roof.fascia' }); stick(C, [0, q.m, q.zr - .1], [0, q.m, q.zr + 1.5], .06, TR, { tag: 'flag.pole' }); F(C, [[0, q.m, q.zr + .95], [.5, q.m - .06, q.zr + .9], [.95, q.m + .03, q.zr + 1], [.95, q.m + .03, q.zr + 1.4], [.5, q.m - .06, q.zr + 1.32], [0, q.m, q.zr + 1.42]], 'race.boards', { tag: 'flag.cloth', b: 1 });
    C.dims = { w: 3, d: 3, h: +q.zr.toFixed(2), floor: z1 }; });
  /* the finishing post: a white post in a stone block, two red bands, a red and white roundel over it */
  def('race_post', 'Finishing post', [-.7, .7, -.6, .6], function (C) { const H = 3.6, zc = H + .46; box(C, -.26, .26, -.26, .26, 0, .22, 'race.foot', { tag: 'post.block' }); for (const [a, b, m] of [[.22, 1.1, TR], [1.1, 1.55, 'red'], [1.55, 2.6, TR], [2.6, 3.05, 'red'], [3.05, H, TR]]) box(C, -.09, .09, -.09, .09, a, b, m, { tag: 'post.shaft' });
    const disc = (r, n, m, b) => { const Q = Array.from({ length: 16 }, (_, i) => { const a = (i + .5) / 16 * 2 * Math.PI; return [Math.cos(a) * r, n, zc + Math.sin(a) * r]; }); F(C, Q, m, { tag: 'post.roundel', b: b || 0 }); return Q; }; const a = disc(.5, -.07, 'red'), b = a.map(p => [p[0], .03, p[2]]); for (let i = 0; i < 16; i++) { const j = (i + 1) % 16; F(C, [a[j], a[i], b[i], b[j]], 'red', { tag: 'post.roundel' }); } F(C, b.slice().reverse(), 'red', { tag: 'post.roundel' }); disc(.33, -.08, TR); disc(.16, -.09, 'red'); C.dims = { w: 1, d: .5, h: +(zc + .5).toFixed(2), floor: 0 }; });
  return h; });
/* by day: a part's faces that look the same way share one tone, so that no post or bench leg is darker than the next; a roof's hips take one tone all round */
function even(fr, rgba, re) { const gb = fr.gb, N = fr.W * fr.H, ok = fr.mdl.TAGS.map(t => re.test(t || '')), by = new Map(), all = fr.mdl.TAGS.map(t => /ridge/.test(t || '')), key = (i) => all[gb.tg[i]] ? 'ridge' : [gb.tg[i], gb.mi[i], gb.sb[i], Math.round(gb.nx[i] * 3), Math.round(gb.ny[i] * 3), Math.round(gb.nz[i] * 3)].join();
  for (let i = 0; i < N; i++) { if (!gb.a[i] || !ok[gb.tg[i]]) continue; const k = key(i), c = rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]; let q = by.get(k); if (!q) by.set(k, q = new Map()); q.set(c, (q.get(c) || 0) + 1); }
  for (const [k, q] of by) by.set(k, [...q].sort((a, b) => b[1] - a[1])[0][0]); for (let i = 0; i < N; i++) if (gb.a[i] && ok[gb.tg[i]]) { const c = by.get(key(i)); rgba[i * 4] = c >> 16; rgba[i * 4 + 1] = c >> 8 & 255; rgba[i * 4 + 2] = c & 255; } }
const EVEN = /^(rail|post|stair|bench|floor\.(riser|gallery)|wall\.(corner|foot|end|base|panel)|door|win|steps|table|flag|roof\.(beam|fascia|rake|ridge))/;
/* one piece as a cell, the way front.cjs draws the stores' kinds */
const race = (kind, opts, storeys) => (name) => { const h = track(), o = opts || {}, r = D.render(h, { route: 'stores', kind, piece: kind, dir: 4, name, opts: o, scenes: new Set(['nmcMainStreet']) }), fr = h.NmcStores.frame(kind, 4, o), L = h.CoastalPass.light, m = fr.mdl.dims, sky = h.WeatherSky.at(DAY);
  if (/^race_rail$/.test(kind)) r.rgba.set(L.relight(unshaded(fr), sky, PLAIN)); else { require('./town.cjs').cleanDay(fr, r.rgba);
    /* the flattening above takes the thin side of a stair's string for a tread: the string and its rail go back to the light's own tone */
    const p = L.relight(fr, sky, PLAIN), thin = fr.mdl.TAGS.map(t => /^stair\.(string|rail|post)/.test(t || '')); for (let i = 0; i < fr.W * fr.H; i++) if (fr.gb.a[i] && thin[fr.gb.tg[i]]) for (let k = 0; k < 3; k++) r.rgba[i * 4 + k] = p[i * 4 + k]; } even(fr, r.rgba, EVEN); const dusk = L.relight(fr, evening(h), PLAIN); steady(fr, dusk); even(fr, dusk, EVEN); for (let i = 3; i < dusk.length; i += 4) dusk[i] = r.rgba[i];
  const sh = castOn(L, fr, sky, 0, r.px, r.py, null, kind === 'race_rail');
  return trim({ name, w: r.w, h: r.h, px: r.px, py: r.py, day: r.rgba, dusk, glow: glowOf(fr, () => 'on'), shadow: sh, lamps: [], rig: 'main-port-city-kit/scene/regionBridge.cjs on plaza-stores/nmcStores.js', version: '1.0.0', metres: { w: m.w, d: m.d, h: m.h }, storeys: storeys || [] }); };
/* the bends want finer turns than the four: raceRail_<degrees>, any whole number from 0 to 179 */
const RAIL = /^raceRail_(\d|[1-9]\d|1[0-7]\d)$/;

const LIST = { raceStand: race('race_stand'), raceJudge: race('race_judge', {}, [2.55, 2.4]), racePost: race('race_post') }; for (const a of [0, 45, 90, 135]) LIST['raceRail_' + a] = race('race_rail', { turn: a }); for (const n of SPANS) for (const m of [n, n + '_near']) LIST[m] = () => span(m);
const has = (n) => Object.hasOwn(LIST, n) || RAIL.test(n), make = (n) => { if (!has(n)) throw new Error('no cell ' + n); return (LIST[n] || race('race_rail', { turn: +RAIL.exec(n)[1] }))(n); };
module.exports = { list: () => Object.assign(Object.keys(LIST), { includes: has }), make };
if (require.main === module) { const out = process.argv[2], ns = process.argv.slice(3); fs.mkdirSync(out, { recursive: true }); for (const n of ns.length ? ns : Object.keys(LIST)) { const t = Date.now(), c = make(n); write(out, c); console.log(n, c.w + 'x' + c.h, 'pivot', c.px, c.py, 'front', c.front, 'lamps', c.lamps.length, Date.now() - t, 'ms', (process.memoryUsage().rss / 1e6 | 0) + ' MB'); } }
