/* NINE MILE CREEK, MAIN STREET AND THE PLAZA: THE PROPS THE TWO SCENES' RECORDS NAME AND NO DELIVERED FILE DRAWS (globalThis.NmcTownProps).
   The records name plaza-stores/nmcStoresProps.js, north-creek/nmcCreekProps.js and shore-lane/nmcShoreLaneProps.js. None of the three
   was delivered, so every piece below had no picture at all. They are drawn here on NmcStores' builder (plan metres: e east, n north,
   z up; the show face south; 32 px = 1 m; no dither, no keyline), from each piece's own row: its name, its options and its radius.
   A kind is registered as tp_<piece> so it never takes the place of a delivered kind of the same name (NmcShoreEstates.bikeRack).
   Load after nmcStores.js, lib/shoreLaneLib.js, nmcCreekHouses.js, nmcShoreEstates.js and nmcMainStreet.js.

   The plaza (the records' NmcStores props): island stallSign lotPole fence cartCorral cartNest bikeRack flowerRack produceBins newsBoxes
     iceChest mowers soilPallets bbqs wheelbarrows propaneCage pylon lumberShed lumberRack yardOffice forklift paverPallets shedDisplay
     planterBench
   The square and the flats (the records' NmcCreekHouses props): gardenBed hedge lampPost mailbox dockBench canoe
   The flats' gardens (the records' NmcShoreLane props): binShelter raisedBeds picketFence birdbath pottingBench compost
   Also: goosenecks over the grocery's and the lumber store's signs (the owner's rule: a sign sits on its building under gooseneck lamps).
   Words: only the ones a row gives (the pylon's GROCERY, LUMBER, HARDWARE). Every other board is blank. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = root.NmcShoreLane, CH = root.NmcCreekHouses;
  if (!NS || !SL || !CH) throw new Error('nmcTownProps.js: load nmcStores.js, lib/shoreLaneLib.js and nmcCreekHouses.js first');
  const { md, hsh, TEX, F, box, plate, flat, stick, cyl, lamp, textTex, textH } = NS.lib, { rail, hcyl, roofQ, at, lbox } = SL.lib, { bench, shrub } = CH.lib;
  const LR = root.NmcLookRules; // absent only for the review sheet's "before" pictures
  if (LR) LR.flatTones(); // every kit has added its textures by now: the dotted ones are replaced before any model is built
  const B = NS.B, K = NS.KINDS, PRE = 'tp_';
  const def = (name, label, foot, fn) => { B[PRE + name] = fn; K[PRE + name] = { label, foot }; };
  const WARM = '#ffd9a0';

  // ---- shared parts --------------------------------------------------------------------------------------------------------------------
  /* a gooseneck on a south wall at n: the arm out of the wall above the sign, the shade, and its light on the board below */
  function goose(C, e, n, z) { stick(C, [e, n, z], [e, n - 0.5, z + 0.1], 0.04, 'iron', { tag: 'sign.goose' }); stick(C, [e, n - 0.5, z + 0.1], [e, n - 0.58, z - 0.02], 0.04, 'iron', { tag: 'sign.goose' });
    cyl(C, e, n - 0.58, 0.13, z - 0.14, z - 0.02, 7, 'iron', { tag: 'sign.goose', top: 'iron' }); lamp(C, e, n - 0.58, z - 0.2, WARM, 0.5, 3.2); }
  function pallet(C, e, n, w, d) { box(C, e - w / 2, e + w / 2, n - d / 2, n + d / 2, 0, 0.14, 'cord', { tag: 'pallet', tex: TEX.boards }); }
  function cart(C, e, n, m) { box(C, e - 0.28, e + 0.28, n - 0.45, n + 0.4, 0.42, 0.95, 'steel', { tag: 'cart.basket', tex: TEX.mesh, top: 'dark' }); box(C, e - 0.3, e + 0.3, n - 0.5, n - 0.44, 0.95, 1.02, m || 'red', { tag: 'cart.handle' });
    for (const [x, y] of [[-0.24, -0.4], [0.24, -0.4], [-0.24, 0.35], [0.24, 0.35]]) box(C, e + x - 0.03, e + x + 0.03, n + y - 0.03, n + y + 0.03, 0, 0.42, 'steel', { tag: 'cart.leg' }); }
  const BLOOMS = { rose: ['rose', 'pink', 'white'], perennial: ['prodP', 'yel', 'pink', 'white', 'blueS'], hydrangea: ['blueS', 'prodP', 'pinkB'] };

  // ---- the lot ---------------------------------------------------------------------------------------------------------------------------
  def('island', 'A kerbed planting island', [-4.5, 4.5, -0.75, 0.75], function (C) { const o = C.s.o, L = o.len || 9, w = o.w || 1.5, e0 = -L / 2, e1 = L / 2, n0 = -w / 2, n1 = w / 2, k = 0.15;
    box(C, e0, e1, n0, n1, 0, 0.16, 'kerb', { tag: 'island.kerb', top: 'kerb' }); flat(C, e0 + k, e1 - k, n0 + k, n1 - k, 0.17, 'mulch', { tag: 'island.mulch', tex: TEX.bark });
    const along = L >= w, run = (along ? L : w) - 1.0, nn = Math.max(1, Math.round(run / 1.6));
    for (let i = 0; i < nn; i++) { const t = nn === 1 ? 0 : (i / (nn - 1) - 0.5) * run, r = 0.3 + 0.08 * hsh(i, Math.round(L * 10), 3); shrub(C, along ? t : 0, along ? 0 : t, 0.17, r, i % 3 === 1 ? 'leaf' : 'boxw'); }
    C.dims = { w: L, d: w, h: 0.8, floor: 0 }; });
  def('stallSign', 'An accessible stall’s sign', [-0.2, 0.2, -0.1, 0.1], function (C) { stick(C, [0, 0, 0], [0, 0, 2.1], 0.06, 'galv', { tag: 'stall.post' });
    box(C, -0.2, 0.2, -0.05, -0.02, 1.55, 2.1, 'signB', { tag: 'stall.plate' }); box(C, -0.1, 0.1, -0.06, -0.05, 1.7, 1.95, 'trimW', { tag: 'stall.mark' }); C.dims = { w: 0.4, d: 0.1, h: 2.1, floor: 0 }; });
  def('lotPole', 'Lot light', [-0.3, 0.3, -0.3, 0.3], function (C) { const o = C.s.o, heads = o.heads || 1, h = o.h || 7.5;
    cyl(C, 0, 0, 0.27, 0, 0.7, 9, 'conc', { tag: 'lot.base', top: 'conc' }); cyl(C, 0, 0, 0.08, 0.7, h, 7, 'steel', { tag: 'lot.pole' });
    for (const s of heads >= 2 ? [-1, 1] : [1]) { stick(C, [0, 0, h - 0.1], [s * 0.9, 0, h - 0.1], 0.07, 'steel', { tag: 'lot.arm' }); box(C, s * 0.75, s * 1.45, -0.18, 0.18, h - 0.2, h - 0.06, 'dark', { tag: 'lot.head' });
      F(C, [[s * 0.8, 0.14, h - 0.205], [s * 1.4, 0.14, h - 0.205], [s * 1.4, -0.14, h - 0.205], [s * 0.8, -0.14, h - 0.205]], 'cream', { tag: 'lot.lens', em: 'glow:cream' }); lamp(C, s * 1.1, 0, h - 0.4, '#ffe9c4', 0.9, 9); }
    C.dims = { w: heads >= 2 ? 2.9 : 1.5, d: 0.6, h, floor: 0 }; });
  /* a chain-link yard fence along e, centred; o.gate [u0, u1] (centred metres) the way in, left open between two taller posts */
  /* a chain-link run: square posts with a rail along their heads, so the run shows a top and a near side whichever way it faces
     (seen end on it is the rail's top going away and the first post's face), and the mesh between as two-pixel diagonals */
  def('fence', 'The yard’s fence', [-15, 15, -0.1, 0.1], function (C) { const o = C.s.o, L = o.len || 10, h = o.h || 1.8, g = o.gate, pt = 0.09, rt = 0.07;
    const runs = g ? [[-L / 2, g[0]], [g[1], L / 2]] : [[-L / 2, L / 2]];
    for (const [a, b] of runs) { if (b - a < 0.2) continue; const np = Math.max(1, Math.round((b - a) / 2.5));
      box(C, a, b, -0.015, 0.015, 0.06, h - 0.06, 'fence', { tag: 'fence.mesh', tex: TEX.mesh, noTop: true, noE: true, noW: true });
      box(C, a, b, -rt, rt, h - 0.06, h + 0.04, 'fence', { tag: 'fence.rail', top: 'fence', topB: 1 });
      for (let i = 0; i <= np; i++) { const e = a + (b - a) * i / np; box(C, e - pt, e + pt, -pt, pt, 0, h + 0.1, 'fence', { tag: 'fence.post', top: 'fence', topB: 1 }); } }
    if (g) for (const u of g) box(C, u - 0.09, u + 0.09, -0.09, 0.09, 0, h + 0.35, 'fence', { tag: 'fence.gatePost', top: 'fence', topB: 1 });
    C.dims = { w: L, d: 0.2, h: h + (g ? 0.35 : 0), floor: 0 }; });
  def('cartCorral', 'Cart corral', [-1.3, 1.3, -2.6, 2.6], function (C) { const w = 2.4, d = 5.0;
    for (const e of [-w / 2, w / 2]) { for (const z of [0.45, 0.95]) stick(C, [e, -d / 2, z], [e, d / 2, z], 0.06, 'galv', { tag: 'corral.rail' }); for (const n of [-d / 2, 0, d / 2]) stick(C, [e, n, 0], [e, n, 1.0], 0.07, 'galv', { tag: 'corral.post' }); }
    stick(C, [-w / 2, d / 2, 0.95], [w / 2, d / 2, 0.95], 0.06, 'galv', { tag: 'corral.rail' }); for (const e of [-w / 2, w / 2]) stick(C, [e, d / 2, 1.0], [e, d / 2, 2.3], 0.05, 'galv', { tag: 'corral.signPost' });
    box(C, -w / 2, w / 2, d / 2 - 0.03, d / 2 + 0.03, 1.85, 2.3, 'green', { tag: 'corral.board' });
    for (let i = 0; i < 4; i++) cart(C, -0.5, d / 2 - 0.7 - i * 0.32, 'red'); for (let i = 0; i < 2; i++) cart(C, 0.5, d / 2 - 0.7 - i * 0.32, 'red');
    C.dims = { w, d, h: 2.3, floor: 0 }; });
  def('cartNest', 'Carts, nested', [-0.8, 0.8, -1.4, 1.4], function (C) { for (let r = 0; r < 2; r++) for (let i = 0; i < 6; i++) cart(C, -0.36 + r * 0.72, 1.0 - i * 0.32, 'red'); C.dims = { w: 1.5, d: 2.8, h: 1.05, floor: 0 }; });
  def('bikeRack', 'Bike rack', [-1.2, 1.2, -0.4, 0.4], function (C) { for (let i = 0; i < 4; i++) { const e = -0.9 + i * 0.6; stick(C, [e, -0.3, 0], [e, -0.3, 0.8], 0.05, 'galv', { tag: 'rack.hoop' }); stick(C, [e, 0.3, 0], [e, 0.3, 0.8], 0.05, 'galv', { tag: 'rack.hoop' }); stick(C, [e, -0.3, 0.8], [e, 0.3, 0.8], 0.05, 'galv', { tag: 'rack.hoop' }); }
    box(C, -1.1, 1.1, -0.34, -0.26, 0, 0.05, 'galv', { tag: 'rack.foot' }); box(C, -1.1, 1.1, 0.26, 0.34, 0, 0.05, 'galv', { tag: 'rack.foot' }); C.dims = { w: 2.2, d: 0.7, h: 0.85, floor: 0 }; });

  // ---- the grocery's walk ------------------------------------------------------------------------------------------------------------------
  def('flowerRack', 'Flower rack', [-1, 1, -0.5, 0.5], function (C) { const sd = (C.s.o.seed | 0), BL = ['pink', 'red', 'yel', 'prodP', 'white', 'rose'];
    for (let t = 0; t < 3; t++) box(C, -0.9, 0.9, -0.45 + t * 0.3, 0.45, t * 0.3, (t + 1) * 0.3, 'wood', { tag: 'rack.step', tex: TEX.boards });
    for (let t = 0; t < 3; t++) for (let i = 0; i < 5; i++) { const e = -0.72 + i * 0.36, n = -0.3 + t * 0.3, z = (t + 1) * 0.3; cyl(C, e, n, 0.11, z, z + 0.24, 7, 'galv', { tag: 'rack.bucket', top: 'leaf' }); cyl(C, e, n, 0.15, z + 0.24, z + 0.46, 7, 'leaf', { tag: 'rack.bunch', top: BL[(i + t * 2 + sd) % 6] }); }
    C.dims = { w: 1.8, d: 0.9, h: 1.4, floor: 0 }; });
  def('produceBins', 'Produce bins', [-1, 1, -0.5, 0.5], function (C) { const ms = C.s.o.mats || ['prodO', 'prodR', 'prodG'], nb = Math.max(2, ms.length), w = 1.9 / nb;
    for (let i = 0; i < nb; i++) { const e0 = -0.95 + i * w + 0.04, e1 = -0.95 + (i + 1) * w - 0.04; for (const [x, y] of [[e0 + 0.05, -0.35], [e1 - 0.05, -0.35], [e0 + 0.05, 0.35], [e1 - 0.05, 0.35]]) box(C, x - 0.04, x + 0.04, y - 0.04, y + 0.04, 0, 0.5, 'wood', { tag: 'bin.leg' });
      box(C, e0, e1, -0.42, 0.42, 0.5, 0.85, 'wood', { tag: 'bin.crate', tex: TEX.boards, noTop: true }); F(C, [[e0 + 0.04, -0.38, 0.8], [e1 - 0.04, -0.38, 0.8], [e1 - 0.04, 0.38, 0.95], [e0 + 0.04, 0.38, 0.95]], ms[i % ms.length], { tag: 'bin.produce', tex: TEX.produce, uv: [[e0, 0], [e1, 0], [e1, 0.8], [e0, 0.8]] }); }
    C.dims = { w: 1.9, d: 0.85, h: 0.95, floor: 0 }; });
  def('newsBoxes', 'Newspaper boxes', [-0.9, 0.9, -0.3, 0.3], function (C) { ['blue', 'red', 'yel'].forEach((m, i) => { const e = -0.6 + i * 0.6; box(C, e - 0.05, e + 0.05, -0.05, 0.05, 0, 0.45, 'dark', { tag: 'news.leg' });
      box(C, e - 0.24, e + 0.24, -0.2, 0.2, 0.45, 1.15, m, { tag: 'news.box', s: { mat: m } }); box(C, e - 0.18, e + 0.18, -0.21, -0.2, 0.62, 1.0, 'glass', { tag: 'news.window' }); });
    C.dims = { w: 1.7, d: 0.4, h: 1.15, floor: 0 }; });
  def('iceChest', 'Ice chest', [-0.95, 0.95, -0.45, 0.45], function (C) { box(C, -0.9, 0.9, -0.4, 0.4, 0, 0.12, 'dark', { tag: 'ice.plinth' }); box(C, -0.9, 0.9, -0.4, 0.4, 0.12, 1.25, 'enamel', { tag: 'ice.body' });
    F(C, [[-0.9, -0.4, 1.25], [0.9, -0.4, 1.25], [0.9, 0.4, 1.6], [-0.9, 0.4, 1.6]], 'enamel', { tag: 'ice.lid' }); box(C, -0.9, 0.9, 0.36, 0.4, 1.25, 1.6, 'enamel', { tag: 'ice.back', noTop: true });
    for (const s of [-1, 1]) F(C, s < 0 ? [[-0.9, 0.4, 1.25], [-0.9, -0.4, 1.25], [-0.9, 0.4, 1.6]] : [[0.9, -0.4, 1.25], [0.9, 0.4, 1.25], [0.9, 0.4, 1.6]], 'enamel', { tag: 'ice.cheek' });
    box(C, -0.82, 0.82, -0.41, -0.4, 0.75, 1.05, 'blue', { tag: 'ice.band' }); for (const e of [-0.45, 0.45]) box(C, e - 0.12, e + 0.12, -0.44, -0.4, 1.12, 1.17, 'steel', { tag: 'ice.handle' });
    C.dims = { w: 1.8, d: 0.8, h: 1.6, floor: 0 }; });

  // ---- the lumber store's walk --------------------------------------------------------------------------------------------------------------
  def('mowers', 'Ride-on mowers on display', [-1.6, 1.6, -1, 1], function (C) { for (const [e, m] of [[-0.85, 'red'], [0.85, 'green']]) {
      box(C, e - 0.55, e + 0.55, -0.55, 0.35, 0.18, 0.32, 'dark', { tag: 'mower.deck' }); box(C, e - 0.32, e + 0.32, -0.9, -0.2, 0.32, 0.78, m, { tag: 'mower.hood' }); box(C, e - 0.34, e + 0.34, -0.2, 0.8, 0.32, 0.55, m, { tag: 'mower.body' });
      box(C, e - 0.22, e + 0.22, 0.25, 0.7, 0.55, 0.68, 'dark', { tag: 'mower.seat' }); box(C, e - 0.22, e + 0.22, 0.66, 0.74, 0.68, 1.0, 'dark', { tag: 'mower.seatBack' });
      stick(C, [e, -0.15, 0.75], [e, 0.05, 1.0], 0.04, 'dark', { tag: 'mower.column' }); box(C, e - 0.16, e + 0.16, 0.02, 0.08, 0.94, 1.06, 'dark', { tag: 'mower.wheel' });
      for (const s of [-1, 1]) { hcyl(C, e + s * 0.36, e + s * 0.5, -0.65, 0.17, 0.17, 8, 'rubber', { tag: 'mower.tyre', cap: 'yel' }); hcyl(C, e + s * 0.36, e + s * 0.56, 0.5, 0.25, 0.25, 9, 'rubber', { tag: 'mower.tyre', cap: 'yel' }); } }
    C.dims = { w: 3.0, d: 1.8, h: 1.06, floor: 0 }; });
  def('soilPallets', 'Bagged soil and mulch on pallets', [-1.9, 1.9, -0.7, 0.7], function (C) { const ms = C.s.o.mats || ['soil', 'prodBr'];
    ms.forEach((m, i) => { const e = (i - (ms.length - 1) / 2) * 1.3, hh = 0.75 + 0.2 * ((i * 2) % 3) / 2; pallet(C, e, 0, 1.2, 1.0); box(C, e - 0.55, e + 0.55, -0.45, 0.45, 0.14, 0.14 + hh, m, { tag: 'soil.bags', tex: TEX.bag, top: m, topTex: TEX.bag }); });
    C.dims = { w: ms.length * 1.3, d: 1.0, h: 1.1, floor: 0 }; });
  def('paverPallets', 'Patio stones on pallets', [-1.4, 1.4, -0.7, 0.7], function (C) { [['stoneG', 0.7], ['stoneL', 0.5]].forEach(([m, hh], i) => { const e = (i - 0.5) * 1.35; pallet(C, e, 0, 1.2, 1.0);
      box(C, e - 0.55, e + 0.55, -0.45, 0.45, 0.14, 0.14 + hh, m, { tag: 'paver.stack', tex: TEX.pavers, top: m, topTex: TEX.pavers }); }); C.dims = { w: 2.7, d: 1.0, h: 0.85, floor: 0 }; });
  def('bbqs', 'Barbecues on display', [-1.5, 1.5, -0.4, 0.4], function (C) { for (let i = 0; i < 3; i++) { const e = -1.0 + i * 1.0; for (const [x, y] of [[-0.3, -0.2], [0.3, -0.2], [-0.3, 0.2], [0.3, 0.2]]) box(C, e + x - 0.025, e + x + 0.025, y - 0.025, y + 0.025, 0, 0.6, 'dark', { tag: 'bbq.leg' });
      box(C, e - 0.34, e + 0.34, -0.24, 0.24, 0.6, 0.82, 'dark', { tag: 'bbq.fire' }); box(C, e - 0.3, e + 0.3, -0.2, 0.22, 0.82, 1.08, i === 1 ? 'red' : 'steel', { tag: 'bbq.lid' }); box(C, e - 0.2, e + 0.2, -0.26, -0.24, 0.92, 0.97, 'wood', { tag: 'bbq.handle' });
      box(C, e + 0.34, e + 0.5, -0.2, 0.2, 0.74, 0.78, 'wood', { tag: 'bbq.shelf' }); } C.dims = { w: 3.0, d: 0.6, h: 1.08, floor: 0 }; });
  def('wheelbarrows', 'Wheelbarrows', [-1.2, 1.2, -0.6, 0.6], function (C) { ['green', 'red', 'blue'].forEach((m, i) => { const e = -0.75 + i * 0.75;
      F(C, [[e - 0.3, -0.5, 0.3], [e + 0.3, -0.5, 0.3], [e + 0.34, 0.25, 0.72], [e - 0.34, 0.25, 0.72]], m, { tag: 'barrow.tray' }); box(C, e - 0.3, e + 0.3, -0.5, -0.44, 0.3, 0.55, m, { tag: 'barrow.front' });
      for (const s of [-1, 1]) { stick(C, [e + s * 0.28, -0.3, 0.3], [e + s * 0.28, 0.75, 0.62], 0.04, 'wood', { tag: 'barrow.handle' }); stick(C, [e + s * 0.24, 0.2, 0], [e + s * 0.24, 0.2, 0.5], 0.035, 'dark', { tag: 'barrow.leg' }); }
      hcyl(C, e - 0.05, e + 0.05, -0.5, 0.17, 0.17, 8, 'rubber', { tag: 'barrow.tyre', cap: 'steel' }); }); C.dims = { w: 2.3, d: 1.3, h: 0.75, floor: 0 }; });
  def('propaneCage', 'Propane exchange', [-1, 1, -0.4, 0.4], function (C) { box(C, -0.95, 0.95, -0.35, 0.35, 0, 0.08, 'galv', { tag: 'cage.floor' });
    for (let r = 0; r < 2; r++) for (let i = 0; i < 5; i++) { const e = -0.74 + i * 0.37, z = 0.08 + r * 0.72; cyl(C, e, 0, 0.15, z, z + 0.42, 8, 'tank', { tag: 'cage.tank', top: 'tank' }); cyl(C, e, 0, 0.07, z + 0.42, z + 0.52, 6, 'tank', { tag: 'cage.collar', top: 'dark' }); }
    box(C, -0.95, 0.95, -0.3, 0.3, 0.76, 0.8, 'galv', { tag: 'cage.shelf' });
    for (const e of [-0.95, 0, 0.95]) for (const n of [-0.35, 0.35]) stick(C, [e, n, 0], [e, n, 1.6], 0.05, 'galv', { tag: 'cage.post' });
    for (const z of [0.08, 0.8, 1.6]) for (const n of [-0.35, 0.35]) stick(C, [-0.95, n, z], [0.95, n, z], 0.04, 'galv', { tag: 'cage.rail' });
    for (let e = -0.8; e < 0.9; e += 0.16) stick(C, [e, -0.35, 0.08], [e, -0.35, 1.6], 0.02, 'galv', { tag: 'cage.bar', noA: true });
    box(C, -0.98, 0.98, -0.38, 0.38, 1.6, 1.66, 'galv', { tag: 'cage.roof' }); C.dims = { w: 1.9, d: 0.7, h: 1.66, floor: 0 }; });

  // ---- the plaza's sign: its three boards read from the row's own name, a lamp over each face ---------------------------------------------
  def('pylon', 'The plaza’s sign', [-1.6, 1.6, -0.3, 0.3], function (C) { const words = C.s.o.words || ['GROCERY', 'LUMBER', 'HARDWARE'], ms = ['green', 'seam', 'navy'], w = 3.3;
    for (const e of [-w / 2 - 0.12, w / 2 + 0.12]) { box(C, e - 0.2, e + 0.2, -0.2, 0.2, 0, 0.6, 'stoneL', { tag: 'pylon.foot', tex: TEX.stoneC }); box(C, e - 0.12, e + 0.12, -0.12, 0.12, 0.6, 5.6, 'trimW', { tag: 'pylon.post' }); }
    words.forEach((wd, i) => { const z0 = 4.5 - i * 1.05; box(C, -w / 2, w / 2, -0.08, 0.08, z0, z0 + 0.92, ms[i % 3], { tag: 'pylon.board_' + i, s: { mat: ms[i % 3], tex: textTex(wd, 0, z0 + 0.46 - textH(2) / 2, 2) } }); });
    box(C, -w / 2 - 0.3, w / 2 + 0.3, -0.16, 0.16, 5.5, 5.66, 'trimW', { tag: 'pylon.cap' });
    for (const e of [-0.7, 0.7]) goose(C, e, -0.1, 5.75); C.dims = { w: w + 0.7, d: 0.4, h: 5.9, floor: 0 }; });

  // ---- the yard ------------------------------------------------------------------------------------------------------------------------------
  function lumberStack(C, e0, e1, n0, n1, z, h, seed) { const m = ['lumber', 'cord', 'lumber', 'cedarN'][seed % 4]; box(C, e0, e1, n0, n1, z, z + h, m, { tag: 'lumber.stack', s: { mat: m, tex: TEX.lumberEnd }, nf: { mat: m, tex: TEX.lumberEnd }, topTex: TEX.vboard }); }
  /* the drive-through shed: racks either side of the lane, a gable roof on posts, open at both gables; the camera sees the south end */
  def('lumberShed', 'The drive-through lumber shed', [-8, 8, -9, 9], function (C) { const o = C.s.o, w = o.w || 16, d = o.d || 18, lane = o.lane || 7, hw = w / 2, n0 = -d / 2, n1 = d / 2, zE = 5.6, zR = zE + hw * 0.32, ov = 0.5;
    flat(C, -hw, hw, n0, n1, 0.02, 'concF', { tag: 'shed.floor', tex: TEX.concF });
    if (o.arrows) for (const n of [n0 + 3, 0, n1 - 3]) { F(C, [[-0.5, n - 0.5, 0.03], [0.5, n - 0.5, 0.03], [0, n + 0.5, 0.03]], 'yel', { tag: 'shed.arrow' }); flat(C, -0.15, 0.15, n - 1.4, n - 0.5, 0.03, 'yel', { tag: 'shed.arrow' }); }
    for (const s of [-1, 1]) { const ea = s * lane / 2, eb = s * (hw - 0.2), e0 = Math.min(ea, eb) + 0.25, e1 = Math.max(ea, eb) - 0.1;
      box(C, s * hw - 0.08, s * hw + 0.08, n0, n1, 0, zE, 'seam', { tag: 'shed.wall', tex: TEX.rib, ef: { mat: 'seam', tex: TEX.rib }, wf: { mat: 'seam', tex: TEX.rib } });
      for (let n = n0 + 0.15; n <= n1 + 0.01; n += (d - 0.3) / 4) { box(C, ea - 0.1, ea + 0.1, n - 0.1, n + 0.1, 0, zE, 'glulam', { tag: 'shed.post' }); }
      for (let l = 0; l < 3; l++) { const z = 0.25 + l * 1.5; box(C, e0, e1, n0 + 0.3, n1 - 0.3, z - 0.1, z, 'blue', { tag: 'shed.rackBeam' }); for (let k = 0; k < 2; k++) { const a = e0 + (e1 - e0) * k / 2 + 0.06, b = e0 + (e1 - e0) * (k + 1) / 2 - 0.06; lumberStack(C, a, b, n0 + 0.35, n1 - 0.35, z, 0.75 + 0.3 * hsh(l, k, s + 7), l * 2 + k + (s > 0 ? 1 : 0)); } } }
    for (const n of [n0, n1]) { F(C, n === n0 ? [[-hw, n, zE], [hw, n, zE], [0, n, zR]] : [[hw, n, zE], [-hw, n, zE], [0, n, zR]], 'seam', { tag: 'shed.gable', tex: TEX.rib, uv: n === n0 ? [[-hw, zE], [hw, zE], [0, zR]] : [[hw, zE], [-hw, zE], [0, zR]] });
      box(C, -hw, hw, n - 0.1, n + 0.1, zE - 0.4, zE, 'glulam', { tag: 'shed.beam' }); }
    roofQ(C, [-hw - ov, n1 + ov, zE - 0.16], [-hw - ov, n0 - ov, zE - 0.16], [0, n0 - ov, zR], [0, n1 + ov, zR], 'seam', { tex: TEX.seam }); roofQ(C, [hw + ov, n0 - ov, zE - 0.16], [hw + ov, n1 + ov, zE - 0.16], [0, n1 + ov, zR], [0, n0 - ov, zR], 'seam', { tex: TEX.seam });
    stick(C, [0, n0 - ov, zR + 0.04], [0, n1 + ov, zR + 0.04], 0.16, 'seam', { tag: 'shed.ridge' }); for (const e of [-hw - ov, hw + ov]) stick(C, [e, n0 - ov, zE - 0.22], [e, n1 + ov, zE - 0.22], 0.16, 'trimW', { tag: 'shed.fascia' });
    for (const n of [n0 + 4, n1 - 4]) lamp(C, 0, n, zE - 0.4, '#fff1d8', 0.5, 7);
    C.st.push({ id: 'lane.in', verb: 'drive', at: [0, n0 - 1], stand: [0, n0 - 3] }, { id: 'lane.out', verb: 'drive', at: [0, n1 + 1], stand: [0, n1 + 3] }); C.dims = { w, d, h: zR, floor: 0, lane }; });
  def('lumberRack', 'A yard rack of lumber', [-3, 3, -0.8, 0.8], function (C) { const L = C.s.o.len || 6, n = Math.max(2, Math.round(L / 2) + 1);
    for (let i = 0; i < n; i++) { const e = -L / 2 + 0.1 + (L - 0.2) * i / (n - 1); box(C, e - 0.07, e + 0.07, -0.08, 0.08, 0, 3.0, 'blue', { tag: 'rack.upright' }); box(C, e - 0.07, e + 0.07, -0.7, 0.7, 0, 0.1, 'blue', { tag: 'rack.foot' });
      for (let l = 0; l < 3; l++) for (const s of [-1, 1]) box(C, e - 0.05, e + 0.05, s < 0 ? -0.7 : 0.08, s < 0 ? -0.08 : 0.7, 0.55 + l * 0.9, 0.63 + l * 0.9, 'blue', { tag: 'rack.arm' }); }
    for (let l = 0; l < 3; l++) for (const s of [-1, 1]) { const m = ['lumber', 'cord', 'cedarN'][(l + (s > 0 ? 1 : 0)) % 3], z = 0.63 + l * 0.9, hh = 0.3 + 0.25 * hsh(l, s + 2, 11), a = s < 0 ? -0.68 : 0.1, b = s < 0 ? -0.1 : 0.68, sh = 0.3 * hsh(l, s + 3, 13);
      box(C, -L / 2 - 0.2 + sh, L / 2 + 0.2 - sh, a, b, z, z + hh, m, { tag: 'lumber.stack', ef: { mat: m, tex: TEX.lumberEnd }, wf: { mat: m, tex: TEX.lumberEnd }, s: { mat: m, tex: TEX.boardsE }, topTex: TEX.boardsE }); }
    C.dims = { w: L + 0.4, d: 1.4, h: 3.0, floor: 0 }; });
  def('yardOffice', 'The yard’s gatehouse', [-1.5, 1.5, -1.2, 1.2], function (C) { const w = 3, d = 2.4, hw = w / 2, hd = d / 2, H = 2.5;
    box(C, -hw, hw, -hd, hd, 0, 0.12, 'conc', { tag: 'office.slab' }); box(C, -hw, hw, -hd, hd, 0.12, H, 'seam', { tag: 'office.wall', tex: TEX.rib, ef: { mat: 'seam', tex: TEX.rib }, wf: { mat: 'seam', tex: TEX.rib }, nf: { mat: 'seam', tex: TEX.rib }, top: 'roof' });
    box(C, -hw - 0.25, hw + 0.25, -hd - 0.45, hd + 0.2, H, H + 0.14, 'roof', { tag: 'office.roof', top: 'roof', topTex: TEX.membrane }); box(C, -hw - 0.25, hw + 0.25, -hd - 0.45, -hd - 0.4, H - 0.1, H, 'trimW', { tag: 'office.fascia' });
    const em = 'win:' + (C.win++); plate(C, -1.25, 0.15, -hd - 0.01, 1.0, 2.05, 'glass', { tag: 'office.window', em }); F(C, [[-1.15, -hd - 0.015, 1.6], [-0.75, -hd - 0.015, 1.6], [-1.05, -hd - 0.015, 1.95]], 'glassHi', { tag: 'office.window', em });
    box(C, -1.32, 0.22, -hd - 0.06, -hd, 0.92, 1.0, 'trimW', { tag: 'office.sill' }); box(C, -0.57, -0.53, -hd - 0.03, -hd, 1.0, 2.05, 'trimW', { tag: 'office.mullion' });
    plate(C, 0.45, 1.3, -hd - 0.01, 0.12, 2.1, 'trimW', { tag: 'office.door' }); plate(C, 0.58, 1.17, -hd - 0.02, 1.2, 1.95, 'glass', { tag: 'office.doorGlass', em: 'win:' + (C.win++) }); box(C, 0.4, 1.35, -hd - 0.3, -hd, 0, 0.12, 'conc', { tag: 'office.step' });
    box(C, -1.0, 1.0, -hd - 0.5, -hd - 0.44, H + 0.14, H + 0.6, 'trimW', { tag: 'words.yard_office' }); for (const e of [-0.5, 0.5]) goose(C, e, -hd - 0.44, H + 0.78);
    lamp(C, 0, 0, 2.2, '#fff1d8', 0.3, 3); C.st.push({ id: 'door.yard_office', verb: 'enter', at: [0.88, -hd + 0.2, 0.12], stand: [0.88, -hd - 0.9] }); C.dims = { w, d, h: H + 0.9, floor: 0.12 }; });
  def('forklift', 'The yard forklift', [-0.7, 0.7, -1.5, 1.2], function (C) { box(C, -0.55, 0.55, -0.6, 1.0, 0.25, 0.95, 'yel', { tag: 'fork.body' }); box(C, -0.55, 0.55, 0.6, 1.05, 0.95, 1.2, 'dark', { tag: 'fork.weight' });
    box(C, -0.25, 0.25, -0.1, 0.4, 0.95, 1.1, 'dark', { tag: 'fork.seat' }); for (const [e, n] of [[-0.5, -0.55], [0.5, -0.55], [-0.5, 0.95], [0.5, 0.95]]) stick(C, [e, n, 0.95], [e, n, 2.1], 0.05, 'dark', { tag: 'fork.guard' });
    box(C, -0.55, 0.55, -0.6, 1.0, 2.1, 2.16, 'dark', { tag: 'fork.roof' }); for (const e of [-0.3, 0.3]) { box(C, e - 0.05, e + 0.05, -0.75, -0.65, 0.1, 2.5, 'steel', { tag: 'fork.mast' }); box(C, e - 0.05, e + 0.05, -1.75, -0.75, 0.12, 0.17, 'steel', { tag: 'fork.tine' }); }
    box(C, -0.4, 0.4, -0.82, -0.75, 0.2, 0.75, 'dark', { tag: 'fork.carriage' });
    for (const s of [-1, 1]) { hcyl(C, s > 0 ? 0.45 : -0.62, s > 0 ? 0.62 : -0.45, -0.35, 0.3, 0.3, 9, 'rubber', { tag: 'fork.tyre', cap: 'yel' }); hcyl(C, s > 0 ? 0.45 : -0.6, s > 0 ? 0.6 : -0.45, 0.7, 0.24, 0.24, 9, 'rubber', { tag: 'fork.tyre', cap: 'yel' }); }
    C.dims = { w: 1.25, d: 2.8, h: 2.5, floor: 0 }; });
  def('shedDisplay', 'A garden shed on display', [-1.3, 1.3, -1.1, 1.1], function (C) { const hw = 1.2, hd = 1.0, H = 2.0, zR = 2.75;
    box(C, -hw, hw, -hd, hd, 0, 0.1, 'deck', { tag: 'shed.skid' }); box(C, -hw, hw, -hd, hd, 0.1, H, 'cedarN', { tag: 'shed.wall', tex: TEX.vboard, ef: { mat: 'cedarN', tex: TEX.vboard }, wf: { mat: 'cedarN', tex: TEX.vboard }, nf: { mat: 'cedarN', tex: TEX.vboard }, noTop: true });
    F(C, [[-hw, -hd, H], [hw, -hd, H], [0, -hd, zR]], 'cedarN', { tag: 'shed.gable', tex: TEX.vboard, uv: [[-hw, H], [hw, H], [0, zR]] }); F(C, [[hw, hd, H], [-hw, hd, H], [0, hd, zR]], 'cedarN', { tag: 'shed.gable' });
    roofQ(C, [-hw - 0.2, hd + 0.2, H - 0.12], [-hw - 0.2, -hd - 0.2, H - 0.12], [0, -hd - 0.2, zR], [0, hd + 0.2, zR], 'roofA', { tex: TEX.roofSh }); roofQ(C, [hw + 0.2, -hd - 0.2, H - 0.12], [hw + 0.2, hd + 0.2, H - 0.12], [0, hd + 0.2, zR], [0, -hd - 0.2, zR], 'roofA', { tex: TEX.roofSh });
    plate(C, -0.75, 0.75, -hd - 0.01, 0.1, 1.85, 'trimW', { tag: 'shed.doors', tex: TEX.vboard }); box(C, -0.02, 0.02, -hd - 0.03, -hd, 0.1, 1.85, 'cedarN', { tag: 'shed.meet' }); for (const e of [-0.79, 0.75]) box(C, e, e + 0.04, -hd - 0.03, -hd, 0.1, 1.9, 'trimW', { tag: 'shed.casing' });
    C.dims = { w: 2.8, d: 2.4, h: zR, floor: 0.1 }; });
  def('planterBench', 'A bench and its planter', [-1.6, 1.6, -0.5, 0.5], function (C) { bench(C, -0.55, 0, 0, 'S', 'cedarN'); box(C, 0.5, 1.5, -0.4, 0.4, 0, 0.6, 'cedarN', { tag: 'planter.box', tex: TEX.vboard, top: 'soil' });
    shrub(C, 1.0, 0, 0.6, 0.34, 'boxw'); for (const e of [0.65, 1.35]) cyl(C, e, -0.22, 0.12, 0.58, 0.8, 6, 'leaf', { tag: 'planter.flowers', top: 'pink' }); C.dims = { w: 2.9, d: 0.8, h: 1.2, floor: 0 }; });

  // ---- the square's and the flats' garden things ------------------------------------------------------------------------------------------------
  def('gardenBed', 'A flower bed', [-1.1, 1.1, -0.5, 0.5], function (C) { const o = C.s.o, w = o.w || 2.2, d = o.d || 1, mix = BLOOMS[o.mix] || BLOOMS.perennial, big = o.mix === 'hydrangea';
    box(C, -w / 2, w / 2, -d / 2, d / 2, 0, 0.1, 'stoneL', { tag: 'bed.edge', top: 'stoneL' }); flat(C, -w / 2 + 0.08, w / 2 - 0.08, -d / 2 + 0.08, d / 2 - 0.08, 0.11, 'soil', { tag: 'bed.soil', tex: TEX.bark });
    const step = big ? 0.62 : 0.36, rows = Math.max(1, Math.round((d - 0.3) / step)), cols = Math.max(1, Math.round((w - 0.3) / step));
    for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) { const e = (cols === 1 ? 0 : (i / (cols - 1) - 0.5) * (w - 0.5)) + (j & 1 ? 0.08 : -0.08), n = rows === 1 ? 0 : (j / (rows - 1) - 0.5) * (d - 0.45), k = hsh(i, j, Math.round(w * 10) + 17);
      if (big) { cyl(C, e, n, 0.27, 0.11, 0.5, 8, 'leaf', { tag: 'bed.leaves', top: 'leaf' }); cyl(C, e, n, 0.22, 0.5, 0.72, 8, mix[Math.floor(k * mix.length)], { tag: 'bed.bloom', top: mix[Math.floor(k * mix.length)] }); }
      else { const h = 0.3 + 0.25 * k; cyl(C, e, n, 0.15, 0.11, 0.11 + h, 6, 'leaf', { tag: 'bed.leaves', top: mix[Math.floor(k * mix.length)] }); } }
    C.dims = { w, d, h: big ? 0.72 : 0.66, floor: 0 }; });
  def('hedge', 'A clipped hedge', [-4, 4, -0.35, 0.35], function (C) { const o = C.s.o, L = o.len || 8, h = o.h || 1, d = o.d || 0.7, t = { mat: 'boxw', tex: TEX.hedge };
    box(C, -L / 2, L / 2, -d / 2, d / 2, 0, h, 'hedgeD', { tag: 'hedge.body', tex: TEX.hedge, s: { mat: 'hedgeD', tex: TEX.hedge }, ef: { mat: 'hedgeD', tex: TEX.hedge }, wf: { mat: 'hedgeD', tex: TEX.hedge }, nf: { mat: 'hedgeD', tex: TEX.hedge }, t });
    C.dims = { w: L, d, h, floor: 0 }; });
  def('lampPost', 'A lantern on its post', [-0.2, 0.2, -0.2, 0.2], function (C) { cyl(C, 0, 0, 0.13, 0, 0.3, 8, 'iron', { tag: 'lamp.base', top: 'iron' }); cyl(C, 0, 0, 0.055, 0.3, 2.55, 6, 'iron', { tag: 'lamp.post' });
    box(C, -0.14, 0.14, -0.14, 0.14, 2.55, 2.6, 'iron', { tag: 'lamp.seat' }); box(C, -0.11, 0.11, -0.11, 0.11, 2.6, 2.92, 'cream', { tag: 'lamp.glass', em: 'glow:amber' });
    for (const [x, y] of [[-0.12, -0.12], [0.12, -0.12], [-0.12, 0.12], [0.12, 0.12]]) box(C, x - 0.015, x + 0.015, y - 0.015, y + 0.015, 2.6, 2.92, 'iron', { tag: 'lamp.frame' });
    box(C, -0.17, 0.17, -0.17, 0.17, 2.92, 2.97, 'iron', { tag: 'lamp.cap' }); cyl(C, 0, 0, 0.08, 2.97, 3.08, 6, 'iron', { tag: 'lamp.cap', top: 'iron' }); lamp(C, 0, 0, 2.75, '#ffcf8a', 0.7, 5); C.dims = { w: 0.35, d: 0.35, h: 3.08, floor: 0 }; });
  def('mailbox', 'A mailbox', [-0.2, 0.2, -0.3, 0.3], function (C) { const st = C.s.o.style || 'white', m = st === 'black' ? 'iron' : st === 'cedar' ? 'cedarN' : 'trimW';
    if (st === 'stone') { box(C, -0.25, 0.25, -0.25, 0.25, 0, 1.15, 'stoneW', { tag: 'mailbox.pier', tex: TEX.stoneC, ef: { mat: 'stoneW', tex: TEX.stoneC }, top: 'stoneL' }); box(C, -0.13, 0.13, -0.27, -0.25, 0.75, 1.0, 'iron', { tag: 'mailbox.door' }); }
    else { box(C, -0.05, 0.05, -0.05, 0.05, 0, 1.0, st === 'cedar' ? 'cedarN' : 'trimW', { tag: 'mailbox.post' }); box(C, -0.11, 0.11, -0.28, 0.22, 1.0, 1.2, m, { tag: 'mailbox.box' }); hcyl(C, -0.11, 0.11, -0.03, 1.2, 0.11, 6, m, { tag: 'mailbox.top' }); box(C, 0.11, 0.13, -0.05, 0.0, 1.15, 1.38, 'red', { tag: 'mailbox.flag' }); }
    C.dims = { w: 0.5, d: 0.5, h: 1.4, floor: 0 }; });
  def('dockBench', 'A bench', [-0.9, 0.9, -0.3, 0.3], function (C) { bench(C, 0, 0, 0, 'S', C.s.o.m || 'cedarN'); C.dims = { w: 1.5, d: 0.5, h: 0.9, floor: 0 }; });
  def('canoe', 'A canoe, upturned', [-2.5, 2.5, -0.5, 0.5], function (C) { const m = C.s.o.m || 'awnG', L = 4.8, hb = 0.44, z0 = 0.55, zk = 1.0, N = 8;
    for (const e of [-1.3, 1.3]) { box(C, e - 0.05, e + 0.05, -0.5, 0.5, z0 - 0.08, z0, 'wood', { tag: 'canoe.horse' }); for (const n of [-0.42, 0.42]) stick(C, [e, n, 0], [e, n * 0.8, z0 - 0.08], 0.06, 'wood', { tag: 'canoe.horse' }); }
    const half = (t) => hb * Math.sqrt(Math.max(0, 1 - Math.pow(Math.abs(t), 2.4)));
    for (let i = 0; i < N; i++) { const t0 = -1 + 2 * i / N, t1 = -1 + 2 * (i + 1) / N, e0 = t0 * L / 2, e1 = t1 * L / 2, b0 = half(t0), b1 = half(t1), k0 = zk - 0.1 * t0 * t0, k1 = zk - 0.1 * t1 * t1;
      F(C, [[e0, -b0, z0], [e1, -b1, z0], [e1, 0, k1], [e0, 0, k0]], m, { tag: 'canoe.hull' }); F(C, [[e1, b1, z0], [e0, b0, z0], [e0, 0, k0], [e1, 0, k1]], m, { tag: 'canoe.hull' }); }
    stick(C, [-L / 2 + 0.1, 0, zk - 0.08], [L / 2 - 0.1, 0, zk - 0.08], 0.05, 'trimW', { tag: 'canoe.keel' }); C.dims = { w: L, d: 0.9, h: zk, floor: 0 }; });

  def('binShelter', 'A bin shelter', [-1.2, 1.2, -0.6, 0.6], function (C) { const hw = 1.15, hd = 0.55, H = 1.35;
    box(C, -hw, hw, hd - 0.05, hd, 0, H, 'cedarN', { tag: 'bins.back', tex: TEX.slats }); for (const e of [-hw, hw - 0.05]) box(C, e, e + 0.05, -hd, hd, 0, H, 'cedarN', { tag: 'bins.side', ef: { mat: 'cedarN', tex: TEX.boardsE }, wf: { mat: 'cedarN', tex: TEX.boardsE } });
    for (const [e, m] of [[-0.55, 'awnG'], [0.55, 'blue']]) { box(C, e - 0.3, e + 0.3, -0.35, 0.35, 0, 1.0, m, { tag: 'bins.bin' }); box(C, e - 0.32, e + 0.32, -0.38, 0.37, 1.0, 1.07, m, { tag: 'bins.lid', top: m }); }
    F(C, [[-hw - 0.1, -hd - 0.1, H + 0.02], [hw + 0.1, -hd - 0.1, H + 0.02], [hw + 0.1, hd + 0.1, H + 0.22], [-hw - 0.1, hd + 0.1, H + 0.22]], 'roofA', { tag: 'bins.roof', tex: TEX.roofSh, uv: [[0, 0], [2.5, 0], [2.5, 1.3], [0, 1.3]] });
    box(C, -hw - 0.1, hw + 0.1, -hd - 0.1, -hd - 0.06, H - 0.06, H + 0.02, 'trimW', { tag: 'bins.fascia' }); C.dims = { w: 2.3, d: 1.1, h: H + 0.22, floor: 0 }; });
  def('raisedBeds', 'Raised beds', [-1.3, 1.3, -0.7, 0.7], function (C) { const o = C.s.o, n = o.n || 1, sd = o.seed | 0;
    for (let b = 0; b < n; b++) { const e = (b - (n - 1) / 2) * 1.5; box(C, e - 0.6, e + 0.6, -0.6, 0.6, 0, 0.4, 'cedarN', { tag: 'beds.box', tex: TEX.boardsE, ef: { mat: 'cedarN', tex: TEX.boardsE }, top: 'cedarN' }); flat(C, e - 0.54, e + 0.54, -0.54, 0.54, 0.41, 'soil', { tag: 'beds.soil', tex: TEX.bark });
      for (let j = 0; j < 3; j++) for (let i = 0; i < 3; i++) { const k = hsh(i + b * 3, j, sd + 23), x = e - 0.36 + i * 0.36, y = -0.36 + j * 0.36; if (k < 0.15) continue; cyl(C, x, y, 0.12, 0.41, 0.55 + 0.25 * k, 6, 'leaf', { tag: 'beds.plant', top: k > 0.8 ? 'red' : k > 0.65 ? 'yel' : 'leaf' }); } }
    C.dims = { w: n * 1.5, d: 1.2, h: 0.8, floor: 0 }; });
  /* The same fence as the Nine Mile Creek picket builder already on main (nmc-shore-kit/nmcShorePieces.js, picketFence): the numbers below are its numbers,
     so a row drawn here and a row drawn there are one fence. Posts every PICKET.bay with caps, two rails, pointed pickets PICKET.pitch apart,
     an arched gate with a latch, roses behind. */
  const PICKET = { h: 0.95, bay: 2.4, pitch: 0.16, post: 0.1, postN: 0.06, half: 0.04, rails: [0.25, 0.72], railH: 0.08, arch: 0.16, roseStep: 2.9 };
  def('picketFence', 'A picket fence', [-3.5, 3.5, -0.2, 1], function (C) { const o = C.s.o, len = o.len || 7, e0 = -len / 2, gate = o.gate || null, m = 'trimW', P = PICKET, h = P.h, fl = Math.floor;
    const runs = gate ? [[0, gate[0]], [gate[1], len]] : [[0, len]];
    for (const [s0, s1] of runs) { if (s1 - s0 < 0.1) continue; const np = Math.max(1, Math.round((s1 - s0) / P.bay));
      for (let k = 0; k <= np; k++) { const e = e0 + s0 + (s1 - s0) * k / np; box(C, e - P.post / 2, e + P.post / 2, P.postN - P.post / 2, P.postN + P.post / 2, 0, h + 0.1, m, { tag: 'fence.post' }); box(C, e - 0.07, e + 0.07, -0.01, 0.13, h + 0.1, h + 0.15, m, { tag: 'fence.postCap', b: 1 }); }
      for (const z of P.rails) box(C, e0 + s0, e0 + s1, 0.02, 0.06, z, z + P.railH, m, { tag: 'fence.rail' });
      const n = Math.max(1, Math.round((s1 - s0) / P.pitch)); for (let k = 0; k < n; k++) { const e = e0 + s0 + (s1 - s0) * (k + 0.5) / n; box(C, e - P.half, e + P.half, 0, 0.02, 0.08, h - 0.06, m, { tag: 'fence.picket', noTop: true });
        F(C, [[e - P.half, 0, h - 0.06], [e + P.half, 0, h - 0.06], [e, 0, h + 0.02]], m, { tag: 'fence.picket' }); } }
    if (gate) { const g0 = e0 + gate[0], g1 = e0 + gate[1], n = Math.max(2, Math.round((g1 - g0) / P.pitch)); for (const z of P.rails) box(C, g0 + 0.04, g1 - 0.04, -0.06, -0.02, z, z + P.railH, m, { tag: 'fence.gate' });
      for (let k = 0; k < n; k++) { const e = g0 + 0.04 + (g1 - g0 - 0.08) * (k + 0.5) / n, t = (k + 0.5) / n, zt = h + P.arch * Math.sin(Math.PI * t); box(C, e - P.half, e + P.half, -0.08, -0.06, 0.1, zt, m, { tag: 'fence.gate' }); }
      box(C, g1 - 0.14, g1 - 0.08, -0.1, -0.08, 0.7, 0.76, 'iron', { tag: 'fence.latch' }); }
    if (o.roses) for (const [s0, s1] of runs) for (let s = s0 + 1.1; s < s1 - 0.6; s += P.roseStep) { const e = e0 + s + (hsh(fl(s * 3), 2, 411) - 0.5) * 0.6, r = 0.42 + 0.14 * hsh(fl(s * 5), 3, 412); shrub(C, e, 0.5, 0, r, 'leaf', hsh(fl(s), 7, 413) > 0.45 ? 'pink' : 'red'); }
    C.dims = { w: len, d: 0.9, h: 1.1, floor: 0 }; });
  def('birdbath', 'A birdbath', [-0.35, 0.35, -0.35, 0.35], function (C) { cyl(C, 0, 0, 0.22, 0, 0.08, 8, 'stoneL', { tag: 'bath.foot', top: 'stoneL' }); cyl(C, 0, 0, 0.08, 0.08, 0.72, 7, 'stoneL', { tag: 'bath.stem' });
    cyl(C, 0, 0, 0.34, 0.72, 0.82, 10, 'stoneL', { tag: 'bath.bowl', top: 'stoneL' }); cyl(C, 0, 0, 0.27, 0.82, 0.825, 10, 'water', { tag: 'bath.water', top: 'water' }); C.dims = { w: 0.7, d: 0.7, h: 0.83, floor: 0 }; });
  def('pottingBench', 'A potting bench', [-0.8, 0.8, -0.35, 0.35], function (C) { for (const [x, y] of [[-0.7, -0.28], [0.7, -0.28]]) box(C, x - 0.04, x + 0.04, y - 0.04, y + 0.04, 0, 0.88, 'cedarN', { tag: 'potting.leg' });
    for (const x of [-0.7, 0.7]) box(C, x - 0.04, x + 0.04, 0.24, 0.32, 0, 1.6, 'cedarN', { tag: 'potting.leg' }); box(C, -0.78, 0.78, -0.34, 0.34, 0.88, 0.94, 'cedarN', { tag: 'potting.top', topTex: TEX.boardsE }); box(C, -0.74, 0.74, -0.3, 0.3, 0.25, 0.3, 'cedarN', { tag: 'potting.shelf' });
    box(C, -0.78, 0.78, 0.2, 0.34, 1.45, 1.5, 'cedarN', { tag: 'potting.high' }); box(C, -0.74, 0.74, 0.3, 0.34, 0.94, 1.45, 'cedarN', { tag: 'potting.back', tex: TEX.slats });
    [[-0.5, 'terra'], [-0.2, 'terra'], [0.35, 'galv']].forEach(([e, m], i) => cyl(C, e, -0.05, 0.1, 0.94, 1.12, 7, m, { tag: 'potting.pot', top: i === 1 ? 'leaf' : 'soil' })); cyl(C, 0.45, 0.27, 0.08, 1.5, 1.66, 6, 'terra', { tag: 'potting.pot', top: 'leaf' });
    C.dims = { w: 1.6, d: 0.7, h: 1.66, floor: 0 }; });
  def('compost', 'A compost bin', [-0.55, 0.55, -0.55, 0.55], function (C) { box(C, -0.5, 0.5, -0.5, 0.5, 0, 0.9, 'cedarN', { tag: 'compost.box', tex: TEX.boardsE, ef: { mat: 'cedarN', tex: TEX.boardsE }, wf: { mat: 'cedarN', tex: TEX.boardsE }, nf: { mat: 'cedarN', tex: TEX.boardsE }, noTop: true });
    flat(C, -0.45, 0.45, -0.45, 0.45, 0.78, 'soil', { tag: 'compost.heap', tex: TEX.bark }); for (const [x, y] of [[-0.5, -0.5], [0.5, -0.5], [-0.5, 0.5], [0.5, 0.5]]) box(C, x - 0.05, x + 0.05, y - 0.05, y + 0.05, 0, 0.98, 'cedarN', { tag: 'compost.post', top: 'cedarN' });
    C.dims = { w: 1.0, d: 1.0, h: 0.98, floor: 0 }; });

  // ---- goosenecks over the two stores' signs: each store's own builder, then the lamps on its front -------------------------------------------
  /* where each store's boards sit (plan metres, read from the delivered models' show.sign faces): [e, the wall's n, the board's head z] */
  /* The stores' big words. The delivered builder grows a 5 x 7 font to 5, 3 and 2 px texels for them. Its letter boxes come out and
     the same word goes back at the same place and size, drawn one art pixel per pixel (lib/lookRules.js). The words, sizes, colours
     and the plates' foot height are the delivered builder's own. */
  const STORE_WORDS = { grocery: [['GROCERY', 5, 'green', 0.12, 'neon:green', 0, 99]], lumber: [['LUMBER', 5, 'cream', 0.12, 'neon:cream', 0, 6.8], ['HARDWARE', 2, 'cream', 0.08, 'neon:cream', 6.8, 99]] };
  const PLATE_WORDS = ['OPEN 7 DAYS', 'BAKERY  DELI'], PLATE_FOOT = 4.22, PLATE_SIZE = 3;
  function redrawWords(C, kind) { if (!LR) return;
    for (const [word, size, mat, d, em, zLo, zHi] of STORE_WORDS[kind] || []) { const zOf = (f) => Math.min(...f.v.map(p => p[2])), mine = (f) => f.tag === 'show.sign' && zOf(f) >= zLo && zOf(f) < zHi, old = C.out.filter(mine); if (!old.length) continue;
      const n = Math.max(...old.flatMap(f => f.v.map(p => -p[1]))), z0 = Math.min(...old.map(zOf)); C.out = C.out.filter(f => !mine(f)); LR.letters(C, word, 0, n, z0, size, mat, { d, em, tag: 'show.sign' }); }
    const plates = C.out.filter(f => f.tag === 'show.plate' && f.tex && f.uv).sort((a, b) => a.uv[0][0] - b.uv[0][0]);
    plates.forEach((f, i) => { if (PLATE_WORDS[i]) f.tex = LR.textTex(PLATE_WORDS[i], (f.uv[0][0] + f.uv[1][0]) / 2, PLATE_FOOT, PLATE_SIZE); }); }
  const STORE_SIGNS = { grocery: [[-1.6, -13.12, 6.05], [1.6, -13.12, 6.05]], lumber: [[-1.4, -12.2, 7.72], [1.4, -12.2, 7.72]] };
  for (const kind of Object.keys(STORE_SIGNS)) { const own = B[kind]; if (!own || own.signLamps) continue;
    B[kind] = function (C) { own(C); redrawWords(C, kind); if (C.s.cut || C.s.o.signLamps === false) return; for (const [e, n, z] of STORE_SIGNS[kind]) goose(C, e, n, z + 0.3); }; B[kind].signLamps = true; }

  /* a main-street block whose sign is a frieze board across its front (the post office): the same two goosenecks over the board,
     at three eighths of its span either side of the middle, clear of the centred word (at a quarter they hung over its first and last letters).
     The board's place is the delivered builder's own: its head at the first floor's height less 0.13, on the front at n -0.12. */
  { const own = B.msBlock; if (own && !own.signLamps) { B.msBlock = function (C) { own(C); const o = C.s.o; if (!o.frieze || o.signLamps === false) return;
      const w = o.w || 8, z = ((o.fl || [4.3])[0]) - 0.13, span = w - 0.8 - (o.cham || 0) - (o.chamW || 0), mid = ((o.chamW || 0) - (o.cham || 0)) / 2;
      for (const t of [-0.375, 0.375]) goose(C, mid + span * t, -0.12, z + 0.3); }; B.msBlock.signLamps = true; } }

  /* goosenecks over a side or chamfer face's shop sign, where the delivered builder's own (at a quarter and three quarters of the bay,
     0.56 m out) stood in front of the words at this view: over the C of CANDY and the F of FUDGE on a corner block's blade signs, and
     over the first letter of a chamfer's fascia word (CAFE, DELI). The bay's own lamps are taken off before it is built and the same
     lamp, by the same builder's numbers, is stood where the words read whole: on an east face, north of the blade (higher on the
     picture than the board it lights); on a west face the mirror of that; on a chamfer, near each end of the board. A south front
     keeps the delivered lamps (its words sit between them). */
  const SIDE_GOOSE = { E: [0.62, 0.92], W: [0.08, 0.38], C: [0.08, 0.92], C2: [0.08, 0.92] }, SIDE_BAYS = { E: 'east', W: 'west', C: 'chamBays', C2: 'chamWBays' };
  /* the delivered shopfront's gooseneck: arm out of the wall over the fascia, the shade, and its light (nmcMainStreet.js shopfront) */
  const GOOSE_ARM = { foot: 1.02, knee: 1.1, kneeOut: 0.5, head: 0.98, headOut: 0.56, rod: 0.03, wall: 0.02, cupR: 0.1, cup0: 0.9, cup1: 1.0, lampZ: 0.86, lampI: 0.5, lampR: 3.0, shopTop: 3.3, base: 0.15 };
  function shopGoose(C, M, u, hd) { const G = GOOSE_ARM, p0 = M(u, hd + G.foot, G.wall), p1 = M(u, hd + G.knee, G.kneeOut), q = M(u, hd + G.head, G.headOut);
    stick(C, p0, p1, G.rod, 'iron', { tag: 'shop.goose' }); stick(C, p1, [q[0], q[1], hd + G.head + 0.06], G.rod, 'iron', { tag: 'shop.goose' });
    cyl(C, q[0], q[1], G.cupR, hd + G.cup0, hd + G.cup1, 6, 'iron', { tag: 'shop.goose', top: 'iron' }); lamp(C, q[0], q[1], hd + G.lampZ, WARM, G.lampI, G.lampR); }
  /* a blade sign on an east face, as the delivered shopfront draws it (arm, board, its word at size 1), lifted BLADE.lift so the whole
     board stands over the bay's awning: at the delivered height the awning's cloth, high at the wall, hid the word's first letter. */
  const BLADE = { lift: 0.55, drop: 0.6, arm: 0.75, armOut: 1.25, rod: 0.04, e0: 0.2, e1: 1.2, half: 0.04, high: 0.62, word: 0.7, foot: 0.18, letterD: 0.02 };
  function bladeSign(C, eb, nb, hd, word, sign, ink) { const G = BLADE, zb = hd - G.drop + G.lift;
    stick(C, [eb, nb, zb + G.arm], [eb + G.armOut, nb, zb + G.arm], G.rod, 'iron', { tag: 'shop.bladeArm' });
    box(C, eb + G.e0, eb + G.e1, nb - G.half, nb + G.half, zb, zb + G.high, sign || 'navy', { tag: 'shop.blade' }); NS.lib.letters(C, word, eb + G.word, nb - G.half, zb + G.foot, 1, ink || 'gilt', { d: G.letterD }); }
  /* a chamfer's shop word. On the slanted fascia the delivered builder's word is a texture squeezed to under four pixels a letter and
     sheared, so CAFE and DELI did not read. The fascia is left plain and the word goes on a board facing the street, hung from the
     chamfer's middle on two rods, at size 1: PLATE.out south of the middle, so its ends clear the slanted wall either side. */
  const PLATE = { out: 0.55, pad: 0.12, half: 0.03, z0: 0.06, z1: 0.42, foot: 0.1, rodZ: 0.7, rodIn: 0.15, rod: 0.03, letterD: 0.02 };
  function chamPlate(C, em, nm, hd, word, sign, ink) { const G = PLATE, hw = NS.lib.textW(word, 1) / 2 + G.pad, n0 = nm - G.out;
    box(C, em - hw, em + hw, n0 - G.half, n0 + G.half, hd + G.z0, hd + G.z1, sign || 'cream', { tag: 'shop.plate' });
    for (const e of [em - hw + G.rodIn, em + hw - G.rodIn]) stick(C, [e, nm, hd + G.rodZ], [e, n0, hd + G.z1], G.rod, 'iron', { tag: 'shop.plateRod' });
    NS.lib.letters(C, word, em, n0 - G.half, hd + G.foot, 1, ink || 'navy', { d: G.letterD }); }
  { const own = B.msBlock; if (own && !own.sideLamps) { B.msBlock = function (C) { const o = C.s.o, R2 = Math.SQRT1_2;
      const hw = (o.w || 8) / 2, d = o.d || 10, ch = o.cham || 0, cw = o.chamW || 0, hd = (o.base != null ? o.base : GOOSE_ARM.base) + GOOSE_ARM.shopTop;
      const faces = [];   // the delivered builder's own faces (nmcMainStreet.js msBlock): a, b, and the bays along them
      if (cw > 0) faces.push({ k: 'C2', a: [-hw, cw], b: [-hw + cw, 0], out: [-R2, -R2] }); if (ch > 0) faces.push({ k: 'C', a: [hw - ch, 0], b: [hw, ch], out: [R2, -R2] });
      faces.push({ k: 'E', a: [hw, ch], b: [hw, d], out: [1, 0] }, { k: 'W', a: [-hw, d], b: [-hw, cw], out: [-1, 0] });
      const lit = [], blades = [], plates = []; const o2 = JSON.parse(JSON.stringify(o));
      for (const f of faces) { const bays = o2[SIDE_BAYS[f.k]]; if (!Array.isArray(bays)) continue; const L = Math.hypot(f.b[0] - f.a[0], f.b[1] - f.a[1]); let u = 0;
        for (const by of bays) { const u0 = u, u1 = Math.min(L, u + (by.w || L)); u = u1; if (!by || !by.s) continue;
          const blade = f.k === 'E' && by.s.blade ? by.s : null; if (blade) { blades.push([f, L, u0, u1, blade.blade, blade.sign, blade.ink]); delete by.s.blade; }
          if ((f.k === 'C' || f.k === 'C2') && by.s.word) { plates.push([f, L, u0, u1, by.s.word, by.s.sign, by.s.ink || by.s.frame]); by.s.word = ''; }
          if (by.s.goose) { by.s.goose = false; lit.push([f, L, u0, u1]); } } }
      if (!lit.length && !blades.length && !plates.length) return own(C);
      const s0 = C.s; C.s = Object.assign({}, s0, { o: o2 }); try { own(C); } finally { C.s = s0; }
      for (const [f, L, u0, u1] of lit) { const dx = (f.b[0] - f.a[0]) / L, dy = (f.b[1] - f.a[1]) / L, M = (uu, z, off) => [f.a[0] + dx * uu + f.out[0] * (off || 0), f.a[1] + dy * uu + f.out[1] * (off || 0), z];
        for (const t of SIDE_GOOSE[f.k]) shopGoose(C, M, u0 + (u1 - u0) * t, hd); }
      for (const [f, L, u0, u1, word, sign, ink] of blades) bladeSign(C, f.a[0], f.a[1] + (u0 + u1) / 2, hd, word, sign, ink);
      for (const [f, L, u0, u1, word, sign, ink] of plates) { const m = (u0 + u1) / 2 / L; chamPlate(C, f.a[0] + (f.b[0] - f.a[0]) * m, f.a[1] + (f.b[1] - f.a[1]) * m, hd, word, sign, ink); } };
    B.msBlock.signLamps = own.signLamps; B.msBlock.sideLamps = true; } }
  /* String lights (ruled 12-05): the game draws the bulbs and their light, from two end points, a count and a colour list. So each
     delivered builder's bulbs and their little lamps come out of its model here, and what they were is kept on C.strings. A run of
     bulb boxes with nothing else between them is one string; its ends are its first and last bulbs. */
  const BULB = /\.bulb$/, BOX_FACES = 5;
  function takeBulbs(C) { if (!LR) return; const keep = [], runs = []; let run = null;
    for (const f of C.out) { if (f.tag && BULB.test(f.tag)) { if (!run || run.part !== f.tag) runs.push(run = { part: f.tag, faces: [] }); run.faces.push(f); } else { keep.push(f); run = null; } }
    if (!runs.length) return; C.out = keep; C.strings = C.strings || [];
    for (const r of runs) { const pts = []; for (let i = 0; i + BOX_FACES <= r.faces.length; i += BOX_FACES) { const vs = r.faces.slice(i, i + BOX_FACES).flatMap(f => f.v), mid = (k) => (Math.min(...vs.map(p => p[k])) + Math.max(...vs.map(p => p[k]))) / 2; pts.push([mid(0), mid(1), mid(2)]); }
      if (pts.length < 2) continue; const ring = r.part === 'band.bulb';
      C.strings.push({ part: r.part, a: pts[0], b: ring ? pts[pts.length >> 1] : pts[pts.length - 1], bulbs: pts.length, ring });
      C.lamps = C.lamps.filter(l => !pts.some(p => Math.hypot(l.p[0] - p[0], l.p[1] - p[1]) < 0.25 && Math.abs(l.p[2] - p[2]) < 0.4)); } }
  for (const kind of ['msBlock', 'msPatio', 'msBandstand']) { const own = B[kind]; if (!own || own.noBulbs) continue; B[kind] = function (C) { own(C); takeBulbs(C); }; B[kind].noBulbs = true; B[kind].signLamps = own.signLamps; }

  root.NmcTownProps = { revision: '1.2 (12-05: the settled look rules; string lights as data)', prefix: PRE, kinds: Object.keys(B).filter(k => k.startsWith(PRE)).map(k => k.slice(PRE.length)), storeSigns: STORE_SIGNS, goose };
})(typeof globalThis !== 'undefined' ? globalThis : this);
