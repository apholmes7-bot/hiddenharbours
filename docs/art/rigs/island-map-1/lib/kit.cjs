'use strict';
/* kit.cjs: the letters, the paper and the colours, taken from the notebook kit and the paper chart, and a small ink canvas.
   A canvas holds the NAME of a colour in every dot, never a colour, so day and lamp light are one drawing. */
const fs = require('fs'), path = require('path'), vm = require('vm'), png = require('./png.cjs');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const ctx = vm.createContext({ console }); ctx.window = ctx;
for (const f of ['dialogueBubbleRig.js', 'isoSolid.js', 'notebookRig3.js']) vm.runInContext(fs.readFileSync(path.join(ROOT, 'docs/art/rigs/notebook-kit/Art', f), 'utf8'), ctx, { filename: f });
const NB = ctx.NotebookKit, D = NB.DAY, N = NB.NIGHT, G = NB.GOLD;

/* name: [by day, by lamp]. n() is a notebook colour, the hex pairs are the paper chart's own day and night cells. */
const n = k => [D[k], N[k]];
const INK = {
  page: n('page'), pageHi: n('pageHi'), pageLo: n('pageLo'), gutter: n('gutter'), edge: n('edge'), edgeLo: n('edgeLo'), rule: n('rule'), square: n('square'), margin: n('margin'),
  ink: n('ink'), inkLo: n('inkLo'), pencil: n('pencil'), pencilLo: n('pencilLo'), tape: n('tape'), cloth: n('cloth'), shadow: n('shadow'), stamp: n('stamp'), stampLo: n('stampLo'), ribbon: n('ribbon'), ribbonLo: n('ribbonLo'),
  teal0: [D.cover[0], N.cover[0]], teal1: [D.cover[1], N.cover[1]], teal2: [D.cover[2], N.cover[2]], teal3: [D.cover[3], N.cover[3]],
  gold: [G[2], G[1]], goldLo: [G[1], G[0]],
  land: ['#d8c39a', '#8a6f4e'], flat: ['#f3ead2', '#b49a74'], shoal: ['#cfe2e8', '#7a8892'], blue: ['#4a8aa6', '#4a8aa6'], red: ['#b3372a', '#6e1f16'], earth: ['#8a6f4e', '#635947'],
};
const NAMES = Object.keys(INK), ID = Object.fromEntries(NAMES.map((k, i) => [k, i + 1]));
const hex = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
/** colour name -> what it is under each light, to be checked against the kits' own files */
const LIGHTS = ['day', 'lamp'];

