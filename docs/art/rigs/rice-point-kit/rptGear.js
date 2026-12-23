/* RICE POINT, GROUP A: THE GEAR (more pieces of globalThis.RptHarbour). What lies on the wharf's deck and in the yard between the works:
   groups of three to seven things that belong together, each one picture with one footprint, so a placer sets a corner down in one go.
   Load after rice-point-kit/rptHarbour.js. Same frame, same look: square to the grid, +e east, +n north, z up from the ground point, no
   keyline, no dots, flat stepped tones; no light is painted.

   On the deck:  gearDoors . gearWarp . gearNets . gearBoxes . gearFuel . gearSalt . gearHose . gearPallets . gearBench . gearRing .
                 gearTubs . gearBobbins . gearCart
   Flat on it:   deckWet (the wet corner under the ice chute) . deckScales (where the boxes stand: scales and slime)
   In the yard:  yardRack . yardBoat . yardCribbing . yardScrap
   Flat on it:   yardPuddle . yardTracks . yardMud
   The parts (heap, fishBox, barrel, ropeCoil, skiff, timber, crate) are in RptHarbour.lib for the houses' yards and the wreck's litter. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, RH = root.RptHarbour, RF = root.RptFinish; if (!NS || !RH || !RF) throw new Error('rptGear.js: load rice-point-kit/rptHarbour.js first');
  const { F, box, flat, stick, cyl, TEX, md, hsh } = NS.lib, B = NS.B, { turn, NET, PLK, drumE } = RH.lib, fl = Math.floor;
  const begin = (C) => [C.out.length, C.lamps.length, C.st.length];
  const end = (C, mark) => { for (let i = mark[0]; i < C.out.length; i++) { const f = C.out[i]; if (typeof f.tex === 'string') f.tex = TEX[f.tex]; } turn(C, mark[0], mark[1], mark[2], C.s.o.rot != null ? +C.s.o.rot : 0); };
  const piece = (name, K, fn) => { B[name] = function (C) { const mk = begin(C); fn(C); end(C, mk); }; RH.KINDS[name] = K; NS.KINDS[name] = { label: K.label, foot: K.foot || [0, 0, 0, 0] }; RH.kinds.push(name); };
  Object.assign(NS.RAMP, {
    rgBox: ['#3b4a4a', '#4b5c5b', '#5c6f6d', '#6e8280', '#829593', '#97a8a6'],       // a grey-green fish box
    rgBoxY: ['#6f5a24', '#876f30', '#9f853e', '#b69b50', '#c9b067', '#d9c382'],      // a yellow one
    rgBoxB: ['#28425a', '#34526d', '#426481', '#537795', '#688ba7', '#80a0b9'],      // a blue one
    rgSalt: ['#8b8f8e', '#a0a4a2', '#b5b8b5', '#c8cac6', '#d9dad5', '#e7e7e2'],
    rgDamp: ['#33302b', '#3e3a34', '#4a453e', '#565149', '#625c53', '#6e685e'],      // a wet plank
    rgWater: ['#3c4b50', '#4a5b60', '#596b70', '#697c80', '#7d8f92', '#95a5a6'],     // standing water, the sky in it
    rgMud: ['#3b3329', '#493f33', '#574b3d', '#655848', '#746554', '#837361'],
    rgEarth: ['#4d4436', '#5c5142', '#6b5f4e', '#7a6d5b', '#897b68', '#988a76'],
    rgFloat: ['#6d3414', '#89451c', '#a55826', '#bf6d34', '#d38448', '#e29d63'],     // net floats
  });

  // ---- parts -----------------------------------------------------------------------------------------------------------------------------
  /* a heap: a soft mound of net or rope, its outline uneven, in three lifts; rx, ry its half sizes, h its height */
  function heap(C, e, n, rx, ry, h, mat, seed, o) { o = o || {}; const K = 12, tex = o.tex || NET(seed), tag = o.tag || 'gear.net', lv = [[1, 0], [0.92, 0.34], [0.66, 0.74], [0.3, 1]];
    const ring = lv.map(([q, z], j) => Array.from({ length: K }, (_, i) => { const a = i / K * 2 * Math.PI, w = q * (0.82 + 0.3 * hsh(i, seed, 71 + (j > 1 ? 1 : 0))); return [e + Math.cos(a) * rx * w, n + Math.sin(a) * ry * w, (o.z || 0) + h * z * (j === 0 ? 1 : 0.88 + 0.2 * hsh(i, seed, 75 + j))]; }));
    for (let j = 0; j + 1 < ring.length; j++) for (let i = 0; i < K; i++) { const i2 = (i + 1) % K, u = i / K * 5, u2 = (i + 1) / K * 5; F(C, [ring[j][i], ring[j][i2], ring[j + 1][i2], ring[j + 1][i]], mat, { tag, tex, uv: [[u, j * 0.4], [u2, j * 0.4], [u2, j * 0.4 + 0.4], [u, j * 0.4 + 0.4]] }); }
    F(C, ring[3], mat, { tag, b: 1 }); }
  const float = (C, e, n, z, m) => { cyl(C, e, n, 0.1, z, z + 0.09, 8, m || 'rgFloat', { tag: 'gear.float', b: -1, noTop: true }); cyl(C, e, n, 0.075, z + 0.09, z + 0.15, 8, m || 'rgFloat', { tag: 'gear.float', topB: 1 }); };
  /* an open fish box at (e, n), its base at z: 0.75 x 0.45 x 0.24; fill: a ramp for what is in it */
  function fishBox(C, e, n, z, mat, o) { o = o || {}; const w = o.w || 0.76, d = o.d || 0.46, h = 0.24, t = 0.05; box(C, e, e + w, n, n + d, z, z + h, mat, { tag: 'gear.box', noTop: true }); F(C, [[e, n, z + h], [e + w, n, z + h], [e + w, n + d, z + h], [e, n + d, z + h]], mat, { tag: 'gear.box', b: 1 });
    F(C, [[e + t, n + t, z + h + 0.004], [e + w - t, n + t, z + h + 0.004], [e + w - t, n + d - t, z + h + 0.004], [e + t, n + d - t, z + h + 0.004]], o.fill || mat, { tag: 'gear.boxIn', b: o.fill ? 0 : -2 }); box(C, e + w / 2 - 0.12, e + w / 2 + 0.12, n - 0.012, n, z + 0.1, z + 0.18, mat, { tag: 'gear.boxGrip', b: -2, noN: true }); }
  function stack(C, e, n, k, mats, o) { o = o || {}; for (let i = 0; i < k; i++) { const s = (hsh(i, fl(e * 100), 5) - 0.5) * 0.09; fishBox(C, e + s, n + s * 0.5, (o.z || 0) + i * 0.22, mats[i % mats.length], i === k - 1 ? o : {}); } }
  /* an upright drum with its two hoops */
  function barrel(C, e, n, z, r, h, mat, o) { o = o || {}; cyl(C, e, n, r, z, z + h, 12, mat, { tag: 'gear.drum', top: o.top || mat, topB: o.topB != null ? o.topB : 1 }); for (const q of [0.33, 0.66]) cyl(C, e, n, r + 0.025, z + h * q - 0.04, z + h * q + 0.04, 12, o.hoop || mat, { tag: 'gear.hoop', b: o.hoop ? 0 : -1, noTop: true }); }
  function ropeCoil(C, e, n, r, k, mat, z) { for (let i = 0; i < k; i++) { const q = r - (i % 2) * 0.05; cyl(C, e, n, q, (z || 0) + i * 0.09, (z || 0) + (i + 1) * 0.09, 12, mat, { tag: 'gear.coil', b: i & 1 ? -1 : 0, noTop: i < k - 1, topB: 1 }); } cyl(C, e, n, r * 0.45, (z || 0) + k * 0.09, (z || 0) + k * 0.09 + 0.005, 10, 'rfTar', { tag: 'gear.coilIn', topB: -1 }); }
  const timber = (C, e0, e1, n0, n1, z0, z1, mat, b) => box(C, e0, e1, n0, n1, z0, z1, mat || 'rfBare', { tag: 'gear.timber', b: b || 0, top: mat || 'rfBare', topB: (b || 0) + 1 });
  function crate(C, e, n, z, w, d, h, mat, seed) { box(C, e, e + w, n, n + d, z, z + h, mat, { tag: 'gear.crate', tex: RF.make((u, v) => [md(v - z, h / 3) < 0.08 ? -2 : 0, null]), top: mat, topB: 1 }); for (const q of [e, e + w - 0.07]) box(C, q, q + 0.07, n - 0.02, n, z, z + h, mat, { tag: 'gear.crate', b: 1, noN: true }); }
  /* a pallet flat at z */
  function pallet(C, e, n, z, mat) { for (const q of [0, 0.44, 0.88]) box(C, e, e + 1.1, n + q, n + q + 0.1, z, z + 0.08, mat, { tag: 'gear.pallet', b: -1 }); for (let i = 0; i < 6; i++) box(C, e + i * 0.19, e + i * 0.19 + 0.13, n, n + 0.98, z + 0.08, z + 0.12, mat, { tag: 'gear.pallet', b: i % 3 === 1 ? 1 : 0 }); }
  /* a flat shape on the ground: a ragged ring of K points, rx by ry, at height z */
  function patch(C, e, n, rx, ry, z, mat, seed, o) { o = o || {}; const K = o.K || 14, q = Array.from({ length: K }, (_, i) => { const a = i / K * 2 * Math.PI, w = 0.86 + 0.09 * hsh(i, seed, 81) + 0.09 * hsh(i >> 1, seed, 82); return [e + Math.cos(a) * rx * w, n + Math.sin(a) * ry * w, z]; }); F(C, q, mat, { tag: o.tag || 'flat.patch', b: o.b || 0, tex: o.tex, uv: o.tex ? q.map(p => [p[0], p[1]]) : null }); }
  /* an open wooden boat, bow to +e (or -e with o.flip), length L, half beam b, side height h, standing with its keel at z */
  function skiff(C, e, n, z, L, b, h, o) { o = o || {}; const N = 10, sg = o.flip ? -1 : 1, hb = (t) => b * Math.min(1, 0.74 + 0.5 * t) * (t > 0.55 ? Math.cos((t - 0.55) / 0.45 * Math.PI / 2 * 0.985) ** 0.75 : 1), zs = (t) => z + h * (0.92 + 0.34 * t * t), zk = (t) => z + (t > 0.7 ? h * 0.8 * ((t - 0.7) / 0.3) ** 2 : 0), X = (t) => e + sg * (t - 0.5) * L;
    const mat = o.mat || 'rptWhite', inn = o.inner || 'rfBare', S = (t, s, q) => [X(t), n + s * hb(t) * (q === 0 ? 0.62 : 1), q === 0 ? zk(t) + 0.02 : q === 1 ? zk(t) + (zs(t) - zk(t)) * 0.45 : zs(t)];
    for (let i = 0; i < N; i++) { const a = i / N, c = (i + 1) / N; for (const s of [-1, 1]) { F(C, [S(a, s, 0), S(c, s, 0), S(c, s, 1), S(a, s, 1)], o.bottom || 'rptGreen', { tag: 'boat.side', b: s > 0 ? -1 : 0 }); F(C, [S(a, s, 1), S(c, s, 1), S(c, s, 2), S(a, s, 2)], mat, { tag: 'boat.side', b: s > 0 ? -1 : 0, tex: o.tex, uv: o.tex ? [[a * L, 0], [c * L, 0], [c * L, h], [a * L, h]] : null });
        const g = (t, w, dz) => [X(t), n + s * Math.max(0, hb(t) - w), zs(t) + dz]; F(C, [g(a, 0.09, 0.03), g(c, 0.09, 0.03), g(c, -0.03, 0.03), g(a, -0.03, 0.03)], o.rail || 'rfBare', { tag: 'boat.rail', b: 1 }); F(C, [g(a, 0.09, 0), g(c, 0.09, 0), [X(c), n + s * hb(c) * 0.6, zk(c) + 0.14], [X(a), n + s * hb(a) * 0.6, zk(a) + 0.14]], inn, { tag: 'boat.in', b: s > 0 ? 0 : -2 }); }
      F(C, [[X(a), n - hb(a) * 0.6, zk(a) + 0.14], [X(c), n - hb(c) * 0.6, zk(c) + 0.14], [X(c), n + hb(c) * 0.6, zk(c) + 0.14], [X(a), n + hb(a) * 0.6, zk(a) + 0.14]], inn, { tag: 'boat.in', b: i & 1 ? -1 : -2 }); }
    F(C, [S(0, -1, 0), S(0, 1, 0), S(0, 1, 2), S(0, -1, 2)], mat, { tag: 'boat.transom', b: -1 }); for (const t of o.thwarts || [0.18, 0.45, 0.7]) box(C, X(t) - 0.11, X(t) + 0.11, n - hb(t) + 0.06, n + hb(t) - 0.06, zs(t) - 0.16, zs(t) - 0.1, 'rfBare', { tag: 'boat.thwart', topB: 1 }); return { X, hb, zs, zk }; }

  // ---- on the deck -----------------------------------------------------------------------------------------------------------------------
  /* two trawl doors leaning on a baulk, iron-shod, with their chains, a shackle box and the wing of a net */
  piece('gearDoors', { label: 'Trawl doors leaning, with their chain', size: [3.6, 1.6, 1.6], foot: [-1.75, 1.75, -0.7, 0.7], near: 'deck' }, (C) => {
    timber(C, -1.7, 1.7, 0.42, 0.62, 0, 1.0, 'rptCreo'); const door = (e0, w, lean, seed) => { const n0 = -0.28, n1 = 0.38, z1 = 1.5, P = (u, v) => [e0 + u * w, n0 + (n1 - n0) * v * lean, v * z1];
      const T = RF.make((u, v) => { const k = fl(v / 0.25), h = hsh(k, seed, 3); return [h < 0.35 ? -1 : h > 0.7 ? 1 : 0, h > 0.45 && h < 0.6 ? 'rfTinR' : null]; }); F(C, [P(0, 0), P(1, 0), P(1, 1), P(0, 1)], 'rptOchre', { tag: 'gear.door', tex: T, uv: [[0, 0], [w, 0], [w, 1.5], [0, 1.5]] });
      F(C, [P(0, 1), P(1, 1), [e0 + w, n0 + (n1 - n0) * lean + 0.1, z1], [e0, n0 + (n1 - n0) * lean + 0.1, z1]], 'rfTinO', { tag: 'gear.doorIron', b: 1 }); const off = (p) => [p[0], p[1] - 0.03, p[2]];
      for (const [a, b, c, d] of [[0, 1, 0, 0.13], [0, 0.07, 0, 1], [0.93, 1, 0, 1], [0, 1, 0.52, 0.6]]) F(C, [off(P(a, c)), off(P(b, c)), off(P(b, d)), off(P(a, d))], 'rfTinR', { tag: 'gear.doorIron', b: c === 0 && d < 0.2 ? -1 : 0 }); box(C, e0 + w * 0.42, e0 + w * 0.58, n0 - 0.02, n0 + 0.16, 0.62, 0.8, 'rptIron', { tag: 'gear.doorIron' }); };
    door(-1.62, 1.5, 1, 3); door(0.1, 1.5, 0.92, 8); for (let i = 0; i < 6; i++) box(C, -0.5 + i * 0.17, -0.38 + i * 0.17, -0.62 + (i & 1) * 0.06, -0.5 + (i & 1) * 0.06, 0, 0.09, 'rfTinR', { tag: 'gear.chain', topB: 1 });
    crate(C, 1.05, -0.68, 0, 0.55, 0.4, 0.3, 'rfBare', 1); });
  /* a drum of warp on its stand, a turn led off it, a coil, a grease tin */
  piece('gearWarp', { label: 'Warp on a drum stand', size: [3.0, 1.5, 1.6], foot: [-1.4, 1.4, -0.65, 0.65], near: 'deck' }, (C) => {
    for (const e of [-1.15, 0.05]) { stick(C, [e, -0.5, 0], [e, 0, 0.95], 0.13, 'rptCreo', { tag: 'gear.stand' }); stick(C, [e, 0.5, 0], [e, 0, 0.95], 0.13, 'rptCreo', { tag: 'gear.stand' }); }
    drumE(C, -1.02, -0.93, 0, 0.95, 0.62, 14, 'rfTinR', { tag: 'gear.flange' }); drumE(C, -0.17, -0.08, 0, 0.95, 0.62, 14, 'rfTinR', { tag: 'gear.flange' }); drumE(C, -0.93, -0.17, 0, 0.95, 0.47, 14, 'rptWarp', { tag: 'gear.warp', noCaps: true, tex: RF.make((u) => [0, null]) }); for (const q of [0.2, 0.5]) drumE(C, -0.93 + q * 0.76, -0.93 + q * 0.76 + 0.12, 0, 0.95, 0.485, 14, 'rptWarp', { tag: 'gear.warpTurn', noCaps: true, b: 1 });
    stick(C, [-0.5, -0.46, 0.8], [-0.2, -0.6, 0.05], 0.07, 'rptWarp', { tag: 'gear.lead' }); stick(C, [-0.2, -0.6, 0.05], [0.55, -0.5, 0.05], 0.07, 'rptWarp', { tag: 'gear.lead' }); ropeCoil(C, 0.85, -0.2, 0.42, 3, 'rptWarp'); barrel(C, 1.18, 0.42, 0, 0.17, 0.36, 'rgBoxY', { top: 'rfTar' }); });
  /* three heaps of net: the green trawl, the tan belly, a string of floats over them */
  piece('gearNets', { label: 'Net heaps', size: [3.6, 2.0, 0.9], foot: [-1.6, 1.6, -0.8, 0.8], near: 'deck' }, (C) => {
    heap(C, 0.75, 0.28, 0.95, 0.62, 0.72, 'rfNetO', 3); heap(C, -0.7, 0.05, 1.1, 0.78, 0.86, 'rfNetG', 5); heap(C, 0.7, -0.48, 0.6, 0.36, 0.34, 'rfNetG', 9);
    [[-1.45, -0.62], [-1.12, -0.72], [-0.78, -0.76], [-0.43, -0.72], [-0.08, -0.7]].forEach(([e, n]) => float(C, e, n, 0)); float(C, -0.55, -0.1, 0.8); float(C, -0.25, -0.02, 0.76); float(C, 1.25, -0.2, 0.3, 'rgBoxB'); });
  /* fish boxes: two stacks, a low one with ice in it, one on its side */
  piece('gearBoxes', { label: 'Fish boxes in stacks', size: [2.9, 1.5, 1.4], foot: [-1.35, 1.35, -0.6, 0.6], near: 'deck' }, (C) => {
    stack(C, -1.28, 0.1, 6, ['rgBox', 'rgBox', 'rgBoxY']); stack(C, -0.44, 0.12, 4, ['rgBoxB', 'rgBox'], { fill: 'rfIce' }); stack(C, 0.42, 0.08, 2, ['rgBoxY', 'rgBox'], { fill: 'rfIce' }); fishBox(C, -0.95, -0.56, 0, 'rgBox', { fill: 'steel' });
    box(C, 0.5, 1.26, -0.52, -0.28, 0, 0.46, 'rgBoxB', { tag: 'gear.box' }); box(C, 0.57, 1.19, -0.53, -0.52, 0.06, 0.4, 'rgBoxB', { tag: 'gear.boxIn', b: -2, noN: true }); });
  /* a fuel drum lying on its cradle with a tap over a tray, another standing, a funnel, a can */
  piece('gearFuel', { label: 'A fuel drum on its stand', size: [2.4, 1.3, 1.2], foot: [-1.1, 1.1, -0.55, 0.55], near: 'deck' }, (C) => {
    for (const e of [-0.95, -0.22]) { box(C, e, e + 0.12, -0.32, 0.42, 0.4, 0.52, 'rptCreo', { tag: 'gear.stand' }); for (const n of [-0.3, 0.3]) box(C, e, e + 0.12, n, n + 0.12, 0, 0.42, 'rptCreo', { tag: 'gear.stand' }); }
    drumE(C, -1.08, 0.02, 0.05, 0.82, 0.3, 14, 'rptOchre', { tag: 'gear.drum' }); for (const e of [-0.78, -0.34]) drumE(C, e, e + 0.07, 0.05, 0.82, 0.325, 14, 'rfTinR', { tag: 'gear.hoop', noCaps: true });
    box(C, 0.02, 0.16, -0.02, 0.08, 0.6, 0.68, 'brass' in NS.RAMP ? 'brass' : 'yel', { tag: 'gear.tap' }); box(C, 0.02, 0.36, -0.2, 0.2, 0, 0.08, 'rfTin', { tag: 'gear.tray', top: 'rfTar', topB: -1 }); barrel(C, 0.76, 0.16, 0, 0.29, 0.88, 'rgBoxB', { top: 'rfTinO', hoop: 'rfTinO' });
    box(C, 0.3, 0.62, -0.5, -0.3, 0, 0.36, 'red', { tag: 'gear.can', topB: 1 }); box(C, 0.4, 0.52, -0.43, -0.37, 0.36, 0.44, 'red', { tag: 'gear.can', b: -1 }); });
  /* the salt bin, its lid propped, the shovel stood in it, sacks beside, salt on the planks */
  piece('gearSalt', { label: 'The salt bin', size: [2.6, 1.4, 1.5], foot: [-1.2, 1.2, -0.55, 0.6], near: 'deck' }, (C) => {
    patch(C, -0.4, -0.55, 0.8, 0.24, 0.01, 'rgSalt', 4, { b: -1 }); box(C, -1.15, 0.35, -0.3, 0.5, 0, 0.7, 'rfBare', { tag: 'gear.bin', tex: RF.planks({ seed: 7, w: 10, len: 10 }), noTop: true }); for (let i = 0; i < 3; i++) box(C, -1.15, 0.35, -0.32, -0.3, 0.02 + i * 0.235, 0.2 + i * 0.235, 'rfBare', { tag: 'gear.bin', b: i - 1, noN: true });
    flat(C, -1.08, 0.28, -0.24, 0.44, 0.6, 'rgSalt', { tag: 'gear.salt' }); F(C, [[-1.05, -0.24, 0.6], [-0.2, -0.24, 0.6], [-0.5, 0.2, 0.74], [-0.9, 0.2, 0.74]], 'rgSalt', { tag: 'gear.salt', b: 1 }); F(C, [[-1.18, 0.5, 0.7], [0.38, 0.5, 0.7], [0.38, 0.72, 1.28], [-1.18, 0.72, 1.28]], 'rfCedarW', { tag: 'gear.lid', tex: PLK(5), uv: [[0, 0], [0, 1.5], [0.7, 1.5], [0.7, 0]] });
    stick(C, [-0.35, 0.1, 0.62], [0.1, 0.34, 1.52], 0.07, 'rfNew', { tag: 'gear.shovel' }); box(C, 0.0, 0.2, 0.28, 0.36, 1.46, 1.54, 'rfNew', { tag: 'gear.shovel' }); for (const [e, n, z] of [[0.52, 0.02, 0], [0.62, -0.36, 0], [0.56, -0.06, 0.2]]) box(C, e, e + 0.6, n, n + 0.36, z, z + 0.2, 'rfSack', { tag: 'gear.sack', topB: 1, b: z ? 0 : -1 }); });
  /* the wash-down hose in its coil, a bucket, a deck brush, the wet it leaves */
  piece('gearHose', { label: 'The wash-down hose', size: [2.2, 1.3, 1.1], foot: [-0.95, 0.95, -0.35, 0.45], near: 'deck' }, (C) => {
    patch(C, 0.1, -0.3, 1.0, 0.34, 0.01, 'rgDamp', 6); ropeCoil(C, -0.42, 0.05, 0.42, 4, 'rfNetG'); stick(C, [-0.1, -0.22, 0.06], [0.75, -0.46, 0.06], 0.09, 'rfNetG', { tag: 'gear.hose' }); box(C, 0.75, 0.95, -0.53, -0.42, 0, 0.12, 'yel', { tag: 'gear.nozzle' });
    cyl(C, 0.42, 0.18, 0.19, 0, 0.34, 10, 'rfTin', { tag: 'gear.bucket', top: 'rgWater', topB: 0 }); stick(C, [0.78, 0.3, 0.12], [0.62, 0.42, 1.1], 0.065, 'rfNew', { tag: 'gear.brush' }); box(C, 0.6, 0.98, 0.22, 0.38, 0, 0.14, 'rfSack', { tag: 'gear.brush' }); });
  /* pallets: a stack, a broken one leaning on it, slats on the deck, an empty crate */
  piece('gearPallets', { label: 'Pallets, one of them broken', size: [2.8, 1.5, 1.1], foot: [-1.3, 1.3, -0.6, 0.65], near: 'deck' }, (C) => {
    for (let i = 0; i < 5; i++) pallet(C, -1.25 + (hsh(i, 3, 5) - 0.5) * 0.12, -0.35 + (hsh(i, 4, 5) - 0.5) * 0.08, i * 0.14, ['rfBare', 'rfCedarW', 'rfBare', 'rfNew', 'rfBare'][i]);
    for (const [k, z] of [[0, 0.95], [1, 0.95], [2, 0.62], [4, 0.9]]) F(C, [[0.02 + k * 0.17, -0.5, 0], [0.15 + k * 0.17, -0.5, 0], [0.15 + k * 0.17, -0.5 + z * 0.55, z], [0.02 + k * 0.17, -0.5 + z * 0.55, z]], k === 1 ? 'rfCedarW' : 'rfBare', { tag: 'gear.pallet', b: k & 1 ? 0 : 1 }); stick(C, [0, -0.36, 0.3], [0.86, -0.36, 0.3], 0.09, 'rfBare', { tag: 'gear.pallet', b: -1 });
    timber(C, 0.55, 1.25, -0.6, -0.48, 0, 0.06, 'rfNew'); crate(C, 0.62, 0.12, 0, 0.6, 0.45, 0.4, 'rfCedarW', 2); });
  /* a bench made of a plank on two boxes; a mug, a flask, a folded newspaper, the tin for the ends of cigarettes; a jacket left */
  piece('gearBench', { label: 'A bench made of a plank', size: [2.4, 0.8, 0.8], foot: [-1.1, 1.1, -0.3, 0.3], near: 'deck' }, (C) => {
    crate(C, -0.95, -0.2, 0, 0.5, 0.42, 0.42, 'rgBox', 3); crate(C, 0.45, -0.2, 0, 0.5, 0.42, 0.42, 'rfCedarW', 4); timber(C, -1.15, 1.15, -0.24, 0.24, 0.42, 0.5, 'rfBare'); cyl(C, -0.1, 0.0, 0.07, 0.5, 0.63, 6, 'rptWhite', { tag: 'gear.mug', top: 'rfTar' }); cyl(C, 0.14, 0.06, 0.08, 0.5, 0.8, 8, 'rptGreen', { tag: 'gear.flask', top: 'rfTin', topB: 1 });
    box(C, 0.6, 1.0, -0.2, 0.18, 0.5, 0.58, 'yel', { tag: 'gear.jacket', b: 0 }); box(C, 0.68, 0.98, -0.26, -0.24, 0.24, 0.52, 'yel', { tag: 'gear.jacket', b: -1 }); cyl(C, -1.28 + 0.12, -0.38, 0.1, 0, 0.2, 8, 'rfTinR', { tag: 'gear.tin', top: 'rfTar' }); });
  /* the life ring on its post, a boathook on two pegs, the throwing line in its box */
  piece('gearRing', { label: 'The life ring post', size: [1.4, 0.6, 2.1], foot: [-0.4, 0.4, -0.2, 0.2], near: 'deck' }, (C) => {
    box(C, -0.1, 0.1, -0.1, 0.1, 0, 2.0, 'rptWhite', { tag: 'gear.post', topB: 1, tex: RF.make((u, v) => [0, v < 0.5 ? 'rfBare' : null]) }); box(C, -0.36, 0.36, -0.12, 0.02, 1.86, 1.94, 'rptWhite', { tag: 'gear.post' });
    for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6, b = a + Math.PI / 6, p = (t, q) => [Math.cos(t) * q, -0.16, 1.4 + Math.sin(t) * q * 1.12]; F(C, [p(a, 0.17), p(b, 0.17), p(b, 0.38), p(a, 0.38)], i % 3 === 1 ? 'rptBoard' : 'prodO', { tag: 'gear.ring', b: i > 5 ? -1 : 0 }); }
    crate(C, -0.32, -0.24, 0, 0.6, 0.36, 0.36, 'rfBare', 6); stick(C, [0.42, 0.02, 0.02], [0.24, 0.06, 2.1], 0.065, 'rfNew', { tag: 'gear.hook' }); });
  /* two insulated tubs, one lidded, one of slush, the ice shovel across it, a box */
  piece('gearTubs', { label: 'Insulated tubs', size: [2.9, 1.4, 1.1], foot: [-1.35, 1.35, -0.6, 0.6], near: 'deck' }, (C) => {
    const tub = (e, mat, lid) => { box(C, e, e + 1.15, -0.4, 0.55, 0.12, 0.85, mat, { tag: 'gear.tub', noTop: true, tex: RF.make((u, v) => [md(u - e, 0.36) < 0.08 ? -1 : 0, null]) }); for (const q of [0.05, 0.87]) box(C, e + q, e + q + 0.23, -0.38, 0.5, 0, 0.12, mat, { tag: 'gear.tub', b: -2 }); box(C, e - 0.04, e + 1.19, -0.44, 0.59, 0.85, 0.93, mat, { tag: 'gear.tub', b: 1 }); if (!lid) { flat(C, e + 0.08, e + 1.07, -0.32, 0.47, 0.935, 'rfIce', { tag: 'gear.ice', tex: RF.make((u, v) => [hsh(fl(u / 0.24), fl(v / 0.24), 5) < 0.4 ? -1 : 0, null]) }); } };
    tub(-1.32, 'rgBoxB', false); tub(0.08, 'rgBox', true); stick(C, [-1.2, -0.2, 1.0], [-0.35, 0.35, 1.02], 0.07, 'rfNew', { tag: 'gear.shovel' }); fishBox(C, 0.28, -0.1, 0.93, 'rgBoxY', { fill: 'rfTar' }); });
  /* ground gear: a string of rubber discs and steel bobbins laid out along a chain */
  piece('gearBobbins', { label: 'Bobbins and ground gear', size: [3.4, 0.9, 0.5], foot: [-1.55, 1.55, -0.35, 0.35], near: 'deck' }, (C) => {
    for (let i = 0; i < 9; i++) { const e = -1.5 + i * 0.34, big = i % 3 === 1, r = big ? 0.24 : 0.17; drumE(C, e, e + (big ? 0.26 : 0.2), 0.06 + Math.sin(i * 0.9) * 0.08, r, r, 10, big ? 'rfTinR' : 'rubber', { tag: 'gear.bobbin', capB: 1 }); } for (let i = 0; i < 5; i++) box(C, -0.9 + i * 0.18, -0.78 + i * 0.18, -0.36 + (i & 1) * 0.07, -0.25 + (i & 1) * 0.07, 0, 0.08, 'rfTinR', { tag: 'gear.chain', topB: 1 }); heap(C, 1.2, -0.08, 0.36, 0.28, 0.3, 'rfNetO', 12); });
  /* the barrow: a flat handcart with boxes and a tarpaulin over half the load */
  piece('gearCart', { label: 'The barrow, half loaded', size: [2.8, 1.1, 1.2], foot: [-1.2, 1.2, -0.45, 0.45], near: 'deck' }, (C) => {
    for (const n of [-0.42, 0.34]) { drumE(C, -0.5, -0.42, n, 0.3, 0.001, 6, 'rptIron', { tag: 'gear.axle' }); for (let i = 0; i < 12; i++) { const a = i * Math.PI / 6, b = a + Math.PI / 6, p = (t, q) => [-0.35 + Math.cos(t) * q, n, 0.3 + Math.sin(t) * q]; F(C, [p(a, 0.2), p(b, 0.2), p(b, 0.3), p(a, 0.3)], 'rptIron', { tag: 'gear.wheel' }); } stick(C, [-0.6, n, 0.3], [-0.1, n, 0.3], 0.065, 'rfTinR', { tag: 'gear.wheel' }); }
    box(C, -1.0, 0.8, -0.36, 0.36, 0.44, 0.54, 'rfBare', { tag: 'gear.cart', top: 'rfBare', topTex: PLK(3) }); for (const n of [-0.3, 0.3]) stick(C, [0.8, n, 0.5], [1.35, n, 0.78], 0.07, 'rfBare', { tag: 'gear.cart' }); box(C, 0.62, 0.7, -0.3, -0.22, 0, 0.44, 'rptCreo', { tag: 'gear.cart' });
    fishBox(C, -0.02, -0.26, 0.54, 'rgBoxB', { fill: 'rfIce' }); stack(C, -0.92, -0.28, 2, ['rgBox', 'rgBoxY'], { z: 0.54 }); F(C, [[-1.02, -0.4, 0.62], [-0.05, -0.4, 0.7], [-0.1, -0.32, 1.04], [-0.98, -0.32, 1.06]], 'rfClothB', { tag: 'gear.tarp', b: -1 }); F(C, [[-0.98, -0.32, 1.06], [-0.1, -0.32, 1.04], [-0.14, 0.32, 1.02], [-0.98, 0.32, 1.06]], 'rfClothB', { tag: 'gear.tarp', b: 1 }); });
  /* the wet corner: melt water off the ice chute, dark planks round a skin of water, lumps of ice */
  const WETP = RF.make((u, v) => { const q = u * Math.cos(1.0839) + v * Math.sin(1.0839), k = fl(q / 0.279); return [hsh(k, 4, 5) < 0.4 ? -1 : 0, null]; });
  piece('deckWet', { label: 'The wet corner under the ice chute', size: [4.4, 2.8, 0.2], foot: null, walk: 'none', layer: 'deckFlat', flat: true }, (C) => {
    patch(C, 0, 0, 2.2, 1.35, 0.004, 'rgDamp', 11, { K: 18, tex: WETP, tag: 'flat.damp' }); patch(C, 0.2, -0.15, 1.35, 0.72, 0.008, 'rgWater', 13, { K: 16, b: -1, tag: 'flat.water' }); patch(C, 0.45, 0.02, 0.7, 0.26, 0.012, 'rgWater', 15, { b: 1, tag: 'flat.shine' });
    for (const [e, n, w] of [[-0.5, 0.35, 0.22], [-0.2, 0.52, 0.16], [0.75, -0.55, 0.2], [1.2, 0.3, 0.14], [-1.1, -0.2, 0.18]]) box(C, e, e + w, n, n + w * 0.8, 0, w * 0.6, 'rfIce', { tag: 'flat.ice', topB: 1 }); });
  /* where the boxes are sorted: slime, scales in flat pale patches, a gutted tail or two gone */
  piece('deckScales', { label: 'Slime and scales on the planks', size: [3.0, 1.8, 0.02], foot: null, walk: 'none', layer: 'deckFlat', flat: true }, (C) => { patch(C, 0, 0, 1.5, 0.85, 0.004, 'rgDamp', 21, { K: 16, b: 1, tex: WETP, tag: 'flat.damp' }); patch(C, 0.5, 0.2, 0.5, 0.28, 0.008, 'rfTin', 23, { b: -1, tag: 'flat.scales' }); patch(C, -0.6, -0.2, 0.42, 0.22, 0.008, 'rfTin', 25, { b: -1, tag: 'flat.scales' }); patch(C, 0.05, -0.45, 0.26, 0.14, 0.008, 'rfTinR', 27, { b: -1, tag: 'flat.scales' }); });

  // ---- in the yard ------------------------------------------------------------------------------------------------------------------------
  /* a drying rack: three trestles, two rails, a net thrown over them down to the grass, floats on its foot */
  piece('yardRack', { label: 'A net drying rack', size: [5.4, 1.6, 2.0], foot: [-2.5, 2.5, -0.6, 0.6], near: 'yard' }, (C) => {
    for (const e of [-2.4, 0, 2.4]) { stick(C, [e, -0.55, 0], [e, 0.06, 1.9], 0.12, 'rfBare', { tag: 'gear.rack' }); stick(C, [e, 0.6, 0], [e, -0.06, 1.9], 0.12, 'rfBare', { tag: 'gear.rack' }); } stick(C, [-2.6, 0, 1.78], [2.6, 0, 1.82], 0.13, 'rfBare', { tag: 'gear.rack', b: 1 }); stick(C, [-2.5, -0.36, 0.72], [2.5, -0.36, 0.66], 0.09, 'rfBare', { tag: 'gear.rack' });
    const top = (t) => 1.88, lo = (t) => 0.42 + 0.5 * hsh(fl(t * 9), 3, 5), K = 9; for (let i = 0; i < K; i++) { const a = -2.15 + i * 4.0 / K, b = a + 4.0 / K, za = lo(i / K), zb = lo((i + 1) / K); F(C, [[a, -0.14 - (1.88 - za) * 0.3, za], [b, -0.14 - (1.88 - zb) * 0.3, zb], [b, -0.1, 1.9], [a, -0.1, 1.9]], 'rfNetG', { tag: 'gear.net', tex: NET(4), uv: [[a, za], [b, zb], [b, 1.9], [a, 1.9]] }); }
    F(C, [[-2.15, -0.1, 1.9], [1.85, -0.1, 1.9], [1.85, 0.12, 1.88], [-2.15, 0.12, 1.88]], 'rfNetG', { tag: 'gear.net', b: 1 }); for (const e of [-1.9, -1.35, -0.7, 0.2, 0.75, 1.5]) float(C, e, -0.68, 0); });
  /* a boat on blocks: planks showing where the paint has let go, a tarpaulin over her stern half, a ladder, a tin of paint */
  piece('yardBoat', { label: 'A boat on blocks', size: [6.2, 2.4, 1.9], foot: [-2.8, 2.8, -1.0, 1.0], near: 'yard' }, (C) => {
    for (const e of [-1.7, 0.9]) { timber(C, e, e + 0.3, -0.85, 0.85, 0, 0.2, 'rptCreo'); timber(C, e + 0.02, e + 0.28, -0.5, 0.5, 0.2, 0.38, 'rfBare'); } const T = RF.make((u, v) => { const r = fl(v / 0.19), k = fl((u + r * 0.7) / 1.3), h = hsh(k, r, 9); return [h < 0.3 ? -1 : h > 0.8 ? 1 : 0, h > 0.42 && h < 0.66 ? 'rfBare' : null]; });
    const S = skiff(C, 0, 0, 0.38, 5.4, 0.95, 0.85, { mat: 'rptWhite', bottom: 'rptOchre', rail: 'rptGreen', tex: T }); for (const [e, n] of [[-1.2, -1.02], [1.35, -0.92]]) stick(C, [e, n - 0.1, 0], [e + 0.05, n + 0.18, 0.95], 0.12, 'rfBare', { tag: 'gear.shore' });
    const A = [-2.72, -1.3, 0.1], tz = [1.42, 1.62, 1.5]; for (let i = 0; i < 2; i++) for (const s of [-1, 1]) { F(C, [[A[i], 0, tz[i]], [A[i + 1], 0, tz[i + 1]], [A[i + 1], s * 1.02, 1.2 + i * 0.02], [A[i], s * 0.86, 1.18]], 'rfClothB', { tag: 'gear.tarp', b: s < 0 ? (i ? 0 : 1) : -1 }); if (s < 0) F(C, [[A[i], -0.88, 1.18], [A[i + 1], -1.04, 1.2 + i * 0.02], [A[i + 1] - 0.1, -1.05, 0.86 + i * 0.1], [A[i] + 0.15, -0.9, 0.95]], 'rfClothB', { tag: 'gear.tarp', b: -1 }); }
    for (const s of [0, 0.4]) stick(C, [2.0 + s, -1.05, 0], [1.75 + s, -0.62, 1.35], 0.075, 'rfNew', { tag: 'gear.ladder' }); for (let i = 1; i < 5; i++) { const t = i / 5; stick(C, [2.0 - 0.25 * t, -1.05 + 0.43 * t, 1.35 * t], [2.4 - 0.25 * t, -1.05 + 0.43 * t, 1.35 * t], 0.07, 'rfNew', { tag: 'gear.ladder' }); } cyl(C, 0.35, -1.0, 0.13, 0, 0.24, 8, 'rfTin', { tag: 'gear.tin', top: 'rptOchre', topB: 1 }); });
  /* cribbing: squared timbers laid crosswise in a stack, two more lying by, a peavey stuck in the top one */
  piece('yardCribbing', { label: 'A stack of cribbing', size: [3.6, 2.0, 1.3], foot: [-1.6, 1.6, -0.85, 0.85], near: 'yard' }, (C) => {
    for (let l = 0; l < 4; l++) { if (l & 1) for (let i = 0; i < 4; i++) timber(C, -1.3 + i * 0.62, -1.02 + i * 0.62, -0.42, 0.8, l * 0.27, l * 0.27 + 0.27, ['rptCreo', 'rfBare', 'rfCedarW', 'rptCreo'][i], i & 1 ? -1 : 0); else for (let i = 0; i < 3; i++) timber(C, -1.45 + hsh(l, i, 3) * 0.15, 1.05 + hsh(l, i, 4) * 0.2, -0.4 + i * 0.42, -0.12 + i * 0.42, l * 0.27, l * 0.27 + 0.27, ['rfBare', 'rptCreo', 'rfBare'][(i + l) % 3], 0); }
    timber(C, -0.9, 1.5, -0.85, -0.6, 0, 0.25, 'rptCreo'); stick(C, [0.4, 0.1, 1.05], [0.9, 0.2, 1.7], 0.075, 'rfNew', { tag: 'gear.peavey' }); });
  /* scrap: an old winch drum, a length of chain, an anchor lying on its fluke, a drum gone through with rust, the grass coming up */
  piece('yardScrap', { label: 'Scrap iron nobody has moved', size: [3.4, 1.8, 1.1], foot: [-1.5, 1.5, -0.7, 0.7], near: 'yard' }, (C) => {
    patch(C, 0, -0.1, 1.7, 0.85, 0.005, 'rgMud', 31, { K: 16 }); drumE(C, -1.35, -1.25, 0.15, 0.42, 0.42, 12, 'rfTinR', { tag: 'gear.winch' }); drumE(C, -0.65, -0.55, 0.15, 0.42, 0.42, 12, 'rfTinR', { tag: 'gear.winch' }); drumE(C, -1.25, -0.65, 0.15, 0.42, 0.24, 10, 'rptIron', { tag: 'gear.winch', noCaps: true });
    barrel(C, 0.95, 0.3, 0, 0.3, 0.86, 'rfTinR', { top: 'rfTar', topB: -1, hoop: 'rfTinO' }); stick(C, [-0.35, -0.45, 0.1], [0.75, -0.3, 0.2], 0.12, 'rptIron', { tag: 'gear.anchor' }); stick(C, [0.7, -0.62, 0.12], [0.8, 0.0, 0.5], 0.13, 'rptIron', { tag: 'gear.anchor' }); stick(C, [-0.3, -0.7, 0.06], [-0.36, -0.2, 0.12], 0.1, 'rfTinR', { tag: 'gear.anchor' }); for (let i = 0; i < 5; i++) box(C, -1.2 + i * 0.17, -1.08 + i * 0.17, -0.55 - (i & 1) * 0.07, -0.44 - (i & 1) * 0.07, 0, 0.09, 'rfTinR', { tag: 'gear.chain', topB: 1 }); });
  /* flat on the ground: a puddle in a rut, a pair of wheel tracks (4 m of them, laid end to end), trodden mud */
  piece('yardPuddle', { label: 'A puddle', size: [2.6, 1.5, 0], foot: null, walk: 'none', layer: 'ground', flat: true }, (C) => { patch(C, 0, 0, 1.3, 0.72, 0.003, 'rgMud', 41, { K: 16 }); patch(C, 0.05, 0, 1.0, 0.5, 0.006, 'rgWater', 43, { K: 16, b: -1, tag: 'flat.water' }); patch(C, 0.2, 0.08, 0.6, 0.2, 0.009, 'rgWater', 45, { b: 1, tag: 'flat.shine' }); });
  piece('yardTracks', { label: 'Wheel tracks', size: [4.2, 2.2, 0], foot: null, walk: 'none', layer: 'ground', flat: true }, (C) => { for (const [n, s] of [[-0.78, 3], [0.78, 9]]) { const K = 12, up = [], dn = []; for (let i = 0; i <= K; i++) { const e = -2.1 + i * 4.2 / K, m = i === 0 || i === K ? 0.5 : hsh(i, s, 5), q = i === 0 || i === K ? 0.5 : hsh(i, s, 6); up.push([e, n + 0.17 + 0.12 * m, 0.003]); dn.push([e, n - 0.17 - 0.12 * q, 0.003]); } for (let i = 0; i < K; i++) { F(C, [dn[i], dn[i + 1], up[i + 1], up[i]], 'rgEarth', { tag: 'flat.track' }); if (hsh(i, s, 8) < 0.62) F(C, [[dn[i][0], n - 0.11, 0.006], [dn[i + 1][0], n - 0.11, 0.006], [dn[i + 1][0], n + 0.1, 0.006], [dn[i][0], n + 0.1, 0.006]], 'rgMud', { tag: 'flat.rut', b: -1 }); } } });
  piece('yardMud', { label: 'Trodden ground', size: [4.6, 2.8, 0], foot: null, walk: 'none', layer: 'ground', flat: true }, (C) => { patch(C, 0, 0, 2.3, 1.4, 0.003, 'rgEarth', 51, { K: 22 }); patch(C, -0.5, 0.2, 1.1, 0.5, 0.006, 'rgMud', 53, { b: 1 }); patch(C, 0.9, -0.4, 0.7, 0.34, 0.006, 'rgMud', 55, { b: 0 }); });

  Object.assign(RH.lib, { heap, float, fishBox, stack, barrel, ropeCoil, timber, crate, pallet, patch, skiff, begin, end });
})(typeof globalThis !== 'undefined' ? globalThis : this);
