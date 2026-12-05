/* NINE MILE CREEK, STREET AND SHORE PIECES: SMALL BOATS, MOORED AND HAULED OUT (kinds on NmcStores' builder). Load after parts.js.
   One open-boat hull builder from an offsets table (stern to bow: sheer half-breadth, bottom half-breadth, depth, keel rise; metres),
   flat bottomed with straight flared sides in three strakes, a rail cap, a transom, thwarts and bottom boards: the dory rig's own
   table (doryIsoRig.js) for the two dories, its own for each skiff. The bow points south (-n): dir 4 shows the bow to the camera and the
   kit's dir d points the bow toward compass d x 45 deg counterclockwise from north (0 N, 2 W, 4 S, 6 E), as the vehicles do.
     o.state 'moored'  afloat: the origin on the waterline amidships. Every outside surface below the waterline is left out of the
                       picture (water hides it, as the game's own water does round a hull); the inside of the boat stays.
     o.state 'hauled'  out on the bank: the origin on the ground amidships. o.haul says how she lies:
                       'keelUp'  upside down on two sawhorses, her gunwales on their beams
                       'skids'   right way up on two timber skids
                       'trailer' on a small galvanised trailer, bunks under her, the motor tilted up
                       'blocks'  on two stacks of keel blocks with four jack stands
   Kinds: ssBuffDory (a Banks dory in buff and green),
   ssPunt (a flat-bottomed plank skiff), ssAluSkiff (an aluminium skiff with a small outboard), ssWorkSkiff (a fibreglass work skiff,
   tiller outboard). No keyline, no dither: tones only. */
