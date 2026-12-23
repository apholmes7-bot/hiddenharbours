/* cmbVillagePieces.js: Cumberland's own village buildings and its two farms (round 11, the group the key-scene plan's question 13
   asked for): the store, the hall, the church, the two farmhouses and the two barns. Built for NmcStores' rasteriser the way the houses
   are (cmb-houses-kit/cmbHousesPieces.js): each a builder B.<kind>(C) laying faces in the piece's own frame (+e east, +n north, +z up from
   its ground point, the show face south), drawn at a row's facing by the same pass and the same fixed three-quarter camera (orthographic,
   40 degrees, looking north, 32 px = 1 m). No dither, no keyline.

   Every building is Nine Mile Creek's house builder (NmcCreekHouses' creekHouse) given a recipe here, through the houses kit's own call
   (CmbHousesPieces.lib.house: the roof slopes laid again in the resort's flat courses, the floor raised on its foundation). The silo is the
   stores' cylinder (NmcStores.lib.cyl) under a cone. Load after cmbHousesPieces.js. Kinds drawn here:
     cmbStore      the general store and gas bar, 16 x 10 m: two storeys under a gable, shop windows either side of double doors, a porch
                   across its front to Route 91; no name board (the plan gives it no name)
     cmbHall       the community hall, 20 x 10 m, one tall storey of white clapboard: tall windows, double doors under a gabled entry
     cmbChurch     the white wooden church, 9 x 17.6 m: the nave under a steep gable, two tiers of tall windows, the tower at the road end
                   with the door, a belfry and a spire
     cmbFarmhouse  a two-storey farmhouse { v }: v 1 the south farm's, white clapboard under a gable, a porch at its door; v 2 the north
                   farm's, cedar shingle with a steep centre gable and a kitchen wing
     cmbBarn       a barn { v }: v 1 the south farm's gambrel barn, 26 x 13 m, barn red vertical boards, three board doors and a
                   door for people; v 2 the north farm's barn under a steep gable, 19.5 x 12 m, with a concrete stave silo at its east end
   Every building is old and rustic (the owner's round 7: signs and lamps follow the building's age and look): warm incandescent lamps by
   the doors, and a sodium yard light on each barn. A barn is not lived in: its recipe says dark, and the bake gives it no night
   picture, so its windows stay unlit after dark (its door and yard lamps are still in its sidecar for the game to light). */
