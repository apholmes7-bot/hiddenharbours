/* NINE MILE CREEK TRADES KIT: SHARED PARTS (globalThis.NmcTradeParts), 1.2.0, 2026-12-05 (1.0.0 2026-12-03).
   The colours, textures and small assemblies the three trades kits share: the vehicle dealer
   (nmcVehicleDealer.js), the industrial vehicle yard (nmcIndustrialYard.js) and the gym (nmcGym.js).

   Like the community hall kit (nmc-community-hall-kit/nmcCommunityHall.js), nothing here rasterises. Every piece is a
   face model drawn THROUGH the fish plant kit (nmc-fish-plant-kit/nmcFishPlant.js): the same camera (32 px = 1 m,
   40 deg, dir 4 shows local +Y), the same light (CoastalPass.light: banded flat tones, no dither, no keyline) and
   the same bake sky as every Nine Mile Creek sheet. Load order: weatherSky.js, coastalPass.js, nmcFishPlant.js,
   this file, tradeLight.js, then the kits; each kit's install(NmcFishPlant, NmcTradeParts) registers its pieces, and the
   bake renders each through NmcTradeLight.render.

   COLOUR: no new colour. Every ramp below is copied verbatim from the set pieces kit (nmcSetPieces.js 1.4.0) or,
   for the four floors, the community hall kit (1.0.0); boardRim is the board ramp's own colours one step down. A ramp is
   six flat steps; the light picks one per pixel.

   THE FRAME (the plant kit's): local +Y is the show face (toward the camera at dir 4), +Z up, and at dir 4 local +X
   draws to the screen's LEFT. Every piece stands on its pivot, the projection of local (0, 0, 0). */
