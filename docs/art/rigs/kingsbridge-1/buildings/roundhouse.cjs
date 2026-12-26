'use strict';
/* The roundhouse: eight stalls in a bow about the turntable, which lies fourteen metres south of this piece's pivot. Buff brick below, black tar in two steps above, a row of windows between the steps, brick fire walls
   that climb over the roof after every second stall. The doors look to the table, so the player sees all eight. Stall 1 is the east end, stall 8 the west end (true angles 41 to 139 about the table's middle).
   Stalls 3, 4 and 6 stand open: 3 is empty, in 4 an engine has her nose out of the door, in 6 one stands further in. 5 has its small door open. The rest are shut.
   Lengths in metres; a point of the bow is given by its distance r from the table's middle and its angle. */
const S = require('../lib/solid.cjs'), B = require('../lib/kb.cjs'), W = require('../lib/town.cjs'), { A } = S, { F, G, T, P, K, c, PX, GY, UZ } = A, R0 = Math.round, FL = Math.floor, { h2, hs, vn } = B, D = Math.PI / 180;

/* ---- a card: a thing painted straight from the front and then laid on any face, turned as that face is. Where nothing is painted there is a hole. Its lit windows and its snow go with it */
function card(name, wide, high, fn) { const w = R0(wide * PX), h = R0(high * UZ), L = A.piece(name, w, h, { px: 0, py: h }); L.floor = new K.Canvas(w, h); fn(L, w, h); L.wide = wide; L.high = high; return L; }
const onCard = (C, u, v, U, V) => { const x = Math.min(C.w - 1, Math.max(0, FL(u / U * C.w))), y = Math.min(C.h - 1, Math.max(0, C.h - 1 - FL(v / V * C.h))); return y * C.w + x; };
const shy = (n) => { const t = S.tone(n); return t < -1 ? -1 : t > 0 ? 0 : t; };
/* a, b: the foot's two ends, left and right as one looks at the face; z0, z1 */
function lay(m, C, a, b, z0, z1, o = {}) { const v = [[a[0], a[1], z0], [b[0], b[1], z0], [b[0], b[1], z1], [a[0], a[1], z1]]; return m.quad(v, ['buff', 4], Object.assign({ card: C, tex: (q) => { const id = C.day.d[onCard(C, q.u, q.v, q.U, q.V)]; return id ? [K.NAMES[K.RAMP_OF[id]], K.STEP_OF[id] + (o.even ? 0 : shy(q.n)), true] : false; } }, o)); }
/* after the solids are drawn: the cards' night and snow */
function finishCards(L) { const e = S.V; for (let y = 0; y < L.h; y++) for (let x = 0; x < L.w; x++) { const i = y * L.w + x; if (!L.day.d[i]) continue; const q = L.where(x, y); if (!q || !q.f.card) continue; const f = q.f, v = f.v, U = e.len(e.sub(v[1], v[0])), V = e.len(e.sub(v[3], v[0])), p = e.sub([q.x, q.y, q.z], v[0]), k = onCard(f.card, e.dot(p, e.unit(e.sub(v[1], v[0]))), e.dot(p, e.unit(e.sub(v[3], v[0]))), U, V); if (f.card.night.d[k]) L.night.d[i] = f.card.night.d[k]; if (f.card.snow.d[k]) L.snow.d[i] = f.card.snow.d[k]; }
  /* the snow on a coping: one calm strip with a shaded edge to the east, or a fire wall would be lost in the snow of the roof */
  for (let y = 0; y < L.h; y++) for (let x = 0; x < L.w; x++) { const i = y * L.w + x; if (!L.snow.d[i]) continue; const q = L.where(x, y); if (!q) continue; if (q.f.dome) { L.snow.d[i] = c('snow', q.n[0] < .25 ? 5 : 3); continue; } if (!q.f.coping) continue; let e = 0; for (let k = 1; k <= 4 && !e; k++) { const g = L.where(x + k, y); if (!g || g.f !== q.f) e = k; } L.snow.d[i] = c('snow', e && e < 5 ? 1 : 5); } }
/* roofs of tar paper in rolls laid along the eave, a lap every metre and a half, a newer strip here and there; q.v runs up the slope */
const tTar = (key, o = {}) => { const k = hs(key), w = o.w || 1.5; return (q) => { const j = FL(q.v / w), v = q.v - j * w, i = FL(q.u / 3.7 + h2(j, 1, k)), h = h2(i, j, k + 1), g = .75 * vn(q.x / 3.6, q.y / 2.6, k + 2) + .25 * vn(q.x / 1.1, q.y / .8, k + 3); if (v < .075) return -1; return h < .1 ? -1 : h > .94 ? 1 : g > .8 ? 1 : g < .2 ? -1 : 0; }; };
const tools = { card, lay, finishCards, tTar, shy };

/* ==== the measures ==== */
const N = -14, HALF = 7, SEC = 1 / Math.cos(HALF * D), RD = 22, EAVE = 7, RC = 30, ZF = 7.75, ZC = 9.45, RT = 37.6, ZT = 10.1, RB = 47, ZB = 6.9, DW = 3.9, DH = 5.05, STALL = [1, 2, 3, 4, 5, 6, 7, 8], ang = (i) => 41 + (i - 1) * 14, edge = (k) => 34 + 14 * k;
const at = (r, a) => [Math.cos(a * D) * r, Math.sin(a * D) * r + N], pt = (r, a, z) => [...at(r, a), z];
const OPEN = { 3: 'empty', 4: 'out', 6: 'in' }, LEAF = { 3: [92, 150], 4: [118, 125], 6: [150, 116] };

