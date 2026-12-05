'use strict';
/* contact-sheet.cjs: review sheets for the north beach and the marina point's rock (Group D), so the look can be judged without Unity.
     node docs/art/rigs/cmb-shore-kit/contact-sheet.cjs [outDir]          (default: review/ beside this script)
   Node 18+, built-ins only. The course's sheets (cmb-course-kit/contact-sheet.cjs), for the shore: it reads back the baked pictures
   (what ships, not a fresh draw), beside one Nine Mile Creek building (Shore/NmcShore_gardenCape, its day and night pictures), and
   writes, each in four bands (day on mid-grey, day on mid-green, night on mid-grey, night on mid-green):
     groupD_shore_1x.png    every shore sprite (Shore/), labelled, 1x: the canteen, the two change huts, the stairs, the lifeguard chair,
                            the umbrellas and towels in their two colourways, the snow fence, the floats, the three ledges, the three runs
                            of the point's bank
     groupD_shore_4x.png    at 4x nearest-neighbour: the canteen's board and hatch, the huts' fronts, the small pieces whole, the stairs'
                            lower flight, a ledge, the middle of one run of bank
   and one plain picture, not banded:
     groupD_beach_review.png  the north beach's pieces laid at their rows' places (x, y, z) over the ground as the plan's height texture
                            has it, painted in four flat tones (the bank top's and the bank's turf, the sand, the water at mean tide), far
                            rows first: for review only; this is not a scene and places nothing
   Night: the day picture darkened by the Nine Mile Creek contact sheets' night tint, the night picture (_glow) drawn over it. */
const fs = require('fs'), path = require('path'), H = require('../nmc-shore-kit/lib/host.cjs'), CS = require('../cmb-marina-kit/contact-sheet.cjs'), BK = require('./bake.cjs');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..'), OUT = path.resolve(process.argv[2] || path.join(KIT, 'review'));
const ART = path.join(ROOT, BK.ART), NMC = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Shore'), NMC_HOUSE = 'NmcShore_gardenCape';
const SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const save = (name, w, h, px) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(w, h, px)); console.log('WROTE ' + path.relative(ROOT, f) + ' ' + w + 'x' + h); };
const saveCv = (name, cv) => save(name, cv.w, cv.h, cv.px);

/* the review's ground: the plan's height texture sampled every 2 m over x 22 .. 80 on six lines of y (cmb_key_scenes.py ground()), read
   between them; for this review only */
const GX0 = 22, GDX = 2, GY = [-270, -258, -246, -234, -222, -210], GZ = [
  [6, 6, 6, 6, 6, 6, 6, 6, 5.83, 5.42, 4.82, 4.09, 3.28, 2.41, 1.54, 0.74, 0.04, -0.52, -0.87, -1.01, -1.01, -1.02, -1.04, -1.08, -1.12, -1.16, -1.23, -1.29, -1.35, -1.42],
  [6, 6, 6, 6, 6, 6, 6, 6, 6, 5.86, 5.49, 4.91, 4.19, 3.39, 2.52, 1.65, 0.84, 0.12, -0.45, -0.83, -1, -1.01, -1.01, -1.04, -1.08, -1.11, -1.15, -1.21, -1.28, -1.35],
  [6, 6, 6, 6, 6, 6, 6, 6, 6, 6, 5.91, 5.56, 5.01, 4.3, 3.52, 2.66, 1.8, 0.97, 0.24, -0.37, -0.78, -0.99, -1.01, -1.01, -1.03, -1.07, -1.11, -1.14, -1.2, -1.26],
  [6, 6, 6, 6, 6, 6, 6, 6, 5.99, 5.99, 5.99, 5.97, 5.67, 5.18, 4.51, 3.76, 2.93, 2.08, 1.22, 0.47, -0.18, -0.66, -0.94, -1.01, -1.01, -1.02, -1.05, -1.09, -1.12, -1.17],
  [5.99, 5.99, 5.99, 5.99, 5.99, 5.99, 5.99, 5.99, 5.98, 5.98, 5.98, 5.97, 5.97, 5.8, 5.41, 4.83, 4.12, 3.33, 2.49, 1.64, 0.85, 0.14, -0.43, -0.81, -0.99, -1.01, -1, -1.02, -1.07, -1.1],
  [5.98, 5.98, 5.97, 5.97, 5.97, 5.97, 5.96, 5.96, 5.96, 5.95, 5.94, 5.93, 5.91, 5.89, 5.87, 5.62, 5.18, 4.57, 3.86, 3.08, 2.25, 1.42, 0.66, 0, -0.52, -0.85, -0.98, -0.98, -0.98, -1.01]];
const TURF = [65, 84, 48], BANK = [76, 92, 52], SAND = [201, 171, 128], WATER = [52, 92, 112];   // Art/Terrain Lawn and Sand, their common tones; a sea tone
function groundZ(x, y) { const fx = Math.max(0, Math.min(GZ[0].length - 1.001, (x - GX0) / GDX)), i = Math.floor(fx), tx = fx - i;
  let j = 0; while (j < GY.length - 2 && y > GY[j + 1]) j++; const ty = Math.max(0, Math.min(1, (y - GY[j]) / (GY[j + 1] - GY[j])));
  const z = (r) => GZ[r][i] * (1 - tx) + GZ[r][i + 1] * tx; return z(j) * (1 - ty) + z(j + 1) * ty; }
