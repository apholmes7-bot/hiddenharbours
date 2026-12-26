'use strict';
// the lobster boats: nineteen hulls, nineteen dashes. They share the pieces and the way of building; what a
// skipper would know her by differs: the panel's stuff and edge, the bay over the wheel, the wheel, the lever
// and its side, the order of the gauges, the covers of the empty mounts, the wear, the things on the ledge.
// What stands on the ledge is a layer of its own, so a neighbour's things go with him and not with his hull; a
// thin line in the hull's own stripe colour is another, coloured when it is shown.
// Open boats show the water over a low ledge and a spray rail; hardtops stand inside their house.
const { P, M, admit, hx } = require('../lib/px.cjs'), m = require('../lib/mat.cjs'), O = require('../lib/open.cjs'), { S, lever, drive } = require('../lib/dash.cjs'), { load } = require('../lib/rigs.cjs'), { I, HANGS } = require('../lib/ledge.cjs');
const RIG = ['lobsterBoatVariantsIsoRig.js', 'LobsterBoatVariantsIso'], G = M.GEL, { at } = m;
const L = load([RIG[0]], RIG[1]), paintOf = (id) => { const p = L.paintRamps(id), o = {}; for (const k of ['top', 'boot', 'stripe', 'house']) o[k] = p[k].map((h) => admit(hx(h))); return o; };

// her order, outer place first to port, then from the wheel outward: w switches, t revs, s sounder, r radar,
// c compass, g plotter, f fuel, l lever
const SW = { switches: ['anchor', 'spot', 'nav', 'inst', 'deck', 'cabin', 'bilge', 'horn'] }, CAP = { kind: 'Cap', piece: null, w: 16 };
const place = (q, b) => { const e = b.seat ? { seat: 1 } : {}; return ({
  w: () => (b.breakers ? S.sw(Object.assign({}, SW, { piece: 'breakers_red' })) : S.sw(SW)), t: () => S.tach(e), s: () => S.sound(), r: () => S.radar(), c: () => (b.whiteCard ? S.compw(e) : S.comp(e)),
  g: () => S.plot(), v: () => S.speed(e), T: () => S.tach2(Object.assign({ piece: 'tach_small' }, e)), f: () => S.fuel(e), l: () => (b.lever === 'lever_bare' ? lever() : drive(b.lever, 120)) })[q](); };
const CLOSE = 'wlcsf';            // what a narrow screen keeps beside the wheel: 800 of its 844 px
const listsOf = (b) => { const [l, r] = b.order.split('|'), mk = (s) => [...s].map((q) => place(q, b)), cut = (s) => [...s].filter((q) => CLOSE.includes(q)).join(''); const now = () => ({ left: [CAP].concat(mk(l)), right: mk(r).concat([CAP]) }); return { now: now(), full: now(), phone: { left: mk(cut(l)), right: mk(cut(r)) } }; };

// ---- what a panel is made of ------------------------------------------------------------------------------------
const STUFF = {
  gel: { r: G, b: 4 }, cream: { r: M.CREAMH, b: 4 }, grey: { r: M.WORKG, b: 3, steel: 1 }, pale: { r: M.WORKG, b: 5, steel: 1 }, black: { r: M.BLACKG, b: 2 }, alloy: { r: M.ALLOY, b: 3, brushed: 1 }, green: { r: M.SAGE, b: 3, steel: 1 },
  varnish: { r: M.VARN, b: 3, wood: 1, ph: 34 }, oak: { r: M.OAK, b: 3, wood: 1, ph: 27 }, plank: { r: M.PLANK, b: 3, wood: 1, ph: 22, butt: 190 }, dark: { r: M.MAHOG, b: 3, wood: 1, ph: 34 }, cork: { r: P.CORK, b: 3 }, blue: { r: M.STEELG, b: 3, steel: 1 }, teak: { r: M.TEAK, b: 3, wood: 1, ph: 17 }, ply: { r: M.PLY, b: 4, sheets: 1 },
};
function stuff(c, b, p, x, y, w, h, seed) {
  const s = b.stuff === 'own' ? { r: p.top, b: 3 } : STUFF[b.stuff]; c.clip(x, y, w, h, () => {
    if (s.wood) m.boards(c, x, y, w, h, s.r, { ph: s.ph, base: s.b, seed: seed || 5, butt: s.butt || 0 }); else c.rect(x, y, w, h, at(s.r, s.b));
    if (s.steel) for (let q = 96; q < 1280; q += 206) { c.rect(q, y, 2, h, at(s.r, s.b + 1)); c.rect(q + 2, y, 2, h, at(s.r, s.b - 1)); }
    if (s.brushed) for (let q = y + 5; q < y + h; q += 9) c.rect(x, q, w, 1, at(s.r, s.b + ((q / 9 | 0) & 1 ? 1 : -1)));
    if (s.sheets) { for (let q = 88; q < 1280; q += 214) { c.rect(q, y, 2, h, at(s.r, s.b - 2)); for (const e of [q - 7, q + 7]) for (let v = y + 14; v < y + h; v += 38) c.rect(e, v, 2, 2, at(s.r, s.b - 2)); } for (let q = 0; q < w; q += 61) { const gx = x + q + ((q * 11) % 23), gy = y + 13 + ((q * 29) % Math.max(11, h - 24)); c.rect(gx, gy, 30, 1, at(s.r, s.b - 1)); c.rect(gx + 9, gy + 3, 34, 1, at(s.r, s.b - 1)); } }
  }); return s; }

