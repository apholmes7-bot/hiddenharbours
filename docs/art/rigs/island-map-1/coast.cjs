'use strict';
/* coast.cjs: the four shores the game holds, in the frame they share. Coastline and names only; bare paper where nothing is known. */
const { Leaf, textW, paper } = require('./lib/kit.cjs'), { REGIONS, HIGH, LOW, ground } = require('./lib/ground.cjs'), F = require('./lib/fold.cjs'), dot = require('./lib/frames.cjs').coast, NAMES = require('./data/coast.json').names, W = 632, H = 356;
const IDS = ['st_peters', 'nine_mile_creek', 'cumberland', 'rice_point'];
function sheet() { const Z = new Float32Array(W * H).fill(-99), K = new Uint8Array(W * H).fill(9), m = 1 / dot.k;
  for (let Y = 12; Y < H - 12; Y++) for (let X = 12; X < W - 12; X++) { const [x, y] = dot.back(X, Y); for (const id of IDS) { const r = REGIONS[id], u = x - r.origin[0], v = y - r.origin[1]; if (Math.abs(u) <= r.size[0] / 2 && Math.abs(v) <= r.size[1] / 2) { const z = ground(id).mean(u, v, m); Z[Y * W + X] = z; K[Y * W + X] = z >= HIGH ? 3 : z >= LOW ? 2 : z >= LOW - 1.5 ? 1 : 0; break; } } }
  F.tidy(K, W, H); const S = { w: W, h: H, C: K }, at = (X, Y) => X < 0 || Y < 0 || X >= W || Y >= H ? 9 : K[Y * W + X], next = (X, Y, t) => [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => t(at(X + a, Y + b)));
  const wet = c => c < 3, far = (t, n) => { const D = new Int16Array(W * H).fill(-1); let q = []; for (let i = 0; i < K.length; i++) if (t(K[i])) { D[i] = 0; q.push(i); } for (let d = 1; d <= n; d++) { const e = []; for (const i of q) for (const j of [i - 1, i + 1, i - W, i + W]) if (j >= 0 && j < D.length && D[j] < 0) { D[j] = d; e.push(j); } q = e; } return D; };
  const inland = far(wet, 7), off = far(c => c === 2 || c === 3, 7), L = new Leaf(W, H), A = new Leaf(W, H);
  for (let Y = 0; Y < H; Y++) for (let X = 0; X < W; X++) { const i = Y * W + X, c = K[i]; if (c === 9) continue;
    if (c === 3) { const d = inland[i]; if (d > 0 && d <= 7) L.dot(X, Y, 'land'); if (next(X, Y, wet)) L.dot(X, Y, 'ink'); }
    else if (c === 2) { A.dot(X, Y, 'flat'); if (next(X, Y, k => k < 2)) A.dot(X, Y, 'blue'); }
    else { if (off[i] >= 0 && off[i] <= 3) A.dot(X, Y, 'shoal'); if (off[i] === 5 && X % 5 < 3) A.dot(X, Y, 'blue'); if (off[i] === 7 && X % 7 < 2) A.dot(X, Y, 'blue'); } }
  const f = new Leaf(W, H), N = new Leaf(W, H), words = [], say = (t, x, y, c, id, clear) => words.push(Object.assign(N.text(t, x, y, c, clear), { t, id }));
  f.frame(9, 9, W - 18, H - 18, 'ink'); f.frame(11, 11, W - 22, H - 22, 'inkLo');
  N.frame(24, 24, 170, 34, 'ink'); N.frame(26, 26, 166, 30, 'inkLo'); const mid = (t, y, c) => say(t, 24 + (170 - textW(t)) / 2, y, c, 'title' + y); mid('THE HOME SHORES', 32, 'ink'); mid('as far as anyone has drawn', 43, 'inkLo');
  for (const n of NAMES) say(n.text, n.dot[0], n.dot[1], n.tone, n.id);
  [['shore at high water', 'ink'], ['bares at low water', 'blue']].forEach(([t, c], i) => { N.fill(28, 70 + i * 12, 14, 6, i ? 'flat' : 'land'); N.fill(28, 76 + i * 12, 14, 1, c); say(t, 48, 69 + i * 12, 'ink', 'key' + i); });
  F.compass(N, 580, 52, 16); F.scaleBar(N, 420, 60, dot.k, 100, 4);
  return { w: W, h: H, dot, layers: { paper: paper(W, H, { x: [210, 421], y: [178] }), water_low: A, water_high: A, land: L, frame: f, names: N }, words, S }; }
module.exports = { sheet, dot, IDS };