/* ---- one leaf of a stall's door, 1.95 m by 5.05: a frame, boards on the slant, six panes at the head */
function leaf(d, L, x, y, w, h, key, o = {}) { const k = hs(key), s = o.step || 3, r = 'oxide', night = L.night; d.rect(x, y, w, h, c(r, s)); for (let i = 0; i < w; i += 8) { const e = h2(i, 1, k), t = e < .22 ? -1 : e > .84 ? 1 : 0; d.rect(x + i, y, 8, h, c(r, s + t)); d.rect(x + i, y, 2, h, c(r, s - 1 + Math.min(0, t))); }
  if (o.mended) { d.rect(x + 24, y + 62, 16, h - 72, c('plank', 5)); d.rect(x + 24, y + 62, 2, h - 72, c('plank', 3)); d.rect(x + 32, y + 62, 2, h - 72, c('plank', 3)); }
  for (const yy of [y, y + 46, y + h - 14]) { d.rect(x, yy, w, 8, c(r, s + 1)); d.rect(x, yy + 7, w, 2, c(r, s - 2)); } for (const xx of [x, x + w - 7]) { d.rect(xx, y, 7, h, c(r, s + 1)); d.rect(xx + 6, y, 1, h, c(r, s - 1)); }
  d.line(x + (o.flip ? w - 8 : 7), y + h - 15, x + (o.flip ? 7 : w - 8), y + 56, c(r, s + 1), 5);
  B.grid(L, x + 9, y + 10, w - 18, 33, 3, 2, { key: key + 'g', much: o.much == null ? .9 : o.much, boarded: false }); d.rect(x + 7, y + 44, w - 14, 2, c(r, s + 2));
  d.shadeRect(x, y + h - 9, w, 9, -1); for (let i = 0; i < w; i += 5) d.shadeRect(x + i, y + h - 9 - R0(9 * vn(i / 11, 2, k + 3)), 5, 10, -1); }
/* ---- the front of a stall: two brick piers, a beam of concrete, the number, soot over the doors that are used most */
function front(i) { const st = OPEN[i], wide = 2 * RD * Math.tan(HALF * D); return card('stall_front_' + i, wide, EAVE - .2, (L, w, h) => { const d = L.day, x0 = R0((w - DW * PX) / 2), dw = R0(DW * PX), dh = R0(DH * UZ), top = h - dh, k = hs('front' + i);
    calm(L, 0, 0, w, h, 'rhf' + i, 5); for (const x of [0, x0 + dw + 6]) { const ww = x0 - 6; B.pour(L, x, h - 26, ww, 26, { key: 'rhp' + i + x, step: 4, run: .2, mend: false }); d.rect(x, h - 27, ww, 3, c('pale', 6)); }
    /* iron guards at the corners of the piers, where a passing engine would knock the brick */
    d.rect(x0 - 8, top - 12, dw + 16, 13, c('pale', 5)); d.rect(x0 - 8, top - 12, dw + 16, 2, c('pale', 6)); d.rect(x0 - 8, top - 1, dw + 16, 2, c('pale', 2)); for (const x of [x0 - 6, x0 + dw]) { d.rect(x, top, 6, dh, c('steel', 3)); d.rect(x, top, 2, dh, c('steel', 4)); }
    /* soot: a tongue of it from the middle of the beam up to the eave */
    const soot = st ? 1 : i === 7 ? .7 : .35; for (let x = 0; x < w; x += 4) { const u = Math.abs(x - w / 2) / (w / 2), hgt = (1 - u * u * 1.5) * soot * (.6 + .8 * vn(x / 26, 2, k)); if (hgt > .22) d.shadeRect(x, 0, 4, top + 1, -1); if (hgt > .72) d.shadeRect(x, 0, 4, top - 5, -1); }
    { const bx = R0(w / 2) - 16, by = top - 27; d.rect(bx, by, 32, 24, c('cream', 3)); d.rect(bx + 2, by + 2, 28, 20, c('navy', 1)); B.letters(d, bx + 11, by + 5, String(i), c('cream', 5), 10, 14, 0, 3); }
    if (st) { d.rect(x0, top + 1, dw, dh - 1, 0); return; }
    d.rect(x0, top + 1, dw, dh - 1, c('ink', 0)); const lw = R0(dw / 2) - 2; leaf(d, L, x0 + 1, top + 2, lw, dh - 4, 'lf' + i + 'a', { step: i === 2 ? 4 : 3, much: [0, .3, .95, 0, 0, .95, 0, .8, .2][i] }); leaf(d, L, x0 + dw - lw - 1, top + 2, lw, dh - 4, 'lf' + i + 'b', { step: i === 8 ? 4 : 3, flip: true, mended: i === 7, much: [0, .3, .95, 0, 0, .95, 0, .8, .2][i] });
    d.rect(x0 + 1, h - 3, dw - 2, 3, c('ink', 1)); d.rect(x0 + R0(dw / 2) - 7, top + 72, 14, 5, c('steel', 4)); d.rect(x0 + R0(dw / 2) - 7, top + 76, 14, 1, c('steel', 1));
    /* the small door in the big one: in 5 it is open and somebody has light in there */
    if (i === 5 || i === 1) { const x = i === 5 ? x0 + 18 : x0 + dw - lw + 14, y = h - 49; d.rect(x - 2, y - 2, 34, 49, c('oxide', 1)); if (i === 5) { d.rect(x, y, 30, 46, c('ink', 1)); L.night.rect(x, y, 30, 46, c('warm', 4)); L.night.rect(x, y, 30, 12, c('warm', 5)); d.rect(x, y + 34, 30, 12, c('ink', 2)); L.night.rect(x, y + 34, 30, 12, c('warm', 3)); d.rect(x + 18, y + 18, 9, 24, c('ink', 0)); L.night.rect(x + 18, y + 18, 9, 24, c('warm', 1)); } else { d.rect(x, y, 30, 46, c('oxide', 4)); d.rect(x + 28, y, 2, 46, c('oxide', 2)); d.rect(x + 22, y + 22, 4, 5, c('brass', 3)); } }
  }); }
