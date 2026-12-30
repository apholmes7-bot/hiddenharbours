'use strict';
/* paving.cjs: the stone underfoot at Port St. Aubin, found by its place in the whole region, so nothing repeats and any two windows meet to the pixel.
     setts   dark river cobble squared by hand: round-shouldered heads of every width in courses that wander, never in the even bond of bricks
     flags   the quay's slabs of pale grey stone, half a metre to a metre and a half, worn hollow where hand trucks run
     stair   treads of the same stone seen from above is a piece (pieces/), not ground
   at(kind, X, Y) in absolute map pixels -> { p: which stone, b: band 0..4, h: height, m: the mark it belongs to (0 for a joint) } */
const K = require('./groundKit.cjs'), { hash2 } = K.PxLang, vn = K.TerrainLight6.vn, CL = K.TerrainLight6.CL;
const hx = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), R = (...a) => a.map(hx);
/* five tones to a stone, dark to light. Cool greys, one a little green, one a little warm; never red */
const PALS = {
  settA: [R('#4a5055', '#5d6469', '#70787d', '#848c90', '#9aa1a4'), CL.ROCK], settB: [R('#484e55', '#5a6168', '#6c747c', '#80878f', '#959ba2'), CL.ROCK], settC: [R('#50544f', '#636862', '#777c75', '#8b9089', '#a0a49d'), CL.ROCK], settD: [R('#555350', '#696763', '#7d7b76', '#918f89', '#a5a39d'), CL.ROCK], settJ: [R('#42474a', '#4f5455', '#5b605f', '#676c69', '#737874'), CL.SOIL],
  flagA: [R('#6a6e6f', '#7f8384', '#929696', '#a3a7a6', '#b5b8b5'), CL.ROCK], flagB: [R('#676c70', '#7b8084', '#8d9296', '#9fa4a7', '#b2b6b7'), CL.ROCK], flagC: [R('#6c6d6a', '#818280', '#959692', '#a6a7a2', '#b8b9b3'), CL.ROCK], flagJ: [R('#4a4e4f', '#565a5a', '#626665', '#707472', '#7e827f'), CL.SOIL],
  moss: [R('#39452f', '#48573a', '#596a45', '#6c7d53', '#819163'), CL.VEG] };
const NAMES = Object.keys(PALS), I = Object.fromEntries(NAMES.map((n, i) => [n, i]));
const rowsOf = (hs) => { const t = hs.reduce((a, b) => a + b, 0), top = [], idx = []; let y = 0; hs.forEach((h, i) => { for (let k = 0; k < h; k++) { idx.push(i); top.push(y); } y += h; }); return { hs, t, top, idx, n: hs.length }; };
const SET = rowsOf([12, 10, 13, 11, 14, 10, 12, 11, 13, 12]), FLAG = rowsOf([25, 21, 30, 23, 27, 20, 32, 24]);
const fl = Math.floor, md = (a, n) => ((a % n) + n) % n;
/* the stone of a course that a column falls in: its own west edge and width */
function cellOf(X, row, cw, jit, seed) { const X2 = X + fl(hash2(row, 5, seed) * cw * 5), edge = (k) => k * cw + fl((hash2(k, row, seed + 1) - .5) * jit); let k = fl(X2 / cw); if (X2 < edge(k)) k--; else if (X2 >= edge(k + 1)) k++; const a = edge(k); return [k, X2 - a, edge(k + 1) - a]; }
const id = (row, k, s) => (((fl(hash2(row, k, s) * 65535) + 1) * 65536 + (md(row, 256) << 8 | md(k, 256))) >>> 0) || 1;
function setts(X, Y) {
  /* the courses rise and fall by a hand's breadth over a few metres, and lean a little: laid by eye */
  const Yw = Y + Math.round((vn(X / 120, Y / 260, 611) - .5) * 13 + (vn(X / 23, Y / 110, 612) - .5) * 5), base = fl(Yw / SET.t), r = md(Yw, SET.t), i = SET.idx[r], v = r - SET.top[r], H = SET.hs[i], row = base * SET.n + i;
  const [k, u, W] = cellOf(X, row, 14, 10, 613), hb = hash2(k, row, 617), wear = vn(X / 88, Y / 61, 618);
  const e = Math.min(u, W - 1 - u), f = Math.min(v, H - 1 - v), corner = (e === 1 && f <= 1) || (e <= 2 && f === 1) || (e === 1 && f === 2 && hash2(k, row, 619) > .3);
  if (e < 1 || f < 1 || corner) { const g = vn(X / 26, Y / 20, 620); return g > .80 - .07 * (1 - wear) && hash2(X >> 1, Y >> 1, 621) > .22 ? { p: I.moss, b: 1 + (hash2(X >> 1, Y >> 1, 622) > .6 ? 1 : 0), h: .15, m: 0 } : { p: I.settJ, b: g < .35 ? 1 : 2, h: 0, m: 0 }; }
  const tone = hb < .4 ? I.settA : hb < .66 ? I.settB : hb < .86 ? I.settC : I.settD, dark = hash2(k, row, 623); let b = dark < .07 ? 1 : dark > .9 ? 3 : 2; if (v <= 1 + (u < W * .5 ? 1 : 0) && f >= 1 && b < 4) b++; if (v >= H - 3) b = Math.max(0, b - 1);
  return { p: tone, b, h: .9 + .5 * Math.min(1, e / 3) * Math.min(1, f / 3), m: id(row, k, 624) }; }