// ---- one of her two pods, at either hand of the bay ----------------------------------------------------------------
function pod(c, b, p, x0, x1, dir) {
  const s = b.stuff === 'own' ? { r: p.top, b: 3 } : STUFF[b.stuff], y = b.y || 8, w = x1 - x0, bot = 144, cut = b.cut || 0, r = b.round || 0;
  const line = (v) => { let i = 0; if (cut && v < cut) i = cut - v; if (r && v < r) i = r - Math.floor(Math.sqrt(Math.max(0, r * r - (r - v) * (r - v)))); return i; };
  c.as('none', () => { for (let v = 0; v < bot - y; v++) { const i = line(v); c.clip(x0 + i, y + v, w - 2 * i, 1, () => stuff(c, b, p, x0, y, w, bot - y, dir > 0 ? 6 : 5)); }
    const i0 = line(0); c.rect(x0 + i0, y, w - 2 * i0, 2, at(s.r, s.b + 2)); c.rect(x0, y + Math.max(r, cut), 3, bot - y, at(s.r, s.b + 1)); c.rect(x1 - 4, y + Math.max(r, cut), 4, bot - y, at(s.r, s.b - 2)); dress(c, b, p, x0, x1, y, Math.max(r, cut)); if (b.chips) m.chips(c, x0 + 14, 22, w - 28, 108, b.chips, 7 + dir * 3 + b.chips, s.r, s.b); }); }
// her colour on it
function dress(c, b, p, x0, x1, y, r) { const T = p.top, K = p.stripe, w = x1 - x0;
  if (b.dress === 'cap') { c.rect(x0 + r, y, w - 2 * r, 10, T[3]); c.rect(x0 + r, y, w - 2 * r, 3, T[5]); c.rect(x0 + r, y + 8, w - 2 * r, 2, T[1]); }
  if (b.dress === 'foot') { c.rect(x0, 112, w, 32, T[3]); c.rect(x0, 110, w, 3, K[3]); c.rect(x0, 113, w, 2, T[5]); c.rect(x0, 140, w, 4, T[1]); }
  if (b.dress === 'stripe') { c.rect(x0 + 4, 122, w - 8, 9, T[3]); c.rect(x0 + 4, 122, w - 8, 2, T[5]); c.rect(x0 + 4, 134, w - 8, 3, K[2]); }
  if (b.dress === 'panel' && (b.panel === 'port') === (x0 < 640)) { c.rrect(x0 + 5, 17, w - 10, 122, 6, T[1]); c.rrect(x0 + 5, 17, w - 10, 120, 6, T[3]); c.rect(x0 + 11, 17, w - 22, 2, T[5]); }
  if (b.dress === 'line') { c.rect(x0 + 8, 14, w - 16, 3, K[3]); c.rect(x0 + 8, 128, w - 16, 3, K[3]); c.rect(x0 + 8, 14, 3, 117, K[3]); c.rect(x1 - 11, 14, 3, 117, K[2]); }
  if (b.dress === 'frame') { c.rect(x0, y, w, 9, T[4]); c.rect(x0, y, w, 2, T[6]); c.rect(x0, y + 7, w, 2, T[2]); c.rect(x0, 134, w, 10, T[3]); for (const x of [x0, x1 - 10]) { c.rect(x, y, 10, 144 - y, T[3]); c.rect(x, y, 3, 144 - y, T[5]); c.rect(x + 8, y, 2, 144 - y, T[1]); } } }

