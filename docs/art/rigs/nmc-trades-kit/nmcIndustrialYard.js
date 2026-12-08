/* NINE MILE CREEK INDUSTRIAL VEHICLE YARD KIT (globalThis.NmcIndustrialYard), 1.2.0, 2026-12-05 (1.0.0 2026-12-03).
   The industrial vehicle seller and repair shop the owner ruled on 2026-11-15 (forklifts, tractors, a tractor with forks
   and a bucket): a tan steel shed with two roll-up doors and an office end, its service bay with a pit (in the cutaway)
   and a two-post lift, parts racks, tyre stacks, a diesel tank in its bund, a chain-link fence run and gate, and the
   display machines the counter would sell: a counterbalance forklift, a compact tractor and a loader tractor (bucket or
   pallet forks).

   Drawn THROUGH the fish plant kit with the shared parts (tradeParts.js), as nmcVehicleDealer.js. Ids are
   'nmc_industrial_*', NOT 'nmc_yard_*': that prefix belongs to the boat yard (structure.nmc_yard_shed and its pieces).

   THE MACHINES ARE REFERENCE PICTURES ONLY (the 12-05 vehicle ruling): vehicles in the game are meshes from the vehicle
   rigs, driveable, and tractors and forklifts are built locally. The bake does not ship them as sprites: it writes a
   side, front and three-quarter reference picture of each to docs/art/proofs/nmc-trades/vehicles/ and a dimensions file
   per machine (each piece's 'reference' block: length, width, height, wheelbase, wheels, body style, era, paints, where it
   stands in the yard) to nmc-trades-kit/vehicles/. Sizes follow the charters' starting envelopes (charters/forklift.md,
   tractor.md).

   WORDS ARE DATA: the shed's wall sign and the tank's plate are blank boards tagged 'words.<id>'. LIGHTS: every lamp
   is in anchors().lights with its kind and a colour (high-pressure sodium); each is meant to be a SceneLight that casts
   shadows. No lit sign: the wall sign is a painted board under goosenecks. ERA: mid (the 12-05 era ruling). */