const leafCard = (key, o) => card(key, DW / 2, DH, (L, w, h) => leaf(L.day, L, 0, 0, w, h, key, o));
/* the long windows between the two roofs */
const lights = (i) => card('lights_' + i, 2 * RC * Math.tan(HALF * D), ZC - ZF, (L, w, h) => { const d = L.day; F.boards(L, 0, 0, w, h, 'creamb', 3, { course: 6, key: 'rhl' + i, under: 5, damp: 0 }); const n = 3, g = 9, ww = R0((w - 26 - g * (n - 1)) / n); for (let j = 0; j < n; j++) B.grid(L, 13 + j * (ww + g), 9, ww, h - 21, 5, 2, { key: 'rhw' + i + j, much: [.2, .85, .97, .97, .85, .97, .6, .35][i - 1] }); });

/* ==== an engine seen from her front, standing in the dark of a stall. Her nose is at y 0 and she reaches north; z is up from the rail */
function engineFront(m, o = {}) { const lit = (a, b, e) => (q) => q.n[2] > .45 ? ['warm', a] : q.n[1] < -.8 ? ['warm', b] : ['warm', e], dark = lit(2, 1, 1), warm = lit(3, 1, 2), M = (r, s, n = dark) => [[r, s], { night: n, bare: true }];
  const box = (p, d, r, s, n, e) => m.box(p, d, [r, s], Object.assign({ night: n || dark, bare: true }, e));
  /* wheels and frames, mostly dark */
  box([0, 2.4, .15], [1.9, 3.4, 1.5], 'ink', 0, () => ['warm', 0]); for (const x of [-.72, .72]) box([x, 1.1, 0], [.16, 1, .85], 'steel', 3);
  /* a thin bar is drawn as a line; its light at night is set on it here */
  const bar = (fn, n) => { const k = m.f.length; fn(); for (let j = k; j < m.f.length; j++) m.f[j].night = n; };
  /* the pilot beam in red, its two footboards, the coupler */
  box([0, .05, .72], [2.72, .28, .46], 'red', 3, lit(4, 3, 2), { top: ['red', 4] }); box([0, .06, 1.18], [2.72, .34, .06], 'loco', 4); box([-.86, -.28, .22], [.96, .42, .07], 'plank', 4); box([.86, -.28, .22], [.96, .42, .07], 'plank', 4); for (const x of [-1.25, -.48, .48, 1.25]) box([x, -.12, .22], [.07, .07, .55], 'steel', 2);
  box([0, -.3, .78], [.34, .5, .3], 'steel', 4); box([0, -.56, .72], [.24, .1, .42], 'steel', 5);
  /* cylinders */
  for (const x of [-1.16, 1.16]) { m.drum([x, 1.35, .5], .4, 1.2, ['loco', 3], { yaw: 90, n: 14, night: dark, bare: true, end: ['loco', 4], endO: { night: () => ['warm', 2], bare: true } }); box([x * .96, 1.35, 1.25], [.62, 1.2, .42], 'loco', 3); }
  /* the running boards, the braces down to the beam */
  for (const x of [-1.12, 1.12]) box([x, 2.2, 1.86], [.4, 2.4, .07], 'loco', 4, warm);
  /* boiler and smokebox */
  const cz = 2.46, r = .93, y0 = .62, K2 = 24, p = (R, i, y) => { const a = i / K2 * Math.PI * 2; return [Math.cos(a) * R, y, cz + Math.sin(a) * R]; };
  for (let i = 0; i < K2; i++) m.face([p(r, i, y0), p(r, i, 5), p(r, i + 1, 5), p(r, i + 1, y0)], ['loco', 3], { night: (q) => ['warm', q.n[2] > .82 ? 3 : q.n[2] > .3 ? 2 : 1], bare: true, tone: ((a) => { const l = -Math.cos(a) * .6 + Math.sin(a) * .7; return l > .7 ? 2 : l > .25 ? 1 : l > -.3 ? 0 : -1; })((i + .5) / K2 * Math.PI * 2) });
    /* her face: a rim, the round door a little proud with its strap and its wheel */
  const face = (R, y, mat, o2) => m.face(Array.from({ length: K2 }, (_, i) => p(R, i, y)), mat, Object.assign({ tone: 0, bare: true }, o2));
  face(r, y0, ['loco', 5], { night: ['warm', 2] }); face(r - .09, y0 - .01, ['loco', 3], { night: ['warm', 1] }); face(.66, y0 - .05, ['loco', 1], { night: ['warm', 0] }); face(.6, y0 - .08, ['loco', 4], { night: ['warm', 1] });
  box([.02, y0 - .1, cz + .16], [1.24, .03, .1], 'loco', 5, () => ['warm', 2]); box([.02, y0 - .1, cz - .28], [1.24, .03, .1], 'loco', 5, () => ['warm', 2]); face(.17, y0 - .12, ['steel', 5], { night: ['warm', 3] }); face(.08, y0 - .14, ['brass', 3], { night: ['warm', 5] });
  /* headlight on its bracket, bell, chimney */
  box([0, y0 + .2, cz + r - .04], [.5, .42, .1], 'loco', 4); m.drum([0, y0 + .16, cz + r + .06], .25, .42, ['loco', 4], { yaw: 90, n: 14, night: dark, bare: true }); { const Y = y0 - .06, z = cz + r + .31, f2 = (R, mat, n, dy) => m.face(Array.from({ length: 16 }, (_, i) => [Math.cos(i / 8 * Math.PI) * R, Y - dy, z + Math.sin(i / 8 * Math.PI) * R]), mat, { tone: 0, night: n, bare: true }); f2(.25, ['brass', 3], ['warm', 4], 0); f2(.19, ['cream', 5], o.lamp ? ['warm', 6] : ['warm', 3], .01); }
  m.cyl([0, y0 + 1.05, cz + r - .1], .27, .72, ['loco', 3], { r2: .36, n: 14, night: dark, bare: true, top: ['ink', 0], topO: { bare: true } }); m.cyl([0, y0 + 1.05, cz + r + .6], .4, .1, ['loco', 5], { n: 14, night: warm, bare: true, top: ['ink', 0], topO: { bare: true } });
  /* marker lamps, hand rails, the two steps */
  for (const x of [-.98, .98]) { box([x, .55, cz + .62], [.16, .16, .24], 'steel', 4); bar(() => m.rod([x * 1.1, .02, 1.2], [x * .62, y0 - .02, cz - .58], .04, ['loco', 6]), ['warm', 3]); } bar(() => m.tube([[-.78, y0 - .1, cz + .42], [-.5, y0 - .12, cz + .76], [.5, y0 - .12, cz + .76], [.78, y0 - .1, cz + .42]], .03, ['brass', 3]), ['warm', 4]); }

