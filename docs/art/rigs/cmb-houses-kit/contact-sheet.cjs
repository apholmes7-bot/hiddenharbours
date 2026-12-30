'use strict';
/* contact-sheet.cjs: review sheets for Cumberland's houses and lanes (Group E), so the look can be judged without Unity.
     node docs/art/rigs/cmb-houses-kit/contact-sheet.cjs [outDir]          (default: review/ beside this script)
   Node 18+, built-ins only. The shore's sheets (cmb-shore-kit/contact-sheet.cjs), for the houses: it reads back the baked pictures (what
   ships, not a fresh draw), beside one Nine Mile Creek building (Shore/NmcShore_gardenCape, its day and night pictures), and writes, each in
   four bands (day on mid-grey, day on mid-green, night on mid-grey, night on mid-green):
     groupE_houses_1x.png   the seven houses and their seven garages, labelled, 1x
     groupE_pieces_1x.png   the cars (two bodies, two paints, four facings), the street lamps, the fork's board, the farm gate shut and open,
                            the mailboxes, the picket fence and gate, the stone wall, the hedgerow's runs, 1x
     groupE_roads_1x.png    every road, lane and drive piece, 1x
     groupE_4x.png          at 4x nearest-neighbour: each house's ground floor as the camera sees it, a car of each body side on and nose on, the lamp's head, the
                            fork's board, a mailbox, the picket gate, the stone wall's end, a hedgerow's open joint, the lane's mouth
   and two plain pictures, not banded:
     groupE_roads_tiling.png   road pieces butted on their 7 m grid: a ring of asphalt with its four bends, a tee, an end, the mouth and a
                            lane to its end, drawn edge to edge as a road kit would lay them
     groupE_village_review.png the village's pieces laid at their rows' places over flat turf, the road to Rocky Point and the drives painted
                            from the plan's lines in flat tones, north rows first: for review only; this is not a scene and places nothing
   Night: the day picture darkened by the Nine Mile Creek contact sheets' night tint, the night picture (_glow) drawn over it. */
const fs = require('fs'), path = require('path'), H = require('../nmc-shore-kit/lib/host.cjs'), CS = require('../cmb-marina-kit/contact-sheet.cjs'), BK = require('./bake.cjs');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..'), OUT = path.resolve(process.argv[2] || path.join(KIT, 'review'));
const ART = path.join(ROOT, BK.ART), NMC = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Shore'), NMC_HOUSE = 'NmcShore_gardenCape';
const PLAN = path.join(ROOT, 'Assets/_Project/Data/Terrain/CumberlandGround/plan.json');
const SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const save = (name, w, h, px) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(w, h, px)); console.log('WROTE ' + path.relative(ROOT, f) + ' ' + w + 'x' + h); };
const saveCv = (name, cv) => save(name, cv.w, cv.h, cv.px);
const TURF = [65, 84, 48], ASPH = [65, 68, 71], SHOULDER = [135, 127, 110], GRAVEL = [166, 155, 134];   // Art/Terrain Lawn's common tone; the kit's road tones

/* stamp a picture at a screen point (its pivot there), opaque pixels over what is there */
function stamp(cv, im, sx, sy, piv) { const ox = Math.round(sx - piv[0]), oy = Math.round(sy - piv[1]);
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = (y * im.w + x) * 4, X = ox + x, Y = oy + y; if (!im.rgba[a + 3] || X < 0 || Y < 0 || X >= cv.w || Y >= cv.h) continue; const b = (Y * cv.w + X) * 4; cv.px[b] = im.rgba[a]; cv.px[b + 1] = im.rgba[a + 1]; cv.px[b + 2] = im.rgba[a + 2]; cv.px[b + 3] = 255; } }
const canvas = (w, h, c) => { const px = new Uint8Array(w * h * 4); for (let i = 0; i < px.length; i += 4) { px[i] = c[0]; px[i + 1] = c[1]; px[i + 2] = c[2]; px[i + 3] = 255; } return { w, h, px }; };

