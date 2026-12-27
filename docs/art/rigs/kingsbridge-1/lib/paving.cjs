'use strict';
/* paving.cjs: laid ground at Kingsbridge, found by its place in the whole region, so nothing repeats and any two windows meet to the pixel.
     street    ['street', metres from its middle, half its width, 'x' or 'y' as it runs]: old concrete under a dressing of tar, worn pale in the wheels' ways
     gravel    ['gravel', metres from its middle, half its width]: the workers' streets, the quarry's stone rolled into earth
     kerb      the raised edge between street and walk; it needs to know how far in it is: ['kerb', metres from the street's edge]
     concrete  the piers and the quay: big pours, paler than the street, with a broom's strokes in them and rust under what has stood there
     brick     walks of buff brick laid flat, worn hollow by feet
     plank     heavy deck planks, tarred once and grey now; they run north and south, or ['plank', 'x'] east and west
     cinder    the railway's ground: ash and clinker, packed hard in the ways and loose beside them
   at(kind, X, Y) in absolute map pixels -> { p: which stuff, b: band 0..4, h: height, m: the mark it belongs to (0 for a joint) } */
const K = require('./groundKit.cjs'), { hash2 } = K.PxLang, vn = K.TerrainLight6.vn, CL = K.TerrainLight6.CL, fl = Math.floor, md = (a, n) => ((a % n) + n) % n, cl = (v) => v < 0 ? 0 : v > 4 ? 4 : v;
const hx = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), R = (...a) => a.map(hx);
/* five tones to a stuff, dark to light */
const PALS = {
  streetA: [R('#55534e', '#64625c', '#716f68', '#7e7b73', '#8f8c83'), CL.ROCK], streetB: [R('#52514d', '#605f5a', '#6d6b66', '#7a7871', '#8b8880'), CL.ROCK], streetC: [R('#5a564c', '#696458', '#767165', '#837d70', '#948e80'), CL.ROCK], tar: [R('#37373a', '#434346', '#505052', '#5e5d5d', '#6d6b69'), CL.SOIL],
  kerb: [R('#74726a', '#8f8d84', '#a7a59b', '#bbb9ae', '#cdcbc0'), CL.ROCK],
  deckA: [R('#77756c', '#8c8a80', '#a09e93', '#b2b0a5', '#c3c1b6'), CL.ROCK], deckB: [R('#726f65', '#878479', '#9b988c', '#adaa9e', '#bebbaf'), CL.ROCK], rust: [R('#6b5a49', '#806c58', '#937d67', '#a58f78', '#b6a18a'), CL.ROCK],
  brickA: [R('#7d6c50', '#927f60', '#a69271', '#b8a483', '#c9b697'), CL.ROCK], brickB: [R('#75644d', '#8a775d', '#9d896d', '#ae9a7e', '#bfac90'), CL.ROCK], brickC: [R('#877252', '#9d8763', '#b19a74', '#c2ac86', '#d1bd9a'), CL.ROCK], brickJ: [R('#5f5648', '#6e6454', '#7c7261', '#8a806e', '#988e7c'), CL.SOIL],
  plankA: [R('#4d463d', '#61594e', '#756c60', '#897f72', '#9c9284'), CL.SOIL], plankB: [R('#494339', '#5c554a', '#6f675b', '#82796c', '#958b7e'), CL.SOIL], plankC: [R('#57503f', '#6c6452', '#817865', '#958c78', '#a89f8b'), CL.SOIL], plankJ: [R('#25211d', '#2e2a25', '#38332d', '#423c35', '#4d463e'), CL.SOIL],
  grav: [R('#645d50', '#746c5e', '#7f7667', '#8a8171', '#a59c8c'), CL.SOIL], gravP: [R('#6e6656', '#837a68', '#8f8675', '#9a917f', '#aea594'), CL.SOIL], pebb: [R('#5b5850', '#6f6b62', '#858076', '#9a958a', '#aeaa9f'), CL.ROCK], mudd: [R('#463e33', '#554b3f', '#655a4c', '#75695a', '#867a69'), CL.SOIL],
  ash: [R('#37342f', '#46423c', '#555048', '#645e55', '#746d63'), CL.SOIL], clink: [R('#403a35', '#524b45', '#655d56', '#7a716a', '#8f867e'), CL.ROCK], coke: [R('#2a2828', '#353333', '#413e3d', '#4f4b49', '#5d5855'), CL.ROCK] };
