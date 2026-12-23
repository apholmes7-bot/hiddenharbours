/* RICE POINT, GROUP D: THE ROAD IN AND ITS HOUSES (globalThis.RptRoad).
   The pieces the Rice Point key scenes name with kit "RptRoad" (docs/design/rpt-key-scenes/rpt-key-scenes.json): the five houses
   along the road in, each on its lot in the ground plan (Assets/_Project/Data/Terrain/RicePointGround/plan.json, lots.houses),
   drawn to that lot's footprint. Drawn on RptHarbour's parts (rptHarbour.js: walls, roof, pane, door) through NmcStores' builder
   and CoastalPass, as groups A to C. Load nmc-set-pieces-kit/lib/weatherSky.js, nmc-set-pieces-kit/lib/coastalPass.js,
   plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first.

   Every house stands square to the grid and shows its roof and its south front, as the Nine Mile Creek houses do (the owner's
   ruling of 12-05); its door is on that front. Two lots face another way in the plan (the brook house west, the wharf house east):
   each is drawn to its footprint with its gable end to the south, and its door there. +e east, +n north, z up from the
   footprint's centre on its pad.
   The look is group A's: no keyline, no dither, flat stepped tones, texture only in flat shapes of two pixels or more (a shingle is
   a whole tone, a clapboard's lap shadow two pixels). Windows are single panes, lit by night in three warm steps (a blind's shadow
   across the head, the room, the lamp-lit middle); the night picture is that glass and nothing else. Each door has a lamp the game
   lights (the piece's lamp list); none is painted. No name boards: the houses' names are not decided.
   Every house is a residence with a kitchen and a bathroom (look rule): its rooms are in KINDS and in its sidecar. The wharf house
   is empty and boarded up today, so it has no night picture; its lived-in picture is a later stage's (KINDS.wharfHouse.stages).
   The camera sees the south front and the roof only, so the kitchen and bathroom windows, on the back and the sides, are listed, not drawn; the
   bathroom's plumbing vent shows through the roof of each.

   Pieces:  strandHouse . coveHouse . brookHouse . marshCottage . wharfHouse */
