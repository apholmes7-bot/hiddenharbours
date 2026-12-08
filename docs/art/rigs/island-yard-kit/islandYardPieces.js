/* THE ISLAND'S YARDS: SMALL THINGS BEHIND THE HOUSES (globalThis.IslandYardPieces).
   A henhouse with its run and four hens, a fuel shed with a hand pump and cans, and a kitchen garden bed in four stages.
   Drawn on NmcStores' builder with the shore kit's helpers, through the same rasteriser and camera as every Nine Mile Creek
   and St Peters yard piece (CoastalPass.light, orthographic, 40 degrees, looking north, 32 px = 1 m). No dither, no keyline,
   no painted light, nothing that glows. Load plaza-stores/nmcStores.js and nmc-shore-kit/nmcShorePieces.js first.
   Plan metres (e east, n north, z up), the origin on the ground under the piece's centre, the show face south.
   Pieces:
     henHouse                          a coop on legs: pop hole and ramp, clean-out door, nest box out the west end
     henRun { part: 'back'|'front' }   the wire run the coop stands in: back (north and both sides) and front (south, the gate),
                                       two sprites at one point so a hen inside sorts between them
     hen { plumage, heading, anim, frame }   one pose of one hen: plumage red|white|black|buff, heading 0..7 (0 north,
                                       clockwise, as the gull), anim stand (2 frames) | peck (4) | walk (4)
     fuelShed                          an open-front lean-to: a gas drum with a rotary hand pump, a diesel drum, jerry cans
     kitchenGarden { crop, stage }     a 4 m by 3 m dug bed in a board edge: stage bare (any crop) | seedlings | grown | ready,
                                       crop potato | carrot | cabbage */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SP = root.NmcShorePieces;
  if (!NS || !SP) throw new Error('islandYardPieces.js: load nmcStores.js and nmcShorePieces.js first');
  const { md, hsh, TEX, F, box, flat, stick, cyl } = NS.lib, { bar } = SP.lib;
  const B = NS.B, K = NS.KINDS, r2 = (v) => Math.round(v * 100) / 100, PI = Math.PI;

  // ---- ramps, dark to light: one per plumage, the comb, horn (beak and legs), the garden's greens ------------------------------------
  Object.assign(NS.RAMP, {
    henRed: ['#3e1d12', '#55281a', '#6d3622', '#86462c', '#9e5937', '#b46e45'], henWhite: ['#8c8b84', '#a6a59d', '#bebdb4', '#d3d2c8', '#e5e4da', '#f2f1e8'],
    henBlack: ['#121417', '#1a1d21', '#23272c', '#2d3238', '#383e45', '#444b53'], henBuff: ['#7a5424', '#946a30', '#ae823f', '#c69a52', '#d9b169', '#e8c784'],
    comb: ['#6e1414', '#8a1a1a', '#a82222', '#c22d2a', '#d63e35', '#e4574a'], horn: ['#7a6418', '#957b22', '#ae932f', '#c5aa40', '#d8bf56', '#e6d070'],
    haulm: ['#3b3417', '#4d441d', '#625625', '#786a30', '#8e7f3d', '#a3934c'], carrotT: ['#20401a', '#2b5422', '#386a2b', '#468035', '#569641', '#69ab4f'],
    cabbageL: ['#23382f', '#2e483d', '#3a5a4c', '#486d5c', '#58816d', '#6b957f'], cabHead: ['#4b6440', '#5c784e', '#6e8c5d', '#82a06e', '#97b381', '#adc596'],
  });
  /* textures: lines only, never speckle (a speckle is a dot) */
  const TX = {
    vb: (u) => md(u, 0.16) < 0.035 ? -1 : 0,                                   // vertical boards, a seam every 0.16 m
    rib: (u) => md(u, 0.25) < 0.035 ? -1 : 0,                                  // ribbed tin, a rib every 0.25 m
    rake: (u, v) => md(v, 0.25) < 0.05 ? -1 : 0,                               // raked soil, a furrow every 0.25 m east to west
    edge: (u, v) => md(v, 0.15) < 0.035 ? -1 : 0,                              // the bed's edge boards, laid flat
  };

  // ---- shapes in a turned frame: local (f forward, r right, z up) to plan (e, n, z), forward at heading h (0 north, clockwise) ----------
  const turn = (h, e0, n0) => { const s = Math.sin(h), c = Math.cos(h); return (p) => [e0 + p[0] * s + p[1] * c, n0 + p[0] * c - p[1] * s, p[2]]; };
  const pitch = (a, f0, z0) => { const s = Math.sin(a), c = Math.cos(a); return (p) => [f0 + (p[0] - f0) * c - (p[2] - z0) * s, p[1], z0 + (p[0] - f0) * s + (p[2] - z0) * c]; };
  const poly = (C, xf, pts, mat, o) => { const q = []; for (const p of pts) { const v = xf(p); const l = q[q.length - 1]; if (!l || Math.hypot(l[0] - v[0], l[1] - v[1], l[2] - v[2]) > 1e-6) q.push(v); }
    if (q.length > 2 && Math.hypot(q[0][0] - q[q.length - 1][0], q[0][1] - q[q.length - 1][1], q[0][2] - q[q.length - 1][2]) < 1e-6) q.pop(); if (q.length >= 3) F(C, q, mat, o || {}); };
  /* an ellipsoid at c with radii R, k sides and `rings` bands, through xf */
  function ell(C, xf, c, R, k, rings, mat, o) { const P = (la, lo) => [c[0] + R[0] * Math.cos(la) * Math.cos(lo), c[1] + R[1] * Math.cos(la) * Math.sin(lo), c[2] + R[2] * Math.sin(la)];
    for (let i = 0; i < rings; i++) { const a0 = -PI / 2 + PI * i / rings, a1 = -PI / 2 + PI * (i + 1) / rings;
      for (let j = 0; j < k; j++) { const b0 = 2 * PI * (j + 0.5) / k, b1 = 2 * PI * (j + 1.5) / k; poly(C, xf, [P(a0, b0), P(a0, b1), P(a1, b1), P(a1, b0)], mat, o); } } }
  /* a box in the turned frame */
  function lbox(C, xf, f0, f1, r0, r1, z0, z1, mat, o) { const v = (f, r, z) => [f, r, z];
    for (const q of [[v(f0, r0, z0), v(f1, r0, z0), v(f1, r0, z1), v(f0, r0, z1)], [v(f1, r1, z0), v(f0, r1, z0), v(f0, r1, z1), v(f1, r1, z1)], [v(f1, r0, z0), v(f1, r1, z0), v(f1, r1, z1), v(f1, r0, z1)],
      [v(f0, r1, z0), v(f0, r0, z0), v(f0, r0, z1), v(f0, r1, z1)], [v(f0, r0, z1), v(f1, r0, z1), v(f1, r1, z1), v(f0, r1, z1)]]) poly(C, xf, q, mat, o); }
  const lstick = (C, xf, a, b, t, mat, o) => stick(C, xf(a), xf(b), t, mat, o);
  const post = (C, e, n, w, z0, z1, mat, tag) => box(C, e - w / 2, e + w / 2, n - w / 2, n + w / 2, z0, z1, mat, { tag });

  /* ==================================================================================================================================
     THE HENHOUSE: a coop for four hens on legs, red boards, white trim, a tin roof falling south; the pop hole and its ramp, the
     clean-out door, the nest box out the west end (its lid lifts from outside the run). 1.3 m by 0.9 m; the floor 0.45 m up. */
  const COOP = { e0: -0.65, e1: 0.65, n0: -0.45, n1: 0.45, floor: 0.45, zS: 1.2, zN: 1.4, ov: 0.1, nestW: 0.33, pop: [0.18, 0.44], door: [-0.5, 0.04], rampTo: -1.25 };
  B.henHouse = function (C) { const c = COOP, { e0, e1, n0, n1, floor: zf, zS, zN, ov } = c, zAt = (n) => zS + (n - n0) / (n1 - n0) * (zN - zS), m = 'barn', tag = 'coop';
    for (const e of [e0 + 0.06, e1 - 0.06]) for (const n of [n0 + 0.06, n1 - 0.06]) post(C, e, n, 0.08, 0, zf, 'wood', 'coop.leg');
    box(C, e0 - 0.02, e1 + 0.02, n0 - 0.02, n1 + 0.02, zf - 0.05, zf, 'trimW', { tag: 'coop.sill' });
    F(C, [[e0, n0, zf], [e1, n0, zf], [e1, n0, zS], [e0, n0, zS]], m, { tag, tex: TX.vb, uv: [[e0, zf], [e1, zf], [e1, zS], [e0, zS]] });
    F(C, [[e1, n1, zf], [e0, n1, zf], [e0, n1, zN], [e1, n1, zN]], m, { tag, tex: TX.vb, uv: [[-e1, zf], [-e0, zf], [-e0, zN], [-e1, zN]] });
    for (const e of [e0, e1]) F(C, [[e, n0, zf], [e, n1, zf], [e, n1, zN], [e, n0, zS]], m, { tag, tex: TX.vb, uv: [[n0, zf], [n1, zf], [n1, zN], [n0, zS]] });
    for (const e of [e0 - 0.015, e1 - 0.045]) box(C, e, e + 0.06, n0 - 0.02, n0 + 0.04, zf, zS - 0.03, 'trimW', { tag: 'coop.corner' });
    // the roof: ribbed tin on a white fascia, over the walls by ov
    const ra = n0 - ov, rb = n1 + ov, za = zAt(ra) + 0.04, zb = zAt(rb) + 0.04;
    F(C, [[e0 - ov, ra, za], [e1 + ov, ra, za], [e1 + ov, rb, zb], [e0 - ov, rb, zb]], 'roofC', { tag: 'coop.roof', tex: TX.rib, uv: [[e0 - ov, 0], [e1 + ov, 0], [e1 + ov, 1], [e0 - ov, 1]] });
    F(C, [[e0 - ov, ra, za - 0.07], [e1 + ov, ra, za - 0.07], [e1 + ov, ra, za], [e0 - ov, ra, za]], 'trimW', { tag: 'coop.fascia' });
    // the pop hole, its slide raised above it in two runners, the ramp down to the run with its cleats
    const [p0, p1] = c.pop, sn = n0 - 0.006; F(C, [[p0, sn, zf + 0.04], [p1, sn, zf + 0.04], [p1, sn, zf + 0.34], [p0, sn, zf + 0.34]], 'dark', { tag: 'coop.popHole' });
    box(C, p0 - 0.03, p1 + 0.03, n0 - 0.04, n0 - 0.01, zf + 0.37, zf + 0.6, 'trimW', { tag: 'coop.slide' });
    for (const e of [p0 - 0.07, p1 + 0.03]) box(C, e, e + 0.04, n0 - 0.05, n0 - 0.005, zf + 0.02, zf + 0.62, 'trimW', { tag: 'coop.runner' });
    const pc = (p0 + p1) / 2, rw = 0.15, rn = c.rampTo, rz = (n) => (zf + 0.04) * (n - rn) / (n0 - rn);
    F(C, [[pc - rw, rn, 0.02], [pc + rw, rn, 0.02], [pc + rw, n0 - 0.01, zf + 0.04], [pc - rw, n0 - 0.01, zf + 0.04]], 'wood', { tag: 'coop.ramp' });
    for (let n = rn + 0.12; n < n0 - 0.05; n += 0.16) box(C, pc - rw, pc + rw, n, n + 0.04, rz(n) + 0.01, rz(n) + 0.05, 'lumber', { tag: 'coop.cleat' });
    // the clean-out door: a board panel in a white frame, two strap hinges, a turn button
    const [d0, d1] = c.door, dz0 = zf + 0.08, dz1 = zS - 0.1, dn = n0 - 0.02;
    for (const [a, b2, z0, z1] of [[d0, d0 + 0.05, dz0, dz1], [d1 - 0.05, d1, dz0, dz1], [d0, d1, dz0, dz0 + 0.05], [d0, d1, dz1 - 0.05, dz1]]) box(C, a, b2, dn, n0, z0, z1, 'trimW', { tag: 'coop.doorFrame' });
    for (const z of [dz0 + 0.12, dz1 - 0.16]) box(C, d0 + 0.02, d0 + 0.2, dn - 0.015, dn, z, z + 0.05, 'iron', { tag: 'coop.hinge' });
    box(C, d1 - 0.12, d1 - 0.04, dn - 0.03, dn, (dz0 + dz1) / 2 - 0.05, (dz0 + dz1) / 2 + 0.05, 'wood', { tag: 'coop.latch' });
    // the nest box out the west end: boards below, a tin lid falling west, a pull at its edge
    const ne0 = e0 - c.nestW, nz0 = zf + 0.08, nzW = zf + 0.42, nzE = zf + 0.52, nn0 = -0.3, nn1 = 0.3;
    F(C, [[ne0, nn0, nz0], [e0, nn0, nz0], [e0, nn0, nzE], [ne0, nn0, nzW]], m, { tag: 'coop.nest', tex: TX.vb, uv: [[ne0, nz0], [e0, nz0], [e0, nzE], [ne0, nzW]] });
    F(C, [[ne0, nn1, nz0], [ne0, nn0, nz0], [ne0, nn0, nzW], [ne0, nn1, nzW]], m, { tag: 'coop.nest' });
    F(C, [[e0, nn1, nz0], [ne0, nn1, nz0], [ne0, nn1, nzW], [e0, nn1, nzE]], m, { tag: 'coop.nest' });
    F(C, [[ne0 - 0.05, nn0 - 0.04, nzW - 0.01], [e0, nn0 - 0.04, nzE], [e0, nn1 + 0.04, nzE], [ne0 - 0.05, nn1 + 0.04, nzW - 0.01]], 'roofC', { tag: 'coop.nestLid' });
    box(C, ne0 - 0.04, ne0 + 0.03, -0.06, 0.06, nzW - 0.06, nzW - 0.01, 'iron', { tag: 'coop.nestPull' });
    C.st.push({ id: 'eggs', verb: 'collect', at: [r2(ne0), 0, r2(nzW)], stand: [r2(ne0 - 0.6), 0] }, { id: 'popHole', verb: 'roost', at: [r2(pc), r2(n0), r2(zf + 0.04)], stand: [r2(pc), r2(rn - 0.2)] },
      { id: 'cleanOut', verb: 'clean', at: [r2((d0 + d1) / 2), r2(n0), r2(zf + 0.4)], stand: [r2((d0 + d1) / 2), r2(n0 - 0.7)] });
    C.dims = { w: r2(e1 - ne0 + 0.05), d: r2(n1 - rn), h: r2(zb + 0.0), floor: zf }; };

  /* ==================================================================================================================================
     THE RUN: 3.2 m by 2.4 m of wire on posts, a kick board at its foot, open to the sky; the coop stands in its north-west corner
     (its west end on the run's west line, its north wall on the run's north line, the nest box out through the fence). The gate
     is in the south side. part 'back': the north side and both ends; part 'front': the south side and the gate. */
  const RUN = { w: 3.2, d: 2.4, h: 1.25, gate: [0.5, 1.3], wire: 0.2 };
  const coopAt = () => ({ e: -RUN.w / 2 - COOP.e0, n: RUN.d / 2 - COOP.n1 });            // the coop's origin in the run's frame
  B.henRun = function (C) { const o = C.s.o, part = o.part === 'front' ? 'front' : 'back', W = RUN.w / 2, D = RUN.d / 2, h = RUN.h, cp = coopAt();
    const cE1 = cp.e + COOP.e1, cN0 = cp.n + COOP.n0;                                     // the coop's east end and south wall in the run's frame
    const W2 = 0.035, pw = 0.09, wood = 'wood', wire = 'galv';
    /* one side, a -> b along e (n fixed) or along n (e fixed): a kick board, three wires across, wires up every RUN.wire, a top rail */
    const side = (ax, a, b, at, tagS) => { const L = b - a; if (L <= 0.02) return; const bx = (s0, s1, t0, t1, z0, z1, mat, tg, op) => ax === 'e' ? box(C, s0, s1, t0, t1, z0, z1, mat, Object.assign({ tag: tg }, op)) : box(C, t0, t1, s0, s1, z0, z1, mat, Object.assign({ tag: tg }, op));
      bx(a, b, at - 0.015, at + 0.015, 0, 0.2, wood, tagS + '.kick'); bx(a, b, at - 0.03, at + 0.03, h - 0.06, h, wood, tagS + '.rail');
      for (const z of [0.45, 0.7, 0.95]) bx(a, b, at - 0.015, at + 0.015, z, z + W2, wire, tagS + '.wire');
      const n = Math.max(1, Math.round(L / RUN.wire)); for (let k = 1; k < n; k++) { const s = a + L * k / n; bx(s - W2 / 2, s + W2 / 2, at - 0.012, at + 0.012, 0.2, h - 0.07, wire, tagS + '.wire'); } };
    if (part === 'back') {
      side('e', cE1, W, D, 'run.north'); side('n', -D, cN0, -W, 'run.west'); side('n', -D, D, W, 'run.east');
      for (const [e, n] of [[W, D], [cE1, D], [-W, cN0], [W, 0], [(cE1 + W) / 2, D]]) post(C, e, n, pw, 0, h + 0.05, wood, 'run.post');
      C.st.length = 0; }
    else {
      const [g0, g1] = RUN.gate; side('e', -W, g0 - pw / 2, -D, 'run.south'); side('e', g1 + pw / 2, W, -D, 'run.south');
      for (const e of [-W, -0.55, g0 - pw / 2, g1 + pw / 2, W]) post(C, e, -D, pw, 0, h + 0.05, wood, 'run.post');
      // the gate: a board frame with a brace, wire in it, a latch, shut
      const gz0 = 0.05, gz1 = h - 0.05, gn = -D - 0.05, a = g0 + 0.01, b2 = g1 - 0.01;
      for (const [s0, s1, z0, z1] of [[a, a + 0.06, gz0, gz1], [b2 - 0.06, b2, gz0, gz1], [a, b2, gz0, gz0 + 0.07], [a, b2, gz1 - 0.07, gz1], [a, b2, 0.6, 0.66]]) box(C, s0, s1, gn - 0.02, gn + 0.02, z0, z1, wood, { tag: 'run.gate' });
      stick(C, [a + 0.06, gn - 0.025, gz0 + 0.07], [b2 - 0.06, gn - 0.025, 0.6], 0.05, wood, { tag: 'run.gateBrace' });
      for (let s = a + 0.2; s < b2 - 0.1; s += RUN.wire) box(C, s - W2 / 2, s + W2 / 2, gn - 0.01, gn + 0.01, gz0 + 0.07, gz1 - 0.07, wire, { tag: 'run.gateWire' });
      box(C, b2 - 0.1, b2 + 0.06, gn - 0.05, gn - 0.02, 0.8, 0.86, 'iron', { tag: 'run.latch' });
      C.st.push({ id: 'gate', verb: 'open', at: [r2((g0 + g1) / 2), r2(-D), 0], stand: [r2((g0 + g1) / 2), r2(-D - 0.8)] }); }
    C.dims = { w: RUN.w, d: RUN.d, h: r2(h + 0.05), coop: { e: r2(cp.e), n: r2(cp.n) } }; };

  /* ==================================================================================================================================
     A HEN: about 0.45 m nose to tail and 0.45 m to the top of her tail; legs and beak horn yellow, a single red comb and wattle.
     The pose comes from anim and frame; the hen turns to her heading under the fixed camera and sun (the camera never turns). */
  const PLUMAGE = { red: { body: 'henRed', tail: 'henBlack', tb: 0 }, white: { body: 'henWhite', tail: 'henWhite', tb: -1 }, black: { body: 'henBlack', tail: 'henBlack', tb: -1 }, buff: { body: 'henBuff', tail: 'henBuff', tb: -1 } };
  const ANIM = { stand: 2, peck: 4, walk: 4 };
  /* each pose: head centre [f, z], beak down, body pitch (rad, nose down +), body lift, the two feet's forward offsets [left, right] */
  const POSE = {
    stand: [{ hd: [0.15, 0.37], down: 0, pt: 0, up: 0, ft: [0, 0] }, { hd: [0.16, 0.39], down: 0, pt: -0.04, up: 0.005, ft: [0, 0] }],
    peck: [{ hd: [0.18, 0.31], down: 0, pt: 0.1, up: 0, ft: [0, 0] }, { hd: [0.22, 0.2], down: 1, pt: 0.22, up: 0, ft: [0, 0] }, { hd: [0.24, 0.08], down: 1, pt: 0.34, up: 0, ft: [0, 0] }, { hd: [0.21, 0.2], down: 1, pt: 0.2, up: 0, ft: [0, 0] }],
    walk: [{ hd: [0.18, 0.36], down: 0, pt: 0.04, up: 0, ft: [0.07, -0.05] }, { hd: [0.14, 0.37], down: 0, pt: 0.02, up: 0.012, ft: [0.01, 0.01] }, { hd: [0.18, 0.36], down: 0, pt: 0.04, up: 0, ft: [-0.05, 0.07] }, { hd: [0.14, 0.37], down: 0, pt: 0.02, up: 0.012, ft: [0.01, 0.01] }],
  };
  B.hen = function (C) { const o = C.s.o, pl = PLUMAGE[o.plumage] || PLUMAGE.red, anim = ANIM[o.anim] ? o.anim : 'stand', fr = Math.max(0, Math.min(ANIM[anim] - 1, o.frame | 0)), p = POSE[anim][fr];
    const xf = turn(((o.heading | 0) & 7) * PI / 4, 0, 0), zc = 0.25 + p.up, bx = pitch(p.pt, 0, zc), xb = (q) => xf(bx(q)), tag = 'hen';
    // legs to the ground, toes forward
    for (const [k, s] of [[0, -1], [1, 1]]) { const r = s * 0.045, f = p.ft[k]; lstick(C, xf, [0, r, 0.15 + p.up], [f, r, 0.015], 0.035, 'horn', { tag: 'hen.leg' }); lbox(C, xf, f - 0.02, f + 0.06, r - 0.025, r + 0.025, 0, 0.02, 'horn', { tag: 'hen.foot' }); }
    ell(C, xb, [0, 0, zc], [0.17, 0.13, 0.125], 8, 4, pl.body, { tag });
    lstick(C, xb, [-0.1, 0, zc + 0.02], [-0.19, 0, zc + 0.18], 0.09, pl.tail, { tag: 'hen.tail', b: pl.tb });
    const nb = bx([0.1, 0, zc + 0.05]), [hf, hz] = p.hd; bar(C, xf(nb), xf([hf - 0.01, 0, hz]), 0.05, 0.045, 6, pl.body, { tag: 'hen.neck' });
    ell(C, xf, [hf, 0, hz], [0.06, 0.045, 0.05], 6, 3, pl.body, { tag: 'hen.head' });
    if (!p.down) { lbox(C, xf, hf - 0.045, hf + 0.04, -0.018, 0.018, hz + 0.035, hz + 0.085, 'comb', { tag: 'hen.comb' }); lbox(C, xf, hf + 0.025, hf + 0.06, -0.016, 0.016, hz - 0.085, hz - 0.03, 'comb', { tag: 'hen.wattle' });
      lbox(C, xf, hf + 0.05, hf + 0.095, -0.016, 0.016, hz - 0.02, hz + 0.012, 'horn', { tag: 'hen.beak' }); }
    else { lbox(C, xf, hf - 0.06, hf + 0.02, -0.018, 0.018, hz + 0.03, hz + 0.075, 'comb', { tag: 'hen.comb' }); lbox(C, xf, hf + 0.02, hf + 0.06, -0.016, 0.016, Math.max(0.005, hz - 0.095), hz - 0.035, 'horn', { tag: 'hen.beak' }); }
    C.st.length = 0; C.dims = { w: 0.45, d: 0.25, h: 0.46 }; };

  /* ==================================================================================================================================
     THE FUEL SHED: an open-front lean-to of weathered boards on a concrete pad, its tin roof high at the front so the drums show;
     a red gas drum standing with a rotary hand pump on its bung and a drip tray under the spout, a yellow diesel drum, two red
     cans and a yellow one. 2.2 m by 1.4 m. Gas red, diesel yellow: the fuel brief's split. */
  const SHED = { e0: -1.1, e1: 1.1, n0: -0.7, n1: 0.7, pad: 0.12, zF: 2.25, zB: 1.95, ov: 0.15 };
  B.fuelShed = function (C) { const s = SHED, { e0, e1, n0, n1, pad, zF, zB, ov } = s, zAt = (n) => zF + (n - n0) / (n1 - n0) * (zB - zF), m = 'drift', tag = 'shed';
    box(C, e0 - 0.08, e1 + 0.08, n0 - 0.15, n1 + 0.05, 0, pad, 'conc', { tag: 'shed.pad' });
    F(C, [[e1, n1, pad], [e0, n1, pad], [e0, n1, zB], [e1, n1, zB]], m, { tag, tex: TX.vb, uv: [[-e1, pad], [-e0, pad], [-e0, zB], [-e1, zB]], b: -1 });
    for (const e of [e0, e1]) F(C, [[e, n0, pad], [e, n1, pad], [e, n1, zB], [e, n0, zF]], m, { tag, tex: TX.vb, uv: [[n0, pad], [n1, pad], [n1, zB], [n0, zF]] });
    for (const e of [e0 + 0.05, e1 - 0.05]) post(C, e, n0 + 0.05, 0.1, pad, zF - 0.06, 'drift', 'shed.post');
    box(C, e0, e1, n0, n0 + 0.1, zF - 0.2, zF - 0.06, 'drift', { tag: 'shed.header', b: 1 });
    const ra = n0 - ov, rb = n1 + 0.08, za = zAt(ra) + 0.08, zb = zAt(rb) + 0.08;
    F(C, [[e0 - 0.1, ra, za], [e1 + 0.1, ra, za], [e1 + 0.1, rb, zb], [e0 - 0.1, rb, zb]], 'galv', { tag: 'shed.roof', tex: TX.rib, uv: [[e0, 0], [e1, 0], [e1, 1], [e0, 1]] });
    F(C, [[e0 - 0.1, ra - 0.01, za - 0.08], [e1 + 0.1, ra - 0.01, za - 0.08], [e1 + 0.1, ra - 0.01, za + 0.005], [e0 - 0.1, ra - 0.01, za + 0.005]], 'drift', { tag: 'shed.fascia' });
    // a 205 l drum: 0.58 m across, 0.88 m tall, two rolling hoops and a lid
    const drum = (e, n, mat, tg) => { const r = 0.29, z0 = pad, z1 = pad + 0.88; cyl(C, e, n, r, z0, z1, 12, mat, { tag: tg, top: mat, topB: 0 });
      for (const z of [z0 + 0.29, z0 + 0.59]) cyl(C, e, n, r + 0.012, z, z + 0.04, 12, mat, { tag: tg + '.hoop', b: -1, noTop: true });
      cyl(C, e, n, r - 0.025, z1, z1 + 0.02, 12, mat, { tag: tg + '.lid', topB: 1 }); return z1 + 0.02; };
    const gE = -0.6, gN = 0.05, gz = drum(gE, gN, 'red', 'shed.gasDrum'); drum(0.05, 0.3, 'yel', 'shed.dieselDrum');
    // the rotary hand pump on the gas drum's bung: a body, its crank and handle, the spout over the tray
    const pe = gE + 0.1, pn = gN - 0.05; cyl(C, pe, pn, 0.035, gz, gz + 0.2, 8, 'steel', { tag: 'shed.pumpTube' }); cyl(C, pe, pn, 0.08, gz + 0.2, gz + 0.36, 10, 'iron', { tag: 'shed.pump', top: 'iron', topB: 1 });
    stick(C, [pe + 0.07, pn, gz + 0.3], [pe + 0.24, pn, gz + 0.36], 0.04, 'steel', { tag: 'shed.crank' }); stick(C, [pe + 0.24, pn, gz + 0.36], [pe + 0.24, pn - 0.1, gz + 0.36], 0.05, 'dark', { tag: 'shed.handle' });
    stick(C, [pe - 0.04, pn - 0.05, gz + 0.26], [pe - 0.04, pn - 0.36, gz + 0.22], 0.04, 'steel', { tag: 'shed.spout' }); stick(C, [pe - 0.04, pn - 0.36, gz + 0.22], [pe - 0.04, pn - 0.42, gz + 0.1], 0.04, 'steel', { tag: 'shed.spout' });
    box(C, pe - 0.2, pe + 0.12, n0 - 0.1, n0 + 0.12, pad, pad + 0.05, 'steel', { tag: 'shed.dripTray', topB: -1 });
    // jerry cans, 20 l: 0.34 m wide, 0.17 m deep, 0.47 m tall, three handles on top and a spout cap
    const can = (e, n, mat) => { const w = 0.34, d = 0.17, h = 0.47, z0 = pad; box(C, e - w / 2, e + w / 2, n - d / 2, n + d / 2, z0, z0 + h - 0.05, mat, { tag: 'shed.can' });
      box(C, e - w / 2 + 0.02, e + w / 2 - 0.02, n - d / 2 + 0.02, n + d / 2 - 0.02, z0 + h - 0.05, z0 + h, mat, { tag: 'shed.can', topB: 1 });
      box(C, e - w / 2 + 0.03, e + w / 2 - 0.1, n - 0.02, n + 0.02, z0 + h, z0 + h + 0.04, mat, { tag: 'shed.canHandles', b: -1 });
      cyl(C, e + w / 2 - 0.06, n, 0.03, z0 + h, z0 + h + 0.05, 6, 'dark', { tag: 'shed.canCap' }); };
    can(0.68, 0.32, 'yel'); can(0.5, -0.38, 'red'); can(0.86, -0.36, 'red');
    C.st.push({ id: 'pump', verb: 'fill', at: [r2(pe - 0.04), r2(pn - 0.42), r2(gz + 0.1)], stand: [r2(pe - 0.04), r2(n0 - 0.75)] }, { id: 'cans', verb: 'take', at: [0.68, -0.38, r2(pad + 0.47)], stand: [0.68, r2(n0 - 0.75)] });
    C.dims = { w: r2(e1 - e0 + 0.2), d: r2(n1 - n0 + 0.2), h: r2(za) }; };

  /* ==================================================================================================================================
     THE KITCHEN GARDEN: a dug bed 4 m by 3 m inside a low board edge, its rows running east to west. bare: raked soil (every crop
     before it shows). Potato: four earthed-up ridges 0.7 m apart, a plant every 0.35 m. Carrot: nine rows 0.4 m apart, running north to south so the crowns show between them. Cabbage:
     five rows 0.6 m apart, a plant every 0.6 m. seedlings: the first leaves; grown: full leaf; ready: potato tops dying back
     yellow, carrots' orange shoulders at the soil, cabbages hearted. */
  const BED = { w: 4, d: 3, edge: 0.05, hE: 0.18, soil: 0.14 };
  const CROPS = { potato: { rows: [-1.05, -0.35, 0.35, 1.05], step: 0.35 }, carrot: { cols: [-1.6, -1.2, -0.8, -0.4, 0, 0.4, 0.8, 1.2, 1.6], step: 0.12 }, cabbage: { rows: [-1.2, -0.6, 0, 0.6, 1.2], step: 0.6 } };
  const STAGES = ['bare', 'seedlings', 'grown', 'ready'];
  B.kitchenGarden = function (C) { const o = C.s.o, b = BED, hw = b.w / 2, hd = b.d / 2, t = b.edge, zs = b.soil, stage = STAGES.includes(o.stage) ? o.stage : 'bare', crop = CROPS[o.crop] ? o.crop : null;
    for (const [e0, e1, n0, n1] of [[-hw, hw, -hd, -hd + t], [-hw, hw, hd - t, hd], [-hw, -hw + t, -hd + t, hd - t], [hw - t, hw, -hd + t, hd - t]]) box(C, e0, e1, n0, n1, 0, b.hE, 'wood', { tag: 'garden.edge' });
    const ie0 = -hw + t, ie1 = hw - t, in0 = -hd + t, in1 = hd - t;
    if (stage === 'bare' || !crop) { flat(C, ie0, ie1, in0, in1, zs, 'soil', { tag: 'garden.soil', tex: TX.rake }); C.st.push(...tend()); C.dims = { w: b.w, d: b.d, h: b.hE }; return; }
    flat(C, ie0, ie1, in0, in1, zs, 'soil', { tag: 'garden.soil', b: crop === 'potato' ? -1 : 0 });
    const cr = CROPS[crop], span = (step, inset) => { const out = []; const L = ie1 - ie0 - 2 * inset, n = Math.max(1, Math.round(L / step)); for (let k = 0; k <= n; k++) out.push(ie0 + inset + L * k / n); return out; };
    const jit = (i, j, s) => hsh(i, j, 900 + s);
    if (crop === 'potato') { for (const [j, n] of cr.rows.entries()) {
        // the ridge: a low prism along the row
        const rw = 0.22, rh = 0.12; F(C, [[ie0 + 0.04, n - rw, zs], [ie1 - 0.04, n - rw, zs], [ie1 - 0.04, n, zs + rh], [ie0 + 0.04, n, zs + rh]], 'soil', { tag: 'garden.ridge' });
        F(C, [[ie0 + 0.04, n, zs + rh], [ie1 - 0.04, n, zs + rh], [ie1 - 0.04, n + rw, zs], [ie0 + 0.04, n + rw, zs]], 'soil', { tag: 'garden.ridge', b: 1 });
        if (stage !== 'seedlings') box(C, ie0 + 0.12, ie1 - 0.12, n - 0.17, n + 0.17, zs + 0.06, zs + (stage === 'grown' ? 0.34 : 0.2), stage === 'grown' ? 'leaf' : 'haulm', { tag: 'garden.potatoRow', noTop: true });
        span(cr.step, 0.18).forEach((e, i) => { const h = jit(i, j, 1), z0 = zs + 0.1;
          if (stage === 'seedlings') cyl(C, e, n, 0.09, z0, z0 + 0.07 + 0.02 * h, 6, 'leaf', { tag: 'garden.potato', topB: 1 });
          else if (stage === 'grown') { cyl(C, e, n, 0.21, z0, z0 + 0.28 + 0.06 * h, 7, 'leaf', { tag: 'garden.potato', topB: 0 }); cyl(C, e + 0.03 * (h - 0.5), n + 0.02, 0.14, z0 + 0.28, z0 + 0.42 + 0.06 * h, 6, 'leaf', { tag: 'garden.potato', topB: 1 }); }
          else { cyl(C, e, n, 0.23, z0 - 0.02, z0 + 0.14 + 0.05 * h, 7, 'haulm', { tag: 'garden.potato', topB: 0 }); cyl(C, e + 0.04 * (h - 0.5), n, 0.13, z0 + 0.12, z0 + 0.24 + 0.05 * h, 6, h > 0.55 ? 'haulm' : 'leaf', { tag: 'garden.potato', topB: 1 }); } }); } }
    else if (crop === 'carrot') { const nn = (step) => { const out = [], L = in1 - in0 - 0.3, k = Math.round(L / step); for (let q = 0; q <= k; q++) out.push(in0 + 0.15 + L * q / k); return out; };
      for (const [j, e] of cr.cols.entries()) {
        if (stage === 'seedlings') { box(C, e - 0.035, e + 0.035, in0 + 0.15, in1 - 0.15, zs, zs + 0.06, 'carrotT', { tag: 'garden.carrot', topB: 1 }); continue; }
        const ready = stage === 'ready';
        nn(cr.step).forEach((n, i) => { const h = jit(i, j, 2); if (ready) cyl(C, e, n, 0.12, zs, zs + 0.12, 6, 'carrotT', { tag: 'garden.carrot', b: -1 });
          cyl(C, e, n, ready ? 0.09 : 0.08, ready ? zs + 0.12 : zs, zs + (ready ? 0.32 : 0.22) + 0.05 * h, 6, 'carrotT', { tag: 'garden.carrot', topB: h > 0.5 ? 1 : 0 }); });
        if (ready) nn(0.24).forEach((n, i) => { const s2 = i % 2 ? 1 : -1, ec = e + s2 * 0.15; if (ec < ie0 + 0.1 || ec > ie1 - 0.1) return; cyl(C, ec, n, 0.035, zs, zs + 0.05, 6, 'prodO', { tag: 'garden.carrotCrown', topB: 1 }); }); } }
    else { for (const [j, n] of cr.rows.entries()) span(cr.step, 0.3).forEach((e, i) => { const h = jit(i, j, 3);
        if (stage === 'seedlings') { cyl(C, e, n, 0.1, zs, zs + 0.07, 6, 'cabbageL', { tag: 'garden.cabbage', topB: 1 }); return; }
        if (stage === 'grown') { cyl(C, e, n, 0.24, zs, zs + 0.11, 7, 'cabbageL', { tag: 'garden.cabbage' }); cyl(C, e, n, 0.14, zs + 0.11, zs + 0.2 + 0.03 * h, 6, 'cabbageL', { tag: 'garden.cabbage', topB: 1 }); return; }
        cyl(C, e, n, 0.28, zs, zs + 0.12, 8, 'cabbageL', { tag: 'garden.cabbage' }); cyl(C, e, n, 0.17, zs + 0.12, zs + 0.27, 8, 'cabHead', { tag: 'garden.cabbageHead' }); cyl(C, e, n, 0.12, zs + 0.27, zs + 0.32, 8, 'cabHead', { tag: 'garden.cabbageHead', topB: 1 }); }); }
    C.st.push(...tend()); C.dims = { w: b.w, d: b.d, h: r2(stage === 'grown' && crop === 'potato' ? 0.7 : 0.5) };
    function tend() { return [{ id: 'tendSouth', verb: 'tend', at: [0, r2(-hd), r2(b.hE)], stand: [0, r2(-hd - 0.5)] }, { id: 'tendNorth', verb: 'tend', at: [0, r2(hd), r2(b.hE)], stand: [0, r2(hd + 0.5)] }]; } };

  Object.assign(K, {
    henHouse: { label: 'A henhouse on legs', foot: [r2(COOP.e0 - COOP.nestW), COOP.e1, COOP.n0, COOP.n1] }, henRun: { label: 'The hens’ wire run', foot: [-RUN.w / 2, RUN.w / 2, -RUN.d / 2, RUN.d / 2] },
    hen: { label: 'A hen', foot: [-0.15, 0.15, -0.15, 0.15] }, fuelShed: { label: 'A fuel shed with a hand pump', foot: [SHED.e0, SHED.e1, SHED.n0, SHED.n1] },
    kitchenGarden: { label: 'A kitchen garden bed', foot: [-BED.w / 2, BED.w / 2, -BED.d / 2, BED.d / 2] },
  });
  root.IslandYardPieces = { revision: '0.1 (the island yards, 12-06)', kinds: ['henHouse', 'henRun', 'hen', 'fuelShed', 'kitchenGarden'], plumage: Object.keys(PLUMAGE), anims: ANIM, crops: Object.keys(CROPS), stages: STAGES,
    COOP, RUN, SHED, BED, coopAt, lib: { turn, pitch, ell, lbox } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