(function (root) {
  'use strict';
  const NS = root.NmcStores, MP = root.CmbMarinaPieces, HP = root.CmbHousesPieces;
  if (!NS || !MP || !HP) throw new Error('cmbVillagePieces.js: load nmcStores.js, the Cumberland kits and cmbHousesPieces.js first');
  const { box, stick, lamp } = NS.lib, { kindLast } = MP.lib, { house } = HP.lib;
  const B = NS.B, K = NS.KINDS, FLOOR = HP.FLOOR, r2 = (v) => Math.round(v * 100) / 100;
  const D = root.CmbDetails, clad = (mat, tex) => ({ mat, tex: tex || 'clap' }), RF = (t, r, p, mat, o) => Object.assign({ t, r, p, ov: 0.35, mat, tex: 'cmbFlat', fascia: 'trimW' }, o || {});
  const CONC = { mat: 'conc', tex: 'cmbConc' }, STONE = { mat: 'stoneW', tex: 'cmbStone' }, LAT = { skirt: 'lattice', skirtTex: 'cmbLattice', floor: 'deck', floorTex: 'boardsN' };
  const step = (top, dir, w, m) => ({ top, dir, w, mat: m === 's' ? 'stoneW' : m === 'w' ? 'deck' : 'conc', tex: m === 's' ? 'cmbStone' : m === 'w' ? 'boardsE' : 'cmbConc' });
  const chim = (e, n, z0, z1, x) => Object.assign({ e0: e - 0.42, e1: e + 0.42, n0: n - 0.4, n1: n + 0.4, z0, z1, mat: 'brick', tex: 'cmbBrick', capMat: 'conc', flue: true }, x || {});
  const base = (door, extra) => Object.assign({ frame: 'trimW', trim: 'trimW', door, lites: [2, 2], found: STONE }, extra || {});

  /* the recipes: the front (the door to its road or yard) on the south face of the piece's frame; a row at another facing shows a side or the back, so
     every face has its windows. The finish (cmb-finish/) dresses each: finish the roof, paint and glass; before the gables and dormers; extras the rest */
  const CMB_VILLAGE = {
    store: { label: 'The general store and gas bar', storeys: 2, rec: () => base('green', { frame: 'trimW', trim: 'trimG',
      finish: { seed: 101, age: 'tired', wear: 0.45, roof: 'cedar', patch: 3, win: { cur: ['cuY', 'cuG'], shop: true, half: 3, lamp: 0.5, dark: 0.2 }, winMode: (q) => q.z0 < 2.5 && q.o[0] ? { what: 'shop', room: 'B' } : null },
      parts: [{ id: 'body', e0: -8, e1: 8, n0: -3, n1: 5, H: 5.6, up: 2.9, roof: RF('gable', 'e', 0.7, 'roofT', { ov: 0.4, fascia: 'trimG' }), side: clad('wCream'),
        S: { g: 'Q:2.2 Q:4.8 F:8 Q:11.2 Q:13.8', u: 'w:2.2 w:4.8 w:8 w:11.2 w:13.8' }, N: { g: 'w:3 D:6 w:10 w:13', u: 'w:3 w:6 w:10 w:13' },
        E: { g: 'P:2.2 w:6', u: 'w:2 w:6' }, W: { g: 'w:2 w:6', u: 'w:2 w:6' } }],
      before: (C) => { for (const x of [4.6, 0, -4.6]) D.dormer(C, { e0: -8, e1: 8, n0: -3, n1: 5, H: 5.6, roof: RF('gable', 'e', 0.7, null, { fascia: 'trimG' }), side: clad('wCream') }, { side: 'S', x, in: 0.9, w: 1.6, h: 1.2 }); D.dormer(C, { e0: -8, e1: 8, n0: -3, n1: 5, H: 5.6, roof: RF('gable', 'e', 0.7, null, { fascia: 'trimG' }), side: clad('wCream') }, { side: 'N', x: 2.2, in: 1, w: 3.4, h: 1.15, t: 'shed', win: 2 }); },
      porches: [Object.assign({ e0: -8, e1: 8, n0: -5, n1: -3, z: 0, cols: { n: 6, mat: 'trimG' }, roof: { z0: 2.75, p: 0.3, mat: 'roofT', ov: 0.25, fascia: 'trimG' } }, LAT)],
      extras: (C) => { const M = D.frame('E', 8, 1); // a panel of old paint high on the gable, its words long gone; the hook they hoist flour by
        D.lbox(C, M, -2.0, 2.0, 0.01, 0.05, 6.05, 6.95, 'trimG', { tag: 'store.panel' }); D.lbox(C, M, -1.88, 1.88, 0.05, 0.06, 6.15, 6.85, 'wChalk', { tag: 'store.panel' }); D.lbox(C, M, -1.5, 0.4, 0.06, 0.066, 6.3, 6.68, 'wChalk', { tag: 'store.panel', b: -1 }); D.lbox(C, M, 0.8, 1.6, 0.06, 0.066, 6.3, 6.5, 'wChalk', { tag: 'store.panel', b: -1 });
        stick(C, [8, 1, 7.7], [9.0, 1, 7.7], 0.15, 'deck', { tag: 'store.beam' }); stick(C, [8.85, 1, 7.65], [8.85, 1, 7.1], 0.07, 'iron', { tag: 'store.hook' });
        D.iceBox(C, 6.6, -3.5, 0, 'S'); D.bench(C, 4.1, -3.35, 0, 'S', 1.7, 'barn'); D.barrel(C, 7.35, -4.35, 0, 'wood', 'prodY'); D.crate(C, 5.55, -4.4, 0, 0.6, 0.5, 0.42, 'lumber', 'prodO'); D.stove(C, -3.0, 2.6, 7.1, 9.2); D.ladder(C, [6.4, 5.25, 5.45], [6.4, 1.5, 8.1], 0.5); D.shutters(C, 'E', 8, -1, 0.9, 3.72, 5.18, 'trimG'); D.shutters(C, 'E', 8, 3, 0.9, 3.72, 5.18, 'trimG'); },
      chimneys: [chim(5, 3, 6.4, 9.6)], steps: [step([0, -5, 0], [0, -1], 3.0, 'w'), step([-2, 5, 0], [0, 1], 1.1)],
      lights: [[-4, -4.85, 2.55], [4, -4.85, 2.55], [-2, 5.15, 2.3]],
      entry: { e: 0, n: -3, facing: 'S' } }) },
    hall: { label: 'The community hall', storeys: 1, rec: () => base('red', { trim: 'trimG', lites: [2, 3],
      finish: { seed: 102, age: 'tired', wear: 0.5, roof: 'asphalt', roofMat: 'rfAsphG', patch: 3, patchMat: 'rfAsphK', win: { cur: ['cuG'], blind: 4, bare: 4, half: 0, plant: 0, lamp: 0, dark: 0.12 } },
      parts: [{ id: 'body', e0: -10, e1: 10, n0: -5, n1: 5, H: 3.7, up: 9, roof: RF('gable', 'e', 0.65, 'roofT', { ov: 0.4, fascia: 'trimG' }), side: clad('wChalk'),
        S: { g: 'T:1.8 T:4.2 T:6.6 F:10 T:13.4 T:15.6 D:18.4' }, N: { g: 'T:2 T:5 D:10 T:15 T:18' }, E: { g: 'T:2.5 T:5 T:7.5' }, W: { g: 'T:2.5 T:5 T:7.5' } },
        { id: 'entry', e0: -2, e1: 2, n0: -6.8, n1: -5, H: 3.0, up: 9, roof: RF('gable', 'n', 0.8, 'roofT', { ov: 0.25, fascia: 'trimG' }), side: clad('wChalk'), skip: ['N'],
          S: { g: 'F:2' }, E: { g: 'v:0.9' }, W: { g: 'v:0.9' } }],
      extras: (C) => { D.cupola(C, -3.2, 0, 6.95, 1.5, 1.25, { mat: 'trimG', roof: 'rfAsphG', vane: true }); D.vent(C, 3.4, -1.6, 6.0); D.vent(C, -7.2, -2.2, 5.6); D.ladder(C, [6.3, -5.2, 3.6], [6.3, -0.4, 6.72], 0.5); D.noticeBoard(C, 'S', -7.0, -5, 1.0, 1.15, 0.95);
        const M = D.frame('S', 0, -6.8); D.lbox(C, M, -1.1, 1.1, 0.02, 0.07, 2.62, 3.12, 'trimG', { tag: 'hall.blank' }); D.lbox(C, M, -1.02, 1.02, 0.07, 0.08, 2.69, 3.05, 'wChalk', { tag: 'hall.blank' }); D.bench(C, -4.6, -5.35, -0.45, 'S', 1.5, 'green');
        const H = D.frame('S', 8.4, -5); D.lbox(C, H, -0.75, 0.75, 0, 0.7, 2.42, 2.52, 'trimG', { tag: 'hall.hood' }); for (const x of [-0.65, 0.65]) stick(C, H(x, 0.05, 2.0), H(x, 0.6, 2.42), 0.08, 'trimG', { tag: 'hall.bracket' }); },
      chimneys: [chim(7.6, 3.2, 4.8, 7.7)],
      steps: [step([0, -6.8, 0], [0, -1], 2.4), step([0, 5, 0], [0, 1], 1.1), step([8.4, -5, 0], [0, -1], 1.3, 'w')],
      lights: [[0, -6.95, 2.75], [0, 5.15, 2.3]],
      entry: { e: 0, n: -6.8, facing: 'S' } }) },
    church: { label: 'The white wooden church', storeys: 1, rec: () => base('red', {
      finish: { seed: 103, age: 'kept', wear: 0.14, roof: 'slate', patch: 3, moss: 0.25, win: { stained: true, dark: 0.2 } },
      parts: [{ id: 'nave', e0: -4.5, e1: 4.5, n0: -6, n1: 9, H: 5.2, up: 2.55, roof: RF('gable', 'n', 1.0, 'roofT', { ov: 0.3 }), side: clad('clapW'),
        S: { g: 'T:1.4 T:7.6', u: 'T:1.4 T:7.6' }, N: { g: 'D:2.2 T:6.5', u: 'v:4.5' }, E: { g: 'T:2.5 T:6 T:9.5 T:13', u: 'T:2.5 T:6 T:9.5 T:13' }, W: { g: 'T:2.5 T:6 T:9.5 T:13', u: 'T:2.5 T:6 T:9.5 T:13' } },
        { id: 'tower', e0: -1.6, e1: 1.6, n0: -8.6, n1: -5.4, H: 9.4, up: 5.2, roof: RF('flat', null, 0, 'roofT', { ov: 0.12 }), side: clad('clapW'), skip: ['N'],
          S: { g: 'D:1.6', u: 'T:1.6' }, E: { u: 'v:1.6' }, W: { u: 'v:1.6' } },
        // the belfry stands open on its four posts, so the bell is seen; the spire over it
        { id: 'belfry', e0: -1.35, e1: 1.35, n0: -8.35, n1: -5.65, z0: 9.4, H: 12.9, up: 30, roof: RF('hip', null, 3.6, 'roofT', { ov: 0.06 }), side: clad('clapW'), skip: ['S', 'N', 'E', 'W'] }],
      before: (C) => { const P = { e0: -4.5, e1: 4.5, n0: -6, n1: 9, H: 5.2, roof: RF('gable', 'n', 1.0), side: clad('clapW') }; for (const [side, x] of [['W', 0.5], ['W', -4], ['E', -0.5], ['E', 4]]) D.dormer(C, P, { side, x, in: 1.6, w: 1.0, h: 0.75, p: 1.2, lites: [1, 1] }); },
      extras: (C) => { const zb = 9.7; for (const [e, n] of [[-1.24, -8.24], [1.24, -8.24], [-1.24, -5.76], [1.24, -5.76]]) box(C, e - 0.17, e + 0.17, n - 0.17, n + 0.17, zb, 12.66, 'trimW', { tag: 'belfry.post' });
        for (const [a, b] of [[[-1.24, -8.3], [1.24, -8.3]], [[-1.24, -5.7], [1.24, -5.7]], [[-1.3, -8.24], [-1.3, -5.76]], [[1.3, -8.24], [1.3, -5.76]]]) { stick(C, [...a, 12.6], [...b, 12.6], 0.24, 'trimW', { tag: 'belfry.head' }); stick(C, [...a, zb + 0.42], [...b, zb + 0.42], 0.12, 'trimW', { tag: 'belfry.rail' }); }
        for (const s of [-1, 1]) for (const n of [-8.32]) stick(C, [s * 1.15, n, 12.0], [s * 0.7, n, 12.48], 0.13, 'trimW', { tag: 'belfry.brace' }); D.bell(C, 0, -7.4, zb + 0.95, 0.68);
        stick(C, [0, -7, 17.6], [0, -7, 19.2], 0.09, 'bellM', { tag: 'spire.cross' }); stick(C, [-0.34, -7, 18.75], [0.34, -7, 18.75], 0.09, 'bellM', { tag: 'spire.cross' });
        const M = D.frame('S', 0, -8.6); D.lbox(C, M, -0.95, 0.95, 0, 0.75, 2.45, 2.55, 'trimW', { tag: 'church.hood' }); for (const x of [-0.8, 0.8]) stick(C, M(x, 0.04, 2.0), M(x, 0.6, 2.45), 0.09, 'trimW', { tag: 'church.bracket' }); },
      steps: [step([0, -8.6, 0], [0, -1], 1.8, 's'), step([-2.3, 9, 0], [0, 1], 1.1)],
      lights: [[0, -8.75, 2.5]],
      entry: { e: 0, n: -8.6, facing: 'S' } }) },
    farmhouse1: { label: 'The south farmhouse: two storeys of white clapboard under a gable, a porch at its door', storeys: 2, rec: () => base('red', { trim: 'trimO',
      finish: { seed: 104, age: 'old', wear: 0.6, sag: 0.14, roof: 'cedar', patch: 3, moss: 0.6, win: { cur: ['cuW', 'cuR'], drapes: 5, half: 4, lamp: 0.4 } },
      parts: [{ id: 'body', e0: -5.5, e1: 5.5, n0: -2.5, n1: 4, H: 5.4, up: 2.85, roof: RF('gable', 'e', 0.75, 'slateK', { fascia: 'trimO' }), side: clad('wChalk'),
        S: { g: 'w:1.6 w:3.8 D:5.5 w:7.2 w:9.4', u: 'w:1.6 w:3.8 w:5.5 w:7.2 w:9.4' }, N: { g: 'w:2 D:4.5 w:8', u: 'w:2 w:5.5 w:9' },
        E: { g: 'w:1.6 w:4.8', u: 'w:1.6 w:4.8' }, W: { u: 'w:1.6 w:4.8' } }],
      before: (C) => { D.bay(C, 'W', -5.5, 1.3, 2.5, { mat: 'trimO', z0: 0.35, z1: 2.4, d: 0.5 }); },
      extras: (C) => { D.stove(C, -3.2, 2.4, 6.3, 8.4); D.rocker(C, -2.1, -3.2, 0, 'S', 'barn'); D.flowerBox(C, 'W', -5.52, 2.4, 1.05, 3.62, 'trimO', ['red', 'leaf', 'red', 'leaf']); D.flowerBox(C, 'W', -5.52, -0.8, 1.05, 3.62, 'trimO', ['red', 'leaf', 'red', 'leaf']); D.ladder(C, [-1.5, -2.7, 5.3], [-1.5, 0.4, 7.6], 0.5); },
      porches: [Object.assign({ e0: -3, e1: 3, n0: -4, n1: -2.5, z: 0, cols: { n: 4, mat: 'trimO' }, roof: { z0: 2.6, p: 0.3, mat: 'slateK', ov: 0.2, fascia: 'trimO' } }, LAT)],
      chimneys: [chim(0.4, 0.8, 7.0, 9.3)], steps: [step([0, -4, 0], [0, -1], 1.6, 'w'), step([-1, 4, 0], [0, 1], 1.1)],
      lights: [[0, -3.9, 2.35], [-1, 4.15, 2.2]],
      entry: { e: 0, n: -2.5, facing: 'S' } }) },
    farmhouse2: { label: 'The north farmhouse: two storeys of cedar shingle, a steep centre gable, a kitchen wing', storeys: 2, rec: () => base('green', {
      finish: { seed: 105, age: 'tired', roof: 'seam', roofMat: 'rfSeamG', patch: 2, patchMat: 'rfSeamS', rust: 0.5, win: { cur: ['cuB', 'cuW'], blind: 3, lamp: 0.4 } },
      parts: [{ id: 'body', e0: -5.5, e1: 2.5, n0: -2.6, n1: 4, H: 5.3, up: 2.85, roof: RF('gable', 'e', 0.85, 'roofT'), side: clad('wBrown', 'shingle'),
          S: { g: 'w:1.4 . w:6.6', u: 'w:1.4 . w:6.6' }, N: { g: 'w:2 w:6', u: 'w:2 w:6' }, W: { g: 'w:2 w:5', u: 'w:2 w:5' }, E: { u: 'w:3.5' } },
        { id: 'gable', e0: -2.6, e1: 0.6, n0: -2.9, n1: -2.6, H: 5.3, up: 2.85, roof: RF('gable', 'n', 2.2, 'roofT', { ov: 0.2 }), side: clad('wBrown', 'shingle'), skip: ['N', 'E', 'W'], corners: false,
          S: { g: 'D:1.1', u: 'T:1.6' } },
        { id: 'wing', e0: 2.5, e1: 5.5, n0: -1.5, n1: 4, H: 2.7, up: 9, roof: RF('gable', 'n', 0.8, 'roofT', { ov: 0.3 }), side: clad('wBrown', 'shingle'), skip: ['W'],
          S: { g: 'w:1.5' }, E: { g: 'w:1.5 D:3.6' }, N: { g: 'w:1.5' } }],
      extras: (C) => { for (const n of [2, -1]) { D.shutters(C, 'W', -5.5, n, 0.9, 0.82, 2.28, 'trimW'); D.shutters(C, 'W', -5.5, n, 0.9, 3.68, 5.13, 'trimW'); } for (const e of [-5.2, 2.2]) { stick(C, [e, 0.7, 8.1], [e, 0.7, 9.2], 0.07, 'iron', { tag: 'roof.rod' }); box(C, e - 0.09, e + 0.09, 0.61, 0.79, 8.7, 8.88, 'aqua', { tag: 'roof.rod' }); } D.aerial(C, 0.9, 0.7, 8.1); },
      porches: [Object.assign({ e0: -3.6, e1: 1.6, n0: -4, n1: -2.9, z: 0, cols: { n: 3, mat: 'trimW' }, roof: { z0: 2.5, p: 0.3, mat: 'roofT', ov: 0.2 } }, LAT)],
      chimneys: [chim(-4.4, 1.6, 6.6, 9.0, { mat: 'stoneW', tex: 'cmbStone' })], steps: [step([-1.5, -4, 0], [0, -1], 1.4, 'w'), step([5.5, 0.6, 0], [1, 0], 1.1)],
      lights: [[-0.6, -3.05, 2.3], [5.65, 0.6, 2.2]],
      entry: { e: -1.5, n: -2.9, facing: 'S' } }) },
    // the south barn: a tall gambrel in old red, a hay gable over the big doors with its beam and block, and at the east end the low cow house in the same footprint
    barn1: { label: 'The south farm’s gambrel barn: barn red vertical boards, three board doors', storeys: 2, dark: true, rec: () => base('trimW', { trim: 'trimO', frame: 'trimO', found: STONE, gdoor: { mat: 'clapR', tex: 'plankV', lites: false },
      finish: { seed: 106, age: 'old', wear: 0.8, sag: 0.22, patch: 5, roof: (f, P) => P.every(p => p[0] > 7.5) ? { kind: 'cedar', mat: 'rfCedarD', patch: 2, sag: 0.08 } : { kind: 'tin' }, win: { bare: 1, drapes: 0, half: 0, blind: 0, plant: 0, lamp: 0, dark: 1 } },
      parts: [{ id: 'body', e0: -13, e1: 8.2, n0: -6.5, n1: 6.5, H: 4.9, up: 9, roof: RF('gambrel', 'e', 2.1, 'roofT', { bk: 1.7, pu: 0.5, ov: 0.45, fascia: 'trimO' }), side: clad('clapR', 'vboard'),
        S: { g: 'v:2 v:4 v:9.6 v:16.6' }, N: { g: 'w:3 g:13 w:19' }, E: {}, W: { g: 'w:3.5 w:9.5' } },
        { id: 'cowhouse', e0: 8.2, e1: 13, n0: -6.5, n1: 6.5, H: 3.1, up: 9, roof: RF('gable', 'e', 0.55, 'roofT', { ov: 0.35, fascia: 'trimO' }), side: clad('clapR', 'vboard'), skip: ['W'],
          S: { g: 'v:0.8 v:4' }, N: { g: 'w:2.4' }, E: { g: 'w:3.5 D:6.5 w:9.5' } }],
      before: (C) => D.crossGable(C, { e0: -13, e1: 8.2, n0: -6.5, n1: 6.5, H: 4.9, roof: RF('gambrel', 'e', 2.1, null, { bk: 1.7, pu: 0.5, fascia: 'trimO' }), side: clad('clapR', 'vboard') }, { side: 'S', x: 2.4, w: 5.4, H: 6.6, p: 0.85 }),
      extras: (C) => { D.barnDoor(C, 'S', 0, -6.5, 3.9, 3.6, { gap: 1.1, mat: 'clapR', brace: 'trimO' }); D.barnDoor(C, 'S', -6.5, -6.5, 2.6, 2.7, { mat: 'clapR', brace: 'trimO' }); D.barnDoor(C, 'S', 6.5, -6.5, 2.5, 2.7, { mat: 'clapR', brace: 'trimO' }); D.barnDoor(C, 'S', 10.6, -6.5, 1.5, 2.15, { mat: 'clapR', brace: 'trimO' });
        D.hayDoor(C, 'S', 0, -6.53, 5.05, 1.5, 1.75, { mat: 'clapR', hoist: true }); D.ramp(C, 'S', 0, -6.5, 4.6, 0, -0.14, 1.7); for (const e of [-9.4, -2.4, 4.6]) D.cowl(C, e, 0, 10.75, 1.15); D.vent(C, 11, 0, 6.6, 'rfTin'); D.ladder(C, [-11, -5.9, 6.3], [-11, -5.0, 8.1], 0.55); },
      entry: { e: 0, n: -6.5, facing: 'S' } }) },
    // the north barn: whitewashed boards under a steep standing-seam roof, red doors, its hay gable off the middle, the stave silo at its east end
    barn2: { label: 'The north farm’s barn under a steep gable, with a concrete stave silo', storeys: 2, dark: true, rec: () => base('trimW', { trim: 'trimR', frame: 'trimR', found: CONC, gdoor: { mat: 'barn', tex: 'plankV', lites: false },
      finish: { seed: 107, age: 'tired', wear: 0.75, sag: 0.1, roof: 'seam', patch: 6, patchMat: 'rfTin', rust: 1.4, win: { bare: 1, drapes: 0, half: 0, blind: 0, plant: 0, lamp: 0, dark: 1 } },
      parts: [{ id: 'body', e0: -12, e1: 7.5, n0: -6, n1: 6, H: 4.9, up: 9, roof: RF('gable', 'e', 0.95, 'seamD', { ov: 0.45, fascia: 'trimR' }), side: clad('wChalk', 'vboard'),
        S: { g: 'w:1.8 v:9.25 w:15.4 w:17.8' }, N: { g: 'w:3 g:9.75 w:16.5' }, W: { g: 'w:3 D:6 w:9' }, E: { g: 'w:3 w:9' } }],
      before: (C) => D.crossGable(C, { e0: -12, e1: 7.5, n0: -6, n1: 6, H: 4.9, roof: RF('gable', 'e', 0.95, null, { fascia: 'trimR' }), side: clad('wChalk', 'vboard') }, { side: 'S', x: -3.25, w: 5.0, H: 6.4, p: 1.1 }),
      extras: (C) => { D.barnDoor(C, 'S', -5.5, -6, 3.6, 3.5, { mat: 'barn', brace: 'trimW', x: true }); D.barnDoor(C, 'S', 0, -6, 2.7, 2.8, { gap: 0.9, mat: 'barn', brace: 'trimW', x: true }); D.hayDoor(C, 'S', -5.5, -6.03, 4.95, 1.4, 1.65, { mat: 'barn', brace: 'trimW', hoist: true }); D.ramp(C, 'S', -5.5, -6, 4.2, 0, -0.14, 1.6); D.cupola(C, 1.2, 0, 10.35, 1.7, 1.5, { mat: 'trimW', roof: 'rfSeamS', vane: true }); D.cowl(C, -8.6, 0, 10.45, 1.05); },
      entry: { e: 0, n: -6, facing: 'S' } }) },
  };
  // the silo: a concrete stave cylinder on the barn's east end, its cone roof, a chute down its barn side
  const SILO = { e: 9.75, n: 0, r: 2.1, h: 12.5, cap: 2.0, k: 16 };
  const silo = (C, fl) => D.silo(C, SILO, -fl);
  const YARD = { 1: [0, -6.8, 4.2], 2: [-2.75, -6.3, 4.4] };

  Object.assign(K, {
    cmbStore: { label: 'The general store and gas bar', foot: [-8, 8, -5, 5] },
    cmbHall: { label: 'The community hall', foot: [-10, 10, -6.8, 5] },
    cmbChurch: { label: 'The white wooden church', foot: [-4.5, 4.5, -8.6, 9] },
    cmbFarmhouse: { label: 'A two-storey farmhouse', foot: [-5.5, 5.5, -4, 4] },
    cmbBarn: { label: 'A barn', foot: [-13, 13, -6.5, 6.5] },
  });
  const door = (C, verb) => { C.st.length = 0; C.st.push({ id: 'frontDoor', verb: verb || 'enter', at: [C.door.e, C.door.n, C.door.z], stand: [C.door.e, r2(C.door.n - 1.3)] }); };
  B.cmbStore = function (C) { house(C, CMB_VILLAGE.store.rec(), FLOOR); door(C); };
  B.cmbHall = function (C) { house(C, CMB_VILLAGE.hall.rec(), FLOOR); door(C); };
  B.cmbChurch = function (C) { house(C, CMB_VILLAGE.church.rec(), FLOOR); door(C); };
  B.cmbFarmhouse = function (C) { house(C, CMB_VILLAGE['farmhouse' + (C.s.o.v || 1)].rec(), FLOOR); door(C); };
  B.cmbBarn = function (C) { const v = C.s.o.v || 1; house(C, CMB_VILLAGE['barn' + v].rec(), 0.15);
    if (v === 2) silo(C, 0.15);
    const y = YARD[v]; lamp(C, y[0], y[1], y[2], '#ff9a3c', 0.8, 9); kindLast(C, 'high-pressure sodium');   // the yard light over the doors
    door(C, 'enter'); };

  root.CmbVillagePieces = { revision: '1.0 (2026-12-05: round 11, the village and the farms)', kinds: ['cmbStore', 'cmbHall', 'cmbChurch', 'cmbFarmhouse', 'cmbBarn'],
    CMB_VILLAGE, SILO, YARD, FLOOR, lib: { silo } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
