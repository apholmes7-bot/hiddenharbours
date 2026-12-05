/* NINE MILE CREEK HOUSES FOR SALE (globalThis.NmcSaleHouses), 1.0.0, 2026-12-03.
   Three modest houses of the period and place, each one a different footprint, colour and roof line, so they never read
   as one house thrice; and the FOR SALE sign on a post that stands at the gate while a house is on the market. Drawn
   THROUGH the fish plant kit like the town's other buildings (its rasteriser, its light, the ramps the kits already
   use), shown at dir 4: the south face to the camera, east to screen right.

     saleHouseSaltbox   the fisherman's saltbox on Shore Lane (the key scene's "10 x 7.2 m" place): gable end to the sea,
                        the tall side east and the long slope west, a lean-to gear shed on the west end, a deck on the
                        sea side. Silver cedar shakes, white trim, a red door, a grey roof, a centre chimney.
     saleHouseGable     a storey-and-a-half with the centre gable and its pointed window, a one-storey back-kitchen ell
                        to the east. Butter clapboard, green trim, a green roof, a door hood on brackets.
     saleHouseBungalow  a hip-roofed bungalow, long and low, a picture window (one pane), shuttered bedrooms, a
                        concrete stoop with an iron rail, a TV aerial on the chimney. Sage clapboard, white trim, a red roof.
     forSaleSign        a white board hung from an arm on a post, "FOR SALE" lettered by the bake.
     movingBoxes        the residents' move-out: cartons, a rolled rug, a lamp and a kitchen chair by the door.

   Every house is a residence, so every house has a kitchen and a bathroom (owner's rule), and its cutaway (o.cutaway)
   shows the ground floor furnished room by room: kitchen (counter and sink, range, fridge, table and chairs), bathroom
   (tub, toilet, basin), living room, a bedroom, the stair. Windows are sashes with a meeting rail, never a cross frame.

   PLAN FRAME: the builders here work in plan metres, e east and n north, z up; P() and the wrappers turn them into the
   kit's local frame (X = -e, Y = -n). The pivot is the main body's plan centre at ground level. */