(function (root) {
  'use strict';
  const NS = root.NmcStores, RH = root.RptHarbour, RF = root.RptFinish; if (!NS || !RH || !RF) throw new Error('rptRoad.js: load plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first');
  const { F, box, cyl, fbox, lamp, wall, TEX, md, hsh } = NS.lib, B = NS.B, { turn, roof, door, walls, hole, PLK, PLKW, NET, buoy, coil, bench } = RH.lib, { ROOF, WALL, win, boarded } = RF, { flat, stick } = NS.lib, fl = Math.floor;
  const begin = (C) => [C.out.length, C.lamps.length, C.st.length];
  const end = (C, mark) => { for (let i = mark[0]; i < C.out.length; i++) { const f = C.out[i]; if (typeof f.tex === 'string') { if (!TEX[f.tex]) throw new Error('rptRoad: no texture ' + f.tex); f.tex = TEX[f.tex]; } }
    turn(C, mark[0], mark[1], mark[2], C.s.o.rot != null ? +C.s.o.rot : 0); };
  Object.assign(NS.RAMP, {
    rptBlue: ['#4f5f6b', '#5f717e', '#718592', '#8498a5', '#97abb7', '#aabdc8'],     // pale blue clapboard, salted
    rptButter: ['#7a6f4c', '#918560', '#a89b74', '#bdb189', '#cfc49e', '#ddd4b2'],   // pale yellow clapboard, faded
  });
  Object.assign(NS.RAMP, {
    rfGrass: ['#39422a', '#475134', '#566240', '#66734d', '#77845b', '#89956b'],      // rank grass
    rfStraw: ['#6a6040', '#7f744e', '#94885e', '#a89c70', '#bab083', '#ccc398'],
  });
  Object.assign(TEX, {
    /* shingles: courses of 0.3 m, the butt shadow two pixels, each shingle (about 0.34 wide, joints staggered) one whole tone,
       a few sun-bleached a step lighter; no joint lines */
    rptShingleT: (u, v) => { const r = fl(v / 0.3); if (md(v, 0.3) < 0.08) return -1; const k = fl((u + (r & 1) * 0.17) / 0.34); return hsh(k, r, 71) < 0.28 ? 1 : 0; },
    /* clapboard: 0.25 m to the weather, the lap shadow two pixels */
    rptClapT: (u, v) => md(v, 0.25) < 0.08 ? -1 : 0,
    rptFlat: () => 0,
  });

  // ---- house parts ----------------------------------------------------------------------------------------------------------------
  /* steps up to a door at floor fz: rises of about 0.2, treads of 0.3, centred on e, from the wall at n out to the south */
  function steps(C, e, w, n, fz, mat) { const k = Math.max(1, Math.round(fz / 0.2)), rise = fz / k;
    for (let i = 0; i < k; i++) box(C, e - w / 2, e + w / 2, n - 0.3 * (k - i), n, i * rise, (i + 1) * rise, mat || 'rptConc', { tag: 'house.step', top: mat || 'rptConc', topB: 1 }); }
  /* the lamp by a door: a small fixture on the wall, its lamp in the lamp list for the game to light */
  function doorLamp(C, e, n, z, dark) { box(C, e - 0.08, e + 0.08, n - 0.14, n, z - 0.14, z + 0.14, 'rptIron', { tag: 'house.lamp', noN: true }); if (!dark) lamp(C, e, n - 0.2, z - 0.05, '#ffd9a0', 0.45, 3.2); }
  /* the bathroom's plumbing vent: a short black pipe through the roof at (e, n), from z0 on the roof */
  function vent(C, e, n, z0) { cyl(C, e, n, 0.06, z0 - 0.2, z0 + 0.45, 6, 'rptIron', { tag: 'house.vent', top: 'rptIron' }); }
  /* a gable dormer on the south slope of a roof along e: its front wall at nf over [e0, e1] from the slope (zs) to its eave ze and
     its peak zr, a window in it, and its roof run back into the main roof (behind the main slope it is hidden) */
  function dormer(C, e0, e1, nf, zs, ze, zr, slope, side, roofMat, o) { const w = e1 - e0, em = (e0 + e1) / 2, ov = 0.15, back = nf + (zr - zs) / slope + 0.3;
    const Wd = wall(C, { a: [e0, nf], b: [e1, nf], out: [0, -1], z0: zs, top: ze, eave: ze, gable: [w / 2, zr], holes: [hole(o.u0, o.u1, o.z0, o.z1)], mat: side.mat, tex: side.tex, inMat: 'rptBoardG', t: 0.12, tag: 'dormer.front', revMat: 'rptTrim' });
    win(C, Wd, o.u0, o.u1, o.z0, o.z1, o.win);
    const s = (zr - ze) / (w / 2), zb = ze - ov * s + 0.05, zt = zr + 0.05;
    F(C, [[e0 - ov, nf - ov, zb], [em, nf - ov, zt], [em, back, zt], [e0 - ov, back, zb]], roofMat, { tag: 'dormer.roof', tex: o.roofTex, uv: [[nf, 0], [nf, 1], [back, 1], [back, 0]] });
    F(C, [[em, nf - ov, zt], [e1 + ov, nf - ov, zb], [e1 + ov, back, zb], [em, back, zt]], roofMat, { tag: 'dormer.roof', tex: o.roofTex, uv: [[nf, 1], [nf, 0], [back, 0], [back, 1]] });
    for (const [a, b] of [[[e0 - ov, nf - ov + 0.03, zb], [em, nf - ov + 0.03, zt]], [[em, nf - ov + 0.03, zt], [e1 + ov, nf - ov + 0.03, zb]]]) F(C, [a, b, [b[0], b[1], b[2] - 0.12], [a[0], a[1], a[2] - 0.12]], 'rptTrim', { tag: 'dormer.barge', b: -1 });
    box(C, e0 - 0.06, e0 + 0.06, nf - 0.06, nf + 0.06, zs, ze, 'rptTrim', { tag: 'dormer.corner' }); box(C, e1 - 0.06, e1 + 0.06, nf - 0.06, nf + 0.06, zs, ze, 'rptTrim', { tag: 'dormer.corner' }); }
  /* a shed hood over a door: out d from the wall at n, its high edge at z */
  function hood(C, e0, e1, n, z, d, mat) { F(C, [[e0, n - d, z - 0.22], [e1, n - d, z - 0.22], [e1, n, z], [e0, n, z]], mat, { tag: 'house.hood', tex: ROOF.tin({ seed: 2, w: 0.88, len: 0.9, rust: 0.4 }), uv: [[e0, 0], [e1, 0], [e1, d], [e0, d]] });
    box(C, e0, e1, n - d, n - d + 0.04, z - 0.36, z - 0.22, 'rptTrim', { tag: 'house.hood.fascia', b: -1 });
    for (const e of [e0 + 0.06, e1 - 0.06]) box(C, e - 0.04, e + 0.04, n - d + 0.1, n, z - 0.6, z - 0.3, 'rptTrim', { tag: 'house.hood.bracket' }); }

  /* a door's upper light, a letter plate, a handle: a house door, not a shed's */
  function hdoor(C, Wf, u0, u1, z0, z1, o) { o = o || {}; const M = Wf.M; door(C, Wf, u0, u1, z0, z1, { mat: o.mat, frame: o.frame || 'rptTrim', tex: PLK(o.seed || 3), knob: true });
    if (o.light !== false) { const a = u0 + 0.2, b = u1 - 0.2, c = z1 - 0.72, d = z1 - 0.2; F(C, [M(a, c, -0.035), M(b, c, -0.035), M(b, d, -0.035), M(a, d, -0.035)], 'rfPaneD', { tag: 'door.light', b: 0 }); F(C, [M(a, c, -0.03), M(b, c, -0.03), M(b, c + 0.24, -0.03), M(a, c + 0.24, -0.03)], 'rfCloth', { tag: 'door.light', b: -1 }); } }
  /* tall grass at a wall's foot: clumps of upright blades in three heights, each a flat shape two pixels wide or more */
  function grass(C, e0, e1, n, seed, h) { for (let e = e0, k = 0; e < e1; k++) { const w = 0.07 + 0.05 * fl(hsh(k, seed, 1) * 3), z = (h || 0.6) * (0.45 + 0.75 * hsh(k, seed, 2)), l = (hsh(k, seed, 3) - 0.5) * 0.24, m = hsh(k, seed, 4); F(C, [[e, n - 0.02 * (k % 3), 0], [e + w, n - 0.02 * (k % 3), 0], [e + w * 0.9 + l, n - 0.02 * (k % 3), z], [e + l, n - 0.02 * (k % 3), z]], m < 0.3 ? 'rfStraw' : 'rfGrass', { tag: 'house.grass', b: m < 0.55 ? -1 : m > 0.85 ? 1 : 0 }); e += w * (0.75 + 0.7 * hsh(k, seed, 5)); } }

  /* strandHouse: a storey-and-a-half Cape on the strand's bank top, 12 along e by 8, white shingles and green trim, black shingles on its
     roof. The body (12 x 6) carries a steep gable roof with two dormers on its south slope and a central brick chimney; across the middle
     of its south front a glassed sun porch (6.8 x 2), the house's way in, and it is full of seedlings: trays on a shelf the whole width of
     its glass, a watering can by the step. An old couple's house, kept up; a storm door, a radio aerial. */
  B.strandHouse = function (C) { const mk = begin(C), hw = 6, n0 = -2, n1 = 4, eave = 3.3, ridge = 7.0, fz = 0.45, side = { mat: 'rptWhite', tex: WALL.shingle({ seed: 3, age: 0, mat: 'rptWhite', mat2: 'rptWhite', foot: 0.8 }) };
    const RT = (seed) => ROOF.asphalt({ seed, c: 0.27, moss: 0.22, patches: seed === 5 ? [{ u0: 0.5, u1: 1.5, v0: 1.0, v1: 2.3, mat: 'rfTar' }] : [] });
    const W = walls(C, -hw, hw, n0, n1, 0, eave, { mat: side.mat, tex: side.tex, gable: ['E', 'W'], ridge, cornerMat: 'rptGreen', skirt: fz,
      holes: { S: [hole(0.7, 1.7, 0.95, 2.35), hole(10.3, 11.3, 0.95, 2.35)] } });
    win(C, W.S, 0.7, 1.7, 0.95, 2.35, { frame: 'rptGreen', dress: 'curtain', room: 'lit', seed: 2 }); win(C, W.S, 10.3, 11.3, 0.95, 2.35, { frame: 'rptGreen', dress: 'blind', pull: 0.5, room: 'dark', seed: 4 });
    const R = roof(C, -hw, hw, n0, n1, eave, ridge, 'e', 'rfAsph', RT(5), 0.3, { fascia: 'rptGreen' }), zr = (n) => eave + 0.05 + (n - n0) * R.slope;
    for (const ec of [-2.4, 2.4]) dormer(C, ec - 0.8, ec + 0.8, n0 + 0.9, zr(n0 + 0.9), zr(n0 + 0.9) + 1.35, zr(n0 + 0.9) + 1.9, R.slope, side, 'rfAsph', { u0: 0.35, u1: 1.25, z0: zr(n0 + 0.9) + 0.3, z1: zr(n0 + 0.9) + 1.15, roofTex: RT(8), win: { dress: 'curtain', cloth: 'rfClothB', room: ec < 0 ? 'dim' : 'dark', seed: ec < 0 ? 1 : 6 } });
    RF.chimney(C, -0.4, 0.4, 0.6, 1.4, 6.0, 7.5); vent(C, 4.2, 0.0, zr(0.0));
    stick(C, [5.2, 1.0, 6.9], [5.2, 1.0, 8.3], 0.07, 'rptIron', { tag: 'roofx.aerial' }); for (const [z, l] of [[8.2, 0.55], [7.95, 0.4], [7.7, 0.55]]) box(C, 5.2 - l, 5.2 + l, 0.97, 1.03, z, z + 0.08, 'rptIron', { tag: 'roofx.aerial' });
    // the sun porch: a shingled knee wall, four panels of glass and the door, under a shed roof off the body's front
    const pw = 3.4, pn = -4, pe = 2.6;
    const P = walls(C, -pw, pw, pn, n0, 0, pe, { mat: side.mat, tex: side.tex, cornerMat: 'rptGreen', skirt: fz,
      holes: { S: [hole(0.3, 1.3, 0.95, 2.3), hole(1.45, 2.45, 0.95, 2.3), hole(2.95, 3.85, fz, fz + 2.0), hole(4.35, 5.35, 0.95, 2.3), hole(5.5, 6.5, 0.95, 2.3)] } });
    [[0.3, 1.3], [1.45, 2.45], [4.35, 5.35], [5.5, 6.5]].forEach(([a, b], i) => win(C, P.S, a, b, 0.95, 2.3, { frame: 'rptGreen', sash: false, dress: 'bare', plants: true, bright: true, room: ['lit', 'lit', 'dim', 'dim'][i], seed: 3 + i * 5 }));
    hdoor(C, P.S, 2.95, 3.85, fz, fz + 2.0, { mat: 'rptGreen', frame: 'rptTrim', seed: 4 });
    F(C, [[-pw - 0.25, pn - 0.3, pe + 0.02], [pw + 0.25, pn - 0.3, pe + 0.02], [pw + 0.25, n0, 3.0], [-pw - 0.25, n0, 3.0]], 'rfAsph', { tag: 'porch.roof', tex: ROOF.asphalt({ seed: 31, c: 0.3 }), uv: [[-pw, 0], [pw, 0], [pw, 2.3], [-pw, 2.3]] });
    box(C, -pw - 0.25, pw + 0.25, pn - 0.3, pn - 0.26, pe - 0.12, pe + 0.02, 'rptGreen', { tag: 'porch.fascia', b: -1 });
    steps(C, 0, 1.3, pn, fz); doorLamp(C, 0.75, pn, fz + 2.1);
    // trays of seedlings hardening off along the porch's foot, and the can
    for (const [e, w] of [[-3.1, 0.8], [-2.15, 0.8], [1.35, 0.8], [2.3, 0.6]]) { box(C, e, e + w, pn - 0.42, pn - 0.1, 0, 0.16, 'rfCedarN', { tag: 'house.trays', top: 'soil' }); for (let i = 0; i * 0.2 < w - 0.12; i++) { const h = 0.12 + 0.14 * hsh(i, fl(e * 10), 3); box(C, e + 0.06 + i * 0.2, e + 0.18 + i * 0.2, pn - 0.34, pn - 0.2, 0.16, 0.16 + h, 'leaf', { tag: 'house.trays', b: i & 1 ? 0 : -1, top: 'leaf', topB: 1 }); } }
    cyl(C, 0.95, pn - 0.42, 0.13, 0, 0.28, 8, 'rfTin', { tag: 'house.can', top: 'rfTar' });
    C.door = { e: 0, n: pn, z: fz, facing: 'S' };
    end(C, mk); };

  /* coveHouse: a small bungalow on the cove's east bank, 9 along e by 7, pale blue clapboard chalked by the salt, a low roof of red
     standing seam gone pink and grey, a woodstove's stovepipe; a deck across its south front (2 m deep, on posts, railed) looks over the
     cove to the wharf, with a chair, an oar rack on the wall, and a life jacket over the rail; steps down at its east end. Somebody who
     is on the water every day. */
  B.coveHouse = function (C) { const mk = begin(C), hw = 4.5, n0 = -1.5, n1 = 3.5, eave = 3.0, ridge = 4.6, fz = 0.4, dn = -3.5;
    const W = walls(C, -hw, hw, n0, n1, 0, eave, { mat: 'rptBlue', tex: WALL.clap({ seed: 6, age: 1, c: 0.2, foot: 0 }), gable: ['E', 'W'], ridge, skirt: fz,
      holes: { S: [hole(2.0, 2.9, fz, fz + 2.0), hole(4.4, 6.6, fz + 0.6, fz + 1.9), hole(7.3, 8.2, fz + 0.8, fz + 1.9)] } });
    hdoor(C, W.S, 2.0, 2.9, fz, fz + 2.0, { mat: 'prodY', seed: 7 }); win(C, W.S, 4.4, 6.6, fz + 0.6, fz + 1.9, { sash: false, dress: 'curtain', cloth: 'rfClothR', room: 'lit', bright: true, seed: 3 }); win(C, W.S, 7.3, 8.2, fz + 0.8, fz + 1.9, { dress: 'blind', cloth: 'rfCloth', pull: 0.6, room: 'dim', seed: 2 });
    const R = roof(C, -hw, hw, n0, n1, eave, ridge, 'e', 'rfRed', ROOF.seam({ seed: 8, w: 0.5, worn: 0.24 }), 0.35), zr = (n) => eave + 0.05 + (n - n0) * R.slope;
    RF.pipe(C, 2.6, 0.6, zr(0.6), zr(0.6) + 0.9); vent(C, -3.0, 0.2, zr(0.2)); RF.gutter(C, -hw - 0.2, hw + 0.2, n0 - 0.35, eave - 0.14, { sag: 0.05 });
    // the deck: boards at the floor, its fascia, posts under, a railing round it with a gap at the steps
    box(C, -hw, hw, dn, n0, fz - 0.2, fz, 'rptCreo', { tag: 'deck.fascia', noTop: true }); box(C, -hw + 0.2, hw - 0.2, dn + 0.35, dn + 0.4, 0, fz - 0.2, 'rfTar', { tag: 'deck.under', b: -1, noTop: true });
    F(C, [[-hw, dn, fz], [hw, dn, fz], [hw, n0, fz], [-hw, n0, fz]], 'rptDeck', { tag: 'deck.boards', tex: RF.planks({ seed: 5, w: 0.2, len: 2.6, share: 0.16, mat2: 'rfNew' }), uv: [[dn, -hw], [dn, hw], [n0, hw], [n0, -hw]] });
    for (const e of [-hw + 0.1, -1.5, 1.5, hw - 0.1]) box(C, e - 0.08, e + 0.08, dn + 0.05, dn + 0.21, 0, fz - 0.2, 'rptCreo', { tag: 'deck.post' });
    // on it: a chair, a crate for a table, oars on pegs by the door, a coil
    chair(C, -0.3, n0 - 0.75, fz, 'rfClothB'); box(C, 0.45, 0.85, n0 - 0.9, n0 - 0.5, fz, fz + 0.4, 'rfCedarN', { tag: 'deck.crate', tex: PLK(2), top: 'rfNew' }); cyl(C, 0.65, n0 - 0.7, 0.08, fz + 0.4, fz + 0.52, 6, 'rptWhite', { tag: 'deck.mug' });
    for (const k of [0, 1]) { const z = fz + 1.5 + k * 0.22; box(C, -4.3, -2.75, n0 - 0.1, n0 - 0.03, z, z + 0.08, 'rfNew', { tag: 'deck.oars' }); box(C, -4.38, -3.95, n0 - 0.12, n0 - 0.05, z - 0.05, z + 0.13, k ? 'rfClothR' : 'rptWhite', { tag: 'deck.oars' }); }
    for (let i = 0; i < 3; i++) box(C, 2.6 + i * 0.42, 2.9 + i * 0.42, n0 - 0.42, n0 - 0.12, fz, fz + 0.28, 'rptOchre', { tag: 'deck.pots', top: 'leaf', topB: i - 1 });
    const rh = fz + 0.9, rail = (e0, e1, n) => { box(C, e0, e1, n - 0.05, n + 0.05, rh - 0.08, rh, 'rptTrim', { tag: 'deck.rail', top: 'rptTrim', topB: 1 }); box(C, e0, e1, n - 0.03, n + 0.03, rh - 0.5, rh - 0.42, 'rptTrim', { tag: 'deck.rail', b: -1 }); };
    for (const e of [-hw + 0.04, -2.2, 0.0, 2.2]) box(C, e - 0.05, e + 0.05, dn, dn + 0.1, fz, rh, 'rptTrim', { tag: 'deck.post' });
    box(C, 3.3, 3.4, dn, dn + 0.1, fz, rh, 'rptTrim', { tag: 'deck.post' }); box(C, hw - 0.1, hw, dn, dn + 0.1, fz, rh, 'rptTrim', { tag: 'deck.post' }); rail(-hw, 3.4, dn + 0.05);
    for (const e of [-hw + 0.05, hw - 0.05]) box(C, e - 0.05, e + 0.05, dn, n0, rh - 0.08, rh, 'rptTrim', { tag: 'deck.rail', top: 'rptTrim', topB: 1 });
    box(C, -1.75, -1.25, dn - 0.06, dn + 0.14, rh - 0.42, rh + 0.05, 'prodO', { tag: 'deck.jacket', topB: 1, tex: RF.make((u, v) => [md(u, 0.17) < 0.06 ? -1 : 0, null]) });
    box(C, 3.4, hw, dn - 0.9, dn, 0, fz / 2, 'rptCreo', { tag: 'deck.step', top: 'rptDeck', topB: 1 }); box(C, 3.4, hw, dn - 0.45, dn, fz / 2, fz - 0.05, 'rptCreo', { tag: 'deck.step', top: 'rptDeck', topB: 1 });
    doorLamp(C, -1.3, n0, fz + 2.1);
    C.door = { e: -2.05, n: n0, z: fz, facing: 'S' };
    end(C, mk); };
  /* a deck chair: a sling between two frames */
  function chair(C, e, n, z, mat) { for (const s of [-0.3, 0.3]) { box(C, e + s - 0.035, e + s + 0.035, n - 0.32, n + 0.28, z + 0.3, z + 0.38, 'rfNew', { tag: 'house.chair' }); box(C, e + s - 0.035, e + s + 0.035, n - 0.32, n - 0.25, z, z + 0.38, 'rfNew', { tag: 'house.chair', b: -1 }); box(C, e + s - 0.035, e + s + 0.035, n + 0.22, n + 0.29, z, z + 0.95, 'rfNew', { tag: 'house.chair' }); }
    F(C, [[e - 0.27, n - 0.28, z + 0.34], [e + 0.27, n - 0.28, z + 0.34], [e + 0.27, n + 0.1, z + 0.28], [e - 0.27, n + 0.1, z + 0.28]], mat, { tag: 'house.chair' }); F(C, [[e - 0.27, n + 0.1, z + 0.28], [e + 0.27, n + 0.1, z + 0.28], [e + 0.27, n + 0.24, z + 0.95], [e - 0.27, n + 0.24, z + 0.95]], mat, { tag: 'house.chair', b: 1 }); }

  /* brookHouse: a net-mender's house north of the road at the brook wood's edge, 7 along e by 10. The house proper is the west part (4.5
     wide): a storey and a half of grey shingles, its gable end and door to the south, cedar on the roof with moss from the wood. Against
     its east wall stands the lean-to where the mending is done (2.5 wide): a tin roof falling east, its whole front open under a beam,
     net hung in it from end to end, twine on the wall, a stool. Its lot faced west in the plan: square to the grid the door is on the
     south front, the drive coming up its west side to it. */
  B.brookHouse = function (C) { const mk = begin(C), hw = 3.5, hd = 5, hx = 1.0, eave = 3.4, ridge = 6.6, fz = 0.45, mid = (hx - hw) / 2;
    const W = walls(C, -hw, hx, -hd, hd, 0, eave, { mat: 'rptShingle', tex: WALL.shingle({ seed: 12, age: 1, mat: 'rptShingle', mat2: 'rfCedarW', share: 0.14, foot: 0.8 }), gable: ['S', 'N'], ridge, skirt: fz,
      holes: { S: [hole(0.8, 1.7, fz, fz + 2.0), hole(2.75, 3.75, 0.95, 2.35), hole(1.8, 2.7, 4.0, 5.2)] } });
    hdoor(C, W.S, 0.8, 1.7, fz, fz + 2.0, { mat: 'rfClothB', seed: 5 }); win(C, W.S, 2.75, 3.75, 0.95, 2.35, { dress: 'net', room: 'lit', seed: 3 }); win(C, W.S, 1.8, 2.7, 4.0, 5.2, { dress: 'blind', pull: 0.35, cloth: 'rfClothR', room: 'dark', seed: 7 });
    const R = roof(C, -hw, hx, -hd, hd, eave, ridge, 'n', 'rfCedar', ROOF.cedar({ seed: 15, c: 0.3, w: 0.95, butt: 0.08, moss: 0.7, mossTop: 2.6 }), 0.3), zr = (e) => eave + 0.05 + ((hx + hw) / 2 - Math.abs(e - mid)) * R.slope;
    RF.chimney(C, mid - 0.4, mid + 0.4, 2.6, 3.4, 6.0, 7.5); vent(C, 0.1, -1.0, zr(0.1)); RF.roofLadder(C, [-hw + 0.1, -1.2, zr(-hw + 0.1) + 0.06], [mid - 0.2, -1.2, zr(mid - 0.2) + 0.06], [0, 1]);
    // the lean-to: posts, a beam, its back and side boarded, its roof falling east
    const ln0 = -4.2, ln1 = 3.4, zh = 3.15, zl = 2.35; box(C, hx, hw, ln1 - 0.1, ln1, 0, zl, 'rptBoardG', { tag: 'lean.back', b: -1 }); box(C, hw - 0.1, hw, ln0, ln1, 0, zl, 'rptBoardG', { tag: 'lean.side', tex: WALL.vboard({ seed: 4, age: 2 }) });
    F(C, [[hx, ln1 - 0.12, 0], [hw - 0.1, ln1 - 0.12, 0], [hw - 0.1, ln1 - 0.12, zl], [hx, ln1 - 0.12, zh]], 'rfPaneD', { tag: 'lean.dark', b: -1 }); F(C, [[hx, ln0 + 1.3, 0], [hw - 0.1, ln0 + 1.3, 0], [hw - 0.1, ln0 + 1.3, zl], [hx, ln0 + 1.3, zh]], 'rfTar', { tag: 'lean.dark', b: -1 });
    for (const e of [hx + 0.12, hw - 0.1]) box(C, e - 0.1, e + 0.1, ln0 - 0.02, ln0 + 0.18, 0, e < 2 ? zh - 0.25 : zl - 0.02, 'rfBare', { tag: 'lean.post' }); stick(C, [hx, ln0 + 0.06, zh - 0.2], [hw + 0.1, ln0 + 0.06, zl - 0.08], 0.2, 'rfBare', { tag: 'lean.beam' });
    const lt = ROOF.tin({ seed: 41, w: 1.4, rib: 0.1, len: 1.5, rust: 0.5 }), L = Math.hypot(hw + 0.3 - hx, zh - zl); F(C, [[hw + 0.3, ln0 - 0.35, zl], [hw + 0.3, ln1 + 0.2, zl], [hx, ln1 + 0.2, zh], [hx, ln0 - 0.35, zh]], 'rfTin', { tag: 'lean.roof', tex: lt, uv: [[ln0, 0], [ln1, 0], [ln1, L], [ln0, L]] });
    F(C, [[hx, ln0 - 0.33, zh - 0.12], [hw + 0.3, ln0 - 0.33, zl - 0.12], [hw + 0.3, ln0 - 0.33, zl], [hx, ln0 - 0.33, zh]], 'rfBare', { tag: 'lean.barge' });
    // in it: the net being mended, hung from the beam in two bights, one heap on the floor, the stool and twine cones on a shelf
    F(C, [[hx + 0.35, ln0 + 0.32, 0.55], [hx + 1.0, ln0 + 0.32, 0.2], [hx + 1.55, ln0 + 0.32, 0.75], [hx + 1.7, ln0 + 0.32, 2.3], [hx + 0.95, ln0 + 0.32, 2.2], [hx + 0.3, ln0 + 0.32, 2.75]], 'rfNetG', { tag: 'lean.net', tex: NET(3), uv: [[0, 0.4], [0.65, 0], [1.2, 0.6], [1.4, 2], [0.6, 1.9], [0, 2.5]] });
    for (const [r, z] of [[0.42, 0.18], [0.3, 0.34]]) cyl(C, hw - 0.62, ln0 + 0.45, r, 0, z, 8, 'rfNetO', { tag: 'lean.net', top: 'rfNetO', topB: 1 });
    box(C, hx + 0.12, hx + 0.42, ln0 - 0.25, ln0 + 0.05, 0.38, 0.45, 'rfNew', { tag: 'lean.stool' }); for (const a of [hx + 0.16, hx + 0.34]) box(C, a, a + 0.065, ln0 - 0.2, ln0 - 0.13, 0, 0.38, 'rfNew', { tag: 'lean.stool', b: -1 });
    hood(C, -hw + 0.6, -hw + 1.9, -hd, fz + 2.45, 0.5, 'rfTin'); steps(C, -hw + 1.25, 1.2, -hd, fz); doorLamp(C, -hw + 2.05, -hd, fz + 2.1);
    [['prodO', 'rptWhite'], ['rptWhite', 'rfClothB']].forEach(([a, b], i) => buoy(C, -hw + 0.24 + i * 0.27, -hd - 0.13, 1.3 - i * 0.2, a, b));
    C.door = { e: -hw + 1.25, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  /* marshCottage: a fisherman's cottage on the bank over the cove head's marsh, 8 along e by 6, red ochre shingles and white trim, its back
     to the road and its front to the marsh: the door in the middle under a hood, a window either side, one small dormer over the door, a
     chimney at the west end of the ridge. Its roof is being done over from the east by one man in his spare time: half is new cedar,
     yellow as butter, half the old silver, with a stepped edge where he stopped, his staging plank and ladder still up. */
  B.marshCottage = function (C) { const mk = begin(C), hw = 4, hd = 3, eave = 2.9, ridge = 5.4, fz = 0.4, side = { mat: 'rptOchre', tex: WALL.shingle({ seed: 22, age: 1, mat: 'rptOchre', mat2: 'rfBare', share: 0.05, foot: 0.7, patches: [{ u0: 7.0, u1: 8, v0: 0.4, v1: 1.4, mat: 'rfCedarN' }] }) };
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: side.mat, tex: side.tex, gable: ['E', 'W'], ridge, cornerMat: 'rptWhite', skirt: fz,
      holes: { S: [hole(3.55, 4.45, fz, fz + 2.0), hole(1.2, 2.2, 0.9, 2.2), hole(5.8, 6.8, 0.9, 2.2)] } });
    hdoor(C, W.S, 3.55, 4.45, fz, fz + 2.0, { mat: 'rptWhite', frame: 'rptWhite', seed: 2 });
    win(C, W.S, 1.2, 2.2, 0.9, 2.2, { frame: 'rptWhite', dress: 'curtain', cloth: 'rfCloth', room: 'lit', seed: 5 }); win(C, W.S, 5.8, 6.8, 0.9, 2.2, { frame: 'rptWhite', dress: 'net', room: 'dim', cloth: 'rfClothB', seed: 9 });
    const st = [[0.9, 0, 0.75], [0.55, 0.75, 1.5], [1.2, 1.5, 2.0], [1.75, 2.0, 2.75], [2.3, 2.75, 5]].map(([u, a, b]) => ({ u0: u, u1: 9, v0: a, v1: b, mat: 'rfCedarN' }));
    const R = roof(C, -hw, hw, -hd, hd, eave, ridge, 'e', 'rfCedar', ROOF.cedar({ seed: 24, c: 0.25, moss: 0.35, patches: st, gone: [{ u0: 1.0, u1: 2.3, v0: 2.75, v1: 3.3, p: 0.8 }] }), 0.3, { fascia: 'rptWhite', cap: 'rfBare' }), zr = (n) => eave + 0.05 + (n + hd) * R.slope, nf = -hd + 0.75;
    dormer(C, -0.65, 0.65, nf, zr(nf), zr(nf) + 1.0, zr(nf) + 1.4, R.slope, side, 'rfCedar', { u0: 0.3, u1: 1.0, z0: zr(nf) + 0.25, z1: zr(nf) + 0.85, roofTex: ROOF.cedar({ seed: 9 }), win: { dress: 'bare', room: 'dark', sash: false, frame: 'rptWhite' } });
    RF.chimney(C, -2.9, -2.3, -0.3, 0.3, 4.6, 6.0); vent(C, -1.6, -0.8, zr(-0.8));
    RF.roofLadder(C, [2.75, -hd + 0.15, zr(-hd + 0.15) + 0.06], [2.75, -0.3, zr(-0.3) + 0.06], [1, 0], { mat: 'rfNew' }); box(C, 1.5, 3.7, -1.55, -1.25, zr(-1.4) + 0.05, zr(-1.4) + 0.17, 'rfNew', { tag: 'roofx.staging', top: 'rfNew', topB: 1 }); box(C, 1.75, 2.3, -1.5, -1.25, zr(-1.4) + 0.17, zr(-1.4) + 0.42, 'rfCedarN', { tag: 'roofx.staging', tex: PLK(3) });
    hood(C, -0.65, 0.65, -hd, fz + 2.45, 0.5, 'rfTin'); steps(C, 0, 1.2, -hd, fz); doorLamp(C, 0.85, -hd, fz + 2.1);
    C.door = { e: 0, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  /* wharfHouse: the old buyer's house at the slip's head, two storeys, 7 along e by 8, pale yellow clapboard gone to the wood in long
     patches, its gable end to the south: the door under a hood and two windows below, three above, a small attic window in the gable, a
     white belt between the storeys; a chimney near the ridge's north end. Its lot faced east, to the yard, in the plan: square to the
     grid its door is on the south front, 4.5 m off the yard's north edge.
     Today it is boarded up: planks across every window, one hung loose by a nail, a pane showing broken behind another; two planks
     across the door; shingles gone from its roof and a bird's nest of moss by the eaves; the gutter down at one end; tall grass at the
     step. o.stage 'bunkhouse' draws the package's stage 2, reopened as the crew's bunkhouse: the same house with its walls painted, the
     roof patched, curtains and blinds, boots on the step. The two are the same size and pivot (both keep the taller's outline). */
  B.wharfHouse = function (C) { const mk = begin(C), hw = 3.5, hd = 4, eave = 5.6, ridge = 8.0, fz = 0.5, lived = C.s.o.stage === 'bunkhouse';
    const up = [[1.0, 2.0], [3.0, 4.0], [5.0, 6.0]], runs = lived ? [] : [{ u: 1.5, z: 3.5, len: 1.0, w: 0.3 }, { u: 5.5, z: 3.5, len: 0.9, w: 0.4 }, { u: 6.6, z: 5.5, len: 3.4, w: 0.36, mat: 'rfMoss' }, { u: 3.5, z: 6.0, len: 1.0, w: 0.26 }];
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptButter', tex: WALL.clap({ seed: 18, age: lived ? 0 : 2, c: 0.22, foot: lived ? 0.5 : 1.0, runs }), gable: ['S', 'N'], ridge, skirt: fz,
      holes: { S: [hole(0.8, 1.7, fz, fz + 2.0), hole(3.0, 4.0, 1.0, 2.4), hole(5.0, 6.0, 1.0, 2.4)].concat(up.map(([a, b]) => hole(a, b, 3.6, 4.9)), [hole(3.15, 3.85, 6.15, 6.85)]) } });
    hdoor(C, W.S, 0.8, 1.7, fz, fz + 2.0, { mat: lived ? 'rptOchre' : 'rptGreen', seed: 6, light: lived });
    if (lived) { win(C, W.S, 3.0, 4.0, 1.0, 2.4, { dress: 'curtain', cloth: 'rfClothR', room: 'lit', seed: 2 }); win(C, W.S, 5.0, 6.0, 1.0, 2.4, { dress: 'net', room: 'lit', seed: 4 });
      [['blind', 'dim'], ['curtain', 'lit'], ['blind', 'dark']].forEach(([d, r], i) => win(C, W.S, up[i][0], up[i][1], 3.6, 4.9, { dress: d, room: r, cloth: i === 1 ? 'rfClothB' : 'rfCloth', pull: 0.5 + i * 0.2, seed: 6 + i })); win(C, W.S, 3.15, 3.85, 6.15, 6.85, { sash: false, dress: 'bare', room: 'dim' }); }
    else { boarded(C, W.S, 3.0, 4.0, 1.0, 2.4, { seed: 2 }); boarded(C, W.S, 5.0, 6.0, 1.0, 2.4, { seed: 5, loose: 3, cracked: 1 }); up.forEach(([a, b], i) => boarded(C, W.S, a, b, 3.6, 4.9, { seed: 8 + i * 3, skip: i === 1 ? 2 : -1, cracked: i === 1 })); boarded(C, W.S, 3.15, 3.85, 6.15, 6.85, { seed: 20 });
      for (const [z, t, m] of [[1.15, 0.12, 'rfBare'], [1.85, -0.1, 'rptBoardG']]) F(C, [W.S.M(0.62, z, 0.08), W.S.M(1.88, z + t, 0.08), W.S.M(1.88, z + t + 0.2, 0.08), W.S.M(0.62, z + 0.2, 0.08)], m, { tag: 'door.board' }); }
    fbox(C, W.S.M, 0, 2 * hw, 3.0, 3.12, 0.0, 0.06, 'rptTrim', { tag: 'wall.belt' });
    const R = roof(C, -hw, hw, -hd, hd, eave, ridge, 'n', 'rfAsph', ROOF.asphalt({ seed: 26, c: 0.32, w: 0.95, butt: 0.08, moss: lived ? 0.1 : 0.6, patches: lived ? [{ u0: -2.6, u1: -0.4, v0: 1.2, v1: 2.6, mat: 'rfTar' }] : [], gone: lived ? [] : [{ u0: -2.6, u1: -0.4, v0: 1.2, v1: 2.6, p: 0.75 }, { u0: 1.4, u1: 2.8, v0: 0, v1: 0.9, p: 0.7 }] }), 0.3), zr = (e) => eave + 0.05 + (hw - Math.abs(e)) * R.slope;
    if (!lived) { const a = [2.05, 3.05], z = (e) => zr(e) + 0.05; F(C, [[a[1], -3.0, z(a[1])], [a[1], -1.5, z(a[1])], [a[0], -1.5, z(a[0])], [a[0], -3.0, z(a[0])]], 'rfTinR', { tag: 'roofx.tin', tex: ROOF.tin({ seed: 2, w: 1.5, rib: 0.1, rust: 0.7 }), uv: [[0, 0], [1.5, 0], [1.5, 1.2], [0, 1.2]] }); }
    RF.chimney(C, -0.35, 0.35, 1.9, 2.6, 7.4, 8.5); vent(C, 1.9, -0.8, zr(1.9)); if (lived) RF.pipe(C, -1.6, -1.2, zr(-1.6), zr(-1.6) + 0.9);
    hood(C, -hw + 0.6, -hw + 1.9, -hd, fz + 2.45, 0.5, 'rfTin'); steps(C, -hw + 1.25, 1.2, -hd, fz); doorLamp(C, -hw + 2.05, -hd, fz + 2.1, !lived);
    if (lived) { for (const [e, m] of [[-2.7, 'rptIron'], [-2.45, 'rptIron'], [-1.35, 'yel']]) { box(C, e, e + 0.16, -hd - 0.24, -hd - 0.08, fz * (e > -1.6 ? 0 : 1), fz * (e > -1.6 ? 0 : 1) + 0.34, m, { tag: 'house.boots' }); } bench(C, -0.4, 1.4, -hd - 0.1, 0.44, { mat: 'rfNew' }); }
    else { grass(C, -hw - 0.05, -2.95, -hd - 0.12, 3, 0.75); grass(C, -1.6, hw, -hd - 0.12, 5, 0.6); grass(C, -2.95, -1.55, -hd - 0.66, 9, 0.42); }
    C.door = { e: -hw + 1.25, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  // ---- sizes, feet and households (metres about the ground point, square to the grid) ---------------------------------------------
  // era (round 7): the Cape, the storey-and-a-half, the cottage and the old buyer's house are rustic; the cove house, a 1960s
  // bungalow with a picture window, is mid. All keep a warm incandescent door lamp.
  const KINDS = {
    strandHouse: { label: 'The strand house', size: [12, 8, 7.5], foot: [-6, 6, -4, 4], building: true, era: 'rustic',
      residence: { windows: 6, kitchen: true, bathroom: true, rooms: 'the porch (glassed, the way in); parlour and dining room to the front; the kitchen at the back by the back door (north), its window over the sink; the bathroom off the back hall (a small window on the east side); two bedrooms in the half storey under the dormers' } },
    coveHouse: { label: 'The cove house', size: [9, 7, 5.1], foot: [-4.5, 4.5, -3.5, 3.5], building: true, era: 'mid',
      residence: { windows: 2, kitchen: true, bathroom: true, rooms: 'the living room behind the picture window (the woodstove); the kitchen at the back by the back door; the bathroom between the two bedrooms (a small window on the east side); the deck to the front' } },
    brookHouse: { label: 'The brook house', size: [7, 10, 7.5], foot: [-3.5, 3.5, -5, 5], building: true, era: 'rustic',
      residence: { windows: 1, kitchen: true, bathroom: true, rooms: 'the front room and the stair at the south end; the kitchen behind, its window and back door to the brook wood (west); the bathroom at the north end; two bedrooms in the half storey, one under the gable window' } },
    marshCottage: { label: 'The marsh cottage', size: [8, 6, 6], foot: [-4, 4, -3, 3], building: true, era: 'rustic',
      residence: { windows: 2, kitchen: true, bathroom: true, rooms: 'one room across the front over the marsh (the stove at the west end); the kitchen at the back by the door to the road; a small bathroom beside it; a bedroom in the loft under the dormer' } },
    wharfHouse: { label: 'The wharf house', size: [7, 8, 8.5], foot: [-3.5, 3.5, -4, 4], building: true, era: 'rustic',
      residence: { windows: 0, kitchen: true, bathroom: true, rooms: 'the front hall and the old buyer\'s office to the front; the kitchen at the back, its window to the slip; three bedrooms and the bathroom upstairs (its window on the east side); the attic under the gable window',
        note: 'Boarded up and empty today, as the ground plan has it (lot.rpt_wharf_house): boards over every window, no window glows and its door lamp is dark. It reopens as the crew\'s bunkhouse at the package\'s stage 2: that picture is stages.bunkhouse.' },
      /* a later stage's picture, drawn under its own name beside today's (bake.cjs): the same size and pivot, for the game to swap in */
      stages: { bunkhouse: { stage: 2, label: 'The wharf house, reopened as the crew\'s bunkhouse', options: { stage: 'bunkhouse' },
        when: 'the ground package\'s stage 2: lot.rpt_wharf_house reopened as the crew\'s bunkhouse (plan.json, the lot\'s stage2)',
        residence: { windows: 5, note: 'The crew\'s bunkhouse, lived in: five of its six front windows glow by night (its night picture) and its door lamp is lit.' } } } },
  };
  for (const k in KINDS) NS.KINDS[k] = { label: KINDS[k].label, foot: KINDS[k].foot || [0, 0, 0, 0] };
  root.RptRoad = { revision: '1.2 (Rice Point group D, 12-05: the wharf house boarded today, the bunkhouse at stage 2; house eras)', kinds: Object.keys(KINDS), KINDS };
})(typeof globalThis !== 'undefined' ? globalThis : this);
