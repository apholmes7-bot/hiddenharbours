/* RICE POINT, GROUP E: THE POINT (globalThis.RptPoint).
   The pieces the Rice Point key scenes name with kit "RptPoint" (docs/design/rpt-key-scenes/rpt-key-scenes.json): the point house on
   the bank top, the day beacon at the point's tip, and the rims of the five pools on the ledges below. Drawn on RptHarbour's parts
   (rptHarbour.js: walls, roof, pane, door) through NmcStores' builder and CoastalPass, as groups A to D. Load
   nmc-set-pieces-kit/lib/weatherSky.js, nmc-set-pieces-kit/lib/coastalPass.js, plaza-stores/nmcStores.js and
   rice-point-kit/rptHarbour.js first.

   Everything stands square to the grid and shows its top and its south face, the house its roof and south front, its door on that
   front (the owner's ruling of 12-05). +e east, +n north, z up from the piece's ground point. The look is groups A to D's: no
   keyline, no dither, flat stepped tones, texture only in flat shapes of two pixels or more, single-pane windows lit by night in
   three warm steps and nothing else lit.

   Pieces:  pointHouse . dayMark . poolRim { pool, outline } */
(function (root) {
  'use strict';
  const NS = root.NmcStores, RH = root.RptHarbour; if (!NS || !RH) throw new Error('rptPoint.js: load plaza-stores/nmcStores.js and rice-point-kit/rptHarbour.js first');
  const { F, box, cyl, stick, lamp, wall, TEX, md } = NS.lib, B = NS.B, { turn, roof, pane, door, walls, hole } = RH.lib;
  const begin = (C) => [C.out.length, C.lamps.length, C.st.length];
  const end = (C, mark) => { for (let i = mark[0]; i < C.out.length; i++) { const f = C.out[i]; if (typeof f.tex === 'string') { if (!TEX[f.tex]) throw new Error('rptPoint: no texture ' + f.tex); f.tex = TEX[f.tex]; } }
    turn(C, mark[0], mark[1], mark[2], C.s.o.rot != null ? +C.s.o.rot : 0); };
  Object.assign(NS.RAMP, {
    rptNavGreen: ['#14422c', '#1a5236', '#226242', '#2b734f', '#36855d', '#43976b'],   // a port-hand day board
    rptRedTrim: ['#4a1a16', '#5e221c', '#732b23', '#87352b', '#9a4034', '#ab4c3f'],    // red trim on white clapboard
  });
  Object.assign(TEX, {
    rptClapP: (u, v) => md(v, 0.25) < 0.08 ? -1 : 0,   // clapboard, the lap shadow two pixels (group D's)
    rptFlatP: () => 0,
  });

  // ---- house parts (group D's, for this group's one house) -----------------------------------------------------------------------
  function steps(C, e, w, n, fz) { const k = Math.max(1, Math.round(fz / 0.2)), rise = fz / k;
    for (let i = 0; i < k; i++) box(C, e - w / 2, e + w / 2, n - 0.3 * (k - i), n, i * rise, (i + 1) * rise, 'rptConc', { tag: 'house.step', top: 'rptConc', topB: 1 }); }
  function doorLamp(C, e, n, z) { box(C, e - 0.08, e + 0.08, n - 0.14, n, z - 0.14, z + 0.14, 'rptIron', { tag: 'house.lamp', noN: true }); lamp(C, e, n - 0.2, z - 0.05, '#ffd9a0', 0.45, 3.2); }
  function chimney(C, e0, e1, n0, n1, z0, z1) { box(C, e0, e1, n0, n1, z0, z1 - 0.12, 'rptOchre', { tag: 'house.chimney', noTop: true });
    box(C, e0 - 0.06, e1 + 0.06, n0 - 0.06, n1 + 0.06, z1 - 0.12, z1, 'rptConc', { tag: 'house.chimney.cap', top: 'rptConc' });
    const ec = (e0 + e1) / 2, nc = (n0 + n1) / 2, f = Math.min(e1 - e0, n1 - n0) * 0.3;
    F(C, [[ec - f, nc - f, z1 + 0.01], [ec + f, nc - f, z1 + 0.01], [ec + f, nc + f, z1 + 0.01], [ec - f, nc + f, z1 + 0.01]], 'rptIron', { tag: 'house.chimney.flue', b: -1 }); }
  function vent(C, e, n, z0) { cyl(C, e, n, 0.06, z0 - 0.2, z0 + 0.45, 6, 'rptIron', { tag: 'house.vent', top: 'rptIron' }); }

  /* pointHouse: a storey-and-a-half house on the point's bank top, 10 along e by 8, its front to the ledges: white clapboard with red
     trim, a steep gable roof along e, and a centre gable over a bay that stands 0.4 m proud of the front, the door in the bay and a
     bedroom window up in its gable; two windows either side; a chimney at the east end of the ridge. The home for sale
     (home.rice_point_point_house): it stands empty until it is bought, so the game shows its night picture only once someone lives
     there. */
  B.pointHouse = function (C) { const mk = begin(C), hw = 5, n0 = -3.6, n1 = 4, eave = 3.3, ridge = 7.2, fz = 0.5, nb = -4, bw = 1.4;
    const side = { mat: 'rptWhite', tex: 'rptClapP' }, wins = [[0.8, 1.8], [2.3, 3.3], [6.7, 7.7], [8.2, 9.2]];
    const W = walls(C, -hw, hw, n0, n1, 0, eave, { mat: side.mat, tex: side.tex, gable: ['E', 'W'], ridge, cornerMat: 'rptRedTrim', skirt: fz,
      holes: { S: wins.map(([a, b]) => hole(a, b, 0.95, 2.35)) } });
    for (const [a, b] of wins) pane(C, W.S, a, b, 0.95, 2.35, { frame: 'rptRedTrim' });
    const R = roof(C, -hw, hw, n0, n1, eave, ridge, 'e', 'rptRoof', 'rptRoofT', 0.3, { fascia: 'rptRedTrim' }), s = R.slope;
    // the centre bay and its gable: one front wall from the ground to the gable's peak, proud of the main eave, its roof run back
    // into the main roof (behind the main slope it is hidden)
    const ke = eave + 0.5, zr = ke + bw * 1.0, ov = 0.25;
    const Wb = wall(C, { a: [-bw, nb], b: [bw, nb], out: [0, -1], z0: 0, top: ke, eave: ke, gable: [bw, zr], holes: [hole(0.95, 1.85, fz, fz + 2.0), hole(0.95, 1.85, eave + 0.55, eave + 1.45)],
      mat: side.mat, tex: side.tex, inMat: 'rptBoardG', t: 0.15, tag: 'bay.front', revMat: 'rptTrim' });
    door(C, Wb, 0.95, 1.85, fz, fz + 2.0, { mat: 'rptRedTrim', frame: 'rptRedTrim', tex: 'rptFlatP' }); pane(C, Wb, 0.95, 1.85, eave + 0.55, eave + 1.45, { frame: 'rptRedTrim' });
    for (const e of [-bw, bw]) box(C, e - 0.07, e + 0.07, nb - 0.07, nb + 0.07, 0, ke, 'rptRedTrim', { tag: 'wall.corner' });
    box(C, -bw - 0.04, bw + 0.04, nb - 0.04, n0, 0, fz, 'rptConc', { tag: 'wall.foundation', noTop: true });
    const back = n0 + (zr - eave) / s + 0.3, zb = ke - ov + 0.05, zt = zr + 0.05;
    F(C, [[-bw - ov, nb - ov, zb], [0, nb - ov, zt], [0, back, zt], [-bw - ov, back, zb]], 'rptRoof', { tag: 'bay.roof', tex: 'rptRoofT', uv: [[0, 0], [0, 2], [3, 2], [3, 0]] });
    F(C, [[0, nb - ov, zt], [bw + ov, nb - ov, zb], [bw + ov, back, zb], [0, back, zt]], 'rptRoof', { tag: 'bay.roof', tex: 'rptRoofT', uv: [[0, 2], [0, 0], [3, 0], [3, 2]] });
    for (const [a, b] of [[[-bw - ov, nb - ov + 0.03, zb], [0, nb - ov + 0.03, zt]], [[0, nb - ov + 0.03, zt], [bw + ov, nb - ov + 0.03, zb]]]) F(C, [a, b, [b[0], b[1], b[2] - 0.14], [a[0], a[1], a[2] - 0.14]], 'rptRedTrim', { tag: 'bay.barge', b: -1 });
    chimney(C, 3.0, 3.7, -0.35, 0.35, 6.4, 7.5); vent(C, -3.4, -1.4, eave + 0.05 + (-1.4 - n0) * s);
    steps(C, 0, 1.3, nb, fz); doorLamp(C, 0.8, nb, fz + 2.1);
    C.door = { e: 0, n: nb, z: fz, facing: 'S' };
    end(C, mk); };

  /* dayMark: a port-hand day beacon on the bank top at the point's tip: a square green board, 1.2 m, with a white border, on a
     creosoted post on a concrete footing, braced behind; the board to the south, the approach by the gut (entering, the point lies
     to port: red right returning). No light, no number board. */
  B.dayMark = function (C) { const mk = begin(C), H = 4.9, p = 0.25, z0 = 3.55, z1 = z0 + 1.2, bn = -p / 2 - 0.06;
    box(C, -0.35, 0.35, -0.35, 0.35, 0, 0.3, 'rptConc', { tag: 'mark.footing', top: 'rptConc', topB: 1 });
    box(C, -p / 2, p / 2, -p / 2, p / 2, 0.3, H, 'rptCreo', { tag: 'mark.post', top: 'rptCreo' });
    box(C, -0.19, 0.19, -0.19, 0.19, H, H + 0.06, 'rptGalv', { tag: 'mark.cap', top: 'rptGalv', topB: 1 });
    for (const e of [-0.55, 0.55]) { stick(C, [e * 0.15, p / 2, 2.4], [e, 1.0, 0.18], 0.14, 'rptCreo', { tag: 'mark.brace' }); box(C, e - 0.2, e + 0.2, 0.8, 1.2, 0, 0.18, 'rptConc', { tag: 'mark.footing', top: 'rptConc' }); }
    box(C, -0.6, 0.6, bn - 0.05, bn, z0, z1, 'rptWhite', { tag: 'mark.board', top: 'rptWhite' });                         // the board, white to its edge
    F(C, [[-0.5, bn - 0.06, z0 + 0.1], [0.5, bn - 0.06, z0 + 0.1], [0.5, bn - 0.06, z1 - 0.1], [-0.5, bn - 0.06, z1 - 0.1]], 'rptNavGreen', { tag: 'mark.green', b: 1 });   // the green square inside its white border
    end(C, mk); };

  /* poolRim: what grows round one of the ledges' pools, drawn to the pool's outline (o.outline, metres about the row's point, the
     ground plan's water.pools): rockweed in clumps round the water's edge, hanging a little over it, thicker on the seaward side
     where the rim is lowest; barnacles in patches on the higher rock just behind it. The pool's water is the ground's own still texture,
     so nothing is drawn inside the outline but the weed's edge. Flat on the ledge at the rim's height; shown only while the tide
     is below the rim (the record's WhenTide). */
  const RIM = { step: 0.2, over: 0.06, reach: [0.3, 0.75], lobe: 0.12, gap: 0.22, barn: 5 };
  const seedOf = (str) => { let h = 2166136261; for (const ch of String(str)) { h ^= ch.charCodeAt(0); h = Math.imul(h, 16777619) >>> 0; } return h; };
  B.poolRim = function (C) { const mk = begin(C), o = C.s.o, out = o.outline || [], seed = seedOf(o.pool), ph = (k) => ((seed >>> (k * 5)) & 31) / 31 * 2 * Math.PI;
    if (out.length < 3) throw new Error('poolRim: no outline');
    // the outline resampled every RIM.step along its length; each point's outward direction from the pool's middle
    let cx = 0, cy = 0; for (const [x, y] of out) { cx += x / out.length; cy += y / out.length; }
    const P = []; for (let i = 0; i < out.length; i++) { const a = out[i], b = out[(i + 1) % out.length], L = Math.hypot(b[0] - a[0], b[1] - a[1]), k = Math.max(1, Math.round(L / RIM.step));
      for (let j = 0; j < k; j++) P.push([a[0] + (b[0] - a[0]) * j / k, a[1] + (b[1] - a[1]) * j / k]); }
    const N = P.length, dirOf = (p) => { const dx = p[0] - cx, dy = p[1] - cy, m = Math.hypot(dx, dy) || 1; return [dx / m, dy / m]; };
    // how much weed at each point: a smooth wave round the pool (its phases from the pool's id), more on the south (seaward) side
    const wv = (i) => { const t = i / N * 2 * Math.PI, d = dirOf(P[i]); return 0.5 + 0.3 * Math.sin(2 * t + ph(0)) + 0.25 * Math.sin(3 * t + ph(1)) - 0.25 * d[1]; };
    // its reach out over the rock: more where there is more of it, in lobes (the clumps)
    const reachAt = (i, w) => RIM.reach[0] + (RIM.reach[1] - RIM.reach[0]) * Math.min(1, w) + RIM.lobe * Math.sin(i / N * 2 * Math.PI * 9 + ph(5));
    for (let i = 0; i < N; i++) { const j = (i + 1) % N, wi = wv(i), wj = wv(j); if (Math.min(wi, wj) < RIM.gap) continue;
      const di = dirOf(P[i]), dj = dirOf(P[j]), ri = reachAt(i, wi), rj = reachAt(j, wj);
      const at = (p, d, r) => [p[0] + d[0] * r, p[1] + d[1] * r, 0.01];
      F(C, [at(P[i], di, -RIM.over), at(P[j], dj, -RIM.over), at(P[j], dj, 0.12), at(P[i], di, 0.12)], 'rptWeed', { tag: 'rim.weed', b: -1 });   // wet, at the water
      F(C, [at(P[i], di, 0.12), at(P[j], dj, 0.12), at(P[j], dj, rj), at(P[i], di, ri)], 'rptWeed', { tag: 'rim.weed', b: 1 }); }
    // barnacle patches on the higher (north) side, a little back from the weed
    for (let k = 0; k < RIM.barn; k++) { const i = Math.round(N * (0.1 + 0.18 * k + 0.04 * Math.sin(ph(k + 2)))) % N, d = dirOf(P[i]); if (d[1] < -0.3) continue;
      const r = (wv(i) >= RIM.gap ? reachAt(i, wv(i)) : 0.1) + 0.22 + 0.08 * Math.sin(ph(k + 3)), c = [P[i][0] + d[0] * r, P[i][1] + d[1] * r], s = 0.26 + 0.06 * Math.sin(ph(k + 4)), Q = [];
      for (let q = 0; q < 6; q++) { const a = q / 6 * 2 * Math.PI + ph(k); Q.push([c[0] + Math.cos(a) * s * (q & 1 ? 0.7 : 1), c[1] + Math.sin(a) * s * (q & 1 ? 0.7 : 1), 0.008]); }
      F(C, Q, 'rptBarn', { tag: 'rim.barnacle', b: 1 }); }
    end(C, mk); };

  // ---- sizes, feet and households (metres about the ground point, square to the grid) ---------------------------------------------
  const KINDS = {
    pointHouse: { label: 'The point house', size: [10, 8, 7.5], foot: [-5, 5, -4, 4], building: true, era: 'rustic',   // an older storey-and-a-half (round 7)
      residence: { windows: 5, kitchen: true, bathroom: true, note: 'For sale (home.rice_point_point_house) and empty until bought: the game shows its night picture once someone lives there.',
        rooms: 'the front hall and stair in the centre bay; the parlour to the west; the kitchen to the east at the back, its door to the lane (north) and its window over the ledges; the bathroom off the kitchen (a small window on the east side); three bedrooms in the half storey, one under the centre gable' } },
    dayMark: { label: 'The day beacon on the point (port hand)', size: [1.5, 1.55, 4.96], foot: [-0.35, 0.35, -0.35, 0.35] },
    poolRim: { label: 'Rockweed and barnacles round a ledge pool', foot: null, walk: 'none', layer: 'ground' },
  };
  for (const k in KINDS) NS.KINDS[k] = { label: KINDS[k].label, foot: KINDS[k].foot || [0, 0, 0, 0] };
  root.RptPoint = { revision: '1.1 (Rice Point group E, 12-05: rustic era)', kinds: Object.keys(KINDS), KINDS, RIM };
})(typeof globalThis !== 'undefined' ? globalThis : this);
