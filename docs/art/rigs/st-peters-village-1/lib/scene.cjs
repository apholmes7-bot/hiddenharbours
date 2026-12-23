'use strict';
/* scene.cjs: composes a view of the village as the game would frame it, from sprites at world positions (32 px a world unit both
   ways, y north). It is a STAND-IN for the game's renderer: the ground is drawn from today's terrain tiles and simple surfaces,
   the light is one tint a time of day plus lit windows and lamp pools, no wind, no water, no sun shadows from buildings (the
   game's St Peters buildings cast none). Every pixel remembers what it is, so the checks can measure how much plain ground shows. */
const H = require('./host.cjs');
const K = { grass: 0, dirt: 1, gravel: 2, laid: 3, thing: 4, tuft: 5, snow: 6 };
const hsh = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
const rgb = (h) => [parseInt(h.slice(1, 3), 16), parseInt(h.slice(3, 5), 16), parseInt(h.slice(5, 7), 16)], T = 'Assets/_Project/Art/Terrain/', G = 'Assets/_Project/Art/Sprites/Grass/GrassTuft_';
const NS = 0.6428;                                                      // world units a metre of ground going north
const STONE = { flag: ['#b5b2a7', '#a29f95', '#8e8b82'], cobble: ['#9a9284', '#898174', '#776f64', '#a59d90'], setts: ['#8d8f8c', '#7d807e', '#6e7170'] }, JOINT = { flag: '#5d6a45', cobble: '#574b3e', setts: '#4c4a45' };
/* one ground texel; X, Y are world pixels (32 a unit, Y down) */
function surf(kind, X, Y, winter) {
  const tile = (n) => { const t = H.readPng(T + n + '.png'), i = ((((Y % t.h) + t.h) % t.h) * t.w + (((X % t.w) + t.w) % t.w)) * 4; return [t.rgba[i], t.rgba[i + 1], t.rgba[i + 2]]; };
  if (kind === 'grass') { if (!winter) return tile('Grass'); const c = tile('Grass'), l = (c[0] + c[1] + c[2]) / 3; return l < 62 ? [206, 216, 224] : [226, 233, 238]; }
  let c; if (kind === 'dirt' || kind === 'trod') c = tile('Path');
  else if (kind === 'gravel') { const a = Math.floor(X / 6), b = Math.floor(Y / 4), q = hsh(a, b, 3); c = q < 0.05 && X % 6 > 1 && Y % 4 > 1 ? rgb('#b4ab97') : q > 0.96 && X % 6 > 1 && Y % 4 > 1 ? rgb('#7f7564') : rgb('#9e9481'); }
  else { const sz = kind === 'flag' ? [26, 14] : kind === 'cobble' ? [9, 6] : [11, 6], r = Math.floor(Y / sz[1]), ox = Math.floor(hsh(r, 1, 9) * sz[0]), q = Math.floor((X + ox) / sz[0]), u = X + ox - q * sz[0], v = Y - r * sz[1], g = STONE[kind], k = hsh(q, r, 21);
    const cor = (u === 1 || u === sz[0] - 1) && (v === 1 || v === sz[1] - 1); c = u < 1 || v < 1 || cor ? rgb(JOINT[kind]) : rgb(g[Math.floor(k * g.length)]); }
  if (winter) c = c.map((v, i) => Math.round(v * [0.72, 0.76, 0.84][i])); return c; }
