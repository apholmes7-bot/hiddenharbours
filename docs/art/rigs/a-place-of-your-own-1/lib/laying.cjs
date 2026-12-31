'use strict';
/* laying.cjs: what shows while the lot is being laid out: the marks on the squares, the ghost of the piece in hand, and stakes and string round the lot.
   A mark is told by its SHAPE first and its colour second: a closed frame fits, a cross does not. The two colours, pale blue and orange, also stay apart
   for every common kind of colour-blindness, and by lightness alone. Solid or clear, nothing between: the grass shows through the open part. */
const K = require('./kit.cjs'), { box, stick, def } = K, rgb = (h) => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
const TONE = { free: ['#a9b183', '#3a4128'], fits: ['#c4ecf6', '#1f4a5e'], no: ['#dc6f28', '#4f1e0c'], stand: ['#c4ecf6', '#1f4a5e'] };
/* which part of a mark lies at u east, v north of the middle of its square: 0 clear, 1 the light line, 2 its dark edge */
const MARK = {
  free: (u, v) => { const a = Math.abs(u), b = Math.abs(v), d = Math.max(a, b), q = Math.min(a, b); return d < 0.45 && d > 0.38 && q > 0.3 ? 1 : 0; },
  fits: (u, v) => { const d = Math.max(Math.abs(u), Math.abs(v)); return d < 0.47 && d > 0.34 ? 1 : d <= 0.34 && d > 0.28 ? 2 : 0; },
  no: (u, v) => { const d = Math.max(Math.abs(u), Math.abs(v)), x = Math.min(Math.abs(u - v), Math.abs(u + v)); return d < 0.45 && x < 0.13 ? 1 : d < 0.47 && x < 0.22 ? 2 : 0; },
  // an arrow head on the square where the person will stand, pointing the way they will face (north of it, toward the piece)
  stand: (u, v) => { const t = 0.3 - v, w = Math.abs(u); return t > 0 && w < t * 0.8 && t < 0.6 && !(w < (t - 0.26) * 0.8) ? 1 : t > -0.07 && w < t * 0.8 + 0.09 && t < 0.66 && !(w < (t - 0.32) * 0.8) ? 2 : 0; } };
const mem = new Map();
function square(kind, cell) { const id = kind + cell; if (mem.has(id)) return mem.get(id); const a = (4 - cell) * Math.PI / 4, c = Math.cos(a), s = Math.sin(a), R = 24, w = R * 2, h = 32, py = 16, o = { w, h, px: R, py, rgba: new Uint8Array(w * h * 4) }, T = TONE[kind].map(rgb); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const e = (x + 0.5 - R) / 32, n = -(y + 0.5 - py) / 32 / K.NSK, m = MARK[kind](e * c + n * s, -e * s + n * c); if (m) o.rgba.set([...T[m - 1], 255], (y * w + x) * 4); } mem.set(id, o); return o; }
/* THE GHOST: the piece's own picture in four flat tones, by the lightness of each pixel. One that does not fit has clear bars cut through it as well.
   The game can do this to any sheet with these eight colours, so no ghost needs a picture of its own */
const GHOST = { fits: ['#2c5f75', '#4f8ea6', '#86c0d4', '#c4ecf6'], no: ['#6b2a12', '#a34a1e', '#cc6526', '#e88a45'], steps: [70, 115, 165], bar: [12, 4] };
function ghost(s, ok) { const P = GHOST[ok ? 'fits' : 'no'].map(rgb), o = { w: s.w, h: s.h, px: s.px, py: s.py, rgba: new Uint8Array(s.rgba.length) }; for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const i = (y * s.w + x) * 4; if (!s.rgba[i + 3]) continue; if (!ok && K.md(x - s.px + y - s.py, GHOST.bar[0]) < GHOST.bar[1]) continue; const l = s.rgba[i] * 0.3 + s.rgba[i + 1] * 0.59 + s.rgba[i + 2] * 0.11, k = GHOST.steps.filter(q => l >= q).length; o.rgba.set([...P[k], 255], i); } return o; }

/* STAKES AND STRING: they stand in the ring of squares just outside the lot, on the same line as the fence, so a fence piece can take their place later */
const line = (C, a, b, along, sag) => { const N = 4, at = (t) => { const u = a + (b - a) * t, z = 0.42 - (sag || 0) * 4 * t * (1 - t); return along === 'e' ? [u, 0, z] : [0, u, z]; }; for (let i = 0; i < N; i++) stick(C, at(i / N), at((i + 1) / N), 0.045, 'apFence', { b: 1 }); }, stake = (C, rag) => { box(C, -0.045, 0.045, -0.045, 0.045, 0, 0.58, 'apNew', { topB: 1 }); if (rag) { box(C, -0.06, 0.06, -0.06, 0.06, 0.4, 0.47, 'apRed'); box(C, 0.05, 0.17, -0.02, 0.02, 0.27, 0.46, 'apRed', { b: 1 }); } };
const M = (n) => ({ name: n, sq: [1, 1], h: 0.6, solid: [] });
def('string', M('String'), (C) => line(C, -0.5, 0.5, 'e'));
def('stringStake', M('String at a stake'), (C) => { line(C, -0.5, 0.5, 'e'); stake(C); });
def('stringCorner', M('String at a corner stake'), (C) => { line(C, 0, 0.5, 'e'); line(C, 0, 0.5, 'n'); stake(C, true); });
def('stringEnd', M('String, end stake'), (C) => { line(C, -0.5, 0, 'e'); stake(C, true); });
module.exports = { square, ghost, GHOST, MARK, TONE };
