'use strict';
/* fold.cjs: one fold of the map. A fold is a sum (world to dot) and a set of loose layers drawn from the game's ground. */
const { Leaf, roll, textW, paper } = require('./kit.cjs'), { HIGH, LOW, ground } = require('./ground.cjs'), P = require('./pictures.cjs');

/** X = ax + k x, Y = ay - k y: x east and y north in the region's own metres, X right and Y down in dots of paper */
const sum = (ax, ay, k) => { const f = (x, y) => [ax + k * x, ay - k * y]; f.back = (X, Y) => [(X - ax) / k, (ay - Y) / k]; f.ax = ax; f.ay = ay; f.k = k; return f; };

/** what every dot stands on: 3 land, 2 flat bared at low water, 1 shoal, 0 deeper, and the height itself */
function survey(w, h, dot, G) { const H = new Float32Array(w * h), C = new Uint8Array(w * h); for (let Y = 0; Y < h; Y++) for (let X = 0; X < w; X++) { const [x, y] = dot.back(X, Y), z = G.inside(x, y) ? G.mean(x, y, 1 / dot.k) : -99; H[Y * w + X] = z; C[Y * w + X] = z >= HIGH ? 3 : z >= LOW ? 2 : z >= LOW - 1.5 ? 1 : 0; } tidy(C, w, h); return { w, h, H, C, z: (X, Y) => H[Math.max(0, Math.min(h - 1, Y)) * w + Math.max(0, Math.min(w - 1, X))], c: (X, Y) => X < 0 || Y < 0 || X >= w || Y >= h ? 0 : C[Y * w + X] }; }
/** crumbs under five dots take the kind around them: a pen does not draw them */
function tidy(C, w, h) { const seen = new Uint8Array(w * h); for (let s = 0; s < w * h; s++) if (!seen[s]) { const q = [s], c = C[s]; seen[s] = 1; let e = 0; for (let i = 0; i < q.length; i++) { const x = q[i] % w, y = q[i] / w | 0; for (const [X, Y] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) if (X >= 0 && Y >= 0 && X < w && Y < h) { const n = Y * w + X; if (C[n] === c) { if (!seen[n]) { seen[n] = 1; q.push(n); } } else e = C[n] + 1; } } if (q.length < 5 && e) for (const i of q) C[i] = e - 1; } }

const near = (S, X, Y, t) => t(S.c(X - 1, Y)) || t(S.c(X + 1, Y)) || t(S.c(X, Y - 1)) || t(S.c(X, Y + 1));
/** the sea at one state of the tide */
function water(S, low, k) { const L = new Leaf(S.w, S.h); for (let Y = 0; Y < S.h; Y++) for (let X = 0; X < S.w; X++) { const c = S.c(X, Y); if (c === 3) continue;
    if (low) { if (c === 2) { L.dot(X, Y, 'flat'); const r = roll(X, Y, 21); if (r < 0.030) L.dot(X, Y, 'tape'); else if (r < 0.036) L.dot(X, Y, 'cloth'); if (near(S, X, Y, q => q < 2)) L.dot(X, Y, 'blue'); } else if (c === 1) L.dot(X, Y, 'shoal'); }
    else { L.dot(X, Y, c >= 1 ? 'shoal' : null); if (c === 2 && near(S, X, Y, q => q < 2) && (X + Y) % 4 < 2) L.dot(X, Y, 'blue'); } }
  /* a second and third line outside the shore, as a pen shades water */
  const edge = low ? 2 : 3, far = dist(S, q => q >= edge, Math.round(9 * Math.max(1, k / 1.6))); for (let i = 0; i < far.length; i++) { const d = far[i], X = i % S.w, Y = i / S.w | 0, g = k > 2 ? 5 : 4; if (d === g && (X * 3 + Y) % 13 > 2) L.dot(X, Y, 'blue'); else if (d === g * 2 && (X + Y * 2) % 9 < 5) L.dot(X, Y, 'blue'); }
  return L; }
/** dots away from a kind of ground, up to m */
function dist(S, t, m) { const D = new Uint8Array(S.w * S.h); let q = []; for (let i = 0; i < D.length; i++) if (t(S.C[i])) { D[i] = 255; q.push(i); } for (let d = 1; d <= m; d++) { const n = []; for (const i of q) { const x = i % S.w, y = i / S.w | 0; for (const [X, Y] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) if (X >= 0 && Y >= 0 && X < S.w && Y < S.h && !D[Y * S.w + X]) { D[Y * S.w + X] = d; n.push(Y * S.w + X); } } q = n; } for (let i = 0; i < D.length; i++) if (D[i] === 255) D[i] = 0; return D; }

