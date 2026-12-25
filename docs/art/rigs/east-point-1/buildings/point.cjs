'use strict';
/* The point: the light, the keeper's house beside it and the fog signal house below them. One keeper minds all three, so all three
   wear the same faded red: a band on the tower, shutters on the house, a door on the engine house.
   The light is eight-sided and boarded, white with one broad red band; it is neither Nine Mile Creek's square light nor New Scotland's round stone. */
const A = require('../lib/painter.cjs'), B = require('../lib/house.cjs'), { F, G, T, P, S, c, rng, K, PX, GY, UZ } = A;
const RAD = Math.PI / 180, SIN = Math.sin(22.5 * RAD) / Math.cos(22.5 * RAD);

/* ---- small tools of this file: things with more than one side */
/* a point in metres to the screen, unrounded */
const pt = (L, e, n, z) => [L.px + e * PX, L.py - n * GY - z * UZ];
/* which way a face looks decides its tone: the light stands to the upper left */
const lit = (n) => { const l = Math.hypot(...n); return (-.62 * n[0] - .38 * n[1] + .68 * n[2]) / l; };
const seen = (n) => { const l = Math.hypot(...n); return n[2] / l - n[1] / l * UZ / GY > .03; };
/* paint a flat face: its corners in metres, its normal, and a colour or a rule fn(e, north, z, x, y) */
function plane(L, pts, nrm, col) { if (!seen(nrm)) return; L.face(nrm, pts[0]); const f = L.faces[L.day.on], [e, n, u] = f.n, [X0, N0, Z0] = f.at, q = pts.map(p => pt(L, ...p));
  if (typeof col !== 'function') return void L.day.poly(q, col);
  L.day.each(q, (x, y) => { const s = L.py - y - .5, X = (x + .5 - L.px) / PX, z = (u * Z0 + n * N0 - n * s / GY - e * (X - X0)) / (u - n * UZ / GY); const v = col(X, (s - z * UZ) / GY, z, x, y); if (v) L.day.set(x, y, v); }); }
/* the corners and the normal of side k of an eight-sided thing, centre (e, n), `a` from the middle to a flat side; k 0 south-west, 1 south, 2 south-east, 3 east, 4 .. 6 the back, 7 west */
const ANG = (k) => (-135 + 45 * k) * RAD;
function octSide(o, k, a0, z0, a1, z1) { const t = ANG(k), d = [Math.cos(t), Math.sin(t)], s = [-d[1], d[0]], q = (a, z, w) => [o[0] + d[0] * a + s[0] * a * SIN * w, o[1] + d[1] * a + s[1] * a * SIN * w, z]; return { pts: [q(a0, z0, -1), q(a0, z0, 1), q(a1, z1, 1), q(a1, z1, -1)], n: [d[0] * (z1 - z0), d[1] * (z1 - z0), a0 - a1], u: s, mid: d }; }
const octPts = (o, a, z) => [0, 1, 2, 3, 4, 5, 6, 7].map(k => octSide(o, k, a, z, a, z + 1).pts[0]);
/* a round thing as rings of flat faces. rings: [centre, radius], ax: the way it points; tone(k, i, light) gives a colour */
function lathe(L, rings, ax, sides, tone) { const l = Math.hypot(...ax), w = ax.map(v => v / l), p = Math.abs(w[2]) > .9 ? [1, 0, 0] : [w[1] / Math.hypot(w[0], w[1]), -w[0] / Math.hypot(w[0], w[1]), 0], q = [w[1] * p[2] - w[2] * p[1], w[2] * p[0] - w[0] * p[2], w[0] * p[1] - w[1] * p[0]];
  const at = (r, t) => [0, 1, 2].map(i => r[0][i] + r[1] * (Math.cos(t) * p[i] + Math.sin(t) * q[i]));
  for (let i = 0; i + 1 < rings.length; i++) { const a = rings[i], b = rings[i + 1], run = Math.hypot(b[0][0] - a[0][0], b[0][1] - a[0][1], b[0][2] - a[0][2]) || 1e-6, flare = (a[1] - b[1]) / run; const list = [];
    for (let k = 0; k < sides; k++) { const t0 = k / sides * 2 * Math.PI, t1 = (k + 1) / sides * 2 * Math.PI, tm = (t0 + t1) / 2, n = [0, 1, 2].map(j => Math.cos(tm) * p[j] + Math.sin(tm) * q[j] + w[j] * flare); if (!seen(n)) continue; list.push([k, n, [at(a, t0), at(a, t1), at(b, t1), at(b, t0)]]); }
    for (const [k, n, pts] of list) plane(L, pts.filter((v, j) => j === 0 || Math.hypot(...v.map((x, m) => x - pts[j - 1][m])) > 1e-6), n, tone(k, i, lit(n))); }
  return { at, p, q }; }
/* a line between two places in metres */
const wire = (L, a, b, v, t = 1) => { const p = pt(L, ...a), q = pt(L, ...b); L.day.line(p[0], p[1], q[0], q[1], v, t); };

/* the props of the yard throw their shade on a floor; a building has none, so they get one that is thrown away */
const put = (L, name, ...a) => { L.floor = new K.Canvas(1, 1); P[name](L, ...a); L.floor = null; };

/* a gooseneck whose bulb can be seen to burn */
const goose = (L, x, y, out) => { const p = F.gooseneck(L, x, y, out); L.night.rect(p[0] - 4, p[1] - 1, 8, 2, c('warm', 6)); return p; };

