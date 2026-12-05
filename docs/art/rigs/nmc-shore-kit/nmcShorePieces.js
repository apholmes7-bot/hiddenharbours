/* NINE MILE CREEK, THE SHORE KIT: SHORE LANE'S HOUSES AND THE SHORE'S PROPS (globalThis.NmcShorePieces).
   The key scenes keyscene.nmc_shore_lane and keyscene.nmc_south_shore name pieces of three kits whose files never came with
   them: Shore Lane's kinds (NmcShoreLane.saltbox and its six siblings), Shore Lane's props (shore-lane/nmcShoreLaneProps.js)
   and the creek's props (north-creek/nmcCreekProps.js). This file draws those pieces new, to the sizes, stations and
   footprints the scene records carry (nmc.dims, nmc.footprint, nmc.stations), on NmcStores' builder with the creek houses'
   recipe. Load plaza-stores/nmcStores.js, lib/shoreLaneLib.js, north-creek/nmcCreekHouses.js and
   south-shore/nmcShoreEstates.js first.
   Plan metres (e east, n north, z up), the origin on the ground under the piece's centre, the show face south, drawn through
   the fixed camera (orthographic, 40 degrees, looking north, 32 px = 1 m). No dither, no keyline.
   Houses (residences: a door, sashes that glow by night, a lantern at each door):
     saltbox . summerCottage . gardenCape . gardenShed
   Structures: beachStairs { run, rise, w } . mailboxes . skiffTrailer
   Shore Lane's props: beachSet . driftLogs . picketFence { len, gate, roses } . binShelter . birdbath . clothesline { items, len }
     compost . fishTable . kayakRack . pottingBench . raisedBeds { n, seed } . sandFence { len } . trapStack { cols, rows } . woodpile { len }
   The creek's props: gardenBed { w, d, mix } . hedge { len, h, d } . lampPost . mailbox { style } . canoe { m } . boatCradle { len, m } */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = root.NmcShoreLane, CH = root.NmcCreekHouses, SE = root.NmcShoreEstates;
  if (!NS || !SL || !CH || !SE) throw new Error('nmcShorePieces.js: load nmcStores.js, shoreLaneLib.js, nmcCreekHouses.js and nmcShoreEstates.js first');
  const { md, hsh, TEX, F, box, flat, stick, cyl, lamp } = NS.lib, { rail, at, lbox, adk, chairD, rtable, umbrella, plant, buoy, hcyl } = SL.lib, { shrub } = CH.lib;
  const B = NS.B, K = NS.KINDS, fl = Math.floor, clamp = (v, a, b) => v < a ? a : v > b ? b : v, r2 = (v) => Math.round(v * 100) / 100;

  // ---- ramps, dark to light -----------------------------------------------------------------------------------------------------------
  Object.assign(NS.RAMP, {
    drift: ['#6b6a62', '#828178', '#99988e', '#afaea3', '#c3c2b7', '#d5d4c9'], wireG: ['#16302a', '#1d3f37', '#255046', '#2f6256', '#3b7567', '#4a8979'],
    wireY: ['#6b5a12', '#86721a', '#a18a24', '#baa233', '#d0b949', '#e2cf66'], galv: ['#5d6468', '#727a7e', '#889094', '#9ea6a9', '#b3babc', '#c7cdce'],
    alum: ['#6f777b', '#868e92', '#9da5a8', '#b3babd', '#c8ced0', '#dbe0e1'], oilskin: ['#7a5a0a', '#99720f', '#b98b17', '#d4a424', '#e7bb3d', '#f3d064'],
    rope: ['#5e4c2c', '#77623a', '#90794a', '#a8905c', '#bda671', '#d0bb89'], sandB: ['#8a7a5c', '#a3926f', '#bba983', '#cfbf99', '#e0d2b0', '#ede2c6'],
    waterS: ['#2b4f5c', '#366474', '#43798b', '#538ea1', '#66a3b5', '#7fb7c7'], privet: ['#17301c', '#1e3d24', '#264b2d', '#305a37', '#3b6a43', '#487b51'],
    towel: ['#8c2f2a', '#a93f37', '#c35247', '#d76a5c', '#e58776', '#f0a595'], motor: ['#101214', '#181b1e', '#212529', '#2b3035', '#373d43', '#444b52'],
  });
  Object.assign(TEX, {
    trapWire: (u, v) => (md(u, 0.11) < 0.03 || md(v, 0.11) < 0.03) ? 0 : -2,
    bark: (u, v) => { const h = hsh(fl(u / 0.14), fl(v / 0.5), 401); return h < 0.3 ? -1 : h > 0.8 ? 1 : 0; },
    privetT: (u, v) => { const j = fl(v / 0.2), h = hsh(fl((u + (j & 1) * 0.17) / 0.34), j, 402); return h < 0.2 ? -1 : h > 0.86 ? 1 : 0; },   // leaf masses, not leaves
    // the delivered rigs' joint-line and speckle textures, redrawn for this bake as flat shapes (their files stay as delivered; these replace the entries by name)
    granite: (u, v) => { const j = fl(v / 0.3), uo = u + hsh(j, 8, 207) * 0.7, w = 0.32 + 0.5 * hsh(fl(uo / 0.5), j, 208), h = hsh(fl(uo / w), j, 209); return h < 0.32 ? -1 : h > 0.72 ? 1 : 0; },
    vboard: (u) => { const h = hsh(fl(u / 0.15), 7, 101); return h < 0.32 ? -1 : h > 0.8 ? 1 : 0; },
    ledge: (u, v) => { const j = fl(v / 0.11), uo = u + hsh(j, 4, 103) * 0.9, w = 0.35 + 0.55 * hsh(fl(uo / 0.6), j, 104), h = hsh(fl(uo / w), j, 106); return h < 0.32 ? -1 : h > 0.75 ? 1 : 0; },
    slabs: (u, v) => { const h = hsh(fl(u / 0.6), fl(v / 0.6), 108); return h < 0.3 ? -1 : h > 0.8 ? 1 : 0; },
    shake: (u, v) => { const r = fl(v / 0.19), uo = u + hsh(r, 3, 201) * 0.3, w = 0.16 + 0.14 * hsh(fl(uo / 0.26), r, 202), h = hsh(fl(uo / w), r, 204); return md(v, 0.19) < 0.03 ? -2 : h < 0.3 ? -1 : h > 0.78 ? 1 : 0; },   // the courses stay as whole lines; the joints between shakes go
    paver: (u, v) => { const r = fl(v / 0.2), h = hsh(fl((u + (r & 1) * 0.2) / 0.4), r, 107); return h < 0.3 ? -1 : h > 0.8 ? 1 : 0; },
    blockW: (u, v) => { const r = fl(v / 0.2), h = hsh(fl((u + (r & 1) * 0.225) / 0.45), r, 110); return h < 0.3 ? -1 : h > 0.8 ? 1 : 0; },
    form: (u, v) => hsh(fl(u / 1.2), fl(v / 0.3), 109) < 0.25 ? -1 : 0,
    bb: (u) => md(u, 0.41) < 0.1 ? 1 : 0,
    seamR: (u) => md(u, 0.43) < 0.1 ? 1 : 0,
    screen: () => -1,
    membrane: () => 0,
    stucco: () => 0,
    boards: (u) => { const h = hsh(fl(u / 0.21), 3, 11); return h < 0.3 ? -1 : 0; },
    rib: (u) => md(u, 0.3) < 0.15 ? 0 : -1,
    endgrain: (u, v) => { const c = 0.14, i = fl(u / c), k = hsh(i, fl((v + (i & 1) * 0.07) / c), 29); return k < 0.3 ? -1 : k > 0.75 ? 1 : 0; },
    mulchT: (u, v) => { const j = fl(v / 0.22), h = hsh(fl((u + (j & 1) * 0.2) / 0.4), j, 404); return h < 0.22 ? -1 : 0; },
    stripeT: (u, v) => md(u, 0.24) < 0.12 ? 1 : 0,
    slatsV: (u, v) => md(u, 0.1) < 0.05 ? 0 : -3,
    soilRows: (u, v) => md(u, 0.3) < 0.1 ? -1 : 0,
  });

  // ---- shapes --------------------------------------------------------------------------------------------------------------------------
  const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], crs = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const nrm = (a) => { const m = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / m, a[1] / m, a[2] / m]; };
  /* a round bar a -> b (k sides); ra, rb its radii, o.rz flattens it up and down, o.capA / o.capB its end faces' material */
  function bar(C, a, b, ra, rb, k, mat, o) { o = o || {}; const u = nrm(sub(b, a)), p = Math.abs(u[2]) < 0.9 ? [0, 0, 1] : [1, 0, 0], v1 = nrm(crs(u, p)), v2 = crs(u, v1), fz = o.rz != null ? o.rz : 1;
    const ring = (Q, r) => { const R = []; for (let i = 0; i < k; i++) { const t = (i + 0.5) / k * 2 * Math.PI, c = Math.cos(t) * r, s = Math.sin(t) * r * fz; R.push([Q[0] + v1[0] * c + v2[0] * s, Q[1] + v1[1] * c + v2[1] * s, Q[2] + v1[2] * c + v2[2] * s]); } return R; };
    const A = ring(a, ra), Bq = ring(b, rb); for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [A[i], A[j], Bq[j], Bq[i]], mat, { tag: o.tag, b: o.b || 0, tex: o.tex || null, uv: o.tex ? [[i / k * 6.28 * ra, 0], [(i + 1) / k * 6.28 * ra, 0], [(i + 1) / k * 6.28 * ra, 1], [i / k * 6.28 * ra, 1]] : null }); }
    if (ra > 0.012) F(C, A, o.capA || o.cap || mat, { tag: o.tag, b: o.capB_ != null ? o.capB_ : 0 }); if (rb > 0.012) F(C, Bq.slice().reverse(), o.capB || o.cap || mat, { tag: o.tag }); }
  /* a spindle a -> b: a closed hull (a kayak, a board), widest amidships; rx across, rz up and down */
  function spindle(C, a, b, rx, rz, mat, o) { o = o || {}; const N = o.n || 8, pts = []; for (let i = 0; i <= N; i++) { const t = i / N; pts.push([[a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t], Math.pow(Math.sin(Math.PI * clamp(t, 0.04, 0.96)), 0.62)]); }
    for (let i = 0; i < N; i++) bar(C, pts[i][0], pts[i + 1][0], rx * pts[i][1], rx * pts[i + 1][1], 8, mat, { tag: o.tag, rz: rz / rx, b: o.b || 0 }); }
  /* an open hull, bow along ax from c: its skin and, a little inside it, its inner skin; { transom, thwarts [t], rocker, sheer } */
  function hull(C, c, z, L, beam, depth, ax, mat, inMat, o) { o = o || {}; const N = o.n || 10, px = [-ax[1], ax[0]], tr = !!o.transom, S = [], tag = o.tag || 'boat.hull';
    const hbOf = (t) => (tr ? (t < 0.5 ? 0.86 + 0.14 * t / 0.5 : Math.sqrt(Math.max(0, 1 - Math.pow((t - 0.5) / 0.5, 2.2)))) : Math.pow(Math.sin(Math.PI * clamp(t, 0.015, 0.985)), 0.7)) * beam / 2;
    for (let i = 0; i <= N; i++) { const t = i / N, hb = Math.max(0.02, hbOf(t)), q = (2 * t - 1) * (2 * t - 1), zk = z + (o.rocker || 0.05) * q, zs = z + depth + (o.sheer || 0.08) * q, zc = zk + depth * 0.3, s = (t - 0.5) * L;
      const P = (x, zz) => [c[0] + ax[0] * s + px[0] * x, c[1] + ax[1] * s + px[1] * x, zz]; S.push({ out: [P(-hb, zs), P(-hb * 0.72, zc), P(0, zk), P(hb * 0.72, zc), P(hb, zs)], inn: [P(-hb + 0.035, zs), P(-hb * 0.72 + 0.03, zc + 0.03), P(0, zk + 0.04), P(hb * 0.72 - 0.03, zc + 0.03), P(hb - 0.035, zs)], P, hb, zs, zk }); }
    for (let i = 0; i < N; i++) for (let k = 0; k < 4; k++) { F(C, [S[i].out[k], S[i].out[k + 1], S[i + 1].out[k + 1], S[i + 1].out[k]], k === 0 || k === 3 ? mat : (o.bottom || mat), { tag, b: k === 0 || k === 3 ? 0 : -1 });
      F(C, [S[i].inn[k], S[i].inn[k + 1], S[i + 1].inn[k + 1], S[i + 1].inn[k]], inMat, { tag: tag + '.inside', b: k === 0 || k === 3 ? -1 : 0 }); }
    for (let i = 0; i < N; i++) for (const k of [0, 4]) F(C, [S[i].out[k], S[i].inn[k], S[i + 1].inn[k], S[i + 1].out[k]], o.gunwale || mat, { tag: 'boat.gunwale', b: 1 });
    if (tr) { F(C, S[0].out, o.transomMat || mat, { tag: 'boat.transom' }); F(C, S[0].inn.map(p => [p[0] + ax[0] * 0.04, p[1] + ax[1] * 0.04, p[2]]), inMat, { tag: 'boat.transom.inside', b: -1 }); }
    for (const t of o.thwarts || []) { const i = clamp(Math.round(t * N), 1, N - 1), s = S[i], zt = s.zk + depth * 0.62, hb = s.hb - 0.04, a = s.P(-hb, zt), b = s.P(hb, zt), w = 0.12;
      F(C, [[a[0] - ax[0] * w, a[1] - ax[1] * w, zt], [b[0] - ax[0] * w, b[1] - ax[1] * w, zt], [b[0] + ax[0] * w, b[1] + ax[1] * w, zt], [a[0] + ax[0] * w, a[1] + ax[1] * w, zt]], o.thwartMat || 'wood', { tag: 'boat.thwart', b: 1 }); }
    return S; }
  const post = (C, e, n, w, z0, z1, mat, tag, o) => box(C, e - w / 2, e + w / 2, n - w / 2, n + w / 2, z0, z1, mat, Object.assign({ tag }, o || {}));
  const gradeOf = (g) => { if (!Array.isArray(g) || !g.length) return () => 0; return (n) => { if (n <= g[0][0]) return g[0][1]; for (let i = 0; i + 1 < g.length; i++) if (n <= g[i + 1][0]) { const t = (n - g[i][0]) / (g[i + 1][0] - g[i][0]); return g[i][1] + (g[i + 1][1] - g[i][1]) * t; } return g[g.length - 1][1]; }; };

  /* ==================================================================================================================================
     THE HOUSES: each a creekHouse recipe stood on the lane's ground. The recipe's own origin is the main floor; the piece's is
     the ground under its centre (the record's point), the floor `floor` above it, the dune falling away south by o.grade. */
  function house(C, recipe, floor) { const o0 = C.s.o, f0 = C.out.length, l0 = C.lamps.length, s0 = C.st.length, gz = gradeOf(o0.grade), z = [], n0 = -12, h = 41;
    for (let j = 0; j < h; j++) { const g = gz(n0 + j * 0.5) - floor; z.push(g, g); }
    const rec = typeof recipe === 'function' ? recipe(o0) : recipe; C.s.o = Object.assign({}, rec, { g: { e0: -0.25, n0, s: 0.5, w: 2, h, z } }); B.creekHouse(C); C.s.o = o0;
    for (let i = f0; i < C.out.length; i++) for (const p of C.out[i].v) p[2] += floor;
    for (let i = l0; i < C.lamps.length; i++) C.lamps[i].p[2] += floor;
    for (let i = s0; i < C.st.length; i++) { const s = C.st[i]; if (s.at) s.at = [s.at[0], s.at[1], r2((s.at[2] || 0) + floor)]; }
    C.floor = floor; if (C.door) C.door.z = r2(C.door.z + floor); if (C.indoor) { C.indoor[4] += floor; C.indoor[5] += floor; } if (C.dims) { C.dims.floor = floor; C.dims.h = r2(C.dims.h + 0.0); }
    return (zz) => zz + floor; }

  /* the fisherman's place: a saltbox, its long roof down to the lane, a lean-to gear shed on its west end, a deck on the crest */
  const SALTBOX = (o) => ({ frame: 'trimW', trim: 'trimW', door: 'barn', lites: [2, 2], found: { mat: 'stoneW', tex: 'fieldstone' },
    parts: [
      { id: 'body', e0: -5, e1: 5, n0: -3.6, n1: 1.2, H: 5.2, up: 2.75, roof: { t: 'gable', r: 'e', p: 0.95, ov: 0.3, mat: 'roofC', tex: 'shake', fascia: 'trimW' }, side: { mat: 'shingleG', tex: 'shingle' }, skip: ['N'],
        S: { g: 'w:1.5 w:3.1 D:4.75 P:7.6', u: 'w:1.5 w:4.75 w:8' }, E: { g: 'w:2.4', u: 'w:2.4' }, W: { u: 'w:2.4' } },
      { id: 'rear', e0: -5, e1: 5, n0: 1.2, n1: 3.6, H: 2.92, up: 9, roof: { t: 'shed', hi: 'S', p: 0.95, ov: 0.3, mat: 'roofC', tex: 'shake', fascia: 'trimW' }, side: { mat: 'shingleG', tex: 'shingle' }, skip: ['S'], corners: false,
        N: { g: 'D:1.55 v:4.2 v:7.6' }, E: { g: 'v:1.2' }, W: { g: 'v:1.2' } },
      { id: 'gearShed', e0: -8.6, e1: -5, n0: -2.6, n1: 2.6, H: 2.25, z0: -0.43, up: 9, roof: { t: 'shed', hi: 'N', p: 0.2, ov: 0.25, mat: 'seamD', tex: 'seamR', fascia: 'trimW' }, side: { mat: 'deck', tex: 'vboard' }, skip: ['E'],
        S: { g: 'g:1.8' }, W: { g: 'v:2.6' }, N: { g: 'v:1.8' } },
    ],
    gdoor: { mat: 'barn', tex: 'carriage', lites: false, trim: 'trimW' },
    chimneys: [{ e0: -0.6, e1: 0.3, n0: -1.5, n1: -0.7, z0: 6.0, z1: 8.0, mat: 'brick', tex: 'brick', capMat: 'conc', flue: true }],
    decks: [{ e0: -5, e1: 5, n0: -6.4, n1: -3.6, z: -0.05, mat: 'deck', rail: { t: 'white' }, stairs: [{ side: 'S', at: o.stairE != null ? o.stairE : 3, w: 1.1 }] }],
    furn: [{ k: 'adk', e: -3.3, n: -5.1, z: -0.05, f: 'S', m: 'barn' }, { k: 'adk', e: -2.4, n: -5.1, z: -0.05, f: 'S', m: 'barn' }, { k: 'plant', e: 4.4, n: -4.1, z: -0.05, s: 0.9, bloom: 'red' }],
    entry: { e: 3.45, n: 3.6, facing: 'N' } });
  B.saltbox = function (C) { const up = house(C, SALTBOX, 0.55), zd = up(-0.05);
    // what a fisherman keeps on his deck: buoys on the rail, a coil of rope, a bait bucket by the door
    [-4.6, -4.25, -3.9].forEach((e, i) => buoy(C, e, -3.75, zd, [['trimW', 'red', 'yel'], ['yel', 'navy', 'red'], ['red', 'trimW', 'prodG']][i]));
    cyl(C, 0.9, -4.0, 0.2, zd, zd + 0.09, 9, 'rope', { tag: 'deck.rope', top: 'rope' }); cyl(C, 0.9, -4.0, 0.09, zd + 0.09, zd + 0.1, 7, 'deck', { tag: 'deck.rope' });
    cyl(C, -0.95, -3.85, 0.15, zd, zd + 0.3, 8, 'prodB', { tag: 'deck.bucket', top: 'dark' });
    C.st.length = 0; C.dims = { w: 13.85, d: 10.4, h: 8.55, floor: 0.55, deck: 0.5, deckEdge: -6.4 }; };

  /* the summer cottage: a board-and-batten gable to the sea, French doors to a deck over the dune's face, a pergola on its west half */
  const COTTAGE = (o) => ({ frame: 'trimW', trim: 'trimW', door: 'skyB', lites: [2, 2], found: { mat: 'conc', tex: 'form' },
    parts: [{ id: 'body', e0: -4, e1: 4, n0: -4.5, n1: 4.5, H: 2.95, up: 3.15, roof: { t: 'gable', r: 'n', p: 1.0, ov: 0.45, mat: 'slateB', tex: 'seamR', fascia: 'trimW' }, side: { mat: 'clapW', tex: 'bb' },
      S: { g: 'W:1.7 F:4 W:6.3', a: 'W:4' }, E: { g: 'w:2 D:5.05 w:7.4' }, W: { g: 'w:2.2 w:6.8' }, N: { g: 'w:2 w:6', a: 'w:4' } }],
    chimneys: [{ e0: 2.2, e1: 2.8, n0: 1.2, n1: 1.8, z0: 4.3, z1: 6.2, mat: 'steel', capMat: 'iron' }],
    decks: [{ e0: -4.6, e1: 4.6, n0: -8.1, n1: -4.5, z: -0.05, mat: 'deck', rail: { t: 'white' }, stairs: [{ side: 'S', at: o.stairE != null ? o.stairE : 0, w: 1.2 }] }],
    furn: [{ k: 'pergola', e0: -4.3, e1: -0.9, n0: -7.8, n1: -4.9, z: -0.05, h: 2.45, m: 'trimW' },
      { k: 'table', e: 2, n: -6.45, z: -0.05, w: 1.7, d: 0.9, m: 'wood' }, { k: 'chair', e: 1.5, n: -5.8, z: -0.05, f: 'S', m: 'trimW' }, { k: 'chair', e: 2.5, n: -5.8, z: -0.05, f: 'S', m: 'trimW' },
      { k: 'chair', e: 1.5, n: -7.1, z: -0.05, f: 'N', m: 'trimW' }, { k: 'chair', e: 2.5, n: -7.1, z: -0.05, f: 'N', m: 'trimW' }, { k: 'grill', e: 3.95, n: -5.1, z: -0.05, f: 'S' },
      { k: 'plant', e: -0.5, n: -4.9, z: -0.05, s: 0.9, bloom: 'pink' }, { k: 'plant', e: 0.5 + 3.6, n: -7.7, z: -0.05, s: 0.8, bloom: 'hydB' }],
    entry: { e: 4, n: 0.55, facing: 'E' } });
  B.summerCottage = function (C) { const up = house(C, COTTAGE, 0.6), zd = up(-0.05), gz = gradeOf(C.s.o.grade);
    // the hammock under the pergola; the outdoor shower by the side door
    const hz = zd + 1.0; for (let k = 0; k < 6; k++) { const e0 = -4.1 + k * 0.5, sag = (t) => 0.5 * (t * t - 1), t0 = (k - 3) / 3, t1 = (k - 2) / 3;
      F(C, [[e0, -7.95, hz + 0.6 + sag(t0)], [e0 + 0.5, -7.95, hz + 0.6 + sag(t1)], [e0 + 0.5, -7.35, hz + 0.6 + sag(t1)], [e0, -7.35, hz + 0.6 + sag(t0)]], k % 2 ? 'canvasW' : 'skyB', { tag: 'deck.hammock' }); }
    box(C, 4.05, 5.2, 1.5, 1.6, gz(1.5), gz(1.5) + 1.95, 'cedarN', { tag: 'shower.wall', tex: TEX.vboard }); box(C, 5.1, 5.2, 1.6, 2.9, gz(2), gz(2) + 1.95, 'cedarN', { tag: 'shower.wall', tex: TEX.vboard });
    stick(C, [4.2, 2.8, gz(2)], [4.2, 2.8, gz(2) + 2.15], 0.05, 'galv', { tag: 'shower.pipe' }); stick(C, [4.2, 2.8, gz(2) + 2.15], [4.5, 2.55, gz(2) + 2.15], 0.05, 'galv', { tag: 'shower.pipe' });
    C.st.length = 0; C.dims = { w: 9.2, d: 12.6, h: 7.9, floor: 0.6, deck: 0.55, deckEdge: -8.1 }; };

  /* the gardeners' Cape: a storey and a half under a steep roof, two dormers, shutters and window boxes, a glass sunroom on its east end */
  const CAPE = (o) => ({ frame: 'trimW', trim: 'trimW', door: 'green', lites: [3, 2], shutters: 'green', boxes: 'trimW', found: { mat: 'stoneW', tex: 'fieldstone' }, patioZ: -0.45,
    parts: [
      { id: 'body', e0: -4.8, e1: 4.8, n0: -3.8, n1: 3.8, H: 2.55, up: 2.9, roof: { t: 'gable', r: 'e', p: 1.0, ov: 0.35, mat: 'roofA', tex: 'roofSh', fascia: 'trimW' }, side: { mat: 'butter', tex: 'clap' },
        S: { g: 'w:1.2 w:2.9 D:4.8 w:6.7 w:8.4' }, E: { g: 'w:5.6', u: 'w:3.8' }, W: { g: 'w:2 w:5.6', u: 'w:3.8' }, N: { g: 'w:2 D:1.45 w:5 w:8' } },
      { id: 'sunroom', e0: 4.8, e1: 8, n0: -3.85, n1: 0.35, H: 2.3, up: 9, roof: { t: 'hip', p: 0.45, ov: 0.25, mat: 'trimW', tex: 'seamR', fascia: 'trimW' }, side: { mat: 'trimW', tex: null }, skip: ['W'],
        S: { g: 'Q:1.6' }, E: { g: 'Q:1.2 Q:3.2' }, N: { g: 'Q:1.6' } },
    ],
    dormers: [{ e: -2.6, w: 1.5 }, { e: 2.6, w: 1.5 }],
    chimneys: [{ e0: -0.5, e1: 0.5, n0: -0.4, n1: 0.4, z0: 5.6, z1: 7.3, mat: 'brick', tex: 'brick', capMat: 'conc', flue: true }],
    patios: [{ e0: -3.7, e1: 3.7, n0: -6.4, n1: -3.8, z: -0.45, mat: 'stoneG', tex: 'flag', edge: 'stoneW', edgeTex: 'fieldstone', sides: ['W', 'E'] }],
    steps: [{ top: [o.stairE != null ? o.stairE : 2.6, -6.4, -0.45], dir: [0, -1], w: 1.2, mat: 'stoneW', tex: 'fieldstone', topTex: 'flag' }, { top: [0, -3.8, 0], dir: [0, -1], w: 1.4, mat: 'stoneW', tex: 'fieldstone', topTex: 'flag', zFoot: -0.45 }],
    furn: [{ k: 'rtable', e: -1.9, n: -5, z: -0.45, r: 0.36, h: 0.72, m: 'iron' }, { k: 'chair', e: -2.5, n: -5, z: -0.45, f: 'E', m: 'iron' }, { k: 'chair', e: -1.3, n: -5, z: -0.45, f: 'W', m: 'iron' },
      { k: 'bench', e: 0.6, n: -5.9, z: -0.45, f: 'N', m: 'wood' }, { k: 'plant', e: -3.3, n: -4.2, z: -0.45, s: 1, bloom: 'pink' }, { k: 'plant', e: 3.3, n: -4.2, z: -0.45, s: 1, bloom: 'hydB' },
      { k: 'plant', e: -0.95, n: -4.15, z: -0.45, s: 0.7, bloom: 'red' }, { k: 'plant', e: 0.95, n: -4.15, z: -0.45, s: 0.7, bloom: 'red' },
      { k: 'plant', e: 5.6, n: -1, z: 0, s: 1.1 }, { k: 'plant', e: 7.2, n: -2.6, z: 0, s: 1.2, bloom: 'pink' }, { k: 'plant', e: 6.4, n: -0.4, z: 0, s: 0.9 }],
    entry: { e: 0, n: -3.8, facing: 'S' } });
  B.gardenCape = function (C) { house(C, CAPE, 0.5); C.st.length = 0; C.dims = { w: 12.8, d: 10.2, h: 7.8, floor: 0.5, patio: 0.05, patioEdge: -6.4 }; };

  /* the garden shed: sage boards under a little gable, its door to the garden, a window with a box */
  const SHED = () => ({ frame: 'trimW', trim: 'trimW', door: 'barn', lites: [2, 2], boxes: 'trimW', found: { mat: 'conc', tex: 'form' },
    parts: [{ id: 'body', e0: -1.2, e1: 1.2, n0: -0.9, n1: 0.9, H: 2.0, up: 9, roof: { t: 'gable', r: 'e', p: 0.85, ov: 0.2, mat: 'roofC', tex: 'shake', fascia: 'trimW' }, side: { mat: 'sage2', tex: 'vboard' },
      S: { g: 'D:0.75 v:1.75' }, E: { g: 'v:0.9' } }],
    entry: { e: -0.45, n: -0.9, facing: 'S' } });
  B.gardenShed = function (C) { house(C, SHED, 0.12); const z = 0; // a rake, a spade and a watering can by the door
    stick(C, [1.05, -1.0, z], [1.1, -0.93, z + 1.5], 0.035, 'wood', { tag: 'shed.tool' }); stick(C, [0.85, -1.0, z], [0.9, -0.93, z + 1.35], 0.035, 'wood', { tag: 'shed.tool' }); box(C, 0.78, 0.94, -1.03, -0.99, z, z + 0.22, 'steel', { tag: 'shed.tool' });
    cyl(C, -1.05, -1.15, 0.13, z, z + 0.26, 8, 'galv', { tag: 'shed.can', top: 'dark' }); stick(C, [-0.95, -1.15, z + 0.14], [-0.72, -1.15, z + 0.3], 0.035, 'galv', { tag: 'shed.can' });
    C.st.length = 0; C.dims = { w: 2.6, d: 2, h: 3, floor: 0.12 }; };

  /* ==================================================================================================================================
     STRUCTURES ======================================================================================================================= */
  /* stairs up the dune's face: the foot on the beach at the origin, the head `run` north and `rise` up, a rail each side */
  B.beachStairs = function (C) { const o = C.s.o, run = o.run || 3.5, rise = o.rise || 1.6, w = o.w || 1.1, hw = w / 2, N = Math.max(3, Math.round(rise / 0.185)), tr = run / N, rz = rise / N, m = 'deck';
    for (let k = 0; k < N; k++) { const n0 = k * tr, z1 = (k + 1) * rz; box(C, -hw, hw, n0, n0 + tr + 0.03, z1 - 0.05, z1, m, { tag: 'stair.tread', topTex: TEX.boardsE, topB: 1 }); F(C, [[-hw, n0, z1 - rz], [hw, n0, z1 - rz], [hw, n0, z1 - 0.05], [-hw, n0, z1 - 0.05]], 'dark', { tag: 'stair.gap', b: -1 }); }
    for (const e of [-hw - 0.04, hw + 0.04]) { stick(C, [e, -0.05, 0.02], [e, run + 0.05, rise - 0.05], 0.13, m, { tag: 'stair.stringer' });
      const posts = Math.max(2, Math.round(run / 1.4)); for (let k = 0; k <= posts; k++) { const n = run * k / posts, zz = rise * k / posts; post(C, e, n, 0.09, zz - 0.25, zz + 1.0, m, 'stair.post', { top: 'cap' }); }
      stick(C, [e, 0, 0.98], [e, run, rise + 0.98], 0.08, m, { tag: 'stair.rail' }); stick(C, [e, 0, 0.52], [e, run, rise + 0.52], 0.05, m, { tag: 'stair.rail' }); }
    box(C, -hw - 0.1, hw + 0.1, run, run + 0.9, rise - 0.06, rise, m, { tag: 'stair.landing', topTex: TEX.boardsE, topB: 1 }); box(C, -hw - 0.15, hw + 0.15, -0.7, 0, -0.04, 0.04, m, { tag: 'stair.foot', topTex: TEX.boardsN });
    C.st.push({ id: 'foot', verb: 'climb', at: [0, 0, 0], stand: [0, -0.8] }, { id: 'head', verb: 'descend', at: [0, run, r2(rise)], stand: [0, r2(run + 0.6)] });
    C.dims = { w: r2(w + 0.3), d: r2(run + 1.25), h: r2(rise + 1.0) }; };

  /* three mailboxes on a plank, their doors to the lane (south); their numbers are words, left blank */
  // the estates' flagpole, with one face a stripe: the delivered builder lays a second, reversed face on each stripe, and the two fight for every other pixel (a hatch across the flag)
  B.flagpole = function (C) { const o = C.s.o, h = o.h || 7.5; cyl(C, 0, 0, 0.07, 0, h, 8, 'trimW', { tag: 'flag.pole' }); cyl(C, 0, 0, 0.12, h, h + 0.22, 8, 'brass', { tag: 'flag.ball' });
    const fw = o.fw || 1.8, fh = o.fh || 0.9, zt = h - 0.1, droop = o.droop != null ? o.droop : 0.35, P = (u, v) => [0.08 + u * fw * (1 - droop * 0.4), -0.02 - u * 0.12, zt - v * fh - u * u * droop * 0.9];
    for (const [u0, u1, m] of [[0, 0.25, 'flagR'], [0.25, 0.75, 'trimW'], [0.75, 1, 'flagR']]) F(C, [P(u0, 1), P(u1, 1), P(u1, 0), P(u0, 0)], m, { tag: 'flag.cloth', b: 1 });
    const c = P(0.5, 0.5); F(C, [[c[0] - 0.09, c[1] - 0.012, c[2] - 0.1], [c[0] + 0.09, c[1] - 0.012, c[2] - 0.1], [c[0], c[1] - 0.012, c[2] + 0.14]], 'flagR', { tag: 'flag.leaf' });
    C.dims = { w: 2.2, d: 0.5, h: h + 0.3, floor: 0 }; };
  B.mailboxes = function (C) { for (const e of [-0.8, 0.8]) post(C, e, 0, 0.11, 0, 1.0, 'drift', 'mail.post'); box(C, -1.0, 1.0, -0.14, 0.14, 1.0, 1.06, 'drift', { tag: 'mail.plank', topTex: TEX.boardsE });
    [['galv', -0.62], ['navy', 0], ['barn', 0.62]].forEach(([m, e], i) => { box(C, e - 0.11, e + 0.11, -0.25, 0.22, 1.06, 1.2, m, { tag: 'mail.box' }); hcylN(C, e, -0.25, 0.22, 1.2, 0.11, m, 'mail.box');
      F(C, [[e - 0.09, -0.255, 1.08], [e + 0.09, -0.255, 1.08], [e + 0.09, -0.255, 1.27], [e - 0.09, -0.255, 1.27]], m, { tag: 'mail.door', b: 1 });
      box(C, e + 0.11, e + 0.13, -0.05 + (i === 1 ? 0 : 0.0), 0.0, 1.14, i === 1 ? 1.4 : 1.18, 'red', { tag: 'mail.flag' }); });
    C.st.push({ id: 'mail', verb: 'collect', at: [0, -0.25, 1.15], stand: [0, -0.9] }); C.dims = { w: 2, d: 0.5, h: 1.45 }; };
  /* a half round lying north and south on a box's top (a mailbox's lid) */
  function hcylN(C, e, n0, n1, z, r, mat, tag) { const k = 6, Q = []; for (let i = 0; i <= k; i++) { const a = i / k * Math.PI; Q.push([e + Math.cos(a) * r, z + Math.sin(a) * r]); }
    for (let i = 0; i < k; i++) F(C, [[Q[i][0], n0, Q[i][1]], [Q[i + 1][0], n0, Q[i + 1][1]], [Q[i + 1][0], n1, Q[i + 1][1]], [Q[i][0], n1, Q[i][1]]], mat, { tag, b: i < 2 ? -1 : i > 3 ? 0 : 1 });
    F(C, Q.map(p => [p[0], n0, p[1]]), mat, { tag }); }

  /* the fisherman's aluminium skiff on its trailer: the tongue north to the yard, the transom and its outboard to the camera */
  B.skiffTrailer = function (C) { const g = 'galv';
    for (const e of [-0.62, 0.62]) stick(C, [e, -2.5, 0.42], [e * 0.25, 2.3, 0.42], 0.09, g, { tag: 'trailer.rail' }); stick(C, [0, 1.6, 0.42], [0, 3.95, 0.5], 0.1, g, { tag: 'trailer.tongue' });
    for (const n of [-2.4, -0.9, 0.9]) stick(C, [-0.66, n, 0.42], [0.66, n, 0.42], 0.08, g, { tag: 'trailer.cross' }); stick(C, [-1.05, -0.9, 0.34], [1.05, -0.9, 0.34], 0.09, g, { tag: 'trailer.axle' });
    for (const e of [-1.05, 0.93]) { hcyl(C, e, e + 0.14, -0.9, 0.3, 0.3, 10, 'rubber', { tag: 'trailer.wheel', cap: 'galv' }); box(C, e - 0.03, e + 0.17, -1.3, -0.5, 0.62, 0.66, g, { tag: 'trailer.fender', b: 1 }); }
    post(C, 0, 2.55, 0.08, 0.45, 1.05, g, 'trailer.winch'); box(C, -0.09, 0.09, 2.4, 2.56, 0.95, 1.1, 'iron', { tag: 'trailer.winch' }); cyl(C, 0, 3.85, 0.05, 0.22, 0.5, 6, g, { tag: 'trailer.jack' }); box(C, -0.07, 0.07, 3.85, 4.0, 0.48, 0.58, 'iron', { tag: 'trailer.hitch' });
    for (const e of [-0.4, 0.4]) box(C, e - 0.06, e + 0.06, -2.3, 1.2, 0.46, 0.58, 'wood', { tag: 'trailer.bunk', top: 'cushion' });
    hull(C, [0, -0.25], 0.58, 4.9, 1.7, 0.56, [0, 1], 'alum', 'galv', { transom: true, thwarts: [0.3, 0.58], thwartMat: 'alum', rocker: 0.03, sheer: 0.05, tag: 'skiff.hull' });
    // the outboard on the transom, tilted up; a fuel tank and an anchor aft
    box(C, -0.13, 0.13, -2.92, -2.62, 1.12, 1.5, 'motor', { tag: 'skiff.outboard', top: 'motor' }); box(C, -0.05, 0.05, -2.98, -2.82, 0.6, 1.12, 'motor', { tag: 'skiff.outboard.leg' }); box(C, -0.1, 0.1, -3.05, -2.9, 0.5, 0.62, 'galv', { tag: 'skiff.outboard.prop' });
    stick(C, [0, -2.62, 1.4], [0.3, -2.25, 1.32], 0.04, 'motor', { tag: 'skiff.tiller' }); box(C, 0.3, 0.62, -2.3, -1.95, 0.72, 0.96, 'red', { tag: 'skiff.tank', top: 'red' });
    C.st.push({ id: 'hitch', verb: 'hitch', at: [0, 3.95, 0.55], stand: [0, 4.8] }, { id: 'skiff', verb: 'board', at: [0.9, 0, 1.19], stand: [1.6, 0] }); C.dims = { w: 2.3, d: 7.1, h: 1.75 }; };

  /* ==================================================================================================================================
     SHORE LANE'S PROPS =============================================================================================================== */
  /* a beach umbrella, two low chairs, a towel and a cooler, on the sand */
  B.beachSet = function (C) { umbrella(C, 0, 0.2, 0, 1.25, 2.1, 'red', 'trimW');
    for (const [e, m] of [[-0.75, 'skyB'], [0.75, 'yel']]) { const L = at(e, -0.35, 'S'); lbox(C, L, -0.26, 0.26, -0.18, 0.3, 0.2, 0.25, m, { tag: 'beach.chair', topB: 1 }); lbox(C, L, -0.26, 0.26, -0.26, -0.18, 0.2, 0.78, m, { tag: 'beach.chair' });
      for (const x of [-0.28, 0.24]) { lbox(C, L, x, x + 0.04, -0.26, 0.32, 0.36, 0.4, 'trimW', { tag: 'beach.chair' }); lbox(C, L, x, x + 0.04, 0.26, 0.31, 0, 0.36, 'trimW', { tag: 'beach.chair' }); lbox(C, L, x, x + 0.04, -0.26, -0.21, 0, 0.36, 'trimW', { tag: 'beach.chair' }); } }
    flat(C, 1.35, 2.1, -1.5, 0.1, 0.02, 'towel', { tag: 'beach.towel', tex: (u, v) => md(v, 0.34) < 0.12 ? 1 : 0 }); box(C, -1.75, -1.2, -0.2, 0.18, 0, 0.34, 'skyB', { tag: 'beach.cooler' }); box(C, -1.77, -1.18, -0.22, 0.2, 0.34, 0.42, 'trimW', { tag: 'beach.cooler', topB: 1 });
    cyl(C, 1.15, -0.9, 0.15, 0, 0.26, 8, 'red', { tag: 'beach.bucket', top: 'sandB' }); C.st.push({ id: 'chairs', verb: 'sit', at: [0, -0.35, 0.25], stand: [0, -1.1] }); C.dims = { w: 4, d: 2.6, h: 2.1 }; };

  /* driftwood logs round the beach fire (the fire ring stands on the same point): three seats and the ring left open to the sea */
  B.driftLogs = function (C) { const m = 'drift', lg = (a, b, r) => { bar(C, a, b, r, r * 0.88, 8, m, { tag: 'drift.log', tex: TEX.bark, capA: 'sandB', capB: 'sandB' }); };
    lg([-1.5, 2.0, 0.24], [1.3, 2.25, 0.22], 0.24); lg([-2.35, 1.2, 0.2], [-2.05, -1.3, 0.2], 0.2); lg([2.1, 1.3, 0.22], [2.45, -1.0, 0.2], 0.22);
    stick(C, [1.35, 2.3, 0.3], [1.75, 2.6, 0.75], 0.07, m, { tag: 'drift.branch' }); stick(C, [-2.1, -1.3, 0.25], [-1.75, -1.7, 0.5], 0.06, m, { tag: 'drift.branch' });
    bar(C, [-0.9, -2.3, 0.1], [0.4, -2.45, 0.1], 0.1, 0.07, 6, m, { tag: 'drift.log' });
    for (const [id, e, n] of [['logN', 0, 2.1], ['logW', -2.2, 0], ['logE', 2.3, 0.1]]) C.st.push({ id, verb: 'sit', at: [e, n, 0.45], stand: [e * 0.72, n * 0.72] }); C.dims = { w: 5.1, d: 5.2, h: 0.8 }; };

  /* a white picket fence along the lane, a gate in it (o.gate [s0, s1] from its west end), roses over it */
  B.picketFence = function (C) { const o = C.s.o, len = o.len || 8, e0 = -len / 2, gate = o.gate || null, m = 'trimW', h = 0.95;
    const runs = gate ? [[0, gate[0]], [gate[1], len]] : [[0, len]];
    for (const [s0, s1] of runs) { if (s1 - s0 < 0.1) continue; const np = Math.max(1, Math.round((s1 - s0) / 2.4));
      for (let k = 0; k <= np; k++) { const e = e0 + s0 + (s1 - s0) * k / np; post(C, e, 0.06, 0.1, 0, h + 0.1, m, 'fence.post'); box(C, e - 0.07, e + 0.07, -0.01, 0.13, h + 0.1, h + 0.15, m, { tag: 'fence.postCap', b: 1 }); }
      for (const z of [0.25, 0.72]) box(C, e0 + s0, e0 + s1, 0.02, 0.06, z, z + 0.08, m, { tag: 'fence.rail' });
      const n = Math.max(1, Math.round((s1 - s0) / 0.16)); for (let k = 0; k < n; k++) { const e = e0 + s0 + (s1 - s0) * (k + 0.5) / n; box(C, e - 0.04, e + 0.04, 0, 0.02, 0.08, h - 0.06, m, { tag: 'fence.picket', noTop: true });
        F(C, [[e - 0.04, 0, h - 0.06], [e + 0.04, 0, h - 0.06], [e, 0, h + 0.02]], m, { tag: 'fence.picket' }); } }
    if (gate) { const g0 = e0 + gate[0], g1 = e0 + gate[1], n = Math.max(2, Math.round((g1 - g0) / 0.16)); for (const z of [0.25, 0.72]) box(C, g0 + 0.04, g1 - 0.04, -0.06, -0.02, z, z + 0.08, m, { tag: 'fence.gate' });
      for (let k = 0; k < n; k++) { const e = g0 + 0.04 + (g1 - g0 - 0.08) * (k + 0.5) / n, t = (k + 0.5) / n, zt = h + 0.16 * Math.sin(Math.PI * t); box(C, e - 0.04, e + 0.04, -0.08, -0.06, 0.1, zt, m, { tag: 'fence.gate' }); }
      box(C, g1 - 0.14, g1 - 0.08, -0.1, -0.08, 0.7, 0.76, 'iron', { tag: 'fence.latch' }); C.st.push({ id: 'gate', verb: 'open', at: [r2((g0 + g1) / 2), 0, 0], stand: [r2((g0 + g1) / 2), -0.9] }); }
    if (o.roses) for (const [s0, s1] of runs) for (let s = s0 + 1.1; s < s1 - 0.6; s += 2.9) { const e = e0 + s + (hsh(fl(s * 3), 2, 411) - 0.5) * 0.6, r = 0.42 + 0.14 * hsh(fl(s * 5), 3, 412); shrub(C, e, 0.5, 0, r, 'leaf', hsh(fl(s), 7, 413) > 0.45 ? 'pink' : 'red'); }
    C.dims = { w: r2(len), d: 0.9, h: 1.1 }; };

  /* a cedar bin shelter: slatted sides, a lid, two bins inside it */
  B.binShelter = function (C) { const m = 'cedarN'; box(C, -0.9, 0.9, 0.36, 0.44, 0.04, 1.15, m, { tag: 'bins.back', tex: TEX.boardsE }); for (const e of [-0.9, 0.82]) box(C, e, e + 0.08, -0.44, 0.44, 0.04, 1.1, m, { tag: 'bins.side', tex: TEX.boardsE });
    for (const [e, c] of [[-0.42, 'green'], [0.42, 'blueD']]) { box(C, e - 0.32, e + 0.32, -0.34, 0.3, 0.04, 0.98, c, { tag: 'bins.bin' }); box(C, e - 0.34, e + 0.34, -0.37, 0.32, 0.98, 1.04, c, { tag: 'bins.lid', b: 1 }); }
    F(C, [[-0.95, -0.48, 1.12], [0.95, -0.48, 1.12], [0.95, 0.48, 1.28], [-0.95, 0.48, 1.28]], m, { tag: 'bins.roof', tex: TEX.boardsN, uv: [[-0.95, 0], [0.95, 0], [0.95, 1], [-0.95, 1]] });
    for (const e of [-0.86, 0.86]) post(C, e, -0.4, 0.08, 0, 1.12, m, 'bins.post'); C.dims = { w: 1.8, d: 0.95, h: 1.28 }; };

  /* a birdbath: a stone bowl of water on a turned pedestal */
  B.birdbath = function (C) { cyl(C, 0, 0, 0.2, 0, 0.06, 10, 'stoneG', { tag: 'bath.base' }); cyl(C, 0, 0, 0.08, 0.06, 0.68, 8, 'stoneG', { tag: 'bath.stem', noTop: true }); cyl(C, 0, 0, 0.14, 0.62, 0.7, 8, 'stoneG', { tag: 'bath.neck' });
    cyl(C, 0, 0, 0.35, 0.7, 0.84, 12, 'stoneG', { tag: 'bath.bowl', top: 'stoneG', topB: 1 }); cyl(C, 0, 0, 0.29, 0.84, 0.845, 12, 'waterS', { tag: 'bath.water', top: 'waterS' }); C.dims = { w: 0.7, d: 0.7, h: 0.9 }; };

  /* a clothesline between two T posts: o.items 'oilskins' (a fisherman's jackets and bibs) or the wash */
  B.clothesline = function (C) { const o = C.s.o, len = o.len || 3.6, hw = len / 2, m = 'drift', zt = 1.95;
    for (const e of [-hw, hw]) { post(C, e, 0, 0.1, 0, zt + 0.1, m, 'line.post'); box(C, e - 0.05, e + 0.05, -0.55, 0.55, zt, zt + 0.08, m, { tag: 'line.arm' }); }
    for (const n of [-0.45, 0, 0.45]) stick(C, [-hw, n, zt + 0.02], [hw, n, zt + 0.02], 0.025, 'rope', { tag: 'line.rope' });
    const hang = (e0, e1, n, zb, mat, tex) => F(C, [[e0, n, zb], [e1, n, zb], [e1, n, zt], [e0, n, zt]], mat, { tag: 'line.wash', tex: tex || null, uv: tex ? [[e0, zb], [e1, zb], [e1, zt], [e0, zt]] : null });
    if (o.items === 'oilskins') { let e = -hw + 0.3; for (const [w, zb, mat] of [[0.62, 1.05, 'oilskin'], [0.5, 0.85, 'oilskin'], [0.62, 1.1, 'flyO'], [0.46, 0.9, 'oilskin']]) { if (e + w > hw - 0.2) break; hang(e, e + w, -0.45, zb, mat); F(C, [[e + w * 0.42, -0.452, zb], [e + w * 0.58, -0.452, zb], [e + w * 0.5, -0.452, zb + 0.45]], 'dark', { tag: 'line.wash', b: -1 }); e += w + 0.22; }
      hang(-hw + 0.5, -hw + 1.0, 0.45, 1.35, 'navy'); hang(hw - 1.3, hw - 0.5, 0.45, 1.5, 'drift'); }
    else { let e = -hw + 0.3, k = 0; const W = [[1.1, 1.0, 'trimW'], [0.5, 1.3, 'skyB', TEX.stripeT], [0.45, 1.25, 'pink'], [0.9, 1.1, 'butter'], [0.5, 1.35, 'trimW']]; while (e < hw - 0.6) { const [w, zb, mat, tex] = W[k++ % W.length]; if (e + w > hw - 0.2) break; hang(e, e + w, -0.45, zb, mat, tex); e += w + 0.18; }
      hang(-hw + 0.6, -hw + 1.6, 0.45, 1.0, 'trimW'); hang(hw - 1.4, hw - 0.6, 0.45, 1.3, 'towel'); }
    cyl(C, hw - 0.5, -0.9, 0.24, 0, 0.3, 9, 'cream', { tag: 'line.basket', top: 'trimW' }); C.st.push({ id: 'line', verb: 'hang', at: [0, -0.45, 1.6], stand: [0, -1.1] }); C.dims = { w: r2(len + 0.2), d: 1.2, h: 2.1 }; };

  /* the compost bin: slatted boards on four posts, open to the top, its lid leant against it */
  B.compost = function (C) { const m = 'drift'; for (const e of [-0.55, 0.55]) for (const n of [-0.5, 0.5]) post(C, e, n, 0.09, 0, 1.0, m, 'compost.post');
    for (let k = 0; k < 5; k++) { const z = 0.08 + k * 0.18; box(C, -0.55, 0.55, -0.52, -0.49, z, z + 0.13, m, { tag: 'compost.slat' }); box(C, -0.55, 0.55, 0.49, 0.52, z, z + 0.13, m, { tag: 'compost.slat' }); box(C, -0.57, -0.54, -0.5, 0.5, z, z + 0.13, m, { tag: 'compost.slat' }); box(C, 0.54, 0.57, -0.5, 0.5, z, z + 0.13, m, { tag: 'compost.slat' }); }
    box(C, -0.5, 0.5, -0.46, 0.46, 0.05, 0.78, 'soil', { tag: 'compost.heap', top: 'mulch', topTex: TEX.mulchT }); cyl(C, 0.15, 0.1, 0.2, 0.78, 0.86, 7, 'leaf', { tag: 'compost.greens', top: 'leaf' });
    stick(C, [-0.2, -0.1, 0.8], [-0.34, -0.3, 1.4], 0.04, 'wood', { tag: 'compost.fork' }); F(C, [[0.62, -0.5, 0], [0.62, 0.45, 0], [0.82, 0.45, 0.9], [0.82, -0.5, 0.9]], m, { tag: 'compost.lid', tex: TEX.boardsN, uv: [[0, 0], [0.95, 0], [0.95, 0.9], [0, 0.9]] });
    C.dims = { w: 1.2, d: 1.1, h: 1.4 }; };

  /* the fish-cleaning table: a plank top and its board, a splash back, a hose, a bucket under it */
  B.fishTable = function (C) { const m = 'drift'; for (const e of [-0.9, 0.9]) for (const n of [-0.36, 0.36]) post(C, e, n, 0.09, 0, 0.86, m, 'fishTable.leg');
    box(C, -1.0, 1.0, -0.45, 0.45, 0.86, 0.92, m, { tag: 'fishTable.top', topTex: TEX.boardsE }); box(C, -1.0, 1.0, 0.39, 0.45, 0.92, 1.3, m, { tag: 'fishTable.back', tex: TEX.boardsE }); box(C, -0.55, 0.25, -0.3, 0.2, 0.92, 0.95, 'trimW', { tag: 'fishTable.board', topB: 1 });
    box(C, -0.35, -0.05, -0.12, -0.02, 0.95, 0.99, 'alum', { tag: 'fishTable.fish', b: 1 }); box(C, 0.02, 0.2, -0.2, -0.17, 0.95, 0.965, 'steel', { tag: 'fishTable.knife', b: 1 });
    box(C, 0.45, 0.9, -0.3, 0.25, 0.92, 1.0, 'galv', { tag: 'fishTable.sink', top: 'dark' }); stick(C, [0.68, 0.36, 0.92], [0.68, 0.36, 1.22], 0.035, 'galv', { tag: 'fishTable.tap' }); stick(C, [0.68, 0.36, 1.22], [0.68, 0.12, 1.2], 0.035, 'galv', { tag: 'fishTable.tap' });
    box(C, -0.9, 0.9, -0.3, 0.3, 0.22, 0.26, m, { tag: 'fishTable.shelf' }); cyl(C, -0.4, -0.05, 0.16, 0.26, 0.56, 8, 'galv', { tag: 'fishTable.bucket', top: 'dark' }); cyl(C, -1.12, -0.25, 0.17, 0, 0.32, 8, 'cream', { tag: 'fishTable.bucket', top: 'prodR' });
    C.st.push({ id: 'clean', verb: 'clean', at: [0, -0.35, 0.9], stand: [0, -1] }); C.dims = { w: 2.2, d: 0.9, h: 1.3 }; };

  /* the kayak rack: two A frames, three boats on their sides, paddles stood against it */
  B.kayakRack = function (C) { const m = 'drift'; for (const e of [-1.2, 1.2]) { post(C, e, 0.1, 0.1, 0, 1.7, m, 'rack.post'); stick(C, [e, -0.5, 0], [e, 0.1, 1.2], 0.08, m, { tag: 'rack.brace' }); for (const z of [0.42, 0.98, 1.5]) box(C, e - 0.04, e + 0.04, -0.5, 0.1, z, z + 0.07, m, { tag: 'rack.arm' }); }
    [['yel', 0.49], ['red', 1.05], ['seaG', 1.57]].forEach(([c, z], i) => { const zz = z + 0.2; spindle(C, [-1.9, -0.2, zz], [1.9, -0.2, zz], 0.2, 0.3, c, { tag: 'rack.kayak', n: 10 }); cyl(C, 0.1 - i * 0.1, -0.41, 0.01, zz - 0.14, zz + 0.14, 4, 'dark', { tag: 'rack.kayak' });
      F(C, [[-0.35, -0.405, zz - 0.13], [0.35, -0.405, zz - 0.13], [0.3, -0.405, zz + 0.13], [-0.3, -0.405, zz + 0.13]], 'dark', { tag: 'rack.cockpit', b: -1 }); });
    for (const [e, c] of [[1.55, 'yel'], [1.72, 'trimW']]) { stick(C, [e, -0.55, 0], [e - 0.08, 0.05, 1.75], 0.035, 'iron', { tag: 'rack.paddle' }); box(C, e - 0.16, e - 0.0, 0.03, 0.07, 1.45, 1.75, c, { tag: 'rack.paddle' }); }
    C.st.push({ id: 'kayaks', verb: 'take', at: [0, -0.4, 0.8], stand: [0, -1.1] }); C.dims = { w: 3.9, d: 1.2, h: 1.75 }; };

  /* the potting bench: a slatted top and a shelf under it, a back with a shelf of pots, a bag of soil */
  B.pottingBench = function (C) { const m = 'cedarN'; for (const e of [-0.74, 0.74]) { post(C, e, -0.29, 0.07, 0, 0.88, m, 'bench.leg'); post(C, e, 0.29, 0.07, 0, 1.52, m, 'bench.leg'); }
    box(C, -0.8, 0.8, -0.35, 0.35, 0.88, 0.93, m, { tag: 'bench.top', topTex: TEX.boardsE }); box(C, -0.76, 0.76, -0.3, 0.3, 0.26, 0.3, m, { tag: 'bench.shelf' }); box(C, -0.8, 0.8, 0.14, 0.35, 1.46, 1.5, m, { tag: 'bench.shelf' }); box(C, -0.78, 0.78, 0.31, 0.35, 0.93, 1.46, m, { tag: 'bench.back', tex: TEX.slats });
    for (const [e, s, b] of [[-0.55, 0.5, 'pink'], [-0.2, 0.42, null], [0.5, 0.55, 'red']]) plant(C, e, 0.24, 1.5, s * 0.6, b); for (const [e, r] of [[-0.5, 0.1], [-0.25, 0.08], [0.0, 0.07]]) cyl(C, e, -0.05, r, 0.93, 0.93 + r * 1.5, 7, 'terra', { tag: 'bench.pot', top: 'soil' });
    box(C, 0.25, 0.7, -0.2, 0.15, 0.93, 1.02, 'cream', { tag: 'bench.tray', top: 'soil' }); box(C, -0.6, -0.1, -0.22, 0.2, 0.3, 0.52, 'prodBr', { tag: 'bench.soilBag' }); cyl(C, 0.35, 0, 0.14, 0.3, 0.56, 8, 'galv', { tag: 'bench.can', top: 'dark' });
    C.dims = { w: 1.6, d: 0.7, h: 1.55 }; };

  /* raised beds: o.n cedar boxes of soil in rows, greens and flowers, bean poles in one */
  B.raisedBeds = function (C) { const o = C.s.o, n = o.n || 2, sd = o.seed || 0, bw = 2.3, gap = 0.4, tot = n * bw + (n - 1) * gap;
    for (let k = 0; k < n; k++) { const e0 = -tot / 2 + k * (bw + gap), e1 = e0 + bw; for (const [a, b, c, d] of [[e0, e1, -0.55, -0.5], [e0, e1, 0.5, 0.55], [e0, e0 + 0.05, -0.5, 0.5], [e1 - 0.05, e1, -0.5, 0.5]]) box(C, a, b, c, d, 0, 0.36, 'cedarN', { tag: 'beds.board', tex: TEX.boardsE });
      flat(C, e0 + 0.05, e1 - 0.05, -0.5, 0.5, 0.3, 'soil', { tag: 'beds.soil', tex: TEX.soilRows }); const kind = (k + sd) % 3;
      for (let i = 0; i < 6; i++) for (let j = 0; j < 3; j++) { const e = e0 + 0.28 + i * 0.35, nn = -0.32 + j * 0.32, h = hsh(i + k * 9, j + sd * 5, 421);
        if (kind === 0) cyl(C, e, nn, 0.11, 0.3, 0.4 + 0.1 * h, 6, 'leaf', { tag: 'beds.greens', top: h > 0.6 ? 'boxw' : 'leaf', topB: h > 0.8 ? 1 : 0 });
        else if (kind === 1) { if (j === 1) continue; cyl(C, e, nn, 0.09, 0.3, 0.5 + 0.25 * h, 6, 'leaf', { tag: 'beds.flowers', top: ['pink', 'yel', 'red', 'hydB'][fl(h * 4)], topB: 1 }); }
        else if (j !== 1 && i % 2 === 0) { cyl(C, e, nn, 0.12, 0.3, 0.75 + 0.2 * h, 6, 'boxw', { tag: 'beds.tomato', top: h > 0.5 ? 'red' : 'leaf' }); stick(C, [e, nn, 0.3], [e, nn, 1.25], 0.03, 'wood', { tag: 'beds.stake' }); } }
      if (kind === 0 && n > 1) for (const e of [e0 + 0.5, e0 + 1.15, e0 + 1.8]) { stick(C, [e - 0.22, 0.2, 0.3], [e, 0.2, 1.7], 0.03, 'wood', { tag: 'beds.pole' }); stick(C, [e + 0.22, 0.2, 0.3], [e, 0.2, 1.7], 0.03, 'wood', { tag: 'beds.pole' }); cyl(C, e, 0.2, 0.13, 0.3, 1.1, 6, 'leaf', { tag: 'beds.beans', top: 'leaf' }); } }
    C.st.push({ id: 'beds', verb: 'tend', at: [0, -0.5, 0.36], stand: [0, -1.1] }); C.dims = { w: r2(tot), d: 1.1, h: 1.7 }; };

  /* a sand fence along the dune's foot: slats wired to posts, leaning where the sand has drifted */
  B.sandFence = function (C) { const o = C.s.o, len = o.len || 10, e0 = -len / 2, m = 'drift', np = Math.max(1, Math.round(len / 2.4));
    for (let k = 0; k <= np; k++) { const e = e0 + len * k / np; post(C, e, 0.03, 0.08, -0.05, 1.18 + 0.08 * hsh(k, 1, 431), m, 'sandFence.post'); }
    const n = Math.round(len / 0.11); for (let k = 0; k < n; k++) { const e = e0 + len * (k + 0.5) / n, h = hsh(k, 2, 432), lean = 0.06 * Math.sin(e * 0.9), zt = 1.0 + 0.08 * h, zb = 0.03 + 0.12 * clamp(Math.sin(e * 0.55) * 0.5 + 0.3, 0, 1); if (h < 0.035) continue;
      F(C, [[e - 0.022, 0, zb], [e + 0.022, 0, zb], [e + 0.022 + lean, 0, zt], [e - 0.022 + lean, 0, zt]], m, { tag: 'sandFence.slat', b: h > 0.8 ? 1 : h < 0.25 ? -1 : 0 }); }
    for (const z of [0.3, 0.82]) stick(C, [e0, 0.005, z], [e0 + len, 0.005, z], 0.022, 'iron', { tag: 'sandFence.wire' });
    C.dims = { w: r2(len), d: 0.4, h: 1.1 }; };

  /* lobster traps stacked o.cols by o.rows, wire on bent frames, their buoys and a coil of rope on top */
  B.trapStack = function (C) { const o = C.s.o, cols = o.cols || 3, rows = o.rows || 3, tw = 0.86, th = 0.38, td = 0.56, e0 = -cols * tw / 2;
    for (let r = 0; r < rows; r++) for (let c = 0; c < cols - (r === rows - 1 ? 1 : 0); c++) { const e = e0 + c * tw + (r === rows - 1 ? tw / 2 : 0) + 0.02, z = r * (th + 0.01), m = (c + r) % 3 === 0 ? 'wireY' : 'wireG';
      box(C, e, e + tw - 0.04, -td / 2, td / 2, z, z + th, m, { tag: 'trap.wire', tex: TEX.trapWire, topTex: TEX.trapWire }); for (const x of [e, e + tw - 0.07]) box(C, x, x + 0.03, -td / 2 - 0.005, td / 2 + 0.005, z, z + th + 0.005, 'wood', { tag: 'trap.runner' });
      cyl(C, e + tw * 0.3, -td / 2 - 0.005, 0.085, z + 0.14, z + 0.142, 7, 'dark', { tag: 'trap.head' }); box(C, e + tw * 0.56, e + tw * 0.86, -td / 2 - 0.006, -td / 2, z + 0.06, z + 0.3, 'conc', { tag: 'trap.brick', noN: true }); }
    const zt = rows * (th + 0.01) - 0.01, ec = e0 + (cols - 1) * tw / 2 + tw / 2; buoy(C, ec - 0.2, 0, zt, ['red', 'trimW', 'red']); buoy(C, ec + 0.05, 0.1, zt, ['yel', 'navy']); cyl(C, e0 + 0.3, 0, 0.19, zt - th - 0.01, zt - th + 0.07, 9, 'rope', { tag: 'trap.rope', top: 'rope' });
    C.st.push({ id: 'traps', verb: 'work', at: [0, -0.28, 0.6], stand: [0, -1.1] }); C.dims = { w: r2(cols * tw), d: td, h: r2(zt + 0.62) }; };

  /* the woodpile: split maple between two posts under a tin roof, the block and the axe beside it */
  B.woodpile = function (C) { const o = C.s.o, len = o.len || 2.6, hw = len / 2; for (const e of [-hw, hw]) for (const n of [-0.24, 0.24]) post(C, e, n, 0.09, 0, 1.45, 'drift', 'wood.post');
    box(C, -hw + 0.05, hw - 0.05, -0.26, 0.26, 0.06, 1.22, 'lumber', { tag: 'wood.stack', tex: TEX.endgrain, top: 'wood', topTex: TEX.boardsN, ef: { mat: 'wood', tex: TEX.boardsE }, wf: { mat: 'wood', tex: TEX.boardsE } });
    F(C, [[-hw - 0.2, -0.5, 1.4], [hw + 0.2, -0.5, 1.4], [hw + 0.2, 0.45, 1.65], [-hw - 0.2, 0.45, 1.65]], 'galv', { tag: 'wood.roof', tex: TEX.rib, uv: [[-hw, 0], [hw, 0], [hw, 1], [-hw, 1]] });
    cyl(C, hw + 0.6, -0.1, 0.22, 0, 0.42, 9, 'lumber', { tag: 'wood.block', top: 'lumber', topB: 1 }); stick(C, [hw + 0.62, -0.12, 0.42], [hw + 0.38, -0.3, 1.0], 0.04, 'wood', { tag: 'wood.axe' }); box(C, hw + 0.55, hw + 0.7, -0.15, -0.1, 0.42, 0.56, 'steel', { tag: 'wood.axe' });
    for (const [e, n, a] of [[hw + 0.3, -0.42, 0.3], [hw + 0.75, -0.5, -0.5], [-hw - 0.3, -0.36, 0.9]]) bar(C, [e, n, 0.07], [e + 0.36 * Math.cos(a), n + 0.36 * Math.sin(a), 0.07], 0.07, 0.07, 5, 'lumber', { tag: 'wood.split' });
    C.dims = { w: r2(len + 1.0), d: 1, h: 1.65 }; };

  /* ==================================================================================================================================
     THE CREEK'S PROPS ================================================================================================================ */
  /* a planted bed: mulch in a stone edge, o.mix 'hydrangea' or mixed shrubs */
  B.gardenBed = function (C) { const o = C.s.o, w = o.w || 1.8, d = o.d || 1.2, hw = w / 2, hd = d / 2, hy = o.mix === 'hydrangea';
    box(C, -hw, hw, -hd, hd, 0, 0.1, 'stoneW', { tag: 'bed.edge', tex: TEX.fieldstone, top: 'mulch', topTex: TEX.mulchT });
    const n = Math.max(2, Math.round(w / 0.8)); for (let k = 0; k < n; k++) { const e = -hw + w * (k + 0.5) / n, h = hsh(k, fl(w * 10), 441), r = Math.min(hd * 0.8, 0.34 + 0.12 * h); shrub(C, e, 0.05 * (h - 0.5), 0.1, r, 'leaf', hy ? (h > 0.5 ? 'hydB' : 'pink') : (h > 0.66 ? 'yel' : h > 0.33 ? 'pink' : null)); }
    for (let k = 0; k < n + 1; k++) { const e = -hw + 0.2 + (w - 0.4) * k / n; cyl(C, e, -hd + 0.2, 0.1, 0.1, 0.24, 6, 'leaf', { tag: 'bed.edging', top: k % 2 ? 'trimW' : 'leaf' }); }
    C.dims = { w: r2(w), d: r2(d), h: 1.0 }; };

  /* a clipped privet hedge, o.len long, o.h high, o.d deep */
  B.hedge = function (C) { const o = C.s.o, len = o.len || 6, h = o.h || 1.5, d = o.d || 0.9, hw = len / 2, hd = d / 2, m = 'privet';
    box(C, -hw, hw, -hd, hd, 0.12, h - 0.14, m, { tag: 'hedge', tex: TEX.privetT, noTop: true }); box(C, -hw + 0.07, hw - 0.07, -hd + 0.07, hd - 0.07, h - 0.14, h, m, { tag: 'hedge.top', tex: TEX.privetT, topTex: TEX.privetT, topB: 1 });
    box(C, -hw + 0.1, hw - 0.1, -hd + 0.1, hd - 0.1, 0, 0.12, 'mulch', { tag: 'hedge.foot', b: -1 }); C.dims = { w: r2(len), d: r2(d), h: r2(h) }; };

  /* a lantern post at a gate or a walk: a black post, a four-sided lantern, lit from dusk to dawn */
  B.lampPost = function (C) { const h = C.s.o.h || 2.3; cyl(C, 0, 0, 0.11, 0, 0.3, 8, 'iron', { tag: 'lamp.base' }); cyl(C, 0, 0, 0.05, 0.3, h, 6, 'iron', { tag: 'lamp.post', noTop: true }); box(C, -0.2, 0.2, -0.03, 0.03, h - 0.3, h - 0.25, 'iron', { tag: 'lamp.arm' });
    box(C, -0.12, 0.12, -0.12, 0.12, h, h + 0.05, 'iron', { tag: 'lamp.seat' }); box(C, -0.1, 0.1, -0.1, 0.1, h + 0.05, h + 0.32, 'cream', { tag: 'lamp.glass', em: 'glow:cream' }); for (const e of [-0.1, 0.08]) for (const n of [-0.1, 0.08]) box(C, e, e + 0.02, n, n + 0.02, h + 0.05, h + 0.32, 'iron', { tag: 'lamp.cage' });
    F(C, [[-0.16, -0.16, h + 0.32], [0.16, -0.16, h + 0.32], [0, 0, h + 0.5]], 'iron', { tag: 'lamp.cap' }); F(C, [[0.16, -0.16, h + 0.32], [0.16, 0.16, h + 0.32], [0, 0, h + 0.5]], 'iron', { tag: 'lamp.cap' }); F(C, [[-0.16, 0.16, h + 0.32], [-0.16, -0.16, h + 0.32], [0, 0, h + 0.5]], 'iron', { tag: 'lamp.cap' }); F(C, [[0.16, 0.16, h + 0.32], [-0.16, 0.16, h + 0.32], [0, 0, h + 0.5]], 'iron', { tag: 'lamp.cap' });
    lamp(C, 0, 0, h + 0.18, '#ffc774', 0.8, 6.5); C.light = [0, 0, r2(h + 0.18)]; C.dims = { w: 0.4, d: 0.4, h: r2(h + 0.5) }; };

  /* a mailbox at a drive: o.style 'stone' (a box set in a granite pier) or a box on a post */
  B.mailbox = function (C) { const o = C.s.o;
    if (o.style === 'stone') { box(C, -0.3, 0.3, -0.28, 0.28, 0, 1.25, 'stoneG', { tag: 'mail.pier', tex: TEX.granite }); box(C, -0.36, 0.36, -0.34, 0.34, 1.25, 1.35, 'stoneG', { tag: 'mail.cap', topB: 1 });
      F(C, [[-0.14, -0.285, 0.82], [0.14, -0.285, 0.82], [0.14, -0.285, 1.08], [-0.14, -0.285, 1.08]], 'iron', { tag: 'mail.door' }); F(C, [[-0.1, -0.29, 0.93], [0.1, -0.29, 0.93], [0.1, -0.29, 0.97], [-0.1, -0.29, 0.97]], 'brass', { tag: 'mail.slot' }); C.dims = { w: 0.72, d: 0.68, h: 1.35 }; }
    else { post(C, 0, 0, 0.1, 0, 1.05, 'trimW', 'mail.post'); stick(C, [0, -0.25, 0.85], [0, 0, 0.6], 0.06, 'trimW', { tag: 'mail.brace' }); box(C, -0.11, 0.11, -0.3, 0.2, 1.05, 1.19, o.m || 'iron', { tag: 'mail.box' }); hcylN(C, 0, -0.3, 0.2, 1.19, 0.11, o.m || 'iron', 'mail.box'); box(C, 0.11, 0.13, -0.05, 0, 1.13, 1.38, 'red', { tag: 'mail.flag' }); C.dims = { w: 0.3, d: 0.5, h: 1.4 }; }
    C.st.push({ id: 'mail', verb: 'collect', at: [0, -0.3, 1.0], stand: [0, -0.9] }); };

  /* a canoe drawn up on the shore, on her side a little, her paddle across the thwarts */
  B.canoe = function (C) { const m = C.s.o.m || 'seaG'; hull(C, [0, 0], 0.02, 4.8, 0.9, 0.36, [1, 0], m, 'cedarN', { thwarts: [0.28, 0.5, 0.72], rocker: 0.06, sheer: 0.16, gunwale: 'wood', n: 12, tag: 'canoe.hull' });
    stick(C, [-0.9, -0.1, 0.3], [0.5, 0.15, 0.3], 0.035, 'wood', { tag: 'canoe.paddle' }); box(C, 0.5, 0.86, 0.08, 0.26, 0.28, 0.31, 'wood', { tag: 'canoe.paddle' }); C.st.push({ id: 'canoe', verb: 'launch', at: [0, -0.45, 0.2], stand: [0, -1.1] }); C.dims = { w: 4.8, d: 0.9, h: 0.6 }; };

  /* a skiff on her stands in the yard, o.len long: cedar strip, one side in its first coat of o.m */
  B.boatCradle = function (C) { const o = C.s.o, len = o.len || 5.2, m = o.m || 'red', z = 0.62; for (const e of [-len * 0.28, len * 0.22]) { box(C, e - 0.06, e + 0.06, -0.85, 0.85, 0, 0.1, 'drift', { tag: 'cradle.sill' }); for (const s of [-1, 1]) { stick(C, [e, s * 0.8, 0.05], [e, s * 0.42, z + 0.16], 0.09, 'drift', { tag: 'cradle.leg' }); box(C, e - 0.1, e + 0.1, s * 0.42 - 0.08, s * 0.42 + 0.08, z + 0.1, z + 0.2, 'drift', { tag: 'cradle.pad' }); } post(C, e, 0, 0.12, 0, z, 'drift', 'cradle.block'); }
    const S = hull(C, [0, 0], z, len, 1.6, 0.6, [1, 0], 'cedarN', 'cedarN', { transom: true, thwarts: [0.34, 0.62], rocker: 0.05, sheer: 0.14, gunwale: 'wood', bottom: m, transomMat: 'cedarN', n: 12, tag: 'cradle.hull' });
    // the first coat: the near (south) topside painted as far as he has got, the paint and the brush on a sawhorse
    for (let i = 0; i < 7; i++) F(C, [S[i].out[0], S[i].out[1], S[i + 1].out[1], S[i + 1].out[0]].map(p => [p[0], p[1] - 0.006, p[2]]), m, { tag: 'cradle.paint' });
    box(C, -0.5, 0.5, -1.45, -1.3, 0.62, 0.68, 'drift', { tag: 'cradle.horse' }); for (const e of [-0.42, 0.42]) { stick(C, [e, -1.5, 0], [e, -1.38, 0.62], 0.05, 'drift', { tag: 'cradle.horse' }); stick(C, [e, -1.24, 0], [e, -1.38, 0.62], 0.05, 'drift', { tag: 'cradle.horse' }); }
    cyl(C, -0.2, -1.38, 0.09, 0.68, 0.86, 7, 'galv', { tag: 'cradle.paintCan', top: m }); box(C, 0.05, 0.3, -1.4, -1.36, 0.68, 0.71, 'wood', { tag: 'cradle.brush' });
    C.st.push({ id: 'boat', verb: 'work', at: [0, -0.8, 0.9], stand: [0, -1.9] }); C.dims = { w: r2(len), d: 2.4, h: 1.45 }; };

  Object.assign(K, {
    saltbox: { label: 'The fisherman’s place: a saltbox on Shore Lane', foot: [-8.85, 5.1, -6.45, 3.95] }, summerCottage: { label: 'The summer cottage on Shore Lane', foot: [-4.75, 5.25, -8.15, 4.6] },
    gardenCape: { label: 'The gardeners’ Cape on Shore Lane', foot: [-4.95, 8.1, -6.45, 3.95] }, gardenShed: { label: 'The garden shed', foot: [-1.35, 1.35, -1, 1] },
    beachStairs: { label: 'Stairs up the dune’s face', foot: [-0.75, 0.75, -1.25, 6.5] }, mailboxes: { label: 'Shore Lane’s three mailboxes', foot: [-1, 1, -0.3, 0.3] }, skiffTrailer: { label: 'A skiff on its trailer', foot: [-1.15, 1.15, -3.1, 4.05] },
    beachSet: { label: 'Beach umbrella, chairs, a towel and a cooler', foot: [-1.8, 2.1, -1.5, 1.45] }, driftLogs: { label: 'Driftwood logs round the fire', foot: [-2.6, 2.7, -2.6, 2.6] }, picketFence: { label: 'A picket fence and its gate', foot: [-15, 15, -0.2, 1] },
    binShelter: { label: 'A bin shelter', foot: [-0.9, 0.9, -0.48, 0.48] }, birdbath: { label: 'A birdbath', foot: [-0.36, 0.36, -0.36, 0.36] }, clothesline: { label: 'A clothesline', foot: [-2.2, 2.2, -0.65, 0.65] },
    compost: { label: 'The compost bin', foot: [-0.6, 0.85, -0.55, 0.55] }, fishTable: { label: 'The fish-cleaning table', foot: [-1.3, 1, -0.45, 0.45] }, kayakRack: { label: 'The kayak rack', foot: [-1.95, 1.95, -0.6, 0.6] },
    pottingBench: { label: 'The potting bench', foot: [-0.8, 0.8, -0.35, 0.35] }, raisedBeds: { label: 'Raised beds', foot: [-2.7, 2.7, -0.6, 0.6] }, sandFence: { label: 'Sand fence along the dune’s foot', foot: [-11, 11, -0.3, 0.3] },
    trapStack: { label: 'Lobster traps, stacked', foot: [-1.3, 1.3, -0.35, 0.35] }, woodpile: { label: 'The woodpile', foot: [-1.75, 2.1, -0.55, 0.5] },
    gardenBed: { label: 'A planted bed', foot: [-1.5, 1.5, -1, 1] }, hedge: { label: 'A clipped privet hedge', foot: [-10, 10, -0.5, 0.5] }, lampPost: { label: 'A lantern post', foot: [-0.2, 0.2, -0.2, 0.2] },
    mailbox: { label: 'A mailbox', foot: [-0.36, 0.36, -0.34, 0.34] }, canoe: { label: 'A canoe on the shore', foot: [-2.4, 2.4, -0.5, 0.5] }, boatCradle: { label: 'A skiff on her stands', foot: [-2.7, 2.7, -1.5, 0.9] },
  });
  const KINDS = { houses: ['saltbox', 'summerCottage', 'gardenCape', 'gardenShed'], structures: ['beachStairs', 'mailboxes', 'skiffTrailer'],
    laneProps: ['beachSet', 'driftLogs', 'picketFence', 'binShelter', 'birdbath', 'clothesline', 'compost', 'fishTable', 'kayakRack', 'pottingBench', 'raisedBeds', 'sandFence', 'trapStack', 'woodpile'],
    creekProps: ['gardenBed', 'hedge', 'lampPost', 'mailbox', 'canoe', 'boatCradle'] };
  root.NmcShorePieces = { revision: '0.1 (the shore kit, 12-04)', kinds: [].concat(KINDS.houses, KINDS.structures, KINDS.laneProps, KINDS.creekProps), groups: KINDS, residences: ['saltbox', 'summerCottage', 'gardenCape'], lib: { bar, spindle, hull, house, gradeOf } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
