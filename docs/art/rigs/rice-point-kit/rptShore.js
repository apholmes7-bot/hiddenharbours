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
  const { F } = NS.lib, B = NS.B, { turn } = RH.lib;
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

  // ---- sizes and feet (metres about the ground point; a walker steps over them, so no collider) ---------------------------------
  const KINDS = {
    rustedPlate: { label: 'A torn sheet of hull plate', size: [1.6, 1, 0.1], foot: null, walk: 'none', layer: 'ground' },
    wireCable: { label: 'A loop of rusted trawl warp, half in the sand', size: [2.7, 1.2, 0.1], foot: null, walk: 'none', layer: 'ground' },
    lifebuoy: { label: 'The trawler’s lifebuoy, faded, its name worn off', size: [0.75, 0.75, 0.12], foot: null, walk: 'none', layer: 'ground' },
  };
  for (const k in KINDS) NS.KINDS[k] = { label: KINDS[k].label, foot: KINDS[k].foot || [0, 0, 0, 0] };
  root.RptShore = { revision: '1.0 (Rice Point group C, 12-05)', kinds: Object.keys(KINDS), KINDS, PLATE, WIRE, RING };
})(typeof globalThis !== 'undefined' ? globalThis : this);