// ---- the bay over the wheel ------------------------------------------------------------------------------------------
const BL = 514, BR = 766;
function ledge(c, b, p, y) { const s = b.stuff === 'own' ? { r: p.top, b: 3 } : STUFF[b.stuff], q = b.ledge === 'own' ? p.top : b.ledge ? M[b.ledge] : s.r, k = Math.min(q.length - 2, 4); stuff(c, b, p, BL - 6, y + 6, BR - BL + 12, 144 - y, 9); c.rect(BL - 6, y, BR - BL + 12, 7, at(q, k)); c.rect(BL - 6, y, BR - BL + 12, 2, at(q, k + 1)); c.rect(BL - 6, y + 6, BR - BL + 12, 2, at(q, k - 2)); c.rect(BL - 6, y + 8, BR - BL + 12, 3, at(s.r, s.b - 1)); run(c, b, p); }
// the colour that runs along the pods' foot runs on under the ledge
function run(c, b, p) { const T = p.top, K = p.stripe, x = BL - 6, w = BR - BL + 12;
  if (b.dress === 'foot') { c.rect(x, 112, w, 32, T[3]); c.rect(x, 110, w, 3, K[3]); c.rect(x, 113, w, 2, T[5]); c.rect(x, 140, w, 4, T[1]); }
  if (b.dress === 'stripe') { c.rect(x, 122, w, 9, T[3]); c.rect(x, 122, w, 2, T[5]); c.rect(x, 134, w, 3, K[2]); }
  if (b.dress === 'line') c.rect(x, 128, w, 3, K[3]); if (b.dress === 'frame') c.rect(x, 134, w, 10, T[3]); }
