/* HOME FURNITURE 1 (globalThis.HomeFurniture): what the houses of St Peters are furnished with, and the hall, the school and the surgery.
   It extends the newest furniture kit, the tavern's (tavern-flat-and-bar-kit/tavernFurniture.js): the same builders
   (plaza-stores/nmcStores.js), the same ramps, the same 40 degree camera, the same look pass. Load after tavernFurniture.js.

   FRAME: plan metres, e east, n north, z up; the show face SOUTH (toward the camera at rig dir 4); origin the floor centre of the
   footprint. A piece that backs onto a wall has its back on +n. A WALL piece hangs on the plane n = 0 and comes out to -n; its origin
   is on the floor under it. A TABLE piece stands on another piece: its origin is its own foot.

   def(key, meta, build): meta.foot [e0, e1, n0, n1]; h; group; mount ground | wall | table; walk solid | on | behind; use (named places:
   seat, lie, stand, light, top), ways (colourways: name -> material map), lamp. build(C, w, o): w the colourway's materials. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, TF = root.TavernFurniture; if (!NS || !TF) throw new Error('homeFurniture.js: load nmcStores.js and tavernFurniture.js first');
  const { F, box, plate, flat, stick, cyl, hsh } = NS.lib, S = 32, D2R = Math.PI / 180, SE = Math.sin(40 * D2R), CE = Math.cos(40 * D2R), PRE = 'hf_';
  const RAMPS = {
    hfRose: ['#5c2f35', '#743f45', '#8f5358', '#a86a6c', '#bf8583', '#d3a29d'], hfTeal: ['#1d3f42', '#285256', '#36686b', '#478083', '#5f999a', '#7fb2b1'],
    hfMoss: ['#363f22', '#47522c', '#5a6738', '#6f7d48', '#87955d', '#a0ad78'], hfPlaid: ['#4d2a1c', '#633725', '#7d4830', '#965c3f', '#ad7552', '#c39169'],
    hfWool: ['#8b7f6b', '#a3967f', '#baac94', '#cfc2aa', '#dfd4bf', '#ece4d3'], hfSky: ['#4f6b7d', '#617f92', '#7795a7', '#90abba', '#aac1cc', '#c4d6dc'],
    hfDrift: ['#4c4a44', '#605d55', '#767268', '#8c877c', '#a39d91', '#bab4a7'], hfFir: ['#16301f', '#1f3f29', '#2a5035', '#376343', '#487753', '#5e8c67'],
    hfButter: ['#8f7431', '#a98b40', '#c3a454', '#d8bb6e', '#e8cf8c', '#f3e2b0'], hfSteel: ['#565b5f', '#6d7276', '#868b8f', '#a0a5a8', '#bbbfc1', '#d6d9da'],
    hfTwine: ['#55472d', '#6b5a3a', '#83704a', '#9b875d', '#b39f74', '#cab890'], hfStove: ['#1b1d22', '#25282d', '#31353b', '#3e434a', '#4d535b', '#5e656d'],
    hfGlass: ['#6f959c', '#8aaeb3', '#a6c5c8', '#c0d9da', '#d5e7e7', '#e8f3f2'], hfLit: ['#a8742a', '#c8913c', '#e0ac54', '#f0c674', '#f8dc9c', '#fdeec6'],
    hfOrange: ['#5c2a0e', '#7a3812', '#9a4a18', '#b85e22', '#cf7631', '#e09048'], hfSkin: ['#6f4b33', '#8a6044', '#a57757', '#bd8f6d', '#d2a886', '#e4c2a3'],
  };
  for (const k in RAMPS) NS.RAMP[k] = RAMPS[k];
  const PIECES = {}, ORDER = [];
  function def(key, meta, build) {
    PIECES[key] = Object.assign({ key, mount: 'ground', walk: meta.mount === 'wall' || meta.mount === 'table' ? 'behind' : 'solid', use: {}, ways: { plain: {} } }, meta); ORDER.push(key);
    NS.B[PRE + key] = function (C) { const o = C.s.o || {}, P = PIECES[key], way = o.way || Object.keys(P.ways)[0]; if (!P.ways[way]) throw new Error(key + ': no colourway ' + way);
      build(C, P.ways[way], Object.assign({ way }, o)); C.dims = { w: meta.foot[1] - meta.foot[0], d: meta.foot[3] - meta.foot[2], h: meta.h, floor: 0 }; };
    NS.KINDS[PRE + key] = { label: meta.name, foot: meta.foot.slice() };
  }
  // ---- helpers ------------------------------------------------------------------------------------------------------------------
  const T = (tag, b, topB) => ({ tag, b: b || 0, topB }), gx = (e) => Math.round(e * S) / S;
  const legs = (C, a, b, c, d, z1, w, m, tag, z0) => { for (const e of [a, b]) for (const n of [c, d]) box(C, e - w / 2, e + w / 2, n - w / 2, n + w / 2, z0 || 0, z1, m, T(tag || 'leg')); };
  const ring = (e, n, rx, ry, k) => { const Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q.push([e + Math.cos(a) * rx, n + Math.sin(a) * ry]); } return Q; };
  const disc = (C, e, n, z, rx, ry, k, m, b) => F(C, ring(e, n, rx, ry, k).map(q => [q[0], q[1], z]), m, { tag: 'disc', b: b || 0 });
  function cone(C, e, n, r0, r1, z0, z1, k, m, o) { o = o || {}; const A = ring(e, n, r0, r0, k), B = ring(e, n, r1, r1, k); for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [[...A[i], z0], [...A[j], z0], [...B[j], z1], [...B[i], z1]], m, { tag: o.tag || 'cone', b: o.b || 0 }); } F(C, B.map(p => [...p, z1]), o.top || m, { tag: 'cone.top', b: o.topB == null ? (o.b || 0) : o.topB }); }
  /* whole pixels on a south face, as the tavern kit paints them: rows top to bottom, pal char -> [material, band] */
  function paint(C, rows, pal, eL, n, zB, tag) { const e0 = gx(eL), j0 = Math.round((n * SE + zB * CE) * S), R = rows.length, zOf = (j) => (j / S - n * SE) / CE;
    for (let r = 0; r < R; r++) { const row = rows[r], j = j0 + (R - 1 - r); let c = 0; while (c < row.length) { const ch = row[c]; if (ch === '.') { c++; continue; } let q = c; while (q < row.length && row[q] === ch) q++; const p = pal[ch]; if (!p) throw new Error('paint ' + tag + ' ' + ch); plate(C, e0 + c / S, e0 + q / S, n, zOf(j), zOf(j + 1), p[0], { tag: 'px.' + tag, b: p[1] || 0 }); c = q; } } }
  const rowsFor = (z) => Math.max(1, Math.round(z * CE * S)), fill = (h, s) => Array(h).fill(s);
  const seamV = (C, e, n, z0, z1, m, b) => paint(C, fill(rowsFor(z1 - z0), 'd'), { d: [m, b == null ? -2 : b] }, e, n, z0, 'seam');
  const seamH = (C, e0, e1, n, z, m, b) => paint(C, ['d'.repeat(Math.max(1, Math.round((e1 - e0) * S)))], { d: [m, b == null ? -2 : b] }, e0, n, z, 'seam');
  /* a framed panel sunk in an end (e = +-W) or a back (n = D): a stile round it a tone up, the field a tone down; flat, so it reads from every side */
  const endPanel = (C, W, n0, n1, z0, z1, m) => { for (const s of [-1, 1]) { const x = (a, b) => [Math.min(s * a, s * b), Math.max(s * a, s * b)], q = (d0, d1, a, b, c, d, bb) => { const e = x(W + d0, W + d1); box(C, e[0], e[1], a, b, c, d, m, T('endp', bb)); }; q(0, 0.008, n0, n1, z0, z1, 1); q(0.004, 0.012, n0 + 0.075, n1 - 0.075, z0 + 0.11, z1 - 0.11, -1); } };
  const backPanel = (C, D, e0, e1, z0, z1, m) => { box(C, e0, e1, D, D + 0.008, z0, z1, m, T('backp', 1)); box(C, e0 + 0.075, e1 - 0.075, D + 0.004, D + 0.012, z0 + 0.1, z1 - 0.1, m, T('backf', -1)); };
  const knob = (C, e, n, z, m) => paint(C, ['kk', 'kk'], { k: [m || 'tvBrass', 1] }, e - 1 / S, n, z, 'knob');
  const pull = (C, e, n, z, m) => paint(C, ['kkk'], { k: [m || 'tvBrass', 1] }, e - 1.5 / S, n, z, 'pull');
  /* patches on a level top: cells [e0, e1, n0, n1, mat, b] */
  const quilt = (C, z, cells) => cells.forEach((q, i) => flat(C, q[0], q[1], q[2], q[3], z + 0.004 + (i % 7) * 0.0002, q[4], { tag: 'quilt' + i, b: q[5] || 0 }));
  const books = (C, e0, e1, n0, n1, z, seed, max) => { const cl = ['tvRed', 'tvNavy', 'tvBaize', 'tvGold', 'tvCloth', 'tvPlum', 'tvTan']; let x = Math.round(e0 * S), k = 0; const end = Math.round(e1 * S); while (x < end) { const w = Math.min(end - x, hsh(x, seed, 11) < 0.7 ? 2 : 3), h = (max || 0.26) * (0.75 + 0.25 * hsh(x, seed, 13)); if (hsh(x, seed, 5) > 0.08) box(C, x / S, (x + w) / S, n0, n1, z, z + h, cl[Math.floor(hsh(x * 3, seed, 17) * cl.length)], T('book', k % 3 === 2 ? -1 : 0)); x += w; k++; } };
  const lampAt = (C, e, n, z, I, r) => NS.lib.lamp(C, e, n, z, '#ffd9a0', I, r);
  root.HomeFurniture = { VERSION: '1.0.0', PRE, PIECES, ORDER, RAMPS, def, kind: (k) => PRE + k, list: () => ORDER.slice(),
    h: { endPanel, backPanel, F, box, plate, flat, stick, cyl, hsh, S, SE, CE, T, gx, legs, ring, disc, cone, paint, rowsFor, fill, seamV, seamH, knob, pull, quilt, books, lampAt, EDGE: 1 / (SE * S) } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