/* ---- the light */
const light = { name: 'lighthouse', lot: 'lot.epw_light', draw() {
  const L = A.piece('lighthouse', 280, 608, { px: 140, py: 566 }), d = L.day, O = [0, 3.5], WH = 'white', RED = 'oxide';
  const FOOT = .8, TOP = 14.9, A0 = 3.12, A1 = 1.95, wide = (z) => A0 + (A1 - A0) * (z - FOOT) / (TOP - FOOT), BAND = [6.3, 10.3], CO = 7 / UZ;
  /* the foot of cut red stone and its ledge */
  for (const k of [7, 3, 0, 2, 1]) { const q = octSide(O, k, 3.5, 0, 3.42, FOOT), s = [4, 3, 1, 0, 0, 0, 0, 5][k], R = rng('lf' + k), odd = [R.i(1, 5), R.i(1, 5)]; plane(L, q.pts, q.n, (e, n, z, x, y) => { const row = z > FOOT / 2 ? 1 : 0, u = (e - O[0]) * q.u[0] + (n - O[1]) * q.u[1] + 8, b = (u + row * .32) / .64, f = b - Math.floor(b); return c('stone', s - (z > FOOT - .05 ? -1 : Math.abs(z - FOOT / 2) < .025 || f < .045 ? 1 : (Math.floor(b) % 6 === odd[row] ? 1 : 0)) - (z < .12 ? 1 : 0)); }); }
  L.flat(FOOT); d.poly(octPts(O, 3.42, FOOT).map(p => pt(L, ...p)), c('stone', 6)); L.snow.poly(octPts(O, 3.44, FOOT).map(p => pt(L, ...p)), c('snow', 4));
  /* the tower: eight boarded sides leaning in; three are seen whole, two as slivers */
  const STEP = { 7: 6, 0: 5, 1: 4, 2: 2, 3: 1 }, REDS = { 7: 5, 0: 5, 1: 4, 2: 3, 3: 2 };
  for (const k of [7, 3, 0, 2, 1]) { const q = octSide(O, k, A0, FOOT, A1, TOP), R = rng('lt' + k), rows = Math.ceil((TOP - FOOT) / CO) + 2, worn = [], y1 = (x, y) => y; for (let r = 0; r < rows; r++) worn.push(R.ok(.34) ? [R.r(-1.2, .8), R.r(.25, .8), R.ok(.7) ? -1 : 1] : null);
    plane(L, q.pts, q.n, (e, n, z, x, y) => { const t = (z - FOOT) / CO, r = Math.floor(t), f = t - r, a = z > BAND[0] && z < BAND[1], u = (e - O[0]) * q.u[0] + (n - O[1]) * q.u[1], w = worn[r]; let s = a ? REDS[k] : STEP[k]; if (f < 1 / 7) s--; else if (w && u > w[0] && u < w[0] + w[1]) s += w[2]; if (z < FOOT + .5 && k !== 2) s--; return c(a ? RED : WH, s); }); }
  /* thin boards over the corners, and a moulding where each colour ends */
  const edge = (k, w, z0, z1, off) => { const p = octSide(O, k, wide(z0), z0, wide(z1), z1).pts, a = w > 0 ? p[1] : p[0], b = w > 0 ? p[2] : p[3], q = [pt(L, ...a), pt(L, ...b)]; return q.map(v => [v[0] + off, v[1]]); };
  for (const [z0, z1, ramp, hi, lo] of [[FOOT, BAND[0], WH, 6, 3], [BAND[0], BAND[1], RED, 5, 2], [BAND[1], TOP, WH, 6, 3]]) { const l = edge(1, -1, z0, z1, -1), r = edge(1, 1, z0, z1, -2); d.line(...l[0], ...l[1], c(ramp, hi), 2); d.line(...r[0], ...r[1], c(ramp, hi - 1), 2); d.line(r[0][0] + 2, r[0][1], r[1][0] + 2, r[1][1], c(ramp, lo - 1), 1); }
  /* the shade the gallery throws on the tower */
  for (const k of [0, 1, 2]) { const z0 = [13.95, 13.7, 13.45][k], q = octSide(O, k, wide(z0), z0, wide(TOP), TOP); L.day.shade(q.pts.map(p => pt(L, ...p)), -2); }
  /* wet runs below the iron, one of them rust */
  for (const [k, u, z, w, h, iron] of [[1, -.76, 13.66, 4, 52, 1], [1, .42, 13.6, 5, 30, 0], [0, .2, 13.8, 5, 44, 0], [2, .1, 13.4, 5, 60, 0]]) { const t = octSide(O, k, wide(z), z, wide(z), z + 1), p = pt(L, O[0] + t.mid[0] * wide(z) + t.u[0] * u, O[1] + t.mid[1] * wide(z) + t.u[1] * u, z).map(Math.round); if (iron) { d.rect(p[0], p[1], 4, 9, c('rust', 4)); d.rect(p[0], p[1] + 9, 2, 8, c('rust', 4)); } d.shadeRect(p[0], p[1] + (iron ? 17 : 0), w, h, -1); }
  /* small windows up the stair. Each climbs with the wall it is in */
  const win = (k, u, z, on, scene) => { const w = .62, h = 1.05, a = wide(z + h / 2) + .015, t = octSide(O, k, a, z, a, z + h), at = (uu, zz) => [O[0] + t.mid[0] * a + t.u[0] * uu, O[1] + t.mid[1] * a + t.u[1] * uu, zz], box = (u0, u1, z0, z1) => [at(u0, z0), at(u1, z0), at(u1, z1), at(u0, z1)], N = [t.mid[0], t.mid[1], .02], dim = k === 2 ? 1 : 0, p = (b) => b.map(v => pt(L, ...v));
    d.shade(p(box(u - w / 2 + .02, u + w / 2 + .14, z - .2, z + h + .02)), -1); plane(L, box(u - w / 2 - .02, u + w / 2 + .02, z - .02, z + h + .02), N, c(RED, 4 - dim)); const g = box(u - w / 2 + .1, u + w / 2 - .1, z + .09, z + h - .1); plane(L, g, N, c('glass', 2)); d.shade(p(box(u - .2, u - .02, z + .09, z + h - .1)), 1); if (on) L.night.poly(p(g), c('warm', 4)); plane(L, box(u - w / 2 + .08, u + w / 2 - .08, z + h * .5 - .03, z + h * .5 + .04), N, c(RED, 3 - dim));
    plane(L, box(u - w / 2 - .1, u + w / 2 + .1, z + h, z + h + .14), N, c(RED, 5 - dim)); plane(L, box(u - w / 2 - .1, u + w / 2 + .1, z - .14, z), N, c('white', 6 - dim * 2)); L.snow.poly(p(box(u - w / 2 - .1, u + w / 2 + .1, z + h + .06, z + h + .2)), c('snow', 4)); L.snow.poly(p(box(u - w / 2 - .06, u + w / 2 + .06, z - .02, z + .1)), c('snow', 4)); };
  win(1, 0, 4.35, true); win(2, 0, 7.6, false); win(1, 0, 11.1, true); win(0, 0, 9.0, true);
  /* the gallery: brackets, a plated deck, a rail */
  const DECK = 15.2, GA = 2.72;
  for (const k of [0, 1, 2, 3]) { const p = octPts(O, wide(14.1), 14.1)[k], q = octPts(O, GA - .1, DECK - .1)[k]; L.front(p[1] - .3); for (const o of [0, 1, 2]) { const a = pt(L, ...p), b = pt(L, ...q); d.line(a[0] + o - 1, a[1], b[0] + o - 1, b[1] + 4, c(RED, o === 0 ? 4 : 2), 1); } }
  { const p = octSide(O, 1, wide(14.1), 14.1, wide(14.1), 15).mid; const a = pt(L, 0, O[1] + p[1] * wide(14.1), 14.1), b = pt(L, 0, O[1] + p[1] * (GA - .1), DECK); L.front(1.2); d.rect(a[0] - 1, b[1], 3, a[1] - b[1], c(RED, 2)); d.rect(a[0] - 1, b[1], 1, a[1] - b[1], c(RED, 4)); }
  for (const k of [0, 2, 1]) { const q = octSide(O, k, GA, DECK - .26, GA, DECK); plane(L, q.pts, q.n, (e, n, z) => c(WH, [5, 4, 2][k] - (z < DECK - .21 ? 2 : 0))); }
  L.flat(DECK); d.poly(octPts(O, GA, DECK).map(p => pt(L, ...p)), c('galv', 2)); d.poly(octPts(O, GA - .1, DECK).map(p => pt(L, ...p)), c('galv', 3));
  for (let k = 0; k < 8; k++) { const p = octPts(O, GA - .1, DECK)[k]; wire(L, [O[0], O[1], DECK], p, c('galv', 2), 1); } L.snow.poly(octPts(O, GA - .04, DECK).map(p => pt(L, ...p)), c('snow', 4));
  d.shade([[1.3, -.9], [2.5, .2], [2.5, 1.2], [1.2, 1.4]].map(([e, n]) => pt(L, O[0] + e, O[1] + n, DECK)), -1); L.snow.shade([[1.3, -.9], [2.5, .2], [2.5, 1.2], [1.2, 1.4]].map(([e, n]) => pt(L, O[0] + e, O[1] + n, DECK)), -1);
  const RA = 2.6, RT = DECK + 1.08, rail = (sides) => { for (const k of sides) { const q = octSide(O, k, RA, DECK, RA, RT).pts, m = (t, z) => [q[0][0] + (q[1][0] - q[0][0]) * t, q[0][1] + (q[1][1] - q[0][1]) * t, z], s = k === 2 || k === 3 ? 3 : 5; L.front((q[0][1] + q[1][1]) / 2); for (const t of [0, 1 / 3, 2 / 3, 1]) { const a = pt(L, ...m(t, DECK)).map(Math.round), b = pt(L, ...m(t, RT)).map(Math.round), end = t === 0 || t === 1; d.rect(a[0] - (end ? 1 : 0), b[1], end ? 2 : 1, a[1] - b[1] + 1, c(WH, end ? s : s - 1)); } wire(L, m(0, DECK + .52), m(1, DECK + .52), c(WH, s - 1), 1); wire(L, m(0, RT), m(1, RT), c(WH, s), 2); const a = pt(L, ...m(0, RT)), b = pt(L, ...m(1, RT)); L.snow.line(a[0], a[1] - 1, b[0], b[1] - 1, c('snow', 5), 1); } };
  rail([4, 5, 6, 3, 7]);
  /* the lantern: a white iron wall, panes between red bars, the lens standing in the middle */
  const LA = 1.42, G0 = DECK + .62, G1 = 17.95;
  for (const k of [0, 2, 1]) { const q = octSide(O, k, LA, DECK, LA, G0); plane(L, q.pts, q.n, (e, n, z) => c(WH, [5, 4, 2][k] - (z < DECK + .1 ? 2 : z > G0 - .09 ? -1 : 0))); }
  { const q = octSide(O, 1, LA, DECK, LA, G0), a = pt(L, 0, q.pts[0][1], DECK), m = Math.round(a[0]); L.front(q.pts[0][1]); d.ell(m, a[1] - 8, 3, 3, c('ink', 2)); }
  const glassAt = []; for (const k of [0, 2, 1]) { const q = octSide(O, k, LA, G0, LA, G1); glassAt.push([k, q]); plane(L, q.pts, q.n, c('glass', [4, 3, 2][k])); L.night.poly(q.pts.map(p => pt(L, ...p)), c('warm', k === 1 ? 4 : 3)); }
  { /* the lens: a barrel of cut glass on a brass ring */ const all = L.mask(t => { for (const [, q] of glassAt) t.poly(q.pts.map(p => pt(L, ...p)), 1); }); L.clip(all); const f = pt(L, 0, O[1] - .78, G0 + .1), cx = L.px, fy = Math.round(f[1]); L.front(O[1] - .78);
    d.rect(cx - 27, fy - 60, 54, 60, c('ice', 2)); d.ell(cx, fy, 27, 9, c('ice', 2)); d.rect(cx - 27, fy - 60, 13, 62, c('ice', 4)); d.rect(cx + 15, fy - 60, 12, 62, c('ice', 1)); d.rect(cx - 8, fy - 60, 13, 60, c('ice', 5)); for (let y = fy - 4; y > fy - 60; y -= 7) d.shadeRect(cx - 27, y, 54, 2, -1); d.ell(cx, fy + 5, 28, 8, c('ochre', 1)); d.ell(cx, fy + 3, 28, 8, c('ochre', 4)); d.ell(cx, fy + 1, 26, 7, c('ice', 1));
    L.night.rect(cx - 27, fy - 60, 54, 62, c('warm', 5)); L.night.rect(cx - 13, fy - 60, 27, 60, c('warm', 6)); for (let y = fy - 4; y > fy - 60; y -= 7) L.night.shadeRect(cx - 27, y, 54, 2, -1); L.night.ell(cx, fy + 4, 28, 8, c('warm', 2)); L.night.ell(cx, fy + 1, 26, 7, c('warm', 5)); L.clip(null);
    L.lamp('lamp.epw_light', [cx, fy - 14], { type: 'light', heightM: 17.2, what: 'the light itself, turning behind its glass' }); }
  for (const [k, q] of glassAt) { const m = (t, z) => [q.pts[0][0] + (q.pts[1][0] - q.pts[0][0]) * t, q.pts[0][1] + (q.pts[1][1] - q.pts[0][1]) * t, z], s = [4, 3, 2][k]; L.face(q.n, q.pts[0]); for (const t of [0, .5, 1]) { const a = pt(L, ...m(t, G0)).map(Math.round), b = pt(L, ...m(t, G1)).map(Math.round), w = t === .5 ? 1 : 3; d.rect(a[0] - (w >> 1), b[1], w, a[1] - b[1], c(RED, w === 3 ? s : s - 1)); } wire(L, m(0, G0 + .95), m(1, G0 + .95), c(RED, s), 1); wire(L, m(0, G0), m(1, G0), c(RED, s), 2); }
  /* the cap: eight red iron plates, a round vent with a ball */
  const C0 = 1.78, CZ = 17.95; for (const k of [0, 2, 1]) { const q = octSide(O, k, C0, CZ - .16, C0, CZ); plane(L, q.pts, q.n, c(RED, [3, 2, 1][k])); }
  const CT = { 0: 5, 1: 4, 2: 3, 3: 2, 4: 2, 5: 3, 6: 4, 7: 5 }; for (const k of [5, 4, 6, 3, 7, 2, 0, 1]) { const q = octSide(O, k, C0, CZ, .3, 18.62), pts = q.pts.map(p => pt(L, ...p)); plane(L, q.pts, q.n, c(RED, CT[k])); d.line(...pts[0], ...pts[3], c(RED, Math.min(5, CT[k] + 1)), 1); }
  L.snow.poly(octPts(O, C0 - .1, CZ + .04).map(p => pt(L, ...p)), c('snow', 4)); for (const k of [5, 4, 6, 3, 7, 2, 0, 1]) L.snow.poly(octSide(O, k, C0 - .1, CZ + .04, .3, 18.62).pts.map(p => pt(L, ...p)), c('snow', k === 0 || k === 7 || k === 6 ? 5 : k === 1 || k === 5 ? 4 : 2));
  { const p = pt(L, O[0], O[1], 18.6).map(Math.round), x = p[0]; L.front(O[1] - .25); d.ell(x, p[1] + 2, 10, 6, c(RED, 1)); d.rect(x - 7, p[1] - 5, 14, 7, c(RED, 3)); d.rect(x - 7, p[1] - 5, 5, 7, c(RED, 5)); d.rect(x + 3, p[1] - 5, 4, 7, c(RED, 1)); d.ell(x, p[1] - 6, 9, 5, c(RED, 2)); d.ell(x, p[1] - 8, 8, 5, c(RED, 4)); d.ell(x - 2, p[1] - 10, 4, 2.5, c(RED, 5)); L.snow.ell(x, p[1] - 10, 7, 4, c('snow', 5)); }
  rail([0, 2, 1]);
  /* the lightning wire down the shaded corner */
  { const a = edge(2, 1, FOOT, DECK - 1, -5); L.front(O[1] - 1); d.line(...a[1], ...a[0], c('char', 4), 1); }
  /* the storm porch: a boarded box the wind cannot open */
  const pr = B.roofNS(L, { x: 0, half: 1.02, n0: -.72, depth: 1.3, eave: 2.62, ridge: 3.3, over: .18, end: .12, key: 'lp', near: { kind: 'seam', ramp: RED, step: 4, pitch: 8 } });
  { const g = { x: 0, half: 1.02, n0: -.72, eave: 2.62, ridge: 3.3 }, r = B.gable(L, g, (M, x, y, w, h) => F.boards(M, x, y, w, h, WH, 5, { course: 7, key: 'lpw', under: 0, damp: 4 })); d.shade([[pr.x - pr.w, pr.eave + 3], [pr.x, pr.ridge + 3], [pr.x + pr.w, pr.eave + 3], [pr.x + pr.w, pr.eave + 8], [pr.x, pr.ridge + 8], [pr.x - pr.w, pr.eave + 8]], -1); B.barge(L, pr, RED, 5, 3); L.snow.line(pr.x - pr.w, pr.eave - 1, pr.x, pr.ridge - 1, c('snow', 5), 2); L.snow.line(pr.x, pr.ridge - 1, pr.x + pr.w - 1, pr.eave - 1, c('snow', 4), 2);
    for (const q of [r.x, r.x + r.w - 3]) { d.rect(q, r.eave + 2, 3, r.foot - r.eave - 2, c(WH, q === r.x ? 6 : 3)); } F.blocks(L, r.x, r.foot - 5, r.w, 5, 'stone', 3, { key: 'lps', bw: 15, bh: 5, damp: 2 });
    T.door(L, r.x + 15, r.foot - 57, 35, 52, RED, 3, { frame: [WH, 4], glass: true, scene: S.oilskins, dim: 1, kick: true, worn: true }); L.doors.push([r.x + 15, r.foot - 57, 35, 52]); T.wreath(L, r.x + 32, r.foot - 28, 7);
    /* a brass barometer by the door */ d.rect(r.x + 5, r.foot - 44, 8, 13, c('wood', 2)); d.ell(r.x + 9, r.foot - 38, 3, 3, c('ochre', 4)); d.rect(r.x + 8, r.foot - 39, 2, 2, c('white', 6)); L.hold(r.x + 4, r.foot - 45, 10, 15);
    L.lamp('lamp.epw_light_door', goose(L, r.x + 32, r.foot - 64, 8), { heightM: 2.6, what: 'over the storm porch door' });
    /* the step, and boots left on it */ L.flat(.2); const y = r.foot; const sx = r.x + 2, sw = r.w + 4; d.rect(sx, y - 1, sw, 7, c('stone', 5)); L.front(-1.18); d.rect(sx, y + 6, sw, 4, c('stone', 2)); d.rect(sx, y + 6, sw, 1, c('stone', 6)); F.lying(L, sx, y - 1, sw, 7, 'r'); put(L, 'boots', r.x + 50, y + 3, 'ink', 3); }
  L.info = { lot: 'lot.epw_light', metres: [7, 7, 19], what: 'the light: eight-sided, white with one red band' }; return L; } };