/* the freight engine from in front: red beam, end rails in cream, the short nose with its two lenses, the cab behind it with its two panes and its rounded roof */
function dieselFront(m, o = {}) { const lit = (a, b, e) => (q) => q.n[2] > .45 ? ['warm', a] : q.n[1] < -.8 ? ['warm', b] : ['warm', e], dark = lit(2, 1, 1), body = lit(4, 2, 1), pale = lit(5, 4, 3), step = lit(3, 2, 1);
  const box = (p, d, r, s, n, e) => m.box(p, d, [r, s], Object.assign({ night: n || dark, bare: true }, e)), bar = (fn, n) => { const k = m.f.length; fn(); for (let j = k; j < m.f.length; j++) m.f[j].night = n; };
  /* wheels in the dark, the deck, the beam with its steps and its coupler */
  box([0, 2.6, .12], [2, 4, 1], 'ink', 0, () => ['warm', 0]); for (const x of [-.72, .72]) box([x, 1.3, 0], [.16, 1, .85], 'steel', 3); box([0, 3.2, 1.12], [2.9, 6.2, .12], 'char', 4, step);
  box([0, .05, .62], [2.9, .26, .62], 'oxide', 3, lit(4, 3, 2), { top: ['oxide', 4] }); for (const x of [-1.14, 1.14]) { box([x, .02, .16], [.52, .34, .44], 'char', 1, () => ['warm', 0]); box([x, -.1, .16], [.52, .1, .07], 'steel', 4); box([x, -.1, .4], [.52, .1, .07], 'steel', 4); }
  box([0, -.28, .72], [.34, .48, .3], 'steel', 4); box([0, -.54, .66], [.24, .1, .42], 'steel', 5); box([0, .1, 1.24], [2.9, .3, .05], 'cream', 4, pale);
  /* the nose: two shoulders and a lid, so that it is not a box */
  { const y0 = 1.05, y1 = 3, zB = 1.26, pr = [[-.86, zB], [.86, zB], [.86, 2.42], [.56, 2.78], [-.56, 2.78], [-.86, 2.42]]; m.prism(pr, y0, y1, ['duck', 3], { night: body, bare: true }); m.box([0, 2, 2.79], [.7, .5, .03], ['duck', 4], { night: lit(5, 3, 3), bare: true }); box([.36, y0 - .02, 1.42], [.5, .03, .8], 'duck', 2, () => ['warm', 1]);
    const eye = (z) => { const ring = (R, y, mat, n) => m.face(Array.from({ length: 14 }, (_, i) => [Math.cos(i / 7 * Math.PI) * R, y, z + Math.sin(i / 7 * Math.PI) * R]), mat, { tone: 0, night: n, bare: true }); ring(.23, y0 - .03, ['ink', 1], ['warm', 1]); ring(.165, y0 - .04, ['cream', 5], o.lamp ? ['warm', 6] : ['warm', 3]); }; eye(2.46); eye(2.03); }
  /* the cab */
  { const y0 = 3, y1 = 6.2, Y = 1.45, zE = 3.58, pr = [[-Y, 1.26], [Y, 1.26], [Y, zE], [-Y, zE]]; m.prism(pr, y0, y1, ['duck', 2], { night: lit(4, 2, 1), bare: true }); for (const s2 of [-1, 1]) { box([s2 * .82, y0 - .03, 2.76], [1.0, .05, .7], 'cream', 4, pale); box([s2 * .82, y0 - .07, 2.83], [.86, .05, .56], 'glass', 1, () => ['warm', 5]); } box([-1.18, y0 - .05, 1.42], [.4, .04, 1.2], 'duck', 1, () => ['warm', 1]);
    const roof = [-1.56, -1.2, -.6, 0, .6, 1.2, 1.56], zr = (x) => 4.12 - .56 * (Math.abs(x) / 1.56) ** 2.2; for (let i = 1; i < roof.length; i++) m.quad([[roof[i - 1], y0 - .2, zr(roof[i - 1])], [roof[i], y0 - .2, zr(roof[i])], [roof[i], y1, zr(roof[i])], [roof[i - 1], y1, zr(roof[i - 1])]], ['creamb', [3, 3, 2, 2, 1, 1][i - 1]], { tone: 0, bare: true, night: ['warm', [4, 4, 3, 3, 2, 2][i - 1]] });
    m.face([[-1.56, y0 - .21, zE - .02], [1.56, y0 - .21, zE - .02], ...roof.slice().reverse().map(x => [x, y0 - .21, zr(x)])], ['creamb', 1], { tone: 0, bare: true, night: ['warm', 2] }); for (const x of [-.24, 0, .24]) m.drum([x, 3.2, 4.2], .09, .5, ['brass', 4], { yaw: 90, n: 10, night: lit(5, 5, 3), bare: true }); }
  /* the hood runs on behind the cab; the end rails, and the sheaf somebody tied there at the last harvest */
  bar(() => { for (const s2 of [-1, 1]) { m.rod([s2 * 1.4, .1, 1.24], [s2 * 1.4, .1, 2.2], .035, ['cream', 5]); m.rod([s2 * .5, .1, 1.24], [s2 * .5, .1, 2.2], .035, ['cream', 5]); m.rod([s2 * 1.4, .1, 2.2], [s2 * .5, .1, 2.2], .035, ['cream', 5]); } }, ['warm', 6]); }

