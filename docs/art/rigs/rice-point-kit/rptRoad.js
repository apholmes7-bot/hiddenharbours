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
  const NS = root.NmcStores, RH = root.RptHarbour; if (!NS || !RH) throw new Error('rptRoad.js: load plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first');
  const { F, box, cyl, fbox, lamp, wall, TEX, md, hsh } = NS.lib, B = NS.B, { turn, roof, pane, door, walls, hole } = RH.lib, fl = Math.floor;
  const begin = (C) => [C.out.length, C.lamps.length, C.st.length];
  const end = (C, mark) => { for (let i = mark[0]; i < C.out.length; i++) { const f = C.out[i]; if (typeof f.tex === 'string') { if (!TEX[f.tex]) throw new Error('rptRoad: no texture ' + f.tex); f.tex = TEX[f.tex]; } }
    turn(C, mark[0], mark[1], mark[2], C.s.o.rot != null ? +C.s.o.rot : 0); };
  Object.assign(NS.RAMP, {
    rptBlue: ['#4f5f6b', '#5f717e', '#718592', '#8498a5', '#97abb7', '#aabdc8'],     // pale blue clapboard, salted
    rptButter: ['#7a6f4c', '#918560', '#a89b74', '#bdb189', '#cfc49e', '#ddd4b2'],   // pale yellow clapboard, faded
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
  /* boards over a window (an empty house): the glass dark behind with no emitter, so the window never glows; the frame and sill as a
     pane's; weathered planks nailed across the opening proud of the frame, a gap of dark glass between each (0.14, so it shows two
     pixels or more under the plank's top edge), their ends running
     past the frame by one, two or three steps of 0.07 (whole pixels at 32 a metre, so the ragged ends leave no dots) */
  function boards(C, Wf, u0, u1, z0, z1, seed) { const M = Wf.M, h = z1 - z0, k = Math.max(2, Math.round(h / 0.32)), gap = 0.14, bh = (h + 0.06 - gap * (k - 1)) / k, w = 0.07, d0 = -0.03, d1 = 0.05;
    F(C, [M(u0, z0, -0.07), M(u1, z0, -0.07), M(u1, z1, -0.07), M(u0, z1, -0.07)], 'glass', { tag: 'win.dark', b: -1 });
    fbox(C, M, u0 - w, u1 + w, z1, z1 + w, d0, d1, 'rptTrim', { tag: 'win.frame' }); fbox(C, M, u0 - w, u0, z0, z1, d0, d1, 'rptTrim', { tag: 'win.frame' });
    fbox(C, M, u1, u1 + w, z0, z1, d0, d1, 'rptTrim', { tag: 'win.frame' }); fbox(C, M, u0 - w - 0.04, u1 + w + 0.04, z0 - 0.07, z0, d0, d1 + 0.05, 'rptTrim', { tag: 'win.sill' });
    for (let i = 0; i < k; i++) { const a = z0 - 0.03 + i * (bh + gap), l = 0.07 * (1 + fl(hsh(i, seed, 3) * 3)), r = 0.07 * (1 + fl(hsh(i, seed, 5) * 3));
      fbox(C, M, u0 - l, u1 + r, a, a + bh, d1, d1 + 0.035, 'rptBoardG', { tag: 'win.board', b: hsh(i, seed, 7) < 0.5 ? 0 : -1 }); } }
  /* a brick chimney through the roof, capped */
  function chimney(C, e0, e1, n0, n1, z0, z1) { box(C, e0, e1, n0, n1, z0, z1 - 0.12, 'rptOchre', { tag: 'house.chimney', noTop: true });
    box(C, e0 - 0.06, e1 + 0.06, n0 - 0.06, n1 + 0.06, z1 - 0.12, z1, 'rptConc', { tag: 'house.chimney.cap', top: 'rptConc' });
    const ec = (e0 + e1) / 2, nc = (n0 + n1) / 2, f = Math.min(e1 - e0, n1 - n0) * 0.3;   // the flue, a dark square in the cap
    F(C, [[ec - f, nc - f, z1 + 0.01], [ec + f, nc - f, z1 + 0.01], [ec + f, nc + f, z1 + 0.01], [ec - f, nc + f, z1 + 0.01]], 'rptIron', { tag: 'house.chimney.flue', b: -1 }); }
  /* the bathroom's plumbing vent: a short black pipe through the roof at (e, n), from z0 on the roof */
  function vent(C, e, n, z0) { cyl(C, e, n, 0.06, z0 - 0.2, z0 + 0.45, 6, 'rptIron', { tag: 'house.vent', top: 'rptIron' }); }
  /* a gable dormer on the south slope of a roof along e: its front wall at nf over [e0, e1] from the slope (zs) to its eave ze and
     its peak zr, a window in it, and its roof run back into the main roof (behind the main slope it is hidden) */
  function dormer(C, e0, e1, nf, zs, ze, zr, slope, side, roofMat, o) { const w = e1 - e0, em = (e0 + e1) / 2, ov = 0.15, back = nf + (zr - zs) / slope + 0.3;
    const Wd = wall(C, { a: [e0, nf], b: [e1, nf], out: [0, -1], z0: zs, top: ze, eave: ze, gable: [w / 2, zr], holes: [hole(o.u0, o.u1, o.z0, o.z1)], mat: side.mat, tex: side.tex, inMat: 'rptBoardG', t: 0.12, tag: 'dormer.front', revMat: 'rptTrim' });
    pane(C, Wd, o.u0, o.u1, o.z0, o.z1);
    const s = (zr - ze) / (w / 2), zb = ze - ov * s + 0.05, zt = zr + 0.05;
    F(C, [[e0 - ov, nf - ov, zb], [em, nf - ov, zt], [em, back, zt], [e0 - ov, back, zb]], roofMat, { tag: 'dormer.roof', tex: 'rptRoofT', uv: [[nf, 0], [nf, 1], [back, 1], [back, 0]] });
    F(C, [[em, nf - ov, zt], [e1 + ov, nf - ov, zb], [e1 + ov, back, zb], [em, back, zt]], roofMat, { tag: 'dormer.roof', tex: 'rptRoofT', uv: [[nf, 1], [nf, 0], [back, 0], [back, 1]] });
    for (const [a, b] of [[[e0 - ov, nf - ov + 0.03, zb], [em, nf - ov + 0.03, zt]], [[em, nf - ov + 0.03, zt], [e1 + ov, nf - ov + 0.03, zb]]]) F(C, [a, b, [b[0], b[1], b[2] - 0.12], [a[0], a[1], a[2] - 0.12]], 'rptTrim', { tag: 'dormer.barge', b: -1 });
    box(C, e0 - 0.06, e0 + 0.06, nf - 0.06, nf + 0.06, zs, ze, 'rptTrim', { tag: 'dormer.corner' }); box(C, e1 - 0.06, e1 + 0.06, nf - 0.06, nf + 0.06, zs, ze, 'rptTrim', { tag: 'dormer.corner' }); }
  /* a shed hood over a door: out d from the wall at n, its high edge at z */
  function hood(C, e0, e1, n, z, d, mat) { F(C, [[e0, n - d, z - 0.22], [e1, n - d, z - 0.22], [e1, n, z], [e0, n, z]], mat, { tag: 'house.hood', tex: 'rptRoofT', uv: [[e0, 0], [e1, 0], [e1, d], [e0, d]] });
    box(C, e0, e1, n - d, n - d + 0.04, z - 0.36, z - 0.22, 'rptTrim', { tag: 'house.hood.fascia', b: -1 });
    for (const e of [e0 + 0.06, e1 - 0.06]) box(C, e - 0.04, e + 0.04, n - d + 0.1, n, z - 0.6, z - 0.3, 'rptTrim', { tag: 'house.hood.bracket' }); }

  /* strandHouse: a storey-and-a-half Cape on the strand's bank top, 12 along e by 8, white shingles and green trim. The body
     (12 x 6) carries a steep gable roof with two dormers on its south slope and a central brick chimney; across the middle of its
     south front a glassed porch (6.8 x 2) under a shed roof, the house's way in, its glass lit by night with the rest. */
  B.strandHouse = function (C) { const mk = begin(C), hw = 6, n0 = -2, n1 = 4, eave = 3.3, ridge = 7.0, fz = 0.45, side = { mat: 'rptWhite', tex: 'rptShingleT' };
    const W = walls(C, -hw, hw, n0, n1, 0, eave, { mat: side.mat, tex: side.tex, gable: ['E', 'W'], ridge, cornerMat: 'rptGreen', skirt: fz,
      holes: { S: [hole(0.7, 1.7, 0.95, 2.35), hole(10.3, 11.3, 0.95, 2.35)] } });
    pane(C, W.S, 0.7, 1.7, 0.95, 2.35, { frame: 'rptGreen' }); pane(C, W.S, 10.3, 11.3, 0.95, 2.35, { frame: 'rptGreen' });
    const R = roof(C, -hw, hw, n0, n1, eave, ridge, 'e', 'rptRoof', 'rptRoofT', 0.3, { fascia: 'rptGreen' }), zr = (n) => eave + 0.05 + (n - n0) * R.slope;
    for (const ec of [-2.4, 2.4]) dormer(C, ec - 0.8, ec + 0.8, n0 + 0.9, zr(n0 + 0.9), zr(n0 + 0.9) + 1.35, zr(n0 + 0.9) + 1.9, R.slope, side, 'rptRoof', { u0: 0.35, u1: 1.25, z0: zr(n0 + 0.9) + 0.3, z1: zr(n0 + 0.9) + 1.15 });
    chimney(C, -0.4, 0.4, 0.6, 1.4, 6.0, 7.5); vent(C, 4.2, 0.0, zr(0.0));
    // the glassed porch: a shingled knee wall, four lit panels and the door, under a shed roof off the body's front
    const pw = 3.4, pn = -4, pe = 2.6;
    const P = walls(C, -pw, pw, pn, n0, 0, pe, { mat: side.mat, tex: side.tex, cornerMat: 'rptGreen', skirt: fz,
      holes: { S: [hole(0.3, 1.3, 1.0, 2.25), hole(1.45, 2.45, 1.0, 2.25), hole(2.95, 3.85, fz, fz + 2.0), hole(4.35, 5.35, 1.0, 2.25), hole(5.5, 6.5, 1.0, 2.25)] } });
    for (const [a, b] of [[0.3, 1.3], [1.45, 2.45], [4.35, 5.35], [5.5, 6.5]]) pane(C, P.S, a, b, 1.0, 2.25, { frame: 'rptGreen' });
    door(C, P.S, 2.95, 3.85, fz, fz + 2.0, { mat: 'rptGreen', frame: 'rptGreen', tex: 'rptFlat' });
    F(C, [[-pw - 0.25, pn - 0.3, pe + 0.02], [pw + 0.25, pn - 0.3, pe + 0.02], [pw + 0.25, n0, 3.0], [-pw - 0.25, n0, 3.0]], 'rptRoof', { tag: 'porch.roof', tex: 'rptRoofT', uv: [[-pw, 0], [pw, 0], [pw, 2.3], [-pw, 2.3]] });
    box(C, -pw - 0.25, pw + 0.25, pn - 0.3, pn - 0.26, pe - 0.12, pe + 0.02, 'rptGreen', { tag: 'porch.fascia', b: -1 });
    steps(C, 0, 1.3, pn, fz); doorLamp(C, 0.75, pn, fz + 2.1);
    C.door = { e: 0, n: pn, z: fz, facing: 'S' };
    end(C, mk); };

  /* coveHouse: a small bungalow on the cove's east bank, 9 along e by 7, pale blue clapboard and white trim, a low gable roof
     with a woodstove's stovepipe; a deck across its south front (2 m deep, on posts, railed) looks over the cove to the wharf;
     steps down at its east end. On the front: the door, the living room's picture window, a bedroom window. */
  B.coveHouse = function (C) { const mk = begin(C), hw = 4.5, n0 = -1.5, n1 = 3.5, eave = 3.0, ridge = 4.6, fz = 0.4, dn = -3.5;
    const W = walls(C, -hw, hw, n0, n1, 0, eave, { mat: 'rptBlue', tex: 'rptClapT', gable: ['E', 'W'], ridge, skirt: fz,
      holes: { S: [hole(2.0, 2.9, fz, fz + 2.0), hole(4.4, 6.6, fz + 0.6, fz + 1.9), hole(7.3, 8.2, fz + 0.8, fz + 1.9)] } });
    door(C, W.S, 2.0, 2.9, fz, fz + 2.0, { mat: 'rptGreen', tex: 'rptFlat' }); pane(C, W.S, 4.4, 6.6, fz + 0.6, fz + 1.9); pane(C, W.S, 7.3, 8.2, fz + 0.8, fz + 1.9);
    const R = roof(C, -hw, hw, n0, n1, eave, ridge, 'e', 'rptRoof', 'rptRoofT', 0.35), zr = (n) => eave + 0.05 + (n - n0) * R.slope;
    cyl(C, 2.6, 0.6, 0.1, zr(0.6) - 0.2, zr(0.6) + 0.6, 8, 'rptIron', { tag: 'house.stovepipe', top: 'rptIron' }); box(C, 2.42, 2.78, 0.42, 0.78, zr(0.6) + 0.6, zr(0.6) + 0.68, 'rptIron', { tag: 'house.stovepipe.cap', top: 'rptIron' });
    vent(C, -3.0, 0.2, zr(0.2));
    // the deck: boards at the floor, its fascia, posts under, a railing round it with a gap at the steps
    box(C, -hw, hw, dn, n0, fz - 0.2, fz, 'rptCreo', { tag: 'deck.fascia', noTop: true });
    F(C, [[-hw, dn, fz], [hw, dn, fz], [hw, n0, fz], [-hw, n0, fz]], 'rptDeck', { tag: 'deck.boards', tex: 'rptDeckT', uv: [[dn / 0.14, -hw], [dn / 0.14, hw], [n0 / 0.14, hw], [n0 / 0.14, -hw]] });   // boards along e, told apart by tone
    for (const e of [-hw + 0.1, -1.5, 1.5, hw - 0.1]) box(C, e - 0.08, e + 0.08, dn + 0.05, dn + 0.21, 0, fz - 0.2, 'rptCreo', { tag: 'deck.post' });
    const rh = fz + 0.9, rail = (e0, e1, n) => box(C, e0, e1, n - 0.05, n + 0.05, rh - 0.08, rh, 'rptTrim', { tag: 'deck.rail', top: 'rptTrim', topB: 1 });
    for (const e of [-hw + 0.04, -2.2, 0.0, 2.2]) box(C, e - 0.05, e + 0.05, dn, dn + 0.1, fz, rh, 'rptTrim', { tag: 'deck.post' });
    box(C, 3.3, 3.4, dn, dn + 0.1, fz, rh, 'rptTrim', { tag: 'deck.post' }); box(C, hw - 0.1, hw, dn, dn + 0.1, fz, rh, 'rptTrim', { tag: 'deck.post' });
    rail(-hw, 3.4, dn + 0.05);
    for (const e of [-hw + 0.05, hw - 0.05]) box(C, e - 0.05, e + 0.05, dn, n0, rh - 0.08, rh, 'rptTrim', { tag: 'deck.rail', top: 'rptTrim', topB: 1 });
    box(C, 3.4, hw, dn - 0.9, dn, 0, fz / 2, 'rptCreo', { tag: 'deck.step', top: 'rptDeck', topB: 1 }); box(C, 3.4, hw, dn - 0.45, dn, fz / 2, fz - 0.05, 'rptCreo', { tag: 'deck.step', top: 'rptDeck', topB: 1 });
    doorLamp(C, -1.3, n0, fz + 2.1);
    C.door = { e: -2.05, n: n0, z: fz, facing: 'S' };
    end(C, mk); };

  /* brookHouse: a storey-and-a-half house north of the road at the brook wood's edge, 7 along e by 10, grey shingles and white
     trim, its gable end to the south (its lot is 7 wide and 10 deep). On that front the door under a hood, two windows, and a
     bedroom window up in the gable; the roof runs north, a chimney near its north end. Its lot faced west in the plan: square to
     the grid its door is on the south front, the drive coming up its west side to it. */
  B.brookHouse = function (C) { const mk = begin(C), hw = 3.5, hd = 5, eave = 3.4, ridge = 6.9, fz = 0.45;
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptShingle', tex: 'rptShingleT', gable: ['S', 'N'], ridge, skirt: fz,
      holes: { S: [hole(0.8, 1.7, fz, fz + 2.0), hole(3.0, 4.0, 0.95, 2.35), hole(5.0, 6.0, 0.95, 2.35), hole(3.05, 3.95, 4.0, 5.2)] } });
    door(C, W.S, 0.8, 1.7, fz, fz + 2.0, { mat: 'rptGreen', tex: 'rptFlat' });
    pane(C, W.S, 3.0, 4.0, 0.95, 2.35); pane(C, W.S, 5.0, 6.0, 0.95, 2.35); pane(C, W.S, 3.05, 3.95, 4.0, 5.2);
    const R = roof(C, -hw, hw, -hd, hd, eave, ridge, 'n', 'rptRoof', 'rptRoofT', 0.3), zr = (e) => eave + 0.05 + (hw - Math.abs(e)) * R.slope;
    chimney(C, -0.4, 0.4, 2.6, 3.4, 6.2, 7.5); vent(C, 1.8, -1.0, zr(1.8));
    hood(C, -hw + 0.6, -hw + 1.9, -hd, fz + 2.45, 0.5, 'rptRoof'); steps(C, -hw + 1.25, 1.2, -hd, fz); doorLamp(C, -hw + 2.05, -hd, fz + 2.1);
    C.door = { e: -hw + 1.25, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  /* marshCottage: a fisherman's cottage on the bank over the cove head's marsh, 8 along e by 6, red ochre shingles and white trim,
     its back to the road and its front to the marsh: the door in the middle under a hood, a window either side, one small dormer
     over the door, a chimney at the west end of the ridge. */
  B.marshCottage = function (C) { const mk = begin(C), hw = 4, hd = 3, eave = 2.9, ridge = 5.4, fz = 0.4, side = { mat: 'rptOchre', tex: 'rptShingleT' };
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: side.mat, tex: side.tex, gable: ['E', 'W'], ridge, cornerMat: 'rptWhite', skirt: fz,
      holes: { S: [hole(3.55, 4.45, fz, fz + 2.0), hole(1.2, 2.2, 0.9, 2.2), hole(5.8, 6.8, 0.9, 2.2)] } });
    door(C, W.S, 3.55, 4.45, fz, fz + 2.0, { mat: 'rptGreen', frame: 'rptWhite', tex: 'rptFlat' });
    pane(C, W.S, 1.2, 2.2, 0.9, 2.2, { frame: 'rptWhite' }); pane(C, W.S, 5.8, 6.8, 0.9, 2.2, { frame: 'rptWhite' });
    const R = roof(C, -hw, hw, -hd, hd, eave, ridge, 'e', 'rptRoof', 'rptRoofT', 0.3, { fascia: 'rptWhite' }), zr = (n) => eave + 0.05 + (n + hd) * R.slope, nf = -hd + 0.75;
    dormer(C, -0.65, 0.65, nf, zr(nf), zr(nf) + 1.0, zr(nf) + 1.4, R.slope, side, 'rptRoof', { u0: 0.3, u1: 1.0, z0: zr(nf) + 0.25, z1: zr(nf) + 0.85 });
    chimney(C, -2.9, -2.3, -0.3, 0.3, 4.6, 6.0); vent(C, 2.6, -0.8, zr(-0.8));
    hood(C, -0.65, 0.65, -hd, fz + 2.45, 0.5, 'rptRoof'); steps(C, 0, 1.2, -hd, fz); doorLamp(C, 0.85, -hd, fz + 2.1);
    C.door = { e: 0, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  /* wharfHouse: the old buyer's house at the slip's head, two storeys, 7 along e by 8, pale yellow clapboard and white trim, its gable
     end to the south (the lot is 7 wide and 8 deep): the door under a hood and two windows below, three windows above, a small
     attic window in the gable, a white belt between the storeys; a chimney near the ridge's north end. Its lot faced east, to the
     yard, in the plan: square to the grid its door is on the south front, which faces the yard's north edge 4.5 m off.
     Today it is boarded up, as the ground plan has it (the answer of 12-05, round 3): boards over every window, no glass that
     glows and its door lamp dark. o.stage 'bunkhouse' draws it as the package's stage 2 has it, reopened as the crew's bunkhouse
     and lived in: single panes lit by night and its door lamp in the lamp list. The two pictures are the same house, the same size
     and pivot; KINDS.wharfHouse.stages names the later one, and the bake draws it under its own name. */
  B.wharfHouse = function (C) { const mk = begin(C), hw = 3.5, hd = 4, eave = 5.6, ridge = 8.0, fz = 0.5, lived = C.s.o.stage === 'bunkhouse';
    const glaze = lived ? (Wf, u0, u1, z0, z1) => pane(C, Wf, u0, u1, z0, z1) : (Wf, u0, u1, z0, z1) => boards(C, Wf, u0, u1, z0, z1, fl(u0 * 10 + z0 * 3));
    const up = [[1.0, 2.0], [3.0, 4.0], [5.0, 6.0]];
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptButter', tex: 'rptClapT', gable: ['S', 'N'], ridge, skirt: fz,
      holes: { S: [hole(0.8, 1.7, fz, fz + 2.0), hole(3.0, 4.0, 1.0, 2.4), hole(5.0, 6.0, 1.0, 2.4)].concat(up.map(([a, b]) => hole(a, b, 3.6, 4.9)), [hole(3.15, 3.85, 6.15, 6.85)]) } });
    door(C, W.S, 0.8, 1.7, fz, fz + 2.0, { mat: 'rptGreen', tex: 'rptFlat' });
    glaze(W.S, 3.0, 4.0, 1.0, 2.4); glaze(W.S, 5.0, 6.0, 1.0, 2.4); for (const [a, b] of up) glaze(W.S, a, b, 3.6, 4.9); glaze(W.S, 3.15, 3.85, 6.15, 6.85);
    fbox(C, W.S.M, 0, 2 * hw, 3.0, 3.12, 0.0, 0.06, 'rptTrim', { tag: 'wall.belt' });
    const R = roof(C, -hw, hw, -hd, hd, eave, ridge, 'n', 'rptRoof', 'rptRoofT', 0.3), zr = (e) => eave + 0.05 + (hw - Math.abs(e)) * R.slope;
    chimney(C, -0.35, 0.35, 1.9, 2.6, 7.4, 8.5); vent(C, 1.9, -0.8, zr(1.9));
    hood(C, -hw + 0.6, -hw + 1.9, -hd, fz + 2.45, 0.5, 'rptRoof'); steps(C, -hw + 1.25, 1.2, -hd, fz); doorLamp(C, -hw + 2.05, -hd, fz + 2.1, !lived);
    C.door = { e: -hw + 1.25, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  // ---- sizes, feet and households (metres about the ground point, square to the grid) ---------------------------------------------
  // era (round 7): the Cape, the storey-and-a-half, the cottage and the old buyer's house are rustic; the cove house, a 1960s
  // bungalow with a picture window, is mid. All keep a warm incandescent door lamp.
  const KINDS = {
    strandHouse: { label: 'The strand house', size: [12, 8, 7.5], foot: [-6, 6, -4, 4], building: true, era: 'rustic',
      residence: { windows: 8, kitchen: true, bathroom: true, rooms: 'the porch (glassed, the way in); parlour and dining room to the front; the kitchen at the back by the back door (north), its window over the sink; the bathroom off the back hall (a small window on the east side); two bedrooms in the half storey under the dormers' } },
    coveHouse: { label: 'The cove house', size: [9, 7, 5.1], foot: [-4.5, 4.5, -3.5, 3.5], building: true, era: 'mid',
      residence: { windows: 2, kitchen: true, bathroom: true, rooms: 'the living room behind the picture window (the woodstove); the kitchen at the back by the back door; the bathroom between the two bedrooms (a small window on the east side); the deck to the front' } },
    brookHouse: { label: 'The brook house', size: [7, 10, 7.5], foot: [-3.5, 3.5, -5, 5], building: true, era: 'rustic',
      residence: { windows: 3, kitchen: true, bathroom: true, rooms: 'the front room and the stair at the south end; the kitchen behind, its window and back door to the brook wood (west); the bathroom at the north end; two bedrooms in the half storey, one under the gable window' } },
    marshCottage: { label: 'The marsh cottage', size: [8, 6, 6], foot: [-4, 4, -3, 3], building: true, era: 'rustic',
      residence: { windows: 3, kitchen: true, bathroom: true, rooms: 'one room across the front over the marsh (the stove at the west end); the kitchen at the back by the door to the road; a small bathroom beside it; a bedroom in the loft under the dormer' } },
    wharfHouse: { label: 'The wharf house', size: [7, 8, 8.5], foot: [-3.5, 3.5, -4, 4], building: true, era: 'rustic',
      residence: { windows: 0, kitchen: true, bathroom: true, rooms: 'the front hall and the old buyer\'s office to the front; the kitchen at the back, its window to the slip; three bedrooms and the bathroom upstairs (its window on the east side); the attic under the gable window',
        note: 'Boarded up and empty today, as the ground plan has it (lot.rpt_wharf_house): boards over every window, no window glows and its door lamp is dark. It reopens as the crew\'s bunkhouse at the package\'s stage 2: that picture is stages.bunkhouse.' },
      /* a later stage's picture, drawn under its own name beside today's (bake.cjs): the same size and pivot, for the game to swap in */
      stages: { bunkhouse: { stage: 2, label: 'The wharf house, reopened as the crew\'s bunkhouse', options: { stage: 'bunkhouse' },
        when: 'the ground package\'s stage 2: lot.rpt_wharf_house reopened as the crew\'s bunkhouse (plan.json, the lot\'s stage2)',
        residence: { windows: 6, note: 'The crew\'s bunkhouse, lived in: its six front windows glow by night (its night picture) and its door lamp is lit.' } } } },
  };
  for (const k in KINDS) NS.KINDS[k] = { label: KINDS[k].label, foot: KINDS[k].foot || [0, 0, 0, 0] };
  root.RptRoad = { revision: '1.2 (Rice Point group D, 12-05: the wharf house boarded today, the bunkhouse at stage 2; house eras)', kinds: Object.keys(KINDS), KINDS };
})(typeof globalThis !== 'undefined' ? globalThis : this);
