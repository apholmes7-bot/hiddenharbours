'use strict';
/* render-fitout-review.cjs: the fit-out kit's review boards. Node 18+, built-ins only. No Unity.
     node docs/art/rigs/nmc-fish-plant-kit/checks/render-fitout-review.cjs [outDir]
   Writes PNGs to Evidence~/nmc-fish-plant-fitout (untracked, like render-review.cjs's boards; never commit them):
     fitted_1x.png      the plant's cutaway with every fit-out piece standing on its greybox block (NmcBuildingShells.FishPlant),
                        back to front: the review's check of scale and fit. The game places the pieces; this only shows them.
     fitted_4x_*.png    nearest-neighbour 4x crops of it: the canning floor, the fillet line, the staff rooms.
     pieces_1x.png      every fit-out piece at its eight facings, one row a piece (cell order dir 0..7).
     pieces_4x.png      every fit-out piece at dir 4, 4x.
   Same light as the bakes (WeatherSky 14:00, cloud 0.1), lit 0, no keyline, despeckled (the kit's pixelPass). */
const fs = require('fs'), path = require('path');
const W = require('./write-sidecars.cjs'), B = require('../../nmc-buildings-bake/bake.cjs');
const ROOT = path.resolve(W.KIT, '../../../..'), OUT = path.resolve(process.argv[2] || path.join(ROOT, 'Evidence~/nmc-fish-plant-fitout'));
const ctx = W.load(null, true), NF = ctx.NmcFishPlant, FO = ctx.NmcFishPlantFitOut, sky = ctx.WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 });
const BG = [150, 151, 140], GAP = [60, 62, 58];

const canvas = (w, h, rgb) => { const d = new Uint8ClampedArray(w * h * 4); for (let i = 0; i < w * h; i++) d.set([rgb[0], rgb[1], rgb[2], 255], i * 4); return { w, h, d }; };
function blit(dst, src, x0, y0) { for (let y = 0; y < src.h; y++) { const ty = y + y0; if (ty < 0 || ty >= dst.h) continue;
  for (let x = 0; x < src.w; x++) { const tx = x + x0, s = (y * src.w + x) * 4; if (tx < 0 || tx >= dst.w || !src.d[s + 3]) continue; const a = src.d[s + 3] / 255, t = (ty * dst.w + tx) * 4;
    for (let k = 0; k < 3; k++) dst.d[t + k] = Math.round(src.d[s + k] * a + dst.d[t + k] * (1 - a)); dst.d[t + 3] = 255; } } }
function crop(src, x0, y0, w, h) { const c = canvas(w, h, BG); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const sx = x + x0, sy = y + y0; if (sx < 0 || sy < 0 || sx >= src.w || sy >= src.h) continue; c.d.set(src.d.subarray((sy * src.w + sx) * 4, (sy * src.w + sx) * 4 + 4), (y * w + x) * 4); } return c; }
function up(src, k) { const c = { w: src.w * k, h: src.h * k, d: new Uint8ClampedArray(src.w * k * src.h * k * 4) };
  for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) c.d.set(src.d.subarray((((y / k) | 0) * src.w + ((x / k) | 0)) * 4, (((y / k) | 0) * src.w + ((x / k) | 0)) * 4 + 4), (y * c.w + x) * 4); return c; }
const img = (r) => ({ w: r.w, h: r.h, d: r.rgba });
const save = (name, c) => { fs.writeFileSync(path.join(OUT, name), B.png(c.w, c.h, c.d)); console.log('WROTE ' + name + ' ' + c.w + 'x' + c.h); };
function strip(items, vertical) { const g = 8, W2 = vertical ? Math.max(...items.map(i => i.w)) + 2 * g : items.reduce((a, i) => a + i.w + g, g), H2 = vertical ? items.reduce((a, i) => a + i.h + g, g) : Math.max(...items.map(i => i.h)) + 2 * g;
  const c = canvas(W2, H2, GAP); let p = g; for (const i of items) { const bg = canvas(i.w, i.h, BG); blit(bg, i, 0, 0); blit(c, bg, vertical ? g : p, vertical ? p : g); p += (vertical ? i.h : i.w) + g; } return c; }

