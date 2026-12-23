/* cmbHousesPieces.js: Cumberland's houses and lanes (Group E), built for NmcStores' rasteriser (plaza-stores/nmcStores.js) the way the
   shore's are (cmb-shore-kit/cmbShorePieces.js): each a builder B.<kind>(C) that lays faces in the piece's own frame (+e east, +n north,
   +z up from its ground point, the show face south), drawn at a row's facing by the same pass and the same fixed three-quarter camera
   (orthographic, 40 degrees, looking north, 32 px = 1 m). No dither, no keyline. A well-kept village on the same North Atlantic coast:
   clapboard in several colours, white trim, gravel drives, boxy cars of the late 1980s.

   Load after nmcStores.js, shoreLaneLib.js, cmbMarinaPieces.js, cmbResortPieces.js, cmbCoursePieces.js, north-creek/nmcCreekHouses.js,
   south-shore/nmcShoreEstates.js, nmc-shore-kit/nmcShorePieces.js and main-street/nmcMainStreet.js. The houses and garages are Nine Mile
   Creek's house builder (NmcCreekHouses' creekHouse) given Cumberland's recipes; their roof slopes are laid again in the resort's flat
   courses (CmbResortPieces roofC). The mailbox, the picket fence, the hedge and the stone wall are Nine Mile Creek's own builders, used as
   they are (NmcShorePieces mailbox, picketFence, hedge; NmcShoreEstates stoneWall). Kinds drawn here:
     cmbHouse        a house { v }: v 1..6, six recipes (CMB_HOUSES), each its own footprint, roof line and colour; v 7 is recipe 1 in
                     cedar shingle, the oldest of them
     cmbGarage       a one-bay garage, 5 x 7 m { c }: a gable to the drive, an overhead door with a row of lights, a window each side and
                     at the back, clad as its house (c the house's recipe)
     cmbCar          a parked car of the late 1980s { body, paint }: body sedan | wagon, nose south; boxy, its wheels tucked under the
                     body, its lamps not lit
     cmbStreetLamp   a street lamp on a wooden pole, a cobra head on an arm reaching out over the road (south, the show face)
     cmbForkSign     the direction board at the fork: two posts and two boards, blank until the place names are given
     cmbFarmGate     a five-bar farm gate on its two posts { open }: shut across the way, or swung back
     cmbHedgerow     a run of hawthorn hedge on its low bank { pts, d, cut0, cut1, open0, open1, seed }, one straight run of a row's line
     cmbRoad         a piece of road, lane or drive { s, shape }: s asphalt (5.8 m and its gravel shoulders, 7 m in all), lane (gravel,
                     3.5 m) or drive (gravel, 3 m); shape straight | bend | tee | end | mouth (a lane leaving a road) | y (the fork).
                     Laid flat on a 7 m module: 7 m runs 224 px across and 144 px up the picture, so the pieces join to the pixel both
                     ways. One tone a surface, no edge step (the bake keeps the edges' own tone), so pieces may overlap without a seam */
