'use strict';
/* img.cjs: plain RGBA pictures { w, h, px, py, rgba }: crop, blit, scale, tint. Everything whole pixels, solid or clear. */
const fs = require('fs'), H = require('./host.cjs');
const SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const mk = (w, h, c) => { const rgba = new Uint8ClampedArray(w * h * 4); if (c) for (let i = 0; i < w * h; i++) { rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255; } return { w, h, px: 0, py: 0, rgba }; };
function ink(im) { let x0 = im.w, x1 = -1, y0 = im.h, y1 = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return x1 < 0 ? null : { x0, y0, x1, y1 }; }
/* to its ink and pivot, with a pixel of air */
function trim(im, box) { const k = box || ink(im) || { x0: im.px, y0: im.py, x1: im.px, y1: im.py }, x0 = Math.max(0, Math.min(k.x0, im.px) - 1), y0 = Math.max(0, Math.min(k.y0, im.py) - 1), x1 = Math.min(im.w - 1, Math.max(k.x1, im.px) + 1), y1 = Math.min(im.h - 1, Math.max(k.y1, im.py) + 1);
  const o = mk(x1 - x0 + 1, y1 - y0 + 1); o.px = im.px - x0; o.py = im.py - y0; for (let y = 0; y < o.h; y++) o.rgba.set(im.rgba.subarray(((y + y0) * im.w + x0) * 4, ((y + y0) * im.w + x0 + o.w) * 4), y * o.w * 4); return o; }
function blit(dst, im, X, Y, f) { for (let y = 0; y < im.h; y++) { const dy = Y + y; if (dy < 0 || dy >= dst.h) continue; for (let x = 0; x < im.w; x++) { const dx = X + x; if (dx < 0 || dx >= dst.w) continue; const s = (y * im.w + x) * 4; if (!im.rgba[s + 3]) continue; const d = (dy * dst.w + dx) * 4;
  dst.rgba[d] = im.rgba[s]; dst.rgba[d + 1] = im.rgba[s + 1]; dst.rgba[d + 2] = im.rgba[s + 2]; dst.rgba[d + 3] = 255; if (f) f(dy * dst.w + dx, s); } } }
const at = (dst, im, X, Y, f) => blit(dst, im, Math.round(X) - im.px, Math.round(Y) - im.py, f);
function scale(im, k) { const o = mk(im.w * k, im.h * k); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const s = (((y / k) | 0) * im.w + ((x / k) | 0)) * 4, d = (y * o.w + x) * 4; for (let c = 0; c < 4; c++) o.rgba[d + c] = im.rgba[s + c]; } return o; }
function crop(im, x0, y0, w, h) { const o = mk(w, h); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x + x0, Y = y + y0; if (X < 0 || Y < 0 || X >= im.w || Y >= im.h) continue; const s = (Y * im.w + X) * 4, d = (y * w + x) * 4; for (let c = 0; c < 4; c++) o.rgba[d + c] = im.rgba[s + c]; } o.px = im.px - x0; o.py = im.py - y0; return o; }
const read = (file) => { const p = H.unpng(fs.readFileSync(file)); return { w: p.w, h: p.h, px: 0, py: 0, rgba: new Uint8ClampedArray(p.rgba) }; };
const write = (file, im) => fs.writeFileSync(file, H.png(im.w, im.h, im.rgba));
/* rows of pictures on a plain ground, feet aligned */
function shelf(list, W, bg, gap) { gap = gap || 8; const rows = []; let row = [], x = gap; for (const im of list) { if (x + im.w + gap > W && row.length) { rows.push(row); row = []; x = gap; } row.push([x, im]); x += im.w + gap; } if (row.length) rows.push(row);
  const hs = rows.map(r => Math.max(...r.map(q => q[1].h))), o = mk(W, hs.reduce((a, b) => a + b + gap, gap), bg || [128, 128, 128]); let y = gap; rows.forEach((r, i) => { for (const [X, im] of r) blit(o, im, X, y + hs[i] - im.h); y += hs[i] + gap; }); return o; }
module.exports = { SE, CE, mk, ink, trim, blit, at, scale, crop, read, write, shelf };