const NAMES = Object.keys(PALS), I = Object.fromEntries(NAMES.map((n, i) => [n, i]));
const id = (row, k, s) => (((fl(hash2(row, k, s) * 65535) + 1) * 65536 + (md(row, 256) << 8 | md(k, 256))) >>> 0) || 1;
/* one crack through a slab: which column it is in at this row */
const crack = (u, v, W, H, a, b, s) => { const c = W * (.25 + .5 * hash2(a, b, s)) + (v - H / 2) * (hash2(a, b, s + 1) - .5) * .7 + (vn(v / 6, a * 7 + b, s + 2) - .5) * 9; return Math.abs(u - c) < .6; };
function slab(X, Y, o) {
  const { W, H, joint, pals, s } = o, j = fl(Y / H), X2 = X + (o.bond ? md(j, 2) * W / 2 : 0), k = fl(X2 / W), u = X2 - k * W, v = Y - j * H, h = hash2(k, j, s), h2 = hash2(k, j, s + 1), wob = (vn((o.bond ? Y : X + Y) / 14, k * 3 + j, s + 2) - .5) * 1.4;
  if (u + wob < joint || v + wob * .8 < joint * .8) { const g = vn(X / 24, Y / 20, s + 3); return { p: I.tar, b: g > .66 ? 3 : g < .3 ? 1 : 2, h: .1, m: 0 }; }
  const p = I[pals[h < .5 ? 0 : h < .8 ? 1 : 2] || pals[0]], m = id(j, k, s + 4); let b = h2 < .16 ? 1.6 : h2 > .86 ? 2.7 : 2.2;
  /* broad worn shapes, long stains, a chipped corner, a crack in one of five */
  const wear = .62 * vn(X / 61 + .7 * vn(X / 23, Y / 19, s + 5), Y / 37, s + 6) + .38 * vn(X / 17, Y / 11, s + 7); b += (wear - .5) * (o.wear || 1.35); const e = Math.min(u - joint, W - u, v - joint, H - v); if (e < 2) b -= .45;
  if (h > .82 && crack(u, v, W, H, k, j, s + 8)) return { p, b: 0, h: .35, m }; if (o.stain) { const q = vn(X / 13 + 9, Y / 34, s + 11), r = vn(X / 90, Y / 70, s + 12); if (q > .84 && r > .72) return { p: I.rust, b: cl(fl(b)), h: .8, m }; }
  if (o.broom && hash2(fl(Y / 2) + 31 * k, fl(X / 26 + hash2(fl(Y / 2), k, s + 13) * 9), s + 14) > .92) b += .7;
  return { p, b: cl(fl(b)), h: .8, m }; }
function brick(X, Y) { const H = 5, W = 11, j = fl(Y / H), X2 = X + md(j, 2) * 5 + (hash2(j, 1, 711) > .8 ? 1 : 0), k = fl(X2 / W), u = X2 - k * W, v = Y - j * H, h = hash2(k, j, 712), g = .6 * vn(X / 58, Y / 40, 713) + .4 * vn(X / 19, Y / 14, 714);
  if (u < 1 || v < 1) return { p: I.brickJ, b: g > .62 ? 2 : g < .36 ? 0 : 1, h: 0, m: 0 }; let b = 2 + (g > .64 ? 1 : g < .34 ? -1 : 0) + (h > .93 ? 1 : h < .07 ? -1 : 0); return { p: h < .52 ? I.brickA : h < .8 ? I.brickB : I.brickC, b: cl(b), h: .55, m: id(j, k, 715) }; }
function plank(X, Y, way) { if (way === 'x') { const t = X; X = Y; Y = t; } const W = 9, k = fl(X / W), u = X - k * W, L = 118 + fl(hash2(k, 1, 731) * 40), Y2 = Y + fl(hash2(k, 2, 732) * L), j = fl(Y2 / L), v = Y2 - j * L, h = hash2(k, j, 733), g = vn(X / 41, Y / 52, 734);
  if (u < 1) return { p: I.plankJ, b: g > .6 ? 2 : 1, h: -.6, m: 0 }; if (v < 1) return { p: I.plankJ, b: 2, h: -.3, m: 0 };
  let b = 2 + (h < .14 ? -1 : h > .88 ? 1 : 0) + (g > .68 ? 1 : g < .27 ? -1 : 0); if (hash2(k, fl(v / 17), 735) > .82 && u > 2 && u < 6 && (u === 3 + (fl(v / 17) & 1))) b--; if (u === W - 1) b--; return { p: h < .5 ? I.plankA : h < .82 ? I.plankB : I.plankC, b: cl(b), h: .6, m: id(j, k, 736) }; }
