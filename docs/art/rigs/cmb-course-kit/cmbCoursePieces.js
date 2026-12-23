/* cmbCoursePieces.js: the golf course's pieces at Cumberland (Group C), built for NmcStores' rasteriser (plaza-stores/nmcStores.js) the
   way the resort's are (cmb-resort-kit/cmbResortPieces.js): each a builder B.<kind>(C) that lays faces in the piece's own frame (+e east,
   +n north, +z up from its ground point, the show face south), drawn at a row's facing by the same pass and the same fixed three-quarter
   camera (orthographic, 40 degrees, looking north, 32 px = 1 m). No dither, no keyline. A tidy club on the same North Atlantic coast: white
   clapboard, dark green trim and furniture, dark roofs. Nobody plays golf in this game: the course is a place to walk through.

   Load after nmcStores.js, shoreLaneLib.js, cmbMarinaPieces.js and cmbResortPieces.js (their walls, sashes, boards, gables and roofs in
   courses are used, not copied). Kinds:
     cmbClubhouse      the clubhouse, 34 x 18 m: one storey of white clapboard under a hip roof; the pro shop at the west end with its
                       PRO SHOP board, the locker rooms, the club room at the east end; the front door under a gabled porch with the club's
                       name board (CUMBERLAND LINKS, the name the owner gave on 2026-12-05); a raised deck to the east, over the 18th green
     cmbCartShed       the cart shed, 12 x 6 m: open along its south side for eight carts in four bays, clapboard back and ends, a metal roof
     cmbGolfCart       a parked golf cart, 1.2 x 2.4 x 1.8 m: a cream body, a bench seat, a white canopy on four posts, a bag at the back
     cmbBagRack        the bag rack by the clubhouse door, 2.4 x 0.6 x 1 m, three bags in it
     cmbTeeMarkers     a tee's pair of markers, 3 m apart across the hole
     cmbBallWasher     a ball washer on its post with its towel, and a bin, 0.6 x 0.4 x 1.1 m
     cmbBench          a slatted bench on two cast ends, 1.6 x 0.6 x 0.8 m
     cmbHoleSign       a hole's board on two posts { n, par }: HOLE n over PAR p, one art pixel a font pixel, the face to the camera
     cmbGreenFlag      a hole's flag in its cup { n }: a white stick, a yellow cloth with the hole's number
     cmbDriveLamp      a lamp on the club's drive, 3.2 m: a dark green post and a lantern
     cmbFootbridge     a timber bridge over the brook { w, L, cart }: the deck along the way it carries, its ends square to it, posts and
                       rails each side (a wheel curb on the cart path's), on two bents and two sills
     cmbBunkerLip      a bunker's turf lip { r, oct }: the lip rises 0.3 m round the painted sand of radius r, its sand face inside, its
                       turf falling away outside; with oct, only the piece spanning 45 degrees from oct x 45 (east, counter-clockwise)
                       (the bake draws the whole ring and cuts its eight pieces from the one picture, so they meet without a seam)   */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = root.NmcShoreLane, MP = root.CmbMarinaPieces, RP = root.CmbResortPieces;
  if (!NS || !SL || !MP || !RP) throw new Error('cmbCoursePieces.js: load nmcStores.js, shoreLaneLib.js, cmbMarinaPieces.js and cmbResortPieces.js first');
  const { TEX, F, P, box, flat, stick, cyl, fbox, lamp, letters, textW, S, CE40 } = NS.lib, { roofQ, rail } = SL.lib, { marineWin, board, glassDoor, kindLast } = MP.lib;
  const { HEAD, southWall, sideWall, northWall, gableOutline, roofC, gableEC, gableNC, lantern, chimney, ventStack, hoodVent, shrub } = RP.lib;
  const B = NS.B, K = NS.KINDS, SE = Math.sin(40 * Math.PI / 180), CE = CE40;
  /* the course's own tones: mown turf and bunker sand. The turf is the ground paint's lawn (Art/Terrain/Lawn, 65 84 48 on average) as
     it comes out of the bake's light and sky: a lip's crown lands on 64 84 48, so the lip falls into the painted lawn without a band */
  Object.assign(NS.RAMP, {
    turf: ['#0f1d07', '#122409', '#15290b', '#19300d', '#1d370f', '#223f12'],
    sand: ['#7f6c50', '#9a8462', '#b29872', '#c9ab80', '#d6bb93', '#e2cba8'],
  });

  /* ---- shared parts --------------------------------------------------------------------------------------------------------------- */
  /* lay what a builder draws at its origin, moved to (e, n, z): another kind's furniture on this piece's deck */
  /* (faces and lamps hold the rasteriser's model frame, P(e, n, z); stations hold the piece's own) */
  function placed(C, kind, e, n, z) { const n0 = C.out.length, l0 = C.lamps.length, t0 = C.st.length, dims = C.dims, a = P(0, 0, 0), b = P(e, n, z), d = [b[0] - a[0], b[1] - a[1], b[2] - a[2]];
    B[kind](C); C.dims = dims;
    for (let i = n0; i < C.out.length; i++) C.out[i].v = C.out[i].v.map(p => [p[0] + d[0], p[1] + d[1], p[2] + d[2]]);
    for (let i = l0; i < C.lamps.length; i++) { const p = C.lamps[i].p; C.lamps[i].p = [p[0] + d[0], p[1] + d[1], p[2] + d[2]]; }
    for (let i = t0; i < C.st.length; i++) { const s = C.st[i]; if (s.at) s.at = [s.at[0] + e, s.at[1] + n, s.at[2] + z]; if (s.stand) s.stand = [s.stand[0] + e, s.stand[1] + n]; } }
  /* a hip roof over a box e0..e1, n0..n1 from height z, pitch p, overhang oh: the long slopes in courses, the hips plain (roofC) */
  function hipRoof(C, e0, e1, n0, n1, z, p, oh, mat) { const hd = (n1 - n0) / 2, nr = (n0 + n1) / 2, zr = z + hd * p, zo = z - oh * p;
    const SW = [e0 - oh, n0 - oh, zo], SE_ = [e1 + oh, n0 - oh, zo], NE = [e1 + oh, n1 + oh, zo], NW = [e0 - oh, n1 + oh, zo], rW = [e0 + hd, nr, zr], rE = [e1 - hd, nr, zr];
    roofC(C, SW, SE_, rE, rW, mat); roofC(C, NE, NW, rW, rE, mat); roofC(C, SE_, NE, rE, rE, mat); roofC(C, NW, SW, rW, rW, mat); return zr; }
  /* a wheel: an octagonal prism on an axle along e, centre (e, n, r), width w */
  function wheel(C, e, n, r, w, mat) { const P = []; for (let k = 0; k < 8; k++) { const a = (k + 0.5) * Math.PI / 4; P.push([n + r * Math.cos(a), r + r * Math.sin(a)]); }
    F(C, P.map(q => [e + w / 2, q[0], q[1]]), mat, { tag: 'cart.wheel' }); F(C, P.map(q => [e - w / 2, q[0], q[1]]).reverse(), mat, { tag: 'cart.wheel' });
    for (let k = 0; k < 8; k++) { const a = P[k], b = P[(k + 1) % 8]; F(C, [[e - w / 2, a[0], a[1]], [e - w / 2, b[0], b[1]], [e + w / 2, b[0], b[1]], [e + w / 2, a[0], a[1]]], mat, { tag: 'cart.tyre' }); } }
  /* letters on a south face at n, centred on e = eC from z0 up, snapped to the pixel at facing 4 (the marina kit's pxLetters rule) */
  function face4(C, str, eC, n, z0, mat, d) { if (C.dir === 4) { const tw = textW(str, 1); eC = Math.round((eC - tw / 2) * S) / S + tw / 2; const nf = n - d; z0 = (Math.round((nf * SE + z0 * CE) * S) / S - nf * SE) / CE; }
    letters(C, str, eC, n, z0, 1, mat, { d, tag: 'sign.letter' }); }
  const LH = 7 / (S * CE);                                                                      // a line of the 5 x 7 font, in metres up a south face

  /* ================================================================================================================================
     THE CLUBHOUSE ================================================================================================================== */
  /* the clubhouse: one storey of white clapboard on a concrete footing, 26 x 16 m under a hip roof (5/12) with a brick chimney for the club
     room's fire, the grill kitchen's hood and the locker rooms' soil stack through it. Along the front, west to east: the pro shop (its
     glass door under the PRO SHOP board, a shop window), the locker rooms (two high frosted lights), the front door (a pair of glass doors)
     under a gabled porch whose frieze carries the club's name board, the club room's two picture windows. The deck, 7 x 12 m, raised 0.9 m
     on a lattice skirt, runs east from the club room's glass doors over the 18th green, with a rail, steps down at its east end and two
     tables, level with the floor. Exterior only */
  B.cmbClubhouse = function (C) {
    const e0 = -17, e1 = 9, n0 = -9, n1 = 7, fz = 0.5, eave = fz + 3.3, p = 5 / 12, U = (e) => e - e0;
    box(C, e0 - 0.06, e1 + 0.06, n0 - 0.06, n1 + 0.06, 0, fz, 'conc', { tag: 'footing', noTop: true });
    // the front: the pro shop, the locker rooms, the front door, the club room
    const SHOP = { u0: U(-15.8), u1: U(-12.4), z0: fz + 0.55, z1: fz + 2.1 }, SDOOR = { u0: U(-10.6), u1: U(-9.4), z0: fz, z1: fz + 2.05 };
    const LOCK = [{ u0: U(-7.2), u1: U(-6.2), z0: fz + 1.75, z1: fz + 2.3 }, { u0: U(-5.2), u1: U(-4.2), z0: fz + 1.75, z1: fz + 2.3 }];
    const MAIN = { u0: U(-0.9), u1: U(0.9), z0: fz, z1: fz + 2.3 }, CLUB = [{ u0: U(2.8), u1: U(5.4), z0: fz + 0.5, z1: fz + 2.4 }, { u0: U(6.0), u1: U(8.4), z0: fz + 0.5, z1: fz + 2.4 }];
    const front = southWall(C, e0, e1, n0, eave, { z0: fz, holes: [SHOP, SDOOR, MAIN].concat(LOCK, CLUB) });
    marineWin(C, front, SHOP); for (const h of CLUB) marineWin(C, front, h); for (const h of LOCK) marineWin(C, front, h, { glass: 'frost' });
    glassDoor(C, front, SDOOR, { leaves: 1, mat: 'fence' }); glassDoor(C, front, MAIN, { leaves: 2, mat: 'fence' });
    box(C, -11.2, -8.8, n0 - 0.8, n0, 0, fz, 'conc', { tag: 'shop.landing' }); box(C, -10.6, -9.4, n0 - 1.1, n0 - 0.8, 0, fz * 0.5, 'conc', { tag: 'shop.step' });
    lantern(C, front.M, U(-11.05), fz + 1.6, 'LED'); lantern(C, front.M, U(-8.95), fz + 1.6, 'LED');
    board(C, 'proShop', -11.6, -8.4, n0, fz + 2.12, fz + 2.55, { words: 'PRO SHOP', mat: 'fence', ink: 'trimW' });
    // the ends and the back: the club room's glass doors onto the deck, a window each side; the pro shop's west window; the kitchen door
    const DECKDOOR = { u0: 8, u1: 10, z0: fz, z1: fz + 2.3 }, EW = [{ u0: 3, u1: 5, z0: fz + 0.5, z1: fz + 2.4 }, { u0: 13, u1: 15, z0: fz + 0.5, z1: fz + 2.4 }];
    const east = sideWall(C, n0, n1, e1, eave, 1, { z0: fz, holes: [DECKDOOR].concat(EW) });
    glassDoor(C, east, DECKDOOR, { leaves: 2, mat: 'fence' }); for (const h of EW) marineWin(C, east, h); lantern(C, east.M, 7.55, fz + 1.6, 'LED'); lantern(C, east.M, 10.45, fz + 1.6, 'LED');
    const WW = { u0: 10, u1: 12.4, z0: fz + 0.55, z1: fz + 2.1 }, west = sideWall(C, n0, n1, e0, eave, -1, { z0: fz, holes: [WW] }); marineWin(C, west, WW);
    northWall(C, e0, e1, n1, eave, { z0: fz });
    for (const e of [e0, e1]) for (const n of [n0, n1]) box(C, e - 0.1, e + 0.1, n - 0.1, n + 0.1, fz, eave - 0.1, 'trimW', { tag: 'trim.corner' });
    const zr = hipRoof(C, e0, e1, n0, n1, eave, p, 0.5, 'roofA'), onS = (n) => eave + (n - n0) * p, onN = (n) => eave + (n1 - n) * p;
    chimney(C, 4, 2, onN(2) - 0.8, zr + 0.9); hoodVent(C, -5, 4, onN(4) + 0.2); ventStack(C, -6, -3, onS(-3));
    // the front porch: a concrete landing, two posts, a frieze carrying the name board, the pediment, a gable roof run back into the main roof
    const pe = 3.1, pn = -10.4, fr0 = fz + 2.6, fr1 = fz + 3.15, pp = 0.6, pk = fr1 + pe * pp;   // shallow and high enough that the doors show under the frieze
    box(C, -pe - 0.1, pe + 0.1, pn - 0.3, n0, 0, fz, 'conc', { tag: 'porch.landing' }); box(C, -1.2, 1.2, pn - 0.65, pn - 0.3, 0, fz * 0.5, 'conc', { tag: 'porch.step' });
    for (const sg of [-1, 1]) box(C, sg * 2.75 - 0.11, sg * 2.75 + 0.11, pn - 0.11, pn + 0.11, fz, fr0, 'trimW', { tag: 'porch.post' });
    box(C, -pe, pe, pn - 0.12, pn + 0.12, fr0, fr1, 'trimW', { tag: 'porch.frieze' });
    southWall(C, -pe, pe, pn, pk, { mat: 'trimW', tex: TEX.clap, z0: fr1, outline: [[0, fr1], [2 * pe, fr1], [pe, pk - HEAD]] });
    gableNC(C, -pe, pe, pn, n0 + (pk - eave) / p + 0.4, fr1, pp, 0.2, 'roofA');
    board(C, 'name', -2.3, 2.3, pn - 0.12, fr0 + 0.07, fr1 - 0.07, { words: 'CUMBERLAND LINKS', mat: 'fence', d: 0.04 });
    lamp(C, 0, pn + 1.1, fr0 - 0.1, '#ffd9a0', 0.5, 4.5); kindLast(C, 'LED');   // the porch lamp: the clubhouse is contemporary, so LED (round 7)
    // the deck over the 18th green: boards on a lattice skirt, a rail open at the east steps, two tables
    const d0 = e1, d1 = 16, dn0 = -6, dn1 = 6, dz = fz;
    box(C, d0, d1, dn0, dn1, 0, dz, 'deck', { tag: 'deck', topTex: TEX.boardsE, s: { mat: 'trimW', tex: TEX.grille }, noW: true });
    rail(C, [d0, dn0 + 0.1], [d1 - 0.1, dn0 + 0.1], dz); rail(C, [d1 - 0.1, dn0 + 0.1], [d1 - 0.1, dn1 - 0.1], dz, { gaps: [[4.7, 7.1]] }); rail(C, [d0, dn1 - 0.1], [d1 - 0.1, dn1 - 0.1], dz);
    for (let k = 0; k < 3; k++) box(C, d1 + 0.35 * k, d1 + 0.35 * (k + 1), -1.2, 1.2, 0, dz * (3 - k) / 4, 'deck', { tag: 'deck.step', topTex: TEX.boardsN });
    placed(C, 'cmbTerraceTable', 12.6, -2.9, dz); placed(C, 'cmbTerraceTable', 12.6, 3.0, dz);
    for (const e of [-14.5, -6.8, 5.6]) shrub(C, e, n0 - 0.55, 0.38, 0.7);
    C.dims = { w: 34, d: 18, h: +(zr + 1.2).toFixed(2), floor: fz }; C.door = { e: 0, n: n0, z: fz, facing: 'S' };
    C.st.push({ id: 'clubDoor', verb: 'enter', at: [0, n0, fz], stand: [0, pn - 1.0] }, { id: 'proShopDoor', verb: 'enter', at: [-10, n0, fz], stand: [-10, n0 - 1.5] },
      { id: 'deckDoor', verb: 'enter', at: [e1, 0, fz], stand: [e1 + 1.2, 0] });
  };
  K.cmbClubhouse = { label: 'The clubhouse', foot: [-17, 17.1, -11.05, 7] };

  /* the cart shed: a concrete floor, a clapboard back and two gabled ends, open along its south side between five posts under a beam (four
     bays of two carts), a metal roof in courses */
  B.cmbCartShed = function (C) { const e0 = -6, e1 = 6, n0 = -3, n1 = 3, z0 = 0.1, eave = 2.6, p = 0.45;
    box(C, e0, e1, n0, n1, 0, z0, 'conc', { tag: 'shed.floor' });
    northWall(C, e0, e1, n1, eave, { z0 });
    for (const sg of [-1, 1]) sideWall(C, n0, n1, sg > 0 ? e1 : e0, eave, sg, { z0, outline: gableOutline(n1 - n0, z0, eave, (n1 - n0) / 2, eave + (n1 - n0) / 2 * p) });
    for (const e of [-6, -3, 0, 3, 6]) box(C, e - 0.08, e + 0.08, n0, n0 + 0.16, z0, eave - 0.3, 'trimW', { tag: 'shed.post' });
    box(C, e0, e1, n0 - 0.02, n0 + 0.18, eave - 0.3, eave - HEAD, 'trimW', { tag: 'shed.beam' });
    for (const e of [-4.5, -1.5, 1.5, 4.5]) box(C, e - 0.12, e + 0.12, n1 - 0.12, n1 - 0.02, 1.0, 1.3, 'galv', { tag: 'shed.charger' });
    const zr = gableEC(C, e0, e1, n0, n1, eave, p, 0.35, 'roofA');
    C.dims = { w: 12, d: 6, h: +zr.toFixed(2), floor: z0 }; };
  K.cmbCartShed = { label: 'The cart shed', foot: [-6.1, 6.1, -3.1, 3.1] };

  /* ================================================================================================================================
     THE COURSE'S FURNITURE ========================================================================================================= */
  /* a golf cart, its front to the south: four small wheels, a cream body with a sloped cowl and two lamps, a green bench seat and back, a
     white canopy on four posts over a tinted windscreen, a bag standing in the well behind the seat */
  B.cmbGolfCart = function (C) {
    for (const e of [-0.5, 0.5]) for (const n of [-0.78, 0.82]) wheel(C, e, n, 0.2, 0.16, 'rubber');
    box(C, -0.55, 0.55, -1.15, 1.15, 0.18, 0.42, 'cream', { tag: 'cart.body' });
    box(C, -0.55, 0.55, -1.2, -0.62, 0.42, 0.62, 'cream', { tag: 'cart.cowl' }); roofQ(C, [0.55, -1.2, 0.62], [-0.55, -1.2, 0.62], [-0.55, -0.62, 0.82], [0.55, -0.62, 0.82], 'cream', { tag: 'cart.cowl' });
    for (const sg of [-1, 1]) box(C, sg * 0.36 - 0.07, sg * 0.36 + 0.07, -1.23, -1.2, 0.47, 0.55, 'cream', { tag: 'cart.lamp', em: 'glow:cream' });
    flat(C, -0.5, 0.5, -0.62, -0.1, 0.43, 'conc', { tag: 'cart.floor' });
    box(C, -0.52, 0.52, -0.1, 0.42, 0.42, 0.66, 'fence', { tag: 'cart.seat' }); box(C, -0.52, 0.52, 0.32, 0.44, 0.66, 1.05, 'fence', { tag: 'cart.back' });
    stick(C, [0, -0.62, 0.8], [0, -0.42, 1.02], 0.04, 'iron', { tag: 'cart.column' }); box(C, -0.14, 0.14, -0.46, -0.36, 1.0, 1.04, 'iron', { tag: 'cart.wheelRim' });
    for (const sg of [-1, 1]) { box(C, sg * 0.52 - 0.025, sg * 0.52 + 0.025, -0.66, -0.61, 0.62, 1.74, 'trimW', { tag: 'cart.post' }); box(C, sg * 0.52 - 0.025, sg * 0.52 + 0.025, 0.86, 0.91, 0.42, 1.74, 'trimW', { tag: 'cart.post' }); }
    F(C, [[-0.5, -0.64, 0.84], [0.5, -0.64, 0.84], [0.5, -0.64, 1.62], [-0.5, -0.64, 1.62]], 'glass', { tag: 'cart.screen' });
    box(C, -0.6, 0.6, -0.78, 0.98, 1.74, 1.8, 'white', { tag: 'cart.canopy' });
    box(C, -0.55, 0.55, 0.44, 1.15, 0.42, 0.62, 'cream', { tag: 'cart.rear' }); flat(C, -0.45, 0.45, 0.5, 1.08, 0.625, 'conc', { tag: 'cart.well' });
    cyl(C, 0.1, 0.8, 0.13, 0.62, 1.3, 8, 'navy', { tag: 'cart.bag', top: 'cream' }); for (const [e, n] of [[0.05, 0.76], [0.15, 0.84], [0.08, 0.86]]) box(C, e - 0.03, e + 0.03, n - 0.03, n + 0.03, 1.3, 1.45, 'galv', { tag: 'cart.club' });
    C.dims = { w: 1.2, d: 2.4, h: 1.8, floor: 0 }; };
  K.cmbGolfCart = { label: 'A golf cart', foot: [-0.6, 0.6, -1.2, 1.2] };
  /* the bag rack: two green steel ends, a low rail and a high rail with dividers, three bags standing in it */
  B.cmbBagRack = function (C) { for (const sg of [-1, 1]) box(C, sg * 1.15 - 0.04, sg * 1.15 + 0.04, -0.25, 0.25, 0, 0.95, 'fence', { tag: 'rack.end' });
    box(C, -1.15, 1.15, 0.12, 0.2, 0.2, 0.26, 'fence', { tag: 'rack.rail' }); box(C, -1.15, 1.15, 0.12, 0.2, 0.86, 0.92, 'fence', { tag: 'rack.rail' }); box(C, -1.15, 1.15, -0.25, 0.25, 0, 0.04, 'fence', { tag: 'rack.foot' });
    for (const e of [-0.77, -0.38, 0, 0.38, 0.77]) box(C, e - 0.02, e + 0.02, 0.12, 0.2, 0.26, 0.86, 'fence', { tag: 'rack.divider' });
    [[-0.58, 'navy'], [-0.19, 'barn'], [0.58, 'cream']].forEach(([e, m]) => { cyl(C, e, 0.02, 0.13, 0.04, 0.95, 8, m, { tag: 'rack.bag', top: 'dark' });
      for (const [de, dn] of [[-0.04, -0.03], [0.05, 0], [-0.01, 0.05]]) box(C, e + de - 0.03, e + de + 0.03, dn - 0.03, dn + 0.03, 0.95, 1.1, 'galv', { tag: 'rack.club' }); });
    C.dims = { w: 2.4, d: 0.6, h: 1.1, floor: 0 }; };
  K.cmbBagRack = { label: 'The bag rack', foot: [-1.2, 1.2, -0.3, 0.3] };
  /* a tee's markers: two blue painted blocks, 3 m apart across the hole */
  B.cmbTeeMarkers = function (C) { for (const sg of [-1, 1]) { box(C, sg * 1.5 - 0.11, sg * 1.5 + 0.11, -0.08, 0.08, 0, 0.14, 'blue', { tag: 'tee.marker' }); box(C, sg * 1.5 - 0.08, sg * 1.5 + 0.08, -0.05, 0.05, 0.14, 0.19, 'blue', { tag: 'tee.marker' }); }
    C.dims = { w: 3.2, d: 0.2, h: 0.19, floor: 0 }; };
  K.cmbTeeMarkers = { label: 'A tee’s markers', foot: [-1.61, 1.61, -0.08, 0.08] };
  /* a ball washer: a green post, the washer's box with its crank on top, a white towel hung from the post's side; a green bin beside it */
  B.cmbBallWasher = function (C) { box(C, -0.14, -0.04, -0.05, 0.05, 0, 0.86, 'fence', { tag: 'washer.post' }); box(C, -0.25, 0.07, -0.09, 0.09, 0.82, 1.06, 'fence', { tag: 'washer.box' });
    box(C, -0.1, -0.08, -0.02, 0.02, 1.06, 1.16, 'galv', { tag: 'washer.crank' }); box(C, -0.14, 0.0, -0.02, 0.02, 1.14, 1.17, 'galv', { tag: 'washer.crank' });
    box(C, -0.15, -0.03, -0.075, -0.055, 0.5, 0.78, 'white', { tag: 'washer.towel' });
    cyl(C, 0.17, 0.02, 0.13, 0, 0.55, 8, 'fence', { tag: 'washer.bin', top: 'dark' });
    C.dims = { w: 0.6, d: 0.3, h: 1.17, floor: 0 }; C.st.push({ id: 'wash', verb: 'use', at: [-0.09, -0.09, 0.95], stand: [-0.09, -0.6] }); };
  K.cmbBallWasher = { label: 'A ball washer and bin', foot: [-0.25, 0.3, -0.11, 0.15] };
  /* a bench: oak slats on two dark green cast ends, the seat at 0.45 m, the back raked */
  B.cmbBench = function (C) { for (const sg of [-1, 1]) { const e = sg * 0.72; box(C, e - 0.04, e + 0.04, -0.24, -0.18, 0, 0.44, 'fence', { tag: 'bench.leg' }); box(C, e - 0.04, e + 0.04, 0.12, 0.18, 0, 0.44, 'fence', { tag: 'bench.leg' });
      box(C, e - 0.04, e + 0.04, -0.26, 0.2, 0.4, 0.44, 'fence', { tag: 'bench.arm' }); stick(C, [e, 0.16, 0.44], [e, 0.26, 0.82], 0.07, 'fence', { tag: 'bench.end' }); box(C, e - 0.04, e + 0.04, -0.26, -0.18, 0.44, 0.62, 'fence', { tag: 'bench.arm' }); box(C, e - 0.05, e + 0.05, -0.28, 0.14, 0.62, 0.66, 'fence', { tag: 'bench.arm' }); }
    for (const n of [-0.2, -0.08, 0.04]) box(C, -0.8, 0.8, n, n + 0.09, 0.44, 0.48, 'wood', { tag: 'bench.slat' });
    for (const [n, z] of [[0.18, 0.55], [0.21, 0.66], [0.24, 0.77]]) box(C, -0.8, 0.8, n, n + 0.04, z, z + 0.08, 'wood', { tag: 'bench.slat' });
    C.dims = { w: 1.6, d: 0.6, h: 0.85, floor: 0 }; C.st.push({ id: 'seat', verb: 'sit', at: [0, -0.06, 0.48], stand: [0, -0.7] }); };
  K.cmbBench = { label: 'A course bench', foot: [-0.8, 0.8, -0.28, 0.28] };
  /* a hole's board on two posts: HOLE n over PAR p in white on dark green, one art pixel a font pixel; 1.3 m wide to carry HOLE n at that
     size (the record's 0.8 m holds five letters) */
  B.cmbHoleSign = function (C) { const o = C.s.o, w = 0.65, z0 = 0.42, z1 = z0 + 2 * LH + 0.22, n = 0;
    for (const sg of [-1, 1]) box(C, sg * (w - 0.08) - 0.05, sg * (w - 0.08) + 0.05, 0.02, 0.12, 0, z1 + 0.06, 'wood', { tag: 'sign.post' });
    board(C, 'hole', -w, w, n, z0, z1, { mat: 'fence', d: 0.04, goose: false, words: null });
    const b = C.boards[C.boards.length - 1]; b.words = 'HOLE ' + o.n + ' PAR ' + o.par;
    face4(C, 'HOLE ' + o.n, 0, n - 0.04, z1 - 0.08 - LH, 'trimW', 0.012); face4(C, 'PAR ' + o.par, 0, n - 0.04, z0 + 0.08, 'trimW', 0.012);
    C.dims = { w: 2 * w, d: 0.16, h: +(z1 + 0.06).toFixed(2), floor: 0 }; };
  K.cmbHoleSign = { label: 'A hole’s board', foot: [-0.65, 0.65, -0.05, 0.12] };
  /* a hole's flag: a white stick in a white cup on the green, a yellow cloth with the hole's number in dark letters */
  B.cmbGreenFlag = function (C) { const o = C.s.o, zc = 1.86, h = LH + 0.13, w = 0.6;
    flat(C, -0.07, 0.07, -0.07, 0.07, 0.005, 'trimW', { tag: 'flag.cup' }); flat(C, -0.04, 0.04, -0.04, 0.04, 0.007, 'dark', { tag: 'flag.hole' });
    box(C, -0.016, 0.016, -0.016, 0.016, 0, zc + h + 0.04, 'trimW', { tag: 'flag.stick' });
    box(C, 0.016, 0.016 + w, -0.01, 0.01, zc, zc + h, 'yel', { tag: 'flag.cloth' });
    face4(C, String(o.n), 0.016 + w / 2, -0.01, zc + (h - LH) / 2, 'dark', 0.006);
    C.dims = { w, d: 0.1, h: +(zc + h + 0.04).toFixed(2), floor: 0 }; };
  K.cmbGreenFlag = { label: 'A hole’s flag', foot: [-0.07, 0.07, -0.07, 0.07] };
  /* a lamp on the club's drive: a dark green post on a stepped base, a four-paned lantern glowing after dark, its cap */
  B.cmbDriveLamp = function (C) { box(C, -0.13, 0.13, -0.13, 0.13, 0, 0.12, 'fence', { tag: 'lamp.base' }); box(C, -0.09, 0.09, -0.09, 0.09, 0.12, 0.5, 'fence', { tag: 'lamp.base' });
    box(C, -0.05, 0.05, -0.05, 0.05, 0.5, 2.72, 'fence', { tag: 'lamp.post' }); box(C, -0.12, 0.12, -0.12, 0.12, 2.72, 2.77, 'iron', { tag: 'lamp.seat' });
    box(C, -0.1, 0.1, -0.1, 0.1, 2.77, 3.03, 'cream', { tag: 'lamp.glass', em: 'glow:cream' });
    for (const sg of [-1, 1]) for (const sn of [-1, 1]) box(C, sg * 0.1 - 0.016, sg * 0.1 + 0.016, sn * 0.1 - 0.016, sn * 0.1 + 0.016, 2.77, 3.03, 'iron', { tag: 'lamp.frame' });
    box(C, -0.14, 0.14, -0.14, 0.14, 3.03, 3.08, 'iron', { tag: 'lamp.cap' });
    for (const [a, b] of [[[0.14, -0.14], [-0.14, -0.14]], [[-0.14, 0.14], [0.14, 0.14]], [[0.14, 0.14], [0.14, -0.14]], [[-0.14, -0.14], [-0.14, 0.14]]]) roofQ(C, [a[0], a[1], 3.08], [b[0], b[1], 3.08], [0, 0, 3.2], [0, 0, 3.2], 'iron', { tag: 'lamp.cap' });
    lamp(C, 0, 0, 2.9, '#ffd9a0', 0.65, 8); kindLast(C, 'LED'); C.dims = { w: 0.28, d: 0.28, h: 3.2, floor: 0 }; };
  K.cmbDriveLamp = { label: 'A drive lamp', foot: [-0.13, 0.13, -0.13, 0.13] };

  /* a timber bridge over the brook, its deck along n (the way it carries), its ends square to it: boards across on two stringers, a post at
     each end and the middle each side with a handrail and a mid rail (and a wheel curb on the cart path's bridge), on two bents of piles
     braced across, a sill at each bank. The deck stands 0.35 m above the banks and meets them in a short ramp of boards each end */
  B.cmbFootbridge = function (C) { const o = C.s.o, w = o.w || 1.6, L = o.L || 7, hw = w / 2, hl = L / 2, z = 0.35, ramp = 0.6;
    box(C, -hw, hw, -hl + ramp, hl - ramp, z - 0.06, z, 'deck', { tag: 'bridge.deck', topTex: TEX.boardsE });
    for (const sg of [-1, 1]) { const a = sg * hl, b = sg * (hl - ramp), Q = sg > 0 ? [[-hw, b, z], [hw, b, z], [hw, a, 0.04], [-hw, a, 0.04]] : [[-hw, a, 0.04], [hw, a, 0.04], [hw, b, z], [-hw, b, z]];
      F(C, Q, 'deck', { tag: 'bridge.ramp', tex: TEX.boardsE, uv: Q.map(q => [q[0], q[1]]) }); }
    for (const sg of [-1, 1]) box(C, sg * hw - 0.08, sg * hw + 0.02 * sg, -hl + 0.2, hl - 0.2, z - 0.3, z - 0.06, 'wood', { tag: 'bridge.stringer' });
    for (const n of [-1.3, 1.3]) { for (const sg of [-1, 1]) box(C, sg * (hw - 0.12) - 0.08, sg * (hw - 0.12) + 0.08, n - 0.08, n + 0.08, -0.35, z - 0.3, 'wood', { tag: 'bridge.pile' });
      box(C, -hw + 0.04, hw - 0.04, n - 0.06, n + 0.06, z - 0.42, z - 0.3, 'wood', { tag: 'bridge.cap' }); }
    for (const sg of [-1, 1]) box(C, -hw - 0.15, hw + 0.15, sg * (hl - 0.35) - 0.2, sg * (hl - 0.35) + 0.2, -0.1, 0.06, 'conc', { tag: 'bridge.sill' });
    const posts = [-(hl - ramp), 0, hl - ramp], top = z + 1.0;
    for (const sg of [-1, 1]) { const e = sg * (hw + 0.04);
      for (const n of posts) box(C, e - 0.06, e + 0.06, n - 0.06, n + 0.06, z - 0.3, top + 0.04, 'deck', { tag: 'bridge.post' });
      box(C, e - 0.05, e + 0.05, posts[0], posts[2], top - 0.06, top, 'deck', { tag: 'bridge.rail' }); box(C, e - 0.03, e + 0.03, posts[0], posts[2], z + 0.45, z + 0.5, 'deck', { tag: 'bridge.rail' });
      if (o.cart) box(C, sg * (hw - 0.1) - 0.06, sg * (hw - 0.1) + 0.06, posts[0], posts[2], z, z + 0.12, 'wood', { tag: 'bridge.curb' }); }
    C.dims = { w: +(w + 0.3).toFixed(2), d: L, h: +(top + 0.04).toFixed(2), floor: z }; };
  K.cmbFootbridge = { label: 'A footbridge', foot: [-0.95, 0.95, -3.5, 3.5] };

  /* a bunker's lip round the painted sand, its pivot the bowl's centre. The lip stands 0.3 m over the sand's edge at radius r: its sand
     face drops inside, its turf crown runs 0.2 m out, then falls to the ground 0.9 m further out. With oct, only the eighth of the ring
     from angle oct x 45 degrees (east, counter-clockwise) */
  B.cmbBunkerLip = function (C) { const o = C.s.o, r = o.r || 6, h = 0.3, crown = 0.2, fall = 0.9, N = Math.max(6, Math.round(r * 1.6)), ks = o.oct == null ? [0, 1, 2, 3, 4, 5, 6, 7] : [o.oct];
    const P = (a, rr, zz) => [rr * Math.cos(a), rr * Math.sin(a), zz];
    for (const k of ks) for (let i = 0; i < N; i++) { const a = (k + i / N) * Math.PI / 4, b = (k + (i + 1) / N) * Math.PI / 4;
      F(C, [P(b, r, 0), P(a, r, 0), P(a, r, h), P(b, r, h)], 'sand', { tag: 'bunker.face' });
      F(C, [P(a, r, h), P(a, r + crown, h), P(b, r + crown, h), P(b, r, h)], 'turf', { tag: 'bunker.crown' });
      F(C, [P(a, r + crown, h), P(a, r + crown + fall, 0), P(b, r + crown + fall, 0), P(b, r + crown, h)], 'turf', { tag: 'bunker.turf' }); }
    const R = r + crown + fall; C.dims = { w: +(2 * R).toFixed(2), d: +(2 * R).toFixed(2), h, floor: 0 }; };
  K.cmbBunkerLip = { label: 'A bunker’s lip, a piece', foot: [-7, 7, -7, 7] };

  /* ================================================================================================================================
     THE SECOND PASS (cmb-finish/): the club is newer and kept: cream and green under slate, a veranda over its deck looking at the last green. =========== */
  const FN = root.CmbFinish, D = root.CmbDetails;
  FN.dress('cmbClubhouse', () => { const e0 = -17, e1 = 9, n0 = -9, n1 = 7, eave = 3.8, p = 5 / 12, zS = (n) => eave + (n - n0) * p, P = { e0, e1, n0, n1, H: eave, roof: { t: 'hip', p, fascia: 'trimW' }, side: { mat: 'wCream', tex: 'clap' } };
    return { before: (C, from) => { for (let i = from; i < C.out.length; i++) { const f = C.out[i]; if (f.tag === 'wall' && f.mat === 'clapW') f.mat = 'wCream'; if (f.tag === 'chimney') f.tex = TEX.cmbBrick; if (f.tag === 'footing') { f.mat = 'stoneW'; f.tex = null; } }
        for (const x of [-6.8, 9.8]) D.dormer(C, P, { side: 'S', x, in: 1.6, w: 2.6, h: 1.1, p: 0.8, win: 2, lites: [1, 2] }); D.dormer(C, P, { side: 'S', x: 1.6, in: 3.6, w: 1.2, h: 0.9, p: 0.9, lites: [1, 1] });
        F(C, [[13.6, -6.35, 2.95], [13.6, 6.35, 2.95], [9.0, 6.35, 3.62], [9.0, -6.35, 3.62]], 'roofA', { tag: 'roof' }); },
      finish: { seed: 501, age: 'kept', wear: 0.08, roof: 'slate', patch: 2, mendAt: [[11.3, 0], [-1.5, -8], [1.5, -8]], moss: 0.1, sash: 'trimW', win: { cur: ['cuG', 'cuW'], drapes: 5, dark: 0.15, lamp: 0.5 }, winMode: (q) => q.c[1] < -8.8 && q.c[0] < -12 && q.z0 < 2 ? { what: 'shop', room: 'B' } : q.z0 > 2.1 && q.z0 < 3.2 && q.c[1] < -8.8 ? { what: 'bare', room: 'C' } : null },
      extras: (C) => { for (const n of [-5.9, -3, 0, 3, 5.9]) { box(C, 13.2, 13.4, n - 0.1, n + 0.1, 0.5, 2.9, 'trimW', { tag: 'veranda.post' }); for (const s of [-1, 1]) if (Math.abs(n + s * 0.5) < 6) stick(C, [13.3, n + s * 0.06, 2.3], [13.3, n + s * 0.55, 2.82], 0.1, 'trimW', { tag: 'veranda.brace' }); } stick(C, [13.55, -6.35, 2.88], [13.55, 6.35, 2.88], 0.16, 'trimG', { tag: 'roof.fascia' }); for (const n of [-6.35, 6.35]) stick(C, [13.6, n, 2.92], [9.0, n, 3.58], 0.13, 'trimG', { tag: 'roof.rake' });
        for (const n of [-4.6, -1.7, 1.6, 4.6]) D.rocker(C, 10.7, n, 0.5, 'E', 'trimG'); for (const n of [-4.45, 4.45]) D.basket(C, 13.3, n, 2.75, 1, 'white'); D.cupola(C, -4, -1, 6.95, 1.8, 1.45, { mat: 'trimW', roof: 'rfSlate', vane: true }); D.vent(C, 6.2, -4.6, zS(-4.6) + 0.15); D.urn(C, -1.7, -10.7, 0.5, 'white', 'conc'); D.urn(C, 1.7, -10.7, 0.5, 'white', 'conc'); for (const e of [4.1, 7.2]) D.flowerBox(C, 'S', e, -9.02, 2.2, 0.96, 'trimG', ['white', 'leaf', 'yel', 'leaf']); } }; });
  FN.dress('cmbCartShed', () => ({ before: (C, from) => { for (let i = from; i < C.out.length; i++) if (C.out[i].tag === 'wall' && C.out[i].mat === 'clapW') C.out[i].mat = 'wCream'; D.dormer(C, { e0: -6, e1: 6, n0: -3, n1: 3, H: 2.6, roof: { t: 'gable', r: 'e', p: 0.45 }, side: { mat: 'wCream', tex: 'clap' } }, { side: 'S', x: 0, in: 0.6, w: 1.5, h: 0.65, p: 0.8, lites: [1, 1] }); }, finish: { seed: 502, age: 'tired', wear: 0.4, trim: 'trimG', roof: 'seam', roofMat: 'rfSeamG', patch: 4, patchMat: 'rfSeamS', rust: 0.8, win: { dark: 1 } }, extras: (C) => { D.vent(C, -2.6, 0.9, 3.9, 'rfSeamG'); D.vent(C, 2.8, -1.1, 3.75, 'rfSeamG'); const M = D.frame('W', -6, 0); for (const [x, m] of [[-1.2, 'lumber'], [-0.8, 'wood'], [-0.4, 'lumber'], [0.9, 'steel']]) { stick(C, M(x, 0.1, 0.3), M(x, 0.06, 1.95), 0.075, m, { tag: 'shed.tool' }); D.lbox(C, M, x - 0.16, x + 0.16, 0.03, 0.12, 1.85, 2.0, m === 'steel' ? 'steel' : 'signG', { tag: 'shed.tool' }); } } }));

  root.CmbCoursePieces = { revision: '1.0 (2026-12-05: Group C)', kinds: ['cmbClubhouse', 'cmbCartShed', 'cmbGolfCart', 'cmbBagRack', 'cmbTeeMarkers', 'cmbBallWasher', 'cmbBench', 'cmbHoleSign', 'cmbGreenFlag', 'cmbDriveLamp', 'cmbFootbridge', 'cmbBunkerLip'],
    lib: { placed, hipRoof, wheel, face4 } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
