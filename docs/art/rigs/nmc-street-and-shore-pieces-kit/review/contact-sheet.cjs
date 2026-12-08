'use strict';
/* contact-sheet.cjs: every piece of this kit at 1 px = 1 px, on mid-green (left panel) and mid-grey (right panel), by day and by night.
   Node 18+, built-ins only.   node docs/art/rigs/nmc-street-and-shore-pieces-kit/review/contact-sheet.cjs
   Writes review/contact-sheet.png: the day sheet on top, the night sheet under it (a dark rule between). Each sheet's rows, top to bottom:
            a label: VEHICLES - REFERENCE ONLY - NOT GAME SPRITES
     1-10   the vehicles (pickup crew red, silver; pickup work white, green; van white, blue; sedan tan, teal; crossover copper, silver),
            each facing N, E, S, W left to right: reference pictures (reference/vehicles/ and vehicles.data.json), not game sprites
            a label: BOATS AND BLUFF - GAME SPRITES
     11-14  the boats (aluminium skiff moored, hauled; work skiff moored, hauled), each facing N, E, S, W (the buff dory and the
            plank skiff are held out of the game, bake.cjs HELD, so they are not shown)
     15     the bluff: rocks A B C D E and the stair face
   Day is the bake's sky (14:00); night is 22:30, cloud 0.05, need 1 (the pieces' own night render: nothing is lit). The sheets are
   previews: the sprites and the vehicle pictures are the bake's. The labels are a 3 x 5 review font, not game lettering. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..'), H = require(KIT + '/lib/host.cjs'), BK = require(KIT + '/bake.cjs');
const BG = { green: [111, 138, 90], grey: [128, 128, 128] }, GAP = 8, PAD = 12, INK = [240, 240, 234];
// the review font: 5 rows a glyph, # inked
const FONT = { A: '.#.|#.#|###|#.#|#.#', B: '##.|#.#|##.|#.#|##.', C: '.##|#..|#..|#..|.##', D: '##.|#.#|#.#|#.#|##.', E: '###|#..|##.|#..|###',
  F: '###|#..|##.|#..|#..', G: '.##|#..|#.#|#.#|.##', H: '#.#|#.#|###|#.#|#.#', I: '###|.#.|.#.|.#.|###', L: '#..|#..|#..|#..|###',
  M: '#...#|##.##|#.#.#|#...#|#...#', N: '#..#|##.#|#.##|#..#|#..#', O: '.#.|#.#|#.#|#.#|.#.', P: '##.|#.#|##.|#..|#..', R: '##.|#.#|##.|#.#|#.#',
  S: '.##|#..|.#.|..#|##.', T: '###|.#.|.#.|.#.|.#.', U: '#.#|#.#|#.#|#.#|###', V: '#.#|#.#|#.#|#.#|.#.', Y: '#.#|#.#|.#.|.#.|.#.', '-': '...|...|###|...|...', ' ': '..|..|..|..|..' };
function label(text) { const g = [...text].map(c => FONT[c].split('|')), w = g.reduce((a, r) => a + r[0].length + 1, -1), h = 5, rgba = new Uint8Array(w * h * 4); let x0 = 0;
  for (const r of g) { for (let y = 0; y < h; y++) for (let x = 0; x < r[y].length; x++) if (r[y][x] === '#') rgba.set([...INK, 255], (y * w + x0 + x) * 4); x0 += r[0].length + 1; }
  return { w, h, rgba }; }
function sheet(ctx, night) {
  const P = BK.plan(ctx), rows = [];
  rows.push([label('VEHICLES - REFERENCE ONLY - NOT GAME SPRITES')]);
  for (const p of P.filter(q => q.group === 'Vehicles')) rows.push(p.facings.map(f => BK.shot(ctx, p, BK.FACE[f], night)));
  rows.push([label('BOATS AND BLUFF - GAME SPRITES')]);
  for (const p of P.filter(q => q.group === 'Boats')) rows.push(p.facings.map(f => BK.shot(ctx, p, BK.FACE[f], night)));
  rows.push(P.filter(q => q.group === 'Bluff').map(p => BK.shot(ctx, p, BK.FACE[p.facings[0]], night)));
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
if (require.main === module) { const ctx = H.load(), d = sheet(ctx, false), n = sheet(ctx, true), RULE = 6, W = Math.max(d.w, n.w), Hh = d.h + RULE + n.h, o = new Uint8Array(W * Hh * 4);
  for (let i = 0; i < W * Hh; i++) { o[i * 4] = 40; o[i * 4 + 1] = 40; o[i * 4 + 2] = 44; o[i * 4 + 3] = 255; }
  [[d, 0], [n, d.h + RULE]].forEach(([s, y0]) => { for (let y = 0; y < s.h; y++) o.set(s.rgba.subarray(y * s.w * 4, (y + 1) * s.w * 4), ((y + y0) * W) * 4); });
  const f = path.join(__dirname, 'contact-sheet.png'); fs.writeFileSync(f, H.png(W, Hh, o)); console.log('WROTE ' + f + '  ' + W + 'x' + Hh); }
module.exports = { sheet };