/* a stack of cut stone or brick through a roof: foot of its front face at (x, n, z), top at zt, with a cap and its pots, a stay to each side */
function chimney(L, x, n, z, w, dp, zt, o = {}) { const d = L.day, m = o.ramp || 'stone', s = o.step == null ? 4 : o.step, R = rng('ch' + x + L.name), a = L.at(x - w / 2, n, z), b = L.at(x + w / 2, n, zt), W = b[0] - a[0], bk = Math.round(dp * GY), up = a[1] - b[1]; L.shadow([[b[0], b[1] + 10], [b[0] + up * .7, a[1] - 14 + up * .2], [b[0] + up * .7, a[1] + up * .2], [b[0], a[1] + 2]], -2);
  for (const q of o.stay || []) { const e = L.at(x + q[0], n + q[1], z + q[2]); d.line(q[0] < 0 ? a[0] : b[0] - 1, b[1] + 8, e[0], e[1], c('ink', 3), 1); }
  L.front(n); F.blocks(L, a[0], b[1], W, up, m, s, { key: 'chb' + x, bw: o.bw || 14, bh: 8, damp: 0 }); d.shadeRect(b[0] - 3, b[1], 3, up, -1); d.shadeRect(a[0], a[1] - 3, W, 3, -1); d.rect(a[0] - 2, b[1], W + 4, 4, c(o.cap || 'conc', 6)); d.rect(a[0] - 2, b[1] + 3, W + 4, 1, c(o.cap || 'conc', 2)); d.shadeRect(a[0], b[1] + 4, W, 3, -2);
  L.flat(zt); d.rect(a[0] - 2, b[1] - bk, W + 4, bk, c(o.cap || 'conc', 5)); L.snow.rect(a[0] - 2, b[1] - bk, W + 4, bk, c('snow', 4)); const k = o.pots || 1; for (let i = 0; i < k; i++) { const px = Math.round(a[0] + W * (i + .5) / k), py = b[1] - Math.round(bk * .4); L.front(n + dp / 2); d.rect(px - 4, py - 11, 8, 11, c('coat', 5)); d.rect(px - 4, py - 11, 3, 11, c('coat', 7)); d.rect(px + 2, py - 11, 2, 11, c('coat', 3)); d.ell(px, py - 11, 5, 3, c('coat', 6)); d.ell(px, py - 11, 3, 1.8, c('ink', 1)); } return a; }
