'use strict';
/* paving.cjs: laid ground at Kingsbridge, found by its place in the whole region, so nothing repeats and any two windows meet to the pixel.
     street    concrete poured in slabs, tar run into the joints: darker where wheels go, a crack here, a newer slab there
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
  streetA: [R('#6f6b62', '#838076', '#969287', '#a7a397', '#b8b4a7'), CL.ROCK], streetB: [R('#6a6860', '#7e7c74', '#908e85', '#a19f95', '#b2b0a5'), CL.ROCK], streetC: [R('#75705f', '#8a8573', '#9d9785', '#aea896', '#bfb9a7'), CL.ROCK], tar: [R('#37373a', '#434346', '#505052', '#5e5d5d', '#6d6b69'), CL.SOIL],
  kerb: [R('#74726a', '#8f8d84', '#a7a59b', '#bbb9ae', '#cdcbc0'), CL.ROCK],
  deckA: [R('#77756c', '#8c8a80', '#a09e93', '#b2b0a5', '#c3c1b6'), CL.ROCK], deckB: [R('#726f65', '#878479', '#9b988c', '#adaa9e', '#bebbaf'), CL.ROCK], rust: [R('#6b5a49', '#806c58', '#937d67', '#a58f78', '#b6a18a'), CL.ROCK],
  brickA: [R('#7d6c50', '#927f60', '#a69271', '#b8a483', '#c9b697'), CL.ROCK], brickB: [R('#75644d', '#8a775d', '#9d896d', '#ae9a7e', '#bfac90'), CL.ROCK], brickC: [R('#877252', '#9d8763', '#b19a74', '#c2ac86', '#d1bd9a'), CL.ROCK], brickJ: [R('#5f5648', '#6e6454', '#7c7261', '#8a806e', '#988e7c'), CL.SOIL],
  plankA: [R('#4d463d', '#61594e', '#756c60', '#897f72', '#9c9284'), CL.SOIL], plankB: [R('#494339', '#5c554a', '#6f675b', '#82796c', '#958b7e'), CL.SOIL], plankC: [R('#57503f', '#6c6452', '#817865', '#958c78', '#a89f8b'), CL.SOIL], plankJ: [R('#25211d', '#2e2a25', '#38332d', '#423c35', '#4d463e'), CL.SOIL],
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
  if (h > .82 && crack(u, v, W, H, k, j, s + 8)) return { p, b: 0, h: .35, m }; if (o.stain) { const q = vn(X / 13 + 9, Y / 34, s + 11), r = vn(X / 90, Y / 70, s + 12); if (q > .8 && r > .68) return { p: I.rust, b: cl(fl(b)), h: .8, m }; }
  if (o.broom && hash2(fl(Y / 2) + 31 * k, fl(X / 26 + hash2(fl(Y / 2), k, s + 13) * 9), s + 14) > .86) b += .7;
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
const STREET = { W: 148, H: 122, joint: 2.6, pals: ['streetA', 'streetB', 'streetC'], s: 641 }, DECK = { W: 236, H: 176, joint: 2.8, pals: ['deckA', 'deckB'], s: 671, stain: 1, broom: 1, bond: 1 };
function at(kind, X, Y) { const [k, d] = Array.isArray(kind) ? kind : [kind]; if (k === 'street') return slab(X, Y, STREET); if (k === 'concrete') return slab(X, Y, DECK); if (k === 'brick') return brick(X, Y); if (k === 'plank') return plank(X, Y, d); if (k === 'cinder') return cinder(X, Y);
  /* the kerb: a dark foot by the street, a bright worn nose, a flat top, cut every metre and a half */
  const L = 46, e = d == null ? .16 : d, cut = md(X, L) < 1 && md(Y, 7) < 6 && false, g = vn(X / 31, Y / 31, 781); return e < .07 ? { p: I.tar, b: 1, h: 0, m: 0 } : { p: I.kerb, b: cut ? 1 : e < .15 ? 4 : e > .27 ? 1 : g > .7 ? 3 : g < .25 ? 2 : 3, h: 1.6, m: id(fl(X / L), fl(Y / L), 782) }; }
module.exports = { PALS, NAMES, at };
