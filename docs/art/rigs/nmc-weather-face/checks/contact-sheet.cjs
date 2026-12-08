'use strict';
/* The weather face's review sheet, so the look can be judged without the editor. Node built-ins only.
     node docs/art/rigs/nmc-weather-face/checks/contact-sheet.cjs
   Draws each set-piece row from its committed sheet at the row's own facing, and the six ledge rocks from the committed
   rock sheets at each row's variant, mirror and tide, on mid grey and on the bluff's turf. Before this bake the five
   set pieces had no sprite, so the first band says so. */
const fs = require('node:fs'), path = require('node:path');
const R = require('./rows.cjs'), png = require('./png.cjs');
const OUT = path.resolve(__dirname, '../review'), ROCKS = 'Assets/_Project/Art/Sprites/Shore/RockPx';
const GAP = 8, SCALE = 2, LABEL_SCALE = 2, MID_GREY = [128, 128, 128], TURF = [104, 131, 58], INK = [240, 240, 232];
const font = require('../../fuel-stop/checks/write-today.cjs').ctx.FuelStop.FONT;

function canvas(w, h, fill) {
  const rgba = new Uint8Array(w * h * 4);
  for (let i = 0; i < w * h; i++) { rgba[i * 4] = fill[0]; rgba[i * 4 + 1] = fill[1]; rgba[i * 4 + 2] = fill[2]; rgba[i * 4 + 3] = 255; }
  return {w, h, rgba};
}
function rect(c, x0, y0, w, h, colour) {
  for (let y = Math.max(0, y0); y < Math.min(c.h, y0 + h); y++) for (let x = Math.max(0, x0); x < Math.min(c.w, x0 + w); x++) {
    const d = (y * c.w + x) * 4; c.rgba[d] = colour[0]; c.rgba[d + 1] = colour[1]; c.rgba[d + 2] = colour[2];
  }
}
function label(c, text, x0, y0) {
  [...text].forEach((ch, k) => { const g = font[ch]; if (!g) return;
    for (let r = 0; r < 7; r++) for (let b = 0; b < 5; b++) if ((g[r] >> (4 - b)) & 1) rect(c, x0 + (k * 6 + b) * LABEL_SCALE, y0 + r * LABEL_SCALE, LABEL_SCALE, LABEL_SCALE, INK); });
}
/** One cell of a sheet as a list of opaque pixels, trimmed to its ink. */
function cell(image, x0, y0, w, h) {
  const out = {w, h, px: []};
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const s = ((y0 + y) * image.w + x0 + x) * 4; if (image.rgba[s + 3]) out.px.push([x, y, image.rgba[s], image.rgba[s + 1], image.rgba[s + 2]]); }
  if (!out.px.length) return out;
  const left = Math.min(...out.px.map(q => q[0])), top = Math.min(...out.px.map(q => q[1]));
  for (const q of out.px) { q[0] -= left; q[1] -= top; }
  out.w = Math.max(...out.px.map(q => q[0])) + 1; out.h = Math.max(...out.px.map(q => q[1])) + 1;
  return out;
}
const contract = JSON.parse(fs.readFileSync(path.join(R.ROOT, R.CONTRACT), 'utf8'));
const pieces = R.rows().map((row, i) => {
  const c = contract.pieces[i], f = c.frames.find(q => q.rigDir === row.dir);
  const image = png.decode(fs.readFileSync(path.join(R.ROOT, R.SHEETS, c.sheet + '.png')));
  return cell(image, (f.cell % c.cols) * c.cellW, Math.floor(f.cell / c.cols) * c.cellH, c.cellW, c.cellH);
});
// the rock rows: form, variant, mirror and tide are each row's own, read from the record
const catalogue = JSON.parse(fs.readFileSync(path.join(R.ROOT, ROCKS, 'RockPx.json'), 'utf8'));
const record = fs.readFileSync(path.join(R.ROOT, R.RECORD), 'utf8').replace(/\r\n/g, '\n');
const rocks = record.slice(record.indexOf('\n  Pieces:\n'), record.indexOf('\n  RetiredIds:')).split('\n  - Id: ').slice(1)
  .filter(b => /\n    Kind: rock\n/.test(b)).map(b => {
    const option = key => JSON.parse(new RegExp('- Key: nmc\\.' + key + '\\n      Value: (.*)').exec(b)[1].replace(/^'|'$/g, ''));
    const form = catalogue.forms.find(f => f.key === option('form')), stone = option('stone');
    const image = png.decode(fs.readFileSync(path.join(R.ROOT, ROCKS, 'tex', form.key[0].toUpperCase() + form.key.slice(1) + '_' + stone + '.png')));
    const col = option('variant') + (option('mirror') ? catalogue.sheet.cols / 2 : 0), row = catalogue.sheet.rowAxis.indexOf(option('tide'));
    return cell(image, col * form.cell[0], row * form.cell[1], form.cell[0], form.cell[1]);
  });
const all = pieces.concat(rocks), LABEL_H = 7 * LABEL_SCALE + GAP;
const W = all.reduce((n, p) => n + p.w * SCALE + GAP, GAP), rowH = Math.max(...all.map(p => p.h)) * SCALE, bandH = LABEL_H + rowH + 2 * GAP;
const sheet = canvas(W, 2 * (LABEL_H + 2 * GAP) + 2 * bandH, MID_GREY);
let y = 0;
for (const [name, tone, draw] of [['BEFORE - MID GREY - NO SPRITE BAKED FOR THE SET PIECES', MID_GREY, false], ['BEFORE - TURF - NO SPRITE BAKED FOR THE SET PIECES', TURF, false],
  ['AFTER - MID GREY', MID_GREY, true], ['AFTER - TURF', TURF, true]]) {
  const h = draw ? bandH : LABEL_H + 2 * GAP;
  rect(sheet, 0, y, W, h, tone); label(sheet, name, GAP, y + GAP);
  if (draw) { let x = GAP; for (const p of all) { const top = y + LABEL_H + GAP + rowH - p.h * SCALE;
    for (const q of p.px) rect(sheet, x + q[0] * SCALE, top + q[1] * SCALE, SCALE, SCALE, q.slice(2)); x += p.w * SCALE + GAP; } }
  y += h;
}
fs.mkdirSync(OUT, {recursive: true});
fs.writeFileSync(path.join(OUT, 'weather-face.contact.png'), png.encode(sheet.w, sheet.h, sheet.rgba));
console.log('WROTE weather-face.contact.png ' + sheet.w + 'x' + sheet.h + ' (' + pieces.length + ' set pieces, ' + rocks.length + ' rocks, ' + SCALE + 'x)');