/* ==== the house ==== */
function build() { const m = S.mesh();
  const wedge = (k, r0, z0, r1, z1, mat, o) => m.quad([pt(r0 * SEC, edge(k + 1), z0), pt(r0 * SEC, edge(k), z0), pt(r1 * SEC, edge(k), z1), pt(r1 * SEC, edge(k + 1), z1)], mat, o);
  for (let k = 0; k < 8; k++) { const i = k + 1, a = ang(i), l = at(RD * SEC, edge(k + 1)), r = at(RD * SEC, edge(k));
    /* a slope that looks west is lit, one that looks east is not; the steps between neighbours tell the bow */
    const nearT = [4, 4, 4, 3, 3, 3, 2, 2][k], farT = [1, 1, 1, 1, 2, 2, 2, 3][k];
    lay(m, front(i), l, r, 0, EAVE - .2);
    wedge(k, RD - .5, EAVE - .08, RC, ZF, ['asph', nearT], { tone: 0, tex: tTar('rn' + k) }); m.quad([pt((RD - .5) * SEC, edge(k + 1), EAVE - .36), pt((RD - .5) * SEC, edge(k), EAVE - .36), pt((RD - .5) * SEC, edge(k), EAVE - .11), pt((RD - .5) * SEC, edge(k + 1), EAVE - .11)], ['creamb', 5], { tone: shy([-Math.cos(a * D), -Math.sin(a * D), 0]), tex: (q) => q.v < .07 ? -2 : 0 });
    lay(m, lights(i), at(RC * SEC, edge(k + 1)), at(RC * SEC, edge(k)), ZF - .02, ZC);
    m.quad([pt((RC - .4) * SEC, edge(k + 1), ZC - .2), pt((RC - .4) * SEC, edge(k), ZC - .2), pt((RC - .4) * SEC, edge(k), ZC + .02), pt((RC - .4) * SEC, edge(k + 1), ZC + .02)], ['creamb', 5], { tone: shy([-Math.cos(a * D), -Math.sin(a * D), 0]) });
    wedge(k, RC - .4, ZC, RT, ZT, ['asph', nearT], { tone: 0, tex: tTar('ru' + k) }); wedge(k, RT, ZT, RB + .3, ZB, ['asph', farT], { tone: 0, tex: tTar('rf' + k, { w: 1.9 }) });
    /* the smoke jack: a flared hood of boards, a round pipe, a hat; the engines' chimneys stand under them */
    m.move([0, N, 0], a - 90, () => { const y = 25.6, z = EAVE + (y - RD + .5) / (RC - RD + .5) * (ZF - EAVE); m.box([0, y, z - .25], [1.5, 1.5, .95], ['ironold', 1], { taper: .32, bare: true, tex: (q) => q.u % .3 < .07 ? -1 : 0 }); m.cyl([0, y, z + .66], .36, 1.35, ['char', 3], { n: 14, bare: true, tex: (q) => (q.z - z) % .7 < .07 ? -1 : 0 }); m.cyl([0, y, z + 2.2], .64, .34, ['char', 5], { n: 14, r2: .1, dome: 1 }); m.rod([-.3, y, z + 1.95], [-.42, y, z + 2.25], .04, ['char', 2]); m.rod([.3, y, z + 1.95], [.42, y, z + 2.25], .04, ['char', 2]); }); }
  /* the low roll of tar over each hip */
  for (let k = 1; k < 8; k++) if (k % 2) m.move([0, N, 0], edge(k) - 90, () => { const roll = (r0, z0, r1, z1, s) => m.quad([[-.13, r0 * SEC, z0 + .06], [.13, r0 * SEC, z0 + .06], [.13, r1 * SEC, z1 + .06], [-.13, r1 * SEC, z1 + .06]], ['asph', s], { tone: 0 }); roll(RD - .5, EAVE - .08, RC, ZF, 5); roll(RC - .4, ZC, RT, ZT, 5); roll(RT, ZT, RB + .3, ZB, 3); });
  /* fire walls: brick, stepping up with the roof, capped in pale concrete. The two ends are the same wall seen to the ground, with their windows */
  const steps = [[RD - .75, RC - .4, EAVE - .25, 8.45], [RC - .4, RT + 1, ZF, 10.35], [RT + 1, 43, ZB, 9.3], [43, RB + .35, ZB, 8.1]], tk = .4;
  for (const k of [0, 2, 4, 6, 8]) m.move([0, N, 0], edge(k) - 90, () => { const end = k === 0 || k === 8, brick = (key, z0) => { const t = tools.brickUV(key); return (q) => t(q, z0); };
    for (const [r0, r1, z0, z1] of steps) { const lo = end ? 0 : z0 - .4; for (const s of [-1, 1]) { const x = s * tk / 2, f = s < 0 ? [[x, r1 * SEC, lo], [x, r0 * SEC, lo], [x, r0 * SEC, z1], [x, r1 * SEC, z1]] : [[x, r0 * SEC, lo], [x, r1 * SEC, lo], [x, r1 * SEC, z1], [x, r0 * SEC, z1]]; if (!(end && (k === 0 ? s > 0 : s < 0))) m.quad(f, ['buff', 5], { tone: s < 0 ? 0 : -1, tex: brick('fw' + k + r0, lo) }); }
      m.quad([[-tk / 2, r0 * SEC, lo], [tk / 2, r0 * SEC, lo], [tk / 2, r0 * SEC, z1], [-tk / 2, r0 * SEC, z1]], ['buff', 5], { tone: 0 }); m.box([0, (r0 + r1) / 2 * SEC, z1], [tk + .12, (r1 - r0) * SEC + .16, .17], ['pale', 4], { top: ['pale', 4], coping: 1, tex: (q) => Math.abs(q.n[2]) > .9 && (q.U > q.V ? q.u : q.v) % 1.5 < .1 ? -1 : 0 }); } });
  const far = RB + .35, nr = RD - .75; lay(m, endWall('E'), at(nr * SEC + .02, 34).map((v, i) => v + [.12, -.18][i]), at(far * SEC, 34).map((v, i) => v + [.12, -.18][i]), 0, 10.35); lay(m, endWall('W'), at(far * SEC, 146).map((v, i) => v + [-.12, -.18][i]), at(nr * SEC + .02, 146).map((v, i) => v + [-.12, -.18][i]), 0, 10.35);
  /* the open stalls: the floor as far as one sees it under the beam, the rails, the pit between them; the leaves thrown back; the engines */
  for (const i of [3, 4, 6]) m.move([0, N, 0], ang(i) - 90, () => { const w = DW / 2, y1 = RD + 7.4, zf = .01 + .004 * (i % 3); /* neighbours' floors cross far in; a hair's breadth between them keeps one on top */ m.quad([[-w, RD - .02, zf], [w, RD - .02, zf], [w + 5, y1, zf], [-w - 5, y1, zf]], ['asph', 1], { tone: 0, bare: true, floor: i, tex: (q) => inside(q, i, false), night: (q) => inside(q, i, true) });
    for (const s of [-1, 1]) m.quad(s < 0 ? [[s * w, RD, 0], [s * w, RD + .5, 0], [s * w, RD + .5, DH], [s * w, RD, DH]] : [[s * w, RD + .5, 0], [s * w, RD, 0], [s * w, RD, DH], [s * w, RD + .5, DH]], ['buff', 2], { tone: 0, night: ['warm', 4] });
    /* posts that carry the roof, and what stands beside them */
    for (const s of [-1, 1]) { m.box([s * 2.1, RD + 4.2, 0], [.34, .34, DH + 1], ['baulk', 2], { night: ['warm', 2] }); }
    if (i === 3) { m.cyl([-1.5, RD + 2.6, 0], .3, .85, ['blue', 2], { n: 12, bare: true, night: (q) => q.n[2] > .5 ? ['warm', 4] : ['warm', 2] }); m.cyl([-1.55, RD + 3.5, 0], .3, .85, ['oxide', 3], { n: 12, bare: true, night: (q) => q.n[2] > .5 ? ['warm', 4] : ['warm', 2] }); m.box([1.55, RD + 3, 0], [.5, 1.8, .8], ['plank', 3], { bare: true, top: ['plank', 5], night: (q) => q.n[2] > .5 ? ['warm', 5] : ['warm', 2] }); m.box([1.5, RD + 2.6, .8], [.2, .3, .16], ['steel', 5], { bare: true, night: ['warm', 6] }); m.box([1.6, RD + 3.3, .8], [.24, .5, .1], ['red', 4], { bare: true, night: ['warm', 6] }); }
    const [pw, pe] = LEAF[i]; for (const [s, phi] of [[-1, pw], [1, pe]]) { const hx = s * (w - .02), dx = -s * Math.cos(phi * D) * w, dy = -Math.sin(phi * D) * w, A0 = [hx, RD - .08], B0 = [hx + dx, RD - .08 + dy], C = leafCard('leaf' + i + s, { step: 3, flip: s > 0, much: 0 }); lay(m, C, s < 0 ? B0 : A0, s < 0 ? A0 : B0, .06, DH); lay(m, C, s < 0 ? A0 : B0, s < 0 ? B0 : A0, .06, DH); }
    if (OPEN[i] !== 'empty') m.move([0, OPEN[i] === 'out' ? RD - .95 : RD + .9, .1], 0, () => (i === 4 ? dieselFront : engineFront)(m, { lamp: OPEN[i] === 'out' })); });
  return m; }
