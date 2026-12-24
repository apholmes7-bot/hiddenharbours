'use strict';
/* contact-sheet.cjs: every picture of this kit at 1 px = 1 px, on mid-green (left panel) and mid-grey (right panel). Node 18+, built-ins
   only.   node docs/art/rigs/nmc-work-vehicles-kit/review/contact-sheet.cjs
   Reads the pictures the bake wrote (reference/vehicles/, reference/pallet/) and writes review/contact-sheet.png. Rows, top to bottom:
          a label: WORK VEHICLES - REFERENCE ONLY - NOT GAME SPRITES
     1-8  the minivan (maroon, teal), the sport utility (green, white), the tractor (orange, red), the forklift (yellow, red), each
          facing N, E, S, W left to right
          a label: PALLET 48 X 40 IN - REFERENCE ONLY
     9-10 the pallet (pine, weathered), facing N, E, S, W
   Day only (14:00, the bake's sky): nothing on these bodies is lit, so there is no night picture. The labels are a 3 x 5 review font,
   not game lettering. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..'), H = require(KIT + '/lib/host.cjs'), BK = require(KIT + '/bake.cjs');
const BG = { green: [111, 138, 90], grey: [128, 128, 128] }, GAP = 8, PAD = 12, INK = [240, 240, 234];
// the review font: 5 rows a glyph, # inked
const FONT = { A: '.#.|#.#|###|#.#|#.#', B: '##.|#.#|##.|#.#|##.', C: '.##|#..|#..|#..|.##', D: '##.|#.#|#.#|#.#|##.', E: '###|#..|##.|#..|###',
  F: '###|#..|##.|#..|#..', G: '.##|#..|#.#|#.#|.##', H: '#.#|#.#|###|#.#|#.#', I: '###|.#.|.#.|.#.|###', K: '#.#|#.#|##.|#.#|#.#', L: '#..|#..|#..|#..|###',
  M: '#...#|##.##|#.#.#|#...#|#...#', N: '#..#|##.#|#.##|#..#|#..#', O: '.#.|#.#|#.#|#.#|.#.', P: '##.|#.#|##.|#..|#..', R: '##.|#.#|##.|#.#|#.#',
  S: '.##|#..|.#.|..#|##.', T: '###|.#.|.#.|.#.|.#.', U: '#.#|#.#|#.#|#.#|###', V: '#.#|#.#|#.#|#.#|.#.', W: '#...#|#...#|#.#.#|##.##|#...#', X: '#.#|#.#|.#.|#.#|#.#',
  Y: '#.#|#.#|.#.|.#.|.#.', 0: '###|#.#|#.#|#.#|###', 4: '#.#|#.#|###|..#|..#', 8: '###|#.#|###|#.#|###', '-': '...|...|###|...|...', ' ': '..|..|..|..|..' };
function label(text) { const g = [...text].map(c => FONT[c].split('|')), w = g.reduce((a, r) => a + r[0].length + 1, -1), h = 5, rgba = new Uint8Array(w * h * 4); let x0 = 0;
  for (const r of g) { for (let y = 0; y < h; y++) for (let x = 0; x < r[y].length; x++) if (r[y][x] === '#') rgba.set([...INK, 255], (y * w + x0 + x) * 4); x0 += r[0].length + 1; }
  return { w, h, rgba }; }
function sheet(root) {
  const VD = JSON.parse(fs.readFileSync(path.join(root, BK.VDATA), 'utf8')), pic = (dir, s) => H.unpng(fs.readFileSync(path.join(root, dir, s.file))), rows = [];
  rows.push([label('WORK VEHICLES - REFERENCE ONLY - NOT GAME SPRITES')]);
  for (const v of VD.vehicles) for (const pt of v.paints) rows.push(pt.pictures.map(s => pic(BK.REF, s)));
  rows.push([label('PALLET 48 X 40 IN - REFERENCE ONLY')]);
  for (const pt of VD.pallet.paints) rows.push(pt.pictures.map(s => pic(BK.PREF, s)));
  const rowW = rows.map(r => r.reduce((a, s) => a + s.w, 0) + GAP * (r.length - 1)), rowH = rows.map(r => Math.max(...r.map(s => s.h)));
  const pw = Math.max(...rowW) + 2 * PAD, ph = rowH.reduce((a, b) => a + b, 0) + GAP * (rows.length - 1) + 2 * PAD, W = 2 * pw, Hh = ph, out = new Uint8Array(W * Hh * 4);
  ['green', 'grey'].forEach((bg, b) => { const c = BG[bg];
    for (let y = 0; y < Hh; y++) for (let x = 0; x < pw; x++) { const i = (y * W + x + b * pw) * 4; out[i] = c[0]; out[i + 1] = c[1]; out[i + 2] = c[2]; out[i + 3] = 255; }
    let y0 = PAD; rows.forEach((r, n) => { let x0 = b * pw + PAD;
      for (const s of r) { const oy = y0 + rowH[n] - s.h;
        for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const si = (y * s.w + x) * 4; if (!s.rgba[si + 3]) continue; out.set(s.rgba.subarray(si, si + 4), ((oy + y) * W + x0 + x) * 4); }
        x0 += s.w + GAP; }
      y0 += rowH[n] + GAP; }); });
  return { w: W, h: Hh, rgba: out }; }
if (require.main === module) { const s = sheet(H.ROOT), f = path.join(__dirname, 'contact-sheet.png'); fs.writeFileSync(f, H.png(s.w, s.h, s.rgba)); console.log('WROTE ' + f + '  ' + s.w + 'x' + s.h); }
module.exports = { sheet };
