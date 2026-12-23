'use strict';
/* contact-sheet.cjs: review sheets for Cumberland's own village buildings and its two farms (round 11), so the look can be judged without Unity.
     node docs/art/rigs/cmb-village-kit/contact-sheet.cjs [outDir]          (default: review/ beside this script)
   Node 18+, built-ins only. The houses kit's sheets (cmb-houses-kit/contact-sheet.cjs), for the village: it reads back the baked pictures (what
   ships, not a fresh draw), beside one Nine Mile Creek building (Shore/NmcShore_gardenCape, its day and night pictures), and writes, each in
   four bands (day on mid-grey, day on mid-green, night on mid-grey, night on mid-green):
     groupV_village_1x.png  the store, the hall, the church, the two farmhouses and the two barns, labelled, 1x
     groupV_4x.png          at 4x nearest-neighbour: each building's door as the camera sees it (its ground floor when it stands side on), the church's belfry and spire, the silo's head
   and one plain picture, not banded:
     groupV_places_review.png  each building at its lot's place over flat turf, the plan's roads, lanes and drives painted from their lines in
                            flat tones, north first: the village at the fork, the south farm and the north farm side by side. For review only;
                            this is not a scene and places nothing
   Night: the day picture darkened by the Nine Mile Creek contact sheets' night tint, the night picture (_glow) drawn over it. */
const fs = require('fs'), path = require('path'), H = require('../nmc-shore-kit/lib/host.cjs'), CS = require('../cmb-marina-kit/contact-sheet.cjs'), BK = require('./bake.cjs');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..'), OUT = path.resolve(process.argv[2] || path.join(KIT, 'review'));
const ART = path.join(ROOT, BK.ART), NMC = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Shore'), NMC_HOUSE = 'NmcShore_gardenCape';
const PLAN = path.join(ROOT, 'Assets/_Project/Data/Terrain/CumberlandGround/plan.json');
const SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const save = (name, w, h, px) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(w, h, px)); console.log('WROTE ' + path.relative(ROOT, f) + ' ' + w + 'x' + h); };
const saveCv = (name, cv) => save(name, cv.w, cv.h, cv.px);
const TURF = [65, 84, 48], ASPH = [65, 68, 71], GRAVEL = [166, 155, 134];   // the houses kit's review tones

function stamp(cv, im, sx, sy, piv) { const ox = Math.round(sx - piv[0]), oy = Math.round(sy - piv[1]);
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = (y * im.w + x) * 4, X = ox + x, Y = oy + y; if (!im.rgba[a + 3] || X < 0 || Y < 0 || X >= cv.w || Y >= cv.h) continue; const b = (Y * cv.w + X) * 4;
    cv.px[b] = im.rgba[a]; cv.px[b + 1] = im.rgba[a + 1]; cv.px[b + 2] = im.rgba[a + 2]; cv.px[b + 3] = 255; } }
const canvas = (w, h, c) => { const px = new Uint8Array(w * h * 4); for (let i = 0; i < px.length; i += 4) { px[i] = c[0]; px[i + 1] = c[1]; px[i + 2] = c[2]; px[i + 3] = 255; } return { w, h, px }; };

/* one panel: flat turf at the lots' pad height, the plan's lines painted, each building at its lot's stand point */
function panel(man, plan, box) { const [X0, X1, Y1, Y0] = box, Z = 6, ZT = 22, W = Math.round((X1 - X0) * 32), Hh = Math.round(((Y0 - Y1) * SE + (ZT - Z) * CE) * 32) + 40, cv = canvas(W, Hh, TURF);
  const scr = (x, y, z) => [(x - X0) * 32, ((Y0 - y) * SE + (ZT - z) * CE) * 32 + 20], y0 = scr(0, Y0, Z)[1];
  const lines = [].concat(plan.drives, plan.lanes, plan.roads).filter(l => l && l.pts && l.width);
  const segD = (P, x, y) => { let m = Infinity; for (let i = 0; i + 1 < P.length; i++) { const [ax, ay] = P[i], [bx, by] = P[i + 1], vx = bx - ax, vy = by - ay, t = Math.max(0, Math.min(1, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy || 1))); m = Math.min(m, Math.hypot(x - ax - vx * t, y - ay - vy * t)); } return m; };
  for (let sy = 0; sy < Hh; sy++) { const y = Y0 - (sy + 0.5 - y0) / (32 * SE);
    for (let sx = 0; sx < W; sx++) { const x = X0 + (sx + 0.5) / 32; let c = null; for (const l of lines) if (segD(l.pts, x, y) <= l.width / 2) c = l.surface === 'asphalt' ? ASPH : GRAVEL;
      if (!c) continue; const b = (sy * W + sx) * 4; cv.px[b] = c[0]; cv.px[b + 1] = c[1]; cv.px[b + 2] = c[2]; } }
  const rows = man.rows.filter(r => r.at[0] >= X0 && r.at[0] <= X1 && r.at[1] >= Y1 && r.at[1] <= Y0).sort((a, b) => b.at[1] - a.at[1]);
  for (const r of rows) { const sp = man.sprites.find(s => s.name === r.sprite), [sx, sy] = scr(r.at[0], r.at[1], r.z); stamp(cv, CS.readPng(path.join(ART, sp.file)), sx, sy, sp.pivotPx); }
  return cv; }