const CLASS = { grass: K.grass, dirt: K.dirt, trod: K.dirt, gravel: K.gravel, flag: K.laid, cobble: K.laid, setts: K.laid };
/* distance in ground metres from a world point to a polyline */
function distTo(pts, x, y) { let b = 1e9; for (let i = 0; i + 1 < pts.length; i++) { const ax = pts[i][0], ay = pts[i][1] / NS, bx = pts[i + 1][0], by = pts[i + 1][1] / NS, py = y / NS, dx = bx - ax, dy = by - ay, L = dx * dx + dy * dy || 1e-9, t = Math.max(0, Math.min(1, ((x - ax) * dx + (py - ay) * dy) / L)); b = Math.min(b, Math.hypot(x - ax - t * dx, py - ay - t * dy)); } return b; }
function inPoly(P, x, y) { let k = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) if ((P[i][1] > y) !== (P[j][1] > y) && x < (P[j][0] - P[i][0]) * (y - P[i][1]) / (P[j][1] - P[i][1]) + P[i][0]) k = !k; return k; }
const RANK = { trod: 1, dirt: 2, gravel: 3, flag: 4, cobble: 5, setts: 6 };
/* view = { c: [x, y], w, h } in world units; W = { paths: [{pts, width, surface}], areas: [{poly, surface}], items: [{ spr, x, y, sort, ground, flip }], lamps: [[x, y, r]] } */
function compose(view, W, o) { o = o || {}; const w = Math.round(view.w * 32), h = Math.round(view.h * 32), X0 = Math.round((view.c[0] - view.w / 2) * 32), Y0 = Math.round(-(view.c[1] + view.h / 2) * 32), px = new Uint8Array(w * h * 4), cl = new Uint8Array(w * h), em = new Uint8Array(w * h), who = new Int32Array(w * h).fill(-1);
  const COVER = o.winter ? 0.8 : 0, SNOW = [[236, 241, 245], [214, 224, 232], [186, 201, 215], [160, 178, 197]];
  const near = W.paths.filter(p => p.pts.length > 1);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = X0 + x, Y = Y0 + y, wx = (X + 0.5) / 32, wy = -(Y + 0.5) / 32, j = (hsh(X >> 2, Y >> 2, 77) - 0.5) * 0.28; let s = 'grass', r = 0;
    for (const p of near) { const k = RANK[p.surface]; if (k <= r) continue; const q = p.b || (p.b = [Math.min(...p.pts.map(a => a[0])) - 3, Math.max(...p.pts.map(a => a[0])) + 3, Math.min(...p.pts.map(a => a[1])) - 3, Math.max(...p.pts.map(a => a[1])) + 3]); if (wx < q[0] || wx > q[1] || wy < q[2] || wy > q[3]) continue; if (distTo(p.pts, wx, wy) < p.width / 2 + j) { s = p.surface; r = k; } }
    for (const a of W.areas || []) { const k = RANK[a.surface]; if (k <= r) continue; if (inPoly(a.poly, wx + j * 0.6, wy + j * 0.4)) { s = a.surface; r = k; } }
    const c = surf(s, X, Y, o.winter), i = (y * w + x) * 4; px[i] = c[0]; px[i + 1] = c[1]; px[i + 2] = c[2]; px[i + 3] = 255; cl[y * w + x] = o.winter && s === 'grass' ? K.snow : CLASS[s]; }
  const put = (s, wx, wy, flip, k, id) => { const L = Math.round(wx * 32) - s.px - X0, Tp = Math.round(-wy * 32) - s.py - Y0; for (let y = 0; y < s.h; y++) { const Yy = Tp + y; if (Yy < 0 || Yy >= h) continue; for (let x = 0; x < s.w; x++) { const i = (y * s.w + (flip ? s.w - 1 - x : x)) * 4; if (s.rgba[i + 3] < 128) continue; const Xx = L + x; if (Xx < 0 || Xx >= w) continue; const j = Yy * w + Xx, sn = COVER && s.snow ? s.snow[i >> 2] : 0, q = (sn & 63) && (sn & 63) <= COVER * 63 ? SNOW[sn >> 6] : null; px[j * 4] = q ? q[0] : s.rgba[i]; px[j * 4 + 1] = q ? q[1] : s.rgba[i + 1]; px[j * 4 + 2] = q ? q[2] : s.rgba[i + 2]; if (k != null) cl[j] = k; em[j] = s.emit ? s.emit[i >> 2] : 0; who[j] = id; } } };
  // today's grass: a thin scatter of the game's own tufts, only on open grass (the same scatter before and after)
  if (!o.winter && o.tufts !== false) { const N = ['MeadowShortA', 'MeadowShortB', 'MeadowShortC', 'MeadowMidA', 'MeadowMidB']; for (let gy = Math.floor(Y0 / 26) - 1; gy <= (Y0 + h) / 26 + 1; gy++) for (let gx = Math.floor(X0 / 30) - 1; gx <= (X0 + w) / 30 + 1; gx++) { if (hsh(gx, gy, 5) > 0.3) continue; const X = gx * 30 + hsh(gx, gy, 6) * 28, Y = gy * 26 + hsh(gx, gy, 8) * 24, x = Math.round(X - X0), y = Math.round(Y - Y0); if (x < 0 || y < 0 || x >= w || y >= h || cl[y * w + x] !== K.grass) continue; put(H.game(G + N[Math.floor(hsh(gx, gy, 9) * 5)] + '.png'), X / 32, -Y / 32, false, K.tuft, -1); } }
  const V = [view.c[0] - view.w / 2 - 16, view.c[0] + view.w / 2 + 16, view.c[1] - view.h / 2 - 16, view.c[1] + view.h / 2 + 14];
  const it = W.items.map((q, i) => Object.assign({ i }, q)).filter(q => q.x > V[0] && q.x < V[1] && q.y > V[2] && q.y < V[3]);
  for (const q of it.filter(q => q.ground)) put(q.spr, q.x, q.y, q.flip, q.klass != null ? q.klass : K.laid, q.i);
  for (const q of it.filter(q => !q.ground && q.shade)) { const [rx, ry] = q.shade; for (let y = -ry * 32; y <= ry * 32; y++) for (let x = -rx * 32; x <= rx * 32; x++) { if ((x / rx / 32) ** 2 + (y / ry / 32) ** 2 > 1) continue; const Xx = Math.round(q.x * 32 + x - X0), Yy = Math.round(-q.y * 32 + y - Y0); if (Xx < 0 || Yy < 0 || Xx >= w || Yy >= h) continue; const j = (Yy * w + Xx) * 4; for (let c = 0; c < 3; c++) px[j + c] *= 0.78; } }
  it.filter(q => !q.ground).sort((a, b) => (b.sort != null ? b.sort : b.y) - (a.sort != null ? a.sort : a.y) || a.i - b.i).forEach(q => put(q.spr, q.x, q.y, q.flip, K.thing, q.i));
  // the light of the hour
  const t = o.time || 'noon', AMB = { noon: [1, 1, 1], sunset: [1.02, 0.80, 0.64], night: [0.27, 0.34, 0.54] }[t], on = t === 'night' ? 1 : t === 'sunset' ? 0.55 : 0, warm = [1.0, 0.72, 0.38];
  if (t !== 'noon') { const LP = (W.lamps || []).filter(l => l[0] > V[0] && l[0] < V[1] && l[1] > V[2] && l[1] < V[3]); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const j = y * w + x, i = j * 4, wx = (X0 + x) / 32, wy = -(Y0 + y) / 32; let g = 0; for (const l of LP) { const d = Math.hypot(wx - l[0], (wy - l[1]) / 0.75) / l[2]; if (d < 1) g += (1 - d) * (1 - d) * (l[3] || 1); } g = Math.min(1, Math.floor(g * 8) / 8) * on;
      for (let c = 0; c < 3; c++) px[i + c] = Math.min(255, Math.round(px[i + c] * (AMB[c] + g * warm[c] * (t === 'night' ? 0.85 : 0.3))));
      const e = em[j]; if (e) { const l = (e & 31) / 31 * on, P = [255, 208, 118]; for (let c = 0; c < 3; c++) px[i + c] = Math.round(px[i + c] + (P[c] * (0.45 + 0.55 * l) - px[i + c]) * Math.min(1, on * 1.1)); } } }
  return { w, h, rgba: px, cl, who, X0, Y0 }; }
