/* NINE MILE CREEK GYM KIT (globalThis.NmcGym), 1.2.0, 2026-12-05 (1.0.0 2026-12-03).
   The gym the owner asked for (2026-11-15: "add workout equipment and a gym to the NMC region"; this pass: a gym with
   equipment and a shower, where strength and cardio are trained): a plain one-storey hall of painted concrete block under a
   charcoal steel roof, its wall sign over the double door with two gooseneck lamps, a walk-in cutaway (the training floor, the
   changing room, the showers), and the equipment.

   WHERE IT STANDS: in its own hall, this one (the owner's answer, 2026-12-05). docs/world/nmc-gym.md still says the
   community hall's back room, where the hall's greybox markers are; moving them is the editor pass's placement. The seven gym_equipment Defs' greybox markers (squat rack, bench press, pull-up
   bar, grip trainer, treadmill, rowing machine, skipping rope) each get a piece here, sized to their FootprintTiles; the
   owner's further list (free weights, barbell and plates, a bench, an exercise bike, a heavy bag, mats, a wall mirror,
   lockers, shower stalls) gets the rest.

   Drawn THROUGH the fish plant kit with the shared parts (tradeParts.js), as nmcVehicleDealer.js. WORDS ARE DATA: the wall
   sign is a blank board, 'words.nmc_gym'. LIGHTS: the two goosenecks are SceneLights that cast shadows, LED (a newer
   hall), kind and colour in anchors().lights. No lit sign: the wall sign is a painted board under its goosenecks, as the
   owner's sign rule has it. ERA: contemporary (the 12-05 era ruling). */
