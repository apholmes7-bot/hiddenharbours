'use strict';
/* Measures used by the checks: Lab colour, and how much of two outlines is not shared at one width and the best fit. */
const { LIN, unlin, image, blit, bounds } = require('./util.cjs');
function lab(c) { const [r, g, b] = c.map((v) => LIN[Math.round(v)]), f = (t) => (t > 0.008856 ? Math.cbrt(t) : 7.787 * t + 16 / 116);
  const x = f((0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047), y = f(0.2126 * r + 0.7152 * g + 0.0722 * b), z = f((0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883); return [116 * y - 16, 500 * (x - y), 200 * (y - z)]; }
const dist = (a, b) => Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]);
function over(im, sea) { const m = [0, 0, 0]; let n = 0; for (let i = 0; i < im.w * im.h; i++) { const a = im.rgba[i * 4 + 3] / 255; if (!a) continue; n++; for (let k = 0; k < 3; k++) m[k] += unlin(LIN[sea[k]] * (1 - a) + LIN[im.rgba[i * 4 + k]] * a); } return m.map((v) => v / n); }
function mask(im, W) { const b = bounds(im), h = Math.max(1, Math.round(b.h * W / b.w)), o = new Uint8Array(W * h); for (let y = 0; y < h; y++) for (let x = 0; x < W; x++) o[y * W + x] = im.rgba[((b.y0 + Math.min(b.h - 1, Math.floor((y + 0.5) * b.h / h))) * im.w + b.x0 + Math.min(b.w - 1, Math.floor((x + 0.5) * b.w / W))) * 4 + 3] ? 1 : 0; return { w: W, h, o }; }
function unshared(a, b, W) { W = W || Math.max(bounds(a).w, bounds(b).w); const A = mask(a, W), B = mask(b, W); let best = 1; const at = (M, x, y) => (x < 0 || y < 0 || x >= M.w || y >= M.h ? 0 : M.o[y * M.w + x]);
  const R = Math.max(3, Math.round(W / 12)); for (let dy = -R - Math.abs(A.h - B.h); dy <= R + Math.abs(A.h - B.h); dy++) for (let dx = -R; dx <= R; dx++) { let i = 0, u = 0; for (let y = -30; y < Math.max(A.h, B.h) + 30; y++) for (let x = -R; x < W + R; x++) { const p = at(A, x, y), q = at(B, x + dx, y + dy); if (p || q) u++; if (p && q) i++; } if (1 - i / u < best) best = 1 - i / u; }
  return best; }
module.exports = { lab, dist, over, unshared };
