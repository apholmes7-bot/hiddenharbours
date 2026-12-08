'use strict';
/* contact-sheet.cjs: every picture of the deck-catch kit on three grounds, enlarged x4 with no smoothing, for review.
     node docs/art/rigs/deck-catch-kit/review/contact-sheet.cjs   -> docs/art/rigs/deck-catch-kit/review/contact-sheet.png
   Node 18+, built-ins only. Reads the committed pictures (not a fresh render), so the sheet shows what the game gets.
   Grounds: mid-green (#6a8f4e), mid-grey (#808080) and the dory's deck plank (doryIsoRig.js PINE step 3, #937d60).
   Day only: nothing in the kit carries a light, so there is no night picture to show. Each band has a 1 m bar at the same
   x4 (128 px on the sheet = 32 px in the game) and a small cross on every picture's pivot (its ground point) in the
   left-most copy of each group only, so the art itself is seen clean everywhere else. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..');
const P = require(path.join(KIT, 'lib/plan.cjs')), PNG = require(path.join(KIT, 'lib/png.cjs'));
const S = 4, PAD = 10, LABEL = 2;
const GROUNDS = [['MID GREEN', '#6a8f4e'], ['MID GREY', '#808080'], ['DORY DECK PLANK', '#937d60']];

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
  const text = (x, y, s, hex, k) => { k = k || LABEL; for (const ch of String(s).toUpperCase().replace(/X(?=\d)/g, 'x')) { const g = FONT[ch] || FONT[' ']; for (let j = 0; j < 5; j++) for (let i = 0; i < 3; i++) if (g[j * 3 + i] === '1') fill(x + i * k, y + j * k, k, k, hex); x += 4 * k; } return x; };
  const blit = (x, y, im) => { for (let j = 0; j < im.h; j++) for (let i = 0; i < im.w; i++) { const s = (j * im.w + i) * 4; if (!im.rgba[s + 3]) continue; for (let b = 0; b < S; b++) for (let a = 0; a < S; a++) { const o = ((y + j * S + b) * W + x + i * S + a) * 4; px[o] = im.rgba[s]; px[o + 1] = im.rgba[s + 1]; px[o + 2] = im.rgba[s + 2]; px[o + 3] = 255; } } };
  return { W, H, px, fill, text, blit };
}

function main() {
  const ctx = P.load(), plan = P.plan(ctx, { withHeld: true }), pics = new Map();
  for (const p of plan.pictures) { const f = path.join(P.ROOT, p.folder, p.name + '.png'), r = p.draw(), im = fs.existsSync(f) ? PNG.decode(fs.readFileSync(f)) : r; im.px = r.px; im.py = r.py; pics.set(p.name, Object.assign({}, p, { im })); }   // a held piece (plan.cjs HOLD) has no file: its drawing
  const byPiece = (key, filter) => plan.pieces.find((q) => q.key === key).pictures.filter(filter || (() => true)).map((p) => pics.get(p.name));
  // the rows of each band: [label, pictures]
  const rows = [
    [['LOBSTER (0.32 M) N NE E SE S SW W NW', byPiece('lobster')], ['BANDED', byPiece('lobster_banded')],
      ['HELD L R, BANDED L R, NO HAND L R x2', [...byPiece('lobster_held'), ...byPiece('lobster_held_banded'), ...byPiece('lobster_held_bare'), ...byPiece('lobster_held_bare_banded')]],
      ['ROCK CRAB (0.13 M) N E S W', byPiece('rock_crab')], ['GREEN CRAB (0.08 M)', byPiece('green_crab')]],
    [['CRATE EMPTY: RIG DIR 0-7 (SHOW FACE N NW W SW S SE E NE)', byPiece('lobster_crate', (p) => p.state === 'empty')], ['CRATE HALF', byPiece('lobster_crate', (p) => p.state === 'half')]],
    [['CRATE FULL', byPiece('lobster_crate', (p) => p.state === 'full')], ['TWO HIGH (FULL)', byPiece('lobster_crate_stack')]],
    [['LOBSTER POT EMPTY: RIG DIR 0-7', byPiece('lobster_pot', (p) => p.state === 'empty')], ['LOBSTER POT WITH CATCH', byPiece('lobster_pot', (p) => p.state === 'catch')]],
    [['POT BUOY MARKS: ' + Object.keys(ctx.BuoyMarks.SCHEMES).join(' '), byPiece('buoy_marks')]],
  ];
  const GAP = 4 * S, cellW = (g) => Math.max(...g.map((p) => p.im.w)) * S + GAP;
  const rowSize = (row) => { let w = 0, h = 0; for (const [label, g] of row) { w += Math.max(g.length * cellW(g), label.length * 4 * LABEL) + 3 * GAP; h = Math.max(h, Math.max(...g.map((p) => p.im.h)) * S); } return [w, h + 8 * LABEL + GAP]; };
  const sizes = rows.map(rowSize), bandW = Math.max(...sizes.map((s) => s[0])) + 2 * PAD, bandH = sizes.reduce((a, s) => a + s[1], 0) + 2 * PAD + 14 * LABEL + 6 * S;
  const top = 12 * LABEL, sh = sheet(bandW, top + GROUNDS.length * bandH);
  sh.fill(0, 0, sh.W, sh.H, '#2b2f33');
  sh.text(PAD, 3 * LABEL, 'DECK CATCH KIT  -  32 PX/M, SHOWN x4, DAY ONLY (NOTHING CARRIES A LIGHT)  -  CROSS = PIVOT (GROUND POINT), FIRST OF EACH GROUP  -  DIAGONAL FACINGS STEP 2:1', '#e8e4da');
  GROUNDS.forEach(([name, hex], gi) => {
    const y0 = top + gi * bandH; sh.fill(0, y0, sh.W, bandH - 4, hex);
    sh.text(PAD, y0 + PAD, name + ' ' + hex, '#15181b');
    sh.fill(PAD + 260 * LABEL / 2 + 200, y0 + PAD + 2, 32 * S, 2 * LABEL, '#15181b'); sh.text(PAD + 260 * LABEL / 2 + 200 + 32 * S + 8, y0 + PAD, '1 M', '#15181b');
    let y = y0 + PAD + 10 * LABEL + 6 * S;
    rows.forEach((row, ri) => {
      let x = PAD; const rh = sizes[ri][1] - 8 * LABEL - GAP;
      for (const [label, g] of row) {
        sh.text(x, y, label, '#15181b');
        const cw = cellW(g);
        g.forEach((p, i) => {
          const im = p.im, bx = x + i * cw, by = y + 8 * LABEL + (rh - im.h * S);   // bottoms aligned on the row's foot line
          sh.blit(bx, by, im);
          if (i === 0) { const cx = bx + im.px * S, cy = by + im.py * S; sh.fill(cx - 3, cy - 1, 7, 2, '#e8e4da'); sh.fill(cx - 1, cy - 3, 2, 7, '#e8e4da'); }
        });
        x += Math.max(g.length * cw, label.length * 4 * LABEL) + 3 * GAP;
      }
      y += sizes[ri][1];
    });
  });
  const out = path.join(KIT, 'review/contact-sheet.png');
  fs.writeFileSync(out, PNG.encode(sh.W, sh.H, sh.px));
  console.log('WROTE ' + path.relative(P.ROOT, out) + ' (' + sh.W + ' x ' + sh.H + ')');
}
main();
