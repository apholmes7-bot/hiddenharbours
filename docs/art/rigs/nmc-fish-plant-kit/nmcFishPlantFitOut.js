/* NINE MILE CREEK FISH PLANT FIT-OUT KIT (globalThis.NmcFishPlantFitOut), 1.1.0, 2026-12-05 (1.0.0, 2026-12-03).
   The plant's interior working pieces, the ones no furniture or kit set already draws:
     the gutting table, the fillet table, the canning line run and its filler-seamer, the retorts, the cases and the can
     stack, the flake ice bin, the platform scale, the trench drain and the floor drain, the time clock, the staff lockers,
     and the lunch table.
   1.1.0 (append-only, owner ruling 12-05, round 11): the shell blocks 1.0.0 left greybox: the safety rail, the office
     counter, the reception bench, the packing table, the cold store door, the dry store rack and the staff wash's stall.
   The kitchen fixtures (fridge, sink, stove, microwave, basin, toilet) are the furniture kit's and the fish totes the catch
   storage kit's; the court's tubs and boxes are the plant kit's own toteStack. None is redrawn here.

   Built the way the community hall is (nmc-community-hall-kit/nmcCommunityHall.js), and drawn THROUGH the fish plant kit:
   this file has no rasteriser, no camera and no colour of its own. Load weatherSky.js and coastalPass.js (the set pieces
   kit's lib copies), then nmcFishPlant.js (1.1.0 or later), then this file: loaded after the plant kit it installs itself (a
   host that only runs the kit's scripts in order, as the editor's set-piece baker does, needs nothing more); a host that loads
   it first calls NmcFishPlantFitOut.install(NmcFishPlant) once the plant kit is in. Install is idempotent. It registers the
   pieces below in NmcFishPlant.PIECES (NmcFishPlant.KEYS stays the plant's own eight), and every render, frame, anchor and gameplay call goes through
   the plant kit's API (same light, same camera, same 32 px = 1 m). Every material is a plant kit ramp, so the floor of
   the cutaway and the machines on it come off one ladder. No dither, no keyline: textures only move a face one band.

   THE FRAME. The plant kit's: local +x right, +y the show face (dir 4: it faces south, toward the camera), +z up, the
   pivot on the ground under the piece's centre. Wall pieces (the time clock) stand on the wall plane y = 0 and come out
   along +y; their pivot is the wall's foot under them. Every piece bakes at all eight facings, so a piece can stand
   against any wall; dir 4 is the one that faces the camera from a north wall (the owner's "fixtures on north walls").

   HONESTY. Set dressing only: no piece holds stock, shows a fill level it does not have, or moves goods. The cans on the
   line and the cases on the pallet are pictures of a working shift, not inventory; the brief's storage caps are the
   Economy model's (docs/design/nmc-fish-plant-key-scene-brief.md section 4).

   NO WHARF CONVEYOR. Site A is inland and truck-fed, and the owner dropped the wharf conveyor (ruling of 12-05). A draft of
   this kit drew one as structure.nmc_plant_conveyor; it never shipped, and that id is not to be reused. */
