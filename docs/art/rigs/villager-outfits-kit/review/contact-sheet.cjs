'use strict';
/* contact-sheet.cjs: the review sheets, rendered from the live rig (rig 10.3) in Node at 32 px/m, scale 1, front view (dir 4),
   idle frame 0, day light (the rig's only light).
     node docs/art/rigs/villager-outfits-kit/review/contact-sheet.cjs [--check]
   Writes
     review/contact-sheet.png   every character AFTER the change, then everything the character creator offers (its bodies,
                                its starter outfits on the fisher body, and every colour option of every colour field), on
                                mid-green (#6b8f55) and on mid-grey (#808080)
     review/before-after.png    a before -> after pair for every character this change dresses (changed, new, golf proposal),
                                on the same two grounds. 'NOT IN REPO' marks a character that had no figure at all.
   --check writes nothing and fails if either sheet would change. The figures are the rig's pixels, unscaled and unfiltered;
   the labels are a 5 x 7 pixel font in one flat colour. */
const fs = require('fs'), path = require('path');
const CAST = require('../lib/cast.cjs'), RIG = require('../lib/rig.cjs'), PNG = require('../lib/png.cjs'), FONT = require('../lib/font.cjs'), COL = require('../lib/colour.cjs');

const OUT = { sheet: path.join(__dirname, 'contact-sheet.png'), pairs: path.join(__dirname, 'before-after.png') };
const GROUNDS = [{ name: 'MID-GREEN', hex: '#6b8f55' }, { name: 'MID-GREY', hex: '#808080' }];
const INK = '#f4f1e6';            /* label colour: not a keyline colour, never inside a figure */
const MUTED = '#d8d2bf';
/* a figure's crop out of the rig's 80 x 104 cell: every figure of the cast lies inside x 30..49, y 43..94 (measured), so
   x 8..71, y 40..95 keeps them whole with room for the label width; the pivot (40, 90) sits at (32, 50) in the crop */
