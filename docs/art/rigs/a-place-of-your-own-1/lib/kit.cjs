'use strict';
/* kit.cjs: the frame every piece of this kit is built in.
   PLAN METRES: e east, n north, z up. The show face looks south. The origin is the middle of the piece's own squares, on the ground: that is the
   pivot, the same for all eight headings and for every state. Faces go through the St Peters village kit's builder and light (its lib/draw.cjs), so
   a piece from here and a house from there are lit by one hand.
   def(key, meta, build)   meta: { name, sq: [squares along e, squares along n], h, solid: [[e0, e1, n0, n1], ...], use: { place: { at: [e, n], face } }, round }
   over: how far (m) the piece reaches over the squares in front of it, above or beside a walking person (an awning, an open gate)
   sprite(key, state, cell) -> { w, h, px, py, rgba, emit, snow }   cell 4 shows the show face; 0 to 7 are the eight headings, clockwise.
   Ramps and the small helpers marked (hw) are copied from the homes-that-wait kit's parts.cjs, whose pull request is still open, so that nothing
   here depends on a file that is not in main. */
const H = require('../../st-peters-village-1/lib/host.cjs'), D = require('../../st-peters-village-1/lib/draw.cjs');
const Y = H.yard(), NS = Y.NmcStores, SL = NS.lib, V = Y.SPV, { F, box, stick, cyl, flat, hsh, md, mix } = SL, R = NS.RAMP;
const PX = 1 / 32, PZ = 1 / 24.513, NSK = 0.6428, PRE = 'apo_';
const paint = (hex, k) => { const b = mix(hex, '#8a8676', k == null ? 0.1 : k); return [mix(b, '#1a1d20', 0.55), mix(b, '#1a1d20', 0.38), mix(b, '#1a1d20', 0.2), b, mix(b, '#f2ecd8', 0.2), mix(b, '#f2ecd8', 0.38)]; };   // (hw)
Object.assign(R, {
  apPine: ['#5d5340', '#736751', '#8b7e64', '#a3957a', '#b9ac90', '#cbbfa5'], apSilver: ['#55524a', '#6a675d', '#807c70', '#96927f', '#aaa693', '#bdb9a7'], apNew: ['#6b5232', '#87693f', '#a3824f', '#bb9a63', '#cfb07c', '#dfc597'],   // (hw)
  apRot: ['#2f2a22', '#3f392e', '#514a3c', '#645c4b', '#786f5b', '#8b826c'], apSoil: ['#33251c', '#412f23', '#513b2b', '#624834', '#74563f', '#87674d'], apSoilWet: ['#271c15', '#33251c', '#412f23', '#4e3a2b', '#5d4634', '#6e543f'],
  apLeaf: ['#24391f', '#314c28', '#406132', '#51793e', '#66904c', '#7fa75f'], apLeafD: ['#1c2f1f', '#263f28', '#325133', '#406540', '#517a4e', '#668f60'], apLeafB: ['#2c4632', '#3a5a40', '#4a7050', '#5d8762', '#739d75', '#8cb28b'], apLeafY: ['#4c4a20', '#625f2a', '#7a7636', '#928c45', '#a9a258', '#bfb871'],
  apGrass: ['#34482c', '#425b35', '#53713f', '#68894b', '#80a05a', '#99b46d'], apStraw: ['#6f6138', '#877748', '#9f8d57', '#b5a26b', '#c9b780', '#dac998'],
  apLawn: ['#3d5138', '#496245', '#536640', '#5e6d42', '#697547', '#737a4b'],   // the village lawn's own greens, so mown ground is the same lawn
  apRed: paint('#b23a2c'), apBlue: paint('#3d6e97'), apNavy: paint('#33496b'), apYellow: paint('#d2a13a'), apGreen: paint('#3f7a56'), apTeal: paint('#3b8583'), apOrange: paint('#cc7434'), apRose: paint('#c8727a'), apCream: paint('#dccfa4'), apWhite: paint('#e6e4d8', 0), apFence: ['#8b8e8a', '#a9aba4', '#cccdc3', '#dddcd0', '#eae8dc', '#f6f3e8'], apSky: paint('#8fb4c6'), apBrown: paint('#7a5636'), apPoppy: paint('#cf4630', 0), apSun: paint('#eac23f', 0), apPink: paint('#d98a9a', 0), apLilac: paint('#9a7fc0', 0),
  apDark: ['#14181b', '#191e22', '#1f252a', '#262d32', '#2e363c', '#374047'], apIron: ['#1c2124', '#262c30', '#33393d', '#42494d', '#535a5e', '#666d70'], apRust: ['#3a2015', '#50301d', '#6a3e24', '#83502d', '#9b6439', '#b17a4b'], apTyre: ['#16181a', '#1e2123', '#282b2e', '#33373a', '#404447', '#4e5356'],
  // the camper's skin: weathered over many winters, then washed and rubbed bright. No speckle, only longer and shorter bands of tone
  apSkinOld: ['#3f4743', '#525b55', '#666f67', '#7b8379', '#8f968a', '#a2a89b'], apSkinMoss: ['#36402f', '#455039', '#566144', '#687351', '#7c8661', '#909974'], apSkin: ['#4d5a60', '#65747a', '#809096', '#9babaf', '#b9c6c7', '#d6dfdd'],
  apTarp: ['#1f3f42', '#2a5154', '#386567', '#4a7a7a', '#61908e', '#7ca6a2'], apGlassOld: ['#22292a', '#2c3535', '#394343', '#475352', '#586463', '#6b7775'], apGlass: ['#22343c', '#2c434d', '#39555f', '#4a6a75', '#64858e', '#8aa9ae'], apCurtain: ['#7d4f3a', '#985f43', '#b27552', '#c78f69', '#d9aa85', '#e7c4a4'],
  apFishWet: ['#69645f', '#837c74', '#9d958b', '#b5aca0', '#cbc2b5', '#ddd5c9'], apFishHalf: ['#776c55', '#93866a', '#ae9f7f', '#c5b695', '#d8caab', '#e7dcc1'], apFishDry: ['#8a7443', '#a88f56', '#c4aa6b', '#d9c285', '#e8d6a2', '#f3e6bf'], apBrine: ['#3c4a4c', '#4b5c5e', '#5d7072', '#718587', '#889b9b', '#a1b2b0'],
  apStone: ['#4a4843', '#5f5c55', '#757167', '#8b867b', '#a19b8f', '#b6b0a3'], apTwine: ['#55472d', '#6b5a3a', '#83704a', '#9b875d', '#b39f74', '#cab890'], apNet: ['#1d4644', '#285a56', '#366f69', '#47857d', '#5d9b92', '#78b1a7'],
});
const PIECES = {}, ORDER = [];
function def(key, meta, build) { PIECES[key] = Object.assign({ key, solid: null, use: {}, states: [''] }, meta); ORDER.push(key); NS.B[PRE + key] = (C) => { build(C, C.s.o); for (const f of C.out) delete f.id; }; NS.KINDS[PRE + key] = { label: meta.name, foot: [-meta.sq[0] / 2, meta.sq[0] / 2, -meta.sq[1] / 2, meta.sq[1] / 2] }; }
/* one flat tone a face and band: the shared light's shadow maps are coarser than our pixels and leave blots inside a face, so every pixel takes the
   commonest colour of its own face on the same band (the law of the furniture kits' look.cjs, step 1). A face lit through a window is left alone */