/* ash: broad beds of it, long and low, and lumps of clinker lying in loose drifts, each lump three to six pixels with a lit top */
function cinder(X, Y) { const g = .55 * vn(X / 96 + .8 * vn(X / 37, Y / 23, 751), Y / 34, 752) + .3 * vn(X / 29, Y / 13, 753) + .15 * vn(X / 9, Y / 5, 754), loose = vn(X / 70, Y / 38, 755);
  for (let e = 0; e < 2; e++) { const cw = 11 - e * 4, ch = 8 - e * 3, r = fl((Y + e * 5) / ch), c = fl((X + e * 7 + (r & 1) * 5) / cw), q = hash2(c, r, 756 + e); if (q > .15 + .62 * Math.max(0, loose - .36)) continue; const w = 3 + fl(hash2(c, r, 758 + e) * (4 - e * 2)), h = 2 + fl(hash2(c, r, 760 + e) * 2), u = X + e * 7 + (r & 1) * 5 - c * cw - fl(hash2(c, r, 762 + e) * (cw - w)), v = Y + e * 5 - r * ch - fl(hash2(c, r, 764 + e) * (ch - h)); if (u < 0 || v < 0 || u >= w || v >= h || (h > 2 && v === 0 && (u === 0 || u === w - 1))) continue; const dark = hash2(c, r, 766 + e) < .42; return { p: dark ? I.coke : I.clink, b: v === 0 ? 3 : v === h - 1 ? 1 : 2, h: 1.1, m: id(r, c, 768 + e) }; }
  return { p: I.ash, b: g > .69 ? 3 : g < .34 ? 1 : 2, h: .15, m: 0 }; }
const DECK = { W: 236, H: 176, joint: 2.8, pals: ['deckA', 'deckB'], s: 671, stain: 1, broom: 1, bond: 1, wear: .95 };
/* a street: concrete long since dressed with tar and ash, so no slabs are left to count. Two ways each side worn pale by wheels with a darker strip of drip between them, one seam down the middle,
   a seam across every nine metres, a square patch here and there. off: metres from the middle; half: half its width; way: 'x' runs east and west */
function street(X, Y, off, half, way) { const u = way === 'y' ? Y : X, lane = half > 6 ? 2.35 : half * .5, e = (vn(X / 27, Y / 27, 641) - .5) * .5 + (vn(X / 6, Y / 6, 642) - .5) * .16, d = off + e, L = 292, k = fl(u / L), v = u - k * L + (vn(X / 11, Y / 11, 643) - .5) * 1.6;
  const m = id(k, 1, 644); if (off < .045 || v < 2) return { p: I.tar, b: vn(X / 24, Y / 20, 645) > .6 ? 3 : 2, h: .2, m: 0 };
  /* a patch: where they dug for a pipe and filled it again */ { const w = way === 'y' ? X : Y, gw = 344, gh = 150, a = fl(u / gw), b = fl(w / gh), r = hash2(a, b, 646); if (r < .13 && off < half - .5) { const pu = u - a * gw - 40 - hash2(a, b, 647) * 120, pv = w - b * gh - 20 - hash2(a, b, 648) * 30, pw = 64 + hash2(a, b, 649) * 88, ph = 34 + hash2(a, b, 650) * 40; if (pu > 0 && pv > 0 && pu < pw && pv < ph) { const ed = Math.min(pu, pv, pw - pu, ph - pv); return { p: I.tar, b: ed < 2 ? 1 : vn(X / 21, Y / 13, 651) > .62 ? 4 : 3, h: .7, m: id(a, b, 652) }; } } }
  const g = .6 * vn(X / 92, Y / 40, 653) + .4 * vn(X / 21, Y / 13, 654); let b = 2; const t = Math.abs(Math.abs(d - lane) - .78); if (d < lane * 2.1 && t < .27) b = 3; else if (Math.abs(d - lane) < .2 && g > .5) b = 1; else if (half > 6 && d > half - 2.1 && g > .66) b = 1; else if (d > half - .34) b = 1; else if (g > .74) b = 3; else if (g < .24) b = 1;
  { const a = fl(X / 210), c = fl(Y / 96), h = hash2(a, c, 655); if (h < .3) { const x = X - a * 210, y = Y - c * 96, L2 = 30 + h * 180; if (y > 8 && y < 8 + L2 && Math.abs(x - 60 - h * 300 - (vn(y / 9, a + c * 7, 656) - .5) * 13 - (y - 40) * (h - .15) * 3) < .6) b = 0; } } return { p: I.streetA, b, h: .75, m }; }
