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
  const { F, cyl, lamp } = NS.lib, { kindLast } = MP.lib, { house } = HP.lib;
  const B = NS.B, K = NS.KINDS, FLOOR = HP.FLOOR, r2 = (v) => Math.round(v * 100) / 100;
  const FOUND = { mat: 'conc', tex: 'form' }, RF = (t, r, p, mat, o) => Object.assign({ t, r, p, ov: 0.35, mat, tex: 'cmbFlat', fascia: 'trimW' }, o || {});
  const clad = (mat, tex) => ({ mat, tex: tex || 'clap' });
  const base = (door, extra) => Object.assign({ frame: 'trimW', trim: 'trimW', door, lites: [2, 2], found: FOUND }, extra || {});

  /* the recipes: the front (the door to its road or yard) on the south face of the piece's frame; a row at another facing shows a side or
     the back, so every face has its windows */
  const CMB_VILLAGE = {
    store: { label: 'The general store and gas bar', storeys: 2, rec: () => base('green', {
      parts: [{ id: 'body', e0: -8, e1: 8, n0: -3, n1: 5, H: 5.6, up: 2.9, roof: RF('gable', 'e', 0.7, 'roofT', { ov: 0.4 }), side: clad('clapW'),
        S: { g: 'Q:2.2 Q:4.8 F:8 Q:11.2 Q:13.8', u: 'w:2.2 w:4.8 w:8 w:11.2 w:13.8' }, N: { g: 'w:3 D:6 w:10 w:13', u: 'w:3 w:6 w:10 w:13' },
        E: { g: 'w:2 w:6', u: 'w:2 w:6' }, W: { g: 'w:2 w:6', u: 'w:2 w:6' } }],
      porches: [{ e0: -8, e1: 8, n0: -5, n1: -3, z: 0, floor: 'deck', floorTex: 'cmbFlat', cols: { n: 6, mat: 'trimW' }, roof: { z0: 2.75, p: 0.3, mat: 'roofT', ov: 0.25 } }],
      chimneys: [{ e0: 4.6, e1: 5.4, n0: 2.6, n1: 3.4, z0: 6.4, z1: 9.4, mat: 'brick', tex: 'brick', capMat: 'conc', flue: true }],
      steps: [{ top: [0, -5, 0], dir: [0, -1], w: 3.0, mat: 'conc', tex: 'form' }, { top: [-2, 5, 0], dir: [0, 1], w: 1.1, mat: 'conc', tex: 'form' }],
      lights: [[-4, -4.85, 2.55], [4, -4.85, 2.55], [-2, 5.15, 2.3]],
      entry: { e: 0, n: -3, facing: 'S' } }) },
    hall: { label: 'The community hall', storeys: 1, rec: () => base('red', {
      parts: [{ id: 'body', e0: -10, e1: 10, n0: -5, n1: 5, H: 3.7, up: 9, roof: RF('gable', 'e', 0.65, 'roofT', { ov: 0.4 }), side: clad('clapW'),
        S: { g: 'T:1.8 T:4.2 T:6.6 F:10 T:13.4 T:15.8 T:18.2' }, N: { g: 'T:2 T:5 D:10 T:15 T:18' }, E: { g: 'T:2.5 T:5 T:7.5' }, W: { g: 'T:2.5 T:5 T:7.5' } },
        { id: 'entry', e0: -2, e1: 2, n0: -6.8, n1: -5, H: 3.0, up: 9, roof: RF('gable', 'n', 0.8, 'roofT', { ov: 0.25 }), side: clad('clapW'), skip: ['N'],
          S: { g: 'F:2' }, E: { g: 'v:0.9' }, W: { g: 'v:0.9' } }],
      chimneys: [{ e0: 6.6, e1: 7.4, n0: 3.0, n1: 3.8, z0: 4.8, z1: 7.4, mat: 'brick', tex: 'brick', capMat: 'conc', flue: true }],
      steps: [{ top: [0, -6.8, 0], dir: [0, -1], w: 2.4, mat: 'conc', tex: 'form' }, { top: [0, 5, 0], dir: [0, 1], w: 1.1, mat: 'conc', tex: 'form' }],
      lights: [[0, -6.95, 2.75], [0, 5.15, 2.3]],
      entry: { e: 0, n: -6.8, facing: 'S' } }) },
    church: { label: 'The white wooden church', storeys: 1, rec: () => base('red', {
      parts: [{ id: 'nave', e0: -4.5, e1: 4.5, n0: -6, n1: 9, H: 5.2, up: 2.55, roof: RF('gable', 'n', 1.0, 'roofT', { ov: 0.3 }), side: clad('clapW'),
        S: { g: 'T:1.4 T:7.6', u: 'T:1.4 T:7.6' }, N: { g: 'D:2.2 T:6.5', u: 'v:4.5' }, E: { g: 'T:2.5 T:6 T:9.5 T:13', u: 'T:2.5 T:6 T:9.5 T:13' }, W: { g: 'T:2.5 T:6 T:9.5 T:13', u: 'T:2.5 T:6 T:9.5 T:13' } },
        { id: 'tower', e0: -1.6, e1: 1.6, n0: -8.6, n1: -5.4, H: 9.4, up: 5.2, roof: RF('flat', null, 0, 'roofT', { ov: 0.12 }), side: clad('clapW'), skip: ['N'],
          S: { g: 'D:1.6', u: 'v:1.6' }, E: { u: 'v:1.6' }, W: { u: 'v:1.6' } },
        { id: 'belfry', e0: -1.35, e1: 1.35, n0: -8.35, n1: -5.65, z0: 9.4, H: 11.8, up: 30, roof: RF('hip', null, 4.2, 'roofT', { ov: 0.15 }), side: clad('clapW'),
          S: { g: 'T:1.35' }, N: { g: 'T:1.35' }, E: { g: 'T:1.35' }, W: { g: 'T:1.35' } }],
      steps: [{ top: [0, -8.6, 0], dir: [0, -1], w: 1.8, mat: 'conc', tex: 'form' }, { top: [-2.3, 9, 0], dir: [0, 1], w: 1.1, mat: 'conc', tex: 'form' }],
      lights: [[0, -8.75, 2.5]],
      entry: { e: 0, n: -8.6, facing: 'S' } }) },
    farmhouse1: { label: 'The south farmhouse: two storeys of white clapboard under a gable, a porch at its door', storeys: 2, rec: () => base('red', {
      parts: [{ id: 'body', e0: -5.5, e1: 5.5, n0: -2.5, n1: 4, H: 5.4, up: 2.85, roof: RF('gable', 'e', 0.75, 'slateK'), side: clad('clapW'),
        S: { g: 'w:1.6 w:3.8 D:5.5 w:7.2 w:9.4', u: 'w:1.6 w:3.8 w:5.5 w:7.2 w:9.4' }, N: { g: 'w:2 D:4.5 w:8', u: 'w:2 w:5.5 w:9' },
        E: { g: 'w:1.6 w:4.8', u: 'w:1.6 w:4.8' }, W: { g: 'w:1.6 w:4.8', u: 'w:1.6 w:4.8' } }],
      porches: [{ e0: -3, e1: 3, n0: -4, n1: -2.5, z: 0, floor: 'deck', floorTex: 'cmbFlat', cols: { n: 4, mat: 'trimW' }, roof: { z0: 2.6, p: 0.3, mat: 'slateK', ov: 0.2 } }],
      chimneys: [{ e0: -0.45, e1: 0.45, n0: 0.4, n1: 1.2, z0: 7.0, z1: 9.0, mat: 'brick', tex: 'brick', capMat: 'conc', flue: true }],
      steps: [{ top: [0, -4, 0], dir: [0, -1], w: 1.6, mat: 'conc', tex: 'form' }, { top: [-1, 4, 0], dir: [0, 1], w: 1.1, mat: 'conc', tex: 'form' }],
      lights: [[0, -3.9, 2.35], [-1, 4.15, 2.2]],
      entry: { e: 0, n: -2.5, facing: 'S' } }) },
    farmhouse2: { label: 'The north farmhouse: two storeys of cedar shingle, a steep centre gable, a kitchen wing', storeys: 2, rec: () => base('green', {
      parts: [{ id: 'body', e0: -5.5, e1: 2.5, n0: -2.6, n1: 4, H: 5.3, up: 2.85, roof: RF('gable', 'e', 0.85, 'roofT'), side: clad('cedarN'),
          S: { g: 'w:1.4 . w:6.6', u: 'w:1.4 . w:6.6' }, N: { g: 'w:2 w:6', u: 'w:2 w:6' }, W: { g: 'w:2 w:5', u: 'w:2 w:5' }, E: { u: 'w:3.5' } },
        { id: 'gable', e0: -2.6, e1: 0.6, n0: -2.9, n1: -2.6, H: 5.3, up: 2.85, roof: RF('gable', 'n', 2.2, 'roofT', { ov: 0.2 }), side: clad('cedarN'), skip: ['N', 'E', 'W'], corners: false,
          S: { g: 'D:1.1', u: 'T:1.6' } },
        { id: 'wing', e0: 2.5, e1: 5.5, n0: -1.5, n1: 4, H: 2.7, up: 9, roof: RF('gable', 'n', 0.8, 'roofT', { ov: 0.3 }), side: clad('cedarN'), skip: ['W'],
          S: { g: 'w:1.5' }, E: { g: 'w:1.5 D:3.6' }, N: { g: 'w:1.5' } }],
      porches: [{ e0: -3.6, e1: 1.6, n0: -4, n1: -2.9, z: 0, floor: 'deck', floorTex: 'cmbFlat', cols: { n: 3, mat: 'trimW' }, roof: { z0: 2.5, p: 0.3, mat: 'roofT', ov: 0.2 } }],
      chimneys: [{ e0: -5.0, e1: -4.2, n0: 1.0, n1: 1.8, z0: 6.6, z1: 8.6, mat: 'brick', tex: 'brick', capMat: 'conc', flue: true }],
      steps: [{ top: [-1.5, -4, 0], dir: [0, -1], w: 1.4, mat: 'conc', tex: 'form' }, { top: [5.5, 0.6, 0], dir: [1, 0], w: 1.1, mat: 'conc', tex: 'form' }],
      lights: [[-0.6, -3.05, 2.3], [5.65, 0.6, 2.2]],
      entry: { e: -1.5, n: -2.9, facing: 'S' } }) },
    barn1: { label: 'The south farm’s gambrel barn: barn red vertical boards, three board doors', storeys: 2, dark: true, rec: () => base('trimW', { gdoor: { mat: 'clapR', tex: 'vboard', lites: false },
      parts: [{ id: 'body', e0: -13, e1: 13, n0: -6.5, n1: 6.5, H: 4.4, up: 9, roof: RF('gambrel', 'e', 2.1, 'roofT', { bk: 1.6, pu: 0.45, ov: 0.45 }), side: clad('clapR', 'vboard'),
        S: { g: 'w:2 g:6.5 w:10 g:13 w:16 g:19.5 w:24' }, N: { g: 'w:3 g:13 w:23' }, E: { g: 'w:3.5 D:6.5 w:9.5' }, W: { g: 'w:3.5 w:9.5' } }],
      entry: { e: 0, n: -6.5, facing: 'S' } }) },
    barn2: { label: 'The north farm’s barn under a steep gable, with a concrete stave silo', storeys: 2, dark: true, rec: () => base('trimW', { gdoor: { mat: 'cedarN', tex: 'vboard', lites: false },
      parts: [{ id: 'body', e0: -12, e1: 7.5, n0: -6, n1: 6, H: 4.6, up: 9, roof: RF('gable', 'e', 1.0, 'seamD', { ov: 0.45 }), side: clad('clapW', 'vboard'),
        S: { g: 'w:2.5 g:6.5 w:9.25 g:12 w:17' }, N: { g: 'w:3 g:9.75 w:16.5' }, W: { g: 'w:3 D:6 w:9' }, E: { g: 'w:3 w:9' } }],
      entry: { e: 0, n: -6, facing: 'S' } }) },
  };
  // the silo: a concrete stave cylinder on the barn's east end, its cone roof, a chute down its barn side
  const SILO = { e: 9.75, n: 0, r: 2.1, h: 12.5, cap: 2.0, k: 16 };
  function silo(C, fl) { const { e, n, r, h, cap, k } = SILO, z0 = -fl;
    cyl(C, e, n, r, z0, h, k, 'conc', { tag: 'silo.wall', noTop: true });
    for (let z = 2; z < h; z += 2.5) cyl(C, e, n, r + 0.04, z, z + 0.08, k, 'iron', { tag: 'silo.hoop', noTop: true });
    const ring = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; ring.push([e + Math.cos(a) * (r + 0.15), n + Math.sin(a) * (r + 0.15), h]); }
    const apex = [e, n, h + cap]; for (let i = 0; i < k; i++) F(C, [ring[i], ring[(i + 1) % k], apex], 'seamD', { tag: 'roof' });
    F(C, [[e - r - 0.35, n - 0.4, z0 + 0.5], [e - r - 0.35, n + 0.4, z0 + 0.5], [e - r - 0.35, n + 0.4, h - 0.4], [e - r - 0.35, n - 0.4, h - 0.4]], 'trimW', { tag: 'silo.chute' }); }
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
