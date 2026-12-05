'use strict';
/* contact-sheet.cjs: review sheets for the Cumberland golf course (Group C), so the look can be judged without Unity.
     node docs/art/rigs/cmb-course-kit/contact-sheet.cjs [outDir]          (default: review/ beside this script)
   Node 18+, built-ins only. The resort's sheets (cmb-resort-kit/contact-sheet.cjs), for the course: it reads back the baked pictures
   (what ships, not a fresh draw), beside one Nine Mile Creek building (Shore/NmcShore_gardenCape, its day and night pictures), and
   writes, each in four bands (day on mid-grey, day on mid-green, night on mid-grey, night on mid-green):
     groupC_course_1x.png    every course sprite (Course/), labelled, 1x: the clubhouse, the cart shed, the bridges, the carts at their
                             four facings, the tee, hole and green pieces, the lamps, the gate sign, and the three bunker lip sheets
     groupC_course_4x.png    at 4x nearest-neighbour: the clubhouse by its two boards and its doors, the small pieces whole, the carts at
                             four facings, a hole board and a flag, one lip piece of each radius
   and one plain picture, not banded:
     groupC_bunker_review.png  each radius's eight lip pieces laid at one point, on the painted sand and the mown turf, as the game lays
                             them: the ring closes (for review only; this is not a scene and places nothing)
   Night: the day picture darkened by the Nine Mile Creek contact sheets' night tint, the night picture (_glow) drawn over it. */
const fs = require('fs'), path = require('path'), H = require('../nmc-shore-kit/lib/host.cjs'), CS = require('../cmb-marina-kit/contact-sheet.cjs'), BK = require('./bake.cjs');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..'), OUT = path.resolve(process.argv[2] || path.join(KIT, 'review'));
const ART = path.join(ROOT, BK.ART), NMC = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Shore'), NMC_HOUSE = 'NmcShore_gardenCape';
const SE = Math.sin(40 * Math.PI / 180), TURF = [65, 84, 48], SAND = [201, 171, 128];   // Art/Terrain Lawn and Sand, their common tones
const save = (name, w, h, px) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(w, h, px)); console.log('WROTE ' + path.relative(ROOT, f) + ' ' + w + 'x' + h); };
const saveCv = (name, cv) => save(name, cv.w, cv.h, cv.px);

/* the bunkers: each radius's eight pieces at one point, over a flat disc of sand on turf (the ground paint's job in the game), side by side */
function bunkerReview(man) { const cells = man.bunkerLips.map(L => { const im = CS.readPng(path.join(ART, L.file)), R = L.radiusM + 1.2, w = Math.round(2 * R * 32) + 8, h = Math.round(2 * R * SE * 32) + 8, cx = w / 2, cy = h / 2;
    const px = new Uint8Array(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const dx = (x + 0.5 - cx) / 32, dy = (y + 0.5 - cy) / (SE * 32), c = Math.hypot(dx, dy) <= L.radiusM ? SAND : TURF, b = (y * w + x) * 4; px[b] = c[0]; px[b + 1] = c[1]; px[b + 2] = c[2]; px[b + 3] = 255; }
    // the north pieces first: the near (south) lip draws over the far
    for (const fr of L.frames.slice().sort((a, b) => (a.oct < 4 ? 0 : 1) - (b.oct < 4 ? 0 : 1))) { const [x0, , fw, fh] = fr.rect, y0 = im.h - fh, ox = Math.round(cx - fr.pivotPx[0]), oy = Math.round(cy - fr.pivotPx[1]);
      for (let y = 0; y < fh; y++) for (let x = 0; x < fw; x++) { const a = ((y0 + y) * im.w + x0 + x) * 4, X = ox + x, Y = oy + y; if (!im.rgba[a + 3] || X < 0 || Y < 0 || X >= w || Y >= h) continue; const b = (Y * w + X) * 4; px[b] = im.rgba[a]; px[b + 1] = im.rgba[a + 1]; px[b + 2] = im.rgba[a + 2]; } }
    return { w, h, px }; });
  const W = cells.reduce((s, c) => s + c.w + 8, 8), Hh = Math.max(...cells.map(c => c.h)) + 16, px = new Uint8Array(W * Hh * 4); for (let i = 0; i < px.length; i += 4) { px[i] = px[i + 1] = px[i + 2] = 128; px[i + 3] = 255; }
  let X = 8; for (const c of cells) { for (let y = 0; y < c.h; y++) px.set(c.px.subarray(y * c.w * 4, (y + 1) * c.w * 4), ((8 + y) * W + X) * 4); X += c.w + 8; }
  return { w: W, h: Hh, px }; }

