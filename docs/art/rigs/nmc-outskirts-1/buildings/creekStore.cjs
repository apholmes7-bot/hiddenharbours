'use strict';
/* Creek Service, the store. Cell, pivot, walls, windows, door, posts and bollards stand where today's sheet has them (facing 4). */
const K = require('../lib/core.cjs'), F = require('../lib/finish.cjs'), G = require('../lib/glass.cjs'), T = require('../lib/trim.cjs'), { c } = K, S = G.S;
module.exports = { name: 'NmcOutskirts_creekStore', today: 'SetPiece_store', era: 'contemporary', front: 3.9, doors: [[251, 362, 81, 28]], roofs: [[8, 46, 574, 256]], draw() { const L = new K.Layers(688, 555), d = L.day, lamps = [];
  // ---- the roof: a flat deck inside a parapet, gravel drifted to the low south side
  d.rect(0, 28, 582, 252, c('white', 3)); const deck = { x0: 8, y0: 46, x1: 574, y1: 272 };
  F.membrane(L, deck, { key: 'store', ramp: 'tar', step: 3, per: 26000 }); F.snowOn(L, deck, { key: 'store', flat: true, edge: 9 });
  d.rect(0, 28, 582, 4, c('white', 5)); d.rect(0, 32, 582, 2, c('white', 3)); d.rect(8, 34, 566, 12, c('conc', 2)); d.rect(8, 44, 566, 2, c('conc', 1)); for (let x = 70; x < 570; x += 96) d.rect(x, 34, 1, 10, c('conc', 1));
  d.rect(0, 28, 7, 252, c('white', 4)); d.rect(7, 34, 1, 238, c('white', 2)); d.rect(574, 28, 8, 252, c('white', 4)); d.rect(574, 34, 1, 238, c('white', 2)); L.shadow([[8, 46], [18, 46], [18, 272], [8, 272]], -1); d.rect(0, 272, 582, 6, c('white', 5)); d.rect(0, 278, 582, 2, c('white', 2));
  L.snow.rect(2, 29, 578, 4, c('snow', 4)); L.snow.rect(1, 34, 5, 236, c('snow', 4)); L.snow.rect(576, 34, 5, 236, c('snow', 4)); L.snow.rect(3, 272, 576, 4, c('snow', 5));
  // the way the refrigeration man walks: pads from the hatch to the units
  for (const [x, y] of [[258, 128], [232, 134], [206, 138], [288, 126], [318, 124], [346, 122]]) L.flush(() => { d.rect(x, y, 22, 11, c('tar', 2)); d.rect(x, y + 10, 22, 1, c('tar', 1)); });
  F.patch(L, 436, 186, 58, 30, { ramp: 'tar', step: 5, screws: false }); F.patch(L, 60, 214, 40, 22, { ramp: 'tar', step: 4, screws: false });
  F.hatch(L, 262, 118, 28); F.fanUnit(L, 125, 146, 70, 32, 37, { pipe: true }); F.fanUnit(L, 374, 121, 52, 26, 29); F.stack(L, 496, 102, 8, 24, { run: 34 }); F.stack(L, 522, 158, 5, 13, { hot: true, iron: false, run: 18 });
  d.ell(300, 246, 9, 5, c('tar', 0)); d.ell(300, 246, 5, 3, c('ink', 3)); d.shade(K.lobe(300, 244, 40, 17, K.rng('drain')), -1);
  for (const x of [492, 501, 511]) { d.rect(x, 4, 3, 26, c('ink', 3)); d.rect(x - 1, 2, 5, 3, c('ink', 4)); L.snow.rect(x - 1, 0, 5, 2, c('snow', 4)); }
  // ---- the red sheet band under the parapet, and the wall
  d.rect(0, 280, 582, 113, c('white', 3)); F.sheet(L, 6, 280, 570, 38, 'red', 3, { pitch: 13, under: 2, damp: 4, key: 'band' }); d.rect(6, 316, 570, 2, c('red', 1));
  F.boards(L, 6, 318, 570, 66, 'grey', 5, { course: 7, under: 4, damp: 7, key: 'storewall' }); d.rect(6, 384, 570, 9, c('conc', 2)); d.rect(6, 384, 570, 1, c('conc', 4)); d.rect(0, 318, 6, 75, c('white', 5)); d.rect(576, 318, 6, 75, c('white', 4)); d.rect(581, 280, 1, 113, c('white', 2));
  F.eaveSnow(L, 6, 280, 132, { ice: 7 }); F.eaveSnow(L, 444, 280, 132, { ice: 7 });
  // ---- the glass front: eight panes, one shop behind them
  const fr = c('char', 2), panes = [[30, S.cooler, 'tube'], [80, S.cooler, 'tube'], [130, S.shelves, 'warm'], [180, S.shelves, 'warm'], [357, S.counter, 'warm'], [406, S.counter, 'warm'], [456, S.maps, 'warm'], [506, S.shelves, 'warm']];
  for (const x of [27, 354]) { d.rect(x, 320, 201, 58, fr); d.rect(x, 320, 201, 1, c('char', 4)); d.rect(x - 2, 377, 205, 4, c('conc', 5)); d.rect(x - 2, 380, 205, 1, c('conc', 2)); F.sill(L, x - 2, 377, 205); }
  for (const [x, scene, light] of panes) G.pane(L, x, 323, 47, 51, { scene, light, key: 'store' + x }); G.pane(L, 406, 323, 47, 51, { key: 'till', light: 'warm', scene: (P, w, h, R) => { S.counter(P, w, h, R); P.rect(4, h * 0.34, 8, 8, 'dark'); P.rect(1, h * 0.34 + 9, 14, 9, 'dark'); } });
  // on the glass: a poster, two stickers, the lit OPEN box where it hangs today
  T.notice(L, 184, 352, 13, 17, 'cream', 4); T.notice(L, 200, 356, 10, 13); d.rect(512, 328, 9, 9, c('red', 4)); d.rect(514, 330, 5, 5, c('white', 5)); d.rect(523, 328, 9, 9, c('blue', 4)); d.rect(525, 331, 5, 3, c('yell', 4)); L.night.rect(512, 328, 20, 9, 0);
  const openBox = [85, 335, 100, 21]; d.rect(...openBox, c('ink', 0)); d.frame(...openBox, c('galv', 3)); d.rect(85, 335, 100, 1, c('galv', 5)); K.text(d, 90, 341, 'OPEN', c('red', 5), 8, 10, 3); K.text(d, 137, 341, '24/7', c('blue', 6), 8, 10, 3); K.text(L.sign, 90, 341, 'OPEN', c('sign', 1), 8, 10, 3); K.text(L.sign, 137, 341, '24/7', c('sign', 5), 8, 10, 3); L.hold(88, 338, 96, 16);
  // ---- the door, half seen under its porch
  d.rect(251, 362, 81, 28, fr); for (const x of [258, 294]) { G.pane(L, x, 362, 31, 24, { key: 'sd' + x, light: 'warm', scene: (P, w, h) => { P.rect(0, 0, w, h, 'lit'); P.rect(x > 270 ? 4 : 16, 0, 9, h, 'mid'); P.rect(0, h - 5, w, 5, 'wood'); } }); } d.rect(284, 368, 3, 13, c('galv', 5)); d.rect(296, 368, 3, 13, c('galv', 5)); T.notice(L, 262, 366, 11, 14); T.notice(L, 309, 365, 9, 9, 'yell', 5); d.rect(249, 389, 85, 4, c('conc', 5));
  // the porch: its own small flat roof, a white edge, two posts
  d.rect(213, 316, 156, 37, c('tar', 4)); L.clip(L.mask(t => t.rect(213, 316, 156, 37, 1))); F.membrane(L, { x0: 213, y0: 316, x1: 369, y1: 353 }, { key: 'porch', ramp: 'tar', step: 4, per: 5000 }); F.snowOn(L, { x0: 213, y0: 318, x1: 369, y1: 353 }, { key: 'porch', flat: true, edge: 5 }); L.shadow([[213, 316], [369, 316], [369, 327], [213, 327]], -2); L.clip(null);
  d.rect(212, 352, 158, 10, c('white', 5)); d.rect(212, 352, 158, 1, c('white', 6)); d.rect(212, 360, 158, 2, c('white', 2)); d.rect(212, 355, 158, 3, c('red', 3)); F.eaveSnow(L, 212, 352, 158, { ice: 8 });
  for (const x of [218, 359]) { d.rect(x, 362, 5, 67, c('char', 4)); d.rect(x + 3, 362, 2, 67, c('char', 1)); d.rect(x - 2, 425, 9, 4, c('conc', 4)); d.rect(x - 2, 428, 9, 1, c('conc', 1)); L.snow.rect(x - 3, 424, 11, 4, c('snow', 4)); }
  // ---- the box sign: a lit red band with the name, a cream panel with what is sold
  d.rect(139, 260, 304, 56, c('char', 1)); d.rect(139, 260, 304, 3, c('white', 5)); d.rect(141, 263, 300, 1, c('white', 2)); d.rect(143, 266, 296, 27, c('red', 2)); d.rect(143, 266, 296, 2, c('red', 1)); d.rect(143, 293, 296, 19, c('cream', 4)); d.rect(143, 293, 296, 1, c('cream', 2)); d.rect(143, 311, 296, 1, c('cream', 2));
  { const s = 'CREEK SERVICE', w = K.textWidth(s, 13, 4), x = Math.round(291 - w / 2); K.text(d, x, 272, s, c('white', 6), 13, 16, 4); K.text(L.sign, x, 272, s, c('sign', 2), 13, 16, 4); L.hold(x, 272, w, 16); const g = ['COFFEE', 'ICE', 'BAIT'], gx = [172, 281, 372]; g.forEach((q, i) => { K.text(d, gx[i], 297, q, c('red', 2), 8, 11, 3); L.hold(gx[i], 297, 70, 12); }); const sg = L.sign; for (let y = 294; y < 311; y++) for (let X = 144; X < 438; X++) sg.set(X, y, d.get(X, y) === c('red', 2) ? c('red', 2) : c('warm', 6)); }
  L.snow.rect(139, 257, 304, 4, c('snow', 5)); L.snow.rect(139, 261, 304, 1, c('snow', 3));
  for (const x of [46, 149, 430, 532]) T.bollard(L, x, 402);
  // the wall lamps either side of the glass burn all night
  for (const x of [16, 566]) { d.rect(x - 3, 326, 7, 9, c('ink', 3)); d.rect(x - 2, 335, 5, 2, c('cream', 5)); L.night.rect(x - 2, 335, 5, 2, c('warm', 6)); lamps.push({ id: 'lamp.nmc_store_wall_' + (x < 99 ? 'w' : 'e'), px: [x, 336], type: 'led', heightM: 2.3 }); }
  // ---- December: a wreath each side of the door, spruce rope along the porch and the red band
  T.garland(L, 214, 361, 152, 4); T.garland(L, 8, 283, 128, 3, { sag: 8 }); T.garland(L, 446, 283, 128, 3, { sag: 8 }); T.wreath(L, 240, 372, 8); T.wreath(L, 344, 372, 8);
  L.lamps = lamps; L.strings = [{ id: 'lights.nmc_store_band', fromPx: [6, 319], toPx: [576, 319], bulbs: 38 }]; return L; } };
