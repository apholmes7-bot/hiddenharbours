/* NINE MILE CREEK, THE SHORE KIT: A STAND-IN FOR SHORE LANE'S BUILDER LIBRARY (globalThis.NmcShoreLane, standIn: true).
   The south shore's estates (south-shore/nmcShoreEstates.js) and the creek houses (north-creek/nmcCreekHouses.js) draw their
   walls, sashes, doors, roofs, rails and garden furniture through Shore Lane's library (shore-lane/nmcShoreLane.js), and that
   file was never delivered with them. This file supplies the same names with the signatures those two files call, written
   from their call sites, so their recipes can be drawn. It is NOT the delivered Shore Lane kit: when that file arrives, load
   it in this one's place and re-bake (see ../README.md). Load plaza-stores/nmcStores.js first.
   Plan metres (e east, n north, z up), 32 px = 1 m, the fixed 40 degree camera. No dither, no keyline.
   lib: wallX sash doorX roofQ rail at lbox adk chairD sofa table rtable umbrella plant corner hcyl buoy */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('shoreLaneLib.js: load nmcStores.js first');
  const { md, hsh, TEX, F, box, stick, cyl, fbox, lamp } = NS.lib, fl = Math.floor;

  // ---- ramps, dark to light, added to the stores' table ---------------------------------------------------------------------------------
  Object.assign(NS.RAMP, {
    trimW: ['#7f8689', '#9aa1a3', '#b4babb', '#cdd1d0', '#e2e4e1', '#f1f1ec'], barn: ['#3f1614', '#551d19', '#6c2620', '#84312a', '#9b3f35', '#b05145'],
    deck: ['#544a3f', '#685d50', '#7d7162', '#928675', '#a69a89', '#b9ae9d'], iron: ['#17191c', '#1f2226', '#282c31', '#32373d', '#3e444a', '#4b5259'],
    roofA: ['#2c2d30', '#38393d', '#45474b', '#53555a', '#626469', '#727479'], navy: ['#121c33', '#182644', '#1f3156', '#283e6a', '#334d7f', '#425f95'],
    clapW: ['#8a8d88', '#a3a6a0', '#bbbdb6', '#d0d2ca', '#e2e3dc', '#efefe8'], plaster: ['#8b8474', '#a39c8b', '#bab3a2', '#cfc9b8', '#e0dbcb', '#eeeadc'],
    shingleG: ['#5b5850', '#706d63', '#858277', '#9a978b', '#aeab9f', '#c1beb2'], shingleH: ['#6a4f2f', '#81623c', '#98764b', '#ad8a5c', '#c09f70', '#d1b487'],
    flyO: ['#7a3410', '#9a4415', '#ba561c', '#d66b27', '#e8843c', '#f39f5a'], butter: ['#8f7f45', '#aa9856', '#c4b168', '#d9c77f', '#e8d999', '#f3e7b5'],
    skyB: ['#2a5578', '#356b93', '#4381ae', '#5697c4', '#70add6', '#8fc3e4'], slateB: ['#2b3440', '#364250', '#425061', '#4f5f72', '#5e6f83', '#6f8094'],
    seaG: ['#1f4a44', '#285d55', '#337168', '#40867b', '#52998e', '#68aca1'], terra: ['#5a2c1a', '#733a22', '#8c4a2c', '#a55c39', '#bb7149', '#cd8a5f'],
  });
  // ---- surfaces: u along the face (or e), v up it (or n), metres ---------------------------------------------------------------------------
  Object.assign(TEX, {
    boardsE: (u, v) => { const j = fl(v / 0.14); if (md(v, 0.14) < 0.016) return -1; const h = hsh(j, fl(u / 2.4 + j * 0.37), 301); return h < 0.2 ? -1 : h > 0.86 ? 1 : 0; },
    boardsN: (u, v) => { const i = fl(u / 0.14); if (md(u, 0.14) < 0.016) return -1; const h = hsh(i, fl(v / 2.4 + i * 0.37), 302); return h < 0.2 ? -1 : h > 0.86 ? 1 : 0; },
    clap: (u, v) => { const m = md(v, 0.13); return m < 0.022 ? -1 : m > 0.112 ? 1 : 0; },
    shingle: (u, v) => { const r = fl(v / 0.15), uo = u + hsh(r, 5, 303) * 0.4, w = 0.13 + 0.1 * hsh(fl(uo / 0.2), r, 304), i = fl(uo / w); if (md(v, 0.15) < 0.022) return -2; if (md(uo, w) < 0.02) return -1; const h = hsh(i, r, 305); return h < 0.26 ? -1 : h > 0.8 ? 1 : 0; },
    roofSh: (u, v) => { const r = fl(v / 0.18), uo = u + (r & 1) * 0.16; if (md(v, 0.18) < 0.022) return -1; const h = hsh(fl(uo / 0.32), r, 306); return h < 0.22 ? -1 : h > 0.84 ? 1 : 0; },
    fieldstone: (u, v) => { const j = fl(v / 0.24), uo = u + hsh(j, 6, 307) * 0.6, w = 0.24 + 0.32 * hsh(fl(uo / 0.4), j, 308), i = fl(uo / w); if (md(v, 0.24) < 0.03 || md(uo, w) < 0.03) return -2; const h = hsh(i, j, 309); return h < 0.3 ? -1 : h > 0.72 ? 1 : 0; },
    flag: (u, v) => { const j = fl(v / 0.62), uo = u + hsh(j, 9, 310) * 0.9, w = 0.5 + 0.55 * hsh(fl(uo / 0.8), j, 311), i = fl(uo / w); if (md(v, 0.62) < 0.03 || md(uo, w) < 0.03) return -2; const h = hsh(i, j, 312); return h < 0.24 ? -1 : h > 0.8 ? 1 : 0; },
    cover: (u, v) => (Math.abs(u) < 0.02 || md(v, 0.55) < 0.018) ? -1 : 0,
  });

  // ---- walls with openings: the stores' wall(), on any outline --------------------------------------------------------------------------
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
  const faceN = (C, o) => { const a = C.dir * Math.PI / 4, nx = -o[0], ny = -o[1]; return nx * Math.sin(a) + ny * Math.cos(a); };
  /* w: { a:[e,n], b:[e,n], out:[e,n] outward, outline:[[u,z]...] (or z0 and top), holes:[{u0,u1,z0,z1}], mat, tex, inMat, revMat, t, tag }
     -> { M(u, z, off), L, drop, capZ, t }, the frame its openings are hung in. In a section the faces towards the camera drop to the cut. */
  function wallX(C, w) {
    const t = w.t || 0.18, holes = w.holes || [], L = Math.hypot(w.b[0] - w.a[0], w.b[1] - w.a[1]), d = [(w.b[0] - w.a[0]) / L, (w.b[1] - w.a[1]) / L], no = w.out;
    const M = (u, z, off) => [w.a[0] + d[0] * u + no[0] * off, w.a[1] + d[1] * u + no[1] * off, z];
    let outline = w.outline || [[0, w.z0 || 0], [L, w.z0 || 0], [L, w.top], [0, w.top]], capZ = null; const drop = !!(C.s && C.s.cut) && faceN(C, no) < -0.2;
    if (drop) { capZ = (C.floor || 0) + C.s.cutH; outline = clipAx(outline, 1, capZ, false); }
    if (outline.length < 3) return { M, L, drop, capZ, t };
    for (const Q of pieces(outline, holes)) {
      F(C, Q.map(p => M(p[0], p[1], 0)), w.mat, { uv: Q.map(p => [p[0], p[1]]), tex: w.tex, tag: w.tag });
      F(C, Q.map(p => M(p[0], p[1], -t)).reverse(), w.inMat || 'plaster', { tag: 'wall.inside' }); }
    for (const h of holes) { const z1 = capZ != null ? Math.min(h.z1, capZ) : h.z1; if (z1 <= h.z0 + 1e-6) continue;
      const q = (u0, za, u1, zb) => F(C, [M(u0, za, 0), M(u1, zb, 0), M(u1, zb, -t), M(u0, za, -t)], w.revMat || 'trimW', { tag: w.tag, b: -1 });
      q(h.u0, h.z0, h.u0, z1); q(h.u1, h.z0, h.u1, z1); q(h.u0, h.z0, h.u1, h.z0); if (capZ == null || h.z1 < capZ - 1e-6) q(h.u0, h.z1, h.u1, h.z1); }
    if (capZ != null) for (let i = 0; i < outline.length; i++) { const a = outline[i], b = outline[(i + 1) % outline.length];
      if (Math.abs(a[0] - b[0]) < 1e-6 || Math.abs(a[1] - capZ) > 1e-6 || Math.abs(b[1] - capZ) > 1e-6) continue; let segs = [[Math.min(a[0], b[0]), Math.max(a[0], b[0])]];
      for (const h of holes) if (h.z0 < capZ - 1e-6 && h.z1 > capZ + 1e-6) segs = segs.flatMap(([s0, s1]) => (h.u1 <= s0 || h.u0 >= s1) ? [[s0, s1]] : [[s0, h.u0], [h.u1, s1]].filter(q => q[1] - q[0] > 1e-3));
      for (const [s0, s1] of segs) F(C, [M(s0, capZ, 0.012), M(s1, capZ, 0.012), M(s1, capZ, -t), M(s0, capZ, -t)], 'cap', { tag: 'cut.cap', b: 1 }); }
    return { M, L, drop, capZ, t };
  }
  const shown = (Wf, h) => Wf.capZ == null || h.z0 < Wf.capZ - 1e-6;

  // ---- a double-hung sash in its casing: lites [across, up] a sash, shutters, a flower box -------------------------------------------------
  function sash(C, Wf, h, o) { o = o || {}; if (!shown(Wf, h)) return; const M = Wf.M, tr = o.trim || 'trimW', em = 'win:' + (C.win++), cw = 0.07, zm = (h.z0 + h.z1) / 2, [lc, lr] = o.lites || [2, 2];
    F(C, [M(h.u0, h.z0, -0.06), M(h.u1, h.z0, -0.06), M(h.u1, h.z1, -0.06), M(h.u0, h.z1, -0.06)], 'glass', { tag: 'win.glass', em });
    if (h.z1 - h.z0 > 0.6) F(C, [M(h.u0 + 0.08, h.z1 - 0.46, -0.055), M(h.u0 + 0.36, h.z1 - 0.46, -0.055), M(h.u0 + 0.13, h.z1 - 0.14, -0.055)], 'glassHi', { tag: 'win.glass', em });
    const T = (u0, u1, z0, z1, o0, o1, tag) => fbox(C, M, u0, u1, z0, z1, o0, o1, tr, { tag: tag || 'win.frame' });
    T(h.u0 - cw, h.u0, h.z0, h.z1, -0.06, 0.03, 'win.casing'); T(h.u1, h.u1 + cw, h.z0, h.z1, -0.06, 0.03, 'win.casing'); T(h.u0 - cw - 0.03, h.u1 + cw + 0.03, h.z1, h.z1 + cw + 0.03, -0.06, 0.05, 'win.head'); T(h.u0 - cw - 0.04, h.u1 + cw + 0.04, h.z0 - 0.07, h.z0, -0.06, 0.08, 'win.sill');
    T(h.u0, h.u1, zm - 0.03, zm + 0.03, -0.06, -0.01, 'win.rail');
    for (let k = 1; k < lc; k++) { const u = h.u0 + (h.u1 - h.u0) * k / lc; T(u - 0.018, u + 0.018, h.z0, h.z1, -0.06, -0.025, 'win.muntin'); }
    for (const [za, zb] of [[h.z0, zm], [zm, h.z1]]) for (let k = 1; k < lr; k++) { const z = za + (zb - za) * k / lr; T(h.u0, h.u1, z - 0.018, z + 0.018, -0.06, -0.025, 'win.muntin'); }
    if (o.shutter) { const sm = typeof o.shutter === 'string' ? o.shutter : 'navy', sw = (h.u1 - h.u0) / 2;
      for (const [u0, u1] of [[h.u0 - cw - sw, h.u0 - cw], [h.u1 + cw, h.u1 + cw + sw]]) fbox(C, M, u0, u1, h.z0, h.z1, 0, 0.04, sm, { tag: 'win.shutter', tex: TEX.louvre }); }
    if (o.box) { const bm = typeof o.box === 'string' ? o.box : 'trimW', bl = ['pink', 'hydB', 'red', 'yel'];
      fbox(C, M, h.u0 - 0.06, h.u1 + 0.06, h.z0 - 0.3, h.z0 - 0.07, 0, 0.2, bm, { tag: 'win.box', topMat: 'soil' });
      const n = Math.max(2, Math.round((h.u1 - h.u0) / 0.24)); for (let k = 0; k < n; k++) { const u = h.u0 + (h.u1 - h.u0) * (k + 0.5) / n, p = M(u, h.z0 - 0.07, 0.1), q = hsh(k, fl(h.u0 * 7), 321);
        cyl(C, p[0], p[1], 0.09, p[2], p[2] + 0.1 + 0.08 * q, 6, 'leaf', { tag: 'win.boxPlant', top: q > 0.3 ? bl[fl(q * 97) % bl.length] : 'leaf' }); } } }

  // ---- a door in its casing: a panelled leaf with a lite, or French doors; a lantern beside it ---------------------------------------------
  function doorX(C, Wf, h, o) { o = o || {}; if (!shown(Wf, h)) return; const M = Wf.M, tr = o.trim || 'trimW', m = o.mat || 'barn', zt = Wf.capZ != null ? Math.min(h.z1, Wf.capZ) : h.z1, full = zt >= h.z1 - 1e-6;
    const leaf = (u0, u1, glassZ0) => { fbox(C, M, u0, u1, h.z0 + 0.02, zt, -0.1, -0.05, m, { tag: 'door.leaf' });
      if (glassZ0 != null && zt > glassZ0 + 0.2) { const em = 'win:' + (C.win++), a = u0 + 0.12, b = u1 - 0.12, z1 = Math.min(zt, h.z1 - 0.14);
        F(C, [M(a, glassZ0, -0.045), M(b, glassZ0, -0.045), M(b, z1, -0.045), M(a, z1, -0.045)], 'glass', { tag: 'door.glass', em });
        F(C, [M(a + 0.04, z1 - 0.34, -0.04), M(a + 0.24, z1 - 0.34, -0.04), M(a + 0.08, z1 - 0.08, -0.04)], 'glassHi', { tag: 'door.glass', em });
        return [a, b, glassZ0, z1]; } return null; };
    if (o.french) { const um = (h.u0 + h.u1) / 2; for (const [u0, u1] of [[h.u0, um - 0.01], [um + 0.01, h.u1]]) { const g = leaf(u0, u1, h.z0 + 0.14); if (!g) continue; const [a, b, z0, z1] = g;
        fbox(C, M, (a + b) / 2 - 0.015, (a + b) / 2 + 0.015, z0, z1, -0.045, -0.035, m, { tag: 'door.muntin' }); for (let k = 1; k < 4; k++) { const z = z0 + (z1 - z0) * k / 4; fbox(C, M, a, b, z - 0.015, z + 0.015, -0.045, -0.035, m, { tag: 'door.muntin' }); } }
      for (const u of [um - 0.07, um + 0.07]) fbox(C, M, u - 0.02, u + 0.02, h.z0 + 0.98, h.z0 + 1.06, -0.05, 0, 'brass', { tag: 'door.handle' }); }
    else { const g = leaf(h.u0, h.u1, o.glass ? h.z0 + 1.18 : null); if (g) { const [a, b, z0, z1] = g; fbox(C, M, (a + b) / 2 - 0.015, (a + b) / 2 + 0.015, z0, z1, -0.045, -0.035, m, { tag: 'door.muntin' }); fbox(C, M, a, b, (z0 + z1) / 2 - 0.015, (z0 + z1) / 2 + 0.015, -0.045, -0.035, m, { tag: 'door.muntin' }); }
      if (zt > h.z0 + 1.0) for (const [u0, u1] of [[h.u0 + 0.12, (h.u0 + h.u1) / 2 - 0.04], [(h.u0 + h.u1) / 2 + 0.04, h.u1 - 0.12]]) fbox(C, M, u0, u1, h.z0 + 0.2, h.z0 + 1.0, -0.05, -0.04, m, { tag: 'door.panel', b: -1 });
      if (zt > h.z0 + 1.1) fbox(C, M, h.u1 - 0.14, h.u1 - 0.08, h.z0 + 0.98, h.z0 + 1.06, -0.05, 0, 'brass', { tag: 'door.handle' }); }
    fbox(C, M, h.u0 - 0.09, h.u0, h.z0, zt, -0.05, 0.04, tr, { tag: 'door.trim' }); fbox(C, M, h.u1, h.u1 + 0.09, h.z0, zt, -0.05, 0.04, tr, { tag: 'door.trim' });
    if (full) fbox(C, M, h.u0 - 0.12, h.u1 + 0.12, h.z1, h.z1 + 0.13, -0.05, 0.06, tr, { tag: 'door.trim' });
    fbox(C, M, h.u0 - 0.05, h.u1 + 0.05, h.z0 - 0.04, h.z0 + 0.02, -0.1, 0.12, 'conc', { tag: 'door.sill' });
    if (o.lantern != null && full) { const u = o.lantern, z = h.z0 + 1.72; fbox(C, M, u - 0.03, u + 0.03, z + 0.24, z + 0.3, 0, 0.14, 'iron', { tag: 'lantern.arm' });
      fbox(C, M, u - 0.075, u + 0.075, z, z + 0.24, 0.05, 0.2, 'iron', { tag: 'lantern', em: 'glow:cream' }); fbox(C, M, u - 0.095, u + 0.095, z + 0.24, z + 0.29, 0.03, 0.22, 'iron', { tag: 'lantern.cap' });
      const p = M(u, z + 0.1, 0.3); lamp(C, p[0], p[1], p[2], '#ffc774', 0.5, 4.2); } }

  // ---- a roof plane a -> b along its eave, c and d up the slope: its courses run with the eave --------------------------------------------
  function roofQ(C, a, b, c, d, mat, o) { o = o || {}; const L = Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) || 1, ua = [(b[0] - a[0]) / L, (b[1] - a[1]) / L, (b[2] - a[2]) / L];
    const uv = [a, b, c, d].map(p => { const q = [p[0] - a[0], p[1] - a[1], p[2] - a[2]], u = q[0] * ua[0] + q[1] * ua[1] + q[2] * ua[2]; return [u, Math.hypot(q[0] - u * ua[0], q[1] - u * ua[1], q[2] - u * ua[2])]; });
    return F(C, [a, b, c, d], mat, { tag: o.tag || 'roof', tex: o.tex || null, uv: o.tex ? uv : null }); }

  // ---- a baluster rail along a -> b at z: posts, a top and a bottom rail, balusters; open over o.gaps [[s0, s1]] --------------------------
  function rail(C, a, b, z, o) { o = o || {}; const L = Math.hypot(b[0] - a[0], b[1] - a[1]); if (L < 0.05) return; const m = o.mat || 'trimW', h = o.h || 0.95, d = [(b[0] - a[0]) / L, (b[1] - a[1]) / L], P = (s) => [a[0] + d[0] * s, a[1] + d[1] * s];
    let runs = [[0, L]]; for (const [g0, g1] of o.gaps || []) runs = runs.flatMap(([s0, s1]) => (g1 <= s0 || g0 >= s1) ? [[s0, s1]] : [[s0, g0], [g1, s1]].filter(q => q[1] - q[0] > 0.05));
    for (const [s0, s1] of runs) { const n = Math.max(1, Math.ceil((s1 - s0) / 1.8)), A = P(s0), Bq = P(s1);
      for (let k = 0; k <= n; k++) { const p = P(s0 + (s1 - s0) * k / n); box(C, p[0] - 0.05, p[0] + 0.05, p[1] - 0.05, p[1] + 0.05, z, z + h + 0.06, m, { tag: 'rail.post' }); }
      stick(C, [A[0], A[1], z + h], [Bq[0], Bq[1], z + h], 0.08, o.cap || m, { tag: 'rail.top' }); stick(C, [A[0], A[1], z + 0.12], [Bq[0], Bq[1], z + 0.12], 0.05, m, { tag: 'rail.bottom' });
      const nb = Math.max(1, Math.round((s1 - s0) / 0.19)); for (let k = 1; k < nb; k++) { const p = P(s0 + (s1 - s0) * k / nb); box(C, p[0] - 0.017, p[0] + 0.017, p[1] - 0.017, p[1] + 0.017, z + 0.12, z + h - 0.03, m, { tag: 'rail.baluster', noTop: true }); } } }

  // ---- a piece's own frame: x to its right, y the way it faces (f: S N E W) -----------------------------------------------------------
  const AX = { S: [[-1, 0], [0, -1]], N: [[1, 0], [0, 1]], E: [[0, -1], [1, 0]], W: [[0, 1], [-1, 0]] };
  const at = (e, n, f) => { const A = AX[f] || AX.S; return { e, n, x: A[0], y: A[1], f: f || 'S' }; };
  const lpt = (L, x, y) => [L.e + L.x[0] * x + L.y[0] * y, L.n + L.x[1] * x + L.y[1] * y];
  function lbox(C, L, x0, x1, y0, y1, z0, z1, mat, o) { const p = lpt(L, x0, y0), q = lpt(L, x1, y1); box(C, Math.min(p[0], q[0]), Math.max(p[0], q[0]), Math.min(p[1], q[1]), Math.max(p[1], q[1]), z0, z1, mat, o); }

  // ---- garden furniture ---------------------------------------------------------------------------------------------------------------
  function adk(C, e, n, z, f, m) { const L = at(e, n, f), o = { tag: 'seat.adirondack' };
    lbox(C, L, -0.3, 0.3, -0.22, 0.36, z + 0.26, z + 0.33, m, o); lbox(C, L, -0.3, 0.3, -0.36, -0.26, z + 0.22, z + 1.0, m, { tag: o.tag, tex: TEX.boardsN }); lbox(C, L, -0.19, 0.19, -0.36, -0.26, z + 1.0, z + 1.08, m, o);
    for (const x of [-0.38, 0.28]) { lbox(C, L, x, x + 0.1, -0.34, 0.4, z + 0.5, z + 0.54, m, o); lbox(C, L, x + 0.02, x + 0.08, 0.26, 0.34, z, z + 0.5, m, o); lbox(C, L, x + 0.02, x + 0.08, -0.34, -0.26, z, z + 0.5, m, o); } }
  function chairD(C, e, n, z, f, m) { const L = at(e, n, f), o = { tag: 'seat.chair' }; lbox(C, L, -0.21, 0.21, -0.2, 0.22, z + 0.42, z + 0.47, m, o); lbox(C, L, -0.21, 0.21, -0.24, -0.2, z + 0.47, z + 0.9, m, o);
    for (const [x, y] of [[-0.19, -0.2], [0.19, -0.2], [-0.19, 0.2], [0.19, 0.2]]) lbox(C, L, x - 0.022, x + 0.022, y - 0.022, y + 0.022, z, z + 0.42, m, o); }
  function sofa(C, e, n, z, f, w, m) { const L = at(e, n, f), hw = w / 2, o = { tag: 'seat.sofa' }; lbox(C, L, -hw, hw, -0.4, 0.4, z + 0.08, z + 0.34, 'wood', o); lbox(C, L, -hw, hw, -0.46, -0.32, z + 0.34, z + 0.82, 'wood', o);
    for (const x of [-hw, hw - 0.14]) lbox(C, L, x, x + 0.14, -0.46, 0.4, z + 0.34, z + 0.62, 'wood', o);
    const n2 = Math.max(1, Math.round((w - 0.28) / 0.75)), cw = (w - 0.28) / n2; for (let k = 0; k < n2; k++) { const x0 = -hw + 0.14 + k * cw; lbox(C, L, x0 + 0.02, x0 + cw - 0.02, -0.3, 0.38, z + 0.34, z + 0.46, m, { tag: 'seat.cushion', b: 1 }); lbox(C, L, x0 + 0.02, x0 + cw - 0.02, -0.32, -0.2, z + 0.46, z + 0.8, m, { tag: 'seat.cushion' }); } }
  function table(C, e0, e1, n0, n1, z, h, m, o) { o = o || {}; box(C, e0, e1, n0, n1, z + h - 0.06, z + h, m, { tag: 'table.top', topTex: o.topTex || null, topB: 1 });
    for (const e of [e0 + 0.1, e1 - 0.1]) for (const n of [n0 + 0.1, n1 - 0.1]) box(C, e - 0.04, e + 0.04, n - 0.04, n + 0.04, z, z + h - 0.06, m, { tag: 'table.leg' }); }
  function rtable(C, e, n, z, r, h, m) { cyl(C, e, n, r, z + h - 0.05, z + h, 10, m, { tag: 'table.top', topB: 1 }); cyl(C, e, n, 0.04, z + 0.03, z + h - 0.05, 6, m, { tag: 'table.leg', noTop: true }); cyl(C, e, n, r * 0.55, z, z + 0.03, 8, m, { tag: 'table.foot' }); }
  function umbrella(C, e, n, z, r, h, m, m2) { cyl(C, e, n, 0.03, z, z + h, 6, 'wood', { tag: 'umbrella.pole' }); const k = 8, zr = z + h - 0.5, zs = zr - 0.16, Q = [];
    for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q.push([e + Math.cos(a) * r, n + Math.sin(a) * r]); }
    for (let i = 0; i < k; i++) { const a = Q[i], b = Q[(i + 1) % k], mm = i % 2 ? (m2 || m) : m; F(C, [[a[0], a[1], zr], [b[0], b[1], zr], [e, n, z + h - 0.04]], mm, { tag: 'umbrella.canopy' });
      F(C, [[a[0], a[1], zs], [b[0], b[1], zs], [b[0], b[1], zr], [a[0], a[1], zr]], mm, { tag: 'umbrella.valance', b: -1 }); F(C, [[b[0], b[1], zr], [a[0], a[1], zr], [e, n, z + h - 0.04]], mm, { tag: 'umbrella.under', b: -2 }); } }
  function plant(C, e, n, z, s, bloom) { s = s || 1; cyl(C, e, n, 0.2 * s, z, z + 0.32 * s, 8, 'terra', { tag: 'plant.pot', top: 'soil' }); cyl(C, e, n, 0.3 * s, z + 0.3 * s, z + 0.62 * s, 8, 'leaf', { tag: 'plant.leaf', top: 'leaf' }); cyl(C, e, n, 0.2 * s, z + 0.62 * s, z + 0.82 * s, 7, 'leaf', { tag: 'plant.leaf', top: bloom || 'leaf', topB: bloom ? 1 : 0 }); }
  /* a corner board at [e, n], out to the sides se, sn (each -1 or 1) */
  function corner(C, e, n, z0, z1, se, sn, m) { box(C, e - 0.075 + 0.04 * se, e + 0.075 + 0.04 * se, n - 0.075 + 0.04 * sn, n + 0.075 + 0.04 * sn, z0, z1, m || 'trimW', { tag: 'wall.corner' }); }
  /* a cylinder lying east and west, its axis at n and z (the height of its centre) */
  function hcyl(C, e0, e1, n, z, r, k, mat, o) { o = o || {}; const Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q.push([n + Math.cos(a) * r, z + Math.sin(a) * r]); }
    for (let i = 0; i < k; i++) { const a = Q[i], b = Q[(i + 1) % k]; F(C, [[e1, a[0], a[1]], [e1, b[0], b[1]], [e0, b[0], b[1]], [e0, a[0], a[1]]], mat, { tag: o.tag, b: o.b || 0 }); }
    F(C, Q.map(p => [e1, p[0], p[1]]), o.cap || mat, { tag: o.tag }); F(C, Q.map(p => [e0, p[0], p[1]]).reverse(), o.cap || mat, { tag: o.tag }); }
  /* a lobster buoy stood on end: bands of its colours, its stick */
  function buoy(C, e, n, z, cols) { cols = cols || ['trimW', 'red']; const hb = 0.36 / cols.length; cols.forEach((c, i) => cyl(C, e, n, i === cols.length - 1 ? 0.075 : 0.1, z + i * hb, z + (i + 1) * hb, 8, c, { tag: 'buoy', top: c })); cyl(C, e, n, 0.018, z + 0.36, z + 0.62, 5, 'wood', { tag: 'buoy.stick' }); }

  root.NmcShoreLane = { revision: 'stand-in 0.1 (the shore kit, 12-04): the library only, written from its callers', standIn: true, kinds: [],
    lib: { wallX, sash, doorX, roofQ, rail, at, lbox, lpt, adk, chairD, sofa, table, rtable, umbrella, plant, corner, hcyl, buoy, pieces, clipAx } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
