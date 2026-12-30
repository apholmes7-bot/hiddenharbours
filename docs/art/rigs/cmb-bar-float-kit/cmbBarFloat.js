/* Hidden Harbours — CUMBERLAND'S BAR FLOAT (globalThis.CmbBarFloat). Load after the wharf rig pass 2 files and marinaRig.js.
   The marina kit's venue family (MarinaGeo: a bar under a pavilion, festoon strings over the tables, a stage with a lit truss,
   a dance floor) set out at Cumberland's plan instead of Nine Mile Creek's: the records' bar float is 10 m by 18 m and long
   north to south, with the bar across its shore (north) end and the stage across its outer (south) end, facing each other
   over the tables and the dance floor (docs/design/cmb-key-scenes/rows.tsv: dock.cmb_bar_float, structure.cmb_float_bar,
   structure.cmb_float_stage). Every part is drawn with the rig's and the venue's own builders and materials; nothing new is
   painted, and the venue family itself is left as it is.

   Module frame as pass 2: +x across the float (the side against the east pier), +y along it (the outer, south end), +z up,
   the waterline at z 0. Drawn at the wharf rig's facing 4, +x points west and +y south, which is the plan's layout: the bar
   at -y (north) faces +y, the stage at +y (south) faces -y, the berth for visitors' boats on -x (east), the boarding gap from
   the east pier on +x (west).

   Three things are the plan's and are kept: the stage faces north, away from the camera at the row's facing, so its back
   carries no backdrop wall, only a banner along the rear truss beam, and the band is seen under it; the bar has no name yet,
   so it has no name board (as the store); the backs of the bar's bottles are not glass, so nothing on the float glows at
   night: its lamps are the game's to light, and each is published with its place (MarinaGeo.lampAt).             */