// [key, options, shell block x (east +), shell block y (north +), dir]: the shell's blocks, as the import list maps them
const PLACE = [['plantScale', {}, 13.5, -6], ['plantIceBin', {}, 10.6, -6.2], ['plantGutTable', { len: 3 }, 9.5, -2.4], ['plantGutTable', { len: 3 }, 12.5, -2.4]];
for (const y of [-6, -2.5]) for (const x of [-6.5, -3.5, -0.5, 2.5]) PLACE.push(['plantFilletTable', {}, x, y]);
for (const x of [-6.5, -3.5, -0.5, 2.5]) PLACE.push(['plantTrenchDrain', { len: 3 }, x, -4.25]);
for (const x of [-6, -2, 2]) PLACE.push(['plantCanLine', { len: 4 }, x, 3]);
PLACE.push(['plantCanSeamer', {}, -7.5, 7.25], ['plantRetort', { n: 2 }, 2.5, 7.25], ['plantCanStack', {}, 5.4, 7.6], ['plantCanStack', {}, 5.4, 6.2]);
for (const x of [8.8, 10.3, 11.8, 13.3, 14.8]) PLACE.push(['plantCases', { tiers: 4 }, x, 12]);
PLACE.push(['plantFloorDrain', {}, 11, -4.2], ['plantFloorDrain', {}, -2, 4.9], ['plantFloorDrain', {}, -9, -11]);
PLACE.push(['plantLockers', { n: 6 }, -9.5, -8.45], ['plantTimeClock', {}, -5.5, -8.15], ['plantLunchTable', {}, 1, -11.2]);
// fit-out 1.1.0 (round 11): the rails, the counter and bench, the packing tables, the cold store doors, the racks, the stall
for (const y of [-6.75, -4.25, -1.75, 0.75]) PLACE.push(['plantRail', { len: 2.5 }, 16, y, 6]);
for (const x of [17.46, 20.08, 22.7]) PLACE.push(['plantRail', { len: 2.62 }, x, 2, 4]);
PLACE.push(['plantOfficeCounter', { len: 3 }, 16.5, -11.5, 6], ['plantReceptionBench', {}, 22.5, -13.45, 0]);
PLACE.push(['plantPackingTable', { len: 4 }, 9.5, 5.25], ['plantPackingTable', { len: 4 }, 14.5, 5.25]);
PLACE.push(['plantColdStoreDoor', {}, -10, 2.2, 6], ['plantColdStoreDoor', {}, -10, -4.8, 6]);
PLACE.push(['plantDryRack', { bays: 3 }, -5, 12.25], ['plantDryRack', { bays: 3 }, 1, 12.25], ['plantWashStalls', {}, -13.5, -8.75]);

fs.mkdirSync(OUT, { recursive: true });
const cut = NF.render('fishPlant', 4, { sky, lit: 0, cutaway: true }), C = NF.cellOf(NF.built('fishPlant', { cutaway: true }), 4), board = canvas(cut.w, cut.h, BG); blit(board, img(cut), 0, 0);
const placed = PLACE.map(([key, o, x, y, d]) => { const r = NF.render(key, d == null ? 4 : d, Object.assign({ sky, lit: 0 }, o)), q = NF.projRaw([-x, -y, 0], C.C);   // the cell's camera basis (C.C; 1.0.0 passed the cell and placed nothing). Shell x east = -local x, shell y north = -local y
  return { r, x: Math.round(C.px + q[0] - r.px), y: Math.round(C.py + q[1] - r.py), floor: NF.PIECES[key].layer === 'floor' }; });
placed.sort((a, b) => (a.floor === b.floor ? a.y + a.r.py - (b.y + b.r.py) : a.floor ? -1 : 1));
for (const p of placed) blit(board, img(p.r), p.x, p.y);
save('fitted_1x.png', board);
save('fitted_4x_canning.png', up(crop(board, 300, 360, 420, 160), 4));
save('fitted_4x_fillet.png', up(crop(board, 480, 300, 450, 180), 4));
save('fitted_4x_staff.png', up(crop(board, 400, 440, 480, 150), 4));
const rows = FO.KEYS.map(k => strip([0, 1, 2, 3, 4, 5, 6, 7].map(d => img(NF.render(k, d, { sky, lit: 0 })))));
save('pieces_1x.png', strip(rows, true));
save('pieces_4x.png', strip(FO.KEYS.map(k => up(img(NF.render(k, 4, { sky, lit: 0 })), 4)).reduce((acc, c, i) => { (acc[(i / 5) | 0] = acc[(i / 5) | 0] || []).push(c); return acc; }, []).map(r => strip(r)), true));