(function (root) {
  'use strict';
  const VERSION = '1.2.0';

  function install(NF, TP) {
    if (!NF || !NF.helpers || !TP) throw new Error('NmcIndustrialYard.install needs NmcFishPlant and NmcTradeParts');
    const P = TP.make(NF), { F, box, stick, cyl, FX, pY, pX, flat, boxX, wheelX, wheelY, goose, board, sag, wire, chainY, pick } = P;

    // ---- the steel shed. +x is the picture's LEFT at dir 4. Walls x [-10, 10], y [-7, 7]; ridge along x.
    const SD = { X0: -10, X1: 10, Y0: -7, Y1: 7, ZF: 0.15, ZW: 1.2, ZE: 6.0, ZR: 7.4, OV: 0.4, CUT: 1.1, XO: -5.5,
      doors: [{ id: 'bayA', x0: -4.7, x1: -0.3, h: 4.4 }, { id: 'bayB', x0: 0.7, x1: 5.1, h: 4.4 }], office: { x0: -6.6, x1: -5.7, h: 2.15 },
      pit: { x0: -3.2, x1: -1.8, y0: -5.4, y1: 3.8, d: 1.5 }, sign: { x0: -3.9, x1: 4.3, z0: 4.72, z1: 5.38 } };
    SD.SL = (SD.ZR - SD.ZE) / SD.Y1;

    const industrialShed = {
      id: 'structure.nmc_industrial_shed', name: 'The industrial vehicle shop (steel shed)', defType: 'SetPieceDef', scene: null,
      layer: 'raised', walk: 'solid', mount: 'ground', footprints: [[[SD.X0, SD.Y0], [SD.X1, SD.Y0], [SD.X1, SD.Y1], [SD.X0, SD.Y1]]],
      defaults: { cutaway: false, open: false }, bake: { facings: [4], note: 'one facing: the shed never turns' },
      build(o) {
        const out = [], words = [], lights = [], cut = !!o.cutaway, { X0, X1, Y0, Y1, ZF, ZW, ZE, ZR, OV, CUT, XO, SL } = SD;
        const top = (z) => cut ? Math.min(z, ZF + CUT) : z;
        box(out, X0 - 0.05, X1 + 0.05, Y0 - 0.05, Y1 + 0.05, 0, ZF, 'conc', 'slab', { noTop: cut });   // its top outside: the 5 cm rim in front of the walls shows (the cutaway's floors leave the pit open)
        // the apron in front of the two doors
        boxX(out, SD.doors[0].x0 - 0.6, SD.doors[1].x1 + 0.6, Y1, Y1 + 3.2, 0, 0.1, 'conc', 'apron', 'slab', 'slab');
        // ---- walls: tan corrugated steel over a brown wainscot, brown corner trim
        const wall = (v, b, tag, mat, tex) => FX(out, v, mat || 'board', b, tag, tex || 'sheet', null, true);
        // the front wall in the cutaway leaves its three openings open
        const holes = [SD.doors[0], SD.doors[1], SD.office].slice().sort((a, b) => a.x0 - b.x0), frontSegs = [];
        { let x = X0; for (const h of holes) { frontSegs.push([x, h.x0 - 0.14]); x = h.x1 + 0.14; } frontSegs.push([x, X1]); }
        if (cut) for (const [a, c] of frontSegs) wall([[c, Y1, ZF], [a, Y1, ZF], [a, Y1, top(ZW)], [c, Y1, top(ZW)]], 0.08, 'wainscot.front', 'brown');
        for (const [v, b, tg] of [[[[X1, Y1], [X0, Y1]], 0.08, 'front'], [[[X0, Y0], [X1, Y0]], -0.12, 'back'], [[[X0, Y1], [X0, Y0]], 0.0, 'east'], [[[X1, Y0], [X1, Y1]], -0.08, 'west']]) {
          const [a, c] = v; if (!(cut && tg === 'front')) wall([[a[0], a[1], ZF], [c[0], c[1], ZF], [c[0], c[1], top(ZW)], [a[0], a[1], top(ZW)]], b, 'wainscot.' + tg, 'brown');
          if (!cut) wall([[a[0], a[1], ZW], [c[0], c[1], ZW], [c[0], c[1], ZE], [a[0], a[1], ZE]], b, 'wall.' + tg); }
        if (!cut) {
          wall([[X0, Y1, ZE], [X0, Y0, ZE], [X0, 0, ZR]], 0, 'gable.east'); wall([[X1, Y0, ZE], [X1, Y1, ZE], [X1, 0, ZR]], -0.08, 'gable.west');
          for (const x of [X0, X1]) for (const y of [Y0, Y1]) box(out, x - 0.08, x + 0.08, y - 0.08, y + 0.08, ZF, ZE, 'brown', 'corner');
          for (const [a, c] of frontSegs) box(out, a - (a === X0 ? 0.06 : 0), c + (c === X1 ? 0.06 : 0), Y1, Y1 + 0.06, ZW - 0.05, ZW + 0.05, 'brown', 'wainscot.cap');   // not across the door openings
          // the gables' louvres (edge on at this camera)
          for (const x of [X0 - 0.02, X1 + 0.02]) FX(out, [[x, -0.8, ZE + 0.1], [x, 0.8, ZE + 0.1], [x, 0.8, ZE + 0.9], [x, -0.8, ZE + 0.9]], 'galv', 0, 'gable.louvre', 'louvre');
        }
        // ---- the front: two roll-up doors, the office window and door, the wall sign with its goosenecks, wall packs
        for (const d of SD.doors) {
          if (!cut) P.frameY(out, d.x0, d.x1, ZF, d.h, Y1, 0.14, 0.08, 'brown', 'door.' + d.id + '.frame', false);
          if (!cut) { const opn = o.open && d.id === 'bayB';
            if (opn) { pY(out, Y1 + 0.09, 1, d.x0, d.x1, ZF, d.h, 'chalk', 0, 'door.' + d.id + '.dark'); box(out, d.x0 - 0.1, d.x1 + 0.1, Y1 - 0.4, Y1 + 0.05, d.h - 0.05, d.h + 0.25, 'trim', 'door.' + d.id + '.coil'); }
            else { pY(out, Y1 + 0.09, 1, d.x0, d.x1, ZF, d.h, 'trim', 0.1, 'door.' + d.id, 'slats'); box(out, d.x0 + 0.2, d.x0 + 0.6, Y1 + 0.09, Y1 + 0.13, ZF + 0.35, ZF + 0.45, 'cast', 'door.' + d.id + '.handle'); }
            // a yellow bollard either side, the paint of the bay line on the apron
            for (const x of [d.x0 - 0.4, d.x1 + 0.4]) { cyl(out, x, Y1 + 0.35, 0, 1.0, 0.11, 0.11, 8, 'lineY', 'bollard'); cyl(out, x, Y1 + 0.35, 1.0, 1.06, 0.11, 0.07, 8, 'lineY', 'bollard'); }
            for (const x of [d.x0, d.x1]) flat(out, x - 0.05, x + 0.05, Y1 + 0.2, Y1 + 3.0, 0.112, 'lineY', 0, 'apron.line'); }
        }
        { const W = SD.office, xw0 = -9.0, xw1 = -7.2;
          if (!cut) P.frameY(out, xw0, xw1, 1.03, 2.27, Y1, 0.08, 0.08, 'alum', 'window.office.frame', true); else box(out, xw0 - 0.08, xw1 + 0.08, Y1, Y1 + 0.08, 0.95, 1.03, 'alum', 'window.office.sill');
          if (!cut) { pY(out, Y1 + 0.09, 1, xw0, xw1, 1.03, 2.27, 'glass', 0.25, 'window.office', null, 'win'); box(out, xw0, xw1, Y1 + 0.08, Y1 + 0.13, (1.03 + 2.27) / 2 - 0.02, (1.03 + 2.27) / 2 + 0.02, 'alum', 'window.office.rail'); }
          if (!cut) P.frameY(out, W.x0, W.x1, ZF, W.h, Y1, 0.08, 0.08, 'brown', 'door.office.frame', false);
          if (!cut) { pY(out, Y1 + 0.09, 1, W.x0, W.x1, ZF, W.h, 'navy', 0.05, 'door.office'); pY(out, Y1 + 0.095, 1, W.x0 + 0.25, W.x1 - 0.25, 1.4, 1.9, 'glass', 0.2, 'door.office.lite', null, 'win');
            box(out, W.x0 + 0.08, W.x0 + 0.16, Y1 + 0.09, Y1 + 0.14, 1.0, 1.06, 'chrome', 'door.office.knob');
            box(out, (W.x0 + W.x1) / 2 - 0.2, (W.x0 + W.x1) / 2 + 0.2, Y1, Y1 + 0.26, 2.55, 2.67, 'cast', 'lamp.office.hood');
            box(out, (W.x0 + W.x1) / 2 - 0.14, (W.x0 + W.x1) / 2 + 0.14, Y1 + 0.04, Y1 + 0.22, 2.43, 2.55, 'lampW', 'lamp.office.lens', { em: 'lamp' });
            lights.push(TP.lamp('light.industrial_office_door', [(W.x0 + W.x1) / 2, Y1 + 0.13, 2.47], 'wall pack over the office door', 'sodium'));
            box(out, W.x0 - 0.1, W.x1 + 0.1, Y1, Y1 + 1.0, 0, 0.12, 'conc', 'door.office.stoop'); } }
        if (!cut) {
          const S = SD.sign; board(out, words, 'nmc_industrial_yard', S.x0, S.x1, Y1, S.z0, S.z1, 1, 'boardRim', 'the shop’s wall sign over the doors; blank in pictures');
          for (const [x, id] of [[S.x1 - 1.0, 'light.industrial_sign_w'], [(S.x0 + S.x1) / 2, 'light.industrial_sign_c'], [S.x0 + 1.0, 'light.industrial_sign_e']]) {
            const at = goose(out, x, Y1, S.z1 + 0.12, 1, 0.72, 'sign.lamp'); lights.push(TP.lamp(id, at, 'gooseneck over the wall sign', 'sodium')); }
          // ---- the roof: galvanised standing seam, a ridge cap, two turbine vents, a gutter and two downpipes on the front
          const ez = ZE - OV * SL, xa = X0 - OV, xb = X1 + OV, ya = Y0 - OV, yb = Y1 + OV;
          const zc = ZR - 0.3 * SL;   // the ridge cap is the top 0.3 m of each slope, coplanar: no lip to throw a ragged shadow
          FX(out, [[xa, yb, ez], [xb, yb, ez], [xb, 0.3, zc], [xa, 0.3, zc]], 'galv', 0.05, 'roof.front', 'seam');
          FX(out, [[xb, ya, ez], [xa, ya, ez], [xa, -0.3, zc], [xb, -0.3, zc]], 'galv', -0.05, 'roof.back', 'seam');
          FX(out, [[xa, 0.3, zc], [xb, 0.3, zc], [xb, 0, ZR], [xa, 0, ZR]], 'galv', 0.25, 'ridge.cap');
          FX(out, [[xb, -0.3, zc], [xa, -0.3, zc], [xa, 0, ZR], [xb, 0, ZR]], 'galv', -0.2, 'ridge.cap');
          for (const x of [-5, 5]) { cyl(out, x, 0, ZR, ZR + 0.3, 0.12, 0.12, 8, 'galv', 'vent.neck'); cyl(out, x, 0, ZR + 0.3, ZR + 0.75, 0.3, 0.3, 10, 'galv', 'vent.turbine', false); cyl(out, x, 0, ZR + 0.75, ZR + 0.88, 0.3, 0.08, 10, 'galv', 'vent.cap'); }
          box(out, xa, xb, yb + 0.01, yb + 0.17, ez - 0.2, ez - 0.03, 'brown', 'gutter');   // wholly outside and under the roof's edge
          for (const x of [X0 + 0.2, X1 - 0.2]) { stick(out, [x, yb + 0.09, ez - 0.2], [x, Y1 + 0.1, ez - 0.5], 0.09, 'brown', 'downpipe'); stick(out, [x, Y1 + 0.1, ez - 0.5], [x, Y1 + 0.1, 0.05], 0.09, 'brown', 'downpipe'); }
        }
        // ---- the cutaway: the shop floor round the pit, the pit, the office and parts room, partitions, cut tops
        if (cut) {
          const T = SD.pit, zf = ZF + 0.01;
          for (const [x0, x1, y0, y1] of [[XO, X1, Y0, T.y0], [XO, X1, T.y1, Y1], [XO, T.x0, T.y0, T.y1], [T.x1, X1, T.y0, T.y1]]) FX(out, [[x0, y0, zf], [x1, y0, zf], [x1, y1, zf], [x0, y1, zf]], 'conc', 0, 'floor.shop', 'slab');
          FX(out, [[X0, 0, zf], [XO, 0, zf], [XO, Y1, zf], [X0, Y1, zf]], 'lino', 0, 'floor.office', 'tile');
          FX(out, [[X0, Y0, zf], [XO, Y0, zf], [XO, 0, zf], [X0, 0, zf]], 'conc', 0, 'floor.parts', 'slab');
          // the pit: 1.4 m wide, 9.2 m long, 1.5 m deep, its walls, steps at the back end, a yellow edge
          const zb = ZF - T.d;
          flat(out, T.x0, T.x1, T.y0, T.y1, zb, 'conc', -1, 'pit.floor');
          pY(out, T.y0, 1, T.x0, T.x1, zb, ZF, 'conc', -0.5, 'pit.wall'); pY(out, T.y1, -1, T.x0, T.x1, zb, ZF, 'conc', -1, 'pit.wall');
          pX(out, T.x0, 1, T.y0, T.y1, zb, ZF, 'conc', -0.5, 'pit.wall'); pX(out, T.x1, -1, T.y0, T.y1, zb, ZF, 'conc', -1, 'pit.wall');
          for (let k = 0; k < 4; k++) box(out, T.x0, T.x1, T.y0, T.y0 + 0.3 * (4 - k), zb, zb + 0.3 * (k + 1), 'conc', 'pit.step', { noBack: true });
          for (const [x0, x1, y0, y1] of [[T.x0 - 0.12, T.x1 + 0.12, T.y0 - 0.12, T.y0], [T.x0 - 0.12, T.x1 + 0.12, T.y1, T.y1 + 0.12], [T.x0 - 0.12, T.x0, T.y0, T.y1], [T.x1, T.x1 + 0.12, T.y0, T.y1]])
            flat(out, x0, x1, y0, y1, ZF + 0.02, 'lineY', 0, 'pit.edge');
          // bay B's painted box (the lift stands in it), the workbench along the back wall
          for (const [x0, x1, y0, y1] of [[0.9, 4.9, -5.2, -5.1], [0.9, 4.9, 3.9, 4.0], [0.9, 1.0, -5.2, 4.0], [4.8, 4.9, -5.2, 4.0]]) flat(out, x0, x1, y0, y1, ZF + 0.02, 'lineY', 0, 'bay.box');
          box(out, 5.8, 9.6, Y0 + 0.15, Y0 + 0.85, ZF, ZF + 0.9, 'wood', 'bench'); box(out, 5.8, 9.6, Y0 + 0.15, Y0 + 0.2, ZF + 0.9, ZF + CUT, 'board', 'bench.peg', { noTop: false });
          const wl = (x0, x1, y0, y1) => box(out, x0, x1, y0, y1, ZF, ZF + CUT, 'board', 'partition');
          wl(XO - 0.08, XO + 0.08, Y0, -3.2); wl(XO - 0.08, XO + 0.08, -2.0, 3.0); wl(XO - 0.08, XO + 0.08, 4.2, Y1); wl(X0, -8.2, -0.08, 0.08); wl(-7.2, XO, -0.08, 0.08);
          const cz = ZF + CUT;
          for (const [a, b] of frontSegs) flat(out, a, b, Y1 - 0.2, Y1, cz, 'cast', 0, 'wall.cut');
          for (const [x0, x1, y0, y1] of [[X0, X1, Y0, Y0 + 0.2], [X0, X0 + 0.2, Y0, Y1], [X1 - 0.2, X1, Y0, Y1]]) flat(out, x0, x1, y0, y1, cz, 'cast', 0, 'wall.cut');
        }
        const A = { door: [(SD.office.x0 + SD.office.x1) / 2, Y1 + 1.2, 0], threshold: [(SD.office.x0 + SD.office.x1) / 2, Y1, ZF], bayA: [(SD.doors[0].x0 + SD.doors[0].x1) / 2, Y1 + 1.5, 0],
          bayB: [(SD.doors[1].x0 + SD.doors[1].x1) / 2, Y1 + 1.5, 0], pit: [(SD.pit.x0 + SD.pit.x1) / 2, (SD.pit.y0 + SD.pit.y1) / 2, ZF - SD.pit.d], liftBay: [2.9, -0.6, ZF],
          seller: [-7.8, 3.2, ZF], lights: cut ? [] : lights, words, note: '+x is the left of the picture at dir 4; +y the front; the pivot is the shed’s centre on the ground' };
        return { faces: out, mats: P.mats(out), anchors: A };
      },
      notes: 'Stand it at dir 4 on its centre: the front shows the two roll-up doors (bay A over the pit, bay B with the lift), the office door and window at the right, and the wall sign with three goosenecks. o.open rolls bay B’s door up. o.cutaway is the floor plan: the pit with its steps and yellow edge, the lift’s painted box, the office and the parts room.',
      extra() { return { programme: { source: 'docs/world/nmc-dealer-lot.md (envelope 48 x 36 m for the yard)', floors: 1, grossM2: 280, zones: [
        { key: 'shop', local: { x: [SD.XO, SD.X1], y: [SD.Y0, SD.Y1] }, m2: 217 }, { key: 'office', local: { x: [SD.X0, SD.XO], y: [0, SD.Y1] }, m2: 31.5 }, { key: 'partsRoom', local: { x: [SD.X0, SD.XO], y: [SD.Y0, 0] }, m2: 31.5 }] },
        doors: [{ id: 'office', wall: 'front', local: [(SD.office.x0 + SD.office.x1) / 2, SD.Y1, 0], width: 0.9 }].concat(SD.doors.map(d => ({ id: d.id, wall: 'front', local: [(d.x0 + d.x1) / 2, SD.Y1, 0], width: d.x1 - d.x0, kind: 'roll-up door, 4.4 m clear' }))) }; },
    };

    // ---- the two-post lift: navy columns on base plates, the overhead beam with its hose, four swing arms, the power unit
    const industrialLift = {
      id: 'prop.nmc_industrial_lift', name: 'The two-post vehicle lift', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'floor',
      footprints: [[[-2.0, -0.35], [-1.4, -0.35], [-1.4, 0.35], [-2.0, 0.35]], [[1.4, -0.35], [2.0, -0.35], [2.0, 0.35], [1.4, 0.35]]],
      defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [];
        for (const s of [1, -1]) { const x = 1.7 * s;
          box(out, x - 0.33, x + 0.33, -0.38, 0.38, 0, 0.03, 'cast', 'base.plate');
          box(out, x - 0.17, x + 0.17, -0.24, 0.24, 0.03, 3.85, 'navy', 'column'); box(out, x - 0.18, x + 0.18, -0.25, 0.25, 0.03, 0.45, 'lineY', 'column.band');
          box(out, x - 0.25 * s - 0.11, x - 0.25 * s + 0.11, -0.2, 0.2, 0.12, 0.62, 'navy', 'carriage');
          for (const t of [1, -1]) { const A = [x - 0.3 * s, 0.12 * t, 0.2], B = [0.62 * s, 0.95 * t, 0.2]; stick(out, A, B, 0.13, 'navy', 'arm'); cyl(out, B[0], B[1], 0.27, 0.33, 0.09, 0.09, 8, 'cast', 'arm.pad'); } }
        box(out, -1.87, 1.87, -0.12, 0.12, 3.85, 4.05, 'navy', 'beam'); stick(out, [-1.7, 0.14, 3.8], [1.7, 0.14, 3.8], 0.04, 'hose', 'hose');
        box(out, -2.2, -1.88, -0.18, 0.18, 1.2, 1.75, 'cast', 'power.unit'); cyl(out, -2.04, 0, 1.75, 2.15, 0.12, 0.12, 8, 'galv', 'power.motor');
        return { faces: out, mats: P.mats(out), anchors: { bay: [0, 0, 0], control: [-2.2, 0.4, 0], note: 'a vehicle drives between the columns along y; the arms swing under its lift points' } };
      },
      notes: 'Bay B’s lift, set in the painted box of the shed’s cutaway. Arms drawn low and swung in.',
    };

    // ---- a parts rack: blue uprights, orange beams, galvanised decks, cartons, filters, bins and a hose coil (seeded)
    const industrialPartsRack = {
      id: 'prop.nmc_industrial_parts_rack', name: 'A parts rack', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'floor',
      footprints: [[[-1.2, -0.3], [1.2, -0.3], [1.2, 0.3], [-1.2, 0.3]]], defaults: { seed: 1 }, bake: { facings: 'all' },
      build(o) {
        const out = [], sd = o.seed | 0, LV = [0.12, 0.66, 1.2, 1.74], COL = ['red', 'navy', 'lineY', 'tote'];
        for (const x of [-1.18, 1.18]) for (const y of [-0.28, 0.28]) box(out, x - 0.04, x + 0.04, y - 0.025, y + 0.025, 0, 2.3, 'tote', 'upright');
        for (const x of [-1.18, 1.18]) for (let k = 0; k < 6; k++) stick(out, [x, -0.28, 0.2 + k * 0.36], [x, 0.28, 0.38 + k * 0.36], 0.025, 'tote', 'brace');
        for (const z of LV.concat([2.25])) { for (const y of [-0.28, 0.28]) box(out, -1.18, 1.18, y - 0.02, y + 0.02, z - 0.08, z, 'orange', 'beam'); if (z < 2.2) box(out, -1.16, 1.16, -0.27, 0.27, z - 0.015, z, 'galv', 'deck'); }
        LV.forEach((z, lv) => { let x = -1.1;
          while (x < 1.0) { const k = pick(sd * 31 + lv, Math.round(x * 10), 5), w = [0.42, 0.3, 0.22, 0.5, 0.35][k];
            if (x + w > 1.12) break;
            if (k === 0 || k === 3) { const h = k === 0 ? 0.32 : 0.4; box(out, x, x + w, -0.22, 0.2, z, z + h, 'board', 'carton'); box(out, x, x + w, -0.225, 0.205, z + h - 0.02, z + h, 'tan', 'carton.tape'); }
            else if (k === 1) { for (const dx of [0.07, 0.21]) cyl(out, x + dx, 0, z, z + 0.24, 0.065, 0.065, 8, COL[pick(lv, Math.round(x * 10) + 3, 4)], 'filter'); }
            else if (k === 2) box(out, x, x + w, -0.2, 0.2, z, z + 0.18, pick(lv, Math.round(x * 10), 2) ? 'tote' : 'red', 'bin');
            else { cyl(out, x + w / 2, 0, z, z + 0.14, 0.2, 0.2, 10, 'hose', 'hose.coil'); cyl(out, x + w / 2, 0, z + 0.141, z + 0.142, 0.1, 0.1, 10, 'cast', 'hose.hole'); }
            x += w + 0.05; } });
        return { faces: out, mats: P.mats(out), anchors: { use: [0, 0.7, 0] } };
      },
      notes: 'Steel shelving, 2.4 m long, 2.3 m tall, four loaded levels. o.seed changes what stands on the shelves (deterministic); the bake shows seed 1.',
    };

    // ---- tyre stacks: five truck tyres, three car tyres, a tractor tyre standing on its tread
    const industrialTyreStack = {
      id: 'prop.nmc_industrial_tyre_stack', name: 'Tyre stacks', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-1.8, -0.7], [1.4, -0.7], [1.4, 0.9], [-1.8, 0.9]]], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [];
        const lay = (cx, cy, n, r, h, ri, tag) => { for (let k = 0; k < n; k++) { const z0 = k * (h + 0.005), ox = (pick(k, cx * 10 | 0, 3) - 1) * 0.02; cyl(out, cx + ox, cy, z0, z0 + h, r, r, 14, 'tyre', tag, true);
            FX(out, Array.from({ length: 14 }, (_, j) => { const a = (j + 0.5) / 14 * 2 * Math.PI; return [cx + ox + r * Math.cos(a), cy + r * Math.sin(a), z0 + h]; }), 'tyre', 0.1, tag + '.wall');
            FX(out, Array.from({ length: 12 }, (_, j) => { const a = (j + 0.5) / 12 * 2 * Math.PI; return [cx + ox + ri * Math.cos(a), cy + ri * Math.sin(a), z0 + h + 0.003]; }), 'chalk', 0, tag + '.hole'); } };
        lay(0.75, 0.05, 5, 0.52, 0.28, 0.3, 'truck'); lay(-0.35, 0.45, 3, 0.34, 0.21, 0.2, 'car');
        wheelY(out, -1.15, -0.25, 0.82, 0.82, 0.46, 18, 'tyre', 'chalk', 0.46, 'tractor');
        for (let k = 0; k < 18; k++) { const a = (k + 0.5) / 18 * 2 * Math.PI; if (Math.sin(a) < -0.2) continue; const c = Math.cos(a), s = Math.sin(a), r0 = 0.82, r1 = 0.87;
          box(out, -1.15 + c * (r0 + r1) / 2 - 0.05, -1.15 + c * (r0 + r1) / 2 + 0.05, -0.47, -0.03, 0.82 + s * (r0 + r1) / 2 - 0.05, 0.82 + s * (r0 + r1) / 2 + 0.05, 'tyre', 'tractor.lug'); }
        return { faces: out, mats: P.mats(out), anchors: { use: [0, 1.2, 0] } };
      },
      notes: 'Used and new rubber by the shed: a stack of truck tyres, a stack of car tyres, a tractor tyre on its tread.',
    };

    // ---- the diesel tank: a horizontal tank on saddles in a concrete bund, a hand pump and hose, a vent, a plate
    const industrialFuelTank = {
      id: 'prop.nmc_industrial_fuel_tank', name: 'The diesel tank (in its bund)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-1.75, -0.95], [1.75, -0.95], [1.75, 0.95], [-1.75, 0.95]]], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [], words = [];
        flat(out, -1.75, 1.75, -0.95, 0.95, 0.04, 'conc', 0, 'bund.floor');
        for (const [x0, x1, y0, y1] of [[-1.75, 1.75, -0.95, -0.8], [-1.75, 1.75, 0.8, 0.95], [-1.75, -1.6, -0.8, 0.8], [1.6, 1.75, -0.8, 0.8]]) box(out, x0, x1, y0, y1, 0, 0.38, 'conc', 'bund.wall');
        for (const x of [-0.85, 0.85]) box(out, x - 0.08, x + 0.08, -0.5, 0.5, 0.04, 0.6, 'iron', 'saddle');
        wheelX(out, 0, 0, 1.1, 0.62, 2.7, 18, 'green', 'green', 0.62, 'tank');
        for (const x of [-1.0, 1.0]) wheelX(out, x, 0, 1.1, 0.635, 0.06, 18, 'green', null, 0, 'tank.band');
        // the pump, its crank, the hose to the nozzle on the saddle; the vent; the fill; a level gauge
        box(out, 0.42, 0.68, -0.13, 0.13, 1.7, 2.12, 'red', 'pump'); stick(out, [0.68, 0, 2.02], [0.86, 0.12, 2.18], 0.035, 'cast', 'pump.crank');
        wire(out, sag([0.55, 0.13, 1.85], [0.95, 0.56, 0.5], 0.22, 6), 0.06, 'hose', 'hose'); box(out, 0.9, 1.02, 0.5, 0.62, 0.35, 0.55, 'cast', 'nozzle');
        stick(out, [-0.8, 0, 1.7], [-0.8, 0, 2.45], 0.06, 'galv', 'vent'); cyl(out, -0.8, 0, 2.45, 2.55, 0.08, 0.04, 8, 'galv', 'vent.cap');
        cyl(out, -0.2, 0, 1.7, 1.8, 0.12, 0.12, 8, 'cast', 'fill.cap'); box(out, 0.05, 0.2, 0.25, 0.32, 1.55, 1.7, 'lineW', 'gauge');
        // the plate on a post at the bund's corner (DIESEL is the game's to letter)
        stick(out, [1.45, 1.1, 0], [1.45, 1.1, 1.25], 0.06, 'galv', 'plate.post'); board(out, words, 'nmc_industrial_fuel_tank', 1.12, 1.78, 1.13, 0.85, 1.2, 1, 'lineY', 'the tank’s plate (a grade word, DIESEL)');
        return { faces: out, mats: P.mats(out), anchors: { pump: [0.95, 1.3, 0], words, note: 'about 2,500 L; fuel volume and the dispensing rules are economy data, not art' } };
      },
      notes: 'A farm-and-yard diesel tank, hand pump and hose, sat in a concrete bund so a spill stays put.',
    };

    // ---- the fence: chain-link on galvanised posts, a top rail, three strands of barbed wire on arms leaning out (+y)
    function fencePanel(out, x0, x1, tag) { stick(out, [x0, 0, 1.86], [x1, 0, 1.86], 0.06, 'galv', tag + '.rail'); stick(out, [x0, 0, 0.06], [x1, 0, 0.06], 0.04, 'galv', tag + '.wire'); chainY(out, 0, x0, x1, 0.06, 1.86, 0.5, tag + '.mesh'); }
    const industrialFenceRun = {
      id: 'prop.nmc_industrial_fence_run', name: 'The yard fence (a 9 m run)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-4.5, -0.06], [4.5, -0.06], [4.5, 0.06], [-4.5, 0.06]]], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [], XS = [-4.5, -1.5, 1.5, 4.5];
        for (const x of XS) { cyl(out, x, 0, 0, 0.08, 0.12, 0.12, 8, 'conc', 'footing'); cyl(out, x, 0, 0.08, 1.98, 0.05, 0.05, 8, 'galv', 'post'); stick(out, [x, 0, 1.92], [x, 0.36, 2.28], 0.05, 'galv', 'arm'); }
        fencePanel(out, XS[0], XS[3], 'fence');
        for (const t of [0.35, 0.65, 0.95]) stick(out, [XS[0], 0.36 * t, 1.92 + 0.36 * t], [XS[3], 0.36 * t, 1.92 + 0.36 * t], 0.045, 'iron', 'barb');
        return { faces: out, mats: P.mats(out), anchors: { ends: [[-4.5, 0, 0], [4.5, 0, 0]], outside: '+y (the barbed arms lean out)', note: 'butt runs end to end; a post is shared, so overlap the end posts' } };
      },
      notes: 'Chain-link 1.9 m high with three strands of barbed wire, a 9 m run of three panels. Repeat it round the yard; the gate is its own piece.',
    };
    const industrialFenceGate = {
      id: 'prop.nmc_industrial_fence_gate', name: 'The yard gate (two 3 m leaves)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-3.2, -0.1], [-3.0, -0.1], [-3.0, 0.1], [-3.2, 0.1]], [[3.0, -0.1], [3.2, -0.1], [3.2, 0.1], [3.0, 0.1]]], defaults: { open: false }, bake: { facings: 'all' },
      build(o) {
        const out = [];
        for (const x of [-3.1, 3.1]) { cyl(out, x, 0, 0, 0.1, 0.16, 0.16, 8, 'conc', 'footing'); cyl(out, x, 0, 0.1, 2.15, 0.075, 0.075, 8, 'galv', 'post'); cyl(out, x, 0, 2.15, 2.2, 0.075, 0.03, 8, 'galv', 'post.cap'); }
        for (const s of [-1, 1]) { // a leaf hinged on the post at x = 3.1 s; open swings it 90 deg out toward +y
          const hx = 3.0 * s, L = 2.92, at = (u, z) => o.open ? [hx, u, z] : [hx - s * u, 0, z];
          const fr = [[0, 0.1], [L, 0.1], [L, 1.82], [0, 1.82]]; for (let k = 0; k < 4; k++) stick(out, at(fr[k][0], fr[k][1]), at(fr[(k + 1) % 4][0], fr[(k + 1) % 4][1]), 0.06, 'galv', 'leaf.frame');
          stick(out, at(0, 0.96), at(L, 0.96), 0.05, 'galv', 'leaf.mid'); stick(out, at(0, 0.12), at(L, 1.8), 0.045, 'galv', 'leaf.brace');
          if (!o.open) chainY(out, 0, Math.min(hx, hx - s * L), Math.max(hx, hx - s * L), 0.12, 1.8, 0.5, 'leaf.mesh');
          else { // the mesh in the leaf's own plane x = hx
            const P2 = (u, z) => [hx, u, z], h = 1.68, p = 0.5; for (let c = -h; c < L; c += p) for (const sg of [1, -1]) { let a = sg > 0 ? c : c + h, b = sg > 0 ? c + h : c; const ua = Math.max(0, Math.min(L, a)), ub = Math.max(0, Math.min(L, b)); if (Math.abs(ub - ua) < 0.05) continue;
              const za = 0.12 + (ua - a) / (b - a) * h, zb = 0.12 + (ub - a) / (b - a) * h; stick(out, P2(ua, za), P2(ub, zb), 0.042, 'galv', 'leaf.mesh'); } }
        }
        if (!o.open) { stick(out, [0.05, 0, 0.0], [0.05, 0, 0.9], 0.04, 'galv', 'drop.rod'); box(out, -0.06, 0.06, -0.05, 0.05, 0.92, 1.04, 'cast', 'padlock'); }
        return { faces: out, mats: P.mats(out), anchors: { opening: [0, 0, 0], clear: 6.0, state: o.open ? 'open' : 'shut' } };
      },
      notes: 'A double gate, 6 m clear, for the trucks; o.open swings both leaves out (+y). Shut shows the drop rod and the padlock.',
    };

    // ---- the display machines --------------------------------------------------------------------------------------------
    // the counterbalance forklift (forklift.md envelope: body 2.5 x 1.2 x 2.2 m, forks 1.1 m, wheelbase ~1.6 m). +y the forks.
    const industrialForklift = {
      id: 'prop.nmc_industrial_forklift', name: 'A forklift (display)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-0.62, -1.32], [0.62, -1.32], [0.62, 2.3], [-0.62, 2.3]]], defaults: {}, bake: { facings: 'all' },
      build() {
        const out = [];
        for (const s of [1, -1]) { wheelX(out, 0.5 * s, 0.72, 0.33, 0.33, 0.24, 14, 'tyre', 'cast', 0.17, 'wheel.drive', 'tread'); wheelX(out, 0.44 * s, -0.86, 0.27, 0.27, 0.18, 12, 'tyre', 'cast', 0.13, 'wheel.steer', 'tread'); }
        box(out, -0.42, 0.42, -1.05, 0.95, 0.16, 0.72, 'yellow', 'chassis');
        box(out, -0.62, 0.62, 0.42, 1.02, 0.6, 0.72, 'yellow', 'fender'); box(out, -0.58, 0.58, -1.12, -0.6, 0.55, 0.62, 'yellow', 'fender');
        box(out, -0.6, 0.6, -1.32, -0.72, 0.15, 1.12, 'cast', 'counterweight');
        box(out, -0.5, 0.5, -0.74, 0.25, 0.72, 1.02, 'yellow', 'hood');
        box(out, -0.24, 0.24, -0.62, -0.22, 1.02, 1.12, 'cast', 'seat'); box(out, -0.24, 0.24, -0.66, -0.58, 1.12, 1.5, 'cast', 'seat.back');
        box(out, -0.35, 0.35, 0.25, 0.55, 0.72, 1.18, 'yellow', 'cowl'); stick(out, [0, 0.36, 1.18], [0, 0.18, 1.42], 0.05, 'cast', 'column'); cyl(out, 0, 0.16, 1.4, 1.44, 0.17, 0.17, 10, 'cast', 'wheel');
        for (const x of [-0.15, 0, 0.15]) stick(out, [x, 0.48, 1.18], [x, 0.56, 1.42], 0.025, 'cast', 'lever');
        // the LPG cylinder on the counterweight, on its bracket
        box(out, -0.36, 0.36, -1.12, -0.98, 1.12, 1.24, 'cast', 'lpg.bracket'); wheelX(out, 0, -1.02, 1.42, 0.17, 0.78, 12, 'propane', 'propane', 0.17, 'lpg');
        // the overhead guard: two rear posts, two raked front posts, a slatted roof
        for (const s of [1, -1]) { stick(out, [0.5 * s, -0.82, 1.0], [0.5 * s, -0.82, 2.15], 0.07, 'cast', 'guard.post'); stick(out, [0.5 * s, 0.82, 0.72], [0.5 * s, 0.55, 2.15], 0.07, 'cast', 'guard.post'); }
        for (const s of [1, -1]) stick(out, [0.5 * s, -0.85, 2.15], [0.5 * s, 0.58, 2.15], 0.07, 'cast', 'guard.rail');
        for (let k = 0; k < 6; k++) { const y = -0.75 + k * 0.25; stick(out, [-0.5, y, 2.17], [0.5, y, 2.17], 0.05, 'cast', 'guard.slat'); }
        box(out, -0.07, 0.07, -0.75, -0.62, 2.2, 2.32, 'orange', 'beacon');
        // the mast, carriage, backrest, forks, lift cylinder
        for (const s of [1, -1]) box(out, 0.31 * s - 0.05, 0.31 * s + 0.05, 1.0, 1.12, 0.1, 2.15, 'cast', 'mast.rail');
        for (const z of [0.6, 1.4, 2.1]) box(out, -0.36, 0.36, 1.02, 1.1, z - 0.04, z + 0.04, 'cast', 'mast.tie');
        stick(out, [0, 1.06, 0.15], [0, 1.06, 1.95], 0.1, 'chrome', 'mast.cylinder');
        box(out, -0.52, 0.52, 1.12, 1.18, 0.1, 0.52, 'cast', 'carriage');
        for (let k = 0; k < 5; k++) { const x = -0.48 + k * 0.24; stick(out, [x, 1.15, 0.52], [x, 1.15, 1.25], 0.035, 'cast', 'backrest'); } stick(out, [-0.5, 1.15, 1.25], [0.5, 1.15, 1.25], 0.04, 'cast', 'backrest');
        for (const s of [1, -1]) { box(out, 0.3 * s - 0.05, 0.3 * s + 0.05, 1.18, 1.23, 0.07, 0.52, 'iron', 'fork.shank'); box(out, 0.3 * s - 0.05, 0.3 * s + 0.05, 1.18, 2.3, 0.04, 0.08, 'iron', 'fork.blade'); }
        box(out, -0.45, -0.33, 0.8, 0.88, 2.0, 2.1, 'lampW', 'headlight'); box(out, 0.33, 0.45, 0.8, 0.88, 2.0, 2.1, 'lampW', 'headlight');
        return { faces: out, mats: P.mats(out), anchors: { seat: [0, -0.42, 1.12], forksTip: [0, 2.3, 0.06], note: 'display only: the drivable forklift is the art director’s charter (charters/forklift.md)' } };
      },
      notes: 'A 1.5 t class counterbalance forklift on LPG, forks lowered, parked for sale. Reference picture only (the vehicle ruling): the game’s forklift is a mesh built locally.',
      // the yard frame: metres from the 48 x 36 m yard's centre, +y toward the road (south), the shed on the back edge at y -11
      reference: { id: 'vehicle.nmc_industrial_forklift', bodyStyle: 'counterbalance forklift, LPG, solid tyres, overhead guard, 1.5 t class', era: 'contemporary (1990s)',
        lengthWithoutForksM: 2.55, wheelbaseM: 1.58, wheelDiameterM: { front: 0.66, rear: 0.54 }, note: 'front = the drive wheels under the mast; rear = the steer wheels',
        paints: [{ name: 'industrial yellow', body: '#ad8925', trim: '#31363a' }], parked: { at: [-14, 6], facing: 'east (forks toward the shed door; rig dir 2)' } },
    };

    // a compact utility tractor (tractor.md envelope 3.2 x 1.6 x 2.3 m, wheelbase ~1.8 m). +y the nose. 'paint' is the hood colour.
    function tractorBase(out, paint) {
      const rimR = 'trim';
      for (const s of [1, -1]) { wheelX(out, 0.64 * s, -0.75, 0.64, 0.64, 0.36, 18, 'tyre', rimR, 0.36, 'wheel.rear', 'tread'); wheelX(out, 0.56 * s, 1.05, 0.38, 0.38, 0.22, 14, 'tyre', rimR, 0.21, 'wheel.front', 'tread'); }
      box(out, -0.3, 0.3, -1.05, 0.9, 0.38, 0.78, 'alum', 'transmission'); box(out, -0.12, 0.12, 0.85, 1.2, 0.34, 0.5, 'alum', 'front.axle.mount'); box(out, -0.52, 0.52, 1.0, 1.1, 0.32, 0.42, 'alum', 'front.axle');
      box(out, -0.32, 0.32, 0.05, 1.58, 0.68, 1.22, paint, 'hood'); box(out, -0.27, 0.27, 0.05, 1.55, 1.22, 1.27, paint, 'hood.top');
      pY(out, 1.585, 1, -0.28, 0.28, 0.72, 1.18, 'cast', 0.05, 'grille', 'louvre'); for (const s of [1, -1]) box(out, 0.2 * s - 0.06, 0.2 * s + 0.06, 1.58, 1.62, 1.04, 1.14, 'lampW', 'headlight');
      for (const s of [1, -1]) { const x0 = 0.44 * s, x1 = 0.86 * s, R = 0.74, cy = -0.75, cz = 0.64; // the rear fenders: a curved strip over each tyre and a flat deck
        for (let k = 0; k < 8; k++) { const a = (20 + k * 17.5) * Math.PI / 180, b = (20 + (k + 1) * 17.5) * Math.PI / 180;
          F(out, [[x0, cy + R * Math.cos(a), cz + R * Math.sin(a)], [x1, cy + R * Math.cos(a), cz + R * Math.sin(a)], [x1, cy + R * Math.cos(b), cz + R * Math.sin(b)], [x0, cy + R * Math.cos(b), cz + R * Math.sin(b)]], paint, 0.1, 'fender'); }
        box(out, Math.min(0.3 * s, x0), Math.max(0.3 * s, x0), -1.2, -0.25, 0.86, 0.92, 'cast', 'deck'); }
      box(out, -0.24, 0.24, -0.25, 0.08, 0.78, 1.32, paint, 'dash'); stick(out, [0, -0.08, 1.3], [0, -0.22, 1.52], 0.05, 'cast', 'column'); cyl(out, 0, -0.24, 1.5, 1.54, 0.2, 0.2, 10, 'cast', 'wheel');
      box(out, -0.25, 0.25, -0.95, -0.55, 1.0, 1.1, 'cast', 'seat'); box(out, -0.24, 0.24, -1.0, -0.92, 1.1, 1.42, 'cast', 'seat.back');
      for (const s of [1, -1]) stick(out, [0.5 * s, -1.12, 0.86], [0.5 * s, -1.12, 2.3], 0.08, 'cast', 'rops'); stick(out, [-0.5, -1.12, 2.3], [0.5, -1.12, 2.3], 0.08, 'cast', 'rops');
      stick(out, [0.2, 1.25, 1.27], [0.2, 1.25, 1.95], 0.07, 'cast', 'exhaust'); cyl(out, 0.2, 1.25, 1.95, 2.0, 0.05, 0.05, 6, 'chrome', 'exhaust.cap');
      for (const s of [1, -1]) stick(out, [0.22 * s, -1.0, 0.5], [0.3 * s, -1.55, 0.42], 0.06, 'cast', 'hitch.arm'); box(out, -0.12, 0.12, -1.4, -1.1, 0.38, 0.46, 'cast', 'drawbar');
      for (const s of [1, -1]) box(out, 0.32 * s - 0.08, 0.32 * s + 0.08, -0.3, -0.05, 0.42, 0.48, 'cast', 'step');
    }
    const industrialTractor = {
      id: 'prop.nmc_industrial_tractor', name: 'A compact tractor (display)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-0.82, -1.45], [0.82, -1.45], [0.82, 1.65], [-0.82, 1.65]]], defaults: {}, bake: { facings: 'all' },
      build() { const out = []; tractorBase(out, 'red'); return { faces: out, mats: P.mats(out), anchors: { seat: [0, -0.75, 1.1], hitch: [0, -1.4, 0.42], note: 'display only: the drivable shore tractor is a charter (charters/tractor.md)' } }; },
      notes: 'A red compact utility tractor with a roll bar, open seat and drawbar, parked for sale. Reference picture only (the vehicle ruling): the game’s tractor is a driveable mesh built locally.',
      reference: { id: 'vehicle.nmc_industrial_tractor', bodyStyle: 'compact utility tractor, open seat, two-post roll bar, rear fenders, drawbar', era: 'mid (1970s to 1980s)',
        wheelbaseM: 1.8, wheelDiameterM: { front: 0.76, rear: 1.28 }, paints: [{ name: 'red', body: '#894130', trim: '#31363a', rims: '#adb0a7' }, { name: 'green', body: '#2f6043', trim: '#31363a', rims: '#c9a334' }],
        parked: { at: [-4, 9], facing: 'south (nose toward the road; rig dir 4)' } },
    };
    const industrialLoaderTractor = {
      id: 'prop.nmc_industrial_loader_tractor', name: 'A loader tractor with a bucket or pallet forks (display)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-0.9, -1.45], [0.9, -1.45], [0.9, 3.0], [-0.9, 3.0]]], defaults: { tool: 'bucket' }, bake: { facings: 'all', variants: ['bucket', 'forks'] },
      build(o) {
        const out = [], paint = 'orange'; tractorBase(out, paint);
        // the loader: towers on the frame, two arms bent down to the tool's pivot, a cross tube, the lift rams
        for (const s of [1, -1]) { const x = 0.52 * s, T = [x, 0.2, 1.38], K = [x, 1.95, 1.32], Q = [x, 2.32, 0.42];
          box(out, x - 0.05, x + 0.05, 0.05, 0.35, 0.5, 1.4, paint, 'loader.tower'); stick(out, T, K, 0.11, paint, 'loader.arm'); stick(out, K, Q, 0.11, paint, 'loader.arm');
          stick(out, [x, 0.3, 0.62], [x, 1.35, 1.28], 0.06, 'chrome', 'loader.ram'); stick(out, [x, 1.95, 1.26], [x, 2.26, 0.8], 0.05, 'chrome', 'loader.tilt'); }
        stick(out, [-0.52, 1.9, 1.05], [0.52, 1.9, 1.05], 0.1, paint, 'loader.cross');
        if (o.tool === 'forks') { // a pallet fork frame on the quick-attach, two tines (carrier.tractor_forks, 600 kg)
          for (const s of [1, -1]) stick(out, [0.62 * s, 2.36, 0.06], [0.62 * s, 2.36, 0.95], 0.08, 'cast', 'forks.frame');
          for (const z of [0.12, 0.52, 0.92]) stick(out, [-0.66, 2.36, z], [0.66, 2.36, z], 0.07, 'cast', 'forks.bar');
          for (const s of [1, -1]) { box(out, 0.34 * s - 0.05, 0.34 * s + 0.05, 2.4, 2.46, 0.04, 0.62, 'iron', 'fork.shank'); box(out, 0.34 * s - 0.05, 0.34 * s + 0.05, 2.4, 3.55, 0.02, 0.06, 'iron', 'fork.blade'); }
        } else { // a 1.7 m bucket resting on the ground (carrier.tractor_bucket)
          const xa = -0.86, xb = 0.86, yb = 2.28, yf = 2.98, zt = 0.72;
          F(out, [[xa, yb, 0.02], [xb, yb, 0.02], [xb, yb - 0.04, zt], [xa, yb - 0.04, zt]], paint, 0, 'bucket.back');
          F(out, [[xa, yb, 0.02], [xb, yb, 0.02], [xb, yf, 0.02], [xa, yf, 0.02]], 'cast', -0.3, 'bucket.floor');
          for (const x of [xa, xb]) F(out, [[x, yb, 0.02], [x, yf, 0.02], [x, yf - 0.05, 0.16], [x, yb - 0.04, zt]], paint, x > 0 ? 0 : -0.2, 'bucket.side');
          box(out, xa, xb, yf - 0.06, yf + 0.03, 0.0, 0.07, 'iron', 'bucket.edge'); box(out, xa - 0.02, xb + 0.02, yb - 0.1, yb, zt - 0.06, zt + 0.02, paint, 'bucket.lip');
        }
        return { faces: out, mats: P.mats(out), anchors: { seat: [0, -0.75, 1.1], tool: o.tool, toolPoint: [0, o.tool === 'forks' ? 3.0 : 2.6, 0], note: 'display only; the carriers carrier.tractor_bucket and carrier.tractor_forks are data already (IslandSupply/Carriers)' } };
      },
      notes: 'An orange loader tractor with its loader down: o.tool "bucket" or "forks". Reference pictures only (the vehicle ruling): built locally after the driveable tractor (forks and a pallet next).',
      reference: { id: 'vehicle.nmc_industrial_loader_tractor', bodyStyle: 'utility tractor with a front loader; tools: a 1.7 m bucket (carrier.tractor_bucket) or pallet forks (carrier.tractor_forks)', era: 'mid (1980s)',
        wheelbaseM: 1.8, wheelDiameterM: { front: 0.76, rear: 1.28 }, tools: { bucket: 'length is with the bucket down', forks: 'length is with the tines down' },
        paints: [{ name: 'orange', body: '#c16827', trim: '#31363a', rims: '#adb0a7' }], parked: { at: [6, 9], facing: 'south (loader toward the road; rig dir 4)' } },
    };

    const pieces = { industrialShed, industrialLift, industrialPartsRack, industrialTyreStack, industrialFuelTank, industrialFenceRun, industrialFenceGate, industrialForklift, industrialTractor, industrialLoaderTractor };
    for (const k of Object.keys(pieces)) NF.PIECES[k] = pieces[k];
    return Object.keys(pieces);
  }

  const ERA = 'mid';   // a steel shed of the 1970s and 1980s: sodium wall pack and goosenecks over a painted board (the 12-05 era ruling)
  const API = { VERSION, ERA, install };
  root.NmcIndustrialYard = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
