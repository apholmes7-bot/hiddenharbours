/* NINE MILE CREEK WHOLESALE SHOP GOODS AND FIXTURES (globalThis.NmcShopGoods), 1.0.0, 2026-12-03.
   The two wholesalers are entered: goods stand on real shelves indoors and are paid for at a till. These are the
   fixtures and goods the existing sets do not have (the sets: the St Peters store's gondolas, bait box and ice chest;
   LeBlanc's store-front lamps and buoy rack; the field pots, pot floats and rope hanks under Art/Fishing). Each is its
   own piece, drawn THROUGH the fish plant kit like the buildings, so it shares their light and their ramps.

   Each piece's pivot is its GROUND CENTRE (the fixture contract's rule: under the 3/4 camera a bottom-centre pivot sinks
   a piece). Its show face is local +Y (south, toward the camera); the bake draws it at dir 4. A shelf comes twice: the
   stocked goods sprite (o.stocked true) and the bare shelf, the empty cover (o.stocked false), so a sold-out line can
   genuinely be bare (docs/design/shop-at-the-shelf.md 2.2).

   Boat gear:    tradeCounter (o.len 2.6, a till), demoCase (a demo Loran-C and sounder on a glass case),
                 electronicsShelf (boxed electronics), antennaReels (cable reels on a stand, VHF whips in a bin).
   Fishing gear: tradeCounter (o.len 4.5, a till and a platform scale), ropeCoils, twineShelf (twine spools),
                 potStack, floatBins, netBales, oilskinRack (oilskins on a rail, boots under). */
