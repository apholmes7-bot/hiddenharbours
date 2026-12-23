'use strict';
/* Creek Service, the canopy and its three pump islands. The islands, pumps and posts stand where today's sheet has them. */
const K = require('../lib/core.cjs'), F = require('../lib/finish.cjs'), T = require('../lib/trim.cjs'), { c } = K;
module.exports = { name: 'NmcOutskirts_creekCanopy', today: 'SetPiece_canopy', era: 'contemporary', front: 2.06, roofs: [[4, 4, 804, 158]], draw() { const L = new K.Layers(808, 586), d = L.day;
  // ---- islands first: the canopy's edge falls over their far ends
  for (const [k, X] of [148, 404, 660].entries()) { d.rect(X - 19, 186, 38, 103, c('conc', 4)); d.rect(X - 19, 186, 2, 103, c('conc', 6)); d.rect(X + 17, 186, 2, 103, c('conc', 2)); L.shadow([[X - 17, 190], [X + 17, 190], [X + 17, 204], [X - 17, 204]], -2);
    d.rect(X - 19, 282, 38, 6, c('yell', 3)); d.rect(X - 19, 288, 38, 6, c('yell', 1)); for (let x = X - 13; x < X + 16; x += 12) { d.rect(x, 282, 5, 12, c('ink', 3)); } L.snow.rect(X - 18, 236, 36, 48, c('snow', 4)); L.snow.rect(X - 18, 284, 36, 2, c('snow', 2)); L.snow.shade(K.lobe(X, 262, 11, 8, K.rng('is' + k)), 1);
    // the pump: cap, header, screen, three grades, a nozzle and its hose each side
    L.shadow([[X + 11, 214], [X + 21, 222], [X + 21, 266], [X + 11, 263]], -2); d.rect(X - 11, 196, 22, 14, c('red', 4)); d.rect(X - 11, 196, 22, 1, c('red', 5)); d.rect(X - 11, 210, 22, 11, c('red', 2)); d.rect(X - 7, 213, 14, 5, c('cream', 5)); L.sign.rect(X - 7, 213, 14, 5, c('sign', 2));
    d.rect(X - 11, 221, 22, 42, c('white', 4)); d.rect(X + 9, 221, 2, 42, c('white', 2)); d.rect(X - 11, 221, 22, 2, c('white', 1)); d.rect(X - 8, 225, 16, 9, c('ink', 1)); d.rect(X - 6, 227, 8, 2, c('green', 5)); d.rect(X - 6, 230, 5, 2, c('green', 5)); L.night.rect(X - 8, 225, 16, 9, c('tube', 1)); L.night.rect(X - 6, 227, 8, 2, c('tube', 5)); L.night.rect(X - 6, 230, 5, 2, c('tube', 5));
    for (const [i, q] of [['yell', 4], ['blue', 4], ['red', 4]].entries()) { d.rect(X - 8, 237 + i * 4, 5, 3, c(...q)); d.rect(X - 1, 237 + i * 4, 8, 3, c('white', 2)); } d.rect(X - 11, 250, 22, 1, c('white', 1)); d.rect(X - 11, 260, 22, 3, c('char', 3)); d.shadeRect(X - 9, 253, 12, 7, -1);
    for (const s of [-1, 1]) { const x = X + s * 13 - 1; d.rect(x - 1, 224, 4, 12, c('ink', 2)); d.rect(x, 226, 2, 4, c('red', 4)); d.line(x, 236, x + s * 3, 247, c('ink', 1), 2); d.line(x + s * 3, 247, x - s * 1, 256, c('ink', 1), 2); d.line(x - s, 256, X + s * 9, 250, c('ink', 1), 2); }
    // what the islands keep: a squeegee pail, a towel box, a small bin
    if (k === 0) { d.rect(X - 7, 266, 9, 10, c('blue', 3)); d.rect(X - 7, 266, 9, 2, c('blue', 5)); d.rect(X - 4, 256, 2, 11, c('wood', 4)); d.rect(X - 7, 255, 8, 2, c('ink', 3)); }
    if (k === 1) { d.rect(X - 6, 264, 12, 15, c('green', 3)); d.rect(X - 6, 264, 12, 3, c('green', 5)); d.rect(X - 3, 265, 6, 1, c('ink', 1)); d.rect(X + 4, 267, 2, 12, c('green', 2)); L.snow.rect(X - 6, 262, 12, 3, c('snow', 5)); }
    if (k === 2) { d.rect(X - 7, 268, 11, 8, c('oran', 2)); d.rect(X - 7, 268, 11, 2, c('oran', 4)); d.rect(X + 6, 270, 5, 7, c('red', 4)); d.rect(X + 6, 268, 3, 2, c('ink', 3)); }
    for (const s of [-1, 1]) T.bollard(L, X + s * 11 - 3, 298, 28, 7); }
  // ---- the deck: pale sheet draining to three outlets over the posts
  const R = { x0: 0, y0: 2, x1: 808, y1: 163 }; d.rect(0, 0, 808, 167, c('white', 4)); F.membrane(L, { x0: 4, y0: 3, x1: 804, y1: 161 }, { key: 'canopy', ramp: 'galv', step: 5, per: 15000, gravel: 'galv', gstep: 4 }); F.snowOn(L, { x0: 3, y0: 2, x1: 805, y1: 163 }, { key: 'canopy', flat: true, edge: 9 });
  for (const X of [148, 404, 660]) L.flush(() => { d.shade(K.lobe(X + 6, 96, 38, 18, K.rng('dr' + X)), -1); d.ell(X, 96, 8, 5, c('galv', 1)); d.ell(X, 96, 5, 3, c('ink', 3)); });
  F.patch(L, 232, 38, 74, 34, { ramp: 'galv', step: 6 }); F.patch(L, 566, 104, 48, 26, { ramp: 'galv', step: 3 }); F.curb(L, 498, 62, 26, 9, 14, 'galv', 5); d.rect(420, 57, 78, 2, c('galv', 1)); d.rect(420, 59, 78, 1, c('galv', 3)); d.rect(420, 57, 2, 12, c('galv', 1));
  d.rect(0, 0, 808, 2, c('white', 5)); d.rect(0, 161, 808, 5, c('white', 5)); d.rect(0, 165, 808, 1, c('white', 3)); L.snow.rect(1, 160, 806, 4, c('snow', 5)); L.snow.rect(1, 164, 806, 1, c('snow', 3));
  // ---- the edge: a lit cream face with a red line, the name in the middle
  d.rect(0, 166, 808, 25, c('cream', 4)); d.rect(0, 166, 808, 1, c('white', 1)); d.rect(0, 180, 808, 5, c('red', 3)); d.rect(0, 189, 808, 2, c('cream', 1)); d.rect(0, 166, 2, 25, c('white', 2)); d.rect(806, 166, 2, 25, c('white', 2)); for (let x = 101; x < 800; x += 101) d.rect(x, 167, 1, 22, c('cream', 2));
  for (let y = 168; y < 189; y++) for (let x = 3; x < 805; x++) { const v = d.get(x, y); L.sign.set(x, y, v === c('red', 3) || v === c('red', 2) ? c('red', 4) : x % 101 === 0 ? c('warm', 4) : c('warm', 6)); }
  { const s = 'CREEK SERVICE', w = K.textWidth(s, 10, 3), x = 404 - Math.round(w / 2); d.rect(x - 10, 164, w + 20, 29, c('red', 2)); d.rect(x - 10, 164, w + 20, 1, c('red', 4)); d.rect(x - 10, 192, w + 20, 1, c('red', 0)); K.text(d, x, 172, s, c('white', 6), 10, 13, 3); L.sign.rect(x - 9, 165, w + 18, 27, c('red', 1)); K.text(L.sign, x, 172, s, c('sign', 2), 10, 13, 3); L.hold(x, 172, w, 13); }
  F.eaveSnow(L, 2, 191, 800, { ice: 9 }); T.garland(L, 6, 184, 288, 5, { sag: 8 }); T.garland(L, 512, 184, 288, 5, { sag: 8 });
  L.lamps = [148, 404, 660].map((x, i) => ({ id: 'lamp.nmc_canopy_' + 'wce'[i], px: [x, 192], type: 'led', heightM: 4.4 })); L.strings = [{ id: 'lights.nmc_canopy_edge', fromPx: [2, 192], toPx: [806, 192], bulbs: 50 }]; return L; } };