const RAIL = {        // over the ledge of an open boat, the water showing through
  tube(c, y) { m.rail(c, BL - 4, y, BR + 4, y, 5); for (const x of [BL + 8, 640, BR - 8]) { m.rail(c, x, y + 2, x, y + 60, 4); } },
  double(c, y) { m.rail(c, BL - 4, y, BR + 4, y, 4); m.rail(c, BL - 4, y + 13, BR + 4, y + 13, 3); for (const x of [590, 690]) m.rail(c, x, y, x, y + 60, 4); },
  rope(c, y) { for (const x of [BL + 2, 640, BR - 2]) { c.rect(x - 3, y - 5, 6, 66, M.OAK[3]); c.rect(x - 3, y - 5, 2, 66, M.OAK[5]); c.rect(x - 4, y - 7, 8, 4, M.OAK[4]); } for (const [a, z] of [[BL + 2, 640], [640, BR - 2]]) for (let i = 0; i < z - a; i += 2) { const d = Math.round(9 * (1 - Math.pow(2 * i / (z - a) - 1, 2))); c.rect(a + i, y + d, 3, 4, M.ROPE[((i >> 2) & 1) + 2]); } },
  wood(c, y) { c.rect(BL - 6, y - 2, BR - BL + 12, 8, M.VARN[4]); c.rect(BL - 6, y - 2, BR - BL + 12, 2, M.VARN[6]); c.rect(BL - 6, y + 4, BR - BL + 12, 2, M.VARN[1]); for (const x of [BL + 16, 606, 674, BR - 16]) { c.rect(x - 3, y + 6, 6, 60, M.VARN[3]); c.rect(x - 3, y + 6, 2, 60, M.VARN[5]); } },
  glass(c, y, p, b) { const t = b.ly; c.poly([[BL + 14, y], [BR - 14, y], [BR, t], [BL, t]], M.GLASS[3]); c.poly([[BL + 60, y], [BL + 92, y], [BL + 62, t], [BL + 30, t]], M.GLASS[4]); c.line(BL + 14, y, BR - 14, y, 3, P.CHR[3]); c.line(BL + 14, y, BL, t, 4, P.CHR[3]); c.line(BR - 14, y, BR, t, 4, P.CHR[2]); c.rect(638, y, 4, t - y, P.CHR[3]); },
  split(c, y, p, b) { const t = b.ly; for (const [a, z] of [[BL, 604], [676, BR]]) { c.rrect(a, y, z - a, t - y + 4, 9, P.CHR[3]); c.rrect(a + 3, y + 3, z - a - 6, t - y + 2, 7, M.GLASS[3]); c.poly([[a + 24, y + 3], [a + 40, y + 3], [a + 24, t], [a + 8, t]], M.GLASS[4]); } },
  board(c, y, p, b) { const t = b.ly; c.poly([[BL - 4, y + 14], [BL + 50, y], [BR - 50, y], [BR + 4, y + 14], [BR + 4, y + 22], [BR - 50, y + 9], [BL + 50, y + 9], [BL - 4, y + 22]], p.top[4]); c.line(BL + 50, y, BR - 50, y, 2, p.top[6]); for (const x of [BL + 52, BR - 56]) { c.rect(x, y + 9, 5, t - y, p.house[4]); c.rect(x + 3, y + 9, 2, t - y, p.house[1]); } },
  wires(c, y) { for (const x of [BL + 4, BR - 8]) { c.rect(x, y - 8, 5, 70, P.STEEL[3]); c.rect(x, y - 8, 2, 70, P.STEEL[4]); } for (const d of [0, 11, 22]) { c.rect(BL, y + d, BR - BL, 2, P.CHR[3]); } for (const [x, d] of [[602, 0], [668, 11]]) { c.rrect(x, y + d - 2, 16, 6, 2, P.CHR[2]); } },
  net(c, y) { m.rail(c, BL - 4, y, BR + 4, y, 5); for (let x = BL; x < BR; x += 21) { c.line(x, y + 3, x + 21, y + 28, 2, M.TEAL[3]); c.line(x + 21, y + 3, x, y + 28, 2, M.TEAL[2]); } },
};
function things(c, b, y) { const put = (q, x) => { if (!q) return; const [n, r] = [].concat(q), h = HANGS.has(n); if (h) { c.rect(x - 2, y + (b.open ? 8 : -34), 5, 5, P.BRASS[3]); I[n](c, x, y + (b.open ? 14 : -28), r); } else I[n](c, x, y, r); }; put(b.port, 543); put(b.stbd, 737); }
function bay(c, b, p) { const y = b.ly;
  if (b.open) { c.rect(BL, 0, BR - BL, 144, null); c.as('none', () => { RAIL[b.rail](c, b.ry || 22, p, b); ledge(c, b, p, y); }); return; }
  c.as('none', () => { const s = b.stuff === 'own' ? { r: p.top, b: 3 } : STUFF[b.stuff];
    if (b.bay === 'shelf') { const d = b.back ? M[b.back] : s.r; c.rect(BL - 6, 8, BR - BL + 12, y, at(d, b.back ? 2 : s.b - 2)); c.rect(BL - 6, 8, BR - BL + 12, 6, at(d, b.back ? 1 : s.b - 3)); c.rect(BL - 6, 8, 5, y, at(d, b.back ? 1 : s.b - 3)); ledge(c, b, p, y); }
    if (b.bay === 'lights') { c.rect(BL - 6, 8, BR - BL + 12, y, at(p.house, 4)); for (const [x, w] of [[BL + 2, 72], [604, 72], [BR - 74, 72]]) { c.rrect(x, 11, w, y - 14, 6, at(p.house, 2)); c.rrect(x + 3, 14, w - 6, y - 20, 4, P.SEA[3]); c.rect(x + 3, 14 + ((y - 20) >> 1), w - 6, (y - 20) >> 1, P.SEA[2]); c.rect(x + 9, 17, 14, 2, P.WATER[2]); } ledge(c, b, p, y); }
    if (b.bay === 'hood') { stuff(c, b, p, BL - 6, 8, BR - BL + 12, 136, 9); c.poly([[BL - 6, 8], [BR + 6, 8], [BR + 6, 24], [BR - 44, 34], [BL + 44, 34], [BL - 6, 24]], p.top[3]); c.poly([[BL - 6, 8], [BR + 6, 8], [BR + 6, 13], [BL - 6, 13]], p.top[5]); c.poly([[BL - 6, 21], [BL + 44, 31], [BR - 44, 31], [BR + 6, 21], [BR + 6, 25], [BR - 44, 35], [BL + 44, 35], [BL - 6, 25]], p.top[1]); ledge(c, b, p, y); }
    if (b.bay === 'rack') { stuff(c, b, p, BL - 6, 8, BR - BL + 12, 136, 9); ledge(c, b, p, y); for (const x of [BL + 2, 588, 692, BR - 4]) { c.rect(x, y - 7, 4, 8, M.VARN[3]); c.rect(x, y - 7, 2, 8, M.VARN[5]); } }
    if (b.bay === 'cloth') { c.rect(BL - 6, 8, BR - BL + 12, y, M.IRON[1]); for (let i = 0; i < 252; i += 28) { c.rect(BL - 6 + i, 8, 26, 22 + ((i / 28) & 1) * 4, p.stripe[2]); c.rect(BL - 6 + i, 8, 7, 22 + ((i / 28) & 1) * 4, p.stripe[3]); c.rect(BL + 14 + i, 8, 6, 22 + ((i / 28) & 1) * 4, p.stripe[1]); } c.rect(BL - 6, 8, BR - BL + 12, 3, P.BRASS[3]); ledge(c, b, p, y); }
    if (b.bay === 'rack') { c.rect(BL - 2, y - 8, BR - BL + 4, 3, M.VARN[4]); c.rect(BL - 2, y - 8, BR - BL + 4, 1, M.VARN[6]); } }); }
