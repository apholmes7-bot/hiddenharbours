/* St Peters village 1, common.js (globalThis.SPV): what every part of this kit is built from. Drawn on NmcStores' builder (plan
   metres: e east, n north, z up; the show face south; 32 px = 1 m, 40 degrees) through CoastalPass.light, like the island's other
   yard pieces. Ramps are the house rig's own where the piece stands beside a house. Textures are lines at least 2 px wide, never dots.
   No clock, no unseeded numbers: hsh(a, b, seed) is the only variety. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = NS.lib, { md, hsh, F, box, flat, stick, cyl, plate } = SL, R = NS.RAMP, B = NS.B, K = NS.KINDS;
  Object.assign(R, {
    // the house rig's paints and stone, so a lean-to matches the house it leans on
    spTrim: ['#9aa09a', '#b4b8b0', '#ccd0c7', '#e0e2da', '#eef0e8', '#f8f9f2'], spGrey: ['#4c463f', '#5d564c', '#6f665a', '#82786a', '#968b7b', '#a99d8c'],
    spWhite: ['#8c928c', '#a6aaa2', '#bfc2b9', '#d5d8cf', '#e7e9e0', '#f3f4ec'], spBlue: ['#33454a', '#43585d', '#556d72', '#6a848a', '#849ea3', '#a3b9bd'], spBlueT: ['#474e4d', '#575f5e', '#697170', '#7d8583', '#919894', '#a6aba5'],
    spRed: ['#4a130f', '#671b14', '#88271c', '#a33124', '#bd4230', '#d25a42'], spSage: ['#3a4636', '#4a5843', '#5c6b52', '#718063', '#889777', '#a1ae90'], spCream: ['#8a6f3c', '#a6884b', '#c2a35f', '#d8bd7c', '#e9d59d', '#f5e7c1'],
    spGreen: ['#1f3a2c', '#29493a', '#35594a', '#436b5a', '#56806c', '#6d9582'], spTeal: ['#23474a', '#2d5a5c', '#3a6e6f', '#4b8584', '#629b98', '#7db2ad'],
    spStone: ['#4a4843', '#5b5850', '#6e6a60', '#827d71', '#968f81', '#aaa292'], spStoneR: ['#5b3f33', '#6f4d3e', '#835c4a', '#976c58', '#a97e69', '#ba917c'], spMoss: ['#33402a', '#415034', '#506040', '#60714c', '#72835a', '#86966b'],
    spWood: ['#4f3a24', '#63492d', '#785a39', '#8f7049', '#a6875d', '#bd9f74'], spBark: ['#33291f', '#42342a', '#523f33', '#63503f', '#75604c', '#8a7460'], spDrift: ['#454037', '#565045', '#676054', '#7a7265', '#8d8477', '#a1988a'],
    spRoofB: ['#2a211a', '#3a2e23', '#4c3d2e', '#5f4d3a', '#736046', '#877254'], spRoofG: ['#23262b', '#2e333a', '#3c424a', '#4c535c', '#5d6570', '#6f7883'], spCedar: ['#5a4a38', '#6f5c46', '#857056', '#9b8568', '#b09a7c', '#c4af92'], spTin: ['#424d52', '#556065', '#6c7c81', '#88999e', '#a4babe', '#c0d4d7'],
    spIron: ['#1d2427', '#2a3337', '#3a4549', '#4d595d', '#627074', '#77868a'], spRust: ['#4a2410', '#6a3514', '#8c481a', '#a85f27', '#c07a3a', '#d49657'], spTar: ['#17181a', '#202225', '#2b2e31', '#383c40', '#464b50', '#565c61'],
    spLinen: ['#8a8f8a', '#a3a79f', '#bcbfb4', '#d1d3c8', '#e3e5da', '#f2f3ea'], spGravel: ['#6d6555', '#7f7564', '#8f8573', '#9e9481', '#aaa08c', '#b8ae99'], spAsh: ['#2a2826', '#3a3734', '#4c4844', '#615c56', '#787269', '#8f887d'],
    spRope: ['#5a4526', '#71592f', '#8a6f3d', '#a2874e', '#b89f66', '#cdb686'], spEnd: ['#8a6a42', '#a07d50', '#b69160', '#c9a673', '#d9ba88', '#e6cb9e'], spLeaf: ['#1e2f1c', '#2b4326', '#395832', '#4a6f3f', '#5c874e', '#71a061'],
    spSnow: ['#7d8a95', '#98a5ae', '#b3bfc6', '#ccd6db', '#e0e8ec', '#f2f7f9'], spBrass: ['#6d5a33', '#8f7640', '#b39552', '#cfb46c', '#e6d08d', '#f3e3ae'],
  });
  const fl = Math.floor;
  /* SHINGLES IN PATCHES, never a dash on every course: broad stepped patches of two or three tones, long plain stretches between them, and
     only here and there a run of one course's shadow, a metre and more long. Nothing is small enough to turn into dots at a slant */
  const vn = (x, y, s) => { const a = fl(x), b = fl(y), m = (p, q, t) => p + (q - p) * t, S = (t) => t * t * (3 - 2 * t); return m(m(hsh(a, b, s), hsh(a + 1, b, s), S(x - a)), m(hsh(a, b + 1, s), hsh(a + 1, b + 1, s), S(x - a)), S(y - b)); };
  const patches = (CO, W, s, dark, pale, line) => (u, v) => { const row = fl(v / CO), f = v - row * CO, q = fl((u + (row & 1) * W / 2) / W), n = vn((q * W) / 2.6, (row * CO) / 1.1, s); if (f < 0.09 && hsh(fl((u + hsh(row, 2, s) * 2.8) / 2.8), row, s + 3) < line) return -1; return n < dark ? -1 : n > pale ? 1 : 0; };
  const TX = {
    shing: patches(0.34, 0.6, 211, 0.22, 0.82, 0.32), cedar: patches(0.32, 0.55, 223, 0.24, 0.80, 0.34), asph: patches(0.32, 0.7, 227, 0.17, 0.90, 0.36),
    clap: (u, v) => md(v, 0.30) < 0.085 ? -1 : 0,                                               // the house rig's clapboard
    bat: (u) => { const s = md(u, 0.34); return s < 0.07 ? 1 : s < 0.14 ? -1 : 0; },             // board and batten
    vb: (u) => md(u, 0.24) < 0.065 ? -1 : 0, hb: (u, v) => md(v, 0.22) < 0.08 ? -1 : 0,          // boards upright, boards laid
    tin: (u) => { const s = md(u, 0.42); return s < 0.08 ? -2 : s < 0.16 ? 1 : 0; },
    stone: (u, v) => { const row = fl(v / 0.24), f = v - row * 0.24, x = u + hsh(row, 3, 11) * 0.5, w = 0.42, q = fl(x / w); if (f < 0.075 || x - q * w < 0.075) return -2; const h = hsh(q, row, 13); return h < 0.3 ? -1 : h > 0.75 ? 1 : 0; },
    deck: (u) => md(u, 0.25) < 0.0625 ? -1 : 0,
  };
  /* a putter for one wall face: p(a0, a1, z0, z1, d0, d1, mat, o): along the wall, up, and out from it */
  const face = (C, side, plane) => (a0, a1, z0, z1, d0, d1, mat, o) => side === 's' ? box(C, a0, a1, plane - d1, plane - d0, z0, z1, mat, o) : side === 'n' ? box(C, a0, a1, plane + d0, plane + d1, z0, z1, mat, o) : side === 'e' ? box(C, plane + d0, plane + d1, a0, a1, z0, z1, mat, o) : box(C, plane - d1, plane - d0, a0, a1, z0, z1, mat, o);
  /* a sash on a wall face: centre a, sill z; cols x rows of panes; o.room lights it at night; o.board boards it up */
  function sash(C, side, plane, a, z, w, h, o) { o = o || {}; const p = face(C, side, plane), t = o.trim || 'spTrim', c = 0.1, cols = o.cols || 2, rows = o.rows || 2;
    p(a - w / 2 - c - 0.05, a + w / 2 + c + 0.05, z - 0.13, z - 0.02, 0, 0.09, t); p(a - w / 2 - c, a + w / 2 + c, z - 0.02, z + h + c, 0, 0.05, t); p(a - w / 2 - c - 0.05, a + w / 2 + c + 0.05, z + h + c, z + h + c + 0.08, 0, 0.09, t);
    if (o.board) { p(a - w / 2, a + w / 2, z, z + h, 0.04, 0.06, 'dark'); const n = Math.round(h / 0.3); for (let k = 0; k < n; k++) p(a - w / 2 - 0.08, a + w / 2 + 0.08, z + k * h / n + 0.02, z + (k + 1) * h / n - 0.05, 0.06, 0.09, k % 3 === 1 ? 'spCedar' : 'spDrift'); return; }
    p(a - w / 2, a + w / 2, z, z + h, 0.045, 0.06, 'glass', { em: 'win:' + (o.room || 'hall') }); p(a - w / 2 + 0.03, a - w / 2 + w * 0.36, z + h * 0.56, z + h - 0.06, 0.06, 0.065, 'glassHi', { em: 'win:' + (o.room || 'hall') });
    for (let k = 1; k < cols; k++) p(a - w / 2 + w * k / cols - 0.032, a - w / 2 + w * k / cols + 0.032, z, z + h, 0.06, 0.08, t); for (let k = 1; k < rows; k++) p(a - w / 2, a + w / 2, z + h * k / rows - 0.035, z + h * k / rows + 0.035, 0.06, 0.08, t); }
  /* a plank or panel door on a wall face: o.pair two leaves, o.open 0..1 leaves the way dark, o.lites panes in the top */
  function door(C, side, plane, a, z, w, h, mat, o) { o = o || {}; const p = face(C, side, plane), t = o.trim || 'spTrim', c = 0.12; p(a - w / 2 - c, a + w / 2 + c, z, z + h + c, 0, 0.05, t); p(a - w / 2 - c - 0.06, a + w / 2 + c + 0.06, z + h + c, z + h + c + 0.09, 0, 0.1, t);
    if (o.open) { p(a - w / 2, a + w / 2, z, z + h, 0.05, 0.06, 'dark'); return; }
    const L = o.pair ? [[a - w / 2, a - 0.02], [a + 0.02, a + w / 2]] : [[a - w / 2, a + w / 2]]; p(a - w / 2, a + w / 2, z, z + h, 0.045, 0.055, 'dark');
    for (const [x0, x1] of L) { p(x0, x1, z, z + h, 0.05, 0.08, mat, o.plank ? { s: { mat, tex: TX.vb }, ef: { mat, tex: TX.vb }, wf: { mat, tex: TX.vb } } : {}); if (o.plank) { for (const q of [0.22, 0.72]) p(x0 + 0.04, x1 - 0.04, z + h * q, z + h * q + 0.1, 0.08, 0.1, mat, { b: 1 }); continue; }
      p(x0 + 0.14, x1 - 0.14, z + 0.2, z + h * 0.42, 0.08, 0.085, mat, { b: -1 }); if (o.lites) { p(x0 + 0.14, x1 - 0.14, z + h * 0.52, z + h - 0.18, 0.08, 0.085, 'glass', { em: 'win:hall' }); p((x0 + x1) / 2 - 0.03, (x0 + x1) / 2 + 0.03, z + h * 0.52, z + h - 0.18, 0.085, 0.1, mat, { b: 1 }); } else p(x0 + 0.14, x1 - 0.14, z + h * 0.52, z + h - 0.18, 0.08, 0.085, mat, { b: -1 }); }
    const k = o.pair ? [a - 0.12, a + 0.12] : [a + w / 2 - 0.14]; for (const q of k) p(q - 0.035, q + 0.035, z + h * 0.45, z + h * 0.45 + 0.09, 0.08, 0.12, 'spBrass'); }
  /* a four-sided roof plane given by its two eave points and two ridge points, with courses running up the slope */
  function slope(C, a, b, c, d, mat, tex, o) { const L = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]), S = Math.hypot(d[0] - a[0], d[1] - a[1], d[2] - a[2]); return F(C, [a, b, c, d], mat, Object.assign({ uv: [[0, 0], [L, 0], [L, S], [0, S]], tex }, o || {})); }
  /* a gable roof with its ridge running east-west over e0..e1 */
  function gableEW(C, e0, e1, n0, n1, ez, rz, mat, tex, trim, o) { o = o || {}; const nm = (n0 + n1) / 2, t = 0.16, ov = o.ov != null ? o.ov : 0.3, k = (rz - ez) / (nm - n0), s0 = n0 - ov, s1 = n1 + ov, zs = ez - ov * k, x0 = e0 - ov, x1 = e1 + ov;
    slope(C, [x0, s0, zs + t], [x1, s0, zs + t], [x1, nm, rz + t], [x0, nm, rz + t], mat, tex); slope(C, [x1, s1, zs + t], [x0, s1, zs + t], [x0, nm, rz + t], [x1, nm, rz + t], mat, tex);
    box(C, x0, x1, s0 - 0.03, s0 + 0.05, zs - 0.06, zs + t, trim); box(C, x0, x1, s1 - 0.05, s1 + 0.03, zs - 0.06, zs + t, trim);
    for (const [x, d] of [[x0, -1], [x1, 1]]) { for (const [a, z] of [[s0, zs], [s1, zs]]) { const y = x + d * 0.03; F(C, [[y, a, z - 0.08], [y, nm, rz - 0.08], [y, nm, rz + t + 0.02], [y, a, z + t + 0.02]], trim); } }
    box(C, x0, x1, nm - 0.17, nm + 0.17, rz + t - 0.12, rz + t + 0.09, trim === 'spTrim' ? mat : trim, { b: -1 }); }
  /* the same with its ridge running north-south */
  function gableNS(C, e0, e1, n0, n1, ez, rz, mat, tex, trim, o) { o = o || {}; const em = (e0 + e1) / 2, t = 0.14, ov = o.ov != null ? o.ov : 0.25, k = (rz - ez) / (em - e0), w0 = e0 - ov, w1 = e1 + ov, zs = ez - ov * k, y0 = n0 - ov, y1 = n1 + (o.ovN != null ? o.ovN : ov);
    slope(C, [w0, y1, zs + t], [w0, y0, zs + t], [em, y0, rz + t], [em, y1, rz + t], mat, tex); slope(C, [w1, y0, zs + t], [w1, y1, zs + t], [em, y1, rz + t], [em, y0, rz + t], mat, tex);
    for (const a of [w0, w1]) box(C, a - 0.04, a + 0.04, y0, y1, zs - 0.06, zs + t, trim); for (const a of [w0, w1]) F(C, [[a, y0 - 0.03, zs - 0.08], [em, y0 - 0.03, rz - 0.08], [em, y0 - 0.03, rz + t + 0.03], [a, y0 - 0.03, zs + t + 0.03]], trim); }
  /* a lantern on a bracket on a wall face */
  function lantern(C, side, plane, a, z) { const p = face(C, side, plane); p(a - 0.03, a + 0.03, z + 0.36, z + 0.42, 0, 0.22, 'spIron'); p(a - 0.11, a + 0.11, z + 0.26, z + 0.34, 0.08, 0.3, 'spIron'); p(a - 0.08, a + 0.08, z + 0.03, z + 0.26, 0.11, 0.27, 'spBrass', { em: 'win:porch', b: 1 }); p(a - 0.11, a + 0.11, z - 0.03, z + 0.03, 0.08, 0.3, 'spIron'); }
  /* a round log lying from a to b */
  function log(C, a, b, r, bark, k) { const u = [b[0] - a[0], b[1] - a[1]], L = Math.hypot(u[0], u[1]), x = -u[1] / L, y = u[0] / L, N = k || 8, ring = (q) => { const P = []; for (let i = 0; i < N; i++) { const t = (i + 0.5) / N * 2 * Math.PI; P.push([q[0] + x * r * Math.cos(t), q[1] + y * r * Math.cos(t), q[2] + r * Math.sin(t)]); } return P; }, A = ring(a), D = ring(b);
    for (let i = 0; i < N; i++) { const j = (i + 1) % N; F(C, [A[i], A[j], D[j], D[i]], bark || 'spBark'); } F(C, A, 'spEnd'); F(C, D.slice().reverse(), 'spEnd'); }
  /* stacked cordwood facing south: e0..e1, front at n0, depth d, height h */
  function cord(C, e0, e1, n0, d, h, seed, mat) { const s = 0.17, nx = Math.max(1, Math.round((e1 - e0) / s)), nz = Math.max(1, Math.round(h / s)); box(C, e0, e1, n0 + 0.05, n0 + d - 0.05, 0.05, h - 0.08, 'spBark', { b: -1 });
    for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { const q = hsh(i, j, seed), x = e0 + (i + 0.5) * (e1 - e0) / nx, z = 0.05 + (j + 0.5) * s, out = 0.05 * hsh(i, j, seed + 1); if (j === nz - 1 && q < 0.22) continue; box(C, x - 0.07, x + 0.07, n0 - out, n0 + d + out, z - 0.07, z + 0.07, 'spBark', { s: { mat: 'spEnd', b: q < 0.3 ? -1 : q > 0.8 ? 1 : 0 }, nf: { mat: 'spEnd' }, topB: j === nz - 1 ? 1 : 0 }); } }
  const def = (name, label, foot, fn, x) => { B[name] = function (C) { fn(C, C.s.o); C.st.length = 0; if (!C.dims) C.dims = {}; }; K[name] = Object.assign({ label, foot }, x || {}); reg.push(name); }, reg = [];
  root.SPV = { version: '1.1.0', TX, patches, face, sash, door, slope, gableEW, gableNS, lantern, log, cord, def, pieces: reg, foot: (n) => K[n].foot.slice(), info: (n) => K[n], houses: {} };
})(typeof globalThis !== 'undefined' ? globalThis : this);
