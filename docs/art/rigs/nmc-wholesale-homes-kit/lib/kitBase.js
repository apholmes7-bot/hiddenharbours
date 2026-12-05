/* NINE MILE CREEK WHOLESALE AND HOMES KIT: the shared base (globalThis.NmcWHBase), 1.0.0, 2026-12-03.
   Ramps, textures and small builders shared by nmcWholesalers.js, nmcShopGoods.js and nmcSaleHouses.js. Everything
   draws THROUGH the Nine Mile Creek fish plant kit (nmc-fish-plant-kit/nmcFishPlant.js), as the community hall does:
   same rasteriser, same CoastalPass light, same camera (32 px = 1 m, 40 deg), colour as six-step ramps only. No dither,
   no keyline, no smooth ramp: every pixel is one of a ramp's steps under the bake sky's grade.

   THE FRAME (the plant kit's): local +X draws to the LEFT of the screen at dir 4 (it is world WEST when a piece stands
   at dir 4), local +Y is the show face (SOUTH, toward the camera), +Z is up from the piece's ground point (its pivot).
   At this camera east and west walls are seen edge on, so everything a building says, it says on its south face and its
   roof.

   RAMPS: every value below is copied from an existing kit (the set pieces kit, the wharf building kit v2's paints, the
   community hall's floors); the comment names the source. This kit adds no new colour. */
