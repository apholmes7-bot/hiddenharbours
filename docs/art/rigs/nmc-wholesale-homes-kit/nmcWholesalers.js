/* NINE MILE CREEK WHOLESALERS KIT (globalThis.NmcWholesalers), 1.0.0, 2026-12-03.
   The two wholesalers the owner ruled on 2026-11-16, as working waterfront sheds, each drawn to its greybox shell's
   footprint (NmcBuildingShells.BoatGearWholesaler, .FishingGearWholesaler) so the art swaps onto the shell without
   moving a collider:

     boatGearWholesaler     Boat Gear Wholesale (seller.nmc_boat_gear_wholesaler): 12 m along Water Street x 9 m deep.
                            A two-storey slate-blue board-and-batten shed, its eave wall to the street; a charcoal
                            standing-seam roof with the trade's tell on the ridge (a radar bar, VHF whips, a GPS
                            mushroom); the shop door (glazed, plain), a plain display window, a sliding loading door;
                            the lettered board between the storeys under two gooseneck lamps.
     fishingGearWholesaler  Fishing Gear Wholesale (seller.nmc_fishing_gear_wholesaler): 18 m x 14 m. A wide red-oxide
                            gable-front warehouse in vertical boards, a galvanised corrugated roof; a roll-up loading
                            door between bollards, the customer door under a tin canopy, buoys hung on the wall, a loft
                            door with a hoist beam in the gable; the lettered board across the gable under three
                            gooseneck lamps.

   Draw order: load the fish plant kit (weatherSky.js, coastalPass.js, nmcFishPlant.js), then lib/kitBase.js, then this
   file, then NmcWholesalers.install(NmcFishPlant). Every render goes through the plant kit's API.

   THE FRAME: the shells stand at facing 0 (model +y north, +x east). This kit's local frame is the plant kit's at dir 4:
   local X = -(shell x), local Y = -(shell y). The pivot is the shell's centre on the ground. The show face (local +Y)
   is the south wall, where both shells have their customer door.

   OPTIONS: o.text (the board's words; default the SellerDef's DisplayName, upper case), o.cutaway (roof lifted, walls
   cut at 1.1 m: the walk-in sprite: floors, partitions, door gaps and the built-in stock shelving; the retail fixtures
   and their goods are separate sprites, nmcShopGoods.js). Windows, the lamps and the board glow with o.lit. */