/* the share of a view that is plain: grass (with its tufts), dirt, gravel or snow with nothing on it. Laid stone is counted apart */
function plain(v) { const n = new Array(7).fill(0); for (const c of v.cl) n[c]++; const N = v.cl.length; return { plain: (n[0] + n[1] + n[2] + n[5] + n[6]) / N, laid: n[3] / N, things: n[4] / N, grass: (n[0] + n[5] + n[6]) / N, dirt: (n[1] + n[2]) / N }; }

// ---- sheets --------------------------------------------------------------------------------------------------------------------
const sheet = (w, h, bg) => { const c = { w, h, rgba: new Uint8Array(w * h * 4) }, b = rgb(bg || '#d6d2c4'); for (let i = 0; i < w * h; i++) c.rgba.set([b[0], b[1], b[2], 255], i * 4); return c; };
function blit(c, s, x0, y0, f) { x0 = Math.round(x0); y0 = Math.round(y0); for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const i = (y * s.w + x) * 4; if (!s.rgba[i + 3]) continue; const X = x0 + x, Y = y0 + y; if (X < 0 || Y < 0 || X >= c.w || Y >= c.h) continue; const p = f ? f(s, i) : [s.rgba[i], s.rgba[i + 1], s.rgba[i + 2]]; c.rgba.set([p[0], p[1], p[2], 255], (Y * c.w + X) * 4); } }
const GL = { A: '25755', B: '65656', C: '34443', D: '65556', E: '74647', F: '74644', G: '34553', H: '55755', I: '72227', J: '11152', K: '55655', L: '44447', M: '57755', N: '65555', O: '25552', P: '65644', Q: '25563', R: '65655', S: '34216', T: '72222', U: '55557', V: '55552', W: '55775', X: '55255', Y: '55222', Z: '71247', 0: '75557', 1: '26227', 2: '71747', 3: '71717', 4: '55711', 5: '74717', 6: '74757', 7: '71122', 8: '75757', 9: '75717', '-': '00700', '.': '00002', ',': '00024', ':': '02020', '/': '11244', '%': '51245', '(': '24442', ')': '21112', '+': '02720', "'": '22000', '=': '07070', ' ': '00000' };
function text(c, str, x, y, col, k) { k = k || 2; const p = rgb(col || '#2c2a26'); for (const ch of String(str).toUpperCase()) { const g = GL[ch] || GL['-']; for (let r = 0; r < 5; r++) for (let q = 0; q < 3; q++) if ((+g[r]) & (4 >> q)) for (let a = 0; a < k; a++) for (let b = 0; b < k; b++) { const X = Math.round(x) + q * k + a, Y = Math.round(y) + r * k + b; if (X >= 0 && Y >= 0 && X < c.w && Y < c.h) c.rgba.set([p[0], p[1], p[2], 255], (Y * c.w + X) * 4); } x += 4 * k; } }
module.exports = { K, NS, hsh, rgb, surf, distTo, inPoly, compose, plain, sheet, blit, text };