// the things on it, or her owner's; the rack's rail runs before them
function onLedge(c, b, owner) { const y = b.ly, q = owner ? b : Object.assign({}, b, b.plain); c.as('none', () => { things(c, q, y); if (b.bay === 'rack') c.rect(BL - 2, y - 8, BR - BL + 4, 3, null); }); }
// the thin line in her hull's stripe: along the top of both pods and under the ledge's lip. It runs to the window's
// post at either hand and never over it; under a cap it ends with the cap
function hullLine(c, b, x0, x1) { const y = b.y || 8, cut = b.cut || 0, r = b.round || 0, W = P.WHT, i = cut ? cut - 3 : r ? r - Math.floor(Math.sqrt(r * r - (r - 3) * (r - 3))) : 0;
  const run4 = (x, v, w) => { c.rect(x, v, w, 4, W[4]); c.rect(x, v, w, 1, W[5]); c.rect(x, v + 3, w, 1, W[2]); };
  c.as('none', () => { const post = b.open ? 0 : b.dress === 'frame' ? 10 : 6, inn = b.dress === 'cap' ? Math.max(i + 2, post) : post;
    for (const [a, z, l, e] of [[x0, BL, i + 2, inn], [BR, x1, inn, i + 2]]) { run4(a + l, y + (b.dress === 'cap' ? 10 : b.dress === 'frame' ? 9 : 3), z - a - l - e); if (b.dress === 'twin') { run4(a + 4, 124, z - a - 8); c.rect(a + 4, 131, z - a - 8, 2, W[4]); } } run4(BL - 6, b.ly + 8, BR - BL + 12); if (b.dress === 'twin') { run4(BL - 6, 124, BR - BL + 12); c.rect(BL - 6, 131, BR - BL + 12, 2, W[4]); } }); }

// ---- the covers of empty mounts, and the seats under the gauges ----------------------------------------------------------
function plateOf(b, p) { return (c, w, t) => {
  if (t === 'seat') { if (b.seat === 'well') { m.well(c, 3, 21, w - 6, 104, 10, M.BLACKG, 1); for (const x of [11, w - 12]) for (const y of [29, 117]) m.screw(c, x, y); }
    if (b.seat === 'brass') { m.plate(c, 4, 22, w - 8, 102, 3, P.BRASS, 2, { edge: 2 }); for (const x of [11, w - 12]) for (const y of [29, 117]) m.screw(c, x, y, P.BRASS.concat(P.BRASS[4])); }
    if (b.seat === 'wood') { m.plate(c, 3, 21, w - 6, 104, 4, M.JOIN, 2, { edge: 3 }); for (const x of [11, w - 12]) for (const y of [29, 117]) m.screw(c, x, y, P.BRASS.concat(P.BRASS[4])); }
    if (b.seat === 'green') { m.plate(c, 3, 21, w - 6, 104, 6, M.SAGE, 2, { edge: 3 }); for (const x of [11, w - 12]) for (const y of [29, 117]) m.screw(c, x, y); }
    if (b.seat === 'own') { m.plate(c, 3, 21, w - 6, 104, 12, p.top, 3, { edge: 3 }); }
    if (b.seat === 'steel') { m.plate(c, 3, 21, w - 6, 104, 2, M.ALLOY, 2, { edge: 2 }); for (const x of [10, w - 11]) for (const y of [28, 118]) m.bolt(c, x, y, M.ALLOY, 2); } return; }
  const cover = { green: [M.SAGE, 3, 6], own: [p.top, 3, 9], wood: [M.JOIN, 3, 2], steel: [M.ALLOY, 3, 2], white: [G, 4, 10], black: [M.BLACKG, 2, 4], canvas: [M.LEATH, 3, 6], oak: [M.OAK, 3, 2] }[b.cover];
  m.plate(c, 6, 24, w - 12, 98, cover[2], cover[0], cover[1], { edge: 3 }); if (b.cover === 'canvas') { c.rect(12, 30, w - 25, 2, at(cover[0], 1)); c.rect(12, 114, w - 25, 2, at(cover[0], 1)); for (const x of [14, w >> 1, w - 16]) for (const y of [28, 116]) c.rrect(x - 2, y - 2, 5, 5, 2, P.CHR[4]); } else { for (const x of [15, w - 16]) for (const y of [33, 113]) m.screw(c, x, y); if (b.cover === 'wood' || b.cover === 'oak') for (const y of [52, 78, 98]) c.rect(20, y, w - 44, 1, at(cover[0], 2)); } }; }

