/* RICE POINT, GROUP C: THE SHORE BY THE WRECK (globalThis.RptShore).
   The pieces the Rice Point key scenes name with kit "RptShore" (docs/design/rpt-key-scenes/rpt-key-scenes.json): what the beached
   stern trawler has shed on the sand round it. Drawn through NmcStores' builder and CoastalPass on RptHarbour's helpers, as groups
   A and B. Load nmc-set-pieces-kit/lib/weatherSky.js, nmc-set-pieces-kit/lib/coastalPass.js, plaza-stores/nmcStores.js and
   rice-point-kit/rptHarbour.js first.

   The wreck itself is not drawn here: its rust and damaged paint belong to the wreck lane (the owner's ruling of 12-05). These are
   loose things lying on the sand, each seen as everything is, from the south with its top: +e east, +n north, z up from the
   piece's ground point (the sand). Anything that runs below the sand is cut off at z 0, so it reads as going into the sand. The
   look is group A's: no keyline, no dither, flat stepped tones, texture only in flat shapes of two pixels or more. A walker
   steps over all of them (no collider) and they lie on the ground layer, under figures.

   Pieces:  rustedPlate (variant 1 and 2) . wireCable . lifebuoy */
(function (root) {
  'use strict';
  const NS = root.NmcStores, RH = root.RptHarbour; if (!NS || !RH) throw new Error('rptShore.js: load plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first');
  const { F, box, stick, hsh } = NS.lib, B = NS.B, { turn } = RH.lib;
  const begin = (C) => [C.out.length, C.lamps.length, C.st.length];
  const end = (C, mark) => turn(C, mark[0], mark[1], mark[2], C.s.o.rot != null ? +C.s.o.rot : 0);
  Object.assign(NS.RAMP, {
    rptRedOld: ['#4a1f1c', '#5c2722', '#6f3029', '#813a31', '#92453a', '#a15245'],   // the hull's bottom paint, red gone dull
    rptRustO: ['#3f2416', '#52301c', '#663c22', '#7a4929', '#8d5731', '#9e663b'],    // rust on plate and wire, browner than the paint
    rptBuoy: ['#6b3423', '#86422b', '#9f5233', '#b4623d', '#c4744a', '#d0875c'],     // a ring's orange, sun-faded
    rptTape: ['#6f7270', '#878a87', '#9ea19d', '#b2b4b0', '#c2c4bf', '#cfd0cb'],     // its reflective tape, worn grey
  });

  // ---- helpers ------------------------------------------------------------------------------------------------------------------
  /* Sutherland-Hodgman against f(p) >= 0, f linear; carries every coordinate of the points */
  const clip = (pts, f) => { if (!pts) return null; const out = []; for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length], fa = f(a), fb = f(b);
    if (fa >= 0) out.push(a); if ((fa >= 0) !== (fb >= 0)) { const t = fa / (fa - fb); out.push(a.map((x, j) => x + (b[j] - x) * t)); } } return out.length >= 3 ? out : null; };
  /* a face in 3D, cut off below the sand */
  const above = (C, pts, mat, o) => { const p = clip(pts, (q) => q[2]); if (p) F(C, p, mat, o); };
  /* a profile z(n), piecewise linear through [n, z] points: the plate's bend across its width */
  const zOf = (prof, n) => { for (let i = 0; i + 1 < prof.length; i++) { const [n0, z0] = prof[i], [n1, z1] = prof[i + 1]; if (n <= n1 || i + 2 === prof.length) return z0 + (z1 - z0) * (n - n0) / (n1 - n0); } return prof[0][1]; };
  /* a plan polygon laid on the bent plate: cut into the profile's strips (each strip a plane), lifted by z(n) + lift */
  function onPlate(C, poly, prof, lift, mat, o) {
    for (let i = 0; i + 1 < prof.length; i++) { const n0 = prof[i][0], n1 = prof[i + 1][0]; const p = clip(clip(poly, (q) => q[1] - n0), (q) => n1 - q[1]); if (!p) continue;
      F(C, p.map(([e, n]) => [e, n, zOf(prof, n) + lift]), mat, o); } }

  /* rustedPlate: a sheet of hull plate torn off the wreck, about 1.6 along e by 1, lying outer face up and bent across its width
     where it followed the hull's turn of the bilge. The outer face keeps the bottom paint in big dull red patches; rust has taken
     the rest, in broad blotches, a channel across the plate and a band along the torn edges, which are jagged in steps of two pixels
     or more; the straight edges are the weld seams it parted at, and the paint runs out to them in places. Two shapes: variant 1 bowed (lying on both long edges), variant 2 bent near its north edge, which lifts. */
  const PLATE = {
    1: { prof: [[-0.5, 0.01], [-0.17, 0.07], [0.17, 0.09], [0.5, 0.02]],
      out: [[-0.8, -0.5], [0.56, -0.5], [0.66, -0.4], [0.8, -0.36], [0.72, -0.18], [0.8, -0.04], [0.68, 0.12], [0.78, 0.3], [0.62, 0.5], [0.22, 0.44], [-0.06, 0.5], [-0.34, 0.4], [-0.8, 0.5]],
      paint: [[[-0.8, -0.5], [-0.1, -0.5], [0.0, -0.38], [-0.12, -0.2], [0.06, -0.06], [-0.02, 0.12], [-0.24, 0.18], [-0.36, 0.36], [-0.6, 0.3], [-0.8, 0.34]],
        [[0.12, -0.5], [0.44, -0.5], [0.5, -0.36], [0.4, -0.22], [0.46, -0.04], [0.3, 0.06], [0.16, -0.08], [0.24, -0.26]],
        [[0.06, 0.22], [0.3, 0.16], [0.44, 0.3], [0.36, 0.42], [0.12, 0.4]]],
      spots: [[[-0.5, -0.24], [-0.36, -0.3], [-0.3, -0.16], [-0.44, -0.1]]] },
    2: { prof: [[-0.5, 0.01], [0.14, 0.02], [0.5, 0.1]],
      out: [[-0.66, -0.5], [-0.42, -0.44], [-0.16, -0.5], [0.8, -0.5], [0.8, 0.5], [-0.5, 0.5], [-0.62, 0.36], [-0.8, 0.3], [-0.7, 0.12], [-0.8, -0.06], [-0.68, -0.22], [-0.8, -0.34]],
      paint: [[[-0.16, -0.5], [0.36, -0.5], [0.3, -0.3], [0.42, -0.12], [0.2, 0.0], [0.0, -0.1], [-0.2, -0.04], [-0.3, -0.24]],
        [[0.56, -0.5], [0.8, -0.5], [0.8, 0.5], [0.36, 0.5], [0.42, 0.32], [0.26, 0.2], [0.44, 0.08], [0.6, -0.1], [0.5, -0.3]],
        [[-0.4, 0.16], [-0.1, 0.12], [0.06, 0.3], [-0.12, 0.5], [-0.36, 0.5], [-0.5, 0.36]]],
      spots: [[[0.64, 0.16], [0.74, 0.2], [0.7, 0.32], [0.6, 0.28]]] },
  };
  B.rustedPlate = function (C) { const mk = begin(C), P = PLATE[+C.s.o.variant === 2 ? 2 : 1];
    onPlate(C, P.out, P.prof, 0, 'rptRustO', { tag: 'plate.rust' });
    for (const p of P.paint) onPlate(C, p, P.prof, 0.006, 'rptRedOld', { tag: 'plate.paint' });
    for (const p of P.spots) onPlate(C, p, P.prof, 0.012, 'rptRustO', { tag: 'plate.rust' });
    end(C, mk); };

  /* wireCable: a loop of trawl warp the sea dragged off the wreck, a turn and a quarter of greased wire gone to rust, half in the
     sand: it dives under and comes up again along its length (about a quarter of it is under), and both ends are under. Drawn a little thick for the warp it is
     (0.08 m, about two and a half pixels), so it keeps its tone at 1x rather than breaking into dots. */
  const WIRE = { t: 0.08, seg: 90, turns: 1.25, a: 1.3, b: 0.6 };
  const wireAt = (s) => { const a = 2 * Math.PI * s;
    return [WIRE.a * Math.cos(a) + 0.12 * Math.cos(2 * a + 1.0) - 0.05, WIRE.b * Math.sin(a) + 0.08 * Math.sin(3 * a) + 0.12 * (s - 0.6),
      0.002 + 0.06 * Math.sin(2 * Math.PI * 2.6 * s + 0.4) - (s < 0.08 ? (0.08 - s) * 1.6 : 0) - (s > WIRE.turns - 0.08 ? (s - WIRE.turns + 0.08) * 1.6 : 0)]; };
  B.wireCable = function (C) { const mk = begin(C), h = WIRE.t / 2;
    for (let k = 0; k < WIRE.seg; k++) { const s0 = WIRE.turns * k / WIRE.seg, s1 = WIRE.turns * (k + 1) / WIRE.seg, a = wireAt(s0), b = wireAt(s1);
      if (Math.max(a[2], b[2]) + h <= 0) continue;
      const d = [b[0] - a[0], b[1] - a[1]], L = Math.hypot(d[0], d[1]) || 1, side = [-d[1] / L * h, d[0] / L * h];
      const q = (P, sx, z) => [P[0] + side[0] * sx, P[1] + side[1] * sx, P[2] + z];
      // a square section: its top, its two sides and its underside, each cut at the sand
      above(C, [q(a, -1, h), q(b, -1, h), q(b, 1, h), q(a, 1, h)], 'rptRustO', { tag: 'wire' });
      above(C, [q(a, 1, -h), q(b, 1, -h), q(b, 1, h), q(a, 1, h)], 'rptRustO', { tag: 'wire', b: -1 });
      above(C, [q(a, -1, h), q(b, -1, h), q(b, -1, -h), q(a, -1, -h)], 'rptRustO', { tag: 'wire', b: -1 }); }
    end(C, mk); };

  /* lifebuoy: the trawler's ring, 0.75 across with a 0.45 hole, lying flat where the sea left it. The orange has faded; four bands
     of reflective tape, set on the diagonals so each crosses the crown, are worn to grey; the grab line has rotted away, and the name that was painted on it has worn off (so no
     letters). At this size its round section reads best as three flat steps: the crown all round in one tone (a flat ring), the
     outer side below it on the near half, and the inner side of the hole on the far half. */
  const RING = { R: 0.3, r: 0.075, h: 0.12, crown: 0.055, k: 24, bands: 4 };
  B.lifebuoy = function (C) { const mk = begin(C), { R, r, h, k } = RING;
    // the section from the outer foot over the crown to the inner foot: [radius, z]; the crown is level, the sides near upright
    const prof = [[R + r, 0], [R + r - 0.01, h - 0.03], [R + RING.crown, h], [R - RING.crown, h], [R - r + 0.01, h - 0.03], [R - r, 0]];
    const tape = (j) => j % (k / RING.bands) === 0;
    for (let j = 0; j < k; j++) { const a0 = 2 * Math.PI * (j - 0.5) / k + Math.PI / 4, a1 = a0 + 2 * Math.PI / k, c0 = [Math.cos(a0), Math.sin(a0)], c1 = [Math.cos(a1), Math.sin(a1)];
      const P = (c, p) => [c[0] * p[0], c[1] * p[0], p[1]], mat = tape(j) ? 'rptTape' : 'rptBuoy', tag = tape(j) ? 'buoy.tape' : 'buoy.ring';
      for (let i = 0; i + 1 < prof.length; i++) F(C, [P(c0, prof[i]), P(c1, prof[i]), P(c1, prof[i + 1]), P(c0, prof[i + 1])], mat, { tag, b: i === 2 ? 1 : 0 }); }
    end(C, mk); };

  // ---- round the wreck (second pass): what the sand, the sea and other people have done ---------------------------------------------------
  /* These lie against her or near her: the drifts cover the edge where her bottom goes into the beach, so each sorts by its own south
     edge, in front of her. The sand is the beach's own colour, a step or two about it, its wind ripples broad flat bands. */
  const RF = root.RptFinish, fl = Math.floor, { heap, patch, ropeCoil } = RH.lib;
  Object.assign(NS.RAMP, { rsSand: ['#756a53', '#867a61', '#978a70', '#a7997e', '#b6a88d', '#c4b79c'], rsSandW: ['#5f5644', '#6f6551', '#7f745e', '#8f846c', '#9f947b', '#aea48b'], rsWeed: ['#2c2a18', '#3a3720', '#494529', '#585333', '#67613e', '#76704b'] });
  /* the drift: one bank of sand the whole length of her, thrown up by the south-westerlies along the line where her bottom goes in. It is
     painted, not modelled: three flat shapes lying on one plane, so no facet breaks it. (e, y): y is metres north on the ground plus what the
     height adds on the screen (z x cos 40 / sin 40). Its toe wanders, its crest is one line that swells and falls, the lit side lies between them, and
     behind the crest the lee drops into shade against her plating. It runs out before her bow, where the ebb has scoured instead */
  const DR = { e0: -20.6, e1: 14.6 }, line = (e) => 0.0022 * e * e + 0.098 * e, fade = (e) => Math.min(1, Math.pow(Math.max(0, (e - DR.e0) / 5), 0.7), Math.pow(Math.max(0, (DR.e1 - e) / 8), 0.8));
  const crestAt = (e) => line(e) + fade(e) * (1.05 + 0.26 * Math.sin(e * 0.31 + 0.6) + 0.12 * Math.sin(e * 0.73)), toeAt = (e) => line(e) - fade(e) * (1.75 + 0.42 * Math.sin(e * 0.24 + 2.1) + 0.16 * Math.sin(e * 0.61 + 1)), leeAt = (e) => crestAt(e) + fade(e) * (0.52 + 0.14 * Math.sin(e * 0.45 + 2));
  B.wreckDrift = function (C) { const mk = begin(C), K = 72, X = (i) => DR.e0 + (DR.e1 - DR.e0) * i / K; const band = (lo, hi, z, b, t) => { for (let i = 0; i < K; i++) { const a = X(i), c = X(i + 1); if (hi(a) - lo(a) < 0.02 && hi(c) - lo(c) < 0.02) continue; F(C, [[a, lo(a), z], [c, lo(c), z], [c, hi(c), z], [a, hi(a), z]], 'rsSand', { tag: t, b }); } };
    band(crestAt, leeAt, 0.003, -2, 'sand.lee'); band(toeAt, crestAt, 0.006, 0, 'sand.lit'); band((e) => crestAt(e) - 0.34 * fade(e) * Math.max(0, 0.6 + 0.5 * Math.sin(e * 0.31 + 0.6)), crestAt, 0.009, 1, 'sand.crest');
    // what it has half buried: a plank, a rib of hers, a tyre, a float, the corner of a plate; each with the sand lapped up in front
    const lap = (e, y, w) => patch(C, e, y, w, 0.13, 0.4, 'rsSand', fl(e * 7) + 200, { tag: 'sand.lap', K: 12 }), z = 0.02;
    stick(C, [-14.6, toeAt(-14.6) + 0.55, z], [-13.1, toeAt(-13.1) + 0.95, 0.62], 0.2, 'rfBare', { tag: 'drift.plank' }); lap(-14.6, toeAt(-14.6) + 0.12, 0.4); for (const [e, h] of [[-4.6, 0.95], [-3.9, 0.7]]) { stick(C, [e, toeAt(e) + 0.7, z], [e + 0.16, toeAt(e) + 0.75, h], 0.13, 'rfTinR', { tag: 'drift.rib' }); stick(C, [e + 0.16, toeAt(e) + 0.75, h], [e + 0.5, toeAt(e) + 0.75, h + 0.2], 0.13, 'rfTinR', { tag: 'drift.rib' }); } lap(-4.2, toeAt(-4.2) + 0.28, 0.6);
    for (let i = 0; i < 7; i++) { const a = i * Math.PI / 7, c = a + Math.PI / 7, q = (t, r) => [3.6 + Math.cos(t) * r, toeAt(3.6) + 0.5, z + Math.sin(t) * r]; F(C, [q(a, 0.22), q(c, 0.22), q(c, 0.46), q(a, 0.46)], 'rubber', { tag: 'drift.tyre', b: 1 }); } lap(3.6, toeAt(3.6) + 0.08, 0.55); RH.lib.float(C, 8.4, toeAt(8.4) + 0.16, z); F(C, [[-9.4, toeAt(-9) + 0.5, z], [-8.5, toeAt(-9) + 0.42, z], [-8.65, toeAt(-9) + 0.6, 0.55], [-9.1, toeAt(-9) + 0.6, 0.72]], 'rfTinR', { tag: 'drift.plate' }); lap(-9, toeAt(-9) + 0.1, 0.55); end(C, mk); };
  /* the scour: where the ebb runs round her bow it has dug a pool, wet sand round it */
  B.wreckScour = function (C) { const mk = begin(C); patch(C, 0, 0, 3.7, 1.9, 0.003, 'rsSandW', 71, { K: 22, tag: 'sand.wet' }); patch(C, 0.2, 0.05, 2.7, 1.2, 0.006, 'rgDamp', 73, { K: 20, b: 1, tag: 'pool.edge' }); patch(C, 0.25, 0.08, 2.4, 1.0, 0.009, 'rgWater', 75, { K: 20, b: -1, tag: 'pool.water' }); patch(C, 0.9, 0.3, 1.0, 0.3, 0.012, 'rgWater', 77, { b: 1, tag: 'pool.shine' }); end(C, mk); };
  /* her mast, where it came down: the pole with its crosstree and a light bracket, half sunk, its stay in a loop */
  B.wreckMast = function (C) { const mk = begin(C); stick(C, [-2.6, 0.5, 0.05], [2.3, -0.2, 0.42], 0.2, 'rfTinR', { tag: 'mast.pole' }); stick(C, [0.9, -0.75, 0.12], [1.25, 0.75, 0.62], 0.11, 'rfTinR', { tag: 'mast.tree', b: -1 }); box(C, 2.2, 2.5, -0.36, -0.06, 0.3, 0.58, 'rptIron', { tag: 'mast.head', topB: 1 });
    const ps = []; for (let i = 0; i <= 14; i++) { const a = 0.4 + i / 14 * 4.6; ps.push([-0.9 + Math.cos(a) * 1.15, -0.62 + Math.sin(a) * 0.42, 0.05]); } for (let i = 0; i < 14; i++) stick(C, ps[i], ps[i + 1], 0.075, 'rfTinR', { tag: 'mast.stay', b: -1 }); patch(C, -2.45, 0.42, 0.6, 0.32, 0.14, 'rsSand', 81, { tag: 'sand.lap' }); end(C, mk); };
  /* a ladder somebody left leaning on her, and the box they stood on; its head rests 3 m up her side */
  B.wreckLadder = function (C) { const mk = begin(C), a = [0, -0.7, 0], b = [0.15, 2.3, 3.1], w = 0.24; for (const s of [-w, w]) stick(C, [a[0] + s, a[1], a[2]], [b[0] + s, b[1], b[2]], 0.08, 'rfNew', { tag: 'ladder.rail' }); for (let i = 1; i < 9; i++) { const t = i / 9.4, p = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, 3.1 * t]; if (i !== 6) stick(C, [p[0] - w, p[1], p[2]], [p[0] + w, p[1], p[2]], 0.075, 'rfNew', { tag: 'ladder.rung', b: -1 }); } RH.lib.crate(C, 0.55, -0.7, 0, 0.55, 0.4, 0.3, 'rfBare', 4); end(C, mk); };
  /* plates she has shed, fallen on each other, one on edge in the sand; a frame of hers; a coil of warp gone to rust */
  B.wreckPlates = function (C) { const mk = begin(C), T = RF.make((u, v) => { const h = hsh(fl(u / 0.42), fl(v / 0.36), 91); return [h < 0.35 ? -1 : h > 0.8 ? 1 : 0, h > 0.45 && h < 0.7 ? 'rsLead' : null]; }); const q = (P, b) => F(C, P, 'rfTinR', { tag: 'plate.top', b: b || 0, tex: T, uv: P.map(p => [p[0], p[1] + p[2]]) });
    q([[-1.7, -0.45, 0.06], [0.1, -0.65, 0.1], [0.3, 0.35, 0.16], [-1.0, 0.5, 0.1], [-1.55, 0.25, 0.1]]); q([[-0.5, -0.2, 0.14], [1.35, -0.42, 0.34], [1.5, 0.45, 0.5], [0.4, 0.62, 0.3], [-0.35, 0.5, 0.2]], 1); q([[-1.35, 0.42, 0], [-0.2, 0.55, 0], [-0.05, 0.75, 0.72], [-0.6, 0.72, 1.0], [-1.25, 0.6, 0.62]], -1);
    for (const e of [1.75, 2.1]) { stick(C, [e, 0.5, 0], [e + 0.1, 0.2, 0.75], 0.11, 'rfTinR', { tag: 'plate.frame' }); stick(C, [e + 0.1, 0.2, 0.75], [e + 0.05, -0.35, 1.0], 0.11, 'rfTinR', { tag: 'plate.frame' }); } ropeCoil(C, -2.1, -0.15, 0.36, 2, 'rfTinR'); end(C, mk); };
  NS.RAMP.rsLead = ['#4a3630', '#5d453d', '#71554b', '#86665a', '#9a786a', '#ad8a7b'];
  /* the tide's line against her: weed in a long thin windrow, a float in it, a boot, splintered board */
  B.wreckWrack = function (C) { const mk = begin(C); for (let i = 0; i < 9; i++) { const e = -2.7 + i * 0.66; heap(C, e, Math.sin(i * 0.8) * 0.22, 0.52, 0.2 + 0.08 * hsh(i, 3, 5), 0.12, 'rsWeed', 100 + i, { tag: 'wrack.weed', tex: RF.make((u, v) => [hsh(fl(u / 0.4), fl(v / 0.2), 7) < 0.4 ? -1 : 0, null]) }); } RH.lib.float(C, -1.1, -0.3, 0.02); box(C, 0.85, 1.55, -0.34, -0.22, 0.02, 0.1, 'rfBare', { tag: 'wrack.board', topB: 1 }); box(C, 1.95, 2.13, -0.35, -0.2, 0, 0.3, 'rptIron', { tag: 'wrack.boot' }); box(C, 1.95, 2.13, -0.5, -0.35, 0, 0.11, 'rptIron', { tag: 'wrack.boot', topB: 1 }); end(C, mk); };

  // ---- sizes and feet (metres about the ground point; a walker steps over them, so no collider) ---------------------------------
  const KINDS = {
    rustedPlate: { label: 'A torn sheet of hull plate', size: [1.6, 1, 0.1], foot: null, walk: 'none', layer: 'ground' },
    wireCable: { label: 'A loop of rusted trawl warp, half in the sand', size: [2.7, 1.2, 0.1], foot: null, walk: 'none', layer: 'ground' },
    lifebuoy: { label: 'The trawler’s lifebuoy, faded, its name worn off', size: [0.75, 0.75, 0.12], foot: null, walk: 'none', layer: 'ground' },
    // round the wreck, second pass
    wreckDrift: { label: 'The drift along the wreck', size: [35.2, 5.4, 0.9], foot: null, walk: 'none', layer: 'raised' },
    wreckScour: { label: 'The scour pool at her bow', size: [7.4, 3.8, 0], foot: null, walk: 'none', layer: 'ground' },
    wreckMast: { label: 'Her mast on the sand', size: [5.3, 1.7, 0.7], foot: [-2.5, 2.4, -0.25, 0.45] },
    wreckLadder: { label: 'A ladder left against her', size: [1.6, 1.4, 3.2], foot: [-0.35, 1.1, -0.75, 0.0] },
    wreckPlates: { label: 'Plates fallen on each other', size: [4.7, 1.6, 1.1], foot: [-2.3, 2.3, -0.5, 0.7] },
    wreckWrack: { label: 'The tide line against her', size: [6.0, 1.1, 0.3], foot: null, walk: 'none', layer: 'ground' },
  };
  for (const k in KINDS) NS.KINDS[k] = { label: KINDS[k].label, foot: KINDS[k].foot || [0, 0, 0, 0] };
  root.RptShore = { revision: '1.0 (Rice Point group C, 12-05)', kinds: Object.keys(KINDS), KINDS, PLATE, WIRE, RING };
})(typeof globalThis !== 'undefined' ? globalThis : this);
