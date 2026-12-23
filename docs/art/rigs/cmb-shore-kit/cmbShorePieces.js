/* cmbShorePieces.js: the north beach's pieces and the marina point's rock at Cumberland (Group D), built for NmcStores' rasteriser
   (plaza-stores/nmcStores.js) the way the course's are (cmb-course-kit/cmbCoursePieces.js): each a builder B.<kind>(C) that lays faces
   in the piece's own frame (+e east, +n north, +z up from its ground point, the show face south), drawn at a row's facing by the same
   pass and the same fixed three-quarter camera (orthographic, 40 degrees, looking north, 32 px = 1 m). No dither, no keyline. A summer
   beach on the same North Atlantic coast: white clapboard and blue doors, a navy board, striped umbrellas, red sandstone.

   Load after nmcStores.js, shoreLaneLib.js, cmbMarinaPieces.js, cmbResortPieces.js and cmbCoursePieces.js (their walls, windows,
   boards, gables and roofs in courses are used, not copied). Kinds:
     cmbCanteen        the beach canteen, 6 x 4 m: one storey of white clapboard under a gable roof, a serving hatch in its front with a
                       sliding glass window, a counter and two shutters folded back, the CANTEEN board over the hatch, a fryer's hood
     cmbChangeHut      a change hut, 4 x 3 m { v }: v 1 two cubicles and a toilet (three doors); v 2 two cubicles and a cold shower
                       on the front's east end, its duckboard on the ground; a frosted light over each door
     cmbBeachStairs    the stairs down the bank { segs }: a boardwalk on sleepers, flights of board treads on two stringers and a
                       landing, laid on the bank's own profile, posts and a handrail each side (after the Nine Mile Creek shore kit's
                       beach stairs, nmc-shore-kit/nmcShorePieces.js beachStairs, its parts and its timber)
     cmbLifeguardChair the lifeguard chair, 1.4 x 1.4 x 2.8 m, its seat to the south (the sea, at the row's facing): four white legs
                       splayed, a ladder of rungs between the front legs, the seat at 1.9 m with arms and a back, a red rescue tube
     cmbBeachUmbrella  a beach umbrella, open { c }: 2 m across, its pole leaning a little to the south; c A red and white, B blue and yellow
     cmbBeachTowel     a towel on the sand, 0.8 x 1.8 m { c }: c A sky blue and white, B butter yellow and orange, in bands across
     cmbDuneFence      a 6 m run of snow fence { }: red-painted lath and wire on four posts, 1.2 m tall, along e
     cmbSwimBuoy       a float of the swimming line { rope }: a yellow float riding the water; with rope, the rope north to the next float
                       8 m off, its small floats each metre (the northmost float has none)
     cmbLedge          a ledge of red sandstone { v }: slabs in flat beds, each bed stepped back from the one under it; v 0, 1, 2 three
                       shapes
     cmbBankFace       a run of the point's red bank { L, d, h, seed }: a rough, near vertical face of sandstone beds, each bed's front
                       broken in and out, the beds shortening toward the ends so the face falls away into the slope, turf on its top   */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = root.NmcShoreLane, MP = root.CmbMarinaPieces, RP = root.CmbResortPieces, CP = root.CmbCoursePieces;
  if (!NS || !SL || !MP || !RP || !CP) throw new Error('cmbShorePieces.js: load nmcStores.js, shoreLaneLib.js, cmbMarinaPieces.js, cmbResortPieces.js and cmbCoursePieces.js first');
  const { TEX, F, box, flat, stick, cyl, fbox, lamp } = NS.lib, { marineWin, board } = MP.lib;
  const { HEAD, southWall, sideWall, northWall, gableOutline, gableEC, hoodVent } = RP.lib;
  const B = NS.B, K = NS.KINDS;
  /* the shore's own tone: the island's red sandstone, as the shore rock kit's sandstone sheets have it (Art/Sprites/Shore/RockPx:
     lit 176 101 66, shade 120 74 58), and a paler bed of it */
  Object.assign(NS.RAMP, {
    redrock: ['#3d1d12', '#55291a', '#6d3622', '#86452c', '#9c5638', '#b06a48'],
    redrockB: ['#5a2e1c', '#764028', '#925234', '#ab6542', '#c07a55', '#d2906b'],
  });
  /* a fixed hash in [0, 1): the rock's breaks are the same at every bake (no hidden randomness) */
  const hr = (i, s) => { let h = Math.imul(i + 1, 374761393) ^ Math.imul(s + 7, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
  const r3 = (v) => +v.toFixed(3);

  /* ---- shared parts --------------------------------------------------------------------------------------------------------------- */
  /* a plain door of boards in a wall, its trim and its sill; a frosted light over it that glows after dark (a window: its glass only) */
  function hutDoor(C, Wf, u0, u1, z1, mat, o) { o = o || {}; const M = Wf.M;
    fbox(C, M, u0, u1, 0.06, z1, -0.07, -0.03, mat, { tag: 'door.leaf', tex: TEX.boardsN });
    fbox(C, M, u1 - 0.14, u1 - 0.09, 0.98, 1.06, -0.03, 0.01, 'brass', { tag: 'door.handle' });
    fbox(C, M, u0 - 0.07, u0, 0, z1 + 0.07, -0.05, 0.03, 'trimW', { tag: 'door.trim' }); fbox(C, M, u1, u1 + 0.07, 0, z1 + 0.07, -0.05, 0.03, 'trimW', { tag: 'door.trim' });
    fbox(C, M, u0 - 0.07, u1 + 0.07, z1, z1 + 0.07, -0.05, 0.04, 'trimW', { tag: 'door.trim' });
    if (o.light) marineWin(C, Wf, lightHole(u0, u1, z1), { glass: 'frost' }); }
  const lightHole = (u0, u1, z1) => ({ u0: u0 + 0.06, u1: u1 - 0.06, z0: z1 + 0.16, z1: z1 + 0.36 });
  /* a slab of rock: a convex outline (counter-clockwise from above) lifted from z0 to z1, its sides battered in by bat at the top */
  function slab(C, pts, z0, z1, bat, mat, tag) { const cx = pts.reduce((s, p) => s + p[0], 0) / pts.length, cy = pts.reduce((s, p) => s + p[1], 0) / pts.length;
    const top = pts.map(p => { const dx = p[0] - cx, dy = p[1] - cy, m = Math.hypot(dx, dy) || 1, k = Math.max(0, 1 - bat / m); return [cx + dx * k, cy + dy * k]; });
    F(C, top.map(p => [p[0], p[1], z1]), mat, { tag: tag + '.top' });
    for (let i = 0; i < pts.length; i++) { const j = (i + 1) % pts.length; F(C, [[pts[i][0], pts[i][1], z0], [pts[j][0], pts[j][1], z0], [top[j][0], top[j][1], z1], [top[i][0], top[i][1], z1]], mat, { tag: tag + '.side' }); }
    return top; }
  /* a convex outline round (e, n): k corners on an ellipse of half-sizes a, b, each corner pulled in by up to j of its radius (a fixed
     hash), turned by rot; the pulls are kept small enough that the outline stays convex */
  function outline(e, n, a, b, k, j, rot, seed) { const P = [];
    for (let i = 0; i < k; i++) { const t = (i + 0.15 * (hr(i, seed) - 0.5)) / k * 2 * Math.PI, q = 1 - j * hr(i, seed + 31), x = Math.cos(t) * a * q, y = Math.sin(t) * b * q;
      P.push([e + x * Math.cos(rot) - y * Math.sin(rot), n + x * Math.sin(rot) + y * Math.cos(rot)]); }
    return hull(P); }
  function hull(P) { const p = P.slice().sort((a, b) => a[0] - b[0] || a[1] - b[1]), cr = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]), lo = [], up = [];
    for (const q of p) { while (lo.length > 1 && cr(lo[lo.length - 2], lo[lo.length - 1], q) <= 0) lo.pop(); lo.push(q); }
    for (const q of p.slice().reverse()) { while (up.length > 1 && cr(up[up.length - 2], up[up.length - 1], q) <= 0) up.pop(); up.push(q); }
    return lo.slice(0, -1).concat(up.slice(0, -1)); }

  /* ================================================================================================================================
     THE BEACH'S BUILDINGS ========================================================================================================== */
  /* the beach canteen: white clapboard on a low concrete footing, 6 x 4 m under a gable roof (ridge along e) with the fryer's hood
     through it. The front: a serving hatch 2.4 m wide with a sliding glass window in two panes, a timber counter under it, two board
     shutters folded back flat against the wall each side, and the CANTEEN board over the hatch with its two goosenecks. A concrete pad
     in front. The staff door is in the back (north) wall. Exterior only */
  B.cmbCanteen = function (C) {
    const e0 = -3, e1 = 3, n0 = -2, n1 = 2, fz = 0.15, eave = fz + 3.2, p = 0.5;   // the walls tall enough that the eave clears the board and its goosenecks
    box(C, e0 - 0.05, e1 + 0.05, n0 - 0.05, n1 + 0.05, 0, fz, 'conc', { tag: 'footing', noTop: true });
    flat(C, -2.6, 2.6, n0 - 1.0, n0 - 0.05, 0.03, 'conc', { tag: 'pad' });
    const U = (e) => e - e0, HATCH = { u0: U(-1.2), u1: U(1.2), z0: fz + 0.95, z1: fz + 1.95 };
    const front = southWall(C, e0, e1, n0, eave, { z0: fz, holes: [HATCH] }), M = front.M;
    // the sliding window: two panes, the east one slid behind the west, so the hatch stands half open; the panes glow after dark
    const em = 'win:' + (C.win++), mid = (HATCH.u0 + HATCH.u1) / 2;
    F(C, [M(HATCH.u0, HATCH.z0, -0.1), M(mid + 0.05, HATCH.z0, -0.1), M(mid + 0.05, HATCH.z1, -0.1), M(HATCH.u0, HATCH.z1, -0.1)], 'glass', { tag: 'win.glass', em });
    F(C, [M(HATCH.u0 + 0.1, HATCH.z1 - 0.4, -0.095), M(HATCH.u0 + 0.36, HATCH.z1 - 0.4, -0.095), M(HATCH.u0 + 0.14, HATCH.z1 - 0.12, -0.095)], 'glassHi', { tag: 'win.glass', em });
    F(C, [M(mid + 0.05, HATCH.z0, -0.16), M(HATCH.u1, HATCH.z0, -0.16), M(HATCH.u1, HATCH.z1, -0.16), M(mid + 0.05, HATCH.z1, -0.16)], 'glass', { tag: 'win.glass', em });
    fbox(C, M, mid, mid + 0.06, HATCH.z0, HATCH.z1, -0.1, -0.05, 'trimW', { tag: 'win.frame' });
    fbox(C, M, HATCH.u0 - 0.08, HATCH.u0, HATCH.z0, HATCH.z1, -0.06, 0.03, 'trimW', { tag: 'win.frame' }); fbox(C, M, HATCH.u1, HATCH.u1 + 0.08, HATCH.z0, HATCH.z1, -0.06, 0.03, 'trimW', { tag: 'win.frame' });
    fbox(C, M, HATCH.u0 - 0.1, HATCH.u1 + 0.1, HATCH.z1, HATCH.z1 + 0.08, -0.06, 0.05, 'trimW', { tag: 'win.head' });
    fbox(C, M, HATCH.u0 - 0.14, HATCH.u1 + 0.14, HATCH.z0 - 0.05, HATCH.z0, -0.04, 0.38, 'wood', { tag: 'counter', tex: TEX.boardsE });
    for (const u of [HATCH.u0 + 0.2, HATCH.u1 - 0.2]) fbox(C, M, u - 0.03, u + 0.03, HATCH.z0 - 0.32, HATCH.z0 - 0.05, 0, 0.3, 'wood', { tag: 'counter.bracket' });
    // the shutters, folded back flat against the wall each side of the hatch: boards in a frame
    for (const [a, b] of [[HATCH.u0 - 1.22, HATCH.u0 - 0.1], [HATCH.u1 + 0.1, HATCH.u1 + 1.22]]) {
      fbox(C, M, a, b, HATCH.z0 - 0.02, HATCH.z1 + 0.02, 0, 0.05, 'blue', { tag: 'shutter', tex: TEX.boardsN });
      fbox(C, M, a + 0.06, b - 0.06, (HATCH.z0 + HATCH.z1) / 2 - 0.04, (HATCH.z0 + HATCH.z1) / 2 + 0.04, 0.05, 0.065, 'blue', { tag: 'shutter.ledge' }); }
    board(C, 'canteen', -0.95, 0.95, n0, fz + 2.06, fz + 2.48, { words: 'CANTEEN', mat: 'navy', ink: 'trimW', d: 0.05, lampKind: 'incandescent' });   // an old seasonal shack's goosenecks
    // the ends and the back: a small window in the west end, the staff door in the back
    const WW = { u0: 1.4, u1: 2.4, z0: fz + 1.1, z1: fz + 1.9 }, west = sideWall(C, n0, n1, e0, eave, -1, { z0: fz, holes: [WW], outline: gableOutline(n1 - n0, fz, eave, (n1 - n0) / 2, eave + (n1 - n0) / 2 * p) });
    marineWin(C, west, WW); sideWall(C, n0, n1, e1, eave, 1, { z0: fz, outline: gableOutline(n1 - n0, fz, eave, (n1 - n0) / 2, eave + (n1 - n0) / 2 * p) });
    const back = northWall(C, e0, e1, n1, eave, { z0: fz, holes: [{ u0: 3.6, u1: 4.5, z0: fz, z1: fz + 2.05 }] }); hutDoor(C, back, 3.6, 4.5, fz + 2.05, 'blue');
    for (const e of [e0, e1]) for (const n of [n0, n1]) box(C, e - 0.08, e + 0.08, n - 0.08, n + 0.08, fz, eave - HEAD, 'trimW', { tag: 'trim.corner' });
    const zr = gableEC(C, e0, e1, n0, n1, eave, p, 0.3, 'roofA'); hoodVent(C, 1.6, 0.9, eave + (n1 - 0.9) * p + 0.15);
    C.dims = { w: 6, d: 4, h: +(zr + 0.6).toFixed(2), floor: fz }; C.door = { e: -1.05, n: n1, z: fz, facing: 'N' };
    C.st.push({ id: 'hatch', verb: 'buy', at: [0, n0, fz + 0.95], stand: [0, n0 - 0.75] }, { id: 'staffDoor', verb: 'enter', at: [-1.05, n1, fz], stand: [-1.05, n1 + 0.9] });
  };
  K.cmbCanteen = { label: 'The beach canteen', foot: [-3.05, 3.05, -2.05, 2.05] };

  /* a change hut: white clapboard on a low footing, 4 x 3 m under a gable roof; its front a row of blue board doors, each with a frosted
     light over it. v 1: two cubicles and a toilet (three doors). v 2: two cubicles (two doors) and a cold shower on the front's east end,
     a galvanised pipe up the wall, its head on an arm, a tap, a timber duckboard under it */
  B.cmbChangeHut = function (C) { const v = C.s.o.v || 1, e0 = -2, e1 = 2, n0 = -1.5, n1 = 1.5, fz = 0.12, eave = fz + 2.6, p = 0.5, dz = fz + 2.0;
    box(C, e0 - 0.05, e1 + 0.05, n0 - 0.05, n1 + 0.05, 0, fz, 'conc', { tag: 'footing', noTop: true });
    const doors = v === 1 ? [[0.35, 1.1], [1.62, 2.37], [2.89, 3.64]] : [[0.35, 1.1], [1.62, 2.37]];
    const front = southWall(C, e0, e1, n0, eave, { z0: fz, holes: doors.flatMap(([u0, u1]) => [{ u0, u1, z0: fz, z1: dz }, lightHole(u0, u1, dz)]) });
    for (const [u0, u1] of doors) hutDoor(C, front, u0, u1, dz, 'blue', { light: true });
    const ends = (sg) => sideWall(C, n0, n1, sg > 0 ? e1 : e0, eave, sg, { z0: fz, outline: gableOutline(n1 - n0, fz, eave, (n1 - n0) / 2, eave + (n1 - n0) / 2 * p) });
    ends(-1); ends(1); northWall(C, e0, e1, n1, eave, { z0: fz });
    for (const e of [e0, e1]) for (const n of [n0, n1]) box(C, e - 0.08, e + 0.08, n - 0.08, n + 0.08, fz, eave - HEAD, 'trimW', { tag: 'trim.corner' });
    if (v === 2) { const M = front.M, u = 3.45;
      fbox(C, M, u - 0.025, u + 0.025, fz + 0.3, fz + 2.2, 0, 0.05, 'galv', { tag: 'shower.pipe' }); fbox(C, M, u - 0.025, u + 0.025, fz + 2.15, fz + 2.2, 0.05, 0.4, 'galv', { tag: 'shower.arm' });
      fbox(C, M, u - 0.09, u + 0.09, fz + 2.06, fz + 2.15, 0.31, 0.49, 'galv', { tag: 'shower.head' }); fbox(C, M, u - 0.12, u + 0.04, fz + 1.0, fz + 1.06, 0, 0.08, 'brass', { tag: 'shower.tap' });
      for (let k = 0; k < 6; k++) { const e = 0.95 + k * 0.15; box(C, e, e + 0.11, n0 - 0.95, n0 - 0.15, 0, 0.07, 'wood', { tag: 'shower.duckboard' }); }
      box(C, 0.9, 1.85, n0 - 0.9, n0 - 0.82, 0, 0.04, 'wood', { tag: 'shower.duckboard' }); box(C, 0.9, 1.85, n0 - 0.28, n0 - 0.2, 0, 0.04, 'wood', { tag: 'shower.duckboard' });
      C.st.push({ id: 'shower', verb: 'use', at: [1.45, n0 - 0.55, 0.07], stand: [1.45, n0 - 0.55] }); }
    const zr = gableEC(C, e0, e1, n0, n1, eave, p, 0.25, 'roofA');
    C.dims = { w: 4, d: 3, h: +zr.toFixed(2), floor: fz }; C.door = { e: e0 + (doors[0][0] + doors[0][1]) / 2, n: n0, z: fz, facing: 'S' };
    doors.forEach(([u0, u1], i) => { const e = e0 + (u0 + u1) / 2; C.st.push({ id: (v === 1 && i === 2 ? 'toilet' : 'cubicle' + (i + 1)), verb: 'enter', at: [r3(e), n0, fz], stand: [r3(e), n0 - 0.8] }); });
  };
  K.cmbChangeHut = { label: 'A change hut', foot: [-2.05, 2.05, -1.55, 1.55] };

  /* ================================================================================================================================
     THE BANK AND THE SAND ========================================================================================================== */
  /* the stairs down the bank, along n from its head (north, high) to its foot (south, on the sand), laid on the bank's profile in segments
     { segs: [[kind, n0, n1, z0, z1, risers]], ground: [[n, z]] }, n0 the higher end: 'walk' boards across on sleepers, sloping with the ground; 'flight' plain
     treads on two stringers, open between (seen along the run, a riser stands edge on: the gap between treads is what marks each step); 'landing' level boards on posts. Posts every 1.4 m or so and a top rail each side,
     the whole length, open at both ends (no mid rail: seen along the run, the near one cut across every tread). Posts and piles stop at the bank's ground (ground, its profile from the head
     down): the sprite carries no ground to hide what would go under it */
  B.cmbBeachStairs = function (C) { const o = C.s.o, segs = o.segs, w = o.w || 1.4, hw = w / 2, m = 'deck', railPts = [], G = o.ground,
    gz = (n) => { for (let i = 0; i + 1 < G.length; i++) { const [na, za] = G[i], [nb, zb] = G[i + 1]; if (n <= na && n >= nb) return za + (zb - za) * (na - n) / (na - nb); } return n > G[0][0] ? G[0][1] : G[G.length - 1][1]; };
    for (const [kind, n0, n1, z0, z1, risers] of segs) {
      if (kind === 'walk') { const Q = [[-hw, n1, z1], [hw, n1, z1], [hw, n0, z0], [-hw, n0, z0]]; F(C, Q, m, { tag: 'stair.walk', tex: TEX.boardsE, uv: Q.map(q => [q[0], q[1]]) });
        for (const sg of [-1, 1]) { const Sd = sg < 0 ? [[-hw, n0, z0 - 0.08], [-hw, n1, z1 - 0.08], [-hw, n1, z1], [-hw, n0, z0]] : [[hw, n1, z1 - 0.08], [hw, n0, z0 - 0.08], [hw, n0, z0], [hw, n1, z1]]; F(C, Sd, m, { tag: 'stair.walk' }); }
        F(C, [[-hw, n1, z1 - 0.08], [hw, n1, z1 - 0.08], [hw, n1, z1], [-hw, n1, z1]], m, { tag: 'stair.walk' });
        const k = Math.max(2, Math.round((n0 - n1) / 1.4)); for (let i = 0; i <= k; i++) railPts.push([n0 + (n1 - n0) * i / k, z0 + (z1 - z0) * i / k]); }
      else if (kind === 'landing') { box(C, -hw, hw, n1, n0, z0 - 0.06, z0, m, { tag: 'stair.landing', topTex: TEX.boardsE, topB: 1 });
        for (const sg of [-1, 1]) for (const n of [n0, n1]) box(C, sg * (hw - 0.08) - 0.06, sg * (hw - 0.08) + 0.06, n - 0.06, n + 0.06, Math.min(gz(n), z0 - 0.12), z0 - 0.06, 'wood', { tag: 'stair.pile' });
        railPts.push([n0, z0], [n1, z0]); }
      else { const N = risers, tr = (n0 - n1) / N, rz = (z0 - z1) / N;
        for (let k = 0; k < N; k++) { const nA = n0 - k * tr, nB = nA - tr, zt = z0 - (k + 1) * rz;
          box(C, -hw, hw, nB + 0.045, nA - 0.045, zt - 0.05, zt, m, { tag: 'stair.tread', topB: 1 }); }
        for (const sg of [-1, 1]) stick(C, [sg * (hw + 0.04), n0 + 0.05, z0 - 0.08], [sg * (hw + 0.04), n1 - 0.05, z1 - 0.12], 0.13, m, { tag: 'stair.stringer' });
        const k = Math.max(2, Math.round((n0 - n1) / 1.3)); for (let i = 0; i <= k; i++) railPts.push([n0 - (n0 - n1) * i / k, z0 - (z0 - z1) * i / k]); } }
    const P = railPts.filter((q, i) => !i || Math.abs(q[0] - railPts[i - 1][0]) > 0.3);
    for (const sg of [-1, 1]) { const e = sg * (hw + 0.06);
      for (const [n, z] of P) box(C, e - 0.05, e + 0.05, n - 0.05, n + 0.05, Math.min(gz(n), z - 0.1), z + 1.02, m, { tag: 'stair.post' });
      for (let i = 0; i + 1 < P.length; i++) { const [na, za] = P[i], [nb, zb] = P[i + 1];
        stick(C, [e, na, za + 0.98], [e, nb, zb + 0.98], 0.08, m, { tag: 'stair.rail' }); } }
    const top = segs[0], foot = segs[segs.length - 1];
    C.st.push({ id: 'head', verb: 'descend', at: [0, top[1], top[3]], stand: [0, r3(top[1] + 0.7)] }, { id: 'foot', verb: 'climb', at: [0, foot[2], foot[4]], stand: [0, r3(foot[2] - 0.7)] });
    C.dims = { w: +(w + 0.22).toFixed(2), d: +(top[1] - foot[2]).toFixed(2), h: +(top[3] - foot[4] + 1.0).toFixed(2), floor: top[3] }; };
  K.cmbBeachStairs = { label: 'The beach stairs', foot: [-0.81, 0.81, -4.5, 4.5] };

  /* the lifeguard chair, its seat to the south: four white legs splayed out to a 1.4 m square at the sand, a ladder of rungs between the
     front legs, the footboard, the seat of boards at 1.9 m with its arms and its back, a red rescue tube hung on its west side */
  B.cmbLifeguardChair = function (C) { const zs = 1.9, b0 = 0.68, b1 = 0.36, L = (sg, sn) => stick(C, [sg * b0, sn * b0, 0], [sg * b1, sn * b1, zs], 0.09, 'trimW', { tag: 'chair.leg' });
    for (const sg of [-1, 1]) for (const sn of [-1, 1]) L(sg, sn);
    const at = (t, sg, sn) => [sg * (b0 + (b1 - b0) * t), sn * (b0 + (b1 - b0) * t), zs * t];
    for (const t of [0.3, 0.62]) { for (const sn of [-1, 1]) { const a = at(t, -1, sn), b = at(t, 1, sn); box(C, a[0], b[0], a[1] - 0.03, a[1] + 0.03, a[2] - 0.04, a[2] + 0.04, 'trimW', { tag: 'chair.brace' }); }
      for (const sg of [-1, 1]) { const a = at(t, sg, -1), b = at(t, sg, 1); box(C, a[0] - 0.03, a[0] + 0.03, a[1], b[1], a[2] - 0.04, a[2] + 0.04, 'trimW', { tag: 'chair.brace' }); } }
    for (let k = 1; k <= 6; k++) { const t = k / 7, a = at(t, -1, -1), b = at(t, 1, -1); box(C, a[0] + 0.04, b[0] - 0.04, a[1] - 0.03, a[1] + 0.03, a[2] - 0.025, a[2] + 0.025, 'trimW', { tag: 'chair.rung' }); }
    box(C, -0.5, 0.5, -0.62, -0.42, 1.28, 1.33, 'trimW', { tag: 'chair.footboard', topTex: TEX.boardsE });
    box(C, -0.46, 0.46, -0.4, 0.38, zs, zs + 0.06, 'trimW', { tag: 'chair.seat', topTex: TEX.boardsE });
    F(C, [[-0.46, 0.34, zs + 0.06], [0.46, 0.34, zs + 0.06], [0.46, 0.5, zs + 0.9], [-0.46, 0.5, zs + 0.9]], 'trimW', { tag: 'chair.back', tex: TEX.boardsE, uv: [[-0.46, 0], [0.46, 0], [0.46, 0.9], [-0.46, 0.9]] });
    for (const sg of [-1, 1]) { box(C, sg * 0.46 - 0.03, sg * 0.46 + 0.03, -0.4, 0.38, zs + 0.38, zs + 0.43, 'trimW', { tag: 'chair.arm' }); box(C, sg * 0.46 - 0.03, sg * 0.46 + 0.03, -0.38, -0.32, zs + 0.06, zs + 0.38, 'trimW', { tag: 'chair.arm' });
      stick(C, [sg * 0.46, 0.36, zs + 0.06], [sg * 0.46, 0.5, zs + 0.92], 0.06, 'trimW', { tag: 'chair.backPost' }); }
    box(C, -0.6, -0.5, -0.1, 0.04, 0.82, 1.62, 'red', { tag: 'chair.tube' }); stick(C, [-0.55, -0.03, 1.62], [-0.45, -0.03, 1.78], 0.025, 'iron', { tag: 'chair.strap' });
    C.dims = { w: 1.4, d: 1.4, h: 2.8, floor: zs }; C.st.push({ id: 'lookout', verb: 'sit', at: [0, 0, zs + 0.06], stand: [0, -1.1] }); };
  K.cmbLifeguardChair = { label: 'The lifeguard chair', foot: [-0.72, 0.72, -0.72, 0.72] };

  /* a beach umbrella, open: a white pole leaning 8 degrees to the south, its foot in the sand; a shallow canopy of eight gores in two
     colours turn about, a short valance round its rim, the finial. c A red and white, c B blue and yellow */
  const UMB = { A: ['red', 'trimW'], B: ['blue', 'yel'] }, TOWEL = { A: ['skyB', 'trimW'], B: ['butter', 'flyO'] };
  B.cmbBeachUmbrella = function (C) { const c = UMB[C.s.o.c || 'A'], t = 8 * Math.PI / 180, R = (p) => [p[0], p[1] * Math.cos(t) - p[2] * Math.sin(t), p[1] * Math.sin(t) + p[2] * Math.cos(t)];
    const r = 1.0, zr = 1.72, za = 2.0, zv = 1.62, k = 8, rim = (i, z) => { const a = (i + 0.5) / k * 2 * Math.PI; return R([Math.cos(a) * r, Math.sin(a) * r, z]); };
    stick(C, R([0, 0, 0]), R([0, 0, za + 0.08]), 0.04, 'trimW', { tag: 'umbrella.pole' });
    for (let i = 0; i < k; i++) { const j = (i + 1) % k, mat = c[i % 2]; F(C, [rim(i, zr), rim(j, zr), R([0, 0, za])], mat, { tag: 'umbrella.gore' });
      F(C, [rim(j, zr), rim(i, zr), R([0, 0, za - 0.03])], mat, { tag: 'umbrella.under', b: -2 });
      F(C, [rim(i, zv), rim(j, zv), rim(j, zr), rim(i, zr)], mat, { tag: 'umbrella.valance' }); F(C, [rim(j, zv), rim(i, zv), rim(i, zr), rim(j, zr)], mat, { tag: 'umbrella.valance', b: -2 }); }
    const f = R([0, 0, za]); box(C, f[0] - 0.04, f[0] + 0.04, f[1] - 0.04, f[1] + 0.04, f[2], f[2] + 0.1, 'trimW', { tag: 'umbrella.finial' });
    C.dims = { w: 2, d: 2, h: +(za + 0.1).toFixed(2), floor: 0 }; };
  K.cmbBeachUmbrella = { label: 'A beach umbrella', foot: [-0.05, 0.05, -0.05, 0.05] };
  /* a towel on the sand, its length along n: five bands across, the two colours turn about */
  B.cmbBeachTowel = function (C) { const c = TOWEL[C.s.o.c || 'A'], hw = 0.4, hl = 0.9, bands = [0, 0.3, 0.42, 1.38, 1.5, 1.8];
    for (let i = 0; i + 1 < bands.length; i++) flat(C, -hw, hw, -hl + bands[i], -hl + bands[i + 1], 0.012, c[i % 2], { tag: 'towel' });
    C.dims = { w: 0.8, d: 1.8, h: 0.012, floor: 0 }; C.st.push({ id: 'lie', verb: 'lie', at: [0, 0, 0.012], stand: [0.75, 0] }); };
  K.cmbBeachTowel = { label: 'A towel', foot: [-0.4, 0.4, -0.9, 0.9] };

  /* a 6 m run of snow fence along e: red-painted lath, 3.8 cm wide at 12.5 cm, wired at the foot, the middle and the head, stapled to four
     grey posts 2 m apart; the lath stands a hand off the sand */
  B.cmbDuneFence = function (C) { const L = 6, h = 1.2, z0 = 0.06, hl = L / 2;
    for (let e = -hl + 0.06; e < hl - 0.02; e += 0.125) box(C, e - 0.019, e + 0.019, -0.016, 0.016, z0, h - 0.02 + 0.04 * hr(Math.round(e * 8), 5), 'barn', { tag: 'fence.lath' });
    for (const z of [z0 + 0.12, 0.62, h - 0.12]) box(C, -hl, hl, -0.026, -0.016, z - 0.01, z + 0.01, 'galv', { tag: 'fence.wire' });
    for (const e of [-hl + 0.05, -1, 1, hl - 0.05]) box(C, e - 0.045, e + 0.045, 0.016, 0.106, 0, h + 0.08, 'deck', { tag: 'fence.post' });
    C.dims = { w: L, d: 0.12, h: h + 0.08, floor: 0 }; };
  K.cmbDuneFence = { label: 'A run of snow fence', foot: [-3, 3, -0.03, 0.11] };

  /* a float of the swimming line, riding the water (z 0 the water's face): a yellow float, a white band, its eye; with rope, the rope to
     the next float 8 m north lying on the water, a small float each metre, red and white turn about */
  B.cmbSwimBuoy = function (C) { const o = C.s.o;
    cyl(C, 0, 0, 0.25, 0, 0.16, 8, 'yel', { tag: 'buoy.body', noTop: true }); cyl(C, 0, 0, 0.255, 0.16, 0.21, 8, 'trimW', { tag: 'buoy.band' });
    cyl(C, 0, 0, 0.2, 0.21, 0.32, 8, 'yel', { tag: 'buoy.body' }); cyl(C, 0, 0, 0.04, 0.32, 0.4, 6, 'galv', { tag: 'buoy.eye' });
    if (o.rope) { const L = o.L || 8; stick(C, [0, 0.22, 0.02], [0, L - 0.22, 0.02], 0.035, 'cord', { tag: 'buoy.rope' });
      for (let k = 1; k < L; k++) cyl(C, 0, k, 0.07, 0, 0.09, 6, k % 2 ? 'red' : 'trimW', { tag: 'buoy.float' }); }
    C.dims = { w: 0.5, d: o.rope ? (o.L || 8) + 0.25 : 0.5, h: 0.4, floor: 0 }; };
  K.cmbSwimBuoy = { label: 'A float of the swimming line', foot: [-0.25, 0.25, -0.25, 0.25] };

  /* ================================================================================================================================
     THE POINT'S ROCK ============================================================================================================== */
  /* a ledge of red sandstone: slabs in flat beds, each bed's outline its own (convex) and set back from the one under it, its sides
     battered a little, so the ledge steps up in flat treads; v picks one of three shapes. Each bed's numbers: centre e, n; half-sizes a, b;
     corners; turn; from z0 to z1 */
  const LEDGES = [
    [[0, 0, 2.2, 1.45, 9, 0.14, 0.1, 0, 0.42], [-0.35, 0.25, 1.5, 1.0, 8, 0.12, 0.25, 0.42, 0.78], [-0.6, 0.35, 0.8, 0.55, 7, 0.1, 0.5, 0.78, 1.02]],
    [[0, 0, 2.6, 1.05, 10, 0.12, -0.12, 0, 0.32], [0.5, 0.15, 1.8, 0.75, 8, 0.12, -0.05, 0.32, 0.62], [0.9, 0.2, 0.9, 0.5, 7, 0.1, 0.15, 0.62, 0.84]],
    [[-0.9, 0.1, 1.2, 0.95, 8, 0.12, 0.3, 0, 0.55], [0.85, -0.15, 1.3, 1.0, 8, 0.12, -0.2, 0, 0.4], [-0.75, 0.25, 0.75, 0.6, 7, 0.1, 0.1, 0.55, 0.95], [0.95, 0, 0.8, 0.55, 7, 0.1, 0.4, 0.4, 0.66]],
  ];
  B.cmbLedge = function (C) { const v = C.s.o.v || 0, beds = LEDGES[v]; let w = 0, d = 0, h = 0;
    beds.forEach(([e, n, a, b, k, j, rot, z0, z1], i) => { slab(C, outline(e, n, a, b, k, j, rot, 17 * v + i), z0, z1, 0.06, 'redrock', 'ledge'); w = Math.max(w, Math.abs(e) + a); d = Math.max(d, Math.abs(n) + b); h = Math.max(h, z1); });
    C.dims = { w: +(2 * w).toFixed(2), d: +(2 * d).toFixed(2), h, floor: 0 }; };
  K.cmbLedge = { label: 'A sandstone ledge', foot: [-2.4, 2.4, -1.4, 1.4] };

  /* a run of the point's red bank: beds of sandstone 0.3 to 0.55 m thick up to the bank's height h, the two sandstones turn about (a
     fixed hash on seed picks), each bed's front set in or out of the face (n 0) by its own amount and broken every 0.7 to 1.4 m, at about half
     the breaks by a joint (a narrow face square to the run, lit or shaded hard), so the beds stand proud or shy of each other and their tops
     show as ledges; the upper beds shorten toward the ends, each by its own amount, so the face falls away into the slope each end in rock
     ledges; the turf of the bank's top over the top bed (whose front has no joints: the lip follows it), its lip a hand over the face. Back of the beds at n d */
  B.cmbBankFace = function (C) { const o = C.s.o, L = o.L || 20, d = o.d || 1, H = o.h || 3, seed = o.seed || 1, hl = L / 2;
    const beds = []; for (let z = 0, i = 0; z < H - 0.05; i++) { const t = Math.min(H - z, 0.3 + 0.25 * hr(i, seed)); beds.push({ z0: z, z1: H - z - t < 0.2 ? H : z + t }); z = beds[beds.length - 1].z1; }
    const nb = beds.length;
    beds.forEach((B_, i) => { B_.half = hl - 2.6 * Math.pow(Math.max(0, (B_.z0 / H - 0.25) / 0.75), 1.2) - 0.5 * hr(i, seed + 3); B_.off = i === nb - 1 ? -0.02 : -0.18 + 0.32 * hr(i, seed + 5); B_.mat = hr(i, seed + 9) < 0.4 ? 'redrockB' : 'redrock'; });
    beds.forEach((bd, i) => { const { z0, z1, half, off, mat } = bd, up = beds[i + 1], xs = [-half];
      while (xs[xs.length - 1] < half - 0.7) xs.push(Math.min(half, xs[xs.length - 1] + 0.7 + 0.7 * hr(xs.length, seed * 13 + i)));
      if (xs[xs.length - 1] < half) xs.push(half);
      const pt = xs.map((x, k) => [x, off - 0.32 * hr(k, seed * 7 + i) + (k === 0 || k === xs.length - 1 ? 0.12 : 0)]), fr = [pt[0]];
      for (let k = 1; k < pt.length; k++) { if (i < nb - 1 && k < pt.length - 1 && hr(k, seed * 11 + i) < 0.5 && pt[k][0] - pt[k - 1][0] > 0.4) fr.push([pt[k][0] - 0.12, pt[k - 1][1]]); fr.push(pt[k]); }
      bd.front = fr;
      for (let k = 0; k + 1 < fr.length; k++) { const a = fr[k], b = fr[k + 1], top = i === nb - 1;
        F(C, [[a[0], a[1], z0], [b[0], b[1], z0], [b[0], b[1], z1], [a[0], a[1], z1]], mat, { tag: 'bank.face' });
        F(C, [[a[0], a[1], z1], [b[0], b[1], z1], [b[0], d, z1], [a[0], d, z1]], top ? 'turf' : mat, { tag: top ? 'bank.turf' : 'bank.bed' }); }
      const A = fr[0], Z = fr[fr.length - 1];
      F(C, [[A[0], d, z0], [A[0], A[1], z0], [A[0], A[1], z1], [A[0], d, z1]], mat, { tag: 'bank.end' }); F(C, [[Z[0], Z[1], z0], [Z[0], d, z0], [Z[0], d, z1], [Z[0], Z[1], z1]], mat, { tag: 'bank.end' }); });
    // the turf's lip on the top bed, a hand proud of it and a hand deep
    const fr = beds[nb - 1].front;
    for (let k = 0; k + 1 < fr.length; k++) { const a = fr[k], b = fr[k + 1];
      F(C, [[a[0], a[1] - 0.08, H + 0.001], [b[0], b[1] - 0.08, H + 0.001], [b[0], d, H + 0.001], [a[0], d, H + 0.001]], 'turf', { tag: 'bank.turf' });
      F(C, [[a[0], a[1] - 0.08, H - 0.1], [b[0], b[1] - 0.08, H - 0.1], [b[0], b[1] - 0.08, H], [a[0], a[1] - 0.08, H]], 'turf', { tag: 'bank.lip' }); }
    C.dims = { w: L, d, h: H, floor: 0 }; C.beds = nb; };
  K.cmbBankFace = { label: 'A run of the point’s red bank', foot: [-10, 10, -0.4, 1] };

  /* ================================================================================================================================
     THE SECOND PASS (cmb-finish/): the beach's huts take the wind: paint thin, roofs mended; the canteen the one bright thing on the shore. ============== */
  const FN = root.CmbFinish, D = root.CmbDetails;
  FN.dress('cmbCanteen', (C) => { const shut = C.s.o.state === 'shut'; return { before: (C, from) => { for (let i = from; i < C.out.length; i++) if (C.out[i].tag === 'wall' && C.out[i].mat === 'clapW') C.out[i].mat = 'butter';
        if (shut) { for (let i = C.out.length - 1; i >= from; i--) if (/^(shutter|counter)/.test(C.out[i].tag) || C.out[i].tag === 'win.glass' && C.out[i].v.every(q => Math.abs(q[0]) < 1.4 && q[1] > 1.8)) C.out.splice(i, 1); } },
      finish: { seed: 601, age: 'tired', wear: 0.5, roof: 'asphalt', roofMat: 'rfAsphG', patch: 2, patchMat: 'rfAsphK', winMode: (q) => ({ what: 'shop', room: 'B' }) },
      extras: (C) => { D.vent(C, -1.7, -0.7, 4.15); D.stove(C, -0.3, 1.0, 4.1, 5.4); if (shut) { for (const s of [-1, 1]) { const a = s < 0 ? -1.2 : 0.02, b = a + 1.18; box(C, a, b, -2.05, -1.98, 1.08, 2.12, 'blue', { tag: 'shutter', s: { mat: 'blue', tex: TEX.plankV } }); stick(C, [a + 0.08, -2.07, 1.2], [b - 0.08, -2.07, 2.0], 0.09, 'trimW', { tag: 'shutter.brace' }); } box(C, -0.1, 0.1, -2.12, -2.05, 1.5, 1.66, 'iron', { tag: 'shutter.bar' }); D.lbox(C, D.frame('S', 0, -2), -1.24, 1.24, 0, 0.1, 1.0, 1.08, 'wood', { tag: 'counter' }); }
        else { // open: the striped blind out over the counter's ends, the board of prices, a crate of empties
          for (let i = 0; i < 6; i++) for (const s of [-1, 1]) { const a = s * (1.28 + i * 0.2), b = s * (1.28 + (i + 1) * 0.2); if (Math.abs(b) > 2.75) continue; F(C, [[Math.min(a, b), -2.95, 2.0], [Math.max(a, b), -2.95, 2.0], [Math.max(a, b), -2.02, 2.35], [Math.min(a, b), -2.02, 2.35]], i % 2 ? 'trimW' : 'red', { tag: 'awning' }); } for (const s of [-1, 1]) stick(C, [s * 2.35, -2.92, 1.98], [s * 2.35, -2.02, 1.62], 0.065, 'iron', { tag: 'awning.arm' });
          const M = D.frame('S', -2.35, -2); D.lbox(C, M, -0.32, 0.32, 0.02, 0.08, 0.75, 1.45, 'trimK', { tag: 'menu' }); for (let i = 0; i < 4; i++) D.lbox(C, M, -0.22, 0.02 + 0.06 * (i % 3), 0.08, 0.09, 0.87 + i * 0.13, 0.94 + i * 0.13, 'cuW', { tag: 'menu' }); for (const e of [-0.75, -0.45]) box(C, e, e + 0.16, -2.3, -2.14, 1.1, 1.36, e < -0.6 ? 'red' : 'yel', { tag: 'counter.bottle' }); } D.barrel(C, 2.62, -2.42, 0.03, 'signG', 'dark'); } }; });
  FN.dress('cmbChangeHut', (C) => { const v = C.s.o.v || 1; return { before: (C, from) => { for (let i = from; i < C.out.length; i++) if (C.out[i].tag === 'wall' && C.out[i].mat === 'clapW') C.out[i].mat = v === 1 ? 'wChalk' : 'aqua'; }, finish: { seed: 601 + v, age: 'old', wear: 0.7, sag: 0.05, roof: v === 1 ? 'cedar' : 'tar', patch: 2, moss: 0.2, winMode: (q, k) => ({ what: 'bare', room: ['A', '-', 'C'][k % 3] }) }, extras: (C) => { D.vent(C, v === 1 ? 0.9 : -0.8, -0.5, 3.15); if (v === 1) D.buoys(C, 'S', -1.9, -1.5, 1.95, [['red', 'trimW']]); } }; });

  root.CmbShorePieces = { revision: '1.0 (2026-12-05: Group D)', kinds: ['cmbCanteen', 'cmbChangeHut', 'cmbBeachStairs', 'cmbLifeguardChair', 'cmbBeachUmbrella', 'cmbBeachTowel', 'cmbDuneFence', 'cmbSwimBuoy', 'cmbLedge', 'cmbBankFace'],
    lib: { hutDoor, slab, outline, hull, hr }, UMB, TOWEL, LEDGES };
})(typeof globalThis !== 'undefined' ? globalThis : this);