(function (root) {
  'use strict';
  const VERSION = '1.0.0';
  const fr1 = (x, p) => ((x / p) % 1 + 1) % 1;
  const hash2 = (a, b) => { let h = Math.imul(a + 7, 374761393) ^ Math.imul(b + 3, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return (h ^ (h >>> 16)) >>> 0; };

  const RAMPS = {
    // nmc-set-pieces-kit/nmcSetPieces.js, verbatim
    siding: ['#5c615e', '#7a7f7a', '#979b95', '#b3b6ae', '#cbccc2', '#dedfd4'],
    trim: ['#565b58', '#737872', '#90948d', '#adb0a7', '#c7c9bf', '#dcddd2'],
    alum: ['#474d50', '#5d6468', '#767d80', '#8f9699', '#a8aeb0', '#bfc4c5'],
    glass: ['#0f191e', '#15232a', '#1d2f38', '#293e48', '#394f5a', '#4e656e'],
    wood: ['#2c2823', '#3d3730', '#524a40', '#6a6153', '#837966', '#9d937e'],
    ptwood: ['#3a3322', '#4f462e', '#665b3b', '#7d7049', '#948659', '#aa9b6b'],
    iron: ['#19262b', '#26383d', '#3a4d50', '#516566', '#687d79', '#899790'],
    rust: ['#2b1c15', '#43271a', '#5d331f', '#774325', '#90562e', '#a66a3c'],
    conc: ['#51524c', '#686962', '#7f8077', '#96978c', '#acada0', '#bfbfb2'],
    galv: ['#4b5155', '#61686c', '#7a8185', '#94999d', '#adb2b5', '#c4c8ca'],
    red: ['#3a1b19', '#53251f', '#6e3226', '#894130', '#a2553d', '#b96b51'],          // red oxide, faded
    green: ['#132a1d', '#1b3a29', '#244c35', '#2f6043', '#3b7452', '#4b8963'],
    board: ['#55503e', '#6d674f', '#877f62', '#a09776', '#b9ae8c', '#cfc3a2'],
    tan: ['#5d4a28', '#786034', '#957a43', '#b09454', '#c7ab67', '#d8bf7d'],          // kraft card
    lampW: ['#5c5a4a', '#8e8a6c', '#bcb690', '#ddd7b0', '#f2edcf', '#fffbea'],
    lampG: ['#0c3a22', '#146034', '#1e8a4a', '#34ae64', '#5ccc86', '#96e8b0'],
    lampR: ['#4a1010', '#7a1a18', '#a82a22', '#d0443a', '#ea6a5c', '#fa9a8a'],
    roofAsph: ['#1e2124', '#2a2e31', '#373b3e', '#44494b', '#52575a', '#62676a'],
    shake: ['#3e3a33', '#524d44', '#686256', '#7e7768', '#948c7b', '#a9a08d'],        // cedar shakes gone silver
    navy: ['#0f1a2a', '#16253a', '#1f324d', '#2a4262', '#375478', '#48688e'],
    butter: ['#6a5a33', '#8a7642', '#a99254', '#c4ac68', '#d9c27f', '#e8d59a'],       // buttermilk clapboard
    rope: ['#3f3322', '#54442c', '#6a5737', '#806a44', '#967e53', '#ab9264'],         // manila
    tote: ['#0d2136', '#142f4c', '#1d3f65', '#28517f', '#35659a', '#4b7db4'],         // blue HDPE (blue poly rope, bins)
    trapwire: ['#2c3a1c', '#3e5125', '#526a2f', '#68833a', '#809b47', '#9bb35b'],     // vinyl-coated trap wire
    flagR: ['#4a0e10', '#6e1416', '#951c1e', '#b72628', '#d23536', '#e45250'],
    orange: ['#5b2a0f', '#7d3a13', '#a14f1b', '#c16827', '#d88338', '#e69e52'],
    flowerY: ['#6b4d08', '#8f680c', '#b38612', '#d1a31d', '#e6bd33', '#f1d25a'],       // oilskin yellow
    lineY: ['#6a5412', '#8a6c17', '#a9851e', '#c49d29', '#d8b23d', '#e6c457'],         // safety yellow
    lineW: ['#8a8c89', '#a3a5a1', '#babcb7', '#cfd0cb', '#dfe0db', '#ededea'],         // white plastic, porcelain
    brick: ['#46211a', '#5c2c22', '#73392b', '#8a4735', '#a05741', '#b3694f'],
    railGreen: ['#0f201a', '#152c23', '#1c392d', '#244837', '#2e5843', '#3a6a51'],
    cast: ['#16181a', '#1e2124', '#272b2e', '#31363a', '#3c4246', '#495055'],
    hose: ['#101112', '#17191a', '#1f2123', '#282b2d', '#323537', '#3e4143'],          // black coax, rubber
    canvasB: ['#10283d', '#173856', '#214a6f', '#2d5d88', '#3c719f', '#5287b5'],
    canvasG: ['#15291f', '#1d392b', '#274b38', '#325e46', '#3f7255', '#528667'],
    chalk: ['#141816', '#1b201d', '#232925', '#2c332e', '#363e38', '#424b44'],         // the dark inside a doorway
    tyre: ['#111213', '#191b1d', '#222527', '#2c2f32', '#373b3e', '#43474a'],
    // wharf-building-kit-v2/wharfBuildingRig2.geo.js: the wharf sheds' paints, verbatim
    cream: ['#8a6f3c', '#a6884b', '#c2a35f', '#d8bd7c', '#e9d59d', '#f5e7c1'],
    sage: ['#3a4636', '#4a5843', '#5c6b52', '#718063', '#889777', '#a1ae90'],
    slate: ['#1f3140', '#2a4152', '#365366', '#44667b', '#577b91', '#6d92a8'],          // the geo kit's deeper 'blue'
    mustard: ['#5e4a12', '#7c6119', '#987a26', '#b39440', '#c8ab5e', '#dbc182'],
    teal: ['#143a38', '#1f4d4a', '#2c625e', '#3b7872', '#4d8f88', '#66a69d'],
    // nmc-community-hall-kit/nmcCommunityHall.js: the cutaway's floors, verbatim
    maple: ['#4f3f27', '#6a5433', '#866b41', '#a08250', '#b89961', '#cdae74'],
    rubber: ['#1b1f1d', '#232826', '#2c3230', '#363d3a', '#414945', '#4d5651'],
    lino: ['#4d4a3c', '#646050', '#7c7765', '#948e7a', '#aba58f', '#bfb9a3'],
    tile: ['#5f6566', '#7a8182', '#959c9c', '#afb5b4', '#c6cbc9', '#d9dddb'],
  };

  // ---- textures: a function of the face's (u, v) in metres -> band shift (-1 a line, 0 plain)
  const TEX = {
    clap: (u, v) => fr1(v, 0.2) < 0.2 ? -1 : 0,                                     // 0.20 m lap siding (the houses' scale)
    batten: (u) => fr1(u, 0.6) < 0.12 ? -1 : 0,                                     // board and batten, a batten each 0.6 m
    vboard: (u) => fr1(u, 0.25) < 0.14 ? -1 : 0,                                    // vertical boards, 0.25 m
    // cedar shakes: 0.18 m courses, and a joint only now and then, at irregular widths (regular joints read as brick)
    shakes: (u, v) => { const r = Math.floor(v / 0.18); if (fr1(v, 0.18) < 0.17) return -1; const q = (u + ((r * 0.618034) % 1) * 0.5) / 0.2, c = Math.floor(q); return q - c < 0.16 && hash2(c, r) % 3 === 0 ? -1 : 0; },
    shingles: (u, v) => { const r = Math.floor(v / 0.2); return fr1(v, 0.2) < 0.2 || fr1(u / 0.34 + (r % 2) * 0.5, 1) < 0.06 ? -1 : 0; },
    seam: (u) => fr1(u, 0.5) < 0.1 ? -1 : 0,                                        // standing seam, 0.5 m
    ribs: (u) => fr1(u, 0.3) < 0.2 ? -1 : 0,                                        // box-rib sheet: one rib line each 0.3 m (finer reads as noise at 32 px/m)
    slats: (u, v) => fr1(v, 0.15) < 0.25 ? -1 : 0,
    louvre: (u, v) => fr1(v, 0.09) < 0.28 ? -1 : 0,
    brick: (u, v) => { const row = Math.floor(v / 0.075); return fr1(v, 0.075) < 0.2 || fr1(u + (row & 1) * 0.1, 0.2) < 0.1 ? -1 : 0; },
    strip: (u) => fr1(u, 0.09) < 0.12 ? -1 : 0,                                     // strip flooring
    plank: (u, v) => fr1(u, 0.16) < 0.12 || (fr1(v + Math.floor(u / 0.16) * 0.37, 1.2) < 0.03) ? -1 : 0,
    chequer: (u, v) => (Math.floor(u / 0.3) + Math.floor(v / 0.3)) & 1 ? -1 : 0,
    tile: (u, v) => fr1(u, 0.3) < 0.06 || fr1(v, 0.3) < 0.06 ? -1 : 0,
    slab: (u, v) => { if (fr1(u, 3) < 0.02 || fr1(v, 3) < 0.02) return -1; return hash2(Math.floor(u / 0.75), Math.floor(v / 0.75)) % 37 === 0 ? -1 : 0; },
    braid: (u, v) => fr1(Math.hypot(u, v * 1.4), 0.12) < 0.35 ? -1 : 0,             // a braided rug's rings
    weave: (u, v) => (Math.floor(u / 0.06) + Math.floor(v / 0.06)) & 1 ? -1 : 0,      // net mesh at a glance
    coil: (u, v) => fr1(v, 0.05) < 0.4 ? -1 : 0,                                    // turns of rope or twine
    card: (u, v) => fr1(v, 0.3) < 0.08 ? -1 : 0,                                    // a carton's tape line
  };

  function make(NF) {
    const { F } = NF.helpers;
    const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], crs = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
    const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
    // a face whose outward side is the hint's: the winding is fixed here, so no builder has to get it right by hand
    function orient(v, hint) { if (!hint) return v; const n = crs(sub(v[1], v[0]), sub(v[2], v[0])); return dot(n, hint) < 0 ? v.slice().reverse() : v; }
    // uv in metres along the polygon's own first and last edges (as the plant kit's tq)
    function uvOf(v) { const A = v[0], B = v[1], D = v[v.length - 1], du = sub(B, A), dv = sub(D, A), Lu = Math.hypot(...du) || 1, Lv = Math.hypot(...dv) || 1;
      return v.map(p => { const q = sub(p, A); return [dot(q, du) / Lu, dot(q, dv) / Lv]; }); }
    // walls take their lines from the height (u along the wall, v up) so courses run level round a building
    const uvWall = (v) => v.map(p => [p[0] + p[1], p[2]]);
    function Fx(out, v, mat, b, tag, o) {
      o = o || {}; const w = orient(v, o.hint);
      const tx = o.tex ? { uv: o.uvMode === 'wall' ? uvWall(w) : o.uvMode === 'plan' ? w.map(p => [p[0], p[1]]) : uvOf(w), tex: TEX[o.tex] } : null;
      F(out, w, mat, b || 0, tag, o.em || null, tx);
    }
    // an axis box with textures and outward faces; o.noTop / o.noBottom; o.tex for the sides, o.topTex for the lid
    function boxX(out, x0, x1, y0, y1, z0, z1, mat, tag, o) {
      o = o || {}; const T = o.tex, em = o.em || null;
      const side = (v, h, b) => Fx(out, v, o.mats && o.mats[h] || mat, b, o.tags && o.tags[h] || tag, { hint: HINT[h], tex: T, uvMode: 'wall', em });
      if (!o.noS) side([[x0, y1, z0], [x1, y1, z0], [x1, y1, z1], [x0, y1, z1]], 'S', 0.15);
      if (!o.noN) side([[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]], 'N', -0.15);
      if (!o.noW) side([[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]], 'W', 0);
      if (!o.noE) side([[x0, y0, z0], [x0, y1, z0], [x0, y1, z1], [x0, y0, z1]], 'E', -0.3);
      if (!o.noTop) Fx(out, [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], o.mats && o.mats.T || mat, 0.1, o.tags && o.tags.T || tag, { hint: HINT.T, tex: o.topTex || null, uvMode: 'plan', em });
    }
    const HINT = { S: [0, 1, 0], N: [0, -1, 0], W: [1, 0, 0], E: [-1, 0, 0], T: [0, 0, 1], B: [0, 0, -1] };
    // a quad on the plane y = Y facing south (+y), x in [x0, x1], z in [z0, z1]
    const southQuad = (out, Y, x0, x1, z0, z1, mat, b, tag, o) => Fx(out, [[x0, Y, z0], [x1, Y, z0], [x1, Y, z1], [x0, Y, z1]], mat, b, tag, Object.assign({ hint: HINT.S, uvMode: 'wall' }, o || {}));
    const floorQuad = (out, x0, x1, y0, y1, z, mat, tag, tex) => Fx(out, [[x0, y0, z], [x1, y0, z], [x1, y1, z], [x0, y1, z]], mat, 0, tag, { hint: HINT.T, tex, uvMode: 'plan' });

    // A WINDOW on a south wall. Marine and shop windows are single panes, no cross frame (owner's rule); a house sash
    // may carry a meeting rail (o.rail), never a mullion. Glass glows at night (emitter 'win').
    function windowS(out, Y, x0, x1, z0, z1, id, trim, o) {
      o = o || {}; trim = trim || 'trim';
      southQuad(out, Y + 0.01, x0 - 0.09, x1 + 0.09, z0 - 0.09, z1 + 0.1, trim, 0.1, 'window.trim');
      southQuad(out, Y + 0.02, x0, x1, z0, z1, 'glass', 0.25, 'window.' + id, { em: o.dark ? null : 'win' });
      if (o.rail) { const zm = z0 + (z1 - z0) * 0.5; southQuad(out, Y + 0.025, x0, x1, zm - 0.035, zm + 0.035, trim, 0.1, 'window.rail'); }
      boxX(out, x0 - 0.13, x1 + 0.13, Y, Y + 0.09, z0 - 0.15, z0 - 0.08, trim, 'window.sill');
      if (o.shutters) for (const [a, b] of [[x0 - 0.5, x0 - 0.12], [x1 + 0.12, x1 + 0.5]]) southQuad(out, Y + 0.015, a, b, z0 - 0.02, z1 + 0.02, o.shutters, 0.05, 'window.shutter', { tex: 'louvre' });
    }
    // A DOOR on a south wall: frame, leaf, an optional plain glass panel (emitter 'win'), a step
    function doorS(out, Y, xc, w, z0, h, leaf, trim, o) {
      o = o || {}; const x0 = xc - w / 2, x1 = xc + w / 2;
      southQuad(out, Y + 0.01, x0 - 0.11, x1 + 0.11, z0, z0 + h + 0.12, trim || 'trim', 0.1, 'door.frame');
      southQuad(out, Y + 0.02, x0, x1, z0, z0 + h, leaf, 0.15, 'door.leaf', o.leafTex ? { tex: o.leafTex } : null);
      if (o.glass) southQuad(out, Y + 0.03, x0 + 0.14, x1 - 0.14, z0 + h * 0.48, z0 + h - 0.16, 'glass', 0.25, 'door.glass', { em: 'win' });
      boxX(out, x1 - 0.16, x1 - 0.1, Y + 0.02, Y + 0.06, z0 + 0.95, z0 + 1.02, 'galv', 'door.knob');
    }
    // A SIGN BOARD on a south wall: one plain board standing a little proud of the wall, in one material and with no
    // border (the look rules: no dark outline, no dark sign border; the board reads against the wall by its own tone).
    // Its front is tagged 'words.<id>' so the bake can letter it, one ramp step lighter than the board's edge; ink names
    // the material the letters are painted in (the bake takes that material's darkest colour in the same render, so the
    // letters stay in the picture's own palette), dark on a light board. Returns its word record (corners in local metres).
    function signS(out, words, id, text, Y, x0, x1, z0, z1, face, ink) {
      boxX(out, x0, x1, Y, Y + 0.06, z0, z1, face, 'sign.board');
      const C = [[x1, Y + 0.07, z0], [x0, Y + 0.07, z0], [x0, Y + 0.07, z1], [x1, Y + 0.07, z1]];
      Fx(out, C.slice(), face, 1, 'words.' + id, { hint: HINT.S });
      const w = { id: 'words.' + id, text: text || '', ink: ink || null, corners: [C[2], C[3], C[0], C[1]] };   // top-left, top-right, bottom-right, bottom-left as seen
      words.push(w); return w;
    }
    // The lamps this kit uses: the light kind (rounds 5 and 6, 12-05: high-pressure sodium, metal halide, LED, fluorescent,
    // incandescent, neon, navigation) and the colour the game lights each in; the light itself is never painted. Both are
    // incandescent, warm: an old shop's sign lamps and a house's porch lamp.
    const LAMP_KINDS = {
      shop: { kind: 'incandescent', fixture: 'gooseneck lamp over the sign', colour: '#ffd59a' },
      porch: { kind: 'incandescent', fixture: 'porch lamp', colour: '#ffd59a' },
    };
    // A GOOSENECK LAMP on a south wall over a sign: a wall plate, an arm out and over, a shade, and a lens that glows
    // (emitter 'lamp'). Returns the lamp's light (model metres) for the night pass. The relight's lamps shine every way,
    // so the light is set where the shade throws it, on the board (aimZ, the board's middle): the pool falls on the
    // sign and the wall round it, not up the wall over the shade.
    function gooseneckS(out, x, Y, zMount, reach, shadeZ, tag, shade, aimZ) {
      shade = shade || 'railGreen';
      boxX(out, x - 0.07, x + 0.07, Y, Y + 0.04, zMount - 0.09, zMount + 0.09, 'iron', tag + '.plate');
      const pts = [[x, Y + 0.03, zMount], [x, Y + reach * 0.35, zMount + 0.16], [x, Y + reach * 0.75, zMount + 0.16], [x, Y + reach, zMount + 0.04], [x, Y + reach, shadeZ + 0.13]];
      for (let k = 0; k + 1 < pts.length; k++) NF.helpers.stick(out, pts[k], pts[k + 1], 0.05, 'iron', tag + '.arm');
      NF.helpers.cyl(out, x, Y + reach, shadeZ, shadeZ + 0.13, 0.17, 0.05, 10, shade, tag + '.shade');
      boxX(out, x - 0.06, x + 0.06, Y + reach - 0.06, Y + reach + 0.06, shadeZ - 0.06, shadeZ + 0.01, 'lampW', tag + '.lens', { em: 'lamp' });
      return { id: tag, at: [x, Y + reach, shadeZ - 0.03], kind: LAMP_KINDS.shop.kind, fixture: LAMP_KINDS.shop.fixture, colour: LAMP_KINDS.shop.colour, light: aimZ == null ? { p: [x, Y + reach, shadeZ - 0.05], c: LAMP_KINDS.shop.colour, I: 1.25, r: 1.9 } : { p: [x, Y + reach * 0.6, aimZ], c: LAMP_KINDS.shop.colour, I: 1.3, r: 1.7 } };
    }
    // a small wall lamp by a door (a jelly jar under a hood); returns its light
    function porchLampS(out, x, Y, z, tag) {
      boxX(out, x - 0.08, x + 0.08, Y, Y + 0.05, z - 0.14, z + 0.14, 'iron', tag + '.plate');
      boxX(out, x - 0.1, x + 0.1, Y + 0.04, Y + 0.24, z + 0.06, z + 0.12, 'iron', tag + '.hood');
      boxX(out, x - 0.07, x + 0.07, Y + 0.07, Y + 0.21, z - 0.12, z + 0.06, 'lampW', tag + '.lens', { em: 'lamp' });
      return { id: tag, at: [x, Y + 0.14, z - 0.03], kind: LAMP_KINDS.porch.kind, fixture: LAMP_KINDS.porch.fixture, colour: LAMP_KINDS.porch.colour, light: { p: [x, Y + 0.3, z - 0.25], c: LAMP_KINDS.porch.colour, I: 1.0, r: 1.8 } };
    }
    // a gable roof with its ridge east-west: south slope from (ys, zs) to (yr, zr), north slope from (yr, zr) to (yn, zn),
    // x from x0 to x1 (the rakes); returns nothing
    function roofEW(out, x0, x1, ys, zs, yr, zr, yn, zn, mat, tex, tagP) {
      Fx(out, [[x0, ys, zs], [x1, ys, zs], [x1, yr, zr], [x0, yr, zr]], mat, 0.05, (tagP || 'roof') + '.south', { hint: [0, ys - yr, zr - zs], tex, uvMode: 'auto' });
      Fx(out, [[x0, yn, zn], [x1, yn, zn], [x1, yr, zr], [x0, yr, zr]], mat, -0.1, (tagP || 'roof') + '.north', { hint: [0, yn - yr, zr - zn], tex, uvMode: 'auto' });
    }
    // a gable roof with its ridge north-south: the west slope (+x) from (xw, zw) to the ridge (xr, zr), the east slope to (xe, ze);
    // bias (optional, ramp steps) darkens (< 0) or lightens the whole roof
    function roofNS(out, y0, y1, xw, zw, xr, zr, xe, ze, mat, tex, tagP, bias) {
      bias = bias || 0;
      Fx(out, [[xw, y0, zw], [xw, y1, zw], [xr, y1, zr], [xr, y0, zr]], mat, -0.05 + bias, (tagP || 'roof') + '.west', { hint: [xw - xr, 0, zr - zw], tex, uvMode: 'auto' });
      Fx(out, [[xe, y0, ze], [xe, y1, ze], [xr, y1, zr], [xr, y0, zr]], mat, 0.0 + bias, (tagP || 'roof') + '.east', { hint: [xe - xr, 0, zr - ze], tex, uvMode: 'auto' });
    }
    // a triangle or polygon on the plane y = Y facing south
    const southPoly = (out, Y, pts, mat, b, tag, tex) => Fx(out, pts.map(p => [p[0], Y, p[1]]), mat, b, tag, { hint: HINT.S, tex, uvMode: 'wall' });
    const northPoly = (out, Y, pts, mat, b, tag, tex) => Fx(out, pts.map(p => [p[0], Y, p[1]]), mat, b, tag, { hint: HINT.N, tex, uvMode: 'wall' });
    const xPoly = (out, X, s, pts, mat, b, tag, tex) => Fx(out, pts.map(p => [X, p[0], p[1]]), mat, b, tag, { hint: [s, 0, 0], tex, uvMode: 'wall' });
    // a cut wall for the walk-in sprite: a box from the floor to the cut, with gaps (each [a, b] along the wall)
    function cutWallX(out, x0, x1, y0, y1, z0, z1, mat, gaps, tag) {   // runs along x
      let a = x0; for (const g of (gaps || []).slice().sort((p, q) => p[0] - q[0])) { if (g[0] > a) boxX(out, a, g[0], y0, y1, z0, z1, mat, tag || 'wall.cut'); a = Math.max(a, g[1]); }
      if (x1 > a) boxX(out, a, x1, y0, y1, z0, z1, mat, tag || 'wall.cut');
    }
    function cutWallY(out, x0, x1, y0, y1, z0, z1, mat, gaps, tag) {   // runs along y
      let a = y0; for (const g of (gaps || []).slice().sort((p, q) => p[0] - q[0])) { if (g[0] > a) boxX(out, x0, x1, a, g[0], z0, z1, mat, tag || 'wall.cut'); a = Math.max(a, g[1]); }
      if (y1 > a) boxX(out, x0, x1, a, y1, z0, z1, mat, tag || 'wall.cut');
    }
    const M = (faces) => { const o = {}; for (const k of new Set(faces.map(f => f.mat))) { if (!RAMPS[k] && !(NF.RAMPS && NF.RAMPS[k])) throw new Error('NmcWHBase: no ramp "' + k + '"'); o[k] = { ramp: (RAMPS[k] || NF.RAMPS[k]).slice() }; } return o; };
    return { Fx, boxX, HINT, southQuad, floorQuad, windowS, doorS, signS, gooseneckS, porchLampS, roofEW, roofNS, southPoly, northPoly, xPoly, cutWallX, cutWallY, M, stick: NF.helpers.stick, cyl: NF.helpers.cyl };
  }

  const API = { VERSION, RAMPS, TEX, make, fr1, hash2 };
  root.NmcWHBase = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
