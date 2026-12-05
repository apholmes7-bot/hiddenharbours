'use strict';
/* contact-sheet.cjs: the warm-glass review sheet. Node 18+, built-ins only.
     node docs/art/rigs/nmc-warm-glass/review/contact-sheet.cjs [outFile]
   Default outFile: review/warm-glass-contact-sheet.png in this folder. Every building's busiest face (the cell with the most panes in
   glow.manifest.json, the dir 4 cell on a tie; the picture itself for a single-picture building), at 1x, never resampled, four
   times on a mid-grey ground and again on a mid-green ground:
     DAY      the day picture as committed on main
     BEFORE   the night as the light pass draws it today: every pane one flat pale block, lamp lenses painted in (the shipyard
              shed's kit has no lit panes at all, so its BEFORE is dark glass)
     AFTER    the same night with every emitter off, and the _glow overlay over it: warm window glass and nothing else
     LAMPS    AFTER again with the lamp record marked (review marks only, not in any picture): a cyan ring where the game lights a
              lamp that shows in this facing, a magenta ring where the building hides it; a string light is a dotted line between
              rings at its two ends (cyan where any of its bulbs shows); inside each ring, a 5 x 5 swatch of the colour of the
              light the game casts there (the lamp's kind colour; a string's first and last bulb colours)
   Under them, a close-up strip at 3x (the only enlarged pictures on the sheet, marked 3X): BEFORE and AFTER of a few panes that
   show each case of the rule (three steps, two steps, one step, a dim roof light, a curtain, parted curtains, a blind).
   Labels are drawn in a 3x5 review font at 2x; they are not part of any sprite. */
const fs = require('fs'), path = require('path');
const BL = require('../lib/buildings.cjs'), { png } = require('../lib/png.cjs');
const OUT = path.resolve(process.argv[2] || path.join(__dirname, 'warm-glass-contact-sheet.png'));
const MANIFEST = JSON.parse(fs.readFileSync(path.join(BL.KIT, 'glow.manifest.json'), 'utf8'));
const CYAN = [0, 230, 230], MAGENTA = [230, 0, 200], NP = 4;
const GREY = [128, 128, 128], GREEN = [92, 128, 72], PAPER = [40, 42, 46], INK = [232, 232, 226], GAP = 10, MAXW = 5000;

// ---- a 3x5 review font (labels only)
const G = { A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100', G: '011100101101011',
  H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111', M: '101111111101101', N: '110101101101101', O: '010101101101010',
  P: '110101110100100', Q: '010101101110011', R: '110101110101101', S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101',
  X: '101101010101101', Y: '101101010010010', Z: '111001010100111', '0': '111101101101111', '1': '010110010010111', '2': '110001010100111', '3': '110001010001110', '4': '101101111001001',
  '5': '111100110001110', '6': '011100111101111', '7': '111001010010010', '8': '111101111101111', '9': '111101111001110', ' ': '000000000000000', '-': '000000111000000', '_': '000000000000111',
  '/': '001001010100100', '.': '000000000000010', ',': '000000000010100', '(': '010100100100010', ')': '010001001001010', ':': '000010000010000' };
function text(img, x, y, s, col, k) { k = k || 2; let cx = x; for (const ch of String(s).toUpperCase()) { const g = G[ch] || G[' '];
  for (let r = 0; r < 5; r++) for (let c = 0; c < 3; c++) if (g[r * 3 + c] === '1') fill(img, cx + c * k, y + r * k, k, k, col); cx += 4 * k; } }
const textW = (s, k) => String(s).length * 4 * (k || 2);
function canvas(w, h, col) { const a = new Uint8Array(w * h * 4); for (let i = 0; i < w * h; i++) { a[i * 4] = col[0]; a[i * 4 + 1] = col[1]; a[i * 4 + 2] = col[2]; a[i * 4 + 3] = 255; } return { w, h, a }; }
function fill(img, x, y, w, h, col) { for (let j = Math.max(0, y); j < Math.min(img.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(img.w, x + w); i++) { const d = (j * img.w + i) * 4; img.a[d] = col[0]; img.a[d + 1] = col[1]; img.a[d + 2] = col[2]; } }
/* paste a w*h rgba region (sx, sy from a picture of width SW) at (x, y), scale k, over whatever is there (alpha 0/255) */
function paste(img, x, y, src, SW, sx, sy, w, h, k) { k = k || 1;
  for (let j = 0; j < h * k; j++) for (let i = 0; i < w * k; i++) { const s = ((sy + Math.floor(j / k)) * SW + sx + Math.floor(i / k)) * 4; if (!src[s + 3]) continue;
    const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= img.w || Y >= img.h) continue; const d = (Y * img.w + X) * 4; img.a[d] = src[s]; img.a[d + 1] = src[s + 1]; img.a[d + 2] = src[s + 2]; } }