/* the wall as it shows below its own eave: the overhang hides the top of it, more so under a steep roof */
const under = (L, roof, o) => { const r = B.wall(L, o), cut = Math.max(0, roof.eave - r.y); r.y += cut; r.h -= cut; return r; };
/* rooms behind small panes, for people who live here */
const LACE = (Q, w, h) => { Q.rect(0, 0, w, h * .3, 'wall'); Q.poly([[0, 0], [w * .42, 0], [w * .1, h * .8], [0, h]], 'cream'); Q.poly([[w, 0], [w * .58, 0], [w * .9, h * .8], [w, h]], 'cream'); }, TABLE = (Q, w, h) => { Q.rect(0, 0, w, h * .25, 'wall'); Q.rect(0, h * .74, w, h, 'wood'); Q.rect(w * .5 - 1, h * .44, 3, h * .3, 'dark'); Q.poly([[w * .5 - 6, h * .48], [w * .5 - 3, h * .22], [w * .5 + 4, h * .22], [w * .5 + 7, h * .48]], 'yell'); Q.rect(w * .5 - 5, h * .48, 12, 1, 'lit'); Q.rect(w * .12, h * .6, 6, h * .14, 'white'); }, CAT = (Q, w, h) => { Q.rect(0, 0, w, h * .3, 'wall'); Q.rect(0, 0, 4, h, 'cream'); Q.rect(w - 4, 0, 4, h, 'cream'); const x = w * .28, y = h; Q.ell(x, y - 4, 5, 6, 'oran'); Q.ell(x + 1, y - 10, 4, 3.6, 'oran'); Q.rect(x - 3, y - 15, 2, 4, 'oran'); Q.rect(x + 3, y - 15, 2, 4, 'oran'); Q.rect(x + 1, y - 7, 3, 7, 'cream'); Q.rect(x + 5, y - 3, 7, 3, 'oran'); };

