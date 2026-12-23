'use strict';
/* contact-sheet.cjs: review sheets for the Cumberland resort (Group B), so the look can be judged without Unity.
     node docs/art/rigs/cmb-resort-kit/contact-sheet.cjs [outDir]          (default: review/ beside this script)
   Node 18+, built-ins only. The marina's sheets (cmb-marina-kit/contact-sheet.cjs), for the resort: it reads back the baked pictures
   (what ships, not a fresh draw), beside one Nine Mile Creek building (Shore/NmcShore_gardenCape, its day and night pictures), and
   writes, each in four bands (day on mid-grey, day on mid-green, night on mid-grey, night on mid-green):
     groupB_resort_1x.png    every resort sprite (Resort/), labelled, 1x: the lodge, the four cottages, the terrace and lawn pieces, the
                             path lamp, the gate sign, the marina steps, two of the twelve boardwalk lengths and the four module sheets
     groupB_resort_4x.png    every piece at 4x nearest-neighbour: the small pieces whole, each building by its signs (the sidecar's board
                             corners) and its door, each module at facings 4 and 3, two walk joints
   and one plain picture, not banded:
     groupB_walk_review.png  the boardwalk's twelve lengths and the marina steps at their record points, the ground drawn flat as the
                             game draws it, on mid-green: the joints, for review only (this is not a scene and places nothing)
   Night: the day picture darkened by the Nine Mile Creek contact sheets' night tint, the night picture (_glow) drawn over it. */
const fs = require('fs'), path = require('path'), H = require('../nmc-shore-kit/lib/host.cjs'), CS = require('../cmb-marina-kit/contact-sheet.cjs'), BK = require('./bake.cjs');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..'), OUT = path.resolve(process.argv[2] || path.join(KIT, 'review'));
const ART = path.join(ROOT, BK.ART), NMC = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Shore'), NMC_HOUSE = 'NmcShore_gardenCape';
const SE = Math.sin(40 * Math.PI / 180), GREEN = [104, 128, 84];
const save = (name, w, h, px) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(w, h, px)); console.log('WROTE ' + path.relative(ROOT, f) + ' ' + w + 'x' + h); };
const saveCv = (name, cv) => save(name, cv.w, cv.h, cv.px);

/* the walks and steps at their record points (x east, y north; 32 px a metre, north squashed by sin 40), drawn north first */
function walkReview(man, x0, x1, y0, y1) { const W = Math.round((x1 - x0) * 32), Hh = Math.round((y1 - y0) * SE * 32), px = new Uint8Array(W * Hh * 4);
  for (let i = 0; i < W * Hh; i++) { px[i * 4] = GREEN[0]; px[i * 4 + 1] = GREEN[1]; px[i * 4 + 2] = GREEN[2]; px[i * 4 + 3] = 255; }
  const spr = new Map(man.sprites.map(s => [s.name, s])), rows = man.rows.filter(r => /Walk_|BankSteps|PathLamp/.test(r.sprite)).sort((a, b) => b.at[1] - a.at[1] || (/PathLamp/.test(a.sprite) ? 1 : -1));
  for (const r of rows.filter(q => !/PathLamp/.test(q.sprite)).concat(rows.filter(q => /PathLamp/.test(q.sprite)))) { const s = spr.get(r.sprite), im = CS.readPng(path.join(ART, s.file)), ox = Math.round((r.at[0] - x0) * 32 - s.pivotPx[0]), oy = Math.round((y1 - r.at[1]) * SE * 32 - s.pivotPx[1]);
    for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = (y * im.w + x) * 4, X = ox + x, Y = oy + y; if (!im.rgba[a + 3] || X < 0 || Y < 0 || X >= W || Y >= Hh) continue; const b = (Y * W + X) * 4; px[b] = im.rgba[a]; px[b + 1] = im.rgba[a + 1]; px[b + 2] = im.rgba[a + 2]; } }
  return { w: W, h: Hh, px }; }