// ---- the nineteen ----------------------------------------------------------------------------------------------------------
// open: the bay is clear above the ledge (ly) and a spray rail crosses it (rail, at ry)
const own = 'own', B = {
  first_boat: { hull: 'boat.lobster_boat', paint: 'gelcoat', wheel: 'steel3', lever: 'lever_bare', stuff: 'gel', round: 14, dress: 'twin', seat: 'well', cover: 'white', bay: 'rack', ly: 60, port: 'tide', stbd: ['mug', M.NAVY], order: 'wtsr|cgfl', wall: 'cream', tells: 'white and blue, everything where it always was, a tide card and a blue mug' },
  inshore_open_a: { hull: 'inshore_open_northumberland', lineRamp: 1, owner: 'owner.campbell_hughie', paint: 'rust', wheel: 'knob3', lever: 'lever_cord1', open: 1, stuff: 'plank', ph: 1, dress: 'none', seat: 0, cover: 'oak', breakers: 1, rail: 'rope', ly: 58, ry: 20, ledge: 'OAK', port: 'patched', stbd: 'gull', plain: { port: 'twine', stbd: ['torch', M.OCHRE] }, order: 'fcs|lwgr', tells: 'bare scrubbed boards and primer, a rope for a rail, a lever served in line, patched gloves and a gull he carved' },
  inshore_open_b: { hull: 'inshore_open_fundy', paint: 'ochre', wheel: 'grip3', lever: 'lever_red1', open: 1, stuff: 'gel', cut: 16, dress: 'cap', seat: 'steel', cover: 'own', rail: 'tube', ly: 62, ry: 24, port: ['torch', M.RUSTR], stbd: 'jigger', order: 'grsl|cwf', tells: 'off-white under an ochre cap, steel plates, a fat small wheel, the lever to port' },
  inshore_open_c: { hull: 'inshore_open_newfoundland', paint: 'harbour', wheel: 'white3', lever: 'lever_white1', open: 1, stuff: 'cream', round: 20, dress: 'foot', whiteCard: 1, seat: 0, cover: 'canvas', rail: 'split', ly: 56, ry: 14, port: ['tinmug'], stbd: ['gloves', M.SAFE], order: 'rgwc|slf', tells: 'cream over a navy foot, two little windscreens, white wheel, white card' },
  inshore_a: { hull: 'inshore_hardtop_northumberland', lineRamp: 1, paint: 'pearl', wheel: 'sport6', lever: 'lever_white1', stuff: 'ply', dress: 'line', whiteCard: 1, seat: 'green', cover: 'green', bay: 'lights', ly: 52, port: ['hat', M.NAVY], stbd: 'apple', order: 'gcl|swfr', wall: 'cream', tells: 'the cabin plywood with green plates and a gold line, three small lights over the wheel, the lever to port' },
  inshore_b: { hull: 'inshore_hardtop_fundy', paint: 'oxblood', wheel: 'wood4', lever: 'lever_side', stuff: 'varnish', dress: 'cap', seat: 'well', cover: 'white', bay: 'lights', ly: 60, port: ['tinmug', M.TEAL], stbd: 'tide', order: 'rwfs|clg', wall: 'cream', tells: 'bright varnish, a wooden wheel on brass spokes, three small lights, a green mug and a tide card' },
  inshore_c: { hull: 'inshore_hardtop_newfoundland', owner: 'owner.macdonald_ross', paint: 'spruce', wheel: 'wood6', lever: 'lever_brass1', stuff: 'oak', dress: 'frame', seat: 0, cover: 'oak', bay: 'shelf', back: 'SAGE', ly: 62, ledge: 'OAK', port: 'mitts', stbd: 'kettle', plain: { port: ['torch', M.RUSTR], stbd: 'tins' }, order: 'glc|sfwr', wall: 'oak', tells: 'oak framed in spruce green, a wheel with handles, knitted mitts and a blue kettle' },
  standard_open_a: { hull: 'standard_open_northumberland', paint: 'buff', wheel: 'cord3', lever: 'lever_bare', open: 1, stuff: 'gel', cut: 22, dress: 'foot', seat: 'own', cover: 'own', rail: 'board', ly: 58, ry: 12, port: ['hat', M.OCHRE], stbd: 'knife', order: 'rtwl|scfg', tells: 'white over buff, a wheel served in white line, a dodger board over the ledge' },
  standard_open_b: { hull: 'standard_open_fundy', owner: 'owner.doiron_yvette', paint: 'capelin', wheel: 'white3', lever: 'lever_bare', open: 1, stuff: own, round: 26, dress: 'line', whiteCard: 1, seat: 0, cover: 'white', rail: 'glass', ly: 60, ry: 14, ledge: 'GEL', port: 'plant', stbd: 'seaglass', plain: { port: ['rag', M.TEAL], stbd: ['thermos', M.SAGE] }, order: 'wfsc|ltgr', tells: 'all seafoam, a clear low screen, a red geranium in a tin and a jar of beach glass' },
  standard_open_c: { hull: 'standard_open_newfoundland', paint: 'tarblack', wheel: 'iron4', lever: 'lever_red1', open: 1, stuff: 'gel', dress: 'panel', panel: 'port', breakers: 1, seat: 'steel', cover: 'steel', rail: 'wires', ly: 64, ry: 26, port: 'twine', stbd: ['torch', M.OCHRE], order: 'gswt|clrf', tells: 'off-white with one black panel to port, bolted steel, guard wires, an old galvanised wheel' },
  standard_a: { hull: 'standard_hardtop_northumberland', owner: 'owner.arsenault_leo', paint: 'harbour', wheel: 'yacht3', lever: 'lever_brass1', stuff: 'dark', dress: 'frame', seat: 'brass', cover: 'wood', bay: 'shelf', back: 'NAVY', ly: 58, ledge: 'VARN', port: 'cap', stbd: 'bell', plain: { port: 'glasses', stbd: ['book', M.TEAL] }, order: 'rsfl|ctgw', wall: 'dark', tells: 'dark joinery framed in navy, all brass, his white cap and the bell' },
  standard_b: { hull: 'standard_hardtop_fundy', paint: 'bluefin', wheel: 'sport3', lever: 'lever_bare', stuff: 'alloy', round: 10, dress: 'cap', seat: 'well', cover: 'black', bay: 'hood', ly: 70, port: ['thermos', M.NAVY], stbd: 'tins', order: 'fgtc|lswr', wall: 'cream', tells: 'brushed alloy under a blue hood, a drilled wheel' },
  standard_c: { hull: 'standard_hardtop_newfoundland', paint: 'fog', wheel: 'bare', lever: 'lever_side', stuff: 'pale', dress: 'foot', breakers: 1, seat: 'steel', cover: 'steel', bay: 'rack', ly: 56, port: 'mic', stbd: ['gloves', M.OCHRE], order: 'twcs|frlg', wall: 'grey', tells: 'grey on grey with red breakers and a black eight-spoke, the handset on its hook' },
  offshore_open_a: { hull: 'offshore_open_northumberland', paint: 'spruce', wheel: 'brown3', lever: 'lever_side', open: 1, stuff: 'teak', cut: 10, dress: 'cap', seat: 'own', cover: 'own', rail: 'wood', ly: 60, ry: 18, port: ['book', M.OCHRE], stbd: ['float', M.SAGE], order: 'Tvfws|lcgr', tells: 'narrow teak under spruce green, a varnished rail, a net float' },
  offshore_open_b: { hull: 'offshore_open_fundy', paint: 'gelcoat', wheel: 'cord3', lever: 'lever_red1', open: 1, stuff: 'pale', round: 30, dress: 'twin', whiteCard: 1, seat: 'well', cover: 'black', rail: 'double', ly: 66, ry: 20, port: ['rag', M.BLANKET], stbd: ['thermos', M.OCHRE], order: 'gwcl|fsrTv', tells: 'round grey shoulders with blue lines, a double rail, the lever to port' },
  offshore_open_c: { hull: 'offshore_open_newfoundland', paint: 'ochre', wheel: 'ship3', lever: 'lever_cord1', open: 1, stuff: 'ply', dress: 'stripe', seat: 'own', cover: 'canvas', rail: 'net', ly: 62, ry: 16, port: 'mic', stbd: 'twine', order: 'Tvsfw|cgrl', tells: 'plywood with an ochre band and ochre plates, a net along the rail, a broad dark wheel' },
  offshore_a: { hull: 'offshore_hardtop_northumberland', paint: 'oxblood', wheel: 'schooner8', lever: 'lever_brass1', stuff: 'cream', dress: 'frame', seat: 'wood', cover: 'wood', bay: 'cloth', ly: 60, ledge: 'JOIN', port: 'clock', stbd: ['float', M.TEAL], order: 'rgsl|wcfTv', wall: 'cream', tells: 'cream framed in oxblood, a short curtain, a brass clock, the big oak wheel' },
  offshore_b: { hull: 'offshore_hardtop_fundy', paint: 'tarblack', wheel: 'sport6', lever: 'lever_bare', stuff: 'gel', round: 8, dress: 'cap', seat: 'well', cover: 'black', bay: 'lights', ly: 50, port: 'glasses', stbd: ['mug', M.RUSTR], order: 'grcs|lTwfv', wall: 'cream', tells: 'off-white under a black cap, black plates, three lights over the wheel, a red mug' },
  offshore_c: { hull: 'offshore_hardtop_newfoundland', paint: 'capelin', wheel: 'steel3', lever: 'lever_white1', stuff: 'cork', dress: 'frame', seat: own, cover: 'own', bay: 'hood', ly: 70, port: ['book', M.TEAL], stbd: ['tinmug'], order: 'Tvcfl|srgw', wall: 'cream', tells: 'a cork board framed in seafoam, hood and covers to match, lever to port' },
};

