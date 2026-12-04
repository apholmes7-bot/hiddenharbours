/* NINE MILE CREEK, STREET AND SHORE PIECES: THE SHARED PARTS (globalThis.NmcStreetShore).
   Load after plaza-stores/nmcStores.js. The pieces of this kit (vehicles.js, boats.js, bluff.js) are kinds on NmcStores' builder, drawn in
   plan metres (e east, n north, z up; the show face south, toward the camera at dir 4) through its fixed camera (orthographic, 40 deg,
   32 px = 1 m) and CoastalPass.light. No dither, no keyline, no texture finer than a pixel: every face is one material, lit flat.
   This file holds the ramps they share and the builders NmcStores.lib lacks: a cylinder lying along e, a convex polygon clipped to a
   level (a boat's waterline), and a slab of rock with a ragged plan. Nothing here edits NmcStores: ramps and kinds are added to its
   tables at run time. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('parts.js: load plaza-stores/nmcStores.js first');
  const { F, hsh } = NS.lib;
  // ---- ramps, dark to light. Every name starts ss (street and shore) so no delivered ramp is replaced ------------------------------
  Object.assign(NS.RAMP, {
    // vehicle paint
    ssRed: ['#3c1013', '#561a1c', '#702526', '#8b3230', '#a3413b', '#b9554a'], ssSilver: ['#4c5257', '#62696e', '#7a8186', '#939a9e', '#abb1b4', '#c3c8ca'],
    ssWhite: ['#757b7c', '#8f9596', '#a9afae', '#c1c6c4', '#d6dad7', '#e7eae6'], ssForest: ['#16281e', '#1e3628', '#284633', '#33573f', '#40694c', '#4f7c5b'],
    ssNavy: ['#141d2c', '#1b273a', '#24334a', '#2f405c', '#3c4f6f', '#4c6083'], ssBlue: ['#1a3550', '#224262', '#2c5276', '#38638b', '#4675a0', '#5788b3'],
    ssTeal: ['#1d3c3e', '#264c4e', '#305d5f', '#3b6f70', '#488282', '#579595'], ssTan: ['#5a4a35', '#706047', '#87765a', '#9e8c6d', '#b3a181', '#c6b595'], ssCopper: ['#4a2614', '#5f321b', '#764024', '#8d4f2e', '#a3603a', '#b67349'],
    ssGlass: ['#202c33', '#2a3840', '#35454d', '#41535b', '#4f626a', '#5f737a'], ssTrim: ['#25292c', '#2e3337', '#383e42', '#43494e', '#4f565b', '#5c6368'],
    ssChrome: ['#53585c', '#686d71', '#7f8488', '#969b9e', '#adb1b3', '#c3c6c8'], ssTyre: ['#1e2022', '#24272a', '#2b2e31', '#33363a', '#3c3f43', '#46494d'],
    ssLamp: ['#8c8a7c', '#a6a493', '#bfbca9', '#d4d1bd', '#e5e2cf', '#f2efdf'], ssTail: ['#4a0e10', '#651517', '#811d1e', '#9c2726', '#b23530', '#c4473e'],
    ssAmber: ['#6a4210', '#865516', '#a2691e', '#bb7e29', '#d09538', '#e0ab4c'], ssLiner: ['#232527', '#2a2d30', '#323538', '#3b3e42', '#44484c', '#4e5256'],
    ssPlate: ['#8f8e83', '#a6a59a', '#bcbbb0', '#d0cfc4', '#e0dfd5', '#edece3'],
    // boats: the town dory's own (doryIsoRig.js 'pine-tar'), a dory buff and green, a grey punt, an aluminium skiff, a white work skiff
    ssPineTar: ['#33271b', '#473627', '#5e4630', '#6b4f35', '#8a6a48', '#9a7853'], ssOak: ['#4b3925', '#675030', '#846940', '#a18453', '#b99b67', '#ccb17d'],
    ssTar: ['#281f16', '#34281c', '#413223', '#4e3d2b', '#5b4832', '#68533a'], ssPine: ['#4f4130', '#665540', '#7d6950', '#937d60', '#a89172', '#b9a384'],
    ssBuff: ['#5f4b22', '#7e652c', '#9d8038', '#ba9b48', '#d0b35e', '#e0c779'], ssDoryGreen: ['#12261a', '#183524', '#20472f', '#2b5b3c', '#39714c', '#4c8760'],
    ssBuffIn: ['#4f4124', '#64532e', '#7a663a', '#8f7947', '#a28b56', '#b39d67'], ssPuntGrey: ['#3b4448', '#4c565b', '#5f6a6f', '#737e83', '#889397', '#9ea8ab'],
    ssBottomRed: ['#3e1610', '#5a2218', '#7a3022', '#96402c', '#a8452f', '#bd5d45'], ssAlu: ['#5a6064', '#71777b', '#8a9094', '#a3a9ac', '#bbc0c2', '#d1d5d6'],
    ssAluIn: ['#4a5054', '#5d6367', '#72787c', '#878d90', '#9ca1a4', '#b0b5b7'], ssGlassFibre: ['#7a8180', '#949a99', '#adb3b1', '#c4c9c6', '#d8dcd8', '#e8ebe7'],
    ssStripe: ['#13304a', '#1a3e5e', '#234e73', '#2e5f88', '#3c719c', '#4d84ae'], ssNonSkid: ['#6f716b', '#83857e', '#979991', '#aaaca4', '#bcbdb5', '#cccdc5'],
    ssOutboard: ['#2a2d30', '#34383b', '#3f4347', '#4b5054', '#585d61', '#666b6f'], ssGalv: ['#5b6062', '#71777a', '#888e91', '#a0a5a7', '#b6babc', '#cbcecf'],
    ssTimber: ['#3a2c1e', '#4b3a28', '#5d4933', '#6f593f', '#82694c', '#94795a'], ssRope: ['#6f6040', '#7f6f4b', '#8d7b53', '#a99567', '#c3af7f', '#d7c699'],
    ssGravel: ['#4e4a44', '#5f5a53', '#716b63', '#837c73', '#958e84', '#a69f95'],
    // the bluff: red sandstone in the shore rock sheets' sandstone tones (Shore/RockPx/*_sandstone), its weathered top, the dark rock
    // behind its cracks, the turf on its lip and the turf's edge (light, so turf and rock part by tone with no dark line)
    ssSand: ['#46322b', '#533931', '#714332', '#895a41', '#a6583b', '#b06542'], ssSandTop: ['#784a3a', '#895a41', '#a6583b', '#b06542', '#c07f58', '#c98c64'],
    ssSandDeep: ['#2b2524', '#352d2b', '#3c3431', '#46322b', '#533931', '#5f473c'], ssTurf: ['#46553a', '#4c5a3c', '#52603e', '#5a663f', '#636d42', '#6c7446'],
    ssTurfSide: ['#66733f', '#6c7446', '#727a4a', '#7a8250', '#828a56', '#8a925c'],
  });

  /* a cylinder lying along e from e0 to e1, its axis at (n, z), radius r, k sides; o.cap paints the end discs, o.hub a disc on the outer end */
  function hcyl(C, e0, e1, n, z, r, k, mat, o) { o = o || {}; const Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q.push([n + Math.cos(a) * r, z + Math.sin(a) * r]); }
    for (let i = 0; i < k; i++) { const a = Q[i], b = Q[(i + 1) % k]; F(C, [[e0, a[0], a[1]], [e1, a[0], a[1]], [e1, b[0], b[1]], [e0, b[0], b[1]]], mat, { tag: o.tag }); }
    F(C, Q.map(q => [e0, q[0], q[1]]), o.cap || mat, { tag: o.tag }); F(C, Q.map(q => [e1, q[0], q[1]]).reverse(), o.cap || mat, { tag: o.tag });
    if (o.hub) { const eo = o.outer > 0 ? e1 + 0.006 : e0 - 0.006, hr = r * (o.hubR || 0.58); F(C, Q.map(q => [eo, n + (q[0] - n) * hr / r, z + (q[1] - z) * hr / r]), o.hub, { tag: o.tag }); } }
  /* a convex polygon of [e, n, z] points kept where z >= lo (Sutherland-Hodgman against one level); null when nothing is left */
  function clipZ(pts, lo) { const out = [];
    for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length], ia = a[2] >= lo, ib = b[2] >= lo;
      if (ia) out.push(a); if (ia !== ib) { const t = (lo - a[2]) / (b[2] - a[2]); out.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, lo]); } }
    return out.length >= 3 ? out : null; }
  /* F through a clip: a face drawn only above `lo` (C.clip, when set) */
  function FC(C, pts, mat, o) { if (C.clip == null) return F(C, pts, mat, o); const q = clipZ(pts, C.clip); return q ? F(C, q, mat, o) : null; }
  /* a ragged slab: an irregular prism, its corners round a rounded rectangle jittered by seed, its top level, its sides vertical.
     plan: [e0, e1, n0, n1]; z0..z1; mat the sides, top the top; o.k corners per side, o.jit the jitter in metres */
  function slab(C, plan, z0, z1, mat, top, seed, o) { o = o || {}; const [e0, e1, n0, n1] = plan, k = o.k || 3, jit = o.jit == null ? 0.12 : o.jit, P = [];
    const edge = (ax, ay, bx, by, s) => { for (let i = 0; i < k; i++) { const t = i / k, j = (hsh(seed, s * 13 + i, 7) - 0.5) * 2 * jit; const x = ax + (bx - ax) * t, y = ay + (by - ay) * t;
      const nx = by - ay, ny = -(bx - ax), m = Math.hypot(nx, ny) || 1; P.push([x + nx / m * j * (i ? 1 : 0.4), y + ny / m * j * (i ? 1 : 0.4)]); } };
    edge(e0, n0, e1, n0, 0); edge(e1, n0, e1, n1, 1); edge(e1, n1, e0, n1, 2); edge(e0, n1, e0, n0, 3);
    const H = convex(P);
    F(C, H.map(p => [p[0], p[1], z1]), top || mat, { tag: o.tag ? o.tag + '.top' : 'slab.top' });
    for (let i = 0; i < H.length; i++) { const a = H[i], b = H[(i + 1) % H.length]; F(C, [[a[0], a[1], z0], [b[0], b[1], z0], [b[0], b[1], z1], [a[0], a[1], z1]], mat, { tag: o.tag || 'slab' }); }
    return H; }
  /* the convex hull of plan points (monotone chain), counterclockwise */
  function convex(P) { const p = P.slice().sort((a, b) => a[0] - b[0] || a[1] - b[1]), cr = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]);
    const lo = [], hi = []; for (const q of p) { while (lo.length >= 2 && cr(lo[lo.length - 2], lo[lo.length - 1], q) <= 0) lo.pop(); lo.push(q); }
    for (let i = p.length - 1; i >= 0; i--) { const q = p[i]; while (hi.length >= 2 && cr(hi[hi.length - 2], hi[hi.length - 1], q) <= 0) hi.pop(); hi.push(q); }
    return lo.slice(0, -1).concat(hi.slice(0, -1)); }
  root.NmcStreetShore = { revision: '1.0 (2026-12-04)', lib: { hcyl, clipZ, FC, slab, convex } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