function places(man) { const plan = JSON.parse(fs.readFileSync(PLAN, 'utf8')), P = [[-206, -84, -136, -18], [-318, -244, -182, -138], [-292, -224, 108, 160]].map(b => panel(man, plan, b)), gap = 24;
  const cv = canvas(P.reduce((s, p) => s + p.w, 0) + gap * (P.length + 1), Math.max(...P.map(p => p.h)) + gap * 2, [40, 40, 40]); let x = gap;
  for (const p of P) { for (let y = 0; y < p.h; y++) cv.px.set(p.px.subarray(y * p.w * 4, (y + 1) * p.w * 4), ((y + gap) * cv.w + x) * 4); x += p.w + gap; }
  return cv; }

function run() { fs.mkdirSync(OUT, { recursive: true }); const FONT = BK.load().NmcStores.FONT, opt = (f) => fs.existsSync(f) ? CS.readPng(f) : null;
  const man = JSON.parse(fs.readFileSync(path.join(ART, 'cmbVillage.today.json'), 'utf8'));
  const nmc = CS.item('NMC ' + NMC_HOUSE.replace('NmcShore_', ''), CS.readPng(path.join(NMC, NMC_HOUSE + '.png')), opt(path.join(NMC, NMC_HOUSE + '_night.png')));
  const pic = (n) => CS.item(n.replace('CmbVillage_', ''), CS.readPng(path.join(ART, n + '.png')), opt(path.join(ART, n + '_glow.png')));
  saveCv('groupV_village_1x.png', CS.sheet(FONT, [nmc].concat(man.sprites.map(s => pic(s.name))), 3000, 1));
  // at 4x: each building's door (from its sidecar), the church's belfry and spire, the silo's head
  const side = (n) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', n + '.gameplay.json'), 'utf8'));
  // a building turned with its front to the camera (facing 4) shows its door; one turned side on (2, 6) shows its ground floor at the middle
  const doors = man.sprites.map(s => { const it = pic(s.name), d = side(s.name).building.door, cw = 170, ch = 120, front = s.dir === 4, cx = front ? d.px[0] : s.pivotPx[0], by = front ? d.px[1] + 24 : it.h;
    const x = Math.max(0, Math.min(it.w - cw, Math.round(cx - cw / 2))), y = Math.max(0, Math.min(it.h - ch, Math.round(by - ch)));
    return CS.crop(it, x, y, cw, ch, it.label + (front ? ' door' : ' ground floor') + ' (facing ' + s.dir + ')'); });
  const ch = pic('CmbVillage_Church'), spire = CS.crop(ch, 0, 0, ch.w, 200, 'Church belfry and spire');
  const bn = pic('CmbVillage_Barn_North'), silo = CS.crop(bn, bn.w - 190, 0, 190, 150, 'Barn_North silo head');
  const nmcFront = CS.crop(nmc, nmc.w / 2 - 70, nmc.h - 110, 140, 104, nmc.label + ' front');
  saveCv('groupV_4x.png', CS.sheet(FONT, [nmcFront, ...doors, spire, silo].map(s => CS.scale(s, 4)), 3200, 2));
  const pr = places(man); save('groupV_places_review.png', pr.w, pr.h, pr.px); }

if (require.main === module) run();
module.exports = { run, places };