(function (root) {
  'use strict';
  const NS = root.NmcStores, SS = root.NmcStreetShore; if (!NS || !SS) throw new Error('boats.js: load nmcStores.js and parts.js first');
  const { F, box, stick } = NS.lib, { hcyl } = SS.lib, B = NS.B, K = NS.KINDS;
  const lerp = (a, b, t) => a + (b - a) * t;
  // the dory rig's offsets table (doryIsoRig.js T, stern to bow), and each skiff's
  const DORY_T = [[0.34, 0.10, 0.56, 0.14], [0.60, 0.30, 0.50, 0.06], [0.70, 0.37, 0.47, 0.02], [0.74, 0.40, 0.46, 0.00], [0.75, 0.39, 0.46, 0.00],
    [0.72, 0.35, 0.47, 0.01], [0.63, 0.27, 0.49, 0.05], [0.45, 0.15, 0.53, 0.14], [0.05, 0.025, 0.60, 0.26]];
  const HULLS = {
    ssBuffDory: { L: 4.5, T: DORY_T, paint: 'ssBuff', inner: 'ssBuffIn', rail: 'ssOak', seat: 'ssPine', bottom: 'ssDoryGreen', stripe: null, thwarts: [0.34, 0.6, 0.8], wl: 0.14,
      states: ['moored', 'hauled'], haul: 'skids', oars: true, label: 'A Banks dory in buff and green' },
    ssPunt: { L: 4.2, T: [[0.6, 0.52, 0.48, 0.06], [0.7, 0.6, 0.47, 0.02], [0.73, 0.62, 0.46, 0.0], [0.72, 0.6, 0.46, 0.0], [0.68, 0.54, 0.47, 0.02], [0.58, 0.43, 0.49, 0.06],
      [0.43, 0.28, 0.52, 0.13], [0.24, 0.12, 0.56, 0.24], [0.04, 0.02, 0.6, 0.36]], paint: 'ssPuntGrey', inner: 'ssNonSkid', rail: 'ssPine', seat: 'ssPine', bottom: 'ssBottomRed',
      stripe: null, thwarts: [0.18, 0.5, 0.78], wl: 0.12, states: ['moored', 'hauled'], haul: 'keelUp', oars: true, label: 'A flat-bottomed plank skiff' },
    ssAluSkiff: { L: 4.3, T: [[0.66, 0.5, 0.52, 0.02], [0.76, 0.58, 0.53, 0.0], [0.81, 0.6, 0.53, 0.0], [0.82, 0.6, 0.53, 0.0], [0.79, 0.56, 0.54, 0.01], [0.7, 0.46, 0.56, 0.04],
      [0.54, 0.3, 0.58, 0.1], [0.32, 0.12, 0.62, 0.2], [0.06, 0.02, 0.66, 0.32]], paint: 'ssAlu', inner: 'ssAluIn', rail: 'ssAlu', seat: 'ssForest', bottom: 'ssAlu',
      stripe: null, thwarts: [0.1, 0.45, 0.75], wl: 0.12, states: ['moored', 'hauled'], haul: 'trailer', motor: 'small', label: 'An aluminium skiff with a small outboard' },
    ssWorkSkiff: { L: 4.8, T: [[0.76, 0.56, 0.6, 0.02], [0.86, 0.62, 0.61, 0.0], [0.91, 0.64, 0.61, 0.0], [0.92, 0.62, 0.62, 0.0], [0.89, 0.56, 0.63, 0.01], [0.8, 0.44, 0.65, 0.04],
      [0.62, 0.28, 0.68, 0.1], [0.36, 0.1, 0.72, 0.2], [0.06, 0.02, 0.76, 0.32]], paint: 'ssGlassFibre', inner: 'ssNonSkid', rail: 'ssGlassFibre', seat: 'ssGlassFibre', bottom: 'ssBottomRed',
      stripe: 'ssStripe', thwarts: [0.12, 0.48], wl: 0.16, states: ['moored', 'hauled'], haul: 'blocks', motor: 'tiller', label: 'A fibreglass work skiff with a tiller outboard' },
  };
  const FR = [0, 0.36, 0.6, 1], TH = 0.03, CAP = 0.012, LAP = 0, HORSE = 0.65;
  /* widths (m) that stay two pixels or more seen from the 40 deg camera, so none breaks into one-pixel dashes (the owner's rule 1):
     the rail cap (out past the skin, in from it), the keel shoe, the stem, the oar loom, a sawhorse's or a jack stand's leg */
  const W2 = { capOut: 0.02, capIn: 0.09, shoe: 0.07, stem: 0.05, oar: 0.07, leg: 0.07 };

  function build(C, H) {
    const o = C.s.o, state = o.state || H.states[0], haul = o.haul || H.haul, L = H.L, T = H.T, NSEG = 16;
    const st = (u) => { const f = Math.max(0, Math.min(8, u * 8)), i = Math.min(7, Math.floor(f)), t = f - i, A = T[i], Bq = T[i + 1];
      return { ws: lerp(A[0], Bq[0], t), wb: lerp(A[1], Bq[1], t), dep: lerp(A[2], Bq[2], t), kz: lerp(A[3], Bq[3], t), n: L / 2 - u * L }; };
    const sheerMax = Math.max(...T.map(r => r[2] + r[3]));
    // where the hull stands: afloat on its waterline, keel up, or lifted onto skids, a trailer or blocks
    const lift = state === 'moored' ? -H.wl : haul === 'skids' ? 0.12 : haul === 'trailer' ? 0.62 : haul === 'blocks' ? 0.36 : 0;
    const flip = state === 'hauled' && haul === 'keelUp';
    const zFlip = HORSE + CAP + Math.max(...[0.3, 0.7].map(u => { const q = st(u); return q.kz + q.dep; }));
    const V = (e, n, z) => flip ? [-e, n, zFlip - z] : [e, n, z + lift];
    const face = (pts, mat, tag) => F(C, pts.map(p => V(p[0], p[1], p[2])), mat, { tag });
    // a point on the skin: side s, station u, fraction f up the side (0 the chine, 1 the sheer); inset for the inner skin; lap pushes out
    const P = (s, u, f, inset, lap) => { const q = st(u), w = q.wb + (q.ws - q.wb) * f - (inset || 0) + (lap || 0); return [s * Math.max(0.004, w), q.n, q.kz + q.dep * f]; };
    for (let i = 0; i < NSEG; i++) { const ua = i / NSEG, ub = (i + 1) / NSEG, A = st(ua), Bq = st(ub);
      for (const s of [-1, 1]) {
        for (let k = 0; k < 3; k++) { const f0 = FR[k], f1 = FR[k + 1], lp = k ? LAP : 0, mat = k === 2 && H.stripe ? H.stripe : H.paint;
          face([P(s, ua, f0, 0, lp), P(s, ub, f0, 0, lp), P(s, ub, f1, 0, 0), P(s, ua, f1, 0, 0)], mat, 'out.side');
          face([P(s, ua, f0, TH), P(s, ub, f0, TH), P(s, ub, f1, TH), P(s, ua, f1, TH)], H.inner, 'in.side'); }
        // the rail cap over the sheer, outer skin to inner
        face([P(s, ua, 1, -W2.capOut), P(s, ub, 1, -W2.capOut), P(s, ub, 1, W2.capIn), P(s, ua, 1, W2.capIn)].map(p => [p[0], p[1], p[2] + CAP]), H.rail, 'in.rail'); }
      face([[-A.wb, A.n, A.kz], [A.wb, A.n, A.kz], [Bq.wb, Bq.n, Bq.kz], [-Bq.wb, Bq.n, Bq.kz]], H.bottom, 'out.bottom');
      face([[-W2.shoe, A.n, A.kz - 0.03], [W2.shoe, A.n, A.kz - 0.03], [W2.shoe, Bq.n, Bq.kz - 0.03], [-W2.shoe, Bq.n, Bq.kz - 0.03]], H.rail, 'out.shoe');
      face([[-(A.wb - TH), A.n, A.kz + 0.05], [A.wb - TH, A.n, A.kz + 0.05], [Bq.wb - TH, Bq.n, Bq.kz + 0.05], [-(Bq.wb - TH), Bq.n, Bq.kz + 0.05]], H.seat, 'in.boards'); }
    // the transom, outside and in, and its cap; the stem
    { const q = st(0), qi = st(TH / L), qc = st((W2.capIn + W2.capOut) / L); face([[-q.wb, q.n, q.kz], [q.wb, q.n, q.kz], [q.ws, q.n, q.kz + q.dep], [-q.ws, q.n, q.kz + q.dep]], H.stripe ? H.paint : H.paint, 'out.transom');
      face([[-qi.wb + TH, qi.n, qi.kz + 0.05], [qi.wb - TH, qi.n, qi.kz + 0.05], [qi.ws - TH, qi.n, qi.kz + qi.dep], [-qi.ws + TH, qi.n, qi.kz + qi.dep]], H.inner, 'in.transom');
      face([[-q.ws, q.n + W2.capOut, q.kz + q.dep + CAP], [q.ws, q.n + W2.capOut, q.kz + q.dep + CAP], [qc.ws, qc.n, qc.kz + qc.dep + CAP], [-qc.ws, qc.n, qc.kz + qc.dep + CAP]], H.rail, 'in.rail'); }
    { const q = st(1), w = W2.stem; face([[-w, q.n - 0.02, q.kz], [w, q.n - 0.02, q.kz], [w, q.n - 0.02, q.kz + q.dep + 0.04], [-w, q.n - 0.02, q.kz + q.dep + 0.04]], H.rail, 'out.stem');
      for (const s of [-1, 1]) face([[s * w, q.n - 0.02, q.kz], [s * w, q.n + 0.12, q.kz], [s * w, q.n + 0.12, q.kz + q.dep + 0.04], [s * w, q.n - 0.02, q.kz + q.dep + 0.04]], H.rail, 'out.stem'); }
    // thwarts across, under the sheer; a box seat's front
    for (const u of H.thwarts) { const q = st(u), z = q.kz + q.dep - 0.17, w = q.wb + (q.ws - q.wb) * (z - q.kz) / q.dep - TH;
      const pts = (zz) => [[-w, q.n - 0.12, zz], [w, q.n - 0.12, zz], [w, q.n + 0.12, zz], [-w, q.n + 0.12, zz]];
      face(pts(z), H.seat, 'in.thwart'); face([[-w, q.n - 0.12, z - 0.04], [w, q.n - 0.12, z - 0.04], [w, q.n - 0.12, z], [-w, q.n - 0.12, z]], H.seat, 'in.thwart'); }
    // oars inside, along the thwarts, when she is the right way up
    if (H.oars && !flip) { const q = st(0.5), z = q.kz + q.dep - 0.12; for (const s of [-1, 1]) { const e = s * 0.22;
      const a = V(e, -L * 0.28, z + 0.02), b = V(e + s * 0.04, L * 0.3, z + 0.02); stick(C, a, b, W2.oar, 'ssOak', { tag: 'in.oar' });
      const c0 = V(e - 0.07, -L * 0.28 - 0.02, z + 0.025), c1 = V(e + 0.07, -L * 0.28 - 0.62, z + 0.025);
      F(C, [[c0[0], c0[1], c0[2]], [c1[0], c0[1], c0[2]], [c1[0], c1[1], c1[2]], [c0[0], c1[1], c1[2]]], 'ssOak', { tag: 'in.oar' }); } }
    // the outboard on the transom: cowl, its leg (into the water afloat, tilted clear on a trailer), the tiller
    if (H.motor && !flip) { const q = st(0), zt = q.kz + q.dep, big = H.motor === 'tiller', cw = big ? 0.2 : 0.15, cl = big ? 0.42 : 0.32, ch = big ? 0.42 : 0.32, n1 = q.n + 0.04;
      const up = state === 'hauled'; const v = (e, n, z) => V(e, n, z);
      const bx = (e0, e1, na, nb, z0, z1, mat, tag) => { const c = [[e0, na], [e1, na], [e1, nb], [e0, nb]];
        F(C, c.map(p => v(p[0], p[1], z1)), mat, { tag: tag + '.top' }); for (let k = 0; k < 4; k++) { const a = c[k], b2 = c[(k + 1) % 4]; F(C, [v(a[0], a[1], z0), v(b2[0], b2[1], z0), v(b2[0], b2[1], z1), v(a[0], a[1], z1)], mat, { tag }); } };
      bx(-cw, cw, n1, n1 + cl, zt + 0.02, zt + 0.02 + ch, 'ssOutboard', 'out.motor');
      bx(-0.06, 0.06, n1 + 0.08, n1 + 0.2, up ? zt - 0.2 : q.kz - 0.25, zt + 0.02, 'ssOutboard', 'out.motorleg');
      bx(-0.03, 0.03, n1 - 0.55, n1 + 0.02, zt + 0.16, zt + 0.21, 'ssTrim', 'in.tiller'); }
    // what she stands on, hauled out
    if (state === 'hauled') {
      if (haul === 'keelUp') for (const u of [0.3, 0.7]) { const q = st(u), zb = zFlip - CAP - (q.kz + q.dep), hb = q.ws + 0.22;   // a sawhorse: its beam under both gunwales, four splayed legs
        box(C, -hb, hb, q.n - 0.05, q.n + 0.05, zb - 0.09, zb, 'ssTimber', { tag: 'horse.beam' });
        for (const s of [-1, 1]) for (const t of [-1, 1]) stick(C, [s * (hb - 0.12), q.n, zb - 0.09], [s * (hb + 0.02), q.n + t * 0.22, 0], W2.leg, 'ssTimber', { tag: 'horse.leg' }); }
      if (haul === 'skids') for (const u of [0.3, 0.68]) { const q = st(u); box(C, -q.wb - 0.25, q.wb + 0.25, q.n - 0.07, q.n + 0.07, 0, 0.12 + q.kz, 'ssTimber', { tag: 'skid' }); }
      if (haul === 'blocks') { for (const u of [0.28, 0.66]) { const q = st(u); box(C, -0.22, 0.22, q.n - 0.16, q.n + 0.16, 0, 0.18, 'ssTimber', { tag: 'block' }); box(C, -0.22, 0.22, q.n - 0.16, q.n + 0.16, 0.18, 0.36 + q.kz, 'ssTimber', { tag: 'block', s: { mat: 'ssTimber' } }); }
        for (const u of [0.22, 0.72]) for (const s of [-1, 1]) { const q = st(u), zt = 0.36 + q.kz + q.dep * 0.3, wt = q.wb + (q.ws - q.wb) * 0.3;
          stick(C, [s * (wt + 0.32), q.n, 0], [s * (wt + 0.05), q.n, zt], W2.leg, 'ssGalv', { tag: 'stand' }); box(C, s * (wt + 0.32) - 0.12, s * (wt + 0.32) + 0.12, q.n - 0.12, q.n + 0.12, 0, 0.03, 'ssGalv', { tag: 'stand' }); } }
      if (haul === 'trailer') { const zr = 0.42, n0 = -L / 2 - 0.9, n1 = L / 2 - 0.25, R = 0.27, na = 0.45;
        for (const s of [-1, 1]) { box(C, s * 0.5 - 0.04, s * 0.5 + 0.04, n0 + 0.6, n1, zr, zr + 0.08, 'ssGalv', { tag: 'trailer.rail' });
          box(C, s * 0.36 - 0.05, s * 0.36 + 0.05, -L / 2 + 0.6, n1 - 0.1, zr + 0.08, lift, 'ssTimber', { tag: 'trailer.bunk' });
          stick(C, [s * 0.5, n0 + 0.6, zr + 0.04], [0, n0, zr + 0.04], 0.07, 'ssGalv', { tag: 'trailer.tongue' });
          hcyl(C, s > 0 ? 0.74 : -0.92, s > 0 ? 0.92 : -0.74, na, R, R, 10, 'ssTyre', { tag: 'trailer.wheel', hub: 'ssGalv', outer: s });
          box(C, s > 0 ? 0.7 : -0.96, s > 0 ? 0.96 : -0.7, na - 0.4, na + 0.4, R * 2 + 0.06, R * 2 + 0.1, 'ssGalv', { tag: 'trailer.fender' });
          box(C, s > 0 ? 0.54 : -0.74, s > 0 ? 0.74 : -0.54, na - 0.04, na + 0.04, zr, zr + 0.08, 'ssGalv', { tag: 'trailer.axle' }); }
        for (const n of [n0 + 1.4, na, n1 - 0.05]) box(C, -0.5, 0.5, n - 0.04, n + 0.04, zr, zr + 0.08, 'ssGalv', { tag: 'trailer.cross' });
        box(C, -0.06, 0.06, n0 - 0.12, n0 + 0.06, zr - 0.02, zr + 0.12, 'ssGalv', { tag: 'trailer.coupler' }); stick(C, [0, n0 + 0.85, 0], [0, n0 + 0.85, zr + 0.3], 0.07, 'ssGalv', { tag: 'trailer.jack' });
        stick(C, [0, -L / 2 + 0.25, zr], [0, -L / 2 + 0.25, zr + 0.62], 0.08, 'ssGalv', { tag: 'trailer.winch' }); } }
    const q0 = st(0.5), beam = 2 * Math.max(...T.map(r => r[0])) + 0.04, haulTrailer = state === 'hauled' && haul === 'trailer';
    C.dims = { w: haulTrailer ? Math.max(beam, 1.84) : beam, d: L + (haulTrailer ? 1.05 : 0), h: flip ? zFlip - Math.min(...T.map(r => r[3])) : lift + sheerMax + CAP + (H.motor ? 0.45 : 0), floor: 0, wl: state === 'moored' ? H.wl : null, flip, lift };
    void q0;
  }
  for (const k of Object.keys(HULLS)) { const H = HULLS[k]; B[k] = function (C) { build(C, H); }; K[k] = { label: H.label, foot: [-0.9, 0.9, -H.L / 2, H.L / 2] }; }
  root.NmcStreetShore.BOATS = HULLS;
})(typeof globalThis !== 'undefined' ? globalThis : this);