tools.brickUV = (key, o = {}) => { const k = hs(key); return (q, z0 = 0) => { const Y = FL((q.v + z0) * UZ + 4000), X = FL(q.u * PX + 6000), a = FL(Y / 4), v = Y % 4, e = X + (a & 1) * 5, b = FL(e / 10), u = e % 10; let t = 0; const g = .75 * vn(X / 110, Y / 44, k) + .25 * vn(X / 30, Y / 12, k + 5), r = h2(FL(b / 2), a, k + 1); if (g > .9) t++; else if (g < .2) t--; if (r < .05) t--; if (v === 0) t--; else if (u === 0 && a % 2 === 0 && vn(X / 60, a / 7, k + 6) > .42) t--; if (q.V - q.v < .5 * (.2 + 1.6 * Math.pow(vn(X / 13, 3, k + 4), 2))) t--; return Math.max(-2, Math.min(1, t)); }; };
/* the same brick on a card, in pixels: long calm places, a few runs of darker brick, damp above the foot */
function calm(L, x, y, w, h, key, step) { const k = hs(key); B.paint(L, x, y, w, h, 'buff', step, (i, j) => { const Y = y + h - 1 - j, a = FL(Y / 4), v = Y % 4, X = i - x + (a & 1) * 5 + 400, b = FL(X / 10), u = X % 10, g = .8 * vn((i - x) / 90 + 5, j / 34, k) + .2 * vn(i / 26, j / 10, k + 4); let t = 0; if (g > .84) t++; else if (g < .17) t--; if (h2(FL(b / 3), a, k + 1) < .045) t--; if (v === 0) t--; else if (u < 2 && a % 2 === 0 && vn(X / 60, a / 7, k + 6) > .5) t--; if (Y < 24 + 26 * vn((i - x) / 31, 3, k + 2)) t--; return Math.max(-2, Math.min(1, t)); }); }
/* the floor of a stall: rails, the pit, oil; at night the light of the lamps in there, in three flat pools */
function inside(q, i, night) { const a = ang(i) * D, dx = q.x, dy = q.y - N, r = dx * Math.cos(a) + dy * Math.sin(a) - RD, s = Math.abs(dx * -Math.sin(a) + dy * Math.cos(a)), rail = s > .66 && s < .79, pit = s < .56 && r > 1.6; if (night) { if (pit) return ['warm', r < 2.1 ? 1 : 2]; if (rail) return ['warm', 5]; const e = Math.hypot(s - 1.4, (r - 2.6) * .9) + .5 * vn(q.x * 1.3, q.y * 1.3, 5); return ['warm', e < 1.2 ? 5 : e < 2.6 ? 4 : 3]; }
  if (rail) return ['iron', 5, true]; if (pit) return ['ink', r < 2.1 ? 2 : 0, true]; const g = vn(q.x / .9, q.y / .7, 11 + i); return ['asph', (r < .9 ? 3 : r < 2.6 ? 2 : 1) + (g > .7 ? 1 : g < .25 ? -1 : 0), true]; }