(function (root) {
  'use strict';
  const VERSION = '1.2.0';
  const fr1 = (x, p) => ((x / p) % 1 + 1) % 1;
  const hash2 = (a, b) => { let h = Math.imul(a + 7, 374761393) ^ Math.imul(b + 3, 668265263); h = Math.imul(h ^ (h >>> 13), 1274126177); return (h ^ (h >>> 16)) >>> 0; };

  // ---- ramps, verbatim. Set pieces kit 1.4.0 unless marked (hall) = community hall kit 1.0.0.
  const RAMPS = {
    siding: ['#5c615e', '#7a7f7a', '#979b95', '#b3b6ae', '#cbccc2', '#dedfd4'],
    orange: ['#5b2a0f', '#7d3a13', '#a14f1b', '#c16827', '#d88338', '#e69e52'],
    brown: ['#2b1b12', '#3c2619', '#4f3323', '#63412c', '#775238', '#8b6446'],
    tan: ['#5d4a28', '#786034', '#957a43', '#b09454', '#c7ab67', '#d8bf7d'],
    trim: ['#565b58', '#737872', '#90948d', '#adb0a7', '#c7c9bf', '#dcddd2'],
    alum: ['#474d50', '#5d6468', '#767d80', '#8f9699', '#a8aeb0', '#bfc4c5'],
    glass: ['#0f191e', '#15232a', '#1d2f38', '#293e48', '#394f5a', '#4e656e'],
    wood: ['#2c2823', '#3d3730', '#524a40', '#6a6153', '#837966', '#9d937e'],
    ptwood: ['#3a3322', '#4f462e', '#665b3b', '#7d7049', '#948659', '#aa9b6b'],
    iron: ['#19262b', '#26383d', '#3a4d50', '#516566', '#687d79', '#899790'],
    rust: ['#2b1c15', '#43271a', '#5d331f', '#774325', '#90562e', '#a66a3c'],
    tyre: ['#111213', '#191b1d', '#222527', '#2c2f32', '#373b3e', '#43474a'],
    conc: ['#51524c', '#686962', '#7f8077', '#96978c', '#acada0', '#bfbfb2'],
    galv: ['#4b5155', '#61686c', '#7a8185', '#94999d', '#adb2b5', '#c4c8ca'],
    yellow: ['#473710', '#685115', '#8c6d1b', '#ad8925', '#c9a334', '#dcb94f'],
    hose: ['#101112', '#17191a', '#1f2123', '#282b2d', '#323537', '#3e4143'],
    chrome: ['#3a4144', '#566064', '#76838a', '#98a5ab', '#bcc6ca', '#dde3e5'],
    tote: ['#0d2136', '#142f4c', '#1d3f65', '#28517f', '#35659a', '#4b7db4'],
    propane: ['#5b605f', '#777c7a', '#939794', '#aeb1ad', '#c6c8c3', '#d9dad5'],
    red: ['#3a1b19', '#53251f', '#6e3226', '#894130', '#a2553d', '#b96b51'],
    green: ['#132a1d', '#1b3a29', '#244c35', '#2f6043', '#3b7452', '#4b8963'],
    board: ['#55503e', '#6d674f', '#877f62', '#a09776', '#b9ae8c', '#cfc3a2'],
    boardRim: ['#55503e', '#55503e', '#6d674f', '#877f62', '#a09776', '#b9ae8c'],   // a sign board's frame: the board's own tones one step down, never a dark border
    lampW: ['#5c5a4a', '#8e8a6c', '#bcb690', '#ddd7b0', '#f2edcf', '#fffbea'],
    roofAsph: ['#1e2124', '#2a2e31', '#373b3e', '#44494b', '#52575a', '#62676a'],
    shake: ['#3e3a33', '#524d44', '#686256', '#7e7768', '#948c7b', '#a9a08d'],
    navy: ['#0f1a2a', '#16253a', '#1f324d', '#2a4262', '#375478', '#48688e'],
    canvasB: ['#10283d', '#173856', '#214a6f', '#2d5d88', '#3c719f', '#5287b5'],
    canvasG: ['#15291f', '#1d392b', '#274b38', '#325e46', '#3f7255', '#528667'],
    chalk: ['#141816', '#1b201d', '#232925', '#2c332e', '#363e38', '#424b44'],
    flagR: ['#4a0e10', '#6e1416', '#951c1e', '#b72628', '#d23536', '#e45250'],
    asphalt: ['#1d2024', '#272a2e', '#313539', '#3c4044', '#484c50', '#55595d'],
    lineY: ['#6a5412', '#8a6c17', '#a9851e', '#c49d29', '#d8b23d', '#e6c457'],
    lineW: ['#8a8c89', '#a3a5a1', '#babcb7', '#cfd0cb', '#dfe0db', '#ededea'],
    brick: ['#46211a', '#5c2c22', '#73392b', '#8a4735', '#a05741', '#b3694f'],
    cast: ['#16181a', '#1e2124', '#272b2e', '#31363a', '#3c4246', '#495055'],
    bronze: ['#3a2a14', '#4e391b', '#634922', '#795a2b', '#8f6c36', '#a47f44'],
    rope: ['#3f3322', '#54442c', '#6a5737', '#806a44', '#967e53', '#ab9264'],
    rubber: ['#1b1f1d', '#232826', '#2c3230', '#363d3a', '#414945', '#4d5651'],          // (hall)
    lino: ['#4d4a3c', '#646050', '#7c7765', '#948e7a', '#aba58f', '#bfb9a3'],            // (hall)
    tile: ['#5f6566', '#7a8182', '#959c9c', '#afb5b4', '#c6cbc9', '#d9dddb'],            // (hall)
    maple: ['#4f3f27', '#6a5433', '#866b41', '#a08250', '#b89961', '#cdae74'],           // (hall)
  };

  // ---- textures: (u, v) in metres on the face -> a band offset (0 or -1). Every line is a whole number of pixels wide and
  //      every repeat a whole number of pixels long at the bake's own facing (dir 4, 32 px a metre): PU is one pixel across
  //      the screen, PV one pixel up a wall (cos 40 of a pixel's metre), PF one pixel into a floor (sin 40). A line narrower
  //      than a pixel lands on some rows and misses others, and that broken line is the speckle the look rules forbid. No
  //      texture here is a field of dots: the pegboard is plain, its hooks and keys carry it.
  const PU = 1 / 32, PV = 1 / (32 * Math.cos(40 * Math.PI / 180)), PF = 1 / (32 * Math.sin(40 * Math.PI / 180));
  const line = (x, pitch, w) => fr1(x, pitch) < w / pitch;   // a w-wide line every pitch, both in metres
  const TEX = {
    sheet: (u, v) => { const c = Math.floor(u / (27 * PU)); if (line(u, 27 * PU, 2 * PU)) return -1; if (line(u, 9 * PU, PU)) return -1; return hash2(c, 11) % 17 === 0 ? -1 : 0; },
    seam: (u, v) => { if (line(u, 19 * PU, PU)) return -1; const c = Math.floor(u / (19 * PU)), h = hash2(c, 5) % 29; return h < 2 ? -1 : 0; },
    block: (u, v) => { const row = Math.floor(v / (5 * PV)); return line(v, 5 * PV, PV) || line(u + (row & 1) * 6 * PU, 12 * PU, PU) ? -1 : 0; },
    slats: (u, v) => line(v, 3 * PV, PV) ? -1 : 0,
    slab: (u, v) => { if (line(u, 96 * PU, PU) || line(v, 62 * PF, PF)) return -1; const h = hash2(Math.floor(u / (24 * PU)), Math.floor(v / (16 * PF))) % 37; return h === 0 ? -1 : 0; },
    louvre: (u, v) => line(v, 3 * PV, PV) ? -1 : 0,
    clap: (u, v) => line(v, 4 * PV, PV) ? -1 : 0,
    brick: (u, v) => { const row = Math.floor(v / (4 * PV)); return line(v, 4 * PV, PV) || line(u + (row & 1) * 4 * PU, 8 * PU, PU) ? -1 : 0; },
    tile: (u, v) => line(u, 10 * PU, PU) || line(v, 6 * PF, PF) ? -1 : 0,
    chequer: (u, v) => (Math.floor(u / (10 * PU)) + Math.floor(v / (6 * PF))) & 1 ? -1 : 0,
    strip: (u) => line(u, 3 * PU, PU) ? -1 : 0,
    boards: (u, v) => line(v, 5 * PV, PV) ? -1 : 0,
    tread: (u, v) => line(u, 4 * PU, 2 * PU) ? -1 : 0,
    peg: () => 0,
    roll: (u, v) => line(v, 22 * PV, PV) ? -1 : 0,
    mirror: (u, v) => { const d = fr1(u + v * 0.6, 1.4); return d < 0.07 || (d > 0.11 && d < 0.15) ? 0 : -1; },
  };

  // ---- uv on a quad: u along its first edge, v along its last, in metres (the plant kit's tq, verbatim in behaviour)
  function uvOf(v) { const A = v[0], B = v[1], D = v[v.length - 1], du = [B[0] - A[0], B[1] - A[1], B[2] - A[2]], dv = [D[0] - A[0], D[1] - A[1], D[2] - A[2]];
    const Lu = Math.hypot(du[0], du[1], du[2]) || 1, Lv = Math.hypot(dv[0], dv[1], dv[2]) || 1;
    return v.map(p => { const q = [p[0] - A[0], p[1] - A[1], p[2] - A[2]]; return [(q[0] * du[0] + q[1] * du[1] + q[2] * du[2]) / Lu, (q[0] * dv[0] + q[1] * dv[1] + q[2] * dv[2]) / Lv]; }); }

  // ---- lamp kinds (the 12-05 rulings on night light): each lamp's sidecar entry carries its kind and a colour for the game's
  //      light. Nothing here is painted: the game casts the light. ERAS: rustic, mid, contemporary (a building's age and look).
  const LAMP_KINDS = {
    sodium: { kind: 'high-pressure sodium', colour: '#ff9d4a' },
    halide: { kind: 'metal halide', colour: '#e4ecff' },
    led: { kind: 'LED', colour: '#f0f3f7' },
    fluorescent: { kind: 'fluorescent', colour: '#e2f4e0' },
    incandescent: { kind: 'incandescent', colour: '#ffcf8a' },
  };
  const ERAS = ['rustic', 'mid', 'contemporary'];
  // a lamp's sidecar entry: where it is, what fitting it is, its kind and colour; every lamp is a SceneLight that casts shadows
  function lamp(id, at, fitting, kind) { const K = LAMP_KINDS[kind]; if (!K) throw new Error('NmcTradeParts: no lamp kind "' + kind + '"');
    return { id, at, fitting, kind: K.kind, colour: K.colour, castsShadows: true }; }

  function make(NF) {
    if (!NF || !NF.helpers) throw new Error('NmcTradeParts.make needs NmcFishPlant (load nmcFishPlant.js first)');
    const { F, box, stick, cyl } = NF.helpers;
    const mats = (faces) => { const M = {}; for (const k of new Set(faces.map(f => f.mat))) { if (!RAMPS[k]) throw new Error('NmcTradeParts: no ramp "' + k + '"'); M[k] = { ramp: RAMPS[k].slice() }; } return M; };
    // a textured face: tex is a TEX name. Walls (wall: true) take their lines from the height, so courses run level round a corner.
    function FX(out, v, mat, b, tag, tex, em, wall) { F(out, v, mat, b, tag, em || null, tex ? { uv: wall ? v.map(p => [p[0] + p[1], p[2]]) : uvOf(v), tex: TEX[tex] } : null); }
    // a flat panel on y = yp (s = 1 faces +y) or x = xp (s = 1 faces +x), with an optional texture and emitter
    function pY(out, yp, s, x0, x1, z0, z1, mat, b, tag, tex, em) { FX(out, s > 0 ? [[x1, yp, z0], [x0, yp, z0], [x0, yp, z1], [x1, yp, z1]] : [[x0, yp, z0], [x1, yp, z0], [x1, yp, z1], [x0, yp, z1]], mat, b, tag, tex, em); }
    function pX(out, xp, s, y0, y1, z0, z1, mat, b, tag, tex, em) { FX(out, s > 0 ? [[xp, y0, z0], [xp, y1, z0], [xp, y1, z1], [xp, y0, z1]] : [[xp, y1, z0], [xp, y0, z0], [xp, y0, z1], [xp, y1, z1]], mat, b, tag, tex, em); }
    function flat(out, x0, x1, y0, y1, z, mat, b, tag, tex, em) { FX(out, [[x0, y0, z], [x1, y0, z], [x1, y1, z], [x0, y1, z]], mat, b, tag, tex, em); }
    // a box whose sides carry a texture (the top optionally another)
    function boxX(out, x0, x1, y0, y1, z0, z1, mat, tag, tex, topTex, wall) {
      FX(out, [[x0, y0, z0], [x1, y0, z0], [x1, y0, z1], [x0, y0, z1]], mat, -0.15, tag, tex, null, wall); FX(out, [[x1, y1, z0], [x0, y1, z0], [x0, y1, z1], [x1, y1, z1]], mat, 0.15, tag, tex, null, wall);
      FX(out, [[x1, y0, z0], [x1, y1, z0], [x1, y1, z1], [x1, y0, z1]], mat, 0, tag, tex, null, wall); FX(out, [[x0, y1, z0], [x0, y0, z0], [x0, y0, z1], [x0, y1, z1]], mat, -0.3, tag, tex, null, wall);
      FX(out, [[x0, y0, z1], [x1, y0, z1], [x1, y1, z1], [x0, y1, z1]], mat, 0.1, tag, topTex === undefined ? tex : topTex); }
    // a wheel or a disc whose axle runs along x: a tread of n quads, two side faces, and a hub on each side
    function wheelX(out, cx, cy, cz, r, w, n, mat, hubMat, hubR, tag, tex) {
      const x0 = cx - w / 2, x1 = cx + w / 2, P = (x, a, rr) => [x, cy + rr * Math.cos(a), cz + rr * Math.sin(a)];
      for (let k = 0; k < n; k++) { const a = (k + 0.5) / n * 2 * Math.PI, b = (k + 1.5) / n * 2 * Math.PI, v = [P(x0, a, r), P(x1, a, r), P(x1, b, r), P(x0, b, r)];
        F(out, v, mat, Math.sin(a) > 0.3 ? 0.1 : Math.sin(a) < -0.3 ? -0.2 : 0, tag, null, tex ? { uv: [[0, a * r], [w, a * r], [w, b * r], [0, b * r]], tex: TEX[tex] } : null); }
      for (const [x, s] of [[x0, -1], [x1, 1]]) { const ring = []; for (let k = 0; k < n; k++) ring.push(P(x, (k + 0.5) / n * 2 * Math.PI, r)); F(out, s > 0 ? ring : ring.slice().reverse(), mat, -0.1, tag);
        if (hubMat && hubR) { const hub = [], xh = x + s * 0.012; for (let k = 0; k < n; k++) hub.push(P(xh, (k + 0.5) / n * 2 * Math.PI, hubR)); F(out, s > 0 ? hub : hub.slice().reverse(), hubMat, 0, tag + '.hub'); } }
    }
    // the same, axle along y (a plate on a plate tree, a fan's disc seen face on from the camera)
    function wheelY(out, cx, cy, cz, r, w, n, mat, hubMat, hubR, tag) {
      const y0 = cy - w / 2, y1 = cy + w / 2, P = (y, a, rr) => [cx + rr * Math.cos(a), y, cz + rr * Math.sin(a)];
      for (let k = 0; k < n; k++) { const a = (k + 0.5) / n * 2 * Math.PI, b = (k + 1.5) / n * 2 * Math.PI; F(out, [P(y0, a, r), P(y1, a, r), P(y1, b, r), P(y0, b, r)], mat, Math.sin(a) > 0.3 ? 0.1 : -0.1, tag); }
      for (const [y, s] of [[y0, -1], [y1, 1]]) { const ring = []; for (let k = 0; k < n; k++) ring.push(P(y, (k + 0.5) / n * 2 * Math.PI, r)); F(out, ring, mat, s > 0 ? 0.12 : -0.1, tag);
        if (hubMat && hubR) { const hub = [], yh = y + s * 0.012; for (let k = 0; k < n; k++) hub.push(P(yh, (k + 0.5) / n * 2 * Math.PI, hubR)); F(out, hub, hubMat, s > 0 ? 0.1 : -0.1, tag + '.hub'); } }
    }
    // a gooseneck lamp on a wall whose outward normal is +y*s: an arm up from the mount, out over the sign, a shade, a lens
    // that emits (em 'lamp'). Returns the lens point, for the light list (every lamp is a SceneLight that casts shadows).
    function goose(out, x, yW, zM, s, reach, tag) {
      const r = reach || 0.62, A = [x, yW, zM], B = [x, yW + s * 0.14, zM + 0.28], C = [x, yW + s * r * 0.62, zM + 0.4], D = [x, yW + s * r, zM + 0.3];
      box(out, x - 0.07, x + 0.07, s > 0 ? yW : yW - 0.04, s > 0 ? yW + 0.04 : yW, zM - 0.08, zM + 0.08, 'cast', tag + '.plate');
      stick(out, A, B, 0.055, 'cast', tag + '.arm'); stick(out, B, C, 0.055, 'cast', tag + '.arm'); stick(out, C, D, 0.055, 'cast', tag + '.arm');
      cyl(out, D[0], D[1], D[2] - 0.16, D[2] + 0.02, 0.17, 0.06, 8, 'cast', tag + '.shade');
      box(out, x - 0.13, x + 0.13, D[1] - 0.13, D[1] + 0.13, D[2] - 0.27, D[2] - 0.15, 'lampW', tag + '.lens', { em: 'lamp' });
      return [D[0], D[1], D[2] - 0.22];
    }
    // the same lamp for a wall facing +x*s (the cutaway's side walls, the pole sign's other face is a second goose)
    function gooseX(out, xW, y, zM, s, reach, tag) {
      const r = reach || 0.62, A = [xW, y, zM], B = [xW + s * 0.14, y, zM + 0.28], C = [xW + s * r * 0.62, y, zM + 0.4], D = [xW + s * r, y, zM + 0.3];
      stick(out, A, B, 0.055, 'cast', tag + '.arm'); stick(out, B, C, 0.055, 'cast', tag + '.arm'); stick(out, C, D, 0.055, 'cast', tag + '.arm');
      cyl(out, D[0], D[1], D[2] - 0.16, D[2] + 0.02, 0.17, 0.06, 8, 'cast', tag + '.shade');
      box(out, D[0] - 0.13, D[0] + 0.13, y - 0.13, y + 0.13, D[2] - 0.27, D[2] - 0.15, 'lampW', tag + '.lens', { em: 'lamp' });
      return [D[0], D[1], D[2] - 0.22];
    }
    // a sign board ON a wall facing +y*s: a frame proud of the wall and a blank board the game letters ('words.<id>')
    // faceMat: the board's own material ('board', a painted board, by default; 'lineW' for a backlit plastic face)
    function board(out, words, id, x0, x1, yW, z0, z1, s, frameMat, note, faceMat) {
      const d = 0.09, yf = yW + s * d, ya = Math.min(yW, yf), yb = Math.max(yW, yf);
      box(out, x0 - 0.07, x1 + 0.07, ya, yb, z0 - 0.07, z1 + 0.07, frameMat || 'trim', id + '.frame');
      const yb2 = yW + s * (d + 0.006), NB = s > 0 ? [[x1, yb2, z0], [x0, yb2, z0], [x0, yb2, z1], [x1, yb2, z1]] : [[x0, yb2, z0], [x1, yb2, z0], [x1, yb2, z1], [x0, yb2, z1]];
      F(out, NB.slice(), faceMat || 'board', 0.25, 'words.' + id);
      words.push({ id: 'words.' + id, text: '', corners: s > 0 ? NB.slice().reverse() : NB.slice(), note: note || 'blank: the game letters it' });
    }
    // the same on a wall facing +x*s
    function boardX(out, words, id, y0, y1, xW, z0, z1, s, frameMat, note) {
      const d = 0.09, xf = xW + s * d, xa = Math.min(xW, xf), xb = Math.max(xW, xf);
      box(out, xa, xb, y0 - 0.07, y1 + 0.07, z0 - 0.07, z1 + 0.07, frameMat || 'trim', id + '.frame');
      const x2 = xW + s * (d + 0.006), NB = s > 0 ? [[x2, y0, z0], [x2, y1, z0], [x2, y1, z1], [x2, y0, z1]] : [[x2, y1, z0], [x2, y0, z0], [x2, y0, z1], [x2, y1, z1]];
      F(out, NB.slice(), 'board', 0.1, 'words.' + id);
      words.push({ id: 'words.' + id, text: '', corners: NB.slice(), note: note || 'blank: the game letters it' });
    }
    // a frame round an opening (x0..x1, z0..z1) in a wall facing +y at yW: jambs, a head and, with sill, a sill; t wide, d proud.
    // Bars, not one box with its face left off: a box like that leaves its back face flush with the wall to z-fight there.
    function frameY(out, x0, x1, z0, z1, yW, t, d, mat, tag, sill) {
      const o = { noFront: true }, ya = yW, yb = yW + d;
      box(out, x0 - t, x0, ya, yb, z0, z1, mat, tag, o); box(out, x1, x1 + t, ya, yb, z0, z1, mat, tag, o); box(out, x0 - t, x1 + t, ya, yb, z1, z1 + t, mat, tag, o);
      if (sill) box(out, x0 - t, x1 + t, ya, yb, z0 - t, z0, mat, tag, o);
    }
    // points along a hanging line between A and B (a parabola close enough to a catenary at these sags)
    function sag(A, B, drop, n) { const pts = []; for (let k = 0; k <= n; k++) { const t = k / n; pts.push([A[0] + (B[0] - A[0]) * t, A[1] + (B[1] - A[1]) * t, A[2] + (B[2] - A[2]) * t - 4 * drop * t * (1 - t)]); } return pts; }
    function wire(out, pts, w, mat, tag) { for (let k = 0; k + 1 < pts.length; k++) stick(out, pts[k], pts[k + 1], w, mat, tag); }
    // chain-link on the plane y = yp between x0..x1, z0..z1: a diamond lattice of wires (the mesh is open: no panel face)
    function chainY(out, yp, x0, x1, z0, z1, pitch, tag) {
      const p = pitch || 0.45, h = z1 - z0, w = 0.042;
      for (let c = x0 - h; c < x1; c += p) { // lines rising to the right (x up with z) and to the left
        for (const sgn of [1, -1]) { let xa = sgn > 0 ? c : c + h, za = z0, xb = sgn > 0 ? c + h : c, zb = z1;
          // clip to x0..x1
          const clip = (xa, za, xb, zb) => { const t0 = (x0 - xa) / (xb - xa), t1 = (x1 - xa) / (xb - xa); let lo = 0, hi = 1; if (xb > xa) { lo = Math.max(lo, t0); hi = Math.min(hi, t1); } else { lo = Math.max(lo, t1); hi = Math.min(hi, t0); } return lo < hi ? [[xa + (xb - xa) * lo, za + (zb - za) * lo], [xa + (xb - xa) * hi, za + (zb - za) * hi]] : null; };
          const seg = clip(xa, za, xb, zb); if (seg) stick(out, [seg[0][0], yp, seg[0][1]], [seg[1][0], yp, seg[1][1]], w, 'galv', tag); } }
    }
    // a seeded pick, so racks and stacks vary without a random state (deterministic, ADR rule 5)
    const pick = (a, b, n) => hash2(a, b) % n;
    return { F, box, stick, cyl, FX, pY, pX, flat, boxX, wheelX, wheelY, goose, gooseX, board, boardX, frameY, sag, wire, chainY, pick, mats, hash2 };
  }

  const API = { VERSION, RAMPS, TEX, LAMP_KINDS, ERAS, lamp, make };
  root.NmcTradeParts = API;
  if (typeof module !== 'undefined' && module.exports) module.exports = API;
})(typeof globalThis !== 'undefined' ? globalThis : this);