/** the land: wash, shore, cliffs, woods, brooks, ways, buildings, wharf */
function land(S, dot, A) { const L = new Leaf(S.w, S.h), k = dot.k, big = k > 2, at = p => dot(p[0], p[1]), all = q => q.map(at);
  for (let i = 0; i < S.C.length; i++) if (S.C[i] === 3) L.dot(i % S.w, i / S.w | 0, 'land');
  const dry = (X, Y) => S.c(Math.round(X), Math.round(Y)) === 3;
  /* woods: a flat wash under the trees that really stand there */
  const wood = new Leaf(S.w, S.h); for (const [, x, y] of A.trees) { const [X, Y] = dot(x, y); wood.oval(X, Y, 5.5 * k, 4.6 * k, 'square'); } for (let i = 0; i < wood.d.length; i++) if (wood.d[i] && S.C[i] === 3) L.d[i] = wood.d[i];
  /* heath and grass: short pen strokes, thin on the ground */
  for (let Y = 2; Y < S.h - 2; Y += big ? 9 : 6) for (let X = 2; X < S.w - 2; X += big ? 13 : 9) { const x = X + (roll(X, Y, 31) * 9 | 0), y = Y + (roll(X, Y, 32) * 6 | 0); if (roll(X, Y, 33) < 0.42 && dry(x, y) && dry(x + 2, y) && L.at(x, y) === 'land') { L.dot(x, y, 'cloth'); L.dot(x + 2, y, 'cloth'); if (big) { L.dot(x + 1, y - 1, 'cloth'); L.dot(x - 1, y - 1, 'cloth'); } } }
  /* cliffs: strokes down the face where the ground falls three metres in four */
  const cliff = [], m = 3 * k; for (let Y = 1; Y < S.h - 1; Y++) for (let X = 1; X < S.w - 1; X++) if (S.c(X, Y) === 3 && near(S, X, Y, q => q < 3)) { let hi = -99, lo = 99, hx = 0, hy = 0, lx = 0, ly = 0; for (let a = 0; a < 16; a++) { const u = Math.cos(a * Math.PI / 8), v = Math.sin(a * Math.PI / 8), z = S.z(Math.round(X + u * m), Math.round(Y + v * m)); if (z > hi) { hi = z; hx = u; hy = v; } if (z < lo) { lo = z; lx = u; ly = v; } } if (hi - lo > 3.4 && hi > 4.6) cliff.push([X, Y, lx - hx, ly - hy]); }
  for (let Y = 0; Y < S.h; Y++) for (let X = 0; X < S.w; X++) if (S.c(X, Y) === 3 && near(S, X, Y, q => q < 3)) L.dot(X, Y, 'ink');
  const taken = []; for (const [X, Y, u, v] of cliff) { const gap = big ? 5 : 3; if (taken.some(q => Math.hypot(q[0] - X, q[1] - Y) < gap)) continue; taken.push([X, Y]); const n = Math.hypot(u, v) || 1, len = big ? 6 : 3; L.line(X, Y, X - u / n * len, Y - v / n * len, 'inkLo'); }
  /* brooks and ponds */
  for (const b of A.brooks) { const p = all(b.pts.concat(b.out)); if (big) L.band(p, 2.2, 'blue'); else L.way(p, 'blue'); }
  for (const p of A.ponds) { const [X, Y] = at(p.at); L.oval(X, Y, p.radii[0] * k + (big ? 1 : 0.5), p.radii[1] * k + (big ? 1 : 0.5), 'blue'); L.oval(X, Y, p.radii[0] * k - 0.6, p.radii[1] * k - 0.6, 'shoal'); }
  /* ways: roads a pale band between two pen lines, footpaths a broken line */
  const standing = new Set(A.buildings.map(b => b.id)), gone = new Set(A.notStanding.map(b => 'walk_' + b.id)), ways = A.ways.concat(A.streets.filter(s => !gone.has(s.id))).filter(w => !/bar_walk|slip_road|strand_road/.test(w.id));
  const roads = ways.filter(w => w.width >= 2.4 && !/yard/.test(w.id)), foot = ways.filter(w => w.width < 2.4 && !/yard|garden|hens|woodshed/.test(w.id) || /yard/.test(w.id) && false);
  if (big) { for (const w of ways.filter(w => /garden_row|garden_walk|hens|woodshed/.test(w.id) || (w.width < 2.4 && w.width >= 1.3))) L.band(all(w.pts), Math.max(2, w.width * k * 0.7), 'tape'); for (const w of foot) if (w.width < 1.3) L.way(all(w.pts), 'earth', [3, 2]); }
  else for (const w of foot) if (!/^walk_|square|green|ginnys_(c|n)/.test(w.id)) L.way(all(w.pts), 'earth', [2, 2]);
  /* on the big fold a road is as wide as its worn middle, which the game paints narrower than the plan's figure */
  const wide = w => w.width * k * (/^road/.test(w.id) ? 0.5 : 0.7), walk = A.ways.find(w => /bar_walk/.test(w.id)).pts.filter(p => p[0] > -70);
  if (big) L.band(all(walk), 4, 'flat');
  for (const w of roads) L.band(all(w.pts), big ? wide(w) + 2 : w.width * k + 1.6, 'earth'); for (const w of roads) L.band(all(w.pts), big ? wide(w) : Math.max(1.5, w.width * k - 0.7), 'flat');
  if (big) for (const w of ways.filter(w => w.width === 1.5 && /green_walk|east_walk|farm_walk|bluff|shore_walk|garden_walk|barren|plot_path/.test(w.id) || /^walk_/.test(w.id))) L.band(all(w.pts), 3, 'flat');
  if (big && A.square) L.poly(all(A.square), 'flat');
  /* fences, village fold only */
  if (big) for (const n in A.fences) { const f = A.fences[n]; for (let i = 0; i + 1 < f.length; i++) if (Math.hypot(f[i][0] - f[i + 1][0], f[i][1] - f[i + 1][1]) < 3.6) L.line(...dot(...f[i]), ...dot(...f[i + 1]), 'pencilLo', [2, 1]); }
  /* trees */
  if (big) { for (const [n, x, y] of A.trees.slice().sort((a, b) => b[2] - a[2])) tree(L, ...dot(x, y).map(Math.round), /Spruce|Pine|Fir|Cedar|Larch/.test(n)); }
  else { const put = []; for (const [n, x, y] of A.trees.slice().sort((a, b) => roll(a[1] * 9, a[2] * 9, 4) - roll(b[1] * 9, b[2] * 9, 4))) { const [X, Y] = dot(x, y).map(Math.round); if (put.some(q => Math.hypot(q[0] - X, (q[1] - Y) * 1.2) < 6)) continue; put.push([X, Y, /Spruce|Pine|Fir|Cedar|Larch/.test(n)]); } for (const [X, Y, c] of put.sort((a, b) => a[1] - b[1])) small(L, X, Y, c); }
  /* buildings: the ground each one truly covers. The places of the first week are red. */
  for (const b of A.buildings) { const p = all(b.outline), wk = FIRST.has(b.id); if (big) { L.poly(p, wk ? 'ribbon' : 'pencil'); const x = p.map(q => q[0]), y = p.map(q => q[1]), my = (Math.min(...y) + Math.max(...y)) / 2; const t = new Leaf(S.w, S.h); t.poly(p, 'ink'); for (let Y = Math.floor(Math.min(...y)); Y < my; Y++) for (let X = Math.floor(Math.min(...x)); X <= Math.max(...x) + 1; X++) if (t.at(X, Y)) L.dot(X, Y, wk ? 'stamp' : 'pencilLo'); } else L.poly(p, wk ? 'ribbon' : 'inkLo'); }
  for (const [x0, y0, x1, y1] of A.wharf.decks) { const [X0, Y0] = dot(x0, y1), [X1, Y1] = dot(x1, y0); L.fill(Math.round(X0), Math.round(Y0), Math.max(1, Math.round(X1) - Math.round(X0)), Math.max(3, Math.round(Y1) - Math.round(Y0)), 'ribbon'); if (big) { for (let X = Math.round(X0) + 2; X < X1; X += 3) L.fill(X, Math.round(Y0) + 1, 1, Math.round(Y1) - Math.round(Y0) - 2, 'stamp'); } }
  return L; }