function run() { fs.mkdirSync(OUT, { recursive: true }); const FONT = BK.load().NmcStores.FONT, opt = (f) => fs.existsSync(f) ? CS.readPng(f) : null;
  const man = JSON.parse(fs.readFileSync(path.join(ART, 'cmbCourse.today.json'), 'utf8')), side = (n) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', n + '.gameplay.json'), 'utf8'));
  const nmc = CS.item('NMC ' + NMC_HOUSE.replace('NmcShore_', ''), CS.readPng(path.join(NMC, NMC_HOUSE + '.png')), opt(path.join(NMC, NMC_HOUSE + '_night.png')));
  const pic = (n) => CS.item(n.replace('CmbCourse_', ''), CS.readPng(path.join(ART, n + '.png')), opt(path.join(ART, n + '_glow.png')));
  const names = man.sprites.map(s => s.name), items = names.map(pic);
  const lipSheets = man.bunkerLips.map(L => CS.item(L.file.replace('CmbCourse_', '').replace('.png', '') + ' (pieces ' + L.frames.map(f => f.oct).join(' ') + ')', CS.readPng(path.join(ART, L.file))));
  const big = items.filter(i => i.w > 600), rest = items.filter(i => i.w <= 600).sort((a, b) => b.h - a.h);
  saveCv('groupC_course_1x.png', CS.sheet(FONT, [nmc, ...big, ...rest, ...lipSheets], 2400, 1));
  // at 4x: the clubhouse by its boards and its doors (whole it would make a sheet 4,400 px wide), the rest whole, one lip piece a radius
  const signs = [], doors = [];
  for (const n of names) { const g = side(n), it = items.find(i => i.label === n.replace('CmbCourse_', '')); if (!it || !/Clubhouse|GateSign/.test(n)) continue;
    for (const b of g.boards || []) { if (!b.cornersPx || b.seen === false) continue; const xs = b.cornersPx.map(p => p[0]), ys = b.cornersPx.map(p => p[1]), x0 = Math.min(...xs) - 10, y0 = Math.min(...ys) - 26;
      signs.push(CS.crop(it, x0, y0, Math.max(...xs) + 10 - x0, Math.max(...ys) + 10 - y0, it.label + ' ' + (b.words || ('blank: ' + b.waitingFor)))); }
    // the doors in the front the camera sees (the deck's glass doors are in the east wall, edge on at facing 4)
    const enter = (g.stations || []).filter(s => s.verb === 'enter' && s.px), front = Math.min(...enter.map(s => s.at[1]));
    for (const s of enter.filter(q => q.at[1] === front)) { const [dx, dy] = s.px; doors.push(CS.crop(it, dx - 70, dy - 84, 140, 100, it.label + ' ' + s.id)); } }
  const club = items.find(i => i.label === 'Clubhouse'), deck = CS.crop(club, club.w - 250, club.h - 250, 250, 250, 'Clubhouse deck and its steps');
  const small = items.filter(i => i.label !== 'Clubhouse' && i.label !== 'CartShed' && !/^HoleSign_[2-5]$|^GreenFlag_(2|3|4|18)$/.test(i.label)).sort((a, b) => b.h - a.h);
  const lipPieces = man.bunkerLips.map(L => { const sh = CS.item(L.file, CS.readPng(path.join(ART, L.file))), fr = L.frames.find(f => f.oct === 5), [x, , w, h] = fr.rect; return CS.crop(sh, x, sh.h - h, w, h, fr.sprite.replace('CmbCourse_', '')); });
  const shed = items.find(i => i.label === 'CartShed'), shedFront = CS.crop(shed, 0, shed.h - 140, shed.w, 140, 'CartShed front (facing 6)'), nmcFront = CS.crop(nmc, nmc.w / 2 - 70, nmc.h - 110, 140, 104, nmc.label + ' front');
  saveCv('groupC_course_4x.png', CS.sheet(FONT, [nmcFront, ...signs, ...doors, deck, shedFront, ...small, ...lipPieces].map(s => CS.scale(s, 4)), 2800, 2));
  const br = bunkerReview(man); save('groupC_bunker_review.png', br.w, br.h, br.px); }

if (require.main === module) run();
module.exports = { run };