const calmed = new WeakSet();
function calm(s) { if (calmed.has(s) || !s.frame || !s.frame.gb.fid) return s; calmed.add(s); const g = s.frame.gb, by = new Map(), n = s.w * s.h, key = new Array(n).fill(null);
  for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) { const j = y * s.w + x, X = x + s.x0, Y = y + s.y0; if (!s.rgba[j * 4 + 3] || X < 0 || Y < 0 || X >= s.W || Y >= s.H) continue; const i = Y * s.W + X; if (!g.a[i]) continue; const k = key[j] = g.fid[i] + ':' + g.sb[i], c = s.rgba[j * 4] << 16 | s.rgba[j * 4 + 1] << 8 | s.rgba[j * 4 + 2]; let m = by.get(k); if (!m) by.set(k, m = new Map()); m.set(c, (m.get(c) || 0) + 1); }
  const best = new Map(); for (const [k, m] of by) { let b = 0, q = -1; for (const [c, t] of m) if (t > q || (t === q && c < b)) { b = c; q = t; } best.set(k, b); }
  for (let j = 0; j < n; j++) if (key[j]) { const c = best.get(key[j]); s.rgba[j * 4] = c >> 16; s.rgba[j * 4 + 1] = c >> 8 & 255; s.rgba[j * 4 + 2] = c & 255; } return s; }