class Leaf {
  constructor(w, h) { this.w = w; this.h = h; this.d = new Uint8Array(w * h); }
  dot(x, y, c) { x = Math.round(x); y = Math.round(y); if (x >= 0 && y >= 0 && x < this.w && y < this.h) this.d[y * this.w + x] = c ? ID[c] || bad(c) : 0; }
  at(x, y) { return x < 0 || y < 0 || x >= this.w || y >= this.h ? null : this.d[y * this.w + x] ? NAMES[this.d[y * this.w + x] - 1] : null; }
  fill(x, y, w, h, c) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) this.dot(x + i, y + j, c); }
  frame(x, y, w, h, c) { this.fill(x, y, w, 1, c); this.fill(x, y + h - 1, w, 1, c); this.fill(x, y, 1, h, c); this.fill(x + w - 1, y, 1, h, c); }
  /** a one-dot line; dash = [on, off]; carry the returned phase into the next stretch */
  line(x0, y0, x1, y1, c, dash, phase) { x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1); const k = Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0)), t = dash ? dash[0] + dash[1] : 1; let p = phase || 0; for (let i = phase ? 1 : 0; i <= k; i++) { if (!dash || p % t < dash[0]) this.dot(x0 + (k ? (x1 - x0) * i / k : 0), y0 + (k ? (y1 - y0) * i / k : 0), c); p++; } return p; }
  way(pts, c, dash) { let p = 0; for (let i = 0; i + 1 < pts.length; i++) p = this.line(...pts[i], ...pts[i + 1], c, dash, p); }
  /** a way of a true width */
  band(pts, w, c) { const r = w / 2; for (let i = 0; i + 1 < pts.length; i++) { const [ax, ay] = pts[i], [bx, by] = pts[i + 1], L = Math.hypot(bx - ax, by - ay) || 1; for (let y = Math.floor(Math.min(ay, by) - r); y <= Math.max(ay, by) + r; y++) for (let x = Math.floor(Math.min(ax, bx) - r); x <= Math.max(ax, bx) + r; x++) { const t = Math.max(0, Math.min(1, ((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / (L * L))); if (Math.hypot(x - ax - (bx - ax) * t, y - ay - (by - ay) * t) < r) this.dot(x, y, c); } } }
  poly(pts, c) { const ys = pts.map(p => p[1]); for (let y = Math.floor(Math.min(...ys)); y <= Math.ceil(Math.max(...ys)); y++) { const q = []; pts.forEach((a, i) => { const b = pts[(i + 1) % pts.length]; if ((a[1] <= y) !== (b[1] <= y)) q.push(a[0] + (y - a[1]) * (b[0] - a[0]) / (b[1] - a[1])); }); q.sort((a, b) => a - b); for (let i = 0; i + 1 < q.length; i += 2) for (let x = Math.ceil(q[i] - 0.5); x <= Math.floor(q[i + 1] + 0.5); x++) this.dot(x, y, c); } }
  oval(cx, cy, rx, ry, c) { for (let y = Math.floor(cy - ry); y <= cy + ry; y++) for (let x = Math.floor(cx - rx); x <= cx + rx; x++) if (((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1) this.dot(x, y, c); }
  ring(cx, cy, r, c) { for (let y = Math.floor(cy - r - 1); y <= cy + r + 1; y++) for (let x = Math.floor(cx - r - 1); x <= cx + r + 1; x++) if (Math.abs(Math.hypot(x - cx, y - cy) - r) < 0.5) this.dot(x, y, c); }
  /** the notebook's letters at their true size; clear = a colour laid under the word so ink lines do not run through it */
  text(s, x, y, c, clear) { const me = this, w = NB.textW(s, 1); x = Math.round(x); y = Math.round(y); if (clear) { const m = new Set(); const pen = { set fillStyle(v) {}, fillRect(X, Y) { for (let j = -1; j < 2; j++) for (let i = -1; i < 2; i++) m.add((Y + j) * me.w + X + i); } }; NB.text(pen, s, x, y, 1, '#000000'); for (const k of m) this.dot(k % this.w, Math.floor(k / this.w), clear); }
    NB.text({ set fillStyle(v) {}, fillRect(X, Y, W, H) { me.fill(X, Y, W, H, c); } }, s, x, y, 1, '#000000'); return { x, y, w, h: 8 }; }
  /** rows of letters, key = letter to colour name */
  art(rows, key, X, Y) { rows.forEach((r, y) => { for (let x = 0; x < r.length; x++) if (key[r[x]]) this.dot(X + x, Y + y, key[r[x]]); }); }
  over(o, X, Y) { X = X || 0; Y = Y || 0; for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const v = o.d[y * o.w + x], i = x + X, j = y + Y; if (v && i >= 0 && j >= 0 && i < this.w && j < this.h) this.d[j * this.w + i] = v; } return this; }
  copy() { const o = new Leaf(this.w, this.h); o.d.set(this.d); return o; }
  /** to a picture under one light */
  lit(light) { const t = LIGHTS.indexOf(light), c = NAMES.map(k => hex(INK[k][t])), o = new Uint8Array(this.d.length * 4); for (let i = 0; i < this.d.length; i++) if (this.d[i]) { const q = c[this.d[i] - 1]; o[i * 4] = q[0]; o[i * 4 + 1] = q[1]; o[i * 4 + 2] = q[2]; o[i * 4 + 3] = 255; } return { w: this.w, h: this.h, rgba: o }; }
}
function bad(c) { throw new Error('no colour called ' + c); }
/* the same roll every time for the same place */
const roll = (x, y, s) => { let h = Math.imul(x | 0, 374761393) ^ Math.imul(y | 0, 668265263) ^ Math.imul(s | 0, 2147483647); h = Math.imul(h ^ h >>> 13, 1274126177); return ((h ^ h >>> 16) >>> 0) / 4294967296; };
const textW = s => NB.textW(s, 1);
/** paper: the notebook's page, faint fibres, a worn edge, and the folds it was put away on */
function paper(w, h, folds) { const p = new Leaf(w, h); p.fill(0, 0, w, h, 'page');
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const r = roll(x, y, 7); if (r < 0.010) { const len = 2 + (roll(x, y, 8) * 4 | 0); for (let i = 0; i < len; i++) p.dot(x + i, y, r < 0.006 ? 'pageHi' : 'pageLo'); } }
  for (const x of (folds || { x: [] }).x) for (let y = 0; y < h; y++) { p.dot(x, y, roll(x, y >> 1, 3) < 0.82 ? 'pageLo' : 'shadow'); p.dot(x + 1, y, 'pageHi'); }
  for (const y of (folds || { y: [] }).y || []) for (let x = 0; x < w; x++) { p.dot(x, y, roll(x >> 1, y, 3) < 0.82 ? 'pageLo' : 'shadow'); p.dot(x, y + 1, 'pageHi'); }
  p.frame(0, 0, w, h, 'edgeLo'); p.fill(1, 1, w - 2, 1, 'pageHi'); p.fill(1, 1, 1, h - 2, 'pageHi');
  for (const [x, y] of [[0, 0], [w - 1, 0], [0, h - 1], [w - 1, h - 1]]) p.dot(x, y, null);
  for (let x = 6; x < w - 6; x++) if (roll(x, 0, 11) < 0.012) p.dot(x, 0, null); for (let x = 6; x < w - 6; x++) if (roll(x, 1, 11) < 0.012) p.dot(x, h - 1, null);
  return p; }
module.exports = { KIT, ROOT, NB, INK, NAMES, ID, LIGHTS, Leaf, roll, textW, paper, png };