function run() { fs.mkdirSync(OUT, { recursive: true }); const FONT = BK.load().NmcStores.FONT, opt = (f) => fs.existsSync(f) ? CS.readPng(f) : null;
  const man = JSON.parse(fs.readFileSync(path.join(ART, 'cmbResort.today.json'), 'utf8')), side = (n) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', n + '.gameplay.json'), 'utf8'));
  const nmc = CS.item('NMC ' + NMC_HOUSE.replace('NmcShore_', ''), CS.readPng(path.join(NMC, NMC_HOUSE + '.png')), opt(path.join(NMC, NMC_HOUSE + '_night.png')));
  const pic = (n) => CS.item(n.replace('CmbResort_', ''), CS.readPng(path.join(ART, n + '.png')), opt(path.join(ART, n + '_glow.png')));
  const names = man.sprites.map(s => s.name), shown = names.filter(n => !/_Walk_(0[1-9]|1[01])$/.test(n) || /_Walk_10$/.test(n)), items = shown.map(pic);
  const mods = man.modules.map(m => CS.item(m.file.replace('CmbResort_', '').replace('.png', '') + ' (facings ' + m.frames.map(f => f.dir).join(' ') + ')', CS.readPng(path.join(ART, m.file))));
  const big = items.filter(i => i.w > 1000), rest = items.filter(i => i.w <= 1000).sort((a, b) => b.h - a.h);
  saveCv('groupB_resort_1x.png', CS.sheet(FONT, [nmc, ...big, ...rest, ...mods], 2400, 1));
  // at 4x: each building by its signs and its door (whole, the lodge alone would make a sheet 8,300 px wide), the small pieces whole
  const signs = [], doors = [];
  for (const n of names) { const g = side(n), it = items.find(i => i.label === n.replace('CmbResort_', '')); if (!it) continue;
    for (const b of g.boards || []) { if (!b.cornersPx || b.seen === false) continue; const xs = b.cornersPx.map(p => p[0]), ys = b.cornersPx.map(p => p[1]), x0 = Math.min(...xs) - 10, y0 = Math.min(...ys) - 26;
      signs.push(CS.crop(it, x0, y0, Math.max(...xs) + 10 - x0, Math.max(...ys) + 10 - y0, it.label + ' ' + (b.words || ('blank: ' + b.waitingFor)))); }
    if (g.building && g.building.door && g.building.door.px) { const [dx, dy] = g.building.door.px; doors.push(CS.crop(it, dx - 70, dy - 84, 140, 100, it.label + ' door')); } }
  const lodge = items.find(i => i.label === 'Lodge'), lg = side('CmbResort_Lodge'), df = lg.fronts[0].cornersPx, dining = CS.crop(lodge, df[0][0], df[2][1] - 6, 180, df[0][1] - df[2][1] + 12, 'Lodge dining front, its west doors');
  const small = items.filter(i => i.w <= 120 && i.h <= 170 && i.label !== 'GateSign'), gate = items.find(i => i.label === 'GateSign');
  const frames = []; for (const m of man.modules) { const sh = CS.item(m.file, CS.readPng(path.join(ART, m.file))); for (const f of m.frames.filter(q => q.dir === 4 || q.dir === 3)) { const [x, y, w, h] = [f.rect[0], sh.h - f.rect[1] - f.rect[3], f.rect[2], f.rect[3]]; frames.push(CS.crop(sh, x, y, w, h, f.sprite.replace('CmbResort_', ''))); } }
  const w00 = side('CmbResort_Walk_00'), w01 = pic('CmbResort_Walk_01'), w10 = items.find(i => i.label === 'Walk_10'), joint01 = CS.crop(w01, 0, 0, 140, w01.h, 'Walk_01 west end (its joint with Walk_02)'), end11 = pic('CmbResort_Walk_11'), endB = CS.crop(end11, 0, end11.h - 80, 140, 80, 'Walk_11 end and its step');
  const steps = items.find(i => i.label === 'BankSteps'), stepsTop = CS.crop(steps, 0, 0, steps.w, 140, 'BankSteps top flight'), nmcFront = CS.crop(nmc, nmc.w / 2 - 70, nmc.h - 110, 140, 104, nmc.label + ' front');
  void w00; void w10;
  saveCv('groupB_resort_4x.png', CS.sheet(FONT, [nmcFront, ...signs, dining, ...doors, gate, ...small, ...frames, joint01, endB, stepsTop].map(s => CS.scale(s, 4)), 2800, 2));
  const wr = walkReview(man, 118, 200, -130, -56); save('groupB_walk_review.png', wr.w, wr.h, wr.px); }

if (require.main === module) run();
module.exports = { run };
