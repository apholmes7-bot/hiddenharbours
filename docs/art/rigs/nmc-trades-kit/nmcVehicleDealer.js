/* NINE MILE CREEK VEHICLE DEALER KIT (globalThis.NmcVehicleDealer), 1.2.0, 2026-12-05 (1.0.0 2026-12-03).
   The car and truck dealer the owner ruled on 2026-11-15 (a key scene: where vehicles are bought and owned), drawn as
   a small-town lot of the 1980s and 1990s: a brick-and-bronze-glass showroom under a brown standing-seam mansard, a
   handover bay beside it, a paved lot with painted bays, a twin-pole backlit sign, a run of lot lamps with a bulb
   string and pennants, and three showroom pieces (the sales desk, the key board, the brochure rack).

   Drawn THROUGH the fish plant kit with the shared parts (tradeParts.js): load weatherSky.js, coastalPass.js,
   nmcFishPlant.js, tradeParts.js, then this file, then NmcVehicleDealer.install(NmcFishPlant, NmcTradeParts).

   Sizes come from docs/world/nmc-dealer-lot.md: the planning envelope is about 36 x 28 m, nine machines on display,
   a 6 m aisle, the seller by the office door, the sign at the road-facing entrance. Nothing here places a piece, and
   no coordinate is approved: the scene lane picks the spot.

   WORDS ARE DATA: the showroom's name board, the pole sign's two faces and its reader board are blank boards tagged
   'words.<id>'. The business has no name (the seller's keeper id is empty; do not infer a person from a shop name).
   LIGHTS: every lamp is listed in anchors().lights with its height, its kind and a colour (metal halide: a working lot).
   Each is meant to be a SceneLight with CastsShadows on (lighting-and-daynight.md 5.2). Nothing is painted lit.
   The pole sign is the one lit sign, a backlit box: anchors().litSigns, and a glow sheet the bake writes beside its day
   sheet. The lot string's bulbs are the game's: anchors().strings (two ends, a sag, a bulb count, a colour list).
   ERA: contemporary (the 12-05 era ruling). */