/* the pieces butted on their grid: cell (i, j), j south; each piece's pivot at its cell's middle */
function tiling(man) { const sp = (n) => man.sprites.find(s => s.name === 'CmbHouses_Road_' + n), CW = 224, CH = Math.round(7 * 32 * SE);
  const G = [['Asphalt_Bend_d6', 'Asphalt_Straight_d4', 'Asphalt_Mouth_d4', 'Asphalt_Straight_d4', 'Asphalt_Bend_d4'],
    ['Asphalt_Straight_d2', null, 'Lane_End_d2', null, 'Asphalt_Straight_d2'],
    ['Asphalt_Straight_d2', null, 'Asphalt_End_d6', null, 'Asphalt_Straight_d2'],
    ['Asphalt_Bend_d0', 'Asphalt_Straight_d4', 'Asphalt_Tee_d0', 'Asphalt_Straight_d4', 'Asphalt_Bend_d2']];
  const cv = canvas(G[0].length * CW + 40, G.length * CH + 40, TURF);
  G.forEach((r, j) => r.forEach((n, i) => { if (!n) return; const s = sp(n); stamp(cv, CS.readPng(path.join(ART, s.file)), 20 + i * CW + CW / 2, 20 + j * CH + CH / 2, s.pivotPx); }));
  return cv; }

/* the village: flat turf at z 6, the plan's road to Rocky Point and the house drives painted on it, the pieces at their rows' places */
function village(man) { const X0 = -134, X1 = 40, Y0 = -2, Y1 = -96, Z = 6, ZT = 16, W = (X1 - X0) * 32, Hh = Math.round(((Y0 - Y1) * SE + (ZT - Z) * CE) * 32) + 40, cv = canvas(W, Hh, TURF);
  const scr = (x, y, z) => [(x - X0) * 32, ((Y0 - y) * SE + (ZT - z) * CE) * 32 + 20], plan = JSON.parse(fs.readFileSync(PLAN, 'utf8'));
  const lines = (k) => (plan[k].lines || plan[k]);
  const road = lines('roads').find(r => r.id === 'road.cmb.rocky_point_road'), drives = lines('drives').filter(d => /drive\.cmb_house_\d_drive/.test(d.id));
  const segD = (P, x, y) => { let m = Infinity; for (let i = 0; i + 1 < P.length; i++) { const [ax, ay] = P[i], [bx, by] = P[i + 1], vx = bx - ax, vy = by - ay, t = Math.max(0, Math.min(1, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy || 1))); m = Math.min(m, Math.hypot(x - ax - vx * t, y - ay - vy * t)); } return m; };
  const y0 = scr(0, Y0, Z)[1];
  for (let sy = 0; sy < Hh; sy++) { const y = Y0 - (sy + 0.5 - y0) / (32 * SE); if (y > Y0 + 2 || y < Y1 - 2) continue;
    for (let sx = 0; sx < W; sx++) { const x = X0 + (sx + 0.5) / 32; let c = null; for (const d of drives) if (segD(d.pts, x, y) <= d.width / 2) c = GRAVEL;
      const dr = road ? segD(road.pts, x, y) : Infinity; if (dr <= 3.5) c = dr <= 2.9 ? ASPH : SHOULDER; if (!c) continue; const b = (sy * W + sx) * 4; cv.px[b] = c[0]; cv.px[b + 1] = c[1]; cv.px[b + 2] = c[2]; } }
  const rows = man.rows.filter(r => r.scene === 'keyscene.cmb_village').slice().sort((a, b) => (b.sortY != null ? b.sortY : b.at[1]) - (a.sortY != null ? a.sortY : a.at[1]));
  const pics = new Map(); for (const r of rows) { const sp = man.sprites.find(s => s.name === r.sprite); if (!pics.has(sp.name)) pics.set(sp.name, CS.readPng(path.join(ART, sp.file)));
    const [sx, sy] = scr(r.at[0], r.at[1], r.z); stamp(cv, pics.get(sp.name), sx, sy, sp.pivotPx); }
  return cv; }