/* ---- the keeper's house: white boards, one steep gable over the door, red shutters that are really closed in a gale */
const keeper = { name: 'keepers_house', lot: 'lot.epw_keeper', draw() {
  const L = A.piece('keepers_house', 356, 360, { px: 178, py: 320 }), d = L.day, RED = 'oxide', E = 3.3, Z = 7.6, RISE = (Z - E) / 3.75, X = L.px;
  const main = B.roofEW(L, { x0: -4.5, x1: 4.5, depth: 7.5, eave: E, ridge: Z, end: .28, key: 'kpM', near: { kind: 'shingle', ramp: 'char', step: 5, course: 7 }, cap: ['char', 7] });
  /* newer shingles where the last gale had its way; two rows of snow guards, a vent */
  L.flush(() => { d.shade([[main.x0 + 24, main.ridge + 56], [main.x0 + 78, main.ridge + 56], [main.x0 + 78, main.ridge + 84], [main.x0 + 66, main.ridge + 84], [main.x0 + 66, main.ridge + 98], [main.x0 + 24, main.ridge + 98]], 1); });
  L.front(1.6); F.pipe(L, X + 118, main.ridge + 92, 16);
  /* white bargeboards seen on the two ends */
  L.slope(0, E, RISE); for (const [x, s] of [[main.x0, 5], [main.x1 - 3, 3]]) { d.rect(x, main.ridge, 3, main.eave - main.ridge, c('white', s)); L.snow.rect(x, main.ridge, 3, main.eave - main.ridge, c('snow', 5)); }
  chimney(L, 2.75, 3.35, E + 3.35 * RISE, .8, .75, 8.75, { pots: 2, ramp: 'stone', step: 4, stay: [[-1.5, -.6, -.7], [1.35, -.6, -.7]] });
  /* the steep gable over the door */
  const H = 1.62, GZ = 6.2, g = { x: 0, half: H, n0: 0, eave: E, ridge: GZ, over: .26, end: .24 }, tip = L.at(0, -.24, GZ), back = L.at(0, (GZ - E) / RISE, GZ), lo = [L.at(-H - .26, -.24, E - .47), L.at(H + .26, -.24, E - .47)], vy = L.at(0, .1, E)[1];
  L.shadow([[tip[0], back[1]], [back[0] + 26, back[1] + 10], [lo[1][0] + 24, vy - 22], [lo[1][0] + 12, vy + 2], [lo[1][0] - 8, vy + 2]], -2);
  L.clip(L.mask(t => t.poly([[tip[0], back[1] - 1], [lo[1][0] + 2, vy - 8], [lo[1][0] + 2, lo[1][1] + 6], [tip[0], tip[1] + 6], [lo[0][0] - 2, lo[0][1] + 6], [lo[0][0] - 2, vy - 8]], 1))); const cg = B.roofNS(L, Object.assign({ depth: 3.4, key: 'kpG', near: { kind: 'shingle', ramp: 'char', step: 6, course: 7 } }, g)); L.front(1); d.rect(cg.x - 1, back[1], 2, tip[1] - back[1] + 4, c('char', 7)); L.snow.rect(cg.x - 1, back[1], 3, tip[1] - back[1] + 4, c('snow', 5)); L.clip(null);
  /* the wall */
  const r = under(L, main, { x0: -4.5, x1: 4.5, z1: E }); F.boards(L, r.x, r.y, r.w, r.h - 9, 'white', 4, { course: 6, key: 'kpw', under: 7, damp: 5 }); F.blocks(L, r.x, r.foot - 9, r.w, 9, 'stone', 4, { key: 'kpf', bw: 19, bh: 9, damp: 3 }); for (const [x, s] of [[r.x, 4], [r.x + r.w - 4, 2]]) { d.rect(x, r.y + 4, 4, r.h - 13, c(RED, s)); }
  F.gutter(L, main.x0, main.eave - 1, main.x1 - main.x0, 'white', 4); F.eaveSnow(L, main.x0, main.eave - 2, main.x1 - main.x0, { ice: 9 });
  const gw = B.gable(L, g, (M, x, y, w, h) => { F.boards(M, x, y, w, h, 'white', 5, { course: 6, key: 'kpg', under: 0, damp: 0 }); }); d.shade([[cg.x - cg.w, cg.eave + 3], [cg.x, cg.ridge + 3], [cg.x + cg.w, cg.eave + 3], [cg.x + cg.w, cg.eave + 10], [cg.x, cg.ridge + 11], [cg.x - cg.w, cg.eave + 10]], -1);
  F.blocks(L, gw.x, r.foot - 9, gw.w, 9, 'stone', 4, { key: 'kpf2', bw: 19, bh: 9, damp: 3 }); d.shadeRect(gw.x + gw.w, gw.eave + 6, 4, r.foot - gw.eave - 6, -1); B.barge(L, cg, RED, 4, 4); L.snow.line(cg.x - cg.w, cg.eave - 2, cg.x, cg.ridge - 2, c('snow', 5), 3); L.snow.line(cg.x, cg.ridge - 2, cg.x + cg.w - 2, cg.eave - 2, c('snow', 4), 3);
  { /* the finial */ const [x, y] = [cg.x, cg.ridge]; d.rect(x - 1, y - 11, 3, 22, c(RED, 3)); d.rect(x - 1, y - 11, 1, 22, c(RED, 5)); d.rect(x - 2, y - 13, 5, 3, c(RED, 4)); L.snow.rect(x - 2, y - 14, 5, 2, c('snow', 5)); }
  { /* the pointed window */ const w = 24, h = 38, x = cg.x - 12, y = L.at(0, 0, 5.2)[1], arch = (k) => [[x - k, y + 12], [x + 4 - k, y + 4 - k / 2], [x + w / 2, y - 3 - k], [x + w - 4 + k, y + 4 - k / 2], [x + w + k, y + 12], [x + w + k, y + h], [x - k, y + h]]; d.poly(arch(3), c(RED, 4)); d.rect(x + w + 2, y + 12, 1, h - 12, c(RED, 2)); L.clip(L.mask(t => t.poly(arch(0), 1))); G.pane(L, x, y - 4, w, h + 4, { scene: LACE, key: 'kpt', sky: true }); L.clip(null); d.rect(x + w / 2 - 1, y - 3, 2, h + 3, c('white', 5)); d.rect(x, y + 14, w, 2, c('white', 5)); d.rect(x - 5, y + h, w + 10, 3, c(RED, 5)); d.rect(x - 5, y + h + 3, w + 10, 1, c(RED, 1)); F.sill(L, x - 5, y + h - 1, w + 10); }
  /* the windows and their storm shutters: a board, two battens, an iron pin to hold them open */
  const shutter = (x, y, w, h) => { d.rect(x, y, w, h, c(RED, 4)); d.rect(x + w - 1, y, 1, h, c(RED, 2)); d.rect(x, y, 1, h, c(RED, 5)); for (let i = x + 5; i < x + w - 2; i += 5) d.rect(i, y, 1, h, c(RED, 3)); for (const j of [5, h - 9]) { d.rect(x, y + j, w, 4, c(RED, 5)); d.rect(x, y + j + 4, w, 1, c(RED, 2)); } d.shadeRect(x + w, y + 1, 1, h, -1); };
  const sash = (cx, scene, on) => { const w = 34, h = 36, y = r.foot - 22 - h, x = Math.round(cx - w / 2); shutter(x - 17, y, 15, h); shutter(x + w + 2, y, 15, h); G.window(L, x, y, w, h, { t: 3, frame: ['white', 5], cols: 2, rows: 2, scene, lit: on, key: 'kp' + cx }); };
  sash(r.x + 52, TABLE, true); sash(r.x + r.w - 52, CAT, false);
  /* the porch: a hood on two posts, a plank floor, the door */
  const dx = cg.x - 18, z0 = .28, dy = L.at(0, 0, z0 + 2.12)[1]; T.door(L, dx, dy, 36, 52, RED, 3, { frame: ['white', 5], glass: true, scene: S.counter, dim: 0, kick: true }); L.doors.push([dx, dy, 36, 52]); T.wreath(L, cg.x, dy + 30, 7);
  const ly = dy + 18, lampAt = [cg.x + 27, ly + 9]; d.rect(lampAt[0] - 1, ly, 3, 4, c('ink', 3)); d.rect(lampAt[0] - 3, ly + 4, 7, 2, c('ink', 2)); d.rect(lampAt[0] - 2, ly + 6, 5, 7, c('yell', 5)); d.rect(lampAt[0] - 3, ly + 13, 7, 2, c('ink', 2)); L.night.rect(lampAt[0] - 2, ly + 6, 5, 7, c('warm', 6)); L.lamp('lamp.epw_keeper_door', lampAt, { heightM: 2, what: 'the lantern by the door' });
  { const a = L.at(-1.35, 0, z0), b = L.at(1.35, -1, z0), w = b[0] - a[0]; L.flat(z0); d.rect(a[0], a[1], w, b[1] - a[1], c('plank', 5)); for (let y = a[1] + 5; y < b[1]; y += 6) d.rect(a[0], y, w, 1, c('plank', 3)); d.shadeRect(a[0], a[1], w, 4, -1); F.lying(L, a[0], a[1], w, b[1] - a[1], 'lr'); L.front(-1); d.rect(a[0], b[1], w, 7, c('plank', 2)); d.rect(a[0], b[1], w, 1, c('plank', 6)); L.flat(.12); d.rect(cg.x - 22, b[1] + 4, 44, 5, c('stone', 5)); L.front(-1.2); d.rect(cg.x - 22, b[1] + 9, 44, 3, c('stone', 2)); }
  { const zf = 2.72, zb = 3.05, a = L.at(-1.42, 0, zb), b = L.at(1.42, -.92, zf), w = b[0] - a[0]; L.front(0); d.shadeRect(a[0] + 4, b[1], w - 4, 6, -1); for (const x of [a[0] + 5, b[0] - 9]) { const f = L.at(0, -.86, z0)[1]; L.front(-.86); d.rect(x, b[1], 4, f - b[1], c('white', 5)); d.rect(x + 3, b[1], 1, f - b[1], c('white', 3)); d.line(x + (x < cg.x ? 4 : -1), b[1] + 11, x + (x < cg.x ? 11 : -8), b[1] + 4, c('white', 4), 2); }
    L.slope(-.92, zf, (zb - zf) / .92); F.shingle(L, { x0: a[0], y0: a[1], x1: b[0], y1: b[1] }, { key: 'kph', ramp: 'char', step: 6, course: 6 }); F.snowOn(L, { x0: a[0], y0: a[1], x1: b[0], y1: b[1] }, { key: 'kph', edge: 3 }); L.front(-.92); d.rect(a[0], b[1], w, 4, c(RED, 4)); d.rect(a[0], b[1] + 3, w, 1, c(RED, 2)); F.eaveSnow(L, a[0], b[1] - 1, w, { ice: 6 }); T.garland(L, a[0] + 4, b[1] + 3, w - 8, 3, { sag: 5 }); }
  /* washing day: the hook, its wheel and the line wound up on it; a barrel under the pipe; stones painted white along the path side */
  L.front(-.05); F.downpipe(L, r.x + r.w - 12, r.y + 4, r.h - 26, 'white', 3); put(L, 'drum', r.x + r.w - 23, r.foot + 6, 'wood', 4, 24, 19);
  { const x = r.x + 6, y = r.foot - 47; d.rect(x - 1, y - 2, 4, 14, c('ink', 3)); d.rect(x - 12, y + 2, 12, 2, c('ink', 3)); d.line(x - 9, y + 3, x - 1, y + 11, c('ink', 3), 1); d.ell(x - 13, y + 6, 6, 6, c('ink', 2)); d.ell(x - 13, y + 6, 4, 4, c(RED, 4)); d.rect(x - 14, y + 5, 3, 3, c('ink', 1)); d.rect(x + 5, y + 6, 2, 2, c('ink', 2)); d.ell(x + 6, y + 14, 4, 8, c('cream', 5)); d.ell(x + 6, y + 14, 2, 6, c('white', 2)); d.rect(x + 3, y + 11, 7, 3, c('cream', 3)); }
  L.strings.push({ id: 'lights.epw_keeper', fromPx: [main.x0, main.eave + 3], toPx: [main.x1, main.eave + 3], bulbs: 20 });
  L.info = { lot: 'lot.epw_keeper', metres: [9, 7.5, 7.6], what: 'the keeper\'s house: white boards, red shutters, one steep gable' }; return L; } };

