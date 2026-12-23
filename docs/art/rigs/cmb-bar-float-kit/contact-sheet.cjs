'use strict';
/* contact-sheet.cjs: the bar float's review sheets, from the baked sheets and the manifest only.
     node docs/art/rigs/cmb-bar-float-kit/contact-sheet.cjs
   review/barFloat_1x.png: the eight facings, each the three parts (deck, bar, stage) put back together at their shared pivot, on
   the marina's water tone; under them the row's facing (4) with each part on its own. review/barFloat_4x.png: the row's facing
   at four times, the bar's end and the stage's end, as the look check reads them. */
const fs = require('fs'), path = require('path');
const CS = require('../cmb-marina-kit/contact-sheet.cjs'), host = require('../nmc-shore-kit/lib/host.cjs');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..'), ART = path.join(ROOT, 'Assets/_Project/Art/Sprites/Cumberland/BarFloat');
const WATER = [46, 84, 96], GAP = 16;

function load() { const today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbBarFloat.today.json'), 'utf8')), sheets = {};
  for (const p of today.parts) for (const s of p.sheets) sheets[s.file] = CS.readPng(path.join(ART, s.file));
  return { today, sheets }; }
/* one facing of the chosen parts, in the native frame's own pixels */
function compose(L, frame, keys) { const { today, sheets } = L, ps = today.parts.filter(p => !keys || keys.includes(p.key)), f0 = ps[0].frames.find(f => f.frame === frame);
  const W = f0.native[0], H = f0.native[1], px = new Uint8Array(W * H * 4);
  for (const p of ps) { const f = p.frames.find(q => q.frame === frame), S = sheets[f.file], top = S.h - f.rect[1] - f.rect[3];
    for (let y = 0; y < f.rect[3]; y++) for (let x = 0; x < f.rect[2]; x++) { const a = ((top + y) * S.w + f.rect[0] + x) * 4; if (!S.rgba[a + 3]) continue;
      const X = f.crop[0] + x, Y = f.crop[1] + y; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const b = (Y * W + X) * 4;
      if (px[b + 3]) throw new Error('frame ' + frame + ': two parts share pixel ' + X + ',' + Y); for (let c = 0; c < 4; c++) px[b + c] = S.rgba[a + c]; } }
  return { w: W, h: H, rgba: px }; }
function sheet(tiles, k, cols) { const rows = []; for (let i = 0; i < tiles.length; i += cols) rows.push(tiles.slice(i, i + cols));
  const W = Math.max(...rows.map(r => r.reduce((s, t) => s + t.w * k + GAP, GAP))), H = rows.reduce((s, r) => s + Math.max(...r.map(t => t.h)) * k + GAP, GAP), px = new Uint8Array(W * H * 4);
  for (let i = 0; i < W * H; i++) { px[i * 4] = WATER[0]; px[i * 4 + 1] = WATER[1]; px[i * 4 + 2] = WATER[2]; px[i * 4 + 3] = 255; }
  let oy = GAP; for (const r of rows) { let ox = GAP; for (const t of r) { for (let y = 0; y < t.h * k; y++) for (let x = 0; x < t.w * k; x++) { const a = (((y / k) | 0) * t.w + ((x / k) | 0)) * 4; if (!t.rgba[a + 3]) continue;
        const b = ((oy + y) * W + ox + x) * 4; px[b] = t.rgba[a]; px[b + 1] = t.rgba[a + 1]; px[b + 2] = t.rgba[a + 2]; } ox += t.w * k + GAP; } oy += Math.max(...r.map(t => t.h)) * k + GAP; }
  return { w: W, h: H, rgba: px }; }
function crop(t, x0, y0, w, h) { const px = new Uint8Array(w * h * 4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x0 + x, Y = y0 + y; if (X < 0 || Y < 0 || X >= t.w || Y >= t.h) continue;
    const a = (Y * t.w + X) * 4, b = (y * w + x) * 4; for (let c = 0; c < 4; c++) px[b + c] = t.rgba[a + c]; } return { w, h, rgba: px }; }

function run() { const L = load(), out = path.join(KIT, 'review'); fs.mkdirSync(out, { recursive: true });
  const all = [0, 1, 2, 3, 4, 5, 6, 7].map(f => compose(L, f)), row = 4, keys = L.today.parts.map(p => p.key);
  const one = sheet(all.concat(keys.map(k => compose(L, row, [k]))), 1, 8); fs.writeFileSync(path.join(out, 'barFloat_1x.png'), host.png(one.w, one.h, one.rgba));
  // the row's facing (frame 4 = dir 4): the bar at the top of the picture, the stage at the bottom; two crops of 160 px a side's width
  const t = all[row], half = Math.round(t.h / 2), bar = crop(t, 0, 40, t.w, half - 40), stage = crop(t, 0, half, t.w, t.h - half);
  const four = sheet([bar, stage], 4, 1); fs.writeFileSync(path.join(out, 'barFloat_4x.png'), host.png(four.w, four.h, four.rgba));
  console.log('WROTE review/barFloat_1x.png ' + one.w + 'x' + one.h + ', review/barFloat_4x.png ' + four.w + 'x' + four.h); }
if (require.main === module) run();
module.exports = { load, compose, sheet, crop, run };
