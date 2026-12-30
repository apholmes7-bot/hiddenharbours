/* NINE MILE CREEK, WORK VEHICLES (REFERENCE): THE SHARED PARTS (globalThis.NmcWorkVehicles).
   Load after plaza-stores/nmcStores.js. The bodies of this kit (vehicles.js, work.js) are kinds on NmcStores' builder, drawn in plan
   metres (e east, n north, z up; the nose or show face south, toward the camera at dir 4) through its fixed camera (orthographic,
   40 deg, 32 px = 1 m) and CoastalPass.light. No dither, no keyline, no texture finer than a pixel: every face is one material.
   The ramps named ss... are copied unchanged from the street and shore pieces kit (the parked vehicle reference), so the two data files
   name the same colours the same way; the ramps named wv... are new here. Nothing here edits NmcStores: ramps and kinds are added to
   its tables at run time. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('parts.js: load plaza-stores/nmcStores.js first');
  const { F } = NS.lib;
  // ---- ramps, dark to light ---------------------------------------------------------------------------------------------------------
  Object.assign(NS.RAMP, {
    // vehicle paint, as the street and shore kit has them
    ssWhite: ['#757b7c', '#8f9596', '#a9afae', '#c1c6c4', '#d6dad7', '#e7eae6'], ssForest: ['#16281e', '#1e3628', '#284633', '#33573f', '#40694c', '#4f7c5b'],
    ssTeal: ['#1d3c3e', '#264c4e', '#305d5f', '#3b6f70', '#488282', '#579595'], ssRed: ['#3c1013', '#561a1c', '#702526', '#8b3230', '#a3413b', '#b9554a'],
    ssGlass: ['#202c33', '#2a3840', '#35454d', '#41535b', '#4f626a', '#5f737a'], ssTrim: ['#25292c', '#2e3337', '#383e42', '#43494e', '#4f565b', '#5c6368'],
    ssChrome: ['#53585c', '#686d71', '#7f8488', '#969b9e', '#adb1b3', '#c3c6c8'], ssTyre: ['#1e2022', '#24272a', '#2b2e31', '#33363a', '#3c3f43', '#46494d'],
    ssLamp: ['#8c8a7c', '#a6a493', '#bfbca9', '#d4d1bd', '#e5e2cf', '#f2efdf'], ssTail: ['#4a0e10', '#651517', '#811d1e', '#9c2726', '#b23530', '#c4473e'],
    ssAmber: ['#6a4210', '#865516', '#a2691e', '#bb7e29', '#d09538', '#e0ab4c'], ssPlate: ['#8f8e83', '#a6a59a', '#bcbbb0', '#d0cfc4', '#e0dfd5', '#edece3'],
    ssGalv: ['#5b6062', '#71777a', '#888e91', '#a0a5a7', '#b6babc', '#cbcecf'], ssPine: ['#4f4130', '#665540', '#7d6950', '#937d60', '#a89172', '#b9a384'],
    // new here: a 1990s maroon, a tractor orange, a forklift yellow, a vinyl seat, a light wheel rim, steel forks, weathered pallet wood
    wvMaroon: ['#2e0f16', '#42161f', '#561e29', '#6b2734', '#80323f', '#953f4c'], wvOrange: ['#5a2a0a', '#7a390d', '#9a4a12', '#b85d18', '#d07224', '#e08a38'],
    wvYellow: ['#6b400c', '#8c5a10', '#ab7616', '#c8921e', '#ddac2a', '#ecc33e'], wvSeat: ['#1b1d1f', '#222527', '#2a2d30', '#33373a', '#3d4144', '#484c4f'],
    wvRim: ['#6e706a', '#85877f', '#9b9d95', '#b0b2aa', '#c3c5bd', '#d3d5cd'], wvSteel: ['#2c2f31', '#363a3c', '#414548', '#4d5255', '#5a5f62', '#686d70'],
    wvWeathered: ['#4a4842', '#5d5a53', '#706c64', '#837f76', '#969188', '#a8a39a'],
  });

  /* a cylinder lying along e from e0 to e1, its axis at (n, z), radius r, k sides; o.cap paints the end discs, o.hub a disc on the outer end */
  function hcyl(C, e0, e1, n, z, r, k, mat, o) { o = o || {}; const Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q.push([n + Math.cos(a) * r, z + Math.sin(a) * r]); }
    for (let i = 0; i < k; i++) { const a = Q[i], b = Q[(i + 1) % k]; F(C, [[e0, a[0], a[1]], [e1, a[0], a[1]], [e1, b[0], b[1]], [e0, b[0], b[1]]], mat, { tag: o.tag }); }
    F(C, Q.map(q => [e0, q[0], q[1]]), o.cap || mat, { tag: o.tag }); F(C, Q.map(q => [e1, q[0], q[1]]).reverse(), o.cap || mat, { tag: o.tag });
    if (o.hub) { const eo = o.outer > 0 ? e1 + 0.006 : e0 - 0.006, hr = r * (o.hubR || 0.58); F(C, Q.map(q => [eo, n + (q[0] - n) * hr / r, z + (q[1] - z) * hr / r]), o.hub, { tag: o.tag }); } }
  /* a beam of rectangular section from p0 to p1 in the n-z plane, across e0..e1, t thick (square to its run): a loader arm, a raked post */
  function beam(C, e0, e1, p0, p1, t, mat, o) { o = o || {}; const dn = p1[0] - p0[0], dz = p1[1] - p0[1], m = Math.hypot(dn, dz) || 1, un = -dz / m * t / 2, uz = dn / m * t / 2;
    const A = [[p0[0] + un, p0[1] + uz], [p1[0] + un, p1[1] + uz], [p1[0] - un, p1[1] - uz], [p0[0] - un, p0[1] - uz]];
    for (const e of [e0, e1]) F(C, A.map(q => [e, q[0], q[1]]), mat, { tag: o.tag });
    for (let k = 0; k < 4; k++) { const a = A[k], b = A[(k + 1) % 4]; F(C, [[e0, a[0], a[1]], [e1, a[0], a[1]], [e1, b[0], b[1]], [e0, b[0], b[1]]], mat, { tag: o.tag }); } }
  root.NmcWorkVehicles = { revision: '1.0 (2026-12-05)', lib: { hcyl, beam } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
