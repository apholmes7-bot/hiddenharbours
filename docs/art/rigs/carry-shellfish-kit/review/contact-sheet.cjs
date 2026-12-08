'use strict';
/* contact-sheet.cjs: every picture of the carry and shellfish kit, enlarged x3 with no smoothing, for review.
     node docs/art/rigs/carry-shellfish-kit/review/contact-sheet.cjs   -> docs/art/rigs/carry-shellfish-kit/review/contact-sheet.png
   Node 18+, built-ins only. Reads the committed pictures (not a fresh render), so the sheet shows what the game gets.
   The containers stand on the ground (wharf gravel, #8b8272) and on a deck (the dory's deck plank, doryIsoRig.js PINE step 3,
   #937d60): the same pictures on both. A small light cross marks the pivot (the ground point) and two magenta crosses the
   grips, on the first picture of each group only, so the art is seen clean everywhere else. The beds lie on wet red sandstone
   (#784a3a, the rock kit's sandstone at its wet tide), each piece alone, then three by two of one state (variants a b c over
   c a b), then a field of mixed states, so the joins can be looked at. Day only: nothing carries a light. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..');
const P = require(path.join(KIT, 'lib/plan.cjs')), PNG = require(path.join(KIT, 'lib/png.cjs')), B = require(path.join(KIT, 'bake.cjs'));
const S = 3, PAD = 12, LABEL = 2;
const GROUNDS = [['ON THE GROUND (WHARF GRAVEL)', '#8b8272'], ['ON A DECK (DORY DECK PLANK)', '#937d60']];
const ROCK = '#784a3a';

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
  // a picture at x S; transparent pixels show `under` when given (the beds' rock), else the band's ground
  const blit = (x, y, im, under) => { const u = under ? rgbOf(under) : null; for (let j = 0; j < im.h; j++) for (let i = 0; i < im.w; i++) { const s = (j * im.w + i) * 4; const c = im.rgba[s + 3] ? [im.rgba[s], im.rgba[s + 1], im.rgba[s + 2]] : u; if (!c) continue; for (let b = 0; b < S; b++) for (let a = 0; a < S; a++) { const o = ((y + j * S + b) * W + x + i * S + a) * 4; px[o] = c[0]; px[o + 1] = c[1]; px[o + 2] = c[2]; px[o + 3] = 255; } } };
  const cross = (cx, cy, hex) => { fill(cx - 3, cy - 1, 7, 2, hex); fill(cx - 1, cy - 3, 2, 7, hex); };
  return { W, H, px, fill, text, blit, cross };
}

function main() {
  const ctx = P.load(), plan = P.plan(ctx), SB = ctx.ShellfishBeds, pics = new Map();
  for (const p of plan.pictures) { const im = PNG.decode(fs.readFileSync(path.join(P.ROOT, p.folder, p.name + '.png'))), r = p.draw(); im.px = r.px; im.py = r.py; pics.set(p.name, Object.assign({}, p, { im })); }
  const carry = plan.pieces.filter((p) => p.kind === 'carry'), beds = plan.pieces.filter((p) => p.kind === 'bed');
  const GAP = 3 * S, cellW = 38 * S, groupW = 8 * cellW + 4 * GAP, rowH = 40 * S + 10 * LABEL;
  const carryW = 3 * groupW + 2 * PAD, layoutW = 3 * (3 * 64 * S + 6 * GAP) + 2 * PAD;
  const W = Math.max(carryW, layoutW), bandH = carry.length * rowH + 2 * PAD + 10 * LABEL;
  const bedRowsH = beds.length * (40 * S + 2 * 80 * S + 3 * 10 * LABEL + 4 * GAP) + 2 * PAD + 10 * LABEL;
  const top = 12 * LABEL, sh = sheet(W, top + GROUNDS.length * bandH + bedRowsH);
  sh.fill(0, 0, sh.W, sh.H, '#2b2f33');
  sh.text(PAD, 3 * LABEL, 'CARRY AND SHELLFISH KIT - 32 PX/M, SHOWN x3, DAY ONLY - LIGHT CROSS = PIVOT, MAGENTA = GRIPS (FIRST OF EACH GROUP) - DIAGONAL FACINGS STEP 2:1', '#e8e4da');
  GROUNDS.forEach(([name, hex], gi) => {
    const y0 = top + gi * bandH; sh.fill(0, y0, sh.W, bandH - 4, hex);
    let x = sh.text(PAD, y0 + PAD, name + ' ' + hex + ' - THE SAME PICTURES ON BOTH', '#15181b');
    sh.fill(x + 40, y0 + PAD + 2, 32 * S, 2 * LABEL, '#15181b'); sh.text(x + 48 + 32 * S, y0 + PAD, '1 M', '#15181b');
    carry.forEach((piece, ri) => {
      const y = y0 + PAD + 10 * LABEL + ri * rowH;
      piece.states.forEach((st, si) => {
        const gx = PAD + si * groupW, w8 = piece.weight, kg = w8.emptyKg + (w8.fullKg - w8.emptyKg) * { empty: 0, part: w8.partFill, full: 1 }[st];
        sh.text(gx, y, piece.label + ' ' + st + ' ' + (Math.round(kg * 10) / 10) + ' KG, RIG DIR 0-7', '#15181b');
        piece.pictures.filter((p) => p.state === st).forEach((p, i) => {
          const im = pics.get(p.name).im, bx = gx + i * cellW + (cellW - im.w * S) / 2 | 0, foot = y + 8 * LABEL + 32 * S, by = foot - im.py * S;
          sh.blit(bx, by, im);
          if (i === 0) {
            sh.cross(bx + im.px * S, by + im.py * S, '#e8e4da');
            for (const g of ['gripL', 'gripR']) { const [gxp, gyp] = B.pointPx(piece.grips[g], p.dir, im); sh.cross(bx + Math.round(gxp * S), by + Math.round(gyp * S), '#ff3bd4'); }
          }
        });
      });
    });
  });
  // the beds
  let y = top + GROUNDS.length * bandH; sh.fill(0, y, sh.W, bedRowsH, '#5a5f63');
  sh.text(PAD, y + PAD, 'SHELLFISH BEDS ON WET RED SANDSTONE ' + ROCK + ' (TRANSPARENT WHERE THE ROCK IS BARE) - EACH PIECE 64 x 40 PX = 2.00 x 1.94 M', '#e8e4da');
  y += PAD + 10 * LABEL;
  for (const piece of beds) {
    const k = piece.shell;
    let x = PAD;
    for (const st of SB.STATES) for (const v of SB.VARIANTS) {
      sh.text(x, y, piece.label + ' ' + st + ' ' + v, '#e8e4da');
      sh.blit(x, y + 8 * LABEL, pics.get(piece.stem + '_' + st[0].toUpperCase() + st.slice(1) + '_' + v.toUpperCase()).im, ROCK); x += 64 * S + GAP;
    }
    y += 40 * S + 10 * LABEL + GAP; x = PAD;
    const layout = (st) => [[{ state: st, variant: 'a' }, { state: st, variant: 'b' }, { state: st, variant: 'c' }], [{ state: st, variant: 'c' }, { state: st, variant: 'a' }, { state: st, variant: 'b' }]];
    for (const st of SB.STATES) {
      sh.text(x, y, piece.label + ' ' + st + ', 3 x 2: A B C / C A B', '#e8e4da');
      sh.blit(x, y + 8 * LABEL, SB.renderLayout(k, layout(st)), ROCK); x += 3 * 64 * S + 6 * GAP;
    }
    y += 80 * S + 10 * LABEL + GAP; x = PAD;
    const mixed = [[{ state: 'full', variant: 'a' }, { state: 'full', variant: 'b' }, { state: 'part', variant: 'c' }, { state: 'part', variant: 'a' }, { state: 'bare', variant: 'b' }, { state: 'bare', variant: 'c' }],
      [{ state: 'full', variant: 'c' }, { state: 'part', variant: 'b' }, { state: 'part', variant: 'c' }, { state: 'bare', variant: 'a' }, { state: 'bare', variant: 'b' }, { state: 'part', variant: 'a' }]];
    sh.text(x, y, piece.label + ' mixed field: full, part picked and bare side by side', '#e8e4da');
    sh.blit(x, y + 8 * LABEL, SB.renderLayout(k, mixed), ROCK);
    y += 80 * S + 10 * LABEL + 2 * GAP;
  }
  const out = path.join(KIT, 'review/contact-sheet.png');
  fs.writeFileSync(out, PNG.encode(sh.W, sh.H, sh.px));
  console.log('WROTE ' + path.relative(P.ROOT, out) + ' (' + sh.W + ' x ' + sh.H + ')');
}
main();