(function (root) {
  'use strict';
  const VERSION = '1.0.0';
  const CUT = 1.1;
  // shell (x, y) rect -> local [X0, X1, Y0, Y1]
  const S = (sx0, sx1, sy0, sy1) => [-sx1, -sx0, -sy1, -sy0];

  function install(NF) {
    const B = root.NmcWHBase; if (!B) throw new Error('NmcWholesalers needs lib/kitBase.js');
    const K = B.make(NF), { Fx, boxX, HINT, southQuad, floorQuad, windowS, doorS, signS, gooseneckS, roofEW, roofNS, southPoly, northPoly, xPoly, cutWallX, cutWallY, stick, cyl } = K;

    // =================================================================================================================
    //  BOAT GEAR WHOLESALE, 12 x 9 m, eaves 7 m (the shell's), the door on the south wall at its centre
    // =================================================================================================================
    const BG = { X0: -6, X1: 6, Y0: -4.5, Y1: 4.5, ZF: 0.15, ZE: 7.0, PITCH: 30, OV: 0.4, OG: 0.3,
      door: { x: 0, w: 1.0, h: 2.15 }, win: { x0: 1.15, x1: 4.85, z0: 0.85, z1: 2.65 }, load: { x0: -5.15, x1: -1.35, h: 3.0 },
      sign: { x0: -2.9, x1: 2.9, z0: 3.42, z1: 4.12 }, lamps: [-2.05, 2.05], lampZ: 4.92, lampReach: 0.55, lampShade: 4.66,
      upper: [4.35, 1.45, -1.45, -4.35], upZ: [5.3, 6.45] };
    BG.ZR = BG.ZE + BG.Y1 * Math.tan(BG.PITCH * Math.PI / 180);
    const BG_ZONES = [   // the shell's zones, local frame: [key, name, rect, floor ramp, texture]
      ['shopFloor', 'Shop floor', S(-6, 6, -4.5, 1.2), 'maple', 'strip'],
      ['stockRoom', 'Stock room', S(-6, 3.6, 1.2, 4.5), 'conc', 'slab'],
      ['staffWashroom', 'Staff washroom', S(3.6, 6, 1.2, 4.5), 'tile', 'tile'],
    ];

    const boatGear = {
      id: 'structure.nmc_boat_gear_wholesaler', name: 'Boat Gear Wholesale', defType: 'BuildingDef', scene: null,
      layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[BG.X0, BG.Y0], [BG.X1, BG.Y0], [BG.X1, BG.Y1], [BG.X0, BG.Y1]]],
      defaults: { text: 'BOAT GEAR WHOLESALE', cutaway: false },
      bake: { facings: [4], note: 'one facing: the building never turns' },
      build(o) {
        const out = [], words = [], lights = [], cut = !!o.cutaway, { X0, X1, Y0, Y1, ZF, ZE, ZR, OV, OG } = BG;
        const ezS = ZE - OV * Math.tan(BG.PITCH * Math.PI / 180);
        // ---- the foundation: poured concrete showing a hand's height (the floor sits one step above the walk)
        boxX(out, X0 - 0.04, X1 + 0.04, Y0 - 0.04, Y1 + 0.04, -0.25, ZF, 'conc', 'foundation', { noTop: true });
        if (!cut) {
          // ---- the walls: slate-blue board and batten, to the eaves; the gables east and west (edge on, drawn for the record)
          southQuad(out, Y1, X0, X1, ZF, ZE, 'slate', 0.1, 'wall.south', { tex: 'batten' });
          Fx(out, [[X0, Y0, ZF], [X1, Y0, ZF], [X1, Y0, ZE], [X0, Y0, ZE]], 'slate', -0.12, 'wall.north', { hint: HINT.N, tex: 'batten', uvMode: 'wall' });
          for (const [X, s] of [[X1, 1], [X0, -1]]) xPoly(out, X, s, [[Y0, ZF], [Y1, ZF], [Y1, ZE], [0, ZR], [Y0, ZE]], 'slate', s > 0 ? 0 : -0.1, 'wall.gable', 'batten');
          // white corner boards, a belt course between the storeys, a water table
          for (const x of [X0, X1]) boxX(out, x - 0.1, x + 0.1, Y1 - 0.1, Y1 + 0.08, ZF, ZE, 'trim', 'corner');
          boxX(out, X0, X1, Y1, Y1 + 0.06, 3.26, 3.36, 'trim', 'belt');
          boxX(out, X0, X1, Y1, Y1 + 0.06, ZF, ZF + 0.2, 'trim', 'water.table');
          // ---- the shop door (glazed, a plain pane), its concrete step
          doorS(out, Y1, BG.door.x, BG.door.w, ZF, BG.door.h, 'navy', 'trim', { glass: true });
          boxX(out, -0.85, 0.85, Y1, Y1 + 0.55, -0.02, ZF - 0.01, 'conc', 'step');
          // ---- the display window: one plain pane (no cross frame), deep trim, a sill
          windowS(out, Y1, BG.win.x0, BG.win.x1, BG.win.z0, BG.win.z1, 'display', 'trim');
          // ---- the loading door: a sliding door on an exposed track, vertical boards in white, a diagonal brace
          { const { x0, x1, h } = BG.load, z1 = ZF + h;
            southQuad(out, Y1 + 0.01, x0 - 0.12, x1 + 0.12, ZF, z1 + 0.12, 'trim', 0.1, 'loading.frame');
            southQuad(out, Y1 + 0.05, x0, x1, ZF + 0.02, z1, 'siding', 0.15, 'loading.leaf', { tex: 'vboard' });
            boxX(out, x0, x1, Y1 + 0.05, Y1 + 0.09, ZF + 0.25, ZF + 0.37, 'trim', 'loading.rail');
            boxX(out, x0, x1, Y1 + 0.05, Y1 + 0.09, z1 - 0.37, z1 - 0.25, 'trim', 'loading.rail');
            stick(out, [x1 - 0.2, Y1 + 0.08, ZF + 0.4], [x0 + 0.2, Y1 + 0.08, z1 - 0.4], 0.11, 'trim', 'loading.brace');
            boxX(out, x0 - 0.5, x1 + 0.15, Y1 + 0.02, Y1 + 0.12, z1 + 0.16, z1 + 0.26, 'iron', 'loading.track');
            for (const x of [x0 + 0.35, x1 - 0.35]) boxX(out, x - 0.06, x + 0.06, Y1 + 0.06, Y1 + 0.13, z1 + 0.02, z1 + 0.2, 'iron', 'loading.hanger');
            boxX(out, x1 - 0.5, x1 - 0.3, Y1 + 0.09, Y1 + 0.13, ZF + 1.0, ZF + 1.2, 'iron', 'loading.handle');
            // a steel kick plate on the walk, and two bumper posts
            for (const x of [x0 - 0.35, x1 + 0.35]) cyl(out, x, Y1 + 0.35, 0, 0.9, 0.09, 0.09, 8, 'lineY', 'bollard'); }
          // ---- the sign between the storeys, lettered by the bake; two gooseneck lamps over it
          signS(out, words, 'nmc_boat_gear_wholesaler', o.text, Y1 + 0.02, BG.sign.x0, BG.sign.x1, BG.sign.z0, BG.sign.z1, 'lineW', 'navy');
          for (const [k, x] of BG.lamps.entries()) lights.push(gooseneckS(out, x, Y1, BG.lampZ, BG.lampReach, BG.lampShade, 'lamp.sign' + k, 'railGreen', (BG.sign.z0 + BG.sign.z1) / 2));
          // ---- the upper storey: four plain windows (the office and the stock loft)
          for (const [k, x] of BG.upper.entries()) windowS(out, Y1, x - 0.5, x + 0.5, BG.upZ[0], BG.upZ[1], 'upper' + k, 'trim');
          // ---- the eaves: fascia and gutter along the south eave, one downpipe at the east corner
          boxX(out, X0 - OG, X1 + OG, Y1 + OV - 0.04, Y1 + OV + 0.01, ezS - 0.24, ezS - 0.03, 'trim', 'fascia');
          boxX(out, X0 - OG, X1 + OG, Y1 + OV, Y1 + OV + 0.13, ezS - 0.2, ezS - 0.07, 'galv', 'gutter');
          stick(out, [X0 + 0.25, Y1 + OV + 0.06, ezS - 0.2], [X0 + 0.25, Y1 + 0.1, ezS - 0.6], 0.09, 'galv', 'downpipe');
          stick(out, [X0 + 0.25, Y1 + 0.1, ezS - 0.6], [X0 + 0.25, Y1 + 0.1, 0.05], 0.09, 'galv', 'downpipe');
          // ---- the roof: charcoal standing seam, ridge east-west; the rake boards in white
          const T = Math.tan(BG.PITCH * Math.PI / 180), ezN = ZE - OV * T;
          roofEW(out, X0 - OG, X1 + OG, Y1 + OV, ezS, 0, ZR, Y0 - OV, ezN, 'cast', 'seam', 'roof');
          boxX(out, X0 - OG, X1 + OG, -0.12, 0.12, ZR - 0.06, ZR + 0.1, 'cast', 'ridge.cap');
          for (const x of [X0 - OG, X1 + OG]) { const s = x > 0 ? 1 : -1;
            const xo = x + s * 0.03; Fx(out, [[xo, Y1 + OV, ezS - 0.22], [xo, 0, ZR - 0.22], [xo, 0, ZR + 0.02], [xo, Y1 + OV, ezS + 0.02]], 'trim', 0, 'rake', { hint: [s, 0, 0] }); }
          // ---- the trade's tell on the ridge: an open-array radar on its pedestal, two VHF whips, a GPS mushroom, a stovepipe
          { const z = ZR + 0.1;
            boxX(out, 2.35, 2.75, -0.2, 0.2, z, z + 0.42, 'lineW', 'radar.pedestal');
            boxX(out, 1.7, 3.4, -0.08, 0.08, z + 0.46, z + 0.62, 'lineW', 'radar.array');
            for (const [x, h] of [[-1.6, 2.6], [-2.5, 2.1]]) { boxX(out, x - 0.06, x + 0.06, -0.06, 0.06, z, z + 0.22, 'iron', 'whip.mount'); stick(out, [x, 0, z + 0.2], [x, 0, z + h], 0.05, 'lineW', 'whip'); }
            cyl(out, -3.4, 0, z, z + 0.3, 0.04, 0.04, 6, 'iron', 'gps.pole'); cyl(out, -3.4, 0, z + 0.3, z + 0.42, 0.13, 0.11, 10, 'lineW', 'gps.dome');
            const zs = ZR - 1.6 * T; cyl(out, 4.4, -1.6, zs - 0.1, ZR + 0.7, 0.09, 0.09, 8, 'cast', 'stovepipe'); cyl(out, 4.4, -1.6, ZR + 0.7, ZR + 0.82, 0.16, 0.06, 8, 'cast', 'stovepipe.cap'); }
        } else {
          // ---- THE WALK-IN SPRITE: floors, the outer walls cut at 1.1 m with the doorways, the partitions, the stock room's shelving
          for (const [key, , r, mat, tex] of BG_ZONES) floorQuad(out, r[0], r[1], r[2], r[3], ZF + 0.01, mat, 'floor.' + key, tex);
          const zc = ZF + CUT, wt = 0.2;
          cutWallX(out, X0, X1, Y1 - wt, Y1, ZF, zc, 'slate', [[-0.55, 0.55], [BG.load.x0, BG.load.x1]]);   // south: the shop door, the loading door
          cutWallX(out, X0, X1, Y0, Y0 + wt, ZF, zc, 'slate', []);
          cutWallY(out, X1 - wt, X1, Y0, Y1, ZF, zc, 'slate', []); cutWallY(out, X0, X0 + wt, Y0, Y1, ZF, zc, 'slate', []);
          // the stock room's wall behind the counter with its doorway, the washroom's wall (shell blocks, local frame)
          const P = (r, g, along) => (along === 'x' ? cutWallX : cutWallY)(out, r[0], r[1], r[2], r[3], ZF, zc, 'trim', g || [], 'partition');
          P(S(-6, 6, 1.05, 1.35), [S(-0.1, 1.3, 0, 0).slice(0, 2)], 'x');
          P(S(3.45, 3.75, 1.35, 4.5), [S(0, 0, 2.8, 4.2).slice(2, 4)], 'y');
          // the stock room's steel shelving along the back wall, stocked with cartons; a pallet of cartons
          shelving(out, ...S(-5.7, -1.0, 3.6, 4.2), ZF, 2.2, 'galv', (x0, x1, y0, y1, z) => cartons(out, x0, x1, y0, y1, z, 0.34, z * 7.3));
          pallet(out, ...S(-5.0, -3.6, 1.8, 3.0), ZF); cartons(out, ...S(-4.95, -3.65, 1.85, 2.95), ZF + 0.14, 0.4, 3, 2);
        }
        const A = { door: [BG.door.x, Y1 + 1.2, 0], threshold: [BG.door.x, Y1, ZF], loading: [(BG.load.x0 + BG.load.x1) / 2, Y1 + 1.2, 0],
          lights: cut ? [] : lights.map(l => ({ id: l.id, at: l.at, kind: l.kind, fixture: l.fixture, colour: l.colour })), lamps: cut ? [] : lights.map(l => l.light), words: cut ? [] : words,
          note: 'local X = -(shell x), local Y = -(shell y); the pivot is the shell centre, world (-148.4, 235.9)' };
        return { faces: out, mats: K.M(out), anchors: A };
      },
      notes: 'Stand it at dir 4 on the shell centre, world (-148.4, 235.9). Show face: the south wall on the frontage walk. The board, its two gooseneck lamps and the windows glow at night (the night overlay). o.cutaway is the walk-in sprite: floors, cut walls and partitions, the stock room shelving; the counter, the demo case, the shelves and the goods are separate sprites.',
      extra() { return { programme: { source: 'NmcBuildingShells.BoatGearWholesaler (step 22)', floors: 1, zones: BG_ZONES.map(z => ({ key: z[0], name: z[1], local: { x: [z[2][0], z[2][1]], y: [z[2][2], z[2][3]] } })) },
        doors: [{ id: 'shop', wall: 'S', local: [0, BG.Y1, 0], width: BG.door.w, world: [-148.4, 235.9 - 4.5] }, { id: 'loading', wall: 'S', local: [(BG.load.x0 + BG.load.x1) / 2, BG.Y1, 0], width: BG.load.x1 - BG.load.x0, closed: true }] }; },
    };

    // =================================================================================================================
    //  FISHING GEAR WHOLESALE, 18 x 14 m, eaves 6 m (the shell's), the customer door 2 m east of centre on the south wall
    // =================================================================================================================
    const FG = { X0: -9, X1: 9, Y0: -7, Y1: 7, ZF: 0.2, ZE: 6.0, PITCH: 18, OV: 0.35, OG: 0.35,
      door: { x: -2, w: 1.0, h: 2.15 }, roll: { x0: 2.0, x1: 6.4, h: 3.8 }, wins: [[-4.1, -5.5], [-6.5, -7.9]], winZ: [1.1, 2.35],
      roofBias: -1,   // the galvanised roof one ramp step down from the plant's (owner, 12-05)
      sign: { x0: -3.7, x1: 3.7, z0: 4.62, z1: 5.32 }, lamps: [-2.65, 0, 2.65], lampZ: 6.08, lampReach: 0.55, lampShade: 5.82 };
    FG.ZR = FG.ZE + FG.X1 * Math.tan(FG.PITCH * Math.PI / 180);
    const FG_ZONES = [
      ['tradeFloor', 'Trade floor', S(-1, 9, -7, -0.5), 'conc', 'slab'],
      ['bulkDisplay', 'Bulk display', S(-9, -1, -7, -0.5), 'conc', 'slab'],
      ['warehouse', 'Warehouse', S(-9, 4.5, -0.5, 7), 'conc', 'slab'],
      ['staffRoom', 'Staff room', S(4.5, 9, -0.5, 3.5), 'lino', 'chequer'],
      ['staffWashroom', 'Staff washroom', S(4.5, 9, 3.5, 7), 'tile', 'tile'],
    ];
    const zGable = (x) => FG.ZE + (FG.X1 - Math.abs(x)) * Math.tan(FG.PITCH * Math.PI / 180);

    const fishingGear = {
      id: 'structure.nmc_fishing_gear_wholesaler', name: 'Fishing Gear Wholesale', defType: 'BuildingDef', scene: null,
      layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[FG.X0, FG.Y0], [FG.X1, FG.Y0], [FG.X1, FG.Y1], [FG.X0, FG.Y1]]],
      defaults: { text: 'FISHING GEAR WHOLESALE', cutaway: false },
      bake: { facings: [4], note: 'one facing: the building never turns' },
      build(o) {
        const out = [], words = [], lights = [], cut = !!o.cutaway, { X0, X1, Y0, Y1, ZF, ZE, ZR, OV, OG } = FG;
        const T = Math.tan(FG.PITCH * Math.PI / 180), ez = ZE - OG * T;
        boxX(out, X0 - 0.04, X1 + 0.04, Y0 - 0.04, Y1 + 0.04, -0.25, ZF, 'conc', 'foundation', { noTop: true });
        if (!cut) {
          // ---- the walls: red-oxide vertical boards; the south gable to the ridge; the north gable; the eave walls
          southPoly(out, Y1, [[X0, ZF], [X1, ZF], [X1, ZE - 0.06], [0, ZR - 0.06], [X0, ZE - 0.06]], 'red', 0.1, 'wall.south', 'vboard');   // 6 cm under the roof: no shared edge to fight over
          northPoly(out, Y0, [[X0, ZF], [X1, ZF], [X1, ZE], [0, ZR], [X0, ZE]], 'red', -0.12, 'wall.north', 'vboard');
          for (const [X, s] of [[X1, 1], [X0, -1]]) xPoly(out, X, s, [[Y0, ZF], [Y1, ZF], [Y1, ZE], [Y0, ZE]], 'red', s > 0 ? 0 : -0.1, 'wall.eave', 'vboard');
          // white corner boards and rake boards up the south gable
          for (const x of [X0, X1]) boxX(out, x - 0.11, x + 0.11, Y1 - 0.1, Y1 + 0.08, ZF, ZE, 'trim', 'corner');
          for (const s of [-1, 1]) { const xa = s * (X1 + OG), za = ez;
            Fx(out, [[xa, Y1 + OV + 0.01, za - 0.25], [0, Y1 + OV + 0.01, ZR - 0.25], [0, Y1 + OV + 0.01, ZR - 0.01], [xa, Y1 + OV + 0.01, za - 0.01]], 'trim', 0.1, 'rake', { hint: HINT.S }); }   // wholly under the roof's edge
          boxX(out, X0, X1, Y1, Y1 + 0.06, ZF, ZF + 0.22, 'trim', 'water.table');
          // ---- the customer door, glazed with a plain pane, under a tin canopy on two brackets; a step
          doorS(out, Y1, FG.door.x, FG.door.w, ZF, FG.door.h, 'railGreen', 'trim', { glass: true });
          boxX(out, FG.door.x - 0.85, FG.door.x + 0.85, Y1, Y1 + 0.6, -0.02, ZF - 0.01, 'conc', 'step');
          { const xa = FG.door.x - 1.0, xb = FG.door.x + 1.0, z0 = ZF + 2.62, z1 = ZF + 2.92;
            Fx(out, [[xa, Y1 + 1.05, z0], [xb, Y1 + 1.05, z0], [xb, Y1, z1], [xa, Y1, z1]], 'galv', 0.1, 'canopy', { hint: [0, 0.3, 1], tex: 'ribs' });
            boxX(out, xa, xb, Y1 + 1.0, Y1 + 1.07, z0 - 0.1, z0, 'trim', 'canopy.fascia');
            for (const x of [xa + 0.15, xb - 0.15]) stick(out, [x, Y1 + 0.02, z1 - 0.7], [x, Y1 + 0.95, z0 - 0.02], 0.06, 'iron', 'canopy.bracket'); }
          // ---- two plain windows east of the door (the trade floor)
          for (const [k, [xa, xb]] of FG.wins.entries()) windowS(out, Y1, xb, xa, FG.winZ[0], FG.winZ[1], 'trade' + k, 'trim');
          // ---- the roll-up loading door into the bulk display: steel slats in a frame, the hood, bollards either side
          { const { x0, x1, h } = FG.roll, z1 = ZF + h;
            southQuad(out, Y1 + 0.01, x0 - 0.16, x1 + 0.16, 0, z1 + 0.14, 'iron', 0.05, 'rollup.frame');
            southQuad(out, Y1 + 0.03, x0, x1, 0.02, z1, 'galv', 0.15, 'rollup.slats', { tex: 'slats' });
            boxX(out, x0 - 0.2, x1 + 0.2, Y1, Y1 + 0.32, z1 + 0.12, z1 + 0.52, 'galv', 'rollup.hood');
            boxX(out, x0 + 0.2, x1 - 0.2, Y1 + 0.03, Y1 + 0.07, 0.04, 0.16, 'cast', 'rollup.bottom');
            for (const x of [x0 - 0.45, x1 + 0.45]) { cyl(out, x, Y1 + 0.45, 0, 1.05, 0.11, 0.11, 8, 'lineY', 'bollard'); cyl(out, x, Y1 + 0.45, 1.05, 1.12, 0.11, 0.07, 8, 'lineY', 'bollard.cap'); }
            // the concrete apron the trucks back on to
            boxX(out, x0 - 0.9, x1 + 0.9, Y1, Y1 + 1.6, -0.03, 0.02, 'conc', 'apron', { tex: 'slab' }); }
          // ---- buoys hung on pegs on the wall west of the roll-up, on a rope: the trade at a glance
          { const pegs = [[7.25, 2.35, 'flagR'], [7.75, 2.05, 'orange'], [8.25, 2.4, 'flowerY'], [7.5, 1.35, 'lineW'], [8.05, 1.25, 'flagR'], [8.55, 1.6, 'orange']];
            boxX(out, 6.95, 8.85, Y1, Y1 + 0.05, 2.85, 2.95, 'wood', 'buoys.rail');
            for (const [x, z, m] of pegs) { stick(out, [x, Y1 + 0.12, 2.9], [x, Y1 + 0.12, z + 0.25], 0.03, 'rope', 'buoy.line');
              cyl(out, x, Y1 + 0.13, z - 0.2, z + 0.12, 0.12, 0.13, 8, m, 'buoy'); cyl(out, x, Y1 + 0.13, z + 0.12, z + 0.24, 0.13, 0.04, 8, m, 'buoy.top');
              stick(out, [x, Y1 + 0.13, z - 0.2], [x, Y1 + 0.13, z - 0.45], 0.035, 'wood', 'buoy.spindle'); } }
          // ---- the sign across the gable over the doors, lettered by the bake; three gooseneck lamps
          signS(out, words, 'nmc_fishing_gear_wholesaler', o.text, Y1 + 0.02, FG.sign.x0, FG.sign.x1, FG.sign.z0, FG.sign.z1, 'cream', 'red');
          for (const [k, x] of FG.lamps.entries()) lights.push(gooseneckS(out, x, Y1, FG.lampZ, FG.lampReach, FG.lampShade, 'lamp.sign' + k, 'railGreen', (FG.sign.z0 + FG.sign.z1) / 2));
          // ---- the loft door in the gable, the hoist beam over it, a louvred vent in the peak
          { const z0 = 6.55, z1 = 7.5;
            southQuad(out, Y1 + 0.01, -0.82, 0.82, z0 - 0.1, z1 + 0.1, 'trim', 0.1, 'loft.frame');
            southQuad(out, Y1 + 0.02, -0.7, 0.7, z0, z1, 'red', -0.05, 'loft.leaf', { tex: 'vboard' });
            boxX(out, -0.12, 0.12, Y1, Y1 + 1.15, z1 + 0.32, z1 + 0.52, 'wood', 'hoist.beam');
            boxX(out, -0.07, 0.07, Y1 + 0.92, Y1 + 1.06, z1 + 0.05, z1 + 0.32, 'iron', 'hoist.block');
            stick(out, [0, Y1 + 0.99, z1 + 0.05], [0, Y1 + 0.99, z1 - 0.35], 0.035, 'rope', 'hoist.whip');
            cyl(out, 0, Y1 + 0.99, z1 - 0.47, z1 - 0.35, 0.05, 0.05, 6, 'iron', 'hoist.hook');
            southQuad(out, Y1 + 0.02, -0.4, 0.4, 8.1, 8.42, 'trim', 0.1, 'vent', { tex: 'louvre' }); }
          // ---- the roof: galvanised corrugated sheet, ridge north-south; a ridge cap; a turbine ventilator; the fascia
          roofNS(out, Y0 - OV, Y1 + OV, X1 + OG, ez, 0, ZR, X0 - OG, ez, 'galv', 'ribs', 'roof', FG.roofBias);
          for (const s of [-1, 1]) Fx(out, [[0, Y0 - OV, ZR + 0.05], [0, Y1 + OV, ZR + 0.05], [s * 0.22, Y1 + OV, ZR + 0.05 - 0.22 * T], [s * 0.22, Y0 - OV, ZR + 0.05 - 0.22 * T]], 'galv', (s > 0 ? 0.1 : -0.1) + FG.roofBias, 'ridge.cap', { hint: [s * T, 0, 1] });   // a cap lying on the slopes, 5 cm proud
          cyl(out, 0, -2.5, ZR, ZR + 0.42, 0.18, 0.18, 10, 'galv', 'vent.stack'); cyl(out, 0, -2.5, ZR + 0.42, ZR + 0.8, 0.3, 0.22, 12, 'galv', 'vent.turbine', false);
          for (const x of [X0 - OG, X1 + OG]) boxX(out, x - 0.06, x + 0.06, Y0 - OV, Y1 + OV, ez - 0.2, ez, 'trim', 'fascia');
          // a stovepipe for the staff room's heater (north-east)
          { const x = -6.8, y = -2.0, zs = ZR - 6.8 * T; cyl(out, x, y, zs - 0.1, zs + 0.9, 0.08, 0.08, 8, 'cast', 'stovepipe'); cyl(out, x, y, zs + 0.9, zs + 1.0, 0.15, 0.05, 8, 'cast', 'stovepipe.cap'); }
        } else {
          for (const [key, , r, mat, tex] of FG_ZONES) floorQuad(out, r[0], r[1], r[2], r[3], ZF + 0.01, mat, 'floor.' + key, tex);
          const zc = ZF + CUT, wt = 0.2;
          cutWallX(out, X0, X1, Y1 - wt, Y1, ZF, zc, 'red', [[FG.door.x - 0.55, FG.door.x + 0.55], [FG.roll.x0, FG.roll.x1]]);
          cutWallX(out, X0, X1, Y0, Y0 + wt, ZF, zc, 'red', []);
          cutWallY(out, X1 - wt, X1, Y0, Y1, ZF, zc, 'red', []); cutWallY(out, X0, X0 + wt, Y0, Y1, ZF, zc, 'red', []);
          // the back wall with the warehouse doorway in line with the front door; the staff room's and the washroom's walls
          const W = (r) => boxX(out, r[0], r[1], r[2], r[3], ZF, zc, 'trim', 'partition');
          W(S(-9, 1.3, -0.65, -0.35)); W(S(2.7, 9, -0.65, -0.35));
          W(S(4.35, 4.65, -0.35, 0.6)); W(S(4.35, 4.65, 2.0, 7)); W(S(4.65, 6.5, 3.35, 3.65)); W(S(7.9, 9, 3.35, 3.65));
          // the warehouse: pallet racking (two bays of beams on uprights) stocked with pallets of cartons, coils and twine
          rack(out, ...S(-8.6, -7.4, 0.4, 6.6), ZF, 'y');
          rack(out, ...S(-6.5, 3.8, 5.6, 6.6), ZF, 'x');
          pallet(out, ...S(-4, -2.1, 1.5, 3.5), ZF); cartons(out, ...S(-3.95, -2.15, 1.55, 3.45), ZF + 0.14, 0.42, 3, 2);
          pallet(out, ...S(-1.9, 0, 1.5, 3.5), ZF); coilStack(out, ...S(-1.85, -0.05, 1.55, 3.45), ZF + 0.14);
        }
        const A = { door: [FG.door.x, Y1 + 1.2, 0], threshold: [FG.door.x, Y1, ZF], loading: [(FG.roll.x0 + FG.roll.x1) / 2, Y1 + 1.6, 0],
          lights: cut ? [] : lights.map(l => ({ id: l.id, at: l.at, kind: l.kind, fixture: l.fixture, colour: l.colour })), lamps: cut ? [] : lights.map(l => l.light), words: cut ? [] : words,
          note: 'local X = -(shell x), local Y = -(shell y); the pivot is the shell centre, world (-301, 125)' };
        return { faces: out, mats: K.M(out), anchors: A };
      },
      notes: 'Stand it at dir 4 on the shell centre, world (-301, 125). Show face: the south gable with the customer door (2 m east of centre) and the roll-up. The board, its three gooseneck lamps and the windows glow at night. o.cutaway is the walk-in sprite: floors, cut walls and partitions, the warehouse racking stocked; the counter, the shelves and the bulk goods are separate sprites.',
      extra() { return { programme: { source: 'NmcBuildingShells.FishingGearWholesaler (step 23)', floors: 1, zones: FG_ZONES.map(z => ({ key: z[0], name: z[1], local: { x: [z[2][0], z[2][1]], y: [z[2][2], z[2][3]] } })) },
        doors: [{ id: 'customer', wall: 'S', local: [FG.door.x, FG.Y1, 0], width: FG.door.w }, { id: 'rollup', wall: 'S', local: [(FG.roll.x0 + FG.roll.x1) / 2, FG.Y1, 0], width: FG.roll.x1 - FG.roll.x0, closed: true }] }; },
    };

    // ---- built-ins for the walk-in sprites -------------------------------------------------------------------------
    // steel shelving: uprights at the corners, n shelves; fill(x0, x1, y0, y1, z) stocks each shelf
    function shelving(out, x0, x1, y0, y1, z0, h, mat, fill) {
      for (const x of [x0, x1]) for (const y of [y0, y1]) boxX(out, x - 0.03, x + 0.03, y - 0.03, y + 0.03, z0, z0 + h, mat, 'shelving.post');
      const levels = [0.12, 0.62, 1.12, 1.62, 2.12].filter(z => z < h);
      for (const z of levels) { boxX(out, x0, x1, y0, y1, z0 + z, z0 + z + 0.03, mat, 'shelving.shelf'); if (fill && z + 0.4 < h) fill(x0 + 0.04, x1 - 0.04, y0 + 0.04, y1 - 0.04, z0 + z + 0.03); }
    }
    // cartons: a row of kraft boxes across [x0, x1], one or more deep, n high
    function cartons(out, x0, x1, y0, y1, z, size, seed, high) {
      const s = size || 0.34, nx = Math.max(1, Math.floor((x1 - x0) / s)), ny = Math.max(1, Math.floor((y1 - y0) / s)), hi = high || 1, sd = Math.floor(seed || 0);
      for (let k = 0; k < hi; k++) for (let i = 0; i < nx; i++) for (let j = 0; j < ny; j++) {
        if (B.hash2(i + sd, j * 7 + k * 31) % 9 === 0 && k === hi - 1) continue;
        const a = x0 + i * (x1 - x0) / nx, b = y0 + j * (y1 - y0) / ny, hz = s * 0.8;
        boxX(out, a + 0.01, a + (x1 - x0) / nx - 0.01, b + 0.01, b + (y1 - y0) / ny - 0.01, z + k * hz, z + (k + 1) * hz - 0.01, 'tan', 'carton', { topTex: 'card' }); }
    }
    function pallet(out, x0, x1, y0, y1, z) { boxX(out, x0, x1, y0, y1, z, z + 0.13, 'ptwood', 'pallet', { topTex: 'plank' }); }
    // coils of rope on a pallet: squat drums of manila, blue and yellow poly
    function coilStack(out, x0, x1, y0, y1, z) {
      const mats = ['rope', 'tote', 'flowerY', 'rope'], r = Math.min(x1 - x0, y1 - y0) / 4.2;
      let k = 0; for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) { const cx = x0 + (i + 0.5) * (x1 - x0) / 2, cy = y0 + (j + 0.5) * (y1 - y0) / 2;
        cyl(out, cx, cy, z, z + 0.32, r, r, 12, mats[k % 4], 'coil'); cyl(out, cx, cy, z + 0.32, z + 0.33, r * 0.45, r * 0.45, 10, 'chalk', 'coil.eye'); k++; }
    }
    // pallet racking along x or y: orange beams on blue uprights, two levels of pallets
    function rack(out, x0, x1, y0, y1, z0, along) {
      const L = along === 'x' ? x1 - x0 : y1 - y0, bays = Math.max(1, Math.round(L / 2.7)), H = [0.0, 1.55], top = 3.15;
      for (let b = 0; b <= bays; b++) { const t = b / bays;
        const p = along === 'x' ? [[x0 + t * (x1 - x0), y0 + 0.05], [x0 + t * (x1 - x0), y1 - 0.05]] : [[x0 + 0.05, y0 + t * (y1 - y0)], [x1 - 0.05, y0 + t * (y1 - y0)]];
        for (const [x, y] of p) boxX(out, x - 0.05, x + 0.05, y - 0.05, y + 0.05, z0, z0 + top, 'tote', 'rack.upright'); }
      for (const h of [1.45, 3.0]) { if (along === 'x') { boxX(out, x0, x1, y0, y0 + 0.08, z0 + h, z0 + h + 0.12, 'orange', 'rack.beam'); boxX(out, x0, x1, y1 - 0.08, y1, z0 + h, z0 + h + 0.12, 'orange', 'rack.beam'); }
        else { boxX(out, x0, x0 + 0.08, y0, y1, z0 + h, z0 + h + 0.12, 'orange', 'rack.beam'); boxX(out, x1 - 0.08, x1, y0, y1, z0 + h, z0 + h + 0.12, 'orange', 'rack.beam'); } }
      for (let b = 0; b < bays; b++) for (const h of H) { const za = z0 + (h ? 1.57 : 0.02);
        const r = along === 'x' ? [x0 + (b + 0.06) * L / bays, x0 + (b + 0.94) * L / bays, y0 + 0.08, y1 - 0.08] : [x0 + 0.08, x1 - 0.08, y0 + (b + 0.06) * L / bays, y0 + (b + 0.94) * L / bays];
        pallet(out, r[0], r[1], r[2], r[3], za);
        if ((b + (h ? 1 : 0)) % 3 === 2) coilStack(out, r[0] + 0.05, r[1] - 0.05, r[2] + 0.05, r[3] - 0.05, za + 0.13);
        else cartons(out, r[0] + 0.05, r[1] - 0.05, r[2] + 0.05, r[3] - 0.05, za + 0.13, 0.42, b * 5 + h * 3, 2); }
    }

    NF.PIECES.boatGearWholesaler = boatGear;
    NF.PIECES.fishingGearWholesaler = fishingGear;
    return ['boatGearWholesaler', 'fishingGearWholesaler'];
  }

  const API = { VERSION, CUT, install };
  root.NmcWholesalers = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