/* ---- the fog signal: a squat concrete engine house, an air tank, and the horn they feed */
const fog = { name: 'fog_house', lot: 'lot.epw_fog', draw() {
  const L = A.piece('fog_house', 236, 268, { px: 118, py: 236 }), d = L.day, RED = 'oxide', X0 = -2.7, X1 = 1.42, D = 4.2, H = 2.95, TOP = 3.12;
  /* a flat roof behind a low kerb, tarred and gravelled; its inner back wall just shows */
  L.flat(TOP); const a = L.at(X0 - .1, D, TOP), b = L.at(X1 + .1, -.1, TOP), w = b[0] - a[0], h = b[1] - a[1]; d.rect(a[0], a[1], w, h, c('conc', 6)); d.rect(a[0], a[1], w, 1, c('conc', 7)); const M = { x0: a[0] + 7, y0: a[1] + 6, x1: b[0] - 7, y1: b[1] - 6 }; F.membrane(L, M, { key: 'fogr', ramp: 'tar', step: 2, gravel: 'grav', gstep: 1 }); d.rect(M.x0, M.y0, M.x1 - M.x0, 4, c('conc', 3)); d.rect(M.x0, M.y0, 3, h - 12, c('tar', 1)); F.snowOn(L, { x0: a[0], y0: a[1], x1: b[0], y1: b[1] }, { key: 'fogr', flat: true, edge: 4 }); F.sump(L, M.x1 - 18, M.y1 - 12, 26, 14, 'tar');
  /* the exhaust: a tall thin pipe, stayed */
  { const x = L.at(.95, 3.3, TOP), top = 48; d.line(x[0] - 1, x[1] - top + 8, x[0] - 30, x[1] + 6, c('ink', 3), 1); F.stack(L, x[0], x[1], 5, top, { ramp: 'char', step: 5, run: 16 }); d.line(x[0] + 3, x[1] - top + 8, x[0] + 16, x[1] + 4, c('ink', 3), 1); }
  /* the horn. It lies in an iron cradle and points out to sea, over the front and to the left */
  const dir = [-.56, -.828, .06], from = [.15, 3.05, TOP + .98], LEN = 2.95, rings = [], R = (t) => .13 + .1 * t + .72 * Math.pow(t, 3.2); for (let i = 0; i <= 9; i++) { const t = i / 9; rings.push([from.map((v, k) => v + dir[k] * LEN * t), R(t)]); }
  { /* its shade on the roof */ const s = (t, o, z) => { const q = from.map((v, k) => v + dir[k] * LEN * t); return pt(L, q[0] + .55 + o, q[1] - .1, z); }; L.shadow([s(-.05, -.2, TOP), s(.6, -.35, TOP), s(.98, -.8, TOP), s(.98, .75, TOP), s(.6, .3, TOP), s(-.05, .22, TOP)].map(p => [Math.max(M.x0, Math.min(M.x1, p[0])), Math.max(M.y0, Math.min(M.y1, p[1]))]), -2); }
  { /* the housing its reed stands in, and the cradle's legs */ const p = L.at(-.28, 2.75, TOP); F.curb(L, p[0], p[1], 34, 26, 15, 'galv', 4, { small: true }); d.rect(p[0] + 5, p[1] - 21, 24, 14, c('galv', 1)); d.rect(p[0] + 7, p[1] - 19, 20, 10, c('galv', 3)); for (const [x, y] of [[8, 18], [24, 18], [8, 11], [24, 11]]) d.rect(p[0] + x, p[1] - y, 2, 2, c('galv', 6)); }
  for (const t of [.52]) { const q = from.map((v, k) => v + dir[k] * LEN * t), m = pt(L, q[0], q[1], q[2]), f = pt(L, q[0], q[1], TOP); L.front(q[1]); for (const o of [-9, 8]) { d.line(m[0] + (o < 0 ? -2 : 2), m[1], f[0] + o * 1.2, f[1], c('ink', 3), 3); d.rect(f[0] + o * 1.2 - 3, f[1] - 1, 8, 3, c('ink', 2)); } d.rect(f[0] - 9, f[1] - 8, 19, 2, c('ink', 3)); }
  const tone = (l) => l > .82 ? c('char', 6) : l > .55 ? c('char', 4) : l > .2 ? c('char', 2) : l > -.1 ? c('char', 1) : c('char', 0);
  const horn = lathe(L, rings, dir, 12, (k, i, l) => tone(l));
  { /* its mouth: a rolled rim, red inside, black at the throat */ const at = (o, r) => { const q = [from.map((v, k) => v + dir[k] * LEN * (1 + o)), r], pts = []; for (let i = 0; i < 28; i++) pts.push(pt(L, ...horn.at(q, i / 28 * 2 * Math.PI))); return pts; }; const r1 = R(1), c0 = pt(L, ...from.map((v, k) => v + dir[k] * LEN)); L.face(dir, from.map((v, k) => v + dir[k] * LEN));
    d.poly(at(0, r1 + .05), c('char', 3)); L.clip(L.mask(t => t.poly(at(0, r1 + .05), 1))); d.shadeRect(c0[0] - 60, c0[1] - 60, 120, 52, 3); L.clip(null); d.poly(at(0, r1 - .04), c(RED, 3)); d.poly(at(-.03, r1 * .8), c(RED, 2)); d.poly(at(-.09, r1 * .58), c(RED, 1)); d.poly(at(-.17, r1 * .36), c(RED, 0)); d.poly(at(-.25, r1 * .22), c('ink', 0));
    L.clip(L.mask(t => t.poly(at(0, r1 - .04), 1))); d.shade([[c0[0] - 6, c0[1] + 40], [c0[0] + 60, c0[1] + 40], [c0[0] + 60, c0[1] - 4], [c0[0] + 13, c0[1] + 3]], 1); L.clip(null);
    const lip = at(0, r1 + .05); L.snow.poly(lip.filter(p => p[1] < c0[1] - 17).concat(at(0, r1 + .05).filter(p => p[1] < c0[1] - 17).reverse().map(p => [p[0] + 3, p[1] + 4])), c('snow', 5)); }
  /* the front: poured concrete, its board marks and two old lifts still showing */
  const r = B.wall(L, { x0: X0, x1: X1, z1: H }); d.rect(r.x, r.y, r.w, r.h, c('conc', 5)); { const q = rng('fogw'); for (let y = r.y + 13; y < r.foot - 12; y += 14) { d.rect(r.x, y, r.w, 1, c('conc', 4)); for (let x = r.x + q.i(8, 30); x < r.x + r.w - 20; x += q.i(30, 70)) d.shadeRect(x, y - 13, q.i(16, 40), 13, q.ok(.6) ? -1 : 1); } } d.shadeRect(r.x, r.y, r.w, 5, -2); F.blocks(L, r.x, r.foot - 10, r.w, 10, 'conc', 3, { key: 'fogf', bw: 60, bh: 10, damp: 4 });
  L.front(-.1); d.rect(a[0], b[1], w, 5, c('conc', 6)); d.rect(a[0], b[1], w, 1, c('conc', 7)); d.rect(a[0], b[1] + 4, w, 1, c('conc', 2)); F.eaveSnow(L, a[0], b[1], w, { ice: 9 }); L.front(0);
  /* the door, its lamp, the words over the window */
  const dx = r.x + r.w - 42, dy = r.foot - 55; T.door(L, dx, dy, 35, 52, RED, 3, { frame: ['white', 3], glass: true, scene: S.motor, light: 'warm', kick: true, worn: true }); L.doors.push([dx, dy, 35, 52]); L.flat(.12); d.rect(dx - 5, r.foot - 3, 45, 6, c('conc', 6)); L.front(-.2); d.rect(dx - 5, r.foot + 3, 45, 3, c('conc', 3)); F.lying(L, dx - 5, r.foot - 3, 45, 6, 'l'); L.front(0);
  T.board(L, r.x + 4, r.y + 8, 82, 18, 'FOG HORN', { face: ['white', 4], ink: ['ink', 1], edge: [RED, 3], lw: 7, lh: 10, gap: 3, wear: false });
  G.window(L, r.x + 24, r.foot - 43, 42, 20, { t: 3, frame: [RED, 4], cols: 3, bar: 1, scene: S.motor, key: 'fogv', lit: true });
  L.lamp('lamp.epw_fog_door', goose(L, dx + 17, dy - 9, 8), { heightM: 2.5, what: 'over the engine house door' });
  /* the bench, in the lee of the tank side; a mug on it */
  put(L, 'bench', r.x + 14, r.foot + 9, 60, 'plank', 4); d.rect(r.x + 22, r.foot - 12, 5, 6, c('white', 5)); d.rect(r.x + 27, r.foot - 10, 2, 3, c('white', 4));
  /* the air tank on its block, with the pipe that feeds the horn */
  { const T0 = [2.13, .72], rr = .54; L.front(.1); const p = L.at(T0[0] - .57, .1, .34), q = L.at(T0[0] + .57, 1.3, .34); L.flat(.34); d.rect(p[0], q[1], q[0] - p[0], p[1] - q[1], c('conc', 6)); L.front(.1); d.rect(p[0], p[1], q[0] - p[0], 9, c('conc', 4)); d.rect(p[0], p[1] + 7, q[0] - p[0], 2, c('conc', 2));
    const zz = [.34, .62, .72, 1.6, 1.7, 2.58, 2.76, 2.88, 2.94], rad = [rr, rr, rr, rr, rr, rr, rr * .84, rr * .5, .02]; lathe(L, zz.map((z, i) => [[T0[0], T0[1], z], rad[i]]), [0, 0, 1], 10, (k, i, l) => { const s = l > .72 ? 6 : l > .42 ? 5 : l > .1 ? 4 : l > -.25 ? 2 : 1; return i === 1 || i === 3 ? c(RED, Math.max(1, s - 2)) : c('galv', s); });
    const top = L.at(T0[0], T0[1], 2.9); L.snow.ell(top[0], top[1] + 1, 13, 7, c('snow', 5)); L.front(.6); d.rect(top[0] - 1, top[1] - 10, 3, 11, c('char', 3)); d.rect(top[0] - 21, top[1] - 12, 23, 3, c('char', 4)); d.rect(top[0] - 21, top[1] - 10, 23, 1, c('char', 1)); d.rect(top[0] + 2, top[1] - 6, 5, 2, c('char', 3)); d.ell(top[0] + 9, top[1] - 5, 4, 4, c('ochre', 3)); d.ell(top[0] + 9, top[1] - 5, 2.6, 2.6, c('white', 6)); d.rect(top[0] - 3, top[1] - 13, 7, 2, c(RED, 4)); }
  L.info = { lot: 'lot.epw_fog', metres: [5.4, 4.4, 5], what: 'the fog signal house: engine house, air tank and horn' }; return L; } };

module.exports = { list: [light, keeper, fog], tools: { goose, under, chimney, LACE, TABLE, CAT, put, pt, lit, seen, plane, lathe, wire, octSide, octPts } };