const WALL = { cream: [M.CREAMH, 3], green: [M.SAGE, 4], oak: [M.OAK, 4], dark: [M.JOIN, 3], grey: [M.WORKG, 5] };
function make(id, b, i) {
  const p = paintOf(b.paint), l = listsOf(b), W = (q) => q.reduce((s, z) => s + z.w, 0), x0 = 512 - W(l.now.left) + 8, x1 = 768 + W(l.now.right) - 8, wall = b.open ? null : WALL[b.wall];
  const side = b.open ? (c, x, w) => O.hullside(c, x, w, { y: 86, rail: p.top, rb: 4, liner: p.house, b: 4, rib: 1, sole: M.DECKG, soleY: 124 })
    : (c, x, w) => { const [r, k] = wall; c.as('cheek', () => { c.rect(x, 8, w, 136, at(r, k)); c.rect(x, 8, w, 3, at(r, k - 2)); c.rect(x + 31, 11, 2, 81, at(r, k - 1)); c.rect(x + 33, 11, 2, 81, at(r, k + 1)); c.rect(x, 92, w, 5, p.top[4]); c.rect(x, 92, w, 1, p.top[6]); c.rect(x, 97, w, 47, at(r, k - 1)); }); c.rect(x, 0, w, 8, at(r, k + 1)); };
  const posts = { a: [26, 30, 4], b: [46, 46, 0], c: [34, 30, 0] }[id === 'first_boat' ? 'a' : id.slice(-1)];
  return { no: Math.round(300 + i + 1) / 100, id: 'lobster_' + id, name: 'Lobster boat, ' + b.tells, open: !!b.open, hulls: [b.hull.startsWith('boat.') ? b.hull : 'boat.lobster_' + b.hull], paint: b.paint, owner: b.owner || null, dry: 1, file: '03_lobster_' + id,
    line: (c) => hullLine(c, b, x0, x1), lineRamp: b.lineRamp || 6, // her stripe's place in her hull's paint table: 6 (hull boot cream deck grip glas blue), or her own where she is redrawn (boot stripe top ...)
    lineShows: '#' + L.paintRamps(b.owner ? b.paint : 'gelcoat').stripe[3].replace('#', ''),
    ledge: (c, owner) => onLedge(c, b, owner), ledgeLamps: b.open ? [{ x: 640, y: b.ly - 62, rx: 190, ry: 110 }] : null,
    view: { files: [RIG[0]], sym: RIG[1] }, interior: ['lobster', {}], wheel: b.wheel === 'bare' ? 'wheel_bare' : 'wheel_' + b.wheel, tells: b.tells,
    facts: { panes: '2 or 3, by hull', spokes: b.wheel === 'bare' ? 8 : +b.wheel.slice(-1), spokesFrom: 'her own', lever: b.order.split('|')[0].includes('l') ? 'left' : 'right' }, damage: 'the panel cracked by the wheel', side,
    panel(c) {
      if (b.open) { if (x0 > 40) { O.leg(c, 18, 8, 0, 126); } if (x1 < 1240) O.leg(c, 1254, 8, 0, 126); m.rail(c, 0, 40, x0, 40, 4); m.rail(c, x1, 40, 1280, 40, 4); }
      else { const v = require('../lib/mat.cjs').postsOf([[-1.05, -0.42], [-0.3, 0.3], [0.42, 1.05]], 0, 520, { min: posts[0], end: posts[1], lean: posts[2] }); m.sill(c, 0, 1280, at(WALL[b.wall], 0), WALL[b.wall][1], v, { pr: b.dress === 'frame' ? p.top : WALL[b.wall][0], pb: 4 }); }
      pod(c, b, p, x0, BL, -1); pod(c, b, p, BR, x1, 1); bay(c, b, p); },
    lamps: b.open ? [{ x: 566, y: b.ly + 13, k: 'strip', w: 26, ramp: P.CHR, rx: 230, ry: 118 }, { x: 714, y: b.ly + 13, k: 'strip', w: 26, ramp: P.CHR, rx: 230, ry: 118 }] : [{ x: 584, y: 10, k: b.seat === 'brass' ? 'hood' : 'strip', w: 34, ramp: b.seat === 'brass' ? P.BRASS : P.CHR, rx: 250, ry: 126 }, { x: 696, y: 10, k: b.seat === 'brass' ? 'hood' : 'strip', w: 34, ramp: b.seat === 'brass' ? P.BRASS : P.CHR, rx: 250, ry: 126 }],
    broken(c) { const s = b.stuff === own ? { r: p.top, b: 3 } : STUFF[b.stuff]; m.crack(c, 500, 84, 590, 100, 6, at(s.r, 0), at(s.r, 6)); m.crack(c, 700, 96, 784, 84, 3, at(s.r, 0), at(s.r, 6)); },
    plate: plateOf(b, p), cap(c, d) { if (b.open) { O.hullside(c, 0, 16, { y: 86, rail: p.top, rb: 4, liner: p.house, b: 4, sole: M.DECKG, soleY: 124 }); return; } const [r, k] = wall; c.rect(0, 8, 16, 136, at(r, k + 1)); c.rect(d < 0 ? 12 : 0, 8, 4, 136, at(r, k - 1)); c.rect(0, 0, 16, 8, at(r, k)); }, lists: l, drops: ['tach_bare', 'tach_small', 'speed_bare', 'radar_bare', 'plotter_bare'] };
}
module.exports = Object.entries(B).map(([id, b], i) => make(id, b, i));
module.exports.table = B;