'use strict';
/* bake.cjs: every picture and the data for the game side. node bake.cjs
   sprites/<piece>.png: a sheet, one column a heading (N NE E SE S SW W NW), one row a state, every cell the same size with the same pivot. */
const fs = require('fs'), path = require('path'), D = require('./lib/draw.cjs'), { PIECES, TOP } = require('./lib/pieces.cjs'), I = require('../catch-storage-1/lib/img.cjs');
const BIG = { w: 320, h: 320, px: 160, py: 200 };
/* the smallest cell that holds every heading and state of a piece, with one clear pixel round it; the pivot falls on a pixel corner */
function sheetOf(key) { const P = PIECES[key], pics = P.states.map((s) => { const C = s.make(); return D.DIRS.map((_, h) => D.render(C, h, BIG)); }); let a = 1e9, b = -1, c = 1e9, d = -1;
  for (const im of pics.flat()) for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { if (x < a) a = x; if (x > b) b = x; if (y < c) c = y; if (y > d) d = y; }
  const half = Math.max(BIG.px - a, b + 1 - BIG.px) + 1, x0 = BIG.px - half, w = half * 2, y0 = c - 1, h = d - c + 3, sheet = I.make(w * 8, h * P.states.length);
  pics.forEach((r, j) => r.forEach((im, i) => { for (let y = 0; y < h; y++) sheet.rgba.set(im.rgba.subarray(((y + y0) * im.w + x0) * 4, ((y + y0) * im.w + x0 + w) * 4), ((j * h + y) * sheet.w + i * w) * 4); }));
  return { sheet, cell: { w, h, px: half, py: BIG.py - y0 } }; }
function data(key, cell, sheet) { const P = PIECES[key], r2 = (v) => +v.toFixed(2), pt = (p) => Object.assign({}, p, { px: D.DIRS.map((_, h) => D.project([p.e, p.n, p.z || 0], h).map((v, i) => r2(v + (i ? cell.py : cell.px)))) });
  const DIR = (f, h) => { const k = { N: 0, E: 2, S: 4, W: 6 }[f]; return D.DIRS[(k + h + 4) % 8]; };   // a piece's own side, once the piece is turned
  const sides = (l) => (l || []).map((p) => { const q = pt(p), f = p.face || p.from || p.to; if (f) q.looks = D.DIRS.map((_, h) => DIR(f, h)); return q; });
  const o = { name: P.name, group: P.group, file: 'sprites/' + key + '.png', cell: { w: cell.w, h: cell.h }, pivot: { x: cell.px, y: cell.py }, unityPivot: { x: +(cell.px / cell.w).toFixed(6), y: +((cell.h - cell.py) / cell.h).toFixed(6) }, columns: D.DIRS, rows: P.states.map((s) => s.key), squares: P.squares, size: P.size, height: P.h, clips: P.clips };
  if (P.goods) o.goods = { in: sides(P.goods.in), out: sides(P.goods.out), rest: P.goods.rest && pt(P.goods.rest) }; if (P.power) o.power = sides([P.power])[0]; if (P.stands) o.stand = sides(P.stands); o.hands = (P.hands || []).map(pt); o.blocks = P.solid === 'whole' ? (P.squares ? [-P.squares[0] / 2, P.squares[0] / 2, -P.squares[1] / 2, P.squares[1] / 2] : [-P.size[0] / 2, P.size[0] / 2, -P.size[1] / 2, P.size[1] / 2]) : P.solid === 'none' ? null : P.solid; o.lamps = [];
  o.memory = { pixels: sheet.w * sheet.h, rawKB: Math.round(sheet.w * sheet.h * 4 / 1024), packedKB: Math.round(sheet.w * sheet.h / 1024) }; return o; }
function all() { const out = {}; for (const k of Object.keys(PIECES)) { const { sheet, cell } = sheetOf(k); out[k] = { sheet, data: data(k, cell, sheet) }; } return out; }
const json = (A) => JSON.stringify({ kit: 'working-floor-1', pixelsPerMetre: 32, depth: 0.6428, height: 0.7660, workingTop: TOP, headings: 'a column is the way the show face looks', metres: 'e right, n away, z up, from the pivot, with the show face south; px: the same point in the cell, for each column', packed: 'packedKB counts one byte a pixel (BC7 or DXT5)', pieces: Object.fromEntries(Object.entries(A).map(([k, v]) => [k, v.data])) }, null, 1).replace(/\[\n\s+(-?[\d.]+),\n\s+(-?[\d.]+)\n\s+\]/g, '[$1, $2]') + '\n';
if (require.main === module) { const A = all(); for (const [k, v] of Object.entries(A)) { I.write(path.join(__dirname, 'sprites', k + '.png'), v.sheet); console.log(k.padEnd(15), v.data.cell.w + 'x' + v.data.cell.h, 'sheet', v.sheet.w + 'x' + v.sheet.h, v.data.memory.rawKB + ' KB'); } fs.mkdirSync(path.join(__dirname, 'data'), { recursive: true }); fs.writeFileSync(path.join(__dirname, 'data/pieces.json'), json(A)); }
module.exports = { all, json, sheetOf };
