/* RICE POINT, GROUP A: THE WHARF AND THE HARBOUR WORKS (globalThis.RptHarbour).
   The pieces the Rice Point key scenes name with kit "RptHarbour" (docs/design/rpt-key-scenes/rpt-key-scenes.json), drawn on
   NmcStores' builder (plaza-stores/nmcStores.js) and rasterised by CoastalPass like every Nine Mile Creek building. Load
   nmc-set-pieces-kit/lib/weatherSky.js, nmc-set-pieces-kit/lib/coastalPass.js and plaza-stores/nmcStores.js first.

   Each piece stands square to the grid (the owner's ruling of 12-05: one view for the whole game, buildings showing the roof and
   one front, as the Nine Mile Creek buildings do; only the wharf deck, crib face and fender run follow the wharf's 28 degree
   face). +e east, +n north, z up from the piece's ground point (the key-scene row's place), the front to -n, where the fixed
   camera (orthographic, 40 degrees, looking north, 32 px = 1 m) sees it with the roof. The door and the word board of every
   building are on that front. The deck, crib face and fender are tiling pieces: drawn in their run's own frame and turned onto
   the wharf by the row's rpt.rotDeg through turn() and o.rot (see "the wharf's tiling pieces" below).

   The look: no keyline, no dither, flat stepped tones (each material a ramp of six; a face is one step, its texture moves
   whole boards or courses one step). Windows are single panes with no cross frame (marine windows). Lit by night a pane
   shows three warm steps, never one pale block: a blind's shadow across its head (b -1), the room (b 0), and the lamp-lit
   middle (b +1), the CoastalPass window emitter turning those into WARM 3, 4 and 5. The night picture is that glass and nothing
   else. A word board on each building has gooseneck lamps over it (letters one art pixel per pixel, no border); the game lights
   each lamp from the piece's lamp list.

   Pieces:  bollard . wireReel . gearStore . iceHouse . iceChute . harbourOffice . netLoft . weighShed . derrick
   Tiles:   deck . cribFace . fender
   Every piece's size, foot, anchor and walk outline are in KINDS below and in its gameplay sidecar. */
