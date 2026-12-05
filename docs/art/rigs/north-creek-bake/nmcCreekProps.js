/* NINE MILE CREEK, THE NORTH CREEK BAKE: the yards' and docks' props of the seven waterfront lots (globalThis.NmcCreekProps).
   The north creek record names north-creek/nmcCreekProps.js, NmcCreekHouses.gangway and three Shore Lane props; none of those is in the
   repository, so the sixteen kinds are drawn here, on NmcStores' builder with the Shore Lane builders: load plaza-stores/nmcStores.js and
   north-creek-bake/shoreLaneLib.js (or the delivered Shore Lane kit) first. Plan metres (e east, n north, z up), each piece's origin on the
   ground at its own centre unless said, drawn through the fixed camera (orthographic, 40 deg, looking north, 32 px = 1 m) on
   CoastalPass.light and relit from any WeatherSky.at() sky. No dither, no keyline: an edge is the next face one tone down.
   Kinds and their options (o):
     boatCradle   { len, m }            a wooden launch on a timber cradle, a sawhorse and a bucket beside her (long axis east-west)
     canoe        { m }                 a canoe on the grass (long axis east-west)
     dockBench    { m }                 a slatted bench with a back, facing south
     gardenBed    { w, d, mix }         a mulched bed in a stone edging; mix perennial | hydrangea | boxwood | rose
     hedge        { len, d, h }         a clipped hedge along e
     hoop         {}                    a driveway basketball hoop on a weighted base, its board to the south
     lampPost     {}                    a lantern on an iron post; it lights at dusk
     lawnRing     { mats [..] }         a fire bowl on the lawn with an Adirondack chair on each side of it
     mailbox      { style }             black | cedar | white | stone
     paddleboards {}                    three boards on edge in a timber stand
     splitRail    { len }               a two-rail split fence along e
     swingSet     {}                    a timber A-frame with two swings
     gangway      { len, w, drop }      a railed plank ramp from the bank (the origin, its top) south and down to a float
     beachStairs  { rise, run, w }      timber steps set into the bank from the origin (the top) south and down
     birdbath     {}                    a stone bowl on a pedestal
     kayakRack    {}                    a timber rack with three kayaks
   NmcCreekProps.gameplay(kind, o) -> { foot, walk, collider, sortN, lights, anchors } in plan metres about the origin, at dir 4. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = root.NmcShoreLane; if (!NS || !SL || !SL.lib) throw new Error('nmcCreekProps.js: load nmcStores.js and the Shore Lane builders (shoreLaneLib.js) first');
  const { md, hsh, TEX, F, box, flat, stick, cyl, lamp } = NS.lib, { at, lbox, adk } = SL.lib, B = NS.B, K = NS.KINDS, fl = Math.floor;
  const num = (v, d) => (v == null || !isFinite(+v)) ? d : +v, r2 = (v) => +(+v).toFixed(3);

  // ---- ramps, dark to light; a ramp another kit already holds is kept as it is ---------------------------------------------------------------
  const addRamp = (k, r) => { if (!NS.RAMP[k]) NS.RAMP[k] = r; }, addTex = (k, f) => { if (!TEX[k]) TEX[k] = f; };
  addRamp('cedarN', ['#5c3d22', '#724d2c', '#8a5f37', '#a07244', '#b48654', '#c69b68']); addRamp('mulch', ['#26170e', '#332013', '#41291a', '#4f3321', '#5e3d29', '#6d4832']);
  addRamp('hydB', ['#2b3868', '#364787', '#4357a3', '#566aba', '#6e82cd', '#8d9edb']); addRamp('boxw', ['#122516', '#182f1c', '#1f3b24', '#27482d', '#305636', '#3a6541']);
  addRamp('bathW', ['#24505c', '#2f6574', '#3b7b8b', '#4a91a1', '#5ea6b5', '#78bbc8']); addRamp('ballO', ['#6b2c0c', '#873810', '#a34616', '#bd571f', '#d36b2e', '#e38446']);
  addRamp('railG', ['#4a4a44', '#5c5c55', '#6f6f67', '#83837a', '#97978d', '#aaaaa0']); addRamp('ember', ['#5a1a08', '#7d260a', '#a3360c', '#c84c10', '#e56a1c', '#f58d34']);
  addRamp('rose', ['#5e1420', '#7c1b2a', '#9b2436', '#b83245', '#d04a5b', '#e26b79']);
  addTex('leafy', (u, v) => { const h = hsh(fl(u / 0.13), fl(v / 0.13), 301); return h < 0.2 ? -1 : h > 0.84 ? 1 : 0; });
  addTex('mulchT', (u, v) => { const h = hsh(fl(u / 0.1), fl(v / 0.1), 302); return h < 0.22 ? -1 : h > 0.88 ? 1 : 0; });
  addTex('edging', (u) => md(u, 0.34) < 0.03 ? -1 : (hsh(fl(u / 0.34), 3, 303) > 0.7 ? 1 : 0));
  addTex('board', (u, v) => { const q = Math.abs(u) < 0.3 && v > 0.05 && v < 0.5, e = Math.abs(u) > 0.26 || v < 0.09 || v > 0.46; return q && e ? -2 : 0; });

  // ---- the dimensions, one table: the models and the gameplay block both read it -------------------------------------------------------------
  const D = {
    boatCradle: { len: 5.6, beamOf: 0.34, depth: 0.72, keelZ: 0.55 }, canoe: { len: 4.8, beam: 0.9, depth: 0.4 }, dockBench: { w: 1.5, d: 0.5, seatZ: 0.44, backZ: 0.9 },
    gardenBed: { w: 3.0, d: 1.3, edge: 0.14, edgeH: 0.14 }, hedge: { len: 4.4, d: 0.75, h: 0.9 }, hoop: { poleN: 0.55, baseW: 0.9, baseD: 1.1, rimZ: 3.05, boardW: 1.5, boardH: 1.0 },
    lampPost: { h: 2.5, r: 0.05, reach: 5.5, intensity: 0.85 }, lawnRing: { ring: 1.45, bowlR: 0.42, bowlZ: 0.42 }, mailbox: { postH: 1.05, boxL: 0.5, boxW: 0.2, boxH: 0.24 },
    paddleboards: { w: 1.5, d: 1.2, boardL: 3.2, boardH: 0.78, n: 3 }, splitRail: { len: 4.8, postH: 1.05, bay: 2.4 }, swingSet: { w: 3.2, d: 2.2, h: 2.3 },
    gangway: { len: 2, w: 1.2, drop: 0.7, railH: 0.95 }, beachStairs: { rise: 0.75, run: 1.3, w: 1.1 }, birdbath: { r: 0.36, h: 0.78 }, kayakRack: { w: 1.9, d: 1.5, h: 1.5, kayakL: 3.3 },
  };

  // ---- shared builders -----------------------------------------------------------------------------------------------------------------------
  /* a polygon in (e, z), extruded n0 -> n1: both ends and every edge; the outline runs counter-clockwise seen from the south */
  function prism(C, pts, n0, n1, mat, o) { o = o || {}; F(C, pts.map(p => [p[0], n0, p[1]]), mat, o); F(C, pts.map(p => [p[0], n1, p[1]]).reverse(), mat, o);
    for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length]; F(C, [[a[0], n1, a[1]], [b[0], n1, b[1]], [b[0], n0, b[1]], [a[0], n0, a[1]]], o.edge || mat, { tag: o.tag, b: o.b || 0 }); } }
  /* a hull along e about (e, n), its keel at z: stations [t -1..1 -> { hw half beam, k keel lift, s sheer }]; outside in mat, a boot stripe on
     request, inside in inMat; open (a boat) or decked (a kayak, its deck peaked to pk) */
  function hull(C, e, n, z, len, st, mat, o) { o = o || {}; const N = st.length, tag = o.tag || 'boat.hull', X = (i) => e + st[i].t * len / 2;
    const ring = (i) => { const q = st[i], zk = z + q.k, zs = z + q.s, zc = zk + (zs - zk) * 0.42; return [[X(i), n - q.hw, zs], [X(i), n - q.hw * 0.86, zc], [X(i), n, zk], [X(i), n + q.hw * 0.86, zc], [X(i), n + q.hw, zs]]; };
    for (let i = 0; i + 1 < N; i++) { const A = ring(i), Bq = ring(i + 1);
      for (let k = 0; k < 4; k++) { const m = (o.boot && (k === 1 || k === 2)) ? o.boot : mat; F(C, [A[k], A[k + 1], Bq[k + 1], Bq[k]], m, { tag });
        if (!o.deck) F(C, [Bq[k], Bq[k + 1], A[k + 1], A[k]].map(p => [p[0], n + (p[1] - n) * 0.9, p[2] + (k === 1 || k === 2 ? 0.04 : 0)]), o.inMat || 'wood', { tag: 'boat.inside', b: -1 }); }
      if (o.deck) { const pa = [X(i), n, z + st[i].s + o.pk * (st[i].hw / o.hwMax)], pb = [X(i + 1), n, z + st[i + 1].s + o.pk * (st[i + 1].hw / o.hwMax)];
        F(C, [A[0], Bq[0], pb, pa], o.deck, { tag: 'boat.deck' }); F(C, [pa, pb, Bq[4], A[4]], o.deck, { tag: 'boat.deck', b: 1 }); } }
    for (const [i, flip] of [[0, false], [N - 1, true]]) if (st[i].hw > 0.02) { const R = ring(i); F(C, flip ? R.slice().reverse() : R, o.transom || mat, { tag: 'boat.transom' }); } }
  const boatLines = (len, beam, depth, o) => { o = o || {}; const out = [], n = o.n || 9, p = o.p || 2.2; for (let i = 0; i < n; i++) { const t = -1 + 2 * i / (n - 1), a = Math.abs(t), stern = t < 0 && o.transom;
      out.push({ t, hw: beam / 2 * (stern ? 1 - 0.28 * Math.pow(a, 2.4) : Math.max(0, 1 - Math.pow(a, p))), k: (o.rocker || 0) * a * a + (stern ? 0 : (o.stem || 0) * Math.pow(a, 5)), s: depth + (o.sheer || 0) * Math.pow(a, 2.2) }); } return out; };
  /* a clump: a stepped mound of leaf, blooms scattered on it by a hash */
  function bush(C, e, n, z, r, h, mat, bloom, seed, dens) { cyl(C, e, n, r, z, z + h * 0.62, 8, mat, { tag: 'plant.leaf', topB: 0 }); cyl(C, e, n, r * 0.68, z + h * 0.62, z + h, 8, mat, { tag: 'plant.leaf', topB: 1, b: 0 });
    if (!bloom) return; const bl = Array.isArray(bloom) ? bloom : [bloom], q = 0.055;
    for (let k = 0; k < 9; k++) { if (hsh(k, seed | 0, 311) > (dens || 0.6)) continue; const a = hsh(k, seed | 0, 312) * 6.283, rr = r * (0.2 + 0.72 * hsh(k, seed | 0, 313)), pe = e + Math.cos(a) * rr, pn = n + Math.sin(a) * rr, zz = z + (rr > r * 0.66 ? h * 0.62 : h);
      box(C, pe - q, pe + q, pn - q, pn + q, zz, zz + 0.07, bl[k % bl.length], { tag: 'plant.bloom', b: 1 }); } }
  const post = (C, e, n, z0, z1, t, mat, tag) => box(C, e - t / 2, e + t / 2, n - t / 2, n + t / 2, z0, z1, mat, { tag });
  const sawhorse = (C, e, n, z, w, h, mat) => { box(C, e - 0.05, e + 0.05, n - w / 2, n + w / 2, z + h - 0.09, z + h, mat, { tag: 'cradle.horse' });
    for (const sn of [-1, 1]) for (const se of [-1, 1]) stick(C, [e + se * 0.24, n + sn * (w / 2 - 0.08), z], [e, n + sn * (w / 2 - 0.08), z + h - 0.06], 0.07, mat, { tag: 'cradle.horse' }); };

  // ---- the launch on her cradle --------------------------------------------------------------------------------------------------------------
  B.boatCradle = (C) => { const o = C.s.o, d = D.boatCradle, len = num(o.len, d.len), beam = len * d.beamOf, m = o.m || 'seaG', z = d.keelZ, hl = len / 2;
    for (const e of [-hl * 0.52, hl * 0.42]) { box(C, e - 0.09, e + 0.09, -beam * 0.62, beam * 0.62, 0, 0.16, 'deck', { tag: 'cradle.sill' }); box(C, e - 0.08, e + 0.08, -0.1, 0.1, 0.16, z + 0.02, 'deck', { tag: 'cradle.block' });
      for (const s of [-1, 1]) { stick(C, [e, s * beam * 0.6, 0.14], [e, s * beam * 0.36, z + 0.34], 0.1, 'deck', { tag: 'cradle.prop' }); box(C, e - 0.1, e + 0.1, s * beam * 0.36 - 0.07, s * beam * 0.36 + 0.07, z + 0.3, z + 0.37, 'deck', { tag: 'cradle.pad' }); } }
    box(C, -hl * 0.86, hl * 0.8, -0.04, 0.04, z - 0.1, z + 0.03, 'deck', { tag: 'boat.keel' });
    const st = boatLines(len, beam, d.depth, { transom: true, rocker: 0.05, stem: 0.2, sheer: 0.16, n: 11, p: 2.0 }); hull(C, 0, 0, z, len, st, m, { boot: 'barn', inMat: 'cedarN', transom: 'cedarN' });
    for (let i = 0; i + 1 < st.length; i++) for (const s of [-1, 1]) stick(C, [st[i].t * hl, s * st[i].hw, z + st[i].s + 0.02], [st[i + 1].t * hl, s * st[i + 1].hw, z + st[i + 1].s + 0.02], 0.06, 'trimW', { tag: 'boat.gunwale' });
    for (const t of [-0.55, -0.05, 0.42]) { const hw = beam / 2 * (1 - Math.pow(Math.abs(t), 2.0)) * (t < 0 ? 1.05 : 1) * 0.9; box(C, t * hl - 0.12, t * hl + 0.12, -hw, hw, z + d.depth * 0.6, z + d.depth * 0.66, 'cedarN', { tag: 'boat.thwart', topB: 1 }); }
    flat(C, -hl * 0.8, hl * 0.6, -beam * 0.22, beam * 0.22, z + 0.14, 'cedarN', { tag: 'boat.sole', tex: TEX.boardsE, b: -1 });
    sawhorse(C, hl * 0.2, -beam * 0.62 - 0.75, 0, 0.9, 0.72, 'lumber'); cyl(C, hl * 0.52, -beam * 0.62 - 0.5, 0.15, 0, 0.3, 8, 'steel', { tag: 'cradle.bucket', top: 'dark' }); };

  // ---- a canoe on the grass ------------------------------------------------------------------------------------------------------------------
  B.canoe = (C) => { const o = C.s.o, d = D.canoe, m = o.m || 'red', hl = d.len / 2, st = boatLines(d.len, d.beam, d.depth, { rocker: 0.05, stem: 0.3, sheer: 0.2, n: 13, p: 1.9 });
    hull(C, 0, 0, 0.02, d.len, st, m, { inMat: 'cedarN' });
    for (let i = 0; i + 1 < st.length; i++) for (const s of [-1, 1]) stick(C, [st[i].t * hl, s * st[i].hw, st[i].s + 0.04], [st[i + 1].t * hl, s * st[i + 1].hw, st[i + 1].s + 0.04], 0.045, 'cedarN', { tag: 'boat.gunwale', b: 1 });
    for (const t of [-0.62, 0, 0.58]) { const hw = d.beam / 2 * (1 - Math.pow(Math.abs(t), 1.9)) * 0.92, wd = t ? 0.14 : 0.04; box(C, t * hl - wd, t * hl + wd, -hw, hw, d.depth * 0.7, d.depth * 0.76, t ? 'cord' : 'cedarN', { tag: t ? 'boat.seat' : 'boat.yoke', topB: 1 }); }
    stick(C, [-0.9, -0.12, d.depth * 0.8], [0.75, 0.2, d.depth * 0.8], 0.04, 'lumber', { tag: 'boat.paddle' }); box(C, 0.75, 1.15, 0.12, 0.3, d.depth * 0.78, d.depth * 0.82, 'lumber', { tag: 'boat.paddle' }); };

  // ---- a bench at the dock -------------------------------------------------------------------------------------------------------------------
  B.dockBench = (C) => { const o = C.s.o, d = D.dockBench, m = o.m || 'trimW', L = at(0, 0, 'S'), hw = d.w / 2, q = { tag: 'seat.bench' };
    lbox(C, L, -hw, hw, -d.d / 2 + 0.06, d.d / 2, d.seatZ - 0.05, d.seatZ, m, { tag: 'seat.bench', topTex: TEX.boardsE, topB: 1 }); lbox(C, L, -hw, hw, -d.d / 2, -d.d / 2 + 0.06, d.seatZ + 0.12, d.backZ, m, { tag: 'seat.back', tex: TEX.boardsE });
    for (const x of [-hw + 0.04, hw - 0.12]) { lbox(C, L, x, x + 0.08, -d.d / 2, -d.d / 2 + 0.08, 0, d.backZ, m, q); lbox(C, L, x, x + 0.08, d.d / 2 - 0.08, d.d / 2, 0, d.seatZ + 0.2, m, q); lbox(C, L, x, x + 0.08, -d.d / 2, d.d / 2, d.seatZ + 0.2, d.seatZ + 0.25, m, { tag: 'seat.arm', topB: 1 }); } };

  // ---- a planted bed -------------------------------------------------------------------------------------------------------------------------
  const MIX = { perennial: { mat: 'leaf', bloom: ['bloomP', 'bloomY', 'hydB', 'bloomW'], r: 0.3, h: 0.42, dens: 0.75 }, hydrangea: { mat: 'leaf', bloom: ['hydB', 'bloomP', 'bloomW'], r: 0.48, h: 0.8, dens: 0.9 },
    boxwood: { mat: 'boxw', bloom: null, r: 0.36, h: 0.62, dens: 0 }, rose: { mat: 'leaf', bloom: ['rose', 'bloomP'], r: 0.36, h: 0.66, dens: 0.7 } };
  B.gardenBed = (C) => { const o = C.s.o, d = D.gardenBed, w = num(o.w, d.w), dp = num(o.d, d.d), mx = MIX[o.mix] || MIX.perennial, hw = w / 2, hd = dp / 2, t = d.edge, eh = d.edgeH, sd = Math.round(w * 37 + dp * 11);
    flat(C, -hw + t, hw - t, -hd + t, hd - t, eh * 0.7, 'mulch', { tag: 'bed.mulch', tex: TEX.mulchT });
    box(C, -hw, hw, -hd, -hd + t, 0, eh, 'stone', { tag: 'bed.edge', tex: TEX.edging, topB: 1 }); box(C, -hw, hw, hd - t, hd, 0, eh, 'stone', { tag: 'bed.edge', tex: TEX.edging, topB: 1 });
    box(C, -hw, -hw + t, -hd + t, hd - t, 0, eh, 'stone', { tag: 'bed.edge', topB: 1 }); box(C, hw - t, hw, -hd + t, hd - t, 0, eh, 'stone', { tag: 'bed.edge', topB: 1 });
    const step = mx.r * 2.05, nx = Math.max(1, fl((w - 2 * t - 0.1) / step)), ny = Math.max(1, fl((dp - 2 * t - 0.1) / step));
    for (let j = ny - 1; j >= 0; j--) for (let i = 0; i < nx; i++) { const k = j * 31 + i, jit = (s) => (hsh(k, sd, s) - 0.5) * mx.r * (o.mix === 'boxwood' ? 0 : 0.5), sc = o.mix === 'boxwood' ? 1 : 0.78 + 0.4 * hsh(k, sd, 321);
      const pe = -hw + t + 0.05 + (w - 2 * t - 0.1) * (i + 0.5) / nx + jit(322), pn = -hd + t + 0.05 + (dp - 2 * t - 0.1) * (j + 0.5) / ny + jit(323); bush(C, pe, pn, eh * 0.7, mx.r * sc, mx.h * sc, mx.mat, mx.bloom, k + sd, mx.dens); } };

  // ---- a clipped hedge -----------------------------------------------------------------------------------------------------------------------
  B.hedge = (C) => { const o = C.s.o, d = D.hedge, len = num(o.len, d.len), dp = num(o.d, d.d), h = num(o.h, d.h), hl = len / 2, hd = dp / 2, q = { tex: TEX.leafy };
    box(C, -hl, hl, -hd, hd, 0, h * 0.82, 'boxw', { tag: 'hedge.body', tex: TEX.leafy, s: q, nf: q, ef: q, wf: q, noTop: true }); box(C, -hl + 0.06, hl - 0.06, -hd + 0.06, hd - 0.06, h * 0.82, h, 'boxw', { tag: 'hedge.top', tex: TEX.leafy, topTex: TEX.leafy, topB: 1 });
    flat(C, -hl, hl, -hd, hd, h * 0.82, 'boxw', { tag: 'hedge.shoulder', tex: TEX.leafy }); };

  // ---- a driveway hoop: the board to the south, the pole behind it on a weighted base --------------------------------------------------------
  B.hoop = (C) => { const d = D.hoop, pn = d.poleN, bz = d.rimZ - 0.15, bn = 0.0;
    box(C, -d.baseW / 2, d.baseW / 2, pn - 0.25, pn - 0.25 + d.baseD, 0, 0.22, 'frame', { tag: 'hoop.base', topB: 1 }); stick(C, [0, pn, 0.2], [0, pn, d.rimZ + 0.1], 0.11, 'iron', { tag: 'hoop.pole' }); stick(C, [0, pn, d.rimZ + 0.05], [0, bn + 0.06, d.rimZ + 0.3], 0.09, 'iron', { tag: 'hoop.arm' });
    stick(C, [0, pn, d.rimZ - 0.5], [0, bn + 0.06, d.rimZ + 0.05], 0.06, 'iron', { tag: 'hoop.arm' });
    box(C, -d.boardW / 2, d.boardW / 2, bn, bn + 0.05, bz, bz + d.boardH, 'trimW', { tag: 'hoop.board', s: { mat: 'trimW', tex: (u, v) => TEX.board(u, v - bz) }, noN: false });
    const rr = 0.23, rn = bn - 0.06 - rr, k = 10, R = []; for (let i = 0; i < k; i++) { const a = i / k * 6.2832; R.push([Math.cos(a) * rr, rn + Math.sin(a) * rr]); }
    for (let i = 0; i < k; i++) { const a = R[i], b = R[(i + 1) % k]; stick(C, [a[0], a[1], d.rimZ], [b[0], b[1], d.rimZ], 0.035, 'ballO', { tag: 'hoop.rim' }); stick(C, [a[0], a[1], d.rimZ - 0.02], [a[0] * 0.6, rn + (a[1] - rn) * 0.6, d.rimZ - 0.4], 0.02, 'trimW', { tag: 'hoop.net', noA: true }); }
    stick(C, [0, bn, d.rimZ], [0, rn + rr, d.rimZ], 0.05, 'ballO', { tag: 'hoop.rim' }); };

  // ---- a lantern post ------------------------------------------------------------------------------------------------------------------------
  B.lampPost = (C) => { const d = D.lampPost, h = d.h, em = 'win:' + (C.win++);
    cyl(C, 0, 0, 0.11, 0, 0.3, 8, 'iron', { tag: 'lamp.foot' }); cyl(C, 0, 0, d.r, 0.3, h - 0.42, 6, 'iron', { tag: 'lamp.post', noTop: true }); box(C, -0.22, 0.22, -0.025, 0.025, h - 0.72, h - 0.67, 'iron', { tag: 'lamp.bar' });
    box(C, -0.09, 0.09, -0.09, 0.09, h - 0.42, h - 0.36, 'iron', { tag: 'lamp.seat' }); box(C, -0.12, 0.12, -0.12, 0.12, h - 0.36, h - 0.06, 'glassHi', { tag: 'lamp.glass', em, noTop: true });
    for (const [e, n] of [[-0.12, -0.12], [0.12, -0.12], [-0.12, 0.12], [0.12, 0.12]]) post(C, e, n, h - 0.36, h - 0.06, 0.03, 'iron', 'lamp.cage');
    box(C, -0.17, 0.17, -0.17, 0.17, h - 0.06, h, 'iron', { tag: 'lamp.cap' }); box(C, -0.09, 0.09, -0.09, 0.09, h, h + 0.07, 'iron', { tag: 'lamp.cap' }); post(C, 0, 0, h + 0.07, h + 0.16, 0.04, 'iron', 'lamp.finial');
    lamp(C, 0, 0, h - 0.2, '#ffcf86', d.intensity, d.reach); };

  // ---- a fire bowl on the lawn, a chair on each side -----------------------------------------------------------------------------------------
  B.lawnRing = (C) => { const o = C.s.o, d = D.lawnRing, mats = Array.isArray(o.mats) && o.mats.length ? o.mats : ['trimW'], em = 'win:' + (C.win++);
    adk(C, 0, d.ring, 0, 'S', mats[0 % mats.length]); adk(C, d.ring, 0, 0, 'W', mats[1 % mats.length]); adk(C, -d.ring, 0, 0, 'E', mats[3 % mats.length]);
    for (const [e, n] of [[-0.24, -0.16], [0.24, -0.16], [0, 0.26]]) post(C, e, n, 0, d.bowlZ - 0.12, 0.05, 'iron', 'fire.leg');
    cyl(C, 0, 0, d.bowlR * 0.7, d.bowlZ - 0.14, d.bowlZ - 0.04, 10, 'iron', { tag: 'fire.bowl', noTop: true }); cyl(C, 0, 0, d.bowlR, d.bowlZ - 0.04, d.bowlZ, 10, 'iron', { tag: 'fire.bowl', top: 'dark' });
    stick(C, [-0.24, -0.06, d.bowlZ + 0.05], [0.22, 0.1, d.bowlZ + 0.05], 0.09, 'lumber', { tag: 'fire.log' }); stick(C, [-0.1, 0.2, d.bowlZ + 0.05], [0.14, -0.2, d.bowlZ + 0.12], 0.09, 'lumber', { tag: 'fire.log' });
    box(C, -0.07, 0.07, -0.05, 0.07, d.bowlZ, d.bowlZ + 0.06, 'ember', { tag: 'fire.ember', em, b: 1 }); lamp(C, 0, 0, d.bowlZ + 0.3, '#ff9a4a', 0.5, 3.2);
    adk(C, 0, -d.ring, 0, 'N', mats[2 % mats.length]); };

  // ---- a mailbox -----------------------------------------------------------------------------------------------------------------------------
  const MAIL = { black: { post: 'iron', box: 'iron', t: 0.07 }, cedar: { post: 'cedarN', box: 'steel', t: 0.11, brace: true }, white: { post: 'trimW', box: 'trimW', t: 0.1, brace: true }, stone: { post: 'stone', box: 'iron', pier: true } };
  B.mailbox = (C) => { const o = C.s.o, d = D.mailbox, s = MAIL[o.style] || MAIL.black, h = d.postH, hl = d.boxL / 2, hw = d.boxW / 2; let zb = h;
    if (s.pier) { box(C, -0.26, 0.26, -0.22, 0.22, 0, h + 0.36, 'stone', { tag: 'mail.pier', tex: TEX.fieldstone, ef: { tex: TEX.fieldstone }, wf: { tex: TEX.fieldstone }, nf: { tex: TEX.fieldstone }, noTop: true }); box(C, -0.31, 0.31, -0.27, 0.27, h + 0.36, h + 0.44, 'conc', { tag: 'mail.cap', topB: 1 });
      zb = h - 0.04; box(C, -0.15, 0.15, -0.26, -0.22, zb, zb + d.boxH + 0.04, s.box, { tag: 'mail.box' }); box(C, 0.17, 0.2, -0.24, -0.22, zb + 0.04, zb + 0.3, 'red', { tag: 'mail.flag' }); return; }
    post(C, 0, 0, 0, h, s.t, s.post, 'mail.post'); box(C, -hl - 0.03, hl + 0.03, -s.t / 2, s.t / 2, h - 0.07, h, s.post, { tag: 'mail.arm' });
    if (s.brace) stick(C, [0, 0, h - 0.5], [-hl * 0.8, 0, h - 0.06], s.t * 0.7, s.post, { tag: 'mail.brace' });
    box(C, -hl, hl, -hw, hw, zb, zb + d.boxH * 0.62, s.box, { tag: 'mail.box', noTop: true }); box(C, -hl, hl, -hw * 0.8, hw * 0.8, zb + d.boxH * 0.62, zb + d.boxH, s.box, { tag: 'mail.box', topB: 1 }); flat(C, -hl, hl, -hw, hw, zb + d.boxH * 0.62, s.box, { tag: 'mail.box' });
    box(C, hl - 0.12, hl - 0.08, -hw - 0.02, -hw, zb + 0.06, zb + 0.34, 'red', { tag: 'mail.flag' }); box(C, hl - 0.22, hl - 0.08, -hw - 0.02, -hw, zb + 0.26, zb + 0.34, 'red', { tag: 'mail.flag' }); };

  // ---- three paddleboards on edge in a timber stand ------------------------------------------------------------------------------------------
  B.paddleboards = (C) => { const d = D.paddleboards, hd = d.d / 2, cols = ['seaG', 'trimW', 'butter'], stripe = ['trimW', 'hydB', 'seaG'];
    for (const e of [-d.w / 2, d.w / 2]) { box(C, e - 0.05, e + 0.05, -hd, hd, 0, 0.1, 'deck', { tag: 'rack.sill' }); for (let k = 0; k <= d.n; k++) post(C, e, -hd + 0.05 + (d.d - 0.1) * k / d.n, 0.1, 0.4, 0.07, 'deck', 'rack.post'); }
    box(C, -d.w / 2, d.w / 2, hd - 0.1, hd - 0.02, 0.02, 0.1, 'deck', { tag: 'rack.tie' });
    for (let k = d.n - 1; k >= 0; k--) { const hl = d.boardL / 2 * (1 - 0.06 * ((k + 1) % 3)), n = -hd + 0.05 + (d.d - 0.1) * (k + 0.5) / d.n, z0 = 0.12, z1 = z0 + d.boardH, zm = (z0 + z1) / 2, t = 0.055, pts = [[-hl, zm], [-hl * 0.9, z0 + 0.14], [-hl * 0.6, z0], [hl * 0.5, z0], [hl * 0.86, z0 + 0.16], [hl, zm + 0.04], [hl * 0.86, z1 - 0.12], [hl * 0.5, z1], [-hl * 0.6, z1], [-hl * 0.9, z1 - 0.14]];
      prism(C, pts, n - t, n + t, cols[k % 3], { tag: 'sup.board' }); F(C, [[hl * 0.3, n - t - 0.004, z0 + 0.04], [hl * 0.42, n - t - 0.004, z0 + 0.04], [hl * 0.42, n - t - 0.004, z1 - 0.04], [hl * 0.3, n - t - 0.004, z1 - 0.04]], stripe[k % 3], { tag: 'sup.stripe' }); F(C, [[-hl * 0.5, n - t - 0.004, zm - 0.16], [-hl * 0.05, n - t - 0.004, zm - 0.16], [-hl * 0.05, n - t - 0.004, zm + 0.16], [-hl * 0.5, n - t - 0.004, zm + 0.16]], 'frame', { tag: 'sup.pad' });
      F(C, [[-hl * 0.86, n - t - 0.004, z0 + 0.02], [-hl * 0.7, n - t - 0.004, z0 + 0.02], [-hl * 0.72, n - t - 0.004, z0 - 0.02 + 0.2]], 'frame', { tag: 'sup.fin' }); } };

  // ---- a split-rail fence --------------------------------------------------------------------------------------------------------------------
  B.splitRail = (C) => { const o = C.s.o, d = D.splitRail, len = num(o.len, d.len), hl = len / 2, nb = Math.max(1, Math.round(len / d.bay)), bw = len / nb;
    for (let k = 0; k <= nb; k++) { const e = -hl + k * bw; post(C, e, 0, 0, d.postH + (k % 2) * 0.04, 0.14, 'railG', 'fence.post'); }
    for (let k = 0; k < nb; k++) { const a = -hl + k * bw, b = a + bw; for (const [z, j] of [[0.42, 0], [0.84, 1]]) { const dz = (hsh(k, j, 331) - 0.5) * 0.08; stick(C, [a - 0.08, (j ? 0.03 : -0.03), z + dz], [b + 0.08, (j ? -0.03 : 0.03), z - dz], 0.1, 'railG', { tag: 'fence.rail' }); } } };

  // ---- a swing set ---------------------------------------------------------------------------------------------------------------------------
  B.swingSet = (C) => { const d = D.swingSet, hw = d.w / 2, hd = d.d / 2, h = d.h, m = 'cedarN';
    for (const e of [-hw, hw]) stick(C, [e, hd, 0], [e * 0.94, 0, h], 0.11, m, { tag: 'swing.leg' });
    stick(C, [-hw * 0.94, 0, h], [hw * 0.94, 0, h], 0.13, m, { tag: 'swing.beam' });
    for (const [e, sw] of [[-hw * 0.42, 0.0], [hw * 0.42, -0.22]]) { const zs = 0.5 + Math.abs(sw) * 0.2; for (const s of [-0.22, 0.22]) stick(C, [e + s, 0, h - 0.06], [e + s, sw, zs], 0.022, 'steel', { tag: 'swing.chain', noA: true }); box(C, e - 0.26, e + 0.26, sw - 0.09, sw + 0.09, zs - 0.03, zs + 0.01, e < 0 ? 'red' : 'blue', { tag: 'swing.seat', topB: 1 }); }
    for (const e of [-hw, hw]) { stick(C, [e, -hd, 0], [e * 0.94, 0, h], 0.11, m, { tag: 'swing.leg' }); stick(C, [e * 0.975, -hd * 0.58, h * 0.42], [e * 0.975, hd * 0.58, h * 0.42], 0.08, m, { tag: 'swing.tie' }); } };

  // ---- a plank ramp from the bank down to a float: the origin its top, the float to the south -----------------------------------------------
  B.gangway = (C) => { const o = C.s.o, d = D.gangway, len = num(o.len, d.len), w = num(o.w, d.w), drop = num(o.drop, d.drop), hw = w / 2, Ls = Math.hypot(len, drop), zAt = (s) => -drop * s / len, t = 0.07;
    F(C, [[-hw, -len, -drop], [hw, -len, -drop], [hw, 0, 0], [-hw, 0, 0]], 'deck', { tag: 'gangway.deck', tex: TEX.boardsE, uv: [[-hw, 0], [hw, 0], [hw, Ls], [-hw, Ls]] });
    for (const e of [-hw, hw]) { stick(C, [e, 0, -0.1], [e, -len, -drop - 0.1], 0.16, 'deck', { tag: 'gangway.stringer' }); }
    F(C, [[-hw, -len, -drop - 0.18], [hw, -len, -drop - 0.18], [hw, -len, -drop], [-hw, -len, -drop]], 'deck', { tag: 'gangway.end', b: -1 });
    const nc = Math.max(2, Math.round(Ls / 0.4)); for (let k = 1; k < nc; k++) { const s = len * k / nc; box(C, -hw + 0.06, hw - 0.06, -s - 0.025, -s + 0.025, zAt(s), zAt(s) + 0.035, 'lumber', { tag: 'gangway.cleat' }); }
    for (const e of [hw - t / 2, -hw + t / 2]) { const np = Math.max(1, Math.round(len / 1.2)); for (let k = 0; k <= np; k++) { const s = len * k / np; post(C, e, -s, zAt(s), zAt(s) + d.railH, t, 'deck', 'gangway.post'); }
      stick(C, [e, 0, d.railH], [e, -len, -drop + d.railH], 0.07, 'lumber', { tag: 'gangway.rail' }); stick(C, [e, 0, d.railH * 0.5], [e, -len, -drop + d.railH * 0.5], 0.05, 'deck', { tag: 'gangway.rail' }); } };

  // ---- timber steps set into the bank: the origin the top, falling rise over run to the south ------------------------------------------------
  B.beachStairs = (C) => { const o = C.s.o, d = D.beachStairs, rise = num(o.rise, d.rise), run = num(o.run, d.run), w = num(o.w, d.w), hw = w / 2, N = Math.max(2, Math.round(rise / 0.18)), tr = run / N, rz = rise / N;
    for (let k = 0; k < N; k++) { const n1 = -k * tr, n0 = n1 - tr, z1 = -(k + 1) * rz + rz; box(C, -hw, hw, n0, n1, z1 - rz - 0.12, z1 - rz + rz * 0 + 0, 'deck', { tag: 'stair.riser', noTop: true }); box(C, -hw, hw, n0 - 0.02, n1, z1 - rz, z1 - rz + 0.05, 'deck', { tag: 'stair.tread', topTex: TEX.boardsE, topB: 1 }); }
    for (const e of [-hw - 0.07, hw + 0.07]) { stick(C, [e, 0.05, 0.02], [e, -run - 0.05, -rise + 0.02], 0.14, 'deck', { tag: 'stair.cheek' }); post(C, e, 0, -0.1, 0.9, 0.09, 'deck', 'stair.post'); post(C, e, -run, -rise - 0.1, -rise + 0.9, 0.09, 'deck', 'stair.post'); stick(C, [e, 0, 0.88], [e, -run, -rise + 0.88], 0.07, 'lumber', { tag: 'stair.rail' }); } };

  // ---- a birdbath ----------------------------------------------------------------------------------------------------------------------------
  B.birdbath = (C) => { const d = D.birdbath, h = d.h; cyl(C, 0, 0, 0.2, 0, 0.08, 8, 'stone', { tag: 'bath.foot', topB: 1 }); cyl(C, 0, 0, 0.085, 0.08, h - 0.14, 8, 'stone', { tag: 'bath.stem', noTop: true }); cyl(C, 0, 0, 0.16, h - 0.14, h - 0.08, 8, 'stone', { tag: 'bath.neck', noTop: true });
    cyl(C, 0, 0, d.r, h - 0.08, h, 10, 'stone', { tag: 'bath.bowl', topB: 1 }); cyl(C, 0, 0, d.r - 0.06, h - 0.02, h + 0.004, 10, 'bathW', { tag: 'bath.water', noTop: false, topB: 1 }); };

  // ---- a timber rack with three kayaks -------------------------------------------------------------------------------------------------------
  function kayak(C, e, n, z, len, m, deck) { const st = boatLines(len, 0.62, 0.2, { rocker: 0.05, n: 11, p: 1.7 }); hull(C, e, n, z, len, st, m, { deck: deck || m, pk: 0.1, hwMax: 0.31, tag: 'kayak.hull' });
    cyl(C, e - len * 0.04, n, 0.2, z + 0.27, z + 0.31, 8, 'frame', { tag: 'kayak.coaming', top: 'dark' }); }
  B.kayakRack = (C) => { const d = D.kayakRack, hw = d.w / 2, hd = d.d / 2, m = 'deck', lv = [0.5, 1.12];
    for (const e of [-hw, hw]) { box(C, e - 0.06, e + 0.06, -hd, hd, 0, 0.1, m, { tag: 'rack.sill' }); post(C, e, 0, 0.1, d.h, 0.1, m, 'rack.post'); for (const z of lv) { box(C, e - 0.045, e + 0.045, -hd + 0.05, hd - 0.05, z - 0.07, z, m, { tag: 'rack.arm' }); post(C, e, -hd + 0.09, z, z + 0.1, 0.06, m, 'rack.stop'); } }
    stick(C, [-hw, 0, d.h - 0.08], [hw, 0, d.h - 0.08], 0.09, m, { tag: 'rack.tie' });
    kayak(C, 0.1, hd - 0.4, lv[0], d.kayakL, 'seaG', 'seaG'); kayak(C, -0.12, -hd + 0.42, lv[0], d.kayakL * 0.94, 'yel', 'yel'); kayak(C, 0.05, -hd + 0.42, lv[1], d.kayakL, 'red', 'red'); };

  // ---- kinds, footprints (e0, e1, n0, n1 at the default options) -----------------------------------------------------------------------------
  const LABEL = { boatCradle: 'A wooden launch on her cradle', canoe: 'A canoe on the grass', dockBench: 'A bench at the dock', gardenBed: 'A planted bed', hedge: 'A clipped hedge', hoop: 'A basketball hoop', lampPost: 'A lantern post',
    lawnRing: 'A fire bowl on the lawn', mailbox: 'A mailbox', paddleboards: 'Paddleboards on their stand', splitRail: 'A split-rail fence', swingSet: 'The swing set', gangway: 'A plank walk from the bank to a dock', beachStairs: 'Steps set into the bank',
    birdbath: 'A birdbath', kayakRack: 'The kayak rack' };
  function foot(kind, o) { o = o || {}; const d = D[kind];
    switch (kind) {
      case 'boatCradle': { const len = num(o.len, d.len), bm = len * d.beamOf; return [-len / 2, len / 2, -bm * 0.62 - 1.25, bm * 0.62]; }
      case 'canoe': return [-d.len / 2, d.len / 2, -d.beam / 2, d.beam / 2];
      case 'dockBench': return [-d.w / 2, d.w / 2, -d.d / 2, d.d / 2];
      case 'gardenBed': { const w = num(o.w, d.w), dp = num(o.d, d.d); return [-w / 2, w / 2, -dp / 2, dp / 2]; }
      case 'hedge': { const len = num(o.len, d.len), dp = num(o.d, d.d); return [-len / 2, len / 2, -dp / 2, dp / 2]; }
      case 'hoop': return [-d.boardW / 2, d.boardW / 2, -0.55, d.poleN - 0.25 + d.baseD];
      case 'lampPost': return [-0.17, 0.17, -0.17, 0.17];
      case 'lawnRing': return [-d.ring - 0.5, d.ring + 0.5, -d.ring - 0.5, d.ring + 0.5];
      case 'mailbox': return [-0.31, 0.31, -0.3, 0.27];
      case 'paddleboards': return [-d.boardL / 2, d.boardL / 2, -d.d / 2, d.d / 2];
      case 'splitRail': { const len = num(o.len, d.len); return [-len / 2 - 0.08, len / 2 + 0.08, -0.08, 0.08]; }
      case 'swingSet': return [-d.w / 2 - 0.06, d.w / 2 + 0.06, -d.d / 2, d.d / 2];
      case 'gangway': { const w = num(o.w, d.w); return [-w / 2, w / 2, -num(o.len, d.len), 0]; }
      case 'beachStairs': { const w = num(o.w, d.w); return [-w / 2 - 0.14, w / 2 + 0.14, -num(o.run, d.run) - 0.05, 0.05]; }
      case 'birdbath': return [-d.r, d.r, -d.r, d.r];
      case 'kayakRack': return [-d.kayakL / 2, d.kayakL / 2 + 0.1, -d.d / 2, d.d / 2];
    } return null; }
  for (const k of Object.keys(D)) K[k] = { label: LABEL[k], foot: foot(k, {}) };

  /* the gameplay block: plan metres about the origin at dir 4. walk: solid (it blocks), over (you walk on it), none (you walk through it). */
  function gameplay(kind, o) { o = o || {}; const d = D[kind]; if (!d) return null; const f = foot(kind, o).map(r2), boxOf = (b) => ({ shape: 'box', box: b.map(r2) });
    const g = { kind, foot: f, walk: 'solid', collider: boxOf(f), sortN: f[2], lights: [], anchors: {} };
    switch (kind) {
      case 'boatCradle': { const len = num(o.len, d.len), bm = len * d.beamOf; g.collider = boxOf([-len / 2, len / 2, -bm / 2, bm / 2]); g.sortN = r2(-bm / 2); g.anchors.work = [r2(len * 0.1), r2(-bm * 0.62 - 1.2), 0]; break; }
      case 'dockBench': g.anchors.seat = [0, r2(d.d / 2 - 0.2), d.seatZ]; g.anchors.stand = [0, r2(-d.d / 2 - 0.45), 0]; break;
      case 'gardenBed': g.walk = 'none'; g.collider = null; break;
      case 'hoop': g.collider = boxOf([-d.baseW / 2, d.baseW / 2, d.poleN - 0.25, d.poleN - 0.25 + d.baseD]); g.sortN = r2(d.poleN - 0.25); g.anchors.rim = [0, -0.29, d.rimZ]; g.anchors.shoot = [0, -2.4, 0]; break;
      case 'lampPost': g.collider = boxOf([-0.11, 0.11, -0.11, 0.11]); g.sortN = -0.11; g.lights.push({ at: [0, 0, r2(d.h - 0.2)], kind: 'incandescent', colour: '#ffcf86', reachM: d.reach, intensity: d.intensity, when: 'dusk', castsShadows: true }); break;
      case 'lawnRing': g.collider = boxOf([-d.bowlR, d.bowlR, -d.bowlR, d.bowlR]); g.sortN = r2(-d.bowlR); g.lights.push({ at: [0, 0, r2(d.bowlZ + 0.3)], kind: 'fire', colour: '#ff9a4a', reachM: 3.2, intensity: 0.5, when: 'dusk', castsShadows: true });
        g.anchors.seats = [[0, d.ring, 0.28, 'S'], [d.ring, 0, 0.28, 'W'], [0, -d.ring, 0.28, 'N'], [-d.ring, 0, 0.28, 'E']]; g.anchors.fire = [0, 0, d.bowlZ]; break;
      case 'mailbox': g.collider = boxOf(o.style === 'stone' ? [-0.26, 0.26, -0.22, 0.22] : [-0.08, 0.08, -0.08, 0.08]); g.sortN = o.style === 'stone' ? -0.22 : -0.08; g.anchors.interact = [0, -0.7, 0]; break;
      case 'paddleboards': g.collider = boxOf([-d.w / 2 - 0.05, d.w / 2 + 0.05, -d.d / 2, d.d / 2]); break;
      case 'splitRail': g.sortN = 0; break;
      case 'swingSet': g.walk = 'none'; g.collider = null; g.sortN = 0; g.anchors.seats = [[r2(-d.w / 2 * 0.42), 0, 0.5, 'S'], [r2(d.w / 2 * 0.42), -0.22, 0.54, 'S']]; break;
      case 'gangway': { const len = num(o.len, d.len), drop = num(o.drop, d.drop); g.walk = 'over'; g.collider = null; g.sortN = r2(-len); g.anchors.top = [0, 0, 0]; g.anchors.foot = [0, r2(-len), r2(-drop)]; g.anchors.path = [[0, 0, 0], [0, r2(-len), r2(-drop)]]; break; }
      case 'beachStairs': { const run = num(o.run, d.run), rise = num(o.rise, d.rise); g.walk = 'over'; g.collider = null; g.sortN = r2(-run); g.anchors.top = [0, 0, 0]; g.anchors.foot = [0, r2(-run), r2(-rise)]; g.anchors.path = [[0, 0, 0], [0, r2(-run), r2(-rise)]]; break; }
      case 'birdbath': g.collider = boxOf([-0.2, 0.2, -0.2, 0.2]); g.sortN = -0.2; break;
      case 'kayakRack': g.collider = boxOf([-d.w / 2 - 0.06, d.w / 2 + 0.06, -d.d / 2, d.d / 2]); break;
    } return g; }

  root.NmcCreekProps = { revision: '1.0 (the north creek yards and docks, drawn in the repository)', kinds: Object.keys(D), D, MIX, MAIL, foot, gameplay };
})(typeof globalThis !== 'undefined' ? globalThis : this);