const CROP = { x: 8, y: 40, w: 64, h: 56 };
const PAIR_CROP = { x: 20, y: 40, w: 40, h: 56 };
const LINE = FONT.HEIGHT + 2, PAD = 8;
const FIELD_PALETTE = { skin: 'SKINS', hair: 'HAIRS', eyes: 'EYES', outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS' };
const STATUS = { kept: 'KEPT', changed: 'CHANGED', new: 'NEW', proposal: 'GOLF' };

const hex = (h) => COL.hexRgb(h);
function canvas(w, h) { return { w, h, rgba: new Uint8Array(w * h * 4) }; }
function fill(cv, x, y, w, h, colour) { const [r, g, b] = hex(colour);
  for (let j = Math.max(0, y); j < Math.min(cv.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(cv.w, x + w); i++) { const o = (j * cv.w + i) * 4; cv.rgba[o] = r; cv.rgba[o + 1] = g; cv.rgba[o + 2] = b; cv.rgba[o + 3] = 255; } }
function write(cv, str, x, y, colour) { const [r, g, b] = hex(colour || INK);
  FONT.text(str, x, y, (px, py) => { if (px < 0 || py < 0 || px >= cv.w || py >= cv.h) return; const o = (py * cv.w + px) * 4; cv.rgba[o] = r; cv.rgba[o + 1] = g; cv.rgba[o + 2] = b; cv.rgba[o + 3] = 255; }); }
function outline(cv, x, y, w, h, colour) { fill(cv, x, y, w, 1, colour); fill(cv, x, y + h - 1, w, 1, colour); fill(cv, x, y, 1, h, colour); fill(cv, x + w - 1, y, 1, h, colour); }
/* the rig's opaque pixels, copied as they are (alpha is 0 or 255; a 0 pixel leaves the ground showing) */
function blit(cv, R, crop, x, y) {
  for (let j = 0; j < crop.h; j++) for (let i = 0; i < crop.w; i++) {
    const s = ((crop.y + j) * R.W + crop.x + i) * 4; if (!R.rgba[s + 3]) continue;
    const d = ((y + j) * cv.w + x + i) * 4; cv.rgba[d] = R.rgba[s]; cv.rgba[d + 1] = R.rgba[s + 1]; cv.rgba[d + 2] = R.rgba[s + 2]; cv.rgba[d + 3] = 255;
  }
}
/* words wrapped to lines of at most n characters (a longer word is cut) */
function wrap(str, n, maxLines) {
  const out = []; let cur = '';
  for (const w0 of String(str).replace(/[()]/g, '').split(/\s+/)) { const w = w0.slice(0, n);
    if (!cur) cur = w; else if ((cur + ' ' + w).length <= n) cur += ' ' + w; else { out.push(cur); cur = w; } }
  if (cur) out.push(cur);
  return out.slice(0, maxLines);
}
/* a label's name: the parenthesis of a descriptive name dropped ('Retired fisher (selling his licence)' -> 'Retired fisher') */
const shortName = (p) => p.name.replace(/\s*\(.*\)\s*/, '').trim();
const centred = (cv, str, cx, y, colour) => write(cv, str, Math.round(cx - FONT.width(str) / 2), y, colour);

/* ---- the contact sheet: lineup + creator offer ---- */
const PER_ROW = 10, CELL_W = CROP.w, LABEL_LINES = 3, CELL_H = CROP.h + 2 + LABEL_LINES * LINE + 3;
const CHIP_W = 36, CHIP_H = 10, FIELD_LABEL_W = 64, CHIP_GAP = 2, CHIP_ROW_H = CHIP_H + 2 + LINE + 3;

function sheetSize(S) {
  const W = PAD * 2 + Math.max(PER_ROW * CELL_W, FIELD_LABEL_W + Math.max(...S.creator.colourFields.map((f) => f.options.length)) * (CHIP_W + CHIP_GAP));
  const rows = Math.ceil(S.people.length / PER_ROW);
  const half = PAD + LINE * 3 + rows * CELL_H + LINE * 2 + CELL_H + LINE * 2 + CELL_H + LINE * 2 + S.creator.colourFields.length * CHIP_ROW_H + PAD;
  return { W, half, rows };
}

function sheet(S) {
  const { C } = S, { W, half } = sheetSize(S), cv = canvas(W, half * GROUNDS.length);
  const fisher = S.bodies.find((b) => b.body.preset === S.creator.wardrobeBody);
  const starters = S.creator.starters.map((s) => ({ s, render: RIG.front(C, RIG.buildOf(C, fisher.body.preset, { outfit: s.outfit, shirt: s.shirt })) }));
  GROUNDS.forEach((g, gi) => {
    const top = gi * half; fill(cv, 0, top, W, half, g.hex);
    let y = top + PAD;
    write(cv, 'EVERY CHARACTER AFTER THE CHANGE - FRONT VIEW, DAY - 32 PX/M, SCALE 1 - ON ' + g.name, PAD, y); y += LINE;
    write(cv, 'KEPT = APPROVED LOOK. CHANGED = WAS A MATCH. NEW = FIRST OUTFIT. GOLF = PROPOSAL, BUILD NOT CHANGED.', PAD, y, MUTED); y += LINE;
    write(cv, 'NO TWO ALIKE, AND NONE IS ONE OF THE CREATOR\'S ' + S.bodies.length + ' BODIES BELOW (THE 4 WOMEN\'S BODIES COUNTED TOO).', PAD, y, MUTED); y += LINE;
    S.people.forEach((p, n) => {
      const x = PAD + (n % PER_ROW) * CELL_W, cy = y + Math.floor(n / PER_ROW) * CELL_H;
      blit(cv, p.after.render, CROP, x, cy);
      const lines = [(n + 1) + ' ' + STATUS[p.status]].concat(shortName(p).split(/\s+/).slice(0, LABEL_LINES - 1).map((w) => w.slice(0, 10)));
      lines.forEach((t, k) => centred(cv, t, x + CELL_W / 2, cy + CROP.h + 2 + k * LINE, k ? INK : MUTED));
    });
    y += Math.ceil(S.people.length / PER_ROW) * CELL_H + LINE;
    write(cv, 'THE CHARACTER CREATOR, AS IT IS: ITS BODIES (THE PLAYER MAY PUT ANY COLOUR BELOW ON EACH)', PAD, y); y += LINE;
    S.bodies.forEach((b, n) => { const x = PAD + n * CELL_W; blit(cv, b.render, CROP, x, y);
      centred(cv, b.body.preset.toUpperCase(), x + CELL_W / 2, y + CROP.h + 2, INK); });
    y += CELL_H + LINE;
    write(cv, 'ITS STARTER OUTFITS (WARDROBE), ON THE ' + S.creator.wardrobeBody.toUpperCase() + ' BODY', PAD, y); y += LINE;
    starters.forEach((t, n) => { const x = PAD + n * CELL_W; blit(cv, t.render, CROP, x, y);
      wrap((t.s.label || t.s.id.replace(/^outfit\./, '').replace(/_/g, ' ')), 10, 2).forEach((l, k) => centred(cv, l, x + CELL_W / 2, y + CROP.h + 2 + k * LINE, INK)); });
    y += CELL_H + LINE;
    write(cv, 'EVERY COLOUR OPTION OF EVERY COLOUR FIELD (THE RIG\'S RAMPS, SHADOW TO LIGHT)', PAD, y); y += LINE;
    for (const f of S.creator.colourFields) {
      write(cv, f.name.toUpperCase(), PAD, y + 2);
      f.options.forEach((o, n) => {
        const x = PAD + FIELD_LABEL_W + n * (CHIP_W + CHIP_GAP), v = C.palettes[FIELD_PALETTE[f.name]][o], steps = Array.isArray(v) ? v : [v];
        const sw = Math.floor(CHIP_W / steps.length);
        steps.forEach((h, k) => fill(cv, x + k * sw, y, k === steps.length - 1 ? CHIP_W - k * sw : sw, CHIP_H, h));
        centred(cv, o.slice(0, 6).toUpperCase(), x + CHIP_W / 2, y + CHIP_H + 2, MUTED);
      });
      y += CHIP_ROW_H;
    }
  });
  return cv;
}

/* ---- before -> after ---- */
const PAIR_PER_ROW = 7, ARROW_W = 8, PAIR_W = PAIR_CROP.w * 2 + ARROW_W + 8, PAIR_LINES = 3, PAIR_H = PAIR_CROP.h + 2 + PAIR_LINES * LINE + 4;

function pairsSheet(S) {
  const idx = new Map(S.people.map((p, i) => [p.key, i + 1]));
  const list = S.people.filter((p) => p.status !== 'kept'), rows = Math.ceil(list.length / PAIR_PER_ROW);
  const W = PAD * 2 + PAIR_PER_ROW * PAIR_W, half = PAD + LINE * 2 + rows * PAIR_H + PAD, cv = canvas(W, half * GROUNDS.length);
  GROUNDS.forEach((g, gi) => {
    const top = gi * half; fill(cv, 0, top, W, half, g.hex);
    let y = top + PAD;
    write(cv, 'BEFORE > AFTER, EVERY CHARACTER THIS CHANGE DRESSES - FRONT VIEW, DAY - SCALE 1 - ON ' + g.name, PAD, y); y += LINE;
    write(cv, 'BEFORE = WHAT THE REPOSITORY DRAWS TODAY (NPC BUILD, OR THE SKIPPER FIGURE OF A BOAT OWNER).', PAD, y, MUTED); y += LINE;
    list.forEach((p, n) => {
      const x = PAD + (n % PAIR_PER_ROW) * PAIR_W, cy = y + Math.floor(n / PAIR_PER_ROW) * PAIR_H;
      if (p.before) blit(cv, p.before.render, PAIR_CROP, x, cy);
      else { outline(cv, x + 4, cy + 6, PAIR_CROP.w - 8, PAIR_CROP.h - 8, MUTED);
        centred(cv, 'NOT', x + PAIR_CROP.w / 2, cy + 18, MUTED); centred(cv, 'IN', x + PAIR_CROP.w / 2, cy + 18 + LINE, MUTED); centred(cv, 'REPO', x + PAIR_CROP.w / 2, cy + 18 + LINE * 2, MUTED); }
      write(cv, '>', x + PAIR_CROP.w + 1, cy + 30, INK);
      blit(cv, p.after.render, PAIR_CROP, x + PAIR_CROP.w + ARROW_W, cy);
      const lines = [idx.get(p.key) + ' ' + STATUS[p.status]].concat(wrap(shortName(p), 14, PAIR_LINES - 1));
      lines.forEach((t, k) => centred(cv, t, x + (PAIR_W - 8) / 2, cy + PAIR_CROP.h + 2 + k * LINE, k ? INK : MUTED));
    });
  });
  return cv;
}

function render(S) {
  S = S || CAST.load();
  const a = sheet(S), b = pairsSheet(S);
  return { [OUT.sheet]: PNG.encode(a.w, a.h, a.rgba), [OUT.pairs]: PNG.encode(b.w, b.h, b.rgba) };
}

if (require.main === module) {
  const check = process.argv.includes('--check'), files = render();
  let bad = 0;
  for (const [file, bytes] of Object.entries(files)) {
    const rel = path.relative(RIG.REPO, file), same = fs.existsSync(file) && Buffer.compare(fs.readFileSync(file), bytes) === 0;
    if (check) { console.log((same ? 'same    ' : 'DIFFERS ') + rel); if (!same) bad++; }
    else { fs.writeFileSync(file, bytes); const d = PNG.decode(bytes); console.log('wrote ' + rel + ' (' + d.w + ' x ' + d.h + ')'); }
  }
  if (bad) { console.error('contact-sheet.cjs --check: ' + bad + ' sheet(s) out of date; run bake.cjs'); process.exit(1); }
}
module.exports = { render, OUT, GROUNDS, CROP, PAIR_CROP };
