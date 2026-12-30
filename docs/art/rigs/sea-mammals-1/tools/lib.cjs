'use strict';
/* Pictures on disk and pictures side by side: the bake and the previews share this. */
const fs = require('fs'), path = require('path');
const ROOT = path.resolve(__dirname, '..'), REPO = path.resolve(ROOT, '../../../..');
const PNG = require(path.join(REPO, 'tools/flat-tones/png.cjs'));      // run, never edited
require(path.join(ROOT, 'rig/mammalCore.js'));
const read = (f) => PNG.decode(fs.readFileSync(f));
const write = (f, im) => { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, PNG.encode(im.w, im.h, im.rgba)); };
const hex = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
function canvas(w, h, bg) { const rgba = new Uint8ClampedArray(w * h * 4); if (bg) { const c = hex(bg); for (let i = 0; i < w * h; i++) { rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255; } } return { w, h, rgba }; }
function rect(im, x, y, w, h, col) { const c = hex(col); for (let j = Math.max(0, y); j < Math.min(im.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(im.w, x + w); i++) { const q = (j * im.w + i) * 4; im.rgba[q] = c[0]; im.rgba[q + 1] = c[1]; im.rgba[q + 2] = c[2]; im.rgba[q + 3] = 255; } }
// blit src (or a crop of it) with its top left at x, y; k = opacity
function blit(im, src, x, y, o) { o = o || {}; const cx = o.x || 0, cy = o.y || 0, w = o.w || src.w, h = o.h || src.h, k = o.k == null ? 1 : o.k;
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const s = ((cy + j) * src.w + cx + i) * 4, d = (Y * im.w + X) * 4, a = src.rgba[s + 3] / 255 * k; if (!a) continue;
    if (im.rgba[d + 3] === 0) { for (let c = 0; c < 4; c++) im.rgba[d + c] = src.rgba[s + c]; continue; }
    for (let c = 0; c < 3; c++) im.rgba[d + c] = Math.round(src.rgba[s + c] * a + im.rgba[d + c] * (1 - a)); } }
/* an animal as the game would show it: the wet body above the live water line, the under look faded below it.
   x, y = the pivot (still water line) on the picture; sea = metres the water stands above still right here. */
const UNDER_ALPHA = 160 / 255;
function float(im, rig, dir, o, x, y, sea) { sea = sea || 0; const oy = Math.round(sea * 32 * 0.766), up = rig.render(dir, Object.assign({}, o, { look: 'above' })), un = { w: up.w, h: up.h, rgba: up.paintLook('under') }, deep = { w: up.w, h: up.h, rgba: up.paintLook('deep') };
  void oy; for (let i = 0; i < up.w * up.h; i++) { const above = up.z[i] > sea; if (above) { un.rgba[i * 4 + 3] = 0; deep.rgba[i * 4 + 3] = 0; } else { up.rgba[i * 4 + 3] = 0; if (up.z[i] < sea - 3) un.rgba[i * 4 + 3] = 0; else deep.rgba[i * 4 + 3] = 0; } }
  if (o.wet !== false) { blit(im, deep, x - up.px, y - up.py, { k: 0.8 }); blit(im, un, x - up.px, y - up.py, { k: UNDER_ALPHA }); } if (o.before) o.before(); blit(im, up, x - up.px, y - up.py); return up; }
const zoom = (src, s) => { const o = canvas(src.w * s, src.h * s); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const q = (((y / s) | 0) * src.w + ((x / s) | 0)) * 4, d = (y * o.w + x) * 4; for (let k = 0; k < 4; k++) o.rgba[d + k] = src.rgba[q + k]; } return o; };
/* a plain figure for size, 1.8 m, drawn here and used in previews only */
function figure(im, x, y) { const H = Math.round(1.8 * 32 * 0.766); rect(im, x - 4, y - H, 8, 9, '#c79c78'); rect(im, x - 5, y - H - 2, 10, 4, '#5a4632'); rect(im, x - 7, y - H + 9, 14, 17, '#a2583c'); rect(im, x - 5, y - H + 26, 10, H - 26, '#36454f'); }
module.exports = { fs, path, ROOT, REPO, PNG, read, write, hex, canvas, rect, blit, float, zoom, figure, UNDER_ALPHA };