(function (root) {
  'use strict';
  const VERSION = '1.0.0', CUT = 1.1;

  function install(NF) {
    const B = root.NmcWHBase; if (!B) throw new Error('NmcSaleHouses needs lib/kitBase.js');
    const K = B.make(NF), { Fx, boxX, HINT } = K, h2 = B.hash2;
    // ---- plan-frame wrappers (e east, n north) ------------------------------------------------------------------------
    const P = (e, n, z) => [-e, -n, z];
    const bx = (out, e0, e1, n0, n1, z0, z1, mat, tag, o) => boxX(out, -e1, -e0, -n1, -n0, z0, z1, mat, tag, o);   // local +X is west, so W stays W
    const sQ = (out, n, e0, e1, z0, z1, mat, b, tag, o) => K.southQuad(out, -n, -e1, -e0, z0, z1, mat, b, tag, o);
    const sPoly = (out, n, pts, mat, b, tag, o) => Fx(out, pts.map(([e, z]) => [-e, -n, z]), mat, b, tag, Object.assign({ hint: HINT.S, uvMode: 'wall' }, o || {}));
    const floor = (out, e0, e1, n0, n1, z, mat, tag, tex) => K.floorQuad(out, -e1, -e0, -n1, -n0, z, mat, tag, tex);
    const win = (out, n, e0, e1, z0, z1, id, trim, o) => K.windowS(out, -n, -e1, -e0, z0, z1, id, trim, o);
    const door = (out, n, ec, w, z0, h, leaf, trim, o) => K.doorS(out, -n, -ec, w, z0, h, leaf, trim, o);
    const lamp = (out, e, n, z, tag) => K.porchLampS(out, -e, -n, z, tag);
    const stick = (out, a, b, w, mat, tag) => K.stick(out, P(...a), P(...b), w, mat, tag);
    const cyl = (out, e, n, z0, z1, r0, r1, k, mat, tag, noTop) => K.cyl(out, -e, -n, z0, z1, r0, r1, k, mat, tag, noTop);
    // a plane polygon from plan points; a texture's u runs along the first edge (an eave) and v straight up the slope,
    // so shingle courses lie level on a hip as on a gable (the kit's auto uv follows the last edge, which slants on a hip)
    function poly(out, pts, mat, b, tag, hint, tex) {
      Fx(out, pts.map(p => P(...p)), mat, b, tag, { hint: [-hint[0], -hint[1], hint[2]] }); if (!tex) return;
      const f = out[out.length - 1], v = f.v, sub = (a, c) => [a[0] - c[0], a[1] - c[1], a[2] - c[2]], dot = (a, c) => a[0] * c[0] + a[1] * c[1] + a[2] * c[2];
      const lo = v.reduce((m, p) => Math.min(m, p[2]), 1e9), i0 = v.findIndex(p => Math.abs(p[2] - lo) < 1e-6), A = v[i0], Bq = v[(i0 + 1) % v.length].slice();
      let du = sub(Bq, A); if (Math.abs(du[2]) > 1e-6) du = sub(v[(i0 + v.length - 1) % v.length], A);
      const Lu = Math.hypot(...du); du = du.map(q => q / Lu);
      const e = (p) => sub(p, A);
      const up = (() => { const w = sub(v.find(p => p[2] > lo + 1e-6) || v[0], A), k = dot(w, du), q = [w[0] - du[0] * k, w[1] - du[1] * k, w[2] - du[2] * k], L = Math.hypot(...q) || 1; return q.map(c => c / L); })();
      f.uv = v.map(p => [dot(e(p), du), dot(e(p), up)]); f.tex = B.TEX[tex]; }
    // a wall cut at the walk-in height, along e (n0..n1 its thickness) or along n, with gaps; o.mats as boxX
    function cutE(out, e0, e1, n0, n1, z0, z1, mat, gaps, tag, o) { let a = e0; for (const g of (gaps || []).slice().sort((p, q) => p[0] - q[0])) { if (g[0] > a) bx(out, a, g[0], n0, n1, z0, z1, mat, tag, o); a = Math.max(a, g[1]); } if (e1 > a) bx(out, a, e1, n0, n1, z0, z1, mat, tag, o); }
    function cutN(out, e0, e1, n0, n1, z0, z1, mat, gaps, tag, o) { let a = n0; for (const g of (gaps || []).slice().sort((p, q) => p[0] - q[0])) { if (g[0] > a) bx(out, e0, e1, a, g[0], z0, z1, mat, tag, o); a = Math.max(a, g[1]); } if (n1 > a) bx(out, e0, e1, a, n1, z0, z1, mat, tag, o); }

    // ---- FURNITURE (plan frame; z the floor). o.furnished false draws none of it (the bare walk-in, for rooms furnished
    // with the project's own fixture sprites instead): every FX call is skipped while FURN.on is false
    const FURN = { on: true };
    const FX0 = {
      counter(out, e0, e1, n0, n1, z, sink) {                           // a kitchen run: base, kick, top; a sink let into it
        bx(out, e0, e1, n0, n1, z, z + 0.1, 'cast', 'kitchen.kick'); bx(out, e0, e1, n0, n1 - 0.03, z + 0.1, z + 0.86, 'cream', 'kitchen.cabinet', { tex: 'vboard' });
        bx(out, e0 - 0.02, e1 + 0.02, n0 - 0.02, n1, z + 0.86, z + 0.9, 'lino', 'kitchen.top');
        if (sink) { const [se, sn] = sink; bx(out, se - 0.3, se + 0.3, sn - 0.22, sn + 0.2, z + 0.9, z + 0.905, 'galv', 'kitchen.sink'); bx(out, se - 0.25, se + 0.25, sn - 0.17, sn + 0.15, z + 0.905, z + 0.91, 'alum', 'kitchen.sink.bowl');
          stick(out, [se, sn + 0.2, z + 0.9], [se, sn + 0.2, z + 1.1], 0.04, 'galv', 'kitchen.tap'); stick(out, [se, sn + 0.2, z + 1.1], [se, sn + 0.05, z + 1.1], 0.04, 'galv', 'kitchen.tap'); } },
      range(out, e, n, z, mat) {                                         // an enamel range: oven door, black top, four rings, the back guard
        mat = mat || 'cream'; bx(out, e - 0.38, e + 0.38, n - 0.32, n + 0.32, z, z + 0.9, mat, 'kitchen.range');
        sQ(out, n - 0.33, e - 0.3, e + 0.3, z + 0.15, z + 0.62, 'cast', 0.0, 'kitchen.range.oven'); sQ(out, n - 0.335, e - 0.22, e + 0.22, z + 0.66, z + 0.7, 'galv', 0.1, 'kitchen.range.handle');
        bx(out, e - 0.36, e + 0.36, n - 0.3, n + 0.18, z + 0.9, z + 0.91, 'cast', 'kitchen.range.top');
        for (const [de, dn] of [[-0.18, -0.12], [0.18, -0.12], [-0.18, 0.08], [0.18, 0.08]]) cyl(out, e + de, n + dn, z + 0.91, z + 0.925, 0.09, 0.09, 8, 'iron', 'kitchen.range.ring');
        bx(out, e - 0.38, e + 0.38, n + 0.18, n + 0.32, z + 0.9, z + 1.18, mat, 'kitchen.range.guard'); },
      fridge(out, e, n, z) { bx(out, e - 0.37, e + 0.37, n - 0.34, n + 0.34, z, z + 1.62, 'lineW', 'kitchen.fridge'); sQ(out, n - 0.345, e - 0.37, e + 0.37, z + 1.17, z + 1.19, 'lineW', -0.3, 'kitchen.fridge.door');
        bx(out, e + 0.26, e + 0.3, n - 0.38, n - 0.34, z + 0.85, z + 1.12, 'galv', 'kitchen.fridge.handle'); },
      chair(out, e, n, z, face, mat) {                                   // face: the way the sitter looks ('n', 's', 'e', 'w')
        mat = mat || 'wood'; bx(out, e - 0.2, e + 0.2, n - 0.2, n + 0.2, z + 0.42, z + 0.46, mat, 'chair.seat');
        for (const [de, dn] of [[-0.17, -0.17], [0.17, -0.17], [-0.17, 0.17], [0.17, 0.17]]) bx(out, e + de - 0.02, e + de + 0.02, n + dn - 0.02, n + dn + 0.02, z, z + 0.42, mat, 'chair.leg');
        const bk = { n: [e - 0.2, e + 0.2, n - 0.22, n - 0.18], s: [e - 0.2, e + 0.2, n + 0.18, n + 0.22], e: [e - 0.22, e - 0.18, n - 0.2, n + 0.2], w: [e + 0.18, e + 0.22, n - 0.2, n + 0.2] }[face];
        bx(out, bk[0], bk[1], bk[2], bk[3], z + 0.46, z + 0.92, mat, 'chair.back'); },
      table(out, e, n, z, w, d, chairs) {                                // a table, chairs drawn round it
        bx(out, e - w / 2, e + w / 2, n - d / 2, n + d / 2, z + 0.72, z + 0.76, 'maple', 'table.top');
        for (const [se, sn] of [[-1, -1], [1, -1], [-1, 1], [1, 1]]) bx(out, e + se * (w / 2 - 0.08) - 0.03, e + se * (w / 2 - 0.08) + 0.03, n + sn * (d / 2 - 0.08) - 0.03, n + sn * (d / 2 - 0.08) + 0.03, z, z + 0.72, 'maple', 'table.leg');
        bx(out, e - 0.18, e + 0.18, n - 0.18, n + 0.18, z + 0.76, z + 0.765, 'lineW', 'table.cloth');
        for (const c of chairs || []) FX.chair(out, e + c[0], n + c[1], z, c[2]); },
      tub(out, e0, e1, n0, n1, z) { bx(out, e0, e1, n0, n1, z, z + 0.55, 'lineW', 'bath.tub'); bx(out, e0 + 0.08, e1 - 0.08, n0 + 0.08, n1 - 0.08, z + 0.55, z + 0.552, 'tile', 'bath.tub.inside');
        const ee = e1 - 0.15 > e0 ? (e0 + e1) / 2 : e0; stick(out, [ee, n1 - 0.05, z + 0.55], [ee, n1 - 0.05, z + 0.8], 0.04, 'galv', 'bath.tub.tap'); },
      toilet(out, e, n, z, back) {                                       // back: the wall it stands against ('n', 'e' or 'w')
        const t = { n: [e - 0.24, e + 0.24, n + 0.1, n + 0.3], e: [e + 0.1, e + 0.3, n - 0.24, n + 0.24], w: [e - 0.3, e - 0.1, n - 0.24, n + 0.24] }[back || 'n'];
        bx(out, t[0], t[1], t[2], t[3], z + 0.4, z + 0.82, 'lineW', 'bath.toilet.tank');
        const bwl = { n: [e - 0.19, e + 0.19, n - 0.32, n + 0.1], e: [e - 0.32, e + 0.1, n - 0.19, n + 0.19], w: [e - 0.1, e + 0.32, n - 0.19, n + 0.19] }[back || 'n'];
        bx(out, bwl[0], bwl[1], bwl[2], bwl[3], z, z + 0.4, 'lineW', 'bath.toilet'); bx(out, bwl[0] + 0.03, bwl[1] - 0.03, bwl[2] + 0.03, bwl[3] - 0.03, z + 0.4, z + 0.42, 'tile', 'bath.toilet.seat'); },
      basin(out, e, n, z) { bx(out, e - 0.08, e + 0.08, n - 0.05, n + 0.1, z, z + 0.78, 'lineW', 'bath.basin.pedestal'); bx(out, e - 0.27, e + 0.27, n - 0.22, n + 0.2, z + 0.78, z + 0.88, 'lineW', 'bath.basin');
        bx(out, e - 0.2, e + 0.2, n - 0.15, n + 0.12, z + 0.88, z + 0.882, 'tile', 'bath.basin.bowl'); stick(out, [e, n + 0.17, z + 0.88], [e, n + 0.1, z + 1.0], 0.035, 'galv', 'bath.basin.tap'); },
      bathMat(out, e0, e1, n0, n1, z) { floor(out, e0, e1, n0, n1, z + 0.012, 'teal', 'bath.mat', null); },
      bed(out, e0, e1, n0, n1, z, spread) {                              // the head at the north (n1)
        bx(out, e0, e1, n0, n1, z + 0.12, z + 0.32, 'wood', 'bed.frame'); bx(out, e0 + 0.03, e1 - 0.03, n0 + 0.03, n1 - 0.05, z + 0.32, z + 0.5, 'lineW', 'bed.mattress');
        bx(out, e0 - 0.01, e1 + 0.01, n0 - 0.01, n0 + (n1 - n0) * 0.72, z + 0.42, z + 0.53, spread, 'bed.spread');
        bx(out, e0 + 0.1, e1 - 0.1, n1 - 0.45, n1 - 0.12, z + 0.5, z + 0.6, 'lineW', 'bed.pillow');
        bx(out, e0 - 0.03, e1 + 0.03, n1 - 0.06, n1, z, z + 1.0, 'wood', 'bed.head'); bx(out, e0 - 0.03, e1 + 0.03, n0, n0 + 0.05, z, z + 0.5, 'wood', 'bed.foot'); },
      dresser(out, e0, e1, n0, n1, z) { bx(out, e0, e1, n0, n1, z, z + 0.92, 'wood', 'dresser'); for (let k = 1; k < 4; k++) sQ(out, n0 - 0.005, e0 + 0.04, e1 - 0.04, z + k * 0.22, z + k * 0.22 + 0.02, 'wood', -0.4, 'dresser.drawer');
        bx(out, (e0 + e1) / 2 - 0.08, (e0 + e1) / 2 + 0.08, n0 + 0.1, n0 + 0.26, z + 0.92, z + 1.18, 'flowerY', 'dresser.lamp'); },
      stove(out, e, n, z) {                                              // a wood stove on legs, its pipe up through the cut
        for (const [de, dn] of [[-0.25, -0.2], [0.25, -0.2], [-0.25, 0.2], [0.25, 0.2]]) bx(out, e + de - 0.03, e + de + 0.03, n + dn - 0.03, n + dn + 0.03, z, z + 0.18, 'cast', 'stove.leg');
        bx(out, e - 0.3, e + 0.3, n - 0.25, n + 0.25, z + 0.18, z + 0.82, 'cast', 'stove'); sQ(out, n - 0.255, e - 0.15, e + 0.15, z + 0.35, z + 0.62, 'rust', 0.0, 'stove.door');
        cyl(out, e, n + 0.1, z + 0.82, z + 1.9, 0.08, 0.08, 8, 'cast', 'stove.pipe', true);
        floor(out, e - 0.55, e + 0.55, n - 0.6, n + 0.45, z + 0.008, 'brick', 'stove.hearth', 'brick'); },
      sofa(out, e0, e1, n0, n1, z, mat, back) {                          // back: the side the back is on ('n', 'e', 'w')
        bx(out, e0, e1, n0, n1, z + 0.08, z + 0.44, mat, 'sofa.seat');
        const bk = { n: [e0, e1, n1 - 0.2, n1], e: [e1 - 0.2, e1, n0, n1], w: [e0, e0 + 0.2, n0, n1] }[back || 'n'];
        bx(out, bk[0], bk[1], bk[2], bk[3], z + 0.44, z + 0.86, mat, 'sofa.back');
        if (back === 'e' || back === 'w') { bx(out, e0, e1, n0, n0 + 0.16, z + 0.44, z + 0.62, mat, 'sofa.arm'); bx(out, e0, e1, n1 - 0.16, n1, z + 0.44, z + 0.62, mat, 'sofa.arm'); }
        else { bx(out, e0, e0 + 0.16, n0, n1, z + 0.44, z + 0.62, mat, 'sofa.arm'); bx(out, e1 - 0.16, e1, n0, n1, z + 0.44, z + 0.62, mat, 'sofa.arm'); } },
      armchair(out, e, n, z, mat, back) { FX.sofa(out, e - 0.4, e + 0.4, n - 0.4, n + 0.4, z, mat, back); },
      rug(out, e0, e1, n0, n1, z, mat) { floor(out, e0, e1, n0, n1, z + 0.006, mat, 'rug', 'braid'); },
      stair(out, e0, e1, n0, n1, z, toward) {                            // the flight rises toward 'n' (or 's'); drawn to the cut and a little over
        const steps = 6, go = (n1 - n0) / 10;
        for (let k = 0; k < steps; k++) { const r = 0.19 * (k + 1); if (toward === 's') bx(out, e0, e1, n1 - (k + 1) * go, n1 - k * go, z, z + r, 'wood', 'stair.tread'); else bx(out, e0, e1, n0 + k * go, n0 + (k + 1) * go, z, z + r, 'wood', 'stair.tread'); }
        const nr = toward === 's' ? n1 - steps * go : n0 + steps * go; stick(out, [e0 + 0.04, toward === 's' ? n1 : n0, z + 0.95], [e0 + 0.04, nr, z + 0.19 * steps + 0.9], 0.05, 'wood', 'stair.rail'); },
      hutch(out, e0, e1, n0, n1, z) { bx(out, e0, e1, n0, n1, z, z + 0.85, 'wood', 'hutch.base'); bx(out, e0, e1, n1 - 0.2, n1, z + 0.85, z + 1.9, 'wood', 'hutch.top');
        for (let k = 0; k < 4; k++) cyl(out, e0 + 0.2 + k * (e1 - e0 - 0.4) / 3, n1 - 0.15, z + 1.3, z + 1.52, 0.09, 0.09, 8, 'lineW', 'hutch.plate', true); },
      freezer(out, e0, e1, n0, n1, z) { bx(out, e0, e1, n0, n1, z, z + 0.86, 'lineW', 'mudroom.freezer'); bx(out, e0 - 0.01, e1 + 0.01, n0 - 0.01, n1 + 0.01, z + 0.86, z + 0.92, 'lineW', 'mudroom.freezer.lid'); },
      oilskins(out, e0, e1, n, z) {                                      // coats on hooks on a north wall's face, boots under
        bx(out, e0, e1, n - 0.04, n, z + 1.55, z + 1.62, 'wood', 'hooks.board');
        const k = Math.max(2, Math.round((e1 - e0) / 0.45)); for (let i = 0; i < k; i++) { const e = e0 + 0.22 + i * (e1 - e0 - 0.44) / Math.max(1, k - 1);
          bx(out, e - 0.2, e + 0.2, n - 0.18, n - 0.04, z + 0.75, z + 1.55, i % 2 ? 'orange' : 'flowerY', 'hooks.oilskin');
          bx(out, e - 0.12, e - 0.02, n - 0.32, n - 0.06, z, z + 0.42, 'tyre', 'hooks.boot'); bx(out, e + 0.02, e + 0.12, n - 0.32, n - 0.06, z, z + 0.42, 'tyre', 'hooks.boot'); } },
      washer(out, e, n, z) { bx(out, e - 0.33, e + 0.33, n - 0.33, n + 0.33, z, z + 0.9, 'lineW', 'utility.washer'); cyl(out, e, n - 0.05, z + 0.9, z + 0.93, 0.22, 0.22, 10, 'alum', 'utility.washer.lid'); },
      furnace(out, e, n, z) { bx(out, e - 0.4, e + 0.4, n - 0.35, n + 0.35, z, z + 1.5, 'tan', 'utility.furnace'); sQ(out, n - 0.355, e - 0.25, e + 0.25, z + 0.25, z + 0.55, 'cast', 0.0, 'utility.furnace.door');
        cyl(out, e, n + 0.1, z + 1.5, z + 2.1, 0.1, 0.1, 8, 'galv', 'utility.furnace.flue', true); },
      bench(out, e0, e1, n0, n1, z) { bx(out, e0, e1, n0, n1, z + 0.85, z + 0.92, 'wood', 'shed.bench.top'); for (const e of [e0 + 0.06, e1 - 0.1]) for (const n of [n0 + 0.06, n1 - 0.1]) bx(out, e, e + 0.05, n, n + 0.05, z, z + 0.85, 'wood', 'shed.bench.leg');
        bx(out, e0 + 0.08, e1 - 0.08, n0 + 0.08, n1 - 0.08, z + 0.2, z + 0.24, 'wood', 'shed.bench.shelf'); },
    };

    const FX = {}; for (const k of Object.keys(FX0)) FX[k] = function () { if (FURN.on) return FX0[k].apply(FX, arguments); };

    // ---- the house parts shared by all three --------------------------------------------------------------------------
    function chimney(out, e, n, z0, z1, w) { w = w || 0.6; bx(out, e - w / 2, e + w / 2, n - w / 2, n + w / 2, z0, z1, 'brick', 'chimney', { tex: 'brick' }); bx(out, e - w / 2 - 0.05, e + w / 2 + 0.05, n - w / 2 - 0.05, n + w / 2 + 0.05, z1, z1 + 0.1, 'conc', 'chimney.cap');
      bx(out, e - 0.12, e + 0.12, n - 0.12, n + 0.12, z1 + 0.1, z1 + 0.22, 'cast', 'chimney.flue'); }
    const ROOM_FLOOR = { living: ['maple', 'strip'], parlour: ['maple', 'strip'], bedroom: ['maple', 'strip'], hall: ['maple', 'strip'], kitchen: ['lino', 'chequer'], bath: ['tile', 'tile'], mudroom: ['board', 'plank'], stair: ['maple', 'strip'], shed: ['ptwood', 'plank'], utility: ['conc', 'slab'], dining: ['maple', 'strip'] };
    function rooms(out, list, z) { for (const r of list) { const [mat, tex] = ROOM_FLOOR[r.kind]; floor(out, r.e[0], r.e[1], r.n[0], r.n[1], z + 0.01, mat, 'floor.' + r.id, tex); } }
    const roomAnchors = (list) => list.map(r => ({ id: r.id, kind: r.kind, name: r.name, local: { x: [-r.e[1], -r.e[0]], y: [-r.n[1], -r.n[0]] } }));

    const PIECES = {};
    const house = (key, id, name, size, build, notes, extra) => PIECES[key] = {
      id, name, defType: 'BuildingDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-size[0] / 2, -size[1] / 2], [size[0] / 2, -size[1] / 2], [size[0] / 2, size[1] / 2], [-size[0] / 2, size[1] / 2]]],
      defaults: { cutaway: false, furnished: true }, bake: { facings: [4], note: 'one facing: the house never turns' },
      build(o) { const out = [], lights = [], A = {}; FURN.on = o.furnished !== false; build(out, !!o.cutaway, lights, A); FURN.on = true; A.lights = lights.map(l => ({ id: l.id, at: l.at, kind: l.kind, fixture: l.fixture, colour: l.colour })); A.lamps = lights.map(l => l.light); return { faces: out, mats: K.M(out), anchors: A }; },
      notes, extra };

    // =================================================================================================================
    //  A. THE SALTBOX (Shore Lane): body 7.2 x 10 m, gable to the sea, ridge north-south off centre
    // =================================================================================================================
    const SB = { E: 3.6, N: 5, ZF: 0.5, ZW: 3.7, ZEast: 5.7, RE: 1.0, ZR: 8.3, OV: 0.3, shed: { e0: -7.2, e1: -3.6, n0: -4.0, n1: 1.2, zHi: 3.2, zLo: 2.3 }, deck: { n0: -7.8 } };
    const SB_ROOMS = [
      { id: 'living', kind: 'living', name: 'Living room', e: [-3.6, 0.6], n: [-5, -0.8] },
      { id: 'kitchen', kind: 'kitchen', name: 'Kitchen', e: [0.6, 3.6], n: [-5, 0.6] },
      { id: 'bedroom', kind: 'bedroom', name: 'Bedroom', e: [-3.6, -0.6], n: [-0.8, 2.6] },
      { id: 'stair', kind: 'stair', name: 'Stair', e: [-0.6, 0.6], n: [-0.8, 2.6] },
      { id: 'bath', kind: 'bath', name: 'Bathroom', e: [0.6, 3.6], n: [0.6, 2.6] },
      { id: 'mudroom', kind: 'mudroom', name: 'Mudroom', e: [-3.6, 3.6], n: [2.6, 5] },
      { id: 'gearShed', kind: 'shed', name: 'Gear shed', e: [-7.2, -3.6], n: [-4.0, 1.2] },
    ];
    house('saleHouseSaltbox', 'structure.nmc_shore_lane_6', 'Saltbox on Shore Lane (for sale)', [7.2, 10], (out, cut, L, A) => {
      const { E, N, ZF, ZW, ZEast, RE, ZR, OV } = SB, wt = 0.15, sh = SB.shed, ys = -N;
      const zWest = (e) => ZW + (e + E), zEastS = (e) => ZEast + (E - e);           // the two slopes, 45 degrees
      if (!cut) {
        // the foundation, the gable wall to the sea (shakes), its windows, the deck door
        bx(out, -E, E, -N, N, 0, ZF, 'conc', 'foundation', { tex: 'slab' });
        sPoly(out, ys, [[-E, ZF], [E, ZF], [E, ZEast - 0.06], [RE, ZR - 0.06], [-E, ZW - 0.06]], 'shake', 0.15, 'wall.south', { tex: 'shakes' });   // 6 cm under the roof
        bx(out, -E, -E + 0.12, -N - 0.04, -N + 0.1, ZF, ZW, 'trim', 'corner'); bx(out, E - 0.12, E, -N - 0.04, -N + 0.1, ZF, ZEast, 'trim', 'corner');
        win(out, ys, -2.9, -1.4, 1.4, 2.8, 'living', 'trim', { rail: true }); win(out, ys, 1.5, 2.8, 1.45, 2.75, 'kitchen', 'trim', { rail: true });
        door(out, ys, -0.35, 0.95, ZF, 2.1, 'red', 'trim', { glass: true });
        win(out, ys, -1.75, -0.85, 4.0, 5.0, 'upLeft', 'trim', { rail: true }); win(out, ys, 1.2, 2.2, 4.0, 5.2, 'upRight', 'trim', { rail: true });
        win(out, ys, 0.25, 0.85, 6.3, 6.95, 'attic', 'trim', {});
        L.push(lamp(out, 0.45, ys, 2.35, 'lamp.deck'));
        // rake boards up both slopes, the roof (asphalt shingles), the centre chimney
        const nR = -N - OV - 0.01, rk = (ea, za, eb, zb) => { const v = [[ea, nR, za - 0.22], [eb, nR, zb - 0.22], [eb, nR, zb - 0.01], [ea, nR, za - 0.01]]; Fx(out, v.map(p => P(...p)), 'trim', 0.15, 'rake', { hint: [0, 1, 0] }); };
        rk(-E - OV, ZW - OV, RE, ZR + 0.05); rk(RE, ZR + 0.05, E + OV, ZEast - OV);
        K.roofNS(out, N + OV, -N - OV, E + OV, ZW - OV, -RE, ZR + 0.05, -E - OV, ZEast - OV, 'roofAsph', 'shingles', 'roof');
        chimney(out, 0.2, 0.8, zWest(0.2) - 0.4, ZR + 1.0, 0.7);
        // the lean-to gear shed: unpainted boards, a pair of doors, buoys on the wall, a shed roof under the house's eave
        const shS = -sh.n0;   // plan n of its front wall is sh.n0
        bx(out, sh.e0, sh.e1, sh.n0, sh.n1, 0, 0.25, 'conc', 'shed.footing');
        sPoly(out, sh.n0, [[sh.e0, 0.25], [sh.e1, 0.25], [sh.e1, sh.zHi], [sh.e0, sh.zLo]], 'wood', 0.1, 'shed.wall', { tex: 'vboard' });
        sQ(out, sh.n0 - 0.02, -6.5, -4.4, 0.25, 2.25, 'wood', 0.2, 'shed.doors', { tex: 'vboard' }); sQ(out, sh.n0 - 0.03, -5.47, -5.43, 0.25, 2.25, 'iron', 0.0, 'shed.doors.meet');
        for (const z of [0.7, 1.8]) sQ(out, sh.n0 - 0.03, -6.45, -4.45, z, z + 0.1, 'wood', -0.3, 'shed.doors.ledge');
        sQ(out, sh.n0 - 0.01, -6.62, -4.28, 2.25, 2.38, 'trim', 0.1, 'shed.doors.head');
        for (const [e, m] of [[-6.95, 'flagR'], [-3.95, 'flowerY']]) { cyl(out, e, sh.n0 - 0.15, 1.1, 1.5, 0.12, 0.12, 8, m, 'shed.buoy'); cyl(out, e, sh.n0 - 0.15, 1.5, 1.62, 0.12, 0.03, 8, m, 'shed.buoy.top'); stick(out, [e, sh.n0 - 0.15, 1.62], [e, sh.n0 - 0.15, 2.0], 0.03, 'rope', 'shed.buoy.line'); }
        poly(out, [[sh.e1, sh.n0 - 0.25, sh.zHi + 0.05], [sh.e0 - 0.25, sh.n0 - 0.25, sh.zLo - 0.02], [sh.e0 - 0.25, sh.n1 + 0.2, sh.zLo - 0.02], [sh.e1, sh.n1 + 0.2, sh.zHi + 0.05]], 'roofAsph', 0.0, 'shed.roof', [-(sh.zHi - sh.zLo), 0, sh.e1 - sh.e0], 'seam');
        Fx(out, [P(sh.e1, sh.n0 - 0.25, sh.zHi + 0.05), P(sh.e0 - 0.25, sh.n0 - 0.25, sh.zLo - 0.02), P(sh.e0 - 0.25, sh.n0 - 0.25, sh.zLo - 0.14), P(sh.e1, sh.n0 - 0.25, sh.zHi - 0.07)], 'trim', 0.1, 'shed.fascia', { hint: [0, 1, 0] });
        void shS;
        // the deck on the sea side: boards, posts, a rail, steps down at the east end
        const dn0 = SB.deck.n0;
        bx(out, -E, E, dn0, -N, ZF - 0.15, ZF, 'ptwood', 'deck', { topTex: 'plank' });
        for (const e of [-E + 0.05, -1.2, 1.2, E - 0.55]) bx(out, e, e + 0.1, dn0, dn0 + 0.1, 0, ZF - 0.15, 'ptwood', 'deck.post.low');
        for (const e of [-E, -1.25, 1.15]) bx(out, e, e + 0.1, dn0, dn0 + 0.1, ZF, ZF + 0.95, 'ptwood', 'deck.post');
        bx(out, -E, 2.2, dn0 - 0.02, dn0 + 0.1, ZF + 0.86, ZF + 0.96, 'ptwood', 'deck.rail');   // a cap 2 px or more every way, so it never breaks into dots bx(out, -E, 2.2, dn0 + 0.02, dn0 + 0.06, ZF + 0.12, ZF + 0.18, 'ptwood', 'deck.rail.low');
        for (let e = -E + 0.3; e < 2.1; e += 0.3) bx(out, e, e + 0.04, dn0 + 0.02, dn0 + 0.06, ZF + 0.18, ZF + 0.88, 'ptwood', 'deck.baluster');
        bx(out, -E, -E + 0.1, dn0, -N, ZF + 0.86, ZF + 0.96, 'ptwood', 'deck.rail');
        for (let k = 0; k < 2; k++) bx(out, 2.3, E, dn0 - 0.3 * (k + 1), dn0 - 0.3 * k, 0, ZF - 0.17 * (k + 1), 'ptwood', 'deck.step', { topTex: 'plank' });
        // a chair on the deck, a pot of geraniums
        FX.chair(out, -2.2, -6.4, ZF, 's', 'railGreen'); cyl(out, 1.5, -5.3, ZF, ZF + 0.3, 0.16, 0.2, 8, 'brick', 'deck.planter'); cyl(out, 1.5, -5.3, ZF + 0.3, ZF + 0.42, 0.2, 0.14, 8, 'flagR', 'deck.geranium');
      } else {
        // ---- the walk-in: floors, cut walls, partitions with doorways, the rooms furnished
        rooms(out, SB_ROOMS.filter(r => r.kind !== 'shed'), ZF); floor(out, sh.e0, sh.e1, sh.n0, sh.n1, 0.26, 'ptwood', 'floor.gearShed', 'plank');
        bx(out, -E, E, -N, N, 0, ZF, 'conc', 'foundation');
        const zc = ZF + CUT, ext = { mats: { S: 'shake' } }, inside = { mats: { S: 'cream' } };
        cutE(out, -E, E, -N, -N + wt, ZF, zc, 'shake', [[-0.83, 0.13]], 'wall.cut', { tex: 'shakes' });                 // south, the deck door
        cutE(out, -E, E, N - wt, N, ZF, zc, 'shake', [[-0.5, 0.45]], 'wall.cut', inside);                               // north, the lane door
        cutN(out, E - wt, E, -N, N, ZF, zc, 'shake', [], 'wall.cut'); cutN(out, -E, -E + wt, -N, N, ZF, zc, 'shake', [[-2.6, -1.7]], 'wall.cut');   // west: the door to the shed
        const pt = (e0, e1, n0, n1, gaps, along) => (along === 'e' ? cutE : cutN)(out, e0, e1, n0, n1, ZF, zc, 'cream', gaps, 'partition');
        pt(0.55, 0.65, -5, 2.6, [[-2.2, -1.3], [1.0, 1.8]], 'n');            // living | kitchen, kitchen | bath and stair
        pt(-3.6, 0.55, -0.85, -0.75, [[-2.4, -1.6], [-0.5, 0.5]], 'e');     // living | bedroom and the stair foot
        pt(0.65, 3.6, 0.55, 0.65, [[1.6, 2.4]], 'e');                         // kitchen | bath
        pt(-3.6, 3.6, 2.55, 2.65, [[-0.5, 0.5], [-3.3, -2.5]], 'e');        // the mudroom wall
        pt(-0.65, -0.55, -0.75, 2.55, [], 'n');
        // the gear shed's walls cut, its doors open
        cutE(out, sh.e0, sh.e1, sh.n0, sh.n0 + wt, 0.25, 0.25 + CUT, 'wood', [[-6.5, -4.4]], 'shed.cut', { tex: 'vboard' });
        cutE(out, sh.e0, sh.e1, sh.n1 - wt, sh.n1, 0.25, 0.25 + CUT, 'wood', [], 'shed.cut', { tex: 'vboard' }); cutN(out, sh.e0, sh.e0 + wt, sh.n0, sh.n1, 0.25, 0.25 + CUT, 'wood', [], 'shed.cut');
        // LIVING: the wood stove, the daybed, a braided rug, an armchair
        FX.stove(out, -3.0, -1.5, ZF); FX.rug(out, -2.7, -0.4, -4.3, -2.3, ZF, 'orange'); FX.sofa(out, -3.5, -2.7, -4.6, -2.4, ZF, 'red', 'w'); FX.armchair(out, -0.3, -3.9, ZF, 'canvasG', 'e');
        // KITCHEN: the counter and sink under the window, the cream range, the fridge, a table for four, the hutch
        FX.counter(out, 1.2, 3.45, -4.85, -4.25, ZF, [2.15, -4.55]); FX.range(out, 3.05, -2.9, ZF); FX.fridge(out, 3.1, -0.2, ZF);
        FX.table(out, 1.6, -2.2, ZF, 1.0, 0.8, [[0, -0.6, 'n'], [0, 0.6, 's'], [-0.7, 0, 'e'], [0.7, 0, 'w']]); FX.hutch(out, 0.8, 1.4, -0.05, 0.45, ZF);
        // BATH: tub along the east wall, toilet, basin
        FX.tub(out, 2.85, 3.5, 0.75, 2.45, ZF); FX.toilet(out, 1.15, 2.2, ZF, 'n'); FX.basin(out, 2.05, 2.25, ZF); FX.bathMat(out, 1.6, 2.6, 1.0, 1.5, ZF);
        // STAIR: rising north from the living room door; BEDROOM: the bed, a dresser
        FX.stair(out, -0.5, 0.5, -0.6, 2.5, ZF, 'n'); FX.bed(out, -3.4, -2.0, 0.4, 2.45, ZF, 'canvasB'); FX.dresser(out, -1.6, -0.75, 2.0, 2.45, ZF);
        // MUDROOM: oilskins and boots on the hooks, the chest freezer
        FX.oilskins(out, 0.7, 2.9, 4.85, ZF); FX.freezer(out, -3.4, -2.2, 4.1, 4.8, ZF);
        // GEAR SHED: the bench and vise, a pile of net, buoys, the outboard on a stand
        FX.bench(out, -7.0, -5.0, 0.4, 1.0, 0.25); bx(out, -5.4, -5.15, 0.45, 0.6, 1.17, 1.35, 'iron', 'shed.vise');
        bx(out, -6.9, -5.7, -3.6, -2.5, 0.25, 0.75, 'canvasG', 'shed.nets', { tex: 'weave' });
        for (const [e, n, m] of [[-4.3, -3.5, 'flagR'], [-4.0, -3.2, 'flowerY'], [-4.4, -3.0, 'lineW']]) { cyl(out, e, n, 0.25, 0.6, 0.13, 0.13, 8, m, 'shed.buoy'); }
        bx(out, -4.6, -4.0, -0.6, -0.1, 0.25, 0.75, 'wood', 'shed.outboard.stand'); bx(out, -4.5, -4.1, -0.5, -0.2, 0.75, 1.25, 'cast', 'shed.outboard.cowl'); bx(out, -4.35, -4.25, -0.75, -0.55, 0.0, 0.75, 'cast', 'shed.outboard.leg');
      }
      Object.assign(A, { door: P(-0.35, -N - 3.2, 0), laneDoor: P(0, N + 1.0, 0), threshold: P(-0.35, -N, ZF), rooms: roomAnchors(SB_ROOMS),
        note: 'plan e east, n north; local X = -e, Y = -n; the pivot is the body\'s plan centre at ground level. The lane door is on the north wall (hidden at dir 4); the deck door faces the camera.' });
    }, 'The fisherman\'s saltbox (KeyScene shore_lane: "the fisherman\'s place (10 x 7.2 m)", lean-to gear shed on the west end, deck on the crest, the door to Shore Lane north, the sea side to the camera). Silver cedar shakes, white trim, red door, grey shingle roof, centre chimney. o.cutaway: living (stove, daybed, braided rug), kitchen (cream range, table for four, hutch, sink under the window, fridge), bathroom (tub, toilet, basin), bedroom, stair, mudroom (oilskins, boots, chest freezer), gear shed (bench, vise, nets, buoys, outboard).',
      () => ({ programme: { home: 'home.nmc_shore_lane_saltbox', structure: 'structure.nmc_shore_lane_6', floors: 2, shown: 'ground floor', rooms: roomAnchors(SB_ROOMS) } }));

    // =================================================================================================================
    //  B. THE CENTRE-GABLE STOREY-AND-A-HALF: body 9 x 7 m, ridge east-west, a one-storey back-kitchen ell east
    // =================================================================================================================
    const CG = { E: 4.5, N: 3.5, ZF: 0.6, ZE: 4.1, OV: 0.3, gab: { w: 1.3, apex: 6.45 }, ell: { e1: 8.0, n0: -0.5, n1: 3.5, ZE: 3.1 } };
    CG.ZR = CG.ZE + CG.N; CG.ell.ZR = CG.ell.ZE + (CG.ell.n1 - CG.ell.n0) / 2;
    const CG_ROOMS = [
      { id: 'parlour', kind: 'parlour', name: 'Parlour', e: [-4.5, -1.0], n: [-3.5, 0.5] },
      { id: 'hall', kind: 'hall', name: 'Front hall and stair', e: [-1.0, 1.0], n: [-3.5, 0.5] },
      { id: 'bedroom', kind: 'bedroom', name: 'Bedroom', e: [1.0, 4.5], n: [-3.5, 0.5] },
      { id: 'bath', kind: 'bath', name: 'Bathroom', e: [-4.5, -1.8], n: [0.5, 3.5] },
      { id: 'dining', kind: 'dining', name: 'Dining room', e: [-1.8, 4.5], n: [0.5, 3.5] },
      { id: 'kitchen', kind: 'kitchen', name: 'Kitchen (the ell)', e: [4.5, 8.0], n: [-0.5, 3.5] },
    ];
    house('saleHouseGable', 'structure.nmc_sale_house_centre_gable', 'Centre-gable house (for sale)', [9, 7], (out, cut, L, A) => {
      const { E, N, ZF, ZE, ZR, OV } = CG, el = CG.ell, ys = -N, wt = 0.15, gw = CG.gab.w;
      if (!cut) {
        bx(out, -E, E, -N, N, 0, ZF, 'conc', 'foundation', { tex: 'slab' }); bx(out, E, el.e1, el.n0, el.n1, 0, ZF, 'conc', 'foundation', { tex: 'slab' });
        // the front wall and the centre gable rising out of it (butter clapboard), corner boards, a belt under the eave
        sPoly(out, ys, [[-E, ZF], [E, ZF], [E, ZE - 0.06], [gw, ZE - 0.06], [0, CG.gab.apex - 0.06], [-gw, ZE - 0.06], [-E, ZE - 0.06]], 'butter', 0.15, 'wall.south', { tex: 'clap' });
        for (const e of [-E, E - 0.14, -gw, gw - 0.12]) bx(out, e, e + (Math.abs(e) > 2 ? 0.14 : 0.12), -N - 0.05, -N + 0.05, Math.abs(e) > 2 ? ZF : ZE - 0.15, ZE, 'railGreen', 'corner');
        bx(out, -E, E, -N - 0.06, -N, ZE - 0.2, ZE - 0.08, 'railGreen', 'frieze');
        // windows: two each side of the door, 1-over-1 sashes in green trim; the pointed window in the gable
        for (const [a, b, id] of [[-3.95, -3.05, 'parlour1'], [-2.45, -1.55, 'parlour2'], [1.55, 2.45, 'bed1'], [3.05, 3.95, 'bed2']]) win(out, ys, a, b, 1.45, 2.95, id, 'railGreen', { rail: true });
        { const z0 = 4.45, z1 = 5.45, zA = 5.95, a = -0.38, b = 0.38;
          sPoly(out, ys - 0.01, [[a - 0.1, z0 - 0.1], [b + 0.1, z0 - 0.1], [b + 0.1, z1], [0, zA + 0.14], [a - 0.1, z1]], 'railGreen', 0.1, 'window.trim');
          sPoly(out, ys - 0.02, [[a, z0], [b, z0], [b, z1], [0, zA], [a, z1]], 'glass', 0.25, 'window.gable', { em: 'win' });
          sQ(out, ys - 0.025, a, b, (z0 + z1) / 2 - 0.035, (z0 + z1) / 2 + 0.035, 'railGreen', 0.1, 'window.rail');
          bx(out, a - 0.13, b + 0.13, -N - 0.09, -N, z0 - 0.15, z0 - 0.08, 'railGreen', 'window.sill'); }
        // the door with its hood on brackets, wooden steps
        door(out, ys, 0, 0.95, ZF, 2.1, 'railGreen', 'trim', { glass: true });
        bx(out, -0.75, 0.75, -N - 0.65, -N, 3.0, 3.06, 'trim', 'hood.soffit');
        poly(out, [[-0.8, -N - 0.7, 3.06], [0.8, -N - 0.7, 3.06], [0.8, -N, 3.45], [-0.8, -N, 3.45]], 'green', 0.0, 'hood.roof', [0, -0.39, 0.7], 'shingles');
        for (const s of [-1, 1]) stick(out, [s * 0.68, -N - 0.03, 2.55], [s * 0.68, -N - 0.6, 3.0], 0.06, 'railGreen', 'hood.bracket');
        for (let k = 0; k < 3; k++) bx(out, -0.75, 0.75, -N - 0.3 * (k + 1), -N - 0.3 * k, 0, ZF - 0.2 * k, 'wood', 'steps', { topTex: 'plank' });
        L.push(lamp(out, 0.8, ys, 2.35, 'lamp.door'));
        // the main roof (green shingles), the centre gable's own steep roof, fascia, the chimney
        K.roofEW(out, -E - 0.2, E + 0.2, N + OV, ZE - OV, 0, ZR + 0.05, -N - OV, ZE - OV, 'green', 'shingles', 'roof');
        bx(out, -E - 0.2, E + 0.2, -N - OV - 0.07, -N - OV + 0.01, ZE - OV - 0.18, ZE - OV - 0.02, 'railGreen', 'fascia');
        const nV = -N + (CG.gab.apex + 0.22 - ZE) + OV - 0.3;   // where the gable's ridge dies into the main roof
        for (const s of [-1, 1]) poly(out, [[s * (gw + 0.18), -N - 0.25, ZE - 0.2], [0, -N - 0.25, CG.gab.apex + 0.22], [0, nV, CG.gab.apex + 0.22], [s * (gw + 0.18), -N + 0.1, ZE + 0.15]], 'green', s > 0 ? 0.0 : -0.05, 'roof.gable', [s * 0.86, 0, 0.5], null);   // plain: courses on so steep a slope alias to dots
        for (const s of [-1, 1]) { const v = [[s * (gw + 0.18), -N - 0.26, ZE - 0.22], [0, -N - 0.26, CG.gab.apex + 0.2], [0, -N - 0.26, CG.gab.apex + 0.0], [s * (gw + 0.18), -N - 0.26, ZE - 0.42]]; Fx(out, v.map(p => P(...p)), 'railGreen', 0.1, 'rake', { hint: [0, 1, 0] }); }
        chimney(out, -2.6, 0.4, ZR - 0.5, ZR + 0.9, 0.65);
        // THE ELL: its front wall set back, a window, the back door and stoop, its own gable roof and the kitchen chimney
        sPoly(out, el.n0, [[E, ZF], [el.e1, ZF], [el.e1, el.ZE], [E, el.ZE]], 'butter', 0.1, 'ell.wall', { tex: 'clap' });
        bx(out, el.e1 - 0.13, el.e1, el.n0 - 0.05, el.n0 + 0.05, ZF, el.ZE, 'railGreen', 'corner');
        win(out, el.n0, 5.25, 6.15, 1.45, 2.75, 'ellKitchen', 'railGreen', { rail: true });
        door(out, el.n0, 7.15, 0.85, ZF, 2.05, 'trim', 'railGreen', { glass: true });
        bx(out, 6.55, 7.75, el.n0 - 0.9, el.n0, 0, ZF, 'conc', 'ell.stoop'); bx(out, 6.55, 7.75, el.n0 - 1.2, el.n0 - 0.9, 0, ZF / 2, 'conc', 'ell.step');
        L.push(lamp(out, 7.75, el.n0, 2.3, 'lamp.back'));
        const ec = (el.n0 + el.n1) / 2;
        K.roofEW(out, -el.e1 - 0.25, -E, -el.n0 + OV, el.ZE - OV, -ec, el.ZR + 0.05, -el.n1 - OV, el.ZE - OV, 'green', 'shingles', 'ell.roof');
        bx(out, E, el.e1 + 0.25, el.n0 - OV - 0.07, el.n0 - OV + 0.01, el.ZE - OV - 0.17, el.ZE - OV - 0.02, 'railGreen', 'ell.fascia');
        chimney(out, 6.3, ec, el.ZR - 0.4, el.ZR + 1.1, 0.5);
        // a clothesline post and a woodpile against the ell
        bx(out, 7.6, 8.4, el.n0 + 0.6, el.n0 + 1.6, 0, 0.8, 'wood', 'woodpile', { tex: 'coil' });
      } else {
        rooms(out, CG_ROOMS, ZF); bx(out, -E, E, -N, N, 0, ZF, 'conc', 'foundation'); bx(out, E, el.e1, el.n0, el.n1, 0, ZF, 'conc', 'foundation');
        const zc = ZF + CUT, inside = { mats: { S: 'cream' } };
        cutE(out, -E, E, -N, -N + wt, ZF, zc, 'butter', [[-0.48, 0.48]], 'wall.cut', { tex: 'clap' });
        cutE(out, -E, E, N - wt, N, ZF, zc, 'butter', [], 'wall.cut', inside);
        cutN(out, -E, -E + wt, -N, N, ZF, zc, 'butter', [], 'wall.cut'); cutN(out, E - wt, E, -N, N, ZF, zc, 'butter', [[0.6, 1.5]], 'wall.cut');
        cutE(out, E, el.e1, el.n0, el.n0 + wt, ZF, zc, 'butter', [[6.72, 7.58]], 'wall.cut', { tex: 'clap' }); cutE(out, E, el.e1, el.n1 - wt, el.n1, ZF, zc, 'butter', [], 'wall.cut', inside);
        cutN(out, el.e1 - wt, el.e1, el.n0, el.n1, ZF, zc, 'butter', [], 'wall.cut');
        const pt = (e0, e1, n0, n1, gaps, along) => (along === 'e' ? cutE : cutN)(out, e0, e1, n0, n1, ZF, zc, 'cream', gaps, 'partition');
        pt(-1.05, -0.95, -3.5, 0.5, [[-2.6, -1.7]], 'n'); pt(0.95, 1.05, -3.5, 0.5, [[-2.6, -1.7]], 'n');
        pt(-4.5, 4.5, 0.45, 0.55, [[-0.8, 0.0], [2.0, 2.9]], 'e'); pt(-1.85, -1.75, 0.55, 3.5, [[1.6, 2.4]], 'n');
        // PARLOUR: sofa, armchair, a braided rug, a stove in the corner
        FX.rug(out, -3.8, -1.7, -2.9, -0.9, ZF, 'flagR'); FX.sofa(out, -4.3, -2.3, -0.3, 0.35, ZF, 'canvasG', 'n'); FX.armchair(out, -1.7, -2.6, ZF, 'tan', 'e'); FX.stove(out, -3.9, -2.9, ZF);
        // HALL: the stair rising north
        FX.stair(out, -0.85, 0.0, -2.6, 0.45, ZF, 'n');
        // BEDROOM: the bed, a dresser, a chair
        FX.bed(out, 2.0, 3.5, -1.6, 0.4, ZF, 'sage'); FX.dresser(out, 3.7, 4.35, -3.2, -2.3, ZF); FX.chair(out, 1.5, -3.0, ZF, 's');
        // BATH: tub along the north wall, toilet, basin
        FX.tub(out, -4.35, -2.6, 2.75, 3.35, ZF); FX.toilet(out, -2.25, 2.95, ZF, 'n'); FX.basin(out, -4.0, 0.9, ZF); FX.bathMat(out, -3.6, -2.6, 1.6, 2.2, ZF);
        // DINING: the table and four chairs, a hutch on the north wall
        FX.table(out, 1.5, 2.0, ZF, 1.4, 0.9, [[-0.4, -0.65, 'n'], [0.4, -0.65, 'n'], [-0.95, 0, 'e'], [0.95, 0, 'w']]); FX.hutch(out, -0.6, 0.6, 2.85, 3.35, ZF);
        // KITCHEN in the ell: the counter and sink under the window, the range, the fridge, a small table
        FX.counter(out, 4.75, 6.6, -0.35, 0.25, ZF, [5.7, -0.05]); FX.range(out, 7.4, 2.95, ZF, 'lineW'); FX.fridge(out, 4.95, 3.0, ZF);
        FX.table(out, 6.2, 1.9, ZF, 0.8, 0.7, [[0, -0.55, 'n'], [0, 0.55, 's']]);
      }
      Object.assign(A, { door: P(0, -N - 1.6, 0), backDoor: P(7.15, el.n0 - 1.6, 0), threshold: P(0, -N, ZF), rooms: roomAnchors(CG_ROOMS),
        note: 'plan e east, n north; local X = -e, Y = -n; the pivot is the main body\'s plan centre at ground level' });
    }, 'A storey-and-a-half with the centre gable and its pointed window (the Maritime "Gothic cottage"), the back-kitchen ell to the east. Butter clapboard, green trim and door, green shingle roof, a door hood on brackets, wooden steps. o.cutaway: parlour, front hall and stair, a downstairs bedroom, bathroom, dining room, and the kitchen in the ell.',
      () => ({ programme: { home: 'one of the two remaining NMC listings (see the import list): the owner chooses', floors: 2, shown: 'ground floor', rooms: roomAnchors(CG_ROOMS) } }));

    // =================================================================================================================
    //  C. THE HIP-ROOF BUNGALOW: 11.5 x 7.5 m, one storey, a 22 degree hip roof
    // =================================================================================================================
    const HB = { E: 5.75, N: 3.75, ZF: 0.45, ZE: 3.05, OV: 0.3, PITCH: 22, RL: 2.0 };
    HB.T = Math.tan(HB.PITCH * Math.PI / 180); HB.ZR = HB.ZE + HB.N * HB.T;
    const HB_ROOMS = [
      { id: 'living', kind: 'living', name: 'Living room', e: [-5.75, -0.8], n: [-3.75, 0.6] },
      { id: 'hall', kind: 'hall', name: 'Hall', e: [-0.8, 0.6], n: [-3.75, 0.6] },
      { id: 'bedroom1', kind: 'bedroom', name: 'Bedroom', e: [0.6, 3.4], n: [-3.75, 0.6] },
      { id: 'bedroom2', kind: 'bedroom', name: 'Small bedroom', e: [3.4, 5.75], n: [-3.75, 0.6] },
      { id: 'kitchen', kind: 'kitchen', name: 'Kitchen', e: [-5.75, -0.8], n: [0.6, 3.75] },
      { id: 'bath', kind: 'bath', name: 'Bathroom', e: [-0.8, 1.8], n: [0.6, 3.75] },
      { id: 'utility', kind: 'utility', name: 'Utility room', e: [1.8, 5.75], n: [0.6, 3.75] },
    ];
    house('saleHouseBungalow', 'structure.nmc_sale_house_bungalow', 'Hip-roof bungalow (for sale)', [11.5, 7.5], (out, cut, L, A) => {
      const { E, N, ZF, ZE, OV, T, ZR, RL } = HB, ys = -N, wt = 0.15;
      if (!cut) {
        bx(out, -E, E, -N, N, 0, ZF, 'conc', 'foundation', { tex: 'slab' });
        sQ(out, ys, -E, E, ZF, ZE, 'sage', 0.15, 'wall.south', { tex: 'clap' });
        for (const e of [-E, E - 0.14]) bx(out, e, e + 0.14, -N - 0.05, -N + 0.05, ZF, ZE, 'trim', 'corner');
        // the picture window (one pane, no bars: the period's pride), the bedrooms' sashes with green shutters
        win(out, ys, -4.7, -2.1, 1.15, 2.5, 'picture', 'trim', {});
        win(out, ys, 1.55, 2.45, 1.3, 2.5, 'bed1', 'trim', { rail: true, shutters: 'railGreen' }); win(out, ys, 4.15, 4.95, 1.3, 2.5, 'bed2', 'trim', { rail: true, shutters: 'railGreen' });
        door(out, ys, -0.1, 0.92, ZF, 2.05, 'flagR', 'trim', { glass: true });
        L.push(lamp(out, 0.6, ys, 2.3, 'lamp.door'));
        // the stoop: poured concrete, two steps, an iron rail on the east side
        bx(out, -0.85, 0.65, -N - 1.15, -N, 0, ZF, 'conc', 'stoop'); bx(out, -0.85, 0.65, -N - 1.45, -N - 1.15, 0, ZF / 2, 'conc', 'stoop.step');
        stick(out, [0.6, -N - 1.4, ZF / 2 + 0.85], [0.6, -N - 1.1, ZF + 0.85], 0.04, 'iron', 'stoop.rail'); stick(out, [0.6, -N - 1.1, ZF + 0.85], [0.6, -N - 0.05, ZF + 0.85], 0.04, 'iron', 'stoop.rail');
        for (const n of [-N - 1.4, -N - 1.1, -N - 0.55]) stick(out, [0.6, n, n < -N - 1.2 ? ZF / 2 : ZF], [0.6, n, (n < -N - 1.2 ? ZF / 2 : ZF) + 0.85], 0.04, 'iron', 'stoop.post');
        // the hip roof: south and north planes, the two hips, a fascia round the eave
        const eE = E + OV, eN = N + OV, zE = ZE - OV * T;
        poly(out, [[-eE, -eN, zE], [eE, -eN, zE], [RL, 0, ZR], [-RL, 0, ZR]], 'red', -1, 'roof.south', [0, -T, 1], 'shingles');
        poly(out, [[-eE, eN, zE], [eE, eN, zE], [RL, 0, ZR], [-RL, 0, ZR]], 'red', -1, 'roof.north', [0, T, 1], 'shingles');
        poly(out, [[eE, -eN, zE], [eE, eN, zE], [RL, 0, ZR]], 'red', -1, 'roof.east', [T, 0, 1], 'shingles');
        poly(out, [[-eE, eN, zE], [-eE, -eN, zE], [-RL, 0, ZR]], 'red', -1, 'roof.west', [-T, 0, 1], 'shingles');
        bx(out, -eE, eE, -eN - 0.06, -eN + 0.01, zE - 0.18, zE - 0.02, 'trim', 'fascia');
        bx(out, -RL, RL, -0.06, 0.06, ZR, ZR + 0.08, 'red', 'roof.ridge', { mats: { T: 'red' } });
        // the chimney at the kitchen, the TV aerial strapped to it
        const cE = -3.2, cN = 1.4; chimney(out, cE, cN, ZE + (N - cN) * T - 0.6, ZR + 0.8, 0.6);
        // every member at least two pixels thick (6.5 cm), so neither it nor its shadow on the roof breaks into dashes
        stick(out, [cE + 0.33, cN, ZR - 0.3], [cE + 0.33, cN, ZR + 3.1], 0.07, 'galv', 'aerial.mast');
        // the boom and the elements as square bars: flat faces, one tone each, where a thin round stick shades in dashes
        { const ax = cE + 0.33, z = ZR + 2.8, h = 0.035;
          bx(out, ax - h, ax + h, cN - 0.9, cN + 0.9, z - h, z + h, 'galv', 'aerial.boom');
          for (let k = 0; k < 3; k++) { const n = cN - 0.6 + k * 0.6, w = 0.75 - k * 0.15; bx(out, ax - w, ax + w, n - h, n + h, z + h, z + 3 * h, 'galv', 'aerial.element'); } }
        // the oil tank on its stand at the east end, a milk box by the door
        bx(out, 5.9, 6.9, 1.6, 2.3, 0, 0.5, 'iron', 'oiltank.stand'); cyl(out, 6.4, 1.95, 0.5, 1.6, 0.42, 0.42, 10, 'railGreen', 'oiltank');
        bx(out, -1.15, -0.85, -N - 0.32, -N - 0.02, ZF, ZF + 0.32, 'galv', 'milkbox');
      } else {
        rooms(out, HB_ROOMS, ZF); bx(out, -E, E, -N, N, 0, ZF, 'conc', 'foundation');
        const zc = ZF + CUT, inside = { mats: { S: 'cream' } };
        cutE(out, -E, E, -N, -N + wt, ZF, zc, 'sage', [[-0.56, 0.36]], 'wall.cut', { tex: 'clap' });
        cutE(out, -E, E, N - wt, N, ZF, zc, 'sage', [[2.6, 3.45]], 'wall.cut', inside);
        cutN(out, -E, -E + wt, -N, N, ZF, zc, 'sage', [], 'wall.cut'); cutN(out, E - wt, E, -N, N, ZF, zc, 'sage', [], 'wall.cut');
        const pt = (e0, e1, n0, n1, gaps, along) => (along === 'e' ? cutE : cutN)(out, e0, e1, n0, n1, ZF, zc, 'cream', gaps, 'partition');
        pt(-0.85, -0.75, -3.75, 0.6, [[-2.6, -1.0]], 'n'); pt(0.55, 0.65, -3.75, 0.6, [[-1.0, -0.15]], 'n'); pt(3.35, 3.45, -3.75, 0.6, [[-0.6, 0.25]], 'n');
        pt(-5.75, 5.75, 0.55, 0.65, [[-2.0, -1.0], [-0.55, 0.35], [2.4, 3.2]], 'e'); pt(-0.85, -0.75, 0.65, 3.75, [], 'n'); pt(1.75, 1.85, 0.65, 3.75, [], 'n');
        // LIVING: a chesterfield under the picture window, an armchair, a TV in its cabinet, a rug
        FX.sofa(out, -4.9, -2.3, -3.55, -2.75, ZF, 'canvasB', 'n'); FX.armchair(out, -1.5, -1.8, ZF, 'mustard', 'e'); FX.rug(out, -4.6, -2.2, -2.5, -0.6, ZF, 'tan');
        bx(out, -5.55, -4.85, -0.9, 0.0, ZF, ZF + 0.85, 'wood', 'tv.cabinet'); bx(out, -5.5, -4.95, -0.82, -0.08, ZF + 0.85, ZF + 0.88, 'wood', 'tv.top');
        // HALL: a coat stand; BEDROOMS: a double bed and dresser, a single bed
        stick(out, [-0.3, -0.2, ZF], [-0.3, -0.2, ZF + 1.7], 0.05, 'wood', 'hall.coatstand'); bx(out, -0.48, -0.12, -0.32, -0.08, ZF + 1.0, ZF + 1.6, 'navy', 'hall.coat');
        FX.bed(out, 1.2, 2.7, -1.6, 0.45, ZF, 'flagR'); FX.dresser(out, 0.8, 1.7, -3.55, -3.15, ZF);
        FX.bed(out, 4.6, 5.55, -1.4, 0.45, ZF, 'canvasB'); FX.dresser(out, 3.65, 4.3, -3.55, -3.2, ZF);
        // KITCHEN: an L of counter with the sink under the back window, the range, the fridge, a chrome-legged table
        FX.counter(out, -5.6, -2.0, 3.0, 3.6, ZF, [-3.9, 3.3]); FX.counter(out, -5.6, -5.0, 1.4, 3.0, ZF, null); FX.range(out, -1.55, 3.25, ZF, 'lineW'); FX.fridge(out, -5.25, 0.95, ZF);
        FX.table(out, -3.3, 1.7, ZF, 1.1, 0.75, [[-0.35, -0.55, 'n'], [0.35, -0.55, 'n'], [-0.35, 0.55, 's'], [0.35, 0.55, 's']]);
        // BATH: tub across the back, toilet, basin
        FX.tub(out, -0.65, 1.65, 3.0, 3.6, ZF); FX.toilet(out, 1.25, 1.6, ZF, 'e'); FX.basin(out, -0.35, 1.0, ZF); FX.bathMat(out, 0.0, 1.0, 2.2, 2.8, ZF);
        // UTILITY: the oil furnace, the washer, a laundry tub, the back door
        FX.furnace(out, 5.1, 3.1, ZF); FX.washer(out, 3.9, 3.25, ZF); bx(out, 2.0, 2.6, 3.0, 3.6, ZF, ZF + 0.85, 'conc', 'utility.tub');
      }
      Object.assign(A, { door: P(-0.1, -N - 2.0, 0), backDoor: P(3.0, N + 1.0, 0), threshold: P(-0.1, -N, ZF), rooms: roomAnchors(HB_ROOMS),
        note: 'plan e east, n north; local X = -e, Y = -n; the pivot is the body\'s plan centre at ground level' });
    }, 'A hip-roofed bungalow, long and low: sage clapboard, white trim, red door and red shingle roof, a single-pane picture window, green-shuttered bedroom sashes, a concrete stoop with an iron rail, a TV aerial on the chimney, the oil tank at the east end. o.cutaway: living room, hall, two bedrooms, kitchen, bathroom, utility room.',
      () => ({ programme: { home: 'one of the two remaining NMC listings (see the import list): the owner chooses', floors: 1, shown: 'the whole house', rooms: roomAnchors(HB_ROOMS) } }));

    // =================================================================================================================
    //  THE FOR SALE SIGN on a post, and the residents' move-out
    // =================================================================================================================
    PIECES.forSaleSign = {
      id: 'prop.nmc_for_sale_sign', name: 'FOR SALE sign on a post', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-0.15, -0.15], [0.15, -0.15], [0.15, 0.15], [-0.15, 0.15]]], defaults: { text: 'FOR SALE' }, bake: { facings: [4] },
      build(o) {
        const out = [], words = [], post = 0.0;
        // a white post with a cap, an arm out to the east, the board hung on two hooks; a red band along the board's foot
        bx(out, post - 0.06, post + 0.06, -0.06, 0.06, 0, 1.95, 'lineW', 'sign.post'); bx(out, post - 0.08, post + 0.08, -0.08, 0.08, 1.95, 2.02, 'lineW', 'sign.post.cap');
        bx(out, post + 0.06, post + 1.12, -0.04, 0.04, 1.78, 1.86, 'lineW', 'sign.arm');
        stick(out, [post + 0.06, 0, 1.45], [post + 0.5, 0, 1.78], 0.05, 'lineW', 'sign.brace');
        for (const e of [post + 0.25, post + 1.0]) stick(out, [e, -0.02, 1.78], [e, -0.02, 1.66], 0.02, 'iron', 'sign.hook');
        const e0 = post + 0.16, e1 = post + 1.1, z0 = 0.84, z1 = 1.66;
        bx(out, e0, e1, -0.04, 0.0, z0, z1, 'lineW', 'sign.board.edge');
        const C = [P(e1, -0.045, z0), P(e0, -0.045, z0), P(e0, -0.045, z1), P(e1, -0.045, z1)];
        Fx(out, C.slice(), 'lineW', 1, 'words.for_sale', { hint: HINT.S });
        sQ(out, -0.05, e0, e1, z0, z0 + 0.12, 'flagR', 0.15, 'sign.band');
        words.push({ id: 'words.for_sale', text: o.text || 'FOR SALE', lines: 2, ink: 'flagR', corners: [C[2], C[3], C[0], C[1]], zFoot: z0 + 0.12 });
        return { faces: out, mats: K.M(out), anchors: { words, note: 'the post\'s foot is the pivot; the board hangs east of it' } };
      },
      notes: 'The sign at a house\'s gate while it is on the market: a white post and arm, a white board with a red foot band, "FOR SALE" lettered red by the bake in two lines. Take it away when the house is sold.' };

    PIECES.movingBoxes = {
      id: 'prop.nmc_moving_boxes', name: 'Moving out: cartons, a rolled rug, a lamp, a chair', defType: 'SetPieceDef', scene: null, layer: 'raised', walk: 'solid', mount: 'ground',
      footprints: [[[-1.0, -0.6], [1.0, -0.6], [1.0, 0.6], [-1.0, 0.6]]], defaults: {}, bake: { facings: [4] },
      build() {
        const out = [];
        const carton = (e0, e1, n0, n1, z0, z1, seed) => { bx(out, e0, e1, n0, n1, z0, z1, 'board', 'carton', { tex: 'card' }); bx(out, e0 + (e1 - e0) * 0.45, e0 + (e1 - e0) * 0.55, n0, n1, z1, z1 + 0.004, 'tan', 'carton.tape');
          if (h2(seed, 3) % 2) sQ(out, n0 - 0.004, e0 + 0.08, e0 + 0.3, z0 + (z1 - z0) * 0.5, z0 + (z1 - z0) * 0.7, 'lineW', 0.1, 'carton.label'); };
        carton(-0.95, -0.4, -0.45, 0.05, 0, 0.45, 1); carton(-0.35, 0.2, -0.45, 0.05, 0, 0.5, 2); carton(-0.85, -0.35, -0.4, 0.05, 0.45, 0.85, 3); carton(-0.3, 0.15, -0.4, 0.0, 0.5, 0.82, 4);
        carton(-0.95, -0.3, 0.1, 0.55, 0, 0.5, 5); carton(-0.7, -0.35, 0.15, 0.5, 0.85, 1.12, 6);
        // the rolled rug standing on end, a floor lamp, a kitchen chair upside down on a carton
        cyl(out, 0.45, 0.3, 0, 1.35, 0.13, 0.13, 10, 'flagR', 'rug.rolled'); cyl(out, 0.45, 0.3, 1.35, 1.37, 0.12, 0.12, 10, 'orange', 'rug.rolled.end');
        cyl(out, 0.8, -0.2, 0, 0.04, 0.16, 0.16, 8, 'iron', 'lamp.foot'); stick(out, [0.8, -0.2, 0.04], [0.8, -0.2, 1.4], 0.03, 'galv', 'lamp.stem'); cyl(out, 0.8, -0.2, 1.3, 1.55, 0.22, 0.13, 10, 'cream', 'lamp.shade');
        FX.chair(out, 0.0, 0.35, 0, 's', 'railGreen');
        return { faces: out, mats: K.M(out), anchors: { note: 'stand it by the door the day the residents move out' } };
      },
      notes: 'The residents moving out: a stack of cartons, a rolled rug on end, a floor lamp, a kitchen chair. Placed by the door of the house the day it comes on the market.' };

    for (const k of Object.keys(PIECES)) NF.PIECES[k] = PIECES[k];
    return Object.keys(PIECES);
  }

  const API = { VERSION, CUT, install };
  root.NmcSaleHouses = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