(function (root) {
  'use strict';
  const VERSION = '1.1.0';
  const fr1 = (x, p) => ((x / p) % 1 + 1) % 1;
  const hash2 = (a, b) => { let h = Math.imul(a + 7, 374761393) ^ Math.imul(b + 3, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return (h ^ (h >>> 16)) >>> 0; };
  const rect = (x0, y0, x1, y1) => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];

  function install(NF) {
    if (!NF || !NF.helpers) throw new Error('NmcFishPlantFitOut.install needs NmcFishPlant (load nmcFishPlant.js first)');
    if (!/^1\.([1-9]|\d\d)/.test(NF.VERSION)) throw new Error('NmcFishPlantFitOut needs NmcFishPlant 1.1.0 or later, not ' + NF.VERSION);
    if (NF.PIECES.plantGutTable && NF.PIECES.plantGutTable.kit === 'NmcFishPlantFitOut ' + VERSION) return KEYS.slice();
    const { F, FT, box, boxT, stick, cyl, panelX, panelY, flat, allMats } = NF.helpers, TEX = NF.TEX;
    // textures this kit adds to the plant kit's table (each moves a face by one band, never a speckle under 3 px)
    Object.assign(TEX, {
      // a drain grate's bars, 0.1 m pitch (3 px) across the run
      bars: (u, v) => fr1(u, 0.1) < 0.36 ? -1 : 0,
      // flake ice: lumps of 0.16 m (5 px), one in five a band down
      flake: (u, v) => hash2(Math.floor(u / 0.16), Math.floor(v / 0.16)) % 5 === 0 ? -1 : 0,
      // a row of cans at the pixel's own pitch: a can is 0.09375 m (3 px), so each can is two light pixels and a dark seam.
      // Cans are drawn as runs with this on them, never one by one: a 6-sided can 2.7 px across bakes to noise
      canRows: (u, v) => fr1(u, 0.09375) < 0.34 ? -1 : 0,
      // a slatted bench or pallet deck: 0.1 m slats, 0.03 m gaps
      slats3: (u, v) => fr1(u, 0.13) < 0.24 ? -1 : 0,
      // 1.1.0: a PVC strip curtain, 0.2 m strips (6 px), one dark pixel where two overlap
      strips: (u, v) => fr1(u, 0.2) < 0.16 ? -1 : 0,
    });
    const P = {};
    const legs = (out, xs, ys, z0, z1, w, mat, tag) => { for (const x of xs) for (const y of ys) box(out, x - w / 2, x + w / 2, y - w / 2, y + w / 2, z0, z1, mat, tag); };
    const can = (out, x, y, z, tag, label) => { cyl(out, x, y, z, z + 0.105, 0.042, 0.042, 6, 'alum', tag); if (label) cyl(out, x, y, z + 0.022, z + 0.082, 0.044, 0.044, 6, label, tag + '.label', true); };
    // a flat n-gon on the plane z (a round grate, a gauge seen from above)
    const disc = (out, cx, cy, z, r, n, mat, b, tag, tex) => { const v = []; for (let k = 0; k < n; k++) { const a = (k + 0.5) / n * 2 * Math.PI; v.push([cx + r * Math.cos(a), cy + r * Math.sin(a), z]); } if (tex) FT(out, v, mat, b, tag, tex); else F(out, v, mat, b, tag); };
    // a flat n-gon on a +y facing plane (a clock face, a gauge on a front)
    const discY = (out, cx, y, cz, r, n, mat, b, tag, em) => { const v = []; for (let k = 0; k < n; k++) { const a = -(k + 0.5) / n * 2 * Math.PI; v.push([cx + r * Math.cos(a), y, cz + r * Math.sin(a)]); } F(out, v, mat, b, tag, em); };
    const ret = (out, A, notes) => ({ faces: out, mats: allMats(out), anchors: A || {} });

    /* GUTTING TABLE (prop.nmc_plant_gut_table). Where the round fish are headed and gutted before the fillet line: a 2.4 x 0.9 m
       stainless table at 0.9 m with a lipped top, a gut trough along its back with a chute off its west end into an offal tub,
       two white cutting boards, and a spray bar on two risers over the trough. o.len the table's length (1.8 to 3.6). */
    P.plantGutTable = { id: 'prop.nmc_plant_gut_table', name: 'Gutting table', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => [rect(-s.len / 2 - 0.72, -0.5, s.len / 2 + 0.05, 0.5)], defaults: { len: 2.4 },
      build(o) { const out = [], L = Math.max(1.8, Math.min(3.6, +o.len || 2.4)), x0 = -L / 2, x1 = L / 2, y0 = -0.45, y1 = 0.45, H = 0.9;
        legs(out, [x0 + 0.08, x1 - 0.08], [y0 + 0.08, y1 - 0.08], 0, H - 0.06, 0.05, 'galv', 'leg'); if (L > 2.5) legs(out, [0], [y0 + 0.08, y1 - 0.08], 0, H - 0.06, 0.05, 'galv', 'leg');
        for (const y of [y0 + 0.08, y1 - 0.08]) stick(out, [x0 + 0.08, y, 0.2], [x1 - 0.08, y, 0.2], 0.035, 'galv', 'rail');
        box(out, x0, x1, y0, y1, H - 0.06, H, 'galv', 'top');
        box(out, x0, x1, y1 - 0.03, y1, H, H + 0.05, 'galv', 'lip'); box(out, x0, x1, y0, y0 + 0.03, H, H + 0.12, 'galv', 'lip'); for (const x of [x0, x1 - 0.03]) box(out, x, x + 0.03, y0, y1, H, H + 0.05, 'galv', 'lip');
        flat(out, x0 + 0.06, x1 - 0.04, y0 + 0.05, y0 + 0.3, H + 0.004, 'cast', -1, 'trough'); flat(out, x0 + 0.06, x1 - 0.04, y0 + 0.3, y0 + 0.34, H + 0.006, 'galv', 0, 'trough.edge');
        for (const xb of [x0 + 0.25, x0 + 0.25 + L / 2]) box(out, xb, xb + 0.62, 0.0, 0.38, H, H + 0.025, 'siding', 'board');
        // the chute off the west end, the offal tub under it
        stick(out, [x0 + 0.02, y0 + 0.17, H - 0.02], [x0 - 0.36, y0 + 0.2, 0.66], 0.2, 'galv', 'chute');
        cyl(out, x0 - 0.42, y0 + 0.24, 0, 0.6, 0.27, 0.3, 12, 'orange', 'offal.tub', true); cyl(out, x0 - 0.42, y0 + 0.24, 0.5, 0.52, 0.27, 0.27, 12, 'rust', 'offal.tub.inside');
        // the spray bar over the trough
        for (const x of [x0 + 0.06, x1 - 0.06]) stick(out, [x, y0 + 0.02, H + 0.1], [x, y0 + 0.02, H + 0.62], 0.04, 'galv', 'spray.riser');
        stick(out, [x0 + 0.06, y0 + 0.02, H + 0.6], [x1 - 0.06, y0 + 0.02, H + 0.6], 0.04, 'galv', 'spray.bar');
        for (let k = 1; k <= 3; k++) { const x = x0 + L * k / 4; stick(out, [x, y0 + 0.02, H + 0.6], [x, y0 + 0.14, H + 0.48], 0.03, 'galv', 'spray.nozzle'); }
        stick(out, [x1 - 0.06, y0 + 0.02, H + 0.62], [x1 + 0.0, y0 - 0.02, 0.05], 0.035, 'yellow', 'spray.hose');
        return ret(out, { hand: [0, 0.75, 0], worker: [0, 0.8, 0] }); },
      notes: 'Stand it with the worker’s side (+y) on the aisle: the trough and the spray bar are at the back. The offal tub sits off the west (-x) end.' };

    /* FILLET TABLE (prop.nmc_plant_fillet_table). A two-sided fillet line table, 3.0 x 1.2 m at 0.9 m: a stainless top with a
       centre belt between guide rails carrying the cut fillets to packing, three cutting stations a side (white boards, a blue
       tray at each), and a spray manifold over the belt on end posts. o.len 2 to 4.5 m. Two end to end make the brief's line. */
    P.plantFilletTable = { id: 'prop.nmc_plant_fillet_table', name: 'Fillet table', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => [rect(-s.len / 2 - 0.05, -0.65, s.len / 2 + 0.05, 0.65)], defaults: { len: 3.0, stations: 3 },
      build(o) { const out = [], L = Math.max(2, Math.min(4.5, +o.len || 3)), n = Math.max(1, Math.min(5, o.stations | 0 || 3)), x0 = -L / 2, x1 = L / 2, H = 0.9;
        const lx = [x0 + 0.08, 0, x1 - 0.08]; legs(out, lx, [-0.52, 0.52], 0, H - 0.05, 0.05, 'galv', 'leg');
        for (const y of [-0.52, 0.52]) stick(out, [x0 + 0.08, y, 0.2], [x1 - 0.08, y, 0.2], 0.035, 'galv', 'rail');
        box(out, x0, x1, -0.6, 0.6, H - 0.05, H, 'galv', 'top');
        flat(out, x0, x1, -0.15, 0.15, H + 0.012, 'cast', 0, 'belt', 'slats3'); for (const y of [-0.19, 0.15]) box(out, x0, x1, y, y + 0.04, H, H + 0.08, 'galv', 'belt.guide');
        for (const x of [x0 - 0.02, x1 - 0.06]) box(out, x, x + 0.08, -0.17, 0.17, H - 0.12, H + 0.04, 'navy', 'belt.drum');
        for (let k = 0; k < n; k++) { const cx = x0 + L * (k + 0.5) / n;
          for (const s of [-1, 1]) { const ya = s > 0 ? 0.24 : -0.56, yb = s > 0 ? 0.56 : -0.24;
            box(out, cx - 0.26, cx + 0.2, ya, yb, H, H + 0.025, 'siding', 'board');
            box(out, cx + 0.24, cx + 0.24 + 0.28, ya + 0.02, yb - 0.02, H, H + 0.07, 'tote', 'tray'); flat(out, cx + 0.27, cx + 0.49, ya + 0.05, yb - 0.05, H + 0.06, 'navy', -1, 'tray.inside'); } }
        for (const x of [x0 + 0.04, x1 - 0.04]) stick(out, [x, 0, H], [x, 0, H + 0.78], 0.05, 'galv', 'spray.post');
        stick(out, [x0 + 0.04, 0, H + 0.76], [x1 - 0.04, 0, H + 0.76], 0.045, 'galv', 'spray.bar');
        for (let k = 1; k < 2 * n; k += 2) { const x = x0 + L * k / (2 * n); stick(out, [x, 0, H + 0.76], [x, 0, H + 0.62], 0.03, 'galv', 'spray.nozzle'); }
        return ret(out, { stationFront: [x0 + L / (2 * n), 0.9, 0], stationBack: [x0 + L / (2 * n), -0.9, 0], beltIn: [x0, 0, H], beltOut: [x1, 0, H] }); },
      notes: 'Workers stand both long sides; the belt runs west to east (local -x to +x) toward packing. Keep the brief’s 1.5 m aisle clear along each side.' };

    /* CANNING LINE RUN (prop.nmc_plant_can_line). One 4 m module of the can conveyor: a 0.4 m belt at 0.95 m on leg pairs, side
       frames and can guides, and two rows of filled, labelled cans riding it. o.len 2 to 6; o.cans false for an empty belt.
       Three modules end to end with the filler-seamer at their west end are the brief's 12 m line. */
    P.plantCanLine = { id: 'prop.nmc_plant_can_line', name: 'Canning line run', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => [rect(-s.len / 2, -0.32, s.len / 2, 0.32)], defaults: { len: 4.0, cans: true },
      build(o) { const out = [], L = Math.max(2, Math.min(6, +o.len || 4)), x0 = -L / 2, x1 = L / 2, H = 0.95;
        const nl = Math.max(2, Math.round(L / 1.4) + 1); for (let k = 0; k < nl; k++) { const x = x0 + 0.1 + (L - 0.2) * k / (nl - 1);
          for (const y of [-0.22, 0.22]) { box(out, x - 0.03, x + 0.03, y - 0.03, y + 0.03, 0, H - 0.12, 'galv', 'leg'); box(out, x - 0.07, x + 0.07, y - 0.07, y + 0.07, 0, 0.03, 'cast', 'leg.foot'); }
          stick(out, [x, -0.22, 0.35], [x, 0.22, 0.35], 0.03, 'galv', 'leg.tie'); }
        for (const y of [-0.27, 0.23]) box(out, x0, x1, y, y + 0.04, H - 0.14, H + 0.01, 'galv', 'frame');
        flat(out, x0, x1, -0.23, 0.23, H - 0.01, 'cast', 0, 'belt', 'slats3');
        for (const y of [-0.17, 0.17]) { stick(out, [x0, y, H + 0.07], [x1, y, H + 0.07], 0.02, 'galv', 'guide'); for (let k = 0; k < nl; k++) { const x = x0 + 0.1 + (L - 0.2) * k / (nl - 1); stick(out, [x, y > 0 ? 0.25 : -0.25, H], [x, y, H + 0.07], 0.02, 'galv', 'guide.post'); } }
        // the cans: sealed and not yet labelled, two abreast between the guides, in runs of twelve with a two-can gap (a
        // regular gap, so the run reads as cans moving and not as one bar)
        if (o.cans) { const pc = 0.09375, run = 12 * pc, gap = 2 * pc; for (let xa = x0 + 0.12; xa + 4 * pc < x1 - 0.08; xa += run + gap)
          boxT(out, xa, Math.min(xa + run, x1 - 0.08), -0.094, 0.094, H - 0.01, H + 0.095, 'alum', 'can.run', 'canRows'); }
        return ret(out, { feedIn: [x0, 0, H], feedOut: [x1, 0, H] }); },
      notes: 'Belt runs local -x to +x. The cans are a picture of the line running, not stock: a stopped line can be baked with o.cans false.' };

    /* FILLER-SEAMER (prop.nmc_plant_can_seamer). The head of the canning line, 3.0 x 2.4 m (the shell's Filler block): a blue
       machine base, the rotary filler bowl under its product hopper, the seamer turret behind guard glass, the in and out belt
       stubs, a yellow guard rail along the operator's side and a control box with its red stop. */
    P.plantCanSeamer = { id: 'prop.nmc_plant_can_seamer', name: 'Filler-seamer', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [rect(-1.5, -1.0, 1.5, 1.2)], defaults: {},
      build(o) { const out = [], H = 0.95;
        box(out, -1.1, 0.9, -0.7, 0.7, 0, 0.9, 'navy', 'base'); box(out, -1.12, 0.92, -0.72, 0.72, 0, 0.08, 'cast', 'base.plinth');
        cyl(out, -0.45, 0, 0.9, 1.42, 0.55, 0.55, 16, 'galv', 'filler.bowl'); cyl(out, -0.45, 0, 1.42, 1.48, 0.6, 0.6, 16, 'galv', 'filler.rim');
        cyl(out, -0.45, 0, 1.48, 1.62, 0.16, 0.16, 8, 'galv', 'filler.neck', true); cyl(out, -0.45, 0, 1.62, 2.12, 0.18, 0.46, 12, 'galv', 'filler.hopper');
        for (const a of [0.5, 2.6, 4.7]) stick(out, [-0.45 + 0.55 * Math.cos(a), 0.55 * Math.sin(a), 1.48], [-0.45 + 0.4 * Math.cos(a), 0.4 * Math.sin(a), 1.9], 0.04, 'galv', 'filler.stay');
        box(out, 0.2, 0.86, -0.36, 0.36, 0.9, 1.9, 'galv', 'seamer.turret'); box(out, 0.16, 0.9, -0.4, 0.4, 1.9, 1.98, 'navy', 'seamer.cap');
        panelY(out, 0.37, 1, 0.26, 0.8, 1.0, 1.72, 'glass', 0.25, 'seamer.guard'); panelX(out, 0.87, 1, -0.3, 0.3, 1.0, 1.72, 'glass', 0.1, 'seamer.guard');
        for (const [xa, xb] of [[-1.5, -1.1], [0.9, 1.5]]) { box(out, xa, xb, -0.27, 0.27, H - 0.14, H, 'galv', 'stub.frame'); flat(out, xa, xb, -0.2, 0.2, H + 0.002, 'cast', 0, 'stub.belt', 'slats3'); box(out, xa + 0.15, xa + 0.21, -0.2, -0.14, 0, H - 0.14, 'galv', 'stub.leg'); box(out, xa + 0.15, xa + 0.21, 0.14, 0.2, 0, H - 0.14, 'galv', 'stub.leg'); }
        boxT(out, -1.45, -1.45 + 3 * 0.09375, -0.047, 0.047, H, H + 0.105, 'alum', 'can.in', 'canRows'); boxT(out, 0.97, 0.97 + 4 * 0.09375, -0.047, 0.047, H, H + 0.105, 'alum', 'can.out', 'canRows');
        for (const x of [-1.05, 0.0, 0.85]) stick(out, [x, 0.95, 0], [x, 0.95, 1.05], 0.05, 'yellow', 'rail.post'); stick(out, [-1.05, 0.95, 1.05], [0.85, 0.95, 1.05], 0.05, 'yellow', 'rail'); stick(out, [-1.05, 0.95, 0.55], [0.85, 0.95, 0.55], 0.04, 'yellow', 'rail');
        stick(out, [1.2, 0.85, 0], [1.2, 0.85, 1.15], 0.06, 'galv', 'control.post'); box(out, 1.02, 1.38, 0.78, 1.0, 1.15, 1.6, 'alum', 'control.box');
        panelY(out, 1.005, 1, 1.08, 1.32, 1.42, 1.54, 'glass', 0.2, 'control.screen'); box(out, 1.1, 1.18, 1.0, 1.05, 1.22, 1.3, 'red', 'control.stop'); box(out, 1.24, 1.32, 1.0, 1.04, 1.22, 1.3, 'yellow', 'control.start');
        return ret(out, { operator: [0, 1.4, 0], feedIn: [-1.5, 0, H], feedOut: [1.5, 0, H] }); },
      notes: 'Cans enter on the west stub (-x) empty and leave on the east stub filled and seamed, onto the canning line run. The operator works from the guard rail side (+y).' };

    /* RETORTS (prop.nmc_plant_retort). The cookers that sterilise the sealed cans: o.n (1 to 3) vertical retorts, 1.2 m across
       and 2 m tall, banded steel shells on short legs, domed lids with clamp lugs, each lid hung from a davit at the back,
       a gauge and a thermometer on the front, and the steam header along the back with a red valve wheel to each vessel. */
    P.plantRetort = { id: 'prop.nmc_plant_retort', name: 'Retorts', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const n = Math.max(1, Math.min(3, s.n | 0 || 2)), w = n * 1.45; return [rect(-w / 2 - 0.1, -1.05, w / 2 + 0.1, 0.75)]; }, defaults: { n: 2 },
      build(o) { const out = [], n = Math.max(1, Math.min(3, o.n | 0 || 2)), R = 0.6, A = { lights: [] };
        for (let i = 0; i < n; i++) { const cx = (i - (n - 1) / 2) * 1.45, t = 'retort' + (i + 1);
          for (const a of [0.9, 3.0, 5.1]) box(out, cx + 0.48 * Math.cos(a) - 0.04, cx + 0.48 * Math.cos(a) + 0.04, 0.48 * Math.sin(a) - 0.04, 0.48 * Math.sin(a) + 0.04, 0, 0.16, 'cast', t + '.leg');
          cyl(out, cx, 0, 0.14, 1.92, R, R, 16, 'galv', t + '.shell', true); for (const z of [0.45, 1.25]) cyl(out, cx, 0, z, z + 0.07, R + 0.015, R + 0.015, 16, 'iron', t + '.band', true);
          cyl(out, cx, 0, 1.92, 2.0, R + 0.05, R + 0.05, 16, 'galv', t + '.flange'); cyl(out, cx, 0, 2.0, 2.24, R, 0.22, 16, 'galv', t + '.lid'); cyl(out, cx, 0, 2.24, 2.3, 0.12, 0.12, 8, 'cast', t + '.eye');
          for (let k = 0; k < 8; k++) { const a = (k + 0.5) / 8 * 2 * Math.PI; box(out, cx + (R + 0.04) * Math.cos(a) - 0.04, cx + (R + 0.04) * Math.cos(a) + 0.04, (R + 0.04) * Math.sin(a) - 0.04, (R + 0.04) * Math.sin(a) + 0.04, 1.86, 2.04, 'cast', t + '.lug'); }
          box(out, cx - 0.2, cx + 0.02, R - 0.02, R + 0.06, 1.38, 1.6, 'cast', t + '.gauge.body'); discY(out, cx - 0.09, R + 0.065, 1.49, 0.08, 10, 'propane', 0.2, t + '.gauge');
          box(out, cx + 0.12, cx + 0.2, R - 0.02, R + 0.05, 1.1, 1.62, 'alum', t + '.thermometer');
          // the davit and the lid's chain
          const dx = cx + 0.62, dy = -0.82; stick(out, [dx, dy, 0], [dx, dy, 2.75], 0.09, 'galv', t + '.davit'); stick(out, [dx, dy, 2.7], [cx, 0, 2.62], 0.07, 'galv', t + '.davit.arm'); stick(out, [cx, 0, 2.62], [cx, 0, 2.3], 0.02, 'cast', t + '.chain');
          // steam in at the back: a riser off the header, a valve wheel
          stick(out, [cx - 0.25, -0.98, 2.3], [cx - 0.25, -0.98, 0.7], 0.08, 'rust', t + '.steam'); stick(out, [cx - 0.25, -0.98, 0.7], [cx - 0.25, -0.58, 0.7], 0.08, 'rust', t + '.steam');
          cyl(out, cx - 0.25, -0.98, 1.3, 1.34, 0.14, 0.14, 10, 'red', t + '.valve'); }
        const w = n * 1.45; stick(out, [-w / 2, -0.98, 2.3], [w / 2, -0.98, 2.3], 0.12, 'rust', 'header'); for (const x of [-w / 2 + 0.05, w / 2 - 0.05]) stick(out, [x, -0.98, 0], [x, -0.98, 2.3], 0.08, 'galv', 'header.post');
        return ret(out, { operator: [0, 1.2, 0] }); },
      notes: 'Stand the gauges (+y) to the aisle; the steam header runs along the back wall. A 1.45 m pitch between vessels.' };

    /* CASES ON A PALLET (prop.nmc_plant_cases). Finished cans packed: a wooden pallet (1.2 x 1.0 m) under o.tiers (1 to 5) tiers
       of plain brown cases, nine a tier, the printed band on each case's face and a tape line on each top. */
    P.plantCases = { id: 'prop.nmc_plant_cases', name: 'Cases of cans', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [rect(-0.62, -0.52, 0.62, 0.52)], defaults: { tiers: 4 },
      build(o) { const out = [], n = Math.max(1, Math.min(5, o.tiers | 0 || 4)), pz = 0.14;
        pallet(out); const cw = 0.4, cd = 0.333, ch = 0.25;
        for (let k = 0; k < n; k++) for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) { if (k === n - 1 && i === 2 && j === 2) continue;
          const x0 = -0.6 + i * cw, y0 = -0.5 + j * cd, z0 = pz + k * ch;
          box(out, x0 + 0.004, x0 + cw - 0.004, y0 + 0.004, y0 + cd - 0.004, z0, z0 + ch - 0.004, 'board', 'case');
          if (j === 2) panelY(out, y0 + cd - 0.002, 1, x0 + 0.04, x0 + cw - 0.04, z0 + 0.08, z0 + 0.15, hash2(k, i) % 2 ? 'red' : 'tote', 0.1, 'case.band');
          if (k === n - 1 || (k === n - 2 && i === 2 && j === 2)) flat(out, x0 + cw / 2 - 0.025, x0 + cw / 2 + 0.025, y0 + 0.01, y0 + cd - 0.01, z0 + ch - 0.002, 'board', -1, 'case.tape'); }
        return ret(out, { forks: [0, 0.6, 0.07] }); },
      notes: 'Set dressing: a pallet of cases in dry store or dispatch staging. It shows no count and is not stock.' };

    /* CAN STACK (prop.nmc_plant_can_stack). Cans straight off the retorts, cooling: a pallet of o.tiers (1 to 4) tiers of cans
       on brown fibreboard slip sheets, each tier a block of cans showing its rows (canRows: one can every 3 px). */
    P.plantCanStack = { id: 'prop.nmc_plant_can_stack', name: 'Stack of cans', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [rect(-0.62, -0.52, 0.62, 0.52)], defaults: { tiers: 3 },
      build(o) { const out = [], n = Math.max(1, Math.min(4, o.tiers | 0 || 3)), pz = 0.14, th = 0.13;
        pallet(out);
        for (let k = 0; k < n; k++) { const z0 = pz + k * th; box(out, -0.6, 0.6, -0.5, 0.5, z0, z0 + 0.012, 'board', 'sheet');
          boxT(out, -0.58, 0.58, -0.48, 0.48, z0 + 0.012, z0 + th, 'alum', 'tier', 'canRows'); }
        return ret(out, { forks: [0, 0.6, 0.07] }); },
      notes: 'Set dressing: unlabelled cans cooling by the retorts, before labelling and casing. Not stock.' };

    /* FLAKE ICE BIN (prop.nmc_plant_ice_bin). An insulated bin, 1.6 x 1.1 m and 1.0 m high, on steel skids: grey-white panels
       in a frame, its lid swung up and standing at the back, a heap of flake ice inside with a shovel in it, a drain cock low on
       the front. It sits under the ice plant's spout or by the fillet line. */
    P.plantIceBin = { id: 'prop.nmc_plant_ice_bin', name: 'Flake ice bin', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [rect(-0.82, -0.62, 0.82, 0.58)], defaults: {},
      build(o) { const out = [], x0 = -0.8, x1 = 0.8, y0 = -0.55, y1 = 0.55, H = 1.0, wt = 0.07;
        for (const y of [y0 + 0.12, y1 - 0.12]) box(out, x0 + 0.02, x1 - 0.02, y - 0.04, y + 0.04, 0, 0.1, 'galv', 'skid');
        box(out, x0, x1, y1 - wt, y1, 0.1, H, 'propane', 'wall'); box(out, x0, x1, y0, y0 + wt, 0.1, H, 'propane', 'wall'); box(out, x0, x0 + wt, y0, y1, 0.1, H, 'propane', 'wall'); box(out, x1 - wt, x1, y0, y1, 0.1, H, 'propane', 'wall');
        for (const [a, b2, c, d] of [[x0, x1, y1 - 0.02, y1 + 0.005], [x0, x1, y0 - 0.005, y0 + 0.02]]) box(out, a, b2, c, d, H - 0.06, H, 'trim', 'rim');
        for (const x of [x0 - 0.005, x1 - 0.02]) box(out, x, x + 0.025, y0, y1, H - 0.06, H, 'trim', 'rim');
        for (const x of [x0 - 0.005, x1 - 0.02]) for (const y of [y0 - 0.005, y1 - 0.02]) box(out, x, x + 0.025, y, y + 0.025, 0.1, H, 'trim', 'corner');
        flat(out, x0 + wt, x1 - wt, y0 + wt, y1 - wt, 0.72, 'siding', 0, 'ice', 'flake');
        // the heap: four slopes up to a ridge, flake ice
        const zr = 0.95, xa = -0.35, xb = 0.3, yr = -0.05; const hp = [[x0 + wt, y0 + wt, 0.72], [x1 - wt, y0 + wt, 0.72], [x1 - wt, y1 - wt, 0.72], [x0 + wt, y1 - wt, 0.72]];
        FT(out, [hp[3], hp[2], [xb, yr, zr], [xa, yr, zr]], 'siding', 0.1, 'ice.heap', 'flake'); FT(out, [hp[1], hp[0], [xa, yr, zr], [xb, yr, zr]], 'siding', -0.1, 'ice.heap', 'flake');
        FT(out, [hp[2], hp[1], [xb, yr, zr]], 'siding', 0, 'ice.heap', 'flake'); FT(out, [hp[0], hp[3], [xa, yr, zr]], 'siding', -0.2, 'ice.heap', 'flake');
        // the lid, swung up past upright and resting on its stay
        FT(out, [[x1, y0 - 0.02, H], [x0, y0 - 0.02, H], [x0, y0 - 0.2, H + 1.08], [x1, y0 - 0.2, H + 1.08]], 'propane', -0.1, 'lid', 'sheet');
        F(out, [[x0, y0 - 0.06, H], [x1, y0 - 0.06, H], [x1, y0 - 0.24, H + 1.08], [x0, y0 - 0.24, H + 1.08]], 'trim', -0.2, 'lid.back');
        stick(out, [x1 - 0.06, y0 + 0.02, H - 0.1], [x1 - 0.06, y0 - 0.15, H + 0.75], 0.025, 'galv', 'lid.stay');
        // the shovel in the heap, its handle on the rim
        stick(out, [0.25, 0.12, 0.86], [0.55, 0.62, 1.12], 0.04, 'wood', 'shovel.handle'); box(out, 0.08, 0.32, 0.0, 0.2, 0.84, 0.88, 'alum', 'shovel.blade');
        box(out, -0.62, -0.54, y1, y1 + 0.08, 0.16, 0.24, 'cast', 'drain.cock');
        return ret(out, { scoop: [0, 0.85, 0] }); },
      notes: 'The lid stands open at the back (-y); work it from the front (+y). Flake ice only, no fish inside: the fish is the totes’.' };

    /* PLATFORM SCALE (prop.nmc_plant_scale). The intake floor scale (the shell's IntakeScale, 2 x 2 m): a tread-plate deck in a
       yellow frame, 0.1 m proud of the floor with a ramp on the delivery side (+y), its cable to the indicator post at the back
       corner, the indicator head with its readout (it glows when the plant is lit) and a ticket printer. */
    P.plantScale = { id: 'prop.nmc_plant_scale', name: 'Platform scale', defType: 'SetPieceDef', scene: null, layer: 'floor', walk: 'on', mount: 'ground',
      footprints: [rect(0.95, -1.15, 1.35, -0.75)], defaults: {},
      build(o) { const out = [], h = 0.1;
        box(out, -1.0, 1.0, -1.0, 1.0, 0, h - 0.02, 'cast', 'deck.side', { noTop: true });
        flat(out, -0.92, 0.92, -0.92, 0.92, h, 'galv', 0, 'deck', 'tread');
        for (const [a, b2, c, d] of [[-1.0, 1.0, 0.92, 1.0], [-1.0, 1.0, -1.0, -0.92], [-1.0, -0.92, -0.92, 0.92], [0.92, 1.0, -0.92, 0.92]]) flat(out, a, b2, c, d, h + 0.002, 'yellow', 0.1, 'deck.frame');
        FT(out, [[1.0, 1.0, h], [-1.0, 1.0, h], [-1.0, 1.4, 0.004], [1.0, 1.4, 0.004]], 'galv', 0.1, 'ramp', 'tread');
        for (let k = 0; k < 10; k++) flat(out, -1.0 + k * 0.2, -0.8 + k * 0.2, 1.36, 1.4, 0.006, k & 1 ? 'tyre' : 'yellow', 0.1, 'ramp.nose');
        stick(out, [0.98, -0.98, 0.04], [1.15, -0.95, 0.04], 0.03, 'cast', 'cable'); stick(out, [1.15, -0.95, 0], [1.15, -0.95, 1.25], 0.07, 'galv', 'post'); box(out, 1.05, 1.25, -1.05, -0.85, 0, 0.03, 'cast', 'post.foot');
        box(out, 0.92, 1.38, -1.02, -0.86, 1.22, 1.52, 'alum', 'head'); panelY(out, -0.855, 1, 0.98, 1.32, 1.36, 1.46, 'glass', 0.2, 'head.readout');
        box(out, 1.0, 1.3, -0.86, -0.8, 1.24, 1.32, 'cast', 'head.keypad'); box(out, 1.4, 1.62, -1.02, -0.86, 1.22, 1.38, 'alum', 'printer'); flat(out, 1.44, 1.58, -0.94, -0.88, 1.381, 'siding', 0, 'printer.ticket');
        return ret(out, { onScale: [0, 0, h], reader: [0.8, -0.2, 0] }); },
      notes: 'Walk-on: only the indicator post blocks. The delivery side is +y (the ramp); the indicator stands at the back corner, local (+1.15, -0.95).' };

    /* TRENCH DRAIN (prop.nmc_plant_trench_drain). A wet-floor channel: o.len (1 to 6) m of 0.3 m grated trench, its steel frame
       flush in the floor and the floor darkened round it where the hoses run. Floor layer, walk-on. */
    P.plantTrenchDrain = { id: 'prop.nmc_plant_trench_drain', name: 'Trench drain', defType: 'SetPieceDef', scene: null, layer: 'floor', walk: 'on', mount: 'ground',
      footprints: [], defaults: { len: 3.0 },
      build(o) { const out = [], L = Math.max(1, Math.min(6, +o.len || 3)), x0 = -L / 2, x1 = L / 2;
        for (const [a, b2, c, d] of [[x0 - 0.24, x1 + 0.24, -0.34, 0.34], [x0 - 0.12, x1 + 0.12, -0.42, 0.42]]) flat(out, a, b2, c, d, 0.002, 'conc', -1, 'wet');
        flat(out, x0 - 0.04, x1 + 0.04, -0.19, 0.19, 0.004, 'iron', -1, 'frame'); flat(out, x0, x1, -0.15, 0.15, 0.006, 'galv', 0, 'grate', 'bars');
        return ret(out, {}); },
      notes: 'Lay it along the fillet line and the gutting tables, a little off their wet side. Floor layer: draw it under everything.' };

    /* FLOOR DRAIN (prop.nmc_plant_floor_drain). A round point drain: a 0.28 m grate in a steel ring, the floor dished and stained
       round it. Floor layer, walk-on. */
    P.plantFloorDrain = { id: 'prop.nmc_plant_floor_drain', name: 'Floor drain', defType: 'SetPieceDef', scene: null, layer: 'floor', walk: 'on', mount: 'ground',
      footprints: [], defaults: {},
      build(o) { const out = [];
        disc(out, 0, 0, 0.002, 0.5, 12, 'conc', -1, 'wet'); disc(out, 0, 0, 0.003, 0.3, 12, 'conc', -2, 'wet');
        disc(out, 0, 0, 0.004, 0.17, 10, 'iron', -1, 'ring'); disc(out, 0, 0, 0.006, 0.14, 10, 'galv', 0, 'grate', 'bars');
        return ret(out, {}); },
      notes: 'One at the low point of each wet room. Floor layer.' };

    /* TIME CLOCK (prop.nmc_plant_time_clock). The punch clock at the staff entrance: a dark steel clock with a white face and its
       card slot, a card rack each side with the crew's cards in it (in on one side, out on the other), on a backboard. A wall
       piece: it stands on the wall plane y = 0 and comes out 0.2 m along +y; its pivot is the wall's foot under the clock. */
    P.plantTimeClock = { id: 'prop.nmc_plant_time_clock', name: 'Time clock', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'around', mount: 'wall',
      footprints: [], defaults: { cards: 19 },
      build(o) { const out = [], cards = Math.max(0, Math.min(24, o.cards | 0)), zc = 1.4;
        box(out, -0.82, 0.82, 0, 0.02, 1.0, 1.82, 'wood', 'backboard');
        box(out, -0.17, 0.17, 0.02, 0.2, zc - 0.22, zc + 0.24, 'cast', 'clock'); box(out, -0.19, 0.19, 0.02, 0.22, zc + 0.24, zc + 0.28, 'cast', 'clock.cap');
        discY(out, 0, 0.205, zc + 0.08, 0.12, 12, 'propane', 0.2, 'clock.face');
        panelY(out, 0.207, 1, -0.008, 0.008, zc + 0.08, zc + 0.18, 'cast', 0.2, 'clock.hand'); panelY(out, 0.207, 1, -0.008, 0.07, zc + 0.072, zc + 0.088, 'cast', 0.2, 'clock.hand');
        panelY(out, 0.205, 1, -0.09, 0.09, zc - 0.14, zc - 0.11, 'chalk', 0, 'clock.slot');
        for (const s of [-1, 1]) { const xa = s < 0 ? -0.78 : 0.28, xb = s < 0 ? -0.28 : 0.78;
          box(out, xa, xb, 0.02, 0.08, 1.04, 1.78, 'galv', 'rack' + (s < 0 ? '.in' : '.out'));
          for (let r = 0; r < 8; r++) for (let c = 0; c < 3; c++) { const i = r * 3 + c + (s > 0 ? 24 : 0), present = (s < 0 ? i < cards : (i - 24) >= cards) && hash2(i, 5) % 7;
            const x0 = xa + 0.03 + c * 0.16, z0 = 1.08 + r * 0.088; panelY(out, 0.081, 1, x0, x0 + 0.13, z0 + 0.06, z0 + 0.068, 'cast', 0, 'rack.slot');
            if (present) panelY(out, 0.083, 1, x0 + 0.015, x0 + 0.115, z0, z0 + 0.075 + (hash2(i, 9) % 3) * 0.01, 'board', 0.2, 'card'); } }
        return ret(out, { punch: [0, 0.7, 0] }); },
      notes: 'Mount at 1.0 to 1.8 m on the staff entrance wall, by the way in. o.cards (0 to 24) clocked in: their cards sit in the left rack, the rest in the right.' };

    /* STAFF LOCKERS (prop.nmc_plant_lockers). A bank of o.n (2 to 10) full-height steel lockers, 0.38 m a door, 0.45 m deep and
       1.8 m tall on a plinth with a sloped top: grey carcass, blue-grey doors with louvres top and bottom, a handle and a
       blank number plate each. o.bench true adds the changing bench in front. */
    P.plantLockers = { id: 'prop.nmc_plant_lockers', name: 'Staff lockers', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const n = Math.max(2, Math.min(10, s.n | 0 || 6)), w = n * 0.38; return [rect(-w / 2 - 0.02, -0.25, w / 2 + 0.02, s.bench ? 0.95 : 0.24)]; }, defaults: { n: 6, bench: false },
      build(o) { const out = [], n = Math.max(2, Math.min(10, o.n | 0 || 6)), dw = 0.38, w = n * dw, x0 = -w / 2, y0 = -0.24, y1 = 0.21, H = 1.8;
        box(out, x0, x0 + w, y0, y1 - 0.03, 0, 0.1, 'cast', 'plinth');
        box(out, x0, x0 + w, y0, y1, 0.1, H, 'trim', 'carcass');
        F(out, [[x0, y1, H], [x0 + w, y1, H], [x0 + w, y0, H + 0.14], [x0, y0, H + 0.14]], 'trim', 0.1, 'top');   // plain sheet: ribs on a top this shallow read as a picket
        F(out, [[x0, y1, H], [x0, y0, H + 0.14], [x0, y0, H]], 'trim', -0.3, 'top.cheek'); F(out, [[x0 + w, y0, H], [x0 + w, y0, H + 0.14], [x0 + w, y1, H]], 'trim', 0, 'top.cheek');
        for (let k = 0; k < n; k++) { const a = x0 + k * dw + 0.02, b = x0 + (k + 1) * dw - 0.02, t = 'door' + (k + 1);
          panelY(out, y1 + 0.004, 1, a, b, 0.14, H - 0.04, 'navy', 0.1, t);
          panelY(out, y1 + 0.006, 1, a + 0.07, b - 0.07, H - 0.34, H - 0.14, 'navy', -0.2, t + '.louvre', 'louvre'); panelY(out, y1 + 0.006, 1, a + 0.07, b - 0.07, 0.26, 0.46, 'navy', -0.2, t + '.louvre', 'louvre');
          box(out, b - 0.08, b - 0.04, y1, y1 + 0.04, 0.95, 1.12, 'galv', t + '.handle'); panelY(out, y1 + 0.007, 1, a + 0.11, b - 0.11, H - 0.48, H - 0.41, 'board', 0.2, t + '.plate'); }
        if (o.bench) { box(out, x0 + 0.1, x0 + w - 0.1, 0.55, 0.85, 0.42, 0.46, 'wood', 'bench', { tagTop: 'bench.top' }); for (const x of [x0 + 0.2, x0 + w - 0.2]) box(out, x - 0.03, x + 0.03, 0.6, 0.8, 0, 0.42, 'iron', 'bench.leg'); }
        return ret(out, { front: [0, 0.75, 0] }); },
      notes: 'Back them to a wall with the doors (+y) on the room: dir 4 on a north wall. The staff entrance and wash holds one bank of six; the shell’s note that no locker art exists is answered here.' };

    /* LUNCH TABLE (prop.nmc_plant_lunch_table). The staff room's canteen table: a 2.4 x 0.8 m laminate top on a steel frame with
       its two benches fixed to it, and somebody's break on it (two mugs, a lunch tin, a flask, a folded paper). */
    P.plantLunchTable = { id: 'prop.nmc_plant_lunch_table', name: 'Lunch table', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [rect(-1.22, -0.82, 1.22, 0.82)], defaults: { dressed: true },
      build(o) { const out = [], H = 0.74;
        for (const x of [-0.95, 0.95]) { stick(out, [x, -0.62, 0], [x, 0.62, 0], 0.05, 'iron', 'frame.foot'); stick(out, [x, 0, 0], [x, 0, H - 0.03], 0.06, 'iron', 'frame.post');
          stick(out, [x, -0.66, 0.43], [x, 0.66, 0.43], 0.05, 'iron', 'frame.arm'); stick(out, [x, -0.3, 0.05], [x, 0, 0.43], 0.04, 'iron', 'frame.stay'); stick(out, [x, 0.3, 0.05], [x, 0, 0.43], 0.04, 'iron', 'frame.stay'); }
        stick(out, [-0.95, 0, 0.43], [0.95, 0, 0.43], 0.05, 'iron', 'frame.tie');
        box(out, -1.2, 1.2, -0.4, 0.4, H - 0.03, H, 'galv', 'top.edge', { noTop: true }); flat(out, -1.2, 1.2, -0.4, 0.4, H, 'lino', 0, 'top');
        for (const y of [-0.8, 0.5]) boxT(out, -1.15, 1.15, y, y + 0.3, 0.43, 0.47, 'wood', 'bench', 'slats3');
        if (o.dressed) { cyl(out, -0.6, 0.15, H, H + 0.1, 0.045, 0.045, 8, 'red', 'mug'); cyl(out, 0.42, -0.18, H, H + 0.1, 0.045, 0.045, 8, 'siding', 'mug');
          box(out, -0.35, -0.05, -0.2, 0.0, H, H + 0.1, 'tote', 'lunch.tin'); cyl(out, 0.75, 0.1, H, H + 0.3, 0.05, 0.05, 8, 'orange', 'flask');
          flat(out, 0.0, 0.32, 0.05, 0.27, H + 0.004, 'propane', 0, 'paper'); flat(out, 0.0, 0.32, 0.12, 0.14, H + 0.006, 'trim', -1, 'paper.fold'); }
        return ret(out, { seatFront: [0, 0.65, 0.45], seatBack: [0, -0.65, 0.45] }); },
      notes: 'Long side east-west (local x). Seats both sides. The break on the table is dressing; o.dressed false for a bare table.' };

    /* ---- 1.1.0 (owner ruling 12-05, round 11): the pieces for the shell blocks still greybox in 1.0.0 ----------------------
       The partitions and the cold store wall are the cutaway's (cut at 1.1 m); these are the rest: the safety rail, the office
       counter, the reception bench, the packing table, the cold store door, the dry store racks and the staff wash's stall.
       Pieces that are walls (the cold store door, the stall) stop at the cutaway's cut height by default (o.cut 1.1, the plant
       kit's PL.CUT), so the room behind reads as inside; o.cut 0 draws them full height. Furniture is never cut. */
    const cutAt = (o, h) => (+o.cut > 0 ? Math.min(h, +o.cut) : h);

    /* SAFETY RAIL (structure.nmc_plant_rail). The pipe rail that keeps the public on the delivery edge and closes the returns
       wash: 1.1 m, safety yellow, a mid rail and a kick plate, posts on base plates at both ends and every 1.25 m or less.
       o.len the run (1 to 4 m); runs chain end to end, their end posts meeting. */
    P.plantRail = { id: 'structure.nmc_plant_rail', name: 'Safety rail', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const L = Math.max(1, Math.min(4, +s.len || 2.5)); return [rect(-L / 2 - 0.06, -0.08, L / 2 + 0.06, 0.08)]; }, defaults: { len: 2.5 },
      build(o) { const out = [], L = Math.max(1, Math.min(4, +o.len || 2.5)), x0 = -L / 2, x1 = L / 2, n = Math.ceil(L / 1.25 - 1e-6), H = 1.1;
        for (let k = 0; k <= n; k++) { const x = x0 + k * L / n; box(out, x - 0.07, x + 0.07, -0.07, 0.07, 0, 0.012, 'galv', 'post.plate'); stick(out, [x, 0, 0.012], [x, 0, H], 0.05, 'yellow', 'post'); }
        stick(out, [x0, 0, H], [x1, 0, H], 0.05, 'yellow', 'rail.top'); stick(out, [x0, 0, 0.55], [x1, 0, 0.55], 0.04, 'yellow', 'rail.mid');
        box(out, x0 + 0.03, x1 - 0.03, -0.012, 0.012, 0.03, 0.15, 'yellow', 'kick');
        return ret(out, { endA: [x0, 0, 0], endB: [x1, 0, 0], lean: [0, 0.4, 0] }); },
      notes: 'Long side local x. The DeliveryEdgeRail block (10 m north to south at shell x 16): four at len 2.5, turned to dir 2 or 6. The ReturnsRail block (7.85 m east to west at y 2): three at len 2.62, dir 4. The public side is +y (lean).' };

    /* OFFICE COUNTER (prop.nmc_plant_office_counter). Where a fisherman is weighed out and paid: a 3 x 0.7 m counter at 1.05 m,
       vertical boarded front, a linoleum top, and on it a cash register, a telephone, a spike of weigh slips, a ledger and a
       bell. Customer side +y. o.len 1.5 to 4; o.dressed false for a bare top. */
    P.plantOfficeCounter = { id: 'prop.nmc_plant_office_counter', name: 'Office counter', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const L = Math.max(1.5, Math.min(4, +s.len || 3)); return [rect(-L / 2 - 0.03, -0.38, L / 2 + 0.03, 0.38)]; }, defaults: { len: 3, dressed: true },
      build(o) { const out = [], L = Math.max(1.5, Math.min(4, +o.len || 3)), x0 = -L / 2, x1 = L / 2, H = 1.05;
        box(out, x0 + 0.04, x1 - 0.04, -0.3, 0.26, 0, 0.1, 'cast', 'plinth');
        boxT(out, x0, x1, -0.32, 0.32, 0.1, H - 0.05, 'wood', 'front', 'ribs');
        box(out, x0 - 0.03, x1 + 0.03, -0.38, 0.38, H - 0.05, H - 0.02, 'wood', 'top.edge', { noTop: true }); flat(out, x0 - 0.03, x1 + 0.03, -0.38, 0.38, H - 0.02, 'lino', 0, 'top');
        const z = H - 0.02;
        if (o.dressed) { const a = x0 + 0.35;
          box(out, a, a + 0.42, -0.3, 0.05, z, z + 0.16, 'alum', 'register'); F(out, [[a, 0.05, z + 0.16], [a + 0.42, 0.05, z + 0.16], [a + 0.42, -0.12, z + 0.26], [a, -0.12, z + 0.26]], 'alum', 0.1, 'register.keys');
          box(out, a + 0.06, a + 0.36, -0.3, -0.12, z + 0.16, z + 0.3, 'alum', 'register.head'); panelY(out, -0.119, 1, a + 0.1, a + 0.32, z + 0.2, z + 0.27, 'chalk', 0, 'register.window');
          box(out, a + 0.75, a + 1.0, -0.2, 0.0, z, z + 0.07, 'chalk', 'phone'); box(out, a + 0.74, a + 1.01, -0.16, -0.06, z + 0.07, z + 0.11, 'chalk', 'phone.handset');
          box(out, 0.15, 0.45, -0.05, 0.17, z, z + 0.03, 'navy', 'ledger');
          box(out, x1 - 0.55, x1 - 0.47, 0.0, 0.08, z, z + 0.012, 'iron', 'spike.foot'); stick(out, [x1 - 0.51, 0.04, z + 0.012], [x1 - 0.51, 0.04, z + 0.18], 0.012, 'iron', 'spike');
          box(out, x1 - 0.58, x1 - 0.44, -0.03, 0.11, z + 0.02, z + 0.08, 'propane', 'spike.slips');
          cyl(out, x1 - 0.25, 0.18, z, z + 0.05, 0.05, 0.03, 8, 'galv', 'bell'); }
        return ret(out, { customer: [0, 0.85, 0], clerk: [0, -0.7, 0] }); },
      notes: 'The OfficeCounter block (3 x 0.7 m, north to south at shell x 16.5): one at len 3, dir 6, the customer side (+y) on the reception. Dressing only: the register takes no money.' };

    /* RECEPTION BENCH (prop.nmc_plant_reception_bench). A 2 m slatted bench with a back on a steel frame, for whoever waits on
       the counter. Seat side +y. o.len 1 to 3. */
    P.plantReceptionBench = { id: 'prop.nmc_plant_reception_bench', name: 'Reception bench', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const L = Math.max(1, Math.min(3, +s.len || 2)); return [rect(-L / 2, -0.25, L / 2, 0.25)]; }, defaults: { len: 2 },
      build(o) { const out = [], L = Math.max(1, Math.min(3, +o.len || 2)), x0 = -L / 2, x1 = L / 2;
        for (const x of [x0 + 0.15, x1 - 0.15].concat(L > 2.2 ? [0] : [])) { stick(out, [x, 0.17, 0], [x, 0.17, 0.42], 0.04, 'iron', 'leg'); stick(out, [x, -0.19, 0], [x, -0.19, 0.88], 0.04, 'iron', 'leg.back');
          stick(out, [x, -0.19, 0.42], [x, 0.19, 0.42], 0.04, 'iron', 'frame'); }
        box(out, x0, x1, -0.2, 0.22, 0.42, 0.46, 'wood', 'seat', { noTop: true }); flat(out, x0, x1, -0.2, 0.22, 0.46, 'wood', 0.1, 'seat', 'boards');   // slats run the bench's length, on the top only: on a 1 px edge they read as a dotted line
        for (const z of [0.56, 0.72]) box(out, x0, x1, -0.21, -0.17, z, z + 0.11, 'wood', 'back', { noTop: true });   // a board's top is under a pixel: drawn, it breaks into dashes
        return ret(out, { seat: [0, 0.1, 0.45] }); },
      notes: 'The ReceptionBench block (2 x 0.5 m on the reception’s south wall): one, dir 0, the seat facing the counter.' };

    /* PACKING TABLE (prop.nmc_plant_packing_table). Where fillets go into waxed cartons on ice: a 4 x 1.5 m stainless table at
       0.9 m with a lipped top and a slatted shelf of flat cartons under it; on it two packed cartons, strapped, one open on
       ice, and a bench scale. o.len 2 to 4; o.dressed false for a clear top. */
    P.plantPackingTable = { id: 'prop.nmc_plant_packing_table', name: 'Packing table', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const L = Math.max(2, Math.min(4, +s.len || 4)); return [rect(-L / 2, -0.75, L / 2, 0.75)]; }, defaults: { len: 4, dressed: true },
      build(o) { const out = [], L = Math.max(2, Math.min(4, +o.len || 4)), x0 = -L / 2, x1 = L / 2, y0 = -0.75, y1 = 0.75, H = 0.9;
        const xs = [x0 + 0.08, x1 - 0.08].concat(L > 2.5 ? [0] : []); legs(out, xs, [y0 + 0.08, y1 - 0.08], 0, H - 0.05, 0.05, 'galv', 'leg');
        box(out, x0 + 0.08, x1 - 0.08, y0 + 0.08, y1 - 0.08, 0.22, 0.25, 'galv', 'shelf');
        box(out, x0, x1, y0, y1, H - 0.05, H, 'galv', 'top');
        for (const [a, b, c, d] of [[x0, x1, y0, y0 + 0.03], [x0, x1, y1 - 0.03, y1], [x0, x0 + 0.03, y0, y1], [x1 - 0.03, x1, y0, y1]]) box(out, a, b, c, d, H, H + 0.03, 'galv', 'lip');
        box(out, x0 + 0.25, x0 + 1.25, y0 + 0.2, y1 - 0.2, 0.25, 0.45, 'board', 'cartons.flat');
        if (o.dressed) { const z = H;
          for (const [cx, cy] of [[x0 + 0.55, -0.3], [x0 + 1.25, -0.3]]) { box(out, cx - 0.3, cx + 0.3, cy - 0.2, cy + 0.2, z, z + 0.24, 'propane', 'carton'); box(out, cx - 0.04, cx + 0.04, cy - 0.205, cy + 0.205, z + 0.01, z + 0.245, 'tote', 'carton.strap'); }
          const ox = 0.1, oy = 0.15; for (const [a, b, c, d] of [[ox - 0.3, ox + 0.3, oy - 0.2, oy - 0.18], [ox - 0.3, ox + 0.3, oy + 0.18, oy + 0.2], [ox - 0.3, ox - 0.28, oy - 0.2, oy + 0.2], [ox + 0.28, ox + 0.3, oy - 0.2, oy + 0.2]]) box(out, a, b, c, d, z, z + 0.24, 'propane', 'carton.open');
          flat(out, ox - 0.28, ox + 0.28, oy - 0.18, oy + 0.18, z + 0.18, 'propane', 0.1, 'carton.ice', 'flake');
          box(out, x1 - 0.75, x1 - 0.4, -0.1, 0.25, z, z + 0.06, 'galv', 'scale.pan'); box(out, x1 - 0.7, x1 - 0.45, -0.32, -0.12, z, z + 0.2, 'galv', 'scale.head'); panelY(out, -0.119, 1, x1 - 0.66, x1 - 0.49, z + 0.08, z + 0.16, 'chalk', 0, 'scale.dial'); }
        return ret(out, { packerN: [0, -1.05, 0], packerS: [0, 1.05, 0] }); },
      notes: 'The PackingTableA and B blocks (4 x 1.5 m each): one each at len 4, dir 4. Packers work both long sides. The cartons are a picture of a shift, not stock.' };

    /* COLD STORE DOOR (structure.nmc_plant_cold_store_door). The insulated sliding door in the cold store wall: a 2.4 m
       opening with aluminium jambs and a heated sill, a 0.1 m insulated leaf with a galvanised kick plate and a pull bar, a PVC
       strip curtain behind it, and two yellow buffer posts on the working side (+y). o.open slides the leaf aside (the
       curtain shows); o.cut the cutaway's height (default 1.1 m; 0 for the full 2.4 m door with its track and hood). */
    P.plantColdStoreDoor = { id: 'structure.nmc_plant_cold_store_door', name: 'Cold store door', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => [rect(-1.3, -0.12, s.open ? 3.8 : 1.3, 0.2), rect(-1.58, 0.28, -1.42, 0.42), rect(1.42, 0.28, 1.58, 0.42)], defaults: { open: false, cut: 1.1 },
      build(o) { const out = [], W2 = 1.2, Hd = 2.3, zc = cutAt(o, Hd), zj = cutAt(o, 2.45), full = !(+o.cut > 0);
        flat(out, -W2, W2, -0.12, 0.12, 0.012, 'alum', 0.1, 'sill');
        for (const x of [-W2 - 0.1, W2]) box(out, x, x + 0.1, -0.12, 0.12, 0, zj, 'alum', 'jamb');
        panelY(out, 0, 1, -W2, W2, 0.02, zc, 'skylite', 0.1, 'curtain', 'strips');
        const lx = o.open ? 2.5 : 0; box(out, lx - 1.25, lx + 1.25, 0.06, 0.16, 0.02, zc, 'propane', 'leaf');
        panelY(out, 0.161, 1, lx - 1.2, lx + 1.2, 0.04, Math.min(zc, 0.38), 'galv', 0, 'leaf.kick');
        if (zc > 0.95) box(out, lx + 0.98, lx + 1.04, 0.16, 0.2, 0.85, Math.min(zc, 1.45), 'galv', 'leaf.bar');
        if (full) { box(out, -1.35, 3.85, 0.04, 0.22, 2.45, 2.62, 'alum', 'track.hood'); for (const x of [-1.3, 3.8]) box(out, x - 0.04, x + 0.04, 0.04, 0.12, 2.3, 2.45, 'alum', 'track.hanger'); }
        for (const x of [-1.5, 1.5]) { cyl(out, x, 0.35, 0, 1.0, 0.08, 0.08, 8, 'yellow', 'buffer'); }
        return ret(out, { through: [0, 1.0, 0], cold: [0, -1.0, 0] }); },
      notes: 'The ColdStoreDoorA and B blocks (2.4 m openings in the cold store wall at shell x -10): one each, dir 6, the working side (+y) on the lines. The wall itself is the cutaway’s, cut at 1.1 m; this piece stops there too unless o.cut is 0.' };

    /* DRY STORE RACK (prop.nmc_plant_dry_rack). Pallet racking for the dry goods: 2 m bays, 1.1 m deep, blue uprights and orange
       beams at 1.0 and 2.0 m, 2.4 m tall; stocked with cartons, trays of empty cans and sacks of salt on pallets. o.bays 1 to 6;
       o.stocked false for bare racking. */
    P.plantDryRack = { id: 'prop.nmc_plant_dry_rack', name: 'Dry store rack', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const n = Math.max(1, Math.min(6, s.bays | 0 || 3)); return [rect(-n - 0.05, -0.6, n + 0.05, 0.6)]; }, defaults: { bays: 3, stocked: true },
      build(o) { const out = [], n = Math.max(1, Math.min(6, o.bays | 0 || 3)), x0 = -n, y0 = -0.55, y1 = 0.55, H = 2.4;
        for (let k = 0; k <= n; k++) { const x = x0 + 2 * k; for (const y of [y0, y1]) box(out, x - 0.04, x + 0.04, y - 0.04, y + 0.04, 0, H, 'tote', 'upright');
          for (const z of [0.15, 1.2, 2.3]) stick(out, [x, y0, z], [x, y1, z], 0.03, 'tote', 'upright.tie'); }
        for (let k = 0; k < n; k++) { const a = x0 + 2 * k + 0.04, b = x0 + 2 * (k + 1) - 0.04;
          for (const z of [1.0, 2.0]) for (const y of [y0, y1]) box(out, a, b, y - 0.03, y + 0.03, z - 0.1, z, 'orange', 'beam', { noTop: true });   // as the bench's back: no sub-pixel top
          if (!o.stocked) continue;
          for (let l = 0; l < 3; l++) { const z = l === 0 ? 0 : l === 1 ? 1.0 : 2.0, kind = (k + l) % 3, m = (a + b) / 2, top = l === 2 ? 0.34 : 0.78;
            if (l === 0) box(out, m - 0.6, m + 0.6, -0.5, 0.5, 0, 0.14, 'wood', 'pallet'); const zb = l === 0 ? 0.14 : z;
            if (kind === 0) boxT(out, m - 0.58, m + 0.58, -0.48, 0.48, zb, zb + top, 'board', 'goods.cartons', 'boards');
            else if (kind === 1) boxT(out, m - 0.55, m + 0.55, -0.46, 0.46, zb, zb + top, 'alum', 'goods.cans', 'louvre');
            else { for (const dx of [-0.3, 0.3]) box(out, m + dx - 0.27, m + dx + 0.27, -0.42, 0.42, zb, zb + Math.min(top, 0.32), 'propane', 'goods.salt'); } } }
        return ret(out, { pick: [0, 1.0, 0] }); },
      notes: 'The DryStoreRacks block (12 x 1.5 m on the dry store’s north wall): two at bays 3, dir 4, side by side. The goods are dressing, not stock.' };

    /* WASH STALL (prop.nmc_plant_wash_stalls). The staff wash's toilet stall: painted steel partitions on feet, pilasters and a
       door, 1.0 x 1.5 m a stall, round the toilet the fixtures set already places (not drawn here). Back to a wall, door side
       +y. o.n stalls 1 to 3; o.door 'closed' (the default: at dir 4 the side panels are edge-on, so the door is what reads) or 'open' (swung in against the side panel); o.cut the cutaway's height (default
       1.1 m; 0 for the full 1.95 m). */
    P.plantWashStalls = { id: 'prop.nmc_plant_wash_stalls', name: 'Wash stall', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const n = Math.max(1, Math.min(3, s.n | 0 || 1)); return [rect(-n / 2 - 0.02, -0.75, n / 2 + 0.02, -0.7), rect(-n / 2 - 0.02, 0.62, n / 2 + 0.02, 0.76)]; }, defaults: { n: 1, door: 'closed', cut: 1.1 },
      build(o) { const out = [], n = Math.max(1, Math.min(3, o.n | 0 || 1)), x0 = -n / 2, yb = -0.75, yf = 0.75, zt = cutAt(o, 1.95), zp = cutAt(o, 1.95);
        for (let k = 0; k <= n; k++) { const x = x0 + k; box(out, x - 0.0125, x + 0.0125, yb + 0.02, yf - 0.12, 0.15, zt, 'skylite', 'panel', { noTop: true });   // a 25 mm top is under a pixel: drawn, it dashes
          box(out, x - 0.05, x + 0.05, yf - 0.12, yf, 0, zp, 'skylite', 'pilaster'); box(out, x - 0.06, x + 0.06, yf - 0.13, yf + 0.01, 0, 0.1, 'galv', 'pilaster.shoe'); }
        for (let k = 0; k < n; k++) { const a = x0 + k + 0.05, b = x0 + k + 1 - 0.05;
          if (o.door === 'open') { box(out, a, a + 0.025, yf - 0.06 - (b - a), yf - 0.06, 0.15, zt, 'skylite', 'door', { noTop: true }); }
          else { box(out, a, b, yf - 0.075, yf - 0.05, 0.15, zt, 'skylite', 'door', { noTop: true }); if (zt > 0.95) box(out, b - 0.12, b - 0.06, yf - 0.05, yf - 0.03, 0.9, 0.97, 'galv', 'door.latch'); } }
        return ret(out, { front: [0, 1.2, 0] }); },
      notes: 'Round the staff wash’s toilet (the fixtures set’s, shell x -13.4, y -8.5, on the north wall): one at n 1, dir 4, centred x -13.5, y -8.75, its back on the wall. The cut matches the cutaway’s walls.' };

    // a wooden pallet, 1.2 x 1.0 m, 0.14 m: three runners, a slatted deck
    function pallet(out) { for (const y of [-0.45, -0.05, 0.35]) box(out, -0.6, 0.6, y, y + 0.1, 0, 0.1, 'wood', 'pallet.runner'); boxT(out, -0.6, 0.6, -0.5, 0.5, 0.1, 0.14, 'wood', 'pallet.deck', 'boards', 'slats3'); }

    for (const k of Object.keys(P)) { P[k].bake = P[k].bake || { facings: [0, 1, 2, 3, 4, 5, 6, 7] }; P[k].kit = 'NmcFishPlantFitOut ' + VERSION; P[k].pixelPass = 'despeckle'; NF.PIECES[k] = P[k]; }
    return Object.keys(P);
  }

  const KEYS = ['plantGutTable', 'plantFilletTable', 'plantCanLine', 'plantCanSeamer', 'plantRetort', 'plantCases', 'plantCanStack', 'plantIceBin', 'plantScale',
    'plantTrenchDrain', 'plantFloorDrain', 'plantTimeClock', 'plantLockers', 'plantLunchTable',
    // 1.1.0 (round 11): the shell blocks still greybox in 1.0.0
    'plantRail', 'plantOfficeCounter', 'plantReceptionBench', 'plantPackingTable', 'plantColdStoreDoor', 'plantDryRack', 'plantWashStalls'];
  const API = { VERSION, KEYS, install };
  root.NmcFishPlantFitOut = API;
  if (root.NmcFishPlant && root.NmcFishPlant.helpers) install(root.NmcFishPlant);
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
