'use strict';
/* Outlines as sets of pixels, and how far two animals' shapes differ.  Shared by the outline sheet and the check. */
function shape(px, W, H, pv) { const s = new Set(); let a = 1e9, b = -1e9, t = 1e9, u = -1e9; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (px[(y * W + x) * 4 + 3] > 100) { const X = x - pv.x, Y = y - pv.y; s.add(X + ',' + Y); a = Math.min(a, X); b = Math.max(b, X); t = Math.min(t, Y); u = Math.max(u, Y); } return { s, a, b, t, u, w: b - a + 1, h: u - t + 1 }; }
/* laid foot on foot and shifted to the best fit sideways: the share of the joined area the two do not have in common */
function apart(p, q) { let best = 1; for (let dy = -3; dy <= 3; dy++) for (let dx = -8; dx <= 8; dx++) { let c = 0; for (const k of p.s) { const [x, y] = k.split(','); if (q.s.has((+x + dx) + ',' + (+y + dy))) c++; } best = Math.min(best, 1 - c / (p.s.size + q.s.size - c)); } return best; }
module.exports = { shape, apart };
