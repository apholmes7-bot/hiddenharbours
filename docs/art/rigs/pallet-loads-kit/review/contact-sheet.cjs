'use strict';
/* contact-sheet.cjs: every picture of the pallet loads kit, enlarged x3 with no smoothing, for review.
     node docs/art/rigs/pallet-loads-kit/review/contact-sheet.cjs   -> docs/art/rigs/pallet-loads-kit/review/contact-sheet.png
   Node 18+, built-ins only. Reads the committed pictures (not a fresh render), so the sheet shows what the game gets. One row
   per piece and state, rig dir 0 to 7 (the pallet heading N, NW, W, SW, S, SE, E, NE), on wharf gravel (#8b8272). On the
   first picture of each row a small light cross marks the pivot (the ground under the middle of the pallet) and magenta
   crosses the mouths of the two fork pockets that face the camera; everywhere else the art is seen clean. Day only. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..');
const P = require(path.join(KIT, 'lib/plan.cjs')), PNG = require(path.join(KIT, 'lib/png.cjs')), B = require(path.join(KIT, 'bake.cjs'));
const S = 3, PAD = 12, LABEL = 2;
const GROUND = '#8b8272';

// a 3 x 5 pixel font for the labels
const FONT = {
  A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100',
  G: '011100101101011', H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111',
  M: '101111111101101', N: '110101101101101', O: '010101101101010', P: '110101110100100', Q: '010101101110011', R: '110101110101101',
  S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101', X: '101101010101101',
  Y: '101101010010010', Z: '111001010100111', 0: '111101101101111', 1: '010110010010111', 2: '110001010100111', 3: '110001010001110',
  4: '101101111001001', 5: '111100110001110', 6: '011100111101111', 7: '111001010010010', 8: '111101111101111', 9: '111101111001110',
  ' ': '000000000000000', '.': '000000000000010', ',': '000000000010100', '-': '000000111000000', '/': '001001010100100', '(': '010100100100010',
  ')': '010001001001010', ':': '000010000010000', 'x': '000101010101000', '=': '000111000111000', '+': '000010111010000',
};
const rgbOf = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)];

function sheet(W, H) {
  const px = new Uint8Array(W * H * 4);
  const fill = (x, y, w, h, hex) => { const [r, g, b] = rgbOf(hex); for (let j = Math.max(0, y); j < Math.min(H, y + h); j++) for (let i = Math.max(0, x); i < Math.min(W, x + w); i++) { const o = (j * W + i) * 4; px[o] = r; px[o + 1] = g; px[o + 2] = b; px[o + 3] = 255; } };
  const text = (x, y, s, hex) => { for (const ch of String(s).toUpperCase().replace(/X(?=\d)/g, 'x')) { const g = FONT[ch] || FONT[' ']; for (let j = 0; j < 5; j++) for (let i = 0; i < 3; i++) if (g[j * 3 + i] === '1') fill(x + i * LABEL, y + j * LABEL, LABEL, LABEL, hex); x += 4 * LABEL; } return x; };
  const blit = (x, y, im) => { for (let j = 0; j < im.h; j++) for (let i = 0; i < im.w; i++) { const s = (j * im.w + i) * 4; if (!im.rgba[s + 3]) continue; for (let b = 0; b < S; b++) for (let a = 0; a < S; a++) { const o = ((y + j * S + b) * W + x + i * S + a) * 4; px[o] = im.rgba[s]; px[o + 1] = im.rgba[s + 1]; px[o + 2] = im.rgba[s + 2]; px[o + 3] = 255; } } };
  const cross = (cx, cy, hex) => { fill(cx - 3, cy - 1, 7, 2, hex); fill(cx - 1, cy - 3, 2, 7, hex); };
  return { W, H, px, fill, text, blit, cross };
}

function main() {
  const ctx = P.load(), plan = P.plan(ctx), PL = ctx.PalletLoads, pics = new Map();
  for (const p of plan.pictures) { const im = PNG.decode(fs.readFileSync(path.join(P.ROOT, p.folder, p.name + '.png'))), r = p.draw(); im.px = r.px; im.py = r.py; pics.set(p.name, im); }
  const all = [...pics.values()], above = Math.max(...all.map((im) => im.py)), below = Math.max(...all.map((im) => im.h - im.py)), cellW = Math.max(...all.map((im) => im.w)) + 4;
  const rows = []; for (const piece of plan.pieces) for (const st of piece.states) rows.push({ piece, st });
  const rowH = (above + below) * S + 10 * LABEL + 6, W = 8 * cellW * S + 2 * PAD, top = 12 * LABEL;
  const sh = sheet(W, top + rows.length * rowH + PAD);
  sh.fill(0, 0, sh.W, sh.H, GROUND);
  let x = sh.text(PAD, 3 * LABEL, 'PALLET LOADS ON PALLET.GMA (48 x 40 IN) - 32 PX/M, SHOWN x3, DAY ONLY - LIGHT CROSS = PIVOT, MAGENTA = FORK POCKETS SEEN (FIRST OF EACH ROW)', '#15181b');
  sh.fill(x + 24, 3 * LABEL + 2, 32 * S, 2 * LABEL, '#15181b'); sh.text(x + 32 + 32 * S, 3 * LABEL, '1 M', '#15181b');
  rows.forEach(({ piece, st }, ri) => {
    const side = JSON.parse(fs.readFileSync(path.join(P.ROOT, P.KIT_REL, 'gameplay', piece.key + '.gameplay.json'), 'utf8')), f = side.loads[st];
    const y = top + ri * rowH, goods = f.goods.map((g) => g.units + ' ' + g.good.replace('islandgood.', '')).join(', ');
    sh.text(PAD, y, piece.label + (piece.states.length > 1 ? ' ' + st : '') + ' - GROSS ' + f.grossKg.toFixed(0) + ' KG' + (goods ? ' (' + goods + ')' : '') +
      ' - LOAD ' + f.heightAboveDeckM + ' M ABOVE THE DECK - RIG DIR 0-7', '#15181b');
    piece.pictures.filter((p) => p.state === st).forEach((p, i) => {
      const im = pics.get(p.name), bx = PAD + (i * cellW + 2) * S + ((cellW - 4 - im.w) >> 1) * S, foot = y + 8 * LABEL + above * S, by = foot - im.py * S;
      sh.blit(bx, by, im);
      if (i === 0) {
        sh.cross(bx + im.px * S, by + im.py * S, '#e8e4da');
        for (const m of PL.pocketMouths().filter((q) => P.ENDS_SEEN(p.dir).includes(q.end))) { const [gx, gy] = B.pointPx(m.centre, p.dir, im); sh.cross(bx + Math.round(gx * S), by + Math.round(gy * S), '#ff3bd4'); }
      }
    });
  });
  const out = path.join(KIT, 'review/contact-sheet.png');
  fs.writeFileSync(out, PNG.encode(sh.W, sh.H, sh.px));
  console.log('WROTE ' + path.relative(P.ROOT, out) + ' (' + sh.W + ' x ' + sh.H + ')');
}
main();
