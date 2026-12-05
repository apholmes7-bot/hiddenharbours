/* NINE MILE CREEK, THE NORTH CREEK BAKE: the builders the creek houses take from the Shore Lane kit (globalThis.NmcShoreLane.lib).
   north-creek/nmcCreekHouses.js names shore-lane/nmcShoreLane.js as a dependency and that file is not in the repository, so the
   seven houses could not draw. This file supplies the fifteen builders the houses call, written from their call sites, on NmcStores'
   own library (plaza-stores/nmcStores.js: load it first). It installs itself only when no NmcShoreLane is loaded, so the delivered
   Shore Lane kit, when it lands, takes its place without an edit here.
   Plan metres (e east, n north, z up), 32 px = 1 m, the fixed camera. No dither, no keyline: an edge is the next face one tone down.
     wallX   a wall with openings under any outline  { a, b, out, outline [[u, z]..] | (z0, top), holes, mat, tex, inMat, inTex, revMat, t, tag }
     sash    a hung window in a hole { lites [cols, rows], trim, shutter, box }      doorX   a door or a French pair { mat, glass, trim, lantern, french }
     roofQ   one roof plane a, b (the eave), c, d (the ridge)                        rail    posts, a cap and balusters a -> b at z { mat, gaps, h }
     at / lbox   a seat's frame (x to its right, y the way it faces) and a box in it
     adk . chairD . sofa . table . rtable . umbrella . plant . corner                the yard furniture and a corner board              */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('shoreLaneLib.js: load nmcStores.js first');
  if (root.NmcShoreLane && root.NmcShoreLane.lib) return;
  const { md, hsh, TEX, F, box, stick, cyl, fbox, lamp } = NS.lib, fl = Math.floor;

  // ---- ramps, dark to light: the houses' cladding, trim, roofs, timber and yard colours -------------------------------------------------
  Object.assign(NS.RAMP, {
    trimW: ['#8f9390', '#a9adaa', '#c1c5c1', '#d6d9d5', '#e6e8e3', '#f2f3ee'], clapW: ['#878b88', '#a0a4a1', '#b9bdb9', '#cfd2ce', '#e0e2dd', '#eeefe9'],
    plaster: ['#7f7868', '#978f7d', '#afa794', '#c5bdaa', '#d8d1bf', '#e7e1d1'], iron: ['#17191c', '#1f2226', '#282c31', '#32373d', '#3d434a', '#4a5159'],
    deck: ['#4b3f33', '#5f5041', '#746351', '#897762', '#9d8b75', '#b09f89'], barn: ['#46150f', '#5c1c14', '#73251a', '#8a3022', '#a03e2d', '#b4503c'],
    stone: ['#4d4b46', '#605e58', '#74726b', '#88867e', '#9c9a91', '#afada4'], roofA: ['#22252a', '#2c3036', '#373c43', '#434951', '#50575f', '#5e666f'],
    roofB: ['#3a2c22', '#4a392c', '#5b4737', '#6d5643', '#7f6650', '#91775e'], roofG: ['#1f2f29', '#283c34', '#324a40', '#3d594d', '#49695b', '#56796a'],
    shingleH: ['#55503f', '#6a6450', '#807962', '#958e75', '#a9a289', '#bcb59d'], shingleG: ['#4b4d4a', '#5e615d', '#727570', '#868983', '#9a9d96', '#adb0a9'],
    clapB: ['#27384a', '#32475d', '#3e5771', '#4b6885', '#5a7a99', '#6b8cab'], clapY: ['#7d6a35', '#978143', '#b09852', '#c6ae64', '#d9c37a', '#e8d693'],
    clapG: ['#33453a', '#415648', '#506858', '#607b68', '#718e7a', '#84a18d'], clapR: ['#4e1f1a', '#662822', '#7e332b', '#964036', '#ab5044', '#bd6456'],
    navy: ['#131c2e', '#1a263d', '#22314e', '#2b3e61', '#364c75', '#435c8a'], seaG: ['#1f463f', '#295a51', '#346f64', '#418578', '#519b8c', '#65b0a0'],
    butter: ['#8a763c', '#a48e4b', '#bda65c', '#d2bc70', '#e3d089', '#f0e1a6'], chalk: ['#7e8588', '#979ea1', '#afb6b8', '#c5cbcc', '#d8dddd', '#e8ebea'],
    terra: ['#5a2e1d', '#733b25', '#8c4a2f', '#a55b3b', '#bb6f4b', '#ce8660'], bloomR: ['#5e1420', '#7c1b2a', '#9b2436', '#b83245', '#d04a5b', '#e26b79'],
    bloomP: ['#7a3a5c', '#964a73', '#b05d8a', '#c775a1', '#d992b8', '#e8b1cd'], bloomW: ['#8b8f84', '#a5a99d', '#bdc1b5', '#d2d5ca', '#e3e5dc', '#f0f1ea'],
    bloomY: ['#7f6a16', '#9b821d', '#b79a27', '#cfb138', '#e1c654', '#efd97a'], grassD: ['#1d3a20', '#254829', '#2e5733', '#38673e', '#44784b', '#52895a'],
  });
  // ---- surfaces: u along the face, v up it, metres. 0 the fill, -1 / -2 one or two tones down, 1 one up ------------------------------------
  Object.assign(TEX, {
    clap: (u, v) => md(v, 0.14) < 0.03 ? -1 : 0,
    shingle: (u, v) => { const r = fl(v / 0.16), uo = u + (r & 1) * 0.09; if (md(v, 0.16) < 0.03) return -1; if (md(uo, 0.18) < 0.022) return -1; const h = hsh(fl(uo / 0.18), r, 201); return h > 0.84 ? 1 : h < 0.14 ? -1 : 0; },
    roofSh: (u, v) => { const r = fl(v / 0.2), uo = u + (r & 1) * 0.16; if (md(v, 0.2) < 0.035) return -1; const h = hsh(fl(uo / 0.32), r, 202); return h > 0.86 ? 1 : h < 0.2 ? -1 : 0; },
    boardsE: (u, v) => { const j = fl(v / 0.14); if (md(v, 0.14) < 0.022) return -1; const h = hsh(fl((u + hsh(j, 1, 203) * 2) / 1.9), j, 204); return h > 0.8 ? 1 : h < 0.18 ? -1 : 0; },
    boardsN: (u, v) => { const j = fl(u / 0.14); if (md(u, 0.14) < 0.022) return -1; const h = hsh(j, fl((v + hsh(j, 1, 205) * 2) / 1.9), 206); return h > 0.8 ? 1 : h < 0.18 ? -1 : 0; },
    fieldstone: (u, v) => { const j = fl(v / 0.26), uo = u + hsh(j, 2, 207) * 0.7, w = 0.3 + 0.3 * hsh(fl(uo / 0.5), j, 208); if (md(v, 0.26) < 0.03 || md(uo, w) < 0.03) return -2; const h = hsh(fl(uo / w), j, 209); return h < 0.3 ? -1 : h > 0.72 ? 1 : 0; },
    flag: (u, v) => { const j = fl(v / 0.55), uo = u + hsh(j, 3, 210) * 0.8, w = 0.5 + 0.4 * hsh(fl(uo / 0.9), j, 211); if (md(v, 0.55) < 0.03 || md(uo, w) < 0.03) return -1; const h = hsh(fl(uo / w), j, 212); return h < 0.25 ? -1 : h > 0.8 ? 1 : 0; },
    cover: (u, v) => md(u, 0.5) < 0.03 ? -1 : 0,
  });

  // ---- a wall under any outline, in (u along it, z): the stores' wall, its opening logic, without the section cut -------------------------
  function clipAx(Q, ax, v, keepGreater) { const out = []; for (let i = 0; i < Q.length; i++) { const a = Q[i], b = Q[(i + 1) % Q.length], ia = keepGreater ? a[ax] >= v - 1e-9 : a[ax] <= v + 1e-9, ib = keepGreater ? b[ax] >= v - 1e-9 : b[ax] <= v + 1e-9;
    if (ia) out.push(a); if (ia !== ib) { const t = (v - a[ax]) / (b[ax] - a[ax]), q = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]; q[ax] = v; out.push(q); } } return out; }
  const area2 = (Q) => { let s = 0; for (let i = 0; i < Q.length; i++) { const a = Q[i], b = Q[(i + 1) % Q.length]; s += a[0] * b[1] - b[0] * a[1]; } return Math.abs(s) / 2; };
  function pieces(outline, holes) {
    const us = [...new Set(holes.flatMap(h => [h.u0, h.u1]))].sort((a, b) => a - b), umin = Math.min(...outline.map(p => p[0])), umax = Math.max(...outline.map(p => p[0]));
    const cuts = [umin, ...us.filter(u => u > umin + 1e-6 && u < umax - 1e-6), umax], res = [];
    for (let i = 0; i + 1 < cuts.length; i++) { const ua = cuts[i], ub = cuts[i + 1], Q = clipAx(clipAx(outline, 0, ua, true), 0, ub, false); if (Q.length < 3 || area2(Q) < 1e-6) continue;
      const hs = holes.filter(h => h.u0 <= ua + 1e-6 && h.u1 >= ub - 1e-6).sort((a, b) => a.z0 - b.z0); if (!hs.length) { res.push(Q); continue; }
      let zlo = -1e9; for (const h of hs) { const R = clipAx(clipAx(Q, 1, zlo, true), 1, h.z0, false); if (R.length >= 3 && area2(R) > 1e-6) res.push(R); zlo = h.z1; }
      const R = clipAx(Q, 1, zlo, true); if (R.length >= 3 && area2(R) > 1e-6) res.push(R); }
    return res; }
  function wallX(C, w) { const t = w.t || 0.2, holes = w.holes || [], L = Math.hypot(w.b[0] - w.a[0], w.b[1] - w.a[1]), d = [(w.b[0] - w.a[0]) / L, (w.b[1] - w.a[1]) / L], no = w.out, z0 = w.z0 || 0;
    const M = (u, z, off) => [w.a[0] + d[0] * u + no[0] * off, w.a[1] + d[1] * u + no[1] * off, z], outline = w.outline || [[0, z0], [L, z0], [L, w.top], [0, w.top]];
    for (const Q of pieces(outline, holes)) { F(C, Q.map(p => M(p[0], p[1], 0)), w.mat || 'clapW', { uv: Q.map(p => [p[0], p[1]]), tex: w.tex, tag: w.tag });
      F(C, Q.map(p => M(p[0], p[1], -t)).reverse(), w.inMat || 'plaster', { tag: 'wall.inside', tex: w.inTex || null, uv: w.inTex ? Q.map(p => [p[0], p[1]]).reverse() : null }); }
    for (const h of holes) { const q = (u0, za, u1, zb) => F(C, [M(u0, za, 0), M(u1, zb, 0), M(u1, zb, -t), M(u0, za, -t)], w.revMat || 'trimW', { tag: w.tag, b: -1 });
      q(h.u0, h.z0, h.u0, h.z1); q(h.u1, h.z0, h.u1, h.z1); q(h.u0, h.z0, h.u1, h.z0); q(h.u0, h.z1, h.u1, h.z1); }
    return { M, L, drop: false, capZ: null, t }; }

  // ---- a hung sash: glass that lights after dark (em win:n), a frame and a sill, muntins, shutters and a flower box on request -------------
  function sash(C, Wf, h, o) { o = o || {}; const M = Wf.M, tr = o.trim || 'trimW', em = 'win:' + (C.win++), fw = 0.07, T = (u0, u1, z0, z1, o0, o1, m, tag) => fbox(C, M, u0, u1, z0, z1, o0, o1, m || tr, { tag: tag || 'win.frame' });
    F(C, [M(h.u0, h.z0, -0.06), M(h.u1, h.z0, -0.06), M(h.u1, h.z1, -0.06), M(h.u0, h.z1, -0.06)], 'glass', { tag: 'win.glass', em });
    if (h.z1 - h.z0 > 0.6) F(C, [M(h.u0 + 0.08, h.z1 - 0.46, -0.055), M(h.u0 + 0.36, h.z1 - 0.46, -0.055), M(h.u0 + 0.13, h.z1 - 0.14, -0.055)], 'glassHi', { tag: 'win.glass', em });
    T(h.u0 - fw, h.u0, h.z0, h.z1, -0.06, 0.03); T(h.u1, h.u1 + fw, h.z0, h.z1, -0.06, 0.03); T(h.u0 - fw - 0.02, h.u1 + fw + 0.02, h.z1, h.z1 + fw + 0.02, -0.06, 0.05); T(h.u0 - fw - 0.04, h.u1 + fw + 0.04, h.z0 - fw, h.z0, -0.06, 0.07);
    const zm = (h.z0 + h.z1) / 2; T(h.u0, h.u1, zm - 0.03, zm + 0.03, -0.06, -0.01);
    const [c, r] = o.lites || [2, 2]; for (let k = 1; k < c; k++) { const u = h.u0 + (h.u1 - h.u0) * k / c; T(u - 0.018, u + 0.018, h.z0, h.z1, -0.06, -0.03); }
    for (let k = 1; k < r; k++) for (const [za, zb] of [[h.z0, zm], [zm, h.z1]]) { const z = za + (zb - za) * k / r; T(h.u0, h.u1, z - 0.018, z + 0.018, -0.06, -0.03); }
    if (o.shutter) { const sm = typeof o.shutter === 'string' ? o.shutter : 'navy', sw = Math.min(0.42, (h.u1 - h.u0) / 2); for (const [a, b] of [[h.u0 - fw - sw - 0.02, h.u0 - fw - 0.02], [h.u1 + fw + 0.02, h.u1 + fw + sw + 0.02]]) fbox(C, M, a, b, h.z0 - 0.02, h.z1 + 0.04, 0, 0.04, sm, { tag: 'win.shutter', tex: TEX.slats }); }
    if (o.box) { const bm = typeof o.box === 'string' ? o.box : 'trimW'; fbox(C, M, h.u0 - 0.06, h.u1 + 0.06, h.z0 - 0.3, h.z0 - 0.07, 0, 0.22, bm, { tag: 'win.box', topMat: 'soil' });
      for (let u = h.u0 + 0.06, k = 0; u < h.u1 - 0.05; u += 0.2, k++) { const p = M(u + 0.07, h.z0 - 0.07, 0.11), q = 0.08; box(C, p[0] - q, p[0] + q, p[1] - q, p[1] + q, p[2], p[2] + 0.13 + 0.05 * hsh(k, 3, 220), hsh(k, 5, 221) < 0.55 ? 'bloomR' : 'leaf', { tag: 'win.bloom' }); } } }

  // ---- a door: a panelled leaf with a light over, or a French pair; its casing, a sill, and a lantern beside it that lights the step ------
  function doorX(C, Wf, h, o) { o = o || {}; const M = Wf.M, tr = o.trim || 'trimW', m = o.mat || 'barn', T = (u0, u1, z0, z1, o0, o1, mm, tag, x) => fbox(C, M, u0, u1, z0, z1, o0, o1, mm, Object.assign({ tag }, x || {}));
    const leaf = (u0, u1, glassAll) => { T(u0, u1, h.z0, h.z1, -0.08, -0.04, m, 'door.leaf'); const em = 'win:' + (C.win++), g0 = glassAll ? h.z0 + 0.22 : h.z0 + 1.2, gl = [M(u0 + 0.14, g0, -0.036), M(u1 - 0.14, g0, -0.036), M(u1 - 0.14, h.z1 - 0.16, -0.036), M(u0 + 0.14, h.z1 - 0.16, -0.036)];
      if (glassAll || o.glass) { F(C, gl, 'glass', { tag: 'door.glass', em }); const um = (u0 + u1) / 2; T(um - 0.015, um + 0.015, g0, h.z1 - 0.16, -0.036, -0.02, m, 'door.muntin'); if (glassAll) for (let k = 1; k < 4; k++) { const z = g0 + (h.z1 - 0.16 - g0) * k / 4; T(u0 + 0.14, u1 - 0.14, z - 0.015, z + 0.015, -0.036, -0.02, m, 'door.muntin'); } }
      if (!glassAll) T(u0 + 0.16, u1 - 0.16, h.z0 + 0.2, h.z0 + 1.0, -0.04, -0.025, m, 'door.panel', { b: -1 }); };
    if (o.french) { const um = (h.u0 + h.u1) / 2; leaf(h.u0, um - 0.01, true); leaf(um + 0.01, h.u1, true); for (const u of [um - 0.1, um + 0.1]) T(u - 0.025, u + 0.025, h.z0 + 0.95, h.z0 + 1.07, -0.04, 0.02, 'iron', 'door.handle'); }
    else { leaf(h.u0, h.u1, false); T(h.u1 - 0.17, h.u1 - 0.11, h.z0 + 0.95, h.z0 + 1.05, -0.04, 0.03, 'steel', 'door.handle'); }
    T(h.u0 - 0.1, h.u0, h.z0, h.z1 + 0.1, -0.04, 0.04, tr, 'door.trim'); T(h.u1, h.u1 + 0.1, h.z0, h.z1 + 0.1, -0.04, 0.04, tr, 'door.trim'); T(h.u0 - 0.12, h.u1 + 0.12, h.z1, h.z1 + 0.13, -0.04, 0.06, tr, 'door.trim'); T(h.u0 - 0.06, h.u1 + 0.06, h.z0 - 0.05, h.z0, -0.08, 0.1, 'stone', 'door.sill');
    if (o.lantern != null) { const zl = h.z0 + 1.75, p = M(o.lantern, zl, 0.12); T(o.lantern - 0.03, o.lantern + 0.03, zl + 0.2, zl + 0.26, 0, 0.14, 'iron', 'lantern.arm'); T(o.lantern - 0.07, o.lantern + 0.07, zl - 0.02, zl + 0.2, 0.05, 0.19, 'iron', 'lantern.cage');
      F(C, [M(o.lantern - 0.05, zl + 0.01, 0.195), M(o.lantern + 0.05, zl + 0.01, 0.195), M(o.lantern + 0.05, zl + 0.16, 0.195), M(o.lantern - 0.05, zl + 0.16, 0.195)], 'glassHi', { tag: 'lantern.glass', em: 'win:lantern' }); lamp(C, p[0], p[1], p[2], '#ffcf86', 0.75, 3.4); } }

  // ---- a roof plane: a, b along the eave, c, d along the ridge; its courses run with the eave; the soffit under it one face ------------------
  function roofQ(C, a, b, c, d, mat, o) { o = o || {}; const Le = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]), Ls = Math.hypot(d[0] - a[0], d[1] - a[1], d[2] - a[2]), Lr = Math.hypot(c[0] - d[0], c[1] - d[1], c[2] - d[2]), off = (Le - Lr) / 2;
    F(C, [a, b, c, d], mat, { tag: o.tag || 'roof.plane', tex: o.tex || null, uv: o.tex ? [[0, 0], [Le, 0], [Le - off, Ls], [off, Ls]] : null, b: o.b || 0 });
    if (!o.noUnder) F(C, [d, c, b, a].map(p => [p[0], p[1], p[2] - 0.05]), o.under || 'trimW', { tag: 'roof.soffit', b: -1 }); }

  // ---- a rail a -> b at z: square posts, a cap, a shoe rail and balusters; gaps [[s0, s1]..] leave the stairs open ---------------------------
  function rail(C, a, b, z, o) { o = o || {}; const L = Math.hypot(b[0] - a[0], b[1] - a[1]); if (L < 0.05) return; const d = [(b[0] - a[0]) / L, (b[1] - a[1]) / L], P = (s) => [a[0] + d[0] * s, a[1] + d[1] * s], m = o.mat || 'trimW', h = o.h || 0.95;
    let runs = [[0, L]]; for (const [g0, g1] of o.gaps || []) runs = runs.flatMap(([s0, s1]) => (g1 <= s0 || g0 >= s1) ? [[s0, s1]] : [[s0, g0], [g1, s1]].filter(q => q[1] - q[0] > 0.05));
    for (const [s0, s1] of runs) { const n = Math.max(1, Math.ceil((s1 - s0) / 1.8)); for (let k = 0; k <= n; k++) { const p = P(s0 + (s1 - s0) * k / n); box(C, p[0] - 0.05, p[0] + 0.05, p[1] - 0.05, p[1] + 0.05, z, z + h + 0.04, m, { tag: 'rail.post' }); }
      const A = P(s0), Bq = P(s1); stick(C, [A[0], A[1], z + h], [Bq[0], Bq[1], z + h], 0.08, o.cap || m, { tag: 'rail.top' }); stick(C, [A[0], A[1], z + 0.1], [Bq[0], Bq[1], z + 0.1], 0.05, m, { tag: 'rail.shoe' });
      for (let s = s0 + 0.14; s < s1 - 0.08; s += 0.14) { const p = P(s); box(C, p[0] - 0.016, p[0] + 0.016, p[1] - 0.016, p[1] + 0.016, z + 0.1, z + h - 0.03, m, { tag: 'rail.baluster', noTop: true }); } } }

  // ---- a seat's frame: x to its right, y the way it faces (f: S, N, E or W); a box in it ------------------------------------------------------
  const DIRS = { S: [[-1, 0], [0, -1]], N: [[1, 0], [0, 1]], E: [[0, -1], [1, 0]], W: [[0, 1], [-1, 0]] };
  const at = (e, n, f) => { const D = DIRS[f] || DIRS.S; return { e, n, x: D[0], y: D[1] }; };
  function lbox(C, L, x0, x1, y0, y1, z0, z1, mat, o) { const p = [L.e + L.x[0] * x0 + L.y[0] * y0, L.n + L.x[1] * x0 + L.y[1] * y0], q = [L.e + L.x[0] * x1 + L.y[0] * y1, L.n + L.x[1] * x1 + L.y[1] * y1];
    box(C, Math.min(p[0], q[0]), Math.max(p[0], q[0]), Math.min(p[1], q[1]), Math.max(p[1], q[1]), z0, z1, mat, o); }
  // an Adirondack chair: a low sloped seat, a tall fanned back, wide arms
  function adk(C, e, n, z, f, m) { const L = at(e, n, f), o = { tag: 'seat.adk' }; m = m || 'trimW';
    lbox(C, L, -0.3, 0.3, -0.3, 0.38, z + 0.24, z + 0.32, m, o); lbox(C, L, -0.3, 0.3, -0.44, -0.3, z + 0.24, z + 0.98, m, Object.assign({ tex: TEX.cover }, o)); lbox(C, L, -0.2, 0.2, -0.46, -0.32, z + 0.98, z + 1.08, m, o);
    for (const x of [-0.4, 0.3]) { lbox(C, L, x, x + 0.1, -0.4, 0.42, z + 0.5, z + 0.55, m, o); lbox(C, L, x + 0.02, x + 0.08, 0.3, 0.38, z, z + 0.5, m, o); lbox(C, L, x + 0.02, x + 0.08, -0.4, -0.32, z, z + 0.5, m, o); } }
  function chairD(C, e, n, z, f, m) { const L = at(e, n, f), o = { tag: 'seat.chair' }; m = m || 'wood';
    lbox(C, L, -0.21, 0.21, -0.2, 0.22, z + 0.42, z + 0.47, m, o); lbox(C, L, -0.21, 0.21, -0.24, -0.2, z + 0.47, z + 0.9, m, o);
    for (const [x, y] of [[-0.2, -0.22], [0.16, -0.22], [-0.2, 0.17], [0.16, 0.17]]) lbox(C, L, x, x + 0.04, y, y + 0.04, z, z + 0.42, m, o); }
  function sofa(C, e, n, z, f, w, m) { const L = at(e, n, f), hw = (w || 2) / 2, o = { tag: 'seat.sofa' }; m = m || 'cushion';
    lbox(C, L, -hw, hw, -0.42, 0.4, z + 0.08, z + 0.3, 'wood', o); lbox(C, L, -hw + 0.12, hw - 0.12, -0.3, 0.4, z + 0.3, z + 0.46, m, { tag: 'seat.cushion', b: 1 }); lbox(C, L, -hw, hw, -0.46, -0.3, z + 0.08, z + 0.82, m, o);
    for (const x of [-hw, hw - 0.14]) lbox(C, L, x, x + 0.14, -0.42, 0.4, z + 0.08, z + 0.6, 'wood', o); }
  function table(C, e0, e1, n0, n1, z, h, m, o) { o = o || {}; m = m || 'wood'; box(C, e0, e1, n0, n1, z + h - 0.06, z + h, m, { tag: 'table.top', topTex: o.topTex || null, topB: 1 });
    for (const e of [e0 + 0.06, e1 - 0.13]) for (const n of [n0 + 0.06, n1 - 0.13]) box(C, e, e + 0.07, n, n + 0.07, z, z + h - 0.06, m, { tag: 'table.leg', noTop: true }); }
  function rtable(C, e, n, z, r, h, m) { m = m || 'iron'; cyl(C, e, n, r, z + h - 0.05, z + h, 10, m, { tag: 'table.top', topB: 1 }); cyl(C, e, n, 0.04, z + 0.03, z + h - 0.05, 6, m, { tag: 'table.leg', noTop: true }); cyl(C, e, n, r * 0.55, z, z + 0.03, 8, m, { tag: 'table.foot' }); }
  // a market umbrella: a pole and eight gores, alternate gores in the second colour
  function umbrella(C, e, n, z, r, h, m, m2) { m = m || 'navy'; m2 = m2 || m; cyl(C, e, n, 0.03, z, z + h + 0.12, 6, 'wood', { tag: 'umbrella.pole' }); const k = 8, ze = z + h - 0.42, zt = z + h;
    for (let i = 0; i < k; i++) { const a0 = i / k * 2 * Math.PI, a1 = (i + 1) / k * 2 * Math.PI, A = [e + Math.cos(a0) * r, n + Math.sin(a0) * r, ze], Bq = [e + Math.cos(a1) * r, n + Math.sin(a1) * r, ze], mm = i % 2 ? m2 : m;
      F(C, [A, Bq, [e, n, zt]], mm, { tag: 'umbrella.gore' }); F(C, [Bq, A, [e, n, zt - 0.03]], mm, { tag: 'umbrella.under', b: -2 }); } }
  // a planter: a clay pot, a mound of leaf, blooms by name (red, pink, white, yellow, blue)
  const BLOOM = { red: 'bloomR', pink: 'bloomP', white: 'bloomW', yellow: 'bloomY', yel: 'bloomY', blue: 'hydB' };
  function plant(C, e, n, z, s, bloom) { s = s || 1; const r = 0.2 * s; cyl(C, e, n, r, z, z + 0.3 * s, 8, 'terra', { tag: 'plant.pot', top: 'soil' });
    for (let k = 0; k < 7; k++) { const a = k / 7 * 2 * Math.PI + 0.4, q = k ? r * 0.75 : 0, pe = e + Math.cos(a) * q, pn = n + Math.sin(a) * q, hh = (0.26 + 0.2 * hsh(k, 9, 230)) * s, w = 0.11 * s;
      box(C, pe - w, pe + w, pn - w, pn + w, z + 0.26 * s, z + 0.3 * s + hh, bloom && BLOOM[bloom] && hsh(k, 4, 231) < 0.55 ? BLOOM[bloom] : 'leaf', { tag: bloom ? 'plant.bloom' : 'plant.leaf' }); } }
  // a corner board up a wall's corner
  function corner(C, e, n, z0, z1, m) { box(C, e - 0.06, e + 0.06, n - 0.06, n + 0.06, z0, z1, m || 'trimW', { tag: 'house.corner', noTop: true }); }

  root.NmcShoreLane = { revision: 'north-creek-bake stand-in 1.0 (the builders the creek houses call; the delivered Shore Lane kit replaces it)', standIn: true, kinds: [],
    lib: { wallX, sash, doorX, roofQ, rail, at, lbox, adk, chairD, sofa, table, rtable, umbrella, plant, corner, BLOOM } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