(function (root) {
  'use strict';
  const VERSION = '1.2.0';

  function install(NF, TP) {
    if (!NF || !NF.helpers || !TP) throw new Error('NmcGym.install needs NmcFishPlant and NmcTradeParts');
    const P = TP.make(NF), { F, box, stick, cyl, FX, pY, pX, flat, boxX, wheelX, wheelY, goose, board, sag, wire, pick } = P;

    // ---- the hall. +x is the picture's LEFT at dir 4. Walls x [-8, 8], y [-6, 6]; the ridge runs along x.
    const GH = { X0: -8, X1: 8, Y0: -6, Y1: 6, ZF: 0.3, ZE: 4.6, ZR: 6.0, OV: 0.4, CUT: 1.1, XC: 4, YS: -1,
      door: { x0: -1.0, x1: 1.0, h: 2.3 }, sign: { x0: -2.5, x1: 2.5, z0: 3.0, z1: 3.58 } };   // walls 4.6 m: a gym wants the height, and the goosenecks clear the eave
    GH.SL = (GH.ZR - GH.ZE) / GH.Y1;
    const gymHall = {
      id: 'structure.nmc_gym_hall', name: 'The gym (a plain hall)', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[GH.X0, GH.Y0], [GH.X1, GH.Y0], [GH.X1, GH.Y1], [GH.X0, GH.Y1]]], defaults: { cutaway: false }, bake: { facings: [4], note: 'one facing: the hall never turns' },
      build(o) {
        const out = [], words = [], lights = [], cut = !!o.cutaway, { X0, X1, Y0, Y1, ZF, ZE, ZR, OV, CUT, XC, YS, SL } = GH, D = GH.door;
        const top = (z) => cut ? Math.min(z, ZF + CUT) : z;
        box(out, X0 - 0.05, X1 + 0.05, Y0 - 0.05, Y1 + 0.05, -0.1, ZF, 'conc', 'foundation');   // its top too: the 5 cm rim in front of the walls shows
        const wall = (v, b, tag) => FX(out, v, 'conc', b, tag, 'block', null, true);
        const front = cut ? [[X0, D.x0 - 0.1], [D.x1 + 0.1, X1]] : [[X0, X1]];
        for (const [a, c] of front) wall([[c, Y1, ZF], [a, Y1, ZF], [a, Y1, top(ZE)], [c, Y1, top(ZE)]], 0.08, 'wall.front');
        wall([[X0, Y0, ZF], [X1, Y0, ZF], [X1, Y0, top(ZE)], [X0, Y0, top(ZE)]], -0.12, 'wall.back');
        wall([[X0, Y1, ZF], [X0, Y0, ZF], [X0, Y0, top(ZE)], [X0, Y1, top(ZE)]], 0, 'wall.east');
        wall([[X1, Y0, ZF], [X1, Y1, ZF], [X1, Y1, top(ZE)], [X1, Y0, top(ZE)]], -0.08, 'wall.west');
        // the stoop and its step, in front of the door
        box(out, D.x0 - 0.6, D.x1 + 0.6, Y1, Y1 + 1.4, 0, ZF, 'conc', 'stoop'); box(out, D.x0 - 0.4, D.x1 + 0.4, Y1 + 1.4, Y1 + 1.75, 0, ZF / 2, 'conc', 'step');
        if (!cut) {
          wall([[X0, Y1, ZE], [X0, Y0, ZE], [X0, 0, ZR]], 0, 'gable.east'); wall([[X1, Y0, ZE], [X1, Y1, ZE], [X1, 0, ZR]], -0.08, 'gable.west');
          for (const x of [X0 - 0.02, X1 + 0.02]) FX(out, [[x, -0.7, ZE + 0.15], [x, 0.7, ZE + 0.15], [x, 0.7, ZE + 0.85], [x, -0.7, ZE + 0.85]], 'galv', 0, 'gable.louvre', 'louvre');
          // the double door: navy steel, a lite in each leaf, a push bar, a frame
          P.frameY(out, D.x0, D.x1, ZF, ZF + D.h, Y1, 0.1, 0.07, 'navy', 'door.frame', false);
          const xm = (D.x0 + D.x1) / 2;
          for (const [a, b] of [[D.x0, xm - 0.015], [xm + 0.015, D.x1]]) { pY(out, Y1 + 0.075, 1, a, b, ZF, ZF + D.h, 'navy', 0.05, 'door.leaf'); pY(out, Y1 + 0.08, 1, a + 0.25, b - 0.25, ZF + 1.3, ZF + 2.0, 'glass', 0.2, 'door.lite', null, 'win');
            box(out, a + 0.12, b - 0.12, Y1 + 0.075, Y1 + 0.13, ZF + 0.98, ZF + 1.05, 'chrome', 'door.bar'); }
          // the high windows, three a side (a gym keeps its walls for mirrors and racks)
          for (const xc of [-6.5, -5.0, -3.5, 3.5, 5.0, 6.5]) { const x0 = xc - 0.6, x1 = xc + 0.6;
            P.frameY(out, x0, x1, 2.62, 3.5, Y1, 0.07, 0.06, 'navy', 'window.frame', true); pY(out, Y1 + 0.065, 1, x0, x1, 2.62, 3.5, 'glass', 0.25, 'window', null, 'win');
            box(out, x0 - 0.1, x1 + 0.1, Y1, Y1 + 0.12, 2.48, 2.55, 'conc', 'window.sill'); }
          // THE WALL SIGN over the door, and its two gooseneck lamps
          const S = GH.sign; board(out, words, 'nmc_gym', S.x0, S.x1, Y1, S.z0, S.z1, 1, 'boardRim', 'the gym’s sign over the door; blank in pictures');
          for (const [x, id] of [[S.x1 - 0.9, 'light.gym_sign_w'], [S.x0 + 0.9, 'light.gym_sign_e']]) { const at = goose(out, x, Y1, S.z1 + 0.1, 1, 0.62, 'sign.lamp'); lights.push(TP.lamp(id, at, 'gooseneck over the wall sign and the door', 'led')); }
          // a bike rack and a bin by the stoop
          for (let k = 0; k < 3; k++) { const x = -3.0 - k * 0.6; stick(out, [x, Y1 + 0.6, 0], [x, Y1 + 0.6, 0.75], 0.05, 'galv', 'bikerack'); stick(out, [x, Y1 + 1.3, 0], [x, Y1 + 1.3, 0.75], 0.05, 'galv', 'bikerack'); stick(out, [x, Y1 + 0.6, 0.75], [x, Y1 + 1.3, 0.75], 0.05, 'galv', 'bikerack'); }
          cyl(out, 2.1, Y1 + 0.7, 0, 0.78, 0.27, 0.29, 10, 'galv', 'bin'); cyl(out, 2.1, Y1 + 0.7, 0.78, 0.83, 0.31, 0.31, 10, 'galv', 'bin.lid');
          // the roof: charcoal standing seam, ridge cap, two exhaust fans, a soil vent over the showers, a gutter, two downpipes
          const ez = ZE - OV * SL, xa = X0 - OV, xb = X1 + OV, ya = Y0 - OV, yb = Y1 + OV;
          const zc = ZR - 0.3 * SL;   // the ridge cap is the top 0.3 m of each slope, coplanar: no lip to throw a ragged shadow
          FX(out, [[xa, yb, ez], [xb, yb, ez], [xb, 0.3, zc], [xa, 0.3, zc]], 'roofAsph', 0.05, 'roof.front', 'seam');
          FX(out, [[xb, ya, ez], [xa, ya, ez], [xa, -0.3, zc], [xb, -0.3, zc]], 'roofAsph', -0.05, 'roof.back', 'seam');
          FX(out, [[xa, 0.3, zc], [xb, 0.3, zc], [xb, 0, ZR], [xa, 0, ZR]], 'roofAsph', 0.25, 'ridge.cap');
          FX(out, [[xb, -0.3, zc], [xa, -0.3, zc], [xa, 0, ZR], [xb, 0, ZR]], 'roofAsph', -0.2, 'ridge.cap');
          for (const x of [-4, 0.5]) { box(out, x - 0.35, x + 0.35, -0.35, 0.35, ZR - 0.1, ZR + 0.45, 'galv', 'roof.fan'); box(out, x - 0.45, x + 0.45, -0.45, 0.45, ZR + 0.45, ZR + 0.55, 'galv', 'roof.fan.hood'); }
          cyl(out, 6.0, -2.5, ZR - SL * 2.5 - 0.05, ZR - SL * 2.5 + 0.5, 0.06, 0.06, 6, 'cast', 'vent.soil');
          box(out, xa, xb, yb + 0.01, yb + 0.17, ez - 0.2, ez - 0.03, 'galv', 'gutter');   // wholly outside and under the roof's edge
          for (const x of [X0 + 0.2, X1 - 0.2]) { stick(out, [x, yb + 0.09, ez - 0.2], [x, Y1 + 0.1, ez - 0.5], 0.09, 'galv', 'downpipe'); stick(out, [x, Y1 + 0.1, ez - 0.5], [x, Y1 + 0.1, 0.05], 0.09, 'galv', 'downpipe'); }
        } else {
          // ---- the cutaway: the training floor's rubber, the changing room's lino, the showers' tile, a front desk, partitions
          const zf = ZF + 0.01;
          FX(out, [[X0, Y0, zf], [XC, Y0, zf], [XC, Y1, zf], [X0, Y1, zf]], 'rubber', 0, 'floor.training', 'tile');
          FX(out, [[XC, YS, zf], [X1, YS, zf], [X1, Y1, zf], [XC, Y1, zf]], 'lino', 0, 'floor.changing', 'tile');
          FX(out, [[XC, Y0, zf], [X1, Y0, zf], [X1, YS, zf], [XC, YS, zf]], 'tile', 0, 'floor.showers', 'tile');
          box(out, -3.6, -1.6, 3.7, 4.4, ZF, ZF + 1.05, 'wood', 'desk'); box(out, -3.65, -1.55, 3.65, 4.45, ZF + 1.05, ZF + 1.09, 'wood', 'desk.top');
          const wl = (x0, x1, y0, y1) => box(out, x0, x1, y0, y1, ZF, ZF + CUT, 'conc', 'partition');
          wl(XC - 0.08, XC + 0.08, Y0, 1.8); wl(XC - 0.08, XC + 0.08, 2.9, Y1); wl(XC, 5.6, YS - 0.08, YS + 0.08); wl(6.6, X1, YS - 0.08, YS + 0.08);
          const cz = ZF + CUT;
          for (const [x0, x1, y0, y1] of [[X0, X1, Y0, Y0 + 0.2], [X0, D.x0 - 0.1, Y1 - 0.2, Y1], [D.x1 + 0.1, X1, Y1 - 0.2, Y1], [X0, X0 + 0.2, Y0, Y1], [X1 - 0.2, X1, Y0, Y1]]) flat(out, x0, x1, y0, y1, cz, 'cast', 0, 'wall.cut');
        }
        const A = { door: [0, Y1 + 1.2, 0], threshold: [0, Y1, ZF], desk: [-2.6, 3.2, ZF], changingDoor: [XC, 2.35, ZF], showerDoor: [6.1, YS, ZF],
          lights: cut ? [] : lights, words, note: '+x is the left of the picture at dir 4; the training floor is x [-8, 4], the changing room and showers x [4, 8]' };
        return { faces: out, mats: P.mats(out), anchors: A };
      },
      notes: 'Stand it at dir 4 on its centre: the front shows the double door under the wall sign and its two goosenecks, three high windows each side. o.cutaway is the floor plan: the training floor (12 x 12 m of rubber), the changing room (lino) and the showers (tile) behind a partition, the front desk inside the door.',
      extra() { return { programme: { source: 'owner ask 2026-11-15 and this pass; docs/world/nmc-gym.md (the hall back-room option)', floors: 1, grossM2: 192, zones: [
        { key: 'training', local: { x: [GH.X0, GH.XC], y: [GH.Y0, GH.Y1] }, m2: 144 }, { key: 'changing', local: { x: [GH.XC, GH.X1], y: [GH.YS, GH.Y1] }, m2: 28 }, { key: 'showers', local: { x: [GH.XC, GH.X1], y: [GH.Y0, GH.YS] }, m2: 20 }] },
        doors: [{ id: 'front', wall: 'front', local: [0, GH.Y1, 0], width: 2.0 }] }; },
    };

    // ---- the equipment. Frames are black steel ('cast'), pads faded red vinyl ('red'), bright work chrome.
    const piece = (key, id, name, fp, build, notes, defaults, mount) => ({ id, name, defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: mount || 'floor',
      footprints: [[[fp[0], fp[2]], [fp[1], fp[2]], [fp[1], fp[3]], [fp[0], fp[3]]]], defaults: defaults || {}, bake: { facings: 'all' },
      build(o) { const out = [], anchors = build(out, o) || {}; return { faces: out, mats: P.mats(out), anchors }; }, notes });
    // a barbell along x at height z, centred on (0, y): the bar, collars and plates (radii list) each side
    function barbell(out, y, z, plates, tag) {
      stick(out, [-1.1, y, z], [1.1, y, z], 0.05, 'chrome', tag + '.bar');
      for (const s of [1, -1]) { let x = 0.72; box(out, s * x - 0.03, s * x + 0.03, y - 0.04, y + 0.04, z - 0.04, z + 0.04, 'chrome', tag + '.collar');
        for (const r of plates) { x += 0.05; wheelX(out, s * x, y, z, r, 0.045, 14, 'cast', 'chrome', 0.035, tag + '.plate'); } }
    }

    const gymDumbbellRack = piece('gymDumbbellRack', 'prop.nmc_gym_dumbbell_rack', 'A dumbbell rack (free weights)', [-1.05, 1.05, -0.35, 0.35], (out) => {
      for (const x of [-1.0, 1.0]) { stick(out, [x, -0.32, 0], [x, -0.12, 0.85], 0.06, 'cast', 'frame'); stick(out, [x, 0.32, 0], [x, 0.12, 0.85], 0.06, 'cast', 'frame'); box(out, x - 0.03, x + 0.03, -0.34, 0.34, 0, 0.04, 'cast', 'foot'); }
      box(out, -1.0, 1.0, -0.28, 0.02, 0.76, 0.8, 'cast', 'tray.upper'); box(out, -1.0, 1.0, 0.0, 0.3, 0.38, 0.42, 'cast', 'tray.lower');
      for (const [yc, z, r0] of [[-0.13, 0.8, 0.055], [0.15, 0.42, 0.085]]) for (let k = 0; k < 5; k++) { const x = -0.8 + k * 0.4, r = r0 + k * 0.008, L = 0.13;
        stick(out, [x, yc - L / 2, z + r], [x, yc + L / 2, z + r], 0.035, 'chrome', 'db.handle'); for (const s of [1, -1]) wheelY(out, x, yc + s * (L / 2 + 0.04), z + r, r, 0.07, 6, 'cast', null, 0, 'db.head'); }
      return { use: [0, 0.75, 0] }; }, 'A two-tier rack of hex dumbbells, ten pairs, light at the top.');
    const gymBarbell = piece('gymBarbell', 'prop.nmc_gym_barbell', 'A barbell and plates on the floor', [-1.15, 1.15, -0.5, 0.5], (out) => {
      barbell(out, 0, 0.225, [0.225, 0.17], 'barbell');
      for (const [x, y, r, n] of [[0.35, 0.42, 0.17, 2], [-0.45, -0.38, 0.11, 3]]) for (let k = 0; k < n; k++) { cyl(out, x, y, k * 0.05, k * 0.05 + 0.045, r, r, 14, 'cast', 'plate.flat'); cyl(out, x, y, k * 0.05 + 0.046, k * 0.05 + 0.047, 0.035, 0.035, 8, 'chrome', 'plate.hole'); }
      return { use: [0, 0.6, 0] }; }, 'An Olympic bar loaded with two plates a side, and loose plates stacked by it.');
    const gymPlateTree = piece('gymPlateTree', 'prop.nmc_gym_plate_tree', 'A plate tree', [-0.35, 0.35, -0.35, 0.35], (out) => {
      box(out, -0.32, 0.32, -0.32, 0.32, 0, 0.05, 'cast', 'base'); box(out, -0.04, 0.04, -0.04, 0.04, 0.05, 1.25, 'cast', 'post');
      for (const [z, r] of [[0.32, 0.225], [0.78, 0.17], [1.12, 0.11]]) for (const s of [1, -1]) { stick(out, [0, 0, z], [0.26 * s, 0, z + 0.04], 0.04, 'chrome', 'peg');
        for (let k = 0; k < 2; k++) wheelX(out, s * (0.1 + k * 0.05), 0, z + 0.02, r, 0.045, 14, 'cast', 'chrome', 0.035, 'plate'); }
      return { use: [0, 0.6, 0] }; }, 'A plate tree: three sizes of iron plate, two a peg each side.');
    function benchBody(out, y0, y1) { box(out, -0.14, 0.14, y0, y1, 0.36, 0.46, 'red', 'bench.pad'); box(out, -0.05, 0.05, y0 + 0.1, y1 - 0.1, 0.2, 0.36, 'cast', 'bench.rail');
      for (const y of [y0 + 0.12, y1 - 0.12]) { box(out, -0.04, 0.04, y - 0.03, y + 0.03, 0.04, 0.36, 'cast', 'bench.leg'); box(out, -0.24, 0.24, y - 0.04, y + 0.04, 0, 0.05, 'cast', 'bench.foot'); } }
    const gymBench = piece('gymBench', 'prop.nmc_gym_bench', 'A flat bench', [-0.25, 0.25, -0.62, 0.62], (out) => { benchBody(out, -0.6, 0.6); return { use: [0.45, 0, 0] }; }, 'A flat weight bench, red vinyl on a steel frame.');
    const gymBenchPress = piece('gymBenchPress', 'prop.nmc_gym_bench_press', 'A bench press (gym_equipment.bench_press)', [-0.5, 0.5, -1.0, 1.0], (out) => {
      benchBody(out, -0.75, 0.6);
      for (const s of [1, -1]) { const x = 0.55 * s; box(out, x - 0.035, x + 0.035, -0.83, -0.76, 0.0, 1.2, 'cast', 'upright'); box(out, x - 0.035, x + 0.035, -0.95, -0.6, 0, 0.05, 'cast', 'upright.foot');
        box(out, x - 0.04, x + 0.04, -0.76, -0.68, 1.02, 1.08, 'cast', 'jhook'); }
      stick(out, [-0.55, -0.8, 0.06], [0.55, -0.8, 0.06], 0.05, 'cast', 'brace');
      barbell(out, -0.72, 1.1, [0.225, 0.17], 'barbell');
      return { use: [0, -0.2, 0.46], equipment: 'gym_equipment.bench_press' }; }, 'The bench press: bench, uprights and a loaded bar on the hooks. Footprint 1 x 2 tiles (its Def), the bar overhangs.');
    const gymSquatRack = piece('gymSquatRack', 'prop.nmc_gym_squat_rack', 'A squat rack (gym_equipment.squat_rack)', [-1.0, 1.0, -1.0, 1.0], (out) => {
      flat(out, -1.0, 1.0, -0.95, 0.95, 0.02, 'ptwood', 0, 'platform', 'boards'); box(out, -1.0, 1.0, -0.95, 0.95, 0, 0.02, 'ptwood', 'platform.edge', { noTop: true });
      for (const x of [-0.6, 0.6]) for (const y of [-0.55, 0.55]) box(out, x - 0.04, x + 0.04, y - 0.04, y + 0.04, 0.02, 2.25, 'cast', 'upright');
      for (const z of [2.2, 0.06]) { for (const x of [-0.6, 0.6]) box(out, x - 0.035, x + 0.035, -0.55, 0.55, z - 0.04, z + 0.04, 'cast', 'frame'); box(out, -0.6, 0.6, -0.59, -0.51, z - 0.04, z + 0.04, 'cast', 'frame'); }
      stick(out, [-0.64, 0.55, 2.12], [0.64, 0.55, 2.12], 0.045, 'chrome', 'pullbar');
      for (const x of [-0.6, 0.6]) box(out, x - 0.03, x + 0.03, -0.55, 0.6, 0.6, 0.66, 'chrome', 'safety');
      for (const x of [-0.6, 0.6]) box(out, x - 0.04, x + 0.04, 0.59, 0.66, 1.32, 1.38, 'cast', 'jhook');
      barbell(out, 0.63, 1.41, [0.225, 0.225], 'barbell');
      return { use: [0, 0.2, 0.02], equipment: 'gym_equipment.squat_rack' }; }, 'A power rack on a timber platform, safeties at 0.6 m, a loaded bar on the hooks, a pull-up bar across the front. 2 x 2 tiles (its Def).');
    const gymRowingMachine = piece('gymRowingMachine', 'prop.nmc_gym_rowing_machine', 'A rowing machine (gym_equipment.rowing_machine)', [-0.32, 0.32, -1.3, 1.35], (out) => {
      box(out, -0.06, 0.06, -1.2, 0.95, 0.28, 0.34, 'alum', 'rail'); box(out, -0.3, 0.3, -1.25, -1.15, 0, 0.06, 'cast', 'foot.rear'); stick(out, [0, -1.2, 0.06], [0, -1.15, 0.28], 0.06, 'cast', 'leg.rear');
      box(out, -0.32, 0.32, 1.12, 1.24, 0, 0.06, 'cast', 'foot.front');
      wheelX(out, 0, 1.08, 0.46, 0.27, 0.36, 14, 'cast', 'galv', 0.1, 'flywheel'); for (const s of [1, -1]) wheelX(out, 0.185 * s, 1.08, 0.46, 0.28, 0.02, 14, 'galv', null, 0, 'flywheel.cage');
      stick(out, [0, 0.95, 0.6], [0, 0.78, 0.98], 0.04, 'cast', 'monitor.arm'); box(out, -0.1, 0.1, 0.72, 0.8, 0.95, 1.1, 'cast', 'monitor');
      for (const s of [1, -1]) F(out, [[0.04 * s, 0.6, 0.3], [0.19 * s, 0.6, 0.3], [0.19 * s, 0.72, 0.5], [0.04 * s, 0.72, 0.5]], 'cast', 0.1, 'footplate');
      stick(out, [-0.22, 0.86, 0.56], [0.22, 0.86, 0.56], 0.045, 'cast', 'handle'); box(out, -0.17, 0.17, -0.4, -0.08, 0.34, 0.42, 'cast', 'seat');
      return { use: [0, -0.25, 0.42], equipment: 'gym_equipment.rowing_machine' }; }, 'A fan rower, 2.5 m long (1 x 3 tiles, its Def).');
    const gymExerciseBike = piece('gymExerciseBike', 'prop.nmc_gym_exercise_bike', 'An exercise bike', [-0.3, 0.3, -0.55, 0.55], (out) => {
      for (const y of [-0.45, 0.45]) box(out, -0.27, 0.27, y - 0.05, y + 0.05, 0, 0.07, 'cast', 'stabiliser');
      stick(out, [0, -0.45, 0.07], [0, 0.0, 0.35], 0.07, 'trim', 'frame'); stick(out, [0, 0.45, 0.07], [0, 0.0, 0.35], 0.07, 'trim', 'frame');
      wheelX(out, 0, 0.3, 0.36, 0.25, 0.08, 14, 'cast', 'chrome', 0.06, 'flywheel'); F(out, [[0.045, 0.06, 0.3], [0.045, 0.3, 0.64], [0.045, 0.56, 0.32], [0.045, 0.3, 0.1]], 'red', 0.1, 'flywheel.guard');
      stick(out, [0, 0.0, 0.35], [0, -0.22, 0.92], 0.06, 'trim', 'seatpost'); box(out, -0.12, 0.12, -0.34, -0.12, 0.92, 1.0, 'cast', 'seat');
      stick(out, [0, 0.06, 0.35], [0, 0.3, 1.05], 0.06, 'trim', 'stem'); stick(out, [-0.24, 0.32, 1.06], [0.24, 0.32, 1.06], 0.04, 'cast', 'bars'); box(out, -0.1, 0.1, 0.34, 0.42, 1.05, 1.17, 'cast', 'console');
      for (const s of [1, -1]) { stick(out, [0.07 * s, 0.0, 0.35], [0.07 * s, 0.1 * s, 0.35 + 0.12 * s], 0.035, 'cast', 'crank'); const px = 0.07 * s + 0.05 * s, py = 0.1 * s; box(out, px - 0.05, px + 0.05, py - 0.04, py + 0.04, 0.33 + 0.12 * s, 0.36 + 0.12 * s, 'cast', 'pedal'); }
      return { use: [0, -0.23, 1.0] }; }, 'An upright exercise bike, white frame and a red flywheel guard.');
    const gymHeavyBag = piece('gymHeavyBag', 'prop.nmc_gym_heavy_bag', 'A heavy bag on its stand', [-0.6, 0.6, -0.65, 0.6], (out) => {
      for (const [a, b] of [[[-0.55, -0.6], [0.55, -0.6]], [[-0.55, -0.6], [-0.55, 0.55]], [[0.55, -0.6], [0.55, 0.55]]]) stick(out, [a[0], a[1], 0.04], [b[0], b[1], 0.04], 0.07, 'cast', 'base');
      stick(out, [0, -0.6, 0.04], [0, -0.6, 2.3], 0.08, 'cast', 'upright'); for (const s of [1, -1]) stick(out, [0.55 * s, -0.6, 0.04], [0, -0.6, 1.2], 0.05, 'cast', 'brace');
      stick(out, [0, -0.6, 2.25], [0, 0.05, 2.25], 0.07, 'cast', 'arm'); for (const s of [1, -1]) wheelX(out, 0.6 * s, 0.4, 0.2, 0.17, 0.05, 12, 'cast', 'chrome', 0.035, 'base.plate');
      for (let k = 0; k < 3; k++) stick(out, [0, 0.05, 2.21], [0.07 * (k - 1), 0.05, 1.82], 0.025, 'iron', 'chain');
      cyl(out, 0, 0.05, 0.62, 1.8, 0.18, 0.18, 12, 'brown', 'bag'); cyl(out, 0, 0.05, 1.8, 1.84, 0.18, 0.14, 12, 'cast', 'bag.cap'); cyl(out, 0, 0.05, 1.3, 1.34, 0.185, 0.185, 12, 'cast', 'bag.band');
      return { use: [0, 0.6, 0] }; }, 'A brown leather heavy bag on a free-standing stand, plates on its feet.');
    const gymMats = piece('gymMats', 'prop.nmc_gym_mats', 'Exercise mats (one laid out, a folded stack)', [-1.0, 1.45, -0.5, 0.5], (out) => {
      boxX(out, -1.0, 0.8, -0.45, 0.45, 0, 0.04, 'canvasB', 'mat', null, 'strip');
      for (let k = 0; k < 4; k++) box(out, 0.95, 1.45, -0.45, 0.45, k * 0.05, k * 0.05 + 0.045, 'canvasB', 'mat.folded');
      return { use: [-0.1, 0, 0.04] }; }, 'Blue folding mats: one laid out for floor work, four folded on the stack.');
    const gymWallMirror = piece('gymWallMirror', 'prop.nmc_gym_wall_mirror', 'A wall mirror (3 m)', [-1.55, 1.55, -0.08, 0.06], (out) => {
      // the frame 12 cm deep, so its top shows two pixels at every facing; the glass sits on its face inside a 5 cm border
      box(out, -1.55, 1.55, -0.08, 0.04, 0.32, 2.18, 'alum', 'frame'); pY(out, 0.045, 1, -1.5, 1.5, 0.37, 2.13, 'chrome', 0.1, 'mirror', 'mirror');
      box(out, -1.55, 1.55, -0.08, 0.02, 0.0, 0.1, 'cast', 'skirting');
      return { wall: '-y', note: 'hangs on the wall behind it (-y); its pivot is the wall’s foot' }; }, 'A 3 m gym mirror, bottom edge 0.35 m up, on an aluminium frame over a black skirting. Back to a wall.', null, 'floor, back to a wall (-y)');
    const gymLockers = piece('gymLockers', 'prop.nmc_gym_lockers', 'Changing-room lockers and bench', [-0.98, 0.98, -0.47, 0.8], (out) => {
      box(out, -0.96, 0.96, -0.46, -0.02, 0, 0.1, 'cast', 'plinth');
      box(out, -0.95, 0.95, -0.46, -0.01, 0.1, 1.9, 'green', 'locker.bank');
      for (let k = 0; k < 5; k++) { const x0 = -0.95 + k * 0.38, x1 = x0 + 0.38; pY(out, -0.004, 1, x0 + 0.014, x1 - 0.014, 0.13, 1.87, 'green', 0.12, 'locker.door');
        pY(out, 0.0, 1, x0 + 0.03, x1 - 0.03, 1.55, 1.82, 'green', -0.1, 'locker.vent', 'louvre'); pY(out, 0.0, 1, x0 + 0.03, x1 - 0.03, 0.2, 0.42, 'green', -0.1, 'locker.vent', 'louvre');
        box(out, x1 - 0.09, x1 - 0.05, 0.0, 0.03, 1.0, 1.14, 'chrome', 'locker.handle'); box(out, x0 + 0.12, x1 - 0.12, 0.0, 0.01, 1.32, 1.38, 'lineW', 'locker.number'); }
      boxX(out, -0.9, 0.9, 0.42, 0.76, 0.41, 0.45, 'wood', 'bench', null, 'strip'); for (const x of [-0.75, 0.75]) box(out, x - 0.03, x + 0.03, 0.45, 0.73, 0, 0.41, 'cast', 'bench.leg');
      return { use: [0, 0.55, 0], wall: '-y' }; }, 'Five full-height green lockers (louvred, a handle and a blank number plate each) with a slatted bench. Back to a wall.', null, 'floor, back to a wall (-y)');
    const gymShowerStalls = piece('gymShowerStalls', 'prop.nmc_gym_shower_stalls', 'Shower stalls (three)', [-1.5, 1.5, -1.1, 0.1], (out) => {
      boxX(out, -1.5, 1.5, -1.1, -1.0, 0, 2.15, 'tile', 'wall.back', 'tile');
      flat(out, -1.45, 1.45, -1.0, 0.0, 0.02, 'tile', -0.5, 'tray', 'tile'); box(out, -1.5, 1.5, -0.04, 0.04, 0, 0.08, 'tile', 'curb');
      for (let k = 0; k < 4; k++) { const x = -1.5 + k * 1.0; box(out, x - 0.03, x + 0.03, -1.0, -0.08, 0.16, 1.95, 'propane', 'partition'); stick(out, [x, -0.12, 0], [x, -0.12, 0.16], 0.04, 'chrome', 'partition.leg'); }
      for (let k = 0; k < 3; k++) { const xc = -1.0 + k * 1.0;
        cyl(out, xc, -0.5, 0.025, 0.03, 0.05, 0.05, 8, 'cast', 'drain');
        stick(out, [xc, -1.0, 1.4], [xc, -1.0, 1.88], 0.035, 'chrome', 'pipe'); stick(out, [xc, -1.0, 1.88], [xc, -0.82, 1.92], 0.035, 'chrome', 'arm'); cyl(out, xc, -0.8, 1.84, 1.92, 0.06, 0.08, 8, 'chrome', 'head');
        box(out, xc - 0.06, xc + 0.06, -1.0, -0.96, 1.05, 1.15, 'chrome', 'valve');
        stick(out, [xc - 0.47, -0.02, 1.98], [xc + 0.47, -0.02, 1.98], 0.03, 'chrome', 'rod');
        // the curtain, pulled half across, in pleats
        const open = pick(k, 3, 3) * 0.12 + 0.3, xl = xc + 0.47, xr = xl - (0.94 - open);
        pY(out, -0.02, 1, xr, xl, 0.4, 1.95, 'canvasB', 0.1, 'curtain'); box(out, xr, xl, -0.04, 0.0, 0.36, 0.4, 'canvasB', 'curtain.hem'); }
      return { stalls: [[-1.0, -0.5, 0], [0, -0.5, 0], [1.0, -0.5, 0]], wall: '-y', note: 'each stall is a WashStation spot (Data/Resources/WashStations/Shower.asset is the existing wash Def)' }; },
      'Three tiled stalls behind phenolic partitions, a curtain each pulled partway, the heads and valves on the back wall. Back to a wall.', null, 'floor, back to a wall (-y)');
    const gymTreadmill = piece('gymTreadmill', 'prop.nmc_gym_treadmill', 'A treadmill (gym_equipment.treadmill)', [-0.42, 0.42, -0.95, 1.0], (out) => {
      box(out, -0.38, 0.38, -0.92, 0.7, 0.06, 0.2, 'cast', 'deck'); FX(out, [[-0.26, -0.9, 0.205], [0.26, -0.9, 0.205], [0.26, 0.62, 0.205], [-0.26, 0.62, 0.205]], 'tyre', 0, 'belt', 'slats');
      for (const s of [1, -1]) box(out, 0.27 * s - 0.1, 0.27 * s + 0.1, -0.92, 0.66, 0.2, 0.23, 'trim', 'deck.rail');
      box(out, -0.38, 0.38, 0.6, 0.98, 0.06, 0.34, 'trim', 'hood');
      for (const s of [1, -1]) { stick(out, [0.36 * s, 0.8, 0.3], [0.36 * s, 0.66, 1.18], 0.06, 'cast', 'upright'); stick(out, [0.36 * s, 0.7, 1.0], [0.36 * s, 0.25, 1.0], 0.04, 'cast', 'rail'); }
      box(out, -0.38, 0.38, 0.62, 0.74, 1.14, 1.34, 'cast', 'console'); box(out, -0.22, 0.22, 0.6, 0.62, 1.2, 1.3, 'tote', 'console.screen', { em: 'win' });
      return { use: [0, -0.2, 0.2], equipment: 'gym_equipment.treadmill' }; }, 'A treadmill, 1 x 2 tiles (its Def). The console glows with o.lit.');
    const gymPullUpBar = piece('gymPullUpBar', 'prop.nmc_gym_pull_up_bar', 'A pull-up bar on the wall (gym_equipment.pull_up_bar)', [-0.5, 0.5, -0.08, 0.6], (out) => {
      for (const s of [1, -1]) { box(out, 0.48 * s - 0.06, 0.48 * s + 0.06, -0.08, -0.04, 1.95, 2.5, 'cast', 'plate'); stick(out, [0.48 * s, -0.04, 2.45], [0.48 * s, 0.5, 2.3], 0.06, 'cast', 'bracket'); stick(out, [0.48 * s, -0.04, 2.0], [0.48 * s, 0.45, 2.28], 0.05, 'cast', 'brace'); }
      stick(out, [-0.55, 0.5, 2.3], [0.55, 0.5, 2.3], 0.045, 'chrome', 'bar');
      boxX(out, -0.3, 0.3, 0.1, 0.55, 0, 0.45, 'ptwood', 'step', 'boards');
      return { use: [0, 0.4, 0.45], wall: '-y', equipment: 'gym_equipment.pull_up_bar' }; }, 'A wall-mounted pull-up bar at 2.3 m and a step box under it. 1 x 1 tile (its Def). Back to a wall.', null, 'floor, back to a wall (-y)');
    const gymGripTrainer = piece('gymGripTrainer', 'prop.nmc_gym_grip_trainer', 'A grip board (gym_equipment.grip_trainer)', [-0.45, 0.45, -0.08, 0.3], (out) => {
      box(out, -0.42, 0.42, -0.08, 0.02, 1.05, 1.95, 'wood', 'board');   // 10 cm deep: its top shows at every facing
      for (const [x, z] of [[-0.25, 1.75], [0.25, 1.75], [-0.25, 1.45], [0.25, 1.45]]) { stick(out, [x, 0.02, z], [x, 0.1, z], 0.05, 'cast', 'peg'); cyl(out, x, 0.12, z - 0.06, z + 0.06, 0.06, 0.06, 8, 'cast', 'peg.ball'); }
      box(out, -0.42, 0.42, -0.08, 0.16, 1.0, 1.05, 'wood', 'shelf');
      for (let k = 0; k < 3; k++) { const x = -0.25 + k * 0.25; stick(out, [x - 0.04, 0.02, 1.06], [x - 0.04, 0.12, 1.14], 0.035, 'red', 'gripper'); stick(out, [x + 0.04, 0.02, 1.06], [x + 0.04, 0.12, 1.14], 0.035, 'red', 'gripper'); }
      stick(out, [0, 0.2, 0.95], [0, 0.2, 0.55], 0.02, 'rope', 'roller.rope'); stick(out, [-0.2, 0.2, 0.95], [0.2, 0.2, 0.95], 0.05, 'wood', 'roller'); wheelX(out, 0, 0.2, 0.5, 0.11, 0.04, 12, 'cast', 'chrome', 0.03, 'roller.plate');
      return { use: [0, 0.5, 0], wall: '-y', equipment: 'gym_equipment.grip_trainer' }; }, 'A pegboard of grip balls, a shelf of hand grippers and a wrist roller. 1 x 1 tile (its Def). Back to a wall.', null, 'floor, back to a wall (-y)');
    const gymSkippingRope = piece('gymSkippingRope', 'prop.nmc_gym_skipping_rope', 'A skipping spot (gym_equipment.skipping_rope)', [-0.5, 0.5, -0.08, 1.0], (out) => {
      flat(out, -0.5, 0.5, 0.0, 1.0, 0.015, 'rubber', 0.3, 'spot'); box(out, -0.5, 0.5, 0.0, 1.0, 0, 0.015, 'rubber', 'spot.edge', { noTop: true });
      box(out, -0.06, 0.06, -0.08, -0.04, 1.6, 1.75, 'cast', 'hook.plate'); stick(out, [0, -0.04, 1.7], [0, 0.06, 1.72], 0.03, 'cast', 'hook');
      for (const s of [1, -1]) { const pts = []; for (let k = 0; k <= 8; k++) { const t = k / 8; pts.push([s * 0.13 * Math.sin(t * Math.PI), 0.06, 1.7 - 0.85 * Math.sin(t * Math.PI / 2)]); } wire(out, pts, 0.03, 'red', 'rope'); box(out, s * 0.03 - 0.02, s * 0.03 + 0.02, 0.04, 0.08, 0.72, 0.86, 'cast', 'rope.handle'); }
      return { use: [0, 0.5, 0.015], wall: '-y', equipment: 'gym_equipment.skipping_rope' }; }, 'A skipping rope on a wall hook over a square of rubber flooring to skip on. 1 x 1 tile (its Def).', null, 'floor, back to a wall (-y)');

    const pieces = { gymHall, gymDumbbellRack, gymBarbell, gymPlateTree, gymBench, gymBenchPress, gymSquatRack, gymRowingMachine, gymExerciseBike, gymHeavyBag, gymMats, gymWallMirror, gymLockers, gymShowerStalls, gymTreadmill, gymPullUpBar, gymGripTrainer, gymSkippingRope };
    for (const k of Object.keys(pieces)) NF.PIECES[k] = pieces[k];
    return Object.keys(pieces);
  }

  const ERA = 'contemporary';   // a newer block hall: LED goosenecks over a painted board (the 12-05 era ruling)
  const API = { VERSION, ERA, install };
  root.NmcGym = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
