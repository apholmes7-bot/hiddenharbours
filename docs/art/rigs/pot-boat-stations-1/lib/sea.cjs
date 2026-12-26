'use strict';
/* A quiet sea to stand the pictures on: the deep water's flat colours and short wave marks as harbour-mouth-1 paints them, a broken line of foam where a
   hull meets the water, a wake.  For pictures only: the game has its own water.
   dawn(img): the whole picture through the game's own day tint at 07:00 (Resources/DayNightProfile: 0.29 of the way
   round, sky 0.98 0.84 0.74, brightness 0.86), and some of the wave marks in the sky's own warmth. */
const DEEP = [57, 91, 102], LIT = 9;
const hash = (a, b, c) => { let h = (a * 374761393 + b * 668265263 + c * 1274126177) | 0; h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
function paint(img, o) { o = o || {}; const wake = o.wake || (() => 0); const ox = o.ox || 0, oy = o.oy || 0; for (let y = 0; y < img.H; y++) for (let x = 0; x < img.W; x++) { const X = x + ox, Y = y + oy, row = Math.floor(Y / 11), X2 = X + Math.floor(hash(row, 0, 76) * 900), cell = Math.floor(X2 / 90), u = X2 - cell * 90, len = 10 + hash(cell, row, 77) * 26, up = hash(cell, row, 78) > 0.72 && u < len && Y - row * 11 === 4 + (u > len * 0.3 && u < len * 0.7 ? 0 : 1) ? LIT : 0, i = (y * img.W + x) * 4; const g = up && o.glow && hash(cell, row, 79) > 0.45, w = wake(x, y); for (let k = 0; k < 3; k++) img.rgba[i + k] = w ? [0, [84, 116, 125], [150, 176, 178]][w][k] : g ? GLOW[k] : DEEP[k] + up; } }
/* a slow boat's wake: from her stern at x0,y0, going away along (dx,dy) for n pixels: two broken arms that part, and a few long marks lying along it between them */
const wakeOf = (x0, y0, dx, dy, half, n) => (x, y) => { const a = (x - x0) * dx + (y - y0) * dy; if (a < 0 || a > n) return 0; const c = (y - y0) * dx - (x - x0) * dy, b = Math.abs(c), w = half + a * 0.16, run = hash(Math.floor(a / 16), c > 0 ? 1 : 2, 81);
  if (Math.abs(b - w) < 1.2 && run > 0.2 + 0.6 * a / n) return 2; const lane = Math.floor((c + 200) / 6), u = a + hash(lane, 7, 83) * 60, cell = Math.floor(u / 44), at = (c + 200) - lane * 6; return b < w - 5 && a < n * 0.75 && at >= 2 && at < 3.3 && u - cell * 44 < 12 + 18 * hash(cell, lane, 84) && hash(cell, lane, 85) > 0.35 ? 1 : 0; };
/* foam: water pixels under and beside the hull's waterline, in runs of 5 to 12 pixels with gaps; the hull's own shade on the water one step darker */
function meet(s, id) { const { W, H, who, img } = s, w = (x, y) => x >= 0 && y >= 0 && x < W && y < H ? who[y * W + x] : 'edge', set = (x, y, c) => { const i = (y * W + x) * 4; img.rgba[i] = c[0]; img.rgba[i + 1] = c[1]; img.rgba[i + 2] = c[2]; };
  for (let x = 0; x < W; x++) { let y = H - 1; while (y >= 0 && who[y * W + x] !== id) y--; if (y < 0) continue; for (let k = 1; k <= 5; k++) if (w(x, y + k) === null) set(x, y + k, [48, 79, 91]); const run = Math.floor(x / 9), on = hash(run, 3, 5) > 0.35; if (on && w(x, y + 1) === null) set(x, y + 1, [150, 176, 178]); if (on && hash(run, 4, 5) > 0.6 && w(x, y + 2) === null) set(x, y + 2, [104, 134, 140]); } }
const DAWN = [0.979 * 0.862, 0.843 * 0.862, 0.736 * 0.862], GLOW = [150, 128, 112];
const dawn = (img) => { for (let i = 0; i < img.W * img.H; i++) for (let k = 0; k < 3; k++) img.rgba[i * 4 + k] = Math.round(img.rgba[i * 4 + k] * DAWN[k]); return img; };
module.exports = { paint, wakeOf, meet, dawn, DAWN, DEEP, hash };