(function (root) {
  'use strict';
  const VERSION = '1.0.0';

  function install(NF) {
    const B = root.NmcWHBase; if (!B) throw new Error('NmcShopGoods needs lib/kitBase.js');
    const K = B.make(NF), { Fx, boxX, HINT, southQuad, stick, cyl } = K;
    const h2 = B.hash2;
    const piece = (key, id, name, size, defaults, build, notes) => ({
      id, name, defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: (s) => { const z = typeof size === 'function' ? size(s) : size; return [[[-z[0] / 2, -z[1] / 2], [z[0] / 2, -z[1] / 2], [z[0] / 2, z[1] / 2], [-z[0] / 2, z[1] / 2]]]; },
      defaults, bake: { facings: [4], note: 'shown at dir 4, the show face to the camera' },
      build(o) { const out = [], A = { note: 'ground centre pivot; local metres' }; build(out, o, A); return { faces: out, mats: K.M(out), anchors: A }; }, notes });

    // ---- a till: base, cash drawer, the keys on a slope, the readout head (lit green), a paper roll
    function till(out, x, y, z) {
      boxX(out, x - 0.22, x + 0.22, y - 0.2, y + 0.2, z, z + 0.1, 'cast', 'till.drawer');
      Fx(out, [[x - 0.2, y + 0.18, z + 0.1], [x + 0.2, y + 0.18, z + 0.1], [x + 0.2, y - 0.05, z + 0.2], [x - 0.2, y - 0.05, z + 0.2]], 'lineW', 0.1, 'till.keys', { hint: [0, 0.4, 1], tex: 'chequer' });
      boxX(out, x - 0.2, x + 0.2, y - 0.2, y - 0.05, z + 0.1, z + 0.22, 'cast', 'till.body');
      boxX(out, x - 0.05, x + 0.05, y - 0.16, y - 0.1, z + 0.22, z + 0.3, 'cast', 'till.neck');
      boxX(out, x - 0.12, x + 0.12, y - 0.18, y - 0.08, z + 0.3, z + 0.38, 'cast', 'till.head');
      southQuad(out, y - 0.075, x - 0.09, x + 0.09, z + 0.32, z + 0.36, 'lampG', 0.2, 'till.readout');
      cyl(out, x + 0.15, y - 0.12, z + 0.22, z + 0.27, 0.04, 0.04, 8, 'lineW', 'till.roll');
      boxX(out, x - 0.21, x + 0.21, y + 0.19, y + 0.205, z + 0.02, z + 0.08, 'galv', 'till.drawer.lip');
    }
    // ---- a counter run: a plinth, a panelled customer face, a laminate top
    function counter(out, len, depth, h, face) {
      const x0 = -len / 2, x1 = len / 2, y0 = -depth / 2, y1 = depth / 2;
      boxX(out, x0 + 0.05, x1 - 0.05, y0 + 0.05, y1 - 0.06, 0, 0.1, 'cast', 'counter.plinth');
      boxX(out, x0, x1, y0, y1 - 0.02, 0.1, h - 0.04, face, 'counter.body', { tex: 'vboard' });
      for (let k = 1; k < Math.round(len / 0.9); k++) { const x = x0 + k * len / Math.round(len / 0.9); boxX(out, x - 0.025, x + 0.025, y1 - 0.02, y1 + 0.01, 0.1, h - 0.04, 'wood', 'counter.stile'); }
      boxX(out, x0 - 0.03, x1 + 0.03, y0 - 0.03, y1 + 0.04, h - 0.04, h, 'lino', 'counter.top');
    }
    // ---- a retail box, printed: white card with a coloured band and a darker end
    function retailBox(out, x0, x1, y0, y1, z0, z1, band, tag) {
      boxX(out, x0, x1, y0, y1, z0, z1, 'lineW', tag || 'box');
      const zb0 = z0 + (z1 - z0) * 0.3, zb1 = z0 + (z1 - z0) * 0.62;
      southQuad(out, y1 + 0.003, x0, x1, zb0, zb1, band, 0.1, (tag || 'box') + '.band');
    }
    // ---- shelving open to the camera: two end frames, a back, n shelves; fill(x0, x1, y0, y1, z, level) stocks each
    function shelfUnit(out, w, d, h, n, frame, back, fill) {
      const x0 = -w / 2, x1 = w / 2, y0 = -d / 2, y1 = d / 2;
      southQuad(out, y0 + 0.02, x0, x1, 0.08, h, back, -0.2, 'shelf.back');
      for (const x of [x0, x1 - 0.04]) boxX(out, x, x + 0.04, y0, y1, 0, h, frame, 'shelf.end');
      boxX(out, x0, x1, y0, y1, 0, 0.1, frame, 'shelf.kick');
      for (let k = 0; k < n; k++) { const z = 0.1 + k * (h - 0.25) / (n - 1);
        boxX(out, x0 + 0.04, x1 - 0.04, y0 + 0.02, y1, z, z + 0.03, frame, 'shelf.level');
        boxX(out, x0 + 0.04, x1 - 0.04, y1 - 0.01, y1 + 0.005, z - 0.04, z + 0.03, 'lineW', 'shelf.ticket');
        if (fill && k < n - 1 || fill && n === 1) fill(x0 + 0.06, x1 - 0.06, y0 + 0.05, y1 - 0.03, z + 0.03, k); }
      boxX(out, x0, x1, y0, y1, h - 0.03, h, frame, 'shelf.top');
      if (fill) fill(x0 + 0.06, x1 - 0.06, y0 + 0.05, y1 - 0.03, h, n - 1);
    }

    const P = {};
    // =================================================================================================================
    //  THE TRADE COUNTERS (both shops): the length is the shell's counter block (boat gear 2.6 m, fishing gear 4.5 m)
    // =================================================================================================================
    P.tradeCounter = piece('tradeCounter', 'fixture.nmc_wholesale_trade_counter', 'Trade counter with a till', (s) => [s.len + 0.06, s.depth + 0.07],
      { len: 2.6, depth: 0.55, scale: false, face: 'slate' }, (out, o, A) => {
        const L = o.len, D = o.depth, H = 1.05; counter(out, L, D, H, o.face);
        till(out, -L / 2 + 0.38, -0.02, H);                                                   // the till at the east end, where the keeper stands
        A.till = [-L / 2 + 0.38, -0.02, H];
        // a pad of order forms on a clip board, a spike, a counter bell
        boxX(out, 0.1, 0.42, -0.12, 0.14, H, H + 0.015, 'lineW', 'counter.forms'); boxX(out, 0.22, 0.3, 0.1, 0.13, H + 0.015, H + 0.03, 'galv', 'counter.clip');
        stick(out, [0.62, 0.0, H], [0.62, 0.0, H + 0.14], 0.02, 'galv', 'counter.spike'); boxX(out, 0.58, 0.66, -0.04, 0.04, H, H + 0.02, 'cast', 'counter.spike.base');
        cyl(out, -L / 2 + 0.8, 0.1, H, H + 0.05, 0.05, 0.03, 8, 'galv', 'counter.bell');
        if (o.scale) {                                                                         // a platform scale for twine and rope sold by the pound
          const x = L / 2 - 0.55; boxX(out, x - 0.25, x + 0.25, -0.2, 0.2, H, H + 0.05, 'lineW', 'scale.base'); boxX(out, x - 0.22, x + 0.22, -0.17, 0.17, H + 0.05, H + 0.07, 'galv', 'scale.pan');
          boxX(out, x - 0.06, x + 0.06, -0.2, -0.14, H + 0.07, H + 0.32, 'lineW', 'scale.post'); boxX(out, x - 0.14, x + 0.14, -0.21, -0.13, H + 0.32, H + 0.5, 'lineW', 'scale.dial');
          southQuad(out, -0.129, x - 0.1, x + 0.1, H + 0.35, H + 0.47, 'siding', 0.3, 'scale.face');
          // a spool of twine on the pan, a twine cutter
          cyl(out, x + 0.05, 0, H + 0.07, H + 0.25, 0.08, 0.08, 10, 'orange', 'scale.spool');
          boxX(out, x - 0.6, x - 0.4, -0.08, 0.08, H, H + 0.04, 'cast', 'cutter'); stick(out, [x - 0.5, 0, H + 0.04], [x - 0.5, 0.0, H + 0.2], 0.02, 'galv', 'cutter.blade');
          A.scale = [x, 0, H];
        } else {                                                                               // a rack of catalogues and a tide-table box
          boxX(out, L / 2 - 0.55, L / 2 - 0.15, -0.18, 0.05, H, H + 0.04, 'wood', 'catalogues.tray');
          for (let k = 0; k < 3; k++) boxX(out, L / 2 - 0.53 + k * 0.13, L / 2 - 0.42 + k * 0.13, -0.15, 0.02, H + 0.04, H + 0.2 - k * 0.02, ['canvasB', 'orange', 'navy'][k], 'catalogue');
        }
        A.serve = [0, -D / 2 - 0.45, 0]; A.customer = [0, D / 2 + 0.5, 0];
      }, 'The trade counter, seller behind it (north), customer in front. o.len is the shell block\'s length: 2.6 (boat gear, block TradeCounter x 1.8..4.4) or 4.5 (fishing gear, block TradeCounter x 3.0..7.5); o.scale adds the platform scale for goods sold by weight.');

    // =================================================================================================================
    //  BOAT GEAR WHOLESALE
    // =================================================================================================================
    // the demo case: a glass-fronted case against the back wall, a demo Loran-C and a depth sounder on it, switched on
    P.demoCase = piece('demoCase', 'fixture.nmc_boat_gear_demo_case', 'Demo case with a Loran-C and a sounder', [3.2, 0.5], {}, (out, o, A) => {
      const L = 3.2, D = 0.5, H = 1.0, x0 = -L / 2, x1 = L / 2;
      boxX(out, x0, x1, -D / 2, D / 2, 0, 0.32, 'wood', 'case.base', { tex: 'vboard' });
      southQuad(out, D / 2 + 0.005, x0 + 0.03, x1 - 0.03, 0.36, H - 0.04, 'glass', 0.45, 'case.glass');
      boxX(out, x0, x1, -D / 2, D / 2, 0.32, 0.36, 'alum', 'case.rail'); boxX(out, x0, x1, -D / 2, D / 2, H - 0.04, H, 'alum', 'case.top');
      for (const x of [x0, x1 - 0.03]) boxX(out, x, x + 0.03, -D / 2, D / 2, 0.32, H, 'alum', 'case.post');
      Fx(out, [[x0 + 0.03, -D / 2, H - 0.035], [x1 - 0.03, -D / 2, H - 0.035], [x1 - 0.03, D / 2, H - 0.035], [x0 + 0.03, D / 2, H - 0.035]], 'glass', 0.35, 'case.lid', { hint: HINT.T });
      // inside, seen through the front glass: a row of boxed units on the glass shelf (drawn on the glass as the case's goods)
      for (let k = 0; k < 6; k++) { const a = x0 + 0.15 + k * 0.5; southQuad(out, D / 2 + 0.008, a, a + 0.34, 0.45, 0.68, k % 2 ? 'canvasB' : 'lineW', 0.2, 'case.goods'); southQuad(out, D / 2 + 0.009, a, a + 0.34, 0.55, 0.6, k % 2 ? 'lineW' : 'navy', 0.2, 'case.goods.band'); }
      // THE DEMO LORAN-C: a grey-black receiver, its green LED readout lit, a keypad, on a little stand
      { const x = 0.85, y = -0.02, z = H; boxX(out, x - 0.2, x + 0.2, y - 0.14, y + 0.12, z, z + 0.03, 'alum', 'loran.stand');
        boxX(out, x - 0.18, x + 0.18, y - 0.13, y + 0.1, z + 0.03, z + 0.19, 'cast', 'loran.body');
        southQuad(out, y + 0.101, x - 0.15, x + 0.03, z + 0.11, z + 0.17, 'lampG', 0.3, 'loran.readout');
        southQuad(out, y + 0.101, x + 0.06, x + 0.16, z + 0.05, z + 0.17, 'lineW', 0.1, 'loran.keys', { tex: 'chequer' });
        stick(out, [x - 0.12, y - 0.1, z + 0.19], [x - 0.2, y - 0.25, z + 0.48], 0.02, 'cast', 'loran.whip');
        boxX(out, x - 0.12, x + 0.12, y + 0.14, y + 0.16, z, z + 0.06, 'lineW', 'loran.card'); A.loran = [x, y, z]; }
      // THE DEMO SOUNDER: a hooded display, its screen lit green with the bottom trace
      { const x = -0.55, y = -0.02, z = H; boxX(out, x - 0.16, x + 0.16, y - 0.12, y + 0.12, z, z + 0.03, 'alum', 'sounder.stand');
        boxX(out, x - 0.14, x + 0.14, y - 0.1, y + 0.08, z + 0.03, z + 0.27, 'cast', 'sounder.body');
        boxX(out, x - 0.15, x + 0.15, y - 0.1, y + 0.13, z + 0.26, z + 0.29, 'cast', 'sounder.hood');
        southQuad(out, y + 0.081, x - 0.11, x + 0.11, z + 0.08, z + 0.24, 'lampG', 0.1, 'sounder.screen');
        southQuad(out, y + 0.082, x - 0.11, x + 0.11, z + 0.1, z + 0.12, 'lampG', 0.5, 'sounder.trace');
        southQuad(out, y + 0.082, x - 0.11, x + 0.11, z + 0.065, z + 0.075, 'lineW', 0.0, 'sounder.keys');
        boxX(out, x - 0.12, x + 0.12, y + 0.14, y + 0.16, z, z + 0.06, 'lineW', 'sounder.card'); A.sounder = [x, y, z]; }
      // a transducer on a stub of board, a coil of its cable, a boxed unit beside
      boxX(out, -1.35, -1.05, -0.1, 0.12, H, H + 0.03, 'ptwood', 'transducer.board'); cyl(out, -1.2, 0.01, H + 0.03, H + 0.1, 0.05, 0.06, 8, 'cast', 'transducer');
      cyl(out, -1.2, 0.0, H + 0.1, H + 0.12, 0.09, 0.09, 10, 'hose', 'transducer.cable');
      retailBox(out, 1.2, 1.5, -0.12, 0.1, H, H + 0.2, 'navy', 'box.demo');
    }, 'The glass case against the stock room wall (shell block ElectronicsCase, x -4.2..-1.0), the demo units on top, switched on: the Loran-C (left as seen) and the depth sounder (right). Their screens are lit in the picture; they are display, not the instruments on a helm.');

    // shelving of boxed electronics (stocked) or bare (the empty cover)
    P.electronicsShelf = piece('electronicsShelf', 'fixture.nmc_boat_gear_electronics_shelf', 'Shelving: boxed electronics', [1.8, 0.45], { stocked: true }, (out, o) => {
      const bands = ['navy', 'canvasB', 'orange', 'flagR', 'teal', 'navy'];
      shelfUnit(out, 1.8, 0.45, 2.0, 4, 'galv', 'slate', o.stocked ? (x0, x1, y0, y1, z, lv) => {
        let x = x0; let i = 0;
        while (x < x1 - 0.12) { const w = [0.3, 0.22, 0.36, 0.26][(h2(lv, i) % 4)], h = [0.22, 0.3, 0.18, 0.34][h2(i, lv * 3) % 4], d = Math.min(y1 - y0, [0.3, 0.36, 0.26][h2(i, lv) % 3]);
          if (x + w > x1) break; if (lv === 3 && h > 0.26) { i++; continue; }
          retailBox(out, x, x + w - 0.02, y1 - d, y1, z, z + h, bands[h2(lv * 7, i) % bands.length], 'box.electronics');
          if (h < 0.24 && h2(i, lv + 9) % 2) retailBox(out, x + 0.02, x + w - 0.04, y1 - d + 0.02, y1 - 0.02, z + h, z + h + 0.16, bands[h2(i + 3, lv) % bands.length], 'box.electronics');
          x += w; i++; }
      } : null);
    }, 'Shelving open to the camera, 1.8 m wide, four levels: retail boxes (sounders, Loran sets, VHF radios, compasses) in white card with coloured bands. o.stocked false is the bare shelf, the empty cover. At dir 4 a shelf against an east or west wall shows only its end: stand it against a north wall or partition, facing the door, for its goods to read.');

    // the antenna and cable display: three cable reels on a stand, whips standing in a bin, a boxed antenna
    P.antennaReels = piece('antennaReels', 'fixture.nmc_boat_gear_antenna_reels', 'Antennas and cable reels', [1.7, 0.7], {}, (out) => {
      // the reel rack: two uprights and a top bar; three reels hang side by side on short axles, their faces to the camera
      const zA = 0.62, R = 0.3, r = 0.17, w = 0.16, n = 16;
      for (const x of [-0.02, 1.32]) { boxX(out, x - 0.03, x + 0.03, -0.05, 0.05, 0, 1.0, 'iron', 'rack.post'); boxX(out, x - 0.05, x + 0.05, -0.3, 0.3, 0, 0.04, 'iron', 'rack.foot'); }
      boxX(out, -0.05, 1.35, -0.05, 0.05, 0.96, 1.02, 'iron', 'rack.bar');
      const disc = (cx, cz, rad) => { const v = []; for (let k = 0; k < n; k++) { const t = (k + 0.5) / n * 2 * Math.PI; v.push([cx + Math.cos(t) * rad, cz + Math.sin(t) * rad]); } return v; };
      [[0.22, 'hose'], [0.65, 'flagR'], [1.08, 'galv']].forEach(([x, cab]) => {
        stick(out, [x, -0.06, 0.99], [x, -0.06, zA + 0.03], 0.03, 'iron', 'reel.hanger');
        K.northPoly(out, -w / 2, disc(x, zA, R), 'ptwood', -0.15, 'reel.flange');
        for (let k = 0; k < n; k++) { const a = (k + 0.5) / n * 2 * Math.PI, c = (k + 1.5) / n * 2 * Math.PI;   // the drum of cable between the flanges
          Fx(out, [[x + Math.cos(a) * r, -w / 2, zA + Math.sin(a) * r], [x + Math.cos(c) * r, -w / 2, zA + Math.sin(c) * r], [x + Math.cos(c) * r, w / 2, zA + Math.sin(c) * r], [x + Math.cos(a) * r, w / 2, zA + Math.sin(a) * r]], cab, 0, 'reel.cable', { hint: [Math.cos(a + 0.2), 0, Math.sin(a + 0.2)] }); }
        K.southPoly(out, w / 2, disc(x, zA, R), 'ptwood', 0.1, 'reel.flange');
        K.southPoly(out, w / 2 + 0.005, disc(x, zA, r + 0.02), cab, 0.0, 'reel.cable.face');   // the cable wound to just short of the rim, seen through
        K.southPoly(out, w / 2 + 0.01, disc(x, zA, 0.045), 'iron', 0.0, 'reel.hub');
        stick(out, [x + r * 0.7, w / 2, zA - r * 0.7], [x + r * 0.9, w / 2 + 0.25, 0.02], 0.025, cab, 'reel.end');      // the loose end, down to the floor to be cut
        boxX(out, x - 0.07, x + 0.07, w / 2 + 0.005, w / 2 + 0.015, zA + R + 0.02, zA + R + 0.1, 'lineW', 'reel.ticket'); });
      // the whip bin: a blue drum, five fibreglass whips, a boxed long antenna standing beside
      cyl(out, -0.42, 0.05, 0, 0.55, 0.22, 0.22, 12, 'tote', 'bin'); cyl(out, -0.42, 0.05, 0.55, 0.57, 0.23, 0.23, 12, 'tote', 'bin.rim', true);
      for (const [dx, dy, h, lean] of [[-0.08, -0.06, 2.3, 0.08], [0.07, -0.04, 1.9, -0.05], [0.0, 0.08, 2.5, 0.02], [-0.1, 0.07, 1.6, -0.1], [0.1, 0.06, 1.3, 0.1]])
        stick(out, [-0.42 + dx, 0.05 + dy, 0.3], [-0.42 + dx + lean, 0.05 + dy, h], 0.035, 'lineW', 'whip');
      boxX(out, -0.82, -0.7, 0.2, 0.32, 0, 1.55, 'lineW', 'box.antenna'); southQuad(out, 0.321, -0.82, -0.7, 0.6, 0.95, 'canvasB', 0.1, 'box.antenna.band');
    }, 'A floor display: three cable reels hung on a rack, faces to the camera (coax, red power cable, grey), and VHF whip antennas standing in a blue drum with a boxed antenna beside.');

    // =================================================================================================================
    //  FISHING GEAR WHOLESALE
    // =================================================================================================================
    // coils of rope stacked on a pallet: manila, blue and yellow polypropylene, orange, two high
    P.ropeCoils = piece('ropeCoils', 'prop.nmc_fishing_gear_rope_coils', 'Coils of rope on a pallet', [1.2, 1.2], {}, (out) => {
      boxX(out, -0.6, 0.6, -0.6, 0.6, 0, 0.13, 'ptwood', 'pallet', { topTex: 'plank' });
      const M = [['rope', 'tote', 'flowerY', 'orange'], ['tote', 'rope', 'orange', 'flowerY']];
      for (let k = 0; k < 2; k++) for (let i = 0; i < 2; i++) for (let j = 0; j < 2; j++) {
        const cx = (i - 0.5) * 0.58, cy = (j - 0.5) * 0.58, z = 0.13 + k * 0.33, m = M[k][i * 2 + j];
        if (k === 1 && i === 1 && j === 1) continue;                                     // one taken off the top
        const n = 14; for (let s = 0; s < n; s++) { const a = (s + 0.5) / n * 2 * Math.PI, b = (s + 1.5) / n * 2 * Math.PI, R = 0.28;
          Fx(out, [[cx + R * Math.cos(a), cy + R * Math.sin(a), z], [cx + R * Math.cos(b), cy + R * Math.sin(b), z], [cx + R * Math.cos(b), cy + R * Math.sin(b), z + 0.31], [cx + R * Math.cos(a), cy + R * Math.sin(a), z + 0.31]], m, Math.sin(a) < 0 ? -0.1 : 0.05, 'coil.side', { hint: [Math.cos(a + 0.22), Math.sin(a + 0.22), 0], tex: 'coil' }); }
        cyl(out, cx, cy, z + 0.3, z + 0.31, 0.27, 0.27, 14, m, 'coil.top');
        cyl(out, cx, cy, z + 0.31, z + 0.315, 0.1, 0.1, 10, 'chalk', 'coil.eye');
        }
      boxX(out, 0.3, 0.52, 0.55, 0.62, 0.3, 0.42, 'lineW', 'ticket');
    }, 'Coils of rope, manila and polypropylene, strapped and stacked two high on a pallet (shell block RopeCoils, 1.2 x 1.2 m).');

    // a shelf of twine spools: tubes standing in rows by colour, balls of tarred twine on the top shelf
    P.twineShelf = piece('twineShelf', 'fixture.nmc_fishing_gear_twine_shelf', 'Shelving: twine spools', [1.8, 0.45], { stocked: true }, (out, o) => {
      const rows = [['orange', 'orange', 'lineW', 'lineW', 'canvasG', 'canvasG'], ['tote', 'tote', 'flowerY', 'flowerY', 'hose', 'lineW'], ['canvasG', 'orange', 'orange', 'lineW', 'tote', 'flagR']];
      shelfUnit(out, 1.8, 0.45, 1.85, 4, 'wood', 'board', o.stocked ? (x0, x1, y0, y1, z, lv) => {
        if (lv === 3) { for (let i = 0; i < 6; i++) { const cx = x0 + 0.14 + i * (x1 - x0 - 0.28) / 5; if (h2(i, 4) % 5 === 0) continue; cyl(out, cx, (y0 + y1) / 2, z, z + 0.2, 0.1, 0.1, 10, 'rope', 'twine.manila'); cyl(out, cx, (y0 + y1) / 2, z + 0.2, z + 0.24, 0.1, 0.05, 10, 'rope', 'twine.manila.top'); } return; }
        const cols = rows[lv], n = 9;
        for (let i = 0; i < n; i++) for (let j = 0; j < 2; j++) { const cx = x0 + 0.09 + i * (x1 - x0 - 0.18) / (n - 1), cy = y1 - 0.09 - j * 0.17;
          if (h2(i * 3 + lv, j) % 11 === 0) continue;
          const m = cols[Math.floor(i * cols.length / n)];
          cyl(out, cx, cy, z, z + 0.2, 0.075, 0.075, 10, m, 'spool'); cyl(out, cx, cy, z + 0.2, z + 0.21, 0.03, 0.03, 6, 'chalk', 'spool.core'); }
      } : null);
    }, 'Wooden shelving of twine: spools standing in rows by colour (orange, white, green, blue, yellow, black), balls of manila twine on the top. o.stocked false is the bare shelf. Read note: as the electronics shelf, it wants a north-facing wall to read.');

    // stacked wire pots: lobster traps in vinyl-coated wire, two columns four high, a pair of heads showing
    P.potStack = piece('potStack', 'prop.nmc_fishing_gear_pot_stack', 'Stacked pots', [2.0, 2.0], {}, (out) => {
      const W = 0.95, D = 0.6, H = 0.4, grid = (u, v) => B.fr1(u, 0.2) < 0.18 || B.fr1(v, 0.2) < 0.18 ? -1 : 0;
      const pot = (cx, cy, z, rot) => { const w = rot ? D : W, d = rot ? W : D, x0 = cx - w / 2, x1 = cx + w / 2, y0 = cy - d / 2, y1 = cy + d / 2;
        const o = { tex: null };
        for (const [v, h, b] of [[[[x0, y1, z], [x1, y1, z], [x1, y1, z + H], [x0, y1, z + H]], HINT.S, 0.15], [[[x0, y0, z], [x1, y0, z], [x1, y0, z + H], [x0, y0, z + H]], HINT.N, -0.15],
          [[[x1, y0, z], [x1, y1, z], [x1, y1, z + H], [x1, y0, z + H]], HINT.W, 0], [[[x0, y0, z], [x0, y1, z], [x0, y1, z + H], [x0, y0, z + H]], HINT.E, -0.3],
          [[[x0, y0, z + H], [x1, y0, z + H], [x1, y1, z + H], [x0, y1, z + H]], HINT.T, 0.1]]) {
          const f = []; Fx(f, v, 'trapwire', b, 'pot.wire', { hint: h }); f[0].uv = f[0].v.map(p => [p[0] + p[1], p[2] + (h === HINT.T ? p[1] : 0)]); f[0].tex = grid; out.push(f[0]); }
        // the frame's edges in a darker rod, the runners, the buoy-line bridle on top
        for (const [xa, ya] of [[x0, y1], [x1, y1]]) boxX(out, xa - 0.015, xa + 0.015, ya - 0.015, ya + 0.015, z, z + H, 'iron', 'pot.frame');
        boxX(out, x0, x1, y1 - 0.015, y1 + 0.015, z + H - 0.03, z + H, 'iron', 'pot.frame'); boxX(out, x0, x1, y1 - 0.015, y1 + 0.015, z, z + 0.03, 'iron', 'pot.frame');
        boxX(out, cx + 0.25, cx + 0.3, y1 - 0.005, y1 + 0.01, z + 0.22, z + 0.3, 'lineY', 'pot.tag'); };
      for (let k = 0; k < 4; k++) { pot(-0.48, 0.18, k * 0.41, false); if (k < 3) pot(0.5, 0.18, k * 0.41, false); }
      for (let k = 0; k < 2; k++) pot(0.0, -0.62, k * 0.41, false);
    }, 'Stacked lobster pots in green vinyl-coated wire: one column four high, one three, a low stack of two behind (shell block PotStack, 2 x 2 m, 1.8 m high).');

    // bulk bins of floats: two grey bins heaped with floats, sorted by colour
    P.floatBins = piece('floatBins', 'prop.nmc_fishing_gear_float_bins', 'Bins of floats', [2.0, 0.9], {}, (out) => {
      const bin = (cx, mats, seed) => { const x0 = cx - 0.48, x1 = cx + 0.48, y0 = -0.4, y1 = 0.4, h = 0.62;
        boxX(out, x0, x1, y0, y1, 0.1, h, 'alum', 'bin.wall', { noTop: true });
        for (const x of [x0 + 0.06, x1 - 0.06]) for (const y of [y0 + 0.06, y1 - 0.06]) boxX(out, x - 0.05, x + 0.05, y - 0.05, y + 0.05, 0, 0.1, 'cast', 'bin.foot');
        boxX(out, x0, x1, y1 - 0.02, y1, h - 0.06, h, 'alum', 'bin.lip');
        Fx(out, [[x0 + 0.03, y0 + 0.03, h - 0.12], [x1 - 0.03, y0 + 0.03, h - 0.12], [x1 - 0.03, y1 - 0.03, h - 0.12], [x0 + 0.03, y1 - 0.03, h - 0.12]], 'chalk', 0, 'bin.inside', { hint: HINT.T });
        for (let i = 0; i < 5; i++) for (let j = 0; j < 4; j++) { const r = h2(i + seed, j * 5);
          const fx = x0 + 0.12 + i * 0.18 + (r % 5) * 0.01, fy = y0 + 0.12 + j * 0.18, fz = h - 0.14 + (r % 7) * 0.012 + (i + j) % 2 * 0.04, m = mats[r % mats.length];
          cyl(out, fx, fy, fz, fz + 0.12, 0.08, 0.09, 8, m, 'float'); cyl(out, fx, fy, fz + 0.12, fz + 0.16, 0.09, 0.03, 8, m, 'float.top'); }
        southQuad(out, y1 + 0.005, cx - 0.16, cx + 0.16, h - 0.32, h - 0.16, 'lineW', 0.2, 'bin.card'); };
      bin(-0.5, ['orange', 'orange', 'flagR'], 1); bin(0.5, ['flowerY', 'lineW', 'flowerY'], 7);
    }, 'Two grey bulk bins heaped with floats: orange and red in one, yellow and white in the other, a price card on each.');

    // bales of net: compressed, strapped, green and orange, stacked
    P.netBales = piece('netBales', 'prop.nmc_fishing_gear_net_bales', 'Bales of net', [1.6, 1.4], {}, (out) => {
      const mesh = (u, v) => { const row = Math.floor(v / 0.16); return B.fr1(v + (B.hash2(Math.floor(u / 0.35), row) % 5) * 0.012, 0.16) < 0.2 ? -1 : 0; };   // folds of net pressed in layers
      const bale = (x0, x1, y0, y1, z0, z1, m) => { const f = []; boxX(f, x0, x1, y0, y1, z0, z1, m, 'bale', {});
        for (const q of f) { q.uv = q.v.map(p => [p[0] + p[1], p[2] + p[1] * 0.5]); q.tex = mesh; out.push(q); }
        for (const x of [x0 + (x1 - x0) * 0.25, x0 + (x1 - x0) * 0.75]) { boxX(out, x - 0.02, x + 0.02, y1, y1 + 0.01, z0, z1, 'lineW', 'bale.strap'); boxX(out, x - 0.02, x + 0.02, y0, y1, z1, z1 + 0.01, 'lineW', 'bale.strap'); }
        southQuad(out, y1 + 0.012, x0 + 0.08, x0 + 0.26, z1 - 0.2, z1 - 0.08, 'lineW', 0.2, 'bale.tag'); };
      boxX(out, -0.8, 0.8, -0.7, 0.7, 0, 0.13, 'ptwood', 'pallet', { topTex: 'plank' });
      bale(-0.78, -0.02, 0.0, 0.68, 0.13, 0.6, 'canvasG'); bale(0.02, 0.78, 0.0, 0.68, 0.13, 0.62, 'canvasG');
      bale(-0.78, 0.0, -0.68, -0.02, 0.13, 0.58, 'orange'); bale(0.02, 0.78, -0.68, -0.02, 0.13, 0.6, 'canvasG');
      bale(-0.7, 0.05, -0.6, 0.6, 0.62, 1.08, 'orange'); bale(0.12, 0.72, -0.55, 0.55, 0.62, 1.02, 'canvasG');
    }, 'Bales of net on a pallet, compressed and strapped: green nylon and orange, two layers (shell block NetBales, 1.6 x 1.4 m, 1.2 m high).');

    // oilskins on a rail: jackets and bib pants in yellow and orange, boots on the floor under
    P.oilskinRack = piece('oilskinRack', 'fixture.nmc_fishing_gear_oilskin_rack', 'Oilskins on a rail', [1.7, 0.6], {}, (out) => {
      const W = 1.7, H = 1.65, x0 = -W / 2, x1 = W / 2;
      for (const x of [x0 + 0.05, x1 - 0.05]) { stick(out, [x, 0, 0.05], [x, 0, H], 0.04, 'galv', 'rail.post'); boxX(out, x - 0.04, x + 0.04, -0.28, 0.28, 0, 0.05, 'galv', 'rail.foot'); }
      stick(out, [x0, 0, H], [x1, 0, H], 0.035, 'galv', 'rail.bar');
      const items = [['jacket', 'flowerY'], ['bib', 'orange'], ['jacket', 'orange'], ['jacket', 'flowerY'], ['bib', 'flowerY'], ['jacket', 'canvasG']];
      items.forEach(([kind, m], i) => { const cx = x0 + 0.2 + i * (W - 0.4) / (items.length - 1), y = 0.02 + (i % 2) * 0.03;
        stick(out, [cx, y, H], [cx, y, H - 0.08], 0.015, 'galv', 'hanger.hook'); boxX(out, cx - 0.17, cx + 0.17, y - 0.02, y + 0.02, H - 0.1, H - 0.08, 'cast', 'hanger');
        if (kind === 'jacket') { boxX(out, cx - 0.2, cx + 0.2, y - 0.07, y + 0.07, H - 0.82, H - 0.1, m, 'oilskin.jacket');
          for (const s of [-1, 1]) boxX(out, cx + s * 0.2 - (s > 0 ? 0 : 0.07), cx + s * 0.2 + (s > 0 ? 0.07 : 0), y - 0.05, y + 0.05, H - 0.72, H - 0.14, m, 'oilskin.sleeve');
          southQuad(out, y + 0.072, cx - 0.01, cx + 0.01, H - 0.8, H - 0.12, 'cast', 0.0, 'oilskin.fly');
          boxX(out, cx - 0.09, cx + 0.09, y - 0.06, y + 0.06, H - 0.16, H - 0.06, m, 'oilskin.hood'); }
        else { boxX(out, cx - 0.18, cx + 0.18, y - 0.06, y + 0.06, H - 1.05, H - 0.42, m, 'oilskin.bib.legs');
          boxX(out, cx - 0.13, cx + 0.13, y - 0.05, y + 0.05, H - 0.42, H - 0.12, m, 'oilskin.bib');
          southQuad(out, y + 0.062, cx - 0.01, cx + 0.01, H - 1.05, H - 0.6, 'cast', 0.0, 'oilskin.seam');
          for (const s of [-1, 1]) stick(out, [cx + s * 0.1, y, H - 0.12], [cx + s * 0.08, y, H - 0.08], 0.02, m, 'oilskin.brace'); }
        boxX(out, cx - 0.05, cx + 0.05, y + 0.07, y + 0.085, H - 0.3, H - 0.24, 'lineW', 'tag'); });
      // boots under the rail, in pairs: black rubber with a red band, one white pair
      for (let k = 0; k < 4; k++) { const cx = x0 + 0.3 + k * 0.38, m = k === 2 ? 'lineW' : 'tyre';
        for (const s of [-1, 1]) { const x = cx + s * 0.07; boxX(out, x - 0.05, x + 0.05, 0.02, 0.28, 0, 0.08, m, 'boot.foot'); boxX(out, x - 0.05, x + 0.05, 0.02, 0.13, 0.08, 0.42, m, 'boot.leg');
          if (m === 'tyre') boxX(out, x - 0.052, x + 0.052, 0.018, 0.132, 0.36, 0.4, 'flagR', 'boot.band'); } }
    }, 'Oilskins on a galvanised rail: jackets and bib pants in oilskin yellow and orange (one green), boots in pairs under. Open to the camera.');

    for (const k of Object.keys(P)) NF.PIECES['shop_' + k] = P[k];
    return Object.keys(P).map(k => 'shop_' + k);
  }

  const API = { VERSION, install };
  root.NmcShopGoods = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