/* a street of rolled gravel: packed pale where wheels go, but wheels wander, so the ways swell, thin out and stop; darker damp earth between them and in the holes, loose stones thrown to the sides. off is measured from the middle, half is half its width */
function gravel(X, Y, off, half) { const n = vn(X / 118, Y / 96, 801), n2 = vn(X / 37, Y / 29, 802), n3 = vn(X / 11, Y / 8, 803), wide = half > 2.4, d = off + (n - .5) * 1.5 + (n2 - .5) * .5, edge = half - off;
  const lane = wide ? 1.35 : 0, t = Math.abs(Math.abs(Math.abs(d) - lane) - .8), rut = t < .16 + n2 * .26 + (n3 - .5) * .1 && vn(X / 74, Y / 61, 804) > .3;
  { /* a hole that holds the last rain */ const cw = 430, ch = 300, a = fl(X / cw), b = fl(Y / ch), r = hash2(a, b, 805); if (r < .34 && edge > .7) { const x = X - a * cw - 60 - hash2(a, b, 806) * 300, y = Y - b * ch - 50 - hash2(a, b, 807) * 190, e = (x / (15 + r * 46)) ** 2 + (y / (7 + r * 19)) ** 2 + (n3 - .5) * .7; if (e < 1) return { p: I.mudd, b: e < .5 ? 1 : 2, h: .1, m: 0 }; if (e < 1.5) return { p: I.gravP, b: 3, h: .5, m: 0 }; } }
  /* loose stones: in drifts beside the ways and along the edges, hardly any where wheels go */ const loose = rut ? .03 : edge < .7 ? .36 : .11 + .3 * Math.max(0, vn(X / 58, Y / 41, 808) - .5) * 2;
  for (let e = 0; e < 2; e++) { const cw = 9 - e * 3, ch = 7 - e * 2, r = fl((Y + e * 4) / ch), c = fl((X + e * 5 + (r & 1) * 4) / cw); if (hash2(c, r, 809 + e) > loose) continue; const w = 2 + fl(hash2(c, r, 811 + e) * (3 - e)), h = 2, u = X + e * 5 + (r & 1) * 4 - c * cw - fl(hash2(c, r, 813 + e) * (cw - w)), v = Y + e * 4 - r * ch - fl(hash2(c, r, 815 + e) * (ch - h)); if (u < 0 || v < 0 || u >= w || v >= h) continue; return { p: I.pebb, b: v === 0 ? 3 : 1, h: 1, m: id(r, c, 817 + e) }; }
  const g = .55 * vn(X / 64, Y / 33, 819) + .3 * n2 + .15 * n3; if (rut) return { p: I.gravP, b: g > .6 ? 3 : g < .36 ? 1 : 2, h: .3, m: 0 }; return { p: edge < .5 && g < .5 ? I.mudd : I.grav, b: g > .6 ? 3 : g < .34 ? 1 : 2, h: .5, m: 0 }; }
function at(kind, X, Y) { const [k, d, d2, way] = Array.isArray(kind) ? kind : [kind]; if (k === 'gravel') return gravel(X, Y, d, d2); if (k === 'street') return street(X, Y, d, d2, way); if (k === 'concrete') return slab(X, Y, DECK); if (k === 'brick') return brick(X, Y); if (k === 'plank') return plank(X, Y, d); if (k === 'cinder') return cinder(X, Y);
  /* the kerb: a dark foot by the street, a bright worn nose, a flat top, cut every metre and a half */
  const L = 46, e = d == null ? .16 : d, cut = md(X, L) < 1 && md(Y, 7) < 6 && false, g = vn(X / 31, Y / 31, 781); return e < .07 ? { p: I.tar, b: 1, h: 0, m: 0 } : { p: I.kerb, b: cut ? 1 : e < .15 ? 4 : e > .27 ? 1 : g > .7 ? 3 : g < .25 ? 2 : 3, h: 1.6, m: id(fl(X / L), fl(Y / L), 782) }; }
module.exports = { PALS, NAMES, at };
