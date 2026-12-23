/* CUMBERLAND, THE RESORT KIT: THE LODGE, THE COTTAGES, THE LAWNS' FURNITURE AND THE WALKS (globalThis.CmbResortPieces).
   Group B of Cumberland's art (docs/design/cmb-key-scenes/README.md): every piece of keyscene.cmb_resort that no kit already draws. Built
   the way the marina's pieces are (cmb-marina-kit/cmbMarinaPieces.js), on NmcStores' builder with Shore Lane's walls, sashes, doors, rails
   and garden furniture: load plaza-stores/nmcStores.js, nmc-shore-kit/lib/shoreLaneLib.js and cmb-marina-kit/cmbMarinaPieces.js first.
   Plan metres (e east, n north, z up), the origin on the ground at the record row's point, the show face south, drawn through the fixed
   camera (orthographic, 40 degrees, looking north, 32 px = 1 m). No dither, no keyline. North Atlantic, the 1980s and 1990s: a shingled
   lodge with a long verandah, painted cottages, white trim, dark roofs; tidier and richer than the harbours, the same palette.

   Signs. Every board sits on its building (or on its own posts) under two gooseneck lamps lit dusk to dawn. A board with plain working
   words carries them painted on (DINING ROOM), and so does a board with the resort's name, THE CUMBERLAND INN, given by the owner on
   2026-12-05; every board's corners are published (C.boards). The boards are painted, lit from outside by their goosenecks.
   Windows. The lodge and the cottages are houses, not marine buildings: one-over-one sashes, one meeting rail, no cross frame, no muntins;
   the dining room's picture windows are single panes. Every pane glows warm after dark (the night picture).

   Kinds:
     cmbLodge          the lodge, 64 x 22 m: three storeys of grey shingle on a fieldstone footing, a long gable roof with six dormers, a
                       cross gable over the entrance, two chimneys; the verandah along the front under a shed roof, its entrance pediment
                       with the name board (THE CUMBERLAND INN); the dining room and bar enclosing the verandah's west 16 m with picture
                       windows, two glazed double doors and the DINING ROOM board
     cmbCottage        a guest cottage on a 9 x 7 m lot { design: 'a' | 'b' | 'c', turned } : a, a storey-and-a-half cape with a shed
                       dormer; b, a gable-front cottage with a screened porch; c, an L with a deck and a sliding door. turned: design a
                       mirrored east for west and painted red (the fourth lot)
     cmbTerraceTable   a round terrace table and four chairs, 2.2 x 2.2 x 0.8 m
     cmbUmbrella       a market umbrella standing in its table { state: 'open' | 'closed' }, 2.6 x 2.6 x 2.5 m open
     cmbLounger        a wooden lounger, its back raised, 0.7 x 1.9 x 0.5 m
     cmbPlanter        a painted timber planter of flowers, 1.2 x 0.6 x 0.6 m
     cmbCroquet        croquet on the lawn: six hoops, the peg, the mallets and balls on their stand, over 14 x 8 m
     cmbPathLamp       a resort path lamp: a white post and a lantern, 0.25 x 0.25 x 1.4 m
     cmbGateSign       the resort's sign at its gate: a board on two posts, blank both faces, two goosenecks a face, a flower bed
     cmbWalk           a length of boardwalk on the lawn { a, b, inDir, outDir, end }: the deck from a to b, its ends cut to meet
                       its neighbours, one step down at an open end (end: 'a', 'b' or 'both')
     cmbWalkModule     a boardwalk module that tiles { type: 'straight' | 'bend' | 'steps' | 'end' }: 2 m straight, the 45 degree
                       turn, three steps down a bank, the closed end
     cmbBankSteps      the steps down the bank from the lodge's lawn to the marina's apron { pts, zs }: two flights of flag treads on timber
                       risers, two landings, a white handrail                                                                          */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SL = root.NmcShoreLane, MP = root.CmbMarinaPieces;
  if (!NS || !SL || !MP) throw new Error('cmbResortPieces.js: load nmcStores.js, shoreLaneLib.js and cmbMarinaPieces.js first');
  const { TEX, F, box, flat, stick, cyl, fbox, lamp } = NS.lib, { wallX, sash, doorX, roofQ, rail, rtable, chairD } = SL.lib, { marineWin, board, kindLast, pxLetters } = MP.lib;
  const B = NS.B, K = NS.KINDS;
  const add = (a, b) => [a[0] + b[0], a[1] + b[1]], sc = (a, k) => [a[0] * k, a[1] * k], dot = (a, b) => a[0] * b[0] + a[1] * b[1];
  const unit = (a) => { const m = Math.hypot(a[0], a[1]) || 1; return [a[0] / m, a[1] / m]; }, left = (d) => [-d[1], d[0]];

  /* ---- shared parts --------------------------------------------------------------------------------------------------------------- */
  /* every wall's head stops a hand under its roof (HEAD): on the roof's own plane the two faces tie, and the wall's top showed through the
     roof in a broken line. The overhang hides the hand */
  const HEAD = 0.1;
  const southWall = (C, e0, e1, n, top, o) => wallX(C, Object.assign({ a: [e0, n], b: [e1, n], out: [0, -1], top: top - HEAD, mat: 'clapW', tex: TEX.clap, tag: 'wall' }, o || {}));
  const sideWall = (C, n0, n1, e, top, sign, o) => wallX(C, Object.assign(sign > 0 ? { a: [e, n0], b: [e, n1], out: [1, 0] } : { a: [e, n1], b: [e, n0], out: [-1, 0] }, { top: top - HEAD, mat: 'clapW', tex: TEX.clap, tag: 'wall' }, o || {}));
  const northWall = (C, e0, e1, n, top, o) => wallX(C, Object.assign({ a: [e1, n], b: [e0, n], out: [0, 1], top: top - HEAD, mat: 'clapW', tex: TEX.clap, tag: 'wall' }, o || {}));
  const gableOutline = (L, z0, top, peakU, peakZ) => [[0, z0], [L, z0], [L, top - HEAD], [peakU, peakZ - HEAD], [0, top - HEAD]];
  /* roofs in flat courses (the owner's word of 2026-12-05): one tone, and a line one pixel deep every COURSE_PX pixels, parallel to the
     eave; no shingle-by-shingle mottle. The spacing is set from how the plane meets the camera at facing 4 (32 px a metre, 40 degrees),
     so a course line is one pixel wide and the courses evenly spaced wherever the plane lies; a plane seen edge-on stays plain */
  const COURSE_PX = 6, CSE = Math.sin(40 * Math.PI / 180), CCE = Math.cos(40 * Math.PI / 180), md = (a, m) => ((a % m) + m) % m;
  /* a point of the piece's frame through the camera at facing dir (nmcStores frame(): the model holds (-e, -n, z), turned dir x 45 degrees);
     at facing 4 the frame's east is the picture's right and its north runs up the picture */
  const pj = (q, dir) => { const th = (dir == null ? 4 : dir) * Math.PI / 4, ct = Math.cos(th), st = Math.sin(th), xr = -q[0] * ct + q[1] * st, yr = -q[0] * st - q[1] * ct; return [xr * 32, -(yr * CSE + q[2] * CCE) * 32]; };
  function courses(a, b, d, dir) { const u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], lu = Math.hypot(...u) || 1, uh = u.map(x => x / lu), w = [d[0] - a[0], d[1] - a[1], d[2] - a[2]], k = w[0] * uh[0] + w[1] * uh[1] + w[2] * uh[2];
    const vv = [w[0] - k * uh[0], w[1] - k * uh[1], w[2] - k * uh[2]], lv = Math.hypot(...vv) || 1, vh = vv.map(x => x / lv), U = pj(uh, dir), V = pj(vh, dir), r = Math.abs(U[0] * V[1] - U[1] * V[0]) / (Math.hypot(U[0], U[1]) || 1);
    if (r < 1) return null; const sp = COURSE_PX / r, t = 1 / r; return (uu, v) => md(v - sp / 2, sp) < t ? -1 : 0; }
  /* a roof quad in courses: the courses run along its eave, the lowest level edge, whichever corner the quad starts from. A slope whose
     eave runs up the picture (the cross gable's, the dormers', a gable-front roof's) stands plain, one flat tone: its courses would run
     up and down, and meet the main roof's level ones in nested corners */
  function roofC(C, a, b, c, d, mat, o) { o = o || {}; const Q = [a, b, c, d]; let k = 0, zl = 1e9;
    for (let i = 0; i < 4; i++) { const p = Q[i], q = Q[(i + 1) % 4]; if (Math.abs(p[2] - q[2]) < 1e-6 && Math.hypot(q[0] - p[0], q[1] - p[1]) > 1e-6 && p[2] < zl) { zl = p[2]; k = i; } }
    const p = Q[k], q = Q[(k + 1) % 4], far = Q[(k + 2) % 4], L = Math.hypot(q[0] - p[0], q[1] - p[1], q[2] - p[2]) || 1, ua = [(q[0] - p[0]) / L, (q[1] - p[1]) / L, (q[2] - p[2]) / L];
    const uv = Q.map(r => { const w = [r[0] - p[0], r[1] - p[1], r[2] - p[2]], u = w[0] * ua[0] + w[1] * ua[1] + w[2] * ua[2]; return [u, Math.hypot(w[0] - u * ua[0], w[1] - u * ua[1], w[2] - u * ua[2])]; });
    const E = pj(ua, C.dir), tex = Math.abs(E[1]) > Math.abs(E[0]) ? null : courses(p, q, far, C.dir); return F(C, Q, mat, { tag: o.tag || 'roof', tex, uv: tex ? uv : null }); }
  /* the marina kit's two gables (cmbMarinaPieces.js gableE, gableN), in courses, the ridge without its cap */
  function gableEC(C, e0, e1, n0, n1, z, p, oh, mat) { const nr = (n0 + n1) / 2, zr = z + (nr - n0) * p, zo = z - oh * p;
    roofC(C, [e0 - oh, n0 - oh, zo], [e1 + oh, n0 - oh, zo], [e1 + oh, nr, zr], [e0 - oh, nr, zr], mat);
    roofC(C, [e1 + oh, n1 + oh, zo], [e0 - oh, n1 + oh, zo], [e0 - oh, nr, zr], [e1 + oh, nr, zr], mat);
    return zr; }   // no ridge cap: the two slopes meet in a clean line (a cap's thin faces tied with the slopes in broken rows)
  function gableNC(C, e0, e1, n0, n1, z, p, oh, mat) { const er = (e0 + e1) / 2, zr = z + (er - e0) * p, zo = z - oh * p;
    roofC(C, [e0 - oh, n1 + oh, zo], [e0 - oh, n0 - oh, zo], [er, n0 - oh, zr], [er, n1 + oh, zr], mat);
    roofC(C, [e1 + oh, n0 - oh, zo], [e1 + oh, n1 + oh, zo], [er, n1 + oh, zr], [er, n0 - oh, zr], mat); return zr; }
  const win11 = (C, Wf, h, o) => sash(C, Wf, h, Object.assign({ lites: [1, 1] }, o || {}));          // one over one: a meeting rail, no cross
  /* a door lantern on a wall frame at u, the Shore Lane door's (shoreLaneLib doorX) */
  /* a wall lantern by a door: incandescent, warm, on the old cottages; the lodge's are LED (the owner's round 7: lamps follow the building's era) */
  function lantern(C, M, u, z, kind) { fbox(C, M, u - 0.03, u + 0.03, z + 0.24, z + 0.3, 0, 0.14, 'iron', { tag: 'lantern.arm' });
    fbox(C, M, u - 0.075, u + 0.075, z, z + 0.24, 0.05, 0.2, 'iron', { tag: 'lantern', em: 'glow:cream' }); fbox(C, M, u - 0.095, u + 0.095, z + 0.24, z + 0.29, 0.03, 0.22, 'iron', { tag: 'lantern.cap' });
    const p = M(u, z + 0.1, 0.3); lamp(C, p[0], p[1], p[2], '#ffc774', 0.5, 4.2); kindLast(C, kind || 'incandescent'); }
  function chimney(C, e, n, z0, z1) { box(C, e - 0.45, e + 0.45, n - 0.35, n + 0.35, z0, z1, 'brick', { tag: 'chimney', tex: TEX.brick, s: { mat: 'brick', tex: TEX.brick } });
    box(C, e - 0.52, e + 0.52, n - 0.42, n + 0.42, z1, z1 + 0.1, 'conc', { tag: 'chimney.cap' }); box(C, e - 0.12, e + 0.12, n - 0.12, n + 0.12, z1 + 0.1, z1 + 0.32, 'terra', { tag: 'chimney.pot' }); }
  /* the bathroom's soil stack and the kitchen's hood vent through a roof: what an exterior shows of the rooms the record lists */
  function ventStack(C, e, n, z) { cyl(C, e, n, 0.055, z - 0.4, z + 0.55, 6, 'galv', { tag: 'vent.stack' }); }
  function hoodVent(C, e, n, z) { box(C, e - 0.16, e + 0.16, n - 0.16, n + 0.16, z - 0.4, z + 0.3, 'galv', { tag: 'vent.hood' }); box(C, e - 0.22, e + 0.22, n - 0.22, n + 0.22, z + 0.3, z + 0.38, 'galv', { tag: 'vent.cap' }); }
  function shrub(C, e, n, r, h, bloom) { cyl(C, e, n, r, 0, h * 0.7, 7, 'leaf', { tag: 'shrub', top: 'leaf' }); cyl(C, e, n, r * 0.7, h * 0.7, h, 7, 'leaf', { tag: 'shrub', top: bloom || 'leaf', topB: bloom ? 1 : 0 }); }
  /* mirror everything built since face, lamp and station counts n0, l0, s0 across e = 0 (east for west), keeping faces outward */
  function mirrorE(C, n0, l0, s0) { for (let i = n0; i < C.out.length; i++) { const f = C.out[i]; f.v = f.v.map(p => [-p[0], p[1], p[2]]).reverse(); if (f.uv) f.uv = f.uv.slice().reverse(); }
    for (let i = l0; i < C.lamps.length; i++) C.lamps[i].p = [-C.lamps[i].p[0], C.lamps[i].p[1], C.lamps[i].p[2]];
    for (let i = s0; i < C.st.length; i++) { const s = C.st[i]; if (s.at) s.at = [-s.at[0], s.at[1], s.at[2]]; if (s.stand) s.stand = [-s.stand[0], s.stand[1]]; }
    if (C.door) C.door.e = -C.door.e; for (const b of C.boards || []) b.corners = b.corners.map(c => [-c[0], c[1], c[2]]).reverse(); }
  /* the same across n = 0 (north for south), for a board's back face */
  function mirrorN(C, n0, l0) { for (let i = n0; i < C.out.length; i++) { const f = C.out[i]; f.v = f.v.map(p => [p[0], -p[1], p[2]]).reverse(); if (f.uv) f.uv = f.uv.slice().reverse(); }
    for (let i = l0; i < C.lamps.length; i++) C.lamps[i].p = [C.lamps[i].p[0], -C.lamps[i].p[1], C.lamps[i].p[2]]; }

  /* ---- a length of walk: the deck from a to b, w wide, its top at z, its ends cut on the bisector with the neighbour's run (inDir at a,
     outDir at b; null: square), its sides down to zb. uv runs along the walk, so the boards lie across it. Returns the four corners. ---- */
  function cutCorners(P, d, q, w) { const m = q ? unit(add(d, q)) : d, c = left(m), k = (w / 2) / dot(c, left(d)); return [add(P, sc(c, -k)), add(P, sc(c, k))]; }   // [right, left]
  function strip(C, a, b, w, z, zb, o) { o = o || {}; const d = unit([b[0] - a[0], b[1] - a[1]]), nl = left(d), [ra, la] = cutCorners(a, d, o.inDir, w), [rb, lb] = cutCorners(b, d, o.outDir, w);
    const Q = [ra, rb, lb, la], uv = (p) => [dot([p[0] - a[0], p[1] - a[1]], d), dot([p[0] - a[0], p[1] - a[1]], nl)];
    F(C, Q.map(p => [p[0], p[1], z]), o.mat || 'deck', { tag: o.tag || 'walk.deck', tex: o.tex || TEX.boards, uv: Q.map(uv) });
    for (let i = 0; i < 4; i++) { const p = Q[i], q = Q[(i + 1) % 4]; if (Math.hypot(q[0] - p[0], q[1] - p[1]) < 1e-3) continue;
      F(C, [[p[0], p[1], zb], [q[0], q[1], zb], [q[0], q[1], z], [p[0], p[1], z]], i === 1 ? (o.riser || o.side || 'wood') : (o.side || 'wood'), { tag: i === 1 ? 'walk.riser' : 'walk.side' }); }
    return Q; }
  /* a walk's run from a to b, its deck z above the ground; at an open end (endA, endB) the deck stops 0.4 m short and one step at half
     its height brings the walker down to the grass or the sand */
  function walkRun(C, a, b, w, z, o) { o = o || {}; const d = unit([b[0] - a[0], b[1] - a[1]]), L = Math.hypot(b[0] - a[0], b[1] - a[1]), ST = 0.4;
    const pa = o.endA ? add(a, sc(d, ST)) : a, pb = o.endB ? add(b, sc(d, -ST)) : b;
    strip(C, pa, pb, w, z, 0, { inDir: o.endA ? null : o.inDir, outDir: o.endB ? null : o.outDir });
    if (o.endB) strip(C, pb, b, w, z / 2, 0, { tag: 'walk.step', mat: 'deck', tex: TEX.boards });
    if (o.endA) strip(C, a, pa, w, z / 2, 0, { tag: 'walk.step', mat: 'deck', tex: TEX.boards });
    return L; }

  /* ================================================================================================================================
     THE LODGE, 64 x 22 m on its lot (e -32..32, n -11..11 about the lot's centre). Three storeys of grey cedar shingle, 3.2 m a floor, on a
     fieldstone footing 0.6 m high; a gable roof (ridge east-west, 7/12) with six gable dormers and two brick chimneys; a cross gable 12 m
     wide over the entrance with two attic windows. Along the front, 3 m deep: the verandah (e -16..32) on white posts with a baluster
     rail, its shed roof, three steps at the middle under an entrance pediment carrying the name board (blank: the resort has no name yet);
     and the dining room and bar (e -32..-16), the verandah closed in with picture windows and two glazed double doors onto the terrace,
     the DINING ROOM board over its middle window. Inside (not drawn): the lobby, the dining room, the bar, a commercial kitchen, guest
     rooms each with a bath, guest washrooms, as the record lists. ================================================================== */
  B.cmbLodge = function (C) {
    const e0 = -32, e1 = 32, n0 = -8, n1 = 11, nv = -11, fz = 0.6, fl3 = 3.2, eave = fz + 3 * fl3, p = 7 / 12, cg = 6, pc = 0.75, peak = eave + cg * pc, vz = 3.78, vw = 4.3;
    box(C, e0 - 0.08, e1 + 0.08, n0 - 0.08, n1 + 0.08, 0, fz, 'conc', { tag: 'footing', noTop: true, s: { mat: 'conc', tex: TEX.fieldstone } });
    // the front wall's openings: ground floor behind the verandah (east of the dining room), the two upper floors, the cross gable's attic
    const U = (e) => e - e0, H = [], W1 = [], W2 = [], W3 = [], AT = [];
    const reg = []; for (let k = 0; k < 20; k++) reg.push(1.6 + 3.2 * k);
    for (const u of [17.6, 20.8, 24.0, 27.4, 36.6, 40.0, 43.2, 46.4, 49.6, 52.8, 56.0, 59.2, 62.4]) W1.push({ u0: u - 0.55, u1: u + 0.55, z0: fz + 0.8, z1: fz + 2.55 });
    for (const u of reg.filter(u => u < 26 || u > 38).concat([27.4, 36.6])) W2.push({ u0: u - 0.55, u1: u + 0.55, z0: fz + fl3 + 0.75, z1: fz + fl3 + 2.45 });
    for (const u of reg.filter(u => u < 26 || u > 38).concat([28.4, 32, 35.6])) W3.push({ u0: u - 0.55, u1: u + 0.55, z0: fz + 2 * fl3 + 0.75, z1: fz + 2 * fl3 + 2.45 });
    for (const u of [31.1, 32.9]) AT.push({ u0: u - 0.5, u1: u + 0.5, z0: eave + 0.45, z1: eave + 1.75 });
    const DOOR = { u0: 30.6, u1: 33.4, z0: fz, z1: fz + 2.5 };
    // the front wall to the eave, and the cross gable's end above it as a wall of its own: one outline with both would have a corner
    // turned in where the eave meets the gable, and the lighting pass fills a face from its first corner, across that turn and over the roof
    const front = southWall(C, e0, e1, n0, eave, { mat: 'shingleG', tex: TEX.shingle, z0: fz, holes: W1.concat(W2, W3, [DOOR]) });
    for (const h of W1.concat(W2, W3)) win11(C, front, h);
    const atU = U(-cg), AG = AT.map(h => Object.assign({}, h, { u0: h.u0 - atU, u1: h.u1 - atU }));
    const gEnd = southWall(C, -cg, cg, n0, peak, { mat: 'shingleG', tex: TEX.shingle, z0: eave - HEAD, holes: AG, outline: [[0, eave - HEAD], [2 * cg, eave - HEAD], [cg, peak - HEAD]] });
    for (const h of AG) win11(C, gEnd, h);
    MP.lib.glassDoor ? MP.lib.glassDoor(C, front, DOOR, { leaves: 2 }) : doorX(C, front, DOOR, { french: true, mat: 'navy' });
    lantern(C, front.M, 30.05, fz + 1.75, 'LED'); lantern(C, front.M, 33.95, fz + 1.75, 'LED');
    for (const sg of [-1, 1]) sideWall(C, n0, n1, sg > 0 ? e1 : e0, eave, sg, { mat: 'shingleG', tex: TEX.shingle, z0: fz, outline: gableOutline(n1 - n0, fz, eave, (n1 - n0) / 2, eave + (n1 - n0) / 2 * p) });
    northWall(C, e0, e1, n1, eave, { mat: 'shingleG', tex: TEX.shingle, z0: fz });
    // trim stops a hand under the roof: the overhang falls away from the wall's head, and a board standing to the eave would poke through it
    for (const e of [e0, e1]) box(C, e - 0.1, e + 0.1, n0 - 0.1, n0 + 0.1, fz, eave - 0.1, 'trimW', { tag: 'trim.corner' });
    for (const z of [fz + fl3 - 0.12, fz + 2 * fl3 - 0.12]) box(C, e0 - 0.05, e1 + 0.05, n0 - 0.08, n0 - 0.01, z, z + 0.12, 'trimW', { tag: 'trim.belt' });
    // no frieze board under the eave: the overhang hides the wall's top 0.64 m from the camera, and a board there, a hand under the roof,
    // threw a row of the sun's specks onto the roof's lowest courses
    // the roofs: the main gable, the cross gable meeting its south slope
    const zr = gableEC(C, e0, e1, n0, n1, eave, p, 0.45, 'roofA'), nMeet = n0 + (peak - eave) / p;
    for (const sg of [-1, 1]) roofC(C, [sg * (cg + 0.35), n0 - 0.5, eave - 0.35 * pc], [0, n0 - 0.5, peak + 0.03], [0, nMeet + 0.3, peak + 0.03], [sg * (cg + 0.35), nMeet + 0.3, eave - 0.35 * pc], 'roofA');
    for (const sg of [-1, 1]) stick(C, [sg * (cg + 0.4), n0 - 0.52, eave - 0.4 * pc], [0, n0 - 0.52, peak + 0.06], 0.14, 'trimW', { tag: 'trim.rake' });
    // six gable dormers on the south slope, a sash in each (their cheeks run back into the roof, which hides what lies under it)
    const nd = n0 + 1.3, zd = eave + 1.3 * p, onRoof = (z) => n0 + (z - eave) / p;     // where a height meets the main roof's south slope
    for (const e of [-27, -20, -13, 13, 20, 27]) { const dz = zd + 1.55, dp = dz + 0.7;
      const dw = southWall(C, e - 0.95, e + 0.95, nd, dz, { mat: 'shingleG', tex: TEX.shingle, z0: zd - 0.3, outline: [[0, zd - 0.3], [1.9, zd - 0.3], [1.9, dz], [0.95, dp], [0, dz]], holes: [{ u0: 0.42, u1: 1.48, z0: zd + 0.2, z1: dz - 0.12 }] });
      win11(C, dw, { u0: 0.42, u1: 1.48, z0: zd + 0.2, z1: dz - 0.12 });
      for (const sg of [-1, 1]) box(C, e + sg * 0.95 - 0.06, e + sg * 0.95 + 0.06, nd, nd + 3.2, zd - 0.3, dz, 'shingleG', { tag: 'dormer.cheek', noTop: true, noS: true });
      for (const sg of [-1, 1]) roofC(C, [e + sg * 1.12, nd - 0.18, dz - 0.1], [e, nd - 0.18, dp + 0.03], [e, onRoof(dp + 0.03), dp + 0.03], [e + sg * 1.12, onRoof(dz - 0.1), dz - 0.1], 'roofA'); }
    for (const e of [-14, 14]) chimney(C, e, (n0 + n1) / 2 + 0.6, zr - 1.5, zr + 1.6);
    // the verandah: its deck on a lattice skirt, posts, rail (open over the steps), the shed roof over it and the dining room
    const vRoof = (n) => (vz - 0.12) + (n - (nv - 0.3)) * (vw - vz + 0.12) / (n0 - nv + 0.3);     // the shed roof's underside over n
    box(C, -16, e1, nv, n0, 0, fz, 'deck', { tag: 'verandah.deck', topTex: TEX.boardsN, s: { mat: 'trimW', tex: TEX.grille }, noN: true });
    for (let e = -16; e <= e1 + 1e-6; e += 3) box(C, e - 0.09, e + 0.09, nv + 0.06, nv + 0.24, fz, vRoof(nv + 0.06) - 0.02, 'trimW', { tag: 'verandah.post' });
    rail(C, [-16, nv + 0.15], [e1, nv + 0.15], fz, { gaps: [[16 - 2.6, 16 + 2.6]] }); rail(C, [e1 - 0.15, nv + 0.15], [e1 - 0.15, n0], fz);
    roofQ(C, [e1 + 0.3, nv - 0.3, vz - 0.12], [e0 - 0.3, nv - 0.3, vz - 0.12], [e0 - 0.3, n0, vw], [e1 + 0.3, n0, vw], 'roofA', { tag: 'roof.verandah', tex: TEX.rib });
    box(C, e0 - 0.3, e1 + 0.3, nv - 0.36, nv - 0.28, vz - 0.3, vz - 0.1, 'trimW', { tag: 'trim.fascia' });
    for (const e of [-10, -1.5, 1.5, 10, 22]) { box(C, e - 0.1, e + 0.1, -9.6, -9.4, vz - 0.12, vz + 0.1, 'cream', { tag: 'verandah.light', em: 'glow:cream' }); lamp(C, e, -9.5, vz - 0.1, '#ffd9a0', 0.5, 4.5); kindLast(C, 'LED'); }
    // the steps and the entrance pediment over them, the name board on its frieze under two goosenecks
    for (let k = 0; k < 3; k++) box(C, -2.6, 2.6, nv - 0.4 * (k + 1), nv - 0.4 * k, 0, fz - 0.2 * k, 'deck', { tag: 'verandah.step', topTex: TEX.boardsE });
    for (const sg of [-1, 1]) box(C, sg * 2.6 - 0.08, sg * 2.6 + 0.08, nv - 1.2, nv, 0, fz + 0.1, 'trimW', { tag: 'verandah.cheek' });
    const pf = 3.3, pz = vz - 0.15, pt = pz + 1.25, pp = pt + 1.45;
    southWall(C, -pf, pf, nv - 0.32, pp, { mat: 'trimW', tex: TEX.clap, z0: pz, outline: [[0, pz], [2 * pf, pz], [2 * pf, pt - HEAD], [pf, pp - HEAD], [0, pt - HEAD]] });
    gableNC(C, -pf, pf, nv - 0.45, n0 + 0.2, pt, (pp - pt) / pf, 0.18, 'roofA');
    board(C, 'name', -2.25, 2.25, nv - 0.32, pz + 0.18, pt - 0.12, { words: 'THE CUMBERLAND INN', mat: 'fence', ink: 'trimW' });   // the owner's name, 2026-12-05
    // the dining room and bar: the verandah closed in along e -32..-16, picture windows, two glazed double doors, the DINING ROOM board
    const DW = [{ u0: 0.5, u1: 3.5, z0: fz + 0.4, z1: fz + 2.4 }, { u0: 6.8, u1: 9.2, z0: fz + 0.4, z1: fz + 1.95 }, { u0: 12.5, u1: 15.5, z0: fz + 0.4, z1: fz + 2.4 }], DD = [{ u0: 4.3, u1: 6.1, z0: fz, z1: fz + 2.3 }, { u0: 9.9, u1: 11.7, z0: fz, z1: fz + 2.3 }];
    const dTop = vRoof(nv - 0.1) - 0.02, dfront = southWall(C, e0, -16, nv, dTop, { mat: 'shingleG', tex: TEX.shingle, z0: fz, holes: DW.concat(DD) });
    box(C, e0, -16, nv, n0, 0, fz, 'conc', { tag: 'footing', noTop: true, noN: true, s: { mat: 'conc', tex: TEX.fieldstone } });
    for (const h of DW) marineWin(C, dfront, h); for (const h of DD) MP.lib.glassDoor ? MP.lib.glassDoor(C, dfront, h, { leaves: 2 }) : doorX(C, dfront, h, { french: true, mat: 'navy' });
    for (const [a, b] of [[e0, nv], [-16, nv]]) box(C, a - 0.1, a + 0.1, b - 0.1, b + 0.1, fz, dTop, 'trimW', { tag: 'trim.corner' });
    box(C, e0 - 0.1, -16 + 0.1, nv - 0.1, nv - 0.01, fz - 0.08, fz, 'trimW', { tag: 'trim.sill' });
    board(C, 'dining', -25.3, -22.7, nv, fz + 2.1, fz + 2.62, { words: 'DINING ROOM', mat: 'fence', ink: 'trimW' });
    // steps down from each dining door to the terrace
    for (const [a, b] of DD.map(h => [e0 + h.u0 - 0.2, e0 + h.u1 + 0.2])) for (let k = 0; k < 3; k++) box(C, a, b, nv - 0.35 * (k + 1), nv - 0.35 * k, 0, fz - 0.2 * k, 'conc', { tag: 'dining.step' });
    C.fronts = [{ id: 'diningFront', what: 'the dining room and bar’s front onto the terrace, drawn on the lodge', corners: [[e0, nv, 0], [-16, nv, 0], [-16, nv, vz], [e0, nv, vz]] }];
    C.dims = { w: 64, d: 22, h: +(zr + 1.9).toFixed(2), floor: fz };
    C.door = { e: 0, n: n0, z: fz, facing: 'S' };
    C.st.push({ id: 'lodgeDoor', verb: 'enter', at: [0, n0, fz], stand: [0, -9.5] }, { id: 'diningDoorWest', verb: 'enter', at: [e0 + 5.2, nv, fz], stand: [e0 + 5.2, nv - 1.6] },
      { id: 'diningDoorEast', verb: 'enter', at: [e0 + 10.8, nv, fz], stand: [e0 + 10.8, nv - 1.6] }, { id: 'verandahSteps', verb: 'climb', at: [0, nv, fz], stand: [0, nv - 1.8] }); };
  K.cmbLodge = { label: 'The resort’s lodge', foot: [-32.1, 32.1, -12.2, 11.1] };

  /* ================================================================================================================================
     A GUEST COTTAGE on its 9 x 7 m lot. Each has a kitchenette and a bathroom with a shower, as the record lists; the exterior shows them:
     the kitchen's window over the sink and its hood vent, the bathroom's small frosted window and its soil stack through the roof.
     a  a storey-and-a-half cape, 7.6 x 4.8 m: pale yellow clapboard, green shutters, a centre door under a gabled hood, a shed dormer
     b  a gable-front cottage, 6.4 x 6.6 m: grey shingle, a screened porch under the main gable, a stovepipe
     c  an L, 5.2 x 3.8 m and a 3.4 x 6 m wing: white clapboard, blue-grey trim, a deck in the L with a sliding door, a picture window
     turned: design a mirrored east for west and painted barn red with navy shutters (the fourth lot, the plan's recommended answer) === */
  B.cmbCottage = function (C) { const o = C.s.o, d = o.design || 'a', n0c = C.out.length, l0 = C.lamps.length, s0 = C.st.length;
    if (d === 'b') cottageB(C); else if (d === 'c') cottageC(C); else cottageA(C, o.turned ? { wall: 'barn', shutter: 'navy', door: 'fence' } : { wall: 'butter', shutter: 'fence', door: 'navy' });
    if (o.turned) mirrorE(C, n0c, l0, s0); };
  function cottageA(C, pnt) { const e0 = -3.8, e1 = 3.8, n0 = -1.6, n1 = 3.2, fz = 0.35, eave = fz + 2.7, p = 1.0, nr = (n0 + n1) / 2, zr = eave + (nr - n0) * p;
    box(C, e0 - 0.05, e1 + 0.05, n0 - 0.05, n1 + 0.05, 0, fz, 'conc', { tag: 'footing', noTop: true });
    const H = [{ u0: 1.0, u1: 2.2, z0: fz + 0.75, z1: fz + 2.15 }, { u0: 3.3, u1: 4.3, z0: fz, z1: fz + 2.05 }, { u0: 5.5, u1: 6.5, z0: fz + 1.05, z1: fz + 2.15 }];
    const front = southWall(C, e0, e1, n0, eave, { mat: pnt.wall, z0: fz, holes: H });
    win11(C, front, H[0], { shutter: pnt.shutter }); win11(C, front, H[2], { shutter: pnt.shutter });       // the kitchen's window over the sink
    doorX(C, front, H[1], { mat: pnt.door, glass: true }); lantern(C, front.M, 4.6, fz + 1.7);
    fbox(C, front.M, 6.85, 7.15, fz + 2.2, fz + 2.45, 0, 0.18, 'galv', { tag: 'vent.hood' });
    for (const sg of [-1, 1]) sideWall(C, n0, n1, sg > 0 ? e1 : e0, eave, sg, { mat: pnt.wall, z0: fz, outline: gableOutline(n1 - n0, fz, eave, (n1 - n0) / 2, zr) });
    northWall(C, e0, e1, n1, eave, { mat: pnt.wall, z0: fz });
    for (const e of [e0, e1]) box(C, e - 0.07, e + 0.07, n0 - 0.07, n0 + 0.07, fz, eave - 0.1, 'trimW', { tag: 'trim.corner' });
    box(C, e0 - 0.05, e1 + 0.05, n0 - 0.08, n0 - 0.01, eave - 0.3, eave - 0.1, 'trimW', { tag: 'trim.frieze' });
    gableEC(C, e0, e1, n0, n1, eave, p, 0.3, 'roofA');
    // the door's gabled hood on two brackets, the stoop and its step
    const hz = fz + 2.3; gableNC(C, -0.75, 0.75, n0 - 0.7, n0, hz, 0.7, 0.06, 'roofA');
    southWall(C, -0.75, 0.75, n0 - 0.7, hz + 0.53, { mat: 'trimW', tex: null, z0: hz - 0.08, outline: [[0, hz - 0.08], [1.5, hz - 0.08], [1.5, hz - 0.04], [0.75, hz + 0.485], [0, hz - 0.04]] });   // a hand under its little roof (its overhang is 0.06)
    for (const sg of [-1, 1]) stick(C, [sg * 0.68, n0 - 0.02, hz - 0.55], [sg * 0.68, n0 - 0.62, hz - 0.06], 0.07, 'trimW', { tag: 'hood.bracket' });
    box(C, -0.9, 0.9, n0 - 0.9, n0, 0, fz, 'brick', { tag: 'stoop', topTex: TEX.brick }); box(C, -0.9, 0.9, n0 - 1.25, n0 - 0.9, 0, fz / 2, 'brick', { tag: 'stoop.step' });
    // the shed dormer: a bedroom sash and the bathroom's frosted light
    const nd = n0 + 1.0, zd = eave + 1.0 * p, dz = zd + 0.95, back = nr - 0.05, zb = zr - 0.05;
    const dw = southWall(C, -2.4, 2.4, nd, dz, { mat: pnt.wall, z0: zd - 0.25, holes: [{ u0: 0.7, u1: 1.7, z0: zd + 0.15, z1: dz - 0.1 }, { u0: 3.35, u1: 3.95, z0: zd + 0.35, z1: dz - 0.12 }] });
    win11(C, dw, { u0: 0.7, u1: 1.7, z0: zd + 0.15, z1: dz - 0.1 }); marineWin(C, dw, { u0: 3.35, u1: 3.95, z0: zd + 0.35, z1: dz - 0.12 }, { glass: 'frost' });
    for (const sg of [-1, 1]) box(C, sg * 2.4 - 0.05, sg * 2.4 + 0.05, nd, back, zd - 0.25, dz, pnt.wall, { tag: 'dormer.cheek', noTop: true, noS: true });
    roofC(C, [2.55, nd - 0.15, dz + 0.04], [-2.55, nd - 0.15, dz + 0.04], [-2.55, back, zb], [2.55, back, zb], 'roofA');
    chimney(C, 2.9, nr + 0.2, zr - 1.2, zr + 0.9); ventStack(C, -1.2, nr + 0.9, zr - 0.4);
    shrub(C, -2.4, n0 - 0.55, 0.38, 0.75); shrub(C, 2.4, n0 - 0.55, 0.38, 0.75, 'pink');
    C.dims = { w: 7.6, d: 4.8, h: +(zr + 1.2).toFixed(2), floor: fz }; C.door = { e: 0, n: n0, z: fz, facing: 'S' };
    C.st.push({ id: 'cottageDoor', verb: 'enter', at: [0, n0, fz], stand: [0, n0 - 1.6] }); }
  function cottageB(C) { const e0 = -3.2, e1 = 3.2, n0 = -0.8, n1 = 3.4, np = -3.2, fz = 0.4, eave = fz + 2.6, p = 0.85, zr = eave + (e1 - e0) / 2 * p, wall = 'shingleG', tx = TEX.shingle;
    box(C, e0 - 0.05, e1 + 0.05, np - 0.05, n1 + 0.05, 0, fz, 'conc', { tag: 'footing', noTop: true });
    // the house behind the porch, its sides, its back
    southWall(C, e0, e1, n0, eave, { mat: wall, tex: tx, z0: fz });
    for (const sg of [-1, 1]) sideWall(C, np, n1, sg > 0 ? e1 : e0, eave, sg, { mat: wall, tex: tx, z0: fz });
    northWall(C, e0, e1, n1, eave, { mat: wall, tex: tx, z0: fz, outline: gableOutline(e1 - e0, fz, eave, (e1 - e0) / 2, zr) });
    // the screened porch: a shingled knee wall, white posts, dark screens, the screen door and its steps
    box(C, e0, e1, np, n0, 0, fz, 'deck', { tag: 'porch.deck', noN: true, s: { mat: wall, tex: tx } });
    const kz = fz + 0.7, sz = eave - 0.3, posts = [e0 + 0.07, -0.62, 0.62, e1 - 0.07];
    for (const [a, b] of [[e0, -0.62], [0.62, e1]]) { box(C, a, b, np, np + 0.1, fz, kz, wall, { tag: 'porch.knee', s: { mat: wall, tex: tx } }); box(C, a, b, np - 0.02, np + 0.12, kz, kz + 0.06, 'trimW', { tag: 'porch.cap' });
      box(C, a, b, np + 0.04, np + 0.06, kz + 0.06, sz, 'slateB', { tag: 'porch.screen' }); }
    for (const e of posts) box(C, e - 0.07, e + 0.07, np, np + 0.14, fz, sz + 0.05, 'trimW', { tag: 'porch.post' });
    box(C, e0, e1, np - 0.02, np + 0.12, sz, sz + 0.3, 'trimW', { tag: 'porch.beam' });
    box(C, -0.55, 0.55, np + 0.03, np + 0.06, fz + 0.02, sz - 0.05, 'slateB', { tag: 'porch.screenDoor' });
    for (const [a, b, c, dd] of [[-0.55, -0.48, fz, sz - 0.05], [0.48, 0.55, fz, sz - 0.05], [-0.55, 0.55, fz + 0.95, fz + 1.02], [-0.55, 0.55, sz - 0.12, sz - 0.05], [-0.55, 0.55, fz + 0.02, fz + 0.1]]) box(C, a, b, np, np + 0.03, c, dd, 'trimW', { tag: 'porch.doorFrame' });
    box(C, -0.75, 0.75, np - 0.35, np, 0, fz * 0.66, 'deck', { tag: 'porch.step', topTex: TEX.boardsE }); box(C, -0.75, 0.75, np - 0.7, np - 0.35, 0, fz * 0.33, 'deck', { tag: 'porch.step', topTex: TEX.boardsE });
    box(C, -0.15, 0.15, np + 0.2, np + 0.5, sz - 0.25, sz - 0.02, 'cream', { tag: 'porch.light', em: 'glow:cream' }); lamp(C, 0, np + 0.35, sz - 0.2, '#ffd9a0', 0.5, 4); kindLast(C, 'incandescent');
    // the main gable runs out over the porch; its front gable carries the loft's window
    gableNC(C, e0, e1, np, n1, eave, p, 0.3, 'roofA');
    const gf = southWall(C, e0, e1, np, zr, { mat: wall, tex: tx, z0: eave, outline: [[0, eave], [6.4, eave], [3.2, zr - HEAD]], holes: [{ u0: 2.75, u1: 3.65, z0: eave + 0.35, z1: eave + 1.5 }] });
    win11(C, gf, { u0: 2.75, u1: 3.65, z0: eave + 0.35, z1: eave + 1.5 });
    for (const sg of [-1, 1]) stick(C, [sg * 3.55, np - 0.32, eave - 0.3 * p], [0, np - 0.32, zr + 0.06], 0.12, 'trimW', { tag: 'trim.rake' });
    // the kitchen's stovepipe and hood vent, the bathroom's soil stack
    cyl(C, 1.7, 1.6, 0.09, zr - 1.6, zr + 0.6, 8, 'iron', { tag: 'stovepipe', top: 'iron' }); box(C, 1.55, 1.85, 1.45, 1.75, zr + 0.6, zr + 0.68, 'iron', { tag: 'stovepipe.cap' });
    hoodVent(C, 1.9, -0.2, eave + (e1 - 1.9) * p + 0.1); ventStack(C, -1.6, 2.4, zr - 0.6);     // the vent stands on the slope, its foot in the roof
    shrub(C, -2.5, np - 0.5, 0.35, 0.7, 'yel'); shrub(C, 2.5, np - 0.5, 0.35, 0.7);
    C.dims = { w: 6.4, d: 6.6, h: +(zr + 0.7).toFixed(2), floor: fz }; C.door = { e: 0, n: np, z: fz, facing: 'S' };
    C.st.push({ id: 'cottageDoor', verb: 'enter', at: [0, np, fz], stand: [0, np - 1.2] }); }
  function cottageC(C) { const fz = 0.35, eave = fz + 2.7, wall = 'clapW', trim = 'slateB';
    const m = { e0: -4.0, e1: 1.2, n0: -0.6, n1: 3.2, p: 0.75 }, w = { e0: 0.6, e1: 4.0, n0: -2.8, n1: 3.2, p: 0.9 }, zrm = eave + (m.n1 - m.n0) / 2 * m.p, zrw = eave + (w.e1 - w.e0) / 2 * w.p;
    box(C, m.e0 - 0.05, w.e1 + 0.05, w.n0 - 0.05, m.n1 + 0.05, 0, fz, 'conc', { tag: 'footing', noTop: true });
    // the main block's front onto the deck: the kitchen's window over the sink, the sliding door
    const SL1 = { u0: 0.3, u1: 1.0, z0: fz + 1.05, z1: fz + 2.1 }, SD = { u0: 1.5, u1: 3.5, z0: fz, z1: fz + 2.1 };
    const mf = southWall(C, m.e0, w.e0, m.n0, eave, { mat: wall, z0: fz, holes: [SL1, SD] });
    win11(C, mf, SL1, { trim }); MP.lib.glassDoor ? MP.lib.glassDoor(C, mf, SD, { leaves: 2, mat: 'trimW', trim }) : doorX(C, mf, SD, { french: true });
    fbox(C, mf.M, 0.05, 0.25, fz + 2.25, fz + 2.45, 0, 0.18, 'galv', { tag: 'vent.hood' }); lantern(C, mf.M, 3.85, fz + 1.7);
    sideWall(C, m.n0, m.n1, m.e0, eave, -1, { mat: wall, z0: fz, outline: gableOutline(m.n1 - m.n0, fz, eave, (m.n1 - m.n0) / 2, zrm) });
    northWall(C, m.e0, w.e1, m.n1, eave, { mat: wall, z0: fz });
    // the wing's gable front: the picture window, the bathroom's frosted light
    const PW = { u0: 0.4, u1: 2.2, z0: fz + 0.7, z1: fz + 2.15 }, FW = { u0: 2.6, u1: 3.05, z0: fz + 1.45, z1: fz + 2.1 };
    const wf = southWall(C, w.e0, w.e1, w.n0, eave, { mat: wall, z0: fz, outline: gableOutline(w.e1 - w.e0, fz, eave, (w.e1 - w.e0) / 2, zrw), holes: [PW, FW] });
    marineWin(C, wf, PW, { frame: trim }); marineWin(C, wf, FW, { glass: 'frost', frame: trim });
    sideWall(C, w.n0, m.n1, w.e1, eave, 1, { mat: wall, z0: fz }); sideWall(C, w.n0, m.n0, w.e0, eave, -1, { mat: wall, z0: fz });
    for (const [e, n] of [[m.e0, m.n0], [w.e0, w.n0], [w.e1, w.n0]]) box(C, e - 0.07, e + 0.07, n - 0.07, n + 0.07, fz, eave - 0.1, trim, { tag: 'trim.corner' });
    gableEC(C, m.e0, m.e1, m.n0, m.n1, eave, m.p, 0.3, 'roofA'); gableNC(C, w.e0, w.e1, w.n0, w.n1, eave, w.p, 0.3, 'roofA');
    for (const sg of [-1, 1]) stick(C, [(w.e0 + w.e1) / 2 + sg * 2.0, w.n0 - 0.32, eave - 0.3 * w.p], [(w.e0 + w.e1) / 2, w.n0 - 0.32, zrw + 0.06], 0.12, trim, { tag: 'trim.rake' });
    // the deck in the L: boards, a rail on its open sides, two steps at the south
    box(C, m.e0, w.e0, w.n0, m.n0, 0, fz, 'deck', { tag: 'deck', topTex: TEX.boardsN, noN: true, s: { mat: 'deck', tex: TEX.boardsE } });
    rail(C, [m.e0 + 0.06, w.n0 + 0.06], [w.e0 - 0.06, w.n0 + 0.06], fz, { gaps: [[1.6, 2.6]], h: 0.9 }); rail(C, [m.e0 + 0.06, m.n0], [m.e0 + 0.06, w.n0 + 0.06], fz, { h: 0.9 });
    box(C, -2.4 - 0.05, -1.4 + 0.05, w.n0 - 0.35, w.n0, 0, fz / 2, 'deck', { tag: 'deck.step', topTex: TEX.boardsE });
    chimney(C, -3.0, (m.n0 + m.n1) / 2 + 0.2, zrm - 1.1, zrm + 0.8); ventStack(C, 3.0, 0.8, zrw - 0.5);
    for (const [a, b] of [[1.6, -0.25], [3.5, -0.25]]) shrub(C, a, w.n0 - 0.45 + b + 0.25, 0.32, 0.65, a > 2 ? 'pink' : null);
    C.dims = { w: 8, d: 6, h: +(zrw + 0.6).toFixed(2), floor: fz }; C.door = { e: m.e0 + 2.5, n: m.n0, z: fz, facing: 'S' };
    C.st.push({ id: 'cottageDoor', verb: 'enter', at: [m.e0 + 2.5, m.n0, fz], stand: [m.e0 + 2.5, -1.6] }); }
  K.cmbCottage = { label: 'A guest cottage', foot: [-4.5, 4.5, -3.5, 3.5] };

  /* ================================================================================================================================
     THE TERRACE AND THE LAWNS ======================================================================================================= */
  /* a round terrace table, white, its four chairs about it; the umbrella stands in its middle (cmbUmbrella, drawn over it) */
  B.cmbTerraceTable = function (C) { rtable(C, 0, 0, 0, 0.5, 0.74, 'white'); box(C, -0.035, 0.035, -0.035, 0.035, 0.74, 0.745, 'iron', { tag: 'table.hole' });
    chairD(C, 0, 0.78, 0, 'S', 'white'); chairD(C, 0, -0.78, 0, 'N', 'white'); chairD(C, 0.78, 0, 0, 'W', 'white'); chairD(C, -0.78, 0, 0, 'E', 'white');
    C.dims = { w: 2.2, d: 2.2, h: 0.9, floor: 0 }; C.st.push({ id: 'seat', verb: 'sit', at: [0, -0.78, 0.45], stand: [0, -1.2] }); };
  K.cmbTerraceTable = { label: 'A terrace table and four chairs', foot: [-1.05, 1.05, -1.05, 1.05] };
  /* a market umbrella in its table: open, eight panels of cream and green on a timber pole; closed, furled round the pole and tied. The
     open canopy is drawn here, not with Shore Lane's umbrella(): that one lays the canopy's underside on the same triangles as its top,
     and the two fight pixel by pixel (a zigzag hatch). The canopy pitches 20 degrees, so the 40 degree camera never sees under it */
  function canopy(C, r, zr, zp) { const k = 8, zs = zr - 0.16, Q = []; for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q.push([Math.cos(a) * r, Math.sin(a) * r]); }
    for (let i = 0; i < k; i++) { const a = Q[i], b = Q[(i + 1) % k], m = i % 2 ? 'fence' : 'cream';
      F(C, [[a[0], a[1], zr], [b[0], b[1], zr], [0, 0, zp]], m, { tag: 'umbrella.canopy' }); F(C, [[a[0], a[1], zs], [b[0], b[1], zs], [b[0], b[1], zr], [a[0], a[1], zr]], m, { tag: 'umbrella.valance', b: -1 }); } }
  B.cmbUmbrella = function (C) { const zt = 0.75, top = 2.5;
    if ((C.s.o.state || 'open') === 'open') { cyl(C, 0, 0, 0.03, zt, top - 0.04, 6, 'wood', { tag: 'umbrella.pole' }); canopy(C, 1.3, top - 0.5, top - 0.04); cyl(C, 0, 0, 0.04, top - 0.04, top + 0.06, 6, 'wood', { tag: 'umbrella.finial' }); }
    else { cyl(C, 0, 0, 0.03, zt, top - 0.4, 6, 'wood', { tag: 'umbrella.pole' });
      for (const [z0, z1, r0, r1] of [[top - 1.25, top - 0.85, 0.05, 0.14], [top - 0.85, top - 0.45, 0.14, 0.12], [top - 0.45, top - 0.1, 0.12, 0.04]]) { const k = 8, Q0 = [], Q1 = [];
        for (let i = 0; i < k; i++) { const a = (i + 0.5) / k * 2 * Math.PI; Q0.push([Math.cos(a) * r0, Math.sin(a) * r0]); Q1.push([Math.cos(a) * r1, Math.sin(a) * r1]); }
        for (let i = 0; i < k; i++) { const j = (i + 1) % k; F(C, [[Q0[i][0], Q0[i][1], z0], [Q0[j][0], Q0[j][1], z0], [Q1[j][0], Q1[j][1], z1], [Q1[i][0], Q1[i][1], z1]], i % 2 ? 'fence' : 'cream', { tag: 'umbrella.furled' }); } }
      cyl(C, 0, 0, 0.13, top - 0.82, top - 0.76, 8, 'cream', { tag: 'umbrella.tie' }); cyl(C, 0, 0, 0.035, top - 0.1, top + 0.06, 6, 'wood', { tag: 'umbrella.finial' }); }
    C.dims = { w: 2.6, d: 2.6, h: top + 0.06, floor: zt }; };
  K.cmbUmbrella = { label: 'A market umbrella', foot: [-0.05, 0.05, -0.05, 0.05] };
  /* a wooden lounger: a slatted bed on four legs, the back raised at its north end, two wheels at the head */
  B.cmbLounger = function (C) { const hw = 0.33, n0 = -0.95, n1 = 0.95, z = 0.3, nb = 0.3;
    box(C, -hw, hw, n0, nb, z - 0.05, z, 'wood', { tag: 'lounger.bed', topTex: TEX.boardsE });
    for (const sg of [-1, 1]) box(C, sg * hw - (sg > 0 ? 0.05 : 0), sg * hw + (sg < 0 ? 0.05 : 0), n0, n1, z - 0.12, z - 0.04, 'wood', { tag: 'lounger.rail' });
    F(C, [[-hw + 0.03, nb, z], [hw - 0.03, nb, z], [hw - 0.03, n1 - 0.1, z + 0.5], [-hw + 0.03, n1 - 0.1, z + 0.5]], 'wood', { tag: 'lounger.back', tex: TEX.boardsE, uv: [[-hw, 0], [hw, 0], [hw, 0.8], [-hw, 0.8]] });
    stick(C, [0, n1 - 0.2, z], [0, n1 - 0.15, z + 0.4], 0.04, 'wood', { tag: 'lounger.prop' });
    for (const n of [n0 + 0.08]) for (const sg of [-1, 1]) box(C, sg * (hw - 0.04) - 0.03, sg * (hw - 0.04) + 0.03, n - 0.03, n + 0.03, 0, z - 0.1, 'wood', { tag: 'lounger.leg' });
    for (const sg of [-1, 1]) cyl(C, sg * (hw + 0.03), n1 - 0.12, 0.1, 0.0, 0.2, 8, 'rubber', { tag: 'lounger.wheel' });
    C.dims = { w: 0.7, d: 1.9, h: z + 0.5, floor: 0 }; C.st.push({ id: 'lounge', verb: 'sit', at: [0, 0, z], stand: [0.6, 0] }); };
  K.cmbLounger = { label: 'A wooden lounger', foot: [-0.38, 0.38, -0.98, 0.95] };
  /* a painted timber planter, white, its feet, soil and a row of flowering shrubs */
  B.cmbPlanter = function (C) { box(C, -0.6, 0.6, -0.3, 0.3, 0.06, 0.52, 'trimW', { tag: 'planter.box', noTop: true, s: { mat: 'trimW', tex: TEX.boardsE } });
    box(C, -0.64, 0.64, -0.34, 0.34, 0.52, 0.58, 'trimW', { tag: 'planter.cap', noTop: true }); flat(C, -0.56, 0.56, -0.26, 0.26, 0.5, 'soil', { tag: 'planter.soil' });
    for (const sg of [-1, 1]) for (const sn of [-1, 1]) box(C, sg * 0.58 - 0.05, sg * 0.58 + 0.05, sn * 0.28 - 0.05, sn * 0.28 + 0.05, 0, 0.08, 'trimW', { tag: 'planter.foot' });
    [['pink', -0.36], ['red', 0], ['yel', 0.36]].forEach(([b, e]) => { cyl(C, e, 0, 0.2, 0.5, 0.72, 7, 'leaf', { tag: 'planter.leaf', top: 'leaf' }); cyl(C, e, 0, 0.13, 0.72, 0.84, 7, 'leaf', { tag: 'planter.bloom', top: b, topB: 1 }); });
    C.dims = { w: 1.2, d: 0.6, h: 0.84, floor: 0 }; };
  K.cmbPlanter = { label: 'A timber planter', foot: [-0.64, 0.64, -0.34, 0.34] };
  /* croquet: six white hoops on the standard plan, the peg with its four colours, the stand with four mallets and four balls */
  B.cmbCroquet = function (C) { const hoops = [[-5, -3], [5, -3], [-5, 3], [5, 3], [0, -1.5], [0, 1.5]];
    for (const [e, n] of hoops) { const turn = Math.abs(e) < 1e-6; for (const s of [-0.06, 0.06]) { const a = turn ? [e + s, n] : [e + s, n]; box(C, a[0] - 0.012, a[0] + 0.012, a[1] - 0.012, a[1] + 0.012, 0, 0.3, 'white', { tag: 'croquet.hoop' }); }
      box(C, e - 0.075, e + 0.075, n - 0.012, n + 0.012, 0.29, 0.31, 'white', { tag: 'croquet.hoop' }); }
    cyl(C, 0, 0, 0.025, 0, 0.46, 6, 'white', { tag: 'croquet.peg', top: 'white' }); ['blue', 'red', 'iron', 'yel'].forEach((m, i) => cyl(C, 0, 0, 0.028, 0.24 + i * 0.05, 0.28 + i * 0.05, 6, m, { tag: 'croquet.band' }));
    const se = 6.3, sn = -3.6; box(C, se - 0.3, se + 0.3, sn - 0.06, sn + 0.06, 0.0, 0.08, 'wood', { tag: 'croquet.stand' }); stick(C, [se, sn, 0.08], [se, sn, 0.9], 0.04, 'wood', { tag: 'croquet.stand' });
    ['blue', 'red', 'iron', 'yel'].forEach((m, i) => { const e = se - 0.22 + i * 0.145; stick(C, [e, sn - 0.02, 0.1], [e, sn + 0.02, 0.9], 0.025, 'wood', { tag: 'croquet.mallet' }); box(C, e - 0.04, e + 0.04, sn - 0.13, sn + 0.13, 0.0, 0.09, m, { tag: 'croquet.head' });
      cyl(C, se - 0.3 + i * 0.2, sn - 0.32, 0.046, 0, 0.09, 8, m, { tag: 'croquet.ball', top: m }); });
    C.dims = { w: 14, d: 8, h: 0.9, floor: 0 }; };
  K.cmbCroquet = { label: 'Croquet on the lawn', foot: [-7, 7, -4, 4] };
  /* a resort path lamp: a square white post, a four-paned lantern glowing after dark, its cap and finial */
  B.cmbPathLamp = function (C) { box(C, -0.1, 0.1, -0.1, 0.1, 0, 0.06, 'conc', { tag: 'lamp.base' }); box(C, -0.055, 0.055, -0.055, 0.055, 0.06, 1.04, 'trimW', { tag: 'lamp.post' });
    box(C, -0.1, 0.1, -0.1, 0.1, 1.04, 1.08, 'iron', { tag: 'lamp.seat' }); box(C, -0.085, 0.085, -0.085, 0.085, 1.08, 1.3, 'cream', { tag: 'lamp.glass', em: 'glow:cream' });
    for (const sg of [-1, 1]) for (const sn of [-1, 1]) box(C, sg * 0.085 - 0.015, sg * 0.085 + 0.015, sn * 0.085 - 0.015, sn * 0.085 + 0.015, 1.08, 1.3, 'iron', { tag: 'lamp.frame' });
    box(C, -0.12, 0.12, -0.12, 0.12, 1.3, 1.34, 'iron', { tag: 'lamp.cap' }); roofQ(C, [0.12, -0.12, 1.34], [-0.12, -0.12, 1.34], [0, 0, 1.43], [0, 0, 1.43], 'iron', { tag: 'lamp.cap' });
    roofQ(C, [-0.12, 0.12, 1.34], [0.12, 0.12, 1.34], [0, 0, 1.43], [0, 0, 1.43], 'iron', { tag: 'lamp.cap' }); roofQ(C, [0.12, 0.12, 1.34], [0.12, -0.12, 1.34], [0, 0, 1.43], [0, 0, 1.43], 'iron', { tag: 'lamp.cap' });
    roofQ(C, [-0.12, -0.12, 1.34], [-0.12, 0.12, 1.34], [0, 0, 1.43], [0, 0, 1.43], 'iron', { tag: 'lamp.cap' });
    lamp(C, 0, 0, 1.2, '#ffd9a0', 0.55, 5); kindLast(C, 'LED'); C.dims = { w: 0.25, d: 0.25, h: 1.43, floor: 0 }; };
  K.cmbPathLamp = { label: 'A resort path lamp', foot: [-0.1, 0.1, -0.1, 0.1] };
  /* the resort's gate sign: a board between two white posts under a capped rail, its words on both faces (THE CUMBERLAND / INN, the name the
     owner gave on 2026-12-05; the club's sign passes its own), two goosenecks over each face from the rail, a fieldstone flower bed at its
     foot. The board fits its widest line with 0.15 m each side and is never narrower than 1.9 m; the posts stand 0.15 m beyond it and the
     bed 0.15 m beyond them, so a longer name widens the whole sign (gateHalf, which the bakes read for its foot). */
  const gateBoardW = (words) => Math.max(1.9, Math.round((Math.max(...String(words).split('|').map(l => 6 * l.length - 1)) / 32 + 0.3) * 100) / 100);
  const GATE_WORDS = 'THE CUMBERLAND|INN', gateHalf = (words) => gateBoardW(words || GATE_WORDS) / 2 + 0.3;
  B.cmbGateSign = function (C) { const o = C.s.o || {}, words = o.words || GATE_WORDS, hb = gateBoardW(words) / 2, pe = hb + 0.15, hw = pe + 0.15, z0 = 1.05, z1 = 1.85, zr = z1 + 0.2, k = pe / 1.1;
    for (const sg of [-1, 1]) { box(C, sg * pe - 0.08, sg * pe + 0.08, -0.08, 0.08, 0, 2.4, 'trimW', { tag: 'post' }); box(C, sg * pe - 0.11, sg * pe + 0.11, -0.11, 0.11, 2.4, 2.46, 'trimW', { tag: 'post.cap' });
      cyl(C, sg * pe, 0, 0.06, 2.46, 2.58, 6, 'trimW', { tag: 'post.finial', top: 'trimW' }); }
    box(C, -pe, pe, -0.08, 0.08, zr - 0.06, zr + 0.16, 'trimW', { tag: 'sign.rail' });
    const bq = C.boards ? C.boards.length : 0;
    board(C, 'name', -hb, hb, 0, z0, z1, { words, mat: 'fence' });
    const b0 = C.boards[bq], nA = C.out.length, lA = C.lamps.length;
    // the back: a blank board mirrored to the north face, then its words laid on that face so they read from the north
    board(C, 'nameBack', -hb, hb, 0, z0, z1, { mat: 'fence' }); mirrorN(C, nA, lA);
    const lines = String(words).split('|'), lh = 7 / (32 * CCE), gap = 0.07;
    lines.forEach((ln, i) => { const zc = (z0 + z1) / 2 + ((lines.length - 1) / 2 - i) * (lh + gap) - lh / 2; pxLetters(C, ln, 0, 0.06, zc, 1, 'trimW', { face: 'N', d: 0.015, tag: 'sign.letter' }); });
    const b1 = C.boards[C.boards.length - 1]; b1.words = lines.join(' '); b1.waiting = null; b1.faceN = -b1.faceN; b1.corners = b1.corners.map(c => [c[0], -c[1], c[2]]).reverse(); b1.face = 'N'; b0.face = 'S';
    box(C, -hw, hw, -0.45, 0.35, 0, 0.16, 'conc', { tag: 'bed.edge', noTop: true, s: { mat: 'conc', tex: TEX.fieldstone }, nf: { mat: 'conc', tex: TEX.fieldstone } }); flat(C, -hw + 0.05, hw - 0.05, -0.4, 0.3, 0.15, 'soil', { tag: 'bed.soil' });
    [[-0.8, -0.2, 'pink'], [-0.35, -0.25, 'yel'], [0.35, -0.25, 'red'], [0.8, -0.2, 'pink']].forEach(([e, n, b]) => { cyl(C, e * k, n, 0.13, 0.15, 0.32, 6, 'leaf', { tag: 'bed.plant', top: b, topB: 1 }); });
    C.dims = { w: Math.round(2 * hw * 100) / 100, d: 0.4, h: 2.58, floor: 0 }; };
  K.cmbGateSign = { label: 'The resort’s gate sign', foot: [-1.25, 1.25, -0.45, 0.35] };   // the foot of a 1.9 m board; the bakes widen it by gateHalf

  /* ================================================================================================================================
     THE WALKS ======================================================================================================================= */
  /* a length of the beach walk: cedar boards across a 1.8 m deck 0.2 m above the lawn, from a to b in the piece's own frame, each end cut
     on the bisector with its neighbour so the lengths meet without a gap; a step down where it ends (end: 'a', 'b' or 'both'). The ground
     is drawn flat (a ground row draws without its height), so every length rides the same 0.2 m and they meet on the plane */
  B.cmbWalk = function (C) { const o = C.s.o, w = o.w || 1.8, end = o.end || '';
    walkRun(C, o.a, o.b, w, 0.2, { inDir: o.inDir || null, outDir: o.outDir || null, endA: /a|both/.test(end), endB: /b|both/.test(end) });
    const L = Math.hypot(o.b[0] - o.a[0], o.b[1] - o.a[1]); C.dims = { w, d: +L.toFixed(2), h: 0.2, floor: 0.2 }; };
  K.cmbWalk = { label: 'The beach walk, a length', foot: [-1, 1, -4.1, 4.1] };
  /* the modules, each square where it meets the next: a 2 m straight; the 45 degree turn (a wedge, its inner corner on the turn); the steps
     (2 m: a 0.5 m landing at the north end level with the walk, then three treads each 0.17 m lower, so the module south of it stands
     0.51 m lower: where a bank is drawn); the end (1.2 m of deck closed at the south by one step down). One wedge at the eight facings
     makes both hands of turn. */
  B.cmbWalkModule = function (C) { const t = C.s.o.type || 'straight', w = 1.8, z = 0.2;
    if (t === 'straight') strip(C, [0, -1], [0, 1], w, z, 0);
    else if (t === 'end') walkRun(C, [0, 0.8], [0, -0.8], w, z, { endB: true });
    else if (t === 'steps') { strip(C, [0, 1], [0, 0.5], w, z, 0, { tag: 'walk.deck' });
      for (let k = 1; k <= 3; k++) { const zk = z - 0.17 * k; strip(C, [0, 1 - 0.5 * k], [0, 0.5 - 0.5 * k], w, zk, zk - z, { tag: 'walk.step' }); } }
    else { const I = [-w / 2, 0], k = Math.SQRT1_2, Q = [I, [w / 2, 0], [w / 2, w * Math.tan(Math.PI / 8)], [-w / 2 + w * k, w * k]];
      F(C, Q.map(p => [p[0], p[1], z]), 'deck', { tag: 'walk.deck', tex: TEX.boards, uv: Q.map(p => [Math.atan2(p[1] - I[1], p[0] - I[0]) * 1.4, Math.hypot(p[0] - I[0], p[1] - I[1])]) });
      for (let i = 0; i < 4; i++) { const p = Q[i], q = Q[(i + 1) % 4]; F(C, [[p[0], p[1], 0], [q[0], q[1], 0], [q[0], q[1], z], [p[0], p[1], z]], 'wood', { tag: 'walk.side' }); } }
    C.dims = { w, d: t === 'bend' ? 1.8 : t === 'end' ? 1.6 : 2, h: t === 'steps' ? 0.71 : z, floor: z }; };
  K.cmbWalkModule = { label: 'A boardwalk module', foot: [-0.9, 0.9, -1, 1] };
  /* the marina steps: along pts (the piece's own frame) from the brow down to the apron, its heights zs at each point; each flight a run
     of flag treads on timber risers about 0.17 m each, a landing at each joint and one in the longer flight's middle, a white handrail on
     posts along the east side */
  B.cmbBankSteps = function (C) { const o = C.s.o, P = o.pts, Z = o.zs, w = 1.8, RISE = 0.17, LAND = 1.8, rp = [];
    for (let s = 0; s + 1 < P.length; s++) { const a = P[s], b = P[s + 1], d = unit([b[0] - a[0], b[1] - a[1]]), L = Math.hypot(b[0] - a[0], b[1] - a[1]), dz = Z[s] - Z[s + 1];
      const inDir = s > 0 ? unit([a[0] - P[s - 1][0], a[1] - P[s - 1][1]]) : null, outDir = s + 2 < P.length ? unit([P[s + 2][0] - b[0], P[s + 2][1] - b[1]]) : null;
      const mid = s === P.length - 2 && L > 10, n = Math.max(1, Math.round(dz / RISE)), land0 = s > 0 ? LAND / 2 : 0, land1 = outDir ? LAND / 2 : 0, flight = L - land0 - land1 - (mid ? LAND : 0);
      const seq = []; if (land0) seq.push({ len: land0, drop: 0, inDir }); const n1 = mid ? Math.ceil(n / 2) : n, n2 = n - n1, tr = flight / n;
      for (let k = 0; k < n1; k++) seq.push({ len: tr, drop: dz / n }); if (mid) { seq.push({ len: LAND, drop: 0 }); for (let k = 0; k < n2; k++) seq.push({ len: tr, drop: dz / n }); }
      if (land1) seq.push({ len: land1, drop: 0, outDir });
      let s0 = 0, z = Z[s]; for (const q of seq) { z -= q.drop; const pa = add(a, sc(d, s0)), pb = add(a, sc(d, s0 + q.len));
        strip(C, pa, pb, w, z, Math.min(z - 0.25, Z[Z.length - 1] - 0.05), { inDir: q.inDir, outDir: q.outDir, mat: 'conc', tex: TEX.flag, side: 'wood', riser: 'wood', tag: q.drop ? 'steps.tread' : 'steps.landing' });
        rp.push([add(add(pa, sc(left(d), -(w / 2 + 0.12))), sc(d, q.len / 2)), z]); s0 += q.len; } }
    const posts = rp.filter((r, i) => i % 3 === 0 || i === rp.length - 1);
    for (const [p, z] of posts) box(C, p[0] - 0.05, p[0] + 0.05, p[1] - 0.05, p[1] + 0.05, z - 0.2, z + 0.95, 'trimW', { tag: 'rail.post' });
    for (let i = 0; i + 1 < posts.length; i++) { const [p, z] = posts[i], [q, z2] = posts[i + 1]; stick(C, [p[0], p[1], z + 0.92], [q[0], q[1], z2 + 0.92], 0.07, 'trimW', { tag: 'rail.top' }); stick(C, [p[0], p[1], z + 0.45], [q[0], q[1], z2 + 0.45], 0.05, 'trimW', { tag: 'rail.mid' }); }
    let len = 0; for (let s = 0; s + 1 < P.length; s++) len += Math.hypot(P[s + 1][0] - P[s][0], P[s + 1][1] - P[s][1]);
    C.dims = { w, d: +len.toFixed(2), h: +(Z[0] - Z[Z.length - 1]).toFixed(2), floor: Z[0] }; };
  K.cmbBankSteps = { label: 'The marina steps', foot: [-1.5, 1.5, -12, 12] };

  /* ================================================================================================================================
     THE SECOND PASS (cmb-finish/): what the resort's buildings wear. No wall, door or floor is moved. The inn is two buildings that grew into one: the
     old wing west and the entrance, silver shingle under a sagging cedar roof; the newer wing east of a brick fire wall, cream clapboard under a dark roof. */
  const FN = root.CmbFinish, D = root.CmbDetails;
  FN.dress('cmbLodge', (C) => { const n0 = -8, eave = 10.2, p = 7 / 12, nr = 1.5, zr = eave + (nr - n0) * p, zS = (n) => eave + (n - n0) * p, FW = 6.5, P = { e0: -32, e1: 32, n0, n1: 11, H: eave, roof: { t: 'gable', r: 'e', p }, side: { mat: 'wSilver', tex: 'shingle' } }, N = Object.assign({}, P, { side: { mat: 'wCream', tex: 'clap' } });
    const rooms = { cur: ['cuW', 'cuY', 'cuG'], drapes: 6, half: 1.5, blind: 2, plant: 0.6, bare: 1, lamp: 0.42, dark: 0.36 };
    return { before: (C, from) => { FN.split(C, from, 0, FW, (f) => /^(wall|roof)$/.test(f.tag));
        for (let i = from; i < C.out.length; i++) { const f = C.out[i], e = -f.v.reduce((a, q) => a + q[0], 0) / f.v.length; if (/^(wall|dormer\.cheek)$/.test(f.tag) && f.mat === 'shingleG') { if (e > FW) { f.mat = 'wCream'; if (f.tex) f.tex = TEX.clap; } else f.mat = 'wSilver'; } if (f.tag === 'chimney') f.tex = TEX.cmbBrick; if (f.tag === 'footing' && f.tex) { f.mat = 'stoneW'; f.tex = TEX.cmbStone; } }
        for (const x of [-23.5, -16.5]) D.dormer(C, P, { side: 'S', x, in: 5.6, w: 1.15, h: 0.85, p: 1.1, lites: [1, 1] }); for (const x of [16.5, 23.5]) D.dormer(C, N, { side: 'S', x, in: 5.0, w: 3.7, h: 1.2, t: 'shed', win: 3, ps: 0.12, lites: [1, 1] }); },
      finish: [Object.assign({ when: (c) => c[0] > FW && c[2] > 0.7, seed: 301, age: 'kept', wear: 0.12, patch: 3, patchMat: 'rfAsphB', win: rooms }, { roof: (f) => f.tag === 'roof.verandah' ? { kind: 'seam', mat: 'rfSeamG', patch: 3, patchMat: 'rfSeamS' } : { kind: 'asphalt', mat: 'rfAsphG' }, roofTag: /^roof(\.verandah)?$/ }),
        { seed: 302, age: 'old', wear: 0.4, sag: 0.16, patch: 4, moss: 0.55, roofTag: /^roof(\.verandah)?$/, roof: (f) => f.tag === 'roof.verandah' ? { kind: 'seam', mat: 'rfSeamG', patch: 3, patchMat: 'rfRust', rust: 0.4 } : { kind: 'cedar' }, win: rooms, winMode: (q) => q.c[1] < -10.9 ? { room: 'B', what: q.w > 2 ? 'half' : 'bare', lamp: q.w > 2 } : null }],
      extras: (C) => { // the brick fire wall between the wings, stepping over the roof
        const wy = (n) => [FW, n, zS(n) + 0.12]; stick(C, [FW, n0 - 0.45, zS(n0 - 0.45) + 0.12], wy(nr), 0.42, 'brickO', { tag: 'roof.firewall' }); stick(C, [FW, n0 - 0.5, zS(n0 - 0.5) + 0.36], [FW, nr, zS(nr) + 0.36], 0.14, 'conc', { tag: 'roof.firewallCap' }); stick(C, wy(nr), [FW, 11.4, eave - 0.1], 0.42, 'brickO', { tag: 'roof.firewall' }); box(C, FW - 0.24, FW + 0.24, n0 - 0.16, n0, 4.4, eave - 0.35, 'brickO', { tag: 'trim.pier', tex: TEX.cmbBrick });
        D.widowsWalk(C, -4.2, 4.2, 0.1, 2.9, zr + 0.2, { skirt: 1.1 }); D.vane(C, 0, 1.5, zr + 1.2);
        D.ladder(C, [-30.2, n0 - 0.2, zS(n0 - 0.2)], [-30.2, 0.6, zS(0.6)], 0.6); D.vent(C, -10, -1.5, zS(-1.5) + 0.2); D.vent(C, 10.4, -3.0, zS(-3) + 0.2); D.vent(C, 30, -1.0, zS(-1) + 0.2); D.stove(C, -24.6, 3.2, zr - 1.6, zr + 1.5); D.stove(C, 21, 3.4, zr - 1.6, zr + 1.3); D.aerial(C, 27.5, 1.5, zr);
        // the porch: a runner from the steps to the door, urns at the foot, chairs in a row, a basket in every other bay
        box(C, -0.95, 0.95, -11, n0, 0.6, 0.615, 'trimR', { tag: 'porch.runner' }); for (const e of [-0.95, 0.83]) box(C, e, e + 0.12, -11, n0, 0.615, 0.625, 'bellM', { tag: 'porch.runner' }); for (const s of [-1, 1]) { D.urn(C, s * 3.15, -11.62, 0, 'red', 'conc'); D.urn(C, s * 2.95, -9.0, 0.6, 'pink', 'terra'); }
        [-14.2, -12.9, -8.3, -7.0, 6.2, 7.5, 12.2, 13.5, 18.3, 19.6, 24.2, 25.5, 29.6].forEach((e, i) => D.rocker(C, e, -9.7, 0.6, 'S', ['trimW', 'trimG', 'trimW', 'trimG'][i % 4])); for (const e of [-10.6, 4.4, 10.0, 16.1, 22.0, 27.9]) { box(C, e - 0.28, e + 0.28, -9.9, -9.4, 0.98, 1.06, 'deck', { tag: 'porch.table' }); box(C, e - 0.05, e + 0.05, -9.7, -9.6, 0.6, 0.98, 'deck', { tag: 'porch.table' }); }
        for (let k = 0, e = -14.5; e < 32; e += 3, k++) if (Math.abs(e) > 3.6) D.basket(C, e, -11.1, 3.52, 0.95, ['pink', 'red', 'white'][k % 3]); for (const e of [-30, -24, -18]) D.flowerBox(C, 'S', e, -11, 1.5, 0.98, 'trimG', ['red', 'leaf', 'white', 'leaf']); } }; });
  FN.dress('cmbCottage', (C) => { const o = C.s.o, d = o.design || 'a', t = o.turned ? -1 : 1, st = (from) => { for (let i = from; i < C.out.length; i++) { const f = C.out[i]; if (f.tag === 'chimney') f.tex = TEX.cmbBrick; if (f.tag === 'footing') { f.mat = 'stoneW'; } if (f.mat === 'shingleG') f.mat = 'wBrown'; } };
    if (d === 'b') return { before: (C, from) => st(from), finish: { seed: 312, age: 'tired', wear: 0.2, roof: 'asphalt', roofMat: 'rfAsphG', patch: 1, win: { cur: ['cuR', 'cuW'], drapes: 6, dark: 0 } }, extras: (C) => { D.rocker(C, -1.9, -2.35, 0.4, 'S', 'barn'); D.basket(C, -1.9, -3.42, 2.6, 0.9, 'red'); D.basket(C, 1.9, -3.42, 2.6, 0.9, 'red'); D.buoys(C, 'S', 0.9, -3.22, 3.9, [['buoyO', 'trimW'], ['red', 'trimW'], ['yel', 'navy']]); D.aerial(C, 0, 2.2, 5.7); } };
    if (d === 'c') return { before: (C, from) => { st(from); D.dormer(C, { e0: -4.0, e1: 1.2, n0: -0.6, n1: 3.2, H: 3.05, roof: { t: 'gable', r: 'e', p: 0.75 }, side: { mat: 'clapW', tex: 'clap' } }, { side: 'S', x: -0.7, in: 0.45, w: 1.25, h: 0.75, lites: [1, 1] }); }, finish: { seed: 313, age: 'tired', wear: 0.4, roof: 'cedar', patch: 1, win: { cur: ['cuB', 'cuW'], drapes: 5, lamp: 0.6, dark: 0.15 } }, extras: (C) => { D.rocker(C, -3.2, -1.7, 0.35, 'S', 'trimW'); D.urn(C, -0.1, -2.3, 0.35, 'yel'); D.flowerBox(C, 'S', 1.9, -2.82, 1.8, 1.0, 'trimW', ['hydB', 'leaf', 'white', 'leaf']); D.stove(C, 2.9, 1.9, 3.9, 5.4); } };
    return { before: (C, from) => st(from), finish: o.turned ? { seed: 314, age: 'tired', wear: 0.4, roof: 'tin', patch: 2, rust: 1, trim: 'trimC', win: { cur: ['cuY', 'cuW'], half: 5, dark: 0.3, lamp: 0.5 } } : { seed: 311, age: 'kept', wear: 0.18, roof: 'cedar', patch: 1, win: { cur: ['cuW'], drapes: 6, dark: 0.2, lamp: 0.5 } },
      extras: (C) => { for (const e of [-2.2, 2.2]) D.flowerBox(C, 'S', t * e, -1.62, 1.15, e < 0 ? 1.08 : 1.38, 'trimW', o.turned ? ['white', 'leaf', 'yel', 'leaf'] : ['pink', 'leaf', 'red', 'leaf']); if (o.turned) { D.stove(C, 1.4, 1.4, 5.0, 6.7); D.buoys(C, 'S', -3.35, -1.6, 2.4, [['buoyO', 'trimW'], ['trimW', 'navy']]); } else D.vane(C, -2.6, 0.8, 5.45); } }; });

  root.CmbResortPieces = { revision: '1.0 (2026-12-05: Group B)', kinds: ['cmbLodge', 'cmbCottage', 'cmbTerraceTable', 'cmbUmbrella', 'cmbLounger', 'cmbPlanter', 'cmbCroquet', 'cmbPathLamp', 'cmbGateSign', 'cmbWalk', 'cmbWalkModule', 'cmbBankSteps'],
    lib: { strip, cutCorners, mirrorE, mirrorN, HEAD, southWall, sideWall, northWall, gableOutline, roofC, gableEC, gableNC, win11, lantern, chimney, ventStack, hoodVent, shrub, gateHalf } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