/* an end of the bow: twenty-five metres of brick, five tall windows with round heads, a door for the men, the steps of the fire wall along its top */
function endWall(side) { const wide = (RB + .35 - RD + .75) * SEC, high = 10.35, X = (r) => R0((r - RD + .75) * SEC * PX), steps = [[RD - .75, RC - .4, 8.45], [RC - .4, RT + 1, 10.35], [RT + 1, 43, 9.3], [43, RB + .35, 8.1]]; return card('end_' + side, wide, high, (L, w, h) => { const d = L.day, E = side === 'E', fx = (x, ww = 0) => E ? x : w - x - ww;
    calm(L, 0, 0, w, h, 'end' + side, 5); B.pour(L, 0, h - 22, w, 22, { key: 'endf' + side, step: 4, run: .2, mend: false }); d.rect(0, h - 23, w, 3, c('pale', 6));
    for (const r of [22, 26.6, 31.4, 36.2, 41, 45.8]) { const x = fx(X(r) - 8, 20); calm(L, x, 0, 20, h - 23, 'pil' + side + r, 6); d.rect(E ? x + 20 : x - 2, 0, 2, h - 23, c('buff', 2)); }
    const lit = [.2, .95, .7, .95, .3]; for (const [j, r] of [24.3, 29, 33.8, 38.6, 43.4].entries()) { if (j === 0 && true) { /* the men's door, a lamp, a bench beside it */ const x = fx(X(r) - 20, 40); T.door(L, x, h - 66, 40, 62, 'oxide', 3, { glass: true, frame: ['cream', 4] }); d.rect(x - 8, h - 4, 56, 4, c('pale', 6)); d.rect(x - 4, h - 74, 48, 6, c('pale', 5)); continue; }
      const ww = 62, hh = 104, x = fx(X(r) - 31, ww), y = h - 54 - hh; const arch = (e) => (t) => { t.rect(x - e, y, ww + 2 * e, hh, 1); t.ell(x + ww / 2, y, ww / 2 + e, 17 + e, 1); }; L.clip(L.mask(arch(6))); d.rect(x - 8, y - 26, ww + 16, 30, c('creamb', 5)); L.clip(L.mask(arch(0))); B.grid(L, x, y - 17, ww, hh + 17, 4, 6, { key: 'ew' + side + j, much: lit[j] }); L.clip(null); d.rect(x - 5, y + hh, ww + 10, 6, c('pale', 6)); d.rect(x - 5, y + hh + 5, ww + 10, 2, c('pale', 2)); L.snow.rect(x - 5, y + hh - 3, ww + 10, 5, c('snow', 5)); for (const q of [6, ww - 14]) d.shadeRect(x + q, y + hh + 7, 8, 16 + (q * 7 + j * 5) % 11, -1); }
    /* the steps cut out of the top; a dark band under the caps */
    for (const [r0, r1, z] of steps) { const a = fx(X(r0), X(r1) - X(r0)), ww = X(r1) - X(r0); d.rect(a, 0, ww, h - R0(z * UZ), 0); d.shadeRect(a, h - R0(z * UZ), ww, 5, -1); } d.d.forEach((v, i) => { if (!v) { L.night.d[i] = 0; L.snow.d[i] = 0; } }); }); }