(function (root) {
  'use strict';
  const NS = root.NmcStores, MP = root.CmbMarinaPieces, RP = root.CmbResortPieces, CH = root.NmcCreekHouses, SE = root.NmcShoreEstates, SP = root.NmcShorePieces, MS = root.NmcMainStreet;
  if (!NS || !MP || !RP || !CH || !SE || !SP || !MS) throw new Error('cmbHousesPieces.js: load nmcStores.js, shoreLaneLib.js, the Cumberland kits, nmcCreekHouses.js, nmcShoreEstates.js, nmcShorePieces.js and nmcMainStreet.js first');
  const { TEX, F, box, stick, cyl, fbox, lamp } = NS.lib, { board, kindLast } = MP.lib, { roofC } = RP.lib;
  const B = NS.B, K = NS.KINDS, r2 = (v) => Math.round(v * 100) / 100;
  Object.assign(NS.RAMP, {
    asphalt: ['#2c2e30', '#36393b', '#414447', '#4c5053', '#585c5f', '#65696c'],
    shoulder: ['#5f594c', '#736c5d', '#877f6e', '#9a9280', '#aca592', '#bdb6a4'],
    gravelL: ['#6a6151', '#7e7462', '#938874', '#a69b86', '#b8ae98', '#c8bfaa'],
    pole: ['#2e2218', '#3b2c20', '#4a3829', '#594533', '#68523e', '#776049'],
    cobra: ['#5a6064', '#6e7579', '#838a8e', '#989fa2', '#adb3b6', '#c0c5c7'],
    signG: ['#0e3a24', '#134a2e', '#195b39', '#216d45', '#2b7f52', '#378f5f'],
    tyre: ['#121314', '#18191b', '#1f2022', '#26282a', '#2e3033', '#37393c'],
    woodgr: ['#3e2414', '#4f2f1a', '#613b21', '#744829', '#875632', '#99653d'],
  });
  TEX.cmbFlat = () => 0;   // a roof's own texture under the courses laid over it: one tone

  // ---- the houses -----------------------------------------------------------------------------------------------------------------------
  /* one recipe for Nine Mile Creek's house builder, on level ground, its floor at fl over the ground; then every roof quad laid again in
     the resort's flat courses (a line every 6 px along its eave; a slope whose eave runs up the picture stands plain) */
  function house(C, rec, fl) { const o0 = C.s.o, f0 = C.out.length, l0 = C.lamps.length, s0 = C.st.length, z = -fl;
    C.s.o = Object.assign({}, rec, { g: { e0: -20, n0: -20, s: 40, w: 2, h: 2, z: [z, z, z, z] } }); B.creekHouse(C); C.s.o = o0;
    if (rec.before) rec.before(C);   // dormers, bays and gables, finished with the rest
    if (rec.finish && root.CmbFinish) root.CmbFinish.apply(C, f0, rec.finish);   // the shared finish: roofs, walls and windows (cmb-finish/cmbFinish.js)
    else {
    const roofs = []; for (let i = C.out.length - 1; i >= f0; i--) { const f = C.out[i]; if (f.tag === 'roof' && f.v.length === 4) roofs.push(C.out.splice(i, 1)[0]); }
    for (const f of roofs.reverse()) { const q = f.v.map(p => [-p[0], -p[1], p[2]]); roofC(C, q[0], q[1], q[2], q[3], f.mat); } }
    if (rec.extras) rec.extras(C); root.CmbFinish.known(C, f0);
    for (let i = f0; i < C.out.length; i++) for (const p of C.out[i].v) p[2] += fl;
    for (let i = l0; i < C.lamps.length; i++) C.lamps[i].p[2] += fl;
    for (let i = s0; i < C.st.length; i++) { const s = C.st[i]; if (s.at) s.at = [s.at[0], s.at[1], r2((s.at[2] || 0) + fl)]; }
    C.floor = fl; if (C.door) C.door.z = r2((C.door.z || 0) + fl); if (C.dims) { C.dims.floor = fl; C.dims.h = r2(C.dims.h + fl); } }
  const D = root.CmbDetails; if (!D) throw new Error('cmbHousesPieces.js: load cmb-finish/cmbFinish.js and cmbDetails.js first');
  const RF = (t, r, p, mat, o) => Object.assign({ t, r, p, ov: 0.35, mat, tex: 'cmbFlat', fascia: 'trimW' }, o || {});
  const CONC = { mat: 'conc', tex: 'cmbConc' }, STONE = { mat: 'stoneW', tex: 'cmbStone' }, BRICK = { mat: 'brickO', tex: 'cmbBrick' }, clad = (mat, tex) => ({ mat, tex: tex || 'clap' });
  const LAT = { skirt: 'lattice', skirtTex: 'cmbLattice', floor: 'deck', floorTex: 'boardsN' }, SKIRT = { skirt: 'stoneW', skirtTex: 'cmbStone', floor: 'deck', floorTex: 'boardsN' };
  const stepC = (top, dir, w) => ({ top, dir, w, mat: 'conc', tex: 'cmbConc' }), stepS = (top, dir, w) => ({ top, dir, w, mat: 'stoneW', tex: 'cmbStone' }), stepW = (top, dir, w) => ({ top, dir, w, mat: 'deck', tex: 'boardsE' });
  const chim = (e, n, z0, z1, x) => Object.assign({ e0: e - 0.42, e1: e + 0.42, n0: n - 0.38, n1: n + 0.38, z0, z1, mat: 'brick', tex: 'cmbBrick', capMat: 'conc', flue: true }, x || {});
  /* seven houses, seven owners. The front (the door to the road) is on the south face of the piece's frame; a row at facing 0 shows the back, so every
     back has its windows, its kitchen door and its steps. Footprints within 12 m across, so the garage 9.5 m off stands clear; the walls, doors
     and porches stand where they always have, and what makes a house its owner's is over them: roof, dormers, paint, glass (cmb-finish/) */
  const CMB_HOUSES = {
    // 1. the neat one: a storey-and-a-half Cape, its kitchen ell to the back in a T; blue-grey under weathered cedar, a red door, flowers at every sill
    1: { label: 'A storey-and-a-half Cape with a kitchen ell', side: 'clapB', door: 'red', roof: 'roofT', rec: (s) => ({ frame: 'trimW', trim: 'trimW', door: s.door, lites: [2, 2], shutters: 'navy', found: STONE,
      finish: { seed: 11, age: 'tired', wear: 0.22, roof: 'cedar', patch: 2, win: { cur: ['cuW', 'cuR'], drapes: 6, half: 3 } },
      parts: [
        { id: 'body', e0: -5.2, e1: 5.2, n0: -4, n1: 4, H: 2.6, up: 2.95, roof: RF('gable', 'e', 1.0, s.roof), side: clad(s.side),
          S: { g: 'w:1.4 w:3.3 D:5.2 w:7.1 w:9' }, N: { g: 'w:1.4 w:3.3 . . w:9' }, E: { g: 'w:2.6 w:5.4', u: 'w:4' }, W: { g: 'w:2.6 w:5.4', u: 'w:4' } },
        { id: 'ell', e0: -2.4, e1: 2.4, n0: 4, n1: 8.4, H: 2.5, up: 9, roof: RF('gable', 'n', 0.9, s.roof), side: clad(s.side), skip: ['S'],
          N: { g: 'w:1.2 D:2.4 w:3.6' }, E: { g: 'w:2.2' }, W: { g: 'w:2.2' } }],
      dormers: [{ e: -2.6, w: 1.4 }, { e: 2.6, w: 1.4 }],
      before: (C) => { for (const x of [-3.85, 3.85]) D.dormer(C, { e0: -5.2, e1: 5.2, n0: -4, n1: 4, H: 2.6, roof: RF('gable', 'e', 1.0), side: clad(s.side) }, { side: 'N', x, in: 0.75, w: 1.5, h: 1.25 }); },
      extras: (C) => { for (const e of [1.2, -1.2]) D.flowerBox(C, 'N', e, 8.42, 1.05, 0.78, 'trimW'); for (const e of [3.8, -3.8]) { D.flowerBox(C, 'N', e, 4.02, 1.05, 0.78, 'trimW'); D.shutters(C, 'N', e, 4, 0.9, 0.82, 2.28, 'navy'); } D.stove(C, 0.9, 6.2, 3.5, 5.3); },
      chimneys: [chim(0, 0, 5.4, 7.6)], steps: [stepS([0, -4, 0], [0, -1], 1.4), stepS([0, 8.4, 0], [0, 1], 1.4)],
      entry: { e: 0, n: -4, facing: 'S' } }) },
    // 2. the sociable one: a gambrel, a long shed dormer over its back porch, a sunroom of glass to the east; barn red, cream trim
    2: { label: 'A gambrel-roofed storey and a half with a sunroom wing', side: 'clapR', door: 'navy', roof: 'slateK', rec: (s) => ({ frame: 'trimC', trim: 'trimC', door: s.door, lites: [2, 2], found: CONC,
      finish: { seed: 22, age: 'tired', wear: 0.3, roof: 'asphalt', roofMat: 'rfAsphK', patch: 2, win: { cur: ['cuW', 'cuG'], plant: 4, lamp: 0.5 } },
      parts: [
        { id: 'body', e0: -5, e1: 5, n0: -4.5, n1: 4.5, H: 2.5, up: 2.95, roof: RF('gambrel', 'e', 2.1, s.roof, { bk: 1.2, pu: 0.45, fascia: 'trimC' }), side: clad(s.side),
          S: { g: 'w:1.5 w:3.4 D:5 w:6.6 w:8.5' }, N: { g: 'w:1.5 F:4.2 w:7 w:8.5' }, E: { u: 'w:3 w:6' }, W: { g: 'w:2.5 w:6.5', u: 'w:3 w:6' } },
        { id: 'sunroom', e0: 5, e1: 7.8, n0: -2.4, n1: 2.6, H: 2.4, up: 9, roof: RF('shed', null, 0.3, s.roof, { hi: 'N', ov: 0.25, fascia: 'trimC' }), side: { mat: 'trimC', tex: null }, skip: ['W'],
          S: { g: 'Q:1.4' }, E: { g: 'Q:1.3 Q:3.7' }, N: { g: 'Q:1.4' } }],
      dormers: [{ e: 0, w: 2.6, t: 'shed', h: 1.3, win: 'w w' }],
      before: (C) => D.dormer(C, { e0: -5, e1: 5, n0: -4.5, n1: 4.5, H: 2.5, roof: RF('gambrel', 'e', 2.1, null, { bk: 1.2, pu: 0.45, fascia: 'trimC' }), side: clad(s.side) }, { side: 'N', x: 0, in: 0.4, w: 6.2, h: 1.35, t: 'shed', win: 4, ps: 0.16 }),
      extras: (C) => { D.aerial(C, 2.6, 0.2, 6.0); D.rocker(C, 2.7, 5.35, 0, 'N', 'barn'); D.basket(C, -0.2, 6.3, 2.2, 0.9, 'red'); D.basket(C, 3.1, 6.3, 2.2, 0.9, 'red'); D.vent(C, -1.8, 1.6, 5.75); },
      chimneys: [chim(-4, 1.6, 5.4, 7.7)],
      porches: [Object.assign({ side: 'N', e0: -0.6, e1: 3.6, n0: 4.5, n1: 6.6, z: 0, cols: { n: 3, mat: 'trimC' }, roof: { z0: 2.45, p: 0.3, mat: s.roof, ov: 0.2, fascia: 'trimC' } }, LAT)],
      steps: [stepC([0, -4.5, 0], [0, -1], 1.4), stepW([1.5, 6.6, 0], [0, 1], 1.4)],
      entry: { e: 0, n: -4.5, facing: 'S' } }) },
    // 3. the retired couple's: a hip-roofed bungalow, long and low, a bay hung on its front, a little gable over the door; sage, a black door
    3: { label: 'A hip-roofed bungalow, long and low', side: 'clapG', door: 'char', roof: 'roofT', rec: (s) => ({ frame: 'trimC', trim: 'trimC', door: s.door, lites: [2, 1], found: BRICK,
      finish: { seed: 33, age: 'kept', wear: 0.12, roof: 'asphalt', roofMat: 'rfAsphB', patchMat: 'rfAsphW', patch: 1, win: { cur: ['cuY', 'cuW'], blind: 5, lamp: 0.6 } },
      parts: [{ id: 'body', e0: -6, e1: 6, n0: -4.2, n1: 4.2, H: 2.7, up: 9, roof: RF('hip', null, 0.5, s.roof, { ov: 0.5, fascia: 'trimC' }), side: clad(s.side),
        S: { g: 'w:1.5 D:6.6 w:8.6 w:10.6' }, N: { g: 'w:1.5 w:3.6 D:6.4 w:8.6 w:10.5' }, E: { g: 'w:2.6 w:5.8' }, W: { g: 'w:5.8' } }],
      before: (C) => { D.bay(C, 'S', -1.85, -4.2, 2.7, { mat: 'trimC', z0: 0.3, z1: 2.32 }); D.crossGable(C, { e0: -6, e1: 6, n0: -4.2, n1: 4.2, H: 2.7, roof: RF('hip', null, 0.5, null, { fascia: 'trimC' }), side: clad(s.side) }, { side: 'S', x: 0.6, w: 3.0, H: 2.75, p: 0.8 }); },
      extras: (C) => { D.aerial(C, 2.7, 0.6, 4.7); D.vent(C, -2.2, -1.5, 4.0, 'rfAsphB'); D.flowerBox(C, 'S', 2.6, -4.22, 1.0, 0.78, 'trimC', ['yel', 'leaf', 'yel', 'leaf']); D.flowerBox(C, 'S', 4.6, -4.22, 1.0, 0.78, 'trimC', ['yel', 'leaf', 'yel', 'leaf']); },
      chimneys: [{ e0: -6.55, e1: -6, n0: 0.6, n1: 1.6, z0: 0, z1: 5.2, ground: true, mat: 'brickO', tex: 'cmbBrick', capMat: 'conc', flue: true }],
      porches: [{ e0: 5.7, e1: 7.6, n0: -6, n1: -4.2, z: 0, floor: 'conc', floorTex: 'cmbConc', skirt: 'brickO', skirtTex: 'cmbBrick', cols: { n: 2, mat: 'trimC' }, roof: { z0: 2.55, p: 0.3, mat: s.roof, ov: 0.2, fascia: 'trimC' } }],
      steps: [stepC([6.65, -6, 0], [0, -1], 1.3), stepC([6.4, 4.2, 0], [0, 1], 1.1)],
      entry: { e: 6.6, n: -4.2, facing: 'S' } }) },
    // 4. the summer people's: two storeys, square under a slate hip with a widow's walk on top; white, shut for the winter, a lamp in the kitchen
    4: { label: 'A two-storey house under a hip roof, a porch across its front', side: 'clapW', door: 'navy', roof: 'slateK', rec: (s) => ({ frame: 'trimW', trim: 'trimW', door: s.door, lites: [2, 2], shutters: 'navy', found: STONE,
      finish: { seed: 44, age: 'kept', wear: 0.1, roof: 'slate', patch: 1, mendAt: [[-0.3, 6]], moss: 0.15, winMode: (q) => q.c[1] > 7 ? { what: q.c[0] > 0 ? 'half' : 'drapes', room: q.c[0] > 0 ? 'A' : 'C', lamp: q.c[0] < -0.8 } : { what: 'shut', room: '-' } },
      parts: [
        { id: 'body', e0: -5, e1: 5, n0: -4.5, n1: 4.5, H: 5.5, up: 2.85, roof: RF('hip', null, 0.55, s.roof, { ov: 0.45 }), side: clad(s.side),
          S: { g: 'W:1.9 D:5 W:8.1', u: 'w:1.6 w:3.8 w:6.2 w:8.4' }, N: { g: 'w:1.6 w:3.8 w:8.4', u: 'w:1.6 w:3.8 w:6.2 w:8.4' }, E: { g: 'w:2.4 w:6.6', u: 'w:2.4 w:6.6' }, W: { g: 'w:2.4 w:6.6', u: 'w:2.4 w:6.6' } },
        { id: 'kitchen', e0: -3.2, e1: 2.6, n0: 4.5, n1: 7.6, H: 2.6, up: 9, roof: RF('shed', null, 0.35, s.roof, { hi: 'S', ov: 0.25 }), side: clad(s.side), skip: ['S'],
          N: { g: 'w:1.4 D:3.1 w:4.6' }, E: { g: 'w:1.6' }, W: { g: 'w:1.6' } }],
      extras: (C) => { D.widowsWalk(C, -1.9, 1.9, -1.5, 1.5, 7.95, { skirt: 1.1 }); for (const e of [3.4, 1.2, -1.2, -3.4]) D.shutters(C, 'N', e, 4.5, 0.9, 3.68, 5.12, 'navy'); },
      porches: [Object.assign({ e0: -5, e1: 5, n0: -6.8, n1: -4.5, z: 0, cols: { n: 5, mat: 'trimW' }, roof: { z0: 2.75, p: 0.3, mat: s.roof, ov: 0.25 } }, LAT)],
      chimneys: [chim(3.5, 0.8, 7.2, 9.3), chim(-3.5, 0.8, 7.2, 9.3)], steps: [stepW([0, -6.8, 0], [0, -1], 1.6), stepS([0.2, 7.6, 0], [0, 1], 1.4)],
      entry: { e: 0, n: -4.5, facing: 'S' } }) },
    // 5. the widow's: the island's farmhouse form, a steep gable over the door with its arched window, a porch she sits on; butter, a red metal roof
    5: { label: 'A storey and a half with a steep centre gable over its door', side: 'butter', door: 'green', roof: 'roofT', rec: (s) => ({ frame: 'trimW', trim: 'trimW', door: s.door, lites: [2, 2], shutters: 'green', boxes: 'trimW', found: STONE,
      finish: { seed: 55, age: 'tired', wear: 0.35, roof: 'seam', roofMat: 'rfSeamR', patch: 2, rust: 0.4, win: { cur: ['cuW'], drapes: 8, half: 4, bare: 0.5, lamp: 0.7, dark: 0.35 } },
      parts: [
        { id: 'body', e0: -5.5, e1: 5.5, n0: -4, n1: 4, H: 3.1, up: 3.0, roof: RF('gable', 'e', 0.95, s.roof), side: clad(s.side),
          S: { g: 'w:1.6 w:3.6 D:5.5 w:7.4 w:9.4' }, N: { g: 'w:1.6 w:3.6 D:7.2 w:9.4' }, E: { g: 'w:2.6 w:5.4', u: 'w:4' }, W: { g: 'w:2.6 w:5.4', u: 'w:4' } },
        { id: 'gable', e0: -1.5, e1: 1.5, n0: -4.35, n1: -4, H: 3.1, up: 3.0, roof: RF('gable', 'n', 2.4, s.roof, { ov: 0.2 }), side: clad(s.side), skip: ['N', 'E', 'W'], corners: false,
          S: { a: 'T:1.5' } }],
      extras: (C) => { D.rocker(C, -1.6, -5.15, 0, 'S', 'trimW'); D.bench(C, 1.55, -4.75, 0, 'S', 1.2, 'green'); D.basket(C, -1.2, -5.95, 2.3, 1, 'pink'); D.basket(C, 1.2, -5.95, 2.3, 1, 'pink'); D.stove(C, -3.4, 0.6, 5.9, 7.6); },
      porches: [Object.assign({ e0: -2.4, e1: 2.4, n0: -6.2, n1: -4.35, z: 0, cols: { n: 3, mat: 'trimW' }, roof: { z0: 2.6, p: 0.3, mat: s.roof, ov: 0.2 } }, LAT)],
      chimneys: [chim(4, 0.6, 6.2, 8.5)], steps: [stepW([0, -6.2, 0], [0, -1], 1.4), stepC([1.8, 4, 0], [0, 1], 1.1)],
      entry: { e: 0, n: -4, facing: 'S' } }) },
    // 6. the one he is painting: a bungalow in an L under an old tin roof; new teal as far as the ladder reached, grey primer past it
    6: { label: 'A low bungalow in an L, a gabled wing to the front', side: 'clapT', door: 'trimW', roof: 'seamD', rec: (s) => ({ frame: 'trimW', trim: 'trimO', door: s.door, lites: [2, 2], found: CONC,
      finish: { seed: 66, age: 'old', wear: 0.3, sag: 0.08, roof: 'tin', half: { from: 0.44, to: 1.02, mat: 'primer' }, win: { cur: ['cuB', 'cuW'], bare: 5, blind: 3, dark: 0.3 } },
      parts: [
        { id: 'body', e0: -6, e1: 4.6, n0: -3.6, n1: 3.6, H: 2.6, up: 9, roof: RF('gable', 'e', 0.5, s.roof, { ov: 0.45, fascia: 'trimO' }), side: clad(s.side),
          S: { g: 'w:1.4 w:3.4 D:5.4 w:7.4' }, N: { g: 'w:1.6 S:4.2 w:7.4 w:9.2' }, W: { g: 'w:2.2 w:5' }, E: { g: 'w:2.2 w:5.6' } },
        { id: 'wing', e0: 0.8, e1: 4.6, n0: -6.6, n1: -3.6, H: 2.6, up: 9, roof: RF('gable', 'n', 0.5, s.roof, { ov: 0.45, fascia: 'trimO' }), side: clad(s.side), skip: ['N'],
          S: { g: 'W:1.9' }, E: { g: 'w:1.5' }, W: { g: 'w:1.5' } }],
      extras: (C) => { D.stove(C, -2.9, 0.9, 3.8, 5.7); D.aerial(C, 0.6, 0, 4.4); D.ladder(C, [4.95, -1.0, -0.45], [4.68, -1.0, 2.75], 0.46, 'steel'); },
      porches: [Object.assign({ side: 'N', e0: -3.4, e1: 0.6, n0: 3.6, n1: 5.6, z: 0, cols: { n: 3, mat: 'trimO' }, roof: { z0: 2.45, p: 0.25, mat: s.roof, ov: 0.2, fascia: 'trimO' } }, SKIRT)],
      steps: [stepC([-0.6, -3.6, 0], [0, -1], 1.3), stepW([-1.4, 5.6, 0], [0, 1], 1.2)],
      entry: { e: -0.6, n: -3.6, facing: 'S' } }) },
    // 7. the oldest: a Cape in cedar shingle gone silver, moss on its roof, a cupola and a vane; a green door and green trim
    7: { label: 'A storey-and-a-half Cape in cedar shingle with a kitchen ell', side: 'cedarN', door: 'green', roof: 'slateK', rec: (s) => ({ frame: 'trimW', trim: 'trimG', door: s.door, lites: [2, 2], found: STONE,
      finish: { seed: 77, age: 'old', sag: 0.12, roof: 'cedar', roofMat: 'rfCedarD', moss: 0.9, patch: 2, win: { cur: ['cuG', 'cuW'], plant: 3, dark: 0.35 } },
      parts: [
        { id: 'body', e0: -5.2, e1: 5.2, n0: -4, n1: 4, H: 2.6, up: 2.95, roof: RF('gable', 'e', 1.0, s.roof, { fascia: 'trimG' }), side: clad('wSilver', 'shingle'),
          S: { g: 'w:1.4 w:3.3 D:5.2 w:7.1 w:9' }, N: { g: 'w:1.4 w:3.3 . . w:9' }, E: { g: 'w:2.6 w:5.4', u: 'w:4' }, W: { g: 'w:2.6 w:5.4', u: 'w:3.45 w:4.55' } },
        { id: 'ell', e0: -2.4, e1: 2.4, n0: 4, n1: 8.4, H: 2.5, up: 9, roof: RF('gable', 'n', 0.9, s.roof, { fascia: 'trimG' }), side: clad('wSilver', 'shingle'), skip: ['S'],
          N: { g: 'w:1.2 D:2.4 w:3.6' }, E: { g: 'w:2.2' }, W: { g: 'w:2.2' } }],
      before: (C) => { for (const x of [-2.9, 0, 2.9]) D.dormer(C, { e0: -5.2, e1: 5.2, n0: -4, n1: 4, H: 2.6, roof: RF('gable', 'e', 1.0, null, { fascia: 'trimG' }), side: clad('wSilver', 'shingle') }, { side: 'S', x, in: 0.75, w: 1.5, h: 1.25 }); },
      extras: (C) => { D.cupola(C, 1.2, 0, 6.6, 1.15, 1.1, { mat: 'trimG', roof: 'rfCedarD', vane: true }); D.flowerBox(C, 'W', -5.22, 1.4, 1.05, 0.78, 'trimG', ['white', 'leaf', 'red', 'leaf']); D.flowerBox(C, 'W', -5.22, -1.4, 1.05, 0.78, 'trimG', ['white', 'leaf', 'red', 'leaf']); },
      chimneys: [chim(-2.6, 0, 5.4, 7.8, { mat: 'stoneW', tex: 'cmbStone' })], steps: [stepS([0, -4, 0], [0, -1], 1.4), stepS([0, 8.4, 0], [0, 1], 1.1)],
      entry: { e: 0, n: -4, facing: 'S' } }) },
  };
  const FLOOR = 0.5;
  B.cmbHouse = function (C) { const v = C.s.o.v || 1, H = CMB_HOUSES[v]; house(C, H.rec(H), FLOOR); C.st.length = 0;
    C.st.push({ id: 'frontDoor', verb: 'enter', at: [C.door.e, C.door.n, C.door.z], stand: [C.door.e, C.door.n - 1.3] }); };

  /* the garages: one bay each, 5 x 7 m, the door to the drive where it was, a window on each other face; no two alike. 1 a hip roof with a louvred cupola;
     2 a gambrel with a loft; 3 a flat-fronted shed with a pair of hung doors; 4 a tall steep gable; 5 its ridge across, carriage doors; 6 a boat shed, tall
     and open to the rafters, buoys on its wall; 7 a lean roof, its woodshed end in slats */
  /* a pent roof on brackets along a garage's side, the snow kept off what stands under it: dir 1 east, -1 west; nothing of it reaches the ground */
  const pent = (C, dir, o) => { const a = 2.5, b = a + o.out, zh = o.z, zl = o.z - o.out * 0.42, P = (e, n, z) => [dir * e, n, z], Q = (pts) => dir > 0 ? pts : pts.slice().reverse();
    F(C, Q([P(b, o.n0, zl), P(b, o.n1, zl), P(a, o.n1, zh), P(a, o.n0, zh)]), 'roofT', { tag: 'roof' });
    F(C, Q([P(b, o.n0, zl - 0.12), P(b, o.n1, zl - 0.12), P(b, o.n1, zl), P(b, o.n0, zl)]), 'trimC', { tag: 'garage.pentEdge' });
    F(C, Q([P(a, o.n0, zh - 0.12), P(b, o.n0, zl - 0.12), P(b, o.n0, zl), P(a, o.n0, zh)]), 'trimC', { tag: 'garage.pentEdge' }); F(C, Q([P(b, o.n1, zl - 0.12), P(a, o.n1, zh - 0.12), P(a, o.n1, zh), P(b, o.n1, zl)]), 'trimC', { tag: 'garage.pentEdge' });
    for (const n of [o.n0 + 0.25, (o.n0 + o.n1) / 2, o.n1 - 0.25]) stick(C, P(a, n, zh - 1.0), P(b - 0.12, n, zl - 0.14), 0.09, 'cedarN', { tag: 'garage.bracket' }); };
  const GARAGES = {
    1: { H: 2.5, roof: RF('hip', null, 0.8, 'roofT', { ov: 0.35 }), door: 'gdoor', extras: (C) => D.cupola(C, 0, 0, 4.6, 1.05, 0.95, { roof: 'rfCedar', p: 0.7 }) },
    2: { H: 2.6, roof: RF('gambrel', 'e', 2.1, 'roofT', { bk: 1.1, pu: 0.5, ov: 0.3, fascia: 'trimC' }), door: 'carriage', before: (C) => pent(C, 1, { out: 1.05, z: 2.55, n0: -2.9, n1: 2.9 }), extras: (C) => D.vent(C, 1.2, 1.2, 5.6) },
    3: { H: 2.5, roof: RF('shed', null, 0.09, 'roofT', { hi: 'N', ov: 0.3, fascia: 'trimC' }), door: 'hung', before: (C) => pent(C, 1, { out: 1.05, z: 2.3, n0: -2.9, n1: 2.9 }), extras: (C) => D.stove(C, 1.5, 1.9, 2.5, 4.1) },
    4: { H: 2.6, up: 2.5, roof: RF('gable', 'n', 1.4, 'roofT', { ov: 0.35 }), loft: 'v:2.5', door: 'gdoor', extras: (C) => { D.shutters(C, 'N', 0, 3.5, 0.9, 0.82, 2.28, 'navy'); } },
    5: { H: 2.6, roof: RF('gable', 'e', 1.15, 'roofT', { ov: 0.35 }), door: 'carriage', before: (C) => D.dormer(C, { e0: -2.5, e1: 2.5, n0: -3.5, n1: 3.5, H: 2.6, roof: RF('gable', 'e', 1.15), side: clad('butter') }, { side: 'S', x: 0, in: 0.9, w: 1.5, h: 1.1 }), extras: (C) => D.vane(C, 1.4, 0, 6.6) },
    6: { H: 3.5, roof: RF('gable', 'n', 0.55, 'roofT', { ov: 0.35, fascia: 'trimO' }), door: 'plank', side: clad('clapW', 'vboard'), pat: { E: { g: 'w:1.6 w:5.4' } }, extras: (C) => D.buoys(C, 'E', 2.5, -0.55, 1.85, [['buoyO', 'trimW'], ['trimW', 'red'], ['yel', 'navy'], ['buoyO', 'trimW'], ['signG', 'trimW']]) },
    7: { H: 2.45, roof: RF('gable', 'n', 0.6, 'roofT', { ov: 0.35, fascia: 'trimG' }), door: 'plank', side: clad('wSilver', 'shingle'), extras: (C) => { D.vent(C, 0, 1.6, 4.0); } },
  };
  const GDOOR = { gdoor: { mat: 'trimW', tex: 'gdoor', lites: true }, carriage: { mat: 'trimC', tex: 'carriage', lites: true }, plank: { mat: 'cedarN', tex: 'plankV', lites: false }, hung: { mat: 'clapG', tex: 'plankV', lites: true } };
  B.cmbGarage = function (C) { const c = C.s.o.c || 1, H = CMB_HOUSES[c], G = GARAGES[c], hr = H.rec(H), fin = Object.assign({}, hr.finish, { seed: 200 + c, winMode: null, win: Object.assign({}, hr.finish.win, c === 5 ? { dark: 0 } : {}), half: c === 6 ? { from: 0.6, to: 1.02, mat: 'primer' } : null, patch: c === 4 || c === 6 ? 2 : 1 });
    house(C, { frame: hr.frame, trim: hr.trim, door: H.door, lites: [2, 2], found: hr.found, finish: fin, gdoor: Object.assign({ trim: hr.trim }, GDOOR[G.door]),
      parts: [{ id: 'body', e0: -2.5, e1: 2.5, n0: -3.5, n1: 3.5, H: G.H, up: G.up || 9, roof: Object.assign({}, G.roof), side: G.side || clad(H.side),
        S: { g: 'g:2.5', u: G.loft }, E: { g: 'w:3.5' }, W: { g: 'D:2 w:4.6' }, N: { g: 'w:2.5', u: G.loft } }].map(p => Object.assign(p, G.pat || {})), before: G.before,
      extras: (C2) => { if (G.door === 'hung' || G.door === 'carriage') for (const e of [-1.12, 1.12]) for (const z of [0.4, 1.75]) box(C2, e - 0.22, e + 0.22, -3.47, -3.43, z, z + 0.075, 'iron', { tag: 'garage.hinge' }); if (G.extras) G.extras(C2); },
      entry: { e: 0, n: -3.5, facing: 'S' } }, 0.12);
    C.st.length = 0; C.st.push({ id: 'bay', verb: 'park', at: [0, -3.5, 0.12], stand: [0, -5] }); };

  // ---- the cars ---------------------------------------------------------------------------------------------------------------------------
  /* a car parked, nose south, of the late 1980s: a boxy body on its sills, a hood and a trunk (the wagon's roof runs on to a near-upright
     tailgate, wood-grain along its sides), a glasshouse of flat glass, grey bumpers, square lamps; the wheels sit under the body, which hides
     all but their lowest part from any side */
  B.cmbCar = function (C) { const o = C.s.o, wag = o.body === 'wagon', p = o.paint || 'carR', L = wag ? 4.75 : 4.65, W = 1.72, hw = W / 2, hl = L / 2;
    const zs = 0.2, zb = 0.82, zr = 1.36, nNose = -hl, nWs0 = -hl + (wag ? 1.4 : 1.5), nWs1 = nWs0 + 0.7, nRr1 = wag ? hl - 0.12 : hl - 1.2, nRr0 = wag ? hl - 0.18 : nRr1 + 0.42, nTail = hl;
    // wheels first, under the body: dark tyres, a hub face just inside the sill
    for (const n of [-hl + 0.92, hl - (wag ? 1.0 : 0.95)]) for (const sg of [-1, 1]) { const e0 = sg < 0 ? -hw + 0.04 : hw - 0.24, e1 = e0 + 0.2;
      box(C, e0, e1, n - 0.3, n + 0.3, 0, 0.55, 'tyre', { tag: 'car.tyre' }); }
    // the lower body: sills to the belt line, wheel arches as the body's own dark under its edge
    box(C, -hw, hw, nNose + 0.08, nTail - 0.08, zs, zb, p, { tag: 'car.body' });
    box(C, -hw + 0.04, hw - 0.04, nNose, nNose + 0.08, zs + 0.06, zb - 0.06, p, { tag: 'car.nose' }); box(C, -hw + 0.04, hw - 0.04, nTail - 0.08, nTail, zs + 0.06, zb - 0.04, p, { tag: 'car.tail' });
    box(C, -hw - 0.02, hw + 0.02, nNose - 0.06, nNose + 0.06, zs + 0.06, zs + 0.24, 'galv', { tag: 'car.bumper' }); box(C, -hw - 0.02, hw + 0.02, nTail - 0.06, nTail + 0.06, zs + 0.06, zs + 0.24, 'galv', { tag: 'car.bumper' });
    box(C, -hw - 0.015, hw + 0.015, nNose + 0.3, nTail - 0.3, zs + 0.2, zs + 0.27, 'galv', { tag: 'car.rubStrip' });
    // lamps: square headlamps and a grille between them; taillamps across the tail
    for (const sg of [-1, 1]) { box(C, sg * hw - (sg > 0 ? 0.36 : -0.06), sg * hw - (sg > 0 ? 0.06 : -0.36), nNose - 0.02, nNose + 0.02, 0.5, 0.66, 'trimW', { tag: 'car.headlamp' });
      box(C, sg * hw - (sg > 0 ? 0.42 : -0.04), sg * hw - (sg > 0 ? 0.04 : -0.42), nTail - 0.02, nTail + 0.02, 0.5, 0.68, 'red', { tag: 'car.taillamp' }); }
    box(C, -0.44, 0.44, nNose - 0.02, nNose + 0.02, 0.48, 0.66, 'char', { tag: 'car.grille' });
    // the glasshouse: windscreen, roof, side glass and pillars, the back (a sedan's sloped rear screen and its trunk; a wagon's tailgate)
    const g = 'glass', hwg = hw - 0.08, Q = (e, n, z) => [e, n, z];
    F(C, [Q(-hwg, nWs0, zb), Q(hwg, nWs0, zb), Q(hwg, nWs1, zr), Q(-hwg, nWs1, zr)], g, { tag: 'car.windscreen' });
    F(C, [Q(-hwg, nWs1, zr), Q(hwg, nWs1, zr), Q(hwg, nRr1, zr), Q(-hwg, nRr1, zr)], p, { tag: 'car.roof' });
    F(C, [Q(hwg, nRr1, zr), Q(-hwg, nRr1, zr), Q(-hwg, nRr0 + (wag ? 0.06 : 0), zb), Q(hwg, nRr0 + (wag ? 0.06 : 0), zb)], g, { tag: 'car.rearScreen' });
    for (const sg of [-1, 1]) { const e = sg * hwg, A = Q(e, nWs0, zb), Bq = Q(e, nWs1, zr), Cq = Q(e, nRr1, zr), D = Q(e, nRr0 + (wag ? 0.06 : 0), zb), side = sg < 0 ? [A, D, Cq, Bq] : [A, Bq, Cq, D];
      F(C, side, g, { tag: 'car.sideGlass' }); const pz = (n) => zb + (zr - zb) * Math.max(0, Math.min(1, (n - nWs0) / (nWs1 - nWs0)));
      for (const n of wag ? [nWs1 + 1.0, nWs1 + 2.05] : [nWs1 + 1.05]) F(C, sg < 0 ? [Q(e, n - 0.06, zb), Q(e, n + 0.06, zb), Q(e, n + 0.06, zr), Q(e, n - 0.06, zr)] : [Q(e, n - 0.06, zb), Q(e, n - 0.06, zr), Q(e, n + 0.06, zr), Q(e, n + 0.06, zb)], p, { tag: 'car.pillar' });
      void pz; }
    if (!wag) box(C, -hw + 0.02, hw - 0.02, nRr0, nTail - 0.02, zb, zb + 0.06, p, { tag: 'car.trunk' });
    else for (const sg of [-1, 1]) box(C, sg * hw - (sg > 0 ? 0.01 : -0.01), sg * hw + (sg > 0 ? 0.01 : -0.01), nNose + 1.5, nTail - 0.35, zs + 0.3, zb - 0.1, 'woodgr', { tag: 'car.woodgrain' });   // no roof rails: at this size they break into a dashed line
    C.dims = { w: W, d: L, h: zr, floor: 0 }; };

  // ---- the street lamp, the fork's board, the farm gate ------------------------------------------------------------------------------
  /* a street lamp: a creosoted pole, an arm reaching out over the road in front of it (south, the show face: a row stands the lamp at the
     road's side and turns it to the road), a cobra head with its lens under it; the light in the sidecar, not painted lit. It is an older
     village street lamp, so its kind is high-pressure sodium, orange (the owner's ruling of 2026-12-05, round 6) */
  B.cmbStreetLamp = function (C) { const h = 7.4, za = 6.7, reach = 1.7;
    cyl(C, 0, 0, 0.14, 0, h, 8, 'pole', { tag: 'lamp.pole' });
    stick(C, [0, -0.14, za], [0, -reach, za + 0.32], 0.06, 'cobra', { tag: 'lamp.arm' }); stick(C, [0, -0.14, za - 0.45], [0, -0.7, za + 0.08], 0.04, 'cobra', { tag: 'lamp.arm' });
    box(C, -0.2, 0.2, -reach - 0.62, -reach + 0.02, za + 0.2, za + 0.4, 'cobra', { tag: 'lamp.head' }); box(C, -0.15, 0.15, -reach - 0.56, -reach - 0.12, za + 0.14, za + 0.2, 'cream', { tag: 'lamp.lens' });
    lamp(C, 0, -reach - 0.34, za + 0.14, '#ffd59a', 1.0, 9.5); kindLast(C, 'high-pressure sodium'); C.light = [0, r2(-reach - 0.34), r2(za + 0.14)]; C.dims = { w: 0.4, d: 2.4, h: r2(h) }; };

  /* the direction board at the fork: two posts and two green boards, one over the other, blank until the place names are given; their
     corners in the sidecar */
  B.cmbForkSign = function (C) { const w = 1.8, hw = w / 2, n = 0;
    for (const e of [-0.6, 0.6]) box(C, e - 0.05, e + 0.05, n, n + 0.1, 0, 2.2, 'galv', { tag: 'sign.post' });
    const waiting = 'the place names on it (owner to confirm)';
    // no goosenecks: a road's direction board is not lit
    board(C, 'upper', -hw, hw, n, 1.62, 2.12, { waiting, mat: 'signG', d: 0.04, goose: false }); board(C, 'lower', -hw, hw, n, 1.04, 1.54, { waiting, mat: 'signG', d: 0.04, goose: false });
    C.dims = { w, d: 0.2, h: 2.2, floor: 0 }; };

  /* a five-bar farm gate on two posts, 3.5 m: shut across the way along e, or open, swung back to the north from its west post */
  B.cmbFarmGate = function (C) { const o = C.s.o, W = 3.5, hw = W / 2, m = 'barn', open = !!o.open, gl = W - 0.3;
    for (const e of [-hw, hw]) box(C, e - 0.1, e + 0.1, -0.1, 0.1, 0, 1.5, 'deck', { tag: 'gate.post' });
    const P = (s, z) => open ? [-hw + 0.12, s, z] : [-hw + 0.12 + s, 0, z], bar = (s0, z0, s1, z1, t) => stick(C, P(s0, z0), P(s1, z1), t, m, { tag: 'gate.bar' });
    for (let k = 0; k < 5; k++) bar(0, 0.22 + k * 0.25, gl, 0.22 + k * 0.25, 0.05);
    bar(0.05, 0.15, 0.05, 1.3, 0.06); bar(gl, 0.15, gl, 1.3, 0.06); bar(0.1, 0.22, gl - 0.05, 1.22, 0.045); bar(gl * 0.5, 0.2, gl * 0.5, 1.26, 0.04);
    C.dims = { w: W, d: open ? gl : 0.2, h: 1.5, floor: 0 }; };

  /* a hedgerow on its low bank, one straight run of a row's line (o.pts, two points in the piece's frame): a turf bank o.d wide (2 m) and
     0.35 m high, hawthorn on it 1.1 m through, its top uneven a step each 1.6 m (1.45 to 1.85 m over the bank). o.cut0 / o.cut1, the
     unit normals the run's two ends are cut on (the mitre with the next run of the line; square when not given); o.open0 / o.open1: no end
     face there, the next run carries on */
  /* the run's geometry: its length, and corner(t, w), the point a fraction t along it and w across (left +), on the line between its two
     end cuts; the bake reads the same corners to find the open ends */
  function hedgeRun(o) { const A = o.pts[0], Bp = o.pts[1], L = Math.hypot(Bp[0] - A[0], Bp[1] - A[1]), d = [(Bp[0] - A[0]) / L, (Bp[1] - A[1]) / L], nr = [-d[1], d[0]];
    const cut = (c) => { if (!c) return [nr, 1]; const dot = c[0] * nr[0] + c[1] * nr[1]; return [c, 1 / Math.max(0.3, Math.abs(dot)) * Math.sign(dot || 1)]; };
    const [c0, s0] = cut(o.cut0), [c1, s1] = cut(o.cut1);
    return { L, hb: (o.d || 2) / 2, top: 0.35 + 1.85, corner: (t, w) => { const P = [A[0] + d[0] * L * t, A[1] + d[1] * L * t], ca = [c0[0] * s0 * (1 - t) + c1[0] * s1 * t, c0[1] * s0 * (1 - t) + c1[1] * s1 * t]; return [P[0] + ca[0] * w, P[1] + ca[1] * w]; } }; }
  B.cmbHedgerow = function (C) { const o = C.s.o, G = hedgeRun(o), L = G.L, corner = G.corner, hb = G.hb, hh = 0.55, zb = 0.35, k = Math.max(1, Math.round(L / 1.6));
    const Q = (p, z) => [p[0], p[1], z];
    /* a prism between t0 and t1 along the run, half width w, from z0 to z1: its two long sides, its top, and its ends where asked */
    const prism = (t0, t1, w, z0, z1, mat, tex, tag, e0, e1) => { const a0 = corner(t0, w), b0 = corner(t0, -w), a1 = corner(t1, w), b1 = corner(t1, -w), u0 = L * t0, u1 = L * t1, W = 2 * w;
      const o = (uv, t) => tex ? { tag: t || tag, tex, uv } : { tag: t || tag }, side = [[u0, z0], [u1, z0], [u1, z1], [u0, z1]], end = [[0, z0], [W, z0], [W, z1], [0, z1]];
      F(C, [Q(b0, z0), Q(b1, z0), Q(b1, z1), Q(b0, z1)], mat, o(side)); F(C, [Q(a1, z0), Q(a0, z0), Q(a0, z1), Q(a1, z1)], mat, o(side.slice().reverse()));
      F(C, [Q(b0, z1), Q(b1, z1), Q(a1, z1), Q(a0, z1)], mat, o([[u0, 0], [u1, 0], [u1, W], [u0, W]], tag + '.top'));
      if (e0) F(C, [Q(a0, z0), Q(b0, z0), Q(b0, z1), Q(a0, z1)], mat, o(end)); if (e1) F(C, [Q(b1, z0), Q(a1, z0), Q(a1, z1), Q(b1, z1)], mat, o(end)); };
    prism(0, 1, hb, 0, zb, 'turf', null, 'hedge.bank', !o.open0, !o.open1);
    const seed = o.seed || 1, hj = (j) => 1.45 + 0.4 * (((Math.sin((j + 1) * 12.9898 + seed * 78.233) * 43758.5453) % 1 + 1) % 1);
    for (let j = 0; j < k; j++) { const h = Math.round(hj(j) / 0.15) * 0.15, hp = j > 0 ? Math.round(hj(j - 1) / 0.15) * 0.15 : 0, hn = j + 1 < k ? Math.round(hj(j + 1) / 0.15) * 0.15 : 0;
      prism(j / k, (j + 1) / k, hh, zb, zb + h, 'leaf', null, 'hedge', j === 0 ? !o.open0 : hp < h, j + 1 === k ? !o.open1 : hn < h); }
    C.dims = { w: r2(2 * hb), d: r2(L), h: r2(zb + 1.85), floor: 0 }; };

  // ---- roads, lanes and drives ------------------------------------------------------------------------------------------------------------
  /* flat pieces on a 7 m module. Each surface a polygon set (convex pieces, counter-clockwise from above) laid at its own small height so
     the asphalt lies over its shoulders and a lane's gravel under a road's: asphalt 0.012, shoulders 0.006, lane and drive 0.003 */
  const M = 7, hM = M / 2, RD = { asphalt: { w: 5.8, edge: 7, mat: 'asphalt', z: 0.012, em: 'shoulder', ez: 0.006 }, lane: { w: 3.5, mat: 'gravelL', z: 0.003 }, drive: { w: 3, mat: 'gravelL', z: 0.003 } };
  const flatQ = (C, pts, mat, z, tag) => F(C, pts.map(p => [p[0], p[1], z]), mat, { tag });
  const rect = (C, e0, e1, n0, n1, mat, z, tag) => flatQ(C, [[e0, n0], [e1, n0], [e1, n1], [e0, n1]], mat, z, tag);
  /* a band along a centre line (points [e, n]), half width hw: each vertex offset along its mitred normal (the mean of its two segments'),
     so each segment is one convex quad and the joints close without a gap or anything past the band's edge. An open end is cut square
     to the line's own tangent there (line.t0, line.t1, an arc's), so a curve meets the cell's edge square, not on its last chord */
  function band(C, line, hw, mat, z, tag) { if (line.arc) return arcBand(C, line.arc, hw, mat, z, tag); const nrm = (a, b) => { const L = Math.hypot(b[0] - a[0], b[1] - a[1]); return [-(b[1] - a[1]) / L, (b[0] - a[0]) / L]; }, tn = (t) => [-t[1], t[0]];
    const pts = line.filter((p, i) => i === 0 || Math.hypot(p[0] - line[i - 1][0], p[1] - line[i - 1][1]) > 1e-6), last = pts.length - 1;
    const off = pts.map((p, i) => { const end = (i === 0 && line.t0) ? tn(line.t0) : (i === last && line.t1) ? tn(line.t1) : null, n0 = end || (i > 0 ? nrm(pts[i - 1], p) : null), n1 = end || (i < last ? nrm(p, pts[i + 1]) : null), a = n0 || n1, b = n1 || n0, m = [a[0] + b[0], a[1] + b[1]], lm = Math.hypot(m[0], m[1]) || 1, k = hw / Math.max(0.3, (m[0] * a[0] + m[1] * a[1]) / lm);
      return [m[0] / lm * k, m[1] / lm * k]; });
    for (let i = 0; i < last; i++) { const a = pts[i], b = pts[i + 1], oa = off[i], ob = off[i + 1];
      flatQ(C, [[a[0] - oa[0], a[1] - oa[1]], [b[0] - ob[0], b[1] - ob[1]], [b[0] + ob[0], b[1] + ob[1]], [a[0] + oa[0], a[1] + oa[1]]], mat, z, tag); } }
  /* a band round an arc, its two edges on their own circles (radius r - hw and r + hw) at each step, so the band leaves its ends exactly as a
     straight band of the same width does */
  function arcBand(C, A, hw, mat, z, tag) { const [ce, cn, r, a0, a1, k] = A, ri = Math.max(0, r - hw), ro = r + hw, P = (rr, a) => [ce + rr * Math.cos(a), cn + rr * Math.sin(a)];
    for (let i = 0; i < k; i++) { const t0 = a0 + (a1 - a0) * i / k, t1 = a0 + (a1 - a0) * (i + 1) / k, q = a1 > a0 ? [P(ro, t0), P(ro, t1), P(ri, t1), P(ri, t0)] : [P(ri, t0), P(ri, t1), P(ro, t1), P(ro, t0)];
      flatQ(C, q.filter((p, j) => Math.hypot(p[0] - q[(j + 3) % 4][0], p[1] - q[(j + 3) % 4][1]) > 1e-9), mat, z, tag); } }
  function disc(C, e, n, r, mat, z, tag, k) { k = k || 24; for (let i = 0; i < k; i++) { const a0 = 2 * Math.PI * i / k, a1 = 2 * Math.PI * (i + 1) / k; flatQ(C, [[e, n], [e + r * Math.cos(a0), n + r * Math.sin(a0)], [e + r * Math.cos(a1), n + r * Math.sin(a1)]], mat, z, tag); } }
  const arc = (ce, cn, r, a0, a1, k) => { const out = [], sg = Math.sign(a1 - a0), tan = (a) => [-sg * Math.sin(a), sg * Math.cos(a)]; for (let i = 0; i <= k; i++) { const a = a0 + (a1 - a0) * i / k; out.push([ce + r * Math.cos(a), cn + r * Math.sin(a)]); }
    out.t0 = tan(a0); out.t1 = tan(a1); out.arc = [ce, cn, r, a0, a1, k]; return out; };
  /* one surface's shape in the module: lines (centre lines through the cell), ends (rounded caps) */
  function shapeLines(shape) { switch (shape) {
    case 'straight': return { lines: [[[-hM, 0], [hM, 0]]] };                                   // along e, west edge to east edge
    case 'bend': return { lines: [arc(-hM, -hM, hM, 0, Math.PI / 2, 12)] };                       // the west edge round to the south edge
    case 'tee': return { lines: [[[-hM, 0], [hM, 0]], [[0, 0], [0, -hM]]] };                      // along e, a branch to the south
    case 'end': return { lines: [[[-hM, 0], [0, 0]]], cap: [0, 0] };                              // from the west edge, ending round in the middle
    default: throw new Error('cmbRoad: no shape ' + shape); } }
  B.cmbRoad = function (C) { const o = C.s.o, s = o.s || 'asphalt', S = RD[s], shape = o.shape || 'straight';
    const lay = (sh, hw, mat, z, tag) => { const L = shapeLines(sh); for (const ln of L.lines) band(C, ln, hw, mat, z, tag); if (L.cap) disc(C, L.cap[0], L.cap[1], hw, mat, z, tag);
      if (sh === 'tee') disc(C, 0, 0, hw, mat, z, tag); };
    if (shape === 'y') {
      /* the fork, three modules square: the through road along n (north to south through the middle column); the branch leaves it north-
         east at n 0.64, then turns east on a 10 m radius to leave the block's east edge in its top row (n 7), as the plan's junction has it */
      const turn = arc(10.5, -3, 10, 3 * Math.PI / 4, Math.PI / 2, 16), thru = [[0, -3 * hM], [0, 3 * hM]], lead = [[0, 0.64], turn[0]];
      for (const ln of [thru, lead, turn]) { band(C, ln, RD.asphalt.edge / 2, 'shoulder', RD.asphalt.ez, 'road.shoulder'); band(C, ln, RD.asphalt.w / 2, 'asphalt', RD.asphalt.z, 'road.asphalt'); }
      disc(C, 0, 0.64, RD.asphalt.edge / 2, 'shoulder', RD.asphalt.ez, 'road.shoulder'); disc(C, 0, 0.64, RD.asphalt.w / 2, 'asphalt', RD.asphalt.z, 'road.asphalt');
      C.dims = { w: 3 * M, d: 3 * M, h: 0.02, floor: 0 }; return; }
    if (shape === 'mouth') {   // a road along e, a gravel lane's mouth splayed through its south shoulder: the lane's own piece goes on south
      lay('straight', RD.asphalt.edge / 2, 'shoulder', RD.asphalt.ez, 'road.shoulder'); lay('straight', RD.asphalt.w / 2, 'asphalt', RD.asphalt.z, 'road.asphalt');
      const lw = RD.lane.w / 2, ea = RD.asphalt.w / 2; flatQ(C, [[-lw, -hM], [lw, -hM], [lw + 1.0, -ea], [-lw - 1.0, -ea]], 'gravelL', RD.asphalt.ez + 0.003, 'lane.gravel');
      C.dims = { w: M, d: M, h: 0.02, floor: 0 }; return; }
    if (S.edge) lay(shape, S.edge / 2, S.em, S.ez, 'road.shoulder');
    lay(shape, S.w / 2, S.mat, S.z, s === 'asphalt' ? 'road.asphalt' : s + '.gravel');
    C.dims = { w: M, d: M, h: 0.02, floor: 0 }; };

  Object.assign(K, {
    cmbHouse: { label: 'A village house', foot: [-6, 6, -4.5, 4.5] },
    cmbGarage: { label: 'A one-bay garage', foot: [-2.55, 2.55, -3.55, 3.55] },
    cmbCar: { label: 'A parked car', foot: [-0.9, 0.9, -2.45, 2.45] },
    cmbStreetLamp: { label: 'A street lamp on a wooden pole', foot: [-0.16, 0.16, -0.16, 0.16] },
    cmbForkSign: { label: 'The direction board at the fork', foot: [-0.9, 0.9, -0.05, 0.12] },
    cmbFarmGate: { label: 'A five-bar farm gate', foot: [-1.85, 1.85, -0.12, 0.12] },
    cmbRoad: { label: 'A piece of road', foot: [-hM, hM, -hM, hM] },
    cmbHedgerow: { label: 'A hedgerow on its bank', foot: [-1, 1, -1, 1] },
  });
  root.CmbHousesPieces = { revision: '1.0 (2026-12-05: Group E)', kinds: ['cmbHouse', 'cmbGarage', 'cmbCar', 'cmbStreetLamp', 'cmbForkSign', 'cmbFarmGate', 'cmbRoad', 'cmbHedgerow'],
    CMB_HOUSES, FLOOR, MODULE: M, RD, lib: { house, band, disc, arc, shapeLines, hedgeRun } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