// ---- the buildings, show face only
const tiles = [], picks = [];
for (const b of BL.list()) {
  // the cell that shows the most panes (glow.manifest.json), the dir 4 cell on a tie, else the first in sheet order
  const e = (MANIFEST.buildings || []).find(q => q.name === b.name), cells = e ? e.cells : [];
  const best = cells.reduce((a, c) => (!a || c.panes > a.panes || (c.panes === a.panes && c.rigDir === BL.SHOW_DIR && a.rigDir !== BL.SHOW_DIR)) ? c : a, null);
  const m = (b.route === 'plant' || !best) ? BL.make(b, { only: 'show' }) : BL.make(b, { only: 'cell', cell: best.cell });
  if (!m.cells.length || !m.cells[0].panes.length) continue; const c = m.cells[0], W = m.w;
  if (m.dayMismatch) throw new Error(b.name + ': the day re-render does not match main');
  const after = m.dark.slice(); for (let i = 0; i < W * m.h; i++) if (m.glow[i * 4 + 3]) for (let k = 0; k < 4; k++) after[i * 4 + k] = m.glow[i * 4 + k];
  // the lamp panel: rings of radius 3 around each recorded lamp of this cell
  const marked = after.slice(), ring = (cx, cy, col) => { for (let dy = -4; dy <= 4; dy++) for (let dx = -4; dx <= 4; dx++) { const r = Math.max(Math.abs(dx), Math.abs(dy)); if (r !== 3 && r !== 4) continue;
    const X = Math.floor(cx) + dx, Y = Math.floor(cy) + dy; if (X < 0 || Y < 0 || X >= W || Y >= m.h) continue; const d = (Y * W + X) * 4; marked[d] = col[0]; marked[d + 1] = col[1]; marked[d + 2] = col[2]; marked[d + 3] = 255; } };
  const hexRgb = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)), swatch = (cx, cy, h) => { if (!h) return; const c = hexRgb(h);
    for (let dy = -2; dy <= 2; dy++) for (let dx = -2; dx <= 2; dx++) { const X = Math.floor(cx) + dx, Y = Math.floor(cy) + dy; if (X < 0 || Y < 0 || X >= W || Y >= m.h) continue; const d = (Y * W + X) * 4; marked[d] = c[0]; marked[d + 1] = c[1]; marked[d + 2] = c[2]; marked[d + 3] = 255; } };
  for (const L of m.cells[0].lamps) { ring(L.atPx[0], L.atPx[1], L.visible ? CYAN : MAGENTA); swatch(L.atPx[0], L.atPx[1], L.colour); }
  const dot = (X, Y, col) => { if (X < 0 || Y < 0 || X >= W || Y >= m.h) return; const d = (Y * W + X) * 4; marked[d] = col[0]; marked[d + 1] = col[1]; marked[d + 2] = col[2]; marked[d + 3] = 255; };
  for (const S of m.cells[0].strings || []) { const col = S.visible ? CYAN : MAGENTA, [p, q] = S.atPx, n = Math.ceil(Math.max(Math.abs(q[0] - p[0]), Math.abs(q[1] - p[1])));
    for (let k = 0; k <= n; k += 3) { const t = n ? k / n : 0; dot(Math.floor(p[0] + (q[0] - p[0]) * t), Math.floor(p[1] + (q[1] - p[1]) * t), col); }
    ring(p[0], p[1], col); ring(q[0], q[1], col); const cs = S.colours || []; if (cs.length) { swatch(p[0], p[1], cs[0]); swatch(q[0], q[1], cs[(S.bulbs - 1) % cs.length]); } }
  let x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1; for (let y = c.y; y < c.y + c.ch; y++) for (let x = c.x; x < c.x + c.cw; x++) if (m.day[(y * W + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  x0 = Math.max(c.x, x0 - 4); y0 = Math.max(c.y, y0 - 4); x1 = Math.min(c.x + c.cw - 1, x1 + 4); y1 = Math.min(c.y + c.ch - 1, y1 + 4);
  const w = x1 - x0 + 1, h = y1 - y0 + 1, nl = m.cells[0].lamps.length, ns = (m.cells[0].strings || []).length;
  tiles.push({ name: b.name + (b.route === 'plant' ? '' : ' (CELL ' + c.cell + ', DIR ' + c.dir + ')') + ' - ' + nl + ' LAMP' + (nl === 1 ? '' : 'S') + (ns ? ', ' + ns + ' STRING' + (ns === 1 ? '' : 'S') : '') + (b.era ? ' - ' + b.era.toUpperCase() : ''), W, x0, y0, w, h, pics: [m.day, m.before, after, marked], tw: Math.max(NP * w + (NP - 1) * GAP, textW(b.name + ' (CELL 0, DIR 0) - 00 LAMPS, 0 STRINGS - CONTEMPORARY')), th: 2 * h + 3 * GAP + 18 });
  // close-up candidates: the windows of the show cell, in picture pixels
  for (const v of c.windows) picks.push({ b: b.name, treat: v.treat, steps: Math.max(...c.panes.filter(p => v.panes.includes(p.i)).map(p => p.steps)), box: v.box.map((q, k) => q + c.off[k % 2]), W, before: m.before, after, level: 1 });
  for (const p of c.panes.filter(p => p.level === 2)) picks.push({ b: b.name, treat: 'dim roof light', steps: p.steps, box: p.box.map((q, k) => q + c.off[k % 2]), W, before: m.before, after, level: 2 });
  console.log('TILE ' + b.name + ' ' + w + 'x' + h);
}
// ---- shelf layout
const rows = []; let cur = null; for (const t of tiles) { if (!cur || cur.w + t.tw + GAP * 2 > MAXW) { cur = { tiles: [], w: GAP, h: 0 }; rows.push(cur); } t.x = cur.w; cur.w += t.tw + GAP * 2; cur.h = Math.max(cur.h, t.th); cur.tiles.push(t); }
// close-ups: one of each case, 4x
const want = [['3 steps, plain', p => p.level === 1 && p.treat === 'plain' && p.steps === 3], ['2 steps', p => p.level === 1 && p.steps === 2], ['1 step (1-2 px panes)', p => p.level === 1 && p.steps === 1],
  ['curtain', p => /^curtain (left|right)/.test(p.treat)], ['curtains parted', p => p.treat === 'curtains parted'], ['blind', p => /^blind/.test(p.treat)], ['dim roof light', p => p.level === 2]];
// prefer a whole window that fits a 64 x 48 crop, from a building not shown yet
const close = [], used = new Set(), fits = (p) => p.box[2] - p.box[0] <= 57 && p.box[3] - p.box[1] <= 41;
for (const [label, f] of want) { const all = picks.filter(f); const p = all.find(q => fits(q) && !used.has(q.b)) || all.find(fits) || all[0]; if (!p) continue; used.add(p.b);
  let [x0, y0, x1, y1] = p.box; x0 -= 3; y0 -= 3; x1 = Math.min(x1 + 3, x0 + 63); y1 = Math.min(y1 + 3, y0 + 47);
  close.push({ label: label + ': ' + p.b, x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1, p }); }
const K = 3, slot = (c) => Math.max(2 * c.w * K + GAP, textW(c.label)) + 3 * GAP, rowH = Math.max(...close.map(c => c.h)) * K + 44;
const cw = Math.min(MAXW, close.reduce((a, c) => a + slot(c), GAP)); let cx = GAP, nrow = 1; for (const c of close) { if (cx + slot(c) > MAXW) { cx = GAP; nrow++; } cx += slot(c); } const chh = nrow * rowH + 20;
const sheetW = Math.max(...rows.map(r => r.w), Math.min(cw, MAXW)), sheetH = 40 + rows.reduce((a, r) => a + r.h + GAP * 2, 0) + chh + 40;
const img = canvas(sheetW, sheetH, PAPER);
text(img, GAP, 10, 'NINE MILE CREEK WARM GLASS - DAY, BEFORE (FLAT PANES, PAINTED LAMPS), AFTER (WARM GLASS ONLY), LAMP RECORD (CYAN: SHOWS, MAGENTA: HIDDEN; STRING LIGHT: DOTTED LINE BETWEEN ITS END RINGS; SWATCH IN A RING: THE LIGHT COLOUR) - 1X ON MID-GREY AND MID-GREEN', INK);
let y = 40;
for (const r of rows) { for (const t of r.tiles) { text(img, t.x, y, t.name, INK);
    for (const [gi, ground] of [[0, GREY], [1, GREEN]]) { const gy = y + 18 + gi * (t.h + GAP); fill(img, t.x - 4, gy - 4, NP * t.w + (NP - 1) * GAP + 8, t.h + 8, ground);
      t.pics.forEach((pic, k) => paste(img, t.x + k * (t.w + GAP), gy, pic, t.W, t.x0, t.y0, t.w, t.h, 1)); } }
  y += r.h + GAP * 2; }
text(img, GAP, y, 'CLOSE-UP 3X: BEFORE / AFTER', INK); y += 20; let x = GAP;
for (const c of close) { if (x + slot(c) > sheetW) { x = GAP; y += rowH; } text(img, x, y, c.label, INK); fill(img, x - 4, y + 16, 2 * c.w * K + GAP + 8, c.h * K + 8, GREY);
  paste(img, x, y + 20, c.p.before, c.p.W, c.x0, c.y0, c.w, c.h, K); paste(img, x + c.w * K + GAP, y + 20, c.p.after, c.p.W, c.x0, c.y0, c.w, c.h, K);
  x += slot(c); }
fs.writeFileSync(OUT, png(img.w, img.h, img.a));
console.log('WROTE ' + path.relative(BL.ROOT, OUT) + ' ' + img.w + 'x' + img.h + ', ' + tiles.length + ' buildings, ' + close.length + ' close-ups');