const posted = new WeakSet(), post = (s, key, cell) => { const f = PIECES[key].post; if (f && !posted.has(s)) { posted.add(s); f(s, cell); } return s; };   // post(s, cell): a piece's own last touch
const sprite = (key, o, cell) => { const c = cell == null || PIECES[key].one ? 4 : cell; return post(calm(D.piece(PRE + key, o || {}, c)), key, c); };   // one: a single picture serves all eight headings
/* one of the villages' own pieces, set down in this one: turned by whole eighths, moved (hw) */
function kit(C, kind, o, e, n, deg, remap) { const c = { out: [], lamps: [], st: [], s: { o: o || {}, weather: 0.25 }, dims: {}, win: 0 }; NS.B[kind](c, c.s.o); const a = (deg || 0) * Math.PI / 180, k = Math.cos(a), s = Math.sin(a); for (const f of c.out) { f.v = f.v.map(p => { const x = -p[0], y = -p[1]; return [-(e + x * k - y * s), -(n + x * s + y * k), p[2]]; }); if (remap && remap[f.mat]) f.mat = remap[f.mat]; delete f.em; C.out.push(f); } }
/* a round bar from p to q; o.flatten squashes what would go below that height (a flat tyre) */
const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], crs = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]], nrm = (v) => { const m = Math.hypot(...v) || 1; return v.map(c => c / m); };
function tube(C, p, q, r, k, mat, o) { o = o || {}; const u = nrm(sub(q, p)), w = Math.abs(u[2]) > 0.9 ? [1, 0, 0] : [0, 0, 1], a = nrm(crs(w, u)), b = nrm(crs(u, a)), at = (c, i) => { const t = i / k * 2 * Math.PI, x = Math.cos(t) * r, y = Math.sin(t) * r; const v = [0, 1, 2].map(j => c[j] + a[j] * x + b[j] * y); if (o.floor != null && v[2] < o.floor) v[2] = o.floor; return v; };
  for (let i = 0; i < k; i++) F(C, [at(p, i), at(p, i + 1), at(q, i + 1), at(q, i)], mat, { b: o.b || 0 }); const top = [], bot = []; for (let i = 0; i < k; i++) { top.push(at(q, i)); bot.push(at(p, k - 1 - i)); } F(C, top, o.cap || mat, { b: o.capB != null ? o.capB : (o.b || 0) }); F(C, bot, o.cap || mat, { b: o.capB != null ? o.capB : (o.b || 0) }); }
const log = (C, p, q, r, k, mat, cap) => tube(C, p, q, r, k || 7, mat, { cap: cap || mat, capB: 1 });
/* a clump of flat blades (hw) */
function tuft(C, e, n, h, s, o) { o = o || {}; const N = o.n || 5; for (let k = 0; k < N; k++) { const q = hsh(k, 1, s), r = hsh(k, 2, s), x = e + (k - (N - 1) / 2) * 0.062, y = n + (r - 0.5) * 0.1, H1 = h * (0.62 + q * 0.42), lean = ((k - (N - 1) / 2) / N) * 0.5 * h + (r - 0.5) * 0.16, w = 0.036, mat = o.m || (o.dry && r > 0.6 ? 'apStraw' : 'apGrass'), b = q > 0.55 ? 1 : r < 0.3 ? -1 : 0, xm = x + lean * 0.42, xt = x + lean; F(C, [[x - w, y, 0], [x + w, y, 0], [xm + w, y, H1 * 0.55], [xm - w, y, H1 * 0.55]], mat, { b }); F(C, [[xm - w, y, H1 * 0.55], [xm + w, y, H1 * 0.55], [xt + w * 0.7, y, H1], [xt - w * 0.7, y, H1]], mat, { b }); } }
module.exports = { H, D, Y, NS, SL, V, R, F, box, stick, cyl, flat, hsh, md, mix, PX, PZ, NSK, PRE, PIECES, ORDER, def, sprite, kit, tube, log, tuft, paint };