function beachReview(man) { const X0 = 22, X1 = 80, Y0 = -204, Y1 = -272, ZT = 7, W = (X1 - X0) * 32, Hh = Math.round(((Y0 - Y1) * SE + ZT * CE) * 32) + 40, px = new Uint8Array(W * Hh * 4);
  const scr = (x, y, z) => [(x - X0) * 32, ((Y0 - y) * SE + (ZT - z) * CE) * 32 + 20];
  for (let i = 0; i < px.length; i += 4) { px[i] = WATER[0]; px[i + 1] = WATER[1]; px[i + 2] = WATER[2]; px[i + 3] = 255; }
  // the ground, far lines first, a column of map points a pixel apart; the water at mean tide (z 0) where the ground is below it
  const dy = 1 / (32 * SE) / 2;
  for (let y = Y0; y >= Y1; y -= dy) for (let c = 0; c < W; c++) { const x = X0 + (c + 0.5) / 32, gz = groundZ(x, y); if (gz < 0) continue; const [, sy] = scr(x, y, gz), r = Math.round(sy);
    const col = gz >= 5.8 ? TURF : gz >= 3.4 ? BANK : SAND; for (let k = r; k < r + 2 && k < Hh; k++) if (k >= 0) { const b = (k * W + c) * 4; px[b] = col[0]; px[b + 1] = col[1]; px[b + 2] = col[2]; } }
  // the pieces, north rows first (their sort lines: a row's own SortY, else its point), each at its pivot
  const rows = man.rows.filter(r => r.scene === 'keyscene.cmb_north_beach').slice().sort((a, b) => (b.sortY != null ? b.sortY : b.at[1]) - (a.sortY != null ? a.sortY : a.at[1]));
  const pics = new Map(); for (const r of rows) { const sp = man.sprites.find(s => s.name === r.sprite); if (!pics.has(sp.name)) pics.set(sp.name, CS.readPng(path.join(ART, sp.file)));
    const im = pics.get(sp.name), [sx, sy] = scr(r.at[0], r.at[1], r.z), ox = Math.round(sx - sp.pivotPx[0]), oy = Math.round(sy - sp.pivotPx[1]);
    for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = (y * im.w + x) * 4, X = ox + x, Y = oy + y; if (!im.rgba[a + 3] || X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const b = (Y * W + X) * 4; px[b] = im.rgba[a]; px[b + 1] = im.rgba[a + 1]; px[b + 2] = im.rgba[a + 2]; } }
  return { w: W, h: Hh, px }; }

function run() { fs.mkdirSync(OUT, { recursive: true }); const FONT = BK.load().NmcStores.FONT, opt = (f) => fs.existsSync(f) ? CS.readPng(f) : null;
  const man = JSON.parse(fs.readFileSync(path.join(ART, 'cmbShore.today.json'), 'utf8')), side = (n) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', n + '.gameplay.json'), 'utf8'));
  const nmc = CS.item('NMC ' + NMC_HOUSE.replace('NmcShore_', ''), CS.readPng(path.join(NMC, NMC_HOUSE + '.png')), opt(path.join(NMC, NMC_HOUSE + '_night.png')));
  const pic = (n) => CS.item(n.replace('CmbShore_', ''), CS.readPng(path.join(ART, n + '.png')), opt(path.join(ART, n + '_glow.png')));
  const names = man.sprites.map(s => s.name), items = names.map(pic);
  const big = items.filter(i => i.w > 400), rest = items.filter(i => i.w <= 400).sort((a, b) => b.h - a.h);
  saveCv('groupD_shore_1x.png', CS.sheet(FONT, [nmc, ...rest, ...big], 2400, 1));
  // at 4x: the canteen by its board and its hatch, the huts' fronts, the small pieces whole, the stairs' lower flight, a ledge, a stretch of bank
  const it = (l) => items.find(i => i.label === l), canteen = it('Canteen'), cs = side('CmbShore_Canteen'), b = cs.boards[0], hatch = cs.stations.find(s => s.id === 'hatch');
  const xs = b.cornersPx.map(p => p[0]), ys = b.cornersPx.map(p => p[1]);
  const board = CS.crop(canteen, Math.min(...xs) - 12, Math.min(...ys) - 26, Math.max(...xs) - Math.min(...xs) + 24, Math.max(...ys) - Math.min(...ys) + 36, 'Canteen board: ' + b.words);
  const front = CS.crop(canteen, hatch.px[0] - 100, hatch.px[1] - 70, 200, 110, 'Canteen hatch, counter, shutters');
  const huts = ['ChangeHut_1', 'ChangeHut_2'].map(l => { const h = it(l); return CS.crop(h, 0, h.h - 80, h.w, 80, l + ' front'); });
  const small = ['LifeguardChair', 'BeachUmbrella_A', 'BeachUmbrella_B', 'BeachTowel_A', 'BeachTowel_B', 'SwimBuoy_end'].map(it);
  const buoy = CS.crop(it('SwimBuoy'), 0, it('SwimBuoy').h - 60, it('SwimBuoy').w, 60, 'SwimBuoy and its rope'), fence = CS.crop(it('DuneFence'), 0, 0, it('DuneFence').w, 80, 'DuneFence (its north end)');
  const stairs = it('BeachStairs'), lower = CS.crop(stairs, stairs.w / 2, 0, stairs.w / 2, stairs.h, 'BeachStairs, the lower flight'), bank = it('BankFace_1'), bankMid = CS.crop(bank, bank.w / 2 - 110, 0, 220, bank.h, 'BankFace_1, its middle');
  const nmcFront = CS.crop(nmc, nmc.w / 2 - 70, nmc.h - 110, 140, 104, nmc.label + ' front');
  saveCv('groupD_shore_4x.png', CS.sheet(FONT, [nmcFront, board, front, ...huts, ...small, buoy, fence, lower, it('Ledge_0'), bankMid].map(s => CS.scale(s, 4)), 2800, 2));
  const br = beachReview(man); save('groupD_beach_review.png', br.w, br.h, br.px); }

if (require.main === module) run();
module.exports = { run, groundZ };