const FIRST = new Set(['school', 'general_store', 'ginny_cottage']);
function tree(L, X, Y, c) { if (c) { for (let j = 0; j < 9; j++) { const r = [0, 0, 1, 1, 2, 1, 2, 3, 3][j]; L.fill(X - r, Y - 9 + j, r * 2 + 1, 1, 'teal3'); if (r) L.fill(X + 1, Y - 9 + j, r, 1, 'teal1'); } L.fill(X, Y, 1, 2, 'earth'); } else { L.oval(X, Y - 5, 3.6, 3.4, 'teal3'); L.oval(X + 1, Y - 4, 2.4, 2.4, 'teal2'); L.fill(X, Y - 1, 1, 3, 'earth'); } }
function small(L, X, Y, c) { if (c) L.art(['..A..', '..A..', '.AAb.', '.AAb.', 'AAAbb', '..e..'], { A: 'teal3', b: 'teal1', e: 'earth' }, X - 2, Y - 5); else L.art(['.AA..', 'AAAb.', 'AAbb.', '.bb..', '.e...'], { A: 'teal3', b: 'teal1', e: 'earth' }, X - 2, Y - 4); }

/** channel buoys, as the chart shows them */
function buoys(L, dot, A, big) { for (const b of A.buoys) { const [X, Y] = dot(...b.at).map(Math.round), s = /\.s\d$/.test(b.id), c = s ? 'red' : /\.p\d$/.test(b.id) ? 'teal2' : 'goldLo'; L.fill(X - 1, Y - 3, 3, 3, c); L.dot(X, Y - 4, c); L.fill(X - 2, Y, 5, 1, 'pencil'); } }
/** soundings: metres of water at low tide, read off the ground */
function depths(L, dot, G, spots) { const out = []; for (const [x, y] of spots) { const d = LOW - G.mean(x, y, 3), t = d.toFixed(1), [X, Y] = dot(x, y); const b = L.text(t, X - textW(t) / 2, Y - 3, 'inkLo'); out.push(Object.assign(b, { t, at: [x, y], depth: d })); } return out; }
function compass(L, X, Y, r) { L.ring(X, Y, r, 'blue'); L.ring(X, Y, r - 3, 'blue'); for (let a = 0; a < 32; a++) { const u = Math.sin(a * Math.PI / 16), v = -Math.cos(a * Math.PI / 16), q = a % 8 === 0 ? 7 : a % 4 === 0 ? 5 : 3; L.line(X + u * r, Y + v * r, X + u * (r - q), Y + v * (r - q), 'blue'); } L.poly([[X, Y - r + 4], [X + 4, Y], [X, Y + 2], [X - 4, Y]], 'red'); L.poly([[X, Y + r - 5], [X + 3, Y], [X - 3, Y]], 'inkLo'); L.text('N', X - 1.5, Y - r - 9, 'ink'); }
function scaleBar(L, X, Y, k, step, n) { for (let i = 0; i < n; i++) { L.fill(X + Math.round(i * step * k), Y, Math.round(step * k), 3, i % 2 ? 'pageHi' : 'ink'); } L.frame(X, Y, Math.round(n * step * k), 3, 'ink'); for (let i = 0; i <= n; i++) { const t = String(i * step); L.text(t, X + Math.round(i * step * k) - textW(t) / 2, Y - 9, 'ink'); } L.text('metres', X + Math.round(n * step * k) + 10, Y - 3, 'ink'); }
/** a dotted line from a word to its place */
function lead(L, t, [x, y], [X, Y]) { const w = textW(t), over = Y > y + 8 || Y < y, sx = over ? Math.max(x + 2, Math.min(x + w - 2, X)) : X > x ? x + w + 2 : x - 3, sy = Y > y + 8 ? y + 10 : Y < y ? y - 2 : y + 4; L.line(sx, sy, X, Y, 'inkLo', [1, 1]); }
/** the staked walk over the bar: it only shows when the bar is dry */
function barWalk(L, S, dot, A) { const t = new Leaf(S.w, S.h); t.way(A.ways.find(w => /bar_walk/.test(w.id)).pts.filter(p => p[0] > -322 && p[0] < -58).map(p => dot(...p)), 'earth', dot.k > 2 ? [5, 4] : [3, 3]); for (let i = 0; i < t.d.length; i++) if (t.d[i] && S.C[i] === 2) L.d[i] = t.d[i]; return L; }
module.exports = { barWalk, lead, sum, survey, water, land, buoys, depths, compass, scaleBar, dist, FIRST, near, paper, tidy, tree, small };