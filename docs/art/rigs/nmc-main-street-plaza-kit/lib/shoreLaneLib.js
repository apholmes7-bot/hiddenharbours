/* NINE MILE CREEK, MAIN STREET AND THE PLAZA: THE SHORE LANE BUILDERS THE FOUR DELIVERED KITS ASK FOR (globalThis.NmcShoreLane).
   nmcCreekHouses.js, nmcShoreEstates.js and nmcMainStreet.js each open with "load shore-lane/nmcShoreLane.js first" and take
   builders from its lib. That file was never delivered to this repository, so none of the three could draw. This file gives
   them the builders by the same names and call shapes, read from how the three files call them, and the ramps and textures
   their models name that nmcStores.js does not define. It is written here, it is not the concept director's file: when the
   real shore-lane/nmcShoreLane.js arrives, load that instead and re-bake (the bake's sources.json pins which one drew a sheet).
   Load nmcStores.js first. Plan metres (e east, n north, z up), as NmcStores' builders. No dither, no keyline.

   lib: at lbox wallX roofQ rail hcyl buoy chairD rtable umbrella table plant (drawn);
        sash doorX adk sofa corner (the houses' own parts: not drawn here, they throw by name so a house never bakes half-made). */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('shoreLaneLib.js: load nmcStores.js first');
  const { md, hsh, TEX, F, box, stick, cyl } = NS.lib, fl = Math.floor;

  // ---- ramps, dark to light: the names the three kits' models use beyond NmcStores' own ---------------------------------------------
  const RAMPS = {
    trimW: ['#7c8078', '#979b92', '#b1b5ab', '#c9ccc2', '#dddfd6', '#eeefe8'], navy: ['#0e1a2c', '#15263d', '#1d3350', '#274263', '#345478', '#45688e'],
    iron: ['#121416', '#1a1d20', '#24282b', '#2f3438', '#3b4146', '#495056'], galv: ['#5a6064', '#70767a', '#878d90', '#9fa4a6', '#b6babb', '#cdd0d0'],
    brass: ['#5a4412', '#775a18', '#947222', '#b08c34', '#c7a54f', '#dabd72'], copper: ['#4e2613', '#6a341a', '#874424', '#a35631', '#bb6c44', '#cf855c'],
    plaster: ['#7d7767', '#968f7d', '#aea794', '#c4bdaa', '#d7d1bf', '#e7e2d2'], terra: ['#55281a', '#703623', '#8b452d', '#a5573a', '#bb6c4b', '#cd8363'],
    deck: ['#4a3f33', '#5e5041', '#736351', '#887662', '#9c8a75', '#b09f89'], cedarN: ['#5b3a20', '#744b2a', '#8e5e36', '#a67245', '#bb8859', '#cd9f72'],
    roofA: ['#2b2e31', '#373a3d', '#44484a', '#525658', '#626566', '#737675'], shingle: ['#57503f', '#6c6450', '#827962', '#978e76', '#aba28b', '#beb6a0'],
    shingleG: ['#4c5049', '#5e625a', '#71756c', '#85897f', '#999d93', '#adb0a6'], stone: ['#55524b', '#69665e', '#7e7a71', '#938f85', '#a7a399', '#bab6ac'],
    stoneW: ['#5f5a4f', '#746e62', '#8a8376', '#9f988a', '#b3ac9e', '#c6c0b2'], stoneG: ['#4a4e50', '#5c6163', '#6f7577', '#83898b', '#979d9f', '#abb0b2'],
    fieldstone: ['#4f4a40', '#645e52', '#797265', '#8e8779', '#a39c8d', '#b7b0a1'], boxw: ['#16301c', '#1e3f25', '#274f2f', '#32603a', '#3f7247', '#4f8556'],
    water: ['#1d3f4a', '#27505c', '#33626f', '#427684', '#558b98', '#6ca0ab'], books: ['#3a2618', '#4d3320', '#61412a', '#765035', '#8a6142', '#9e7351'],
    rose: ['#5a1626', '#7a1f34', '#9b2a44', '#b93c57', '#cf5870', '#e07c90'], butter: ['#7d6a2e', '#98833b', '#b29b4b', '#c9b360', '#dcc97c', '#eadc9d'],
    blueS: ['#27384a', '#33485d', '#415a71', '#516d86', '#64829a', '#7b97ae'], skyB: ['#3f6176', '#4f758b', '#618a9f', '#769eb2', '#8eb2c3', '#a8c6d3'],
    mintB: ['#3b6658', '#4a7a6b', '#5b8f7e', '#6fa392', '#86b7a6', '#a0cabb'], pinkB: ['#7a3a4c', '#96495f', '#b15b73', '#c87289', '#da8ea1', '#e8adba'],
    flagR: ['#4f0d12', '#70141a', '#931d24', '#b3282e', '#cb3f41', '#dd5d5a'], flyO: ['#5a2a0c', '#7a3a10', '#9c4d17', '#bc6321', '#d37c33', '#e3984e'],
    chip: ['#4a3a2a', '#5e4a36', '#735b43', '#886d52', '#9d8063', '#b19477'], poolE: ['#2a6a78', '#36808e', '#4596a3', '#58abb7', '#70c0ca', '#8dd3db'],
    poolEd: ['#1c4f5c', '#266372', '#317888', '#3f8d9d', '#51a2b1', '#68b6c3'], poolT: ['#3d7d8a', '#4b919e', '#5ca5b1', '#70b8c3', '#88cad3', '#a3dbe2'],
    hedgeD: ['#122a17', '#19381f', '#214728', '#2b5732', '#36683e', '#447a4c'], asph: ['#2c2d2e', '#383a3b', '#454748', '#535556', '#626464', '#727473'],
    kerb: ['#6a6a63', '#7e7e76', '#93938a', '#a7a79e', '#bbbbb2', '#cdcdc5'], signB: ['#12305a', '#1a4074', '#24528f', '#3066a9', '#417bc0', '#5791d3'],
    mulch: ['#2f1d12', '#3e271a', '#4e3222', '#5e3e2b', '#6f4b35', '#805940'], rust: ['#4a2414', '#61301b', '#7a3e23', '#934e2d', '#aa603a', '#be754b'],
    barn: ['#3f1410', '#571c16', '#70261d', '#893226', '#a04232', '#b45543'], cedar: ['#5b3a20', '#744b2a', '#8e5e36', '#a67245', '#bb8859', '#cd9f72'], tank: ['#9aa0a0', '#b0b5b4', '#c5c9c7', '#d7dad7', '#e6e8e5', '#f2f3f0'],
  };
  for (const k in RAMPS) if (!NS.RAMP[k]) NS.RAMP[k] = RAMPS[k];

  // ---- textures (a face's uv in metres: +1 a lighter texel, -1 and below a darker one, as NmcStores' own) -----------------------------
  const TEXS = {
    clap: (u, v) => { const j = md(v, 0.16); return j < 0.03 ? -1 : j > 0.13 ? 1 : 0; },
    shingle: (u, v) => { const row = fl(v / 0.18), uu = u + (row & 1) * 0.12; if (md(v, 0.18) < 0.03) return -1; return md(uu, 0.24) < 0.025 ? -1 : (hsh(fl(uu / 0.24), row, 71) < 0.2 ? 1 : 0); },
    roofSh: (u, v) => { const row = fl(v / 0.3), uu = u + (row & 1) * 0.2; if (md(v, 0.3) < 0.04) return -1; return md(uu, 0.4) < 0.03 ? -1 : (hsh(fl(uu / 0.4), row, 73) < 0.18 ? 1 : 0); },
    panel: (u, v) => (md(u, 0.8) < 0.06 || md(u, 0.8) > 0.74 || md(v, 0.62) < 0.07) ? 0 : -1,
    louvre: (u, v) => md(v, 0.11) < 0.035 ? -1 : 0,
    books: (u, v) => { if (md(v, 0.34) < 0.045) return -2; const i = fl(u / 0.07), k = hsh(i, fl(v / 0.34), 79); return md(u, 0.07) < 0.012 ? -1 : k < 0.3 ? -1 : k > 0.72 ? 1 : 0; },
    boardsE: (u, v) => { const i = fl(v / 0.15); if (md(v, 0.15) < 0.02) return -1; return hsh(i, 5, 83) < 0.25 ? -1 : 0; },
    vboard: (u, v) => { const i = fl(u / 0.15); if (md(u, 0.15) < 0.02) return -1; return hsh(i, 9, 89) < 0.25 ? -1 : 0; },
    stoneC: (u, v) => { const row = fl(v / 0.26), uu = u + hsh(row, 1, 97) * 0.5; if (md(v, 0.26) < 0.035 || md(uu, 0.52) < 0.035) return -2; const k = hsh(fl(uu / 0.52), row, 101); return k < 0.25 ? -1 : k > 0.8 ? 1 : 0; },
    hedge: (u, v) => { const k = hsh(fl(u * 9), fl(v * 9), 103); return k < 0.22 ? -1 : k > 0.86 ? 1 : 0; },
    mesh: (u, v) => (md(u + v, 0.14) < 0.03 || md(u - v, 0.14) < 0.03) ? 0 : -3,
    bark: (u, v) => { const k = hsh(fl(u * 14), fl(v * 14), 107); return k < 0.3 ? -1 : k > 0.9 ? 1 : 0; },
    pavers: (u, v) => { const row = fl(v / 0.3), uu = u + (row & 1) * 0.3; return (md(v, 0.3) < 0.025 || md(uu, 0.6) < 0.025) ? -1 : (hsh(fl(uu / 0.6), row, 109) < 0.2 ? 1 : 0); },
  };
  for (const k in TEXS) if (!TEX[k]) TEX[k] = TEXS[k];

  // ---- a local frame: +y the way the thing faces (f: 'S' 'N' 'E' 'W'), +x to its right hand seen from the front ------------------------
  const DIRS = { S: [[-1, 0], [0, -1]], N: [[1, 0], [0, 1]], E: [[0, -1], [1, 0]], W: [[0, 1], [-1, 0]] };
  function at(e, n, f) { const d = DIRS[f] || DIRS.S; return { e, n, x: d[0], y: d[1], f: f || 'S' }; }
  const lpt = (L, x, y) => [L.e + L.x[0] * x + L.y[0] * y, L.n + L.x[1] * x + L.y[1] * y];
  function lbox(C, L, x0, x1, y0, y1, z0, z1, mat, o) { const a = lpt(L, x0, y0), b = lpt(L, x1, y1);
    box(C, Math.min(a[0], b[0]), Math.max(a[0], b[0]), Math.min(a[1], b[1]), Math.max(a[1], b[1]), z0, z1, mat, o); }

  // ---- a wall with openings under any outline (u along it, z up): NmcStores' wall, its outline given ------------------------------------
  function clipAx(Q, ax, v, keepGreater) { const out = []; for (let i = 0; i < Q.length; i++) { const a = Q[i], b = Q[(i + 1) % Q.length], ia = keepGreater ? a[ax] >= v - 1e-9 : a[ax] <= v + 1e-9, ib = keepGreater ? b[ax] >= v - 1e-9 : b[ax] <= v + 1e-9;
    if (ia) out.push(a); if (ia !== ib) { const t = (v - a[ax]) / (b[ax] - a[ax]), q = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]; q[ax] = v; out.push(q); } } return out; }
  const area2 = (Q) => { let s = 0; for (let i = 0; i < Q.length; i++) { const a = Q[i], b = Q[(i + 1) % Q.length]; s += a[0] * b[1] - b[0] * a[1]; } return Math.abs(s) / 2; };
  function pieces(outline, holes) {
    const us = [...new Set(holes.flatMap(h => [h.u0, h.u1]))].sort((a, b) => a - b), umin = Math.min(...outline.map(p => p[0])), umax = Math.max(...outline.map(p => p[0]));
    const cuts = [umin, ...us.filter(u => u > umin + 1e-6 && u < umax - 1e-6), umax], res = [];
    for (let i = 0; i + 1 < cuts.length; i++) { const ua = cuts[i], ub = cuts[i + 1], Q = clipAx(clipAx(outline, 0, ua, true), 0, ub, false); if (Q.length < 3 || area2(Q) < 1e-6) continue;
      const hs = holes.filter(h => h.u0 <= ua + 1e-6 && h.u1 >= ub - 1e-6).sort((a, b) => a.z0 - b.z0);
      if (!hs.length) { res.push(Q); continue; }
      let zlo = -1e9; for (const h of hs) { const R = clipAx(clipAx(Q, 1, zlo, true), 1, h.z0, false); if (R.length >= 3 && area2(R) > 1e-6) res.push(R); zlo = Math.max(zlo, h.z1); }
      const R = clipAx(Q, 1, zlo, true); if (R.length >= 3 && area2(R) > 1e-6) res.push(R); }
    return res; }
  /* w: { a: [e, n], b: [e, n], out: [e, n] outward, outline: [[u, z]...], holes: [{u0, u1, z0, z1}], mat, tex, inMat, inTex, revMat, t, tag } */
  function wallX(C, w) {
    const t = w.t || 0.3, holes = w.holes || [], L = Math.hypot(w.b[0] - w.a[0], w.b[1] - w.a[1]), d = [(w.b[0] - w.a[0]) / L, (w.b[1] - w.a[1]) / L], no = w.out;
    const M = (u, z, off) => [w.a[0] + d[0] * u + no[0] * (off || 0), w.a[1] + d[1] * u + no[1] * (off || 0), z];
    const outline = w.outline || [[0, 0], [L, 0], [L, w.top || 3], [0, w.top || 3]];
    for (const Q of pieces(outline, holes)) {
      F(C, Q.map(p => M(p[0], p[1], 0)), w.mat || 'brick', { uv: Q.map(p => [p[0], p[1]]), tex: w.tex, tag: w.tag });
      F(C, Q.slice().reverse().map(p => M(p[0], p[1], -t)), w.inMat || 'white', { tag: 'wall.inside', tex: w.inTex || null, uv: w.inTex ? Q.slice().reverse().map(p => [p[0], p[1]]) : null }); }
    for (const h of holes) { const q = (u0, za, u1, zb) => F(C, [M(u0, za, 0), M(u1, zb, 0), M(u1, zb, -t), M(u0, za, -t)], w.revMat || 'cream', { tag: w.tag, b: -1 });
      q(h.u0, h.z0, h.u0, h.z1); q(h.u1, h.z0, h.u1, h.z1); if (h.z0 > 0.01) q(h.u0, h.z0, h.u1, h.z0); q(h.u0, h.z1, h.u1, h.z1); }
    return { M, L, drop: false, capZ: null, t };
  }

  // ---- a roof plane a b c d (each [e, n, z]): a to b its eave, d to c its ridge; the texture runs up the slope ----------------------------
  function roofQ(C, a, b, c, d, mat, o) { o = o || {}; const run = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]), up = Math.hypot(d[0] - a[0], d[1] - a[1], d[2] - a[2]);
    const tex = o.tex && o.tex === TEX.seam && TEX.seamRoof ? TEX.seamRoof : (o.tex || null); // a seam roof takes the roof's own seam (lib/lookRules.js)
    return F(C, [a, b, c, d], mat, { tag: o.tag || 'roof.plane', tex, uv: tex ? [[0, 0], [run, 0], [run, up], [0, up]] : null, b: o.b || 0 }); }

  // ---- a railing from a to b (each [e, n]) on z: posts, a top and a foot rail, pickets; o.gaps [[u0, u1]] left open ---------------------
  function rail(C, a, b, z, o) { o = o || {}; const m = o.mat || 'trimW', h = o.h || 0.9, L = Math.hypot(b[0] - a[0], b[1] - a[1]); if (L < 0.05) return;
    const d = [(b[0] - a[0]) / L, (b[1] - a[1]) / L], P = (u, zz) => [a[0] + d[0] * u, a[1] + d[1] * u, zz], gaps = (o.gaps || []).map(g => [Math.min(g[0], g[1]), Math.max(g[0], g[1])]);
    let runs = [[0, L]]; for (const g of gaps) runs = runs.flatMap(([s0, s1]) => (g[1] <= s0 || g[0] >= s1) ? [[s0, s1]] : [[s0, g[0]], [g[1], s1]].filter(q => q[1] - q[0] > 0.05));
    for (const [s0, s1] of runs) { const np = Math.max(1, Math.round((s1 - s0) / 1.5));
      for (let i = 0; i <= np; i++) { const u = s0 + (s1 - s0) * i / np; stick(C, P(u, z), P(u, z + h + 0.04), 0.07, m, { tag: 'rail.post' }); }
      stick(C, P(s0, z + h), P(s1, z + h), 0.05, m, { tag: 'rail.top' }); stick(C, P(s0, z + 0.12), P(s1, z + 0.12), 0.035, m, { tag: 'rail.foot' });
      const nk = Math.max(1, Math.round((s1 - s0) / 0.25)); for (let i = 1; i < nk; i++) { const u = s0 + (s1 - s0) * i / nk; stick(C, P(u, z + 0.12), P(u, z + h), 0.025, m, { tag: 'rail.picket', noA: true }); } } }

  // ---- a cylinder lying along e, from e0 to e1, its axis at (n, z): a wheel, a roll, a drum on its side ---------------------------------
  function hcyl(C, e0, e1, n, z, r, k, mat, o) { o = o || {}; const Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q.push([n + Math.cos(a) * r, z + Math.sin(a) * r]); }
    for (let i = 0; i < k; i++) { const a = Q[i], b = Q[(i + 1) % k]; F(C, [[e0, a[0], a[1]], [e1, a[0], a[1]], [e1, b[0], b[1]], [e0, b[0], b[1]]], mat, { tag: o.tag, b: o.b || 0 }); }
    F(C, Q.map(p => [e1, p[0], p[1]]), o.cap || mat, { tag: o.tag }); F(C, Q.slice().reverse().map(p => [e0, p[0], p[1]]), o.cap || mat, { tag: o.tag }); }

  // ---- small things --------------------------------------------------------------------------------------------------------------------
  function buoy(C, e, n, z, ms) { ms = ms || ['trimW', 'red', 'yel']; cyl(C, e, n, 0.1, z - 0.3, z - 0.08, 7, ms[0], { tag: 'buoy' }); cyl(C, e, n, 0.1, z - 0.08, z + 0.02, 7, ms[1], { tag: 'buoy' });
    cyl(C, e, n, 0.085, z + 0.02, z + 0.14, 7, ms[2], { tag: 'buoy', top: ms[2] }); cyl(C, e, n, 0.02, z + 0.14, z + 0.3, 4, 'wood', { tag: 'buoy.stick' }); }
  function chairD(C, e, n, z, f, m) { const L = at(e, n, f), q = { tag: 'seat.chair' }; m = m || 'wood';
    for (const [x, y] of [[-0.19, -0.19], [0.19, -0.19], [-0.19, 0.19], [0.19, 0.19]]) lbox(C, L, x - 0.025, x + 0.025, y - 0.025, y + 0.025, z, z + 0.44, m, q);
    lbox(C, L, -0.22, 0.22, -0.22, 0.22, z + 0.44, z + 0.48, m, q); lbox(C, L, -0.22, 0.22, -0.24, -0.2, z + 0.48, z + 0.92, m, { tag: q.tag, tex: TEX.slats }); }
  function rtable(C, e, n, z, r, h, m) { m = m || 'iron'; cyl(C, e, n, r * 0.55, z, z + 0.03, 8, m, { tag: 'table.foot' }); cyl(C, e, n, 0.04, z + 0.03, z + h - 0.04, 6, m, { tag: 'table.stem' }); cyl(C, e, n, r, z + h - 0.04, z + h, 10, m, { tag: 'table.top', top: m, topB: 1 }); }
  function table(C, e, n, z, w, d, h, m) { m = m || 'wood'; for (const [x, y] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) box(C, e + x * (w / 2 - 0.06) - 0.03, e + x * (w / 2 - 0.06) + 0.03, n + y * (d / 2 - 0.06) - 0.03, n + y * (d / 2 - 0.06) + 0.03, z, z + h - 0.04, m, { tag: 'table.leg' });
    box(C, e - w / 2, e + w / 2, n - d / 2, n + d / 2, z + h - 0.04, z + h, m, { tag: 'table.top', topB: 1 }); }
  function umbrella(C, e, n, z, r, h, m1, m2) { m1 = m1 || 'red'; m2 = m2 || m1; const k = 8, zr = z + h - 0.42, za = z + h + 0.08;
    stick(C, [e, n, z], [e, n, za + 0.1], 0.04, 'trimW', { tag: 'umbrella.pole' });
    for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI, b = (i + 1.5) / k * 2 * Math.PI, A = [e + Math.cos(a) * r, n + Math.sin(a) * r, zr], B2 = [e + Math.cos(b) * r, n + Math.sin(b) * r, zr], m = i % 2 ? m2 : m1;
      F(C, [A, B2, [e, n, za]], m, { tag: 'umbrella.cloth' }); F(C, [[A[0], A[1], zr - 0.12], [B2[0], B2[1], zr - 0.12], B2, A], m, { tag: 'umbrella.valance' }); } }
  function plant(C, e, n, z, s, bloom) { s = s || 1; cyl(C, e, n, 0.2 * s, z, z + 0.32 * s, 8, 'terra', { tag: 'plant.pot', top: 'soil' }); cyl(C, e, n, 0.26 * s, z + 0.32 * s, z + 0.7 * s, 8, 'leaf', { tag: 'plant.leaves', top: bloom || 'leaf' }); }
  const notHere = (name) => () => { throw new Error('NmcShoreLane.lib.' + name + ' is a house part of the undelivered shore-lane/nmcShoreLane.js: the stand-in in nmc-main-street-plaza-kit does not draw houses'); };

  root.NmcShoreLane = { revision: 'stand-in 1.0 (nmc-main-street-plaza-kit: the builders the delivered kits call, written in the repository)', standIn: true,
    lib: { at, lbox, wallX, roofQ, rail, hcyl, buoy, chairD, rtable, table, umbrella, plant, clipAx, pieces, sash: notHere('sash'), doorX: notHere('doorX'), adk: notHere('adk'), sofa: notHere('sofa'), corner: notHere('corner') } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