(function (root) {
  'use strict';
  const G = root.WharfGeo2, MG = root.MarinaGeo, V = root.WharfVerbs2;
  if (!G || !G.FAMILIES || !MG || !V) throw new Error('cmbBarFloat.js: load the wharf rig pass 2 files and marinaRig.js first');
  if (root.CmbBarFloat) return;
  const { CTX, at, F, wall, slab, box, tube, pipe, beam, decalY, decalZ, railRun, plankTex, sawnTex } = G;
  const { record, lampAt, sagLine, trussTex, checkTex, FIX, LED } = MG;
  const WANT = V.REACH.want, PI = Math.PI, r2 = (v) => Math.round(v * 100) / 100, r3 = (v) => Math.round(v * 1000) / 1000;

  // the plan's footprints in the module frame (the float's centre at 0, 0): rows.tsv gives the bar's centre 6.5 m north of the
  // float's and the stage's 6.25 m south, the bar 8 m by 4 m and the stage 7 m by 4.5 m, both across the float
  const PLAN = { L: 10, W: 18, bar: { x: [-4, 4], y: [-8.5, -4.5] }, stage: { x: [-3.5, 3.5], y: [4.0, 8.5] }, boarding: [-1.6, 1.6] };
  // the parts each of the plan's three rows draws (the bake cuts the float's picture into these layers by the rig's part buffer)
  const LAYERS = { bar: ['pavilion', 'bar', 'backBar', 'stool', 'pendant'], stage: ['stage', 'treads', 'truss', 'stageLight', 'banner', 'speaker', 'monitor', 'mic', 'keys', 'conga'] };

  function barFloatFit(out, s, T, g) {
    const hx = s.L / 2, hy = s.W / 2, top = s.freeboard, rec = (o) => record(s, Object.assign({ z: r3(top), grp: g }, o));
    CTX.ux = hx;
    // ---- the pavilion over the bar: posts, a flat roof, a scalloped canvas valance along its front (south) ----
    const B = PLAN.bar, px0 = B.x[0] + 0.15, px1 = B.x[1] - 0.15, py0 = B.y[0] + 0.15, py1 = B.y[1] - 0.15, rzP = top + 3.05, yv = py1 + 0.5;
    at('pavilion', g, 1);
    for (const x of [px0, 0, px1]) for (const y of [py0, py1]) box(out, x - 0.09, x + 0.09, y - 0.09, y + 0.09, top, rzP, 'wood', 0.1, sawnTex(), false);
    box(out, px0 - 0.35, px1 + 0.35, py0 - 0.35, yv, rzP, rzP + 0.16, 'roofM', 0.2, null, false);
    // the roof's skin: felt laid in strips a metre wide, each length its own tone, a lap where they meet, one strip mended, a vent for the pumps
    { const h = (a, b) => { let q = Math.imul(a + 11, 374761393) + Math.imul(b + 5, 668265263) | 0; q = Math.imul(q ^ q >>> 13, 1274126177); return ((q ^ q >>> 16) >>> 0) / 4294967296; };
      const felt = (u, v) => { const j = Math.floor((v + 40) / 0.72), l = (v + 40) - j * 0.72, i = Math.floor((u + 40 + h(j, 1) * 3) / 2.1), q = h(i, j); return l < 0.075 ? -2 : q < 0.3 ? -1 : q > 0.74 ? 1 : 0; }, X0 = px0 - 0.33, X1 = px1 + 0.33, Y0 = py0 - 0.33, Y1 = yv - 0.02;
      slab(out, [[X0, Y0], [X1, Y0], [X1, Y1], [X0, Y1]], rzP + 0.17, 'roofM', 0, felt); slab(out, [[1.1, -7.4], [2.9, -7.4], [2.9, -6.68], [1.1, -6.68]], rzP + 0.18, 'galv', -0.4, null);
      box(out, -2.5, -2.1, -7.2, -6.8, rzP + 0.16, rzP + 0.5, 'galv', 0, null, false); box(out, -2.6, -2.0, -7.3, -6.7, rzP + 0.5, rzP + 0.58, 'galv', 0.3, null, false); }
    decalY(out, yv, 1, px0 - 0.35, px1 + 0.35, rzP - 0.22, rzP + 0.16, 'canvas', 0.1, null, 0.02);
    for (let x = px0 - 0.2; x < px1 + 0.2; x += 0.6) out.push(F([[x + 0.6, yv + 0.01, rzP - 0.22], [x, yv + 0.01, rzP - 0.22], [x + 0.3, yv + 0.01, rzP - 0.40]], 'canvas', -0.1, 0.02));
    // ---- the bar: a counter to the front (0.95) with a work shelf behind it (0.80), the taps, a back bar against the north rail ----
    at('bar', g, 1); const cx0 = -3.4, cx1 = 3.4, cyF = -5.15, cyB = -5.6, cyW = -6.02;
    box(out, cx0, cx1, cyB, cyF, top, top + 0.91, 'wood', 0, sawnTex(), false); box(out, cx0 - 0.05, cx1 + 0.05, cyB, cyF + 0.06, top + 0.91, top + 0.95, 'board', 0.3, null, false);
    box(out, cx0, cx1, cyW, cyB, top, top + 0.76, 'pvc', -0.4, null, false); box(out, cx0, cx1, cyW, cyB, top + 0.76, top + 0.80, 'galv', 0.1, null, false);
    for (let x = cx0 + 0.9; x < cx1 - 0.5; x += 1.4) for (const dx of [0, 0.12, 0.24]) tube(out, [x + dx, cyB + 0.08, top + 0.95], [x + dx, cyB + 0.08, top + 1.22], 0.016, 5, 'galv', 0.3, null, true);
    at('backBar', g, 1); const by0 = py0 - 0.05, by1 = by0 + 0.45;
    box(out, cx0, cx1, by0, by1, top, top + 0.9, 'wood', -0.3, null, false); box(out, cx0, cx1, by0, by0 + 0.3, top + 1.1, top + 2.2, 'wood', -0.5, null, false);
    for (let x = cx0 + 0.15, k = 0; x < cx1 - 0.1; x += 0.13, k++) { const m = ['bank', 'board', 'binB', 'canvas'][k % 4]; for (const zz of [1.12, 1.62]) box(out, x, x + 0.07, by0 + 0.31, by0 + 0.38, top + zz, top + zz + 0.26, m, 0.3, null, false); }
    const ym = (cyF + cyW) / 2;
    for (const x of [-2.4, 0, 2.4]) { at('pendant', g, 1); beam(out, [x, ym, rzP], [x, ym, top + 2.55], 0.01, 'blk', 0, 4); box(out, x - 0.1, x + 0.1, ym - 0.1, ym + 0.1, top + 2.38, top + 2.55, 'lamp', 0.3, null, true);
      lampAt(s, x, ym, top + 2.45, 3.2, 0.7, '#ffd9a0', { kind: 'pendant', part: 'bar' }); }
    const sy = cyF + 0.43;
    for (const x of [-2.85, -1.7, -0.55, 0.6, 1.75, 2.9]) { at('stool', g, 1); pipe(out, x, sy, 0.035, top, top + 0.72, 'galv', 0.1, 6); pipe(out, x, sy, 0.19, top + 0.70, top + 0.75, 'wood', 0.3, 10); pipe(out, x, sy, 0.17, top, top + 0.02, 'galv', 0, 10);
      rec({ id: 'stool' + x, kind: 'barStool', x, y: r3(sy + FIX.barStool.stand + 0.18), rot: r3(PI) }); }
    for (const [k, x] of [[0, -1.8], [1, 1.8]]) rec({ id: 'barWork' + k, kind: 'barWork', x, y: r3(cyW - FIX.barWork.stand), rot: 0, meta: { role: 'bartender' } });
    for (const [k, x] of [[0, -2.3], [1, 0], [2, 2.3]]) rec({ id: 'barFront' + k, kind: 'barFront', x, y: r3(cyF + 0.06 + FIX.barFront.stand), rot: r3(PI), meta: { role: 'patron' } });

    // ---- the tables: two rows of three, four chairs each ----
    const TBL = [[-3.0, -3.0], [-0.6, -3.0], [1.8, -3.0], [-3.0, -0.4], [-0.6, -0.4], [1.8, -0.4]];
    TBL.forEach(([x, y], k) => { at('table', g, 1); pipe(out, x, y, 0.2, top, top + 0.03, 'galv', 0, 8); pipe(out, x, y, 0.04, top + 0.03, top + 0.72, 'galv', 0.1, 6);
      box(out, x - 0.4, x + 0.4, y - 0.4, y + 0.4, top + 0.72, top + 0.75, 'wood', 0.3, plankTex(0.1), false);
      for (const [dx, dy, bx, byy] of [[0, -0.62, 0, -1], [0, 0.62, 0, 1], [-0.62, 0, -1, 0], [0.62, 0, 1, 0]]) { const cx = x + dx, cy = y + dy; at('chair', g, 1);
        for (const [ex, ey] of [[-0.18, -0.18], [0.18, -0.18], [0.18, 0.18], [-0.18, 0.18]]) box(out, cx + ex - 0.02, cx + ex + 0.02, cy + ey - 0.02, cy + ey + 0.02, top, top + 0.43, 'galv', 0, null, true);
        box(out, cx - 0.2, cx + 0.2, cy - 0.2, cy + 0.2, top + 0.43, top + 0.47, 'wood', 0.3, null, false);
        const ox = bx * 0.19, oy = byy * 0.19; box(out, cx + ox - (byy ? 0.2 : 0.02), cx + ox + (byy ? 0.2 : 0.02), cy + oy - (bx ? 0.2 : 0.02), cy + oy + (bx ? 0.2 : 0.02), top + 0.47, top + 0.86, 'wood', 0.1, null, false); }
      rec({ id: 'table' + k, kind: 'dineTable', x, y: r3(y - 0.4 - FIX.dineTable.stand - 0.25), rot: 0, meta: { seats: 4, seatZ: 0.45, role: 'diner · waiter' } }); });

    // ---- the stage across the south end, 0.45 m up, facing north over the dance floor ----
    const S = PLAN.stage, sx0 = S.x[0], sx1 = S.x[1], sy0 = S.y[0], sy1 = S.y[1], sz = top + 0.45, tz = sz + 4.0;
    at('stage', g, 0); box(out, sx0, sx1, sy0, sy1, top, sz, 'blk', -0.1, null, false); slab(out, [[sx0, sy0], [sx1, sy0], [sx1, sy1], [sx0, sy1]], sz, 'plank', 0.05, plankTex(0.14));
    decalY(out, sy0, -1, sx0, sx1, top + 0.05, sz - 0.05, 'blk', -0.3, null, 0.02);
    at('treads', g, 0); for (let k = 0; k < 3; k++) box(out, sx1, sx1 + 0.9 - k * 0.3, sy0 + 0.35, sy0 + 1.35, top, top + 0.15 * (k + 1), 'plank', 0.1 - k * 0.1, plankTex(0.14), false);
    at('truss', g, 1);
    for (const [x, y] of [[sx0 + 0.15, sy0 + 0.15], [sx1 - 0.15, sy0 + 0.15], [sx0 + 0.15, sy1 - 0.15], [sx1 - 0.15, sy1 - 0.15]]) {
      box(out, x - 0.15, x + 0.15, y - 0.15, y + 0.15, sz, tz, 'alumF', 0.05, trussTex(), true); box(out, x - 0.25, x + 0.25, y - 0.25, y + 0.25, sz, sz + 0.03, 'alumF', 0.2, null, false); }
    for (const y of [sy0 + 0.15, sy1 - 0.15]) box(out, sx0, sx1, y - 0.15, y + 0.15, tz - 0.3, tz, 'alumF', y === sy0 + 0.15 ? -0.2 : 0.1, trussTex(), false);
    for (const x of [sx0 + 0.15, sx1 - 0.15]) box(out, x - 0.15, x + 0.15, sy0, sy1, tz - 0.3, tz, 'alumF', 0, trussTex(), false);
    at('stageLight', g, 1);
    const cans = 6; for (let k = 0; k < cans; k++) { const x = sx0 + 0.7 + (sx1 - sx0 - 1.4) * k / (cans - 1), y = sy0 + 0.15, m = 'led' + (k % 4);
      beam(out, [x, y, tz - 0.3], [x, y, tz - 0.48], 0.012, 'blk', 0, 4); tube(out, [x, y - 0.02, tz - 0.52], [x, y + 0.18, tz - 0.62], 0.10, 8, 'blk', 0.1, null, false);
      pipe(out, x, y + 0.19, 0.085, tz - 0.66, tz - 0.60, m, 0.3, 8);
      lampAt(s, x, sy0 + 1.4, sz + 2.2, 4.4, 1.0, LED[k % 4], { kind: 'stageWash', cyc: LED, ph: k % 4, part: 'stage' }); }
    // the banner along the rear truss beam, in place of the venue's backdrop wall (the camera looks at the stage's back here)
    at('banner', g, 1); wall(out, sx0 + 0.3, sy1 - 0.15, sx1 - 0.3, sy1 - 0.15, tz - 1.1, tz - 0.32, 'canvas', null, -0.1);
    for (const [a, b] of [[sx0 + 0.05, sx0 + 0.75], [sx1 - 0.75, sx1 - 0.05]]) { at('speaker', g, 1); box(out, a, b, sy0 + 0.1, sy0 + 0.7, sz, sz + 1.5, 'blk', 0, null, false);
      for (const zz of [0.35, 0.95]) decalY(out, sy0 + 0.1, -1, a + 0.1, b - 0.1, sz + zz, sz + zz + 0.4, 'iron', 0.2, null, 0.02); }
    for (const x of [sx0 + 1.6, sx1 - 1.6]) { at('monitor', g, 1); out.push(F([[x - 0.3, sy0 + 0.2, sz], [x + 0.3, sy0 + 0.2, sz], [x + 0.3, sy0 + 0.6, sz + 0.34], [x - 0.3, sy0 + 0.6, sz + 0.34]], 'blk', 0.2)); box(out, x - 0.3, x + 0.3, sy0 + 0.6, sy0 + 0.66, sz, sz + 0.34, 'blk', -0.2, null, false); }
    // the performers' kit, as the venue's: the mic at the front, the keys to one side, the conga to the other
    const micX = (sx0 + sx1) / 2, micY = sy0 + 0.95; at('mic', g, 1);
    { const hx2 = micX - WANT[0], hy2 = micY - WANT[1]; pipe(out, hx2, hy2 - 0.12, 0.13, sz, sz + 0.02, 'blk', 0, 8); tube(out, [hx2, hy2 - 0.12, sz], [hx2, hy2 - 0.12, sz + 0.95], 0.012, 5, 'galv', 0.2, null, false);
      tube(out, [hx2, hy2 - 0.12, sz + 0.95], [hx2, hy2, sz + 1.04], 0.01, 4, 'galv', 0.2, null, false); pipe(out, hx2, hy2, 0.03, sz + 1.02, sz + 1.09, 'blk', 0.3, 6); }
    rec({ id: 'mic', kind: 'micStand', x: r3(micX), y: r3(micY), rot: r3(PI), z: r3(sz), meta: { role: 'singer' } });
    { const kx = sx0 + 1.3, ky = sy0 + 1.9 - FIX.keysStand.stand - FIX.keysStand.d; at('keys', g, 1);
      for (const dx of [-0.45, 0.45]) { beam(out, [kx + dx, ky, sz], [kx + dx, ky + 0.3, sz + 0.76], 0.015, 'galv', 0, 4); beam(out, [kx + dx, ky + 0.3, sz], [kx + dx, ky, sz + 0.76], 0.015, 'galv', 0, 4); }
      box(out, kx - 0.6, kx + 0.6, ky, ky + 0.34, sz + 0.76, sz + 0.80, 'blk', 0.2, null, false); decalZ(out, sz + 0.805, kx - 0.55, kx + 0.55, ky + 0.03, ky + 0.16, 'board', 0.3, checkTex(0.04), 0.02);
      rec({ id: 'keys', kind: 'keysStand', x: r3(kx), y: r3(ky + FIX.keysStand.d + FIX.keysStand.stand), rot: r3(PI), z: r3(sz), meta: { role: 'keys' } }); }
    { const dx = sx1 - 1.4, dy = sy0 + 1.8, cy2 = dy - FIX.conga.stand - 0.17; at('conga', g, 1);
      for (const a of [0, 2.1, 4.2]) beam(out, [dx + Math.cos(a) * 0.22, cy2 + Math.sin(a) * 0.22, sz], [dx, cy2, sz + 0.4], 0.012, 'galv', 0, 4);
      pipe(out, dx, cy2, 0.15, sz + 0.36, sz + 0.69, 'canvas', 0.1, 10); pipe(out, dx, cy2, 0.16, sz + 0.69, sz + 0.72, 'board', 0.35, 10);
      rec({ id: 'conga', kind: 'conga', x: r3(dx), y: r3(dy), rot: r3(PI), z: r3(sz), meta: { role: 'drums' } }); }

    // ---- the dance floor in front of the stage ----
    at('dance', g, 0); const fx0 = -3.4, fx1 = 3.4, fy0 = 1.0, fy1 = sy0 - 0.25; decalZ(out, top + 0.004, fx0, fx1, fy0, fy1, 'danceF', 0.1, checkTex(0.6), 0.02);
    for (const [k, x, y] of [[0, -2.0, 2.0], [1, 0, 3.0], [2, 2.0, 2.0], [3, 0, 1.6]]) rec({ id: 'dance' + k, kind: 'danceSpot', x, y, rot: r3(PI), meta: { role: 'dancer' } });

    // ---- festoon strings on six poles, round and across the tables and the floor ----
    const pW = [[hx - 0.25, -3.95], [hx - 0.25, -0.05], [hx - 0.25, 3.85]], pE = [[-hx + 0.25, -3.95], [-hx + 0.25, -0.05], [-hx + 0.25, 3.85]], poles = pW.concat(pE), pz = top + 3.2;
    at('festoon', g, 1); for (const [x, y] of poles) { pipe(out, x, y, 0.045, top, pz, 'galv', 0.1, 6); pipe(out, x, y, 0.1, top, top + 0.06, 'galv', 0, 8); }
    const runs = [[0, 1], [1, 2], [3, 4], [4, 5], [0, 3], [1, 4], [2, 5], [0, 4], [1, 5]];
    for (const [a, b] of runs) { const A = [poles[a][0], poles[a][1], pz - 0.05], Bp = [poles[b][0], poles[b][1], pz - 0.05], L = Math.hypot(Bp[0] - A[0], Bp[1] - A[1]), P = sagLine(out, A, Bp, 0.35 + L * 0.02, Math.max(4, Math.round(L / 0.8)), 'blk', 0.008);
      const nb = Math.max(2, Math.round(L / 0.55)); for (let k = 1; k < nb; k++) { const p = P(k / nb); pipe(out, p[0], p[1], 0.03, p[2] - 0.09, p[2] - 0.02, 'bulb', 0.3, 5); }
      const nl = Math.max(1, Math.round(L / 1.9)); for (let k = 0; k < nl; k++) { const p = P((k + 0.5) / nl); lampAt(s, p[0], p[1], p[2] - 0.06, 2.6, 0.5, '#ffd08a', { kind: 'festoon', part: 'deck' }); } }

    // ---- rails: round the ends; the east pier's side open at the boarding gap, the berth's side open between the bar and the stage ----
    at('rail', g, 1); const [b0, b1] = PLAN.boarding;
    railRun(out, -hx + 0.1, -hy + 0.08, hx - 0.1, -hy + 0.08, top, 'pipe'); railRun(out, -hx + 0.1, hy - 0.08, hx - 0.1, hy - 0.08, top, 'pipe');
    railRun(out, hx - 0.08, -hy + 0.1, hx - 0.08, b0, top, 'pipe'); railRun(out, hx - 0.08, b1, hx - 0.08, hy - 0.1, top, 'pipe');
    railRun(out, -hx + 0.08, -hy + 0.1, -hx + 0.08, B.y[1], top, 'pipe'); railRun(out, -hx + 0.08, S.y[0], -hx + 0.08, hy - 0.1, top, 'pipe');

    s._barFloat = { top, plan: PLAN, bar: { footprint: [B.x, B.y], counter: [[cx0, cyB], [cx1, cyF]], counterZ: 0.95, workZ: 0.80, back: [[cx0, by0], [cx1, by1]], roofZ: r2(rzP - top) },
      tables: TBL.map(([x, y]) => ({ at: [x, y], top: 0.75, seats: 4, seatZ: 0.45 })),
      stage: { footprint: [S.x, S.y], deckZ: 0.45, trussZ: r2(tz - top), faces: 'north (-y)', steps: { at: [sx1 + 0.45, sy0 + 0.85], treads: 3, rise: 0.15 } },
      dance: [[fx0, fy0], [fx1, fy1]], boarding: { side: '+x (the east pier)', y: [b0, b1] }, berth: { side: '-x (visitors’ boats)', y: [B.y[1], S.y[0]] } };
    return s._barFloat;
  }

  Object.assign(G.FAMILIES, {
    cmbBarFloat: { label: 'Cumberland bar float', note: 'a 10 × 18 m concrete pontoon: the bar under a pavilion across its north end, tables under festoon strings, a dance floor, the stage across its south end facing north', kind: 'float', faces: [],
      dims: { bays: [2, 2, 2], bayLen: [5.0, 5.0, 5.0], width: [18, 18, 18] },
      build(out, s, T) { const g = s.grp || 1; G.FAMILIES.float.build(out, s, T); barFloatFit(out, s, T, g); CTX.grp = 0; } },
  });
  G.FLOATING.cmbBarFloat = 1;
  // the visitors' berth on the -x side: cleats between the bar and the stage, clear of the plan's pedestal (prop.cmb_pedestal_17, 0.2 m in from the edge at y 0)
  const cleat = (y) => ({ x: -PLAN.L / 2 + 0.28, y, side: -1, ang: PI / 2 });
  G.PRESETS.cmbBarFloat = { family: 'cmbBarFloat', hull: 'concrete', bays: 2, bayLen: 5.0, width: 18, freeboard: 0.6, guideFace: 'shore', swimLadder: false,
    marina: { items: [], cleats: [cleat(-3.6), cleat(-1.4), cleat(1.4), cleat(3.4)] } };

  root.CmbBarFloat = { PLAN, LAYERS, barFloatFit, VERSION: '1.0 (2026-12-05: round 11, the bar float with its bar and stage)' };
})(typeof globalThis !== 'undefined' ? globalThis : window);
