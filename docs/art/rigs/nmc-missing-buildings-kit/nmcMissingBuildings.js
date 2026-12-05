/* NINE MILE CREEK: THE BUILDINGS THE MAIN STREET AND PLAZA SCENES WERE WAITING FOR, AND THREE FIX-UPS (globalThis.NmcMissingBuildings).
   Drawn on NmcStores' builder (plaza-stores/nmcStores.js, unmodified): plan metres, e east, n north, z up, the show face south, the origin
   on the piece's foot point (the record row's At) on the ground; the fixed camera (orthographic, 40 deg, looking north, 32 px = 1 m) and
   CoastalPass.light, relit from any WeatherSky.at() sky. No texture of the light pass is used, so nothing aliases into stipple; courses,
   seams and boards are laid on whole pixels afterwards by lib/look.cjs. No keyline. Load after nmcStores.js.

   Kinds (each registered as mb_<name> so it never takes the place of a delivered kind):
     restaurantBar  structure.nmc_restaurant_bar   main street: the restaurant and bar, a converted Second Empire manor (ManorIso row)
     canneryLofts   structure.nmc_plaza_cannery    plaza: the cannery loft block, eight lofts on two storeys (WalkupIso cannery8Loft row)
     walkup         structure.nmc_plaza_walkup     plaza: the walk-up, eight flats on two storeys, its steel stair tower (WalkupIso walkup8 row)
     terrace        structure.nmc_plaza_terrace    plaza: the coastal terrace, four houses on three storeys (RowhouseIso coastalRow4 row)
     comfortStation structure.nmc_camp_comfort     campground: the comfort station, redrawn with a standing-seam roof and lamps in view
     tennisCourt    structure.nmc_camp_tennis      campground: the tennis court, its chain-link fence redrawn by tone
     camper         camper.nmc_camp_a6/a10/a24     campground: the aluminium trailers, redrawn in flat stepped tones { variant bantam|clipper,
                                                   paint teal|cream|null (bare), awning, winAwn }
   Every model also fills C.signs (each sign's words and board; a lit sign's neon: its tube colour lit and unlit, its cast light and when it
   is lit), C.goose (each lamp: its fixture, its kind of light from LIGHT and that kind's colour), C.wins (each lit or unlit pane group: its curtain or blind), C.dims and
   C.blocks (footprint boxes in plan metres), which the bake turns into the sidecars. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('nmcMissingBuildings.js: load plaza-stores/nmcStores.js first');
  const { F, box, plate, flat, stick, cyl, lamp, wall } = NS.lib, B = NS.B, K = NS.KINDS, PRE = 'mb_';
  const def = (name, label, foot, fn) => { B[PRE + name] = function (C) { C.signs = []; C.wins = []; C.blocks = []; C.goose = []; fn(C); C.dims = Object.assign({}, C.dims, { x: { signs: C.signs, wins: C.wins, blocks: C.blocks, lamps: C.goose } }); }; K[PRE + name] = { label, foot }; };
  const hsh = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };

  /* ---- the kinds of lamp (round 6 of 12-05) and the colour each casts. Lamps are never painted: the sidecar carries the kind and colour,
     the game casts the light. Each building's lamps follow its era (round 7; the era of each piece is in pieces.cjs): the old buildings
     (the restaurant, the cannery) keep warm incandescent lamps over painted boards; the mid-century walk-up and comfort station have
     compact fluorescents in their lanterns; the new coastal terrace has LED; the tennis court's floods are metal halide; the vintage
     trailers keep their small incandescent porch lamps.
     LIGHT_KINDS lists every kind the round allows; the check-kit holds each lamp to it. ------------------------------------------------- */
  const LIGHT = { incandescent: '#ffc774', fluorescent: '#e2f5df', LED: '#f3f1ea', 'metal halide': '#e4edff' };
  const LIGHT_KINDS = ['high-pressure sodium', 'metal halide', 'LED', 'fluorescent', 'incandescent', 'neon', 'navigation light', 'marker light'];

  // ---- ramps, dark to light (six steps; the light pass reads step 3 as the lit tone). Prefixed mb so no other kit's ramp is touched ----------
  const RAMPS = {
    mbCream: ['#7f7660', '#9b917a', '#b6ac93', '#cdc3a9', '#e0d7bf', '#eee7d3'], mbTrimW: ['#8d918c', '#a8aca6', '#c2c5be', '#d7d9d2', '#e7e9e2', '#f3f4ee'],
    mbSlate: ['#2f3740', '#3b444e', '#48525d', '#58636e', '#6a7580', '#7e8994'], mbSlateB: ['#3a3138', '#473c45', '#554953', '#645762', '#746672', '#857783'],
    mbShutter: ['#1b2f24', '#22392c', '#2b4637', '#345443', '#3f6350', '#4d735f'], mbSign: ['#132a20', '#183427', '#1f402f', '#284e3a', '#325d46', '#3e6d53'],
    mbOxblood: ['#3f1613', '#531d18', '#69261f', '#7e3027', '#933b30', '#a7493c'], mbIron: ['#2b3034', '#353b40', '#41484e', '#4e565d', '#5d666d', '#6d767d'],
    mbGranite: ['#545555', '#676868', '#7b7c7b', '#8f908e', '#a2a3a0', '#b5b6b2'], mbMembrane: ['#3f4143', '#4b4d4f', '#585a5c', '#66686a', '#747678', '#828486'],
    mbBrick: ['#4f2219', '#652c1f', '#7c3727', '#924431', '#a6543d', '#b8664d'], mbInk: ['#2f2222', '#3a2a29', '#463332', '#533d3b', '#614845', '#705450'],
    mbSteel: ['#24282b', '#2d3235', '#373d41', '#42494d', '#4f565b', '#5c6469'], mbBronze: ['#43301a', '#574021', '#6d502b', '#836236', '#987443', '#ab8652'],
    mbBuff: ['#7d6c50', '#978464', '#ae9b79', '#c3af8d', '#d4c2a1', '#e2d2b4'], mbConc: ['#717069', '#86857e', '#9b9a93', '#b0afa7', '#c2c1b9', '#d1d0c9'],
    mbAlu: ['#6d7377', '#838a8e', '#9aa1a4', '#b0b6b9', '#c4c9cb', '#d6dadb'], mbGalv: ['#757b7f', '#8d9396', '#a5aaad', '#babfc1', '#cdd1d2', '#dde0e0'],
    mbCedar: ['#4d311d', '#613e25', '#764c2f', '#8b5c3a', '#9e6d47', '#b07f57'], mbSeam: ['#2b3034', '#353b40', '#41484e', '#4e555c', '#5b636a', '#69727a'],
    mbSeamG: ['#1f3328', '#273f31', '#304c3b', '#3a5a46', '#456952', '#52795f'], mbBoard: ['#3d2e21', '#4c3a2a', '#5d4734', '#6e553e', '#80654a', '#917557'],
    mbDoorR: ['#4e1416', '#691b1d', '#852426', '#a02e2f', '#b83d3b', '#cc504b'], mbDoorT: ['#123f40', '#185253', '#206667', '#2a7b7b', '#378f8e', '#48a2a0'],
    mbDoorY: ['#6b4e10', '#876316', '#a27a1e', '#bb9029', '#cfa53a', '#dfb952'], mbDoorB: ['#17294a', '#1e3560', '#284477', '#33538d', '#4064a2', '#5076b4'],
    mbGlassSky: ['#3d525a', '#4b636c', '#5a747e', '#6a858f', '#7c96a0', '#90a9b2'], mbLeaf: ['#21381c', '#2a4724', '#34572d', '#3f6837', '#4c7a42', '#5b8c4f'],
    mbTimber: ['#4f3a24', '#634a2f', '#785b3a', '#8c6c47', '#9f7e56', '#b19066'], mbLensW: ['#7a6a4c', '#9a8660', '#baa476', '#d4be8e', '#e6d3a8', '#f2e4c2'],
    mbCourtB: ['#244b70', '#2d5d88', '#38709f', '#4683b4', '#5897c6', '#6eabd5'], mbCourtG: ['#25503a', '#2e6247', '#397554', '#468863', '#559b74', '#68ae86'],
    mbNet: ['#2e3436', '#384043', '#444c50', '#51595d', '#5f686c', '#6e777b'], mbLine: ['#a9aca8', '#bfc2bd', '#d2d4cf', '#e2e4df', '#eeefeb', '#f7f8f4'],
    mbPole: ['#5c6266', '#70777b', '#858c90', '#9aa1a4', '#afb5b7', '#c3c8c9'], mbHead: ['#3a3f43', '#454b50', '#51585d', '#5e656b', '#6c7379', '#7a8288'],
    mbSkin: ['#4a5258', '#5b646a', '#6e787e', '#848e94', '#9ba5aa', '#b4bdc1'], mbTeal: ['#16403f', '#1d5351', '#286764', '#367d78', '#4b958e', '#68ada5'],
    mbCreamT: ['#8f7542', '#ab8d51', '#c4a665', '#d9be80', '#e9d49f', '#f4e5c2'], mbCanvas: ['#56503f', '#6b644e', '#837a60', '#9a9073', '#b0a588', '#c3b99d'],
    mbCanvasS: ['#2e4a3c', '#375847', '#416753', '#4c7760', '#58876d', '#66977b'], mbChassis: ['#34383d', '#3e4348', '#4a5055', '#575d63', '#646b71', '#727a80'],
    mbTyre: ['#2a2c2f', '#323538', '#3b3e42', '#45494d', '#505458', '#5c6064'], mbRed: ['#5a1714', '#761e1a', '#922722', '#ad332b', '#c24237', '#d45647'],
    mbBottle: ['#8a8f8f', '#a2a7a6', '#b9bdbb', '#cdd0ce', '#dee0dd', '#ebedea'],
  };
  for (const k in RAMPS) if (!NS.RAMP[k]) NS.RAMP[k] = RAMPS[k];

  // ---- shared parts ----------------------------------------------------------------------------------------------------------------------------
  /* a pane group: a lit (win:) or unlit (dim:) emitter; o: { lit, blindZ (blind from this height up), cafeZ (cafe curtain below this height),
     drape: [e0, e1] (a curtain over this part of the pane) }. Returns the em name. */
  function pane(C, o) { const k = C.wins.length, em = (o.lit ? 'win:' : 'dim:') + k; C.wins.push(Object.assign({ em }, o)); return em; }
  /* a window in a wall() hole: glass set back in the hole, a sky tone in its upper part, bars, and o.surround (a proud trim frame), o.sill */
  function windowIn(C, e0, e1, n, z0, z1, o) {
    o = o || {}; const nG = n + (o.set != null ? o.set : 0.14), cols = o.cols || 1, rows = o.rows || 1, bar = o.bar || 0.06, fm = o.frame || 'mbTrimW';
    const em = pane(C, { lit: !!o.lit, blindZ: o.blindZ, cafeZ: o.cafeZ, drape: o.drape, e0, e1, z0, z1 });
    plate(C, e0, e1, nG, z0, z1, 'glass', { tag: 'win.pane', em });
    const zs = z0 + (z1 - z0) * 0.62; plate(C, e0, e1, nG - 0.004, zs, z1, 'mbGlassSky', { tag: 'win.pane', em });
    for (let c = 1; c < cols; c++) { const e = e0 + (e1 - e0) * c / cols; box(C, e - bar / 2, e + bar / 2, nG - 0.03, nG, z0, z1, fm, { tag: 'win.bar' }); }
    for (let r = 1; r < rows; r++) { const z = z0 + (z1 - z0) * r / rows; box(C, e0, e1, nG - 0.03, nG, z - bar / 2, z + bar / 2, fm, { tag: 'win.bar' }); }
    if (o.surround) { const s = o.surround, d = 0.06; box(C, e0 - s, e0, n - d, n, z0, z1, fm, { tag: 'win.trim' }); box(C, e1, e1 + s, n - d, n, z0, z1, fm, { tag: 'win.trim' });
      box(C, e0 - s, e1 + s, n - d, n, z1, z1 + s, fm, { tag: 'win.trim' }); }
    if (o.sill !== false) box(C, e0 - 0.08, e1 + 0.08, n - 0.1, n + 0.05, z0 - 0.09, z0, o.sillMat || fm, { tag: 'win.sill' });
    if (o.hood) box(C, e0 - 0.18, e1 + 0.18, n - 0.16, n, z1 + (o.surround || 0), z1 + (o.surround || 0) + 0.16, fm, { tag: 'win.hood' });
    return em; }
  /* a sign board proud of a south wall at n: its words are laid on whole pixels by look.cjs (scale 2 = 10 x 14 px letters) */
  /* a sign board: the words in a face drawn at its own size (lib/fonts.cjs: small 5 x 7, mid 7 x 11, tall 11 x 19), one art pixel per
     pixel; o.blank: a board whose name is not decided, left blank, its corners kept for the game to letter (o.words: its string id);
     o.neon: a lit sign, its letters neon tube: drawn in the unlit tube colour by day, and baked again alone in the full tube colour as
     the _sign picture (the game shows it when the sign is lit and casts its light from neon.cast, neon.r metres, strength neon.I) */
  function sign(C, text, eC, n, z0, z1, w, o) { o = o || {}; const id = C.signs.length, tag = 'sign.board:' + id;
    box(C, eC - w / 2, eC + w / 2, n - 0.07, n, z0, z1, o.mat || 'mbSign', { tag });
    if (o.edge !== false) { const t = 0.05, m = o.edgeMat || 'mbTrimW'; box(C, eC - w / 2 - t, eC + w / 2 + t, n - 0.075, n, z1, z1 + t, m, { tag: 'sign.edge' }); box(C, eC - w / 2 - t, eC + w / 2 + t, n - 0.075, n, z0 - t, z0, m, { tag: 'sign.edge' }); }
    C.signs.push({ id, tag, text: o.blank ? '' : text, eC, n: n - 0.07, z0, z1, w, face: o.face || 'mid', blank: !!o.blank, words: o.words || null, ink: o.neon ? o.neon.unlit : o.ink || '#e6d39c', inkLit: o.neon ? o.neon.tube : o.inkLit || '#fff1c8', neon: o.neon || null, lamps: 0, relief: !!o.relief }); return id; }
  /* a gooseneck over a sign: an arm out of the wall at n, the shade, and a lit bulb under it (the glow lights the bulb and the board) */
  function goose(C, signId, e, n, z) {
    stick(C, [e, n, z + 0.12], [e, n - 0.42, z + 0.24], 0.05, 'mbIron', { tag: 'goose.arm' }); stick(C, [e, n - 0.42, z + 0.24], [e, n - 0.56, z + 0.08], 0.05, 'mbIron', { tag: 'goose.arm' });
    cyl(C, e, n - 0.58, 0.14, z - 0.06, z + 0.08, 8, 'mbIron', { tag: 'goose.shade', top: 'mbIron' });
    box(C, e - 0.06, e + 0.06, n - 0.64, n - 0.52, z - 0.13, z - 0.06, 'mbLensW', { tag: 'lamp.lens', em: 'glow:amber' });
    box(C, e - 0.06, e + 0.06, n - 0.03, n, z + 0.06, z + 0.2, 'mbIron', { tag: 'goose.plate' });
    lamp(C, e, n - 0.58, z - 0.1, '#ffd9a0', 0.26, 1.9); C.goose.push({ fixture: 'gooseneck', kind: 'incandescent', sign: signId, at: [e, n - 0.58, z - 0.095], col: '#ffd9a0', I: 0.26, r: 1.9 }); if (signId != null) C.signs[signId].lamps++; }
  /* a wall lantern (a box lamp on a bracket); kind: its kind of light (LIGHT), incandescent unless named */
  function lantern(C, e, n, z, mat, kind) { kind = kind || 'incandescent'; const col = LIGHT[kind]; box(C, e - 0.05, e + 0.05, n - 0.16, n, z + 0.12, z + 0.18, mat || 'mbIron', { tag: 'lantern.arm' });
    box(C, e - 0.1, e + 0.1, n - 0.3, n - 0.1, z - 0.18, z + 0.16, mat || 'mbIron', { tag: 'lantern.body' });
    box(C, e - 0.07, e + 0.07, n - 0.31, n - 0.29, z - 0.12, z + 0.1, 'mbLensW', { tag: 'lamp.lens', em: 'glow:amber' }); lamp(C, e, n - 0.25, z, col, 0.22, 1.7); C.goose.push({ fixture: 'wall lantern', kind, sign: null, at: [e, n - 0.3, z - 0.01], col, I: 0.22, r: 1.7 }); }
  /* a door leaf with an optional glazed upper part and a transom; doors face south at n */
  function door(C, e0, e1, n, z0, z1, mat, o) { o = o || {}; const fm = o.frame || 'mbTrimW', s = 0.1;
    box(C, e0 - s, e0, n - 0.06, n, z0, z1 + s, fm, { tag: 'door.frame' }); box(C, e1, e1 + s, n - 0.06, n, z0, z1 + s, fm, { tag: 'door.frame' }); box(C, e0, e1, n - 0.06, n, z1, z1 + s, fm, { tag: 'door.frame' });
    plate(C, e0, e1, n - 0.02, z0, z1, mat, { tag: 'door.leaf' });
    if (o.glass) { const g0 = z0 + (z1 - z0) * (o.glassFrom || 0.45), m = 0.12, leaves = o.leaves || 1, lw = (e1 - e0) / leaves, em = pane(C, { lit: !!o.lit, e0, e1, z0: g0, z1: z1 - m });
      for (let k = 0; k < leaves; k++) plate(C, e0 + k * lw + m, e0 + (k + 1) * lw - m, n - 0.025, g0, z1 - m, 'glass', { tag: 'win.pane', em }); }
    if (o.leaves === 2) box(C, (e0 + e1) / 2 - 0.03, (e0 + e1) / 2 + 0.03, n - 0.04, n - 0.02, z0, z1, mat, { tag: 'door.meet', b: -1 });
    if (o.transom) { const em = pane(C, { lit: !!o.lit, e0, e1, z0: z1 + s, z1: z1 + s + o.transom });
      plate(C, e0, e1, n - 0.02, z1 + s, z1 + s + o.transom, 'glass', { tag: 'win.pane', em }); box(C, e0 - s, e1 + s, n - 0.06, n, z1 + s + o.transom, z1 + 2 * s + o.transom, fm, { tag: 'door.frame' });
      box(C, e0 - s, e0, n - 0.06, n, z1 + s, z1 + s + o.transom, fm, { tag: 'door.frame' }); box(C, e1, e1 + s, n - 0.06, n, z1 + s, z1 + s + o.transom, fm, { tag: 'door.frame' }); }
    C.st.push({ id: o.id || 'door', verb: 'enter', at: [(e0 + e1) / 2, n, z0], stand: [(e0 + e1) / 2, n - 0.8] }); }
  /* steps up to a door: k treads of rise r from the ground to z, centred on e, w wide, stepping south from n */
  function steps(C, e, n, w, z, k, mat) { const r = z / k, g = 0.3; for (let i = 0; i < k; i++) box(C, e - w / 2, e + w / 2, n - (k - i) * g, n, i * r, (i + 1) * r, mat || 'mbGranite', { tag: 'steps' }); }
  function shrub(C, e, n, z, r, mat) { box(C, e - r, e + r, n - r * 0.8, n + r * 0.8, z, z + r * 1.1, mat || 'mbLeaf', { tag: 'shrub' }); box(C, e - r * 0.6, e + r * 0.6, n - r * 0.5, n + r * 0.5, z + r * 1.1, z + r * 1.5, mat || 'mbLeaf', { tag: 'shrub', b: 1 }); }
  /* a quad by its four corners (plan e, n, z) */
  const Q = (C, pts, mat, o) => F(C, pts, mat, o || {});
  /* a hipped (mansard or roof) ring of four slopes from the rectangle [e0,e1]x[n0,n1] at z0 inset by i to z1 */
  function slopes(C, e0, e1, n0, n1, z0, z1, i, mat, tag, sides) { sides = sides || 'SEWN';
    if (sides.includes('S')) Q(C, [[e0, n0, z0], [e1, n0, z0], [e1 - i, n0 + i, z1], [e0 + i, n0 + i, z1]], mat, { tag: tag + '.S' });
    if (sides.includes('E')) Q(C, [[e1, n0, z0], [e1, n1, z0], [e1 - i, n1 - i, z1], [e1 - i, n0 + i, z1]], mat, { tag: tag + '.E' });
    if (sides.includes('W')) Q(C, [[e0, n1, z0], [e0, n0, z0], [e0 + i, n0 + i, z1], [e0 + i, n1 - i, z1]], mat, { tag: tag + '.W' });
    if (sides.includes('N')) Q(C, [[e1, n1, z0], [e0, n1, z0], [e0 + i, n1 - i, z1], [e1 - i, n1 - i, z1]], mat, { tag: tag + '.N' }); }
  const rect = (e0, e1, n0, n1) => [[e0, n0], [e1, n0], [e1, n1], [e0, n1]];
  /* a ring of four boxes t thick round [e0,e1]x[n0,n1] (a parapet coping, a fascia) */
  function ring(C, e0, e1, n0, n1, z0, z1, t, mat, tag) { box(C, e0, e1, n0, n0 + t, z0, z1, mat, { tag }); box(C, e0, e1, n1 - t, n1, z0, z1, mat, { tag });
    box(C, e0, e0 + t, n0 + t, n1 - t, z0, z1, mat, { tag }); box(C, e1 - t, e1, n0 + t, n1 - t, z0, z1, mat, { tag }); }
  /* a hip roof over [e0,e1]x[n0,n1] from z0 to a ridge at z1 along the longer side; triangles at the short ends */
  function hip(C, e0, e1, n0, n1, z0, z1, mat, tag) { const W = e1 - e0, D = n1 - n0;
    if (D >= W) { const i = W / 2, ec = (e0 + e1) / 2, ra = n0 + i, rb = n1 - i;
      F(C, [[e0, n0, z0], [e1, n0, z0], [ec, ra, z1]], mat, { tag: tag + '.S' }); F(C, [[e1, n1, z0], [e0, n1, z0], [ec, rb, z1]], mat, { tag: tag + '.N' });
      Q(C, [[e1, n0, z0], [e1, n1, z0], [ec, rb, z1], [ec, ra, z1]], mat, { tag: tag + '.E' }); Q(C, [[e0, n1, z0], [e0, n0, z0], [ec, ra, z1], [ec, rb, z1]], mat, { tag: tag + '.W' }); }
    else { const i = D / 2, nc = (n0 + n1) / 2, ra = e0 + i, rb = e1 - i;
      Q(C, [[e0, n0, z0], [e1, n0, z0], [rb, nc, z1], [ra, nc, z1]], mat, { tag: tag + '.S' }); Q(C, [[e1, n1, z0], [e0, n1, z0], [ra, nc, z1], [rb, nc, z1]], mat, { tag: tag + '.N' });
      F(C, [[e1, n0, z0], [e1, n1, z0], [rb, nc, z1]], mat, { tag: tag + '.E' }); F(C, [[e0, n1, z0], [e0, n0, z0], [ra, nc, z1]], mat, { tag: tag + '.W' }); } }

  // ===================================================================================================================================================
  // THE RESTAURANT AND BAR (structure.nmc_restaurant_bar). The row: ManorIso, its harbourmaster preset (painted cream, slate-blue roof, two
  // dormers, shutters); the def: "a converted Second Empire manor", footprint 13.25 x 17.5 m, its door to Water Street, frontM 12 (the body's
  // front 3.25 m behind the foot point, on the lot's front edge). Drawn here: two storeys of painted clapboard on a granite plinth, a bracketed
  // cornice, a mansard in two slates with dormers, a central pavilion rising to a mansard tower, the restaurant's door in the pavilion and the
  // bar's door in the east bay (the side the terrace and the square are on). Signs: RESTAURANT over the pavilion door, BAR over the bar door,
  // each a board on the fascia under two goosenecks. The record names no house name: these are trade words (the owner names the place).
  def('restaurantBar', 'The restaurant and bar', [-6.95, 6.95, 1.6, 21.05], function (C) {
    const W2 = 6.625, NF = 3.25, NB = 20.75, PV = 2.2, NP = NF - 0.6, zP = 0.45, z1 = 4.45, z2 = 7.55, zC = 8.25, zM = 11.25, zT = 11.45, ins = 0.95;
    const lit = (k) => hsh(k, 7, 31) < 0.45;
    box(C, -W2 - 0.06, W2 + 0.06, NF - 0.06, NB + 0.06, 0, zP, 'mbGranite', { tag: 'plinth' });
    box(C, -PV - 0.06, PV + 0.06, NP - 0.06, NF, 0, zP, 'mbGranite', { tag: 'plinth' });
    // the body: the side bays' front wall with its windows (clapboard), the pavilion's wall 0.6 m proud of it, and the rest a box
    box(C, -W2, W2, NF + 0.3, NB, zP, zC, 'mbCream', { tag: 'wall.clap', noS: true, noTop: true });
    const holesSide = (cs) => cs.flatMap(c => [{ u0: c - 0.6 + W2, u1: c + 0.6 + W2, z0: 1.05, z1: 3.3 }, { u0: c - 0.5 + W2, u1: c + 0.5 + W2, z0: 5.15, z1: 7.05 }]);
    const sideHoles = holesSide([-5.2, -3.5, 5.3]).concat([{ u0: 3.2 - 0.5 + W2, u1: 3.2 + 0.5 + W2, z0: zP, z1: 2.85 }, { u0: 3.2 - 0.5 + W2, u1: 3.2 + 0.5 + W2, z0: 2.95, z1: 3.4 }, { u0: 3.2 - 0.5 + W2, u1: 3.2 + 0.5 + W2, z0: 5.15, z1: 7.05 }]);
    wall(C, { a: [-W2, NF], b: [W2, NF], out: [0, -1], z0: zP, top: zC, eave: zC, holes: sideHoles.filter(h => h.u0 < W2 - PV || h.u1 > W2 + PV), mat: 'mbCream', revMat: 'mbTrimW', tag: 'wall.clap', t: 0.3 });
    box(C, -PV, PV, NP, NF, zP, zC, 'mbCream', { tag: 'wall.clap', noS: true, noTop: true });
    const pvHoles = [{ u0: PV - 0.8, u1: PV + 0.8, z0: zP, z1: 2.85 }, { u0: PV - 0.8, u1: PV + 0.8, z0: 2.95, z1: 3.4 }, { u0: PV - 1.2, u1: PV - 0.95, z0: 1.0, z1: 2.85 }, { u0: PV + 0.95, u1: PV + 1.2, z0: 1.0, z1: 2.85 },
      { u0: PV - 1.25, u1: PV - 0.3, z0: 5.0, z1: 7.1 }, { u0: PV + 0.3, u1: PV + 1.25, z0: 5.0, z1: 7.1 }];
    wall(C, { a: [-PV, NP], b: [PV, NP], out: [0, -1], z0: zP, top: zC, eave: zC, holes: pvHoles, mat: 'mbCream', revMat: 'mbTrimW', tag: 'wall.clap', t: 0.3 });
    // corner boards and the band between the floors
    for (const [e, n] of [[-W2, NF], [W2, NF], [-PV, NP], [PV, NP]]) box(C, e - 0.13, e + 0.13, n - 0.06, n + 0.06, zP, z2, 'mbTrimW', { tag: 'trim.corner' });
    box(C, -W2 - 0.06, W2 + 0.06, NF - 0.1, NF, z1 - 0.1, z1 + 0.12, 'mbTrimW', { tag: 'trim.band' }); box(C, -PV - 0.06, PV + 0.06, NP - 0.1, NP, z1 - 0.1, z1 + 0.12, 'mbTrimW', { tag: 'trim.band' });
    // the ground floor: the fascia, the windows, the two doors
    box(C, -W2, -PV, NF - 0.08, NF, 3.55, z1 - 0.1, 'mbTrimW', { tag: 'trim.fascia' }); box(C, PV, W2, NF - 0.08, NF, 3.55, z1 - 0.1, 'mbTrimW', { tag: 'trim.fascia' }); box(C, -PV, PV, NP - 0.08, NP, 3.55, z1 - 0.1, 'mbTrimW', { tag: 'trim.fascia' });
    for (const c of [-5.2, -3.5, 5.3]) windowIn(C, c - 0.6, c + 0.6, NF, 1.05, 3.3, { cols: 2, rows: 3, lit: true, cafeZ: 1.85, surround: 0.1, frame: 'mbTrimW' });
    door(C, -0.8, 0.8, NP, zP, 2.85, 'mbOxblood', { glass: true, glassFrom: 0.42, leaves: 2, lit: true, transom: 0.45, id: 'door.restaurant' });
    for (const s of [-1, 1]) windowIn(C, s > 0 ? 0.95 : -1.2, s > 0 ? 1.2 : -0.95, NP, 1.0, 2.85, { lit: true, sill: false });
    door(C, 2.7, 3.7, NF, zP, 2.85, 'mbOxblood', { glass: true, glassFrom: 0.45, lit: true, transom: 0.45, id: 'door.bar' });
    steps(C, 0, NP, 2.4, zP, 3); steps(C, 3.2, NF, 1.4, zP, 3);
    for (const e of [-1.55, 1.55]) lantern(C, e, NP, 2.55);
    // the signs and their goosenecks; the restaurant's name (THE TIDE TABLE) was decided 12-05. The building is old (rustic, round 7), so
    // both are painted boards, each lit by two warm goosenecks; round 5's neon BAR went back to paint
    const sR = sign(C, 'THE TIDE TABLE', 0, NP - 0.08, 3.58, 4.3, 4.3, { face: 'mid', words: 'words.nmc_restaurant_bar' }), sB = sign(C, 'BAR', 4.35, NF - 0.08, 3.58, 4.3, 2.1, { face: 'mid' });
    for (const e of [-1.6, 1.6]) goose(C, sR, e, NP - 0.08, 4.98); for (const e of [3.8, 4.9]) goose(C, sB, e, NF - 0.08, 4.98);
    // the upper floor: windows with hoods and shutters
    const upper = [[-5.2, NF], [-3.5, NF], [3.2, NF], [5.3, NF], [-0.775, NP], [0.775, NP]];
    upper.forEach(([c, n], k) => { const w = n === NP ? 0.475 : 0.5, z0 = n === NP ? 5.0 : 5.15, zt = n === NP ? 7.1 : 7.05;
      windowIn(C, c - w, c + w, n, z0, zt, { cols: 2, rows: 2, lit: lit(k), drape: hsh(k, 3, 5) < 0.5 ? [c - w, c - w * 0.35] : [c + w * 0.35, c + w], surround: 0.09, hood: true });
      if (n === NF) for (const s of [-1, 1]) box(C, c + s * (w + 0.12) - 0.15, c + s * (w + 0.12) + 0.15, n - 0.05, n, z0, zt, 'mbShutter', { tag: 'shutter' }); });
    // the frieze, the brackets and the cornice
    box(C, -W2 - 0.04, W2 + 0.04, NF - 0.04, NB + 0.04, z2, z2 + 0.32, 'mbTrimW', { tag: 'trim.frieze', noTop: true });
    box(C, -PV - 0.04, PV + 0.04, NP - 0.04, NF, z2, z2 + 0.32, 'mbTrimW', { tag: 'trim.frieze', noTop: true });
    for (let e = -W2 + 0.3; e <= W2 - 0.25; e += 0.82) { const n = Math.abs(e) <= PV ? NP : NF; box(C, e - 0.07, e + 0.07, n - 0.26, n, z2 + 0.05, z2 + 0.4, 'mbTrimW', { tag: 'trim.bracket', b: -1 }); }
    box(C, -W2 - 0.3, W2 + 0.3, NF - 0.3, NB + 0.3, z2 + 0.32, zC, 'mbTrimW', { tag: 'trim.cornice' });
    box(C, -PV - 0.3, PV + 0.3, NP - 0.3, NF, z2 + 0.32, zC, 'mbTrimW', { tag: 'trim.cornice' });
    // the mansard: two slates in three bands, a flat deck with its curb; the tower's mansard over the pavilion
    const band = (e0, e1, n0, n1, za, zb, i, tag) => { const zq = [za, za + (zb - za) * 0.42, za + (zb - za) * 0.66, zb], iq = [0, i * 0.42, i * 0.66, i];
      for (let k = 0; k < 3; k++) slopes(C, e0 + iq[k], e1 - iq[k], n0 + iq[k], n1 - iq[k], zq[k], zq[k + 1], iq[k + 1] - iq[k], k === 1 ? 'mbSlateB' : 'mbSlate', tag); };
    band(-W2 + 0.05, W2 - 0.05, NF + 0.05, NB - 0.05, zC, zM, ins, 'roof.mansard');
    hip(C, -W2 + ins, W2 - ins, NF + ins, NB - ins, zM, zM + 1.5, 'mbSlate', 'roof.hip');
    box(C, -W2 + ins - 0.04, W2 - ins + 0.04, NF + ins - 0.04, NF + ins + 0.06, zM - 0.02, zM + 0.14, 'mbIron', { tag: 'roof.cresting' });
    const TN0 = NP + 0.05, TN1 = NF + 3.6, zTw = 12.85;
    band(-PV - 0.1, PV + 0.1, TN0, TN1, zC, zTw, 0.62, 'roof.tower');
    box(C, -PV + 0.52, PV - 0.52, TN0 + 0.62, TN1 - 0.62, zTw - 0.1, zTw + 0.06, 'mbSlate', { tag: 'roof.cap' });
    box(C, -PV + 0.48, PV - 0.48, TN0 + 0.58, TN0 + 0.68, zTw - 0.02, zTw + 0.14, 'mbIron', { tag: 'roof.cresting' });
    stick(C, [0, (TN0 + TN1) / 2, zTw + 0.06], [0, (TN0 + TN1) / 2, zTw + 0.8], 0.07, 'mbIron', { tag: 'roof.finial' });
    // dormers on the main mansard and on the tower
    const dormer = (c, n, za, w, h, k) => { const zt = za + h; box(C, c - w / 2 - 0.12, c + w / 2 + 0.12, n, n + 1.1, za, zt, 'mbTrimW', { tag: 'dormer.cheek' });
      windowIn(C, c - w / 2, c + w / 2, n, za + 0.22, zt - 0.12, { cols: 2, rows: 2, lit: lit(20 + k), drape: [c - w / 2, c - w / 6], set: -0.03, sill: false, frame: 'mbTrimW' });
      Q(C, [[c - w / 2 - 0.22, n - 0.06, zt], [c + w / 2 + 0.22, n - 0.06, zt], [c, n - 0.06, zt + 0.5]], 'mbTrimW', { tag: 'dormer.pediment' });
      Q(C, [[c - w / 2 - 0.26, n - 0.08, zt - 0.02], [c, n - 0.08, zt + 0.52], [c, n + 1.1, zt + 0.52], [c - w / 2 - 0.26, n + 1.1, zt - 0.02]], 'mbSlate', { tag: 'dormer.roof' });
      Q(C, [[c + w / 2 + 0.26, n - 0.08, zt - 0.02], [c, n - 0.08, zt + 0.52], [c, n + 1.1, zt + 0.52], [c + w / 2 + 0.26, n + 1.1, zt - 0.02]], 'mbSlate', { tag: 'dormer.roof' }); };
    dormer(-4.35, NF + 0.12, zC + 0.15, 1.05, 1.75, 0); dormer(4.35, NF + 0.12, zC + 0.15, 1.05, 1.75, 1); dormer(0, TN0 + 0.2, zC + 0.3, 1.25, 2.2, 2);
    // chimneys and the kitchen's exhaust on the deck
    for (const e of [-4.7, 4.7]) { box(C, e - 0.45, e + 0.45, NB - 4.6, NB - 3.9, zM - 0.4, 12.65, 'mbBrick', { tag: 'chimney' }); box(C, e - 0.55, e + 0.55, NB - 4.7, NB - 3.8, 12.65, 12.8, 'mbGranite', { tag: 'chimney.cap' }); }
    box(C, 1.6, 2.8, NB - 7.6, NB - 6.6, zM + 0.45, zM + 1.05, 'mbAlu', { tag: 'roof.exhaust' }); cyl(C, 2.2, NB - 7.1, 0.38, zM + 1.05, zM + 1.4, 10, 'mbAlu', { tag: 'roof.exhaust', top: 'mbAlu' });
    // planters at the foot of the restaurant's steps
    for (const e of [-1.7, 1.7]) { box(C, e - 0.32, e + 0.32, NP - 1.15, NP - 0.6, 0, 0.5, 'mbIron', { tag: 'planter' }); shrub(C, e, NP - 0.88, 0.5, 0.3); }
    C.dims = { w: 13.25, d: 17.5, h: zTw + 0.8, floor: zP, front: NF, back: NB };
    C.blocks.push(rect(-W2, W2, NF, NB), rect(-PV, PV, NP, NF), rect(-1.2, 1.2, NP - 0.9, NP), rect(2.5, 3.9, NF - 0.9, NF));
  });

  // ===================================================================================================================================================
  // THE CANNERY LOFT BLOCK (structure.nmc_plaza_cannery). The row: WalkupIso cannery8Loft (luxury tier: dark reclaimed brick in deep reveals,
  // tall steel-framed industrial glazing, loggias carved into the mass, a bronze portal at the entry, brick piers, a planted parapet, a
  // pergola over the roof deck, a riveted tank on legs and a blocked-up loading bay with its hoist beam). Footprint 30.3 x 20.9 m, two storeys,
  // frontM 12.3 (the front 1.85 m behind the foot point), its entry 12.19 m east of the centre. No shop: CANNERY is the old works' name in
  // the brick of the parapet, not a sign.
  def('canneryLofts', 'The cannery loft block', [-15.4, 15.4, 0.95, 22.85], function (C) {
    const W2 = 15.15, NF = 1.85, NB = 22.75, zP = 0.5, z1 = 4.5, z2 = 8.5, zPa = 9.95, bays = 7, bw = 30.3 / bays, eE = 12.19;
    const nameE = -bw * 1.5, nameW = 3.8, panel = [nameE - 2.5, nameE + 2.5], zPan = 11.0, zPl = 9.7; // the name panel over the parapet; the planters' top
    const cx = (b) => -W2 + bw * (b + 0.5), lit = (k) => hsh(k, 11, 3) < 0.6, blind = (k) => hsh(k, 5, 9);
    box(C, -W2 - 0.05, W2 + 0.05, NF - 0.05, NB + 0.05, 0, zP, 'mbConc', { tag: 'plinth' });
    box(C, -W2, W2, NF + 0.3, NB, zP, zPa, 'mbInk', { tag: 'wall.brick', noS: true, noTop: true });
    const holes = [], loggia = [1, 5], hoistBay = 3;
    for (let b = 0; b < bays; b++) { const c = cx(b);
      if (b === 6) holes.push({ u0: eE - 1.1 + W2, u1: eE + 1.1 + W2, z0: zP, z1: 3.35 }); else holes.push({ u0: c - 1.5 + W2, u1: c + 1.5 + W2, z0: 1.0, z1: 4.0 });
      if (loggia.includes(b)) holes.push({ u0: c - 1.85 + W2, u1: c + 1.85 + W2, z0: z1 + 0.1, z1: 8.05 }); else if (b !== hoistBay) holes.push({ u0: c - 1.5 + W2, u1: c + 1.5 + W2, z0: 5.0, z1: 8.0 }); }
    wall(C, { a: [-W2, NF], b: [W2, NF], out: [0, -1], z0: zP, top: zPa, eave: zPa, holes, mat: 'mbInk', revMat: 'mbInk', tag: 'wall.brick', t: 0.3 });
    // piers between the bays, the soldier course over each floor, the coping
    for (let b = 0; b <= bays; b++) { const e = -W2 + bw * b; box(C, e - 0.32, e + 0.32, NF - 0.2, NF, zP, z2 + 0.2, 'mbInk', { tag: 'pier', b: 1 }); }
    box(C, -W2 - 0.05, W2 + 0.05, NF - 0.12, NF, z1 - 0.05, z1 + 0.35, 'mbInk', { tag: 'band', b: -1 }); box(C, -W2 - 0.05, W2 + 0.05, NF - 0.12, NF, z2 + 0.15, z2 + 0.45, 'mbInk', { tag: 'band', b: -1 });
    ring(C, -W2 - 0.12, W2 + 0.12, NF - 0.12, NB + 0.12, zPa, zPa + 0.14, 0.42, 'mbConc', 'coping');
    // the industrial windows: steel frames, a grid of small panes, a stone sill; blinds at different heights per loft
    let k = 0; for (let b = 0; b < bays; b++) { const c = cx(b);
      if (b !== 6) windowIn(C, c - 1.5, c + 1.5, NF, 1.0, 4.0, { cols: 5, rows: 5, bar: 0.07, frame: 'mbSteel', lit: lit(k), blindZ: 4.0 - 3.0 * (0.15 + 0.45 * blind(k)), sillMat: 'mbConc', set: 0.16 }), k++;
      if (!loggia.includes(b) && b !== hoistBay) windowIn(C, c - 1.5, c + 1.5, NF, 5.0, 8.0, { cols: 5, rows: 5, bar: 0.07, frame: 'mbSteel', lit: lit(k), blindZ: 8.0 - 3.0 * (0.15 + 0.45 * blind(k)), sillMat: 'mbConc', set: 0.16 }), k++; }
    // the loggias: a floor, a back wall of glazed doors, a steel and glass balustrade, a planter
    for (const b of loggia) { const c = cx(b), nb = NF + 1.5; flat(C, c - 1.85, c + 1.85, NF, nb, z1 + 0.1, 'mbConc', { tag: 'loggia.floor' });
      plate(C, c - 1.85, c + 1.85, nb, z1 + 0.1, 8.05, 'mbInk', { tag: 'loggia.back', b: -1 });
      windowIn(C, c - 1.4, c + 1.4, nb - 0.02, z1 + 0.15, 7.6, { cols: 4, rows: 1, bar: 0.08, frame: 'mbSteel', lit: lit(30 + b), drape: [c + 0.5, c + 1.4], set: 0.0, sill: false });
      box(C, c - 1.85, c + 1.85, NF + 0.05, NF + 0.12, z1 + 0.1, z1 + 1.15, 'glass', { tag: 'loggia.glass' }); box(C, c - 1.85, c + 1.85, NF + 0.02, NF + 0.14, z1 + 1.15, z1 + 1.22, 'mbSteel', { tag: 'loggia.rail' });
      box(C, c + 0.6, c + 1.6, nb - 0.5, nb - 0.1, z1 + 0.1, z1 + 0.5, 'mbTimber', { tag: 'loggia.planter' }); shrub(C, c + 1.1, nb - 0.3, z1 + 0.5, 0.32); }
    // the blocked-up loading bay and its hoist beam
    { const c = cx(hoistBay); box(C, c - 1.2, c + 1.2, NF - 0.04, NF, 5.0, 8.0, 'mbInk', { tag: 'bay.infill', b: -1 }); box(C, c - 1.4, c + 1.4, NF - 0.1, NF, 8.0, 8.25, 'mbSteel', { tag: 'bay.lintel' });
      box(C, c - 0.1, c + 0.1, NF - 1.3, NF + 0.6, zPa - 0.4, zPa - 0.15, 'mbSteel', { tag: 'hoist.beam' }); box(C, c - 0.05, c + 0.05, NF - 1.2, NF - 1.1, zPa - 0.9, zPa - 0.4, 'mbSteel', { tag: 'hoist.hook' }); }
    // the bronze portal at the entry
    { const e = eE; box(C, e - 1.35, e + 1.35, NF - 0.25, NF, zP, 3.6, 'mbBronze', { tag: 'portal', noTop: false }); door(C, e - 1.0, e + 1.0, NF - 0.25, zP, 2.8, 'mbBronze', { glass: true, glassFrom: 0.05, leaves: 2, lit: true, transom: 0.4, frame: 'mbBronze', id: 'door.cannery' });
      steps(C, e, NF - 0.25, 2.4, zP, 2, 'mbConc'); for (const s of [-1, 1]) lantern(C, e + s * 1.6, NF, 2.4, 'mbBronze'); }
    // the roof: membrane, planters behind the parapet, a pergola over a deck, the tank on legs, two skylights
    box(C, -W2 + 0.3, W2 - 0.3, NF + 0.3, NB - 0.3, z2 + 0.4, z2 + 0.5, 'mbMembrane', { tag: 'roof.deck' });
    for (let e = -W2 + 1.2; e < W2 - 1; e += 2.3) { box(C, e - 0.85, e + 0.85, NF + 0.5, NF + 1.1, z2 + 0.5, zPl, 'mbTimber', { tag: 'roof.planter' }); shrub(C, e - 0.35, NF + 0.8, zPl, 0.4); shrub(C, e + 0.4, NF + 0.8, zPl, 0.34, 'mbShutter'); }
    flat(C, -12, -3, NF + 3, NF + 10, z2 + 0.52, 'mbTimber', { tag: 'roof.decking' });
    for (const e of [-11.6, -7.5, -3.4]) for (const n of [NF + 3.4, NF + 9.6]) box(C, e - 0.1, e + 0.1, n - 0.1, n + 0.1, z2 + 0.52, z2 + 3.1, 'mbTimber', { tag: 'pergola.post' });
    for (const n of [NF + 3.4, NF + 9.6]) box(C, -12, -3, n - 0.1, n + 0.1, z2 + 3.1, z2 + 3.35, 'mbTimber', { tag: 'pergola.beam' });
    for (let e = -11.7; e <= -3.2; e += 0.75) box(C, e - 0.05, e + 0.05, NF + 3.1, NF + 9.9, z2 + 3.35, z2 + 3.5, 'mbTimber', { tag: 'pergola.rafter', b: 1 });
    { const e = 9.5, n = NB - 5; for (const [a, b] of [[-1, -1], [1, -1], [1, 1], [-1, 1]]) box(C, e + a * 1.05 - 0.08, e + a * 1.05 + 0.08, n + b * 1.05 - 0.08, n + b * 1.05 + 0.08, z2 + 0.5, z2 + 3.0, 'mbSteel', { tag: 'tank.leg' });
      box(C, e - 1.3, e + 1.3, n - 1.3, n + 1.3, z2 + 3.0, z2 + 3.12, 'mbSteel', { tag: 'tank.deck' }); cyl(C, e, n, 1.3, z2 + 3.12, z2 + 5.4, 14, 'mbBrick', { tag: 'tank.body', top: 'mbBrick' });
      cyl(C, e, n, 1.36, z2 + 3.12, z2 + 3.3, 14, 'mbSteel', { tag: 'tank.hoop' }); cyl(C, e, n, 1.36, z2 + 4.6, z2 + 4.72, 14, 'mbSteel', { tag: 'tank.hoop' }); }
    for (const e of [2, 6.5]) box(C, e - 1.0, e + 1.0, NF + 7, NF + 9, z2 + 0.5, z2 + 0.95, 'mbGlassSky', { tag: 'roof.skylight' });
    // the raised name panel: brick on the parapet's coping, its own coping; the name painted on it in the tall face; two goosenecks
    box(C, panel[0], panel[1], NF, NF + 0.3, zPa + 0.14, zPan, 'mbInk', { tag: 'wall.brick' });
    box(C, panel[0] - 0.12, panel[1] + 0.12, NF - 0.12, NF + 0.42, zPan, zPan + 0.14, 'mbConc', { tag: 'coping' });
    const sC = sign(C, 'CANNERY', nameE, NF, z2 + 0.55, zPa, nameW, { mat: 'mbInk', edge: false, face: 'tall', ink: '#d6c49a', inkLit: null });
    C.signs[sC].board = 'the old works’ name painted on the parapet’s brick, not a shop sign';
    for (const e of [nameE - 1.3, nameE + 1.3]) goose(C, sC, e, NF, zPa + 0.68);
    C.dims = { w: 30.3, d: 20.9, h: z2 + 5.4, floor: zP, front: NF, back: NB, namePanel: zPan + 0.14 };
    C.blocks.push(rect(-W2, W2, NF, NB), rect(eE - 1.35, eE + 1.35, NF - 0.85, NF));
  });

  // ===================================================================================================================================================
  // THE WALK-UP (structure.nmc_plaza_walkup). The row: WalkupIso walkup8 (basic tier: concrete-banded buff brick, wide horizontal aluminium
  // sliders, an open galvanised stair tower bolted to the core's end, a thin metal fascia, no coping, no chimneys; the lived-in pass: blinds at
  // different heights, a window air conditioner on some, satellite dishes). Footprint 22.6 x 18.9 m (the stair tower beyond it to e 14.28),
  // two storeys, frontM 10.99 (the front 1.54 m behind the foot point), its entry 8.59 m east of the centre. No shop and no words.
  def('walkup', 'The walk-up', [-11.4, 14.4, 0.7, 20.5], function (C) {
    const W2 = 11.3, NF = 1.54, NB = 20.44, zP = 0.45, bands = [zP, 3.45, 6.45], zF = 6.95, eE = 8.59, cols = [-9.0, -5.2, -1.4, 2.4];
    const lit = (k) => hsh(k, 13, 7) < 0.6, blind = (k) => hsh(k, 2, 17);
    box(C, -W2 - 0.04, W2 + 0.04, NF - 0.04, NB + 0.04, 0, zP, 'mbConc', { tag: 'plinth' });
    box(C, -W2, W2, NF + 0.3, NB, zP, zF - 0.2, 'mbBuff', { tag: 'wall.buff', noS: true, noTop: true });
    const holes = []; for (let f = 0; f < 2; f++) { const z0 = bands[f] + 1.05, z1 = z0 + 1.3; for (const c of cols) holes.push({ u0: c - 1.2 + W2, u1: c + 1.2 + W2, z0, z1 }); holes.push({ u0: (f ? 6.6 : eE - 0.8) + W2, u1: (f ? 8.0 : eE + 0.8) + W2, z0: f ? z0 : zP + 0.3, z1: f ? z1 : 2.8 }); }
    wall(C, { a: [-W2, NF], b: [W2, NF], out: [0, -1], z0: zP, top: zF - 0.2, eave: zF - 0.2, holes, mat: 'mbBuff', revMat: 'mbConc', tag: 'wall.buff', t: 0.25 });
    for (const z of bands) box(C, -W2 - 0.06, W2 + 0.06, NF - 0.06, NB + 0.06, z, z + 0.3, 'mbConc', { tag: 'band' });
    ring(C, -W2 - 0.1, W2 + 0.1, NF - 0.1, NB + 0.1, zF - 0.2, zF, 0.2, 'mbAlu', 'fascia');
    let k = 0; for (let f = 0; f < 2; f++) { const z0 = bands[f] + 1.05, z1 = z0 + 1.3;
      for (const c of cols) { const ac = hsh(k, 21, 4) < 0.3; windowIn(C, c - 1.2, c + 1.2, NF, z0, z1, { cols: 2, bar: 0.07, frame: 'mbAlu', lit: lit(k), blindZ: z1 - 1.3 * (0.2 + 0.6 * blind(k)), sillMat: 'mbConc', set: 0.12 });
        if (ac) { const e = c + (hsh(k, 1, 1) < 0.5 ? -0.75 : 0.75); box(C, e - 0.32, e + 0.32, NF - 0.35, NF + 0.1, z0 + 0.02, z0 + 0.42, 'mbAlu', { tag: 'ac.unit' }); box(C, e - 0.28, e + 0.28, NF - 0.36, NF - 0.35, z0 + 0.08, z0 + 0.36, 'mbSteel', { tag: 'ac.grille' }); }
        k++; }
      if (f) windowIn(C, 6.6, 8.0, NF, z0, z1, { cols: 1, frame: 'mbAlu', lit: true, sillMat: 'mbConc', set: 0.12 }); }
    door(C, eE - 0.8, eE + 0.8, NF, zP + 0.3, 2.65, 'mbAlu', { glass: true, glassFrom: 0.04, leaves: 2, lit: true, frame: 'mbAlu', id: 'door.walkup' });
    box(C, eE - 1.4, eE + 1.4, NF - 1.1, NF, 2.95, 3.12, 'mbConc', { tag: 'canopy' }); box(C, eE - 1.1, eE + 1.1, NF - 0.9, NF, 0, zP + 0.3, 'mbConc', { tag: 'entry.landing' });
    steps(C, eE, NF - 0.9, 2.2, zP + 0.3, 2, 'mbConc'); lantern(C, eE - 1.15, NF, 2.3, 'mbAlu', 'fluorescent'); lantern(C, eE + 1.15, NF, 2.3, 'mbAlu', 'fluorescent');
    box(C, 10.0, 10.9, NF - 0.12, NF, 1.0, 1.75, 'mbAlu', { tag: 'mailwall' }); for (let i = 0; i < 4; i++) box(C, 10.05 + i * 0.21, 10.2 + i * 0.21, NF - 0.13, NF - 0.12, 1.1, 1.65, 'mbSteel', { tag: 'mailwall.slot', b: 1 });
    // the stair tower on the east end: posts, two landings, the flights, mesh balustrades, a roof over the top landing
    const t0 = W2, t1 = 14.28, n0 = 8.2, n1 = 12.6, zl = [bands[1] + 0.3, bands[2] + 0.3];
    for (const e of [t0 + 0.1, t1 - 0.1]) for (const n of [n0, n1]) box(C, e - 0.07, e + 0.07, n - 0.07, n + 0.07, 0, zF + 0.9, 'mbGalv', { tag: 'stair.post' });
    for (const z of zl) { box(C, t0, t1, n0, n0 + 1.4, z - 0.15, z, 'mbConc', { tag: 'stair.landing' }); box(C, t0, t1, n1 - 1.4, n1, z - 0.15, z, 'mbConc', { tag: 'stair.landing' }); }
    const flight = (e0, e1, na, za, nb, zb) => { Q(C, [[e0, na, za], [e1, na, za], [e1, nb, zb], [e0, nb, zb]], 'mbConc', { tag: 'stair.flight' }); for (const e of [e0, e1]) stick(C, [e, na, za], [e, nb, zb], 0.08, 'mbGalv', { tag: 'stair.stringer' }); };
    flight(t0 + 0.15, t0 + 1.4, n0 + 1.4, 0.05, n1 - 1.4, zl[0] - 0.15); flight(t1 - 1.4, t1 - 0.15, n1 - 1.4, zl[0], n0 + 1.4, zl[1] - 0.15);
    for (const z of [0.05, zl[0], zl[1]]) { box(C, t0 + 0.02, t1 - 0.02, n0 - 0.04, n0 + 0.04, z + 0.05, z + 1.05, 'mbGalv', { tag: 'stair.mesh', b: 1 }); box(C, t0, t1, n0 - 0.05, n0 + 0.05, z + 1.05, z + 1.12, 'mbGalv', { tag: 'stair.rail' }); }
    box(C, t1 - 0.04, t1 + 0.04, n0, n1, zl[0] + 0.05, zl[0] + 1.05, 'mbGalv', { tag: 'stair.mesh', b: 1 }); box(C, t1 - 0.04, t1 + 0.04, n0, n1, zl[1] + 0.05, zl[1] + 1.05, 'mbGalv', { tag: 'stair.mesh', b: 1 });
    box(C, t0 - 0.1, t1 + 0.2, n0 - 0.2, n1 + 0.2, zF + 0.9, zF + 1.02, 'mbAlu', { tag: 'stair.roof' }); lantern(C, t0 + 0.05, n0 + 0.7, zl[1] + 2.0, 'mbAlu', 'fluorescent');
    // the roof: membrane, two dishes, vents
    box(C, -W2 + 0.1, W2 - 0.1, NF + 0.1, NB - 0.1, zF - 0.25, zF - 0.1, 'mbMembrane', { tag: 'roof.deck' });
    for (const [e, n] of [[-7.5, NF + 0.6], [5.0, NF + 0.6]]) { box(C, e - 0.05, e + 0.05, n - 0.05, n + 0.05, zF, zF + 0.6, 'mbGalv', { tag: 'dish.mast' }); box(C, e - 0.34, e + 0.34, n - 0.12, n - 0.04, zF + 0.4, zF + 1.0, 'mbTrimW', { tag: 'dish' }); }
    for (const [e, n] of [[-4, 10], [2, 13], [7, 8]]) box(C, e - 0.3, e + 0.3, n - 0.3, n + 0.3, zF - 0.1, zF + 0.4, 'mbAlu', { tag: 'roof.vent' });
    C.dims = { w: 22.6, d: 18.9, h: zF + 1.02, floor: zP, front: NF, back: NB, stairTower: [t0, t1, n0, n1] };
    C.blocks.push(rect(-W2, W2, NF, NB), rect(t0, t1, n0, n1), rect(eE - 1.1, eE + 1.1, NF - 1.5, NF));
  });

  // ===================================================================================================================================================
  // THE COASTAL TERRACE (structure.nmc_plaza_terrace). The row: RowhouseIso coastalRow4 (luxury tier: a contemporary coastal block in standing
  // seam, cedar and glass), doorPaint varied (each door its own colour). Footprint 28 x 11.6 m, four houses of three storeys, frontM 7.34 (the
  // front 1.54 m behind the foot point), the four front doors at e -8.07, -1.07, 5.93 and 12.93. Each house its own front gable. No words.
  def('terrace', 'The coastal terrace', [-14.3, 14.3, 0.9, 13.5], function (C) {
    const W2 = 14, NF = 1.54, NB = 13.14, zP = 0.3, zE = 8.9, rise = 2.94, doors = [-8.07, -1.07, 5.93, 12.93], paints = ['mbDoorR', 'mbDoorT', 'mbDoorY', 'mbDoorB'];
    const lit = (k) => hsh(k, 17, 23) < 0.6;
    box(C, -W2 - 0.04, W2 + 0.04, NF - 0.04, NB + 0.04, 0, zP, 'mbConc', { tag: 'plinth' });
    box(C, -W2, W2, NF + 0.3, NB, zP, zE, 'mbCedar', { tag: 'wall.cedar', noS: true, noTop: true });
    let k = 0; const EVE = [[1, 1, 0, 'L'], [0, 1, 0, 'B'], [0, 1, 1, 'R'], [1, 0, 1, 'L']];
    for (let hI = 0; hI < 4; hI++) { const ev = EVE[hI]; const c = -10.5 + 7 * hI, e0 = c - 3.5, e1 = c + 3.5, dE = doors[hI];
      const holes = [{ u0: dE - 0.5 - e0, u1: dE + 0.5 - e0, z0: zP, z1: 2.6 }, { u0: c - 2.75 - e0, u1: c - 2.75 + 2.9 - e0, z0: 0.9, z1: 2.75 }, { u0: 0.75, u1: 6.25, z0: 3.4, z1: 5.8 }, { u0: 2.2, u1: 4.8, z0: 6.3, z1: 8.9 + 0.9 }];
      // ground floor in white panels, the floors above in cedar, the gable to its peak
      wall(C, { a: [e0, NF], b: [e1, NF], out: [0, -1], z0: zP, top: 3.1, eave: 3.1, holes: holes.filter(h => h.z0 < 3.1).map(h => Object.assign({}, h, { z1: Math.min(h.z1, 3.1) })), mat: 'mbTrimW', revMat: 'mbTrimW', tag: 'wall.panel', t: 0.3 });
      wall(C, { a: [e0, NF], b: [e1, NF], out: [0, -1], z0: 3.1, top: zE, eave: zE, gable: [3.5, zE + rise], holes: holes.filter(h => h.z0 >= 3.1), mat: 'mbCedar', revMat: 'mbTrimW', tag: 'wall.cedar', t: 0.3 });
      door(C, dE - 0.5, dE + 0.5, NF, zP, 2.45, paints[hI], { glass: false, frame: 'mbTrimW', id: 'door.house' + (hI + 1) });
      { const em = pane(C, { lit: !!ev[0], e0: dE - 0.3, e1: dE + 0.3, z0: 2.5, z1: 2.6 }); k++; }
      box(C, dE - 0.75, dE + 0.75, NF - 0.75, NF, 2.72, 2.84, 'mbSeam', { tag: 'door.canopy' }); lantern(C, dE + 0.75, NF, 2.15, 'mbSeam', 'LED');
      steps(C, dE, NF, 1.3, zP, 1, 'mbConc');
      windowIn(C, c - 2.75, c + 0.15, NF, 0.9, 2.75, { cols: 2, frame: 'mbSeam', lit: !!ev[0], blindZ: hI === 3 ? 2.2 : null, drape: hI === 0 ? [c - 2.75, c - 2.0] : null, sillMat: 'mbConc', set: 0.12 }); k++;
      windowIn(C, c - 2.75, c + 2.75, NF, 3.4, 5.8, { cols: 4, frame: 'mbSeam', lit: !!ev[1], drape: ev[3] === 'L' ? [c - 2.75, c - 1.95] : ev[3] === 'R' ? [c + 1.95, c + 2.75] : null, blindZ: ev[3] === 'B' ? 5.1 : null, sill: false, set: 0.12 }); k++;
      windowIn(C, c - 1.3, c + 1.3, NF, 6.3, 8.9 + 0.9, { cols: 2, rows: 2, frame: 'mbSeam', lit: !!ev[2], blindZ: 9.2, sill: false, set: 0.12 }); k++;
      // the balcony on the first floor: a slab, a glass balustrade, a steel rail
      box(C, c - 2.95, c + 2.95, NF - 0.95, NF, 3.18, 3.34, 'mbTrimW', { tag: 'balcony.slab' }); box(C, c - 2.95, c + 2.95, NF - 0.95, NF - 0.88, 3.34, 4.3, 'glass', { tag: 'balcony.glass' });
      box(C, c - 2.95, c + 2.95, NF - 0.97, NF - 0.86, 4.3, 4.36, 'mbSeam', { tag: 'balcony.rail' });
      // the gable roof: two standing-seam slopes, the ridge north-south, a verge board on each rake
      const nr0 = NF - 0.35, nr1 = NB + 0.25;
      Q(C, [[e0 - 0.05, nr0, zE - 0.04], [c, nr0, zE + rise], [c, nr1, zE + rise], [e0 - 0.05, nr1, zE - 0.04]], 'mbSeam', { tag: 'roof.seam.W' });
      Q(C, [[e1 + 0.05, nr0, zE - 0.04], [c, nr0, zE + rise], [c, nr1, zE + rise], [e1 + 0.05, nr1, zE - 0.04]], 'mbSeam', { tag: 'roof.seam.E' });
      for (const s of [-1, 1]) Q(C, [[c + s * 3.55, nr0 - 0.01, zE - 0.2], [c, nr0 - 0.01, zE + rise - 0.2], [c, nr0 - 0.01, zE + rise + 0.04], [c + s * 3.55, nr0 - 0.01, zE + 0.04]], 'mbTrimW', { tag: 'roof.verge' });
      box(C, c - 0.06, c + 0.06, nr0, nr1, zE + rise, zE + rise + 0.08, 'mbAlu', { tag: 'roof.ridge' }); }
    // the party fins between the houses and at the ends
    for (let e = -W2; e <= W2 + 1e-6; e += 7) box(C, e - 0.16, e + 0.16, NF - 0.32, NF + 0.1, 0, zE + 0.05, 'mbTrimW', { tag: 'fin' });
    C.dims = { w: 28, d: 11.6, h: zE + rise + 0.08, floor: zP, front: NF, back: NB };
    C.blocks.push(rect(-W2, W2, NF, NB)); for (const d of doors) C.blocks.push(rect(d - 0.65, d + 0.65, NF - 0.3, NF));
  });

  // ===================================================================================================================================================
  // THE COMFORT STATION, REDRAWN (structure.nmc_camp_comfort). The set pieces kit's comfortStation (pinned; not edited): 8 x 6 m, walls 2.9 m,
  // a gable roof rising 1.7 m with a 0.4 m overhang, two doors on its show face. Its roof read as brick and its porch roof hid the door signs and
  // lamps from the camera. Same footprint and size here: a standing-seam metal roof (seams down the slope, no courses), board-and-batten walls,
  // small hoods over the doors instead of the deep porch, a lantern by each door, MEN and WOMEN on the doors, frosted high windows, the louvred
  // vents, the drinking fountain and the bin. The doors face south (the kit's local +Y, its show face).
  def('comfortStation', 'The comfort station', [-4, 4, -3, 3], function (C) {
    const X0 = -4, X1 = 4, Y0 = -3, Y1 = 3, ZW = 2.9, RISE = 1.7, OV = 0.26;
    box(C, X0 - 0.05, X1 + 0.05, Y0 - 0.05, Y1 + 0.05, 0, 0.15, 'mbConc', { tag: 'slab' });
    box(C, X0, X1, Y0 + 0.2, Y1, 0.15, ZW, 'mbBoard', { tag: 'wall.board', noS: true, noTop: true });
    const holes = [{ u0: 2.0 - 0.45, u1: 2.0 + 0.45, z0: 0.17, z1: 2.2 }, { u0: 6.0 - 0.45, u1: 6.0 + 0.45, z0: 0.17, z1: 2.2 }, { u0: 0.35, u1: 1.15, z0: 1.75, z1: 2.3 }, { u0: 3.25, u1: 4.75, z0: 1.75, z1: 2.3 }, { u0: 6.85, u1: 7.65, z0: 1.75, z1: 2.3 }];
    wall(C, { a: [X0, Y0], b: [X1, Y0], out: [0, -1], z0: 0.15, top: ZW, eave: ZW, holes, mat: 'mbBoard', revMat: 'mbTrimW', tag: 'wall.board', t: 0.2 });
    for (const e of [X0, X1]) box(C, e - 0.08, e + 0.08, Y0 - 0.05, Y0 + 0.05, 0.15, ZW - 0.14, 'mbTrimW', { tag: 'trim.corner' });
    // the gable: the east and west walls run up to the ridge; the roof: two standing-seam slopes, the ridge east-west, fascia boards
    for (const e of [X0, X1]) Q(C, [[e, Y0 + 0.08, ZW], [e, Y1 - 0.08, ZW], [e, 0, ZW + RISE - 0.08]], 'mbBoard', { tag: 'wall.gable' });
    Q(C, [[X0 - OV, Y0 - OV, ZW - OV * RISE / 3], [X1 + OV, Y0 - OV, ZW - OV * RISE / 3], [X1 + OV, 0, ZW + RISE], [X0 - OV, 0, ZW + RISE]], 'mbSeamG', { tag: 'roof.seam.S' });
    Q(C, [[X0 - OV, Y1 + OV, ZW - OV * RISE / 3], [X1 + OV, Y1 + OV, ZW - OV * RISE / 3], [X1 + OV, 0, ZW + RISE], [X0 - OV, 0, ZW + RISE]], 'mbSeamG', { tag: 'roof.seam.N' });
    box(C, X0 - OV, X1 + OV, Y0 - OV - 0.03, Y0 - OV + 0.03, ZW - OV * RISE / 3 - 0.16, ZW - OV * RISE / 3, 'mbTrimW', { tag: 'roof.fascia' });
    box(C, X0 - OV, X1 + OV, -0.05, 0.05, ZW + RISE, ZW + RISE + 0.07, 'mbSeamG', { tag: 'roof.ridge', b: 1 });
    // the doors, their hoods, their words and their lanterns
    for (const [x, word] of [[-2.0, 'MEN'], [2.0, 'WOMEN']]) { door(C, x - 0.45, x + 0.45, Y0, 0.17, 2.2, 'mbShutter', { frame: 'mbTrimW', id: 'door.' + word.toLowerCase() });
      const s = sign(C, word, x, Y0 - 0.02, 1.4, 1.74, 0.96, { mat: 'mbTrimW', edge: false, face: 'small', ink: '#2b4637', inkLit: '#3a2a12' }); C.signs[s].onDoor = true;
      lantern(C, x, Y0, 2.44, 'mbIron', 'fluorescent'); }
    for (const [u0, u1] of [[0.35, 1.15], [3.25, 4.75], [6.85, 7.65]]) windowIn(C, X0 + u0, X0 + u1, Y0, 1.75, 2.3, { cols: u1 - u0 > 1 ? 2 : 1, frame: 'mbTrimW', lit: true, blindZ: 2.15, sill: false, set: 0.1 });
    for (const x of [-3.3, 3.3]) { box(C, x - 0.35, x + 0.35, Y0 - 0.04, Y0, 1.05, 1.35, 'mbAlu', { tag: 'vent' }); for (let z = 1.1; z < 1.33; z += 0.08) box(C, x - 0.32, x + 0.32, Y0 - 0.05, Y0 - 0.04, z, z + 0.03, 'mbSteel', { tag: 'vent.louvre', b: 1 }); }
    box(C, -0.15, 0.2, Y0 - 0.62, Y0 - 0.3, 0, 0.9, 'mbGalv', { tag: 'fountain' }); box(C, -0.2, 0.25, Y0 - 0.66, Y0 - 0.26, 0.9, 0.98, 'mbGalv', { tag: 'fountain.bowl', b: 1 });
    box(C, 0.65, 1.3, Y0 - 0.6, Y0 - 0.25, 0, 1.0, 'mbShutter', { tag: 'bin' }); box(C, 0.62, 1.33, Y0 - 0.63, Y0 - 0.22, 1.0, 1.06, 'mbShutter', { tag: 'bin.lid', b: 1 });
    C.dims = { w: 8, d: 6, h: ZW + RISE + 0.07, floor: 0.15, front: Y0, back: Y1 };
    C.blocks.push(rect(X0, X1, Y0, Y1));
  });

  // ===================================================================================================================================================
  // THE TENNIS COURT, ITS FENCE REDRAWN BY TONE (structure.nmc_camp_tennis). The court is the campground kit's (open PR #1673,
  // campground/nmcCampKit.js tennisCourt): 16.5 x 32 m, the court blue in a green surround, its lines, its net, a 3 m fence with posts every
  // 3 m and the gate open in the east side, four lights. Copied here so this folder stands on main, with one change: the fence is light
  // galvanised posts and rails, and its mesh is a pale flat tint over the court (look.cjs lays it from the fence.mesh faces), no dark rail.
  // o.mesh false leaves the mesh out (the bake renders the court under it from that).
  def('tennisCourt', 'The tennis court', [-8.25, 9.45, -16, 16], function (C) {
    const hw = 8.25, hd = 16, cw = 5.485, cl = 11.885, sw = 4.115, sl = 6.4, fence = 3, gate = { n0: -0.6, n1: 0.6 }, zLight = 6.6, ln = 0.06, zl = 0.035, mesh = C.s.o.mesh !== false;
    const poles = [[-1, -1], [1, -1], [-1, 1], [1, 1]].map(s => ({ e: s[0] * 8.0, n: s[1] * 7.5, head: s[0] * 6.9, pool: s[0] * 4.95 }));
    box(C, -hw, hw, -hd, hd, -0.1, 0, 'mbCourtG', { tag: 'court.surround' }); flat(C, -cw, cw, -cl, cl, 0.018, 'mbCourtB', { tag: 'court.court' });
    const line = (a, b, c, d) => flat(C, a, b, c, d, zl, 'mbLine', { tag: 'court.line' });
    for (const n of [-cl, cl - ln]) line(-cw, cw, n, n + ln); for (const e of [-cw, cw - ln, -sw, sw - ln]) line(e, e + ln, -cl, cl); for (const n of [-sl, sl - ln]) line(-sw, sw, n, n + ln); line(-ln / 2, ln / 2, -sl, sl); for (const n of [-cl, cl - 0.2]) line(-ln / 2, ln / 2, n, n + 0.2);
    // the net: two posts, the white band, the net itself a flat dark-green panel
    const ne = cw + 0.914; for (const e of [-ne, ne]) cyl(C, e, 0, 0.05, 0, 1.1, 6, 'mbPole', { tag: 'net.post' }); plate(C, -ne, ne, 0, 0.08, 0.98, 'mbNet', { tag: 'net.mesh' });
    box(C, -ne, ne, -0.035, 0.035, 0.98, 1.06, 'mbLine', { tag: 'net.band' }); box(C, -0.025, 0.025, -0.04, -0.035, 0.08, 0.98, 'mbLine', { tag: 'net.strap' });
    // the fence: galvanised posts every three metres, a top and a bottom rail, and the mesh panels between them
    const run = (a, b) => { const L = Math.hypot(b[0] - a[0], b[1] - a[1]), n = Math.max(1, Math.round(L / 3));
      for (let k = 0; k <= n; k++) { const e = a[0] + (b[0] - a[0]) * k / n, nn = a[1] + (b[1] - a[1]) * k / n; cyl(C, e, nn, 0.045, 0, fence + 0.05, 6, 'mbGalv', { tag: 'fence.post' }); }
      for (const z of [0.06, fence]) stick(C, [a[0], a[1], z], [b[0], b[1], z], 0.05, 'mbGalv', { tag: 'fence.rail' });
      if (mesh) Q(C, [[a[0], a[1], 0.03], [b[0], b[1], 0.03], [b[0], b[1], fence], [a[0], a[1], fence]], 'mbGalv', { tag: 'fence.mesh' }); };
    run([-hw, -hd], [hw, -hd]); run([hw, hd], [-hw, hd]); run([-hw, hd], [-hw, -hd]); run([hw, -hd], [hw, gate.n0]); run([hw, gate.n1], [hw, hd]);
    for (const z of [0.06, 2.0]) stick(C, [hw, gate.n1, z], [hw + 1.15, gate.n1 + 0.3, z], 0.05, 'mbGalv', { tag: 'fence.gate' }); cyl(C, hw + 1.15, gate.n1 + 0.3, 0.045, 0, 2.05, 6, 'mbGalv', { tag: 'fence.gate' });
    if (mesh) Q(C, [[hw, gate.n1, 0.06], [hw + 1.15, gate.n1 + 0.3, 0.06], [hw + 1.15, gate.n1 + 0.3, 2.0], [hw, gate.n1, 2.0]], 'mbGalv', { tag: 'fence.mesh' });
    stick(C, [hw, gate.n0, 2.0], [hw, gate.n1, 2.0], 0.05, 'mbGalv', { tag: 'fence.gate' });
    // the lights: a pole inside the fence, an arm over the court, a head turned down, its lens lit at night
    for (const p of poles) { const s = Math.sign(p.e), z = zLight; cyl(C, p.e, p.n, 0.07, 0, z + 0.3, 8, 'mbPole', { tag: 'light.pole' }); stick(C, [p.e, p.n, z + 0.25], [p.head, p.n, z + 0.25], 0.06, 'mbPole', { tag: 'light.arm' });
      box(C, Math.min(p.head, p.head - s * 0.5), Math.max(p.head, p.head - s * 0.5), p.n - 0.3, p.n + 0.3, z + 0.06, z + 0.22, 'mbHead', { tag: 'light.head', bot: true });
      box(C, p.head - s * 0.25 - 0.2, p.head - s * 0.25 + 0.2, p.n - 0.32, p.n - 0.3, z + 0.08, z + 0.2, 'mbLensW', { tag: 'lamp.lens', em: 'glow:amber' }); lamp(C, p.pool, p.n, z, LIGHT['metal halide'], 0.7, 9); C.goose.push({ fixture: 'floodlight', kind: 'metal halide', sign: null, at: [p.head - s * 0.25, p.n - 0.31, z + 0.14], aim: [p.pool, p.n, 0], col: LIGHT['metal halide'], I: 0.7, r: 9 }); }
    C.dims = { w: 16.5, d: 32, h: zLight + 0.3, floor: 0, front: -hd, back: hd };
    C.blocks.push(rect(-hw, hw, -hd - 0.05, -hd + 0.05), rect(-hw, hw, hd - 0.05, hd + 0.05), rect(-hw - 0.05, -hw + 0.05, -hd, hd), rect(hw - 0.05, hw + 0.05, -hd, gate.n0), rect(hw - 0.05, hw + 0.05, gate.n1, hd), rect(-ne, ne, -0.05, 0.05));
  });

  // ===================================================================================================================================================
  // THE ALUMINIUM TRAILERS, REDRAWN IN FLAT STEPPED TONES (camper.nmc_camp_a6, a10, a24). The rows: CamperIso (camper-iso-kit/camperIsoRig.js,
  // pinned; it shades with an ordered dither). Its two variants by its own numbers (bantam 4.34 m body, clipper 7.16 m; half-widths, belt,
  // crown, belly, nose and tail runs, tongue, door and windows), here as a lofted body of flat facets: the light pass bands each facet, so the
  // skin steps in flat tones and no pixel is dithered. The hitch east, the door, its lamp and the awning south (the rows' dir 6); the record's
  // dir 2 is this model turned round (render dir 0). Origin: the ground centre of the body, as CamperIso's.
  const CV = {
    bantam: { L: 4.34, hw: 0.99, belt: 1.30, top: 2.58, bot: 0.455, noseRun: 0.92, tailRun: 0.78, noseDrop: 0.26, tailDrop: 0.20, floor: 0.68, axle: -0.34, tongue: 1.18, awnOut: 1.12,
      door: [-0.16, 0.52, 2.38], win: [['S', -1.62, -0.44, 1.52, 2.14], ['N', -1.10, 0.46, 1.52, 2.14]], vents: 2, ac: false },
    clipper: { L: 7.16, hw: 1.10, belt: 1.36, top: 2.80, bot: 0.47, noseRun: 1.10, tailRun: 0.88, noseDrop: 0.28, tailDrop: 0.21, floor: 0.70, axle: -0.62, tongue: 1.36, awnOut: 1.5,
      door: [-0.28, 0.44, 2.42], win: [['S', -2.86, -1.62, 1.62, 2.26], ['S', 1.06, 2.42, 1.62, 2.26], ['N', -0.52, 1.62, 1.62, 2.26], ['N', -2.86, -1.74, 1.62, 2.26]], vents: 3, ac: true },
  };
  /* the chassis both variants share (round 8 of 12-05: the trailers may become towable, so the hitch and wheels are data): one axle, wheels
     0.34 m in radius, the coupler 0.36 to 0.48 m above the ground with the tongue's tip at its middle (the hitch height, 0.42 m) */
  const CHASSIS = { axles: 1, wheelR: 0.34, hitchZ: 0.42, coupler: [0.36, 0.48] };
  /* the paint each trailer's skin takes (o.paint: teal, cream, or null for bare polished aluminium); the belt is bright aluminium */
  const camperSkin = (o) => o.paint === 'teal' ? 'mbTeal' : o.paint === 'cream' ? 'mbCreamT' : 'mbSkin';
  function camperDims(o) { const V = CV[o.variant] || CV.clipper; return V; }
  def('camper', 'An aluminium trailer', [-3.6, 5.0, -2.8, 1.2], function (C) {
    const o = C.s.o, V = camperDims(o), skin = camperSkin(o), L2 = V.L / 2;
    // the loft: stations along e, each a super-ellipse ring; the ends roll off in plan and drop at the crown, then close in a dome
    const NR = 22, xs = []; const NS0 = Math.max(18, Math.round(V.L / 0.24)); for (let i = 0; i <= NS0; i++) xs.push(-L2 + V.L * (0.5 - 0.5 * Math.cos(Math.PI * i / NS0)));
    const prof = (x) => { let t = 0, drop = 0; if (x > L2 - V.noseRun) { t = (x - (L2 - V.noseRun)) / V.noseRun; drop = V.noseDrop; } else if (x < -L2 + V.tailRun) { t = (-L2 + V.tailRun - x) / V.tailRun; drop = V.tailDrop; }
      return { w: V.hw * Math.sqrt(1 - Math.pow(t * 0.8, 2)), top: V.top - drop * t * t, bot: V.bot + 0.12 * t * t }; };
    const ring = (x, sc) => { const p = prof(x), zc = p.bot + (p.top - p.bot) * 0.42, ht = (p.top - zc) * sc, hb = (zc - p.bot) * sc, w = p.w * sc, R = [];
      for (let j = 0; j < NR; j++) { const a = (j + 0.5) / NR * 2 * Math.PI, ca = Math.cos(a), sa = Math.sin(a), ex = sa > 0 ? 2 / 2.6 : 2 / 4;
        R.push([x, -w * Math.sign(ca) * Math.pow(Math.abs(ca), ex), zc + (sa > 0 ? ht : hb) * Math.sign(sa) * Math.pow(Math.abs(sa), ex)]); } return R; };
    const rings = xs.map(x => ring(x, 1));
    const capT = [ring(-L2, 0.78).map(p => [p[0] - 0.1, p[1], p[2]]), ring(-L2, 0.42).map(p => [p[0] - 0.17, p[1], p[2]])], capN = [ring(L2, 0.78).map(p => [p[0] + 0.1, p[1], p[2]]), ring(L2, 0.42).map(p => [p[0] + 0.17, p[1], p[2]])];
    const all = [capT[1], capT[0], ...rings, capN[0], capN[1]];
    const inWin = (c) => { for (const [side, a, b, z0, z1] of V.win) { if (c[2] < z0 || c[2] > z1) continue;
        const wy = prof(c[0]).w * 0.8; if (side === 'S' && c[1] < -wy && c[0] >= a && c[0] <= b) return side + a; if (side === 'N' && c[1] > wy && c[0] >= a && c[0] <= b) return side + a; } return null; };
    const winEm = {}; const emFor = (key) => { if (winEm[key]) return winEm[key]; const w = V.win.find(q => q[0] + q[1] === key), cut = w[1] + (w[2] - w[1]) * 0.28;
      return (winEm[key] = pane(C, { lit: hsh(key.length, key.charCodeAt(0), o.variant === 'bantam' ? 3 : 5) < 0.75, drape: w[0] === 'S' ? [w[1], cut] : [w[2] - (cut - w[1]), w[2]] })); };
    for (let i = 0; i + 1 < all.length; i++) for (let j = 0; j < NR; j++) { const a = all[i][j], b = all[i][(j + 1) % NR], c = all[i + 1][(j + 1) % NR], d = all[i + 1][j];
      const m = [(a[0] + c[0]) / 2, (a[1] + b[1] + c[1] + d[1]) / 4, (a[2] + b[2] + c[2] + d[2]) / 4];
      const wk = inWin(m), isDoor = m[1] < -0.3 && m[0] >= V.door[0] && m[0] <= V.door[1] && m[2] >= V.floor && m[2] <= V.door[2];
      const belt = Math.abs(m[2] - V.belt) < 0.06 && !wk && !isDoor;
      const tT = (-L2 + V.tailRun - m[0]) / V.tailRun, tN = (m[0] - (L2 - V.noseRun)) / V.noseRun, band = tT > 0 ? 't' + (m[0] < -L2 ? 3 : Math.min(2, Math.floor(tT * 3))) : tN > 0 ? 'n' + (m[0] > L2 ? 3 : Math.min(2, Math.floor(tN * 3))) : 'm';
      if (wk) Q(C, [a, b, c, d], 'glass', { tag: 'win.pane', em: emFor(wk) }); else Q(C, [a, b, c, d], belt ? 'mbAlu' : skin, { tag: isDoor ? 'camper.door' : belt ? 'camper.belt' : 'camper.skin:' + band + ':' + j, b: isDoor ? -1 : 0 }); }
    for (const R of [capT[1], capN[1]]) Q(C, R, skin, { tag: 'camper.skin' });
    // the door's lamp and the door's handle, on the curb side
    { const e = V.door[1] + 0.18, n = -prof(e).w - 0.02; box(C, e - 0.06, e + 0.06, n - 0.08, n, 2.0, 2.14, 'mbLensW', { tag: 'lamp.lens', em: 'glow:amber' }); lamp(C, e, n - 0.3, 2.07, '#ffcf86', 0.28, 2.0); C.goose.push({ fixture: 'porch light', kind: 'incandescent', sign: null, at: [e, n - 0.04, 2.07], col: '#ffcf86', I: 0.28, r: 2.0 }); }
    // the chassis: frame rails, the A-frame tongue, the coupler, the jack, two propane bottles; the wheels; corner jacks; the tail lights
    for (const s of [-1, 1]) box(C, -L2 + 0.25, L2 - 0.15, s * (V.hw - 0.32) - 0.05, s * (V.hw - 0.32) + 0.05, V.bot - 0.14, V.bot - 0.02, 'mbChassis', { tag: 'chassis.rail' });
    const tip = L2 + V.tongue; for (const s of [-1, 1]) stick(C, [L2 - 0.3, s * (V.hw - 0.32), V.bot - 0.08], [tip - 0.2, 0, CHASSIS.hitchZ], 0.08, 'mbChassis', { tag: 'chassis.tongue' });
    box(C, tip - 0.3, tip - 0.02, -0.07, 0.07, CHASSIS.coupler[0], CHASSIS.coupler[1], 'mbChassis', { tag: 'chassis.coupler' }); box(C, tip - 0.55, tip - 0.47, -0.04, 0.04, 0.0, 0.62, 'mbGalv', { tag: 'chassis.jack' }); box(C, tip - 0.6, tip - 0.42, -0.09, 0.09, 0, 0.04, 'mbGalv', { tag: 'chassis.jack' });
    for (const s of [-1, 1]) cyl(C, L2 + 0.36, s * 0.17, 0.15, 0.45, 0.98, 10, 'mbBottle', { tag: 'chassis.bottle', top: 'mbBottle' });
    box(C, L2 + 0.62, L2 + 0.86, -0.18, 0.18, 0.45, 0.72, 'mbChassis', { tag: 'chassis.battery' });
    const wheel = (e, n0, n1) => { const k = 10, r = CHASSIS.wheelR, zc = CHASSIS.wheelR, P = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; P.push([e + Math.cos(a) * r, zc + Math.sin(a) * r]); }
      Q(C, P.map(p => [p[0], n0, p[1]]), 'mbTyre', { tag: 'wheel.tyre' }); Q(C, P.map(p => [e + (p[0] - e) * 0.55, n0 - 0.01, zc + (p[1] - zc) * 0.55]), 'mbAlu', { tag: 'wheel.hub' });
      for (let i = 0; i < k; i++) { const a = P[i], b = P[(i + 1) % k]; Q(C, [[a[0], n0, a[1]], [b[0], n0, b[1]], [b[0], n1, b[1]], [a[0], n1, a[1]]], 'mbTyre', { tag: 'wheel.tread' }); } };
    wheel(V.axle, -V.hw + 0.12, -V.hw + 0.34); wheel(V.axle, V.hw - 0.12, V.hw - 0.34);
    for (const [e, s] of [[-L2 + 0.35, -1], [-L2 + 0.35, 1], [L2 - 0.4, -1], [L2 - 0.4, 1]]) { box(C, e - 0.04, e + 0.04, s * (V.hw - 0.35) - 0.04, s * (V.hw - 0.35) + 0.04, 0.05, V.bot - 0.1, 'mbGalv', { tag: 'jack' }); box(C, e - 0.1, e + 0.1, s * (V.hw - 0.35) - 0.1, s * (V.hw - 0.35) + 0.1, 0, 0.05, 'mbGalv', { tag: 'jack.pad' }); }
    for (const s of [-1, 1]) box(C, -L2 - 0.12, -L2 - 0.06, s * 0.5 - 0.08, s * 0.5 + 0.08, V.belt - 0.5, V.belt - 0.36, 'mbRed', { tag: 'tail.light' });
    // the roof: vents, the clipper's air conditioner
    for (let i = 0; i < V.vents; i++) { const e = -L2 + V.L * (i + 1) / (V.vents + 1); box(C, e - 0.2, e + 0.2, -0.2, 0.2, V.top - 0.04, V.top + 0.1, 'mbAlu', { tag: 'roof.vent' }); }
    if (V.ac) box(C, -0.45, 0.45, -0.35, 0.35, V.top - 0.05, V.top + 0.2, 'mbTrimW', { tag: 'roof.ac' });
    // the awning on the curb side (south): a rail, the canvas in stripes, a valance, two poles; window awnings over the curb-side windows
    if (o.awning) { const zr = V.top - 0.62, nr = -V.hw - 0.04, out = V.awnOut, zo = zr - 0.32, a0 = V.door[0] - 1.6, a1 = Math.min(L2 - V.noseRun * 0.5, a0 + (V.L > 5 ? 4.2 : 2.6)), sw = 0.4;
      for (let e = a0, s = 0; e < a1 - 1e-6; e += sw, s++) { const e1 = Math.min(a1, e + sw); Q(C, [[e, nr, zr], [e1, nr, zr], [e1, nr - out, zo], [e, nr - out, zo]], s % 2 ? 'mbCanvasS' : 'mbCanvas', { tag: 'awning.canvas' });
        plate(C, e, e1, nr - out, zo - 0.2, zo, s % 2 ? 'mbCanvasS' : 'mbCanvas', { tag: 'awning.valance' }); }
      stick(C, [a0, nr, zr], [a1, nr, zr], 0.06, 'mbAlu', { tag: 'awning.rail' });
      for (const e of [a0 + 0.05, a1 - 0.05]) { stick(C, [e, nr - out, zo], [e, nr - out, 0.02], 0.045, 'mbAlu', { tag: 'awning.pole' }); stick(C, [e, nr - out, zo], [e, nr - 0.05, V.belt - 0.2], 0.035, 'mbAlu', { tag: 'awning.arm' }); } }
    if (o.winAwn) for (const [side, a, b, z0, z1] of V.win) { if (side !== 'S') continue; const n = -prof((a + b) / 2).w + 0.06;
      Q(C, [[a - 0.08, n, z1 + 0.1], [b + 0.08, n, z1 + 0.1], [b + 0.08, n - 0.36, z1 - 0.08], [a - 0.08, n - 0.36, z1 - 0.08]], 'mbCanvasS', { tag: 'winAwn.canvas' }); }
    C.dims = { w: V.L, d: V.hw * 2, h: V.top + (V.ac ? 0.2 : 0.1), floor: V.floor, loa: V.L + V.tongue, front: -V.hw, back: V.hw };
    C.blocks.push(rect(-L2, L2, -V.hw, V.hw));
    C.st.push({ id: 'door.camper', verb: 'enter', at: [(V.door[0] + V.door[1]) / 2, -V.hw, V.floor], stand: [(V.door[0] + V.door[1]) / 2, -V.hw - 0.7] });
  });

  root.NmcMissingBuildings = { revision: '1.4 (12-05: the trailers as towable data)', LIGHT, LIGHT_KINDS, CHASSIS, camperSkin, PRE, KINDS: Object.keys(K).filter(k => k.startsWith(PRE)), camperDims, RAMPS };
})(typeof globalThis !== 'undefined' ? globalThis : this);