(function (root) {
  'use strict';
  const NS = root.NmcStores; if (!NS) throw new Error('rptHarbour.js: load plaza-stores/nmcStores.js first');
  const { md, hsh, TEX, F, box, flat, stick, cyl, wall, fbox, lamp, textW, FONT } = NS.lib, B = NS.B, fl = Math.floor;
  const DEG = Math.PI / 180, r3 = (v) => Math.round(v * 1000) / 1000;

  // ---- ramps, dark to light: weathered wood, paint and iron of a working harbour ------------------------------------------------------
  Object.assign(NS.RAMP, {
    rptShingle: ['#4b4843', '#5c5852', '#6e6a63', '#817c74', '#948f86', '#a6a198'],   // cedar shingles gone grey
    rptBoardG: ['#4a4a45', '#5b5b55', '#6d6d66', '#807f78', '#93928a', '#a5a49c'],    // board and batten, weathered
    rptOchre: ['#4e1e15', '#64281c', '#7b3324', '#913f2d', '#a54d38', '#b65e47'],     // red ochre clapboard
    rptWhite: ['#7d8280', '#979c99', '#b0b4b0', '#c7cac5', '#d9dbd6', '#e8e9e4'],     // white paint, salted
    rptGreen: ['#1f3328', '#294133', '#344f3f', '#405f4b', '#4e7059', '#5e8168'],     // dark green trim and doors
    rptTrim: ['#7a7f7c', '#949895', '#adb1ad', '#c4c7c2', '#d6d8d3', '#e5e6e1'],
    rptRoof: ['#2f3133', '#3b3d3f', '#47494b', '#545658', '#626466', '#717375'],      // asphalt shingle
    rptGalv: ['#59605f', '#6c7372', '#808786', '#959b9a', '#a9afad', '#bcc1bf'],      // galvanised iron
    rptRust: ['#4a2a18', '#5f361f', '#764428', '#8c5432', '#a0653e', '#b2774c'],
    rptCreo: ['#2b241e', '#352d25', '#40372e', '#4c4137', '#594d41', '#665a4c'],      // creosoted timber
    rptIron: ['#1e2124', '#272b2e', '#313539', '#3c4145', '#484d52', '#555b60'],
    rptBoard: ['#d8d2c0', '#e2ddcc', '#ebe7d8', '#f1eee2', '#f6f4ec', '#faf9f4'],    // a sign board, painted white
    rptInk: ['#141618', '#1b1e21', '#22262a', '#2a2f33', '#33393e', '#3d4449'],       // sign lettering
    rptConc: ['#5a5a55', '#6c6c66', '#7f7f78', '#92928a', '#a5a59c', '#b6b6ad'],
    rptWarp: ['#1d2022', '#262a2d', '#303538', '#3b4044', '#474c50', '#53595d'],      // trawl warp, greased wire
  });
  Object.assign(TEX, {
    rptCourses: (u, v) => { const row = fl(v / 0.3), uu = u + (row & 1) * 0.25; if (md(v, 0.3) < 0.06) return -1; return md(uu, 0.5) < 0.04 ? -1 : 0; },
    rptClap: (u, v) => md(v, 0.3) < 0.06 ? -1 : 0,
    rptBatten: (u, v) => { const m = md(u, 0.6); return m < 0.07 ? 1 : m < 0.1 ? -1 : 0; },
    rptVBoard: (u, v) => md(u, 0.25) < 0.04 ? -1 : 0,
    rptCorr: (u, v) => md(u, 0.6) < 0.08 ? -1 : 0,
    rptRoofT: (u, v) => md(v, 0.45) < 0.07 ? -1 : 0,
    rptPlank: (u, v) => md(u, 0.2) < 0.025 ? -1 : 0,
    rptPanel: (u, v) => (md(u, 0.4) < 0.025 || md(v, 0.6) < 0.025) ? -1 : 0,
  });

  // ---- turning what a builder drew about its ground point, from the wharf frame onto the grid ------------------------------------------
  /* faces and lamps hold P(e, n, z) = [-e, -n, z]; a turn about z is the same matrix in those coordinates */
  function turn(C, f0, l0, s0, deg) { const a = (deg || 0) * DEG, c = Math.cos(a), s = Math.sin(a); if (!a) return;
    const R = (p) => { const x = p[0], y = p[1]; p[0] = x * c - y * s; p[1] = x * s + y * c; };
    for (let i = f0; i < C.out.length; i++) for (const p of C.out[i].v) R(p);
    for (let i = l0; i < C.lamps.length; i++) R(C.lamps[i].p);
    for (let i = s0; i < C.st.length; i++) { const q = C.st[i]; for (const k of ['at', 'stand']) if (q[k]) { const e = q[k][0], n = q[k][1]; q[k] = [r3(e * c - n * s), r3(e * s + n * c), q[k][2]]; } }
    if (C.door && !C.door.turned) { const e = C.door.e, n = C.door.n; C.door.e = r3(e * c - n * s); C.door.n = r3(e * s + n * c); C.door.turned = true; } }
  const begin = (C) => [C.out.length, C.lamps.length, C.st.length];
  /* textures are named in the builders; the rasteriser wants the function */
  const end = (C, mark) => { for (let i = mark[0]; i < C.out.length; i++) { const f = C.out[i]; if (typeof f.tex === 'string') { if (!TEX[f.tex]) throw new Error('rptHarbour: no texture ' + f.tex); f.tex = TEX[f.tex]; } }
    turn(C, mark[0], mark[1], mark[2], C.s.o.rot != null ? +C.s.o.rot : 0); };

  // ---- parts ---------------------------------------------------------------------------------------------------------------------------
  /* a gable roof over [e0,e1] x [n0,n1] from the eave z0 to the ridge z1, the ridge along 'e' or 'n'; ov the overhang; its
     sloped faces carry tex in (along the ridge, up the slope) */
  function roof(C, e0, e1, n0, n1, z0, z1, along, mat, tex, ov, o) { o = o || {}; const t = 0.12, lift = 0.05, tk = 0.03, dz = 0.02; z0 += lift; z1 += lift;   // lifted clear of the wall heads
    if (along === 'e') { const nm = (n0 + n1) / 2, a0 = e0 - ov, a1 = e1 + ov, s = (z1 - z0) / ((n1 - n0) / 2), b0 = n0 - ov, b1 = n1 + ov, zb0 = z0 - ov * s, zb1 = z0 - ov * s;
      const L = Math.hypot(nm - b0, z1 - zb0);
      F(C, [[a0, b0, zb0], [a1, b0, zb0], [a1, nm, z1], [a0, nm, z1]], mat, { tag: 'roof.south', tex, uv: [[a0, 0], [a1, 0], [a1, L], [a0, L]] });
      F(C, [[a1, b1, zb1], [a0, b1, zb1], [a0, nm, z1], [a1, nm, z1]], mat, { tag: 'roof.north', tex, uv: [[-a1, 0], [-a0, 0], [-a0, L], [-a1, L]] });
      F(C, [[a0, b0 + tk, zb0 - t], [a1, b0 + tk, zb0 - t], [a1, b0 + tk, zb0 - dz], [a0, b0 + tk, zb0 - dz]], o.fascia || 'rptTrim', { tag: 'roof.fascia', b: -1 });
      for (const e2 of [a0, a1]) { const ee = e2 === a0 ? e2 + tk : e2 - tk; F(C, e2 === a0 ? [[ee, b1, zb1 - t], [ee, b0, zb0 - t], [ee, b0, zb0 - dz], [ee, nm, z1 - dz], [ee, b1, zb1 - dz]] : [[ee, b0, zb0 - t], [ee, b1, zb1 - t], [ee, b1, zb1 - dz], [ee, nm, z1 - dz], [ee, b0, zb0 - dz]], o.fascia || 'rptTrim', { tag: 'roof.barge', b: -1 }); }
      return { ridge: [nm, z1], slope: s }; }
    const em = (e0 + e1) / 2, a0 = n0 - ov, a1 = n1 + ov, s = (z1 - z0) / ((e1 - e0) / 2), b0 = e0 - ov, b1 = e1 + ov, zb = z0 - ov * s, L = Math.hypot(em - b0, z1 - zb);
    F(C, [[b1, a0, zb], [b1, a1, zb], [em, a1, z1], [em, a0, z1]], mat, { tag: 'roof.east', tex, uv: [[a0, 0], [a1, 0], [a1, L], [a0, L]] });
    F(C, [[b0, a1, zb], [b0, a0, zb], [em, a0, z1], [em, a1, z1]], mat, { tag: 'roof.west', tex, uv: [[-a1, 0], [-a0, 0], [-a0, L], [-a1, L]] });
    F(C, [[b0, a0 + tk, zb - t], [em, a0 + tk, z1 - t], [em, a0 + tk, z1 - dz], [b0, a0 + tk, zb - dz]], o.fascia || 'rptTrim', { tag: 'roof.barge', b: -1 });
    F(C, [[em, a0 + tk, z1 - t], [b1, a0 + tk, zb - t], [b1, a0 + tk, zb - dz], [em, a0 + tk, z1 - dz]], o.fascia || 'rptTrim', { tag: 'roof.barge', b: -1 });
    // no fascia under the east eave: seen edge-on from the camera it adds nothing, and so close under the slope it prints a row of
    // dark specks on the roof through the sun's shadow map
    return { ridge: [em, z1], slope: s }; }

  /* a single-pane marine window in a wall made by wall() (Wf: its M), u0..u1 along it, z0..z1 up: a frame and sill, no cross.
     The glass is three faces under one emitter: a blind's shadow across the head (b -1), the room (b 0), the lamp-lit middle (b +1). */
  function pane(C, Wf, u0, u1, z0, z1, o) { o = o || {}; const em = 'win:' + (C.win++), tag = o.tag || 'win.glass', inset = -0.07, M = Wf.M, fr = o.frame || 'rptTrim';
    const zb = z1 - (z1 - z0) * 0.24, uc0 = u0 + (u1 - u0) * 0.24, uc1 = u1 - (u1 - u0) * 0.24, zc0 = z0 + (z1 - z0) * 0.14, zc1 = zb - (z1 - z0) * 0.08;
    const q = (a, b, c, d, bb) => F(C, [M(a, c, inset), M(b, c, inset), M(b, d, inset), M(a, d, inset)], 'glass', { tag, em, b: bb });
    q(u0, u1, zb, z1, -1);                                               // the blind's shadow
    q(u0, uc0, z0, zb, 0); q(uc1, u1, z0, zb, 0); q(uc0, uc1, z0, zc0, 0); q(uc0, uc1, zc1, zb, 0); // the room
    q(uc0, uc1, zc0, zc1, 1);                                             // the lamp-lit middle
    const w = 0.07, d0 = -0.03, d1 = 0.05;                                // the frame: four sides, no cross
    fbox(C, M, u0 - w, u1 + w, z1, z1 + w, d0, d1, fr, { tag: 'win.frame' }); fbox(C, M, u0 - w, u0, z0, z1, d0, d1, fr, { tag: 'win.frame' });
    fbox(C, M, u1, u1 + w, z0, z1, d0, d1, fr, { tag: 'win.frame' }); fbox(C, M, u0 - w - 0.04, u1 + w + 0.04, z0 - 0.07, z0, d0, d1 + 0.05, fr, { tag: 'win.sill' }); }

  /* a plank door in a wall, u0..u1, z0..z1, a little inset; o.leaves 2 for a pair; o.mat its paint */
  function door(C, Wf, u0, u1, z0, z1, o) { o = o || {}; const M = Wf.M, mat = o.mat || 'rptGreen', n = o.leaves || 1;
    for (let k = 0; k < n; k++) { const a = u0 + (u1 - u0) * k / n, b = u0 + (u1 - u0) * (k + 1) / n;
      F(C, [M(a + 0.01, z0, -0.05), M(b - 0.01, z0, -0.05), M(b - 0.01, z1, -0.05), M(a + 0.01, z1, -0.05)], mat, { tag: 'door.leaf', tex: o.tex || 'rptPlank', uv: [[a, z0], [b, z0], [b, z1], [a, z1]] });
      for (const zz of [z0 + 0.35, z1 - 0.35]) fbox(C, M, a + 0.05, b - 0.05, zz - 0.04, zz + 0.04, -0.05, -0.02, mat, { tag: 'door.ledge', b: 1 });
      if (o.straps) for (const zz of [z0 + 0.35, z1 - 0.35]) fbox(C, M, k ? b - 0.55 : a + 0.03, k ? b - 0.03 : a + 0.55, zz - 0.03, zz + 0.03, -0.02, 0.0, 'rptIron', { tag: 'door.strap' }); }
    const w = 0.08; fbox(C, M, u0 - w, u1 + w, z1, z1 + w, -0.02, 0.05, o.frame || 'rptTrim', { tag: 'door.frame' });
    fbox(C, M, u0 - w, u0, z0, z1, -0.02, 0.05, o.frame || 'rptTrim', { tag: 'door.frame' }); fbox(C, M, u1, u1 + w, z0, z1, -0.02, 0.05, o.frame || 'rptTrim', { tag: 'door.frame' });
    if (o.knob !== false) { const ku = n === 2 ? (u0 + u1) / 2 + 0.12 : u1 - 0.14; fbox(C, M, ku - 0.03, ku + 0.03, z0 + 0.95, z0 + 1.02, -0.02, 0.03, 'rptIron', { tag: 'door.knob' }); } }

  /* a word board on a -n face at n (the wall's outer plane), centred on e, its foot at z0: the board and the letters proud of it
     (ink, no glow), and gooseneck lamps over it at o.lampAt (fractions of its width). The letters are one art pixel per pixel,
     never grown: a word that does not fit gets a wider board or a shorter word. No border: the board stands off the wall by its
     tone (o.board, o.ink pick the paint). Returns the board's top. */
  function wordBoard(C, words, e, n, z0, o) { o = o || {}; const lines = Array.isArray(words) ? words : [words], sc = 1, S = 32, CE = Math.cos(40 * DEG);
    const lh = 7 * sc / (S * CE), gap = 2 * sc / (S * CE), tw = Math.max(...lines.map(w => textW(w, sc))), pad = o.pad != null ? o.pad : 0.12;
    const w = tw + 2 * pad, h = lines.length * lh + (lines.length - 1) * gap + 2 * pad * 0.8, e0 = e - w / 2, e1 = e + w / 2, z1 = z0 + h, d = 0.05;
    // a painted panel on the wall: one flat face (a thin proud rim's top faces speckle the roof above through the sun's shadow map)
    F(C, [[e0, n - d, z0], [e1, n - d, z0], [e1, n - d, z1], [e0, n - d, z1]], o.board || 'rptBoard', { tag: 'sign.board' });
    for (let k = 0; k < lines.length; k++) pxText(C, lines[k], e, n - d - 0.02, z1 - pad * 0.8 - (k + 1) * lh - k * gap, o.ink || 'rptInk');
    if (o.lamps !== false) for (const t of o.lampAt || [0.25, 0.75]) goose(C, e0 + w * t, n, z1 + 0.08, o.reach || 0.4, o.lampKind);
    return { z1, w, e0, e1 }; }
  /* sign letters, one font pixel to one art pixel: each run of a glyph row is a flat face in the wall plane n, its edges snapped to the
     pixel grid of the square-on camera (x = ox + 32 e, y = oy - 32 (n sin 40 + z cos 40), ox and oy whole numbers), so a run covers
     whole pixels and no more; a proud box would put its edges on pixel centres and its top face above, and draw every stroke two
     pixels wide and one row too tall. The shared font, 5 x 7 on a 6 pixel pitch. */
  function pxText(C, str, eC, n, z0, mat) { const S = 32, se = Math.sin(40 * DEG), ce = Math.cos(40 * DEG), ch = 1 / (S * ce);
    const e0 = Math.round((eC - textW(str, 1) / 2) * S) / S, zb = (Math.round((n * se + z0 * ce) * S) / S - n * se) / ce;
    for (let k = 0; k < str.length; k++) { const g = FONT[str[k]]; if (!g) continue;
      for (let r = 0; r < 7; r++) { let c = 0; while (c < 5) { if (!((g[r] >> (4 - c)) & 1)) { c++; continue; } let c1 = c; while (c1 < 5 && ((g[r] >> (4 - c1)) & 1)) c1++;
        const ea = e0 + (k * 6 + c) / S, eb = e0 + (k * 6 + c1) / S, z = zb + (6 - r) * ch; F(C, [[ea, n, z], [eb, n, z], [eb, n, z + ch], [ea, n, z + ch]], mat, { tag: 'sign.letter' }); c = c1; } } } }
  /* a gooseneck lamp: a bracket off the wall at n, up then out over the board, a shade and its lamp head. The game lights it (the
     lamp is in the piece's lamp list); nothing of it is painted into the night picture */
  /* a lamp of a kind (the ruling of 12-05, rounds 5 and 6): its colour is its kind's, and the kind goes with it to the sidecar.
     Every Rice Point building is rustic (round 7: the old wharf sheds and buyers, the older houses): a painted board lit by warm
     lamps over it, so every lamp here is incandescent. Sodium is for a lamp on a pole, and Rice Point has none. No light is
     painted. */
  const LAMPS = { incandescent: '#ffd9a0', 'high-pressure sodium': '#ffad5a' };
  function lampOf(C, kind, e, n, z, I, r) { if (!LAMPS[kind]) throw new Error('rptHarbour: no lamp kind ' + kind); lamp(C, e, n, z, LAMPS[kind], I, r); C.lamps[C.lamps.length - 1].kind = kind; }
  function goose(C, e, n, z, reach, kind) { const p0 = [e, n - 0.02, z], p1 = [e, n - reach * 0.55, z + 0.42], q = [e, n - reach, z + 0.36];   // the head hangs just over the board's top edge
    box(C, e - 0.06, e + 0.06, n - 0.03, n, z - 0.08, z + 0.08, 'rptIron', { tag: 'sign.goose', noN: true });
    stick(C, p0, p1, 0.055, 'rptIron', { tag: 'sign.goose' }); stick(C, p1, [q[0], q[1], q[2] + 0.06], 0.055, 'rptIron', { tag: 'sign.goose' });
    cyl(C, q[0], q[1], 0.13, q[2] - 0.1, q[2] + 0.02, 7, 'rptGreen', { tag: 'sign.goose', top: 'rptGreen' });
    box(C, q[0] - 0.07, q[0] + 0.07, q[1] - 0.07, q[1] + 0.07, q[2] - 0.13, q[2] - 0.1, 'rptBoard', { tag: 'sign.lamp', noTop: true });
    lampOf(C, kind || 'incandescent', q[0], q[1], q[2] - 0.15, 0.55, 2.6); }

  /* a horizontal drum along e: rings of k sides from e0 to e1, radius r, its axis at (n, z) */
  function drumE(C, e0, e1, n, z, r, k, mat, o) { o = o || {}; const ring = (e) => { const R = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; R.push([e, n + Math.cos(a) * r, z + Math.sin(a) * r]); } return R; };
    const A = ring(e0), Bq = ring(e1); for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [A[j], A[i], Bq[i], Bq[j]], mat, { tag: o.tag, b: o.b || 0, tex: o.tex || null, uv: o.tex ? [[0, j * r], [0, i * r], [1, i * r], [1, j * r]] : null }); }
    if (!o.noCaps) { F(C, A.slice(), o.cap || mat, { tag: o.tag, b: o.capB || 0 }); F(C, Bq.slice().reverse(), o.cap || mat, { tag: o.tag, b: o.capB || 0 }); } }

  /* the walls of a rectangular building [e0,e1] x [n0,n1] from z0: each side a wall() with its holes; gables as given */
  function walls(C, e0, e1, n0, n1, z0, eave, spec) { const W = {}, t = spec.t || 0.2;
    const sides = { S: { a: [e0, n0], b: [e1, n0], out: [0, -1] }, E: { a: [e1, n0], b: [e1, n1], out: [1, 0] }, N: { a: [e1, n1], b: [e0, n1], out: [0, 1] }, W: { a: [e0, n1], b: [e0, n0], out: [-1, 0] } };
    for (const k of ['S', 'E', 'N', 'W']) { const sd = sides[k], L = Math.hypot(sd.b[0] - sd.a[0], sd.b[1] - sd.a[1]), g = spec.gable && spec.gable.includes(k) ? [L / 2, spec.ridge] : null;
      W[k] = wall(C, { a: sd.a, b: sd.b, out: sd.out, z0, top: eave, eave, gable: g, holes: (spec.holes && spec.holes[k]) || [], mat: spec.mat, tex: spec.tex, inMat: spec.inMat || 'rptBoardG', t, tag: 'wall.' + k, revMat: spec.rev || 'rptTrim' }); }
    if (spec.corners !== false) for (const [e, n] of [[e0, n0], [e1, n0], [e1, n1], [e0, n1]]) box(C, e - 0.07, e + 0.07, n - 0.07, n + 0.07, z0, eave, spec.cornerMat || 'rptTrim', { tag: 'wall.corner' });
    if (spec.skirt) box(C, e0 - 0.04, e1 + 0.04, n0 - 0.04, n1 + 0.04, z0, z0 + spec.skirt, spec.skirtMat || 'rptConc', { tag: 'wall.foundation', noTop: true });
    return W; }
  /* opening helper: a hole for wall() at u0..u1, z0..z1 */
  const hole = (u0, u1, z0, z1) => ({ u0, u1, z0, z1 });

  // ==================================================================================================================================
  /* bollard: a creosoted timber post, iron-capped, on the face every 8 m; its foot is its centre on the deck */
  B.bollard = function (C) { const mk = begin(C), h = 0.62;
    box(C, -0.15, 0.15, -0.15, 0.15, 0, h, 'rptCreo', { tag: 'bollard.post', tex: 'rptVBoard', top: 'rptCreo' });
    box(C, -0.19, 0.19, -0.19, 0.19, h, h + 0.05, 'rptIron', { tag: 'bollard.cap', top: 'rptIron', topB: 1 });
    box(C, -0.17, 0.17, -0.17, 0.17, 0, 0.06, 'rptIron', { tag: 'bollard.plate', noTop: false });
    end(C, mk); };

  /* wireReel: a timber drum of trawl warp lying on its side, axis along e; 1.4 across, 1.0 wide */
  B.wireReel = function (C) { const mk = begin(C), r = 0.7, w = 0.5, z = r;
    drumE(C, -w, -w + 0.07, 0, z, r, 14, 'rptCreo', { tag: 'reel.flange', cap: 'rptCreo', capB: 0 });
    drumE(C, w - 0.07, w, 0, z, r, 14, 'rptCreo', { tag: 'reel.flange', cap: 'rptCreo', capB: 0 });
    drumE(C, -w + 0.07, w - 0.07, 0, z, 0.52, 14, 'rptWarp', { tag: 'reel.warp', noCaps: true, tex: 'rptCorr' });
    drumE(C, -w - 0.06, w + 0.06, 0, z, 0.07, 6, 'rptIron', { tag: 'reel.axle', cap: 'rptIron' });
    box(C, -w - 0.12, w + 0.12, -0.55, -0.4, 0, 0.12, 'rptCreo', { tag: 'reel.chock' }); box(C, -w - 0.12, w + 0.12, 0.4, 0.55, 0, 0.12, 'rptCreo', { tag: 'reel.chock' });
    end(C, mk); };

  /* gearStore: the head shed rebuilt as the wharf's gear store; 6 along the wharf (e) by 5 (n), board and batten, a galvanised
     gable roof whose ridge runs n, its word board in the south gable over a plank door; two windows to the face (east) */
  B.gearStore = function (C) { const mk = begin(C), o = C.s.o, hw = 3, hd = 2.5, eave = 2.8, ridge = 4.6, z0 = 0.0;
    const W = walls(C, -hw, hw, -hd, hd, z0, eave, { mat: 'rptBoardG', tex: 'rptBatten', gable: ['S', 'N'], ridge,
      holes: { S: [hole(2.4, 3.6, 0.02, 2.02), hole(0.55, 1.35, 0.95, 1.85)], E: [hole(0.9, 1.75, 1.0, 1.9), hole(3.25, 4.1, 1.0, 1.9)], W: [hole(2.1, 2.9, 1.0, 1.9)] } });
    door(C, W.S, 2.4, 3.6, 0.02, 2.02, { mat: 'rptGreen' }); pane(C, W.S, 0.55, 1.35, 0.95, 1.85); pane(C, W.E, 0.9, 1.75, 1.0, 1.9); pane(C, W.E, 3.25, 4.1, 1.0, 1.9); pane(C, W.W, 2.1, 2.9, 1.0, 1.9);
    roof(C, -hw, hw, -hd, hd, eave, ridge, 'n', 'rptGalv', 'rptCorr', 0.25);
    wordBoard(C, o.sign || KINDS.gearStore.sign, 0, -hd - 0.02, 2.25, { lampAt: [0.15, 0.85] });
    box(C, -0.5, 0.5, -hd - 0.35, -hd - 0.02, 0, 0.12, 'rptCreo', { tag: 'store.step' });   // a step at the door
    C.door = { e: 0, n: -hd, z: 0.02, facing: 'S' };
    end(C, mk); };

  /* iceHouse: a flake-ice plant over an insulated bin; 7 x 7, white boards, the bin's insulated door to the south, the machine
     room above with its windows, the word ICE in the south gable, the chute port high on the east wall, a condenser by the door */
  B.iceHouse = function (C) { const mk = begin(C), o = C.s.o, h = 3.5, eave = 6.0, ridge = 7.5;
    const W = walls(C, -h, h, -h, h, 0, eave, { mat: 'rptWhite', tex: 'rptVBoard', gable: ['S', 'N'], ridge, cornerMat: 'rptGreen', skirt: 0.35,
      holes: { S: [hole(1.2, 3.0, 0.05, 2.65), hole(4.6, 5.6, 4.0, 5.0), hole(5.6, 6.3, 0.05, 2.05)], E: [hole(1.2, 2.2, 4.0, 5.0), hole(3.0, 4.0, 4.1, 4.9)], W: [hole(3.0, 4.0, 4.0, 5.0)] } });
    door(C, W.S, 1.2, 3.0, 0.05, 2.65, { mat: 'rptWhite', tex: 'rptPanel', leaves: 2, straps: true, frame: 'rptGreen' });
    door(C, W.S, 5.6, 6.3, 0.05, 2.05, { mat: 'rptGreen', frame: 'rptGreen' });
    pane(C, W.S, 4.6, 5.6, 4.0, 5.0, { frame: 'rptGreen' }); pane(C, W.E, 1.2, 2.2, 4.0, 5.0, { frame: 'rptGreen' }); pane(C, W.W, 3.0, 4.0, 4.0, 5.0, { frame: 'rptGreen' });
    // the chute port: a steel frame and hatch on the east wall (the chute itself is its own piece, mounted here)
    fbox(C, W.E.M, 3.0, 4.0, 4.1, 4.9, -0.02, 0.06, 'rptGalv', { tag: 'ice.port' }); F(C, [W.E.M(3.08, 4.18, 0.0), W.E.M(3.92, 4.18, 0.0), W.E.M(3.92, 4.82, 0.0), W.E.M(3.08, 4.82, 0.0)], 'rptIron', { tag: 'ice.port' });
    fbox(C, W.S.M, 0.0, 7.0, 3.35, 3.45, 0.0, 0.06, 'rptGreen', { tag: 'wall.belt' });                      // the floor line of the machine room
    roof(C, -h, h, -h, h, eave, ridge, 'n', 'rptGalv', 'rptCorr', 0.3, { fascia: 'rptGreen' });
    cyl(C, 1.6, 1.2, 0.18, 6.7, 8.1, 8, 'rptGalv', { tag: 'ice.vent', top: 'rptIron' });                  // the plant's vent stack
    wordBoard(C, o.sign || KINDS.iceHouse.sign, -1.6, -h - 0.02, 4.1, { lampAt: [0.5], board: 'rptGreen', ink: 'rptBoard', pad: 0.16 });   // a green board, cream letters: the white wall would swallow a cream one
    box(C, -3.3, -2.3, -h - 0.75, -h - 0.05, 0.0, 0.85, 'rptGalv', { tag: 'ice.condenser', tex: 'rptCorr', top: 'rptGalv' });   // the condenser by the door
    drumE(C, -3.2, -2.4, -h - 0.4, 0.55, 0.22, 8, 'rptIron', { tag: 'ice.condenser.fan', noCaps: false });
    C.door = { e: -1.4, n: -h, z: 0.05, facing: 'S' };
    end(C, mk); };

  /* iceChute: a hinged, covered steel chute from the ice house's port (its pivot: the hinge, on the wall) out 6.5 m over a hold,
     falling 1.2 m, held by an iron knee brace from the wall below; drawn about its anchor, so below it z is negative */
  B.iceChute = function (C) { const mk = begin(C), L = 6.5, fall = 1.2, w = 0.27, d = 0.3, zt = (s) => -fall * s / L;
    const seg = 1; for (let i = 0; i < seg; i++) { const a = i * L / seg, b = (i + 1) * L / seg;
      F(C, [[a, -w, zt(a) - d], [b, -w, zt(b) - d], [b, w, zt(b) - d], [a, w, zt(a) - d]], 'rptGalv', { tag: 'chute.floor', b: -1 });
      for (const s of [-1, 1]) F(C, [[a, s * w, zt(a) - d], [b, s * w, zt(b) - d], [b, s * w, zt(b)], [a, s * w, zt(a)]], 'rptGalv', { tag: 'chute.side', b: s < 0 ? 0 : -1 });
      // covered: an open trough's floor took the side's shadow in ragged patches; a lid keeps every face one flat step
      F(C, [[a, -w - 0.03, zt(a)], [b, -w - 0.03, zt(b)], [b, w + 0.03, zt(b)], [a, w + 0.03, zt(a)]], 'rptGalv', { tag: 'chute.lid', b: 0 }); }
    box(C, -0.04, 0.12, -w - 0.08, w + 0.08, -d - 0.12, 0.08, 'rptIron', { tag: 'chute.hinge' });
    F(C, [[L, -w, zt(L) - d], [L, w, zt(L) - d], [L + 0.25, w, zt(L) - d - 0.35], [L + 0.25, -w, zt(L) - d - 0.35]], 'rptGalv', { tag: 'chute.spout', b: 0 });
    // held up by an iron knee brace from the wall below, not a wire from above: a wire's shadow lies along the lid as a ragged line
    box(C, -0.02, 0.1, -0.12, 0.12, -1.85, -1.6, 'rptIron', { tag: 'chute.brace' }); stick(C, [0.05, 0, -1.72], [2.9, 0, zt(2.9) - d - 0.16], 0.05, 'rptIron', { tag: 'chute.brace' });
    box(C, 2.8, 3.02, -0.07, 0.07, zt(3.02) - d - 0.18, zt(3.02) - d - 0.01, 'rptIron', { tag: 'chute.brace' });   // a cleat: the brace stops short of the floor, or it specks the lid
    end(C, mk); };

  /* harbourOffice: the old store reopened as the harbour office; 12 along the wharf by 8, cedar shingles and white trim, an asphalt
     gable roof along e; on its south side three windows and the word board with its two lamps; the door in the east gable */
  B.harbourOffice = function (C) { const mk = begin(C), o = C.s.o, hw = 6, hd = 4, eave = 3.9, ridge = 6.5, fz = 0.3;
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptShingle', tex: 'rptCourses', gable: ['E', 'W'], ridge, skirt: fz,
      holes: { S: [hole(1.2, 2.3, 0.95, 2.0), hole(4.0, 5.1, 0.95, 2.0), hole(6.85, 7.95, fz, fz + 2.05), hole(9.7, 10.8, 0.95, 2.0)], E: [hole(1.2, 2.2, 0.95, 2.0), hole(5.6, 6.6, 0.95, 2.0), hole(3.5, 4.4, 4.0, 4.85)],
        W: [hole(3.5, 4.5, 0.95, 2.0)], N: [hole(2.0, 3.1, 0.95, 2.0), hole(8.5, 9.6, 0.95, 2.0)] } });
    for (const [a, b] of [[1.2, 2.3], [4.0, 5.1], [9.7, 10.8]]) pane(C, W.S, a, b, 0.95, 2.0);
    pane(C, W.E, 1.2, 2.2, 0.95, 2.0); pane(C, W.E, 5.6, 6.6, 0.95, 2.0); pane(C, W.E, 3.5, 4.4, 4.0, 4.85); pane(C, W.W, 3.5, 4.5, 0.95, 2.0); pane(C, W.N, 2.0, 3.1, 0.95, 2.0); pane(C, W.N, 8.5, 9.6, 0.95, 2.0);
    door(C, W.S, 6.85, 7.95, fz, fz + 2.05, { mat: 'rptGreen' });                                                        // the door, on the front under the board
    box(C, 0.75, 2.05, -hd - 1.1, -hd, 0, fz, 'rptCreo', { tag: 'office.landing', tex: 'rptPlank', top: 'rptCreo' });     // the landing at the door
    box(C, 0.9, 1.9, -hd - 1.45, -hd - 1.1, 0, fz * 0.5, 'rptCreo', { tag: 'office.step' });
    roof(C, -hw, hw, -hd, hd, eave, ridge, 'e', 'rptRoof', 'rptRoofT', 0.3);
    box(C, -4.4, -3.7, 0.4, 1.1, 5.1, 7.2, 'rptOchre', { tag: 'office.chimney', top: 'rptIron' });                          // a brick chimney
    box(C, -4.5, -3.6, 0.3, 1.2, 7.05, 7.2, 'rptConc', { tag: 'office.chimney.cap', noTop: false });
    wordBoard(C, o.sign || KINDS.harbourOffice.sign, 1.4, -hd - 0.02, 2.6, { lampAt: [0.12, 0.88] });
    lampOf(C, 'incandescent', 0.55, -hd - 0.3, 2.15, 0.4, 2.2); box(C, 0.45, 0.65, -hd - 0.2, -hd - 0.02, 2.0, 2.3, 'rptBoard', { tag: 'office.doorlamp' });   // the door lamp
    C.door = { e: 1.4, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  /* netLoft: two storeys, 8 along the wharf by 14, red ochre clapboard and white trim, a gable roof along n; its south gable holds
     the paired ground doors, the word board, the loft door and the hoist beam; windows along the yard side (east) on both floors */
  B.netLoft = function (C) { const mk = begin(C), o = C.s.o, hw = 4, hd = 7, eave = 6.0, ridge = 8.5, fz = 0.25;
    const ew = [[1.0, 2.0], [4.0, 5.0], [9.0, 10.0], [12.0, 13.0]];
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptOchre', tex: 'rptBatten', gable: ['S', 'N'], ridge, skirt: fz,
      holes: { S: [hole(2.6, 5.4, fz, 2.85), hole(0.6, 1.5, 4.0, 5.1), hole(6.5, 7.4, 4.0, 5.1), hole(3.4, 4.6, 4.3, 5.95)],
        E: ew.map(([a, b]) => hole(a, b, 1.0, 2.0)).concat(ew.map(([a, b]) => hole(a, b, 4.0, 5.0)), [hole(6.6, 7.6, fz, fz + 2.05)]), W: [hole(4.0, 5.0, 4.0, 5.0), hole(9.0, 10.0, 4.0, 5.0)] } });
    door(C, W.S, 2.6, 5.4, fz, 2.85, { mat: 'rptWhite', leaves: 2, straps: true, frame: 'rptWhite' });
    door(C, W.S, 3.4, 4.6, 4.3, 5.95, { mat: 'rptWhite', leaves: 2, frame: 'rptWhite', knob: false });
    pane(C, W.S, 0.6, 1.5, 4.0, 5.1); pane(C, W.S, 6.5, 7.4, 4.0, 5.1);
    for (const [a, b] of ew) { pane(C, W.E, a, b, 1.0, 2.0); pane(C, W.E, a, b, 4.0, 5.0); } pane(C, W.W, 4.0, 5.0, 4.0, 5.0); pane(C, W.W, 9.0, 10.0, 4.0, 5.0);
    door(C, W.E, 6.6, 7.6, fz, fz + 2.05, { mat: 'rptGreen', frame: 'rptWhite' });
    fbox(C, W.S.M, 0, 2.5, 3.9, 4.0, 0.0, 0.06, 'rptWhite', { tag: 'wall.belt' }); fbox(C, W.S.M, 5.5, 8, 3.9, 4.0, 0.0, 0.06, 'rptWhite', { tag: 'wall.belt' }); fbox(C, W.E.M, 0, 14, 3.9, 4.0, 0.0, 0.06, 'rptWhite', { tag: 'wall.belt' });
    roof(C, -hw, hw, -hd, hd, eave, ridge, 'n', 'rptRoof', 'rptRoofT', 0.3, { fascia: 'rptWhite' });
    // the hoist beam out of the peak over the loft door, its block and a fall of rope
    box(C, -0.1, 0.1, -hd - 1.1, -hd + 0.4, 7.25, 7.45, 'rptCreo', { tag: 'loft.beam' });
    stick(C, [0, -hd - 0.95, 7.25], [0, -hd - 0.95, 6.85], 0.03, 'rptIron', { tag: 'loft.block' }); box(C, -0.08, 0.08, -hd - 1.02, -hd - 0.88, 6.6, 6.85, 'rptCreo', { tag: 'loft.block' });
    stick(C, [0, -hd - 0.95, 6.6], [0.05, -hd - 0.9, 4.6], 0.025, 'rptCreo', { tag: 'loft.fall' });
    wordBoard(C, o.sign || KINDS.netLoft.sign, 0, -hd - 0.02, 3.1, { lampAt: [0.12, 0.88] });
    C.door = { e: 0, n: -hd, z: fz, facing: 'S' };
    end(C, mk); };

  /* weighShed: a small board shed over the platform scale; 3.6 along the wharf by 4.4, painted green, a gable along e; its
     south side a door and the scale window, the word board under the eave; a wide hatch to the east for the totes */
  B.weighShed = function (C) { const mk = begin(C), o = C.s.o, hw = 1.8, hd = 2.2, eave = 3.6, ridge = 4.3;
    const W = walls(C, -hw, hw, -hd, hd, 0, eave, { mat: 'rptGreen', tex: 'rptVBoard', gable: ['E', 'W'], ridge, cornerMat: 'rptWhite',
      holes: { S: [hole(0.25, 1.15, 0.02, 2.02), hole(1.75, 3.15, 0.9, 1.75)], E: [hole(0.7, 3.7, 0.55, 1.95)] } });
    door(C, W.S, 0.25, 1.15, 0.02, 2.02, { mat: 'rptWhite', frame: 'rptWhite' }); pane(C, W.S, 1.75, 3.15, 0.9, 1.75, { frame: 'rptWhite' });
    F(C, [W.E.M(0.7, 0.55, -0.04), W.E.M(3.7, 0.55, -0.04), W.E.M(3.7, 1.95, -0.04), W.E.M(0.7, 1.95, -0.04)], 'rptWhite', { tag: 'weigh.hatch', tex: 'rptPlank', uv: [[0.7, 0.55], [3.7, 0.55], [3.7, 1.95], [0.7, 1.95]] });
    fbox(C, W.E.M, 0.6, 3.8, 0.45, 0.55, -0.02, 0.35, 'rptWhite', { tag: 'weigh.shelf', b: 1 });
    roof(C, -hw, hw, -hd, hd, eave, ridge, 'e', 'rptGalv', 'rptCorr', 0.25, { fascia: 'rptWhite' });
    wordBoard(C, o.sign || KINDS.weighShed.sign, 0.3, -hd - 0.02, 2.2, { lampAt: [0.5], reach: 0.34 });
    C.door = { e: -1.1, n: -hd, z: 0.02, facing: 'S' };
    end(C, mk); };

  /* derrick: a 1970s steel stiff-leg derrick for the wharf head, red-oxide paint. The mast stands on the piece's ground point; its
     two stiff legs run back 4 m to the north-west and the north-east on creosoted sills, so the camera sees both and the mast foot
     is the southmost part (one sort line holds); the boom rises east at 38 degrees, 8 m, out over the berth, with its topping
     lift, fall and hook, and swings through the south between the legs' feet; the winch house sits between the legs. Members are
     thick enough to keep their shadows whole. */
  const DK = { leg: 4, legZ: 0.45, boomLen: 8, boomDeg: 38, mastZ: 7.0, sill: 0.3, shoe: 0.25 };
  B.derrick = function (C) { const mk = begin(C), mz = DK.mastZ, ba = DK.boomDeg * DEG, p0 = [0.25, 0, 0.8], tip = [p0[0] + DK.boomLen * Math.cos(ba), 0, p0[2] + DK.boomLen * Math.sin(ba)], q = DK.leg / Math.SQRT2;
    box(C, -0.35, 0.35, -0.35, 0.35, 0, 0.25, 'rptIron', { tag: 'derrick.foot' });
    box(C, -0.17, 0.17, -0.17, 0.17, 0.25, mz, 'rptRust', { tag: 'derrick.mast' }); box(C, -0.25, 0.25, -0.25, 0.25, mz, mz + 0.2, 'rptIron', { tag: 'derrick.cap' });
    for (const sg of [-1, 1]) { const ft = [sg * q, q];
      stick(C, [sg * 0.3, 0.3, DK.sill / 2], [ft[0] - sg * 0.18, ft[1] - 0.18, DK.sill / 2], DK.sill, 'rptCreo', { tag: 'derrick.sill' });
      box(C, ft[0] - DK.shoe, ft[0] + DK.shoe, ft[1] - DK.shoe, ft[1] + DK.shoe, 0, 0.5, 'rptIron', { tag: 'derrick.shoe' });
      stick(C, [sg * 0.08, 0.08, mz - 0.1], [ft[0], ft[1], DK.legZ], 0.12, 'rptRust', { tag: 'derrick.leg' }); }
    stick(C, p0, tip, 0.14, 'rptRust', { tag: 'derrick.boom' });
    stick(C, [0.1, 0, mz - 0.05], [tip[0] - 0.1, 0, tip[2] + 0.12], 0.035, 'rptIron', { tag: 'derrick.topping' });
    stick(C, [tip[0], 0, tip[2] - 0.1], [tip[0], 0, 3.2], 0.03, 'rptIron', { tag: 'derrick.fall' }); box(C, tip[0] - 0.1, tip[0] + 0.1, -0.1, 0.1, 2.9, 3.2, 'rptIron', { tag: 'derrick.hook' });
    box(C, -0.6, 0.6, 1.1, 1.9, 0, 0.9, 'rptGreen', { tag: 'derrick.winch', top: 'rptGreen' }); drumE(C, -0.5, 0.5, 0.92, 0.55, 0.18, 10, 'rptIron', { tag: 'derrick.drum' });
    end(C, mk); };
  // ---- the wharf's tiling pieces: deck, crib face and fender ------------------------------------------------------------------------------
  /* These follow the wharf's 28 degree face (the owner's ruling of 12-05) and nothing else does. Each is drawn in its run's own frame:
     +e along the run, the face (if any) in the plane n = 0 looking to -n, z up from the tile's ground point (the deck edge at the
     tile's centre). The row turns it onto the wharf with rpt.rotDeg (-27.9: +e along the wharf's u, out from the shore; 62.1: +e
     along its v, up the face). A run is the same tile repeated end to end: L = the run's length / its tile count, each tile
     reaching TILE.ov past its ends so neighbours overlap, and every texture repeats exactly once per tile, so the joins do not
     show. A face is banded by absolute height (o.bands: the region's neap and spring high water): rockweed under the neap high,
     barnacle to the spring high, grey crib above. It is drawn down to its bed (o.bed, at the tile's two ends: the record writer
     reads it off the seabed, never deeper than a little under the spring low), and the game's tidal face hides what the sea
     covers. o.zTop is the tile's absolute deck height, so the bands and the log courses line up from tile to tile. */
  const TILE = { ov: 0.04, planks: 8, cap: 0.3, capOut: 0.14, weedCells: 6, pile: 0.3 };
  Object.assign(NS.RAMP, {
    rptDeck: ['#47433c', '#57524a', '#68625a', '#7a746a', '#8c857b', '#9d968b'],     // deck plank, salt-grey
    rptCrib: ['#36332f', '#433f3a', '#514c46', '#5f5952', '#6d675f', '#7b746b'],     // crib logs above the tide
    rptBarn: ['#5c5f5a', '#6f726c', '#83867f', '#979a92', '#aaada4', '#bbbdb4'],     // the barnacle band
    rptWeed: ['#2b2713', '#363119', '#423c1f', '#4e4826', '#5b542d', '#686034'],     // rockweed
  });
  Object.assign(TEX, {
    /* u in planks (TILE.planks a tile), v in metres along the plank: no seam lines, the planks told apart by tone. Every other
       plank is the mid tone; between them each plank length (3.6 m, the butt joints staggered irregularly) is a step lighter or
       darker, so two planks side by side never share a tone */
    rptDeckT: (u, v) => { const j = ((fl(u) % 8) + 8) % 8; if (j & 1) return 0; return hsh(j, fl((v + [0, 1.8, 0.9, 2.7, 0.45, 2.25, 1.35, 3.15][j]) / 3.6), 67) < 0.5 ? 1 : -1; },
    /* u in metres from the tile's centre, v the absolute height: a log course every 0.3 m, its seam dark and its crown a step light;
       a tie log's end grain at the centre of every other course */
    rptCribT: (u, v) => { const c = md(v, 0.3); if (c < 0.09) return -1; if (Math.abs(u) < 0.15 && (fl(v / 0.3) & 1) === 0) return 1; return c > 0.21 ? 1 : 0; },
    /* u in cells (TILE.weedCells a tile), v the absolute height: the log seams under hanging clumps a step lighter */
    rptWeedT: (u, v) => { if (md(v, 0.3) < 0.09) return -1; return hsh(((fl(u) % 6) + 6) % 6, fl(v / 0.3), 61) < 0.3 ? 1 : 0; },
    /* the barnacle band: the log seams only, 2 px */
    rptBarnT: (u, v) => md(v, 0.3) < 0.09 ? -1 : 0,
  });
  /* the part of a polygon in (e, z) where the linear f is >= 0 (one Sutherland-Hodgman pass) */
  const clipBy = (pts, f) => { if (!pts) return null; const out = []; for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length], fa = f(a), fb = f(b);
    if (fa >= 0) out.push(a); if ((fa >= 0) !== (fb >= 0)) { const t = fa / (fa - fb); out.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]); } } return out.length >= 3 ? out : null; };
  /* a polygon in the face plane (e, z) at n, its uv from (e, z) */
  const faceF = (C, pts, n, mat, tex, uvOf, tag) => F(C, pts.map(([e, z]) => [e, n, z]), mat, { tag, tex, uv: pts.map(([e, z]) => uvOf(e, z)) });

  /* deck: one tile of the deck, TILE.planks planks laid across the run (seams across +e), o.w the deck's two sides in n, o.slope
     the deck's rise per metre along the run (the approach ramps from the yard down to the head) */
  B.deck = function (C) { const mk = begin(C), o = C.s.o, L = +o.L, h = L / 2 + TILE.ov, w = o.w.map(Number), s = +(o.slope || 0), k = TILE.planks / L;
    F(C, [[-h, w[0], -s * h], [h, w[0], s * h], [h, w[1], s * h], [-h, w[1], -s * h]], 'rptDeck', { tag: 'deck.plank', tex: 'rptDeckT', uv: [[-h * k, w[0]], [h * k, w[0]], [h * k, w[1]], [-h * k, w[1]]] });
    end(C, mk); };

  /* cribFace: one tile of a crib face under the deck edge: the cap log along the top, proud of the face, then the stacked logs down
     to the bed in their tide bands */
  B.cribFace = function (C) { const mk = begin(C), o = C.s.o, L = +o.L, h = L / 2 + TILE.ov, s = +(o.slope || 0), zt = +o.zTop, b0 = +o.bed[0] - zt, b1 = +o.bed[1] - zt;
    const top = (e) => s * e, bot = (e) => b0 + (b1 - b0) * (e + L / 2) / L, capZ = (e) => top(e) - TILE.cap, above = (q) => q[1] - bot(q[0]);
    const bands = (o.bands || []).map(b => +b - zt).sort((a, b) => a - b), cuts = [-1e9].concat(bands.slice(0, 2), [1e9]);
    const looks = [['rptWeed', 'rptWeedT', 'crib.weed', (e, z) => [(e + L / 2) * TILE.weedCells / L, z + zt]], ['rptBarn', 'rptBarnT', 'crib.barnacle', (e, z) => [e, z + zt]], ['rptCrib', 'rptCribT', 'crib.log', (e, z) => [e, z + zt]]].slice(3 - (cuts.length - 1));
    const face = clipBy([[-h, -60], [h, -60], [h, capZ(h)], [-h, capZ(-h)]], above);
    for (let k = 0; k + 1 < cuts.length; k++) { const p = clipBy(clipBy(face, (q) => q[1] - cuts[k]), (q) => cuts[k + 1] - q[1]); if (p) faceF(C, p, 0, looks[k][0], looks[k][1], looks[k][3], looks[k][2]); }
    const cap = clipBy([[-h, capZ(-h)], [h, capZ(h)], [h, top(h)], [-h, top(-h)]], above);
    if (cap) { faceF(C, cap, -TILE.capOut, 'rptCreo', null, (e, z) => [e, z], 'crib.cap');
      F(C, [[-h, -TILE.capOut, top(-h)], [h, -TILE.capOut, top(h)], [h, 0, top(h)], [-h, 0, top(-h)]], 'rptCreo', { tag: 'crib.capTop', b: 1 }); }
    end(C, mk); };

  /* fender: a creosoted fender pile standing proud of the face's cap log, from just over the deck down to the bed (o.bed, one
     height), rockweed on it under the neap high (the lower of o.bands), an iron cap */
  B.fender = function (C) { const mk = begin(C), o = C.s.o, zt = +o.zTop, zb = +o.bed - zt, nh = o.bands ? Math.min(...o.bands.map(Number)) - zt : zb, n1 = -TILE.capOut, n0 = n1 - TILE.pile, zt1 = 0.15;
    if (nh > zb) box(C, -0.15, 0.15, n0, n1, zb, Math.min(nh, zt1), 'rptWeed', { tag: 'fender.weed', noTop: true, noN: true });
    box(C, -0.15, 0.15, n0, n1, Math.max(zb, nh), zt1, 'rptCreo', { tag: 'fender.pile', top: 'rptCreo', noN: true });
    box(C, -0.17, 0.17, n0 - 0.02, n1, zt1, zt1 + 0.05, 'rptIron', { tag: 'fender.cap', top: 'rptIron', topB: 1, noN: true });
    end(C, mk); };

  /* a strip along a line from a to b (plan metres), half-width hw: a sill's walk outline */
  const strip = (a, b, hw) => { const dx = b[0] - a[0], dy = b[1] - a[1], L = Math.hypot(dx, dy), nx = -dy / L * hw, ny = dx / L * hw;
    return [[a[0] + nx, a[1] + ny], [b[0] + nx, b[1] + ny], [b[0] - nx, b[1] - ny], [a[0] - nx, a[1] - ny]].map(p => p.map(r3)); };

  // ---- sizes, feet and walk outlines (metres about the ground point, square to the grid) ----------------------------------------------------------------------
  /* foot: [e0, e1, n0, n1] the walk-blocking rectangle (colliders: several, where one would not do); anchors: what a mount hangs from; size: w, d, h metres;
     sign: the words painted on its board (a row may give its own in o.sign) */
  const KINDS = {
    bollard: { label: 'Timber bollard', size: [0.4, 0.4, 0.7], foot: [-0.2, 0.2, -0.2, 0.2] },
    wireReel: { label: 'Wire reel', size: [1.4, 1.1, 1.4], foot: [-0.62, 0.62, -0.55, 0.55] },
    gearStore: { label: 'The gear store', size: [6, 5, 4.6], foot: [-3, 3, -2.5, 2.5], sign: 'GEAR STORE', era: 'rustic' },
    iceHouse: { label: 'The ice house', size: [7, 7, 8.1], foot: [-3.5, 3.5, -3.5, 3.5], anchors: { chute: [3.5, 0.0, 4.5] }, sign: 'ICE', era: 'rustic' },
    iceChute: { label: 'The ice chute', size: [6.8, 0.6, 2.0], foot: null, mount: { host: 'iceHouse', anchor: 'chute' } },
    harbourOffice: { label: 'The harbour office', size: [12, 8, 7.2], foot: [-6, 6, -4, 4], sign: 'HARBOUR OFFICE', era: 'rustic' },
    netLoft: { label: 'The net loft', size: [8, 14, 8.5], foot: [-4, 4, -7, 7], sign: 'NET LOFT', era: 'rustic' },
    derrick: { label: 'The derrick (1970s, stiff-leg)', size: [9.75, 3.45, 7.2], foot: [-0.35, 0.35, -0.35, 0.35],
      colliders: [[-0.35, 0.35, -0.35, 0.35], strip([-0.25, 0.25], [-3.08, 3.08], 0.25), strip([0.25, 0.25], [3.08, 3.08], 0.25), [-0.6, 0.6, 1.1, 1.9]] },
    weighShed: { label: 'The weigh shed', size: [3.6, 4.4, 4.3], foot: [-1.8, 1.8, -2.2, 2.2], sign: 'WEIGH SCALE', era: 'rustic' },
    deck: { label: 'The wharf deck, a tile of its run', foot: null, tile: 'deck' },
    cribFace: { label: 'The crib face, a tile of its run', foot: null, tile: 'face' },
    fender: { label: 'A fender pile, one of the run along the face', foot: null, tile: 'face' },
  };
  for (const k in KINDS) NS.KINDS[k] = { label: KINDS[k].label, foot: KINDS[k].foot || [0, 0, 0, 0] };
  root.RptHarbour = { revision: '1.3 (Rice Point group A, 12-05: lamp kinds, rustic era)', kinds: Object.keys(KINDS), KINDS, TILE, LAMPS, lib: { turn, roof, pane, door, wordBoard, goose, lampOf, drumE, walls, hole, clipBy } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