function draw() { const m = build(), L = S.draw('roundhouse', m, { pad: 14, snow: true }), d = L.day; L.floor = new K.Canvas(L.w, L.h); finishCards(L);
  const P3 = (r, a, z = 0) => L.at(...pt(r, a, z)), up = (r, a, fn) => { L.front(at(r, a)[1]); fn(L.at(...at(r, a), 0)); };
  /* the doors as one sees them: the eight of the stalls, then the men's in the two end walls; each stands aslant, foot is the row of its sill's middle; the end walls hide a strip of the first and the last */
  { const E = at((RD - .75) * SEC + .02, 34)[0] + .12 - .25, way = ([x, n], z, u, e = 99) => { const a = L.at(Math.max(-e, x - u), n, z), b = L.at(Math.min(e, x + u), n, z); L.doors.push({ x: a[0], w: b[0] - a[0], foot: a[1] }); }; for (const i of STALL) way(at(RD, ang(i)), 0, DW / 2 * Math.sin(ang(i) * D), E); for (const [a, e] of [[34, 1], [146, -1]]) { const [x, n] = at(24.3 * SEC + .02, a); way([x + e * .12, n - .18], 4 / UZ, 20 / PX * Math.cos(34 * D)); } }
  /* lamps on bent arms on the piers between the doors */
  for (const [k, id] of [[1, 'roundhouse_1'], [3, 'roundhouse_3'], [5, 'roundhouse_5'], [7, 'roundhouse_7']]) { const r = RD * SEC, q = P3(r, edge(k), 5.75); L.front(at(r, edge(k))[1]); const p = F.gooseneck(L, q[0], q[1], 11, 'ink'); L.lamp(id, p, { heightM: 5.4, reach: 8, type: 'incandescent', north: +at(r, edge(k))[1].toFixed(2) }); }
  /* light that falls out of the open stalls, and the headlight of the engine in 4 */
  for (const i of [3, 4, 6]) L.lamp('stall_' + i, P3(RD - .1, ang(i), i === 3 ? 3.2 : 4.3), { heightM: i === 3 ? 3.2 : 4.3, reach: 6.5, type: 'incandescent', north: +at(RD - .1, ang(i))[1].toFixed(2) });
  L.lamp('engine_4', P3(RD + .1, ang(4), 2.36), { heightM: 2.4, reach: 7, type: 'headlight', north: +at(RD - .6, ang(4))[1].toFixed(2) });
  { const q = [at(24.3 * SEC, 34), at(24.3 * SEC, 146)]; q.forEach(([x, n], j) => { L.front(n - .4); const p = L.at(x + (j ? -.12 : .12), n - .2, 3.35), g = F.gooseneck(L, p[0], p[1], 11, 'ink'); L.lamp('roundhouse_end_' + (j ? 'w' : 'e'), g, { heightM: 3, reach: 6, type: 'incandescent', north: +(n - .2).toFixed(2) }); }); }
  /* small things at the feet of the piers: a bench where they eat, oil in cans, a tub with geraniums somebody waters, brooms, a wheel */
  up(RD - .75, edge(5) - .2, (p) => { P.bench(L, p[0] - 26, p[1] + 4, 50, 'plank', 4); d.rect(p[0] - 16, p[1] - 21, 10, 8, c('steel', 5)); d.rect(p[0] - 14, p[1] - 24, 6, 3, c('steel', 3)); d.rect(p[0] + 6, p[1] - 19, 7, 6, c('blue', 5)); L.snow.rect(p[0] - 24, p[1] - 16, 46, 4, c('snow', 5)); });
  up(RD - .7, edge(1) + .3, (p) => { W.cask(L, p[0] - 9, p[1] + 2, 22, 20); P.flowers(L, p[0] - 9, p[1] - 20, 20, ['red', 'white'], 'rhtub'); L.snow.rect(p[0] - 8, p[1] - 24, 18, 4, c('snow', 5)); });
  up(RD - .7, edge(4) + 1, (p) => { P.can(L, p[0] - 26, p[1] + 1, 'red'); P.can(L, p[0] - 10, p[1] + 2, 'green'); });
  up(RD - .55, edge(7), (p) => { P.broom(L, p[0] - 10, p[1], 40, 'yell'); d.line(p[0] + 2, p[1] - 38, p[0] + 7, p[1] - 10, c('plank', 5), 2); d.rect(p[0] + 3, p[1] - 13, 11, 13, c('steel', 4)); d.rect(p[0] + 3, p[1] - 13, 2, 13, c('steel', 5)); });
  up(RD - .6, edge(2) - .4, (p) => { d.ell(p[0], p[1] - 14, 14, 14, c('steel', 1)); d.ell(p[0], p[1] - 14, 11, 11, c('steel', 3)); d.ell(p[0], p[1] - 14, 9, 9, c('steel', 2)); for (let j = 0; j < 4; j++) { const t = j * Math.PI / 4 + .3; d.line(p[0] - Math.cos(t) * 9, p[1] - 14 - Math.sin(t) * 9, p[0] + Math.cos(t) * 9, p[1] - 14 + Math.sin(t) * 9, c('steel', 4), 2); } d.ell(p[0], p[1] - 14, 3, 3, c('steel', 5)); L.snow.rect(p[0] - 7, p[1] - 28, 14, 3, c('snow', 5)); });
  delete L.floor; const jack = (i) => { const [x, n] = at(25.6, ang(i)); return [...L.at(x, n, 9.35), i === 4 ? 'chimney' : 'steam']; };
  L.info = { metres: [79, 36, 10], group: 'yard', smokes: [jack(4), jack(6), jack(2)], table: L.at(0, N, 0) }; return L; }
module.exports = { name: 'roundhouse', draw, tools, engineFront };
