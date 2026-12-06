'use strict';
/* Review pictures from the baked sheets (no rendering): street.png, the five fronts standing in street order at game size
   and the same row at 2x; facings.png, all eight facings of every front; rooms.png, every ground floor room from the street side.
     node docs/art/rigs/nmc-main-street-shops-kit/review/contact-sheet.cjs */
const fs = require('fs'), path = require('path');
const ROOT = path.resolve(__dirname, '..', '..', '..', '..', '..'), PNG = require(path.join(ROOT, 'tools/flat-tones/png.cjs'));
const DIR = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops'), C = JSON.parse(fs.readFileSync(path.join(DIR, 'nmcMainStreetShops.contract.json'), 'utf8'));
const BG = [128, 128, 128], STREET_CELL = 4 /* the cell that shows the street door square on */, GAP = 8, ZOOM = 2;
function canvas(w, h) { const rgba = new Uint8ClampedArray(w * h * 4); for (let i = 0; i < w * h; i++) rgba.set([BG[0], BG[1], BG[2], 255], i * 4); return { w, h, rgba }; }
function cellOf(e, sheet, i) { const col = i % e.cols, row = (i / e.cols) | 0; return { sheet, x: col * e.cellW, y: row * e.cellH, w: e.cellW, h: e.cellH }; }
function paste(o, c, ox, oy, z) { for (let y = 0; y < c.h * z; y++) for (let x = 0; x < c.w * z; x++) { const s = ((c.y + ((y / z) | 0)) * c.sheet.w + c.x + ((x / z) | 0)) * 4; if (c.sheet.rgba[s + 3] < 128) continue;
  const X = ox + x, Y = oy + y; if (X < 0 || Y < 0 || X >= o.w || Y >= o.h) continue; const d = (Y * o.w + X) * 4; o.rgba[d] = c.sheet.rgba[s]; o.rgba[d + 1] = c.sheet.rgba[s + 1]; o.rgba[d + 2] = c.sheet.rgba[s + 2]; } }
const load = (e) => PNG.decode(fs.readFileSync(path.join(DIR, e.sheet)));
function row(entries, z) { // the street cell of each, their ground points on one line, footprints touching
  const sheets = entries.map(load), up = Math.max(...entries.map(e => e.pivotY)), down = Math.max(...entries.map(e => e.cellH - e.pivotY));
  let x = GAP; const at = entries.map(e => { const w = e.footprintWidthMetres * C.ppu, cx = x + w / 2; x += w; return cx; }), W = Math.round(x + GAP + 200), o = canvas(W * z, Math.round(up + down) * z);
  // back to front is the same for every building in a row; paste left to right
  entries.forEach((e, i) => paste(o, cellOf(e, sheets[i], STREET_CELL), Math.round((at[i] + 100 - e.pivotX) * z), Math.round((up - e.pivotY) * z), z)); return o; }
function stack(parts) { const w = Math.max(...parts.map(p => p.w)), h = parts.reduce((a, p) => a + p.h + GAP, 0), o = canvas(w, h); let y = 0;
  for (const p of parts) { for (let r = 0; r < p.h; r++) o.rgba.set(p.rgba.subarray(r * p.w * 4, (r + 1) * p.w * 4), ((y + r) * w) * 4); y += p.h + GAP; } return o; }
function grid(entries) { const sheets = entries.map(load), cw = Math.max(...entries.map(e => e.cellW)), ch = entries.map(e => e.cellH), o = canvas(cw * 8, ch.reduce((a, b) => a + b, 0)); let y = 0;
  entries.forEach((e, i) => { for (let k = 0; k < 8; k++) paste(o, cellOf(e, sheets[i], k), k * cw + ((cw - e.cellW) >> 1), y, 1); y += e.cellH; }); return o; }
const write = (name, o) => { fs.writeFileSync(path.join(__dirname, name), PNG.encode(o.w, o.h, o.rgba)); console.log('WROTE ' + name + ' ' + o.w + 'x' + o.h); };
write('street.png', stack([row(C.shells, 1), row(C.shells, ZOOM)]));
write('facings.png', grid(C.shells));
write('rooms.png', stack([row(C.levels, 1), row(C.levels, ZOOM)]));