function run() { fs.mkdirSync(OUT, { recursive: true }); const FONT = BK.load().NmcStores.FONT, opt = (f) => fs.existsSync(f) ? CS.readPng(f) : null;
  const man = JSON.parse(fs.readFileSync(path.join(ART, 'cmbHouses.today.json'), 'utf8'));
  const nmc = CS.item('NMC ' + NMC_HOUSE.replace('NmcShore_', ''), CS.readPng(path.join(NMC, NMC_HOUSE + '.png')), opt(path.join(NMC, NMC_HOUSE + '_night.png')));
  const pic = (n) => CS.item(n.replace('CmbHouses_', ''), CS.readPng(path.join(ART, n + '.png')), opt(path.join(ART, n + '_glow.png')));
  const of = (re) => man.sprites.filter(s => re.test(s.kind)).map(s => s.name);
  saveCv('groupE_houses_1x.png', CS.sheet(FONT, [nmc].concat(of(/^cmbHouse$/).map(pic), of(/^cmbGarage$/).map(pic)), 3000, 1));
  saveCv('groupE_pieces_1x.png', CS.sheet(FONT, [nmc].concat(of(/^(cmbCar|cmbStreetLamp|cmbForkSign|cmbFarmGate|mailbox|picketFence|stoneWall|cmbHedgerow)$/).map(pic)), 3000, 1));
  saveCv('groupE_roads_1x.png', CS.sheet(FONT, [nmc].concat(of(/^cmbRoad$/).map(pic)), 3000, 1));
  // at 4x: each house's ground floor, the cars side on and nose on, the lamp's head, the board, a mailbox, the picket gate, the wall's end, a hedgerow joint, the mouth
  const doors = of(/^cmbHouse$/).map(n => { const it = pic(n), s = man.sprites.find(q => q.name === n); return CS.crop(it, s.pivotPx[0] - 90, it.h - 112, 180, 112, it.label + ' ground floor (facing ' + s.dir + ')'); });
  const it = (n) => pic('CmbHouses_' + n), lampHead = (() => { const l = it('StreetLamp_d2'); return CS.crop(l, 0, 0, l.w, 50, 'StreetLamp_d2 head'); })();
  const wall = (() => { const w = it('StoneWall_d4'); return CS.crop(w, 0, 0, 70, w.h, 'StoneWall_d4 end'); })(), joint = (() => { const h = it('Hedgerow_W1_2'); return CS.crop(h, 0, 0, h.w, 90, 'Hedgerow_W1_2 north joint'); })();
  const mouth = (() => { const m = it('Road_Asphalt_Mouth_d4'); return CS.crop(m, m.w / 2 - 70, m.h - 50, 140, 50, 'Road_Asphalt_Mouth_d4 lane mouth'); })();
  const nmcFront = CS.crop(nmc, nmc.w / 2 - 70, nmc.h - 110, 140, 104, nmc.label + ' front');
  saveCv('groupE_4x.png', CS.sheet(FONT, [nmcFront, ...doors, it('Car_Sedan_Red_d2'), it('Car_Sedan_Red_d4'), it('Car_Wagon_Blue_d6'), it('Car_Wagon_Blue_d0'), lampHead, it('ForkSign'), it('Mailbox_d4'), it('Mailbox_d2'), it('PicketGate_d4'), wall, joint, mouth].map(s => CS.scale(s, 4)), 3200, 2));
  const tl = tiling(man); save('groupE_roads_tiling.png', tl.w, tl.h, tl.px);
  const vr = village(man); save('groupE_village_review.png', vr.w, vr.h, vr.px); }

if (require.main === module) run();
module.exports = { run, tiling, village };