function flags(X, Y) {
  const Yw = Y + Math.round((vn(X / 210, 1, 631) - .5) * 3), base = fl(Yw / FLAG.t), r = md(Yw, FLAG.t), i = FLAG.idx[r], v = r - FLAG.top[r], H = FLAG.hs[i], row = base * FLAG.n + i, big = hash2(row, 2, 632) > .45;
  const [k, u, W] = cellOf(X, row, big ? 48 : 37, big ? 28 : 18, 633), hb = hash2(k, row, 637), e = Math.min(u, W - 1 - u), f = Math.min(v, H - 1 - v), chip = hash2(k, row, 638);
  const gone = chip < .09 && (u < 5 ? 5 - u : 0) + (v < 5 ? 5 - v : 0) > 5 || chip > .92 && (W - u < 6 ? 6 - (W - u) : 0) + (H - v < 4 ? 4 - (H - v) : 0) > 4;
  if (u < 1 || v < 1 || gone || (e === 1 && f === 1)) { const g = vn(X / 34, Y / 23, 640); return g > .8 && hash2(X >> 1, Y >> 1, 641) > .3 ? { p: I.moss, b: 1, h: .1, m: 0 } : { p: I.flagJ, b: g < .4 ? 1 : 2, h: 0, m: 0 }; }
  const p = hb < .46 ? I.flagA : hb < .74 ? I.flagB : I.flagC, t = hash2(k, row, 642); let b = t < .07 ? 1 : t > .88 ? 3 : 2; const m = id(row, k, 643);
  /* one crack in a dozen; a few long flat stains, the bed of the stone showing; a worn edge */
  if (chip > .42 && chip < .5 && W > 26) { const c = fl(W * (.35 + .3 * hash2(k, row, 644))) + Math.round((vn(v / 5, row, 645) - .5) * 5); if (u === c) return { p: I.flagJ, b: 2, h: .3, m: 0 }; }
  const st = .6 * vn(X / 31 + k, Y / 3.4, 646) + .4 * vn(X / 11, Y / 2.6, 647); if (st > .74) b--; else if (st < .2) b++; if (v === 1) b++;
  return { p, b: Math.max(0, Math.min(4, b)), h: .8, m }; }
module.exports = { PALS, NAMES, at: (kind, X, Y) => kind === 'setts' ? setts(X, Y) : flags(X, Y) };