(function (root) {
  'use strict';
  const VERSION = '1.2.0';

  function install(NF, TP) {
    if (!NF || !NF.helpers || !TP) throw new Error('NmcVehicleDealer.install needs NmcFishPlant and NmcTradeParts');
    const P = TP.make(NF), { F, box, stick, cyl, FX, pY, pX, flat, boxX, goose, board, boardX, sag, wire } = P;

    // ---- the showroom. Local x = -(screen right): +x is the picture's LEFT at dir 4. Walls x [-8, 8], y [-5.5, 5.5].
    //      The handover bay is the screen-right third (x [-8, -3]); the showroom the rest.
    const SH = { X0: -8, X1: 8, Y0: -5.5, Y1: 5.5, XP: -3, ZF: 0.15, ZK: 0.62, ZG: 3.3, ZT: 3.52, ZB: 3.55, ZM: 4.75, ZR: 4.55, OUT: 0.62, CUT: 1.1,
      door: { x0: 1.55, x1: 3.45, h: 2.4 }, bay: { x0: -7.3, x1: -3.7, h: 3.35 }, sign: { x0: -1.7, x1: 6.7, z0: 3.68, z1: 4.58 } };

    const vehicleDealer = {
      id: 'structure.nmc_vehicle_dealer', name: 'The vehicle dealer (showroom and handover bay)', defType: 'SetPieceDef', scene: null,
      layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[SH.X0, SH.Y0], [SH.X1, SH.Y0], [SH.X1, SH.Y1], [SH.X0, SH.Y1]]],
      defaults: { cutaway: false, bayOpen: false },
      bake: { facings: [4], note: 'one facing, like the fish plant and the hall: the building never turns' },
      build(o) {
        const out = [], words = [], cut = !!o.cutaway, { X0, X1, Y0, Y1, XP, ZF, ZK, ZG, ZT, ZB, ZM, ZR, OUT, CUT } = SH;
        const top = (z) => cut ? Math.min(z, ZF + CUT) : z, D = SH.door, B = SH.bay, lights = [];
        // the slab, showing 0.15 m, and the walk along the showroom's front with the landing at the door
        box(out, X0 - 0.05, X1 + 0.05, Y0 - 0.05, Y1 + 0.05, 0, ZF, 'conc', 'slab');   // its top too: the 5 cm rim in front of the walls shows
        boxX(out, XP, X1 + 0.4, Y1, Y1 + 1.7, 0, 0.12, 'conc', 'walk', 'slab', 'slab');

        // ---- the handover bay (screen right): painted block walls, the overhead door
        const wallB = (v, b, tag) => FX(out, v, 'siding', b, tag, 'block', null, true);
        wallB([[XP, Y1, ZF], [X0, Y1, ZF], [X0, Y1, top(ZB)], [XP, Y1, top(ZB)]], 0.05, 'wall.bay.front');
        wallB([[X0, Y1, ZF], [X0, Y0, ZF], [X0, Y0, top(ZB)], [X0, Y1, top(ZB)]], -0.05, 'wall.bay.east');
        wallB([[X0, Y0, ZF], [X1, Y0, ZF], [X1, Y0, top(ZB)], [X0, Y0, top(ZB)]], -0.12, 'wall.back');
        const zDoor = o.bayOpen ? B.h : (cut ? 0 : B.h);
        if (!cut) {
          pY(out, Y1 + 0.02, 1, B.x0 - 0.12, B.x1 + 0.12, ZF, B.h + 0.14, 'brown', 0.05, 'bay.door.frame');
          if (o.bayOpen) pY(out, Y1 + 0.03, 1, B.x0, B.x1, ZF, B.h, 'chalk', 0, 'bay.door.dark');
          else pY(out, Y1 + 0.03, 1, B.x0, B.x1, ZF, zDoor, 'trim', 0.1, 'bay.door', 'slats');
          // the bay's wall pack, under the soffit: a SceneLight that casts shadows
          box(out, -5.7, -5.3, Y1, Y1 + 0.26, B.h + 0.2, B.h + 0.32, 'cast', 'lamp.bay.hood');
          box(out, -5.64, -5.36, Y1 + 0.04, Y1 + 0.22, B.h + 0.08, B.h + 0.2, 'lampW', 'lamp.bay.lens', { em: 'lamp' });
          lights.push(TP.lamp('light.dealer_bay', [-5.5, Y1 + 0.13, B.h + 0.12], 'wall pack over the handover bay door', 'halide'));
          // bollards either side of the bay door
          for (const x of [B.x0 - 0.45, B.x1 + 0.45]) { cyl(out, x, Y1 + 0.35, 0, 1.0, 0.11, 0.11, 8, 'lineY', 'bollard'); cyl(out, x, Y1 + 0.35, 1.0, 1.06, 0.11, 0.07, 8, 'lineY', 'bollard'); }
        }

        // ---- the showroom: a brick knee wall, bronze-framed plate glass on the front and the west (left) end
        for (const [a, c] of cut ? [[XP, D.x0 - 0.1], [D.x1 + 0.1, X1]] : [[XP, X1]]) boxX(out, a, c, Y1 - 0.2, Y1, ZF, ZK, 'brick', 'knee.front', 'brick', null, true);
        boxX(out, X1 - 0.2, X1, Y0, Y1, ZF, ZK, 'brick', 'knee.west', 'brick', null, true);
        const gz1 = top(ZG), mull = (x0, x1, y, s, tag) => { // a glazed run on y = const, mullions every ~1.9 m
          const n = Math.max(1, Math.round((x1 - x0) / 1.9)), w = (x1 - x0) / n;
          pY(out, y + s * 0.01, s, x0, x1, ZK, gz1, 'glass', 0.25, tag, null, 'win');
          for (let k = 0; k <= n; k++) { const x = x0 + k * w; box(out, x - 0.06, x + 0.06, Math.min(y, y + s * 0.1), Math.max(y, y + s * 0.1), ZK, gz1, 'bronze', tag + '.mullion'); }
          box(out, x0 - 0.06, x1 + 0.06, Math.min(y, y + s * 0.1), Math.max(y, y + s * 0.1), ZK, ZK + 0.08, 'bronze', tag + '.sill');
        };
        mull(XP, D.x0 - 0.1, Y1, 1, 'window.front.e'); mull(D.x1 + 0.1, X1, Y1, 1, 'window.front.w');
        // the west end (left), glazed too: seen edge on at this camera, drawn for the cutaway and the other facings
        { const n = 6, w = (Y1 - Y0) / n; pX(out, X1 + 0.01, 1, Y0, Y1, ZK, gz1, 'glass', 0.1, 'window.west', null, 'win');
          for (let k = 0; k <= n; k++) { const y = Y0 + k * w; box(out, X1, X1 + 0.1, y - 0.06, y + 0.06, ZK, gz1, 'bronze', 'window.west.mullion'); } }
        // the entry: two glass leaves in bronze frames, push bars, a transom (left open in the cutaway)
        if (!cut) P.frameY(out, D.x0, D.x1, ZF, ZG - 0.1, Y1, 0.1, 0.1, 'bronze', 'door.frame', false);   // jambs run up past the transom to the band
        if (!cut) {
          const xm = (D.x0 + D.x1) / 2;
          pY(out, Y1 + 0.1, 1, D.x0, D.x1, ZF, ZG, 'bronze', 0, 'door.leaves');   // the leaves' stiles and rails and the transom bar: the glass sits in front
          for (const [a, b] of [[D.x0, xm - 0.02], [xm + 0.02, D.x1]]) { pY(out, Y1 + 0.11, 1, a + 0.08, b - 0.08, ZF + 0.25, D.h - 0.08, 'glass', 0.25, 'door.glass', null, 'win'); box(out, a + 0.15, b - 0.15, Y1 + 0.1, Y1 + 0.16, 1.02, 1.08, 'chrome', 'door.bar'); }
          pY(out, Y1 + 0.11, 1, D.x0, D.x1, D.h + 0.1, ZG, 'glass', 0.25, 'door.transom', null, 'win');
          box(out, XP, X1, Y1, Y1 + 0.1, ZG, ZT, 'bronze', 'transom.band');
        }
        // the back wall's showroom stretch is the back wall above; the partition between showroom and bay
        if (!cut) FX(out, [[XP, Y0, ZF], [XP, Y1, ZF], [XP, Y1, ZB], [XP, Y0, ZB]], 'siding', 0, 'partition', 'block', null, true);

        // ---- the mansard: brown standing seam on all four sides, a soffit under it, the flat roof inside it
        if (!cut) {
          const xa = X0 - OUT, xb = X1 + OUT, ya = Y0 - OUT, yb = Y1 + OUT, xi = X0 - 0.1, xo = X1 + 0.1, yi = Y0 - 0.1, yo = Y1 + 0.1;
          FX(out, [[xb, yb, ZB], [xa, yb, ZB], [xi, yo, ZM], [xo, yo, ZM]], 'brown', 0.1, 'mansard.front', 'seam');
          FX(out, [[xa, ya, ZB], [xb, ya, ZB], [xo, yi, ZM], [xi, yi, ZM]], 'brown', -0.1, 'mansard.back', 'seam');
          FX(out, [[xb, ya, ZB], [xb, yb, ZB], [xo, yo, ZM], [xo, yi, ZM]], 'brown', -0.05, 'mansard.west', 'seam');
          FX(out, [[xa, yb, ZB], [xa, ya, ZB], [xi, yi, ZM], [xi, yo, ZM]], 'brown', 0, 'mansard.east', 'seam');
          flat(out, xa, xb, ya, yb, ZB - 0.01, 'brown', -0.3, 'soffit');
          box(out, xi, xo, yi, yo, ZR - 0.05, ZR, 'roofAsph', 'roof.flat', { noFront: true, noBack: true, noTop: true });
          FX(out, [[xi, yi, ZR], [xo, yi, ZR], [xo, yo, ZR], [xi, yo, ZR]], 'roofAsph', 0.1, 'roof.flat', 'roll');
          box(out, xi - 0.05, xo + 0.05, yo - 0.12, yo, ZM, ZM + 0.08, 'brown', 'mansard.cap'); box(out, xi - 0.05, xo + 0.05, yi, yi + 0.12, ZM, ZM + 0.08, 'brown', 'mansard.cap');
          // the rooftop unit and an exhaust over the bay
          box(out, 1.0, 3.0, -3.6, -2.2, ZR, ZR + 1.0, 'galv', 'roof.hvac'); cyl(out, 2.0, -2.9, ZR + 1.0, ZR + 1.04, 0.5, 0.5, 10, 'cast', 'roof.hvac.fan');
          cyl(out, -5.5, -2.0, ZR, ZR + 0.7, 0.22, 0.22, 10, 'galv', 'roof.vent'); cyl(out, -5.5, -2.0, ZR + 0.7, ZR + 0.82, 0.34, 0.12, 10, 'galv', 'roof.vent.cap');
          // downpipes at the four corners
          for (const [x, y] of [[X0 + 0.15, Y1 + 0.12], [X1 - 0.15, Y1 + 0.12]]) stick(out, [x, y, ZB], [x, y, 0.05], 0.1, 'brown', 'downpipe');
          // THE NAME BOARD sits ON the mansard over the glass, with three gooseneck lamps on the mansard's cap
          const S = SH.sign, ys = Y1 + OUT + 0.02;
          board(out, words, 'nmc_vehicle_dealer', S.x0, S.x1, ys, S.z0, S.z1, 1, 'trim', 'the showroom’s name board on the mansard; blank in pictures (the business has no name yet)');
          for (const [x, id] of [[S.x1 - 1.1, 'light.dealer_sign_w'], [(S.x0 + S.x1) / 2, 'light.dealer_sign_c'], [S.x0 + 1.1, 'light.dealer_sign_e']]) {
            const at = goose(out, x, yo, ZM + 0.02, 1, 1.05, 'sign.lamp'); lights.push(TP.lamp(id, at, 'gooseneck over the name board', 'halide')); }
        }

        // ---- the cutaway: the showroom's vinyl tile, the sales office's carpet, the bay's slab, the cut tops
        if (cut) {
          FX(out, [[XP, Y0, ZF + 0.01], [X1, Y0, ZF + 0.01], [X1, Y1, ZF + 0.01], [XP, Y1, ZF + 0.01]], 'lino', 0, 'floor.showroom', 'tile');
          FX(out, [[4.6, Y0, ZF + 0.015], [X1, Y0, ZF + 0.015], [X1, -1.6, ZF + 0.015], [4.6, -1.6, ZF + 0.015]], 'navy', 0, 'floor.office', null);
          FX(out, [[X0, Y0, ZF + 0.01], [XP, Y0, ZF + 0.01], [XP, Y1, ZF + 0.01], [X0, Y1, ZF + 0.01]], 'conc', 0, 'floor.bay', 'slab');
          // the bay's painted handover box, the partition with its door, the sales office's glass partition
          for (const [x0, x1, y0, y1] of [[-7.1, -3.9, -4.8, -4.7], [-7.1, -3.9, 4.6, 4.7], [-7.2, -7.1, -4.8, 4.7], [-3.9, -3.8, -4.8, 4.7]]) flat(out, x0, x1, y0, y1, ZF + 0.02, 'lineY', 0, 'bay.box');
          const wall = (x0, x1, y0, y1, mat, tag) => box(out, x0, x1, y0, y1, ZF, ZF + CUT, mat || 'siding', tag || 'partition');
          wall(XP - 0.1, XP + 0.1, Y0, -1.2); wall(XP - 0.1, XP + 0.1, 0.4, Y1);
          wall(4.5, 4.62, Y0, -1.54); wall(4.5, 5.5, -1.66, -1.54); wall(6.6, X1, -1.66, -1.54);
          const cz = ZF + CUT;
          for (const [x0, x1, y0, y1] of [[X0, X1, Y0, Y0 + 0.2], [X0, XP, Y1 - 0.2, Y1], [X0, X0 + 0.2, Y0, Y1], [XP, D.x0 - 0.1, Y1 - 0.2, Y1], [D.x1 + 0.1, X1, Y1 - 0.2, Y1], [X1 - 0.2, X1, Y0, Y1]])
            flat(out, x0, x1, y0, y1, cz, 'cast', 0, 'wall.cut');
        }

        const A = { door: [(D.x0 + D.x1) / 2, Y1 + 1.2, 0], threshold: [(D.x0 + D.x1) / 2, Y1, ZF], bayDoor: [(B.x0 + B.x1) / 2, Y1 + 1.5, 0],
          seller: [5.4, -3.2, ZF], handover: [(B.x0 + B.x1) / 2, 0, ZF], lights: cut ? [] : lights, words,
          note: 'local x = -(screen right): +x is the left of the picture at dir 4; +y the front (the road side); the pivot is the building’s centre on the ground' };
        return { faces: out, mats: P.mats(out), anchors: A };
      },
      notes: 'Stand it at dir 4 with its pivot on the building’s centre: the show face is the front (south) with the showroom’s glass and the handover bay door. The name board sits on the mansard with three gooseneck lamps. o.cutaway is the walk-in floor plan (vinyl tile, the sales office, the bay’s painted handover box); the desk, the key board and the brochure rack are their own pieces.',
      extra() { return { programme: { source: 'docs/world/nmc-dealer-lot.md (envelope 36 x 28 m)', floors: 1, grossM2: 176, zones: [
        { key: 'showroom', local: { x: [SH.XP, SH.X1], y: [SH.Y0, SH.Y1] }, m2: 121 }, { key: 'salesOffice', local: { x: [4.6, 8], y: [-5.5, -1.6] }, m2: 13.3 },
        { key: 'handoverBay', local: { x: [SH.X0, SH.XP], y: [SH.Y0, SH.Y1] }, m2: 55 }] },
        doors: [{ id: 'showroom', wall: 'front', local: [(SH.door.x0 + SH.door.x1) / 2, SH.Y1, 0], width: SH.door.x1 - SH.door.x0 },
          { id: 'handoverBay', wall: 'front', local: [(SH.bay.x0 + SH.bay.x1) / 2, SH.Y1, 0], width: SH.bay.x1 - SH.bay.x0, kind: 'overhead door, drive-through for a handover' }] }; },
    };

    // ---- the lot: asphalt, two rows of nine bays either side of a 6 m aisle, a curb on three sides, the road side open
    const LOT = { X0: -13.5, X1: 13.5, Y0: -8.6, Y1: 8.6, BW: 2.8, BD: 5.6, N: 9 };
    const dealerLot = {
      id: 'prop.nmc_dealer_lot', name: 'The dealer’s lot (painted bays)', defType: 'SetPieceDef', scene: null, layer: 'ground', walk: 'walkable', mount: 'ground',
      footprints: [], defaults: {}, bake: { facings: [4], note: 'ground paint: stands with the showroom at dir 4' },
      build() {
        const out = [], { X0, X1, Y0, Y1, BW, BD, N } = LOT, xs = -N * BW / 2;
        flat(out, X0, X1, Y0, Y1, 0.0, 'asphalt', 0, 'lot.asphalt');
        // patches and stains: a few rectangles a band darker (a lot this age has them)
        for (const [x0, x1, y0, y1] of [[-11.2, -9.6, 4.1, 5.5], [8.9, 9.7, -6.6, -5.1], [-4.1, -2.9, -7.4, -6.2], [0.4, 1.4, 5.2, 6.6]]) flat(out, x0, x1, y0, y1, 0.004, 'asphalt', -1, 'lot.patch');
        const line = (x0, x1, y0, y1) => flat(out, x0, x1, y0, y1, 0.012, 'lineW', 0, 'lot.line');
        for (const [ya, yb] of [[Y0 + 0.2, Y0 + 0.2 + BD], [Y1 - 0.2 - BD, Y1 - 0.2]]) for (let k = 0; k <= N; k++) { const x = xs + k * BW; line(x - 0.05, x + 0.05, ya, yb); }
        // the bays' ends toward the aisle, a stop bar at the road side, two flow arrows in the aisle
        for (const y of [Y0 + 0.2 + BD, Y1 - 0.2 - BD]) for (let k = 0; k < N; k++) { const x = xs + k * BW + BW / 2; line(x - 0.35, x + 0.35, y - 0.05, y + 0.05); }
        for (const [cx, s] of [[-6, 1], [6, -1]]) { line(cx - 1.4, cx + 1.4, -0.06, 0.06); FX(out, [[cx + s * 1.4, -0.35, 0.012], [cx + s * 2.1, 0, 0.012], [cx + s * 1.4, 0.35, 0.012]], 'lineW', 0, 'lot.arrow'); }
        // the curb: back and both ends; the front (road) edge is open
        box(out, X0, X1, Y0, Y0 + 0.2, 0, 0.15, 'conc', 'curb'); box(out, X0, X0 + 0.2, Y0, Y1, 0, 0.15, 'conc', 'curb'); box(out, X1 - 0.2, X1, Y0, Y1, 0, 0.15, 'conc', 'curb');
        const bays = []; for (const [row, yc] of [['back', Y0 + 0.2 + BD / 2], ['front', Y1 - 0.2 - BD / 2]]) for (let k = 0; k < N; k++) bays.push({ row, k, centre: [xs + k * BW + BW / 2, yc, 0], faces: row === 'front' ? 'road (+y)' : 'aisle (+y)' });
        return { faces: out, mats: P.mats(out), anchors: { bays, aisle: [0, 0, 0], roadEdge: [0, Y1, 0], note: 'eighteen bays 2.8 x 5.6 m; nine machines on display (nmc-dealer-lot.md), the rest staging or customers' } };
      },
      notes: 'Flat ground paint and a 0.15 m curb, laid under the vehicles; its open edge (+y) meets the road. Bay centres are in anchors().bays for the display slots.',
    };

    // ---- the pole sign: two steel poles, a lit cabinet with blank faces both ways, a reader board under it
    const dealerPoleSign = {
      id: 'prop.nmc_dealer_pole_sign', name: 'The dealer’s pole sign', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-1.75, -0.2], [-1.45, -0.2], [-1.45, 0.2], [-1.75, 0.2]], [[1.45, -0.2], [1.75, -0.2], [1.75, 0.2], [1.45, 0.2]]],
      defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [], words = [], lights = [];
        for (const x of [-1.6, 1.6]) { cyl(out, x, 0, 0, 0.3, 0.24, 0.24, 10, 'conc', 'footing'); cyl(out, x, 0, 0.3, 6.25, 0.1, 0.1, 10, 'trim', 'pole'); }
        // the cabinet: a backlit box, white plastic faces in a white cabinet with a red band top and bottom (the lot's colours).
        // The faces are blank: the game letters them, and lights them at night (litSigns, and the glow sheet the bake writes).
        box(out, -2.3, 2.3, -0.22, 0.22, 4.52, 6.13, 'trim', 'cabinet', { noTop: true });
        for (const [z0, z1] of [[4.5, 4.7], [5.95, 6.15]]) box(out, -2.32, 2.32, -0.235, 0.235, z0, z1, 'flagR', 'cabinet.band');
        board(out, words, 'nmc_vehicle_dealer_pole', -2.05, 2.05, 0.235, 4.78, 5.87, 1, 'trim', 'the pole sign’s road face (backlit)', 'lineW');
        board(out, words, 'nmc_vehicle_dealer_pole_back', -2.05, 2.05, -0.235, 4.78, 5.87, -1, 'trim', 'the pole sign’s other face (backlit)', 'lineW');
        // the reader board (changeable black letters on a backlit white panel: SALE, a price), both faces, in the cabinet's white
        box(out, -1.95, 1.95, -0.12, 0.12, 3.45, 4.2, 'trim', 'reader');
        board(out, words, 'nmc_vehicle_dealer_reader', -1.8, 1.8, 0.12, 3.55, 4.1, 1, 'trim', 'the reader board: changeable letters, the game’s to set (backlit)', 'lineW');
        board(out, words, 'nmc_vehicle_dealer_reader_back', -1.8, 1.8, -0.12, 3.55, 4.1, -1, 'trim', 'the reader board, other face (backlit)', 'lineW');
        const glow = '#fffbea', cast = TP.LAMP_KINDS.fluorescent.colour;   // a backlit box is tubes behind plastic: a white face, a green-white cast
        const litSigns = [
          { id: 'sign.nmc_dealer_pole', type: 'backlit box', faces: ['words.nmc_vehicle_dealer_pole', 'words.nmc_vehicle_dealer_pole_back'], glowColours: [glow],
            castLight: { colour: cast, radiusMetres: 6, strength: 0.6 }, on: 'night', note: 'blank until the business is named; the game letters the faces dark over the glow' },
          { id: 'sign.nmc_dealer_reader', type: 'backlit reader board', faces: ['words.nmc_vehicle_dealer_reader', 'words.nmc_vehicle_dealer_reader_back'], glowColours: [glow],
            castLight: { colour: cast, radiusMetres: 4, strength: 0.4 }, on: 'night', note: 'changeable black letters, the game’s to set' }];
        return { faces: out, mats: P.mats(out), anchors: { base: [0, 0, 0], top: [0, 0, 6.2], lights, words, litSigns } };
      },
      notes: 'At the road-facing entrance, its road face (+y) toward the approach. A backlit box sign and reader board: by day white plastic faces, at night the glow sheet (same cells and pivots) over them, with the cast light in anchors.litSigns. No lamps of its own.',
    };

    // ---- the lot lamps, as two pieces so a lot of any length is built from them (and no sheet carries 18 m of empty air):
    //      the POLE (a flood head each way, a hook each side for the strings) and the STRING (the bulbs and the pennants for one
    //      9 m span, pivot at the span's middle on the ground: place it halfway between two poles, turned to run pole to pole).
    const LAMP = { ZT: 6.6, SPAN: 9, HOOK_BULBS: 0.5, HOOK_PENNANTS: 1.3 };
    const dealerLotLight = {
      id: 'prop.nmc_dealer_lot_light', name: 'A lot lamp pole (two flood heads)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-0.2, -0.2], [0.2, -0.2], [0.2, 0.2], [-0.2, 0.2]]], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [], lights = [], ZT = LAMP.ZT;
        cyl(out, 0, 0, 0, 0.5, 0.2, 0.2, 10, 'conc', 'base'); cyl(out, 0, 0, 0.5, ZT, 0.085, 0.07, 8, 'galv', 'pole');
        box(out, -0.06, 0.06, -0.9, 0.9, ZT - 0.12, ZT - 0.02, 'galv', 'arm');
        for (const s of [1, -1]) { const y = 0.95 * s; box(out, -0.26, 0.26, y - 0.2, y + 0.2, ZT - 0.2, ZT - 0.02, 'galv', 'flood.head'); box(out, -0.2, 0.2, y - 0.15, y + 0.15, ZT - 0.24, ZT - 0.2, 'lampW', 'flood.lens', { em: 'lamp' });
          lights.push(TP.lamp('light.dealer_lot_' + (s > 0 ? 'f' : 'b'), [0, y, ZT - 0.22], 'flood head over the lot', 'halide')); }
        for (const s of [1, -1]) for (const dz of [LAMP.HOOK_BULBS, LAMP.HOOK_PENNANTS]) box(out, s > 0 ? 0.07 : -0.13, s > 0 ? 0.13 : -0.07, -0.025, 0.025, ZT - dz - 0.03, ZT - dz + 0.03, 'cast', 'hook');
        return { faces: out, mats: P.mats(out), anchors: { lights, hooks: [[0, 0, ZT - LAMP.HOOK_BULBS], [0, 0, ZT - LAMP.HOOK_PENNANTS]], note: 'the strings (prop.nmc_dealer_lot_string) hang from the two hooks, one each way' } };
      },
      notes: 'A 6.6 m lot lamp pole on a concrete base, a flood head each way. Stand poles 9 m apart along the aisle or the road edge, the heads across the lot; hang a string between each pair. Both heads are SceneLights that cast shadows.',
    };
    const dealerLotString = {
      id: 'prop.nmc_dealer_lot_string', name: 'A lot string (a bulb string and pennants, one 9 m span)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'none', mount: 'ground',
      footprints: [], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [], ZT = LAMP.ZT, H = LAMP.SPAN / 2, PEN = ['flagR', 'lineW', 'canvasB'];   // red, white, blue, as lots flew them
        // the bulb string's wire only: the game draws the bulbs and their light along it (anchors.strings)
        const bul = sag([-H, 0, ZT - LAMP.HOOK_BULBS], [H, 0, ZT - LAMP.HOOK_BULBS], 0.85, 14); wire(out, bul, 0.035, 'cast', 'bulbs.wire');
        const B = TP.LAMP_KINDS.incandescent, strings = [{ id: 'string.dealer_lot_bulbs', from: [-H, 0, ZT - LAMP.HOOK_BULBS], to: [H, 0, ZT - LAMP.HOOK_BULBS], sagMetres: 0.85,
          bulbs: 11, colours: [B.colour], kind: B.kind, on: 'night', note: 'clear bulbs, as car lots strung them; the colour list repeats along the string' }];
        const pen = sag([-H, 0, ZT - LAMP.HOOK_PENNANTS], [H, 0, ZT - LAMP.HOOK_PENNANTS], 1.0, 22); wire(out, pen, 0.03, 'cast', 'pennant.line');
        for (let j = 0; j + 1 < pen.length; j++) { const a = pen[j], b = pen[j + 1], m = [(a[0] + b[0]) / 2, 0, (a[2] + b[2]) / 2 - 0.42];
          F(out, [[a[0] + 0.03, 0, a[2]], [b[0] - 0.03, 0, b[2]], m], PEN[j % 3], 0.1, 'pennant'); }
        return { faces: out, mats: P.mats(out), anchors: { ends: [[-H, 0, 0], [H, 0, 0]], strings, note: 'its ends are two lot lamp poles’ feet; the bulbs are the game’s, drawn along anchors.strings' } };
      },
      notes: 'The bulb string’s wire and the line of pennants for one 9 m span between two lot lamp poles. Pivot: the span’s middle on the ground. Overhead, so walk none. The bulbs are not drawn: the game draws them and their light from anchors.strings.',
    };

    // ---- the showroom's furniture
    const dealerSalesDesk = {
      id: 'prop.nmc_dealer_sales_desk', name: 'The sales desk (desk, terminal, three chairs)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'floor',
      footprints: [[[-0.85, -0.42], [0.85, -0.42], [0.85, 0.42], [-0.85, 0.42]]], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [];
        // the desk: a walnut top on two pedestals, a modesty panel toward the customer (+y)
        box(out, -0.82, 0.82, -0.4, 0.4, 0.71, 0.75, 'wood', 'desk.top');
        for (const x of [-0.6, 0.6]) box(out, x - 0.2, x + 0.2, -0.38, 0.36, 0, 0.71, 'wood', 'desk.pedestal');
        pY(out, 0.37, 1, -0.4, 0.4, 0.25, 0.7, 'wood', 0.1, 'desk.modesty', 'boards');
        for (const x of [-0.6, 0.6]) for (const z of [0.22, 0.46]) box(out, x - 0.06, x + 0.06, -0.39, -0.385, z, z + 0.02, 'bronze', 'desk.pull');
        // the terminal (a beige monitor and keyboard), the phone, a sales folder and a brochure, the name plate
        box(out, -0.42, 0.0, -0.36, 0.02, 0.75, 1.13, 'propane', 'terminal'); box(out, -0.36, -0.06, 0.02, 0.05, 0.8, 1.06, 'cast', 'terminal.bezel');
        box(out, -0.36, -0.06, -0.38, -0.36, 0.83, 1.06, 'tote', 'terminal.screen', { em: 'win' });
        box(out, -0.5, 0.05, -0.3, -0.12, 0.75, 0.78, 'propane', 'terminal.keys');
        box(out, 0.3, 0.52, -0.3, -0.12, 0.75, 0.82, 'cast', 'phone'); box(out, 0.1, 0.5, 0.0, 0.3, 0.75, 0.765, 'lineW', 'papers'); box(out, 0.55, 0.75, 0.05, 0.33, 0.75, 0.77, 'flagR', 'brochure');
        box(out, -0.2, 0.2, 0.3, 0.36, 0.75, 0.82, 'bronze', 'nameplate');
        // the salesman's swivel chair behind (-y), two customer chairs in front (+y): navy vinyl on chrome
        cyl(out, 0, -0.85, 0, 0.06, 0.3, 0.3, 5, 'cast', 'chair.base'); cyl(out, 0, -0.85, 0.06, 0.42, 0.03, 0.03, 6, 'chrome', 'chair.post');
        box(out, -0.25, 0.25, -1.08, -0.62, 0.42, 0.5, 'navy', 'chair.seat'); box(out, -0.24, 0.24, -1.12, -1.04, 0.5, 1.05, 'navy', 'chair.back');
        for (const x of [-0.42, 0.42]) { box(out, x - 0.23, x + 0.23, 0.72, 1.16, 0.42, 0.49, 'navy', 'guest.seat'); box(out, x - 0.22, x + 0.22, 1.12, 1.2, 0.49, 0.9, 'navy', 'guest.back');
          for (const dx of [-0.2, 0.2]) for (const y of [0.75, 1.15]) stick(out, [x + dx, y, 0], [x + dx, y, 0.42], 0.03, 'chrome', 'guest.leg'); }
        return { faces: out, mats: P.mats(out), anchors: { seller: [0, -0.85, 0], buyers: [[-0.42, 0.94, 0], [0.42, 0.94, 0]], note: 'the seller sits at -y facing +y; the buyers sit at +y' } };
      },
      notes: 'The sales desk in the showroom (or the sales office): the seller behind it at -y, two buyers’ chairs in front. The terminal’s screen glows with o.lit.',
    };

    const dealerKeyBoard = {
      id: 'prop.nmc_dealer_key_board', name: 'The key board (wall cabinet over a file cabinet)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'floor, back to a wall (-y)',
      footprints: [[[-0.4, -0.25], [0.4, -0.25], [0.4, 0.25], [-0.4, 0.25]]], defaults: { open: true }, bake: { facings: 'all' },
      build(o) {
        const out = [], TAG = ['lineY', 'flagR', 'tote', 'lineW', 'canvasG'];
        // the file cabinet under it (two drawers), the wall cabinet over it: a pegboard of hooks and tagged keys
        box(out, -0.38, 0.38, -0.25, 0.25, 0, 0.72, 'alum', 'file'); for (const z of [0.12, 0.42]) { pY(out, 0.255, 1, -0.33, 0.33, z, z + 0.26, 'alum', 0.1, 'file.drawer'); box(out, -0.08, 0.08, 0.255, 0.28, z + 0.18, z + 0.21, 'chrome', 'file.pull'); }
        box(out, -0.46, 0.46, -0.25, -0.13, 1.05, 2.0, 'wood', 'cabinet');
        pY(out, -0.125, 1, -0.4, 0.4, 1.11, 1.94, 'board', 0.05, 'cabinet.peg', 'peg');
        for (let r = 0; r < 5; r++) for (let c = 0; c < 7; c++) { const x = -0.33 + c * 0.11, z = 1.85 - r * 0.16; if (P.pick(r, c, 7) === 0) continue;
          stick(out, [x, -0.125, z], [x, -0.07, z], 0.02, 'chrome', 'hook'); box(out, x - 0.025, x + 0.025, -0.08, -0.06, z - 0.1, z - 0.02, TAG[P.pick(c, r, 5)], 'key.tag'); }
        // the glass door swung open toward +x, a bronze frame
        if (o.open) { const yb = -0.13, w = 0.9; box(out, 0.46, 0.49, yb, yb + w, 1.05, 2.0, 'bronze', 'cabinet.door'); pX(out, 0.495, 1, yb + 0.05, yb + w - 0.05, 1.1, 1.95, 'glass', 0.2, 'cabinet.door.glass'); }
        else pY(out, -0.12, 1, -0.44, 0.44, 1.07, 1.98, 'glass', 0.2, 'cabinet.door.glass');
        return { faces: out, mats: P.mats(out), anchors: { use: [0, 0.65, 0], note: 'stand at +y to take a key; the cabinet hangs on the wall behind (-y)' } };
      },
      notes: 'The key cabinet on the sales office wall, over a two-drawer file. Tags in five colours, no words. o.open swings the glass door.',
    };

    const dealerBrochureRack = {
      id: 'prop.nmc_dealer_brochure_rack', name: 'The brochure rack', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'floor',
      footprints: [[[-0.3, -0.2], [0.3, -0.2], [0.3, 0.2], [-0.3, 0.2]]], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [], COL = ['flagR', 'tote', 'lineY', 'canvasG', 'lineW', 'navy', 'orange'];
        box(out, -0.3, 0.3, -0.2, 0.2, 0, 0.06, 'cast', 'base');
        for (const x of [-0.27, 0.27]) stick(out, [x, -0.05, 0.06], [x, -0.12, 1.5], 0.04, 'chrome', 'upright');
        box(out, -0.3, 0.3, -0.16, -0.08, 0.06, 1.5, 'cast', 'back');
        for (let t = 0; t < 4; t++) { const z = 0.32 + t * 0.32, y0 = -0.06 + (3 - t) * 0.03;
          box(out, -0.28, 0.28, y0, y0 + 0.13, z - 0.02, z, 'chrome', 'pocket.floor'); box(out, -0.28, 0.28, y0 + 0.12, y0 + 0.14, z, z + 0.09, 'chrome', 'pocket.lip');
          for (let k = 0; k < 3; k++) { const x0 = -0.26 + k * 0.18, c = COL[P.pick(t, k, COL.length)];
            F(out, [[x0 + 0.15, y0 + 0.1, z], [x0, y0 + 0.1, z], [x0, y0 + 0.02, z + 0.26], [x0 + 0.15, y0 + 0.02, z + 0.26]], c, 0.15, 'brochure');
            F(out, [[x0 + 0.04, y0 + 0.094, z + 0.04], [x0 + 0.11, y0 + 0.094, z + 0.04], [x0 + 0.11, y0 + 0.04, z + 0.18], [x0 + 0.04, y0 + 0.04, z + 0.18]], 'lineW', 0.2, 'brochure.photo'); } }
        return { faces: out, mats: P.mats(out), anchors: { use: [0, 0.55, 0] } };
      },
      notes: 'A floor rack of brochures, four tiers, by the showroom door. Covers are colour blocks, no words.',
    };

    const pieces = { vehicleDealer, dealerLot, dealerPoleSign, dealerLotLight, dealerLotString, dealerSalesDesk, dealerKeyBoard, dealerBrochureRack };
    for (const k of Object.keys(pieces)) NF.PIECES[k] = pieces[k];
    return Object.keys(pieces);
  }

  const ERA = 'contemporary';   // a 1980s and 1990s car lot: halide floods and goosenecks, a backlit pole sign (the 12-05 era ruling)
  const API = { VERSION, ERA, install };
  root.NmcVehicleDealer = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
