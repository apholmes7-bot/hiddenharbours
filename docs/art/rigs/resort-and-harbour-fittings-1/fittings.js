/* RESORT AND HARBOUR FITTINGS, PASS 1 (globalThis.ResortFittings): what the inn, the golf club, the marina, the village, the farms and the beach of
   Cumberland and the harbour of Rice Point are filled with, where neither sister kit (home-furniture-1, shop-fittings-1) has it.
   Built with the stores kit's builders (plaza-stores/nmcStores.js) and the tavern kit's ramps, loaded and not edited; drawn by lib/draw.cjs, one flat
   tone a face. FRAME: metres, e right, n away, z up; the show face SOUTH; origin the floor centre of the footprint; a wall piece hangs on n = 0 and comes
   out to -n; a table piece stands on another piece. def(key, meta, build): foot(o) -> [w, d] or [e0, e1, n0, n1]; h; mount ground | wall | table;
   walk solid | on | behind; places(o) { sit, sleep, stand, serve, browse, cook, wash: [[e, n]] }; lamp [e, n, z]. o.lit: a lamp's own glass alone. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS || !root.TavernFurniture) throw new Error('fittings.js: load the tavern kit first');
  const L = NS.lib, S = 32, RAD = Math.PI / 180, SE = Math.sin(40 * RAD), CE = Math.cos(40 * RAD), PZ = 1 / (CE * S), PE = 1 / S, hsh = L.hsh;
  const RAMPS = {
    rfNet: ['#14312e', '#1c433e', '#285850', '#377064', '#4d887a', '#6ba293'], rfNetO: ['#6a2c10', '#8a3e18', '#aa5423', '#c66e35', '#d98a50', '#e8a975'], rfNetB: ['#1c2f49', '#27405f', '#355576', '#486c8d', '#6286a4', '#83a2ba'],
    rfBrick: ['#55291d', '#6e3727', '#874833', '#9d5b43', '#b27158', '#c68b72'], rfStone: ['#4c4a47', '#64615c', '#7d7972', '#959088', '#aca79d', '#c3beb3'], rfSteel: ['#444b50', '#5c646a', '#767f84', '#929a9e', '#b0b7b9', '#ced3d3'], rfIron: ['#1d1f23', '#282b30', '#353940', '#444950', '#555b62', '#697077'],
    rfClub: ['#15301f', '#1e412a', '#295438', '#386948', '#4d805c', '#699876'], rfPlaid: ['#4e1c1c', '#692827', '#863835', '#a14d47', '#b9695f', '#cd897c'], rfLeather: ['#3a2013', '#51301d', '#69412a', '#835539', '#9c6d4d', '#b48866'], rfLinen: ['#9a9484', '#b2ac9b', '#c9c4b3', '#dcd8c9', '#ebe8dc', '#f6f4ec'],
    rfSea: ['#22455a', '#2e5970', '#3f6f87', '#55879d', '#729fb2', '#95b8c6'], rfGlass: ['#6b8f97', '#88a9af', '#a5c1c5', '#c0d6d8', '#d6e6e6', '#eaf3f2'], rfLit: ['#b77a2a', '#d79b42', '#ecb85f', '#f7d083', '#fce3a8', '#fff1cc'], rfLed: ['#aab8c0', '#c3ced3', '#dae2e4', '#ecf1f1', '#f7faf9', '#ffffff'], rfFire: ['#7a240c', '#a83a10', '#d25a18', '#ec8630', '#f7b252', '#fcd98a'],
    rfGrey: ['#4b4a45', '#5f5d56', '#757269', '#8c887d', '#a39f93', '#bbb7aa'], rfTeal: ['#1b4547', '#275a5b', '#377071', '#4c8887', '#69a09d', '#8cb9b4'], rfSun: ['#87601a', '#a87c26', '#c89a38', '#dfb653', '#eecd78', '#f7e2a4'], rfRed: ['#561613', '#75211c', '#962f27', '#b54436', '#cb614e', '#de836d'], rfWhite: ['#949a96', '#adb2ac', '#c6cac3', '#dbded6', '#ebede6', '#f7f8f3'],
    rfHay: ['#7d6428', '#977c36', '#b09549', '#c6ad60', '#d8c27d', '#e7d6a0'], rfIce: ['#7398a8', '#8cb0bd', '#a8c8d1', '#c4dce2', '#dcecef', '#f0f8f8'], rfMoss: ['#33401f', '#445329', '#576936', '#6d7f47', '#85965c', '#a0ae77'], rfPlum: ['#3b2436', '#50334a', '#67455f', '#7f5a75', '#98748d', '#b192a5'], rfRope: ['#66563a', '#7d6b4a', '#95825d', '#ad9a73', '#c3b28c', '#d6c8a8'], rfFlesh: ['#8c4a3a', '#a86150', '#c17b68', '#d59884', '#e5b6a3', '#f1d2c3'],
  };
  Object.assign(NS.RAMP, RAMPS);
  function bag(seed) { const C = { out: [], lamps: [], stamps: [], stations: [], hangs: [], s: { o: {} }, seed: seed || 1, win: 0, k: 0 }; C.rnd = (a, b) => hsh((a | 0) * 7 + 3, (b | 0) + 11, C.seed * 131 + 5); return C; }
  // ---- stamps: small pictures of whole pixels that always face the camera; digits 0-5 step the first ramp, a-f the second, A-F the third ----
  const STAMPS = {}; const stampDef = (name, mats, rows) => { const R = rows.trim().split(/[\s/]+/), w = Math.max(...R.map(r => r.length)); STAMPS[name] = { mats: mats.split(' '), rows: R.map(r => r.padEnd(w, '.')), w, h: R.length }; };
  function stamp(C, name, e, n, z, mats) { const T = STAMPS[name]; if (!T) throw new Error('no stamp ' + name); const M = T.mats.map((m, i) => (mats && mats[i]) || m), px = []; for (const r of T.rows) for (const ch of r) { const c = ch.charCodeAt(0); if (ch === '.') px.push(null); else if (c >= 48 && c <= 53) px.push([M[0], c - 48]); else if (c >= 97 && c <= 102) px.push([M[1], c - 97]); else if (c >= 65 && c <= 70) px.push([M[2], c - 65]); else throw new Error('stamp ' + name + ': ' + ch); } C.stamps.push({ e, n, z, w: T.w, h: T.h, px, name }); }
  // ---- builders: short hands. box: b shifts every side, tb the top --------------------------------------------------------------------------
  const bx = (C, e0, e1, n0, n1, z0, z1, m, b, tb, top) => L.box(C, Math.min(e0, e1), Math.max(e0, e1), n0, n1, z0, z1, m, { tag: 'b' + C.k++, b: b || 0, topB: tb, top });
  const flat = (C, e0, e1, n0, n1, z, m, b) => L.flat(C, e0, e1, n0, n1, z, m, { tag: 'f' + C.k++, b: b || 0 });
  const stick = (C, a, b, t, m, k) => L.stick(C, a, b, t, m, { tag: 's' + C.k++, b: k || 0 });
  const cyl = (C, e, n, r, z0, z1, k, m, b, tb) => L.cyl(C, e, n, r, z0, z1, k, m, { tag: 'c' + C.k++, b: b || 0, topB: tb });
  const F = (C, pts, m, b, tone) => { const f = L.F(C, pts, m, { tag: 'F' + C.k++, b: b || 0 }); if (tone != null) f.tone = tone; return f; };
  /* a south face of one fixed tone, and one whose pixels are asked for: fn(e, z, x, y) -> [ramp, tone] | null (see through) */
  const face = (C, e0, e1, n, z0, z1, m, t) => F(C, [[e0, n, z0], [e1, n, z0], [e1, n, z1], [e0, n, z1]], m, 0, t);
  const skin = (C, e0, e1, n, z0, z1, fn) => { const f = face(C, e0, e1, n, z0, z1, 'rfGrey', 2); f.paint = (e, nn, z, x, y) => fn(e, z, x, y); return f; };
  /* whole-pixel rows painted on a south face, top row first; pal: char -> [ramp, tone]. One row is one screen pixel high */
  function paint(C, rows, pal, e, n, z) { const R = rows.length, w = rows[0].length, E0 = Math.round(e * S) / S; for (let r = 0; r < R; r++) { const z0 = z + (R - 1 - r) * PZ; let c = 0; while (c < w) { const ch = rows[r][c]; let q = c; while (q < w && rows[r][q] === ch) q++; if (ch !== '.') { const p = pal[ch]; if (!p) throw new Error('paint ' + ch); face(C, E0 + c * PE, E0 + q * PE, n, z0, z0 + PZ, p[0], p[1]); } c = q; } } }
  const legs = (C, a, b, c, d, z1, w, m) => { for (const e of [a, b]) for (const n of [c, d]) bx(C, e - w / 2, e + w / 2, n - w / 2, n + w / 2, 0, z1, m); };
  /* a door or drawer front let into a south face: a lighter stile round a darker field, and its knob */
  const panel = (C, e0, e1, n, z0, z1, m, k) => { face(C, e0, e1, n - 0.002, z0, z1, m, 3); face(C, e0 + 0.065, e1 - 0.065, n - 0.004, z0 + 0.08, z1 - 0.08, m, 1.4 | 0); face(C, e0 + 0.065, e1 - 0.065, n - 0.005, z0 + 0.08, z1 - 0.13, m, 2); if (k) { const x = k === 'l' ? e0 + 0.05 : k === 'r' ? e1 - 0.11 : (e0 + e1) / 2 - 0.03; face(C, x, x + 2 / S, n - 0.008, (z0 + z1) / 2, (z0 + z1) / 2 + 2 * PZ, 'tvBrass', 4); } };
  /* the two ends of a carcass: a framed panel, so a piece seen from the side is not a blank box */
  const ends = (C, W, n0, n1, z0, z1, m) => { for (const s of [-1, 1]) { bx(C, s * W, s * (W + 0.008), n0, n1, z0, z1, m, 1); bx(C, s * (W + 0.004), s * (W + 0.014), n0 + 0.08, n1 - 0.08, z0 + 0.1, z1 - 0.1, m, -1); } };
  const back = (C, N, e0, e1, z0, z1, m) => { bx(C, e0, e1, N, N + 0.008, z0, z1, m, 1); bx(C, e0 + 0.08, e1 - 0.08, N + 0.004, N + 0.012, z0 + 0.1, z1 - 0.1, m, -1); };
  const courses = (m, w, h, seed) => (e, z, x, y) => { const j = Math.floor(z / h), u = e / w + (j & 1) * 0.5, i = Math.floor(u), px = 1 / (w * S); if (z / h - j < PZ / h) return [m, 1]; if (u - i < px * 1.01) return [m, 1]; const k = hsh(i, j, seed); return [m, k < 0.28 ? 2 : k > 0.82 ? 4 : 3]; };
  const boards = (m, w, seed, t) => (e) => { const i = Math.floor(e / w + 50), u = e / w + 50 - i; if (u < 1.01 / (w * S)) return [m, t - 1]; const k = hsh(i, 3, seed); return [m, k < 0.25 ? t - 1 : k > 0.85 ? t + 1 : t]; };
  /* net: a mesh two pixels thick on a darker ground, in folds; fold(e) shifts the tone */
  const mesh = (m, t, c) => (e, z, x, y) => { const q = c || 7, a = ((x + y) % q + q) % q, b = ((x - y) % q + q) % q, f = Math.sin(e * 5.3) * 0.7 + Math.sin(e * 11 + 1) * 0.5, d = f > 0.55 ? 1 : f < -0.6 ? -1 : 0; return [m, Math.max(0, (a < 2 || b < 2 ? t + 1 : t - 1) + d)]; };
  const lamp = (C, e, n, z, c, r) => C.lamps.push({ e, n, z, c: c || '#ffd9a0', r: r || 3 });
  const PIECES = {}, ORDER = []; function def(key, meta, build) { if (PIECES[key]) throw new Error('twice: ' + key); PIECES[key] = Object.assign({ key, mount: 'ground', walk: meta.mount === 'wall' || meta.mount === 'table' ? 'behind' : 'solid' }, meta, { build }); ORDER.push(key); }
  const P = (k) => { const p = PIECES[k]; if (!p) throw new Error('no piece ' + k); return p; }, opt = (k, o) => Object.assign({}, P(k).defaults, o), val = (v, o) => typeof v === 'function' ? v(o) : v;
  function make(key, o) { o = opt(key, o); const C = bag(o.seed || 1); C.o = C.s.o = o; P(key).build(C, o); return C; }
  function foot(key, o) { const f = val(P(key).foot, opt(key, o)); return f.length === 4 ? f.slice() : P(key).mount === 'wall' ? [-f[0] / 2, f[0] / 2, -f[1], 0] : [-f[0] / 2, f[0] / 2, -f[1] / 2, f[1] / 2]; }
  root.ResortFittings = { VERSION: '1.0.0', RAMPS, S, SE, CE, PZ, PE, PIECES, ORDER, STAMPS, def, stampDef, make, foot, height: (k, o) => val(P(k).h, opt(k, o)), places: (k, o) => val(P(k).places, opt(k, o)) || {}, h: { L, S, SE, CE, PZ, PE, hsh, bx, flat, stick, cyl, F, face, skin, paint, legs, panel, ends, back, courses, boards, mesh, lamp, stamp } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
